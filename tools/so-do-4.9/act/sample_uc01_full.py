"""Sequence UC01 – Tra cứu thông tin du lịch (đầy đủ): thứ tự theo chương 3, hàm theo 4.7/4.82, bảng theo 4.8.
Đường sống View – Controller – Service – Model – CSDL; mỗi lời gọi có giá trị trả về."""
import sys
from seqdraw import layout, to_png

L = [('K', 'Khách du lịch tự túc', 'actor'), ('V', ':TraCuuThongTinView', 'obj'), ('C', ':TraCuuThongTinController', 'obj'),
     ('S', ':TraCuuThongTinService', 'obj'), ('M', ':Model', 'obj'), ('DB', ':CSDL', 'obj')]


SQL = {
    '1.1.2': "SELECT * FROM DiaDiemDuLich ORDER BY TenDiaDiem",
    '3.3': "SELECT * FROM DiaDiemDuLich WHERE TenDiaDiem LIKE @tuKhoa AND KhuVuc = @diemDen AND LoaiDiaDiem = @loai",
    '3.4': "SELECT * FROM CoSoDichVu WHERE TrangThai = N'Đã công bố' AND TenCoSo LIKE @tuKhoa AND KhuVuc = @diemDen AND LoaiHinh = @loai",
    '3.5': "SELECT * FROM DichVuDuLich WHERE TrangThaiCongBo = N'Đã công bố' AND TenDichVu LIKE @tuKhoa AND KhuVucPhucVu = @diemDen AND LoaiDichVu = @loai",
    '3.6': "SELECT * FROM NhaCungCapDichVu WHERE MaNhaCungCap IN (@dsMaNCC) AND TrangThaiXacMinh = N'Đã xác minh' AND TrangThaiQuyenHoatDong = N'Đang hoạt động'",
    'A1.2': "SELECT * FROM DiaDiemDuLich WHERE LoaiDiaDiem = @loaiCanTim ORDER BY khoảng cách (ViDo, KinhDo) tới @viTri",
    'A1.3': "SELECT * FROM CoSoDichVu WHERE TrangThai = N'Đã công bố' ORDER BY khoảng cách (ViDo, KinhDo) tới @viTri",
    '6.2': "SELECT * FROM DiaDiemDuLich WHERE MaDiaDiem = @ma",
    '6.3': "SELECT * FROM CoSoDichVu WHERE MaCoSo = @ma",
    '6.4': "SELECT * FROM DichVuDuLich WHERE MaDichVu = @ma",
    '6.5': "SELECT DanhGiaDichVu.* FROM DanhGiaDichVu JOIN YeuCauDatDichVu ON DanhGiaDichVu.MaYeuCau = YeuCauDatDichVu.MaYeuCau WHERE YeuCauDatDichVu.MaDichVu = @ma AND DanhGiaDichVu.TrangThai = N'Hiển thị'",
    '6.6': "SELECT * FROM CauHoi WHERE LoaiMuc = @loai AND MaMuc = @ma AND TrangThai = N'Hiển thị'",
    '6.7': "SELECT * FROM BaiKinhNghiem WHERE LoaiMuc = @loai AND MaMuc = @ma AND TrangThai = N'Hiển thị'",
}


def goi(num, ham, bang, tra):
    """Service gọi Model, Model gửi câu lệnh SQL tới CSDL, trả giá trị về Service."""
    return [('m', 'S', 'M', f'{num}: {ham}'),
            ('m', 'M', 'DB', f'{num}.1: SELECT {bang}'), ('r', 'DB', 'M', 'các bản ghi ' + bang),
            ('r', 'M', 'S', tra)]


E = [
    # 1. Mở tra cứu
    ('m', 'K', 'V', '1: chonTraCuu()'),
    ('m', 'V', 'C', '1.1: moTraCuu()'),
    ('m', 'C', 'S', '1.1.1: moTraCuu()'),
    *goi('1.1.2', 'layDanhSachDiemDen()', 'DiaDiemDuLich', 'danh sách địa điểm'),
    ('r', 'S', 'C', 'danh sách địa điểm, danh sách loại thông tin'),
    ('m', 'C', 'V', '1.2: hienThiTieuChi(dsDiemDen, dsLoaiThongTin)'),
    # 2. Tra cứu / A1 tìm theo vị trí
    ('f', 'alt', 'nhập tiêu chí'),
    ('m', 'K', 'V', '3: nhapTieuChi(tuKhoa, diemDen, loai)'),
    ('m', 'V', 'C', '3.1: traCuu(tieuChi)'),
    ('m', 'C', 'S', '3.1.1: traCuu(tieuChi)'),
    ('m', 'S', 'S', '3.2: kiemTraTieuChi(tieuChi)'),
    ('f', 'break', 'tiêu chí không hợp lệ'),
    ('r', 'S', 'C', 'lỗi UC01-E1, tieuChiSai'), ('m', 'C', 'V', 'E1: baoLoi(tieuChiSai)'),
    ('x',),
    *goi('3.3', 'timTheoTieuChi(tieuChi)', 'DiaDiemDuLich', 'danh sách địa điểm'),
    *goi('3.4', 'timDaCongBo(tieuChi)', 'CoSoDichVu', 'danh sách cơ sở'),
    *goi('3.5', 'timDaCongBo(tieuChi)', 'DichVuDuLich', 'danh sách dịch vụ'),
    *goi('3.6', 'locDangHoatDong(dsMaNCC)', 'NhaCungCapDichVu', 'danh sách nhà cung cấp đang hoạt động'),
    ('r', 'S', 'C', 'danh sách kết quả'),
    ('f', 'alt', 'danh sách kết quả rỗng'),
    ('m', 'C', 'V', 'A2: thongBaoKhongCoKetQua()'),
    ('e', 'danh sách kết quả có phần tử'),
    ('m', 'C', 'V', '3.7: hienThiKetQua(dsKetQua, banDo)'),
    ('x',),
    ('e', 'chọn vị trí trên bản đồ'),
    ('m', 'K', 'V', 'A1: chonViTri(viTri)'),
    ('m', 'V', 'C', 'A1.1: timGanViTri(viTri)'),
    ('m', 'C', 'S', 'A1.1.1: timGanViTri(viTri)'),
    *goi('A1.2', 'timGanViTri(viTri, loaiCanTim)', 'DiaDiemDuLich', 'danh sách địa điểm gần vị trí'),
    *goi('A1.3', 'timGanViTri(viTri)', 'CoSoDichVu', 'danh sách cơ sở gần vị trí'),
    ('r', 'S', 'C', 'danh sách nơi gần vị trí'),
    ('m', 'C', 'V', 'A1.4: hienThiKetQua(dsGanViTri, banDo)'),
    ('x',),
    # 4. Xem chi tiết
    ('m', 'K', 'V', '6: chonKetQua(loai, ma)'),
    ('m', 'V', 'C', '6.1: xemChiTiet(loai, ma)'),
    ('m', 'C', 'S', '6.1.1: xemChiTiet(loai, ma)'),
    ('f', 'alt', 'loai = địa điểm'),
    *goi('6.2', 'layChiTiet(ma)', 'DiaDiemDuLich', 'thông tin địa điểm'),
    ('e', 'loai = cơ sở'),
    *goi('6.3', 'layChiTiet(ma)', 'CoSoDichVu', 'thông tin cơ sở'),
    ('e', 'loai = dịch vụ'),
    *goi('6.4', 'layChiTiet(ma)', 'DichVuDuLich', 'thông tin dịch vụ'),
    ('x',),
    ('f', 'break', 'mục không còn công bố'),
    ('r', 'S', 'C', 'lỗi UC01-E2'), ('m', 'C', 'V', 'E2: thongBaoKhongConHienThi()'),
    ('x',),
    *goi('6.5', 'layDanhGiaHienThi(ma)', 'DanhGiaDichVu', 'danh sách đánh giá'),
    *goi('6.6', 'layTheoMuc(ma)', 'CauHoi', 'danh sách câu hỏi'),
    *goi('6.7', 'layTheoMuc(ma)', 'BaiKinhNghiem', 'danh sách bài kinh nghiệm'),
    ('r', 'S', 'C', 'thông tin chi tiết, danh sách đánh giá, câu hỏi, bài kinh nghiệm'),
    ('m', 'C', 'V', '6.8: hienThiChiTiet(chiTiet, dsDanhGia, dsCauHoi, dsKinhNghiem)'),
]

if __name__ == '__main__':
    print(to_png(layout(L, E), sys.argv[1]))
