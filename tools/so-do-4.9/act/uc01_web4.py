"""UC01 – 4 unit: hàm Service mà Controller gọi ở mỗi bước SUC (1.1.1, 3.1.1, A1.1.1, 6.1.1), thiết kế theo mã website.
Lời gọi tới lớp thực thể / CSDL trên sequence (1.1.2, 3.3–3.6, A1.2–A1.3, 6.2–6.7) là các bước bên trong unit.
Activity ghi theo mã: hành động là câu lệnh, canh gác là biểu thức, làn CSDL là câu SQL. Làn: Service | Model (EF Core) | CSDL."""
from activity import A, R, If, Loop

S, M, D = 0, 1, 2
LANES = ['Service', 'Model', 'CSDL']
E = 'else'


def neu(c, *x):
    return If(c, E, list(x), [])


def chan(ok, tra):
    return If(ok, E, [], [R(tra)])


def sql(lenh, cau):
    return [(M, A(lenh)), (D, A(cau))]


U = [
    dict(ma='UC01-U01', so='1.1.1', tk='TraCuuThongTinService.moTraCuu()', lop='TimKiemThongTinService', ham='MoTimKiemAsync',
         sig='MoTimKiemAsync(): List<string>',
         kieu='Phương thức public của TimKiemThongTinService (ITimKiemThongTinService)',
         muc_dich='Mở chức năng tra cứu: cung cấp danh sách điểm đến (khu vực) cho ô chọn tiêu chí (SUC bước 1–2).',
         chuc_nang='Lấy khu vực của địa điểm đang hiển thị hợp với khu vực phục vụ của dịch vụ đang công bố, bỏ trùng, sắp theo tên.',
         con='DanhMucService.LayDanhMucKhuVuc; NghiepVuService.PublicServices (điều kiện dịch vụ công bố)',
         goi='TraCuuThongTinController.MoTimKiem, TraCuu (UC01)',
         vao='Không có', ra='List<string>: tên khu vực, không trùng, theo thứ tự chữ cái',
         tai_nguyen='CSDL',
         du_lieu='DiaDiemDuLich (KhuVuc, DangHienThi); DichVuDuLich (KhuVucPhucVu, TrangThaiCongBo); NhaCungCapDichVu; TaiKhoan',
         khac='Thiết kế trả danh sách điểm đến và loại thông tin; website trả tên khu vực (loại thông tin lấy từ danh mục cố định).',
         flow=[(S, chan('!cache.TryGetValue("DanhMuc.KhuVuc", out ds)', 'return ds')),
               (S, A('q = db.DiaDiemDuLich.Where(x => x.DangHienThi).Select(x => x.KhuVuc)'
                     '.Union(PublicServices().Select(x => x.KhuVucPhucVu)).Distinct().OrderBy(x => x)'))]
              + sql('ds = await q.ToListAsync()',
                    'SELECT KhuVuc FROM DiaDiemDuLich WHERE DangHienThi = 1 UNION SELECT KhuVucPhucVu FROM DichVuDuLich WHERE TrangThaiCongBo = \'DaDuyet\' AND … ORDER BY 1')
              + [(S, A('cache.Set("DanhMuc.KhuVuc", ds, TimeSpan.FromMinutes(10))')), (S, R('return ds'))]),

    dict(ma='UC01-U02', so='3.1.1', tk='TraCuuThongTinService.traCuu(tieuChi)', lop='TimKiemThongTinService', ham='TraCuuAsync',
         sig='TraCuuAsync(q: string?, region: string?, type: string?, min: decimal?, max: decimal?, page: int = 1): (List<DichVuDuLich>, List<DiaDiemDuLich>)',
         kieu='Phương thức public của TimKiemThongTinService (ITimKiemThongTinService)',
         muc_dich='Tra cứu dịch vụ và địa điểm theo tiêu chí khách nhập (SUC bước 3–5, BR01-1, ngoại lệ E1).',
         chuc_nang='Kiểm tra quyền và tiêu chí (lỗi 0101-01); tìm dịch vụ đang công bố của nhà cung cấp đang hoạt động theo từ khóa, khu vực, loại, khoảng giá; '
                   'tìm địa điểm đang hiển thị theo từ khóa, khu vực (chọn loại dịch vụ hoặc lọc giá thì không có địa điểm); mỗi danh sách một trang 20 dòng.',
         con='MoTimKiemAsync (U01) để kiểm tra khu vực; DanhMuc.ChuanHoa, DanhMuc.Ten; PublicServices',
         goi='TraCuuThongTinController.TraCuu (UC01); TravelService.Explore',
         vao='q: từ khóa (≤ 100 ký tự); region: khu vực; type: loại ("DiaDiem" hoặc loại dịch vụ); min, max: giá 0–1.000.000.000, min ≤ max; page ≥ 1',
         ra='(Services: tối đa 20 DichVuDuLich, Places: tối đa 20 DiaDiemDuLich); BusinessException 403 khi không có quyền, mã 0101-01 khi tiêu chí sai',
         tai_nguyen='CSDL',
         du_lieu='DichVuDuLich (TenDichVu, MoTa, KhuVucPhucVu, LoaiDichVu, GiaThamKhao, TrangThaiCongBo); NhaCungCapDichVu (TrangThaiXacMinh, TrangThaiQuyenHoatDong); TaiKhoan; DiaDiemDuLich (TenDiaDiem, MoTa, KhuVuc, DangHienThi)',
         khac='Thiết kế tìm cả cơ sở (3.4) và lọc nhà cung cấp bằng hàm riêng (3.6); website lọc nhà cung cấp ngay trong truy vấn dịch vụ, cơ sở do PlaceSearchService.Search (U03) tìm. '
              'Thông báo không có kết quả (A2) do View xử lý khi hai danh sách rỗng.',
         flow=[(S, chan('SucAccess.Allows(User, TravelSearch)', 'throw new BusinessException(403)')),
               (S, A('type = DanhMuc.ChuanHoa(type)')),
               (S, chan('q.Length <= 100 && page >= 1 && 0 <= min, max <= 1e9 && min <= max && type in {"", "DiaDiem", LoaiDichVu} '
                        '&& (region == "" || (await MoTimKiemAsync()).Contains(region))', 'throw new BusinessException("0101-01")')),
               (S, A('t = new TieuChiTraCuu(q?.Trim(), region, type, min, max, page)')),
               (S, A('qDv = PublicServices().Where(x => (t.TuKhoa == null || x.TenDichVu.Contains(t.TuKhoa) || x.MoTa.Contains(t.TuKhoa)) '
                     '&& (t.KhuVuc == null || x.KhuVucPhucVu == t.KhuVuc) && (t.Loai == null || x.LoaiDichVu == t.Loai || x.LoaiDichVu == DanhMuc.Ten(t.Loai)) '
                     '&& (t.GiaTu == null || x.GiaThamKhao >= t.GiaTu) && (t.GiaDen == null || x.GiaThamKhao <= t.GiaDen))'))]
              + sql('dsDichVu = await qDv.OrderBy(x => x.TenDichVu).ThenBy(x => x.MaDichVu).Skip((page - 1) * 20).Take(20).ToListAsync()',
                    'SELECT … FROM DichVuDuLich WHERE TrangThaiCongBo = \'DaDuyet\' AND EXISTS (SELECT … FROM NhaCungCapDichVu …) AND … ORDER BY TenDichVu OFFSET @skip ROWS FETCH NEXT 20 ROWS ONLY')
              + [(S, A('qDd = db.DiaDiemDuLich.Where(x => x.DangHienThi && (t.TuKhoa == null || x.TenDiaDiem.Contains(t.TuKhoa) || x.MoTa.Contains(t.TuKhoa)) '
                       '&& (t.KhuVuc == null || x.KhuVuc == t.KhuVuc))')),
                 (S, neu('t.Loai != "" && t.Loai != "DiaDiem" || t.GiaTu != null || t.GiaDen != null', A('qDd = qDd.Where(x => false)')))]
              + sql('dsDiaDiem = await qDd.OrderBy(x => x.TenDiaDiem).ThenBy(x => x.MaDiaDiem).Skip((page - 1) * 20).Take(20).ToListAsync()',
                    'SELECT … FROM DiaDiemDuLich WHERE DangHienThi = 1 AND … ORDER BY TenDiaDiem OFFSET @skip ROWS FETCH NEXT 20 ROWS ONLY')
              + [(S, R('return (dsDichVu, dsDiaDiem)'))]),

    dict(ma='UC01-U03', so='A1.1.1', tk='TraCuuThongTinService.timGanViTri(viTri)', lop='PlaceSearchService', ham='Search',
         sig='Search(f: PlaceSearchFilter, ct: CancellationToken): PlaceSearchPage',
         kieu='Phương thức public của PlaceSearchService',
         muc_dich='Tìm cơ sở dịch vụ đã công bố theo bộ lọc và quanh vị trí khách chọn trên bản đồ (SUC bước 4–5, luồng A1).',
         chuc_nang='Kiểm tra bộ lọc; xác định mốc (vị trí); lọc cơ sở công bố theo địa giới, loại, từ khóa không dấu, tiện ích (tối đa 500); '
                   'với từng cơ sở lấy vị trí, tính khoảng cách, bỏ cơ sở ngoài bán kính; thêm gợi ý bên ngoài (Google hoặc Goong) quanh mốc; '
                   'sắp gần trước hoặc theo tên; lấy 8 mốc địa điểm gợi ý; trả trang 20 kết quả.',
         con='Anchor, BranchService.PublicBranches, BranchService.Position, BranchService.PublicLandmarks, Distance, PlaceText.Normalize, '
             'DiaGioiService.SubtreeQuery, GoogleMapsClient.Nearby, OpenMapPlaces.Nearby',
         goi='TraCuuThongTinController.MoTimKiem, TraCuu (UC01); PlacesController.Index (trang khám phá)',
         vao='f: PlaceSearchFilter (Q ≤ 200 ký tự, Category, Area, AnchorKind, AnchorId, Lat, Lng, RadiusKm 0,1–50, Mode, Sort, IncludeGoogle, tiện ích, Page 1–1000)',
         ra='PlaceSearchPage: mốc, trang 20 kết quả kèm khoảng cách, 8 mốc gợi ý, tổng số, số cơ sở thiếu vị trí, thông báo; BusinessException 400 khi bộ lọc sai',
         tai_nguyen='CSDL; dịch vụ bản đồ Google Maps / Goong',
         du_lieu='CoSoDichVu (Name, Address, Region, Summary, Type, DonViId, Latitude, Longitude, LocationSource, LocationExpiresAt, GooglePlaceId, tiện ích); DichVuCoSo; DichVuDuLich; MocDiaDiem',
         khac='Thiết kế tìm riêng địa điểm (A1.2) và cơ sở (A1.3) gần vị trí; website chỉ tính khoảng cách cho cơ sở, địa điểm là mốc để chọn làm tâm; '
              'một hàm phục vụ cả tìm theo bộ lọc và tìm quanh vị trí; vị trí hết hạn được làm mới tối đa 10 lần mỗi lượt.',
         flow=[(S, chan('Categories.ContainsKey(f.Category) && 0.1 <= f.RadiusKm <= 50 && 1 <= f.Page <= 1000 && f.Q.Length <= 200',
                        'throw new BusinessException("Điều kiện tìm kiếm không hợp lệ.", 400)')),
               (S, A('f.Q = IsNullOrWhiteSpace(f.Q) ? null : f.Q.Trim()')),
               (S, neu('f.Category == "" && f.Q != null',
                       A('f.Category = Normalize(f.Q) switch { "quan an" … => "AnUong", "khach san" … => "LuuTru", "thue xe" => "PhuongTien", _ => "" }'),
                       If('f.Category != ""', E, [A('f.Q = null')], []))),
               (S, A('anchor = await Anchor(f, ct)')),
               (S, neu('catch BusinessException e (e.Status == 422 || e.Status == 503)',
                       A('notices.Add(e.Message + " Hãy chọn mốc khác…"); anchor = null; f.AnchorKind = f.Lat = f.Lng = null'))),
               (S, A('source = branches.PublicBranches()')),
               (S, neu('f.Area != null', A('source = source.Where(x => geo.SubtreeQuery(f.Area).Contains(x.DonViId))'))),
               (S, neu('anchor != null', A('source = source.Where(x => x.Id != anchor.Id && x.GooglePlaceId != anchor.GooglePlaceId)'))),
               (S, neu('f.Category != ""', A('source = source.Where(x => x.Type == f.Category || DichVuCoSo.Any(l => l.BranchId == x.Id && s.LoaiDichVu == f.Category))'))),
               (S, neu('f.Q != null', A('q = Normalize(f.Q); source = source.Where(x => CI_AI(x.Name, x.Address, x.Region, x.Summary, s.TenDichVu).Contains(q))'))),
               (S, A('source = source.Where(x => (!f.Parking || x.Parking) && (!f.VegetarianOptions || x.VegetarianOptions) && (!f.VeganOnly || x.VeganOnly) && (!f.AccessibleEntrance || x.AccessibleEntrance))'))]
              + sql('rows = await source.OrderBy(x => x.Name).Take(501).ToListAsync()',
                    'SELECT TOP 501 … FROM CoSoDichVu WHERE Status = \'Approved\' AND … ORDER BY Name')
              + [(S, neu('rows.Count > 500', A('rows = rows.Take(500); notices.Add("Có nhiều cơ sở phù hợp…")')))]
              + sql('links = await DichVuCoSo.Where(x => ids.Contains(x.BranchId)).ToListAsync(); services = await PublicServices().Where(x => serviceIds.Contains(x.MaDichVu)).ToDictionaryAsync(x => x.MaDichVu)',
                    'SELECT … FROM DichVuCoSo WHERE BranchId IN (@ids); SELECT … FROM DichVuDuLich WHERE MaDichVu IN (@serviceIds) AND …')
              + [(S, Loop('foreach b in rows', 'hết rows', [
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
                 (S, A('lq = branches.PublicLandmarks().Where(x => (f.Area == null || geo.SubtreeQuery(f.Area).Contains(x.DonViId)) && (f.Q == null || CI_AI(x.Name, x.Region).Contains(q)))'))]
              + sql('landmarks = await lq.OrderBy(x => x.Name).Take(8).ToListAsync()',
                    'SELECT TOP 8 … FROM MocDiaDiem WHERE IsPublished = 1 AND … ORDER BY Name')
              + [(S, R('return new PlaceSearchPage(f, anchor, ordered.Skip((f.Page - 1) * 20).Take(20), landmarks, ordered.Count, missing, notices)'))]),

    dict(ma='UC01-U04', so='6.1.1', tk='TraCuuThongTinService.xemChiTiet(loai, ma)', lop='TimKiemThongTinService', ham='XemChiTietAsync',
         sig='XemChiTietAsync(loai: string, maMuc: long): ThongTinDuLich',
         kieu='Phương thức public của TimKiemThongTinService (ITimKiemThongTinService)',
         muc_dich='Lấy thông tin chi tiết của một kết quả khách chọn (SUC bước 6–7, ngoại lệ E2).',
         chuc_nang='Kiểm tra quyền và loại; với địa điểm: đọc địa điểm đang hiển thị và các dịch vụ đang công bố tại địa điểm; '
                   'với dịch vụ: đọc dịch vụ đang công bố và nhà cung cấp của nó; mục không còn hiển thị hoặc không còn công bố thì báo lỗi 0101-03.',
         con='DanhMucService.LayChiTiet; QuanLyDichVuService.LayChiTiet; PublicServices; Find<NhaCungCapDichVu>',
         goi='XemChiTietThongTinController.XemChiTiet (UC01); ExploreController.Place (trang địa điểm)',
         vao='loai: "DiaDiem" hoặc "DichVu"; maMuc: long – mã địa điểm hoặc mã dịch vụ',
         ra='ThongTinDuLich (DiaDiem, DichVu, NhaCungCap, DichVuTaiDiem); BusinessException 403 khi không có quyền, mã 0101-03 khi loại sai hoặc mục không còn hiển thị',
         tai_nguyen='CSDL',
         du_lieu='DiaDiemDuLich (mọi cột, DangHienThi); DichVuDuLich (mọi cột, MaDiaDiem, TrangThaiCongBo); NhaCungCapDichVu',
         khac='Thiết kế gồm cả cơ sở (6.3), đánh giá, câu hỏi, bài kinh nghiệm (6.5–6.7); trên website trang cơ sở do BranchService.Detail phục vụ, '
              'đánh giá, câu hỏi, kinh nghiệm do các khối riêng của trang chi tiết tải.',
         flow=[(S, chan('SucAccess.Allows(User, TravelSearch)', 'throw new BusinessException(403)')),
               (S, chan('loai == "DiaDiem" || loai == "DichVu"', 'throw new BusinessException("0101-03")')),
               (S, If('loai == "DiaDiem"', E,
                      [A('q = db.DiaDiemDuLich.Where(x => x.MaDiaDiem == maMuc && x.DangHienThi)')],
                      [A('q = PublicServices().Where(x => x.MaDichVu == maMuc)')]))]
              + sql('muc = await q.SingleOrDefaultAsync()',
                    'SELECT … FROM DiaDiemDuLich WHERE MaDiaDiem = @maMuc AND DangHienThi = 1 | SELECT … FROM DichVuDuLich WHERE MaDichVu = @maMuc AND TrangThaiCongBo = \'DaDuyet\' AND …')
              + [(S, chan('muc != null', 'throw new BusinessException("0101-03")')),
                 (S, If('loai == "DiaDiem"', E,
                        [A('qPhu = PublicServices().Where(x => x.MaDiaDiem == maMuc).OrderBy(x => x.TenDichVu).ThenBy(x => x.MaDichVu)')],
                        [A('qPhu = db.NhaCungCapDichVu.Where(x => x.MaNhaCungCap == muc.MaNhaCungCap)')]))]
              + sql('phu = await qPhu.ToListAsync()',
                    'SELECT … FROM DichVuDuLich WHERE MaDiaDiem = @maMuc AND … ORDER BY TenDichVu | SELECT … FROM NhaCungCapDichVu WHERE MaNhaCungCap = @ma')
              + [(S, R('return loai == "DiaDiem" ? new ThongTinDuLich(muc, null, null, phu) : new ThongTinDuLich(null, muc, phu[0], [])'))]),
]
