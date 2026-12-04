using System.Text.Json;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed class IncidentCreateInput
{
 public long PlanId { get; set; }
 public string Type { get; set; } = "Khac";
 /// <summary>Tinh huong cu the tu hop "Can giup" (lacnhom, thientai, lua...), chon kich ban sat hon loai chung.</summary>
 public string? Situation { get; set; }
 public string? Level { get; set; }
 [System.ComponentModel.DataAnnotations.MaxLength(2000)] public string? Description { get; set; }
 [System.ComponentModel.DataAnnotations.MaxLength(300)] public string? Location { get; set; }
 public DateTime? HappenedAt { get; set; }
 /// <summary>Toa do dang chuoi bat bien ("16.0544"): bind theo van hoa vi-VN se doc dau cham la phan cach nghin.</summary>
 public string? Lat { get; set; }
 public string? Lng { get; set; }
 public static decimal? Coord(string? v) => decimal.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? Math.Round(d, 6) : null;
 public long? BookingId { get; set; }
 public List<long> ActivityIds { get; set; } = [];
 public long? ActivityId { get; set; }
 public List<IFormFile> Photos { get; set; } = [];
}

public sealed record IncidentStepView(BuocXuLySuCo Step, string? Doer, bool Overdue, bool CanAct);
public sealed record IncidentActivityView(HoatDongLichTrinh Activity, TinhHuongHoatDong Link);
public sealed record IncidentLogView(NhatKySuCo Log, string Who);
public sealed record IncidentBookingView(YeuCauDatDichVu Booking, string Service, long ServiceId, string Provider, string ProviderPhone);
public sealed record IncidentPage(TinhHuongPhatSinh Incident, KeHoachChuyenDi Plan, string Viewer, List<IncidentStepView> Steps,
 List<IncidentActivityView> Activities, List<IncidentLogView> Log, IncidentBookingView? Booking, List<IncidentBookingView> PlanBookings,
 List<HoatDongLichTrinh> PlanActivities, string Reporter, string? Handler, string? Admin, LienHeKhanCap? Emergency, int EvidenceCount,
 List<string> Missing, bool IsReporter, bool CanReopen, List<TripMemberDto> Members,
 List<IncidentReplacement> Replacements, List<IncidentAlternative> Alternatives, string? AlternativesNote, ProviderIncidentStats? ProviderStats, long? ProviderId,
 Dictionary<long, long> ProposalBookings);
public sealed record IncidentReplacement(YeuCauDatDichVu Booking, string Service, string Provider, string? Branch, string? Phone, DateTime SentAt);
public sealed record IncidentAlternative(long ServiceId, long BranchId, string Service, string Provider, string Branch, string Address, string? Phone, decimal? Price, double? Km);
/// <summary>Ho so xu ly su co cua mot nha cung cap: chi cong khai khi du so truong hop (tranh mot vai bao cao lam lech).</summary>
public sealed record ProviderIncidentStats(int Reviewed, int AtFault, int NotDone, int Answered, int AnsweredOnTime)
{
 public const int PublicMin = 5;
 public bool ShowFault => Reviewed >= PublicMin;
 public bool ShowAnswer => Answered >= PublicMin;
 public int OnTimePercent => Answered == 0 ? 0 : (int)Math.Round(100.0 * AnsweredOnTime / Answered);
}
public sealed record IncidentRow(TinhHuongPhatSinh Incident, string Plan, string Destination, int StepsLeft, bool Overdue, string Reporter);

/// <summary>
/// Xu ly su co trong chuyen di, chi hua nhung gi nen tang lam duoc (docs/THIET_KE_XU_LY_SU_CO.md):
/// - Nguy hiem: goi 115/113 va gui vi tri bang ung dung cua dien thoai; nguoi di cung duoc bao; nen tang KHONG truc cuu ho.
/// - Dich vu da dat co van de: chi bao duoc khi don da xac nhan va dang trong thoi gian dung; co so tra loi trong han;
///   khach gui yeu cau thay the khan toi toi da 3 co so, co so xac nhan dau tien nhan don, cac yeu cau con lai tu rut.
/// - Hoat dong co dich vu da xac nhan: doi/huy gui de nghi cho co so, lich trinh chi doi khi co so dong y.
/// - Quan tri vien chi xem xet tranh chap voi co so; ket luan loi ghi vao ho so co so, khong thuc hien thi xem xet tam dinh chi.
/// - Chi khach xac nhan moi tinh la da giai quyet; im lang thi dong o trang thai "khong phan hoi".
/// </summary>
public sealed class IncidentCaseService(AppDbContext context, IHttpContextAccessor accessor, IWebHostEnvironment environment, IConfiguration configuration,
 IServiceProvider provider, IThongBaoService notifications, TripSplitService split) : NghiepVuService(context, accessor, environment, configuration, provider)
{
 // ---------- Danh muc ----------
 public static readonly (string Key, string Label, string Hint)[] Levels =
 [
  ("KhanCap", "Khẩn cấp", "Nguy hiểm tính mạng, an toàn"),
  ("Gap", "Gấp", "Hỏng việc hôm nay hoặc ngày mai"),
  ("Thuong", "Thường", "Cần xử lý trong chuyến"),
 ];
 public static string LevelLabel(string k) => Levels.FirstOrDefault(x => x.Key == k).Label ?? k;
 public static string StageLabel(string k) => k switch
 {
  "UngPho" => "Chờ người đi cùng nhận", "KhacPhuc" => "Đang khắc phục", "ChoXacNhan" => "Chờ xác nhận đã ổn", "DaXong" => "Đã giải quyết", "Dung" => "Dừng xử lý", _ => k
 };
 /// <summary>Nhan giai doan co tinh cach dong: dong vi khong phan hoi khong phai "da giai quyet".</summary>
 public static string StageLabel(TinhHuongPhatSinh i) => i.GiaiDoan == "DaXong" && i.KieuDong == "KhongPhanHoi" ? "Đã đóng, không có xác nhận" : StageLabel(i.GiaiDoan);
 public static string RoleLabel(string k) => k switch { "NguoiGap" => "Người gặp sự cố", "DiCung" => "Người đi cùng", "NhaCungCap" => "Nhà cung cấp", "QuanTri" => "Quản trị viên", _ => "Hệ thống" };
 public static readonly (string Key, string Label)[] ProviderAnswers =
 [
  ("KhacPhuc", "Khắc phục ngay tại chỗ"), ("DoiDichVu", "Đổi sang phòng/dịch vụ tương đương"), ("HoanTien", "Hoàn tiền một phần hoặc toàn bộ"), ("KhongDongY", "Không đồng ý với phản ánh"),
 ];
 public static readonly (string Key, string Label)[] Rulings =
 [
  ("CoSoKhacPhuc", "Cơ sở có lỗi: phải khắc phục hoặc đổi dịch vụ tương đương"),
  ("CoSoHoanTien", "Cơ sở có lỗi: phải hoàn tiền cho khách (nền tảng không giữ tiền, không thu hộ)"),
  ("KhongDuCanCu", "Chưa đủ căn cứ kết luận cơ sở có lỗi"),
  ("KhongCoLoi", "Cơ sở không có lỗi"),
 ];
 static string AnswerLabel(string k) => ProviderAnswers.FirstOrDefault(x => x.Key == k).Label ?? k;
 static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
 /// <summary>Gio Viet Nam de hien thi (CSDL luu UTC).</summary>
 public static DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Unspecified), Vn);
 public static string When(DateTime? utc) => utc is DateTime u ? Local(u).ToString("HH:mm dd/MM") : "";
 public const int ReopenDays = 7, AutoCloseHours = 24, EmergencyAckMinutes = 5, ReportGraceDays = 1, StaleAfterTripDays = 7, MaxReplacements = 3, ReplacementWaitMinutes = 30;
 const double NearbyKm = 25;
 static bool UsedState(TrangThaiYeuCau t) => t is TrangThaiYeuCau.DaXacNhan or TrangThaiYeuCau.ChoKiemTra or TrangThaiYeuCau.HoanThanh or TrangThaiYeuCau.ThucHienMotPhan or TrangThaiYeuCau.KhongThucHien;

 /// <summary>Tu khoa tim noi giup gan (ban do) theo ma hanh dong "Tim:...".</summary>
 public static readonly Dictionary<string, string> NearbyKeywords = new()
 {
  ["BenhVien"] = "bệnh viện", ["NhaThuoc"] = "nhà thuốc", ["CongAn"] = "công an", ["SuaXe"] = "sửa xe", ["Atm"] = "ATM", ["LuuTru"] = "khách sạn", ["BenXe"] = "bến xe", ["NoiTru"] = "nhà văn hóa trú bão",
 };

 sealed record PlayStep(string Text, string? Guide, bool Required, string Role, string? Action, int? Minutes);
 sealed record Play(string Level, PlayStep[] Steps);

 static PlayStep S(string text, string? guide = null, bool req = false, string role = "NguoiGap", string? action = null, int? min = null) => new(text, guide, req, role, action, min);

 /// <summary>Kich ban xu ly theo loai (hoac tinh huong cu the). Buoc cua nha cung cap duoc them rieng khi co dich vu lien quan.</summary>
 static readonly Dictionary<string, Play> Plays = new()
 {
  ["SucKhoeCaNhan"] = new("Gap", [
   S("Đến nơi khám hoặc gọi 115 nếu nặng", "Sốt cao, khó thở, chảy máu nhiều, lơ mơ, đau ngực: gọi 115 ngay, không tự đi.", true, action: "Tim:BenhVien", min: 60),
   S("Báo người thân", null, action: "BaoNguoiThan"),
   S("Quyết định các hoạt động còn lại: nghỉ, dời hay hủy", null, true, action: "QuyetDinhHD", min: 240),
   S("Ghi chi phí khám, thuốc", null, action: "GhiChiPhi"),
   S("Giữ hóa đơn, giấy khám để làm hồ sơ bảo hiểm", "Chụp lại hóa đơn, đơn thuốc, giấy ra viện.", action: "AnhBangChung")]),
  ["chanthuong"] = new("KhanCap", [
   S("Gọi 115; nếu là tai nạn giao thông gọi thêm 113", "Không di chuyển người bị thương nếu nghi chấn thương đầu, cổ, lưng. Giữ hiện trường, chụp ảnh.", true, action: "GoiKhanCap", min: 5),
   S("Một người đi cùng ở lại hỗ trợ và theo xe cấp cứu", null, false, "DiCung"),
   S("Báo người thân", null, action: "BaoNguoiThan", min: 60),
   S("Quyết định các hoạt động còn lại", null, true, action: "QuyetDinhHD", min: 720),
   S("Ghi chi phí viện phí, đi lại", null, action: "GhiChiPhi"),
   S("Lưu hồ sơ bệnh án, biên bản cho bảo hiểm", null, action: "AnhBangChung")]),
  ["AnToanCaNhan"] = new("KhanCap", [
   S("Đến nơi đông người, sáng đèn; gọi 113 nếu bị đe dọa", "Không đối đầu. Vào cửa hàng, khách sạn, đồn công an gần nhất.", true, action: "GoiKhanCap", min: 5),
   S("Chia sẻ vị trí cho người đi cùng", null, action: "ChiaSeViTri", min: 10),
   S("Người đi cùng liên lạc được với bạn", null, true, "DiCung", min: 15),
   S("Lưu bằng chứng: ảnh, tin nhắn, biển số xe", null, action: "AnhBangChung"),
   S("Trình báo công an phường nếu bị mất tài sản hoặc bị hành hung", null, action: "Tim:CongAn")]),
  ["lua"] = new("Gap", [
   S("Lưu bằng chứng: hóa đơn, tin nhắn, ảnh biển hiệu, số tài khoản đã chuyển", null, true, action: "AnhBangChung", min: 60),
   S("Gọi ngân hàng yêu cầu tra soát nếu đã chuyển khoản", "Gọi càng sớm càng tốt, ghi lại mã giao dịch."),
   S("Trình báo công an phường hoặc gọi 113", null, action: "Tim:CongAn"),
   S("Ghi khoản tiền bị mất vào chi tiêu chuyến", null, action: "GhiChiPhi")]),
  ["MatGiayToTaiSan"] = new("Gap", [
   S("Khóa thẻ ngân hàng, ví điện tử, SIM bị mất", "Gọi tổng đài ngân hàng (số trên ứng dụng hoặc mặt sau thẻ), nhà mạng để khóa SIM.", false, min: 30),
   S("Trình báo công an phường nơi mất, xin giấy xác nhận", "CCCD: giấy xác nhận dùng tạm để làm thủ tục. Hộ chiếu nước ngoài: liên hệ đại sứ quán.", true, action: "Tim:CongAn", min: 1440),
   S("Kiểm tra vé, phòng cần giấy tờ; báo trước cho cơ sở", null, true, action: "QuyetDinhHD", min: 720),
   S("Người đi cùng ứng tiền tạm (ghi vào chia tiền)", null, false, "DiCung", "GhiChiPhi")]),
  ["DichVuCoVanDe"] = new("Gap", [
   S("Chụp ảnh vấn đề làm bằng chứng", null, action: "AnhBangChung", min: 30),
   S("Tìm dịch vụ thay thế nếu không thể dùng tiếp", "Gửi yêu cầu khẩn tới tối đa 3 cơ sở cùng loại; cơ sở xác nhận đầu tiên nhận đơn, các yêu cầu khác tự rút.", action: "TimThayThe"),
   S("Quyết định hoạt động bị ảnh hưởng", null, true, action: "QuyetDinhHD", min: 240),
   S("Ghi chi phí phát sinh", null, action: "GhiChiPhi")]),
  ["LuuTruCoVanDe"] = new("Gap", [
   S("Chụp ảnh phòng, vấn đề làm bằng chứng", null, action: "AnhBangChung", min: 30),
   S("Tìm chỗ ở khác nếu không thể ở tiếp", "Gửi yêu cầu khẩn tới tối đa 3 cơ sở gần đó; cơ sở xác nhận đầu tiên nhận đơn, các yêu cầu khác tự rút.", action: "TimThayThe"),
   S("Quyết định các đêm, hoạt động bị ảnh hưởng", null, true, action: "QuyetDinhHD", min: 240),
   S("Ghi chi phí phát sinh", null, action: "GhiChiPhi")]),
  ["DiChuyenGapSuCo"] = new("Gap", [
   S("Có cách đi tiếp: sửa xe, chuyến khác hoặc đổi phương tiện", null, true, action: "Tim:SuaXe", min: 120),
   S("Dời các hoạt động bị trễ", null, true, action: "QuyetDinhHD", min: 180),
   S("Báo cơ sở ở điểm tiếp theo nếu đến muộn", null),
   S("Ghi chi phí sửa xe, vé mới", null, action: "GhiChiPhi")]),
  ["DiemDenKhongPhucVu"] = new("Thuong", [
   S("Chọn thay thế hoặc dời ngày cho từng hoạt động bị ảnh hưởng", null, true, action: "QuyetDinhHD", min: 180),
   S("Báo nhóm thay đổi", null, action: "BaoNhom")]),
  ["ThoiTiet"] = new("Gap", [
   S("Tránh biển, suối, đèo núi khi có mưa lớn, gió mạnh", "Theo dõi cảnh báo của chính quyền địa phương, hỏi lễ tân nơi ở."),
   S("Chọn thay thế (ưu tiên trong nhà) hoặc dời ngày cho hoạt động bị ảnh hưởng", null, true, action: "QuyetDinhHD", min: 180),
   S("Báo nhóm thay đổi", null, action: "BaoNhom")]),
  ["thientai"] = new("KhanCap", [
   S("Đến nơi trú an toàn theo hướng dẫn của chính quyền", "Tránh sông suối, sườn dốc, cột điện. Gọi 112 khi cần cứu nạn.", true, action: "GoiKhanCap", min: 15),
   S("Báo người thân", null, action: "BaoNguoiThan", min: 60),
   S("Hủy hoặc dời hoạt động ngoài trời", null, true, action: "QuyetDinhHD", min: 360),
   S("Liên hệ đổi vé, phòng", null)]),
  ["NhomDiCung"] = new("Thuong", [
   S("Đưa ra các lựa chọn và biểu quyết trong nhóm chat", null, true, action: "BinhChon", min: 720),
   S("Chốt phương án, cập nhật lịch trình", null, true, action: "QuyetDinhHD", min: 1440)]),
  ["lacnhom"] = new("KhanCap", [
   S("Gọi, nhắn người bị lạc; hẹn một điểm gặp cố định", null, true, "DiCung", min: 15),
   S("Hỏi bảo vệ, quầy thông tin gần nơi gặp cuối", null, false, "DiCung"),
   S("Sau 2 giờ chưa liên lạc được: báo người thân của họ và 113", null, false, "DiCung", "GoiKhanCap", 120),
   S("Xác nhận đã gặp lại", null, true, action: "XacNhanAnToan", min: 240)]),
  ["HetTienNganSach"] = new("Thuong", [
   S("Có nguồn tiền: ATM, đổi tiền hoặc người đi cùng ứng", null, true, action: "Tim:Atm", min: 240),
   S("Cắt hoặc đổi hạng mục đắt trong lịch trình", null, action: "QuyetDinhHD"),
   S("Ghi khoản ứng vào chia tiền", null, action: "GhiChiPhi")]),
  ["Khac"] = new("Thuong", [
   S("Thực hiện cách xử lý đã thống nhất", null, true, min: 1440)]),
 };

 static Play PlayFor(string type, string? situation) => situation != null && Plays.TryGetValue(situation, out var p) ? p : Plays.GetValueOrDefault(type) ?? Plays["Khac"];

 // ---------- Quyen ----------
 sealed record Access(TinhHuongPhatSinh I, KeHoachChuyenDi Plan, string Viewer, bool IsReporter);

 async Task<bool> IsTripPeople(long planId, long account) =>
  await db.KeHoachChuyenDi.AnyAsync(p => p.MaKeHoach == planId && p.MaTaiKhoan == account) || await db.Set<ThanhVienChuyenDi>().AnyAsync(m => m.PlanId == planId && m.AccountId == account && m.Status == "Accepted");

 async Task<List<long>> TripPeople(long planId)
 {
  var owner = await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.MaKeHoach == planId).Select(p => p.MaTaiKhoan).SingleAsync();
  var members = await db.Set<ThanhVienChuyenDi>().AsNoTracking().Where(m => m.PlanId == planId && m.Status == "Accepted").Select(m => m.AccountId).ToListAsync();
  return members.Append(owner).Distinct().ToList();
 }

 async Task<long?> ProviderAccountOfBooking(long? bookingId)
 {
  if (bookingId == null) return null;
  return await (from y in db.YeuCauDatDichVu join s in db.DichVuDuLich on y.MaDichVu equals s.MaDichVu join p in db.NhaCungCapDichVu on s.MaNhaCungCap equals p.MaNhaCungCap
                where y.MaYeuCau == bookingId select (long?)p.MaTaiKhoan).SingleOrDefaultAsync();
 }

 async Task<Access> Open(long id, bool tracking = true)
 {
  Require(UserId > 0, "Bạn cần đăng nhập.", 401);
  var q = tracking ? db.TinhHuongPhatSinh : db.TinhHuongPhatSinh.AsNoTracking();
  var i = await q.SingleOrDefaultAsync(x => x.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy sự cố.", 404);
  var plan = await db.KeHoachChuyenDi.AsNoTracking().SingleAsync(x => x.MaKeHoach == i.MaKeHoach);
  string viewer;
  if (Role == AdminRole) viewer = "QuanTri";
  else if (Role == ProviderRole && i.MaYeuCau != null && await ProviderAccountOfBooking(i.MaYeuCau) == UserId) viewer = "NhaCungCap";
  else if (Role == Traveler && await IsTripPeople(i.MaKeHoach, UserId)) viewer = i.MaNguoiBao == UserId || (i.MaNguoiBao == null && plan.MaTaiKhoan == UserId) ? "NguoiGap" : "DiCung";
  else throw new BusinessException("Không tìm thấy sự cố.", 404);
  return new(i, plan, viewer, viewer == "NguoiGap");
 }

 static bool IsOpen(TinhHuongPhatSinh i) => i.GiaiDoan is "UngPho" or "KhacPhuc" or "ChoXacNhan";
 void RequireOpen(TinhHuongPhatSinh i) => Require(IsOpen(i), "Sự cố đã đóng. Mở lại nếu vấn đề chưa xong.", 409);

 bool CanDo(string viewer, string stepRole) => viewer == "QuanTri" || stepRole switch
 {
  "NguoiGap" or "DiCung" => viewer is "NguoiGap" or "DiCung",
  "NhaCungCap" => viewer == "NhaCungCap",
  _ => false
 };

 // ---------- Nhat ky, thong bao ----------
 void Log(long incident, string viewer, string kind, string text) =>
  db.Add(new NhatKySuCo { MaTinhHuong = incident, MaNguoi = UserId > 0 ? UserId : null, VaiTro = UserId > 0 ? viewer : "HeThong", Loai = kind, NoiDung = Cut(text, 1000), ThoiDiem = Clock.BayGioUtc });
 static void LogSystem(AppDbContext db, long incident, string kind, string text, DateTime now) =>
  db.Add(new NhatKySuCo { MaTinhHuong = incident, VaiTro = "HeThong", Loai = kind, NoiDung = Cut(text, 1000), ThoiDiem = now });
 static string Cut(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";
 static string Url(long id) => "/Support/Detail/" + id;
 void Tell(IEnumerable<long> people, string text, long incident) { foreach (var p in people.Distinct().Where(p => p != UserId)) notifications.Tao(p, "SuCo", text, Url(incident)); }
 async Task<List<long>> Admins() => await db.TaiKhoan.AsNoTracking().Where(a => a.VaiTro == VaiTro.QUAN_TRI_VIEN && a.TrangThai == TrangThaiTaiKhoan.HoatDong).Select(a => a.MaTaiKhoan).ToListAsync();

 static string StatusOf(TinhHuongPhatSinh i, bool anyDone) => i.GiaiDoan switch
 {
  "DaXong" => i.KieuDong == "KhongPhanHoi" ? nameof(TrangThaiXuLyTinhHuong.DungXuLy) : nameof(TrangThaiXuLyTinhHuong.DaGiaiQuyet), "Dung" => nameof(TrangThaiXuLyTinhHuong.DungXuLy),
  "ChoXacNhan" => nameof(TrangThaiXuLyTinhHuong.GiaiQuyetMotPhan),
  _ => anyDone ? nameof(TrangThaiXuLyTinhHuong.GiaiQuyetMotPhan) : nameof(TrangThaiXuLyTinhHuong.ChuaGiaiQuyet)
 };
 /// <summary>Dong bo trang thai xu ly cu (dung o trang chuyen di, viec can xu ly) theo giai doan moi.</summary>
 static void SyncStatus(TinhHuongPhatSinh i, bool anyDone, DateTime now)
 {
  i.TrangThaiXuLy = Enum.Parse<TrangThaiXuLyTinhHuong>(StatusOf(i, anyDone));
  if (i.TrangThaiXuLy == TrangThaiXuLyTinhHuong.DaGiaiQuyet && string.IsNullOrWhiteSpace(i.KetQuaXuLy)) i.KetQuaXuLy = "Đã giải quyết.";
  i.ThoiDiemCapNhat = now;
 }

 // ---------- Ghi nhan ----------
 public async Task<long> Create(IncidentCreateInput i)
 {
  RoleRequired(Traveler);
  var type = DanhMuc.ChuanHoa(i.Type);
  Require(DanhMuc.LoaiTinhHuong.Contains(type), "Chọn loại sự cố.", 422);
  Require(await IsTripPeople(i.PlanId, UserId), "Chỉ người trong chuyến đi mới ghi được sự cố.", 403);
  var play = PlayFor(type, i.Situation);
  var level = Levels.Any(x => x.Key == i.Level) ? i.Level! : play.Level;
  var ids = i.ActivityIds.Concat(i.ActivityId is long a ? [a] : Array.Empty<long>()).Distinct().ToList();
  Require(await db.HoatDongLichTrinh.CountAsync(x => ids.Contains(x.MaHoatDong) && x.MaKeHoach == i.PlanId) == ids.Count, "Hoạt động không thuộc chuyến đi này.", 422);
  if (i.BookingId is long chosen) await CheckReportable(i.PlanId, chosen, null);
  var lat = IncidentCreateInput.Coord(i.Lat); var lng = IncidentCreateInput.Coord(i.Lng);
  if (lat == null || lng == null) { lat = null; lng = null; }
  Require(lat == null || (lat is >= -90 and <= 90 && lng is >= -180 and <= 180), "Vị trí không hợp lệ.", 422);
  var photos = i.Photos.Where(f => f.Length > 0).ToList();
  CheckPhotos(photos, 0);
  var now = Clock.BayGioUtc;
  // Lich trinh hom nay: neu chua chon, gan cac hoat dong con lai trong ngay (su co thuong lam hong phan con lai cua ngay).
  var today = Clock.HomNay;
  var plan = await db.KeHoachChuyenDi.AsNoTracking().SingleAsync(p => p.MaKeHoach == i.PlanId);
  if (ids.Count == 0 && today >= plan.NgayBatDau && today <= plan.NgayKetThuc && type is not ("HetTienNganSach" or "MatGiayToTaiSan" or "Khac"))
   ids = await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == i.PlanId && x.Ngay == today).Select(x => x.MaHoatDong).ToListAsync();
  // Dich vu lien quan: neu chua chon ma co dung mot dich vu da xac nhan dien ra hom nay thuoc loai dich vu/luu tru thi tu gan.
  var bookingId = i.BookingId;
  if (bookingId == null && type is "DichVuCoVanDe" or "LuuTruCoVanDe")
  {
   var todays = await db.YeuCauDatDichVu.Where(y => y.MaKeHoach == i.PlanId && y.TrangThai == TrangThaiYeuCau.DaXacNhan && y.NgayBatDau <= today && (y.NgayKetThuc ?? y.NgayBatDau) >= today
    && !db.TinhHuongPhatSinh.Any(t => t.MaYeuCau == y.MaYeuCau && (t.GiaiDoan == "UngPho" || t.GiaiDoan == "KhacPhuc" || t.GiaiDoan == "ChoXacNhan"))).Select(y => y.MaYeuCau).ToListAsync();
   if (todays.Count == 1) bookingId = todays[0];
  }
  var desc = (i.Description ?? "").Trim();
  if (desc.Length == 0) desc = DanhMuc.Ten(type) + ".";
  var people = await TripPeople(i.PlanId);
  var others = people.Where(p => p != UserId).ToList();
  var providerAccount = await ProviderAccountOfBooking(bookingId);
  TinhHuongPhatSinh t = null!;
  await Execute(async () =>
  {
   var stored = photos.Count == 0 ? [] : await StoreFiles(photos);
   t = new TinhHuongPhatSinh
   {
    MaKeHoach = i.PlanId, LoaiTinhHuong = type, MoTa = Cut(desc, 2000), ViTri = string.IsNullOrWhiteSpace(i.Location) ? null : i.Location.Trim(),
    ThoiDiemGhiNhan = now, ThoiDiemCapNhat = now, ThoiDiemXayRa = i.HappenedAt is DateTime h && TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(h, DateTimeKind.Unspecified), Vn) is var hu && hu <= now.AddMinutes(5) && hu >= now.AddDays(-30) ? hu : now,
    ViDo = lat, KinhDo = lng, MaNguoiBao = UserId, MaYeuCau = bookingId, MucDo = level,
    // Khan cap co nguoi di cung: cho mot nguoi di cung nhan. Di mot minh hoac khong khan cap: nguoi bao tu xu ly, nen tang khong truc cuu ho.
    GiaiDoan = level == "KhanCap" && others.Count > 0 ? "UngPho" : "KhacPhuc", MaNguoiPhuTrach = level == "KhanCap" && others.Count > 0 ? null : UserId,
    BangChungJson = stored.Count == 0 ? null : JsonSerializer.Serialize(stored.Select(x => x.Path)),
    TrangThaiXuLy = TrangThaiXuLyTinhHuong.ChuaGiaiQuyet
   };
   db.Add(t); await db.SaveChangesAsync();
   foreach (var id in ids) db.Add(new TinhHuongHoatDong { MaTinhHuong = t.MaTinhHuong, MaHoatDong = id });
   var order = 0;
   foreach (var s in play.Steps)
   {
    if (s.Action == "QuyetDinhHD" && ids.Count == 0) continue; // khong co hoat dong nao bi anh huong
    // Di mot minh: bo buoc danh cho nguoi di cung va buoc bao/binh chon nhom; buoc bat buoc cua nguoi di cung giao lai cho nguoi gap.
    var role = s.Role;
    if (others.Count == 0 && (s.Action is "BaoNhom" or "BinhChon" || (role == "DiCung" && !s.Required))) continue;
    if (others.Count == 0 && role == "DiCung") role = "NguoiGap";
    db.Add(NewStep(t.MaTinhHuong, ++order, s.Text, s.Guide, s.Required, role, s.Action, s.Minutes, now));
   }
   if (bookingId != null)
   {
    var answer = level == "KhanCap" ? 15 : level == "Gap" ? 30 : 240;
    db.Add(NewStep(t.MaTinhHuong, ++order, "Cơ sở trả lời: khắc phục, đổi dịch vụ hoặc hoàn tiền", "Quá hạn chưa trả lời thì sự cố tự chuyển quản trị viên.", true, "NhaCungCap", "TraLoiCoSo", answer, now));
    db.Add(NewStep(t.MaTinhHuong, ++order, "Đồng ý hoặc không với cách cơ sở đưa ra", "Không đồng ý thì quản trị viên phân xử.", true, "NguoiGap", "ChapNhan", null, now));
   }
   Log(t.MaTinhHuong, "NguoiGap", "GhiNhan", $"Ghi nhận sự cố {DanhMuc.Ten(type)} ({LevelLabel(level)}): {desc}");
   if (stored.Count > 0) Log(t.MaTinhHuong, "NguoiGap", "BangChung", $"Thêm {stored.Count} ảnh bằng chứng.");
   var head = $"{(level == "KhanCap" ? "KHẨN CẤP · " : "")}{DanhMuc.Ten(type)} trong chuyến {plan.TenKeHoach}: {Cut(desc, 120)}";
   Tell(others, head + (level == "KhanCap" ? " Mở để nhận hỗ trợ ngay." : ""), t.MaTinhHuong);
   if (providerAccount is long pa) notifications.Tao(pa, "SuCo", $"Khách báo sự cố với dịch vụ đã đặt (yêu cầu #{bookingId}): {Cut(desc, 140)} Hãy trả lời trong hạn.", Url(t.MaTinhHuong));
  });
  await PostToGroup(i.PlanId, $"⚠ {DanhMuc.Ten(type)} ({LevelLabel(level)}): {Cut(desc, 200)} — theo dõi và nhận việc tại {Url(t.MaTinhHuong)}");
  return t.MaTinhHuong;
 }

 /// <summary>
 /// Dieu kien bao su co voi mot don dat: thuoc chuyen, co so da xac nhan (hoac da ghi ket qua), dang trong thoi gian dung dich vu
 /// cong them 1 ngay, va don chua co su co nao dang mo. Ngoai khoang nay la khieu nai sau chuyen (bao cao dich vu), khong phai su co.
 /// </summary>
 async Task CheckReportable(long planId, long bookingId, long? except)
 {
  var y = await db.YeuCauDatDichVu.AsNoTracking().SingleOrDefaultAsync(x => x.MaYeuCau == bookingId && x.MaKeHoach == planId) ?? throw new BusinessException("Dịch vụ đã đặt không thuộc chuyến đi này.", 422);
  Require(UsedState(y.TrangThai), "Chỉ báo sự cố với dịch vụ cơ sở đã xác nhận. Yêu cầu chưa xác nhận thì nhắn cơ sở hoặc rút yêu cầu.", 422);
  var end = y.NgayKetThuc ?? y.NgayBatDau; var today = Clock.HomNay;
  Require(today >= y.NgayBatDau && today <= end.AddDays(ReportGraceDays), $"Chỉ báo sự cố trong thời gian dùng dịch vụ ({y.NgayBatDau:dd/MM} – {end:dd/MM}) và {ReportGraceDays} ngày sau. Ngoài khoảng này hãy gửi báo cáo dịch vụ.", 422);
  Require(!await db.TinhHuongPhatSinh.AnyAsync(t => t.MaYeuCau == bookingId && t.MaTinhHuong != except && (t.GiaiDoan == "UngPho" || t.GiaiDoan == "KhacPhuc" || t.GiaiDoan == "ChoXacNhan")),
   "Dịch vụ này đã có một sự cố đang xử lý. Cập nhật trong sự cố đó.", 409);
 }

 static BuocXuLySuCo NewStep(long incident, int order, string text, string? guide, bool req, string role, string? action, int? minutes, DateTime now) =>
  new() { MaTinhHuong = incident, ThuTu = order, NoiDung = text, HuongDan = guide, BatBuoc = req, VaiTro = role, HanhDong = action, HanChot = minutes is int m ? now.AddMinutes(m) : null, TrangThai = "Cho" };

 async Task PostToGroup(long planId, string text)
 {
  try { await Resolve<ChatService>().PostTripEvent(planId, text); } catch (Exception) { /* nhom chat khong bat buoc */ }
 }

 void CheckPhotos(List<IFormFile> photos, int existing)
 {
  Require(photos.Count + existing <= 6, "Tối đa 6 ảnh bằng chứng cho một sự cố.", 422);
  Require(photos.All(f => Path.GetExtension(f.FileName).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".webp"), "Ảnh chỉ nhận JPG, PNG hoặc WebP.", 422);
 }

 // ---------- Xem ----------
 public async Task<IncidentPage> Page(long id)
 {
  var a = await Open(id, false);
  var i = a.I;
  var steps = await db.Set<BuocXuLySuCo>().AsNoTracking().Where(s => s.MaTinhHuong == id).OrderBy(s => s.ThuTu).ThenBy(s => s.Id).ToListAsync();
  var links = await db.TinhHuongHoatDong.AsNoTracking().Where(x => x.MaTinhHuong == id).ToListAsync();
  var actIds = links.Select(l => l.MaHoatDong).ToList();
  var acts = await db.HoatDongLichTrinh.AsNoTracking().Where(x => actIds.Contains(x.MaHoatDong)).OrderBy(x => x.Ngay).ThenBy(x => x.Gio).ThenBy(x => x.ThuTu).ToListAsync();
  var logs = await db.Set<NhatKySuCo>().AsNoTracking().Where(l => l.MaTinhHuong == id).OrderBy(l => l.Id).Take(300).ToListAsync();
  var who = logs.Where(l => l.MaNguoi != null).Select(l => l.MaNguoi!.Value).Concat(steps.Where(s => s.MaNguoiLam != null).Select(s => s.MaNguoiLam!.Value))
   .Concat(new[] { i.MaNguoiBao, i.MaNguoiPhuTrach, i.MaQuanTriXuLy, a.Plan.MaTaiKhoan }.Where(x => x != null).Select(x => x!.Value)).Distinct().ToList();
  var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => who.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
  var admins = await db.TaiKhoan.AsNoTracking().Where(t => who.Contains(t.MaTaiKhoan) && t.VaiTro != VaiTro.KHACH_DU_LICH).Select(t => new { t.MaTaiKhoan, t.VaiTro }).ToListAsync();
  string Name(long? x) => x == null ? "Hệ thống" : names.GetValueOrDefault(x.Value) ?? (admins.FirstOrDefault(v => v.MaTaiKhoan == x)?.VaiTro == VaiTro.QUAN_TRI_VIEN ? "Quản trị viên" : "Cơ sở");
  var now = Clock.BayGioUtc;
  var stepViews = steps.Select(s => new IncidentStepView(s, s.MaNguoiLam == null ? null : Name(s.MaNguoiLam), s.TrangThai == "Cho" && s.HanChot < now, IsOpen(i) && s.TrangThai == "Cho" && CanDo(a.Viewer, s.VaiTro))).ToList();
  IncidentBookingView? booking = null; var planBookings = new List<IncidentBookingView>();
  var bookingRows = await (from y in db.YeuCauDatDichVu.AsNoTracking() join s in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals s.MaDichVu join p in db.NhaCungCapDichVu.AsNoTracking() on s.MaNhaCungCap equals p.MaNhaCungCap
                           where (a.Viewer == "NhaCungCap" ? y.MaYeuCau == i.MaYeuCau : y.MaKeHoach == i.MaKeHoach && (y.TrangThai == TrangThaiYeuCau.DaXacNhan || y.MaYeuCau == i.MaYeuCau))
                           orderby y.NgayBatDau select new IncidentBookingView(y, s.TenDichVu, s.MaDichVu, p.TenDonVi, p.SoDienThoai)).ToListAsync();
  booking = bookingRows.FirstOrDefault(b => b.Booking.MaYeuCau == i.MaYeuCau);
  planBookings = a.Viewer == "NhaCungCap" ? [] : bookingRows;
  var planActs = a.Viewer == "NhaCungCap" ? [] : await db.HoatDongLichTrinh.AsNoTracking().Where(x => x.MaKeHoach == i.MaKeHoach).OrderBy(x => x.Ngay).ThenBy(x => x.ThuTu).ToListAsync();
  var reporterId = i.MaNguoiBao ?? a.Plan.MaTaiKhoan;
  var emergency = a.Viewer is "NguoiGap" or "DiCung" or "QuanTri" ? await db.Set<LienHeKhanCap>().AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == reporterId) : null;
  var members = a.Viewer == "NhaCungCap" ? [] : (await TripPeople(i.MaKeHoach)).Select(x => new TripMemberDto(x, names.GetValueOrDefault(x) ?? "Thành viên", true, x == a.Plan.MaTaiKhoan)).ToList();
  if (a.Viewer != "NhaCungCap") { var more = members.Where(m => !names.ContainsKey(m.AccountId)).Select(m => m.AccountId).ToList(); if (more.Count > 0) { var extra = await db.HoSoNguoiDung.AsNoTracking().Where(p => more.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi); members = members.Select(m => m with { Name = extra.GetValueOrDefault(m.AccountId) ?? m.Name }).ToList(); } }
  var canReopen = i.GiaiDoan == "DaXong" && i.ThoiDiemDong is DateTime closed && closed.AddDays(ReopenDays) > now && a.Viewer is "NguoiGap" or "QuanTri";
  var replacements = a.Viewer == "NhaCungCap" ? [] : await Replacements(id);
  List<IncidentAlternative> alternatives = []; string? altNote = null;
  if (IsOpen(i) && a.Viewer is "NguoiGap" or "DiCung" && i.MaYeuCau != null && steps.Any(s => s.HanhDong == "TimThayThe") && !replacements.Any(r => UsedState(r.Booking.TrangThai)))
  {
   // Khong goi y lai co so da gui (dang cho, da tu choi hoac da rut): hoi lai cung mot noi khong giup khach.
   (alternatives, altNote, _, _) = await FindAlternatives(i);
   var sentServices = replacements.Select(r => r.Booking.MaDichVu).ToHashSet();
   alternatives = alternatives.Where(x => !sentServices.Contains(x.ServiceId)).ToList();
   if (alternatives.Count == 0 && altNote == null && replacements.Count > 0) altNote = "Đã gửi tới mọi cơ sở phù hợp ở gần. Chờ trả lời, hoặc tìm trên bản đồ và gọi trực tiếp.";
  }
  var providerId = booking == null ? (long?)null : await db.DichVuDuLich.AsNoTracking().Where(x => x.MaDichVu == booking.ServiceId).Select(x => (long?)x.MaNhaCungCap).SingleOrDefaultAsync();
  var stats = a.Viewer == "QuanTri" && providerId is long pid ? await StatsForProvider(pid) : null;
  var proposalIds = links.Where(l => l.MaDeNghi != null).Select(l => l.MaDeNghi!.Value).ToList();
  var proposalBookings = proposalIds.Count == 0 ? [] : await db.DeNghiDieuChinhDichVu.AsNoTracking().Where(d => proposalIds.Contains(d.MaDeNghi)).ToDictionaryAsync(d => d.MaDeNghi, d => d.MaYeuCau);
  return new(i, a.Plan, a.Viewer, stepViews, acts.Select(x => new IncidentActivityView(x, links.Single(l => l.MaHoatDong == x.MaHoatDong))).ToList(),
   logs.Select(l => new IncidentLogView(l, l.MaNguoi == null ? "Hệ thống" : Name(l.MaNguoi) + " · " + RoleLabel(l.VaiTro))).ToList(),
   booking, planBookings, planActs, Name(reporterId), i.MaNguoiPhuTrach == null ? null : Name(i.MaNguoiPhuTrach), i.MaQuanTriXuLy == null ? null : Name(i.MaQuanTriXuLy),
   emergency, Evidence(i).Count, Missing(i, steps, links), a.IsReporter, canReopen, members, replacements, alternatives, altNote, stats, providerId, proposalBookings);
 }

 public static List<string> Evidence(TinhHuongPhatSinh i) => string.IsNullOrEmpty(i.BangChungJson) ? [] : JsonSerializer.Deserialize<List<string>>(i.BangChungJson) ?? [];

 /// <summary>Dieu kien con thieu de su co duoc coi la da xu ly xong (he thong kiem tra, khong dua vao viec tu bam).</summary>
 static List<string> Missing(TinhHuongPhatSinh i, List<BuocXuLySuCo> steps, List<TinhHuongHoatDong> links)
 {
  var m = new List<string>();
  if (i.GiaiDoan == "UngPho") m.Add("Chưa có người nhận hỗ trợ.");
  foreach (var s in steps.Where(s => s.BatBuoc && s.TrangThai == "Cho")) m.Add("Bước bắt buộc chưa xong: " + s.NoiDung + ".");
  var open = links.Count(l => l.QuyetDinh == null);
  if (open > 0) m.Add($"Còn {open} hoạt động bị ảnh hưởng chưa có quyết định (giữ, dời, thay, hủy).");
  var waiting = links.Count(l => l.MaDeNghi != null && l.KetQuaCoSo == null);
  if (waiting > 0) m.Add($"Chờ cơ sở trả lời {waiting} đề nghị dời dịch vụ đã đặt.");
  if (i.DaChuyenCap && i.PhanXu == null) m.Add("Quản trị viên chưa kết luận.");
  return m;
 }

 /// <summary>Du dieu kien thi chuyen sang cho nguoi gap su co xac nhan; con thieu thi quay lai khac phuc.</summary>
 async Task Advance(TinhHuongPhatSinh i, string viewer)
 {
  if (!IsOpen(i)) return;
  await db.SaveChangesAsync();
  await AdvanceCore(db, notifications, i, Clock.BayGioUtc, UserId, viewer);
 }

 static async Task AdvanceCore(AppDbContext db, IThongBaoService notifications, TinhHuongPhatSinh i, DateTime now, long actor, string viewer)
 {
  if (!IsOpen(i)) return;
  var steps = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == i.MaTinhHuong).ToListAsync();
  var links = await db.TinhHuongHoatDong.Where(x => x.MaTinhHuong == i.MaTinhHuong).ToListAsync();
  var missing = Missing(i, steps, links);
  if (missing.Count == 0 && i.GiaiDoan == "KhacPhuc")
  {
   i.GiaiDoan = "ChoXacNhan"; i.ThoiDiemChoXacNhan = now;
   db.Add(new NhatKySuCo { MaTinhHuong = i.MaTinhHuong, MaNguoi = actor > 0 ? actor : null, VaiTro = actor > 0 ? viewer : "HeThong", Loai = "ChoXacNhan", ThoiDiem = now,
    NoiDung = $"Đã đủ điều kiện. Chờ người gặp sự cố xác nhận đã ổn; không trả lời trong {AutoCloseHours} giờ thì đóng ở trạng thái không có xác nhận (không tính là đã giải quyết)." });
   var reporter = i.MaNguoiBao ?? (await db.KeHoachChuyenDi.AsNoTracking().SingleAsync(p => p.MaKeHoach == i.MaKeHoach)).MaTaiKhoan;
   if (reporter != actor) notifications.Tao(reporter, "SuCo", "Sự cố đã được xử lý đủ các bước. Hãy xác nhận đã ổn hoặc báo phần còn thiếu.", Url(i.MaTinhHuong));
  }
  else if (missing.Count > 0 && i.GiaiDoan == "ChoXacNhan") { i.GiaiDoan = "KhacPhuc"; i.ThoiDiemChoXacNhan = null; }
  SyncStatus(i, steps.Any(s => s.TrangThai != "Cho") || links.Any(l => l.QuyetDinh != null), now);
 }

 // ---------- Hanh dong cua nguoi trong chuyen ----------
 /// <summary>"Toi dang ho tro": nguoi di cung hoac quan tri vien nhan su co khan cap.</summary>
 public async Task Acknowledge(long id)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "DiCung" or "QuanTri" or "NguoiGap", "Bạn không nhận hỗ trợ sự cố này được.", 403);
  // Quan tri vien chi nhan xem xet tranh chap da chuyen cap, khong nhan cuu ho.
  if (a.Viewer == "QuanTri") Require(a.I.DaChuyenCap, "Quản trị viên chỉ nhận xem xét tranh chấp đã chuyển tới nền tảng.", 409);
  await Execute(async () =>
  {
   var i = a.I; var first = i.GiaiDoan == "UngPho";
   i.MaNguoiPhuTrach = UserId; if (a.Viewer == "QuanTri") i.MaQuanTriXuLy = UserId;
   if (first) i.GiaiDoan = "KhacPhuc";
   Log(id, a.Viewer, "NhanHoTro", a.Viewer == "QuanTri" ? "Quản trị viên nhận xem xét tranh chấp." : a.Viewer == "NguoiGap" ? "Tự xử lý, không cần người đi cùng nhận." : "Nhận hỗ trợ sự cố.");
   Tell(await TripPeople(i.MaKeHoach), a.Viewer == "QuanTri" ? "Quản trị viên đã nhận xem xét tranh chấp của sự cố." : a.Viewer == "NguoiGap" ? "Người gặp sự cố báo đã tự xử lý được." : "Một người đi cùng đã nhận hỗ trợ sự cố.", id);
   await Advance(i, a.Viewer);
  });
 }

 public async Task Step(long id, long stepId, string decision, string? note)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(decision is "Xong" or "KhongCan", "Thao tác không hợp lệ.", 400);
  var text = (note ?? "").Trim();
  Require(text.Length <= 500, "Ghi chú tối đa 500 ký tự.", 422);
  await Execute(async () =>
  {
   var s = await db.Set<BuocXuLySuCo>().SingleOrDefaultAsync(x => x.Id == stepId && x.MaTinhHuong == id) ?? throw new BusinessException("Không tìm thấy bước.", 404);
   Require(s.TrangThai == "Cho", "Bước này đã xong.", 409);
   Require(CanDo(a.Viewer, s.VaiTro), "Bước này dành cho " + RoleLabel(s.VaiTro).ToLowerInvariant() + ".", 403);
   Require(s.HanhDong is not ("TraLoiCoSo" or "ChapNhan"), "Bước này được hoàn tất bằng câu trả lời của cơ sở và của bạn.", 422);
   if (decision == "KhongCan") Require(text.Length >= 3, "Ghi lý do không cần bước này.", 422);
   // Buoc bat buoc (vd hoan tien theo phan xu) chi quan tri vien moi bo qua duoc.
   if (decision == "KhongCan") Require(!s.BatBuoc || a.Viewer == "QuanTri", "Bước bắt buộc: chỉ quản trị viên được bỏ qua.", 403);
   s.TrangThai = decision; s.KetQua = text.Length == 0 ? null : text; s.MaNguoiLam = UserId; s.ThoiDiemXong = Clock.BayGioUtc;
   Log(id, a.Viewer, "Buoc", (decision == "Xong" ? "Xong: " : "Không cần: ") + s.NoiDung + (text.Length > 0 ? " — " + text : ""));
   await Advance(a.I, a.Viewer);
  });
 }

 /// <summary>
 /// Quyet dinh cho mot hoat dong bi anh huong. Hoat dong khong co dich vu da dat: doi ngay ngay trong lich trinh.
 /// Hoat dong co dich vu da xac nhan (truoc ngay dung, nguoi dat thao tac), theo quy tac dat dich vu:
 /// thay/huy = huy don truc tiep kem ly do (nhu nut "Huy dat dich vu"); doi = gui de nghi doi, don giu dieu kien da xac nhan,
 /// lich trinh chi doi khi co so chap nhan (dong bo moi phut trong Sweep); co so tu choi thi don giu ngay cu, hoat dong quay lai cho quyet dinh.
 /// </summary>
 public async Task Activity(long id, long activityId, string decision, DateOnly? newDate, string? note)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến quyết định lịch trình.", 403);
  Require(decision is "Giu" or "Doi" or "Thay" or "Huy", "Chọn giữ, dời, thay hoặc hủy.", 400);
  var link0 = await db.TinhHuongHoatDong.AsNoTracking().SingleOrDefaultAsync(x => x.MaTinhHuong == id && x.MaHoatDong == activityId) ?? throw new BusinessException("Hoạt động không thuộc sự cố này.", 404);
  Require(!(link0.MaDeNghi != null && link0.KetQuaCoSo == null), "Đang chờ cơ sở trả lời đề nghị dời cho hoạt động này. Muốn chọn lại thì rút đề nghị trên trang đơn đặt trước.", 409);
  var act0 = await db.HoatDongLichTrinh.AsNoTracking().SingleAsync(x => x.MaHoatDong == activityId);
  var plan0 = await db.KeHoachChuyenDi.AsNoTracking().SingleAsync(p => p.MaKeHoach == act0.MaKeHoach);
  if (decision == "Doi") Require(newDate is DateOnly d && d >= plan0.NgayBatDau && d <= plan0.NgayKetThuc && d != act0.Ngay && d >= Clock.HomNay, "Chọn ngày mới trong thời gian chuyến đi, từ hôm nay và khác ngày cũ.", 422);
  var text = string.IsNullOrWhiteSpace(note) ? null : Cut(note.Trim(), 300);
  YeuCauDatDichVu? bk = decision is "Doi" or "Thay" or "Huy" ? await BookingFor(act0) : null;
  long? proposal = null;
  if (bk != null)
  {
   Require(bk.TrangThai == TrangThaiYeuCau.DaXacNhan, $"Đơn đặt #{bk.MaYeuCau} của hoạt động này đang chờ cơ sở trả lời: sửa ngày hoặc rút yêu cầu trên trang đơn đặt trước.", 409);
   Require(bk.MaTaiKhoan == UserId, $"Hoạt động gắn với đơn đặt #{bk.MaYeuCau}. Chỉ người đặt mới đổi hoặc hủy được đơn với cơ sở.", 403);
   // Quy tac dat dich vu: da toi ngay dung thi khong sua/huy don; khi do la su co voi dich vu, co so phai tra loi.
   Require(bk.NgayBatDau > Clock.HomNay, $"Đơn #{bk.MaYeuCau} đã tới ngày sử dụng nên không đổi hoặc hủy được nữa. Gắn đơn vào sự cố để cơ sở phải trả lời, hoặc chọn “Giữ” rồi nhắn cơ sở.", 409);
   var why = Cut($"Sự cố #{id} ({DanhMuc.Ten(a.I.LoaiTinhHuong)})" + (text == null ? "" : ": " + text), 500);
   if (decision == "Doi")
   {
    // De nghi doi: don giu dieu kien da xac nhan cho toi khi co so chap nhan; co so tu choi thi khach van giu cho cu.
    var delta = newDate!.Value.DayNumber - act0.Ngay.DayNumber;
    // Khoa luot gui theo so de nghi da co cua don: bam lai khong tao trung, nhung lan doi moi sau khi bi tu choi la de nghi moi.
    var earlier = await db.DeNghiDieuChinhDichVu.CountAsync(d => d.MaYeuCau == bk.MaYeuCau);
    var submission = Stable($"doi:{id}:{activityId}:{newDate}:{bk.MaYeuCau}:{earlier}");
    await Resolve<IDieuChinhDichVuService>().GuiDeNghiAsync(new ChangeInput
    {
     Id = bk.MaYeuCau, Version = Token(bk.RowVersion), SubmissionId = submission, Kind = "ThayDoi",
     Start = bk.NgayBatDau.AddDays(delta), End = bk.NgayKetThuc?.AddDays(delta), Reason = Cut($"{why}: xin dời sang {newDate:dd/MM/yyyy}", 500)
    });
    proposal = await db.DeNghiDieuChinhDichVu.AsNoTracking().Where(d => d.MaYeuCau == bk.MaYeuCau && d.MaLuotGui == submission).Select(d => (long?)d.MaDeNghi).FirstOrDefaultAsync();
    Require(proposal != null, "Chưa gửi được đề nghị dời tới cơ sở. Thử lại.", 409);
   }
   else
    await Resolve<IDatDichVuService>().ChapNhanAsync(new CommandInput { Id = bk.MaYeuCau, Version = Token(bk.RowVersion), BusinessVersion = bk.PhienBan, Decision = "Huy", Reason = why });
  }
  await Execute(async () =>
  {
   var link = await db.TinhHuongHoatDong.SingleAsync(x => x.MaTinhHuong == id && x.MaHoatDong == activityId);
   var act = await db.HoatDongLichTrinh.SingleAsync(x => x.MaHoatDong == activityId);
   var plan = await db.KeHoachChuyenDi.SingleAsync(p => p.MaKeHoach == act.MaKeHoach);
   string what;
   link.MaDeNghi = null; link.KetQuaCoSo = null;
   if (proposal != null)
   {
    link.MaDeNghi = proposal; link.NgayMoi = newDate;
    what = $"Gửi cơ sở đề nghị dời “{act.NoiDung}” sang {newDate:dd/MM} (đơn #{bk!.MaYeuCau}); đơn giữ ngày cũ, lịch trình chỉ đổi khi cơ sở chấp nhận";
   }
   else if (decision == "Doi")
   {
    var maxOrder = await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == act.MaKeHoach && x.Ngay == newDate).MaxAsync(x => (int?)x.ThuTu) ?? 0;
    what = $"Dời “{act.NoiDung}” từ {act.Ngay:dd/MM} sang {newDate:dd/MM}";
    act.Ngay = newDate!.Value; act.ThuTu = maxOrder + 1; link.NgayMoi = newDate;
    plan.TrangThai = TrangThaiKeHoach.Nhap; plan.ThoiDiemCapNhat = Clock.BayGioUtc;
   }
   else
   {
    link.NgayMoi = null;
    what = decision switch { "Giu" => $"Giữ “{act.NoiDung}”", "Thay" => $"Thay “{act.NoiDung}” bằng hoạt động khác", _ => $"Hủy “{act.NoiDung}”" }
     + (bk != null ? $"; đã hủy đơn #{bk.MaYeuCau} với cơ sở (phí hủy, hoàn tiền theo điều kiện của cơ sở)" : "");
   }
   link.QuyetDinh = decision; link.GhiChu = text;
   Log(id, a.Viewer, "LichTrinh", what + (link.GhiChu != null ? " — " + link.GhiChu : "") + ".");
   // Buoc "quyet dinh hoat dong" tu xong khi moi hoat dong deu co quyet dinh.
   await db.SaveChangesAsync();
   if (!await db.TinhHuongHoatDong.AnyAsync(x => x.MaTinhHuong == id && x.QuyetDinh == null))
    foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "QuyetDinhHD" && s.TrangThai == "Cho").ToListAsync())
    { s.TrangThai = "Xong"; s.MaNguoiLam = UserId; s.ThoiDiemXong = Clock.BayGioUtc; s.KetQua = "Mọi hoạt động bị ảnh hưởng đã có quyết định."; }
   await Advance(a.I, a.Viewer);
  });
 }

 /// <summary>Dich vu da dat (dang cho hoac da xac nhan) dung cho hoat dong: cung dich vu, trong chuyen, ngay hoat dong nam trong khoang dung.</summary>
 async Task<YeuCauDatDichVu?> BookingFor(HoatDongLichTrinh act) => act.MaDichVu == null ? null : await db.YeuCauDatDichVu.AsNoTracking()
  .Where(y => y.MaKeHoach == act.MaKeHoach && y.MaDichVu == act.MaDichVu && y.NgayBatDau <= act.Ngay && (y.NgayKetThuc ?? y.NgayBatDau) >= act.Ngay
   && (y.TrangThai == TrangThaiYeuCau.ChoPhanHoi || y.TrangThai == TrangThaiYeuCau.DeXuatKhac || y.TrangThai == TrangThaiYeuCau.DaXacNhan))
  .OrderByDescending(y => y.TrangThai == TrangThaiYeuCau.DaXacNhan).ThenByDescending(y => y.MaYeuCau).FirstOrDefaultAsync();

 /// <summary>Ma luot gui co dinh theo noi dung: bam lai hoac mang cham khong tao ban ghi trung.</summary>
 static Guid Stable(string key) => new(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(key)));

 /// <summary>Them hoat dong bi anh huong sau khi da ghi nhan.</summary>
 public async Task AddActivity(long id, long activityId)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến thêm được.", 403);
  await Execute(async () =>
  {
   var act = await db.HoatDongLichTrinh.SingleOrDefaultAsync(x => x.MaHoatDong == activityId && x.MaKeHoach == a.I.MaKeHoach) ?? throw new BusinessException("Hoạt động không thuộc chuyến đi.", 404);
   Require(!await db.TinhHuongHoatDong.AnyAsync(x => x.MaTinhHuong == id && x.MaHoatDong == activityId), "Hoạt động đã có trong sự cố.", 409);
   db.Add(new TinhHuongHoatDong { MaTinhHuong = id, MaHoatDong = activityId });
   if (!await db.Set<BuocXuLySuCo>().AnyAsync(s => s.MaTinhHuong == id && s.HanhDong == "QuyetDinhHD"))
   {
    var order = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id).MaxAsync(s => (int?)s.ThuTu) ?? 0;
    db.Add(NewStep(id, order + 1, "Quyết định hoạt động bị ảnh hưởng", null, true, "NguoiGap", "QuyetDinhHD", 240, Clock.BayGioUtc));
   }
   else foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "QuyetDinhHD" && s.TrangThai == "Xong").ToListAsync()) { s.TrangThai = "Cho"; s.ThoiDiemXong = null; }
   Log(id, a.Viewer, "LichTrinh", $"Thêm hoạt động bị ảnh hưởng: “{act.NoiDung}” ({act.Ngay:dd/MM}).");
   await Advance(a.I, a.Viewer);
  });
 }

 public async Task Note(long id, string? text)
 {
  var a = await Open(id);
  var t = (text ?? "").Trim();
  Require(t.Length is >= 2 and <= 1000, "Nhập nội dung từ 2 đến 1000 ký tự.", 422);
  await Execute(async () =>
  {
   Log(id, a.Viewer, "GhiChu", t);
   // Bao cac ben con lai: nguoi trong chuyen, co so (neu co dich vu lien quan), quan tri vien dang xu ly.
   var people = await TripPeople(a.I.MaKeHoach);
   if (await ProviderAccountOfBooking(a.I.MaYeuCau) is long pa) people.Add(pa);
   if (a.I.MaQuanTriXuLy is long ad) people.Add(ad);
   Tell(people, $"{RoleLabel(a.Viewer)} cập nhật sự cố: {Cut(t, 140)}", id);
   a.I.ThoiDiemCapNhat = Clock.BayGioUtc;
  });
 }

 public async Task AddEvidence(long id, List<IFormFile> photos)
 {
  var a = await Open(id);
  Require(a.Viewer is "NguoiGap" or "DiCung" or "NhaCungCap", "Không thêm được ảnh.", 403);
  var files = photos.Where(f => f.Length > 0).ToList();
  Require(files.Count > 0, "Chọn ảnh.", 422);
  var list = Evidence(a.I);
  CheckPhotos(files, list.Count);
  await Execute(async () =>
  {
   var stored = await StoreFiles(files);
   list.AddRange(stored.Select(x => x.Path)); a.I.BangChungJson = JsonSerializer.Serialize(list); a.I.ThoiDiemCapNhat = Clock.BayGioUtc;
   Log(id, a.Viewer, "BangChung", $"Thêm {stored.Count} ảnh bằng chứng.");
   foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "AnhBangChung" && s.TrangThai == "Cho").ToListAsync())
   { s.TrangThai = "Xong"; s.MaNguoiLam = UserId; s.ThoiDiemXong = Clock.BayGioUtc; s.KetQua = "Đã có ảnh bằng chứng."; }
   await Advance(a.I, a.Viewer);
  });
 }

 public async Task<string> EvidenceFile(long id, int index)
 {
  var a = await Open(id, false);
  var list = Evidence(a.I);
  Require(index >= 0 && index < list.Count, "Không tìm thấy ảnh.", 404);
  return list[index];
 }

 /// <summary>Ghi chi phi phat sinh vao chia tien cua chuyen (nguoi ghi tra, chia deu nguoi duoc chon).</summary>
 public async Task Expense(long id, string? title, decimal amount, bool shareAll)
 {
  var a = await Open(id);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến ghi chi phí.", 403);
  var people = shareAll ? await TripPeople(a.I.MaKeHoach) : [UserId];
  var name = "Sự cố: " + (string.IsNullOrWhiteSpace(title) ? DanhMuc.Ten(a.I.LoaiTinhHuong) : title.Trim());
  await split.Add(new GroupExpenseInput { PlanId = a.I.MaKeHoach, Title = Cut(name, 200), Amount = amount, SpentOn = Clock.HomNay, PaidBy = UserId, Participants = people, SubmissionId = Guid.NewGuid() });
  await Execute(async () =>
  {
   Log(id, a.Viewer, "ChiPhi", $"Ghi chi phí phát sinh {amount:#,0} ₫ — {name}{(shareAll && people.Count > 1 ? $", chia đều {people.Count} người" : "")}.".Replace(',', '.'));
   foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "GhiChiPhi" && s.TrangThai == "Cho").ToListAsync())
   { s.TrangThai = "Xong"; s.MaNguoiLam = UserId; s.ThoiDiemXong = Clock.BayGioUtc; s.KetQua = $"Đã ghi {amount:#,0} ₫".Replace(',', '.'); }
   await Advance(a.I, a.Viewer);
  });
 }

 public async Task NotifyGroup(long id)
 {
  var a = await Open(id);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến.", 403);
  var pending = await db.TinhHuongHoatDong.AsNoTracking().Where(x => x.MaTinhHuong == id && x.QuyetDinh != null).CountAsync();
  await PostToGroup(a.I.MaKeHoach, $"Cập nhật sự cố {DanhMuc.Ten(a.I.LoaiTinhHuong)}: {StageLabel(a.I.GiaiDoan)}; {pending} hoạt động đã có quyết định. Chi tiết: {Url(id)}");
  await Execute(async () =>
  {
   Tell(await TripPeople(a.I.MaKeHoach), "Có cập nhật về sự cố của chuyến đi.", id);
   Log(id, a.Viewer, "BaoNhom", "Đã báo cả nhóm.");
   foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && (s.HanhDong == "BaoNhom" || s.HanhDong == "BinhChon") && s.TrangThai == "Cho").ToListAsync())
    if (s.HanhDong == "BaoNhom") { s.TrangThai = "Xong"; s.MaNguoiLam = UserId; s.ThoiDiemXong = Clock.BayGioUtc; }
   await Advance(a.I, a.Viewer);
  });
 }

 public async Task LinkBooking(long id, long? bookingId)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến.", 403);
  Require(a.I.MaYeuCau == null, "Sự cố đã gắn với một dịch vụ.", 409);
  Require(bookingId != null, "Chọn dịch vụ đã đặt trong chuyến.", 422);
  await CheckReportable(a.I.MaKeHoach, bookingId!.Value, id);
  await Execute(async () =>
  {
   a.I.MaYeuCau = bookingId;
   var order = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id).MaxAsync(s => (int?)s.ThuTu) ?? 0;
   var answer = a.I.MucDo == "KhanCap" ? 15 : a.I.MucDo == "Gap" ? 30 : 240;
   var now = Clock.BayGioUtc;
   db.Add(NewStep(id, order + 1, "Cơ sở trả lời: khắc phục, đổi dịch vụ hoặc hoàn tiền", "Quá hạn chưa trả lời thì sự cố tự chuyển quản trị viên.", true, "NhaCungCap", "TraLoiCoSo", answer, now));
   db.Add(NewStep(id, order + 2, "Đồng ý hoặc không với cách cơ sở đưa ra", "Không đồng ý thì quản trị viên phân xử.", true, "NguoiGap", "ChapNhan", null, now));
   Log(id, a.Viewer, "DichVu", $"Gắn dịch vụ đã đặt (yêu cầu #{bookingId}); đã báo cơ sở.");
   if (await ProviderAccountOfBooking(bookingId) is long pa) notifications.Tao(pa, "SuCo", $"Khách báo sự cố với dịch vụ đã đặt (yêu cầu #{bookingId}): {Cut(a.I.MoTa, 140)} Hãy trả lời trong {answer} phút.", Url(id));
   await Advance(a.I, a.Viewer);
  });
 }

 // ---------- Nha cung cap ----------
 public async Task ProviderAnswer(long id, string answer, string? text)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer == "NhaCungCap", "Chỉ cơ sở cung cấp dịch vụ trả lời được.", 403);
  Require(ProviderAnswers.Any(x => x.Key == answer), "Chọn cách xử lý.", 422);
  var t = (text ?? "").Trim();
  Require(t.Length is >= 10 and <= 500, "Nói rõ cách làm và thời gian (10–500 ký tự).", 422);
  await Execute(async () =>
  {
   var step = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "TraLoiCoSo" && s.TrangThai == "Cho").OrderBy(s => s.ThuTu).FirstOrDefaultAsync()
    ?? throw new BusinessException("Cơ sở đã trả lời. Gửi thêm thông tin bằng mục cập nhật.", 409);
   step.TrangThai = "Xong"; step.KetQua = AnswerLabel(answer) + ": " + t; step.MaNguoiLam = UserId; step.ThoiDiemXong = Clock.BayGioUtc;
   // Khach phai tra loi lai: mo lai buoc chap nhan neu lan truoc da tu choi.
   foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "ChapNhan").ToListAsync())
    if (s.TrangThai != "Cho" && s.KetQua?.StartsWith("Không đồng ý") == true) { s.TrangThai = "Cho"; s.ThoiDiemXong = null; s.KetQua = null; }
   Log(id, "NhaCungCap", "TraLoiCoSo", step.KetQua);
   Tell(await TripPeople(a.I.MaKeHoach), "Cơ sở đã trả lời sự cố: " + Cut(step.KetQua, 140) + " Hãy đồng ý hoặc không.", id);
   if (a.I.MaQuanTriXuLy is long ad) notifications.Tao(ad, "SuCo", "Cơ sở đã trả lời sự cố đang chuyển cấp.", Url(id));
   await Advance(a.I, "NhaCungCap");
  });
 }

 /// <summary>Khach dong y cach co so dua ra (buoc xong) hoac khong (chuyen quan tri vien phan xu).</summary>
 public async Task TravelerVerdict(long id, bool accept, string? reason)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến.", 403);
  var answered = await db.Set<BuocXuLySuCo>().AnyAsync(s => s.MaTinhHuong == id && s.HanhDong == "TraLoiCoSo" && s.TrangThai == "Xong");
  Require(answered, "Cơ sở chưa trả lời.", 409);
  var r = (reason ?? "").Trim();
  if (!accept) Require(r.Length is >= 10 and <= 500, "Nêu lý do không đồng ý (10–500 ký tự) để quản trị viên phân xử.", 422);
  await Execute(async () =>
  {
   var step = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && s.HanhDong == "ChapNhan" && s.TrangThai == "Cho").FirstOrDefaultAsync() ?? throw new BusinessException("Bạn đã trả lời.", 409);
   var now = Clock.BayGioUtc;
   if (accept) { step.TrangThai = "Xong"; step.KetQua = "Đồng ý" + (r.Length > 0 ? ": " + r : ""); step.MaNguoiLam = UserId; step.ThoiDiemXong = now; Log(id, a.Viewer, "ChapNhan", "Đồng ý cách cơ sở xử lý." + (r.Length > 0 ? " " + r : "")); }
   else
   {
    // Khach da tra loi (khong dong y): buoc xong; viec dong su co gio cho phan xu cua quan tri vien.
    step.TrangThai = "Xong"; step.KetQua = "Không đồng ý: " + r; step.MaNguoiLam = UserId; step.ThoiDiemXong = now;
    Log(id, a.Viewer, "TuChoi", "Không đồng ý cách cơ sở xử lý: " + r);
    await EscalateCore(a.I, "Khách không đồng ý cách cơ sở xử lý: " + r, now);
   }
   if (await ProviderAccountOfBooking(a.I.MaYeuCau) is long pa) notifications.Tao(pa, "SuCo", accept ? "Khách đồng ý cách xử lý của cơ sở." : "Khách không đồng ý; quản trị viên sẽ phân xử.", Url(id));
   await Advance(a.I, a.Viewer);
  });
 }

 // ---------- Chuyen cap, quan tri vien ----------
 public async Task Escalate(long id, string? reason)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến yêu cầu nền tảng hỗ trợ.", 403);
  Require(!a.I.DaChuyenCap, "Sự cố đã chuyển quản trị viên.", 409);
  Require(a.I.MaYeuCau != null, "Quản trị viên chỉ xem xét tranh chấp với cơ sở đã đặt qua website. Gắn dịch vụ đã đặt vào sự cố trước; bị lừa đảo bên ngoài website hãy trình báo công an (113).", 422);
  var r = (reason ?? "").Trim();
  Require(r.Length is >= 10 and <= 300, "Nêu điều cần nền tảng hỗ trợ (10–300 ký tự).", 422);
  await Execute(async () => { Log(id, a.Viewer, "ChuyenCap", "Yêu cầu quản trị viên hỗ trợ: " + r); await EscalateCore(a.I, r, Clock.BayGioUtc); await Advance(a.I, a.Viewer); });
 }

 async Task EscalateCore(TinhHuongPhatSinh i, string reason, DateTime now)
 {
  if (i.DaChuyenCap && i.PhanXu == null) return;
  i.DaChuyenCap = true; i.ThoiDiemChuyenCap = now; i.LyDoChuyenCap = Cut(reason, 300); i.PhanXu = null;
  foreach (var ad in await Admins()) notifications.Tao(ad, "SuCo", $"Tranh chấp với cơ sở cần xem xét: {Cut(reason, 140)}", Url(i.MaTinhHuong));
 }

 public async Task<List<IncidentRow>> Queue(string tab)
 {
  RoleRequired(AdminRole);
  var q = db.TinhHuongPhatSinh.AsNoTracking();
  q = tab switch
  {
   "dong" => q.Where(i => (i.GiaiDoan == "DaXong" || i.GiaiDoan == "Dung") && (i.DaChuyenCap || i.MaQuanTriXuLy != null)),
   "tat-ca" => q.Where(i => i.GiaiDoan == "UngPho" || i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan"),
   _ => q.Where(i => (i.GiaiDoan == "UngPho" || i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan") && ((i.DaChuyenCap && i.PhanXu == null) || i.CoSoKhongThucHien)),
  };
  return await Rows(q.OrderByDescending(i => i.CoSoKhongThucHien).ThenBy(i => i.ThoiDiemChuyenCap ?? i.ThoiDiemGhiNhan).Take(200));
 }

 async Task<List<IncidentRow>> Rows(IQueryable<TinhHuongPhatSinh> q)
 {
  var now = Clock.BayGioUtc;
  var rows = await (from i in q join p in db.KeHoachChuyenDi.AsNoTracking() on i.MaKeHoach equals p.MaKeHoach
                    select new { I = i, p.TenKeHoach, p.NoiDen, Reporter = i.MaNguoiBao ?? p.MaTaiKhoan,
                     Left = db.Set<BuocXuLySuCo>().Count(s => s.MaTinhHuong == i.MaTinhHuong && s.TrangThai == "Cho" && s.BatBuoc),
                     Late = db.Set<BuocXuLySuCo>().Any(s => s.MaTinhHuong == i.MaTinhHuong && s.TrangThai == "Cho" && s.HanChot < now) }).ToListAsync();
  var ids = rows.Select(r => r.Reporter).Distinct().ToList();
  var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => ids.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
  return rows.Select(r => new IncidentRow(r.I, r.TenKeHoach, r.NoiDen, r.Left, r.Late, names.GetValueOrDefault(r.Reporter) ?? "Khách")).ToList();
 }

 public async Task<int> AdminOpenCount() => Role != AdminRole ? 0 : await db.TinhHuongPhatSinh.CountAsync(i => (i.GiaiDoan == "UngPho" || i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan") && ((i.DaChuyenCap && i.PhanXu == null) || i.CoSoKhongThucHien));

 /// <summary>Phan xu cua quan tri vien: rang buoc cac ben. Neu co so phai lam gi thi them buoc cho co so (han 24 gio).</summary>
 public async Task Rule(long id, string ruling, string? text)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer == "QuanTri", "Chỉ quản trị viên phân xử.", 403);
  Require(a.I.MaYeuCau != null, "Kết luận chỉ áp dụng cho tranh chấp với cơ sở đã đặt. Sự cố không gắn dịch vụ thì đóng kèm ghi chú.", 409);
  // Quan tri vien chi xem xet tranh chap: khach khong dong y cach xu ly, hoac co so khong tra loi dung han (tu chuyen cap).
  Require(a.I.DaChuyenCap, "Sự cố chưa thành tranh chấp: khách và cơ sở vẫn đang tự xử lý. Chỉ kết luận khi khách không đồng ý hoặc cơ sở không trả lời đúng hạn.", 409);
  Require(Rulings.Any(x => x.Key == ruling), "Chọn kết luận.", 422);
  var t = (text ?? "").Trim();
  Require(t.Length is >= 10 and <= 900, "Ghi rõ căn cứ và việc mỗi bên phải làm (10–900 ký tự).", 422);
  await Execute(async () =>
  {
   var now = Clock.BayGioUtc; var label = Rulings.First(x => x.Key == ruling).Label;
   a.I.PhanXu = label + ": " + t; a.I.MaQuanTriXuLy = UserId;
   a.I.LoiCoSo = ruling is "CoSoKhacPhuc" or "CoSoHoanTien"; a.I.CoSoKhongThucHien = false;
   foreach (var s in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id && (s.HanhDong == "TraLoiCoSo" || s.HanhDong == "ChapNhan") && s.TrangThai == "Cho").ToListAsync())
   { s.TrangThai = "Xong"; s.KetQua = "Theo phân xử của quản trị viên."; s.MaNguoiLam = UserId; s.ThoiDiemXong = now; }
   var pa = await ProviderAccountOfBooking(a.I.MaYeuCau);
   if (pa != null && ruling is "CoSoKhacPhuc" or "CoSoHoanTien")
   {
    var order = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id).MaxAsync(s => (int?)s.ThuTu) ?? 0;
    db.Add(NewStep(id, order + 1, ruling == "CoSoHoanTien" ? "Hoàn tiền cho khách theo kết luận" : "Khắc phục hoặc đổi dịch vụ theo kết luận",
     Cut(t + " Quá hạn không làm: ghi là không thực hiện, quản trị viên xem xét tạm đình chỉ.", 600), true, "NhaCungCap", "ThucHienKetLuan", 1440, now));
    db.Add(NewStep(id, order + 2, "Xác nhận đã nhận được theo kết luận", "Cơ sở không làm thì để quá hạn hoặc báo trong mục cập nhật.", true, "NguoiGap", null, 2880, now));
   }
   Log(id, "QuanTri", "PhanXu", a.I.PhanXu);
   Tell(await TripPeople(a.I.MaKeHoach), "Quản trị viên đã kết luận sự cố: " + Cut(a.I.PhanXu, 160), id);
   if (pa is long p) notifications.Tao(p, "SuCo", "Quản trị viên kết luận sự cố liên quan dịch vụ của bạn: " + Cut(a.I.PhanXu, 160) + (a.I.LoiCoSo == true ? " Thực hiện trong 24 giờ; không thực hiện sẽ được xem xét tạm đình chỉ." : ""), Url(id));
   await Advance(a.I, "QuanTri");
  });
 }

 // ---------- Ket thuc ----------
 /// <summary>Nguoi gap su co xac nhan da on (dong) hoac bao phan con thieu (them buoc bat buoc, quay lai khac phuc).</summary>
 public async Task Confirm(long id, bool ok, string? text)
 {
  var a = await Open(id);
  Require(a.Viewer == "NguoiGap" || (a.Viewer == "QuanTri" && ok), "Chỉ người gặp sự cố xác nhận.", 403);
  Require(a.I.GiaiDoan == "ChoXacNhan" || (a.Viewer == "QuanTri" && IsOpen(a.I)), "Sự cố chưa đến bước xác nhận.", 409);
  var t = (text ?? "").Trim();
  Require(t.Length <= 1000, "Tối đa 1000 ký tự.", 422);
  if (!ok) Require(t.Length >= 5, "Nói rõ phần còn chưa ổn.", 422);
  if (a.Viewer == "QuanTri") Require(t.Length >= 10, "Ghi kết luận đóng sự cố.", 422);
  await Execute(async () =>
  {
   var now = Clock.BayGioUtc;
   if (ok)
   {
    a.I.GiaiDoan = "DaXong"; a.I.ThoiDiemDong = now; a.I.KieuDong = a.Viewer == "QuanTri" ? "QuanTri" : "XacNhan"; a.I.KetQuaXuLy = Cut(t.Length > 0 ? t : "Người gặp sự cố xác nhận đã ổn.", 2000);
    Log(id, a.Viewer, "Dong", a.Viewer == "QuanTri" ? "Quản trị viên đóng sự cố: " + t : "Xác nhận đã ổn" + (t.Length > 0 ? ": " + t : "."));
    Tell(await TripPeople(a.I.MaKeHoach), "Sự cố đã được giải quyết.", id);
   }
   else
   {
    a.I.GiaiDoan = "KhacPhuc"; a.I.ThoiDiemChoXacNhan = null;
    var order = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id).MaxAsync(s => (int?)s.ThuTu) ?? 0;
    db.Add(NewStep(id, order + 1, Cut("Xử lý phần còn lại: " + t, 300), null, true, "NguoiGap", null, a.I.MucDo == "Thuong" ? 1440 : 240, now));
    Log(id, a.Viewer, "ChuaOn", "Chưa ổn: " + t);
    if (a.I.MaQuanTriXuLy is long ad) notifications.Tao(ad, "SuCo", "Khách báo sự cố chưa ổn: " + Cut(t, 140), Url(id));
   }
   await db.SaveChangesAsync();
   SyncStatus(a.I, true, now);
  });
 }

 public async Task Reopen(long id, string? reason)
 {
  var a = await Open(id);
  Require(a.Viewer is "NguoiGap" or "QuanTri", "Chỉ người gặp sự cố mở lại được.", 403);
  Require(a.I.GiaiDoan == "DaXong" && a.I.ThoiDiemDong is DateTime c && c.AddDays(ReopenDays) > Clock.BayGioUtc, $"Chỉ mở lại trong {ReopenDays} ngày sau khi đóng.", 409);
  var r = (reason ?? "").Trim();
  Require(r.Length is >= 10 and <= 300, "Nói rõ vấn đề tái diễn (10–300 ký tự).", 422);
  await Execute(async () =>
  {
   var now = Clock.BayGioUtc;
   a.I.GiaiDoan = "KhacPhuc"; a.I.ThoiDiemDong = null; a.I.ThoiDiemChoXacNhan = null; a.I.KieuDong = null;
   var order = await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == id).MaxAsync(s => (int?)s.ThuTu) ?? 0;
   db.Add(NewStep(id, order + 1, Cut("Xử lý vấn đề tái diễn: " + r, 300), null, true, "NguoiGap", null, 240, now));
   Log(id, a.Viewer, "MoLai", "Mở lại: " + r);
   if (a.I.MaQuanTriXuLy is long ad) notifications.Tao(ad, "SuCo", "Sự cố được mở lại: " + Cut(r, 140), Url(id));
   if (await ProviderAccountOfBooking(a.I.MaYeuCau) is long pa) notifications.Tao(pa, "SuCo", "Khách mở lại sự cố liên quan dịch vụ của bạn: " + Cut(r, 140), Url(id));
   await db.SaveChangesAsync(); SyncStatus(a.I, true, now);
  });
 }

 public async Task Stop(long id, string? reason)
 {
  var a = await Open(id); RequireOpen(a.I);
  Require(a.Viewer is "NguoiGap" or "QuanTri", "Chỉ người gặp sự cố dừng được.", 403);
  var r = (reason ?? "").Trim();
  Require(r.Length is >= 10 and <= 500, "Nêu lý do dừng (10–500 ký tự), ví dụ: báo nhầm.", 422);
  await Execute(async () =>
  {
   a.I.GiaiDoan = "Dung"; a.I.ThoiDiemDong = Clock.BayGioUtc; a.I.KieuDong = null; a.I.KetQuaXuLy = Cut("Dừng: " + r, 2000);
   Log(id, a.Viewer, "Dung", "Dừng xử lý: " + r);
   if (await ProviderAccountOfBooking(a.I.MaYeuCau) is long pa) notifications.Tao(pa, "SuCo", "Khách đã dừng sự cố liên quan dịch vụ của bạn.", Url(id));
   await db.SaveChangesAsync(); SyncStatus(a.I, true, Clock.BayGioUtc);
  });
 }

 // ---------- Danh sach ----------
 public async Task<List<IncidentRow>> ForPlan(long planId)
 {
  RoleRequired(Traveler);
  Require(await IsTripPeople(planId, UserId), "Không tìm thấy chuyến đi.", 404);
  return await Rows(db.TinhHuongPhatSinh.AsNoTracking().Where(i => i.MaKeHoach == planId).OrderBy(i => i.GiaiDoan == "DaXong" || i.GiaiDoan == "Dung" ? 1 : 0).ThenBy(i => i.MucDo == "KhanCap" ? 0 : i.MucDo == "Gap" ? 1 : 2).ThenByDescending(i => i.ThoiDiemGhiNhan));
 }

 /// <summary>Chuyen cua toi va chuyen chung da tham gia (de chon xem su co).</summary>
 public async Task<List<KeHoachChuyenDi>> MyTrips()
 {
  RoleRequired(Traveler);
  return await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.MaTaiKhoan == UserId || db.Set<ThanhVienChuyenDi>().Any(m => m.PlanId == p.MaKeHoach && m.AccountId == UserId && m.Status == "Accepted"))
   .OrderByDescending(p => p.NgayKetThuc >= Clock.HomNay).ThenBy(p => p.NgayBatDau).ToListAsync();
 }

 /// <summary>Hoat dong va dich vu da dat cua chuyen (cho ca thanh vien chuyen chung) de chon khi ghi nhan su co.</summary>
 public async Task<List<HoatDongLichTrinh>> TripActivities(long planId)
 {
  RoleRequired(Traveler); Require(await IsTripPeople(planId, UserId), "Không tìm thấy chuyến đi.", 404);
  return await db.HoatDongLichTrinh.AsNoTracking().Where(x => x.MaKeHoach == planId).OrderBy(x => x.Ngay).ThenBy(x => x.Gio).ThenBy(x => x.ThuTu).ToListAsync();
 }
 public async Task<List<IncidentBookingView>> TripBookings(long planId)
 {
  RoleRequired(Traveler); Require(await IsTripPeople(planId, UserId), "Không tìm thấy chuyến đi.", 404);
  return await (from y in db.YeuCauDatDichVu.AsNoTracking() join sv in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals sv.MaDichVu join p in db.NhaCungCapDichVu.AsNoTracking() on sv.MaNhaCungCap equals p.MaNhaCungCap
                where y.MaKeHoach == planId && (y.TrangThai == TrangThaiYeuCau.DaXacNhan || y.TrangThai == TrangThaiYeuCau.HoanThanh || y.TrangThai == TrangThaiYeuCau.ThucHienMotPhan)
                orderby y.NgayBatDau select new IncidentBookingView(y, sv.TenDichVu, sv.MaDichVu, p.TenDonVi, p.SoDienThoai)).ToListAsync();
 }

 public async Task<List<IncidentRow>> ForProvider()
 {
  RoleRequired(ProviderRole);
  var mine = from y in db.YeuCauDatDichVu join s in db.DichVuDuLich on y.MaDichVu equals s.MaDichVu join p in db.NhaCungCapDichVu on s.MaNhaCungCap equals p.MaNhaCungCap where p.MaTaiKhoan == UserId select y.MaYeuCau;
  return await Rows(db.TinhHuongPhatSinh.AsNoTracking().Where(i => i.MaYeuCau != null && mine.Contains(i.MaYeuCau.Value))
   .OrderBy(i => i.GiaiDoan == "DaXong" || i.GiaiDoan == "Dung" ? 1 : 0).ThenByDescending(i => i.ThoiDiemGhiNhan).Take(200));
 }

 public async Task<int> ProviderWaitingCount()
 {
  if (Role != ProviderRole) return 0;
  var mine = from y in db.YeuCauDatDichVu join s in db.DichVuDuLich on y.MaDichVu equals s.MaDichVu join p in db.NhaCungCapDichVu on s.MaNhaCungCap equals p.MaNhaCungCap where p.MaTaiKhoan == UserId select y.MaYeuCau;
  return await db.Set<BuocXuLySuCo>().CountAsync(s => s.VaiTro == "NhaCungCap" && s.TrangThai == "Cho" && db.TinhHuongPhatSinh.Any(i => i.MaTinhHuong == s.MaTinhHuong && i.MaYeuCau != null && mine.Contains(i.MaYeuCau.Value) && (i.GiaiDoan == "UngPho" || i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan")));
 }

 // ---------- Dich vu thay the khan ----------
 async Task<List<IncidentReplacement>> Replacements(long id) =>
  await (from r in db.Set<YeuCauThayThe>().AsNoTracking() where r.MaTinhHuong == id
         join y in db.YeuCauDatDichVu.AsNoTracking() on r.MaYeuCau equals y.MaYeuCau
         join sv in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals sv.MaDichVu
         join p in db.NhaCungCapDichVu.AsNoTracking() on sv.MaNhaCungCap equals p.MaNhaCungCap
         let br = db.Set<YeuCauDatCoSo>().Where(b => b.RequestId == y.MaYeuCau).FirstOrDefault()
         orderby r.ThoiDiemGui, r.MaYeuCau
         select new IncidentReplacement(y, sv.TenDichVu, p.TenDonVi, br == null ? null : br.BranchName,
          br == null ? p.SoDienThoai : db.Set<CoSoDichVu>().Where(c => c.Id == br.BranchId).Select(c => c.Phone).FirstOrDefault() ?? p.SoDienThoai, r.ThoiDiemGui)).ToListAsync();

 static double Km(decimal lat1, decimal lng1, decimal lat2, decimal lng2)
 {
  static double Rad(decimal d) => (double)d * Math.PI / 180;
  var dLat = Rad(lat2 - lat1); var dLng = Rad(lng2 - lng1);
  var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
  return 6371 * 2 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
 }

 /// <summary>
 /// Co so co the thay the: cung loai dich vu, khac nha cung cap, dang cong bo va tiep nhan, co co so (chi nhanh) dat duoc qua website,
 /// khong tam ngung va khong danh dau het nhan trong nhung ngay can; o cung diem den hoac trong ban kinh 25 km tu vi tri su co
 /// (hoac vi tri co so cu). Nen tang khong biet so phong trong: day chi la danh sach gui yeu cau, co so xac nhan moi co cho.
 /// </summary>
 async Task<(List<IncidentAlternative> List, string? Note, DateOnly Start, DateOnly? End)> FindAlternatives(TinhHuongPhatSinh i)
 {
  var y = await db.YeuCauDatDichVu.AsNoTracking().SingleAsync(x => x.MaYeuCau == i.MaYeuCau);
  var s0 = await db.DichVuDuLich.AsNoTracking().SingleAsync(x => x.MaDichVu == y.MaDichVu);
  var kind = DanhMuc.ChuanHoa(s0.LoaiDichVu); var today = Clock.HomNay;
  var start = today > y.NgayBatDau ? today : y.NgayBatDau;
  DateOnly? end = y.NgayKetThuc is DateOnly e && e > start ? e : null;
  if (kind == "LuuTru" && end == null) return ([], "Hôm nay là ngày trả phòng của đơn này, không cần đặt thêm đêm nào.", start, end);
  var last = AvailabilityService.LastServiceDay(s0, start, end);
  decimal? lat = i.ViDo, lng = i.KinhDo;
  if (lat == null || lng == null)
  {
   var old = await (from b in db.Set<YeuCauDatCoSo>().AsNoTracking() where b.RequestId == y.MaYeuCau join c in db.Set<CoSoDichVu>().AsNoTracking() on b.BranchId equals c.Id select new { c.Latitude, c.Longitude }).FirstOrDefaultAsync();
   lat = old?.Latitude; lng = old?.Longitude;
  }
  var rows = await (from x in PublicServices().AsNoTracking()
                    where x.MaDichVu != s0.MaDichVu && x.MaNhaCungCap != s0.MaNhaCungCap && x.TrangThaiTiepNhan == TrangThaiTiepNhan.TiepNhan
                     && !(x.TamNgungTu != null && x.TamNgungTu <= last && (x.TamNgungDen == null || x.TamNgungDen >= start))
                     && !db.LichPhucVuDichVu.Any(l => l.MaDichVu == x.MaDichVu && !l.TiepNhan && l.Ngay >= start && l.Ngay <= last)
                    join l in db.Set<DichVuCoSo>().AsNoTracking() on x.MaDichVu equals l.ServiceId
                    join c in Resolve<BranchService>().PublicBranches().AsNoTracking() on l.BranchId equals c.Id
                    join p in db.NhaCungCapDichVu.AsNoTracking() on x.MaNhaCungCap equals p.MaNhaCungCap
                    select new { x.MaDichVu, x.TenDichVu, x.LoaiDichVu, x.MaDiaDiem, x.GiaThamKhao, Provider = p.TenDonVi, BranchId = c.Id, c.Name, c.Address, Phone = c.Phone ?? p.SoDienThoai, c.Latitude, c.Longitude })
                   .Take(500).ToListAsync();
  var list = rows.Where(r => DanhMuc.ChuanHoa(r.LoaiDichVu) == kind && (ServiceKinds.Get(r.LoaiDichVu)?.Bookable ?? true))
   .Select(r => new { r, Km = lat != null && lng != null && r.Latitude != null && r.Longitude != null ? Km(lat.Value, lng.Value, r.Latitude.Value, r.Longitude.Value) : (double?)null })
   .Where(x => (s0.MaDiaDiem != null && x.r.MaDiaDiem == s0.MaDiaDiem) || x.Km <= NearbyKm)
   .OrderBy(x => x.Km ?? double.MaxValue).ThenBy(x => x.r.GiaThamKhao ?? decimal.MaxValue)
   .Take(8).Select(x => new IncidentAlternative(x.r.MaDichVu, x.r.BranchId, x.r.TenDichVu, x.r.Provider, x.r.Name, x.r.Address, x.r.Phone, x.r.GiaThamKhao, x.Km == null ? null : Math.Round(x.Km.Value, 1))).ToList();
  return (list, list.Count == 0 ? "Chưa có cơ sở cùng loại ở gần nhận khách qua website trong những ngày này. Tìm trên bản đồ và gọi trực tiếp." : null, start, end);
 }

 /// <summary>Gui yeu cau thay the khan toi toi da 3 co so. Co so xac nhan dau tien nhan don; cac yeu cau con lai tu rut (ReplacementConfirmed).</summary>
 public async Task<int> RequestReplacements(long id, List<string> picks)
 {
  var a = await Open(id); RequireOpen(a.I); RoleRequired(Traveler);
  Require(a.Viewer is "NguoiGap" or "DiCung", "Chỉ người trong chuyến gửi được yêu cầu thay thế.", 403);
  Require(a.I.MaYeuCau != null, "Sự cố chưa gắn dịch vụ đã đặt.", 409);
  var chosen = picks.Select(v => v.Split(':')).Where(v => v.Length == 2 && long.TryParse(v[0], out _) && long.TryParse(v[1], out _)).Select(v => (Service: long.Parse(v[0]), Branch: long.Parse(v[1]))).Distinct().ToList();
  Require(chosen.Count is >= 1 and <= MaxReplacements, $"Chọn từ 1 đến {MaxReplacements} cơ sở.", 422);
  var sentBefore = await (from r in db.Set<YeuCauThayThe>().AsNoTracking() where r.MaTinhHuong == id join y in db.YeuCauDatDichVu.AsNoTracking() on r.MaYeuCau equals y.MaYeuCau select y).ToListAsync();
  Require(!sentBefore.Any(y => UsedState(y.TrangThai)), "Đã có cơ sở nhận yêu cầu thay thế.", 409);
  var waiting = sentBefore.Where(y => y.TrangThai is TrangThaiYeuCau.ChoPhanHoi or TrangThaiYeuCau.DeXuatKhac).ToList();
  Require(waiting.Count + chosen.Count <= MaxReplacements, $"Mỗi lúc chỉ chờ tối đa {MaxReplacements} cơ sở. Rút bớt yêu cầu đang chờ trước.", 422);
  var (alts, _, start, end) = await FindAlternatives(a.I);
  var original = await db.YeuCauDatDichVu.AsNoTracking().SingleAsync(x => x.MaYeuCau == a.I.MaYeuCau);
  var booking = Resolve<IDatDichVuService>();
  var inputs = new List<(BookingInput Input, IncidentAlternative Alt)>();
  foreach (var c in chosen)
  {
   var alt = alts.FirstOrDefault(x => x.ServiceId == c.Service && x.BranchId == c.Branch) ?? throw new BusinessException("Cơ sở đã chọn không còn phù hợp (ngừng nhận khách hoặc ngoài khu vực). Tải lại trang.", 409);
   Require(!sentBefore.Any(y => y.MaDichVu == c.Service), "Đã gửi yêu cầu thay thế tới cơ sở này rồi.", 409);
   var input = new BookingInput
   {
    ServiceId = c.Service, BranchId = c.Branch, PlanId = a.Plan.MaTaiKhoan == UserId ? a.I.MaKeHoach : null, Start = start, End = end, People = original.SoNguoi, Quantity = original.SoLuong,
    Notes = Cut($"KHẨN – khách đang gặp sự cố với dịch vụ đã đặt nơi khác, cần thay thế từ {start:dd/MM}" + (end != null ? $" đến {end:dd/MM}" : "") + ". Yêu cầu cũng gửi tới cơ sở khác: cơ sở xác nhận trước nhận khách, các yêu cầu còn lại tự rút.", 1000),
    SubmissionId = Stable($"thay-the:{id}:{c.Service}:{c.Branch}:{sentBefore.Count(y => y.MaDichVu == c.Service)}")
   };
   await booking.KiemTraTruocGuiAsync(input);
   inputs.Add((input, alt));
  }
  var sent = new List<(long Id, IncidentAlternative Alt)>();
  foreach (var (input, alt) in inputs)
  {
   var rid = await booking.GuiYeuCauAsync(input); sent.Add((rid, alt));
   try { await Resolve<ChatService>().AttachBooking(rid); } catch (BusinessException) { /* yeu cau da gui; chi khong gan duoc tro chuyen */ }
  }
  await Execute(async () =>
  {
   var now = Clock.BayGioUtc;
   foreach (var (rid, alt) in sent)
   {
    if (!await db.Set<YeuCauThayThe>().AnyAsync(x => x.MaYeuCau == rid)) db.Add(new YeuCauThayThe { MaYeuCau = rid, MaTinhHuong = id, ThoiDiemGui = now });
    if (await ProviderAccountOfBooking(rid) is long pa) notifications.Tao(pa, "YeuCauDatMoi", $"KHẨN: khách đang gặp sự cố cần {alt.Service} từ {start:dd/MM}. Cơ sở xác nhận trước nhận khách (yêu cầu #{rid}).", "/nha-cung-cap/yeu-cau/" + rid);
   }
   Log(id, a.Viewer, "ThayThe", $"Gửi yêu cầu thay thế khẩn tới {sent.Count} cơ sở: {string.Join(", ", sent.Select(x => x.Alt.Provider + " – " + x.Alt.Branch))}. Cơ sở xác nhận trước nhận khách; các yêu cầu còn lại tự rút.");
   Tell(await TripPeople(a.I.MaKeHoach), $"Đã gửi yêu cầu thay thế khẩn tới {sent.Count} cơ sở.", id);
  });
  return sent.Count;
 }

 /// <summary>
 /// Goi trong giao dich xac nhan yeu cau dat (DatDichVuService.ChapNhanAsync). Yeu cau thuoc nhom thay the: neu da co yeu cau khac
 /// trong nhom duoc xac nhan thi tu choi (409); nguoc lai rut cac yeu cau con dang cho. Giao dich Serializable va RowVersion cua
 /// yeu cau dam bao hai co so xac nhan cung luc chi mot ben thanh cong.
 /// </summary>
 public static async Task ReplacementConfirmed(AppDbContext db, IThongBaoService notifications, YeuCauDatDichVu y, DateTime now)
 {
  var link = await db.Set<YeuCauThayThe>().AsNoTracking().SingleOrDefaultAsync(x => x.MaYeuCau == y.MaYeuCau);
  if (link == null) return;
  var ids = await db.Set<YeuCauThayThe>().Where(x => x.MaTinhHuong == link.MaTinhHuong && x.MaYeuCau != y.MaYeuCau).Select(x => x.MaYeuCau).ToListAsync();
  var others = await db.YeuCauDatDichVu.Where(x => ids.Contains(x.MaYeuCau)).ToListAsync();
  if (others.Any(x => UsedState(x.TrangThai))) throw new BusinessException("Khách đã nhận dịch vụ thay thế ở cơ sở khác; yêu cầu này không còn hiệu lực.", 409);
  var withdrawn = 0;
  foreach (var o in others.Where(x => x.TrangThai is TrangThaiYeuCau.ChoPhanHoi or TrangThaiYeuCau.DeXuatKhac))
  {
   o.TrangThai = TrangThaiYeuCau.KhongTiepTuc; o.LyDo = "Khách đã có dịch vụ thay thế ở cơ sở khác."; o.PhienBan++; o.ThoiDiemPhanHoi = now; withdrawn++;
   var pa = await (from sv in db.DichVuDuLich join p in db.NhaCungCapDichVu on sv.MaNhaCungCap equals p.MaNhaCungCap where sv.MaDichVu == o.MaDichVu select p.MaTaiKhoan).SingleAsync();
   notifications.Tao(pa, "YeuCauKhongTiepTuc", $"Yêu cầu #{o.MaYeuCau} không tiếp tục: khách đã có dịch vụ thay thế ở cơ sở khác.", "/nha-cung-cap/yeu-cau/" + o.MaYeuCau);
  }
  var name = await (from sv in db.DichVuDuLich join p in db.NhaCungCapDichVu on sv.MaNhaCungCap equals p.MaNhaCungCap where sv.MaDichVu == y.MaDichVu select p.TenDonVi + " – " + sv.TenDichVu).SingleAsync();
  LogSystem(db, link.MaTinhHuong, "ThayThe", $"{name} đã xác nhận yêu cầu thay thế #{y.MaYeuCau}." + (withdrawn > 0 ? $" {withdrawn} yêu cầu còn lại tự rút." : ""), now);
  foreach (var st in await db.Set<BuocXuLySuCo>().Where(x => x.MaTinhHuong == link.MaTinhHuong && x.HanhDong == "TimThayThe" && x.TrangThai == "Cho").ToListAsync())
  { st.TrangThai = "Xong"; st.ThoiDiemXong = now; st.KetQua = $"{name} nhận khách (yêu cầu #{y.MaYeuCau})."; }
  var i = await db.TinhHuongPhatSinh.SingleAsync(x => x.MaTinhHuong == link.MaTinhHuong);
  foreach (var who in await PeopleOf(db, i.MaKeHoach)) notifications.Tao(who, "SuCo", $"Đã có chỗ thay thế: {name} xác nhận yêu cầu #{y.MaYeuCau}.", Url(i.MaTinhHuong));
 }

 static async Task<List<long>> PeopleOf(AppDbContext db, long planId)
 {
  var owner = await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.MaKeHoach == planId).Select(p => p.MaTaiKhoan).SingleAsync();
  var members = await db.Set<ThanhVienChuyenDi>().AsNoTracking().Where(m => m.PlanId == planId && m.Status == "Accepted").Select(m => m.AccountId).ToListAsync();
  return members.Append(owner).Distinct().ToList();
 }

 // ---------- Ho so su co cua co so ----------
 /// <summary>So lieu cong khai va cho quan tri vien: so su co da duoc quan tri vien ket luan, so lan co loi, so lan khong thuc hien ket luan, ty le tra loi dung han.</summary>
 public async Task<ProviderIncidentStats> StatsForProvider(long providerId)
 {
  var mine = from y in db.YeuCauDatDichVu join sv in db.DichVuDuLich on y.MaDichVu equals sv.MaDichVu where sv.MaNhaCungCap == providerId select y.MaYeuCau;
  var incidents = db.TinhHuongPhatSinh.AsNoTracking().Where(i => i.MaYeuCau != null && mine.Contains(i.MaYeuCau.Value));
  var verdicts = await incidents.Select(i => new { i.LoiCoSo, i.CoSoKhongThucHien }).ToListAsync();
  var now = Clock.BayGioUtc;
  var answers = await db.Set<BuocXuLySuCo>().AsNoTracking().Where(s => s.HanhDong == "TraLoiCoSo" && s.HanChot != null && incidents.Any(i => i.MaTinhHuong == s.MaTinhHuong) && (s.TrangThai == "Xong" || s.HanChot < now))
   .Select(s => new { s.TrangThai, s.ThoiDiemXong, s.HanChot, s.KetQua }).ToListAsync();
  // Buoc tra loi duoc dong boi phan xu cua quan tri vien (co so khong tra loi) tinh la khong dung han.
  var onTime = answers.Count(s => s.TrangThai == "Xong" && s.ThoiDiemXong <= s.HanChot && s.KetQua != "Theo phân xử của quản trị viên.");
  return new(verdicts.Count(v => v.LoiCoSo != null), verdicts.Count(v => v.LoiCoSo == true), verdicts.Count(v => v.CoSoKhongThucHien), answers.Count, onTime);
 }

 // ---------- Nguoi lien he khan cap ----------
 public async Task<LienHeKhanCap?> MyEmergencyContact() => UserId == 0 ? null : await db.Set<LienHeKhanCap>().AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId);
 public async Task SaveEmergencyContact(string? name, string? relation, string? phone)
 {
  RoleRequired(Traveler);
  var n = (name ?? "").Trim(); var p = NormalizePhone(phone);
  if (n.Length == 0 && string.IsNullOrWhiteSpace(phone))
  { await Execute(async () => { var old = await db.Set<LienHeKhanCap>().SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId); if (old != null) db.Remove(old); }); return; }
  Require(n.Length is >= 2 and <= 100, "Nhập tên người thân (2–100 ký tự).", 422);
  Require(p != null && p.Length <= 15, "Số điện thoại không hợp lệ.", 422);
  await Execute(async () =>
  {
   var row = await db.Set<LienHeKhanCap>().SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId);
   if (row == null) { row = new LienHeKhanCap { MaTaiKhoan = UserId }; db.Add(row); }
   row.HoTen = n; row.QuanHe = string.IsNullOrWhiteSpace(relation) ? null : Cut(relation.Trim(), 50); row.SoDienThoai = p!; row.ThoiDiemCapNhat = Clock.BayGioUtc;
  });
 }

 // ---------- Dich vu nen: han chot, dong bo de nghi, dong ho so ----------
 /// <summary>
 /// Chay moi phut, khong co nguoi dang nhap:
 /// 1. Khan cap co nguoi di cung ma 5 phut chua ai nhan: bao lai nguoi trong chuyen mot lan (nen tang khong truc cuu ho, khong chuyen quan tri vien).
 /// 2. Co so qua han tra loi: chuyen quan tri vien (tranh chap). Co so qua han thuc hien ket luan: ghi khong thuc hien, bao quan tri vien xem xet tam dinh chi.
 ///    Buoc khac qua han: nhac mot lan.
 /// 3. De nghi doi/huy gui co so: co so chap nhan thi doi lich trinh; tu choi hoac khach rut thi hoat dong quay lai cho quyet dinh.
 /// 4. Cho xac nhan qua 24 gio: dong o trang thai khong co xac nhan (khong tinh la da giai quyet).
 /// 5. Chuyen da ket thuc 7 ngay ma su co con mo, khong co tranh chap dang cho quan tri vien: dong o trang thai khong co xac nhan.
 /// </summary>
 public static async Task Sweep(AppDbContext db, IThongBaoService notifications, DateTime now, DateOnly today, CancellationToken token)
 {
  var admins = await db.TaiKhoan.AsNoTracking().Where(a => a.VaiTro == VaiTro.QUAN_TRI_VIEN && a.TrangThai == TrangThaiTaiKhoan.HoatDong).Select(a => a.MaTaiKhoan).ToListAsync(token);
  void Escalate(TinhHuongPhatSinh i, string reason)
  {
   i.DaChuyenCap = true; i.ThoiDiemChuyenCap = now; i.LyDoChuyenCap = Cut(reason, 300); i.PhanXu = null; i.LoiCoSo = null; i.ThoiDiemCapNhat = now;
   LogSystem(db, i.MaTinhHuong, "ChuyenCap", "Tự chuyển quản trị viên: " + reason, now);
   foreach (var ad in admins) notifications.Tao(ad, "SuCo", $"Tranh chấp với cơ sở cần xem xét: {Cut(reason, 140)}", Url(i.MaTinhHuong));
  }
  async Task<long> Reporter(TinhHuongPhatSinh i) => i.MaNguoiBao ?? await db.KeHoachChuyenDi.AsNoTracking().Where(p => p.MaKeHoach == i.MaKeHoach).Select(p => p.MaTaiKhoan).SingleAsync(token);
  // 1. Khan cap chua ai nhan: nhac lai nguoi di cung mot lan.
  var ackBefore = now.AddMinutes(-EmergencyAckMinutes);
  foreach (var i in await db.TinhHuongPhatSinh.Where(i => i.GiaiDoan == "UngPho" && i.ThoiDiemGhiNhan <= ackBefore && !db.Set<NhatKySuCo>().Any(l => l.MaTinhHuong == i.MaTinhHuong && l.Loai == "NhacKhanCap")).Take(50).ToListAsync(token))
  {
   LogSystem(db, i.MaTinhHuong, "NhacKhanCap", $"Quá {EmergencyAckMinutes} phút chưa có người đi cùng nhận; đã báo lại cả nhóm.", now);
   var reporter = await Reporter(i);
   foreach (var p in await PeopleOf(db, i.MaKeHoach)) if (p != reporter) notifications.Tao(p, "SuCo", "NHẮC LẠI: sự cố khẩn cấp trong chuyến chưa có ai nhận. Gọi ngay cho người gặp sự cố; nguy hiểm thì gọi 115 hoặc 113.", Url(i.MaTinhHuong));
  }
  // 2. Buoc qua han.
  var late = await (from s in db.Set<BuocXuLySuCo>() join i in db.TinhHuongPhatSinh on s.MaTinhHuong equals i.MaTinhHuong
                    where s.TrangThai == "Cho" && s.HanChot < now && !s.DaNhac && (i.GiaiDoan == "UngPho" || i.GiaiDoan == "KhacPhuc" || i.GiaiDoan == "ChoXacNhan")
                    select new { S = s, I = i }).Take(100).ToListAsync(token);
  foreach (var x in late)
  {
   x.S.DaNhac = true;
   if (x.S.HanhDong == "ThucHienKetLuan")
   {
    x.I.CoSoKhongThucHien = true; x.I.ThoiDiemCapNhat = now;
    LogSystem(db, x.I.MaTinhHuong, "KhongThucHien", "Cơ sở quá hạn chưa thực hiện kết luận: " + x.S.NoiDung + ".", now);
    foreach (var ad in admins) notifications.Tao(ad, "SuCo", "Cơ sở không thực hiện kết luận đúng hạn: xem xét tạm đình chỉ.", Url(x.I.MaTinhHuong));
    notifications.Tao(await Reporter(x.I), "SuCo", "Cơ sở chưa thực hiện kết luận đúng hạn; quản trị viên đã được báo để xem xét xử lý cơ sở.", Url(x.I.MaTinhHuong));
   }
   else if (x.S.VaiTro == "NhaCungCap")
   {
    if (!x.I.DaChuyenCap || x.I.PhanXu != null) Escalate(x.I, "Cơ sở quá hạn: " + x.S.NoiDung + ".");
    foreach (var p in await PeopleOf(db, x.I.MaKeHoach)) notifications.Tao(p, "SuCo", "Cơ sở chưa trả lời đúng hạn; quản trị viên đã được báo. Bạn có thể gửi yêu cầu thay thế ngay.", Url(x.I.MaTinhHuong));
   }
   else
   {
    var target = x.S.VaiTro == "QuanTri" ? admins : x.S.VaiTro == "DiCung" ? await PeopleOf(db, x.I.MaKeHoach) : [await Reporter(x.I)];
    foreach (var p in target) notifications.Tao(p, "SuCo", "Quá hạn bước xử lý sự cố: " + x.S.NoiDung, Url(x.I.MaTinhHuong));
    LogSystem(db, x.I.MaTinhHuong, "Nhac", "Nhắc bước quá hạn: " + x.S.NoiDung, now);
   }
  }
  // 3. De nghi doi (doi hoat dong co don da xac nhan) co ket qua: chap nhan thi doi lich trinh; tu choi/rut thi don giu nhu cu, khach chon lai.
  var touched = new HashSet<long>();
  var answered = await (from l in db.TinhHuongHoatDong join d in db.DeNghiDieuChinhDichVu on l.MaDeNghi equals d.MaDeNghi
                        where l.MaDeNghi != null && l.KetQuaCoSo == null
                         && (d.TrangThai == TrangThaiDeNghiDieuChinh.ChapNhan || d.TrangThai == TrangThaiDeNghiDieuChinh.TuChoi || d.TrangThai == TrangThaiDeNghiDieuChinh.DaRut)
                        select new { L = l, D = d }).Take(100).ToListAsync(token);
  foreach (var x in answered)
  {
   var act = await db.HoatDongLichTrinh.SingleAsync(a => a.MaHoatDong == x.L.MaHoatDong, token);
   var i = await db.TinhHuongPhatSinh.SingleAsync(t => t.MaTinhHuong == x.L.MaTinhHuong, token);
   var plan = await db.KeHoachChuyenDi.SingleAsync(p => p.MaKeHoach == act.MaKeHoach, token);
   touched.Add(i.MaTinhHuong);
   if (x.D.TrangThai == TrangThaiDeNghiDieuChinh.ChapNhan)
   {
    x.L.KetQuaCoSo = "ChapNhan";
    if (x.L.NgayMoi is DateOnly to && act.Ngay != to && to >= plan.NgayBatDau && to <= plan.NgayKetThuc)
    {
     var maxOrder = await db.HoatDongLichTrinh.Where(a => a.MaKeHoach == act.MaKeHoach && a.Ngay == to).MaxAsync(a => (int?)a.ThuTu, token) ?? 0;
     LogSystem(db, i.MaTinhHuong, "LichTrinh", $"Cơ sở chấp nhận đề nghị (đơn #{x.D.MaYeuCau}): đã dời “{act.NoiDung}” từ {act.Ngay:dd/MM} sang {to:dd/MM}.", now);
     act.Ngay = to; act.ThuTu = maxOrder + 1; plan.TrangThai = TrangThaiKeHoach.Nhap; plan.ThoiDiemCapNhat = now;
    }
    else LogSystem(db, i.MaTinhHuong, "LichTrinh", $"Cơ sở chấp nhận đề nghị cho “{act.NoiDung}” (đơn #{x.D.MaYeuCau}).", now);
   }
   else
   {
    x.L.KetQuaCoSo = "TuChoi"; x.L.QuyetDinh = null; x.L.NgayMoi = null;
    var why = x.D.TrangThai == TrangThaiDeNghiDieuChinh.TuChoi ? "Cơ sở không nhận dời" + (x.D.QuyetDinh != null ? $" ({Cut(x.D.QuyetDinh, 120)})" : "") : "Đề nghị dời đã rút";
    LogSystem(db, i.MaTinhHuong, "LichTrinh", $"{why} cho “{act.NoiDung}”; đơn #{x.D.MaYeuCau} giữ ngày cũ. Chọn lại quyết định cho hoạt động này.", now);
    foreach (var st in await db.Set<BuocXuLySuCo>().Where(s => s.MaTinhHuong == i.MaTinhHuong && s.HanhDong == "QuyetDinhHD" && s.TrangThai == "Xong").ToListAsync(token)) { st.TrangThai = "Cho"; st.ThoiDiemXong = null; }
    notifications.Tao(await Reporter(i), "SuCo", $"{why} cho “{act.NoiDung}”; đơn #{x.D.MaYeuCau} giữ ngày cũ. Chọn lại quyết định.", Url(i.MaTinhHuong));
   }
  }
  if (touched.Count > 0)
  {
   await db.SaveChangesAsync(token);
   foreach (var i in await db.TinhHuongPhatSinh.Where(t => touched.Contains(t.MaTinhHuong)).ToListAsync(token)) await AdvanceCore(db, notifications, i, now, 0, "HeThong");
  }
  // 4. Cho xac nhan qua han: dong, khong tinh la da giai quyet.
  var confirmBefore = now.AddHours(-AutoCloseHours);
  foreach (var i in await db.TinhHuongPhatSinh.Where(i => i.GiaiDoan == "ChoXacNhan" && i.ThoiDiemChoXacNhan <= confirmBefore).Take(50).ToListAsync(token))
  {
   i.GiaiDoan = "DaXong"; i.KieuDong = "KhongPhanHoi"; i.ThoiDiemDong = now; i.KetQuaXuLy ??= $"Đóng sau {AutoCloseHours} giờ không có xác nhận của người gặp sự cố.";
   SyncStatus(i, true, now);
   LogSystem(db, i.MaTinhHuong, "Dong", $"Đóng vì {AutoCloseHours} giờ không có xác nhận (không tính là đã giải quyết). Mở lại được trong {ReopenDays} ngày.", now);
   notifications.Tao(await Reporter(i), "SuCo", $"Sự cố đã đóng vì không có xác nhận. Nếu chưa ổn, mở lại trong {ReopenDays} ngày.", Url(i.MaTinhHuong));
  }
  // 5. Chuyen da ket thuc lau ma su co van mo va khong co tranh chap cho quan tri vien.
  var staleDay = today.AddDays(-StaleAfterTripDays);
  foreach (var i in await (from i in db.TinhHuongPhatSinh join p in db.KeHoachChuyenDi on i.MaKeHoach equals p.MaKeHoach
                           where (i.GiaiDoan == "UngPho" || i.GiaiDoan == "KhacPhuc") && p.NgayKetThuc < staleDay && !(i.DaChuyenCap && i.PhanXu == null) && !i.CoSoKhongThucHien
                           select i).Take(50).ToListAsync(token))
  {
   i.GiaiDoan = "DaXong"; i.KieuDong = "KhongPhanHoi"; i.ThoiDiemDong = now; i.KetQuaXuLy ??= $"Đóng vì chuyến đi đã kết thúc hơn {StaleAfterTripDays} ngày mà không có cập nhật.";
   SyncStatus(i, true, now);
   LogSystem(db, i.MaTinhHuong, "Dong", $"Đóng vì chuyến đi đã kết thúc hơn {StaleAfterTripDays} ngày mà không có cập nhật. Mở lại được trong {ReopenDays} ngày.", now);
  }
  await db.SaveChangesAsync(token);
 }
}

/// <summary>Chay quy tac han chot cua su co moi phut.</summary>
public sealed class IncidentDeadlineService(IServiceScopeFactory scopes, ILogger<IncidentDeadlineService> logger) : BackgroundService
{
 protected override async Task ExecuteAsync(CancellationToken token)
 {
  using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
  do
  {
   try
   {
    using var scope = scopes.CreateScope();
    var clock = scope.ServiceProvider.GetRequiredService<IDongHo>();
    await IncidentCaseService.Sweep(scope.ServiceProvider.GetRequiredService<AppDbContext>(), scope.ServiceProvider.GetRequiredService<IThongBaoService>(), clock.BayGioUtc, clock.HomNay, token);
   }
   catch (Exception error) when (!token.IsCancellationRequested) { logger.LogError(error, "Không chạy được quy tắc hạn chót sự cố; thử lại ở chu kỳ sau."); }
  } while (await timer.WaitForNextTickAsync(token));
 }
}
