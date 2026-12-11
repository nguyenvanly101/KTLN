using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HoTroDuLich.Web.Controllers;

/// <summary>Xac minh tai khoan bang ma gui qua email hoac SMS. Loi nghiep vu hien ngay tren the cua kenh, khong chuyen trang loi.</summary>
[Authorize]
public class XacMinhController(TravelService s, XacMinhService verify) : AppController(s)
{
    public const string Page = "/tai-khoan/xac-minh";

    [HttpGet(Page)]
    public async Task<IActionResult> Index() => V("Account/Verify", await verify.Page());

    [HttpPost(Page + "/gui"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Send([FromForm] string kenh)
    {
        try
        {
            var devCode = await verify.Gui(kenh);
            if (devCode != null) TempData["XmDev_" + kenh] = devCode;
            TempData["Success"] = kenh == "Sms" ? "Đã gửi mã tới số điện thoại của bạn." : "Đã gửi mã tới email của bạn.";
        }
        catch (BusinessException e) { TempData["XmError_" + kenh] = e.Message; }
        return LocalRedirect(Page + "#" + (kenh == "Sms" ? "xm-sms" : "xm-email"));
    }

    [HttpPost(Page + "/doi"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Change([FromForm] string kenh, [FromForm] string? giaTri, [FromForm] string? matKhau)
    {
        try
        {
            await verify.DoiDiaChi(kenh, giaTri, matKhau);
            TempData["Success"] = kenh == "Sms" ? "Đã lưu số điện thoại. Bấm Gửi mã xác minh để xác minh số này." : "Đã lưu email. Bấm Gửi mã xác minh để xác minh email này.";
        }
        catch (BusinessException e) { TempData["XmError_" + kenh] = e.Message; }
        return LocalRedirect(Page + "#" + (kenh == "Sms" ? "xm-sms" : "xm-email"));
    }

    [HttpPost(Page + "/nhap"), EnableRateLimiting("auth")]
    public async Task<IActionResult> Confirm([FromForm] string kenh, [FromForm] string? ma)
    {
        try
        {
            var moKhoa = await verify.Nhap(kenh, ma);
            TempData["Success"] = kenh == "Sms" ? "Đã xác minh số điện thoại." : "Đã xác minh email.";
            if (moKhoa) return Done(ReturnTo.Take(HttpContext) ?? SucAccess.Home(S.Role), (kenh == "Sms" ? "Đã xác minh số điện thoại" : "Đã xác minh email") + ". Tài khoản đã sẵn sàng; bạn có thể bổ sung " + (kenh == "Sms" ? "email" : "số điện thoại") + " sau trong mục Xác minh tài khoản.");
        }
        catch (BusinessException e) { TempData["XmError_" + kenh] = e.Message; }
        return LocalRedirect(Page + "#" + (kenh == "Sms" ? "xm-sms" : "xm-email"));
    }
}
