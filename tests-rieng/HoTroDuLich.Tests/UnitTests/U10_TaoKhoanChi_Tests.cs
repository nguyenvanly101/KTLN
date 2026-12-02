using System.Globalization;
using HoTroDuLich.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U10 - taoKhoanChi(maKeHoach, khoanChi), Hình 4.77 (UC12), bước 6.3 - phần đọc số tiền khoản chi.
/// Hàm trong code: ExpenseAmountBinder.BindModelAsync(ModelBindingContext)
/// Quy tắc: cắt khoảng trắng hai đầu, đọc bằng decimal.TryParse có dấu (+/-) và MỘT dấu chấm thập phân;
/// KHÔNG kiểm khoảng giá trị (âm, 0, số rất lớn đều nhận) và KHÔNG giới hạn số chữ số thập phân;
/// không đọc được (rỗng, không có key, dấu phẩy, chữ cái) -> báo lỗi model.
/// Kỹ thuật: phân tích giá trị biên (29119-4 §5.2.3), phân vùng tương đương (§5.2.1).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U10_TaoKhoanChi_Tests
{
    private readonly ITestOutputHelper _log;
    public U10_TaoKhoanChi_Tests(ITestOutputHelper log) => _log = log;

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
            : new Dictionary<string, StringValues> { ["Amount"] = giaTri };
        var ctx = new DefaultModelBindingContext
        {
            ModelName = "Amount",
            ModelState = new ModelStateDictionary(),
            ValueProvider = new QueryStringValueProvider(BindingSource.Query, new QueryCollection(du), CultureInfo.InvariantCulture),
        };

        // Act
        await new ExpenseAmountBinder().BindModelAsync(ctx);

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

    [Fact(DisplayName = "U10-01 Số thường → đọc được số tiền 50000")]
    public Task U10_01() => Kiem("U10-01", "Số tiền khoản chi: “50000”", "50000", "50000");

    [Fact(DisplayName = "U10-02 Dấu chấm là dấu thập phân (50.000 = 50) → đọc được số tiền 50")]
    public Task U10_02() => Kiem("U10-02", "Số tiền khoản chi: “50.000”", "50.000", "50");

    [Fact(DisplayName = "U10-03 Cắt khoảng trắng hai đầu → đọc được số tiền 50000")]
    public Task U10_03() => Kiem("U10-03", "Số tiền khoản chi: “  50000  ”", "  50000  ", "50000");

    [Fact(DisplayName = "U10-04 Số âm vẫn được nhận (theo code) → đọc được số tiền -5")]
    public Task U10_04() => Kiem("U10-04", "Số tiền khoản chi: “-5”", "-5", "-5");

    [Fact(DisplayName = "U10-05 Dấu + vẫn được nhận → đọc được số tiền 5")]
    public Task U10_05() => Kiem("U10-05", "Số tiền khoản chi: “+5”", "+5", "5");

    [Fact(DisplayName = "U10-06 Số 0 vẫn được nhận (theo code) → đọc được số tiền 0")]
    public Task U10_06() => Kiem("U10-06", "Số tiền khoản chi: “0”", "0", "0");

    [Fact(DisplayName = "U10-07 3 chữ số thập phân không bị chặn → đọc được số tiền 10.005")]
    public Task U10_07() => Kiem("U10-07", "Số tiền khoản chi: “10.005”", "10.005", "10.005");

    [Fact(DisplayName = "U10-08 Số rất lớn không bị chặn → đọc được số tiền 9999999999999")]
    public Task U10_08() => Kiem("U10-08", "Số tiền khoản chi: “9999999999999”", "9999999999999", "9999999999999");

    [Fact(DisplayName = "U10-09 Dấu phẩy thập phân → báo lỗi (model không hợp lệ)")]
    public Task U10_09() => Kiem("U10-09", "Số tiền khoản chi: “1,5”", "1,5", "LOI");

    [Fact(DisplayName = "U10-10 Dấu phẩy ngăn nghìn → báo lỗi (model không hợp lệ)")]
    public Task U10_10() => Kiem("U10-10", "Số tiền khoản chi: “50,000”", "50,000", "LOI");

    [Fact(DisplayName = "U10-11 Không phải số → báo lỗi (model không hợp lệ)")]
    public Task U10_11() => Kiem("U10-11", "Số tiền khoản chi: “abc”", "abc", "LOI");

    [Fact(DisplayName = "U10-12 Dạng mũ khoa học (1e3) → báo lỗi (model không hợp lệ)")]
    public Task U10_12() => Kiem("U10-12", "Số tiền khoản chi: “1e3”", "1e3", "LOI");

    [Fact(DisplayName = "U10-13 Chuỗi rỗng → báo lỗi (model không hợp lệ)")]
    public Task U10_13() => Kiem("U10-13", "Số tiền khoản chi: (rỗng)", "", "LOI");

    [Fact(DisplayName = "U10-14 Không có khóa trong form → báo lỗi (model không hợp lệ)")]
    public Task U10_14() => Kiem("U10-14", "Số tiền khoản chi: (không có)", null, "LOI");
}
