# -*- coding: utf-8 -*-
"""Giá trị Entity trả về cho Controller trên sơ đồ giao tiếp (mũi tên ngược Entity → Controller).
Khóa: (số trang 0..32, STT thông điệp). Thông điệp không có trong bảng thì dùng quy tắc ở tra_ve()."""
import re

# lời gọi chỉ ghi/sửa/xóa: trả về cờ thành công
GHI = ('capNhat', 'xoa', 'an', 'bo', 'gan', 'danhDau', 'apDung', 'ngung', 'moLai', 'khoiPhuc',
       'themVao', 'ghiDeXuat')

RIENG = {
    # p0 UC01
    (0, '3.3'): 'dsDiaDiem', (0, '3.4'): 'dsCoSo', (0, '3.5'): 'dsDichVu', (0, '3.6'): 'dsNhaCungCap',
    (0, '6.2'): 'chiTiet', (0, '6.3'): 'chiTiet', (0, '6.4'): 'chiTiet', (0, '6.5'): 'dsDanhGia',
    (0, '6.6'): 'dsCauHoi', (0, '6.7'): 'dsKinhNghiem', (0, 'A1.2'): 'dsDiaDiemGan', (0, 'A1.3'): 'dsCoSoGan',
    # p1 UC02
    (1, '1.2'): 'daLuu', (1, '1.3'): 'luaChon', (1, '4.2'): 'dsLuaChon', (1, '4.3'): 'dsTuyen',
    (1, '4.4'): 'dsTomTatDiaDiem', (1, '4.5'): 'dsTomTatDichVu', (1, '6.2'): 'dsThongTinDiaDiem',
    (1, '6.3'): 'dsThongTinDichVu', (1, 'A1.2'): 'tuyen',
    # p2, p3 UC03
    (2, '3.3'): 'cauHoi', (2, '8.2'): 'dsTraLoi', (2, 'A1.2'): 'bai',
    (3, '5.2'): 'cauHoi', (3, '6.3'): 'traLoi',
    # p4..p6 UC04
    (4, '3.3'): 'dangCongBo', (4, '3.4'): 'daBao', (4, '3.5'): 'baoSai', (4, '3.6'): 'baoSai',
    (5, '6.2'): 'baoSai', (5, '6.3'): 'thongTinHienTai',
    (6, '6.2'): 'baoSai', (6, '6.3'): 'thongTinHienTai',
    # p7 UC05
    (7, '3.3'): 'keHoach', (7, '5.2'): 'luaChon', (7, '5.3'): 'viTri', (7, '5.4'): 'giaThamKhao',
    (7, '5.5'): 'trongKhoangNgay', (7, '5.6'): 'hoatDong', (7, '5.7'): 'dsTrungGio',
    (7, '5.8'): 'canhBaoNganSach', (7, '8.2'): 'mucChuanBi', (7, '8.3'): 'ghiChu', (7, 'A3.2'): 'chiaSe',
    # p8, p9 UC06
    (8, '1.2'): 'laChuChuyen', (8, '1.3'): 'dsBan', (8, '1.4'): 'dsNguoiDaTroChuyen',
    (8, '3.2'): 'chuaKetThuc', (8, '3.3'): 'daMoi', (8, '3.4'): 'loiMoi',
    (9, '7.2'): 'laThanhVien', (9, '7.3'): 'keHoach', (9, '8.2'): 'deuLaThanhVien',
    (9, '8.3'): 'khoanChi', (9, '8.4'): 'dsPhanChia',
    # p10, p11 UC07
    (10, '1.2'): 'dsBai', (10, '1.3'): 'dsBan', (10, '1.4'): 'dsBaiDuocXem', (10, '3.2'): 'dsBai',
    (10, '3.3'): 'dsNguoiDang', (10, '5.2'): 'binhLuan', (10, 'A1.3'): 'nhuCau',
    (11, '7.2'): 'dsBinhLuan', (11, '7.3'): 'dsNguoiBinhLuan',
    # p12, p13 UC08
    (12, '1.2'): 'nhaCungCap', (12, '1.3'): 'cuocTroChuyen', (12, '1.4'): 'dsTin', (12, '3.2'): 'biChan',
    (12, '3.3'): 'tin', (12, 'A3.2'): 'laNhom',
    (13, '5.2'): 'dsTin', (13, '7.2'): 'tin',
    # p14, p15 UC09
    (14, '1.2'): 'quanHe', (14, '1.3'): 'loiMoi',
    (15, '4.2'): 'dsLoiMoi', (15, '4.3'): 'dsNguoiGui',
    # p16 UC10
    (16, '1.2'): 'taiKhoan', (16, '1.3'): 'hoSo',
    # p17, p18 UC11
    (17, '3.2'): 'conHienThi', (17, '3.3'): 'conHienThi', (17, '3.4'): 'thuocCuoc', (17, '3.5'): 'daBaoCao',
    (17, '3.6'): 'baoCao',
    (18, '5.2'): 'dsBaoCao',
    # p19 UC12
    (19, '1.2'): 'hopLe', (19, '1.3'): 'tienDo', (19, '1.4'): 'dsHoatDong', (19, '6.3'): 'khoanChi',
    (19, '8.2'): 'tienDo', (19, 'A1.2'): 'dsHoatDong',
    # p20 UC13
    (20, '1.2'): 'thuocChuyenDi', (20, '1.3'): 'dsHoatDong', (20, '3.2'): 'thuocKeHoach',
    (20, '3.3'): 'tinhHuong', (20, '5.2'): 'dsNoiThayThe', (20, '5.3'): 'dsHoatDongAnhHuong',
    (20, '5.4'): 'dsDichVuDaDat', (20, '7.3'): 'phuongAn', (20, 'A1.2'): 'dsNoiGiup', (20, 'A3.3'): 'phuongAn',
    # p21 UC14
    (21, '1.2'): 'coQuyen', (21, '4.3'): 'coSo', (21, '4.4'): 'banCapNhat', (21, '7.2'): 'ketQua',
    (21, '8.2'): 'baiDang', (21, 'A1.2'): 'thongTinDiaDiem', (21, 'A2.2'): 'banCapNhat',
    (21, 'A4.2'): 'banCapNhat',
    # p22 UC15
    (22, '1.2'): 'dangHoatDong', (22, '1.3'): 'dsCoSo', (22, '4.3'): 'dichVu', (22, '4.4'): 'banCapNhat',
    (22, '7.2'): 'ketQua', (22, 'A1.2'): 'banCapNhat', (22, 'A3.2'): 'banCapNhat',
    # p23 UC16
    (23, '1.2'): 'dsNoiDung', (23, '3.2'): 'banMoi', (23, '3.3'): 'banCu', (23, '3.4'): 'banCu',
    # p24 UC17
    (24, '1.2'): 'dangTiepNhan', (24, '1.3'): 'dsCoSo', (24, '3.2'): 'giaThamKhao', (24, '5.3'): 'yeuCau',
    (24, '8.2'): 'laCuaKhach', (24, '8.4'): 'hoatDong', (24, 'A2.2'): 'dangChoPhanHoi',
    (24, 'A3.2'): 'dungPhienBan', (24, 'A5.2'): 'conTruocNgay', (24, 'A5.3'): 'deNghi',
    (24, 'A6.2'): 'conTruocNgay',
    # p25 UC18
    (25, '1.2'): 'dsCoSo', (25, '1.3'): 'dsYeuCau', (25, '2.2'): 'yeuCau', (25, '2.3'): 'dichVu',
    (25, '4.2'): 'dungPhienBan', (25, '6.2'): 'daDenNgay', (25, '6.3'): 'ketQuaCungCap',
    (25, 'A3.2'): 'khoanCoc', (25, 'A5.2'): 'conTruocNgay', (25, 'A6.2'): 'ketQuaCungCap',
    # p26..p28 UC19
    (26, '1.2'): 'dsYeuCau', (26, '3.2'): 'daDanhGia', (26, '4.3'): 'danhGia',
    (27, '6.2'): 'phanHoi',
    # p29..p32 UC20
    (29, '1.2'): 'dangCho', (29, '3.3'): 'hoSo', (29, '3.4'): 'dsTaiLieu',
    (30, '5.2'): 'hoSo', (30, '5.3'): 'dsTaiLieu', (30, '7.2'): 'quyetDinh', (30, 'A1.3'): 'quyetDinh',
    (30, 'A2.2'): 'quyetDinh',
    (31, '9.2'): 'soCoSo', (31, '9.3'): 'soDichVu', (31, '9.4'): 'soYeuCauMo', (31, '11.3'): 'quyetDinh',
    (32, '13.2'): 'quyetDinh', (32, '13.3'): 'giaiTrinh',
}


def tra_ve(trang, stt, msg):
    if (trang, stt) in RIENG:
        return RIENG[(trang, stt)]
    ten = re.sub(r'^\[[^\]]*\]\s*', '', msg).split('(')[0].strip()
    if ten == 'taoThongBao':
        return 'thongBao'
    if ten.startswith(GHI) or ten in ('luu', 'xoaLoiMoi'):
        return 'thanhCong'
    raise KeyError('chưa đặt giá trị trả về cho trang %d, thông điệp %s: %s' % (trang, stt, msg))
