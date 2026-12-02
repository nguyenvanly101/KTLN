using System.Runtime.ExceptionServices;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.Integration;

/// <summary>
/// IT_PLN - Tich hop nhom Lap ke hoach chuyen di (Bottom-up): ghep U01 (PlanInput.Validate) va U11 vao
/// LapKeHoachService + CSDL LocalDB. Moi test goi Ham 1 roi Ham 2 theo bang ke hoach, sau do doc lai CSDL.
/// Moi ca tu tao mot tai khoan rieng (email ngau nhien) nen cac ca khong dam vao nhau.
/// Chay mot ca de xem tung buoc: dotnet test --filter "DisplayName~IT_PLN_001" --logger "console;verbosity=detailed"
/// </summary>
[Collection("TichHop")]
public class IT_KeHoach_Tests(TichHopFixture env, ITestOutputHelper log)
{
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

    private static async Task<BusinessException> BatLoi(string maCa, Func<Task> viec)
    {
        var loi = await Record.ExceptionAsync(viec);
        Assert.True(loi is BusinessException, $"[{maCa}] mong doi BusinessException, thuc te {(loi == null ? "khong co ngoai le" : loi.GetType().Name)}");
        return (BusinessException)loi!;
    }

    private DateOnly HomNay()
    {
        using var p = env.MoPhien();
        return p.Dich<IDongHo>().HomNay;
    }

    /// <summary>Dang ky mot khach du lich moi (dung DangKyAsync that) va tra ve ma tai khoan.</summary>
    private async Task<long> TaoTaiKhoan()
    {
        var email = $"it{Guid.NewGuid():N}@test.vn";
        using var p = env.MoPhien();
        await p.Dich<IDangKyService>().DangKyAsync(new RegisterInput
        {
            Email = email,
            Password = "Matkhau123",
            ConfirmPassword = "Matkhau123",
            Name = "Khach Kiem Thu",
            Role = "KHACH_DU_LICH",
        });
        var tk = await p.Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.Email == email);
        B($"[Chuan bi] tai khoan khach du lich Ma={tk.MaTaiKhoan}");
        return tk.MaTaiKhoan;
    }

    private PlanInput KeHoachMau(int ngayBatDauSau = 10, int soNgay = 3, string? ten = null) => new()
    {
        Name = ten ?? "Chuyen di Da Lat",
        Destination = "Da Lat",
        Start = HomNay().AddDays(ngayBatDauSau),
        End = HomNay().AddDays(ngayBatDauSau + soNgay - 1),
        Budget = 5_000_000,
    };

    private async Task<long> TaoKeHoach(long tk, PlanInput input)
    {
        using var p = env.MoPhien(tk);
        return await p.Dich<ILapKeHoachService>().CapNhatThongTinAsync(input);
    }

    private async Task<KeHoachChuyenDi> DocKeHoach(long maKeHoach)
    {
        using var p = env.MoPhien();
        return await p.Db.KeHoachChuyenDi.AsNoTracking().SingleAsync(x => x.MaKeHoach == maKeHoach);
    }

    private async Task<string> PhienBan(long maKeHoach) => NghiepVuService.Token((await DocKeHoach(maKeHoach)).RowVersion);

    private async Task ThemHoatDong(long tk, long maKeHoach, DateOnly ngay, string noiDung, TimeOnly? gio = null, decimal? chiPhi = null, long? maDichVu = null)
    {
        var phienBan = await PhienBan(maKeHoach);
        using var p = env.MoPhien(tk);
        await p.Dich<ILapKeHoachService>().ThemHoatDongAsync(new ActivityInput
        {
            PlanId = maKeHoach,
            Version = phienBan,
            Date = ngay,
            Time = gio,
            Content = noiDung,
            Cost = chiPhi,
            ServiceId = maDichVu,
        });
    }

    private async Task<List<HoatDongLichTrinh>> LayHoatDong(long tk, long maKeHoach)
    {
        using var p = env.MoPhien(tk);
        return await p.Dich<ILapKeHoachService>().LayHoatDong(maKeHoach);
    }

    private async Task<int> DemKeHoach(long tk)
    {
        using var p = env.MoPhien();
        return await p.Db.KeHoachChuyenDi.CountAsync(x => x.MaTaiKhoan == tk);
    }

    // ---------------------------------------------------------------- Tao / cap nhat ke hoach

    [Fact(DisplayName = "IT_PLN_001 Tạo kế hoạch hợp lệ rồi xem chi tiết → dữ liệu đúng, trạng thái Nháp")]
    public async Task TaoKeHoach_Xem()
    {
        log.WriteLine("Dữ liệu vào  : Tên Chuyen di Da Lat, điểm đến Da Lat, 3 ngày bắt đầu sau 10 ngày, ngân sách 5.000.000");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        B($"[Ham 1] CapNhatThongTinAsync(Ten={input.Name}, DiemDen={input.Destination}, {input.Start}..{input.End}, NganSach={input.Budget})");
        var id = await TaoKeHoach(tk, input);
        B($"[Ket qua] MaKeHoach={id}");

        using var p = env.MoPhien(tk);
        B($"[Ham 2] XemKeHoachAsync({id})");
        var kh = await p.Dich<ILapKeHoachService>().XemKeHoachAsync(id);
        B($"[Ket qua] KeHoach {{ Ten={kh.TenKeHoach}, NoiDen={kh.NoiDen}, {kh.NgayBatDau}..{kh.NgayKetThuc}, NganSach={kh.NganSachDuKien}, TrangThai={kh.TrangThai} }}");

        await KetLuan("dữ liệu đúng, trạng thái Nháp", async () =>
        {
        Assert.True(kh.TenKeHoach == input.Name, $"[IT_PLN_001] ten: mong doi '{input.Name}', thuc te '{kh.TenKeHoach}'");
        Assert.True(kh.NoiDen == input.Destination, $"[IT_PLN_001] diem den: mong doi '{input.Destination}', thuc te '{kh.NoiDen}'");
        Assert.True(kh.NgayBatDau == input.Start && kh.NgayKetThuc == input.End, "[IT_PLN_001] ngay bat dau/ket thuc khong khop");
        Assert.True(kh.NganSachDuKien == 5_000_000m, $"[IT_PLN_001] ngan sach: mong doi 5000000, thuc te {kh.NganSachDuKien}");
        Assert.True(kh.TrangThai == TrangThaiKeHoach.Nhap, $"[IT_PLN_001] trang thai: mong doi Nhap, thuc te {kh.TrangThai}");
        });
    }

    [Fact(DisplayName = "IT_PLN_002 Ngân sách để trống → nganSachDuKien = null")]
    public async Task TaoKeHoach_NganSachTrong()
    {
        log.WriteLine("Dữ liệu vào  : Budget = null");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau(); input.Budget = null;
        B("[Ham 1] CapNhatThongTinAsync(NganSach = null)");
        var id = await TaoKeHoach(tk, input);

        using var p = env.MoPhien(tk);
        B($"[Ham 2] XemKeHoachAsync({id})");
        var kh = await p.Dich<ILapKeHoachService>().XemKeHoachAsync(id);
        B($"[Ket qua] NganSachDuKien={(kh.NganSachDuKien?.ToString() ?? "null")}");
        await KetLuan("nganSachDuKien = null", async () =>
        {
        Assert.True(kh.NganSachDuKien == null, $"[IT_PLN_002] ngan sach: mong doi null, thuc te {kh.NganSachDuKien}");
        });
    }

    [Fact(DisplayName = "IT_PLN_003 Biên: ngân sách đúng 1 tỷ → lưu đúng 1.000.000.000")]
    public async Task TaoKeHoach_NganSach1Ty()
    {
        log.WriteLine("Dữ liệu vào  : Budget = 1.000.000.000");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau(); input.Budget = 1_000_000_000;
        B("[Ham 1] CapNhatThongTinAsync(NganSach = 1.000.000.000)");
        var id = await TaoKeHoach(tk, input);

        using var p = env.MoPhien(tk);
        B($"[Ham 2] XemKeHoachAsync({id})");
        var kh = await p.Dich<ILapKeHoachService>().XemKeHoachAsync(id);
        B($"[Ket qua] NganSachDuKien={kh.NganSachDuKien}");
        await KetLuan("lưu đúng 1.000.000.000", async () =>
        {
        Assert.True(kh.NganSachDuKien == 1_000_000_000m, $"[IT_PLN_003] ngan sach: mong doi 1000000000, thuc te {kh.NganSachDuKien}");
        });
    }

    [Fact(DisplayName = "IT_PLN_004 Ngân sách vượt 1 tỷ → lỗi 0201-01; không có kế hoạch mới")]
    public async Task TaoKeHoach_NganSachVuot()
    {
        log.WriteLine("Dữ liệu vào  : Budget = 1.000.000.001");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau(); input.Budget = 1_000_000_001;
        B("[Ham 1] CapNhatThongTinAsync(NganSach = 1.000.000.001)");
        var loi = await BatLoi("IT_PLN_004", () => TaoKeHoach(tk, input));
        B($"[Ket qua] BusinessException Code={loi.Code}, Message={loi.Message}");
        var soKeHoach = await DemKeHoach(tk);
        B($"[CSDL]  so ke hoach cua tai khoan = {soKeHoach}");
        await KetLuan("lỗi 0201-01; không có kế hoạch mới", async () =>
        {
        Assert.True(loi.Code == "0201-01", $"[IT_PLN_004] ma loi: mong doi 0201-01, thuc te {loi.Code}");
        Assert.True(soKeHoach == 0, $"[IT_PLN_004] khong duoc co ke hoach moi, thuc te {soKeHoach}");
        });
    }

    [Fact(DisplayName = "IT_PLN_005 Tên kế hoạch rỗng → lỗi 0201-01; không có kế hoạch mới")]
    public async Task TaoKeHoach_TenRong()
    {
        log.WriteLine("Dữ liệu vào  : Name rỗng");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau(ten: "");
        B("[Ham 1] CapNhatThongTinAsync(Ten = \"\")");
        var loi = await BatLoi("IT_PLN_005", () => TaoKeHoach(tk, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0201-01; không có kế hoạch mới", async () =>
        {
        Assert.True(loi.Code == "0201-01", $"[IT_PLN_005] ma loi: mong doi 0201-01, thuc te {loi.Code}");
        Assert.True(await DemKeHoach(tk) == 0, "[IT_PLN_005] khong duoc co ke hoach moi");
        });
    }

    [Fact(DisplayName = "IT_PLN_006 Biên: tên đúng 150 ký tự → lưu đủ 150 ký tự")]
    public async Task TaoKeHoach_Ten150()
    {
        log.WriteLine("Dữ liệu vào  : Name 150 ký tự");
        var tk = await TaoTaiKhoan();
        var ten = new string('x', 150);
        B("[Ham 1] CapNhatThongTinAsync(Ten = 150 ky tu)");
        var id = await TaoKeHoach(tk, KeHoachMau(ten: ten));

        using var p = env.MoPhien(tk);
        B($"[Ham 2] XemKeHoachAsync({id})");
        var kh = await p.Dich<ILapKeHoachService>().XemKeHoachAsync(id);
        B($"[Ket qua] do dai ten luu = {kh.TenKeHoach.Length}");
        await KetLuan("lưu đủ 150 ký tự", async () =>
        {
        Assert.True(kh.TenKeHoach.Length == 150, $"[IT_PLN_006] do dai ten: mong doi 150, thuc te {kh.TenKeHoach.Length}");
        });
    }

    [Fact(DisplayName = "IT_PLN_007 Tên 151 ký tự → lỗi 0201-01; không có kế hoạch mới")]
    public async Task TaoKeHoach_Ten151()
    {
        log.WriteLine("Dữ liệu vào  : Name 151 ký tự");
        var tk = await TaoTaiKhoan();
        B("[Ham 1] CapNhatThongTinAsync(Ten = 151 ky tu)");
        var loi = await BatLoi("IT_PLN_007", () => TaoKeHoach(tk, KeHoachMau(ten: new string('x', 151))));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0201-01; không có kế hoạch mới", async () =>
        {
        Assert.True(loi.Code == "0201-01", $"[IT_PLN_007] ma loi: mong doi 0201-01, thuc te {loi.Code}");
        Assert.True(await DemKeHoach(tk) == 0, "[IT_PLN_007] khong duoc co ke hoach moi");
        });
    }

    [Fact(DisplayName = "IT_PLN_008 Ngày kết thúc trước ngày bắt đầu → lỗi 0201-01; không có kế hoạch mới")]
    public async Task TaoKeHoach_NgayKetThucTruoc()
    {
        log.WriteLine("Dữ liệu vào  : End = Start − 1 ngày");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau(); input.End = input.Start.AddDays(-1);
        B($"[Ham 1] CapNhatThongTinAsync(Start={input.Start}, End={input.End})");
        var loi = await BatLoi("IT_PLN_008", () => TaoKeHoach(tk, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0201-01; không có kế hoạch mới", async () =>
        {
        Assert.True(loi.Code == "0201-01", $"[IT_PLN_008] ma loi: mong doi 0201-01, thuc te {loi.Code}");
        Assert.True(await DemKeHoach(tk) == 0, "[IT_PLN_008] khong duoc co ke hoach moi");
        });
    }

    [Fact(DisplayName = "IT_PLN_009 Tạo kế hoạch rồi xem danh sách → danh sách có đúng 1 kế hoạch vừa tạo")]
    public async Task TaoKeHoach_DanhSach()
    {
        log.WriteLine("Dữ liệu vào  : Một kế hoạch hợp lệ");
        var tk = await TaoTaiKhoan();
        B("[Ham 1] CapNhatThongTinAsync(ke hoach hop le)");
        var id = await TaoKeHoach(tk, KeHoachMau());

        using var p = env.MoPhien(tk);
        B("[Ham 2] DanhSachAsync()");
        var ds = await p.Dich<ILapKeHoachService>().DanhSachAsync();
        B($"[Ket qua] danh sach co {ds.Count} ke hoach: Ma = {string.Join(", ", ds.Select(x => x.MaKeHoach))}");
        await KetLuan("danh sách có đúng 1 kế hoạch vừa tạo", async () =>
        {
        Assert.True(ds.Count == 1 && ds[0].MaKeHoach == id, $"[IT_PLN_009] danh sach: mong doi dung 1 ke hoach Ma={id}, thuc te {ds.Count} ke hoach");
        });
    }

    [Fact(DisplayName = "IT_PLN_010 Sửa bằng phiên bản cũ → lần 2 lỗi 0201-05; CSDL giữ tên của lần 1")]
    public async Task SuaKeHoach_PhienBanCu()
    {
        log.WriteLine("Dữ liệu vào  : Sửa lần 1 đúng Version; sửa lần 2 vẫn dùng Version cũ");
        var tk = await TaoTaiKhoan();
        var id = await TaoKeHoach(tk, KeHoachMau());
        var cu = await PhienBan(id);

        var sua1 = KeHoachMau(ten: "Ten sua lan 1"); sua1.Id = id; sua1.Version = cu;
        B("[Ham 1] CapNhatThongTinAsync(sua lan 1, Version hien tai)");
        await TaoKeHoach(tk, sua1);
        B("[Ket qua] lan 1 thanh cong, phien ban doi");

        var sua2 = KeHoachMau(ten: "Ten sua lan 2"); sua2.Id = id; sua2.Version = cu;
        B("[Ham 2] CapNhatThongTinAsync(sua lan 2, van dung Version CU)");
        var loi = await BatLoi("IT_PLN_010", () => TaoKeHoach(tk, sua2));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        var kh = await DocKeHoach(id);
        B($"[CSDL]  TenKeHoach={kh.TenKeHoach}");
        await KetLuan("lần 2 lỗi 0201-05; CSDL giữ tên của lần 1", async () =>
        {
        Assert.True(loi.Code == "0201-05", $"[IT_PLN_010] ma loi: mong doi 0201-05, thuc te {loi.Code}");
        Assert.True(kh.TenKeHoach == "Ten sua lan 1", $"[IT_PLN_010] ten trong CSDL phai giu ban lan 1, thuc te '{kh.TenKeHoach}'");
        });
    }

    [Fact(DisplayName = "IT_PLN_011 Rút ngắn ngày khi đã có hoạt động ngoài khoảng → lỗi 0201-07; ngày kết thúc không đổi")]
    public async Task SuaKeHoach_RutNganNgay()
    {
        log.WriteLine("Dữ liệu vào  : Có hoạt động ở ngày cuối; sửa End lùi 1 ngày");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        B($"[Chuan bi] them hoat dong vao ngay cuoi {input.End}");
        await ThemHoatDong(tk, id, input.End, "Hoat dong ngay cuoi");

        var sua = KeHoachMau(); sua.Id = id; sua.Version = await PhienBan(id); sua.End = input.End.AddDays(-1);
        B($"[Ham 2] CapNhatThongTinAsync(End doi tu {input.End} xuong {sua.End})");
        var loi = await BatLoi("IT_PLN_011", () => TaoKeHoach(tk, sua));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        var kh = await DocKeHoach(id);
        B($"[CSDL]  NgayKetThuc={kh.NgayKetThuc}");
        await KetLuan("lỗi 0201-07; ngày kết thúc không đổi", async () =>
        {
        Assert.True(loi.Code == "0201-07", $"[IT_PLN_011] ma loi: mong doi 0201-07, thuc te {loi.Code}");
        Assert.True(kh.NgayKetThuc == input.End, $"[IT_PLN_011] ngay ket thuc phai giu {input.End}, thuc te {kh.NgayKetThuc}");
        });
    }

    // ---------------------------------------------------------------- Hoat dong

    [Fact(DisplayName = "IT_PLN_012 Thêm hoạt động hợp lệ rồi xem danh sách → danh sách có 1 hoạt động đúng ngày, giờ, nội dung, chi phí")]
    public async Task ThemHoatDong_Lay()
    {
        log.WriteLine("Dữ liệu vào  : Ngày đầu kế hoạch, 08:00, An sang, chi phí 50.000");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        B($"[Ham 1] ThemHoatDongAsync(Ngay={input.Start}, Gio=08:00, NoiDung=An sang, ChiPhi=50000)");
        await ThemHoatDong(tk, id, input.Start, "An sang", new TimeOnly(8, 0), 50_000);

        B($"[Ham 2] LayHoatDong({id})");
        var ds = await LayHoatDong(tk, id);
        B($"[Ket qua] {ds.Count} hoat dong: {string.Join("; ", ds.Select(x => $"{x.Ngay} {x.Gio} {x.NoiDung} {x.ChiPhiDuKien}"))}");
        await KetLuan("danh sách có 1 hoạt động đúng ngày, giờ, nội dung, chi phí", async () =>
        {
        Assert.True(ds.Count == 1, $"[IT_PLN_012] so hoat dong: mong doi 1, thuc te {ds.Count}");
        Assert.True(ds[0].Ngay == input.Start && ds[0].Gio == new TimeOnly(8, 0) && ds[0].NoiDung == "An sang" && ds[0].ChiPhiDuKien == 50_000m, "[IT_PLN_012] ngay, gio, noi dung hoac chi phi khong khop");
        });
    }

    [Fact(DisplayName = "IT_PLN_013 Ngày hoạt động trước ngày bắt đầu → lỗi 0201-03; không có hoạt động mới")]
    public async Task ThemHoatDong_TruocNgayBatDau()
    {
        log.WriteLine("Dữ liệu vào  : Ngày = Start − 1");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        B($"[Ham 1] ThemHoatDongAsync(Ngay={input.Start.AddDays(-1)}, ke hoach bat dau {input.Start})");
        var loi = await BatLoi("IT_PLN_013", () => ThemHoatDong(tk, id, input.Start.AddDays(-1), "Qua som"));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0201-03; không có hoạt động mới", async () =>
        {
        Assert.True(loi.Code == "0201-03", $"[IT_PLN_013] ma loi: mong doi 0201-03, thuc te {loi.Code}");
        Assert.True((await LayHoatDong(tk, id)).Count == 0, "[IT_PLN_013] khong duoc co hoat dong moi");
        });
    }

    [Fact(DisplayName = "IT_PLN_014 Ngày hoạt động sau ngày kết thúc → lỗi 0201-03; không có hoạt động mới")]
    public async Task ThemHoatDong_SauNgayKetThuc()
    {
        log.WriteLine("Dữ liệu vào  : Ngày = End + 1");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        B($"[Ham 1] ThemHoatDongAsync(Ngay={input.End.AddDays(1)}, ke hoach ket thuc {input.End})");
        var loi = await BatLoi("IT_PLN_014", () => ThemHoatDong(tk, id, input.End.AddDays(1), "Qua muon"));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0201-03; không có hoạt động mới", async () =>
        {
        Assert.True(loi.Code == "0201-03", $"[IT_PLN_014] ma loi: mong doi 0201-03, thuc te {loi.Code}");
        Assert.True((await LayHoatDong(tk, id)).Count == 0, "[IT_PLN_014] khong duoc co hoat dong moi");
        });
    }

    [Fact(DisplayName = "IT_PLN_015 Nội dung hoạt động rỗng → lỗi 0201-01; không có hoạt động mới")]
    public async Task ThemHoatDong_NoiDungRong()
    {
        log.WriteLine("Dữ liệu vào  : Content rỗng");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        B("[Ham 1] ThemHoatDongAsync(NoiDung = \"\")");
        var loi = await BatLoi("IT_PLN_015", () => ThemHoatDong(tk, id, input.Start, ""));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0201-01; không có hoạt động mới", async () =>
        {
        Assert.True(loi.Code == "0201-01", $"[IT_PLN_015] ma loi: mong doi 0201-01, thuc te {loi.Code}");
        Assert.True((await LayHoatDong(tk, id)).Count == 0, "[IT_PLN_015] khong duoc co hoat dong moi");
        });
    }

    [Fact(DisplayName = "IT_PLN_016 Dịch vụ không tồn tại → lỗi 0201-04; không có hoạt động mới")]
    public async Task ThemHoatDong_DichVuKhongCo()
    {
        log.WriteLine("Dữ liệu vào  : ServiceId = 999999999");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        B("[Ham 1] ThemHoatDongAsync(ServiceId = 999999999)");
        var loi = await BatLoi("IT_PLN_016", () => ThemHoatDong(tk, id, input.Start, "Dung dich vu ma", maDichVu: 999_999_999));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0201-04; không có hoạt động mới", async () =>
        {
        Assert.True(loi.Code == "0201-04", $"[IT_PLN_016] ma loi: mong doi 0201-04, thuc te {loi.Code}");
        Assert.True((await LayHoatDong(tk, id)).Count == 0, "[IT_PLN_016] khong duoc co hoat dong moi");
        });
    }

    [Fact(DisplayName = "IT_PLN_017 Thứ tự tự tăng trong cùng một ngày → thuTu lần lượt 1 và 2")]
    public async Task ThemHoatDong_ThuTuTuTang()
    {
        log.WriteLine("Dữ liệu vào  : Hai hoạt động cùng ngày: An sang, Tham quan");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        B("[Ham 1] ThemHoatDongAsync lan 1: An sang; lan 2: Tham quan (cung ngay)");
        await ThemHoatDong(tk, id, input.Start, "An sang");
        await ThemHoatDong(tk, id, input.Start, "Tham quan");

        B($"[Ham 2] LayHoatDong({id})");
        var ds = await LayHoatDong(tk, id);
        B($"[Ket qua] {string.Join("; ", ds.Select(x => $"ThuTu={x.ThuTu} {x.NoiDung}"))}");
        await KetLuan("thuTu lần lượt 1 và 2", async () =>
        {
        Assert.True(ds.Count == 2, $"[IT_PLN_017] so hoat dong: mong doi 2, thuc te {ds.Count}");
        Assert.True(ds[0].ThuTu == 1 && ds[1].ThuTu == 2, $"[IT_PLN_017] thu tu: mong doi 1 va 2, thuc te {ds[0].ThuTu} va {ds[1].ThuTu}");
        });
    }

    [Fact(DisplayName = "IT_PLN_018 Đổi thứ tự hai hoạt động → thứ tự thành Tham quan, An sang; ThuTu đánh lại 1, 2")]
    public async Task SapXepHoatDong_DoiThuTu()
    {
        log.WriteLine("Dữ liệu vào  : Hai hoạt động cùng ngày; Decision = Xuong cho hoạt động đầu");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        B("[Ham 1] ThemHoatDongAsync x2: An sang, Tham quan (cung ngay)");
        await ThemHoatDong(tk, id, input.Start, "An sang");
        await ThemHoatDong(tk, id, input.Start, "Tham quan");
        var truoc = await LayHoatDong(tk, id);

        B($"[Ham 2] SapXepHoatDongAsync(Id={truoc[0].MaHoatDong}, huong Xuong)");
        var phienBan = await PhienBan(id);   // doc phien ban TRUOC khi mo phien dang nhap (MoPhien moi se ghi de nguoi dung hien tai)
        using (var p = env.MoPhien(tk))
            await p.Dich<ILapKeHoachService>().SapXepHoatDongAsync(new CommandInput { Id = truoc[0].MaHoatDong, Version = phienBan, Decision = "Xuong" });
        var sau = await LayHoatDong(tk, id);
        B($"[Ket qua] truoc: {string.Join(", ", truoc.Select(x => x.NoiDung))} -> sau: {string.Join(", ", sau.Select(x => x.NoiDung))}");
        await KetLuan("thứ tự thành Tham quan, An sang; ThuTu đánh lại 1, 2", async () =>
        {
        Assert.True(sau[0].NoiDung == "Tham quan" && sau[1].NoiDung == "An sang", $"[IT_PLN_018] thu tu sau khi doi: mong doi Tham quan, An sang; thuc te {sau[0].NoiDung}, {sau[1].NoiDung}");
        Assert.True(sau[0].ThuTu == 1 && sau[1].ThuTu == 2, "[IT_PLN_018] thu tu phai danh lai 1, 2");
        });
    }

    [Fact(DisplayName = "IT_PLN_019 Xóa hoạt động rồi xem lại → danh sách còn 0 hoạt động")]
    public async Task XoaHoatDong_Lay()
    {
        log.WriteLine("Dữ liệu vào  : Một hoạt động, đúng Version");
        var tk = await TaoTaiKhoan();
        var input = KeHoachMau();
        var id = await TaoKeHoach(tk, input);
        await ThemHoatDong(tk, id, input.Start, "Hoat dong se xoa");
        var truoc = await LayHoatDong(tk, id);
        B($"[Chuan bi] co {truoc.Count} hoat dong, Ma={truoc[0].MaHoatDong}");

        B($"[Ham 1] XoaHoatDongAsync(Id={truoc[0].MaHoatDong})");
        var phienBan = await PhienBan(id);
        using (var p = env.MoPhien(tk))
            await p.Dich<ILapKeHoachService>().XoaHoatDongAsync(new CommandInput { Id = truoc[0].MaHoatDong, Version = phienBan });

        B($"[Ham 2] LayHoatDong({id})");
        var sau = await LayHoatDong(tk, id);
        B($"[Ket qua] con {sau.Count} hoat dong");
        await KetLuan("danh sách còn 0 hoạt động", async () =>
        {
        Assert.True(sau.Count == 0, $"[IT_PLN_019] sau khi xoa: mong doi 0 hoat dong, thuc te {sau.Count}");
        });
    }

    [Fact(DisplayName = "IT_PLN_020 Xóa hoạt động không tồn tại → lỗi trạng thái 404")]
    public async Task XoaHoatDong_KhongTonTai()
    {
        log.WriteLine("Dữ liệu vào  : Id = 999999999");
        var tk = await TaoTaiKhoan();
        var id = await TaoKeHoach(tk, KeHoachMau());
        B("[Ham 1] XoaHoatDongAsync(Id = 999999999)");
        var phienBan = await PhienBan(id);
        var loi = await BatLoi("IT_PLN_020", async () =>
        {
            using var p = env.MoPhien(tk);
            await p.Dich<ILapKeHoachService>().XoaHoatDongAsync(new CommandInput { Id = 999_999_999, Version = phienBan });
        });
        B($"[Ket qua] BusinessException Status={loi.Status}, Message={loi.Message}");
        await KetLuan("lỗi trạng thái 404", async () =>
        {
        Assert.True(loi.Status == 404, $"[IT_PLN_020] trang thai: mong doi 404, thuc te {loi.Status}");
        });
    }
} 