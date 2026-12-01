using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HoTroDuLich.Web.Controllers;

/// <summary>So khan cap cho khach (xem tu do). Chuc nang Lich trinh mau da duoc go bo.</summary>
public sealed class GuideController(TravelService travel):AppController(travel)
{
 [AllowAnonymous,HttpGet("/khan-cap")]
 public IActionResult Emergency()=>V("Guide/Emergency");
}
