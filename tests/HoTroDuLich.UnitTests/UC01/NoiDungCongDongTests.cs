using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC01;

/// <summary>UC01 – DanhGiaDichVu.layDanhGiaHienThi (bảng 4.165) → ReviewService.PublicFeed.</summary>
public sealed class DanhGiaDichVuTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    DuLieu D = null!;
    public override async Task InitializeAsync() { await base.InitializeAsync(); D = new DuLieu(Db); }
    async Task<string> AnhChup() => string.Join("|", await Db.DanhGiaDichVu.AsNoTracking().Where(x => x.NoiDung.Contains(D.Dau)).OrderBy(x => x.MaDanhGia).Select(x => x.MaDanhGia + ":" + x.TrangThai).ToListAsync());

    [Fact, Trait("MaCa", "UT-UC01-4.165-KT1")]
    public async Task LayDanhGiaHienThi_KT1()
    {
        var dv = D.DichVu(D.NhaCungCap()); var khach = D.TaiKhoan();
        var a = D.DanhGia(dv, khach); var b = D.DanhGia(dv, D.TaiKhoan());
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<ReviewService>().PublicFeed(dv.MaDichVu);
        Assert.Equal(new[] { a.MaDanhGia, b.MaDanhGia }.Order(), kq.Items.Select(x => x.MaDanhGia).Order());
        Assert.Equal(2, kq.Total);
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.165-KT2")]
    public async Task LayDanhGiaHienThi_KT2()
    {
        var ncc = D.NhaCungCap(); var dv = D.DichVu(ncc); var dvKhac = D.DichVu(ncc);
        var doiChung = D.DanhGia(dv, D.TaiKhoan());
        D.DanhGia(dv, D.TaiKhoan(), trangThai: "ChoDuyet");                           // chưa duyệt
        D.DanhGia(dv, D.TaiKhoan(), trangThai: "An");                                 // bị ẩn
        D.DanhGia(dvKhac, D.TaiKhoan());                                              // dịch vụ khác
        D.DanhGia(dv, D.TaiKhoan(), trangThaiYeuCau: TrangThaiYeuCau.ChoPhanHoi);     // yêu cầu chưa thực hiện
        await Luu();
        var kq = await Lay<ReviewService>().PublicFeed(dv.MaDichVu);
        Assert.Equal(new[] { doiChung.MaDanhGia }, kq.Items.Select(x => x.MaDanhGia));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.165-KT3")]
    public async Task LayDanhGiaHienThi_KT3()
    {
        var dv = D.DichVu(D.NhaCungCap());
        await Luu();
        var kq = await Lay<ReviewService>().PublicFeed(dv.MaDichVu);
        Assert.Empty(kq.Items);
        Assert.Equal(0, kq.Total);
    }
}

/// <summary>UC01 – CauHoi.layTheoMuc (bảng 4.166) → QaService.List.</summary>
public sealed class CauHoiTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    DuLieu D = null!;
    long donVi, donViKhac;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        var ds = await Db.Set<DonViHanhChinh>().OrderBy(x => x.Id).Select(x => x.Id).Take(2).ToListAsync();
        Assert.True(ds.Count == 2, "CSDL kiểm thử chưa có đơn vị hành chính (008c_NapDiaGioi.sql)");
        (donVi, donViKhac) = (ds[0], ds[1]);
        // Trong giao dịch: gỡ câu hỏi sẵn có của hai đơn vị để chỉ dữ liệu của ca được tính.
        await Db.Set<CauHoi>().Where(c => (c.DonViId == donVi || c.DonViId == donViKhac) && c.DeletedAt == null).ExecuteUpdateAsync(u => u.SetProperty(c => c.DeletedAt, DateTime.UtcNow));
    }

    async Task<string> AnhChup() => string.Join("|", await Db.Set<CauHoi>().AsNoTracking().Where(x => x.Title.Contains(D.Dau)).OrderBy(x => x.Id).Select(x => x.Id + ":" + x.DeletedAt).ToListAsync());

    [Fact, Trait("MaCa", "UT-UC01-4.166-KT1")]
    public async Task LayTheoMuc_KT1()
    {
        var tg = D.TaiKhoan(); var a = D.CauHoi(donVi, tg); var b = D.CauHoi(donVi, tg);
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<QaService>().List(donVi);
        Assert.Equal(new[] { a.Id, b.Id }.Order(), kq.Items.Select(x => x.Question.Id).Order());
        Assert.Equal(2, kq.Total);
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.166-KT2")]
    public async Task LayTheoMuc_KT2()
    {
        var tg = D.TaiKhoan();
        var doiChung = D.CauHoi(donVi, tg);
        D.CauHoi(donVi, tg, daXoa: true); // không còn hiển thị
        D.CauHoi(donViKhac, tg);          // mục khác
        await Luu();
        var kq = await Lay<QaService>().List(donVi);
        Assert.Equal(new[] { doiChung.Id }, kq.Items.Select(x => x.Question.Id));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.166-KT3")]
    public async Task LayTheoMuc_KT3()
    {
        var kq = await Lay<QaService>().List(donVi);
        Assert.Empty(kq.Items);
        Assert.Equal(0, kq.Total);
    }
}

/// <summary>UC01 – BaiKinhNghiem.layTheoMuc (bảng 4.167) → DiscoveryService.Detail (truy vấn DiscoveryExperience).</summary>
public sealed class BaiKinhNghiemTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    DuLieu D = null!;
    public override async Task InitializeAsync() { await base.InitializeAsync(); D = new DuLieu(Db); }
    async Task<string> AnhChup() => string.Join("|", await Db.Set<DiscoveryExperience>().AsNoTracking().Where(x => x.Title.Contains(D.Dau)).OrderBy(x => x.Id).Select(x => x.Id + ":" + x.Status).ToListAsync());

    [Fact, Trait("MaCa", "UT-UC01-4.167-KT1")]
    public async Task LayTheoMuc_KT1()
    {
        var muc = D.MucTraCuu(kind: "Guide"); var tg = D.TaiKhoan();
        await Db.SaveChangesAsync();
        var a = D.KinhNghiem(muc, tg); var b = D.KinhNghiem(muc, tg);
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<DiscoveryService>().Detail(muc.Id);
        Assert.Equal(new[] { a.Id, b.Id }.Order(), kq.Experiences.Select(x => x.Id).Order());
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.167-KT2")]
    public async Task LayTheoMuc_KT2()
    {
        var muc = D.MucTraCuu(kind: "Guide"); var mucKhac = D.MucTraCuu(kind: "Guide"); var tg = D.TaiKhoan();
        await Db.SaveChangesAsync();
        var doiChung = D.KinhNghiem(muc, tg);
        D.KinhNghiem(muc, tg, status: "Pending");  // chờ duyệt
        D.KinhNghiem(muc, tg, status: "Hidden");   // bị ẩn
        D.KinhNghiem(mucKhac, tg);                 // mục khác
        await Luu();
        var kq = await Lay<DiscoveryService>().Detail(muc.Id);
        Assert.Equal(new[] { doiChung.Id }, kq.Experiences.Select(x => x.Id));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.167-KT3")]
    public async Task LayTheoMuc_KT3()
    {
        var muc = D.MucTraCuu(kind: "Guide");
        await Luu();
        var kq = await Lay<DiscoveryService>().Detail(muc.Id);
        Assert.Empty(kq.Experiences);
    }
}
