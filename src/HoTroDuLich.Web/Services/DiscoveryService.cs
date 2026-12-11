using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using Microsoft.EntityFrameworkCore;
namespace HoTroDuLich.Web.Services;

public static class DiscoveryText
{
 public static readonly Dictionary<string,string> Kinds=new(){["Destination"]="Điểm đến",["Area"]="Khu vực",["Place"]="Tham quan",["Service"]="Dịch vụ",["Guide"]="Cẩm nang",["Transport"]="Di chuyển",["Event"]="Sự kiện",["Amenity"]="Tiện ích"};
 public static readonly Dictionary<string,string> Features=new(){["AccessibleEntrance"]="Lối vào cho xe lăn",["AccessibleRestroom"]="Nhà vệ sinh tiếp cận",["Parking"]="Có chỗ gửi xe",["Seating"]="Có chỗ ngồi nghỉ",["Children"]="Tiện ích cho trẻ em",["Indoor"]="Trong nhà",["PublicTransport"]="Tiếp cận phương tiện công cộng",["BookingRequired"]="Cần đặt trước",["Luggage"]="Gửi hành lý",["Charging"]="Điểm sạc",["FreeEntry"]="Vào cửa miễn phí",["Vegetarian"]="Có lựa chọn ăn chay"};
 public static readonly Dictionary<string,string> Topics=new(){["Access"]="Đường đi",["Tickets"]="Vé vào cửa",["Queue"]="Xếp hàng",["Parking"]="Gửi xe",["Price"]="Chi phí",["Cleanliness"]="Vệ sinh",["Family"]="Đi cùng gia đình"};
 public static readonly Dictionary<string,string> States=new(){["Draft"]="Bản nháp",["Published"]="Đã công bố",["Hidden"]="Đã ẩn",["Pending"]="Chờ kiểm tra",["Answered"]="Đã trả lời",["Checking"]="Đang xác minh",["Resolved"]="Đã xử lý",["Rejected"]="Không chấp thuận",["Accepted"]="Đã chấp thuận",["Yes"]="Đã xác nhận có",["No"]="Đã xác nhận không có",["Unknown"]="Chưa có thông tin"};
 public static string Kind(string s)=>Kinds.GetValueOrDefault(s,s);
 public static string FieldLabel(string s)=>new Dictionary<string,string>{{"Title","Tiêu đề"},{"Kind","Loại thông tin"},{"Region","Khu vực"},{"Summary","Tóm tắt"},{"Content","Nội dung"},{"Address","Địa chỉ"},{"Latitude","Vĩ độ"},{"Longitude","Kinh độ"},{"LocationNote","Giải thích vị trí"},{"SourceName","Nguồn"},{"SourceUrl","Đường dẫn nguồn"},{"CheckedOn","Ngày kiểm tra"},{"ValidFrom","Áp dụng từ"},{"ValidTo","Áp dụng đến"},{"PriceFrom","Giá từ"},{"PriceTo","Giá đến"},{"PriceUnit","Đơn vị giá"},{"Includes","Bao gồm"},{"Excludes","Trả thêm"},{"Hours","Giờ phục vụ"},{"OpenDays","Ngày mở cửa (1–7)"},{"OpenTime","Giờ mở"},{"CloseTime","Giờ đóng"},{"DurationMinutes","Thời lượng phút"},{"Tags","Chủ đề"},{"TransportMode","Phương tiện"},{"Origin","Xuất phát"},{"Destination","Điểm đến"},{"Contact","Liên hệ"},{"Reason","Lý do"},{"ParentId","Điểm đến/khu vực cha"},{"Status","Trạng thái"}}.GetValueOrDefault(s,s);
 public static string SearchUrl(DiscoveryFilter f,string? kind=null,int? page=null){var values=new Dictionary<string,string?>();foreach(var p in typeof(DiscoveryFilter).GetProperties()){var value=p.GetValue(f);if(value!=null&&value.ToString()!="")values[p.Name]=value is DateOnly d?d.ToString("yyyy-MM-dd"):value is TimeOnly t?t.ToString("HH:mm"):Convert.ToString(value,CultureInfo.InvariantCulture);}if(kind!=null){values["Kind"]=kind=="All"?"":kind;values.Remove("Type");values["Page"]="1";}if(page!=null)values["Page"]=page.ToString();return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/Discovery",values);}
 public static string Without(DiscoveryFilter f,string field,string? feature=null){var source=Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(SearchUrl(f).Split('?').ElementAtOrDefault(1)??"");var values=source.ToDictionary(x=>x.Key,x=>(string?)x.Value.ToString(),StringComparer.OrdinalIgnoreCase);values.Remove(field);values["Page"]="1";if(feature!=null)values["Features"]=string.Join(',',(f.Features??"").Split(',').Where(x=>x!=feature));if(field=="Date")values.Remove("At");if(field=="Lat"){values.Remove("Lng");}if(field=="South")foreach(var k in new[]{"West","North","East"})values.Remove(k);return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/Discovery",values);}
 public static string State(string s)=>States.GetValueOrDefault(s,s);
 public static (List<string> Words,string? Intent) Question(string? input)
 {
  var text=Fold(input);string? intent=null;var skip=new HashSet<string>();
  if(Regex.IsMatch(text,@"\bgia\b(?! (dinh|lai)\b)")||text.Contains("bao nhieu tien")){intent="Price";skip.UnionWith(new[]{"gia","ve","phi","tien","het","ton"});}
  else if(Regex.IsMatch(text,@"\bgio\b")||text.Contains("mo cua")||text.Contains("dong cua")){intent="Hours";skip.UnionWith(new[]{"gio","may","mo","dong","cua","hoat","dong"});}
  else if(text.Contains("dia chi")||text.Contains("o dau")){intent="Address";skip.UnionWith(new[]{"dia","chi","nam","dau"});}
  else if(text.Contains("xe lan")){intent="AccessibleEntrance";skip.UnionWith(new[]{"xe","lan","loi","vao","tiep","can"});}
  else if(text.Contains("gui xe")||text.Contains("do xe")){intent="Parking";skip.UnionWith(new[]{"gui","do","xe","bai","cho"});}
  else if(text.Contains("gui hanh ly")){intent="Luggage";skip.UnionWith(new[]{"gui","hanh","ly","cho"});}
  return(Words(input).Where(x=>!skip.Contains(x)).ToList(),intent);
 }
 public static string Fold(string? s)=>string.Concat((s??"").Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).Replace('đ','d').Replace('Đ','D').ToLowerInvariant().Normalize(NormalizationForm.FormC);
 static readonly (string From,string To)[] Synonyms=[("khach san","luu tru"),("nha nghi","luu tru"),("home stay","luu tru"),("homestay","luu tru"),("resort","luu tru"),("hostel","luu tru"),("biet thu","luu tru"),("villa","luu tru"),("can ho","luu tru"),("quan an","an uong"),("nha hang","an uong"),("quan com","an uong"),("mon an","an uong"),("an gi","an uong"),("do an","an uong"),("am thuc","an uong"),("quan cafe","an uong"),("ca phe","an uong"),("cafe","an uong"),("coffee","an uong"),("tra sua","an uong"),("xe buyt","buyt")];
 /// <summary>Dua tu dong nghia ve cung mot cum (homestay, resort -> luu tru; an gi, am thuc -> an uong).</summary>
 public static string Canon(string folded){foreach(var (from,to) in Synonyms)folded=Regex.Replace(folded,@"\b"+Regex.Escape(from)+@"\b",to);return folded;}
 /// <summary>Cum tu danh gia/cach hoi (ngon, re, dep nhat, bang gi...) khong phai ten noi hay loai dich vu: bo truoc khi tim,
 /// neu khong "quan an ngon o Hoi An" se doi moi muc phai chua chu "ngon". Chi bo theo cum, tranh nham ten rieng (Cao Bằng, Nhật Lệ).</summary>
 public static string StripFiller(string folded)=>Regex.Replace(Regex.Replace(folded,@"\b(gia (re|binh dan|mem|tot)|re nhat|bang (gi|phuong tien gi|xe gi)|noi tieng|o dau|tot nhat|dep nhat|ngon nhat|dang (di|den|thu)|nen (di|den|an|o))\b"," "),@"\b(ngon|re|dep|xin|chill|sang chanh|binh dan|hop ly)\b"," ");
 /// <summary>Cau hoi ve cach di lai ("di Da Lat bang gi", "cach di Ha Giang").</summary>
 public static bool AsksTransport(string folded)=>Regex.IsMatch(folded,@"\b(bang gi|bang xe gi|bang phuong tien gi|cach di|di lai|di chuyen|xe khach|ve xe|ve tau|ve may bay)\b");
 /// <summary>Cau tim gui sang ban do ngoai (Goong): giu dau tieng Viet, chi bo tu danh gia/cach hoi.</summary>
 public static string ExternalQuery(string? q){var t=" "+(q??"").Trim()+" ";t=Regex.Replace(t,@"(?i)\s(giá (rẻ|bình dân|mềm|tốt)|rẻ nhất|bằng (gì|xe gì|phương tiện gì)|nổi tiếng|ở đâu|tốt nhất|đẹp nhất|ngon nhất|nên (đi|đến|ăn|ở))(?=\s)"," ");t=Regex.Replace(t,@"(?i)\s(ngon|rẻ|đẹp|xịn|chill|ở|tại|gần|cho|mình|với)(?=\s)"," ");return Regex.Replace(t,@"\s+"," ").Trim();}
 public static List<string> Words(string? s){var text=StripFiller(Canon(Fold(s)));text=Regex.Replace(text,@"\b\d+\s*(ngay|dem)\b"," ");var stop="di choi ngay dem ghe toi minh ban co nao nhung cac mot nhieu o tai la thi de duoc khong the nao can muon tim kiem thong tin ve gi voi va hay hoac khi cho cua tu den lam sao bao nhieu nhu the nao".Split(' ').ToHashSet();return Regex.Matches(text,@"[\p{L}\p{N}]+").Select(m=>m.Value).Where(w=>w.Length>1&&!stop.Contains(w)).Distinct().Take(10).ToList();}
 public static double Distance(double a,double b,double c,double d){var r=Math.PI/180;var h=Math.Pow(Math.Sin((c-a)*r/2),2)+Math.Cos(a*r)*Math.Cos(c*r)*Math.Pow(Math.Sin((d-b)*r/2),2);return 6371*2*Math.Atan2(Math.Sqrt(h),Math.Sqrt(Math.Max(0,1-h)));}
 public static bool HttpUrl(string? s)=>string.IsNullOrWhiteSpace(s)||(Uri.TryCreate(s,UriKind.Absolute,out var u)&&u.Scheme=="https"&&!string.IsNullOrWhiteSpace(u.Host)&&u.UserInfo.Length==0);
 public static string Link(long id)=>"/Discovery/Entry/"+id;
 /// <summary>Moi thu chi co mot trang: co so -> trang co so, dich vu -> trang dich vu (dat duoc), con lai -> trang tra cuu.</summary>
 public static string LinkTo(DiscoveryEntry e)=>e.BranchId!=null?"/co-so/"+e.BranchId:e.ServiceId!=null?"/Explore/Detail/"+e.ServiceId:Link(e.Id);
 /// <summary>"Thứ 2 – Chủ nhật · 07:00–21:00" tu ngay mo (1=thu 2 ... 7=chu nhat) va gio mo/dong; null khi chua co.</summary>
 public static string? HoursLabel(string? days,TimeOnly? open,TimeOnly? close)
 {
  if(string.IsNullOrEmpty(days)||open==null||close==null)return null;
  var names=new[]{"","Thứ 2","Thứ 3","Thứ 4","Thứ 5","Thứ 6","Thứ 7","Chủ nhật"};
  var set=days.Select(c=>c-'0').Where(d=>d is >=1 and <=7).Distinct().OrderBy(d=>d).ToList();
  string label;
  if(set.Count==7)label="Mỗi ngày";
  else if(set.Count>1&&set[^1]-set[0]==set.Count-1)label=names[set[0]]+" – "+names[set[^1]];
  else label=string.Join(", ",set.Select(d=>names[d]));
  return label+" · "+open.Value.ToString("HH:mm")+"–"+close.Value.ToString("HH:mm");
 }
 public static string? PriceLabel(decimal? from,decimal? to,string? unit)
 {
  if(from==null)return null;
  var text=to!=null&&to!=from?Labels.Money(from)+" – "+Labels.Money(to):"Từ "+Labels.Money(from);
  return text+(string.IsNullOrWhiteSpace(unit)?"":" / "+unit);
 }
 public static bool ActiveOn(DiscoveryEntry e,DateOnly day)=> (e.ValidFrom==null||e.ValidFrom<=day)&&(e.ValidTo==null||e.ValidTo>=day);
 public static bool OpenAt(DiscoveryEntry e,DateOnly day,TimeOnly time){if(e.OpenDays==null||e.OpenTime==null||e.CloseTime==null)return false;var weekday=((int)day.DayOfWeek+6)%7+1;return e.OpenTime<=e.CloseTime?e.OpenDays.Contains(weekday.ToString())&&time>=e.OpenTime&&time<e.CloseTime:(e.OpenDays.Contains(weekday.ToString())&&time>=e.OpenTime)||(e.OpenDays.Contains((weekday==1?7:weekday-1).ToString())&&time<e.CloseTime);}
}

public sealed partial class DiscoveryService(AppDbContext db,TravelService travel,IDongHo clock,INhatKyService audit,IThongBaoService notices,DiaGioiService geo,BranchService branches,Microsoft.Extensions.Caching.Memory.IMemoryCache cache)
{
 const string SearchCollation="Latin1_General_100_CI_AI";
 long Me=>travel.UserId;
 bool Admin=>travel.Role==TravelService.AdminRole;
 IQueryable<DiscoveryEntry> Public(){var services=travel.PublicServices();var publicBranches=branches.PublicBranches();return db.Set<DiscoveryEntry>().Where(e=>e.Status=="Published"&&(e.PlaceId==null||db.DiaDiemDuLich.Any(p=>p.MaDiaDiem==e.PlaceId&&p.DangHienThi))&&(e.ServiceId==null||services.Any(s=>s.MaDichVu==e.ServiceId))&&(e.BranchId==null||publicBranches.Any(b=>b.Id==e.BranchId)));}
 /// <summary>Muc Kham pha dang cong bo (dich vu/dia diem/chi nhanh con hien thi), cho trang lap ke hoach tu loc va xep hang.</summary>
 public IQueryable<DiscoveryEntry> PublicEntries()=>Public();
 public async Task<DiscoveryEntry> PublicEntry(long id)=>await Public().AsNoTracking().SingleOrDefaultAsync(e=>e.Id==id)??throw new BusinessException("Thông tin này chưa được công bố hoặc đã được ẩn.",404);
 public async Task<long?> LegacyId(long? place=null,long? service=null)=>await Public().Where(x=>(place!=null&&x.PlaceId==place)||(service!=null&&x.ServiceId==service)).Select(x=>(long?)x.Id).FirstOrDefaultAsync();
 void Signed()=>travel.RoleRequired(TravelService.Traveler,TravelService.ProviderRole,TravelService.AdminRole);
 static string? Clean(string? s)=>string.IsNullOrWhiteSpace(s)?null:s.Trim();
 void Need(bool v,string message,int status=422)=>travel.Require(v,message,status);
 void Version(object obj,string v)=>travel.CheckVersion(obj,v);
 async Task Hydrate(List<DiscoveryEntry> entries)
 {
  var pids=entries.Where(x=>x.PlaceId!=null).Select(x=>x.PlaceId!.Value).ToList();var sids=entries.Where(x=>x.ServiceId!=null).Select(x=>x.ServiceId!.Value).ToList();
  // Danh sach dai (ban do tai ca nghin muc): tai ca bang thay vi gui hang tram tham so len may chu.
  var places=pids.Count>300?await db.DiaDiemDuLich.AsNoTracking().ToDictionaryAsync(x=>x.MaDiaDiem):await db.DiaDiemDuLich.AsNoTracking().Where(x=>pids.Contains(x.MaDiaDiem)).ToDictionaryAsync(x=>x.MaDiaDiem);
  var services=sids.Count>300?await travel.PublicServices().AsNoTracking().ToDictionaryAsync(x=>x.MaDichVu):await travel.PublicServices().AsNoTracking().Where(x=>sids.Contains(x.MaDichVu)).ToDictionaryAsync(x=>x.MaDichVu);
  foreach(var e in entries){if(e.PlaceId is long pid&&places.TryGetValue(pid,out var p)){e.Title=p.TenDiaDiem;e.Region=p.KhuVuc;e.DonViId=p.DonViId;e.Address=p.DiaChi??e.Address;e.Summary=p.MoTa??e.Summary;}if(e.ServiceId is long sid&&services.TryGetValue(sid,out var s)){e.Title=s.TenDichVu;e.Region=s.KhuVucPhucVu;e.DonViId=s.DonViId;e.Address=s.DiaChiPhucVu??e.Address;e.Summary=s.MoTa??e.Summary;e.PriceFrom=s.GiaThamKhao;e.PriceTo=null;e.PriceUnit=s.DonViGia;e.Hours=s.ThoiGianPhucVu??e.Hours;e.Includes=s.DieuKienPhucVu??e.Includes;e.Tags+=" "+DanhMuc.Ten(s.LoaiDichVu);}}
 }
 /// <summary>Danh sach vung cua cac muc cong khai, dung de nhan ra ten vung trong cau tim. It thay doi nen giu 5 phut (tranh chay bo loc cong khai nang o moi lan tim).</summary>
 async Task<List<string>> KnownRegions()=>(await Microsoft.Extensions.Caching.Memory.CacheExtensions.GetOrCreateAsync(cache,"discovery:regions",async e=>{e.AbsoluteExpirationRelativeToNow=TimeSpan.FromMinutes(5);return await Public().Select(x=>x.Region).Distinct().ToListAsync();}))!;
 public async Task<DiscoverySearchPage> Search(DiscoveryFilter f,bool map=false,bool duyetTatCa=false,bool relaxed=false)
 {
  var coTieuChi=!string.IsNullOrWhiteSpace(f.Q)||!string.IsNullOrWhiteSpace(f.Region)||f.Area!=null||!string.IsNullOrWhiteSpace(f.Kind)||!string.IsNullOrWhiteSpace(f.Type)||!string.IsNullOrWhiteSpace(f.Group)||f.Lat!=null||f.South!=null;
  Need(map||duyetTatCa||coTieuChi,"Nhập từ khóa, chọn điểm đến hoặc loại thông tin để tìm.",400);
  Need(f.Page is >=1 and <=100000&&(f.Q?.Length??0)<=200&&(f.Region?.Length??0)<=100&&(f.Min==null||f.Min>=0)&&(f.Max==null||f.Max>=0),"Điều kiện tìm kiếm không hợp lệ.",400);
  Need(f.Min==null||f.Max==null||f.Min<=f.Max,"Giá đến phải lớn hơn hoặc bằng giá từ.",400);
  var phrase=DiscoveryText.Canon(DiscoveryText.Fold(f.Q));var knownRegions=await KnownRegions();var mentioned=knownRegions.Where(r=>DiscoveryText.Fold(r)!="viet nam"&&Regex.IsMatch(phrase,@"\b"+Regex.Escape(DiscoveryText.Fold(r))+@"\b")).ToList();
  string? placeName=null;
  if(f.Area==null&&string.IsNullOrWhiteSpace(f.Region)){if(await FindPlaceUnit(phrase) is var place&&place!=null){f.Area=place.Value.Id;placeName=place.Value.Name;}else if(mentioned.Count==1)f.Region=mentioned[0];}
  var categoryWords=new HashSet<string>();
  if(string.IsNullOrWhiteSpace(f.Kind)&&string.IsNullOrWhiteSpace(f.Type)){
   if(phrase.Contains("khach san")||phrase.Contains("luu tru")){f.Type="LuuTru";categoryWords.UnionWith(new[]{"luu","tru"});}
   else if(phrase.Contains("quan an")||phrase.Contains("an uong")||phrase.Contains("nha hang")){f.Type="AnUong";categoryWords.UnionWith(new[]{"an","uong"});}
   else if(DiscoveryText.AsksTransport(phrase)){f.Kind="Transport";categoryWords.UnionWith(new[]{"di","lai","chuyen","xe","khach","tau","may","bay"});}
   else if(phrase.Contains("tham quan")){f.Kind="Place";categoryWords.UnionWith(new[]{"tham","quan"});}
  }
  if(phrase.Contains("trong nha")&&!phrase.Contains("khong")){f.Features=string.Join(',',((f.Features??"")+",Indoor").Split(',',StringSplitOptions.RemoveEmptyEntries).Distinct());categoryWords.UnionWith(new[]{"trong","nha"});}
  var intentWords=new HashSet<string>(categoryWords);
  if(placeName!=null)categoryWords.UnionWith(DiscoveryText.Words(placeName));
  categoryWords.UnionWith(new[]{"noi","dia","diem","gan","nhat"});if(mentioned.Count==1)categoryWords.UnionWith(DiscoveryText.Words(mentioned[0]));
  var serviceType=false;string[] groupCodes=[];
  if(!string.IsNullOrEmpty(f.Group)){Need(ServiceKinds.Groups.Any(g=>g.Key==f.Group),"Nhóm không hợp lệ.",400);groupCodes=ServiceKinds.All.Where(k=>k.Active&&k.Group==f.Group).Select(k=>k.Code).ToArray();serviceType=true;}
  if(!string.IsNullOrEmpty(f.Type)){var type=DanhMuc.ChuanHoa(f.Type);if(type=="DiaDiem")f.Kind="Place";else if(ServiceKinds.Get(type)!=null)serviceType=true;else Need(false,"Loại dịch vụ không hợp lệ.",400);}
  Need(string.IsNullOrEmpty(f.Kind)||DiscoveryText.Kinds.ContainsKey(f.Kind),"Loại thông tin không hợp lệ.",400);Need(new[]{"relevance","updated","distance","price"}.Contains(f.Sort),"Cách sắp xếp không hợp lệ.",400);
  var wanted=(f.Features??"").Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Distinct().ToArray();Need(wanted.Length<=12&&wanted.All(DiscoveryText.Features.ContainsKey),"Tiện ích tìm kiếm không hợp lệ.",400);
  Need((f.Lat==null)==(f.Lng==null)&&(f.Lat==null||(f.Lat>=-90&&f.Lat<=90&&f.Lng>=-180&&f.Lng<=180))&&f.RadiusKm is >=.1 and <=200,"Vị trí hoặc phạm vi tìm kiếm không hợp lệ.",400);
  var bounds=new[]{f.South,f.West,f.North,f.East};Need(bounds.All(x=>x==null)||(bounds.All(x=>x!=null)&&f.South>=-90&&f.North<=90&&f.West>=-180&&f.East<=180&&f.South<f.North&&f.West<f.East),"Khung bản đồ không hợp lệ.",400);
  var query=Public().AsNoTracking();var question=DiscoveryText.Question(f.Q);var words=relaxed?new List<string>():question.Words.Where(x=>!categoryWords.Contains(x)).ToList();var all=Public().AsNoTracking();
  string? unitPath=null;
  if(f.Area is long unitId){unitPath=await geo.PathText(unitId);Need(unitPath.Length>0,"Khu vực đã chọn không tồn tại.",400);var subtree=geo.SubtreeQuery(unitId);query=query.Where(e=>e.DonViId!=null&&subtree.Contains(e.DonViId.Value));}
  else if(!string.IsNullOrWhiteSpace(f.Region)){var region=f.Region.Trim();query=query.Where(e=>EF.Functions.Collate(e.Region,SearchCollation)==region);}
  if(!string.IsNullOrWhiteSpace(f.Kind))query=query.Where(e=>e.Kind==f.Kind);
  if(serviceType)
  {
   var codes=groupCodes.Length>0?groupCodes:[DanhMuc.ChuanHoa(f.Type!)];
   static string OldLabel(string code)=>code switch{"PhuongTien"=>"Phương tiện","HoatDong"=>"Hoạt động",_=>""};
   // Nhan hien tai va nhan cu (chi muc tim kiem tao truoc khi doi nhan van con nhan cu trong Tags).
   var labels=codes.SelectMany(c=>new[]{DanhMuc.Ten(c),OldLabel(c)}).Where(x=>x.Length>0).Distinct().Take(8).ToList();
   while(labels.Count<8)labels.Add("");
   string l0=labels[0],l1=labels[1],l2=labels[2],l3=labels[3],l4=labels[4],l5=labels[5],l6=labels[6],l7=labels[7];
   var legacyCodes=codes.Concat(labels).ToArray();
   query=query.Where(e=>(e.Kind=="Service"&&((e.ServiceId==null&&(e.Tags.Contains(l0)||e.Tags.Contains(l1)||e.Tags.Contains(l2)||e.Tags.Contains(l3)||e.Tags.Contains(l4)||e.Tags.Contains(l5)||e.Tags.Contains(l6)||e.Tags.Contains(l7)))||(e.ServiceId!=null&&db.DichVuDuLich.Any(s=>s.MaDichVu==e.ServiceId&&legacyCodes.Contains(s.LoaiDichVu)))))||(e.Kind=="Guide"&&(e.Tags.Contains(l0)||e.Tags.Contains(l1)||e.Tags.Contains(l2)||e.Tags.Contains(l3)||e.Tags.Contains(l4)||e.Tags.Contains(l5)||e.Tags.Contains(l6)||e.Tags.Contains(l7))));
  }
  foreach(var code in wanted)query=query.Where(e=>db.Set<DiscoveryFeature>().Any(a=>a.EntryId==e.Id&&a.Code==code&&a.State=="Yes"));
  foreach(var word in words){var needle=word.Length<=3?" "+word+" ":" "+word;query=query.Where(e=>EF.Functions.Collate((" "+e.Title+" "+e.Region+" "+e.Summary+" "+e.Tags+" "+e.Body+" ").Replace("đ","d").Replace("Đ","D").Replace(","," ").Replace("."," ").Replace("-"," ").Replace("("," ").Replace(")"," ").Replace(":"," ").Replace("\n"," "),SearchCollation).Contains(needle)||db.Set<DiscoveryQuestion>().Any(a=>a.EntryId==e.Id&&a.Status=="Answered"&&EF.Functions.Collate((a.Question+" "+a.Answer).Replace("đ","d").Replace("Đ","D"),SearchCollation).Contains(word)));}
  if(f.Date is DateOnly date)query=query.Where(e=>(e.ValidFrom==null||e.ValidFrom<=date)&&(e.ValidTo==null||e.ValidTo>=date)&&(e.ServiceId==null||!db.DichVuDuLich.Any(s=>s.MaDichVu==e.ServiceId&&s.TamNgungTu!=null&&s.TamNgungTu<=date&&(s.TamNgungDen==null||s.TamNgungDen>=date)))); else query=query.Where(e=>e.ValidTo==null||e.ValidTo>=TravelService.Today);
  // Published service prices remain owned by the original service, never by the enrichment copy.
  if(f.Min!=null)query=query.Where(e=>e.ServiceId!=null?db.DichVuDuLich.Any(s=>s.MaDichVu==e.ServiceId&&s.GiaThamKhao>=f.Min):e.PriceFrom>=f.Min);
  if(f.Max!=null)query=query.Where(e=>e.ServiceId!=null?db.DichVuDuLich.Any(s=>s.MaDichVu==e.ServiceId&&s.GiaThamKhao<=f.Max):e.PriceFrom<=f.Max);
  if(!string.IsNullOrWhiteSpace(f.Unit))query=query.Where(e=>e.ServiceId!=null?db.DichVuDuLich.Any(s=>s.MaDichVu==e.ServiceId&&s.DonViGia==f.Unit):e.PriceUnit==f.Unit);
  if(f.South!=null)query=query.Where(e=>e.Latitude>=(decimal)f.South&&e.Latitude<=(decimal)f.North!&&e.Longitude>=(decimal)f.West!&&e.Longitude<=(decimal)f.East!);
  if(f.Lat!=null){var lat=f.Lat.Value;var lng=f.Lng!.Value;var dy=f.RadiusKm/110.5;var dx=f.RadiusKm/(111.32*Math.Max(.01,Math.Cos(lat*Math.PI/180)));query=query.Where(e=>e.Latitude>=(decimal)(lat-dy)&&e.Latitude<=(decimal)(lat+dy)&&e.Longitude>=(decimal)(lng-dx)&&e.Longitude<=(decimal)(lng+dx));}
  if(map)query=query.Where(e=>e.Latitude!=null);
  var total=await query.CountAsync();// Sap xep tren cot hep roi moi tai noi dung: tranh xin cap bo nho lon cho phep sap xep cac dong co Body dai (LocalDB it bo nho se cho rat lau).
  var idQuery=query.OrderByDescending(e=>e.Title==f.Q).ThenByDescending(e=>e.Kind=="Destination").ThenByDescending(e=>e.UpdatedAt).ThenBy(e=>e.Id).Select(e=>e.Id).Take(1500);
  var ids=await idQuery.ToListAsync();
  var order=new Dictionary<long,int>();for(var n=0;n<ids.Count;n++)order[ids[n]]=n;
  // Tai noi dung bang truy van con (khong gui danh sach ma dai len may chu, khong sap xep dong rong).
  var list=await db.Set<DiscoveryEntry>().AsNoTracking().Where(e=>idQuery.Contains(e.Id)).ToListAsync();
  list=list.Where(e=>order.ContainsKey(e.Id)).OrderBy(e=>order[e.Id]).ToList();await Hydrate(list);
  var cards=list.Select(e=>new DiscoveryCard(e,f.Lat!=null&&e.Latitude!=null?DiscoveryText.Distance(f.Lat.Value,f.Lng!.Value,(double)e.Latitude.Value,(double)e.Longitude!.Value):null)).ToList();
  if(f.Lat!=null)cards=cards.Where(c=>c.DistanceKm<=f.RadiusKm).ToList();if(f.At!=null){Need(f.Date!=null,"Chọn ngày để tìm theo giờ mở cửa.",400);cards=cards.Where(c=>DiscoveryText.OpenAt(c.Entry,f.Date!.Value,f.At.Value)).ToList();}
  if(f.Lat!=null||f.At!=null||total<=1500)total=cards.Count;
  var mixed=cards.Where(c=>c.Entry.PriceFrom!=null).Select(c=>c.Entry.PriceUnit??"Chưa công bố").Distinct().Count()>1;
  if(f.Sort=="price")Need(!mixed,"Chọn cùng đơn vị giá trước khi sắp xếp theo giá.",400);
  cards=f.Sort switch{"distance"=>cards.OrderBy(c=>c.DistanceKm??double.MaxValue).ThenBy(c=>c.Entry.Id).ToList(),"price"=>cards.OrderBy(c=>c.Entry.PriceFrom??decimal.MaxValue).ThenBy(c=>c.Entry.Id).ToList(),"updated"=>cards.OrderByDescending(c=>c.Entry.CheckedOn).ThenBy(c=>c.Entry.Id).ToList(),_=>cards.OrderByDescending(c=>Relevance(c.Entry,f.Q,words)).ThenByDescending(c=>c.Entry.Kind=="Destination").ThenBy(c=>c.Entry.Title).ThenBy(c=>c.Entry.Id).ToList()};
  var answerQuery=db.Set<DiscoveryQuestion>().AsNoTracking().Where(a=>a.Status=="Answered"&&query.Any(e=>e.Id==a.EntryId));
  if(!string.IsNullOrWhiteSpace(f.Region))answerQuery=answerQuery.Where(a=>all.Any(e=>e.Id==a.EntryId&&e.Region==f.Region));
  foreach(var word in words)answerQuery=answerQuery.Where(a=>EF.Functions.Collate((a.Question+" "+a.Answer).Replace("đ","d").Replace("Đ","D"),SearchCollation).Contains(word));
  var snippets=new List<DiscoverySnippet>();
  if(!map&&question.Intent!=null){foreach(var card in cards.Take(3)){var e=card.Entry;string answer;if(question.Intent=="Price")answer=e.PriceFrom!=null?$"Giá tham khảo: {Labels.Money(e.PriceFrom)} / {e.PriceUnit??"chưa công bố đơn vị"}. Đối chiếu hạng mục và điều kiện áp dụng trước khi chọn.":"Chưa có mức giá xác nhận trong thông tin đang công bố. Bạn có thể hỏi đơn vị quản lý tại mục Hỏi đáp.";else if(question.Intent=="Hours")answer=e.Hours??"Chưa có giờ phục vụ đã được xác nhận. Kiểm tra nguồn hoặc gửi câu hỏi trước khi đến.";else if(question.Intent=="Address")answer=(e.Address??"Chưa công bố địa chỉ chi tiết.")+" "+e.LocationNote;else{var feature=await db.Set<DiscoveryFeature>().AsNoTracking().SingleOrDefaultAsync(x=>x.EntryId==e.Id&&x.Code==question.Intent);answer=DiscoveryText.Features[question.Intent]+": "+DiscoveryText.State(feature?.State??"Unknown")+". "+(feature?.Note??"Gửi câu hỏi tại địa điểm để làm rõ điều kiện cụ thể.");}snippets.Add(new(e.Id,e.Title,answer,e.ServiceId!=null?"Thông tin dịch vụ đang công bố":e.SourceName,e.ServiceId!=null?"/Explore/Detail/"+e.ServiceId:e.SourceUrl,e.ServiceId!=null?null:e.CheckedOn));}}
  // Khong co muc nao chua du moi tu khoa nhung cau tim da chi ro loai (vd "homestay Da Lat yen tinh"): bo tu khoa,
  // (chi khi biet loai: "ATM Hue" ma hien moi muc o Hue thi vo ich, de goi y ban do ngoai lo),
  // hien moi muc dung noi/loai do va noi ro tu nao da bo, thay vi tra ve trang rong.
  if(!map&&!relaxed&&cards.Count==0&&words.Count>0&&(!string.IsNullOrWhiteSpace(f.Kind)||serviceType))
  {var loose=await Search(f,map,duyetTatCa,relaxed:true);if(loose.Total>0)return loose with{DroppedTerms=words,ExternalDestination=placeName??f.Region};}
  DestinationHint? hint=null;if(!map&&cards.Count==0)hint=await NearbyHint(f,phrase,intentWords);
  return new(f,cards.Skip(map?0:(f.Page-1)*20).Take(map?1500:20).ToList(),Math.Min(total,1500),knownRegions.OrderBy(x=>x).ToList(),words,words.Count>0?await answerQuery.OrderByDescending(a=>a.AnsweredAt).Take(3).ToListAsync():[],await all.Where(e=>e.Kind=="Destination").OrderBy(e=>e.Title).Take(6).ToListAsync(),mixed,question.Intent,snippets,cards.Count==0?await all.Where(e=>e.Kind=="Guide"||e.Kind=="Transport").OrderBy(e=>e.Id).Take(3).ToListAsync():[],unitPath,hint){ExternalDestination=placeName??f.Region};
 }
 public async Task<object> Suggest(string? q)
 {
  if(string.IsNullOrWhiteSpace(q)||q.Length<2||q.Length>100)return Array.Empty<object>();
  var word=DiscoveryText.Fold(q.Trim());
  // Cot hep (khong keo Body/nvarchar(max)) de goi y nhanh, nhat la khi may thieu bo nho; khong dong bo lai tieu de tu dich vu/dia diem.
  var rows=await Public().AsNoTracking()
   .Where(e=>EF.Functions.Collate((e.Title+" "+e.Region+" "+e.Tags+" "+e.Summary).Replace("đ","d").Replace("Đ","D"),SearchCollation).Contains(word))
   .Select(e=>new{e.Id,e.Title,e.Kind,e.DonViId,e.BranchId,e.Latitude,e.Longitude})
   .OrderByDescending(e=>e.Kind=="Destination").ThenBy(e=>e.Title).Take(8).ToListAsync();
  var items=new List<object>();
  var areaHits=(await geo.Search(q,12)).Where(h=>h.Level<=2).Take(3).ToList();var areaIds=areaHits.Select(h=>h.Id).ToHashSet();
  foreach(var h in areaHits)items.Add(new{id=h.Id,title=h.FullName,kind="Điểm đến · "+h.Path,url="/diem-den/"+h.Id,lat=(decimal?)null,lng=(decimal?)null});
  items.AddRange(rows.Where(e=>!(e.Kind=="Destination"&&e.DonViId!=null&&areaIds.Contains(e.DonViId.Value))).Select(e=>(object)new{id=e.Id,title=e.Title,kind=DiscoveryText.Kind(e.Kind),url=e.BranchId!=null?"/co-so/"+e.BranchId:DiscoveryText.Link(e.Id),lat=e.Latitude,lng=e.Longitude}));
  return items;
 }
 /// <summary>Mục tra cứu gắn với một cơ sở (hỏi đáp, kinh nghiệm, điều kiện) để hiện trên trang cơ sở; null nếu cơ sở chưa có mục.</summary>
 public async Task<DiscoveryDetailPage?> ForBranch(long branchId,string? topic=null){var id=await Public().Where(e=>e.BranchId==branchId).OrderBy(e=>e.Id).Select(e=>(long?)e.Id).FirstOrDefaultAsync();return id==null?null:await Detail(id.Value,topic:topic);}
 public async Task<DiscoveryDetailPage> Detail(long id,DiscoveryCommand? input=null,string? topic=null)
 {
  var e=await PublicEntry(id);await Hydrate([e]);Need(string.IsNullOrEmpty(topic)||DiscoveryText.Topics.ContainsKey(topic),"Chủ đề kinh nghiệm không hợp lệ.",400);
  var related=await Public().AsNoTracking().Where(r=>r.Id!=id&&(r.ParentId==id||(e.ParentId!=null&&r.ParentId==e.ParentId)||r.Region==e.Region)).OrderByDescending(r=>r.ParentId==id).ThenBy(r=>r.Id).Take(100).ToListAsync();await Hydrate(related);
  var cards=related.Select(r=>new DiscoveryCard(r,e.Latitude!=null&&r.Latitude!=null?DiscoveryText.Distance((double)e.Latitude.Value,(double)e.Longitude!.Value,(double)r.Latitude.Value,(double)r.Longitude!.Value):null)).OrderBy(r=>r.DistanceKm??double.MaxValue).Take(8).ToList();
  var questions=await db.Set<DiscoveryQuestion>().AsNoTracking().Where(q=>q.EntryId==id&&(q.Status=="Answered"||q.OwnerId==Me&&Me>0)).OrderByDescending(q=>q.CreatedAt).Take(30).ToListAsync();
  var experiences=await db.Set<DiscoveryExperience>().AsNoTracking().Where(q=>q.EntryId==id&&(q.Status=="Published"||q.OwnerId==Me&&Me>0)&&(topic==null||q.Topics.Contains(topic))).OrderByDescending(q=>q.VisitedOn).Take(30).ToListAsync();
  var ids=questions.Select(q=>q.OwnerId).Concat(questions.Where(q=>q.AnsweredBy!=null).Select(q=>q.AnsweredBy!.Value)).Concat(experiences.Select(q=>q.OwnerId)).Distinct().ToList();
  return new(e,await db.Set<DiscoveryFeature>().AsNoTracking().Where(a=>a.EntryId==id).ToListAsync(),await db.Set<DiscoveryPrice>().AsNoTracking().Where(a=>a.EntryId==id&&a.Active).OrderBy(a=>a.Id).ToListAsync(),cards,questions,experiences,await Names(ids),await db.Set<DiscoveryRevision>().AsNoTracking().Where(r=>r.EntryId==id&&r.Public).OrderByDescending(r=>r.Id).Take(5).Select(r=>new DiscoveryRevision{Id=r.Id,EntryId=r.EntryId,Summary=r.Summary,CreatedAt=r.CreatedAt,Public=true}).ToListAsync(),Me>0&&await db.Set<DiscoveryFollow>().AnyAsync(x=>x.EntryId==id&&x.OwnerId==Me&&x.Active),input??new(){EntryId=id});
 }
 async Task<Dictionary<long,string>> Names(List<long> ids)=>await db.HoSoNguoiDung.AsNoTracking().Where(p=>ids.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p=>p.MaTaiKhoan,p=>p.TenHienThi);
 public async Task<List<DiscoveryDetailPage>> Compare(IEnumerable<long> ids){var keys=ids.Distinct().ToList();Need(keys.Count is >=2 and <=4,"Chọn từ 2 đến 4 lựa chọn để so sánh.",400);var conHien=await Public().Where(e=>keys.Contains(e.Id)).Select(e=>e.Id).ToListAsync();var rows=new List<DiscoveryDetailPage>();foreach(var id in keys.Where(conHien.Contains))rows.Add(await Detail(id)); /* đặc tả 4.178: chỉ lấy mục còn công bố, không có thì trả rỗng */Need(rows.Select(x=>x.Entry.Kind).Distinct().Count()<=1,"Chỉ so sánh các lựa chọn cùng loại.",400);return rows;}
}
