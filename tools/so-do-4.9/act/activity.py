"""Activity diagram (UML 2.5.1) cho một unit: dựng bố cục từ cây thuật toán rồi xuất PNG và draw.io.

Cây thuật toán gồm:
  A(text)                      hành động
  R(text)                      hành động trả kết quả (cuối một nhánh)
  If(yes, no, then, else_)     nút quyết định để trống; [yes] đi xuống, [no] rẽ phải; hai nhánh nhập lại ở nút hợp
  Loop(guard, done, body)      nút hợp + nút quyết định; [guard] làm thân rồi quay lại, [done] đi tiếp

Bố cục: trục chính thẳng đứng, nhánh [no] đặt bên phải; mỗi If có một nút hợp; một điểm bắt đầu, một điểm kết thúc.
"""
from dataclasses import dataclass, field
from PIL import Image, ImageDraw, ImageFont
from xml.sax.saxutils import escape as _esc


def escape(s):
    return _esc(s, {"\"": "&quot;"})

FONT = 'C:/Windows/Fonts/times.ttf'
FS = 14            # cỡ chữ logic (px)
SC = 3             # hệ số phóng khi xuất PNG
BOX_MAX = 300      # bề rộng tối đa của hộp hành động
GAP_Y = 26         # khoảng cách dọc giữa các phần tử
GAP_X = 34         # khoảng cách ngang giữa hai nhánh
DIA = 26           # nửa đường chéo của hình thoi (vẽ 2*DIA)
GUARD_MAX = 200    # bề rộng tối đa của nhãn điều kiện


@dataclass
class A:
    text: str


@dataclass
class R:
    text: str


@dataclass
class If:
    yes: str
    no: str
    then: list = field(default_factory=list)
    else_: list = field(default_factory=list)


@dataclass
class Switch:
    cases: list = field(default_factory=list)   # [(điều kiện canh gác, [bước])]


@dataclass
class Loop:
    guard: str
    done: str
    body: list = field(default_factory=list)


_fonts = {}


def font(px):
    if px not in _fonts:
        _fonts[px] = ImageFont.truetype(FONT, px)
    return _fonts[px]


def tw(s, px=FS):
    return font(px).getlength(s)


def wrap(s, maxw, px=FS):
    out = []
    for para in s.split('\n'):
        words, line = para.split(' '), ''
        for w in words:
            t = (line + ' ' + w).strip()
            if tw(t, px) <= maxw or not line:
                line = t
            else:
                out.append(line)
                line = w
        out.append(line)
    return out


# ------------------------------------------------------------------ bố cục
# Mỗi khối trả về (L, Rr, H, emit) : bề rộng bên trái/phải trục, chiều cao, hàm vẽ emit(cx, y0, G)
# G thu thập: nodes [(kind, x, y, w, h, text)], edges [(points, label_pos?)], labels [(x, y, lines)]

class G:
    def __init__(self):
        self.nodes, self.edges, self.labels = [], [], []

    def node(self, kind, x, y, w, h, text=''):
        self.nodes.append((kind, x, y, w, h, text))
        return len(self.nodes) - 1

    def edge(self, pts, arrow=True):
        # loại điểm trùng liên tiếp
        q = [pts[0]]
        for p in pts[1:]:
            if abs(p[0] - q[-1][0]) > 0.1 or abs(p[1] - q[-1][1]) > 0.1:
                q.append(p)
        self.edges.append((q, arrow))

    def label(self, x, y, text, anchor='l'):
        lines = wrap('[' + text + ']', GUARD_MAX, FS - 1)
        self.labels.append((x, y, lines, anchor))


def guard_size(text):
    lines = wrap('[' + text + ']', GUARD_MAX, FS - 1)
    return max(tw(l, FS - 1) for l in lines), len(lines) * (FS + 2)


def lay_action(node):
    lines = wrap(node.text, BOX_MAX - 20)
    w = max(90, max(tw(l) for l in lines) + 24)
    h = len(lines) * (FS + 4) + 16

    def emit(cx, y0, g):
        g.node('action', cx - w / 2, y0, w, h, '\n'.join(lines))
        return (cx, y0), (cx, y0 + h)
    return w / 2, w / 2, h, emit


def lay_seq(items):
    blocks = [lay(n) for n in items]
    if not blocks:
        def emit(cx, y0, g):
            return (cx, y0), (cx, y0)
        return 0, 0, 0, emit
    L = max(b[0] for b in blocks)
    Rr = max(b[1] for b in blocks)
    H = sum(b[2] for b in blocks) + GAP_Y * (len(blocks) - 1)

    def emit(cx, y0, g):
        y = y0
        first = last = None
        for i, b in enumerate(blocks):
            top, bot = b[3](cx, y, g)
            if last is not None:
                g.edge([last, top])
            if first is None:
                first = top
            last = bot
            y += b[2] + GAP_Y
        return first, last
    return L, Rr, H, emit


def lay_if(node):
    T = lay_seq(node.then)
    E = lay_seq(node.else_)
    gy_w, gy_h = guard_size(node.yes)
    gn_w, gn_h = guard_size(node.no)
    # nhánh then nằm trên trục; nhánh else lệch phải
    t_right = max(T[1], DIA + gy_w + 8)
    off = max(t_right + GAP_X + E[0], DIA + gn_w + 16 + (E[0] if node.else_ else 0))
    if not node.else_:
        off = max(t_right + GAP_X, DIA + gn_w + 16)
    L = max(T[0], DIA)
    Rr = max(off + E[1], off + 4)
    top_gap = GAP_Y + max(gy_h, gn_h) - 6
    body_h = max(T[2], E[2])
    H = 2 * DIA + top_gap + body_h + GAP_Y + 2 * DIA

    def emit(cx, y0, g):
        g.node('decision', cx - DIA, y0, 2 * DIA, 2 * DIA)
        yb = y0 + 2 * DIA + top_gap
        my = yb + body_h + GAP_Y                    # đỉnh nút hợp
        g.node('merge', cx - DIA, my, 2 * DIA, 2 * DIA)
        # nhánh yes
        if node.then:
            t_top, t_bot = T[3](cx, yb, g)
            g.edge([(cx, y0 + 2 * DIA), t_top])
            g.edge([t_bot, (cx, my)])
        else:
            g.edge([(cx, y0 + 2 * DIA), (cx, my)])
        g.label(cx + 6, y0 + 2 * DIA + 3, node.yes)
        # nhánh no
        ex = cx + off
        if node.else_:
            e_top, e_bot = E[3](ex, yb, g)
            g.edge([(cx + DIA, y0 + DIA), (ex, y0 + DIA), e_top])
            g.edge([e_bot, (ex, my + DIA), (cx + DIA, my + DIA)])
        else:
            g.edge([(cx + DIA, y0 + DIA), (ex, y0 + DIA), (ex, my + DIA), (cx + DIA, my + DIA)])
        g.label(cx + DIA + 6, y0 + DIA - 4, node.no, anchor='lb')
        return (cx, y0), (cx, my + 2 * DIA)
    return L, Rr, H, emit


def lay_loop(node):
    B = lay_seq(node.body)
    gy_w, gy_h = guard_size(node.guard)
    gd_w, gd_h = guard_size(node.done)
    L = max(B[0], DIA) + GAP_X
    off = max(B[1], DIA + gy_w + 8) + GAP_X
    off = max(off, DIA + gd_w + 16)
    Rr = off + 4
    top_gap = GAP_Y + max(gy_h, gd_h) - 6
    H = 2 * DIA + GAP_Y + 2 * DIA + top_gap + B[2] + GAP_Y

    def emit(cx, y0, g):
        g.node('merge', cx - DIA, y0, 2 * DIA, 2 * DIA)
        dy = y0 + 2 * DIA + GAP_Y
        g.node('decision', cx - DIA, dy, 2 * DIA, 2 * DIA)
        g.edge([(cx, y0 + 2 * DIA), (cx, dy)])
        yb = dy + 2 * DIA + top_gap
        b_top, b_bot = B[3](cx, yb, g)
        g.edge([(cx, dy + 2 * DIA), b_top])
        g.label(cx + 6, dy + 2 * DIA + 3, node.guard)
        lx = cx - L
        g.edge([b_bot, (cx, b_bot[1] + GAP_Y / 2), (lx, b_bot[1] + GAP_Y / 2), (lx, y0 + DIA), (cx - DIA, y0 + DIA)])
        bottom = y0 + H
        ex = cx + off
        g.edge([(cx + DIA, dy + DIA), (ex, dy + DIA), (ex, bottom - 6), (cx, bottom - 6), (cx, bottom)], arrow=False)
        g.label(cx + DIA + 6, dy + DIA - 4, node.done, anchor='lb')
        return (cx, y0), (cx, bottom)
    return L, Rr, H, emit


def lay(n):
    if isinstance(n, (A, R)):
        return lay_action(n)
    if isinstance(n, If):
        return lay_if(n)
    if isinstance(n, Loop):
        return lay_loop(n)
    raise TypeError(n)


def build(title, steps):
    """Trả G đã có toạ độ và kích thước khung."""
    body = lay_seq(steps)
    g = G()
    tl = wrap('act ' + title, 560)
    title_w = max(tw(l) for l in tl) + 30
    title_h = len(tl) * (FS + 4) + 10
    L, Rr = max(body[0], 15) + 30, max(body[1], 15) + 30
    cx = 20 + L
    W = max(L + Rr, title_w + 20)
    y = 20 + title_h + 22
    g.node('initial', cx - 11, y, 22, 22)
    top, bot = body[3](cx, y + 22 + GAP_Y, g)
    g.edge([(cx, y + 22), top])
    fy = bot[1] + GAP_Y
    g.node('final', cx - 12, fy, 24, 24)
    g.edge([bot, (cx, fy)])
    H = fy + 24 + 20 - 20 + 6
    g.frame = (20, 20, W, H, tl, title_w, title_h)
    g.size = (W + 40, H + 40)
    return g


# ------------------------------------------------------------------ xuất PNG
def to_png(g, path):
    Wl, Hl = g.size
    img = Image.new('RGB', (int(Wl * SC), int(Hl * SC)), 'white')
    d = ImageDraw.Draw(img)
    s = lambda v: v * SC
    lw = max(1, int(1.1 * SC))
    f = font(int(FS * SC))
    fg = font(int((FS - 1) * SC))
    # khung
    mau = getattr(g, 'noframe', False)
    if mau:
        lw = max(1, int(1.6 * SC))
    x, y, W, H, tl, tw_, th = g.frame
    uml = getattr(g, 'uml', False)
    if uml:                       # UML 2.5.1: activity là hình chữ nhật bo góc, tên và tham số ở góc trên trái
        mau = False
        lw = max(1, int(1.3 * SC))
        d.rounded_rectangle([s(x), s(y), s(x + W), s(y + H)], radius=s(16), outline='black', width=lw)
        for i, l in enumerate(tl):
            d.text((s(x + 12), s(y + 6 + i * (FS + 4))), l, font=f, fill='black')
    elif not mau:
        d.rectangle([s(x), s(y), s(x + W), s(y + H)], outline='black', width=lw)
        d.line([(s(x), s(y + th)), (s(x + tw_), s(y + th)), (s(x + tw_ + 10), s(y + th - 10)), (s(x + tw_ + 10), s(y))], fill='black', width=lw)
        for i, l in enumerate(tl):
            d.text((s(x + 8), s(y + 5 + i * (FS + 4))), l, font=f, fill='black')
    fb = ImageFont.truetype(FONT.replace('arial.ttf', 'arialbd.ttf'), int(FS * SC)) if mau else f
    for lx, ly, lw_, lh_, nm in getattr(g, 'lanes', []):
        d.rectangle([s(lx), s(ly), s(lx + lw_), s(ly + lh_)], outline='black', width=lw)
        d.line([(s(lx), s(ly + 34)), (s(lx + lw_), s(ly + 34))], fill='black', width=lw)
        d.text((s(lx + lw_ / 2), s(ly + 17)), nm, font=fb, fill='black', anchor='mm')
    for kind, x, y, w, h, text in g.nodes:
        if kind == 'action':
            d.rounded_rectangle([s(x), s(y), s(x + w), s(y + h)], radius=s(7 if mau else 12), outline='black', width=lw, fill='white')
            lines = text.split('\n')
            ty = y + (h - len(lines) * (FS + 4)) / 2 + 1
            for i, l in enumerate(lines):
                d.text((s(x + w / 2), s(ty + i * (FS + 4) + (FS + 4) / 2)), l, font=f, fill='black', anchor='mm')
        elif kind in ('decision', 'merge'):
            cxm, cym = x + w / 2, y + h / 2
            d.polygon([(s(cxm), s(y)), (s(x + w), s(cym)), (s(cxm), s(y + h)), (s(x), s(cym))], outline='black', fill='white', width=lw)
        elif kind == 'param':          # nút tham số của activity: hình chữ nhật nằm trên viền
            d.rectangle([s(x), s(y), s(x + w), s(y + h)], outline='black', width=lw, fill='white')
            d.text((s(x + w / 2), s(y + h / 2)), text, font=f, fill='black', anchor='mm')
        elif kind == 'initial':
            d.ellipse([s(x), s(y), s(x + w), s(y + h)], fill='black')
        elif kind == 'final':
            d.ellipse([s(x), s(y), s(x + w), s(y + h)], outline='black', width=lw, fill='white')
            d.ellipse([s(x + 5), s(y + 5), s(x + w - 5), s(y + h - 5)], fill='black')
    for pts, arrow in g.edges:
        P = [(s(a), s(b)) for a, b in pts]
        d.line(P, fill='black', width=lw, joint='curve')
        if arrow:
            (x1, y1), (x2, y2) = P[-2], P[-1]
            import math
            ang = math.atan2(y2 - y1, x2 - x1)
            L = s(9)
            if mau:
                d.polygon([(x2, y2)] + [(x2 - L * math.cos(ang + da), y2 - L * math.sin(ang + da)) for da in (0.38, -0.38)], fill='black')
            else:
                for da in (0.45, -0.45):
                    d.line([(x2, y2), (x2 - L * math.cos(ang + da), y2 - L * math.sin(ang + da))], fill='black', width=lw)
    for x, y, lines, anchor in g.labels:
        lh = FS + 2
        if anchor == 'lb':
            y = y - len(lines) * lh
        if anchor == 'r':
            y = y - len(lines) * lh / 2
        for i, l in enumerate(lines):
            if anchor == 'r':
                d.text((s(x), s(y + i * lh)), l, font=fg, fill='black', anchor='ra')
            else:
                d.text((s(x), s(y + i * lh)), l, font=fg, fill='black')
    img.save(path, dpi=(300, 300))
    return img.size


# ------------------------------------------------------------------ xuất draw.io
def to_drawio_page(g, name, pid):
    cells = ['<mxCell id="0"/>', '<mxCell id="1" parent="0"/>']
    x, y, W, H, tl, tw_, th = g.frame
    if getattr(g, 'uml', False):
        cells.append(f'<mxCell id="{pid}-f" value="{escape(tl[0])}" style="rounded=1;arcSize=4;whiteSpace=wrap;html=1;fillColor=none;align=left;verticalAlign=top;spacingLeft=10;fontFamily=Times New Roman;fontSize={FS};" vertex="1" parent="1"><mxGeometry x="{x:.0f}" y="{y:.0f}" width="{W:.0f}" height="{H:.0f}" as="geometry"/></mxCell>')
    elif not getattr(g, 'noframe', False):
        cells.append(f'<mxCell id="{pid}-f" value="{escape("act " + name)}" style="shape=umlFrame;whiteSpace=wrap;html=1;width={tw_ + 10:.0f};height={th:.0f};fontFamily=Times New Roman;fontSize={FS};align=left;spacingLeft=6;verticalAlign=top;" vertex="1" parent="1"><mxGeometry x="{x:.0f}" y="{y:.0f}" width="{W:.0f}" height="{H:.0f}" as="geometry"/></mxCell>')
    for i, (lx, ly, lw_, lh_, nm) in enumerate(getattr(g, 'lanes', [])):
        cells.append(f'<mxCell id="{pid}-p{i}" value="{escape(nm)}" style="swimlane;html=1;startSize=34;fontStyle=1;fontFamily=Arial;fontSize={FS};" vertex="1" parent="1"><mxGeometry x="{lx:.1f}" y="{ly:.1f}" width="{lw_:.1f}" height="{lh_:.1f}" as="geometry"/></mxCell>')
    ids = []
    for i, (kind, x, y, w, h, text) in enumerate(g.nodes):
        cid = f'{pid}-n{i}'
        ids.append(cid)
        if kind == 'action':
            st = f'rounded=1;whiteSpace=wrap;html=1;arcSize=30;fontFamily=Times New Roman;fontSize={FS};'
            val = escape(text).replace('\n', '&lt;br&gt;')
        elif kind in ('decision', 'merge'):
            st, val = 'rhombus;whiteSpace=wrap;html=1;', ''
        elif kind == 'param':
            st, val = f'rounded=0;whiteSpace=wrap;html=1;fontFamily=Times New Roman;fontSize={FS};', escape(text)
        elif kind == 'initial':
            st, val = 'ellipse;html=1;fillColor=#000000;strokeColor=#000000;', ''
        else:
            st, val = 'ellipse;html=1;shape=endState;fillColor=#000000;strokeColor=#000000;', ''
        cells.append(f'<mxCell id="{cid}" value="{val}" style="{st}" vertex="1" parent="1"><mxGeometry x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" as="geometry"/></mxCell>')
    for i, (pts, arrow) in enumerate(g.edges):
        (sx, sy), (ex, ey) = pts[0], pts[-1]
        mid = ''.join(f'<mxPoint x="{a:.1f}" y="{b:.1f}"/>' for a, b in pts[1:-1])
        arr = 'endArrow=open;endSize=8;' if arrow else 'endArrow=none;'
        cells.append(f'<mxCell id="{pid}-e{i}" style="html=1;rounded=0;{arr}" edge="1" parent="1"><mxGeometry relative="1" as="geometry"><mxPoint x="{sx:.1f}" y="{sy:.1f}" as="sourcePoint"/><mxPoint x="{ex:.1f}" y="{ey:.1f}" as="targetPoint"/>' + (f'<Array as="points">{mid}</Array>' if mid else '') + '</mxGeometry></mxCell>')
    for i, (x, y, lines, anchor) in enumerate(g.labels):
        lh = FS + 2
        if anchor == 'lb':
            y = y - len(lines) * lh
        w = max(tw(l, FS - 1) for l in lines) + 6
        al = 'left'
        if anchor == 'r':
            y, x, al = y - len(lines) * lh / 2, x - w, 'right'
        val = escape('\n'.join(lines)).replace('\n', '&lt;br&gt;')
        cells.append(f'<mxCell id="{pid}-l{i}" value="{val}" style="text;html=1;align={al};verticalAlign=top;spacing=0;fontFamily=Times New Roman;fontSize={FS - 1};" vertex="1" parent="1"><mxGeometry x="{x:.1f}" y="{y:.1f}" width="{w:.0f}" height="{len(lines) * lh:.0f}" as="geometry"/></mxCell>')
    Wp, Hp = g.size
    return (f'<diagram name="{escape(name.split("(")[0])}" id="{pid}"><mxGraphModel dx="800" dy="700" grid="1" gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" fold="1" page="1" pageScale="1" pageWidth="{Wp:.0f}" pageHeight="{Hp:.0f}" math="0" shadow="0"><root>'
            + ''.join(cells) + '</root></mxGraphModel></diagram>')


def drawio_file(pages):
    return '<mxfile host="app.diagrams.net">' + ''.join(pages) + '</mxfile>'


# ------------------------------------------------------------------ văn bản thuật toán (cùng cây)
def low(s):
    """Viết thường chữ đầu nếu từ đầu là từ tiếng Việt thường (không phải tên định danh kiểu CamelCase)."""
    w = s.split(' ')[0] if s else ''
    if w and not any(c.isupper() for c in w[1:]):
        return s[:1].lower() + s[1:]
    return s


def _neg(n):
    return low(n.no)


def _flat(steps):
    """Mệnh đề chặn: If có nhánh Sai chỉ một bước trả về -> ('guard', If, ret) rồi nhánh Đúng ở cùng cấp."""
    out = []
    for n in steps:
        if isinstance(n, If) and n.then and len(n.else_) == 1 and isinstance(n.else_[0], R)                 and not (len(n.then) == 1 and isinstance(n.then[0], (A, R))):
            out.append(('guard', n, n.else_[0].text))
            out += _flat(n.then)
        else:
            out.append(n)
    return out


def to_text(steps, prefix='', indent='', start=0):
    """Giả mã đánh số, sinh từ cùng cây với activity diagram."""
    out, k = [], start
    single = lambda b: len(b) == 1 and isinstance(b[0], (A, R))
    for n in _flat(steps):
        k += 1
        num = f'{prefix}{k}'
        if isinstance(n, tuple):
            out.append(f'{indent}{num}. Nếu {_neg(n[1])}: {low(n[2])}.')
        elif isinstance(n, (A, R)):
            out.append(f'{indent}{num}. {n.text}.')
        elif isinstance(n, If):
            if not n.then and single(n.else_):
                out.append(f'{indent}{num}. Nếu {_neg(n)}: {low(n.else_[0].text)}.')
            elif not n.else_ and single(n.then):
                out.append(f'{indent}{num}. Nếu {low(n.yes)}: {low(n.then[0].text)}.')
            elif single(n.then) and single(n.else_):
                out.append(f'{indent}{num}. Nếu {low(n.yes)}: {low(n.then[0].text)}; ngược lại: {low(n.else_[0].text)}.')
            else:
                out.append(f'{indent}{num}. Nếu {low(n.yes)}:')
                out += to_text(n.then, num + '.', indent + '   ')
                if n.else_:
                    out.append(f'{indent}   Ngược lại:')
                    out += to_text(n.else_, num + '.', indent + '   ', start=len(_flat(n.then)))
        elif isinstance(n, Switch):
            if all(single(b) for _, b in n.cases):
                out.append(f'{indent}{num}. ' + '; '.join(f'nếu {low(gd)}: {low(b[0].text)}' for gd, b in n.cases)[:1].upper() + '; '.join(f'nếu {low(gd)}: {low(b[0].text)}' for gd, b in n.cases)[1:] + '.')
            else:
                start = 0
                for j, (gd, b) in enumerate(n.cases):
                    out.append(f'{indent}{num}. Nếu {low(gd)}:' if j == 0 else f'{indent}   Nếu {low(gd)}:')
                    out += to_text(b, num + '.', indent + '   ', start=start)
                    start += len(_flat(b))
        elif isinstance(n, Loop):
            out.append(f'{indent}{num}. Lặp khi {low(n.guard)}:')
            out += to_text(n.body, num + '.', indent + '   ')
    return out
