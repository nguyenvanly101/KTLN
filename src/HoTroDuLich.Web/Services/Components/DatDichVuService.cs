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
public partial class DatDichVuService(AppDbContext context, IHttpContextAccessor accessor, IWebHostEnvironment environment, IConfiguration configuration, IServiceProvider provider, INhatKyService serviceNhatKy, IThongBaoService serviceThongBao) : NghiepVuService(context, accessor, environment, configuration, provider), IDatDichVuService
{
    public IQueryable<YeuCauDatDichVu> TruyVanYeuCau() => db.YeuCauDatDichVu.Where(x => x.MaTaiKhoan == UserId || db.DichVuDuLich.Any(s => s.MaDichVu == x.MaDichVu && db.NhaCungCapDichVu.Any(p => p.MaNhaCungCap == s.MaNhaCungCap && p.MaTaiKhoan == UserId)));
    public async Task<List<YeuCauDatDichVu>> DanhSachCuaToiAsync() => await TruyVanYeuCau().OrderByDescending(x => x.ThoiDiemGui).ThenByDescending(x => x.MaYeuCau).ToListAsync();
    public async Task<YeuCauDatDichVu> ChiTietAsync(long id) => await TruyVanYeuCau().SingleOrDefaultAsync(x => x.MaYeuCau == id) ?? throw new BusinessException(MaLoi.TatCa["0701-04"].Message, 404, "0701-04");
    /// <summary>Biểu mẫu không gửi mã cơ sở khi dịch vụ chỉ có một cơ sở: điền sẵn từ yêu cầu cũ hoặc cơ sở duy nhất.</summary>
    public async Task DienCoSoMacDinhAsync(BookingInput i)
    {
        if (i.BranchId != null) return;
        if (i.Id > 0) i.BranchId = await db.Set<YeuCauDatCoSo>().Where(x => x.RequestId == i.Id).Select(x => (long?)x.BranchId).FirstOrDefaultAsync();
        var maDichVu = i.ServiceId > 0 ? i.ServiceId : await db.YeuCauDatDichVu.Where(x => x.MaYeuCau == i.Id).Select(x => x.MaDichVu).FirstOrDefaultAsync();
        if (i.BranchId == null)
        {
            var ds = await db.Set<DichVuCoSo>().Where(x => x.ServiceId == maDichVu).Select(x => x.BranchId).Take(2).ToListAsync();
            if (ds.Count == 1) i.BranchId = ds[0];
        }
    }

    public void KiemTraDuLieu(BookingInput i)
    {
        Validate(i, "0701-03");
        Ensure(i.BranchId != null, "0701-03", "BranchId"); // đặc tả 4.369: maCoSo có giá trị
        Ensure(i.Start >= HomNay && (i.End == null || i.End >= i.Start) && i.SubmissionId != Guid.Empty, "0701-03");
        i.Selections = NormalizeSelections(i.Selections, "0701-03");
    }

    public async Task<DichVuDuLich> MoDatDichVuAsync(long id)
    {
        var s = await PublicServices().SingleOrDefaultAsync(x => x.MaDichVu == id);
        Ensure(s != null, "0701-01");
        Ensure(s!.TrangThaiTiepNhan == TrangThaiTiepNhan.TiepNhan && (ServiceKinds.Get(s.LoaiDichVu)?.Bookable ?? true) && await ProviderActive(s.MaNhaCungCap), "0701-02");
        return s;
    }

    public async Task<List<string>> KiemTraTruocGuiAsync(BookingInput i)
    {
        RoleRequired(Traveler);
        await DienCoSoMacDinhAsync(i);
        KiemTraDuLieu(i);
        var s = await MoDatDichVuAsync(i.ServiceId);
        // Xem truoc (khung chat kiem tra khi dang go): chi kiem dang gio; bat buoc co gio khi gui that.
        i.ArrivalDeparture = GioDat(i.ArrivalDeparture, s.LoaiDichVu, false);
        KiemTraChuaQuaGio(i.Start, i.ArrivalDeparture, s.LoaiDichVu);
        if (PlanRules.IsStayKind(s.LoaiDichVu) && i.End != null) Require(i.End > i.Start, "Ngày trả phòng phải sau ngày nhận phòng.", 422);
        var branch=await Resolve<BranchService>().BookingBranch(i.ServiceId,i.BranchId);
        i.BranchId=branch?.Id;i.BranchVersion=branch!=null?Token(branch.RowVersion):null;
        await Resolve<AvailabilityService>().CheckNewRequest(s,i.Start,i.End);
        var warnings = new List<string>();
        if (i.PlanId is long planId)
        {
            var plan = await Resolve<ILapKeHoachService>().XemKeHoachAsync(planId);
            if (i.Start < plan.NgayBatDau || (i.End ?? i.Start) > plan.NgayKetThuc)
                warnings.Add("Ngày dịch vụ nằm ngoài khoảng ngày của chuyến đi. Hãy kiểm tra lại trước khi gửi.");
        }
        if (s.TamNgungTu != null && (i.End ?? i.Start) >= s.TamNgungTu && (s.TamNgungDen == null || i.Start <= s.TamNgungDen))
            warnings.Add("Khoảng ngày đã chọn giao với thời gian tạm ngừng được công bố. Hãy trao đổi với nhà cung cấp trước khi xác nhận.");
        if (await db.BanCapNhatDichVu.AnyAsync(x => x.MaDichVu == i.ServiceId && x.TrangThaiDuyet == HoTroDuLich.Web.Domain.TrangThaiDuyet.ChoDuyet))
            warnings.Add("Dịch vụ có bản cập nhật đang chờ duyệt; thông tin có thể thay đổi.");
        warnings.Add("Gửi yêu cầu không bảo đảm còn chỗ. Yêu cầu chỉ được xác nhận khi hai bên đồng ý cùng điều kiện.");
        return warnings;
    }

    public async Task<long> GuiYeuCauAsync(BookingInput i)
    {
        RoleRequired(Traveler);
        var duplicate = await db.YeuCauDatDichVu.AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId && x.MaLuotGui == i.SubmissionId);
        if (duplicate != null)
            return duplicate.MaYeuCau;
        await DienCoSoMacDinhAsync(i);
        KiemTraDuLieu(i);
        long id = 0;
        try
        {
            await Execute(async () =>
            {
                var existing = await db.YeuCauDatDichVu.SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId && x.MaLuotGui == i.SubmissionId);
                if (existing != null)
                {
                    id = existing.MaYeuCau;
                    return;
                }

                var s = await MoDatDichVuAsync(i.ServiceId);
                i.ArrivalDeparture = GioDat(i.ArrivalDeparture, s.LoaiDichVu, !i.TimeOptional);
                KiemTraChuaQuaGio(i.Start, i.ArrivalDeparture, s.LoaiDichVu);
                // Luu tru: ngay ket thuc la ngay tra phong, sau ngay nhan phong it nhat mot dem.
                if (PlanRules.IsStayKind(s.LoaiDichVu)) Require(i.End != null && i.End > i.Start, "Chọn ngày trả phòng sau ngày nhận phòng (ở ít nhất một đêm).", 422);
                var branch=await Resolve<BranchService>().BookingBranch(i.ServiceId,i.BranchId);
                if(branch!=null)Require(Token(branch.RowVersion)==i.BranchVersion,"Thông tin cơ sở đã thay đổi. Kiểm tra lại yêu cầu trước khi gửi.",409);
        await Resolve<AvailabilityService>().CheckNewRequest(s,i.Start,i.End);
                if (i.PlanId is long planId)
                {
                    var plan = await Resolve<ILapKeHoachService>().XemKeHoachAsync(planId);
                    Require(!PlanRules.Outside(i.Start, i.End, plan.NgayBatDau, plan.NgayKetThuc), $"Ngày dùng dịch vụ nằm ngoài chuyến “{plan.TenKeHoach}” ({plan.NgayBatDau:dd/MM} – {plan.NgayKetThuc:dd/MM}). Chọn ngày trong chuyến đi.", 422);
                }
                var y = new YeuCauDatDichVu
                {
                    MaTaiKhoan = UserId,
                    MaDichVu = i.ServiceId,
                    MaKeHoach = i.PlanId,
                    NgayBatDau = i.Start,
                    NgayKetThuc = i.End,
                    ThoiGianDenDi = i.ArrivalDeparture,
                    SoNguoi = i.People,
                    SoLuong = i.Quantity,
                    NoiDungLuaChon = i.Selections,
                    GhiChu = i.Notes,
                    ChiPhiDuKien = i.Cost,
                    PhienBan = 1,
                    TrangThai = HoTroDuLich.Web.Domain.TrangThaiYeuCau.ChoPhanHoi,
                    MaLuotGui = i.SubmissionId
                };
                db.Add(y);
                await db.SaveChangesAsync();
                id = y.MaYeuCau;
                if(branch!=null)db.Add(new YeuCauDatCoSo{RequestId=id,BranchId=branch.Id,BranchName=branch.Name,Address=branch.Address,GooglePlaceId=branch.GooglePlaceId,ProviderLatitude=branch.LocationSource=="Provider"?branch.Latitude:null,ProviderLongitude=branch.LocationSource=="Provider"?branch.Longitude:null});
                var p = await Find<NhaCungCapDichVu>(s.MaNhaCungCap);
                serviceThongBao.Tao(p.MaTaiKhoan,"YeuCauDatMoi","Có yêu cầu đặt dịch vụ mới #" + id,"/nha-cung-cap/yeu-cau/" + id);
            });
        }
        catch (DbUpdateException e)when (SqlError(e)is 2601 or 2627)
        {
            var saved = await db.YeuCauDatDichVu.AsNoTracking().SingleOrDefaultAsync(x => x.MaTaiKhoan == UserId && x.MaLuotGui == i.SubmissionId);
            if (saved == null)
                throw;
            id = saved.MaYeuCau;
        }

        return id;
    }

    public async Task ChapNhanAsync(CommandInput i)
    {
        if (i.Decision == "Huy") RoleRequired(Traveler, ProviderRole);
        else RoleRequired(new[] { "Rut", "KhachDongY", "KhachKhongDongY" }.Contains(i.Decision) ? Traveler : ProviderRole);
        await Execute(async () =>
        {
            var y = await ChiTietAsync(i.Id);
            CheckVersion(y, i.Version, "0701-05");
            Ensure(i.BusinessVersion == y.PhienBan, "0701-05");
            var s = await Find<DichVuDuLich>(y.MaDichVu);
            var p = await Find<NhaCungCapDichVu>(s.MaNhaCungCap);
            var before = BookingSnapshot(y);
            string type;
            if (i.Decision == "Huy")
            {
                // Huy truc tiep kem ly do, khong can ben kia duyet; yeu cau da xac nhan chi huy duoc truoc ngay dung.
                var customer = y.MaTaiKhoan == UserId;
                Require(customer || p.MaTaiKhoan == UserId, "Không có quyền hủy yêu cầu này.", 404);
                Require(!string.IsNullOrWhiteSpace(i.Reason), "Vui lòng ghi lý do hủy.", 422);
                KiemTraLyDo(i.Reason);
                Require(y.TrangThai is HoTroDuLich.Web.Domain.TrangThaiYeuCau.ChoPhanHoi or HoTroDuLich.Web.Domain.TrangThaiYeuCau.DeXuatKhac or HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan, "Yêu cầu này không còn hủy được.", 409);
                Require(y.TrangThai != HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan || y.NgayBatDau > HomNay, "Đã tới ngày sử dụng, không hủy được nữa. Hãy nhắn tin với bên kia.", 409);
                // Co so huy don da xac nhan sat ngay (trong 2 ngay) anh huong lon toi chuyen di: bao quan tri vien theo doi.
                if (!customer && y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan && y.NgayBatDau <= HomNay.AddDays(2))
                    foreach (var ad in await db.TaiKhoan.AsNoTracking().Where(a => a.VaiTro == VaiTro.QUAN_TRI_VIEN && a.TrangThai == TrangThaiTaiKhoan.HoatDong).Select(a => a.MaTaiKhoan).ToListAsync())
                        serviceThongBao.Tao(ad, "CoSoHuySatNgay", $"Cơ sở {p.TenDonVi} hủy đơn #{y.MaYeuCau} ({s.TenDichVu}) đã xác nhận, ngày dùng {y.NgayBatDau:dd/MM}: {(i.Reason!.Trim().Length > 140 ? i.Reason.Trim()[..139] + "…" : i.Reason.Trim())}", "/Admin/Provider/" + p.MaNhaCungCap);
                var wasConfirmed = y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan;
                y.TrangThai = HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaHuy;
                // De nghi doi dang cho cua don nay khong con y nghia.
                foreach (var d in await db.DeNghiDieuChinhDichVu.Where(x => x.MaYeuCau == y.MaYeuCau && (x.TrangThai == TrangThaiDeNghiDieuChinh.ChoPhanHoi || x.TrangThai == TrangThaiDeNghiDieuChinh.DeXuatKhac)).ToListAsync())
                { d.TrangThai = TrangThaiDeNghiDieuChinh.DaRut; d.QuyetDinh = "Tự đóng: đơn đã bị hủy"; d.ThoiDiemPhanHoi = Clock.BayGioUtc; }
                var why = i.Reason.Trim();
                y.LyDo = ((customer ? "Khách hủy: " : "Cơ sở hủy: ") + why)[..Math.Min(500, (customer ? 11 : 11) + why.Length)];
                type = "YeuCauDaHuy";
                // Co so huy don da xac nhan trong vai ngay toi: tao san su co cho chuyen di de khach tim thay the ngay.
                if (!customer && wasConfirmed)
                    await IncidentCaseService.ProviderProblem(db, serviceThongBao, y, $"Cơ sở {p.TenDonVi} hủy đơn đã xác nhận: {IncidentCaseService.Short(why, 200)}", true, Clock.BayGioUtc, HomNay);
            }
            else if (i.Decision is "DaPhucVu" or "KhachKhongDen")
            {
                Require(p.MaTaiKhoan == UserId, "Không có quyền.", 404);
                Require(y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan && y.NgayBatDau <= HomNay, "Chỉ ghi nhận sau khi tới ngày sử dụng của yêu cầu đã xác nhận.", 409);
                Require(DaToiGioDung(y, s.LoaiDichVu), $"Chưa tới giờ hẹn {y.ThoiGianDenDi} của khách. Chỉ ghi “Đã phục vụ” hoặc “Khách không đến” sau giờ hẹn.", 409);
                y.TrangThai = i.Decision == "DaPhucVu" ? HoTroDuLich.Web.Domain.TrangThaiYeuCau.HoanThanh : HoTroDuLich.Web.Domain.TrangThaiYeuCau.KhongThucHien;
                y.LyDo = i.Decision == "KhachKhongDen" ? "Khách không đến" : null;
                type = i.Decision == "DaPhucVu" ? "YeuCauDaPhucVu" : "YeuCauKhachKhongDen";
            }
            else if (i.Decision == "Rut")
            {
                Ensure(y.MaTaiKhoan == UserId && new HoTroDuLich.Web.Domain.TrangThaiYeuCau[] { HoTroDuLich.Web.Domain.TrangThaiYeuCau.ChoPhanHoi, HoTroDuLich.Web.Domain.TrangThaiYeuCau.DeXuatKhac }.Contains(y.TrangThai), "0801-02");
                y.TrangThai = HoTroDuLich.Web.Domain.TrangThaiYeuCau.KhongTiepTuc;
                y.LyDo = i.Reason;
                type = "YeuCauDaRut";
            }
            else if (i.Decision is "KhachDongY" or "KhachKhongDongY")
            {
                Ensure(y.MaTaiKhoan == UserId && y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DeXuatKhac, "0701-05");
                if (i.Decision == "KhachDongY") KiemTraChuaQuaGio(y.NgayBatDau, y.ThoiGianDenDi, s.LoaiDichVu, "Đã qua giờ dùng dịch vụ của đề xuất này nên không đồng ý được nữa. Hãy gửi yêu cầu mới.");
                var available = await ProviderActive(p.MaNhaCungCap) && s.TrangThaiTiepNhan == HoTroDuLich.Web.Domain.TrangThaiTiepNhan.TiepNhan && s.TrangThaiCongBo == HoTroDuLich.Web.Domain.TrangThaiCongBo.DaDuyet;
                y.TrangThai = System.Enum.Parse<HoTroDuLich.Web.Domain.TrangThaiYeuCau>(i.Decision == "KhachDongY" && available ? "DaXacNhan" : "KhongTiepTuc");
                if (!available)
                    y.LyDo = "Nhà cung cấp không còn tiếp nhận yêu cầu mới";
                type = y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan ? "YeuCauDaXacNhan" : "YeuCauKhongTiepTuc";
            }
            else
            {
                Require(p.MaTaiKhoan == UserId, "Không có quyền phản hồi.", 404);
                Ensure(y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.ChoPhanHoi, "0701-05");
                Require(new[] { "DaXacNhan", "TuChoi", "DeXuatKhac" }.Contains(i.Decision), "Quyết định không hợp lệ.", 400);
                if (i.Decision != "TuChoi")
                    await MoDatDichVuAsync(y.MaDichVu);
                if (i.Decision == "DaXacNhan")
                    KiemTraChuaQuaGio(y.NgayBatDau, y.ThoiGianDenDi, s.LoaiDichVu, "Đã qua giờ khách hẹn dùng dịch vụ nên không xác nhận được. Hãy từ chối hoặc đề xuất giờ khác.");
                else
                {
                    // De xuat khac: phan giai thich (Text) cung la ly do; form chi tiet va khung chat chi gui Text.
                    if (i.Decision == "DeXuatKhac" && string.IsNullOrWhiteSpace(i.Reason)) i.Reason = i.Text?.Length > 500 ? i.Text[..500] : i.Text ?? "";
                    Ensure(!string.IsNullOrWhiteSpace(i.Reason), i.Decision == "DeXuatKhac" ? "0701-08" : "0701-06", "Reason");
                    KiemTraLyDo(i.Reason);
                }
                if (i.Decision == "DeXuatKhac")
                {
                    Require(!string.IsNullOrWhiteSpace(i.Text) && i.Text.Length <= 2000, "Vui lòng giải thích điều kiện đề xuất, tối đa 2000 ký tự.", 400);
                    var start = i.Start ?? y.NgayBatDau;
                    var end = i.End ?? y.NgayKetThuc;
                    var people = i.People ?? y.SoNguoi;
                    var quantity = i.Quantity ?? y.SoLuong;
                    var cost = i.Cost ?? y.ChiPhiDuKien;
                    var selections = i.Selections == null ? y.NoiDungLuaChon : NormalizeSelections(i.Selections, "0701-03");
                    var arrival = string.IsNullOrWhiteSpace(i.ArrivalDeparture) ? y.ThoiGianDenDi : GioDat(i.ArrivalDeparture, (await Find<DichVuDuLich>(y.MaDichVu)).LoaiDichVu, false);
                    Ensure(start >= HomNay && (end == null || end >= start) && people is >= 1 and <= 100 && quantity is >= 1 and <= 100 && (cost == null || cost is >= 0 and <= 1000000000) && (arrival?.Length ?? 0) <= 100, "0701-03");
                    KiemTraChuaQuaGio(start, arrival, s.LoaiDichVu, "Giờ đề xuất đã qua. Chọn giờ hoặc ngày sau thời điểm hiện tại.");
                    Ensure(start != y.NgayBatDau || end != y.NgayKetThuc || people != y.SoNguoi || quantity != y.SoLuong || cost != y.ChiPhiDuKien || selections != y.NoiDungLuaChon || arrival != y.ThoiGianDenDi, "0701-07");
                    y.NgayBatDau = start;
                    y.NgayKetThuc = end;
                    y.SoNguoi = people;
                    y.SoLuong = quantity;
                    y.ChiPhiDuKien = cost;
                    y.NoiDungLuaChon = selections;
                    y.ThoiGianDenDi = arrival;
                    y.DieuKienDeXuat = i.Text.Trim();
                }

                y.TrangThai = System.Enum.Parse<HoTroDuLich.Web.Domain.TrangThaiYeuCau>(i.Decision);
                y.LyDo = string.IsNullOrWhiteSpace(i.Reason) ? null : i.Reason;
                type = i.Decision == "DaXacNhan" ? "YeuCauDaXacNhan" : i.Decision == "TuChoi" ? "YeuCauBiTuChoi" : "YeuCauCoDeXuatKhac";
            }

            // Yeu cau thay the khan tu su co: co so xac nhan dau tien nhan don, cac yeu cau cung nhom tu rut (cung giao dich).
            if (y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan)
                await IncidentCaseService.ReplacementConfirmed(db, serviceThongBao, y, Clock.BayGioUtc);
            y.ThoiDiemPhanHoi = Clock.BayGioUtc;
            y.PhienBan++;
            serviceNhatKy.Ghi(i.Decision=="DeXuatKhac"?"DeXuatDieuKien":"PhanHoiDatDichVu", "YeuCauDatDichVu", y.MaYeuCau, before, BookingSnapshot(y), i.Reason);
            serviceThongBao.Tao(UserId == y.MaTaiKhoan ? p.MaTaiKhoan : y.MaTaiKhoan,type,"Yêu cầu #" + y.MaYeuCau + " (" + s.TenDichVu + "): " + BookingUi.Label(y.TrangThai) + (y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaHuy && y.LyDo != null ? " · " + y.LyDo : ""),UserId == y.MaTaiKhoan ? "/nha-cung-cap/yeu-cau/" + y.MaYeuCau : "/yeu-cau/" + y.MaYeuCau);
        });
    }

    public async Task<List<string>> LayHangMucAsync(long id)
    {
        var y = await ChiTietAsync(id);
        var s = await Find<DichVuDuLich>(y.MaDichVu);
        var suffix = " × " + y.SoLuong;
        var main = s.TenDichVu[..Math.Min(s.TenDichVu.Length, 200 - suffix.Length)] + suffix;
        return new[]
        {
            main
        }.Concat((y.NoiDungLuaChon ?? "").Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
    }

    public async Task<Dictionary<long, string>> LayTenDichVuAsync() => await TruyVanYeuCau().Join(db.DichVuDuLich, y => y.MaDichVu, s => s.MaDichVu, (y, s) => new { y.MaYeuCau, s.TenDichVu }).ToDictionaryAsync(x => x.MaYeuCau, x => x.TenDichVu);
    public async Task<string> LayTenDichVuCuaYeuCauAsync(long id)
    {
        var y = await ChiTietAsync(id);
        return (await Find<DichVuDuLich>(y.MaDichVu)).TenDichVu;
    }
}
