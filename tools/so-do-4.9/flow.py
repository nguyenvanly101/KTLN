"""Sinh lưu đồ logic (ISO 5807) từ cùng mô tả của sequence diagram.

Quy tắc vẽ:
- Hình thoi để trống, điều kiện ghi bên cạnh; hai nhánh ghi Đúng / Sai.
- Đúng một điểm Kết thúc: mọi nhánh lỗi dẫn về Kết thúc bằng đường nối (không vẽ thêm điểm kết thúc).
- Lỗi do dữ liệu nhập: quay lại bước nhập bằng đường nét đứt.
- Bắt đầu / xác nhận / hủy giao dịch vẽ thành khối xử lý.
"""
from canvas import Canvas, text_w, wrap

FS = 12
V = 18          # khoảng cách dọc giữa hai khối
DW, DH = 44, 30  # hình thoi
LINE_H = FS * 1.2


# ----------------------------------------------------------------- cây lưu đồ
class N:
    _id = 0

    def __init__(self, kind, text=''):
        N._id += 1
        self.id = N._id
        self.kind = kind
        self.text = text


class Check:
    def __init__(self, cond, chain, back_target=None):
        self.cond, self.chain, self.back = cond, chain, back_target


class Choice:
    def __init__(self, cond, yes, no):
        self.cond, self.yes, self.no = cond, yes, no


class Switch:
    """quyết định nhiều nhánh (ISO 5807): một hình thoi, mỗi lối ra ghi một giá trị"""
    def __init__(self, cond, branches):
        self.cond, self.branches = cond, branches


def has_err(items):
    return any(i.kind == 'err' for i in items)


def writes_ahead(items, start):
    """lượt hiện tại (từ start tới thao tác tác nhân kế tiếp) có ghi dữ liệu không"""
    def scan(its, top):
        for i, it in enumerate(its):
            if top and it.kind in ('actor', 'req') and i > 0:
                return None
            if it.kind == 'call' and it.mode in ('write', 'cwrite', 'lockread'):
                return True
            if it.kind == 'frame':
                if any(op['items'] and op['items'][0].kind == 'actor' for op in it.operands):
                    continue
                for op in it.operands:
                    if scan(op['items'], False):
                        return True
        return False
    return bool(scan(items[start:], True))


import re as _re


def cap(s):
    s = _re.sub(r'^0 dòng được ghi:\s*', '', s)   # lưu đồ ghi ý nghĩa logic, không ghi kết quả ghi dữ liệu
    if _re.match(r'^[a-zA-Z]\w* =', s):
        return s
    return s[:1].upper() + s[1:]


class Conv:
    def __init__(self, fig):
        self.fig = fig
        self.svc = fig['service']
        self.actor = fig['actor']

    def run(self):
        st = dict(tx=False, wrote=False, inp=None, last=None)
        body = self.conv(self.fig['items'], st)
        return body

    def conv(self, items, st):
        """Mỗi khối là đúng một thông điệp của sequence diagram (cùng số, cùng nhãn)."""
        out = []
        pre = lambda it: (f'{it.num}: ' if getattr(it, 'num', None) else '')
        for i, it in enumerate(items):
            k = it.kind
            if k == 'actor':
                n = N('io', f'{pre(it)}{self.actor} – {it.text}')
                st['inp'] = n.id
                out.append(n)
            elif k == 'req':
                svcpre = f'{it.svcnum}: ' if getattr(it, 'svcnum', None) else ''
                out.append(N('proc', f'{pre(it)}Controller.{it.text} → {svcpre}Model.{it.text}'))
            elif k in ('call', 'self'):
                # lưu đồ ghi hàm (unit) và ý nghĩa của nó trong luồng, không ghi câu lệnh CSDL
                lab = f'{it.cls}.{it.text}' if k == 'call' else it.text
                n = N('call', pre(it) + lab)
                n.unit = getattr(it, 'unit', None)
                out.append(n)
            elif k in ('ok', 'redirect', 'render', 'err'):
                n = N('io', f'{pre(it)}View.{it.text}')
                n.code = getattr(it, 'code', '')
                out.append(n)
            elif k in ('proc', 'tx'):
                out.append(N('proc', it.text))
            elif k == 'out':
                out.append(N('io', it.text))
            elif k == 'frame':
                out.extend(self.frame(it, items[i - 1] if i else None, st))
            st['last'] = it
        return out

    def frame(self, it, prev, st):
        ops = it.operands
        if it.ftype == 'loop':
            body = self.conv(ops[0]['items'], st)
            return [N('loopstart', cap(ops[0]['guard']))] + body + [N('loopend', 'Hết lặp')]
        err_ops = [o for o in ops if has_err(o['items'])]
        if it.ftype in ('alt', 'break') and err_ops and ops[0] is err_ops[0] and len(err_ops) == 1:
            eo = ops[0]
            back = None
            if prev is not None and prev.kind == 'self' and prev.text.startswith('kiemTra') and st['inp']:
                back = st['inp']
            chain = self.conv(eo['items'], dict(st))
            res = [Check(cap(eo['guard']) + '?', chain, back)]
            if len(ops) > 1:
                res += self.conv(ops[1]['items'], st)
            return res
        if it.ftype == 'opt':
            st2 = dict(st)
            body = self.conv(ops[0]['items'], st2)
            st['wrote'] = st['wrote'] or st2['wrote']
            st['tx'] = st2['tx'] if not st2['tx'] == st['tx'] and False else st['tx']
            return [Choice(cap(ops[0]['guard']) + '?', body, [])]
        # alt rẽ theo giá trị của cùng một biến, từ ba nhánh trở lên: một hình thoi nhiều lối ra
        ms = [_re.match(r'^(\w+) = (.+)$', o['guard']) for o in ops]
        if len(ops) >= 3 and all(ms) and len({m.group(1) for m in ms}) == 1:
            branches = []
            for o, m in zip(ops, ms):
                st2 = dict(st)
                branches.append((m.group(2), self.conv(o['items'], st2)))
                st['wrote'] = st['wrote'] or st2['wrote']
            return [Switch(ms[0].group(1) + '?', branches)]
        # alt nhiều nhánh thường
        def chain_ops(k):
            st2 = dict(st)
            if k == len(ops) - 1:
                r = self.conv(ops[k]['items'], st2)
                return r, st2
            yes_st = dict(st)
            yes = self.conv(ops[k]['items'], yes_st)
            no, no_st = chain_ops(k + 1)
            merged = dict(st)
            merged['wrote'] = yes_st['wrote'] or no_st['wrote']
            merged['tx'] = yes_st['tx'] and no_st['tx']
            return [Choice(cap(ops[k]['guard']) + '?', yes, no)], merged
        r, st_out = chain_ops(0)
        st.update(wrote=st_out['wrote'], tx=st_out['tx'])
        return r


# ----------------------------------------------------------------- dàn trang
def node_size(n):
    if n.kind in ('start', 'end'):
        return 110, 34, [n.text]
    maxw = 300
    lines = wrap(n.text, maxw, FS)
    tw = max(text_w(l, FS) for l in lines)
    if n.kind == 'io':
        w = max(150, tw / 0.76 + 16)
    elif n.kind == 'call':
        w = max(150, tw + 34)
    else:
        w = max(150, tw + 24)
    h = max(34, len(lines) * LINE_H + 16)
    return w, h, lines


class Block:
    """Khối dàn trang; tọa độ tương đối: tâm cột x = 0, đỉnh y = 0."""
    def __init__(self):
        self.wl = self.wr = 0
        self.h = 0
        self.items = []     # (kind, data) theo tọa độ tương đối
        self.stubs = []     # ('end'|'back', x, y, target)
        self.term = False


def lay_node(n):
    b = Block()
    w, h, lines = node_size(n)
    b.wl = b.wr = w / 2
    b.h = h
    b.items.append(('node', n, -w / 2, 0, w, h, lines))
    return b


def lay_seq(elems):
    b = Block()
    y = 0
    first = True
    for e in elems:
        c = lay(e)
        if not first:
            b.items.append(('line', [(0, y), (0, y + V)], 'block', False))
            y += V
        first = False
        for it in c.items:
            b.items.append(shift(it, 0, y))
        for s in c.stubs:
            b.stubs.append((s[0], s[1], s[2] + y, s[3]))
        b.wl = max(b.wl, c.wl)
        b.wr = max(b.wr, c.wr)
        y += c.h
    b.h = y
    return b


def shift(it, dx, dy):
    k = it[0]
    if k == 'node':
        return ('node', it[1], it[2] + dx, it[3] + dy, it[4], it[5], it[6])
    if k == 'line':
        return ('line', [(x + dx, y + dy) for x, y in it[1]], it[2], it[3])
    if k == 'diamond':
        return ('diamond', it[1] + dx, it[2] + dy)
    if k == 'text':
        return ('text', it[1] + dx, it[2] + dy, it[3], it[4], it[5], it[6])
    if k == 'dot':
        return ('dot', it[1] + dx, it[2] + dy)
    raise ValueError(k)


def cond_text(cond):
    lines = wrap(cond, 250, FS, 'i')
    w = max(text_w(l, FS, 'i') for l in lines) + 6
    return lines, w, len(lines) * LINE_H


def lay(e):
    if isinstance(e, N):
        return lay_node(e)
    if isinstance(e, list):
        return lay_seq(e)
    if isinstance(e, Check):
        return lay_check(e)
    if isinstance(e, Choice):
        return lay_choice(e)
    if isinstance(e, Switch):
        return lay_switch(e)
    raise ValueError(e)


def lay_check(c):
    b = Block()
    side = -1 if c.back else 1
    b.items.append(('diamond', 0, 0))
    ch = lay_seq(c.chain)
    cw = max(ch.wl, ch.wr)
    xc = side * (DW / 2 + 34 + cw)
    first_h = node_size(c.chain[0])[1]
    top = DH / 2 - first_h / 2
    for it in ch.items:
        b.items.append(shift(it, xc, top))
    fw = node_size(c.chain[0])[0]
    b.items.append(('line', [(side * DW / 2, DH / 2), (xc - side * fw / 2, DH / 2)], 'block', False))
    b.items.append(('text', side * DW / 2 + (4 if side > 0 else -40), DH / 2 - LINE_H - 2, 36, LINE_H, 'Đúng', 'left' if side > 0 else 'right'))
    # điều kiện ghi phía đối diện nhánh lỗi
    lines, tw, th = cond_text(c.cond)
    if side > 0:
        b.items.append(('text', -DW / 2 - 6 - tw, DH / 2 - th / 2, tw, th, '\n'.join(lines), 'right'))
    else:
        b.items.append(('text', DW / 2 + 6, DH / 2 - th / 2 - 0, tw, th, '\n'.join(lines), 'left'))
    last = c.chain[-1]
    lw, lh, _ = node_size(last)
    ly = top + ch.h - lh / 2
    if c.back:
        b.stubs.append(('back', xc - lw / 2 + 8, ly, c.back))
    else:
        b.stubs.append(('end', xc + lw / 2 - 8, ly, None))
    bottom = max(DH, top + ch.h) + 10
    b.items.append(('line', [(0, DH), (0, bottom)], None, False))
    b.items.append(('text', 4, DH + 1, 30, LINE_H, 'Sai', 'left'))
    b.h = bottom
    if side > 0:
        b.wr = xc + cw
        b.wl = DW / 2 + 6 + tw
    else:
        b.wl = -xc + cw
        b.wr = DW / 2 + 6 + tw
    return b


def lay_choice(c):
    b = Block()
    b.items.append(('diamond', 0, 0))
    lines, tw, th = cond_text(c.cond)
    b.items.append(('text', -DW / 2 - 6 - tw, DH / 2 - th / 2, tw, th, '\n'.join(lines), 'right'))
    ny, nn = count(c.yes), count(c.no)
    if nn > ny:
        down, side, dl, sl = c.no, c.yes, 'Sai', 'Đúng'
    else:
        down, side, dl, sl = c.yes, c.no, 'Đúng', 'Sai'
    A = lay_seq(down) if down else None
    ytop = DH + 22
    b.items.append(('line', [(0, DH), (0, ytop)], 'block', False))
    b.items.append(('text', 4, DH + 1, 36, LINE_H, dl, 'left'))
    ah = A.h if A else 0
    if A:
        for it in A.items:
            b.items.append(shift(it, 0, ytop))
        for s in A.stubs:
            b.stubs.append((s[0], s[1], s[2] + ytop, s[3]))
    awr = A.wr if A else 0
    awl = A.wl if A else 0
    if side:
        B = lay_seq(side)
        yb = ytop + ah + 22
        xb = max(awr, DW / 2) + 40 + B.wl
        b.items.append(('line', [(DW / 2, DH / 2), (xb, DH / 2), (xb, yb)], 'block', False))
        for it in B.items:
            b.items.append(shift(it, xb, yb))
        for s in B.stubs:
            b.stubs.append((s[0], s[1] + xb, s[2] + yb, s[3]))
        merge = yb + B.h + 16
        b.items.append(('line', [(xb, yb + B.h), (xb, merge), (0, merge)], 'block', False))
        b.wr = max(awr, xb + B.wr)
        b.wl = max(awl, B.wl - xb, DW / 2 + 6 + tw)
    else:
        merge = ytop + ah + 16
        bx = max(awr, DW / 2) + 30
        b.items.append(('line', [(DW / 2, DH / 2), (bx, DH / 2), (bx, merge), (0, merge)], 'block', False))
        b.wr = bx + 4
        b.wl = max(awl, DW / 2 + 6 + tw)
    b.items.append(('text', DW / 2 + 4, DH / 2 - LINE_H - 2, 36, LINE_H, sl, 'left'))
    if A:
        b.items.append(('line', [(0, ytop + ah), (0, merge)], None, False))
    b.items.append(('dot', 0, merge))
    b.h = merge
    return b


def lay_switch(c):
    b = Block()
    b.items.append(('diamond', 0, 0))
    lines, tw, th = cond_text(c.cond)
    b.items.append(('text', -DW / 2 - 6 - tw, DH / 2 - th / 2, tw, th, chr(10).join(lines), 'right'))
    ytop = DH + 26
    lays = [lay_seq(el) if el else None for _, el in c.branches]
    xs = [0]
    for i in range(1, len(lays)):
        prev = lays[i - 1]
        pw = max(prev.wr if prev else 0, DW / 2 if i == 1 else 0)
        lw = max(text_w(c.branches[i][0], FS) + 12, 0)
        cur = lays[i]
        xs.append(xs[-1] + max(pw, 30) + 50 + max(cur.wl if cur else 0, 10))
    # lối ra thứ nhất: đáy hình thoi; các lối khác: đỉnh phải, đi ngang rồi xuống
    b.items.append(('line', [(0, DH), (0, ytop)], 'block', False))
    b.items.append(('text', 4, DH + 1, 120, LINE_H, c.branches[0][0], 'left'))
    b.items.append(('line', [(DW / 2, DH / 2), (xs[-1], DH / 2), (xs[-1], ytop)], 'block', False))
    for i in range(1, len(xs) - 1):
        b.items.append(('dot', xs[i], DH / 2))
        b.items.append(('line', [(xs[i], DH / 2), (xs[i], ytop)], 'block', False))
    for i in range(1, len(xs)):
        b.items.append(('text', xs[i] + 4, DH / 2 + 2, 140, LINE_H, c.branches[i][0], 'left'))
    hs = [L.h if L else 0 for L in lays]
    merge = ytop + max(hs) + 18
    for i, L in enumerate(lays):
        if L:
            for it in L.items:
                b.items.append(shift(it, xs[i], ytop))
            for st in L.stubs:
                b.stubs.append((st[0], st[1] + xs[i], st[2] + ytop, st[3]))
    b.items.append(('line', [(0, ytop + hs[0]), (0, merge)], None, False))
    for i in range(1, len(xs) - 1):
        b.items.append(('line', [(xs[i], ytop + hs[i]), (xs[i], merge)], None, False))
        b.items.append(('dot', xs[i], merge))
    b.items.append(('line', [(xs[-1], ytop + hs[-1]), (xs[-1], merge), (0, merge)], 'block', False))
    b.items.append(('dot', 0, merge))
    b.h = merge
    b.wl = max(lays[0].wl if lays[0] else 0, DW / 2 + 6 + tw)
    b.wr = xs[-1] + max(lays[-1].wr if lays[-1] else 0, 140)
    return b


def count(elems):
    n = 0
    for e in elems:
        if isinstance(e, N):
            n += 1
        elif isinstance(e, Check):
            n += 1 + count(e.chain)
        elif isinstance(e, Choice):
            n += 1 + count(e.yes) + count(e.no)
        elif isinstance(e, Switch):
            n += 1 + sum(count(el) for _, el in e.branches)
    return n


# ----------------------------------------------------------------- vẽ
SHAPE = {'start': 'terminal', 'end': 'terminal', 'io': 'io', 'proc': 'rect', 'call': 'process',
         'loopstart': 'loopstart', 'loopend': 'loopend'}


def render(fig):
    N._id = 0
    body = Conv(fig).run()
    start = N('start', 'Bắt đầu')
    end = N('end', 'Kết thúc')
    root = lay_seq([start] + body + [end])
    cv = Canvas(hops=True)
    ox = root.wl + 40
    oy = 20
    pos = {}
    for it in root.items:
        k = it[0]
        if k == 'node':
            n, x, y, w, h, lines = it[1], it[2] + ox, it[3] + oy, it[4], it[5], it[6]
            pos[n.id] = (x, y, w, h)
            cv.box(x, y, w, h, SHAPE[n.kind], '\n'.join(lines), size=FS)
        elif k == 'diamond':
            cv.box(it[1] + ox - DW / 2, it[2] + oy, DW, DH, 'diamond')
        elif k == 'line':
            cv.line([(x + ox, y + oy) for x, y in it[1]], arrow=it[2], dashed=it[3])
        elif k == 'text':
            _, x, y, w, h, t, al = it
            st = 'i' if t not in ('Đúng', 'Sai') else ''
            cv.text(x + ox, y + oy, w, h, t, size=FS, style=st, align=al)
        elif k == 'dot':
            cv.dot(it[1] + ox, it[2] + oy, 2.5)
    # đường về điểm kết thúc duy nhất
    ex, ey, ew, eh = pos[end.id]
    ends = [s for s in root.stubs if s[0] == 'end']
    if ends:
        xr = root.wr + ox + 30
        ymid = ey + eh / 2
        for s in ends:
            cv.line([(s[1] + ox, s[2] + oy), (xr, s[2] + oy)])
        ys = sorted(s[2] + oy for s in ends)
        cv.line([(xr, ys[0]), (xr, ymid), (ex + ew, ymid)], arrow='block')
        for y in ys[1:]:
            cv.dot(xr, y, 2.5)
    # đường quay lại bước nhập
    backs = {}
    for s in root.stubs:
        if s[0] == 'back':
            backs.setdefault(s[3], []).append(s)
    xl0 = ox - root.wl - 30
    for k, (tid, ss) in enumerate(sorted(backs.items())):
        xl = xl0 - 18 * k
        tx, ty, tw, th = pos[tid]
        tyc = ty + th / 2
        for s in ss:
            cv.line([(s[1] + ox, s[2] + oy), (xl, s[2] + oy)], dashed=True)
        ymax = max(s[2] + oy for s in ss)
        cv.line([(xl, ymax), (xl, tyc), (tx + tw * 0.06, tyc)], arrow='block', dashed=True)
        cv.text(xl - 62, (ymax + tyc) / 2 - 8, 58, 16, 'nhập lại', size=FS, style='i', align='right')
    return cv
