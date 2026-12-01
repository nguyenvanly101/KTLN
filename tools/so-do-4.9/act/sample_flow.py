"""Mẫu activity trình bày như luồng logic của hàm (unit): bắt đầu → các bước xử lý theo thứ tự → nút quyết định
một điều kiện, điều kiện ghi trên cạnh → trả kết quả → kết thúc. Không vẽ làn, kho dữ liệu, nút tham số."""
import sys, os
from activity import A, R, If, to_png, to_text
from layout_v3 import build
OUT = sys.argv[1]
M = {
 'CoSoDichVu.kiemTraDangCongBo': ('CoSoDichVu.kiemTraDangCongBo(maCoSo: Ma): Boolean', [
    A('Nhận maCoSo'),
    A('Truy vấn TrangThai của CoSoDichVu có MaCoSo = maCoSo'),
    If('TrangThai = “Đã công bố”', 'TrangThai khác “Đã công bố”', [R('Trả đúng')], [R('Trả sai')])]),
 'BaoSaiService.kiemTraMoTa': ('BaoSaiService.kiemTraMoTa(moTa: String): Boolean', [
    A('Nhận moTa'),
    A('Bỏ khoảng trắng hai đầu moTa'),
    If('moTa có nội dung', 'moTa rỗng', [R('Trả đúng')], [R('Trả sai')])]),
 'BaoSaiCoSo.taoBaoSai': ('BaoSaiCoSo.taoBaoSai(maKhach: Ma, maCoSo: Ma, muc: String, moTa: String): BaoSaiCoSo', [
    A('Nhận maKhach, maCoSo, muc, moTa'),
    A('Tạo BaoSaiCoSo mới với MaNguoiBao = maKhach, MaCoSo = maCoSo, MucThongTin = muc, NoiDung = moTa'),
    A('Gán TrangThai = “Chờ xử lý”, ThoiDiemGui = thời điểm hiện tại'),
    A('Thêm BaoSaiCoSo vào CSDL'),
    R('Trả BaoSaiCoSo vừa tạo')]),
}
for k, (sig, st) in M.items():
    g = build(sig, st)
    print(k, to_png(g, os.path.join(OUT, f'Mẫu unit (luồng) - {k}.png')))
    print('\n'.join(to_text(st)))
