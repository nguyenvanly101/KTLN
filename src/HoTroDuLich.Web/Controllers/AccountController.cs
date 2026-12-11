using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace HoTroDuLich.Web.Controllers;
public class AccountController(TravelService s, IConfiguration config, BranchService branchService) : AppController(s)
{
    [SucAuthorize(SucAccess.Login), HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.Demo = config.GetValue<bool>("Demo:Enabled");
        return View(new LoginInput { ReturnUrl = returnUrl });
    }

    [SucAuthorize(SucAccess.Login), HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginInput i)
    {
        var a = await S.Authenticate(i);
        await SessionAuthentication.SignIn(HttpContext, a);
        return LocalRedirect(await AfterSignIn(a, i.ReturnUrl));
    }

    /// <summary>Trang sau khi đăng nhập: phải đổi mật khẩu / xác minh thì đi vòng (giữ trang cần về), còn lại về đúng trang đang xem.</summary>
    internal static async Task<string> AfterSignIn(HttpContext http, TaiKhoan a, string? returnUrl, BranchService? branches = null)
    {
        var target = ReturnTo.Safe(returnUrl);
        if (a.PhaiDoiMatKhau || a.ChuaXacMinhLienHe)
        {
            ReturnTo.Remember(http, target);
            return a.PhaiDoiMatKhau ? "/tai-khoan/doi-mat-khau" : XacMinhController.Page;
        }
        if (target != null) return target;
        if (branches != null && a.VaiTro.ToString() == TravelService.ProviderRole && !await branches.HasAnyBranch(a.MaTaiKhoan)) return "/nha-cung-cap/co-so/them";
        return SucAccess.Home(a.VaiTro.ToString());
    }
    Task<string> AfterSignIn(TaiKhoan a, string? returnUrl) => AfterSignIn(HttpContext, a, returnUrl, branchService);

    [SucAuthorize(SucAccess.Registration), HttpGet]
    public IActionResult Register(string? accountType, string? returnUrl) => View(new RegisterInput { Role = accountType == "provider" ? TravelService.ProviderRole : TravelService.Traveler, ReturnUrl = ReturnTo.Safe(returnUrl) });
    [SucAuthorize(SucAccess.Registration), HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterInput i)
    {
        var a = await S.Register(i);
        ReturnTo.Remember(HttpContext, i.ReturnUrl);
        await SessionAuthentication.SignIn(HttpContext, a);
        return Done(XacMinhController.Page, "Đã tạo tài khoản. Bước cuối: xác minh " + (a.Email != null ? "email" : "số điện thoại") + " để bảo vệ tài khoản.");
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await S.LogLogout();
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Explore");
    }

    [SucAuthorize(SucAccess.Profile), HttpGet]
    public async Task<IActionResult> Profile()
    {
        ViewBag.Account = await S.Find<HoTroDuLich.Web.Domain.TaiKhoan>(S.UserId);
        if (S.Role == TravelService.ProviderRole)
            ViewBag.Provider = await S.MyProvider();
        return View(await S.ProfileForm());
    }

    [SucAuthorize(SucAccess.Profile), HttpPost]
    public async Task<IActionResult> Profile(ProfileInput i)
    {
        await S.SaveProfile(i);
        return Done("/Account/Profile");
    }

    [Authorize, HttpGet("/tai-khoan/doi-mat-khau"), HttpGet("/Account/Password")]
    public IActionResult Password() => View(new PasswordChangeInput());
    [Authorize, HttpPost("/Account/Password")]
    public async Task<IActionResult> Password(PasswordChangeInput i)
    {
        var a = await S.ChangePassword(i);
        await SessionAuthentication.SignIn(HttpContext, a);
        return Done(ReturnTo.Take(HttpContext) ?? SucAccess.Home(S.Role), "Đã đổi mật khẩu và kết thúc các phiên đăng nhập cũ.");
    }

    [SucAuthorize(SucAccess.Deactivation), HttpGet]
    public IActionResult Deactivate() => View(new DeactivationInput());
    [SucAuthorize(SucAccess.Deactivation), HttpPost]
    public async Task<IActionResult> Deactivate(DeactivationInput i) => View("DeactivateReview", await S.Reauthenticate(i.Password));
    [SucAuthorize(SucAccess.Deactivation), HttpPost]
    public async Task<IActionResult> ConfirmDeactivate(string confirmationToken)
    {
        await S.Deactivate(confirmationToken);
        await HttpContext.SignOutAsync();
        return Done("/Account/Login", "Đã ngừng sử dụng tài khoản và kết thúc phiên.");
    }

    public IActionResult Denied()
    {
        Response.StatusCode = 403;
        ViewBag.Message = "Bạn không có quyền truy cập chức năng này.";
        return View("Failure");
    }

    [Authorize]
    public async Task<IActionResult> Notifications() => View(await S.Notifications());
    [Authorize, HttpPost]
    public async Task<IActionResult> Read(long id)
    {
        var target = await S.MarkRead(id);
        return LocalRedirect(Url.IsLocalUrl(target) ? target! : "/thong-bao");
    }

    [Authorize]
    public async Task<IActionResult> Download(string kind, long id)
    {
        var f = await S.AuthorizedFile(kind, id);
        return await this.TepTrongKho(f.Path, f.ContentType, f.Name);
    }
}
