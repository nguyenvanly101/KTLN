using System.Globalization;
using HoTroDuLich.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U09 - kiemTraHopLe(nhuCau), Hình 4.59 (UC07), bước A1.2 - phần đọc ô ngân sách.
/// Hàm trong code: CompanionBudgetBinder.BindModelAsync(ModelBindingContext)
/// Quy tắc: rỗng/khoảng trắng/không có key -> null (hợp lệ); đọc bằng decimal.TryParse, chỉ chữ số và MỘT dấu chấm thập phân
/// (không dấu phân cách nghìn, không dấu âm, không khoảng trắng, không đơn vị); 0 <= số tiền <= 1.000.000.000 và tối đa 2 chữ số thập phân, ngược lại báo lỗi model.
/// Kỹ thuật: phân vùng tương đương (29119-4 §5.2.1), phân tích giá trị biên (§5.2.3).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U09_KiemTraHopLeNhuCau_Tests
{
    private readonly ITestOutputHelper _log;
    public U09_KiemTraHopLeNhuCau_Tests(ITestOutputHelper log) => _log = log;

    private void Ghi(string maCa, string vao, string mongDoi, string thucTe)
    {
        _log.WriteLine("Dữ liệu vào  : " + vao);
        _log.WriteLine("Mong đợi     : " + mongDoi);
        _log.WriteLine("Thực tế      : " + thucTe);
        _log.WriteLine("So sánh      : " + (mongDoi == thucTe ? "KHỚP" : "KHÁC"));
        Assert.True(mongDoi == thucTe, $"[{maCa}] mong đợi {mongDoi}, thực tế {thucTe}");
    }

    private static string Chuan(decimal d) => d.ToString("0.############################", CultureInfo.InvariantCulture);

    private async Task Kiem(string maCa, string vao, string? giaTri, string expected)
    {
        // Arrange
        var du = giaTri == null
            ? new Dictionary<string, StringValues>()
            : new Dictionary<string, StringValues> { ["Budget"] = giaTri };
        var ctx = new DefaultModelBindingContext
        {
            ModelName = "Budget",
            ModelState = new ModelStateDictionary(),
            ValueProvider = new QueryStringValueProvider(BindingSource.Query, new QueryCollection(du), CultureInfo.InvariantCulture),
        };

        // Act
        await new CompanionBudgetBinder().BindModelAsync(ctx);

        // Assert
        string actual;
        if (ctx.Result.IsModelSet)
            actual = ctx.Result.Model == null ? "bỏ qua (null)" : ctx.Result.Model is decimal d ? "số tiền " + Chuan(d) : "bind được: " + ctx.Result.Model;
        else
            actual = ctx.ModelState.IsValid ? "không bind, không báo lỗi" : "báo lỗi model";
        var mong = expected == "LOI" ? "báo lỗi model"
                 : expected == "null" ? "bỏ qua (null)"
                 : "số tiền " + Chuan(decimal.Parse(expected, CultureInfo.InvariantCulture));
        Ghi(maCa, vao, mong, actual);
    }

    [Fact(DisplayName = "U09-01 Số thường → đọc được số tiền 3000000")]
    public Task U09_01() => Kiem("U09-01", "Giá trị ô ngân sách: “3000000”", "3000000", "3000000");

    [Fact(DisplayName = "U09-02 Biên: 0 → đọc được số tiền 0")]
    public Task U09_02() => Kiem("U09-02", "Giá trị ô ngân sách: “0”", "0", "0");

    [Fact(DisplayName = "U09-03 Biên: đúng 1 tỷ → đọc được số tiền 1000000000")]
    public Task U09_03() => Kiem("U09-03", "Giá trị ô ngân sách: “1000000000”", "1000000000", "1000000000");

    [Fact(DisplayName = "U09-04 Biên: 1 tỷ + 1 → báo lỗi (model không hợp lệ)")]
    public Task U09_04() => Kiem("U09-04", "Giá trị ô ngân sách: “1000000001”", "1000000001", "LOI");

    [Fact(DisplayName = "U09-05 Biên: 0,01 (2 chữ số thập phân) → đọc được số tiền 0.01")]
    public Task U09_05() => Kiem("U09-05", "Giá trị ô ngân sách: “0.01”", "0.01", "0.01");

    [Fact(DisplayName = "U09-06 Thập phân 1 chữ số → đọc được số tiền 10.5")]
    public Task U09_06() => Kiem("U09-06", "Giá trị ô ngân sách: “10.5”", "10.5", "10.5");

    [Fact(DisplayName = "U09-07 Thập phân 2 chữ số → đọc được số tiền 10.5")]
    public Task U09_07() => Kiem("U09-07", "Giá trị ô ngân sách: “10.50”", "10.50", "10.5");

    [Fact(DisplayName = "U09-08 3 chữ số thập phân → báo lỗi (model không hợp lệ)")]
    public Task U09_08() => Kiem("U09-08", "Giá trị ô ngân sách: “10.005”", "10.005", "LOI");

    [Fact(DisplayName = "U09-09 Số âm → báo lỗi (model không hợp lệ)")]
    public Task U09_09() => Kiem("U09-09", "Giá trị ô ngân sách: “-5”", "-5", "LOI");

    [Fact(DisplayName = "U09-10 Dấu chấm ngăn nghìn (3.000.000) → báo lỗi (model không hợp lệ)")]
    public Task U09_10() => Kiem("U09-10", "Giá trị ô ngân sách: “3.000.000”", "3.000.000", "LOI");

    [Fact(DisplayName = "U09-11 Dấu phẩy ngăn nghìn (3,000,000) → báo lỗi (model không hợp lệ)")]
    public Task U09_11() => Kiem("U09-11", "Giá trị ô ngân sách: “3,000,000”", "3,000,000", "LOI");

    [Fact(DisplayName = "U09-12 Dấu phẩy thập phân (1,5) → báo lỗi (model không hợp lệ)")]
    public Task U09_12() => Kiem("U09-12", "Giá trị ô ngân sách: “1,5”", "1,5", "LOI");

    [Fact(DisplayName = "U09-13 Có đơn vị (3tr) → báo lỗi (model không hợp lệ)")]
    public Task U09_13() => Kiem("U09-13", "Giá trị ô ngân sách: “3tr”", "3tr", "LOI");

    [Fact(DisplayName = "U09-14 Không phải số → báo lỗi (model không hợp lệ)")]
    public Task U09_14() => Kiem("U09-14", "Giá trị ô ngân sách: “abc”", "abc", "LOI");

    [Fact(DisplayName = "U09-15 Khoảng trắng đầu (theo code không cắt) → báo lỗi (model không hợp lệ)")]
    public Task U09_15() => Kiem("U09-15", "Giá trị ô ngân sách: “ 5”", " 5", "LOI");

    [Fact(DisplayName = "U09-16 Dạng mũ khoa học (1e3) → báo lỗi (model không hợp lệ)")]
    public Task U09_16() => Kiem("U09-16", "Giá trị ô ngân sách: “1e3”", "1e3", "LOI");

    [Fact(DisplayName = "U09-17 Chuỗi rỗng → bỏ qua, kết quả null (hợp lệ)")]
    public Task U09_17() => Kiem("U09-17", "Giá trị ô ngân sách: (rỗng)", "", "null");

    [Fact(DisplayName = "U09-18 Chỉ có khoảng trắng → bỏ qua, kết quả null (hợp lệ)")]
    public Task U09_18() => Kiem("U09-18", "Giá trị ô ngân sách: (chỉ có khoảng trắng)", "   ", "null");

    [Fact(DisplayName = "U09-19 Không có khóa trong form → bỏ qua, kết quả null (hợp lệ)")]
    public Task U09_19() => Kiem("U09-19", "Giá trị ô ngân sách: (không có)", null, "null");
}
