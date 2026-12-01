using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC20;

/// <summary>UC20 – quản trị viên quản lý nhà cung cấp (xác minh, quyền hoạt động).</summary>
public abstract class CaUC20(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Admin = null!, TkNcc = null!;
    protected NhaCungCapDichVu Ncc = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Admin = D.TaiKhoan(VaiTro.QUAN_TRI_VIEN); TkNcc = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); Ncc = D.NhaCungCap(taiKhoan: TkNcc);
        await Luu(); DangNhap(Admin);
    }

    protected static readonly byte[] Pdf = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n% tai lieu kiem thu\n%%EOF");
    protected static IFormFile Tep(string ten, byte[]? noiDung = null)
    {
        var b = noiDung ?? Pdf;
        return new FormFile(new MemoryStream(b), 0, b.Length, "Documents", ten) { Headers = new HeaderDictionary(), ContentType = "application/pdf" };
    }
    protected Task<NhaCungCapDichVu> DocNcc(long id) => Db.NhaCungCapDichVu.AsNoTracking().SingleAsync(x => x.MaNhaCungCap == id);
    protected async Task<string> Rv(NhaCungCapDichVu p) => NghiepVuService.Token((await DocNcc(p.MaNhaCungCap)).RowVersion);
    protected static string AnhChup(NhaCungCapDichVu p) => $"{p.TrangThaiXacMinh}|{p.TrangThaiQuyenHoatDong}";

    protected HoSoXacMinhNhaCungCap HoSo(NhaCungCapDichVu p, TrangThaiHoSoXacMinh tt = TrangThaiHoSoXacMinh.ChoXacMinh)
    {
        Db.SaveChanges();
        var h = new HoSoXacMinhNhaCungCap { MaNhaCungCap = p.MaNhaCungCap, NoiDungDangKy = "Đăng ký " + D.Dau, NguoiDaiDien = "Người đại diện", TrangThaiXuLy = tt };
        Db.Add(h);
        return h;
    }
    protected TaiLieuXacMinh TaiLieu(HoSoXacMinhNhaCungCap h, string ten)
    {
        Db.SaveChanges();
        var t = new TaiLieuXacMinh { MaHoSo = h.MaHoSo, TenTepGoc = ten, DuongDan = "2026/" + Guid.NewGuid() + ".pdf", LoaiTep = LoaiTep.pdf, KichThuoc = 100 };
        Db.Add(t);
        return t;
    }
    protected QuyetDinhQuyenHoatDong QuyetDinh(NhaCungCapDichVu p, TrangThaiQuyenHoatDong truoc = TrangThaiQuyenHoatDong.DangHoatDong, TrangThaiQuyenHoatDong sau = TrangThaiQuyenHoatDong.TamDinhChi)
    {
        Db.SaveChanges();
        var d = new QuyetDinhQuyenHoatDong { MaNhaCungCap = p.MaNhaCungCap, TrangThaiTruoc = truoc, TrangThaiSau = sau, LyDo = "Vi phạm điều khoản", CanCu = "Biên bản kiểm tra", MaAdmin = Admin.MaTaiKhoan };
        Db.Add(d);
        return d;
    }
    protected GiaiTrinhNhaCungCap GiaiTrinh(QuyetDinhQuyenHoatDong d, TrangThaiGiaiTrinh tt = TrangThaiGiaiTrinh.ChoXemXet)
    {
        Db.SaveChanges();
        var g = new GiaiTrinhNhaCungCap { MaQuyetDinh = d.MaQuyetDinh, NoiDung = "Giải trình " + D.Dau, TrangThai = tt, KetQuaXemXet = tt == TrangThaiGiaiTrinh.DaXemXet ? "Đã xem" : null, MaAdminXemXet = tt == TrangThaiGiaiTrinh.DaXemXet ? Admin.MaTaiKhoan : null, ThoiDiemXemXet = tt == TrangThaiGiaiTrinh.DaXemXet ? DateTime.UtcNow : null };
        Db.Add(g);
        return g;
    }
    protected async Task<CommandInput> Lenh(NhaCungCapDichVu p, string quyetDinh, string lyDo = "Vi phạm điều khoản dịch vụ nhiều lần") =>
        new() { Id = p.MaNhaCungCap, Version = await Rv(p), Decision = quyetDinh, Reason = lyDo, Evidence = "Biên bản kiểm tra ngày 01/11" };
}

/// <summary>QuanLyNhaCungCapService – bảng 4.410, 4.413, 4.418.</summary>
public sealed class QuanLyNhaCungCapServiceTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    // ---- 4.410 kiemTraHoSo → XacMinhNhaCungCapService.NopHoSoMoiAsync (Require)
    async Task<bool> NopHoSo(string text, string? daiDien, List<IFormFile> tep)
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); D.NhaCungCap(xacMinh: TrangThaiXacMinh.DaThuHoi, quyen: TrangThaiQuyenHoatDong.DaThuHoi, taiKhoan: tk);
        await Luu(); DangNhap(tk);
        try { await Lay<IXacMinhNhaCungCapService>().NopHoSoMoiAsync(new CommandInput { Text = text, Representative = daiDien, Documents = tep }); return true; }
        catch (BusinessException e) when (e.Status == 400) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC20-4.410-KT1")]
    public async Task KiemTraHoSo_KT1() => Assert.True(await NopHoSo("Công ty du lịch kiểm thử", "Nguyễn Văn B", [Tep("giay-phep.pdf")]));

    [Fact, Trait("MaCa", "UT-UC20-4.410-KT2")]
    public async Task KiemTraHoSo_KT2()
    {
        Assert.False(await NopHoSo("Công ty du lịch kiểm thử", "  ", [Tep("giay-phep.pdf")]), "người đại diện rỗng");
        Assert.False(await NopHoSo("   ", "Nguyễn Văn B", [Tep("giay-phep.pdf")]), "thông tin đơn vị rỗng");
    }

    [Fact, Trait("MaCa", "UT-UC20-4.410-KT3")]
    public async Task KiemTraHoSo_KT3()
    {
        Assert.False(await NopHoSo("Công ty du lịch kiểm thử", "Nguyễn Văn B", []), "không có tệp");
        Assert.False(await NopHoSo("Công ty du lịch kiểm thử", "Nguyễn Văn B", Enumerable.Range(1, 11).Select(n => Tep($"tep{n}.pdf")).ToList()), "11 tệp");
        Assert.False(await NopHoSo("Công ty du lịch kiểm thử", "Nguyễn Văn B", [Tep("ghi-chu.txt", "abc"u8.ToArray())]), "sai định dạng");
    }

    // ---- 4.413 ghiTepVaoKhoTep → LuuTepService.LuuAsync
    static string DuongDan(string path) => Path.Combine(MoiTruongKiemThu.ThuMucTepTam, path.Replace('/', Path.DirectorySeparatorChar));

    [Fact, Trait("MaCa", "UT-UC20-4.413-KT1")]
    public async Task GhiTepVaoKhoTep_KT1()
    {
        var kq = await Lay<ILuuTep>().LuuAsync([Tep("giay-phep.pdf")]);
        var luu = await File.ReadAllBytesAsync(DuongDan(kq[0].Path));
        Assert.NotEqual(Pdf, luu); // MaHoa = đúng: tệp trong kho phải khác nội dung gốc (AES-256-GCM)
        Assert.Equal(Pdf, Lay<MaHoaTep>().GiaiMa(luu)); // giải mã bằng khóa cấu hình ra đúng nội dung gốc
    }

    [Fact, Trait("MaCa", "UT-UC20-4.413-KT2")]
    public async Task GhiTepVaoKhoTep_KT2()
    {
        var kq = await Lay<ILuuTep>().LuuAsync([Tep("giay-phep.pdf")], false);
        Assert.Equal(Pdf, await File.ReadAllBytesAsync(DuongDan(kq[0].Path)));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.413-KT3")]
    public async Task GhiTepVaoKhoTep_KT3()
    {
        var kq = await Lay<ILuuTep>().LuuAsync([Tep("mot.pdf"), Tep("hai.pdf")]);
        Assert.Equal(new[] { "mot.pdf", "hai.pdf" }, kq.Select(x => x.Name));
        Assert.NotEqual(kq[0].Path, kq[1].Path);
    }

    // ---- 4.418 kiemTraLyDo → QuyenHoatDongService.TamDinhChiAsync (lý do 10–500)
    async Task<bool> TamDinhChi(string lyDo)
    {
        var p = D.NhaCungCap(); await Luu();
        try { await Lay<IQuyenHoatDongService>().TamDinhChiAsync(await Lenh(p, "TamDinhChi", lyDo)); return true; }
        catch (BusinessException e) when (e.Code == "1301-02") { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC20-4.418-KT1")] public async Task KiemTraLyDo_KT1() => Assert.True(await TamDinhChi("Vi phạm điều khoản dịch vụ nhiều lần"));
    [Fact, Trait("MaCa", "UT-UC20-4.418-KT2")] public async Task KiemTraLyDo_KT2() => Assert.False(await TamDinhChi("   "));

    [Fact, Trait("MaCa", "UT-UC20-4.418-KT3")]
    public async Task KiemTraLyDo_KT3()
    {
        Assert.True(await TamDinhChi(new string('a', 10)), "10 ký tự phải hợp lệ");
        Assert.True(await TamDinhChi(new string('a', 500)), "500 ký tự phải hợp lệ");
        Assert.False(await TamDinhChi(new string('a', 9)), "9 ký tự phải bị từ chối");
        Assert.False(await TamDinhChi(new string('a', 501)), "501 ký tự phải bị từ chối");
    }
}

/// <summary>HoSoXacMinhNhaCungCap – bảng 4.414, 4.416.</summary>
public sealed class HoSoXacMinhNhaCungCapTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    Task<int> Dem() => Db.HoSoXacMinhNhaCungCap.CountAsync(x => x.MaNhaCungCap == Ncc.MaNhaCungCap);

    [Fact, Trait("MaCa", "UT-UC20-4.414-KT1")]
    public async Task TaoHoSo_KT1()
    {
        var truoc = await Dem();
        var h = await Lay<IHoSoXacMinh>().TaoHoSoMoi(Ncc.MaNhaCungCap, "Nội dung đăng ký mới", [new TepDaLuu("a.pdf", "2026/a.pdf", "pdf", 100)]);
        Db.ChangeTracker.Clear();
        Assert.Equal(truoc + 1, await Dem());
        var moi = await Db.HoSoXacMinhNhaCungCap.AsNoTracking().SingleAsync(x => x.MaHoSo == h.MaHoSo);
        Assert.Equal(("Nội dung đăng ký mới", Ncc.NguoiLienHe, TrangThaiHoSoXacMinh.ChoXacMinh), (moi.NoiDungDangKy, moi.NguoiDaiDien, moi.TrangThaiXuLy));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.414-KT2")]
    public async Task TaoHoSo_KT2()
    {
        var truoc = await Dem();
        await GoiRoiHuy(() => Lay<IHoSoXacMinh>().TaoHoSoMoi(Ncc.MaNhaCungCap, "Nội dung", []));
        Assert.Equal(truoc, await Dem());
    }

    [Fact, Trait("MaCa", "UT-UC20-4.416-KT1")]
    public async Task LayChiTiet_KT1()
    {
        var h = HoSo(Ncc); HoSo(D.NhaCungCap()); await Luu();
        var kq = (await Lay<IXacMinhNhaCungCapService>().XemHoSoAsync(h.MaHoSo))!.Value;
        Assert.Equal((h.MaHoSo, h.NoiDungDangKy, h.NguoiDaiDien, Ncc.MaNhaCungCap), (kq.Profile.MaHoSo, kq.Profile.NoiDungDangKy, kq.Profile.NguoiDaiDien, kq.Provider.MaNhaCungCap));
        Assert.NotEmpty(kq.Profile.RowVersion);
    }

    [Fact, Trait("MaCa", "UT-UC20-4.416-KT2")]
    public async Task LayChiTiet_KT2()
    {
        var hoSoNguoiKhac = HoSo(D.NhaCungCap()); await Luu(); DangNhap(TkNcc);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IXacMinhNhaCungCapService>().XemHoSoAsync(hoSoNguoiKhac.MaHoSo));
        Assert.Equal(403, e.Status);
    }

    [Fact, Trait("MaCa", "UT-UC20-4.416-KT3")]
    public async Task LayChiTiet_KT3()
    {
        var ma = (await Db.HoSoXacMinhNhaCungCap.MaxAsync(x => (long?)x.MaHoSo) ?? 0) + 1000;
        var loi = await Record.ExceptionAsync(() => Lay<IXacMinhNhaCungCapService>().XemHoSoAsync(ma));
        Assert.Null(loi);
    }

    // ---- 4.411 timTheoLuotGui (M5)
    [Fact, Trait("MaCa", "UT-UC20-4.411-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        var h = HoSo(Ncc); h.MaLuotGui = g; await Luu(); DangNhap(TkNcc); var ma = h.MaHoSo;
        var dem = await Db.HoSoXacMinhNhaCungCap.CountAsync();
        Assert.Equal(ma, (await Lay<IXacMinhNhaCungCapService>().TimLuotGuiAsync(g))!.MaHoSo);
        
        Assert.Equal(dem, await Db.HoSoXacMinhNhaCungCap.CountAsync()); // không tạo bản ghi mới
    }

    [Fact, Trait("MaCa", "UT-UC20-4.411-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        var h = HoSo(Ncc); h.MaLuotGui = g; await Luu(); DangNhap(TkNcc); var ma = h.MaHoSo;
        await DangNhapNguoiKhac();
        Assert.Null(await Lay<IXacMinhNhaCungCapService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.411-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<IXacMinhNhaCungCapService>().TimLuotGuiAsync(Guid.NewGuid()));

    async Task DangNhapNguoiKhac() { var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); D.NhaCungCap(taiKhoan: tk); await Luu(); DangNhap(tk); }

    // ---- 4.412 demGuiGanDay → XacMinhNhaCungCapService.DemGuiGanDayAsync (tối đa 5 hồ sơ/ngày, C07)
    async Task<(TaiKhoan Tk, bool ChoGui)> NopSauKhiCo(int trongNgay, int cu = 0)
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var p = D.NhaCungCap(xacMinh: TrangThaiXacMinh.DaThuHoi, quyen: TrangThaiQuyenHoatDong.DaThuHoi, taiKhoan: tk);
        var bayGio = Lay<IDongHo>().BayGioUtc;
        for (var n = 0; n < trongNgay; n++) HoSo(p, TrangThaiHoSoXacMinh.TuChoi).ThoiDiemNop = bayGio.AddHours(-1);
        for (var n = 0; n < cu; n++) HoSo(p, TrangThaiHoSoXacMinh.TuChoi).ThoiDiemNop = bayGio.AddDays(-1).AddSeconds(-1);
        await Luu(); DangNhap(tk);
        try { await Lay<IXacMinhNhaCungCapService>().NopHoSoMoiAsync(new CommandInput { Text = "Hồ sơ mới", Representative = "Người đại diện", Documents = [Tep("giay-phep.pdf")] }); return (tk, true); }
        catch (BusinessException e) when (e.Status == 429) { return (tk, false); }
    }
    Task<int> DemGui(TaiKhoan tk) => Lay<IXacMinhNhaCungCapService>().DemGuiGanDayAsync(tk.MaTaiKhoan);

    [Fact, Trait("MaCa", "UT-UC20-4.412-KT1")]
    public async Task DemGuiGanDay_KT1()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var p = D.NhaCungCap(taiKhoan: tk); var bayGio = Lay<IDongHo>().BayGioUtc;
        for (var n = 0; n < 4; n++) HoSo(p, TrangThaiHoSoXacMinh.TuChoi).ThoiDiemNop = bayGio.AddHours(-2);
        await Luu();
        Assert.Equal(4, await DemGui(tk));
        Assert.True((await NopSauKhiCo(4)).ChoGui); // hàm điều phối vẫn cho gửi
    }

    [Fact, Trait("MaCa", "UT-UC20-4.412-KT2")]
    public async Task DemGuiGanDay_KT2()
    {
        var (tk, choGui) = await NopSauKhiCo(5);
        Assert.False(choGui); // C07: vượt giới hạn tần suất
        Assert.Equal(5, await DemGui(tk));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.412-KT3")]
    public async Task DemGuiGanDay_KT3()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var p = D.NhaCungCap(taiKhoan: tk); var bayGio = Lay<IDongHo>().BayGioUtc;
        HoSo(p, TrangThaiHoSoXacMinh.TuChoi).ThoiDiemNop = bayGio.AddDays(-1).AddSeconds(-1);
        HoSo(p, TrangThaiHoSoXacMinh.TuChoi).ThoiDiemNop = bayGio.AddMinutes(-5);
        await Luu();
        Assert.Equal(1, await DemGui(tk)); // bản ghi cũ hơn 1 ngày không được đếm
    }
}

/// <summary>TaiLieuXacMinh – bảng 4.415, 4.417.</summary>
public sealed class TaiLieuXacMinhTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    [Fact, Trait("MaCa", "UT-UC20-4.415-KT1")]
    public async Task LuuTep_KT1()
    {
        var h = HoSo(Ncc); await Luu();
        await Lay<IHoSoXacMinh>().ThemTaiLieu(h.MaHoSo, [new TepDaLuu("a.pdf", "2026/a.pdf", "pdf", 120), new TepDaLuu("b.png", "2026/b.png", "png", 80)], 2);
        await Luu();
        var ds = await Db.TaiLieuXacMinh.AsNoTracking().Where(x => x.MaHoSo == h.MaHoSo).OrderBy(x => x.MaTaiLieu).ToListAsync();
        Assert.Equal(new[] { ("a.pdf", LoaiTep.pdf, 120, 2), ("b.png", LoaiTep.png, 80, 2) }, ds.Select(x => (x.TenTepGoc, x.LoaiTep, x.KichThuoc, x.LanNop)));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.415-KT2")]
    public async Task LuuTep_KT2()
    {
        var h = HoSo(Ncc); await Luu();
        await GoiRoiHuy(() => Lay<IHoSoXacMinh>().ThemTaiLieu(h.MaHoSo, [new TepDaLuu("a.pdf", "2026/a.pdf", "pdf", 120)], 1));
        Assert.Equal(0, await Db.TaiLieuXacMinh.CountAsync(x => x.MaHoSo == h.MaHoSo));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.417-KT1")]
    public async Task LayTheoHoSo_KT1()
    {
        var h = HoSo(Ncc); var a = TaiLieu(h, "a.pdf"); var b = TaiLieu(h, "b.pdf"); await Luu();
        var kq = (await Lay<IXacMinhNhaCungCapService>().XemHoSoAsync(h.MaHoSo))!.Value;
        Assert.Equal(new[] { a.MaTaiLieu, b.MaTaiLieu }.Order(), kq.Files.Select(x => x.MaTaiLieu).Order());
    }

    [Fact, Trait("MaCa", "UT-UC20-4.417-KT2")]
    public async Task LayTheoHoSo_KT2()
    {
        var h = HoSo(Ncc); var doiChung = TaiLieu(h, "a.pdf"); TaiLieu(HoSo(D.NhaCungCap()), "khac.pdf"); await Luu();
        var kq = (await Lay<IXacMinhNhaCungCapService>().XemHoSoAsync(h.MaHoSo))!.Value;
        Assert.Equal(new[] { doiChung.MaTaiLieu }, kq.Files.Select(x => x.MaTaiLieu));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.417-KT3")]
    public async Task LayTheoHoSo_KT3()
    {
        var h = HoSo(Ncc); await Luu();
        Assert.Empty((await Lay<IXacMinhNhaCungCapService>().XemHoSoAsync(h.MaHoSo))!.Value.Files);
    }
}

/// <summary>Đếm hệ quả trước khi đổi quyền – bảng 4.419, 4.420, 4.421.</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    // ---- 4.419 demTheoNhaCungCap → QuyenHoatDongService.XemHeQuaAsync
    [Fact, Trait("MaCa", "UT-UC20-4.419-KT1")]
    public async Task DemTheoNhaCungCap_KT1()
    {
        D.CoSo(Ncc); D.CoSo(Ncc); D.CoSo(Ncc); D.CoSo(Ncc, trangThai: "Pending"); await Luu();
        var kq = await Lay<IQuyenHoatDongService>().XemHeQuaAsync(Ncc.MaNhaCungCap, "TamDinhChi");
        var dem = typeof(RightsConsequences).GetProperties().Where(p => p.PropertyType == typeof(int)).Select(p => (p.Name, (int)p.GetValue(kq)!)).ToList();
        Assert.Contains(dem, x => x.Item2 == 3); // số cơ sở đã công bố của NCC
    }

    [Fact, Trait("MaCa", "UT-UC20-4.419-KT2")]
    public async Task DemTheoNhaCungCap_KT2()
    {
        var kq = await Lay<IQuyenHoatDongService>().XemHeQuaAsync(Ncc.MaNhaCungCap, "TamDinhChi");
        Assert.All(typeof(RightsConsequences).GetProperties().Where(p => p.PropertyType == typeof(int)), p => Assert.Equal(0, (int)p.GetValue(kq)!));
    }
}

public sealed class DichVuDuLichTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    // ---- 4.420 demDangCongBo → QuanLyDichVuService.DemDichVuTiepNhan
    [Fact, Trait("MaCa", "UT-UC20-4.420-KT1")]
    public async Task DemDangCongBo_KT1()
    {
        D.DichVu(Ncc); D.DichVu(Ncc); D.DichVu(Ncc); D.DichVu(Ncc, congBo: TrangThaiCongBo.NgungCongBo); await Db.SaveChangesAsync();
        await Db.DichVuDuLich.Where(x => x.MaNhaCungCap == Ncc.MaNhaCungCap && x.TrangThaiCongBo == TrangThaiCongBo.NgungCongBo).ExecuteUpdateAsync(u => u.SetProperty(x => x.TrangThaiTiepNhan, TrangThaiTiepNhan.KhongTiepNhanMoi));
        Db.ChangeTracker.Clear();
        Assert.Equal(3, await Lay<IDichVu>().DemDichVuTiepNhan(Ncc.MaNhaCungCap));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.420-KT2")]
    public async Task DemDangCongBo_KT2() => Assert.Equal(0, await Lay<IDichVu>().DemDichVuTiepNhan(Ncc.MaNhaCungCap));

    // ---- 4.424 ngungTiepNhan → QuanLyDichVuService.KhoaTiepNhan; 4.427 moLaiTiepNhan → MoTiepNhan
    async Task<(QuyetDinhQuyenHoatDong D, List<long> Dv)> Chuan(bool daKhoa)
    {
        var d = QuyetDinh(Ncc); var a = D.DichVu(Ncc); var b = D.DichVu(Ncc); var khac = D.DichVu(D.NhaCungCap());
        await Db.SaveChangesAsync();
        if (daKhoa) foreach (var s in new[] { a, b }) { s.TrangThaiTiepNhan = TrangThaiTiepNhan.KhongTiepNhanMoi; s.MaQuyetDinhKhongTiepNhan = d.MaQuyetDinh; }
        await Luu();
        return (d, [a.MaDichVu, b.MaDichVu, khac.MaDichVu]);
    }
    async Task<List<(TrangThaiTiepNhan, long?)>> Doc(List<long> ds) => (await Db.DichVuDuLich.AsNoTracking().Where(x => ds.Contains(x.MaDichVu)).OrderBy(x => x.MaDichVu).Select(x => new { x.TrangThaiTiepNhan, x.MaQuyetDinhKhongTiepNhan }).ToListAsync()).Select(x => (x.TrangThaiTiepNhan, x.MaQuyetDinhKhongTiepNhan)).ToList();

    [Fact, Trait("MaCa", "UT-UC20-4.424-KT1")]
    public async Task NgungTiepNhan_KT1()
    {
        var (d, ds) = await Chuan(false);
        await Lay<IDichVu>().KhoaTiepNhan(Ncc.MaNhaCungCap, d.MaQuyetDinh);
        Assert.Equal(new (TrangThaiTiepNhan, long?)[] { (TrangThaiTiepNhan.KhongTiepNhanMoi, d.MaQuyetDinh), (TrangThaiTiepNhan.KhongTiepNhanMoi, d.MaQuyetDinh), (TrangThaiTiepNhan.TiepNhan, null) }, await Doc(ds));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.424-KT2")]
    public async Task NgungTiepNhan_KT2()
    {
        var (d, ds) = await Chuan(false); var truoc = await Doc(ds);
        await GoiRoiHuy(() => Lay<IDichVu>().KhoaTiepNhan(Ncc.MaNhaCungCap, d.MaQuyetDinh));
        Assert.Equal(truoc, await Doc(ds));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.427-KT1")]
    public async Task MoLaiTiepNhan_KT1()
    {
        var (d, ds) = await Chuan(true);
        await Lay<IDichVu>().MoTiepNhan(d.MaQuyetDinh);
        Assert.Equal(new (TrangThaiTiepNhan, long?)[] { (TrangThaiTiepNhan.TiepNhan, null), (TrangThaiTiepNhan.TiepNhan, null), (TrangThaiTiepNhan.TiepNhan, null) }, await Doc(ds));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.427-KT2")]
    public async Task MoLaiTiepNhan_KT2()
    {
        var (d, ds) = await Chuan(true); var truoc = await Doc(ds);
        await GoiRoiHuy(() => Lay<IDichVu>().MoTiepNhan(d.MaQuyetDinh));
        Assert.Equal(truoc, await Doc(ds));
    }
}

public sealed class YeuCauDatDichVuTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    // ---- 4.421 demDangMo → DatDichVuService.DemYeuCauDangCho
    [Fact, Trait("MaCa", "UT-UC20-4.421-KT1")]
    public async Task DemDangMo_KT1()
    {
        var dv = D.DichVu(Ncc); var k = D.TaiKhoan();
        D.YeuCau(dv, k); D.YeuCau(dv, k); D.YeuCau(dv, k, TrangThaiYeuCau.DaXacNhan); D.YeuCau(dv, k, TrangThaiYeuCau.DaHuy, lyDo: "Khách hủy");
        await Luu();
        Assert.Equal(3, await Lay<IYeuCauDatDichVu>().DemYeuCauDangCho(Ncc.MaNhaCungCap)); // “Chờ phản hồi”, “Đã xác nhận”
    }

    [Fact, Trait("MaCa", "UT-UC20-4.421-KT2")]
    public async Task DemDangMo_KT2() => Assert.Equal(0, await Lay<IYeuCauDatDichVu>().DemYeuCauDangCho(Ncc.MaNhaCungCap));
}

/// <summary>QuyetDinhQuyenHoatDong – bảng 4.422, 4.429.</summary>
public sealed class QuyetDinhQuyenHoatDongTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    Task<int> Dem() => Db.QuyetDinhQuyenHoatDong.CountAsync(x => x.MaNhaCungCap == Ncc.MaNhaCungCap);

    [Fact, Trait("MaCa", "UT-UC20-4.422-KT1")]
    public async Task TaoQuyetDinh_KT1()
    {
        var truoc = await Dem(); var i = await Lenh(Ncc, "TamDinhChi"); i.Until = HomNayThat.AddDays(30);
        await Lay<IQuyenHoatDongService>().TamDinhChiAsync(i);
        Assert.Equal(truoc + 1, await Dem());
        var d = await Db.QuyetDinhQuyenHoatDong.AsNoTracking().Where(x => x.MaNhaCungCap == Ncc.MaNhaCungCap).OrderByDescending(x => x.MaQuyetDinh).FirstAsync();
        Assert.Equal((TrangThaiQuyenHoatDong.DangHoatDong, TrangThaiQuyenHoatDong.TamDinhChi, i.Reason, i.Evidence, i.Until, Admin.MaTaiKhoan), (d.TrangThaiTruoc, d.TrangThaiSau, d.LyDo, d.CanCu, d.ThoiHan, d.MaAdmin));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.422-KT2")]
    public async Task TaoQuyetDinh_KT2()
    {
        var truoc = await Dem(); var i = await Lenh(Ncc, "TamDinhChi");
        await GoiRoiHuy(() => Lay<IQuyenHoatDongService>().TamDinhChiAsync(i));
        Assert.Equal(truoc, await Dem());
    }

    // ---- 4.429 kiemTraChuHoSoXacMinh → NhanGiaiTrinhAsync (Ensure quyết định thuộc nhà cung cấp)
    [Fact, Trait("MaCa", "UT-UC20-4.429-KT1")]
    public async Task KiemTraChuHoSoXacMinh_KT1()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var p = D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi, taiKhoan: tk); var d = QuyetDinh(p); await Luu(); DangNhap(tk);
        Assert.Null(await Record.ExceptionAsync(() => Lay<IQuyenHoatDongService>().NhanGiaiTrinhAsync(new CommandInput { Id = d.MaQuyetDinh, Text = "Chúng tôi đã khắc phục" })));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.429-KT2")]
    public async Task KiemTraChuHoSoXacMinh_KT2()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var p = D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi, taiKhoan: tk); QuyetDinh(p);
        var cuaNguoiKhac = QuyetDinh(D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi)); await Luu(); DangNhap(tk);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IQuyenHoatDongService>().NhanGiaiTrinhAsync(new CommandInput { Id = cuaNguoiKhac.MaQuyetDinh, Text = "Giải trình" }));
        Assert.Equal("1301-07", e.Code);
        Assert.Equal(0, await Db.GiaiTrinhNhaCungCap.CountAsync(x => x.MaQuyetDinh == cuaNguoiKhac.MaQuyetDinh));
    }
}

/// <summary>NhaCungCapDichVu – bảng 4.423, 4.426.</summary>
public sealed class NhaCungCapDichVuTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    // ---- 4.423 capNhatQuyenHoatDong → DangKyService.CapNhatQuyen
    async Task<(string Truoc, string Sau, Exception? Loi)> Doi(NhaCungCapDichVu p, TrangThaiQuyenHoatDong moi)
    {
        await Luu(); var truoc = AnhChup(await DocNcc(p.MaNhaCungCap)); Exception? loi = null;
        try { await Lay<INhaCungCap>().CapNhatQuyen(p.MaNhaCungCap, moi); await Db.SaveChangesAsync(); }
        catch (Exception e) { loi = e; Db.ChangeTracker.Clear(); }
        return (truoc, AnhChup(await DocNcc(p.MaNhaCungCap)), loi);
    }

    [Fact, Trait("MaCa", "UT-UC20-4.423-KT1")]
    public async Task CapNhatQuyenHoatDong_KT1()
    {
        var (_, sau, loi) = await Doi(Ncc, TrangThaiQuyenHoatDong.TamDinhChi);
        Assert.Null(loi);
        Assert.Equal("DaXacMinh|TamDinhChi", sau);
    }

    [Fact, Trait("MaCa", "UT-UC20-4.423-KT2")]
    public async Task CapNhatQuyenHoatDong_KT2()
    {
        var thuHoi = D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.DaThuHoi);
        var (truoc, sau, _) = await Doi(thuHoi, TrangThaiQuyenHoatDong.DangHoatDong);
        Assert.Equal(truoc, sau);
    }

    [Fact, Trait("MaCa", "UT-UC20-4.423-KT3")]
    public void CapNhatQuyenHoatDong_KT3()
    {
        // Phiên bản lệch (M1): unit phải nhận phiên bản để từ chối khi CSDL đã ở n + 1.
        var p = typeof(INhaCungCap).GetMethod("CapNhatQuyen")!.GetParameters();
        Assert.Contains(p, x => x.Name!.Contains("phien", StringComparison.OrdinalIgnoreCase) || x.Name.Contains("version", StringComparison.OrdinalIgnoreCase));
    }

    // ---- 4.426 khoiPhucQuyenHoatDong → QuyenHoatDongService.KhoiPhucAsync
    [Fact, Trait("MaCa", "UT-UC20-4.426-KT1")]
    public async Task KhoiPhucQuyenHoatDong_KT1()
    {
        var p = D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi); QuyetDinh(p); await Luu();
        await Lay<IQuyenHoatDongService>().KhoiPhucAsync(await Lenh(p, "", "Đã khắc phục đầy đủ các vi phạm"));
        Assert.Equal("DaXacMinh|DangHoatDong", AnhChup(await DocNcc(p.MaNhaCungCap)));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.426-KT2")]
    public async Task KhoiPhucQuyenHoatDong_KT2()
    {
        var p = D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi); QuyetDinh(p); await Luu();
        var truoc = AnhChup(await DocNcc(p.MaNhaCungCap)); var i = await Lenh(p, "", "Đã khắc phục đầy đủ các vi phạm");
        await GoiRoiHuy(() => Lay<IQuyenHoatDongService>().KhoiPhucAsync(i));
        Assert.Equal(truoc, AnhChup(await DocNcc(p.MaNhaCungCap)));
    }
}

/// <summary>GiaiTrinhNhaCungCap – bảng 4.425, 4.430; TaiLieuGiaiTrinh – bảng 4.431.</summary>
public sealed class GiaiTrinhNhaCungCapTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    Task<GiaiTrinhNhaCungCap> Doc(long id) => Db.GiaiTrinhNhaCungCap.AsNoTracking().SingleAsync(x => x.MaGiaiTrinh == id);

    [Fact, Trait("MaCa", "UT-UC20-4.425-KT1")]
    public async Task CapNhatKetQua_KT1()
    {
        var g = GiaiTrinh(QuyetDinh(Ncc)); await Luu();
        await Lay<IQuyenHoatDongService>().XemXetGiaiTrinhAsync(new CommandInput { Id = g.MaGiaiTrinh, Reason = "Chấp nhận giải trình" });
        var sau = await Doc(g.MaGiaiTrinh);
        Assert.Equal((TrangThaiGiaiTrinh.DaXemXet, "Chấp nhận giải trình", (long?)Admin.MaTaiKhoan), (sau.TrangThai, sau.KetQuaXemXet, sau.MaAdminXemXet));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.425-KT2")]
    public async Task CapNhatKetQua_KT2()
    {
        var g = GiaiTrinh(QuyetDinh(Ncc), TrangThaiGiaiTrinh.DaXemXet); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IQuyenHoatDongService>().XemXetGiaiTrinhAsync(new CommandInput { Id = g.MaGiaiTrinh, Reason = "Xem lại" }));
        Assert.Equal("1301-06", e.Code);
        Assert.Equal("Đã xem", (await Doc(g.MaGiaiTrinh)).KetQuaXemXet);
    }

    async Task<(TaiKhoan Tk, QuyetDinhQuyenHoatDong D)> NccBiTamDinhChi()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var p = D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi, taiKhoan: tk); var d = QuyetDinh(p); await Luu(); DangNhap(tk);
        return (tk, d);
    }

    [Fact, Trait("MaCa", "UT-UC20-4.430-KT1")]
    public async Task TaoGiaiTrinh_KT1()
    {
        var (_, d) = await NccBiTamDinhChi();
        await Lay<IQuyenHoatDongService>().NhanGiaiTrinhAsync(new CommandInput { Id = d.MaQuyetDinh, Text = "  Chúng tôi đã khắc phục  " });
        var g = Assert.Single(await Db.GiaiTrinhNhaCungCap.AsNoTracking().Where(x => x.MaQuyetDinh == d.MaQuyetDinh).ToListAsync());
        Assert.Equal(("Chúng tôi đã khắc phục", TrangThaiGiaiTrinh.ChoXemXet), (g.NoiDung, g.TrangThai));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.430-KT2")]
    public async Task TaoGiaiTrinh_KT2()
    {
        var (_, d) = await NccBiTamDinhChi();
        await GoiRoiHuy(() => Lay<IQuyenHoatDongService>().NhanGiaiTrinhAsync(new CommandInput { Id = d.MaQuyetDinh, Text = "Giải trình" }));
        Assert.Equal(0, await Db.GiaiTrinhNhaCungCap.CountAsync(x => x.MaQuyetDinh == d.MaQuyetDinh));
    }

    // ---- 4.428 timTheoLuotGui (M5)
    [Fact, Trait("MaCa", "UT-UC20-4.428-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        var qd = QuyetDinh(Ncc); var gt = GiaiTrinh(qd); gt.MaLuotGui = g; await Luu(); DangNhap(TkNcc); var ma = gt.MaGiaiTrinh;
        var dem = await Db.GiaiTrinhNhaCungCap.CountAsync();
        Assert.Equal(ma, (await Lay<IQuyenHoatDongService>().TimLuotGuiAsync(g))!.MaGiaiTrinh);
        
        Assert.Equal(dem, await Db.GiaiTrinhNhaCungCap.CountAsync()); // không tạo bản ghi mới
    }

    [Fact, Trait("MaCa", "UT-UC20-4.428-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        var qd = QuyetDinh(Ncc); var gt = GiaiTrinh(qd); gt.MaLuotGui = g; await Luu(); DangNhap(TkNcc); var ma = gt.MaGiaiTrinh;
        await DangNhapNguoiKhac();
        Assert.Null(await Lay<IQuyenHoatDongService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.428-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<IQuyenHoatDongService>().TimLuotGuiAsync(Guid.NewGuid()));

    async Task DangNhapNguoiKhac() { var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); D.NhaCungCap(taiKhoan: tk); await Luu(); DangNhap(tk); }
}

public sealed class TaiLieuGiaiTrinhTests(MoiTruongKiemThu mt) : CaUC20(mt)
{
    async Task<QuyetDinhQuyenHoatDong> NccBiTamDinhChi()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var p = D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi, taiKhoan: tk); var d = QuyetDinh(p); await Luu(); DangNhap(tk);
        return d;
    }
    Task<int> Dem(long d) => Db.Set<TaiLieuGiaiTrinh>().CountAsync(t => Db.GiaiTrinhNhaCungCap.Any(g => g.MaGiaiTrinh == t.MaGiaiTrinh && g.MaQuyetDinh == d));

    [Fact, Trait("MaCa", "UT-UC20-4.431-KT1")]
    public async Task LuuTep_KT1()
    {
        var d = await NccBiTamDinhChi();
        await Lay<IQuyenHoatDongService>().NhanGiaiTrinhAsync(new CommandInput { Id = d.MaQuyetDinh, Text = "Giải trình kèm tài liệu", Documents = [Tep("bien-ban.pdf"), Tep("hoa-don.pdf")] });
        var ds = await Db.Set<TaiLieuGiaiTrinh>().AsNoTracking().Where(t => Db.GiaiTrinhNhaCungCap.Any(g => g.MaGiaiTrinh == t.MaGiaiTrinh && g.MaQuyetDinh == d.MaQuyetDinh)).OrderBy(t => t.MaTaiLieu).ToListAsync();
        Assert.Equal(new[] { "bien-ban.pdf", "hoa-don.pdf" }, ds.Select(x => x.TenTepGoc));
        Assert.All(ds, x => Assert.Equal(LoaiTep.pdf, x.LoaiTep));
    }

    [Fact, Trait("MaCa", "UT-UC20-4.431-KT2")]
    public async Task LuuTep_KT2()
    {
        var d = await NccBiTamDinhChi();
        await GoiRoiHuy(() => Lay<IQuyenHoatDongService>().NhanGiaiTrinhAsync(new CommandInput { Id = d.MaQuyetDinh, Text = "Giải trình", Documents = [Tep("bien-ban.pdf")] }));
        Assert.Equal(0, await Dem(d.MaQuyetDinh));
    }
}
