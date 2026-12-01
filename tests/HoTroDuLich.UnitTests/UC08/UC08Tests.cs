using System.Reflection;
using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC08;

/// <summary>UC08 – nhắn tin 1-1, với cơ sở và trong nhóm.</summary>
public abstract class CaUC08(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan A = null!, B = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        A = D.TaiKhoan(); B = D.TaiKhoan(); await Luu(); DangNhap(A);
    }
    protected async Task<CuocTroChuyen> HoiThoai(TaiKhoan a, TaiKhoan b, long? chan = null)
    {
        await Db.SaveChangesAsync();
        var c = new CuocTroChuyen { TravelerId = a.MaTaiKhoan, PeerId = b.MaTaiKhoan, BlockedById = chan, LastMessageAt = DateTime.UtcNow.AddHours(-1), CreatedAt = DateTime.UtcNow.AddHours(-1) };
        Db.Add(c); await Luu();
        return c;
    }
    protected async Task<CuocTroChuyen> Nhom(params TaiKhoan[] thanhVien)
    {
        await Db.SaveChangesAsync();
        var c = new CuocTroChuyen { IsGroup = true, Title = "Nhóm " + D.Dau, TravelerId = thanhVien[0].MaTaiKhoan, LastMessageAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow };
        Db.Add(c); await Db.SaveChangesAsync();
        foreach (var t in thanhVien) Db.Add(new ThanhVienChat { ConversationId = c.Id, AccountId = t.MaTaiKhoan, Role = t == thanhVien[0] ? "Admin" : "Member", JoinedAt = DateTime.UtcNow });
        await Luu();
        return c;
    }
    protected TinNhanChat Tin(CuocTroChuyen c, TaiKhoan nguoi, string side = "Traveler", bool daXoa = false, DateTime? luc = null)
    {
        var m = new TinNhanChat { ConversationId = c.Id, SenderId = nguoi.MaTaiKhoan, Side = side, Kind = "Text", Body = "Tin " + D.Dau, CreatedAt = luc ?? DateTime.UtcNow, DeletedAt = daXoa ? DateTime.UtcNow : null };
        Db.Add(m);
        return m;
    }
    protected Task<CuocTroChuyen> Doc(long id) => Db.Set<CuocTroChuyen>().AsNoTracking().SingleAsync(x => x.Id == id);
    protected Task<(ChatMessageDto, long)> Gui(long cuoc, string noiDung) => Lay<ChatService>().Send(new ChatSendInput { ConversationId = cuoc, Body = noiDung });
    protected static object? Rieng(object o, string ten, params object[] thamSo) => o.GetType().GetMethod(ten, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(o, thamSo);
}

/// <summary>CoSoDichVu.layNhaCungCap – bảng 4.261 → ChatService.OwnerAccount (private).</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaUC08(mt)
{
    Task<long> Chu(long coSo) => (Task<long>)Rieng(Lay<ChatService>(), "OwnerAccount", coSo)!;

    [Fact, Trait("MaCa", "UT-UC08-4.261-KT1")]
    public async Task LayNhaCungCap_KT1()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var cs = D.CoSo(D.NhaCungCap(taiKhoan: tk)); D.CoSo(D.NhaCungCap()); await Luu();
        Assert.Equal(tk.MaTaiKhoan, await Chu(cs.Id));
    }

    [Fact, Trait("MaCa", "UT-UC08-4.261-KT2")]
    public async Task LayNhaCungCap_KT2()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); D.CoSo(D.NhaCungCap(taiKhoan: tk)); var khac = D.CoSo(D.NhaCungCap()); await Luu();
        Assert.NotEqual(tk.MaTaiKhoan, await Chu(khac.Id));
    }

    [Fact, Trait("MaCa", "UT-UC08-4.261-KT3")]
    public async Task LayNhaCungCap_KT3()
    {
        var ma = (await Db.Set<CoSoDichVu>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        Assert.Null(await Record.ExceptionAsync(() => Chu(ma)));
    }
}

/// <summary>CuocTroChuyen – bảng 4.262, 4.267, 4.268, 4.270 – 4.273.</summary>
public sealed class CuocTroChuyenTests(MoiTruongKiemThu mt) : CaUC08(mt)
{
    // ---- 4.262 timHoacTao → ChatService.GetOrCreatePeer (private)
    Task<CuocTroChuyen> TimHoacTao(long peer) => (Task<CuocTroChuyen>)Rieng(Lay<ChatService>(), "GetOrCreatePeer", peer)!;
    async Task LaBan(TaiKhoan x, TaiKhoan y) { Db.Add(new KetBan { RequesterId = x.MaTaiKhoan, AddresseeId = y.MaTaiKhoan, Status = "Accepted", CreatedAt = DateTime.UtcNow }); await Luu(); }

    [Fact, Trait("MaCa", "UT-UC08-4.262-KT1")]
    public async Task TimHoacTao_KT1()
    {
        var c = await HoiThoai(B, A); await HoiThoai(A, D.TaiKhoan());
        var dem = await Db.Set<CuocTroChuyen>().CountAsync();
        Assert.Equal(c.Id, (await TimHoacTao(B.MaTaiKhoan)).Id); // cặp (A, B) tìm theo hai chiều
        Assert.Equal(dem, await Db.Set<CuocTroChuyen>().CountAsync());
    }

    [Fact, Trait("MaCa", "UT-UC08-4.262-KT2")]
    public async Task TimHoacTao_KT2()
    {
        var c = await HoiThoai(B, D.TaiKhoan()); await LaBan(A, B); // cuộc của B với người khác
        Assert.NotEqual(c.Id, (await TimHoacTao(B.MaTaiKhoan)).Id);
    }

    [Fact, Trait("MaCa", "UT-UC08-4.262-KT3")]
    public async Task TimHoacTao_KT3()
    {
        await LaBan(A, B);
        var dem = await Db.Set<CuocTroChuyen>().CountAsync();
        // Đặc tả ghi "trả rỗng" theo mẫu chung của lớp rỗng; với timHoacTao, khi chưa có cuộc thì tạo cuộc mới (luồng chính UC08), không ném ngoại lệ.
        var c = await TimHoacTao(B.MaTaiKhoan);
        Assert.Equal(dem + 1, await Db.Set<CuocTroChuyen>().CountAsync());
        Assert.True(c.Id > 0);
    }

    // ---- 4.267 kiemTraThanhVien → ChatService.Open (private), quan sát qua Messages
    [Fact, Trait("MaCa", "UT-UC08-4.267-KT1")]
    public async Task KiemTraThanhVien_KT1() { var g = await Nhom(B, A); Assert.Null(await Record.ExceptionAsync(() => Lay<ChatService>().Messages(g.Id, 0))); }

    [Fact, Trait("MaCa", "UT-UC08-4.267-KT2")]
    public async Task KiemTraThanhVien_KT2()
    {
        var g = await Nhom(B, D.TaiKhoan());
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ChatService>().Messages(g.Id, 0));
        Assert.Equal(404, e.Status);
    }

    // ---- 4.268 kiemTraBiChan → ChatService.RequireWritable (private), quan sát qua Send
    [Fact, Trait("MaCa", "UT-UC08-4.268-KT1")]
    public async Task KiemTraBiChan_KT1() { var c = await HoiThoai(A, B); Assert.Null(await Record.ExceptionAsync(() => Gui(c.Id, "Chào bạn"))); }

    [Fact, Trait("MaCa", "UT-UC08-4.268-KT2")]
    public async Task KiemTraBiChan_KT2()
    {
        var c = await HoiThoai(A, B, chan: B.MaTaiKhoan);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Gui(c.Id, "Chào bạn"));
        Assert.Equal(409, e.Status);
        Assert.Equal(0, await Db.Set<TinNhanChat>().CountAsync(m => m.ConversationId == c.Id));
    }

    // ---- 4.270 capNhatTinCuoi → ChatService.Send (LastMessageAt = now)
    [Fact, Trait("MaCa", "UT-UC08-4.270-KT1")]
    public async Task CapNhatTinCuoi_KT1()
    {
        var c = await HoiThoai(A, B);
        var (m, _) = await Gui(c.Id, "Tin mới nhất");
        var sau = await Doc(c.Id);
        Assert.Equal((m.Id, "Tin mới nhất"), (sau.LastMessageId, sau.LastPreview));
        // M2: tin cuối chỉ được thay khi tin mới hơn tin đang ghi (không lùi thời điểm khi hai tin ghi gần nhau).
        var tuongLai = DateTime.UtcNow.AddMinutes(10);
        await Db.Set<CuocTroChuyen>().Where(x => x.Id == c.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.LastMessageAt, tuongLai));
        Db.ChangeTracker.Clear(); // tin sau đến từ một yêu cầu khác (ngữ cảnh mới), đọc lại cuộc trò chuyện từ CSDL
        await Gui(c.Id, "Tin ghi sau nhưng cũ hơn");
        Assert.True((await Doc(c.Id)).LastMessageAt >= tuongLai.AddSeconds(-1), "LastMessageAt bị ghi lùi");
    }

    [Fact, Trait("MaCa", "UT-UC08-4.270-KT2")]
    public async Task CapNhatTinCuoi_KT2()
    {
        var c = await HoiThoai(A, B); var truoc = await Doc(c.Id);
        await GoiRoiHuy(() => Gui(c.Id, "Tin bị hủy"));
        var sau = await Doc(c.Id);
        Assert.Equal((truoc.LastMessageId, truoc.LastMessageAt, truoc.LastPreview), (sau.LastMessageId, sau.LastMessageAt, sau.LastPreview));
    }

    // ---- 4.271 kiemTraLaNhom, 4.272 ganNguoiChan → ChatService.SetBlock
    [Fact, Trait("MaCa", "UT-UC08-4.271-KT1")]
    public async Task KiemTraLaNhom_KT1() { var c = await HoiThoai(A, B); Assert.Null(await Record.ExceptionAsync(() => Lay<ChatService>().SetBlock(c.Id, true))); }

    [Fact, Trait("MaCa", "UT-UC08-4.271-KT2")]
    public async Task KiemTraLaNhom_KT2()
    {
        var g = await Nhom(A, B);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ChatService>().SetBlock(g.Id, true));
        Assert.Equal(422, e.Status);
        Assert.Null((await Doc(g.Id)).BlockedById);
    }

    [Fact, Trait("MaCa", "UT-UC08-4.272-KT1")]
    public async Task GanNguoiChan_KT1()
    {
        var c = await HoiThoai(A, B);
        await Lay<ChatService>().SetBlock(c.Id, true);
        Assert.Equal(A.MaTaiKhoan, (await Doc(c.Id)).BlockedById);
    }

    [Fact, Trait("MaCa", "UT-UC08-4.272-KT2")]
    public async Task GanNguoiChan_KT2()
    {
        var c = await HoiThoai(A, B);
        await GoiRoiHuy(() => Lay<ChatService>().SetBlock(c.Id, true));
        Assert.Null((await Doc(c.Id)).BlockedById);
    }

    // ---- 4.273 danhDauDaXem → ChatService.MarkRead
    async Task<(CuocTroChuyen C, TinNhanChat M)> CoTinChuaDoc() { var c = await HoiThoai(A, B); var m = Tin(c, B, "Traveler"); await Luu(); return (c, m); }

    [Fact, Trait("MaCa", "UT-UC08-4.273-KT1")]
    public async Task DanhDauDaXem_KT1()
    {
        var (c, m) = await CoTinChuaDoc();
        await Lay<ChatService>().MarkRead(c.Id);
        var sau = await Doc(c.Id);
        Assert.Equal(m.Id, sau.TravelerReadId); Assert.NotNull(sau.TravelerReadAt);
    }

    [Fact, Trait("MaCa", "UT-UC08-4.273-KT2")]
    public async Task DanhDauDaXem_KT2()
    {
        var (c, _) = await CoTinChuaDoc(); var truoc = await Doc(c.Id);
        await GoiRoiHuy(() => Lay<ChatService>().MarkRead(c.Id));
        Assert.Equal(truoc.TravelerReadId, (await Doc(c.Id)).TravelerReadId);
    }
}

/// <summary>TinNhan – bảng 4.263, 4.266, 4.269.</summary>
public sealed class TinNhanTests(MoiTruongKiemThu mt) : CaUC08(mt)
{
    // ---- 4.263 layTinGanDay → ChatService.Messages
    [Fact, Trait("MaCa", "UT-UC08-4.263-KT1")]
    public async Task LayTinGanDay_KT1()
    {
        var c = await HoiThoai(A, B); var m1 = Tin(c, A); await Db.SaveChangesAsync(); var m2 = Tin(c, B); await Luu();
        Assert.Equal(new[] { m1.Id, m2.Id }, (await Lay<ChatService>().Messages(c.Id, 0)).Select(x => x.Id));
    }

    [Fact, Trait("MaCa", "UT-UC08-4.263-KT2")]
    public async Task LayTinGanDay_KT2()
    {
        var c = await HoiThoai(A, B); var khac = await HoiThoai(A, D.TaiKhoan());
        var doiChung = Tin(c, A); Tin(c, B, daXoa: true); Tin(khac, A); await Luu();
        Assert.Equal(new[] { doiChung.Id }, (await Lay<ChatService>().Messages(c.Id, 0)).Select(x => x.Id));
    }

    [Fact, Trait("MaCa", "UT-UC08-4.263-KT3")]
    public async Task LayTinGanDay_KT3() { var c = await HoiThoai(A, B); Assert.Empty(await Lay<ChatService>().Messages(c.Id, 0)); }

    // ---- 4.266 demGuiGanDay → ChatService.Send (CountAsync 1 phút < PerMinute); hôm nay cố định
    async Task<bool> GuiSauKhiCo(int trongCuaSo, int ngoaiCuaSo = 0)
    {
        HomNay(new DateOnly(2027, 6, 15)); var bayGio = Lay<IDongHo>().BayGioUtc;
        var c = await HoiThoai(A, B); var khac = await HoiThoai(A, D.TaiKhoan());
        for (var n = 0; n < trongCuaSo; n++) Tin(khac, A, luc: bayGio.AddSeconds(-30));
        for (var n = 0; n < ngoaiCuaSo; n++) Tin(khac, A, luc: bayGio.AddMinutes(-1).AddSeconds(-1));
        await Luu();
        try { await Gui(c.Id, "Tin kiểm thử"); return true; }
        catch (BusinessException e) when (e.Status == 429) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC08-4.266-KT1")] public async Task DemGuiGanDay_KT1() => Assert.True(await GuiSauKhiCo(29));
    [Fact, Trait("MaCa", "UT-UC08-4.266-KT2")] public async Task DemGuiGanDay_KT2() => Assert.False(await GuiSauKhiCo(30));
    [Fact, Trait("MaCa", "UT-UC08-4.266-KT3")] public async Task DemGuiGanDay_KT3() => Assert.True(await GuiSauKhiCo(1, ngoaiCuaSo: 29));

    // ---- 4.269 taoTin → ChatService.Send (khối Execute)
    [Fact, Trait("MaCa", "UT-UC08-4.269-KT1")]
    public async Task TaoTin_KT1()
    {
        var c = await HoiThoai(A, B);
        await Gui(c.Id, "  Hẹn gặp ở cổng  ");
        var m = Assert.Single(await Db.Set<TinNhanChat>().AsNoTracking().Where(x => x.ConversationId == c.Id).ToListAsync());
        Assert.Equal((A.MaTaiKhoan, "Traveler", "Text", "Hẹn gặp ở cổng", (DateTime?)null), (m.SenderId, m.Side, m.Kind, m.Body, m.DeletedAt));
    }

    [Fact, Trait("MaCa", "UT-UC08-4.269-KT2")]
    public async Task TaoTin_KT2()
    {
        var c = await HoiThoai(A, B);
        await GoiRoiHuy(() => Gui(c.Id, "Hẹn gặp ở cổng"));
        Assert.Equal(0, await Db.Set<TinNhanChat>().CountAsync(x => x.ConversationId == c.Id));
    }

    // ---- 4.265 timTheoLuotGui (M5)
    [Fact, Trait("MaCa", "UT-UC08-4.265-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        var c = await HoiThoai(A, B); var m = Tin(c, A); m.MaLuotGui = g; await Luu(); var ma = m.Id;
        var dem = await Db.Set<TinNhanChat>().CountAsync();
        Assert.Equal(ma, (await Lay<ChatService>().TimLuotGuiAsync(g))!.Id);
        Assert.Equal(ma, (await Lay<ChatService>().Send(new ChatSendInput { ConversationId = c.Id, Body = "Gửi lại", SubmissionId = g })).Message.Id); // trả lại tin cũ
        Assert.Equal(dem, await Db.Set<TinNhanChat>().CountAsync()); // không tạo bản ghi mới
    }

    [Fact, Trait("MaCa", "UT-UC08-4.265-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        var c = await HoiThoai(A, B); var m = Tin(c, A); m.MaLuotGui = g; await Luu(); var ma = m.Id;
        await DangNhapNguoiKhac();
        Assert.Null(await Lay<ChatService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC08-4.265-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<ChatService>().TimLuotGuiAsync(Guid.NewGuid()));

    async Task DangNhapNguoiKhac() { DangNhap(B); await Task.CompletedTask; }
}

/// <summary>NhanTinService.kiemTraNoiDung – bảng 4.264 → ChatService.Send (Require độ dài).</summary>
public sealed class NhanTinServiceTests(MoiTruongKiemThu mt) : CaUC08(mt)
{
    async Task<bool> GuiVoi(string noiDung)
    {
        var c = await HoiThoai(A, D.TaiKhoan());
        try { await Gui(c.Id, noiDung); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC08-4.264-KT1")] public async Task KiemTraNoiDung_KT1() => Assert.True(await GuiVoi("  Chào bạn, mai đi lúc mấy giờ?  "));
    [Fact, Trait("MaCa", "UT-UC08-4.264-KT2")] public async Task KiemTraNoiDung_KT2() => Assert.False(await GuiVoi("    "));

    [Fact, Trait("MaCa", "UT-UC08-4.264-KT3")]
    public async Task KiemTraNoiDung_KT3()
    {
        Assert.True(await GuiVoi("a"), "1 ký tự phải hợp lệ");
        Assert.True(await GuiVoi(new string('a', 1000)), "1000 ký tự phải hợp lệ");
        Assert.False(await GuiVoi(""), "0 ký tự phải bị từ chối");
        Assert.False(await GuiVoi(new string('a', 1001)), "1001 ký tự phải bị từ chối");
    }
}
