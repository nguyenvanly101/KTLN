# -*- coding: utf-8 -*-
"""Bổ sung vào Bảng 4.81 các trường người dùng nhập mà phương thức Service (Bảng 4.82) cần nhưng ViewModel
chưa có (phát hiện bởi kiem_tra_47_48.py). Quy tắc kiểm tra dùng đúng câu chữ đã có trong bảng. Chạy lại an toàn."""
import sys
import docx

F = (sys.argv[1] if len(sys.argv) > 1 else r'D:\KLTN\docs') + r'\Chương 4 - Mục 4.7 - Thiết kế lớp.docx'
DM = 'Chỉ nhận giá trị trong danh mục'
ADD = {
    'LuaChonDaLuuViewModel': ['dsDiem: ToaDo[1..*] – Bắt buộc; vĩ độ trong khoảng −90…90, kinh độ −180…180'],
    'BaoSaiViewModel': ['muc: String – ' + DM],
    'GiaiTrinhViewModel': ['dsTaiLieu: Tep[0..*] – Đúng loại theo chữ ký tệp, không vượt kích thước (4.5.4)'],
    'ChuyenDiHomNayViewModel': ['ketQua: TrangThaiHoatDong – ' + DM],
    'TinhHuongViewModel': ['ketQua: TrangThaiTinhHuong – ' + DM, 'dsThayDoi: Ma[0..*]'],
    'XetDuyetViewModel': ['ketQua: TrangThaiDuyet – ' + DM],
    'XuLyYeuCauViewModel': ['ketQua: KetQuaThucHien – ' + DM],
    'XetHoSoXacMinhViewModel': ['ketQua: KetQuaXacMinh – ' + DM],
    'QuyenHoatDongViewModel': ['ketQua: KetQuaXemXet – ' + DM],
    'XuLyBaoCaoViewModel': ['trangThai: TrangThaiXuLy – ' + DM],
}
d = docx.Document(F)
t = d.tables[54]
assert t.rows[0].cells[0].text.strip() == 'ViewModel'
n = 0
for r in t.rows[1:]:
    vm = r.cells[0].text.strip()
    if vm not in ADD:
        continue
    p = r.cells[1].paragraphs[-1]
    have = r.cells[1].text
    for item in ADD[vm]:
        if item.split(':')[0] + ':' in have.replace('; ', ';').split(';')[0] + ';' or ('; ' + item.split(':')[0] + ':') in have \
                or have.startswith(item.split(':')[0] + ':'):
            continue
        p.runs[-1].text = p.runs[-1].text.rstrip() + '; ' + item
        n += 1
d.save(F)
print('đã thêm', n, 'trường')
