"""Thay hình, chú thích và các câu dẫn hình của mục 4.9 bằng hình mới trong docs/4.9_hinh.

python update_docx.py <docx gốc> <docx kết quả>
"""
import copy, json, re, sys
import docx
from docx.shared import Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.text.paragraph import Paragraph
from PIL import Image

SRC, DST = sys.argv[1], sys.argv[2]
IMG = '../../docs/4.9_hinh/'
M = json.load(open('manifest.json', encoding='utf-8'))
by_uc = {}
for m in M:
    by_uc.setdefault(m['uc'], {'seq': [], 'flow': []})[m['kind']].append(m)

d = docx.Document(SRC)
body = d.element.body
A = '{http://schemas.openxmlformats.org/drawingml/2006/main}blip'
W = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'

MAX_W, MAX_H = 16.0, 22.0


def has_img(p):
    return bool(p._p.findall('.//' + A))


def set_text(p, text):
    runs = p.runs
    if not runs:
        p.add_run(text)
        return
    runs[0].text = text
    for r in runs[1:]:
        r._r.getparent().remove(r._r)


def part_label(m):
    c = m['part'].replace('@flow', '').strip()
    return c


def ops_of(m):
    seen = []
    for c in m['calls']:
        if c[0] and c[0] not in seen:
            seen.append(c[0])
    return seen


def fig_list(ms):
    if len(ms) == 1:
        return f'Hình 4.{ms[0]["num"]}'
    return 'Hình ' + ', '.join(f'4.{m["num"]}' for m in ms[:-1]) + f' và 4.{ms[-1]["num"]}'


def seq_intro(uc, ms):
    if len(ms) == 1:
        return (f'Sequence diagram của {uc} ở Hình 4.{ms[0]["num"]}, gồm các hàm điều phối '
                f'{", ".join(ops_of(ms[0]))}. Đường sống gồm tác nhân, View, Controller, Model, Database; thông điệp giữ số của '
                'chương 3, nhánh lỗi đặt trong khung break, luồng tùy chọn trong khung opt.')
    parts = '; '.join(f'Hình 4.{m["num"]} – {part_label(m)}: {", ".join(ops_of(m))}' for m in ms)
    return (f'{uc} có {len(ms)} tác nhân nên được vẽ thành {len(ms)} sequence diagram, mỗi tác nhân một hình ({parts}). '
            'Đường sống gồm tác nhân, View, Controller, Model, Database; thông điệp giữ số của chương 3, nhánh lỗi đặt trong khung break, luồng tùy chọn trong khung opt.')


def flow_intro(uc, ms):
    return (f'Lưu đồ logic của {uc} ({fig_list(ms)}) đi theo đúng trình tự của sequence diagram, mỗi sequence diagram một lưu đồ. '
            'Mỗi khối là đúng một thông điệp của sequence diagram, ghi cùng số và cùng nhãn; mỗi hình thoi '
            'kiểm tra kết quả của bước vừa thực hiện và chỉ mang một điều kiện, ghi bên cạnh hình thoi, hai nhánh ghi Đúng, Sai. Nhánh lỗi '
            'hiển thị thông báo kèm mã lỗi rồi dẫn về điểm kết thúc duy nhất của lưu đồ, hoặc quay lại bước nhập '
            '(đường nét đứt) khi lỗi nằm ở dữ liệu người dùng nhập.')


def new_par_after(anchor_el, template_p):
    el = copy.deepcopy(template_p._p)
    for r in el.findall(W + 'r'):
        el.remove(r)
    for h in el.findall(W + 'hyperlink'):
        el.remove(h)
    anchor_el.addnext(el)
    return Paragraph(el, template_p._parent)


def add_figure(anchor_el, m, img_tpl, cap_tpl):
    p = new_par_after(anchor_el, img_tpl)
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    w, h = Image.open(IMG + m['file']).size
    ratio = h / w
    width = MAX_W
    if width * ratio > MAX_H:
        width = MAX_H / ratio
    p.add_run().add_picture(IMG + m['file'], width=Cm(width))
    c = new_par_after(p._p, cap_tpl)
    c.alignment = WD_ALIGN_PARAGRAPH.CENTER
    c.add_run(m['caption'])
    for r, rt in zip(c.runs, cap_tpl.runs[:1]):
        r.bold = rt.bold
        r.italic = rt.italic
        if rt.font.size:
            r.font.size = rt.font.size
        if rt.font.name:
            r.font.name = rt.font.name
    return c._p


paras = d.paragraphs
img_tpl = next(p for p in paras if has_img(p))
cap_tpl = next(p for p in paras if p.text.startswith('Hình 4.39'))
cap_tpl = copy.deepcopy(cap_tpl._p)
cap_tpl = Paragraph(cap_tpl, img_tpl._parent)
img_tpl = Paragraph(copy.deepcopy(img_tpl._p), img_tpl._parent)

uc = None
sub = None
pending = []    # (intro paragraph, kind)
for p in list(d.paragraphs):
    t = p.text.strip()
    st = p.style.name if p.style is not None else ''
    if st.startswith('Heading'):
        m = re.match(r'4\.9\.\d+\. (UC\d+)', t)
        if m and st == 'Heading 3':
            uc = m.group(1)
            sub = None
            continue
        if st == 'Heading 3':
            uc = None
        if uc and st == 'Heading 4':
            sub = 'seq' if 'Sequence diagram' in t else ('flow' if 'Lưu đồ logic' in t else None)
            first = True
            continue
    if not uc or not sub:
        continue
    if has_img(p) or re.match(r'Hình 4\.\d+\.', t):
        p._p.getparent().remove(p._p)
        continue
    if t and first:
        ms = by_uc[uc][sub]
        set_text(p, seq_intro(uc, ms) if sub == 'seq' else flow_intro(uc, ms))
        anchor = p._p
        for m in ms:
            anchor = add_figure(anchor, m, img_tpl, cap_tpl)
        first = False
        continue

# 4.9.1: quy ước vẽ
for p in d.paragraphs:
    t = p.text
    if t.startswith('Bước 1. Vẽ sequence diagram'):
        set_text(p, 'Bước 1. Vẽ sequence diagram từ communication diagram của SUC, mỗi tác nhân một hình. Đường sống theo kiến trúc '
                    'MVC kết hợp ba tầng ở 4.2: tác nhân, View, Controller, Model (Service và các lớp thực thể) và Database. Thông '
                    'điệp giữ đúng tên và số thứ tự của chương 3: tác nhân gọi View, View gọi Controller, Controller gọi Model, Model '
                    'trả KetQua và Controller gọi thao tác hiển thị của View; bước bổ sung ở thiết kế đánh số con của bước chương 3 '
                    'đứng trước, lỗi theo mã chung ghi mã C03–C07. Mỗi hàm mà Model gọi (hàm kiểm tra, hàm của lớp thực thể) là một '
                    'thông điệp tự gọi trên Model, ghi theo dạng Lớp.hàm(tham số) và mang số của chương 3; hàm nào đọc, ghi dữ '
                    'liệu thì ngay sau đó gửi câu lệnh tới Database (SELECT, INSERT, UPDATE, DELETE) với số con của hàm đó, '
                    'Database trả kết quả bằng mũi tên nét đứt. Nhờ vậy mỗi hàm trên sequence diagram tương ứng đúng một khối '
                    'trên lưu đồ logic, cùng số và cùng nhãn. Nhánh lỗi đặt trong khung break, phần hợp lệ đi tiếp ngay sau khung; rẽ nhánh theo dữ liệu '
                    'đặt trong khung alt, bước chung của các nhánh vẽ một lần sau khung; luồng tùy chọn đặt trong khung opt, phép lặp '
                    'trong khung loop.')
    elif t.startswith('Unit là hàm nhỏ nhất'):
        set_text(p, 'Unit là hàm nhỏ nhất do nhóm thiết kế, tức là hàm không gọi tới hàm nào khác của hệ thống mà chỉ dùng '
                    'thư viện có sẵn của nền tảng đã chọn ở 4.3. Đây cũng là đơn vị được kiểm thử đơn vị. Hàm của Controller và '
                    'Service gọi tới nhiều unit theo một trình tự nhất định nên được gọi là hàm điều phối. Hàm điều phối không chứa '
                    'quy tắc nghiệp vụ riêng, chỉ quyết định gọi unit nào, theo thứ tự nào và dừng ở đâu khi có lỗi. Các hàm có sẵn '
                    'của nền tảng (lưu thay đổi, trả trang, chuyển trang) không phải unit và không được đặc tả.')
    elif t.startswith('Bước 2. Vẽ lưu đồ logic'):
        set_text(p, 'Bước 2. Vẽ lưu đồ logic cho từng sequence diagram, mỗi sequence diagram một lưu đồ; mỗi khối là đúng một '
                    'thông điệp của sequence diagram, ghi cùng số và cùng nhãn: thao tác của tác nhân là khối nhập, lời gọi '
                    'Controller → Model là khối xử lý; mỗi hàm mà Model gọi trong luồng (hàm kiểm tra, hàm đọc, ghi của lớp thực thể) '
                    'là khối xử lý định nghĩa trước, ghi theo dạng Lớp.hàm(tham số) để thấy vai trò của hàm trong luồng; thao tác hiển thị của View là khối xuất. Điều kiện của khung break, alt, opt trở thành '
                    'hình thoi; mỗi hình thoi một điều kiện. Nhánh lỗi hiển thị thông báo kèm mã lỗi rồi dẫn về điểm kết thúc, '
                    'hoặc quay lại bước nhập khi lỗi nằm ở dữ liệu người dùng nhập. Mỗi lưu đồ có đúng một điểm bắt đầu và một '
                    'điểm kết thúc.')
    elif t.startswith('Ký hiệu lưu đồ theo ISO 5807'):
        set_text(p, 'Ký hiệu lưu đồ theo ISO 5807: hình bầu dục là bắt đầu và kết thúc, mỗi lưu đồ một điểm bắt đầu và một điểm kết '
                    'thúc; hình bình hành là nhập (thao tác của tác nhân) và xuất (trang hoặc thông báo trả về); hình chữ nhật là xử lý, '
                    'dùng cho lời gọi Controller → Model; hình chữ nhật có hai vạch đứng ở hai '
                    'bên (xử lý định nghĩa trước) là lời gọi unit, ghi theo dạng Lớp.hàm(tham số); hình thoi là điều kiện kiểm tra kết '
                    'quả unit, hình thoi để trống, mỗi hình thoi chỉ một điều kiện, ghi bên cạnh, hai nhánh ghi Đúng, Sai; hình giới hạn vòng lặp (chữ nhật '
                    'vát góc) đánh dấu đầu và cuối vòng lặp; đường nét đứt là quay lại bước nhập; chấm tròn là điểm các nhánh nhập lại; '
                    'chỗ hai đường nối cắt nhau mà không nối với nhau được vẽ cầu vượt. '
                    'Mã lỗi ghi theo luồng ngoại lệ của đặc tả SUC (UC17-E1…) hoặc mã thông báo chung C03 – C07 (Bảng ở 4.9.22). Tên '
                    'hàm giữ như 4.7.')

# các chỗ còn dẫn số hình cũ của UC17
uc17 = by_uc['UC17']
OLDMAP = {'4.123': uc17['seq'][0]['num'], '4.124': uc17['seq'][0]['num'], '4.127': uc17['flow'][0]['num'],
          '4.128': uc17['flow'][0]['num'], '4.129': uc17['flow'][0]['num'], '4.130': uc17['flow'][0]['num'],
          '4.131': uc17['flow'][1]['num']}
def fix_old(p):
    for r in p.runs:
        t = r.text
        for a, b in OLDMAP.items():
            t = re.sub(r'Hình ' + re.escape(a) + r'(?!\d)', f'Hình 4.{b}', t)
        if t != r.text:
            r.text = t
for p in d.paragraphs:
    fix_old(p)
for tb in d.tables:
    for row in tb.rows:
        for c in row.cells:
            for p in c.paragraphs:
                fix_old(p)

# "Được gọi bởi": tính lại số thông điệp theo hình mới
calls = {}
for m in M:
    if m['kind'] != 'seq':
        continue
    for req, cls, fn, n in m['calls']:
        calls.setdefault((cls, fn), []).append(f'{m["uc"]} {req} – Hình 4.{m["num"]} ({n})')
missing_spec = set(calls)
unused = []
cur_unit = None
for el in body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p':
        t = ''.join(x.text or '' for x in el.iter(W + 't'))
        mm = re.match(r'Bảng 4\.\d+\. Đặc tả unit (\w+)\.(\w+)', t)
        cur_unit = (mm.group(1), mm.group(2)) if mm else None
    elif tag == 'tbl' and cur_unit:
        tbl = docx.table.Table(el, d)
        for row in tbl.rows:
            if row.cells[0].text.strip() == 'Được gọi bởi':
                lst = calls.get(cur_unit)
                missing_spec.discard(cur_unit)
                if lst:
                    cell = row.cells[1]
                    set_text(cell.paragraphs[0], '; '.join(lst))
                else:
                    unused.append(cur_unit)
        cur_unit = None

d.save(DST)
print('Hàm có trong hình nhưng chưa có bảng đặc tả unit:')
for k in sorted(missing_spec):
    print('  ', '.'.join(k))
print('Bảng đặc tả unit không còn lời gọi nào trên hình:')
for k in unused:
    print('  ', '.'.join(k))
