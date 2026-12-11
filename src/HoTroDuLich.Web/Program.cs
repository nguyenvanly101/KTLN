using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using System.Security.Claims;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o=>{o.AddServerHeader=false;o.Limits.MaxRequestBodySize=30*1024*1024;});
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o=>o.MultipartBodyLengthLimit=30*1024*1024);
builder.Services.AddHsts(o=>o.MaxAge=TimeSpan.FromDays(365));
if(OperatingSystem.IsWindows()&&!builder.Environment.IsDevelopment())builder.Logging.AddEventLog();
// Add services to the container.
builder.Services.AddControllersWithViews(o =>
{
    o.ValueProviderFactories.Insert(0, new HoTroDuLich.Web.Models.FullTextValueProviderFactory());
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.Filters.Add<NhatKyAntiforgeryFilter>();
    o.Filters.Add<LegacyCompanionFilter>();
    o.Filters.Add<LegacyBookingFilter>();
    o.ModelMetadataDetailsProviders.Add(new HoTroDuLich.Web.Models.VietnameseMetadataProvider());
    o.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((v, f) => $"Giá trị nhập cho {f} không hợp lệ.");
    o.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Vui lòng nhập thông tin bắt buộc.");
    o.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(f => $"{f} phải là một số hợp lệ.");
});
HoTroDuLich.Web.Models.VietnameseMetadataProvider.LocalizeValidators(typeof(Program).Assembly);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("HoTroDuLich")));
builder.Services.AddMemoryCache();
// Mot tac vu nen gap loi (vi du SQL qua gio khi may thieu bo nho) khong duoc lam dung ca website.
builder.Services.Configure<HostOptions>(o => o.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore);
builder.Logging.AddFilter("System.Net.Http.HttpClient.DiscoveryRouting",LogLevel.Warning);
var keyFolder=Path.GetFullPath(builder.Configuration["DataProtection:ThuMucKhoa"]??Path.Combine("App_Data","keys"),builder.Environment.ContentRootPath);
var protection = builder.Services.AddDataProtection().SetApplicationName("HoTroDuLichTuTuc").PersistKeysToFileSystem(new DirectoryInfo(keyFolder));
if (OperatingSystem.IsWindows())
    protection.ProtectKeysWithDpapi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<TravelService>();
builder.Services.AddScoped<TripWorkspaceService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<JourneyService>();
builder.Services.AddScoped<PlanCheckService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<AvailabilityService>();
builder.Services.AddScoped<CompanionService>();
builder.Services.AddScoped<DiscoveryService>();
builder.Services.AddScoped<DestinationPhotos>();
builder.Services.AddScoped<BranchService>();
builder.Services.AddScoped<DiaGioiService>();
builder.Services.AddSingleton<ChatBroker>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<ChatReminderService>();
builder.Services.AddHostedService<ChatReminderWorker>();
builder.Services.AddScoped<FriendService>();
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<TravelerAdminService>();
builder.Services.AddScoped<AdminQueueService>();
builder.Services.AddScoped<TripShareService>();
builder.Services.AddScoped<XacMinhService>();
builder.Services.AddScoped<IGuiMaXacMinh,GuiMaEmail>();
builder.Services.AddScoped<IGuiMaXacMinh,GuiMaSms>();
builder.Services.AddHttpClient("XacMinhSms",c=>c.Timeout=TimeSpan.FromSeconds(15));
builder.Services.AddScoped<TripSplitService>();
builder.Services.AddSingleton<MapSettings>();
builder.Services.AddScoped<PlanBoardService>();
builder.Services.AddHttpClient<GoongPlacesService>(c=>{c.BaseAddress=new Uri("https://rsapi.goong.io/");c.Timeout=TimeSpan.FromSeconds(6);});
builder.Services.AddScoped<QaService>();
builder.Services.AddScoped<ServiceReportService>();
builder.Services.AddScoped<ResultDisputeService>();
builder.Services.AddScoped<IncidentCaseService>();
builder.Services.AddSingleton<WeatherClient>();
builder.Services.AddHttpClient("OpenMeteo",c=>{c.DefaultRequestHeaders.UserAgent.ParseAdd("HanhTrinhTravel/1.0");c.Timeout=TimeSpan.FromSeconds(6);});
builder.Logging.AddFilter("System.Net.Http.HttpClient.OpenMeteo",LogLevel.Warning);
builder.Services.AddScoped<ServiceKindAdminService>();
builder.Services.AddScoped<PlaceSearchService>();
builder.Services.AddSingleton<GoogleMapsClient>();
builder.Services.AddHttpClient("GoogleMaps",c=>c.Timeout=TimeSpan.FromSeconds(12));
builder.Logging.AddFilter("System.Net.Http.HttpClient.GoogleMaps",LogLevel.Warning);
builder.Services.AddTransient<OpenMapPlaces>();
builder.Services.AddHostedService<GoogleLocationCleanup>();
builder.Services.AddScoped<DiscoveryRouter>();
builder.Services.AddHttpClient("DiscoveryRouting",c=>{c.DefaultRequestHeaders.UserAgent.ParseAdd("HanhTrinhTravel/1.0");c.Timeout=TimeSpan.FromSeconds(15);});
builder.Services.AddHostedService<DiscoveryIndexWorker>();
builder.Services.AddFullTextComponents();
builder.Services.AddFullTextContracts();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IDongHo, DongHo>();
builder.Services.AddScoped<IGiaoDich, GiaoDich>();
builder.Services.AddSingleton<MaHoaTep>();
builder.Services.AddScoped<ILuuTep>(sp => (LuuTepService)sp.GetRequiredService<ILuuTepService>());
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/Denied";
    o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    o.SlidingExpiration = true;
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.Name = builder.Environment.IsDevelopment() ? "DLTT.Auth" : "__Host-DLTT.Auth";
    o.Cookie.Path = "/";
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    // Chua dang nhap: API/tin nhan tra 401 (JS tu xu ly); trang thuong chuyen sang dang nhap kem trang dang xem
    // (gui bieu mau thi lay trang chua bieu mau) de dang nhap xong quay lai dung cho do.
    o.Events.OnRedirectToLogin = c =>
    {
        var p = c.Request.Path;
        if (p.StartsWithSegments("/api") || p.StartsWithSegments("/chat") || c.Request.Headers.Accept.ToString().Contains("application/json") || c.Request.Headers.XRequestedWith == "XMLHttpRequest")
        {
            c.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return c.Response.WriteAsJsonAsync(new { message = "Bạn cần đăng nhập để dùng chức năng này.", login = ReturnTo.Link(ReturnTo.FromReferer(c.HttpContext)) });
        }
        c.Response.Redirect(ReturnTo.Link(ReturnTo.Current(c.HttpContext)));
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = c =>
    {
        c.Response.StatusCode = StatusCodes.Status403Forbidden;
        // Trang thuong: de trang loi chung (/loi/403) hien thong bao va duong quay lai; API: tra chu ngan.
        var p = c.Request.Path;
        if (!(p.StartsWithSegments("/api") || p.StartsWithSegments("/chat") || c.Request.Headers.Accept.ToString().Contains("application/json"))) return Task.CompletedTask;
        c.Response.ContentType = "text/plain; charset=utf-8";
        return c.Response.WriteAsync("Bạn không có quyền truy cập chức năng này theo vai trò hiện tại.");
    };
    o.Events.OnValidatePrincipal = async c =>
    {
        var id = long.TryParse(c.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var v) ? v : 0;
        var db = c.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var a = await db.TaiKhoan.AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == id);
        c.HttpContext.Items["MustChangePassword"] = a?.PhaiDoiMatKhau == true;
        c.HttpContext.Items["MustVerifyContact"] = a?.ChuaXacMinhLienHe == true;
        if (a == null || a.TrangThai != HoTroDuLich.Web.Domain.TrangThaiTaiKhoan.HoatDong || a.DauPhien.ToString() != c.Principal?.FindFirstValue("stamp") || !long.TryParse(c.Principal?.FindFirstValue("issued"), out var issued) || DateTime.UtcNow.Ticks - issued > TimeSpan.FromHours(8).Ticks)
            c.RejectPrincipal();
    };
});
builder.Services.AddAuthorization(SucAccess.Configure);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("discovery",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"local",_=>new FixedWindowRateLimiterOptions{PermitLimit=90,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("maps",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"local",_=>new FixedWindowRateLimiterOptions{PermitLimit=12,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("maps-lookup",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"local",_=>new FixedWindowRateLimiterOptions{PermitLimit=40,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("maps-search",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"local",_=>new FixedWindowRateLimiterOptions{PermitLimit=30,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("chat",c=>RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString()??"local",_=>new FixedWindowRateLimiterOptions{PermitLimit=240,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("auth", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddHostedService<NhacDenHanDinhChiService>();
builder.Services.AddHostedService<PreparationReminderService>();
builder.Services.AddHostedService<IncidentDeadlineService>();
var app = builder.Build();
NghiepVuService.DongHoChung = app.Services.GetRequiredService<IDongHo>();
// Configure the HTTP request pipeline.
// Trang loi than thien ca khi chay Development (ban demo tren may): stack trace chi hien khi bat ro Diagnostics:DetailedErrors.
if (app.Environment.IsDevelopment() && !app.Configuration.GetValue<bool>("Diagnostics:DetailedErrors"))
    app.UseExceptionHandler("/loi");
// 403 / 404 khong co noi dung (vd duong dan khong ton tai) -> trang loi tieng Viet co duong quay lai.
app.UseStatusCodePagesWithReExecute("/loi/{0}");
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/loi");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.Use(async (c, next) =>
{
    c.Response.Headers["X-Content-Type-Options"] = "nosniff";
    c.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
    c.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    c.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(self)";
    var vectorOrigins=c.RequestServices.GetRequiredService<MapSettings>().Origins;
    var mapsNonce=Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
    c.Items["MapsNonce"]=mapsNonce;
    c.Response.Headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data: blob: "+vectorOrigins+"https://*.googleapis.com https://*.gstatic.com https://*.google.com https://*.googleusercontent.com; connect-src 'self' "+vectorOrigins+"https://*.googleapis.com https://*.google.com https://*.gstatic.com; style-src 'self' 'nonce-"+mapsNonce+"' https://fonts.googleapis.com; style-src-attr 'unsafe-inline'; script-src 'self' 'nonce-"+mapsNonce+"' https://maps.googleapis.com https://maps.gstatic.com; font-src 'self' https://fonts.gstatic.com; worker-src 'self' blob:; frame-src 'self' https://www.google.com; object-src 'none'; base-uri 'self'; frame-ancestors 'self'; form-action 'self'";
    await next();
});
app.UseMiddleware<NhatKyBaoMatMiddleware>();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.Use(async (c, next) =>
{
    var path = c.Request.Path.Value ?? "/";
    if (c.User.Identity?.IsAuthenticated == true && c.Items["MustChangePassword"] is true && !new[]
    {
        "/tai-khoan/doi-mat-khau",
        "/Account/Password",
        "/Account/Logout",
        "/tai-khoan/dang-xuat"
    }.Contains(path, StringComparer.OrdinalIgnoreCase))
    {
        if (!ReturnTo.Has(c)) ReturnTo.Remember(c, ReturnTo.Current(c));
        c.Response.Redirect("/tai-khoan/doi-mat-khau");
        return;
    }

    // Tai khoan vua dang ky: phai xac minh email hoac so dien thoai truoc khi dung chuc nang khac.
    if (c.User.Identity?.IsAuthenticated == true && c.Items["MustVerifyContact"] is true
        && !path.StartsWith("/tai-khoan/xac-minh", StringComparison.OrdinalIgnoreCase)
        && !new[] { "/Account/Logout", "/tai-khoan/dang-xuat" }.Contains(path, StringComparer.OrdinalIgnoreCase)
        && !Path.HasExtension(path))
    {
        if (!ReturnTo.Has(c)) ReturnTo.Remember(c, ReturnTo.Current(c));
        c.Response.Redirect("/tai-khoan/xac-minh");
        return;
    }

    if (c.User.Identity?.IsAuthenticated == true && new[]
    {
        "/Account/Login",
        "/Account/Register",
        "/tai-khoan/dang-nhap/mo-dang-nhap",
        "/tai-khoan/dang-ky/mo-dang-ky",
        "/tai-khoan/dang-nhap/dang-nhap",
        "/tai-khoan/dang-ky/dang-ky",
        "/tai-khoan/dang-ky/chon-vai-tro"
    }.Contains(path, StringComparer.OrdinalIgnoreCase))
    {
        // Da dang nhap ma mo trang dang nhap/dang ky (vd. link cu co returnUrl): ve trang can den, khong ve trang chu.
        c.Response.Redirect(ReturnTo.Safe(c.Request.Query["returnUrl"].ToString()) ?? SucAccess.Home(c.User.FindFirstValue(ClaimTypes.Role) ?? ""));
        return;
    }

    await next();
});
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Explore}/{action=Index}/{id?}").WithStaticAssets();
if (args.Contains("--initialize") || app.Environment.IsDevelopment())
{
    // Cac buoc chuan bi du lieu luc khoi dong. Khi may thieu bo nho, SQL Server LocalDB co the tra loi cham hoac qua gio:
    // thu lai vai lan, neu van loi thi ghi log va van mo website (tru khi chay --initialize, khi do loi phai duoc bao ra).
    var startLog = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("KhoiDong");
    var strict = args.Contains("--initialize");
    async Task Prepare(string name, Func<IServiceProvider, Task> step)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { using var scope = app.Services.CreateScope(); await step(scope.ServiceProvider); return; }
            catch (Exception e) when (attempt < 3)
            {
                startLog.LogWarning("Buoc khoi dong {Step} loi lan {Attempt} ({Type}); thu lai sau 5 giay.", name, attempt, e.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
            catch (Exception e) when (!strict)
            {
                startLog.LogError(e, "Buoc khoi dong {Step} khong hoan thanh sau 3 lan; website van mo, buoc nay se chay lai o lan khoi dong sau.", name);
                return;
            }
        }
    }
    await Prepare("Seed", sp => Seed.Initialize(sp, app.Environment.ContentRootPath));
    await Prepare("DiaGioi", sp => DiaGioiBootstrap.Assign(sp));
    await Prepare("ChiMucKhamPha", sp => DiscoveryIndexWorker.Initialize(sp));
    if (args.Contains("--initialize"))
        return;
}

try { using var kindScope = app.Services.CreateScope(); await ServiceKinds.LoadAsync(kindScope.ServiceProvider.GetRequiredService<AppDbContext>()); } catch (Exception) { /* chua co bang LoaiDichVu: dung bo mac dinh */ }
app.Run();
