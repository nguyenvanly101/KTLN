# -*- coding: utf-8 -*-
"""Sinh 2 file draw.io từ 'Phân tích động - Hành Trình v5.docx':
   - Sơ đồ giao tiếp (communication): mỗi bảng thông điệp một trang.
   - Biểu đồ lớp BCE: trang tổng quan + mỗi gói BUC một trang.
Thuộc tính lớp thực thể lấy từ mục 4.7 (bỏ thuộc tính chỉ có ở thiết kế)."""
import re, math, sys, collections
from xml.sax.saxutils import escape
import docx
from tra_ve import tra_ve
from docx.table import Table
from docx.text.paragraph import Paragraph

DOCS = sys.argv[1] if len(sys.argv) > 1 else r'D:\KLTN\docs'
PDONG = DOCS + r'\Phân tích động - Hành Trình v5.docx'
TKLOP = DOCS + r'\Chương 4 - Mục 4.7 - Thiết kế lớp.docx'
OUT_COMM = DOCS + r'\Phân tích động - Sơ đồ giao tiếp (draw.io).drawio'
OUT_BCE = DOCS + r'\Phân tích động - Biểu đồ lớp BCE (draw.io).drawio'

FONT = 'fontFamily=Helvetica;fontSize=12;'
CW = 6.3   # độ rộng trung bình một ký tự (px)
LH = 16    # chiều cao một dòng


def tw(s):
    return int(len(s) * CW) + 12


def esc(s):
    # escape cho giá trị html=1 rồi cho thuộc tính XML
    return escape(escape(s), {'"': '&quot;'})


def attr(s):
    return escape(s, {'"': '&quot;'})


# ------------------------------------------------------------------ đọc docx
d = docx.Document(PDONG)
body = []
for el in d.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p':
        body.append(('p', Paragraph(el, d)))
    elif tag == 'tbl':
        body.append(('t', Table(el, d)))

diagrams = []   # {caption, uc, rows}
pending = None
buc_of_uc = {}
cur_uc = None
for kind, obj in body:
    if kind == 'p':
        txt = obj.text.strip()
        m = re.match(r'3\.\d+\. (UC\d+)\.', txt)
        if m:
            cur_uc = m.group(1)
        m = re.search(r'Gói: (BUC\d+)', txt)
        if m and cur_uc:
            buc_of_uc[cur_uc] = m.group(1)
        if txt.startswith('Hình') and 'Sơ đồ giao tiếp' in txt and pending:
            pending['caption'] = txt
            diagrams.append(pending)
            pending = None
    else:
        hdr = [c.text.strip() for c in obj.rows[0].cells]
        if hdr == ['STT', 'Từ đối tượng', 'Đến đối tượng', 'Thông điệp']:
            rows = [[c.text.strip() for c in r.cells] for r in obj.rows[1:]]
            pending = {'uc': cur_uc, 'rows': rows}
assert len(diagrams) == 33, len(diagrams)

# thuộc tính thực thể (mục 4.7)
attrs = {}
for t in docx.Document(TKLOP).tables:
    if [c.text.strip() for c in t.rows[0].cells][:2] != ['Thành phần', 'Đặc tả']:
        continue
    m = re.match(r'«entity» (\w+)', t.rows[1].cells[1].text.strip())
    if not m:
        continue
    lst = []
    for r in t.rows:
        if r.cells[0].text.strip() == 'Thuộc tính':
            src = r.cells[3].text.strip()
            if src == 'Thiết kế' or src.startswith('4.5'):
                continue
            nm = re.match(r'[–-]\s*(\w+)', r.cells[1].text.strip())
            if nm:
                lst.append(nm.group(1))
    attrs[m.group(1)] = lst


def kind_of(name):
    n = name.lstrip(':')
    if n.endswith('View'):
        return 'boundary'
    if n.endswith('Controller'):
        return 'control'
    if re.match(r'^[A-Z]\w*\*?$', n):
        return 'entity'
    return 'actor'


def method_name(msg):
    m = re.sub(r'^\[[^\]]*\]\s*', '', msg)
    m = m.split('(')[0].strip()
    return m + '()'


# ============================================================ COMMUNICATION
class Page:
    def __init__(self, name):
        self.name = name
        self.cells = []
        self.n = 2

    def nid(self):
        self.n += 1
        return 'c%d' % self.n

    def vertex(self, value, style, x, y, w, h, parent='1'):
        i = self.nid()
        self.cells.append('<mxCell id="%s" value="%s" style="%s" vertex="1" parent="%s">'
                          '<mxGeometry x="%d" y="%d" width="%d" height="%d" as="geometry"/></mxCell>'
                          % (i, value, style, parent, x, y, w, h))
        return i

    def edge(self, src, tgt, style, value=''):
        i = self.nid()
        self.cells.append('<mxCell id="%s" value="%s" style="%s" edge="1" parent="1" source="%s" target="%s">'
                          '<mxGeometry relative="1" as="geometry"/></mxCell>' % (i, value, style, src, tgt))
        return i

    def edge_pts(self, src, tgt, style, pts):
        i = self.nid()
        ps = ''.join('<mxPoint x="%.1f" y="%.1f"/>' % q for q in pts)
        self.cells.append('<mxCell id="%s" value="" style="%s" edge="1" parent="1" source="%s" target="%s">'
                          '<mxGeometry relative="1" as="geometry"><Array as="points">%s</Array></mxGeometry></mxCell>'
                          % (i, style, src, tgt, ps))

    def free_edge(self, x1, y1, x2, y2, style):
        i = self.nid()
        self.cells.append('<mxCell id="%s" value="" style="%s" edge="1" parent="1">'
                          '<mxGeometry relative="1" as="geometry">'
                          '<mxPoint x="%.1f" y="%.1f" as="sourcePoint"/>'
                          '<mxPoint x="%.1f" y="%.1f" as="targetPoint"/></mxGeometry></mxCell>'
                          % (i, style, x1, y1, x2, y2))

    def xml(self, pid):
        return ('<diagram id="%s" name="%s"><mxGraphModel dx="1600" dy="900" grid="1" gridSize="10" '
                'guides="1" tooltips="1" connect="1" arrows="1" fold="1" page="0" pageScale="1" '
                'math="0" shadow="0"><root><mxCell id="0"/><mxCell id="1" parent="0"/>%s'
                '</root></mxGraphModel></diagram>' % (pid, attr(self.name), ''.join(self.cells)))


LINK = 'endArrow=none;html=1;strokeWidth=1.5;strokeColor=#000000;'
ARROW = 'endArrow=block;endFill=1;endSize=6;html=1;strokeWidth=1.2;strokeColor=#000000;'
TXT = 'text;html=1;strokeColor=none;fillColor=none;align=left;verticalAlign=top;whiteSpace=nowrap;' + FONT
NAME = ('verticalLabelPosition=bottom;verticalAlign=top;labelPosition=center;align=center;html=1;'
        'fontStyle=5;outlineConnect=0;strokeWidth=1.5;fillColor=#ffffff;strokeColor=#000000;' + FONT)


def label(msgs):
    return '&lt;br&gt;'.join(esc(m) for m in msgs)


def comm_page(dg, trang):
    rows = dg['rows']
    actor = boundary = control = None
    ab, bc, cb, selfc = [], [], [], []
    ce = collections.OrderedDict()
    ret = collections.OrderedDict()   # Entity → {giá trị trả về: [STT]} (gộp STT cùng giá trị)
    for stt, a, b, msg in rows:
        line = '%s: %s' % (stt, msg)
        ka = kind_of(a)
        kb = kind_of(b) if b != '(tự gọi)' else 'self'
        if ka == 'actor':
            actor, boundary = a, b
            ab.append(line)
        elif ka == 'boundary' and kb == 'control':
            boundary, control = a, b
            bc.append(line)
        elif ka == 'control' and kb == 'boundary':
            control = a
            cb.append(line)
        elif kb == 'self':
            control = a
            selfc.append(line)
        elif ka == 'control' and kb == 'entity':
            control = a
            ce.setdefault(b, []).append(line)
            ret.setdefault(b, collections.OrderedDict()).setdefault(tra_ve(trang, stt, msg), []).append(stt)
        else:
            raise ValueError((stt, a, b))

    # tên trang
    cap = dg['caption']
    m = re.match(r'Hình (\d+)\. Sơ đồ giao tiếp (UC\d+)(.*?)( – [^–]+)$', cap)
    role = m.group(3).strip(' –') if m else ''
    pname = 'H%s %s%s' % (m.group(1), m.group(2), (' – ' + role) if role else '') if m else cap
    p = Page(pname)

    # kích thước khối nhãn
    w_ab = max(tw(s) for s in ab)
    w_bc = max([tw(s) for s in bc + cb] + [200])
    w_ce = max([tw(s) for v in ce.values() for s in v] + [100])
    w_rt = max([tw(s) for v in ret.values() for s in v] + [80])
    ents = list(ce.keys())
    slot = [max(110, len(ce[e]) * LH + 50) for e in ents]
    col_h = sum(slot)
    top = 60
    h_above = (len(bc) + 1) * LH + 30
    h_below = (len(cb) + 1) * LH + 20
    y0 = max(top + col_h / 2, top + max(h_above, len(selfc) * LH + 120))

    ax = 40
    bx = ax + 60 + max(w_ab, 200) + 40
    cx = bx + 90 + max(w_bc, 300) + 40
    ex = cx + 60 + 480
    S = 60

    # tác nhân
    aid = p.vertex(esc(actor), 'shape=umlActor;' + NAME.replace('fontStyle=5', 'fontStyle=1'),
                   ax, y0 - 30, 30, 60)
    bid = p.vertex(esc(boundary), 'shape=umlBoundary;' + NAME, bx, y0 - S / 2, 75, S)
    cid = p.vertex(esc(control), 'shape=umlControl;' + NAME, cx, y0 - S / 2 - 6, 56, 66)

    p.edge(aid, bid, LINK)
    p.edge(bid, cid, LINK)

    # actor → boundary
    x1, x2 = ax + 30, bx
    mx = (x1 + x2) / 2
    p.vertex(label(ab), TXT, x1 + 10, y0 - 22 - len(ab) * LH - 6, w_ab, len(ab) * LH + 6)
    p.free_edge(mx - 22, y0 - 14, mx + 22, y0 - 14, ARROW)

    # boundary ↔ control
    x1, x2 = bx + 75, cx
    mx = (x1 + x2) / 2
    if bc:
        p.vertex(label(bc), TXT, x1 + 20, y0 - 22 - len(bc) * LH - 6, w_bc, len(bc) * LH + 6)
        p.free_edge(mx - 22, y0 - 14, mx + 22, y0 - 14, ARROW)
    if cb:
        p.vertex(label(cb), TXT, x1 + 20, y0 + 40, w_bc, len(cb) * LH + 6)
        p.free_edge(mx + 22, y0 + 14, mx - 22, y0 + 14, ARROW)

    # tự gọi
    if selfc:
        p.edge(cid, cid, 'endArrow=block;endFill=1;html=1;strokeWidth=1.2;rounded=0;'
               'edgeStyle=orthogonalEdgeStyle;exitX=0.5;exitY=0;entryX=0.85;entryY=0.1;'
               'loop=1;strokeColor=#000000;')
        w = max(tw(s) for s in selfc)
        p.vertex('&lt;i&gt;(tự gọi)&lt;/i&gt;&lt;br&gt;' + label(selfc),
                 TXT.replace('align=left', 'align=right'), cx + 40 - w, y0 - S / 2 - 50 - (len(selfc) + 1) * LH,
                 w, (len(selfc) + 1) * LH + 6)

    def dong_tra_ve(v, st):        # mỗi dòng tối đa 3 STT để nhãn không quá rộng
        nhom = [', '.join(st[k:k + 3]) for k in range(0, len(st), 3)]
        return [x + ',' for x in nhom[:-1]] + ['%s: %s' % (nhom[-1], v)]
    ret = {e: [d for v, st in g.items() for d in dong_tra_ve(v, st)] for e, g in ret.items()}

    # entity
    ccx, ccy = cx + 28, y0
    ex_c = ex + S / 2

    def xep(slot):
        nonlocal ex, ex_c
        col_h = sum(slot)
        # cột Entity càng cao thì đặt càng xa Controller để liên kết không quá dốc
        ex = cx + 60 + max(480, int(col_h * 0.42))
        ex_c = ex + S / 2
        ys, y = [], y0 - col_h / 2
        for h in slot:
            ys.append(y + h / 2)
            y += h

        def lk(i, x):                  # tung độ của liên kết Controller–Entity i tại hoành độ x
            return ccy + (x - ccx) * (ys[i] - 8 - ccy) / (ex_c - ccx)

        def cat(box, i):               # khung nhãn có chạm liên kết i không
            xl, top, w, hh = box
            ya, yb = lk(i, xl), lk(i, xl + w)
            return max(ya, yb) > top - 5 and min(ya, yb) < top + hh + 5

        # mỗi Entity: chọn vị trí T dọc liên kết và cách đặt nhãn sao cho nhãn trả về
        # nằm sát mũi tên ngược mà không chạm liên kết hay nhãn khác
        dat = []                       # (T, khung nhãn)
        for i, e in enumerate(ents):
            dx, dy = ex_c - ccx, ys[i] - 8 - ccy
            L = math.hypot(dx, dy)
            ux, uy = dx / L, dy / L
            nx, ny = uy, -ux
            if ny > 0:
                nx, ny = -nx, -ny
            w = max(tw(s) for s in ret[e])
            hh = len(ret[e]) * LH + 6
            chon = None
            for T in (0.84, 0.88, 0.80, 0.76, 0.72, 0.68, 0.64, 0.60, 0.55, 0.50):
                # liên kết đi lên: mũi tên ngược và nhãn ở phía trên; đi xuống/nằm ngang: phía dưới
                sg = 1 if uy < -0.12 else -1
                axp, ayp = ccx + dx * T + sg * nx * 20, ccy + dy * T + sg * ny * 20
                if abs(uy) < 0.12:
                    kieu = [(axp - w / 2, ayp + 2), (axp - w, ayp)]
                elif sg > 0:              # nhãn trên-trái mũi tên ngược
                    kieu = [(axp - w, ayp - hh), (axp, ayp - hh)]
                else:                     # nhãn dưới-trái mũi tên ngược
                    kieu = [(axp - w, ayp), (axp, ayp)]
                for xl, top in kieu:
                    box = (xl, top, w, hh)
                    if xl + w > ex_c - tw(e) / 2 - 6:
                        continue
                    if cat(box, i) or any(cat(box, j) for j in range(len(ents)) if j != i):
                        continue
                    if any(xl < b[0] + b[2] + 4 and b[0] < xl + w + 4 and top < b[1] + b[3] + 4 and b[1] < top + hh + 4
                           for _, b in dat):
                        continue
                    chon = (T, box)
                    break
                if chon:
                    break
            if not chon:
                return i, None, None
            dat.append(chon)
        return None, ys, dat

    for _ in range(300):
        k, ys, dat = xep(slot)
        if k is None:
            break
        slot[k] += 10                     # nới chỗ quanh Entity chưa đặt được nhãn
        if k + 1 < len(slot):
            slot[k + 1] += 10
        if k > 0:
            slot[k - 1] += 10
    else:
        raise RuntimeError('không xếp được nhãn trả về: ' + pname)

    for i, e in enumerate(ents):
        ey = ys[i]
        T, (xl, top, w, hh) = dat[i]
        eid = p.vertex(esc(e), 'shape=umlEntity;' + NAME, ex, ey - S / 2 - 8, S, S)
        p.edge(cid, eid, LINK)
        msgs = ce[e]
        p.vertex(label(msgs), TXT, ex + 120, ey - 8 - len(msgs) * LH / 2 - 3, w_ce, len(msgs) * LH + 6)
        # cặp mũi tên: lời gọi và trả về nằm hai bên liên kết
        tx, ty = ex_c, ey - 8
        dx, dy = tx - ccx, ty - ccy
        L = math.hypot(dx, dy)
        ux, uy = dx / L, dy / L
        nx, ny = uy, -ux          # pháp tuyến
        if ny > 0:
            nx, ny = -nx, -ny
        sg = 1 if uy < -0.12 else -1       # phía của mũi tên ngược (1: trên liên kết)
        px, py = ccx + dx * T - sg * nx * 14, ccy + dy * T - sg * ny * 14
        p.free_edge(px - ux * 20, py - uy * 20, px + ux * 20, py + uy * 20, ARROW)
        # mũi tên trả về Entity → Controller ở phía còn lại; nhãn giá trị trả về sát nó
        qx, qy = ccx + dx * T + sg * nx * 14, ccy + dy * T + sg * ny * 14
        p.free_edge(qx + ux * 20, qy + uy * 20, qx - ux * 20, qy - uy * 20, ARROW)
        p.vertex(label(ret[e]), TXT.replace('align=left', 'align=right'), xl, top, w, hh)
    return p


def mxfile(pages):
    return ('<mxfile host="app.diagrams.net" type="device">%s</mxfile>'
            % ''.join(pg.xml('p%d' % i) for i, pg in enumerate(pages)))


comm_pages = [comm_page(dg, i) for i, dg in enumerate(diagrams)]
open(OUT_COMM, 'w', encoding='utf-8').write(mxfile(comm_pages))

# ============================================================ BCE
BUC_NAMES = {}
for kind, obj in body:
    if kind == 'p':
        m = re.match(r'5\.2\.\d+\. Gói (BUC\d+)\. (.+)', obj.text.strip())
        if m:
            BUC_NAMES[m.group(1)] = m.group(2)


def collect(dgs):
    """Trả về lớp (giữ thứ tự xuất hiện), phương thức, liên kết."""
    order = collections.OrderedDict()
    meth = collections.defaultdict(set)
    links = collections.OrderedDict()
    for dg in dgs:
        for stt, a, b, msg in dg['rows']:
            A = a.lstrip(':')
            if kind_of(a) == 'actor':
                A = re.sub(r'\s*\(.*\)$', '', A)
            order.setdefault(A, kind_of(a))
            if b == '(tự gọi)':
                meth[A].add(method_name(msg))
                continue
            B = b.lstrip(':')
            order.setdefault(B, kind_of(b))
            meth[B].add(method_name(msg))
            key = tuple(sorted([A, B]))
            if kind_of(a) == 'actor':
                key = (A, B)
            elif kind_of(a) == 'control' and kind_of(b) == 'boundary':
                key = (B, A)
            elif kind_of(a) == 'boundary':
                key = (A, B)
            else:
                key = (A, B)
            links.setdefault(key, True)
    return order, meth, list(links)


FILL = {'boundary': '#dae8fc', 'control': '#ffe6cc', 'entity': '#d5e8d4'}


def class_box(p, name, kind, methods, x, y, w):
    at = attrs.get(name.rstrip('*'), []) if kind == 'entity' else []
    at_l = ['- ' + a for a in at]
    me_l = ['+ ' + m for m in sorted(methods)]
    head = 44
    h1 = max(len(at_l) * LH + 8, 10)
    h2 = max(len(me_l) * LH + 8, 10)
    H = head + h1 + 8 + h2
    style = ('swimlane;html=1;fontStyle=1;align=center;verticalAlign=top;childLayout=stackLayout;horizontal=1;'
             'startSize=%d;horizontalStack=0;resizeParent=1;resizeParentMax=0;resizeLast=0;collapsible=0;'
             'marginBottom=0;whiteSpace=wrap;fillColor=%s;swimlaneFillColor=#ffffff;strokeColor=#333333;'
             'strokeWidth=1.5;fontSize=13;fontFamily=Helvetica;' % (head, FILL[kind]))
    # nhãn có thẻ html: chỉ escape cho thuộc tính XML
    val = attr('<i style="font-weight:normal;font-size:11px">«%s»</i><br>%s' % (kind, name))
    pid = p.vertex(val, style, x, y, w, H)
    t = 'text;html=1;strokeColor=none;fillColor=none;align=left;verticalAlign=top;spacingLeft=6;' \
        'whiteSpace=nowrap;overflow=hidden;rotatable=0;' + FONT
    ln = 'line;strokeWidth=1;fillColor=none;align=left;verticalAlign=middle;spacingTop=-1;spacingLeft=3;' \
         'spacingRight=3;rotatable=0;labelPosition=right;points=[];portConstraint=eastwest;strokeColor=#333333;'
    p.vertex(label(at_l), t, 0, head, w, h1, parent=pid)
    p.vertex('', ln, 0, head + h1, w, 8, parent=pid)
    p.vertex(label(me_l), t, 0, head + h1 + 8, w, h2, parent=pid)
    return pid, H


def place(items, desired, size, gap, top):
    """Đặt các ô theo thứ tự, cố gần tâm mong muốn, không chồng nhau."""
    ys, cur = {}, top
    for n in items:
        h = size[n][1]
        y = max(cur, desired[n] - h / 2)
        ys[n] = y
        cur = y + h + gap
    return ys


def mean(v):
    return sum(v) / len(v)


def order_lanes(segs):
    """segs: list (ys, yt). Trả về thứ tự trái→phải ít giao cắt nhất (đổi chỗ kề nhau)."""
    def span(s):
        return min(s), max(s)

    def cross(a, b):          # a ở làn trái, b ở làn phải
        lo_b, hi_b = span(b)
        lo_a, hi_a = span(a)
        return (lo_b < a[1] < hi_b) + (lo_a < b[0] < hi_a)
    # khởi đầu theo kinh nghiệm: đường đi xuống – ys lớn ở trái; đường đi lên – ys nhỏ ở trái
    idx = sorted(range(len(segs)), key=lambda i: (segs[i][1] < segs[i][0],
                                                  -segs[i][0] if segs[i][1] >= segs[i][0] else segs[i][0]))
    changed = True
    while changed:
        changed = False
        for k in range(len(idx) - 1):
            a, b = segs[idx[k]], segs[idx[k + 1]]
            if cross(b, a) < cross(a, b):
                idx[k], idx[k + 1] = idx[k + 1], idx[k]
                changed = True
    return idx


def bce_page(pname, dgs):
    order, meth, links = collect(dgs)
    p = Page(pname)
    by = collections.defaultdict(list)
    for n, k in order.items():
        by[k].append(n)
    GAP, TOP, LANE = 40, 40, 10
    size = {}
    for n, k in order.items():
        if k == 'actor':
            size[n] = (30, 60)
            continue
        at = attrs.get(n.rstrip('*'), []) if k == 'entity' else []
        me = meth[n]
        w = max([tw(n) + 30] + [tw('- ' + a) + 10 for a in at] + [tw('+ ' + m) + 10 for m in me] + [180])
        h = 44 + max(len(at) * LH + 8, 10) + 8 + max(len(me) * LH + 8, 10)
        size[n] = (w, h)
    nb = collections.defaultdict(list)
    for a, b in links:
        nb[a].append(b)
        nb[b].append(a)

    # ---------------- vị trí theo chiều dọc
    bnd = by['boundary']
    ys = place(bnd, {n: 0 for n in bnd}, size, GAP, TOP)
    cy = {n: ys[n] + size[n][1] / 2 for n in bnd}
    des = {c: mean([cy[b] for b in nb[c] if b in cy]) for c in by['control']}
    ctl = sorted(by['control'], key=lambda c: des[c])
    ys.update(place(ctl, des, size, GAP, TOP))
    for c in ctl:
        cy[c] = ys[c] + size[c][1] / 2
    bary = {e: mean([cy[c] for c in nb[e]]) for e in by['entity']}
    ents = sorted(by['entity'], key=lambda e: bary[e])
    H_bc = max(ys[n] + size[n][1] for n in bnd + ctl) - TOP
    single = sum(size[e][1] for e in ents) + GAP * (len(ents) - 1)
    two = single > 1.25 * max(H_bc, 1000)
    gapy = {}                                     # khe ở cột 1 cho từng thực thể cột 2
    if not two:
        c1, c2 = ents, []
        ys.update(place(ents, bary, size, GAP, TOP))
    else:
        c1, c2 = ents[0::2], ents[1::2]
        y1 = max(TOP, bary[c1[0]] - size[c1[0]][1] / 2 - 200)
        y2 = TOP
        for i, a in enumerate(c1):
            ys[a] = y1
            y1 += size[a][1]
            if i < len(c2):
                b = c2[i]
                need = max(GAP + 20, LANE * (len(nb[b]) + 3))
                g = max(y1 + need / 2, y2 + size[b][1] / 2)
                ys[b] = g - size[b][1] / 2
                y2 = ys[b] + size[b][1] + GAP
                gapy[b] = g
                y1 = g + need / 2
            else:
                y1 += GAP
    for n in bnd + ctl + ents:
        cy[n] = ys[n] + size[n][1] / 2
    prev = -1e9
    for a in by['actor']:
        y = max(mean([cy[b] for b in nb[a]]) - 30, prev + 150)
        ys[a] = y
        cy[a] = y + 30
        prev = y

    # ---------------- vị trí theo chiều ngang (độ rộng kênh theo số làn)
    def chw(n):
        return max(120, n * LANE + 80)
    e_ab = [(a, b) for a, b in links if order[a] == 'actor']
    e_bc = [(a, b) for a, b in links if order[a] == 'boundary']
    e_ce = [(a, b) for a, b in links if order[a] == 'control']
    n2 = sum(1 for a, b in e_ce if b in c2)
    xs = {}
    for a in by['actor']:
        xs[a] = 100
    x_b = 100 + 30 + 60 + chw(len(e_ab))
    Wb = max(size[n][0] for n in bnd)
    x_c = x_b + Wb + chw(len(e_bc))
    Wc = max(size[n][0] for n in ctl)
    x_e1 = x_c + Wc + chw(len(e_ce))
    W1 = max(size[n][0] for n in c1)
    x_e2 = x_e1 + W1 + chw(n2)
    for n in bnd:
        xs[n] = x_b
    for n in ctl:
        xs[n] = x_c
    for n in c1:
        xs[n] = x_e1
    for n in c2:
        xs[n] = x_e2

    pos = {}
    for n in bnd + ctl + ents:
        pos[n], _ = class_box(p, n, order[n], meth[n], xs[n], ys[n], size[n][0])
    for a in by['actor']:
        pos[a] = p.vertex(esc(a), 'shape=umlActor;verticalLabelPosition=bottom;verticalAlign=top;html=1;'
                          'fontStyle=1;outlineConnect=0;strokeWidth=1.5;' + FONT, xs[a], ys[a], 30, 60)

    # ---------------- cổng ra/vào: rải đều trên cạnh, sắp theo vị trí đầu bên kia
    def far_y(a, b, side):
        if side == 'out':
            return gapy.get(b, cy[b])
        return gapy.get(b, cy[a]) if b in gapy else cy[a]
    outs = collections.defaultdict(list)
    ins = collections.defaultdict(list)
    for a, b in links:
        outs[a].append((a, b))
        ins[b].append((a, b))
    py_out, py_in = {}, {}

    def spread(node, lst, key, store):
        lst = sorted(lst, key=key)
        h = size[node][1]
        lo, hi = (ys[node] + 10, ys[node] + 50) if order[node] == 'actor' else (ys[node] + 30, ys[node] + h - 12)
        if len(lst) == 1:
            store[lst[0]] = min(max(key(lst[0]), lo), hi) if order[node] != 'actor' else cy[node]
            return
        if order[node] == 'actor':
            for i, e in enumerate(lst):
                store[e] = cy[node] + (i - (len(lst) - 1) / 2) * 8
            return
        step = min(18, (hi - lo) / (len(lst) - 1))
        mid = min(max(mean([key(e) for e in lst]), lo + step * (len(lst) - 1) / 2), hi - step * (len(lst) - 1) / 2)
        for i, e in enumerate(lst):
            store[e] = mid + (i - (len(lst) - 1) / 2) * step
    for n, lst in ins.items():
        spread(n, lst, lambda e: cy[e[0]], py_in)
    for n, lst in outs.items():
        spread(n, lst, lambda e: py_in[e] if e[1] not in gapy else gapy[e[1]], py_out)
    # nắn thẳng: nếu cổng vào nằm trong tầm cạnh nguồn và nguồn chỉ có một đường ra (hoặc ngược lại)
    for e in links:
        a, b = e
        if b in gapy:
            continue
        if len(outs[a]) == 1 and order[a] != 'actor' and ys[a] + 30 <= py_in[e] <= ys[a] + size[a][1] - 12:
            py_out[e] = py_in[e]
        elif len(ins[b]) == 1 and ys[b] + 30 <= py_out[e] <= ys[b] + size[b][1] - 12:
            py_in[e] = py_out[e]

    # khe ngang cho đường tới cột 2
    py_gap = {}
    for b in c2:
        lst = sorted(ins[b], key=lambda e: py_out[e])
        for i, e in enumerate(lst):
            py_gap[e] = gapy[b] + (i - (len(lst) - 1) / 2) * LANE

    # ---------------- làn dọc trong từng kênh
    pts = collections.defaultdict(list)

    def route(channel_l, channel_r, segs):
        """segs: list (edge, ys, yt, tag) → gán x làn."""
        bend = [s for s in segs if abs(s[1] - s[2]) > 0.5]
        if not bend:
            return {}
        idx = order_lanes([(s[1], s[2]) for s in bend])
        n = len(bend)
        step = min(LANE, (channel_r - channel_l - 60) / max(1, n - 1)) if n > 1 else 0
        x0 = (channel_l + channel_r) / 2 - step * (n - 1) / 2
        res = {}
        for k, i in enumerate(idx):
            res[(bend[i][0], bend[i][3])] = x0 + k * step
        return res

    def ch_edges(lst, l, r, tag='a', ysf=None, ytf=None):
        segs = [(e, (ysf or py_out.get)(e), (ytf or py_in.get)(e), tag) for e in lst]
        return route(l, r, segs)

    lanes = {}
    lanes.update(ch_edges(e_ab, 130, x_b))
    lanes.update(ch_edges(e_bc, x_b + Wb, x_c))
    e_c1 = [e for e in e_ce if e[1] not in gapy]
    e_c2 = [e for e in e_ce if e[1] in gapy]
    segs = [(e, py_out[e], py_in[e], 'a') for e in e_c1] + [(e, py_out[e], py_gap[e], 'a') for e in e_c2]
    lanes.update(route(x_c + Wc, x_e1, segs))
    lanes.update(route(x_e1 + W1, x_e2, [(e, py_gap[e], py_in[e], 'b') for e in e_c2]))

    st0 = ('endArrow=none;html=1;rounded=0;strokeWidth=1.2;strokeColor=#444444;edgeStyle=none;')
    for e in links:
        a, b = e
        ya, yb = py_out[e], py_in[e]
        q = []
        if b in gapy:
            g = py_gap[e]
            if (e, 'a') in lanes:
                q += [(lanes[(e, 'a')], ya), (lanes[(e, 'a')], g)]
            if (e, 'b') in lanes:
                q += [(lanes[(e, 'b')], g), (lanes[(e, 'b')], yb)]
        elif (e, 'a') in lanes:
            q += [(lanes[(e, 'a')], ya), (lanes[(e, 'a')], yb)]
        fy_a = (ya - ys[a]) / size[a][1]
        fy_b = (yb - ys[b]) / size[b][1]
        st = st0 + ('exitX=1;exitY=%.4f;exitDx=0;exitDy=0;exitPerimeter=0;'
                    'entryX=0;entryY=%.4f;entryDx=0;entryDy=0;entryPerimeter=0;' % (fy_a, fy_b))
        p.edge_pts(pos[a], pos[b], st, q)
    return p


bucs = collections.OrderedDict()
for dg in diagrams:
    bucs.setdefault(buc_of_uc[dg['uc']], []).append(dg)
bce_pages = [bce_page('Tổng quan', diagrams)]
for b, dgs in bucs.items():
    bce_pages.append(bce_page('%s. %s' % (b, BUC_NAMES.get(b, '')), dgs))
# Biểu đồ BCE lấy y hệt bản SVG trong tài liệu: chạy svg2drawio.py (không ghi đè ở đây)

# thống kê
o, _, _ = collect(diagrams)
cnt = collections.Counter(o.values())
print('communication pages:', len(comm_pages))
print('BCE pages:', len(bce_pages), dict(cnt))
miss = [n for n, k in o.items() if k == 'entity' and not attrs.get(n.rstrip('*'))]
print('entity without attrs:', miss)
