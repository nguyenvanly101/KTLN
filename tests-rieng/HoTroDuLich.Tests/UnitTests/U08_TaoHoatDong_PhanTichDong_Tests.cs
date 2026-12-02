using System.Globalization;
using HoTroDuLich.Web.Services;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.UnitTests;

/// <summary>
/// U08 - taoHoatDong(maKeHoach, hoatDong), Hình 4.53 (UC05), bước 5.6 - phân tích câu nhập nhanh.
/// Hàm trong code: QuickEntry.Parse(string? input, string? defaultSlot = null) -> (giờ, nội dung, chi phí)
/// Thứ tự xử lý: (1) chi phí: "1tr2", "3m", "50k", "50 nghìn", số "50000", "1.500.000" (>= 1000);
/// (2) giờ: "8h", "8h30", "08:30"; giờ nhỏ kèm "chiều"/"tối" thì cộng 12; (3) chưa có giờ: tìm sáng/trưa/chiều/tối, rồi tới defaultSlot;
/// (4) nội dung = phần còn lại, bỏ khoảng trắng và dấu - , ; : ở hai đầu, tối đa 300 ký tự.
/// Ném BusinessException khi: rỗng; dài hơn 400 ký tự; nội dung còn lại rỗng; chi phí lớn hơn 1 tỷ.
/// Kỹ thuật: kiểm điều kiện (29119-4 §5.3), phân vùng tương đương (§5.2.1), biên độ dài (§5.2.3).
/// Mỗi ca là một [Fact] riêng; tên hiển thị khi chạy gồm mã ca, tình huống và kết quả mong đợi,
/// phần ghi lại khi chạy gồm dữ liệu vào, mong đợi, thực tế và so sánh.
/// </summary>
public class U08_TaoHoatDong_PhanTichDong_Tests
{
    private readonly ITestOutputHelper _log;
    public U08_TaoHoatDong_PhanTichDong_Tests(ITestOutputHelper log) => _log = log;

    private void Ghi(string maCa, string vao, string mongDoi, string thucTe)
    {
        _log.WriteLine("Dữ liệu vào  : " + vao);
        _log.WriteLine("Mong đợi     : " + mongDoi);
        _log.WriteLine("Thực tế      : " + thucTe);
        _log.WriteLine("So sánh      : " + (mongDoi == thucTe ? "KHỚP" : "KHÁC"));
        Assert.True(mongDoi == thucTe, $"[{maCa}] mong đợi {mongDoi}, thực tế {thucTe}");
    }

    private static string Mo(string? gio, string noiDung, string? chiPhi) =>
        "giờ: " + (gio ?? "không có") + "; nội dung: “" + noiDung + "”; chi phí: " + (chiPhi ?? "không có");
    private const string NemLoi = "ném BusinessException";
    private static string KetQuaLoi(Exception? loi) => loi == null ? "không có ngoại lệ" : loi is BusinessException ? NemLoi : "ném " + loi.GetType().Name;

    private void Kiem(string maCa, string vao, string dauVao, string? slot, string? gio, string noiDung, string? chiPhi)
    {
        // Act
        var kq = QuickEntry.Parse(dauVao, slot);

        // Assert
        var gioTT = kq.Time?.ToString("HH:mm", CultureInfo.InvariantCulture);
        var chiPhiTT = kq.Cost?.ToString("0", CultureInfo.InvariantCulture);
        Ghi(maCa, vao, Mo(gio, noiDung, chiPhi), Mo(gioTT, kq.Content, chiPhiTT));
    }

    private void KiemLoi(string maCa, string vao, string? dauVao)
    {
        // Act
        var loi = Record.Exception(() => QuickEntry.Parse(dauVao));

        // Assert
        Ghi(maCa, vao, NemLoi, KetQuaLoi(loi));
    }

    private void KiemDoDai(string maCa, string vao, int doDai, bool biChan, int doDaiNoiDung)
    {
        // Arrange
        var dauVao = new string('a', doDai);

        // Act
        var loi = Record.Exception(() => QuickEntry.Parse(dauVao));

        // Assert
        if (biChan)
        {
            Ghi(maCa, vao, NemLoi, KetQuaLoi(loi));
            return;
        }
        var thucTe = loi != null ? KetQuaLoi(loi) : "nội dung dài " + QuickEntry.Parse(dauVao).Content.Length + " ký tự";
        Ghi(maCa, vao, "nội dung dài " + doDaiNoiDung + " ký tự", thucTe);
    }

    [Fact(DisplayName = "U08-01 Giờ, nội dung và chi phí dạng 'k' → giờ: 09:00; Nội dung: “cà phê muối”; Chi phí: 35.000 đ")]
    public void U08_01() => Kiem("U08-01", "Câu nhập: “9h cà phê muối 35k”", "9h cà phê muối 35k", null, "09:00", "cà phê muối", "35000");

    [Fact(DisplayName = "U08-02 Chi phí dạng 60.000, không có giờ → giờ: không có; Nội dung: “an trua bun cha”; Chi phí: 60.000 đ")]
    public void U08_02() => Kiem("U08-02", "Câu nhập: “an trua bun cha 60.000”", "an trua bun cha 60.000", null, null, "an trua bun cha", "60000");

    [Fact(DisplayName = "U08-03 Giờ 14:30, không có chi phí → giờ: 14:30; Nội dung: “tham quan chua”; Chi phí: không có")]
    public void U08_03() => Kiem("U08-03", "Câu nhập: “14:30 tham quan chua”", "14:30 tham quan chua", null, "14:30", "tham quan chua", null);

    [Fact(DisplayName = "U08-04 Chi phí dạng 1tr2 → giờ: không có; Nội dung: “toi nhau”; Chi phí: 1.200.000 đ")]
    public void U08_04() => Kiem("U08-04", "Câu nhập: “toi nhau 1tr2”", "toi nhau 1tr2", null, null, "toi nhau", "1200000");

    [Fact(DisplayName = "U08-05 Chi phí 1tr → giờ: không có; Nội dung: “an”; Chi phí: 1.000.000 đ")]
    public void U08_05() => Kiem("U08-05", "Câu nhập: “an 1tr”", "an 1tr", null, null, "an", "1000000");

    [Fact(DisplayName = "U08-06 1tr5 = 1.500.000 (phần lẻ 1 chữ số) → giờ: không có; Nội dung: “an”; Chi phí: 1.500.000 đ")]
    public void U08_06() => Kiem("U08-06", "Câu nhập: “an 1tr5”", "an 1tr5", null, null, "an", "1500000");

    [Fact(DisplayName = "U08-07 1tr50 (phần lẻ 2 chữ số) → giờ: không có; Nội dung: “an”; Chi phí: 1.500.000 đ")]
    public void U08_07() => Kiem("U08-07", "Câu nhập: “an 1tr50”", "an 1tr50", null, null, "an", "1500000");

    [Fact(DisplayName = "U08-08 1tr500 (phần lẻ 3 chữ số) → giờ: không có; Nội dung: “an”; Chi phí: 1.500.000 đ")]
    public void U08_08() => Kiem("U08-08", "Câu nhập: “an 1tr500”", "an 1tr500", null, null, "an", "1500000");

    [Fact(DisplayName = "U08-09 Chi phí dạng 3m → giờ: không có; Nội dung: “an”; Chi phí: 3.000.000 đ")]
    public void U08_09() => Kiem("U08-09", "Câu nhập: “an 3m”", "an 3m", null, null, "an", "3000000");

    [Fact(DisplayName = "U08-10 '2 triệu' viết đầy đủ: code chỉ cắt 'tr', còn dư 'iệu' (theo code) → giờ: không có; Nội dung: “an iệu”; Chi phí: 2.000.000 đ")]
    public void U08_10() => Kiem("U08-10", "Câu nhập: “an 2 triệu”", "an 2 triệu", null, null, "an iệu", "2000000");

    [Fact(DisplayName = "U08-11 Biên: đúng 1 tỷ → giờ: không có; Nội dung: “an”; Chi phí: 1.000.000.000 đ")]
    public void U08_11() => Kiem("U08-11", "Câu nhập: “an 1000tr”", "an 1000tr", null, null, "an", "1000000000");

    [Fact(DisplayName = "U08-12 Chi phí 50k → giờ: không có; Nội dung: “an”; Chi phí: 50.000 đ")]
    public void U08_12() => Kiem("U08-12", "Câu nhập: “an 50k”", "an 50k", null, null, "an", "50000");

    [Fact(DisplayName = "U08-13 1,5k = 1.500 → giờ: không có; Nội dung: “an”; Chi phí: 1.500 đ")]
    public void U08_13() => Kiem("U08-13", "Câu nhập: “an 1,5k”", "an 1,5k", null, null, "an", "1500");

    [Fact(DisplayName = "U08-14 50 nghìn → giờ: không có; Nội dung: “an”; Chi phí: 50.000 đ")]
    public void U08_14() => Kiem("U08-14", "Câu nhập: “an 50 nghìn”", "an 50 nghìn", null, null, "an", "50000");

    [Fact(DisplayName = "U08-15 50kg không phải tiền (sau chữ k có chữ cái) → giờ: không có; Nội dung: “an 50kg”; Chi phí: không có")]
    public void U08_15() => Kiem("U08-15", "Câu nhập: “an 50kg”", "an 50kg", null, null, "an 50kg", null);

    [Fact(DisplayName = "U08-16 Số 5 chữ số → giờ: không có; Nội dung: “an”; Chi phí: 50.000 đ")]
    public void U08_16() => Kiem("U08-16", "Câu nhập: “an 50000”", "an 50000", null, null, "an", "50000");

    [Fact(DisplayName = "U08-17 Số có dấu chấm ngăn nghìn → giờ: không có; Nội dung: “an”; Chi phí: 1.500.000 đ")]
    public void U08_17() => Kiem("U08-17", "Câu nhập: “an 1.500.000”", "an 1.500.000", null, null, "an", "1500000");

    [Fact(DisplayName = "U08-18 Số nhỏ hơn 1000 không phải chi phí → giờ: không có; Nội dung: “an 500”; Chi phí: không có")]
    public void U08_18() => Kiem("U08-18", "Câu nhập: “an 500”", "an 500", null, null, "an 500", null);

    [Fact(DisplayName = "U08-19 Số kèm đơn vị 'đ' → giờ: không có; Nội dung: “an”; Chi phí: 60.000 đ")]
    public void U08_19() => Kiem("U08-19", "Câu nhập: “an 60.000 đ”", "an 60.000 đ", null, null, "an", "60000");

    [Fact(DisplayName = "U08-20 Số kèm đơn vị 'vnd' → giờ: không có; Nội dung: “an”; Chi phí: 60.000 đ")]
    public void U08_20() => Kiem("U08-20", "Câu nhập: “an 60.000 vnd”", "an 60.000 vnd", null, null, "an", "60000");

    [Fact(DisplayName = "U08-21 Giờ dạng 8h → giờ: 08:00; Nội dung: “cafe”; Chi phí: không có")]
    public void U08_21() => Kiem("U08-21", "Câu nhập: “8h cafe”", "8h cafe", null, "08:00", "cafe", null);

    [Fact(DisplayName = "U08-22 Giờ dạng 8h30 → giờ: 08:30; Nội dung: “cafe”; Chi phí: không có")]
    public void U08_22() => Kiem("U08-22", "Câu nhập: “8h30 cafe”", "8h30 cafe", null, "08:30", "cafe", null);

    [Fact(DisplayName = "U08-23 Giờ dạng 08:30 → giờ: 08:30; Nội dung: “cafe”; Chi phí: không có")]
    public void U08_23() => Kiem("U08-23", "Câu nhập: “08:30 cafe”", "08:30 cafe", null, "08:30", "cafe", null);

    [Fact(DisplayName = "U08-24 Biên: 0h = 00:00 → giờ: 00:00; Nội dung: “cafe”; Chi phí: không có")]
    public void U08_24() => Kiem("U08-24", "Câu nhập: “0h cafe”", "0h cafe", null, "00:00", "cafe", null);

    [Fact(DisplayName = "U08-25 Biên: 23h59 → giờ: 23:59; Nội dung: “an”; Chi phí: không có")]
    public void U08_25() => Kiem("U08-25", "Câu nhập: “23h59 an”", "23h59 an", null, "23:59", "an", null);

    [Fact(DisplayName = "U08-26 Phút chỉ 1 chữ số (8:5) không nhận → giờ: không có; Nội dung: “8:5 cafe”; Chi phí: không có")]
    public void U08_26() => Kiem("U08-26", "Câu nhập: “8:5 cafe”", "8:5 cafe", null, null, "8:5 cafe", null);

    [Fact(DisplayName = "U08-27 Giờ 25h không hợp lệ → giờ: không có; Nội dung: “25h cafe”; Chi phí: không có")]
    public void U08_27() => Kiem("U08-27", "Câu nhập: “25h cafe”", "25h cafe", null, null, "25h cafe", null);

    [Fact(DisplayName = "U08-28 Phút 70 không hợp lệ → giờ: không có; Nội dung: “8h70 cafe”; Chi phí: không có")]
    public void U08_28() => Kiem("U08-28", "Câu nhập: “8h70 cafe”", "8h70 cafe", null, null, "8h70 cafe", null);

    [Fact(DisplayName = "U08-29 'chiều 3h' đổi thành 15:00 → giờ: 15:00; Nội dung: “chiều cafe”; Chi phí: không có")]
    public void U08_29() => Kiem("U08-29", "Câu nhập: “chiều 3h cafe”", "chiều 3h cafe", null, "15:00", "chiều cafe", null);

    [Fact(DisplayName = "U08-30 'tối 7h30' đổi thành 19:30 → giờ: 19:30; Nội dung: “tối nhau”; Chi phí: không có")]
    public void U08_30() => Kiem("U08-30", "Câu nhập: “tối 7h30 nhau”", "tối 7h30 nhau", null, "19:30", "tối nhau", null);

    [Fact(DisplayName = "U08-31 12h không cộng thêm 12 → giờ: 12:00; Nội dung: “trưa”; Chi phí: không có")]
    public void U08_31() => Kiem("U08-31", "Câu nhập: “12h trưa”", "12h trưa", null, "12:00", "trưa", null);

    [Fact(DisplayName = "U08-32 Chỉ có từ 'sáng' trong câu → giờ: 08:00; Nội dung: “sáng cafe”; Chi phí: không có")]
    public void U08_32() => Kiem("U08-32", "Câu nhập: “sáng cafe”", "sáng cafe", null, "08:00", "sáng cafe", null);

    [Fact(DisplayName = "U08-33 Không có giờ: dùng buổi mặc định 'chiều' → giờ: 15:00; Nội dung: “cafe”; Chi phí: không có")]
    public void U08_33() => Kiem("U08-33", "Câu nhập: “cafe”; Buổi mặc định: chiều", "cafe", "chiều", "15:00", "cafe", null);

    [Fact(DisplayName = "U08-34 Có giờ rõ ràng thì bỏ qua buổi mặc định → giờ: 09:00; Nội dung: “cafe”; Chi phí: không có")]
    public void U08_34() => Kiem("U08-34", "Câu nhập: “9h cafe”; Buổi mặc định: tối", "9h cafe", "tối", "09:00", "cafe", null);

    [Fact(DisplayName = "U08-35 Chuỗi rỗng → báo lỗi nghiệp vụ (BusinessException)")]
    public void U08_35() => KiemLoi("U08-35", "Câu nhập: (rỗng)", "");

    [Fact(DisplayName = "U08-36 Giá trị null → báo lỗi nghiệp vụ (BusinessException)")]
    public void U08_36() => KiemLoi("U08-36", "Câu nhập: (không có)", null);

    [Fact(DisplayName = "U08-37 Chỉ có khoảng trắng → báo lỗi nghiệp vụ (BusinessException)")]
    public void U08_37() => KiemLoi("U08-37", "Câu nhập: (chỉ có khoảng trắng)", "   ");

    [Fact(DisplayName = "U08-38 Chỉ có giờ, thiếu tên hạng mục → báo lỗi nghiệp vụ (BusinessException)")]
    public void U08_38() => KiemLoi("U08-38", "Câu nhập: “9h”", "9h");

    [Fact(DisplayName = "U08-39 Chỉ có chi phí, thiếu tên hạng mục → báo lỗi nghiệp vụ (BusinessException)")]
    public void U08_39() => KiemLoi("U08-39", "Câu nhập: “50k”", "50k");

    [Fact(DisplayName = "U08-40 Chỉ có ký tự phân cách → báo lỗi nghiệp vụ (BusinessException)")]
    public void U08_40() => KiemLoi("U08-40", "Câu nhập: “- , ;”", "- , ;");

    [Fact(DisplayName = "U08-41 Chi phí vượt 1 tỷ (1001tr) → báo lỗi nghiệp vụ (BusinessException)")]
    public void U08_41() => KiemLoi("U08-41", "Câu nhập: “an 1001tr”", "an 1001tr");

    [Fact(DisplayName = "U08-42 Biên: đúng 400 ký tự → hợp lệ; nội dung còn 300 ký tự")]
    public void U08_42() => KiemDoDai("U08-42", "Câu nhập dài 400 ký tự", 400, false, 300);

    [Fact(DisplayName = "U08-43 Biên: 401 ký tự → bị chặn (BusinessException)")]
    public void U08_43() => KiemDoDai("U08-43", "Câu nhập dài 401 ký tự", 401, true, 0);
}
