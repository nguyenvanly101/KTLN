"""Sinh lại 4.9.x.3 (cây gọi hàm, danh sách unit), 4.9.x.4 (trình tự gọi unit), 4.9.x.5 (đặc tả unit) từ cùng mô tả của hình,
rồi đánh số lại mọi bảng của 4.9.   python build_tables.py <docx vào> <docx ra>"""
import copy, glob, json, re, sys
import docx
from docx.table import Table
from docx.text.paragraph import Paragraph
import dsl, flow, dsl_norm, seq_mvc
from enrich import enrich, FIELDS, TEMPLATE

SRC, DST = sys.argv[1], sys.argv[2]
W = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
SPECS = json.load(open('specs_new.json', encoding='utf-8'))
MAN = json.load(open('manifest.json', encoding='utf-8'))

CODES = {
    'C03': 'không tìm thấy nội dung', 'C04': 'nhà cung cấp hiện không được thực hiện thao tác này',
    'C05': 'nội dung vừa được người khác xử lý hoặc thay đổi', 'C07': 'thao tác quá nhanh, vui lòng thử lại sau',
    'UC17-E1': 'dịch vụ không còn công bố hoặc cơ sở không nhận yêu cầu',
    'UC17-E2': 'thông tin không hợp lệ hoặc thời gian sử dụng đã qua', 'UC17-E3': 'đề xuất đã thay đổi',
    'UC17-E4': 'đã tới ngày sử dụng', 'UC17-E5': 'kế hoạch không phải của khách',
}
txt = open('new49.txt', encoding='utf-8').read()
for m in re.finditer(r'(UC\d\d-E\d+): ([^|/,]+)', txt):
    CODES.setdefault(m.group(1), m.group(2).strip().rstrip('.'))


def low(s):
    if re.match(r'^[a-zA-Z]\w* =', s):
        return s
    return s[:1].lower() + s[1:]


# ------------------------------------------------------------------ dữ liệu theo UC
class Fn:
    def __init__(self, name, fig, call=None):
        self.name, self.fig, self.rows = name, fig, []
        self.call = call or name


def flow_figs():
    """danh sách (uc, fig dict, số hình lưu đồ) theo thứ tự"""
    flows = [m for m in MAN if m['kind'] == 'flow']
    out = []
    i = 0
    ch3 = json.load(open('ch3.json', encoding='utf-8'))
    for path in sorted(glob.glob('dsl/UC*.txt')):
        # cùng cách xử lý như gen.py để bảng khớp đúng hình: chuẩn hóa, gán số và unit qua sequence
        figs = [dsl_norm.normalize(f) for f in dsl.parse(path)]
        k3 = 0
        for f in figs:
            if '@flow' in f['caption']:
                continue
            rows = ch3.get(f['uc'], [])
            seq_mvc.build(f, rows[k3] if k3 < len(rows) else [])
            k3 += 1
        for f in figs:
            out.append((f['uc'], f, flows[i]['num']))
            i += 1
    return out


def build_functions(uc, fig, fignum):
    flow.N._id = 0
    elems = flow.Conv(fig).run()
    svc = fig['service'] + 'Service'
    fns = []

    def is_actor(e):
        return (isinstance(e, flow.N) and e.kind == 'io' and
                (e.text.startswith(fig['actor'] + ':') or bool(re.match(r'^[\w.]+: ' + re.escape(fig['actor']) + ' – ', e.text))))

    def rows_of(elems, rows, depth):
        """thêm các dòng của elems vào rows (mỗi dòng: [độ sâu, bước, unit, không thỏa thì])"""
        last_call = False
        for e in elems:
            if isinstance(e, flow.N):
                if e.kind == 'loopend':
                    depth -= 1
                    last_call = False
                    continue
                unit = getattr(e, 'unit', None)
                if not unit and e.kind == 'call':
                    m = re.search(r'(\w+)\.(\w+)\(', e.text)
                    unit = f'{m.group(1)}.{m.group(2)}' if m else None
                if unit:
                    rows.append([depth, e.text, unit.split('.')[1], '', unit])
                    last_call = True
                elif e.kind == 'loopstart':
                    rows.append([depth, 'Lặp: ' + low(e.text), '—', '', None])
                    depth += 1
                    last_call = False
                else:
                    rows.append([depth, e.text, '—', '', None])
                    last_call = False
            elif isinstance(e, flow.Check):
                io = [n for n in e.chain if n.kind == 'io'][-1]
                code = getattr(io, 'code', '') or ''
                how = f'{code}: {CODES.get(code, "")}' if code else io.text
                if any(n.text == 'Hủy giao dịch' for n in e.chain):
                    how = 'hủy giao dịch, ' + how
                if e.back:
                    how += ', quay lại bước nhập'
                cond = e.cond.rstrip('?')
                if last_call and rows:
                    rows[-1][3] = (rows[-1][3] + '; ' if rows[-1][3] else '') + f'{cond} → {how}'
                else:
                    rows.append([depth, f'Kiểm tra: {low(cond)}?', '—', f'{cond} → {how}', None])
                last_call = False
            elif isinstance(e, flow.Choice):
                rows.append([depth, 'Nếu ' + low(e.cond.rstrip('?')) + ':', '—', '', None])
                rows_of(e.yes, rows, depth + 1)
                if e.no:
                    rows.append([depth, 'Ngược lại:', '—', '', None])
                    rows_of(e.no, rows, depth + 1)
                last_call = False
            elif isinstance(e, flow.Switch):
                var = e.cond.rstrip('?')
                for val, el in e.branches:
                    rows.append([depth, f'Nếu {var} = {val}:', '—', '', None])
                    rows_of(el, rows, depth + 1)
                last_call = False

    def top(elems):
        cur = None
        for e in elems:
            if is_actor(e):
                cur = None
                continue
            if isinstance(e, flow.N) and e.kind == 'proc' and ' → ' in e.text:
                cur = Fn(e.text.split(' → ')[1].split('(')[0].split('.')[-1], fignum, e.text.split(' → ')[1])
                fns.append(cur)
                continue
            if isinstance(e, flow.N) and e.kind == 'proc' and e.text.startswith(svc + '.'):
                cur = Fn(e.text.split('(')[0].split('.')[-1], fignum, e.text.split(':')[0] if '):' in e.text else e.text)
                fns.append(cur)
                cur.rows.append([0, e.text.split(': ', 1)[1] if ': ' in e.text else e.text, '—', '', None])
                continue
            if isinstance(e, flow.Choice) and e.yes and is_actor(e.yes[0]):
                top(e.yes)
                cur = None
                continue
            if cur is None:
                continue
            rows_of([e], cur.rows, 0) if not (isinstance(e, flow.N) and e.kind == 'loopstart') else None
            if isinstance(e, flow.N) and e.kind == 'loopstart':
                pending.append(e)
        return fns

    # vòng lặp nằm phẳng trong danh sách: xử lý bằng cách gom loopstart..loopend
    pending = []
    def top2(elems):
        cur = None
        i = 0
        while i < len(elems):
            e = elems[i]
            if is_actor(e):
                cur = None
            elif isinstance(e, flow.N) and e.kind == 'proc' and ' → ' in e.text:
                call = re.sub(r'^[\w.]+:\s*', '', e.text.split(' → ')[1]).replace('Model.', svc + '.', 1)
                cur = Fn(call.split('(')[0].split('.')[-1], fignum, call)
                cur.call = e.text.split(' → ')[1]
                fns.append(cur)
            elif isinstance(e, flow.N) and e.kind == 'proc' and e.text.startswith(svc + '.'):
                cur = Fn(e.text.split('(')[0].split('.')[-1], fignum, e.text.split(':')[0] if '):' in e.text else e.text)
                cur.call = e.text.split(':')[0]
                fns.append(cur)
                cur.rows.append([0, e.text.split(': ', 1)[1] if ': ' in e.text else e.text, '—', '', None])
            elif isinstance(e, flow.Choice) and e.yes and is_actor(e.yes[0]):
                top2(e.yes)
                cur = None
            elif cur is not None:
                j = i
                if isinstance(e, flow.N) and e.kind == 'loopstart':
                    while not (isinstance(elems[j], flow.N) and elems[j].kind == 'loopend'):
                        j += 1
                # gom một đoạn liền nhau tới hết hàm để Check bám đúng dòng trước
                k = j + 1
                while k < len(elems) and not is_actor(elems[k]) and not (isinstance(elems[k], flow.N) and elems[k].kind == 'proc' and ' → ' in elems[k].text)                         and not (isinstance(elems[k], flow.Choice) and elems[k].yes and is_actor(elems[k].yes[0])):
                    k += 1
                rows_of(elems[i:k], cur.rows, 0)
                i = k
                continue
            i += 1

    top2(elems)
    for f in fns:
        renumber(f.rows)
    return fns


def renumber(rows):
    """r[0] là độ sâu; đổi thành số bước phân cấp 1, 2, 2.1…"""
    stack = []
    for r in rows:
        depth = r[0]
        while len(stack) > depth + 1:
            stack.pop()
        while len(stack) < depth + 1:
            stack.append(0)
        stack[depth] += 1
        r[0] = '.'.join(str(x) for x in stack[:depth + 1])


def collect():
    data = {}
    for uc, fig, num in flow_figs():
        d = data.setdefault(uc, dict(fns=[], service=fig['service'], figs=[]))
        d['fns'].extend(build_functions(uc, fig, num))
    return data


DATA = collect()

# unit -> danh sách hàm điều phối (theo UC), nơi đặc tả
first_uc = {}
units_by_uc = {}
for uc in sorted(DATA):
    d = DATA[uc]
    order = []
    callers = {}
    for f in d['fns']:
        for r in f.rows:
            if r[2] != '—' and r[4]:
                full = r[4]
                if full not in callers:
                    order.append(full)
                    callers[full] = []
                if f.name not in callers[full]:
                    callers[full].append(f.name)
                first_uc.setdefault(full, uc)
    units_by_uc[uc] = (order, callers)

# "Được gọi bởi"
called = {}
for m in MAN:
    if m['kind'] == 'seq':
        for req, cls, fn, n in m['calls']:
            called.setdefault(f'{cls}.{fn}', []).append(f'{m["uc"]} {req} – Hình 4.{m["num"]} ({n})')
job = [x for x in MAN if 'tác vụ định kỳ' in x['caption']][0]
for u in ('YeuCauDatDichVu.timChuaChotQuaHan', 'YeuCauDatDichVu.capNhatTrangThai', 'ThongBao.taoThongBao'):
    called.setdefault(u, []).append(f'UC17 tuKetThucQuaHan – Hình 4.{job["num"]}')

UNIT_CODES = {}
for uc in DATA:
    for f in DATA[uc]['fns']:
        for r in f.rows:
            if r[2] != '—' and r[4]:
                u = r[4]
                for c in re.findall(r'(UC\d\d-E\d+|C0\d)', r[3]):
                    if c not in UNIT_CODES.setdefault(u, []):
                        UNIT_CODES[u].append(c)
missing = [u for u in first_uc if u not in SPECS]
if missing:
    print('THIẾU ĐẶC TẢ:', missing)


def key(s):
    return re.sub(r'[^\w]', '_', s)


# ------------------------------------------------------------------ thao tác docx
d = docx.Document(SRC)
body = d.element.body
paras = d.paragraphs


def find_par(pred):
    return next(p for p in d.paragraphs if pred(p))


def caption_before(tbl_el):
    prev = tbl_el.getprevious()
    return prev


# mẫu
tpl_units = tpl_disp = tpl_spec = None
for el in body.iterchildren():
    if el.tag == W + 'tbl':
        cap = ''.join(x.text or '' for x in el.getprevious().iter(W + 't'))
        if 'Các unit của UC01' in cap and tpl_units is None:
            tpl_units = copy.deepcopy(el)
        if 'Trình tự gọi unit' in cap and tpl_disp is None:
            tpl_disp = copy.deepcopy(el)
        if 'Đặc tả unit' in cap and tpl_spec is None and 'Mẫu' not in cap:
            tpl_spec = copy.deepcopy(el)
p_body = copy.deepcopy(find_par(lambda p: p.text.startswith('Từ sequence diagram, 4 lời gọi'))._p)
p_cap = copy.deepcopy(find_par(lambda p: p.text.startswith('Bảng 4.153.'))._p)
p_empty = copy.deepcopy(find_par(lambda p: p.text.startswith('Bảng 4.153.'))._p.getnext().getnext())
if p_empty.tag != W + 'p':
    p_empty = None


def clear_runs(el):
    for r in list(el):
        if r.tag in (W + 'r', W + 'hyperlink'):
            el.remove(r)
    return el


def make_par(tpl, text):
    el = clear_runs(copy.deepcopy(tpl))
    p = Paragraph(el, d._body)
    p.add_run(text)
    return el


def set_cell(cell, text):
    ps = cell.paragraphs
    for p in ps[1:]:
        p._p.getparent().remove(p._p)
    p = ps[0]
    lines = text.split(chr(10))
    runs = p.runs
    if runs:
        runs[0].text = lines[0]
        for r in runs[1:]:
            r._r.getparent().remove(r._r)
    else:
        p.add_run(lines[0])
    anchor = p._p
    for ln in lines[1:]:
        el = copy.deepcopy(p._p)
        anchor.addnext(el)
        anchor = el
        q = Paragraph(el, cell._parent)
        q.runs[0].text = ln


def table_from(tpl, rows_spec):
    """rows_spec: list of ('hdr'|'grp'|'row', [texts]) – dùng các hàng mẫu tương ứng của tpl"""
    el = copy.deepcopy(tpl)
    t = Table(el, d._body)
    trs = list(el.findall(W + 'tr'))
    hdr = trs[0]
    grp = next((r for r in trs[1:] if r.find('.//' + W + 'gridSpan') is not None), None)
    row = next(r for r in trs[1:] if r.find('.//' + W + 'gridSpan') is None)
    protos = {'grp': copy.deepcopy(grp) if grp is not None else None, 'row': copy.deepcopy(row)}
    for r in trs[1:]:
        el.remove(r)
    for kind, texts in rows_spec:
        r = copy.deepcopy(protos[kind])
        el.append(r)
    t = Table(el, d._body)
    for i, (kind, texts) in enumerate(rows_spec, start=1):
        cells = t.rows[i].cells
        seen = []
        uniq = []
        for c in cells:
            if c._tc in seen:
                continue
            seen.append(c._tc)
            uniq.append(c)
        for c, tx in zip(uniq, texts):
            set_cell(c, tx)
    return el


def kv_table(pairs):
    """bảng hai cột: hàng tiêu đề của mẫu + mỗi cặp (nhãn, nội dung) một hàng"""
    el = copy.deepcopy(tpl_spec)
    trs = el.findall(W + 'tr')
    proto = copy.deepcopy(trs[1])
    for r in trs[1:]:
        el.remove(r)
    for _ in pairs:
        el.append(copy.deepcopy(proto))
    t = Table(el, d._body)
    for i, (lab, val) in enumerate(pairs, start=1):
        set_cell(t.rows[i].cells[0], lab)
        set_cell(t.rows[i].cells[1], val)
    return el


def spec_table(unit, callers):
    full = enrich(unit, SPECS[unit], UNIT_CODES.get(unit, []), BR.get(unit, []), callers)
    return kv_table([(f, full[f]) for f in FIELDS])


def h3_of(p):
    return p.style is not None and p.style.name == 'Heading 3'


# quy tắc nghiệp vụ -> unit
BR = {}
for el in list(body.iterchildren()):
    if el.tag == W + 'tbl':
        cap = ''.join(x.text or '' for x in el.getprevious().iter(W + 't'))
        if 'Quy tắc nghiệp vụ và nơi thi hành' in cap:
            for r in Table(el, d._body).rows[1:]:
                br, where = r.cells[0].text.strip(), r.cells[-1].text
                for u in SPECS:
                    cls_, fn_ = u.split('.')
                    hit = re.search(r'' + re.escape(u) + r'', where)
                    if not hit and cls_.endswith('Service'):
                        ucs = {c.split(' ')[0] for c in called.get(u, [])}
                        hit = re.search(r'' + fn_ + r'', where) and any(f'({x})' in where or f'{x})' in where for x in ucs)
                    if hit:
                        BR.setdefault(u, []).append(br)
        if 'Mẫu đặc tả unit' in cap:
            new = kv_table([(f, TEMPLATE[f]) for f in FIELDS])
            t_old = Table(el, d._body)
            set_cell(Table(new, d._body).rows[0].cells[0], t_old.rows[0].cells[0].text)
            set_cell(Table(new, d._body).rows[0].cells[1], t_old.rows[0].cells[1].text)
            el.addprevious(new)
            el.getparent().remove(el)
            break_tpl = True

# xử lý từng UC
for uc in sorted(DATA):
    num = int(uc[2:])
    sec = num + 1
    h3 = find_par(lambda p: h3_of(p) and p.text.startswith(f'4.9.{sec}. {uc}'))
    hs = {}
    el = h3._p.getnext()
    while el is not None:
        if el.tag == W + 'p':
            p = Paragraph(el, d._body)
            if p.style is not None and p.style.name in ('Heading 2', 'Heading 3'):
                break
            for k in (3, 4, 5):
                if p.text.startswith(f'4.9.{sec}.{k}.'):
                    hs[k] = el
        el = el.getnext()
    stop = el
    h4, h5 = copy.deepcopy(hs[4]), copy.deepcopy(hs[5])
    # xóa mọi thứ sau tiêu đề .3 tới hết UC
    el = hs[3].getnext()
    while el is not None and el is not stop:
        nxt = el.getnext()
        el.getparent().remove(el)
        el = nxt
    d_uc = DATA[uc]
    S = d_uc['service']
    fns = [f for f in d_uc['fns']]
    names = []
    for f in fns:
        if f.name not in names:
            names.append(f.name)
    order, callers = units_by_uc[uc]
    here = [u for u in order if first_uc[u] == uc]
    prev = [u for u in order if first_uc[u] != uc]
    out = []
    t3 = (f'Từ sequence diagram, mỗi lời gọi từ View sang {S}Controller là một action, mỗi lời gọi từ Controller sang Model '
          f'là một hàm của {S}Service; {uc} có {len(names)} hàm như vậy ({", ".join(names)}). Các hàm này gọi tiếp xuống lớp thực thể '
          'nên là hàm điều phối; những thông điệp tự gọi trên Model (hàm kiểm tra của Service và hàm của lớp thực thể) là các unit. '
          'Thông điệp lặp lại ở nhiều chỗ chỉ tính một hàm.')
    if uc == 'UC17':
        t3 += (f' Hàm tuKetThucQuaHan không có trên sequence diagram: đây là tác vụ định kỳ của BR17-3, chạy nền (4.2, 4.6 M6), '
               f'lưu đồ ở Hình 4.{job["num"]}.')
    out.append(make_par(p_body, t3))
    t3b = f'Kết quả là {len(order)} unit (Bảng 4.§units_{uc})'
    t3b += (f', trong đó {len(prev)} unit đã được đặc tả ở SUC trước nên chỉ dẫn lại số bảng.' if prev else '.')
    out.append(make_par(p_body, t3b))
    out.append(make_par(p_cap, f'Bảng 4.§units_{uc}. Các unit của {uc}'))
    rows = []
    for u in order:
        where = 'tại mục này' if first_uc[u] == uc else f'Bảng 4.§spec_{key(u)} ({first_uc[u]})'
        rows.append(('row', [u, ', '.join(callers[u]), where]))
    out.append(table_from(tpl_units, rows))
    if p_empty is not None:
        out.append(copy.deepcopy(p_empty))
    out.append(h4)
    t4 = (f'Mỗi action của {S}Controller nhận dữ liệu từ View, kiểm tra kiểu và định dạng dữ liệu nhập rồi gọi hàm cùng tên '
          f'của {S}Service; danh tính người dùng lấy từ phiên đăng nhập, không lấy từ dữ liệu gửi lên. Trình tự gọi unit của từng hàm '
          f'Service chép từ lưu đồ logic, ở Bảng 4.§disp_{uc}: mỗi dòng là một khối của lưu đồ, cột cuối ghi điều kiện của hình thoi '
          'đi sau khối đó và cách xử lý khi điều kiện xảy ra; các dòng “Nếu …” là nhánh của hình thoi rẽ nhánh, bước con đánh số theo bước cha.')
    out.append(make_par(p_body, t4))
    out.append(make_par(p_cap, f'Bảng 4.§disp_{uc}. Trình tự gọi unit của các hàm {S}Service'))
    rows = []
    for f in fns:
        rows.append(('grp', [f'{f.call} (Hình 4.{f.fig})']))
        for r in f.rows:
            rows.append(('row', [r[0], r[1], r[2], r[3]]))
    out.append(table_from(tpl_disp, rows))
    if p_empty is not None:
        out.append(copy.deepcopy(p_empty))
    out.append(h5)
    if here:
        rng = f'Bảng 4.§spec_{key(here[0])}' + (f' – 4.§spec_{key(here[-1])}' if len(here) > 1 else '')
        out.append(make_par(p_body, f'{len(here)} unit lần đầu xuất hiện ở {uc} được đặc tả theo mẫu ở Bảng 4.152 ({rng}).'))
        for u in here:
            out.append(make_par(p_cap, f'Bảng 4.§spec_{key(u)}. Đặc tả unit {u}'))
            out.append(spec_table(u, called.get(u, [])))
            if p_empty is not None:
                out.append(copy.deepcopy(p_empty))
    else:
        out.append(make_par(p_body, f'Mọi unit của {uc} đã được đặc tả ở SUC trước; cột Đặc tả của Bảng 4.§units_{uc} chỉ ra số bảng của từng unit.'))
    anchor = hs[3]
    for e in out:
        anchor.addnext(e)
        anchor = e

# ------------------------------------------------------------------ đánh số lại bảng trong 4.9
start = find_par(lambda p: p.text.startswith('Bảng 4.152.'))
mp = {}
n = 152
el = start._p
caps = []
while el is not None:
    if el.tag == W + 'p':
        t = ''.join(x.text or '' for x in el.iter(W + 't'))
        m = re.match(r'Bảng 4\.(\d+|§\w+)\. ', t)
        if m:
            mp[m.group(1)] = str(n)
            n += 1
    el = el.getnext()


def repl(text):
    def f(m):
        k = m.group(1)
        if k in mp:
            return '4.' + mp[k]
        return m.group(0)
    return re.sub(r'4\.(§\w+|\d{3})(?!\d)', f, text)


def fix_par(p):
    t = p.text
    if '4.' not in t:
        return
    nt = repl(t)
    if nt != t:
        runs = p.runs
        runs[0].text = nt
        for r in runs[1:]:
            r._r.getparent().remove(r._r)


el = start._p
while el is not None:
    if el.tag == W + 'p':
        fix_par(Paragraph(el, d._body))
    elif el.tag == W + 'tbl':
        for r in Table(el, d._body).rows:
            for c in r.cells:
                for p in c.paragraphs:
                    fix_par(p)
    el = el.getnext()
left = [p.text[:60] for p in d.paragraphs if '§' in p.text]
print('còn placeholder:', left[:5])
print('số bảng 4.9:', n - 152)
d.save(DST)
