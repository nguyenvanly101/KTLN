using System.Globalization;
using HoTroDuLich.Web.Services;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U03 - capNhatSoDienThoai(soDienThoai), Hình 4.71 (UC10), bước 4.4.
/// Hàm trong code: NghiepVuService.NormalizePhone(string? value)
/// Quy tắc: null/rỗng/khoảng trắng -> null; bỏ khoảng trắng, dấu '-' và dấu '.'; bắt đầu "+84" hoặc "0084" thì đổi thành số 0.
/// Hàm KHÔNG kiểm đầu số, độ dài, ký tự chữ: chuỗi khác giữ nguyên.
/// Kỹ thuật: phân vùng tương đương (29119-4 §5.2.1).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U03_CapNhatSoDienThoai_Tests
{
    private readonly ITestOutputHelper _log;
    public U03_CapNhatSoDienThoai_Tests(ITestOutputHelper log) => _log = log;

    private void Ghi(string maCa, string vao, string mongDoi, string thucTe, string? ghiChu = null)
    {
        _log.WriteLine("Dữ liệu vào  : " + vao);
        _log.WriteLine("Mong đợi     : " + mongDoi);
        _log.WriteLine("Thực tế      : " + thucTe);
        _log.WriteLine("So sánh      : " + (mongDoi == thucTe ? "KHỚP" : "KHÁC"));
        if (ghiChu != null) _log.WriteLine("Ghi chú      : " + ghiChu);
        Assert.True(mongDoi == thucTe, $"[{maCa}] mong đợi {mongDoi}, thực tế {thucTe}");
    }

    private static string Mo(string? s) => "trả về " + (s == null ? "null" : "“" + s + "”");

    private void Kiem(string maCa, string vao, string? dauVao, string? expected, string? ghiChu = null)
    {
        // Act
        var actual = NghiepVuService.NormalizePhone(dauVao);

        // Assert
        Ghi(maCa, vao, Mo(expected), Mo(actual), ghiChu);
    }

    [Fact(DisplayName = "U03-01 Số đã chuẩn, giữ nguyên → trả về “0912345678”")]
    public void U03_01() => Kiem("U03-01", "Số điện thoại nhập: “0912345678”", "0912345678", "0912345678");

    [Fact(DisplayName = "U03-02 Tiền tố +84 đổi thành 0 → trả về “0912345678”")]
    public void U03_02() => Kiem("U03-02", "Số điện thoại nhập: “+84912345678”", "+84912345678", "0912345678");

    [Fact(DisplayName = "U03-03 Tiền tố 0084 đổi thành 0 → trả về “0912345678”")]
    public void U03_03() => Kiem("U03-03", "Số điện thoại nhập: “0084912345678”", "0084912345678", "0912345678");

    [Fact(DisplayName = "U03-04 Bắt đầu bằng 84 không có dấu '+': không xử lý → trả về “84912345678”")]
    public void U03_04() => Kiem("U03-04", "Số điện thoại nhập: “84912345678”", "84912345678", "84912345678");

    [Fact(DisplayName = "U03-05 Chỉ có tiền tố +84 → trả về “0”")]
    public void U03_05() => Kiem("U03-05", "Số điện thoại nhập: “+84”", "+84", "0");

    [Fact(DisplayName = "U03-06 Có khoảng trắng giữa các số → trả về “0912345678”")]
    public void U03_06() => Kiem("U03-06", "Số điện thoại nhập: “091 234 5678”", "091 234 5678", "0912345678");

    [Fact(DisplayName = "U03-07 Có dấu gạch ngang → trả về “0912345678”")]
    public void U03_07() => Kiem("U03-07", "Số điện thoại nhập: “091-234-5678”", "091-234-5678", "0912345678");

    [Fact(DisplayName = "U03-08 Có dấu chấm → trả về “0912345678”")]
    public void U03_08() => Kiem("U03-08", "Số điện thoại nhập: “091.234.5678”", "091.234.5678", "0912345678");

    [Fact(DisplayName = "U03-09 Khoảng trắng đầu và cuối → trả về “0912345678”")]
    public void U03_09() => Kiem("U03-09", "Số điện thoại nhập: “ 0912345678 ”", " 0912345678 ", "0912345678");

    [Fact(DisplayName = "U03-10 Tiền tố +84 kèm nhiều loại dấu phân cách → trả về “0912345678”")]
    public void U03_10() => Kiem("U03-10", "Số điện thoại nhập: “+84 91-234.5678”", "+84 91-234.5678", "0912345678");

    [Fact(DisplayName = "U03-11 Giá trị null → trả về null (không có số)")]
    public void U03_11() => Kiem("U03-11", "Số điện thoại nhập: (không có)", null, null);

    [Fact(DisplayName = "U03-12 Chuỗi rỗng → trả về null (không có số)")]
    public void U03_12() => Kiem("U03-12", "Số điện thoại nhập: (rỗng)", "", null);

    [Fact(DisplayName = "U03-13 Chỉ có khoảng trắng → trả về null (không có số)")]
    public void U03_13() => Kiem("U03-13", "Số điện thoại nhập: (chỉ có khoảng trắng)", "   ", null);

    [Fact(DisplayName = "U03-14 Có chữ cái: không kiểm tra, giữ nguyên → trả về “abc”")]
    public void U03_14() => Kiem("U03-14", "Số điện thoại nhập: “abc”", "abc", "abc");

    [Fact(DisplayName = "U03-15 Đầu số 011: không kiểm tra, giữ nguyên → trả về “0112345678”")]
    public void U03_15() => Kiem("U03-15", "Số điện thoại nhập: “0112345678”", "0112345678", "0112345678");
}
