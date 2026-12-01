"""UC01 – activity dạng hình thức để máy đọc: hành động 'kết quả = thao tác(tham số)', điều kiện là biểu thức logic
ngắn trên biến; mỗi hình thoi [điều kiện]/[else]. Ô giữ ngắn: kiểm tra nhiều ràng buộc gói vào một lời gọi
(vd KiemTraTieuChi), ràng buộc cụ thể ghi ở bảng đặc tả. Làn: Service | Model | CSDL (| dịch vụ ngoài)."""
from grid_act import N, E

S, M, D, B = 0, 1, 2, 3


def a(i, lane, row, text, col=0):
    return N(i, 'action', lane, row, col, text)


def k(i, lane, row, col=0):
    return N(i, 'decision', lane, row, col)


def loi(dec, row, text, guard):
    """Nhánh lỗi: hình thoi → ô báo lỗi bên trái (cột 0) → kênh mép trái → nút kết thúc chung 'f'."""
    return ([a(f'{dec}_e', S, row, text, 0)],
            [E(dec, f'{dec}_e', guard, out='left', inn='right'), E(f'{dec}_e', 'f', out='left', inn='left', chan='left')])


GRID = []

# U01 MoTimKiemAsync(): List<string>
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     a('m1', M, 1, 'dsKhuVuc = DanhMuc.LayDanhMucKhuVuc()'),
     a('d1', D, 2, 'SELECT DiaDiemDuLich, DichVuDuLich'),
     a('s1', S, 3, 'return dsKhuVuc'),
     N('f', 'final', S, 4)],
    [E('i', 'm1'), E('m1', 'd1'), E('d1', 's1'), E('s1', 'f')]))

# U02 TraCuuAsync(q, region, type, min, max, page)
n1, e1 = loi('k1', 5, 'throw BusinessException("0101-01")', '!hopLe')
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     k('k0', S, 1),
     a('m0', M, 2, 'dsKhuVuc = DanhMuc.LayDanhMucKhuVuc()'),
     a('d0', D, 3, 'SELECT DiaDiemDuLich, DichVuDuLich'),
     a('v1', S, 4, 'hopLe = KiemTraTieuChi(q, type, min, max, page, region)'),
     k('k1', S, 5), *n1,
     a('s1', S, 6, 't = TieuChiTraCuu(q, region, type, min, max, page)'),
     a('m1', M, 7, 'dsDichVu = DichVu.TimDichVu(t)'),
     a('d1', D, 8, 'SELECT DichVuDuLich JOIN NhaCungCapDichVu'),
     k('k2', S, 9),
     a('s2', S, 10, 'dsDiaDiem = []'),
     a('m2', M, 10, 'dsDiaDiem = DiaDiem.TimDiaDiem(t)'),
     a('d2', D, 11, 'SELECT DiaDiemDuLich'),
     k('g2', S, 12),
     a('s3', S, 13, 'return (dsDichVu, dsDiaDiem)'),
     N('f', 'final', S, 14)],
    [E('i', 'k0'),
     E('k0', 'm0', 'region != null', out='right'), E('k0', 'v1', 'else'),
     E('m0', 'd0'), E('d0', 'v1', inn='right'),
     E('v1', 'k1'), *e1, E('k1', 's1', 'else'),
     E('s1', 'm1'), E('m1', 'd1'), E('d1', 'k2'),
     E('k2', 's2', 'type in LoaiDichVu or min != null or max != null'),
     E('k2', 'm2', 'else', out='right'),
     E('m2', 'd2'), E('s2', 'g2'), E('d2', 'g2', inn='right'),
     E('g2', 's3'), E('s3', 'f')]))

# U03 Search(f, ct)
n1, e1 = loi('k1', 2, 'throw BusinessException(400)', '!hopLe')
GRID.append((['PlaceSearchService', 'Model', 'CSDL', 'Google Maps / Goong'],
    [N('i', 'initial', S, 0),
     a('v1', S, 1, 'hopLe = KiemTraBoLoc(f)'),
     k('k1', S, 2), *n1,
     a('s1', S, 3, 'f.Q = ChuanHoa(f.Q)'),
     k('k2', S, 4), a('s2', S, 4, 'f.Category = SuyLoai(f.Q)', 1),
     k('g2', S, 5),
     a('m1', M, 6, 'moc = Anchor(f)'),
     a('d1', D, 7, 'SELECT MocDiaDiem, CoSoDichVu'),
     k('k3', S, 8), a('s3', S, 8, 'moc = null', 1),
     k('g3', S, 9),
     a('m2', M, 10, 'rows = PublicBranches().Loc(f, moc).Take(501)'),
     a('d2', D, 11, 'SELECT CoSoDichVu JOIN DichVuCoSo'),
     k('k4', S, 12), a('s4', S, 12, 'rows = rows.Take(500)', 1),
     k('g4', S, 13),
     k('lp', S, 14),
     k('k5', S, 15),
     a('s5', S, 16, 'd = Distance(moc, Position(b))'),
     k('k6', S, 17),
     a('s6', S, 18, 'hits.Add(b, d)'),
     k('g6', S, 19),
     k('k7', S, 20),
     a('b1', B, 21, 'goiY = Nearby(moc, f.RadiusKm)'),
     a('s7', S, 22, 'hits.AddRange(goiY)', 1),
     k('g7', S, 23),
     a('s8', S, 24, 'hits = SapXep(hits, f.Sort)'),
     a('m3', M, 25, 'mocGoiY = PublicLandmarks().Loc(f).Take(8)'),
     a('d3', D, 26, 'SELECT MocDiaDiem'),
     a('s9', S, 27, 'return PlaceSearchPage(hits, f.Page, moc, mocGoiY)'),
     N('f', 'final', S, 28)],
    [E('i', 'v1'), E('v1', 'k1'), *e1, E('k1', 's1', 'else'),
     E('s1', 'k2'),
     E('k2', 's2', 'f.Category == "" and f.Q != null', out='right', inn='left'), E('k2', 'g2', 'else'),
     E('s2', 'g2', inn='right'),
     E('g2', 'm1'), E('m1', 'd1'), E('d1', 'k3'),
     E('k3', 's3', 'lỗi 422 or 503', out='right', inn='left'), E('k3', 'g3', 'else'), E('s3', 'g3', inn='right'),
     E('g3', 'm2'), E('m2', 'd2'), E('d2', 'k4'),
     E('k4', 's4', 'rows.Count > 500', out='right', inn='left'), E('k4', 'g4', 'else'), E('s4', 'g4', inn='right'),
     E('g4', 'lp'), E('lp', 'k5'),
     E('k5', 's5', 'còn b in rows'), E('s5', 'k6'),
     E('k6', 's6', 'moc == null or d <= f.RadiusKm'),
     E('k6', 'g6', 'else', out='right', inn='right', off=20),
     E('s6', 'g6'), E('g6', 'lp', inn='left', back=0),
     E('k5', 'k7', 'else', out='right', inn='top', off=60),
     E('k7', 'b1', 'moc != null and f.IncludeGoogle', out='right'), E('k7', 'g7', 'else'),
     E('b1', 's7', out='bottom', inn='right'), E('s7', 'g7', inn='right'),
     E('g7', 's8'), E('s8', 'm3'), E('m3', 'd3'), E('d3', 's9'), E('s9', 'f')]))

# U04 XemChiTietAsync(loai, maMuc)
n1, e1 = loi('k1', 1, 'throw BusinessException("0101-03")', 'loai not in {"DiaDiem", "DichVu"}')
n2, e2 = loi('k2', 6, 'throw BusinessException("0101-03")', 'muc == null')
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     k('k1', S, 1), *n1,
     k('k3', S, 2),
     a('m1', M, 3, 'muc = DanhMuc.LayChiTiet(maMuc)'),
     a('m2', M, 3, 'muc = DichVu.LayChiTiet(maMuc)', 1),
     a('d1', D, 4, 'SELECT DiaDiemDuLich'),
     a('d2', D, 4, 'SELECT DichVuDuLich JOIN NhaCungCapDichVu', 1),
     k('g1', S, 5),
     k('k2', S, 6), *n2,
     k('k4', S, 7),
     a('m3', M, 8, 'phu = DichVu.TimTaiDiaDiem(maMuc)'),
     a('m4', M, 8, 'phu = Find<NhaCungCapDichVu>(muc.MaNhaCungCap)', 1),
     a('d3', D, 9, 'SELECT DichVuDuLich'),
     a('d4', D, 9, 'SELECT NhaCungCapDichVu', 1),
     k('g2', S, 10),
     a('s1', S, 11, 'return ThongTinDuLich(muc, phu)'),
     N('f', 'final', S, 12)],
    [E('i', 'k1'), *e1, E('k1', 'k3', 'else'),
     E('k3', 'm1', 'loai == "DiaDiem"'), E('k3', 'm2', 'else', out='right'),
     E('m1', 'd1'), E('m2', 'd2', out='right'),
     E('d1', 'g1'), E('d2', 'g1', inn='right'),
     E('g1', 'k2'), *e2, E('k2', 'k4', 'else'),
     E('k4', 'm3', 'loai == "DiaDiem"'), E('k4', 'm4', 'else', out='right'),
     E('m3', 'd3'), E('m4', 'd4', out='right'),
     E('d3', 'g2'), E('d4', 'g2', inn='right'),
     E('g2', 's1'), E('s1', 'f')]))


# luồng chính của làn Service ở cột 1 (cột 0 dành cho ô báo lỗi), mọi nhánh kết thúc ở một nút 'f'
for _lanes, _nodes, _edges in GRID:
    for _n in _nodes:
        if _n.lane == S and not _n.id.endswith('_e'):
            _n.col += 1
