using HoTroDuLich.Web.Models;

namespace HoTroDuLich.Web.Services;

public sealed record OpenMapPlace(string Id, string Name, string Address, string Category, MapPosition Position, string Url);

/// <summary>Goi y dia diem va tim dia diem quanh mot moc bang Goong REST (thay cho Photon/OpenStreetMap truoc day).
/// Giu ten lop va chu ky cu de cac trang dang dung khong phai doi. Khoa chi nam o may chu (Discovery:Goong:RestKey).</summary>
public sealed class OpenMapPlaces(GoongPlacesService goong)
{
    public const string SourceName = "Goong";
    public const int MaxRadiusKm = 10;
    private const string Unavailable = "Chưa lấy được gợi ý Goong. Bạn có thể xem cơ sở trên website hoặc đặt ghim.";

    private static readonly Dictionary<string, string> KeywordByCategory = new()
    {
        ["AnUong"] = "nhà hàng",
        ["LuuTru"] = "khách sạn",
        ["PhuongTien"] = "thuê xe",
        ["HoatDong"] = "điểm tham quan",
        ["Parking"] = "bãi đỗ xe",
        ["Restroom"] = "nhà vệ sinh công cộng",
        ["Fuel"] = "cây xăng"
    };

    /// <summary>Lien ket xem toa do tren ban do Goong cua chinh website (trang tim quanh moc).</summary>
    public static string MapLink(MapPosition p, string? name = null) => PlaceText.Around(SourceName, position: p, name: name);

    public async Task<List<PlaceSuggestion>> Suggest(string text, CancellationToken ct)
    {
        if (text.Length < 3) return [];
        var (hits, ok) = await goong.AutocompleteChecked(text, ct);
        if (!ok) throw new BusinessException(Unavailable, 503);
        var details = await Task.WhenAll(hits.Take(6).Select(h => goong.Detail(h.PlaceId, ct)));
        var list = new List<PlaceSuggestion>();
        for (var i = 0; i < details.Length; i++)
        {
            var d = details[i]; var h = hits[i];
            var position = d == null ? null : new MapPosition((decimal)d.Lat, (decimal)d.Lng);
            list.Add(new PlaceSuggestion("goong:" + h.PlaceId, h.Name, h.Secondary.Length > 0 ? h.Secondary : h.Description, SourceName,
                Position: position, MapUrl: position == null ? null : MapLink(position, h.Name)));
        }
        return list;
    }

    public async Task<List<OpenMapPlace>> Nearby(MapPosition center, decimal radius, string category, string? text, CancellationToken ct)
    {
        radius = Math.Min(radius, MaxRadiusKm);
        var keyword = text ?? KeywordByCategory.GetValueOrDefault(category);
        if (string.IsNullOrWhiteSpace(keyword)) return [];
        var lat = (double)center.Lat; var lng = (double)center.Lng;
        var (hits, ok) = await goong.AutocompleteNear(keyword, lat, lng, (double)radius, ct);
        if (!ok) throw new BusinessException(Unavailable, 503);
        var details = await Task.WhenAll(hits.Take(10).Select(h => goong.Detail(h.PlaceId, ct)));
        return details.Where(d => d != null && GoongPlacesService.Haversine(lat, lng, d.Lat, d.Lng) <= (double)radius)
            .Select(d => d!).GroupBy(d => d.PlaceId).Select(g => g.First())
            .Select(d => { var p = new MapPosition((decimal)d.Lat, (decimal)d.Lng); return new OpenMapPlace(d.PlaceId, d.Name, d.Address, category, p, MapLink(p, d.Name)); })
            .ToList();
    }
}
