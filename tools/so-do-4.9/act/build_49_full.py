"""Dựng Word mục 4.9 đầy đủ từ uc49/ucXX.py: sequence → xác định unit → đặc tả + activity từng unit.
Chạy: python build_49_full.py <thư mục sequence PNG> <docx ra> <thư mục hình activity>"""
import os, re, sys, glob, json, importlib
import activity
activity.FONT = 'C:/Windows/Fonts/times.ttf'
import grid_act
from flowdsl import build_flow
from activity import to_png, to_drawio_page, drawio_file
from docx import Document
from docx.shared import Pt, Cm
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'uc49'))
SEQ, OUT, IMG = sys.argv[1], sys.argv[2], sys.argv[3]
WEB = os.path.join(HERE, '..', '..', '..', 'src', 'HoTroDuLich.Web', 'Controllers')
SUC = json.load(open(os.path.join(HERE, 'suc.json'), encoding='utf-8'))
os.makedirs(IMG, exist_ok=True)
for f in glob.glob(os.path.join(IMG, '*.png')):
    os.remove(f)
DIO = os.path.join(os.path.dirname(os.path.abspath(IMG)), 'drawio')
os.makedirs(DIO, exist_ok=True)

# ---- nơi gọi: action của Controller có tiêm lớp chứa unit và gọi .Ham(
CTRL = {}
for f in glob.glob(os.path.join(WEB, '**', '*.cs'), recursive=True):
    CTRL[os.path.basename(f)[:-3]] = open(f, encoding='utf-8').read()


def callers(lop, ham):
    out = []
    for name, s in CTRL.items():
        if lop not in s and not (lop in ('TimKiemThongTinService',) and 'ITimKiemThongTinService' in s):
            continue
        for m in re.finditer(r'\.' + re.escape(ham) + r'\s*\(', s):
            head = s[:m.start()]
            acts = re.findall(r'public\s+(?:async\s+)?(?:Task<)?IActionResult>?\s+(\w+)\s*\(', head)
            if acts:
                out.append(f'{name}.{acts[-1]}')
    return ', '.join(sorted(set(out))) or 'Không thấy action gọi trực tiếp'


def sig_title(u):
    return f'{u["dlop"]}.{u["dsig"]}'


# ---- hàm thiết kế 4.7 (svc482.json): lớp, chữ ký có kiểu, lời gọi con, lớp thực thể
SVC = {}
for c_, m_, con_, ent_ in json.load(open(os.path.join(HERE, 'svc482.json'), encoding='utf-8')):
    SVC[(c_, m_.split('(')[0])] = (m_, con_, ent_)
import gen_all as G, seq_full as Q
CTL = {}
for uc_ in G.CH3:
    for f_ in G.build_uc(uc_)[0]:
        L_, E_ = Q.seq_of(f_, uc_)
        nm = {k: v.lstrip(':') for k, v, _ in L_}
        for e in E_:
            if e[0] == 'm' and e[1] == 'C' and e[2] == 'S':
                CTL[(uc_, e[3].split(':')[0])] = nm['C']


import seq49, check_49
BAD = []
SEQU = seq49.units()


def muc_dich(uc, so):
    suc = SUC[uc]
    m = re.match(r'(A\d+|E\d+)\.', so)
    if m:
        for t in suc.get('thay', []) + suc.get('ngoai', []):
            if t.startswith(m.group(1) + ' '):
                ten, _, nd = t.partition(': ')
                return f'{nd} (luồng {ten.split(" (")[0]})'
        return f'Luồng {m.group(1)}'
    n = int(so.split('.')[0])
    ch = suc['chinh']
    if n < len(ch) and ch[n].startswith('Hệ thống'):
        return f'{ch[n]} (SUC bước {n}–{n + 1})'
    return f'{ch[n - 1]} (SUC bước {n})'


def thiet_ke(uc, u):
    c_, m_ = re.match(r'(\w+)\.(\w+)\(', u['tk']).groups()
    sig, con, ent = SVC[(c_, m_)]
    u.update(dlop=c_, dham=m_, dsig=sig, dcon=con if con != '—' else 'Không có',
             dent=ent.split(': ', 1)[1] if ': ' in ent else '',
             ctl=CTL.get((uc, u['so']), c_.replace('Service', 'Controller')))
    u['dlanes'] = [c_ if i == 0 else x for i, x in enumerate(u['lanes'])]
    args = re.match(r'\w+\((.*)\)$', sig).group(1)
    u['dvao'] = args if args else 'Không có'
    x = SEQU[(uc, u['so'], m_)]
    extra = [y for k_, y in SEQU.items() if k_[0] == uc and k_[2] == m_ and y['lop'] == c_ and k_[1] != u['so']]
    u['flow'] = seq49.flow_of(x, extra)
    sp = seq49.spec_of(x, extra)
    u['dlanes'] = [c_, 'Model', 'CSDL']
    u['ctl'] = x['ctl']
    u.update(dcon=sp['con'], ra=sp['ra'], du_lieu=sp['du_lieu'], chuc_nang=sp['chuc_nang'], tai_nguyen=sp['tai_nguyen'],
             muc_dich=muc_dich(uc, u['so']) + (f'; dùng chung cho thông điệp {", ".join(sp["gop"])}' if sp['gop'] else ''))


# ---- Word
d = Document()
st = d.styles['Normal']; st.font.name = 'Times New Roman'; st.font.size = Pt(13)
st.element.rPr.rFonts.set(qn('w:eastAsia'), 'Times New Roman')
for s in d.sections:
    s.left_margin = Cm(3); s.right_margin = Cm(2); s.top_margin = Cm(2); s.bottom_margin = Cm(2)
C = WD_ALIGN_PARAGRAPH.CENTER
nb, nh = [0], [0]


def para(t, bold=False, italic=False, align=None, size=None):
    x = d.add_paragraph(); r = x.add_run(t); r.bold = bold; r.italic = italic
    if size: r.font.size = Pt(size)
    if align is not None: x.alignment = align
    return x


def bang(ten):
    nb[0] += 1
    para(f'Bảng 4.{nb[0]}. {ten}', italic=True, align=C)


def hinh(path, ten, w=15, hmax=21):
    nh[0] += 1
    d.add_picture(path, width=Cm(w)); d.paragraphs[-1].alignment = C
    sh = d.inline_shapes[-1]
    if sh.height > Cm(hmax):
        r = Cm(hmax) / sh.height; sh.width = int(sh.width * r); sh.height = int(sh.height * r)
    para(f'Hình 4.{nh[0]}. {ten}', italic=True, align=C)
    return nh[0]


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


NB0 = int(os.environ.get('BANG0', '151')); NH0 = int(os.environ.get('HINH0', '22'))
nb[0], nh[0] = NB0, NH0

para('4.9. Thiết kế chi tiết xử lý', bold=True, size=14)
para('Thiết kế chi tiết xử lý mô tả cách hệ thống thực hiện từng SUC ở mức hàm, dựa trên phân tích động (chương 3), '
     'thiết kế lớp (4.7) và thiết kế cơ sở dữ liệu (4.8).')
para('4.9.1. Quy trình và quy ước', bold=True)
para('Mỗi SUC được thiết kế qua ba bước:')
para('Bước 1. Sequence diagram: vẽ theo bảng thông điệp chương 3, đường sống View → Controller → Service → Model → CSDL; '
     'tên hàm và tham số theo 4.7, bảng dữ liệu theo 4.8.')
para('Bước 2. Xác định unit: unit là hàm của Service mà Controller gọi để thực hiện một bước của SUC (thông điệp dạng x.1.1). '
     'Thao tác của tác nhân, action của Controller, hiển thị của View không phải unit; lời gọi tới lớp thực thể và câu lệnh tới CSDL '
     'là các bước bên trong unit.')
para('Bước 3. Thiết kế unit: đặc tả theo các thuộc tính của IEEE 1016 (định danh, kiểu, mục đích, chức năng, thành phần con, phụ thuộc, '
     'giao diện, tài nguyên, xử lý, dữ liệu) và activity diagram (UML 2.5.1). Activity viết bằng câu lệnh ngắn: mỗi hành động là một lệnh '
     'gán, gọi hàm, throw hoặc return; mỗi nút quyết định có điều kiện và nhánh [else]; làn Service kiểm tra, rẽ nhánh và trả kết quả, '
     'làn Model lấy hoặc ghi dữ liệu, làn CSDL ghi bảng được đọc, ghi; một nút bắt đầu và một nút kết thúc. Ràng buộc chi tiết của các hàm '
     'kiểm tra ghi trong bảng đặc tả.')

pages = []
sec = 1
for k in range(1, 21):
    uc = f'UC{k:02d}'
    try:
        mod = importlib.import_module(uc.lower())
    except ModuleNotFoundError:
        continue
    sec += 1
    para(f'4.9.{sec}. {uc} – {SUC[uc]["ten"] if isinstance(SUC[uc], dict) and "ten" in SUC[uc] else SUC[uc]}', bold=True)
    para('a) Sequence diagram', bold=True)
    seqs = sorted(glob.glob(os.path.join(SEQ, f'Sequence {uc}.png')) + glob.glob(os.path.join(SEQ, f'Sequence {uc} - *.png')))
    for i, p in enumerate(seqs, 1):
        hinh(p, f'Sequence diagram {uc}' + (f' ({i})' if len(seqs) > 1 else ''), 16, 22)
    para('b) Xác định unit', bold=True)
    U = mod.UNITS
    para(f'Xét các thông điệp Controller gửi tới Service trên sequence diagram của {uc}; mỗi thông điệp là một unit, '
         f'các lời gọi tới lớp thực thể và CSDL nằm trong unit. {uc} có {len(U)} unit.')
    bang(f'Unit của {uc}')
    for i, u in enumerate(U, 1):
        u['ma'] = f'{uc}-U{i:02d}'
        thiet_ke(uc, u)
    table(['Mã', 'Thông điệp', 'Lớp Service', 'Unit (hàm thiết kế 4.7)'],
          [[u['ma'], u['so'], u['dlop'], u['dsig']] for u in U], [2.2, 1.8, 4.5, 7.5])
    para('c) Thiết kế unit', bold=True)
    for u in U:
        nodes, edges = build_flow(u['flow'])
        g = grid_act.build(sig_title(u), u['dlanes'], nodes, edges)
        png = os.path.join(IMG, f'{u["ma"]} {u["dlop"]}.{u["dham"]}.png')
        iss = check_49.check(g)
        if iss:
            BAD.append(f'{u["ma"]}: ' + '; '.join(iss[:4]))
        to_png(g, png)
        pages.append(to_drawio_page(g, f'{u["ma"]} {u["dham"]}', u['ma']))
        para(f'{u["ma"]} – {u["dlop"]}.{u["dham"]}', bold=True)
        bang(f'Đặc tả unit {u["ma"]}')
        hn = nh[0] + 1
        table(['Thuộc tính', 'Nội dung'], [
            ('Định danh', f'{u["ma"]}; {u["dlop"]}.{u["dham"]} (thông điệp {u["so"]})'),
            ('Kiểu', f'Phương thức public của {u["dlop"]}'),
            ('Mục đích', u['muc_dich']),
            ('Chức năng', u['chuc_nang']),
            ('Thành phần con', u['dcon']),
            ('Phụ thuộc', f'Được gọi bởi: {u["ctl"]} (thông điệp {u["so"]})' + (f'\nSử dụng lớp: {u["dent"]}' if u['dent'] else '')),
            ('Giao diện', u['dsig'] + '\nVào: ' + u['dvao'] + '\nRa: ' + u['ra']),
            ('Tài nguyên', u['tai_nguyen']),
            ('Xử lý', f'Theo Hình 4.{hn}'),
            ('Dữ liệu', u['du_lieu']),
        ], [3.5, 12.5])
        hinh(png, f'Activity diagram unit {u["ma"]} {u["dlop"]}.{u["dham"]}', 14, 21)

open(os.path.join(DIO, 'Activity 4.9.drawio'), 'w', encoding='utf-8').write(drawio_file(pages))
d.save(OUT)
print(OUT, len(pages), 'unit; lỗi bố cục:', len(BAD)); [print(' ', b) for b in BAD]; print('chưa đổi thành mã:', sorted(seq49.MISS))
