using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

public sealed class PostInput
{
 [System.ComponentModel.DataAnnotations.MaxLength(4000)] public string? Content { get; set; }
 public string Visibility { get; set; }="Friends";
 public List<IFormFile> Photos { get; set; }=[];
 public bool RemovePhotos { get; set; }
 public string Kind { get; set; }="Share";
 public long? BranchId { get; set; }
 [System.ComponentModel.DataAnnotations.MaxLength(200)] public string? Destination { get; set; }
 public DateOnly? TripStart { get; set; }
 public DateOnly? TripEnd { get; set; }
 public long? ServiceId { get; set; }
 /// <summary>Địa điểm du lịch gắn thẻ (một bài gắn một địa điểm hoặc một dịch vụ).</summary>
 public long? PlaceId { get; set; }
 /// <summary>Danh sách thẻ, dạng "place:12,service:3" (tối đa 5). null = không gửi (khi sửa: giữ nguyên thẻ).</summary>
 [System.ComponentModel.DataAnnotations.DisplayFormat(ConvertEmptyStringToNull=false)] public string? Tags { get; set; }
 /// <summary>Khi sửa: chỉ số các ảnh cũ giữ lại theo thứ tự, ví dụ "0,2"; chuỗi rỗng = bỏ hết; null = giữ nguyên.</summary>
 [System.ComponentModel.DataAnnotations.DisplayFormat(ConvertEmptyStringToNull=false)] public string? KeepPhotos { get; set; }
 public Guid? SubmissionId { get; set; }
 /// <summary>Tin tìm bạn đồng hành: ngân sách dự kiến mỗi người (đồng), hình thức đi (TuTuc/Phuot/NghiDuong/Khac), số người cần tìm thêm (1–10).</summary>
 public decimal? Budget { get; set; }
 public string? Style { get; set; }
 public int? Seats { get; set; }
 /// <summary>Tin của cơ sở: loại tin (UuDai, MoiCo, SuKien, HinhAnh) và ngày hết hạn ưu đãi (chỉ với UuDai).</summary>
 [System.ComponentModel.DataAnnotations.DisplayFormat(ConvertEmptyStringToNull=false)] public string? NewsType { get; set; }
 public DateOnly? OfferUntil { get; set; }
}
public sealed class CommentInput
{
 [System.ComponentModel.DataAnnotations.MaxLength(1500)] public string? Content { get; set; }
 public long? ParentId { get; set; }
}
public sealed record PostDto(long Id,long AuthorId,string Author,string? Avatar,string Content,string Visibility,int Photos,DateTime CreatedAt,DateTime? UpdatedAt,int Likes,int Comments,string? MyReaction,bool Mine,string Kind="Share",long? BranchId=null,string? BranchName=null,string? Destination=null,DateOnly? TripStart=null,DateOnly? TripEnd=null,long? ServiceId=null,string? ServiceName=null,Dictionary<string,int>? Reactions=null,int Shares=0,bool Saved=false,SharedPostDto? Shared=null,bool Following=false,long? PlaceId=null,string? PlaceName=null,List<PostTagDto>? Tags=null,decimal? Budget=null,string? Style=null,string? StyleName=null,int? Seats=null,bool Full=false,int Interested=0,bool MeInterested=false,string? NewsType=null,string? NewsTypeName=null,DateOnly? OfferUntil=null);
public sealed record InterestedDto(long Id,string Name,DateTime At,string ChatUrl);
public sealed record PostTagDto(string Type,long Id,string Name,string? Note);
public sealed record SharedPostDto(long Id,long AuthorId,string Author,string Content,string Kind,int Photos,DateTime CreatedAt,long? BranchId,bool Gone);
public sealed record ReactorDto(long Id,string Name,string Emoji,string? Avatar);
public sealed record CommentDto(long Id,long PostId,long? ParentId,long AuthorId,string Author,string? Avatar,string Content,DateTime CreatedAt,DateTime? UpdatedAt,int Likes,bool Liked,bool Mine,bool CanDelete,bool Deleted,string? Link=null);
public sealed record PostReportDto(long Id,string Reporter,string Reason,string? Note,DateTime At,long PostId,long? CommentId,string Excerpt,string Author,bool Hidden);

/// <summary>Bai viet, binh luan va cam xuc kieu Facebook cho khach du lich. Quyen xem: Cong khai / Ban be / Chi minh toi.</summary>
public sealed class PostService(AppDbContext context,IHttpContextAccessor accessor,IWebHostEnvironment environment,IConfiguration configuration,IServiceProvider provider,FriendService friends,IThongBaoService notifications)
 : NghiepVuService(context,accessor,environment,configuration,provider)
{
 public const int MaxPhotos=4,PageSize=10;
 static readonly string[] Visibilities=["Public","Friends","Private"];
 static readonly string[] Emojis=["like","love","haha","wow","sad","angry"];
 static DateTime Utc(DateTime d)=>DateTime.SpecifyKind(d,DateTimeKind.Utc);
 static DateTime? Utc(DateTime? d)=>d==null?null:Utc(d.Value);
 static string Cut(string s,int n)=>s.Length<=n?s:s[..(n-1)]+"…";
 void Me(){RoleRequired(Traveler,ProviderRole);}

 // ------------------------------------------------------------------ quyen xem
 async Task<IQueryable<BaiViet>> Visible()
 {
  var friendIds=await friends.FriendIds(UserId);var me=UserId;
  // Nguoi khac chi thay bai cua tai khoan dang hoat dong; bai cua co so chi hien khi co so con cong khai.
  var publicBranches=Resolve<BranchService>().PublicBranches();
  return db.Set<BaiViet>().Where(p=>p.DeletedAt==null&&(p.AuthorId==me||((p.Visibility=="Public"||(p.Visibility=="Friends"&&friendIds.Contains(p.AuthorId)))
   &&db.TaiKhoan.Any(a=>a.MaTaiKhoan==p.AuthorId&&a.TrangThai==TrangThaiTaiKhoan.HoatDong)
   &&(p.BranchId==null||publicBranches.Any(b=>b.Id==p.BranchId)))));
 }
 async Task<BaiViet> ViewablePost(long id,bool track=false)
 {
  var q=await Visible();
  var p=await (track?q:q.AsNoTracking()).SingleOrDefaultAsync(x=>x.Id==id)??throw new BusinessException("Không tìm thấy bài viết.",404);
  return p;
 }
 async Task<bool> AccountActive(long id)=>await db.TaiKhoan.AsNoTracking().AnyAsync(a=>a.MaTaiKhoan==id&&a.VaiTro==VaiTro.KHACH_DU_LICH&&a.TrangThai==TrangThaiTaiKhoan.HoatDong);

 // ------------------------------------------------------------------ danh sach
 async Task<List<PostDto>> Project(List<BaiViet> posts)
 {
  if(posts.Count==0)return [];
  var ids=posts.Select(p=>p.Id).ToList();
  var names=await friends.Names(posts.Select(p=>p.AuthorId));
  var likes=await db.Set<CamXuc>().AsNoTracking().Where(c=>c.TargetType=="Post"&&ids.Contains(c.TargetId)).GroupBy(c=>c.TargetId).Select(g=>new{Id=g.Key,N=g.Count()}).ToListAsync();
  var mine=await db.Set<CamXuc>().AsNoTracking().Where(c=>c.TargetType=="Post"&&ids.Contains(c.TargetId)&&c.AccountId==UserId).Select(c=>new{c.TargetId,c.Emoji}).ToListAsync();
  var comments=await db.Set<BinhLuan>().AsNoTracking().Where(c=>ids.Contains(c.PostId)&&c.DeletedAt==null).GroupBy(c=>c.PostId).Select(g=>new{Id=g.Key,N=g.Count()}).ToListAsync();
  var authorIds=posts.Select(p=>p.AuthorId).Distinct().ToList();
  var withAvatar=await db.Set<HoSoNguoiDung>().AsNoTracking().Where(h=>authorIds.Contains(h.MaTaiKhoan)&&h.AnhDaiDien!=null).Select(h=>h.MaTaiKhoan).ToListAsync();
  var canSee=new Dictionary<long,bool>();
  foreach(var a in withAvatar)canSee[a]=await friends.CanSeeDetails(a);
  var serviceIds=posts.Where(p=>p.ServiceId!=null).Select(p=>p.ServiceId!.Value).Distinct().ToList();
  var serviceNames=serviceIds.Count==0?new Dictionary<long,string>():await db.DichVuDuLich.AsNoTracking().Where(d=>serviceIds.Contains(d.MaDichVu)).ToDictionaryAsync(d=>d.MaDichVu,d=>d.TenDichVu);
  var tagRows=await db.Set<BaiVietGanThe>().AsNoTracking().Where(t=>ids.Contains(t.PostId)).ToListAsync();
  var tagPlaceIds=tagRows.Where(t=>t.LoaiThe=="place").Select(t=>t.MaThe).Distinct().ToList();
  var tagServiceIds=tagRows.Where(t=>t.LoaiThe=="service").Select(t=>t.MaThe).Distinct().ToList();
  var tagPlaces=tagPlaceIds.Count==0?new Dictionary<long,PostTagDto>():(await db.DiaDiemDuLich.AsNoTracking().Where(d=>tagPlaceIds.Contains(d.MaDiaDiem)&&d.DangHienThi).Select(d=>new{d.MaDiaDiem,d.TenDiaDiem,d.LoaiDiaDiem,d.KhuVuc}).ToListAsync())
   .ToDictionary(d=>d.MaDiaDiem,d=>new PostTagDto("place",d.MaDiaDiem,d.TenDiaDiem,d.LoaiDiaDiem+(string.IsNullOrWhiteSpace(d.KhuVuc)?"":" · "+d.KhuVuc)));
  var tagServices=tagServiceIds.Count==0?new Dictionary<long,PostTagDto>():(await PublicServices().AsNoTracking().Where(d=>tagServiceIds.Contains(d.MaDichVu)).Select(d=>new{d.MaDichVu,d.TenDichVu,d.LoaiDichVu,d.KhuVucPhucVu}).ToListAsync())
   .ToDictionary(d=>d.MaDichVu,d=>new PostTagDto("service",d.MaDichVu,d.TenDichVu,DanhMuc.Ten(d.LoaiDichVu)+(string.IsNullOrWhiteSpace(d.KhuVucPhucVu)?"":" · "+d.KhuVucPhucVu)));
  // Thẻ không còn hiển thị (địa điểm bị ẩn, dịch vụ ngừng công bố) thì không hiện trên bài.
  var tagsByPost=tagRows.GroupBy(t=>t.PostId).ToDictionary(g=>g.Key,g=>g.OrderBy(t=>t.ThuTu)
   .Select(t=>t.LoaiThe=="place"?tagPlaces.GetValueOrDefault(t.MaThe):tagServices.GetValueOrDefault(t.MaThe)).Where(t=>t!=null).Select(t=>t!).ToList());
  var companionIds=posts.Where(p=>p.Kind=="Companion").Select(p=>p.Id).ToList();
  var interestRows=await db.Set<BaiVietMuonDiCung>().AsNoTracking().Where(x=>companionIds.Contains(x.PostId)).Select(x=>new{x.PostId,x.AccountId}).ToListAsync();
  var placeIds=posts.Where(p=>p.PlaceId!=null).Select(p=>p.PlaceId!.Value).Distinct().ToList();
  var placeNames=placeIds.Count==0?new Dictionary<long,string>():await db.DiaDiemDuLich.AsNoTracking().Where(d=>placeIds.Contains(d.MaDiaDiem)&&d.DangHienThi).ToDictionaryAsync(d=>d.MaDiaDiem,d=>d.TenDiaDiem);
  var reactionRows=await db.Set<CamXuc>().AsNoTracking().Where(c=>c.TargetType=="Post"&&ids.Contains(c.TargetId)).GroupBy(c=>new{c.TargetId,c.Emoji}).Select(g=>new{g.Key.TargetId,g.Key.Emoji,N=g.Count()}).ToListAsync();
  var shareRows=await db.Set<BaiViet>().AsNoTracking().Where(b=>b.SharedPostId!=null&&ids.Contains(b.SharedPostId.Value)&&b.DeletedAt==null).GroupBy(b=>b.SharedPostId!.Value).Select(g=>new{Id=g.Key,N=g.Count()}).ToListAsync();
  var savedSet=(await db.Set<BaiVietDaLuu>().AsNoTracking().Where(s=>s.AccountId==UserId&&ids.Contains(s.PostId)).Select(s=>s.PostId).ToListAsync()).ToHashSet();
  var originalIds=posts.Where(p=>p.SharedPostId!=null).Select(p=>p.SharedPostId!.Value).Distinct().ToList();
  var originals=originalIds.Count==0?new Dictionary<long,BaiViet>():await db.Set<BaiViet>().AsNoTracking().Where(b=>originalIds.Contains(b.Id)).ToDictionaryAsync(b=>b.Id);
  var originalNames=originals.Count==0?new Dictionary<long,string>():await friends.Names(originals.Values.Select(b=>b.AuthorId));
  var followed=(await db.Set<TheoDoiCoSo>().AsNoTracking().Where(f=>f.AccountId==UserId).Select(f=>f.BranchId).ToListAsync()).ToHashSet();
  var branchIds=posts.Where(p=>p.BranchId!=null).Select(p=>p.BranchId!.Value).Distinct().ToList();
  var branchNames=branchIds.Count==0?new Dictionary<long,string>():await db.Set<CoSoDichVu>().AsNoTracking().Where(b=>branchIds.Contains(b.Id)).ToDictionaryAsync(b=>b.Id,b=>b.Name);
  return posts.Select(p=>new PostDto(p.Id,p.AuthorId,p.Kind=="Branch"&&p.BranchId!=null?branchNames.GetValueOrDefault(p.BranchId.Value,"Cơ sở"):names.GetValueOrDefault(p.AuthorId,"Người dùng"),canSee.GetValueOrDefault(p.AuthorId)?"/mxh/anh/"+p.AuthorId:null,p.Content,p.Visibility,Ui.ServicePhotos(p.PhotosJson).Length,Utc(p.CreatedAt),Utc(p.UpdatedAt),likes.FirstOrDefault(x=>x.Id==p.Id)?.N??0,comments.FirstOrDefault(x=>x.Id==p.Id)?.N??0,mine.FirstOrDefault(x=>x.TargetId==p.Id)?.Emoji,p.AuthorId==UserId,p.Kind,p.BranchId,p.BranchId==null?null:branchNames.GetValueOrDefault(p.BranchId.Value),p.Destination,p.TripStart,p.TripEnd,p.ServiceId,p.ServiceId==null?null:serviceNames.GetValueOrDefault(p.ServiceId.Value),
   reactionRows.Where(r=>r.TargetId==p.Id).ToDictionary(r=>r.Emoji,r=>r.N),shareRows.FirstOrDefault(r=>r.Id==p.Id)?.N??0,savedSet.Contains(p.Id),
   p.SharedPostId==null?null:(originals.TryGetValue(p.SharedPostId.Value,out var o)&&o.DeletedAt==null?new SharedPostDto(o.Id,o.AuthorId,o.Kind=="Branch"&&o.BranchId!=null?branchNames.GetValueOrDefault(o.BranchId.Value,"Cơ sở"):originalNames.GetValueOrDefault(o.AuthorId,"Người dùng"),Cut(o.Content,600),o.Kind,Ui.ServicePhotos(o.PhotosJson).Length,Utc(o.CreatedAt),o.BranchId,false):new SharedPostDto(p.SharedPostId.Value,0,"","","Share",0,Utc(p.CreatedAt),null,true)),
   p.BranchId!=null&&followed.Contains(p.BranchId.Value)) with{PlaceId=p.PlaceId!=null&&placeNames.ContainsKey(p.PlaceId.Value)?p.PlaceId:null,PlaceName=p.PlaceId==null?null:placeNames.GetValueOrDefault(p.PlaceId.Value),Tags=tagsByPost.GetValueOrDefault(p.Id)??[],Budget=p.NganSach,Style=p.HinhThucDi,StyleName=p.HinhThucDi==null?null:DanhMuc.Ten(p.HinhThucDi),Seats=p.SoNguoiCan,Full=p.DaDuNguoi,Interested=interestRows.Count(x=>x.PostId==p.Id),MeInterested=interestRows.Any(x=>x.PostId==p.Id&&x.AccountId==UserId),NewsType=p.LoaiTin,NewsTypeName=NewsTypeLabel(p.LoaiTin),OfferUntil=p.UuDaiDen}).ToList();
 }
 /// <summary>Bang tin: "friends" = minh + ban be; "public" = bai cong khai cua moi nguoi. Phan trang bang moc <paramref name="before"/>.</summary>
 /// <summary>Truy van bai viet theo pham vi: home (ban be + co so dang theo doi + cua toi), friends, public, companion, branch, saved.</summary>
 async Task<(IQueryable<BaiViet> Query,bool ByTrip)> ScopeQuery(string scope,long? branchId,string? search,DateOnly? day=null,DateOnly? from=null,DateOnly? to=null)
 {
  var q=await Visible();
  switch(scope)
  {
   case "companion":
   {
    q=q.Where(p=>p.Kind=="Companion"&&p.TripEnd>=TravelService.Today);
    var term=(search??"").Trim();if(term.Length>100)term=term[..100];
    // Khong phan biet dau va hoa thuong: "da lat" tim duoc "Đà Lạt".
    if(term.Length>0)q=q.Where(p=>EF.Functions.Collate(p.Destination!,"Latin1_General_100_CI_AI").Contains(term)||EF.Functions.Collate(p.Content,"Latin1_General_100_CI_AI").Contains(term));
    // Co mat o noi do vao ngay da chon (chuyen di trong khoang ngay nay).
    if(day is DateOnly d)q=q.Where(p=>p.TripStart<=d&&p.TripEnd>=d);
    // Khoang thoi gian ban co the di: lay bai co chuyen di giao voi khoang [tu, den] (chi co mot dau thi loc mot phia).
    if(from!=null&&to!=null&&to<from)(from,to)=(to,from);
    if(from is DateOnly lo)q=q.Where(p=>p.TripEnd>=lo);
    if(to is DateOnly hi)q=q.Where(p=>p.TripStart<=hi);
    return (q,true);
   }
   case "branch":
    await OwnBranch(branchId??0);
    return (q.Where(p=>p.Kind=="Branch"&&p.BranchId==branchId),false);
   case "saved":
   {
    var me=UserId;
    return (q.Where(p=>db.Set<BaiVietDaLuu>().Any(s=>s.AccountId==me&&s.PostId==p.Id)),false);
   }
   case "friends":
   {
    var ids=await friends.FriendIds(UserId);ids.Add(UserId);
    return (q.Where(p=>ids.Contains(p.AuthorId)),false);
   }
   case "all":
    return (q,false); // moi bai minh duoc xem: Visible() da gioi han theo quyen
   case "home":
   {
    var ids=await friends.FriendIds(UserId);ids.Add(UserId);
    var followed=await db.Set<TheoDoiCoSo>().AsNoTracking().Where(f=>f.AccountId==UserId).Select(f=>f.BranchId).ToListAsync();
    return (q.Where(p=>ids.Contains(p.AuthorId)||(p.Kind=="Branch"&&p.BranchId!=null&&followed.Contains(p.BranchId.Value))),false);
   }
   default:
    return (q.Where(p=>p.Visibility=="Public"),false);
  }
 }
 public async Task<List<PostDto>> Feed(string scope,long? before,long? branchId=null,string? search=null,DateOnly? day=null,DateOnly? from=null,DateOnly? to=null)
 {
  Me();
  var (q,byTrip)=await ScopeQuery(scope,branchId,search,day,from,to);
  if(before!=null)
  {
   // Danh sach tim ban xep theo ngay di (roi Id giam dan) nen trang sau phai tiep tuc tu vi tri (ngay di, Id) cua bai cuoi,
   // khong phai "Id nho hon" (cach do bo sot bai dang sau nhung di som hon). Bai moc da bi xoa van con dong nen van tra duoc ngay di.
   var cursor=byTrip?await db.Set<BaiViet>().AsNoTracking().Where(p=>p.Id==before).Select(p=>new{p.TripStart}).SingleOrDefaultAsync():null;
   if(byTrip&&cursor!=null){var s=cursor.TripStart;q=q.Where(p=>p.TripStart>s||(p.TripStart==s&&p.Id<before));}
   else q=q.Where(p=>p.Id<before);
  }
  var ordered=byTrip?q.AsNoTracking().OrderBy(p=>p.TripStart).ThenByDescending(p=>p.Id):q.AsNoTracking().OrderByDescending(p=>p.Id);
  return await Project(await ordered.Take(PageSize).ToListAsync());
 }
 public sealed record CompanionPostMatch(PostDto Post,List<string> Reasons);
 /// <summary>Bai tim ban cua nguoi khac hop voi bai tim ban con han cua minh: diem den chua nhau (khong phan biet dau), giao ngay, chua du nguoi.</summary>
 public async Task<List<CompanionPostMatch>> CompanionMatches()
 {
  Me();var me=UserId;var today=TravelService.Today;
  var mine=await db.Set<BaiViet>().AsNoTracking().Where(p=>p.AuthorId==me&&p.Kind=="Companion"&&p.DeletedAt==null&&p.TripEnd>=today&&p.Destination!=null).OrderBy(p=>p.TripStart).Take(5).ToListAsync();
  if(mine.Count==0)return [];
  var visible=await Visible();var found=new List<(BaiViet Other,BaiViet Mine)>();
  foreach(var m in mine)
  {
   var dest=m.Destination!.Trim();if(dest.Length<2)continue;
   var rows=await visible.AsNoTracking().Where(p=>p.Kind=="Companion"&&p.AuthorId!=me&&!p.DaDuNguoi&&p.TripEnd>=today&&p.TripEnd>=m.TripStart&&p.TripStart<=m.TripEnd&&p.Destination!=null
     &&(EF.Functions.Collate(p.Destination,"Latin1_General_100_CI_AI").Contains(dest)||dest.Contains(p.Destination))).OrderBy(p=>p.TripStart).Take(8).ToListAsync();
   foreach(var r in rows)if(!found.Any(f=>f.Other.Id==r.Id))found.Add((r,m));
  }
  found=found.Take(6).ToList();if(found.Count==0)return [];
  var dtos=(await Project(found.Select(f=>f.Other).ToList())).ToDictionary(d=>d.Id);
  return found.Select(f=>
  {
   var o=f.Other;var m=f.Mine;var overlap=Math.Min(o.TripEnd!.Value.DayNumber,m.TripEnd!.Value.DayNumber)-Math.Max(o.TripStart!.Value.DayNumber,m.TripStart!.Value.DayNumber)+1;
   var reasons=new List<string>{"Cùng đi "+m.Destination+", trùng "+overlap+" ngày"};
   if(!string.IsNullOrWhiteSpace(o.HinhThucDi)&&o.HinhThucDi==m.HinhThucDi)reasons.Add("Cùng kiểu đi");
   if(o.NganSach!=null&&m.NganSach!=null&&Math.Abs(o.NganSach.Value-m.NganSach.Value)<=0.3m*Math.Max(o.NganSach.Value,m.NganSach.Value))reasons.Add("Ngân sách gần nhau");
   return new CompanionPostMatch(dtos[o.Id],reasons);
  }).OrderByDescending(x=>x.Reasons.Count).ToList();
 }
 /// <summary>So bai moi hon moc <paramref name="since"/> trong cung pham vi (hien thanh "Co bai moi").</summary>
 public async Task<int> NewCount(string scope,long since,long? branchId=null)
 {
  Me();
  var (q,_)=await ScopeQuery(scope,branchId,null);
  var me=UserId;
  return await q.AsNoTracking().Where(p=>p.Id>since&&p.AuthorId!=me).CountAsync();
 }
 public async Task<List<PostDto>> ByAuthor(long author,long? before)
 {
  Me();
  Require(await AccountActive(author),"Không tìm thấy người dùng.",404);
  var q=(await Visible()).Where(p=>p.AuthorId==author);
  if(before!=null)q=q.Where(p=>p.Id<before);
  return await Project(await q.AsNoTracking().OrderByDescending(p=>p.Id).Take(PageSize).ToListAsync());
 }
 /// <summary>Anh trong cac bai viet cua mot nguoi ma toi xem duoc (moi nhat truoc), toi da 60 anh.</summary>
 public async Task<List<string>> PhotosOf(long author)
 {
  Me();Require(await AccountActive(author),"Không tìm thấy người dùng.",404);
  var rows=await (await Visible()).Where(p=>p.AuthorId==author&&p.PhotosJson!=null).AsNoTracking().OrderByDescending(p=>p.Id).Take(30).Select(p=>new{p.Id,p.PhotosJson}).ToListAsync();
  var urls=new List<string>();
  foreach(var r in rows){var n=Ui.ServicePhotos(r.PhotosJson).Length;for(var i=0;i<n&&urls.Count<60;i++)urls.Add("/mxh/bai-viet/"+r.Id+"/anh/"+i);}
  return urls;
 }
 /// <summary>Tìm địa điểm du lịch và dịch vụ để gắn thẻ bài viết (không dấu, không phân biệt hoa thường).</summary>
 public async Task<object> TagSearch(string? q)
 {
  RoleRequired(Traveler);
  q=(q??"").Trim();if(q.Length<2)return Array.Empty<object>();if(q.Length>100)q=q[..100];
  var word=DiscoveryText.Fold(q);const string ci="Latin1_General_100_CI_AI";
  // Lấy tối đa 30 ứng viên cột hẹp, không ORDER BY trong SQL (tránh xin bộ nhớ sắp xếp trên LocalDB), xếp hạng trong ứng dụng.
  var places=await db.DiaDiemDuLich.AsNoTracking().Where(d=>d.DangHienThi&&EF.Functions.Collate((d.TenDiaDiem+" "+d.KhuVuc).Replace("đ","d").Replace("Đ","D"),ci).Contains(word))
   .Select(d=>new{d.MaDiaDiem,d.TenDiaDiem,d.LoaiDiaDiem,d.KhuVuc}).Take(30).ToListAsync();
  var services=await PublicServices().AsNoTracking().Where(d=>EF.Functions.Collate((d.TenDichVu+" "+d.KhuVucPhucVu).Replace("đ","d").Replace("Đ","D"),ci).Contains(word))
   .Select(d=>new{d.MaDichVu,d.TenDichVu,d.LoaiDichVu,d.KhuVucPhucVu}).Take(30).ToListAsync();
  int Rank(string name){var f=DiscoveryText.Fold(name);return f.StartsWith(word)?0:f.Contains(" "+word)?1:f.Contains(word)?2:3;}
  var p=places.OrderBy(x=>Rank(x.TenDiaDiem)).ThenBy(x=>x.TenDiaDiem.Length).Take(8)
   .Select(x=>(object)new{type="place",id=x.MaDiaDiem,name=x.TenDiaDiem,note=x.LoaiDiaDiem+(string.IsNullOrWhiteSpace(x.KhuVuc)?"":" · "+x.KhuVuc)});
  var sv=services.OrderBy(x=>Rank(x.TenDichVu)).ThenBy(x=>x.TenDichVu.Length).Take(5)
   .Select(x=>(object)new{type="service",id=x.MaDichVu,name=x.TenDichVu,note=DanhMuc.Ten(x.LoaiDichVu)+(string.IsNullOrWhiteSpace(x.KhuVucPhucVu)?"":" · "+x.KhuVucPhucVu)});
  return p.Concat(sv).ToList();
 }
 public async Task<PostDto> Get(long id){Me();return (await Project([await ViewablePost(id)]))[0];}

 // ------------------------------------------------------------------ tao / sua / xoa
 public async Task<PostDto> Create(PostInput i)
 {
  Me();
  // Đã nhận lượt gửi này (bấm Đăng hai lần, mạng chậm gửi lại): trả về bài đã đăng, không tạo bài trùng.
  if(await BySubmission(i.SubmissionId) is BaiViet existing)return (await Project([existing]))[0];
  try{return await CreateNew(i);}
  // Hai yêu cầu cùng mã lượt gửi đến cùng lúc: yêu cầu sau vấp chỉ mục duy nhất UX_BaiViet_MaLuotGui, trả về bài của yêu cầu trước.
  catch(Exception e) when(i.SubmissionId!=null&&LoiCsdl.So(e) is 2601 or 2627)
  {
   db.ChangeTracker.Clear();
   var saved=await BySubmission(i.SubmissionId)??throw new BusinessException("Bài viết đang được đăng. Hãy tải lại bảng tin.",409);
   return (await Project([saved]))[0];
  }
 }
 Task<BaiViet?> BySubmission(Guid? id)=>id is Guid g?db.Set<BaiViet>().AsNoTracking().FirstOrDefaultAsync(p=>p.AuthorId==UserId&&p.MaLuotGui==g&&p.DeletedAt==null):Task.FromResult<BaiViet?>(null);
 async Task<PostDto> CreateNew(PostInput i)
 {
  if(Role==ProviderRole)
  {
   Require(i.Kind=="Branch"&&i.BranchId!=null,"Nhà cung cấp đăng tin giới thiệu cho một cơ sở của mình.",400);
   return (await Project([await CreateBranchPost(i.BranchId!.Value,i)]))[0];
  }
  Require(i.Kind is "Share" or "Companion","Loại bài viết không hợp lệ.",400);
  string? destination=null;
  if(i.Kind=="Companion")
  {
   destination=(i.Destination??"").Trim();
   Require(destination.Length is >=2 and <=200,"Nhập điểm đến (2–200 ký tự) để tìm bạn đồng hành.",422);
   Require(i.TripStart!=null&&i.TripEnd!=null&&i.TripStart>=TravelService.Today&&i.TripEnd>=i.TripStart&&i.TripEnd<=TravelService.Today.AddYears(2),"Ngày đi phải từ hôm nay và ngày về không trước ngày đi.",422);
   CheckTripDetails(i);
  }
  var content=(i.Content??"").Replace("\r\n","\n").Trim();
  Require(content.Length<=4000,"Bài viết tối đa 4000 ký tự.",400);
  Require(Visibilities.Contains(i.Visibility),"Chọn ai được xem bài viết.",400);
  Require(i.Photos.Count<=MaxPhotos,"Tối đa "+MaxPhotos+" ảnh cho mỗi bài viết.",400);
  Require(content.Length>0||i.Photos.Count>0||destination!=null,"Hãy viết nội dung hoặc chọn ảnh.",422);
  foreach(var f in i.Photos)Require(Path.GetExtension(f.FileName).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png"&&f.Length is >0 and <=5*1024*1024,"Chỉ đăng ảnh JPG hoặc PNG, mỗi ảnh tối đa 5 MB.",422);
  var tags=ParseTags(i)??[];await ValidateTags(tags);
  var since=Clock.BayGioUtc.AddHours(-1);
  Require(await db.Set<BaiViet>().CountAsync(p=>p.AuthorId==UserId&&p.CreatedAt>since)<10,"Bạn đăng quá nhiều bài trong một giờ. Hãy thử lại sau.",429);
  BaiViet post=null!;
  await Execute(async()=>
  {
   string? photos=null;
   if(i.Photos.Count>0)photos=System.Text.Json.JsonSerializer.Serialize((await StoreFiles(i.Photos)).Select(x=>x.Path));
   post=new BaiViet{AuthorId=UserId,Content=content,Visibility=i.Visibility,PhotosJson=photos,CreatedAt=Clock.BayGioUtc,Kind=i.Kind,Destination=destination,NganSach=destination==null?null:i.Budget,HinhThucDi=destination==null?null:i.Style,SoNguoiCan=destination==null||i.Seats==null?null:(byte)i.Seats,TripStart=destination==null?null:i.TripStart,TripEnd=destination==null?null:i.TripEnd,MaLuotGui=i.SubmissionId};
   db.Add(post);await db.SaveChangesAsync();
   await SaveTags(post.Id,tags);
  });
  return (await Project([post]))[0];
 }

 // ------------------------------------------------------------------ the gan bai viet
 public const int MaxTags=5;
 /// <summary>Đọc thẻ từ Tags ("place:1,service:3") và hai trường cũ PlaceId/ServiceId; null khi không gửi gì.</summary>
 List<(string Type,long Id)>? ParseTags(PostInput i)
 {
  if(i.Tags==null&&i.PlaceId==null&&i.ServiceId==null)return null;
  var list=new List<(string,long)>();
  foreach(var raw in (i.Tags??"").Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
  {
   var parts=raw.Split(':');
   Require(parts.Length==2&&parts[0] is "place" or "service"&&long.TryParse(parts[1],out var id)&&id>0,"Thẻ gắn không hợp lệ.",400);
   list.Add((parts[0],long.Parse(parts[1])));
  }
  if(i.PlaceId is long pl)list.Add(("place",pl));
  if(i.ServiceId is long sv)list.Add(("service",sv));
  return list.Distinct().ToList();
 }
 async Task ValidateTags(List<(string Type,long Id)> tags)
 {
  Require(tags.Count<=MaxTags,"Mỗi bài gắn tối đa "+MaxTags+" địa điểm hoặc dịch vụ.",422);
  var placeIds=tags.Where(t=>t.Type=="place").Select(t=>t.Id).ToList();var serviceIds=tags.Where(t=>t.Type=="service").Select(t=>t.Id).ToList();
  if(placeIds.Count>0)Require(await db.DiaDiemDuLich.CountAsync(d=>placeIds.Contains(d.MaDiaDiem)&&d.DangHienThi)==placeIds.Count,"Có địa điểm gắn thẻ không còn hiển thị.",422);
  if(serviceIds.Count>0)Require(await PublicServices().CountAsync(d=>serviceIds.Contains(d.MaDichVu))==serviceIds.Count,"Có dịch vụ gắn thẻ không còn được công bố.",422);
 }
 async Task SaveTags(long postId,List<(string Type,long Id)> tags)
 {
  db.Set<BaiVietGanThe>().RemoveRange(await db.Set<BaiVietGanThe>().Where(t=>t.PostId==postId).ToListAsync());
  for(var n=0;n<tags.Count;n++)db.Add(new BaiVietGanThe{PostId=postId,LoaiThe=tags[n].Type,MaThe=tags[n].Id,ThuTu=(byte)n});
  await db.SaveChangesAsync();
 }

 // ------------------------------------------------------------------ tin cua co so: loai tin, han uu dai, gan dich vu cua co so
 /// <summary>Dịch vụ đang công bố của cơ sở (JSON cho ô gắn thẻ trong khung đăng tin của nhà cung cấp).</summary>
 public async Task<string> BranchServicesJson(long branchId)
 {
  var rows=await PublicServices().AsNoTracking().Where(d=>db.Set<DichVuCoSo>().Any(l=>l.ServiceId==d.MaDichVu&&l.BranchId==branchId))
   .Select(d=>new{d.MaDichVu,d.TenDichVu,d.LoaiDichVu}).Take(100).ToListAsync();
  return System.Text.Json.JsonSerializer.Serialize(rows.OrderBy(x=>x.TenDichVu).Select(x=>new{type="service",id=x.MaDichVu,name=x.TenDichVu,note=DanhMuc.Ten(x.LoaiDichVu)}));
 }
 public static readonly (string Key,string Label)[] NewsTypes=[("UuDai","Ưu đãi"),("MoiCo","Mới có"),("SuKien","Sự kiện"),("HinhAnh","Hình ảnh thực tế")];
 static string? NewsTypeLabel(string? key)=>key==null?null:NewsTypes.FirstOrDefault(x=>x.Key==key).Label;
 /// <summary>Kiểm tra loại tin và hạn ưu đãi; hạn ưu đãi cũ đã qua thì được giữ nguyên khi sửa.</summary>
 (string? Type,DateOnly? Until) CheckNews(string? type,DateOnly? until,DateOnly? oldUntil)
 {
  type=string.IsNullOrWhiteSpace(type)?null:type.Trim();
  Require(type==null||NewsTypes.Any(x=>x.Key==type),"Loại tin không hợp lệ.",422);
  if(type!="UuDai")return (type,null);
  Require(until==null||until>=TravelService.Today||until==oldUntil,"Ngày hết hạn ưu đãi phải từ hôm nay trở đi.",422);
  Require(until==null||until<=TravelService.Today.AddYears(1),"Ưu đãi kéo dài tối đa một năm.",422);
  return (type,until);
 }
 /// <summary>Tin của cơ sở chỉ gắn dịch vụ đang công bố của chính cơ sở đó (tối đa 5).</summary>
 async Task ValidateBranchTags(long branchId,List<(string Type,long Id)> tags)
 {
  Require(tags.Count<=MaxTags,"Mỗi tin gắn tối đa "+MaxTags+" dịch vụ.",422);
  Require(tags.All(t=>t.Type=="service"),"Tin của cơ sở chỉ gắn dịch vụ của cơ sở.",422);
  var ids=tags.Select(t=>t.Id).ToList();if(ids.Count==0)return;
  var ok=await PublicServices().CountAsync(d=>ids.Contains(d.MaDichVu)&&db.Set<DichVuCoSo>().Any(l=>l.ServiceId==d.MaDichVu&&l.BranchId==branchId));
  Require(ok==ids.Count,"Có dịch vụ gắn thẻ không thuộc cơ sở này hoặc chưa được công bố.",422);
 }

 // ------------------------------------------------------------------ tin tim ban dong hanh
 void CheckTripDetails(PostInput i)
 {
  Require(i.Budget==null||i.Budget is >=0 and <=1_000_000_000,"Ngân sách dự kiến từ 0 đến 1 tỷ đồng.",422);
  Require(i.Style==null||DanhMuc.HinhThucDi.Contains(i.Style),"Hình thức đi không hợp lệ.",422);
  Require(i.Seats==null||i.Seats is >=1 and <=10,"Số người cần tìm từ 1 đến 10.",422);
 }
 async Task<BaiViet> CompanionPost(long id,bool track=false)
 {
  var p=await ViewablePost(id,track);
  Require(p.Kind=="Companion","Đây không phải tin tìm bạn đồng hành.",422);
  return p;
 }
 /// <summary>Bấm/bỏ "Muốn đi cùng": lần bấm đầu báo cho người đăng; trả về trạng thái và số người quan tâm.</summary>
 public async Task<object> ToggleInterest(long id,bool on)
 {
  RoleRequired(Traveler);
  var p=await CompanionPost(id);
  Require(p.AuthorId!=UserId,"Đây là tin của bạn.",422);
  var row=await db.Set<BaiVietMuonDiCung>().SingleOrDefaultAsync(x=>x.PostId==id&&x.AccountId==UserId);
  if(on&&row==null)
  {
   Require(!p.DaDuNguoi,"Người đăng đã tìm đủ bạn đồng hành.",409);
   Require(p.TripEnd==null||p.TripEnd>=TravelService.Today,"Chuyến đi này đã qua.",409);
   db.Add(new BaiVietMuonDiCung{PostId=id,AccountId=UserId,CreatedAt=Clock.BayGioUtc});
   var who=(await friends.Names([UserId])).GetValueOrDefault(UserId,"Một người dùng");
   notifications.Tao(p.AuthorId,"MuonDiCung",who+" muốn đi cùng bạn tới "+p.Destination+(p.TripStart!=null?" ("+p.TripStart.Value.ToString("dd/MM")+"–"+p.TripEnd?.ToString("dd/MM")+")":"")+".","/bai-viet/"+id);
   await db.SaveChangesAsync();
  }
  else if(!on&&row!=null){db.Remove(row);await db.SaveChangesAsync();}
  return new{interested=on,count=await db.Set<BaiVietMuonDiCung>().CountAsync(x=>x.PostId==id)};
 }
 /// <summary>Danh sách người muốn đi cùng (chỉ người đăng xem).</summary>
 public async Task<List<InterestedDto>> Interested(long id)
 {
  Me();var p=await CompanionPost(id);
  Require(p.AuthorId==UserId,"Chỉ người đăng xem được danh sách này.",403);
  var rows=await db.Set<BaiVietMuonDiCung>().AsNoTracking().Where(x=>x.PostId==id).OrderByDescending(x=>x.CreatedAt).Take(100).ToListAsync();
  var names=await friends.Names(rows.Select(x=>x.AccountId));
  return rows.Select(x=>new InterestedDto(x.AccountId,names.GetValueOrDefault(x.AccountId,"Người dùng"),Utc(x.CreatedAt),"/tin-nhan/nguoi/"+x.AccountId)).ToList();
 }
 /// <summary>Người đăng đánh dấu đã đủ người (đóng tin) hoặc mở lại.</summary>
 public async Task<PostDto> SetFull(long id,bool full)
 {
  Me();var p=await CompanionPost(id,true);
  Require(p.AuthorId==UserId,"Chỉ người đăng đổi được trạng thái tin.",403);
  p.DaDuNguoi=full;await db.SaveChangesAsync();
  return (await Project([p]))[0];
 }
 /// <summary>Gợi ý điểm đến khi đăng tin tìm bạn đồng hành: tỉnh/thành, quận/huyện và địa điểm du lịch.</summary>
 public async Task<object> DestinationSuggest(string? q)
 {
  RoleRequired(Traveler);
  q=(q??"").Trim();if(q.Length<2)return Array.Empty<object>();if(q.Length>100)q=q[..100];
  var units=(await Resolve<DiaGioiService>().Search(q,6)).Where(h=>h.Level<=2).Take(4).Select(h=>(object)new{name=h.Name,note=h.Level==1?"Tỉnh, thành phố":h.Path});
  var word=DiscoveryText.Fold(q);
  var places=(await db.DiaDiemDuLich.AsNoTracking().Where(d=>d.DangHienThi&&EF.Functions.Collate(d.TenDiaDiem.Replace("đ","d").Replace("Đ","D"),"Latin1_General_100_CI_AI").Contains(word))
   .Select(d=>new{d.TenDiaDiem,d.KhuVuc}).Take(20).ToListAsync())
   .OrderBy(x=>DiscoveryText.Fold(x.TenDiaDiem).StartsWith(word)?0:1).ThenBy(x=>x.TenDiaDiem.Length).Take(4)
   .Select(x=>(object)new{name=x.TenDiaDiem,note=x.KhuVuc});
  return units.Concat(places).ToList();
 }

 // ------------------------------------------------------------------ tin gioi thieu co so (nha cung cap)
 async Task<CoSoDichVu> OwnBranch(long branchId)
 {
  RoleRequired(ProviderRole);var p=await MyProvider();
  return await db.Set<CoSoDichVu>().AsNoTracking().SingleOrDefaultAsync(b=>b.Id==branchId&&b.ProviderId==p.MaNhaCungCap)??throw new BusinessException("Không tìm thấy cơ sở của bạn.",404);
 }
 public async Task<(CoSoDichVu Branch,List<BaiViet> Posts)> BranchPostsPage(long branchId)
 {
  var b=await OwnBranch(branchId);
  return (b,await db.Set<BaiViet>().AsNoTracking().Where(x=>x.Kind=="Branch"&&x.BranchId==branchId&&x.DeletedAt==null).OrderByDescending(x=>x.Id).Take(50).ToListAsync());
 }
 public async Task<BaiViet> CreateBranchPost(long branchId,PostInput i)
 {
  var b=await OwnBranch(branchId);
  Require(b.Status=="Approved"&&b.PublishedVersion!=null,"Chỉ đăng tin cho cơ sở đã được duyệt và công bố.",422);
  var content=(i.Content??"").Replace("\r\n","\n").Trim();
  Require(content.Length<=4000,"Nội dung tin tối đa 4000 ký tự.",422);
  Require(content.Length>0||i.Photos.Count>0,"Hãy viết nội dung hoặc chọn ảnh cho tin.",422);
  Require(i.Photos.Count<=MaxPhotos,"Tối đa "+MaxPhotos+" ảnh cho mỗi tin.",400);
  var (newsType,offerUntil)=CheckNews(i.NewsType,i.OfferUntil,null);
  var tags=ParseTags(i)??[];await ValidateBranchTags(branchId,tags);
  foreach(var f in i.Photos)Require(Path.GetExtension(f.FileName).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png"&&f.Length is >0 and <=5*1024*1024,"Chỉ đăng ảnh JPG hoặc PNG, mỗi ảnh tối đa 5 MB.",422);
  var since=Clock.BayGioUtc.AddHours(-1);
  Require(await db.Set<BaiViet>().CountAsync(p=>p.AuthorId==UserId&&p.CreatedAt>since)<10,"Bạn đăng quá nhiều tin trong một giờ. Hãy thử lại sau.",429);
  BaiViet created=null!;
  await Execute(async()=>
  {
   string? photos=null;
   if(i.Photos.Count>0)photos=System.Text.Json.JsonSerializer.Serialize((await StoreFiles(i.Photos)).Select(x=>x.Path));
   created=new BaiViet{AuthorId=UserId,Content=content,Visibility="Public",PhotosJson=photos,CreatedAt=Clock.BayGioUtc,Kind="Branch",BranchId=branchId,MaLuotGui=i.SubmissionId,LoaiTin=newsType,UuDaiDen=offerUntil};
   db.Add(created);
   await db.SaveChangesAsync();
   await SaveTags(created.Id,tags);
  });
  return created;
 }
 /// <summary>Tin gioi thieu moi nhat cua co so, hien cho moi nguoi o trang co so.</summary>
 public async Task<List<BaiViet>> PublicBranchPosts(long branchId,int take=3)=>await db.Set<BaiViet>().AsNoTracking().Where(x=>x.Kind=="Branch"&&x.BranchId==branchId&&x.DeletedAt==null).OrderByDescending(x=>x.Id).Take(take).ToListAsync();

 /// <summary>Sửa bài: nội dung, người xem, ảnh (giữ/bỏ từng ảnh, thêm ảnh mới), thẻ gắn, điểm đến và ngày đi (bài tìm bạn đồng hành).</summary>
 public async Task<PostDto> Edit(long id,PostInput i)
 {
  Me();var p=await ViewablePost(id,true);
  Require(p.AuthorId==UserId,"Chỉ tác giả mới sửa được bài viết.",403);
  var content=(i.Content??"").Replace("\r\n","\n").Trim();
  Require(content.Length<=4000,"Bài viết tối đa 4000 ký tự.",400);
  // Tin của cơ sở luôn công khai; bài chia sẻ lại chỉ sửa lời giới thiệu và người xem.
  var visibility=p.Kind=="Branch"?"Public":i.Visibility;
  Require(Visibilities.Contains(visibility),"Chọn ai được xem bài viết.",400);
  var shared=p.SharedPostId!=null;
  // Ảnh: giữ các ảnh cũ theo KeepPhotos (null = giữ nguyên), rồi thêm ảnh mới vào sau.
  var old=Ui.ServicePhotos(p.PhotosJson).ToList();var keep=old;
  if(i.KeepPhotos!=null)
  {
   keep=[];
   foreach(var raw in i.KeepPhotos.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
   {Require(int.TryParse(raw,out var n)&&n>=0&&n<old.Count,"Ảnh cần giữ không hợp lệ. Hãy tải lại bài viết.",409);if(!keep.Contains(old[n]))keep.Add(old[n]);}
  }
  Require(!shared||i.Photos.Count==0,"Bài chia sẻ lại không thêm ảnh được.",422);
  Require(keep.Count+i.Photos.Count<=MaxPhotos,"Tối đa "+MaxPhotos+" ảnh cho mỗi bài viết.",422);
  foreach(var f in i.Photos)Require(Path.GetExtension(f.FileName).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png"&&f.Length is >0 and <=5*1024*1024,"Chỉ đăng ảnh JPG hoặc PNG, mỗi ảnh tối đa 5 MB.",422);
  // Thẻ: chỉ bài của khách (không phải tin cơ sở, không phải bài chia sẻ lại); null = giữ nguyên.
  var tags=ParseTags(i);
  if(tags!=null)
  {
   if(p.Kind=="Branch"&&p.BranchId!=null)await ValidateBranchTags(p.BranchId.Value,tags);
   else{Require(!shared||tags.Count==0,"Bài này không gắn thẻ được.",422);await ValidateTags(tags);}
  }
  var news=p.Kind=="Branch"&&i.NewsType!=null?CheckNews(i.NewsType,i.OfferUntil,p.UuDaiDen):((string? Type,DateOnly? Until)?)null;
  // Bài tìm bạn đồng hành: sửa được điểm đến và ngày; ngày đi cũ đã qua thì được giữ nguyên.
  string? destination=p.Destination;DateOnly? tripStart=p.TripStart,tripEnd=p.TripEnd;
  if(p.Kind=="Companion"&&(i.Destination!=null||i.TripStart!=null||i.TripEnd!=null))
  {
   destination=(i.Destination??"").Trim();
   Require(destination.Length is >=2 and <=200,"Nhập điểm đến (2–200 ký tự) để tìm bạn đồng hành.",422);
   tripStart=i.TripStart;tripEnd=i.TripEnd;
   Require(tripStart!=null&&tripEnd!=null&&(tripStart>=TravelService.Today||tripStart==p.TripStart)&&tripEnd>=tripStart&&tripEnd<=TravelService.Today.AddYears(2),"Ngày đi phải từ hôm nay và ngày về không trước ngày đi.",422);
   CheckTripDetails(i);
   p.NganSach=i.Budget;p.HinhThucDi=i.Style;p.SoNguoiCan=i.Seats==null?null:(byte)i.Seats;
  }
  Require(content.Length>0||keep.Count+i.Photos.Count>0||p.Kind=="Companion"||shared,"Bài viết cần có nội dung hoặc ảnh.",422);
  var removed=old.Where(x=>!keep.Contains(x)).ToList();
  await Execute(async()=>
  {
   var added=i.Photos.Count==0?new List<string>():(await StoreFiles(i.Photos)).Select(x=>x.Path).ToList();
   var all=keep.Concat(added).ToList();
   p.Content=content;p.Visibility=visibility;p.PhotosJson=all.Count==0?null:System.Text.Json.JsonSerializer.Serialize(all);
   p.Destination=destination;p.TripStart=tripStart;p.TripEnd=tripEnd;p.UpdatedAt=Clock.BayGioUtc;
   if(news is { } nw){p.LoaiTin=nw.Type;p.UuDaiDen=nw.Until;}
   if(tags!=null){p.PlaceId=null;p.ServiceId=null;}
   await db.SaveChangesAsync();
   if(tags!=null)await SaveTags(p.Id,tags);
  });
  // Xóa tệp ảnh đã bỏ sau khi lưu thành công.
  foreach(var path in removed){try{var full=Resolve<ILuuTepService>().DuongDanAnToan(path);if(System.IO.File.Exists(full))System.IO.File.Delete(full);}catch(Exception){}}
  return (await Project([p]))[0];
 }
 public async Task Delete(long id)
 {
  Me();var p=await ViewablePost(id,true);
  Require(p.AuthorId==UserId,"Chỉ tác giả mới xóa được bài viết.",403);
  p.DeletedAt=Clock.BayGioUtc;await db.SaveChangesAsync();
 }
 public async Task<string> PhotoFile(long id,int index)
 {
  Me();var p=await ViewablePost(id);
  var photos=Ui.ServicePhotos(p.PhotosJson);Require(index>=0&&index<photos.Length,"Không tìm thấy ảnh.",404);
  var path=Resolve<ILuuTepService>().DuongDanAnToan(photos[index]);
  Require(System.IO.File.Exists(path)&&Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png","Không tìm thấy ảnh.",404);
  return path;
 }

 // ------------------------------------------------------------------ binh luan
 public async Task<List<CommentDto>> Comments(long postId)
 {
  Me();var post=await ViewablePost(postId);
  var rows=await db.Set<BinhLuan>().AsNoTracking().Where(c=>c.PostId==postId).OrderBy(c=>c.Id).Take(300).ToListAsync();
  var parentsWithReplies=rows.Where(r=>r.ParentId!=null&&r.DeletedAt==null).Select(r=>r.ParentId!.Value).ToHashSet();
  rows=rows.Where(r=>r.DeletedAt==null||parentsWithReplies.Contains(r.Id)).ToList();
  var ids=rows.Select(r=>r.Id).ToList();
  var names=await friends.Names(rows.Select(r=>r.AuthorId));
  var likes=await db.Set<CamXuc>().AsNoTracking().Where(c=>c.TargetType=="Comment"&&ids.Contains(c.TargetId)).Select(c=>new{c.TargetId,c.AccountId}).ToListAsync();
  var authorIdsC=rows.Select(r=>r.AuthorId).Distinct().ToList();
  var providerBranch=await (from p in db.NhaCungCapDichVu.AsNoTracking() where authorIdsC.Contains(p.MaTaiKhoan)
   select new{p.MaTaiKhoan,Branch=db.Set<CoSoDichVu>().Where(b=>b.ProviderId==p.MaNhaCungCap&&b.Status=="Approved"&&b.PublishedVersion!=null).OrderBy(b=>b.Id).Select(b=>(long?)b.Id).FirstOrDefault()}).ToListAsync();
  var providerIds=providerBranch.ToDictionary(x=>x.MaTaiKhoan,x=>x.Branch);
  var avatars=new Dictionary<long,bool>();
  foreach(var a in rows.Select(r=>r.AuthorId).Distinct())avatars[a]=await db.Set<HoSoNguoiDung>().AsNoTracking().AnyAsync(h=>h.MaTaiKhoan==a&&h.AnhDaiDien!=null)&&await friends.CanSeeDetails(a);
  return rows.Select(r=>new CommentDto(r.Id,r.PostId,r.ParentId,r.AuthorId,names.GetValueOrDefault(r.AuthorId,"Người dùng"),avatars.GetValueOrDefault(r.AuthorId)?"/mxh/anh/"+r.AuthorId:null,r.DeletedAt==null?r.Content:"",Utc(r.CreatedAt),Utc(r.UpdatedAt),likes.Count(l=>l.TargetId==r.Id),likes.Any(l=>l.TargetId==r.Id&&l.AccountId==UserId),r.AuthorId==UserId,r.DeletedAt==null&&(r.AuthorId==UserId||post.AuthorId==UserId),r.DeletedAt!=null,providerIds.TryGetValue(r.AuthorId,out var pb)?(pb==null?"":"/co-so/"+pb):null)).ToList();
 }
 public async Task<CommentDto> AddComment(long postId,CommentInput i)
 {
  Me();var post=await ViewablePost(postId);
  var text=(i.Content??"").Replace("\r\n","\n").Trim();
  Require(text.Length>0,"Hãy nhập nội dung bình luận.",422);Require(text.Length<=1500,"Bình luận tối đa 1500 ký tự.",400);
  BinhLuan? parent=null;
  if(i.ParentId is long pid){parent=await db.Set<BinhLuan>().AsNoTracking().SingleOrDefaultAsync(c=>c.Id==pid&&c.PostId==postId&&c.DeletedAt==null)??throw new BusinessException("Không tìm thấy bình luận để trả lời.",404);Require(parent.ParentId==null,"Chỉ trả lời bình luận gốc.",422);}
  var since=Clock.BayGioUtc.AddMinutes(-1);
  Require(await db.Set<BinhLuan>().CountAsync(c=>c.AuthorId==UserId&&c.CreatedAt>since)<20,"Bạn bình luận quá nhanh. Hãy thử lại sau ít phút.",429);
  var row=new BinhLuan{PostId=postId,AuthorId=UserId,ParentId=parent?.Id,Content=text,CreatedAt=Clock.BayGioUtc};
  db.Add(row);await db.SaveChangesAsync();
  var who=(await friends.Names([UserId]))[UserId];
  if(post.AuthorId!=UserId)notifications.Tao(post.AuthorId,"BinhLuan",who+" đã bình luận bài viết của bạn: "+Cut(text,60),"/bai-viet/"+post.Id);
  if(parent!=null&&parent.AuthorId!=UserId&&parent.AuthorId!=post.AuthorId)notifications.Tao(parent.AuthorId,"BinhLuan",who+" đã trả lời bình luận của bạn: "+Cut(text,60),"/bai-viet/"+post.Id);
  await db.SaveChangesAsync();
  return (await Comments(postId)).First(c=>c.Id==row.Id);
 }
 async Task<BinhLuan> OwnComment(long id,bool allowPostAuthor)
 {
  var c=await db.Set<BinhLuan>().SingleOrDefaultAsync(x=>x.Id==id&&x.DeletedAt==null)??throw new BusinessException("Không tìm thấy bình luận.",404);
  var post=await ViewablePost(c.PostId);
  Require(c.AuthorId==UserId||(allowPostAuthor&&post.AuthorId==UserId),"Bạn không có quyền với bình luận này.",403);
  return c;
 }
 public async Task EditComment(long id,CommentInput i)
 {
  Me();var c=await OwnComment(id,false);
  var text=(i.Content??"").Trim();Require(text.Length>0&&text.Length<=1500,"Bình luận 1–1500 ký tự.",422);
  c.Content=text;c.UpdatedAt=Clock.BayGioUtc;await db.SaveChangesAsync();
 }
 public async Task DeleteComment(long id)
 {
  Me();var c=await OwnComment(id,true);
  c.DeletedAt=Clock.BayGioUtc;await db.SaveChangesAsync();
 }

 // ------------------------------------------------------------------ bao cao bai viet / binh luan
 static readonly string[] ReportReasons=["Spam","QuayRoi","LuaDao","NoiDungXau","Khac"];
 /// <summary>Đặc tả 4.294 timTheoLuotGui: báo cáo vi phạm của chính người đang đăng nhập có mã lượt gửi này.</summary>
 public Task<BaoCaoBaiViet?> TimLuotGuiAsync(Guid luotGui)=>db.Set<BaoCaoBaiViet>().AsNoTracking().FirstOrDefaultAsync(r=>r.ReporterId==UserId&&r.MaLuotGui==luotGui);
 public async Task Report(long postId,long? commentId,string reason,string? note,Guid? luotGui=null)
 {
  Me();
  if(luotGui is Guid g&&await TimLuotGuiAsync(g)!=null)return;var post=await ViewablePost(postId);
  Require(ReportReasons.Contains(reason),"Chọn lý do báo cáo.",400);
  note=string.IsNullOrWhiteSpace(note)?null:note.Trim();Require(note==null||note.Length<=500,"Ghi chú tối đa 500 ký tự.",400);
  if(commentId!=null)Require(await db.Set<BinhLuan>().AnyAsync(c=>c.Id==commentId&&c.PostId==postId&&c.DeletedAt==null),"Không tìm thấy bình luận.",404);
  Require(post.AuthorId!=UserId,"Bạn không cần báo cáo nội dung của chính mình.",400);
  Require(!await db.Set<BaoCaoBaiViet>().AnyAsync(r=>r.ReporterId==UserId&&r.PostId==postId&&r.CommentId==commentId&&r.Status=="Open"),"Bạn đã báo cáo nội dung này, quản trị viên đang xem xét.",409);
  var since=Clock.BayGioUtc.AddHours(-1);
  Require(await db.Set<BaoCaoBaiViet>().CountAsync(r=>r.ReporterId==UserId&&r.CreatedAt>since)<10,"Bạn báo cáo quá nhiều trong một giờ.",429);
  db.Add(new BaoCaoBaiViet{ReporterId=UserId,PostId=postId,CommentId=commentId,Reason=reason,Note=note,CreatedAt=Clock.BayGioUtc,MaLuotGui=luotGui});
  await db.SaveChangesAsync();
 }
 public async Task<List<PostReportDto>> ReportQueue(string status)
 {
  RoleRequired(AdminRole);status=status=="Done"?"Done":"Open";
  var rows=await (from r in db.Set<BaoCaoBaiViet>().AsNoTracking() join p in db.Set<BaiViet>().AsNoTracking() on r.PostId equals p.Id
   where status=="Open"?r.Status=="Open":r.Status!="Open" orderby r.Id descending
   select new{r,p}).Take(100).ToListAsync();
  var names=await friends.Names(rows.SelectMany(x=>new[]{x.r.ReporterId,x.p.AuthorId}));
  var commentIds=rows.Where(x=>x.r.CommentId!=null).Select(x=>x.r.CommentId!.Value).ToList();
  var comments=await db.Set<BinhLuan>().AsNoTracking().Where(c=>commentIds.Contains(c.Id)).ToDictionaryAsync(c=>c.Id,c=>c.Content);
  return rows.Select(x=>new PostReportDto(x.r.Id,names.GetValueOrDefault(x.r.ReporterId,"?"),x.r.Reason,x.r.Note,Utc(x.r.CreatedAt),x.r.PostId,x.r.CommentId,
   x.r.CommentId!=null?"[Bình luận] "+Cut(comments.GetValueOrDefault(x.r.CommentId.Value,""),200):Cut(x.p.Content,200),names.GetValueOrDefault(x.p.AuthorId,"?"),x.p.DeletedAt!=null||x.r.Status=="Hidden")).ToList();
 }
 /// <summary>Quan tri vien xu ly: an noi dung (bai viet hoac binh luan) hoac bo qua bao cao.</summary>
 public async Task HandleReport(long id,bool hide)
 {
  RoleRequired(AdminRole);
  await Execute(async()=>
  {
   var r=await db.Set<BaoCaoBaiViet>().SingleOrDefaultAsync(x=>x.Id==id&&x.Status=="Open")??throw new BusinessException("Báo cáo đã được xử lý.",409);
   if(hide)
   {
    if(r.CommentId!=null){var c=await db.Set<BinhLuan>().SingleOrDefaultAsync(x=>x.Id==r.CommentId);if(c!=null&&c.DeletedAt==null)c.DeletedAt=Clock.BayGioUtc;}
    else{var p=await db.Set<BaiViet>().SingleOrDefaultAsync(x=>x.Id==r.PostId);if(p!=null&&p.DeletedAt==null)p.DeletedAt=Clock.BayGioUtc;}
   }
   r.Status=hide?"Hidden":"Done";r.HandledAt=Clock.BayGioUtc;
   Resolve<INhatKyService>().Ghi(hide?"AnNoiDungBaoCao":"BoQuaBaoCao","BaoCaoBaiViet",r.Id,"Open",r.Status,null);
  });
 }

 // ------------------------------------------------------------------ cam xuc
 /// <summary>Chon / doi / bo cam xuc: chon lai cung cam xuc thi bo. Tra ve so luot va cam xuc cua toi.</summary>
 public async Task<(int Count,string? Mine,Dictionary<string,int> Breakdown)> React(string type,long target,string? emoji)
 {
  Me();
  Require(type is "Post" or "Comment","Loại không hợp lệ.",400);
  emoji=string.IsNullOrWhiteSpace(emoji)?"like":emoji;Require(Emojis.Contains(emoji),"Cảm xúc không hợp lệ.",400);
  long? postAuthor=null;long? commentAuthor=null;long postId;
  if(type=="Post"){var p=await ViewablePost(target);postAuthor=p.AuthorId;postId=p.Id;}
  else{var c=await db.Set<BinhLuan>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==target&&x.DeletedAt==null)??throw new BusinessException("Không tìm thấy bình luận.",404);var p=await ViewablePost(c.PostId);commentAuthor=c.AuthorId;postId=p.Id;}
  var row=await db.Set<CamXuc>().SingleOrDefaultAsync(x=>x.TargetType==type&&x.TargetId==target&&x.AccountId==UserId);
  string? mine=emoji;var isNew=false;
  if(row==null){db.Add(new CamXuc{TargetType=type,TargetId=target,AccountId=UserId,Emoji=emoji,CreatedAt=Clock.BayGioUtc});isNew=true;}
  else if(row.Emoji==emoji){db.Remove(row);mine=null;}
  else row.Emoji=emoji;
  try{await db.SaveChangesAsync();}catch(DbUpdateException){}
  var count=await db.Set<CamXuc>().CountAsync(x=>x.TargetType==type&&x.TargetId==target);
  var owner=postAuthor??commentAuthor;
  if(isNew&&owner!=null&&owner!=UserId)notifications.Tao(owner.Value,"CamXuc",(await friends.Names([UserId]))[UserId]+" đã bày tỏ cảm xúc với "+(type=="Post"?"bài viết":"bình luận")+" của bạn.","/bai-viet/"+postId);
  await db.SaveChangesAsync();
  var breakdown=await db.Set<CamXuc>().AsNoTracking().Where(x=>x.TargetType==type&&x.TargetId==target).GroupBy(x=>x.Emoji).Select(g=>new{g.Key,N=g.Count()}).ToDictionaryAsync(g=>g.Key,g=>g.N);
  return (count,mine,breakdown);
 }
 /// <summary>Danh sach nguoi da tha cam xuc (toi da 100), kem bieu tuong.</summary>
 public async Task<List<ReactorDto>> Reactors(string type,long target)
 {
  Me();Require(type is "Post" or "Comment","Loại không hợp lệ.",400);
  if(type=="Post")await ViewablePost(target);
  else{var c=await db.Set<BinhLuan>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==target&&x.DeletedAt==null)??throw new BusinessException("Không tìm thấy bình luận.",404);await ViewablePost(c.PostId);}
  var rows=await db.Set<CamXuc>().AsNoTracking().Where(x=>x.TargetType==type&&x.TargetId==target).OrderByDescending(x=>x.Id).Take(100).ToListAsync();
  var names=await friends.Names(rows.Select(r=>r.AccountId));
  return rows.Select(r=>new ReactorDto(r.AccountId,names.GetValueOrDefault(r.AccountId,"Người dùng"),r.Emoji,null)).ToList();
 }

 // ------------------------------------------------------------------ chia se / luu / theo doi
 /// <summary>Chia se mot bai cong khai len trang cua toi, kem loi nhan.</summary>
 public async Task<PostDto> Share(long postId,string? content,string visibility)
 {
  Me();Require(Role==Traveler,"Chỉ khách du lịch mới chia sẻ bài viết.",403);
  var original=await ViewablePost(postId);
  Require(original.Visibility=="Public","Chỉ chia sẻ được bài viết công khai.",422);
  var text=(content??"").Replace("\r\n","\n").Trim();Require(text.Length<=2000,"Lời nhắn tối đa 2000 ký tự.",400);
  Require(Visibilities.Contains(visibility),"Chọn ai được xem bài viết.",400);
  var since=Clock.BayGioUtc.AddHours(-1);
  Require(await db.Set<BaiViet>().CountAsync(p=>p.AuthorId==UserId&&p.CreatedAt>since)<10,"Bạn đăng quá nhiều bài trong một giờ. Hãy thử lại sau.",429);
  // Chia se lai mot bai da duoc chia se: dan ve bai goc.
  var rootId=original.SharedPostId??original.Id;
  BaiViet post=null!;
  await Execute(async()=>
  {
   post=new BaiViet{AuthorId=UserId,Content=text,Visibility=visibility,CreatedAt=Clock.BayGioUtc,Kind="Share",SharedPostId=rootId};
   db.Add(post);await db.SaveChangesAsync();
   var rootPost=rootId==original.Id?original:await db.Set<BaiViet>().AsNoTracking().SingleOrDefaultAsync(b=>b.Id==rootId&&b.DeletedAt==null);
   if(rootPost!=null&&rootPost.AuthorId!=UserId)notifications.Tao(rootPost.AuthorId,"ChiaSe",(await friends.Names([UserId]))[UserId]+" đã chia sẻ bài viết của bạn.","/bai-viet/"+post.Id);
  });
  return (await Project([post]))[0];
 }
 public async Task<bool> SetSaved(long postId,bool saved)
 {
  Me();await ViewablePost(postId);
  var row=await db.Set<BaiVietDaLuu>().SingleOrDefaultAsync(x=>x.AccountId==UserId&&x.PostId==postId);
  if(saved&&row==null)db.Add(new BaiVietDaLuu{AccountId=UserId,PostId=postId,CreatedAt=Clock.BayGioUtc});
  else if(!saved&&row!=null)db.Remove(row);
  try{await db.SaveChangesAsync();}catch(DbUpdateException){}
  return saved;
 }
 /// <summary>Theo doi / bo theo doi mot co so (Trang). Bai gioi thieu cua co so se hien trong "Danh cho ban".</summary>
 public async Task<bool> SetFollow(long branchId,bool follow)
 {
  Me();Require(Role==Traveler,"Chỉ khách du lịch mới theo dõi cơ sở.",403);
  Require(await db.Set<CoSoDichVu>().AnyAsync(b=>b.Id==branchId&&b.Status=="Approved"&&b.PublishedVersion!=null),"Cơ sở không còn được công bố.",404);
  var row=await db.Set<TheoDoiCoSo>().SingleOrDefaultAsync(x=>x.AccountId==UserId&&x.BranchId==branchId);
  if(follow&&row==null)db.Add(new TheoDoiCoSo{AccountId=UserId,BranchId=branchId,CreatedAt=Clock.BayGioUtc});
  else if(!follow&&row!=null)db.Remove(row);
  try{await db.SaveChangesAsync();}catch(DbUpdateException){}
  return follow;
 }
 public async Task<int> FollowerCount(long branchId)=>await db.Set<TheoDoiCoSo>().CountAsync(x=>x.BranchId==branchId);
}
