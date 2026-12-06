using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace HoTroDuLich.Web.Controllers;

/// <summary>
/// Su co trong chuyen di: ghi nhan mot cham, xu ly theo buoc co nguoi lam va han chot, nha cung cap tra loi,
/// quan tri vien phan xu, chi dong khi van de xong (IncidentCaseService).
/// </summary>
[Authorize]
public class SupportController(TravelService s, IncidentCaseService cases) : AppController(s)
{
 const string T = TravelService.Traveler;
 static string Url(long id) => "/Support/Detail/" + id;

 /// <summary>Loi nghiep vu cua mot thao tac tren trang su co: quay lai trang va hien loi tai cho, khong mat trang.</summary>
 async Task<IActionResult> Act(long id, Func<Task> work, string ok, string anchor = "xu-ly")
 {
  try { await work(); return Done(Url(id) + "#" + anchor, ok); }
  catch (BusinessException b) when (b.Status is 400 or 403 or 409 or 422 or 429) { TempData["IncidentError"] = b.Message; return LocalRedirect(Url(id) + "#" + anchor); }
 }

 [Authorize(Roles = T), HttpGet]
 public async Task<IActionResult> Index(long? planId)
 {
  var trips = await cases.MyTrips();
  ViewBag.Trips = trips;
  ViewBag.Emergency = await cases.MyEmergencyContact();
  var plan = planId == null ? trips.FirstOrDefault(p => p.NgayBatDau <= TravelService.Today && p.NgayKetThuc >= TravelService.Today) : trips.FirstOrDefault(p => p.MaKeHoach == planId);
  if (planId != null && plan == null) return NotFound();
  ViewBag.Plan = plan;
  ViewBag.Medical = await cases.MyMedical();
  ViewBag.Timers = await cases.MyTimers();
  ViewBag.TimerActivities = plan == null ? new List<HoTroDuLich.Web.Domain.HoatDongLichTrinh>() : (await cases.TripActivities(plan.MaKeHoach)).Where(a => a.Ngay == TravelService.Today).ToList();
  return View(plan == null ? new List<IncidentRow>() : await cases.ForPlan(plan.MaKeHoach));
 }

 [Authorize(Roles = T), HttpGet]
 public async Task<IActionResult> Create(long planId, string? type, long? activityId, long? bookingId)
 {
  var trips = await cases.MyTrips();
  var plan = trips.FirstOrDefault(p => p.MaKeHoach == planId);
  if (plan == null) return NotFound();
  ViewBag.Plan = plan;
  var acts = await cases.TripActivities(planId); var books = await cases.TripBookings(planId);
  ViewBag.Activities = acts;
  ViewBag.Bookings = books;
  ViewBag.Members = await cases.TripMembers(planId);
  // Bao cho mot diem trong lich trinh (nut "Bao su co o ..." tren trang chuyen): chi nhan diem, don thuoc chuyen nay.
  var act = activityId is long a ? acts.FirstOrDefault(x => x.MaHoatDong == a) : null;
  var booking = bookingId is long bk && books.Any(x => x.Booking.MaYeuCau == bk) ? bk : (long?)null;
  return View(new IncidentCreateInput { PlanId = planId, Type = type ?? "DichVuCoVanDe", ActivityId = act?.MaHoatDong, BookingId = booking });
 }

 [Authorize(Roles = T), HttpPost, EnableRateLimiting("chat"), RequestSizeLimit(40 * 1024 * 1024)]
 public async Task<IActionResult> Create(IncidentCreateInput i)
 {
  try { var id = await cases.Create(i); return Done(Url(id), "Đã ghi nhận sự cố và báo những người liên quan."); }
  catch (BusinessException b) when (b.Status is 400 or 403 or 409 or 422)
  {
   ModelState.AddModelError("", b.Message);
   var plan = (await cases.MyTrips()).FirstOrDefault(p => p.MaKeHoach == i.PlanId);
   if (plan == null) return NotFound();
   ViewBag.Plan = plan;
   ViewBag.Activities = await cases.TripActivities(i.PlanId);
   ViewBag.Bookings = await cases.TripBookings(i.PlanId);
   ViewBag.Members = await cases.TripMembers(i.PlanId);
   Response.StatusCode = b.Status;
   return View(i);
  }
 }

 /// <summary>Nguoi trong chuyen thay man hinh hanh dong theo tinh huong; co so va quan tri vien giu trang xu ly day du.</summary>
 [HttpGet] public async Task<IActionResult> Detail(long id)
 {
  var page = await cases.Page(id); ViewBag.Safety = await cases.SafetyFor(id);
  if (page.Viewer is "NguoiGap" or "DiCung") { ViewBag.Claim = await cases.ClaimSummary(page.Incident); ViewBag.SwapNames = await cases.SwapNames(id); return View("DetailTraveler", page); }
  ViewBag.Extras = await cases.Extras(id);
  if (page.Viewer == "NhaCungCap") ViewBag.SwapServices = await cases.SwapServices(page.Incident);
  return View(page);
 }

 // ---------- Dot 3: phien ban lich trinh, tach nhom ----------
 [HttpGet("/Support/{id:long}/lich-trinh")] public async Task<IActionResult> Versions(long id, int? v) => View("Versions", await cases.Versions(id, v));
 [HttpPost("/Support/{id:long}/lich-trinh/khoi-phuc")]
 public async Task<IActionResult> Restore(long id, int v)
 {
  try { var n = await cases.RestoreVersion(id, v); return Done($"/Support/{id}/lich-trinh", $"Đã khôi phục theo phiên bản v{v} ({n} hoạt động)."); }
  catch (BusinessException b) when (b.Status is 400 or 403 or 404 or 409 or 422) { TempData["IncidentError"] = b.Message; return LocalRedirect($"/Support/{id}/lich-trinh?v={v}"); }
 }
 [HttpGet("/Support/{id:long}/tach-nhom")] public async Task<IActionResult> Split(long id) => View("Split", await cases.SplitView(id));
 async Task<IActionResult> SplitAct(long id, Func<Task> work, string ok)
 {
  try { await work(); return Done($"/Support/{id}/tach-nhom", ok); }
  catch (BusinessException b) when (b.Status is 400 or 403 or 404 or 409 or 422) { TempData["IncidentError"] = b.Message; return LocalRedirect($"/Support/{id}/tach-nhom"); }
 }
 [HttpPost("/Support/{id:long}/tach-nhom")] public Task<IActionResult> CreateSplit(long id, List<long> stay, DateOnly? from, string? stayName, string? goName) => SplitAct(id, () => cases.CreateSplit(id, stay, from, stayName, goName), "Đã tách nhóm và báo mọi người.");
 [HttpPost("/Support/{id:long}/tach-nhom/hoat-dong")] public Task<IActionResult> AssignBranch(long id, long activityId, long branch) => SplitAct(id, () => cases.AssignBranch(id, activityId, branch), "Đã chuyển hoạt động.");
 [HttpPost("/Support/{id:long}/tach-nhom/them")] public Task<IActionResult> AddBranchActivity(long id, long branch, DateOnly? day, TimeOnly? time, string? text) => SplitAct(id, () => cases.AddBranchActivity(id, branch, day, time, text), "Đã thêm hoạt động cho nhóm.");
 [HttpPost("/Support/{id:long}/tach-nhom/gop")] public Task<IActionResult> MergeSplit(long id) => SplitAct(id, () => cases.MergeSplit(id), "Đã gộp nhóm lại.");

 // ---------- Dot 2: an toan va nhom ----------
 [HttpPost("/Support/{id:long}/diem-danh")] public Task<IActionResult> CheckIn(long id, bool safe, string? note) => Act(id, () => cases.CheckIn(id, safe, note), safe ? "Đã báo bạn an toàn." : "Đã báo cả nhóm bạn cần giúp.");
 [HttpPost("/Support/{id:long}/viec")] public Task<IActionResult> AddTask(long id, string? text, long assignee, DateTime? due) => Act(id, () => cases.AddTask(id, text, assignee, due), "Đã giao việc.");
 [HttpPost("/Support/{id:long}/viec/{taskId:long}")] public Task<IActionResult> UpdateTask(long id, long taskId, string? decision, string? note) => Act(id, () => cases.UpdateTask(id, taskId, decision, note), "Đã cập nhật việc.");

 [HttpGet("/Support/{id:long}/y-te")]
 public async Task<IActionResult> Medical(long id)
 {
  TripShareController.PrivateHeaders(Response);
  var (med, name, contact, self) = await cases.MedicalFor(id);
  ViewBag.Id = id; ViewBag.Name = name; ViewBag.Contact = contact; ViewBag.Self = self;
  return View("Medical", med);
 }

 [Authorize(Roles = T), HttpPost("/Support/y-te")]
 public async Task<IActionResult> SaveMedical(MedicalInput input, long? planId)
 {
  try { await cases.SaveMedical(input); TempData["Success"] = "Đã lưu thông tin y tế, bảo hiểm."; }
  catch (BusinessException b) when (b.Status is 400 or 422) { TempData["IncidentError"] = b.Message; }
  return LocalRedirect("/Support" + (planId != null ? "?planId=" + planId : "") + "#y-te");
 }

 [Authorize(Roles = T), HttpPost("/Support/hen-gio")]
 public async Task<IActionResult> StartTimer(SafetyTimerInput input)
 {
  try { await cases.StartTimer(input); TempData["Success"] = "Đã hẹn giờ. Về đến nơi nhớ bấm “Đã về”."; }
  catch (BusinessException b) when (b.Status is 400 or 403 or 409 or 422) { TempData["IncidentError"] = b.Message; }
  return LocalRedirect("/Support?planId=" + input.PlanId + "#hen-gio");
 }

 [Authorize(Roles = T), HttpPost("/Support/hen-gio/{timerId:long}")]
 public async Task<IActionResult> TimerAction(long timerId, string? op, int? minutes, long? planId)
 {
  try { await cases.TimerAction(timerId, op, minutes); TempData["Success"] = op switch { "DaVe" => "Đã ghi bạn về an toàn.", "GiaHan" => "Đã gia hạn.", _ => "Đã hủy hẹn giờ." }; }
  catch (BusinessException b) when (b.Status is 400 or 404 or 409 or 422) { TempData["IncidentError"] = b.Message; }
  return LocalRedirect("/Support" + (planId != null ? "?planId=" + planId : "") + "#hen-gio");
 }

 [Authorize(Roles = T), HttpGet("/Support/tin-hieu/{signalId:long}")]
 public async Task<IActionResult> Signal(long signalId) { var (sig, plan) = await cases.Signal(signalId); ViewBag.Plan = plan; return View("Signal", sig); }

 [Authorize(Roles = T), HttpPost("/Support/tin-hieu/{signalId:long}")]
 public async Task<IActionResult> AnswerSignal(long signalId, bool problem, int? minutes, string? note)
 {
  try
  {
   var id = await cases.AnswerSignal(signalId, problem, minutes, note);
   return id is long x ? Done(Url(x), "Đã tạo sự cố và báo các bên liên quan.") : Done("/Support", "Cảm ơn bạn đã xác nhận.");
  }
  catch (BusinessException b) when (b.Status is 400 or 409 or 422) { TempData["IncidentError"] = b.Message; return LocalRedirect("/Support/tin-hieu/" + signalId); }
 }

 /// <summary>Trang khan cap: service worker luu ban moi nhat de mo duoc khi mat mang.</summary>
 [Authorize(Roles = T), HttpGet("/khan-cap/cua-toi")]
 public async Task<IActionResult> Emergency()
 {
  Response.Headers.CacheControl = "private, no-cache";
  return View("Emergency", await cases.Sheet());
 }

 [HttpGet("/Support/{id:long}/anh/{index:int}")]
 public async Task<IActionResult> Photo(long id, int index)
 {
  var path = await cases.EvidenceFile(id, index);
  Response.Headers.CacheControl = "private, max-age=3600";
  var ext = Path.GetExtension(path).ToLowerInvariant();
  return await this.TepTrongKho(s.UploadPath(path), ext == ".png" ? "image/png" : ext == ".webp" ? "image/webp" : "image/jpeg");
 }

 // ---------- Canh bao thoi tiet theo du bao (trang chuyen tai sau) ----------
 [Authorize(Roles = T), HttpGet("/Plans/{id:long}/thoi-tiet")]
 public async Task<IActionResult> Weather(long id, CancellationToken ct)
 {
  Response.Headers.CacheControl = "private, no-store";
  return PartialView("_Weather", await cases.Weather(id, ct));
 }

 [Authorize(Roles = T), HttpPost("/Plans/{id:long}/thoi-tiet/doi")]
 public async Task<IActionResult> WeatherMove(long id, DateOnly date, DateOnly toDate)
 {
  var back = $"/Plans/Detail/{id}#thoi-tiet";
  try { var n = await cases.WeatherMove(id, date, toDate); return Done(back, $"Đã dời {n} hoạt động ngoài trời sang {toDate:dd/MM}. Mọi người trong chuyến đã được báo."); }
  catch (BusinessException b) when (b.Status is 403 or 404 or 409 or 422) { TempData["PlanError"] = b.Message; return LocalRedirect(back); }
 }

 // ---------- Ho so bao hiem ----------
 [HttpGet("/Support/{id:long}/ho-so-bao-hiem")]
 public async Task<IActionResult> Claim(long id) => View("Claim", await cases.Claim(id));

 [HttpPost("/Support/{id:long}/chung-tu"), RequestSizeLimit(30 * 1024 * 1024)]
 public async Task<IActionResult> ClaimAdd(long id, string? doc, List<IFormFile> files, string? back)
 {
  var to = back == "ho-so" ? $"/Support/{id}/ho-so-bao-hiem#{doc}" : Url(id) + "#ho-so";
  try { await cases.AddClaimFiles(id, doc, files); return Done(to, "Đã thêm vào hồ sơ bảo hiểm."); }
  catch (BusinessException b) when (b.Status is 400 or 403 or 404 or 422) { TempData["IncidentError"] = b.Message; return LocalRedirect(to); }
 }

 [HttpPost("/Support/{id:long}/chung-tu/{fileId:long}/xoa")]
 public async Task<IActionResult> ClaimRemove(long id, long fileId)
 {
  try { await cases.RemoveClaimFile(id, fileId); return Done($"/Support/{id}/ho-so-bao-hiem", "Đã xóa tệp khỏi hồ sơ."); }
  catch (BusinessException b) when (b.Status is 403 or 404) { TempData["IncidentError"] = b.Message; return LocalRedirect($"/Support/{id}/ho-so-bao-hiem"); }
 }

 [HttpGet("/Support/{id:long}/chung-tu/{fileId:long}")]
 public async Task<IActionResult> ClaimFile(long id, long fileId)
 {
  var (path, type, name) = await cases.ClaimFile(id, fileId);
  Response.Headers.CacheControl = "private, no-store";
  return await this.TepTrongKho(s.UploadPath(path), type, type == "application/pdf" ? name : null);
 }

 [HttpPost("/Support/{id:long}/nhan")] public Task<IActionResult> Acknowledge(long id) => Act(id, () => cases.Acknowledge(id), "Đã nhận xem xét tranh chấp.");
 [HttpPost("/Support/{id:long}/buoc")] public Task<IActionResult> Step(long id, long stepId, string decision, string? note) => Act(id, () => cases.Step(id, stepId, decision, note), "Đã cập nhật bước xử lý.");
 [HttpPost("/Support/{id:long}/hoat-dong")] public Task<IActionResult> Activity(long id, long activityId, string decision, DateOnly? newDate, string? note) => Act(id, () => cases.Activity(id, activityId, decision, newDate, note), "Đã cập nhật lịch trình.");
 [HttpPost("/Support/{id:long}/them-hoat-dong")] public Task<IActionResult> AddActivity(long id, long activityId) => Act(id, () => cases.AddActivity(id, activityId), "Đã thêm hoạt động bị ảnh hưởng.");
 [HttpPost("/Support/{id:long}/ghi-chu")] public Task<IActionResult> Note(long id, string? text) => Act(id, () => cases.Note(id, text), "Đã gửi cập nhật cho các bên.");
 [HttpPost("/Support/{id:long}/anh"), RequestSizeLimit(40 * 1024 * 1024)] public Task<IActionResult> Evidence(long id, List<IFormFile> photos) => Act(id, () => cases.AddEvidence(id, photos), "Đã thêm ảnh bằng chứng.");
 [HttpPost("/Support/{id:long}/gan-dich-vu")] public Task<IActionResult> Link(long id, long? bookingId) => Act(id, () => cases.LinkBooking(id, bookingId), "Đã gắn dịch vụ và báo cơ sở.");
 [HttpPost("/Support/{id:long}/thay-the"), EnableRateLimiting("chat")] public Task<IActionResult> Replace(long id, List<string> picks) => Act(id, () => cases.RequestReplacements(id, picks), "Đã gửi yêu cầu thay thế khẩn. Cơ sở xác nhận trước nhận khách; các yêu cầu còn lại tự rút.");
 [HttpPost("/Support/{id:long}/de-xuat")] public Task<IActionResult> Offer(long id, string? kind, string? text, decimal? amount, string? method, DateTime? due, long? serviceId, decimal? newPrice) => Act(id, () => cases.SendOffer(id, kind, text, amount, method, due, serviceId, newPrice), "Đã gửi đề xuất cho khách.");
 [HttpPost("/Support/{id:long}/hoan-tien/{offerId:long}")] public Task<IActionResult> Refund(long id, long offerId, bool received, bool split) => Act(id, () => cases.ConfirmRefund(id, offerId, received, split), received ? "Đã ghi nhận tiền hoàn vào đơn." : "Đã báo chưa nhận tiền; quản trị viên sẽ xem xét.", "de-xuat");
 [HttpPost("/Support/{id:long}/de-xuat/{offerId:long}")] public Task<IActionResult> DecideOffer(long id, long offerId, bool accept, string? reason) => Act(id, () => cases.DecideOffer(id, offerId, accept, reason), accept ? "Đã chấp nhận đề xuất và báo cơ sở." : "Đã từ chối đề xuất và báo cơ sở.");
 [HttpPost("/Support/{id:long}/cam-ket/{commitId:long}/da-lam")] public Task<IActionResult> CommitmentDone(long id, long commitId, string? note) => Act(id, () => cases.CommitmentDone(id, commitId, note), "Đã báo khách xác nhận.");
 [HttpPost("/Support/{id:long}/cam-ket/{commitId:long}")] public Task<IActionResult> CommitmentAnswer(long id, long commitId, bool received, string? note) => Act(id, () => cases.CommitmentAnswer(id, commitId, received, note), received ? "Đã xác nhận đã nhận." : "Đã báo cơ sở và quản trị viên.");
 [HttpPost("/Support/{id:long}/phuong-an")] public Task<IActionResult> Option(long id, string? key) => Act(id, () => cases.ApplyOption(id, key), "Đã thực hiện phương án.", "lich-hom-nay");
 [HttpPost("/Support/{id:long}/tre")] public Task<IActionResult> Delay(long id, int minutes) => Act(id, () => cases.SetDelay(id, minutes), minutes > 0 ? $"Đã tính lại lịch hôm nay với {minutes} phút trễ." : "Đã bỏ số phút trễ.", "lich-hom-nay");
 [HttpPost("/Support/{id:long}/tac-dong")] public Task<IActionResult> Impact(long id, IncidentImpactInput input) => Act(id, () => cases.UpdateImpact(id, input), "Đã cập nhật tác động và tính lại mức độ.");
 [HttpPost("/Support/{id:long}/chuyen-cap")] public Task<IActionResult> Escalate(long id, string? reason) => Act(id, () => cases.Escalate(id, reason), "Đã chuyển quản trị viên hỗ trợ.");
 [HttpPost("/Support/{id:long}/phan-xu")] public Task<IActionResult> Rule(long id, string ruling, string? text, decimal? amount) => Act(id, () => cases.Rule(id, ruling, text, amount), "Đã kết luận và báo các bên.");
 [HttpPost("/Support/{id:long}/xac-nhan")] public Task<IActionResult> Confirm(long id, bool ok, string? text) => Act(id, () => cases.Confirm(id, ok, text), ok ? "Sự cố đã đóng." : "Đã thêm phần cần xử lý tiếp.");
 [HttpPost("/Support/{id:long}/mo-lai")] public Task<IActionResult> Reopen(long id, string? reason) => Act(id, () => cases.Reopen(id, reason), "Đã mở lại sự cố.");
 [HttpPost("/Support/{id:long}/dung")] public Task<IActionResult> Stop(long id, string? reason) => Act(id, () => cases.Stop(id, reason), "Đã dừng xử lý sự cố.");

 [Authorize(Roles = T), HttpPost]
 public async Task<IActionResult> EmergencyContact(string? name, string? relation, string? phone, long? planId)
 {
  try { await cases.SaveEmergencyContact(name, relation, phone); TempData["Success"] = "Đã lưu người liên hệ khẩn cấp."; }
  catch (BusinessException b) when (b.Status is 400 or 422) { TempData["IncidentError"] = b.Message; }
  return LocalRedirect("/Support" + (planId != null ? "?planId=" + planId : ""));
 }

 [Authorize(Roles = TravelService.ProviderRole), HttpGet("/nha-cung-cap/su-co")]
 public async Task<IActionResult> Provider() => View("Provider", await cases.ForProvider());

 [Authorize(Roles = TravelService.AdminRole), HttpGet("/quan-tri/su-co")]
 public async Task<IActionResult> Queue(string? tab) { ViewBag.Tab = tab is "tat-ca" or "dong" ? tab : "can-xu-ly"; return View("Queue", await cases.Queue((string)ViewBag.Tab)); }
}
