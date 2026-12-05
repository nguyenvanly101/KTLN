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
 async Task<IActionResult> Act(long id, Func<Task> work, string ok)
 {
  try { await work(); return Done(Url(id) + "#xu-ly", ok); }
  catch (BusinessException b) when (b.Status is 400 or 403 or 409 or 422 or 429) { TempData["IncidentError"] = b.Message; return LocalRedirect(Url(id) + "#xu-ly"); }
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
  return View(plan == null ? new List<IncidentRow>() : await cases.ForPlan(plan.MaKeHoach));
 }

 [Authorize(Roles = T), HttpGet]
 public async Task<IActionResult> Create(long planId, string? type)
 {
  var trips = await cases.MyTrips();
  var plan = trips.FirstOrDefault(p => p.MaKeHoach == planId);
  if (plan == null) return NotFound();
  ViewBag.Plan = plan;
  ViewBag.Activities = await cases.TripActivities(planId);
  ViewBag.Bookings = await cases.TripBookings(planId);
  ViewBag.Members = await cases.TripMembers(planId);
  return View(new IncidentCreateInput { PlanId = planId, Type = type ?? "DichVuCoVanDe" });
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

 [HttpGet] public async Task<IActionResult> Detail(long id) => View(await cases.Page(id));

 [HttpGet("/Support/{id:long}/anh/{index:int}")]
 public async Task<IActionResult> Photo(long id, int index)
 {
  var path = await cases.EvidenceFile(id, index);
  Response.Headers.CacheControl = "private, max-age=3600";
  var ext = Path.GetExtension(path).ToLowerInvariant();
  return await this.TepTrongKho(path, ext == ".png" ? "image/png" : ext == ".webp" ? "image/webp" : "image/jpeg");
 }

 [HttpPost("/Support/{id:long}/nhan")] public Task<IActionResult> Acknowledge(long id) => Act(id, () => cases.Acknowledge(id), "Đã nhận xem xét tranh chấp.");
 [HttpPost("/Support/{id:long}/buoc")] public Task<IActionResult> Step(long id, long stepId, string decision, string? note) => Act(id, () => cases.Step(id, stepId, decision, note), "Đã cập nhật bước xử lý.");
 [HttpPost("/Support/{id:long}/hoat-dong")] public Task<IActionResult> Activity(long id, long activityId, string decision, DateOnly? newDate, string? note) => Act(id, () => cases.Activity(id, activityId, decision, newDate, note), "Đã cập nhật lịch trình.");
 [HttpPost("/Support/{id:long}/them-hoat-dong")] public Task<IActionResult> AddActivity(long id, long activityId) => Act(id, () => cases.AddActivity(id, activityId), "Đã thêm hoạt động bị ảnh hưởng.");
 [HttpPost("/Support/{id:long}/ghi-chu")] public Task<IActionResult> Note(long id, string? text) => Act(id, () => cases.Note(id, text), "Đã gửi cập nhật cho các bên.");
 [HttpPost("/Support/{id:long}/anh"), RequestSizeLimit(40 * 1024 * 1024)] public Task<IActionResult> Evidence(long id, List<IFormFile> photos) => Act(id, () => cases.AddEvidence(id, photos), "Đã thêm ảnh bằng chứng.");
 [HttpPost("/Support/{id:long}/gan-dich-vu")] public Task<IActionResult> Link(long id, long? bookingId) => Act(id, () => cases.LinkBooking(id, bookingId), "Đã gắn dịch vụ và báo cơ sở.");
 [HttpPost("/Support/{id:long}/thay-the"), EnableRateLimiting("chat")] public Task<IActionResult> Replace(long id, List<string> picks) => Act(id, () => cases.RequestReplacements(id, picks), "Đã gửi yêu cầu thay thế khẩn. Cơ sở xác nhận trước nhận khách; các yêu cầu còn lại tự rút.");
 [HttpPost("/Support/{id:long}/de-xuat")] public Task<IActionResult> Offer(long id, string? kind, string? text, decimal? amount, string? method, DateTime? due) => Act(id, () => cases.SendOffer(id, kind, text, amount, method, due), "Đã gửi đề xuất cho khách.");
 [HttpPost("/Support/{id:long}/de-xuat/{offerId:long}")] public Task<IActionResult> DecideOffer(long id, long offerId, bool accept, string? reason) => Act(id, () => cases.DecideOffer(id, offerId, accept, reason), accept ? "Đã chấp nhận; đề xuất được ghi vào sổ cam kết." : "Đã từ chối đề xuất.");
 [HttpPost("/Support/{id:long}/cam-ket/{commitId:long}/da-lam")] public Task<IActionResult> CommitmentDone(long id, long commitId, string? note) => Act(id, () => cases.CommitmentDone(id, commitId, note), "Đã báo khách xác nhận.");
 [HttpPost("/Support/{id:long}/cam-ket/{commitId:long}")] public Task<IActionResult> CommitmentAnswer(long id, long commitId, bool received, string? note) => Act(id, () => cases.CommitmentAnswer(id, commitId, received, note), received ? "Đã xác nhận đã nhận." : "Đã báo cơ sở và quản trị viên.");
 [HttpPost("/Support/{id:long}/phuong-an")] public Task<IActionResult> Option(long id, string? key) => Act(id, () => cases.ApplyOption(id, key), "Đã thực hiện phương án.");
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
