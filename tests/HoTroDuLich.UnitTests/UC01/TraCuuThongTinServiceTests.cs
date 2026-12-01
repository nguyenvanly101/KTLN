using HoTroDuLich.UnitTests.HaTang;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;

namespace HoTroDuLich.UnitTests.UC01;

/// <summary>UC01 – TraCuuThongTinService (bảng 4.156, 4.157). Unit gộp vào DiscoveryText.Kinds và các lệnh Need đầu DiscoveryService.Search.</summary>
public sealed class TraCuuThongTinServiceTests(MoiTruongKiemThu mt) : CaKiemThuCsdl(mt)
{
    Task<DiscoverySearchPage> Tim(DiscoveryFilter f) => Lay<DiscoveryService>().Search(f);
    static DiscoveryFilter HopLe() => new() { Q = "Hồ Gươm", Kind = "Place" };

    // ---- 4.156 layLoaiThongTin
    [Fact, Trait("MaCa", "UT-UC01-4.156-KT1")]
    public void LayLoaiThongTin_KT1()
    {
        var ds = DiscoveryText.Kinds;
        Assert.NotEmpty(ds);
        // Danh mục cố định trùng ràng buộc CK_DS_Kind của bảng DiscoveryEntry (006_TraCuuThongTin.sql).
        Assert.Equal(new[] { "Amenity", "Area", "Destination", "Event", "Guide", "Place", "Service", "Transport" }, ds.Keys.Order());
        Assert.All(ds.Values, v => Assert.False(string.IsNullOrWhiteSpace(v)));
        Assert.Equal(ds.Count, ds.Values.Distinct().Count());
    }

    // ---- 4.157 kiemTraTieuChi
    [Fact, Trait("MaCa", "UT-UC01-4.157-KT1")]
    public async Task KiemTraTieuChi_KT1()
    {
        var f = HopLe();
        Assert.Null(await Record.ExceptionAsync(() => Tim(f)));
        Assert.Equal("Hồ Gươm", f.Q);
    }

    [Fact, Trait("MaCa", "UT-UC01-4.157-KT2")]
    public async Task KiemTraTieuChi_KT2()
    {
        // Vi phạm “có ít nhất một tiêu chí (tuKhoa, diemDen hoặc loai)”: bỏ cả ba.
        var f = new DiscoveryFilter { Q = null, Region = null, Kind = null };
        var e = await Assert.ThrowsAsync<BusinessException>(() => Tim(f));
        Assert.Equal(400, e.Status);
    }

    [Fact, Trait("MaCa", "UT-UC01-4.157-KT3")]
    public async Task KiemTraTieuChi_KT3()
    {
        var f = HopLe(); f.Q = new string('a', 201); var q = f.Q;
        var e = await Assert.ThrowsAsync<BusinessException>(() => Tim(f));
        Assert.Equal(400, e.Status);
        Assert.Equal(q, f.Q); // dữ liệu nhập được giữ nguyên
        Assert.Equal("Place", f.Kind);
    }

    [Fact, Trait("MaCa", "UT-UC01-4.157-KT4")]
    public async Task KiemTraTieuChi_KT4()
    {
        var f = HopLe(); f.Kind = "KhongCoTrongDanhMuc";
        var e = await Assert.ThrowsAsync<BusinessException>(() => Tim(f));
        Assert.Equal(400, e.Status);
        Assert.Contains("Loại thông tin", e.Message);
        Assert.Equal("Hồ Gươm", f.Q);
    }

    [Fact, Trait("MaCa", "UT-UC01-4.157-KT5")]
    public async Task KiemTraTieuChi_KT5()
    {
        var bien = HopLe(); bien.Q = new string('a', 200);
        Assert.Null(await Record.ExceptionAsync(() => Tim(bien)));
        var ngoai = HopLe(); ngoai.Q = new string('a', 201);
        await Assert.ThrowsAsync<BusinessException>(() => Tim(ngoai));
    }
}
