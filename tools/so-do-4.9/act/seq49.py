"""Dựng flow activity và các mục đặc tả của từng unit 4.9 từ sequence diagram (chương 3 + 4.7 + 4.8).
Unit = thông điệp Controller → Service (x.1.1). Bên trong unit: lời gọi Service → Service (kiểm tra),
Service → Model (hàm lớp thực thể 4.7), Model → CSDL (bảng 4.8), khung alt/opt/break/loop."""
import os, re, json, unicodedata
import gen_all as G, seq_full as Q
from flowdsl import A, Err, If, Loop, Opt, Ret

HERE = os.path.dirname(os.path.abspath(__file__))
ENT = json.load(open(os.path.join(HERE, 'ent47_full.json'), encoding='utf-8'))
GUARD = json.load(open(os.path.join(HERE, 'guard49.json'), encoding='utf-8')) if os.path.exists(os.path.join(HERE, 'guard49.json')) else {}
MISS = set()          # điều kiện chưa có dạng mã


def khong_dau(s):
    s = s.replace('đ', 'd').replace('Đ', 'D')
    return ''.join(c for c in unicodedata.normalize('NFD', s) if unicodedata.category(c) != 'Mn')


STOP = {'đang', 'gần', 'đã', 'vừa', 'của', 'theo', 'mới', 'được', 'cần', 'còn', '(đúng/sai)'}


def camel(words):
    w = [khong_dau(x) for x in words if x]
    return (w[0].lower() + ''.join(x[:1].upper() + x[1:] for x in w[1:])) if w else ''


def ten_bien(label):
    """Tên biến từ nhãn trả về Model → Service."""
    t = label.strip().lower()
    if t.startswith('kết quả kiểm tra') or t in ('đã cập nhật', 'đã xóa') or t.startswith('số bản ghi'):
        return None
    ws = t.replace(',', ' ').split()
    ds = False
    if ws[:2] == ['danh', 'sách']:
        ds, ws = True, ws[2:]
    elif ws[:1] == ['các']:
        ds, ws = True, ws[1:]
    elif ws[:2] == ['thông', 'tin'] and len(ws) > 2:
        ws = ws[2:]
    out = []
    for x in ws:
        if x in STOP:
            break
        out.append(x)
    v = camel(out[:4])
    return ('ds' + v[:1].upper() + v[1:]) if ds else v


def bien_kiem_tra(meth):
    v = meth[7:] if meth.startswith('kiemTra') else meth
    return v[:1].lower() + v[1:]


XAU = {'daLuu', 'trung', 'trungGio', 'daMoi', 'biChan', 'laNhom', 'quanHe', 'daDanhGia', 'dangCho'}  # true = vi phạm
HOP_LE = re.compile(r'không hợp lệ|thiếu|sai|vượt|quá')
PHU_DINH = re.compile(r'không|ngoài|hết|chưa|chưa đủ')


def chu_so_huu(meth, table):
    if table and table in ENT and meth in ENT[table]:
        return table
    for c, ms in ENT.items():
        if meth in ms:
            return c
    return table


def goi_model(meth, args, table):
    c = chu_so_huu(meth, table) or table or 'Model'
    st = ENT.get(c, {}).get(meth, {}).get('static', True)
    obj = c if st else c[:1].lower() + c[1:]
    return f'{obj}.{meth}({args})', c


def tach(msg):
    m = re.match(r'([\w.]+): (\w+)\((.*)\)$', msg)
    return m.group(1), m.group(2), m.group(3)


class Span:
    def __init__(s, uc, E, i):
        s.uc, s.E, s.i = uc, E, i
        s.errs, s.tables, s.steps, s.vars = [], [], [], []
        s.pending = []               # biến kiểm tra chưa có break dùng tới
        s.last_var = None
        s.ret = ''

    def guard(s, kind, text, after_check=None):
        key = f'{s.uc}|{text}'
        if key in GUARD:
            return GUARD[key]
        if text in GUARD:
            return GUARD[text]
        if kind == 'break' and text.startswith('thiếu ') and 'hopLe' not in s.pending:
            return camel(text.split()[1:]) + ' == ""'
        if kind == 'break' and s.pending:
            if 'hopLe' in s.pending and (HOP_LE.search(text) or s.pending == ['hopLe']):
                s.pending.remove('hopLe')
                return '!hopLe'
            vs = list(dict.fromkeys(v for v in s.pending if v != 'hopLe'))
            s.pending = [v for v in s.pending if v == 'hopLe']
            return ' or '.join(v if v in XAU else f'!{v}' for v in vs)
        if kind == 'break' and s.last_var:
            return f'{s.last_var} == null'
        MISS.add(key)
        return text

    def parse(s, j, depth=0):
        """Đọc sự kiện từ j tới khi gặp e/x của khung hiện tại hoặc trả về S → C ở mức ngoài."""
        items = []
        E = s.E
        while j < len(E):
            e = E[j]
            k = e[0]
            if k == 'm' and e[1] == 'S' and e[2] == 'S':
                no, meth, args = tach(e[3])
                if meth.startswith('kiemTra'):
                    v = 'hopLe'
                    items.append(A('S', f'{v} = {meth}({args})'))
                    s.pending.append(v)
                    s.steps.append(f'{meth}')
                else:
                    items.append(A('S', f'{meth}({args})'))
                    s.steps.append(meth)
                j += 1
            elif k == 'm' and e[1] == 'S' and e[2] == 'M':
                no, meth, args = tach(e[3])
                table, op, lab = None, None, ''
                jj = j + 1
                dbs = []
                while jj < len(E) and not (E[jj][0] == 'r' and E[jj][1] == 'M' and E[jj][2] == 'S'):
                    if E[jj][0] == 'm' and E[jj][1] == 'M' and E[jj][2] == 'DB':
                        dbs.append(E[jj][3].split(': ', 1)[1])
                    jj += 1
                if jj < len(E):
                    lab = E[jj][3]
                if dbs:
                    op, table = dbs[0].split()[0], dbs[0].split()[-1]
                call, owner = goi_model(meth, args, table)
                if lab.startswith('kết quả kiểm tra'):
                    v = bien_kiem_tra(meth)
                    s.pending.append(v)
                    items.append(A('M', f'{v} = {call}'))
                else:
                    v = ten_bien(lab) if op in (None, 'SELECT') or (op == 'INSERT' and owner != 'ThongBao') else None
                    if v in ('thongBao',):
                        v = None
                    items.append(A('M', f'{v} = {call}' if v else call))
                    if v:
                        s.last_var = v
                        if v not in s.vars:
                            s.vars.append(v)
                for d in dbs:
                    items.append(A('D', d))
                    s.tables.append((d.split()[0], d.split()[-1]))
                s.steps.append(f'{owner}.{meth}')
                j = jj + 1
            elif k == 'r' and e[1] == 'S' and e[2] == 'C':
                if depth == 0:
                    s.ret = e[3]
                    return items, j + 1, 'ret'
                j += 1
            elif k == 'f':
                kind, text = e[1], e[2]
                chk = None
                if kind == 'break':
                    body, j2, _ = s.parse(j + 1, depth + 1)
                    code = None
                    for x in E[j + 1:j2]:
                        if x[0] == 'r' and x[1] == 'S' and x[2] == 'C':
                            m = re.search(r'UC\d+-E\d+', x[3])
                            code = m.group(0) if m else x[3]
                    g = s.guard('break', text, chk)
                    s.errs.append((code, text))
                    if body:
                        items.append(If(g, body + [A('S', f'throw {code}')], []))
                    else:
                        items.append(Err(g, f'throw {code}'))
                    j = j2
                elif kind in ('opt', 'loop'):
                    body, j2, _ = s.parse(j + 1, depth + 1)
                    if body:
                        g = s.guard(kind, text)
                        items.append(Loop(g, body) if kind == 'loop' else Opt(g, body))
                    j = j2
                elif kind == 'alt':
                    branches = []
                    g = text
                    jj = j + 1
                    while True:
                        body, jj, how = s.parse(jj, depth + 1)
                        branches.append((g, body))
                        if how == 'else':
                            g = s.E[jj - 1][1]
                            continue
                        break
                    j = jj
                    if any(b for _, b in branches):
                        items.extend(s.alt(branches))
                else:
                    j += 1
            elif k == 'e':
                if depth == 0:
                    j += 1
                    continue
                return items, j + 1, 'else'
            elif k == 'x':
                if depth == 0:
                    j += 1
                    continue
                return items, j + 1, 'end'
            else:
                j += 1
        return items, j, 'eof'

    def alt(s, branches):
        # các nhánh cùng gọi một hàm (vd layChiTiet theo loại) → cùng một biến
        ms = [[x for x in b if isinstance(x, A) and x.lane == 'M'] for _, b in branches]
        if len(branches) > 1 and all(len(m) == 1 for m in ms):
            names = {re.search(r'\.(\w+)\(', m[0].text).group(1) for m in ms}
            if len(names) == 1:
                nm = names.pop()
                v = nm[3:4].lower() + nm[4:] if nm.startswith('lay') else 'ketQua'
                for m in ms:
                    if ' = ' in m[0].text:
                        ov, rhs = m[0].text.split(' = ', 1)
                        if ov in s.vars:
                            s.vars.remove(ov)
                    else:
                        rhs = m[0].text
                    m[0].text = f'{v} = {rhs}'
                if v not in s.vars:
                    s.vars.append(v)
                s.last_var = v
        # mỗi nhánh chỉ là một lần kiểm tra khác tên → cùng một biến
        ck = [[x for x in b if isinstance(x, A) and x.lane == 'M' and ' = ' in x.text and '.kiemTra' in x.text] for _, b in branches]
        if len(branches) > 1 and all(len(c) == 1 for c in ck) and len({c[0].text.split(' = ')[0] for c in ck}) > 1:
            for c in ck:
                ov, rhs = c[0].text.split(' = ', 1)
                c[0].text = f'duocPhep = {rhs}'
                s.pending = [v for v in s.pending if v != ov]
            s.pending.append('duocPhep')
        gs = [s.guard('alt', g) for g, _ in branches]
        if len(branches) == 1:
            return [Opt(gs[0], branches[0][1])]
        if len(branches) == 2:
            return [If(gs[0], branches[0][1], branches[1][1])]
        # từ 3 nhánh: các điều kiện loại trừ nhau → dãy opt nối tiếp (dễ đọc, không lồng)
        return [Opt(g, b) for g, (_, b) in zip(gs, branches) if b]


def frame_guard_at(E, i):
    st = []
    for e in E[:i]:
        if e[0] == 'f':
            st.append(e[2])
        elif e[0] == 'e' and st:
            st[-1] = e[1]
        elif e[0] == 'x' and st:
            st.pop()
    return st[-1] if st else None


def units():
    """{(uc, so): dict} cho mọi thông điệp C → S."""
    out = {}
    for uc in sorted(G.CH3):
        for f in G.build_uc(uc)[0]:
            L, E = Q.seq_of(f, uc)
            nm = {k: v.lstrip(':') for k, v, _ in L}
            for i, e in enumerate(E):
                if e[0] == 'm' and e[1] == 'C' and e[2] == 'S':
                    no, meth, args = tach(e[3])
                    sp = Span(uc, E, i)
                    items, _, _ = sp.parse(i + 1)
                    out[(uc, no, meth)] = dict(uc=uc, so=no, lop=nm['S'], ham=meth, args=args, ctl=nm['C'], span=sp, items=items,
                                         guard=frame_guard_at(E, i))
    return out


def gom(x, extras):
    """Thông điệp chính + các thông điệp khác gọi cùng hàm; bỏ các thông điệp có thân giống hệt."""
    ds = [x]
    for y in extras or []:
        if y['guard'] and all(repr(y['items']) != repr(z['items']) for z in ds):
            ds.append(y)
    return ds


def flow_of(x, extras=None):
    ds = gom(x, extras)
    vs = []
    for y in ds:
        vs += [v for v in y['span'].vars if v not in vs]
    if len(ds) == 1:
        items = list(x['items'])
    else:
        sp = x['span']
        gs = [sp.guard('alt', y['guard'] or y['so']) for y in ds]
        if len(ds) == 2:
            items = [If(gs[0], list(ds[0]['items']), list(ds[1]['items']))]
        else:
            items = [Opt(g, list(y['items'])) for g, y in zip(gs, ds)]
    ret = 'return' + (' ' + ', '.join(vs[:4]) if vs else '')
    return items + [Ret(ret)]


OPS = {'SELECT': 'đọc', 'INSERT': 'thêm', 'UPDATE': 'cập nhật', 'DELETE': 'xóa'}


def chuc_nang(sps, tb, errs):
    p = []
    ck = [st for sp in sps for st in sp.steps if st.split('.')[-1].startswith('kiemTra')]
    if ck:
        p.append('kiểm tra ' + ', '.join(dict.fromkeys(ck)))
    if errs:
        p.append('không đạt thì báo ' + ', '.join(dict.fromkeys(c for c, _ in errs)))
    for nm, op in (('đọc', 'đọc'), ('thêm', 'thêm'), ('cập nhật', 'cập nhật'), ('xóa', 'xóa')):
        ts = [t for t, o in tb.items() if op in o]
        if ts:
            p.append(f'{nm} ' + ', '.join(ts))
    r = next((sp.ret for sp in sps if sp.ret), '')
    if r:
        p.append('trả về ' + r)
    return (p[0][:1].upper() + p[0][1:] + ('; ' + '; '.join(p[1:]) if p[1:] else '') + '.') if p else 'Trả kết quả cho Controller.'


def spec_of(x, extras=None):
    ds = gom(x, extras)
    sps = [y['span'] for y in ds]
    tb = {}
    for sp in sps:
        for op, t in sp.tables:
            tb.setdefault(t, [])
            if OPS[op] not in tb[t]:
                tb[t].append(OPS[op])
    errs = []
    for sp in sps:
        for c, t in sp.errs:
            if (c, t) not in errs:
                errs.append((c, t))
    steps = []
    for sp in sps:
        for st in sp.steps:
            if st not in steps:
                steps.append(st)
    ra = '; '.join([sp.ret for sp in sps if sp.ret] + [f'lỗi {c} khi {t}' for c, t in errs])
    return dict(
        du_lieu='; '.join(f'{t} ({", ".join(o)})' for t, o in tb.items()) or 'Không truy cập CSDL',
        ra=ra or 'Không có',
        gop=[y['so'] for y in extras or []],
        chuc_nang=chuc_nang(sps, tb, errs),
        con='; '.join(steps) or 'Không có',
        tai_nguyen='CSDL' if tb else 'Không có',
        lop_dung=', '.join(t for t in tb),
    )
