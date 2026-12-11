using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
namespace HoTroDuLich.Web.Controllers;
public class DangKyTaiKhoanController(IDangKyService component,TravelService read):FullTextController<IDangKyService>(component,read) {
 [AllowAnonymous,HttpGet("/tai-khoan/dang-ky/mo-dang-ky")]
 public async Task<IActionResult> MoDangKy([ValidateNever] DangKyTaiKhoanViewModel query) { var m=await C.MoDangKyAsync();m.ReturnUrl=ReturnTo.Safe(query.ReturnUrl);return V("Account/Register",m); }
 [AllowAnonymous,HttpPost("/tai-khoan/dang-ky/chon-vai-tro"),EnableRateLimiting("auth")]
 public async Task<IActionResult> ChonVaiTro(string role) { return V("Account/Register",await C.ChonVaiTroAsync(role)); }
 [AllowAnonymous,HttpPost("/tai-khoan/dang-ky/dang-ky"),EnableRateLimiting("auth")]
 public async Task<IActionResult> DangKy(DangKyTaiKhoanViewModel i) { var a=await C.DangKyAsync(i);await SessionAuthentication.SignIn(HttpContext,a);ReturnTo.Remember(HttpContext,i.ReturnUrl);return Done(XacMinhController.Page,"Đã tạo tài khoản. Bước cuối: xác minh "+(a.Email!=null?"email":"số điện thoại")+" để bảo vệ tài khoản."); }
}
