"""Luồng activity gọn cho 4 unit UC01: lời ngắn, không ghi mã; làn CSDL chỉ ghi bảng được đọc.
Chi tiết điều kiện, giới hạn, mã lỗi nằm ở bảng đặc tả. Nạp sau uc01_web4: thay flow của từng unit."""
from activity import A, R, If, Loop
import uc01_web4 as W

S, D = 0, 1
W.LANES = ['Service', 'CSDL']   # bỏ làn Model: truy vấn ghi ngay ở bước Service


def chan(ok, bad, tra):
    return If(ok, bad, [], [R(tra)])


def doc(bang):
    return [(D, A(f'SELECT {bang}'))]


GON = [
    # U01 MoTimKiemAsync
    [(S, chan('chưa có cache', 'có cache', 'Trả cache')),
     (S, A('Lấy KhuVuc, KhuVucPhucVu'))]
    + doc('DiaDiemDuLich, DichVuDuLich')
    + [(S, A('Lưu cache 10 phút')), (S, R('Trả danh sách khu vực'))],

    # U02 TraCuuAsync
    [(S, chan('tiêu chí hợp lệ', 'tiêu chí sai', 'Báo lỗi 0101-01')),
     (S, A('Lọc dịch vụ: TuKhoa, KhuVuc, Loai, Gia'))]
    + doc('DichVuDuLich')
    + [(S, A('Lọc địa điểm: TuKhoa, KhuVuc'))]
    + doc('DiaDiemDuLich')
    + [(S, R('Trả dịch vụ, địa điểm'))],

    # U03 Search
    [(S, chan('bộ lọc hợp lệ', 'bộ lọc sai', 'Báo lỗi 400')),
     (S, A('Xác định mốc')),
     (S, A('Lọc cơ sở: Area, Category, Q, tiện ích'))]
    + doc('CoSoDichVu')
    + [(S, Loop('còn cơ sở', 'hết', [
           A('Tính khoảng cách tới mốc'),
           If('≤ bán kính', '> bán kính', [A('Thêm vào kết quả')], [])])),
       (S, A('Thêm gợi ý bản đồ')),
       (S, A('Sắp xếp, lấy 20')),
       (S, R('Trả trang kết quả'))],

    # U04 XemChiTietAsync
    [(S, chan('loai hợp lệ', 'loai sai', 'Báo lỗi 0101-03')),
     (S, A('Đọc mục theo maMuc'))]
    + doc('DiaDiemDuLich / DichVuDuLich')
    + [(S, chan('có mục', 'không có mục', 'Báo lỗi 0101-03')),
       (S, A('Đọc dịch vụ / nhà cung cấp kèm theo'))]
    + doc('DichVuDuLich / NhaCungCapDichVu')
    + [(S, R('Trả ThongTinDuLich'))],
]

assert len(GON) == len(W.U)
for u, f in zip(W.U, GON):
    u['flow'] = f
