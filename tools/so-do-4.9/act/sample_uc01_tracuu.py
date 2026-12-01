"""Mẫu sửa sequence UC01 – traCuu(tieuChi):
- mỗi hàm nằm đúng lớp của nó (chương 3, 4.7): timTheoTieuChi ở DiaDiemDuLich, timDaCongBo ở CoSoDichVu, DichVuDuLich,
  locDangHoatDong ở NhaCungCapDichVu; kiemTraTieuChi là hàm riêng của TraCuuThongTinService (4.82);
- mỗi hàm trả dữ liệu về cho Service đúng kiểu 4.7; Service dùng kết quả trước làm đầu vào cho bước sau
  (dsMaNCC lấy từ cơ sở, dịch vụ vừa tìm), gộp thành dsKetQua rồi mới trả cho Controller."""
import sys
from seqdraw import layout, to_png

L = [('K', 'Khách du lịch tự túc', 'actor'), ('V', ':TraCuuThongTinView', 'obj'), ('C', ':TraCuuThongTinController', 'obj'),
     ('S', ':TraCuuThongTinService', 'obj'), ('MD', ':Model', 'obj'), ('DB', ':CSDL', 'obj')]
E = [
    ('m', 'K', 'V', '3: nhapTieuChi(tuKhoa, diemDen, loai)'),
    ('m', 'V', 'C', '3.1: traCuu(tieuChi)'),
    ('m', 'C', 'S', '3.1.1: traCuu(tieuChi)'),
    ('m', 'S', 'S', '3.2: kiemTraTieuChi(tieuChi)'),
    ('f', 'break', 'tiêu chí không hợp lệ'),
    ('r', 'S', 'C', 'lỗi UC01-E1, tieuChiSai'), ('m', 'C', 'V', 'E1: baoLoi(tieuChiSai)'),
    ('x',),
    ('m', 'S', 'MD', '3.3: timTheoTieuChi(tieuChi)'),
    ('m', 'MD', 'DB', '3.3.1: SELECT DiaDiemDuLich WHERE TenDiaDiem ~ tuKhoa, KhuVuc = diemDen, LoaiDiaDiem = loai'),
    ('r', 'DB', 'MD', 'các dòng địa điểm'),
    ('r', 'MD', 'S', 'dsDiaDiem'),
    ('m', 'S', 'MD', '3.4: timDaCongBo(tieuChi)'),
    ('m', 'MD', 'DB', '3.4.1: SELECT CoSoDichVu WHERE TenCoSo ~ tuKhoa, KhuVuc = diemDen, LoaiHinh = loai, đã công bố'),
    ('r', 'DB', 'MD', 'các dòng cơ sở'),
    ('r', 'MD', 'S', 'dsCoSo'),
    ('m', 'S', 'MD', '3.5: timDaCongBo(tieuChi)'),
    ('m', 'MD', 'DB', '3.5.1: SELECT DichVuDuLich WHERE TenDichVu ~ tuKhoa, KhuVucPhucVu = diemDen, LoaiDichVu = loai, đã công bố'),
    ('r', 'DB', 'MD', 'các dòng dịch vụ'),
    ('r', 'MD', 'S', 'dsDichVu'),
    ('m', 'S', 'MD', '3.6: locDangHoatDong(dsMaNCC)'),
    ('m', 'MD', 'DB', '3.6.1: SELECT NhaCungCapDichVu WHERE MaNhaCungCap IN dsMaNCC, đang hoạt động'),
    ('r', 'DB', 'MD', 'các dòng nhà cung cấp'),
    ('r', 'MD', 'S', 'dsNCCHoatDong'),
    ('r', 'S', 'C', 'dsKetQua'),
    ('f', 'alt', 'dsKetQua rỗng'),
    ('m', 'C', 'V', 'A2: thongBaoKhongCoKetQua()'),
    ('e', 'dsKetQua có phần tử'),
    ('m', 'C', 'V', '3.7: hienThiKetQua(dsKetQua, banDo)'),
    ('x',),
]

if __name__ == '__main__':
    print(to_png(layout(L, E), sys.argv[1]))
