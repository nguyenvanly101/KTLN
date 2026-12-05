using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HoTroDuLich.Web.Controllers;

/// <summary>Khách du lịch và nhà cung cấp gửi, theo dõi báo cáo dịch vụ.</summary>
public sealed class ServiceReportsController(TravelService travel,ServiceReportService reports):AppController(travel)
{
 const string Reporters=TravelService.Traveler+","+TravelService.ProviderRole;
 [Authorize(Roles=Reporters),HttpPost("/dich-vu/{id:long}/bao-cao"),EnableRateLimiting("chat"),RequestSizeLimit(16*1024*1024)]
 public async Task<IActionResult> Submit(long id,ServiceReportInput input)
 {
  await reports.Submit(id,input);
  return Done("/Explore/Detail/"+id,"Đã gửi báo cáo. Quản trị viên sẽ xem xét và báo kết quả cho bạn.");
 }
 [Authorize(Roles=Reporters),HttpGet("/bao-cao-dich-vu/cua-toi")] public async Task<IActionResult> Mine()=>V("ServiceReports/Mine",await reports.Mine());
 [Authorize(Roles=Reporters+","+TravelService.AdminRole),HttpGet("/bao-cao-dich-vu/{id:long}/bang-chung/{index:int}")]
 public async Task<IActionResult> Evidence(long id,int index)
 {
  var path=await reports.EvidenceFile(id,index);
  Response.Headers.CacheControl="private, max-age=3600";
  return await this.TepTrongKho(path,Path.GetExtension(path).Equals(".png",StringComparison.OrdinalIgnoreCase)?"image/png":"image/jpeg");
 }
}

/// <summary>Quản trị viên xử lý báo cáo dịch vụ, gom theo từng dịch vụ.</summary>
[Authorize(Roles=TravelService.AdminRole)]
public sealed class ServiceReportAdminController(TravelService travel,ServiceReportService reports):AppController(travel)
{
 [HttpGet("/quan-tri/bao-cao-dich-vu")]
 public async Task<IActionResult> Index(string? status){var s=status=="DaXuLy"?"DaXuLy":"ChoXuLy";return V("ServiceReports/Queue",(s,await reports.Queue(s)));}
 [HttpGet("/quan-tri/bao-cao-dich-vu/{id:long}")]
 public async Task<IActionResult> Detail(long id)=>V("ServiceReports/Detail",await reports.Detail(id));
 [HttpPost("/quan-tri/bao-cao-dich-vu/{id:long}/xu-ly")]
 public async Task<IActionResult> Decide(long id,string? result,string? response)
 {
  await reports.Decide(id,result,response);
  return Done("/quan-tri/bao-cao-dich-vu/"+id,"Đã xử lý báo cáo: "+ServiceReportService.ResultLabel(result)+".");
 }
}

/// <summary>Khách khiếu nại kết quả cơ sở ghi (Đã phục vụ / Khách không đến); quản trị viên kết luận cuối.</summary>
public sealed class ResultDisputesController(TravelService travel,ResultDisputeService disputes):AppController(travel)
{
 [Authorize(Roles=TravelService.Traveler),HttpPost("/yeu-cau/{id:long}/khieu-nai-ket-qua")]
 public async Task<IActionResult> Dispute(long id,string? text)
 {
  await disputes.Dispute(id,text);
  return Done("/Bookings/Detail/"+id,"Đã chuyển quản trị viên xem xét. Bạn sẽ nhận thông báo khi có kết luận.");
 }
 [Authorize(Roles=TravelService.AdminRole),HttpGet("/quan-tri/khieu-nai-ket-qua")]
 public async Task<IActionResult> Queue(string? status){var open=status!="DaXuLy";return V("ResultDisputes/Queue",(open,await disputes.Queue(open)));}
 [Authorize(Roles=TravelService.AdminRole),HttpPost("/quan-tri/khieu-nai-ket-qua/{id:long}")]
 public async Task<IActionResult> Decide(long id,string? decision,string? conclusion)
 {
  await disputes.Decide(id,decision,conclusion);
  return Done("/quan-tri/khieu-nai-ket-qua","Đã kết luận khiếu nại, hai bên đã được thông báo.");
 }
}
