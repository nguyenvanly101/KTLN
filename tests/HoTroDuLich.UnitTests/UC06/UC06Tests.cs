using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC06;

/// <summary>UC06 – chuyến đi chung: mời bạn, thành viên, nhóm chat, chia tiền.</summary>
public abstract class CaUC06(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Chu = null!;
    protected KeHoachChuyenDi K = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Chu = D.TaiKhoan(); K = D.KeHoach(Chu); await Luu(); DangNhap(Chu);
    }
    protected KetBan Ban(TaiKhoan a, TaiKhoan b, string tt = "Accepted")
    {
        Db.SaveChanges();
        var x = new KetBan { RequesterId = a.MaTaiKhoan, AddresseeId = b.MaTaiKhoan, Status = tt, CreatedAt = DateTime.UtcNow, RespondedAt = tt == "Accepted" ? DateTime.UtcNow : null };
        Db.Add(x);
        return x;
    }
    protected ThanhVienChuyenDi ThanhVien(TaiKhoan a, string tt = "Accepted", KeHoachChuyenDi? k = null)
    {
        Db.SaveChanges();
        var m = new ThanhVienChuyenDi { PlanId = (k ?? K).MaKeHoach, AccountId = a.MaTaiKhoan, Status = tt, InvitedBy = Chu.MaTaiKhoan, CreatedAt = DateTime.UtcNow, RespondedAt = tt == "Accepted" ? DateTime.UtcNow : null };
        Db.Add(m);
        return m;
    }
    protected async Task<TaiKhoan> BanCuaChu() { var b = D.TaiKhoan(); Ban(Chu, b); await Luu(); return b; }
    protected Task<ThanhVienChuyenDi?> DocTv(TaiKhoan a) => Db.Set<ThanhVienChuyenDi>().AsNoTracking().SingleOrDefaultAsync(x => x.PlanId == K.MaKeHoach && x.AccountId == a.MaTaiKhoan);
    protected Task<int> DemTv() => Db.Set<ThanhVienChuyenDi>().CountAsync(x => x.PlanId == K.MaKeHoach);
}

/// <summary>KetBan.layDanhSachBan – bảng 4.233 → FriendService.FriendIds.</summary>
public sealed class KetBanTests(MoiTruongKiemThu mt) : CaUC06(mt)
{
    [Fact, Trait("MaCa", "UT-UC06-4.233-KT1")]
    public async Task LayDanhSachBan_KT1()
    {
        var a = D.TaiKhoan(); var b = D.TaiKhoan(); Ban(Chu, a); Ban(b, Chu); await Luu();
        Assert.Equal(new[] { a.MaTaiKhoan, b.MaTaiKhoan }.Order(), (await Lay<FriendService>().FriendIds(Chu.MaTaiKhoan)).Order());
    }

    [Fact, Trait("MaCa", "UT-UC06-4.233-KT2")]
    public async Task LayDanhSachBan_KT2()
    {
        var a = D.TaiKhoan(); Ban(Chu, a); Ban(Chu, D.TaiKhoan(), "Pending"); Ban(D.TaiKhoan(), D.TaiKhoan()); await Luu();
        Assert.Equal(new[] { a.MaTaiKhoan }, await Lay<FriendService>().FriendIds(Chu.MaTaiKhoan));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.233-KT3")]
    public async Task LayDanhSachBan_KT3() => Assert.Empty(await Lay<FriendService>().FriendIds(Chu.MaTaiKhoan));
}

/// <summary>CuocTroChuyen – bảng 4.234 (Talked, quan sát qua Invite), 4.239, 4.241 (SyncTripGroup).</summary>
public sealed class CuocTroChuyenTests(MoiTruongKiemThu mt) : CaUC06(mt)
{
    async Task HoiThoai(TaiKhoan a, TaiKhoan b, bool nhom = false, long? coSo = null)
    {
        Db.SaveChanges();
        Db.Add(new CuocTroChuyen { TravelerId = a.MaTaiKhoan, PeerId = coSo == null && !nhom ? b.MaTaiKhoan : null, IsGroup = nhom, Title = nhom ? "Nhóm " + D.Dau : null, BranchId = coSo, LastMessageAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow });
        await Db.SaveChangesAsync();
    }
    async Task<bool> MoiDuoc(TaiKhoan b)
    {
        try { await Lay<TripShareService>().Invite(K.MaKeHoach, b.MaTaiKhoan); return true; }
        catch (BusinessException e) when (e.Status == 403) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC06-4.234-KT1")]
    public async Task LayNguoiDaTroChuyen_KT1()
    {
        var a = D.TaiKhoan(); var b = D.TaiKhoan(); await HoiThoai(Chu, a); await HoiThoai(b, Chu); Db.ChangeTracker.Clear();
        Assert.True(await MoiDuoc(a)); Assert.True(await MoiDuoc(b));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.234-KT2")]
    public async Task LayNguoiDaTroChuyen_KT2()
    {
        var doiChung = D.TaiKhoan(); var trongNhom = D.TaiKhoan(); var khac = D.TaiKhoan();
        await HoiThoai(Chu, doiChung); await HoiThoai(Chu, trongNhom, nhom: true); await HoiThoai(khac, D.TaiKhoan());
        var nhom = await Db.Set<CuocTroChuyen>().Where(c => c.IsGroup && c.TravelerId == Chu.MaTaiKhoan).Select(c => c.Id).FirstAsync();
        Db.Add(new ThanhVienChat { ConversationId = nhom, AccountId = trongNhom.MaTaiKhoan, JoinedAt = DateTime.UtcNow }); await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        Assert.True(await MoiDuoc(doiChung)); Assert.False(await MoiDuoc(trongNhom)); Assert.False(await MoiDuoc(khac));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.234-KT3")]
    public async Task LayNguoiDaTroChuyen_KT3() { var a = D.TaiKhoan(); await Luu(); Assert.False(await MoiDuoc(a)); }

    // ---- 4.241 themVaoNhomChuyenDi, 4.239 boKhoiNhomChuyenDi → ChatService.SyncTripGroup
    async Task<List<(long Acc, bool Active)>> NhomCuaChuyen()
    {
        var link = await Db.Set<TripChatLink>().AsNoTracking().SingleOrDefaultAsync(x => x.PlanId == K.MaKeHoach);
        if (link == null) return [];
        return (await Db.Set<ThanhVienChat>().AsNoTracking().Where(t => t.ConversationId == link.ConversationId).OrderBy(t => t.AccountId).ToListAsync()).Select(t => (t.AccountId, t.LeftAt == null)).ToList();
    }

    [Fact, Trait("MaCa", "UT-UC06-4.241-KT1")]
    public async Task ThemVaoNhomChuyenDi_KT1()
    {
        var a = D.TaiKhoan(); ThanhVien(a); await Luu();
        Assert.NotNull(await Lay<ChatService>().SyncTripGroup(K.MaKeHoach)); Db.ChangeTracker.Clear();
        Assert.Equal(new[] { (Chu.MaTaiKhoan, true), (a.MaTaiKhoan, true) }.OrderBy(x => x.Item1), await NhomCuaChuyen());
    }

    [Fact, Trait("MaCa", "UT-UC06-4.241-KT2")]
    public async Task ThemVaoNhomChuyenDi_KT2()
    {
        var a = D.TaiKhoan(); ThanhVien(a); await Luu();
        await GoiRoiHuy(() => Lay<ChatService>().SyncTripGroup(K.MaKeHoach));
        Assert.Empty(await NhomCuaChuyen());
    }

    async Task<TaiKhoan> NhomCoThanhVienRoi()
    {
        var a = D.TaiKhoan(); var b = D.TaiKhoan(); ThanhVien(a); ThanhVien(b); await Luu();
        await Lay<ChatService>().SyncTripGroup(K.MaKeHoach); Db.ChangeTracker.Clear();
        await Db.Set<ThanhVienChuyenDi>().Where(x => x.PlanId == K.MaKeHoach && x.AccountId == a.MaTaiKhoan).ExecuteDeleteAsync();
        return a;
    }

    [Fact, Trait("MaCa", "UT-UC06-4.239-KT1")]
    public async Task BoKhoiNhomChuyenDi_KT1()
    {
        var a = await NhomCoThanhVienRoi();
        await Lay<ChatService>().SyncTripGroup(K.MaKeHoach); Db.ChangeTracker.Clear();
        var nhom = await NhomCuaChuyen();
        Assert.Contains((a.MaTaiKhoan, false), nhom);
        Assert.Equal(2, nhom.Count(x => x.Active));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.239-KT2")]
    public async Task BoKhoiNhomChuyenDi_KT2()
    {
        var a = await NhomCoThanhVienRoi(); var truoc = await NhomCuaChuyen();
        await GoiRoiHuy(() => Lay<ChatService>().SyncTripGroup(K.MaKeHoach));
        Assert.Equal(truoc, await NhomCuaChuyen());
        Assert.Contains((a.MaTaiKhoan, true), truoc);
    }
}

/// <summary>KeHoachChuyenDi – bảng 4.235, 4.243.</summary>
public sealed class KeHoachChuyenDiTests(MoiTruongKiemThu mt) : CaUC06(mt)
{
    // ---- 4.235 kiemTraChuaKetThuc → TripShareService.Invite (NgayKetThuc ≥ hôm nay)
    [Fact, Trait("MaCa", "UT-UC06-4.235-KT1")]
    public async Task KiemTraChuaKetThuc_KT1()
    {
        var b = await BanCuaChu();
        Assert.Null(await Record.ExceptionAsync(() => Lay<TripShareService>().Invite(K.MaKeHoach, b.MaTaiKhoan)));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.235-KT2")]
    public async Task KiemTraChuaKetThuc_KT2()
    {
        var b = await BanCuaChu();
        Db.Add(new TripProgress { PlanId = K.MaKeHoach, DepartedAt = DateTime.UtcNow.AddDays(-2), FinishedAt = DateTime.UtcNow.AddHours(-1) }); await Luu(); // đã kết thúc chuyến
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<TripShareService>().Invite(K.MaKeHoach, b.MaTaiKhoan));
        Assert.Equal(422, e.Status);
        Assert.Null(await DocTv(b));
    }

    // ---- 4.243 layKeHoach → TripWorkspaceService.Open
    [Fact, Trait("MaCa", "UT-UC06-4.243-KT1")]
    public async Task LayKeHoach_KT1()
    {
        var a = new HoatDongLichTrinh { MaKeHoach = K.MaKeHoach, Ngay = K.NgayBatDau, ThuTu = 1, NoiDung = "Đi chợ đêm" }; Db.Add(a); D.KeHoach(Chu); await Luu();
        var kq = await Lay<TripWorkspaceService>().Open(K.MaKeHoach);
        Assert.Equal((K.MaKeHoach, K.TenKeHoach), (kq.Plan.MaKeHoach, kq.Plan.TenKeHoach));
        Assert.Equal(new[] { a.MaHoatDong }, kq.Activities.Select(x => x.MaHoatDong));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.243-KT2")]
    public async Task LayKeHoach_KT2()
    {
        var khac = D.KeHoach(D.TaiKhoan()); await Luu();
        TripWorkspace? kq = null;
        try { kq = await Lay<TripWorkspaceService>().Open(khac.MaKeHoach); } catch (BusinessException e) { Assert.Equal(404, e.Status); }
        Assert.Null(kq);
    }

    [Fact, Trait("MaCa", "UT-UC06-4.243-KT3")]
    public async Task LayKeHoach_KT3()
    {
        var ma = (await Db.KeHoachChuyenDi.MaxAsync(x => (long?)x.MaKeHoach) ?? 0) + 1000;
        Assert.Null(await Record.ExceptionAsync(() => Lay<TripWorkspaceService>().Open(ma)));
    }
}

/// <summary>ThanhVienChuyenDi – bảng 4.236, 4.237, 4.238, 4.240, 4.242, 4.247.</summary>
public sealed class ThanhVienChuyenDiTests(MoiTruongKiemThu mt) : CaUC06(mt)
{
    // ---- 4.236 kiemTraDaMoi → Invite (AnyAsync)
    [Fact, Trait("MaCa", "UT-UC06-4.236-KT1")]
    public async Task KiemTraDaMoi_KT1() { var b = await BanCuaChu(); ThanhVien(D.TaiKhoan(), "Pending"); await Luu(); Assert.Null(await Record.ExceptionAsync(() => Lay<TripShareService>().Invite(K.MaKeHoach, b.MaTaiKhoan))); }

    [Fact, Trait("MaCa", "UT-UC06-4.236-KT2")]
    public async Task KiemTraDaMoi_KT2()
    {
        var b = await BanCuaChu(); ThanhVien(b, "Pending"); await Luu(); var dem = await DemTv();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<TripShareService>().Invite(K.MaKeHoach, b.MaTaiKhoan));
        Assert.Equal(409, e.Status);
        Assert.Equal(dem, await DemTv());
    }

    // ---- 4.237 taoLoiMoi → Invite (db.Add)
    [Fact, Trait("MaCa", "UT-UC06-4.237-KT1")]
    public async Task TaoLoiMoi_KT1()
    {
        var b = await BanCuaChu();
        await Lay<TripShareService>().Invite(K.MaKeHoach, b.MaTaiKhoan);
        var m = await DocTv(b);
        Assert.Equal(("Pending", Chu.MaTaiKhoan, (DateTime?)null), (m!.Status, m.InvitedBy, m.RespondedAt));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.237-KT2")]
    public async Task TaoLoiMoi_KT2()
    {
        var b = await BanCuaChu();
        await GoiRoiHuy(() => Lay<TripShareService>().Invite(K.MaKeHoach, b.MaTaiKhoan));
        Assert.Null(await DocTv(b));
    }

    // ---- 4.238 xoa → TripShareService.Remove
    [Fact, Trait("MaCa", "UT-UC06-4.238-KT1")]
    public async Task Xoa_KT1()
    {
        var a = D.TaiKhoan(); var b = D.TaiKhoan(); ThanhVien(a); ThanhVien(b); await Luu();
        await Lay<TripShareService>().Remove(K.MaKeHoach, a.MaTaiKhoan);
        Assert.Null(await DocTv(a)); Assert.NotNull(await DocTv(b));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.238-KT2")]
    public async Task Xoa_KT2()
    {
        var a = D.TaiKhoan(); ThanhVien(a); await Luu();
        await GoiRoiHuy(() => Lay<TripShareService>().Remove(K.MaKeHoach, a.MaTaiKhoan));
        Assert.Equal("Accepted", (await DocTv(a))!.Status);
    }

    // ---- 4.240 capNhatTrangThai → TripShareService.Respond
    [Fact, Trait("MaCa", "UT-UC06-4.240-KT1")]
    public async Task CapNhatTrangThai_KT1()
    {
        var a = D.TaiKhoan(); ThanhVien(a, "Pending"); await Luu(); DangNhap(a);
        await Lay<TripShareService>().Respond(K.MaKeHoach, true);
        var m = await DocTv(a);
        Assert.Equal("Accepted", m!.Status); Assert.NotNull(m.RespondedAt);
    }

    [Fact, Trait("MaCa", "UT-UC06-4.240-KT2")]
    public async Task CapNhatTrangThai_KT2()
    {
        var a = D.TaiKhoan(); var m0 = ThanhVien(a, "Accepted"); await Luu(); DangNhap(a);
        var truoc = await DocTv(a);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<TripShareService>().Respond(K.MaKeHoach, false));
        Assert.Equal(404, e.Status);
        var sau = await DocTv(a);
        Assert.Equal((truoc!.Status, truoc.RespondedAt), (sau!.Status, sau.RespondedAt));
    }

    // ---- 4.242 kiemTraLaThanhVien → LapKeHoachService.XemKeHoachChungAsync
    [Fact, Trait("MaCa", "UT-UC06-4.242-KT1")]
    public async Task KiemTraLaThanhVien_KT1()
    {
        var a = D.TaiKhoan(); ThanhVien(a); await Luu(); DangNhap(a);
        Assert.Equal(K.MaKeHoach, (await Lay<ILapKeHoachService>().XemKeHoachChungAsync(K.MaKeHoach)).MaKeHoach);
    }

    [Fact, Trait("MaCa", "UT-UC06-4.242-KT2")]
    public async Task KiemTraLaThanhVien_KT2()
    {
        var a = D.TaiKhoan(); ThanhVien(a, "Pending"); await Luu(); DangNhap(a);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ILapKeHoachService>().XemKeHoachChungAsync(K.MaKeHoach));
        Assert.Equal("0201-02", e.Code);
    }

    // ---- 4.247 xoaLoiMoi → TripShareService.Remove (lời mời đang chờ)
    [Fact, Trait("MaCa", "UT-UC06-4.247-KT1")]
    public async Task XoaLoiMoi_KT1()
    {
        var a = D.TaiKhoan(); ThanhVien(a, "Pending"); await Luu();
        await Lay<TripShareService>().Remove(K.MaKeHoach, a.MaTaiKhoan, "Pending");
        Assert.Null(await DocTv(a));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.247-KT2")]
    public async Task XoaLoiMoi_KT2()
    {
        // Người được mời vừa chấp nhận trước: lời mời không còn ở trạng thái “Chờ”, thao tác xóa lời mời phải trả 0.
        var a = D.TaiKhoan(); ThanhVien(a, "Accepted"); await Luu();
        try { await Lay<TripShareService>().Remove(K.MaKeHoach, a.MaTaiKhoan, "Pending"); } catch (BusinessException) { }
        Db.ChangeTracker.Clear();
        Assert.Equal("Accepted", (await DocTv(a))?.Status);
    }
}

/// <summary>KhoanChiChung.taoKhoanChi – bảng 4.245; PhanChiaKhoanChi.taoPhanChia – bảng 4.246 → TripSplitService.Add / EqualShares.</summary>
public sealed class KhoanChiChungTests(MoiTruongKiemThu mt) : CaUC06(mt)
{
    async Task<GroupExpenseInput> Chi()
    {
        var a = D.TaiKhoan(); ThanhVien(a); await Luu();
        return new GroupExpenseInput { PlanId = K.MaKeHoach, Title = "  Tiền xe  ", Amount = 900_000, SpentOn = K.NgayBatDau, PaidBy = Chu.MaTaiKhoan, Participants = [Chu.MaTaiKhoan, a.MaTaiKhoan] };
    }

    [Fact, Trait("MaCa", "UT-UC06-4.245-KT1")]
    public async Task TaoKhoanChi_KT1()
    {
        var i = await Chi();
        await Lay<TripSplitService>().Add(i);
        var e = Assert.Single(await Db.Set<GroupExpense>().AsNoTracking().Where(x => x.PlanId == K.MaKeHoach).ToListAsync());
        Assert.Equal(("Tiền xe", 900_000m, K.NgayBatDau, Chu.MaTaiKhoan, Chu.MaTaiKhoan), (e.Title, e.Amount, e.SpentOn, e.PaidBy, e.CreatedBy));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.245-KT2")]
    public async Task TaoKhoanChi_KT2()
    {
        var i = await Chi();
        await GoiRoiHuy(() => Lay<TripSplitService>().Add(i));
        Assert.Equal(0, await Db.Set<GroupExpense>().CountAsync(x => x.PlanId == K.MaKeHoach));
    }

    // ---- 4.244 timTheoLuotGui (M5)
    [Fact, Trait("MaCa", "UT-UC06-4.244-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        var e = new GroupExpense { PlanId = K.MaKeHoach, PaidBy = Chu.MaTaiKhoan, Title = "Tiền xe " + D.Dau, Amount = 100_000, SpentOn = K.NgayBatDau, CreatedBy = Chu.MaTaiKhoan, CreatedAt = DateTime.UtcNow, MaLuotGui = g }; Db.Add(e); await Luu(); var ma = e.Id;
        var dem = await Db.Set<GroupExpense>().CountAsync();
        Assert.Equal(ma, (await Lay<TripSplitService>().TimLuotGuiAsync(g))!.Id);
        await Lay<TripSplitService>().Add(new GroupExpenseInput { PlanId = K.MaKeHoach, Title = "Tiền xe", Amount = 100_000, SpentOn = K.NgayBatDau, PaidBy = Chu.MaTaiKhoan, Participants = [Chu.MaTaiKhoan], SubmissionId = g });
        Assert.Equal(dem, await Db.Set<GroupExpense>().CountAsync()); // không tạo bản ghi mới
    }

    [Fact, Trait("MaCa", "UT-UC06-4.244-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        var e = new GroupExpense { PlanId = K.MaKeHoach, PaidBy = Chu.MaTaiKhoan, Title = "Tiền xe " + D.Dau, Amount = 100_000, SpentOn = K.NgayBatDau, CreatedBy = Chu.MaTaiKhoan, CreatedAt = DateTime.UtcNow, MaLuotGui = g }; Db.Add(e); await Luu(); var ma = e.Id;
        await DangNhapNguoiKhac();
        Assert.Null(await Lay<TripSplitService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC06-4.244-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<TripSplitService>().TimLuotGuiAsync(Guid.NewGuid()));

    async Task DangNhapNguoiKhac() { var b = D.TaiKhoan(); await Luu(); DangNhap(b); }
}

public sealed class PhanChiaKhoanChiTests(MoiTruongKiemThu mt) : CaUC06(mt)
{
    async Task<(GroupExpenseInput I, TaiKhoan A, TaiKhoan B)> Chi()
    {
        var a = D.TaiKhoan(); var b = D.TaiKhoan(); ThanhVien(a); ThanhVien(b); await Luu();
        return (new GroupExpenseInput { PlanId = K.MaKeHoach, Title = "Ăn tối", Amount = 100_000, SpentOn = K.NgayBatDau, PaidBy = Chu.MaTaiKhoan, Participants = [Chu.MaTaiKhoan, a.MaTaiKhoan, b.MaTaiKhoan] }, a, b);
    }
    Task<List<GroupExpenseShare>> Phan() => Db.Set<GroupExpenseShare>().AsNoTracking().Where(s => Db.Set<GroupExpense>().Any(e => e.Id == s.ExpenseId && e.PlanId == K.MaKeHoach)).ToListAsync();

    [Fact, Trait("MaCa", "UT-UC06-4.246-KT1")]
    public async Task TaoPhanChia_KT1()
    {
        Assert.Equal(new[] { 33_334m, 33_333m, 33_333m }, TripSplitService.EqualShares(100_000, 3));
        var (i, _, _) = await Chi();
        await Lay<TripSplitService>().Add(i);
        var ds = await Phan();
        Assert.Equal(3, ds.Count);
        Assert.Equal(100_000m, ds.Sum(x => x.Share));
        Assert.Equal(i.Participants.Order(), ds.Select(x => x.AccountId).Order());
    }

    [Fact, Trait("MaCa", "UT-UC06-4.246-KT2")]
    public async Task TaoPhanChia_KT2()
    {
        var (i, _, _) = await Chi();
        await GoiRoiHuy(() => Lay<TripSplitService>().Add(i));
        Assert.Empty(await Phan());
    }
}
