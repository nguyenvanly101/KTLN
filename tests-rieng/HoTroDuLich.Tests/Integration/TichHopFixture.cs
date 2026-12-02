using System.Security.Claims;
using HoTroDuLich.Web.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace HoTroDuLich.Tests.Integration;

/// <summary>
/// Moi truong dung chung cho moi test tich hop:
///   - Khoi dong ung dung that (cung DI, cung dich vu, cung EF) bang WebApplicationFactory
///   - Tro vao CSDL rieng "HoTroDuLich_Test" tren SQL Server LocalDB (KHONG dung CSDL HoTroDuLich that)
///   - Chay SchemaDatabase.Initialize mot lan de tao CSDL va cac bang tu cac file .sql
///   - Tat cac tac vu nen (IHostedService) de khong chen vao ket qua test
/// Lan chay dau tien lau (vai chuc giay) vi phai chay het cac file SQL; cac lan sau CSDL da co nen nhanh.
/// </summary>
public sealed class TichHopFixture : IAsyncLifetime
{
    public const string ChuoiKetNoi =
        "Server=(localdb)\\MSSQLLocalDB;Database=HoTroDuLich_Test;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True";

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:HoTroDuLich", ChuoiKetNoi);
            b.ConfigureTestServices(s =>
            {
                foreach (var d in s.Where(x => x.ServiceType == typeof(IHostedService)).ToList())
                    s.Remove(d);
            });
        });

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var goc = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
        await SchemaDatabase.Initialize(db, goc);
    }

    public async Task DisposeAsync() => await Factory.DisposeAsync();

    /// <summary>Mo mot phien lam viec. nguoiDung = null: chua dang nhap; co gia tri: gia lap da dang nhap voi ma tai khoan va vai tro do.</summary>
    public Phien MoPhien(long? maTaiKhoan = null, string? vaiTro = null)
    {
        var scope = Factory.Services.CreateScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        if (maTaiKhoan != null)
        {
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, maTaiKhoan.Value.ToString()), new(ClaimTypes.Role, vaiTro ?? "KHACH_DU_LICH") };
            http.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Kiem thu"));
        }
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = http;
        return new Phien(scope);
    }
}

public sealed class Phien : IDisposable
{
    private readonly IServiceScope _scope;
    public Phien(IServiceScope scope) => _scope = scope;
    public T Dich<T>() where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();
    public AppDbContext Db => _scope.ServiceProvider.GetRequiredService<AppDbContext>();
    public void Dispose() => _scope.Dispose();
}

[CollectionDefinition("TichHop")]
public class TichHopCollection : ICollectionFixture<TichHopFixture> { }
