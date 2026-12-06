using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

/// <summary>
/// Nhat ky su co chi ghi them (trigger CSDL chan sua, xoa); moi dong duoc niem phong bang SHA-256 noi voi dong truoc (chuoi bam),
/// de khi co tranh chap voi co so, quan tri vien biet dien bien khong bi sua. Khong in bien ban, khong co trang xac minh cong khai.
/// </summary>
public sealed partial class IncidentCaseService
{
 static readonly string Genesis = new('0', 64);

 static string Hex(byte[] b) => Convert.ToHexString(b).ToLowerInvariant();

 static string LineHash(string prev, int seq, NhatKySuCo l) =>
  Hex(SHA256.HashData(Encoding.UTF8.GetBytes(FormattableString.Invariant($"{prev}|{seq}|{l.Id}|{l.MaTinhHuong}|{l.MaNguoi}|{l.VaiTro}|{l.Loai}|{l.ThoiDiem:yyyy-MM-ddTHH:mm:ss}|{l.NoiDung}"))));

 /// <summary>
 /// Niem phong cac dong chua co ma bam theo thu tu Id, noi tiep dong niem phong cuoi. Cap nhat bang lenh co dieu kien "MaBam IS NULL"
 /// va chi muc duy nhat (su co, thu tu): hai noi niem phong cung luc thi mot ben bo qua, khong ghi de.
 /// </summary>
 static async Task SealLogs(AppDbContext db, long? incident, DateTime now, CancellationToken token)
 {
  var targets = incident is long one ? [one] : await db.Set<NhatKySuCo>().AsNoTracking().Where(l => l.MaBam == null).Select(l => l.MaTinhHuong).Distinct().Take(50).ToListAsync(token);
  foreach (var id in targets)
  {
   var last = await db.Set<NhatKySuCo>().AsNoTracking().Where(l => l.MaTinhHuong == id && l.ThuTuBam != null).OrderByDescending(l => l.ThuTuBam).Select(l => new { l.ThuTuBam, l.MaBam }).FirstOrDefaultAsync(token);
   var prev = last?.MaBam ?? Genesis; var seq = last?.ThuTuBam ?? 0;
   var open = await db.Set<NhatKySuCo>().AsNoTracking().Where(l => l.MaTinhHuong == id && l.MaBam == null).OrderBy(l => l.Id).Take(500).ToListAsync(token);
   foreach (var l in open)
   {
    var next = seq + 1; var hash = LineHash(prev, next, l);
    int n;
    try { n = await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.NhatKySuCo SET MaBam = {hash}, ThuTuBam = {next} WHERE Id = {l.Id} AND MaBam IS NULL", token); }
    catch (Microsoft.Data.SqlClient.SqlException) { n = 0; }
    if (n == 0) break; // noi khac vua niem phong: lan sau tiep tuc tu dong cuoi.
    prev = hash; seq = next;
   }
  }
 }
}
