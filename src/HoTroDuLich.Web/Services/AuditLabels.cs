using System.Text.RegularExpressions;

namespace HoTroDuLich.Web.Services;

/// <summary>Tên dễ đọc cho nhật ký hoạt động: loại sự kiện, đối tượng, trạng thái và nhóm lọc.</summary>
public static partial class AuditLabels
{
    public const string Actions = "thao-tac", Logins = "dang-nhap", Security = "an-ninh", All = "tat-ca";
    public static readonly (string Key, string Label)[] Groups =
        [(Actions, "Thao tác & quyết định"), (Logins, "Đăng nhập"), (Security, "An ninh & lỗi"), (All, "Tất cả")];

    public static readonly string[] LoginEvents = ["DangNhapThanhCong", "DangNhapThatBai", "DangXuat", "DangKyTaiKhoan", "DoiMatKhau"];
    public static readonly string[] SecurityEvents = ["TuChoiQuyen", "VuotGioiHanTanSuat", "AntiforgeryKhongHopLe", "LoiHeThong"];

    public static string Normalize(string? group) => Groups.Any(g => g.Key == group) ? group! : Actions;

    static readonly Dictionary<string, string> Events = new()
    {
        ["AnDiaDiemDaNhan"] = "Ẩn địa điểm đã nhận", ["AnNoiDung"] = "Ẩn nội dung", ["AnTinNhanNhom"] = "Ẩn tin nhắn nhóm",
        ["AntiforgeryKhongHopLe"] = "Biểu mẫu hết hạn hoặc không hợp lệ", ["BaoCaoDongHanh"] = "Báo cáo người đồng hành",
        ["BoDaTraChiaTien"] = "Bỏ đánh dấu đã trả (chia tiền)", ["BoLichPhucVu"] = "Bỏ lịch phục vụ", ["BoPhieuNhom"] = "Bỏ phiếu trong nhóm",
        ["CapNhatLichPhucVu"] = "Cập nhật lịch phục vụ", ["CapNhatMocDiaDiem"] = "Cập nhật mốc địa điểm", ["CapNhatNhanhCoSo"] = "Cập nhật nhanh cơ sở",
        ["CapNhatTraCuu"] = "Cập nhật thông tin tra cứu", ["ChanDongHanh"] = "Chặn người đồng hành", ["ChotBinhChonNhom"] = "Chốt bình chọn nhóm",
        ["DangKyTaiKhoan"] = "Đăng ký tài khoản", ["DangNhapThanhCong"] = "Đăng nhập", ["DangNhapThatBai"] = "Đăng nhập không thành công",
        ["DangXuat"] = "Đăng xuất", ["DeNghiHoanTraNhom"] = "Đề nghị hoàn trả trong nhóm", ["DeXuatDieuKien"] = "Đề xuất điều kiện khác",
        ["DiemHenNhom"] = "Điểm hẹn nhóm", ["DoiChieuKetQua"] = "Đối chiếu kết quả dịch vụ", ["DoiMatKhau"] = "Đổi mật khẩu",
        ["DoiQuyenHoatDong"] = "Đổi quyền hoạt động nhà cung cấp", ["DuyetCoSo"] = "Xét duyệt cơ sở", ["DuyetDichVu"] = "Xét duyệt dịch vụ",
        ["GanDichVuVaoCoSo"] = "Gắn dịch vụ vào cơ sở", ["GanYeuCauVaoChuyenDi"] = "Gắn yêu cầu vào chuyến đi", ["GhiChiNhom"] = "Ghi khoản chi nhóm",
        ["GhiDaTraChiaTien"] = "Đánh dấu đã trả (chia tiền)", ["GoDichVu"] = "Gỡ dịch vụ", ["GuiBoSungTraCuu"] = "Gửi bổ sung thông tin tra cứu",
        ["GuiCoSo"] = "Gửi cơ sở chờ duyệt", ["GuiDanhGiaDichVu"] = "Gửi đánh giá dịch vụ", ["HienThiCoSo"] = "Đổi hiển thị cơ sở",
        ["HoSoDongHanh"] = "Hồ sơ đồng hành", ["HoiThongTin"] = "Hỏi thông tin", ["HuyKhoanChiNhom"] = "Hủy khoản chi nhóm",
        ["HuyKhoiHanh"] = "Hủy khởi hành", ["HuyLichChungNhom"] = "Hủy lịch chung nhóm", ["KetLuanKhieuNaiKetQua"] = "Kết luận khiếu nại kết quả",
        ["KetThucChuyen"] = "Kết thúc chuyến", ["KhieuNaiKetQua"] = "Khiếu nại kết quả dịch vụ", ["KhoaTaiKhoan"] = "Khóa tài khoản",
        ["MoKhoaTaiKhoan"] = "Mở khóa tài khoản", ["KhoanChiNhom"] = "Khoản chi nhóm", ["KhoiHanh"] = "Khởi hành",
        ["KhoiPhucNhomDongHanh"] = "Khôi phục nhóm đồng hành", ["KiemDuyetDanhGia"] = "Kiểm duyệt đánh giá", ["KiemDuyetKinhNghiem"] = "Kiểm duyệt kinh nghiệm",
        ["LichChungNhom"] = "Lịch chung nhóm", ["LoiHeThong"] = "Lỗi hệ thống", ["LuuNhapCoSo"] = "Lưu nháp cơ sở", ["LuuNhomDongHanh"] = "Lưu nhóm đồng hành",
        ["MoLaiChuyen"] = "Mở lại chuyến", ["MoiVaoNhom"] = "Mời vào nhóm", ["NgungCongBoDoBaoCao"] = "Ngừng công bố do báo cáo",
        ["NgungTaiKhoan"] = "Ngừng sử dụng tài khoản", ["PhanHoiDanhGia"] = "Phản hồi đánh giá", ["PhanHoiDatDichVu"] = "Phản hồi yêu cầu đặt",
        ["PhanHoiHoanTraNhom"] = "Phản hồi hoàn trả trong nhóm", ["TaoBinhChonNhom"] = "Tạo bình chọn nhóm", ["TaoChiaSeChuyenDi"] = "Tạo liên kết chia sẻ chuyến đi",
        ["ThanhVienNhom"] = "Thành viên nhóm", ["ThuHoiChiaSeChuyenDi"] = "Thu hồi liên kết chia sẻ chuyến đi", ["TienDoHoatDong"] = "Tiến độ hoạt động",
        ["TinNhanNhom"] = "Tin nhắn nhóm", ["TrangThaiNhom"] = "Trạng thái nhóm", ["TrangThaiViecNhom"] = "Trạng thái việc nhóm",
        ["TuChoiQuyen"] = "Truy cập bị từ chối", ["ViecChungNhom"] = "Việc chung nhóm", ["VuotGioiHanTanSuat"] = "Gửi yêu cầu quá nhanh",
        ["XacMinhNhaCungCap"] = "Xác minh nhà cung cấp", ["XacMinhQuaCoSo"] = "Xác minh qua cơ sở", ["XinVaoNhom"] = "Xin vào nhóm",
        ["XoaChiNhom"] = "Xóa khoản chi nhóm", ["XoaDichVu"] = "Xóa dịch vụ", ["XoaLoaiDichVu"] = "Xóa loại dịch vụ",
        ["BoQuaBaoCao"] = "Bỏ qua báo cáo", ["SuaLoaiDichVu"] = "Sửa loại dịch vụ", ["TaoLoaiDichVu"] = "Tạo loại dịch vụ",
        ["NhacDenHanDinhChi"] = "Nhắc đến hạn xem xét đình chỉ",
        ["XuLyBaoCaoDichVu"] = "Xử lý báo cáo dịch vụ", ["XuLyBaoCaoDongHanh"] = "Xử lý báo cáo đồng hành", ["XuLyHoiDap"] = "Xử lý hỏi đáp",
        ["XuLyPhanAnhTraCuu"] = "Xử lý phản ánh tra cứu",
    };

    static readonly Dictionary<string, string> Targets = new()
    {
        ["TaiKhoan"] = "Tài khoản", ["YeuCauDatDichVu"] = "Yêu cầu đặt", ["HTTP"] = "Truy cập", ["LichPhucVuDichVu"] = "Lịch phục vụ",
        ["DiscoveryQuestion"] = "Câu hỏi tra cứu", ["DiscoveryEntry"] = "Thông tin tra cứu", ["DanhGiaDichVu"] = "Đánh giá",
        ["DichVuDuLich"] = "Dịch vụ", ["BanCapNhatCoSo"] = "Bản cập nhật cơ sở", ["BaoCaoBaiViet"] = "Báo cáo bài viết", ["CoSoDichVu"] = "Cơ sở",
        ["ChiaSeChuyenDi"] = "Chia sẻ chuyến đi", ["HoatDongLichTrinh"] = "Hoạt động lịch trình", ["KhoanTraChiaTien"] = "Khoản trả chia tiền", ["NhomDongHanh"] = "Nhóm đồng hành", ["BanCapNhatDichVu"] = "Phiên bản dịch vụ", ["NhaCungCapDichVu"] = "Nhà cung cấp",
        ["HoSoXacMinhNhaCungCap"] = "Hồ sơ xác minh", ["KeHoachChuyenDi"] = "Chuyến đi", ["CoSo"] = "Cơ sở", ["BranchRevision"] = "Phiên bản cơ sở",
        ["Branch"] = "Cơ sở", ["LoaiDichVu"] = "Loại dịch vụ", ["BaoCaoDichVu"] = "Báo cáo dịch vụ",
    };

    static readonly Dictionary<string, string> States = new()
    {
        ["ThanhCong"] = "Thành công", ["ThatBai"] = "Không thành công", ["BiChan"] = "Bị chặn", ["TuChoi"] = "Từ chối",
        ["Open"] = "Chờ xử lý", ["TamNgung"] = "Tạm ngừng", ["Done"] = "Đã xử lý", ["Pending"] = "Chờ duyệt", ["Hidden"] = "Đã ẩn", ["Published"] = "Đã công bố", ["Draft"] = "Bản nháp",
    };

    /// <summary>Mã sự kiện có tên chứa từ khóa (để tìm theo tên sự kiện).</summary>
    public static List<string> Matching(string q) => Events.Where(e => e.Value.Contains(q, StringComparison.OrdinalIgnoreCase)).Select(e => e.Key).ToList();

    public static string Event(string code) => Events.TryGetValue(code, out var v) ? v : Words(code);
    public static string Target(string? code) => code == null ? "" : Targets.TryGetValue(code, out var v) ? v : Words(code);

    /// <summary>Trạng thái ngắn đọc được; ảnh chụp dạng JSON được rút gọn (xem đầy đủ khi rê chuột).</summary>
    public static string State(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "—";
        s = s.Trim();
        // Ảnh chụp JSON (có thể đã bị cắt ngắn khi lưu) chỉ hiện "Chi tiết"; nội dung đầy đủ xem khi rê chuột.
        if (s[0] is '{' or '[' || s.Contains("\":")) return "Chi tiết";
        if (s.Contains(' ')) return string.Join(' ', s.Split(' ').Select(Word));
        return Word(s);
    }

    static string Word(string s)
    {
        if (States.TryGetValue(s, out var v)) return v;
        var result = ServiceReportService.Results.FirstOrDefault(x => x.Key == s).Label;
        return result ?? Labels.Status(s);
    }

    static string Words(string code)
    {
        var w = SplitWords().Replace(code, " $1").Trim();
        return w.Length == 0 ? code : char.ToUpper(w[0]) + w[1..].ToLowerInvariant();
    }

    [GeneratedRegex("(?<=[a-z0-9])([A-Z])")]
    private static partial Regex SplitWords();
}
