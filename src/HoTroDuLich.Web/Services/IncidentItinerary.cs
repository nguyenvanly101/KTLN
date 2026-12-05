using System.Text.Json;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record VersionItem(long Id, DateOnly Day, TimeOnly? Time, int Order, bool Skipped, string Name);
/// <summary>Mot dong so sanh: Change = Doi (doi ngay/gio/thu tu), BoQua, KhoiPhuc (het bo qua), Them, Mat (khong con trong lich), Giu.</summary>
public sealed record VersionDiff(VersionItem? Before, VersionItem? After, string Change);
public sealed record ItineraryPage(TinhHuongPhatSinh Incident, KeHoachChuyenDi Plan, List<PhienBanLichTrinh> Versions, PhienBanLichTrinh? Shown, List<VersionDiff> Diff, bool CanRestore, bool IsLatest, Dictionary<long, string> Who);
public sealed record BranchMember(long Id, string Name);
public sealed record BranchView(NhanhChuyenDi Branch, List<BranchMember> Members, List<HoatDongLichTrinh> Activities);
public sealed record SplitPageView(TinhHuongPhatSinh Incident, KeHoachChuyenDi Plan, List<BranchMember> People, List<BranchView> Branches, List<HoatDongLichTrinh> Shared, List<HoatDongLichTrinh> Before, bool CanEdit, string Viewer);
public sealed record IncidentExtras(int Versions, List<NhanhChuyenDi> Branches, KichBanSuCo? Book, CanhBaoKhuVuc? Alert);
/// <summary>Nhanh de chia tien nhanh cho tung nhom (trang chia tien).</summary>
public sealed record SplitBranchPick(long Id, string Name, bool Merged, List<long> Members);

/// <summary>
/// Dot 3, phia nguoi trong chuyen:
/// - Phien ban lich trinh: lan dau phuong an phuc hoi doi lich thi luu v1 (lich goc), moi lan doi sau do luu phien ban moi (v2, v3...);
///   xem truoc/sau, khoi phuc ban cu (vi du co so tu choi). Hoat dong co don da xac nhan ma ngay trong ban cu nam ngoai ngay cua don thi giu nguyen.
/// - Tach nhom: mot phan o lai, mot phan di tiep tu mot ngay; lich trinh tu ngay do chia theo nhanh, chia tien chon nhanh mot cham.
/// </summary>
public sealed partial class IncidentCaseService
{
 // ================= Phien ban lich trinh =================
 static async Task<string> SnapshotJson(AppDbContext db, long planId) =>
  JsonSerializer.Serialize(await db.HoatDongLichTrinh.AsNoTracking().Where(a => a.MaKeHoach == planId).OrderBy(a => a.Ngay).ThenBy(a => a.ThuTu).ThenBy(a => a.MaHoatDong)
   .Select(a => new VersionItem(a.MaHoatDong, a.Ngay, a.Gio, a.ThuTu, a.BoQuaLuc != null, a.NoiDung)).ToListAsync());

 static List<VersionItem> Items(PhienBanLichTrinh v) => JsonSerializer.Deserialize<List<VersionItem>>(v.DuLieuJson) ?? [];

 /// <summary>Truoc lan doi lich dau tien cua chuyen: luu lich hien tai lam v1.</summary>
 static async Task EnsureBaseVersion(AppDbContext db, long planId, long incident, long? actor, DateTime now)
 {
  if (await db.Set<PhienBanLichTrinh>().AnyAsync(v => v.MaKeHoach == planId)) return;
  db.Add(new PhienBanLichTrinh { MaKeHoach = planId, SoPhienBan = 1, MaTinhHuong = incident, LyDo = $"Lịch trình trước khi xử lý sự cố #{incident}", DuLieuJson = await SnapshotJson(db, planId), MaNguoiTao = actor > 0 ? actor : null, ThoiDiemTao = now });
  await db.SaveChangesAsync();
 }

 /// <summary>Sau khi doi lich: luu phien ban moi neu khac ban cuoi.</summary>
 static async Task SnapshotVersion(AppDbContext db, long planId, long incident, string reason, long? actor, DateTime now)
 {
  var last = await db.Set<PhienBanLichTrinh>().AsNoTracking().Where(v => v.MaKeHoach == planId).OrderByDescending(v => v.SoPhienBan).FirstOrDefaultAsync();
  if (last == null) return;
  var json = await SnapshotJson(db, planId);
  if (json == last.DuLieuJson) return;
  db.Add(new PhienBanLichTrinh { MaKeHoach = planId, SoPhienBan = last.SoPhienBan + 1, MaTinhHuong = incident, LyDo = Cut(reason, 300), DuLieuJson = json, MaNguoiTao = actor > 0 ? actor : null, ThoiDiemTao = now });
  LogSystem(db, incident, "LichTrinh", $"Lưu phiên bản lịch trình v{last.SoPhienBan + 1}: {Cut(reason, 200)}.", now);
  await db.SaveChangesAsync();
 }

 static List<VersionDiff> Compare(List<VersionItem> before, List<VersionItem> after)
 {
  var list = new List<VersionDiff>();
  var old = before.ToDictionary(x => x.Id);
  foreach (var a in after)
  {
   if (!old.TryGetValue(a.Id, out var b)) { list.Add(new(null, a, "Them")); continue; }
   list.Add(new(b, a, b.Skipped != a.Skipped ? (a.Skipped ? "BoQua" : "KhoiPhuc") : b.Day != a.Day || b.Time != a.Time || b.Order != a.Order ? "Doi" : "Giu"));
  }
  foreach (var b in before.Where(b => after.All(a => a.Id != b.Id))) list.Add(new(b, null, "Mat"));
  return list.OrderBy(d => (d.After ?? d.Before)!.Day).ThenBy(d => (d.After ?? d.Before)!.Order).ToList();
 }

 public async Task<ItineraryPage> Versions(long id, int? number)
 {
  var a = await Open(id, false);
  Require(a.Viewer is "NguoiGap" or "DiCung" or "QuanTri", "Không tìm thấy sự cố.", 404);
  var versions = await db.Set<PhienBanLichTrinh>().AsNoTracking().Where(v => v.MaKeHoach == a.I.MaKeHoach).OrderBy(v => v.SoPhienBan).ToListAsync();
  var shown = number == null ? versions.LastOrDefault() : versions.FirstOrDefault(v => v.SoPhienBan == number) ?? throw new BusinessException("Không có phiên bản này.", 404);
  List<VersionDiff> diff = [];
  if (shown != null)
  {
   var prev = versions.LastOrDefault(v => v.SoPhienBan < shown.SoPhienBan);
   diff = Compare(prev == null ? Items(shown) : Items(prev), Items(shown));
  }
  var who = versions.Where(v => v.MaNguoiTao != null).Select(v => v.MaNguoiTao!.Value).Distinct().ToList();
  var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => who.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
  var latest = shown != null && shown.SoPhienBan == versions.Last().SoPhienBan;
  return new(a.I, a.Plan, versions, shown, diff, shown != null && !latest && a.Viewer is "NguoiGap" or "DiCung", latest, names);
 }

 /// <summary>Khoi phuc mot phien ban: dat lai ngay, gio, thu tu, bo qua cua tung hoat dong con trong lich. Hoat dong them sau giu nguyen.</summary>
 public async Task<int> RestoreVersion(long id, int number)
 {
  var a = await Open(id); RoleRequired(Traveler);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến khôi phục được lịch trình.", 403);
  var v = await db.Set<PhienBanLichTrinh>().AsNoTracking().SingleOrDefaultAsync(x => x.MaKeHoach == a.I.MaKeHoach && x.SoPhienBan == number) ?? throw new BusinessException("Không có phiên bản này.", 404);
  var items = Items(v);
  var now = Clock.BayGioUtc; var today = Clock.HomNay;
  var changed = 0; var kept = new List<string>();
  await Execute(async () =>
  {
   var ids = items.Select(x => x.Id).ToList();
   var acts = await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == a.I.MaKeHoach && ids.Contains(x.MaHoatDong)).ToListAsync();
   foreach (var it in items)
   {
    var act = acts.FirstOrDefault(x => x.MaHoatDong == it.Id);
    if (act == null) continue;
    if (act.Ngay == it.Day && act.Gio == it.Time && act.ThuTu == it.Order && (act.BoQuaLuc != null) == it.Skipped) continue;
    if (act.HoanThanhLuc != null) { kept.Add($"“{act.NoiDung}” (đã xong)"); continue; }
    if (act.Ngay != it.Day && await BookingFor(act) is YeuCauDatDichVu bk && bk.TrangThai == TrangThaiYeuCau.DaXacNhan && !(bk.NgayBatDau <= it.Day && (bk.NgayKetThuc ?? bk.NgayBatDau) >= it.Day))
    { kept.Add($"“{act.NoiDung}” (đơn #{bk.MaYeuCau} đã xác nhận ngày {bk.NgayBatDau:dd/MM})"); continue; }
    act.Ngay = it.Day; act.Gio = it.Time; act.ThuTu = Math.Max(1, it.Order);
    act.BoQuaLuc = it.Skipped ? act.BoQuaLuc ?? now : null;
    changed++;
   }
   if (changed > 0) { var plan = await db.KeHoachChuyenDi.SingleAsync(p => p.MaKeHoach == a.I.MaKeHoach); plan.TrangThai = TrangThaiKeHoach.Nhap; plan.ThoiDiemCapNhat = now; }
   Log(id, a.Viewer, "LichTrinh", $"Khôi phục lịch trình theo phiên bản v{number}: đổi lại {changed} hoạt động." + (kept.Count > 0 ? " Giữ nguyên: " + string.Join("; ", kept.Take(5)) + "." : ""));
   await db.SaveChangesAsync();
   await SnapshotVersion(db, a.I.MaKeHoach, id, $"Khôi phục phiên bản v{number}", UserId, now);
   Tell(await TripPeople(a.I.MaKeHoach), $"Lịch trình đã khôi phục theo phiên bản v{number} ({changed} hoạt động).", id);
  });
  return changed;
 }

 public async Task<IncidentExtras> Extras(long id)
 {
  var a = await Open(id, false);
  var versions = a.Viewer == "NhaCungCap" ? 0 : await db.Set<PhienBanLichTrinh>().CountAsync(v => v.MaKeHoach == a.I.MaKeHoach);
  var branches = a.Viewer == "NhaCungCap" ? [] : await db.Set<NhanhChuyenDi>().AsNoTracking().Where(b => b.MaKeHoach == a.I.MaKeHoach).OrderBy(b => b.Id).ToListAsync();
  var alert = a.I.MaCanhBao == null ? null : await db.Set<CanhBaoKhuVuc>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == a.I.MaCanhBao);
  return new(versions, branches, await BookOf(a.I), alert);
 }

 // ================= Tach nhom =================
 async Task<List<BranchMember>> PeopleNames(long planId)
 {
  var ids = await TripPeople(planId);
  var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => ids.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
  return ids.Select(x => new BranchMember(x, names.GetValueOrDefault(x) ?? "Thành viên")).ToList();
 }

 public async Task<SplitPageView> SplitView(long id)
 {
  var a = await Open(id, false);
  Require(a.Viewer is "NguoiGap" or "DiCung" or "QuanTri", "Không tìm thấy sự cố.", 404);
  var people = await PeopleNames(a.I.MaKeHoach);
  var branches = await db.Set<NhanhChuyenDi>().AsNoTracking().Where(b => b.MaKeHoach == a.I.MaKeHoach).OrderBy(b => b.Id).ToListAsync();
  var bids = branches.Select(b => b.Id).ToList();
  var members = await db.Set<ThanhVienNhanh>().AsNoTracking().Where(m => bids.Contains(m.MaNhanh)).ToListAsync();
  var links = await db.Set<HoatDongNhanh>().AsNoTracking().Where(l => bids.Contains(l.MaNhanh)).ToListAsync();
  var acts = await db.HoatDongLichTrinh.AsNoTracking().Where(x => x.MaKeHoach == a.I.MaKeHoach).OrderBy(x => x.Ngay).ThenBy(x => x.ThuTu).ToListAsync();
  var active = branches.Where(b => !b.DaGop).ToList();
  var from = active.Count > 0 ? active.Min(b => b.TuNgay) : DateOnly.MaxValue;
  var views = branches.Select(b => new BranchView(b, members.Where(m => m.MaNhanh == b.Id).Select(m => people.FirstOrDefault(p => p.Id == m.MaTaiKhoan) ?? new BranchMember(m.MaTaiKhoan, "Thành viên")).ToList(),
   acts.Where(x => links.Any(l => l.MaNhanh == b.Id && l.MaHoatDong == x.MaHoatDong)).ToList())).ToList();
  var shared = acts.Where(x => x.Ngay >= from && links.All(l => l.MaHoatDong != x.MaHoatDong)).ToList();
  var before = acts.Where(x => x.Ngay >= Clock.HomNay && x.Ngay < from).ToList();
  return new(a.I, a.Plan, people, views, shared, active.Count == 0 ? acts.Where(x => x.Ngay >= Clock.HomNay).ToList() : before, IsOpen(a.I) && a.Viewer is "NguoiGap" or "DiCung", a.Viewer);
 }

 /// <summary>Tach nhom tu mot ngay: nhanh "o lai" gom nguoi duoc chon, nhanh "di tiep" gom nguoi con lai va mac dinh giu cac hoat dong tu ngay do.</summary>
 public async Task CreateSplit(long id, List<long> stay, DateOnly? from, string? stayName, string? goName)
 {
  var a = await Open(id); RequireOpen(a.I); RoleRequired(Traveler);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến tách nhóm được.", 403);
  var people = await TripPeople(a.I.MaKeHoach);
  Require(people.Count >= 2, "Chuyến chỉ có một người, không cần tách nhóm.", 409);
  var chosen = stay.Distinct().Where(people.Contains).ToList();
  Require(chosen.Count >= 1 && chosen.Count < people.Count, "Chọn ít nhất một người ở lại và ít nhất một người đi tiếp.", 422);
  var today = Clock.HomNay;
  Require(from is DateOnly f && f >= today && f >= a.Plan.NgayBatDau && f <= a.Plan.NgayKetThuc, "Chọn ngày tách trong thời gian chuyến đi, từ hôm nay.", 422);
  Require(!await db.Set<NhanhChuyenDi>().AnyAsync(b => b.MaKeHoach == a.I.MaKeHoach && !b.DaGop), "Chuyến đang tách nhóm. Gộp lại trước khi tách lần khác.", 409);
  var s1 = string.IsNullOrWhiteSpace(stayName) ? "Nhóm ở lại" : Cut(stayName.Trim(), 60);
  var s2 = string.IsNullOrWhiteSpace(goName) ? "Nhóm đi tiếp" : Cut(goName.Trim(), 60);
  Require(s1 != s2, "Đặt tên hai nhóm khác nhau.", 422);
  var now = Clock.BayGioUtc;
  await Execute(async () =>
  {
   var b1 = new NhanhChuyenDi { MaKeHoach = a.I.MaKeHoach, MaTinhHuong = id, Ten = s1, TuNgay = from!.Value, MaNguoiTao = UserId, ThoiDiemTao = now };
   var b2 = new NhanhChuyenDi { MaKeHoach = a.I.MaKeHoach, MaTinhHuong = id, Ten = s2, TuNgay = from!.Value, MaNguoiTao = UserId, ThoiDiemTao = now };
   db.AddRange(b1, b2); await db.SaveChangesAsync();
   foreach (var p in people) db.Add(new ThanhVienNhanh { MaNhanh = chosen.Contains(p) ? b1.Id : b2.Id, MaTaiKhoan = p });
   var acts = await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == a.I.MaKeHoach && x.Ngay >= from!.Value).Select(x => x.MaHoatDong).ToListAsync();
   await db.Set<HoatDongNhanh>().Where(l => acts.Contains(l.MaHoatDong)).ExecuteDeleteAsync();
   foreach (var act in acts) db.Add(new HoatDongNhanh { MaHoatDong = act, MaNhanh = b2.Id });
   var names = (await PeopleNames(a.I.MaKeHoach)).ToDictionary(x => x.Id, x => x.Name);
   Log(id, a.Viewer, "TachNhom", $"Tách nhóm từ {from:dd/MM}: {s1} ({string.Join(", ", chosen.Select(c => names.GetValueOrDefault(c)))}) và {s2} ({string.Join(", ", people.Except(chosen).Select(c => names.GetValueOrDefault(c)))}). {acts.Count} hoạt động từ ngày đó thuộc {s2}; chuyển hoạt động sang nhóm khác hoặc để chung tại trang tách nhóm.");
   Tell(people, $"Nhóm tách từ {from:dd/MM}: {s1} và {s2}. Xem lịch từng nhóm.", id);
  });
  await PostToGroup(a.I.MaKeHoach, $"Nhóm tách từ {from:dd/MM}: {s1} và {s2}. Lịch từng nhóm: /Support/{id}/tach-nhom");
 }

 async Task<(Access A, List<NhanhChuyenDi> Active)> SplitEdit(long id)
 {
  var a = await Open(id); RequireOpen(a.I); RoleRequired(Traveler);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến sửa được lịch nhóm.", 403);
  var active = await db.Set<NhanhChuyenDi>().Where(b => b.MaKeHoach == a.I.MaKeHoach && !b.DaGop).ToListAsync();
  Require(active.Count > 0, "Chuyến không còn tách nhóm.", 409);
  return (a, active);
 }

 /// <summary>Chuyen mot hoat dong (tu ngay tach) sang nhanh khac hoac de chung (branch = 0).</summary>
 public async Task AssignBranch(long id, long activityId, long branch)
 {
  var (a, active) = await SplitEdit(id);
  Require(branch == 0 || active.Any(b => b.Id == branch), "Nhóm không hợp lệ.", 422);
  await Execute(async () =>
  {
   var act = await db.HoatDongLichTrinh.SingleOrDefaultAsync(x => x.MaHoatDong == activityId && x.MaKeHoach == a.I.MaKeHoach) ?? throw new BusinessException("Hoạt động không thuộc chuyến.", 404);
   Require(act.Ngay >= active.Min(b => b.TuNgay), "Chỉ chia hoạt động từ ngày tách nhóm.", 422);
   var link = await db.Set<HoatDongNhanh>().SingleOrDefaultAsync(l => l.MaHoatDong == activityId);
   if (link != null) db.Remove(link);
   if (branch != 0) db.Add(new HoatDongNhanh { MaHoatDong = activityId, MaNhanh = branch });
   Log(id, a.Viewer, "TachNhom", $"“{act.NoiDung}” ({act.Ngay:dd/MM}): " + (branch == 0 ? "cả hai nhóm cùng đi." : $"thuộc {active.Single(b => b.Id == branch).Ten}."));
  });
 }

 /// <summary>Them hoat dong rieng cho mot nhanh (vi du nhom o lai di kham lai, nghi o khach san).</summary>
 public async Task AddBranchActivity(long id, long branch, DateOnly? day, TimeOnly? time, string? text)
 {
  var (a, active) = await SplitEdit(id);
  var b = active.FirstOrDefault(x => x.Id == branch) ?? throw new BusinessException("Chọn nhóm.", 422);
  var t = (text ?? "").Trim();
  Require(t.Length is >= 2 and <= 300, "Nhập nội dung hoạt động (2–300 ký tự).", 422);
  Require(day is DateOnly d && d >= b.TuNgay && d <= a.Plan.NgayKetThuc, $"Chọn ngày từ {b.TuNgay:dd/MM} đến hết chuyến.", 422);
  await Execute(async () =>
  {
   var order = await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == a.I.MaKeHoach && x.Ngay == day!.Value).MaxAsync(x => (int?)x.ThuTu) ?? 0;
   var act = new HoatDongLichTrinh { MaKeHoach = a.I.MaKeHoach, Ngay = day!.Value, Gio = time, ThuTu = order + 1, NoiDung = Cut(t, 300) };
   db.Add(act); await db.SaveChangesAsync();
   db.Add(new HoatDongNhanh { MaHoatDong = act.MaHoatDong, MaNhanh = b.Id });
   var plan = await db.KeHoachChuyenDi.SingleAsync(p => p.MaKeHoach == a.I.MaKeHoach); plan.TrangThai = TrangThaiKeHoach.Nhap; plan.ThoiDiemCapNhat = Clock.BayGioUtc;
   Log(id, a.Viewer, "TachNhom", $"Thêm cho {b.Ten}: “{t}” ({day:dd/MM}{(time != null ? " " + time.Value.ToString("HH\\:mm") : "")}).");
  });
 }

 public async Task MergeSplit(long id)
 {
  var (a, active) = await SplitEdit(id);
  var now = Clock.BayGioUtc;
  await Execute(async () =>
  {
   foreach (var b in active) { b.DaGop = true; b.ThoiDiemGop = now; }
   Log(id, a.Viewer, "TachNhom", $"Gộp nhóm lại: {string.Join(" và ", active.Select(b => b.Ten))} đi chung từ bây giờ. Hoạt động riêng của từng nhóm vẫn ghi nhóm cũ.");
   Tell(await TripPeople(a.I.MaKeHoach), "Nhóm đã gộp lại, đi chung từ bây giờ.", id);
  });
 }

 /// <summary>Nhanh cua chuyen cho trang chia tien (chon nhanh nguoi chia theo nhom).</summary>
 public static async Task<List<SplitBranchPick>> BranchPicks(AppDbContext db, long planId)
 {
  var branches = await db.Set<NhanhChuyenDi>().AsNoTracking().Where(b => b.MaKeHoach == planId).OrderBy(b => b.Id).ToListAsync();
  var ids = branches.Select(b => b.Id).ToList();
  var members = await db.Set<ThanhVienNhanh>().AsNoTracking().Where(m => ids.Contains(m.MaNhanh)).ToListAsync();
  return branches.Select(b => new SplitBranchPick(b.Id, b.Ten, b.DaGop, members.Where(m => m.MaNhanh == b.Id).Select(m => m.MaTaiKhoan).ToList())).ToList();
 }
}
