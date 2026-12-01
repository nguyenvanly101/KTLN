using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC07;

/// <summary>UC07 – tìm bạn đồng hành: đăng nhu cầu, xem nhu cầu, gửi đề nghị kết nối.</summary>
public abstract class CaUC07(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); await Luu(); DangNhap(Khach);
    }
    protected NhuCauDongHanh NhuCau(TaiKhoan chu, PhamViChiaSe pv = PhamViChiaSe.CongKhai, TrangThaiNhuCau tt = TrangThaiNhuCau.DangCongBo, DateOnly? ngayVe = null, int phutTruoc = 0)
    {
        Db.SaveChanges();
        var bd = (ngayVe ?? DateOnly.FromDateTime(DateTime.Today).AddDays(20)).AddDays(-2);
        var n = new NhuCauDongHanh { MaTaiKhoan = chu.MaTaiKhoan, NoiDung = "Tìm bạn đi cùng " + D.Dau, DiemDen = "Điểm " + D.Dau, NgayBatDau = bd < new DateOnly(2000, 1, 1) ? bd : bd, NgayKetThuc = ngayVe ?? bd.AddDays(2), PhamViChiaSe = pv, TrangThaiCongBo = tt, MongMuonDongHanh = "Vui vẻ", NganSachDuKien = 3_000_000, ThoiDiemDang = DateTime.UtcNow.AddMinutes(-phutTruoc) };
        if (n.NgayBatDau > n.NgayKetThuc) n.NgayBatDau = n.NgayKetThuc;
        Db.Add(n);
        return n;
    }
    protected HoSoNguoiDung HoSo(TaiKhoan a, ThongTinChiaSe chiaSe = ThongTinChiaSe.CongKhai)
    {
        Db.SaveChanges();
        var p = new HoSoNguoiDung { MaTaiKhoan = a.MaTaiKhoan, TenHienThi = "Người " + D.Dau + " " + a.MaTaiKhoan, GioiThieu = "Thích leo núi", NoiSinhSong = "Hà Nội", SoThich = "Leo núi", ThongTinChiaSe = chiaSe };
        Db.Add(p);
        return p;
    }
    protected DeNghiKetNoiDongHanh DeNghi(NhuCauDongHanh n, TaiKhoan nguoiGui, TrangThaiDeNghiKetNoi tt = TrangThaiDeNghiKetNoi.ChoPhanHoi, int phutTruoc = 0)
    {
        Db.SaveChanges();
        var d = new DeNghiKetNoiDongHanh { MaNhuCau = n.MaNhuCau, MaNguoiGui = nguoiGui.MaTaiKhoan, LoiGioiThieu = "Chào bạn", TrangThai = tt, ThoiDiemGui = DateTime.UtcNow.AddMinutes(-phutTruoc), ThoiDiemPhanHoi = tt == TrangThaiDeNghiKetNoi.ChoPhanHoi ? null : DateTime.UtcNow };
        Db.Add(d);
        return d;
    }
}

/// <summary>NhuCauDongHanh – bảng 4.250, 4.251, 4.254, 4.257.</summary>
public sealed class NhuCauDongHanhTests(MoiTruongKiemThu mt) : CaUC07(mt)
{
    // ---- 4.250 timConHan → CongBoNhuCauService.NguoiXemThayDuoc(viewer, today)
    async Task<List<long>> ConHan(DateOnly homNay) => await Lay<INhuCauDongHanh>().NguoiXemThayDuoc(null, homNay).Where(x => x.DiemDen == "Điểm " + D.Dau).OrderBy(x => x.MaNhuCau).Select(x => x.MaNhuCau).ToListAsync();

    [Fact, Trait("MaCa", "UT-UC07-4.250-KT1")]
    public async Task TimConHan_KT1()
    {
        var a = NhuCau(D.TaiKhoan()); var b = NhuCau(D.TaiKhoan()); await Luu();
        Assert.Equal(new[] { a.MaNhuCau, b.MaNhuCau }, await ConHan(HomNayThat));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.250-KT2")]
    public async Task TimConHan_KT2()
    {
        var doiChung = NhuCau(D.TaiKhoan());
        NhuCau(D.TaiKhoan(), ngayVe: HomNayThat.AddDays(-1));                        // đã qua ngày về
        NhuCau(D.TaiKhoan(), tt: TrangThaiNhuCau.DungCongBo);                         // dừng công bố
        NhuCau(D.TaiKhoan(VaiTro.KHACH_DU_LICH, TrangThaiTaiKhoan.DaNgung));          // chủ bài đã ngừng
        await Luu();
        Assert.Equal(new[] { doiChung.MaNhuCau }, await ConHan(HomNayThat));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.250-KT3")]
    public async Task TimConHan_KT3() => Assert.Empty(await ConHan(HomNayThat));

    [Fact, Trait("MaCa", "UT-UC07-4.250-BS1")]
    public async Task TimConHan_BS1()
    {
        var tk = D.TaiKhoan();
        NhuCau(tk, ngayVe: new DateOnly(2027, 6, 14)); var n15 = NhuCau(tk, ngayVe: new DateOnly(2027, 6, 15)); var n16 = NhuCau(tk, ngayVe: new DateOnly(2027, 6, 16)); await Luu();
        Assert.Equal(new[] { n15.MaNhuCau, n16.MaNhuCau }, await ConHan(new DateOnly(2027, 6, 15)));
    }

    // ---- 4.251 locTheoPhamVi → NghiepVuService.SharedNeeds (qua TimNguoiDongHanhService.TimNhuCauAsync)
    async Task<List<NhuCauDongHanh>> Tim() => (await Lay<ITimNguoiDongHanhService>().TimNhuCauAsync("Điểm " + D.Dau, null, null, null, null)).OrderBy(x => x.MaNhuCau).ToList();

    [Fact, Trait("MaCa", "UT-UC07-4.251-KT1")]
    public async Task LocTheoPhamVi_KT1()
    {
        var a = NhuCau(D.TaiKhoan()); var b = NhuCau(D.TaiKhoan()); await Luu();
        var kq = await Tim();
        Assert.Equal(new[] { a.MaNhuCau, b.MaNhuCau }, kq.Select(x => x.MaNhuCau));
        Assert.All(kq, x => Assert.Equal("Tìm bạn đi cùng " + D.Dau, x.NoiDung));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.251-KT2")]
    public async Task LocTheoPhamVi_KT2()
    {
        var doiChung = NhuCau(D.TaiKhoan()); NhuCau(D.TaiKhoan(), PhamViChiaSe.KhiKetNoi); await Luu();
        Assert.Equal(new[] { doiChung.MaNhuCau }, (await Tim()).Select(x => x.MaNhuCau));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.251-KT3")]
    public async Task LocTheoPhamVi_KT3() => Assert.Empty(await Tim());

    // ---- 4.254 kiemTraConHienThi → KetNoiDongHanhService.MoDeNghiAsync (Ensure n != null)
    [Fact, Trait("MaCa", "UT-UC07-4.254-KT1")]
    public async Task KiemTraConHienThi_KT1() { var n = NhuCau(D.TaiKhoan()); await Luu(); Assert.Null(await Record.ExceptionAsync(() => Lay<IKetNoiDongHanhService>().MoDeNghiAsync(n.MaNhuCau))); }

    [Fact, Trait("MaCa", "UT-UC07-4.254-KT2")]
    public async Task KiemTraConHienThi_KT2()
    {
        var n = NhuCau(D.TaiKhoan(), tt: TrangThaiNhuCau.DungCongBo); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IKetNoiDongHanhService>().MoDeNghiAsync(n.MaNhuCau));
        Assert.Equal("0401-01", e.Code);
    }

    // ---- 4.257 taoNhuCau → CongBoNhuCauService.CongBoAsync
    NeedInput Moi() => new() { Destination = "  Phú Quốc  ", Content = "  Tìm 2 bạn đi lặn  ", Start = HomNayThat.AddDays(15), End = HomNayThat.AddDays(18), Budget = 5_000_000, Style = "TuTuc", Wishes = "Biết bơi", Privacy = "DaDangNhap" };
    Task<int> Dem() => Db.NhuCauDongHanh.CountAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan);

    [Fact, Trait("MaCa", "UT-UC07-4.257-KT1")]
    public async Task TaoNhuCau_KT1()
    {
        var truoc = await Dem(); var i = Moi();
        await Lay<ICongBoNhuCauService>().CongBoAsync(i);
        Assert.Equal(truoc + 1, await Dem());
        var n = await Db.NhuCauDongHanh.AsNoTracking().SingleAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan);
        Assert.Equal(("Phú Quốc", "Tìm 2 bạn đi lặn", i.Start, i.End, "TuTuc", PhamViChiaSe.DaDangNhap, TrangThaiNhuCau.DangCongBo), (n.DiemDen, n.NoiDung, n.NgayBatDau, n.NgayKetThuc, n.HinhThucDi, n.PhamViChiaSe, n.TrangThaiCongBo));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.257-KT2")]
    public async Task TaoNhuCau_KT2()
    {
        var truoc = await Dem();
        await GoiRoiHuy(() => Lay<ICongBoNhuCauService>().CongBoAsync(Moi()));
        Assert.Equal(truoc, await Dem());
    }
}

/// <summary>KhachDuLich.layThongTinChiaSe – bảng 4.252 → DangKyService.LayThongTinChiaSe.</summary>
public sealed class KhachDuLichTests(MoiTruongKiemThu mt) : CaUC07(mt)
{
    Task<List<SharedPerson>> Lay(params long[] ids) => Lay<IHoSoNguoiDung>().LayThongTinChiaSe(ids, Khach.MaTaiKhoan);

    [Fact, Trait("MaCa", "UT-UC07-4.252-KT1")]
    public async Task LayThongTinChiaSe_KT1()
    {
        var a = D.TaiKhoan(); var b = D.TaiKhoan(); var pa = HoSo(a); HoSo(b); await Luu();
        var kq = await Lay(a.MaTaiKhoan, b.MaTaiKhoan);
        Assert.Equal(new[] { a.MaTaiKhoan, b.MaTaiKhoan }, kq.Select(x => x.Id));
        Assert.Equal((pa.TenHienThi, "Thích leo núi", "Hà Nội"), (kq[0].Name, kq[0].Bio, kq[0].City));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.252-KT2")]
    public async Task LayThongTinChiaSe_KT2()
    {
        var a = D.TaiKhoan(); var b = D.TaiKhoan(); HoSo(a); HoSo(b, ThongTinChiaSe.RiengTu); await Luu();
        var kq = await Lay(a.MaTaiKhoan, b.MaTaiKhoan);
        var rieng = kq.Single(x => x.Id == b.MaTaiKhoan);
        Assert.Equal(((string?)null, (string?)null, (string?)null), (rieng.Bio, rieng.City, rieng.Interests)); // phần hồ sơ không cho phép bị ẩn
        Assert.Equal("Thích leo núi", kq.Single(x => x.Id == a.MaTaiKhoan).Bio);
    }

    [Fact, Trait("MaCa", "UT-UC07-4.252-KT3")]
    public async Task LayThongTinChiaSe_KT3() => Assert.Empty(await Lay());
}

/// <summary>TimBanDongHanhService – hàm thuần (bảng 4.253, 4.256).</summary>
public sealed class TimBanDongHanhServiceTests(MoiTruongKiemThu mt) : CaUC07(mt)
{
    // ---- 4.253 kiemTraNoiDung → KetNoiDongHanhService.GuiDeNghiAsync (Text ≤ 1000)
    async Task<bool> GuiVoi(string text)
    {
        var n = NhuCau(D.TaiKhoan()); await Luu();
        try { await Lay<IKetNoiDongHanhService>().GuiDeNghiAsync(new CommandInput { Id = n.MaNhuCau, Text = text }); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC07-4.253-KT1")] public async Task KiemTraNoiDung_KT1() => Assert.True(await GuiVoi("  Mình cũng muốn đi Phú Quốc tuần đó  "));
    [Fact, Trait("MaCa", "UT-UC07-4.253-KT2")] public async Task KiemTraNoiDung_KT2() => Assert.False(await GuiVoi("    "));

    [Fact, Trait("MaCa", "UT-UC07-4.253-KT3")]
    public async Task KiemTraNoiDung_KT3()
    {
        Assert.True(await GuiVoi("a"), "1 ký tự phải hợp lệ");
        Assert.True(await GuiVoi(new string('a', 2000)), "2000 ký tự phải hợp lệ");
        Assert.False(await GuiVoi(""), "0 ký tự phải bị từ chối");
        Assert.False(await GuiVoi(new string('a', 2001)), "2001 ký tự phải bị từ chối");
    }

    // ---- 4.256 kiemTraHopLe → CongBoNhuCauService.KiemTraDuLieu; hôm nay = 15/06/2027
    static readonly DateOnly Nay = new(2027, 6, 15);
    static NeedInput HopLe() => new() { Destination = "Phú Quốc", Content = "Tìm bạn đi lặn", Start = Nay.AddDays(5), End = Nay.AddDays(7), Privacy = "CongKhai", Style = "TuTuc" };
    bool Dat(NeedInput i)
    {
        HomNay(Nay);
        try { Lay<ICongBoNhuCauService>().KiemTraDuLieu(i); return true; }
        catch (BusinessException e) { Assert.Equal("0302-01", e.Code); return false; }
    }
    static NeedInput Sua(Action<NeedInput> f) { var i = HopLe(); f(i); return i; }

    [Fact, Trait("MaCa", "UT-UC07-4.256-KT1")] public void KiemTraHopLe_KT1() => Assert.True(Dat(HopLe()));
    [Fact, Trait("MaCa", "UT-UC07-4.256-KT2")] public void KiemTraHopLe_KT2() { Assert.False(Dat(Sua(i => i.Destination = ""))); Assert.False(Dat(Sua(i => i.Start = default))); }
    [Fact, Trait("MaCa", "UT-UC07-4.256-KT3")] public void KiemTraHopLe_KT3() { Assert.False(Dat(Sua(i => i.Start = Nay.AddDays(-1)))); Assert.False(Dat(Sua(i => i.End = i.Start.AddDays(-1)))); }
    [Fact, Trait("MaCa", "UT-UC07-4.256-KT4")] public void KiemTraHopLe_KT4() => Assert.False(Dat(Sua(i => i.Privacy = "BanBe")));

    [Fact, Trait("MaCa", "UT-UC07-4.256-BS1")]
    public void KiemTraHopLe_BS1()
    {
        Assert.False(Dat(Sua(i => { i.Start = new(2027, 6, 14); i.End = i.Start; })));
        Assert.True(Dat(Sua(i => { i.Start = new(2027, 6, 15); i.End = i.Start; })));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.256-BS2")]
    public void KiemTraHopLe_BS2() => Assert.False(Dat(Sua(i => { i.Start = new(2027, 6, 20); i.End = new(2027, 6, 19); })));
}

/// <summary>DeNghiKetNoiDongHanh – bảng 4.255, 4.258.</summary>
public sealed class DeNghiKetNoiDongHanhTests(MoiTruongKiemThu mt) : CaUC07(mt)
{
    Task<int> Dem(long n) => Db.DeNghiKetNoiDongHanh.CountAsync(x => x.MaNhuCau == n);

    [Fact, Trait("MaCa", "UT-UC07-4.255-KT1")]
    public async Task TaoBinhLuan_KT1()
    {
        var n = NhuCau(D.TaiKhoan()); await Luu();
        await Lay<IKetNoiDongHanhService>().GuiDeNghiAsync(new CommandInput { Id = n.MaNhuCau, Text = "  Cho mình đi cùng nhé  " });
        var d = Assert.Single(await Db.DeNghiKetNoiDongHanh.AsNoTracking().Where(x => x.MaNhuCau == n.MaNhuCau).ToListAsync());
        Assert.Equal((Khach.MaTaiKhoan, "Cho mình đi cùng nhé", TrangThaiDeNghiKetNoi.ChoPhanHoi), (d.MaNguoiGui, d.LoiGioiThieu, d.TrangThai));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.255-KT2")]
    public async Task TaoBinhLuan_KT2()
    {
        var n = NhuCau(D.TaiKhoan()); await Luu();
        await GoiRoiHuy(() => Lay<IKetNoiDongHanhService>().GuiDeNghiAsync(new CommandInput { Id = n.MaNhuCau, Text = "Cho mình đi cùng" }));
        Assert.Equal(0, await Dem(n.MaNhuCau));
    }

    // ---- 4.258 layTheoNhuCau → KetNoiDongHanhService.DanhSachAsync (TruyVanKetNoi)
    [Fact, Trait("MaCa", "UT-UC07-4.258-KT1")]
    public async Task LayTheoNhuCau_KT1()
    {
        var n = NhuCau(Khach); var a = DeNghi(n, D.TaiKhoan(), phutTruoc: 30); var b = DeNghi(n, D.TaiKhoan(), phutTruoc: 1); await Luu();
        Assert.Equal(new[] { b.MaDeNghi, a.MaDeNghi }, (await Lay<IKetNoiDongHanhService>().DanhSachAsync()).Select(x => x.MaDeNghi));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.258-KT2")]
    public async Task LayTheoNhuCau_KT2()
    {
        var n = NhuCau(Khach); var doiChung = DeNghi(n, D.TaiKhoan()); DeNghi(NhuCau(D.TaiKhoan()), D.TaiKhoan()); await Luu();
        Assert.Equal(new[] { doiChung.MaDeNghi }, (await Lay<IKetNoiDongHanhService>().DanhSachAsync()).Select(x => x.MaDeNghi));
    }

    [Fact, Trait("MaCa", "UT-UC07-4.258-KT3")]
    public async Task LayTheoNhuCau_KT3() { NhuCau(Khach); await Luu(); Assert.Empty(await Lay<IKetNoiDongHanhService>().DanhSachAsync()); }
}
