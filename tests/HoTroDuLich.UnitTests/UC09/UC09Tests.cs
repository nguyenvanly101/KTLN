using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC09;

/// <summary>UC09 – kết bạn: KetBan (bảng 4.276 – 4.279).</summary>
public sealed class KetBanTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    DuLieu D = null!;
    TaiKhoan A = null!, B = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        A = D.TaiKhoan(); B = D.TaiKhoan(); await Luu(); DangNhap(A);
    }
    KetBan Ban(TaiKhoan gui, TaiKhoan nhan, string tt = "Pending", int phutTruoc = 0)
    {
        Db.SaveChanges();
        var x = new KetBan { RequesterId = gui.MaTaiKhoan, AddresseeId = nhan.MaTaiKhoan, Status = tt, CreatedAt = DateTime.UtcNow.AddMinutes(-phutTruoc), RespondedAt = tt == "Pending" ? null : DateTime.UtcNow };
        Db.Add(x);
        return x;
    }
    Task<KetBan?> Doc(long id) => Db.Set<KetBan>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);

    // ---- 4.276 kiemTraQuanHe → FriendService.PairRow, RelationTo
    [Fact, Trait("MaCa", "UT-UC09-4.276-KT1")]
    public async Task KiemTraQuanHe_KT1()
    {
        Ban(A, D.TaiKhoan()); Ban(D.TaiKhoan(), B); await Luu();
        Assert.Null(await Lay<FriendService>().PairRow(A.MaTaiKhoan, B.MaTaiKhoan));
        Assert.Equal("none", await Lay<FriendService>().RelationTo(B.MaTaiKhoan));
    }

    [Fact, Trait("MaCa", "UT-UC09-4.276-KT2")]
    public async Task KiemTraQuanHe_KT2()
    {
        var x = Ban(B, A); await Luu();
        Assert.Equal(x.Id, (await Lay<FriendService>().PairRow(A.MaTaiKhoan, B.MaTaiKhoan))!.Id);
        Assert.NotEqual("none", await Lay<FriendService>().RelationTo(B.MaTaiKhoan));
        Assert.Equal("Pending", (await Doc(x.Id))!.Status);
    }

    // ---- 4.277 taoLoiMoi → FriendService.Send
    [Fact, Trait("MaCa", "UT-UC09-4.277-KT1")]
    public async Task TaoLoiMoi_KT1()
    {
        await Lay<FriendService>().Send(B.MaTaiKhoan);
        var x = Assert.Single(await Db.Set<KetBan>().AsNoTracking().Where(k => k.RequesterId == A.MaTaiKhoan && k.AddresseeId == B.MaTaiKhoan).ToListAsync());
        Assert.Equal(("Pending", (DateTime?)null), (x.Status, x.RespondedAt));
    }

    [Fact, Trait("MaCa", "UT-UC09-4.277-KT2")]
    public async Task TaoLoiMoi_KT2()
    {
        await GoiRoiHuy(() => Lay<FriendService>().Send(B.MaTaiKhoan));
        Assert.Equal(0, await Db.Set<KetBan>().CountAsync(k => k.RequesterId == A.MaTaiKhoan && k.AddresseeId == B.MaTaiKhoan));
    }

    // ---- 4.278 layChoChapNhan → FriendService.Requests (Incoming)
    async Task<List<long>> DenToi() => (await Lay<FriendService>().Requests()).Incoming.Select(p => p.Id).ToList();

    [Fact, Trait("MaCa", "UT-UC09-4.278-KT1")]
    public async Task LayChoChapNhan_KT1()
    {
        var c = D.TaiKhoan(); Ban(B, A, phutTruoc: 20); Ban(c, A, phutTruoc: 1); await Luu();
        Assert.Equal(new[] { B.MaTaiKhoan, c.MaTaiKhoan }.Order(), (await DenToi()).Order());
    }

    [Fact, Trait("MaCa", "UT-UC09-4.278-KT2")]
    public async Task LayChoChapNhan_KT2()
    {
        Ban(B, A); Ban(A, D.TaiKhoan()); Ban(D.TaiKhoan(), A, "Accepted"); Ban(D.TaiKhoan(), A, "Declined"); Ban(D.TaiKhoan(), D.TaiKhoan()); await Luu();
        Assert.Equal(new[] { B.MaTaiKhoan }, await DenToi());
    }

    [Fact, Trait("MaCa", "UT-UC09-4.278-KT3")]
    public async Task LayChoChapNhan_KT3() => Assert.Empty(await DenToi());

    // ---- 4.279 capNhatTrangThai → FriendService.Respond
    [Fact, Trait("MaCa", "UT-UC09-4.279-KT1")]
    public async Task CapNhatTrangThai_KT1()
    {
        var x = Ban(B, A); await Luu();
        await Lay<FriendService>().Respond(x.Id, true);
        var sau = await Doc(x.Id);
        Assert.Equal("Accepted", sau!.Status); Assert.NotNull(sau.RespondedAt);
    }

    [Fact, Trait("MaCa", "UT-UC09-4.279-KT2")]
    public async Task CapNhatTrangThai_KT2()
    {
        var x = Ban(B, A, "Declined"); await Luu(); var truoc = await Doc(x.Id);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<FriendService>().Respond(x.Id, true));
        Assert.Equal(404, e.Status);
        var sau = await Doc(x.Id);
        Assert.Equal((truoc!.Status, truoc.RespondedAt), (sau!.Status, sau.RespondedAt));
    }
}
