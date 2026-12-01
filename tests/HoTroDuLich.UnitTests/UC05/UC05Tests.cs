using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC05;

/// <summary>UC05 – lập kế hoạch chuyến đi.</summary>
public abstract class CaUC05(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); await Luu(); DangNhap(Khach);
    }
    protected async Task<KeHoachChuyenDi> KeHoach(DateOnly? bd = null, DateOnly? kt = null, TaiKhoan? chu = null)
    {
        var k = D.KeHoach(chu ?? Khach); await Db.SaveChangesAsync();
        if (bd != null) { k.NgayBatDau = bd.Value; k.NgayKetThuc = kt ?? bd.Value; }
        await Luu();
        return k;
    }
    protected async Task<string> Rv(long plan) => NghiepVuService.Token((await Db.KeHoachChuyenDi.AsNoTracking().SingleAsync(x => x.MaKeHoach == plan)).RowVersion);
    protected HoatDongLichTrinh HoatDong(KeHoachChuyenDi k, DateOnly ngay, TimeOnly? gio = null, int? phut = null, long? diaDiem = null, long? dichVu = null)
    {
        Db.SaveChanges();
        var a = new HoatDongLichTrinh { MaKeHoach = k.MaKeHoach, Ngay = ngay, Gio = gio, ThuTu = 1, NoiDung = "Hoạt động " + D.Dau, MaDiaDiem = diaDiem, MaDichVu = dichVu, ThoiLuongPhut = phut };
        Db.Add(a);
        return a;
    }
}

/// <summary>LapKeHoachService.kiemTraHopLe – bảng 4.217 → CapNhatThongTinAsync (Validate, Dates, Ensure).</summary>
public sealed class LapKeHoachServiceTests(MoiTruongKiemThu mt) : CaUC05(mt)
{
    static readonly DateOnly Nay = new(2027, 6, 15);
    PlanInput HopLe() => new() { Name = "Đà Lạt cuối tuần", Destination = "Đà Lạt", Start = Nay.AddDays(5), End = Nay.AddDays(7), Budget = 5_000_000 };
    async Task<string?> Loi(PlanInput i)
    {
        HomNay(Nay);
        try { await Lay<ILapKeHoachService>().CapNhatThongTinAsync(i); return null; }
        catch (BusinessException e) { Assert.Equal("0201-01", e.Code); return e.Field ?? ""; }
    }

    [Fact, Trait("MaCa", "UT-UC05-4.217-KT1")] public async Task KiemTraHopLe_KT1() => Assert.Null(await Loi(HopLe()));

    [Fact, Trait("MaCa", "UT-UC05-4.217-KT2")]
    public async Task KiemTraHopLe_KT2()
    {
        var a = HopLe(); a.Name = ""; Assert.Equal("Name", await Loi(a));
        var b = HopLe(); b.Destination = ""; Assert.Equal("Destination", await Loi(b));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.217-KT3")]
    public async Task KiemTraHopLe_KT3() { var i = HopLe(); i.End = i.Start.AddDays(-1); Assert.Equal("End", await Loi(i)); }

    [Fact, Trait("MaCa", "UT-UC05-4.217-KT4")]
    public async Task KiemTraHopLe_KT4() { var i = HopLe(); i.Budget = -1; Assert.Equal("Budget", await Loi(i)); }

    [Fact, Trait("MaCa", "UT-UC05-4.217-BS1")]
    public async Task KiemTraHopLe_BS1() { var i = HopLe(); i.Start = Nay; i.End = Nay; Assert.Null(await Loi(i)); }

    [Fact, Trait("MaCa", "UT-UC05-4.217-BS2")]
    public async Task KiemTraHopLe_BS2() { var i = HopLe(); i.Start = Nay; i.End = Nay.AddDays(-1); Assert.Equal("End", await Loi(i)); }
}

/// <summary>KeHoachChuyenDi – bảng 4.218, 4.219, 4.222, 4.228.</summary>
public sealed class KeHoachChuyenDiTests(MoiTruongKiemThu mt) : CaUC05(mt)
{
    Task<int> Dem() => Db.KeHoachChuyenDi.CountAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan);
    PlanInput Moi() => new() { Name = "  Hà Giang mùa hoa  ", Destination = "Hà Giang", Start = HomNayThat.AddDays(10), End = HomNayThat.AddDays(13), Budget = 8_000_000 };

    // ---- 4.218 taoKeHoach → CapNhatThongTinAsync (nhánh Id = 0)
    [Fact, Trait("MaCa", "UT-UC05-4.218-KT1")]
    public async Task TaoKeHoach_KT1()
    {
        var truoc = await Dem(); var i = Moi();
        var id = await Lay<ILapKeHoachService>().CapNhatThongTinAsync(i);
        Assert.Equal(truoc + 1, await Dem());
        var k = await Db.KeHoachChuyenDi.AsNoTracking().SingleAsync(x => x.MaKeHoach == id);
        Assert.Equal(("Hà Giang mùa hoa", "Hà Giang", i.Start, i.End, (decimal?)8_000_000, TrangThaiKeHoach.Nhap), (k.TenKeHoach, k.NoiDen, k.NgayBatDau, k.NgayKetThuc, k.NganSachDuKien, k.TrangThai));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.218-KT2")]
    public async Task TaoKeHoach_KT2()
    {
        var truoc = await Dem();
        await GoiRoiHuy(() => Lay<ILapKeHoachService>().CapNhatThongTinAsync(Moi()));
        Assert.Equal(truoc, await Dem());
    }

    // ---- 4.219 kiemTraChuChuyen → LapKeHoachService.LaChuKeHoach
    [Fact, Trait("MaCa", "UT-UC05-4.219-KT1")]
    public async Task KiemTraChuChuyen_KT1() { var k = await KeHoach(); Assert.True(await Lay<IKeHoach>().LaChuKeHoach(Khach.MaTaiKhoan, k.MaKeHoach)); }

    [Fact, Trait("MaCa", "UT-UC05-4.219-KT2")]
    public async Task KiemTraChuChuyen_KT2() { var k = await KeHoach(chu: D.TaiKhoan()); Assert.False(await Lay<IKeHoach>().LaChuKeHoach(Khach.MaTaiKhoan, k.MaKeHoach)); }

    // ---- 4.222 kiemTraTrongKhoangNgay → ThemHoatDongAsync (Ensure 0201-03)
    async Task<bool> ThemNgay(KeHoachChuyenDi k, DateOnly ngay)
    {
        try { await Lay<ILapKeHoachService>().ThemHoatDongAsync(new ActivityInput { PlanId = k.MaKeHoach, Version = await Rv(k.MaKeHoach), Date = ngay, Content = "Tham quan" }); Db.ChangeTracker.Clear(); return true; }
        catch (BusinessException e) when (e.Code == "0201-03") { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC05-4.222-KT1")]
    public async Task KiemTraTrongKhoangNgay_KT1() { var k = await KeHoach(); Assert.True(await ThemNgay(k, k.NgayBatDau.AddDays(1))); }

    [Fact, Trait("MaCa", "UT-UC05-4.222-KT2")]
    public async Task KiemTraTrongKhoangNgay_KT2() { var k = await KeHoach(); Assert.False(await ThemNgay(k, k.NgayKetThuc.AddDays(1))); }

    [Fact, Trait("MaCa", "UT-UC05-4.222-BS1")]
    public async Task KiemTraTrongKhoangNgay_BS1()
    {
        var k = await KeHoach(new DateOnly(2027, 7, 10), new DateOnly(2027, 7, 12));
        Assert.Equal(new[] { false, true, true, false }, new[] { await ThemNgay(k, new(2027, 7, 9)), await ThemNgay(k, new(2027, 7, 10)), await ThemNgay(k, new(2027, 7, 12)), await ThemNgay(k, new(2027, 7, 13)) });
    }

    // ---- 4.228 capNhatTrangThai → LapKeHoachService.ChapNhanAsync
    Task<KeHoachChuyenDi> Doc(long id) => Db.KeHoachChuyenDi.AsNoTracking().SingleAsync(x => x.MaKeHoach == id);
    static string AnhChup(KeHoachChuyenDi k) => $"{k.TrangThai}|{k.ThoiDiemCapNhat:O}|{NghiepVuService.Token(k.RowVersion)}";

    [Fact, Trait("MaCa", "UT-UC05-4.228-KT1")]
    public async Task CapNhatTrangThai_KT1()
    {
        var k = await KeHoach();
        await Lay<ILapKeHoachService>().ChapNhanAsync(new CommandInput { Id = k.MaKeHoach, Version = await Rv(k.MaKeHoach), Decision = "DaChapNhan" });
        Assert.Equal(TrangThaiKeHoach.DaChapNhan, (await Doc(k.MaKeHoach)).TrangThai);
    }

    [Fact, Trait("MaCa", "UT-UC05-4.228-KT2")]
    public async Task CapNhatTrangThai_KT2()
    {
        var k = await KeHoach(); await Db.KeHoachChuyenDi.Where(x => x.MaKeHoach == k.MaKeHoach).ExecuteUpdateAsync(u => u.SetProperty(x => x.TrangThai, TrangThaiKeHoach.DaChapNhan));
        var truoc = AnhChup(await Doc(k.MaKeHoach));
        try { await Lay<ILapKeHoachService>().ChapNhanAsync(new CommandInput { Id = k.MaKeHoach, Version = await Rv(k.MaKeHoach), Decision = "DaChapNhan" }); } catch (BusinessException) { }
        Db.ChangeTracker.Clear();
        Assert.Equal(truoc, AnhChup(await Doc(k.MaKeHoach))); // đã chấp nhận rồi: không thuộc tập nguồn (Nháp) → giữ nguyên
    }

    [Fact, Trait("MaCa", "UT-UC05-4.228-KT3")]
    public async Task CapNhatTrangThai_KT3()
    {
        var k = await KeHoach(); var cu = await Rv(k.MaKeHoach);
        await Db.KeHoachChuyenDi.Where(x => x.MaKeHoach == k.MaKeHoach).ExecuteUpdateAsync(u => u.SetProperty(x => x.NoiDen, "Đà Lạt (sửa)"));
        var truoc = AnhChup(await Doc(k.MaKeHoach));
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ILapKeHoachService>().ChapNhanAsync(new CommandInput { Id = k.MaKeHoach, Version = cu, Decision = "DaChapNhan" }));
        Assert.Equal("0201-05", e.Code);
        Assert.Equal(truoc, AnhChup(await Doc(k.MaKeHoach)));
    }

    // ---- 4.225 kiemTraNganSach → LapKeHoachService.KiemTraNganSachAsync (cảnh báo, không chặn lưu)
    async Task<(KeHoachChuyenDi K, int Dem)> KeHoachCoChiPhi(decimal nganSach, params decimal[] chiPhi)
    {
        var k = D.KeHoach(Khach); k.NganSachDuKien = nganSach; await Db.SaveChangesAsync();
        foreach (var c in chiPhi) HoatDong(k, k.NgayBatDau).ChiPhiDuKien = c;
        await Luu();
        return (k, chiPhi.Length);
    }

    [Fact, Trait("MaCa", "UT-UC05-4.225-KT1")]
    public async Task KiemTraNganSach_KT1()
    {
        var (k, n) = await KeHoachCoChiPhi(1_000_000, 700_000, 400_000);
        Assert.True(await Lay<ILapKeHoachService>().KiemTraNganSachAsync(k.MaKeHoach)); // 1.100.000 > 1.000.000
        Assert.Equal(n, await Db.HoatDongLichTrinh.CountAsync(x => x.MaKeHoach == k.MaKeHoach));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.225-KT2")]
    public async Task KiemTraNganSach_KT2()
    {
        var (k, n) = await KeHoachCoChiPhi(1_000_000, 600_000, 400_000);
        Assert.False(await Lay<ILapKeHoachService>().KiemTraNganSachAsync(k.MaKeHoach)); // bằng ngân sách: không vượt
        Assert.Equal(n, await Db.HoatDongLichTrinh.CountAsync(x => x.MaKeHoach == k.MaKeHoach));
    }
}

/// <summary>DiaDiemDuLich.layViTri – bảng 4.220 → TripWorkspaceService.Locations (qua Open).</summary>
public sealed class DiaDiemDuLichTests(MoiTruongKiemThu mt) : CaUC05(mt)
{
    [Fact, Trait("MaCa", "UT-UC05-4.220-KT1")]
    public async Task LayViTri_KT1()
    {
        var k = await KeHoach(); var dd = D.DiaDiem(); D.DiaDiem(); await Db.SaveChangesAsync(); var a = HoatDong(k, k.NgayBatDau, diaDiem: dd.MaDiaDiem); await Luu();
        var kq = await Lay<TripWorkspaceService>().Open(k.MaKeHoach);
        Assert.True(kq.Locations.ContainsKey(a.MaHoatDong));
        // Đặc tả: đọc ViDo, KinhDo của DiaDiemDuLich(maDiaDiem).
        Assert.NotNull(typeof(DiaDiemDuLich).GetProperty("ViDo"));
        Assert.NotNull(typeof(DiaDiemDuLich).GetProperty("KinhDo"));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.220-KT2")]
    public async Task LayViTri_KT2()
    {
        var k = await KeHoach(); var an = D.DiaDiem(hienThi: false); await Db.SaveChangesAsync(); var a = HoatDong(k, k.NgayBatDau, diaDiem: an.MaDiaDiem); await Luu();
        Assert.False((await Lay<TripWorkspaceService>().Open(k.MaKeHoach)).Locations.ContainsKey(a.MaHoatDong));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.220-KT3")]
    public async Task LayViTri_KT3()
    {
        var k = await KeHoach(); var a = HoatDong(k, k.NgayBatDau); await Luu(); // hoạt động không gắn địa điểm nào
        Assert.False((await Lay<TripWorkspaceService>().Open(k.MaKeHoach)).Locations.ContainsKey(a.MaHoatDong));
    }
}

/// <summary>DichVuDuLich.layGiaThamKhao – bảng 4.221 → DiscoveryService.Hydrate (PriceFrom = GiaThamKhao), quan sát qua Detail.</summary>
public sealed class DichVuDuLichTests(MoiTruongKiemThu mt) : CaUC05(mt)
{
    async Task<DiscoveryEntry> MucDichVu(TrangThaiCongBo congBo = TrangThaiCongBo.DaDuyet, decimal gia = 750_000)
    {
        var dv = D.DichVu(D.NhaCungCap(), congBo: congBo); await Db.SaveChangesAsync(); dv.GiaThamKhao = gia;
        var e = D.MucTraCuu(kind: "Service"); e.ServiceId = dv.MaDichVu; e.PriceFrom = 1; await Luu();
        return e;
    }

    [Fact, Trait("MaCa", "UT-UC05-4.221-KT1")]
    public async Task LayGiaThamKhao_KT1() { var e = await MucDichVu(); D.DichVu(D.NhaCungCap()); await Luu(); Assert.Equal(750_000m, (await Lay<DiscoveryService>().Detail(e.Id)).Entry.PriceFrom); }

    [Fact, Trait("MaCa", "UT-UC05-4.221-KT2")]
    public async Task LayGiaThamKhao_KT2()
    {
        var e = await MucDichVu(TrangThaiCongBo.NgungCongBo);
        var loi = await Assert.ThrowsAsync<BusinessException>(() => Lay<DiscoveryService>().Detail(e.Id));
        Assert.Equal(404, loi.Status);
    }

    [Fact, Trait("MaCa", "UT-UC05-4.221-KT3")]
    public async Task LayGiaThamKhao_KT3()
    {
        var ma = (await Db.Set<DiscoveryEntry>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        var loi = await Assert.ThrowsAsync<BusinessException>(() => Lay<DiscoveryService>().Detail(ma));
        Assert.Equal(404, loi.Status);
    }
}

/// <summary>HoatDongLichTrinh – bảng 4.223, 4.224, 4.230.</summary>
public sealed class HoatDongLichTrinhTests(MoiTruongKiemThu mt) : CaUC05(mt)
{
    Task<int> Dem(long k) => Db.HoatDongLichTrinh.CountAsync(x => x.MaKeHoach == k);

    // ---- 4.223 taoHoatDong → ThemHoatDongAsync (Id = 0)
    [Fact, Trait("MaCa", "UT-UC05-4.223-KT1")]
    public async Task TaoHoatDong_KT1()
    {
        var k = await KeHoach(); var dd = D.DiaDiem(); await Luu();
        await Lay<ILapKeHoachService>().ThemHoatDongAsync(new ActivityInput { PlanId = k.MaKeHoach, Version = await Rv(k.MaKeHoach), Date = k.NgayBatDau, Time = new TimeOnly(8, 30), Content = "  Tham quan chợ  ", Cost = 100_000, PlaceId = dd.MaDiaDiem });
        var a = Assert.Single(await Db.HoatDongLichTrinh.AsNoTracking().Where(x => x.MaKeHoach == k.MaKeHoach).ToListAsync());
        Assert.Equal((k.NgayBatDau, (TimeOnly?)new TimeOnly(8, 30), "Tham quan chợ", (decimal?)100_000, (long?)dd.MaDiaDiem, 1), (a.Ngay, a.Gio, a.NoiDung, a.ChiPhiDuKien, a.MaDiaDiem, a.ThuTu));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.223-KT2")]
    public async Task TaoHoatDong_KT2()
    {
        var k = await KeHoach(); var v = await Rv(k.MaKeHoach);
        await GoiRoiHuy(() => Lay<ILapKeHoachService>().ThemHoatDongAsync(new ActivityInput { PlanId = k.MaKeHoach, Version = v, Date = k.NgayBatDau, Content = "Tham quan" }));
        Assert.Equal(0, await Dem(k.MaKeHoach));
    }

    // ---- 4.224 kiemTraTrungGio → JourneyService.Warnings (static)
    static HoatDongLichTrinh Hd(long id, DateOnly ngay, int gio, int phut, int? thoiLuong, int thuTu) => new() { MaHoatDong = id, Ngay = ngay, Gio = new TimeOnly(gio, phut), ThoiLuongPhut = thoiLuong, ThuTu = thuTu, NoiDung = "HĐ " + id };

    [Fact, Trait("MaCa", "UT-UC05-4.224-KT1")]
    public void KiemTraTrungGio_KT1()
    {
        var d = new DateOnly(2027, 7, 10);
        Assert.Contains(JourneyService.Warnings([Hd(1, d, 8, 0, 90, 1), Hd(2, d, 9, 0, 60, 2)]), w => w.ActivityId == 2);
    }

    [Fact, Trait("MaCa", "UT-UC05-4.224-KT2")]
    public void KiemTraTrungGio_KT2()
    {
        var d = new DateOnly(2027, 7, 10);
        Assert.Empty(JourneyService.Warnings([Hd(1, d, 8, 0, 60, 1), Hd(2, d, 10, 0, 60, 2), Hd(3, d.AddDays(1), 8, 30, 60, 1)]));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.224-BS1")]
    public void KiemTraTrungGio_BS1()
    {
        var d = new DateOnly(2027, 7, 10);
        Assert.Contains(JourneyService.Warnings([Hd(1, d, 8, 0, 60, 1), Hd(2, d, 8, 59, 30, 2)]), w => w.ActivityId == 2);
        Assert.DoesNotContain(JourneyService.Warnings([Hd(1, d, 8, 0, 60, 1), Hd(2, d, 9, 0, 30, 2)]), w => w.ActivityId == 2);
    }

    // ---- 4.230 capNhat → LapKeHoachService.SuaHoatDongAsync
    async Task<(KeHoachChuyenDi K, HoatDongLichTrinh A)> CoHoatDong() { var k = await KeHoach(); var a = HoatDong(k, k.NgayBatDau, new TimeOnly(8, 0)); await Luu(); return (k, a); }
    Task<HoatDongLichTrinh?> DocHd(long id) => Db.HoatDongLichTrinh.AsNoTracking().SingleOrDefaultAsync(x => x.MaHoatDong == id);

    [Fact, Trait("MaCa", "UT-UC05-4.230-KT1")]
    public async Task CapNhat_KT1()
    {
        var (k, a) = await CoHoatDong();
        await Lay<ILapKeHoachService>().SuaHoatDongAsync(new ActivityInput { Id = a.MaHoatDong, PlanId = k.MaKeHoach, Version = await Rv(k.MaKeHoach), Date = k.NgayBatDau, Time = new TimeOnly(9, 30), Content = "Đổi sang ăn sáng" });
        var sau = await DocHd(a.MaHoatDong);
        Assert.Equal(((TimeOnly?)new TimeOnly(9, 30), "Đổi sang ăn sáng"), (sau!.Gio, sau.NoiDung));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.230-KT2")]
    public async Task CapNhat_KT2()
    {
        var (k, a) = await CoHoatDong(); var v = await Rv(k.MaKeHoach);
        await Db.HoatDongLichTrinh.Where(x => x.MaHoatDong == a.MaHoatDong).ExecuteDeleteAsync(); // người khác vừa xóa
        await Assert.ThrowsAsync<BusinessException>(() => Lay<ILapKeHoachService>().SuaHoatDongAsync(new ActivityInput { Id = a.MaHoatDong, PlanId = k.MaKeHoach, Version = v, Date = k.NgayBatDau, Content = "Sửa" }));
        Assert.Null(await DocHd(a.MaHoatDong));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.230-KT3")]
    public async Task CapNhat_KT3()
    {
        var (k, a) = await CoHoatDong(); var cu = await Rv(k.MaKeHoach);
        await Db.KeHoachChuyenDi.Where(x => x.MaKeHoach == k.MaKeHoach).ExecuteUpdateAsync(u => u.SetProperty(x => x.NoiDen, "Đà Lạt (sửa)"));
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ILapKeHoachService>().SuaHoatDongAsync(new ActivityInput { Id = a.MaHoatDong, PlanId = k.MaKeHoach, Version = cu, Date = k.NgayBatDau, Content = "Sửa" }));
        Assert.Equal("0201-05", e.Code);
        Assert.Equal("Hoạt động " + D.Dau, (await DocHd(a.MaHoatDong))!.NoiDung);
    }
}

/// <summary>MucChuanBi.taoMuc – bảng 4.226 → ProductService.SavePreparation.</summary>
public sealed class MucChuanBiTests(MoiTruongKiemThu mt) : CaUC05(mt)
{
    [Fact, Trait("MaCa", "UT-UC05-4.226-KT1")]
    public async Task TaoMuc_KT1()
    {
        var k = await KeHoach();
        await Lay<ProductService>().SavePreparation(new ChecklistInput { PlanId = k.MaKeHoach, Title = "  Mang áo ấm  ", Category = "HanhLy", Due = k.NgayBatDau.AddDays(-1), Remind = true });
        var m = Assert.Single(await Db.MucChuanBi.AsNoTracking().Where(x => x.MaKeHoach == k.MaKeHoach).ToListAsync());
        Assert.Equal(("Mang áo ấm", "HanhLy", (DateOnly?)k.NgayBatDau.AddDays(-1), true, false), (m.NoiDung, m.Nhom, m.HanHoanThanh, m.NhacHan, m.DaHoanThanh));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.226-KT2")]
    public async Task TaoMuc_KT2()
    {
        var k = await KeHoach();
        await GoiRoiHuy(() => Lay<ProductService>().SavePreparation(new ChecklistInput { PlanId = k.MaKeHoach, Title = "Mang áo ấm", Category = "HanhLy" }));
        Assert.Equal(0, await Db.MucChuanBi.CountAsync(x => x.MaKeHoach == k.MaKeHoach));
    }
}

/// <summary>GhiChuNgay.luu – bảng 4.227 → PlanBoardService.Save (TripDayNote).</summary>
public sealed class GhiChuNgayTests(MoiTruongKiemThu mt) : CaUC05(mt)
{
    PlanDraft Nhap() => new() { Name = "Sa Pa " + D.Dau, Destination = "Sa Pa", Start = HomNayThat.AddDays(12), Days = 3, Notes = [new DayNoteDto { Day = 2, Text = "  Dậy sớm săn mây  " }] };

    [Fact, Trait("MaCa", "UT-UC05-4.227-KT1")]
    public async Task Luu_KT1()
    {
        var id = await Lay<PlanBoardService>().Save(Nhap());
        var n = Assert.Single(await Db.Set<TripDayNote>().AsNoTracking().Where(x => x.PlanId == id).ToListAsync());
        Assert.Equal((2, "Dậy sớm săn mây"), (n.DayNo, n.Note));
    }

    [Fact, Trait("MaCa", "UT-UC05-4.227-KT2")]
    public async Task Luu_KT2()
    {
        var truoc = await Db.Set<TripDayNote>().CountAsync();
        await GoiRoiHuy(() => Lay<PlanBoardService>().Save(Nhap()));
        Assert.Equal(truoc, await Db.Set<TripDayNote>().CountAsync());
    }
}

/// <summary>ChiaSeChuyenDi.taoChiaSe – bảng 4.229 → JourneyService.CreateShare.</summary>
public sealed class ChiaSeChuyenDiTests(MoiTruongKiemThu mt) : CaUC05(mt)
{
    [Fact, Trait("MaCa", "UT-UC05-4.229-KT1")]
    public async Task TaoChiaSe_KT1()
    {
        var k = await KeHoach(); HoatDong(k, k.NgayBatDau); await Luu();
        var link = await Lay<JourneyService>().CreateShare(new ShareTripInput { PlanId = k.MaKeHoach, Days = 7, AgreeToShare = true, IncludeBudget = true });
        var c = Assert.Single(await Db.ChiaSeChuyenDi.AsNoTracking().Where(x => x.MaKeHoach == k.MaKeHoach).ToListAsync());
        Assert.StartsWith("/s/", link);
        Assert.Equal((true, false, false), (c.ChiaSeNganSach, c.ChiaSeDichVu, c.DaThuHoi));
        Assert.InRange((c.HanSuDung - c.ThoiDiemTao).TotalDays, 6.99, 7.01);
        Assert.NotEqual(link[3..], c.TokenHash); // chỉ lưu băm của mã truy cập
    }

    [Fact, Trait("MaCa", "UT-UC05-4.229-KT2")]
    public async Task TaoChiaSe_KT2()
    {
        var k = await KeHoach();
        await GoiRoiHuy(() => Lay<JourneyService>().CreateShare(new ShareTripInput { PlanId = k.MaKeHoach, Days = 7, AgreeToShare = true }));
        Assert.Equal(0, await Db.ChiaSeChuyenDi.CountAsync(x => x.MaKeHoach == k.MaKeHoach));
    }
}
