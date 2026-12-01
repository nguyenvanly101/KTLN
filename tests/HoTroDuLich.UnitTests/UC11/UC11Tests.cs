using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC11;

/// <summary>UC11 – báo cáo vi phạm (bài viết, tin nhắn) và xử lý của quản trị viên.</summary>
public abstract class CaUC11(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!, TacGia = null!, Admin = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); TacGia = D.TaiKhoan(); Admin = D.TaiKhoan(VaiTro.QUAN_TRI_VIEN); await Luu(); DangNhap(Khach);
    }
    protected BaiViet Bai(TaiKhoan? tg = null)
    {
        Db.SaveChanges();
        var p = new BaiViet { AuthorId = (tg ?? TacGia).MaTaiKhoan, Content = "Bài viết " + D.Dau, Visibility = "Public", CreatedAt = DateTime.UtcNow };
        Db.Add(p);
        return p;
    }
    protected BaoCaoBaiViet BaoCao(BaiViet p, TaiKhoan nguoi, string tt = "Open", DateTime? luc = null)
    {
        Db.SaveChanges();
        var r = new BaoCaoBaiViet { ReporterId = nguoi.MaTaiKhoan, PostId = p.Id, Reason = "Spam", Status = tt, CreatedAt = luc ?? DateTime.UtcNow, HandledAt = tt == "Open" ? null : DateTime.UtcNow.AddHours(-1) };
        Db.Add(r);
        return r;
    }
    protected async Task<(CuocTroChuyen C, TinNhanChat M)> HoiThoai(TaiKhoan a, TaiKhoan b)
    {
        await Db.SaveChangesAsync();
        var c = new CuocTroChuyen { TravelerId = a.MaTaiKhoan, PeerId = b.MaTaiKhoan, LastMessageAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow };
        Db.Add(c); await Db.SaveChangesAsync();
        var m = new TinNhanChat { ConversationId = c.Id, SenderId = b.MaTaiKhoan, Side = "Traveler", Kind = "Text", Body = "Tin quấy rối " + D.Dau, CreatedAt = DateTime.UtcNow };
        Db.Add(m); await Luu();
        return (c, m);
    }
}

/// <summary>BaoCaoViPhamService – bảng 4.293, 4.306.</summary>
public sealed class BaoCaoViPhamServiceTests(MoiTruongKiemThu mt) : CaUC11(mt)
{
    static string[] LyDo() => (string[])typeof(PostService).GetField("ReportReasons", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;

    [Fact, Trait("MaCa", "UT-UC11-4.293-KT1")]
    public void LayDanhSachLyDo_KT1()
    {
        var ds = LyDo();
        Assert.NotEmpty(ds); Assert.Contains("Spam", ds); Assert.Contains("LuaDao", ds); Assert.Contains("Khac", ds);
        Assert.Equal(ds.Length, ds.Distinct().Count());
    }

    [Fact, Trait("MaCa", "UT-UC11-4.293-KT2")]
    public async Task LayDanhSachLyDo_KT2()
    {
        Assert.DoesNotContain("KhongCoTrongDanhMuc", LyDo());
        var p = Bai(); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<PostService>().Report(p.Id, null, "KhongCoTrongDanhMuc", null));
        Assert.Equal(400, e.Status);
    }

    // ---- 4.306 kiemTraLyDo → TravelerAdminService.SetActive (Require lý do)
    async Task<bool> KhoaVoiLyDo(string lyDo)
    {
        var a = D.TaiKhoan(); await Luu(); DangNhap(Admin);
        try { await Lay<TravelerAdminService>().SetActive(a.MaTaiKhoan, false, lyDo); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC11-4.306-KT1")] public async Task KiemTraLyDo_KT1() => Assert.True(await KhoaVoiLyDo("Đăng nội dung lừa đảo nhiều lần"));
    [Fact, Trait("MaCa", "UT-UC11-4.306-KT2")] public async Task KiemTraLyDo_KT2() => Assert.False(await KhoaVoiLyDo("   "));

    [Fact, Trait("MaCa", "UT-UC11-4.306-KT3")]
    public async Task KiemTraLyDo_KT3()
    {
        Assert.True(await KhoaVoiLyDo(new string('a', 10)), "10 ký tự phải hợp lệ");
        Assert.True(await KhoaVoiLyDo(new string('a', 500)), "500 ký tự phải hợp lệ");
        Assert.False(await KhoaVoiLyDo(new string('a', 9)), "9 ký tự phải bị từ chối");
        Assert.False(await KhoaVoiLyDo(new string('a', 501)), "501 ký tự phải bị từ chối");
    }
}

/// <summary>BaoCaoViPham – bảng 4.295, 4.298, 4.299, 4.300, 4.304, 4.309.</summary>
public sealed class BaoCaoViPhamTests(MoiTruongKiemThu mt) : CaUC11(mt)
{
    static readonly DateOnly Nay = new(2027, 6, 15);

    // ---- 4.295 demGuiGanDay → PostService.Report (1 giờ < 10)
    async Task<bool> GuiSauKhiCo(int trongCuaSo, int ngoaiCuaSo = 0)
    {
        HomNay(Nay); var bayGio = Lay<IDongHo>().BayGioUtc; var p = Bai(); var cu = Bai();
        for (var n = 0; n < trongCuaSo; n++) BaoCao(cu, Khach, "Done", bayGio.AddMinutes(-30));
        for (var n = 0; n < ngoaiCuaSo; n++) BaoCao(cu, Khach, "Done", bayGio.AddHours(-1).AddSeconds(-1));
        await Luu();
        try { await Lay<PostService>().Report(p.Id, null, "Spam", null); return true; }
        catch (BusinessException e) when (e.Status == 429) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC11-4.295-KT1")] public async Task DemGuiGanDay_KT1() => Assert.True(await GuiSauKhiCo(9));
    [Fact, Trait("MaCa", "UT-UC11-4.295-KT2")] public async Task DemGuiGanDay_KT2() => Assert.False(await GuiSauKhiCo(10));
    [Fact, Trait("MaCa", "UT-UC11-4.295-KT3")] public async Task DemGuiGanDay_KT3() => Assert.True(await GuiSauKhiCo(1, ngoaiCuaSo: 9));

    // ---- 4.298 kiemTraTrung → PostService.Report (AnyAsync Status = Open)
    [Fact, Trait("MaCa", "UT-UC11-4.298-KT1")]
    public async Task KiemTraTrung_KT1()
    {
        var p = Bai(); BaoCao(p, Khach, "Done"); BaoCao(p, D.TaiKhoan()); await Luu();
        Assert.Null(await Record.ExceptionAsync(() => Lay<PostService>().Report(p.Id, null, "Spam", null)));
    }

    [Fact, Trait("MaCa", "UT-UC11-4.298-KT2")]
    public async Task KiemTraTrung_KT2()
    {
        var p = Bai(); BaoCao(p, Khach); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<PostService>().Report(p.Id, null, "LuaDao", null));
        Assert.Equal(409, e.Status);
        Assert.Equal(1, await Db.Set<BaoCaoBaiViet>().CountAsync(r => r.PostId == p.Id && r.ReporterId == Khach.MaTaiKhoan));
    }

    // ---- 4.299 taoBaoCao → PostService.Report
    [Fact, Trait("MaCa", "UT-UC11-4.299-KT1")]
    public async Task TaoBaoCao_KT1()
    {
        var p = Bai(); await Luu();
        await Lay<PostService>().Report(p.Id, null, "LuaDao", "  Bán tour giả  ");
        var r = Assert.Single(await Db.Set<BaoCaoBaiViet>().AsNoTracking().Where(x => x.PostId == p.Id).ToListAsync());
        Assert.Equal((Khach.MaTaiKhoan, "LuaDao", "Bán tour giả", "Open", (long?)null), (r.ReporterId, r.Reason, r.Note, r.Status, r.CommentId));
    }

    [Fact, Trait("MaCa", "UT-UC11-4.299-KT2")]
    public async Task TaoBaoCao_KT2()
    {
        var p = Bai(); await Luu();
        await GoiRoiHuy(() => Lay<PostService>().Report(p.Id, null, "LuaDao", null));
        Assert.Equal(0, await Db.Set<BaoCaoBaiViet>().CountAsync(x => x.PostId == p.Id));
    }

    // ---- 4.300 layTheoTrangThai → PostService.ReportQueue
    async Task<List<long>> HangCho(string tt) { DangNhap(Admin); return (await Lay<PostService>().ReportQueue(tt)).Select(x => x.Id).ToList(); }

    [Fact, Trait("MaCa", "UT-UC11-4.300-KT1")]
    public async Task LayTheoTrangThai_KT1()
    {
        var p = Bai(); var a = BaoCao(p, Khach, luc: DateTime.UtcNow.AddMinutes(-20)); await Db.SaveChangesAsync(); var b = BaoCao(p, D.TaiKhoan()); await Luu();
        var kq = (await HangCho("Open")).Where(x => x == a.Id || x == b.Id).ToList();
        Assert.Equal(new[] { b.Id, a.Id }, kq); // mới gửi trước
    }

    [Fact, Trait("MaCa", "UT-UC11-4.300-KT2")]
    public async Task LayTheoTrangThai_KT2()
    {
        var p = Bai(); var doiChung = BaoCao(p, Khach); var daXuLy = BaoCao(p, D.TaiKhoan(), "Done"); await Luu();
        var kq = await HangCho("Open");
        Assert.Contains(doiChung.Id, kq); Assert.DoesNotContain(daXuLy.Id, kq);
    }

    [Fact, Trait("MaCa", "UT-UC11-4.300-KT3")]
    public async Task LayTheoTrangThai_KT3()
    {
        await Db.Set<BaoCaoBaiViet>().Where(r => r.Status == "Open").ExecuteUpdateAsync(u => u.SetProperty(r => r.Status, "Done"));
        Assert.Empty(await HangCho("Open"));
    }

    // ---- 4.304 capNhatKetQua → PostService.HandleReport
    [Fact, Trait("MaCa", "UT-UC11-4.304-KT1")]
    public async Task CapNhatKetQua_KT1()
    {
        var p = Bai(); var r = BaoCao(p, Khach); await Luu(); DangNhap(Admin);
        await Lay<PostService>().HandleReport(r.Id, true);
        var sau = await Db.Set<BaoCaoBaiViet>().AsNoTracking().SingleAsync(x => x.Id == r.Id);
        Assert.Equal("Hidden", sau.Status); Assert.NotNull(sau.HandledAt);
        Assert.NotNull((await Db.Set<BaiViet>().AsNoTracking().SingleAsync(x => x.Id == p.Id)).DeletedAt);
    }

    [Fact, Trait("MaCa", "UT-UC11-4.304-KT2")]
    public async Task CapNhatKetQua_KT2()
    {
        var p = Bai(); var r = BaoCao(p, Khach, "Done"); await Luu(); DangNhap(Admin);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<PostService>().HandleReport(r.Id, true));
        Assert.Equal(409, e.Status);
        Assert.Null((await Db.Set<BaiViet>().AsNoTracking().SingleAsync(x => x.Id == p.Id)).DeletedAt);
    }

    // ---- 4.309 capNhatTrangThai → ChatService.CloseReport
    async Task<BaoCaoChat> BaoCaoChat(string tt)
    {
        var (c, m) = await HoiThoai(Khach, TacGia);
        var r = new BaoCaoChat { ReporterId = Khach.MaTaiKhoan, TargetId = TacGia.MaTaiKhoan, ConversationId = c.Id, MessageId = m.Id, Reason = "QuayRoi", Status = tt, CreatedAt = DateTime.UtcNow, HandledAt = tt == "Open" ? null : new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        Db.Add(r); await Luu(); DangNhap(Admin);
        return r;
    }

    [Fact, Trait("MaCa", "UT-UC11-4.309-KT1")]
    public async Task CapNhatTrangThai_KT1()
    {
        var r = await BaoCaoChat("Open");
        await Lay<ChatService>().CloseReport(r.Id);
        var sau = await Db.Set<BaoCaoChat>().AsNoTracking().SingleAsync(x => x.Id == r.Id);
        Assert.Equal("Done", sau.Status); Assert.NotNull(sau.HandledAt);
    }

    [Fact, Trait("MaCa", "UT-UC11-4.309-KT2")]
    public async Task CapNhatTrangThai_KT2()
    {
        var r = await BaoCaoChat("Done");
        try { await Lay<ChatService>().CloseReport(r.Id); } catch (BusinessException) { }
        Db.ChangeTracker.Clear();
        var sau = await Db.Set<BaoCaoChat>().AsNoTracking().SingleAsync(x => x.Id == r.Id);
        Assert.Equal(("Done", (DateTime?)new DateTime(2026, 1, 1)), (sau.Status, sau.HandledAt));
    }

    // ---- 4.294 timTheoLuotGui (M5)
    [Fact, Trait("MaCa", "UT-UC11-4.294-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        var p = Bai(); var r = BaoCao(p, Khach); r.MaLuotGui = g; await Luu(); var ma = r.Id;
        var dem = await Db.Set<BaoCaoBaiViet>().CountAsync();
        Assert.Equal(ma, (await Lay<PostService>().TimLuotGuiAsync(g))!.Id);
        await Lay<PostService>().Report(p.Id, null, "Spam", null, g);
        Assert.Equal(dem, await Db.Set<BaoCaoBaiViet>().CountAsync()); // không tạo bản ghi mới
    }

    [Fact, Trait("MaCa", "UT-UC11-4.294-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        var p = Bai(); var r = BaoCao(p, Khach); r.MaLuotGui = g; await Luu(); var ma = r.Id;
        await DangNhapNguoiKhac();
        Assert.Null(await Lay<PostService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC11-4.294-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<PostService>().TimLuotGuiAsync(Guid.NewGuid()));

    async Task DangNhapNguoiKhac() { var b = D.TaiKhoan(); await Luu(); DangNhap(b); }
}

/// <summary>TinNhan – bảng 4.297 (ChatService.Report), 4.303 (ẩn tin nhắn bị báo cáo).</summary>
public sealed class TinNhanTests(MoiTruongKiemThu mt) : CaUC11(mt)
{
    [Fact, Trait("MaCa", "UT-UC11-4.297-KT1")]
    public async Task KiemTraThuocCuoc_KT1()
    {
        var (c, m) = await HoiThoai(Khach, TacGia);
        await Lay<ChatService>().Report(c.Id, new ChatReportInput { Reason = "QuayRoi", MessageId = m.Id });
        Assert.Equal(1, await Db.Set<BaoCaoChat>().CountAsync(r => r.MessageId == m.Id));
    }

    [Fact, Trait("MaCa", "UT-UC11-4.297-KT2")]
    public async Task KiemTraThuocCuoc_KT2()
    {
        var (c, _) = await HoiThoai(Khach, TacGia); var (_, mKhac) = await HoiThoai(D.TaiKhoan(), D.TaiKhoan());
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ChatService>().Report(c.Id, new ChatReportInput { Reason = "QuayRoi", MessageId = mKhac.Id }));
        Assert.Equal(404, e.Status);
        Assert.Equal(0, await Db.Set<BaoCaoChat>().CountAsync(r => r.MessageId == mKhac.Id));
    }

    // ---- 4.303 anNoiDung: quản trị viên xử lý báo cáo tin nhắn 1-1 thì tin bị ẩn
    async Task<(BaoCaoChat R, TinNhanChat M)> TinBiBaoCao()
    {
        var (c, m) = await HoiThoai(Khach, TacGia);
        var r = new BaoCaoChat { ReporterId = Khach.MaTaiKhoan, TargetId = TacGia.MaTaiKhoan, ConversationId = c.Id, MessageId = m.Id, Reason = "QuayRoi", Status = "Open", CreatedAt = DateTime.UtcNow };
        Db.Add(r); await Luu(); DangNhap(Admin);
        return (r, m);
    }

    [Fact, Trait("MaCa", "UT-UC11-4.303-KT1")]
    public async Task AnNoiDung_KT1()
    {
        var (r, m) = await TinBiBaoCao();
        await Lay<ChatService>().CloseReport(r.Id);
        Assert.NotNull((await Db.Set<TinNhanChat>().AsNoTracking().SingleAsync(x => x.Id == m.Id)).DeletedAt);
    }

    [Fact, Trait("MaCa", "UT-UC11-4.303-KT2")]
    public async Task AnNoiDung_KT2()
    {
        var (r, m) = await TinBiBaoCao();
        await GoiRoiHuy(() => Lay<ChatService>().CloseReport(r.Id));
        var sau = await Db.Set<TinNhanChat>().AsNoTracking().SingleAsync(x => x.Id == m.Id);
        Assert.Equal((m.Body, (DateTime?)null), (sau.Body, sau.DeletedAt));
    }
}

/// <summary>NhatKyAnToan.ghi – bảng 4.305 → NhatKyService.Ghi.</summary>
public sealed class NhatKyAnToanTests(MoiTruongKiemThu mt) : CaUC11(mt)
{
    Task<int> Dem() => Db.NhatKyThaoTac.CountAsync(x => x.LoaiSuKien == "KiemThuDonVi" && x.MaDoiTuong == Khach.MaTaiKhoan);

    [Fact, Trait("MaCa", "UT-UC11-4.305-KT1")]
    public async Task Ghi_KT1()
    {
        DangNhap(Admin);
        Lay<INhatKyService>().Ghi("KiemThuDonVi", "TaiKhoan", Khach.MaTaiKhoan, "HoatDong", "DaNgung", "Vi phạm điều khoản");
        await Luu();
        var n = Assert.Single(await Db.NhatKyThaoTac.AsNoTracking().Where(x => x.LoaiSuKien == "KiemThuDonVi" && x.MaDoiTuong == Khach.MaTaiKhoan).ToListAsync());
        Assert.Equal(((long?)Admin.MaTaiKhoan, "TaiKhoan", "HoatDong", "DaNgung", "Vi phạm điều khoản"), (n.MaTaiKhoan, n.DoiTuong, n.TrangThaiTruoc, n.TrangThaiSau, n.LyDo));
    }

    [Fact, Trait("MaCa", "UT-UC11-4.305-KT2")]
    public async Task Ghi_KT2()
    {
        DangNhap(Admin);
        await GoiRoiHuy(async () => Lay<INhatKyService>().Ghi("KiemThuDonVi", "TaiKhoan", Khach.MaTaiKhoan, "HoatDong", "DaNgung", "Vi phạm"));
        Assert.Equal(0, await Dem());
    }
}

/// <summary>TaiKhoan.capNhatTrangThai – bảng 4.307; PhienDangNhap.huyTheoTaiKhoan – bảng 4.308 → TravelerAdminService.SetActive.</summary>
public sealed class TaiKhoanTests(MoiTruongKiemThu mt) : CaUC11(mt)
{
    Task<TaiKhoan> Doc(long id) => Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.MaTaiKhoan == id);

    [Fact, Trait("MaCa", "UT-UC11-4.307-KT1")]
    public async Task CapNhatTrangThai_KT1()
    {
        DangNhap(Admin);
        await Lay<TravelerAdminService>().SetActive(TacGia.MaTaiKhoan, false, "Đăng nội dung lừa đảo");
        var a = await Doc(TacGia.MaTaiKhoan);
        Assert.Equal(TrangThaiTaiKhoan.DaNgung, a.TrangThai); Assert.NotNull(a.ThoiDiemNgung);
        Assert.Equal(TrangThaiTaiKhoan.HoatDong, (await Doc(Khach.MaTaiKhoan)).TrangThai);
    }

    [Fact, Trait("MaCa", "UT-UC11-4.307-KT2")]
    public async Task CapNhatTrangThai_KT2()
    {
        DangNhap(Admin);
        await GoiRoiHuy(() => Lay<TravelerAdminService>().SetActive(TacGia.MaTaiKhoan, false, "Đăng nội dung lừa đảo"));
        var a = await Doc(TacGia.MaTaiKhoan);
        Assert.Equal((TrangThaiTaiKhoan.HoatDong, (DateTime?)null, TacGia.DauPhien), (a.TrangThai, a.ThoiDiemNgung, a.DauPhien));
    }
}

public sealed class PhienDangNhapTests(MoiTruongKiemThu mt) : CaUC11(mt)
{
    Task<TaiKhoan> Doc(long id) => Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.MaTaiKhoan == id);

    [Fact, Trait("MaCa", "UT-UC11-4.308-KT1")]
    public async Task HuyTheoTaiKhoan_KT1()
    {
        var truoc = (await Doc(TacGia.MaTaiKhoan)).DauPhien; DangNhap(Admin);
        await Lay<TravelerAdminService>().SetActive(TacGia.MaTaiKhoan, false, "Đăng nội dung lừa đảo");
        Assert.NotEqual(truoc, (await Doc(TacGia.MaTaiKhoan)).DauPhien); // mọi phiên cũ (claim “stamp”) hết hiệu lực
    }

    [Fact, Trait("MaCa", "UT-UC11-4.308-KT2")]
    public async Task HuyTheoTaiKhoan_KT2()
    {
        var truoc = (await Doc(TacGia.MaTaiKhoan)).DauPhien; DangNhap(Admin);
        await GoiRoiHuy(() => Lay<TravelerAdminService>().SetActive(TacGia.MaTaiKhoan, false, "Đăng nội dung lừa đảo"));
        Assert.Equal(truoc, (await Doc(TacGia.MaTaiKhoan)).DauPhien);
    }
}

/// <summary>Nội dung đồng hành bị báo cáo: dựng bài nhu cầu và đề nghị kết nối.</summary>
public abstract class CaUC11DongHanh(MoiTruongKiemThu mt) : CaUC11(mt)
{
    protected NhuCauDongHanh NhuCau(TaiKhoan chu)
    {
        Db.SaveChanges();
        var bd = DateOnly.FromDateTime(DateTime.Today).AddDays(20);
        var n = new NhuCauDongHanh { MaTaiKhoan = chu.MaTaiKhoan, NoiDung = "Tìm bạn đi cùng " + D.Dau, DiemDen = "Điểm " + D.Dau, NgayBatDau = bd, NgayKetThuc = bd.AddDays(2), PhamViChiaSe = PhamViChiaSe.CongKhai, TrangThaiCongBo = TrangThaiNhuCau.DangCongBo, ThoiDiemDang = DateTime.UtcNow };
        Db.Add(n);
        return n;
    }
    protected DeNghiKetNoiDongHanh DeNghi(NhuCauDongHanh n, TaiKhoan nguoiGui)
    {
        Db.SaveChanges();
        var d = new DeNghiKetNoiDongHanh { MaNhuCau = n.MaNhuCau, MaNguoiGui = nguoiGui.MaTaiKhoan, LoiGioiThieu = "Chào bạn " + D.Dau, TrangThai = TrangThaiDeNghiKetNoi.ChoPhanHoi, ThoiDiemGui = DateTime.UtcNow };
        Db.Add(d);
        return d;
    }
    protected const string LyDo = "Nội dung quảng cáo, vi phạm quy định cộng đồng";
    protected Task<DeNghiKetNoiDongHanh> DocDn(long id) => Db.DeNghiKetNoiDongHanh.AsNoTracking().SingleAsync(x => x.MaDeNghi == id);
    protected Task<NhuCauDongHanh> DocNc(long id) => Db.NhuCauDongHanh.AsNoTracking().SingleAsync(x => x.MaNhuCau == id);
    protected static string AnhChup(DeNghiKetNoiDongHanh d) => $"{d.MaNhuCau}|{d.MaNguoiGui}|{d.LoiGioiThieu}|{d.TrangThai}|{d.ThoiDiemPhanHoi}";
    protected static string AnhChup(NhuCauDongHanh n) => $"{n.MaTaiKhoan}|{n.NoiDung}|{n.DiemDen}|{n.NgayBatDau}|{n.NgayKetThuc}|{n.PhamViChiaSe}|{n.TrangThaiCongBo}";
}

/// <summary>DeNghiKetNoiDongHanh – bảng 4.296 kiemTraConHienThi, 4.302 anNoiDung → KetNoiDongHanhService.</summary>
public sealed class DeNghiKetNoiDongHanhTests(MoiTruongKiemThu mt) : CaUC11DongHanh(mt)
{
    [Fact, Trait("MaCa", "UT-UC11-4.296-KT1")]
    public async Task KiemTraConHienThi_KT1()
    {
        var d = DeNghi(NhuCau(TacGia), Khach); await Luu(); var truoc = AnhChup(await DocDn(d.MaDeNghi));
        Assert.True(await Lay<IKetNoiDongHanhService>().KiemTraConHienThiAsync(d.MaDeNghi));
        Assert.Equal(truoc, AnhChup(await DocDn(d.MaDeNghi)));
    }

    [Fact, Trait("MaCa", "UT-UC11-4.296-KT2")]
    public async Task KiemTraConHienThi_KT2()
    {
        var d = DeNghi(NhuCau(TacGia), Khach); d.TrangThaiHienThi = "DaAn"; await Luu(); var truoc = AnhChup(await DocDn(d.MaDeNghi));
        Assert.False(await Lay<IKetNoiDongHanhService>().KiemTraConHienThiAsync(d.MaDeNghi));
        Assert.Equal(truoc, AnhChup(await DocDn(d.MaDeNghi)));
        DangNhap(Admin); // hàm điều phối báo UC11-E1 khi nội dung đã ẩn
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IKetNoiDongHanhService>().AnNoiDungAsync(d.MaDeNghi, LyDo));
        Assert.Equal(409, e.Status);
    }

    [Fact, Trait("MaCa", "UT-UC11-4.302-KT1")]
    public async Task AnNoiDung_KT1()
    {
        var d = DeNghi(NhuCau(TacGia), Khach); await Luu(); var truoc = AnhChup(await DocDn(d.MaDeNghi)); DangNhap(Admin);
        await Lay<IKetNoiDongHanhService>().AnNoiDungAsync(d.MaDeNghi, LyDo);
        var sau = await DocDn(d.MaDeNghi);
        Assert.Equal("DaAn", sau.TrangThaiHienThi);
        Assert.Equal(truoc, AnhChup(sau));
    }

    [Fact, Trait("MaCa", "UT-UC11-4.302-KT2")]
    public async Task AnNoiDung_KT2()
    {
        var d = DeNghi(NhuCau(TacGia), Khach); await Luu(); var truoc = AnhChup(await DocDn(d.MaDeNghi)); DangNhap(Admin);
        await GoiRoiHuy(() => Lay<IKetNoiDongHanhService>().AnNoiDungAsync(d.MaDeNghi, LyDo));
        var sau = await DocDn(d.MaDeNghi);
        Assert.Equal(("HienThi", truoc), (sau.TrangThaiHienThi, AnhChup(sau)));
    }
}

/// <summary>NhuCauDongHanh.anNoiDung – bảng 4.301 → CongBoNhuCauService.AnNoiDungAsync.</summary>
public sealed class NhuCauDongHanhTests(MoiTruongKiemThu mt) : CaUC11DongHanh(mt)
{
    [Fact, Trait("MaCa", "UT-UC11-4.301-KT1")]
    public async Task AnNoiDung_KT1()
    {
        var n = NhuCau(TacGia); await Luu(); var truoc = AnhChup(await DocNc(n.MaNhuCau)); DangNhap(Admin);
        await Lay<ICongBoNhuCauService>().AnNoiDungAsync(n.MaNhuCau, LyDo);
        var sau = await DocNc(n.MaNhuCau);
        Assert.Equal("DaAn", sau.TrangThaiHienThi);
        Assert.Equal(truoc, AnhChup(sau));
        DangNhap(Khach); // bài đã ẩn không còn hiện với người khác
        Assert.False(await Lay<ICongBoNhuCauService>().NguoiXemThayDuoc().AnyAsync(x => x.MaNhuCau == n.MaNhuCau));
    }

    [Fact, Trait("MaCa", "UT-UC11-4.301-KT2")]
    public async Task AnNoiDung_KT2()
    {
        var n = NhuCau(TacGia); await Luu(); var truoc = AnhChup(await DocNc(n.MaNhuCau)); DangNhap(Admin);
        await GoiRoiHuy(() => Lay<ICongBoNhuCauService>().AnNoiDungAsync(n.MaNhuCau, LyDo));
        var sau = await DocNc(n.MaNhuCau);
        Assert.Equal(("HienThi", truoc), (sau.TrangThaiHienThi, AnhChup(sau)));
    }
}
