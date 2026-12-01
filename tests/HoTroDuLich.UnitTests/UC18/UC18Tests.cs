using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC18;

/// <summary>UC18 – nhà cung cấp xử lý yêu cầu: NCC đã xác minh, một cơ sở đã duyệt gắn với dịch vụ.</summary>
public abstract class CaUC18(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!, TkNcc = null!;
    protected NhaCungCapDichVu Ncc = null!;
    protected DichVuDuLich Dv = null!;
    protected CoSoDichVu Cs = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); TkNcc = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); Ncc = D.NhaCungCap(taiKhoan: TkNcc); Dv = D.DichVu(Ncc); Cs = D.CoSo(Ncc);
        await Db.SaveChangesAsync();
        Db.Add(new DichVuCoSo { ServiceId = Dv.MaDichVu, BranchId = Cs.Id });
        await Luu(); DangNhap(TkNcc);
    }
    protected Task<YeuCauDatDichVu> Doc(long id) => Db.YeuCauDatDichVu.AsNoTracking().SingleAsync(x => x.MaYeuCau == id);
    protected static string AnhChup(YeuCauDatDichVu y) => $"{y.TrangThai}|{y.PhienBan}|{y.LyDo}|{y.NgayBatDau}|{y.NgayKetThuc}|{y.SoNguoi}|{y.SoLuong}|{y.DieuKienDeXuat}";
    protected async Task<string> Rv(long id) => NghiepVuService.Token((await Doc(id)).RowVersion);
    protected async Task<CommandInput> Lenh(YeuCauDatDichVu y, string quyetDinh, string lyDo = "", int? phienBan = null) =>
        new() { Id = y.MaYeuCau, Version = await Rv(y.MaYeuCau), BusinessVersion = phienBan ?? y.PhienBan, Decision = quyetDinh, Reason = lyDo };
    protected DeNghiDieuChinhDichVu DeNghi(YeuCauDatDichVu y, TrangThaiDeNghiDieuChinh tt = TrangThaiDeNghiDieuChinh.ChoPhanHoi)
    {
        Db.SaveChanges();
        var d = new DeNghiDieuChinhDichVu { MaYeuCau = y.MaYeuCau, LoaiDeNghi = LoaiDeNghi.ThayDoi, DieuKienCu = "{}", SoNguoiMoi = 4, LyDo = "Thêm người", TrangThai = tt, ThoiDiemPhanHoi = tt == TrangThaiDeNghiDieuChinh.ChoPhanHoi ? null : DateTime.UtcNow, QuyetDinh = tt == TrangThaiDeNghiDieuChinh.TuChoi ? "Hết phòng" : null };
        Db.Add(d);
        return d;
    }
}

/// <summary>YeuCauDatDichVu – bảng 4.386, 4.387, 4.389, 4.392, 4.396.</summary>
public sealed class YeuCauDatDichVuTests(MoiTruongKiemThu mt) : CaUC18(mt)
{
    // ---- 4.386 layTheoCoSo → DatDichVuService.DanhSachNCCAsync + BranchService.OfCurrentBranch
    async Task<List<long>> TheoCoSo() => (await Lay<BranchService>().OfCurrentBranch(await Lay<IDatDichVuService>().DanhSachNCCAsync())).Select(x => x.MaYeuCau).ToList();

    [Fact, Trait("MaCa", "UT-UC18-4.386-KT1")]
    public async Task LayTheoCoSo_KT1()
    {
        var a = D.YeuCau(Dv, Khach); await Db.SaveChangesAsync(); var b = D.YeuCau(Dv, Khach); await Db.SaveChangesAsync();
        await Db.YeuCauDatDichVu.Where(x => x.MaYeuCau == a.MaYeuCau).ExecuteUpdateAsync(u => u.SetProperty(x => x.ThoiDiemGui, DateTime.UtcNow.AddHours(-2)));
        Db.ChangeTracker.Clear();
        Assert.Equal(new[] { b.MaYeuCau, a.MaYeuCau }, await TheoCoSo()); // mới gửi trước
    }

    [Fact, Trait("MaCa", "UT-UC18-4.386-KT2")]
    public async Task LayTheoCoSo_KT2()
    {
        var doiChung = D.YeuCau(Dv, Khach);
        D.YeuCau(D.DichVu(D.NhaCungCap()), Khach);   // cơ sở / NCC khác
        D.YeuCau(D.DichVu(Ncc), Khach);              // dịch vụ của NCC nhưng không gắn cơ sở đang chọn
        await Luu();
        Assert.Equal(new[] { doiChung.MaYeuCau }, await TheoCoSo());
    }

    [Fact, Trait("MaCa", "UT-UC18-4.386-KT3")]
    public async Task LayTheoCoSo_KT3() => Assert.Empty(await TheoCoSo());

    // ---- 4.387 kiemTraThuocCoSo → DatDichVuService.LayYeuCauCuaNCC
    [Fact, Trait("MaCa", "UT-UC18-4.387-KT1")]
    public async Task KiemTraThuocCoSo_KT1()
    {
        var y = D.YeuCau(Dv, Khach); await Luu();
        Assert.Equal(y.MaYeuCau, (await Lay<IYeuCauDatDichVu>().LayYeuCauCuaNCC(y.MaYeuCau, Ncc.MaNhaCungCap)).MaYeuCau);
    }

    [Fact, Trait("MaCa", "UT-UC18-4.387-KT2")]
    public async Task KiemTraThuocCoSo_KT2()
    {
        var y = D.YeuCau(D.DichVu(D.NhaCungCap()), Khach); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IYeuCauDatDichVu>().LayYeuCauCuaNCC(y.MaYeuCau, Ncc.MaNhaCungCap));
        Assert.Equal(404, e.Status);
    }

    // ---- 4.389 kiemTraDenNgaySuDung → ChapNhanAsync (DaPhucVu: NgayBatDau ≤ hôm nay)
    async Task<bool> GhiDaPhucVu(DateOnly ngayBatDau)
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan, ngayBatDau: ngayBatDau); await Luu();
        try { await Lay<IDatDichVuService>().ChapNhanAsync(await Lenh(y, "DaPhucVu")); return true; }
        catch (BusinessException e) when (e.Status == 409) { Assert.Equal(TrangThaiYeuCau.DaXacNhan, (await Doc(y.MaYeuCau)).TrangThai); return false; }
    }

    [Fact, Trait("MaCa", "UT-UC18-4.389-KT1")] public async Task KiemTraDenNgaySuDung_KT1() => Assert.True(await GhiDaPhucVu(HomNayThat.AddDays(-1)));
    [Fact, Trait("MaCa", "UT-UC18-4.389-KT2")] public async Task KiemTraDenNgaySuDung_KT2() => Assert.False(await GhiDaPhucVu(HomNayThat.AddDays(2)));

    [Fact, Trait("MaCa", "UT-UC18-4.389-BS1")]
    public async Task KiemTraDenNgaySuDung_BS1()
    {
        HomNay(new DateOnly(2027, 6, 15));
        Assert.False(await GhiDaPhucVu(new DateOnly(2027, 6, 16)));
        Assert.True(await GhiDaPhucVu(new DateOnly(2027, 6, 15)));
    }

    // ---- 4.392 ghiDeXuat → ChapNhanAsync (nhánh DeXuatKhac)
    async Task<CommandInput> DeXuat(YeuCauDatDichVu y, int? phienBan = null)
    {
        var i = await Lenh(y, "DeXuatKhac", phienBan: phienBan);
        i.Text = "Đổi sang phòng đôi, giá giữ nguyên"; i.People = 3;
        return i;
    }

    [Fact, Trait("MaCa", "UT-UC18-4.392-KT1")]
    public async Task GhiDeXuat_KT1()
    {
        var y = D.YeuCau(Dv, Khach, phienBan: 3); await Luu();
        await Lay<IDatDichVuService>().ChapNhanAsync(await DeXuat(y));
        var sau = await Doc(y.MaYeuCau);
        Assert.Equal((TrangThaiYeuCau.DeXuatKhac, "Đổi sang phòng đôi, giá giữ nguyên", 3, 4), (sau.TrangThai, sau.DieuKienDeXuat, sau.SoNguoi, sau.PhienBan));
    }

    [Fact, Trait("MaCa", "UT-UC18-4.392-KT2")]
    public async Task GhiDeXuat_KT2()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaHuy, phienBan: 3, lyDo: "Khách hủy"); await Luu();
        var truoc = AnhChup(await Doc(y.MaYeuCau));
        await Assert.ThrowsAsync<BusinessException>(async () => await Lay<IDatDichVuService>().ChapNhanAsync(await DeXuat(y)));
        Assert.Equal(truoc, AnhChup(await Doc(y.MaYeuCau)));
    }

    [Fact, Trait("MaCa", "UT-UC18-4.392-KT3")]
    public async Task GhiDeXuat_KT3()
    {
        var y = D.YeuCau(Dv, Khach, phienBan: 4); await Luu();
        var truoc = AnhChup(await Doc(y.MaYeuCau));
        await Assert.ThrowsAsync<BusinessException>(async () => await Lay<IDatDichVuService>().ChapNhanAsync(await DeXuat(y, phienBan: 3)));
        Assert.Equal(truoc, AnhChup(await Doc(y.MaYeuCau)));
    }

    // ---- 4.396 apDungThayDoi → DatDichVuService.ApDungDieuKienMoi (NghiepVuService.ApplyChange)
    [Fact, Trait("MaCa", "UT-UC18-4.396-KT1")]
    public async Task ApDungThayDoi_KT1()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan, phienBan: 3); var d = DeNghi(y); await Luu();
        await Lay<IYeuCauDatDichVu>().ApDungDieuKienMoi(y.MaYeuCau, d); await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        var sau = await Doc(y.MaYeuCau);
        Assert.Equal((4, 4), (sau.SoNguoi, sau.PhienBan));
    }

    [Fact, Trait("MaCa", "UT-UC18-4.396-KT2")]
    public async Task ApDungThayDoi_KT2()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan, phienBan: 3); var d = DeNghi(y); await Luu();
        var truoc = AnhChup(await Doc(y.MaYeuCau));
        await GoiRoiHuy(() => Lay<IYeuCauDatDichVu>().ApDungDieuKienMoi(y.MaYeuCau, d));
        Assert.Equal(truoc, AnhChup(await Doc(y.MaYeuCau)));
    }
}

/// <summary>DichVuDuLich.layThongTin – bảng 4.388 → QuanLyDichVuService.LayChiTiet.</summary>
public sealed class DichVuDuLichTests(MoiTruongKiemThu mt) : CaUC18(mt)
{
    [Fact, Trait("MaCa", "UT-UC18-4.388-KT1")]
    public async Task LayThongTin_KT1()
    {
        var dv = D.DichVu(Ncc); D.DichVu(Ncc); await Db.SaveChangesAsync();
        dv.ThoiGianPhucVu = "07:00 – 22:00"; dv.DieuKienPhucVu = "Nhận phòng sau 14:00"; await Luu();
        var kq = await Lay<IQuanLyDichVuService>().LayChiTiet(dv.MaDichVu);
        Assert.Equal((dv.TenDichVu, "07:00 – 22:00", "Nhận phòng sau 14:00"), (kq.TenDichVu, kq.ThoiGianPhucVu, kq.DieuKienPhucVu));
    }

    [Fact, Trait("MaCa", "UT-UC18-4.388-KT2")]
    public async Task LayThongTin_KT2()
    {
        var dv = D.DichVu(Ncc, congBo: TrangThaiCongBo.NgungCongBo); await Luu();
        DichVuDuLich? kq = null;
        try { kq = await Lay<IQuanLyDichVuService>().LayChiTiet(dv.MaDichVu); }
        catch (BusinessException e) { Assert.Equal(404, e.Status); }
        Assert.Null(kq);
    }

    [Fact, Trait("MaCa", "UT-UC18-4.388-KT3")]
    public async Task LayThongTin_KT3()
    {
        var ma = (await Db.DichVuDuLich.MaxAsync(x => (long?)x.MaDichVu) ?? 0) + 1000;
        var loi = await Record.ExceptionAsync(async () => Assert.Null(await Lay<IQuanLyDichVuService>().LayChiTiet(ma)));
        Assert.Null(loi);
    }
}

/// <summary>KetQuaCungCapDichVu.ghiKetQua – bảng 4.390 → KetQuaDichVuService.LuuKetQuaAsync.</summary>
public sealed class KetQuaCungCapDichVuTests(MoiTruongKiemThu mt) : CaUC18(mt)
{
    async Task<CommandInput> KetQua()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan, ngayBatDau: HomNayThat.AddDays(-1)); await Luu();
        var hangMuc = await Lay<IDatDichVuService>().LayHangMucAsync(y.MaYeuCau);
        return new CommandInput { Id = y.MaYeuCau, Version = await Rv(y.MaYeuCau), Items = hangMuc.Select(h => new ResultItemInput { Item = h, Result = "DayDu", Notes = "Phục vụ đủ" }).ToList() };
    }
    Task<int> Dem(long y) => Db.KetQuaCungCapDichVu.CountAsync(x => x.MaYeuCau == y);

    [Fact, Trait("MaCa", "UT-UC18-4.390-KT1")]
    public async Task GhiKetQua_KT1()
    {
        var i = await KetQua();
        await Lay<IKetQuaDichVuService>().LuuKetQuaAsync(i);
        var r = Assert.Single(await Db.KetQuaCungCapDichVu.AsNoTracking().Where(x => x.MaYeuCau == i.Id).ToListAsync());
        Assert.Equal((i.Items[0].Item, KetQuaThucHien.DayDu, "Phục vụ đủ"), (r.HangMuc, r.KetQuaThucHien, r.GhiChu));
    }

    [Fact, Trait("MaCa", "UT-UC18-4.390-KT2")]
    public async Task GhiKetQua_KT2()
    {
        var i = await KetQua();
        await GoiRoiHuy(() => Lay<IKetQuaDichVuService>().LuuKetQuaAsync(i));
        Assert.Equal(0, await Dem(i.Id));
    }
}

/// <summary>XuLyYeuCauService.kiemTraLyDo – bảng 4.391 → ChapNhanAsync (Ensure lý do từ chối).</summary>
public sealed class XuLyYeuCauServiceTests(MoiTruongKiemThu mt) : CaUC18(mt)
{
    async Task<bool> TuChoiVoiLyDo(string lyDo)
    {
        var y = D.YeuCau(Dv, Khach); await Luu();
        try { await Lay<IDatDichVuService>().ChapNhanAsync(await Lenh(y, "TuChoi", lyDo)); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC18-4.391-KT1")] public async Task KiemTraLyDo_KT1() => Assert.True(await TuChoiVoiLyDo("Đã kín phòng trong ngày này"));
    [Fact, Trait("MaCa", "UT-UC18-4.391-KT2")] public async Task KiemTraLyDo_KT2() => Assert.False(await TuChoiVoiLyDo("   "));

    [Fact, Trait("MaCa", "UT-UC18-4.391-KT3")]
    public async Task KiemTraLyDo_KT3()
    {
        Assert.True(await TuChoiVoiLyDo(new string('a', 10)), "10 ký tự phải hợp lệ");
        Assert.True(await TuChoiVoiLyDo(new string('a', 500)), "500 ký tự phải hợp lệ");
        Assert.False(await TuChoiVoiLyDo(new string('a', 9)), "9 ký tự phải bị từ chối");
        Assert.False(await TuChoiVoiLyDo(new string('a', 501)), "501 ký tự phải bị từ chối");
    }
}

/// <summary>KhoanCoc.taoHoacCapNhat – bảng 4.393 → ChatService.RequestDeposit.</summary>
public sealed class KhoanCocTests(MoiTruongKiemThu mt) : CaUC18(mt)
{
    async Task<(long HoiThoai, YeuCauDatDichVu Y)> HoiThoaiCoYeuCau()
    {
        var y = D.YeuCau(Dv, Khach); await Db.SaveChangesAsync();
        var c = new CuocTroChuyen { BranchId = Cs.Id, TravelerId = Khach.MaTaiKhoan, LastMessageAt = DateTime.UtcNow };
        Db.Add(c); await Db.SaveChangesAsync();
        Db.Add(new TinNhanChat { ConversationId = c.Id, SenderId = Khach.MaTaiKhoan, Side = "Traveler", Kind = "Booking", Body = "Yêu cầu đặt", BookingRequestId = y.MaYeuCau, CreatedAt = DateTime.UtcNow });
        await Luu();
        return (c.Id, y);
    }
    Task<int> Dem(long y) => Db.Set<DatCocChat>().CountAsync(x => x.RequestId == y);

    [Fact, Trait("MaCa", "UT-UC18-4.393-KT1")]
    public async Task TaoHoacCapNhat_KT1()
    {
        var (c, y) = await HoiThoaiCoYeuCau();
        await Lay<ChatService>().RequestDeposit(c, new ChatDepositInput { RequestId = y.MaYeuCau, Amount = 300_000, Method = "Tiền mặt tại quầy", Note = "Cọc giữ phòng" });
        var k = Assert.Single(await Db.Set<DatCocChat>().AsNoTracking().Where(x => x.RequestId == y.MaYeuCau).ToListAsync());
        Assert.Equal((300_000m, "Tiền mặt tại quầy", "Cọc giữ phòng", "Requested"), (k.Amount, k.Method, k.Note, k.Status));
    }

    [Fact, Trait("MaCa", "UT-UC18-4.393-KT2")]
    public async Task TaoHoacCapNhat_KT2()
    {
        var (c, y) = await HoiThoaiCoYeuCau();
        await GoiRoiHuy(() => Lay<ChatService>().RequestDeposit(c, new ChatDepositInput { RequestId = y.MaYeuCau, Amount = 300_000, Method = "Tiền mặt tại quầy" }));
        Assert.Equal(0, await Dem(y.MaYeuCau));
    }
}

/// <summary>DeNghiDieuChinhDichVu – bảng 4.394, 4.395.</summary>
public sealed class DeNghiDieuChinhDichVuTests(MoiTruongKiemThu mt) : CaUC18(mt)
{
    // ---- 4.394 layDeNghi → DieuChinhDichVuService.XemDeNghiAsync
    [Fact, Trait("MaCa", "UT-UC18-4.394-KT1")]
    public async Task LayDeNghi_KT1()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan); var d = DeNghi(y); DeNghi(D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan)); await Luu();
        var kq = await Lay<IDieuChinhDichVuService>().XemDeNghiAsync(y.MaYeuCau, d.MaDeNghi);
        Assert.Equal((d.MaDeNghi, LoaiDeNghi.ThayDoi, (int?)4, "Thêm người"), (kq.MaDeNghi, kq.LoaiDeNghi, kq.SoNguoiMoi, kq.LyDo));
    }

    [Fact, Trait("MaCa", "UT-UC18-4.394-KT2")]
    public async Task LayDeNghi_KT2()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan); var khac = DeNghi(D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan)); await Luu();
        DeNghiDieuChinhDichVu? kq = null;
        try { kq = await Lay<IDieuChinhDichVuService>().XemDeNghiAsync(y.MaYeuCau, khac.MaDeNghi); }
        catch (BusinessException) { }
        Assert.Null(kq);
    }

    [Fact, Trait("MaCa", "UT-UC18-4.394-KT3")]
    public async Task LayDeNghi_KT3()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan); await Luu();
        var ma = (await Db.DeNghiDieuChinhDichVu.MaxAsync(x => (long?)x.MaDeNghi) ?? 0) + 1000;
        var loi = await Record.ExceptionAsync(async () => Assert.Null(await Lay<IDieuChinhDichVuService>().XemDeNghiAsync(y.MaYeuCau, ma)));
        Assert.Null(loi);
    }

    // ---- 4.395 capNhatTrangThai → DieuChinhDichVuService.PhanHoiAsync
    async Task<CommandInput> PhanHoi(DeNghiDieuChinhDichVu d, string quyetDinh) =>
        new() { Id = d.MaDeNghi, Version = NghiepVuService.Token((await Db.DeNghiDieuChinhDichVu.AsNoTracking().SingleAsync(x => x.MaDeNghi == d.MaDeNghi)).RowVersion), Decision = quyetDinh };

    [Fact, Trait("MaCa", "UT-UC18-4.395-KT1")]
    public async Task CapNhatTrangThai_KT1()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan); var d = DeNghi(y); await Luu();
        await Lay<IDieuChinhDichVuService>().PhanHoiAsync(await PhanHoi(d, "ChapNhan"));
        Assert.Equal(TrangThaiDeNghiDieuChinh.ChapNhan, (await Db.DeNghiDieuChinhDichVu.AsNoTracking().SingleAsync(x => x.MaDeNghi == d.MaDeNghi)).TrangThai);
    }

    [Fact, Trait("MaCa", "UT-UC18-4.395-KT2")]
    public async Task CapNhatTrangThai_KT2()
    {
        var y = D.YeuCau(Dv, Khach, TrangThaiYeuCau.DaXacNhan); var d = DeNghi(y, TrangThaiDeNghiDieuChinh.TuChoi); await Luu();
        await Assert.ThrowsAsync<BusinessException>(async () => await Lay<IDieuChinhDichVuService>().PhanHoiAsync(await PhanHoi(d, "ChapNhan")));
        var sau = await Db.DeNghiDieuChinhDichVu.AsNoTracking().SingleAsync(x => x.MaDeNghi == d.MaDeNghi);
        Assert.Equal((TrangThaiDeNghiDieuChinh.TuChoi, "Hết phòng"), (sau.TrangThai, sau.QuyetDinh));
    }
}
