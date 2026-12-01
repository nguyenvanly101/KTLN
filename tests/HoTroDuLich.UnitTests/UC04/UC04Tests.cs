using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC04;

/// <summary>UC04 – báo sai thông tin cơ sở (BaoSaiCoSo) và thông tin tra cứu chung (DiscoveryReport).</summary>
public abstract class CaUC04(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!, TkNcc = null!, Admin = null!;
    protected NhaCungCapDichVu Ncc = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); TkNcc = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); Admin = D.TaiKhoan(VaiTro.QUAN_TRI_VIEN); Ncc = D.NhaCungCap(taiKhoan: TkNcc);
        await Luu(); DangNhap(Khach);
    }
    protected BaoSaiCoSo BaoSai(CoSoDichVu cs, TaiKhoan nguoi, string truong = "Gio", string tt = "Open", DateTime? luc = null)
    {
        Db.SaveChanges();
        var r = new BaoSaiCoSo { BranchId = cs.Id, ReporterId = nguoi.MaTaiKhoan, Field = truong, Detail = "Giờ mở cửa đã đổi " + D.Dau, Status = tt, CreatedAt = luc ?? DateTime.UtcNow, ResolvedAt = tt == "Open" ? null : DateTime.UtcNow };
        Db.Add(r);
        return r;
    }
    protected DiscoveryReport PhanAnh(DiscoveryEntry e, TaiKhoan nguoi, string tt = "Pending", DateTime? luc = null, Guid? luot = null)
    {
        Db.SaveChanges();
        var r = new DiscoveryReport { EntryId = e.Id, OwnerId = nguoi.MaTaiKhoan, Category = "Hours", Body = "Giờ mở cửa sai " + D.Dau, Status = tt, SubmissionId = luot ?? Guid.NewGuid(), CreatedAt = luc ?? DateTime.UtcNow, UpdatedAt = DateTime.UtcNow, Response = tt == "Pending" ? null : "Đã tiếp nhận", HandledBy = tt == "Pending" ? null : Admin.MaTaiKhoan };
        Db.Add(r);
        return r;
    }
}

/// <summary>BaoSaiService – hàm thuần (bảng 4.196, 4.197, 4.212).</summary>
public sealed class BaoSaiServiceTests(MoiTruongKiemThu mt) : CaUC04(mt)
{
    // ---- 4.196 layDanhSachMuc → QaService.WrongFields (hằng)
    [Fact, Trait("MaCa", "UT-UC04-4.196-KT1")]
    public void LayDanhSachMuc_KT1()
    {
        Assert.NotEmpty(QaService.WrongFields);
        Assert.Contains(QaService.WrongFields, f => f.Key == "Gio"); Assert.Contains(QaService.WrongFields, f => f.Key == "Gia"); Assert.Contains(QaService.WrongFields, f => f.Key == "DiaChi");
        Assert.Equal(QaService.WrongFields.Length, QaService.WrongFields.Select(f => f.Key).Distinct().Count());
    }

    [Fact, Trait("MaCa", "UT-UC04-4.196-KT2")]
    public async Task LayDanhSachMuc_KT2()
    {
        Assert.Empty(QaService.WrongFields.Where(f => f.Key == "KhongCoTrongDanhMuc"));
        var cs = D.CoSo(Ncc); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().Report(cs.Id, "KhongCoTrongDanhMuc", "Mô tả đủ dài"));
        Assert.Equal(422, e.Status);
    }

    // ---- 4.197 kiemTraMoTa → QaService.Report (mô tả)
    async Task<bool> BaoVoiMoTa(string moTa)
    {
        var cs = D.CoSo(Ncc); await Luu();
        try { await Lay<QaService>().Report(cs.Id, "Gio", moTa); return true; }
        catch (BusinessException e) when (e.Status == 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC04-4.197-KT1")] public async Task KiemTraMoTa_KT1() => Assert.True(await BaoVoiMoTa("  Quán đã đổi giờ mở cửa sang 8:00  "));
    [Fact, Trait("MaCa", "UT-UC04-4.197-KT2")] public async Task KiemTraMoTa_KT2() => Assert.False(await BaoVoiMoTa("    "));

    [Fact, Trait("MaCa", "UT-UC04-4.197-KT3")]
    public async Task KiemTraMoTa_KT3()
    {
        Assert.True(await BaoVoiMoTa("a"), "1 ký tự phải hợp lệ");
        Assert.True(await BaoVoiMoTa(new string('a', 2000)), "2000 ký tự phải hợp lệ");
        Assert.False(await BaoVoiMoTa(""), "0 ký tự phải bị từ chối");
        Assert.False(await BaoVoiMoTa(new string('a', 2001)), "2001 ký tự phải bị từ chối");
    }

    // ---- 4.212 kiemTraPhanHoi → DiscoveryService.HandleReport (Text)
    async Task<bool> PhanHoiVoi(string text)
    {
        var r = PhanAnh(D.MucTraCuu(), Khach); await Luu(); DangNhap(Admin);
        var rv = NghiepVuService.Token((await Db.Set<DiscoveryReport>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).RowVersion);
        try { await Lay<DiscoveryService>().HandleReport(new DiscoveryCommand { Id = r.Id, Version = rv, Decision = "Checking", Text = text }); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC04-4.212-KT1")] public async Task KiemTraPhanHoi_KT1() => Assert.True(await PhanHoiVoi("Đã tiếp nhận, sẽ kiểm tra trong tuần"));
    [Fact, Trait("MaCa", "UT-UC04-4.212-KT2")] public async Task KiemTraPhanHoi_KT2() => Assert.False(await PhanHoiVoi("   "));

    [Fact, Trait("MaCa", "UT-UC04-4.212-KT3")]
    public async Task KiemTraPhanHoi_KT3()
    {
        Assert.True(await PhanHoiVoi("a"), "1 ký tự phải hợp lệ");
        Assert.True(await PhanHoiVoi(new string('a', 2000)), "2000 ký tự phải hợp lệ");
        Assert.False(await PhanHoiVoi(""), "0 ký tự phải bị từ chối");
        Assert.False(await PhanHoiVoi(new string('a', 2001)), "2001 ký tự phải bị từ chối");
    }
}

/// <summary>BaoSaiCoSo – bảng 4.199, 4.201, 4.202, 4.206, 4.209.</summary>
public sealed class BaoSaiCoSoTests(MoiTruongKiemThu mt) : CaUC04(mt)
{
    static readonly DateOnly Nay = new(2027, 6, 15);
    DateTime BayGio => Lay<IDongHo>().BayGioUtc;

    // ---- 4.199 demGuiGanDay → QaService.Report (CountAsync 1 giờ < 10)
    async Task<bool> GuiSauKhiCo(int trongCuaSo, int ngoaiCuaSo = 0)
    {
        HomNay(Nay); var cs = D.CoSo(Ncc); var khac = D.CoSo(Ncc);
        for (var n = 0; n < trongCuaSo; n++) BaoSai(khac, Khach, "Gia", "Fixed", BayGio.AddMinutes(-30));
        for (var n = 0; n < ngoaiCuaSo; n++) BaoSai(khac, Khach, "Gia", "Fixed", BayGio.AddHours(-1).AddSeconds(-1));
        await Luu();
        try { await Lay<QaService>().Report(cs.Id, "Gio", "Giờ mở cửa đã thay đổi"); return true; }
        catch (BusinessException e) when (e.Status == 429) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC04-4.199-KT1")] public async Task DemGuiGanDay_KT1() => Assert.True(await GuiSauKhiCo(9));
    [Fact, Trait("MaCa", "UT-UC04-4.199-KT2")] public async Task DemGuiGanDay_KT2() => Assert.False(await GuiSauKhiCo(10));
    [Fact, Trait("MaCa", "UT-UC04-4.199-KT3")] public async Task DemGuiGanDay_KT3() => Assert.True(await GuiSauKhiCo(1, ngoaiCuaSo: 9));

    // ---- 4.201 kiemTraTrung → QaService.Report (AnyAsync Status = Open)
    [Fact, Trait("MaCa", "UT-UC04-4.201-KT1")]
    public async Task KiemTraTrung_KT1()
    {
        var cs = D.CoSo(Ncc); BaoSai(cs, Khach, "Gio", "Fixed"); BaoSai(cs, D.TaiKhoan(), "Gio"); BaoSai(cs, Khach, "Gia"); await Luu();
        Assert.Null(await Record.ExceptionAsync(() => Lay<QaService>().Report(cs.Id, "Gio", "Giờ mở cửa đã thay đổi")));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.201-KT2")]
    public async Task KiemTraTrung_KT2()
    {
        var cs = D.CoSo(Ncc); BaoSai(cs, Khach, "Gio"); await Luu();
        var dem = await Db.Set<BaoSaiCoSo>().CountAsync(x => x.BranchId == cs.Id);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().Report(cs.Id, "Gio", "Giờ mở cửa đã thay đổi"));
        Assert.Equal(409, e.Status);
        Assert.Equal(dem, await Db.Set<BaoSaiCoSo>().CountAsync(x => x.BranchId == cs.Id));
    }

    // ---- 4.202 taoBaoSai → QaService.Report (db.Add)
    [Fact, Trait("MaCa", "UT-UC04-4.202-KT1")]
    public async Task TaoBaoSai_KT1()
    {
        var cs = D.CoSo(Ncc); await Luu();
        await Lay<QaService>().Report(cs.Id, "Gia", "  Giá đã tăng lên 600.000  ");
        var r = Assert.Single(await Db.Set<BaoSaiCoSo>().AsNoTracking().Where(x => x.BranchId == cs.Id).ToListAsync());
        Assert.Equal((Khach.MaTaiKhoan, "Gia", "Giá đã tăng lên 600.000", "Open"), (r.ReporterId, r.Field, r.Detail, r.Status));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.202-KT2")]
    public async Task TaoBaoSai_KT2()
    {
        var cs = D.CoSo(Ncc); await Luu();
        await GoiRoiHuy(() => Lay<QaService>().Report(cs.Id, "Gia", "Giá đã tăng lên 600.000"));
        Assert.Equal(0, await Db.Set<BaoSaiCoSo>().CountAsync(x => x.BranchId == cs.Id));
    }

    // ---- 4.206 layChiTiet → QaService.WrongInfoPage
    [Fact, Trait("MaCa", "UT-UC04-4.206-KT1")]
    public async Task LayChiTiet_KT1()
    {
        var cs = D.CoSo(Ncc); var r = BaoSai(cs, Khach, "Gia"); BaoSai(D.CoSo(Ncc), Khach); await Luu(); DangNhap(TkNcc);
        var (_, ds) = await Lay<QaService>().WrongInfoPage(cs.Id);
        var x = Assert.Single(ds);
        Assert.Equal((r.Id, "Gia", r.Detail, cs.Id), (x.Report.Id, x.Report.Field, x.Report.Detail, x.Report.BranchId));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.206-KT2")]
    public async Task LayChiTiet_KT2()
    {
        var csKhac = D.CoSo(D.NhaCungCap()); BaoSai(csKhac, Khach); await Luu(); DangNhap(TkNcc);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().WrongInfoPage(csKhac.Id));
        Assert.Equal(404, e.Status);
    }

    [Fact, Trait("MaCa", "UT-UC04-4.206-KT3")]
    public async Task LayChiTiet_KT3()
    {
        var cs = D.CoSo(Ncc); await Luu(); DangNhap(TkNcc);
        Assert.Empty((await Lay<QaService>().WrongInfoPage(cs.Id)).Items);
    }

    // ---- 4.209 capNhatKetQua → QaService.ResolveWrong
    [Fact, Trait("MaCa", "UT-UC04-4.209-KT1")]
    public async Task CapNhatKetQua_KT1()
    {
        var cs = D.CoSo(Ncc); var r = BaoSai(cs, Khach); await Luu(); DangNhap(TkNcc);
        await Lay<QaService>().ResolveWrong(cs.Id, r.Id, true, "Đã cập nhật giờ mở cửa");
        var sau = await Db.Set<BaoSaiCoSo>().AsNoTracking().SingleAsync(x => x.Id == r.Id);
        Assert.Equal(("Fixed", "Đã cập nhật giờ mở cửa"), (sau.Status, sau.ResponseNote));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.209-KT2")]
    public async Task CapNhatKetQua_KT2()
    {
        var cs = D.CoSo(Ncc); var r = BaoSai(cs, Khach, tt: "Rejected"); await Luu(); DangNhap(TkNcc);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().ResolveWrong(cs.Id, r.Id, true, "Sửa"));
        Assert.Equal(409, e.Status);
        Assert.Equal("Rejected", (await Db.Set<BaoSaiCoSo>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).Status);
    }

    // ---- 4.198 timTheoLuotGui (M5)
    [Fact, Trait("MaCa", "UT-UC04-4.198-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        var cs = D.CoSo(Ncc); var r = BaoSai(cs, Khach); r.MaLuotGui = g; await Luu(); var ma = r.Id;
        var dem = await Db.Set<BaoSaiCoSo>().CountAsync();
        Assert.Equal(ma, (await Lay<QaService>().TimLuotGuiAsync(g))!.Id);
        await Lay<QaService>().Report(cs.Id, "Gia", "Giá đã thay đổi", g); // bấm gửi lại cùng lượt
        Assert.Equal(dem, await Db.Set<BaoSaiCoSo>().CountAsync()); // không tạo bản ghi mới
    }

    [Fact, Trait("MaCa", "UT-UC04-4.198-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        var cs = D.CoSo(Ncc); var r = BaoSai(cs, Khach); r.MaLuotGui = g; await Luu(); var ma = r.Id;
        await DangNhapNguoiKhac();
        Assert.Null(await Lay<QaService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.198-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<QaService>().TimLuotGuiAsync(Guid.NewGuid()));

    async Task DangNhapNguoiKhac() { var b = D.TaiKhoan(); await Luu(); DangNhap(b); }
}

/// <summary>CoSoDichVu – bảng 4.200, 4.207, 4.208.</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaUC04(mt)
{
    // ---- 4.200 kiemTraDangCongBo → QaService.Report (Status = Approved, PublishedVersion != null)
    [Fact, Trait("MaCa", "UT-UC04-4.200-KT1")]
    public async Task KiemTraDangCongBo_KT1()
    {
        var cs = D.CoSo(Ncc); await Luu();
        Assert.Null(await Record.ExceptionAsync(() => Lay<QaService>().Report(cs.Id, "Gio", "Giờ mở cửa đã thay đổi")));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.200-KT2")]
    public async Task KiemTraDangCongBo_KT2()
    {
        var cs = D.CoSo(Ncc, trangThai: "Pending", phienBan: null); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().Report(cs.Id, "Gio", "Giờ mở cửa đã thay đổi"));
        Assert.Equal(404, e.Status);
    }

    // ---- 4.207 layThongTinHienTai → BranchService.EditPage
    [Fact, Trait("MaCa", "UT-UC04-4.207-KT1")]
    public async Task LayThongTinHienTai_KT1()
    {
        var cs = D.CoSo(Ncc); D.CoSo(Ncc); await Db.SaveChangesAsync(); cs.Hours = "07:00 – 21:00"; await Luu(); DangNhap(TkNcc);
        var kq = await Lay<BranchService>().EditPage(cs.Id);
        Assert.Equal((cs.Id, cs.Name, "07:00 – 21:00"), (kq.Current!.Id, kq.Input.Name, kq.Input.Hours));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.207-KT2")]
    public async Task LayThongTinHienTai_KT2()
    {
        var csKhac = D.CoSo(D.NhaCungCap()); await Luu(); DangNhap(TkNcc);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<BranchService>().EditPage(csKhac.Id));
        Assert.Equal(404, e.Status);
    }

    [Fact, Trait("MaCa", "UT-UC04-4.207-KT3")]
    public async Task LayThongTinHienTai_KT3()
    {
        DangNhap(TkNcc);
        var ma = (await Db.Set<CoSoDichVu>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        Assert.Null(await Record.ExceptionAsync(() => Lay<BranchService>().EditPage(ma)));
    }

    // ---- 4.208 capNhatThongTin → BranchService.Save (nhánh LightFields áp dụng ngay)
    async Task<(CoSoDichVu Cs, BranchInput I)> SuaGio()
    {
        var la = await Db.Set<DonViHanhChinh>().Where(u => u.Regime == "Cu" && u.Level == 3 && u.Status == "Active").Select(u => u.Id).FirstAsync(); // đi qua IX_DonViHanhChinh_Folded, không đọc cột Boundary; // xã/phường của hệ địa giới đang dùng (DiaGioi:HeGoc)
        var cs = D.CoSo(Ncc, viDo: 21.03m, kinhDo: 105.85m); await Db.SaveChangesAsync(); cs.DonViId = la; cs.Region = await Lay<DiaGioiService>().PathText(la); await Luu(); DangNhap(TkNcc);
        var i = (await Lay<BranchService>().EditPage(cs.Id)).Input;
        i.Hours = "06:30 – 22:00"; i.Operation = "Submit"; i.OwnershipRole = "Chủ cơ sở"; i.OwnershipEvidence = "Giấy phép kinh doanh"; i.ConfirmLocation = true;
        return (cs, i);
    }
    Task<CoSoDichVu> Doc(long id) => Db.Set<CoSoDichVu>().AsNoTracking().SingleAsync(x => x.Id == id);

    [Fact, Trait("MaCa", "UT-UC04-4.208-KT1")]
    public async Task CapNhatThongTin_KT1()
    {
        var (cs, i) = await SuaGio(); var truoc = await Doc(cs.Id);
        await Lay<BranchService>().Save(i);
        var sau = await Doc(cs.Id);
        Assert.True(i.AppliedNow);
        Assert.Equal(("06:30 – 22:00", "Approved", truoc.PublishedVersion), (sau.Hours, sau.Status, sau.PublishedVersion));
        Assert.NotEqual(truoc.RowVersion, sau.RowVersion);
    }

    [Fact, Trait("MaCa", "UT-UC04-4.208-KT2")]
    public async Task CapNhatThongTin_KT2()
    {
        var (cs, i) = await SuaGio();
        Db.Add(new BanCapNhatCoSo { BranchId = cs.Id, Number = 1, Status = "Pending", OwnershipEvidence = "x", SubmittedAt = DateTime.UtcNow, Name = cs.Name, Type = cs.Type, Region = cs.Region, Address = cs.Address, LocationSource = "Provider" });
        await Luu();
        var truoc = await Doc(cs.Id);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<BranchService>().Save(i));
        Assert.Equal(409, e.Status);
        Assert.Equal(truoc.Hours, (await Doc(cs.Id)).Hours);
    }

    [Fact, Trait("MaCa", "UT-UC04-4.208-KT3")]
    public async Task CapNhatThongTin_KT3()
    {
        var (cs, i) = await SuaGio();
        await Db.Set<CoSoDichVu>().Where(x => x.Id == cs.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.Phone, "0901234567")); // người khác vừa sửa → RowVersion n + 1
        Db.ChangeTracker.Clear(); // lượt gửi là một yêu cầu HTTP mới
        var truoc = await Doc(cs.Id);
        await Assert.ThrowsAsync<BusinessException>(() => Lay<BranchService>().Save(i));
        var sau = await Doc(cs.Id);
        Assert.Equal((truoc.Hours, NghiepVuService.Token(truoc.RowVersion)), (sau.Hours, NghiepVuService.Token(sau.RowVersion)));
    }
}

/// <summary>BaoSaiThongTinChung (DiscoveryReport) – bảng 4.203, 4.204, 4.205, 4.210, 4.214.</summary>
public sealed class BaoSaiThongTinChungTests(MoiTruongKiemThu mt) : CaUC04(mt)
{
    static readonly DateOnly Nay = new(2027, 6, 15);
    DiscoveryCommand Gui(long muc, Guid? luot = null) => new() { EntryId = muc, Decision = "Hours", Body = "Giờ mở cửa đã thay đổi", SubmissionId = luot ?? Guid.NewGuid() };
    Task<int> Dem(long owner) => Db.Set<DiscoveryReport>().CountAsync(x => x.OwnerId == owner);

    // ---- 4.203 timTheoLuotGui → DiscoveryService.Report (SubmissionId)
    [Fact, Trait("MaCa", "UT-UC04-4.203-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var muc = D.MucTraCuu(); var g = Guid.NewGuid(); var r = PhanAnh(muc, Khach, luot: g); await Luu();
        await Lay<DiscoveryService>().Report(Gui(muc.Id, g));
        Assert.Equal(new[] { r.Id }, await Db.Set<DiscoveryReport>().Where(x => x.OwnerId == Khach.MaTaiKhoan && x.SubmissionId == g).Select(x => x.Id).ToListAsync());
    }

    [Fact, Trait("MaCa", "UT-UC04-4.203-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var muc = D.MucTraCuu(); var g = Guid.NewGuid(); PhanAnh(muc, D.TaiKhoan(), luot: g); await Luu();
        await Lay<DiscoveryService>().Report(Gui(muc.Id, g)); // lượt của B không tính cho A → tạo mới
        Assert.Equal(1, await Db.Set<DiscoveryReport>().CountAsync(x => x.OwnerId == Khach.MaTaiKhoan && x.SubmissionId == g));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.203-KT3")]
    public async Task TimTheoLuotGui_KT3()
    {
        var muc = D.MucTraCuu(); var g = Guid.NewGuid(); await Luu();
        await Lay<DiscoveryService>().Report(Gui(muc.Id, g));
        Assert.Equal(1, await Db.Set<DiscoveryReport>().CountAsync(x => x.OwnerId == Khach.MaTaiKhoan && x.SubmissionId == g));
    }

    // ---- 4.204 demGuiGanDay → DiscoveryService.Report (10 phút < 5)
    async Task<bool> GuiSauKhiCo(int trongCuaSo, int ngoaiCuaSo = 0, TimeSpan? cuaSo = null)
    {
        HomNay(Nay); var bayGio = Lay<IDongHo>().BayGioUtc; var muc = D.MucTraCuu();
        for (var n = 0; n < trongCuaSo; n++) PhanAnh(muc, Khach, "Resolved", bayGio.AddMinutes(-5));
        for (var n = 0; n < ngoaiCuaSo; n++) PhanAnh(muc, Khach, "Resolved", bayGio - (cuaSo ?? TimeSpan.FromMinutes(10)) - TimeSpan.FromSeconds(1));
        await Luu();
        try { await Lay<DiscoveryService>().Report(Gui(muc.Id)); return true; }
        catch (BusinessException e) when (e.Status == 429) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC04-4.204-KT1")] public async Task DemGuiGanDay_KT1() => Assert.True(await GuiSauKhiCo(9));
    [Fact, Trait("MaCa", "UT-UC04-4.204-KT2")] public async Task DemGuiGanDay_KT2() => Assert.False(await GuiSauKhiCo(10));
    [Fact, Trait("MaCa", "UT-UC04-4.204-KT3")] public async Task DemGuiGanDay_KT3() => Assert.True(await GuiSauKhiCo(1, ngoaiCuaSo: 9));

    // ---- 4.205 taoBaoSai → DiscoveryService.Report (db.Add)
    [Fact, Trait("MaCa", "UT-UC04-4.205-KT1")]
    public async Task TaoBaoSai_KT1()
    {
        var muc = D.MucTraCuu(); await Luu(); var truoc = await Dem(Khach.MaTaiKhoan); var i = Gui(muc.Id); i.Source = "https://vi.wikipedia.org/wiki/Ho_Guom";
        await Lay<DiscoveryService>().Report(i);
        Assert.Equal(truoc + 1, await Dem(Khach.MaTaiKhoan));
        var r = await Db.Set<DiscoveryReport>().AsNoTracking().SingleAsync(x => x.SubmissionId == i.SubmissionId);
        Assert.Equal((muc.Id, "Hours", "Giờ mở cửa đã thay đổi", i.Source, "Pending"), (r.EntryId, r.Category, r.Body, r.EvidenceUrl, r.Status));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.205-KT2")]
    public async Task TaoBaoSai_KT2()
    {
        var muc = D.MucTraCuu(); await Luu(); var truoc = await Dem(Khach.MaTaiKhoan);
        await GoiRoiHuy(() => Lay<DiscoveryService>().Report(Gui(muc.Id)));
        Assert.Equal(truoc, await Dem(Khach.MaTaiKhoan));
    }

    // ---- 4.210 layChiTiet → DiscoveryService.Manage (tab phản ánh)
    [Fact, Trait("MaCa", "UT-UC04-4.210-KT1")]
    public async Task LayChiTiet_KT1()
    {
        var r = PhanAnh(D.MucTraCuu(), Khach); PhanAnh(D.MucTraCuu(), Khach); await Luu(); DangNhap(Admin);
        var x = Assert.Single((await Lay<DiscoveryService>().Manage("reports")).Reports, y => y.Id == r.Id);
        Assert.Equal(("Hours", r.Body, r.EntryId), (x.Category, x.Body, x.EntryId));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.210-KT2")]
    public async Task LayChiTiet_KT2()
    {
        var r = PhanAnh(D.MucTraCuu(), Khach); await Luu(); DangNhap(TkNcc); // không phải quản trị viên
        Assert.DoesNotContain((await Lay<DiscoveryService>().Manage("reports")).Reports, y => y.Id == r.Id);
    }

    [Fact, Trait("MaCa", "UT-UC04-4.210-KT3")]
    public async Task LayChiTiet_KT3()
    {
        DangNhap(Admin);
        var ma = (await Db.Set<DiscoveryReport>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        Assert.DoesNotContain((await Lay<DiscoveryService>().Manage("reports")).Reports, y => y.Id == ma);
    }

    // ---- 4.214 capNhatKetQua → DiscoveryService.HandleReport
    async Task<DiscoveryCommand> XuLy(DiscoveryReport r, string kq) => new() { Id = r.Id, Version = NghiepVuService.Token((await Db.Set<DiscoveryReport>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).RowVersion), Decision = kq, Text = "Đã tiếp nhận phản ánh" };

    [Fact, Trait("MaCa", "UT-UC04-4.214-KT1")]
    public async Task CapNhatKetQua_KT1()
    {
        var r = PhanAnh(D.MucTraCuu(), Khach); await Luu(); DangNhap(Admin);
        await Lay<DiscoveryService>().HandleReport(await XuLy(r, "Checking"));
        var sau = await Db.Set<DiscoveryReport>().AsNoTracking().SingleAsync(x => x.Id == r.Id);
        Assert.Equal(("Checking", "Đã tiếp nhận phản ánh", (long?)Admin.MaTaiKhoan), (sau.Status, sau.Response, sau.HandledBy));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.214-KT2")]
    public async Task CapNhatKetQua_KT2()
    {
        var r = PhanAnh(D.MucTraCuu(), Khach, "Resolved"); await Luu(); DangNhap(Admin);
        var e = await Assert.ThrowsAsync<BusinessException>(async () => await Lay<DiscoveryService>().HandleReport(await XuLy(r, "Checking")));
        Assert.Equal(409, e.Status);
        Assert.Equal(("Resolved", "Đã tiếp nhận"), ((await Db.Set<DiscoveryReport>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).Status, (await Db.Set<DiscoveryReport>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).Response));
    }
}

/// <summary>DiaDiemDuLich – bảng 4.211, 4.213 (sửa thông tin địa điểm qua mục tra cứu liên kết).</summary>
public sealed class DiaDiemDuLichTests(MoiTruongKiemThu mt) : CaUC04(mt)
{
    async Task<(DiaDiemDuLich Dd, DiscoveryEntry E)> MucCuaDiaDiem()
    {
        var dd = D.DiaDiem(moTa: "Mô tả hiện tại"); await Db.SaveChangesAsync();
        var e = D.MucTraCuu(); e.PlaceId = dd.MaDiaDiem; await Luu();
        return (dd, e);
    }

    // ---- 4.211 layThongTinHienTai → DiscoveryService.EditForm
    [Fact, Trait("MaCa", "UT-UC04-4.211-KT1")]
    public async Task LayThongTinHienTai_KT1()
    {
        var (dd, e) = await MucCuaDiaDiem(); D.DiaDiem(); await Luu(); DangNhap(Admin);
        var kq = await Lay<DiscoveryService>().EditForm(e.Id);
        Assert.Equal(("Place", dd.TenDiaDiem, dd.KhuVuc, "Mô tả hiện tại"), (kq.LinkedKind, kq.Title, kq.Region, kq.Summary));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.211-KT2")]
    public async Task LayThongTinHienTai_KT2()
    {
        var (_, e) = await MucCuaDiaDiem(); DangNhap(TkNcc); // NCC không sở hữu mục địa điểm
        var loi = await Assert.ThrowsAsync<BusinessException>(() => Lay<DiscoveryService>().EditForm(e.Id));
        Assert.Equal(403, loi.Status);
    }

    [Fact, Trait("MaCa", "UT-UC04-4.211-KT3")]
    public async Task LayThongTinHienTai_KT3()
    {
        DangNhap(Admin);
        var ma = (await Db.Set<DiscoveryEntry>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        Assert.Null(await Record.ExceptionAsync(() => Lay<DiscoveryService>().EditForm(ma)));
    }

    // ---- 4.213 capNhatThongTin → DiscoveryService.Save
    async Task<(DiaDiemDuLich Dd, DiscoveryEditInput I)> Sua()
    {
        var (dd, e) = await MucCuaDiaDiem(); DangNhap(Admin);
        var i = await Lay<DiscoveryService>().EditForm(e.Id);
        i.Title = "Tên mới " + D.Dau; i.Summary = "Mô tả mới sau báo sai"; i.Reason = "Sửa theo báo sai";
        return (dd, i);
    }
    Task<DiaDiemDuLich> Doc(long id) => Db.DiaDiemDuLich.AsNoTracking().SingleAsync(x => x.MaDiaDiem == id);

    [Fact, Trait("MaCa", "UT-UC04-4.213-KT1")]
    public async Task CapNhatThongTin_KT1()
    {
        var (dd, i) = await Sua();
        await Lay<DiscoveryService>().Save(i);
        var sau = await Doc(dd.MaDiaDiem);
        Assert.Equal(("Tên mới " + D.Dau, "Mô tả mới sau báo sai", dd.KhuVuc, dd.DiaChi), (sau.TenDiaDiem, sau.MoTa, sau.KhuVuc, sau.DiaChi));
    }

    [Fact, Trait("MaCa", "UT-UC04-4.213-KT2")]
    public async Task CapNhatThongTin_KT2()
    {
        var (dd, i) = await Sua(); var truoc = await Doc(dd.MaDiaDiem);
        await GoiRoiHuy(() => Lay<DiscoveryService>().Save(i));
        var sau = await Doc(dd.MaDiaDiem);
        Assert.Equal((truoc.TenDiaDiem, truoc.MoTa, truoc.KhuVuc), (sau.TenDiaDiem, sau.MoTa, sau.KhuVuc));
    }
}
