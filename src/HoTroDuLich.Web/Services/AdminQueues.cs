using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

/// <summary>Một hàng việc của quản trị viên: số việc đang chờ, việc chờ lâu nhất và nơi xử lý.</summary>
public sealed record AdminQueue(string Key, string Group, string Title, string Hint, int Count, DateTime? Oldest, string Href, string Icon);

/// <summary>Số liệu tổng quan cho trang chủ quản trị.</summary>
public sealed record AdminStats(int Travelers, int NewTravelers7d, int ProvidersActive, int ProvidersSuspended, int ProvidersRevoked,
    int ServicesPublished, int Requests7d, int RequestsWaiting, int IncidentsOpen);

/// <summary>
/// Hàng việc của quản trị viên, dùng chung cho menu bên trái (số đếm) và trang Tổng quan.
/// Tính một lần cho mỗi lượt truy cập (dịch vụ dạng scoped).
/// </summary>
public sealed class AdminQueueService(AppDbContext db, IncidentCaseService incidents)
{
    public const string Review = "duyet", Reports = "bao-cao", Manage = "quan-ly";
    List<AdminQueue>? cache;

    public async Task<List<AdminQueue>> All()
    {
        if (cache != null) return cache;
        var list = new List<AdminQueue>();
        async Task Add(string key, string group, string title, string hint, IQueryable<DateTime> times, string href, string icon)
        {
            var count = await times.CountAsync();
            list.Add(new(key, group, title, hint, count, count == 0 ? null : await times.MinAsync(), href, icon));
        }

        await Add("dich-vu", Review, "Dịch vụ chờ duyệt", "So sánh phiên bản, duyệt hoặc yêu cầu sửa",
            db.BanCapNhatDichVu.Where(x => x.TrangThaiDuyet == TrangThaiDuyet.ChoDuyet).Select(x => x.ThoiDiemGui), "/Admin/ServiceReviews", "ticket");
        await Add("co-so", Review, "Cơ sở chờ duyệt", "Kiểm tra địa chỉ, vị trí và quyền quản lý",
            db.Set<BanCapNhatCoSo>().Where(x => x.Status == "Pending").Select(x => x.SubmittedAt), "/quan-tri/co-so", "pin");
        await Add("xac-minh", Review, "Hồ sơ chờ xác minh", "Đối chiếu giấy tờ của nhà cung cấp",
            db.HoSoXacMinhNhaCungCap.Where(x => x.TrangThaiXuLy == TrangThaiHoSoXacMinh.ChoXacMinh).Select(x => x.ThoiDiemNop), "/Admin/Verifications", "l-id-card");
        await Add("tra-cuu", Review, "Góp ý thông tin tra cứu", "Khách báo sai hoặc chia sẻ trải nghiệm",
            db.Set<DiscoveryReport>().Where(x => x.Status == "Pending").Select(x => x.CreatedAt)
                .Concat(db.Set<DiscoveryExperience>().Where(x => x.Status == "Pending").Select(x => x.CreatedAt)), "/Discovery/Manage?tab=reports", "compass");

        await Add("bao-cao-dich-vu", Reports, "Báo cáo dịch vụ", "Lừa đảo, sai sự thật, không an toàn",
            db.Set<BaoCaoDichVu>().Where(x => x.TrangThai == "ChoXuLy").Select(x => x.ThoiDiemGui), "/quan-tri/bao-cao-dich-vu", "l-shield-alert");
        await Add("bao-cao-bai-viet", Reports, "Báo cáo bài viết", "Bài viết, bình luận bị báo cáo",
            db.Set<BaoCaoBaiViet>().Where(x => x.Status == "Open").Select(x => x.CreatedAt), "/quan-tri/bao-cao-bai-viet", "l-message-square");
        await Add("bao-cao-tin-nhan", Reports, "Báo cáo tin nhắn", "Tin nhắn, cuộc trò chuyện bị báo cáo",
            db.Set<BaoCaoChat>().Where(x => x.Status == "Open").Select(x => x.CreatedAt), "/quan-tri/bao-cao-chat", "chat");
        await Add("khieu-nai", Reports, "Khiếu nại kết quả", "Khách không đồng ý kết quả cơ sở ghi",
            db.YeuCauDatDichVu.Where(x => x.KhieuNaiKetQua != null && x.KetLuanQuanTri == null).Select(x => x.ThoiDiemKhieuNai ?? x.ThoiDiemGui), "/quan-tri/khieu-nai-ket-qua", "l-triangle-alert");
        var incidentCount = await incidents.AdminOpenCount();
        list.Add(new("su-co", Reports, "Sự cố trong chuyến", "Tranh chấp, quá hạn, khách nhờ xem xét", incidentCount, null, "/quan-tri/su-co", "l-siren"));

        await Add("giai-trinh", Manage, "Giải trình của nhà cung cấp", "Xem xét trước khi khôi phục hoặc thu hồi",
            db.GiaiTrinhNhaCungCap.Where(x => x.TrangThai == TrangThaiGiaiTrinh.ChoXemXet).Select(x => x.ThoiDiemGui), "/Admin/Providers?status=CanXemXet", "shield");
        return cache = list;
    }

    public async Task<int> Count(string key) => (await All()).FirstOrDefault(q => q.Key == key)?.Count ?? 0;
    public async Task<int> Total() => (await All()).Sum(q => q.Count);

    public async Task<AdminStats> Stats(DateTime nowUtc)
    {
        var week = nowUtc.AddDays(-7);
        var travelers = db.TaiKhoan.Where(a => a.VaiTro == VaiTro.KHACH_DU_LICH);
        var providers = db.NhaCungCapDichVu.Where(p => p.TrangThaiXacMinh == TrangThaiXacMinh.DaXacMinh || p.TrangThaiXacMinh == TrangThaiXacMinh.DaThuHoi);
        return new(
            await travelers.CountAsync(a => a.TrangThai == TrangThaiTaiKhoan.HoatDong),
            await travelers.CountAsync(a => a.ThoiDiemTao >= week),
            await providers.CountAsync(p => p.TrangThaiQuyenHoatDong == TrangThaiQuyenHoatDong.DangHoatDong),
            await providers.CountAsync(p => p.TrangThaiQuyenHoatDong == TrangThaiQuyenHoatDong.TamDinhChi),
            await providers.CountAsync(p => p.TrangThaiQuyenHoatDong == TrangThaiQuyenHoatDong.DaThuHoi || p.TrangThaiXacMinh == TrangThaiXacMinh.DaThuHoi),
            await db.DichVuDuLich.CountAsync(s => s.TrangThaiCongBo == TrangThaiCongBo.DaDuyet),
            await db.YeuCauDatDichVu.CountAsync(y => y.ThoiDiemGui >= week),
            await db.YeuCauDatDichVu.CountAsync(y => y.TrangThai == TrangThaiYeuCau.ChoPhanHoi || y.TrangThai == TrangThaiYeuCau.DeXuatKhac),
            await incidents.AdminOpenCount());
    }

    /// <summary>"chờ 3 ngày", "chờ 5 giờ"… cho việc chờ lâu nhất.</summary>
    public static string Waiting(DateTime? oldestUtc, DateTime nowUtc)
    {
        if (oldestUtc == null) return "";
        var span = nowUtc - oldestUtc.Value;
        if (span.TotalMinutes < 60) return "mới gửi";
        if (span.TotalHours < 24) return $"chờ lâu nhất {(int)span.TotalHours} giờ";
        return $"chờ lâu nhất {(int)span.TotalDays} ngày";
    }
}
