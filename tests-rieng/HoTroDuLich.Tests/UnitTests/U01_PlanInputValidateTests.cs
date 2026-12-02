using System.ComponentModel.DataAnnotations;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U01 - PlanInput.Validate (Models/Inputs.cs), Hình 4.53 (UC05), bước 3.2.
/// Ba quy tắc trong hàm:
///   (1) Start chưa nhập (mặc định)  -> lỗi ở Start
///   (2) End &lt; Start                -> lỗi ở End
///   (3) Id == 0 &amp;&amp; Start &lt; Today -> lỗi ở Start (tạo mới không được chọn ngày quá khứ)
/// Mỗi ca là một [Fact] riêng, tên hiển thị khi chạy mô tả luôn dữ liệu vào và kết quả mong đợi.
/// T = hôm nay (TravelService.Today); dữ liệu vào dùng T+n để kết quả không đổi theo ngày chạy.
/// </summary>
public class U01_PlanInputValidateTests
{
    private readonly ITestOutputHelper _log;
    public U01_PlanInputValidateTests(ITestOutputHelper log) => _log = log;

    private static readonly DateOnly T = TravelService.Today;

    // startOffset = null nghĩa là Start = mặc định (01/01/0001).
    // expectedFields = tên các trường báo lỗi theo thứ tự hàm trả về; "" = không có lỗi.
    private void Kiem(string maCa, long id, int? startOffset, int endOffset, string expectedFields)
    {
        // Arrange
        var input = new PlanInput
        {
            Id = id,
            Start = startOffset is null ? default : T.AddDays(startOffset.Value),
            End = T.AddDays(endOffset),
        };

        // Act
        var errors = input.Validate(new ValidationContext(input)).ToList();

        // Assert
        var actual = string.Join(",", errors.SelectMany(e => e.MemberNames));
        string Mo(string f) => f == "" ? "không có lỗi" : "báo lỗi ở " + f;
        var batDau = startOffset is null ? "mặc định (chưa nhập)" : $"T{startOffset:+0;-0;+0}";
        _log.WriteLine($"Dữ liệu vào  : Id = {id}, Start = {batDau}, End = T{endOffset:+0;-0;+0}");
        _log.WriteLine($"Mong đợi     : {Mo(expectedFields)}");
        _log.WriteLine($"Thực tế      : {Mo(actual)}");
        _log.WriteLine($"So sánh      : {(expectedFields == actual ? "KHỚP" : "KHÁC")}");
        Assert.True(expectedFields == actual,
            $"[{maCa}] mong đợi lỗi ở '{expectedFields}', thực tế '{actual}'");
    }

    [Fact(DisplayName = "U01-01 Tất cả hợp lệ (Start = T+10, End = T+12) → không có lỗi")]
    public void Validate_U01_01() => Kiem("U01-01", 0L, 10, 12, "");

    [Fact(DisplayName = "U01-02 Chưa nhập ngày bắt đầu (Start = mặc định) → báo lỗi ở Start")]
    public void Validate_U01_02() => Kiem("U01-02", 0L, null, 12, "Start,Start");

    [Fact(DisplayName = "U01-03 Ngày kết thúc trước ngày bắt đầu (End = T+9 < Start = T+10) → báo lỗi ở End")]
    public void Validate_U01_03() => Kiem("U01-03", 0L, 10, 9, "End");

    [Fact(DisplayName = "U01-04 Biên: ngày kết thúc bằng ngày bắt đầu (T+10) → hợp lệ")]
    public void Validate_U01_04() => Kiem("U01-04", 0L, 10, 10, "");

    [Fact(DisplayName = "U01-05 Tạo mới với ngày bắt đầu trong quá khứ (Start = T-1) → báo lỗi ở Start")]
    public void Validate_U01_05() => Kiem("U01-05", 0L, -1, 1, "Start");

    [Fact(DisplayName = "U01-06 Biên: ngày bắt đầu là hôm nay (Start = T) → hợp lệ")]
    public void Validate_U01_06() => Kiem("U01-06", 0L, 0, 1, "");

    [Fact(DisplayName = "U01-07 Sửa kế hoạch cũ (Id ≠ 0) có ngày bắt đầu quá khứ → vẫn hợp lệ")]
    public void Validate_U01_07() => Kiem("U01-07", 5L, -1, 1, "");

    [Fact(DisplayName = "U01-08 Nhiều lỗi cùng lúc (Start = T-1, End = T-2) → báo lỗi ở End và Start")]
    public void Validate_U01_08() => Kiem("U01-08", 0L, -1, -2, "End,Start");

    [Fact(DisplayName = "U01-09 Chưa nhập ngày bắt đầu → thông báo \"Vui lòng nhập ngày bắt đầu.\"")]
    public void Validate_U01_09_ThongDiepNhapNgayBatDau()
    {
        var input = new PlanInput { Id = 0, Start = default, End = T.AddDays(12) };

        var errors = input.Validate(new ValidationContext(input)).ToList();

        _log.WriteLine("Dữ liệu vào  : Id = 0, Start = mặc định (chưa nhập), End = T+12");
        _log.WriteLine("Mong đợi     : thông báo \"Vui lòng nhập ngày bắt đầu.\"");
        _log.WriteLine($"Thực tế      : thông báo \"{errors[0].ErrorMessage}\"");
        _log.WriteLine($"So sánh      : {(errors[0].ErrorMessage == "Vui lòng nhập ngày bắt đầu." ? "KHỚP" : "KHÁC")}");
        Assert.Equal("Vui lòng nhập ngày bắt đầu.", errors[0].ErrorMessage);
    }
}
