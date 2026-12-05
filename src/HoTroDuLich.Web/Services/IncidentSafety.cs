using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record SafetyMember(long Id, string Name, string? Phone, DiemDanhAnToan? CheckIn);
public sealed record GroupTaskView(ViecNhomSuCo Task, string Doer, string By);
/// <summary>Phan an toan va nhom cua trang su co (dot 2).</summary>
public sealed record IncidentSafetyView(List<SafetyMember> CheckIns, List<GroupTaskView> Tasks, List<(long Id, string Name)> People, bool CanSeeMedical, string? AffectedName,
 string? InsuranceName, string? InsuranceHotline, bool InsuranceRelevant);
public sealed record EmergencyStay(string Service, string Provider, string? Place, string? Address, string? Phone, DateOnly From, DateOnly To);
/// <summary>Trang khan cap dung duoc khi mat mang (service worker luu ban moi nhat).</summary>
public sealed record EmergencySheet(string Name, string? Phone, LienHeKhanCap? Contact, HoSoYTe? Medical, KeHoachChuyenDi? Plan, List<(string Name, string? Phone)> Members, List<EmergencyStay> Stays, DateTime BuiltAt);
public sealed record TimerView(HenGioAnToan Timer, string Plan, string? Activity);

public sealed class SafetyTimerInput
{
 public long PlanId { get; set; }
 public long? ActivityId { get; set; }
 [System.ComponentModel.DataAnnotations.MaxLength(200)] public string? Text { get; set; }
 /// <summary>Gio hen ve (gio Viet Nam).</summary>
 public DateTime? ReturnAt { get; set; }
 public string? Lat { get; set; }
 public string? Lng { get; set; }
}

public sealed class MedicalInput
{
 public string? BloodType { get; set; }
 public string? Allergies { get; set; }
 public string? Conditions { get; set; }
 public string? Medicines { get; set; }
 public string? InsuranceName { get; set; }
 public string? InsuranceNumber { get; set; }
 public string? InsuranceHotline { get; set; }
}

/// <summary>
/// Dot 2 cua xu ly su co: an toan va nhom.
/// - Hen gio an toan: qua gio hen 15 phut hoi lai, them 15 phut im lang thi tu tao su co khan cap, bao ca nhom kem vi tri cuoi.
/// - Diem danh an toan: su co khan cap trong chuyen nhieu nguoi thi moi nguoi bam "Toi an toan" hoac "Can giup".
/// - Viec trong nhom: nguoi trong chuyen tu giao viec cho nhau.
/// - Ho so y te, bao hiem: chi nguoi di cung va quan tri vien xem khi co su co khan cap dang mo, moi lan xem ghi nhat ky; bien ban in cho bao hiem.
/// - Su co he thong tu tao: co so huy don sat ngay, co so bi dinh chi/thu hoi, dich vu bi ngung cong bo; hoi khach khi qua gio nhan phong ma chua nhan, khi lich tre.
/// </summary>
public sealed partial class IncidentCaseService
{
 public const int TimerAskMinutes = 15, TimerAlarmMinutes = 30, CheckInRemindMinutes = 15, SystemDays = 3;
 public static readonly string[] BloodTypes = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];
 static readonly string[] InsuranceTypes = ["SucKhoeCaNhan", "MatGiayToTaiSan", "AnToanCaNhan", "DiChuyenGapSuCo"];
 public static string Short(string s, int n) => Cut(s.Trim(), n);
 public static string SourceLabel(string s) => s switch { "HeThong" => "Hệ thống tự ghi nhận", "HenGio" => "Quá hẹn giờ an toàn", _ => "Người trong chuyến báo" };

 // ---------- Tao su co tu he thong ----------
 sealed record SystemIncident(long PlanId, long Reporter, string Type, string? Situation, string Source, string Description, long? BookingId, bool ProviderSteps,
  bool Danger = false, bool LostStay = false, bool LostService = false, int? Delay = null, decimal? Lat = null, decimal? Lng = null, PlayStep[]? Steps = null, bool NotifyReporter = true, long? ActivityId = null, long[]? ActivityIds = null);

 /// <summary>Tao su co khong qua nguoi bam: buoc theo kich ban, gan hoat dong cua don, tinh muc do, bao ca chuyen. Don da co su co dang mo thi khong tao them.</summary>
 static async Task<TinhHuongPhatSinh?> CreateSystem(AppDbContext db, IThongBaoService notifications, SystemIncident x, DateTime now, DateOnly today)
 {
  if (x.BookingId is long b && await db.TinhHuongPhatSinh.AnyAsync(t => t.MaYeuCau == b && (t.GiaiDoan == "UngPho" || t.GiaiDoan == "KhacPhuc" || t.GiaiDoan == "ChoXacNhan"))) return null;
  var people = await PeopleOf(db, x.PlanId);
  var (play, book) = x.Steps != null ? ((Play?)null, (KichBanSuCo?)null) : await ResolvePlay(db, x.Type, x.Situation, x.BookingId);
  var i = new TinhHuongPhatSinh
  {
   MaKeHoach = x.PlanId, LoaiTinhHuong = x.Type, MoTa = Cut(x.Description, 2000), ThoiDiemGhiNhan = now, ThoiDiemCapNhat = now, ThoiDiemXayRa = now,
   MaNguoiBao = x.Reporter, MaYeuCau = x.BookingId, MucDo = x.Danger ? "KhanCap" : "Gap", GiaiDoan = "KhacPhuc", MaNguoiPhuTrach = x.Reporter,
   NguyHiem = x.Danger, MatChoO = x.LostStay, MatDichVu = x.LostService, TreLichPhut = x.Delay, SoNguoiAnhHuong = people.Count, ViDo = x.Lat, KinhDo = x.Lng,
   NguonTao = x.Source, TrangThaiXuLy = TrangThaiXuLyTinhHuong.ChuaGiaiQuyet, MaKichBan = book?.Id
  };
  db.Add(i); await db.SaveChangesAsync();
  var order = 0;
  foreach (var s in x.Steps ?? play!.Steps)
  {
   if (people.Count < 2 && s.Role == "DiCung") continue;
   db.Add(NewStep(i.MaTinhHuong, ++order, s.Text, s.Guide, false, s.Role, s.Action, null, now));
  }
  if (x.BookingId is long bk)
  {
   if (x.ProviderSteps)
   {
    db.Add(NewStep(i.MaTinhHuong, ++order, OfferStepText, AnswerGuide, true, "NhaCungCap", "TraLoiCoSo", AnswerMinutes(i.MucDo), now));
    db.Add(NewStep(i.MaTinhHuong, ++order, AcceptStepText, AcceptStepGuide, true, "NguoiGap", "ChapNhan", null, now));
   }
   var y = await db.YeuCauDatDichVu.AsNoTracking().SingleAsync(v => v.MaYeuCau == bk);
   var last = y.NgayKetThuc ?? y.NgayBatDau;
   foreach (var aid in await db.HoatDongLichTrinh.Where(a => a.MaKeHoach == x.PlanId && a.MaDichVu == y.MaDichVu && a.Ngay >= y.NgayBatDau && a.Ngay <= last && a.Ngay >= today).Select(a => a.MaHoatDong).ToListAsync())
    db.Add(new TinhHuongHoatDong { MaTinhHuong = i.MaTinhHuong, MaHoatDong = aid });
  }
  var extra = (x.ActivityIds ?? []).Concat(x.ActivityId is long one ? [one] : Array.Empty<long>()).Distinct().ToList();
  var linked = db.ChangeTracker.Entries<TinhHuongHoatDong>().Where(e => e.Entity.MaTinhHuong == i.MaTinhHuong).Select(e => e.Entity.MaHoatDong).ToHashSet();
  foreach (var act in await db.HoatDongLichTrinh.Where(a => extra.Contains(a.MaHoatDong) && a.MaKeHoach == x.PlanId).Select(a => a.MaHoatDong).ToListAsync())
   if (linked.Add(act)) db.Add(new TinhHuongHoatDong { MaTinhHuong = i.MaTinhHuong, MaHoatDong = act });
  LogSystem(db, i.MaTinhHuong, "GhiNhan", $"{SourceLabel(x.Source)}: {x.Description} Tác động: {ImpactText(i)}.", now);
  await db.SaveChangesAsync();
  var (sev, _) = await Evaluate(db, i, now, today);
  if (!x.Danger) i.MucDo = sev.Level;
  i.DiemNghiemTrong = sev.Score;
  foreach (var st in db.ChangeTracker.Entries<BuocXuLySuCo>().Select(e => e.Entity).Where(s => s.MaTinhHuong == i.MaTinhHuong && s.HanhDong == "TraLoiCoSo")) st.HanChot = now.AddMinutes(AnswerMinutes(i.MucDo));
  await Reassess(db, notifications, i, now, today, 0, "HeThong");
  var planName = await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.MaKeHoach == x.PlanId).Select(p => p.TenKeHoach).SingleAsync();
  if (book != null) LogSystem(db, i.MaTinhHuong, "KichBan", $"Áp dụng kịch bản “{book.TenHienThi}” phiên bản {book.PhienBan}.", now);
  var head = (i.MucDo == "KhanCap" ? "KHẨN CẤP · " : "") + (book?.MauThongBao is string tpl ? Template(tpl, planName, x.Type, x.Description) : Cut(x.Description, 160));
  foreach (var p in people.Where(p => x.NotifyReporter || p != x.Reporter)) notifications.Tao(p, "SuCo", head, Url(i.MaTinhHuong));
  if (x.ProviderSteps && await ProviderOf(db, x.BookingId) is long pa) notifications.Tao(pa, "SuCo", $"Khách báo sự cố với dịch vụ đã đặt (yêu cầu #{x.BookingId}): {Cut(x.Description, 120)} Gửi đề xuất trong {AnswerText(i.MucDo)}.", Url(i.MaTinhHuong));
  await db.SaveChangesAsync();
  return i;
 }

 static readonly PlayStep[] LostBookingSteps =
 [
  S("Tìm dịch vụ thay thế", "Chọn phương án “Thay bằng cơ sở gần” hoặc tự chọn tối đa 3 cơ sở; cơ sở xác nhận đầu tiên nhận đơn, các yêu cầu khác tự rút.", action: "TimThayThe"),
  S("Liên hệ cơ sở cũ về tiền cọc đã trả (nếu có)", "Nền tảng không giữ tiền. Cơ sở không hoàn cọc thì nhờ quản trị viên xem xét trong sự cố này."),
 ];

 /// <summary>
 /// Don da xac nhan trong {SystemDays} ngay toi bi anh huong vi phia co so: co so huy, bi thu hoi (don da huy), bi tam dinh chi hoac dich vu bi ngung cong bo (don con giu nhung khong chac).
 /// Tao san su co cho chuyen di de khach co ngay phuong an thay the, khong phai tu bao.
 /// </summary>
 public static async Task ProviderProblem(AppDbContext db, IThongBaoService notifications, YeuCauDatDichVu y, string what, bool cancelled, DateTime now, DateOnly today)
 {
  if (y.MaKeHoach is not long plan || y.NgayBatDau > today.AddDays(SystemDays) || (y.NgayKetThuc ?? y.NgayBatDau) < today) return;
  var s = await db.DichVuDuLich.AsNoTracking().Where(d => d.MaDichVu == y.MaDichVu).Select(d => new { d.TenDichVu, d.LoaiDichVu }).SingleAsync();
  var stay = PlanRules.IsStayKind(s.LoaiDichVu);
  await CreateSystem(db, notifications, new SystemIncident(plan, y.MaTaiKhoan, stay ? "LuuTruCoVanDe" : "DichVuCoVanDe", null, "HeThong",
   $"{what} — đơn #{y.MaYeuCau} ({s.TenDichVu}, {y.NgayBatDau:dd/MM}).", y.MaYeuCau, ProviderSteps: false,
   LostStay: cancelled && stay && y.NgayBatDau <= today.AddDays(1), LostService: cancelled, Steps: LostBookingSteps), now, today);
 }

 // ---------- Diem danh an toan ----------
 /// <summary>Su co khan cap dang mo trong chuyen co tu hai nguoi: mo diem danh mot lan cho moi nguoi.</summary>
 static async Task EnsureCheckIn(AppDbContext db, IThongBaoService notifications, TinhHuongPhatSinh i, DateTime now, long actor)
 {
  if (i.MucDo != "KhanCap" || !IsOpen(i) || await db.Set<DiemDanhAnToan>().AnyAsync(d => d.MaTinhHuong == i.MaTinhHuong)) return;
  var people = await PeopleOf(db, i.MaKeHoach);
  if (people.Count < 2) return;
  foreach (var p in people) db.Add(new DiemDanhAnToan { MaTinhHuong = i.MaTinhHuong, MaTaiKhoan = p, TrangThai = "Cho", ThoiDiemTao = now });
  LogSystem(db, i.MaTinhHuong, "DiemDanh", $"Mở điểm danh an toàn cho {people.Count} người trong chuyến.", now);
  foreach (var p in people.Where(p => p != actor)) notifications.Tao(p, "SuCo", "ĐIỂM DANH AN TOÀN: chuyến đi có sự cố khẩn cấp. Bấm “Tôi an toàn” hoặc “Cần giúp”.", Url(i.MaTinhHuong) + "#diem-danh");
 }

 public async Task CheckIn(long id, bool safe, string? note)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến điểm danh.", 403);
  var t = (note ?? "").Trim(); Require(t.Length <= 300, "Tối đa 300 ký tự.", 422);
  await Execute(async () =>
  {
   var row = await db.Set<DiemDanhAnToan>().SingleOrDefaultAsync(d => d.MaTinhHuong == id && d.MaTaiKhoan == UserId) ?? throw new BusinessException("Sự cố này không có điểm danh của bạn.", 404);
   row.TrangThai = safe ? "AnToan" : "CanGiup"; row.ThoiDiemTraLoi = Clock.BayGioUtc; row.GhiChu = t.Length == 0 ? null : t;
   var me = await db.HoSoNguoiDung.AsNoTracking().Where(p => p.MaTaiKhoan == UserId).Select(p => p.TenHienThi).FirstOrDefaultAsync() ?? "Một thành viên";
   Log(id, a.Viewer, "DiemDanh", (safe ? "An toàn" : "CẦN GIÚP") + (t.Length > 0 ? ": " + t : "."));
   if (!safe)
   {
    var phone = await db.TaiKhoan.AsNoTracking().Where(x => x.MaTaiKhoan == UserId).Select(x => x.SoDienThoai).FirstOrDefaultAsync();
    Tell(await TripPeople(a.I.MaKeHoach), $"{me} CẦN GIÚP" + (t.Length > 0 ? ": " + Cut(t, 120) : "") + (phone != null ? $" · gọi {phone}" : ""), id);
   }
  });
 }

 // ---------- Viec trong nhom ----------
 public async Task AddTask(long id, string? text, long assignee, DateTime? due)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến giao việc.", 403);
  var t = (text ?? "").Trim(); Require(t.Length is >= 3 and <= 200, "Ghi việc cần làm (3–200 ký tự).", 422);
  Require(await IsTripPeople(a.I.MaKeHoach, assignee), "Người nhận việc phải ở trong chuyến.", 422);
  var now = Clock.BayGioUtc;
  DateTime? dueUtc = due is DateTime d ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(d, DateTimeKind.Unspecified), Vn) : null;
  Require(dueUtc == null || (dueUtc > now && dueUtc <= now.AddDays(7)), "Hạn phải sau bây giờ và trong 7 ngày.", 422);
  await Execute(async () =>
  {
   Require(await db.Set<ViecNhomSuCo>().CountAsync(v => v.MaTinhHuong == id) < 30, "Tối đa 30 việc cho một sự cố.", 409);
   db.Add(new ViecNhomSuCo { MaTinhHuong = id, NoiDung = t, MaNguoiLam = assignee, MaNguoiGiao = UserId, Han = dueUtc, TrangThai = "Cho", ThoiDiemTao = now });
   var name = await db.HoSoNguoiDung.AsNoTracking().Where(p => p.MaTaiKhoan == assignee).Select(p => p.TenHienThi).FirstOrDefaultAsync() ?? "thành viên";
   Log(id, a.Viewer, "ViecNhom", $"Giao việc cho {(assignee == UserId ? "mình" : name)}: {t}" + (dueUtc != null ? $" (hạn {When(dueUtc)})" : "") + ".");
   if (assignee != UserId) notifications.Tao(assignee, "SuCo", "Bạn được giao việc trong sự cố: " + Cut(t, 140) + (dueUtc != null ? $" · hạn {When(dueUtc)}" : ""), Url(id) + "#viec-nhom");
  });
 }

 public async Task UpdateTask(long id, long taskId, string? decision, string? note)
 {
  var a = await Open(id);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến.", 403);
  Require(decision is "Xong" or "Huy", "Thao tác không hợp lệ.", 400);
  var t = (note ?? "").Trim(); Require(t.Length <= 300, "Tối đa 300 ký tự.", 422);
  await Execute(async () =>
  {
   var v = await db.Set<ViecNhomSuCo>().SingleOrDefaultAsync(x => x.Id == taskId && x.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy việc.", 404);
   Require(v.TrangThai == "Cho", "Việc này đã cập nhật.", 409);
   Require(v.MaNguoiLam == UserId || v.MaNguoiGiao == UserId, "Chỉ người nhận hoặc người giao việc cập nhật.", 403);
   v.TrangThai = decision!; v.KetQua = t.Length == 0 ? null : t; v.ThoiDiemXong = Clock.BayGioUtc;
   Log(id, a.Viewer, "ViecNhom", (decision == "Xong" ? "Xong việc: " : "Bỏ việc: ") + v.NoiDung + (t.Length > 0 ? " — " + t : "") + ".");
   var other = v.MaNguoiLam == UserId ? v.MaNguoiGiao : v.MaNguoiLam;
   if (other != UserId) notifications.Tao(other, "SuCo", (decision == "Xong" ? "Đã xong việc: " : "Đã bỏ việc: ") + Cut(v.NoiDung, 140), Url(id) + "#viec-nhom");
  });
 }

 // ---------- Ho so y te, bao hiem ----------
 public async Task<HoSoYTe?> MyMedical() => UserId == 0 ? null : await db.Set<HoSoYTe>().AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId);

 public async Task SaveMedical(MedicalInput x)
 {
  RoleRequired(Traveler);
  static string? T(string? v, int n) => string.IsNullOrWhiteSpace(v) ? null : Cut(v.Trim(), n);
  var blood = string.IsNullOrWhiteSpace(x.BloodType) ? null : x.BloodType.Trim().ToUpperInvariant();
  Require(blood == null || BloodTypes.Contains(blood), "Chọn nhóm máu trong danh sách.", 422);
  var hotline = NormalizePhone(x.InsuranceHotline);
  Require(string.IsNullOrWhiteSpace(x.InsuranceHotline) || (hotline != null && hotline.Length <= 15), "Số hotline bảo hiểm không hợp lệ.", 422);
  var number = T(x.InsuranceNumber, 50);
  Require(number == null || number.All(c => c < 128), "Số hợp đồng chỉ gồm chữ không dấu, số và ký hiệu.", 422);
  var empty = blood == null && new[] { x.Allergies, x.Conditions, x.Medicines, x.InsuranceName, x.InsuranceNumber, x.InsuranceHotline }.All(string.IsNullOrWhiteSpace);
  await Execute(async () =>
  {
   var row = await db.Set<HoSoYTe>().SingleOrDefaultAsync(r => r.MaTaiKhoan == UserId);
   if (empty) { if (row != null) db.Remove(row); return; }
   if (row == null) { row = new HoSoYTe { MaTaiKhoan = UserId }; db.Add(row); }
   row.NhomMau = blood; row.DiUng = T(x.Allergies, 300); row.BenhNen = T(x.Conditions, 300); row.ThuocDangDung = T(x.Medicines, 300);
   row.BaoHiemHang = T(x.InsuranceName, 100); row.BaoHiemSoHopDong = number; row.BaoHiemHotline = hotline; row.ThoiDiemCapNhat = Clock.BayGioUtc;
  });
 }

 /// <summary>Nguoi gap su co tu xem luon duoc; nguoi khac trong chuyen va quan tri vien chi khi su co khan cap dang mo.</summary>
 static bool MedicalAllowed(TinhHuongPhatSinh i, string viewer, long user) =>
  (i.MaNguoiGap ?? i.MaNguoiBao) == user || (viewer is "NguoiGap" or "DiCung" or "QuanTri" && IsOpen(i) && i.MucDo == "KhanCap");

 /// <summary>Xem thong tin y te cua nguoi gap su co; nguoi khac xem thi ghi nhat ky va bao nguoi do.</summary>
 public async Task<(HoSoYTe? Medical, string Name, LienHeKhanCap? Contact, bool Self)> MedicalFor(long id)
 {
  var a = await Open(id, false);
  Require(MedicalAllowed(a.I, a.Viewer, UserId), "Thông tin y tế chỉ hiện khi sự cố khẩn cấp đang mở.", 403);
  var who = a.I.MaNguoiGap ?? a.I.MaNguoiBao ?? a.Plan.MaTaiKhoan;
  var med = await db.Set<HoSoYTe>().AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == who);
  var name = await db.HoSoNguoiDung.AsNoTracking().Where(p => p.MaTaiKhoan == who).Select(p => p.TenHienThi).FirstOrDefaultAsync() ?? "Người gặp sự cố";
  var contact = await db.Set<LienHeKhanCap>().AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == who);
  if (who != UserId)
   await Execute(async () =>
   {
    Log(id, a.Viewer, "XemYTe", $"Xem thông tin y tế, bảo hiểm của {name}.");
    notifications.Tao(who, "SuCo", "Thông tin y tế của bạn vừa được xem trong sự cố khẩn cấp (đã ghi nhật ký).", Url(id));
    await Task.CompletedTask;
   });
  return (med, name, contact, who == UserId);
 }

 async Task<IncidentSafetyView> Safety(TinhHuongPhatSinh i, string viewer, bool realNames = false)
 {
  if (viewer == "NhaCungCap") return new([], [], [], false, null, null, null, false);
  var people = await TripPeople(i.MaKeHoach);
  var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => people.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
  var phones = await db.TaiKhoan.AsNoTracking().Where(t => people.Contains(t.MaTaiKhoan)).ToDictionaryAsync(t => t.MaTaiKhoan, t => t.SoDienThoai);
  var rows = await db.Set<DiemDanhAnToan>().AsNoTracking().Where(d => d.MaTinhHuong == i.MaTinhHuong).ToListAsync();
  string N(long x) => x == UserId && !realNames ? "Bạn" : names.GetValueOrDefault(x) ?? "Thành viên";
  var checkins = rows.Count == 0 ? [] : people.Select(p => new SafetyMember(p, N(p), phones.GetValueOrDefault(p), rows.FirstOrDefault(r => r.MaTaiKhoan == p)))
   .OrderBy(m => m.CheckIn?.TrangThai switch { "CanGiup" => 0, "Cho" => 1, _ => 2 }).ToList();
  var tasks = (await db.Set<ViecNhomSuCo>().AsNoTracking().Where(v => v.MaTinhHuong == i.MaTinhHuong).OrderBy(v => v.TrangThai != "Cho").ThenBy(v => v.Id).ToListAsync())
   .Select(v => new GroupTaskView(v, N(v.MaNguoiLam), N(v.MaNguoiGiao))).ToList();
  var who = i.MaNguoiGap ?? i.MaNguoiBao;
  var ins = who == null ? null : await db.Set<HoSoYTe>().AsNoTracking().Where(x => x.MaTaiKhoan == who).Select(x => new { x.BaoHiemHang, x.BaoHiemHotline }).FirstOrDefaultAsync();
  return new(checkins, tasks, people.Select(p => (p, N(p))).ToList(), MedicalAllowed(i, viewer, UserId), who == null ? null : N(who.Value),
   ins?.BaoHiemHang, ins?.BaoHiemHotline, InsuranceTypes.Contains(i.LoaiTinhHuong) || i.NguyHiem);
 }

 // ---------- Hen gio an toan ----------
 public async Task<List<TimerView>> MyTimers()
 {
  RoleRequired(Traveler);
  var since = Clock.BayGioUtc.AddDays(-2);
  return await (from t in db.Set<HenGioAnToan>().AsNoTracking() where t.MaTaiKhoan == UserId && (t.TrangThai == "DangDi" || t.BatDau >= since)
                join p in db.KeHoachChuyenDi.AsNoTracking() on t.MaKeHoach equals p.MaKeHoach
                orderby t.TrangThai == "DangDi" descending, t.Id descending
                select new TimerView(t, p.TenKeHoach, db.HoatDongLichTrinh.Where(a => a.MaHoatDong == t.MaHoatDong).Select(a => a.NoiDung).FirstOrDefault())).Take(10).ToListAsync();
 }

 public async Task<long> StartTimer(SafetyTimerInput x)
 {
  RoleRequired(Traveler);
  Require(await IsTripPeople(x.PlanId, UserId), "Chỉ người trong chuyến đi hẹn giờ được.", 403);
  var plan = await db.KeHoachChuyenDi.AsNoTracking().SingleAsync(p => p.MaKeHoach == x.PlanId);
  var today = Clock.HomNay; var now = Clock.BayGioUtc;
  Require(today >= plan.NgayBatDau.AddDays(-1) && today <= plan.NgayKetThuc, "Chỉ hẹn giờ trong thời gian chuyến đi.", 422);
  if (x.ActivityId is long act) Require(await db.HoatDongLichTrinh.AnyAsync(a => a.MaHoatDong == act && a.MaKeHoach == x.PlanId), "Hoạt động không thuộc chuyến đi.", 422);
  var text = (x.Text ?? "").Trim();
  if (text.Length == 0 && x.ActivityId is long a2) text = await db.HoatDongLichTrinh.Where(a => a.MaHoatDong == a2).Select(a => a.NoiDung).SingleAsync();
  Require(text.Length is >= 3 and <= 200, "Ghi đi đâu, làm gì (3–200 ký tự).", 422);
  Require(x.ReturnAt != null, "Chọn giờ hẹn về.", 422);
  var back = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(x.ReturnAt!.Value, DateTimeKind.Unspecified), Vn);
  Require(back >= now.AddMinutes(10) && back <= now.AddHours(24), "Giờ hẹn về từ 10 phút đến 24 giờ kể từ bây giờ.", 422);
  var lat = IncidentCreateInput.Coord(x.Lat); var lng = IncidentCreateInput.Coord(x.Lng);
  if (lat == null || lng == null || lat is < -90 or > 90 || lng is < -180 or > 180) { lat = null; lng = null; }
  HenGioAnToan t = null!;
  await Execute(async () =>
  {
   Require(!await db.Set<HenGioAnToan>().AnyAsync(h => h.MaTaiKhoan == UserId && h.TrangThai == "DangDi"), "Bạn đang có một hẹn giờ. Bấm “Đã về” hoặc hủy hẹn đó trước.", 409);
   t = new HenGioAnToan { MaKeHoach = x.PlanId, MaTaiKhoan = UserId, MaHoatDong = x.ActivityId, NoiDung = text, BatDau = now, HenVe = back, ViDo = lat, KinhDo = lng, TrangThai = "DangDi" };
   db.Add(t); await Task.CompletedTask;
  });
  return t.Id;
 }

 /// <summary>Da ve (DaVe), gia han them phut, hoac huy. Da ve sau khi he thong tao su co: bao ca nhom va ghi vao su co.</summary>
 public async Task TimerAction(long timerId, string? action, int? minutes)
 {
  RoleRequired(Traveler);
  Require(action is "DaVe" or "GiaHan" or "Huy", "Thao tác không hợp lệ.", 400);
  if (action == "GiaHan") Require(minutes is >= 15 and <= 240, "Gia hạn từ 15 đến 240 phút.", 422);
  await Execute(async () =>
  {
   var t = await db.Set<HenGioAnToan>().SingleOrDefaultAsync(h => h.Id == timerId && h.MaTaiKhoan == UserId) ?? throw new BusinessException("Không tìm thấy hẹn giờ.", 404);
   var now = Clock.BayGioUtc;
   if (t.TrangThai == "SuCo" && action == "DaVe" && t.MaTinhHuong is long iid)
   {
    t.TrangThai = "DaVe"; t.ThoiDiemVe = now;
    if (await db.Set<DiemDanhAnToan>().SingleOrDefaultAsync(d => d.MaTinhHuong == iid && d.MaTaiKhoan == UserId) is { } row && row.TrangThai != "AnToan") { row.TrangThai = "AnToan"; row.ThoiDiemTraLoi = now; row.GhiChu = "Đã về (hẹn giờ an toàn)"; }
    db.Add(new NhatKySuCo { MaTinhHuong = iid, MaNguoi = UserId, VaiTro = "NguoiGap", Loai = "HenGio", NoiDung = "Đã về an toàn (bấm “Đã về” sau khi hệ thống báo động). Đóng sự cố nếu không còn gì cần xử lý.", ThoiDiem = now });
    foreach (var p in (await TripPeople(t.MaKeHoach)).Where(p => p != UserId)) notifications.Tao(p, "SuCo", "Người quá hẹn giờ an toàn đã báo về an toàn.", Url(iid));
    return;
   }
   Require(t.TrangThai == "DangDi", "Hẹn giờ này đã kết thúc.", 409);
   if (action == "DaVe") { t.TrangThai = "DaVe"; t.ThoiDiemVe = now; }
   else if (action == "Huy") t.TrangThai = "Huy";
   else { var from = t.HenVe > now ? t.HenVe : now; t.HenVe = from.AddMinutes(minutes!.Value); t.DaHoi = false; Require(t.HenVe <= t.BatDau.AddHours(36), "Không gia hạn quá 36 giờ kể từ lúc đi.", 422); }
   await Task.CompletedTask;
  });
 }

 // ---------- Tin hieu: hoi khach ----------
 public async Task<(TinHieuSuCo Signal, string Plan)> Signal(long signalId)
 {
  RoleRequired(Traveler);
  var s = await db.Set<TinHieuSuCo>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == signalId && x.MaTaiKhoan == UserId) ?? throw new BusinessException("Không tìm thấy câu hỏi.", 404);
  return (s, await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.MaKeHoach == s.MaKeHoach).Select(p => p.TenKeHoach).SingleAsync());
 }

 /// <summary>Khach tra loi tin hieu: on thi thoi; co van de thi tao su co (chua nhan phong: co so phai de xuat; tre lich: tinh anh huong day chuyen).</summary>
 public async Task<long?> AnswerSignal(long signalId, bool problem, int? minutes, string? note)
 {
  RoleRequired(Traveler);
  var t = (note ?? "").Trim(); Require(t.Length <= 500, "Tối đa 500 ký tự.", 422);
  long? created = null;
  await Execute(async () =>
  {
   var s = await db.Set<TinHieuSuCo>().SingleOrDefaultAsync(x => x.Id == signalId && x.MaTaiKhoan == UserId) ?? throw new BusinessException("Không tìm thấy câu hỏi.", 404);
   Require(s.TraLoi == null, "Bạn đã trả lời câu hỏi này.", 409);
   var now = Clock.BayGioUtc; s.TraLoi = problem ? "SuCo" : "On"; s.ThoiDiemTraLoi = now;
   if (!problem) return;
   if (s.Loai == "TreLich") Require(minutes is >= 10 and <= 1440, "Ghi khoảng bao nhiêu phút trễ (10–1440).", 422);
   var i = s.Loai == "NhanPhong"
    ? await CreateSystem(db, notifications, new SystemIncident(s.MaKeHoach, UserId, "LuuTruCoVanDe", null, "HeThong",
       "Chưa nhận được phòng: " + s.NoiDung + (t.Length > 0 ? " Khách ghi: " + t : ""), s.MaYeuCau, ProviderSteps: true, LostStay: true, LostService: true), now, Clock.HomNay)
    : await CreateSystem(db, notifications, new SystemIncident(s.MaKeHoach, UserId, "Khac", null, "HeThong",
       $"Lịch hôm nay trễ khoảng {minutes} phút. " + s.NoiDung + (t.Length > 0 ? " Khách ghi: " + t : ""), null, false, Delay: minutes, ActivityId: s.MaHoatDong), now, Clock.HomNay);
   Require(i != null, "Đơn này đã có sự cố đang xử lý. Cập nhật trong sự cố đó.", 409);
   s.MaTinhHuong = i!.MaTinhHuong; created = i.MaTinhHuong;
  });
  return created;
 }

 // ---------- Quy tac nen dot 2 ----------
 static async Task SweepSafety(AppDbContext db, IThongBaoService notifications, DateTime now, DateOnly today, CancellationToken token)
 {
  // Hen gio an toan: qua 15 phut hoi lai; qua 30 phut tao su co khan cap.
  foreach (var t in await db.Set<HenGioAnToan>().Where(h => h.TrangThai == "DangDi" && h.HenVe <= now.AddMinutes(-TimerAskMinutes)).Take(50).ToListAsync(token))
  {
   if (t.HenVe <= now.AddMinutes(-TimerAlarmMinutes))
   {
    var name = await db.HoSoNguoiDung.AsNoTracking().Where(p => p.MaTaiKhoan == t.MaTaiKhoan).Select(p => p.TenHienThi).FirstOrDefaultAsync() ?? "Một thành viên";
    var where = t.ViDo != null ? $" Vị trí lúc đi: https://www.google.com/maps?q={t.ViDo.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)},{t.KinhDo!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}." : "";
    var i = await CreateSystem(db, notifications, new SystemIncident(t.MaKeHoach, t.MaTaiKhoan, "AnToanCaNhan", "lacnhom", "HenGio",
     $"{name} chưa báo về sau hẹn giờ an toàn: “{t.NoiDung}”, hẹn về {When(t.HenVe)}, đi từ {When(t.BatDau)}.{where} Gọi ngay cho {name}.", null, false, Danger: true, Lat: t.ViDo, Lng: t.KinhDo, NotifyReporter: false), now, today);
    t.TrangThai = "SuCo"; t.MaTinhHuong = i?.MaTinhHuong;
    if (i != null) notifications.Tao(t.MaTaiKhoan, "SuCo", $"Bạn quá hẹn giờ an toàn {TimerAlarmMinutes} phút nên hệ thống đã báo người đi cùng. Nếu bạn ổn, bấm “Đã về” để báo cả nhóm.", "/Support#hen-gio");
   }
   else if (!t.DaHoi)
   {
    t.DaHoi = true;
    notifications.Tao(t.MaTaiKhoan, "SuCo", $"Quá giờ hẹn về ({When(t.HenVe)}): bạn đã về an toàn chưa? Bấm “Đã về” hoặc gia hạn; {TimerAlarmMinutes - TimerAskMinutes} phút nữa không trả lời, hệ thống báo người đi cùng.", "/Support#hen-gio");
   }
  }
  await db.SaveChangesAsync(token);
  // Diem danh: nhac mot lan nguoi chua tra loi.
  var remindBefore = now.AddMinutes(-CheckInRemindMinutes);
  foreach (var d in await (from d in db.Set<DiemDanhAnToan>() join i in db.TinhHuongPhatSinh on d.MaTinhHuong equals i.MaTinhHuong
                           where d.TrangThai == "Cho" && !d.DaNhac && d.ThoiDiemTao <= remindBefore && (i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan") select d).Take(100).ToListAsync(token))
  { d.DaNhac = true; notifications.Tao(d.MaTaiKhoan, "SuCo", "Nhắc điểm danh an toàn: nhóm chưa biết bạn có an toàn không.", Url(d.MaTinhHuong) + "#diem-danh"); }
  await db.SaveChangesAsync(token);
  var local = Local(now);
  if (local.Hour is < 7 or >= 23) return;
  // Chua nhan phong: don luu tru bat dau hom nay, qua gio nhan phong 3 tieng, chua hoi.
  var stays = await (from y in db.YeuCauDatDichVu.AsNoTracking() join s in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals s.MaDichVu
                     where y.TrangThai == TrangThaiYeuCau.DaXacNhan && y.NgayBatDau == today && y.MaKeHoach != null
                      && !db.Set<TinHieuSuCo>().Any(x => x.Loai == "NhanPhong" && x.MaYeuCau == y.MaYeuCau)
                      && !db.TinhHuongPhatSinh.Any(x => x.MaYeuCau == y.MaYeuCau && (x.GiaiDoan == "KhacPhuc" || x.GiaiDoan == "ChoXacNhan"))
                     select new { Y = y, s.TenDichVu, s.LoaiDichVu }).Take(100).ToListAsync(token);
  stays = stays.Where(x => PlanRules.IsStayKind(x.LoaiDichVu)).ToList();
  if (stays.Count > 0)
  {
   var times = await new PlanCheckService(db).Times(stays.Select(x => x.Y));
   foreach (var x in stays)
   {
    var checkIn = times.GetValueOrDefault(x.Y.MaYeuCau)?.CheckIn ?? new TimeOnly(14, 0);
    if (TimeOnly.FromDateTime(local) < checkIn.AddHours(3) || checkIn.Hour >= 21) continue;
    var sig = new TinHieuSuCo { Loai = "NhanPhong", MaKeHoach = x.Y.MaKeHoach!.Value, MaTaiKhoan = x.Y.MaTaiKhoan, MaYeuCau = x.Y.MaYeuCau, Ngay = today, ThoiDiemHoi = now,
     NoiDung = $"{x.TenDichVu} (đơn #{x.Y.MaYeuCau}), nhận phòng từ {checkIn:HH\\:mm} hôm nay." };
    db.Add(sig); await db.SaveChangesAsync(token);
    notifications.Tao(sig.MaTaiKhoan, "SuCo", $"Bạn đã nhận phòng ở {x.TenDichVu} chưa? Có vấn đề thì bấm để báo, cơ sở phải trả lời trong hạn.", "/Support/tin-hieu/" + sig.Id);
   }
  }
  // Tre lich: chuyen dang di, hoat dong co gio hom nay qua gio ket thuc 2 tieng ma chua danh dau; hoi chu chuyen mot lan moi ngay.
  var nowTime = TimeOnly.FromDateTime(local);
  var trips = await (from g in db.Set<TripProgress>().AsNoTracking() join p in db.KeHoachChuyenDi.AsNoTracking() on g.PlanId equals p.MaKeHoach
                     where g.DepartedAt != null && g.FinishedAt == null && p.NgayBatDau <= today && p.NgayKetThuc >= today
                      && !db.Set<TinHieuSuCo>().Any(x => x.Loai == "TreLich" && x.MaKeHoach == p.MaKeHoach && x.Ngay == today)
                     select new { p.MaKeHoach, p.MaTaiKhoan }).Take(100).ToListAsync(token);
  foreach (var p in trips)
  {
   var acts = await db.HoatDongLichTrinh.AsNoTracking().Where(a => a.MaKeHoach == p.MaKeHoach && a.Ngay == today && a.Gio != null && a.HoanThanhLuc == null && a.BoQuaLuc == null).ToListAsync(token);
   var late = acts.Where(a => a.Gio!.Value.ToTimeSpan().TotalMinutes + (a.ThoiLuongPhut ?? 60) + 120 <= nowTime.ToTimeSpan().TotalMinutes).OrderBy(a => a.Gio).FirstOrDefault();
   if (late == null) continue;
   var sig = new TinHieuSuCo { Loai = "TreLich", MaKeHoach = p.MaKeHoach, MaTaiKhoan = p.MaTaiKhoan, MaHoatDong = late.MaHoatDong, Ngay = today, ThoiDiemHoi = now,
    NoiDung = $"“{late.NoiDung}” lúc {late.Gio:HH\\:mm} đã quá giờ hơn 2 tiếng mà chưa đánh dấu xong." };
   db.Add(sig); await db.SaveChangesAsync(token);
   notifications.Tao(p.MaTaiKhoan, "SuCo", $"Lịch hôm nay có bị trễ không? {sig.NoiDung}", "/Support/tin-hieu/" + sig.Id);
  }
 }
 // ---------- Trang khan cap, bien ban ----------
 public async Task<IncidentSafetyView> SafetyFor(long id, bool realNames = false) { var a = await Open(id, false); return await Safety(a.I, a.Viewer, realNames); }

 /// <summary>Thong tin can khi mat mang: so khan cap, nguoi than, y te cua minh, cho o va nguoi trong chuyen dang di (hoac sap di).</summary>
 public async Task<EmergencySheet> Sheet()
 {
  RoleRequired(Traveler);
  var today = Clock.HomNay;
  var name = await db.HoSoNguoiDung.AsNoTracking().Where(p => p.MaTaiKhoan == UserId).Select(p => p.TenHienThi).FirstOrDefaultAsync() ?? "";
  var phone = await db.TaiKhoan.AsNoTracking().Where(t => t.MaTaiKhoan == UserId).Select(t => t.SoDienThoai).FirstOrDefaultAsync();
  var contact = await db.Set<LienHeKhanCap>().AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId);
  var med = await db.Set<HoSoYTe>().AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId);
  var plan = (await MyTrips()).Where(p => p.NgayKetThuc >= today && p.NgayBatDau <= today.AddDays(3)).OrderBy(p => p.NgayBatDau).FirstOrDefault();
  List<(string, string?)> members = []; List<EmergencyStay> stays = [];
  if (plan != null)
  {
   var ids = (await TripPeople(plan.MaKeHoach)).Where(x => x != UserId).ToList();
   var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => ids.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
   var phones = await db.TaiKhoan.AsNoTracking().Where(t => ids.Contains(t.MaTaiKhoan)).ToDictionaryAsync(t => t.MaTaiKhoan, t => t.SoDienThoai);
   members = ids.Select(x => (names.GetValueOrDefault(x) ?? "Thành viên", phones.GetValueOrDefault(x))).ToList();
   var rows = await (from y in db.YeuCauDatDichVu.AsNoTracking() join sv in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals sv.MaDichVu join p in db.NhaCungCapDichVu.AsNoTracking() on sv.MaNhaCungCap equals p.MaNhaCungCap
                     where y.MaKeHoach == plan.MaKeHoach && y.TrangThai == TrangThaiYeuCau.DaXacNhan && (y.NgayKetThuc ?? y.NgayBatDau) >= today
                     let br = db.Set<YeuCauDatCoSo>().Where(b => b.RequestId == y.MaYeuCau).FirstOrDefault()
                     orderby y.NgayBatDau
                     select new { y.NgayBatDau, y.NgayKetThuc, sv.TenDichVu, sv.LoaiDichVu, sv.DiaChiPhucVu, p.TenDonVi, p.SoDienThoai, Branch = br == null ? null : br.BranchName, Address = br == null ? null : br.Address,
                      BranchPhone = br == null ? null : db.Set<CoSoDichVu>().Where(c => c.Id == br.BranchId).Select(c => c.Phone).FirstOrDefault() }).Take(30).ToListAsync();
   stays = rows.Where(r => PlanRules.IsStayKind(r.LoaiDichVu) || r.NgayBatDau <= today.AddDays(1))
    .Select(r => new EmergencyStay(r.TenDichVu, r.TenDonVi, r.Branch, r.Address ?? r.DiaChiPhucVu, r.BranchPhone ?? r.SoDienThoai, r.NgayBatDau, r.NgayKetThuc ?? r.NgayBatDau)).Take(10).ToList();
  }
  return new(name, phone, contact, med, plan, members, stays, Clock.BayGioUtc);
 }
}
