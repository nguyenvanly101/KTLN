using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace HoTroDuLich.Web.Services;

/// <summary>Du bao mot ngay tai mot toa do: ma thoi tiet WMO, kha nang mua lon nhat (%), tong mua (mm), gio giat lon nhat (km/h), nhiet do cao nhat.</summary>
public sealed record DayForecast(DateOnly Date, int Code, int RainChance, double RainMm, double GustKmh, double TempMax)
{
 /// <summary>Nguong canh bao (giai thich trong IncidentWeather): dong, mua lon, gio giat manh. Null = khong dang ngai.</summary>
 public string? Risk => Code is 95 or 96 or 99 ? "Có dông" : RainMm >= 20 || (RainChance >= 70 && RainMm >= 10) ? "Mưa lớn" : GustKmh >= 50 ? "Gió giật mạnh" : null;
 public string Short => Code is 95 or 96 or 99 ? "Dông" : RainMm >= 10 ? "Mưa to" : RainMm >= 2 && RainChance >= 50 ? "Có mưa" : Code is 0 or 1 ? "Nắng" : Code is 2 or 3 ? "Nhiều mây" : Code is 45 or 48 ? "Sương mù" : "Mưa nhỏ";
}

/// <summary>
/// Du bao theo ngay tu Open-Meteo (open-meteo.com): mien phi cho muc dich phi thuong mai, khong can khoa, phai ghi nguon.
/// Chi gui toa do dia diem (lam tron 2 so le, khoang 1 km), khong gui thong tin nguoi dung. Luu dem 3 gio moi toa do; loi mang tra null.
/// </summary>
public sealed class WeatherClient(IHttpClientFactory clients, IMemoryCache cache, ILogger<WeatherClient> log)
{
 public const string Credit = "Dữ liệu thời tiết: Open-Meteo.com";

 public async Task<List<DayForecast>?> Daily(decimal lat, decimal lng, CancellationToken ct = default)
 {
  var la = Math.Round(lat, 2); var lo = Math.Round(lng, 2);
  var key = $"wx:{la}:{lo}";
  if (cache.TryGetValue(key, out List<DayForecast>? hit)) return hit;
  try
  {
   var url = string.Create(CultureInfo.InvariantCulture, $"https://api.open-meteo.com/v1/forecast?latitude={la}&longitude={lo}&daily=weather_code,precipitation_sum,precipitation_probability_max,wind_gusts_10m_max,temperature_2m_max&timezone=Asia%2FBangkok&forecast_days=7");
   using var res = await clients.CreateClient("OpenMeteo").GetAsync(url, ct);
   if (!res.IsSuccessStatusCode) { log.LogWarning("Open-Meteo tra {Status}", (int)res.StatusCode); return null; }
   using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
   var d = doc.RootElement.GetProperty("daily");
   double N(string name, int i) => d.TryGetProperty(name, out var arr) && arr[i].ValueKind == JsonValueKind.Number ? arr[i].GetDouble() : 0;
   var times = d.GetProperty("time");
   var list = new List<DayForecast>();
   for (var i = 0; i < times.GetArrayLength(); i++)
    list.Add(new(DateOnly.ParseExact(times[i].GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture), (int)N("weather_code", i), (int)N("precipitation_probability_max", i),
     N("precipitation_sum", i), N("wind_gusts_10m_max", i), N("temperature_2m_max", i)));
   cache.Set(key, list, TimeSpan.FromHours(3));
   return list;
  }
  catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
  {
   log.LogWarning(e, "Không lấy được dự báo Open-Meteo");
   return null;
  }
 }
}
