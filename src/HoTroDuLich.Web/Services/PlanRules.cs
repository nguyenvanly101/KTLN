using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

/// <summary>Mot van de cua lich trinh. Hard: phai sua truoc khi xac nhan lich (vd. don nam ngoai ngay di, chong gio); con lai la luu y.</summary>
public sealed record PlanIssue(string Code,string Text,bool Hard,int? Day=null,long? ActivityId=null,long? BookingId=null);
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
  list.AddRange(PlanRules.Overlaps(acts,plan.NgayBatDau));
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
