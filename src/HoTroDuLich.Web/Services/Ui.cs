using Microsoft.AspNetCore.Html;
using HoTroDuLich.Web.Domain;
namespace HoTroDuLich.Web.Services;

public static class Ui
{
    public static string ActualMoney(decimal amount)=>amount.ToString(amount==decimal.Truncate(amount)?"N0":"N2",System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))+" ₫";
    public static string[] ServicePhotos(string? json) {try{return System.Text.Json.JsonSerializer.Deserialize<string[]>(json??"[]")??[];}catch(System.Text.Json.JsonException){return [];}}
    public static string ServiceImageLabel(DichVuDuLich service)=>ServicePhotos(service.AnhJson).Length>0?"Ảnh dịch vụ":"Ảnh minh họa";
    public static string ProviderImage(DichVuDuLich service)=>ServicePhotos(service.AnhJson).Length>0?"/service-photos/review/"+service.MaDichVu+"/0":ServiceImage(service);
    public static string PlaceQuery(DiaDiemDuLich place) => string.Join(", ", new[] { place.TenDiaDiem, place.DiaChi, place.KhuVuc, "Việt Nam" }.Where(x => !string.IsNullOrWhiteSpace(x)));
    // Ban do cua website (/ban-do): moi lien ket ban do, chi duong, tim quanh day deu mo trong website, khong mo ban do ben ngoai.
    public static string MapSearch(string query) => "/ban-do?tim=" + Uri.EscapeDataString(query);
    public static string MapNear(string what, string near) => "/ban-do?tim=" + Uri.EscapeDataString(what) + "&gan=" + Uri.EscapeDataString(near);
    public static string Directions(string destination) => "/ban-do?den=" + Uri.EscapeDataString(destination) + "&danDuong=true";
    public static string MapPoint(double lat, double lng, string? name = null) => "/ban-do?lat=" + lat.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture) + "&lng=" + lng.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture) + (string.IsNullOrWhiteSpace(name) ? "" : "&ten=" + Uri.EscapeDataString(name));
    public static DateTime LocalTime(DateTime utc)=>TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc,DateTimeKind.Utc),TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows()?"SE Asia Standard Time":"Asia/Ho_Chi_Minh"));
    public static string Initial(string name)=>string.IsNullOrWhiteSpace(name)?"?":System.Globalization.StringInfo.GetNextTextElement(name.Trim());

    /// <summary>Phien ban sprite: tang moi khi them, sua bieu tuong trong wwwroot/images/icons.svg, de trinh duyet khong dung ban cu da luu.</summary>
    public const string SpriteVersion = "3";
    public static IHtmlContent Icon(string name) => new HtmlString($"<svg class=\"icon\" aria-hidden=\"true\"><use href=\"/images/icons.svg?v={SpriteVersion}#{name}\"></use></svg>");
    /// <summary>Anh that cua diem den neu he thong co; null khi chua co (giao dien dung khoi mau thay vi anh sai).</summary>
    public static string? DestinationPhoto(string name) => name.Contains("Hội An") ? "/images/hoian.jpg" : name.Contains("Hải Phòng") || name.Contains("Lan Hạ") || name.Contains("Hạ Long") || name.Contains("Quảng Ninh") ? "/images/vietnam-bay.jpg" : name.Contains("Đà Lạt") || name.Contains("Lâm Đồng") ? "/images/dalat.jpg" : null;
    public static string DestinationImage(string region) => region.Contains("Hội An") ? "/images/hoian.jpg" : region.Contains("Hải Phòng") || region.Contains("Lan Hạ") || region.Contains("Hạ Long") || region.Contains("Quảng Ninh") ? "/images/vietnam-bay.jpg" : "/images/dalat.jpg";
    public static string ServiceImage(DichVuDuLich s) => ServicePhotos(s.AnhJson).Length>0 ? "/service-photos/"+s.MaDichVu+"/0" : DanhMuc.ChuanHoa(s.LoaiDichVu) == "LuuTru" ? "/images/stay.jpg" : DanhMuc.ChuanHoa(s.LoaiDichVu) == "AnUong" ? "/images/food.jpg" : DestinationImage(s.KhuVucPhucVu);
    public static string CategoryIcon(string type) => DanhMuc.ChuanHoa(type) switch { "LuuTru" => "bed", "AnUong" => "food", "PhuongTien" => "car", "HoatDong" => "compass", _ => "pin" };
}
