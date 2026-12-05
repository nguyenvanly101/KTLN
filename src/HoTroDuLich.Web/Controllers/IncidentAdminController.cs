using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace HoTroDuLich.Web.Controllers;

/// <summary>
/// Dieu phoi su co cho quan tri vien (dot 3): trung tam dieu phoi, canh bao dien rong, kich ban co phien ban, hang ra soat,
/// canh bao co so nhieu su co. Trang xac minh bien ban cong khai (khong can dang nhap).
/// </summary>
[Authorize(Roles = TravelService.AdminRole)]
public class IncidentAdminController(TravelService s, IncidentCaseService cases) : AppController(s)
{
 async Task<IActionResult> Try(string back, Func<Task> work, string ok)
 {
  try { await work(); return Done(back, ok); }
  catch (BusinessException b) when (b.Status is 400 or 404 or 409 or 422) { TempData["IncidentError"] = b.Message; return LocalRedirect(back); }
 }

 [HttpGet("/quan-tri/dieu-phoi")] public async Task<IActionResult> Center() => View("/Views/IncidentAdmin/Center.cshtml", await cases.Center());

 [HttpGet("/quan-tri/canh-bao")]
 public async Task<IActionResult> Alerts() { ViewBag.Input = new AreaAlertInput { From = TravelService.Today, To = TravelService.Today.AddDays(2) }; return View("/Views/IncidentAdmin/Alerts.cshtml", await cases.Alerts()); }

 [HttpPost("/quan-tri/canh-bao")]
 public async Task<IActionResult> CreateAlert(AreaAlertInput input)
 {
  try { var id = await cases.CreateAlert(input); return Done("/quan-tri/canh-bao/" + id, "Đã phát cảnh báo và tạo sự cố cho các chuyến trong khu vực."); }
  catch (BusinessException b) when (b.Status is 400 or 409 or 422)
  {
   TempData["IncidentError"] = b.Message; ViewBag.Input = input; Response.StatusCode = b.Status;
   return View("/Views/IncidentAdmin/Alerts.cshtml", await cases.Alerts());
  }
 }

 [HttpGet("/quan-tri/canh-bao/{id:long}")]
 public async Task<IActionResult> Alert(long id) { var (row, trips) = await cases.Alert(id); ViewBag.Trips = trips; return View("/Views/IncidentAdmin/Alert.cshtml", row); }

 [HttpPost("/quan-tri/canh-bao/{id:long}/ket-thuc")]
 public Task<IActionResult> EndAlert(long id) => Try("/quan-tri/canh-bao/" + id, () => cases.EndAlert(id), "Đã kết thúc cảnh báo và báo các chuyến.");

 [HttpGet("/quan-tri/kich-ban")] public async Task<IActionResult> Playbooks() => View("/Views/IncidentAdmin/Playbooks.cshtml", await cases.Playbooks());

 [HttpGet("/quan-tri/kich-ban/{key}")]
 public async Task<IActionResult> Playbook(string key, long? tuSuCo) => View("/Views/IncidentAdmin/Playbook.cshtml", await cases.PlaybookFor(key, tuSuCo));

 [HttpPost("/quan-tri/kich-ban/{key}")]
 public async Task<IActionResult> SavePlaybook(string key, PlaybookInput input)
 {
  input.Key = key;
  try { var v = await cases.SavePlaybook(input); return Done("/quan-tri/kich-ban/" + key, $"Đã lưu phiên bản {v}. Sự cố tạo từ bây giờ dùng phiên bản này; sự cố đang chạy giữ phiên bản cũ."); }
  catch (BusinessException b) when (b.Status is 400 or 404 or 422) { TempData["IncidentError"] = b.Message; return LocalRedirect("/quan-tri/kich-ban/" + key + (input.FromIncident is long f ? "?tuSuCo=" + f : "")); }
 }

 [HttpPost("/quan-tri/kich-ban/{key}/ngung")]
 public Task<IActionResult> StopPlaybook(string key) => Try("/quan-tri/kich-ban/" + key, () => cases.StopPlaybook(key), "Đã ngừng kịch bản của quản trị viên; sự cố mới dùng kịch bản mặc định.");

 [HttpGet("/quan-tri/ra-soat")] public async Task<IActionResult> Review() => View("/Views/IncidentAdmin/Review.cshtml", await cases.Review());

 [HttpPost("/quan-tri/ra-soat/{id:long}")]
 public async Task<IActionResult> Label(long id, string? label, string? next)
 {
  try
  {
   await cases.LabelIncident(id, label);
   if (next == "kich-ban") { var i = await cases.Page(id); return Done("/quan-tri/kich-ban/" + i.Incident.LoaiTinhHuong + "?tuSuCo=" + id, "Đã gắn nhãn. Sửa kịch bản từ sự cố này rồi lưu thành phiên bản mới."); }
   return Done("/quan-tri/ra-soat", "Đã gắn nhãn.");
  }
  catch (BusinessException b) when (b.Status is 404 or 422) { TempData["IncidentError"] = b.Message; return LocalRedirect("/quan-tri/ra-soat"); }
 }

 [HttpPost("/quan-tri/co-so-canh-bao/{id:long}")]
 public Task<IActionResult> Surge(long id, string? op) => Try("/quan-tri/dieu-phoi#co-so", () => cases.HandleSurge(id, op), op == "TamNgung" ? $"Đã tạm ngừng nhận khách mới {IncidentCaseService.PauseDays} ngày và báo cơ sở." : "Đã bỏ qua cảnh báo.");

 // ---------- Xac minh bien ban (cong khai) ----------
 [AllowAnonymous, HttpGet("/xac-minh")]
 public IActionResult VerifyForm(string? ma) => !string.IsNullOrWhiteSpace(ma) ? LocalRedirect("/xac-minh/" + IncidentCaseService.NormalizeCode(ma)) : View("/Views/IncidentAdmin/Verify.cshtml", null);

 [AllowAnonymous, HttpGet("/xac-minh/{code}"), EnableRateLimiting("chat")]
 public async Task<IActionResult> Verify(string code)
 {
  Response.Headers.CacheControl = "no-store";
  var r = await cases.Verify(code);
  ViewBag.Code = code;
  if (r == null) Response.StatusCode = 404;
  return View("/Views/IncidentAdmin/Verify.cshtml", r);
 }
}
