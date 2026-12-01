using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC01;

/// <summary>
/// UC01 – NhaCungCapDichVu.locDangHoatDong (bảng 4.160). Unit gộp vào bộ lọc NCC của NghiepVuService.PublicServices
/// và BranchService.PublicBranches: chỉ giữ NCC có TrangThaiXacMinh = Đã xác minh và TrangThaiQuyenHoatDong = Đang hoạt động.
/// Ca kiểm tra cả hai điểm vào; một điểm vào sai là ca không đạt.
/// </summary>
public sealed class NhaCungCapDichVuTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    DuLieu D = null!;
    public override async Task InitializeAsync() { await base.InitializeAsync(); D = new DuLieu(Db); }

    /// <summary>Mỗi NCC có một dịch vụ đã duyệt và một cơ sở đã duyệt; kết quả là tập NCC còn lại sau bộ lọc.</summary>
    async Task<NhaCungCapDichVu> NccCoNoiDung(TrangThaiXacMinh xm = TrangThaiXacMinh.DaXacMinh, TrangThaiQuyenHoatDong? q = TrangThaiQuyenHoatDong.DangHoatDong)
    {
        var p = D.NhaCungCap(xm, q); D.DichVu(p); D.CoSo(p);
        await Db.SaveChangesAsync();
        return p;
    }

    async Task<(List<long> QuaDichVu, List<long> QuaCoSo)> Loc(IEnumerable<long> dsMaNcc)
    {
        var ds = dsMaNcc.ToList();
        var travel = Lay<TravelService>();
        var quaDv = await travel.PublicServices().Where(s => ds.Contains(s.MaNhaCungCap)).Select(s => s.MaNhaCungCap).Distinct().OrderBy(x => x).ToListAsync();
        var quaCs = await Lay<BranchService>().PublicBranches().Where(b => ds.Contains(b.ProviderId)).Select(b => b.ProviderId).Distinct().OrderBy(x => x).ToListAsync();
        return (quaDv, quaCs);
    }

    async Task<string> AnhChup(IEnumerable<long> ds) { var l = ds.ToList(); return string.Join("|", await Db.NhaCungCapDichVu.AsNoTracking().Where(p => l.Contains(p.MaNhaCungCap)).OrderBy(p => p.MaNhaCungCap).Select(p => p.MaNhaCungCap + ":" + p.TrangThaiXacMinh + ":" + p.TrangThaiQuyenHoatDong).ToListAsync()); }

    [Fact, Trait("MaCa", "UT-UC01-4.160-KT1")]
    public async Task LocDangHoatDong_KT1()
    {
        var a = await NccCoNoiDung(); var b = await NccCoNoiDung();
        Db.ChangeTracker.Clear();
        var ds = new[] { a.MaNhaCungCap, b.MaNhaCungCap }.Order().ToList();
        var truoc = await AnhChup(ds);
        var (dv, cs) = await Loc(ds);
        Assert.Equal(ds, dv);
        Assert.Equal(ds, cs);
        Assert.Equal(truoc, await AnhChup(ds));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.160-KT2")]
    public async Task LocDangHoatDong_KT2()
    {
        var doiChung = await NccCoNoiDung();
        var chuaXacMinh = await NccCoNoiDung(xm: TrangThaiXacMinh.ChoXacMinh);
        var tamDinhChi = await NccCoNoiDung(q: TrangThaiQuyenHoatDong.TamDinhChi);
        var thuHoi = await NccCoNoiDung(q: TrangThaiQuyenHoatDong.DaThuHoi);
        Db.ChangeTracker.Clear();
        var (dv, cs) = await Loc(new[] { doiChung.MaNhaCungCap, chuaXacMinh.MaNhaCungCap, tamDinhChi.MaNhaCungCap, thuHoi.MaNhaCungCap });
        Assert.Equal(new[] { doiChung.MaNhaCungCap }, cs);
        Assert.Equal(new[] { doiChung.MaNhaCungCap }, dv);
    }

    [Fact, Trait("MaCa", "UT-UC01-4.160-KT3")]
    public async Task LocDangHoatDong_KT3()
    {
        var maKhongCo = (await Db.NhaCungCapDichVu.MaxAsync(x => (long?)x.MaNhaCungCap) ?? 0) + 1000;
        var (dv, cs) = await Loc(new[] { maKhongCo });
        Assert.Empty(dv);
        Assert.Empty(cs);
    }
}
