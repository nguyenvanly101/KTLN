namespace HoTroDuLich.Web.Services;

/// <summary>Cau hinh nen ban do vector dung chung cho giao dien va chinh sach bao mat. Chon nha cung cap theo Discovery:Map:Provider
/// chi dung Goong (Discovery:Goong:MapKey).</summary>
public sealed class MapSettings
{
 public string Provider { get; }
 /// <summary>Duong dan kieu (style) ban do vector da kem khoa; rong khi dung anh ban do cau hinh san.</summary>
 public string StyleUrl { get; }
 /// <summary>Cac may chu ban do vector can mo trong CSP (img-src, connect-src), cach nhau dau cach, co dau cach cuoi.</summary>
 public string Origins { get; }
 /// <summary>Muc phong to (Leaflet) nho nhat ma nha cung cap co o ban do; Goong chi co o tu muc 6, duoi do ban do vector trong.</summary>
 public int MinZoom { get; }
 /// <summary>Khung nhin toi da: nam, tay, bac, dong. Goong ve dung ten Hoang Sa, Truong Sa, Bien Dong (da kiem tra) nen mo rong ra dong de xem hai quan dao; cac nen khac giu trong dat lien va ven bo.</summary>
 public string Bounds { get; } = "7.5,101.5,24.0,110.5";

 public MapSettings(IConfiguration c)
 {
  string? Key(string name)=>string.IsNullOrWhiteSpace(c[name])?null:c[name]!.Trim();
  var goong=Key("Discovery:Goong:MapKey")??Key("Discovery:Map:GoongKey");
  // Chi dung ban do Goong (khong con nen anh OpenStreetMap). Thieu khoa thi ban do hien thong bao thay vi nen khac.
  Provider="Goong";MinZoom=6;Bounds="5.0,101.5,24.0,118.5";
  if(goong!=null){StyleUrl="https://tiles.goong.io/assets/goong_map_web.json?api_key="+Uri.EscapeDataString(goong);Origins="https://tiles.goong.io ";}
  else{StyleUrl="";Origins="";}
 }
}
