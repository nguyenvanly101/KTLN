using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC01;

/// <summary>UC01 – DichVuDuLich (bảng 4.161, 4.164).</summary>
public sealed class DichVuDuLichTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    DuLieu D = null!;
    public override async Task InitializeAsync() { await base.InitializeAsync(); D = new DuLieu(Db); }

    async Task<string> AnhChup() => string.Join("|", await Db.DichVuDuLich.AsNoTracking().Where(x => x.TenDichVu.Contains(D.Dau)).OrderBy(x => x.MaDichVu).Select(x => x.MaDichVu + ":" + x.TrangThaiCongBo + ":" + x.KhuVucPhucVu).ToListAsync());
    TieuChiTraCuu TieuChi() => new(D.Dau, "Vùng " + D.Dau, "LuuTru");

    // ---- 4.161 timDaCongBo → QuanLyDichVuService.TimDichVu
    [Fact, Trait("MaCa", "UT-UC01-4.161-KT1")]
    public async Task TimDaCongBo_KT1()
    {
        var ncc = D.NhaCungCap(); var a = D.DichVu(ncc); var b = D.DichVu(ncc);
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<IDichVu>().TimDichVu(TieuChi());
        Assert.Equal(new[] { a.MaDichVu, b.MaDichVu }.Order(), kq.Select(x => x.MaDichVu).Order());
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.161-KT2")]
    public async Task TimDaCongBo_KT2()
    {
        var ncc = D.NhaCungCap();
        var doiChung = D.DichVu(ncc);
        D.DichVu(ncc, congBo: TrangThaiCongBo.ChoDuyet);           // khác trạng thái
        D.DichVu(ncc, khuVuc: "Vùng khác " + D.Dau);               // khác khu vực
        D.DichVu(ncc, loai: "AnUong");                             // khác loại
        D.DichVu(ncc, ten: "Không chứa từ khóa");                  // khác từ khóa
        D.DichVu(D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.DaThuHoi)); // NCC bị thu hồi quyền
        await Luu();
        var kq = await Lay<IDichVu>().TimDichVu(TieuChi());
        Assert.Equal(new[] { doiChung.MaDichVu }, kq.Select(x => x.MaDichVu));
    }

    [Fact, Trait("MaCa", "UT-UC01-4.161-KT3")]
    public async Task TimDaCongBo_KT3()
    {
        Assert.Empty(await Lay<IDichVu>().TimDichVu(TieuChi()));
    }

    // ---- 4.164 layChiTiet → QuanLyDichVuService.LayChiTiet
    [Fact, Trait("MaCa", "UT-UC01-4.164-KT1")]
    public async Task LayChiTiet_KT1()
    {
        var ncc = D.NhaCungCap(); var x = D.DichVu(ncc); D.DichVu(ncc);
        await Luu();
        var truoc = await AnhChup();
        var kq = await Lay<IQuanLyDichVuService>().LayChiTiet(x.MaDichVu);
        Assert.Equal(x.MaDichVu, kq.MaDichVu);
        Assert.Equal((x.TenDichVu, x.LoaiDichVu, x.KhuVucPhucVu, x.GiaThamKhao, x.DonViGia, TrangThaiCongBo.DaDuyet, ncc.MaNhaCungCap),
            (kq.TenDichVu, kq.LoaiDichVu, kq.KhuVucPhucVu, kq.GiaThamKhao, kq.DonViGia, kq.TrangThaiCongBo, kq.MaNhaCungCap));
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.164-KT2")]
    public async Task LayChiTiet_KT2()
    {
        var x = D.DichVu(D.NhaCungCap(), congBo: TrangThaiCongBo.NgungCongBo);
        await Luu();
        var truoc = await AnhChup();
        DichVuDuLich? kq = null;
        try { kq = await Lay<IQuanLyDichVuService>().LayChiTiet(x.MaDichVu); }
        catch (BusinessException e) { Assert.Equal(404, e.Status); }
        Assert.Null(kq);
        Assert.Equal(truoc, await AnhChup());
    }

    [Fact, Trait("MaCa", "UT-UC01-4.164-KT3")]
    public async Task LayChiTiet_KT3()
    {
        var maKhongCo = (await Db.DichVuDuLich.MaxAsync(x => (long?)x.MaDichVu) ?? 0) + 1000;
        // Mong đợi: trả rỗng (null); không ném ngoại lệ.
        var loi = await Record.ExceptionAsync(async () => Assert.Null(await Lay<IQuanLyDichVuService>().LayChiTiet(maKhongCo)));
        Assert.Null(loi);
    }
}
