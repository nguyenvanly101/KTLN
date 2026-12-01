"""Word 4.9 – UC01: sequence → unit → so với website → thiết kế lại unit (bảng IEEE 1016 + activity UML 2.5.1)."""
import os, sys
import activity
activity.FONT = 'C:/Windows/Fonts/consola.ttf'
import layout_v3
layout_v3.MERGE = True
layout_v3.ONE_FINAL = True
layout_v3.is_term = lambda n: isinstance(n, activity.R)
from layout_v3 import build_lanes
from activity import to_png, to_drawio_page, drawio_file
from docx import Document
from docx.shared import Pt, Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
import uc01_web as W
import uc01_web_code  # luong activity ghi theo ma

SEQ, OUT, IMG = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(IMG, exist_ok=True)
for f in os.listdir(IMG): os.remove(os.path.join(IMG, f))
pages = []
for u in W.U:
    lanes = W.LANES[:max(k for k, _ in u['flow']) + 1]
    prm = [x.strip() for x in u['sig'].split('(', 1)[1].rsplit(')', 1)[0].split(',') if x.strip()]
    title = f'{u["lop"].split(" / ")[-1]}.{u["sig"]}'
    g = build_lanes(title, lanes, u['flow'], frame='uml', params=prm)
    u['png'] = os.path.join(IMG, f'{u["ma"]} {u["lop"].split(" / ")[-1]}.{u["sig"].split("(")[0]}.png')
    to_png(g, u['png'])
    pages.append(to_drawio_page(g, f'{u["ma"]} {u["sig"].split("(")[0]}', u['ma']))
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


def table(head, rows, widths):
    t = d.add_table(rows=1, cols=len(head)); t.style = 'Table Grid'
    for c, h in zip(t.rows[0].cells, head):
        c.text = ''; c.paragraphs[0].add_run(h).bold = True
    for r in rows:
        for c, v in zip(t.add_row().cells, r): c.text = v
    for row in t.rows:
        for c, w in zip(row.cells, widths):
            c.width = Cm(w)
            for p_ in c.paragraphs:
                for r_ in p_.runs: r_.font.size = Pt(12)
    d.add_paragraph()


C = WD_ALIGN_PARAGRAPH.CENTER
para('4.9.1. UC01 – Tra cứu thông tin du lịch', bold=True)
para('a) Sequence diagram', bold=True)
para('Sequence diagram vẽ theo thứ tự thông điệp của phân tích động (chương 3), tên hàm và tham số theo thiết kế lớp (4.7, Bảng 4.82), '
     'bảng dữ liệu theo thiết kế cơ sở dữ liệu (4.8). Đã đối chiếu: đủ mọi thông điệp của chương 3; thêm lời gọi 1.1.2 layDanhSachDiemDen (có trong 4.7) '
     'để có dữ liệu cho bước mở tra cứu; mọi hàm Model đều có trong 4.7, mọi bảng đều có trong 4.8.')
d.add_picture(SEQ, width=Cm(16)); d.paragraphs[-1].alignment = C
para('Hình 4.9.1. Sequence diagram UC01', italic=True, align=C)

para('b) Xác định unit', bold=True)
para('Unit là hàm nhỏ nhất trên sequence, kiểm thử được độc lập: không gọi tiếp hàm khác của hệ thống và có xử lý thật (đọc, ghi dữ liệu, tính toán). '
     'Hàm Controller, Service còn gọi hàm khác là nơi ghép các unit; hàm chỉ gồm điều kiện kiểm tra (kiemTraTieuChi) thuộc hàm gọi nó. '
     'UC01 có 13 unit, đều là hàm Model.')
para('c) Đối chiếu với website và thiết kế lại unit', bold=True)
para('Mỗi unit được so với đoạn mã website thực hiện cùng việc; thiết kế lại theo mã: tên, chữ ký, điều kiện, giới hạn, lỗi và mọi nơi gọi (kể cả ở UC khác).')
para('Bảng 4.9.0. Unit của UC01 và hàm tương ứng trên website', italic=True, align=C)
table(['Mã', 'Thông điệp', 'Unit trong thiết kế (4.7)', 'Hàm trên website'],
      [[u['ma'], u['so'], u['tk'], f'{u["lop"]}.{u["ham"]}'] for u in W.U], [2, 1.8, 6, 6.2])

for i, u in enumerate(W.U, 1):
    para(f'{u["ma"]} – {u["lop"]}.{u["ham"]}', bold=True)
    para(f'Bảng 4.9.{i}. Đặc tả unit {u["ma"]}', italic=True, align=C)
    table(['Thuộc tính', 'Nội dung'], [
        ('Định danh', f'{u["ma"]}; thiết kế: {u["tk"]}; website: {u["lop"]}.{u["ham"]}'),
        ('Kiểu', u['kieu']),
        ('Mục đích', u['muc_dich']),
        ('Chức năng', u['chuc_nang']),
        ('Thành phần con', u['con']),
        ('Phụ thuộc', 'Được gọi bởi: ' + u['goi']),
        ('Giao diện', u['sig'] + chr(10) + 'Vào: ' + u['vao'] + chr(10) + 'Ra: ' + u['ra']),
        ('Tài nguyên', u['tai_nguyen']),
        ('Xử lý', f'Theo Hình 4.9.{i + 1}'),
        ('Dữ liệu', u['du_lieu']),
        ('So với thiết kế 4.7', u['khac']),
    ], [3.5, 12.5])
    d.add_picture(u['png'], width=Cm(13)); d.paragraphs[-1].alignment = C
    sh = d.inline_shapes[-1]
    if sh.height > Cm(21): r = Cm(21) / sh.height; sh.width = int(sh.width * r); sh.height = int(sh.height * r)
    para(f'Hình 4.9.{i + 1}. Activity diagram unit {u["ma"]} {u["lop"]}.{u["ham"]}', italic=True, align=C)
d.save(OUT); print(OUT, len(W.U), 'unit')
