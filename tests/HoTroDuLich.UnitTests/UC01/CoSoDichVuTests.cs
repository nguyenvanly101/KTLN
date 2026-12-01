using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC01;

/// <summary>UC01 – CoSoDichVu (bảng 4.159, 4.163, 4.169).</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    DuLieu D = null!;
    public override async Task InitializeAsync() { await base.InitializeAsync(); D = new DuLieu(Db); }

    async Task<string> AnhChup() => string.Join("|", await Db.Set<CoSoDichVu>().AsNoTracking().Where(x => x.Name.Contains(D.Dau)).OrderBy(x => x.Id).Select(x => x.Id + ":" + x.Status + ":" + x.PublishedVersion).ToListAsync());

    Task<List<CoSoDichVu>> TimDaCongBo() => Lay<BranchService>().PublicBranches().AsNoTracking().Where(b => b.Name.Contains(D.Dau)).OrderBy(b => b.Id).ToListAsync();

    // ---- 4.159 timDaCongBo → BranchService.PublicBranches
    [Fact, Trait("MaCa", "UT-UC01-4.159-KT1")]
    public async Task TimDaCongBo_KT1()
    {
        var ncc = D.NhaCungCap(); var a = D.CoSo(ncc); var b = D.CoSo(ncc);
        await Luu();
        var truoc = await AnhChup();
        var kq = await TimDaCongBo();
        Assert.Equal(new[] { a.Id, b.Id }, kq.Select(x => x.Id));
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.159-KT2")]
    public async Task TimDaCongBo_KT2()
    {
        var ncc = D.NhaCungCap();
        var doiChung = D.CoSo(ncc);
        D.CoSo(ncc, trangThai: "Pending");                              // chưa duyệt
        D.CoSo(ncc, phienBan: null);                                    // chưa có phiên bản công bố
        D.CoSo(D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi)); // NCC bị tạm đình chỉ
        await Luu();
        var kq = await TimDaCongBo();
        Assert.Equal(new[] { doiChung.Id }, kq.Select(x => x.Id));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.159-KT3")]
    public async Task TimDaCongBo_KT3()
    {
        Assert.Empty(await TimDaCongBo());
    }

    // ---- 4.163 layChiTiet → BranchService.Detail
    [Fact, Trait("MaCa", "UT-UC01-4.163-KT1")]
    public async Task LayChiTiet_KT1()
    {
        var ncc = D.NhaCungCap(); var x = D.CoSo(ncc); D.CoSo(ncc);
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<BranchService>().Detail(x.Id);
        Assert.Equal(x.Id, kq.Branch.Id);
        Assert.Equal((x.Name, x.Type, x.Region, x.Address, "Approved"), (kq.Branch.Name, kq.Branch.Type, kq.Branch.Region, kq.Branch.Address, kq.Branch.Status));
        Assert.Equal(ncc.MaNhaCungCap, kq.Provider.MaNhaCungCap);
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.163-KT2")]
    public async Task LayChiTiet_KT2()
    {
        var x = D.CoSo(D.NhaCungCap(), trangThai: "Pending");
        await Luu();
        var truoc = await AnhChup();
        BranchPublicPage? kq = null;
        try { kq = await Lay<BranchService>().Detail(x.Id); }
        catch (BusinessException e) { Assert.Equal(404, e.Status); }
        Assert.Null(kq);
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.163-KT3")]
    public async Task LayChiTiet_KT3()
    {
        var maKhongCo = (await Db.Set<CoSoDichVu>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        // Mong đợi: trả rỗng (null); không ném ngoại lệ.
        var loi = await Record.ExceptionAsync(async () => Assert.Null(await Lay<BranchService>().Detail(maKhongCo)));
        Assert.Null(loi);
    }

    // ---- 4.169 timGanViTri → DiscoveryService.Search (nhánh Lat/Lng, RadiusKm)
    const double ViDo = -44.5, KinhDo = -151.0;
    static decimal Lech(double km) => (decimal)(km / 110.5);
    static DiscoveryFilter GanDay() => new() { Lat = ViDo, Lng = KinhDo, RadiusKm = 10, Sort = "distance" };

    async Task<DiscoveryEntry> MucCoSo(NhaCungCapDichVu ncc, double km, string trangThai = "Approved")
    {
        var vd = (decimal)ViDo + Lech(km);
        var b = D.CoSo(ncc, trangThai: trangThai, viDo: vd, kinhDo: (decimal)KinhDo);
        await Db.SaveChangesAsync();
        return D.MucTraCuu(kind: "Service", viDo: vd, kinhDo: (decimal)KinhDo, coSo: b.Id);
    }

    [Fact, Trait("MaCa", "UT-UC01-4.169-KT1")]
    public async Task TimGanViTri_KT1()
    {
        var ncc = D.NhaCungCap();
        var a = await MucCoSo(ncc, 2); var b = await MucCoSo(ncc, 5);
        await Luu();
        var kq = await Lay<DiscoveryService>().Search(GanDay());
        Assert.Equal(new[] { a.Id, b.Id }.Order(), kq.Items.Select(x => x.Entry.Id).Order());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.169-KT2")]
    public async Task TimGanViTri_KT2()
    {
        var ncc = D.NhaCungCap();
        var doiChung = await MucCoSo(ncc, 3);
        await MucCoSo(ncc, 1, trangThai: "Pending"); // cơ sở chưa công bố
        await MucCoSo(ncc, 15);                      // ngoài 10 km
        await Luu();
        var kq = await Lay<DiscoveryService>().Search(GanDay());
        Assert.Equal(new[] { doiChung.Id }, kq.Items.Select(x => x.Entry.Id));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.169-KT3")]
    public async Task TimGanViTri_KT3()
    {
        var kq = await Lay<DiscoveryService>().Search(GanDay());
        Assert.Empty(kq.Items);
    }
}
