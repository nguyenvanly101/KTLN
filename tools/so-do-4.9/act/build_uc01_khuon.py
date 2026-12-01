"""Word UC01 theo khuôn 'Thiết kế xử lý chi tiết.docx': sequence + đặc tả từng unit (bảng 7 mục, activity trong ô Process)."""
import os, sys
from docx import Document
from docx.shared import Pt, Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
import activity
activity.FONT = 'C:/Windows/Fonts/times.ttf'
import layout_v3
layout_v3.MERGE = True
layout_v3.ONE_FINAL = True
import uc01_khuon as K
from activity import to_png, to_drawio_page, drawio_file
from layout_v3 import build_lanes

SEQ, OUT, IMG = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(IMG, exist_ok=True)
for f in os.listdir(IMG): os.remove(os.path.join(IMG, f))
units = K.build()
pages = []
for u in units:
    prm = [x.strip() for x in u['sig'].split('(', 1)[1].rsplit(')', 1)[0].split(',') if x.strip()]
    g = build_lanes(u['sig'], u['lanes'], u['items'], frame='uml', params=prm)
    u['png'] = os.path.join(IMG, f'{u["ma"]} {u["lop"]}.{u["ten"]}.png')
    to_png(g, u['png'])
    pages.append(to_drawio_page(g, f'{u["ma"]} {u["ten"]}', u['ma']))
open(os.path.join(IMG, 'Activity UC01.drawio'), 'w', encoding='utf-8').write(drawio_file(pages))

d = Document()
st = d.styles['Normal']; st.font.name = 'Times New Roman'; st.font.size = Pt(13)
st.element.rPr.rFonts.set(qn('w:eastAsia'), 'Times New Roman')
for s in d.sections:
    s.left_margin = Cm(3); s.right_margin = Cm(2); s.top_margin = Cm(2); s.bottom_margin = Cm(2)


def para(t, bold=False, italic=False, align=None):
    x = d.add_paragraph(); r = x.add_run(t); r.bold = bold; r.italic = italic
    if align is not None: x.alignment = align
    return x


para('4.9.1. UC01 – Tra cứu thông tin du lịch', bold=True)
para('Sequence diagram UC01 (thứ tự thông điệp theo chương 3, hàm theo 4.7 và Bảng 4.82, bảng dữ liệu theo 4.8):')
d.add_picture(SEQ, width=Cm(16)); d.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER
para('Hình 4.9.1. Sequence diagram UC01', italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)
para('Xác định unit: theo bảng thuật ngữ ISTQB, unit (component, module) là phần của hệ thống kiểm thử được một cách độc lập. '
     'Trên sequence, hàm kiểm thử độc lập được (không cần giả lập hàm con) là hàm nhỏ nhất, bên trong không gọi hàm con nào khác của hệ thống; '
     'đó là unit. Câu lệnh Model gửi xuống CSDL do framework truy cập dữ liệu thực hiện nên không tính là hàm con. '
     'Hàm còn gọi hàm khác là nơi ghép các unit; phần chỉ gồm điều kiện kiểm tra (if/else) thuộc hàm gọi nó. Cả hai không đặc tả như unit.')
para('Thiết kế unit: mỗi unit được mô tả bằng các thuộc tính của thực thể thiết kế theo IEEE 1016 (định danh, kiểu, mục đích, '
     'chức năng, thành phần con, phụ thuộc, giao diện, tài nguyên, xử lý, dữ liệu); phần xử lý vẽ bằng activity diagram UML 2.5.1.')
NOT = [('1.1, 1.1.1', 'TraCuuThongTinController / TraCuuThongTinService', 'moTraCuu()', 'Gọi layDanhSachDiemDen'),
       ('3.1, 3.1.1', 'TraCuuThongTinController / TraCuuThongTinService', 'traCuu(tieuChi)', 'Gọi kiemTraTieuChi, timTheoTieuChi, timDaCongBo, locDangHoatDong'),
       ('A1.1, A1.1.1', 'TraCuuThongTinController / TraCuuThongTinService', 'timGanViTri(viTri)', 'Gọi timGanViTri của DiaDiemDuLich, CoSoDichVu'),
       ('6.1, 6.1.1', 'TraCuuThongTinController / TraCuuThongTinService', 'xemChiTiet(loai, ma)', 'Gọi layChiTiet, layDanhGiaHienThi, layTheoMuc'),
       ('3.2', 'TraCuuThongTinService', 'kiemTraTieuChi(tieuChi)', 'Không gọi hàm con nhưng chỉ là các điều kiện kiểm tra (if/else) nằm trong traCuu, không có xử lý riêng')]
para('Bảng 4.9.0a. Các hàm không phải unit', italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)
t = d.add_table(rows=1, cols=4); t.style = 'Table Grid'
for c, h in zip(t.rows[0].cells, ['Thông điệp', 'Lớp', 'Hàm', 'Lý do']):
    c.text = ''; c.paragraphs[0].add_run(h).bold = True
for r in NOT:
    cs = t.add_row().cells
    for c, v in zip(cs, r): c.text = v
d.add_paragraph()
para('Bảng 4.9.0b. Các unit của UC01', italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)
t = d.add_table(rows=1, cols=4); t.style = 'Table Grid'
for c, h in zip(t.rows[0].cells, ['Mã unit', 'Thông điệp', 'Lớp', 'Hàm']):
    c.text = ''; c.paragraphs[0].add_run(h).bold = True
for u in units:
    cs = t.add_row().cells
    for c, v in zip(cs, [u['ma'], u['so'], u['lop'], u['sig']]): c.text = v
d.add_paragraph()
import json
SPEC = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'ent47_spec.json'), encoding='utf-8'))
CN = {'1.1.2': 'Đọc toàn bộ địa điểm du lịch, sắp theo tên, trả danh sách.',
      '3.2': 'Kiểm tra độ dài từ khóa, điểm đến và loại thuộc danh mục, tiêu chí không trống; trả đúng hoặc sai.',
      '3.3': 'Đọc địa điểm du lịch khớp từ khóa, điểm đến, loại; trả danh sách.',
      '3.4': 'Đọc cơ sở dịch vụ đã công bố khớp tiêu chí; trả danh sách.',
      '3.5': 'Đọc dịch vụ du lịch đã công bố khớp tiêu chí; trả danh sách.',
      '3.6': 'Đọc nhà cung cấp trong danh sách mã đã xác minh và đang hoạt động; trả danh sách.',
      'A1.2': 'Đọc địa điểm có tọa độ, tính khoảng cách tới vị trí, sắp gần trước; trả danh sách.',
      'A1.3': 'Đọc cơ sở đã công bố có tọa độ, tính khoảng cách tới vị trí, sắp gần trước; trả danh sách.',
      '6.2': 'Đọc một địa điểm theo mã; trả đối tượng hoặc null.',
      '6.3': 'Đọc một cơ sở theo mã; trả đối tượng hoặc null.',
      '6.4': 'Đọc một dịch vụ theo mã; trả đối tượng hoặc null.',
      '6.5': 'Đọc đánh giá đang hiển thị của dịch vụ, bỏ phản hồi đã ẩn; trả danh sách.',
      '6.6': 'Đọc câu hỏi đang hiển thị của mục, mới nhất trước; trả danh sách.',
      '6.7': 'Đọc bài kinh nghiệm đang hiển thị của mục, chuyến gần nhất trước; trả danh sách.'}
GOI = {'1.1': 'TraCuuThongTinService.moTraCuu', '3': 'TraCuuThongTinService.traCuu',
       'A1': 'TraCuuThongTinService.timGanViTri', '6': 'TraCuuThongTinService.xemChiTiet'}


def caller(so):
    return GOI['1.1'] if so.startswith('1.1') else GOI[so.split('.')[0]]


for i, u in enumerate(units, 1):
    svc = u['lop'] == K.SVC
    pt = None if svc else SPEC[u['lop']]['pt'][u['ten']][0]
    para(f'{u["ma"]} – {u["lop"]}.{u["ten"]}', bold=True)
    rows = [
        ('Định danh', f'{u["ma"]}; {u["lop"]}.{u["ten"]}'),
        ('Kiểu', 'Phương thức riêng (private) của lớp điều khiển TraCuuThongTinService' if svc
         else f'Phương thức tĩnh (public static) của lớp thực thể {u["lop"]} (Model, 4.7)'),
        ('Mục đích', u['purpose']),
        ('Chức năng', CN[u['so']]),
        ('Thành phần con', 'Không có (không gọi hàm nào khác của hệ thống)'),
        ('Phụ thuộc', f'Được gọi bởi {caller(u["so"])} tại thông điệp {u["so"]}'),
        ('Giao diện', u['sig'] + chr(10) + 'Vào: ' + u['vao'] + chr(10) + 'Ra: ' + u['ra']),
        ('Tài nguyên', 'Không dùng CSDL' if svc else f'CSDL – bảng {u["lop"]} (4.8)'),
        ('Xử lý', f'Theo Hình 4.9.{i + 1}'),
        ('Dữ liệu', K.MBYSO[u["so"]]['du_lieu']),
    ]
    para(f'Bảng 4.9.{i}. Đặc tả unit {u["ma"]}', italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)
    t = d.add_table(rows=1, cols=2); t.style = 'Table Grid'
    for c, h in zip(t.rows[0].cells, ['Thuộc tính', 'Nội dung']):
        c.text = ''; c.paragraphs[0].add_run(h).bold = True
    for a, b in rows:
        cs = t.add_row().cells; cs[0].text = a; cs[1].text = b
    for row in t.rows:
        row.cells[0].width = Cm(3.5); row.cells[1].width = Cm(12.5)
        for c in row.cells:
            for p_ in c.paragraphs:
                for r_ in p_.runs: r_.font.size = Pt(12)
    d.add_paragraph()
    d.add_picture(u['png'], width=Cm(13)); d.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER
    para(f'Hình 4.9.{i + 1}. Activity diagram unit {u["ma"]} {u["lop"]}.{u["ten"]}', italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)
d.save(OUT); print(OUT, len(units), 'unit')
