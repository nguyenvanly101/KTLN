using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace HoTroDuLich.Web.Controllers;

[ApiController,Route("api/discovery")]
public sealed class DiscoveryApiController(DiscoveryService discovery,DiscoveryRouter router,GoongPlacesService goong):ControllerBase
{
 static object Card(DiscoveryCard c)=>new{id=c.Entry.Id,title=c.Entry.Title,kind=c.Entry.Kind,kindLabel=DiscoveryText.Kind(c.Entry.Kind),region=c.Entry.Region,url=DiscoveryText.LinkTo(c.Entry),lat=c.Entry.Latitude,lng=c.Entry.Longitude,summary=c.Entry.Summary,price=c.Entry.PriceFrom,unit=c.Entry.PriceUnit,distanceKm=c.DistanceKm,extraMinutes=c.ExtraMinutes,checkedOn=c.Entry.CheckedOn};
 [HttpGet("suggest"),EnableRateLimiting("discovery")]public async Task<IActionResult> Suggest(string? q)=>Ok(await discovery.Suggest(q));
 [HttpGet("map"),EnableRateLimiting("discovery")]public async Task<IActionResult> Map([FromQuery]DiscoveryFilter f){try{var p=await discovery.Search(f,true);return Ok(new{items=p.Items.Where(x=>x.Entry.Latitude!=null).Select(Card),total=p.Total,limit=1500});}catch(BusinessException e){return StatusCode(e.Status,new{message=e.Message});}}
 [HttpPost("route"),EnableRateLimiting("maps")]public async Task<IActionResult> Route([FromBody]DiscoveryRouteInput i,CancellationToken cancellation){try{var r=await discovery.Route(i,router,cancellation);return Ok(new{r.DistanceKm,r.Minutes,r.Coordinates,r.Points,nearby=r.Nearby.Select(Card),r.Provider,r.Note});}catch(BusinessException e){return StatusCode(e.Status,new{message=e.Message});}}
 // Luu nhanh vao tai khoan (khach chua dang nhap: trinh duyet tu luu tren thiet bi).
 [HttpPost("luu"),Microsoft.AspNetCore.Authorization.Authorize]public async Task<IActionResult> QuickSave([FromBody]QuickSaveInput i){try{var added=await discovery.QuickSave(i.EntryId);return Ok(new{added});}catch(BusinessException e){return StatusCode(e.Status,new{message=e.Message});}}
 public sealed record QuickSaveInput(long EntryId);
 /// <summary>Goi y them tu ban do Goong khi ket qua da cong bo con it (vd "ATM Hue", "quan an Hoi An").
 /// Chi doc, khong luu vao co so du lieu; giao dien ghi ro day la nguon ngoai, chua duoc kiem tra.</summary>
 [HttpGet("goi-y-ngoai"),EnableRateLimiting("maps-search")]public async Task<IActionResult> External(string? q,string? destination,CancellationToken ct)
 {
  var text=DiscoveryText.ExternalQuery(q);if(text.Length<2||text.Length>120)return Ok(new{items=Array.Empty<object>(),enabled=goong.Enabled});
  var dest=string.IsNullOrWhiteSpace(destination)||destination.Length>80?null:destination.Trim();
  // Hoi cach di lai: ban do khong hieu cau hoi, chi tim duoc noi -> goi y ben xe tai diem den.
  if(DiscoveryText.AsksTransport(DiscoveryText.Fold(q))){if(dest==null)return Ok(new{items=Array.Empty<object>(),enabled=goong.Enabled});text="bến xe";}
  // Bo ten don vi hanh chinh (Thanh pho Hoi An, Phuong ...): khong phai noi de den.
  var list=(await goong.Nearby(null,dest,text,ct)).Where(p=>!System.Text.RegularExpressions.Regex.IsMatch(p.Name,@"^(Thành phố|Tỉnh|Quận|Huyện|Thị xã|Thị trấn|Phường|Xã)\s",System.Text.RegularExpressions.RegexOptions.IgnoreCase)).ToList();
  return Ok(new{enabled=goong.Enabled,items=list.Take(8).Select(p=>new{name=p.Name,address=p.Address,lat=p.Lat,lng=p.Lng,map=Ui.MapSearch(p.Name+" "+p.Address),directions=Ui.Directions(p.Lat.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+p.Lng.ToString(System.Globalization.CultureInfo.InvariantCulture))})});
 }
 // Diem cho tuyen: goi y dia diem Goong (ca nuoc), lay toa do khi chon, doi toa do ra ten khi ghim tren ban do.
 [HttpGet("diem"),EnableRateLimiting("discovery")]public async Task<IActionResult> Point(string? q,CancellationToken ct){if(string.IsNullOrWhiteSpace(q)||q.Trim().Length<2)return Ok(new{hits=Array.Empty<object>(),limited=false});var (hits,ok)=await goong.AutocompleteChecked(q.Trim(),ct);return Ok(new{hits=hits.Take(6).Select(h=>new{name=h.Name,secondary=h.Secondary,placeId=h.PlaceId}),limited=!ok});}
 [HttpGet("diem-chi-tiet"),EnableRateLimiting("discovery")]public async Task<IActionResult> PointDetail(string? placeId,CancellationToken ct){var poi=string.IsNullOrWhiteSpace(placeId)?null:await goong.Detail(placeId,ct);return poi==null?NotFound(new{message="Chưa lấy được vị trí của địa điểm này. Hãy chọn trên bản đồ."}):Ok(new{name=poi.Name,address=poi.Address,lat=poi.Lat,lng=poi.Lng});}
 [HttpGet("ten-vi-tri"),EnableRateLimiting("discovery")]public async Task<IActionResult> PlaceName(double lat,double lng,CancellationToken ct){var g=await goong.Reverse(lat,lng,ct);var name=g==null?null:(!string.IsNullOrWhiteSpace(g.Name)?g.Name:string.Join(", ",new[]{g.Commune,g.Province}.Where(x=>!string.IsNullOrWhiteSpace(x))));return Ok(new{name=string.IsNullOrWhiteSpace(name)?null:name});}
}
