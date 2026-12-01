"""Bố cục v2 của activity diagram: mỗi nút quyết định đúng một điều kiện (ghi bên trái, dạng câu hỏi),
nhánh [Đúng] đi xuống, [Sai] rẽ phải; nhánh cuối của một nhánh không tự nhập lại mà đi thẳng vào nút hợp
của khối bao ngoài, nên không còn hai nút hợp chồng nhau."""
import activity as act
from activity import A, R, If, Loop, wrap, tw, FS, GAP_Y, GAP_X, DIA, BOX_MAX

COND_MAX = 170
GW = tw('[Đúng]', FS - 1)


class G(act.G):
    def guard(self, x, y, text, anchor='l'):
        self.labels.append((x, y, ['[' + text + ']'], anchor))

    def cond(self, x, y, text):
        self.labels.append((x, y, wrap(text, COND_MAX, FS - 1), 'r'))


def cond_size(text):
    lines = wrap(text, COND_MAX, FS - 1)
    return max(tw(l, FS - 1) for l in lines), len(lines) * (FS + 2)


def q(text):
    return text if text.endswith('?') else text + '?'


def lay_action(node):
    lines = wrap(node.text, BOX_MAX - 20)
    w = max(90, max(tw(l) for l in lines) + 24)
    h = len(lines) * (FS + 4) + 16

    def emit(cx, y0, g):
        g.node('action', cx - w / 2, y0, w, h, '\n'.join(lines))
        return (cx, y0), [[(cx, y0 + h)]]
    return w / 2, w / 2, h, emit


def lay_seq(items, open_end=False):
    blocks = [lay(n, open_end and i == len(items) - 1) for i, n in enumerate(items)]
    if not blocks:
        return None
    L = max(b[0] for b in blocks)
    Rr = max(b[1] for b in blocks)
    H = sum(b[2] for b in blocks) + GAP_Y * (len(blocks) - 1)

    def emit(cx, y0, g):
        y, first, exits = y0, None, None
        for b in blocks:
            top, ex = b[3](cx, y, g)
            if exits is not None:
                g.edge(exits[0] + [top])
            first = first or top
            exits = ex
            y += b[2] + GAP_Y
        return first, exits
    return L, Rr, H, emit


def n_exits(items, open_end=True):
    """Số lối ra để hở của một dãy (để biết nút hợp phải cao bao nhiêu)."""
    if not items:
        return 1
    last = items[-1]
    if open_end and isinstance(last, If):
        return n_exits(last.then) + n_exits(last.else_)
    return 1


def merge_half(n_side):
    return max(DIA, 9 * (n_side + 1))


def join(g, exits, cx, my, mh):
    """Lối trên trục vào đỉnh nút hợp; lối bên phải vào cạnh phải, cách đều nhau, lối càng xa trục vào càng thấp."""
    axis = [e for e in exits if abs(e[-1][0] - cx) < 0.5]
    side = sorted([e for e in exits if abs(e[-1][0] - cx) >= 0.5], key=lambda e: e[-1][0])
    for e in axis:
        g.edge(e + [(cx, my)])
    n = len(side)
    for k, e in enumerate(side):
        py = my + 2 * mh * (k + 1) / (n + 1) if n > 1 else my + mh
        mw = max(DIA, mh * 0.7)
        px = cx + mw * (1 - abs(py - (my + mh)) / mh)
        g.edge(e + [(e[-1][0], py), (px, py)])


def lay_if(node, open_end=False):
    T = lay_seq(node.then, True)
    E = lay_seq(node.else_, True)
    cw, ch = cond_size(q(node.yes))
    t_right = max(T[1] if T else 0, DIA + GW + 8)
    off = max(t_right + GAP_X + (E[0] if E else 0), DIA + GW + 24 + (E[0] if E else 0))
    L = max(T[0] if T else 0, DIA + 10 + cw)
    Rr = off + (E[1] if E else 4)
    top_gap = max(GAP_Y, ch / 2 - DIA + 8)
    body_h = max(T[2] if T else 0, E[2] if E else 0)
    mh = merge_half(n_exits(node.then) + n_exits(node.else_) - (1 if node.then else 0))
    H = 2 * DIA + top_gap + body_h + (0 if open_end else GAP_Y + 2 * mh)

    def emit(cx, y0, g):
        g.node('decision', cx - DIA, y0, 2 * DIA, 2 * DIA)
        g.cond(cx - DIA - 8, y0 + DIA, q(node.yes))
        yb = y0 + 2 * DIA + top_gap
        exits = []
        if T:
            t_top, t_ex = T[3](cx, yb, g)
            g.edge([(cx, y0 + 2 * DIA), t_top])
            exits += t_ex
        else:
            exits.append([(cx, y0 + 2 * DIA)])
        g.guard(cx + 5, y0 + 2 * DIA + 2, 'Đúng')
        ex = cx + off
        if E:
            e_top, e_ex = E[3](ex, yb, g)
            g.edge([(cx + DIA, y0 + DIA), (ex, y0 + DIA), e_top])
            exits += e_ex
        else:
            exits.append([(cx + DIA, y0 + DIA), (ex, y0 + DIA)])
        g.guard(cx + DIA + 6, y0 + DIA - 3, 'Sai', 'lb')
        if open_end:
            return (cx, y0), exits
        my = yb + body_h + GAP_Y
        mw = max(DIA, mh * 0.7)
        g.node('merge', cx - mw, my, 2 * mw, 2 * mh)
        join(g, exits, cx, my, mh)
        return (cx, y0), [[(cx, my + 2 * mh)]]
    return L, Rr, H, emit


def lay_loop(node):
    B = lay_seq(node.body)
    cw, ch = cond_size(q(node.guard))
    L = max(B[0], DIA + 10 + cw) + GAP_X
    off = max(B[1], DIA + GW + 8) + GAP_X
    Rr = off + 4
    H = 2 * DIA + GAP_Y + 2 * DIA + GAP_Y + B[2] + GAP_Y

    def emit(cx, y0, g):
        g.node('merge', cx - DIA, y0, 2 * DIA, 2 * DIA)
        dy = y0 + 2 * DIA + GAP_Y
        g.node('decision', cx - DIA, dy, 2 * DIA, 2 * DIA)
        g.cond(cx - DIA - 8, dy + DIA, q(node.guard))
        g.edge([(cx, y0 + 2 * DIA), (cx, dy)])
        yb = dy + 2 * DIA + GAP_Y
        b_top, b_ex = B[3](cx, yb, g)
        g.edge([(cx, dy + 2 * DIA), b_top])
        g.guard(cx + 5, dy + 2 * DIA + 2, 'Đúng')
        lx = cx - L
        by = b_ex[0][-1][1] + GAP_Y / 2
        g.edge(b_ex[0] + [(cx, by), (lx, by), (lx, y0 + DIA), (cx - DIA, y0 + DIA)])
        bottom = y0 + H
        ex = cx + off
        g.guard(cx + DIA + 6, dy + DIA - 3, 'Sai', 'lb')
        return (cx, y0), [[(cx + DIA, dy + DIA), (ex, dy + DIA), (ex, bottom - 8), (cx, bottom - 8), (cx, bottom)]]
    return L, Rr, H, emit


def lay(n, open_end=False):
    if isinstance(n, (A, R)):
        return lay_action(n)
    if isinstance(n, If):
        return lay_if(n, open_end)
    if isinstance(n, Loop):
        return lay_loop(n)
    raise TypeError(n)


def build(title, steps):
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
    top, exits = body[3](cx, y + 22 + GAP_Y, g)
    g.edge([(cx, y + 22), top])
    assert len(exits) == 1, title
    fy = exits[0][-1][1] + GAP_Y
    g.node('final', cx - 12, fy, 24, 24)
    g.edge(exits[0] + [(cx, fy)])
    H = fy + 24 + 6
    g.frame = (20, 20, W, H, tl, title_w, title_h)
    g.size = (W + 40, H + 40)
    return g
