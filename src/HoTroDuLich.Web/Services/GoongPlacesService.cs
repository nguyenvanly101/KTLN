using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace HoTroDuLich.Web.Services;

public sealed record GoongHit(string Name,string Secondary,string Description,string PlaceId);
public sealed record GoongPoi(string Name,string Address,double Lat,double Lng,string PlaceId);
public sealed record GoongPlace(string Name,string Province,string Commune,string Address,double Lat,double Lng);

/// <summary>Tim dia diem va doi toa do thanh ten khu vuc bang Goong REST API. Khoa chi nam o may chu (Discovery:Goong:RestKey), trinh duyet goi qua cac API cua website.</summary>
public sealed class GoongPlacesService(HttpClient http,IConfiguration configuration,IMemoryCache cache,ILogger<GoongPlacesService> logger)
{
 string? Key=>configuration["Discovery:Goong:RestKey"];
 public bool Enabled=>!string.IsNullOrWhiteSpace(Key);

 async Task<JsonDocument?> Get(string path,CancellationToken ct)
 {
  try
  {
   using var response=await http.GetAsync(path+(path.Contains('?')?"&":"?")+"api_key="+Uri.EscapeDataString(Key!),ct);
   if(!response.IsSuccessStatusCode){logger.LogWarning("Goong tra ve {Status} cho {Path}",(int)response.StatusCode,path.Split('?')[0]);return null;}
   return await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct),cancellationToken:ct);
  }
  catch(Exception e) when(e is HttpRequestException or TaskCanceledException or JsonException){logger.LogWarning("Khong goi duoc Goong: {Type}",e.GetType().Name);return null;}
 }

 public async Task<List<GoongHit>> Autocomplete(string? q,CancellationToken ct)=>(await AutocompleteChecked(q,ct)).Hits;
 /// <summary>Goi y kem co bao Goong co tra loi hay khong (Ok=false khi het han muc hoac mat ket noi), de giao dien khong bao nham la "khong tim thay".</summary>
 public async Task<(List<GoongHit> Hits,bool Ok)> AutocompleteChecked(string? q,CancellationToken ct)
 {
  var term=(q??"").Trim();if(term.Length<2)return ([],true);if(!Enabled)return ([],false);if(term.Length>100)term=term[..100];
  var cacheKey="goong.ac."+term.ToLowerInvariant();
  if(cache.TryGetValue(cacheKey,out List<GoongHit>? hit)&&hit!=null)return (hit,true);
  using var doc=await Get("v2/place/autocomplete?input="+Uri.EscapeDataString(term),ct);
  var list=new List<GoongHit>();
  if(doc!=null&&doc.RootElement.TryGetProperty("predictions",out var arr)&&arr.ValueKind==JsonValueKind.Array)
   foreach(var p in arr.EnumerateArray().Take(10))
   {
    var sf=p.TryGetProperty("structured_formatting",out var s)?s:default;
    string Str(JsonElement e,string n)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(n,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    var name=Str(sf,"main_text");if(name.Length==0)name=Str(p,"description");
    list.Add(new(name,Str(sf,"secondary_text"),Str(p,"description"),Str(p,"place_id")));
   }
  if(doc!=null)cache.Set(cacheKey,list,TimeSpan.FromMinutes(30));
  return (list,doc!=null);
 }

 static readonly Dictionary<string,string> KindKeywords=new(StringComparer.OrdinalIgnoreCase){["HoatDong"]="khu du lịch",["AnUong"]="nhà hàng",["LuuTru"]="khách sạn",["PhuongTien"]="bến xe",["Tour"]="công ty du lịch",["GiaiTri"]="khu vui chơi",["SucKhoe"]="spa",["MuaSam"]="chợ",["DichVuHoTro"]="dịch vụ",["CaPhe"]="quán cà phê",["QuanChay"]="quán chay",["ChoAmThuc"]="chợ",["NhaNghi"]="nhà nghỉ",["CamTrai"]="khu cắm trại",["BenXe"]="bến xe",["ThueXe"]="thuê xe máy",["SanBay"]="sân bay",["GaTau"]="ga tàu",["BenTau"]="bến tàu",["TramXang"]="trạm xăng",["SuaXe"]="sửa xe",["BaiDoXe"]="bãi đỗ xe",["BenhVien"]="bệnh viện",["PhongKham"]="phòng khám",["NhaThuoc"]="nhà thuốc",["CongAn"]="công an",["CuuHo"]="cứu hộ",["Atm"]="ATM",["DoiTien"]="đổi tiền",["BuuDien"]="bưu điện",["SieuThi"]="siêu thị",["TrungTamTM"]="trung tâm thương mại",["GiatUi"]="giặt ủi",["NhaVeSinh"]="nhà vệ sinh công cộng",["SimWifi"]="cửa hàng sim",["GuiHanhLy"]="gửi hành lý",["QuaLuuNiem"]="quà lưu niệm"};
 static string? Keyword(string? group,string? kind=null)=>!string.IsNullOrWhiteSpace(kind)?(KindKeywords.TryGetValue(kind,out var k)?k:ServiceKinds.Get(kind)?.Label.ToLowerInvariant()):group switch{"Stay"=>"khách sạn","Eat"=>"nhà hàng","Place"=>"khu du lịch","Move"=>"bến xe","Experience"=>"trải nghiệm","Health"=>"bệnh viện","Utility"=>"siêu thị",_=>null};
 /// <summary>Chi tiet mot dia diem (toa do, dia chi), luu dem 24 gio.</summary>
 public async Task<GoongPoi?> Detail(string placeId,CancellationToken ct)
 {
  if(string.IsNullOrWhiteSpace(placeId)||placeId.Length>400)return null;
  var cacheKey="goong.dt."+placeId;
  if(cache.TryGetValue(cacheKey,out GoongPoi? hit))return hit;
  using var doc=await Get("v2/place/detail?place_id="+Uri.EscapeDataString(placeId),ct);
  if(doc==null||!doc.RootElement.TryGetProperty("result",out var r)||!r.TryGetProperty("geometry",out var g)||!g.TryGetProperty("location",out var loc))return null;
  string Str(JsonElement e,string n)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(n,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
  if(!loc.TryGetProperty("lat",out var la)||!loc.TryGetProperty("lng",out var lo)||!la.TryGetDouble(out var lat)||!lo.TryGetDouble(out var lng))return null;
  var poi=new GoongPoi(Str(r,"name"),Str(r,"formatted_address"),lat,lng,placeId);
  // Toa do mot dia diem hau nhu khong doi: giu 7 ngay de tiet kiem han muc Goong.
  cache.Set(cacheKey,poi,TimeSpan.FromDays(7));
  return poi;
 }
 /// <summary>Tam cua mot diem den (geocode), luu dem 24 gio; null neu khong tim duoc.</summary>
 public Task<(double Lat,double Lng)?> Geocode(string text,CancellationToken ct)=>Center(text,ct);
 async Task<(double Lat,double Lng)?> Center(string dest,CancellationToken ct)
 {
  var cacheKey="goong.ct."+dest.ToLowerInvariant();
  if(cache.TryGetValue(cacheKey,out (double,double)? hit))return hit;
  using var doc=await Get("v2/geocode?address="+Uri.EscapeDataString(dest),ct);
  (double,double)? center=null;
  if(doc!=null&&doc.RootElement.TryGetProperty("results",out var rs)&&rs.ValueKind==JsonValueKind.Array&&rs.GetArrayLength()>0&&rs[0].TryGetProperty("geometry",out var g)&&g.TryGetProperty("location",out var l)&&l.TryGetProperty("lat",out var la)&&l.TryGetProperty("lng",out var lo)&&la.TryGetDouble(out var lat)&&lo.TryGetDouble(out var lng))center=(lat,lng);
  if(doc!=null)cache.Set(cacheKey,center,TimeSpan.FromHours(24));
  return center;
 }
 static double Km(double la1,double lo1,double la2,double lo2)
 {
  const double r=6371;var dLa=(la2-la1)*Math.PI/180;var dLo=(lo2-lo1)*Math.PI/180;
  var a=Math.Sin(dLa/2)*Math.Sin(dLa/2)+Math.Cos(la1*Math.PI/180)*Math.Cos(la2*Math.PI/180)*Math.Sin(dLo/2)*Math.Sin(dLo/2);
  return 2*r*Math.Asin(Math.Sqrt(a));
 }
 /// <summary>Goi y dia diem truc tiep tu Goong cho nhom dich vu va diem den, kem toa do de ve ghim. Khong luu vao co so du lieu; chi luu dem trong bo nho.</summary>
 public async Task<List<GoongPoi>> Nearby(string? group,string? destination,string? q,CancellationToken ct,string? kind=null)
 {
  if(!Enabled)return [];
  var term=(q??"").Trim();var kw=Keyword(group,kind);var dest=(destination??"").Trim();if(dest.Length>80)dest=dest[..80];
  var text=term.Length>=2?(dest.Length>0&&!term.Contains(dest,StringComparison.OrdinalIgnoreCase)?term+" "+dest:term):kw==null?"":(kw+(dest.Length>0?" "+dest:""));
  if(text.Length<2)return [];
  var cacheKey="goong.nb."+text.ToLowerInvariant();
  if(cache.TryGetValue(cacheKey,out List<GoongPoi>? hit)&&hit!=null)return hit;
  // Lay tam diem den truoc (luu dem 24 gio) de goi y co dinh vi: Goong tra ve noi gan do ngay tu dau,
  // nen chi can lay chi tiet (toa do) cho 5 ket qua dau thay vi 8 roi loc bo phan lon. Moi lan tim: 1 goi y + toi da 5 chi tiet.
  var center=dest.Length>0?await Center(dest,ct):null;
  var hits=(center!=null?(await AutocompleteNear(term.Length>=2?term:text,center.Value.Lat,center.Value.Lng,30,ct)).Hits:[]);
  if(hits.Count==0)hits=await Autocomplete(text,ct);
  hits=hits.Where(h=>h.PlaceId.Length>0).GroupBy(h=>h.PlaceId).Select(g=>g.First()).Take(5).ToList();
  var details=await Task.WhenAll(hits.Select(h=>Detail(h.PlaceId,ct)));
  var all=details.Where(d=>d!=null&&d.Lat is >=5.0 and <=24.0&&d.Lng is >=101.5 and <=118.5).Select(d=>d!).GroupBy(d=>d.PlaceId).Select(g=>g.First()).ToList();
  // chi giu dia diem gan diem den (tru khi khong xac dinh duoc tam), xep theo khoang cach
  var list=center==null?all:all.Where(d=>Km(center.Value.Lat,center.Value.Lng,d.Lat,d.Lng)<=30).OrderBy(d=>Km(center.Value.Lat,center.Value.Lng,d.Lat,d.Lng)).ToList();
  cache.Set(cacheKey,list,TimeSpan.FromMinutes(30));
  return list;
 }

 /// <summary>Goi y theo tu khoa quanh mot toa do (ban kinh km), kem co bao Goong co tra loi hay khong.</summary>
 public async Task<(List<GoongHit> Hits,bool Ok)> AutocompleteNear(string q,double lat,double lng,double radiusKm,CancellationToken ct)
 {
  var term=(q??"").Trim();if(term.Length<2)return ([],true);if(!Enabled)return ([],false);if(term.Length>100)term=term[..100];
  var inv=System.Globalization.CultureInfo.InvariantCulture;
  var loc=lat.ToString("0.#####",inv)+","+lng.ToString("0.#####",inv);var r=Math.Clamp(radiusKm,1,50).ToString("0",inv);
  var cacheKey=$"goong.near.{term.ToLowerInvariant()}.{loc}.{r}";
  if(cache.TryGetValue(cacheKey,out List<GoongHit>? hit)&&hit!=null)return (hit,true);
  using var doc=await Get("v2/place/autocomplete?input="+Uri.EscapeDataString(term)+"&location="+loc+"&radius="+r+"&limit=10",ct);
  var list=new List<GoongHit>();
  if(doc!=null&&doc.RootElement.TryGetProperty("predictions",out var arr)&&arr.ValueKind==JsonValueKind.Array)
   foreach(var p in arr.EnumerateArray().Take(10))
   {
    var sf=p.TryGetProperty("structured_formatting",out var s)?s:default;
    string Str(JsonElement e,string n)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(n,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
    var name=Str(sf,"main_text");if(name.Length==0)name=Str(p,"description");
    list.Add(new(name,Str(sf,"secondary_text"),Str(p,"description"),Str(p,"place_id")));
   }
  if(doc!=null)cache.Set(cacheKey,list,TimeSpan.FromMinutes(15));
  return (list,doc!=null);
 }

 /// <summary>
 /// Tim dia diem cho trang ban do cua website (/ban-do): quanh mot toa do (15 km, xep theo khoang cach),
 /// quanh mot noi viet bang chu, hoac khap Viet Nam. Lay toa do cho toi da 6 ket qua dau.
 /// </summary>
 public async Task<List<GoongPoi>> Search(string? q,double? lat,double? lng,string? near,CancellationToken ct)
 {
  var term=(q??"").Trim();if(term.Length<2||!Enabled)return [];if(term.Length>100)term=term[..100];
  var hasPoint=lat is >=5.0 and <=24.0&&lng is >=101.5 and <=118.5;
  if(!hasPoint&&!string.IsNullOrWhiteSpace(near))return (await Nearby(null,near,term,ct)).Take(6).ToList();
  var hits=hasPoint?(await AutocompleteNear(term,lat!.Value,lng!.Value,5,ct)).Hits:await Autocomplete(term,ct);
  hits=hits.Where(h=>h.PlaceId.Length>0).GroupBy(h=>h.PlaceId).Select(g=>g.First()).Take(hasPoint?8:6).ToList();
  var details=await Task.WhenAll(hits.Select(h=>Detail(h.PlaceId,ct)));
  var list=details.Where(d=>d!=null&&d.Lat is >=5.0 and <=24.0&&d.Lng is >=101.5 and <=118.5).Select(d=>d!).GroupBy(d=>d.PlaceId).Select(g=>g.First()).ToList();
  if(!hasPoint)return list;
  // Quanh mot diem: bo noi xa hon 8 km (goi y cua Goong co the lan sang huyen khac), gan truoc.
  return list.Where(d=>Km(lat!.Value,lng!.Value,d.Lat,d.Lng)<=8).OrderBy(d=>Km(lat!.Value,lng!.Value,d.Lat,d.Lng)).ToList();
 }

 /// <summary>Dia diem theo loai quanh mot toa do (trong 10 km), xep theo khoang cach; dung khi khach can giup ngay.</summary>
 public async Task<List<GoongPoi>> Around(string? kind,double lat,double lng,CancellationToken ct)
 {
  if(!Enabled||lat is < 5.0 or > 24.0||lng is < 101.5 or > 118.5)return [];
  var kw=Keyword(null,kind);if(kw==null)return [];
  var cacheKey=$"goong.ar.{kw}.{lat:0.00},{lng:0.00}";
  if(cache.TryGetValue(cacheKey,out List<GoongPoi>? hit)&&hit!=null)return hit;
  var loc=lat.ToString("0.#####",System.Globalization.CultureInfo.InvariantCulture)+","+lng.ToString("0.#####",System.Globalization.CultureInfo.InvariantCulture);
  using var doc=await Get("v2/place/autocomplete?input="+Uri.EscapeDataString(kw)+"&location="+loc+"&radius=10",ct);
  var ids=new List<string>();
  if(doc!=null&&doc.RootElement.TryGetProperty("predictions",out var arr)&&arr.ValueKind==JsonValueKind.Array)
   foreach(var p in arr.EnumerateArray().Take(8))if(p.TryGetProperty("place_id",out var pid)&&pid.ValueKind==JsonValueKind.String)ids.Add(pid.GetString()!);
  var details=await Task.WhenAll(ids.Select(i=>Detail(i,ct)));
  var list=details.Where(d=>d!=null&&Km(lat,lng,d.Lat,d.Lng)<=10).Select(d=>d!).GroupBy(d=>d.PlaceId).Select(g=>g.First()).OrderBy(d=>Km(lat,lng,d.Lat,d.Lng)).ToList();
  if(doc!=null)cache.Set(cacheKey,list,TimeSpan.FromMinutes(15));
  return list;
 }

 /// <summary>Doi toa do (trong khung Viet Nam) thanh ten khu vuc gan nhat.</summary>
 public async Task<GoongPlace?> Reverse(double lat,double lng,CancellationToken ct)
 {
  if(!Enabled)return null;
  var cacheKey=$"goong.rv.{lat:0.000},{lng:0.000}";
  if(cache.TryGetValue(cacheKey,out GoongPlace? hit))return hit;
  using var doc=await Get($"v2/geocode?latlng={lat.ToString("0.######",System.Globalization.CultureInfo.InvariantCulture)},{lng.ToString("0.######",System.Globalization.CultureInfo.InvariantCulture)}",ct);
  if(doc==null||!doc.RootElement.TryGetProperty("results",out var results)||results.ValueKind!=JsonValueKind.Array||results.GetArrayLength()==0)return null;
  var r=results[0];
  string Str(JsonElement e,string n)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(n,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
  var compound=r.TryGetProperty("compound",out var c)?c:default;
  var place=new GoongPlace(Str(r,"name"),Str(compound,"province"),Str(compound,"commune"),Str(r,"formatted_address"),lat,lng);
  cache.Set(cacheKey,place,TimeSpan.FromHours(6));
  return place;
 }

 /// <summary>Mot doan duong giua hai diem: km, phut va duong ve (toa do lat,lng). Estimated=true khi Goong khong tra loi, khi do chi la uoc tinh theo duong chim bay.</summary>
 public sealed record Leg(double Km,double Minutes,List<double[]> Line,bool Estimated);
 public static double Haversine(double la1,double lo1,double la2,double lo2)
 {
  const double R=6371,T=Math.PI/180;var x=(la2-la1)*T;var y=(lo2-lo1)*T;
  var h=Math.Sin(x/2)*Math.Sin(x/2)+Math.Cos(la1*T)*Math.Cos(la2*T)*Math.Sin(y/2)*Math.Sin(y/2);
  return 2*R*Math.Asin(Math.Sqrt(h));
 }
 static readonly Dictionary<string,double> Speed=new(){["car"]=35,["bike"]=30,["foot"]=4.5};
 /// <summary>
 /// Goong khong co loai "xe may": vehicle=bike la xe dap (tuyen khong di cao toc, dung voi xe may, nhung toc do chi khoang 20 km/h).
 /// Xe may: lay tuyen va quang duong cua "bike", doi thoi gian sang toc do xe may (nhanh hon xe dap khoang 1,6 lan, toi da 45 km/h binh quan).
 /// </summary>
 public static double MotorbikeMinutes(double meters,double bicycleSeconds)=>Math.Max(meters/1000/45*60,bicycleSeconds/60*0.62);
 static double Minutes(string vehicle,double meters,double seconds)=>vehicle=="bike"?MotorbikeMinutes(meters,seconds):seconds/60;
 static List<double[]> DecodePolyline(string s)
 {
  var res=new List<double[]>();int i=0,lat=0,lng=0;
  while(i<s.Length)
  {
   int b,shift=0,r=0;do{b=s[i++]-63;r|=(b&31)<<shift;shift+=5;}while(b>=32&&i<s.Length);lat+=(r&1)!=0?~(r>>1):r>>1;
   shift=0;r=0;do{b=s[i++]-63;r|=(b&31)<<shift;shift+=5;}while(b>=32&&i<s.Length);lng+=(r&1)!=0?~(r>>1):r>>1;
   res.Add([lat/1e5,lng/1e5]);
  }
  return res;
 }
 /// <summary>Tinh doan duong bang Goong Direction (khoa REST). vehicle: car, bike hoac foot (foot luon la uoc tinh). Luu dem 7 ngay; moi doan moi la mot luot goi Goong.</summary>
 /// <summary>Tuyen qua nhieu diem theo dung thu tu (Goong Direction, diem den cach nhau dau ;). Null neu Goong khong tra duoc; khong tu uoc luong.</summary>
 public async Task<Leg?> RouteMany(IReadOnlyList<(double Lat,double Lng)> pts,string vehicle,CancellationToken ct)
 {
  if(!Enabled||pts.Count<2)return null;
  vehicle=vehicle=="bike"?"bike":"car";
  var ci=System.Globalization.CultureInfo.InvariantCulture;string P(double d)=>d.ToString("0.######",ci);
  var origin=P(pts[0].Lat)+","+P(pts[0].Lng);var dest=string.Join(";",pts.Skip(1).Select(x=>P(x.Lat)+","+P(x.Lng)));
  var cacheKey="goong.many2."+vehicle+"."+origin+">"+dest;
  if(cache.TryGetValue(cacheKey,out Leg? hit)&&hit!=null)return hit;
  using var doc=await Get("Direction?origin="+origin+"&destination="+dest+"&vehicle="+vehicle,ct);
  if(doc==null||!doc.RootElement.TryGetProperty("routes",out var rs)||rs.ValueKind!=JsonValueKind.Array||rs.GetArrayLength()==0)return null;
  var r=rs[0];double m=0,sec=0;
  if(r.TryGetProperty("legs",out var legs)&&legs.ValueKind==JsonValueKind.Array)foreach(var l in legs.EnumerateArray()){if(l.TryGetProperty("distance",out var d)&&d.TryGetProperty("value",out var dv)&&dv.TryGetDouble(out var dm))m+=dm;if(l.TryGetProperty("duration",out var u)&&u.TryGetProperty("value",out var uv)&&uv.TryGetDouble(out var us))sec+=us;}
  if(m<=0||!r.TryGetProperty("overview_polyline",out var op)||!op.TryGetProperty("points",out var pp)||pp.ValueKind!=JsonValueKind.String)return null;
  var leg=new Leg(m/1000,Minutes(vehicle,m,sec),DecodePolyline(pp.GetString()!),false);cache.Set(cacheKey,leg,TimeSpan.FromDays(7));return leg;
 }
 /// <summary>Mot buoc re trong chi duong: cau huong dan (tieng Viet tu Goong), loai re, quang/thoi gian cua buoc va vi tri ket thuc buoc (chi so tren Line).</summary>
 public sealed record NavStep(string Text,string? Maneuver,double Meters,double Seconds,double Lat,double Lng,int LineEnd);
 public sealed record NavRoute(double Km,double Minutes,List<double[]> Line,List<NavStep> Steps,bool Estimated);
 /// <summary>
 /// Chi duong tung buoc tu vi tri hien tai den mot diem (Goong Direction, lay ca cac buoc re). Di bo: dung tuyen "bike" (khong vao cao toc),
 /// thoi gian theo 4,5 km/h. Goong khong tra loi thi tra tuyen thang uoc tinh, khong co buoc re. Luu dem 2 phut theo vi tri lam tron ~10 m.
 /// </summary>
 public async Task<NavRoute> Navigate(double la1,double lo1,double la2,double lo2,string vehicle,CancellationToken ct)
 {
  vehicle=vehicle is "car" or "bike" or "foot"?vehicle:"bike";var api=vehicle=="car"?"car":"bike";
  var ci=System.Globalization.CultureInfo.InvariantCulture;string P(double d)=>d.ToString("0.0000",ci);
  var cacheKey=$"goong.nav.{vehicle}.{P(la1)},{P(lo1)}>{P(la2)},{P(lo2)}";
  if(cache.TryGetValue(cacheKey,out NavRoute? hit)&&hit!=null)return hit;
  if(Enabled)
  {
   using var doc=await Get($"Direction?origin={la1.ToString("0.######",ci)},{lo1.ToString("0.######",ci)}&destination={la2.ToString("0.######",ci)},{lo2.ToString("0.######",ci)}&vehicle={api}",ct);
   if(doc!=null&&doc.RootElement.TryGetProperty("routes",out var rs)&&rs.ValueKind==JsonValueKind.Array&&rs.GetArrayLength()>0)
   {
    var r=rs[0];double m=0,sec=0;var line=new List<double[]>();var steps=new List<NavStep>();
    double Num(JsonElement e,string n)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(n,out var o)&&o.ValueKind==JsonValueKind.Object&&o.TryGetProperty("value",out var v)&&v.TryGetDouble(out var x)?x:0;
    if(r.TryGetProperty("legs",out var legs)&&legs.ValueKind==JsonValueKind.Array)
     foreach(var l in legs.EnumerateArray())
     {
      m+=Num(l,"distance");sec+=Num(l,"duration");
      if(!l.TryGetProperty("steps",out var ss)||ss.ValueKind!=JsonValueKind.Array)continue;
      foreach(var s in ss.EnumerateArray())
      {
       var seg=s.TryGetProperty("polyline",out var pl)&&pl.TryGetProperty("points",out var pp)&&pp.ValueKind==JsonValueKind.String?DecodePolyline(pp.GetString()!):[];
       double eLat=0,eLng=0;if(s.TryGetProperty("end_location",out var el)){if(el.TryGetProperty("lat",out var a)&&a.TryGetDouble(out var av))eLat=av;if(el.TryGetProperty("lng",out var b)&&b.TryGetDouble(out var bv))eLng=bv;}
       if(seg.Count==0&&eLat!=0)seg=[[eLat,eLng]];
       if(line.Count>0&&seg.Count>0&&Math.Abs(line[^1][0]-seg[0][0])<1e-6&&Math.Abs(line[^1][1]-seg[0][1])<1e-6)seg=seg.Skip(1).ToList();
       line.AddRange(seg);
       var text=s.TryGetProperty("html_instructions",out var hi)&&hi.ValueKind==JsonValueKind.String?System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(hi.GetString()!,"<[^>]+>"," ")):"";
       text=System.Text.RegularExpressions.Regex.Replace(text,@"\s+"," ").Trim();
       var man=s.TryGetProperty("maneuver",out var mv)&&mv.ValueKind==JsonValueKind.String?mv.GetString():null;
       steps.Add(new(text,string.IsNullOrWhiteSpace(man)?null:man,Num(s,"distance"),Num(s,"duration"),eLat==0&&line.Count>0?line[^1][0]:eLat,eLng==0&&line.Count>0?line[^1][1]:eLng,Math.Max(0,line.Count-1)));
      }
     }
    if(line.Count<2&&r.TryGetProperty("overview_polyline",out var op)&&op.TryGetProperty("points",out var ov)&&ov.ValueKind==JsonValueKind.String){line=DecodePolyline(ov.GetString()!);steps.Clear();}
    if(m>0&&line.Count>=2)
    {
     var minutes=vehicle=="foot"?m/1000/4.5*60:Minutes(api,m,sec);
     var nav=new NavRoute(Math.Round(m/1000,2),Math.Max(1,Math.Round(minutes)),line,steps,false);cache.Set(cacheKey,nav,TimeSpan.FromMinutes(2));return nav;
    }
   }
  }
  var km=Haversine(la1,lo1,la2,lo2)*1.35;
  return new(Math.Round(km,2),Math.Max(1,Math.Round(km/Speed[vehicle]*60)),[[la1,lo1],[la2,lo2]],[],true);
 }
 public async Task<Leg> Route(double la1,double lo1,double la2,double lo2,string vehicle,bool allowCall,CancellationToken ct)
 {
  vehicle=vehicle is "car" or "bike" or "foot"?vehicle:"car";
  var ci=System.Globalization.CultureInfo.InvariantCulture;
  string P(double d)=>d.ToString("0.0000",ci);
  var cacheKey=$"goong.dir2.{vehicle}.{P(la1)},{P(lo1)}>{P(la2)},{P(lo2)}";
  if(cache.TryGetValue(cacheKey,out Leg? hit)&&hit!=null)return hit;
  if(Enabled&&allowCall&&vehicle!="foot"&&Haversine(la1,lo1,la2,lo2)>0.05)
  {
   using var doc=await Get($"Direction?origin={la1.ToString("0.######",ci)},{lo1.ToString("0.######",ci)}&destination={la2.ToString("0.######",ci)},{lo2.ToString("0.######",ci)}&vehicle={vehicle}",ct);
   if(doc!=null&&doc.RootElement.TryGetProperty("routes",out var rs)&&rs.ValueKind==JsonValueKind.Array&&rs.GetArrayLength()>0)
   {
    var r=rs[0];double m=0,sec=0;
    if(r.TryGetProperty("legs",out var legs)&&legs.ValueKind==JsonValueKind.Array)
     foreach(var l in legs.EnumerateArray()){if(l.TryGetProperty("distance",out var d)&&d.TryGetProperty("value",out var dv)&&dv.TryGetDouble(out var dm))m+=dm;if(l.TryGetProperty("duration",out var u)&&u.TryGetProperty("value",out var uv)&&uv.TryGetDouble(out var us))sec+=us;}
    var line=r.TryGetProperty("overview_polyline",out var op)&&op.TryGetProperty("points",out var pts)&&pts.ValueKind==JsonValueKind.String?DecodePolyline(pts.GetString()!):[[la1,lo1],[la2,lo2]];
    if(m>0){var leg=new Leg(Math.Round(m/1000,1),Math.Max(1,Math.Round(Minutes(vehicle,m,sec))),line,false);cache.Set(cacheKey,leg,TimeSpan.FromDays(7));return leg;}
   }
  }
  var km=Haversine(la1,lo1,la2,lo2)*1.35;
  var est=new Leg(Math.Round(km,1),Math.Max(1,Math.Round(km/Speed[vehicle]*60)),[[la1,lo1],[la2,lo2]],true);
  if(!allowCall||!Enabled||vehicle=="foot")return est;
  cache.Set(cacheKey,est,TimeSpan.FromMinutes(10));
  return est;
 }

 /// <summary>
 /// Ma tran km va phut giua moi cap diem (Goong DistanceMatrix, mot luot goi cho toi da 10 diem) de tim thu tu di ngan nhat.
 /// Goong khong tra loi (hoac di bo) thi uoc tinh theo duong chim bay x 1,35; Estimated=true khi do.
 /// </summary>
 public async Task<(double[,] Km,double[,] Minutes,bool Estimated)> Matrix(IReadOnlyList<(double Lat,double Lng)> pts,string vehicle,CancellationToken ct)
 {
  vehicle=vehicle is "car" or "bike" or "foot"?vehicle:"car";
  var n=pts.Count;var km=new double[n,n];var min=new double[n,n];
  var ci=System.Globalization.CultureInfo.InvariantCulture;string P(double d)=>d.ToString("0.######",ci);
  var list=string.Join("|",pts.Select(x=>P(x.Lat)+","+P(x.Lng)));
  var cacheKey="goong.mx."+vehicle+"."+list;
  if(cache.TryGetValue(cacheKey,out (double[,],double[,],bool) hit))return hit;
  if(Enabled&&vehicle!="foot"&&n is >=2 and <=10)
  {
   using var doc=await Get("DistanceMatrix?origins="+list+"&destinations="+list+"&vehicle="+vehicle,ct);
   var ok=doc!=null&&doc.RootElement.TryGetProperty("rows",out var rows)&&rows.ValueKind==JsonValueKind.Array&&rows.GetArrayLength()==n;
   if(ok)
   {
    var rows2=doc!.RootElement.GetProperty("rows");
    for(var i=0;i<n&&ok;i++)
    {
     if(!rows2[i].TryGetProperty("elements",out var els)||els.ValueKind!=JsonValueKind.Array||els.GetArrayLength()!=n){ok=false;break;}
     for(var j=0;j<n;j++)
     {
      if(i==j)continue;var e=els[j];
      if(!(e.TryGetProperty("distance",out var d)&&d.TryGetProperty("value",out var dv)&&dv.TryGetDouble(out var m)&&e.TryGetProperty("duration",out var u)&&u.TryGetProperty("value",out var uv)&&uv.TryGetDouble(out var sec))){ok=false;break;}
      km[i,j]=m/1000;min[i,j]=Minutes(vehicle,m,sec);
     }
    }
    if(ok){var res=(km,min,false);cache.Set(cacheKey,res,TimeSpan.FromDays(7));return res;}
   }
  }
  for(var i=0;i<n;i++)for(var j=0;j<n;j++)if(i!=j){var k=Haversine(pts[i].Lat,pts[i].Lng,pts[j].Lat,pts[j].Lng)*1.35;km[i,j]=k;min[i,j]=k/Speed[vehicle]*60;}
  return (km,min,true);
 }
}
