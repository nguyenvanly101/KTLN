using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

// ---------- Diem tin cay co so ----------
/// <summary>Diem tin cay 0-100 cua co so khi xu ly su co. Enough = du so ca de tinh vao xep hang (it ca thi trung tinh).</summary>
public sealed record ProviderTrust(int Score, int Incidents, int Answered, int OnTimePercent, int? FirstOfferMinutes, int Decided, int AcceptPercent, int Promises, int Broken, int Reviewed, int AtFault)
{
 public const int Min = 3;
 public bool Enough => Incidents >= Min;
 public string Label => !Enough ? "Chưa đủ dữ liệu" : Score >= 80 ? "Tin cậy cao" : Score >= 60 ? "Khá" : Score >= 40 ? "Cần theo dõi" : "Thấp";
 public bool Low => Enough && Score < 50;
}

/// <summary>Diem tin cay co so tinh tu cac su co that: dung de xep thu tu goi y noi thay the va hien tren trang nha cung cap.</summary>
public sealed partial class IncidentCaseService
{
 /// <summary>
 /// Diem 0-100: tra loi dung han 30, thoi gian toi de xuat dau tien 20 (60 phut tron diem, 24 gio ve 0), ty le khach chap nhan de xuat 20,
 /// cam ket khong giu 15, loi theo ket luan 15. Phan chua co du lieu tinh nua diem (trung tinh).
 /// </summary>
 public static async Task<Dictionary<long, ProviderTrust>> TrustScores(AppDbContext db, ICollection<long> providers, DateTime now)
 {
  var result = new Dictionary<long, ProviderTrust>();
  var wanted = providers.Distinct().ToList();
  if (wanted.Count == 0) return result;
  var incidents = await (from i in db.TinhHuongPhatSinh.AsNoTracking() where i.MaYeuCau != null
                         join y in db.YeuCauDatDichVu.AsNoTracking() on i.MaYeuCau equals y.MaYeuCau
                         join s in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals s.MaDichVu
                         where wanted.Contains(s.MaNhaCungCap)
                         select new { s.MaNhaCungCap, i.MaTinhHuong, i.ThoiDiemGhiNhan, i.LoiCoSo }).ToListAsync();
  var ids = incidents.Select(i => i.MaTinhHuong).ToList();
  var answers = await db.Set<BuocXuLySuCo>().AsNoTracking().Where(s => ids.Contains(s.MaTinhHuong) && s.HanhDong == "TraLoiCoSo" && s.HanChot != null && (s.TrangThai == "Xong" || s.HanChot < now))
   .Select(s => new { s.MaTinhHuong, OnTime = s.TrangThai == "Xong" && s.ThoiDiemXong <= s.HanChot && s.KetQua != "Theo phân xử của quản trị viên." }).ToListAsync();
  var offers = await db.Set<DeXuatCoSo>().AsNoTracking().Where(o => ids.Contains(o.MaTinhHuong)).Select(o => new { o.MaTinhHuong, o.ThoiDiemGui, o.TrangThai }).ToListAsync();
  var promises = await db.Set<CamKetSuCo>().AsNoTracking().Where(c => ids.Contains(c.MaTinhHuong) && c.TrangThai != "Huy").Select(c => new { c.MaTinhHuong, c.TrangThai }).ToListAsync();
  foreach (var p in wanted)
  {
   var mine = incidents.Where(i => i.MaNhaCungCap == p).ToList();
   var set = mine.Select(i => i.MaTinhHuong).ToHashSet();
   var ans = answers.Where(a => set.Contains(a.MaTinhHuong)).ToList();
   var firsts = mine.Select(i => offers.Where(o => o.MaTinhHuong == i.MaTinhHuong).Select(o => (DateTime?)o.ThoiDiemGui).Min() is DateTime f ? (f - i.ThoiDiemGhiNhan).TotalMinutes : (double?)null).Where(m => m != null).Select(m => Math.Max(0, m!.Value)).ToList();
   var decided = offers.Where(o => set.Contains(o.MaTinhHuong) && o.TrangThai is "ChapNhan" or "TuChoi").ToList();
   var prom = promises.Where(c => set.Contains(c.MaTinhHuong)).ToList();
   var reviewed = mine.Count(i => i.LoiCoSo != null); var fault = mine.Count(i => i.LoiCoSo == true);
   var onTime = ans.Count(a => a.OnTime);
   int? firstMin = firsts.Count == 0 ? null : (int)Math.Round(firsts.Average());
   double score =
    (ans.Count == 0 ? 15 : 30.0 * onTime / ans.Count)
    + (firstMin == null ? 10 : 20 * Math.Clamp(1 - (firstMin.Value - 60) / (1440.0 - 60), 0, 1))
    + (decided.Count == 0 ? 10 : 20.0 * decided.Count(o => o.TrangThai == "ChapNhan") / decided.Count)
    + (prom.Count == 0 ? 7.5 : 15.0 * (1 - (double)prom.Count(c => c.TrangThai == "ChuaNhan") / prom.Count))
    + (reviewed == 0 ? 7.5 : 15.0 * (1 - (double)fault / reviewed));
   result[p] = new ProviderTrust((int)Math.Round(score), mine.Count, ans.Count, ans.Count == 0 ? 0 : (int)Math.Round(100.0 * onTime / ans.Count), firstMin,
    decided.Count, decided.Count == 0 ? 0 : (int)Math.Round(100.0 * decided.Count(o => o.TrangThai == "ChapNhan") / decided.Count), prom.Count, prom.Count(c => c.TrangThai == "ChuaNhan"), reviewed, fault);
  }
  return result;
 }

 public async Task<ProviderTrust> TrustFor(long providerId) => (await TrustScores(db, [providerId], Clock.BayGioUtc))[providerId];
}
