using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC01;

/// <summary>UC01 – unit của lớp DiaDiemDuLich (bảng 4.155, 4.158, 4.162, 4.168).</summary>
public sealed class DiaDiemDuLichTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    DuLieu D = null!;
    public override async Task InitializeAsync() { await base.InitializeAsync(); D = new DuLieu(Db); }

    /// <summary>Trong giao dịch: ẩn mọi địa điểm sẵn có để chỉ bản ghi của ca thỏa điều kiện.</summary>
    Task AnDiaDiemSanCo() => Db.DiaDiemDuLich.Where(x => x.DangHienThi).ExecuteUpdateAsync(u => u.SetProperty(x => x.DangHienThi, false));

    async Task<string> AnhChup() => string.Join("|", await Db.DiaDiemDuLich.AsNoTracking().OrderBy(x => x.MaDiaDiem).Select(x => x.MaDiaDiem + ":" + x.TenDiaDiem + ":" + x.DangHienThi).ToListAsync());

    // ---- 4.155 layDanhSachDiemDen → DanhMucService.LayDiaDiemHienThiAsync
    [Fact, Trait("MaCa", "UT-UC01-4.155-KT1")]
    public async Task LayDanhSachDiemDen_KT1()
    {
        await AnDiaDiemSanCo();
        var b = D.DiaDiem("B " + D.Dau); var a = D.DiaDiem("A " + D.Dau);
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<IDanhMucService>().LayDiaDiemHienThiAsync();
        Assert.Equal(new[] { a.MaDiaDiem, b.MaDiaDiem }, kq.Select(x => x.MaDiaDiem));
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.155-KT2")]
    public async Task LayDanhSachDiemDen_KT2()
    {
        await AnDiaDiemSanCo();
        var doiChung = D.DiaDiem(); var an = D.DiaDiem(hienThi: false);
        await Luu();
        var kq = await Lay<IDanhMucService>().LayDiaDiemHienThiAsync();
        Assert.Equal(new[] { doiChung.MaDiaDiem }, kq.Select(x => x.MaDiaDiem));
        Assert.DoesNotContain(kq, x => x.MaDiaDiem == an.MaDiaDiem);
    }

    [Fact, Trait("MaCa", "UT-UC01-4.155-KT3")]
    public async Task LayDanhSachDiemDen_KT3()
    {
        await AnDiaDiemSanCo();
        var kq = await Lay<IDanhMucService>().LayDiaDiemHienThiAsync();
        Assert.Empty(kq);
    }

    // ---- 4.158 timTheoTieuChi → DanhMucService.TimDiaDiem
    [Fact, Trait("MaCa", "UT-UC01-4.158-KT1")]
    public async Task TimTheoTieuChi_KT1()
    {
        var x1 = D.DiaDiem(); var x2 = D.DiaDiem(ten: "Tên khác", moTa: "Mô tả có " + D.Dau);
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<IDiaDiem>().TimDiaDiem(new TieuChiTraCuu(D.Dau, "Vùng " + D.Dau, "DiaDiem"));
        Assert.Equal(new[] { x1.MaDiaDiem, x2.MaDiaDiem }.Order(), kq.Select(x => x.MaDiaDiem).Order());
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.158-KT2")]
    public async Task TimTheoTieuChi_KT2()
    {
        var doiChung = D.DiaDiem();
        var saiTuKhoa = D.DiaDiem(ten: "Không chứa từ khóa");
        var saiKhuVuc = D.DiaDiem(khuVuc: "Vùng khác " + D.Dau);
        var an = D.DiaDiem(hienThi: false);
        await Luu();
        var kq = await Lay<IDiaDiem>().TimDiaDiem(new TieuChiTraCuu(D.Dau, "Vùng " + D.Dau, "DiaDiem"));
        Assert.Equal(new[] { doiChung.MaDiaDiem }, kq.Select(x => x.MaDiaDiem));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.158-KT3")]
    public async Task TimTheoTieuChi_KT3()
    {
        var kq = await Lay<IDiaDiem>().TimDiaDiem(new TieuChiTraCuu(D.Dau, "Vùng " + D.Dau, "DiaDiem"));
        Assert.Empty(kq);
    }

    // ---- 4.162 layChiTiet → DanhMucService.LayChiTiet
    [Fact, Trait("MaCa", "UT-UC01-4.162-KT1")]
    public async Task LayChiTiet_KT1()
    {
        var x = D.DiaDiem(moTa: "Mô tả chi tiết"); D.DiaDiem();
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<IDiaDiem>().LayChiTiet(x.MaDiaDiem);
        Assert.Equal(x.MaDiaDiem, kq.MaDiaDiem);
        Assert.Equal((x.TenDiaDiem, x.LoaiDiaDiem, x.KhuVuc, x.DiaChi, x.MoTa, true), (kq.TenDiaDiem, kq.LoaiDiaDiem, kq.KhuVuc, kq.DiaChi, kq.MoTa, kq.DangHienThi));
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.162-KT2")]
    public async Task LayChiTiet_KT2()
    {
        var an = D.DiaDiem(hienThi: false);
        await Luu();
        var truoc = await AnhChup();
        // Đầu ra cho phép: rỗng hoặc lỗi không tìm thấy.
        DiaDiemDuLich? kq = null;
        try { kq = await Lay<IDiaDiem>().LayChiTiet(an.MaDiaDiem); }
        catch (BusinessException e) { Assert.Equal(404, e.Status); }
        Assert.Null(kq);
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.162-KT3")]
    public async Task LayChiTiet_KT3()
    {
        var maKhongCo = (await Db.DiaDiemDuLich.MaxAsync(x => (long?)x.MaDiaDiem) ?? 0) + 1000;
        // Mong đợi: trả rỗng (null); không ném ngoại lệ.
        var kq = await Record.ExceptionAsync(async () => Assert.Null(await Lay<IDiaDiem>().LayChiTiet(maKhongCo)));
        Assert.Null(kq);
    }

    // ---- 4.168 timGanViTri → DiscoveryService.Search (nhánh Lat/Lng, RadiusKm)
    // Vị trí tra cứu đặt xa mọi dữ liệu sẵn có (Nam Thái Bình Dương).
    const double ViDo = -44.0, KinhDo = -150.0;
    static decimal Lech(double km) => (decimal)(km / 110.5); // độ vĩ tương ứng km

    DiscoveryFilter GanDay(string kind = "Place") => new() { Lat = ViDo, Lng = KinhDo, RadiusKm = 10, Kind = kind, Sort = "distance" };

    [Fact, Trait("MaCa", "UT-UC01-4.168-KT1")]
    public async Task TimGanViTri_KT1()
    {
        var xa = D.MucTraCuu(viDo: (decimal)ViDo + Lech(6), kinhDo: (decimal)KinhDo);
        var gan = D.MucTraCuu(viDo: (decimal)ViDo + Lech(2), kinhDo: (decimal)KinhDo);
        await Luu();
        var kq = await Lay<DiscoveryService>().Search(GanDay());
        Assert.Equal(new[] { gan.Id, xa.Id }, kq.Items.Select(x => x.Entry.Id));
        Assert.True(kq.Items.All(x => x.DistanceKm <= 10));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.168-KT2")]
    public async Task TimGanViTri_KT2()
    {
        var doiChung = D.MucTraCuu(viDo: (decimal)ViDo + Lech(3), kinhDo: (decimal)KinhDo);
        D.MucTraCuu(viDo: (decimal)ViDo + Lech(15), kinhDo: (decimal)KinhDo);               // ngoài 10 km
        D.MucTraCuu(status: "Hidden", viDo: (decimal)ViDo + Lech(1), kinhDo: (decimal)KinhDo); // không công bố
        D.MucTraCuu(kind: "Event", viDo: (decimal)ViDo + Lech(1), kinhDo: (decimal)KinhDo);   // khác loại cần tìm
        await Luu();
        var kq = await Lay<DiscoveryService>().Search(GanDay());
        Assert.Equal(new[] { doiChung.Id }, kq.Items.Select(x => x.Entry.Id));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.168-KT3")]
    public async Task TimGanViTri_KT3()
    {
        var kq = await Lay<DiscoveryService>().Search(GanDay());
        Assert.Empty(kq.Items);
    }
}
