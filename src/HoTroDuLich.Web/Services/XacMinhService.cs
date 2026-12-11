using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record XacMinhKenh(string Kenh,string? DiaChi,DateTime? XacMinhLuc,bool DangChoMa,int ChoGuiLai);
public sealed record XacMinhPage(XacMinhKenh Email,XacMinhKenh Sms,bool BatBuoc);

/// <summary>Gui ma xac minh qua mot kenh. Tra ve false khi kenh chua duoc cau hinh.</summary>
public interface IGuiMaXacMinh
{
    string Kenh { get; }
    bool DaCauHinh { get; }
    Task Gui(string diaChi, string ma, CancellationToken ct = default);
}

/// <summary>Email qua SMTP. Cau hinh XacMinh:Smtp (Host, Port, User, Password, From, FromName, Ssl); mat khau de trong user-secrets.</summary>
public sealed class GuiMaEmail(IConfiguration config) : IGuiMaXacMinh
{
    public string Kenh => "Email";
    IConfigurationSection S => config.GetSection("XacMinh:Smtp");
    public bool DaCauHinh => !string.IsNullOrWhiteSpace(S["Host"]) && !string.IsNullOrWhiteSpace(S["From"]);
    public async Task Gui(string diaChi, string ma, CancellationToken ct = default)
    {
        using var client = new SmtpClient(S["Host"], int.TryParse(S["Port"], out var port) ? port : 587)
        {
            EnableSsl = !bool.TryParse(S["Ssl"], out var ssl) || ssl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 15000
        };
        if (!string.IsNullOrWhiteSpace(S["User"])) client.Credentials = new NetworkCredential(S["User"], S["Password"]);
        using var mail = new MailMessage(new MailAddress(S["From"]!, S["FromName"] ?? "Hành Trình"), new MailAddress(diaChi))
        {
            Subject = $"Mã xác minh Hành Trình: {ma}",
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false,
            Body = $"Mã xác minh email của bạn là: {ma}\n\nMã có hiệu lực trong {XacMinhService.PhutHieuLuc} phút. Không chia sẻ mã này cho bất kỳ ai, kể cả người tự nhận là nhân viên Hành Trình.\n\nNếu bạn không yêu cầu, hãy bỏ qua email này."
        };
        await client.SendMailAsync(mail, ct);
    }
}

/// <summary>SMS qua Twilio. Cau hinh XacMinh:Twilio (AccountSid, AuthToken, From); AuthToken de trong user-secrets.</summary>
public sealed class GuiMaSms(IConfiguration config, IHttpClientFactory factory) : IGuiMaXacMinh
{
    public string Kenh => "Sms";
    IConfigurationSection S => config.GetSection("XacMinh:Twilio");
    public bool DaCauHinh => !string.IsNullOrWhiteSpace(S["AccountSid"]) && !string.IsNullOrWhiteSpace(S["AuthToken"]) && !string.IsNullOrWhiteSpace(S["From"]);
    public async Task Gui(string diaChi, string ma, CancellationToken ct = default)
    {
        // So Viet Nam 0xxxxxxxxx -> +84xxxxxxxxx
        var to = diaChi.StartsWith('0') ? "+84" + diaChi[1..] : diaChi;
        var http = factory.CreateClient("XacMinhSms");
        using var req = new HttpRequestMessage(HttpMethod.Post, $"https://api.twilio.com/2010-04-01/Accounts/{S["AccountSid"]}/Messages.json")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = to,
                ["From"] = S["From"]!,
                ["Body"] = $"Ma xac minh Hanh Trinh: {ma}. Hieu luc {XacMinhService.PhutHieuLuc} phut. Khong chia se ma nay."
            })
        };
        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes($"{S["AccountSid"]}:{S["AuthToken"]}")));
        using var res = await http.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode) throw new InvalidOperationException("Twilio trả về " + (int)res.StatusCode);
    }
}

/// <summary>
/// Xac minh tai khoan bang ma 6 so qua email hoac SMS.
/// Ma het han sau 10 phut, sai 5 lan thi huy, gui lai sau 60 giay, toi da 5 ma moi gio moi kenh.
/// Khi chay Development ma kenh chua cau hinh: ghi ma vao log va tra ve de hien tren trang (chi de thu).
/// </summary>
public sealed class XacMinhService(AppDbContext context, IHttpContextAccessor accessor, IWebHostEnvironment environment, IConfiguration configuration, IServiceProvider provider, IEnumerable<IGuiMaXacMinh> senders, ILogger<XacMinhService> log)
    : NghiepVuService(context, accessor, environment, configuration, provider)
{
    public const int PhutHieuLuc = 10, SoLanSaiToiDa = 5, GiayChoGuiLai = 60, SoMaMoiGio = 5;

    static string Chuan(string kenh) => kenh.Equals("Sms", StringComparison.OrdinalIgnoreCase) ? "Sms" : kenh.Equals("Email", StringComparison.OrdinalIgnoreCase) ? "Email" : throw new BusinessException("Kênh xác minh không hợp lệ.", 400);
    static string? DiaChiCua(TaiKhoan a, string kenh) => kenh == "Email" ? a.Email : a.SoDienThoai;
    static string Bam(long id, string kenh, string diaChi, string ma) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{id}|{kenh}|{diaChi}|{ma}")));

    async Task<TaiKhoan> Me()
    {
        Require(UserId > 0, "Bạn cần đăng nhập.", 401);
        return await db.TaiKhoan.SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId) ?? throw new BusinessException("Không tìm thấy tài khoản.", 404);
    }

    public async Task<XacMinhPage> Page()
    {
        var a = await Me();
        var now = Clock.BayGioUtc;
        async Task<XacMinhKenh> Kenh(string kenh, DateTime? luc)
        {
            var dia = DiaChiCua(a, kenh);
            var last = await db.Set<MaXacMinh>().AsNoTracking().Where(x => x.MaTaiKhoan == a.MaTaiKhoan && x.Kenh == kenh).OrderByDescending(x => x.TaoLuc).FirstOrDefaultAsync();
            var dang = last != null && !last.DaDung && last.HetHan > now && last.DiaChi == dia;
            var cho = last == null ? 0 : Math.Max(0, GiayChoGuiLai - (int)(now - last.TaoLuc).TotalSeconds);
            return new(kenh, dia, luc, dang, cho);
        }
        return new(await Kenh("Email", a.EmailXacMinhLuc), await Kenh("Sms", a.SoDienThoai == null ? null : a.SoDienThoaiXacMinhLuc), a.ChuaXacMinhLienHe);
    }

    /// <summary>
    /// Them hoac doi email/so dien thoai. Lien he chua xac minh (vi du go nham luc dang ky) doi ngay;
    /// lien he da xac minh phai nhap mat khau hien tai. Dia chi moi luon phai xac minh lai.
    /// </summary>
    public async Task DoiDiaChi(string kenh, string? giaTri, string? matKhau = null)
    {
        kenh = Chuan(kenh);
        var a = await Me();
        if ((kenh == "Email" ? a.EmailXacMinhLuc : a.SoDienThoaiXacMinhLuc) != null)
        {
            Require(!string.IsNullOrEmpty(matKhau), "Nhập mật khẩu hiện tại để đổi " + (kenh == "Email" ? "email" : "số điện thoại") + " đã xác minh.", 400);
            Require(new Microsoft.AspNetCore.Identity.PasswordHasher<TaiKhoan>().VerifyHashedPassword(a, a.MatKhauBam, matKhau!) != Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed, "Mật khẩu hiện tại chưa đúng.", 400);
        }
        string moi;
        if (kenh == "Email")
        {
            moi = (giaTri ?? "").Trim().ToLowerInvariant();
            Require(moi.Length is > 0 and <= 256 && new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(moi) && !moi.Contains(' '), "Email chưa đúng định dạng.", 400);
            Require(!await db.TaiKhoan.AnyAsync(x => x.Email == moi && x.MaTaiKhoan != a.MaTaiKhoan), "Email này đã được dùng cho tài khoản khác.", 409);
            Require(moi != a.Email, "Đây là email hiện tại của bạn.", 400);
            a.Email = moi; a.EmailXacMinhLuc = null;
        }
        else
        {
            moi = NormalizePhone(giaTri) ?? "";
            Require(System.Text.RegularExpressions.Regex.IsMatch(moi, "^0[0-9]{9,10}$"), "Số điện thoại gồm 10–11 chữ số, bắt đầu bằng 0.", 400);
            Require(!await db.TaiKhoan.AnyAsync(x => x.SoDienThoai == moi && x.MaTaiKhoan != a.MaTaiKhoan), "Số điện thoại này đã được dùng cho tài khoản khác.", 409);
            Require(moi != a.SoDienThoai, "Đây là số điện thoại hiện tại của bạn.", 400);
            a.SoDienThoai = moi; a.SoDienThoaiXacMinhLuc = null;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Gui ma moi. Tra ve ma (chi o che do thu khi kenh chua cau hinh) de trang hien len; con lai tra ve null.</summary>
    public async Task<string?> Gui(string kenh)
    {
        kenh = Chuan(kenh);
        var a = await Me();
        var dia = DiaChiCua(a, kenh);
        Require(dia != null, kenh == "Email" ? "Bạn chưa có email. Hãy nhập email trước." : "Bạn chưa có số điện thoại. Hãy nhập số trước.", 422);
        Require((kenh == "Email" ? a.EmailXacMinhLuc : a.SoDienThoaiXacMinhLuc) == null, kenh == "Email" ? "Email đã được xác minh." : "Số điện thoại đã được xác minh.", 422);
        var now = Clock.BayGioUtc;
        var recent = await db.Set<MaXacMinh>().Where(x => x.MaTaiKhoan == a.MaTaiKhoan && x.Kenh == kenh && x.TaoLuc > now.AddHours(-1)).OrderByDescending(x => x.TaoLuc).ToListAsync();
        if (recent.Count > 0)
        {
            var wait = GiayChoGuiLai - (int)(now - recent[0].TaoLuc).TotalSeconds;
            Require(wait <= 0, $"Vui lòng chờ {wait} giây rồi gửi lại mã.", 429);
        }
        Require(recent.Count < SoMaMoiGio, "Bạn đã yêu cầu quá nhiều mã trong một giờ. Vui lòng thử lại sau.", 429);

        var sender = senders.FirstOrDefault(s => s.Kenh == kenh);
        var thu = sender == null || !sender.DaCauHinh;
        Require(!thu || env.IsDevelopment(), kenh == "Email" ? "Website chưa được cấu hình gửi email. Vui lòng báo quản trị viên." : "Website chưa được cấu hình gửi SMS. Vui lòng báo quản trị viên.", 503);

        var ma = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        foreach (var old in recent.Where(x => !x.DaDung)) old.DaDung = true;
        var row = new MaXacMinh { MaTaiKhoan = a.MaTaiKhoan, Kenh = kenh, DiaChi = dia!, MaBam = Bam(a.MaTaiKhoan, kenh, dia!, ma), HetHan = now.AddMinutes(PhutHieuLuc), TaoLuc = now };
        db.Add(row);
        await db.SaveChangesAsync();

        if (thu)
        {
            log.LogWarning("[XacMinh thu] Kenh {Kenh} chua cau hinh. Ma cho tai khoan {Id}: {Ma}", kenh, a.MaTaiKhoan, ma);
            return ma;
        }
        try { await sender!.Gui(dia!, ma); }
        catch (Exception e)
        {
            log.LogError(e, "Gui ma xac minh {Kenh} that bai cho tai khoan {Id}", kenh, a.MaTaiKhoan);
            row.DaDung = true; await db.SaveChangesAsync();
            throw new BusinessException(kenh == "Email" ? "Chưa gửi được email. Vui lòng thử lại sau ít phút." : "Chưa gửi được tin nhắn SMS. Vui lòng thử lại sau ít phút.", 503);
        }
        return null;
    }

    /// <summary>Tra ve true khi day la lan xac minh mo khoa tai khoan vua dang ky.</summary>
    public async Task<bool> Nhap(string kenh, string? ma)
    {
        kenh = Chuan(kenh);
        ma = new string((ma ?? "").Where(char.IsDigit).ToArray());
        Require(ma.Length == 6, "Mã xác minh gồm 6 chữ số.", 400);
        var a = await Me();
        var dia = DiaChiCua(a, kenh);
        var now = Clock.BayGioUtc;
        var row = await db.Set<MaXacMinh>().Where(x => x.MaTaiKhoan == a.MaTaiKhoan && x.Kenh == kenh && !x.DaDung).OrderByDescending(x => x.TaoLuc).FirstOrDefaultAsync();
        Require(row != null && row.HetHan > now && row.DiaChi == dia, "Mã đã hết hạn hoặc chưa được gửi. Hãy bấm Gửi mã mới.", 422);
        var dung = CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(row!.MaBam), Encoding.ASCII.GetBytes(Bam(a.MaTaiKhoan, kenh, dia!, ma)));
        if (!dung)
        {
            row.SoLanSai++;
            if (row.SoLanSai >= SoLanSaiToiDa) row.DaDung = true;
            await db.SaveChangesAsync();
            Require(false, row.DaDung ? $"Bạn đã nhập sai {SoLanSaiToiDa} lần. Mã này bị hủy, hãy gửi mã mới." : $"Mã chưa đúng. Bạn còn {SoLanSaiToiDa - row.SoLanSai} lần thử.", 422);
        }
        row.DaDung = true;
        var moKhoa = a.ChuaXacMinhLienHe;
        if (kenh == "Email") a.EmailXacMinhLuc = now; else a.SoDienThoaiXacMinhLuc = now;
        await db.SaveChangesAsync();
        return moKhoa;
    }
}
