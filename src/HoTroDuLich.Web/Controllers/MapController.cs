using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HoTroDuLich.Web.Controllers;

/// <summary>
/// Ban do cua website (/ban-do): xem mot vi tri, tim dia diem / tim quanh mot noi, chi duong tung buoc.
/// Moi lien ket ban do trong website dan ve day, khong mo trang ban do ben ngoai.
/// Mo cho ca nguoi chua dang nhap (nguoi than nhan lien ket vi tri); goi Goong co gioi han theo dia chi IP.
/// </summary>
[AllowAnonymous]
public sealed class MapController(TravelService travel,GoongPlacesService goong):AppController(travel)
{
 public sealed record MapQuery(string? Tim,string? Gan,string? Den,string? Ten,double? Lat,double? Lng,bool DanDuong);

 [HttpGet("/ban-do")]
 public IActionResult Index(string? tim,string? gan,string? den,string? ten,double? lat,double? lng,bool danDuong=false)
 {
  static string? Cut(string? v,int n)=>string.IsNullOrWhiteSpace(v)?null:(v.Trim().Length>n?v.Trim()[..n]:v.Trim());
  var ok=lat is >=5.0 and <=24.0&&lng is >=101.5 and <=118.5;
  return V("Map/Index",new MapQuery(Cut(tim,100),Cut(gan,120),Cut(den,200),Cut(ten,120),ok?lat:null,ok?lng:null,danDuong));
 }

 [HttpGet("/api/ban-do/tim"),EnableRateLimiting("maps-search")]
 public async Task<IActionResult> Search(string? q,double? lat,double? lng,string? gan,CancellationToken ct)
 {
  // "gan" co the la toa do "vi do,kinh do" (lien ket tu trang su co) hoac ten mot noi.
  var parts=(gan??"").Split(',');
  if(lat==null&&parts.Length==2&&double.TryParse(parts[0],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var la)&&double.TryParse(parts[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var lo)){lat=la;lng=lo;gan=null;}
  var list=await goong.Search(q,lat,lng,gan,ct);
  return Ok(list.Select(p=>new{name=p.Name,address=p.Address,lat=p.Lat,lng=p.Lng}));
 }

 [HttpGet("/api/ban-do/dia-chi"),EnableRateLimiting("maps-search")]
 public async Task<IActionResult> Geocode(string? q,CancellationToken ct)
 {
  var text=(q??"").Trim();if(text.Length<2)return Ok(new{});
  if(text.Length>200)text=text[..200];
  var c=await goong.Geocode(text,ct);
  return c is { } v&&v.Lat is >=5.0 and <=24.0&&v.Lng is >=101.5 and <=118.5?Ok(new{lat=v.Lat,lng=v.Lng}):Ok(new{});
 }

 /// <summary>Chi duong tung buoc tu vi tri hien tai (khong luu) den mot toa do; cung dang du lieu voi dan duong trong chuyen.</summary>
 [HttpGet("/api/ban-do/dan-duong"),EnableRateLimiting("maps")]
 public async Task<IActionResult> Navigate(double toLat,double toLng,string? ten,double lat,double lng,string? mode,CancellationToken ct)
 {
  static bool Vn(double a,double b)=>a is >=5 and <=24&&b is >=101.5 and <=118.5;
  if(!Vn(lat,lng))return StatusCode(422,new{message="Vị trí của bạn nằm ngoài khu vực hỗ trợ."});
  if(!Vn(toLat,toLng))return StatusCode(422,new{message="Điểm đến nằm ngoài khu vực hỗ trợ."});
  mode=mode is "car" or "bike" or "foot"?mode:"bike";
  var name=string.IsNullOrWhiteSpace(ten)?"Điểm đến":(ten.Trim().Length>120?ten.Trim()[..120]:ten.Trim());
  var r=await goong.Navigate(lat,lng,toLat,toLng,mode,ct);
  return Ok(new{to=new{id=(long?)null,name,lat=toLat,lng=toLng,time=(string?)null},mode,km=r.Km,minutes=r.Minutes,line=r.Line,steps=r.Steps.Select(s=>new{text=s.Text,maneuver=s.Maneuver,meters=s.Meters,seconds=s.Seconds,lat=s.Lat,lng=s.Lng,lineEnd=s.LineEnd}),estimated=r.Estimated});
 }
}
