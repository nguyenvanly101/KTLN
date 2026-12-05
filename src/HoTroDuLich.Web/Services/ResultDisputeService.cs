using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record ResultDisputeRow(YeuCauDatDichVu Booking,string Service,string Provider,string Traveler);

/// <summary>
/// Khiếu nại kết quả cơ sở ghi trên yêu cầu: cơ sở bấm "Đã phục vụ" hoặc "Khách không đến" mà khách không đồng ý
/// (ví dụ khách đã tới nhưng bị ghi không đến) thì khách chuyển quản trị viên; quản trị viên kết luận một lần, là kết quả cuối.
/// </summary>
public sealed class ResultDisputeService(AppDbContext context,IHttpContextAccessor accessor,IWebHostEnvironment environment,IConfiguration configuration,IServiceProvider provider,IThongBaoService notifications,INhatKyService audit)
 : NghiepVuService(context,accessor,environment,configuration,provider)
{
 /// <summary>Số ngày sau ngày dùng cuối mà khách còn khiếu nại được.</summary>
 public const int Days=7;
 public static readonly IReadOnlyList<(string Key,string Label)> Decisions=
 [
  ("DaPhucVu","Cơ sở đã phục vụ (giữ “Đã phục vụ”)"),
  ("KhachKhongDen","Khách không đến"),
  ("CoSoKhongPhucVu","Cơ sở không phục vụ như đã xác nhận"),
 ];
 public static string DecisionLabel(string? key)=>Decisions.FirstOrDefault(x=>x.Key==key).Label??key??"";

 /// <summary>Kết quả do cơ sở ghi (chưa có kết luận của quản trị viên).</summary>
 public static bool ProviderMarked(YeuCauDatDichVu y)=>y.TrangThai==TrangThaiYeuCau.HoanThanh||(y.TrangThai==TrangThaiYeuCau.KhongThucHien&&y.LyDo=="Khách không đến");

 public static bool CanDispute(YeuCauDatDichVu y,DateOnly today)=>y.KhieuNaiKetQua==null&&ProviderMarked(y)&&today<=(y.NgayKetThuc??y.NgayBatDau).AddDays(Days);

 public async Task Dispute(long bookingId,string? text)
 {
  RoleRequired(Traveler);
  var reason=(text??"").Trim();
  Require(reason.Length is >=10 and <=1000,"Ghi rõ điều chưa đúng, từ 10 đến 1000 ký tự.",422);
  await Execute(async()=>
  {
   var y=await db.YeuCauDatDichVu.SingleOrDefaultAsync(x=>x.MaYeuCau==bookingId&&x.MaTaiKhoan==UserId)??throw new BusinessException("Không tìm thấy yêu cầu.",404);
   Require(y.KhieuNaiKetQua==null,"Bạn đã khiếu nại kết quả này, quản trị viên đang xem xét.",409);
   Require(await IncidentRuling(y.MaYeuCau)==null,"Quản trị viên đã kết luận về đơn này trong sự cố của chuyến. Kết luận đó là kết quả cuối cùng.",409);
   Require(ProviderMarked(y),"Chỉ khiếu nại được khi cơ sở đã ghi “Đã phục vụ” hoặc “Khách không đến”.",409);
   Require(HomNay<=(y.NgayKetThuc??y.NgayBatDau).AddDays(Days),$"Đã quá {Days} ngày sau ngày sử dụng, không khiếu nại được nữa.",409);
   y.KhieuNaiKetQua=reason;y.ThoiDiemKhieuNai=Clock.BayGioUtc;y.PhienBan++;
   var (service,owner)=await ServiceOwner(y);
   foreach(var ad in await Admins())
    notifications.Tao(ad,"KhieuNaiKetQua",$"Khách không đồng ý kết quả “{BookingUi.Label(y.TrangThai)}” cơ sở ghi cho đơn #{y.MaYeuCau} ({service}).","/quan-tri/khieu-nai-ket-qua");
   notifications.Tao(owner,"KhieuNaiKetQua",$"Khách không đồng ý kết quả bạn ghi cho đơn #{y.MaYeuCau}, đã chuyển quản trị viên xem xét. Bạn có thể nhắn khách để làm rõ.","/Bookings/Detail/"+y.MaYeuCau);
   audit.Ghi("KhieuNaiKetQua","YeuCauDatDichVu",y.MaYeuCau,y.TrangThai.ToString(),reason,null);
  });
 }

 public async Task<List<ResultDisputeRow>> Queue(bool open)
 {
  RoleRequired(AdminRole);
  var rows=await (from y in db.YeuCauDatDichVu.AsNoTracking()
   join s in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals s.MaDichVu
   join p in db.NhaCungCapDichVu.AsNoTracking() on s.MaNhaCungCap equals p.MaNhaCungCap
   join a in db.HoSoNguoiDung.AsNoTracking() on y.MaTaiKhoan equals a.MaTaiKhoan into ga from a in ga.DefaultIfEmpty()
   where y.KhieuNaiKetQua!=null&&(open?y.KetLuanQuanTri==null:y.KetLuanQuanTri!=null)
   select new{y,s.TenDichVu,p.TenDonVi,Name=a==null?"Khách":a.TenHienThi}).ToListAsync();
  return (open?rows.OrderBy(x=>x.y.ThoiDiemKhieuNai):rows.OrderByDescending(x=>x.y.ThoiDiemKetLuan)).Take(100)
   .Select(x=>new ResultDisputeRow(x.y,x.TenDichVu,x.TenDonVi,x.Name)).ToList();
 }

 public async Task Decide(long bookingId,string? decision,string? conclusion)
 {
  RoleRequired(AdminRole);
  Require(Decisions.Any(x=>x.Key==decision),"Chọn kết luận.",422);
  var note=(conclusion??"").Trim();
  Require(note.Length is >=10 and <=1000,"Ghi kết luận gửi hai bên, từ 10 đến 1000 ký tự.",422);
  await Execute(async()=>
  {
   var y=await db.YeuCauDatDichVu.SingleOrDefaultAsync(x=>x.MaYeuCau==bookingId)??throw new BusinessException("Không tìm thấy yêu cầu.",404);
   Require(y.KhieuNaiKetQua!=null&&y.KetLuanQuanTri==null,"Khiếu nại này đã có kết luận.",409);
   var before=y.TrangThai+(y.LyDo==null?"":" · "+y.LyDo);
   (y.TrangThai,y.LyDo)=decision switch
   {
    "DaPhucVu"=>(TrangThaiYeuCau.HoanThanh,(string?)null),
    "KhachKhongDen"=>(TrangThaiYeuCau.KhongThucHien,"Khách không đến"),
    _=>(TrangThaiYeuCau.KhongThucHien,"Cơ sở không phục vụ (quản trị viên kết luận)"),
   };
   y.KetLuanQuanTri=note;y.ThoiDiemKetLuan=Clock.BayGioUtc;y.MaQuanTriKetLuan=UserId;y.PhienBan++;
   var (service,owner)=await ServiceOwner(y);
   var text=$"Quản trị viên đã kết luận khiếu nại đơn #{y.MaYeuCau} ({service}): {DecisionLabel(decision)}.";
   notifications.Tao(y.MaTaiKhoan,"KhieuNaiKetQua",text,"/Bookings/Detail/"+y.MaYeuCau);
   notifications.Tao(owner,"KhieuNaiKetQua",text,"/Bookings/Detail/"+y.MaYeuCau);
   audit.Ghi("KetLuanKhieuNaiKetQua","YeuCauDatDichVu",y.MaYeuCau,before,decision,note);
  });
 }

 /// <summary>Kết luận của quản trị viên trong sự cố gắn với đơn (nếu có): một đơn chỉ được quản trị viên kết luận một lần, ở một nơi.</summary>
 public async Task<(long Id,string Ruling)?> IncidentRuling(long bookingId)
 {
  var x=await db.TinhHuongPhatSinh.AsNoTracking().Where(i=>i.MaYeuCau==bookingId&&i.PhanXu!=null).OrderByDescending(i=>i.MaTinhHuong).Select(i=>new{i.MaTinhHuong,i.PhanXu}).FirstOrDefaultAsync();
  return x==null?null:(x.MaTinhHuong,x.PhanXu!);
 }

 async Task<(string Service,long Owner)> ServiceOwner(YeuCauDatDichVu y)
 {
  var s=await db.DichVuDuLich.AsNoTracking().SingleAsync(x=>x.MaDichVu==y.MaDichVu);
  var owner=await db.NhaCungCapDichVu.AsNoTracking().Where(p=>p.MaNhaCungCap==s.MaNhaCungCap).Select(p=>p.MaTaiKhoan).SingleAsync();
  return (s.TenDichVu,owner);
 }
 async Task<List<long>> Admins()=>await db.TaiKhoan.AsNoTracking().Where(a=>a.VaiTro==VaiTro.QUAN_TRI_VIEN&&a.TrangThai==TrangThaiTaiKhoan.HoatDong).Select(a=>a.MaTaiKhoan).ToListAsync();
}
