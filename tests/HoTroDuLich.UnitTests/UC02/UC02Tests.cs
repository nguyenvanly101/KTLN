using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.UnitTests.UC02;

/// <summary>Dữ liệu dùng chung cho UC02 (lưu, so sánh lựa chọn; tuyến đường).</summary>
public abstract class CaUC02(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    protected DuLieu D = null!;
    protected TaiKhoan Khach = null!;
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync(); D = new DuLieu(Db);
        Khach = D.TaiKhoan(); await Db.SaveChangesAsync(); DangNhap(Khach);
    }

    protected LuaChonDaLuu LuuMuc(TaiKhoan chu, DichVuDuLich? dv = null, DiaDiemDuLich? dd = null, int phutTruoc = 0)
    {
        Db.SaveChanges();
        var x = new LuaChonDaLuu { MaTaiKhoan = chu.MaTaiKhoan, MaDichVu = dv?.MaDichVu, MaDiaDiem = dd?.MaDiaDiem, TenMuc = dv?.TenDichVu ?? dd?.TenDiaDiem ?? "", ThoiDiemLuu = DateTime.UtcNow.AddMinutes(-phutTruoc) };
        Db.Add(x);
        return x;
    }

    protected DiscoveryRoute Tuyen(TaiKhoan chu, bool luuTru = false, int phutTruoc = 0)
    {
        Db.SaveChanges();
        var r = new DiscoveryRoute
        {
            OwnerId = chu.MaTaiKhoan, Name = "Tuyến " + D.Dau, Mode = "car", Archived = luuTru, SubmissionId = Guid.NewGuid(), UpdatedAt = DateTime.UtcNow.AddMinutes(-phutTruoc),
            PointsJson = System.Text.Json.JsonSerializer.Serialize(new List<DiscoveryPoint> { new(21.02, 105.85, "A"), new(21.03, 105.86, "B") }),
        };
        Db.Add(r);
        return r;
    }

    protected Task<int> DemLuaChon() => Db.LuaChonDaLuu.CountAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan);
    protected async Task<string> AnhChupLuaChon() => string.Join("|", await Db.LuaChonDaLuu.AsNoTracking().Where(x => x.MaTaiKhoan == Khach.MaTaiKhoan).OrderBy(x => x.MaLuaChon).Select(x => x.MaLuaChon + ":" + x.MaDichVu + ":" + x.MaDiaDiem + ":" + x.TenMuc).ToListAsync());
}

/// <summary>LuaChonDaLuu – bảng 4.172, 4.173, 4.174, 4.181, 4.182.</summary>
public sealed class LuaChonDaLuuTests(MoiTruongKiemThu mt) : CaUC02(mt)
{
    // ---- 4.172 kiemTraDaLuu → DiscoveryService.QuickSave (trả true khi chưa lưu) / ProductService.Save (AnyAsync)
    [Fact, Trait("MaCa", "UT-UC02-4.172-KT1")]
    public async Task KiemTraDaLuu_KT1()
    {
        var muc = D.MucTraCuu(kind: "Guide");
        await Luu();
        Assert.True(await Lay<DiscoveryService>().QuickSave(muc.Id));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.172-KT2")]
    public async Task KiemTraDaLuu_KT2()
    {
        var muc = D.MucTraCuu(kind: "Guide");
        await Luu();
        Assert.True(await Lay<DiscoveryService>().QuickSave(muc.Id));
        var dd = D.DiaDiem(); await Db.SaveChangesAsync(); LuuMuc(Khach, dd: dd); await Luu();
        var truoc = await AnhChupLuaChon();
        Assert.False(await Lay<DiscoveryService>().QuickSave(muc.Id));               // đã lưu → sai
        await Lay<ProductService>().Save(new SavedInput { PlaceId = dd.MaDiaDiem }); // đã lưu → không thêm dòng
        Assert.Equal(truoc, await AnhChupLuaChon());
    }

    // ---- 4.173 taoLuaChon → ProductService.Save (db.Add)
    [Fact, Trait("MaCa", "UT-UC02-4.173-KT1")]
    public async Task TaoLuaChon_KT1()
    {
        var dd = D.DiaDiem(); await Luu();
        var truoc = await DemLuaChon();
        await Lay<ProductService>().Save(new SavedInput { PlaceId = dd.MaDiaDiem });
        Assert.Equal(truoc + 1, await DemLuaChon());
        var moi = await Db.LuaChonDaLuu.AsNoTracking().SingleAsync(x => x.MaTaiKhoan == Khach.MaTaiKhoan && x.MaDiaDiem == dd.MaDiaDiem);
        Assert.Equal((dd.TenDiaDiem, (long?)null), (moi.TenMuc, moi.MaDichVu));
        Assert.True((DateTime.UtcNow - moi.ThoiDiemLuu).Duration() < TimeSpan.FromMinutes(5));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.173-KT2")]
    public async Task TaoLuaChon_KT2()
    {
        var dd = D.DiaDiem(); await Luu();
        var truoc = await AnhChupLuaChon();
        await GoiRoiHuy(() => Lay<ProductService>().Save(new SavedInput { PlaceId = dd.MaDiaDiem }));
        Assert.Equal(truoc, await AnhChupLuaChon());
    }

    // ---- 4.174 layTheoKhach → ProductService.Saved
    [Fact, Trait("MaCa", "UT-UC02-4.174-KT1")]
    public async Task LayTheoKhach_KT1()
    {
        var cu = LuuMuc(Khach, dd: D.DiaDiem(), phutTruoc: 30); var moi = LuuMuc(Khach, dd: D.DiaDiem(), phutTruoc: 1);
        await Luu();
        var truoc = await AnhChupLuaChon();
        var kq = await Lay<ProductService>().Saved();
        Assert.Equal(new[] { moi.MaLuaChon, cu.MaLuaChon }, kq.Select(x => x.Entry.MaLuaChon)); // ThoiDiemLuu giảm dần
        Assert.Equal(truoc, await AnhChupLuaChon());
    }

    [Fact, Trait("MaCa", "UT-UC02-4.174-KT2")]
    public async Task LayTheoKhach_KT2()
    {
        var doiChung = LuuMuc(Khach, dd: D.DiaDiem());
        LuuMuc(D.TaiKhoan(), dd: D.DiaDiem()); // khác chủ sở hữu
        await Luu();
        var kq = await Lay<ProductService>().Saved();
        Assert.Equal(new[] { doiChung.MaLuaChon }, kq.Select(x => x.Entry.MaLuaChon));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.174-KT3")]
    public async Task LayTheoKhach_KT3() => Assert.Empty(await Lay<ProductService>().Saved());

    // ---- 4.181 layLuaChon → ProductService.RemoveSaved (SingleOrDefault theo chủ). Unit gộp: “rỗng” quan sát qua lỗi 404 của hàm điều phối.
    [Fact, Trait("MaCa", "UT-UC02-4.181-KT1")]
    public async Task LayLuaChon_KT1()
    {
        var x = LuuMuc(Khach, dd: D.DiaDiem()); var khac = LuuMuc(Khach, dd: D.DiaDiem());
        await Luu();
        await Lay<ProductService>().RemoveSaved(x.MaLuaChon); // tìm thấy đúng bản ghi của khách thì mới xóa được
        Assert.False(await Db.LuaChonDaLuu.AnyAsync(y => y.MaLuaChon == x.MaLuaChon));
        Assert.True(await Db.LuaChonDaLuu.AnyAsync(y => y.MaLuaChon == khac.MaLuaChon));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.181-KT2")]
    public async Task LayLuaChon_KT2()
    {
        var cuaNguoiKhac = LuuMuc(D.TaiKhoan(), dd: D.DiaDiem());
        await Luu();
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ProductService>().RemoveSaved(cuaNguoiKhac.MaLuaChon));
        Assert.Equal(404, e.Status);
        Assert.True(await Db.LuaChonDaLuu.AnyAsync(y => y.MaLuaChon == cuaNguoiKhac.MaLuaChon));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.181-KT3")]
    public async Task LayLuaChon_KT3()
    {
        var ma = (await Db.LuaChonDaLuu.MaxAsync(x => (long?)x.MaLuaChon) ?? 0) + 1000;
        var e = await Assert.ThrowsAsync<BusinessException>(() => Lay<ProductService>().RemoveSaved(ma));
        Assert.Equal(404, e.Status); // không ném lỗi hệ thống; hàm điều phối báo không tìm thấy
    }

    // ---- 4.182 xoa → ProductService.RemoveSaved
    [Fact, Trait("MaCa", "UT-UC02-4.182-KT1")]
    public async Task Xoa_KT1()
    {
        var x = LuuMuc(Khach, dd: D.DiaDiem()); var khac = LuuMuc(Khach, dd: D.DiaDiem());
        await Luu();
        await Lay<ProductService>().RemoveSaved(x.MaLuaChon);
        Assert.Equal(new[] { khac.MaLuaChon }, await Db.LuaChonDaLuu.Where(y => y.MaTaiKhoan == Khach.MaTaiKhoan).Select(y => y.MaLuaChon).ToListAsync());
    }

    [Fact, Trait("MaCa", "UT-UC02-4.182-KT2")]
    public async Task Xoa_KT2()
    {
        var x = LuuMuc(Khach, dd: D.DiaDiem());
        await Luu();
        var truoc = await AnhChupLuaChon();
        await GoiRoiHuy(() => Lay<ProductService>().RemoveSaved(x.MaLuaChon));
        Assert.Equal(truoc, await AnhChupLuaChon());
    }
}

/// <summary>TuyenDuong – bảng 4.175, 4.180.</summary>
public sealed class TuyenDuongTests(MoiTruongKiemThu mt) : CaUC02(mt)
{
    Task<int> Dem() => Db.Set<DiscoveryRoute>().CountAsync(x => x.OwnerId == Khach.MaTaiKhoan);
    DiscoveryRouteInput Moi() => new() { Name = "Tuyến mới " + D.Dau, Mode = "car", SubmissionId = Guid.NewGuid(), Points = [new(21.02, 105.85, "Hồ Gươm"), new(21.03, 105.84, "Văn Miếu"), new(21.04, 105.83, "Lăng Bác")] };

    // ---- 4.175 layTheoKhach → DiscoveryService.Library (DiscoveryRoute)
    [Fact, Trait("MaCa", "UT-UC02-4.175-KT1")]
    public async Task LayTheoKhach_KT1()
    {
        var a = Tuyen(Khach, phutTruoc: 10); var b = Tuyen(Khach, phutTruoc: 1);
        await Luu();
        var kq = (await Lay<DiscoveryService>().Library()).Routes;
        Assert.Equal(new[] { b.Id, a.Id }, kq.Select(x => x.Id));
        var diem = System.Text.Json.JsonSerializer.Deserialize<List<DiscoveryPoint>>(kq[0].PointsJson)!;
        Assert.Equal(new[] { "A", "B" }, diem.Select(x => x.Name)); // điểm giữ đúng thứ tự
    }

    [Fact, Trait("MaCa", "UT-UC02-4.175-KT2")]
    public async Task LayTheoKhach_KT2()
    {
        var doiChung = Tuyen(Khach); Tuyen(Khach, luuTru: true); Tuyen(D.TaiKhoan());
        await Luu();
        var kq = (await Lay<DiscoveryService>().Library()).Routes;
        Assert.Equal(new[] { doiChung.Id }, kq.Select(x => x.Id));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.175-KT3")]
    public async Task LayTheoKhach_KT3() => Assert.Empty((await Lay<DiscoveryService>().Library()).Routes);

    // ---- 4.180 taoTuyen → DiscoveryService.SaveRoute (+ ValidatePoints)
    [Fact, Trait("MaCa", "UT-UC02-4.180-KT1")]
    public async Task TaoTuyen_KT1()
    {
        var truoc = await Dem(); var i = Moi();
        await Lay<DiscoveryService>().SaveRoute(i);
        Assert.Equal(truoc + 1, await Dem());
        var r = await Db.Set<DiscoveryRoute>().AsNoTracking().SingleAsync(x => x.SubmissionId == i.SubmissionId);
        Assert.Equal((i.Name, "car", Khach.MaTaiKhoan, false), (r.Name, r.Mode, r.OwnerId, r.Archived));
        Assert.Equal(3, System.Text.Json.JsonSerializer.Deserialize<List<DiscoveryPoint>>(r.PointsJson)!.Count);
    }

    [Fact, Trait("MaCa", "UT-UC02-4.180-KT2")]
    public async Task TaoTuyen_KT2()
    {
        var truoc = await Dem();
        await GoiRoiHuy(() => Lay<DiscoveryService>().SaveRoute(Moi()));
        Assert.Equal(truoc, await Dem());
    }
}

/// <summary>DiaDiemDuLich – tóm tắt, so sánh (bảng 4.176, 4.178).</summary>
public sealed class DiaDiemDuLichTests(MoiTruongKiemThu mt) : CaUC02(mt)
{
    // ---- 4.176 DiaDiemDuLich.layTomTat → ProductService.Saved (từ điển places)
    [Fact, Trait("MaCa", "UT-UC02-4.176-KT1")]
    public async Task LayTomTat_KT1()
    {
        var a = D.DiaDiem(); var b = D.DiaDiem(); LuuMuc(Khach, dd: a); LuuMuc(Khach, dd: b);
        await Luu();
        var kq = await Lay<ProductService>().Saved();
        Assert.Equal(new[] { a.MaDiaDiem, b.MaDiaDiem }.Order(), kq.Where(x => x.Place != null).Select(x => x.Place!.MaDiaDiem).Order());
        Assert.All(kq, x => Assert.Equal((x.Place!.TenDiaDiem, x.Place.KhuVuc), (x.Place.MaDiaDiem == a.MaDiaDiem ? a.TenDiaDiem : b.TenDiaDiem, a.KhuVuc)));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.176-KT2")]
    public async Task LayTomTat_KT2()
    {
        var doiChung = D.DiaDiem(); var an = D.DiaDiem(hienThi: false); LuuMuc(Khach, dd: doiChung); LuuMuc(Khach, dd: an);
        await Luu();
        var kq = await Lay<ProductService>().Saved();
        Assert.Equal(new[] { doiChung.MaDiaDiem }, kq.Where(x => x.Place != null).Select(x => x.Place!.MaDiaDiem));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.176-KT3")]
    public async Task LayTomTat_KT3() => Assert.DoesNotContain(await Lay<ProductService>().Saved(), x => x.Place != null);

    // ---- 4.178 DiaDiemDuLich.layThongTinSoSanh → DiscoveryService.Compare
    [Fact, Trait("MaCa", "UT-UC02-4.178-KT1")]
    public async Task LayThongTinSoSanh_KT1()
    {
        var a = D.MucTraCuu(); var b = D.MucTraCuu();
        await Luu();
        var kq = await Lay<DiscoveryService>().Compare([a.Id, b.Id]);
        Assert.Equal(new[] { a.Id, b.Id }, kq.Select(x => x.Entry.Id));
        Assert.All(kq, x => Assert.Equal("Place", x.Entry.Kind));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.178-KT2")]
    public async Task LayThongTinSoSanh_KT2()
    {
        var doiChung = D.MucTraCuu(); var an = D.MucTraCuu(status: "Hidden");
        await Luu();
        var kq = await Lay<DiscoveryService>().Compare([doiChung.Id, an.Id]);
        Assert.Equal(new[] { doiChung.Id }, kq.Select(x => x.Entry.Id));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.178-KT3")]
    public async Task LayThongTinSoSanh_KT3()
    {
        var ma = (await Db.Set<DiscoveryEntry>().MaxAsync(x => (long?)x.Id) ?? 0) + 1000;
        var kq = await Lay<DiscoveryService>().Compare([ma, ma + 1]);
        Assert.Empty(kq);
    }
}

/// <summary>DichVuDuLich – tóm tắt, so sánh (bảng 4.177, 4.179).</summary>
public sealed class DichVuDuLichTests(MoiTruongKiemThu mt) : CaUC02(mt)
{
    // ---- 4.177 DichVuDuLich.layTomTat → ProductService.Saved (từ điển services)
    [Fact, Trait("MaCa", "UT-UC02-4.177-KT1")]
    public async Task LayTomTat_KT1()
    {
        var ncc = D.NhaCungCap(); var a = D.DichVu(ncc); var b = D.DichVu(ncc); LuuMuc(Khach, dv: a); LuuMuc(Khach, dv: b);
        await Luu();
        var kq = await Lay<ProductService>().Saved();
        Assert.Equal(new[] { a.MaDichVu, b.MaDichVu }.Order(), kq.Where(x => x.Service != null).Select(x => x.Service!.MaDichVu).Order());
        Assert.All(kq, x => Assert.Equal(500000m, x.Service!.GiaThamKhao));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.177-KT2")]
    public async Task LayTomTat_KT2()
    {
        var ncc = D.NhaCungCap(); var doiChung = D.DichVu(ncc); var ngung = D.DichVu(ncc, congBo: TrangThaiCongBo.NgungCongBo);
        LuuMuc(Khach, dv: doiChung); LuuMuc(Khach, dv: ngung);
        await Luu();
        var kq = await Lay<ProductService>().Saved();
        Assert.Equal(new[] { doiChung.MaDichVu }, kq.Where(x => x.Service != null).Select(x => x.Service!.MaDichVu));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.177-KT3")]
    public async Task LayTomTat_KT3() => Assert.DoesNotContain(await Lay<ProductService>().Saved(), x => x.Service != null);

    // ---- 4.179 DichVuDuLich.layThongTinSoSanh → ProductService.Compare
    [Fact, Trait("MaCa", "UT-UC02-4.179-KT1")]
    public async Task LayThongTinSoSanh_KT1()
    {
        var ncc = D.NhaCungCap(); var a = LuuMuc(Khach, dv: D.DichVu(ncc)); var b = LuuMuc(Khach, dv: D.DichVu(ncc));
        await Luu();
        var kq = await Lay<ProductService>().Compare([a.MaLuaChon, b.MaLuaChon]);
        Assert.Equal(new[] { a.MaLuaChon, b.MaLuaChon }.Order(), kq.Select(x => x.Entry.MaLuaChon).Order());
        Assert.All(kq, x => Assert.NotNull(x.Service!.GiaThamKhao));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.179-KT2")]
    public async Task LayThongTinSoSanh_KT2()
    {
        var ncc = D.NhaCungCap();
        var doiChung = LuuMuc(Khach, dv: D.DichVu(ncc)); var ngung = LuuMuc(Khach, dv: D.DichVu(ncc, congBo: TrangThaiCongBo.NgungCongBo));
        await Luu();
        var kq = await Lay<ProductService>().Compare([doiChung.MaLuaChon, ngung.MaLuaChon]);
        Assert.Equal(new[] { doiChung.MaLuaChon }, kq.Select(x => x.Entry.MaLuaChon));
    }

    [Fact, Trait("MaCa", "UT-UC02-4.179-KT3")]
    public async Task LayThongTinSoSanh_KT3()
    {
        var ma = (await Db.LuaChonDaLuu.MaxAsync(x => (long?)x.MaLuaChon) ?? 0) + 1000;
        Assert.Empty(await Lay<ProductService>().Compare([ma, ma + 1]));
    }
}
