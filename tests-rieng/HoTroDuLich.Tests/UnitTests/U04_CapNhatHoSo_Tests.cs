using HoTroDuLich.Web.Services;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U04 - capNhat(hoSo), Hình 4.71 (UC10), bước 4.3.
/// Hàm trong code: NghiepVuService.ValidPassword(string value, string email). Mật khẩu hợp lệ khi TẤT CẢ đúng:
///   (1) dài 8..100 ký tự  (2) có chữ cái (kể cả chữ có dấu)  (3) có chữ số  (4) không chứa email (không phân biệt hoa thường)
/// Theo code: email rỗng -> Contains("") luôn đúng -> hàm luôn trả false.
/// Kỹ thuật: phân tích giá trị biên (29119-4 §5.2.3), kiểm điều kiện (29119-4 §5.3).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U04_CapNhatHoSo_Tests
{
    private readonly ITestOutputHelper _log;
    public U04_CapNhatHoSo_Tests(ITestOutputHelper log) => _log = log;

    private void Ghi(string maCa, string vao, string mongDoi, string thucTe)
    {
        _log.WriteLine("Dữ liệu vào  : " + vao);
        _log.WriteLine("Mong đợi     : " + mongDoi);
        _log.WriteLine("Thực tế      : " + thucTe);
        _log.WriteLine("So sánh      : " + (mongDoi == thucTe ? "KHỚP" : "KHÁC"));
        Assert.True(mongDoi == thucTe, $"[{maCa}] mong đợi {mongDoi}, thực tế {thucTe}");
    }

    private static string Mo(bool b) => b ? "hợp lệ" : "không hợp lệ";

    private void Kiem(string maCa, string vao, string matKhau, string email, bool expected)
    {
        // Act
        var actual = NghiepVuService.ValidPassword(matKhau, email);

        // Assert
        Ghi(maCa, vao, Mo(expected), Mo(actual));
    }

    [Fact(DisplayName = "U04-01 Hợp lệ: đủ chữ, số, độ dài vừa → hợp lệ")]
    public void U04_01() => Kiem("U04-01", "Mật khẩu: “Matkhau123”; Email: “an@x.com”", "Matkhau123", "an@x.com", true);

    [Fact(DisplayName = "U04-02 Biên: 7 ký tự (nhỏ nhất − 1) → không hợp lệ")]
    public void U04_02() => Kiem("U04-02", "Mật khẩu: “Abcde12”; Email: “an@x.com”", "Abcde12", "an@x.com", false);

    [Fact(DisplayName = "U04-03 Biên: 8 ký tự (nhỏ nhất) → hợp lệ")]
    public void U04_03() => Kiem("U04-03", "Mật khẩu: “Abcdef12”; Email: “an@x.com”", "Abcdef12", "an@x.com", true);

    [Fact(DisplayName = "U04-04 Chỉ có số (thiếu chữ) → không hợp lệ")]
    public void U04_04() => Kiem("U04-04", "Mật khẩu: “12345678”; Email: “an@x.com”", "12345678", "an@x.com", false);

    [Fact(DisplayName = "U04-05 Chỉ có chữ (thiếu số) → không hợp lệ")]
    public void U04_05() => Kiem("U04-05", "Mật khẩu: “abcdefgh”; Email: “an@x.com”", "abcdefgh", "an@x.com", false);

    [Fact(DisplayName = "U04-06 Chứa nguyên email → không hợp lệ")]
    public void U04_06() => Kiem("U04-06", "Mật khẩu: “an@x.com1”; Email: “an@x.com”", "an@x.com1", "an@x.com", false);

    [Fact(DisplayName = "U04-07 Chứa email nhưng khác hoa/thường → không hợp lệ")]
    public void U04_07() => Kiem("U04-07", "Mật khẩu: “AN@X.COM1”; Email: “an@x.com”", "AN@X.COM1", "an@x.com", false);

    [Fact(DisplayName = "U04-08 Email rỗng: luôn không hợp lệ (theo code) → không hợp lệ")]
    public void U04_08() => Kiem("U04-08", "Mật khẩu: “Abcdef12”; Email: (rỗng)", "Abcdef12", "", false);

    [Fact(DisplayName = "U04-09 Mật khẩu rỗng → không hợp lệ")]
    public void U04_09() => Kiem("U04-09", "Mật khẩu: (rỗng); Email: “an@x.com”", "", "an@x.com", false);

    [Fact(DisplayName = "U04-10 Có khoảng trắng vẫn hợp lệ → hợp lệ")]
    public void U04_10() => Kiem("U04-10", "Mật khẩu: “Abc def12”; Email: “an@x.com”", "Abc def12", "an@x.com", true);

    [Fact(DisplayName = "U04-11 Có ký tự đặc biệt vẫn hợp lệ → hợp lệ")]
    public void U04_11() => Kiem("U04-11", "Mật khẩu: “Abc!ef12”; Email: “an@x.com”", "Abc!ef12", "an@x.com", true);

    [Fact(DisplayName = "U04-12 Chữ có dấu tính là chữ cái → hợp lệ")]
    public void U04_12() => Kiem("U04-12", "Mật khẩu: “Mậtkhẩu123”; Email: “an@x.com”", "Mậtkhẩu123", "an@x.com", true);

    [Fact(DisplayName = "U04-13 Biên: 100 ký tự (lớn nhất) → hợp lệ")]
    public void U04_13() => Kiem("U04-13", "Mật khẩu hợp lệ về chữ và số, dài 100 ký tự; Email: an@x.com", new string('a', 100 - 1) + "1", "an@x.com", true);

    [Fact(DisplayName = "U04-14 Biên: 101 ký tự (lớn nhất + 1) → không hợp lệ")]
    public void U04_14() => Kiem("U04-14", "Mật khẩu hợp lệ về chữ và số, dài 101 ký tự; Email: an@x.com", new string('a', 101 - 1) + "1", "an@x.com", false);
}
