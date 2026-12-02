using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed class JourneyService(AppDbContext db,TravelService travel,TripWorkspaceService trips,IDongHo clock)
{
    public static List<ScheduleWarning> Warnings(IEnumerable<HoatDongLichTrinh> activities)
    {
        var result=new List<ScheduleWarning>();
        DateTime? latestEnd=null;
        HoatDongLichTrinh? blocking=null;
        foreach(var activity in activities.OrderBy(x=>x.Ngay).ThenBy(x=>x.ThuTu).ThenBy(x=>x.MaHoatDong))
        {
            if(activity.Gio is not TimeOnly time)continue;
            var start=activity.Ngay.ToDateTime(time);
            if(latestEnd is DateTime end&&start<end.AddMinutes(activity.DiChuyenTruocPhut??0))
                result.Add(new(activity.MaHoatDong,$"{activity.NoiDung}: giờ bắt đầu chưa đủ khoảng trống sau “{blocking!.NoiDung}” và thời gian di chuyển đã nhập."));
            if(activity.ThoiLuongPhut is int duration)
            {
                var finish=start.AddMinutes(duration);
                if(latestEnd==null||finish>latestEnd){latestEnd=finish;blocking=activity;}
            }
        }
        return result;
    }
    public async Task<TripDayPage> Day(long planId,DateOnly? date=null)
    {
        var trip=await trips.Open(planId).HoacLoi(MaLoi.TatCa["0201-02"].Message,"0201-02");var today=clock.HomNay;var day=date??(today<trip.Plan.NgayBatDau?trip.Plan.NgayBatDau:today>trip.Plan.NgayKetThuc?trip.Plan.NgayKetThuc:today);
        travel.Require(day==clock.HomNay||day>=trip.Plan.NgayBatDau&&day<=trip.Plan.NgayKetThuc,"Chọn ngày trong chuyến đi.",400);
        var progress=await db.Set<TripProgress>().AsNoTracking().FirstOrDefaultAsync(p=>p.PlanId==planId);
        var origin=await db.Set<TripRoutePoints>().AsNoTracking().Where(p=>p.PlanId==planId).Select(p=>p.StartName).FirstOrDefaultAsync();
        var prepTotal=await db.MucChuanBi.CountAsync(m=>m.MaKeHoach==planId);
        var prepLeft=prepTotal==0?0:await db.MucChuanBi.CountAsync(m=>m.MaKeHoach==planId&&!m.DaHoanThanh);
        var spent=await db.KhoanChiChuyenDi.Where(k=>k.MaKeHoach==planId).SumAsync(k=>(decimal?)k.SoTien)??0;
        return new(trip,day,trip.Activities.Where(x=>x.Ngay==day).OrderBy(x=>x.Gio==null).ThenBy(x=>x.Gio).ThenBy(x=>x.ThuTu).ToList() /* đặc tả 4.313: sắp theo Gio, ThuTu */,Warnings(trip.Activities).Where(x=>trip.Activities.Any(a=>a.MaHoatDong==x.ActivityId&&a.Ngay==day)).ToList(),progress,trip.Plan.MaTaiKhoan==travel.UserId,origin,prepTotal,prepLeft,spent);
    }
    public async Task Complete(long planId,CommandInput input)
    {
        travel.RoleRequired(TravelService.Traveler);
        await travel.Execute(async()=>
        {
            var plan=await travel.SharedPlan(planId);travel.CheckVersion(plan,input.Version);
            var activity=await db.HoatDongLichTrinh.SingleOrDefaultAsync(x=>x.MaHoatDong==input.Id&&x.MaKeHoach==planId)??throw new BusinessException("Không tìm thấy hoạt động trong chuyến đi.",404);
            travel.Require(input.Decision is "Done" or "Undo" or "Skip","Thao tác không hợp lệ.",400);
            travel.Require(activity.Ngay<=clock.HomNay,"Chỉ đánh dấu hoạt động của hôm nay hoặc ngày đã qua.");
            activity.HoanThanhLuc=input.Decision=="Done"?clock.BayGioUtc:null;
            activity.BoQuaLuc=input.Decision=="Skip"?clock.BayGioUtc:null;
            // Quen bam Khoi hanh: danh dau da di mot diem trong thoi gian chuyen di thi coi nhu da khoi hanh.
            if(input.Decision is "Done" or "Skip"&&clock.HomNay>=plan.NgayBatDau&&clock.HomNay<=plan.NgayKetThuc)
            {
                var row=await db.Set<TripProgress>().FirstOrDefaultAsync(p=>p.PlanId==planId);
                if(row==null){row=new TripProgress{PlanId=planId};db.Add(row);}
                if(row.DepartedAt==null&&row.FinishedAt==null){row.DepartedAt=clock.BayGioUtc;travel.Audit("KhoiHanh","KeHoachChuyenDi",planId,null,"AutoDepart");}
            }
            // Completion is independent of the FullText draft/confirmed plan state.
            plan.ThoiDiemCapNhat=clock.BayGioUtc;db.Entry(plan).Property(x=>x.ThoiDiemCapNhat).IsModified=true;
            travel.Audit("TienDoHoatDong","HoatDongLichTrinh",activity.MaHoatDong,null,input.Decision);
        });
    }
    /// <summary>Chu chuyen di bam Khoi hanh: ghi lai luc di. Cho phep tu 1 ngay truoc ngay di den het ngay ket thuc.</summary>
    public async Task Depart(long planId)
    {
        travel.RoleRequired(TravelService.Traveler);
        await travel.Execute(async()=>
        {
            var plan=await travel.OwnPlan(planId);
            travel.Require(plan.MaTaiKhoan==travel.UserId,"Chỉ chủ chuyến đi mới khởi hành được.",403);
            travel.Require(clock.HomNay>=plan.NgayBatDau.AddDays(-1)&&clock.HomNay<=plan.NgayKetThuc,"Chỉ khởi hành được từ một ngày trước ngày đi đến hết ngày kết thúc của chuyến.",409);
            var row=await db.Set<TripProgress>().FirstOrDefaultAsync(p=>p.PlanId==planId);
            travel.Require(row?.DepartedAt==null,"Chuyến đi đã khởi hành rồi.",409);
            if(row==null){row=new TripProgress{PlanId=planId};db.Add(row);}
            row.DepartedAt=clock.BayGioUtc;
            travel.Audit("KhoiHanh","KeHoachChuyenDi",planId,null,"Depart");
        });
    }
    /// <summary>Bam nham Khoi hanh: dua ve chua khoi hanh, chi khi chua danh dau diem nao tu luc khoi hanh.</summary>
    public async Task UndoDepart(long planId)
    {
        travel.RoleRequired(TravelService.Traveler);
        await travel.Execute(async()=>
        {
            var plan=await travel.OwnPlan(planId);
            travel.Require(plan.MaTaiKhoan==travel.UserId,"Chỉ chủ chuyến đi mới hủy khởi hành được.",403);
            var row=await db.Set<TripProgress>().FirstOrDefaultAsync(p=>p.PlanId==planId);
            travel.Require(row?.DepartedAt!=null&&row.FinishedAt==null,"Chuyến đi chưa khởi hành hoặc đã kết thúc.",409);
            var since=row!.DepartedAt!.Value;
            travel.Require(!await db.HoatDongLichTrinh.AnyAsync(a=>a.MaKeHoach==planId&&(a.HoanThanhLuc>=since||a.BoQuaLuc>=since)),"Bạn đã đánh dấu điểm dừng sau khi khởi hành nên không hủy khởi hành được.",409);
            row.DepartedAt=null;
            travel.Audit("HuyKhoiHanh","KeHoachChuyenDi",planId,null,"UndoDepart");
        });
    }
    /// <summary>Bam nham Ket thuc: mo lai chuyen di, chi khi chua qua ngay ket thuc.</summary>
    public async Task Reopen(long planId)
    {
        travel.RoleRequired(TravelService.Traveler);
        await travel.Execute(async()=>
        {
            var plan=await travel.OwnPlan(planId);
            travel.Require(plan.MaTaiKhoan==travel.UserId,"Chỉ chủ chuyến đi mới mở lại được chuyến.",403);
            travel.Require(clock.HomNay<=plan.NgayKetThuc,"Chuyến đi đã qua ngày kết thúc nên không mở lại được.",409);
            var row=await db.Set<TripProgress>().FirstOrDefaultAsync(p=>p.PlanId==planId);
            travel.Require(row?.FinishedAt!=null,"Chuyến đi chưa kết thúc.",409);
            row!.FinishedAt=null;row.DepartedAt??=clock.BayGioUtc;
            travel.Audit("MoLaiChuyen","KeHoachChuyenDi",planId,null,"Reopen");
        });
    }
    /// <summary>Ket thuc chuyen di: sau khi da khoi hanh, hoac tu ngay di tro di (quen bam Khoi hanh van tong ket duoc).</summary>
    public async Task Finish(long planId)
    {
        travel.RoleRequired(TravelService.Traveler);
        await travel.Execute(async()=>
        {
            var plan=await travel.OwnPlan(planId);
            travel.Require(plan.MaTaiKhoan==travel.UserId,"Chỉ chủ chuyến đi mới kết thúc được chuyến.",403);
            var row=await db.Set<TripProgress>().FirstOrDefaultAsync(p=>p.PlanId==planId);
            travel.Require(row?.DepartedAt!=null||clock.HomNay>=plan.NgayBatDau,"Chuyến đi chưa bắt đầu.",409);
            travel.Require(row?.FinishedAt==null,"Chuyến đi đã kết thúc rồi.",409);
            if(row==null){row=new TripProgress{PlanId=planId};db.Add(row);}
            row.FinishedAt=clock.BayGioUtc;
            travel.Audit("KetThucChuyen","KeHoachChuyenDi",planId,null,"Finish");
            await Task.CompletedTask;
        });
    }
    public async Task<SharedTrip> Snapshot(long planId,bool budget,bool services)
    {
        var trip=await trips.Open(planId).HoacLoi(MaLoi.TatCa["0201-02"].Message,"0201-02");var p=trip.Plan;
        return new(p.TenKeHoach,p.NoiDen,p.NgayBatDau,p.NgayKetThuc,
            trip.Activities.Select(x=>new SharedActivity(x.Ngay,x.Gio?.ToString("HH:mm"),x.NoiDung,x.ThoiLuongPhut,x.DiChuyenTruocPhut)).ToList(),budget,budget?p.NganSachDuKien:null,services,
            services?trip.Bookings.Select(x=>new SharedBooking(trip.ServiceNames[x.MaDichVu],x.NgayBatDau,x.NgayKetThuc,Labels.Status(x.TrangThai.ToString()))).ToList():[],clock.BayGioUtc);
    }
    public async Task<ShareTripPage> Shares(long planId,ShareTripInput? input=null)
    {
        var p=await travel.OwnPlan(planId);
        return new(p,await db.ChiaSeChuyenDi.Where(x=>x.MaKeHoach==planId).OrderByDescending(x=>x.ThoiDiemTao).ThenByDescending(x=>x.MaChiaSe).ToListAsync(),input??new(){PlanId=planId});
    }
    private static string Hash(string token)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    public async Task<string> CreateShare(ShareTripInput input)
    {
        travel.RoleRequired(TravelService.Traveler);
        travel.Require(input.Days is >=1 and <=30,"Chọn thời hạn từ 1 đến 30 ngày.",400);
        if(!input.AgreeToShare)throw new BusinessException("Xác nhận nội dung trước khi tạo liên kết chia sẻ.",422,field:"AgreeToShare");
        var token=WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        await travel.Execute(async()=>
        {
            var snapshot=await Snapshot(input.PlanId,input.IncludeBudget,input.IncludeServices);
            travel.Require(await db.ChiaSeChuyenDi.CountAsync(x=>x.MaKeHoach==input.PlanId&&!x.DaThuHoi&&x.HanSuDung>clock.BayGioUtc)<20,"Chuyến đi đã có 20 liên kết còn hiệu lực. Thu hồi liên kết cũ trước khi tạo thêm.");
            var json=JsonSerializer.Serialize(snapshot);travel.Require(json.Length<=256000,"Lịch trình quá dài để chia sẻ. Hãy rút gọn trước khi tạo liên kết.");
            var entry=new ChiaSeChuyenDi{MaKeHoach=input.PlanId,TokenHash=Hash(token),SnapshotJson=json,ChiaSeNganSach=input.IncludeBudget,ChiaSeDichVu=input.IncludeServices,ThoiDiemTao=clock.BayGioUtc,HanSuDung=clock.BayGioUtc.AddDays(input.Days)};
            db.Add(entry);await db.SaveChangesAsync();travel.Audit("TaoChiaSeChuyenDi","ChiaSeChuyenDi",entry.MaChiaSe,null,"Tạo bản chia sẻ "+input.Days+" ngày");
        });
        return "/s/"+token;
    }
    public async Task Revoke(long planId,CommandInput input)
    {
        await travel.Execute(async()=>
        {
            await travel.OwnPlan(planId);
            var entry=await db.ChiaSeChuyenDi.SingleOrDefaultAsync(x=>x.MaChiaSe==input.Id&&x.MaKeHoach==planId)??throw new BusinessException("Không tìm thấy liên kết chia sẻ.",404);
            travel.CheckVersion(entry,input.Version);entry.DaThuHoi=true;travel.Audit("ThuHoiChiaSeChuyenDi","ChiaSeChuyenDi",entry.MaChiaSe,null,"DaThuHoi");
        });
    }
    public async Task<SharedTrip> PublicShare(string token)
    {
        if(token.Length!=43||token.Any(c=>!(char.IsAsciiLetterOrDigit(c)||c is '-' or '_')))throw new BusinessException("Liên kết không còn khả dụng.",404);
        var hash=Hash(token);
        var entry=await (from share in db.ChiaSeChuyenDi.AsNoTracking() join plan in db.KeHoachChuyenDi on share.MaKeHoach equals plan.MaKeHoach join account in db.TaiKhoan on plan.MaTaiKhoan equals account.MaTaiKhoan
            where share.TokenHash==hash&&!share.DaThuHoi&&share.HanSuDung>clock.BayGioUtc&&account.TrangThai==TrangThaiTaiKhoan.HoatDong select share).SingleOrDefaultAsync()??throw new BusinessException("Liên kết không còn khả dụng.",404);
        return JsonSerializer.Deserialize<SharedTrip>(entry.SnapshotJson)??throw new BusinessException("Liên kết không còn khả dụng.",404);
    }
}
