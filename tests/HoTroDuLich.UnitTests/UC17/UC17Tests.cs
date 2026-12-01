using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC17;

public abstract class CaUC17(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!, TkNcc = null!;
    protected NhaCungCapDichVu Ncc = null!;
    protected DichVuDuLich Dv = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); TkNcc = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); Ncc = D.NhaCungCap(taiKhoan: TkNcc); Dv = D.DichVu(Ncc);
        await Luu(); DangNhap(Khach);
    }
    protected Task<YeuCauDatDichVu> Doc(long id) => Db.YeuCauDatDichVu.AsNoTracking().SingleAsync(x => x.MaYeuCau == id);
    protected static string AnhChup(YeuCauDatDichVu y) => $"{y.TrangThai}|{y.PhienBan}|{y.LyDo}|{y.NgayBatDau}|{y.NgayKetThuc}|{y.SoNguoi}|{y.SoLuong}|{y.GhiChu}|{y.MaKeHoach}|{y.DieuKienDeXuat}";
    protected async Task<string> RowVersion(long id) => NghiepVuService.Token((await Doc(id)).RowVersion);
}

/// <summary>DichVuDuLich.kiemTraDangTiepNhan – bảng 4.366 → QuanLyDichVuService.DangTiepNhan.</summary>
public sealed class DichVuDuLichTests(MoiTruongKiemThu mt) : CaUC17(mt)
{
    async Task<DichVuDuLich> DichVuCoCoSo(string trangThaiCoSo = "Approved", TrangThaiTiepNhan tiepNhan = TrangThaiTiepNhan.TiepNhan, TrangThaiCongBo congBo = TrangThaiCongBo.DaDuyet)
    {
        var dv = D.DichVu(Ncc, congBo: congBo); var cs = D.CoSo(Ncc, trangThai: trangThaiCoSo);
        await Db.SaveChangesAsync();
        dv.TrangThaiTiepNhan = tiepNhan;
        Db.Add(new DichVuCoSo { ServiceId = dv.MaDichVu, BranchId = cs.Id });
        await Luu();
        return dv;
    }

    [Fact, Trait("MaCa", "UT-UC17-4.366-KT1")]
    public async Task KiemTraDangTiepNhan_KT1() => Assert.True(await Lay<IDichVu>().DangTiepNhan((await DichVuCoCoSo()).MaDichVu));

    [Fact, Trait("MaCa", "UT-UC17-4.366-KT2")]
    public async Task KiemTraDangTiepNhan_KT2()
    {
        var khongTiepNhan = await DichVuCoCoSo(tiepNhan: TrangThaiTiepNhan.KhongTiepNhanMoi);
        var chuaCongBo = await DichVuCoCoSo(congBo: TrangThaiCongBo.ChoDuyet);
        var coSoChuaCongBo = await DichVuCoCoSo(trangThaiCoSo: "Pending");
        Assert.False(await Lay<IDichVu>().DangTiepNhan(khongTiepNhan.MaDichVu), "dịch vụ không tiếp nhận");
        Assert.False(await Lay<IDichVu>().DangTiepNhan(chuaCongBo.MaDichVu), "dịch vụ chưa công bố");
        Assert.False(await Lay<IDichVu>().DangTiepNhan(coSoChuaCongBo.MaDichVu), "không có cơ sở phục vụ đang công bố");
    }
}

/// <summary>CoSoDichVu.layCoSoPhucVu – bảng 4.367 → BranchService.ServiceBranches.</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaUC17(mt)
{
    async Task<CoSoDichVu> Gan(DichVuDuLich dv, string trangThai = "Approved", NhaCungCapDichVu? chu = null)
    {
        var cs = D.CoSo(chu ?? Ncc, trangThai: trangThai); await Db.SaveChangesAsync();
        Db.Add(new DichVuCoSo { ServiceId = dv.MaDichVu, BranchId = cs.Id }); await Db.SaveChangesAsync();
        return cs;
    }

    [Fact, Trait("MaCa", "UT-UC17-4.367-KT1")]
    public async Task LayCoSoPhucVu_KT1()
    {
        var a = await Gan(Dv); var b = await Gan(Dv); Db.ChangeTracker.Clear(); DangNhap(TkNcc);
        Assert.Equal(new[] { a.Id, b.Id }.Order(), (await Lay<BranchService>().ServiceBranches(Dv.MaDichVu)).Order());
    }

    [Fact, Trait("MaCa", "UT-UC17-4.367-KT2")]
    public async Task LayCoSoPhucVu_KT2()
    {
        var doiChung = await Gan(Dv); await Gan(Dv, trangThai: "Pending"); await Gan(D.DichVu(Ncc));
        Db.ChangeTracker.Clear(); DangNhap(TkNcc);
        Assert.Equal(new[] { doiChung.Id }, await Lay<BranchService>().ServiceBranches(Dv.MaDichVu));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.367-KT3")]
    public async Task LayCoSoPhucVu_KT3()
    {
        DangNhap(TkNcc);
        Assert.Empty(await Lay<BranchService>().ServiceBranches(Dv.MaDichVu));
    }
}

/// <summary>YeuCauDichVuService – hàm thuần (bảng 4.368, 4.369, 4.382).</summary>
public sealed class YeuCauDichVuServiceTests(MoiTruongKiemThu mt) : CaUC17(mt)
{
    static decimal? Estimate(decimal? gia, int soLuong) =>
        (decimal?)typeof(ChatService).GetMethod("Estimate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, [gia, null, 1, soLuong, new DateOnly(2027, 6, 15), null]);

    // ---- 4.368 tinhThanhTien → ChatService.Estimate (static)
    [Fact, Trait("MaCa", "UT-UC17-4.368-KT1")] public void TinhThanhTien_KT1() => Assert.Equal(1_500_000m, Estimate(500_000, 3));
    [Fact, Trait("MaCa", "UT-UC17-4.368-KT2")] public void TinhThanhTien_KT2() => Assert.Null(Estimate(null, 3));
    [Fact, Trait("MaCa", "UT-UC17-4.368-KT3")] public void TinhThanhTien_KT3() => Assert.Equal(0m, Estimate(0, 2));

    // ---- 4.369 kiemTraHopLe → DatDichVuService.KiemTraDuLieu; đồng hồ giả hôm nay = 15/06/2027
    static readonly DateOnly Nay = new(2027, 6, 15);
    BookingInput HopLe() => new() { ServiceId = Dv.MaDichVu, BranchId = 1, Start = Nay.AddDays(3), End = Nay.AddDays(5), People = 2, Quantity = 1, Notes = "Ghi chú", SubmissionId = Guid.NewGuid() };
    bool Dat(BookingInput i)
    {
        HomNay(Nay);
        try { Lay<IDatDichVuService>().KiemTraDuLieu(i); return true; }
        catch (BusinessException e) { Assert.Equal("0701-03", e.Code); return false; }
    }
    BookingInput Sua(Action<BookingInput> f) { var i = HopLe(); f(i); return i; }

    [Fact, Trait("MaCa", "UT-UC17-4.369-KT1")] public void KiemTraHopLe_KT1() => Assert.True(Dat(HopLe()));

    [Fact, Trait("MaCa", "UT-UC17-4.369-KT2")]
    public void KiemTraHopLe_KT2()
    {
        Assert.False(Dat(Sua(i => i.Start = default)), "ngayBD không có giá trị");
        Assert.False(Dat(Sua(i => i.BranchId = null)), "maCoSo không có giá trị");
    }

    [Fact, Trait("MaCa", "UT-UC17-4.369-KT3")]
    public void KiemTraHopLe_KT3()
    {
        Assert.False(Dat(Sua(i => i.Start = Nay.AddDays(-1))), "ngayBD trước hôm nay");
        Assert.False(Dat(Sua(i => i.End = i.Start.AddDays(-1))), "ngayKT trước ngayBD");
    }

    [Fact, Trait("MaCa", "UT-UC17-4.369-KT4")]
    public void KiemTraHopLe_KT4()
    {
        Assert.False(Dat(Sua(i => i.People = 0)));
        Assert.False(Dat(Sua(i => i.Quantity = 0)));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.369-KT5")] public void KiemTraHopLe_KT5() => Assert.False(Dat(Sua(i => i.Notes = new string('a', 1001))));

    [Fact, Trait("MaCa", "UT-UC17-4.369-KT6")]
    public void KiemTraHopLe_KT6()
    {
        Assert.True(Dat(Sua(i => i.Notes = new string('a', 1000))));
        Assert.False(Dat(Sua(i => i.Notes = new string('a', 1001))));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.369-BS1")]
    public void KiemTraHopLe_BS1()
    {
        Assert.False(Dat(Sua(i => { i.Start = new DateOnly(2027, 6, 14); i.End = i.Start; })));
        Assert.True(Dat(Sua(i => { i.Start = new DateOnly(2027, 6, 15); i.End = i.Start; })));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.369-BS2")]
    public void KiemTraHopLe_BS2()
    {
        Assert.False(Dat(Sua(i => i.People = 0)));
        Assert.True(Dat(Sua(i => i.People = 1)));
    }

    // ---- 4.382 kiemTraLyDo → DatDichVuService.ChapNhanAsync (Require lý do hủy)
    async Task<bool> HuyVoiLyDo(string lyDo)
    {
        var y = D.YeuCau(Dv, Khach); await Luu();
        try
        {
            await Lay<IDatDichVuService>().ChapNhanAsync(new CommandInput { Id = y.MaYeuCau, Version = await RowVersion(y.MaYeuCau), BusinessVersion = 1, Decision = "Huy", Reason = lyDo });
            return true;
        }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC17-4.382-KT1")] public async Task KiemTraLyDo_KT1() => Assert.True(await HuyVoiLyDo("Đổi lịch công tác đột xuất"));
    [Fact, Trait("MaCa", "UT-UC17-4.382-KT2")] public async Task KiemTraLyDo_KT2() => Assert.False(await HuyVoiLyDo("   "));

    [Fact, Trait("MaCa", "UT-UC17-4.382-KT3")]
    public async Task KiemTraLyDo_KT3()
    {
        Assert.True(await HuyVoiLyDo(new string('a', 10)), "10 ký tự phải hợp lệ");
        Assert.True(await HuyVoiLyDo(new string('a', 500)), "500 ký tự phải hợp lệ");
        Assert.False(await HuyVoiLyDo(new string('a', 9)), "9 ký tự phải bị từ chối");
        Assert.False(await HuyVoiLyDo(new string('a', 501)), "501 ký tự phải bị từ chối");
    }
}

/// <summary>KeHoachChuyenDi.kiemTraCuaKhach – bảng 4.373 → LapKeHoachService.XemKeHoachAsync.</summary>
public sealed class KeHoachChuyenDiTests(MoiTruongKiemThu mt) : CaUC17(mt)
{
    [Fact, Trait("MaCa", "UT-UC17-4.373-KT1")]
    public async Task KiemTraCuaKhach_KT1()
    {
        var k = D.KeHoach(Khach); await Luu();
        Assert.Equal(k.MaKeHoach, (await Lay<ILapKeHoachService>().XemKeHoachAsync(k.MaKeHoach)).MaKeHoach);
    }

    [Fact, Trait("MaCa", "UT-UC17-4.373-KT2")]
    public async Task KiemTraCuaKhach_KT2()
    {
        var k = D.KeHoach(D.TaiKhoan()); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ILapKeHoachService>().XemKeHoachAsync(k.MaKeHoach));
        Assert.Equal(404, e.Status);
    }
}

/// <summary>DeNghiDieuChinhDichVu.taoDeNghi – bảng 4.380 → DieuChinhDichVuService.GuiDeNghiAsync.</summary>
public sealed class DeNghiDieuChinhDichVuTests(MoiTruongKiemThu mt) : CaUC17(mt)
{
    async Task<ChangeInput> DeNghi()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan); await Luu();
        return new ChangeInput { Id = y.MaYeuCau, Version = await RowVersion(y.MaYeuCau), Kind = "ThayDoi", People = 3, Reason = "Thêm một người đi cùng" };
    }
    Task<int> Dem(long y) => Db.DeNghiDieuChinhDichVu.CountAsync(x => x.MaYeuCau == y);

    [Fact, Trait("MaCa", "UT-UC17-4.380-KT1")]
    public async Task TaoDeNghi_KT1()
    {
        var i = await DeNghi();
        await Lay<IDieuChinhDichVuService>().GuiDeNghiAsync(i);
        var d = Assert.Single(await Db.DeNghiDieuChinhDichVu.AsNoTracking().Where(x => x.MaYeuCau == i.Id).ToListAsync());
        Assert.Equal((LoaiDeNghi.ThayDoi, (int?)3, "Thêm một người đi cùng", TrangThaiDeNghiDieuChinh.ChoPhanHoi), (d.LoaiDeNghi, d.SoNguoiMoi, d.LyDo, d.TrangThai));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.380-KT2")]
    public async Task TaoDeNghi_KT2()
    {
        var i = await DeNghi();
        await GoiRoiHuy(() => Lay<IDieuChinhDichVuService>().GuiDeNghiAsync(i));
        Assert.Equal(0, await Dem(i.Id));
    }

    // ---- 4.378 timTheoLuotGui (M5)
    [Fact, Trait("MaCa", "UT-UC17-4.378-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        var y = D.YeuCau(Dv, Khach); await Db.SaveChangesAsync(); var d = new DeNghiDieuChinhDichVu { MaYeuCau = y.MaYeuCau, LoaiDeNghi = LoaiDeNghi.ThayDoi, DieuKienCu = "{}", SoNguoiMoi = 4, LyDo = "Thêm người", TrangThai = TrangThaiDeNghiDieuChinh.ChoPhanHoi, MaLuotGui = g }; Db.Add(d); await Luu(); var ma = d.MaDeNghi;
        var dem = await Db.DeNghiDieuChinhDichVu.CountAsync();
        Assert.Equal(ma, (await Lay<IDieuChinhDichVuService>().TimLuotGuiAsync(g))!.MaDeNghi);
        
        Assert.Equal(dem, await Db.DeNghiDieuChinhDichVu.CountAsync()); // không tạo bản ghi mới
    }

    [Fact, Trait("MaCa", "UT-UC17-4.378-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        var y = D.YeuCau(Dv, Khach); await Db.SaveChangesAsync(); var d = new DeNghiDieuChinhDichVu { MaYeuCau = y.MaYeuCau, LoaiDeNghi = LoaiDeNghi.ThayDoi, DieuKienCu = "{}", SoNguoiMoi = 4, LyDo = "Thêm người", TrangThai = TrangThaiDeNghiDieuChinh.ChoPhanHoi, MaLuotGui = g }; Db.Add(d); await Luu(); var ma = d.MaDeNghi;
        await DangNhapNguoiKhac();
        Assert.Null(await Lay<IDieuChinhDichVuService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.378-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<IDieuChinhDichVuService>().TimLuotGuiAsync(Guid.NewGuid()));

    async Task DangNhapNguoiKhac() { var b = D.TaiKhoan(); await Luu(); DangNhap(b); }
}

/// <summary>YeuCauDatDichVu – bảng 4.370 – 4.381, 4.383.</summary>
public sealed class YeuCauDatDichVuTests(MoiTruongKiemThu mt) : CaUC17(mt)
{
    // Đặc tả 4.369: yêu cầu đặt phải gắn một cơ sở phục vụ; dịch vụ dùng trong nhóm này có đúng một cơ sở.
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        var cs = D.CoSo(Ncc); await Luu();
        Db.Add(new DichVuCoSo { ServiceId = Dv.MaDichVu, BranchId = cs.Id }); await Luu();
    }

    // ---- 4.370 timTheoLuotGui → DatDichVuService.TimLuotGuiAsync
    [Fact, Trait("MaCa", "UT-UC17-4.370-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var y = D.YeuCau(Dv, Khach); await Luu();
        var g = (await Doc(y.MaYeuCau)).MaLuotGui; var dem = await Db.YeuCauDatDichVu.CountAsync();
        Assert.Equal(y.MaYeuCau, await Lay<IDatDichVuService>().TimLuotGuiAsync(g));
        Assert.Equal(dem, await Db.YeuCauDatDichVu.CountAsync());
    }

    [Fact, Trait("MaCa", "UT-UC17-4.370-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var y = D.YeuCau(Dv, Khach); var b = D.TaiKhoan(); await Luu();
        var g = (await Doc(y.MaYeuCau)).MaLuotGui; DangNhap(b);
        Assert.Null(await Lay<IDatDichVuService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.370-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<IDatDichVuService>().TimLuotGuiAsync(Guid.NewGuid()));

    // ---- 4.371 taoYeuCau → DatDichVuService.GuiYeuCauAsync
    BookingInput DatMoi() => new() { ServiceId = Dv.MaDichVu, Start = HomNayThat.AddDays(10), End = HomNayThat.AddDays(12), People = 2, Quantity = 1, Notes = "Phòng tầng cao", SubmissionId = Guid.NewGuid() };
    async Task<BookingInput> DatMoiDaXem() { var i = DatMoi(); await Lay<IDatDichVuService>().KiemTraTruocGuiAsync(i); return i; } // bước xem trước gắn phiên bản cơ sở như biểu mẫu
    Task<int> DemCuaKhach() => Db.YeuCauDatDichVu.CountAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan);

    [Fact, Trait("MaCa", "UT-UC17-4.371-KT1")]
    public async Task TaoYeuCau_KT1()
    {
        var truoc = await DemCuaKhach(); var i = await DatMoiDaXem();
        var id = await Lay<IDatDichVuService>().GuiYeuCauAsync(i);
        Assert.Equal(truoc + 1, await DemCuaKhach());
        var y = await Doc(id);
        Assert.Equal((Dv.MaDichVu, i.Start, i.End, 2, 1, "Phòng tầng cao", TrangThaiYeuCau.ChoPhanHoi, 1, i.SubmissionId), (y.MaDichVu, y.NgayBatDau, y.NgayKetThuc, y.SoNguoi, y.SoLuong, y.GhiChu, y.TrangThai, y.PhienBan, y.MaLuotGui));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.371-KT2")]
    public async Task TaoYeuCau_KT2()
    {
        var truoc = await DemCuaKhach();
        var i = await DatMoiDaXem();
        await GoiRoiHuy(() => Lay<IDatDichVuService>().GuiYeuCauAsync(i));
        Assert.Equal(truoc, await DemCuaKhach());
    }

    // ---- 4.372 layChiTiet → DatDichVuService.LayYeuCauCuaKhach
    [Fact, Trait("MaCa", "UT-UC17-4.372-KT1")]
    public async Task LayChiTiet_KT1()
    {
        var y = D.YeuCau(Dv, Khach); D.YeuCau(Dv, Khach); await Luu();
        var kq = await Lay<IYeuCauDatDichVu>().LayYeuCauCuaKhach(y.MaYeuCau, Khach.MaTaiKhoan);
        Assert.Equal(AnhChup(await Doc(y.MaYeuCau)), AnhChup(kq));
        Assert.Equal(y.MaYeuCau, kq.MaYeuCau);
    }

    [Fact, Trait("MaCa", "UT-UC17-4.372-KT2")]
    public async Task LayChiTiet_KT2()
    {
        var y = D.YeuCau(Dv, D.TaiKhoan()); await Luu();
        YeuCauDatDichVu? kq = null;
        try { kq = await Lay<IYeuCauDatDichVu>().LayYeuCauCuaKhach(y.MaYeuCau, Khach.MaTaiKhoan); }
        catch (BusinessException e) { Assert.Equal(404, e.Status); }
        Assert.Null(kq);
    }

    [Fact, Trait("MaCa", "UT-UC17-4.372-KT3")]
    public async Task LayChiTiet_KT3()
    {
        var ma = (await Db.YeuCauDatDichVu.MaxAsync(x => (long?)x.MaYeuCau) ?? 0) + 1000;
        var loi = await Record.ExceptionAsync(async () => Assert.Null(await Lay<IYeuCauDatDichVu>().LayYeuCauCuaKhach(ma, Khach.MaTaiKhoan)));
        Assert.Null(loi);
    }

    // ---- 4.374 ganKeHoach → TripWorkspaceService.AssignBooking
    [Fact, Trait("MaCa", "UT-UC17-4.374-KT1")]
    public async Task GanKeHoach_KT1()
    {
        var y = D.YeuCau(Dv, Khach); var k = D.KeHoach(Khach); await Luu();
        var truoc = await Doc(y.MaYeuCau);
        await Lay<TripWorkspaceService>().AssignBooking(y.MaYeuCau, NghiepVuService.Token(truoc.RowVersion), k.MaKeHoach);
        var sau = await Doc(y.MaYeuCau);
        Assert.Equal(k.MaKeHoach, sau.MaKeHoach);
        truoc.MaKeHoach = k.MaKeHoach;
        Assert.Equal(AnhChup(truoc), AnhChup(sau));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.374-KT2")]
    public async Task GanKeHoach_KT2()
    {
        var y = D.YeuCau(Dv, Khach); var k = D.KeHoach(Khach); await Luu();
        var truoc = await Doc(y.MaYeuCau);
        await GoiRoiHuy(() => Lay<TripWorkspaceService>().AssignBooking(y.MaYeuCau, NghiepVuService.Token(truoc.RowVersion), k.MaKeHoach));
        Assert.Equal(AnhChup(truoc), AnhChup(await Doc(y.MaYeuCau)));
    }

    // ---- 4.375 kiemTraChoPhanHoi, 4.376 capNhat → DieuChinhDichVuService.SuaYeuCauAsync
    async Task<BookingInput> Sua(YeuCauDatDichVu y) => new() { Id = y.MaYeuCau, Version = await RowVersion(y.MaYeuCau), ServiceId = Dv.MaDichVu, Start = HomNayThat.AddDays(40), End = HomNayThat.AddDays(41), People = 4, Quantity = 2, Notes = "Đổi ngày", SubmissionId = Guid.NewGuid() };

    [Fact, Trait("MaCa", "UT-UC17-4.375-KT1")]
    public async Task KiemTraChoPhanHoi_KT1()
    {
        var y = D.YeuCau(Dv, Khach); await Luu();
        Assert.Null(await Record.ExceptionAsync(async () => await Lay<IDieuChinhDichVuService>().SuaYeuCauAsync(await Sua(y))));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.375-KT2")]
    public async Task KiemTraChoPhanHoi_KT2()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.TuChoi); await Luu();
        var truoc = AnhChup(await Doc(y.MaYeuCau));
        var e = await Assert.ThrowsAsync<BusinessException>(async () => await Lay<IDieuChinhDichVuService>().SuaYeuCauAsync(await Sua(y)));
        Assert.Equal("0801-02", e.Code);
        Assert.Equal(truoc, AnhChup(await Doc(y.MaYeuCau)));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.376-KT1")]
    public async Task CapNhat_KT1()
    {
        var y = D.YeuCau(Dv, Khach, phienBan: 3); await Luu();
        var i = await Sua(y);
        await Lay<IDieuChinhDichVuService>().SuaYeuCauAsync(i);
        var sau = await Doc(y.MaYeuCau);
        Assert.Equal((i.Start, i.End, 4, 2, "Đổi ngày", TrangThaiYeuCau.ChoPhanHoi, 4), (sau.NgayBatDau, sau.NgayKetThuc, sau.SoNguoi, sau.SoLuong, sau.GhiChu, sau.TrangThai, sau.PhienBan));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.376-KT2")]
    public async Task CapNhat_KT2()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaHuy, phienBan: 3, lyDo: "Khách hủy"); await Luu();
        var truoc = AnhChup(await Doc(y.MaYeuCau));
        await Assert.ThrowsAsync<BusinessException>(async () => await Lay<IDieuChinhDichVuService>().SuaYeuCauAsync(await Sua(y)));
        Assert.Equal(truoc, AnhChup(await Doc(y.MaYeuCau)));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.376-KT3")]
    public async Task CapNhat_KT3()
    {
        var y = D.YeuCau(Dv, Khach, phienBan: 3); await Luu();
        var cu = await Sua(y);                                   // giữ phiên bản n
        await Db.YeuCauDatDichVu.Where(x => x.MaYeuCau == y.MaYeuCau).ExecuteUpdateAsync(u => u.SetProperty(x => x.PhienBan, 4)); // người khác vừa sửa
        var truoc = AnhChup(await Doc(y.MaYeuCau));
        await Assert.ThrowsAsync<BusinessException>(() => Lay<IDieuChinhDichVuService>().SuaYeuCauAsync(cu));
        Assert.Equal(truoc, AnhChup(await Doc(y.MaYeuCau)));
        Assert.Equal(4, (await Doc(y.MaYeuCau)).PhienBan);
    }

    // ---- 4.377 apDungDeXuat → DatDichVuService.ChapNhanAsync (KhachDongY)
    async Task<CommandInput> DongY(YeuCauDatDichVu y, int phienBan) => new() { Id = y.MaYeuCau, Version = await RowVersion(y.MaYeuCau), BusinessVersion = phienBan, Decision = "KhachDongY" };

    [Fact, Trait("MaCa", "UT-UC17-4.377-KT1")]
    public async Task ApDungDeXuat_KT1()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DeXuatKhac, phienBan: 3); await Luu();
        await Lay<IDatDichVuService>().ChapNhanAsync(await DongY(y, 3));
        var sau = await Doc(y.MaYeuCau);
        Assert.Equal((TrangThaiYeuCau.DaXacNhan, 4), (sau.TrangThai, sau.PhienBan));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.377-KT2")]
    public async Task ApDungDeXuat_KT2()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaHuy, phienBan: 3, lyDo: "Cơ sở hủy"); await Luu();
        var truoc = AnhChup(await Doc(y.MaYeuCau));
        await Assert.ThrowsAsync<BusinessException>(async () => await Lay<IDatDichVuService>().ChapNhanAsync(await DongY(y, 3)));
        Assert.Equal(truoc, AnhChup(await Doc(y.MaYeuCau)));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.377-KT3")]
    public async Task ApDungDeXuat_KT3()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DeXuatKhac, phienBan: 4); await Luu();
        var truoc = AnhChup(await Doc(y.MaYeuCau));
        await Assert.ThrowsAsync<BusinessException>(async () => await Lay<IDatDichVuService>().ChapNhanAsync(await DongY(y, 3)));
        Assert.Equal(truoc, AnhChup(await Doc(y.MaYeuCau)));
    }

    // ---- 4.379 kiemTraTruocNgaySuDung → NghiepVuService.CheckChangeable (quan sát qua GuiDeNghiAsync)
    async Task<bool> DoiDuoc(DateOnly ngayBatDau)
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan, ngayBatDau: ngayBatDau); await Luu();
        try
        {
            await Lay<IDieuChinhDichVuService>().GuiDeNghiAsync(new ChangeInput { Id = y.MaYeuCau, Version = await RowVersion(y.MaYeuCau), Kind = "Huy", Reason = "Không đi được nữa" });
            return true;
        }
        catch (BusinessException e) when (e.Code == "0801-02") { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC17-4.379-KT1")] public async Task KiemTraTruocNgaySuDung_KT1() => Assert.True(await DoiDuoc(HomNayThat.AddDays(5)));
    [Fact, Trait("MaCa", "UT-UC17-4.379-KT2")] public async Task KiemTraTruocNgaySuDung_KT2() => Assert.False(await DoiDuoc(HomNayThat));

    [Fact, Trait("MaCa", "UT-UC17-4.379-BS1")]
    public async Task KiemTraTruocNgaySuDung_BS1()
    {
        HomNay(new DateOnly(2027, 6, 15));
        Assert.True(await DoiDuoc(new DateOnly(2027, 6, 16)));
        Assert.False(await DoiDuoc(new DateOnly(2027, 6, 15)));
    }

    // ---- 4.381 capNhatTrangThai → DatDichVuService.CapNhatTrangThai (IYeuCauDatDichVu)
    async Task<(YeuCauDatDichVu Truoc, YeuCauDatDichVu Sau, Exception? Loi)> DoiTrangThai(TrangThaiYeuCau tu, TrangThaiYeuCau sang, string? lyDo = "Lý do kiểm thử", int phienBanCsdl = 3)
    {
        var y = D.YeuCau(Dv, Khach, tu, phienBan: phienBanCsdl, lyDo: tu is TrangThaiYeuCau.TuChoi or TrangThaiYeuCau.DaHuy or TrangThaiYeuCau.KhongTiepTuc ? "Lý do cũ" : null); await Luu();
        var truoc = await Doc(y.MaYeuCau);
        Exception? loi = null;
        try { await Lay<IYeuCauDatDichVu>().CapNhatTrangThai(y.MaYeuCau, sang, lyDo); await Db.SaveChangesAsync(); }
        catch (Exception e) { loi = e; Db.ChangeTracker.Clear(); }
        return (truoc, await Doc(y.MaYeuCau), loi);
    }
    async Task HopLe(TrangThaiYeuCau tu, TrangThaiYeuCau sang)
    {
        var (_, sau, loi) = await DoiTrangThai(tu, sang);
        Assert.Null(loi);
        Assert.Equal((sang, "Lý do kiểm thử", 4), (sau.TrangThai, sau.LyDo, sau.PhienBan));
    }
    async Task KhongHopLe(TrangThaiYeuCau tu, TrangThaiYeuCau sang)
    {
        var (truoc, sau, _) = await DoiTrangThai(tu, sang);
        Assert.Equal((truoc.TrangThai, truoc.LyDo, truoc.PhienBan), (sau.TrangThai, sau.LyDo, sau.PhienBan));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.381-KT1")] public Task CapNhatTrangThai_KT1() => HopLe(TrangThaiYeuCau.ChoPhanHoi, TrangThaiYeuCau.DaXacNhan);
    [Fact, Trait("MaCa", "UT-UC17-4.381-KT2")] public Task CapNhatTrangThai_KT2() => KhongHopLe(TrangThaiYeuCau.DaHuy, TrangThaiYeuCau.DaXacNhan);

    [Fact, Trait("MaCa", "UT-UC17-4.381-KT3")]
    public async Task CapNhatTrangThai_KT3()
    {
        // Phiên bản lệch (M1): CSDL đã ở n + 1 trong khi người gọi giữ n. Unit không nhận tham số phiên bản nên không thể từ chối.
        var p = typeof(IYeuCauDatDichVu).GetMethod("CapNhatTrangThai")!.GetParameters();
        Assert.Contains(p, x => x.Name!.Contains("phien", StringComparison.OrdinalIgnoreCase) || x.Name.Contains("version", StringComparison.OrdinalIgnoreCase));
        await Task.CompletedTask;
    }

    [Fact, Trait("MaCa", "UT-UC17-4.381-BS1")] public Task CapNhatTrangThai_BS1() => HopLe(TrangThaiYeuCau.ChoPhanHoi, TrangThaiYeuCau.DaXacNhan);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS2")] public Task CapNhatTrangThai_BS2() => HopLe(TrangThaiYeuCau.ChoPhanHoi, TrangThaiYeuCau.TuChoi);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS3")] public Task CapNhatTrangThai_BS3() => HopLe(TrangThaiYeuCau.ChoPhanHoi, TrangThaiYeuCau.DaHuy);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS4")] public Task CapNhatTrangThai_BS4() => HopLe(TrangThaiYeuCau.ChoPhanHoi, TrangThaiYeuCau.KhongTiepTuc);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS5")] public Task CapNhatTrangThai_BS5() => HopLe(TrangThaiYeuCau.DaXacNhan, TrangThaiYeuCau.ChoPhanHoi);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS6")] public Task CapNhatTrangThai_BS6() => HopLe(TrangThaiYeuCau.DaXacNhan, TrangThaiYeuCau.DaHuy);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS7")] public Task CapNhatTrangThai_BS7() => HopLe(TrangThaiYeuCau.DaXacNhan, TrangThaiYeuCau.HoanThanh);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS8")] public Task CapNhatTrangThai_BS8() => HopLe(TrangThaiYeuCau.DaXacNhan, TrangThaiYeuCau.KhongThucHien);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS9")] public Task CapNhatTrangThai_BS9() => KhongHopLe(TrangThaiYeuCau.ChoPhanHoi, TrangThaiYeuCau.HoanThanh);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS10")] public Task CapNhatTrangThai_BS10() => KhongHopLe(TrangThaiYeuCau.DaHuy, TrangThaiYeuCau.DaXacNhan);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS11")] public Task CapNhatTrangThai_BS11() => KhongHopLe(TrangThaiYeuCau.TuChoi, TrangThaiYeuCau.DaXacNhan);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS12")] public Task CapNhatTrangThai_BS12() => KhongHopLe(TrangThaiYeuCau.KhongTiepTuc, TrangThaiYeuCau.DaXacNhan);
    [Fact, Trait("MaCa", "UT-UC17-4.381-BS13")] public Task CapNhatTrangThai_BS13() => KhongHopLe(TrangThaiYeuCau.HoanThanh, TrangThaiYeuCau.DaHuy);

    [Fact, Trait("MaCa", "UT-UC17-4.381-BS14")]
    public async Task CapNhatTrangThai_BS14()
    {
        var (truoc, sau, loi) = await DoiTrangThai(TrangThaiYeuCau.DaXacNhan, TrangThaiYeuCau.DaHuy, lyDo: null);
        Assert.NotNull(loi); // CK_YeuCauDatDichVu_LyDo phải chặn
        Assert.Equal((truoc.TrangThai, truoc.PhienBan), (sau.TrangThai, sau.PhienBan));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.381-BS15")]
    public async Task CapNhatTrangThai_BS15()
    {
        var (_, sau, loi) = await DoiTrangThai(TrangThaiYeuCau.ChoPhanHoi, TrangThaiYeuCau.KhongTiepTuc);
        Assert.Null(loi);
        Assert.Equal((TrangThaiYeuCau.KhongTiepTuc, 4), (sau.TrangThai, sau.PhienBan));
    }

    // ---- 4.383 timChuaChotQuaHan → ChatReminderService.ExpireAsync (truy vấn đầu hàm); hôm nay = 15/06/2027
    static readonly DateOnly Nay = new(2027, 6, 15);
    async Task DonCho()
    {
        // Trong giao dịch: đẩy yêu cầu chưa chốt sẵn có ra xa để chỉ dữ liệu của ca quá hạn.
        await Db.YeuCauDatDichVu.Where(y => y.TrangThai == TrangThaiYeuCau.ChoPhanHoi || y.TrangThai == TrangThaiYeuCau.DeXuatKhac).ExecuteUpdateAsync(u => u.SetProperty(y => y.NgayBatDau, new DateOnly(2099, 1, 1)));
        HomNay(Nay);
    }
    async Task<int> Chay() { var n = await Lay<ChatReminderService>().ExpireAsync(); Db.ChangeTracker.Clear(); return n; }
    async Task<bool> DaDong(long id) => (await Doc(id)).TrangThai == TrangThaiYeuCau.KhongTiepTuc;

    [Fact, Trait("MaCa", "UT-UC17-4.383-KT1")]
    public async Task TimChuaChotQuaHan_KT1()
    {
        await DonCho();
        var a = D.YeuCau(Dv, Khach, ngayBatDau: Nay.AddDays(-3)); var b = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DeXuatKhac, ngayBatDau: Nay.AddDays(-1)); await Luu();
        Assert.Equal(2, await Chay());
        Assert.True(await DaDong(a.MaYeuCau)); Assert.True(await DaDong(b.MaYeuCau));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.383-KT2")]
    public async Task TimChuaChotQuaHan_KT2()
    {
        await DonCho();
        var doiChung = D.YeuCau(Dv, Khach, ngayBatDau: Nay.AddDays(-2));
        var chuaQuaHan = D.YeuCau(Dv, Khach, ngayBatDau: Nay.AddDays(2));
        var daXacNhan = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan, ngayBatDau: Nay.AddDays(-2));
        await Luu();
        Assert.Equal(1, await Chay());
        Assert.True(await DaDong(doiChung.MaYeuCau));
        Assert.False(await DaDong(chuaQuaHan.MaYeuCau)); Assert.False(await DaDong(daXacNhan.MaYeuCau));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.383-KT3")]
    public async Task TimChuaChotQuaHan_KT3() { await DonCho(); Assert.Equal(0, await Chay()); }

    [Fact, Trait("MaCa", "UT-UC17-4.383-BS1")]
    public async Task TimChuaChotQuaHan_BS1()
    {
        await DonCho();
        var y14 = D.YeuCau(Dv, Khach, ngayBatDau: new DateOnly(2027, 6, 14)); var y15 = D.YeuCau(Dv, Khach, ngayBatDau: new DateOnly(2027, 6, 15)); var y16 = D.YeuCau(Dv, Khach, ngayBatDau: new DateOnly(2027, 6, 16));
        await Luu();
        Assert.Equal(1, await Chay());
        Assert.True(await DaDong(y14.MaYeuCau)); Assert.False(await DaDong(y15.MaYeuCau)); Assert.False(await DaDong(y16.MaYeuCau));
    }

    [Fact, Trait("MaCa", "UT-UC17-4.383-BS2")]
    public async Task TimChuaChotQuaHan_BS2()
    {
        await DonCho();
        for (var n = 0; n < 101; n++) D.YeuCau(Dv, Khach, ngayBatDau: Nay.AddDays(-1));
        await Luu();
        Assert.Equal(100, await Chay());
        Assert.Equal(1, await Db.YeuCauDatDichVu.CountAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan && x.TrangThai == TrangThaiYeuCau.ChoPhanHoi));
    }
}
