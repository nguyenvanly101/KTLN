"""Luồng activity của 14 unit UC01 theo UML 2.5.1 (OMG): nút đầu → action → decision có [guard] → merge → nút kết thúc.
Lời trong action ngắn gọn; chi tiết điều kiện truy vấn ghi ở mục Purpose của bảng đặc tả.
Partition 0 = lớp chứa hàm, partition 1 = CSDL."""
from activity import A, R, If

H, DB = 0, 1


def sel(bang):
    return (DB, A(f'SELECT {bang}'))


def ds(lop, truy_van):
    return [(H, A(truy_van)), sel(lop), (H, R(f'Trả danh sách {lop}'))]


def chi_tiet(lop):
    return [(H, A(f'Lập truy vấn {lop} theo ma')), sel(lop),
            (H, If('tìm thấy', 'không tìm thấy', [A(f'Tạo đối tượng {lop}'), R(f'Trả đối tượng {lop}')],
                   [R(f'Trả null (không có {lop})')]))]


def gan(lop, truy_van):
    return [(H, A(truy_van)), sel(lop), (H, A('Tính khoảng cách tới viTri')),
            (H, A('Sắp xếp theo khoảng cách tăng dần')), (H, R(f'Trả danh sách {lop}'))]


LUONG = {
    '1.1.2': ds('DiaDiemDuLich', 'Lập truy vấn DiaDiemDuLich'),
    '3.2': [(H, If('tuKhoa ≤ 200 ký tự', 'tuKhoa > 200 ký tự', [], [R('Trả false (tiêu chí không hợp lệ)')])),
            (H, If('diemDen hợp lệ', 'diemDen ngoài danh mục', [], [R('Trả false (tiêu chí không hợp lệ)')])),
            (H, If('loai hợp lệ', 'loai ngoài danh mục', [], [R('Trả false (tiêu chí không hợp lệ)')])),
            (H, If('tiêu chí có nội dung', 'tiêu chí trống', [], [R('Trả false (tiêu chí không hợp lệ)')])),
            (H, R('Trả true (tiêu chí hợp lệ)'))],
    '3.3': ds('DiaDiemDuLich', 'Lập truy vấn DiaDiemDuLich theo tieuChi'),
    '3.4': ds('CoSoDichVu', 'Lập truy vấn CoSoDichVu đã công bố theo tieuChi'),
    '3.5': ds('DichVuDuLich', 'Lập truy vấn DichVuDuLich đã công bố theo tieuChi'),
    '3.6': ds('NhaCungCapDichVu', 'Lập truy vấn NhaCungCapDichVu đang hoạt động trong dsMaNCC'),
    'A1.2': gan('DiaDiemDuLich', 'Lập truy vấn DiaDiemDuLich có tọa độ theo loaiCanTim'),
    'A1.3': gan('CoSoDichVu', 'Lập truy vấn CoSoDichVu đã công bố có tọa độ'),
    '6.2': chi_tiet('DiaDiemDuLich'),
    '6.3': chi_tiet('CoSoDichVu'),
    '6.4': chi_tiet('DichVuDuLich'),
    '6.5': [(H, A('Lập truy vấn DanhGiaDichVu đang hiển thị của dịch vụ ma')), sel('DanhGiaDichVu'),
            (H, A('Bỏ phản hồi đã bị ẩn')), (H, R('Trả danh sách DanhGiaDichVu'))],
    '6.6': ds('CauHoi', 'Lập truy vấn CauHoi đang hiển thị theo ma'),
    '6.7': ds('BaiKinhNghiem', 'Lập truy vấn BaiKinhNghiem đang hiển thị theo ma'),
}
