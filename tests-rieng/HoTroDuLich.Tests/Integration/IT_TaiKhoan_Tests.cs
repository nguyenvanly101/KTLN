using System.Runtime.ExceptionServices;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.Integration;

/// <summary>
/// IT_ACC - Tich hop nhom Tai khoan (Bottom-up): ghep cac unit U02, U03, U04, U11 vao dich vu that + CSDL LocalDB.
/// Moi test goi Ham 1 roi Ham 2 (theo bang ke hoach), sau do doc lai CSDL de kiem chung.
/// Du lieu moi ca la ngau nhien (email, so dien thoai) nen cac ca khong dam vao nhau va khong can xoa CSDL.
/// </summary>
[Collection("TichHop")]
public class IT_TaiKhoan_Tests(TichHopFixture env, ITestOutputHelper log)
{
    // In tung buoc ra man hinh de demo: du lieu vao Ham 1, ket qua Ham 1, ket qua Ham 2, dong trong CSDL.
    // Chay mot ca de xem: dotnet test --filter "DisplayName~IT_ACC_003" --logger "console;verbosity=detailed"
    private readonly List<string> _ketQua = new();
    private readonly List<string> _csdl = new();

    // In từng bước ra màn hình; ghi nhớ dòng [Ket qua] và [CSDL] để tổng hợp thành "Thực tế" ở cuối ca.
    private void B(string buoc)
    {
        log.WriteLine(buoc);
        if (buoc.StartsWith("[Ket qua]")) _ketQua.Add(buoc["[Ket qua]".Length..].Trim());
        else if (buoc.StartsWith("[CSDL]")) _csdl.Add(buoc["[CSDL]".Length..].Trim());
    }

    /// <summary>Chạy các phép kiểm của ca, rồi in Mong đợi / Thực tế / So sánh; ca sai vẫn báo lỗi như thường.</summary>
    private async Task KetLuan(string mongDoi, Func<Task> kiem)
    {
        Exception? loi = null;
        try { await kiem(); } catch (Exception e) { loi = e; }
        var thucTe = string.Join(" | ", _ketQua.Count > 0 ? _ketQua : _csdl);
        if (loi != null) thucTe += (thucTe == "" ? "" : " | ") + "LỖI: " + loi.Message.Split('\n')[0].Trim();
        else if (thucTe == "") thucTe = "đạt các điều kiện kiểm tra";
        log.WriteLine("Mong đợi     : " + mongDoi);
        log.WriteLine("Thực tế      : " + thucTe);
        log.WriteLine("So sánh      : " + (loi == null ? "KHỚP" : "KHÁC"));
        if (loi != null) ExceptionDispatchInfo.Capture(loi).Throw();
    }
    private static string Dong(TaiKhoan t) =>
        $"TaiKhoan {{ Ma={t.MaTaiKhoan}, Email={t.Email}, SoDienThoai={t.SoDienThoai ?? "null"}, VaiTro={t.VaiTro}, TrangThai={t.TrangThai}, MatKhauBam={t.MatKhauBam[..Math.Min(14, t.MatKhauBam.Length)]}... }}";

    private const string MatKhau = "Matkhau123";

    private static string EmailMoi() => $"it{Guid.NewGuid():N}@test.vn";
    // 9 chu so bat dau bang 9, khong dau 0 dau; dung de ghep "+84" + so hoac "0" + so
    private static string SoMoi() => "9" + Random.Shared.NextInt64(10_000_000, 99_999_999);

    private static RegisterInput DangKy(string email, string? phone = null, string role = "KHACH_DU_LICH", string pass = MatKhau) => new()
    {
        Email = email,
        Password = pass,
        ConfirmPassword = pass,
        Name = "Nguyen Van An",
        Phone = phone,
        Role = role,
    };

    private static async Task<BusinessException> BatLoi(string maCa, Func<Task> viec)
    {
        var loi = await Record.ExceptionAsync(viec);
        Assert.True(loi is BusinessException, $"[{maCa}] mong doi BusinessException, thuc te {(loi == null ? "khong co ngoai le" : loi.GetType().Name)}");
        return (BusinessException)loi!;
    }

    private async Task<TaiKhoan> DangKyThanhCong(string email, string? phone = null, string role = "KHACH_DU_LICH")
    {
        using var p = env.MoPhien();
        B($"[Ham 1] DangKyAsync(Email={email}, SDT={phone ?? "null"}, VaiTro={role}, MatKhau=****)");
        await p.Dich<IDangKyService>().DangKyAsync(DangKy(email, phone, role));
        var tk = await p.Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.Email == email.ToLowerInvariant());
        B("[CSDL]  " + Dong(tk));
        return tk;
    }

    [Fact(DisplayName = "IT_ACC_001 Đăng ký rồi xem hồ sơ → tên hiển thị đúng, chia sẻ Riêng tư; mật khẩu trong CSDL đã băm")]
    public async Task DangKy_LayHoSo()
    {
        log.WriteLine("Dữ liệu vào  : Email ngẫu nhiên, mật khẩu Matkhau123, tên Nguyen Van An");
        var email = EmailMoi();
        var tk = await DangKyThanhCong(email);

        using var p = env.MoPhien();
        B($"[Ham 2] LayHoSo(maTaiKhoan={tk.MaTaiKhoan})");
        var hoSo = await p.Dich<IDangKyService>().LayHoSo(tk.MaTaiKhoan);
        B($"[Ket qua] HoSoNguoiDung {{ TenHienThi={hoSo.TenHienThi}, ThongTinChiaSe={hoSo.ThongTinChiaSe} }}");

        await KetLuan("tên hiển thị đúng, chia sẻ Riêng tư; mật khẩu trong CSDL đã băm", async () =>
        {
        Assert.True(hoSo.TenHienThi == "Nguyen Van An", $"[IT_ACC_001] ten hien thi: mong doi 'Nguyen Van An', thuc te '{hoSo.TenHienThi}'");
        Assert.True(hoSo.ThongTinChiaSe == ThongTinChiaSe.RiengTu, $"[IT_ACC_001] che do chia se: mong doi RiengTu, thuc te {hoSo.ThongTinChiaSe}");
        Assert.True(tk.MatKhauBam != MatKhau && !string.IsNullOrEmpty(tk.MatKhauBam), "[IT_ACC_001] mat khau phai duoc bam, khong luu dang ro");
        });
    }

    [Fact(DisplayName = "IT_ACC_002 Đăng ký rồi đăng nhập bằng email viết hoa → đăng nhập thành công, đúng mã tài khoản")]
    public async Task DangKy_DangNhap_Email()
    {
        log.WriteLine("Dữ liệu vào  : Email viết hoa, mật khẩu đúng");
        var email = EmailMoi();
        var tk = await DangKyThanhCong(email);

        using var p = env.MoPhien();
        B($"[Ham 2] DangNhapAsync(Email={email.ToUpperInvariant()}, MatKhau=****)");
        var dn = await p.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = email.ToUpperInvariant(), Password = MatKhau });
        B($"[Ket qua] dang nhap thanh cong, MaTaiKhoan={dn.MaTaiKhoan}");

        await KetLuan("đăng nhập thành công, đúng mã tài khoản", async () =>
        {
        Assert.True(dn.MaTaiKhoan == tk.MaTaiKhoan, $"[IT_ACC_002] ma tai khoan: mong doi {tk.MaTaiKhoan}, thuc te {dn.MaTaiKhoan}");
        });
    }

    [Fact(DisplayName = "IT_ACC_003 Đăng ký SĐT +84 rồi đăng nhập bằng SĐT 0… → SĐT lưu trong CSDL dạng 0…; đăng nhập thành công, đúng mã tài khoản")]
    public async Task DangKy_DangNhap_SoDienThoai()
    {
        log.WriteLine("Dữ liệu vào  : SĐT +84 + 9 số; đăng nhập bằng 0 + 9 số, mật khẩu đúng");
        var so = SoMoi();
        var tk = await DangKyThanhCong(EmailMoi(), "+84" + so);

        await KetLuan("SĐT lưu trong CSDL dạng 0…; đăng nhập thành công, đúng mã tài khoản", async () =>
        {
        Assert.True(tk.SoDienThoai == "0" + so, $"[IT_ACC_003] SDT luu trong CSDL: mong doi '0{so}', thuc te '{tk.SoDienThoai}'");

        using var p = env.MoPhien();
        B($"[Ham 2] DangNhapAsync(Email=0{so}, MatKhau=****)");
        var dn = await p.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = "0" + so, Password = MatKhau });
        B($"[Ket qua] dang nhap thanh cong, MaTaiKhoan={dn.MaTaiKhoan}");
        Assert.True(dn.MaTaiKhoan == tk.MaTaiKhoan, $"[IT_ACC_003] dang nhap bang SDT: mong doi tai khoan {tk.MaTaiKhoan}, thuc te {dn.MaTaiKhoan}");
        });
    }

    [Fact(DisplayName = "IT_ACC_004 Đăng ký lần hai trùng email → lỗi 1001-04; CSDL chỉ có một tài khoản")]
    public async Task DangKy_TrungEmail()
    {
        log.WriteLine("Dữ liệu vào  : Cùng email, viết hoa lần hai");
        var email = EmailMoi();
        await DangKyThanhCong(email);

        using var p = env.MoPhien();
        B($"[Ham 2] DangKyAsync(Email={email.ToUpperInvariant()}) - email da ton tai");
        var loi = await BatLoi("IT_ACC_004", () => p.Dich<IDangKyService>().DangKyAsync(DangKy(email.ToUpperInvariant())));
        B($"[Ket qua] BusinessException Code={loi.Code}, Status={loi.Status}, Message={loi.Message}");

        await KetLuan("lỗi 1001-04; CSDL chỉ có một tài khoản", async () =>
        {
        Assert.True(loi.Code == "1001-04", $"[IT_ACC_004] ma loi: mong doi 1001-04, thuc te {loi.Code}");
        using var kiemTra = env.MoPhien();
        var dem = await kiemTra.Db.TaiKhoan.CountAsync(x => x.Email == email.ToLowerInvariant());
        B($"[CSDL]  so dong TaiKhoan co email nay = {dem}");
        Assert.True(dem == 1, $"[IT_ACC_004] so tai khoan trong CSDL: mong doi 1, thuc te {dem}");
        });
    }

    [Fact(DisplayName = "IT_ACC_005 Đăng ký nhà cung cấp rồi đăng nhập → có dòng NhaCungCapDichVu (ChoXacMinh) và HoSoXacMinhNhaCungCap; đăng nhập thành công")]
    public async Task DangKy_NhaCungCap()
    {
        log.WriteLine("Dữ liệu vào  : Vai trò NHA_CUNG_CAP, SĐT hợp lệ, đơn vị Homestay Kiem Thu");
        var so = SoMoi();
        var email = EmailMoi();
        using (var p = env.MoPhien())
        {
            var i = DangKy(email, "0" + so, "NHA_CUNG_CAP");
            i.Organization = "Homestay Kiem Thu";
            B($"[Ham 1] DangKyAsync(Email={email}, SDT=0{so}, VaiTro=NHA_CUNG_CAP, DonVi=Homestay Kiem Thu)");
            await p.Dich<IDangKyService>().DangKyAsync(i);
        }

        using var kiemTra = env.MoPhien();
        var tk = await kiemTra.Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.Email == email.ToLowerInvariant());
        var ncc = await kiemTra.Db.NhaCungCapDichVu.AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == tk.MaTaiKhoan);
        B("[CSDL]  " + Dong(tk));
        B($"[CSDL]  NhaCungCapDichVu {{ Ma={ncc?.MaNhaCungCap}, TenDonVi={ncc?.TenDonVi}, TrangThaiXacMinh={ncc?.TrangThaiXacMinh} }}");
        await KetLuan("có dòng NhaCungCapDichVu (ChoXacMinh) và HoSoXacMinhNhaCungCap; đăng nhập thành công", async () =>
        {
        Assert.True(ncc != null, "[IT_ACC_005] phai co dong NhaCungCapDichVu cua tai khoan vua dang ky");
        Assert.True(ncc!.TenDonVi == "Homestay Kiem Thu", $"[IT_ACC_005] ten don vi: mong doi 'Homestay Kiem Thu', thuc te '{ncc.TenDonVi}'");
        Assert.True(ncc.TrangThaiXacMinh == TrangThaiXacMinh.ChoXacMinh, $"[IT_ACC_005] trang thai xac minh: mong doi ChoXacMinh, thuc te {ncc.TrangThaiXacMinh}");
        var coHoSo = await kiemTra.Db.HoSoXacMinhNhaCungCap.AnyAsync(x => x.MaNhaCungCap == ncc.MaNhaCungCap);
        B($"[CSDL]  HoSoXacMinhNhaCungCap cua nha cung cap nay: {(coHoSo ? "co" : "khong co")}");
        Assert.True(coHoSo, "[IT_ACC_005] phai co dong HoSoXacMinhNhaCungCap");

        using var p2 = env.MoPhien();
        B($"[Ham 2] DangNhapAsync(Email={email}, MatKhau=****)");
        var dn = await p2.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = email, Password = MatKhau });
        B($"[Ket qua] dang nhap thanh cong, MaTaiKhoan={dn.MaTaiKhoan}");
        Assert.True(dn.MaTaiKhoan == tk.MaTaiKhoan, "[IT_ACC_005] dang nhap duoc bang tai khoan nha cung cap");
        });
    }

    [Fact(DisplayName = "IT_ACC_006 Đổi mật khẩu hợp lệ rồi đăng nhập lại → đăng nhập bằng mật khẩu mới thành công; bằng mật khẩu cũ lỗi 1101-02")]
    public async Task DoiMatKhau_HopLe()
    {
        log.WriteLine("Dữ liệu vào  : Mật khẩu cũ Matkhau123, mới Moi456789");
        var email = EmailMoi();
        var tk = await DangKyThanhCong(email);

        B($"[Ham 2] DoiMatKhauAsync(MatKhauCu=****, MatKhauMoi=****) voi tai khoan {tk.MaTaiKhoan}");
        using (var p = env.MoPhien(tk.MaTaiKhoan))
            await p.Dich<IDangNhapService>().DoiMatKhauAsync(new PasswordChangeInput { OldPassword = MatKhau, NewPassword = "Moi456789", ConfirmPassword = "Moi456789" });

        using var p2 = env.MoPhien();
        var dn = await p2.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = email, Password = "Moi456789" });
        B($"[Ket qua] dang nhap bang mat khau MOI: thanh cong, MaTaiKhoan={dn.MaTaiKhoan}");
        await KetLuan("đăng nhập bằng mật khẩu mới thành công; bằng mật khẩu cũ lỗi 1101-02", async () =>
        {
        Assert.True(dn.MaTaiKhoan == tk.MaTaiKhoan, "[IT_ACC_006] dang nhap bang mat khau moi phai thanh cong");

        var loi = await BatLoi("IT_ACC_006", () => p2.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = email, Password = MatKhau }));
        B($"[Ket qua] dang nhap bang mat khau CU: bi tu choi, Code={loi.Code}");
        Assert.True(loi.Code == "1101-02", $"[IT_ACC_006] dang nhap bang mat khau cu: mong doi loi 1101-02, thuc te {loi.Code}");
        });
    }

    [Fact(DisplayName = "IT_ACC_007 Mật khẩu mới trùng mật khẩu cũ → lỗi 1001-03; mật khẩu cũ vẫn đăng nhập được")]
    public async Task DoiMatKhau_TrungMatKhauCu()
    {
        log.WriteLine("Dữ liệu vào  : Mật khẩu mới = mật khẩu cũ");
        var email = EmailMoi();
        var tk = await DangKyThanhCong(email);

        using var p = env.MoPhien(tk.MaTaiKhoan);
        B("[Ham 1] DoiMatKhauAsync(MatKhauCu=****, MatKhauMoi=**** giong mat khau cu)");
        var loi = await BatLoi("IT_ACC_007", () => p.Dich<IDangNhapService>().DoiMatKhauAsync(new PasswordChangeInput { OldPassword = MatKhau, NewPassword = MatKhau, ConfirmPassword = MatKhau }));
        B($"[Ket qua] BusinessException Code={loi.Code}, Message={loi.Message}");
        await KetLuan("lỗi 1001-03; mật khẩu cũ vẫn đăng nhập được", async () =>
        {
        Assert.True(loi.Code == "1001-03", $"[IT_ACC_007] ma loi: mong doi 1001-03, thuc te {loi.Code}");

        using var p2 = env.MoPhien();
        var dn = await p2.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = email, Password = MatKhau });
        B("[Ham 2] DangNhapAsync bang mat khau CU -> van thanh cong");
        Assert.True(dn.MaTaiKhoan == tk.MaTaiKhoan, "[IT_ACC_007] mat khau cu van dung duoc");
        });
    }

    [Fact(DisplayName = "IT_ACC_008 Đăng nhập sai mật khẩu → lỗi 1101-02")]
    public async Task DangNhap_SaiMatKhau()
    {
        log.WriteLine("Dữ liệu vào  : Mật khẩu SaiMatKhau1");
        var email = EmailMoi();
        await DangKyThanhCong(email);

        using var p = env.MoPhien();
        B($"[Ham 2] DangNhapAsync(Email={email}, MatKhau=SaiMatKhau1)");
        var loi = await BatLoi("IT_ACC_008", () => p.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = email, Password = "SaiMatKhau1" }));
        B($"[Ket qua] BusinessException Code={loi.Code}, Message={loi.Message}");
        await KetLuan("lỗi 1101-02", async () =>
        {
        Assert.True(loi.Code == "1101-02", $"[IT_ACC_008] ma loi: mong doi 1101-02, thuc te {loi.Code}");
        });
    }

    [Fact(DisplayName = "IT_ACC_009 Đăng nhập tài khoản không tồn tại → lỗi 1101-02 (không lộ tài khoản có tồn tại)")]
    public async Task DangNhap_KhongTonTai()
    {
        log.WriteLine("Dữ liệu vào  : Email chưa đăng ký");
        using var p = env.MoPhien();
        B("[Ham 1] DangNhapAsync(tai khoan chua dang ky)");
        var loi = await BatLoi("IT_ACC_009", () => p.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = EmailMoi(), Password = MatKhau }));
        B($"[Ket qua] BusinessException Code={loi.Code} (cung ma voi sai mat khau, khong lo tai khoan co ton tai)");
        await KetLuan("lỗi 1101-02 (không lộ tài khoản có tồn tại)", async () =>
        {
        Assert.True(loi.Code == "1101-02", $"[IT_ACC_009] ma loi: mong doi 1101-02 (khong lo tai khoan co ton tai hay khong), thuc te {loi.Code}");
        });
    }

    [Fact(DisplayName = "IT_ACC_010 Sai 5 lần thì khóa, kể cả khi nhập đúng → 5 lần đầu lỗi 1101-02; lần 6 lỗi trạng thái 429")]
    public async Task DangNhap_KhoaSau5LanSai()
    {
        log.WriteLine("Dữ liệu vào  : 5 lần sai, lần 6 nhập đúng mật khẩu");
        var email = EmailMoi();
        await DangKyThanhCong(email);

        for (var n = 1; n <= 5; n++)
        {
            using var p = env.MoPhien();
            var loi = await BatLoi("IT_ACC_010", () => p.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = email, Password = "Sai" + n + "abcdef" }));
            B($"[Ham 2] lan dang nhap sai thu {n}: Code={loi.Code}");
            Assert.True(loi.Code == "1101-02", $"[IT_ACC_010] lan sai thu {n}: mong doi 1101-02, thuc te {loi.Code}");
        }

        using var p2 = env.MoPhien();
        var khoa = await BatLoi("IT_ACC_010", () => p2.Dich<IDangNhapService>().DangNhapAsync(new LoginInput { Email = email, Password = MatKhau }));
        B($"[Ket qua] lan thu 6 (nhap DUNG mat khau): Status={khoa.Status}, Message={khoa.Message}");
        await KetLuan("5 lần đầu lỗi 1101-02; lần 6 lỗi trạng thái 429", async () =>
        {
        Assert.True(khoa.Status == 429, $"[IT_ACC_010] lan thu 6 (dung mat khau): mong doi trang thai 429 (bi khoa), thuc te {khoa.Status}");
        });
    }

    [Fact(DisplayName = "IT_ACC_011 Mật khẩu không có chữ số → lỗi 1001-02; CSDL không có tài khoản")]
    public async Task DangKy_MatKhauYeu()
    {
        log.WriteLine("Dữ liệu vào  : Mật khẩu Matkhauyeu");
        var email = EmailMoi();
        using var p = env.MoPhien();
        B($"[Ham 1] DangKyAsync(Email={email}, MatKhau=Matkhauyeu - khong co chu so)");
        var loi = await BatLoi("IT_ACC_011", () => p.Dich<IDangKyService>().DangKyAsync(DangKy(email, pass: "Matkhauyeu")));
        await KetLuan("lỗi 1001-02; CSDL không có tài khoản", async () =>
        {
        Assert.True(loi.Code == "1001-02", $"[IT_ACC_011] ma loi: mong doi 1001-02 (U02 bao loi qua Validate), thuc te {loi.Code}");
        var dem = await p.Db.TaiKhoan.CountAsync(x => x.Email == email.ToLowerInvariant());
        B($"[Ket qua] Code={loi.Code}; [CSDL] so dong TaiKhoan voi email nay = {dem}");
        Assert.True(dem == 0, $"[IT_ACC_011] CSDL khong duoc co tai khoan: mong doi 0, thuc te {dem}");
        });
    }

    [Fact(DisplayName = "IT_ACC_012 Vai trò không hợp lệ → lỗi 1001-01")]
    public async Task DangKy_VaiTroSai()
    {
        log.WriteLine("Dữ liệu vào  : Vai trò QUAN_TRI_VIEN");
        var email = EmailMoi();
        using var p = env.MoPhien();
        B("[Ham 1] DangKyAsync(VaiTro=QUAN_TRI_VIEN) - khong duoc tu dang ky quan tri");
        var loi = await BatLoi("IT_ACC_012", () => p.Dich<IDangKyService>().DangKyAsync(DangKy(email, role: "QUAN_TRI_VIEN")));
        B($"[Ket qua] BusinessException Code={loi.Code}, Message={loi.Message}");
        await KetLuan("lỗi 1001-01", async () =>
        {
        Assert.True(loi.Code == "1001-01", $"[IT_ACC_012] ma loi: mong doi 1001-01, thuc te {loi.Code}");
        });
    }

    [Fact(DisplayName = "IT_ACC_013 Cập nhật hồ sơ rồi xem lại → hồ sơ đúng tên và giới thiệu; SĐT lưu dạng 0…")]
    public async Task CapNhatHoSo_XemLai()
    {
        log.WriteLine("Dữ liệu vào  : Tên Tran Thi Binh, SĐT +84 + 9 số, giới thiệu Thich di bien");
        var so = SoMoi();
        var tk = await DangKyThanhCong(EmailMoi());

        using (var p = env.MoPhien(tk.MaTaiKhoan))
        {
            var dich = p.Dich<IHoSoNguoiDungService>();
            var form = await dich.MoBieuMauAsync();
            form.Name = "Tran Thi Binh";
            form.Phone = "+84 " + so;
            form.Bio = "Thich di bien";
            B($"[Ham 1] LuuThayDoiAsync(Ten=Tran Thi Binh, SDT=+84 {so}, GioiThieu=Thich di bien)");
            await dich.LuuThayDoiAsync(form);
        }

        using var p2 = env.MoPhien(tk.MaTaiKhoan);
        var hoSo = await p2.Dich<IHoSoNguoiDungService>().XemHoSoAsync();
        var taiKhoan = await p2.Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.MaTaiKhoan == tk.MaTaiKhoan);
        B($"[Ham 2] XemHoSoAsync() -> TenHienThi={hoSo.TenHienThi}, GioiThieu={hoSo.GioiThieu}");
        B("[CSDL]  " + Dong(taiKhoan));
        await KetLuan("hồ sơ đúng tên và giới thiệu; SĐT lưu dạng 0…", async () =>
        {
        Assert.True(hoSo.TenHienThi == "Tran Thi Binh", $"[IT_ACC_013] ten: mong doi 'Tran Thi Binh', thuc te '{hoSo.TenHienThi}'");
        Assert.True(hoSo.GioiThieu == "Thich di bien", $"[IT_ACC_013] gioi thieu: mong doi 'Thich di bien', thuc te '{hoSo.GioiThieu}'");
        Assert.True(taiKhoan.SoDienThoai == "0" + so, $"[IT_ACC_013] SDT da chuan hoa: mong doi '0{so}', thuc te '{taiKhoan.SoDienThoai}'");
        });
    }
}