using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record SeverityFactor(string Label, int Points);
/// <summary>Muc do duoc tinh tu tac dong (khong bat khach tu chon), kem cac yeu to de ai cung thay vi sao.</summary>
public sealed record SeverityView(int Score, string Level, List<SeverityFactor> Factors);

/// <summary>Mot hoat dong con lai trong ngay sau khi doi tre: gio cu, gio du kien moi, tinh trang (Kip, Tre, Lo, Dong, QuaNgay).</summary>
public sealed record CascadeItem(long ActivityId, string Name, TimeOnly Planned, TimeOnly Expected, int LateMinutes, string Status, string? Note, long? BookingId, bool Booked);
public sealed record CascadeResult(DateOnly Day, DateTime FreeAt, int Delay, List<CascadeItem> Items)
{
 public List<CascadeItem> Problems => Items.Where(x => x.Status != "Kip").ToList();
 public int TotalLate => Problems.Sum(x => x.LateMinutes);
}

/// <summary>Phuong an phuc hoi hoan chinh: chon mot lan, he thong tu lam cac thao tac (gui de nghi doi, bo hoat dong, sap lai, gui yeu cau thay the).</summary>
public sealed record RecoveryOption(string Key, string Title, string Detail, int Lost, int Problems, int RemainingLate, string Cost, List<string> Consent, bool Estimated = false)
{
 /// <summary>Diem xep hang: cang thap cang tot (mat hoat dong nang nhat, roi so hoat dong con tre, phut tre, so ben phai dong y).</summary>
 public int Rank => Lost * 30 + Problems * 10 + RemainingLate / 10 + Consent.Count * 5;
}

public sealed record IncidentInsight(SeverityView Severity, CascadeResult? Cascade, List<RecoveryOption> Options, List<DeXuatCoSo> Offers, List<CamKetSuCo> Commitments,
 string? Affected, int OffersLeft, PhuongAnXuLy? Chosen);

/// <summary>
/// Dot 1 cua xu ly su co nang cao:
/// - Bao theo tac dong; diem nghiem trong 0-100 tinh lai sau moi su kien, muc do va han chot di theo diem.
/// - Han chot theo muc: co so phan hoi, phai co phuong an, quan tri vien ket luan; canh bao khi con 20% thoi gian.
/// - Phan tich anh huong day chuyen: doi tre bao nhieu phut thi cac hoat dong con lai trong ngay tre, lo don, dong cua the nao.
/// - Phuong an phuc hoi co xep hang, chon mot cham la thuc hien.
/// - De xuat co cau truc cua co so (khac phuc, doi, hoan tien, khong dong y), khach chap nhan mot cham; chap nhan thanh cam ket.
/// - So cam ket: den han hoi khach da nhan chua; chua nhan thi mo lai su co, bao quan tri vien, ghi vao ho so co so.
/// </summary>
public sealed partial class IncidentCaseService
{
 // ---------- Han chot theo muc ----------
 public static int AnswerMinutes(string level) => level switch { "KhanCap" => 15, "Gap" => 60, _ => 720 };
 public static int PlanMinutes(string level) => level switch { "KhanCap" => 30, "Gap" => 180, _ => 2880 };
 public static int RulingMinutes(string level) => level switch { "KhanCap" => 120, "Gap" => 720, _ => 4320 };
 public static string Span(int minutes) => minutes < 60 ? $"{minutes} phút" : minutes < 1440 ? $"{minutes / 60} giờ" : $"{minutes / 1440} ngày";
 public static string AnswerText(string level) => Span(AnswerMinutes(level));
 static int LevelRank(string level) => level switch { "KhanCap" => 2, "Gap" => 1, _ => 0 };
 public const int MaxOffers = 3;
 public static readonly (string Key, string Label)[] CommitmentStates = [("Cho", "Chờ thực hiện"), ("CoSoBao", "Cơ sở báo đã làm"), ("DaNhan", "Khách đã nhận"), ("ChuaNhan", "Khách chưa nhận"), ("Huy", "Không còn cần")];
 public static string CommitmentLabel(string k) => CommitmentStates.FirstOrDefault(x => x.Key == k).Label ?? k;
 public static string OfferLabel(string k) => ProviderAnswers.FirstOrDefault(x => x.Key == k).Label ?? k;
 public static string OfferState(string k) => k switch { "Cho" => "Chờ khách trả lời", "ChapNhan" => "Khách chấp nhận", "TuChoi" => "Khách từ chối", _ => "Hết hiệu lực" };
 static string Money(decimal? v) => Labels.Money(v);

 static bool NeedsPlan(TinhHuongPhatSinh i, bool hasLinks) => i.MaYeuCau != null || i.MatChoO || i.MatDichVu || (i.TreLichPhut ?? 0) > 0 || hasLinks;

 // ---------- Diem nghiem trong ----------
 static DateTime LocalNow(DateTime utc) => Local(utc);

 /// <summary>Tinh diem va cac yeu to tu du lieu hien tai (khong ghi).</summary>
 static async Task<(SeverityView Severity, CascadeResult? Cascade)> Evaluate(AppDbContext db, TinhHuongPhatSinh i, DateTime now, DateOnly today)
 {
  var cascade = await Cascade(db, i, now, today);
  var people = (await PeopleOf(db, i.MaKeHoach)).Count;
  var factors = new List<SeverityFactor>();
  if (i.NguyHiem)
  {
   factors.Add(new("Nguy hiểm đến người (bị thương, bị đe dọa, mất liên lạc)", 100));
   return (new(100, "KhanCap", factors), cascade);
  }
  var n = Math.Max(1, i.SoNguoiAnhHuong ?? 1); var total = Math.Max(people, n);
  factors.Add(new($"{n}/{total} người trong chuyến bị ảnh hưởng", (int)Math.Round(20.0 * n / total)));
  // Thoi gian toi luc bi anh huong gan nhat.
  var local = LocalNow(now); double? hours = null;
  void At(DateTime when) { var h = Math.Max(0, (when - local).TotalHours); if (hours == null || h < hours) hours = h; }
  YeuCauDatDichVu? booking = i.MaYeuCau == null ? null : await db.YeuCauDatDichVu.AsNoTracking().SingleOrDefaultAsync(y => y.MaYeuCau == i.MaYeuCau);
  if (booking != null && (booking.NgayKetThuc ?? booking.NgayBatDau) >= today) At(booking.NgayBatDau <= today ? local : booking.NgayBatDau.ToDateTime(new TimeOnly(8, 0)));
  var linked = await (from l in db.TinhHuongHoatDong.AsNoTracking() join a in db.HoatDongLichTrinh.AsNoTracking() on l.MaHoatDong equals a.MaHoatDong
                      where l.MaTinhHuong == i.MaTinhHuong && l.QuyetDinh == null && a.Ngay >= today select new { a.Ngay, a.Gio }).ToListAsync();
  foreach (var a in linked) At(a.Ngay.ToDateTime(a.Gio ?? new TimeOnly(8, 0)));
  if (cascade != null) foreach (var c in cascade.Problems) At(cascade.Day.ToDateTime(c.Expected));
  var restored = await db.Set<YeuCauThayThe>().AsNoTracking().Where(r => r.MaTinhHuong == i.MaTinhHuong).Join(db.YeuCauDatDichVu.AsNoTracking(), r => r.MaYeuCau, y => y.MaYeuCau, (r, y) => y.TrangThai)
   .AnyAsync(t => t == TrangThaiYeuCau.DaXacNhan || t == TrangThaiYeuCau.ChoKiemTra || t == TrangThaiYeuCau.HoanThanh || t == TrangThaiYeuCau.ThucHienMotPhan);
  if (i.MatChoO && !restored) At(today.ToDateTime(new TimeOnly(20, 0)) < local ? local : today.ToDateTime(new TimeOnly(20, 0)));
  if (hours is double hh) factors.Add(hh < 3 ? new("Bị ảnh hưởng trong 3 giờ tới", 25) : hh < 24 ? new("Bị ảnh hưởng trong 24 giờ tới", 15) : hh < 72 ? new("Bị ảnh hưởng trong 3 ngày tới", 5) : new("Còn hơn 3 ngày mới bị ảnh hưởng", 0));
  if (i.MatChoO) factors.Add(restored ? new("Đã có chỗ ở thay thế", 0) : new("Mất chỗ ở đêm nay", 25));
  var money = (i.ThietHai ?? 0) + (i.MatDichVu && booking != null ? booking.ChiPhiDuKien ?? 0 : 0);
  if (money > 0) factors.Add(new("Thiệt hại khoảng " + Money(money), money >= 5_000_000 ? 15 : money >= 1_000_000 ? 10 : 5));
  var late = await db.Set<NhatKySuCo>().AnyAsync(l => l.MaTinhHuong == i.MaTinhHuong && l.Loai == "TraLoiTre")
   || await db.Set<BuocXuLySuCo>().AnyAsync(s => s.MaTinhHuong == i.MaTinhHuong && s.VaiTro == "NhaCungCap" && s.TrangThai == "Cho" && s.HanChot < now);
  if (late) factors.Add(new("Cơ sở trả lời trễ hạn", 10));
  if (cascade != null && cascade.Problems.Count > 0) factors.Add(new($"{cascade.Problems.Count} hoạt động sau đó bị trễ hoặc lỡ", Math.Min(15, cascade.Problems.Count * 5)));
  var score = Math.Clamp(factors.Sum(f => f.Points), 0, 100);
  return (new(score, score >= 40 ? "Gap" : "Thuong", factors), cascade);
 }

 /// <summary>
 /// Tinh lai diem va muc do, ghi lai neu doi. Muc tang thi rut ngan cac han dang chay (khong keo dai khi muc giam: han da hua giu nguyen)
 /// va bao cac ben. Dat han "phai co phuong an" khi su co can phuong an ma chua co.
 /// </summary>
 static async Task<SeverityView> Reassess(AppDbContext db, IThongBaoService notifications, TinhHuongPhatSinh i, DateTime now, DateOnly today, long actor, string viewer)
 {
  var (sev, _) = await Evaluate(db, i, now, today);
  var old = i.MucDo;
  i.DiemNghiemTrong = sev.Score;
  if (sev.Level != old)
  {
   i.MucDo = sev.Level;
   var why = string.Join("; ", sev.Factors.Where(f => f.Points > 0).OrderByDescending(f => f.Points).Take(3).Select(f => f.Label.ToLowerInvariant()));
   db.Add(new NhatKySuCo { MaTinhHuong = i.MaTinhHuong, MaNguoi = actor > 0 ? actor : null, VaiTro = actor > 0 ? viewer : "HeThong", Loai = "MucDo", ThoiDiem = now,
    NoiDung = Cut($"Mức độ {LevelLabel(old).ToLowerInvariant()} → {LevelLabel(sev.Level).ToLowerInvariant()}" + (why.Length > 0 ? ": " + why : "") + ".", 1000) });
   if (LevelRank(sev.Level) > LevelRank(old))
   {
    var answerBy = now.AddMinutes(AnswerMinutes(sev.Level));
    var tightened = false;
    foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == i.MaTinhHuong && s.HanhDong == "TraLoiCoSo" && s.TrangThai == "Cho").ToListAsync())
     if (s.HanChot == null || s.HanChot > answerBy) { s.HanChot = answerBy; s.DaCanhBao = false; tightened = true; }
    if (i.ThoiDiemCoPhuongAn == null && i.HanPhuongAn is DateTime hp && hp > now.AddMinutes(PlanMinutes(sev.Level))) { i.HanPhuongAn = now.AddMinutes(PlanMinutes(sev.Level)); i.MucNhacHan = (byte)(i.MucNhacHan & ~3); }
    if (i.DaChuyenCap && i.PhanXu == null && i.HanKetLuan is DateTime hk && hk > now.AddMinutes(RulingMinutes(sev.Level))) { i.HanKetLuan = now.AddMinutes(RulingMinutes(sev.Level)); i.MucNhacHan = (byte)(i.MucNhacHan & ~12); }
    var head = $"Sự cố chuyển mức {LevelLabel(sev.Level).ToLowerInvariant()}.";
    foreach (var p in await PeopleOf(db, i.MaKeHoach)) if (p != actor) notifications.Tao(p, "SuCo", head, Url(i.MaTinhHuong));
    if (tightened && await ProviderOf(db, i.MaYeuCau) is long pa) notifications.Tao(pa, "SuCo", head + $" Hạn trả lời rút còn {AnswerText(sev.Level)}.", Url(i.MaTinhHuong));
   }
   else
   {
    // Muc giam (vd bao nham nguy hiem): han tinh lai tu luc bat dau theo muc moi, khong giu han gat cua muc cu.
    foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == i.MaTinhHuong && s.HanhDong == "TraLoiCoSo" && s.TrangThai == "Cho").ToListAsync())
    {
     var from = await db.Set<NhatKySuCo>().Where(l => l.MaTinhHuong == i.MaTinhHuong && l.Loai == "TuChoi").MaxAsync(l => (DateTime?)l.ThoiDiem) ?? i.ThoiDiemGhiNhan;
     var by = from.AddMinutes(AnswerMinutes(sev.Level));
     if (s.HanChot < by) { s.HanChot = by; s.DaCanhBao = false; s.DaNhac = false; }
    }
    if (i.ThoiDiemCoPhuongAn == null && i.HanPhuongAn is DateTime hp && hp < i.ThoiDiemGhiNhan.AddMinutes(PlanMinutes(sev.Level))) { i.HanPhuongAn = i.ThoiDiemGhiNhan.AddMinutes(PlanMinutes(sev.Level)); i.MucNhacHan = (byte)(i.MucNhacHan & ~3); }
    if (i.DaChuyenCap && i.PhanXu == null && i.ThoiDiemChuyenCap is DateTime ec && i.HanKetLuan < ec.AddMinutes(RulingMinutes(sev.Level))) { i.HanKetLuan = ec.AddMinutes(RulingMinutes(sev.Level)); i.MucNhacHan = (byte)(i.MucNhacHan & ~12); }
   }
  }
  // Khong dat han chot cho nguoi trong chuyen: nguoi dang gap su co lo viec cua minh, nen tang chi giup va nhac co so.
  await EnsureCheckIn(db, notifications, i, now, actor);
  i.ThoiDiemCapNhat = now;
  return sev;
 }

 static async Task<long?> ProviderOf(AppDbContext db, long? bookingId) => bookingId == null ? null :
  await (from y in db.YeuCauDatDichVu join s in db.DichVuDuLich on y.MaDichVu equals s.MaDichVu join p in db.NhaCungCapDichVu on s.MaNhaCungCap equals p.MaNhaCungCap
         where y.MaYeuCau == bookingId select (long?)p.MaTaiKhoan).SingleOrDefaultAsync();

 /// <summary>Danh dau da co phuong an (dung dong ho "phai co phuong an").</summary>
 static void HasPlan(TinhHuongPhatSinh i, DateTime now) => i.ThoiDiemCoPhuongAn ??= now;

 // ---------- Anh huong day chuyen ----------
 /// <summary>
 /// Nhom ranh tro lai luc (gio xay ra + so phut tre). Cac hoat dong co gio con lai trong ngay (chua xong, chua bo qua) duoc day lui theo thu tu:
 /// bat dau du kien = max(gio da len lich, luc xong hoat dong truoc + thoi gian di chuyen da ghi). Thoi luong: da ghi, theo Kham pha, hoac 60 phut.
 /// Ket qua: tre (hon 15 phut), lo don (co don da xac nhan, tre hon 30 phut), dong cua (gio mo cua da biet), qua ngay.
 /// Chi tinh cho ngay hom nay: ngay khac khong bi doi tre trong ngay keo theo.
 /// </summary>
 static async Task<CascadeResult?> Cascade(AppDbContext db, TinhHuongPhatSinh i, DateTime now, DateOnly today, ISet<long>? drop = null, IReadOnlyList<long>? order = null)
 {
  var delay = i.TreLichPhut ?? 0;
  if (delay <= 0) return null;
  var happened = Local(i.ThoiDiemXayRa ?? i.ThoiDiemGhiNhan);
  var day = DateOnly.FromDateTime(happened);
  if (day != today) return null;
  var from = TimeOnly.FromDateTime(happened);
  var acts = await db.HoatDongLichTrinh.AsNoTracking().Where(a => a.MaKeHoach == i.MaKeHoach && a.Ngay == day && a.Gio != null && a.HoanThanhLuc == null && a.BoQuaLuc == null).ToListAsync();
  acts = acts.Where(a => a.Gio >= from && (drop == null || !drop.Contains(a.MaHoatDong))).ToList();
  acts = order == null ? acts.OrderBy(a => a.Gio).ThenBy(a => a.ThuTu).ToList()
   : acts.OrderBy(a => order.Contains(a.MaHoatDong) ? 0 : 1).ThenBy(a => order.Contains(a.MaHoatDong) ? order.ToList().IndexOf(a.MaHoatDong) : 0).ThenBy(a => a.Gio).ToList();
  var freeAt = happened.AddMinutes(delay);
  var result = new CascadeResult(day, freeAt, delay, []);
  if (acts.Count == 0) return result;
  var hours = await new PlanCheckService(db).Hours(acts.Where(a => a.MaDichVu != null).Select(a => a.MaDichVu!.Value), acts.Where(a => a.MaDiaDiem != null).Select(a => a.MaDiaDiem!.Value));
  var sIds = acts.Where(a => a.MaDichVu != null).Select(a => a.MaDichVu!.Value).ToList();
  var booked = await db.YeuCauDatDichVu.AsNoTracking().Where(y => y.MaKeHoach == i.MaKeHoach && sIds.Contains(y.MaDichVu) && y.TrangThai == TrangThaiYeuCau.DaXacNhan && y.NgayBatDau <= day && (y.NgayKetThuc ?? y.NgayBatDau) >= day)
   .Select(y => new { y.MaYeuCau, y.MaDichVu }).ToListAsync();
  var cursor = freeAt; var slots = acts.Select(a => a.Gio!.Value).OrderBy(t => t).ToList(); var k = 0;
  foreach (var a in acts)
  {
   // Sap lai thu tu: hoat dong nhan khung gio theo thu tu moi (nhu nut sap lai cua lich trinh).
   var planned = order == null ? a.Gio!.Value : slots[k]; k++;
   var oh = PlanCheckService.HoursOf(hours, a.MaDichVu, a.MaDiaDiem);
   var dur = a.ThoiLuongPhut ?? oh?.Duration ?? 60;
   var start = day.ToDateTime(planned);
   var earliest = cursor.AddMinutes(order == null ? a.DiChuyenTruocPhut ?? 0 : 0);
   var expected = earliest > start ? earliest : start;
   var late = (int)Math.Round((expected - start).TotalMinutes);
   var end = expected.AddMinutes(dur); cursor = end;
   var bk = a.MaDichVu == null ? null : booked.FirstOrDefault(b => b.MaDichVu == a.MaDichVu);
   string status; string? note = null;
   if (DateOnly.FromDateTime(expected) > day || end > day.ToDateTime(new TimeOnly(23, 30))) { status = "QuaNgay"; note = "không còn kịp trong ngày"; }
   else if (late > 0 && PlanRules.HoursProblem(oh, day, TimeOnly.FromDateTime(expected), dur) is string closed) { status = "Dong"; note = "nơi này " + closed; }
   else if (late > 30 && bk != null) { status = "Lo"; note = $"có thể lỡ giờ đã đặt (đơn #{bk.MaYeuCau})"; }
   else if (late > 15) status = "Tre";
   else status = "Kip";
   result.Items.Add(new(a.MaHoatDong, a.NoiDung, planned, TimeOnly.FromDateTime(expected), late, status, note, bk?.MaYeuCau, bk != null));
  }
  return result;
 }

 public static string CascadeLabel(string s) => s switch { "Kip" => "Kịp", "Tre" => "Trễ", "Lo" => "Có thể lỡ đơn", "Dong" => "Đóng cửa trước khi tới", "QuaNgay" => "Không kịp trong ngày", _ => s };

 // ---------- Phuong an phuc hoi ----------
 async Task<List<RecoveryOption>> BuildOptions(TinhHuongPhatSinh i, KeHoachChuyenDi plan, CascadeResult? cascade, bool replaced)
 {
  var list = new List<RecoveryOption>();
  var now = Clock.BayGioUtc; var today = Clock.HomNay;
  if (cascade != null && cascade.Problems.Count > 0)
  {
   var probs = cascade.Problems;
   var detail = string.Join("; ", probs.Take(4).Select(p => $"“{p.Name}” {p.Planned:HH\\:mm} → {p.Expected:HH\\:mm}"));
   list.Add(new("giu", "Giữ lịch, báo các nơi sẽ đến muộn", detail + (probs.Any(p => p.Booked) ? ". Cơ sở có đơn đặt được báo giờ đến mới." : "."), 0, probs.Count, cascade.TotalLate, "Không phát sinh", []));
   // Bo mot hoat dong khong co don (khong mat phi) de cac hoat dong sau kip.
   RecoveryOption? best = null;
   foreach (var c in cascade.Items.Where(x => !x.Booked))
   {
    var after = await Cascade(db, i, now, today, new HashSet<long> { c.ActivityId });
    if (after == null) continue;
    var opt = new RecoveryOption("bo:" + c.ActivityId, $"Bỏ “{c.Name}” để kịp phần còn lại",
     after.Problems.Count == 0 ? "Các hoạt động còn lại trong ngày đều kịp." : $"Còn {after.Problems.Count} hoạt động bị trễ, tổng {after.TotalLate} phút.",
     1, after.Problems.Count, after.TotalLate, "Không mất phí (không có đơn đặt)", []);
    if (best == null || opt.Rank < best.Rank) best = opt;
   }
   if (best != null && best.Problems < probs.Count) list.Add(best);
   // Doi mot hoat dong khong co don sang ngay khac it viec nhat.
   var move = probs.Where(p => !p.Booked).OrderByDescending(p => p.LateMinutes).FirstOrDefault();
   if (move != null && await QuietDay(i.MaKeHoach, plan, today.AddDays(1)) is DateOnly to)
   {
    var after = await Cascade(db, i, now, today, new HashSet<long> { move.ActivityId });
    if (after != null) list.Add(new($"doi:{move.ActivityId}:{to:yyyyMMdd}", $"Dời “{move.Name}” sang {to:dd/MM}",
     $"Ngày {to:dd/MM} ít việc nhất trong chuyến. " + (after.Problems.Count == 0 ? "Hôm nay các hoạt động còn lại đều kịp." : $"Hôm nay còn {after.Problems.Count} hoạt động bị trễ."),
     0, after.Problems.Count, after.TotalLate, "Không mất phí (không có đơn đặt)", []));
   }
   // Sap lai thu tu cac diem con lai theo duong di ngan nhat.
   if (cascade.Items.Count >= 3)
   {
    try
    {
     using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
     var route = await Resolve<PlanBoardService>().Route(i.MaKeHoach, cascade.Day.DayNumber - plan.NgayBatDau.DayNumber + 1, "bike", cts.Token, remaining: true);
     if (route.Suggest is RouteSuggestDto sg && sg.Order.Count >= 2)
     {
      var after = await Cascade(db, i, now, today, null, sg.Order);
      if (after != null)
      {
       // Di chuyen sau khi sap lai: dung tong thoi gian tiet kiem cua tuyen moi (uoc tinh), chia deu khong can thiet; tru thang vao tong tre.
       var late = Math.Max(0, after.TotalLate - (int)sg.SavedMinutes);
       list.Add(new("sap", "Sắp lại thứ tự các điểm còn lại", $"Đi theo thứ tự {string.Join(" → ", sg.Names.Take(5))}; bớt khoảng {sg.SavedMinutes:0} phút di chuyển.",
        0, after.Problems.Count(p => p.LateMinutes > sg.SavedMinutes), late, "Không phát sinh", [], true));
      }
     }
    }
    catch (Exception e) when (e is BusinessException or OperationCanceledException or HttpRequestException) { /* khong tinh duoc tuyen: bo qua phuong an nay */ }
   }
  }
  // Hoat dong ngay sau bi anh huong, chua quyet dinh: doi sang ngay khac (co don thi gui de nghi doi, cho co so dong y).
  var linked = await (from l in db.TinhHuongHoatDong.AsNoTracking() join a in db.HoatDongLichTrinh.AsNoTracking() on l.MaHoatDong equals a.MaHoatDong
                      where l.MaTinhHuong == i.MaTinhHuong && l.QuyetDinh == null && a.Ngay > today select a).OrderBy(a => a.Ngay).Take(2).ToListAsync();
  foreach (var a in linked)
  {
   if (await QuietDay(i.MaKeHoach, plan, today.AddDays(1), a.Ngay) is not DateOnly to) continue;
   var bk = await BookingFor(a);
   var who = bk == null ? null : await (from s in db.DichVuDuLich join p in db.NhaCungCapDichVu on s.MaNhaCungCap equals p.MaNhaCungCap where s.MaDichVu == bk.MaDichVu select p.TenDonVi).FirstOrDefaultAsync();
   list.Add(new($"doi:{a.MaHoatDong}:{to:yyyyMMdd}", $"Dời “{a.NoiDung}” từ {a.Ngay:dd/MM} sang {to:dd/MM}",
    bk == null ? "Đổi ngay trong lịch trình." : $"Gửi {who} đề nghị đổi ngày cho đơn #{bk.MaYeuCau}; đơn giữ ngày cũ đến khi cơ sở chấp nhận.",
    0, 0, 0, bk == null ? "Không mất phí" : "Không mất phí nếu cơ sở đồng ý", who == null ? [] : [who]));
  }
  // Thay dich vu: gui yeu cau khan toi 3 co so gan nhat cung loai.
  if (i.MaYeuCau != null && (i.MatDichVu || i.MatChoO || i.LoaiTinhHuong is "DichVuCoVanDe" or "LuuTruCoVanDe") && !replaced)
  {
   var (alts, _, _, _) = await FindAlternatives(i);
   var sent = await db.Set<YeuCauThayThe>().AsNoTracking().Where(r => r.MaTinhHuong == i.MaTinhHuong).Join(db.YeuCauDatDichVu.AsNoTracking(), r => r.MaYeuCau, y => y.MaYeuCau, (r, y) => y.MaDichVu).ToListAsync();
   var top = alts.Where(x => !sent.Contains(x.ServiceId)).Take(MaxReplacements).ToList();
   if (top.Count > 0)
   {
    var prices = top.Where(x => x.Price != null).Select(x => x.Price!.Value).ToList();
    list.Add(new("thay", $"Thay bằng cơ sở gần: gửi yêu cầu khẩn tới {top.Count} nơi",
     string.Join("; ", top.Select(x => x.Provider + (x.Km != null ? $" ({x.Km} km)" : ""))) + ". Cơ sở xác nhận trước nhận khách, các yêu cầu còn lại tự rút.",
     0, 0, 0, prices.Count == 0 ? "Giá theo cơ sở báo" : "Giá tham khảo " + (prices.Min() == prices.Max() ? Money(prices.Min()) : Money(prices.Min()) + " – " + Money(prices.Max())), ["Cơ sở mới xác nhận"]));
   }
  }
  var ordered = list.OrderBy(o => o.Rank).ThenBy(o => o.Key).ToList();
  return ordered;
 }

 /// <summary>Ngay trong chuyen (tu ngay cho truoc, khac ngay tranh) co it hoat dong nhat; null khi khong con ngay nao.</summary>
 async Task<DateOnly?> QuietDay(long planId, KeHoachChuyenDi plan, DateOnly from, DateOnly? avoid = null)
 {
  if (from > plan.NgayKetThuc) return null;
  var counts = await db.HoatDongLichTrinh.AsNoTracking().Where(a => a.MaKeHoach == planId && a.Ngay >= from && a.Ngay <= plan.NgayKetThuc).GroupBy(a => a.Ngay).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
  DateOnly? best = null; var bestN = int.MaxValue;
  for (var d = from; d <= plan.NgayKetThuc; d = d.AddDays(1)) { if (d == avoid) continue; var n = counts.GetValueOrDefault(d); if (n < bestN) { best = d; bestN = n; } }
  return best;
 }

 /// <summary>Chon mot phuong an: tinh lai danh sach (du lieu co the da doi), thuc hien cac thao tac cua phuong an, ghi phuong an hien hanh.</summary>
 public async Task ApplyOption(long id, string? key)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến chọn phương án.", 403);
  var now = Clock.BayGioUtc; var today = Clock.HomNay;
  var cascade = await Cascade(db, a.I, now, today);
  var options = await BuildOptions(a.I, a.Plan, cascade, await Replaced(id));
  var opt = options.FirstOrDefault(o => o.Key == key) ?? throw new BusinessException("Phương án không còn phù hợp (lịch hoặc tình hình đã thay đổi). Tải lại trang để xem phương án mới.", 409);
  var parts = opt.Key.Split(':');
  string done;
  // Lan dau phuong an doi lich: luu lich hien tai lam v1 de xem truoc/sau va khoi phuc.
  if (parts[0] is "bo" or "sap") await EnsureBaseVersion(db, a.I.MaKeHoach, id, UserId, now);
  switch (parts[0])
  {
   case "giu":
    var late = cascade!.Problems.Where(p => p.Booked).ToList();
    await Execute(async () =>
    {
     foreach (var p in late)
      if (await ProviderAccountOfBooking(p.BookingId) is long pa)
       notifications.Tao(pa, "SuCo", $"Khách của đơn #{p.BookingId} gặp sự cố, dự kiến đến muộn khoảng {p.LateMinutes} phút (khoảng {p.Expected:HH\\:mm} thay vì {p.Planned:HH\\:mm}).", "/Bookings/Detail/" + p.BookingId);
     foreach (var l in await db.TinhHuongHoatDong.Where(x => x.MaTinhHuong == id && x.QuyetDinh == null).ToListAsync()) l.QuyetDinh = "Giu";
    });
    done = late.Count > 0 ? $"Giữ lịch; đã báo {late.Count} cơ sở giờ đến mới." : "Giữ lịch.";
    break;
   case "bo":
    var bo = long.Parse(parts[1]);
    await Execute(async () =>
    {
     var act = await db.HoatDongLichTrinh.SingleAsync(x => x.MaHoatDong == bo && x.MaKeHoach == a.I.MaKeHoach);
     act.BoQuaLuc = now;
     var link = await db.TinhHuongHoatDong.SingleOrDefaultAsync(x => x.MaTinhHuong == id && x.MaHoatDong == bo);
     if (link == null) { link = new TinhHuongHoatDong { MaTinhHuong = id, MaHoatDong = bo }; db.Add(link); }
     link.QuyetDinh = "Huy"; link.GhiChu = "Theo phương án phục hồi";
    });
    done = opt.Title + ": đã đánh dấu bỏ qua trong lịch hôm nay.";
    break;
   case "doi":
    var act0 = long.Parse(parts[1]); var to = DateOnly.ParseExact(parts[2], "yyyyMMdd");
    if (!await db.TinhHuongHoatDong.AnyAsync(x => x.MaTinhHuong == id && x.MaHoatDong == act0))
     await Execute(async () => { db.Add(new TinhHuongHoatDong { MaTinhHuong = id, MaHoatDong = act0 }); await Task.CompletedTask; });
    await Activity(id, act0, "Doi", to, "Theo phương án phục hồi");
    done = opt.Title + ".";
    break;
   case "sap":
    var route = await Resolve<PlanBoardService>().Route(a.I.MaKeHoach, cascade!.Day.DayNumber - a.Plan.NgayBatDau.DayNumber + 1, "bike", CancellationToken.None, remaining: true);
    Require(route.Suggest != null, "Không còn gợi ý thứ tự ngắn hơn. Tải lại trang.", 409);
    await Resolve<PlanBoardService>().Reorder(a.I.MaKeHoach, new RouteReorderInput { Day = route.Day, Order = route.Suggest!.Order });
    done = opt.Title + ": " + string.Join(" → ", route.Suggest.Names) + ".";
    break;
   case "thay":
    var (alts, _, _, _) = await FindAlternatives(a.I);
    var sent = await db.Set<YeuCauThayThe>().AsNoTracking().Where(r => r.MaTinhHuong == id).Join(db.YeuCauDatDichVu.AsNoTracking(), r => r.MaYeuCau, y => y.MaYeuCau, (r, y) => y.MaDichVu).ToListAsync();
    var picks = alts.Where(x => !sent.Contains(x.ServiceId)).Take(MaxReplacements).Select(x => $"{x.ServiceId}:{x.BranchId}").ToList();
    var n = await RequestReplacements(id, picks);
    done = $"Đã gửi yêu cầu thay thế khẩn tới {n} cơ sở.";
    break;
   default: throw new BusinessException("Phương án không hợp lệ.", 400);
  }
  await Execute(async () =>
  {
   var i = await db.TinhHuongPhatSinh.SingleAsync(x => x.MaTinhHuong == id);
   foreach (var old in await db.PhuongAnXuLy.Where(p => p.MaTinhHuong == id && p.LaHienHanh).ToListAsync()) old.LaHienHanh = false;
   await db.SaveChangesAsync();
   db.PhuongAnXuLy.Add(new PhuongAnXuLy { MaTinhHuong = id, NoiDung = Cut(opt.Title + " — " + opt.Detail, 1000), ThoiDiemChon = now, LaHienHanh = true });
   HasPlan(i, now);
   Log(id, a.Viewer, "PhuongAn", "Chọn phương án: " + done);
   Tell(await TripPeople(i.MaKeHoach), "Đã chọn phương án phục hồi: " + Cut(done, 160), id);
   await db.SaveChangesAsync();
   if (parts[0] is "bo" or "sap") await SnapshotVersion(db, i.MaKeHoach, id, "Phương án: " + opt.Title, UserId, now);
   await Reassess(db, notifications, i, now, today, UserId, a.Viewer);
  });
 }

 async Task<bool> Replaced(long id) => await db.Set<YeuCauThayThe>().AsNoTracking().Where(r => r.MaTinhHuong == id).Join(db.YeuCauDatDichVu.AsNoTracking(), r => r.MaYeuCau, y => y.MaYeuCau, (r, y) => y.TrangThai)
  .AnyAsync(t => t == TrangThaiYeuCau.DaXacNhan || t == TrangThaiYeuCau.ChoKiemTra || t == TrangThaiYeuCau.HoanThanh || t == TrangThaiYeuCau.ThucHienMotPhan);

 /// <summary>Thong tin dot 1 cho trang su co.</summary>
 async Task<IncidentInsight> Insight(TinhHuongPhatSinh i, KeHoachChuyenDi plan, string viewer, bool open)
 {
  var now = Clock.BayGioUtc; var today = Clock.HomNay;
  var (sev, cascade) = await Evaluate(db, i, now, today);
  var options = open && viewer is "NguoiGap" or "DiCung" ? await BuildOptions(i, plan, cascade, await Replaced(i.MaTinhHuong)) : [];
  var offers = await db.Set<DeXuatCoSo>().AsNoTracking().Where(o => o.MaTinhHuong == i.MaTinhHuong).OrderBy(o => o.MaDeXuat).ToListAsync();
  var commits = await db.Set<CamKetSuCo>().AsNoTracking().Where(c => c.MaTinhHuong == i.MaTinhHuong).OrderBy(c => c.MaCamKet).ToListAsync();
  string? affected = null;
  if (i.MaNguoiGap is long g && g != i.MaNguoiBao) affected = await db.HoSoNguoiDung.AsNoTracking().Where(p => p.MaTaiKhoan == g).Select(p => p.TenHienThi).FirstOrDefaultAsync() ?? "Thành viên";
  var chosen = await db.PhuongAnXuLy.AsNoTracking().Where(p => p.MaTinhHuong == i.MaTinhHuong && p.LaHienHanh).FirstOrDefaultAsync();
  return new(sev, cascade, options, offers, commits, affected, MaxOffers - offers.Count, chosen);
 }

 // ---------- Cap nhat tac dong ----------
 public async Task UpdateImpact(long id, IncidentImpactInput x)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến cập nhật tác động.", 403);
  CheckImpact(x.DelayMinutes, x.Loss, x.People);
  await Execute(async () =>
  {
   var i = a.I; var before = ImpactText(i);
   i.NguyHiem = x.Danger; i.MatChoO = x.LostStay; i.MatDichVu = x.LostService; i.TreLichPhut = x.DelayMinutes is > 0 ? x.DelayMinutes : null;
   i.ThietHai = x.Loss is > 0 ? Math.Round(x.Loss.Value) : null; i.SoNguoiAnhHuong = x.People;
   var after = ImpactText(i);
   if (after == before) return;
   Log(id, a.Viewer, "TacDong", "Cập nhật tác động: " + after);
   await db.SaveChangesAsync();
   await Reassess(db, notifications, i, Clock.BayGioUtc, Clock.HomNay, UserId, a.Viewer);
  });
 }

 /// <summary>Bam "tre 30/60/120 phut": tinh tu bay gio, tinh lai cac hoat dong con lai hom nay va cac phuong an xep lai.</summary>
 public async Task SetDelay(long id, int minutes)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến báo trễ.", 403);
  Require(minutes is >= 0 and <= 1440, "Số phút trễ từ 0 đến 1440.", 422);
  await Execute(async () =>
  {
   var i = a.I; var now = Clock.BayGioUtc;
   i.TreLichPhut = minutes > 0 ? minutes : null; i.ThoiDiemXayRa = now;
   Log(id, a.Viewer, "TacDong", minutes > 0 ? $"Báo trễ khoảng {minutes} phút tính từ {When(now)}." : "Báo đã hết trễ.");
   await db.SaveChangesAsync();
   await Reassess(db, notifications, i, now, Clock.HomNay, UserId, a.Viewer);
  });
 }

 void CheckImpact(int? delay, decimal? loss, int? people)
 {
  Require(delay is null or (>= 0 and <= 1440), "Số phút trễ từ 0 đến 1440.", 422);
  Require(loss is null or (>= 0 and <= 10_000_000_000), "Thiệt hại không hợp lệ.", 422);
  Require(people is null or (>= 1 and <= 100), "Số người bị ảnh hưởng từ 1 đến 100.", 422);
 }

 public static string ImpactText(TinhHuongPhatSinh i)
 {
  var p = new List<string>();
  if (i.NguyHiem) p.Add("nguy hiểm đến người");
  if (i.MatChoO) p.Add("mất chỗ ở đêm nay");
  if (i.MatDichVu) p.Add("không dùng được dịch vụ đã đặt");
  if (i.TreLichPhut is int d && d > 0) p.Add($"trễ lịch khoảng {d} phút");
  if (i.ThietHai is decimal m && m > 0) p.Add("thiệt hại khoảng " + Labels.Money(m));
  if (i.SoNguoiAnhHuong is int n) p.Add($"{n} người bị ảnh hưởng");
  return p.Count == 0 ? "chưa ghi tác động" : string.Join(", ", p);
 }

 // ---------- De xuat co cau truc cua co so ----------
 public async Task SendOffer(long id, string? kind, string? text, decimal? amount, string? method, DateTime? due, long? serviceId = null, decimal? newPrice = null)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer == "NhaCungCap", "Chỉ cơ sở cung cấp dịch vụ gửi đề xuất.", 403);
  Require(a.I.PhanXu == null, "Quản trị viên đã kết luận sự cố này.", 409);
  Require(ProviderAnswers.Any(x => x.Key == kind), "Chọn loại đề xuất.", 422);
  var t = (text ?? "").Trim();
  Require(t.Length is >= 10 and <= 500, kind == "KhongDongY" ? "Nêu lý do và căn cứ (10–500 ký tự)." : "Nói rõ sẽ làm gì (10–500 ký tự).", 422);
  var now = Clock.BayGioUtc;
  DateTime? dueUtc = due is DateTime d ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(d, DateTimeKind.Unspecified), Vn) : null;
  if (kind != "KhongDongY") Require(dueUtc is DateTime u && u > now && u <= now.AddDays(30), "Chọn thời hạn thực hiện, sau bây giờ và trong 30 ngày.", 422);
  if (kind == "HoanTien") Require(amount is > 0 and <= 10_000_000_000, "Nhập số tiền hoàn.", 422);
  var m = string.IsNullOrWhiteSpace(method) ? null : Cut(method.Trim(), 100);
  if (kind == "HoanTien") Require(m != null, "Ghi cách hoàn tiền (chuyển khoản, tiền mặt tại quầy…).", 422);
  // Doi phong/dich vu: chon dich vu khac cua chinh co so (hoac giu dich vu, chi doi gia); khach dong y thi don tu doi.
  string? newName = null;
  if (kind == "DoiDichVu")
  {
   var current = await db.YeuCauDatDichVu.AsNoTracking().Where(y => y.MaYeuCau == a.I.MaYeuCau).Select(y => new { y.MaDichVu, y.DichVuDuLich.MaNhaCungCap }).SingleAsync();
   if (serviceId is long sid && sid != current.MaDichVu)
   {
    newName = await db.DichVuDuLich.AsNoTracking().Where(x => x.MaDichVu == sid && x.MaNhaCungCap == current.MaNhaCungCap && x.TrangThaiCongBo == TrangThaiCongBo.DaDuyet).Select(x => x.TenDichVu).SingleOrDefaultAsync();
    Require(newName != null, "Chọn một dịch vụ đang mở của cơ sở.", 422);
   }
   else serviceId = null;
   Require(newPrice is null or (>= 0 and <= 10_000_000_000), "Giá mới không hợp lệ.", 422);
  }
  else { serviceId = null; newPrice = null; }
  await Execute(async () =>
  {
   var offers = await db.Set<DeXuatCoSo>().Where(o => o.MaTinhHuong == id).ToListAsync();
   Require(offers.All(o => o.TrangThai != "Cho"), "Đề xuất trước đang chờ khách trả lời.", 409);
   Require(!offers.Any(o => o.TrangThai == "ChapNhan"), "Khách đã chấp nhận một đề xuất; hãy thực hiện như đã hẹn.", 409);
   Require(offers.Count < MaxOffers, $"Đã gửi đủ {MaxOffers} đề xuất.", 409);
   var o = new DeXuatCoSo { MaTinhHuong = id, MaNguoiGui = UserId, Loai = kind!, NoiDung = t, SoTien = kind == "HoanTien" ? Math.Round(amount!.Value) : null, CachHoan = kind == "HoanTien" ? m : null,
    HanThucHien = kind == "KhongDongY" ? null : dueUtc, TrangThai = "Cho", ThoiDiemGui = now, MaDichVuMoi = serviceId, ChiPhiMoi = newPrice is decimal np ? Math.Round(np) : null };
   db.Add(o);
   var summary = OfferSummary(o) + (newName != null ? $" · đổi sang “{newName}”" : "");
   foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "TraLoiCoSo" && s.TrangThai == "Cho").ToListAsync())
   { s.TrangThai = "Xong"; s.KetQua = Cut(summary, 500); s.MaNguoiLam = UserId; s.ThoiDiemXong = now; }
   if (kind != "KhongDongY") HasPlan(a.I, now);
   Log(id, "NhaCungCap", "DeXuat", $"Đề xuất lần {offers.Count + 1}: {summary}");
   Tell(await TripPeople(a.I.MaKeHoach), "Cơ sở gửi đề xuất: " + Cut(summary, 140) + " Chấp nhận hoặc từ chối trên trang sự cố.", id);
   if (a.I.MaQuanTriXuLy is long ad) notifications.Tao(ad, "SuCo", "Cơ sở gửi đề xuất trong sự cố đang xem xét.", Url(id));
   await Advance(a.I, "NhaCungCap");
  });
 }

 public static string OfferSummary(DeXuatCoSo o) => OfferLabel(o.Loai) + ": " + o.NoiDung
  + (o.SoTien != null ? $" · {Labels.Money(o.SoTien)}" : "") + (o.ChiPhiMoi != null ? $" · giá mới của đơn {Labels.Money(o.ChiPhiMoi)}" : "") + (o.CachHoan != null ? $" ({o.CachHoan})" : "") + (o.HanThucHien != null ? $" · hạn {When(o.HanThucHien)}" : "");

 /// <summary>Khach chap nhan (thanh cam ket) hoac tu choi (co so gui de xuat khac; het luot hoac co so khong dong y thi chuyen quan tri vien).</summary>
 public async Task DecideOffer(long id, long offerId, bool accept, string? reason)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến trả lời đề xuất.", 403);
  var r = (reason ?? "").Trim();
  Require(r.Length <= 500, "Lý do tối đa 500 ký tự.", 422);
  if (!accept && r.Length == 0) r = "Khách chưa đồng ý với đề xuất này.";
  await Execute(async () =>
  {
   var o = await db.Set<DeXuatCoSo>().SingleOrDefaultAsync(x => x.MaDeXuat == offerId && x.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy đề xuất.", 404);
   Require(o.TrangThai == "Cho", "Đề xuất này đã được trả lời.", 409);
   var now = Clock.BayGioUtc; o.ThoiDiemTraLoi = now;
   var pa = await ProviderAccountOfBooking(a.I.MaYeuCau);
   var accStep = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "ChapNhan" && s.TrangThai == "Cho").FirstOrDefaultAsync();
   if (accept)
   {
    o.TrangThai = "ChapNhan";
    if (accStep != null) { accStep.TrangThai = "Xong"; accStep.KetQua = Cut("Chấp nhận: " + OfferSummary(o), 500); accStep.MaNguoiLam = UserId; accStep.ThoiDiemXong = now; }
    Log(id, a.Viewer, "ChapNhan", "Chấp nhận đề xuất: " + OfferSummary(o));
    if (o.Loai == "DoiDichVu") await ApplyServiceChange(a.I, o, id, a.Viewer);
    if (pa is long p1) notifications.Tao(p1, "SuCo", "Khách chấp nhận đề xuất" + (o.Loai != "KhongDongY" ? $"; hãy thực hiện trước {When(o.HanThucHien)}." : "."), Url(id));
   }
   else
   {
    o.TrangThai = "TuChoi"; o.LyDoTuChoi = r;
    var used = await db.Set<DeXuatCoSo>().CountAsync(x => x.MaTinhHuong == id);
    Log(id, a.Viewer, "TuChoi", "Từ chối đề xuất: " + r);
    if (o.Loai == "KhongDongY" || used >= MaxOffers)
    {
     if (accStep != null) { accStep.TrangThai = "Xong"; accStep.KetQua = Cut("Không đồng ý: " + r, 500); accStep.MaNguoiLam = UserId; accStep.ThoiDiemXong = now; }
     var why = o.Loai == "KhongDongY" ? "Cơ sở không đồng ý với phản ánh; khách không chấp nhận: " + r : $"Khách đã từ chối {used} đề xuất của cơ sở: " + r;
     await EscalateCore(a.I, why, now);
     if (pa is long p2) notifications.Tao(p2, "SuCo", "Khách không chấp nhận; quản trị viên sẽ xem xét.", Url(id));
    }
    else
    {
     var order = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id).MaxAsync(s => (int?)s.ThuTu) ?? 0;
     db.Add(NewStep(id, order + 1, $"Cơ sở gửi đề xuất khác (lần {used + 1}/{MaxOffers})", "Khách đã từ chối: " + Cut(r, 300), true, "NhaCungCap", "TraLoiCoSo", AnswerMinutes(a.I.MucDo), now));
     if (pa is long p3) notifications.Tao(p3, "SuCo", $"Khách từ chối đề xuất: {Cut(r, 120)} Gửi đề xuất khác trong {AnswerText(a.I.MucDo)} (còn {MaxOffers - used} lần).", Url(id));
    }
   }
   await Advance(a.I, a.Viewer);
  });
 }

 /// <summary>Ten dich vu moi trong cac de xuat doi dich vu cua su co (trang cua khach).</summary>
 public async Task<Dictionary<long, string>> SwapNames(long id)
 {
  var ids = await db.Set<DeXuatCoSo>().AsNoTracking().Where(o => o.MaTinhHuong == id && o.MaDichVuMoi != null).Select(o => o.MaDichVuMoi!.Value).Distinct().ToListAsync();
  return ids.Count == 0 ? [] : await db.DichVuDuLich.AsNoTracking().Where(x => ids.Contains(x.MaDichVu)).ToDictionaryAsync(x => x.MaDichVu, x => x.TenDichVu);
 }

 /// <summary>Dich vu dang mo cua co so (de co so chon khi de xuat doi phong/dich vu), dich vu cua don dung dau.</summary>
 public async Task<List<(long Id, string Name, decimal? Price)>> SwapServices(TinhHuongPhatSinh i)
 {
  if (i.MaYeuCau == null) return [];
  var provider = await db.YeuCauDatDichVu.AsNoTracking().Where(y => y.MaYeuCau == i.MaYeuCau).Select(y => new { y.MaDichVu, y.DichVuDuLich.MaNhaCungCap }).SingleAsync();
  var rows = await db.DichVuDuLich.AsNoTracking().Where(x => x.MaNhaCungCap == provider.MaNhaCungCap && x.TrangThaiCongBo == TrangThaiCongBo.DaDuyet)
   .OrderBy(x => x.MaDichVu == provider.MaDichVu ? 0 : 1).ThenBy(x => x.TenDichVu).Take(50).Select(x => new { x.MaDichVu, x.TenDichVu, x.GiaThamKhao }).ToListAsync();
  return rows.Select(x => (x.MaDichVu, x.TenDichVu, x.GiaThamKhao)).ToList();
 }

 /// <summary>
 /// Khach dong y doi phong/dich vu: don chuyen sang dich vu moi (va gia moi neu co), cac hoat dong trong lich dung dich vu cu trong ngay cua don
 /// chuyen theo. Khong doi trang thai don: don van da xac nhan.
 /// </summary>
 async Task ApplyServiceChange(TinhHuongPhatSinh i, DeXuatCoSo o, long id, string viewer)
 {
  if (i.MaYeuCau == null || (o.MaDichVuMoi == null && o.ChiPhiMoi == null)) return;
  var bk = await db.YeuCauDatDichVu.SingleAsync(y => y.MaYeuCau == i.MaYeuCau);
  var parts = new List<string>();
  if (o.MaDichVuMoi is long sid && sid != bk.MaDichVu)
  {
   var old = bk.MaDichVu; var to = bk.NgayKetThuc ?? bk.NgayBatDau;
   var name = await db.DichVuDuLich.AsNoTracking().Where(x => x.MaDichVu == sid).Select(x => x.TenDichVu).SingleAsync();
   bk.MaDichVu = sid;
   var acts = await db.HoatDongLichTrinh.Where(h => h.MaKeHoach == i.MaKeHoach && h.MaDichVu == old && h.Ngay >= bk.NgayBatDau && h.Ngay <= to).ToListAsync();
   foreach (var h in acts) h.MaDichVu = sid;
   parts.Add($"đổi sang “{name}”" + (acts.Count > 0 ? $", {acts.Count} hoạt động trong lịch đổi theo" : ""));
  }
  if (o.ChiPhiMoi is decimal price && price != bk.ChiPhiDuKien) { parts.Add($"giá {Labels.Money(bk.ChiPhiDuKien)} → {Labels.Money(price)}"); bk.ChiPhiDuKien = price; }
  if (parts.Count == 0) return;
  bk.ThoiDiemPhanHoi = Clock.BayGioUtc;
  Log(id, viewer, "DoiDon", $"Đơn #{bk.MaYeuCau} đã cập nhật: {string.Join("; ", parts)}.");
 }

 /// <summary>
 /// Khach xac nhan tien hoan cua de xuat da chap nhan. Da nhan: don ghi so tien da hoan; chon tru vao chia tien thi them khoan hoan
 /// (nguoi bam giu tien, chia deu cho moi nguoi trong chuyen). Chua nhan: chuyen quan tri vien xem xet.
 /// </summary>
 public async Task ConfirmRefund(long id, long offerId, bool received, bool split)
 {
  var a = await Open(id);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến xác nhận tiền hoàn.", 403);
  var now = Clock.BayGioUtc;
  await Execute(async () =>
  {
   var o = await db.Set<DeXuatCoSo>().SingleOrDefaultAsync(x => x.MaDeXuat == offerId && x.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy đề xuất.", 404);
   Require(o.Loai == "HoanTien" && o.TrangThai == "ChapNhan" && o.SoTien is > 0, "Đề xuất này không phải hoàn tiền đã đồng ý.", 409);
   Require(o.XacNhanNhan != "DaNhan", "Đã xác nhận nhận tiền rồi.", 409);
   var pa = await ProviderAccountOfBooking(a.I.MaYeuCau);
   o.ThoiDiemXacNhan = now;
   if (received)
   {
    o.XacNhanNhan = "DaNhan";
    var bk = await db.YeuCauDatDichVu.Include(y => y.DichVuDuLich).SingleAsync(y => y.MaYeuCau == a.I.MaYeuCau);
    bk.SoTienDaHoan = (bk.SoTienDaHoan ?? 0) + o.SoTien!.Value;
    var note = $"Đã nhận {Labels.Money(o.SoTien)} tiền hoàn của đơn #{bk.MaYeuCau}";
    if (split)
    {
     var people = (await TripPeople(a.I.MaKeHoach)).Distinct().ToList();
     if (people.Count >= 2)
     {
      var e = new GroupExpense { PlanId = a.I.MaKeHoach, PaidBy = UserId, Title = Cut("Hoàn tiền: " + bk.DichVuDuLich.TenDichVu, 200), Amount = o.SoTien.Value, SpentOn = Clock.HomNay,
       CreatedBy = UserId, CreatedAt = now, IsRefund = true, IncidentId = id, MaLuotGui = Guid.NewGuid() };
      db.Add(e); await db.SaveChangesAsync();
      var shares = TripSplitService.EqualShares(o.SoTien.Value, people.Count);
      for (var k = 0; k < people.Count; k++) db.Add(new GroupExpenseShare { ExpenseId = e.Id, AccountId = people[k], Share = shares[k] });
      note += $", trừ vào chia tiền cho {people.Count} người";
     }
    }
    Log(id, a.Viewer, "HoanTien", note + ".");
    if (pa is long p1) notifications.Tao(p1, "SuCo", $"Khách xác nhận đã nhận {Labels.Money(o.SoTien)} tiền hoàn.", Url(id));
   }
   else
   {
    RequireOpen(a.I);
    Require(a.I.PhanXu == null && !a.I.DaChuyenCap, "Quản trị viên đang xem xét sự cố này.", 409);
    o.XacNhanNhan = "ChuaNhan";
    Log(id, a.Viewer, "HoanTien", $"Khách báo chưa nhận {Labels.Money(o.SoTien)} tiền hoàn cơ sở đã hứa.");
    await EscalateCore(a.I, $"Cơ sở hứa hoàn {Labels.Money(o.SoTien)} trước {When(o.HanThucHien)} nhưng khách báo chưa nhận.", now);
    if (pa is long p2) notifications.Tao(p2, "SuCo", $"Khách báo chưa nhận {Labels.Money(o.SoTien)} tiền hoàn; quản trị viên sẽ xem xét.", Url(id));
   }
  });
 }

 // ---------- So cam ket ----------
 /// <summary>Co so bao da thuc hien cam ket; khach duoc hoi xac nhan.</summary>
 public async Task CommitmentDone(long id, long commitId, string? note)
 {
  var a = await Open(id);
  Require(a.Viewer == "NhaCungCap", "Chỉ cơ sở báo đã thực hiện.", 403);
  var t = (note ?? "").Trim(); Require(t.Length <= 500, "Tối đa 500 ký tự.", 422);
  await Execute(async () =>
  {
   var c = await db.Set<CamKetSuCo>().SingleOrDefaultAsync(x => x.MaCamKet == commitId && x.MaTinhHuong == id && x.MaBenThucHien == UserId) ?? throw new BusinessException("Không tìm thấy cam kết.", 404);
   Require(c.TrangThai == "Cho", "Cam kết này đã được cập nhật.", 409);
   c.TrangThai = "CoSoBao"; c.ThoiDiemCoSoBao = Clock.BayGioUtc; if (t.Length > 0) c.GhiChu = t;
   Log(id, "NhaCungCap", "CamKet", "Cơ sở báo đã thực hiện: " + c.NoiDung + (t.Length > 0 ? " — " + t : ""));
   Tell(await TripPeople(a.I.MaKeHoach), "Cơ sở báo đã thực hiện cam kết: " + Cut(c.NoiDung, 120) + " Xác nhận đã nhận hoặc chưa.", id);
  });
 }

 /// <summary>Khach xac nhan da nhan hoac chua nhan. Chua nhan: mo lai su co neu da dong, bao co so va quan tri vien, ghi vao ho so co so.</summary>
 public async Task CommitmentAnswer(long id, long commitId, bool received, string? note)
 {
  var a = await Open(id);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến xác nhận.", 403);
  var t = (note ?? "").Trim(); Require(t.Length <= 500, "Tối đa 500 ký tự.", 422);
  if (!received) Require(t.Length >= 5, "Nói rõ chưa nhận được gì.", 422);
  await Execute(async () =>
  {
   var c = await db.Set<CamKetSuCo>().SingleOrDefaultAsync(x => x.MaCamKet == commitId && x.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy cam kết.", 404);
   Require(c.TrangThai is "Cho" or "CoSoBao", "Cam kết này đã được xác nhận.", 409);
   var now = Clock.BayGioUtc;
   if (!received) Require(c.TrangThai == "CoSoBao" || c.Han <= now, $"Chưa đến hạn ({When(c.Han)}). Có thể nhắn cơ sở trong mục cập nhật.", 409);
   c.TrangThai = received ? "DaNhan" : "ChuaNhan"; c.ThoiDiemKhachTraLoi = now; if (t.Length > 0) c.GhiChu = t;
   var i = a.I;
   if (received)
   {
    Log(id, a.Viewer, "CamKet", "Đã nhận: " + c.NoiDung + (t.Length > 0 ? " — " + t : ""));
    notifications.Tao(c.MaBenThucHien, "SuCo", "Khách xác nhận đã nhận: " + Cut(c.NoiDung, 120), Url(id));
   }
   else
   {
    Log(id, a.Viewer, "CamKet", "Chưa nhận: " + c.NoiDung + " — " + t);
    if (c.Nguon == "PhanXu") i.CoSoKhongThucHien = true;
    if (!IsOpen(i)) { i.GiaiDoan = "KhacPhuc"; i.ThoiDiemDong = null; i.ThoiDiemChoXacNhan = null; i.KieuDong = null; Log(id, a.Viewer, "MoLai", "Mở lại vì cơ sở chưa thực hiện cam kết."); }
    notifications.Tao(c.MaBenThucHien, "SuCo", "Khách báo chưa nhận được: " + Cut(c.NoiDung, 100) + ". Việc này được ghi vào hồ sơ xử lý sự cố của cơ sở.", Url(id));
    foreach (var ad in await Admins()) notifications.Tao(ad, "SuCo", "Cơ sở không thực hiện cam kết trong sự cố: " + Cut(c.NoiDung, 120), Url(id));
    if (c.Nguon == "DeXuat") await EscalateCore(i, "Cơ sở không thực hiện cam kết: " + c.NoiDung + " — " + t, now);
   }
   await db.SaveChangesAsync();
   await AdvanceCore(db, notifications, i, now, UserId, a.Viewer);
  });
 }

 // ---------- Quy tac nen (goi trong Sweep) ----------
 /// <summary>
 /// Han theo muc: canh bao khi con 20% thoi gian, bao khi qua han (co so tra loi, phai co phuong an, quan tri vien ket luan);
 /// cam ket den han thi hoi khach; ket luan cua quan tri vien den han ma co so chua bao lam thi ghi khong thuc hien;
 /// tinh lai diem nghiem trong (thoi gian toi luc bi anh huong giam dan).
 /// </summary>
 static async Task SweepAdvanced(AppDbContext db, IThongBaoService notifications, DateTime now, DateOnly today, List<long> admins, CancellationToken token)
 {
  // Co so: con 20% thoi gian tra loi.
  var answering = await (from s in db.Set<BuocXuLySuCo>() join i in db.TinhHuongPhatSinh on s.MaTinhHuong equals i.MaTinhHuong
                         where s.TrangThai == "Cho" && s.VaiTro == "NhaCungCap" && s.HanhDong == "TraLoiCoSo" && !s.DaCanhBao && s.HanChot > now && (i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan")
                         select new { S = s, I = i }).Take(100).ToListAsync(token);
  foreach (var x in answering.Where(x => (x.S.HanChot!.Value - now).TotalMinutes <= AnswerMinutes(x.I.MucDo) * 0.2))
  {
   x.S.DaCanhBao = true;
   if (await ProviderOf(db, x.I.MaYeuCau) is long pa) notifications.Tao(pa, "SuCo", $"Còn {Math.Max(1, (int)(x.S.HanChot!.Value - now).TotalMinutes)} phút để gửi đề xuất cho sự cố của khách.", Url(x.I.MaTinhHuong));
  }
  var open = await db.TinhHuongPhatSinh.Where(i => i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan").OrderBy(i => i.MaTinhHuong).Take(200).ToListAsync(token);
  foreach (var i in open)
  {
   // Phai co phuong an.
   if (i.ThoiDiemCoPhuongAn == null && i.HanPhuongAn is DateTime hp)
   {
    if ((i.MucNhacHan & 2) == 0 && hp <= now)
    {
     i.MucNhacHan |= 3;
     LogSystem(db, i.MaTinhHuong, "QuaHan", "Quá hạn mà chưa có phương án (đề xuất của cơ sở, phương án phục hồi hoặc chỗ thay thế).", now);
     foreach (var p in await PeopleOf(db, i.MaKeHoach)) notifications.Tao(p, "SuCo", "Sự cố đã quá hạn mà chưa có phương án. Chọn một phương án phục hồi gợi ý hoặc nhờ quản trị viên.", Url(i.MaTinhHuong));
     if (await ProviderOf(db, i.MaYeuCau) is long pa) notifications.Tao(pa, "SuCo", "Quá hạn: khách vẫn chưa có phương án cho sự cố với dịch vụ của bạn.", Url(i.MaTinhHuong));
    }
    else if ((i.MucNhacHan & 1) == 0 && (hp - now).TotalMinutes <= PlanMinutes(i.MucDo) * 0.2 && hp > now)
    {
     i.MucNhacHan |= 1;
     var reporter = i.MaNguoiBao ?? await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.MaKeHoach == i.MaKeHoach).Select(p => p.MaTaiKhoan).SingleAsync(token);
     notifications.Tao(reporter, "SuCo", $"Sắp hết hạn có phương án ({When(hp)}). Xem các phương án gợi ý trên trang sự cố.", Url(i.MaTinhHuong));
    }
   }
   // Quan tri vien ket luan.
   if (i.DaChuyenCap && i.PhanXu == null && i.HanKetLuan is DateTime hk)
   {
    if ((i.MucNhacHan & 8) == 0 && hk <= now)
    {
     i.MucNhacHan |= 12;
     LogSystem(db, i.MaTinhHuong, "QuaHan", "Quá hạn quản trị viên kết luận.", now);
     foreach (var ad in admins) notifications.Tao(ad, "SuCo", "QUÁ HẠN kết luận tranh chấp sự cố (" + LevelLabel(i.MucDo).ToLowerInvariant() + ").", Url(i.MaTinhHuong));
    }
    else if ((i.MucNhacHan & 4) == 0 && hk > now && (hk - now).TotalMinutes <= RulingMinutes(i.MucDo) * 0.2)
    {
     i.MucNhacHan |= 4;
     foreach (var ad in i.MaQuanTriXuLy is long h ? [h] : admins) notifications.Tao(ad, "SuCo", $"Sắp hết hạn kết luận tranh chấp ({When(hk)}).", Url(i.MaTinhHuong));
    }
   }
  }
  // Cam ket den han.
  var due = await db.Set<CamKetSuCo>().Where(c => (c.TrangThai == "Cho" || c.TrangThai == "CoSoBao") && !c.DaHoi && c.Han <= now).Take(100).ToListAsync(token);
  foreach (var c in due)
  {
   c.DaHoi = true;
   var i = await db.TinhHuongPhatSinh.SingleAsync(x => x.MaTinhHuong == c.MaTinhHuong, token);
   var reporter = i.MaNguoiBao ?? await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.MaKeHoach == i.MaKeHoach).Select(p => p.MaTaiKhoan).SingleAsync(token);
   LogSystem(db, i.MaTinhHuong, "CamKet", "Đến hạn cam kết: " + c.NoiDung + (c.TrangThai == "Cho" ? " (cơ sở chưa báo đã làm)." : "."), now);
   notifications.Tao(reporter, "SuCo", "Đến hạn cam kết của cơ sở: " + Cut(c.NoiDung, 100) + ". Bạn đã nhận chưa?", Url(i.MaTinhHuong));
   if (c.TrangThai == "Cho") notifications.Tao(c.MaBenThucHien, "SuCo", "Đã đến hạn cam kết: " + Cut(c.NoiDung, 100) + ". Thực hiện và bấm “Đã thực hiện”.", Url(i.MaTinhHuong));
   if (c.Nguon == "PhanXu" && c.TrangThai == "Cho")
   {
    i.CoSoKhongThucHien = true; i.ThoiDiemCapNhat = now;
    foreach (var ad in admins) notifications.Tao(ad, "SuCo", "Cơ sở không thực hiện kết luận đúng hạn: xem xét tạm đình chỉ.", Url(i.MaTinhHuong));
   }
  }
  await db.SaveChangesAsync(token);
  foreach (var i in open) await Reassess(db, notifications, i, now, today, 0, "HeThong");
 }
}

public sealed class IncidentImpactInput
{
 public bool Danger { get; set; }
 public bool LostStay { get; set; }
 public bool LostService { get; set; }
 public int? DelayMinutes { get; set; }
 public decimal? Loss { get; set; }
 public int? People { get; set; }
}
