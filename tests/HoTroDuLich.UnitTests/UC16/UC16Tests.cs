using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC16;

/// <summary>UC16 – quản trị viên xét duyệt bản cập nhật dịch vụ và cơ sở.</summary>
public abstract class CaUC16(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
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
    protected BanCapNhatDichVu BanDv(DichVuDuLich dv, int so = 2, TrangThaiDuyet tt = TrangThaiDuyet.ChoDuyet, int phutTruoc = 0)
    {
        Db.SaveChanges();
        var v = new BanCapNhatDichVu { MaDichVu = dv.MaDichVu, SoPhienBan = so, TenDichVu = "Bản mới " + D.Dau, LoaiDichVu = dv.LoaiDichVu, KhuVucPhucVu = dv.KhuVucPhucVu, GiaThamKhao = 650_000, DonViGia = "đêm", MoTa = "Mô tả bản mới", TrangThaiDuyet = tt, ThoiDiemGui = DateTime.UtcNow.AddMinutes(-phutTruoc), ThoiDiemDuyet = tt == TrangThaiDuyet.ChoDuyet ? null : DateTime.UtcNow, MaAdminDuyet = tt == TrangThaiDuyet.ChoDuyet ? null : Admin.MaTaiKhoan, LyDo = tt is TrangThaiDuyet.TuChoi or TrangThaiDuyet.CanSua ? "Thiếu ảnh" : null };
        Db.Add(v);
        return v;
    }
    protected BanCapNhatCoSo BanCs(CoSoDichVu cs, int so = 2, string tt = "Pending")
    {
        Db.SaveChanges();
        var r = new BanCapNhatCoSo { BranchId = cs.Id, Number = so, Name = "Cơ sở bản mới " + D.Dau, Type = cs.Type, Region = cs.Region, Address = "Số 9 đường mới", Hours = "06:00 – 23:00", LocationSource = "Provider", Status = tt, OwnershipEvidence = "Giấy phép", SubmittedAt = DateTime.UtcNow };
        Db.Add(r);
        return r;
    }
}

/// <summary>BanCapNhat – bảng 4.353, 4.354.</summary>
public sealed class BanCapNhatTests(MoiTruongKiemThu mt) : CaUC16(mt)
{
    async Task<List<long>> HangDoi(params long[] cuaCa) => (await Lay<IXetDuyetDichVuService>().LayHangDoiAsync()).Where(x => cuaCa.Length == 0 || cuaCa.Contains(x.MaBanCapNhat)).Select(x => x.MaBanCapNhat).ToList();

    [Fact, Trait("MaCa", "UT-UC16-4.353-KT1")]
    public async Task LayChoDuyet_KT1()
    {
        var dv = D.DichVu(Ncc); var moi = BanDv(dv, 2, phutTruoc: 1); var cu = BanDv(D.DichVu(Ncc), 2, phutTruoc: 30); await Luu();
        Assert.Equal(new[] { cu.MaBanCapNhat, moi.MaBanCapNhat }, await HangDoi(cu.MaBanCapNhat, moi.MaBanCapNhat)); // gửi trước xét trước
    }

    [Fact, Trait("MaCa", "UT-UC16-4.353-KT2")]
    public async Task LayChoDuyet_KT2()
    {
        var doiChung = BanDv(D.DichVu(Ncc)); var daDuyet = BanDv(D.DichVu(Ncc), tt: TrangThaiDuyet.DaDuyet); var tuChoi = BanDv(D.DichVu(Ncc), tt: TrangThaiDuyet.TuChoi); await Luu();
        Assert.Equal(new[] { doiChung.MaBanCapNhat }, await HangDoi(doiChung.MaBanCapNhat, daDuyet.MaBanCapNhat, tuChoi.MaBanCapNhat));
    }

    [Fact, Trait("MaCa", "UT-UC16-4.353-KT3")]
    public async Task LayChoDuyet_KT3()
    {
        await Db.BanCapNhatDichVu.Where(x => x.TrangThaiDuyet == TrangThaiDuyet.ChoDuyet).ExecuteUpdateAsync(u => u.SetProperty(x => x.TrangThaiDuyet, TrangThaiDuyet.CanSua).SetProperty(x => x.LyDo, "x").SetProperty(x => x.ThoiDiemDuyet, DateTime.UtcNow));
        Assert.Empty(await HangDoi());
    }

    [Fact, Trait("MaCa", "UT-UC16-4.354-KT1")]
    public async Task LayChiTiet_KT1()
    {
        var dv = D.DichVu(Ncc); var v = BanDv(dv); BanDv(D.DichVu(Ncc)); await Luu();
        var (ban, hienTai, ncc) = (await Lay<IXetDuyetDichVuService>().XemNoiDungAsync(v.MaBanCapNhat))!.Value;
        Assert.Equal((v.MaBanCapNhat, v.TenDichVu, v.MoTa, 650_000m, dv.MaDichVu, Ncc.MaNhaCungCap), (ban.MaBanCapNhat, ban.TenDichVu, ban.MoTa, ban.GiaThamKhao!.Value, hienTai.MaDichVu, ncc.MaNhaCungCap));
    }

    [Fact, Trait("MaCa", "UT-UC16-4.354-KT2")]
    public async Task LayChiTiet_KT2()
    {
        var v = BanDv(D.DichVu(Ncc)); await Luu(); DangNhap(TkNcc); // không phải quản trị viên
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IXetDuyetDichVuService>().XemNoiDungAsync(v.MaBanCapNhat));
        Assert.Equal(403, e.Status);
    }

    [Fact, Trait("MaCa", "UT-UC16-4.354-KT3")]
    public async Task LayChiTiet_KT3()
    {
        var ma = (await Db.BanCapNhatDichVu.MaxAsync(x => (long?)x.MaBanCapNhat) ?? 0) + 1000;
        Assert.Null(await Record.ExceptionAsync(() => Lay<IXetDuyetDichVuService>().XemNoiDungAsync(ma)));
    }
}

/// <summary>CoSoDichVu – bảng 4.355, 4.357.</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaUC16(mt)
{
    [Fact, Trait("MaCa", "UT-UC16-4.355-KT1")]
    public async Task LayBanDangCongBo_KT1()
    {
        var cs = D.CoSo(Ncc); D.CoSo(Ncc); await Db.SaveChangesAsync(); cs.Hours = "07:00 – 21:00"; var r = BanCs(cs); await Luu();
        var kq = await Lay<BranchService>().ReviewPage(r.Id);
        Assert.Equal((cs.Id, cs.Name, "07:00 – 21:00", (int?)1), (kq.Current.Id, kq.Current.Name, kq.Current.Hours, kq.Current.PublishedVersion));
    }

    [Fact, Trait("MaCa", "UT-UC16-4.355-KT2")]
    public async Task LayBanDangCongBo_KT2()
    {
        var r = BanCs(D.CoSo(Ncc)); await Luu(); DangNhap(TkNcc);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<BranchService>().ReviewPage(r.Id));
        Assert.Equal(403, e.Status);
    }

    [Fact, Trait("MaCa", "UT-UC16-4.355-KT3")]
    public async Task LayBanDangCongBo_KT3()
    {
        var ma = (await Db.Set<BanCapNhatCoSo>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<BranchService>().ReviewPage(ma));
        Assert.Equal(404, e.Status);
    }

    // ---- 4.357 apDungBan → BranchService.Review (nhánh Approved)
    async Task<(CoSoDichVu Cs, CommandInput I)> Duyet()
    {
        var cs = D.CoSo(Ncc); var r = BanCs(cs); await Luu();
        var rv = NghiepVuService.Token((await Db.Set<BanCapNhatCoSo>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).RowVersion);
        return (cs, new CommandInput { Id = r.Id, Version = rv, Decision = "Approved" });
    }
    Task<CoSoDichVu> Doc(long id) => Db.Set<CoSoDichVu>().AsNoTracking().SingleAsync(x => x.Id == id);

    [Fact, Trait("MaCa", "UT-UC16-4.357-KT1")]
    public async Task ApDungBan_KT1()
    {
        var (cs, i) = await Duyet();
        await Lay<BranchService>().Review(i);
        var sau = await Doc(cs.Id);
        Assert.Equal(("Cơ sở bản mới " + D.Dau, "Số 9 đường mới", "06:00 – 23:00", (int?)2, "Approved"), (sau.Name, sau.Address, sau.Hours, sau.PublishedVersion, sau.Status));
    }

    [Fact, Trait("MaCa", "UT-UC16-4.357-KT2")]
    public async Task ApDungBan_KT2()
    {
        var (cs, i) = await Duyet(); var truoc = await Doc(cs.Id);
        await GoiRoiHuy(() => Lay<BranchService>().Review(i));
        var sau = await Doc(cs.Id);
        Assert.Equal((truoc.Name, truoc.Address, truoc.Hours, truoc.PublishedVersion), (sau.Name, sau.Address, sau.Hours, sau.PublishedVersion));
    }
}

/// <summary>DichVuDuLich – bảng 4.356, 4.358.</summary>
public sealed class DichVuDuLichTests(MoiTruongKiemThu mt) : CaUC16(mt)
{
    [Fact, Trait("MaCa", "UT-UC16-4.356-KT1")]
    public async Task LayBanDangCongBo_KT1()
    {
        var dv = D.DichVu(Ncc); D.DichVu(Ncc); var v = BanDv(dv); await Luu();
        var (_, hienTai, _) = (await Lay<IXetDuyetDichVuService>().XemNoiDungAsync(v.MaBanCapNhat))!.Value;
        Assert.Equal((dv.MaDichVu, dv.TenDichVu, 500_000m, (int?)1), (hienTai.MaDichVu, hienTai.TenDichVu, hienTai.GiaThamKhao!.Value, hienTai.PhienBanCongBo));
    }

    [Fact, Trait("MaCa", "UT-UC16-4.356-KT2")]
    public async Task LayBanDangCongBo_KT2()
    {
        var v = BanDv(D.DichVu(Ncc)); await Luu(); DangNhap(TkNcc);
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<IXetDuyetDichVuService>().XemNoiDungAsync(v.MaBanCapNhat));
        Assert.Equal(403, e.Status);
    }

    [Fact, Trait("MaCa", "UT-UC16-4.356-KT3")]
    public async Task LayBanDangCongBo_KT3()
    {
        var ma = (await Db.BanCapNhatDichVu.MaxAsync(x => (long?)x.MaBanCapNhat) ?? 0) + 1000;
        Assert.Null(await Lay<IXetDuyetDichVuService>().XemNoiDungAsync(ma)); // rỗng: trả null, không ném ngoại lệ
    }

    // ---- 4.358 apDungBan → QuanLyDichVuService.CongBo
    Task<DichVuDuLich> Doc(long id) => Db.DichVuDuLich.AsNoTracking().SingleAsync(x => x.MaDichVu == id);

    [Fact, Trait("MaCa", "UT-UC16-4.358-KT1")]
    public async Task ApDungBan_KT1()
    {
        var dv = D.DichVu(Ncc); var v = BanDv(dv, 3); await Luu();
        var ban = await Db.BanCapNhatDichVu.AsNoTracking().SingleAsync(x => x.MaBanCapNhat == v.MaBanCapNhat);
        await Lay<IDichVu>().CongBo(dv.MaDichVu, ban); await Db.SaveChangesAsync(); Db.ChangeTracker.Clear();
        var sau = await Doc(dv.MaDichVu);
        Assert.Equal(("Bản mới " + D.Dau, "Mô tả bản mới", (decimal?)650_000, (int?)3, TrangThaiCongBo.DaDuyet, TrangThaiTiepNhan.TiepNhan), (sau.TenDichVu, sau.MoTa, sau.GiaThamKhao, sau.PhienBanCongBo, sau.TrangThaiCongBo, sau.TrangThaiTiepNhan));
    }

    [Fact, Trait("MaCa", "UT-UC16-4.358-KT2")]
    public async Task ApDungBan_KT2()
    {
        var dv = D.DichVu(Ncc); var v = BanDv(dv, 3); await Luu();
        var ban = await Db.BanCapNhatDichVu.AsNoTracking().SingleAsync(x => x.MaBanCapNhat == v.MaBanCapNhat);
        await GoiRoiHuy(() => Lay<IDichVu>().CongBo(dv.MaDichVu, ban));
        var sau = await Doc(dv.MaDichVu);
        Assert.Equal((dv.TenDichVu, (int?)1), (sau.TenDichVu, sau.PhienBanCongBo));
    }
}

/// <summary>HoSoXacMinhNhaCungCap – bảng 4.359, 4.361.</summary>
public sealed class HoSoXacMinhNhaCungCapTests(MoiTruongKiemThu mt) : CaUC16(mt)
{
    HoSoXacMinhNhaCungCap HoSo(NhaCungCapDichVu p, TrangThaiHoSoXacMinh tt = TrangThaiHoSoXacMinh.ChoXacMinh)
    {
        Db.SaveChanges();
        var h = new HoSoXacMinhNhaCungCap { MaNhaCungCap = p.MaNhaCungCap, NoiDungDangKy = "Đăng ký", NguoiDaiDien = "Đại diện", TrangThaiXuLy = tt };
        Db.Add(h);
        return h;
    }

    // ---- 4.359 kiemTraDangCho → BranchService.Review (ChoXacMinh hoặc CanBoSung)
    async Task<(NhaCungCapDichVu P, HoSoXacMinhNhaCungCap H, CommandInput I)> CoSoDauTien(TrangThaiXacMinh xm, TrangThaiHoSoXacMinh hs)
    {
        var p = D.NhaCungCap(xacMinh: xm); var h = HoSo(p, hs); var cs = D.CoSo(p, trangThai: "Pending", phienBan: null); var r = BanCs(cs, 1); await Luu();
        var rv = NghiepVuService.Token((await Db.Set<BanCapNhatCoSo>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).RowVersion);
        return (p, h, new CommandInput { Id = r.Id, Version = rv, Decision = "Approved" });
    }

    [Fact, Trait("MaCa", "UT-UC16-4.359-KT1")]
    public async Task KiemTraDangCho_KT1()
    {
        var (p, h, i) = await CoSoDauTien(TrangThaiXacMinh.ChoXacMinh, TrangThaiHoSoXacMinh.ChoXacMinh);
        await Lay<BranchService>().Review(i);
        Assert.Equal(TrangThaiXacMinh.DaXacMinh, (await Db.NhaCungCapDichVu.AsNoTracking().SingleAsync(x => x.MaNhaCungCap == p.MaNhaCungCap)).TrangThaiXacMinh);
        Assert.Equal(TrangThaiHoSoXacMinh.DaXacMinh, (await Db.HoSoXacMinhNhaCungCap.AsNoTracking().SingleAsync(x => x.MaHoSo == h.MaHoSo)).TrangThaiXuLy);
    }

    [Fact, Trait("MaCa", "UT-UC16-4.359-KT2")]
    public async Task KiemTraDangCho_KT2()
    {
        var (p, h, i) = await CoSoDauTien(TrangThaiXacMinh.TuChoi, TrangThaiHoSoXacMinh.TuChoi);
        await Assert.ThrowsAsync<BusinessException>(() => Lay<BranchService>().Review(i));
        Assert.Equal(TrangThaiXacMinh.TuChoi, (await Db.NhaCungCapDichVu.AsNoTracking().SingleAsync(x => x.MaNhaCungCap == p.MaNhaCungCap)).TrangThaiXacMinh);
        Assert.Equal(TrangThaiHoSoXacMinh.TuChoi, (await Db.HoSoXacMinhNhaCungCap.AsNoTracking().SingleAsync(x => x.MaHoSo == h.MaHoSo)).TrangThaiXuLy);
    }

    // ---- 4.361 capNhatTrangThai → DangKyService.CapNhatTrangThai
    async Task<(TrangThaiHoSoXacMinh Truoc, TrangThaiHoSoXacMinh Sau)> Doi(TrangThaiHoSoXacMinh tu, TrangThaiHoSoXacMinh sang)
    {
        var h = HoSo(D.NhaCungCap(xacMinh: TrangThaiXacMinh.ChoXacMinh), tu); await Luu();
        try { await Lay<IHoSoXacMinh>().CapNhatTrangThai(h.MaHoSo, sang); await Db.SaveChangesAsync(); } catch (Exception) { Db.ChangeTracker.Clear(); }
        Db.ChangeTracker.Clear();
        return (tu, (await Db.HoSoXacMinhNhaCungCap.AsNoTracking().SingleAsync(x => x.MaHoSo == h.MaHoSo)).TrangThaiXuLy);
    }

    [Fact, Trait("MaCa", "UT-UC16-4.361-KT1")]
    public async Task CapNhatTrangThai_KT1() => Assert.Equal(TrangThaiHoSoXacMinh.CanBoSung, (await Doi(TrangThaiHoSoXacMinh.ChoXacMinh, TrangThaiHoSoXacMinh.CanBoSung)).Sau);

    [Fact, Trait("MaCa", "UT-UC16-4.361-KT2")]
    public async Task CapNhatTrangThai_KT2() => Assert.Equal(TrangThaiHoSoXacMinh.DaXacMinh, (await Doi(TrangThaiHoSoXacMinh.DaXacMinh, TrangThaiHoSoXacMinh.CanBoSung)).Sau);

    [Fact, Trait("MaCa", "UT-UC16-4.361-KT3")]
    public void CapNhatTrangThai_KT3()
    {
        var p = typeof(IHoSoXacMinh).GetMethod("CapNhatTrangThai")!.GetParameters();
        Assert.Contains(p, x => x.Name!.Contains("phien", StringComparison.OrdinalIgnoreCase) || x.Name.Contains("version", StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>NhaCungCapDichVu.capNhatTrangThaiXacMinh – bảng 4.362 → DangKyService.CapNhatTrangThaiXacMinh.</summary>
public sealed class NhaCungCapDichVuTests(MoiTruongKiemThu mt) : CaUC16(mt)
{
    [Fact, Trait("MaCa", "UT-UC16-4.362-KT1")]
    public async Task CapNhatTrangThaiXacMinh_KT1()
    {
        var p = D.NhaCungCap(xacMinh: TrangThaiXacMinh.ChoXacMinh); await Luu();
        await Lay<INhaCungCap>().CapNhatTrangThaiXacMinh(p.MaNhaCungCap, TrangThaiXacMinh.CanBoSung); await Luu();
        var sau = await Db.NhaCungCapDichVu.AsNoTracking().SingleAsync(x => x.MaNhaCungCap == p.MaNhaCungCap);
        Assert.Equal((TrangThaiXacMinh.CanBoSung, (TrangThaiQuyenHoatDong?)null, p.TenDonVi), (sau.TrangThaiXacMinh, sau.TrangThaiQuyenHoatDong, sau.TenDonVi));
    }

    [Fact, Trait("MaCa", "UT-UC16-4.362-KT2")]
    public async Task CapNhatTrangThaiXacMinh_KT2()
    {
        var p = D.NhaCungCap(xacMinh: TrangThaiXacMinh.ChoXacMinh); await Luu();
        await GoiRoiHuy(() => Lay<INhaCungCap>().CapNhatTrangThaiXacMinh(p.MaNhaCungCap, TrangThaiXacMinh.CanBoSung));
        Assert.Equal(TrangThaiXacMinh.ChoXacMinh, (await Db.NhaCungCapDichVu.AsNoTracking().SingleAsync(x => x.MaNhaCungCap == p.MaNhaCungCap)).TrangThaiXacMinh);
    }
}

/// <summary>XetDuyetService.kiemTraLyDo – bảng 4.363 → XetDuyetDichVuService.DuyetAsync (lý do từ chối).</summary>
public sealed class XetDuyetServiceTests(MoiTruongKiemThu mt) : CaUC16(mt)
{
    async Task<bool> TuChoiVoi(string lyDo)
    {
        var v = BanDv(D.DichVu(Ncc)); await Luu();
        try { await Lay<IXetDuyetDichVuService>().DuyetAsync(new CommandInput { Id = v.MaBanCapNhat, Version = v.SoPhienBan.ToString(), Decision = "TuChoi", Reason = lyDo }); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC16-4.363-KT1")] public async Task KiemTraLyDo_KT1() => Assert.True(await TuChoiVoi("Ảnh minh họa không đúng dịch vụ"));
    [Fact, Trait("MaCa", "UT-UC16-4.363-KT2")] public async Task KiemTraLyDo_KT2() => Assert.False(await TuChoiVoi("   "));

    [Fact, Trait("MaCa", "UT-UC16-4.363-KT3")]
    public async Task KiemTraLyDo_KT3()
    {
        Assert.True(await TuChoiVoi(new string('a', 10)), "10 ký tự phải hợp lệ");
        Assert.True(await TuChoiVoi(new string('a', 500)), "500 ký tự phải hợp lệ");
        Assert.False(await TuChoiVoi(new string('a', 9)), "9 ký tự phải bị từ chối");
        Assert.False(await TuChoiVoi(new string('a', 501)), "501 ký tự phải bị từ chối");
    }
}

/// <summary>QuyetDinhXacMinh.taoQuyetDinh – bảng 4.360 → XacMinhNhaCungCapService.TaoQuyetDinhAsync.</summary>
public sealed class QuyetDinhXacMinhTests(MoiTruongKiemThu mt) : CaUC16(mt)
{
    async Task<HoSoXacMinhNhaCungCap> HoSo()
    {
        var h = new HoSoXacMinhNhaCungCap { MaNhaCungCap = Ncc.MaNhaCungCap, NoiDungDangKy = "Đăng ký " + D.Dau, NguoiDaiDien = "Người đại diện", TrangThaiXuLy = TrangThaiHoSoXacMinh.DaXacMinh };
        Db.Add(h); await Luu();
        return h;
    }
    Task<int> Dem(long hoSo) => Db.QuyetDinhXacMinh.CountAsync(x => x.MaHoSo == hoSo);

    [Fact, Trait("MaCa", "UT-UC16-4.360-KT1")]
    public async Task TaoQuyetDinh_KT1()
    {
        var h = await HoSo(); var truoc = await Dem(h.MaHoSo); var bayGio = Lay<IDongHo>().BayGioUtc;
        await Lay<IXacMinhNhaCungCapService>().TaoQuyetDinhAsync(h.MaHoSo, KetQuaXacMinh.CanBoSung, "  Thiếu giấy phép kinh doanh  "); await Luu();
        Assert.Equal(truoc + 1, await Dem(h.MaHoSo));
        var q = await Db.QuyetDinhXacMinh.AsNoTracking().Where(x => x.MaHoSo == h.MaHoSo).OrderByDescending(x => x.MaQuyetDinh).FirstAsync();
        Assert.Equal((1, KetQuaXacMinh.CanBoSung, "Thiếu giấy phép kinh doanh", h.MaHoSo, Admin.MaTaiKhoan), (q.LanXuLy, q.KetQua, q.LyDo, q.MaHoSo, q.MaAdminDuyet));
        Assert.True(Math.Abs((q.ThoiDiemDuyet - bayGio).TotalSeconds) < 5);
        await Lay<IXacMinhNhaCungCapService>().TaoQuyetDinhAsync(h.MaHoSo, KetQuaXacMinh.DaXacMinh, null); await Luu();
        Assert.Equal(2, (await Db.QuyetDinhXacMinh.AsNoTracking().Where(x => x.MaHoSo == h.MaHoSo).OrderByDescending(x => x.MaQuyetDinh).FirstAsync()).LanXuLy); // lần xử lý kế tiếp
    }

    [Fact, Trait("MaCa", "UT-UC16-4.360-KT2")]
    public async Task TaoQuyetDinh_KT2()
    {
        var h = await HoSo(); var truoc = await Dem(h.MaHoSo);
        await GoiRoiHuy(async () => { await Lay<IXacMinhNhaCungCapService>().TaoQuyetDinhAsync(h.MaHoSo, KetQuaXacMinh.TuChoi, "Hồ sơ không hợp lệ"); await Db.SaveChangesAsync(); });
        Db.ChangeTracker.Clear();
        Assert.Equal(truoc, await Dem(h.MaHoSo));
    }
}
