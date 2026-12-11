using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed record TravelerRow(long Id,string? Email,string? Phone,string Name,DateTime CreatedAt,bool Active,int Posts,int Reports);
public sealed record TravelerPage(List<TravelerRow> Items,string Query,string Status,int Total);

/// <summary>Quan tri vien quan ly tai khoan khach du lich: tim, xem, khoa / mo khoa.</summary>
public sealed class TravelerAdminService(AppDbContext context,IHttpContextAccessor accessor,IWebHostEnvironment environment,IConfiguration configuration,IServiceProvider provider,INhatKyService audit)
 : NghiepVuService(context,accessor,environment,configuration,provider)
{
 public async Task<TravelerPage> List(string? q,string? status)
 {
  RoleRequired(AdminRole);
  q=(q??"").Trim();if(q.Length>100)q=q[..100];
  var query=db.TaiKhoan.AsNoTracking().Where(a=>a.VaiTro==VaiTro.KHACH_DU_LICH);
  if(status=="DaNgung")query=query.Where(a=>a.TrangThai==TrangThaiTaiKhoan.DaNgung);
  else if(status=="HoatDong")query=query.Where(a=>a.TrangThai==TrangThaiTaiKhoan.HoatDong);
  if(q.Length>0)query=query.Where(a=>(a.Email!=null&&a.Email.Contains(q))||(a.SoDienThoai!=null&&a.SoDienThoai.Contains(q))||db.HoSoNguoiDung.Any(h=>h.MaTaiKhoan==a.MaTaiKhoan&&h.TenHienThi.Contains(q)));
  var total=await query.CountAsync();
  var rows=await query.OrderByDescending(a=>a.MaTaiKhoan).Take(100).Select(a=>new{a.MaTaiKhoan,a.Email,a.SoDienThoai,a.ThoiDiemTao,a.TrangThai,
   Name=db.HoSoNguoiDung.Where(h=>h.MaTaiKhoan==a.MaTaiKhoan).Select(h=>h.TenHienThi).FirstOrDefault(),
   Posts=db.Set<BaiViet>().Count(p=>p.AuthorId==a.MaTaiKhoan&&p.DeletedAt==null),
   Reports=db.Set<BaoCaoChat>().Count(r=>r.TargetId==a.MaTaiKhoan)}).ToListAsync();
  return new(rows.Select(r=>new TravelerRow(r.MaTaiKhoan,r.Email,r.SoDienThoai,r.Name??"(chưa đặt tên)",DateTime.SpecifyKind(r.ThoiDiemTao,DateTimeKind.Utc),r.TrangThai==TrangThaiTaiKhoan.HoatDong,r.Posts,r.Reports)).ToList(),q,status??"",total);
 }
 public async Task SetActive(long id,bool active,string? reason)
 {
  RoleRequired(AdminRole);
  Require(active||!string.IsNullOrWhiteSpace(reason),"Nhập lý do khóa tài khoản.",422);
  if(!active)KiemTraLyDo(reason);
  await Execute(async()=>
  {
   var a=await db.TaiKhoan.SingleOrDefaultAsync(x=>x.MaTaiKhoan==id&&x.VaiTro==VaiTro.KHACH_DU_LICH)??throw new BusinessException("Không tìm thấy tài khoản khách du lịch.",404);
   if(active){a.TrangThai=TrangThaiTaiKhoan.HoatDong;a.ThoiDiemNgung=null;}
   else
   {
    a.TrangThai=TrangThaiTaiKhoan.DaNgung;a.ThoiDiemNgung=Clock.BayGioUtc;a.DauPhien=Guid.NewGuid();
    // Khach khong con dang nhap duoc: yeu cau dang cho tu dong (co so khong phai giu cho cho nguoi khong tra loi duoc nua),
    // don da xac nhan sap toi giu nguyen nhung bao co so de lien he khach truoc ngay dung.
    var notify=Resolve<IThongBaoService>();var now=Clock.BayGioUtc;
    var mine=await (from y in db.YeuCauDatDichVu join sv in db.DichVuDuLich on y.MaDichVu equals sv.MaDichVu join pr in db.NhaCungCapDichVu on sv.MaNhaCungCap equals pr.MaNhaCungCap
     where y.MaTaiKhoan==id&&(y.TrangThai==TrangThaiYeuCau.ChoPhanHoi||y.TrangThai==TrangThaiYeuCau.DeXuatKhac||(y.TrangThai==TrangThaiYeuCau.DaXacNhan&&(y.NgayKetThuc??y.NgayBatDau)>=HomNay))
     select new{y,sv.TenDichVu,Owner=pr.MaTaiKhoan}).ToListAsync();
    foreach(var r in mine)
    {
     if(r.y.TrangThai is TrangThaiYeuCau.ChoPhanHoi or TrangThaiYeuCau.DeXuatKhac)
     {
      r.y.TrangThai=TrangThaiYeuCau.KhongTiepTuc;r.y.LyDo="Tài khoản khách đã bị khóa";r.y.ThoiDiemPhanHoi=now;r.y.PhienBan++;
      notify.Tao(r.Owner,"YeuCauKhongTiepTuc",$"Yêu cầu #{r.y.MaYeuCau} ({r.TenDichVu}) đã tự đóng vì tài khoản khách bị khóa. Bạn không cần giữ chỗ.","/nha-cung-cap/yeu-cau/"+r.y.MaYeuCau);
     }
     else notify.Tao(r.Owner,"KhachBiKhoa",$"Tài khoản khách của đơn #{r.y.MaYeuCau} ({r.TenDichVu}, {r.y.NgayBatDau:dd/MM}) đã bị khóa trên nền tảng. Đơn vẫn giữ; hãy liên hệ khách qua số điện thoại để xác nhận trước ngày dùng hoặc hủy kèm lý do.","/nha-cung-cap/yeu-cau/"+r.y.MaYeuCau);
    }
    foreach(var d in await db.DeNghiDieuChinhDichVu.Where(x=>(x.TrangThai==TrangThaiDeNghiDieuChinh.ChoPhanHoi||x.TrangThai==TrangThaiDeNghiDieuChinh.DeXuatKhac)&&db.YeuCauDatDichVu.Any(y=>y.MaYeuCau==x.MaYeuCau&&y.MaTaiKhoan==id)).ToListAsync())
    {d.TrangThai=TrangThaiDeNghiDieuChinh.DaRut;d.QuyetDinh="Tự đóng: tài khoản khách bị khóa";d.ThoiDiemPhanHoi=now;}
   }
   audit.Ghi(active?"MoKhoaTaiKhoan":"KhoaTaiKhoan","TaiKhoan",a.MaTaiKhoan,active?"DaNgung":"HoatDong",active?"HoatDong":"DaNgung",reason);
  });
 }
}
