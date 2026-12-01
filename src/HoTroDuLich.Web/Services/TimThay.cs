namespace HoTroDuLich.Web.Services;

/// <summary>Các hàm đọc trả null khi không có bản ghi (đặc tả 4.9); nơi gọi cần trang “không tìm thấy” thì dùng HoacLoi để báo 404 như trước.</summary>
public static class TimThay
{
    public static async Task<T> HoacLoi<T>(this Task<T?> viec, string thongBao, string? ma = null) where T : class => await viec ?? throw new BusinessException(thongBao, 404, ma ?? "NGHIEP_VU");
}
public static class TimThayGiaTri
{
    public static async Task<T> HoacLoi<T>(this Task<T?> viec, string thongBao, string? ma = null) where T : struct => await viec ?? throw new BusinessException(thongBao, 404, ma ?? "NGHIEP_VU");
}
