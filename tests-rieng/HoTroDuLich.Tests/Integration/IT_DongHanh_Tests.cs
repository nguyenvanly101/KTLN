using System.Runtime.ExceptionServices;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.Integration;

/// <summary>
/// IT_DH - Tich hop nhom Tim ban dong hanh (Bottom-up): CongBoNhuCauService + KetNoiDongHanhService + CSDL LocalDB.
/// Moi ca tu tao tai khoan rieng bang DangKyAsync that. Moi ham ho tro mo va dong phien cua chinh no
/// (MoPhien moi ghi de nguoi dung hien tai cua phien truoc, nen khong giu phien mo khi goi ham ho tro khac).
/// Chay mot ca de xem tung buoc: dotnet test --filter "DisplayName~IT_DH_012" --logger "console;verbosity=detailed"
/// </summary>
[Collection("TichHop")]
public class IT_DongHanh_Tests(TichHopFixture env, ITestOutputHelper log)
{
    private const string Khach = "KHACH_DU_LICH";
    private readonly List<string> _ketQua = new();
    private readonly List<string> _csdl = new();

    // In từng bước ra màn hình; ghi nhớ dòng [Ket qua] và [CSDL] để tổng hợp thành "Thực tế" ở cuối ca.
    private void B(string buoc)
    {
        log.WriteLine(buoc);
        if (buoc.StartsWith("[Ket qua]")) _ketQua.Add(buoc["[Ket qua]".Length..].Trim());
        else if (buoc.StartsWith("[CSDL]")) _csdl.Add(buoc["[CSDL]".Length..].Trim());
    }

    /// <summary>Chạy các phép kiểm của ca, rồi in Mong đợi / Thực tế / So sánh; ca sai vẫn báo lỗi như thường.</summary>
    private async Task KetLuan(string mongDoi, Func<Task> kiem)
    {
        Exception? loi = null;
        try { await kiem(); } catch (Exception e) { loi = e; }
        var thucTe = string.Join(" | ", _ketQua.Count > 0 ? _ketQua : _csdl);
        if (loi != null) thucTe += (thucTe == "" ? "" : " | ") + "LỖI: " + loi.Message.Split('\n')[0].Trim();
        else if (thucTe == "") thucTe = "đạt các điều kiện kiểm tra";
        log.WriteLine("Mong đợi     : " + mongDoi);
        log.WriteLine("Thực tế      : " + thucTe);
        log.WriteLine("So sánh      : " + (loi == null ? "KHỚP" : "KHÁC"));
        if (loi != null) ExceptionDispatchInfo.Capture(loi).Throw();
    }

    private static async Task<BusinessException> BatLoi(string maCa, Func<Task> viec)
    {
        var loi = await Record.ExceptionAsync(viec);
        Assert.True(loi is BusinessException, $"[{maCa}] mong doi BusinessException, thuc te {(loi == null ? "khong co ngoai le" : loi.GetType().Name)}");
        return (BusinessException)loi!;
    }

    private DateOnly HomNay()
    {
        using var p = env.MoPhien();
        return p.Dich<IDongHo>().HomNay;
    }

    private async Task<long> TaoTaiKhoan()
    {
        var email = $"it{Guid.NewGuid():N}@test.vn";
        using var p = env.MoPhien();
        await p.Dich<IDangKyService>().DangKyAsync(new RegisterInput
        {
            Email = email, Password = "Matkhau123", ConfirmPassword = "Matkhau123", Name = "Nguoi Kiem Thu", Role = Khach,
        });
        return (await p.Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.Email == email)).MaTaiKhoan;
    }

    private NeedInput NhuCauMau(string privacy = "CongKhai") => new()
    {
        Destination = "Da Lat", Content = "Tim ban di Da Lat cuoi tuan",
        Start = HomNay().AddDays(10), End = HomNay().AddDays(15), Budget = 3_000_000, Privacy = privacy,
    };

    private async Task CongBo(long taiKhoan, NeedInput input)
    {
        using var p = env.MoPhien(taiKhoan, Khach);
        await p.Dich<ICongBoNhuCauService>().CongBoAsync(input);
    }

    private async Task<NhuCauDongHanh> NhuCauMoiNhat(long taiKhoan)
    {
        using var p = env.MoPhien();
        return await p.Db.NhuCauDongHanh.AsNoTracking().Where(x => x.MaTaiKhoan == taiKhoan).OrderByDescending(x => x.MaNhuCau).FirstAsync();
    }

    private async Task<int> DemNhuCau(long taiKhoan)
    {
        using var p = env.MoPhien();
        return await p.Db.NhuCauDongHanh.CountAsync(x => x.MaTaiKhoan == taiKhoan);
    }

    private async Task<long> CongBoVaLayMa(long taiKhoan, string privacy = "CongKhai")
    {
        await CongBo(taiKhoan, NhuCauMau(privacy));
        return (await NhuCauMoiNhat(taiKhoan)).MaNhuCau;
    }

    private async Task Gui(long nguoiGui, long maNhuCau, string loiGioiThieu = "Xin chao, minh cung di Da Lat")
    {
        using var p = env.MoPhien(nguoiGui, Khach);
        await p.Dich<IKetNoiDongHanhService>().GuiDeNghiAsync(new CommandInput { Id = maNhuCau, Text = loiGioiThieu });
    }

    private async Task<DeNghiKetNoiDongHanh> DeNghiMoiNhat(long maNhuCau)
    {
        using var p = env.MoPhien();
        return await p.Db.DeNghiKetNoiDongHanh.AsNoTracking().Where(x => x.MaNhuCau == maNhuCau).OrderByDescending(x => x.MaDeNghi).FirstAsync();
    }

    private async Task<int> DemDeNghi(long maNhuCau)
    {
        using var p = env.MoPhien();
        return await p.Db.DeNghiKetNoiDongHanh.CountAsync(x => x.MaNhuCau == maNhuCau);
    }

    private async Task<int> DemThongBao(long nguoiNhan, string loai)
    {
        using var p = env.MoPhien();
        return await p.Db.ThongBao.CountAsync(x => x.MaNguoiNhan == nguoiNhan && x.LoaiThongBao == loai);
    }

    private async Task PhanHoi(long nguoiPhanHoi, long maDeNghi, string quyetDinh)
    {
        string phienBan;
        using (var p = env.MoPhien())   // doc phien ban truoc khi mo phien dang nhap
            phienBan = NghiepVuService.Token((await p.Db.DeNghiKetNoiDongHanh.AsNoTracking().SingleAsync(x => x.MaDeNghi == maDeNghi)).RowVersion);
        using (var p = env.MoPhien(nguoiPhanHoi, Khach))
            await p.Dich<IKetNoiDongHanhService>().PhanHoiAsync(new CommandInput { Id = maDeNghi, Version = phienBan, Decision = quyetDinh });
    }

    // ---------------------------------------------------------------- Cong bo nhu cau

    [Fact(DisplayName = "IT_DH_001 Công bố nhu cầu hợp lệ rồi xem danh sách → danh sách có nhu cầu, trạng thái Đang công bố, các trường đúng")]
    public async Task CongBo_XemDanhSach()
    {
        log.WriteLine("Dữ liệu vào  : Đà Lạt, bắt đầu sau 10 ngày, kết thúc sau 15 ngày, ngân sách 3.000.000, Privacy CongKhai");
        var chu = await TaoTaiKhoan();
        var input = NhuCauMau();
        B($"[Ham 1] CongBoAsync(Da Lat, {input.Start} -> {input.End}, ngan sach 3.000.000, CongKhai)");
        await CongBo(chu, input);
        B("[Ham 2] DanhSachCuaToiAsync()");
        List<NhuCauDongHanh> ds;
        using (var p = env.MoPhien(chu, Khach))
            ds = await p.Dich<ICongBoNhuCauService>().DanhSachCuaToiAsync();
        B($"[Ket qua] {ds.Count} nhu cau; dau tien: {ds[0].DiemDen}, {ds[0].TrangThaiCongBo}, ngan sach {ds[0].NganSachDuKien}");
        await KetLuan("danh sách có nhu cầu, trạng thái Đang công bố, các trường đúng", async () =>
        {
        Assert.True(ds.Count == 1, $"[IT_DH_001] so nhu cau: mong doi 1, thuc te {ds.Count}");
        Assert.True(ds[0].TrangThaiCongBo == TrangThaiNhuCau.DangCongBo, $"[IT_DH_001] trang thai: mong doi DangCongBo, thuc te {ds[0].TrangThaiCongBo}");
        Assert.True(ds[0].DiemDen == "Da Lat" && ds[0].NganSachDuKien == 3_000_000 && ds[0].NgayBatDau == input.Start && ds[0].PhamViChiaSe == PhamViChiaSe.CongKhai, "[IT_DH_001] cac truong da luu khong khop");
        });
    }

    [Fact(DisplayName = "IT_DH_002 Ngày bắt đầu trong quá khứ → lỗi 0302-01; không có bản ghi mới")]
    public async Task CongBo_NgayQuaKhu()
    {
        log.WriteLine("Dữ liệu vào  : Start = hôm qua");
        var chu = await TaoTaiKhoan();
        var input = NhuCauMau();
        input.Start = HomNay().AddDays(-1);
        B($"[Ham 1] CongBoAsync(Start={input.Start} la hom qua)");
        var loi = await BatLoi("IT_DH_002", () => CongBo(chu, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0302-01; không có bản ghi mới", async () =>
        {
        Assert.True(loi.Code == "0302-01", $"[IT_DH_002] ma loi: mong doi 0302-01, thuc te {loi.Code}");
        Assert.True(await DemNhuCau(chu) == 0, "[IT_DH_002] khong duoc co ban ghi moi");
        });
    }

    [Fact(DisplayName = "IT_DH_003 Ngày kết thúc trước ngày bắt đầu → lỗi 0302-01")]
    public async Task CongBo_NgayKetThucTruoc()
    {
        log.WriteLine("Dữ liệu vào  : End = Start − 1 ngày");
        var chu = await TaoTaiKhoan();
        var input = NhuCauMau();
        input.End = input.Start.AddDays(-1);
        B($"[Ham 1] CongBoAsync(Start={input.Start}, End={input.End})");
        var loi = await BatLoi("IT_DH_003", () => CongBo(chu, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0302-01", async () =>
        {
        Assert.True(loi.Code == "0302-01", $"[IT_DH_003] ma loi: mong doi 0302-01, thuc te {loi.Code}");
        Assert.True(await DemNhuCau(chu) == 0, "[IT_DH_003] khong duoc co ban ghi moi");
        });
    }

    [Fact(DisplayName = "IT_DH_004 Phạm vi chia sẻ không có trong danh sách → lỗi 0302-01")]
    public async Task CongBo_PhamViSai()
    {
        log.WriteLine("Dữ liệu vào  : Privacy = KhongCo");
        var chu = await TaoTaiKhoan();
        B("[Ham 1] CongBoAsync(Privacy = KhongCo)");
        var loi = await BatLoi("IT_DH_004", () => CongBo(chu, NhuCauMau("KhongCo")));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0302-01", async () =>
        {
        Assert.True(loi.Code == "0302-01", $"[IT_DH_004] ma loi: mong doi 0302-01, thuc te {loi.Code}");
        Assert.True(await DemNhuCau(chu) == 0, "[IT_DH_004] khong duoc co ban ghi moi");
        });
    }

    [Fact(DisplayName = "IT_DH_005 Hình thức đi không thuộc danh mục → lỗi 0302-01 (U06)")]
    public async Task CongBo_HinhThucSai()
    {
        log.WriteLine("Dữ liệu vào  : Style = Bay (không phải TuTuc, Phuot, NghiDuong, Khac)");
        var chu = await TaoTaiKhoan();
        var input = NhuCauMau();
        input.Style = "Bay";
        B("[Ham 1] CongBoAsync(Style = Bay)");
        var loi = await BatLoi("IT_DH_005", () => CongBo(chu, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0302-01 (U06)", async () =>
        {
        Assert.True(loi.Code == "0302-01", $"[IT_DH_005] ma loi: mong doi 0302-01, thuc te {loi.Code}");
        Assert.True(await DemNhuCau(chu) == 0, "[IT_DH_005] khong duoc co ban ghi moi");
        });
    }

    [Fact(DisplayName = "IT_DH_006 Hình thức đi viết tiếng Việt được chuẩn hóa → lưu là Phuot (U06)")]
    public async Task CongBo_ChuanHoaHinhThuc()
    {
        log.WriteLine("Dữ liệu vào  : Style = \"Phượt\"");
        var chu = await TaoTaiKhoan();
        var input = NhuCauMau();
        input.Style = "Phượt";
        B("[Ham 1] CongBoAsync(Style = \"Phượt\")");
        await CongBo(chu, input);
        B("[Ham 2] DanhSachCuaToiAsync()");
        List<NhuCauDongHanh> ds;
        using (var p = env.MoPhien(chu, Khach))
            ds = await p.Dich<ICongBoNhuCauService>().DanhSachCuaToiAsync();
        B($"[Ket qua] HinhThucDi da luu = {ds[0].HinhThucDi}");
        await KetLuan("lưu là Phuot (U06)", async () =>
        {
        Assert.True(ds[0].HinhThucDi == "Phuot", $"[IT_DH_006] hinh thuc di: mong doi Phuot, thuc te {ds[0].HinhThucDi}");
        });
    }

    [Fact(DisplayName = "IT_DH_007 Công bố rồi mở biểu mẫu và sửa lại → dữ liệu mới được lưu; không có bản ghi thứ hai")]
    public async Task CongBo_MoBieuMauSuaLai()
    {
        log.WriteLine("Dữ liệu vào  : Công bố, mở biểu mẫu, đổi Destination, công bố lại với Version vừa mở");
        var chu = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        B($"[Ham 1] CongBoAsync -> MaNhuCau={ma}");
        NeedInput bieuMau;
        B("[Ham 2] MoBieuMauAsync(ma)");
        using (var p = env.MoPhien(chu, Khach))
            bieuMau = await p.Dich<ICongBoNhuCauService>().MoBieuMauAsync(ma);
        bieuMau.Destination = "Nha Trang";
        B("[Ham 3] CongBoAsync(Destination = Nha Trang, Version vua mo)");
        await CongBo(chu, bieuMau);
        var n = await NhuCauMoiNhat(chu);
        B($"[CSDL]  DiemDen={n.DiemDen}; so ban ghi = {await DemNhuCau(chu)}");
        await KetLuan("dữ liệu mới được lưu; không có bản ghi thứ hai", async () =>
        {
        Assert.True(n.DiemDen == "Nha Trang", $"[IT_DH_007] diem den: mong doi Nha Trang, thuc te {n.DiemDen}");
        Assert.True(await DemNhuCau(chu) == 1, "[IT_DH_007] khong duoc tao ban ghi thu hai");
        });
    }

    [Fact(DisplayName = "IT_DH_008 Sửa bằng phiên bản cũ → lần 2 lỗi trạng thái 409")]
    public async Task CongBo_PhienBanCu()
    {
        log.WriteLine("Dữ liệu vào  : Công bố, sửa lần 1, sửa lần 2 vẫn dùng Version ban đầu");
        var chu = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        NeedInput bieuMau;
        using (var p = env.MoPhien(chu, Khach))
            bieuMau = await p.Dich<ICongBoNhuCauService>().MoBieuMauAsync(ma);
        B($"[Ham 1] CongBoAsync lan 1 voi Version={bieuMau.Version}");
        bieuMau.Destination = "Nha Trang";
        await CongBo(chu, bieuMau);
        B("[Ham 2] CongBoAsync lan 2 van dung Version ban dau");
        bieuMau.Destination = "Hue";
        var loi = await BatLoi("IT_DH_008", () => CongBo(chu, bieuMau));
        var n = await NhuCauMoiNhat(chu);
        B($"[Ket qua] Status={loi.Status}; CSDL DiemDen={n.DiemDen}");
        await KetLuan("lần 2 lỗi trạng thái 409", async () =>
        {
        Assert.True(loi.Status == 409, $"[IT_DH_008] trang thai: mong doi 409, thuc te {loi.Status}");
        Assert.True(n.DiemDen == "Nha Trang", $"[IT_DH_008] diem den phai giu Nha Trang, thuc te {n.DiemDen}");
        });
    }

    [Fact(DisplayName = "IT_DH_009 Dừng công bố thì người khác không thấy nữa → người xem khác không còn thấy nhu cầu")]
    public async Task DungCongBo_NguoiKhacKhongThay()
    {
        log.WriteLine("Dữ liệu vào  : Công bố CongKhai, dừng công bố");
        var chu = await TaoTaiKhoan();
        var nguoiXem = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        B($"[Ham 1] CongBoAsync (CongKhai) -> MaNhuCau={ma}");
        bool thayTruoc;
        using (var p = env.MoPhien(nguoiXem, Khach))
            thayTruoc = await p.Dich<ICongBoNhuCauService>().NguoiXemThayDuoc().AnyAsync(x => x.MaNhuCau == ma);
        B($"[Kiem tra] nguoi xem thay nhu cau truoc khi dung = {thayTruoc}");

        string phienBan;
        using (var p = env.MoPhien())
            phienBan = NghiepVuService.Token((await p.Db.NhuCauDongHanh.AsNoTracking().SingleAsync(x => x.MaNhuCau == ma)).RowVersion);
        B("[Ham 2] DungCongBoAsync(ma) boi chu nhu cau");
        using (var p = env.MoPhien(chu, Khach))
            await p.Dich<ICongBoNhuCauService>().DungCongBoAsync(new CommandInput { Id = ma, Version = phienBan });

        bool thaySau;
        using (var p = env.MoPhien(nguoiXem, Khach))
            thaySau = await p.Dich<ICongBoNhuCauService>().NguoiXemThayDuoc().AnyAsync(x => x.MaNhuCau == ma);
        B($"[Ket qua] nguoi xem thay nhu cau sau khi dung = {thaySau}");
        await KetLuan("người xem khác không còn thấy nhu cầu", async () =>
        {
        Assert.True(thayTruoc, "[IT_DH_009] truoc khi dung, nguoi xem phai thay nhu cau");
        Assert.True(!thaySau, "[IT_DH_009] sau khi dung cong bo, nguoi xem khong duoc thay nhu cau");
        });
    }

    // ---------------------------------------------------------------- Gui de nghi ket noi

    [Fact(DisplayName = "IT_DH_010 Gửi đề nghị hợp lệ rồi xem → đề nghị Chờ phản hồi; chủ nhu cầu nhận thông báo DeNghiKetNoiMoi")]
    public async Task GuiDeNghi_Xem()
    {
        log.WriteLine("Dữ liệu vào  : Người gửi khác chủ nhu cầu, lời giới thiệu 100 ký tự");
        var chu = await TaoTaiKhoan();
        var nguoiGui = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        var loiGioiThieu = new string('a', 100);
        B($"[Ham 1] GuiDeNghiAsync(nhu cau {ma}, loi gioi thieu 100 ky tu) boi nguoi khac chu");
        await Gui(nguoiGui, ma, loiGioiThieu);
        var dn = await DeNghiMoiNhat(ma);
        B($"[Ham 2] XemDeNghiAsync({dn.MaDeNghi})");
        DeNghiKetNoiDongHanh xem;
        using (var p = env.MoPhien(nguoiGui, Khach))
            xem = await p.Dich<IKetNoiDongHanhService>().XemDeNghiAsync(dn.MaDeNghi);
        var thongBao = await DemThongBao(chu, "DeNghiKetNoiMoi");
        B($"[Ket qua] TrangThai={xem.TrangThai}; thong bao DeNghiKetNoiMoi cua chu = {thongBao}");
        await KetLuan("đề nghị Chờ phản hồi; chủ nhu cầu nhận thông báo DeNghiKetNoiMoi", async () =>
        {
        Assert.True(xem.TrangThai == TrangThaiDeNghiKetNoi.ChoPhanHoi, $"[IT_DH_010] trang thai: mong doi ChoPhanHoi, thuc te {xem.TrangThai}");
        Assert.True(xem.LoiGioiThieu == loiGioiThieu, "[IT_DH_010] loi gioi thieu khong khop");
        Assert.True(thongBao == 1, $"[IT_DH_010] chu nhu cau phai nhan 1 thong bao, thuc te {thongBao}");
        });
    }

    [Fact(DisplayName = "IT_DH_011 Gửi cho nhu cầu của chính mình → lỗi 0401-02")]
    public async Task GuiDeNghi_ChoChinhMinh()
    {
        log.WriteLine("Dữ liệu vào  : Người gửi là chủ nhu cầu");
        var chu = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        B("[Ham 1] GuiDeNghiAsync(nhu cau cua chinh nguoi gui)");
        var loi = await BatLoi("IT_DH_011", () => Gui(chu, ma));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0401-02", async () =>
        {
        Assert.True(loi.Code == "0401-02", $"[IT_DH_011] ma loi: mong doi 0401-02, thuc te {loi.Code}");
        Assert.True(await DemDeNghi(ma) == 0, "[IT_DH_011] khong duoc co de nghi moi");
        });
    }

    [Fact(DisplayName = "IT_DH_012 Gửi lần hai khi đang chờ phản hồi → lần hai lỗi 0401-03; CSDL chỉ có một đề nghị")]
    public async Task GuiDeNghi_LanHai()
    {
        log.WriteLine("Dữ liệu vào  : Hai lần cùng nhu cầu");
        var chu = await TaoTaiKhoan();
        var nguoiGui = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        B("[Ham 1] GuiDeNghiAsync lan 1");
        await Gui(nguoiGui, ma);
        B("[Ham 2] GuiDeNghiAsync lan 2 (de nghi cu van ChoPhanHoi)");
        var loi = await BatLoi("IT_DH_012", () => Gui(nguoiGui, ma));
        var dem = await DemDeNghi(ma);
        B($"[Ket qua] Code={loi.Code}; CSDL co {dem} de nghi");
        await KetLuan("lần hai lỗi 0401-03; CSDL chỉ có một đề nghị", async () =>
        {
        Assert.True(loi.Code == "0401-03", $"[IT_DH_012] ma loi: mong doi 0401-03, thuc te {loi.Code}");
        Assert.True(dem == 1, $"[IT_DH_012] CSDL chi duoc co 1 de nghi, thuc te {dem}");
        });
    }

    [Fact(DisplayName = "IT_DH_013 Nhu cầu không còn công bố → lỗi 0401-01")]
    public async Task GuiDeNghi_NhuCauDaDung()
    {
        log.WriteLine("Dữ liệu vào  : Nhu cầu đã dừng công bố");
        var chu = await TaoTaiKhoan();
        var nguoiGui = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        string phienBan;
        using (var p = env.MoPhien())
            phienBan = NghiepVuService.Token((await p.Db.NhuCauDongHanh.AsNoTracking().SingleAsync(x => x.MaNhuCau == ma)).RowVersion);
        B("[Ham 1] DungCongBoAsync(ma)");
        using (var p = env.MoPhien(chu, Khach))
            await p.Dich<ICongBoNhuCauService>().DungCongBoAsync(new CommandInput { Id = ma, Version = phienBan });
        B("[Ham 2] GuiDeNghiAsync(ma)");
        var loi = await BatLoi("IT_DH_013", () => Gui(nguoiGui, ma));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0401-01", async () =>
        {
        Assert.True(loi.Code == "0401-01", $"[IT_DH_013] ma loi: mong doi 0401-01, thuc te {loi.Code}");
        Assert.True(await DemDeNghi(ma) == 0, "[IT_DH_013] khong duoc co de nghi moi");
        });
    }

    [Fact(DisplayName = "IT_DH_014 Lời giới thiệu 2001 ký tự (website cho tối đa 2000) → lỗi trạng thái 400; không có đề nghị mới")]
    public async Task GuiDeNghi_LoiGioiThieuQuaDai()
    {
        log.WriteLine("Dữ liệu vào  : Text = 2001 ký tự (giới hạn của website: 1 đến 2000 ký tự)");
        var chu = await TaoTaiKhoan();
        var nguoiGui = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        B("[Ham 1] GuiDeNghiAsync(Text = 2001 ky tu)");
        var loi = await BatLoi("IT_DH_014", () => Gui(nguoiGui, ma, new string('a', 2001)));
        B($"[Ket qua] Status={loi.Status}");
        await KetLuan("lỗi trạng thái 400; không có đề nghị mới", async () =>
        {
        Assert.True(loi.Status == 400, $"[IT_DH_014] trang thai: mong doi 400, thuc te {loi.Status}");
        Assert.True(await DemDeNghi(ma) == 0, "[IT_DH_014] khong duoc co de nghi moi");
        });
    }

    [Fact(DisplayName = "IT_DH_015 Chủ nhu cầu thấy đề nghị trong danh sách → danh sách của chủ nhu cầu có đề nghị đó")]
    public async Task DanhSach_ChuNhuCau()
    {
        log.WriteLine("Dữ liệu vào  : Gửi đề nghị rồi chủ nhu cầu mở danh sách");
        var chu = await TaoTaiKhoan();
        var nguoiGui = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        B("[Ham 1] GuiDeNghiAsync boi nguoi gui");
        await Gui(nguoiGui, ma);
        B("[Ham 2] DanhSachAsync() boi chu nhu cau");
        List<DeNghiKetNoiDongHanh> ds;
        using (var p = env.MoPhien(chu, Khach))
            ds = await p.Dich<IKetNoiDongHanhService>().DanhSachAsync();
        B($"[Ket qua] {ds.Count} de nghi; nguoi gui dau tien = {ds.FirstOrDefault()?.MaNguoiGui}");
        await KetLuan("danh sách của chủ nhu cầu có đề nghị đó", async () =>
        {
        Assert.True(ds.Count == 1, $"[IT_DH_015] so de nghi: mong doi 1, thuc te {ds.Count}");
        Assert.True(ds[0].MaNhuCau == ma && ds[0].MaNguoiGui == nguoiGui, "[IT_DH_015] de nghi trong danh sach khong khop nhu cau hoac nguoi gui");
        });
    }

    // ---------------------------------------------------------------- Phan hoi de nghi

    [Fact(DisplayName = "IT_DH_016 Chủ nhu cầu chấp nhận đề nghị → trạng thái Đã chấp nhận; người gửi nhận thông báo DeNghiDuocChapNhan")]
    public async Task PhanHoi_ChapNhan()
    {
        log.WriteLine("Dữ liệu vào  : Decision = DaChapNhan");
        var chu = await TaoTaiKhoan();
        var nguoiGui = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        await Gui(nguoiGui, ma);
        var dn = await DeNghiMoiNhat(ma);
        B($"[Ham 1] GuiDeNghiAsync -> MaDeNghi={dn.MaDeNghi}");
        B("[Ham 2] PhanHoiAsync(Decision=DaChapNhan) boi chu nhu cau");
        await PhanHoi(chu, dn.MaDeNghi, "DaChapNhan");
        var sau = await DeNghiMoiNhat(ma);
        var thongBao = await DemThongBao(nguoiGui, "DeNghiDuocChapNhan");
        B($"[CSDL]  TrangThai={sau.TrangThai}; thong bao DeNghiDuocChapNhan cua nguoi gui = {thongBao}");
        await KetLuan("trạng thái Đã chấp nhận; người gửi nhận thông báo DeNghiDuocChapNhan", async () =>
        {
        Assert.True(sau.TrangThai == TrangThaiDeNghiKetNoi.DaChapNhan, $"[IT_DH_016] trang thai: mong doi DaChapNhan, thuc te {sau.TrangThai}");
        Assert.True(sau.ThoiDiemPhanHoi != null, "[IT_DH_016] phai ghi thoi diem phan hoi");
        Assert.True(thongBao == 1, $"[IT_DH_016] nguoi gui phai nhan 1 thong bao, thuc te {thongBao}");
        });
    }

    [Fact(DisplayName = "IT_DH_017 Người gửi tự chấp nhận đề nghị của mình → lỗi 0401-06")]
    public async Task PhanHoi_NguoiGuiTuChapNhan()
    {
        log.WriteLine("Dữ liệu vào  : Người gửi phản hồi DaChapNhan");
        var chu = await TaoTaiKhoan();
        var nguoiGui = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        await Gui(nguoiGui, ma);
        var dn = await DeNghiMoiNhat(ma);
        B("[Ham 2] PhanHoiAsync(Decision=DaChapNhan) boi chinh nguoi gui");
        var loi = await BatLoi("IT_DH_017", () => PhanHoi(nguoiGui, dn.MaDeNghi, "DaChapNhan"));
        var sau = await DeNghiMoiNhat(ma);
        B($"[Ket qua] Code={loi.Code}; CSDL TrangThai={sau.TrangThai}");
        await KetLuan("lỗi 0401-06", async () =>
        {
        Assert.True(loi.Code == "0401-06", $"[IT_DH_017] ma loi: mong doi 0401-06, thuc te {loi.Code}");
        Assert.True(sau.TrangThai == TrangThaiDeNghiKetNoi.ChoPhanHoi, $"[IT_DH_017] de nghi phai giu ChoPhanHoi, thuc te {sau.TrangThai}");
        });
    }

    [Fact(DisplayName = "IT_DH_018 Phản hồi lần hai cho đề nghị đã xử lý → lần hai lỗi 0401-07")]
    public async Task PhanHoi_LanHai()
    {
        log.WriteLine("Dữ liệu vào  : Chấp nhận rồi từ chối lại");
        var chu = await TaoTaiKhoan();
        var nguoiGui = await TaoTaiKhoan();
        var ma = await CongBoVaLayMa(chu);
        await Gui(nguoiGui, ma);
        var dn = await DeNghiMoiNhat(ma);
        B("[Ham 1] PhanHoiAsync(DaChapNhan) lan 1");
        await PhanHoi(chu, dn.MaDeNghi, "DaChapNhan");
        B("[Ham 2] PhanHoiAsync(TuChoi) lan 2 voi phien ban moi nhat");
        var loi = await BatLoi("IT_DH_018", () => PhanHoi(chu, dn.MaDeNghi, "TuChoi"));
        var sau = await DeNghiMoiNhat(ma);
        B($"[Ket qua] Code={loi.Code}; CSDL TrangThai={sau.TrangThai}");
        await KetLuan("lần hai lỗi 0401-07", async () =>
        {
        Assert.True(loi.Code == "0401-07", $"[IT_DH_018] ma loi: mong doi 0401-07, thuc te {loi.Code}");
        Assert.True(sau.TrangThai == TrangThaiDeNghiKetNoi.DaChapNhan, $"[IT_DH_018] trang thai phai giu DaChapNhan, thuc te {sau.TrangThai}");
        });
    }
}
