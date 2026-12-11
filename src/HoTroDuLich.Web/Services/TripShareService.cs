using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record TripMemberDto(long AccountId,string Name,bool Accepted,bool IsOwner,string? Phone=null,bool PhoneVerified=false);
public sealed record TripInviteDto(long PlanId,string PlanName,string Destination,DateOnly Start,DateOnly End,string Inviter);
/// <summary>Chuyen di cua toi co the moi mot nguoi vao. State: can, pending, accepted, full.</summary>
public sealed record TripInviteOption(long Id,string Name,string Destination,DateOnly Start,DateOnly End,string State);
public sealed record TripMembersPage(List<TripMemberDto> Members,List<PersonDto> InvitableFriends,bool IsOwner,bool IsMember);

/// <summary>Chuyen di chung: chu chuyen di moi ban be (chi ban be), ban be chap nhan thi cung xem va sua hang muc.</summary>
public sealed class TripShareService(AppDbContext context,IHttpContextAccessor accessor,IWebHostEnvironment environment,IConfiguration configuration,IServiceProvider provider,FriendService friends,IThongBaoService notifications)
 : NghiepVuService(context,accessor,environment,configuration,provider)
{
 public const int MaxMembers=5;
 static DateTime Utc(DateTime d)=>DateTime.SpecifyKind(d,DateTimeKind.Utc);

 async Task<KeHoachChuyenDi> OwnerPlan(long planId)
 {
  RoleRequired(Traveler);
  return await db.KeHoachChuyenDi.SingleOrDefaultAsync(x=>x.MaKeHoach==planId&&x.MaTaiKhoan==UserId)??throw new BusinessException("Không tìm thấy chuyến đi của bạn.",404);
 }

 public async Task<TripMembersPage> Members(long planId)
 {
  RoleRequired(Traveler);
  var plan=await db.KeHoachChuyenDi.AsNoTracking().SingleOrDefaultAsync(x=>x.MaKeHoach==planId)??throw new BusinessException("Không tìm thấy chuyến đi.",404);
  var rows=await db.Set<ThanhVienChuyenDi>().AsNoTracking().Where(m=>m.PlanId==planId).ToListAsync();
  var isOwner=plan.MaTaiKhoan==UserId;var isMember=rows.Any(m=>m.AccountId==UserId&&m.Status=="Accepted");
  if(!isOwner&&!isMember)throw new BusinessException("Không tìm thấy chuyến đi.",404);
  var ids=rows.Select(m=>m.AccountId).Append(plan.MaTaiKhoan).Distinct().ToList();
  var names=await friends.Names(ids);
  // So dien thoai chi chia se trong nhom chuyen di (nguoi xem da la truong nhom hoac thanh vien da tham gia), chi cua nguoi da tham gia.
  var joined=rows.Where(m=>m.Status=="Accepted").Select(m=>m.AccountId).Append(plan.MaTaiKhoan).ToList();
  var phoneRows=await db.TaiKhoan.AsNoTracking().Where(a=>joined.Contains(a.MaTaiKhoan)&&a.SoDienThoai!=null).Select(a=>new{a.MaTaiKhoan,a.SoDienThoai,a.SoDienThoaiXacMinhLuc}).ToListAsync();
  var phones=phoneRows.ToDictionary(a=>a.MaTaiKhoan,a=>a.SoDienThoai);var verified=phoneRows.Where(a=>a.SoDienThoaiXacMinhLuc!=null).Select(a=>a.MaTaiKhoan).ToHashSet();
  var list=new List<TripMemberDto>{new(plan.MaTaiKhoan,names.GetValueOrDefault(plan.MaTaiKhoan,"Chủ chuyến đi"),true,true,phones.GetValueOrDefault(plan.MaTaiKhoan),verified.Contains(plan.MaTaiKhoan))};
  list.AddRange(rows.OrderBy(m=>m.CreatedAt).Select(m=>new TripMemberDto(m.AccountId,names.GetValueOrDefault(m.AccountId,"Người dùng"),m.Status=="Accepted",false,m.Status=="Accepted"?phones.GetValueOrDefault(m.AccountId):null,verified.Contains(m.AccountId))));
  var invitable=new List<PersonDto>();
  if(isOwner)
  {
   var taken=ids.ToHashSet();
   invitable=(await friends.Friends(null)).Where(f=>!taken.Contains(f.Id)).ToList();
  }
  return new(list,invitable,isOwner,isMember);
 }

 Task<bool> Talked(long accountId)=>db.Set<CuocTroChuyen>().AsNoTracking().AnyAsync(x=>x.BranchId==null&&!x.IsGroup&&((x.TravelerId==UserId&&x.PeerId==accountId)||(x.TravelerId==accountId&&x.PeerId==UserId)));
 /// <summary>Cac chuyen di sap toi cua toi kem tinh trang moi voi mot nguoi (de chon ngay trong chat).</summary>
 public async Task<List<TripInviteOption>> InvitablePlans(long accountId)
 {
  RoleRequired(Traveler);
  var plans=await db.KeHoachChuyenDi.AsNoTracking().Where(p=>p.MaTaiKhoan==UserId&&p.NgayKetThuc>=TravelService.Today).Select(p=>new{p.MaKeHoach,p.TenKeHoach,p.NoiDen,p.NgayBatDau,p.NgayKetThuc}).ToListAsync();
  var ids=plans.Select(p=>p.MaKeHoach).ToList();
  var members=await db.Set<ThanhVienChuyenDi>().AsNoTracking().Where(m=>ids.Contains(m.PlanId)).Select(m=>new{m.PlanId,m.AccountId,m.Status}).ToListAsync();
  return plans.OrderBy(p=>p.NgayBatDau).Take(30).Select(p=>
  {
   var mine=members.FirstOrDefault(m=>m.PlanId==p.MaKeHoach&&m.AccountId==accountId);
   var state=mine!=null?(mine.Status=="Pending"?"pending":"accepted"):members.Count(m=>m.PlanId==p.MaKeHoach)>=MaxMembers?"full":"can";
   return new TripInviteOption(p.MaKeHoach,p.TenKeHoach,p.NoiDen,p.NgayBatDau,p.NgayKetThuc,state);
  }).ToList();
 }

 public async Task Invite(long planId,long accountId)
 {
  var plan=await OwnerPlan(planId);
  Require(accountId!=UserId,"Bạn đã là chủ chuyến đi.",400);
  Require(plan.NgayKetThuc>=TravelService.Today,"Chuyến đi đã kết thúc.",422);
  Require(!await db.Set<TripProgress>().AnyAsync(x=>x.PlanId==planId&&x.FinishedAt!=null),"Chuyến đi đã kết thúc.",422); // đặc tả 4.235: chưa có TienDoChuyenDi.ThoiDiemKetThuc
  Require(await friends.AreFriends(UserId,accountId)||await Talked(accountId),"Chỉ mời được bạn bè hoặc người bạn đã trò chuyện.",403);
  Require(await db.Set<ThanhVienChuyenDi>().CountAsync(m=>m.PlanId==planId)<MaxMembers,"Mỗi chuyến đi chung tối đa "+MaxMembers+" thành viên được mời.",422);
  Require(!await db.Set<ThanhVienChuyenDi>().AnyAsync(m=>m.PlanId==planId&&m.AccountId==accountId),"Người này đã được mời.",409);
  await Execute(async()=>
  {
   db.Add(new ThanhVienChuyenDi{PlanId=planId,AccountId=accountId,InvitedBy=UserId,Status="Pending",CreatedAt=Clock.BayGioUtc});
   var who=(await friends.Names([UserId]))[UserId];
   notifications.Tao(accountId,"MoiChuyenDi",who+" mời bạn cùng lên kế hoạch chuyến đi \""+plan.TenKeHoach+"\".","/Plans");
  });
 }

 public async Task Respond(long planId,bool accept)
 {
  RoleRequired(Traveler);
  await Execute(async()=>
  {
   var m=await db.Set<ThanhVienChuyenDi>().SingleOrDefaultAsync(x=>x.PlanId==planId&&x.AccountId==UserId&&x.Status=="Pending")??throw new BusinessException("Không còn lời mời này.",404);
   var plan=await db.KeHoachChuyenDi.AsNoTracking().SingleAsync(x=>x.MaKeHoach==planId);
   var who=(await friends.Names([UserId]))[UserId];
   if(accept){m.Status="Accepted";m.RespondedAt=Clock.BayGioUtc;notifications.Tao(plan.MaTaiKhoan,"ChuyenDiChap",who+" đã tham gia chuyến đi \""+plan.TenKeHoach+"\".","/Plans/Detail/"+planId);}
   else{db.Remove(m);notifications.Tao(plan.MaTaiKhoan,"ChuyenDiTuChoi",who+" từ chối lời mời vào chuyến đi \""+plan.TenKeHoach+"\".","/Plans/Detail/"+planId);}
  });
  if(accept)await Resolve<ChatService>().SyncTripGroup(planId);
 }

 /// <summary>Chu chuyen di go thanh vien hoac thanh vien tu roi chuyen di.</summary>
 /// <param name="trangThai">Trạng thái người gọi thấy (Pending: xóa lời mời; Accepted: gỡ thành viên). Bản ghi đã đổi trạng thái thì không xóa.</param>
 public async Task Remove(long planId,long accountId,string? trangThai=null)
 {
  RoleRequired(Traveler);
  await Execute(async()=>
  {
   var plan=await db.KeHoachChuyenDi.AsNoTracking().SingleOrDefaultAsync(x=>x.MaKeHoach==planId)??throw new BusinessException("Không tìm thấy chuyến đi.",404);
   Require(plan.MaTaiKhoan==UserId||accountId==UserId,"Bạn không có quyền với chuyến đi này.",403);
   var m=await db.Set<ThanhVienChuyenDi>().SingleOrDefaultAsync(x=>x.PlanId==planId&&x.AccountId==accountId)??throw new BusinessException("Không tìm thấy thành viên.",404);
   Require(trangThai==null||m.Status==trangThai,m.Status=="Accepted"?"Người này vừa chấp nhận lời mời. Vui lòng tải lại.":"Thành viên đã thay đổi. Vui lòng tải lại.",409);
   // Con no hoac con duoc nhan trong chia tien: rut di thi khoan do treo, khong ai thanh toan duoc nua.
   if(m.Status=="Accepted"&&Math.Round((await TripSplitService.Nets(db,planId)).GetValueOrDefault(accountId))is var left&&left!=0)
   {
    var who=accountId==UserId?"Bạn":(await friends.Names([accountId])).GetValueOrDefault(accountId,"Thành viên này");
    throw new BusinessException($"{who} còn {(left<0?"phải trả":"được nhận lại")} {Math.Abs(left):#,0} ₫ trong chia tiền nhóm. Thanh toán xong (bấm “Đã trả” ở trang Chia tiền) hoặc sửa khoản chi trước khi rời chuyến.",409);
   }
   db.Remove(m);
   if(plan.MaTaiKhoan!=UserId){var who=(await friends.Names([UserId]))[UserId];notifications.Tao(plan.MaTaiKhoan,"ChuyenDiRoi",who+" đã rời chuyến đi \""+plan.TenKeHoach+"\".","/Plans/Detail/"+planId);}
  });
  await Resolve<ChatService>().SyncTripGroup(planId);
 }

 public async Task<List<TripInviteDto>> Invites()
 {
  RoleRequired(Traveler);
  var rows=await (from m in db.Set<ThanhVienChuyenDi>().AsNoTracking() join p in db.KeHoachChuyenDi.AsNoTracking() on m.PlanId equals p.MaKeHoach
   where m.AccountId==UserId&&m.Status=="Pending"&&p.NgayKetThuc>=TravelService.Today orderby m.CreatedAt descending select new{p.MaKeHoach,p.TenKeHoach,p.NoiDen,p.NgayBatDau,p.NgayKetThuc,m.InvitedBy}).ToListAsync();
  var names=await friends.Names(rows.Select(r=>r.InvitedBy));
  return rows.Select(r=>new TripInviteDto(r.MaKeHoach,r.TenKeHoach,r.NoiDen,r.NgayBatDau,r.NgayKetThuc,names.GetValueOrDefault(r.InvitedBy,"Bạn bè"))).ToList();
 }

 public async Task<List<KeHoachChuyenDi>> SharedWithMe()
 {
  RoleRequired(Traveler);
  return await (from m in db.Set<ThanhVienChuyenDi>().AsNoTracking() join p in db.KeHoachChuyenDi.AsNoTracking() on m.PlanId equals p.MaKeHoach
   where m.AccountId==UserId&&m.Status=="Accepted" orderby p.NgayBatDau descending select p).ToListAsync();
 }
}
