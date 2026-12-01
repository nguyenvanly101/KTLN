"""Bản mẫu 4.9 – UC01 làm lại từ đầu: sequence diagram (theo phân tích động + 4.2 + 4.7) → xác định unit
(xét từng thông điệp trên sequence) → thiết kế unit → activity diagram từng unit.

python build_uc01.py <docx mẫu cũ làm khuôn định dạng> <docx ra> <thư mục hình>
"""
import copy, json, os, re, sys
import docx
from docx.shared import Cm
from docx.text.paragraph import Paragraph
from activity import to_text, to_png, to_drawio_page, drawio_file
from layout_v2 import build as build_act
from uc01_design import U as DES, FIELD
import seqdraw, uc01_seq

TPL, DST, OUT = sys.argv[1:4]
os.makedirs(OUT, exist_ok=True)
W = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = {u['unit']: u['f'] for u in json.load(open(os.path.join(HERE, 'units_docx.json'), encoding='utf-8'))}

# ---------------------------------------------------------------- 1. sequence diagram
SEQS, spages = [], []
for i, (title, lls, evs) in enumerate(uc01_seq.parts()):
    G = seqdraw.layout(lls, evs)
    path = os.path.join(OUT, f'Sequence UC01 - {i + 1}.png')
    SEQS.append((title, path, seqdraw.to_png(G, path)))
    spages.append(seqdraw.to_drawio_page(G, f'UC01 – {title}', f'uc01p{i}'))
open(os.path.join(OUT, 'Sequence UC01.drawio'), 'w', encoding='utf-8').write(
    '<mxfile host="app.diagrams.net">' + ''.join(spages) + '</mxfile>')

# ---------------------------------------------------------------- 2. xét từng thông điệp
NAME = {k: n.lstrip(':') for k, n, _ in uc01_seq.L}
SHORT = {'K': 'Khách', 'V': 'View', 'C': 'Controller', 'S': 'Service'}
KIND = {'K': 'actor', 'V': 'view', 'C': 'controller', 'S': 'service'}
ev = [e for e in uc01_seq.E if e[0] in 'mr']
SEQ_OF = {}
_k = -1
for e in uc01_seq.E:
    if e[0] == 'part':
        _k += 1
    elif e[0] == 'm':
        SEQ_OF[e[3]] = _k


def num_name(label):
    m = re.match(r'([\w.]+): (\w+)\((.*)\)', label)
    return m.group(1), m.group(2), m.group(3)


def children(i):
    """Các thông điệp gọi mà đối tượng nhận thông điệp i gửi tiếp trong lúc thực hiện nó."""
    src, dst = ev[i][1], ev[i][2]
    out = []
    if src == dst:
        return out                                  # tự gọi: trên sơ đồ không có thông điệp lồng bên trong
    for e in ev[i + 1:]:
        if e[0] == 'r' and e[1] == dst and dst != src:
            break                                   # đối tượng nhận đã trả kết quả
        if e[0] == 'm' and e[1] == 'K':
            break                                   # bước mới của tác nhân
        if e[0] == 'm' and e[1] == dst and e[2] != 'V' and not (e[2] == dst and dst == src):
            out.append(num_name(e[3])[0])
    return out


rows, units, seen = [], [], {}
for i, e in enumerate(ev):
    if e[0] != 'm':
        continue
    num, fn, args = num_name(e[3])
    src, dst = e[1], e[2]
    kind = KIND.get(dst, 'entity')
    if src == 'K':
        verdict, ch = 'Không – thao tác của người dùng', '—'
    elif kind == 'view':
        verdict, ch = 'Không – hiển thị của View (framework)', '—'
    else:
        kids = children(i)
        ch = ', '.join(dict.fromkeys(kids)) if kids else 'không'
        if kids:
            verdict = 'Không – hàm điều phối'
        else:
            verdict = 'Unit'
            key = f'{NAME[dst]}.{fn}'
            caller = f'{NAME[src]}.' + [num_name(x[3])[1] for x in ev[:i] if x[0] == 'm' and x[2] == src and x[1] != src][-1]
            if key not in seen:
                seen[key] = []
                units.append(key)
            seen[key].append((num, caller, SEQ_OF[e[3]]))
    rows.append((num, f'{SHORT.get(src, NAME[src])} → {SHORT.get(dst, NAME[dst])}', f'{fn}({args})', ch, verdict))

# gộp các dòng thao tác tác nhân và hiển thị View cho gọn? giữ từng dòng để thấy đủ mọi thông điệp
print(len(rows), 'thông điệp,', len(units), 'unit:', units)

# ---------------------------------------------------------------- 3, 4. thiết kế unit, activity diagram
SIG = {k: DES[k]['sig'] for k in units}
act_size, pages = {}, []
for i, k in enumerate(units):
    g = build_act(SIG[k], DES[k]['algo'])
    act_size[k] = to_png(g, os.path.join(OUT, f'Activity - {k}.png'))
    pages.append(to_drawio_page(g, SIG[k], f'a{i}'))
open(os.path.join(OUT, 'Activity UC01.drawio'), 'w', encoding='utf-8').write(drawio_file(pages))

# ---------------------------------------------------------------- 5. Word
d = docx.Document(TPL)
body = d.element.body


def ptext(el):
    return ''.join(t.text or '' for t in el.iter(W + 't'))


def set_text(p_el, text):
    runs = p_el.findall(W + 'r')
    for r in runs[1:]:
        p_el.remove(r)
    ts = runs[0].findall(W + 't')
    for t in ts[1:]:
        runs[0].remove(t)
    ts[0].text = text
    ts[0].set('{http://www.w3.org/XML/1998/namespace}space', 'preserve')


tpl = {}
for el in body.iterchildren():
    t = ptext(el) if el.tag == W + 'p' else ''
    if el.tag == W + 'p':
        st = el.find(f'{W}pPr/{W}pStyle')
        st = st.get(W + 'val') if st is not None else ''
        if st == 'Heading3' and 'h3' not in tpl: tpl['h3'] = el
        elif st == 'Heading4' and 'h4' not in tpl: tpl['h4'] = el
        elif t.startswith('Hình 4.') and 'cap' not in tpl: tpl['cap'] = el
        elif t.startswith('Bảng 4.') and 'tcap' not in tpl: tpl['tcap'] = el
        elif el.find(f'.//{W}drawing') is not None and 'img' not in tpl: tpl['img'] = el
        elif t.startswith('Tra cứu là chức năng') and 'body' not in tpl: tpl['body'] = el
    elif el.tag == W + 'tbl':
        n = len(el.findall(f'{W}tr/{W}tc')) // max(1, len(el.findall(W + 'tr')))
        if n == 5 and 'tbl5' not in tpl: tpl['tbl5'] = el
        elif n == 4 and 'tbl4' not in tpl: tpl['tbl4'] = el
        elif n == 2 and 'spec' not in tpl: tpl['spec'] = el
tpl = {k: copy.deepcopy(v) for k, v in tpl.items()}
for el in list(body.iterchildren()):
    if el.tag != W + 'sectPr':
        body.remove(el)
sect = body.find(W + 'sectPr')


def add(el):
    if sect is not None:
        sect.addprevious(el)
    else:
        body.append(el)
    return el


def section_break(landscape):
    """Kết thúc section hiện tại (dọc hoặc ngang) bằng một đoạn mang sectPr."""
    sp = copy.deepcopy(sect)
    pg = sp.find(W + 'pgSz')
    wv, hv = pg.get(W + 'w'), pg.get(W + 'h')
    if landscape:
        pg.set(W + 'w', hv); pg.set(W + 'h', wv); pg.set(W + 'orient', 'landscape')
        mar = sp.find(W + 'pgMar')
        if mar is not None:
            t, r, b_, l = (mar.get(W + x) for x in ('top', 'right', 'bottom', 'left'))
            mar.set(W + 'top', '1134'); mar.set(W + 'bottom', '1134'); mar.set(W + 'left', '1134'); mar.set(W + 'right', '1134')
    for ref in sp.findall(W + 'headerReference') + sp.findall(W + 'footerReference'):
        sp.remove(ref)
    p = copy.deepcopy(tpl['img'])
    for r in p.findall(W + 'r'):
        p.remove(r)
    ppr = p.find(W + 'pPr')
    ppr.append(sp)
    add(p)


def P(kind, text):
    p = copy.deepcopy(tpl[kind])
    set_text(p, text)
    return add(p)


def IMG(path, size, maxw=15.5, maxh=21.5):
    wcm, hcm = size[0] / 3 * 0.0265, size[1] / 3 * 0.0265
    k = min(1, maxw / wcm, maxh / hcm)
    p = copy.deepcopy(tpl['img'])
    for r in p.findall(W + 'r'):
        p.remove(r)
    add(p)
    Paragraph(p, d._body).add_run().add_picture(path, width=Cm(wcm * k))


def TABLE(kind, header, data, widths=None):
    t = copy.deepcopy(tpl[kind])
    trs = t.findall(W + 'tr')
    row = trs[1]
    for tr in trs[1:]:
        t.remove(tr)
    for tc, h in zip(trs[0].findall(W + 'tc'), header):
        set_text(tc.find(W + 'p'), h)
    for r in data:
        tr = copy.deepcopy(row)
        for tc, v in zip(tr.findall(W + 'tc'), r):
            ps = tc.findall(W + 'p')
            for p in ps[1:]:
                tc.remove(p)
            lines = v if isinstance(v, list) else [v]
            set_text(ps[0], lines[0].strip())
            for ln in lines[1:]:
                p = copy.deepcopy(ps[0])
                set_text(p, ln.strip())
                lvl = (len(ln) - len(ln.lstrip(' '))) // 3
                if lvl:
                    ppr = p.find(W + 'pPr')
                    ppr.append(ppr.makeelement(W + 'ind', {W + 'left': str(340 * lvl)}))
                tc.append(p)
        t.append(tr)
    return add(t)


fig, tab = 39, 152
P('h3', '4.9.2. UC01 – Tra cứu thông tin du lịch')
P('body', 'Tra cứu là chức năng khách dùng nhiều nhất và là SUC duy nhất không cần đăng nhập. Khách chọn điểm đến, loại thông tin, '
          'gõ từ khóa rồi xem danh sách địa điểm, cơ sở, dịch vụ phù hợp; từ đó mở chi tiết từng mục kèm đánh giá, câu hỏi và bài '
          'kinh nghiệm, hoặc tìm những nơi gần vị trí hiện tại. Mọi kết quả trả cho khách chỉ lấy từ nội dung đã công bố của nhà '
          'cung cấp đã xác minh và đang hoạt động (BR01-1).')

P('h4', '4.9.2.1. Sequence diagram')
P('body', f'Sequence diagram của UC01 (Hình 4.{fig} – 4.{fig + 2}) được vẽ từ sơ đồ giao tiếp và bảng thông điệp UC01 của phân tích động. '
          'Mỗi đối tượng của sơ đồ giao tiếp là một đường sống, theo kiến trúc ở 4.2 và lớp thiết kế ở 4.7: lớp biên '
          ':TraCuuThongTinView là View; lớp điều khiển được tách thành :TraCuuThongTinController nhận yêu cầu và '
          ':TraCuuThongTinService xử lý nghiệp vụ; mỗi lớp thực thể (:DiaDiemDuLich, :CoSoDichVu, :DichVuDuLich, '
          ':NhaCungCapDichVu, :DanhGiaDichVu, :CauHoi, :BaiKinhNghiem) là một đường sống riêng.')
P('body', 'Thông điệp giữ đúng số và tên của chương 3, tham số theo chữ ký ở 4.7. Thông điệp lớp điều khiển gửi tới lớp thực thể '
          'trở thành thông điệp Service gửi tới lớp thực thể; thông điệp Controller chuyển sang Service được thêm ở thiết kế, '
          'đánh số con của thông điệp đứng trước (1.1.1, 3.1.1…). Riêng thông điệp 1.1.2 layDanhSachDiemDen lấy từ phương thức '
          'bổ sung của DiaDiemDuLich ở 4.7 để có dsDiemDen cho thông điệp 1.2. Lớp thực thể đọc cơ sở dữ liệu qua Entity Framework Core nên '
          'không vẽ thêm đường sống cho cơ sở dữ liệu. Mũi tên nét đứt là giá trị trả về; nhánh lỗi đặt trong khung break, '
          'rẽ nhánh theo loại mục khách chọn (6.2 – 6.4) và theo có hay không có kết quả trong khung alt, luồng A1 trong khung opt; '
          'điều kiện của các khung lấy đúng điều kiện ghi trong bảng thông điệp chương 3.')
P('body', f'Để chữ trên hình đủ lớn, sơ đồ được tách theo ba thao tác của khách: Hình 4.{fig} (mở tra cứu và tra cứu theo '
          f'tiêu chí, bước 1–3.7), Hình 4.{fig + 1} (xem chi tiết, bước 6–6.8) và Hình 4.{fig + 2} (tìm theo vị trí, luồng A1); '
          'mỗi hình chỉ có các đường sống tham gia thao tác đó.')
seq_fig = fig
section_break(landscape=False)
for title, path, size in SEQS:
    IMG(path, size, 25, 14.5)
    P('cap', f'Hình 4.{fig}. Sequence diagram UC01 – {title}')
    fig += 1
section_break(landscape=True)

P('h4', '4.9.2.2. Xác định unit')
P('body', 'Unit là hàm nhỏ nhất do nhóm viết, tức là hàm không gọi tới hàm nào khác của hệ thống; hàm có sẵn của framework '
          '(ASP.NET Core MVC, Entity Framework Core) không tính. Để tìm unit, xét lần lượt mọi thông điệp gọi trên Hình '
          f'4.{seq_fig} – 4.{seq_fig + 2}: thông điệp có phải là một hàm do nhóm viết không, và trong lúc thực hiện, đối tượng nhận có gửi tiếp '
          'thông điệp gọi hàm nào khác không. Kết quả ở Bảng 4.' + str(tab) + '.')
P('body', 'Thao tác của khách trên giao diện không phải hàm. Thông điệp tới :TraCuuThongTinView (hienThi…, thongBao…, baoLoi…) '
          'là phần hiển thị của View, được dựng bằng Razor qua View() của ASP.NET Core MVC. Action của Controller gửi tiếp '
          'thông điệp tới Service, hàm public của Service gửi tiếp thông điệp tới lớp thực thể, nên cả hai chưa phải hàm nhỏ '
          'nhất; chúng là hàm điều phối, trình tự gọi của chúng chính là sequence diagram. Còn lại thông điệp tự gọi trên '
          'Service và thông điệp tới lớp thực thể: đối tượng nhận chỉ trả kết quả, không gửi thông điệp nào khác, nên là unit.')
P('tcap', f'Bảng 4.{tab}. Xét các thông điệp trên sequence diagram UC01')
TABLE('tbl5', ('Số', 'Gửi → nhận', 'Thông điệp', 'Gửi tiếp', 'Là unit?'), rows)
tab_x = tab
tab += 1
first_act = fig
P('body', f'Kết quả UC01 có {len(units)} unit (Bảng 4.{tab}). Mỗi unit được thiết kế ở 4.9.2.3 và vẽ activity '
          'diagram ở 4.9.2.4.')
P('tcap', f'Bảng 4.{tab}. Các unit của UC01')
TABLE('tbl4', ('Unit', 'Thông điệp', 'Hàm điều phối gọi', 'Thiết kế'),
      [(k, ', '.join(dict.fromkeys(n for n, _, _ in seen[k])), ', '.join(dict.fromkeys(c for _, c, _ in seen[k])),
        f'Bảng 4.{tab + 1 + i}, Hình 4.{first_act + i}') for i, k in enumerate(units)])
tab += 1

P('h4', '4.9.2.3. Thiết kế unit')
P('body', f'Mỗi unit được thiết kế theo mẫu ở Bảng 4.152 (Bảng 4.{tab} – 4.{tab + len(units) - 1}). Mục Thuật toán viết bằng '
          'giả mã, mỗi dòng là một hành động hoặc một nút quyết định trên activity diagram cùng tên ở 4.9.2.4; mỗi nút quyết '
          'định chỉ một điều kiện, viết sau chữ “Nếu”.')
ORDER = ['Tên, chữ ký', 'Chức năng', 'Đầu vào', 'Đầu ra', 'Tiền điều kiện', 'Hậu điều kiện', 'Dữ liệu', 'Thuật toán',
         'Ngoại lệ', 'Truy vết', 'Được gọi bởi', 'Ca kiểm thử']
for i, k in enumerate(units):
    f = {lab: DES[k][key] for lab, key in FIELD if key}
    f['Thuật toán'] = to_text(DES[k]['algo'])
    f['Được gọi bởi'] = [f'{c} – Hình 4.{seq_fig + p} ({n})' for n, c, p in seen[k]]
    data = []
    for key in ORDER:
        v = f.get(key, '')
        if isinstance(v, str):
            v = v.split('\n')
        data.append((key, v))
    P('tcap', f'Bảng 4.{tab}. Thiết kế unit {k}')
    TABLE('spec', ('Mục', 'Nội dung'), data)
    tab += 1

P('h4', '4.9.2.4. Activity diagram của unit')
P('body', f'Mỗi unit ở 4.9.2.3 được vẽ một activity diagram theo UML 2.5.1 (Hình 4.{first_act} – 4.{first_act + len(units) - 1}). '
          'Khung act ghi chữ ký của unit. Luồng đi từ nút bắt đầu qua các hành động theo đúng thứ tự giả mã. Mỗi nút quyết '
          'định (hình thoi) chỉ một điều kiện, ghi bên trái hình thoi dưới dạng câu hỏi; nhánh [Đúng] đi xuống, nhánh [Sai] '
          'rẽ phải. Các nhánh nhập lại ở nút hợp (hình thoi có nhiều cạnh vào) rồi tới nút kết thúc duy nhất.')
for k in units:
    IMG(os.path.join(OUT, f'Activity - {k}.png'), act_size[k])
    P('cap', f'Hình 4.{fig}. Activity diagram {k}')
    fig += 1
d.save(DST)
print('xong', DST)
