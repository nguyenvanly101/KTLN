using System.Text.Json;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

// ---------- Kich ban ----------
public sealed class PlaybookStepInput
{
 public string? Text { get; set; }
 public string? Guide { get; set; }
 public string? Role { get; set; }
 public string? Action { get; set; }
}
public sealed class PlaybookInput
{
 public string? Key { get; set; }
 public string? Name { get; set; }
 public string? Level { get; set; }
 public string? ServiceKind { get; set; }
 public bool OnlyWithBooking { get; set; }
 public string? Template { get; set; }
 public string? DefaultOption { get; set; }
 public string? Note { get; set; }
 public long? FromIncident { get; set; }
 public List<PlaybookStepInput> Steps { get; set; } = [];
}
public sealed record PlaybookStep(string Text, string? Guide, string Role, string? Action);
public sealed record PlaybookRow(string Key, string Label, KichBanSuCo? Active, int Versions, int Steps, int Used, string DefaultLevel);
public sealed record PlaybookEditor(string Key, string Label, KichBanSuCo? Active, List<PlaybookStep> Steps, string Level, List<KichBanSuCo> History, long? FromIncident, string? FromText);

// ---------- Canh bao dien rong ----------
public sealed class AreaAlertInput
{
 [System.ComponentModel.DataAnnotations.MaxLength(150)] public string? Title { get; set; }
 public string Type { get; set; } = "ThoiTiet";
 public bool Danger { get; set; }
 [System.ComponentModel.DataAnnotations.MaxLength(100)] public string? Area { get; set; }
 public string? Lat { get; set; }
 public string? Lng { get; set; }
 public int? RadiusKm { get; set; }
 public DateOnly? From { get; set; }
 public DateOnly? To { get; set; }
 [System.ComponentModel.DataAnnotations.MaxLength(1000)] public string? Content { get; set; }
}
public sealed record AreaAlertRow(CanhBaoKhuVuc Alert, int Trips, int Open, int People, int Safe, int Help, int Waiting);
public sealed record AreaAlertTrip(TinhHuongPhatSinh Incident, string Plan, string Destination, string Owner, int People, int Safe, int Help, int Waiting, int Activities, int Decided);

// ---------- Ra soat ----------
public sealed record ReviewRow(TinhHuongPhatSinh Incident, string Plan, string Destination, string Reason, int Guides, int Skipped);
public sealed record LabelTrend(string Label, string Region, int Last30, double AvgBefore, bool Spike);
public sealed record LabelSeason(string Label, int[] Quarters);
public sealed record ReviewPage(List<ReviewRow> Queue, List<string> Labels, List<LabelTrend> Trends, List<LabelSeason> Seasons, List<TinhHuongPhatSinh> Recent);

// ---------- Diem tin cay co so ----------
/// <summary>Diem tin cay 0-100 cua co so khi xu ly su co. Enough = du so ca de tinh vao xep hang (it ca thi trung tinh).</summary>
public sealed record ProviderTrust(int Score, int Incidents, int Answered, int OnTimePercent, int? FirstOfferMinutes, int Decided, int AcceptPercent, int Promises, int Broken, int Reviewed, int AtFault)
{
 public const int Min = 3;
 public bool Enough => Incidents >= Min;
 public string Label => !Enough ? "Chưa đủ dữ liệu" : Score >= 80 ? "Tin cậy cao" : Score >= 60 ? "Khá" : Score >= 40 ? "Cần theo dõi" : "Thấp";
 public bool Low => Enough && Score < 50;
}

// ---------- Trung tam dieu phoi ----------
public sealed record CenterMarker(long Id, decimal Lat, decimal Lng, string Level, string Title, string Plan, string Stage);
public sealed record CenterDeadline(long IncidentId, string What, DateTime Due, string Level, string Plan);
public sealed record CenterCluster(string Name, int Count, string Worst, List<long> Ids);
public sealed record CenterSurge(CanhBaoCoSoSuCo Alert, string Provider, ProviderTrust Trust);
public sealed record CenterMetrics(int Created, int Closed, int? FirstActionMinutes, int? ResolveMinutes, int ReopenPercent, int DisputePercent, int Pending);
public sealed record CenterPage(List<CenterMarker> Markers, int Unplaced, List<CenterDeadline> Deadlines, List<CenterCluster> ByRegion, List<CenterCluster> ByProvider,
 List<AreaAlertRow> Alerts, List<CenterSurge> Surges, CenterMetrics Metrics, int OpenCount, int Emergency, int ReviewCount);

/// <summary>
/// Dot 3, phia quan tri vien:
/// - Canh bao dien rong: mot canh bao cho khu vuc va khoang ngay tao su co cho moi chuyen dang o/den khu vuc (ca chuyen tao sau), mo diem danh neu nguy hiem.
/// - Kich ban do quan tri vien cau hinh, co phien ban: su co dang chay giu phien ban luc tao.
/// - Hang ra soat: su co "Khac" va su co nguoi trong chuyen bo qua phan lon buoc huong dan; gan nhan, tao/mo rong kich ban tu ca that, xem nhan tang dot bien.
/// - Diem tin cay co so: tra loi dung han, thoi gian toi de xuat, ty le chap nhan, cam ket khong giu, loi theo ket luan. Anh huong thu tu goi y thay the.
/// - Canh bao co so co tu 3 su co trong 7 ngay; quan tri vien co the tam ngung nhan khach moi 3 ngay.
/// - Trung tam dieu phoi: ban do su co mo theo muc, bang han chot, cum theo khu vuc va co so, canh bao dang chay, chi so 30 ngay.
/// </summary>
public sealed partial class IncidentCaseService
{
 public static readonly (string Key, string Label)[] Situations = [("chanthuong", "Chấn thương, tai nạn"), ("lacnhom", "Lạc nhóm"), ("thientai", "Thiên tai"), ("lua", "Bị lừa đảo")];
 public static readonly (string Key, string Label)[] StepActions =
 [
  ("", "Không có nút"), ("GoiKhanCap", "Nút gọi khẩn cấp"), ("BaoNguoiThan", "Báo người thân"), ("AnhBangChung", "Thêm ảnh bằng chứng"), ("ChiaSeViTri", "Chia sẻ vị trí"),
  ("TimThayThe", "Tìm dịch vụ thay thế"), ("Tim:BenhVien", "Tìm bệnh viện gần"), ("Tim:NhaThuoc", "Tìm nhà thuốc"), ("Tim:CongAn", "Tìm công an"), ("Tim:SuaXe", "Tìm sửa xe"),
  ("Tim:Atm", "Tìm ATM"), ("Tim:LuuTru", "Tìm khách sạn"), ("Tim:BenXe", "Tìm bến xe"), ("Tim:NoiTru", "Tìm nơi trú bão")
 ];
 public static readonly (string Key, string Label)[] DefaultOptions = [("", "Không chọn trước"), ("giu", "Giữ lịch, báo đến muộn"), ("bo", "Bỏ một hoạt động"), ("doi", "Dời hoạt động"), ("sap", "Sắp lại thứ tự"), ("thay", "Thay bằng cơ sở gần")];
 public static string PlaybookLabel(string key) => Situations.FirstOrDefault(x => x.Key == key).Label ?? DanhMuc.Ten(key);
 public const int AlertMaxDays = 14;
 public const int SurgeCount = 3;
 public const int SurgeDays = 7;
 public const int PauseDays = 3;

 // ================= Kich ban =================
 static List<PlaybookStep> StepsOf(KichBanSuCo k) => JsonSerializer.Deserialize<List<PlaybookStep>>(k.BuocJson) ?? [];

 /// <summary>
 /// Kich ban ap dung: phien ban dang dung cua quan tri vien cho tinh huong cu the roi toi loai; dieu kien (loai dich vu, chi khi co don) khong khop thi
 /// xuong muc sau; khong co thi dung kich ban mac dinh trong ma.
 /// </summary>
 static async Task<(Play Play, KichBanSuCo? Book)> ResolvePlay(AppDbContext db, string type, string? situation, long? bookingId)
 {
  var keys = new[] { situation, type }.Where(k => !string.IsNullOrEmpty(k)).Select(k => k!).ToList();
  var books = await db.Set<KichBanSuCo>().AsNoTracking().Where(k => k.DangDung && keys.Contains(k.Khoa)).ToListAsync();
  string? kind = null;
  if (bookingId != null && books.Any(b => b.LoaiDichVu != null))
   kind = await (from y in db.YeuCauDatDichVu join s in db.DichVuDuLich on y.MaDichVu equals s.MaDichVu where y.MaYeuCau == bookingId select s.LoaiDichVu).FirstOrDefaultAsync();
  foreach (var key in keys)
  {
   var b = books.Where(x => x.Khoa == key).OrderByDescending(x => x.PhienBan).FirstOrDefault();
   if (b != null && (!b.ChiKhiCoDon || bookingId != null) && (b.LoaiDichVu == null || (kind != null && DanhMuc.ChuanHoa(kind) == DanhMuc.ChuanHoa(b.LoaiDichVu))))
    return (new Play(b.MucDo, StepsOf(b).Select(s => S(s.Text, s.Guide, false, s.Role, string.IsNullOrEmpty(s.Action) ? null : s.Action)).ToArray()), b);
   if (situation == key && Plays.ContainsKey(key)) return (Plays[key], null);
  }
  return (PlayFor(type, situation), null);
 }

 static string Template(string template, string plan, string type, string desc) =>
  Cut(template.Replace("{chuyen}", plan).Replace("{loai}", DanhMuc.Ten(type)).Replace("{mota}", Cut(desc, 120)), 300);

 public async Task<List<PlaybookRow>> Playbooks()
 {
  RoleRequired(AdminRole);
  var all = await db.Set<KichBanSuCo>().AsNoTracking().ToListAsync();
  var used = await db.TinhHuongPhatSinh.AsNoTracking().Where(i => i.MaKichBan != null).GroupBy(i => i.MaKichBan!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
  var keys = DanhMuc.LoaiTinhHuong.Concat(Situations.Select(s => s.Key)).Concat(all.Select(a => a.Khoa)).Distinct().ToList();
  return keys.Select(k =>
  {
   var mine = all.Where(a => a.Khoa == k).ToList();
   var active = mine.Where(a => a.DangDung).OrderByDescending(a => a.PhienBan).FirstOrDefault();
   var code = Plays.GetValueOrDefault(k);
   return new PlaybookRow(k, PlaybookLabel(k), active, mine.Count, active != null ? StepsOf(active).Count : code?.Steps.Length ?? 0, mine.Sum(a => used.GetValueOrDefault(a.Id)), code?.Level ?? "Thuong");
  }).ToList();
 }

 public async Task<PlaybookEditor> PlaybookFor(string key, long? fromIncident)
 {
  RoleRequired(AdminRole);
  Require(DanhMuc.LoaiTinhHuong.Contains(key) || Situations.Any(s => s.Key == key), "Không có loại hoặc tình huống này.", 404);
  var history = await db.Set<KichBanSuCo>().AsNoTracking().Where(k => k.Khoa == key).OrderByDescending(k => k.PhienBan).ToListAsync();
  var active = history.FirstOrDefault(h => h.DangDung);
  var steps = active != null ? StepsOf(active) : (Plays.GetValueOrDefault(key)?.Steps ?? []).Select(s => new PlaybookStep(s.Text, s.Guide, s.Role, s.Action)).ToList();
  var level = active?.MucDo ?? Plays.GetValueOrDefault(key)?.Level ?? "Thuong";
  string? fromText = null;
  if (fromIncident is long fi)
  {
   var i = await db.TinhHuongPhatSinh.AsNoTracking().SingleOrDefaultAsync(x => x.MaTinhHuong == fi) ?? throw new BusinessException("Không tìm thấy sự cố.", 404);
   fromText = $"#{fi} · {DanhMuc.Ten(i.LoaiTinhHuong)}" + (i.NhanRaSoat != null ? $" · nhãn “{i.NhanRaSoat}”" : "") + ": " + Cut(i.MoTa, 200);
   // Mo rong tu ca that: them cac buoc nguoi trong chuyen da lam ma kich ban chua co (ghi chu, viec nhom), de quan tri vien sua lai.
   var notes = await db.Set<NhatKySuCo>().AsNoTracking().Where(l => l.MaTinhHuong == fi && l.Loai == "GhiChu" && (l.VaiTro == "NguoiGap" || l.VaiTro == "DiCung")).OrderBy(l => l.Id).Select(l => l.NoiDung).Take(3).ToListAsync();
   var tasks = await db.Set<ViecNhomSuCo>().AsNoTracking().Where(t => t.MaTinhHuong == fi && t.TrangThai == "Xong").Select(t => t.NoiDung).Take(3).ToListAsync();
   foreach (var t in tasks.Concat(notes).Where(t => !steps.Any(s => s.Text == t))) steps.Add(new PlaybookStep(Cut(t, 200), null, "NguoiGap", null));
  }
  return new(key, PlaybookLabel(key), active, steps, level, history, fromIncident, fromText);
 }

 /// <summary>Luu kich ban thanh phien ban moi (ban cu ngung dung nhung giu nguyen cho su co da tao).</summary>
 public async Task<int> SavePlaybook(PlaybookInput x)
 {
  RoleRequired(AdminRole);
  var key = (x.Key ?? "").Trim();
  Require(DanhMuc.LoaiTinhHuong.Contains(key) || Situations.Any(s => s.Key == key), "Chọn loại hoặc tình huống áp dụng.", 422);
  var name = (x.Name ?? "").Trim();
  Require(name.Length is >= 3 and <= 100, "Đặt tên kịch bản (3–100 ký tự).", 422);
  Require(x.Level is "Thuong" or "Gap" or "KhanCap", "Chọn mức mặc định.", 422);
  var steps = x.Steps.Where(s => !string.IsNullOrWhiteSpace(s.Text)).Select(s => new PlaybookStep(Cut(s.Text!.Trim(), 200), string.IsNullOrWhiteSpace(s.Guide) ? null : Cut(s.Guide.Trim(), 400),
   s.Role == "DiCung" ? "DiCung" : "NguoiGap", StepActions.Any(a => a.Key == s.Action) && !string.IsNullOrEmpty(s.Action) ? s.Action : null)).ToList();
  Require(steps.Count is >= 1 and <= 10, "Kịch bản cần từ 1 đến 10 bước.", 422);
  Require(x.DefaultOption is null or "" || DefaultOptions.Any(o => o.Key == x.DefaultOption), "Phương án mặc định không hợp lệ.", 422);
  var kind = string.IsNullOrWhiteSpace(x.ServiceKind) ? null : Cut(x.ServiceKind.Trim(), 40);
  var template = string.IsNullOrWhiteSpace(x.Template) ? null : Cut(x.Template.Trim(), 300);
  var version = 0;
  await Execute(async () =>
  {
   var old = await db.Set<KichBanSuCo>().Where(k => k.Khoa == key).ToListAsync();
   foreach (var o in old) o.DangDung = false;
   version = (old.Count == 0 ? 0 : old.Max(o => o.PhienBan)) + 1;
   db.Add(new KichBanSuCo
   {
    Khoa = key, PhienBan = version, TenHienThi = name, MucDo = x.Level!, LoaiDichVu = kind, ChiKhiCoDon = x.OnlyWithBooking, BuocJson = JsonSerializer.Serialize(steps),
    MauThongBao = template, PhuongAnMacDinh = string.IsNullOrEmpty(x.DefaultOption) ? null : x.DefaultOption, GhiChu = string.IsNullOrWhiteSpace(x.Note) ? null : Cut(x.Note.Trim(), 300),
    MaTinhHuongNguon = x.FromIncident, DangDung = true, MaNguoiTao = UserId, ThoiDiemTao = Clock.BayGioUtc
   });
   if (x.FromIncident is long fi && await db.TinhHuongPhatSinh.AnyAsync(i => i.MaTinhHuong == fi))
    Log(fi, "QuanTri", "KichBan", $"Tạo kịch bản “{name}” phiên bản {version} từ sự cố này.");
  });
  return version;
 }

 /// <summary>Ngung kich ban cua quan tri vien: su co moi dung lai kich ban mac dinh.</summary>
 public async Task StopPlaybook(string key)
 {
  RoleRequired(AdminRole);
  await Execute(async () => { foreach (var k in await db.Set<KichBanSuCo>().Where(k => k.Khoa == key && k.DangDung).ToListAsync()) k.DangDung = false; });
 }

 /// <summary>Kich ban cua su co (phien ban luc tao) de trang su co hien ten va phuong an khuyen.</summary>
 async Task<KichBanSuCo?> BookOf(TinhHuongPhatSinh i) => i.MaKichBan == null ? null : await db.Set<KichBanSuCo>().AsNoTracking().SingleOrDefaultAsync(k => k.Id == i.MaKichBan);

 // ================= Canh bao dien rong =================
 public async Task<long> CreateAlert(AreaAlertInput x)
 {
  RoleRequired(AdminRole);
  var title = (x.Title ?? "").Trim(); var area = (x.Area ?? "").Trim(); var content = (x.Content ?? "").Trim();
  Require(title.Length is >= 5 and <= 150, "Nhập tiêu đề cảnh báo (5–150 ký tự).", 422);
  Require(x.Type is "ThoiTiet" or "DiemDenKhongPhucVu", "Chọn loại cảnh báo.", 422);
  Require(area.Length is >= 2 and <= 100, "Nhập khu vực (tên tỉnh, thành phố hoặc điểm đến).", 422);
  Require(content.Length is >= 10 and <= 1000, "Nhập hướng dẫn cho khách (10–1000 ký tự).", 422);
  var today = Clock.HomNay;
  Require(x.From is DateOnly f && x.To is DateOnly t && t >= f && t >= today && f <= today.AddDays(60), "Chọn khoảng ngày (đến ngày không trước hôm nay, bắt đầu trong 60 ngày tới).", 422);
  Require(x.To!.Value.DayNumber - x.From!.Value.DayNumber < AlertMaxDays, $"Một cảnh báo tối đa {AlertMaxDays} ngày.", 422);
  var lat = IncidentCreateInput.Coord(x.Lat); var lng = IncidentCreateInput.Coord(x.Lng);
  if (lat == null || lng == null) { lat = null; lng = null; }
  Require(lat == null || (lat is >= 5 and <= 25 && lng is >= 100 and <= 112), "Tọa độ tâm phải trong lãnh thổ Việt Nam.", 422);
  Require(lat == null || x.RadiusKm is >= 1 and <= 300, "Bán kính từ 1 đến 300 km.", 422);
  CanhBaoKhuVuc alert = null!;
  await Execute(async () =>
  {
   alert = new CanhBaoKhuVuc { TieuDe = title, Loai = x.Type, NguyHiem = x.Danger, KhuVuc = area, ViDo = lat, KinhDo = lng, BanKinhKm = lat == null ? null : x.RadiusKm, TuNgay = x.From!.Value, DenNgay = x.To!.Value, NoiDung = content, MaNguoiTao = UserId, ThoiDiemTao = Clock.BayGioUtc };
   db.Add(alert); await db.SaveChangesAsync();
  });
  await ApplyAlert(db, notifications, alert, Clock.BayGioUtc, today);
  return alert.Id;
 }

 /// <summary>Chuyen o hoac den khu vuc trong khoang canh bao: diem den chua ten khu vuc (khong dau), hoac co hoat dong trong khoang ngay tai dia diem thuoc khu vuc / trong ban kinh.</summary>
 static async Task<int> ApplyAlert(AppDbContext db, IThongBaoService notifications, CanhBaoKhuVuc alert, DateTime now, DateOnly today)
 {
  if (alert.TrangThai != "DangChay" || alert.DenNgay < today) return 0;
  var start = alert.TuNgay > today ? alert.TuNgay : today;
  var area = DiscoveryText.Fold(alert.KhuVuc);
  var done = await db.TinhHuongPhatSinh.AsNoTracking().Where(i => i.MaCanhBao == alert.Id).Select(i => i.MaKeHoach).ToListAsync();
  var plans = await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.NgayBatDau <= alert.DenNgay && p.NgayKetThuc >= start && !done.Contains(p.MaKeHoach)).Take(500).ToListAsync();
  if (plans.Count == 0) return 0;
  var ids = plans.Select(p => p.MaKeHoach).ToList();
  var acts = await (from a in db.HoatDongLichTrinh.AsNoTracking()
                    where ids.Contains(a.MaKeHoach) && a.Ngay >= start && a.Ngay <= alert.DenNgay && a.BoQuaLuc == null && a.HoanThanhLuc == null
                    join d in db.DiaDiemDuLich.AsNoTracking() on a.MaDiaDiem equals d.MaDiaDiem into dd from d in dd.DefaultIfEmpty()
                    select new { a.MaKeHoach, a.MaHoatDong, a.NoiDung, a.Ngay, Place = d == null ? null : d.TenDiaDiem + " " + d.KhuVuc + " " + d.DiaChi, Lat = d == null ? null : d.ViDo, Lng = d == null ? null : d.KinhDo }).ToListAsync();
  bool Near(decimal? lat, decimal? lng) => alert.ViDo != null && alert.KinhDo != null && lat != null && lng != null && alert.BanKinhKm is int r && Km(alert.ViDo.Value, alert.KinhDo.Value, lat.Value, lng.Value) <= r;
  var created = 0;
  foreach (var p in plans)
  {
   var mine = acts.Where(a => a.MaKeHoach == p.MaKeHoach).ToList();
   var inArea = mine.Where(a => (a.Place != null && DiscoveryText.Fold(a.Place).Contains(area)) || Near(a.Lat, a.Lng)).ToList();
   var destination = DiscoveryText.Fold(p.NoiDen).Contains(area);
   if (!destination && inArea.Count == 0) continue;
   var hit = destination ? mine : inArea;
   var desc = $"Cảnh báo của quản trị viên: {alert.TieuDe} ({alert.KhuVuc}, {alert.TuNgay:dd/MM} – {alert.DenNgay:dd/MM}). {alert.NoiDung}"
    + (hit.Count > 0 ? $" Hoạt động bị ảnh hưởng: {string.Join("; ", hit.Take(5).Select(a => $"{a.NoiDung} ({a.Ngay:dd/MM})"))}{(hit.Count > 5 ? $" và {hit.Count - 5} hoạt động khác" : "")}." : "");
   var i = await CreateSystem(db, notifications, new SystemIncident(p.MaKeHoach, p.MaTaiKhoan, alert.Loai, alert.NguyHiem && alert.Loai == "ThoiTiet" ? "thientai" : null, "CanhBao", desc, null, false,
    Danger: alert.NguyHiem, Lat: alert.ViDo, Lng: alert.KinhDo, ActivityIds: hit.Select(a => a.MaHoatDong).Take(30).ToArray()), now, today);
   if (i == null) continue;
   i.MaCanhBao = alert.Id; i.ViTri ??= alert.KhuVuc;
   await db.SaveChangesAsync();
   created++;
  }
  return created;
 }

 public async Task EndAlert(long id)
 {
  RoleRequired(AdminRole);
  var now = Clock.BayGioUtc;
  await Execute(async () =>
  {
   var a = await db.Set<CanhBaoKhuVuc>().SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("Không tìm thấy cảnh báo.", 404);
   Require(a.TrangThai == "DangChay", "Cảnh báo đã kết thúc.", 409);
   await EndAlertCore(db, notifications, a, now, "Quản trị viên kết thúc cảnh báo");
  });
 }

 static async Task EndAlertCore(AppDbContext db, IThongBaoService notifications, CanhBaoKhuVuc a, DateTime now, string why)
 {
  a.TrangThai = "DaKetThuc"; a.ThoiDiemKetThuc = now;
  foreach (var i in await db.TinhHuongPhatSinh.Where(i => i.MaCanhBao == a.Id && (i.GiaiDoan == "UngPho" || i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan")).ToListAsync())
  {
   LogSystem(db, i.MaTinhHuong, "CanhBao", $"{why}: {a.TieuDe}. Xác nhận sự cố đã ổn hoặc cập nhật nếu còn ảnh hưởng.", now);
   foreach (var p in await PeopleOf(db, i.MaKeHoach)) notifications.Tao(p, "SuCo", $"Cảnh báo “{Cut(a.TieuDe, 80)}” đã kết thúc. Xác nhận chuyến đi đã ổn hoặc cập nhật sự cố.", Url(i.MaTinhHuong));
  }
 }

 public async Task<List<AreaAlertRow>> Alerts()
 {
  RoleRequired(AdminRole);
  return await AlertRows(db.Set<CanhBaoKhuVuc>().AsNoTracking().OrderByDescending(a => a.TrangThai == "DangChay").ThenByDescending(a => a.Id).Take(100));
 }

 async Task<List<AreaAlertRow>> AlertRows(IQueryable<CanhBaoKhuVuc> q)
 {
  var alerts = await q.ToListAsync();
  var ids = alerts.Select(a => a.Id).ToList();
  var incidents = await db.TinhHuongPhatSinh.AsNoTracking().Where(i => i.MaCanhBao != null && ids.Contains(i.MaCanhBao.Value)).Select(i => new { i.MaTinhHuong, A = i.MaCanhBao!.Value, i.GiaiDoan, i.SoNguoiAnhHuong }).ToListAsync();
  var iids = incidents.Select(i => i.MaTinhHuong).ToList();
  var checks = await db.Set<DiemDanhAnToan>().AsNoTracking().Where(d => iids.Contains(d.MaTinhHuong)).Select(d => new { d.MaTinhHuong, d.TrangThai }).ToListAsync();
  return alerts.Select(a =>
  {
   var mine = incidents.Where(i => i.A == a.Id).ToList();
   var c = checks.Where(d => mine.Any(m => m.MaTinhHuong == d.MaTinhHuong)).ToList();
   return new AreaAlertRow(a, mine.Count, mine.Count(m => m.GiaiDoan is "UngPho" or "KhacPhuc" or "ChoXacNhan"), mine.Sum(m => m.SoNguoiAnhHuong ?? 1),
    c.Count(x => x.TrangThai == "AnToan"), c.Count(x => x.TrangThai == "CanGiup"), c.Count(x => x.TrangThai == "Cho"));
  }).ToList();
 }

 public async Task<(AreaAlertRow Row, List<AreaAlertTrip> Trips)> Alert(long id)
 {
  RoleRequired(AdminRole);
  var row = (await AlertRows(db.Set<CanhBaoKhuVuc>().AsNoTracking().Where(a => a.Id == id))).SingleOrDefault() ?? throw new BusinessException("Không tìm thấy cảnh báo.", 404);
  var list = await (from i in db.TinhHuongPhatSinh.AsNoTracking() where i.MaCanhBao == id
                    join p in db.KeHoachChuyenDi.AsNoTracking() on i.MaKeHoach equals p.MaKeHoach
                    select new { I = i, p.TenKeHoach, p.NoiDen, p.MaTaiKhoan,
                     Acts = db.TinhHuongHoatDong.Count(l => l.MaTinhHuong == i.MaTinhHuong), Decided = db.TinhHuongHoatDong.Count(l => l.MaTinhHuong == i.MaTinhHuong && l.QuyetDinh != null) }).ToListAsync();
  var iids = list.Select(x => x.I.MaTinhHuong).ToList();
  var checks = await db.Set<DiemDanhAnToan>().AsNoTracking().Where(d => iids.Contains(d.MaTinhHuong)).ToListAsync();
  var owners = list.Select(x => x.MaTaiKhoan).Distinct().ToList();
  var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => owners.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
  // Can giup len dau, roi chua tra loi diem danh, roi su co con mo.
  var trips = list.Select(x =>
  {
   var c = checks.Where(d => d.MaTinhHuong == x.I.MaTinhHuong).ToList();
   return new AreaAlertTrip(x.I, x.TenKeHoach, x.NoiDen, names.GetValueOrDefault(x.MaTaiKhoan) ?? "Khách", x.I.SoNguoiAnhHuong ?? 1, c.Count(d => d.TrangThai == "AnToan"), c.Count(d => d.TrangThai == "CanGiup"), c.Count(d => d.TrangThai == "Cho"), x.Acts, x.Decided);
  }).OrderByDescending(t => t.Help).ThenByDescending(t => t.Waiting).ThenByDescending(t => IsOpen(t.Incident)).ThenBy(t => t.Incident.MaTinhHuong).ToList();
  return (row, trips);
 }

 // ================= Ra soat (hoc tu ca that) =================
 public async Task<ReviewPage> Review()
 {
  RoleRequired(AdminRole);
  var since = Clock.BayGioUtc.AddDays(-365);
  var rows = await (from i in db.TinhHuongPhatSinh.AsNoTracking()
                    where i.NhanRaSoat == null && i.ThoiDiemGhiNhan >= since
                    join p in db.KeHoachChuyenDi.AsNoTracking() on i.MaKeHoach equals p.MaKeHoach
                    let guides = db.Set<BuocXuLySuCo>().Count(s => s.MaTinhHuong == i.MaTinhHuong && !s.BatBuoc && (s.VaiTro == "NguoiGap" || s.VaiTro == "DiCung"))
                    let skipped = db.Set<BuocXuLySuCo>().Count(s => s.MaTinhHuong == i.MaTinhHuong && !s.BatBuoc && (s.VaiTro == "NguoiGap" || s.VaiTro == "DiCung") && s.TrangThai == "KhongCan")
                    where i.LoaiTinhHuong == "Khac" || ((i.GiaiDoan == "DaXong" || i.GiaiDoan == "Dung") && guides >= 2 && skipped * 2 >= guides)
                    orderby i.MaTinhHuong descending
                    select new { I = i, p.TenKeHoach, p.NoiDen, guides, skipped }).Take(100).ToListAsync();
  var queue = rows.Select(r => new ReviewRow(r.I, r.TenKeHoach, r.NoiDen,
   r.I.LoaiTinhHuong == "Khac" ? "Loại “Khác”: chưa có kịch bản phù hợp" : $"Bỏ qua {r.skipped}/{r.guides} bước hướng dẫn của kịch bản", r.guides, r.skipped)).ToList();
  var labelled = await (from i in db.TinhHuongPhatSinh.AsNoTracking() where i.NhanRaSoat != null && i.ThoiDiemGhiNhan >= since
                        join p in db.KeHoachChuyenDi.AsNoTracking() on i.MaKeHoach equals p.MaKeHoach
                        select new { I = i, p.NoiDen }).ToListAsync();
  var now = Clock.BayGioUtc;
  // Tang dot bien: 30 ngay gan nhat so voi trung binh moi 30 ngay cua 11 thang truoc, theo nhan va khu vuc.
  var trends = labelled.GroupBy(x => (Label: x.I.NhanRaSoat!, Region: Region(x.NoiDen))).Select(g =>
  {
   var last = g.Count(x => x.I.ThoiDiemGhiNhan >= now.AddDays(-30));
   var avg = g.Count(x => x.I.ThoiDiemGhiNhan < now.AddDays(-30)) / 11.0;
   return new LabelTrend(g.Key.Label, g.Key.Region, last, Math.Round(avg, 1), last >= 2 && last >= 2 * avg);
  }).OrderByDescending(t => t.Spike).ThenByDescending(t => t.Last30).ThenBy(t => t.Label).Take(30).ToList();
  var seasons = labelled.GroupBy(x => x.I.NhanRaSoat!).Select(g => new LabelSeason(g.Key, Enumerable.Range(0, 4).Select(q => g.Count(x => (Local(x.I.ThoiDiemGhiNhan).Month - 1) / 3 == q)).ToArray()))
   .OrderByDescending(s => s.Quarters.Sum()).Take(15).ToList();
  var labels = labelled.Select(x => x.I.NhanRaSoat!).Distinct().OrderBy(x => x).ToList();
  var recent = labelled.Select(x => x.I).OrderByDescending(i => i.ThoiDiemRaSoat).Take(10).ToList();
  return new(queue, labels, trends, seasons, recent);
 }

 /// <summary>Khu vuc de gom nhom: phan sau dau phay cuoi cua diem den ("Hoi An, Quang Nam" -> "Quang Nam"), giu dau.</summary>
 public static string Region(string? destination)
 {
  var parts = (destination ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
  return parts.Length == 0 ? "Không rõ" : parts[^1];
 }

 public async Task LabelIncident(long id, string? label)
 {
  RoleRequired(AdminRole);
  var l = (label ?? "").Trim();
  Require(l.Length is >= 2 and <= 60, "Nhập nhãn (2–60 ký tự), ví dụ “ngộ độc thực phẩm”.", 422);
  await Execute(async () =>
  {
   var i = await db.TinhHuongPhatSinh.SingleOrDefaultAsync(x => x.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy sự cố.", 404);
   i.NhanRaSoat = l; i.ThoiDiemRaSoat = Clock.BayGioUtc; i.MaNguoiRaSoat = UserId;
   Log(id, "QuanTri", "RaSoat", $"Rà soát: gắn nhãn “{l}”.");
  });
 }

 // ================= Diem tin cay co so =================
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

 /// <summary>Co so co tu {SurgeCount} su co trong {SurgeDays} ngay: bao quan tri vien mot lan moi {SurgeDays} ngay.</summary>
 static async Task SweepSurge(AppDbContext db, IThongBaoService notifications, DateTime now, List<long> admins, CancellationToken token)
 {
  var since = now.AddDays(-SurgeDays);
  var counts = await (from i in db.TinhHuongPhatSinh.AsNoTracking() where i.MaYeuCau != null && i.ThoiDiemGhiNhan >= since
                      join y in db.YeuCauDatDichVu.AsNoTracking() on i.MaYeuCau equals y.MaYeuCau
                      join s in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals s.MaDichVu
                      group i by s.MaNhaCungCap into g where g.Count() >= SurgeCount select new { Provider = g.Key, N = g.Count() }).ToListAsync(token);
  foreach (var c in counts)
  {
   if (await db.Set<CanhBaoCoSoSuCo>().AnyAsync(a => a.MaNhaCungCap == c.Provider && a.ThoiDiem >= since, token)) continue;
   db.Add(new CanhBaoCoSoSuCo { MaNhaCungCap = c.Provider, SoSuCo = c.N, ThoiDiem = now });
   var name = await db.NhaCungCapDichVu.AsNoTracking().Where(p => p.MaNhaCungCap == c.Provider).Select(p => p.TenDonVi).SingleAsync(token);
   foreach (var ad in admins) notifications.Tao(ad, "SuCo", $"{name} có {c.N} sự cố khách báo trong {SurgeDays} ngày. Xem xét tạm ngừng nhận khách mới.", "/quan-tri/dieu-phoi#co-so");
  }
 }

 /// <summary>Quan tri vien xu ly canh bao co so: tam ngung nhan khach moi {PauseDays} ngay (don da xac nhan giu nguyen) hoac bo qua.</summary>
 public async Task HandleSurge(long id, string? op)
 {
  RoleRequired(AdminRole);
  Require(op is "TamNgung" or "BoQua", "Chọn tạm ngừng hoặc bỏ qua.", 400);
  var today = Clock.HomNay; var now = Clock.BayGioUtc;
  await Execute(async () =>
  {
   var a = await db.Set<CanhBaoCoSoSuCo>().SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("Không tìm thấy cảnh báo.", 404);
   Require(a.XuLy == null, "Cảnh báo đã được xử lý.", 409);
   a.XuLy = op; a.MaNguoiXuLy = UserId; a.ThoiDiemXuLy = now;
   if (op == "TamNgung")
   {
    var until = today.AddDays(PauseDays - 1);
    var services = await db.DichVuDuLich.Where(s => s.MaNhaCungCap == a.MaNhaCungCap && !(s.TamNgungTu != null && s.TamNgungTu <= today && (s.TamNgungDen == null || s.TamNgungDen >= until))).ToListAsync();
    foreach (var s in services) { s.TamNgungTu = today; s.TamNgungDen = until; s.LyDoTamNgung = $"Quản trị viên tạm ngừng nhận khách mới đến {until:dd/MM}: nhiều sự cố khách báo trong {SurgeDays} ngày."; }
    var account = await db.NhaCungCapDichVu.AsNoTracking().Where(p => p.MaNhaCungCap == a.MaNhaCungCap).Select(p => p.MaTaiKhoan).SingleAsync();
    notifications.Tao(account, "SuCo", $"Dịch vụ tạm ngừng nhận khách mới đến {until:dd/MM} vì có {a.SoSuCo} sự cố khách báo trong {SurgeDays} ngày. Đơn đã xác nhận giữ nguyên; hãy xử lý các sự cố đang mở.", "/nha-cung-cap/su-co");
   }
  });
 }

 // ================= Trung tam dieu phoi =================
 public async Task<CenterPage> Center()
 {
  RoleRequired(AdminRole);
  var now = Clock.BayGioUtc;
  var open = await (from i in db.TinhHuongPhatSinh.AsNoTracking() where i.GiaiDoan == "UngPho" || i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan"
                    join p in db.KeHoachChuyenDi.AsNoTracking() on i.MaKeHoach equals p.MaKeHoach
                    select new { I = i, p.TenKeHoach, p.NoiDen }).Take(1000).ToListAsync();
  var ids = open.Select(o => o.I.MaTinhHuong).ToList();
  // Vi tri: toa do su co, khong co thi dia diem cua hoat dong bi anh huong, roi dia diem dau tien cua chuyen trong hom nay.
  var placeOf = await (from l in db.TinhHuongHoatDong.AsNoTracking() where ids.Contains(l.MaTinhHuong)
                       join a in db.HoatDongLichTrinh.AsNoTracking() on l.MaHoatDong equals a.MaHoatDong
                       join d in db.DiaDiemDuLich.AsNoTracking() on a.MaDiaDiem equals d.MaDiaDiem
                       where d.ViDo != null && d.KinhDo != null select new { l.MaTinhHuong, d.ViDo, d.KinhDo }).ToListAsync();
  var markers = new List<CenterMarker>(); var unplaced = 0;
  foreach (var o in open)
  {
   var lat = o.I.ViDo; var lng = o.I.KinhDo;
   if (lat == null || lng == null) { var p = placeOf.FirstOrDefault(x => x.MaTinhHuong == o.I.MaTinhHuong); lat = p?.ViDo; lng = p?.KinhDo; }
   if (lat == null || lng == null) { unplaced++; continue; }
   markers.Add(new(o.I.MaTinhHuong, lat.Value, lng.Value, o.I.MucDo, $"#{o.I.MaTinhHuong} {DanhMuc.Ten(o.I.LoaiTinhHuong)}: {Cut(o.I.MoTa, 90)}", o.TenKeHoach, StageLabel(o.I)));
  }
  var level = open.ToDictionary(o => o.I.MaTinhHuong, o => o.I.MucDo);
  var planOf = open.ToDictionary(o => o.I.MaTinhHuong, o => o.TenKeHoach);
  var steps = await db.Set<BuocXuLySuCo>().AsNoTracking().Where(s => ids.Contains(s.MaTinhHuong) && s.TrangThai == "Cho" && s.HanChot != null).OrderBy(s => s.HanChot).Take(60)
   .Select(s => new { s.MaTinhHuong, s.NoiDung, s.VaiTro, Due = s.HanChot!.Value }).ToListAsync();
  var deadlines = steps.Select(s => new CenterDeadline(s.MaTinhHuong, RoleLabel(s.VaiTro) + ": " + Cut(s.NoiDung, 80), s.Due, level[s.MaTinhHuong], planOf[s.MaTinhHuong]))
   .Concat(open.Where(o => o.I.DaChuyenCap && o.I.PhanXu == null && o.I.HanKetLuan != null).Select(o => new CenterDeadline(o.I.MaTinhHuong, "Quản trị viên kết luận tranh chấp", o.I.HanKetLuan!.Value, o.I.MucDo, o.TenKeHoach)))
   .Concat(open.Where(o => o.I.ThoiDiemCoPhuongAn == null && o.I.HanPhuongAn != null).Select(o => new CenterDeadline(o.I.MaTinhHuong, "Người trong chuyến có phương án", o.I.HanPhuongAn!.Value, o.I.MucDo, o.TenKeHoach)))
   .OrderBy(d => d.Due).Take(40).ToList();
  static string Worst(IEnumerable<string> levels) => levels.OrderByDescending(LevelRank).First();
  var byRegion = open.GroupBy(o => DiscoveryText.Fold(Region(o.NoiDen))).Where(g => g.Count() >= 2)
   .Select(g => new CenterCluster(Region(g.First().NoiDen), g.Count(), Worst(g.Select(x => x.I.MucDo)), g.Select(x => x.I.MaTinhHuong).ToList())).OrderByDescending(c => c.Count).Take(10).ToList();
  var prov = await (from i in db.TinhHuongPhatSinh.AsNoTracking() where ids.Contains(i.MaTinhHuong) && i.MaYeuCau != null
                    join y in db.YeuCauDatDichVu.AsNoTracking() on i.MaYeuCau equals y.MaYeuCau
                    join s in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals s.MaDichVu
                    join p in db.NhaCungCapDichVu.AsNoTracking() on s.MaNhaCungCap equals p.MaNhaCungCap
                    select new { i.MaTinhHuong, i.MucDo, p.TenDonVi, p.MaNhaCungCap }).ToListAsync();
  var byProvider = prov.GroupBy(x => x.MaNhaCungCap).Where(g => g.Count() >= 2)
   .Select(g => new CenterCluster(g.First().TenDonVi, g.Count(), Worst(g.Select(x => x.MucDo)), g.Select(x => x.MaTinhHuong).ToList())).OrderByDescending(c => c.Count).Take(10).ToList();
  var alerts = await AlertRows(db.Set<CanhBaoKhuVuc>().AsNoTracking().Where(a => a.TrangThai == "DangChay").OrderBy(a => a.TuNgay));
  var surgeRows = await db.Set<CanhBaoCoSoSuCo>().AsNoTracking().Where(a => a.XuLy == null).OrderByDescending(a => a.Id).Take(20).ToListAsync();
  var trust = await TrustScores(db, surgeRows.Select(a => a.MaNhaCungCap).Distinct().ToList(), now);
  var pnames = await db.NhaCungCapDichVu.AsNoTracking().Where(p => surgeRows.Select(a => a.MaNhaCungCap).Contains(p.MaNhaCungCap)).ToDictionaryAsync(p => p.MaNhaCungCap, p => p.TenDonVi);
  var surges = surgeRows.Select(a => new CenterSurge(a, pnames.GetValueOrDefault(a.MaNhaCungCap) ?? "Cơ sở", trust[a.MaNhaCungCap])).ToList();
  // Chi so 30 ngay: su co tao trong 30 ngay.
  var since = now.AddDays(-30);
  var recent = await db.TinhHuongPhatSinh.AsNoTracking().Where(i => i.ThoiDiemGhiNhan >= since)
   .Select(i => new { i.MaTinhHuong, i.ThoiDiemGhiNhan, i.ThoiDiemDong, i.GiaiDoan, i.KieuDong, i.DaChuyenCap,
    First = db.Set<NhatKySuCo>().Where(l => l.MaTinhHuong == i.MaTinhHuong && l.VaiTro != "HeThong" && l.Loai != "GhiNhan" && l.Loai != "MucDo" && l.ThoiDiem >= i.ThoiDiemGhiNhan).Min(l => (DateTime?)l.ThoiDiem),
    Reopened = db.Set<NhatKySuCo>().Any(l => l.MaTinhHuong == i.MaTinhHuong && l.Loai == "MoLai") }).ToListAsync();
  static int? Median(List<double> xs) { if (xs.Count == 0) return null; xs.Sort(); return (int)Math.Round(xs.Count % 2 == 1 ? xs[xs.Count / 2] : (xs[xs.Count / 2 - 1] + xs[xs.Count / 2]) / 2); }
  var closed = recent.Where(r => r.GiaiDoan == "DaXong" || r.GiaiDoan == "Dung").ToList();
  var metrics = new CenterMetrics(recent.Count, closed.Count,
   Median(recent.Where(r => r.First != null).Select(r => (r.First!.Value - r.ThoiDiemGhiNhan).TotalMinutes).ToList()),
   Median(closed.Where(r => r.GiaiDoan == "DaXong" && r.KieuDong != "KhongPhanHoi" && r.ThoiDiemDong != null).Select(r => (r.ThoiDiemDong!.Value - r.ThoiDiemGhiNhan).TotalMinutes).ToList()),
   recent.Count == 0 ? 0 : (int)Math.Round(100.0 * recent.Count(r => r.Reopened) / recent.Count),
   recent.Count == 0 ? 0 : (int)Math.Round(100.0 * recent.Count(r => r.DaChuyenCap) / recent.Count),
   open.Count(o => o.I.DaChuyenCap && o.I.PhanXu == null));
  var review = (await Review()).Queue.Count;
  return new(markers, unplaced, deadlines, byRegion, byProvider, alerts, surges, metrics, open.Count, open.Count(o => o.I.MucDo == "KhanCap"), review);
 }

 /// <summary>Phan dot 3 cua Sweep: canh bao dien rong (chuyen moi tao, het han), canh bao co so nhieu su co, niem phong nhat ky.</summary>
 static async Task SweepCommand(AppDbContext db, IThongBaoService notifications, DateTime now, DateOnly today, List<long> admins, CancellationToken token)
 {
  foreach (var a in await db.Set<CanhBaoKhuVuc>().Where(a => a.TrangThai == "DangChay").ToListAsync(token))
  {
   if (a.DenNgay < today) { await EndAlertCore(db, notifications, a, now, "Cảnh báo hết hạn"); continue; }
   await ApplyAlert(db, notifications, a, now, today);
  }
  await db.SaveChangesAsync(token);
  await SweepSurge(db, notifications, now, admins, token);
  await db.SaveChangesAsync(token);
  await SealLogs(db, null, now, token);
 }
}
