using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

/// <summary>Mot van de cua lich trinh. Hard: phai sua truoc khi xac nhan lich (vd. don nam ngoai ngay di, chong gio); con lai la luu y.</summary>
public sealed record PlanIssue(string Code,string Text,bool Hard,int? Day=null,long? ActivityId=null,long? BookingId=null);
/// <summary>Gio cua mot don dat: Time = gio dung dich vu / gio den du kien (HH:mm); luu tru them gio nhan, tra phong cua co so.</summary>
public sealed record BookingTime(bool Stay,TimeOnly? Time,TimeOnly? CheckIn,TimeOnly? CheckOut,string? Group,int? Duration)
{
 /// <summary>Mo ta ngan cho lich: "19:00", "Nhận phòng từ 14:00", "Chưa rõ giờ".</summary>
 public string Start=>Stay?(CheckIn!=null?"Nhận phòng từ "+CheckIn.Value.ToString("HH:mm"):"Nhận phòng (cơ sở chưa ghi giờ)")+(Time!=null?" · dự kiến đến "+Time.Value.ToString("HH:mm"):""):Time?.ToString("HH:mm")??"Chưa rõ giờ — hỏi cơ sở";
 public string? End=>Stay?(CheckOut!=null?"Trả phòng trước "+CheckOut.Value.ToString("HH:mm"):"Trả phòng (cơ sở chưa ghi giờ)"):null;
}
/// <summary>Gio mo cua da biet cua mot dich vu/dia diem (OpenDays: chu so 1..7, 1 = thu Hai).</summary>
public sealed record OpenHours(string? Days,TimeOnly? Open,TimeOnly? Close,int? Duration);

/// <summary>Quy tac chung cua lap ke hoach: don dat con hieu luc, tam tinh khong cong trung, gio mo cua, chong gio.</summary>
public static class PlanRules
{
 static readonly TrangThaiYeuCau[] Dead=[TrangThaiYeuCau.DaHuy,TrangThaiYeuCau.TuChoi,TrangThaiYeuCau.KhongTiepTuc,TrangThaiYeuCau.KhongThucHien];
 /// <summary>Don con gia tri voi chuyen di (chua huy, chua bi tu choi).</summary>
 public static bool Live(YeuCauDatDichVu b)=>!Dead.Contains(b.TrangThai);
 public static DateOnly LastDay(YeuCauDatDichVu b)=>b.NgayKetThuc??b.NgayBatDau;
 public static bool Outside(DateOnly from,DateOnly? to,DateOnly start,DateOnly end)=>from<start||(to??from)>end;
 public static bool Outside(YeuCauDatDichVu b,DateOnly start,DateOnly end)=>Outside(b.NgayBatDau,b.NgayKetThuc,start,end);
 /// <summary>Hoat dong cung dich vu voi mot don con hieu luc va nam trong ngay cua don: chi phi lay theo don (gia that), khong cong hai lan.</summary>
 public static bool CoveredByBooking(HoatDongLichTrinh a,IEnumerable<YeuCauDatDichVu> live)=>a.MaDichVu!=null&&live.Any(b=>b.MaDichVu==a.MaDichVu&&a.Ngay>=b.NgayBatDau&&a.Ngay<=LastDay(b));
 /// <summary>Tam tinh cua chuyen: chi phi cac don con hieu luc + chi phi du kien cua hoat dong chua co don tuong ung.</summary>
 public static decimal Estimate(IEnumerable<HoatDongLichTrinh> acts,IEnumerable<YeuCauDatDichVu> bookings)
 {
  var live=bookings.Where(Live).ToList();
  return acts.Where(a=>!CoveredByBooking(a,live)).Sum(a=>a.ChiPhiDuKien??0)+live.Sum(b=>b.ChiPhiDuKien??0);
 }
 /// <summary>Doc gio dang "19:00", "7:30", "19h00", "19g" (lay gio dau tien neu chuoi cu co nhieu gio, vd. "19:00 / 12:00").</summary>
 public static TimeOnly? ParseTime(string? v)
 {
  if(string.IsNullOrWhiteSpace(v))return null;
  var m=System.Text.RegularExpressions.Regex.Match(v,@"(?<![\d])([01]?\d|2[0-3])\s*[:hHgG.]\s*([0-5]\d)?(?![\d])");
  if(!m.Success)return null;
  return new TimeOnly(int.Parse(m.Groups[1].Value),m.Groups[2].Success?int.Parse(m.Groups[2].Value):0);
 }
 /// <summary>Thoi luong uoc tinh khi chua biet (phut) theo nhom dich vu; null = khong uoc tinh (di chuyen, luu tru).</summary>
 public static int? DefaultMinutes(string? group)=>group switch{"Eat"=>60,"Place"=>120,"Experience"=>120,"Local"=>60,"Health"=>60,"Utility"=>60,_=>null};
 public static bool IsStayKind(string? loai)=>ServiceKinds.Get(loai)?.Group=="Stay";
 /// <summary>Gio nhan phong / tra phong cua co so luu tru (thuoc tinh "nhanphong", "traphong" cua dich vu hoac co so).</summary>
 public static (TimeOnly? CheckIn,TimeOnly? CheckOut) StayTimes(params string?[] attributeJsons)
 {
  TimeOnly? inT=null,outT=null;
  foreach(var json in attributeJsons)
  {
   var d=BranchTemplates.Parse(json);
   if(inT==null&&d.TryGetValue("nhanphong",out var a)&&a.ValueKind==System.Text.Json.JsonValueKind.String)inT=ParseTime(a.GetString());
   if(outT==null&&d.TryGetValue("traphong",out var b)&&b.ValueKind==System.Text.Json.JsonValueKind.String)outT=ParseTime(b.GetString());
  }
  return (inT,outT);
 }
 public static int Weekday(DateOnly d)=>((int)d.DayOfWeek+6)%7+1;
 static readonly string[] DayNames=["","Thứ Hai","Thứ Ba","Thứ Tư","Thứ Năm","Thứ Sáu","Thứ Bảy","Chủ nhật"];
 /// <summary>Loi gio mo cua cua mot hang muc (null = khong biet gio mo cua hoac hop le).</summary>
 public static string? HoursProblem(OpenHours? h,DateOnly day,TimeOnly? at,int? minutes)
 {
  if(h==null)return null;
  var wd=Weekday(day);
  if(!string.IsNullOrEmpty(h.Days)&&!h.Days.Contains((char)('0'+wd)))return "đóng cửa vào "+DayNames[wd];
  if(at is not TimeOnly t||h.Open is not TimeOnly open||h.Close is not TimeOnly close||open==close)return null;
  var span=$"{open:HH\\:mm}–{close:HH\\:mm}";
  if(open<close)
  {
   if(t<open||t>=close)return "chỉ mở "+span;
   if(minutes is int m&&t.ToTimeSpan().TotalMinutes+m>close.ToTimeSpan().TotalMinutes)return $"đóng cửa lúc {close:HH\\:mm}, trước khi kết thúc";
   return null;
  }
  return t>=open||t<close?null:"chỉ mở "+span;
 }
 /// <summary>Chong gio trong tung ngay: bat dau truoc khi hang muc truoc ket thuc (theo thoi luong) cong thoi gian di chuyen, hoac trung dung mot gio.</summary>
 public static List<PlanIssue> Overlaps(IEnumerable<HoatDongLichTrinh> acts,DateOnly start)
 {
  var list=new List<PlanIssue>();
  foreach(var day in acts.Where(a=>a.Gio!=null).GroupBy(a=>a.Ngay))
  {
   HoatDongLichTrinh? prev=null;DateTime? prevEnd=null;HoatDongLichTrinh? blocker=null;
   foreach(var a in day.OrderBy(x=>x.Gio).ThenBy(x=>x.ThuTu).ThenBy(x=>x.MaHoatDong))
   {
    var at=a.Ngay.ToDateTime(a.Gio!.Value);var no=a.Ngay.DayNumber-start.DayNumber+1;
    if(prev!=null&&prev.Gio==a.Gio)list.Add(new("Overlap",$"Ngày {no}: “{prev.NoiDung}” và “{a.NoiDung}” cùng lúc {a.Gio:HH\\:mm}.",true,no,a.MaHoatDong));
    else if(prevEnd is DateTime e&&at<e.AddMinutes(a.DiChuyenTruocPhut??0))
     list.Add(new("Overlap",$"Ngày {no}: “{a.NoiDung}” lúc {a.Gio:HH\\:mm} bắt đầu khi “{blocker!.NoiDung}” chưa xong ({e:HH\\:mm}{(a.DiChuyenTruocPhut>0?" + "+a.DiChuyenTruocPhut+" phút di chuyển":"")}).",true,no,a.MaHoatDong));
    if(a.ThoiLuongPhut is int m){var end=at.AddMinutes(m);if(prevEnd==null||end>prevEnd){prevEnd=end;blocker=a;}}
    prev=a;
   }
  }
  return list;
 }
}

/// <summary>Kiem tra lich trinh cua mot chuyen theo thuc te: don ngoai ngay, chong gio, gio dong cua, dem chua co cho o, ngay trong, vuot ngan sach, don chua xac nhan.</summary>
public sealed class PlanCheckService(AppDbContext db)
{
 /// <summary>Gio mo cua tu Kham pha theo dich vu ("s{id}") va dia diem ("p{id}"). Dich vu co nhieu co so khac gio thi coi nhu chua biet.</summary>
 public async Task<Dictionary<string,OpenHours>> Hours(IEnumerable<long> serviceIds,IEnumerable<long> placeIds)
 {
  var s=serviceIds.Distinct().ToList();var p=placeIds.Distinct().ToList();
  var result=new Dictionary<string,OpenHours>();
  if(s.Count==0&&p.Count==0)return result;
  var rows=await db.Set<DiscoveryEntry>().AsNoTracking().Where(e=>e.Status=="Published"&&((e.ServiceId!=null&&s.Contains(e.ServiceId.Value))||(e.PlaceId!=null&&p.Contains(e.PlaceId.Value))))
   .Select(e=>new{e.ServiceId,e.PlaceId,e.OpenDays,e.OpenTime,e.CloseTime,e.DurationMinutes}).ToListAsync();
  foreach(var g in rows.GroupBy(r=>r.ServiceId!=null?"s"+r.ServiceId:"p"+r.PlaceId))
  {
   var known=g.Where(r=>!string.IsNullOrEmpty(r.OpenDays)||r.OpenTime!=null).Select(r=>(r.OpenDays,r.OpenTime,r.CloseTime)).Distinct().ToList();
   var dur=g.Select(r=>r.DurationMinutes).FirstOrDefault(d=>d!=null);
   if(known.Count==1)result[g.Key]=new(known[0].OpenDays,known[0].OpenTime,known[0].CloseTime,dur);
   else if(dur!=null)result[g.Key]=new(null,null,null,dur);
  }
  return result;
 }
 public static OpenHours? HoursOf(Dictionary<string,OpenHours> hours,long? serviceId,long? placeId)=>serviceId!=null&&hours.TryGetValue("s"+serviceId,out var h)?h:placeId!=null&&hours.TryGetValue("p"+placeId,out var h2)?h2:null;

 /// <summary>Gio cua tung don (theo MaYeuCau): gio khach chon khi dat, gio nhan/tra phong cua dich vu hoac co so nhan don.</summary>
 public async Task<Dictionary<long,BookingTime>> Times(IEnumerable<YeuCauDatDichVu> bookings)
 {
  var list=bookings.ToList();if(list.Count==0)return [];
  var sIds=list.Select(b=>b.MaDichVu).Distinct().ToList();var rIds=list.Select(b=>b.MaYeuCau).ToList();
  var svc=await db.DichVuDuLich.AsNoTracking().Where(d=>sIds.Contains(d.MaDichVu)).Select(d=>new{d.MaDichVu,d.LoaiDichVu,d.AttributesJson}).ToDictionaryAsync(d=>d.MaDichVu);
  var branchOf=await db.Set<YeuCauDatCoSo>().AsNoTracking().Where(x=>rIds.Contains(x.RequestId)).ToDictionaryAsync(x=>x.RequestId,x=>x.BranchId);
  var bIds=branchOf.Values.Distinct().ToList();
  var battrs=bIds.Count==0?new Dictionary<long,string?>():await db.Set<CoSoDichVu>().AsNoTracking().Where(b=>bIds.Contains(b.Id)).ToDictionaryAsync(b=>b.Id,b=>b.AttributesJson);
  var hours=await Hours(sIds,[]);
  var result=new Dictionary<long,BookingTime>();
  foreach(var b in list)
  {
   var s=svc.GetValueOrDefault(b.MaDichVu);var stay=PlanRules.IsStayKind(s?.LoaiDichVu);
   var (ci,co)=stay?PlanRules.StayTimes(s?.AttributesJson,branchOf.TryGetValue(b.MaYeuCau,out var bid)?battrs.GetValueOrDefault(bid):null):(null,null);
   result[b.MaYeuCau]=new(stay,PlanRules.ParseTime(b.ThoiGianDenDi),ci,co,ServiceKinds.Get(s?.LoaiDichVu)?.Group,hours.GetValueOrDefault("s"+b.MaDichVu)?.Duration);
  }
  return result;
 }

 public async Task<List<PlanIssue>> Issues(KeHoachChuyenDi plan,List<HoatDongLichTrinh> acts)
 {
  var bookings=await db.YeuCauDatDichVu.AsNoTracking().Where(b=>b.MaKeHoach==plan.MaKeHoach).ToListAsync();
  var live=bookings.Where(PlanRules.Live).ToList();
  var sIds=acts.Where(a=>a.MaDichVu!=null).Select(a=>a.MaDichVu!.Value).Concat(live.Select(b=>b.MaDichVu)).Distinct().ToList();
  var services=sIds.Count==0?new Dictionary<long,(string Name,string Kind)>():(await db.DichVuDuLich.AsNoTracking().Where(d=>sIds.Contains(d.MaDichVu)).Select(d=>new{d.MaDichVu,d.TenDichVu,d.LoaiDichVu}).ToListAsync()).ToDictionary(d=>d.MaDichVu,d=>(Name:d.TenDichVu,Kind:d.LoaiDichVu));
  bool Stay(long? id)=>id!=null&&services.TryGetValue(id.Value,out var v)&&ServiceKinds.Get(v.Kind)?.Group=="Stay";
  string Name(long id)=>services.TryGetValue(id,out var v)?v.Name:"Dịch vụ";
  var list=new List<PlanIssue>();
  var days=plan.NgayKetThuc.DayNumber-plan.NgayBatDau.DayNumber+1;
  foreach(var b in live.Where(b=>PlanRules.Outside(b,plan.NgayBatDau,plan.NgayKetThuc)))
   list.Add(new("BookingOutside",$"“{Name(b.MaDichVu)}” đã đặt cho {b.NgayBatDau:dd/MM}{(b.NgayKetThuc is DateOnly e&&e!=b.NgayBatDau?"–"+e.ToString("dd/MM"):"")}, nằm ngoài ngày đi {plan.NgayBatDau:dd/MM}–{plan.NgayKetThuc:dd/MM}. Đổi ngày yêu cầu hoặc ngày đi.",true,BookingId:b.MaYeuCau));
  // Gio cua don dat: don chua co gio, gio don lech gio trong lich, va don co gio duoc tinh vao kiem tra chong gio.
  var times=await Times(live);
  var timed=new List<HoatDongLichTrinh>(acts);
  foreach(var b in live)
  {
   var t=times[b.MaYeuCau];if(t.Stay)continue;
   var match=acts.Where(a=>a.MaDichVu==b.MaDichVu&&a.Ngay>=b.NgayBatDau&&a.Ngay<=PlanRules.LastDay(b)).ToList();
   if(t.Time==null)list.Add(new("BookingNoTime",$"“{Name(b.MaDichVu)}” ({b.NgayBatDau:dd/MM}) đã đặt nhưng chưa có giờ. Hỏi cơ sở hoặc gửi đề nghị đổi để ghi giờ.",false,BookingId:b.MaYeuCau));
   else if(match.FirstOrDefault(a=>a.Gio!=null&&a.Gio!=t.Time) is HoatDongLichTrinh diff)
    list.Add(new("BookingTimeDiff",$"Lịch ghi “{diff.NoiDung}” lúc {diff.Gio!.Value.ToString("HH:mm")} nhưng đơn đã đặt lúc {t.Time!.Value.ToString("HH:mm")}. Sửa giờ trong lịch hoặc gửi đề nghị đổi giờ.",false,diff.Ngay.DayNumber-plan.NgayBatDau.DayNumber+1,diff.MaHoatDong,b.MaYeuCau));
   else if(match.Count==0&&t.Time!=null)
    timed.Add(new HoatDongLichTrinh{MaHoatDong=-b.MaYeuCau,MaKeHoach=plan.MaKeHoach,Ngay=b.NgayBatDau,Gio=t.Time,NoiDung=Name(b.MaDichVu)+" (đã đặt)",MaDichVu=b.MaDichVu,ThoiLuongPhut=t.Duration??PlanRules.DefaultMinutes(t.Group)});
  }
  list.AddRange(PlanRules.Overlaps(timed,plan.NgayBatDau));
  var hours=await Hours(acts.Where(a=>a.MaDichVu!=null).Select(a=>a.MaDichVu!.Value),acts.Where(a=>a.MaDiaDiem!=null).Select(a=>a.MaDiaDiem!.Value));
  foreach(var a in acts)
  {
   var problem=PlanRules.HoursProblem(HoursOf(hours,a.MaDichVu,a.MaDiaDiem),a.Ngay,a.Gio,a.ThoiLuongPhut);
   if(problem!=null){var no=a.Ngay.DayNumber-plan.NgayBatDau.DayNumber+1;list.Add(new("Closed",$"Ngày {no}: “{a.NoiDung}”{(a.Gio!=null?" lúc "+a.Gio.Value.ToString("HH:mm"):"")} — nơi này {problem}.",false,no,a.MaHoatDong));}
  }
  foreach(var b in live.Where(b=>b.TrangThai is TrangThaiYeuCau.ChoPhanHoi or TrangThaiYeuCau.DeXuatKhac))
   list.Add(new("Pending",$"“{Name(b.MaDichVu)}” chưa được cơ sở xác nhận.",false,BookingId:b.MaYeuCau));
  // Dem n (tu ngay n sang ngay n+1): co hoat dong luu tru tu ngay n tro ve truoc, hoac don luu tru phu dem do.
  var stayDays=acts.Where(a=>Stay(a.MaDichVu)).Select(a=>a.Ngay).ToList();
  for(var n=1;n<days;n++)
  {
   var night=plan.NgayBatDau.AddDays(n-1);
   var covered=stayDays.Any(d=>d<=night)||live.Any(b=>Stay(b.MaDichVu)&&b.NgayBatDau<=night&&(PlanRules.LastDay(b)>night||PlanRules.LastDay(b)==b.NgayBatDau&&b.NgayBatDau==night));
   if(!covered)list.Add(new("NoStay",$"Đêm {n} ({night:dd/MM} sang {night.AddDays(1):dd/MM}) chưa có chỗ ở.",false,n));
  }
  for(var n=1;n<=days&&days<=31;n++){var d=plan.NgayBatDau.AddDays(n-1);if(!acts.Any(a=>a.Ngay==d)&&!live.Any(b=>b.NgayBatDau<=d&&PlanRules.LastDay(b)>=d))list.Add(new("EmptyDay",$"Ngày {n} ({d:dd/MM}) chưa có hoạt động nào.",false,n));}
  var total=PlanRules.Estimate(acts,bookings);
  if(plan.NganSachDuKien is decimal budget&&total>budget)list.Add(new("OverBudget",$"Tạm tính {Labels.Money(total)} vượt ngân sách {Labels.Money(total-budget)}.",false));
  return list;
 }
}
