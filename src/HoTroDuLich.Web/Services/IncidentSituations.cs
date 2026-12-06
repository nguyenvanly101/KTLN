namespace HoTroDuLich.Web.Services;

/// <summary>
/// Mot tinh huong khach chon bang mot cham. Trang su co dung cac truong nay de lam ngay viec giup duoc, khong bat khach dien bieu mau:
/// - Nearby: loai noi can tim quanh vi tri (ban do Goong, /api/lapkehoach/gan-day), co chi duong; dung duoc ca khi don dat ngoai website.
/// - BookingKinds: loai dich vu da dat co the lien quan (tu gan don hom nay; co don thi gui yeu cau khan toi co so tren website).
/// - Calls: so goi nhanh. Help: cac viec ho tro them (Family: nhan tin vi tri cho nguoi than; Insurance: tong dai bao hiem;
///   Police: nho xin giay xac nhan; Lend: nho nguoi di cung ung tien, ghi vao chia tien; Delay: hoi tre bao lau roi tinh lai lich).
/// </summary>
public sealed record IncidentSituation(string Key, string Label, string Group, string Type, bool Danger, bool LostStay, bool LostService,
 string[] BookingKinds, string[] Nearby, (string Number, string Label)[] Calls, string[] Help, string[] Steps)
{
 public bool Has(string help) => Help.Contains(help);
}

public static class IncidentSituations
{
 static string[] A(params string[] v) => v;
 static (string, string)[] C(params (string, string)[] v) => v;
 static readonly (string, string) Cap = ("115", "Cấp cứu 115"), Police = ("113", "Công an 113"), Rescue = ("112", "Cứu nạn 112"), Fire = ("114", "Cứu hộ 114"), Hotline = ("18001560", "Đường dây nóng du lịch");

 public static readonly (string Key, string Label)[] Groups =
 [
  ("DaDat", "Chỗ đã đặt, đã hẹn có vấn đề"), ("LichTrinh", "Lịch trình bị lỡ"), ("SucKhoe", "Sức khỏe"), ("TaiSan", "Tiền, giấy tờ, đồ đạc"), ("AnToan", "An toàn"), ("Nhom", "Người đi cùng"),
 ];

 public static readonly IncidentSituation[] All =
 [
  new("matphong", "Đến nơi không có phòng, bị hủy phòng", "DaDat", "LuuTruCoVanDe", false, true, true, A("LuuTru"), A("LuuTru", "NhaNghi"), C(), A(),
   A("Đưa xác nhận đặt phòng cho lễ tân, đề nghị phòng tương đương ngay tối nay.", "Không được thì tìm chỗ khác trước, giữ hóa đơn để đòi hoàn lại phần chênh lệch.")),
  new("phongkem", "Phòng bẩn, hỏng, sai mô tả", "DaDat", "LuuTruCoVanDe", false, false, false, A("LuuTru"), A("LuuTru", "NhaNghi"), C(), A(),
   A("Chụp ảnh ngay rồi báo lễ tân, đề nghị đổi phòng hoặc sửa.", "Không đổi được thì đề nghị giảm giá hoặc chuyển chỗ khác.")),
  new("quanhetcho", "Quán đóng cửa, hết chỗ, không nhận bàn đã đặt", "DaDat", "DichVuCoVanDe", false, false, true, A("AnUong"), A("AnUong", "CaPhe"), C(), A(),
   A("Chọn quán gần đó để thay, không cần quay về điểm cũ.", "Đã đặt cọc thì giữ tin nhắn, hóa đơn để đòi lại.")),
  new("tourhuy", "Tour, vé, hoạt động bị hủy hoặc không đúng hẹn", "DaDat", "DichVuCoVanDe", false, false, true, A("Tour", "HoatDong", "GiaiTri"), A("Tour", "HoatDong"), C(Hotline), A(),
   A("Giữ xác nhận đặt và chương trình đã hứa; hỏi nhà cung cấp đổi ngày, tour thay thế hoặc hoàn tiền.", "Chụp lại những điểm khác với cam kết.")),
  new("xekhongden", "Xe đón, xe thuê không đến", "DaDat", "DiChuyenGapSuCo", false, false, true, A("PhuongTien"), A("ThueXe", "BenXe"), C(), A("Delay"),
   A("Gọi nhà xe ngay; chờ khoảng 15 phút rồi tự gọi xe khác, giữ biên nhận để đòi hoàn lại.", "Bấm số phút bị trễ để hệ thống tính lại lịch hôm nay.")),

  new("dangtre", "Đang bị trễ lịch", "LichTrinh", "DiChuyenGapSuCo", false, false, false, A(), A(), C(), A("Delay"),
   A("Chọn số phút bị trễ: hệ thống tính các hoạt động còn lại hôm nay và đưa ra cách xếp lại.")),
  new("xehong", "Xe hỏng, hết xăng, thủng lốp", "LichTrinh", "DiChuyenGapSuCo", false, false, false, A("PhuongTien"), A("SuaXe", "TramXang"), C(), A("Delay"),
   A("Dừng ở nơi an toàn, bật đèn khẩn cấp.", "Xe thuê thì gọi chủ xe trước khi tự sửa.")),
  new("diemdong", "Điểm tham quan đóng cửa, hết vé", "LichTrinh", "DiemDenKhongPhucVu", false, false, false, A("HoatDong", "GiaiTri"), A("HoatDong"), C(), A(),
   A("Chọn điểm khác gần đó; đã mua vé thì giữ vé để hỏi hoàn tiền.")),
  new("thoitiet", "Mưa bão, không đi ngoài trời được", "LichTrinh", "ThoiTiet", false, false, false, A(), A("CaPhe", "TrungTamTM"), C(), A("Delay"),
   A("Tránh biển, suối, đèo khi mưa lớn, gió mạnh.", "Đổi sang chỗ trong nhà gần bạn, dời hoạt động ngoài trời sang ngày khác.")),

  new("om", "Ốm, sốt, đau bụng, say nắng", "SucKhoe", "SucKhoeCaNhan", false, false, false, A(), A("NhaThuoc", "PhongKham", "BenhVien"), C(Cap), A("Family", "Insurance"),
   A("Sốt cao, khó thở, nôn nhiều, lơ mơ: gọi 115, đừng tự đi.", "Giữ hóa đơn, đơn thuốc để làm hồ sơ bảo hiểm.")),
  new("chanthuong", "Chấn thương, tai nạn", "SucKhoe", "SucKhoeCaNhan", true, false, false, A(), A("BenhVien", "PhongKham"), C(Cap, Police), A("Family", "Insurance"),
   A("Không di chuyển người bị thương nếu nghi chấn thương đầu, cổ, lưng.", "Tai nạn giao thông: gọi thêm 113, chụp ảnh hiện trường, ghi biển số.", "Giữ hồ sơ bệnh án, biên bản cho bảo hiểm.")),
  new("ngodoc", "Ngộ độc, dị ứng sau khi ăn", "SucKhoe", "SucKhoeCaNhan", false, false, false, A(), A("BenhVien", "NhaThuoc"), C(Cap), A("Family", "Insurance"),
   A("Ngừng ăn thứ nghi ngờ, uống nước.", "Khó thở, sưng môi, mặt, ngất: gọi 115 ngay.", "Nhớ món đã ăn và giờ ăn để nói với bác sĩ.")),
  new("chich", "Bị chó cắn, rắn cắn, côn trùng chích", "SucKhoe", "SucKhoeCaNhan", false, false, false, A(), A("BenhVien", "PhongKham"), C(Cap), A("Family", "Insurance"),
   A("Rửa vết thương bằng nước sạch và xà phòng, giữ yên chỗ bị thương.", "Đến cơ sở y tế ngay, không tự đắp thuốc lạ.")),
  new("duoinuoc", "Gặp nạn khi tắm biển, leo núi", "SucKhoe", "SucKhoeCaNhan", true, false, false, A(), A("CuuHo", "BenhVien"), C(Fire, Cap), A("Family", "Insurance"),
   A("Gọi cứu hộ, báo rõ vị trí; không xuống cứu khi không có dụng cụ.", "Người được cứu lên: giữ ấm, đưa đến cơ sở y tế.")),

  new("matvi", "Mất ví, tiền, thẻ ngân hàng", "TaiSan", "MatGiayToTaiSan", false, false, false, A(), A("CongAn", "Atm"), C(Police), A("Police", "Lend", "Family", "Insurance"),
   A("Gọi tổng đài ngân hàng khóa thẻ ngay (số trên ứng dụng ngân hàng).", "Nhờ người thân chuyển tiền qua ứng dụng ngân hàng.")),
  new("matgiayto", "Mất CCCD, hộ chiếu, giấy tờ", "TaiSan", "MatGiayToTaiSan", false, false, false, A(), A("CongAn"), C(Police), A("Police", "Insurance"),
   A("Xin giấy xác nhận mất ở công an phường nơi mất: dùng tạm để làm thủ tục, nhận phòng.", "Hộ chiếu người nước ngoài: liên hệ đại sứ quán.", "Báo trước nơi ở, nhà xe nếu cần xuất trình giấy tờ.")),
  new("matdt", "Mất điện thoại", "TaiSan", "MatGiayToTaiSan", false, false, false, A(), A("SimWifi", "CongAn"), C(), A("Police", "Insurance"),
   A("Khóa hoặc định vị máy qua tài khoản Google, Apple từ máy khác.", "Gọi nhà mạng khóa SIM, khóa ứng dụng ngân hàng.")),
  new("matdo", "Mất hành lý, đồ đạc", "TaiSan", "MatGiayToTaiSan", false, false, false, A(), A("CongAn", "SieuThi"), C(Police), A("Police", "Insurance"),
   A("Mất ở sân bay, bến xe: làm biên bản ngay tại quầy, giữ thẻ hành lý.", "Mua tạm đồ thiết yếu, giữ hóa đơn để đòi bồi thường.")),
  new("hettien", "Hết tiền mặt, thẻ không dùng được", "TaiSan", "HetTienNganSach", false, false, false, A(), A("Atm", "DoiTien"), C(), A("Lend", "Family"),
   A("Thử ATM ngân hàng khác hoặc thanh toán bằng chuyển khoản, QR.")),

  new("lua", "Bị lừa, móc túi, chặt chém", "AnToan", "AnToanCaNhan", false, false, false, A(), A("CongAn"), C(Police, Hotline), A("Police"),
   A("Tránh tranh cãi nơi vắng người.", "Chụp ảnh, ghi biển số, giữ biên lai, tin nhắn, số tài khoản đã chuyển.", "Đã chuyển khoản: gọi ngân hàng yêu cầu tra soát càng sớm càng tốt.")),
  new("quayroi", "Bị quấy rối, đe dọa", "AnToan", "AnToanCaNhan", true, false, false, A(), A("CongAn"), C(Police), A("Family"),
   A("Đến nơi đông người, sáng đèn: cửa hàng, khách sạn, đồn công an.", "Không đối đầu; ghi lại đặc điểm người liên quan.")),
  new("lac", "Bị lạc, hết pin, trời tối", "AnToan", "AnToanCaNhan", false, false, false, A(), A("CaPhe", "LuuTru"), C(Rescue), A("Family"),
   A("Dừng ở nơi an toàn, đừng đi sâu vào chỗ vắng.", "Vào quán cà phê, cửa hàng xin sạc nhờ; gửi vị trí cho người đi cùng.")),
  new("thientai", "Bão lũ, sạt lở", "AnToan", "AnToanCaNhan", true, false, false, A(), A("LuuTru", "CuuHo"), C(Rescue), A("Family", "Delay"),
   A("Đến nơi trú an toàn theo hướng dẫn của chính quyền; tránh sông suối, sườn dốc.", "Hoãn các hoạt động ngoài trời, báo nhà cung cấp.")),

  new("lacnhom", "Người đi cùng bị lạc, mất liên lạc", "Nhom", "NhomDiCung", true, false, false, A(), A("CongAn"), C(Police), A("Family"),
   A("Gọi, nhắn người đó; hẹn một điểm dễ nhận ra (cổng, quán, khách sạn).", "Hỏi bảo vệ, quầy thông tin gần nơi gặp cuối.", "Trẻ em, người cao tuổi chưa liên lạc được: báo nhân viên tại chỗ và công an.")),
  new("omnhom", "Người đi cùng ốm, phải về sớm", "Nhom", "NhomDiCung", false, false, false, A(), A("BenhVien", "NhaThuoc"), C(Cap), A("Insurance", "Delay"),
   A("Quyết định ai ở cùng, ai đi tiếp; có thể tách nhóm trên trang chuyến đi.")),
 ];

 static readonly Dictionary<string, IncidentSituation> ByKey = All.ToDictionary(x => x.Key);
 public static IncidentSituation? Get(string? key) => key != null && ByKey.TryGetValue(key, out var s) ? s : null;

 /// <summary>Bieu tuong (sprite /images/icons.svg, net lucide) cua tung tinh huong: nhin la nhan ra, khong phai doc het nhan.</summary>
 public static string Icon(string key) => key switch
 {
  "matphong" => "l-bed-double", "phongkem" => "l-spray-can", "quanhetcho" => "l-utensils-crossed", "tourhuy" => "l-ticket-x", "xekhongden" => "l-bus",
  "dangtre" => "l-clock-alert", "xehong" => "l-wrench", "diemdong" => "l-door-closed", "thoitiet" => "l-cloud-rain-wind",
  "om" => "l-thermometer", "chanthuong" => "l-ambulance", "ngodoc" => "l-pill", "chich" => "l-bug", "duoinuoc" => "l-waves",
  "matvi" => "l-wallet", "matgiayto" => "l-id-card", "matdt" => "l-smartphone", "matdo" => "l-luggage", "hettien" => "l-banknote",
  "lua" => "l-shield-alert", "quayroi" => "l-siren", "lac" => "l-map-pin-off", "thientai" => "l-cloud-lightning",
  "lacnhom" => "l-user-search", "omnhom" => "l-heart-pulse", _ => "help"
 };
 public static string NearbyIcon(string kind) => kind switch
 {
  "LuuTru" or "NhaNghi" => "bed", "AnUong" => "food", "CaPhe" => "food", "BenhVien" or "PhongKham" or "CuuHo" => "l-hospital", "NhaThuoc" => "l-pill",
  "CongAn" => "shield", "Atm" or "DoiTien" => "l-banknote", "SimWifi" => "l-smartphone", "SuaXe" => "l-wrench", "BenXe" or "ThueXe" or "TramXang" => "car", _ => "pin"
 };

 /// <summary>Ten noi can tim, khop ma loai cua /api/lapkehoach/gan-day.</summary>
 public static string NearbyLabel(string kind) => kind switch
 {
  "LuuTru" => "Khách sạn", "NhaNghi" => "Nhà nghỉ", "AnUong" => "Quán ăn", "CaPhe" => "Cà phê", "Tour" => "Công ty du lịch", "HoatDong" => "Điểm tham quan", "ThueXe" => "Thuê xe",
  "BenXe" => "Bến xe", "SuaXe" => "Sửa xe", "TramXang" => "Trạm xăng", "TrungTamTM" => "Trung tâm thương mại", "NhaThuoc" => "Nhà thuốc", "PhongKham" => "Phòng khám",
  "BenhVien" => "Bệnh viện", "CuuHo" => "Cứu hộ", "CongAn" => "Công an", "Atm" => "ATM", "DoiTien" => "Đổi tiền", "SimWifi" => "Cửa hàng SIM", "SieuThi" => "Siêu thị", _ => kind
 };
 /// <summary>Tu khoa mo Google Maps khi ban do Goong khong tra ket qua.</summary>
 public static string NearbyQuery(string kind) => kind switch
 {
  "LuuTru" => "khách sạn", "NhaNghi" => "nhà nghỉ", "AnUong" => "quán ăn", "CaPhe" => "quán cà phê", "Tour" => "công ty du lịch", "HoatDong" => "điểm tham quan", "ThueXe" => "thuê xe",
  "BenXe" => "bến xe", "SuaXe" => "sửa xe", "TramXang" => "trạm xăng", "TrungTamTM" => "trung tâm thương mại", "NhaThuoc" => "nhà thuốc", "PhongKham" => "phòng khám",
  "BenhVien" => "bệnh viện", "CuuHo" => "cứu hộ", "CongAn" => "công an", "Atm" => "ATM", "DoiTien" => "đổi tiền", "SimWifi" => "cửa hàng sim", "SieuThi" => "siêu thị", _ => kind
 };
}
