using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using HoTroDuLich.Web.Models;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U11 - kiemTraHopLe(thongTin), Hình 4.53 (UC05), bước 3.2 - ràng buộc thuộc tính trong Models/Inputs.cs.
/// Các lớp: RegisterInput, PlanInput, ProfileInput, PasswordChangeInput, ActivityInput, BookingInput.
/// Cách test: tạo đối tượng HỢP LỆ, đổi đúng MỘT thuộc tính, chạy Validator.TryValidateObject (validateAllProperties = true),
/// rồi so danh sách trường bị lỗi với kết quả mong đợi. Giá trị "{n}" nghĩa là chuỗi gồm n ký tự 'x'.
/// Hàm Validate() của IValidatableObject chỉ chạy khi các ràng buộc thuộc tính đều đạt; phần đó được test ở U01 và U02.
/// Kỹ thuật: phân tích giá trị biên (29119-4 §5.2.3), phân vùng tương đương (§5.2.1).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U11_KiemTraHopLeThongTin_RangBuoc_Tests
{
    private readonly ITestOutputHelper _log;
    public U11_KiemTraHopLeThongTin_RangBuoc_Tests(ITestOutputHelper log) => _log = log;

    private void Ghi(string maCa, string vao, string mongDoi, string thucTe, string? ghiChu = null)
    {
        _log.WriteLine("Dữ liệu vào  : " + vao);
        _log.WriteLine("Mong đợi     : " + mongDoi);
        _log.WriteLine("Thực tế      : " + thucTe);
        _log.WriteLine("So sánh      : " + (mongDoi == thucTe ? "KHỚP" : "KHÁC"));
        if (ghiChu != null) _log.WriteLine("Ghi chú      : " + ghiChu);
        Assert.True(mongDoi == thucTe, $"[{maCa}] mong đợi {mongDoi}, thực tế {thucTe}");
    }

    private static readonly DateOnly T = HoTroDuLich.Web.Services.TravelService.Today;
    private static string Mo(string f) => f == "" ? "không có lỗi" : "báo lỗi ở " + f;

    private static object TaoHopLe(string lop) => lop switch
    {
        "RegisterInput" => new RegisterInput { Email = "a@b.com", Password = "abc12345", ConfirmPassword = "abc12345", Name = "An" },
        "PlanInput" => new PlanInput { Id = 0, Name = "Da Lat", Destination = "Da Lat", Start = T.AddDays(10), End = T.AddDays(12) },
        "ProfileInput" => new ProfileInput { Name = "An" },
        "PasswordChangeInput" => new PasswordChangeInput { OldPassword = "old12345", NewPassword = "new12345", ConfirmPassword = "new12345" },
        "ActivityInput" => new ActivityInput { Content = "An sang" },
        "BookingInput" => new BookingInput(),
        _ => throw new ArgumentException(lop),
    };

    private static string Sinh(string v) =>
        Regex.Replace(v, @"\{(\d+)\}", m => new string('x', int.Parse(m.Groups[1].Value)));

    private static void Dat(object o, string tenThuocTinh, string? giaTri)
    {
        var p = o.GetType().GetProperty(tenThuocTinh)!;
        if (giaTri == null) { p.SetValue(o, null); return; }
        var kieu = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        p.SetValue(o, Convert.ChangeType(Sinh(giaTri), kieu, CultureInfo.InvariantCulture));
    }

    private void Kiem(string maCa, string vao, string lop, string thuocTinh, string? giaTri, string truongLoiMongDoi, string? ghiChu = null)
    {
        // Arrange
        var doiTuong = TaoHopLe(lop);
        Dat(doiTuong, thuocTinh, giaTri);
        // Mật khẩu đổi thì xác nhận đổi theo, để chỉ còn đúng một lỗi cần thử
        if (thuocTinh == "Password") Dat(doiTuong, "ConfirmPassword", giaTri);
        if (thuocTinh == "NewPassword") Dat(doiTuong, "ConfirmPassword", giaTri);

        // Act
        var ketQua = new List<ValidationResult>();
        Validator.TryValidateObject(doiTuong, new ValidationContext(doiTuong), ketQua, validateAllProperties: true);

        // Assert
        var thucTe = string.Join(",", ketQua.SelectMany(r => r.MemberNames).Distinct().OrderBy(x => x, StringComparer.Ordinal));
        Ghi(maCa, vao, Mo(truongLoiMongDoi), Mo(thucTe), ghiChu);
    }

    [Fact(DisplayName = "U11-01 Đăng ký: Dữ liệu hợp lệ (không đổi gì) → không báo lỗi")]
    public void U11_01() => Kiem("U11-01", "Trường: Tên (Name); Giá trị: “An”", "RegisterInput", "Name", "An", "");

    [Fact(DisplayName = "U11-02 Đăng ký: Email rỗng → báo lỗi ở trường: Email")]
    public void U11_02() => Kiem("U11-02", "Trường: Email; Giá trị: (rỗng)", "RegisterInput", "Email", "", "Email");

    [Fact(DisplayName = "U11-03 Đăng ký: Email sai định dạng → báo lỗi ở trường: Email")]
    public void U11_03() => Kiem("U11-03", "Trường: Email; Giá trị: “abc”", "RegisterInput", "Email", "abc", "Email");

    [Fact(DisplayName = "U11-04 Đăng ký: Email 257 ký tự (vượt 256) → báo lỗi ở trường: Email")]
    public void U11_04() => Kiem("U11-04", "Trường: Email; Giá trị: “‹251 ký tự x›@b.com”", "RegisterInput", "Email", "{251}@b.com", "Email");

    [Fact(DisplayName = "U11-05 Đăng ký: Biên: email đúng 256 ký tự → không báo lỗi")]
    public void U11_05() => Kiem("U11-05", "Trường: Email; Giá trị: “‹250 ký tự x›@b.com”", "RegisterInput", "Email", "{250}@b.com", "");

    [Fact(DisplayName = "U11-06 Đăng ký: Mật khẩu 7 ký tự (thiếu 1) → báo lỗi ở trường: Mật khẩu (Password)")]
    public void U11_06() => Kiem("U11-06", "Trường: Mật khẩu (Password); Giá trị: “abc1234”", "RegisterInput", "Password", "abc1234", "Password");

    [Fact(DisplayName = "U11-07 Đăng ký: Biên: mật khẩu đúng 8 ký tự → không báo lỗi")]
    public void U11_07() => Kiem("U11-07", "Trường: Mật khẩu (Password); Giá trị: “abc12345”", "RegisterInput", "Password", "abc12345", "");

    [Fact(DisplayName = "U11-08 Đăng ký: Biên: mật khẩu đúng 100 ký tự → không báo lỗi")]
    public void U11_08() => Kiem("U11-08", "Trường: Mật khẩu (Password); Giá trị: “a1‹98 ký tự x›”", "RegisterInput", "Password", "a1{98}", "");

    [Fact(DisplayName = "U11-09 Đăng ký: Mật khẩu 101 ký tự → báo lỗi ở trường: Mật khẩu (Password)")]
    public void U11_09() => Kiem("U11-09", "Trường: Mật khẩu (Password); Giá trị: “a1‹99 ký tự x›”", "RegisterInput", "Password", "a1{99}", "Password");

    [Fact(DisplayName = "U11-10 Đăng ký: Xác nhận mật khẩu không khớp → báo lỗi ở trường: Xác nhận mật khẩu (ConfirmPassword)")]
    public void U11_10() => Kiem("U11-10", "Trường: Xác nhận mật khẩu (ConfirmPassword); Giá trị: “khac12345”", "RegisterInput", "ConfirmPassword", "khac12345", "ConfirmPassword");

    [Fact(DisplayName = "U11-11 Đăng ký: Tên rỗng → báo lỗi ở trường: Tên (Name)")]
    public void U11_11() => Kiem("U11-11", "Trường: Tên (Name); Giá trị: (rỗng)", "RegisterInput", "Name", "", "Name");

    [Fact(DisplayName = "U11-12 Đăng ký: Tên null → báo lỗi ở trường: Tên (Name)")]
    public void U11_12() => Kiem("U11-12", "Trường: Tên (Name); Giá trị: (không có)", "RegisterInput", "Name", null, "Name");

    [Fact(DisplayName = "U11-13 Đăng ký: Biên: tên đúng 100 ký tự → không báo lỗi")]
    public void U11_13() => Kiem("U11-13", "Trường: Tên (Name); Giá trị: “‹100 ký tự x›”", "RegisterInput", "Name", "{100}", "");

    [Fact(DisplayName = "U11-14 Đăng ký: Tên 101 ký tự → báo lỗi ở trường: Tên (Name)")]
    public void U11_14() => Kiem("U11-14", "Trường: Tên (Name); Giá trị: “‹101 ký tự x›”", "RegisterInput", "Name", "{101}", "Name");

    [Fact(DisplayName = "U11-15 Đăng ký: Biên: SĐT 10 số → không báo lỗi")]
    public void U11_15() => Kiem("U11-15", "Trường: Số điện thoại (Phone); Giá trị: “0912345678”", "RegisterInput", "Phone", "0912345678", "");

    [Fact(DisplayName = "U11-16 Đăng ký: Biên: SĐT 11 số → không báo lỗi")]
    public void U11_16() => Kiem("U11-16", "Trường: Số điện thoại (Phone); Giá trị: “09123456789”", "RegisterInput", "Phone", "09123456789", "");

    [Fact(DisplayName = "U11-17 Đăng ký: SĐT 9 số → báo lỗi ở trường: Số điện thoại (Phone)")]
    public void U11_17() => Kiem("U11-17", "Trường: Số điện thoại (Phone); Giá trị: “091234567”", "RegisterInput", "Phone", "091234567", "Phone");

    [Fact(DisplayName = "U11-18 Đăng ký: SĐT 12 số → báo lỗi ở trường: Số điện thoại (Phone)")]
    public void U11_18() => Kiem("U11-18", "Trường: Số điện thoại (Phone); Giá trị: “091234567890”", "RegisterInput", "Phone", "091234567890", "Phone");

    [Fact(DisplayName = "U11-19 Đăng ký: SĐT không bắt đầu bằng 0 → báo lỗi ở trường: Số điện thoại (Phone)")]
    public void U11_19() => Kiem("U11-19", "Trường: Số điện thoại (Phone); Giá trị: “1912345678”", "RegisterInput", "Phone", "1912345678", "Phone");

    [Fact(DisplayName = "U11-20 Đăng ký: SĐT có chữ cái → báo lỗi ở trường: Số điện thoại (Phone)")]
    public void U11_20() => Kiem("U11-20", "Trường: Số điện thoại (Phone); Giá trị: “09123abc78”", "RegisterInput", "Phone", "09123abc78", "Phone");

    [Fact(DisplayName = "U11-21 Đăng ký: SĐT null (không bắt buộc) → không báo lỗi")]
    public void U11_21() => Kiem("U11-21", "Trường: Số điện thoại (Phone); Giá trị: (không có)", "RegisterInput", "Phone", null, "");

    [Fact(DisplayName = "U11-22 Đăng ký: Tên đơn vị 201 ký tự → báo lỗi ở trường: Tên đơn vị (Organization)")]
    public void U11_22() => Kiem("U11-22", "Trường: Tên đơn vị (Organization); Giá trị: “‹201 ký tự x›”", "RegisterInput", "Organization", "{201}", "Organization");

    [Fact(DisplayName = "U11-23 Đăng ký: Địa chỉ 301 ký tự → báo lỗi ở trường: Địa chỉ (Address)")]
    public void U11_23() => Kiem("U11-23", "Trường: Địa chỉ (Address); Giá trị: “‹301 ký tự x›”", "RegisterInput", "Address", "{301}", "Address");

    [Fact(DisplayName = "U11-24 Đăng ký: Email liên hệ sai định dạng → báo lỗi ở trường: Email liên hệ (ContactEmail)")]
    public void U11_24() => Kiem("U11-24", "Trường: Email liên hệ (ContactEmail); Giá trị: “abc”", "RegisterInput", "ContactEmail", "abc", "ContactEmail");

    [Fact(DisplayName = "U11-25 Đăng ký: SĐT liên hệ 9 số → báo lỗi ở trường: SĐT liên hệ (ContactPhone)")]
    public void U11_25() => Kiem("U11-25", "Trường: SĐT liên hệ (ContactPhone); Giá trị: “091234567”", "RegisterInput", "ContactPhone", "091234567", "ContactPhone");

    [Fact(DisplayName = "U11-26 Đăng ký: Mô tả đăng ký 2001 ký tự → báo lỗi ở trường: Mô tả đăng ký (RegistrationDescription)")]
    public void U11_26() => Kiem("U11-26", "Trường: Mô tả đăng ký (RegistrationDescription); Giá trị: “‹2001 ký tự x›”", "RegisterInput", "RegistrationDescription", "{2001}", "RegistrationDescription");

    [Fact(DisplayName = "U11-27 Kế hoạch: Dữ liệu hợp lệ (không đổi gì) → không báo lỗi")]
    public void U11_27() => Kiem("U11-27", "Trường: Tên (Name); Giá trị: “Da Lat”", "PlanInput", "Name", "Da Lat", "");

    [Fact(DisplayName = "U11-28 Kế hoạch: Tên rỗng → báo lỗi ở trường: Tên (Name)")]
    public void U11_28() => Kiem("U11-28", "Trường: Tên (Name); Giá trị: (rỗng)", "PlanInput", "Name", "", "Name");

    [Fact(DisplayName = "U11-29 Kế hoạch: Biên: tên đúng 150 ký tự → không báo lỗi")]
    public void U11_29() => Kiem("U11-29", "Trường: Tên (Name); Giá trị: “‹150 ký tự x›”", "PlanInput", "Name", "{150}", "");

    [Fact(DisplayName = "U11-30 Kế hoạch: Tên 151 ký tự → báo lỗi ở trường: Tên (Name)")]
    public void U11_30() => Kiem("U11-30", "Trường: Tên (Name); Giá trị: “‹151 ký tự x›”", "PlanInput", "Name", "{151}", "Name");

    [Fact(DisplayName = "U11-31 Kế hoạch: Điểm đến rỗng → báo lỗi ở trường: Điểm đến (Destination)")]
    public void U11_31() => Kiem("U11-31", "Trường: Điểm đến (Destination); Giá trị: (rỗng)", "PlanInput", "Destination", "", "Destination");

    [Fact(DisplayName = "U11-32 Kế hoạch: Biên: điểm đến đúng 200 ký tự → không báo lỗi")]
    public void U11_32() => Kiem("U11-32", "Trường: Điểm đến (Destination); Giá trị: “‹200 ký tự x›”", "PlanInput", "Destination", "{200}", "");

    [Fact(DisplayName = "U11-33 Kế hoạch: Điểm đến 201 ký tự → báo lỗi ở trường: Điểm đến (Destination)")]
    public void U11_33() => Kiem("U11-33", "Trường: Điểm đến (Destination); Giá trị: “‹201 ký tự x›”", "PlanInput", "Destination", "{201}", "Destination");

    [Fact(DisplayName = "U11-34 Kế hoạch: Ngân sách âm → báo lỗi ở trường: Ngân sách (Budget)")]
    public void U11_34() => Kiem("U11-34", "Trường: Ngân sách (Budget); Giá trị: “-1”", "PlanInput", "Budget", "-1", "Budget");

    [Fact(DisplayName = "U11-35 Kế hoạch: Biên: ngân sách 0 → không báo lỗi")]
    public void U11_35() => Kiem("U11-35", "Trường: Ngân sách (Budget); Giá trị: “0”", "PlanInput", "Budget", "0", "");

    [Fact(DisplayName = "U11-36 Kế hoạch: Biên: ngân sách 1 tỷ → không báo lỗi")]
    public void U11_36() => Kiem("U11-36", "Trường: Ngân sách (Budget); Giá trị: “1000000000”", "PlanInput", "Budget", "1000000000", "");

    [Fact(DisplayName = "U11-37 Kế hoạch: Ngân sách 1 tỷ + 1 → báo lỗi ở trường: Ngân sách (Budget)")]
    public void U11_37() => Kiem("U11-37", "Trường: Ngân sách (Budget); Giá trị: “1000000001”", "PlanInput", "Budget", "1000000001", "Budget");

    [Fact(DisplayName = "U11-38 Kế hoạch: Ngân sách null (không bắt buộc) → không báo lỗi")]
    public void U11_38() => Kiem("U11-38", "Trường: Ngân sách (Budget); Giá trị: (không có)", "PlanInput", "Budget", null, "");

    [Fact(DisplayName = "U11-39 Kế hoạch: ContinueServiceId = 0 → báo lỗi ở trường: ContinueServiceId")]
    public void U11_39() => Kiem("U11-39", "Trường: ContinueServiceId; Giá trị: “0”", "PlanInput", "ContinueServiceId", "0", "ContinueServiceId");

    [Fact(DisplayName = "U11-40 Kế hoạch: Biên: ContinueServiceId = 1 → không báo lỗi")]
    public void U11_40() => Kiem("U11-40", "Trường: ContinueServiceId; Giá trị: “1”", "PlanInput", "ContinueServiceId", "1", "");

    [Fact(DisplayName = "U11-41 Hồ sơ: Tên rỗng → báo lỗi ở trường: Tên (Name)")]
    public void U11_41() => Kiem("U11-41", "Trường: Tên (Name); Giá trị: (rỗng)", "ProfileInput", "Name", "", "Name");

    [Fact(DisplayName = "U11-42 Hồ sơ: Tên 101 ký tự → báo lỗi ở trường: Tên (Name)")]
    public void U11_42() => Kiem("U11-42", "Trường: Tên (Name); Giá trị: “‹101 ký tự x›”", "ProfileInput", "Name", "{101}", "Name");

    [Fact(DisplayName = "U11-43 Hồ sơ: SĐT sai định dạng → báo lỗi ở trường: Số điện thoại (Phone)")]
    public void U11_43() => Kiem("U11-43", "Trường: Số điện thoại (Phone); Giá trị: “12345”", "ProfileInput", "Phone", "12345", "Phone");

    [Fact(DisplayName = "U11-44 Hồ sơ: Giới thiệu 501 ký tự (website cho tối đa 500) → báo lỗi ở trường: Giới thiệu (Bio)")]
    public void U11_44() => Kiem("U11-44", "Trường: Giới thiệu (Bio); Giá trị: “‹501 ký tự x›”", "ProfileInput", "Bio", "{501}", "Bio");

    [Fact(DisplayName = "U11-45 Hồ sơ: Biên: giới thiệu đúng 500 ký tự → không báo lỗi")]
    public void U11_45() => Kiem("U11-45", "Trường: Giới thiệu (Bio); Giá trị: “‹500 ký tự x›”", "ProfileInput", "Bio", "{500}", "");

    [Fact(DisplayName = "U11-46 Hồ sơ: Nơi sinh sống 201 ký tự → báo lỗi ở trường: Nơi sinh sống (City)")]
    public void U11_46() => Kiem("U11-46", "Trường: Nơi sinh sống (City); Giá trị: “‹201 ký tự x›”", "ProfileInput", "City", "{201}", "City");

    [Fact(DisplayName = "U11-47 Hồ sơ: Sở thích 501 ký tự → báo lỗi ở trường: Sở thích (Interests)")]
    public void U11_47() => Kiem("U11-47", "Trường: Sở thích (Interests); Giá trị: “‹501 ký tự x›”", "ProfileInput", "Interests", "{501}", "Interests");

    [Fact(DisplayName = "U11-48 Hồ sơ: Email liên hệ sai định dạng → báo lỗi ở trường: Email liên hệ (ContactEmail)")]
    public void U11_48() => Kiem("U11-48", "Trường: Email liên hệ (ContactEmail); Giá trị: “abc”", "ProfileInput", "ContactEmail", "abc", "ContactEmail");

    [Fact(DisplayName = "U11-49 Đổi mật khẩu: Mật khẩu cũ rỗng → báo lỗi ở trường: Mật khẩu cũ (OldPassword)")]
    public void U11_49() => Kiem("U11-49", "Trường: Mật khẩu cũ (OldPassword); Giá trị: (rỗng)", "PasswordChangeInput", "OldPassword", "", "OldPassword");

    [Fact(DisplayName = "U11-50 Đổi mật khẩu: Mật khẩu mới 7 ký tự → báo lỗi ở trường: Mật khẩu mới (NewPassword)")]
    public void U11_50() => Kiem("U11-50", "Trường: Mật khẩu mới (NewPassword); Giá trị: “abc1234”", "PasswordChangeInput", "NewPassword", "abc1234", "NewPassword");

    [Fact(DisplayName = "U11-51 Đổi mật khẩu: Biên: mật khẩu mới 8 ký tự → không báo lỗi")]
    public void U11_51() => Kiem("U11-51", "Trường: Mật khẩu mới (NewPassword); Giá trị: “abc12345”", "PasswordChangeInput", "NewPassword", "abc12345", "");

    [Fact(DisplayName = "U11-52 Đổi mật khẩu: Mật khẩu mới 101 ký tự → báo lỗi ở trường: Mật khẩu mới (NewPassword)")]
    public void U11_52() => Kiem("U11-52", "Trường: Mật khẩu mới (NewPassword); Giá trị: “a1‹99 ký tự x›”", "PasswordChangeInput", "NewPassword", "a1{99}", "NewPassword");

    [Fact(DisplayName = "U11-53 Đổi mật khẩu: Xác nhận không khớp → báo lỗi ở trường: Xác nhận mật khẩu (ConfirmPassword)")]
    public void U11_53() => Kiem("U11-53", "Trường: Xác nhận mật khẩu (ConfirmPassword); Giá trị: “khac12345”", "PasswordChangeInput", "ConfirmPassword", "khac12345", "ConfirmPassword");

    [Fact(DisplayName = "U11-54 Hoạt động: Nội dung rỗng → báo lỗi ở trường: Nội dung (Content)")]
    public void U11_54() => Kiem("U11-54", "Trường: Nội dung (Content); Giá trị: (rỗng)", "ActivityInput", "Content", "", "Content");

    [Fact(DisplayName = "U11-55 Hoạt động: Biên: nội dung đúng 300 ký tự → không báo lỗi")]
    public void U11_55() => Kiem("U11-55", "Trường: Nội dung (Content); Giá trị: “‹300 ký tự x›”", "ActivityInput", "Content", "{300}", "");

    [Fact(DisplayName = "U11-56 Hoạt động: Nội dung 301 ký tự → báo lỗi ở trường: Nội dung (Content)")]
    public void U11_56() => Kiem("U11-56", "Trường: Nội dung (Content); Giá trị: “‹301 ký tự x›”", "ActivityInput", "Content", "{301}", "Content");

    [Fact(DisplayName = "U11-57 Hoạt động: Thời lượng 0 phút → báo lỗi ở trường: Thời lượng (phút) (DurationMinutes)")]
    public void U11_57() => Kiem("U11-57", "Trường: Thời lượng (phút) (DurationMinutes); Giá trị: “0”", "ActivityInput", "DurationMinutes", "0", "DurationMinutes");

    [Fact(DisplayName = "U11-58 Hoạt động: Biên: thời lượng 1 phút → không báo lỗi")]
    public void U11_58() => Kiem("U11-58", "Trường: Thời lượng (phút) (DurationMinutes); Giá trị: “1”", "ActivityInput", "DurationMinutes", "1", "");

    [Fact(DisplayName = "U11-59 Hoạt động: Biên: thời lượng 1440 phút → không báo lỗi")]
    public void U11_59() => Kiem("U11-59", "Trường: Thời lượng (phút) (DurationMinutes); Giá trị: “1440”", "ActivityInput", "DurationMinutes", "1440", "");

    [Fact(DisplayName = "U11-60 Hoạt động: Thời lượng 1441 phút → báo lỗi ở trường: Thời lượng (phút) (DurationMinutes)")]
    public void U11_60() => Kiem("U11-60", "Trường: Thời lượng (phút) (DurationMinutes); Giá trị: “1441”", "ActivityInput", "DurationMinutes", "1441", "DurationMinutes");

    [Fact(DisplayName = "U11-61 Hoạt động: Thời lượng null (không bắt buộc) → không báo lỗi")]
    public void U11_61() => Kiem("U11-61", "Trường: Thời lượng (phút) (DurationMinutes); Giá trị: (không có)", "ActivityInput", "DurationMinutes", null, "");

    [Fact(DisplayName = "U11-62 Hoạt động: Di chuyển âm → báo lỗi ở trường: Di chuyển (phút) (TravelMinutes)")]
    public void U11_62() => Kiem("U11-62", "Trường: Di chuyển (phút) (TravelMinutes); Giá trị: “-1”", "ActivityInput", "TravelMinutes", "-1", "TravelMinutes");

    [Fact(DisplayName = "U11-63 Hoạt động: Biên: di chuyển 0 phút → không báo lỗi")]
    public void U11_63() => Kiem("U11-63", "Trường: Di chuyển (phút) (TravelMinutes); Giá trị: “0”", "ActivityInput", "TravelMinutes", "0", "");

    [Fact(DisplayName = "U11-64 Hoạt động: Biên: di chuyển 720 phút → không báo lỗi")]
    public void U11_64() => Kiem("U11-64", "Trường: Di chuyển (phút) (TravelMinutes); Giá trị: “720”", "ActivityInput", "TravelMinutes", "720", "");

    [Fact(DisplayName = "U11-65 Hoạt động: Di chuyển 721 phút → báo lỗi ở trường: Di chuyển (phút) (TravelMinutes)")]
    public void U11_65() => Kiem("U11-65", "Trường: Di chuyển (phút) (TravelMinutes); Giá trị: “721”", "ActivityInput", "TravelMinutes", "721", "TravelMinutes");

    [Fact(DisplayName = "U11-66 Hoạt động: Chi phí âm → báo lỗi ở trường: Chi phí (Cost)")]
    public void U11_66() => Kiem("U11-66", "Trường: Chi phí (Cost); Giá trị: “-1”", "ActivityInput", "Cost", "-1", "Cost");

    [Fact(DisplayName = "U11-67 Hoạt động: Chi phí 1 tỷ + 1 → báo lỗi ở trường: Chi phí (Cost)")]
    public void U11_67() => Kiem("U11-67", "Trường: Chi phí (Cost); Giá trị: “1000000001”", "ActivityInput", "Cost", "1000000001", "Cost");

    [Fact(DisplayName = "U11-68 Đặt dịch vụ: Số người 0 → báo lỗi ở trường: Số người (People)")]
    public void U11_68() => Kiem("U11-68", "Trường: Số người (People); Giá trị: “0”", "BookingInput", "People", "0", "People");

    [Fact(DisplayName = "U11-69 Đặt dịch vụ: Biên: số người 1 → không báo lỗi")]
    public void U11_69() => Kiem("U11-69", "Trường: Số người (People); Giá trị: “1”", "BookingInput", "People", "1", "");

    [Fact(DisplayName = "U11-70 Đặt dịch vụ: Biên: số người 100 → không báo lỗi")]
    public void U11_70() => Kiem("U11-70", "Trường: Số người (People); Giá trị: “100”", "BookingInput", "People", "100", "");

    [Fact(DisplayName = "U11-71 Đặt dịch vụ: Số người 101 → báo lỗi ở trường: Số người (People)")]
    public void U11_71() => Kiem("U11-71", "Trường: Số người (People); Giá trị: “101”", "BookingInput", "People", "101", "People");

    [Fact(DisplayName = "U11-72 Đặt dịch vụ: Số lượng 0 → báo lỗi ở trường: Số lượng (Quantity)")]
    public void U11_72() => Kiem("U11-72", "Trường: Số lượng (Quantity); Giá trị: “0”", "BookingInput", "Quantity", "0", "Quantity");

    [Fact(DisplayName = "U11-73 Đặt dịch vụ: Số lượng 101 → báo lỗi ở trường: Số lượng (Quantity)")]
    public void U11_73() => Kiem("U11-73", "Trường: Số lượng (Quantity); Giá trị: “101”", "BookingInput", "Quantity", "101", "Quantity");

    [Fact(DisplayName = "U11-74 Đặt dịch vụ: Ghi chú 1001 ký tự → báo lỗi ở trường: Ghi chú (Notes)")]
    public void U11_74() => Kiem("U11-74", "Trường: Ghi chú (Notes); Giá trị: “‹1001 ký tự x›”", "BookingInput", "Notes", "{1001}", "Notes");

    [Fact(DisplayName = "U11-75 Đặt dịch vụ: Chi phí âm → báo lỗi ở trường: Chi phí (Cost)")]
    public void U11_75() => Kiem("U11-75", "Trường: Chi phí (Cost); Giá trị: “-1”", "BookingInput", "Cost", "-1", "Cost");

    [Fact(DisplayName = "U11-76 Đặt dịch vụ: BranchId = 0 → báo lỗi ở trường: BranchId")]
    public void U11_76() => Kiem("U11-76", "Trường: BranchId; Giá trị: “0”", "BookingInput", "BranchId", "0", "BranchId");

    [Fact(DisplayName = "U11-77 Đặt dịch vụ: Giờ đến/đi 101 ký tự → báo lỗi ở trường: Giờ đến/đi (ArrivalDeparture)")]
    public void U11_77() => Kiem("U11-77", "Trường: Giờ đến/đi (ArrivalDeparture); Giá trị: “‹101 ký tự x›”", "BookingInput", "ArrivalDeparture", "{101}", "ArrivalDeparture");
}
