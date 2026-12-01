using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC03;

public abstract class CaUC03(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!;
    protected long DonVi;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); await Db.SaveChangesAsync(); DangNhap(Khach);
        DonVi = await Db.Set<DonViHanhChinh>().OrderBy(x => x.Id).Select(x => x.Id).FirstAsync();
    }
    protected TraLoi TraLoi(CauHoi c, TaiKhoan tg, bool daXoa = false, int phutTruoc = 0)
    {
        Db.SaveChanges();
        var a = new TraLoi { QuestionId = c.Id, AuthorId = tg.MaTaiKhoan, Body = "Trả lời " + D.Dau, CreatedAt = DateTime.UtcNow.AddMinutes(-phutTruoc), DeletedAt = daXoa ? DateTime.UtcNow : null };
        Db.Add(a);
        return a;
    }
}

/// <summary>HoiDapService.kiemTraNoiDung – bảng 4.185 → QaService.Answer (Require độ dài nội dung).</summary>
public sealed class HoiDapServiceTests(MoiTruongKiemThu mt) : CaUC03(mt)
{
    async Task<CauHoi> CauHoiCuaNguoiKhac() { var c = D.CauHoi(DonVi, D.TaiKhoan()); await Luu(); return c; }
    async Task<bool> HopLe(long cauHoi, string noiDung)
    {
        try { await Lay<QaService>().Answer(cauHoi, noiDung); return true; }
        catch (BusinessException e) when (e.Status == 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC03-4.185-KT1")]
    public async Task KiemTraNoiDung_KT1() => Assert.True(await HopLe((await CauHoiCuaNguoiKhac()).Id, "  Nên đi buổi sáng sớm.  "));

    [Fact, Trait("MaCa", "UT-UC03-4.185-KT2")]
    public async Task KiemTraNoiDung_KT2()
    {
        var c = await CauHoiCuaNguoiKhac();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().Answer(c.Id, "    "));
        Assert.Equal(422, e.Status);
        Assert.Contains("Câu trả lời", e.Message);
    }

    [Fact, Trait("MaCa", "UT-UC03-4.185-KT3")]
    public async Task KiemTraNoiDung_KT3()
    {
        var c = await CauHoiCuaNguoiKhac();
        Assert.True(await HopLe(c.Id, "a"), "1 ký tự phải hợp lệ");
        Assert.True(await HopLe(c.Id, new string('a', 2000)), "2000 ký tự phải hợp lệ");
        Assert.False(await HopLe(c.Id, ""), "0 ký tự phải bị từ chối");
        Assert.False(await HopLe(c.Id, new string('a', 2001)), "2001 ký tự phải bị từ chối");
    }
}

/// <summary>CauHoi – bảng 4.186, 4.189.</summary>
public sealed class CauHoiTests(MoiTruongKiemThu mt) : CaUC03(mt)
{
    Task<int> Dem() => Db.Set<CauHoi>().CountAsync(x => x.AuthorId == Khach.MaTaiKhoan);

    // ---- 4.186 taoCauHoi → QaService.Ask
    [Fact, Trait("MaCa", "UT-UC03-4.186-KT1")]
    public async Task TaoCauHoi_KT1()
    {
        var truoc = await Dem();
        var id = await Lay<QaService>().Ask(DonVi, "  Đi Hồ Gươm buổi tối có đông không?  ", "Chi tiết câu hỏi");
        Assert.Equal(truoc + 1, await Dem());
        var c = await Db.Set<CauHoi>().AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal((DonVi, Khach.MaTaiKhoan, "Đi Hồ Gươm buổi tối có đông không?", "Chi tiết câu hỏi", (DateTime?)null), (c.DonViId, c.AuthorId, c.Title, c.Body, c.DeletedAt));
    }

    [Fact, Trait("MaCa", "UT-UC03-4.186-KT2")]
    public async Task TaoCauHoi_KT2()
    {
        var truoc = await Dem();
        await GoiRoiHuy(() => Lay<QaService>().Ask(DonVi, "Đi Hồ Gươm buổi tối có đông không?", null));
        Assert.Equal(truoc, await Dem());
    }

    // ---- 4.189 layCauHoi → QaService.Answer (DeletedAt == null). Unit gộp: “không tìm thấy” quan sát qua lỗi 404.
    [Fact, Trait("MaCa", "UT-UC03-4.189-KT1")]
    public async Task LayCauHoi_KT1()
    {
        var c = D.CauHoi(DonVi, D.TaiKhoan()); D.CauHoi(DonVi, D.TaiKhoan());
        await Luu();
        await Lay<QaService>().Answer(c.Id, "Câu trả lời hợp lệ");
        Assert.True(await Db.Set<TraLoi>().AnyAsync(a => a.QuestionId == c.Id && a.AuthorId == Khach.MaTaiKhoan));
        var chiTiet = await Lay<QaService>().Detail(c.Id);
        Assert.Equal((c.Id, c.Title, c.DonViId), (chiTiet.Question.Id, chiTiet.Question.Title, chiTiet.Question.DonViId));
    }

    [Fact, Trait("MaCa", "UT-UC03-4.189-KT2")]
    public async Task LayCauHoi_KT2()
    {
        var c = D.CauHoi(DonVi, D.TaiKhoan(), daXoa: true);
        await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().Answer(c.Id, "Câu trả lời hợp lệ"));
        Assert.Equal(404, e.Status);
        Assert.False(await Db.Set<TraLoi>().AnyAsync(a => a.QuestionId == c.Id));
    }

    [Fact, Trait("MaCa", "UT-UC03-4.189-KT3")]
    public async Task LayCauHoi_KT3()
    {
        var ma = (await Db.Set<CauHoi>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().Answer(ma, "Câu trả lời hợp lệ"));
        Assert.Equal(404, e.Status);
    }
}

/// <summary>TraLoi – bảng 4.187, 4.192.</summary>
public sealed class TraLoiTests(MoiTruongKiemThu mt) : CaUC03(mt)
{
    // ---- 4.187 layTheoCauHoi → QaService.Detail
    [Fact, Trait("MaCa", "UT-UC03-4.187-KT1")]
    public async Task LayTheoCauHoi_KT1()
    {
        var c = D.CauHoi(DonVi, D.TaiKhoan());
        var a = TraLoi(c, D.TaiKhoan(), phutTruoc: 20); await Db.SaveChangesAsync(); var b = TraLoi(c, D.TaiKhoan(), phutTruoc: 5);
        await Luu();
        var kq = await Lay<QaService>().Detail(c.Id);
        Assert.Equal(new[] { a.Id, b.Id }, kq.Answers.Select(x => x.Answer.Id)); // ThoiDiemTao tăng dần
    }

    [Fact, Trait("MaCa", "UT-UC03-4.187-KT2")]
    public async Task LayTheoCauHoi_KT2()
    {
        var c = D.CauHoi(DonVi, D.TaiKhoan()); var khac = D.CauHoi(DonVi, D.TaiKhoan());
        var doiChung = TraLoi(c, D.TaiKhoan()); TraLoi(c, D.TaiKhoan(), daXoa: true); TraLoi(khac, D.TaiKhoan());
        await Luu();
        var kq = await Lay<QaService>().Detail(c.Id);
        Assert.Equal(new[] { doiChung.Id }, kq.Answers.Select(x => x.Answer.Id));
    }

    [Fact, Trait("MaCa", "UT-UC03-4.187-KT3")]
    public async Task LayTheoCauHoi_KT3()
    {
        var c = D.CauHoi(DonVi, D.TaiKhoan());
        await Luu();
        Assert.Empty((await Lay<QaService>().Detail(c.Id)).Answers);
    }

    // ---- 4.192 taoTraLoi → QaService.Answer
    [Fact, Trait("MaCa", "UT-UC03-4.192-KT1")]
    public async Task TaoTraLoi_KT1()
    {
        var c = D.CauHoi(DonVi, D.TaiKhoan());
        await Luu();
        await Lay<QaService>().Answer(c.Id, "  Nên đi buổi sáng.  ");
        var ds = await Db.Set<TraLoi>().AsNoTracking().Where(a => a.QuestionId == c.Id).ToListAsync();
        var moi = Assert.Single(ds);
        Assert.Equal((Khach.MaTaiKhoan, "Nên đi buổi sáng.", (DateTime?)null), (moi.AuthorId, moi.Body, moi.DeletedAt));
    }

    [Fact, Trait("MaCa", "UT-UC03-4.192-KT2")]
    public async Task TaoTraLoi_KT2()
    {
        var c = D.CauHoi(DonVi, D.TaiKhoan());
        await Luu();
        await GoiRoiHuy(() => Lay<QaService>().Answer(c.Id, "Nên đi buổi sáng."));
        Assert.Equal(0, await Db.Set<TraLoi>().CountAsync(a => a.QuestionId == c.Id));
    }
}

/// <summary>BaiKinhNghiem.taoBai – bảng 4.188 → DiscoveryService.Experience.</summary>
public sealed class BaiKinhNghiemTests(MoiTruongKiemThu mt) : CaUC03(mt)
{
    DiscoveryCommand Bai(long muc) => new() { EntryId = muc, Name = "Kinh nghiệm " + D.Dau, Body = "Đường dễ đi, nên đến sớm.", Topics = "Access,Parking", VisitedOn = new DateOnly(2026, 10, 1), Rating = 5, SubmissionId = Guid.NewGuid() };
    Task<int> Dem() => Db.Set<DiscoveryExperience>().CountAsync(x => x.OwnerId == Khach.MaTaiKhoan);

    [Fact, Trait("MaCa", "UT-UC03-4.188-KT1")]
    public async Task TaoBai_KT1()
    {
        var muc = D.MucTraCuu(kind: "Guide"); await Luu();
        var truoc = await Dem(); var i = Bai(muc.Id);
        await Lay<DiscoveryService>().Experience(i);
        Assert.Equal(truoc + 1, await Dem());
        var x = await Db.Set<DiscoveryExperience>().AsNoTracking().SingleAsync(y => y.SubmissionId == i.SubmissionId);
        Assert.Equal((muc.Id, i.Name, i.Body, i.VisitedOn!.Value, "Pending", "Access,Parking", 5), (x.EntryId, x.Title, x.Body, x.VisitedOn, x.Status, x.Topics, x.Rating));
    }

    [Fact, Trait("MaCa", "UT-UC03-4.188-KT2")]
    public async Task TaoBai_KT2()
    {
        var muc = D.MucTraCuu(kind: "Guide"); await Luu();
        var truoc = await Dem();
        await GoiRoiHuy(() => Lay<DiscoveryService>().Experience(Bai(muc.Id)));
        Assert.Equal(truoc, await Dem());
    }
}

/// <summary>CoSoDichVu.kiemTraChuCoSo – bảng 4.190 → QaService.OwnBranch (private), quan sát qua WrongInfoPage.</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaUC03(mt)
{
    [Fact, Trait("MaCa", "UT-UC03-4.190-KT1")]
    public async Task KiemTraChuCoSo_KT1()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); var ncc = D.NhaCungCap(taiKhoan: tk); var cs = D.CoSo(ncc);
        await Luu(); DangNhap(tk);
        var (b, _) = await Lay<QaService>().WrongInfoPage(cs.Id);
        Assert.Equal(cs.Id, b.Id);
    }

    [Fact, Trait("MaCa", "UT-UC03-4.190-KT2")]
    public async Task KiemTraChuCoSo_KT2()
    {
        var tk = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); D.NhaCungCap(taiKhoan: tk); var csNguoiKhac = D.CoSo(D.NhaCungCap());
        await Luu(); DangNhap(tk);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<QaService>().WrongInfoPage(csNguoiKhac.Id));
        Assert.Equal(404, e.Status);
    }
}

/// <summary>NhaCungCapDichVu.kiemTraQuyenHoatDong – bảng 4.191 → DangKyService.DangHoatDong (INhaCungCap).</summary>
public sealed class NhaCungCapDichVuTests(MoiTruongKiemThu mt) : CaUC03(mt)
{
    [Fact, Trait("MaCa", "UT-UC03-4.191-KT1")]
    public async Task KiemTraQuyenHoatDong_KT1()
    {
        var p = D.NhaCungCap(); await Luu();
        Assert.True(await Lay<INhaCungCap>().DangHoatDong(p.MaNhaCungCap));
    }

    [Fact, Trait("MaCa", "UT-UC03-4.191-KT2")]
    public async Task KiemTraQuyenHoatDong_KT2()
    {
        var tamDinhChi = D.NhaCungCap(quyen: TrangThaiQuyenHoatDong.TamDinhChi);
        var chuaXacMinh = D.NhaCungCap(xacMinh: TrangThaiXacMinh.ChoXacMinh);
        var tkNgung = D.NhaCungCap(taiKhoan: D.TaiKhoan(VaiTro.NHA_CUNG_CAP, TrangThaiTaiKhoan.DaNgung));
        await Luu();
        Assert.False(await Lay<INhaCungCap>().DangHoatDong(tamDinhChi.MaNhaCungCap));
        Assert.False(await Lay<INhaCungCap>().DangHoatDong(chuaXacMinh.MaNhaCungCap));
        Assert.False(await Lay<INhaCungCap>().DangHoatDong(tkNgung.MaNhaCungCap));
    }
}

/// <summary>ThongBao.taoThongBao – bảng 4.193 → ThongBaoService.Tao.</summary>
public sealed class ThongBaoTests(MoiTruongKiemThu mt) : CaUC03(mt)
{
    Task<int> Dem() => Db.ThongBao.CountAsync(x => x.MaNguoiNhan == Khach.MaTaiKhoan);

    [Fact, Trait("MaCa", "UT-UC03-4.193-KT1")]
    public async Task TaoThongBao_KT1()
    {
        var truoc = await Dem();
        Lay<IThongBaoService>().Tao(Khach.MaTaiKhoan, "KiemThu", "Nội dung " + D.Dau, "/thong-bao");
        await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        Assert.Equal(truoc + 1, await Dem());
        var n = await Db.ThongBao.AsNoTracking().SingleAsync(x => x.MaNguoiNhan == Khach.MaTaiKhoan && x.NoiDung == "Nội dung " + D.Dau);
        Assert.Equal(("KiemThu", "/thong-bao", false), (n.LoaiThongBao, n.DuongDan, n.DaDoc));
        Assert.True((DateTime.UtcNow - n.ThoiDiemTao).Duration() < TimeSpan.FromMinutes(5));
    }

    [Fact, Trait("MaCa", "UT-UC03-4.193-KT2")]
    public async Task TaoThongBao_KT2()
    {
        var truoc = await Dem();
        await GoiRoiHuy(async () => Lay<IThongBaoService>().Tao(Khach.MaTaiKhoan, "KiemThu", "Nội dung", "/thong-bao"));
        Assert.Equal(truoc, await Dem());
    }
}
