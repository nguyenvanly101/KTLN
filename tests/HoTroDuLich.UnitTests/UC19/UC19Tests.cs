using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC19;

/// <summary>UC19 – đánh giá dịch vụ đã sử dụng, phản hồi của nhà cung cấp, kiểm duyệt.</summary>
public abstract class CaUC19(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!, TkNcc = null!, Admin = null!;
    protected NhaCungCapDichVu Ncc = null!;
    protected DichVuDuLich Dv = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); TkNcc = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); Admin = D.TaiKhoan(VaiTro.QUAN_TRI_VIEN); Ncc = D.NhaCungCap(taiKhoan: TkNcc); Dv = D.DichVu(Ncc);
        await Luu(); DangNhap(Khach);
    }
    protected YeuCauDatDichVu DaDung(TaiKhoan? khach = null, TrangThaiYeuCau tt = TrangThaiYeuCau.HoanThanh, DichVuDuLich? dv = null) =>
        D.YeuCau(dv ?? Dv, khach ?? Khach, tt, ngayBatDau: HomNayThat.AddDays(-3));
    protected DanhGiaDichVu DanhGia(YeuCauDatDichVu y, string tt = "DaDuyet", string? lyDo = null)
    {
        Db.SaveChanges();
        var r = new DanhGiaDichVu { MaYeuCau = y.MaYeuCau, SoSao = 4, NoiDung = "Phòng sạch " + D.Dau, TrangThai = tt, LyDoKiemDuyet = lyDo };
        Db.Add(r);
        return r;
    }
    protected Task<DanhGiaDichVu> Doc(long id) => Db.DanhGiaDichVu.AsNoTracking().SingleAsync(x => x.MaDanhGia == id);
    protected async Task<string> Rv(long id) => NghiepVuService.Token((await Doc(id)).RowVersion);
}

/// <summary>YeuCauDatDichVu.layDaSuDungChuaDanhGia – bảng 4.399 → ReviewService.Eligible (private), quan sát qua Mine.</summary>
public sealed class YeuCauDatDichVuTests(MoiTruongKiemThu mt) : CaUC19(mt)
{
    async Task<List<long>> ChoDanhGia() => (await Lay<ReviewService>().Mine()).Bookings.Select(x => x.MaYeuCau).ToList();

    [Fact, Trait("MaCa", "UT-UC19-4.399-KT1")]
    public async Task LayDaSuDungChuaDanhGia_KT1()
    {
        var a = DaDung(); var b = DaDung(); await Luu();
        Assert.Equal(new[] { a.MaYeuCau, b.MaYeuCau }.Order(), (await ChoDanhGia()).Order());
    }

    [Fact, Trait("MaCa", "UT-UC19-4.399-KT2")]
    public async Task LayDaSuDungChuaDanhGia_KT2()
    {
        var doiChung = DaDung();
        DanhGia(DaDung());                                   // đã có đánh giá
        DaDung(tt: TrangThaiYeuCau.ChoPhanHoi);              // chưa sử dụng
        DaDung(khach: D.TaiKhoan());                         // của khách khác
        await Luu();
        Assert.Equal(new[] { doiChung.MaYeuCau }, await ChoDanhGia());
    }

    [Fact, Trait("MaCa", "UT-UC19-4.399-KT3")]
    public async Task LayDaSuDungChuaDanhGia_KT3() => Assert.Empty(await ChoDanhGia());
}

/// <summary>DanhGiaService – hàm thuần (bảng 4.401, 4.406).</summary>
public sealed class DanhGiaServiceTests(MoiTruongKiemThu mt) : CaUC19(mt)
{
    // ---- 4.401 kiemTraHopLe → ReviewService.Save (Validator, nội dung)
    async Task<bool> Gui(int sao, string noiDung)
    {
        var y = DaDung(); await Luu();
        try { await Lay<ReviewService>().Save(new ServiceReviewInput { BookingId = y.MaYeuCau, Stars = sao, Content = noiDung }); Db.ChangeTracker.Clear(); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC19-4.401-KT1")] public async Task KiemTraHopLe_KT1() => Assert.True(await Gui(4, "  Phòng sạch, nhân viên thân thiện  "));
    [Fact, Trait("MaCa", "UT-UC19-4.401-KT2")] public async Task KiemTraHopLe_KT2() { Assert.False(await Gui(6, "Tốt")); Assert.False(await Gui(0, "Tốt")); }
    [Fact, Trait("MaCa", "UT-UC19-4.401-KT3")] public async Task KiemTraHopLe_KT3() => Assert.False(await Gui(4, "    "));

    [Fact, Trait("MaCa", "UT-UC19-4.401-KT4")]
    public async Task KiemTraHopLe_KT4()
    {
        Assert.True(await Gui(5, "a"), "1 ký tự"); Assert.True(await Gui(5, new string('a', 2000)), "2000 ký tự");
        Assert.False(await Gui(5, ""), "0 ký tự"); Assert.False(await Gui(5, new string('a', 2001)), "2001 ký tự");
    }

    // ---- 4.406 kiemTraLyDo → ReviewService.Moderate (thiếu lý do khi ẩn)
    async Task<bool> An(string lyDo)
    {
        var r = DanhGia(DaDung()); await Luu(); DangNhap(Admin);
        try { await Lay<ReviewService>().Moderate(new ReviewModerationInput { Id = r.MaDanhGia, Version = await Rv(r.MaDanhGia), Part = "Review", Decision = "An", Reason = lyDo }); Db.ChangeTracker.Clear(); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC19-4.406-KT1")] public async Task KiemTraLyDo_KT1() => Assert.True(await An("Nội dung xúc phạm nhân viên"));
    [Fact, Trait("MaCa", "UT-UC19-4.406-KT2")] public async Task KiemTraLyDo_KT2() => Assert.False(await An("   "));

    [Fact, Trait("MaCa", "UT-UC19-4.406-KT3")]
    public async Task KiemTraLyDo_KT3()
    {
        Assert.True(await An(new string('a', 10)), "10 ký tự phải hợp lệ");
        Assert.True(await An(new string('a', 500)), "500 ký tự phải hợp lệ");
        Assert.False(await An(new string('a', 9)), "9 ký tự phải bị từ chối");
        Assert.False(await An(new string('a', 501)), "501 ký tự phải bị từ chối");
    }
}

/// <summary>DanhGiaDichVu – bảng 4.400, 4.403, 4.404, 4.405, 4.407.</summary>
public sealed class DanhGiaDichVuTests(MoiTruongKiemThu mt) : CaUC19(mt)
{
    // ---- 4.400 kiemTraDaDanhGia → ReviewService.Save (tìm đánh giá đã có)
    [Fact, Trait("MaCa", "UT-UC19-4.400-KT1")]
    public async Task KiemTraDaDanhGia_KT1()
    {
        var y = DaDung(); DanhGia(DaDung()); await Luu();
        Assert.Null(await Record.ExceptionAsync(() => Lay<ReviewService>().Save(new ServiceReviewInput { BookingId = y.MaYeuCau, Stars = 5, Content = "Rất tốt" })));
    }

    [Fact, Trait("MaCa", "UT-UC19-4.400-KT2")]
    public async Task KiemTraDaDanhGia_KT2()
    {
        var y = DaDung(); var r = DanhGia(y); await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ReviewService>().Save(new ServiceReviewInput { BookingId = y.MaYeuCau, Stars = 2, Content = "Đánh giá thứ hai" }));
        Assert.Equal(409, e.Status);
        Assert.Equal((4, r.NoiDung), ((await Doc(r.MaDanhGia)).SoSao, (await Doc(r.MaDanhGia)).NoiDung));
    }

    // ---- 4.403 taoDanhGia → ReviewService.Save
    [Fact, Trait("MaCa", "UT-UC19-4.403-KT1")]
    public async Task TaoDanhGia_KT1()
    {
        var y = DaDung(); await Luu();
        await Lay<ReviewService>().Save(new ServiceReviewInput { BookingId = y.MaYeuCau, Stars = 5, Content = "  Rất đáng tiền  " });
        var r = Assert.Single(await Db.DanhGiaDichVu.AsNoTracking().Where(x => x.MaYeuCau == y.MaYeuCau).ToListAsync());
        Assert.Equal((5, "Rất đáng tiền", "DaDuyet"), (r.SoSao, r.NoiDung, r.TrangThai));
    }

    [Fact, Trait("MaCa", "UT-UC19-4.403-KT2")]
    public async Task TaoDanhGia_KT2()
    {
        var y = DaDung(); await Luu();
        await GoiRoiHuy(() => Lay<ReviewService>().Save(new ServiceReviewInput { BookingId = y.MaYeuCau, Stars = 5, Content = "Rất đáng tiền" }));
        Assert.Equal(0, await Db.DanhGiaDichVu.CountAsync(x => x.MaYeuCau == y.MaYeuCau));
    }

    // ---- 4.404 kiemTraChuCoSo → ReviewService.Reply (travel.OwnService); 4.405 ghiPhanHoi → Reply
    async Task<ReviewReplyInput> PhanHoi(DanhGiaDichVu r) => new() { Id = r.MaDanhGia, Version = await Rv(r.MaDanhGia), Text = "  Cảm ơn bạn đã ghé  " };

    [Fact, Trait("MaCa", "UT-UC19-4.404-KT1")]
    public async Task KiemTraChuCoSo_KT1()
    {
        var r = DanhGia(DaDung()); await Luu(); DangNhap(TkNcc);
        Assert.Null(await Record.ExceptionAsync(async () => await Lay<ReviewService>().Reply(await PhanHoi(r))));
    }

    [Fact, Trait("MaCa", "UT-UC19-4.404-KT2")]
    public async Task KiemTraChuCoSo_KT2()
    {
        var r = DanhGia(DaDung(dv: D.DichVu(D.NhaCungCap()))); await Luu(); DangNhap(TkNcc);
        var e = await Assert.ThrowsAsync<BusinessException>(async () => await Lay<ReviewService>().Reply(await PhanHoi(r)));
        Assert.Equal(404, e.Status);
        Assert.Null((await Doc(r.MaDanhGia)).PhanHoiNCC);
    }

    [Fact, Trait("MaCa", "UT-UC19-4.405-KT1")]
    public async Task GhiPhanHoi_KT1()
    {
        var r = DanhGia(DaDung()); await Luu(); DangNhap(TkNcc);
        await Lay<ReviewService>().Reply(await PhanHoi(r));
        var sau = await Doc(r.MaDanhGia);
        Assert.Equal(("Cảm ơn bạn đã ghé", "DaDuyet"), (sau.PhanHoiNCC, sau.TrangThaiPhanHoi));
    }

    [Fact, Trait("MaCa", "UT-UC19-4.405-KT2")]
    public async Task GhiPhanHoi_KT2()
    {
        var r = DanhGia(DaDung()); await Luu(); DangNhap(TkNcc); var i = await PhanHoi(r);
        await GoiRoiHuy(() => Lay<ReviewService>().Reply(i));
        Assert.Null((await Doc(r.MaDanhGia)).PhanHoiNCC);
    }

    // ---- 4.407 capNhatHienThi → ReviewService.Moderate
    [Fact, Trait("MaCa", "UT-UC19-4.407-KT1")]
    public async Task CapNhatHienThi_KT1()
    {
        var r = DanhGia(DaDung()); await Luu(); DangNhap(Admin);
        await Lay<ReviewService>().Moderate(new ReviewModerationInput { Id = r.MaDanhGia, Version = await Rv(r.MaDanhGia), Part = "Review", Decision = "An", Reason = "Nội dung quảng cáo" });
        var sau = await Doc(r.MaDanhGia);
        Assert.Equal(("An", "Nội dung quảng cáo"), (sau.TrangThai, sau.LyDoKiemDuyet));
    }

    [Fact, Trait("MaCa", "UT-UC19-4.407-KT2")]
    public async Task CapNhatHienThi_KT2()
    {
        var r = DanhGia(DaDung(), "An", "Lý do cũ"); await Luu(); DangNhap(Admin); // người khác đã ẩn trước
        var truoc = await Doc(r.MaDanhGia);
        try { await Lay<ReviewService>().Moderate(new ReviewModerationInput { Id = r.MaDanhGia, Version = await Rv(r.MaDanhGia), Part = "Review", Decision = "An", Reason = "Lý do mới" }); } catch (BusinessException) { }
        Db.ChangeTracker.Clear();
        var sau = await Doc(r.MaDanhGia);
        Assert.Equal((truoc.TrangThai, truoc.LyDoKiemDuyet, truoc.ThoiDiemCapNhat), (sau.TrangThai, sau.LyDoKiemDuyet, sau.ThoiDiemCapNhat));
    }

    // ---- 4.402 timTheoLuotGui (M5)
    [Fact, Trait("MaCa", "UT-UC19-4.402-KT1")]
    public async Task TimTheoLuotGui_KT1()
    {
        var g = Guid.NewGuid();
        var r = DanhGia(DaDung()); r.MaLuotGui = g; await Luu(); var ma = r.MaDanhGia;
        var dem = await Db.DanhGiaDichVu.CountAsync();
        Assert.Equal(ma, (await Lay<ReviewService>().TimLuotGuiAsync(g))!.MaDanhGia);
        await Lay<ReviewService>().Save(new ServiceReviewInput { BookingId = r.MaYeuCau, Stars = 5, Content = "Gửi lại", SubmissionId = g }); Assert.Equal(4, (await Doc(ma)).SoSao); // không ghi đè bằng lượt gửi trùng
        Assert.Equal(dem, await Db.DanhGiaDichVu.CountAsync()); // không tạo bản ghi mới
    }

    [Fact, Trait("MaCa", "UT-UC19-4.402-KT2")]
    public async Task TimTheoLuotGui_KT2()
    {
        var g = Guid.NewGuid();
        var r = DanhGia(DaDung()); r.MaLuotGui = g; await Luu(); var ma = r.MaDanhGia;
        await DangNhapNguoiKhac();
        Assert.Null(await Lay<ReviewService>().TimLuotGuiAsync(g));
    }

    [Fact, Trait("MaCa", "UT-UC19-4.402-KT3")]
    public async Task TimTheoLuotGui_KT3() => Assert.Null(await Lay<ReviewService>().TimLuotGuiAsync(Guid.NewGuid()));

    async Task DangNhapNguoiKhac() { var b = D.TaiKhoan(); await Luu(); DangNhap(b); }
}
