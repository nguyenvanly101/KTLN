using System.Globalization;
using System.Text.RegularExpressions;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed class DraftItem
{
 public long Id { get; set; }
 public int Day { get; set; }
 public string? Time { get; set; }
 public string Content { get; set; }="";
 public decimal? Cost { get; set; }
 public long? ServiceId { get; set; }
 public long? PlaceId { get; set; }
 public string? Kind { get; set; }
 /// <summary>Thoi luong (phut) cua hang muc, de phat hien chong gio va gio dong cua.</summary>
 public int? Duration { get; set; }
 /// <summary>Thoi gian di chuyen truoc hang muc (phut), chi doc: dien tu trang tuyen duong.</summary>
 public int? Travel { get; set; }
 /// <summary>Toa do (chi doc) tu Kham pha, de canh bao di xa trong ngay va goi y lich gan nhau.</summary>
 public double? Lat { get; set; }
 public double? Lng { get; set; }
}
public sealed class DayNoteDto
{
 public int Day { get; set; }
 public string Text { get; set; }="";
}
public sealed class PlanDraft
{
 public List<DayNoteDto> Notes { get; set; }=[];
 public long Id { get; set; }
 public string Name { get; set; }="";
 public string Destination { get; set; }="";
 public DateOnly? Start { get; set; }
 public int Days { get; set; }=3;
 public decimal? Budget { get; set; }
 public List<DraftItem> Items { get; set; }=[];
 /// <summary>Chi doc (khong nhan tu trinh duyet): don dat con hieu luc cua chuyen va gio mo cua cua cac hang muc.</summary>
 public List<BoardBooking> Bookings { get; set; }=[];
 public Dictionary<string,OpenHours> Hours { get; set; }=[];
}
public sealed record RoutePointDto(string Kind,string Name,double Lat,double Lng,long? ActivityId,bool Done=false,string? Time=null);
/// <summary>Mot chang: LineFrom..LineTo (khong gom LineTo) la doan cua chang nay trong Line cua ca tuyen.</summary>
public sealed record RouteLegDto(int From,int To,double Km,double Minutes,bool Estimated,int LineFrom=0,int LineTo=0);
public sealed record PlanRouteDto(int Day,string Mode,List<RoutePointDto> Points,List<RouteLegDto> Legs,List<double[]> Line,double TotalKm,double TotalMinutes,int Skipped,bool AnyEstimated,RouteSuggestDto? Suggest=null,int DoneCount=0,bool FromHere=false);
/// <summary>Thu tu di ngan hon cho cac diem dung trong ngay (giu nguyen diem xuat phat va ket thuc). Order: ma hoat dong theo thu tu moi.</summary>
public sealed record RouteSuggestDto(List<long> Order,List<string> Names,double Minutes,double Km,double SavedMinutes,double SavedKm,bool Estimated);
public sealed class RouteReorderInput{public int Day{get;set;}public List<long> Order{get;set;}=[];}
public sealed record PlanEditor(PlanDraft Draft,bool IsOwner,long? GroupId,List<string> MemberNames);
public sealed record PlanMapPoint(string Name,string Title,double Lat,double Lng);
/// <summary>Don dat con hieu luc gan voi chuyen, hien tren tung ngay cua trang lap ke hoach (khong sua o day).</summary>
public sealed record BoardBooking(long Id,long ServiceId,string Name,int Day,int EndDay,decimal? Cost,string Status,bool Confirmed,string? Group,int People,string? Time=null,string? StartText=null,string? EndText=null,int? Duration=null);
public sealed record PickItem(long? EntryId,long? ServiceId,long? PlaceId,string Name,string Kind,string KindLabel,string Group,string Region,string? Summary,string? Address,string? Hours,string? Contact,decimal? PriceFrom,decimal? PriceTo,string? Unit,string? Photo,double? Lat,double? Lng,double? Rating,int Reviews,bool Saved,string? Url,string? OpenDays=null,string? Open=null,string? Close=null,int? Duration=null);
public sealed record PickPage(List<PickItem> Items,int Total,int Page,int PageSize,bool HasMore=false);
public sealed record DestHit(string Name,string? Path,long? AreaId,int Level,string Source,string? Summary,string? Photo,double? Lat,double? Lng);

/// <summary>Lap ke hoach tren mot trang: tai ban nhap, luu ca chuyen di va lich trinh mot lan, xoa chuyen di, goi y dich vu va diem den.</summary>
public sealed class PlanBoardService(AppDbContext context,IHttpContextAccessor accessor,IWebHostEnvironment environment,IConfiguration configuration,IServiceProvider provider,ReviewService reviews,DiscoveryService discovery,DiaGioiService geo,GoongPlacesService goong)
 : NghiepVuService(context,accessor,environment,configuration,provider)
{
 TravelService Travel=>Resolve<TravelService>();
 static readonly string[] Junk=["Theo cơ sở","kiểm thử","Xã ","Huyện ","Phường "];

 // ------------------------------------------------------------ tai ban nhap
 /// <summary>Nhom dich vu (Stay, Eat, Move...) cua tung hoat dong gan dich vu trong chuyen di, de goi y ly do su co dung loai.</summary>
 public async Task<Dictionary<long,string>> ActivityGroups(long planId)
 {
  var acts=await Travel.Activities(planId);
  var ids=acts.Where(a=>a.MaDichVu!=null).Select(a=>a.MaDichVu!.Value).Distinct().ToList();
  if(ids.Count==0)return new();
  var kinds=await db.DichVuDuLich.AsNoTracking().Where(d=>ids.Contains(d.MaDichVu)).ToDictionaryAsync(d=>d.MaDichVu,d=>d.LoaiDichVu);
  return acts.Where(a=>a.MaDichVu!=null&&kinds.ContainsKey(a.MaDichVu.Value)).ToDictionary(a=>a.MaHoatDong,a=>ServiceKinds.Get(kinds[a.MaDichVu!.Value])?.Group??"Other");
 }
 public async Task<PlanEditor> Load(long id)
 {
  RoleRequired(Traveler);
  var plan=await Travel.SharedPlan(id);var acts=await Travel.Activities(id);
  var serviceIds=acts.Where(a=>a.MaDichVu!=null).Select(a=>a.MaDichVu!.Value).Distinct().ToList();
  var kinds=serviceIds.Count==0?new Dictionary<long,string>():await db.DichVuDuLich.AsNoTracking().Where(d=>serviceIds.Contains(d.MaDichVu)).ToDictionaryAsync(d=>d.MaDichVu,d=>d.LoaiDichVu);
  var draft=new PlanDraft{Id=plan.MaKeHoach,Name=plan.TenKeHoach,Destination=plan.NoiDen,Start=plan.NgayBatDau,Days=plan.NgayKetThuc.DayNumber-plan.NgayBatDau.DayNumber+1,Budget=plan.NganSachDuKien,
   Items=acts.OrderBy(a=>a.Ngay).ThenBy(a=>a.Gio).ThenBy(a=>a.ThuTu).Select(a=>new DraftItem{Id=a.MaHoatDong,Day=a.Ngay.DayNumber-plan.NgayBatDau.DayNumber+1,Time=a.Gio?.ToString("HH:mm"),Content=a.NoiDung,Cost=a.ChiPhiDuKien,ServiceId=a.MaDichVu,PlaceId=a.MaDiaDiem,Kind=a.MaDichVu!=null&&kinds.TryGetValue(a.MaDichVu.Value,out var k)?ServiceKinds.Get(k)?.Group:a.NhomHoatDong??(a.MaDiaDiem!=null?"Place":null),Duration=a.ThoiLuongPhut,Travel=a.DiChuyenTruocPhut,Lat=(double?)a.ViDo,Lng=(double?)a.KinhDo}).ToList()};
  // Moi hang muc co toa do (co so cua dich vu, dia diem, hoac diem lay tu ban do) de trang sua tinh quang duong va goi y gan nhau.
  var pts=await Resolve<PlanCheckService>().Coords(acts);
  foreach(var it in draft.Items)if(it.Id>0&&pts.TryGetValue(it.Id,out var pt)){it.Lat=pt.Lat;it.Lng=pt.Lng;}
  var live=(await db.YeuCauDatDichVu.AsNoTracking().Where(b=>b.MaKeHoach==id).ToListAsync()).Where(PlanRules.Live).ToList();
  if(live.Count>0)
  {
   var bIds=live.Select(b=>b.MaDichVu).Distinct().ToList();
   var svc=await db.DichVuDuLich.AsNoTracking().Where(x=>bIds.Contains(x.MaDichVu)).ToDictionaryAsync(x=>x.MaDichVu,x=>new{x.TenDichVu,x.LoaiDichVu});
   var bt=await Resolve<PlanCheckService>().Times(live);
   draft.Bookings=live.OrderBy(b=>b.NgayBatDau).Select(b=>new BoardBooking(b.MaYeuCau,b.MaDichVu,svc[b.MaDichVu].TenDichVu,b.NgayBatDau.DayNumber-plan.NgayBatDau.DayNumber+1,PlanRules.LastDay(b).DayNumber-plan.NgayBatDau.DayNumber+1,b.ChiPhiDuKien,Labels.Status(b.TrangThai.ToString()),b.TrangThai is TrangThaiYeuCau.DaXacNhan or TrangThaiYeuCau.HoanThanh or TrangThaiYeuCau.ThucHienMotPhan,ServiceKinds.Get(svc[b.MaDichVu].LoaiDichVu)?.Group,b.SoNguoi,bt[b.MaYeuCau].Stay?null:bt[b.MaYeuCau].Time?.ToString("HH:mm"),bt[b.MaYeuCau].Start,bt[b.MaYeuCau].End,bt[b.MaYeuCau].Duration??PlanRules.DefaultMinutes(bt[b.MaYeuCau].Group))).ToList();
  }
  draft.Hours=await Resolve<PlanCheckService>().Hours(acts.Where(a=>a.MaDichVu!=null).Select(a=>a.MaDichVu!.Value),acts.Where(a=>a.MaDiaDiem!=null).Select(a=>a.MaDiaDiem!.Value));
  draft.Notes=(await db.Set<TripDayNote>().AsNoTracking().Where(n=>n.PlanId==id).OrderBy(n=>n.DayNo).ToListAsync()).Select(n=>new DayNoteDto{Day=n.DayNo,Text=n.Note}).ToList();
  var members=await Resolve<TripShareService>().Members(id);
  return new(draft,plan.MaTaiKhoan==UserId,await Resolve<ChatService>().TripGroupFor(id),members.Members.Where(m=>m.IsOwner||m.Accepted).Select(m=>m.Name).ToList());
 }

 // ------------------------------------------------------------ luu mot lan
 public async Task<long> Save(PlanDraft d)
 {
  RoleRequired(Traveler);
  var name=(d.Name??"").Trim();Require(name.Length is >=1 and <=150,"Nhập tên chuyến đi (tối đa 150 ký tự).",422);
  var dest=(d.Destination??"").Trim();Require(dest.Length is >=2 and <=200,"Chọn điểm đến.",422);
  Require(d.Days is >=1 and <=30,"Số ngày từ 1 đến 30.",422);
  Require(d.Start!=null,"Chọn ngày đi.",422);
  Require(d.Budget==null||d.Budget is >=0 and <=1_000_000_000,"Ngân sách từ 0 đến 1.000.000.000 ₫.",422);
  Require(d.Items.Count<=300,"Mỗi chuyến đi tối đa 300 hạng mục.",422);
  foreach(var n in d.Notes){Require(n.Day>=1&&n.Day<=d.Days,"Ghi chú nằm ngoài các ngày của chuyến đi.",422);Require((n.Text??"").Trim().Length<=1000,"Ghi chú mỗi ngày tối đa 1000 ký tự.",422);}
  var start=d.Start!.Value;var end=start.AddDays(d.Days-1);
  var clean=new List<(DraftItem Item,TimeOnly? Time,string Content)>();
  foreach(var i in d.Items)
  {
   var content=(i.Content??"").Trim();
   Require(content.Length is >=1 and <=300,"Mỗi hạng mục cần có tên (tối đa 300 ký tự).",422);
   Require(i.Day>=1&&i.Day<=d.Days,"Hạng mục \""+content+"\" nằm ngoài các ngày của chuyến đi.",422);
   Require(i.Cost==null||i.Cost is >=0 and <=1_000_000_000,"Chi phí của \""+content+"\" không hợp lệ.",422);
   TimeOnly? time=null;
   if(!string.IsNullOrWhiteSpace(i.Time)){Require(TimeOnly.TryParseExact(i.Time,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out var t),"Giờ của \""+content+"\" cần dạng HH:mm.",422);time=TimeOnly.ParseExact(i.Time,"HH:mm",CultureInfo.InvariantCulture);}
   Require(i.Duration==null||i.Duration is >=5 and <=1440,"Thời lượng của \""+content+"\" từ 5 phút đến 24 giờ.",422);
   clean.Add((i,time,content));
  }
  long id=d.Id;var oldStart=start;
  // Ca lan luu la mot giao dich: loi o bat ky buoc nao thi khong mat hang muc nao (truoc day xoa xong moi bao loi ngay).
  await Execute(async()=>{
  id=d.Id;
  if(id==0)
  {
   Require(start>=TravelService.Today,"Ngày đi không được trong quá khứ.",422);
   id=await Travel.SavePlan(new PlanInput{Id=0,Version="0",Name=name,Destination=dest,Start=start,End=end,Budget=d.Budget});
  }
  else
  {
   var plan=await Travel.SharedPlan(id);var owner=plan.MaTaiKhoan==UserId;oldStart=plan.NgayBatDau;
   var existing=await Travel.Activities(id);
   var keep=clean.Where(c=>c.Item.Id>0).Select(c=>c.Item.Id).ToHashSet();
   Require(keep.All(k=>existing.Any(e=>e.MaHoatDong==k)),"Có hạng mục không còn trong chuyến đi. Hãy tải lại trang.",409);
   foreach(var gone in existing.Where(e=>!keep.Contains(e.MaHoatDong)).ToList())
    await Travel.DeleteActivity(new CommandInput{Id=gone.MaHoatDong,Version=TravelService.Token((await Travel.SharedPlan(id)).RowVersion)});
   plan=await Travel.SharedPlan(id);
   var infoChanged=name!=plan.TenKeHoach||dest!=plan.NoiDen||start!=plan.NgayBatDau||end!=plan.NgayKetThuc||d.Budget!=plan.NganSachDuKien;
   if(infoChanged)
   {
    Require(owner,"Chỉ chủ chuyến đi mới đổi được tên, điểm đến, ngày và ngân sách.",403);
    // Ngay cua tung hang muc duoc dat lai ngay ben duoi theo "Ngay thu may" ma nguoi dung xep.
    await Travel.SavePlan(new PlanInput{Id=id,Version=TravelService.Token(plan.RowVersion),Name=name,Destination=dest,Start=start,End=end,Budget=d.Budget,Status=plan.TrangThai.ToString(),KeepActivities=true});
   }
  }
  var current=(await Travel.Activities(id)).ToDictionary(a=>a.MaHoatDong);
  var planStart=(await Travel.SharedPlan(id)).NgayBatDau;
  foreach(var (item,time,content) in clean)
  {
   var date=planStart.AddDays(item.Day-1);
   if(item.Id>0&&current.TryGetValue(item.Id,out var a))
   {
    var free=item.ServiceId==null&&item.PlaceId==null;
    var group=item.ServiceId==null&&item.Kind!=null&&ServiceKinds.Groups.Any(g=>g.Key==item.Kind)?item.Kind:null;
    var samePoint=a.NhomHoatDong==group&&(!free||((double?)a.ViDo==(item.Lat is double la?Math.Round(la,6):null)&&(double?)a.KinhDo==(item.Lng is double lo?Math.Round(lo,6):null)));
    if(a.Ngay==date&&a.Gio==time&&a.NoiDung==content&&a.ChiPhiDuKien==item.Cost&&a.MaDichVu==item.ServiceId&&a.MaDiaDiem==item.PlaceId&&a.ThoiLuongPhut==item.Duration&&samePoint)continue;
    // Giu thoi gian di chuyen da tinh khi hang muc van o cung ngay thu may va cung gio (diem lien truoc khong doi).
    var sameSlot=a.Gio==time&&a.Ngay.DayNumber-oldStart.DayNumber==item.Day-1;
    await Travel.SaveActivity(new ActivityInput{Id=a.MaHoatDong,PlanId=id,Version=TravelService.Token((await Travel.SharedPlan(id)).RowVersion),Date=date,Time=time,Content=content,Cost=item.Cost,ServiceId=item.ServiceId,PlaceId=item.PlaceId,UpdateTiming=true,DurationMinutes=item.Duration,TravelMinutes=sameSlot?a.DiChuyenTruocPhut:null,SetPoint=true,Lat=item.Lat,Lng=item.Lng,Group=item.Kind});
   }
   else await Travel.SaveActivity(new ActivityInput{Id=0,PlanId=id,Version=TravelService.Token((await Travel.SharedPlan(id)).RowVersion),Date=date,Time=time,Content=content,Cost=item.Cost,ServiceId=item.ServiceId,PlaceId=item.PlaceId,DurationMinutes=item.Duration,SetPoint=true,Lat=item.Lat,Lng=item.Lng,Group=item.Kind});
  }
  var final=await Travel.SharedPlan(id);
  Ensure(!await db.HoatDongLichTrinh.AnyAsync(x=>x.MaKeHoach==id&&(x.Ngay<final.NgayBatDau||x.Ngay>final.NgayKetThuc)),"0201-07");
  await SaveNotes(id,d);
  });
  await Resolve<ChatService>().SyncTripGroup(id);
  return id;
 }

 /// <summary>
 /// Khoang cach va duong di trong mot ngay: cac hang muc co toa do theo gio. mode: car, bike (xe may) hoac foot.
 /// remaining=true: bo cac hang muc da xong hoac da bo qua (dang di thi chi tinh phan con lai).
 /// lat/lng: vi tri hien tai cua nguoi dung (dang di), dung lam diem bat dau; khong luu lai.
 /// Kem goi y thu tu ngan hon khi doi thu tu tiet kiem dang ke thoi gian di chuyen.
 /// </summary>
 public async Task<PlanRouteDto> Route(long planId,int day,string? mode,CancellationToken ct,bool remaining=false,double? fromLat=null,double? fromLng=null)
 {
  RoleRequired(Traveler);
  var plan=await Travel.SharedPlan(planId);
  Require(day>=1&&day<=plan.NgayKetThuc.DayNumber-plan.NgayBatDau.DayNumber+1,"Ngày không nằm trong chuyến đi.",422);
  mode=mode is "car" or "bike" or "foot"?mode:"bike";
  var date=plan.NgayBatDau.AddDays(day-1);
  var all=(await Travel.Activities(planId)).Where(a=>a.Ngay==date).OrderBy(a=>a.Gio==null).ThenBy(a=>a.Gio).ThenBy(a=>a.ThuTu).ToList();
  var doneCount=all.Count(a=>a.HoanThanhLuc!=null||a.BoQuaLuc!=null);
  var acts=remaining?all.Where(a=>a.HoanThanhLuc==null&&a.BoQuaLuc==null).ToList():all;
  // Cung mot nguon toa do voi canh bao va chi duong: co so cua dich vu, dia diem, hoac toa do lay tu ban do.
  var coords=await Resolve<PlanCheckService>().Coords(acts);
  var points=new List<RoutePointDto>();var skipped=0;
  var here=fromLat is double hl&&fromLng is double hg&&hl is >=5 and <=24&&hg is >=101.5 and <=118.5;
  if(here)points.Add(new("here","Vị trí của bạn",fromLat!.Value,fromLng!.Value,null));
  foreach(var a in acts)
  {
   if(!coords.TryGetValue(a.MaHoatDong,out var pt)){skipped++;continue;}
   points.Add(new("item",a.NoiDung,pt.Lat,pt.Lng,a.MaHoatDong,a.HoanThanhLuc!=null||a.BoQuaLuc!=null,a.Gio?.ToString("HH:mm")));
  }
  var legs=new List<RouteLegDto>();var line=new List<double[]>();double km=0,min=0;var est=false;var calls=0;
  for(var i=0;i+1<points.Count;i++)
  {
   var a=points[i];var b=points[i+1];
   var leg=await goong.Route(a.Lat,a.Lng,b.Lat,b.Lng,mode,calls<14,ct);
   if(!leg.Estimated)calls++;
   var lf=line.Count;line.AddRange(leg.Line);
   legs.Add(new(i,i+1,leg.Km,leg.Minutes,leg.Estimated,lf,line.Count));km+=leg.Km;min+=leg.Minutes;est|=leg.Estimated;
  }
  var suggest=await SuggestOrder(points,mode,ct);
  return new(day,mode,points,legs,line,Math.Round(km,1),Math.Round(min),skipped,est,suggest,doneCount,here);
 }

 /// <summary>Chi duong tung buoc tu vi tri hien tai (lat/lng, khong luu) den mot hoat dong co toa do cua chuyen.</summary>
 public async Task<object> Navigate(long planId,long activityId,double lat,double lng,string? mode,CancellationToken ct)
 {
  RoleRequired(Traveler);
  Require(lat is >=5 and <=24&&lng is >=101.5 and <=118.5,"Vị trí của bạn nằm ngoài khu vực hỗ trợ.",422);
  await Travel.SharedPlan(planId);
  var act=(await Travel.Activities(planId)).FirstOrDefault(a=>a.MaHoatDong==activityId);
  Require(act!=null,"Không tìm thấy điểm dừng này trong chuyến đi.",404);
  var coords=await Resolve<PlanCheckService>().Coords([act!]);
  Require(coords.TryGetValue(activityId,out var to),"Điểm dừng này chưa có vị trí trên bản đồ. Hãy chọn lại từ danh sách gợi ý trong Sửa lịch trình.",422);
  mode=mode is "car" or "bike" or "foot"?mode:"bike";
  var r=await goong.Navigate(lat,lng,to.Lat,to.Lng,mode,ct);
  return new{to=new{id=act!.MaHoatDong,name=act.NoiDung,lat=to.Lat,lng=to.Lng,time=act.Gio?.ToString("HH:mm")},mode,km=r.Km,minutes=r.Minutes,line=r.Line,steps=r.Steps.Select(s=>new{text=s.Text,maneuver=s.Maneuver,meters=s.Meters,seconds=s.Seconds,lat=s.Lat,lng=s.Lng,lineEnd=s.LineEnd}),estimated=r.Estimated};
 }

 /// <summary>
 /// Tim thu tu di cac diem dung ngan nhat (theo thoi gian di chuyen), giu dau va cuoi co dinh: RouteOptimizer
 /// (Held-Karp chinh xac den 12 diem, lang gieng gan nhat + 2-opt den 18 diem). Ma tran thoi gian lay tu Goong
 /// (toi da 10 diem moi luot), nhieu hon thi uoc tinh theo duong chim bay. Chi goi y khi tiet kiem it nhat 10 phut va 10%.
 /// </summary>
 async Task<RouteSuggestDto?> SuggestOrder(List<RoutePointDto> points,string mode,CancellationToken ct)
 {
  var items=points.Select((p,i)=>(p,i)).Where(x=>x.p.Kind=="item").ToList();
  if(items.Count<2||items.Count>18||items.Any(x=>x.p.Done))return null;
  var head=points[0].Kind=="item"?-1:0;var tail=points[^1].Kind=="item"?-1:points.Count-1;
  if(items.Count<3&&head<0&&tail<0)return null;
  var (mkm,mmin,mest)=await goong.Matrix(points.Select(p=>(p.Lat,p.Lng)).ToList(),mode,ct);
  var idx=items.Select(x=>x.i).ToArray();
  var current=RouteOptimizer.Cost(mmin,idx,head,tail);
  var (best,bestCost)=RouteOptimizer.Solve(mmin,idx,head,tail);
  var saved=current-bestCost;
  if(saved<10||saved<current*0.10)return null;
  var savedKm=RouteOptimizer.Cost(mkm,idx,head,tail)-RouteOptimizer.Cost(mkm,best,head,tail);
  return new(best.Select(i=>points[i].ActivityId!.Value).ToList(),best.Select(i=>points[i].Name).ToList(),Math.Round(bestCost),Math.Round(RouteOptimizer.Cost(mkm,best,head,tail),1),Math.Round(saved),Math.Round(savedKm,1),mest);
 }

 /// <summary>
 /// Ap dung thu tu moi cho cac diem dung trong ngay: giu nguyen cac khung gio san co, doi hoat dong vao khung gio theo thu tu moi.
 /// Hoat dong bi doi cho thi xoa "thoi gian di chuyen truoc" (diem lien truoc da khac); nguoi dung tinh lai bang nut Dien thoi gian.
 /// </summary>
 public async Task<object> Reorder(long planId,RouteReorderInput i)
 {
  RoleRequired(Traveler);
  var plan=await Travel.SharedPlan(planId);
  Require(i.Day>=1&&i.Day<=plan.NgayKetThuc.DayNumber-plan.NgayBatDau.DayNumber+1,"Ngày không nằm trong chuyến đi.",422);
  var order=i.Order??[];
  Require(order.Count is >=2 and <=20&&order.Distinct().Count()==order.Count,"Thứ tự mới không hợp lệ.",422);
  var date=plan.NgayBatDau.AddDays(i.Day-1);var moved=0;
  await Execute(async()=>
  {
   var rows=await db.HoatDongLichTrinh.Where(a=>a.MaKeHoach==planId&&a.Ngay==date).ToListAsync();
   var sorted=rows.OrderBy(a=>a.Gio==null).ThenBy(a=>a.Gio).ThenBy(a=>a.ThuTu).ToList();
   var chosen=sorted.Where(a=>order.Contains(a.MaHoatDong)).ToList();
   Require(chosen.Count==order.Count,"Lịch trong ngày vừa thay đổi. Tải lại trang rồi thử lại.",409);
   Require(chosen.All(a=>a.HoanThanhLuc==null&&a.BoQuaLuc==null),"Chỉ sắp xếp lại các điểm chưa đi.",409);
   var slots=chosen.Select(a=>(a.Gio,a.ThuTu)).ToList();
   for(var k=0;k<order.Count;k++)
   {
    var a=chosen.First(x=>x.MaHoatDong==order[k]);
    if(a.MaHoatDong==chosen[k].MaHoatDong)continue;
    a.Gio=slots[k].Gio;a.ThuTu=slots[k].ThuTu;a.DiChuyenTruocPhut=null;moved++;
   }
   plan.ThoiDiemCapNhat=Clock.BayGioUtc;db.Entry(plan).Property(x=>x.ThoiDiemCapNhat).IsModified=true;
  });
  return new{moved};
 }

 /// <summary>Dien "thoi gian di chuyen truoc" cho cac hang muc trong ngay tu ket qua tinh tuyen. Chi dien o hang muc chua nhap; hang muc da nhap tay duoc giu nguyen.</summary>
 public async Task<object> ApplyTravel(long planId,int day,string? mode,CancellationToken ct)
 {
  var route=await Route(planId,day,mode,ct);
  var minutes=new Dictionary<long,int>();
  foreach(var leg in route.Legs){var to=route.Points[leg.To];if(to.ActivityId is long aid)minutes[aid]=(int)Math.Clamp(Math.Round(leg.Minutes),0,720);}
  int filled=0,kept=0;
  await Execute(async()=>
  {
   var ids=minutes.Keys.ToList();
   var rows=await db.HoatDongLichTrinh.Where(a=>a.MaKeHoach==planId&&ids.Contains(a.MaHoatDong)).ToListAsync();
   foreach(var a in rows){if(a.DiChuyenTruocPhut==null){a.DiChuyenTruocPhut=minutes[a.MaHoatDong];filled++;}else kept++;}
  });
  return new{filled,kept,estimated=route.AnyEstimated};
 }

 async Task SaveNotes(long id,PlanDraft d)
 {
  var want=d.Notes.Select(n=>(n.Day,Text:(n.Text??"").Trim())).Where(n=>n.Text.Length>0).GroupBy(n=>n.Day).ToDictionary(g=>g.Key,g=>g.Last().Text);
  await Execute(async()=>
  {
   var rows=await db.Set<TripDayNote>().Where(n=>n.PlanId==id).ToListAsync();
   foreach(var r in rows.Where(r=>!want.ContainsKey(r.DayNo)||r.DayNo>d.Days))db.Remove(r);
   foreach(var (day,text) in want.Where(w=>w.Key<=d.Days))
   {
    var r=rows.FirstOrDefault(x=>x.DayNo==day);
    if(r==null)db.Add(new TripDayNote{PlanId=id,DayNo=day,Note=text,UpdatedAt=Clock.BayGioUtc});
    else if(r.Note!=text){r.Note=text;r.UpdatedAt=Clock.BayGioUtc;}
   }
  });
 }
 public async Task<Dictionary<int,string>> Notes(long planId)
 {
  RoleRequired(Traveler);await Travel.SharedPlan(planId);
  return await db.Set<TripDayNote>().AsNoTracking().Where(n=>n.PlanId==planId).ToDictionaryAsync(n=>n.DayNo,n=>n.Note);
 }

 // ------------------------------------------------------------ xoa chuyen di
 /// <summary>Xoa han chuyen di cua minh cung moi thu rieng cua no. Tu choi khi da co yeu cau dat dich vu, nhom dong hanh hoac tinh huong phat sinh.</summary>
 public async Task DeletePlan(long planId)
 {
  RoleRequired(Traveler);
  var plan=await Travel.OwnPlan(planId);
  // Chi chan khi con don hieu luc; don da huy / bi tu choi / khong tiep tuc chi la lich su, go khoi chuyen roi xoa (don van con trong "Yeu cau cua toi").
  var planBookings=await db.YeuCauDatDichVu.Where(x=>x.MaKeHoach==planId).ToListAsync();
  var live=planBookings.Count(PlanRules.Live);
  Require(live==0,"Chuyến đi còn "+live+" yêu cầu đặt dịch vụ đang hiệu lực (chờ phản hồi, đã xác nhận hoặc đã dùng) nên không xóa được. Hãy hủy hoặc rút các yêu cầu đó trước.",409);
  Require(!await db.NhomDongHanh.AnyAsync(x=>x.MaKeHoach==planId),"Chuyến đi đang gắn với nhóm đồng hành nên không xóa được.",409);
  Require(!await db.TinhHuongPhatSinh.AnyAsync(x=>x.MaKeHoach==planId),"Chuyến đi đã ghi nhận tình huống phát sinh nên không xóa được.",409);
  await Execute(async()=>
  {
   foreach(var b in planBookings)b.MaKeHoach=null;
   var expenseIds=await db.Set<GroupExpense>().Where(e=>e.PlanId==planId).Select(e=>e.Id).ToListAsync();
   db.RemoveRange(db.Set<GroupExpenseShare>().Where(s=>expenseIds.Contains(s.ExpenseId)));await db.SaveChangesAsync();
   db.RemoveRange(db.Set<GroupExpense>().Where(e=>e.PlanId==planId));
   db.RemoveRange(db.Set<GroupSettlement>().Where(e=>e.PlanId==planId));
   db.RemoveRange(db.Set<TripChatLink>().Where(x=>x.PlanId==planId));
   db.RemoveRange(db.Set<TripDayNote>().Where(x=>x.PlanId==planId));
   db.RemoveRange(db.ChiaSeChuyenDi.Where(x=>x.MaKeHoach==planId));
   db.RemoveRange(db.Set<ThanhVienChuyenDi>().Where(x=>x.PlanId==planId));
   db.RemoveRange(db.MucChuanBi.Where(x=>x.MaKeHoach==planId));
   db.RemoveRange(db.KhoanChiChuyenDi.Where(x=>x.MaKeHoach==planId));
   db.RemoveRange(db.HoatDongLichTrinh.Where(x=>x.MaKeHoach==planId));
   await db.SaveChangesAsync();
   db.Remove(plan);
  });
 }

 // ------------------------------------------------------------ diem den chi tiet
 /// <summary>Tim diem den o nhieu cap: don vi hanh chinh (tinh, quan/huyen, phuong/xa) va khu du lich / dia diem / diem den cua Kham pha.</summary>
 public async Task<List<DestHit>> DestinationSearch(string? q)
 {
  RoleRequired(Traveler);
  var term=(q??"").Trim();if(term.Length>100)term=term[..100];
  var list=new List<DestHit>();
  if(term.Length>0)foreach(var h in (await geo.Search(term,12)))list.Add(new(h.Name,h.Path,h.Id,h.Level,"area",null,null,null,null));
  var entries=db.Set<DiscoveryEntry>().AsNoTracking().Where(e=>e.Status=="Published"&&(e.Kind=="Destination"||e.Kind=="Place"||e.Kind=="Area"));
  if(term.Length>0)entries=entries.Where(e=>e.Title.Contains(term)||e.Region.Contains(term));
  // Bai "diem den" trung ten voi don vi hanh chinh vua tim duoc (vi du hai dong "Da Nang") thi bo, giu dong don vi hanh chinh.
  var areaNames=list.Select(h=>(h.Name,h.AreaId)).ToList();
  foreach(var e in await entries.OrderByDescending(e=>e.Kind=="Destination").ThenBy(e=>e.Title).Take(200).ToListAsync())
  {
   if(e.Kind!="Place"&&areaNames.Any(a=>string.Equals(a.Name,e.Title.Trim(),StringComparison.OrdinalIgnoreCase)&&(e.DonViId==null||e.DonViId==a.AreaId)))continue;
   list.Add(new(e.Title,e.Region,e.DonViId,0,e.Kind=="Destination"?"destination":e.Kind=="Area"?"area-entry":"place",Cut(e.Summary,160),e.ImagePath??Ui.DestinationPhoto(e.Region+" "+e.Title),(double?)e.Latitude,(double?)e.Longitude));
  }
  return list;
 }
 public async Task<List<PlanMapPoint>> MapPoints()
 {
  RoleRequired(Traveler);
  var rows=await db.Set<DiscoveryEntry>().AsNoTracking().Where(e=>e.Status=="Published"&&e.Latitude!=null&&e.Longitude!=null&&(e.Kind=="Destination"||e.Kind=="Place"||e.Kind=="Area")).Select(e=>new{e.Title,e.Region,e.Latitude,e.Longitude,e.DonViId}).ToListAsync();
  var ids=rows.Where(r=>r.DonViId!=null).Select(r=>r.DonViId!.Value).Distinct().ToList();
  var units=await db.Set<DonViHanhChinh>().AsNoTracking().Where(u=>ids.Contains(u.Id)).ToDictionaryAsync(u=>u.Id,u=>u.Name);
  return rows.Select(r=>new PlanMapPoint(r.DonViId!=null&&units.TryGetValue(r.DonViId.Value,out var n)?n:r.Title,r.Title,(double)r.Latitude!.Value,(double)r.Longitude!.Value)).ToList();
 }
 static string? Cut(string? v,int n)=>string.IsNullOrWhiteSpace(v)?null:v.Length<=n?v:v[..(n-1)]+"…";

 // ------------------------------------------------------------ them dich vu: day du bo loc cua Kham pha
 /// <summary>Tim dich vu / dia diem bang chinh bo may tim kiem cua Kham pha (tu khoa, nhom, khu vuc hanh chinh, gia, sap xep, khung ban do), muc DA LUU cua toi len truoc.</summary>
 public async Task<PickPage> Explore(DiscoveryFilter f,bool savedOnly)
 {
  RoleRequired(Traveler);
  f.Page=Math.Max(1,f.Page);
  var ratings=await reviews.Ratings();
  var items=new List<PickItem>();
  var seenS=new HashSet<long>();var seenP=new HashSet<long>();
  var term=(f.Q??"").Trim();
  if(f.Page==1)
  {
   var saved=await Resolve<ProductService>().Saved();
   // Chi giu muc da luu nam trong diem den dang chon (cung cach loc vung voi phan Kham pha ben duoi).
   HashSet<long>? inS=null,inP=null;
   if(f.Area!=null||!string.IsNullOrWhiteSpace(f.Region))
   {
    var sIdsSaved=saved.Where(s=>s.Service!=null).Select(s=>s.Service!.MaDichVu).ToList();var pIdsSaved=saved.Where(s=>s.Place!=null).Select(s=>s.Place!.MaDiaDiem).ToList();
    var q=db.Set<DiscoveryEntry>().AsNoTracking().Where(e=>(e.ServiceId!=null&&sIdsSaved.Contains(e.ServiceId.Value))||(e.PlaceId!=null&&pIdsSaved.Contains(e.PlaceId.Value)));
    if(f.Area is long areaId)
    {
     var sub=geo.SubtreeQuery(areaId);q=q.Where(e=>e.DonViId!=null&&sub.Contains(e.DonViId.Value));
     var hits=await q.Select(e=>new{e.ServiceId,e.PlaceId}).ToListAsync();
     inS=hits.Where(x=>x.ServiceId!=null).Select(x=>x.ServiceId!.Value).ToHashSet();inP=hits.Where(x=>x.PlaceId!=null).Select(x=>x.PlaceId!.Value).ToHashSet();
    }
    else
    {
     // Diem den chi co ten (vd "Đà Nẵng"): so ten da bo dau voi khu vuc/dia chi cua muc da luu ("..., Thành phố Đà Nẵng").
     var name=Regex.Replace(DiscoveryText.Fold(f.Region!.Trim()),@"^(thanh pho|tp\.?|tinh)\s+","").Trim();
     bool Hit(params string?[] texts)=>name.Length>0&&texts.Any(t=>!string.IsNullOrWhiteSpace(t)&&DiscoveryText.Fold(t).Contains(name));
     var regions=await q.Select(e=>new{e.ServiceId,e.PlaceId,e.Region,e.Address}).ToListAsync();
     inS=saved.Where(s=>s.Service!=null&&(Hit(s.Service.KhuVucPhucVu,s.Service.DiaChiPhucVu)||regions.Any(r=>r.ServiceId==s.Service.MaDichVu&&Hit(r.Region,r.Address)))).Select(s=>s.Service!.MaDichVu).ToHashSet();
     inP=saved.Where(s=>s.Place!=null&&(Hit(s.Place.KhuVuc,s.Place.DiaChi)||regions.Any(r=>r.PlaceId==s.Place.MaDiaDiem&&Hit(r.Region,r.Address)))).Select(s=>s.Place!.MaDiaDiem).ToHashSet();
    }
   }
   foreach(var s in saved)
   {
    if(inS!=null&&(s.Service!=null?!inS.Contains(s.Service.MaDichVu):s.Place==null||!inP!.Contains(s.Place.MaDiaDiem)))continue;
    if(!string.IsNullOrEmpty(f.Group)&&(s.Service==null?f.Group!="Place":(ServiceKinds.Get(s.Service.LoaiDichVu)?.Group??"Other")!=f.Group))continue;
    if(s.Service!=null)
    {
     if(term.Length>0&&!s.Service.TenDichVu.Contains(term,StringComparison.OrdinalIgnoreCase))continue;
     if(f.Min!=null&&(s.Service.GiaThamKhao??0)<f.Min)continue;if(f.Max!=null&&s.Service.GiaThamKhao!=null&&s.Service.GiaThamKhao>f.Max)continue;
     seenS.Add(s.Service.MaDichVu);var sv=s.Service;
     items.Add(new(null,sv.MaDichVu,null,sv.TenDichVu,"Service","Dịch vụ",ServiceKinds.Get(sv.LoaiDichVu)?.Group??"Other",sv.KhuVucPhucVu,Cut(sv.MoTa,200),sv.DiaChiPhucVu,sv.ThoiGianPhucVu,null,sv.GiaThamKhao,null,sv.DonViGia,Ui.DestinationPhoto(sv.KhuVucPhucVu+" "+sv.TenDichVu),null,null,ratings.TryGetValue(sv.MaDichVu,out var r)?r.Average:null,ratings.TryGetValue(sv.MaDichVu,out var r2)?r2.Count:0,true,"/Explore/Detail/"+sv.MaDichVu));
    }
    else if(s.Place!=null)
    {
     if(term.Length>0&&!s.Place.TenDiaDiem.Contains(term,StringComparison.OrdinalIgnoreCase))continue;
     if(f.Min!=null||f.Max!=null)continue;
     seenP.Add(s.Place.MaDiaDiem);var pl=s.Place;
     items.Add(new(null,null,pl.MaDiaDiem,pl.TenDiaDiem,"Place","Địa điểm","Place",pl.KhuVuc,Cut(pl.MoTa,200),pl.DiaChi,null,null,null,null,null,Ui.DestinationPhoto(pl.KhuVuc+" "+pl.TenDiaDiem),null,null,null,0,true,"/Places/Detail/"+pl.MaDiaDiem));
    }
   }
  }
  var savedCount=items.Count;
  if(savedOnly)return new(await WithHours(items),items.Count,1,Math.Max(items.Count,1));
  // Trang lap ke hoach tu loc va xep hang: dich vu dat duoc len truoc, dia diem xep dung nhom theo ten, bo muc nhap rac.
  var own=await PickPublic(f,term,seenS,seenP,ratings);
  items.AddRange(own.Items);
  return new(await WithHours(items),items.Count,f.Page,20,own.HasMore);
 }

 // ------------------------------------------------------------ goi y cho trang lap ke hoach
 static readonly string[] AttractionStart=["bao tang","chua ","den ","dinh ","thac ","nui ","ho ","bai bien","bien ","deo ","cot co","di tich","lang ","cau ","cong vien","dong ","hang ","khu du lich","khu di tich","nha tho","thanh ","dao ","ban dao","vinh ","song ","cho "];
 static readonly (string Code,Regex Re)[] TitleKinds=[
  ("NhaNghi",new(@"\bnha nghi\b")),("CamTrai",new(@"\b(cam trai|camping|glamping)\b")),
  ("LuuTru",new(@"\b(khach san|hotel|resort|homestay|home stay|hostel|villa|biet thu|can ho|apartment|motel|bungalow|lodge)\b")),
  ("CaPhe",new(@"\b(cafe|ca phe|coffee|tra sua|tiem tra)\b")),("QuanChay",new(@"\b(quan chay|com chay)\b")),
  ("ChoAmThuc",new(@"\b(cho dem|pho am thuc|street food)\b")),
  ("AnUong",new(@"\b(nha hang|quan an|restaurant|quan com|bun|pho(?! (co|di bo|cu|nui))|hai san|dac san|am thuc|bbq|nuong|quan nhau|food|lau ga|lau de|banh xeo|banh mi)\b")),
  ("ThueXe",new(@"\b(thue xe|xe dien|cho thue xe)\b")),("BenXe",new(@"\b(ben xe|nha xe|taxi|xe ghep|xe khach|limousine)\b")),("SanBay",new(@"\b(san bay|airport)\b")),("GaTau",new(@"\b(ga tau|nha ga)\b")),("BenTau",new(@"\b(ben tau|ben pha|cang tau)\b"))];
 /// <summary>Loai cua dia diem nhap tu ban do: nhieu muc gan nham loai ("Coffee Thac Nuoc" la Thien nhien), nen doc ten truoc roi moi dung loai da luu.</summary>
 static string PlaceKind(string title,string? loai)
 {
  var t=DiscoveryText.Fold(title).Trim();
  if(!AttractionStart.Any(t.StartsWith))foreach(var (code,re) in TitleKinds)if(re.IsMatch(t))return code;
  return loai switch{"Lưu trú"=>"LuuTru","Ăn uống"=>"AnUong","Vui chơi giải trí"=>"GiaiTri",_=>"HoatDong"};
 }
 static readonly HashSet<string> QueryStop=["o","dau","gi","nao","ngon","dep","re","tot","gan","nhat","cho","va","co","khong","cac","mot","nhung","la","de","di","toi","minh","muon","tim","quan","chon","nen","the","hay","voi","tai","nhieu","it","ben","khu","vuc"];
 static readonly Regex JunkEnglish=new(@"\((attractions?|restaurants?|nice view|hotel|coffee shop|tourist)\b",RegexOptions.IgnoreCase);
 static readonly Regex JunkGeneric=new(@"^(du lich|dac san|diem du lich|diem tham quan|tour)( [a-z0-9]+){1,4}$");
 /// <summary>Muc dia diem nhap tu dong ma ten chi la nhan chung ("Du lich Ha Giang", "Diem tham quan (attractions) - Quan an (restaurant)"): khong goi y.</summary>
 static bool JunkPlace(string title){var t=DiscoveryText.Fold(title).Trim();return JunkEnglish.IsMatch(title)||JunkGeneric.IsMatch(t)||JunkShop.IsMatch(t);}
 /// <summary>Cua hang, van phong bi nhap nham thanh diem tham quan (thac nuoc phong thuy la do trang tri, hiep hoi/cong ty la noi lam viec).</summary>
 static readonly Regex JunkShop=new(@"\b(phong thuy|hiep hoi|cong ty|van phong|dai ly|chi nhanh)\b");
 async Task<(List<PickItem> Items,bool HasMore)> PickPublic(DiscoveryFilter f,string term,HashSet<long> seenS,HashSet<long> seenP,Dictionary<long,(double Average,int Count)> ratings)
 {
  if(!string.IsNullOrEmpty(f.Group))Require(ServiceKinds.Groups.Any(g=>g.Key==f.Group),"Nhóm không hợp lệ.",400);
  var type=string.IsNullOrEmpty(f.Type)?null:DanhMuc.ChuanHoa(f.Type);
  if(type!=null)Require(ServiceKinds.Get(type)!=null,"Loại dịch vụ không hợp lệ.",400);
  Require(f.Min==null||f.Max==null||f.Min<=f.Max,"Giá đến phải lớn hơn hoặc bằng giá từ.",400);
  var today=TravelService.Today;
  var q=discovery.PublicEntries().AsNoTracking().Where(e=>(e.Kind=="Service"&&e.ServiceId!=null)||(e.Kind=="Place"&&e.PlaceId!=null)).Where(e=>e.ValidTo==null||e.ValidTo>=today);
  if(f.Area is long areaId){var sub=geo.SubtreeQuery(areaId);q=q.Where(e=>e.DonViId!=null&&sub.Contains(e.DonViId.Value));}
  else if(!string.IsNullOrWhiteSpace(f.Region)){var region=f.Region.Trim();q=q.Where(e=>e.Region==region||e.Region.EndsWith(" "+region));}
  var box=f.South!=null&&f.North!=null&&f.West!=null&&f.East!=null;
  // Dich vu thuong chua co toa do o Kham pha (vi tri nam o co so): de lot qua roi loc lai sau khi lay toa do co so.
  if(box)q=q.Where(e=>(e.Kind=="Service"&&e.Latitude==null)||(e.Latitude>=(decimal)f.South&&e.Latitude<=(decimal)f.North&&e.Longitude>=(decimal)f.West&&e.Longitude<=(decimal)f.East));
  var rows=await q.Select(e=>new{e.Id,e.ServiceId,e.PlaceId,e.Title,e.Kind,e.Region,e.Summary,e.Address,e.Hours,e.OpenTime,e.CloseTime,e.Contact,e.PriceFrom,e.PriceTo,e.PriceUnit,e.ImagePath,e.Latitude,e.Longitude,e.Tags,e.SourceName,e.UpdatedAt,e.BranchId,
   SvcType=db.DichVuDuLich.Where(s=>s.MaDichVu==e.ServiceId).Select(s=>s.LoaiDichVu).FirstOrDefault(),
   SvcPrice=db.DichVuDuLich.Where(s=>s.MaDichVu==e.ServiceId).Select(s=>s.GiaThamKhao).FirstOrDefault(),
   SvcUnit=db.DichVuDuLich.Where(s=>s.MaDichVu==e.ServiceId).Select(s=>s.DonViGia).FirstOrDefault(),
   PlaceType=db.DiaDiemDuLich.Where(p=>p.MaDiaDiem==e.PlaceId).Select(p=>p.LoaiDiaDiem).FirstOrDefault()}).Take(4000).ToListAsync();
  // Cau hoi tu nhien ("an gi o dau ngon"): bo tu hoi/tu dem, giu tu co nghia; muc khop nhieu tu nhat moi duoc hien.
  var svcPts=await Resolve<PlanCheckService>().ServicePoints(rows.Where(e=>e.ServiceId!=null&&e.Latitude==null).Select(e=>e.ServiceId!.Value));
  var words=term.Length==0?[]:DiscoveryText.Canon(DiscoveryText.Fold(term)).Split(' ',StringSplitOptions.RemoveEmptyEntries).Where(w=>!QueryStop.Contains(w)).Distinct().ToArray();
  if(term.Length>0&&words.Length==0)words=DiscoveryText.Fold(term).Split(' ',StringSplitOptions.RemoveEmptyEntries);
  var list=new List<(PickItem Item,double Score,decimal? Price,DateTime Updated,int Hits)>();
  foreach(var e in rows)
  {
   if(e.ServiceId is long sid0&&seenS.Contains(sid0))continue;if(e.PlaceId is long pid0&&seenP.Contains(pid0))continue;
   var isService=e.ServiceId!=null;
   if(!isService&&JunkPlace(e.Title))continue;
   var code=isService?DanhMuc.ChuanHoa(e.SvcType??"Khac"):PlaceKind(e.Title,e.PlaceType);
   var kind=ServiceKinds.Get(code);var group=kind?.Group??"Other";
   if(type!=null&&code!=type)continue;
   if(type==null&&!string.IsNullOrEmpty(f.Group)&&group!=f.Group)continue;
   double? lat=(double?)e.Latitude,lng=(double?)e.Longitude;
   if(lat==null&&e.ServiceId is long sp&&svcPts.TryGetValue(sp,out var spt)){lat=spt.Lat;lng=spt.Lng;}
   if(box&&(lat==null||lat<f.South||lat>f.North||lng<f.West||lng>f.East))continue;
   var price=isService?e.SvcPrice:e.PriceFrom;
   if(f.Min!=null&&(price==null||price<f.Min))continue;if(f.Max!=null&&(price==null||price>f.Max))continue;
   var hits=0;
   if(words.Length>0)
   {
    var text=" "+DiscoveryText.Canon(DiscoveryText.Fold(e.Title+" "+e.Region+" "+e.Address+" "+e.Tags+" "+e.Summary+" "+(kind?.Label??"")+" "+e.PlaceType))+" ";
    hits=words.Count(w=>text.Contains(" "+w));
    if(hits==0)continue;
   }
   var rating=e.ServiceId is long sr&&ratings.TryGetValue(sr,out var r)?r:default;
   var curated=!e.SourceName.StartsWith("Goong",StringComparison.OrdinalIgnoreCase);
   var titleHit=words.Length>0&&words.All(w=>(" "+DiscoveryText.Canon(DiscoveryText.Fold(e.Title))).Contains(" "+w));
   // Dat duoc (dich vu that) > khop ten > co nguon bien soan > co anh/vi tri/mo ta > diem danh gia.
   var score=(isService?100:0)+(titleHit?40:0)+(curated?20:0)+(e.ImagePath!=null?4:0)+(lat!=null?4:0)+(e.Summary.Length>60?2:0)+rating.Average*3+Math.Min(rating.Count,20)*.2;
   var label=isService?"Dịch vụ · "+(kind?.Label??"Khác"):"Địa điểm · "+(code is "HoatDong" or "GiaiTri"&&!string.IsNullOrWhiteSpace(e.PlaceType)?e.PlaceType:kind?.Label??e.PlaceType??"Tham quan");
   var item=new PickItem(e.Id,e.ServiceId,e.PlaceId,e.Title,e.Kind,label,group,e.Region,Cut(e.Summary,200),e.Address,e.Hours??(e.OpenTime!=null?e.OpenTime.Value.ToString("HH:mm")+(e.CloseTime!=null?"–"+e.CloseTime.Value.ToString("HH:mm"):""):null),e.Contact,price,isService?null:e.PriceTo,isService?e.SvcUnit:e.PriceUnit,e.ImagePath??Ui.DestinationPhoto(e.Region+" "+e.Title),lat,lng,rating.Count>0?rating.Average:null,rating.Count,false,e.BranchId!=null?"/co-so/"+e.BranchId:isService?"/Explore/Detail/"+e.ServiceId:DiscoveryText.Link(e.Id));
   list.Add((item,score+hits*30,price,e.UpdatedAt,hits));
  }
  if(words.Length>0&&list.Count>0){var best=list.Max(x=>x.Hits);list=list.Where(x=>x.Hits==best).ToList();}
  IEnumerable<(PickItem Item,double Score,decimal? Price,DateTime Updated,int Hits)> ordered=f.Sort switch{
   "price"=>list.OrderBy(x=>x.Price==null).ThenBy(x=>x.Price).ThenByDescending(x=>x.Score),
   "updated"=>list.OrderByDescending(x=>x.Updated),
   _=>list.OrderByDescending(x=>x.Score).ThenBy(x=>x.Item.Name,StringComparer.Create(new CultureInfo("vi-VN"),true))};
  var page=Math.Max(1,f.Page);
  return (ordered.Skip((page-1)*20).Take(20).Select(x=>x.Item).ToList(),list.Count>page*20);
 }

 /// <summary>Gan gio mo cua va thoi luong goi y (tu Kham pha) vao tung muc chon, de trang lap ke hoach canh bao gio dong cua va chong gio ngay khi them.</summary>
 async Task<List<PickItem>> WithHours(List<PickItem> items)
 {
  var hours=await Resolve<PlanCheckService>().Hours(items.Where(x=>x.ServiceId!=null).Select(x=>x.ServiceId!.Value),items.Where(x=>x.ServiceId==null&&x.PlaceId!=null).Select(x=>x.PlaceId!.Value));
  return items.Select(x=>PlanCheckService.HoursOf(hours,x.ServiceId,x.ServiceId==null?x.PlaceId:null) is OpenHours h?x with{OpenDays=h.Days,Open=h.Open?.ToString("HH:mm"),Close=h.Close?.ToString("HH:mm"),Duration=h.Duration}:x).ToList();
 }
 /// <summary>Thong tin day du cua mot muc Kham pha de xem truoc khi them vao ngay.</summary>
 public async Task<object> EntryDetail(long entryId)
 {
  RoleRequired(Traveler);
  var d=await discovery.Detail(entryId);var e=d.Entry;
  return new{id=e.Id,title=e.Title,kind=DiscoveryText.Kind(e.Kind),region=e.Region,summary=e.Summary,body=Cut(e.Body,1500),address=e.Address,hours=e.Hours,openDays=e.OpenDays,duration=e.DurationMinutes,contact=e.Contact,includes=e.Includes,excludes=e.Excludes,source=e.SourceName,checkedOn=e.CheckedOn?.ToString("dd/MM/yyyy"),url=DiscoveryText.LinkTo(e),
   prices=d.Prices.Select(p=>new{p.Label,p.Amount,p.Unit,p.Conditions,p.Included}),features=d.Features.Select(x=>x.ToString()).Take(0)};
 }
}
