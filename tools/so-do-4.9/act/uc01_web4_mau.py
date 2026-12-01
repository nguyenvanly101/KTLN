"""Luồng activity 4 unit UC01 theo hình mẫu người dùng gửi:
làn = lớp tham gia; bước gọi hàm khác ghi «call» kèm tên hàm/unit; lời ngắn trộn tên hàm, tên trường;
một nút kết thúc, các nhánh nối thẳng vào. Không đưa bộ nhớ đệm; giữ các xử lý quan trọng của unit.
Nạp sau uc01_web4: đặt lanes và flow cho từng unit."""
from activity import A, R, If, Loop, Switch
import uc01_web4 as W


def loi(ok, sai, tra):
    return If(ok, sai, [], [R(tra)])


# Activity thể hiện luồng điều khiển: ô hành động là cụm động từ ngắn; mọi rẽ nhánh là hình thoi;
# chi tiết (trường lọc, giới hạn, mã lỗi cụ thể) nằm ở bảng đặc tả, không viết vào ô.
MAU = [
    # U01 MoTimKiemAsync
    (['TimKiemThongTinService'], [
        (0, A('Lấy khu vực của địa điểm')),
        (0, A('Lấy khu vực của dịch vụ công bố')),
        (0, A('Gộp, bỏ trùng, sắp xếp')),
        (0, R('Trả danh sách khu vực')),
    ]),

    # U02 TraCuuAsync
    (['TimKiemThongTinService'], [
        (0, A('Chuẩn hóa loại')),
        (0, loi('tiêu chí hợp lệ', 'tiêu chí sai', 'Báo lỗi 0101-01')),
        (0, A('Tìm dịch vụ theo tiêu chí')),
        (0, If('lọc loại dịch vụ hoặc giá', 'không', [A('Để trống danh sách địa điểm')], [A('Tìm địa điểm theo tiêu chí')])),
        (0, R('Trả dịch vụ và địa điểm')),
    ]),

    # U03 Search
    (['PlaceSearchService'], [
        (0, loi('bộ lọc hợp lệ', 'bộ lọc sai', 'Báo lỗi 400')),
        (0, A('Chuẩn hóa từ khóa')),
        (0, If('chưa chọn loại', 'đã chọn loại', [A('Suy loại từ từ khóa')], [])),
        (0, A('Xác định mốc')),
        (0, If('mốc lỗi', 'mốc hợp lệ', [A('Bỏ mốc, thêm thông báo')], [])),
        (0, A('Lọc cơ sở đã công bố')),
        (0, If('quá 500 cơ sở', 'không quá', [A('Giữ 500, thêm thông báo')], [])),
        (0, Loop('còn cơ sở', 'hết', [
            A('Tính khoảng cách tới mốc'),
            If('trong bán kính', 'ngoài bán kính', [A('Thêm vào kết quả')], [])])),
        (0, If('có mốc', 'không có mốc', [A('Thêm gợi ý từ bản đồ')], [])),
        (0, A('Sắp xếp kết quả')),
        (0, A('Lấy mốc gợi ý')),
        (0, R('Trả trang kết quả')),
    ]),

    # U04 XemChiTietAsync
    (['TimKiemThongTinService'], [
        (0, Switch([
            ('địa điểm', [A('Lấy địa điểm'),
                          If('có địa điểm', 'không có', [A('Lấy dịch vụ tại địa điểm')], [R('Báo lỗi 0101-03')])]),
            ('dịch vụ', [A('Lấy dịch vụ'),
                         If('có dịch vụ', 'không có', [A('Lấy nhà cung cấp')], [R('Báo lỗi 0101-03')])]),
            ('loại khác', [R('Báo lỗi 0101-03')]),
        ])),
        (0, R('Trả thông tin chi tiết')),
    ]),
]

assert len(MAU) == len(W.U)
for u, (lanes, flow) in zip(W.U, MAU):
    u['lanes'] = lanes
    u['flow'] = flow
