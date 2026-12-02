using HoTroDuLich.Web.Services;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U06 - kiemTraTieuChi(tieuChi), Hình 4.39 (UC01), bước 3.2.
/// Hàm trong code: DanhMuc.ChuanHoa(string? value)
/// Quy tắc: cắt khoảng trắng hai đầu rồi đổi nhãn tiếng Việt (có dấu, đúng chính xác hoa/thường) sang mã;
/// giá trị khác giữ nguyên (đã cắt khoảng trắng); null -> chuỗi rỗng.
/// Kỹ thuật: kiểm điều kiện (29119-4 §5.3), phân vùng tương đương (§5.2.1).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U06_KiemTraTieuChi_Tests
{
    private readonly ITestOutputHelper _log;
    public U06_KiemTraTieuChi_Tests(ITestOutputHelper log) => _log = log;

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
        var actual = DanhMuc.ChuanHoa(dauVao);

        // Assert
        Ghi(maCa, vao, Mo(expected), Mo(actual), ghiChu);
    }

    [Fact(DisplayName = "U06-01 Lưu trú → trả về mã “LuuTru”")]
    public void U06_01() => Kiem("U06-01", "Nhãn nhập: “Lưu trú”", "Lưu trú", "LuuTru");

    [Fact(DisplayName = "U06-02 Ăn uống → trả về mã “AnUong”")]
    public void U06_02() => Kiem("U06-02", "Nhãn nhập: “Ăn uống”", "Ăn uống", "AnUong");

    [Fact(DisplayName = "U06-03 Di chuyển → trả về mã “PhuongTien”")]
    public void U06_03() => Kiem("U06-03", "Nhãn nhập: “Di chuyển”", "Di chuyển", "PhuongTien");

    [Fact(DisplayName = "U06-04 Phương tiện → trả về mã “PhuongTien”")]
    public void U06_04() => Kiem("U06-04", "Nhãn nhập: “Phương tiện”", "Phương tiện", "PhuongTien");

    [Fact(DisplayName = "U06-05 Hoạt động → trả về mã “HoatDong”")]
    public void U06_05() => Kiem("U06-05", "Nhãn nhập: “Hoạt động”", "Hoạt động", "HoatDong");

    [Fact(DisplayName = "U06-06 Tham quan → trả về mã “HoatDong”")]
    public void U06_06() => Kiem("U06-06", "Nhãn nhập: “Tham quan”", "Tham quan", "HoatDong");

    [Fact(DisplayName = "U06-07 Địa điểm → trả về mã “DiaDiem”")]
    public void U06_07() => Kiem("U06-07", "Nhãn nhập: “Địa điểm”", "Địa điểm", "DiaDiem");

    [Fact(DisplayName = "U06-08 Thời tiết → trả về mã “ThoiTiet”")]
    public void U06_08() => Kiem("U06-08", "Nhãn nhập: “Thời tiết”", "Thời tiết", "ThoiTiet");

    [Fact(DisplayName = "U06-09 Dịch vụ → trả về mã “DichVuCoVanDe”")]
    public void U06_09() => Kiem("U06-09", "Nhãn nhập: “Dịch vụ”", "Dịch vụ", "DichVuCoVanDe");

    [Fact(DisplayName = "U06-10 Dịch vụ có vấn đề → trả về mã “DichVuCoVanDe”")]
    public void U06_10() => Kiem("U06-10", "Nhãn nhập: “Dịch vụ có vấn đề”", "Dịch vụ có vấn đề", "DichVuCoVanDe");

    [Fact(DisplayName = "U06-11 Điểm đến → trả về mã “DiemDenKhongPhucVu”")]
    public void U06_11() => Kiem("U06-11", "Nhãn nhập: “Điểm đến”", "Điểm đến", "DiemDenKhongPhucVu");

    [Fact(DisplayName = "U06-12 Điểm đến không phục vụ → trả về mã “DiemDenKhongPhucVu”")]
    public void U06_12() => Kiem("U06-12", "Nhãn nhập: “Điểm đến không phục vụ”", "Điểm đến không phục vụ", "DiemDenKhongPhucVu");

    [Fact(DisplayName = "U06-13 Tự túc → trả về mã “TuTuc”")]
    public void U06_13() => Kiem("U06-13", "Nhãn nhập: “Tự túc”", "Tự túc", "TuTuc");

    [Fact(DisplayName = "U06-14 Phượt → trả về mã “Phuot”")]
    public void U06_14() => Kiem("U06-14", "Nhãn nhập: “Phượt”", "Phượt", "Phuot");

    [Fact(DisplayName = "U06-15 Nghỉ dưỡng → trả về mã “NghiDuong”")]
    public void U06_15() => Kiem("U06-15", "Nhãn nhập: “Nghỉ dưỡng”", "Nghỉ dưỡng", "NghiDuong");

    [Fact(DisplayName = "U06-16 Khác → trả về mã “Khac”")]
    public void U06_16() => Kiem("U06-16", "Nhãn nhập: “Khác”", "Khác", "Khac");

    [Fact(DisplayName = "U06-17 Khoảng trắng hai đầu vẫn khớp → trả về mã “LuuTru”")]
    public void U06_17() => Kiem("U06-17", "Nhãn nhập: “  Lưu trú  ”", "  Lưu trú  ", "LuuTru");

    [Fact(DisplayName = "U06-18 Mã đã đúng giữ nguyên → trả về mã “LuuTru”")]
    public void U06_18() => Kiem("U06-18", "Nhãn nhập: “LuuTru”", "LuuTru", "LuuTru");

    [Fact(DisplayName = "U06-19 Chuỗi lạ giữ nguyên → trả về mã “Xyz”")]
    public void U06_19() => Kiem("U06-19", "Nhãn nhập: “Xyz”", "Xyz", "Xyz");

    [Fact(DisplayName = "U06-20 Viết thường 'lưu trú' không khớp (phân biệt hoa thường) → trả về mã “lưu trú”")]
    public void U06_20() => Kiem("U06-20", "Nhãn nhập: “lưu trú”", "lưu trú", "lưu trú");

    [Fact(DisplayName = "U06-21 Giá trị null → trả về chuỗi rỗng")]
    public void U06_21() => Kiem("U06-21", "Nhãn nhập: (không có)", null, "");

    [Fact(DisplayName = "U06-22 Chuỗi rỗng → trả về chuỗi rỗng")]
    public void U06_22() => Kiem("U06-22", "Nhãn nhập: (rỗng)", "", "");

    [Fact(DisplayName = "U06-23 Chỉ có khoảng trắng → trả về chuỗi rỗng")]
    public void U06_23() => Kiem("U06-23", "Nhãn nhập: (chỉ có khoảng trắng)", "   ", "");
}
