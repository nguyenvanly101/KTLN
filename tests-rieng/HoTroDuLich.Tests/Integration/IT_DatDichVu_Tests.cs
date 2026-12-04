using System.Runtime.ExceptionServices;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace HoTroDuLich.Tests.Integration;

/// <summary>
/// IT_DV - Tich hop nhom Dat dich vu (Bottom-up): DatDichVuService + CSDL LocalDB.
/// Moi ca tu dung du lieu nen rieng: 1 khach du lich, 1 nha cung cap da xac minh dang hoat dong, 1 dich vu da duyet dang tiep nhan
/// (tao truc tiep bang AppDbContext, dang ky tai khoan bang DangKyAsync that).
/// Luu y: MoPhien moi ghi de "nguoi dung hien tai" cua phien truoc, nen moi ham ho tro ben duoi mo va dong phien cua chinh no,
/// khong giu phien mo khi goi ham ho tro khac.
/// Chay mot ca de xem tung buoc: dotnet test --filter "DisplayName~IT_DV_010" --logger "console;verbosity=detailed"
/// </summary>
[Collection("TichHop")]
public class IT_DatDichVu_Tests(TichHopFixture env, ITestOutputHelper log)
{
    private const string Khach = "KHACH_DU_LICH", NhaCungCap = "NHA_CUNG_CAP";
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

    private async Task<long> TaoTaiKhoan(string vaiTro)
    {
        var email = $"it{Guid.NewGuid():N}@test.vn";
        var input = new RegisterInput
        {
            Email = email, Password = "Matkhau123", ConfirmPassword = "Matkhau123", Name = "Nguoi Kiem Thu", Role = vaiTro,
        };
        if (vaiTro == NhaCungCap)
        {
            input.Phone = "09" + Random.Shared.NextInt64(10_000_000, 99_999_999);
            input.Organization = "Homestay Kiem Thu";
        }
        using var p = env.MoPhien();
        await p.Dich<IDangKyService>().DangKyAsync(input);
        return (await p.Db.TaiKhoan.AsNoTracking().SingleAsync(x => x.Email == email)).MaTaiKhoan;
    }

    private sealed record Nen(long Khach, long TaiKhoanNcc, long DichVu, long CoSo);

    /// <summary>Dung du lieu nen: khach + nha cung cap (DaXacMinh, DangHoatDong) + dich vu DaDuyet gan voi 1 co so da duyet
    /// (website bat buoc moi yeu cau dat gan voi mot co so - dac ta 4.369 maCoSo co gia tri).</summary>
    private async Task<Nen> DungNen(TrangThaiTiepNhan tiepNhan = TrangThaiTiepNhan.TiepNhan)
    {
        var khach = await TaoTaiKhoan(Khach);
        var tkNcc = await TaoTaiKhoan(NhaCungCap);
        using var p = env.MoPhien();
        var ncc = await p.Db.NhaCungCapDichVu.SingleAsync(x => x.MaTaiKhoan == tkNcc);
        ncc.TrangThaiXacMinh = TrangThaiXacMinh.DaXacMinh;
        ncc.TrangThaiQuyenHoatDong = TrangThaiQuyenHoatDong.DangHoatDong;
        var dv = new DichVuDuLich
        {
            MaNhaCungCap = ncc.MaNhaCungCap, TenDichVu = "Homestay Kiem Thu", LoaiDichVu = "LuuTru", KhuVucPhucVu = "Da Lat",
            TrangThaiCongBo = TrangThaiCongBo.DaDuyet, PhienBanCongBo = 1, TrangThaiTiepNhan = tiepNhan,
        };
        p.Db.DichVuDuLich.Add(dv);
        var bayGio = DateTime.UtcNow;
        var coSo = new CoSoDichVu
        {
            ProviderId = ncc.MaNhaCungCap, Name = "Co so Kiem Thu", Type = "LuuTru", Region = "Da Lat", Address = "1 Tran Phu, Da Lat",
            Status = "Approved", PublishedVersion = 1, LocationSource = "Provider", CreatedAt = bayGio, UpdatedAt = bayGio,
        };
        p.Db.Add(coSo);
        await p.Db.SaveChangesAsync();
        p.Db.Add(new DichVuCoSo { ServiceId = dv.MaDichVu, BranchId = coSo.Id });
        await p.Db.SaveChangesAsync();
        B($"[Chuan bi] khach Ma={khach}; nha cung cap (tai khoan Ma={tkNcc}) da xac minh; dich vu Ma={dv.MaDichVu} dang tiep nhan={tiepNhan == TrangThaiTiepNhan.TiepNhan}; co so Ma={coSo.Id} da duyet");
        return new Nen(khach, tkNcc, dv.MaDichVu, coSo.Id);
    }

    private BookingInput YeuCauMau(long dichVu, int ngayBatDauSau = 5) => new()
    {
        ServiceId = dichVu, Start = HomNay().AddDays(ngayBatDauSau), People = 2, Quantity = 1, SubmissionId = Guid.NewGuid(),
    };

    private async Task<long> Gui(long khach, BookingInput input, string vaiTro = Khach)
    {
        if (input.BranchVersion == null) await DienPhienBanCoSo(input);
        using var p = env.MoPhien(khach, vaiTro);
        return await p.Dich<IDatDichVuService>().GuiYeuCauAsync(input);
    }

    /// <summary>
    /// Giong buoc "Xem truoc" tren website: form gui kem phien ban hien tai cua co so (BranchVersion).
    /// GuiYeuCauAsync tu choi neu phien ban co so khong khop ("Thong tin co so da thay doi").
    /// </summary>
    private async Task DienPhienBanCoSo(BookingInput input)
    {
        using var p = env.MoPhien();
        var maCoSo = input.BranchId ?? await p.Db.Set<DichVuCoSo>().Where(x => x.ServiceId == input.ServiceId).Select(x => (long?)x.BranchId).FirstOrDefaultAsync();
        if (maCoSo == null) return;
        var coSo = await p.Db.Set<CoSoDichVu>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == maCoSo);
        if (coSo != null) input.BranchVersion = NghiepVuService.Token(coSo.RowVersion);
    }

    private async Task<YeuCauDatDichVu> Doc(long maYeuCau)
    {
        using var p = env.MoPhien();
        return await p.Db.YeuCauDatDichVu.AsNoTracking().SingleAsync(x => x.MaYeuCau == maYeuCau);
    }

    private async Task<int> Dem(long khach)
    {
        using var p = env.MoPhien();
        return await p.Db.YeuCauDatDichVu.CountAsync(x => x.MaTaiKhoan == khach);
    }

    private async Task PhanHoi(long taiKhoan, string vaiTro, long maYeuCau, string quyetDinh, string lyDo = "", string text = "", string? phienBanSai = null)
    {
        var y = await Doc(maYeuCau);   // doc truoc khi mo phien dang nhap
        var phienBan = phienBanSai ?? NghiepVuService.Token(y.RowVersion);
        using var p = env.MoPhien(taiKhoan, vaiTro);
        await p.Dich<IDatDichVuService>().ChapNhanAsync(new CommandInput
        {
            Id = maYeuCau, Version = phienBan, BusinessVersion = y.PhienBan, Decision = quyetDinh, Reason = lyDo, Text = text,
        });
    }

    // ---------------------------------------------------------------- Gui yeu cau

    [Fact(DisplayName = "IT_DV_001 Gửi yêu cầu hợp lệ rồi xem chi tiết → trạng thái Chờ phản hồi, PhienBan = 1; nhà cung cấp nhận 1 thông báo YeuCauDatMoi")]
    public async Task GuiYeuCau_XemChiTiet()
    {
        log.WriteLine("Dữ liệu vào  : Dịch vụ đang tiếp nhận, ngày bắt đầu sau 5 ngày, 2 người, SubmissionId mới");
        var nen = await DungNen();
        var input = YeuCauMau(nen.DichVu);
        B($"[Ham 1] GuiYeuCauAsync(DichVu={nen.DichVu}, Start={input.Start}, 2 nguoi)");
        var id = await Gui(nen.Khach, input);
        B($"[Ket qua] MaYeuCau={id}");

        B($"[Ham 2] ChiTietAsync({id})");
        YeuCauDatDichVu y;
        using (var p = env.MoPhien(nen.Khach, Khach))
            y = await p.Dich<IDatDichVuService>().ChiTietAsync(id);
        B($"[Ket qua] YeuCau {{ TrangThai={y.TrangThai}, PhienBan={y.PhienBan}, SoNguoi={y.SoNguoi}, Start={y.NgayBatDau} }}");
        int thongBao;
        using (var p = env.MoPhien())
            thongBao = await p.Db.ThongBao.CountAsync(x => x.MaNguoiNhan == nen.TaiKhoanNcc && x.LoaiThongBao == "YeuCauDatMoi");
        B($"[CSDL]  thong bao YeuCauDatMoi cua nha cung cap = {thongBao}");

        await KetLuan("trạng thái Chờ phản hồi, PhienBan = 1; nhà cung cấp nhận 1 thông báo YeuCauDatMoi", async () =>
        {
        Assert.True(y.TrangThai == TrangThaiYeuCau.ChoPhanHoi, $"[IT_DV_001] trang thai: mong doi ChoPhanHoi, thuc te {y.TrangThai}");
        Assert.True(y.PhienBan == 1, $"[IT_DV_001] phien ban: mong doi 1, thuc te {y.PhienBan}");
        Assert.True(y.SoNguoi == 2 && y.NgayBatDau == input.Start, "[IT_DV_001] so nguoi hoac ngay bat dau khong khop");
        Assert.True(thongBao == 1, $"[IT_DV_001] nha cung cap phai nhan 1 thong bao YeuCauDatMoi, thuc te {thongBao}");
        });
    }

    [Fact(DisplayName = "IT_DV_002 Gửi lại với cùng SubmissionId → hai lần trả cùng một mã yêu cầu; CSDL chỉ có một bản ghi")]
    public async Task GuiYeuCau_GuiLai()
    {
        log.WriteLine("Dữ liệu vào  : Gọi hai lần cùng SubmissionId");
        var nen = await DungNen();
        var input = YeuCauMau(nen.DichVu);
        B($"[Ham 1] GuiYeuCauAsync lan 1 (SubmissionId={input.SubmissionId})");
        var id1 = await Gui(nen.Khach, input);
        B($"[Ham 2] GuiYeuCauAsync lan 2 (cung SubmissionId)");
        var id2 = await Gui(nen.Khach, input);
        var soBanGhi = await Dem(nen.Khach);
        B($"[Ket qua] lan 1 Ma={id1}, lan 2 Ma={id2}; CSDL co {soBanGhi} yeu cau");
        await KetLuan("hai lần trả cùng một mã yêu cầu; CSDL chỉ có một bản ghi", async () =>
        {
        Assert.True(id1 == id2, $"[IT_DV_002] hai lan phai tra cung ma yeu cau, thuc te {id1} va {id2}");
        Assert.True(soBanGhi == 1, $"[IT_DV_002] CSDL chi duoc co 1 yeu cau, thuc te {soBanGhi}");
        });
    }

    [Fact(DisplayName = "IT_DV_003 Ngày bắt đầu trong quá khứ → lỗi 0701-03; không có bản ghi mới")]
    public async Task GuiYeuCau_NgayQuaKhu()
    {
        log.WriteLine("Dữ liệu vào  : Start = hôm qua");
        var nen = await DungNen();
        var input = YeuCauMau(nen.DichVu, ngayBatDauSau: -1);
        B($"[Ham 1] GuiYeuCauAsync(Start={input.Start} la hom qua)");
        var loi = await BatLoi("IT_DV_003", () => Gui(nen.Khach, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0701-03; không có bản ghi mới", async () =>
        {
        Assert.True(loi.Code == "0701-03", $"[IT_DV_003] ma loi: mong doi 0701-03, thuc te {loi.Code}");
        Assert.True(await Dem(nen.Khach) == 0, "[IT_DV_003] khong duoc co yeu cau moi");
        });
    }

    [Fact(DisplayName = "IT_DV_004 Ngày kết thúc trước ngày bắt đầu → lỗi 0701-03")]
    public async Task GuiYeuCau_NgayKetThucTruoc()
    {
        log.WriteLine("Dữ liệu vào  : End = Start − 1 ngày");
        var nen = await DungNen();
        var input = YeuCauMau(nen.DichVu);
        input.End = input.Start.AddDays(-1);
        B($"[Ham 1] GuiYeuCauAsync(Start={input.Start}, End={input.End})");
        var loi = await BatLoi("IT_DV_004", () => Gui(nen.Khach, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0701-03", async () =>
        {
        Assert.True(loi.Code == "0701-03", $"[IT_DV_004] ma loi: mong doi 0701-03, thuc te {loi.Code}");
        Assert.True(await Dem(nen.Khach) == 0, "[IT_DV_004] khong duoc co yeu cau moi");
        });
    }

    [Fact(DisplayName = "IT_DV_005 SubmissionId rỗng → lỗi 0701-03")]
    public async Task GuiYeuCau_SubmissionIdRong()
    {
        log.WriteLine("Dữ liệu vào  : SubmissionId = Guid.Empty");
        var nen = await DungNen();
        var input = YeuCauMau(nen.DichVu);
        input.SubmissionId = Guid.Empty;
        B("[Ham 1] GuiYeuCauAsync(SubmissionId = Guid.Empty)");
        var loi = await BatLoi("IT_DV_005", () => Gui(nen.Khach, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0701-03", async () =>
        {
        Assert.True(loi.Code == "0701-03", $"[IT_DV_005] ma loi: mong doi 0701-03, thuc te {loi.Code}");
        Assert.True(await Dem(nen.Khach) == 0, "[IT_DV_005] khong duoc co yeu cau moi");
        });
    }

    [Fact(DisplayName = "IT_DV_006 Dịch vụ không tồn tại → lỗi 0701-01")]
    public async Task GuiYeuCau_DichVuKhongCo()
    {
        log.WriteLine("Dữ liệu vào  : ServiceId không có trong CSDL");
        var nen = await DungNen();
        var input = YeuCauMau(999_999_999);
        input.BranchId = nen.CoSo;   // co so hop le de qua buoc kiem tra du lieu, chi sai ma dich vu
        B($"[Ham 1] GuiYeuCauAsync(ServiceId = 999999999, BranchId = {nen.CoSo})");
        var loi = await BatLoi("IT_DV_006", () => Gui(nen.Khach, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0701-01", async () =>
        {
        Assert.True(loi.Code == "0701-01", $"[IT_DV_006] ma loi: mong doi 0701-01, thuc te {loi.Code}");
        Assert.True(await Dem(nen.Khach) == 0, "[IT_DV_006] khong duoc co yeu cau moi");
        });
    }

    [Fact(DisplayName = "IT_DV_007 Dịch vụ đã ngừng tiếp nhận → lỗi 0701-02")]
    public async Task GuiYeuCau_DichVuNgungTiepNhan()
    {
        log.WriteLine("Dữ liệu vào  : TrangThaiTiepNhan khác TiepNhan");
        var nen = await DungNen(TrangThaiTiepNhan.KhongTiepNhanMoi);
        var input = YeuCauMau(nen.DichVu);
        B("[Ham 1] GuiYeuCauAsync(dich vu o trang thai KhongTiepNhanMoi)");
        var loi = await BatLoi("IT_DV_007", () => Gui(nen.Khach, input));
        B($"[Ket qua] BusinessException Code={loi.Code}");
        await KetLuan("lỗi 0701-02", async () =>
        {
        Assert.True(loi.Code == "0701-02", $"[IT_DV_007] ma loi: mong doi 0701-02, thuc te {loi.Code}");
        Assert.True(await Dem(nen.Khach) == 0, "[IT_DV_007] khong duoc co yeu cau moi");
        });
    }

    [Fact(DisplayName = "IT_DV_008 Nhà cung cấp gửi yêu cầu đặt → lỗi trạng thái 403")]
    public async Task GuiYeuCau_NhaCungCapBiChan()
    {
        log.WriteLine("Dữ liệu vào  : Phiên có vai trò NHA_CUNG_CAP");
        var nen = await DungNen();
        var input = YeuCauMau(nen.DichVu);
        B("[Ham 1] GuiYeuCauAsync(phien co vai tro NHA_CUNG_CAP)");
        var loi = await BatLoi("IT_DV_008", () => Gui(nen.TaiKhoanNcc, input, NhaCungCap));
        B($"[Ket qua] BusinessException Status={loi.Status}, Message={loi.Message}");
        await KetLuan("lỗi trạng thái 403", async () =>
        {
        Assert.True(loi.Status == 403, $"[IT_DV_008] trang thai: mong doi 403, thuc te {loi.Status}");
        });
    }

    [Fact(DisplayName = "IT_DV_009 Cảnh báo ngày ngoài kế hoạch → có cảnh báo ngày nằm ngoài khoảng ngày chuyến đi")]
    public async Task KiemTraTruocGui_NgoaiKeHoach()
    {
        log.WriteLine("Dữ liệu vào  : Có PlanId, ngày yêu cầu sau ngày kết thúc kế hoạch");
        var nen = await DungNen();
        var homNay = HomNay();
        long maKeHoach;
        using (var p = env.MoPhien(nen.Khach, Khach))
            maKeHoach = await p.Dich<ILapKeHoachService>().CapNhatThongTinAsync(new PlanInput
            {
                Name = "Chuyen di", Destination = "Da Lat", Start = homNay.AddDays(10), End = homNay.AddDays(12),
            });
        B($"[Chuan bi] ke hoach Ma={maKeHoach} tu {homNay.AddDays(10)} den {homNay.AddDays(12)}");

        var input = YeuCauMau(nen.DichVu, ngayBatDauSau: 20);
        input.PlanId = maKeHoach;
        B($"[Ham 1] KiemTraTruocGuiAsync(PlanId={maKeHoach}, Start={input.Start} sau ngay ket thuc ke hoach)");
        List<string> canhBao;
        using (var p = env.MoPhien(nen.Khach, Khach))
            canhBao = await p.Dich<IDatDichVuService>().KiemTraTruocGuiAsync(input);
        B($"[Ket qua] {canhBao.Count} canh bao: {string.Join(" | ", canhBao)}");
        await KetLuan("có cảnh báo ngày nằm ngoài khoảng ngày chuyến đi", async () =>
        {
        Assert.True(canhBao.Any(x => x.Contains("ngoài khoảng ngày")), "[IT_DV_009] phai co canh bao ngay dich vu nam ngoai khoang ngay chuyen di");
        Assert.True(await Dem(nen.Khach) == 0, "[IT_DV_009] kiem tra truoc khi gui khong duoc tao yeu cau");
        });
    }

    // ---------------------------------------------------------------- Nha cung cap phan hoi

    [Fact(DisplayName = "IT_DV_010 Nhà cung cấp xác nhận yêu cầu → trạng thái Đã xác nhận, PhienBan = 2; khách nhận thông báo")]
    public async Task PhanHoi_XacNhan()
    {
        log.WriteLine("Dữ liệu vào  : Decision = DaXacNhan, đúng Version");
        var nen = await DungNen();
        var id = await Gui(nen.Khach, YeuCauMau(nen.DichVu));
        B($"[Ham 1] GuiYeuCauAsync -> MaYeuCau={id}");
        B("[Ham 2] ChapNhanAsync(Decision=DaXacNhan, dung Version) boi nha cung cap");
        await PhanHoi(nen.TaiKhoanNcc, NhaCungCap, id, "DaXacNhan");
        var y = await Doc(id);
        int thongBao;
        using (var p = env.MoPhien())
            thongBao = await p.Db.ThongBao.CountAsync(x => x.MaNguoiNhan == nen.Khach && x.LoaiThongBao == "YeuCauDaXacNhan");
        B($"[CSDL]  TrangThai={y.TrangThai}, PhienBan={y.PhienBan}, thong bao cho khach = {thongBao}");
        await KetLuan("trạng thái Đã xác nhận, PhienBan = 2; khách nhận thông báo", async () =>
        {
        Assert.True(y.TrangThai == TrangThaiYeuCau.DaXacNhan, $"[IT_DV_010] trang thai: mong doi DaXacNhan, thuc te {y.TrangThai}");
        Assert.True(y.PhienBan == 2, $"[IT_DV_010] phien ban: mong doi 2, thuc te {y.PhienBan}");
        Assert.True(thongBao == 1, $"[IT_DV_010] khach phai nhan 1 thong bao YeuCauDaXacNhan, thuc te {thongBao}");
        });
    }

    [Fact(DisplayName = "IT_DV_011 Nhà cung cấp từ chối nhưng không ghi lý do → lỗi 0701-06; trạng thái vẫn Chờ phản hồi")]
    public async Task PhanHoi_TuChoiKhongLyDo()
    {
        log.WriteLine("Dữ liệu vào  : Decision = TuChoi, Reason rỗng");
        var nen = await DungNen();
        var id = await Gui(nen.Khach, YeuCauMau(nen.DichVu));
        B("[Ham 2] ChapNhanAsync(Decision=TuChoi, Reason rong)");
        var loi = await BatLoi("IT_DV_011", () => PhanHoi(nen.TaiKhoanNcc, NhaCungCap, id, "TuChoi", lyDo: ""));
        var y = await Doc(id);
        B($"[Ket qua] Code={loi.Code}; CSDL TrangThai={y.TrangThai}");
        await KetLuan("lỗi 0701-06; trạng thái vẫn Chờ phản hồi", async () =>
        {
        Assert.True(loi.Code == "0701-06", $"[IT_DV_011] ma loi: mong doi 0701-06, thuc te {loi.Code}");
        Assert.True(y.TrangThai == TrangThaiYeuCau.ChoPhanHoi, $"[IT_DV_011] trang thai phai giu ChoPhanHoi, thuc te {y.TrangThai}");
        });
    }

    [Fact(DisplayName = "IT_DV_012 Nhà cung cấp đề xuất không đổi gì → lỗi 0701-07")]
    public async Task PhanHoi_DeXuatKhongDoi()
    {
        log.WriteLine("Dữ liệu vào  : Decision = DeXuatKhac, mọi điều kiện giữ nguyên");
        var nen = await DungNen();
        var id = await Gui(nen.Khach, YeuCauMau(nen.DichVu));
        B("[Ham 2] ChapNhanAsync(Decision=DeXuatKhac, moi dieu kien giu nguyen)");
        var loi = await BatLoi("IT_DV_012", () => PhanHoi(nen.TaiKhoanNcc, NhaCungCap, id, "DeXuatKhac", text: "Giu nguyen dieu kien"));
        var y = await Doc(id);
        B($"[Ket qua] Code={loi.Code}; CSDL TrangThai={y.TrangThai}");
        await KetLuan("lỗi 0701-07", async () =>
        {
        Assert.True(loi.Code == "0701-07", $"[IT_DV_012] ma loi: mong doi 0701-07, thuc te {loi.Code}");
        Assert.True(y.TrangThai == TrangThaiYeuCau.ChoPhanHoi, $"[IT_DV_012] trang thai phai giu ChoPhanHoi, thuc te {y.TrangThai}");
        });
    }

    [Fact(DisplayName = "IT_DV_013 Xác nhận bằng phiên bản cũ → lỗi 0701-05; yêu cầu không đổi")]
    public async Task PhanHoi_PhienBanCu()
    {
        log.WriteLine("Dữ liệu vào  : Version hoặc BusinessVersion không khớp");
        var nen = await DungNen();
        var id = await Gui(nen.Khach, YeuCauMau(nen.DichVu));
        B("[Ham 2] ChapNhanAsync(Decision=DaXacNhan, Version sai)");
        var loi = await BatLoi("IT_DV_013", () => PhanHoi(nen.TaiKhoanNcc, NhaCungCap, id, "DaXacNhan", phienBanSai: "AAAAAAAAAAA="));
        var y = await Doc(id);
        B($"[Ket qua] Code={loi.Code}; CSDL TrangThai={y.TrangThai}, PhienBan={y.PhienBan}");
        await KetLuan("lỗi 0701-05; yêu cầu không đổi", async () =>
        {
        Assert.True(loi.Code == "0701-05", $"[IT_DV_013] ma loi: mong doi 0701-05, thuc te {loi.Code}");
        Assert.True(y.TrangThai == TrangThaiYeuCau.ChoPhanHoi && y.PhienBan == 1, "[IT_DV_013] yeu cau phai giu nguyen");
        });
    }

    // ---------------------------------------------------------------- Khach huy / rut / xem

    [Fact(DisplayName = "IT_DV_014 Khách hủy có lý do → trạng thái Đã hủy, lý do chứa nội dung đã nhập")]
    public async Task Khach_HuyCoLyDo()
    {
        log.WriteLine("Dữ liệu vào  : Decision = Huy, Reason có nội dung");
        var nen = await DungNen();
        var id = await Gui(nen.Khach, YeuCauMau(nen.DichVu));
        B("[Ham 2] ChapNhanAsync(Decision=Huy, Reason=Doi ke hoach) boi khach");
        await PhanHoi(nen.Khach, Khach, id, "Huy", lyDo: "Doi ke hoach");
        var y = await Doc(id);
        B($"[CSDL]  TrangThai={y.TrangThai}, LyDo={y.LyDo}");
        await KetLuan("trạng thái Đã hủy, lý do chứa nội dung đã nhập", async () =>
        {
        Assert.True(y.TrangThai == TrangThaiYeuCau.DaHuy, $"[IT_DV_014] trang thai: mong doi DaHuy, thuc te {y.TrangThai}");
        Assert.True(y.LyDo != null && y.LyDo.Contains("Doi ke hoach"), $"[IT_DV_014] ly do phai chua 'Doi ke hoach', thuc te '{y.LyDo}'");
        });
    }

    [Fact(DisplayName = "IT_DV_015 Khách hủy nhưng không ghi lý do → lỗi trạng thái 422; yêu cầu còn nguyên")]
    public async Task Khach_HuyKhongLyDo()
    {
        log.WriteLine("Dữ liệu vào  : Decision = Huy, Reason rỗng");
        var nen = await DungNen();
        var id = await Gui(nen.Khach, YeuCauMau(nen.DichVu));
        B("[Ham 2] ChapNhanAsync(Decision=Huy, Reason rong) boi khach");
        var loi = await BatLoi("IT_DV_015", () => PhanHoi(nen.Khach, Khach, id, "Huy", lyDo: ""));
        var y = await Doc(id);
        B($"[Ket qua] Status={loi.Status}; CSDL TrangThai={y.TrangThai}");
        await KetLuan("lỗi trạng thái 422; yêu cầu còn nguyên", async () =>
        {
        Assert.True(loi.Status == 422, $"[IT_DV_015] trang thai: mong doi 422, thuc te {loi.Status}");
        Assert.True(y.TrangThai == TrangThaiYeuCau.ChoPhanHoi, $"[IT_DV_015] yeu cau phai con nguyen, thuc te {y.TrangThai}");
        });
    }

    [Fact(DisplayName = "IT_DV_016 Khách rút yêu cầu đang chờ → trạng thái Không tiếp tục")]
    public async Task Khach_Rut()
    {
        log.WriteLine("Dữ liệu vào  : Decision = Rut khi Chờ phản hồi");
        var nen = await DungNen();
        var id = await Gui(nen.Khach, YeuCauMau(nen.DichVu));
        B("[Ham 2] ChapNhanAsync(Decision=Rut) boi khach khi yeu cau dang ChoPhanHoi");
        await PhanHoi(nen.Khach, Khach, id, "Rut", lyDo: "Khong di nua");
        var y = await Doc(id);
        B($"[CSDL]  TrangThai={y.TrangThai}");
        await KetLuan("trạng thái Không tiếp tục", async () =>
        {
        Assert.True(y.TrangThai == TrangThaiYeuCau.KhongTiepTuc, $"[IT_DV_016] trang thai: mong doi KhongTiepTuc, thuc te {y.TrangThai}");
        });
    }

    [Fact(DisplayName = "IT_DV_017 Người không liên quan xem chi tiết → lỗi 0701-04, trạng thái 404")]
    public async Task ChiTiet_NguoiLa()
    {
        log.WriteLine("Dữ liệu vào  : Tài khoản khác khách và nhà cung cấp");
        var nen = await DungNen();
        var id = await Gui(nen.Khach, YeuCauMau(nen.DichVu));
        var nguoiLa = await TaoTaiKhoan(Khach);
        B($"[Ham 2] ChiTietAsync({id}) boi tai khoan khac (Ma={nguoiLa})");
        var loi = await BatLoi("IT_DV_017", async () =>
        {
            using var p = env.MoPhien(nguoiLa, Khach);
            await p.Dich<IDatDichVuService>().ChiTietAsync(id);
        });
        B($"[Ket qua] BusinessException Code={loi.Code}, Status={loi.Status}");
        await KetLuan("lỗi 0701-04, trạng thái 404", async () =>
        {
        Assert.True(loi.Code == "0701-04", $"[IT_DV_017] ma loi: mong doi 0701-04, thuc te {loi.Code}");
        Assert.True(loi.Status == 404, $"[IT_DV_017] trang thai: mong doi 404, thuc te {loi.Status}");
        });
    }

    [Fact(DisplayName = "IT_DV_018 Danh sách yêu cầu của tôi → danh sách có hai yêu cầu, mới nhất trước")]
    public async Task DanhSach_CuaToi()
    {
        log.WriteLine("Dữ liệu vào  : Khách gửi hai yêu cầu");
        var nen = await DungNen();
        B("[Ham 1] GuiYeuCauAsync x2 (hai SubmissionId khac nhau)");
        var id1 = await Gui(nen.Khach, YeuCauMau(nen.DichVu, 5));
        var id2 = await Gui(nen.Khach, YeuCauMau(nen.DichVu, 6));
        B("[Ham 2] DanhSachCuaToiAsync()");
        List<YeuCauDatDichVu> ds;
        using (var p = env.MoPhien(nen.Khach, Khach))
            ds = await p.Dich<IDatDichVuService>().DanhSachCuaToiAsync();
        B($"[Ket qua] {ds.Count} yeu cau: Ma = {string.Join(", ", ds.Select(x => x.MaYeuCau))}");
        await KetLuan("danh sách có hai yêu cầu, mới nhất trước", async () =>
        {
        Assert.True(ds.Count == 2, $"[IT_DV_018] so yeu cau: mong doi 2, thuc te {ds.Count}");
        Assert.True(ds[0].MaYeuCau == Math.Max(id1, id2), "[IT_DV_018] yeu cau moi nhat phai dung dau danh sach");
        });
    }
}
