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
public partial class DieuChinhDichVuService(AppDbContext context, IHttpContextAccessor accessor, IWebHostEnvironment environment, IConfiguration configuration, IServiceProvider provider, IDatDichVuService serviceDatDichVu, IThongBaoService serviceThongBao) : NghiepVuService(context, accessor, environment, configuration, provider), IDieuChinhDichVuService
{
    public async Task SuaYeuCauAsync(BookingInput i)
    {
        RoleRequired(Traveler);
        // Yeu cau da xac nhan: khong sua thang. Gui de nghi doi; don giu nguyen dieu kien da xac nhan cho toi khi co so chap nhan
        // (co so tu choi thi khach van giu cho cu, khong mat don).
        var current = await db.YeuCauDatDichVu.AsNoTracking().SingleOrDefaultAsync(x => x.MaYeuCau == i.Id);
        if (current?.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan)
        {
            await GuiDeNghiAsync(new ChangeInput
            {
                Id = i.Id, Version = i.Version, SubmissionId = i.SubmissionId, Kind = "ThayDoi",
                Start = i.Start, End = i.End, People = i.People, Quantity = i.Quantity,
                Time = PlanRules.ParseTime(i.ArrivalDeparture)?.ToString("HH:mm") == PlanRules.ParseTime(current.ThoiGianDenDi)?.ToString("HH:mm") ? null : i.ArrivalDeparture,
                Reason = "Khách xin đổi ngày, giờ hoặc số người của yêu cầu đã xác nhận."
            });
            return;
        }
        await serviceDatDichVu.DienCoSoMacDinhAsync(i);
        serviceDatDichVu.KiemTraDuLieu(i);
        await Execute(async () =>
        {
            var y = await serviceDatDichVu.ChiTietAsync(i.Id);
            // Chi sua thang khi co so chua tra loi.
            Ensure(y.MaTaiKhoan == UserId && y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.ChoPhanHoi, "0801-02");
            CheckVersion(y, i.Version, "0801-03");
            y.NgayBatDau = i.Start;
            y.NgayKetThuc = i.End;
            var kind = (await Find<DichVuDuLich>(y.MaDichVu)).LoaiDichVu;
            y.ThoiGianDenDi = GioDat(i.ArrivalDeparture, kind, true);
            KiemTraChuaQuaGio(y.NgayBatDau, y.ThoiGianDenDi, kind);
            y.SoNguoi = i.People;
            y.SoLuong = i.Quantity;
            y.NoiDungLuaChon = i.Selections;
            y.GhiChu = i.Notes;
            y.ChiPhiDuKien = i.Cost;
            y.PhienBan++;
            var s = await Find<DichVuDuLich>(y.MaDichVu);
            var p = await Find<NhaCungCapDichVu>(s.MaNhaCungCap);
            serviceThongBao.Tao(p.MaTaiKhoan,"YeuCauDaSua","Khách vừa sửa yêu cầu #" + y.MaYeuCau + " (" + s.TenDichVu + "), cần xác nhận lại","/nha-cung-cap/yeu-cau/" + y.MaYeuCau);
        });
    }

    public async Task<List<DeNghiDieuChinhDichVu>> LayLichSuAsync(long id)
    {
        await serviceDatDichVu.ChiTietAsync(id);
        return await db.DeNghiDieuChinhDichVu.Where(x => x.MaYeuCau == id).OrderByDescending(x => x.ThoiDiemGui).ThenByDescending(x => x.MaDeNghi).ToListAsync();
    }

    /// <summary>Đặc tả 4.378 timTheoLuotGui: đề nghị điều chỉnh của chính khách đang đăng nhập có mã lượt gửi này.</summary>
    public Task<DeNghiDieuChinhDichVu?> TimLuotGuiAsync(Guid luotGui) => db.DeNghiDieuChinhDichVu.AsNoTracking().FirstOrDefaultAsync(x => x.MaLuotGui == luotGui && db.YeuCauDatDichVu.Any(y => y.MaYeuCau == x.MaYeuCau && y.MaTaiKhoan == UserId));
    public async Task GuiDeNghiAsync(ChangeInput i)
    {
        RoleRequired(Traveler);
        if (i.SubmissionId is Guid g && await TimLuotGuiAsync(g) != null) return;
        Ensure(!string.IsNullOrWhiteSpace(i.Reason) && i.Reason.Length <= 500, "0801-05", "Reason");
        Validate(i, "0801-05");
        Require(new[] { "ThayDoi", "Huy" }.Contains(i.Kind), "Loại đề nghị không hợp lệ.", 400);
        await Execute(async () =>
        {
            var y = await serviceDatDichVu.ChiTietAsync(i.Id);
            Ensure(y.MaTaiKhoan == UserId, "0801-01");
            CheckVersion(y, i.Version, "0801-03");
            await CheckChangeable(y);
            Ensure(!await db.DeNghiDieuChinhDichVu.AnyAsync(x => x.MaYeuCau == i.Id && new HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh[] { HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.ChoPhanHoi, HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.DeXuatKhac }.Contains(x.TrangThai)), "0801-04");
            if (i.Kind == "ThayDoi")
            {
                ValidateChange(y, i.Start, i.End, i.People, i.Quantity, i.Terms);
                i.Time = string.IsNullOrWhiteSpace(i.Time) ? null : GioDat(i.Time, (await Find<DichVuDuLich>(y.MaDichVu)).LoaiDichVu, false);
                if (i.Time == y.ThoiGianDenDi) i.Time = null;
                if (i.Time != null || i.Start != null) KiemTraChuaQuaGio(i.Start ?? y.NgayBatDau, i.Time ?? y.ThoiGianDenDi, (await Find<DichVuDuLich>(y.MaDichVu)).LoaiDichVu, "Ngày giờ mới đã qua. Chọn thời điểm sau bây giờ.");
                Ensure((i.Time != null) || (i.Start != null && i.Start != y.NgayBatDau) || (i.End != null && i.End != y.NgayKetThuc) || (i.People != null && i.People != y.SoNguoi) || (i.Quantity != null && i.Quantity != y.SoLuong) || (!string.IsNullOrWhiteSpace(i.Terms) && i.Terms != y.DieuKienDeXuat), "0801-05");
                // Yeu cau dang gan voi chuyen di: ngay moi phai nam trong ngay di (muon doi ra ngoai thi doi ngay chuyen truoc).
                if (y.MaKeHoach is long planId && (i.Start != null || i.End != null))
                {
                    var plan = await db.KeHoachChuyenDi.AsNoTracking().SingleAsync(x => x.MaKeHoach == planId);
                    var from = i.Start ?? y.NgayBatDau; var to = i.End ?? y.NgayKetThuc;
                    Require(!PlanRules.Outside(from, to, plan.NgayBatDau, plan.NgayKetThuc), $"Ngày mới nằm ngoài chuyến “{plan.TenKeHoach}” ({plan.NgayBatDau:dd/MM} – {plan.NgayKetThuc:dd/MM}). Đổi ngày chuyến đi trước hoặc bỏ gắn yêu cầu khỏi chuyến.", 422);
                }
            }

            db.Add(new DeNghiDieuChinhDichVu { MaLuotGui = i.SubmissionId, MaYeuCau = i.Id, LoaiDeNghi = System.Enum.Parse<HoTroDuLich.Web.Domain.LoaiDeNghi>(i.Kind), DieuKienCu = BookingSnapshot(y), NgayBatDauMoi = i.Kind == "ThayDoi" ? i.Start : null, NgayKetThucMoi = i.Kind == "ThayDoi" ? i.End : null, SoNguoiMoi = i.Kind == "ThayDoi" ? i.People : null, SoLuongMoi = i.Kind == "ThayDoi" ? i.Quantity : null, GioMoi = i.Kind == "ThayDoi" ? i.Time : null, DieuKienMoi = i.Kind == "ThayDoi" ? i.Terms : null, LyDo = i.Reason.Trim(), TrangThai = HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.ChoPhanHoi });
            var s = await Find<DichVuDuLich>(y.MaDichVu);
            var p = await Find<NhaCungCapDichVu>(s.MaNhaCungCap);
            serviceThongBao.Tao(p.MaTaiKhoan,"DeNghiDieuChinhMoi","Khách đề nghị " + (i.Kind == "Huy" ? "hủy" : "điều chỉnh") + " yêu cầu #" + i.Id,"/Bookings/Detail/" + i.Id);
        });
    }

    public async Task PhanHoiAsync(CommandInput i)
    {
        var customer = new[]
        {
            "DaRut",
            "KhachDongY"
        }.Contains(i.Decision);
        RoleRequired(customer ? Traveler : ProviderRole);
        await Execute(async () =>
        {
            var d = await Find<DeNghiDieuChinhDichVu>(i.Id);
            var y = await serviceDatDichVu.ChiTietAsync(d.MaYeuCau);
            CheckVersion(d, i.Version, "0801-06");
            Ensure(y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan, "0801-06");
            var s = await Find<DichVuDuLich>(y.MaDichVu);
            var p = await Find<NhaCungCapDichVu>(s.MaNhaCungCap);
            if (customer)
            {
                Ensure(y.MaTaiKhoan == UserId, "0801-01");
                if (i.Decision == "DaRut")
                {
                    Ensure(new HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh[] { HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.ChoPhanHoi, HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.DeXuatKhac }.Contains(d.TrangThai), "0801-06");
                    d.TrangThai = HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.DaRut;
                }
                else
                {
                    Ensure(d.TrangThai == HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.DeXuatKhac, "0801-06");
                    ApplyChange(y, d);
                    d.TrangThai = HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.ChapNhan;
                }
            }
            else
            {
                Ensure(p.MaTaiKhoan == UserId, "0801-01");
                Ensure(d.TrangThai == HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.ChoPhanHoi, "0801-06");
                Require(new[] { "ChapNhan", "TuChoi", "DeXuatKhac" }.Contains(i.Decision), "Quyết định không hợp lệ.", 400);
                if (i.Decision == "TuChoi")
                    Ensure(!string.IsNullOrWhiteSpace(i.Reason), "0801-07", "Reason");
                if (i.Decision == "DeXuatKhac")
                {
                    Ensure(d.LoaiDeNghi == HoTroDuLich.Web.Domain.LoaiDeNghi.ThayDoi && !string.IsNullOrWhiteSpace(i.Text) && i.Text.Length <= 2000, "0801-05");
                    ValidateChange(y, i.Start, i.End, i.People, i.Quantity, i.Text);
                    d.NgayBatDauMoi = i.Start ?? d.NgayBatDauMoi;
                    d.NgayKetThucMoi = i.End ?? d.NgayKetThucMoi;
                    d.SoNguoiMoi = i.People ?? d.SoNguoiMoi;
                    d.SoLuongMoi = i.Quantity ?? d.SoLuongMoi;
                    ValidateChange(y, d.NgayBatDauMoi, d.NgayKetThucMoi, d.SoNguoiMoi, d.SoLuongMoi, i.Text);
                    d.DieuKienDeXuat = i.Text.Trim();
                }

                if (i.Decision == "ChapNhan")
                    ApplyChange(y, d);
                d.TrangThai = System.Enum.Parse<HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh>(i.Decision);
                d.QuyetDinh = string.IsNullOrWhiteSpace(i.Reason) ? null : i.Reason;
            }

            // Chap nhan doi ngay/gio ma thoi diem moi da qua: khong ap dung.
            if (d.TrangThai == HoTroDuLich.Web.Domain.TrangThaiDeNghiDieuChinh.ChapNhan && d.LoaiDeNghi == HoTroDuLich.Web.Domain.LoaiDeNghi.ThayDoi && (d.GioMoi != null || d.NgayBatDauMoi != null))
                KiemTraChuaQuaGio(y.NgayBatDau, y.ThoiGianDenDi, s.LoaiDichVu, "Ngày giờ mới của đề nghị đã qua nên không áp dụng được nữa.");
            d.ThoiDiemPhanHoi = Clock.BayGioUtc;
            serviceThongBao.Tao(customer ? p.MaTaiKhoan : y.MaTaiKhoan,d.TrangThai==TrangThaiDeNghiDieuChinh.ChapNhan?"DeNghiDieuChinhDuocChapNhan":d.TrangThai==TrangThaiDeNghiDieuChinh.TuChoi?"DeNghiDieuChinhBiTuChoi":d.TrangThai==TrangThaiDeNghiDieuChinh.DeXuatKhac?"DeNghiDieuChinhCoDeXuatKhac":"DeNghiDieuChinhDaRut","Yêu cầu #" + y.MaYeuCau + ": đề nghị điều chỉnh " + Labels.Status((d.TrangThai).ToString()).ToLowerInvariant(),"/Bookings/Detail/" + y.MaYeuCau);
        });
    }

    public async Task<List<YeuCauDatDichVu>> DanhSachAsync()
    {
        RoleRequired(Traveler, ProviderRole);
        return await serviceDatDichVu.TruyVanYeuCau().Where(y => y.TrangThai == HoTroDuLich.Web.Domain.TrangThaiYeuCau.DaXacNhan || db.DeNghiDieuChinhDichVu.Any(d => d.MaYeuCau == y.MaYeuCau)).OrderByDescending(y => y.ThoiDiemGui).ThenByDescending(y => y.MaYeuCau).ToListAsync();
    }
}

