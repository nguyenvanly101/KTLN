using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HoTroDuLich.Web.Controllers;

[Authorize(Roles=TravelService.Traveler)]
public sealed class TripSplitController(TravelService travel,TripSplitService split):AppController(travel)
{
 [HttpGet("/Plans/Split/{id:long}")] public async Task<IActionResult> Index(long id){var page=await split.Page(id);ViewBag.SplitBranches=await IncidentCaseService.BranchPicks(HttpContext.RequestServices.GetRequiredService<HoTroDuLich.Web.Data.AppDbContext>(),id);return V("TripSplit/Index",page);}
 [HttpPost("/Plans/Split/{id:long}")] public async Task<IActionResult> Add(long id,GroupExpenseInput input){input.PlanId=id;await split.Add(input);return Done("/Plans/Split/"+id,"Đã ghi khoản chi và chia cho những người được chọn.");}
 [HttpPost("/Plans/Split/{id:long}/da-tra")] public async Task<IActionResult> Pay(long id,long fromId,long toId,decimal amount){await split.Pay(id,fromId,toId,amount);return Done("/Plans/Split/"+id,"Đã ghi nhận lần trả tiền. Số dư hai bên đã cập nhật.");}
 [HttpPost("/Plans/Split/{id:long}/bo-da-tra")] public async Task<IActionResult> DeletePayment(long id,long paymentId){await split.DeletePayment(id,paymentId);return Done("/Plans/Split/"+id,"Đã bỏ lần trả tiền.");}
 [HttpPost("/Plans/Split/{id:long}/xoa")] public async Task<IActionResult> Delete(long id,long expenseId){await split.Delete(id,expenseId);return Done("/Plans/Split/"+id,"Đã xóa khoản chi.");}
}
