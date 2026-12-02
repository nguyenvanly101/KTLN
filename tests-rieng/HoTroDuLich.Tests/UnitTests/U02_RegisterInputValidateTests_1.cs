using System.ComponentModel.DataAnnotations;
using HoTroDuLich.Web.Models;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U02 - kiemTraHopLe(hoSo) khi đăng ký, Hình 4.71 (UC10), bước 4.2.
/// Hàm trong code: RegisterInput.Validate (Models/Inputs.cs). Hai quy tắc trong hàm:
///   (1) Mật khẩu thiếu chữ, thiếu số hoặc chứa Email (không phân biệt hoa thường, chỉ xét khi Email không rỗng) -> lỗi ở Password
///   (2) Role == "NHA_CUNG_CAP" và Phone rỗng/khoảng trắng -> lỗi ở Phone
/// Các ràng buộc [Required], [MinLength], [Compare], [RegularExpression] là thuộc tính, được kiểm ở U11.
/// Kỹ thuật: phân vùng tương đương (29119-4 §5.2.1), kiểm điều kiện (29119-4 §5.3).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U02_RegisterInputValidateTests
{
    private readonly ITestOutputHelper _log;
    public U02_RegisterInputValidateTests(ITestOutputHelper log) => _log = log;

    private void Ghi(string maCa, string vao, string mongDoi, string thucTe, string? ghiChu = null)
    {
        _log.WriteLine("Dữ liệu vào  : " + vao);
        _log.WriteLine("Mong đợi     : " + mongDoi);
        _log.WriteLine("Thực tế      : " + thucTe);
        _log.WriteLine("So sánh      : " + (mongDoi == thucTe ? "KHỚP" : "KHÁC"));
        if (ghiChu != null) _log.WriteLine("Ghi chú      : " + ghiChu);
        Assert.True(mongDoi == thucTe, $"[{maCa}] mong đợi {mongDoi}, thực tế {thucTe}");
    }

    private const string Khach = "KHACH_DU_LICH";
    private const string NhaCungCap = "NHA_CUNG_CAP";
    private static string Mo(string f) => f == "" ? "không có lỗi" : "báo lỗi ở " + f;

    private void Kiem(string maCa, string vao, string email, string password, string role, string? phone, string expectedFields, string? ghiChu = null)
    {
        // Arrange
        var input = new RegisterInput { Email = email, Password = password, Role = role, Phone = phone };

        // Act
        var errors = input.Validate(new ValidationContext(input)).ToList();

        // Assert
        var actual = string.Join(",", errors.SelectMany(e => e.MemberNames));
        Ghi(maCa, vao, Mo(expectedFields), Mo(actual), ghiChu);
    }

    [Fact(DisplayName = "U02-01 Hợp lệ: mật khẩu có chữ, có số, không chứa email → không báo lỗi")]
    public void U02_01() => Kiem("U02-01", "Email: “an@x.com”; Mật khẩu: “Abc12345”; Vai trò: Khách du lịch; SĐT: (không có)", "an@x.com", "Abc12345", Khach, null, "");

    [Fact(DisplayName = "U02-02 Mật khẩu chỉ có số (thiếu chữ) → báo lỗi ở trường: Mật khẩu (Password)")]
    public void U02_02() => Kiem("U02-02", "Email: “an@x.com”; Mật khẩu: “12345678”; Vai trò: Khách du lịch; SĐT: (không có)", "an@x.com", "12345678", Khach, null, "Password");

    [Fact(DisplayName = "U02-03 Mật khẩu chỉ có chữ (thiếu số) → báo lỗi ở trường: Mật khẩu (Password)")]
    public void U02_03() => Kiem("U02-03", "Email: “an@x.com”; Mật khẩu: “Abcdefgh”; Vai trò: Khách du lịch; SĐT: (không có)", "an@x.com", "Abcdefgh", Khach, null, "Password");

    [Fact(DisplayName = "U02-04 Mật khẩu để trống → báo lỗi ở trường: Mật khẩu (Password)")]
    public void U02_04() => Kiem("U02-04", "Email: “an@x.com”; Mật khẩu: (rỗng); Vai trò: Khách du lịch; SĐT: (không có)", "an@x.com", "", Khach, null, "Password");

    [Fact(DisplayName = "U02-05 Mật khẩu chứa nguyên email → báo lỗi ở trường: Mật khẩu (Password)")]
    public void U02_05() => Kiem("U02-05", "Email: “an@x.com”; Mật khẩu: “an@x.com1”; Vai trò: Khách du lịch; SĐT: (không có)", "an@x.com", "an@x.com1", Khach, null, "Password");

    [Fact(DisplayName = "U02-06 Mật khẩu chứa email nhưng khác hoa/thường → báo lỗi ở trường: Mật khẩu (Password)")]
    public void U02_06() => Kiem("U02-06", "Email: “An@X.com”; Mật khẩu: “an@x.com1”; Vai trò: Khách du lịch; SĐT: (không có)", "An@X.com", "an@x.com1", Khach, null, "Password");

    [Fact(DisplayName = "U02-07 Email để trống: bỏ qua luật 'không chứa email' → không báo lỗi")]
    public void U02_07() => Kiem("U02-07", "Email: (rỗng); Mật khẩu: “Abc12345”; Vai trò: Khách du lịch; SĐT: (không có)", "", "Abc12345", Khach, null, "");

    [Fact(DisplayName = "U02-08 Email chỉ có khoảng trắng: bỏ qua luật 'không chứa email' → không báo lỗi")]
    public void U02_08() => Kiem("U02-08", "Email: (chỉ có khoảng trắng); Mật khẩu: “Abc12345”; Vai trò: Khách du lịch; SĐT: (không có)", "   ", "Abc12345", Khach, null, "");

    [Fact(DisplayName = "U02-09 Nhà cung cấp, không nhập số điện thoại (null) → báo lỗi ở trường: Số điện thoại (Phone)")]
    public void U02_09() => Kiem("U02-09", "Email: “an@x.com”; Mật khẩu: “Abc12345”; Vai trò: Nhà cung cấp; SĐT: (không có)", "an@x.com", "Abc12345", NhaCungCap, null, "Phone");

    [Fact(DisplayName = "U02-10 Nhà cung cấp, số điện thoại là chuỗi rỗng → báo lỗi ở trường: Số điện thoại (Phone)")]
    public void U02_10() => Kiem("U02-10", "Email: “an@x.com”; Mật khẩu: “Abc12345”; Vai trò: Nhà cung cấp; SĐT: (rỗng)", "an@x.com", "Abc12345", NhaCungCap, "", "Phone");

    [Fact(DisplayName = "U02-11 Nhà cung cấp, số điện thoại chỉ có khoảng trắng → báo lỗi ở trường: Số điện thoại (Phone)")]
    public void U02_11() => Kiem("U02-11", "Email: “an@x.com”; Mật khẩu: “Abc12345”; Vai trò: Nhà cung cấp; SĐT: (chỉ có khoảng trắng)", "an@x.com", "Abc12345", NhaCungCap, "   ", "Phone");

    [Fact(DisplayName = "U02-12 Nhà cung cấp có nhập số điện thoại → không báo lỗi")]
    public void U02_12() => Kiem("U02-12", "Email: “an@x.com”; Mật khẩu: “Abc12345”; Vai trò: Nhà cung cấp; SĐT: “0912345678”", "an@x.com", "Abc12345", NhaCungCap, "0912345678", "");

    [Fact(DisplayName = "U02-13 Vai trò viết thường 'nha_cung_cap' không khớp: không bắt buộc số điện thoại → không báo lỗi")]
    public void U02_13() => Kiem("U02-13", "Email: “an@x.com”; Mật khẩu: “Abc12345”; Vai trò: “nha_cung_cap” (viết thường); SĐT: (không có)", "an@x.com", "Abc12345", "nha_cung_cap", null, "");

    [Fact(DisplayName = "U02-14 Sai cả hai: mật khẩu yếu và nhà cung cấp thiếu số điện thoại → báo lỗi ở trường: Mật khẩu (Password), Số điện thoại (Phone)")]
    public void U02_14() => Kiem("U02-14", "Email: “an@x.com”; Mật khẩu: “abc”; Vai trò: Nhà cung cấp; SĐT: (không có)", "an@x.com", "abc", NhaCungCap, null, "Password,Phone");
}
