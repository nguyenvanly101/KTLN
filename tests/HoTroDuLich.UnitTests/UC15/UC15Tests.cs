using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC15;

/// <summary>UC15 – nhà cung cấp quản lý dịch vụ.</summary>
public abstract class CaUC15(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan TkNcc = null!;
    protected NhaCungCapDichVu Ncc = null!;
    protected CoSoDichVu Cs = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        TkNcc = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); Ncc = D.NhaCungCap(taiKhoan: TkNcc); Cs = D.CoSo(Ncc); await Luu(); DangNhap(TkNcc);
    }
    protected ServiceInput Moi() => new() { Name = "  Phòng đôi " + D.Dau + "  ", Type = "LuuTru", Description = "Phòng hướng hồ", Price = 800_000, PriceUnit = "đêm", Hours = "Nhận phòng 14:00", BranchIds = [Cs.Id], Operation = "GuiDang" };
    protected Task<int> DemDv() => Db.DichVuDuLich.CountAsync(x => x.MaNhaCungCap == Ncc.MaNhaCungCap);
}

/// <summary>NhaCungCapDichVu.kiemTraDangHoatDong – bảng 4.345 → QuanLyDichVuService.KiemTraDieuKienDangAsync; DangKyService.DangHoatDong.</summary>
public sealed class NhaCungCapDichVuTests(MoiTruongKiemThu mt) : CaUC15(mt)
{
    [Fact, Trait("MaCa", "UT-UC15-4.345-KT1")]
    public async Task KiemTraDangHoatDong_KT1() => Assert.True(await Lay<IQuanLyDichVuService>().KiemTraDieuKienDangAsync());

    [Fact, Trait("MaCa", "UT-UC15-4.345-KT2")]
    public async Task KiemTraDangHoatDong_KT2()
    {
        await Db.NhaCungCapDichVu.Where(x => x.MaNhaCungCap == Ncc.MaNhaCungCap).ExecuteUpdateAsync(u => u.SetProperty(x => x.TrangThaiQuyenHoatDong, TrangThaiQuyenHoatDong.TamDinhChi));
        Assert.False(await Lay<IQuanLyDichVuService>().KiemTraDieuKienDangAsync());
    }
}

/// <summary>CoSoDichVu.layTheoNhaCungCap – bảng 4.346 → BranchService.OwnedBranches.</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaUC15(mt)
{
    [Fact, Trait("MaCa", "UT-UC15-4.346-KT1")]
    public async Task LayTheoNhaCungCap_KT1()
    {
        var b = D.CoSo(Ncc, trangThai: "Draft", phienBan: null); await Luu();
        Assert.Equal(new[] { Cs.Id, b.Id }.Order(), (await Lay<BranchService>().OwnedBranches()).Select(x => x.Id).Order());
    }

    [Fact, Trait("MaCa", "UT-UC15-4.346-KT2")]
    public async Task LayTheoNhaCungCap_KT2()
    {
        D.CoSo(D.NhaCungCap()); await Luu();
        Assert.Equal(new[] { Cs.Id }, (await Lay<BranchService>().OwnedBranches()).Select(x => x.Id));
    }

    [Fact, Trait("MaCa", "UT-UC15-4.346-KT3")]
    public async Task LayTheoNhaCungCap_KT3()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); D.NhaCungCap(taiKhoan: tk); await Luu(); DangNhap(tk);
        Assert.Empty(await Lay<BranchService>().OwnedBranches());
    }
}

/// <summary>QuanLyDichVuService.kiemTraBatBuoc – bảng 4.347 → GuiDangAsync; ServiceKinds.ValidateService.</summary>
public sealed class QuanLyDichVuServiceTests(MoiTruongKiemThu mt) : CaUC15(mt)
{
    async Task<bool> Dang(Action<ServiceInput> sua)
    {
        var i = Moi(); sua(i);
        try { await Lay<IQuanLyDichVuService>().GuiDangAsync(i); Db.ChangeTracker.Clear(); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC15-4.347-KT1")] public async Task KiemTraBatBuoc_KT1() => Assert.True(await Dang(_ => { }));

    [Fact, Trait("MaCa", "UT-UC15-4.347-KT2")]
    public async Task KiemTraBatBuoc_KT2()
    {
        Assert.False(await Dang(i => i.Name = ""), "thiếu tên");
        Assert.False(await Dang(i => i.Type = "KhongCo"), "loại không hợp lệ");
        Assert.False(await Dang(i => i.Price = null), "thiếu giá");
        Assert.False(await Dang(i => i.PriceUnit = null), "thiếu đơn vị giá");
    }

    [Fact, Trait("MaCa", "UT-UC15-4.347-KT3")] public async Task KiemTraBatBuoc_KT3() => Assert.False(await Dang(i => i.Price = -1));
    [Fact, Trait("MaCa", "UT-UC15-4.347-KT4")] public async Task KiemTraBatBuoc_KT4() => Assert.False(await Dang(i => i.BranchIds = []));
}

/// <summary>DichVuDuLich – bảng 4.348, 4.349, 4.350.</summary>
public sealed class DichVuDuLichTests(MoiTruongKiemThu mt) : CaUC15(mt)
{
    [Fact, Trait("MaCa", "UT-UC15-4.348-KT1")]
    public async Task TaoDichVu_KT1()
    {
        var truoc = await DemDv();
        await Lay<IQuanLyDichVuService>().GuiDangAsync(Moi());
        Assert.Equal(truoc + 1, await DemDv());
        var s = await Db.DichVuDuLich.AsNoTracking().SingleAsync(x => x.MaNhaCungCap == Ncc.MaNhaCungCap);
        Assert.Equal(("Phòng đôi " + D.Dau, "LuuTru", (decimal?)800_000, "đêm", TrangThaiCongBo.ChoDuyet), (s.TenDichVu, s.LoaiDichVu, s.GiaThamKhao, s.DonViGia, s.TrangThaiCongBo));
        Assert.Equal(new[] { Cs.Id }, await Db.Set<DichVuCoSo>().Where(x => x.ServiceId == s.MaDichVu).Select(x => x.BranchId).ToListAsync());
        Assert.Equal(1, await Db.BanCapNhatDichVu.CountAsync(x => x.MaDichVu == s.MaDichVu && x.TrangThaiDuyet == TrangThaiDuyet.ChoDuyet));
    }

    [Fact, Trait("MaCa", "UT-UC15-4.348-KT2")]
    public async Task TaoDichVu_KT2()
    {
        var truoc = await DemDv();
        await GoiRoiHuy(() => Lay<IQuanLyDichVuService>().GuiDangAsync(Moi()));
        Assert.Equal(truoc, await DemDv());
    }

    // ---- 4.349 kiemTraChuCoSo → BranchService.ValidateServiceBranches
    [Fact, Trait("MaCa", "UT-UC15-4.349-KT1")]
    public async Task KiemTraChuCoSo_KT1() => Assert.Null(await Record.ExceptionAsync(() => Lay<BranchService>().ValidateServiceBranches(Ncc.MaNhaCungCap, [Cs.Id], true)));

    [Fact, Trait("MaCa", "UT-UC15-4.349-KT2")]
    public async Task KiemTraChuCoSo_KT2()
    {
        var csKhac = D.CoSo(D.NhaCungCap()); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<BranchService>().ValidateServiceBranches(Ncc.MaNhaCungCap, [Cs.Id, csKhac.Id], true));
        Assert.Equal(422, e.Status);
    }

    // ---- 4.350 capNhatVanHanh → GuiDangAsync (nhánh không đổi nội dung chính)
    async Task<(DichVuDuLich Dv, ServiceInput I)> SuaGia()
    {
        var dv = D.DichVu(Ncc); await Db.SaveChangesAsync(); Db.Add(new DichVuCoSo { ServiceId = dv.MaDichVu, BranchId = Cs.Id }); await Luu();
        var i = await Lay<IQuanLyDichVuService>().MoBieuMauAsync(dv.MaDichVu, false);
        i.Price = 550_000; i.Hours = "Mở cửa 06:00 – 23:00"; i.Operation = "GuiDang";
        return (dv, i);
    }

    [Fact, Trait("MaCa", "UT-UC15-4.350-KT1")]
    public async Task CapNhatVanHanh_KT1()
    {
        var (dv, i) = await SuaGia();
        await Lay<IQuanLyDichVuService>().GuiDangAsync(i);
        var sau = await Db.DichVuDuLich.AsNoTracking().SingleAsync(x => x.MaDichVu == dv.MaDichVu);
        Assert.True(i.AppliedNow);
        Assert.Equal(((decimal?)550_000, "Mở cửa 06:00 – 23:00", dv.TenDichVu, TrangThaiCongBo.DaDuyet), (sau.GiaThamKhao, sau.ThoiGianPhucVu, sau.TenDichVu, sau.TrangThaiCongBo));
    }

    [Fact, Trait("MaCa", "UT-UC15-4.350-KT2")]
    public async Task CapNhatVanHanh_KT2()
    {
        var (dv, i) = await SuaGia();
        await GoiRoiHuy(() => Lay<IQuanLyDichVuService>().GuiDangAsync(i));
        Assert.Equal((decimal?)500_000, (await Db.DichVuDuLich.AsNoTracking().SingleAsync(x => x.MaDichVu == dv.MaDichVu)).GiaThamKhao);
    }
}
