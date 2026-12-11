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
public partial class LapKeHoachService(AppDbContext context, IHttpContextAccessor accessor, IWebHostEnvironment environment, IConfiguration configuration, IServiceProvider provider) : NghiepVuService(context, accessor, environment, configuration, provider), ILapKeHoachService
{
    public async Task<List<KeHoachChuyenDi>> DanhSachAsync() => await db.KeHoachChuyenDi.Where(x => x.MaTaiKhoan == UserId).OrderByDescending(x => x.NgayBatDau).ThenByDescending(x => x.MaKeHoach).ToListAsync();
    public async Task<KeHoachChuyenDi> XemKeHoachAsync(long id)
    {
        RoleRequired(Traveler);
        return await db.KeHoachChuyenDi.SingleOrDefaultAsync(x => x.MaKeHoach == id && x.MaTaiKhoan == UserId) ?? throw new BusinessException(MaLoi.TatCa["0201-02"].Message, 404, "0201-02");
    }

    /// <summary>Chu chuyen di hoac thanh vien da chap nhan (chuyen di chung).</summary>
    public async Task<KeHoachChuyenDi> XemKeHoachChungAsync(long id)
    {
        RoleRequired(Traveler);
        return await db.KeHoachChuyenDi.SingleOrDefaultAsync(x => x.MaKeHoach == id && (x.MaTaiKhoan == UserId || db.Set<ThanhVienChuyenDi>().Any(m => m.PlanId == id && m.AccountId == UserId && m.Status == "Accepted"))) ?? throw new BusinessException(MaLoi.TatCa["0201-02"].Message, 404, "0201-02");
    }

    public async Task<List<HoatDongLichTrinh>> LayHoatDong(long id)
    {
        await XemKeHoachChungAsync(id);
        return await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == id).OrderBy(x => x.Ngay).ThenBy(x => x.ThuTu).ThenBy(x => x.MaHoatDong).ToListAsync();
    }

    public async Task<long> CapNhatThongTinAsync(PlanInput i)
    {
        RoleRequired(Traveler);
        Validate(i, "0201-01");
        if (i.Id == 0) await Resolve<TripWorkspaceService>().ValidateSelection(i.ContinueServiceId, i.ContinuePlaceId);
        Dates(i.Start, i.End);
        long id = 0;
        await Execute(async () =>
        {
            KeHoachChuyenDi p;
            if (i.Id == 0)
            {
                Ensure(i.Start >= HomNay, "0201-01", "Start");
                p = new()
                {
                    MaTaiKhoan = UserId,
                    TrangThai = HoTroDuLich.Web.Domain.TrangThaiKeHoach.Nhap
                };
                db.Add(p);
            }
            else
            {
                p = await XemKeHoachAsync(i.Id);
                CheckVersion(p, i.Version, "0201-05");
                Ensure(i.Start >= HomNay || i.Start == p.NgayBatDau, "0201-01", "Start");
                // Don dat con hieu luc phai nam trong ngay di moi: doi ngay yeu cau (hoac huy) truoc, khong de don "treo" ngoai chuyen.
                var outside = (await db.YeuCauDatDichVu.Where(x => x.MaKeHoach == i.Id).ToListAsync())
                    .Where(x => PlanRules.Live(x) && PlanRules.Outside(x, i.Start, i.End)).ToList();
                if (outside.Count > 0)
                {
                    var ids = outside.Select(x => x.MaDichVu).Distinct().ToList();
                    var names = await db.DichVuDuLich.Where(x => ids.Contains(x.MaDichVu)).ToDictionaryAsync(x => x.MaDichVu, x => x.TenDichVu);
                    throw new BusinessException("Ngày đi mới không còn chứa dịch vụ đã đặt: " + string.Join("; ", outside.Select(x => "“" + names[x.MaDichVu] + "” " + x.NgayBatDau.ToString("dd/MM") + (x.NgayKetThuc is DateOnly e && e != x.NgayBatDau ? "–" + e.ToString("dd/MM") : ""))) + ". Hãy gửi đề nghị đổi ngày hoặc hủy các yêu cầu này trước.", 422, "0201-08");
                }
                if (!i.KeepActivities)
                {
                    // Doi ngay di: lich giu nguyen theo "ngay thu may" (Ngay 1 van la Ngay 1), chi chan khi rut ngan lam roi hoat dong ra ngoai.
                    var delta = i.Start.DayNumber - p.NgayBatDau.DayNumber;
                    var acts = await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == i.Id).ToListAsync();
                    if (delta != 0) foreach (var a in acts) a.Ngay = a.Ngay.AddDays(delta);
                    Ensure(!acts.Any(x => x.Ngay < i.Start || x.Ngay > i.End), "0201-07");
                }
                await VeBanNhapAsync(p);
            }

            p.TenKeHoach = i.Name.Trim();
            p.NoiDen = i.Destination.Trim();
            p.NgayBatDau = i.Start;
            p.NgayKetThuc = i.End;
            p.NganSachDuKien = i.Budget;
            p.ThoiDiemCapNhat = Clock.BayGioUtc;
            await db.SaveChangesAsync();
            id = p.MaKeHoach;
        });
        return id;
    }

    public async Task ChapNhanAsync(CommandInput i)
    {
        RoleRequired(Traveler);
        await Execute(async () =>
        {
            var p = await XemKeHoachAsync(i.Id);
            CheckVersion(p, i.Version, "0201-05");
            Require(new[] { "Nhap", "DaChapNhan" }.Contains(i.Decision), "Trạng thái kế hoạch không hợp lệ.", 400);
            Require(p.TrangThai.ToString() != i.Decision, "Kế hoạch đã ở trạng thái này. Vui lòng tải lại.", 409);
            if (i.Decision == "DaChapNhan")
            {
                Require(p.NgayKetThuc >= HomNay, "Chuyến đi đã qua, không cần xác nhận lịch trình.", 422);
                var acts = await db.HoatDongLichTrinh.AsNoTracking().Where(x => x.MaKeHoach == p.MaKeHoach).ToListAsync();
                Require(acts.Count > 0 || await db.YeuCauDatDichVu.AnyAsync(x => x.MaKeHoach == p.MaKeHoach), "Lịch trình chưa có hoạt động nào để xác nhận.", 422);
                var issues = await Resolve<PlanCheckService>().Issues(p, acts);
                var hard = issues.Where(x => x.Hard).ToList();
                Require(hard.Count == 0, "Chưa xác nhận được lịch trình: " + string.Join(" ", hard.Take(4).Select(x => x.Text)) + (hard.Count > 4 ? " (và " + (hard.Count - 4) + " vấn đề khác)" : ""), 422);
                // Luu y (dem chua co cho o, ngay trong, gio dong cua, vuot ngan sach, don chua xac nhan): chu chuyen da xem va dong y van chot.
                Require(issues.Count == 0 || i.Agree == true, "Lịch trình còn " + issues.Count + " điều cần xem: " + string.Join(" ", issues.Take(4).Select(x => x.Text)), 422);
            }
            p.TrangThai = System.Enum.Parse<HoTroDuLich.Web.Domain.TrangThaiKeHoach>(i.Decision);
            p.ThoiDiemCapNhat = Clock.BayGioUtc;
        });
    }

    public async Task ThemHoatDongAsync(ActivityInput i)
    {
        RoleRequired(Traveler);
        Validate(i, "0201-01");
        await Execute(async () =>
        {
            var p = await XemKeHoachChungAsync(i.PlanId);
            CheckVersion(p, i.Version, "0201-05");
            Ensure(i.Date >= p.NgayBatDau && i.Date <= p.NgayKetThuc, "0201-03", "Date");
            Require(i.PlaceId == null || i.ServiceId == null, "Chỉ chọn một địa điểm hoặc dịch vụ.", 400);
            if (i.ServiceId != null)
                Ensure(await PublicServices().AnyAsync(x => x.MaDichVu == i.ServiceId), "0201-04");
            if (i.PlaceId != null)
                Ensure(await db.DiaDiemDuLich.AnyAsync(x => x.MaDiaDiem == i.PlaceId && x.DangHienThi), "0201-04");
            HoatDongLichTrinh a;
            if (i.Id == 0)
            {
                a = new()
                {
                    MaKeHoach = i.PlanId
                };
                db.Add(a);
            }
            else
                a = await db.HoatDongLichTrinh.SingleOrDefaultAsync(x => x.MaHoatDong == i.Id && x.MaKeHoach == i.PlanId) ?? throw new BusinessException("Không tìm thấy hoạt động.", 404);
            var rescheduled=i.Id!=0&&(a.Ngay!=i.Date||a.Gio!=i.Time||a.NoiDung!=i.Content.Trim()||a.MaDichVu!=i.ServiceId||a.MaDiaDiem!=i.PlaceId);
            if (i.Id == 0 || a.Ngay != i.Date)
                a.ThuTu = (await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == i.PlanId && x.Ngay == i.Date).MaxAsync(x => (int? )x.ThuTu) ?? 0) + 1;
            a.Ngay = i.Date;
            a.Gio = i.Time;
            a.NoiDung = i.Content.Trim();
            a.ChiPhiDuKien = i.Cost;
            a.MaDichVu = i.ServiceId;
            a.MaDiaDiem = i.PlaceId;
            if(i.UpdateTiming||i.DurationMinutes!=null||i.TravelMinutes!=null){a.ThoiLuongPhut=i.DurationMinutes;a.DiChuyenTruocPhut=i.TravelMinutes;}
            if(i.SetPoint)
            {
                var free=i.ServiceId==null&&i.PlaceId==null;
                var ok=free&&i.Lat is >=5 and <=24&&i.Lng is >=101.5 and <=118.5;
                a.ViDo=ok?Math.Round((decimal)i.Lat!.Value,6):null;a.KinhDo=ok?Math.Round((decimal)i.Lng!.Value,6):null;
                // Hang muc khong gan dich vu (tu nhap hoac dia diem) giu nhom, ke ca Luu tru: de nhan ra cho o va tinh dem.
                a.NhomHoatDong=i.ServiceId==null&&i.Group!=null&&ServiceKinds.Groups.Any(g=>g.Key==i.Group)?i.Group:null;
            }
            if(rescheduled){a.HoanThanhLuc=null;a.BoQuaLuc=null;}
            await VeBanNhapAsync(p);
            p.ThoiDiemCapNhat = Clock.BayGioUtc;
        });
    }

    public async Task SapXepHoatDongAsync(CommandInput i)
    {
        await Execute(async () =>
        {
            var a = await Find<HoatDongLichTrinh>(i.Id);
            var p = await XemKeHoachChungAsync(a.MaKeHoach);
            CheckVersion(p, i.Version, "0201-05");
            var items = await db.HoatDongLichTrinh.Where(x => x.MaKeHoach == p.MaKeHoach && x.Ngay == a.Ngay).OrderBy(x => x.ThuTu).ThenBy(x => x.MaHoatDong).ToListAsync();
            var index = items.IndexOf(a);
            var target = i.Decision == "Len" ? index - 1 : index + 1;
            Require(target >= 0 && target < items.Count, "Hoạt động đã ở đầu hoặc cuối ngày.", 422);
            (items[index], items[target]) = (items[target], items[index]);
            for (var n = 0; n < items.Count; n++)
                items[n].ThuTu = n + 1;
            await VeBanNhapAsync(p);
            p.ThoiDiemCapNhat = Clock.BayGioUtc;
        });
    }

    public async Task XoaHoatDongAsync(CommandInput i)
    {
        await Execute(async () =>
        {
            var a = await Find<HoatDongLichTrinh>(i.Id);
            var p = await XemKeHoachChungAsync(a.MaKeHoach);
            CheckVersion(p, i.Version, "0201-05");
            Ensure(!await db.TinhHuongHoatDong.AnyAsync(x => x.MaHoatDong == i.Id), "0201-06");
            db.Remove(a);
            await VeBanNhapAsync(p);
            p.ThoiDiemCapNhat = Clock.BayGioUtc;
        });
    }

    /// <summary>
    /// Lich da xac nhan bi sua thi ve ban nhap de chot lai. Nguoi sua khong phai chu chuyen: bao chu chuyen (mot lan, luc lich chuyen ve ban nhap).
    /// </summary>
    async Task VeBanNhapAsync(KeHoachChuyenDi p)
    {
        if (p.TrangThai == HoTroDuLich.Web.Domain.TrangThaiKeHoach.DaChapNhan && p.MaTaiKhoan != UserId)
        {
            var who = await db.HoSoNguoiDung.Where(x => x.MaTaiKhoan == UserId).Select(x => x.TenHienThi).FirstOrDefaultAsync() ?? "Một thành viên";
            Resolve<IThongBaoService>().Tao(p.MaTaiKhoan, "LichTrinhDaSua", who + " vừa sửa lịch trình đã xác nhận của “" + p.TenKeHoach + "”. Lịch trở về bản nháp: xem lại rồi xác nhận lại.", "/Plans/Detail/" + p.MaKeHoach);
        }
        p.TrangThai = HoTroDuLich.Web.Domain.TrangThaiKeHoach.Nhap;
    }

    /// <summary>Đặc tả 4.225 kiemTraNganSach: đúng khi tổng chi phí dự kiến của các hoạt động vượt ngân sách dự kiến (chỉ để cảnh báo, không chặn lưu).</summary>
    public static bool VuotNganSach(decimal? nganSach, IEnumerable<HoatDongLichTrinh> hoatDong) => nganSach is decimal n && hoatDong.Sum(x => x.ChiPhiDuKien ?? 0) > n;
    /// <summary>Vuot ngan sach theo tam tinh thuc: don con hieu luc (gia that) + hoat dong chua co don.</summary>
    public static bool VuotNganSach(decimal? nganSach, IEnumerable<HoatDongLichTrinh> hoatDong, IEnumerable<YeuCauDatDichVu> donDat) => nganSach is decimal n && PlanRules.Estimate(hoatDong, donDat) > n;
    public async Task<bool> KiemTraNganSachAsync(long maKeHoach)
    {
        var k = await XemKeHoachAsync(maKeHoach);
        return VuotNganSach(k.NganSachDuKien, await db.HoatDongLichTrinh.AsNoTracking().Where(x => x.MaKeHoach == maKeHoach).ToListAsync());
    }
}
