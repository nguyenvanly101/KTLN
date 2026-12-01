"""Sequence diagram thiết kế của UC01, vẽ từ sơ đồ giao tiếp và Bảng 4 (thông điệp UC01) của phân tích động,
theo kiến trúc 4.2 (View – Controller – Service – Entity – Data Access) và chữ ký phương thức ở 4.7.
Số thông điệp giữ đúng chương 3; thông điệp thêm ở thiết kế đánh số con của thông điệp đứng trước."""
import sys
from seqdraw import layout, to_png, to_drawio_page

L = [('K', 'Khách du lịch tự túc', 'actor'),
     ('V', ':TraCuuThongTinView', 'obj'),
     ('C', ':TraCuuThongTinController', 'obj'),
     ('S', ':TraCuuThongTinService', 'obj'),
     ('DD', ':DiaDiemDuLich', 'obj'),
     ('CS', ':CoSoDichVu', 'obj'),
     ('DV', ':DichVuDuLich', 'obj'),
     ('NCC', ':NhaCungCapDichVu', 'obj'),
     ('DG', ':DanhGiaDichVu', 'obj'),
     ('CH', ':CauHoi', 'obj'),
     ('BK', ':BaiKinhNghiem', 'obj')]


def q(src, num, call, ret, bang=None):
    """Service gọi phương thức của lớp thực thể; lớp thực thể tự đọc CSDL qua EF Core (framework, không vẽ) rồi trả kết quả."""
    return [('m', 'S', src, f'{num}: {call}'),
            ('r', src, 'S', ret)]


E = [
    ('part', 'mở tra cứu và tra cứu theo tiêu chí'),
    ('m', 'K', 'V', '1: chonTraCuu()'),
    ('m', 'V', 'C', '1.1: moTraCuu()'),
    ('m', 'C', 'S', '1.1.1: moTraCuu()'),
    *q('DD', '1.1.2', 'layDanhSachDiemDen()', 'dsDiemDen', 'DiaDiemDuLich'),
    ('r', 'S', 'C', 'KetQua(dsDiemDen, dsLoaiThongTin)'),
    ('m', 'C', 'V', '1.2: hienThiTieuChi(dsDiemDen, dsLoaiThongTin)'),

    ('m', 'K', 'V', '3: nhapTieuChi(tuKhoa, diemDen, loai)'),
    ('m', 'V', 'C', '3.1: traCuu(tieuChi)'),
    ('m', 'C', 'S', '3.1.1: traCuu(tieuChi)'),
    ('m', 'S', 'S', '3.2: kiemTraTieuChi(tieuChi)'),
    ('f', 'break', 'tiêu chí không hợp lệ'),
    ('r', 'S', 'C', 'KetQua.loi(UC01-E1, tieuChiSai)'),
    ('m', 'C', 'V', 'E1: baoLoi(tieuChiSai)'),
    ('x',),
    *q('DD', '3.3', 'timTheoTieuChi(tieuChi)', 'dsDiaDiem'),
    *q('CS', '3.4', 'timDaCongBo(tieuChi)', 'dsCoSo'),
    *q('DV', '3.5', 'timDaCongBo(tieuChi)', 'dsDichVu'),
    *q('NCC', '3.6', 'locDangHoatDong(dsMaNCC)', 'dsNCCHoatDong'),
    ('r', 'S', 'C', 'KetQua(dsKetQua)'),
    ('f', 'alt', 'không có kết quả'),
    ('m', 'C', 'V', 'A2: thongBaoKhongCoKetQua()'),
    ('e', 'có kết quả'),
    ('m', 'C', 'V', '3.7: hienThiKetQua(dsKetQua, banDo)'),
    ('x',),

    ('part', 'xem chi tiết một kết quả'),
    ('m', 'K', 'V', '6: chonKetQua(loai, ma)'),
    ('m', 'V', 'C', '6.1: xemChiTiet(loai, ma)'),
    ('m', 'C', 'S', '6.1.1: xemChiTiet(loai, ma)'),
    ('f', 'alt', 'loai = địa điểm'),
    *q('DD', '6.2', 'layChiTiet(ma)', 'chiTiet', 'DiaDiemDuLich'),
    ('e', 'loai = cơ sở'),
    *q('CS', '6.3', 'layChiTiet(ma)', 'chiTiet', 'CoSoDichVu'),
    ('e', 'loai = dịch vụ'),
    *q('DV', '6.4', 'layChiTiet(ma)', 'chiTiet', 'DichVuDuLich'),
    ('x',),
    ('f', 'break', 'mục không còn công bố'),
    ('r', 'S', 'C', 'KetQua.loi(UC01-E2)'),
    ('m', 'C', 'V', 'E2: thongBaoKhongConHienThi()'),
    ('x',),
    *q('DG', '6.5', 'layDanhGiaHienThi(ma)', 'dsDanhGia'),
    *q('CH', '6.6', 'layTheoMuc(ma)', 'dsCauHoi', 'CauHoi'),
    *q('BK', '6.7', 'layTheoMuc(ma)', 'dsKinhNghiem', 'BaiKinhNghiem'),
    ('r', 'S', 'C', 'KetQua(chiTiet, dsDanhGia, dsCauHoi, dsKinhNghiem)'),
    ('m', 'C', 'V', '6.8: hienThiChiTiet(chiTiet, dsDanhGia, dsCauHoi, dsKinhNghiem)'),

    ('part', 'tìm theo vị trí (luồng A1)'),
    ('f', 'opt', 'tìm theo vị trí'),
    ('m', 'K', 'V', 'A1: chonViTri(viTri)'),
    ('m', 'V', 'C', 'A1.1: timGanViTri(viTri)'),
    ('m', 'C', 'S', 'A1.1.1: timGanViTri(viTri)'),
    *q('DD', 'A1.2', 'timGanViTri(viTri)', 'dsDiaDiem', 'DiaDiemDuLich'),
    *q('CS', 'A1.3', 'timGanViTri(viTri)', 'dsCoSo', 'CoSoDichVu'),
    ('r', 'S', 'C', 'KetQua(dsGanViTri)'),
    ('m', 'C', 'V', 'A1.4: hienThiKetQua(dsGanViTri, banDo)'),
    ('x',),
]

if __name__ == '__main__':
    G = layout(L, E)
    print(to_png(G, sys.argv[1]))
    open(sys.argv[2], 'w', encoding='utf-8').write('<mxfile host="app.diagrams.net">' + to_drawio_page(G, 'Sequence diagram UC01', 'uc01') + '</mxfile>')


def parts():
    """Tách sơ đồ theo thao tác của tác nhân; mỗi phần chỉ giữ đường sống có tham gia."""
    out, cur = [], None
    for e in E:
        if e[0] == 'part':
            cur = (e[1], [])
            out.append(cur)
        else:
            cur[1].append(e)
    res = []
    for title, ev in out:
        used = {x for e in ev if e[0] in 'mr' for x in (e[1], e[2])}
        res.append((title, [l for l in L if l[0] in used], ev))
    return res
