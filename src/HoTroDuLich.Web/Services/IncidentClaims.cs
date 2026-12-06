using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

/// <summary>Mot loai giay to bao hiem can: ten, xin o dau, luu y gap (xin ngay tai cho, han 24 gio...).</summary>
public sealed record ClaimDoc(string Key, string Label, string Where, string? Urgent = null);
public sealed record ClaimFileView(ChungTuSuCo File, string By);
public sealed record ClaimItem(ClaimDoc Doc, List<ClaimFileView> Files);
/// <summary>Ho so bao hiem cua mot su co: danh muc giay to theo tinh huong, tep da co cua tung loai, thong tin hop dong (chi nguoi gap thay so hop dong).</summary>
public sealed record ClaimPage(TinhHuongPhatSinh Incident, KeHoachChuyenDi Plan, string Viewer, string Title, string Person, string? Insurer, string? PolicyNumber,
 string? Hotline, List<ClaimItem> Items, List<NhatKySuCo> Log)
{
 public int Have => Items.Count(x => x.Files.Count > 0);
 public bool CanUpload => Viewer is "NguoiGap" or "DiCung";
}

/// <summary>
/// Danh muc giay to bao hiem du lich theo tinh huong. Cac hang bao hiem du lich (MSIG, Tokio Marine, Liberty, Chubb, AIG) deu doi chung tu goc theo
/// loai ton that; nen tang chi nhac dung giay can xin ngay tai cho (luc con xin duoc) va gom anh theo danh muc, khong thay hang tham dinh.
/// </summary>
public static class IncidentClaims
{
 public const int MaxFiles = 24;

 static readonly Dictionary<string, ClaimDoc> D = new ClaimDoc[]
 {
  new("trinhbao", "Giấy xác nhận trình báo của công an", "Công an phường, xã nơi xảy ra. Mang CCCD hoặc hộ chiếu.", "Xin ngay hôm nay: có hãng yêu cầu trình báo trong 24 giờ."),
  new("dsdo", "Danh sách đồ bị mất và giá trị ước tính", "Tự ghi ra giấy hoặc điện thoại rồi chụp lại."),
  new("hoadonmua", "Hóa đơn mua hoặc ảnh đồ đã mất", "Hóa đơn điện tử trong email, ảnh cũ trong điện thoại."),
  new("giayto", "CCCD hoặc hộ chiếu, giấy chứng nhận bảo hiểm", "Ảnh hai mặt giấy tờ tùy thân và giấy chứng nhận do hãng gửi."),
  new("bienbanhanhly", "Biên bản hành lý thất lạc, hư hỏng", "Quầy hành lý của hãng tại sân bay, nhà xe hoặc lễ tân khách sạn.", "Xin trước khi rời sân bay, bến xe."),
  new("giaykham", "Giấy khám, chẩn đoán của bác sĩ", "Bệnh viện, phòng khám đã khám cho bạn."),
  new("hoadonvienphi", "Hóa đơn viện phí, biên lai thu tiền", "Quầy thu ngân bệnh viện, phòng khám."),
  new("donthuoc", "Đơn thuốc và hóa đơn mua thuốc", "Bác sĩ kê đơn; nhà thuốc in hóa đơn."),
  new("ravien", "Giấy ra viện, giấy chuyển viện", "Khoa điều trị, nếu phải nằm viện hoặc chuyển viện."),
  new("ve", "Vé, thẻ lên máy bay hoặc vé xe", "Email đặt vé, ứng dụng của hãng."),
  new("xacnhantre", "Xác nhận trễ hoặc hủy chuyến của hãng", "Quầy hãng hoặc email của hãng, có giờ dự kiến và giờ thực tế.", "Xin tại quầy khi chuyến bị trễ, hủy."),
  new("xacnhanhuy", "Tin nhắn, email cơ sở hủy hoặc không nhận khách", "Chụp màn hình tin nhắn, email, đơn trên website."),
  new("hoadonthaythe", "Hóa đơn chỗ ở, dịch vụ thay thế", "Nơi bạn ở hoặc dùng thay; xin hóa đơn có tên và ngày."),
  new("hoadonphatsinh", "Hóa đơn chi phí phát sinh", "Ăn, ở, đi lại thêm vì sự cố; xin hóa đơn hoặc chụp biên lai."),
  new("anhhientruong", "Ảnh hiện trường, tin nhắn, chuyển khoản", "Ảnh nơi xảy ra, thiệt hại, tin nhắn hoặc biên lai chuyển tiền cho kẻ lừa."),
 }.ToDictionary(x => x.Key);

 static List<ClaimDoc> L(params string[] keys) => keys.Select(k => D[k]).ToList();

 /// <summary>Giay to theo tinh huong cu the; su co cu chua co tinh huong cu the thi theo loai. Rong = tinh huong khong lien quan bao hiem.</summary>
 public static List<ClaimDoc> For(string? situation, string type) => (situation ?? type) switch
 {
  "matvi" => L("trinhbao", "dsdo", "hoadonmua", "giayto"),
  "matgiayto" => L("trinhbao", "giayto", "hoadonphatsinh"),
  "matdt" => L("trinhbao", "hoadonmua", "giayto"),
  "matdo" => L("trinhbao", "bienbanhanhly", "dsdo", "hoadonmua", "ve", "giayto"),
  "lua" => L("trinhbao", "anhhientruong", "dsdo", "giayto"),
  "quayroi" => L("trinhbao", "anhhientruong"),
  "om" or "chanthuong" or "ngodoc" or "chich" or "duoinuoc" or "omnhom" or "SucKhoeCaNhan" => L("giaykham", "hoadonvienphi", "donthuoc", "ravien", "giayto"),
  "dangtre" or "xekhongden" or "tourhuy" or "DiChuyenGapSuCo" => L("ve", "xacnhantre", "hoadonphatsinh", "giayto"),
  "matphong" => L("xacnhanhuy", "hoadonthaythe", "hoadonphatsinh", "giayto"),
  "thoitiet" or "thientai" => L("xacnhantre", "ve", "hoadonphatsinh", "giayto"),
  "xehong" => L("hoadonphatsinh", "anhhientruong"),
  "MatGiayToTaiSan" => L("trinhbao", "dsdo", "hoadonmua", "giayto"),
  _ => []
 };

 public static ClaimDoc? Doc(string key) => D.GetValueOrDefault(key);
}

public sealed partial class IncidentCaseService
{
 async Task<(Access A, List<ClaimDoc> Docs)> ClaimAccess(long id, bool tracking)
 {
  var a = await Open(id, tracking);
  Require(a.Viewer is "NguoiGap" or "DiCung" or "QuanTri", "Chỉ người trong chuyến xem được hồ sơ bảo hiểm.", 403);
  var docs = IncidentClaims.For(a.I.TinhHuongCuThe, a.I.LoaiTinhHuong);
  Require(docs.Count > 0, "Sự cố này không cần hồ sơ bảo hiểm.", 404);
  return (a, docs);
 }

 /// <summary>So loai giay to cua su co va so loai da co tep: hien tren the "Ho so bao hiem" cua trang su co.</summary>
 public async Task<(List<ClaimDoc> Docs, Dictionary<string, int> Counts)> ClaimSummary(TinhHuongPhatSinh i)
 {
  var docs = IncidentClaims.For(i.TinhHuongCuThe, i.LoaiTinhHuong);
  if (docs.Count == 0) return (docs, []);
  var counts = await db.Set<ChungTuSuCo>().AsNoTracking().Where(c => c.MaTinhHuong == i.MaTinhHuong).GroupBy(c => c.LoaiGiayTo).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
  return (docs, counts);
 }

 public async Task<ClaimPage> Claim(long id)
 {
  var (a, docs) = await ClaimAccess(id, false);
  var i = a.I;
  var files = await db.Set<ChungTuSuCo>().AsNoTracking().Where(c => c.MaTinhHuong == id).OrderBy(c => c.Id).ToListAsync();
  var ids = files.Select(f => f.MaNguoiTai).Append(i.MaNguoiGap ?? i.MaNguoiBao ?? a.Plan.MaTaiKhoan).Distinct().ToList();
  var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => ids.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
  var person = i.MaNguoiGap ?? i.MaNguoiBao ?? a.Plan.MaTaiKhoan;
  // So hop dong la thong tin rieng: chi nguoi gap su co thay; nguoi di cung chi thay ten hang va hotline.
  var ins = await db.Set<HoSoYTe>().AsNoTracking().Where(x => x.MaTaiKhoan == person).Select(x => new { x.BaoHiemHang, x.BaoHiemSoHopDong, x.BaoHiemHotline }).FirstOrDefaultAsync();
  var self = person == UserId;
  var items = docs.Select(d => new ClaimItem(d, files.Where(f => f.LoaiGiayTo == d.Key).Select(f => new ClaimFileView(f, f.MaNguoiTai == UserId ? "Bạn" : names.GetValueOrDefault(f.MaNguoiTai, "Người trong chuyến"))).ToList())).ToList();
  var log = await db.Set<NhatKySuCo>().AsNoTracking().Where(l => l.MaTinhHuong == id).OrderBy(l => l.ThoiDiem).ThenBy(l => l.Id).Take(60).ToListAsync();
  var title = IncidentSituations.Get(i.TinhHuongCuThe)?.Label ?? DanhMuc.Ten(i.LoaiTinhHuong);
  return new(i, a.Plan, a.Viewer, title, names.GetValueOrDefault(person, "Người gặp sự cố"), ins?.BaoHiemHang, self ? ins?.BaoHiemSoHopDong : null, ins?.BaoHiemHotline, items, log);
 }

 /// <summary>Them anh hoac PDF cho mot loai giay to; sua cung duoc khi su co da dong (ho so bao hiem thuong nop sau chuyen di).</summary>
 public async Task AddClaimFiles(long id, string? doc, List<IFormFile> files)
 {
  var (a, docs) = await ClaimAccess(id, false);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến thêm được chứng từ.", 403);
  var d = docs.FirstOrDefault(x => x.Key == doc) ?? throw new BusinessException("Chọn loại giấy tờ.", 422);
  var list = files.Where(f => f.Length > 0).ToList();
  Require(list.Count > 0, "Chọn ảnh hoặc tệp PDF.", 422);
  var have = await db.Set<ChungTuSuCo>().CountAsync(c => c.MaTinhHuong == id);
  Require(have + list.Count <= IncidentClaims.MaxFiles, $"Hồ sơ tối đa {IncidentClaims.MaxFiles} tệp.", 422);
  var now = Clock.BayGioUtc;
  await Execute(async () =>
  {
   var stored = await StoreFiles(list);
   foreach (var s in stored) db.Add(new ChungTuSuCo { MaTinhHuong = id, LoaiGiayTo = d.Key, TenTep = Cut(s.Name, 200), DuongDan = s.Path, KieuTep = s.Type, MaNguoiTai = UserId, ThoiDiemTai = now });
   Log(id, a.Viewer, "BangChung", $"Thêm {stored.Count} tệp vào hồ sơ bảo hiểm: {d.Label}.");
   foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "AnhBangChung" && s.TrangThai == "Cho").ToListAsync())
   { s.TrangThai = "Xong"; s.MaNguoiLam = UserId; s.ThoiDiemXong = now; s.KetQua = "Đã có chứng từ trong hồ sơ bảo hiểm."; }
  });
 }

 /// <summary>Xoa tep chup nham: chi nguoi da tai len xoa duoc. Nhat ky van ghi lai viec xoa.</summary>
 public async Task RemoveClaimFile(long id, long fileId)
 {
  var (a, _) = await ClaimAccess(id, false);
  await Execute(async () =>
  {
   var f = await db.Set<ChungTuSuCo>().SingleOrDefaultAsync(c => c.Id == fileId && c.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy tệp.", 404);
   Require(f.MaNguoiTai == UserId, "Chỉ người tải tệp lên mới xóa được.", 403);
   db.Remove(f);
   Log(id, a.Viewer, "BangChung", $"Xóa một tệp khỏi hồ sơ bảo hiểm: {IncidentClaims.Doc(f.LoaiGiayTo)?.Label ?? f.LoaiGiayTo}.");
  });
 }

 public async Task<(string Path, string Type, string Name)> ClaimFile(long id, long fileId)
 {
  await ClaimAccess(id, false);
  var f = await db.Set<ChungTuSuCo>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == fileId && c.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy tệp.", 404);
  return (f.DuongDan, f.KieuTep switch { "pdf" => "application/pdf", "png" => "image/png", _ => "image/jpeg" }, f.TenTep);
 }
}
