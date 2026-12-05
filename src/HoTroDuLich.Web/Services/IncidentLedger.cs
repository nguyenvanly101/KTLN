using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record LedgerPhoto(int Index, string? Logged, bool? Match);
/// <summary>Ket qua xac minh cong khai: khong co ten, so dien thoai, noi dung nhat ky; chi so lieu va ma bam.</summary>
public sealed record LedgerCheck(string Code, long Number, string Type, string Stage, DateTime Created, DateTime? Closed, int Entries, int Sealed, bool ChainOk, int? BrokenAt,
 string? FirstHash, string? LastHash, DateTime? LastSealedAt, List<LedgerPhoto> Photos, DateTime CheckedAt);

/// <summary>
/// Bien ban co ma xac thuc:
/// - Nhat ky su co chi ghi them (trigger CSDL chan sua, xoa); moi dong duoc niem phong bang SHA-256 noi voi dong truoc (chuoi bam).
/// - Anh bang chung: ma SHA-256 cua tep goc ghi vao nhat ky ngay luc tai len.
/// - Ma xac minh 12 ky tu va ma QR tren bien ban: bao hiem, cong an mo /xac-minh/{ma} de kiem tra chuoi va anh goc con nguyen.
/// </summary>
public sealed partial class IncidentCaseService
{
 const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
 static readonly string Genesis = new('0', 64);

 static string Hex(byte[] b) => Convert.ToHexString(b).ToLowerInvariant();

 async Task<List<string>> HashPhotos(List<IFormFile> files)
 {
  var list = new List<string>();
  foreach (var f in files) { await using var s = f.OpenReadStream(); list.Add(Hex(await SHA256.HashDataAsync(s))); }
  return list;
 }

 static string PhotoHashes(List<string> hashes, int start) =>
  hashes.Count == 0 ? "" : "SHA-256 tệp gốc: " + string.Join("; ", hashes.Select((h, k) => $"ảnh {start + k + 1} = {h}")) + ".";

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

 /// <summary>Niem phong nhat ky va cap ma xac minh truoc khi in bien ban. Tra ve ma.</summary>
 public async Task<string> SealForReport(long id)
 {
  var a = await Open(id, false);
  Require(a.Viewer != "NhaCungCap", "Không tìm thấy sự cố.", 404);
  await SealLogs(db, id, Clock.BayGioUtc, CancellationToken.None);
  if (a.I.MaXacMinh is string have) return have;
  for (var attempt = 0; attempt < 5; attempt++)
  {
   var code = new string(Enumerable.Range(0, 12).Select(_ => CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)]).ToArray());
   try { await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.TinhHuongPhatSinh SET MaXacMinh = {code} WHERE MaTinhHuong = {id} AND MaXacMinh IS NULL"); }
   catch (Microsoft.Data.SqlClient.SqlException) { continue; }
   var now = await db.TinhHuongPhatSinh.AsNoTracking().Where(i => i.MaTinhHuong == id).Select(i => i.MaXacMinh).SingleAsync();
   if (now != null) return now;
  }
  throw new BusinessException("Chưa cấp được mã xác minh. Thử lại.", 409);
 }

 public static string FormatCode(string code) => code.Length == 12 ? $"{code[..4]}-{code[4..8]}-{code[8..]}" : code;
 public static string NormalizeCode(string? code) => new string((code ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

 /// <summary>Xac minh cong khai: tinh lai chuoi bam va ma anh goc. Khong can dang nhap, khong tra du lieu ca nhan.</summary>
 public async Task<LedgerCheck?> Verify(string? code)
 {
  var c = NormalizeCode(code);
  if (c.Length != 12) return null;
  var i = await db.TinhHuongPhatSinh.AsNoTracking().SingleOrDefaultAsync(x => x.MaXacMinh == c);
  if (i == null) return null;
  var logs = await db.Set<NhatKySuCo>().AsNoTracking().Where(l => l.MaTinhHuong == i.MaTinhHuong).ToListAsync();
  var sealedLogs = logs.Where(l => l.ThuTuBam != null).OrderBy(l => l.ThuTuBam).ToList();
  var prev = Genesis; int? broken = null;
  for (var k = 0; k < sealedLogs.Count; k++)
  {
   var l = sealedLogs[k];
   if (l.ThuTuBam != k + 1 || l.MaBam != LineHash(prev, k + 1, l)) { broken = k + 1; break; }
   prev = l.MaBam!;
  }
  // Anh: ma ghi trong nhat ky luc tai len (dong da niem phong) so voi tep dang luu.
  var logged = new Dictionary<int, string>();
  foreach (var l in sealedLogs.Where(l => l.Loai == "BangChung"))
   foreach (Match m in Regex.Matches(l.NoiDung, @"ảnh (\d+) = ([0-9a-f]{64})")) logged[int.Parse(m.Groups[1].Value)] = m.Groups[2].Value;
  var photos = new List<LedgerPhoto>();
  var files = Evidence(i);
  for (var k = 0; k < files.Count; k++)
  {
   var want = logged.GetValueOrDefault(k + 1);
   bool? match = null;
   if (want != null)
   {
    try { match = File.Exists(files[k]) && Hex(SHA256.HashData(await Resolve<MaHoaTep>().DocAsync(files[k]))) == want; }
    catch (Exception e) when (e is IOException or CryptographicException or UnauthorizedAccessException) { match = false; }
   }
   photos.Add(new LedgerPhoto(k + 1, want, match));
  }
  return new(c, i.MaTinhHuong, DanhMuc.Ten(i.LoaiTinhHuong), StageLabel(i), i.ThoiDiemGhiNhan, i.ThoiDiemDong, logs.Count, sealedLogs.Count, broken == null, broken,
   sealedLogs.FirstOrDefault()?.MaBam, sealedLogs.LastOrDefault()?.MaBam, sealedLogs.LastOrDefault()?.ThoiDiem, photos, Clock.BayGioUtc);
 }
}
