using HoTroDuLich.Web.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HoTroDuLich.UnitTests.HaTang;

/// <summary>
/// Môi trường kiểm thử đơn vị (kế hoạch KHKT-DV-01, mục 6.2): CSDL SQL Server LocalDB riêng
/// "HoTroDuLich_KiemThuDonVi", dựng từ chính các script Database/*.sql của ứng dụng; dùng DI thật của ứng dụng,
/// bỏ các tác vụ nền.
/// </summary>
public sealed class MoiTruongKiemThu : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TenCsdl = "HoTroDuLich_KiemThuDonVi";
    public static string ChuoiKetNoi =>
        Environment.GetEnvironmentVariable("KIEMTHU_CSDL")
        ?? $@"Server=(localdb)\MSSQLLocalDB;Database={TenCsdl};Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;Command Timeout=120";

    public static string ThuMucWeb
    {
        get
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "src", "HoTroDuLich.Web"))) d = d.Parent;
            return Path.Combine(d?.FullName ?? throw new DirectoryNotFoundException("Không thấy src/HoTroDuLich.Web"), "src", "HoTroDuLich.Web");
        }
    }

    /// <summary>Kho tệp của lượt chạy: thư mục tạm riêng, không đụng App_Data/uploads của ứng dụng.</summary>
    /// <summary>Khóa mã hóa tệp của cấu hình kiểm thử (32 byte cố định).</summary>
    public static readonly string KhoaMaHoaKiemThu = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes("khoa-kiem-thu-don-vi-32-byte-ok!"));
    public static readonly string ThuMucTepTam = Path.Combine(Path.GetTempPath(), "HoTroDuLich_KiemThu_Tep", Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("KiemThuDonVi");
        builder.UseContentRoot(ThuMucWeb);
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:HoTroDuLich"] = ChuoiKetNoi,
            ["Demo:Enabled"] = "false",
            ["UploadFiles:ThuMuc"] = ThuMucTepTam,
            ["UploadFiles:KhoaMaHoa"] = KhoaMaHoaKiemThu,
        }));
        builder.ConfigureServices(s =>
        {
            foreach (var d in s.Where(x => x.ServiceType == typeof(IHostedService) || x.ServiceType == typeof(HoTroDuLich.Web.Services.IGiaoDich)).ToList()) s.Remove(d);
            s.AddScoped<HoTroDuLich.Web.Services.IGiaoDich, GiaoDichTrongCa>();
            foreach (var d in s.Where(x => x.ServiceType == typeof(Microsoft.AspNetCore.Http.IHttpContextAccessor)).ToList()) s.Remove(d);
            s.AddSingleton<Microsoft.AspNetCore.Http.IHttpContextAccessor, NguCanhHttpKiemThu>();
            foreach (var d in s.Where(x => x.ServiceType == typeof(HoTroDuLich.Web.Services.IDongHo)).ToList()) s.Remove(d);
            s.AddSingleton<HoTroDuLich.Web.Services.IDongHo, DongHoGia>();
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Dựng CSDL kiểm thử từ các script của ứng dụng một lần; các lượt sau thấy cờ thì bỏ qua (script 008b, 036 rất nặng).
        await db.Database.OpenConnectionAsync();
        var daDung = false;
        try
        {
            await using var kt = db.Database.GetDbConnection().CreateCommand();
            kt.CommandText = "SELECT COUNT(*) FROM sys.extended_properties WHERE class = 0 AND name = N'HanhTrinh.KiemThuDonVi'";
            daDung = Convert.ToInt32(await kt.ExecuteScalarAsync()) > 0;
        }
        catch { }
        finally { await db.Database.CloseConnectionAsync(); }
        if (!daDung)
        {
            await SchemaDatabase.Initialize(db, ThuMucWeb);
            await db.Database.ExecuteSqlRawAsync("EXEC sys.sp_addextendedproperty @name = N'HanhTrinh.KiemThuDonVi', @value = N'v1'");
        }
        try { await HoTroDuLich.Web.Services.ServiceKinds.LoadAsync(db); } catch { }
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition(Ten)]
public sealed class NhomCsdl : ICollectionFixture<MoiTruongKiemThu> { public const string Ten = "CSDL kiểm thử"; }

/// <summary>Trước ca: mở giao dịch; sau ca: rollback, không để lại dữ liệu (mục 6.3 kế hoạch).</summary>
[Collection(NhomCsdl.Ten)]
public abstract class CaKiemThuCsdl(MoiTruongKiemThu moiTruong) : IAsyncLifetime
{
    protected IServiceScope Scope = null!;
    protected AppDbContext Db = null!;
    Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? gd;

    protected T Lay<T>() where T : notnull => Scope.ServiceProvider.GetRequiredService<T>();

    public virtual async Task InitializeAsync()
    {
        Scope = moiTruong.Services.CreateScope();
        Db = Lay<AppDbContext>();
        DangXuat();
        ((DongHoGia)Lay<HoTroDuLich.Web.Services.IDongHo>()).Dat(null);
        gd = await Db.Database.BeginTransactionAsync();
    }

    public async Task DisposeAsync()
    {
        if (gd != null) { await gd.RollbackAsync(); await gd.DisposeAsync(); }
        Scope.Dispose();
    }

    /// <summary>Giả lập phiên đăng nhập của tài khoản (claim giống SessionAuthentication.SignIn).</summary>
    protected void DangNhap(HoTroDuLich.Web.Domain.TaiKhoan a)
    {
        var claims = new[]
        {
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, a.MaTaiKhoan.ToString()),
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, a.Email),
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, a.VaiTro.ToString()),
            new System.Security.Claims.Claim("stamp", a.DauPhien.ToString()),
            new System.Security.Claims.Claim("issued", DateTime.UtcNow.Ticks.ToString()),
        };
        Lay<Microsoft.AspNetCore.Http.IHttpContextAccessor>().HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
        {
            User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(claims, "KiemThu")),
            RequestServices = Scope.ServiceProvider,
        };
    }

    /// <summary>Đồng hồ giả: cố định “hôm nay” (giờ Việt Nam) cho ca cần ngày cụ thể.</summary>
    protected void HomNay(DateOnly ngay) => ((DongHoGia)Lay<HoTroDuLich.Web.Services.IDongHo>()).Dat(ngay);
    protected DateOnly HomNayThat => Lay<HoTroDuLich.Web.Services.IDongHo>().HomNay;

    /// <summary>Bỏ phiên đăng nhập giả (người xem ẩn danh).</summary>
    protected void DangXuat() => Lay<Microsoft.AspNetCore.Http.IHttpContextAccessor>().HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = Scope.ServiceProvider };

    /// <summary>Ca “giao dịch hủy”: đặt điểm lưu, gọi unit, rồi hủy về điểm lưu; dữ liệu chuẩn bị vẫn còn để so sánh.</summary>
    protected async Task GoiRoiHuy(Func<Task> goi)
    {
        await gd!.CreateSavepointAsync("truoc_goi");
        try { await goi(); await Db.SaveChangesAsync(); }
        finally { await gd.RollbackToSavepointAsync("truoc_goi"); Db.ChangeTracker.Clear(); }
    }

    /// <summary>Ghi dữ liệu chuẩn bị rồi bỏ theo dõi để unit đọc lại từ CSDL.</summary>
    protected async Task Luu()
    {
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }
}

/// <summary>
/// Test double của IGiaoDich (mục 6.3): chạy công việc trong giao dịch của ca kiểm thử thay vì mở giao dịch Serializable mới;
/// lỗi thì hủy về điểm lưu như giao dịch thật hủy.
/// </summary>
public sealed class GiaoDichTrongCa(AppDbContext db) : HoTroDuLich.Web.Services.IGiaoDich
{
    public async Task ThucHienAsync(Func<Task> work) => await ThucHienAsync(async () => { await work(); return true; });
    public async Task<T> ThucHienAsync<T>(Func<Task<T>> work)
    {
        var tx = db.Database.CurrentTransaction;
        var ten = "gd" + Guid.NewGuid().ToString("N")[..8];
        if (tx != null) await tx.CreateSavepointAsync(ten);
        try { var kq = await work(); await db.SaveChangesAsync(); return kq; }
        catch { if (tx != null) await tx.RollbackToSavepointAsync(ten); db.ChangeTracker.Clear(); throw; }
    }
}

/// <summary>IHttpContextAccessor giữ ngữ cảnh trong trường thường (không AsyncLocal) để phiên đăng nhập giả đặt ở InitializeAsync còn hiệu lực trong ca.</summary>
public sealed class NguCanhHttpKiemThu : Microsoft.AspNetCore.Http.IHttpContextAccessor
{
    public Microsoft.AspNetCore.Http.HttpContext? HttpContext { get; set; }
}

/// <summary>Đồng hồ giả (mục 6.3): null = giờ thật; đặt một ngày thì “bây giờ” là 09:00 giờ Việt Nam ngày đó.</summary>
public sealed class DongHoGia : HoTroDuLich.Web.Services.IDongHo
{
    static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "SE Asia Standard Time" : "Asia/Ho_Chi_Minh");
    DateTime? coDinhUtc;
    public void Dat(DateOnly? ngay) => coDinhUtc = ngay == null ? null : TimeZoneInfo.ConvertTimeToUtc(ngay.Value.ToDateTime(new TimeOnly(9, 0)), Vn);
    public DateTime BayGioUtc => coDinhUtc ?? DateTime.UtcNow;
    public DateOnly HomNay => DateOnly.FromDateTime(DoiSangGioVN(BayGioUtc));
    public DateTime DoiSangGioVN(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Vn);
}
