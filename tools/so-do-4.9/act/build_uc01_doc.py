"""Word mẫu 4.9 – UC01: sequence → xác định unit → thiết kế unit → activity diagram."""
import sys
from docx import Document
from docx.shared import Pt, Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
import uc01_service as S
from activity import to_text
import render_uc01_units  # vẽ lại hình (đặt u['png'])

SEQ, OUT = sys.argv[1], sys.argv[2]
d = Document()
st = d.styles['Normal']; st.font.name = 'Times New Roman'; st.font.size = Pt(13)
st.element.rPr.rFonts.set(qn('w:eastAsia'), 'Times New Roman')
for s in d.sections:
    s.left_margin = Cm(3); s.right_margin = Cm(2); s.top_margin = Cm(2); s.bottom_margin = Cm(2)
W = Cm(16)
fig = [0]; tab = [0]


def p(t, bold=False, align=None, italic=False):
    x = d.add_paragraph(); r = x.add_run(t); r.bold = bold; r.italic = italic
    if align: x.alignment = align
    return x


def h(t, lv):
    x = d.add_heading(t, lv)
    for r in x.runs: r.font.name = 'Times New Roman'; r.font.color.rgb = None
    return x


def image(path, cap):
    d.add_picture(path, width=W if 'Sequence' in path else None)
    pic = d.paragraphs[-1]; pic.alignment = WD_ALIGN_PARAGRAPH.CENTER
    shp = d.inline_shapes[-1]
    if shp.width > W: r = W / shp.width; shp.width = int(shp.width * r); shp.height = int(shp.height * r)
    if shp.height > Cm(22): r = Cm(22) / shp.height; shp.width = int(shp.width * r); shp.height = int(shp.height * r)
    fig[0] += 1
    p(f'Hình 4.9.{fig[0]}. {cap}', italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)


def table(cap, head, rows, widths):
    tab[0] += 1
    p(f'Bảng 4.9.{tab[0]}. {cap}', italic=True, align=WD_ALIGN_PARAGRAPH.CENTER)
    t = d.add_table(rows=1, cols=len(head)); t.style = 'Table Grid'
    for i, c in enumerate(head):
        t.rows[0].cells[i].text = ''; t.rows[0].cells[i].paragraphs[0].add_run(c).bold = True
    for r in rows:
        cs = t.add_row().cells
        for i, c in enumerate(r): cs[i].text = c
    for row in t.rows:
        for i, w in enumerate(widths): row.cells[i].width = Cm(w)
    for row in t.rows:
        for c in row.cells:
            for para in c.paragraphs:
                for run in para.runs: run.font.size = Pt(12)
    d.add_paragraph()


h('4.9.1. UC01 – Tra cứu thông tin du lịch', 2)
h('a) Sequence diagram', 3)
p('Sequence diagram của UC01 vẽ theo thứ tự thông điệp của phân tích động (chương 3), tên hàm và tham số theo thiết kế lớp (4.7, Bảng 4.82), bảng dữ liệu theo thiết kế cơ sở dữ liệu (4.8). Đường sống gồm khách, View, Controller, Service, Model và CSDL.')
image(SEQ, 'Sequence diagram UC01 – Tra cứu thông tin du lịch')

h('b) Đặc tả hàm', 3)
p('Các hàm trên sequence UC01 gồm hàm của TraCuuThongTinService (Controller gọi), hàm kiểm tra Service tự gọi và hàm của các lớp Model mà Service gọi. Mỗi hàm được đặc tả bằng một bảng và một activity diagram chia làn theo các đường sống tham gia (bên gọi, lớp chứa hàm, CSDL hoặc Model).')
rows = [[str(i), u['so'], u['sig'], u['lop']] for i, u in enumerate(S.ALL, 1)]
table('Các hàm của UC01', ['STT', 'Thông điệp', 'Hàm', 'Lớp (4.7)'], rows, [1, 1.8, 9.2, 4])
for i, u in enumerate(S.ALL, 1):
    name = u['sig'].split('(')[0]
    h(f'Hàm {i}. {u["lop"]}.{name}', 4)
    algo = chr(10).join(to_text(u['algo']))
    rows = [['Tên hàm', name], ['Lớp (4.7)', u['lop']], ['Chữ ký', u['sig']], ['Thông điệp gọi', u['so']],
            ['Mục đích', u['muc_dich']], ['Đầu vào', u['vao']], ['Đầu ra', u['ra']]]
    if u.get('goi'):
        rows.append(['Hàm được gọi', u['goi']])
    rows += [['Dữ liệu sử dụng (4.8)', u['du_lieu']], ['Thuật toán', algo]]
    table(f'Đặc tả hàm {u["lop"]}.{name}', ['Mục', 'Nội dung'], rows, [4, 12])
    image(u['png'], f'Activity diagram hàm {u["lop"]}.{name}')
d.save(OUT); print(OUT, fig[0], 'hình', tab[0], 'bảng')
