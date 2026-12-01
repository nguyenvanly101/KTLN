using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC14;

/// <summary>UC14 – nhà cung cấp quản lý cơ sở: tạo, gửi duyệt, cập nhật vận hành, đăng tin.</summary>
public abstract class CaUC14(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan TkNcc = null!, Admin = null!;
    protected NhaCungCapDichVu Ncc = null!;
    protected long DonVi;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        TkNcc = D.TaiKhoan(VaiTro.NHA_CUNG_CAP); Admin = D.TaiKhoan(VaiTro.QUAN_TRI_VIEN); Ncc = D.NhaCungCap(taiKhoan: TkNcc); await Luu(); DangNhap(TkNcc);
        // xã/phường của hệ địa giới đang dùng; đi qua IX_DonViHanhChinh_Folded, không đọc cột Boundary
        DonVi = await Db.Set<DonViHanhChinh>().Where(u => u.Regime == "Cu" && u.Level == 3 && u.Status == "Active").Select(u => u.Id).FirstAsync();
    }
    protected BranchInput Moi() => new()
    {
        Name = "  Quán " + D.Dau + "  ", Address = "  12 Lê Lợi  ", Type = "AnUong", DonViId = DonVi, Latitude = 21.0285m, Longitude = 105.8542m, LocationSource = "Provider", ConfirmLocation = true,
        Operation = "Submit", OwnershipRole = "Chủ quán", OwnershipEvidence = "Giấy phép kinh doanh số 123", Hours = "07:00 – 22:00",
    };
    protected static IFormFile Anh(string ten, byte[] noiDung) => new FormFile(new MemoryStream(noiDung), 0, noiDung.Length, "Photos", ten) { Headers = new HeaderDictionary(), ContentType = "image/png" };
    protected static readonly byte[] Png = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13, 73, 72, 68, 82];
    protected Task<int> DemCoSo() => Db.Set<CoSoDichVu>().CountAsync(x => x.ProviderId == Ncc.MaNhaCungCap);
    protected async Task<(CoSoDichVu Cs, BranchInput I)> SuaGio()
    {
        var cs = D.CoSo(Ncc, viDo: 21.03m, kinhDo: 105.85m); await Db.SaveChangesAsync(); cs.DonViId = DonVi; cs.Region = await Lay<DiaGioiService>().PathText(DonVi); await Luu();
        var i = (await Lay<BranchService>().EditPage(cs.Id)).Input;
        i.Hours = "06:30 – 22:00"; i.Operation = "Submit"; i.OwnershipRole = "Chủ cơ sở"; i.OwnershipEvidence = "Giấy phép kinh doanh"; i.ConfirmLocation = true;
        return (cs, i);
    }
}

/// <summary>QuanLyCoSoService.kiemTraBatBuoc – bảng 4.335 → BranchService.Save (khối kiểm tra).</summary>
public sealed class QuanLyCoSoServiceTests(MoiTruongKiemThu mt) : CaUC14(mt)
{
    async Task<bool> Gui(Action<BranchInput> sua)
    {
        var i = Moi(); sua(i);
        try { await Lay<BranchService>().Save(i); Db.ChangeTracker.Clear(); return true; }
        catch (BusinessException e) when (e.Status is 400 or 422) { return false; }
    }

    [Fact, Trait("MaCa", "UT-UC14-4.335-KT1")] public async Task KiemTraBatBuoc_KT1() => Assert.True(await Gui(i => i.Photos = [Anh("mat-tien.png", Png)]));

    [Fact, Trait("MaCa", "UT-UC14-4.335-KT2")]
    public async Task KiemTraBatBuoc_KT2()
    {
        Assert.False(await Gui(i => i.Name = "   "), "thiếu tên");
        Assert.False(await Gui(i => i.Address = ""), "thiếu địa chỉ");
        Assert.False(await Gui(i => i.Type = "KhongCo"), "loại hình không hợp lệ");
        Assert.False(await Gui(i => { i.Latitude = null; i.Longitude = null; }), "thiếu vị trí");
    }

    [Fact, Trait("MaCa", "UT-UC14-4.335-KT3")]
    public async Task KiemTraBatBuoc_KT3() => Assert.False(await Gui(i => { i.Latitude = 48.8566m; i.Longitude = 2.3522m; }), "vị trí ở Paris phải bị từ chối");

    [Fact, Trait("MaCa", "UT-UC14-4.335-KT4")]
    public async Task KiemTraBatBuoc_KT4() => Assert.False(await Gui(i => i.Photos = [Anh("mat-tien.png", System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 khong phai anh"))]));
}

/// <summary>CoSoDichVu – bảng 4.336, 4.342.</summary>
public sealed class CoSoDichVuTests(MoiTruongKiemThu mt) : CaUC14(mt)
{
    [Fact, Trait("MaCa", "UT-UC14-4.336-KT1")]
    public async Task TaoCoSo_KT1()
    {
        var truoc = await DemCoSo();
        var id = await Lay<BranchService>().Save(Moi());
        Assert.Equal(truoc + 1, await DemCoSo());
        var b = await Db.Set<CoSoDichVu>().AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal(("Quán " + D.Dau, "12 Lê Lợi", "AnUong", (long?)DonVi, 21.0285m, "Pending", (int?)null), (b.Name, b.Address, b.Type, b.DonViId, b.Latitude!.Value, b.Status, b.PublishedVersion));
    }

    [Fact, Trait("MaCa", "UT-UC14-4.336-KT2")]
    public async Task TaoCoSo_KT2()
    {
        var truoc = await DemCoSo();
        await GoiRoiHuy(() => Lay<BranchService>().Save(Moi()));
        Assert.Equal(truoc, await DemCoSo());
    }

    [Fact, Trait("MaCa", "UT-UC14-4.342-KT1")]
    public async Task CapNhatVanHanh_KT1()
    {
        var (cs, i) = await SuaGio();
        await Lay<BranchService>().Save(i);
        var sau = await Db.Set<CoSoDichVu>().AsNoTracking().SingleAsync(x => x.Id == cs.Id);
        Assert.True(i.AppliedNow);
        Assert.Equal(("06:30 – 22:00", "Approved", cs.Name), (sau.Hours, sau.Status, sau.Name));
    }

    [Fact, Trait("MaCa", "UT-UC14-4.342-KT2")]
    public async Task CapNhatVanHanh_KT2()
    {
        var (cs, i) = await SuaGio();
        await GoiRoiHuy(() => Lay<BranchService>().Save(i));
        Assert.Null((await Db.Set<CoSoDichVu>().AsNoTracking().SingleAsync(x => x.Id == cs.Id)).Hours);
    }
}

/// <summary>BanCapNhat (BanCapNhatCoSo) – bảng 4.337, 4.338, 4.341.</summary>
public sealed class BanCapNhatTests(MoiTruongKiemThu mt) : CaUC14(mt)
{
    Task<List<BanCapNhatCoSo>> BanCua(long cs) => Db.Set<BanCapNhatCoSo>().AsNoTracking().Where(x => x.BranchId == cs).ToListAsync();

    [Fact, Trait("MaCa", "UT-UC14-4.337-KT1")]
    public async Task TaoBan_KT1()
    {
        var id = await Lay<BranchService>().Save(Moi());
        var r = Assert.Single(await BanCua(id));
        Assert.Equal((1, "Pending", "Chủ quán: Giấy phép kinh doanh số 123", "Quán " + D.Dau, "07:00 – 22:00"), (r.Number, r.Status, r.OwnershipEvidence, r.Name, r.Hours));
    }

    [Fact, Trait("MaCa", "UT-UC14-4.337-KT2")]
    public async Task TaoBan_KT2()
    {
        var truoc = await Db.Set<BanCapNhatCoSo>().CountAsync(x => Db.Set<CoSoDichVu>().Any(b => b.Id == x.BranchId && b.ProviderId == Ncc.MaNhaCungCap));
        await GoiRoiHuy(() => Lay<BranchService>().Save(Moi()));
        Assert.Equal(truoc, await Db.Set<BanCapNhatCoSo>().CountAsync(x => Db.Set<CoSoDichVu>().Any(b => b.Id == x.BranchId && b.ProviderId == Ncc.MaNhaCungCap)));
    }

    BanCapNhatCoSo Ban(CoSoDichVu cs, string tt = "Pending")
    {
        Db.SaveChanges();
        var r = new BanCapNhatCoSo { BranchId = cs.Id, Number = 2, Name = cs.Name, Type = cs.Type, Region = cs.Region, Address = cs.Address, LocationSource = "Provider", Status = tt, OwnershipEvidence = "x", SubmittedAt = DateTime.UtcNow, Reason = tt is "Rejected" ? "Thiếu ảnh" : null };
        Db.Add(r);
        return r;
    }

    // ---- 4.338 layKetQua → BranchService.OwnerPage
    [Fact, Trait("MaCa", "UT-UC14-4.338-KT1")]
    public async Task LayKetQua_KT1()
    {
        var a = D.CoSo(Ncc); var b = D.CoSo(Ncc); var ra = Ban(a); var rb = Ban(b); await Luu();
        var kq = (await Lay<BranchService>().OwnerPage()).Pending;
        Assert.Equal(new[] { ra.Id, rb.Id }.Order(), kq.Values.Select(x => x.Id).Order());
    }

    [Fact, Trait("MaCa", "UT-UC14-4.338-KT2")]
    public async Task LayKetQua_KT2()
    {
        var a = D.CoSo(Ncc); var ra = Ban(a); Ban(D.CoSo(D.NhaCungCap())); await Luu();
        Assert.Equal(new[] { ra.Id }, (await Lay<BranchService>().OwnerPage()).Pending.Values.Select(x => x.Id));
    }

    [Fact, Trait("MaCa", "UT-UC14-4.338-KT3")]
    public async Task LayKetQua_KT3() { D.CoSo(Ncc); await Luu(); Assert.Empty((await Lay<BranchService>().OwnerPage()).Pending); }

    // ---- 4.341 capNhatKetQua → BranchService.Review
    async Task<CommandInput> Duyet(BanCapNhatCoSo r, string kq) => new() { Id = r.Id, Version = NghiepVuService.Token((await Db.Set<BanCapNhatCoSo>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).RowVersion), Decision = kq, Reason = "Ảnh mặt tiền chưa rõ" };

    [Fact, Trait("MaCa", "UT-UC14-4.341-KT1")]
    public async Task CapNhatKetQua_KT1()
    {
        var r = Ban(D.CoSo(Ncc)); await Luu(); DangNhap(Admin);
        await Lay<BranchService>().Review(await Duyet(r, "Rejected"));
        var sau = await Db.Set<BanCapNhatCoSo>().AsNoTracking().SingleAsync(x => x.Id == r.Id);
        Assert.Equal(("Rejected", "Ảnh mặt tiền chưa rõ", (long?)Admin.MaTaiKhoan), (sau.Status, sau.Reason, sau.AdminId));
    }

    [Fact, Trait("MaCa", "UT-UC14-4.341-KT2")]
    public async Task CapNhatKetQua_KT2()
    {
        var r = Ban(D.CoSo(Ncc), "Approved"); await Luu(); DangNhap(Admin);
        var e = await Assert.ThrowsAsync<BusinessException>(async () => await Lay<BranchService>().Review(await Duyet(r, "Rejected")));
        Assert.Equal(409, e.Status);
        Assert.Equal("Approved", (await Db.Set<BanCapNhatCoSo>().AsNoTracking().SingleAsync(x => x.Id == r.Id)).Status);
    }
}

/// <summary>BaiDangCoSo.taoBaiDang – bảng 4.339 → PostService.CreateBranchPost.</summary>
public sealed class BaiDangCoSoTests(MoiTruongKiemThu mt) : CaUC14(mt)
{
    [Fact, Trait("MaCa", "UT-UC14-4.339-KT1")]
    public async Task TaoBaiDang_KT1()
    {
        var cs = D.CoSo(Ncc); await Luu();
        var p = await Lay<PostService>().CreateBranchPost(cs.Id, new PostInput { Content = "  Khai trương giảm 20%  " });
        var sau = await Db.Set<BaiViet>().AsNoTracking().SingleAsync(x => x.Id == p.Id);
        Assert.Equal((TkNcc.MaTaiKhoan, "Khai trương giảm 20%", "Branch", (long?)cs.Id, "Public"), (sau.AuthorId, sau.Content, sau.Kind, sau.BranchId, sau.Visibility));
    }

    [Fact, Trait("MaCa", "UT-UC14-4.339-KT2")]
    public async Task TaoBaiDang_KT2()
    {
        var cs = D.CoSo(Ncc); await Luu();
        await GoiRoiHuy(() => Lay<PostService>().CreateBranchPost(cs.Id, new PostInput { Content = "Khai trương" }));
        Assert.Equal(0, await Db.Set<BaiViet>().CountAsync(x => x.BranchId == cs.Id));
    }
}

/// <summary>DiaDiemDuLich.layThongTin – bảng 4.340 → DanhMucService.LayChiTiet.</summary>
public sealed class DiaDiemDuLichTests(MoiTruongKiemThu mt) : CaUC14(mt)
{
    [Fact, Trait("MaCa", "UT-UC14-4.340-KT1")]
    public async Task LayThongTin_KT1()
    {
        var d = D.DiaDiem(moTa: "Mô tả"); D.DiaDiem(); await Luu();
        var kq = await Lay<IDiaDiem>().LayChiTiet(d.MaDiaDiem);
        Assert.Equal((d.MaDiaDiem, d.TenDiaDiem, d.KhuVuc, "Mô tả"), (kq.MaDiaDiem, kq.TenDiaDiem, kq.KhuVuc, kq.MoTa));
    }

    [Fact, Trait("MaCa", "UT-UC14-4.340-KT2")]
    public async Task LayThongTin_KT2()
    {
        var d = D.DiaDiem(hienThi: false); await Luu();
        DiaDiemDuLich? kq = null;
        try { kq = await Lay<IDiaDiem>().LayChiTiet(d.MaDiaDiem); } catch (BusinessException e) { Assert.Equal(404, e.Status); }
        Assert.Null(kq);
    }

    [Fact, Trait("MaCa", "UT-UC14-4.340-KT3")]
    public async Task LayThongTin_KT3()
    {
        var ma = (await Db.DiaDiemDuLich.MaxAsync(x => (long?)x.MaDiaDiem) ?? 0) + 1000;
        Assert.Null(await Record.ExceptionAsync(() => Lay<IDiaDiem>().LayChiTiet(ma)));
    }
}
