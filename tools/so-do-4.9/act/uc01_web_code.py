"""Luồng activity 13 unit UC01 ghi theo mã website (src/HoTroDuLich.Web): hành động là câu lệnh, canh gác là biểu thức điều kiện.
Nạp sau uc01_web: thay trường flow của từng unit trong W.U (giữ nguyên bảng đặc tả)."""
from activity import A, R, If, Loop
import uc01_web as W

S, M, D = W.S, W.M, W.D
E = 'else'


def neu(c, *x):
    return If(c, E, list(x), [])


def chan(ok, tra):
    return If(ok, E, [], [R(tra)])


def sql(lenh, cau):
    """Model (EF Core) chạy truy vấn, CSDL thực hiện câu SQL."""
    return [(M, A(lenh)), (D, A(cau))]


CODE = [
    # U01 DanhMucService.LayDanhMucKhuVuc
    [(S, chan('!cache.TryGetValue("DanhMuc.KhuVuc", out ds)', 'return ds')),
     (S, A('q = db.DiaDiemDuLich.Where(x => x.DangHienThi).Select(x => x.KhuVuc)')),
     (S, A('q = q.Union(PublicServices().Select(x => x.KhuVucPhucVu)).Distinct().OrderBy(x => x)'))]
    + sql('ds = await q.ToListAsync()',
          'SELECT KhuVuc FROM DiaDiemDuLich WHERE DangHienThi = 1 UNION SELECT KhuVucPhucVu FROM DichVuDuLich WHERE … ORDER BY 1')
    + [(S, A('cache.Set("DanhMuc.KhuVuc", ds, TimeSpan.FromMinutes(10))')), (S, R('return ds'))],

    # U02 DanhMucService.TimDiaDiem
    [(S, A('q = db.DiaDiemDuLich.Where(x => x.DangHienThi)')),
     (S, neu('!IsNullOrWhiteSpace(t.TuKhoa)', A('q = q.Where(x => x.TenDiaDiem.Contains(t.TuKhoa) || x.MoTa.Contains(t.TuKhoa))'))),
     (S, neu('!IsNullOrEmpty(t.KhuVuc)', A('q = q.Where(x => x.KhuVuc == t.KhuVuc)'))),
     (S, neu('t.Loai != "" && t.Loai != "DiaDiem" || t.GiaTu != null || t.GiaDen != null', A('q = q.Where(x => false)'))),
     (S, A('q = q.OrderBy(x => x.TenDiaDiem).ThenBy(x => x.MaDiaDiem).Skip((t.Trang - 1) * 20).Take(20)'))]
    + sql('ds = await q.ToListAsync()',
          'SELECT … FROM DiaDiemDuLich WHERE DangHienThi = 1 AND … ORDER BY TenDiaDiem, MaDiaDiem OFFSET @skip ROWS FETCH NEXT 20 ROWS ONLY')
    + [(S, R('return ds'))],

    # U03 PlaceSearchService.Search (phần lọc cơ sở)
    [(S, chan('Categories.ContainsKey(f.Category) && 0.1 <= f.RadiusKm <= 50 && 1 <= f.Page <= 1000 && f.Q.Length <= 200',
              'throw new BusinessException("Điều kiện tìm kiếm không hợp lệ.", 400)')),
     (S, A('f.Q = IsNullOrWhiteSpace(f.Q) ? null : f.Q.Trim()')),
     (S, neu('f.Category == "" && f.Q != null',
             A('f.Category = Normalize(f.Q) switch { "quan an" … => "AnUong", "khach san" … => "LuuTru", "thue xe" => "PhuongTien", _ => "" }'),
             If('f.Category != ""', E, [A('f.Q = null')], []))),
     (S, A('source = branches.PublicBranches()')),
     (S, neu('f.Area != null', A('source = source.Where(x => geo.SubtreeQuery(f.Area).Contains(x.DonViId))'))),
     (S, neu('f.Category != ""', A('source = source.Where(x => x.Type == f.Category || DichVuCoSo.Any(l => l.BranchId == x.Id && s.LoaiDichVu == f.Category))'))),
     (S, neu('f.Q != null', A('q = Normalize(f.Q); source = source.Where(x => CI_AI(x.Name, x.Address, x.Region, x.Summary, s.TenDichVu).Contains(q))'))),
     (S, A('source = source.Where(x => (!f.Parking || x.Parking) && (!f.VegetarianOptions || x.VegetarianOptions) && (!f.VeganOnly || x.VeganOnly) && (!f.AccessibleEntrance || x.AccessibleEntrance))'))]
    + sql('rows = await source.OrderBy(x => x.Name).Take(501).ToListAsync()',
          'SELECT TOP 501 … FROM CoSoDichVu WHERE Status = \'Approved\' AND … ORDER BY Name')
    + [(S, neu('rows.Count > 500', A('rows = rows.Take(500); notices.Add("Có nhiều cơ sở phù hợp…")'))),
       (S, R('return new PlaceSearchPage(f, rows.Skip((f.Page - 1) * 20).Take(20), rows.Count, notices)'))],

    # U04 QuanLyDichVuService.TimDichVu
    [(S, A('q = PublicServices()')),
     (S, neu('!IsNullOrWhiteSpace(t.TuKhoa)', A('q = q.Where(x => x.TenDichVu.Contains(t.TuKhoa) || x.MoTa.Contains(t.TuKhoa))'))),
     (S, neu('!IsNullOrEmpty(t.KhuVuc)', A('q = q.Where(x => x.KhuVucPhucVu == t.KhuVuc)'))),
     (S, neu('!IsNullOrEmpty(t.Loai)', A('legacy = DanhMuc.Ten(t.Loai); q = q.Where(x => x.LoaiDichVu == t.Loai || x.LoaiDichVu == legacy)'))),
     (S, neu('t.GiaTu != null', A('q = q.Where(x => x.GiaThamKhao >= t.GiaTu)'))),
     (S, neu('t.GiaDen != null', A('q = q.Where(x => x.GiaThamKhao <= t.GiaDen)'))),
     (S, A('q = q.OrderBy(x => x.TenDichVu).ThenBy(x => x.MaDichVu).Skip((t.Trang - 1) * 20).Take(20)'))]
    + sql('ds = await q.ToListAsync()',
          'SELECT … FROM DichVuDuLich WHERE TrangThaiCongBo = \'DaDuyet\' AND … ORDER BY TenDichVu, MaDichVu OFFSET @skip ROWS FETCH NEXT 20 ROWS ONLY')
    + [(S, R('return ds'))],

    # U05 NghiepVuService.PublicServices
    [(S, A('q = db.DichVuDuLich.Where(x => x.TrangThaiCongBo == TrangThaiCongBo.DaDuyet)')),
     (S, A('q = q.Where(x => db.NhaCungCapDichVu.Any(p => p.MaNhaCungCap == x.MaNhaCungCap && p.TrangThaiXacMinh == DaXacMinh && p.TrangThaiQuyenHoatDong == DangHoatDong && db.TaiKhoan.Any(a => a.MaTaiKhoan == p.MaTaiKhoan && a.TrangThai == HoatDong)))')),
     (S, A('q = q.Where(x => !DichVuCoSo.Any(l => l.ServiceId == x.MaDichVu) || DichVuCoSo.Any(l => l.ServiceId == x.MaDichVu && CoSoDichVu.Any(b => b.Id == l.BranchId && b.Status == "Approved")))')),
     (S, R('return q'))],

    # U06 BranchService.PublicLandmarks (dùng trong Search)
    [(S, A('q = db.MocDiaDiem.Where(x => x.IsPublished && (x.ParentId == null || MocDiaDiem.Any(p => p.Id == x.ParentId && p.IsPublished)))')),
     (S, neu('f.Area != null', A('q = q.Where(x => geo.SubtreeQuery(f.Area).Contains(x.DonViId))'))),
     (S, neu('f.Q != null', A('q = q.Where(x => CI_AI(x.Name, x.Region).Contains(Normalize(f.Q)))')))]
    + sql('landmarks = await q.OrderBy(x => x.Name).Take(8).ToListAsync()',
          'SELECT TOP 8 … FROM MocDiaDiem WHERE IsPublished = 1 AND … ORDER BY Name')
    + [(S, R('return landmarks'))],

    # U07 PlaceSearchService.Search (phần tìm quanh mốc)
    [(S, A('anchor = await Anchor(f, ct)')),
     (S, neu('catch BusinessException e (e.Status == 422 || e.Status == 503)',
             A('notices.Add(e.Message + " Hãy chọn mốc khác…"); f.AnchorKind = f.AnchorId = f.Lat = f.Lng = null'))),
     (S, A('rows = await source.OrderBy(x => x.Name).Take(501).ToListAsync(); hits = []; refreshes = 0')),
     (S, Loop('foreach b in rows', 'hết rows', [
         A('pos = (!needsRefresh || refreshes++ < 10) ? await branches.Position(b.Latitude, b.Longitude, …) : null'),
         A('distance = (anchor != null && pos != null) ? Distance(anchor.Position, pos) : null'),
         If('anchor == null || distance != null && distance <= f.RadiusKm', E,
            [A('hits.Add(new PlaceHit(b, pos, distance, offers))')], [])])),
     (S, neu('anchor != null && f.IncludeGoogle && !strict',
             If('google.MapsReady && google.PlacesReady', E,
                [A('found = await google.Nearby(anchor.Position, f.RadiusKm, f.Category, f.Q)'),
                 A('hits.AddRange(found.Where(g => !owned.Contains(g.Id)))')],
                [A('found = await openPlaces.Nearby(anchor.Position, f.RadiusKm, f.Category, f.Q)'),
                 A('hits.AddRange(found.Where(p => !(Distance(anchor, p) < 0.025 && p.Name == anchor.Name)))')]))),
     (S, A('ordered = (f.Sort == "distance" && anchor != null) ? hits.OrderBy(x => x.DistanceKm) : hits.OrderBy(x => x.Name)')),
     (S, R('return new PlaceSearchPage(f, anchor, ordered.Skip((f.Page - 1) * 20).Take(20), ordered.Count, notices)'))],

    # U08 DanhMucService.LayChiTiet
    [(S, A('q = db.DiaDiemDuLich.Where(x => x.MaDiaDiem == id && x.DangHienThi)'))]
    + sql('dd = await q.SingleOrDefaultAsync()', 'SELECT … FROM DiaDiemDuLich WHERE MaDiaDiem = @id AND DangHienThi = 1')
    + [(S, R('return dd'))],

    # U09 BranchService.Detail
    [(S, A('q = PublicBranches().Where(x => x.Id == id)'))]
    + sql('b = await q.SingleOrDefaultAsync()', 'SELECT … FROM CoSoDichVu WHERE Id = @id AND Status = \'Approved\' AND …')
    + [(S, chan('b != null', 'return null')),
       (S, A('ids = DichVuCoSo.Where(x => x.BranchId == id).Select(x => x.ServiceId)'))]
    + sql('services = await PublicServices().Where(x => ids.Contains(x.MaDichVu)).OrderBy(x => x.TenDichVu).ToListAsync()',
          'SELECT … FROM DichVuDuLich WHERE MaDichVu IN (SELECT ServiceId FROM DichVuCoSo WHERE BranchId = @id) AND … ORDER BY TenDichVu')
    + [(S, A('pos = await Position(b.Latitude, b.Longitude, b.LocationSource, b.LocationExpiresAt, b.GooglePlaceId)')),
       (S, neu('catch BusinessException', A('warning = "Vị trí liên kết Google cần được cập nhật…"'))),
       (S, neu('pos == null && b.LocationSource == "Google" && !maps.MapsReady', A('warning = "Vị trí của cơ sở này có trong liên kết Google Maps."')))]
    + sql('ncc = await db.NhaCungCapDichVu.SingleAsync(x => x.MaNhaCungCap == b.ProviderId)',
          'SELECT … FROM NhaCungCapDichVu WHERE MaNhaCungCap = @ProviderId')
    + [(S, R('return new BranchPublicPage(b, ncc, services, pos, warning)'))],

    # U10 QuanLyDichVuService.LayChiTiet
    [(S, A('q = PublicServices().Where(x => x.MaDichVu == id)'))]
    + sql('dv = await q.SingleOrDefaultAsync()', 'SELECT … FROM DichVuDuLich WHERE MaDichVu = @id AND TrangThaiCongBo = \'DaDuyet\' AND …')
    + [(S, R('return dv'))],

    # U11 ReviewService.PublicFeed
    [(S, A('service = await travel.PublicService(serviceId)')),
     (S, chan('page >= 1 && page <= 100000', 'throw new BusinessException("Trang không hợp lệ.", 400)')),
     (S, A('query = from r in DanhGiaDichVu join y in YeuCauDatDichVu on r.MaYeuCau equals y.MaYeuCau where y.MaDichVu == serviceId && r.TrangThai == "DaDuyet" && y.TrangThai in {HoanThanh, ThucHienMotPhan, DaXacNhan} && !KetQuaCungCapDichVu.Any(k => k.MaYeuCau == y.MaYeuCau && k.TrangThaiKiemTra == ChoKiemTra) select r'))]
    + sql('total = await query.CountAsync(); average = await query.AverageAsync(x => (double?)x.SoSao)',
          'SELECT COUNT(*), AVG(SoSao) FROM DanhGiaDichVu r JOIN YeuCauDatDichVu y ON … WHERE …')
    + sql('items = await query.OrderByDescending(x => x.ThoiDiemTao).Skip((page - 1) * 20).Take(20).Select(x => … PhanHoiNCC = x.TrangThaiPhanHoi == "DaDuyet" ? x.PhanHoiNCC : null).ToListAsync()',
          'SELECT … FROM DanhGiaDichVu r JOIN YeuCauDatDichVu y ON … WHERE … ORDER BY ThoiDiemTao DESC OFFSET @skip ROWS FETCH NEXT 20 ROWS ONLY')
    + [(S, R('return new ReviewFeed(service, items, total, average, page)'))],

    # U12 QaService.List
    [(S, A('qu = db.DonViHanhChinh.Where(u => u.Id == donViId)'))]
    + sql('unit = await qu.SingleOrDefaultAsync()', 'SELECT … FROM DonViHanhChinh WHERE Id = @donViId')
    + [(S, chan('unit != null', 'throw new BusinessException("Không tìm thấy điểm đến.", 404)')),
       (S, A('q = db.CauHoi.Where(c => c.DonViId == donViId && c.DeletedAt == null)'))]
    + sql('total = await q.CountAsync(); rows = await q.OrderByDescending(c => c.Id).Skip((page - 1) * 15).Take(15).ToListAsync()',
          'SELECT … FROM CauHoi WHERE DonViId = @donViId AND DeletedAt IS NULL ORDER BY Id DESC OFFSET @skip ROWS FETCH NEXT 15 ROWS ONLY')
    + sql('counts = await TraLoi.Where(a => ids.Contains(a.QuestionId) && a.DeletedAt == null).GroupBy(a => a.QuestionId).Select(g => new { g.Key, N = g.Count() }).ToListAsync()',
          'SELECT QuestionId, COUNT(*) FROM TraLoi WHERE QuestionId IN (@ids) AND DeletedAt IS NULL GROUP BY QuestionId')
    + [(S, A('names = await Names(rows.Select(r => r.AuthorId))')),
       (S, R('return new QaListPage(unit, rows.Select(r => new QuestionRow(r, names[r.AuthorId], counts[r.Id], r.AcceptedAnswerId != null)), total)'))],

    # U13 DiscoveryService.Detail (phần kinh nghiệm)
    [(S, A('q = db.DiscoveryExperience.Where(x => x.EntryId == id && (x.Status == "Published" || x.OwnerId == Me && Me > 0))')),
     (S, neu('topic != null', A('q = q.Where(x => x.Topics.Contains(topic))')))]
    + sql('experiences = await q.OrderByDescending(x => x.VisitedOn).Take(30).ToListAsync()',
          'SELECT TOP 30 … FROM DiscoveryExperience WHERE EntryId = @id AND … ORDER BY VisitedOn DESC')
    + [(S, R('return experiences'))],
]

assert len(CODE) == len(W.U)
for u, f in zip(W.U, CODE):
    u['flow'] = f
