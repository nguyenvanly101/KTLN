using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC10;

/// <summary>UC10 – hồ sơ cá nhân khách du lịch.</summary>
public abstract class CaUC10(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!;
    protected HoSoNguoiDung HoSo = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); HoSo = TaoHoSo(Khach); await Luu(); DangNhap(Khach);
    }
    protected HoSoNguoiDung TaoHoSo(TaiKhoan a)
    {
        Db.SaveChanges();
        var p = new HoSoNguoiDung { MaTaiKhoan = a.MaTaiKhoan, TenHienThi = "Người " + D.Dau + " " + a.MaTaiKhoan, GioiThieu = "Giới thiệu cũ", NoiSinhSong = "Huế", SoThich = "Ẩm thực", ThongTinChiaSe = ThongTinChiaSe.RiengTu };
        Db.Add(p);
        return p;
    }
    protected async Task<ProfileInput> BieuMau() => await Lay<IHoSoNguoiDungService>().MoBieuMauAsync();
    protected static readonly byte[] Png = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82, 0, 0, 0, 1, 0, 0, 0, 1];
    protected static IFormFile Tep(string ten, byte[] noiDung) => new FormFile(new MemoryStream(noiDung), 0, noiDung.Length, "Avatar", ten) { Headers = new HeaderDictionary(), ContentType = "image/png" };
    protected Task<HoSoNguoiDung> DocHoSo() => Db.HoSoNguoiDung.AsNoTracking().SingleAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan);
}

/// <summary>TaiKhoan – bảng 4.282, 4.287.</summary>
public sealed class TaiKhoanTests(MoiTruongKiemThu mt) : CaUC10(mt)
{
    [Fact, Trait("MaCa", "UT-UC10-4.282-KT1")]
    public async Task LayThongTinDangNhap_KT1()
    {
        await Db.TaiKhoan.Where(x => x.MaTaiKhoan == Khach.MaTaiKhoan).ExecuteUpdateAsync(u => u.SetProperty(x => x.SoDienThoai, "0912345678")); D.TaiKhoan(); await Luu();
        var a = await Lay<ITaiKhoan>().LayTaiKhoan(Khach.MaTaiKhoan);
        Assert.Equal((Khach.Email, "0912345678"), (a.Email, a.SoDienThoai));
    }

    [Fact, Trait("MaCa", "UT-UC10-4.282-KT2")]
    public async Task LayThongTinDangNhap_KT2()
    {
        var khac = D.TaiKhoan(); await Luu();
        Assert.NotEqual(Khach.Email, (await Lay<ITaiKhoan>().LayTaiKhoan(khac.MaTaiKhoan)).Email);
    }

    [Fact, Trait("MaCa", "UT-UC10-4.282-KT3")]
    public async Task LayThongTinDangNhap_KT3()
    {
        var ma = (await Db.TaiKhoan.MaxAsync(x => (long?)x.MaTaiKhoan) ?? 0) + 1000;
        Assert.Null(await Record.ExceptionAsync(() => Lay<ITaiKhoan>().LayTaiKhoan(ma)));
    }

    [Fact, Trait("MaCa", "UT-UC10-4.287-KT1")]
    public async Task CapNhatSoDienThoai_KT1()
    {
        await Lay<ITaiKhoan>().CapNhatSoDienThoai(Khach.MaTaiKhoan, " 0912 345-678 "); await Luu();
        Assert.Equal("0912345678", (await Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan)).SoDienThoai);
    }

    [Fact, Trait("MaCa", "UT-UC10-4.287-KT2")]
    public async Task CapNhatSoDienThoai_KT2()
    {
        await GoiRoiHuy(() => Lay<ITaiKhoan>().CapNhatSoDienThoai(Khach.MaTaiKhoan, "0912345678"));
        Assert.Null((await Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan)).SoDienThoai);
    }
}

/// <summary>KhachDuLich – bảng 4.283, 4.286, 4.290.</summary>
public sealed class KhachDuLichTests(MoiTruongKiemThu mt) : CaUC10(mt)
{
    [Fact, Trait("MaCa", "UT-UC10-4.283-KT1")]
    public async Task LayHoSo_KT1()
    {
        TaoHoSo(D.TaiKhoan()); await Luu();
        var p = await Lay<IHoSoNguoiDungService>().XemHoSoAsync();
        Assert.Equal((Khach.MaTaiKhoan, HoSo.TenHienThi, "Giới thiệu cũ", "Huế"), (p.MaTaiKhoan, p.TenHienThi, p.GioiThieu, p.NoiSinhSong));
    }

    [Fact, Trait("MaCa", "UT-UC10-4.283-KT2")]
    public async Task LayHoSo_KT2()
    {
        var khac = TaoHoSo(D.TaiKhoan()); await Luu();
        Assert.NotEqual(khac.MaHoSo, (await Lay<IHoSoNguoiDungService>().XemHoSoAsync()).MaHoSo); // không trả hồ sơ của người khác
    }

    [Fact, Trait("MaCa", "UT-UC10-4.283-KT3")]
    public async Task LayHoSo_KT3()
    {
        var moi = D.TaiKhoan(); await Luu(); DangNhap(moi); // tài khoản chưa có hồ sơ
        Assert.Null(await Record.ExceptionAsync(() => Lay<IHoSoNguoiDungService>().XemHoSoAsync()));
    }

    [Fact, Trait("MaCa", "UT-UC10-4.286-KT1")]
    public async Task CapNhat_KT1()
    {
        var i = await BieuMau(); i.Name = "  Tên mới  "; i.Bio = "Giới thiệu mới"; i.City = "Đà Nẵng"; i.Privacy = "CongKhai";
        await Lay<IHoSoNguoiDungService>().LuuThayDoiAsync(i);
        var p = await DocHoSo();
        Assert.Equal(("Tên mới", "Giới thiệu mới", "Đà Nẵng", "Ẩm thực", ThongTinChiaSe.CongKhai), (p.TenHienThi, p.GioiThieu, p.NoiSinhSong, p.SoThich, p.ThongTinChiaSe));
    }

    [Fact, Trait("MaCa", "UT-UC10-4.286-KT2")]
    public async Task CapNhat_KT2()
    {
        var i = await BieuMau(); i.Name = "Tên mới";
        await GoiRoiHuy(() => Lay<IHoSoNguoiDungService>().LuuThayDoiAsync(i));
        Assert.Equal(HoSo.TenHienThi, (await DocHoSo()).TenHienThi);
    }

    [Fact, Trait("MaCa", "UT-UC10-4.290-KT1")]
    public async Task CapNhatAnh_KT1()
    {
        var i = await BieuMau(); i.Avatar = Tep("anh.png", Png);
        await Lay<IHoSoNguoiDungService>().LuuThayDoiAsync(i);
        var p = await DocHoSo();
        Assert.False(string.IsNullOrEmpty(p.AnhDaiDien));
        Assert.EndsWith(".png", p.AnhDaiDien);
    }

    [Fact, Trait("MaCa", "UT-UC10-4.290-KT2")]
    public async Task CapNhatAnh_KT2()
    {
        var i = await BieuMau(); i.Avatar = Tep("anh.png", Png);
        await GoiRoiHuy(() => Lay<IHoSoNguoiDungService>().LuuThayDoiAsync(i));
        Assert.Null((await DocHoSo()).AnhDaiDien);
    }
}

/// <summary>HoSoNguoiDung.kiemTraChuHoSo – bảng 4.285 → XemHoSoAsync (theo UserId).</summary>
public sealed class HoSoNguoiDungTests(MoiTruongKiemThu mt) : CaUC10(mt)
{
    [Fact, Trait("MaCa", "UT-UC10-4.285-KT1")]
    public async Task KiemTraChuHoSo_KT1() => Assert.Equal(Khach.MaTaiKhoan, (await Lay<IHoSoNguoiDungService>().XemHoSoAsync()).MaTaiKhoan);

    [Fact, Trait("MaCa", "UT-UC10-4.285-KT2")]
    public async Task KiemTraChuHoSo_KT2()
    {
        var moi = D.TaiKhoan(); await Luu(); DangNhap(moi); // hồ sơ của người khác không được trả cho tài khoản này
        HoSoNguoiDung? kq = null;
        try { kq = await Lay<IHoSoNguoiDungService>().XemHoSoAsync(); } catch (BusinessException e) { Assert.Equal(404, e.Status); }
        Assert.Null(kq); // trả sai: không có hồ sơ của tài khoản này
    }
}

/// <summary>HoSoCaNhanService – bảng 4.284, 4.288, 4.289.</summary>
public sealed class HoSoCaNhanServiceTests(MoiTruongKiemThu mt) : CaUC10(mt)
{
    // ---- 4.284 kiemTraHopLe → LuuThayDoiAsync (Validate, Ensure)
    async Task<bool> Luu(Action<ProfileInput> sua)
    {
        var i = await BieuMau(); sua(i);
        try { await Lay<IHoSoNguoiDungService>().LuuThayDoiAsync(i); Db.ChangeTracker.Clear(); return true; }
        catch (BusinessException e) when (e.Code == "1201-01") { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC10-4.284-KT1")] public async Task KiemTraHopLe_KT1() => Assert.True(await Luu(i => { i.Name = "Lan Anh"; i.Phone = "0912345678"; i.Bio = "Thích đi bộ"; i.Privacy = "KhiKetNoi"; }));
    [Fact, Trait("MaCa", "UT-UC10-4.284-KT2")] public async Task KiemTraHopLe_KT2() => Assert.False(await Luu(i => i.Name = ""));

    [Fact, Trait("MaCa", "UT-UC10-4.284-KT3")]
    public async Task KiemTraHopLe_KT3()
    {
        Assert.False(await Luu(i => i.Phone = "091234567"), "9 chữ số");
        Assert.False(await Luu(i => i.Phone = "09123456789"), "11 chữ số");
    }

    [Fact, Trait("MaCa", "UT-UC10-4.284-KT4")] public async Task KiemTraHopLe_KT4() => Assert.False(await Luu(i => i.Bio = new string('a', 501)));
    [Fact, Trait("MaCa", "UT-UC10-4.284-KT5")] public async Task KiemTraHopLe_KT5() => Assert.False(await Luu(i => i.Privacy = "BanBe"));

    [Fact, Trait("MaCa", "UT-UC10-4.284-KT6")]
    public async Task KiemTraHopLe_KT6()
    {
        Assert.True(await Luu(i => i.Name = "A"), "1 ký tự");
        Assert.True(await Luu(i => i.Name = new string('a', 100)), "100 ký tự");
        Assert.False(await Luu(i => i.Name = ""), "0 ký tự");
        Assert.False(await Luu(i => i.Name = new string('a', 101)), "101 ký tự");
    }

    [Fact, Trait("MaCa", "UT-UC10-4.284-KT7")]
    public async Task KiemTraHopLe_KT7()
    {
        Assert.True(await Luu(i => i.Bio = new string('a', 500)), "500 ký tự");
        Assert.False(await Luu(i => i.Bio = new string('a', 501)), "501 ký tự");
    }

    // ---- 4.288 kiemTraTep → LuuThayDoiAsync; LuuTepService.LuuAsync (chữ ký nội dung, kích thước)
    async Task<bool> TaiAnh(IFormFile f)
    {
        var i = await BieuMau(); i.Avatar = f;
        try { await Lay<IHoSoNguoiDungService>().LuuThayDoiAsync(i); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC10-4.288-KT1")] public async Task KiemTraTep_KT1() => Assert.True(await TaiAnh(Tep("anh.png", Png)));
    [Fact, Trait("MaCa", "UT-UC10-4.288-KT2")] public async Task KiemTraTep_KT2() => Assert.False(await TaiAnh(Tep("anh.png", System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 gia mao anh"))));

    [Fact, Trait("MaCa", "UT-UC10-4.288-KT3")]
    public async Task KiemTraTep_KT3()
    {
        var lon = new byte[5 * 1024 * 1024 + 1]; Png.CopyTo(lon, 0);
        Assert.False(await TaiAnh(Tep("anh.png", lon)));
    }

    // ---- 4.289 ghiTepVaoKhoTep → LuuTepService.LuuAsync
    static string DuongDan(string p) => Path.Combine(MoiTruongKiemThu.ThuMucTepTam, p.Replace('/', Path.DirectorySeparatorChar));

    [Fact, Trait("MaCa", "UT-UC10-4.289-KT1")]
    public async Task GhiTepVaoKhoTep_KT1()
    {
        var kq = await Lay<ILuuTep>().LuuAsync([Tep("anh.png", Png)]);
        var luu = await File.ReadAllBytesAsync(DuongDan(kq[0].Path));
        Assert.NotEqual(Png, luu); // MaHoa = đúng
        Assert.Equal(Png, Lay<MaHoaTep>().GiaiMa(luu)); // giải mã bằng khóa cấu hình ra đúng nội dung gốc
    }

    [Fact, Trait("MaCa", "UT-UC10-4.289-KT2")]
    public async Task GhiTepVaoKhoTep_KT2()
    {
        var kq = await Lay<ILuuTep>().LuuAsync([Tep("anh.png", Png)], false);
        Assert.Equal(Png, await File.ReadAllBytesAsync(DuongDan(kq[0].Path)));
    }

    [Fact, Trait("MaCa", "UT-UC10-4.289-KT3")]
    public async Task GhiTepVaoKhoTep_KT3()
    {
        var kq = await Lay<ILuuTep>().LuuAsync([Tep("a.png", Png), Tep("b.png", Png)]);
        Assert.Equal(new[] { "a.png", "b.png" }, kq.Select(x => x.Name));
        Assert.NotEqual(kq[0].Path, kq[1].Path);
    }
}
