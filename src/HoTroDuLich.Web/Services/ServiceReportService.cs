using System.Text.Json;
using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HoTroDuLich.Web.Services;

/// <summary>Báo cáo vi phạm của một dịch vụ đang công bố, gửi tới quản trị viên.</summary>
public sealed class BaoCaoDichVu
{
 public long Id { get; set; }
 public long MaDichVu { get; set; }
 public long MaNguoiBaoCao { get; set; }
 public string LyDo { get; set; }="Khac";
 public string MoTa { get; set; }="";
 public bool DaSuDung { get; set; }
 public string? BangChungJson { get; set; }
 public string TrangThai { get; set; }="ChoXuLy";
 public string? KetQua { get; set; }
 public string? PhanHoi { get; set; }
 public long? MaNguoiXuLy { get; set; }
 public DateTime ThoiDiemGui { get; set; }
 public DateTime? ThoiDiemXuLy { get; set; }
 /// <summary>Mã lượt gửi, chống gửi trùng khi bấm lại hoặc mạng chậm.</summary>
 public Guid? MaLuotGui { get; set; }
}

public sealed class BaoCaoDichVuConfiguration:IEntityTypeConfiguration<BaoCaoDichVu>
{
 public void Configure(EntityTypeBuilder<BaoCaoDichVu> e)
 {
  e.ToTable("BaoCaoDichVu");e.HasKey(x=>x.Id);
  e.Property(x=>x.LyDo).HasColumnType("varchar(12)").HasMaxLength(12).IsUnicode(false).IsRequired();
  e.Property(x=>x.MoTa).HasColumnType("nvarchar(2000)").HasMaxLength(2000).IsRequired();
  e.Property(x=>x.BangChungJson).HasColumnType("nvarchar(1000)").HasMaxLength(1000);
  e.Property(x=>x.TrangThai).HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false).IsRequired();
  e.Property(x=>x.KetQua).HasColumnType("varchar(12)").HasMaxLength(12).IsUnicode(false);
  e.Property(x=>x.PhanHoi).HasColumnType("nvarchar(500)").HasMaxLength(500);
  e.Property(x=>x.ThoiDiemGui).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
  e.Property(x=>x.ThoiDiemXuLy).HasColumnType("datetime2(0)");
  e.HasOne<DichVuDuLich>().WithMany().HasForeignKey(x=>x.MaDichVu).OnDelete(DeleteBehavior.NoAction);
  e.HasOne<TaiKhoan>().WithMany().HasForeignKey(x=>x.MaNguoiBaoCao).OnDelete(DeleteBehavior.NoAction);
  e.HasOne<TaiKhoan>().WithMany().HasForeignKey(x=>x.MaNguoiXuLy).OnDelete(DeleteBehavior.NoAction);
  e.HasIndex(x=>new{x.MaDichVu,x.TrangThai,x.Id},"IX_BaoCaoDichVu_DichVu").IsDescending(false,false,true);
  e.HasIndex(x=>new{x.MaNguoiBaoCao,x.ThoiDiemGui},"IX_BaoCaoDichVu_NguoiBaoCao").IsDescending(false,true);
  e.HasIndex(x=>new{x.MaNguoiBaoCao,x.MaLuotGui},"UX_BaoCaoDichVu_MaLuotGui").IsUnique().HasFilter("MaLuotGui IS NOT NULL");
 }
}

public sealed class ServiceReportInput
{
 public string? LyDo { get; set; }
 public string? MoTa { get; set; }
 public bool DaSuDung { get; set; }
 public List<IFormFile> BangChung { get; set; }=[];
 public Guid? SubmissionId { get; set; }
}
public sealed record ServiceReportRow(BaoCaoDichVu Report,string Reporter,long? UsedBooking=null);
public sealed record ServiceReportGroup(long ServiceId,string ServiceName,string Provider,TrangThaiCongBo State,int Count,DateTime Latest,List<string> Reasons,string? Result);
public sealed record ServiceReportDetail(DichVuDuLich Service,NhaCungCapDichVu Provider,List<ServiceReportRow> Reports,int PastViolations,int LateCancels=0);
public sealed record MyServiceReport(BaoCaoDichVu Report,string ServiceName);

public sealed class ServiceReportService(AppDbContext context,IHttpContextAccessor accessor,IWebHostEnvironment environment,IConfiguration configuration,IServiceProvider provider,IThongBaoService notifications,INhatKyService audit)
 : NghiepVuService(context,accessor,environment,configuration,provider)
{
 public static readonly IReadOnlyList<(string Key,string Label)> Reasons=
 [
  ("LuaDao","Lừa đảo, chiếm đoạt tiền"),
  ("KhongTonTai","Dịch vụ không tồn tại"),
  ("SaiSuThat","Ảnh hoặc mô tả sai sự thật"),
  ("GiaAn","Giá ẩn, thu thêm phí"),
  ("KhongAnToan","Không an toàn cho khách"),
  ("NoiDungCam","Nội dung bị cấm"),
  ("Khac","Vi phạm khác"),
 ];
 public static readonly IReadOnlyList<(string Key,string Label)> Results=
 [
  ("KhongViPham","Không vi phạm"),
  ("YeuCauSua","Yêu cầu nhà cung cấp sửa"),
  ("NgungCongBo","Ngừng công bố dịch vụ"),
 ];
 public static string ReasonLabel(string key)=>Reasons.FirstOrDefault(x=>x.Key==key).Label??key;
 public static string ResultLabel(string? key)=>key==null?"Đang chờ xử lý":Results.FirstOrDefault(x=>x.Key==key).Label??key;
 public static List<string> Evidence(BaoCaoDichVu r)=>string.IsNullOrEmpty(r.BangChungJson)?[]:JsonSerializer.Deserialize<List<string>>(r.BangChungJson)??[];
 const int MaxEvidence=3;

 async Task<Dictionary<long,string>> Names(IEnumerable<long> ids)
 {
  var wanted=ids.Distinct().ToList();
  return await db.HoSoNguoiDung.AsNoTracking().Where(p=>wanted.Contains(p.MaTaiKhoan)).ToDictionaryAsync(p=>p.MaTaiKhoan,p=>p.TenHienThi);
 }

 /// <summary>Có báo cáo đang chờ của chính người xem với dịch vụ này không (để trang dịch vụ hiện trạng thái thay vì form).</summary>
 public async Task<bool> HasOpenReport(long serviceId)=>UserId>0&&await db.Set<BaoCaoDichVu>().AnyAsync(r=>r.MaDichVu==serviceId&&r.MaNguoiBaoCao==UserId&&r.TrangThai=="ChoXuLy");

 public async Task Submit(long serviceId,ServiceReportInput i)
 {
  RoleRequired(Traveler,ProviderRole);
  if(i.SubmissionId is Guid g&&await db.Set<BaoCaoDichVu>().AnyAsync(r=>r.MaNguoiBaoCao==UserId&&r.MaLuotGui==g))return; // đã nhận lượt gửi này
  Require(Reasons.Any(x=>x.Key==i.LyDo),"Chọn lý do báo cáo.",422);
  var moTa=(i.MoTa??"").Trim();
  Require(moTa.Length is >=10 and <=2000,"Mô tả cụ thể từ 10 đến 2000 ký tự.",422);
  var files=i.BangChung.Where(f=>f.Length>0).ToList();
  Require(files.Count<=MaxEvidence,$"Tối đa {MaxEvidence} ảnh bằng chứng.",422);
  Require(files.All(f=>Path.GetExtension(f.FileName).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png"),"Ảnh bằng chứng chỉ nhận JPG hoặc PNG.",422);
  var s=await PublicServices().AsNoTracking().SingleOrDefaultAsync(x=>x.MaDichVu==serviceId)??throw new BusinessException("Dịch vụ không còn được công bố.",404);
  var ownerAccount=await db.NhaCungCapDichVu.AsNoTracking().Where(p=>p.MaNhaCungCap==s.MaNhaCungCap).Select(p=>p.MaTaiKhoan).SingleAsync();
  Require(ownerAccount!=UserId,"Bạn không thể báo cáo dịch vụ của chính mình.",422);
  Require(!await db.Set<BaoCaoDichVu>().AnyAsync(r=>r.MaDichVu==serviceId&&r.MaNguoiBaoCao==UserId&&r.TrangThai=="ChoXuLy"),"Bạn đã báo cáo dịch vụ này, quản trị viên đang xem xét.",409);
  var since=Clock.BayGioUtc.AddHours(-1);
  Require(await db.Set<BaoCaoDichVu>().CountAsync(r=>r.MaNguoiBaoCao==UserId&&r.ThoiDiemGui>since)<10,"Bạn báo cáo quá nhiều trong một giờ. Hãy thử lại sau.",429);
  await Execute(async()=>
  {
   var stored=files.Count==0?[]:await StoreFiles(files);
   db.Add(new BaoCaoDichVu{MaDichVu=serviceId,MaNguoiBaoCao=UserId,LyDo=i.LyDo!,MoTa=moTa,DaSuDung=i.DaSuDung,
    BangChungJson=stored.Count==0?null:JsonSerializer.Serialize(stored.Select(x=>x.Path)),TrangThai="ChoXuLy",ThoiDiemGui=Clock.BayGioUtc,MaLuotGui=i.SubmissionId});
   // Báo quản trị viên khi dịch vụ lần đầu bị báo (đang chờ) hoặc lý do nặng: lừa đảo, không an toàn.
   var first=!await db.Set<BaoCaoDichVu>().AnyAsync(r=>r.MaDichVu==serviceId&&r.TrangThai=="ChoXuLy");
   if(first||i.LyDo is "LuaDao" or "KhongAnToan")
    foreach(var ad in await db.TaiKhoan.AsNoTracking().Where(a=>a.VaiTro==VaiTro.QUAN_TRI_VIEN&&a.TrangThai==TrangThaiTaiKhoan.HoatDong).Select(a=>a.MaTaiKhoan).ToListAsync())
     notifications.Tao(ad,"BaoCaoDichVu",$"Dịch vụ {s.TenDichVu} bị báo cáo: {ReasonLabel(i.LyDo!)}.","/quan-tri/bao-cao-dich-vu/"+serviceId);
  });
 }

 public async Task<List<MyServiceReport>> Mine()
 {
  RoleRequired(Traveler,ProviderRole);
  return await (from r in db.Set<BaoCaoDichVu>().AsNoTracking() join s in db.DichVuDuLich.AsNoTracking() on r.MaDichVu equals s.MaDichVu
   where r.MaNguoiBaoCao==UserId orderby r.Id descending select new MyServiceReport(r,s.TenDichVu)).Take(100).ToListAsync();
 }

 /// <summary>Hàng chờ của quản trị viên, gom theo dịch vụ: nhiều người cùng báo một dịch vụ thì xử lý một lần.</summary>
 public async Task<List<ServiceReportGroup>> Queue(string status)
 {
  RoleRequired(AdminRole);
  var open=status!="DaXuLy";
  var rows=await db.Set<BaoCaoDichVu>().AsNoTracking().Where(r=>open?r.TrangThai=="ChoXuLy":r.TrangThai=="DaXuLy")
   .OrderByDescending(r=>r.Id).Take(500).Select(r=>new{r.MaDichVu,r.LyDo,r.ThoiDiemGui,r.ThoiDiemXuLy,r.KetQua}).ToListAsync();
  var ids=rows.Select(r=>r.MaDichVu).Distinct().ToList();
  var services=await (from s in db.DichVuDuLich.AsNoTracking() join p in db.NhaCungCapDichVu.AsNoTracking() on s.MaNhaCungCap equals p.MaNhaCungCap
   where ids.Contains(s.MaDichVu) select new{s.MaDichVu,s.TenDichVu,s.TrangThaiCongBo,p.TenDonVi}).ToDictionaryAsync(x=>x.MaDichVu);
  var groups=rows.GroupBy(r=>r.MaDichVu).Where(g=>services.ContainsKey(g.Key)).Select(g=>
  {
   var s=services[g.Key];
   var latest=open?g.Max(x=>x.ThoiDiemGui):g.Max(x=>x.ThoiDiemXuLy!.Value);
   return new ServiceReportGroup(g.Key,s.TenDichVu,s.TenDonVi,s.TrangThaiCongBo,g.Count(),latest,g.Select(x=>x.LyDo).Distinct().ToList(),
    open?null:g.OrderByDescending(x=>x.ThoiDiemXuLy).First().KetQua);
  });
  // Đang chờ: dịch vụ bị nhiều người báo và có lý do nặng lên trước.
  return (open?groups.OrderByDescending(x=>x.Count).ThenByDescending(x=>x.Reasons.Contains("LuaDao")||x.Reasons.Contains("KhongAnToan")).ThenBy(x=>x.Latest)
   :groups.OrderByDescending(x=>x.Latest)).Take(100).ToList();
 }

 public async Task<ServiceReportDetail> Detail(long serviceId)
 {
  RoleRequired(AdminRole);
  var s=await db.DichVuDuLich.AsNoTracking().SingleOrDefaultAsync(x=>x.MaDichVu==serviceId)??throw new BusinessException("Không tìm thấy dịch vụ.",404);
  var p=await db.NhaCungCapDichVu.AsNoTracking().SingleAsync(x=>x.MaNhaCungCap==s.MaNhaCungCap);
  var reports=await db.Set<BaoCaoDichVu>().AsNoTracking().Where(r=>r.MaDichVu==serviceId)
   .OrderBy(r=>r.TrangThai=="ChoXuLy"?0:1).ThenByDescending(r=>r.Id).Take(100).ToListAsync();
  var names=await Names(reports.Select(r=>r.MaNguoiBaoCao));
  // Số lần dịch vụ của nhà cung cấp này từng bị kết luận vi phạm (mỗi lần xử lý một dịch vụ tính một lần).
  var past=await (from r in db.Set<BaoCaoDichVu>().AsNoTracking() join x in db.DichVuDuLich.AsNoTracking() on r.MaDichVu equals x.MaDichVu
   where x.MaNhaCungCap==p.MaNhaCungCap&&(r.KetQua=="YeuCauSua"||r.KetQua=="NgungCongBo") select new{r.MaDichVu,r.ThoiDiemXuLy}).Distinct().CountAsync();
  // "Đã sử dụng" đối chiếu với đơn thật của người báo cáo cho dịch vụ này (đã tới ngày và đã được nhận).
  var reporterIds=reports.Select(r=>r.MaNguoiBaoCao).Distinct().ToList();var today=HomNay;
  var used=(await db.YeuCauDatDichVu.AsNoTracking().Where(y=>y.MaDichVu==serviceId&&reporterIds.Contains(y.MaTaiKhoan)&&y.NgayBatDau<=today
    &&(y.TrangThai==TrangThaiYeuCau.DaXacNhan||y.TrangThai==TrangThaiYeuCau.ChoKiemTra||y.TrangThai==TrangThaiYeuCau.HoanThanh||y.TrangThai==TrangThaiYeuCau.ThucHienMotPhan))
   .Select(y=>new{y.MaTaiKhoan,y.MaYeuCau}).ToListAsync()).GroupBy(x=>x.MaTaiKhoan).ToDictionary(g=>g.Key,g=>g.Max(x=>x.MaYeuCau));
  var late=await LateCancels(p.MaNhaCungCap);
  return new(s,p,reports.Select(r=>new ServiceReportRow(r,names.GetValueOrDefault(r.MaNguoiBaoCao,"Người dùng"),used.TryGetValue(r.MaNguoiBaoCao,out var b)?b:null)).ToList(),past,late);
 }

 /// <summary>Số đơn đã xác nhận mà cơ sở tự hủy trong vòng 2 ngày trước ngày sử dụng, 90 ngày gần đây.</summary>
 public async Task<int> LateCancels(long providerId)
 {
  var since90=HomNay.AddDays(-90);
  var rows=await (from y in db.YeuCauDatDichVu.AsNoTracking() join x in db.DichVuDuLich.AsNoTracking() on y.MaDichVu equals x.MaDichVu
   where x.MaNhaCungCap==providerId&&y.TrangThai==TrangThaiYeuCau.DaHuy&&y.NgayBatDau>=since90&&y.LyDo!=null&&y.LyDo.StartsWith("Cơ sở hủy")&&y.ThoiDiemPhanHoi!=null
   select new{y.NgayBatDau,y.ThoiDiemPhanHoi}).ToListAsync();
  return rows.Count(r=>DateOnly.FromDateTime(r.ThoiDiemPhanHoi!.Value.AddHours(7))>=r.NgayBatDau.AddDays(-2));
 }

 public async Task Decide(long serviceId,string? result,string? response)
 {
  RoleRequired(AdminRole);
  Require(Results.Any(x=>x.Key==result),"Chọn kết quả xử lý.",422);
  KiemTraLyDo(response);
  response=response!.Trim();
  await Execute(async()=>
  {
   var open=await db.Set<BaoCaoDichVu>().Where(r=>r.MaDichVu==serviceId&&r.TrangThai=="ChoXuLy").ToListAsync();
   Require(open.Count>0,"Dịch vụ này không còn báo cáo chờ xử lý.",409);
   var s=await Find<DichVuDuLich>(serviceId);
   var now=Clock.BayGioUtc;
   foreach(var r in open){r.TrangThai="DaXuLy";r.KetQua=result;r.PhanHoi=response;r.MaNguoiXuLy=UserId;r.ThoiDiemXuLy=now;}
   if(result=="NgungCongBo"&&s.TrangThaiCongBo==TrangThaiCongBo.DaDuyet)
   {
    // Khach da co don xac nhan sap toi: bao de lien he xac nhan lai hoac tim phuong an khac (don khong tu huy vi chua co ket luan lua dao).
    foreach(var y in await db.YeuCauDatDichVu.AsNoTracking().Where(y=>y.MaDichVu==serviceId&&y.TrangThai==TrangThaiYeuCau.DaXacNhan&&(y.NgayKetThuc??y.NgayBatDau)>=HomNay).ToListAsync())
    {
     await IncidentCaseService.ProviderProblem(db,notifications,y,"Dịch vụ bị ngừng công bố sau báo cáo vi phạm: đơn còn giữ nhưng không chắc được phục vụ",false,now,HomNay);
     notifications.Tao(y.MaTaiKhoan,"DichVuNgungCongBo",$"Dịch vụ {s.TenDichVu} của đơn #{y.MaYeuCau} ({y.NgayBatDau:dd/MM}) đã bị ngừng công bố sau khi quản trị viên xem xét báo cáo vi phạm: {response} Hãy nhắn cơ sở xác nhận lại hoặc tìm phương án khác.","/yeu-cau/"+y.MaYeuCau);
    }
    audit.Ghi("NgungCongBoDoBaoCao","DichVuDuLich",serviceId,s.TrangThaiCongBo.ToString(),nameof(TrangThaiCongBo.NgungCongBo),response);
    s.TrangThaiCongBo=TrangThaiCongBo.NgungCongBo;s.ThoiDiemCapNhat=now;
   }
   audit.Ghi("XuLyBaoCaoDichVu","DichVuDuLich",serviceId,open.Count+" báo cáo",result,response);
   foreach(var reporter in open.Select(r=>r.MaNguoiBaoCao).Distinct())
    notifications.Tao(reporter,"BaoCaoDichVu",$"Báo cáo của bạn về dịch vụ {s.TenDichVu} đã được xử lý: {ResultLabel(result)}. {response}","/bao-cao-dich-vu/cua-toi");
   if(result!="KhongViPham")
   {
    var owner=await db.NhaCungCapDichVu.AsNoTracking().Where(p=>p.MaNhaCungCap==s.MaNhaCungCap).Select(p=>p.MaTaiKhoan).SingleAsync();
    notifications.Tao(owner,"BaoCaoDichVu",result=="NgungCongBo"
     ?$"Dịch vụ {s.TenDichVu} đã bị ngừng công bố do vi phạm: {response} Hãy chỉnh sửa và gửi duyệt lại."
     :$"Dịch vụ {s.TenDichVu} bị báo cáo vi phạm. Quản trị viên yêu cầu chỉnh sửa: {response}","/Provider/Edit/"+serviceId);
   }
  });
 }

 /// <summary>Đường dẫn ảnh bằng chứng; chỉ quản trị viên hoặc chính người gửi được xem.</summary>
 public async Task<string> EvidenceFile(long reportId,int index)
 {
  RoleRequired(Traveler,ProviderRole,AdminRole);
  var r=await db.Set<BaoCaoDichVu>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==reportId&&(Role==AdminRole||x.MaNguoiBaoCao==UserId))??throw new BusinessException("Không tìm thấy ảnh.",404);
  var files=Evidence(r);
  Require(index>=0&&index<files.Count,"Không tìm thấy ảnh.",404);
  var path=Resolve<ILuuTepService>().DuongDanAnToan(files[index]);
  Require(File.Exists(path)&&Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png","Không tìm thấy ảnh.",404);
  return path;
 }
}
