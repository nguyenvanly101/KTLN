"""Dựng toàn bộ mục 4.9 theo khuôn UC01 đã duyệt.

python build_49.py <docx khuôn định dạng> <docx ra> <thư mục hình>
Mỗi UC: 4.9.x.1 Sequence diagram (5 đường sống, một hình mỗi tác nhân) → 4.9.x.2 Xác định unit (xét từng thông
điệp) → 4.9.x.3 Thiết kế unit → 4.9.x.4 Activity diagram của unit. UC01 lấy bản viết tay đã duyệt
(uc01_seq2, uc01_design2); UC02–UC20 sinh từ chương 3 + đặc tả SUC + 4.7 (gen_all)."""
import copy, os, re, sys
import docx
from docx.shared import Cm
from docx.text.paragraph import Paragraph
from activity import A, R, If, Switch, Loop, to_text, to_png, to_drawio_page, drawio_file
from layout_v3 import build as build_act
import seqdraw, gen_all as GA, uc01_seq2, uc01_design2

TPL, DST, OUT = sys.argv[1:4]
os.makedirs(OUT, exist_ok=True)
W = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
SUC = GA.SUC


# ================================================================== dữ liệu từng UC
def ret_args(f):
    s = next((x for x in f['shows'] if not x['guard']), f['shows'][0] if f['shows'] else None)
    return s['args'] if s else ''


def params(sig):
    m = re.search(r'\((.*)\)', sig)
    return [p.strip() for p in m.group(1).split(',')] if m and m.group(1).strip() else []


def ca_kiem_thu(algo):
    """Mỗi nhánh của activity diagram một ca."""
    out = []

    def first_text(b):
        for n in b:
            if isinstance(n, (A, R)):
                return n.text
            if isinstance(n, If):
                return first_text(n.then) or first_text(n.else_)
        return ''

    def last_ret(b):
        for n in reversed(b):
            if isinstance(n, R):
                return n.text
            if isinstance(n, If):
                return last_ret(n.then)
            if isinstance(n, Switch):
                return last_ret(n.cases[0][1])
        return ''

    def walk(nodes):
        for n in nodes:
            if isinstance(n, If):
                if n.else_ and isinstance(n.else_[-1], R) and n.else_[-1].text.startswith('Trả lỗi'):
                    out.append(f'{n.no} → {GA.low_first(n.else_[-1].text)}.')
                    walk(n.then)
                elif n.else_:
                    out.append(f'{n.yes} → {GA.low_first(first_text(n.then))}.')
                    out.append(f'{n.no} → {GA.low_first(first_text(n.else_))}.')
                    walk(n.then); walk(n.else_)
                else:
                    out.append(f'{n.yes} → {GA.low_first(first_text(n.then))}; {n.no} → bỏ qua bước này.')
                    walk(n.then)
            elif isinstance(n, Switch):
                for g, b in n.cases:
                    out.append(f'{g} → {GA.low_first(first_text(b))}.')
                    walk(b)
    walk(algo)
    main = last_ret(algo) or 'Trả KetQua'
    return [f'KT1 – dữ liệu thỏa mọi điều kiện của luồng chính → {GA.low_first(main)}.'] + \
           [f'KT{i + 2} – {t}' for i, t in enumerate(dict.fromkeys(out))]


def uc_data(uc):
    """Trả (tiêu đề, [(nhãn tác nhân, L, E)], [unit dict], dòng xét thông điệp)."""
    ten = SUC[uc]['ten']
    if uc == 'UC01':
        seqs = [('', uc01_seq2.L, [e for e in uc01_seq2.E if e[0] != 'part'])]
        units = []
        for k, d in uc01_design2.U.items():
            units.append(dict(key=k, sig=d['sig'], algo=d['algo'], fields=d, nums=[], caller=d['goi']))
        return ten, seqs, units
    figs, exs = GA.build_uc(uc)
    seqs, units = [], []
    multi = len(figs) > 1
    for fi, fig in enumerate(figs):
        actor, view, ctl, funcs, displays = fig
        L, E = GA.seq_of(fig, uc)
        seqs.append((actor if multi else '', L, E))
    svc_names = {}
    for fi, fig in enumerate(figs):
        actor, view, ctl, funcs, displays = fig
        svc = ctl.replace('Controller', 'Service')
        for f in funcs:
            if f['kind'] != 'func' or not f.get('unit', True):
                continue
            key = f'{svc}.{f["name"]}'
            if key in svc_names:
                key = f'{svc}.{f["name"]} ({f["num"]})'
            svc_names[key] = 1
            sig482 = GA.svc_sig(svc, f['name'])
            sig = f'{svc}.{sig482}: KetQua' if sig482 else f'{svc}.{f["name"]}({f["args"]}): KetQua'
            errs = f.get('errors_all', f['errors'])
            same = [x for fg in figs for x in fg[3] if x['kind'] == 'func' and (x is f or x.get('merged_into') is f)]
            chinh = SUC[uc]['chinh']
            cn = []
            for x in same:
                n = GA.step_no(x['num'])
                if x['num'][0] == 'A':
                    a = next((t for t in SUC[uc]['thay'] if t.startswith(x['num'].split('.')[0] + ' ')), '')
                    cn.append(a.split(':', 1)[-1].strip())
                elif n and n < len(chinh):
                    cn.append(chinh[n])
            writes = {}
            for x in same:
                for st in x['steps']:
                    if st['ent']:
                        writes.setdefault(GA.VERB[GA.sql_of(st['name'])], []).append(st['ent'])
            du_lieu = '; '.join(f'{v}: {", ".join(dict.fromkeys(es))}' for v, es in writes.items()) or 'Không truy cập cơ sở dữ liệu.'
            ghi = [e for v, es in writes.items() if v != 'Đọc' for e in es]
            p = params(sig482 or '')
            fields = dict(
                sig=sig,
                chuc_nang=' '.join(dict.fromkeys(cn)) or f'Xử lý yêu cầu {f["name"]} của {actor}.',
                dau_vao='\n'.join(p) if p else 'Không có.',
                dau_ra=f'KetQua({ret_args(f)})' + (f'; hoặc lỗi {", ".join(uc + "-" + e["code"] for e in errs)}' if errs else '') + '.',
                tien=SUC[uc]['info'].get('Tiền điều kiện', 'Không có.'),
                hau=('Ghi ' + ', '.join(dict.fromkeys(ghi)) + ' khi đi hết luồng chính; nhánh lỗi không đổi dữ liệu.') if ghi else 'Không đổi dữ liệu.',
                du_lieu=du_lieu,
                ngoai_le='\n'.join(f'{uc}-{e["code"]} – {e["ten"]}: {e["xu_ly"]}' for e in errs) or 'Không có.',
                truy_vet='C3 thông điệp ' + ', '.join(s['num'] for x in same for s in x['steps']) + '; SUC ' + uc + ', ' +
                         ', '.join(('bước ' + str(GA.step_no(x['num']))) if x['num'][0] != 'A' else x['num'].split('.')[0] for x in same) +
                         (('; ' + ', '.join(e['code'] for e in errs)) if errs else '') + '.',
            )
            units.append(dict(key=key, sig=sig, algo=f['algo'], fields=fields, nums=[x['num'] + '.1' for x in same],
                              caller=f'{ctl}.{f["name"]}', fig=fi))
    return ten, seqs, units


# ================================================================== Word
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
        if st == 'Heading2' and 'h2' not in tpl: tpl['h2'] = el
        elif st == 'Heading3' and 'h3' not in tpl: tpl['h3'] = el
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
if 'h2' not in tpl:
    tpl['h2'] = copy.deepcopy(tpl['h3'])
    tpl['h2'].find(f'{W}pPr/{W}pStyle').set(W + 'val', 'Heading2')
tpl = {k: copy.deepcopy(v) for k, v in tpl.items()}
for el in list(body.iterchildren()):
    if el.tag != W + 'sectPr':
        body.remove(el)
sect = body.find(W + 'sectPr')


def add(el):
    sect.addprevious(el)
    return el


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


def section_break(landscape):
    sp = copy.deepcopy(sect)
    pg = sp.find(W + 'pgSz')
    wv, hv = pg.get(W + 'w'), pg.get(W + 'h')
    if landscape:
        pg.set(W + 'w', hv); pg.set(W + 'h', wv); pg.set(W + 'orient', 'landscape')
        mar = sp.find(W + 'pgMar')
        for x in ('top', 'right', 'bottom', 'left'):
            mar.set(W + x, '1134')
    for r in sp.findall(W + 'headerReference') + sp.findall(W + 'footerReference'):
        sp.remove(r)
    p = copy.deepcopy(tpl['img'])
    for r in p.findall(W + 'r'):
        p.remove(r)
    p.find(W + 'pPr').append(sp)
    add(p)


def TABLE(kind, header, data):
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
            lines = v if isinstance(v, list) else str(v).split('\n')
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
    for kn in list(t.iter(W + 'keepNext')):
        kn.getparent().remove(kn)
    return add(t)


# ================================================================== xét thông điệp (dùng chung)
SHORT = {'K': 'Khách', 'V': 'View', 'C': 'Controller', 'M': 'Model', 'DB': 'CSDL'}


def analyse(L, E, actor):
    ev = [e for e in E if e[0] in 'mr']
    rows = []
    for i, e in enumerate(ev):
        if e[0] != 'm':
            continue
        num, rest = e[3].split(': ', 1)
        src, dst = e[1], e[2]
        if src == 'K':
            verdict, ch = 'Không – thao tác của người dùng', '—'
        elif dst == 'V':
            verdict, ch = 'Không – hiển thị của View (framework)', '—'
        elif dst == 'DB':
            verdict, ch = 'Không – câu lệnh tới CSDL do Entity Framework Core thực hiện (framework)', '—'
        elif dst == 'M':
            verdict, ch = 'Unit', 'chỉ câu lệnh tới CSDL'
        else:
            kids = []
            for x in ev[i + 1:]:
                if x[0] == 'm' and x[1] == 'K':
                    break
                if x[0] == 'm' and x[1] == dst and x[2] == 'M':
                    kids.append(x[3].split(':')[0]); break
            verdict, ch = 'Không – còn gọi hàm của Model', ', '.join(kids) or '—'
        who = {'K': 'Khách' if 'Khách' in actor else actor}
        rows.append((num, f'{who.get(src, SHORT[src])} → {who.get(dst, SHORT[dst])}', rest, ch, verdict))
    return rows


# ================================================================== nội dung
fig, tab = 39, 152
UCS = sorted(GA.CH3)
act_pages, seq_pages, ex_rows = [], [], []

P('h2', '4.9. Thiết kế chi tiết xử lý')
P('body', 'Thiết kế chi tiết xử lý mô tả cách hệ thống thực hiện từng SUC ở mức hàm. Từ sơ đồ giao tiếp và bảng thông điệp của '
          'phân tích động (chương 3), các lớp ở 4.7 và lược đồ cơ sở dữ liệu ở 4.8, mỗi SUC được vẽ thành sequence diagram; trên '
          'sequence diagram xác định các unit; mỗi unit được thiết kế đến mức lập trình và kiểm thử đơn vị được, rồi vẽ activity '
          'diagram cho luồng xử lý bên trong unit. Ký pháp theo UML 2.5.1.')
P('h3', '4.9.1. Quy trình và quy ước thiết kế')
P('body', 'Mỗi SUC được thiết kế qua bốn bước.')
P('body', 'Bước 1. Vẽ sequence diagram từ bảng thông điệp chương 3, mỗi tác nhân một hình. Đường sống theo kiến trúc MVC kết hợp ba '
          'tầng ở 4.2: tác nhân, View, Controller, Model (Service của SUC theo 4.7, Bảng 4.82) và CSDL. Thông điệp giữ đúng số và '
          'tên của chương 3: tác nhân gọi View, View gọi Controller, Controller gọi hàm cùng tên của Model (đánh số con, ví dụ 3.1.1); '
          'thông điệp lớp điều khiển gửi tới lớp thực thể ở chương 3 trở thành câu lệnh Model gửi tới CSDL (SELECT, INSERT, UPDATE, '
          'DELETE), giữ nguyên số; Model trả kết quả, Controller gọi thao tác hiển thị của View. Ngoại lệ của đặc tả SUC đặt trong khung '
          'break, rẽ nhánh trong khung alt, luồng tùy chọn trong khung opt; điều kiện của khung lấy theo chương 3.')
P('body', 'Bước 2. Xác định unit. Unit là hàm nhỏ nhất do nhóm viết, tức là hàm không gọi tới hàm nào khác của hệ thống; hàm có sẵn '
          'của framework (ASP.NET Core MVC dựng View, Entity Framework Core thực hiện câu lệnh tới CSDL) không tính. Xét lần lượt mọi '
          'thông điệp trên sequence diagram: thao tác của tác nhân không phải hàm; action của Controller còn gọi hàm của Model nên '
          'không phải hàm nhỏ nhất; hàm của Model chỉ gửi câu lệnh tới CSDL nên là unit. Kiểm tra dữ liệu (kiemTra… ở chương 3) và '
          'việc đọc, ghi từng bảng là các bước bên trong unit. Một hàm được gọi ở nhiều thông điệp chỉ tính một unit.')
P('body', 'Bước 3. Thiết kế unit theo mẫu ở Bảng 4.152. Thuật toán viết bằng giả mã, mỗi dòng là một hành động hoặc một nút quyết '
          'định của activity diagram, kèm số thông điệp chương 3 trong ngoặc để truy vết.')
P('body', 'Bước 4. Vẽ activity diagram cho từng unit: khung act ghi chữ ký của unit; luồng chính đi thẳng từ nút bắt đầu tới nút kết '
          'thúc; mỗi nút quyết định xét một điều kiện, điều kiện canh gác ghi trong ngoặc vuông trên từng cạnh ra; các nhánh nhập lại '
          'ở nút hợp trước nút kết thúc. Điều kiện gồm nhiều ý ở chương 3 được gọi bằng một tên (ví dụ “nội dung không hợp lệ”), '
          'các trường hợp cụ thể ghi ở mục Ngoại lệ của bảng thiết kế.')
P('tcap', f'Bảng 4.{tab}. Mẫu thiết kế unit')
TABLE('spec', ('Mục', 'Nội dung'), [
    ('Tên, chữ ký', 'Lớp, tên hàm, tham số kèm kiểu, kiểu trả về (theo 4.7)'),
    ('Chức năng', 'Việc hệ thống làm ở bước tương ứng của đặc tả SUC'),
    ('Đầu vào', 'Tham số và kiểu'),
    ('Đầu ra', 'Giá trị trả về; mã lỗi khi đi vào nhánh ngoại lệ'),
    ('Tiền điều kiện', 'Theo đặc tả SUC'),
    ('Hậu điều kiện', 'Dữ liệu được ghi khi đi hết luồng chính'),
    ('Dữ liệu', 'Bảng đọc, thêm, cập nhật, xóa (theo 4.8)'),
    ('Thuật toán', 'Giả mã, mỗi dòng một hành động hoặc một nút quyết định của activity diagram'),
    ('Ngoại lệ', 'Mã lỗi của đặc tả SUC và cách xử lý'),
    ('Truy vết', 'Số thông điệp chương 3, bước của SUC, mã ngoại lệ'),
    ('Được gọi bởi', 'Action của Controller, số hình và số thông điệp'),
    ('Ca kiểm thử', 'Mỗi nhánh của activity diagram một ca: tình huống → kết quả mong đợi')])
tab += 1

for ui, uc in enumerate(UCS):
    no = ui + 2
    ten, seqs, units = uc_data(uc)
    P('h3', f'4.9.{no}. {uc} – {ten}')
    P('body', SUC[uc]['info'].get('Mục tiêu', ''))
    # ---- 4.9.x.1
    P('h4', f'4.9.{no}.1. Sequence diagram')
    seq_first = fig
    P('body', f'Sequence diagram của {uc} ' + (f'(Hình 4.{fig})' if len(seqs) == 1 else f'(Hình 4.{fig} – 4.{fig + len(seqs) - 1}, mỗi tác nhân một hình)') +
          ' được vẽ từ bảng thông điệp chương 3, theo quy ước ở 4.9.1.')
    for si, (actor, L, E) in enumerate(seqs):
        G = seqdraw.layout(L, E)
        path = os.path.join(OUT, f'Sequence {uc}{" - " + str(si + 1) if len(seqs) > 1 else ""}.png')
        size = seqdraw.to_png(G, path)
        seq_pages.append(seqdraw.to_drawio_page(G, f'{uc}{" – " + actor if actor else ""}', f'{uc}s{si}'))
        IMG(path, size, 16, 23)
        P('cap', f'Hình 4.{fig}. Sequence diagram {uc}' + (f' – {actor}' if actor else ''))
        fig += 1
    # ---- 4.9.x.2
    P('h4', f'4.9.{no}.2. Xác định unit')
    if len(seqs) == 1:
        P('body', f'Xét lần lượt mọi thông điệp trên sequence diagram của {uc} theo Bước 2 ở 4.9.1, kết quả ở Bảng 4.{tab}.')
    else:
        P('body', f'Xét lần lượt mọi thông điệp trên các sequence diagram của {uc} theo Bước 2 ở 4.9.1, mỗi hình một bảng '
                  f'(Bảng 4.{tab} – 4.{tab + len(seqs) - 1}).')
    for si, (actor, L, E) in enumerate(seqs):
        rows = analyse(L, E, actor or L[0][1])
        P('tcap', f'Bảng 4.{tab}. Xét các thông điệp trên Hình 4.{seq_first + si} ({uc}' + (f' – {actor})' if actor else ')'))
        TABLE('tbl5', ('Số', 'Gửi → nhận', 'Thông điệp', 'Gửi tiếp', 'Là unit?'), rows)
        tab += 1
    first_act, first_tab = fig, tab + 1
    P('body', f'{uc} có {len(units)} unit (Bảng 4.{tab}), thiết kế ở 4.9.{no}.3 và vẽ activity diagram ở 4.9.{no}.4. '
              'Hàm được gọi ở nhiều thông điệp chỉ tính một unit.')
    P('tcap', f'Bảng 4.{tab}. Các unit của {uc}')
    TABLE('tbl4', ('Unit', 'Thông điệp', 'Được gọi bởi', 'Thiết kế'),
          [(u['key'], ', '.join(u['nums']) or u['caller'].split('–')[-1].replace('thông điệp', '').strip(), u['caller'].split(' – ')[0],
            f'Bảng 4.{first_tab + i}, Hình 4.{first_act + i}') for i, u in enumerate(units)])
    tab += 1
    # ---- 4.9.x.3
    P('h4', f'4.9.{no}.3. Thiết kế unit')
    P('body', f'Các unit của {uc} được thiết kế theo mẫu ở Bảng 4.152 (Bảng 4.{tab}' + (f' – 4.{tab + len(units) - 1}).' if len(units) > 1 else ').'))
    for i, u in enumerate(units):
        f = u['fields']
        ca = f.get('ca') or ca_kiem_thu(u['algo'])
        fignum = seq_first + u.get('fig', 0)
        goi = f'{u["caller"].split(" – ")[0]} – Hình 4.{fignum} ({", ".join(u["nums"])})' if u['nums'] else f'{u["caller"].split(" – ")[0]} – Hình 4.{fignum} ({u["caller"].split("thông điệp")[-1].strip()})'
        data = [('Tên, chữ ký', f['sig']), ('Chức năng', f['chuc_nang']), ('Đầu vào', f['dau_vao']), ('Đầu ra', f['dau_ra']),
                ('Tiền điều kiện', f['tien']), ('Hậu điều kiện', f['hau']), ('Dữ liệu', f['du_lieu']),
                ('Thuật toán', to_text(u['algo'])), ('Ngoại lệ', f['ngoai_le']), ('Truy vết', f['truy_vet']),
                ('Được gọi bởi', goi), ('Ca kiểm thử', ca)]
        P('tcap', f'Bảng 4.{tab}. Thiết kế unit {u["key"]}')
        TABLE('spec', ('Mục', 'Nội dung'), data)
        tab += 1
        for line in f['ngoai_le'].split('\n'):
            m = re.match(r'(UC\d\d-E\d+) – (.*?):', line)
            if m:
                ex_rows.append((m.group(1), m.group(2), u['key']))
    # ---- 4.9.x.4
    P('h4', f'4.9.{no}.4. Activity diagram của unit')
    P('body', f'Mỗi unit ở 4.9.{no}.3 được vẽ một activity diagram (Hình 4.{fig}' + (f' – 4.{fig + len(units) - 1}).' if len(units) > 1 else ').'))
    for i, u in enumerate(units):
        g = build_act(u['sig'], u['algo'])
        path = os.path.join(OUT, f'Activity - {uc} - {u["key"]}.png')
        size = to_png(g, path)
        act_pages.append(to_drawio_page(g, u['sig'], f'{uc}a{i}'))
        IMG(path, size)
        P('cap', f'Hình 4.{fig}. Activity diagram {u["key"]}')
        fig += 1
    print(uc, len(seqs), 'sequence,', len(units), 'unit')

P('h3', f'4.9.{len(UCS) + 2}. Tổng hợp mã lỗi')
P('body', f'Bảng 4.{tab} tổng hợp mã lỗi của các đặc tả SUC và unit trả về mã lỗi đó.')
P('tcap', f'Bảng 4.{tab}. Mã lỗi và unit xử lý')
agg = {}
for code, ten, unit in ex_rows:
    agg.setdefault((code, ten), []).append(unit)
TABLE('tbl4', ('Mã lỗi', 'Nội dung', 'Unit trả về', 'Ghi chú'),
      [(c, t, ', '.join(dict.fromkeys(us)), '') for (c, t), us in agg.items()])
d.save(DST)
open(os.path.join(OUT, 'Sequence 4.9.drawio'), 'w', encoding='utf-8').write('<mxfile host="app.diagrams.net">' + ''.join(seq_pages) + '</mxfile>')
open(os.path.join(OUT, 'Activity 4.9.drawio'), 'w', encoding='utf-8').write(drawio_file(act_pages))
print('hình', fig - 39, 'bảng', tab - 151)
