using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace HoTroDuLich.Web.Services;

/// <summary>
/// Mã hóa tệp trong kho bằng AES-256-GCM (đặc tả 4.289, 4.413, 4.417).
/// Định dạng: "HTENC1" | nonce 12 byte | tag 16 byte | bản mã. Tệp không có phần đầu này là tệp cũ lưu dạng rõ, vẫn đọc được.
/// Khóa: UploadFiles:KhoaMaHoa (base64, 32 byte) trong cấu hình; nếu không có thì tạo một lần và lưu ở thư mục khóa,
/// được bảo vệ bằng Data Protection của ứng dụng.
/// </summary>
public sealed class MaHoaTep
{
    static readonly byte[] DauTep = "HTENC1"u8.ToArray();
    readonly byte[] khoa;

    public MaHoaTep(IConfiguration config, IWebHostEnvironment env, IDataProtectionProvider dp)
    {
        var cauHinh = config["UploadFiles:KhoaMaHoa"];
        if (!string.IsNullOrWhiteSpace(cauHinh)) { khoa = Convert.FromBase64String(cauHinh); }
        else
        {
            var thuMuc = Path.GetFullPath(config["DataProtection:ThuMucKhoa"] ?? Path.Combine("App_Data", "keys"), env.ContentRootPath);
            Directory.CreateDirectory(thuMuc);
            var tep = Path.Combine(thuMuc, "upload-file.key");
            var baoVe = dp.CreateProtector("HoTroDuLich.UploadFiles.Key");
            if (File.Exists(tep)) khoa = baoVe.Unprotect(File.ReadAllBytes(tep));
            else { khoa = RandomNumberGenerator.GetBytes(32); File.WriteAllBytes(tep, baoVe.Protect(khoa)); }
        }
        if (khoa.Length != 32) throw new InvalidOperationException("Khóa mã hóa tệp (UploadFiles:KhoaMaHoa) phải dài 32 byte.");
    }

    public byte[] MaHoa(byte[] goc)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var tag = new byte[16];
        var ban = new byte[goc.Length];
        using (var aes = new AesGcm(khoa, 16)) aes.Encrypt(nonce, goc, ban, tag);
        return [.. DauTep, .. nonce, .. tag, .. ban];
    }

    public static bool DaMaHoa(ReadOnlySpan<byte> duLieu) => duLieu.Length >= DauTep.Length + 28 && duLieu[..DauTep.Length].SequenceEqual(DauTep);

    public byte[] GiaiMa(byte[] duLieu)
    {
        if (!DaMaHoa(duLieu)) return duLieu;
        var o = DauTep.Length;
        var nonce = duLieu.AsSpan(o, 12); var tag = duLieu.AsSpan(o + 12, 16); var ban = duLieu.AsSpan(o + 28);
        var goc = new byte[ban.Length];
        using (var aes = new AesGcm(khoa, 16)) aes.Decrypt(nonce, ban, tag, goc);
        return goc;
    }

    public async Task<byte[]> DocAsync(string duongDan) => GiaiMa(await File.ReadAllBytesAsync(duongDan));
}

public static class TepTrongKhoExtensions
{
    /// <summary>Trả tệp trong kho đã giải mã (thay cho PhysicalFile, vì tệp trên đĩa có thể đã mã hóa).</summary>
    public static async Task<IActionResult> TepTrongKho(this ControllerBase c, string duongDan, string loai, string? tenTai = null)
    {
        if (!File.Exists(duongDan)) return c.NotFound();
        var duLieu = await c.HttpContext.RequestServices.GetRequiredService<MaHoaTep>().DocAsync(duongDan);
        return tenTai == null ? c.File(duLieu, loai) : c.File(duLieu, loai, tenTai);
    }
}
