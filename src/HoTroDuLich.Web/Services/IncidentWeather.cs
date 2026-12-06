using System.Globalization;
using System.Text;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record WeatherActivity(long Id, string Name, TimeOnly? Time, bool Booked, long? BookingId);
/// <summary>Mot ngay dang ngai: ly do (dong, mua lon, gio), hoat dong ngoai troi bi anh huong, ngay kho rao de doi (neu co) va hoat dong doi duoc.</summary>
public sealed record WeatherRisk(DateOnly Date, string Reason, DayForecast Forecast, List<WeatherActivity> Outdoor, DateOnly? DryDate, string? DryText)
{
 public List<WeatherActivity> Movable => Outdoor.Where(a => !a.Booked).ToList();
}
public sealed record WeatherView(long PlanId, List<DayForecast> Days, List<WeatherRisk> Risks, bool CanEdit, string? Note);

/// <summary>
/// Canh bao thoi tiet tu dong theo du bao (thay canh bao dien rong nhap tay): lay du bao 7 ngay toi tai toa do hoat dong cua chuyen,
/// ngay nao co dong, mua lon (tu 20 mm/ngay, hoac kha nang mua tu 70% va tu 10 mm) hay gio giat tu 50 km/h ma co hoat dong ngoai troi thi bao,
/// kem ngay kho rao trong chuyen de doi. Mot cham doi cac hoat dong chua co don; hoat dong co don thi gui de nghi doi ngay o trang don.
/// Khong tao su co, khong diem danh. Huy vi thoi tiet co mien phi khong la tuy dieu kien cua tung co so.
/// </summary>
public sealed partial class IncidentCaseService
{
 static readonly string[] OutdoorPlaceTypes = ["Thiên nhiên", "Biển đảo"];
 static readonly string[] OutdoorWords = ["bien", "bai tam", "bai bien", "nui", "deo", "thac", "suoi", "dao ", "vinh", "leo ", "lan bien", "lan ngam", "cheo", "kayak", "sup", "cam trai", "trekking", "du luon", "luot", "tam bien", "song nuoc", "ruong", "doi che", "ngam hoang hon", "ngam binh minh", "cap treo"];
 static readonly string[] IndoorWords = ["bao tang", "nha hang", "quan an", "ca phe", "cafe", "khach san", "trung tam", "an trua", "an toi", "an sang", "spa", "rap"];

 WeatherClient wx => Resolve<WeatherClient>();
 public static string Weekday(DateOnly d) => d.DayOfWeek switch { DayOfWeek.Sunday => "Chủ nhật", DayOfWeek.Monday => "Thứ Hai", DayOfWeek.Tuesday => "Thứ Ba", DayOfWeek.Wednesday => "Thứ Tư", DayOfWeek.Thursday => "Thứ Năm", DayOfWeek.Friday => "Thứ Sáu", _ => "Thứ Bảy" };

 static string Plain(string s)
 {
  var n = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
  var b = new StringBuilder(n.Length);
  foreach (var c in n) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(c == 'đ' ? 'd' : c);
  return " " + b.ToString() + " ";
 }

 /// <summary>Ngoai troi: dia diem loai thien nhien, bien dao; hoac ten co tu ngoai troi ma khong co tu chi cho trong nha.</summary>
 static bool Outdoor(string name, string? placeType)
 {
  if (placeType != null && OutdoorPlaceTypes.Contains(placeType)) return true;
  var p = Plain(name);
  return !IndoorWords.Any(w => p.Contains(w)) && OutdoorWords.Any(w => p.Contains(" " + w) || p.Contains(w + " "));
 }

 public async Task<WeatherView> Weather(long planId, CancellationToken ct = default)
 {
  var plan = await Resolve<TravelService>().SharedPlan(planId);
  var today = Clock.HomNay;
  var start = plan.NgayBatDau > today ? plan.NgayBatDau : today; var end = plan.NgayKetThuc < today.AddDays(6) ? plan.NgayKetThuc : today.AddDays(6);
  if (end < start) return new(planId, [], [], true, null);
  var acts = await (from h in db.HoatDongLichTrinh.AsNoTracking()
                    where h.MaKeHoach == planId && h.Ngay >= start && h.Ngay <= end && h.BoQuaLuc == null
                    join pl in db.DiaDiemDuLich.AsNoTracking() on h.MaDiaDiem equals pl.MaDiaDiem into pj from pl in pj.DefaultIfEmpty()
                    join sv in db.DichVuDuLich.AsNoTracking() on h.MaDichVu equals sv.MaDichVu into sj from sv in sj.DefaultIfEmpty()
                    join sp in db.DiaDiemDuLich.AsNoTracking() on sv.MaDiaDiem equals sp.MaDiaDiem into spj from sp in spj.DefaultIfEmpty()
                    orderby h.Ngay, h.Gio, h.ThuTu
                    select new { h.MaHoatDong, h.Ngay, h.Gio, h.NoiDung, h.MaDichVu, Type = pl != null ? pl.LoaiDiaDiem : null,
                     Lat = pl != null && pl.ViDo != null ? pl.ViDo : sp != null ? sp.ViDo : null, Lng = pl != null && pl.KinhDo != null ? pl.KinhDo : sp != null ? sp.KinhDo : null }).ToListAsync(ct);
  // Toa do chung cua chuyen: hoat dong dau tien co toa do (dung cho hoat dong khong co dia diem va cho ngay kho rao).
  var main = acts.FirstOrDefault(a => a.Lat != null && a.Lng != null);
  if (main == null)
  {
   var any = await (from h in db.HoatDongLichTrinh.AsNoTracking() where h.MaKeHoach == planId
                    join pl in db.DiaDiemDuLich.AsNoTracking() on h.MaDiaDiem equals pl.MaDiaDiem where pl.ViDo != null && pl.KinhDo != null
                    select new { pl.ViDo, pl.KinhDo }).FirstOrDefaultAsync(ct);
   if (any == null) return new(planId, [], [], true, "Chưa có địa điểm có tọa độ trong lịch nên chưa xem được dự báo.");
   main = new { MaHoatDong = 0L, Ngay = start, Gio = (TimeOnly?)null, NoiDung = "", MaDichVu = (long?)null, Type = (string?)null, Lat = any.ViDo, Lng = any.KinhDo };
  }
  var mainDays = await wx.Daily(main.Lat!.Value, main.Lng!.Value, ct);
  if (mainDays == null) return new(planId, [], [], true, "Chưa lấy được dự báo thời tiết. Thử lại sau.");
  var days = mainDays.Where(d => d.Date >= start && d.Date <= end).ToList();
  var booked = await db.YeuCauDatDichVu.AsNoTracking().Where(y => y.MaKeHoach == planId && (y.TrangThai == TrangThaiYeuCau.DaXacNhan || y.TrangThai == TrangThaiYeuCau.ChoPhanHoi || y.TrangThai == TrangThaiYeuCau.DeXuatKhac))
   .Select(y => new { y.MaYeuCau, y.MaDichVu, y.NgayBatDau, y.NgayKetThuc }).ToListAsync(ct);
  var risks = new List<WeatherRisk>();
  foreach (var g in acts.Where(a => Outdoor(a.NoiDung, a.Type)).GroupBy(a => a.Ngay))
  {
   // Du bao tai dung toa do hoat dong (toi da 3 toa do khac nhau moi ngay), lay ngay xau nhat.
   DayForecast? worst = null;
   foreach (var c in g.Where(a => a.Lat != null).Select(a => (a.Lat!.Value, a.Lng!.Value)).Distinct().Take(3).DefaultIfEmpty((main.Lat!.Value, main.Lng!.Value)))
   {
    var f = (await wx.Daily(c.Item1, c.Item2, ct))?.FirstOrDefault(d => d.Date == g.Key);
    if (f?.Risk != null && (worst == null || f.RainMm > worst.RainMm || f.Code >= 95)) worst = f;
   }
   if (worst == null) continue;
   var list = g.Select(a => { var b = a.MaDichVu == null ? null : booked.FirstOrDefault(y => y.MaDichVu == a.MaDichVu && y.NgayBatDau <= a.Ngay && (y.NgayKetThuc ?? y.NgayBatDau) >= a.Ngay); return new WeatherActivity(a.MaHoatDong, a.NoiDung, a.Gio, b != null, b?.MaYeuCau); }).ToList();
   // Ngay kho rao trong chuyen (trong 7 ngay co du bao), gan ngay xau nhat, it hoat dong ngoai troi nhat.
   var dry = days.Where(d => d.Date != g.Key && d.Risk == null && !(d.RainMm >= 5 && d.RainChance >= 50))
    .OrderBy(d => acts.Count(a => a.Ngay == d.Date && Outdoor(a.NoiDung, a.Type))).ThenBy(d => Math.Abs(d.Date.DayNumber - g.Key.DayNumber)).FirstOrDefault();
   risks.Add(new(g.Key, worst.Risk!, worst, list, dry?.Date, dry == null ? null : $"{Weekday(dry.Date)} {dry.Date:dd/MM}: {dry.Short.ToLowerInvariant()}, {dry.RainChance}% khả năng mưa"));
  }
  return new(planId, days, risks, true, null);
 }

 /// <summary>Doi cac hoat dong ngoai troi chua co don cua ngay xau sang ngay kho rao, xep cuoi ngay do. Kiem lai du bao truoc khi doi.</summary>
 public async Task<int> WeatherMove(long planId, DateOnly date, DateOnly toDate)
 {
  var view = await Weather(planId);
  var risk = view.Risks.FirstOrDefault(r => r.Date == date) ?? throw new BusinessException("Dự báo đã đổi, ngày này không còn đáng ngại. Tải lại trang.", 409);
  Require(risk.DryDate == toDate, "Ngày khô ráo đã đổi theo dự báo mới. Tải lại trang.", 409);
  var ids = risk.Movable.Select(a => a.Id).ToList();
  Require(ids.Count > 0, "Các hoạt động ngày này đều đã có đơn: gửi đề nghị đổi ngày trong trang đơn.", 409);
  await Execute(async () =>
  {
   var last = await db.HoatDongLichTrinh.Where(h => h.MaKeHoach == planId && h.Ngay == toDate).MaxAsync(h => (int?)h.ThuTu) ?? 0;
   foreach (var h in await db.HoatDongLichTrinh.Where(h => h.MaKeHoach == planId && ids.Contains(h.MaHoatDong)).OrderBy(h => h.Gio).ThenBy(h => h.ThuTu).ToListAsync())
   { h.Ngay = toDate; h.ThuTu = ++last; }
   var plan = await db.KeHoachChuyenDi.SingleAsync(p => p.MaKeHoach == planId); plan.ThoiDiemCapNhat = Clock.BayGioUtc;
   var people = await TripPeople(planId);
   foreach (var p in people.Where(p => p != UserId))
    notifications.Tao(p, "KeHoach", $"Dời {ids.Count} hoạt động ngoài trời từ {date:dd/MM} sang {toDate:dd/MM} vì dự báo {risk.Reason.ToLowerInvariant()}.", "/Plans/Detail/" + planId + "#thoi-tiet");
  });
  return ids.Count;
 }
}
