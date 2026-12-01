"""Sequence diagram UC01 – 5 đường sống: tác nhân, View, Controller, Model (TraCuuThongTinService), CSDL.
Thông điệp lấy theo Bảng 4 (UC01) chương 3; thông điệp lớp điều khiển → lớp thực thể của chương 3 trở thành
câu lệnh Model gửi tới CSDL, giữ nguyên số của chương 3. Thông điệp Controller → Model đánh số con (1.1.1, 3.1.1…)."""
L = [('K', 'Khách du lịch tự túc', 'actor'),
     ('V', ':TraCuuThongTinView', 'obj'),
     ('C', ':TraCuuThongTinController', 'obj'),
     ('M', ':TraCuuThongTinService (Model)', 'obj'),
     ('DB', ':CSDL', 'obj')]


def db(num, bang, ret):
    return [('m', 'M', 'DB', f'{num}: SELECT {bang}'), ('r', 'DB', 'M', ret)]


E = [
    ('part', 'UC01'),
    ('m', 'K', 'V', '1: chonTraCuu()'),
    ('m', 'V', 'C', '1.1: moTraCuu()'),
    ('m', 'C', 'M', '1.1.1: moTraCuu()'),
    *db('1.1.2', 'DiaDiemDuLich', 'dsDiemDen'),
    ('r', 'M', 'C', 'dsDiemDen, dsLoaiThongTin'),
    ('m', 'C', 'V', '1.2: hienThiTieuChi(dsDiemDen, dsLoaiThongTin)'),

    ('m', 'K', 'V', '3: nhapTieuChi(tuKhoa, diemDen, loai)'),
    ('m', 'V', 'C', '3.1: traCuu(tieuChi)'),
    ('m', 'C', 'M', '3.1.1: traCuu(tieuChi)'),
    ('f', 'alt', 'tiêu chí không hợp lệ'),
    ('r', 'M', 'C', 'lỗi UC01-E1 (tieuChiSai)'),
    ('m', 'C', 'V', 'E1: baoLoi(tieuChiSai)'),
    ('e', 'tiêu chí hợp lệ'),
    *db('3.3', 'DiaDiemDuLich', 'dsDiaDiem'),
    *db('3.4', 'CoSoDichVu', 'dsCoSo'),
    *db('3.5', 'DichVuDuLich', 'dsDichVu'),
    *db('3.6', 'NhaCungCapDichVu', 'dsNCCHoatDong'),
    ('r', 'M', 'C', 'dsKetQua'),
    ('f', 'alt', 'không có kết quả'),
    ('m', 'C', 'V', 'A2: thongBaoKhongCoKetQua()'),
    ('e', 'có kết quả'),
    ('m', 'C', 'V', '3.7: hienThiKetQua(dsKetQua, banDo)'),
    ('x',),
    ('x',),

    ('m', 'K', 'V', '6: chonKetQua(loai, ma)'),
    ('m', 'V', 'C', '6.1: xemChiTiet(loai, ma)'),
    ('m', 'C', 'M', '6.1.1: xemChiTiet(loai, ma)'),
    ('f', 'alt', 'địa điểm'),
    *db('6.2', 'DiaDiemDuLich', 'chiTiet'),
    ('e', 'cơ sở'),
    *db('6.3', 'CoSoDichVu', 'chiTiet'),
    ('e', 'dịch vụ'),
    *db('6.4', 'DichVuDuLich', 'chiTiet'),
    ('x',),
    ('f', 'alt', 'mục không còn công bố'),
    ('r', 'M', 'C', 'lỗi UC01-E2'),
    ('m', 'C', 'V', 'E2: thongBaoKhongConHienThi()'),
    ('e', 'mục còn công bố'),
    *db('6.5', 'DanhGiaDichVu', 'dsDanhGia'),
    *db('6.6', 'CauHoi', 'dsCauHoi'),
    *db('6.7', 'BaiKinhNghiem', 'dsKinhNghiem'),
    ('r', 'M', 'C', 'chiTiet, dsDanhGia, dsCauHoi, dsKinhNghiem'),
    ('m', 'C', 'V', '6.8: hienThiChiTiet(chiTiet, dsDanhGia, dsCauHoi, dsKinhNghiem)'),
    ('x',),

    ('f', 'opt', 'tìm theo vị trí'),
    ('m', 'K', 'V', 'A1: chonViTri(viTri)'),
    ('m', 'V', 'C', 'A1.1: timGanViTri(viTri)'),
    ('m', 'C', 'M', 'A1.1.1: timGanViTri(viTri)'),
    *db('A1.2', 'DiaDiemDuLich', 'dsDiaDiem'),
    *db('A1.3', 'CoSoDichVu', 'dsCoSo'),
    ('r', 'M', 'C', 'dsGanViTri'),
    ('m', 'C', 'V', 'A1.4: hienThiKetQua(dsGanViTri, banDo)'),
    ('x',),
]


def parts():
    return [('UC01', L, [e for e in E if e[0] != 'part'])]
