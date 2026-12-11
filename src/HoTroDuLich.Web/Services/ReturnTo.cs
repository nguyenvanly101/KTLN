namespace HoTroDuLich.Web.Services;

/// <summary>
/// Trang để quay lại sau khi đăng nhập / đăng ký. Chỉ nhận đường dẫn nội bộ ("/..."), không nhận trang đăng nhập, đăng ký,
/// xác minh, đổi mật khẩu, trang lỗi hay API, để người dùng không bị đưa vào vòng lặp hoặc ra ngoài website.
/// Khi phải đi vòng (xác minh liên hệ, đổi mật khẩu bắt buộc) thì trang được giữ trong cookie ngắn hạn rồi lấy ra khi xong.
/// </summary>
public static class ReturnTo
{
    public const string Cookie = "DLTT.Return";
    static readonly string[] Excluded =
    [
        "/account/login", "/account/register", "/account/logout", "/account/denied", "/account/password",
        "/tai-khoan/dang-nhap", "/tai-khoan/dang-ky", "/tai-khoan/dang-xuat", "/tai-khoan/xac-minh", "/tai-khoan/doi-mat-khau",
        "/tai-khoan/ngung-su-dung", "/loi", "/api", "/chat"
    ];

    public static string? Safe(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        url = url.Trim();
        if (url.Length > 2000 || url[0] != '/' || url.StartsWith("//") || url.StartsWith("/\\") || url.Any(char.IsControl)) return null;
        var path = url.Split('?', '#')[0].ToLowerInvariant();
        if (Path.HasExtension(path)) return null;
        if (Excluded.Any(x => path == x || path.StartsWith(x + "/"))) return null;
        return url;
    }

    /// <summary>Trang người dùng đang xem. Với yêu cầu gửi biểu mẫu (POST...) thì lấy trang chứa biểu mẫu (Referer cùng website), vì địa chỉ POST không mở lại được.</summary>
    public static string? Current(HttpContext c)
    {
        if (HttpMethods.IsGet(c.Request.Method) || HttpMethods.IsHead(c.Request.Method))
            return Safe(c.Request.PathBase + c.Request.Path + c.Request.QueryString);
        return FromReferer(c);
    }

    public static string? FromReferer(HttpContext c)
    {
        var referer = c.Request.Headers.Referer.ToString();
        if (!Uri.TryCreate(referer, UriKind.Absolute, out var u)) return null;
        if (!string.Equals(u.Host, c.Request.Host.Host, StringComparison.OrdinalIgnoreCase)) return null;
        if (c.Request.Host.Port is int port && u.Port != port) return null;
        return Safe(u.PathAndQuery);
    }

    /// <summary>Đường dẫn tới trang đăng nhập (hoặc đăng ký) kèm trang quay lại, nếu có.</summary>
    public static string Link(string? returnUrl, string page = "/Account/Login")
    {
        var r = Safe(returnUrl);
        return r == null ? page : page + (page.Contains('?') ? "&" : "?") + "returnUrl=" + Uri.EscapeDataString(r);
    }

    public static void Remember(HttpContext c, string? returnUrl)
    {
        var r = Safe(returnUrl);
        if (r == null) return;
        c.Response.Cookies.Append(Cookie, r, new CookieOptions
        {
            HttpOnly = true, IsEssential = true, SameSite = SameSiteMode.Lax, Path = "/",
            Secure = c.Request.IsHttps, MaxAge = TimeSpan.FromMinutes(30)
        });
    }

    public static bool Has(HttpContext c) => Safe(c.Request.Cookies[Cookie]) != null;

    /// <summary>Lấy trang đã giữ (một lần) rồi xóa cookie.</summary>
    public static string? Take(HttpContext c)
    {
        var r = Safe(c.Request.Cookies[Cookie]);
        if (c.Request.Cookies.ContainsKey(Cookie)) c.Response.Cookies.Delete(Cookie, new CookieOptions { Path = "/" });
        return r;
    }
}
