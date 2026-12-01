"""Activity 4 unit UC01 vẽ theo lưới: làn Service | Model | CSDL (U03 thêm làn bản đồ ngoài).
Service kiểm tra, rẽ nhánh, ghép kết quả; Model lấy dữ liệu gì; CSDL đọc bảng nào. Ô ngắn, chi tiết ở bảng đặc tả."""
from grid_act import N, E

S, M, D, B = 0, 1, 2, 3


def a(i, lane, row, text, col=0):
    return N(i, 'action', lane, row, col, text)


def k(i, lane, row, col=0):
    return N(i, 'decision', lane, row, col)


def loi(dec, row, text, gid, col=1):
    """Nhánh lỗi: hình thoi → ô báo lỗi bên phải → nút kết thúc riêng."""
    return ([a(f'{dec}_e', S, row, text, col), N(f'{dec}_f', 'final', S, row, col + 1)],
            [E(dec, f'{dec}_e', gid, out='right', inn='left'), E(f'{dec}_e', f'{dec}_f', out='right', inn='left')])


GRID = []

# U01 MoTimKiemAsync
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     a('m1', M, 1, 'Lấy khu vực của địa điểm đang hiển thị'),
     a('d1', D, 2, 'SELECT DiaDiemDuLich'),
     a('m2', M, 3, 'Lấy khu vực phục vụ của dịch vụ công bố'),
     a('d2', D, 4, 'SELECT DichVuDuLich'),
     a('s1', S, 5, 'Gộp, bỏ trùng, sắp xếp'),
     a('s2', S, 6, 'Trả danh sách khu vực'),
     N('f', 'final', S, 7)],
    [E('i', 'm1'), E('m1', 'd1'), E('d1', 'm2'), E('m2', 'd2'), E('d2', 's1'), E('s1', 's2'), E('s2', 'f')]))

# U02 TraCuuAsync
n_e, e_e = loi('k1', 4, 'Báo lỗi 0101-01', 'tiêu chí sai')
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     a('s1', S, 1, 'Chuẩn hóa loại'),
     a('m1', M, 2, 'Lấy danh sách khu vực'),
     a('d1', D, 3, 'SELECT DiaDiemDuLich, DichVuDuLich'),
     k('k1', S, 4), *n_e,
     a('m2', M, 5, 'Tìm dịch vụ theo tiêu chí'),
     a('d2', D, 6, 'SELECT DichVuDuLich'),
     k('k2', S, 7),
     a('s2', S, 8, 'Để trống danh sách địa điểm'),
     a('m3', M, 8, 'Tìm địa điểm theo tiêu chí'),
     a('d3', D, 9, 'SELECT DiaDiemDuLich'),
     k('mg', S, 10),
     a('s3', S, 11, 'Trả dịch vụ và địa điểm'),
     N('f', 'final', S, 12)],
    [E('i', 's1'), E('s1', 'm1'), E('m1', 'd1'), E('d1', 'k1'), *e_e,
     E('k1', 'm2', 'tiêu chí hợp lệ'), E('m2', 'd2'), E('d2', 'k2'),
     E('k2', 's2', 'lọc loại dịch vụ hoặc giá'), E('k2', 'm3', 'không', out='right'),
     E('m3', 'd3'), E('s2', 'mg'), E('d3', 'mg', inn='right'),
     E('mg', 's3'), E('s3', 'f')]))

# U03 Search
n_e, e_e = loi('k1', 1, 'Báo lỗi 400', 'bộ lọc sai')
GRID.append((['PlaceSearchService', 'Model', 'CSDL', 'Google Maps / Goong'],
    [N('i', 'initial', S, 0),
     k('k1', S, 1), *n_e,
     a('s1', S, 2, 'Chuẩn hóa từ khóa, suy loại'),
     a('m1', M, 3, 'Lấy mốc theo loại mốc'),
     a('d1', D, 4, 'SELECT MocDiaDiem, CoSoDichVu'),
     k('k2', S, 5), a('s2', S, 5, 'Bỏ mốc, thêm thông báo', 1),
     k('mg1', S, 6),
     a('m2', M, 7, 'Lọc cơ sở đã công bố'),
     a('d2', D, 8, 'SELECT CoSoDichVu'),
     k('k3', S, 9), a('s3', S, 9, 'Giữ 500, thêm thông báo', 1),
     k('mg2', S, 10),
     k('mg3', S, 11),
     k('k4', S, 12),
     a('s4', S, 13, 'Tính khoảng cách tới mốc'),
     k('k5', S, 14),
     a('s5', S, 15, 'Thêm vào kết quả'),
     k('mg4', S, 16),
     k('k6', S, 17),
     a('b1', B, 18, 'Tìm địa điểm quanh mốc'),
     k('mg5', S, 19),
     a('s6', S, 20, 'Sắp xếp kết quả'),
     a('m3', M, 21, 'Lấy mốc gợi ý'),
     a('d3', D, 22, 'SELECT MocDiaDiem'),
     a('s7', S, 23, 'Trả trang kết quả'),
     N('f', 'final', S, 24)],
    [E('i', 'k1'), *e_e, E('k1', 's1', 'bộ lọc hợp lệ'),
     E('s1', 'm1'), E('m1', 'd1'), E('d1', 'k2'),
     E('k2', 's2', 'mốc lỗi', out='right', inn='left'), E('k2', 'mg1', 'mốc hợp lệ'), E('s2', 'mg1', inn='right'),
     E('mg1', 'm2'), E('m2', 'd2'), E('d2', 'k3'),
     E('k3', 's3', 'quá 500', out='right', inn='left'), E('k3', 'mg2', 'không quá'), E('s3', 'mg2', inn='right'),
     E('mg2', 'mg3'), E('mg3', 'k4'),
     E('k4', 's4', 'còn cơ sở'), E('s4', 'k5'),
     E('k5', 's5', 'trong bán kính'), E('k5', 'mg4', 'ngoài bán kính', out='right', inn='right', off=70),
     E('s5', 'mg4'), E('mg4', 'mg3', inn='left', back=0),
     E('k4', 'k6', 'hết cơ sở', out='right', inn='top', off=110),
     E('k6', 'b1', 'có mốc', out='right'), E('k6', 'mg5', 'không có mốc'), E('b1', 'mg5', inn='right'),
     E('mg5', 's6'), E('s6', 'm3'), E('m3', 'd3'), E('d3', 's7'), E('s7', 'f')]))

# U04 XemChiTietAsync
n_e1, e_e1 = loi('k1', 1, 'Báo lỗi 0101-03', 'loại khác')
n_e2, e_e2 = loi('k2', 4, 'Báo lỗi 0101-03', 'không có')
GRID.append((['TimKiemThongTinService', 'Model', 'CSDL'],
    [N('i', 'initial', S, 0),
     k('k1', S, 1), *n_e1,
     a('m1', M, 2, 'Lấy mục theo loại và mã'),
     a('d1', D, 3, 'SELECT DiaDiemDuLich hoặc DichVuDuLich'),
     k('k2', S, 4), *n_e2,
     k('k3', S, 5),
     a('m2', M, 6, 'Lấy dịch vụ tại địa điểm'),
     a('m3', M, 6, 'Lấy nhà cung cấp', 1),
     a('d2', D, 7, 'SELECT DichVuDuLich'),
     a('d3', D, 7, 'SELECT NhaCungCapDichVu', 1),
     k('mg', S, 8),
     a('s1', S, 9, 'Trả thông tin chi tiết'),
     N('f', 'final', S, 10)],
    [E('i', 'k1'), *e_e1, E('k1', 'm1', 'địa điểm hoặc dịch vụ'),
     E('m1', 'd1'), E('d1', 'k2'), *e_e2, E('k2', 'k3', 'có'),
     E('k3', 'm2', 'địa điểm'), E('k3', 'm3', 'dịch vụ', out='right'),
     E('m2', 'd2'), E('m3', 'd3', out='right'), E('d2', 'mg'), E('d3', 'mg', inn='right'),
     E('mg', 's1'), E('s1', 'f')]))
