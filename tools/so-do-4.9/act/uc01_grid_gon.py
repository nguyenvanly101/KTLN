"""UC01 – activity gọn: cấu trúc như bản cho máy đọc (ba làn Service | Model | CSDL, đủ nhánh rẽ, một nút kết thúc),
nhưng mỗi ô và mỗi điều kiện chỉ vài chữ để biết có bước gì; chi tiết để ở bảng đặc tả."""
from grid_act import N, E

S, M, D, B = 0, 1, 2, 3


def a(i, lane, row, text, col=0):
    return N(i, 'action', lane, row, col, text)


def k(i, lane, row, col=0):
    return N(i, 'decision', lane, row, col)


def loi(dec, row, text, guard):
    """Nhánh lỗi: hình thoi → ô báo lỗi bên trái → kênh mép trái → nút kết thúc chung 'f'."""
    return ([a(f'{dec}_e', S, row, text, 0)],
            [E(dec, f'{dec}_e', guard, out='left', inn='right'), E(f'{dec}_e', 'f', out='left', inn='left', chan='left')])


GRID = []

# U01 MoTimKiemAsync
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     a('m1', M, 1, 'Lấy danh sách khu vực'),
     a('d1', D, 2, 'SELECT DiaDiemDuLich, DichVuDuLich'),
     a('s1', S, 3, 'Trả danh sách khu vực'),
     N('f', 'final', S, 4)],
    [E('i', 'm1'), E('m1', 'd1'), E('d1', 's1'), E('s1', 'f')]))

# U02 TraCuuAsync
n1, e1 = loi('k1', 5, 'Báo lỗi 0101-01', 'tiêu chí sai')
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     k('k0', S, 1),
     a('m0', M, 2, 'Lấy danh sách khu vực'),
     a('d0', D, 3, 'SELECT DiaDiemDuLich, DichVuDuLich'),
     a('v1', S, 4, 'Kiểm tra tiêu chí'),
     k('k1', S, 5), *n1,
     a('m1', M, 6, 'Tìm dịch vụ'),
     a('d1', D, 7, 'SELECT DichVuDuLich'),
     k('k2', S, 8),
     a('s2', S, 9, 'Để trống địa điểm'),
     a('m2', M, 9, 'Tìm địa điểm'),
     a('d2', D, 10, 'SELECT DiaDiemDuLich'),
     k('g2', S, 11),
     a('s3', S, 12, 'Trả dịch vụ, địa điểm'),
     N('f', 'final', S, 13)],
    [E('i', 'k0'),
     E('k0', 'm0', 'có khu vực', out='right'), E('k0', 'v1', 'không'),
     E('m0', 'd0'), E('d0', 'v1', inn='right'),
     E('v1', 'k1'), *e1, E('k1', 'm1', 'hợp lệ'),
     E('m1', 'd1'), E('d1', 'k2'),
     E('k2', 's2', 'lọc loại dịch vụ, giá'),
     E('k2', 'm2', 'không', out='right'),
     E('m2', 'd2'), E('s2', 'g2'), E('d2', 'g2', inn='right'),
     E('g2', 's3'), E('s3', 'f')]))

# U03 Search
n1, e1 = loi('k1', 2, 'Báo lỗi 400', 'bộ lọc sai')
GRID.append((['PlaceSearchService', 'Model', 'CSDL', 'Google Maps / Goong'],
    [N('i', 'initial', S, 0),
     a('v1', S, 1, 'Kiểm tra bộ lọc'),
     k('k1', S, 2), *n1,
     a('s1', S, 3, 'Chuẩn hóa từ khóa'),
     k('k2', S, 4), a('s2', S, 4, 'Suy loại từ từ khóa', 1),
     k('g2', S, 5),
     a('m1', M, 6, 'Lấy mốc'),
     a('d1', D, 7, 'SELECT MocDiaDiem, CoSoDichVu'),
     k('k3', S, 8), a('s3', S, 8, 'Bỏ mốc', 1),
     k('g3', S, 9),
     a('m2', M, 10, 'Lọc cơ sở công bố'),
     a('d2', D, 11, 'SELECT CoSoDichVu'),
     k('k4', S, 12), a('s4', S, 12, 'Giữ 500 cơ sở', 1),
     k('g4', S, 13),
     k('lp', S, 14),
     k('k5', S, 15),
     a('s5', S, 16, 'Tính khoảng cách'),
     k('k6', S, 17),
     a('s6', S, 18, 'Thêm vào kết quả'),
     k('g6', S, 19),
     k('k7', S, 20),
     a('b1', B, 21, 'Tìm quanh mốc'),
     a('s7', S, 22, 'Thêm gợi ý', 1),
     k('g7', S, 23),
     a('s8', S, 24, 'Sắp xếp kết quả'),
     a('m3', M, 25, 'Lấy mốc gợi ý'),
     a('d3', D, 26, 'SELECT MocDiaDiem'),
     a('s9', S, 27, 'Trả trang kết quả'),
     N('f', 'final', S, 28)],
    [E('i', 'v1'), E('v1', 'k1'), *e1, E('k1', 's1', 'hợp lệ'),
     E('s1', 'k2'),
     E('k2', 's2', 'chưa có loại', out='right', inn='left'), E('k2', 'g2', 'đã có'),
     E('s2', 'g2', inn='right'),
     E('g2', 'm1'), E('m1', 'd1'), E('d1', 'k3'),
     E('k3', 's3', 'mốc lỗi', out='right', inn='left'), E('k3', 'g3', 'mốc hợp lệ'), E('s3', 'g3', inn='right'),
     E('g3', 'm2'), E('m2', 'd2'), E('d2', 'k4'),
     E('k4', 's4', 'quá 500', out='right', inn='left'), E('k4', 'g4', 'không'), E('s4', 'g4', inn='right'),
     E('g4', 'lp'), E('lp', 'k5'),
     E('k5', 's5', 'còn cơ sở'), E('s5', 'k6'),
     E('k6', 's6', 'trong bán kính'),
     E('k6', 'g6', 'ngoài bán kính', out='right', inn='right', off=20),
     E('s6', 'g6'), E('g6', 'lp', inn='left', back=0),
     E('k5', 'k7', 'hết', out='right', inn='top', off=60),
     E('k7', 'b1', 'có mốc', out='right'), E('k7', 'g7', 'không'),
     E('b1', 's7', out='bottom', inn='right'), E('s7', 'g7', inn='right'),
     E('g7', 's8'), E('s8', 'm3'), E('m3', 'd3'), E('d3', 's9'), E('s9', 'f')]))

# U04 XemChiTietAsync
n1, e1 = loi('k1', 1, 'Báo lỗi 0101-03', 'loại sai')
n2, e2 = loi('k2', 6, 'Báo lỗi 0101-03', 'không có')
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     k('k1', S, 1), *n1,
     k('k3', S, 2),
     a('m1', M, 3, 'Lấy địa điểm'),
     a('m2', M, 3, 'Lấy dịch vụ', 1),
     a('d1', D, 4, 'SELECT DiaDiemDuLich'),
     a('d2', D, 4, 'SELECT DichVuDuLich', 1),
     k('g1', S, 5),
     k('k2', S, 6), *n2,
     k('k4', S, 7),
     a('m3', M, 8, 'Lấy dịch vụ tại địa điểm'),
     a('m4', M, 8, 'Lấy nhà cung cấp', 1),
     a('d3', D, 9, 'SELECT DichVuDuLich'),
     a('d4', D, 9, 'SELECT NhaCungCapDichVu', 1),
     k('g2', S, 10),
     a('s1', S, 11, 'Trả thông tin chi tiết'),
     N('f', 'final', S, 12)],
    [E('i', 'k1'), *e1, E('k1', 'k3', 'hợp lệ'),
     E('k3', 'm1', 'địa điểm'), E('k3', 'm2', 'dịch vụ', out='right'),
     E('m1', 'd1'), E('m2', 'd2', out='right'),
     E('d1', 'g1'), E('d2', 'g1', inn='right'),
     E('g1', 'k2'), *e2, E('k2', 'k4', 'có'),
     E('k4', 'm3', 'địa điểm'), E('k4', 'm4', 'dịch vụ', out='right'),
     E('m3', 'd3'), E('m4', 'd4', out='right'),
     E('d3', 'g2'), E('d4', 'g2', inn='right'),
     E('g2', 's1'), E('s1', 'f')]))

# luồng chính của làn Service ở cột 1 (cột 0 dành cho ô báo lỗi), mọi nhánh kết thúc ở một nút 'f'
for _lanes, _nodes, _edges in GRID:
    for _n in _nodes:
        if _n.lane == S and not _n.id.endswith('_e'):
            _n.col += 1
