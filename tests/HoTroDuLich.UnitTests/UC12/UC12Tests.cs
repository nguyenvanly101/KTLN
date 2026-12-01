using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC12;

/// <summary>UC12 – chuyến đi hôm nay: khởi hành, đánh dấu hoạt động, ghi chi tiêu, kết thúc.</summary>
public abstract class CaUC12(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Chu = null!;
    protected KeHoachChuyenDi K = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Chu = D.TaiKhoan(); K = D.KeHoach(Chu); await Db.SaveChangesAsync();
        K.NgayBatDau = HomNayThat; K.NgayKetThuc = HomNayThat.AddDays(2); await Luu(); DangNhap(Chu);
    }
    protected HoatDongLichTrinh Hd(DateOnly ngay, TimeOnly? gio = null, int thuTu = 1, KeHoachChuyenDi? k = null)
    {
        var a = new HoatDongLichTrinh { MaKeHoach = (k ?? K).MaKeHoach, Ngay = ngay, Gio = gio, ThuTu = thuTu, NoiDung = "HĐ " + D.Dau };
        Db.Add(a);
        return a;
    }
    protected async Task<string> Rv() => NghiepVuService.Token((await Db.KeHoachChuyenDi.AsNoTracking().SingleAsync(x => x.MaKeHoach == K.MaKeHoach)).RowVersion);
    protected Task<TripProgress?> TienDo() => Db.Set<TripProgress>().AsNoTracking().SingleOrDefaultAsync(x => x.PlanId == K.MaKeHoach);
}

/// <summary>TienDoChuyenDi – bảng 4.312, 4.319.</summary>
public sealed class TienDoChuyenDiTests(MoiTruongKiemThu mt) : CaUC12(mt)
{
    [Fact, Trait("MaCa", "UT-UC12-4.312-KT1")]
    public async Task GhiKhoiHanh_KT1()
    {
        await Lay<JourneyService>().Depart(K.MaKeHoach);
        var t = await TienDo();
        Assert.NotNull(t!.DepartedAt); Assert.Null(t.FinishedAt);
    }

    [Fact, Trait("MaCa", "UT-UC12-4.312-KT2")]
    public async Task GhiKhoiHanh_KT2()
    {
        await GoiRoiHuy(() => Lay<JourneyService>().Depart(K.MaKeHoach));
        Assert.Null(await TienDo());
    }

    [Fact, Trait("MaCa", "UT-UC12-4.319-KT1")]
    public async Task GhiKetThuc_KT1()
    {
        Db.Add(new TripProgress { PlanId = K.MaKeHoach, DepartedAt = DateTime.UtcNow.AddHours(-5) }); await Luu();
        await Lay<JourneyService>().Finish(K.MaKeHoach);
        Assert.NotNull((await TienDo())!.FinishedAt);
    }

    [Fact, Trait("MaCa", "UT-UC12-4.319-KT2")]
    public async Task GhiKetThuc_KT2()
    {
        Db.Add(new TripProgress { PlanId = K.MaKeHoach, DepartedAt = DateTime.UtcNow.AddHours(-5) }); await Luu();
        await GoiRoiHuy(() => Lay<JourneyService>().Finish(K.MaKeHoach));
        Assert.Null((await TienDo())!.FinishedAt);
    }
}

/// <summary>HoatDongLichTrinh – bảng 4.313, 4.315.</summary>
public sealed class HoatDongLichTrinhTests(MoiTruongKiemThu mt) : CaUC12(mt)
{
    // ---- 4.313 layTheoNgay → JourneyService.Day
    [Fact, Trait("MaCa", "UT-UC12-4.313-KT1")]
    public async Task LayTheoNgay_KT1()
    {
        var muon = Hd(HomNayThat, new TimeOnly(10, 0), 1); var som = Hd(HomNayThat, new TimeOnly(8, 0), 2); await Luu();
        Assert.Equal(new[] { som.MaHoatDong, muon.MaHoatDong }, (await Lay<JourneyService>().Day(K.MaKeHoach)).Items.Select(x => x.MaHoatDong)); // sắp theo Gio, ThuTu
    }

    [Fact, Trait("MaCa", "UT-UC12-4.313-KT2")]
    public async Task LayTheoNgay_KT2()
    {
        var doiChung = Hd(HomNayThat, new TimeOnly(9, 0)); Hd(HomNayThat.AddDays(1), new TimeOnly(9, 0)); var khac = D.KeHoach(Chu); await Db.SaveChangesAsync(); Hd(HomNayThat, k: khac); await Luu();
        Assert.Equal(new[] { doiChung.MaHoatDong }, (await Lay<JourneyService>().Day(K.MaKeHoach)).Items.Select(x => x.MaHoatDong));
    }

    [Fact, Trait("MaCa", "UT-UC12-4.313-KT3")]
    public async Task LayTheoNgay_KT3() { Hd(HomNayThat.AddDays(1)); await Luu(); Assert.Empty((await Lay<JourneyService>().Day(K.MaKeHoach)).Items); }

    // ---- 4.315 capNhatTrangThai → JourneyService.Complete
    [Fact, Trait("MaCa", "UT-UC12-4.315-KT1")]
    public async Task CapNhatTrangThai_KT1()
    {
        var a = Hd(HomNayThat); await Luu();
        await Lay<JourneyService>().Complete(K.MaKeHoach, new CommandInput { Id = a.MaHoatDong, Version = await Rv(), Decision = "Done" });
        var sau = await Db.HoatDongLichTrinh.AsNoTracking().SingleAsync(x => x.MaHoatDong == a.MaHoatDong);
        Assert.NotNull(sau.HoanThanhLuc); Assert.Null(sau.BoQuaLuc);
    }

    [Fact, Trait("MaCa", "UT-UC12-4.315-KT2")]
    public async Task CapNhatTrangThai_KT2()
    {
        var a = Hd(HomNayThat); await Luu(); var v = await Rv();
        await GoiRoiHuy(() => Lay<JourneyService>().Complete(K.MaKeHoach, new CommandInput { Id = a.MaHoatDong, Version = v, Decision = "Done" }));
        Assert.Null((await Db.HoatDongLichTrinh.AsNoTracking().SingleAsync(x => x.MaHoatDong == a.MaHoatDong)).HoanThanhLuc);
    }
}

/// <summary>ChuyenDiHomNayService – bảng 4.314 (Complete: Ngay ≤ HomNay), 4.316 (SaveExpense: SpentOn ≤ hôm nay).</summary>
public sealed class ChuyenDiHomNayServiceTests(MoiTruongKiemThu mt) : CaUC12(mt)
{
    async Task<bool> DanhDau(DateOnly ngay)
    {
        var a = Hd(ngay); await Luu();
        try { await Lay<JourneyService>().Complete(K.MaKeHoach, new CommandInput { Id = a.MaHoatDong, Version = await Rv(), Decision = "Done" }); return true; }
        catch (BusinessException e) when (e.Status == 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC12-4.314-KT1")] public async Task KiemTraNgayHoatDong_KT1() => Assert.True(await DanhDau(HomNayThat));
    [Fact, Trait("MaCa", "UT-UC12-4.314-KT2")] public async Task KiemTraNgayHoatDong_KT2() => Assert.False(await DanhDau(HomNayThat.AddDays(1)));

    [Fact, Trait("MaCa", "UT-UC12-4.314-BS1")]
    public async Task KiemTraNgayHoatDong_BS1()
    {
        HomNay(new DateOnly(2027, 6, 15));
        Assert.True(await DanhDau(new DateOnly(2027, 6, 15)));
        Assert.False(await DanhDau(new DateOnly(2027, 6, 16)));
    }

    async Task<bool> GhiChi(DateOnly ngay)
    {
        try { await Lay<ProductService>().SaveExpense(new ExpenseInput { PlanId = K.MaKeHoach, Title = "Ăn trưa", Category = "AnUong", Amount = 150_000, SpentOn = ngay, SubmissionId = Guid.NewGuid() }); Db.ChangeTracker.Clear(); return true; }
        catch (BusinessException e) when (e.Status == 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC12-4.316-KT1")] public async Task KiemTraNgayChi_KT1() => Assert.True(await GhiChi(HomNayThat));
    [Fact, Trait("MaCa", "UT-UC12-4.316-KT2")] public async Task KiemTraNgayChi_KT2() => Assert.False(await GhiChi(HomNayThat.AddDays(1)));

    [Fact, Trait("MaCa", "UT-UC12-4.316-BS1")]
    public async Task KiemTraNgayChi_BS1()
    {
        HomNay(new DateOnly(2027, 6, 15));
        Assert.True(await GhiChi(new DateOnly(2027, 6, 15)), "ngày chi = hôm nay (đồng hồ giả) phải hợp lệ");
        Assert.False(await GhiChi(new DateOnly(2027, 6, 16)));
    }
}

/// <summary>KhoanChiChuyenDi – bảng 4.317, 4.318 → ProductService.SaveExpense.</summary>
public sealed class KhoanChiChuyenDiTests(MoiTruongKiemThu mt) : CaUC12(mt)
{
    ExpenseInput Chi(Guid g, long? plan = null) => new() { PlanId = plan ?? K.MaKeHoach, Title = "  Vé cáp treo  ", Category = "HoatDong", Amount = 350_000, SpentOn = HomNayThat, Notes = "2 vé", SubmissionId = g };
    Task<int> Dem(long plan) => Db.KhoanChiChuyenDi.CountAsync(x => x.MaKeHoach == plan);

    [Fact, Trait("MaCa", "UT-UC12-4.317-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        await Lay<ProductService>().SaveExpense(Chi(g)); Db.ChangeTracker.Clear();
        await Lay<ProductService>().SaveExpense(Chi(g)); Db.ChangeTracker.Clear(); // gửi lại cùng lượt
        Assert.Equal(1, await Dem(K.MaKeHoach));
    }

    [Fact, Trait("MaCa", "UT-UC12-4.317-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        await Lay<ProductService>().SaveExpense(Chi(g)); Db.ChangeTracker.Clear();
        var b = D.TaiKhoan(); var kb = D.KeHoach(b); await Luu(); DangNhap(b);
        await Lay<ProductService>().SaveExpense(Chi(g, kb.MaKeHoach)); Db.ChangeTracker.Clear(); // lượt của A không tính cho B
        Assert.Equal((1, 1), (await Dem(K.MaKeHoach), await Dem(kb.MaKeHoach)));
    }

    [Fact, Trait("MaCa", "UT-UC12-4.317-KT3")]
    public async Task TimTheoLuotGui_KT3()
    {
        await Lay<ProductService>().SaveExpense(Chi(Guid.NewGuid()));
        Assert.Equal(1, await Dem(K.MaKeHoach));
    }

    [Fact, Trait("MaCa", "UT-UC12-4.318-KT1")]
    public async Task TaoKhoanChi_KT1()
    {
        var i = Chi(Guid.NewGuid());
        await Lay<ProductService>().SaveExpense(i);
        var k = Assert.Single(await Db.KhoanChiChuyenDi.AsNoTracking().Where(x => x.MaKeHoach == K.MaKeHoach).ToListAsync());
        Assert.Equal(("Vé cáp treo", "HoatDong", 350_000m, HomNayThat, "2 vé", i.SubmissionId), (k.NoiDung, k.LoaiChi, k.SoTien, k.NgayChi, k.GhiChu, k.MaLuotGhi));
    }

    [Fact, Trait("MaCa", "UT-UC12-4.318-KT2")]
    public async Task TaoKhoanChi_KT2()
    {
        await GoiRoiHuy(() => Lay<ProductService>().SaveExpense(Chi(Guid.NewGuid())));
        Assert.Equal(0, await Dem(K.MaKeHoach));
    }
}
