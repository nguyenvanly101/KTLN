using System.Globalization;
using HoTroDuLich.Web.Services;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U07 - taoHoatDong(maKeHoach, hoatDong), Hình 4.53 (UC05), bước 5.6 - phần đổi nhãn buổi sang giờ bắt đầu.
/// Hàm trong code: QuickEntry.SlotTime(string? slot)
/// Quy tắc: cắt khoảng trắng, đổi chữ thường, rồi sáng -> 08:00, trưa -> 12:00, chiều -> 15:00, tối -> 19:00 (có dấu hoặc không dấu);
/// nhãn khác, rỗng, null -> null.
/// Kỹ thuật: kiểm điều kiện (29119-4 §5.3), phân vùng tương đương (§5.2.1).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U07_TaoHoatDong_Tests
{
    private readonly ITestOutputHelper _log;
    public U07_TaoHoatDong_Tests(ITestOutputHelper log) => _log = log;

    private void Ghi(string maCa, string vao, string mongDoi, string thucTe, string? ghiChu = null)
    {
        _log.WriteLine("Dữ liệu vào  : " + vao);
        _log.WriteLine("Mong đợi     : " + mongDoi);
        _log.WriteLine("Thực tế      : " + thucTe);
        _log.WriteLine("So sánh      : " + (mongDoi == thucTe ? "KHỚP" : "KHÁC"));
        if (ghiChu != null) _log.WriteLine("Ghi chú      : " + ghiChu);
        Assert.True(mongDoi == thucTe, $"[{maCa}] mong đợi {mongDoi}, thực tế {thucTe}");
    }

    private static string Mo(string? s) => s == null ? "không nhận diện được (null)" : "giờ bắt đầu " + s;

    private void Kiem(string maCa, string vao, string? nhan, string? expected, string? ghiChu = null)
    {
        // Act
        var actual = QuickEntry.SlotTime(nhan)?.ToString("HH:mm", CultureInfo.InvariantCulture);

        // Assert
        Ghi(maCa, vao, Mo(expected), Mo(actual), ghiChu);
    }

    [Fact(DisplayName = "U07-01 Sáng (có dấu) → giờ bắt đầu 08:00")]
    public void U07_01() => Kiem("U07-01", "Nhãn buổi: “sáng”", "sáng", "08:00");

    [Fact(DisplayName = "U07-02 Sáng (không dấu) → giờ bắt đầu 08:00")]
    public void U07_02() => Kiem("U07-02", "Nhãn buổi: “sang”", "sang", "08:00");

    [Fact(DisplayName = "U07-03 Trưa (có dấu) → giờ bắt đầu 12:00")]
    public void U07_03() => Kiem("U07-03", "Nhãn buổi: “trưa”", "trưa", "12:00");

    [Fact(DisplayName = "U07-04 Trưa (không dấu) → giờ bắt đầu 12:00")]
    public void U07_04() => Kiem("U07-04", "Nhãn buổi: “trua”", "trua", "12:00");

    [Fact(DisplayName = "U07-05 Chiều (có dấu) → giờ bắt đầu 15:00")]
    public void U07_05() => Kiem("U07-05", "Nhãn buổi: “chiều”", "chiều", "15:00");

    [Fact(DisplayName = "U07-06 Chiều (không dấu) → giờ bắt đầu 15:00")]
    public void U07_06() => Kiem("U07-06", "Nhãn buổi: “chieu”", "chieu", "15:00");

    [Fact(DisplayName = "U07-07 Tối (có dấu) → giờ bắt đầu 19:00")]
    public void U07_07() => Kiem("U07-07", "Nhãn buổi: “tối”", "tối", "19:00");

    [Fact(DisplayName = "U07-08 Tối (không dấu) → giờ bắt đầu 19:00")]
    public void U07_08() => Kiem("U07-08", "Nhãn buổi: “toi”", "toi", "19:00");

    [Fact(DisplayName = "U07-09 Viết hoa toàn bộ → giờ bắt đầu 08:00")]
    public void U07_09() => Kiem("U07-09", "Nhãn buổi: “SÁNG”", "SÁNG", "08:00");

    [Fact(DisplayName = "U07-10 Viết hoa chữ đầu → giờ bắt đầu 15:00")]
    public void U07_10() => Kiem("U07-10", "Nhãn buổi: “Chiều”", "Chiều", "15:00");

    [Fact(DisplayName = "U07-11 Khoảng trắng hai đầu → giờ bắt đầu 19:00")]
    public void U07_11() => Kiem("U07-11", "Nhãn buổi: “ tối ”", " tối ", "19:00");

    [Fact(DisplayName = "U07-12 Nhãn lạ ('đêm') → không nhận diện được (null)")]
    public void U07_12() => Kiem("U07-12", "Nhãn buổi: “đêm”", "đêm", null);

    [Fact(DisplayName = "U07-13 Chuỗi rỗng → không nhận diện được (null)")]
    public void U07_13() => Kiem("U07-13", "Nhãn buổi: (rỗng)", "", null);

    [Fact(DisplayName = "U07-14 Chỉ có khoảng trắng → không nhận diện được (null)")]
    public void U07_14() => Kiem("U07-14", "Nhãn buổi: (chỉ có khoảng trắng)", "   ", null);

    [Fact(DisplayName = "U07-15 Giá trị null → không nhận diện được (null)")]
    public void U07_15() => Kiem("U07-15", "Nhãn buổi: (không có)", null, null);
}
