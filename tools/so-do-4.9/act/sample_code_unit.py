"""Activity của unit BaoSaiService.guiBaoSai vẽ đúng theo từng câu lệnh của mã ví dụ (docs/Mẫu unit - guiBaoSai.cs)."""
import sys
from activity import A, R, If, to_png, to_text
from layout_v3 import build
ST = [
    A('moTa ← moTa đã bỏ khoảng trắng hai đầu'),
    If('moTa có nội dung', 'moTa rỗng', [
        If('loai = cơ sở', 'loai = địa điểm', [
            A('Đọc TrangThai, MaNhaCungCap của CoSoDichVu có MaCoSo = ma'),
            If('TrangThai = “Đã công bố”', 'TrangThai khác “Đã công bố”', [
                A('daBao ← có BaoSaiCoSo của maKhach cho cơ sở ma, mục muc đang “Chờ xử lý”'),
                If('daBao = sai', 'daBao = đúng', [
                    A('Thêm BaoSaiCoSo (maKhach, ma, muc, moTa, “Chờ xử lý”, giờ hiện tại)'),
                    A('nguoiXuLy ← tài khoản của nhà cung cấp cơ sở'),
                ], [R('Trả lỗi UC04-E2')]),
            ], [R('Trả lỗi UC04-E3')]),
        ], [
            A('Thêm BaoSaiThongTinChung (maKhach, ma, muc, moTa, “Chờ xử lý”, giờ hiện tại)'),
            A('nguoiXuLy ← quản trị viên'),
        ]),
        A('Thêm ThongBao (nguoiXuLy, “Có báo sai mới”)'),
        A('Lưu các thay đổi vào CSDL'),
        R('Trả KetQua thành công'),
    ], [R('Trả lỗi UC04-E1')]),
]
g = build('BaoSaiService.guiBaoSai(loai: String, ma: Ma, muc: String, moTa: String): KetQua', ST)
print(to_png(g, sys.argv[1]))
print('\n'.join(to_text(ST)))
