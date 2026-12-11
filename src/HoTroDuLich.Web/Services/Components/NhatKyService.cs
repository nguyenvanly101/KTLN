using System.Security.Claims;
using System.Data;
using System.ComponentModel.DataAnnotations;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;
using System.Security.Cryptography;

namespace HoTroDuLich.Web.Services;
public partial class NhatKyService(AppDbContext context, IHttpContextAccessor accessor, IWebHostEnvironment environment, IConfiguration configuration, IServiceProvider provider) : NghiepVuService(context, accessor, environment, configuration, provider), INhatKyService
{
    public void Ghi(string kind, string target, long id, string? before, string? after, string? reason = null)
    {
        // Keep complete condition snapshots within the thesis's 200/200/500 columns.
        // Long snapshots are consecutive numbered fragments in the same transaction.
        var count=Math.Max(1,Math.Max(((before?.Length??0)+199)/200,Math.Max(((after?.Length??0)+199)/200,((reason?.Length??0)+479)/480)));
        static string? Part(string? value,int index,int size)=>value==null||index*size>=value.Length?null:value.Substring(index*size,Math.Min(size,value.Length-index*size));
        for(var index=0;index<count;index++)db.NhatKyThaoTac.Add(new(){MaTaiKhoan=UserId==0?(kind=="DangNhapThanhCong"?id:null):UserId,LoaiSuKien=kind,DoiTuong=target,MaDoiTuong=id,TrangThaiTruoc=Part(before,index,200),TrangThaiSau=Part(after,index,200),LyDo=count==1?reason:$"[{index+1}/{count}] "+Part(reason,index,480),DiaChiIP=http.HttpContext?.Connection.RemoteIpAddress?.ToString()});
    }
    public async Task GhiRiengAsync(string kind,string target,long id,string? before,string? after,string? reason=null)
    {
        try
        {
            await using var scope=Resolve<IServiceScopeFactory>().CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<INhatKyService>().Ghi(kind,target,id,before,after,reason);
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().SaveChangesAsync();
        }
        catch(Exception error)
        {
            Resolve<ILogger<NhatKyService>>().LogError("Không thể ghi nhật ký {Kind}; tham chiếu {Reference}; loại lỗi {Type}",kind,http.HttpContext?.TraceIdentifier,error.GetType().Name);
        }
    }
    public async Task<List<NhatKyThaoTac>> LayDanhSachAsync()
    {
        RoleRequired(AdminRole);
        return await TheoMaAsync(await db.NhatKyThaoTac.OrderByDescending(x => x.ThoiDiem).ThenByDescending(x => x.MaNhatKy).Take(200).Select(x => x.MaNhatKy).ToListAsync());
    }

    /// <summary>
    /// Lấy dòng nhật ký theo mã, giữ thứ tự. Sắp xếp trên cả dòng (có cột lý do dài) cần cấp bộ nhớ lớn, trên máy ít RAM
    /// SQL Server có thể chờ cấp phát tới 25 giây; nên chỉ sắp xếp trên mã rồi mới đọc các cột.
    /// </summary>
    async Task<List<NhatKyThaoTac>> TheoMaAsync(List<long> ids)
    {
        if (ids.Count == 0) return [];
        var rows = await db.NhatKyThaoTac.AsNoTracking().Where(x => ids.Contains(x.MaNhatKy)).ToDictionaryAsync(x => x.MaNhatKy);
        return ids.Where(rows.ContainsKey).Select(id => rows[id]).ToList();
    }

    public async Task<AuditPage> LayTrangAsync(string? nhom, string? q, int page)
    {
        RoleRequired(AdminRole);
        const int size = 50;
        nhom = AuditLabels.Normalize(nhom);
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if (q?.Length > 100) q = q[..100];
        string[] login = AuditLabels.LoginEvents, security = AuditLabels.SecurityEvents;

        IQueryable<NhatKyThaoTac> Group(IQueryable<NhatKyThaoTac> src, string g) => g switch
        {
            AuditLabels.Logins => src.Where(x => login.Contains(x.LoaiSuKien)),
            AuditLabels.Security => src.Where(x => security.Contains(x.LoaiSuKien)),
            AuditLabels.All => src,
            _ => src.Where(x => !login.Contains(x.LoaiSuKien) && !security.Contains(x.LoaiSuKien)),
        };

        var source = db.NhatKyThaoTac.AsNoTracking();
        if (q != null)
        {
            var key = q.TrimStart('#');
            if (long.TryParse(key, out var number))
                source = source.Where(x => x.MaTaiKhoan == number || x.MaDoiTuong == number);
            else
            {
                var accounts = await db.TaiKhoan.AsNoTracking().Where(a => a.Email != null && a.Email.Contains(q)).Select(a => a.MaTaiKhoan)
                    .Union(db.HoSoNguoiDung.AsNoTracking().Where(p => p.TenHienThi.Contains(q)).Select(p => p.MaTaiKhoan))
                    .Union(db.NhaCungCapDichVu.AsNoTracking().Where(p => p.TenDonVi.Contains(q)).Select(p => p.MaTaiKhoan))
                    .Take(500).ToListAsync();
                var events = AuditLabels.Matching(q);
                source = source.Where(x => (x.MaTaiKhoan != null && accounts.Contains(x.MaTaiKhoan.Value)) || events.Contains(x.LoaiSuKien) || (x.LyDo != null && x.LyDo.Contains(q)));
            }
        }

        var counts = new Dictionary<string, int>();
        foreach (var (g, _) in AuditLabels.Groups) counts[g] = await Group(source, g).CountAsync();
        var total = counts[nhom];
        var pages = Math.Max(1, (total + size - 1) / size);
        page = Math.Clamp(page, 1, pages);
        var ids = await Group(source, nhom).OrderByDescending(x => x.ThoiDiem).ThenByDescending(x => x.MaNhatKy)
            .Skip((page - 1) * size).Take(size).Select(x => x.MaNhatKy).ToListAsync();
        var rows = await TheoMaAsync(ids);

        var actorIds = rows.Where(x => x.MaTaiKhoan != null).Select(x => x.MaTaiKhoan!.Value).Distinct().ToList();
        var accountsInfo = await db.TaiKhoan.AsNoTracking().Where(a => actorIds.Contains(a.MaTaiKhoan)).Select(a => new { a.MaTaiKhoan, a.Email, a.SoDienThoai, a.VaiTro }).ToListAsync();
        var names = await db.HoSoNguoiDung.AsNoTracking().Where(p => actorIds.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenHienThi);
        var orgs = await db.NhaCungCapDichVu.AsNoTracking().Where(p => actorIds.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p => p.MaTaiKhoan, p => p.TenDonVi);
        var actors = accountsInfo.ToDictionary(a => a.MaTaiKhoan, a => new AuditActor(
            orgs.GetValueOrDefault(a.MaTaiKhoan) ?? names.GetValueOrDefault(a.MaTaiKhoan) ?? a.Email ?? a.SoDienThoai ?? "Tài khoản #" + a.MaTaiKhoan,
            a.Email ?? a.SoDienThoai, Labels.Status(a.VaiTro.ToString())));
        return new AuditPage(rows, actors, counts, nhom, q, new PageNavigation("/Admin/Audit", q ?? "", nhom, page, total, size));
    }

    public async Task<AdminOverview> TongQuanAsync()
    {
        RoleRequired(AdminRole);
        return new(await db.BanCapNhatDichVu.CountAsync(x => x.TrangThaiDuyet == HoTroDuLich.Web.Domain.TrangThaiDuyet.ChoDuyet), await db.HoSoXacMinhNhaCungCap.CountAsync(x => x.TrangThaiXuLy == HoTroDuLich.Web.Domain.TrangThaiHoSoXacMinh.ChoXacMinh), await db.NhaCungCapDichVu.CountAsync(), await db.GiaiTrinhNhaCungCap.CountAsync(x => x.TrangThai == HoTroDuLich.Web.Domain.TrangThaiGiaiTrinh.ChoXemXet));
    }
}

