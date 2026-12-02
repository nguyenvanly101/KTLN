using HoTroDuLich.Web.Services;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U05 - kiemTraBatBuoc(coSo, dichVu), Hình 4.81 (UC14) và Hình 4.83 (UC15), bước 4.2.
/// Hàm trong code: TextClean.Name(string? input)
/// Quy tắc: cắt khoảng trắng đầu/cuối, gộp mọi dãy khoảng trắng (cả tab, xuống dòng) thành 1 dấu cách;
/// từ bắt đầu bằng >= 2 chữ hoa rồi toàn chữ thường (lỗi giữ Shift, ví dụ "HOàng") chỉ giữ chữ hoa đầu;
/// từ toàn chữ hoa (VIP, FLC), từ bắt đầu chữ thường (iPhone), kiểu McDonald's giữ nguyên; null -> chuỗi rỗng.
/// Kỹ thuật: phân vùng tương đương (29119-4 §5.2.1), biên độ dài (§5.2.3).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U05_KiemTraBatBuoc_Tests
{
    private readonly ITestOutputHelper _log;
    public U05_KiemTraBatBuoc_Tests(ITestOutputHelper log) => _log = log;

    private void Ghi(string maCa, string vao, string mongDoi, string thucTe, string? ghiChu = null)
    {
        _log.WriteLine("Dữ liệu vào  : " + vao);
        _log.WriteLine("Mong đợi     : " + mongDoi);
        _log.WriteLine("Thực tế      : " + thucTe);
        _log.WriteLine("So sánh      : " + (mongDoi == thucTe ? "KHỚP" : "KHÁC"));
        if (ghiChu != null) _log.WriteLine("Ghi chú      : " + ghiChu);
        Assert.True(mongDoi == thucTe, $"[{maCa}] mong đợi {mongDoi}, thực tế {thucTe}");
    }

    private static string Hien(string s) => s.Length > 40 ? $"chuỗi {s.Length} ký tự" : "“" + s + "”";
    private static string Mo(string s) => "trả về " + Hien(s);

    private void Kiem(string maCa, string vao, string? dauVao, string expected, string? ghiChu = null)
    {
        // Act
        var actual = TextClean.Name(dauVao);

        // Assert
        Ghi(maCa, vao, Mo(expected), Mo(actual), ghiChu);
    }

    [Fact(DisplayName = "U05-01 Cắt khoảng trắng đầu và cuối → trả về “An”")]
    public void U05_01() => Kiem("U05-01", "Tên nhập: “  An  ”", "  An  ", "An");

    [Fact(DisplayName = "U05-02 Gộp nhiều khoảng trắng ở giữa → trả về “An Binh”")]
    public void U05_02() => Kiem("U05-02", "Tên nhập: “An   Binh”", "An   Binh", "An Binh");

    [Fact(DisplayName = "U05-03 Tab và xuống dòng đổi thành một dấu cách → trả về “An Binh”")]
    public void U05_03() => Kiem("U05-03", "Tên nhập: “An⇥Binh↵”", "An\tBinh\n", "An Binh");

    [Fact(DisplayName = "U05-04 Chuỗi rỗng → trả về (rỗng)")]
    public void U05_04() => Kiem("U05-04", "Tên nhập: (rỗng)", "", "");

    [Fact(DisplayName = "U05-05 Giá trị null → trả về (rỗng)")]
    public void U05_05() => Kiem("U05-05", "Tên nhập: (không có)", null, "");

    [Fact(DisplayName = "U05-06 Chỉ có khoảng trắng → trả về (rỗng)")]
    public void U05_06() => Kiem("U05-06", "Tên nhập: (chỉ có khoảng trắng)", "   ", "");

    [Fact(DisplayName = "U05-07 Ví dụ trong code: lỗi giữ Shift 'HOàng GIa' → trả về “Khách Sạn Hoàng Gia”")]
    public void U05_07() => Kiem("U05-07", "Tên nhập: “Khách Sạn HOàng GIa”", "Khách Sạn HOàng GIa", "Khách Sạn Hoàng Gia");

    [Fact(DisplayName = "U05-08 Một từ bị lỗi giữ Shift → trả về “Hoàng”")]
    public void U05_08() => Kiem("U05-08", "Tên nhập: “HOàng”", "HOàng", "Hoàng");

    [Fact(DisplayName = "U05-09 Ba chữ hoa liên tiếp rồi chữ thường → trả về “Abcd”")]
    public void U05_09() => Kiem("U05-09", "Tên nhập: “ABCd”", "ABCd", "Abcd");

    [Fact(DisplayName = "U05-10 Dấu câu ở cuối từ → trả về “Hoàng,”")]
    public void U05_10() => Kiem("U05-10", "Tên nhập: “HOàng,”", "HOàng,", "Hoàng,");

    [Fact(DisplayName = "U05-11 Ngoặc bao quanh từ → trả về “(Hoàng)”")]
    public void U05_11() => Kiem("U05-11", "Tên nhập: “(HOàng)”", "(HOàng)", "(Hoàng)");

    [Fact(DisplayName = "U05-12 Từ toàn chữ hoa (VIP) giữ nguyên → trả về “VIP”")]
    public void U05_12() => Kiem("U05-12", "Tên nhập: “VIP”", "VIP", "VIP");

    [Fact(DisplayName = "U05-13 Viết tắt FLC giữ nguyên → trả về “FLC Hotel”")]
    public void U05_13() => Kiem("U05-13", "Tên nhập: “FLC Hotel”", "FLC Hotel", "FLC Hotel");

    [Fact(DisplayName = "U05-14 Bắt đầu bằng chữ thường (iPhone) giữ nguyên → trả về “iPhone Store”")]
    public void U05_14() => Kiem("U05-14", "Tên nhập: “iPhone Store”", "iPhone Store", "iPhone Store");

    [Fact(DisplayName = "U05-15 Kiểu McDonald's giữ nguyên → trả về “McDonald's”")]
    public void U05_15() => Kiem("U05-15", "Tên nhập: “McDonald's”", "McDonald's", "McDonald's");

    [Fact(DisplayName = "U05-16 Đã đúng chuẩn, giữ nguyên → trả về “Hoàng Gia”")]
    public void U05_16() => Kiem("U05-16", "Tên nhập: “Hoàng Gia”", "Hoàng Gia", "Hoàng Gia");

    [Fact(DisplayName = "U05-17 Tiếng Việt có dấu, bỏ khoảng trắng thừa → trả về “Nguyễn Văn”")]
    public void U05_17() => Kiem("U05-17", "Tên nhập: “  Nguyễn  Văn ”", "  Nguyễn  Văn ", "Nguyễn Văn");

    [Fact(DisplayName = "U05-18 Chuỗi rất dài (500 ký tự) không bị cắt → trả về nguyên chuỗi, không bị cắt")]
    public void U05_18() => Kiem("U05-18", "Tên nhập: “chuỗi 500 ký tự “a””", new string('a', 500), new string('a', 500));
}
