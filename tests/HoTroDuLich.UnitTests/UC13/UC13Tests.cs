using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC13;

/// <summary>UC13 – ghi nhận và xử lý tình huống phát sinh trong chuyến.</summary>
public abstract class CaUC13(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Chu = null!;
    protected KeHoachChuyenDi K = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Chu = D.TaiKhoan(); K = D.KeHoach(Chu); await Luu(); DangNhap(Chu);
    }
    protected HoatDongLichTrinh Hd(KeHoachChuyenDi? k = null)
    {
        var a = new HoatDongLichTrinh { MaKeHoach = (k ?? K).MaKeHoach, Ngay = (k ?? K).NgayBatDau, ThuTu = 1, NoiDung = "HĐ " + D.Dau };
        Db.Add(a);
        return a;
    }
    protected TinhHuongPhatSinh TinhHuong(KeHoachChuyenDi? k = null, TrangThaiXuLyTinhHuong tt = TrangThaiXuLyTinhHuong.ChuaGiaiQuyet)
    {
        var t = new TinhHuongPhatSinh { MaKeHoach = (k ?? K).MaKeHoach, LoaiTinhHuong = "ThoiTiet", MoTa = "Mưa lớn " + D.Dau, TrangThaiXuLy = tt, KetQuaXuLy = tt == TrangThaiXuLyTinhHuong.DaGiaiQuyet ? "Đã đổi lịch" : null };
        Db.Add(t);
        return t;
    }
    protected IncidentInput SuCo(params long[] hd) => new() { PlanId = K.MaKeHoach, Type = "ThoiTiet", Description = "  Mưa bão, đường sạt lở  ", Location = "Đèo Ô Quy Hồ", ActivityIds = [.. hd] };
    protected async Task<string> RvTh(long id) => NghiepVuService.Token((await Db.TinhHuongPhatSinh.AsNoTracking().SingleAsync(x => x.MaTinhHuong == id)).RowVersion);
}

/// <summary>ThanhVienChuyenDi.kiemTraThuocChuyenDi – bảng 4.322 → GhiNhanTinhHuongAsync.</summary>
public sealed class ThanhVienChuyenDiTests(MoiTruongKiemThu mt) : CaUC13(mt)
{
    [Fact, Trait("MaCa", "UT-UC13-4.322-KT1")]
    public async Task KiemTraThuocChuyenDi_KT1()
    {
        var tv = D.TaiKhoan(); await Db.SaveChangesAsync();
        Db.Add(new ThanhVienChuyenDi { PlanId = K.MaKeHoach, AccountId = tv.MaTaiKhoan, Status = "Accepted", InvitedBy = Chu.MaTaiKhoan, CreatedAt = DateTime.UtcNow }); await Luu();
        Assert.Null(await Record.ExceptionAsync(() => Lay<IXuLyTinhHuongService>().GhiNhanTinhHuongAsync(SuCo())));
        DangNhap(tv);
        Assert.Null(await Record.ExceptionAsync(() => Lay<IXuLyTinhHuongService>().GhiNhanTinhHuongAsync(SuCo())));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.322-KT2")]
    public async Task KiemTraThuocChuyenDi_KT2()
    {
        var nguoiNgoai = D.TaiKhoan(); await Luu(); DangNhap(nguoiNgoai);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IXuLyTinhHuongService>().GhiNhanTinhHuongAsync(SuCo()));
        Assert.Equal("0501-01", e.Code);
        Assert.Equal(0, await Db.TinhHuongPhatSinh.CountAsync(x => x.MaKeHoach == K.MaKeHoach));
    }
}

/// <summary>HoatDongLichTrinh – bảng 4.323, 4.324.</summary>
public sealed class HoatDongLichTrinhTests(MoiTruongKiemThu mt) : CaUC13(mt)
{
    [Fact, Trait("MaCa", "UT-UC13-4.323-KT1")]
    public async Task LayTheoKeHoach_KT1()
    {
        var a = Hd(); var b = Hd(); await Luu();
        Assert.Equal(new[] { a.MaHoatDong, b.MaHoatDong }.Order(), (await Lay<ILapKeHoachService>().LayHoatDong(K.MaKeHoach)).Select(x => x.MaHoatDong).Order());
    }

    [Fact, Trait("MaCa", "UT-UC13-4.323-KT2")]
    public async Task LayTheoKeHoach_KT2()
    {
        var a = Hd(); var khac = D.KeHoach(Chu); await Db.SaveChangesAsync(); Hd(khac); await Luu();
        Assert.Equal(new[] { a.MaHoatDong }, (await Lay<ILapKeHoachService>().LayHoatDong(K.MaKeHoach)).Select(x => x.MaHoatDong));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.323-KT3")]
    public async Task LayTheoKeHoach_KT3() => Assert.Empty(await Lay<ILapKeHoachService>().LayHoatDong(K.MaKeHoach));

    [Fact, Trait("MaCa", "UT-UC13-4.324-KT1")]
    public async Task KiemTraThuocKeHoach_KT1()
    {
        var a = Hd(); var b = Hd(); await Luu();
        Assert.Null(await Record.ExceptionAsync(() => Lay<IXuLyTinhHuongService>().GhiNhanTinhHuongAsync(SuCo(a.MaHoatDong, b.MaHoatDong))));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.324-KT2")]
    public async Task KiemTraThuocKeHoach_KT2()
    {
        var a = Hd(); var khac = D.KeHoach(Chu); await Db.SaveChangesAsync(); var b = Hd(khac); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IXuLyTinhHuongService>().GhiNhanTinhHuongAsync(SuCo(a.MaHoatDong, b.MaHoatDong)));
        Assert.Equal("0501-03", e.Code);
    }

    // ---- 4.326 layAnhHuong → XuLyTinhHuongService.LayAnhHuongAsync
    async Task Gan(TinhHuongPhatSinh t, params HoatDongLichTrinh[] hd) { foreach (var a in hd) Db.Add(new TinhHuongHoatDong { MaTinhHuong = t.MaTinhHuong, MaHoatDong = a.MaHoatDong }); await Luu(); }
    Task<List<HoatDongLichTrinh>> AnhHuong(long t) => Lay<IXuLyTinhHuongService>().LayAnhHuongAsync(t);

    [Fact, Trait("MaCa", "UT-UC13-4.326-KT1")]
    public async Task LayAnhHuong_KT1()
    {
        var a = Hd(); var b = Hd(); var t = TinhHuong(); await Luu(); await Gan(t, a, b);
        Assert.Equal(new[] { a.MaHoatDong, b.MaHoatDong }.Order(), (await AnhHuong(t.MaTinhHuong)).Select(x => x.MaHoatDong).Order());
    }

    [Fact, Trait("MaCa", "UT-UC13-4.326-KT2")]
    public async Task LayAnhHuong_KT2()
    {
        var doiChung = Hd(); var cuaSuCoKhac = Hd(); Hd(); var t = TinhHuong(); var khac = TinhHuong(); await Luu();
        await Gan(t, doiChung); await Gan(khac, cuaSuCoKhac);
        Assert.Equal(new[] { doiChung.MaHoatDong }, (await AnhHuong(t.MaTinhHuong)).Select(x => x.MaHoatDong));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.326-KT3")]
    public async Task LayAnhHuong_KT3()
    {
        Hd(); var t = TinhHuong(); await Luu();
        Assert.Empty(await AnhHuong(t.MaTinhHuong));
        var ma = (await Db.TinhHuongPhatSinh.MaxAsync(x => (long?)x.MaTinhHuong) ?? 0) + 1000;
        Assert.Empty(await AnhHuong(ma)); // không ném ngoại lệ
    }
}

/// <summary>TinhHuongPhatSinh – bảng 4.325, 4.328, 4.331.</summary>
public sealed class TinhHuongPhatSinhTests(MoiTruongKiemThu mt) : CaUC13(mt)
{
    [Fact, Trait("MaCa", "UT-UC13-4.325-KT1")]
    public async Task TaoTinhHuong_KT1()
    {
        var a = Hd(); await Luu();
        await Lay<IXuLyTinhHuongService>().GhiNhanTinhHuongAsync(SuCo(a.MaHoatDong));
        var t = Assert.Single(await Db.TinhHuongPhatSinh.AsNoTracking().Where(x => x.MaKeHoach == K.MaKeHoach).ToListAsync());
        Assert.Equal(("ThoiTiet", "Mưa bão, đường sạt lở", "Đèo Ô Quy Hồ", TrangThaiXuLyTinhHuong.ChuaGiaiQuyet), (t.LoaiTinhHuong, t.MoTa, t.ViTri, t.TrangThaiXuLy));
        Assert.Equal(new[] { a.MaHoatDong }, await Db.TinhHuongHoatDong.Where(x => x.MaTinhHuong == t.MaTinhHuong).Select(x => x.MaHoatDong).ToListAsync());
    }

    [Fact, Trait("MaCa", "UT-UC13-4.325-KT2")]
    public async Task TaoTinhHuong_KT2()
    {
        await GoiRoiHuy(() => Lay<IXuLyTinhHuongService>().GhiNhanTinhHuongAsync(SuCo()));
        Assert.Equal(0, await Db.TinhHuongPhatSinh.CountAsync(x => x.MaKeHoach == K.MaKeHoach));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.328-KT1")]
    public async Task LayDeGhi_KT1()
    {
        var t = TinhHuong(); TinhHuong(); await Luu();
        var kq = await Lay<IXuLyTinhHuongService>().LayTinhHuongAsync(K.MaKeHoach, t.MaTinhHuong);
        Assert.Equal((t.MaTinhHuong, "ThoiTiet", t.MoTa), (kq.MaTinhHuong, kq.LoaiTinhHuong, kq.MoTa));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.328-KT2")]
    public async Task LayDeGhi_KT2()
    {
        var khac = D.KeHoach(Chu); await Db.SaveChangesAsync(); var t = TinhHuong(khac); await Luu();
        TinhHuongPhatSinh? kq = null;
        try { kq = await Lay<IXuLyTinhHuongService>().LayTinhHuongAsync(K.MaKeHoach, t.MaTinhHuong); } catch (BusinessException) { }
        Assert.Null(kq);
    }

    [Fact, Trait("MaCa", "UT-UC13-4.328-KT3")]
    public async Task LayDeGhi_KT3()
    {
        var ma = (await Db.TinhHuongPhatSinh.MaxAsync(x => (long?)x.MaTinhHuong) ?? 0) + 1000;
        Assert.Null(await Record.ExceptionAsync(() => Lay<IXuLyTinhHuongService>().LayTinhHuongAsync(K.MaKeHoach, ma)));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.331-KT1")]
    public async Task CapNhatKetQua_KT1()
    {
        var t = TinhHuong(); await Luu();
        await Lay<IXuLyTinhHuongService>().GhiKetQuaAsync(new CommandInput { Id = t.MaTinhHuong, Version = await RvTh(t.MaTinhHuong), Decision = "DaGiaiQuyet", Text = "Đã dời tham quan sang hôm sau" });
        var sau = await Db.TinhHuongPhatSinh.AsNoTracking().SingleAsync(x => x.MaTinhHuong == t.MaTinhHuong);
        Assert.Equal((TrangThaiXuLyTinhHuong.DaGiaiQuyet, "Đã dời tham quan sang hôm sau"), (sau.TrangThaiXuLy, sau.KetQuaXuLy));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.331-KT2")]
    public async Task CapNhatKetQua_KT2()
    {
        var t = TinhHuong(tt: TrangThaiXuLyTinhHuong.DaGiaiQuyet); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(async () => await Lay<IXuLyTinhHuongService>().GhiKetQuaAsync(new CommandInput { Id = t.MaTinhHuong, Version = await RvTh(t.MaTinhHuong), Decision = "DungXuLy" }));
        Assert.Equal("0501-04", e.Code);
        Assert.Equal((TrangThaiXuLyTinhHuong.DaGiaiQuyet, "Đã đổi lịch"), ((await Db.TinhHuongPhatSinh.AsNoTracking().SingleAsync(x => x.MaTinhHuong == t.MaTinhHuong)).TrangThaiXuLy, (await Db.TinhHuongPhatSinh.AsNoTracking().SingleAsync(x => x.MaTinhHuong == t.MaTinhHuong)).KetQuaXuLy));
    }
}

/// <summary>PhuongAnXuLy – bảng 4.329, 4.330 → GhiKetQuaAsync / GhiPhuongAnAsync.</summary>
public sealed class PhuongAnXuLyTests(MoiTruongKiemThu mt) : CaUC13(mt)
{
    async Task<(TinhHuongPhatSinh T, PhuongAnXuLy Cu)> CoPhuongAn()
    {
        var t = TinhHuong(TrangThaiXuLyTinhHuong.DaChonPhuongAn.Equals(TrangThaiXuLyTinhHuong.DaChonPhuongAn) ? null : null, TrangThaiXuLyTinhHuong.DaChonPhuongAn); await Db.SaveChangesAsync();
        var cu = new PhuongAnXuLy { MaTinhHuong = t.MaTinhHuong, NoiDung = "Phương án cũ", LaHienHanh = true }; Db.Add(cu); await Luu();
        return (t, cu);
    }
    Task<List<PhuongAnXuLy>> Ds(long t) => Db.PhuongAnXuLy.AsNoTracking().Where(x => x.MaTinhHuong == t).OrderBy(x => x.MaPhuongAn).ToListAsync();

    [Fact, Trait("MaCa", "UT-UC13-4.329-KT1")]
    public async Task BoHienHanh_KT1()
    {
        var (t, cu) = await CoPhuongAn();
        await Lay<IXuLyTinhHuongService>().GhiPhuongAnAsync(new CommandInput { Id = t.MaTinhHuong, Version = await RvTh(t.MaTinhHuong), Text = "Phương án mới" });
        var ds = await Ds(t.MaTinhHuong);
        Assert.False(ds.Single(x => x.MaPhuongAn == cu.MaPhuongAn).LaHienHanh);
        Assert.Equal(1, ds.Count(x => x.LaHienHanh));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.329-KT2")]
    public async Task BoHienHanh_KT2()
    {
        var (t, cu) = await CoPhuongAn(); var v = await RvTh(t.MaTinhHuong);
        await GoiRoiHuy(() => Lay<IXuLyTinhHuongService>().GhiPhuongAnAsync(new CommandInput { Id = t.MaTinhHuong, Version = v, Text = "Phương án mới" }));
        Assert.True((await Ds(t.MaTinhHuong)).Single().LaHienHanh);
    }

    [Fact, Trait("MaCa", "UT-UC13-4.330-KT1")]
    public async Task TaoPhuongAn_KT1()
    {
        var t = TinhHuong(); await Luu();
        await Lay<IXuLyTinhHuongService>().GhiPhuongAnAsync(new CommandInput { Id = t.MaTinhHuong, Version = await RvTh(t.MaTinhHuong), Text = "  Thuê xe khác đi đường vòng  " });
        var p = Assert.Single(await Ds(t.MaTinhHuong));
        Assert.Equal(("Thuê xe khác đi đường vòng", true), (p.NoiDung, p.LaHienHanh));
        Assert.Equal(TrangThaiXuLyTinhHuong.DaChonPhuongAn, (await Db.TinhHuongPhatSinh.AsNoTracking().SingleAsync(x => x.MaTinhHuong == t.MaTinhHuong)).TrangThaiXuLy);
    }

    [Fact, Trait("MaCa", "UT-UC13-4.330-KT2")]
    public async Task TaoPhuongAn_KT2()
    {
        var t = TinhHuong(); await Luu(); var v = await RvTh(t.MaTinhHuong);
        await GoiRoiHuy(() => Lay<IXuLyTinhHuongService>().GhiPhuongAnAsync(new CommandInput { Id = t.MaTinhHuong, Version = v, Text = "Thuê xe khác" }));
        Assert.Empty(await Ds(t.MaTinhHuong));
    }
}

/// <summary>YeuCauDatDichVu.layDaDatLienQuan – bảng 4.327 → XuLyTinhHuongService.LayDaDatLienQuanAsync.</summary>
public sealed class YeuCauDatDichVuTests(MoiTruongKiemThu mt) : CaUC13(mt)
{
    async Task<YeuCauDatDichVu> Dat(TrangThaiYeuCau tt, KeHoachChuyenDi? k = null)
    {
        var dv = D.DichVu(D.NhaCungCap()); await Db.SaveChangesAsync();
        var y = D.YeuCau(dv, Chu, tt); y.MaKeHoach = (k ?? K).MaKeHoach; await Luu();
        return y;
    }
    Task<List<YeuCauDatDichVu>> LienQuan(long k) => Lay<IXuLyTinhHuongService>().LayDaDatLienQuanAsync(k);

    [Fact, Trait("MaCa", "UT-UC13-4.327-KT1")]
    public async Task LayDaDatLienQuan_KT1()
    {
        var a = await Dat(TrangThaiYeuCau.DaXacNhan); var b = await Dat(TrangThaiYeuCau.DaXacNhan);
        Assert.Equal(new[] { a.MaYeuCau, b.MaYeuCau }.Order(), (await LienQuan(K.MaKeHoach)).Select(x => x.MaYeuCau).Order());
    }

    [Fact, Trait("MaCa", "UT-UC13-4.327-KT2")]
    public async Task LayDaDatLienQuan_KT2()
    {
        var k2 = D.KeHoach(Chu); await Luu();
        var doiChung = await Dat(TrangThaiYeuCau.DaXacNhan); await Dat(TrangThaiYeuCau.ChoPhanHoi); await Dat(TrangThaiYeuCau.DaXacNhan, k2);
        Assert.Equal(new[] { doiChung.MaYeuCau }, (await LienQuan(K.MaKeHoach)).Select(x => x.MaYeuCau));
    }

    [Fact, Trait("MaCa", "UT-UC13-4.327-KT3")]
    public async Task LayDaDatLienQuan_KT3() => Assert.Empty(await LienQuan(K.MaKeHoach));
}

/// <summary>DiaDiemDuLich.timNoiGiupGan – bảng 4.332 → TripWorkspaceService.TimNoiGiupGanAsync.</summary>
public sealed class DiaDiemDuLichTests(MoiTruongKiemThu mt) : CaUC13(mt)
{
    const decimal Vd = 11.940419m, Kd = 108.458313m; // vị trí đang đứng
    DiaDiemDuLich Noi(string loai, decimal? vd, decimal? kd, bool hien = true)
    {
        var d = D.DiaDiem(hienThi: hien); d.LoaiDiaDiem = loai; d.ViDo = vd; d.KinhDo = kd;
        return d;
    }
    Task<List<DiaDiemDuLich>> Tim(params string[] loai) => Lay<TripWorkspaceService>().TimNoiGiupGanAsync(Vd, Kd, loai.Length == 0 ? null : loai);

    [Fact, Trait("MaCa", "UT-UC13-4.332-KT1")]
    public async Task TimNoiGiupGan_KT1()
    {
        var xa = Noi("Công an", Vd + 0.02m, Kd); var gan = Noi("Y tế", Vd + 0.001m, Kd + 0.001m); await Luu();
        Assert.Equal(new[] { gan.MaDiaDiem, xa.MaDiaDiem }, (await Tim()).Select(x => x.MaDiaDiem)); // gần trước
    }

    [Fact, Trait("MaCa", "UT-UC13-4.332-KT2")]
    public async Task TimNoiGiupGan_KT2()
    {
        var doiChung = Noi("Y tế", Vd, Kd + 0.003m);
        Noi("Văn hóa", Vd, Kd + 0.001m);         // khác loại
        Noi("Y tế", Vd, Kd + 0.002m, hien: false); // đang ẩn
        Noi("Y tế", null, null);                 // chưa có tọa độ
        await Luu();
        Assert.Equal(new[] { doiChung.MaDiaDiem }, (await Tim()).Select(x => x.MaDiaDiem));
        for (var i = 0; i < 6; i++) Noi("Cứu hộ", Vd + 0.01m * (i + 1), Kd);
        await Luu();
        Assert.Equal(5, (await Tim("Cứu hộ")).Count); // tối đa 5
    }

    [Fact, Trait("MaCa", "UT-UC13-4.332-KT3")]
    public async Task TimNoiGiupGan_KT3()
    {
        var loi = await Record.ExceptionAsync(async () => Assert.Empty(await Tim("Cứu hộ khẩn cấp " + D.Dau)));
        Assert.Null(loi);
    }
}
