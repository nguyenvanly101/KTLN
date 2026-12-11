using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace HoTroDuLich.Web.Controllers;
[Authorize(Roles=TravelService.Traveler+","+TravelService.ProviderRole)]
[SucAuthorize(SucAccess.Booking)]
public class BookingsController(TravelService s,TripWorkspaceService trips,BranchService branches,ChatService chat):AppController(s){
 /// <summary>Nha cung cap chi thay yeu cau cua dich vu thuoc co so dang chon.</summary>
 async Task<List<HoTroDuLich.Web.Domain.YeuCauDatDichVu>> ForBranch(List<HoTroDuLich.Web.Domain.YeuCauDatDichVu> all,bool everything=false)
 {
  if (!User.IsInRole(TravelService.ProviderRole)) return all;
  var current = await branches.CurrentBranch();
  if (current == null) return all;
  var linked = await branches.ServiceIdsOf(current.Id);
  // Yeu cau dang cho o co so khac khong duoc an lang le: bao so luong va cho xem tat ca.
  ViewBag.BranchName=current.Name;ViewBag.AllBranches=everything;
  ViewBag.OtherWaiting=all.Count(x=>!linked.Contains(x.MaDichVu)&&(x.TrangThai is HoTroDuLich.Web.Domain.TrangThaiYeuCau.ChoPhanHoi or HoTroDuLich.Web.Domain.TrangThaiYeuCau.DeXuatKhac));
  if(everything)return all;
  return all.Where(x => linked.Contains(x.MaDichVu)).ToList();
 }
 /// <summary>Nha cung cap mo yeu cau cua co so khac (vd tu thong bao): chuyen sang co so do de xu ly dung noi.</summary>
 async Task FocusRequest(long id){if(!User.IsInRole(TravelService.ProviderRole))return;if(await branches.Focus(await branches.BranchOfRequest(id)) is {} moved)TempData["Success"]="Đã chuyển sang cơ sở "+moved.Name+" để xử lý yêu cầu này.";}
 public async Task<IActionResult> Index(){ViewBag.ServiceNames=await S.BookingServiceNames();var all=await S.Bookings();if(User.IsInRole(TravelService.ProviderRole)){ViewBag.BranchName=(await branches.CurrentBranch())?.Name;all=await branches.OfCurrentBranch(all);}return View(all);}
 public async Task<IActionResult> Detail(long id){await FocusRequest(id);ViewBag.ServiceName=await S.BookingServiceName(id);return View(await S.Booking(id));}
 [SucAuthorize(SucAccess.BookingChange)]
 public async Task<IActionResult> Adjustments(){ViewBag.ServiceNames=await S.BookingServiceNames();return View(await ForBranch(await S.AdjustmentBookings()));}
 [SucAuthorize(SucAccess.BookingChange)]
 public async Task<IActionResult> Changes(long id){ViewBag.ServiceName=await S.BookingServiceName(id);ViewBag.Changes=await S.Changes(id);return View(await S.Booking(id));}
 [SucAuthorize(SucAccess.ServiceResult)]
 public async Task<IActionResult> Results(){ViewBag.ServiceNames=await S.BookingServiceNames();return View(await ForBranch(await S.ResultBookings()));}
 [SucAuthorize(SucAccess.ServiceResult)]
 public async Task<IActionResult> Outcome(long id){ViewBag.ServiceName=await S.BookingServiceName(id);ViewBag.Results=await S.Results(id);ViewBag.Items=await S.BookingItems(id);return View(await S.Booking(id));}
 [Authorize(Roles=TravelService.Traveler),HttpGet] public async Task<IActionResult> Create(long id,long? planId=null,long? activityId=null,long? branchId=null){if(!HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("Features:LegacyBooking")&&await chat.BranchForService(id,branchId) is long){return Redirect("/Explore/Detail/"+id+"?"+(planId!=null?"planId="+planId+"&":"")+(activityId!=null?"activityId="+activityId+"&":"")+(branchId!=null?"branchId="+branchId:"")+"#dat");}var input=await trips.BookingForm(id,planId,activityId);input.BranchId=branchId;ViewBag.Service=await S.BookableService(id);return View(input);}
 [Authorize(Roles=TravelService.Traveler),HttpPost] public async Task<IActionResult> Create(BookingInput i){ViewBag.Warnings=await S.CheckBooking(i);ViewBag.ServiceName=(await S.PublicService(i.ServiceId)).TenDichVu;return View("Preview",i);}
 [Authorize(Roles=TravelService.Traveler),HttpPost] public async Task<IActionResult> Submit(BookingInput i){var id=await S.Book(i);try{await chat.AttachBooking(id);}catch(BusinessException){/* yeu cau da gui; chi khong gan duoc vao tro chuyen */}return Done("/Bookings/Detail/"+id,"Đã gửi yêu cầu, chờ nhà cung cấp phản hồi.");}
 [Authorize(Roles=TravelService.Traveler),HttpPost] public async Task<IActionResult> Revise(BookingInput i){ViewBag.Service=await S.BookableService(i.ServiceId);return View("Create",i);}
 [Authorize(Roles=TravelService.Traveler),HttpPost] public async Task<IActionResult> Trip(long id,string version,long? planId){await trips.AssignBooking(id,version,planId);return Done("/Bookings/Detail/"+id,"Đã cập nhật chuyến đi cho yêu cầu.");}
 [HttpPost] public async Task<IActionResult> Respond(CommandInput i){await S.BookingAction(i);await ChatEvent(()=>chat.BookingStatusEvent(i.Id,i.Decision));return Done("/Bookings/Detail/"+i.Id);}
 /// <summary>Thao tac o trang chi tiet cung hien trong cuoc tro chuyen voi co so; loi ghi chat khong lam hong thao tac chinh.</summary>
 async Task ChatEvent(Func<Task> work){try{await work();}catch(BusinessException){/* bo qua */}}
 [SucAuthorize(SucAccess.BookingChange)]
 [Authorize(Roles=TravelService.Traveler),HttpGet] public async Task<IActionResult> Edit(long id){var y=await S.Booking(id);S.Require(y.MaTaiKhoan==S.UserId,"Không có quyền.",403);ViewBag.ServiceName=await S.BookingServiceName(id);return View(new BookingInput{Id=id,ServiceId=y.MaDichVu,Version=TravelService.Token(y.RowVersion),Start=y.NgayBatDau,End=y.NgayKetThuc,People=y.SoNguoi,Quantity=y.SoLuong,Notes=y.GhiChu});}
 [SucAuthorize(SucAccess.BookingChange)]
 [Authorize(Roles=TravelService.Traveler),HttpPost] public async Task<IActionResult> Edit(BookingInput i){var confirmed=(await S.Booking(i.Id)).TrangThai==HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan;await S.EditPendingBooking(i);await ChatEvent(()=>chat.BookingEvent(i.Id,(confirmed?"Khách đề nghị đổi yêu cầu #"+i.Id+" thành: ":"Khách đã sửa yêu cầu #"+i.Id+": ")+i.Start.ToString("dd/MM/yyyy")+(i.End!=null?" – "+i.End.Value.ToString("dd/MM/yyyy"):"")+" · "+i.People+" người"+(confirmed?". Điều kiện đã xác nhận giữ nguyên cho đến khi cơ sở trả lời.":".")));return Done("/Bookings/Detail/"+i.Id,confirmed?"Đã gửi đề nghị đổi. Yêu cầu giữ điều kiện đã xác nhận cho đến khi cơ sở chấp nhận.":"Đã lưu thay đổi thành công.");}
 [SucAuthorize(SucAccess.BookingChange)]
 [Authorize(Roles=TravelService.Traveler),HttpGet] public async Task<IActionResult> Change(long id){var y=await S.Booking(id);S.Require(y.MaTaiKhoan==S.UserId,"Không có quyền.",403);return View(new ChangeInput{Id=id,Version=TravelService.Token(y.RowVersion),Start=y.NgayBatDau,End=y.NgayKetThuc,People=y.SoNguoi,Quantity=y.SoLuong});}
 [SucAuthorize(SucAccess.BookingChange)]
 [Authorize(Roles=TravelService.Traveler),HttpPost] public async Task<IActionResult> Change(ChangeInput i){await S.ChangeBooking(i);await ChatEvent(()=>chat.BookingEvent(i.Id,"Khách gửi đề nghị "+(i.Kind=="Huy"?"hủy":"điều chỉnh")+" yêu cầu #"+i.Id+". Điều kiện hiện tại giữ hiệu lực cho đến khi hai bên thống nhất."));return Done("/Bookings/Changes/"+i.Id,"Đề nghị đã gửi. Điều kiện hiện tại giữ hiệu lực cho đến khi hai bên chấp nhận.");}
 [SucAuthorize(SucAccess.BookingChange)]
 [HttpPost] public async Task<IActionResult> ChangeAction(CommandInput i,long bookingId){await S.ChangeAction(i);await ChatEvent(async()=>{var y=await S.Booking(bookingId);await chat.BookingEvent(bookingId,(User.IsInRole(TravelService.Traveler)?"Khách ":"Cơ sở ")+(i.Decision switch{"ChapNhan"=>"đã chấp nhận","TuChoi"=>"đã từ chối","DaRut"=>"đã rút",_=>"đã trả lời"})+" đề nghị điều chỉnh yêu cầu #"+bookingId+(i.Decision=="ChapNhan"?". Điều kiện mới: "+y.NgayBatDau.ToString("dd/MM/yyyy")+(y.NgayKetThuc!=null?" – "+y.NgayKetThuc.Value.ToString("dd/MM/yyyy"):"")+" · "+y.SoNguoi+" người.":"."));});return Done("/Bookings/Detail/"+bookingId,i.Decision switch{"ChapNhan"=>"Đã chấp nhận: yêu cầu cập nhật theo điều kiện mới.","TuChoi"=>"Đã từ chối đề nghị: yêu cầu giữ điều kiện đã xác nhận.","DaRut"=>"Đã rút đề nghị: yêu cầu giữ điều kiện đã xác nhận.",_=>"Đã lưu thay đổi thành công."});}
 [SucAuthorize(SucAccess.ServiceResult)]
 [Authorize(Roles=TravelService.ProviderRole),HttpPost] public async Task<IActionResult> Result(CommandInput i){await S.RecordResult(i);await ChatEvent(()=>chat.BookingStatusEvent(i.Id,i.Decision));return Done("/Bookings/Outcome/"+i.Id);}
 [SucAuthorize(SucAccess.ServiceResult)]
 [HttpPost] public async Task<IActionResult> ResultAction(CommandInput i,long bookingId){await S.ResultAction(i);return Done("/Bookings/Outcome/"+bookingId);}
}
