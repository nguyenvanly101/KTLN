"""Bố cục v3 (ký pháp UML: điều kiện canh gác ghi trên từng cạnh ra của nút quyết định, không dùng Đúng/Sai).
Dựa trên bố cục v2 của activity diagram: mỗi nút quyết định đúng một điều kiện (ghi bên trái, dạng câu hỏi),
nhánh [Đúng] đi xuống, [Sai] rẽ phải; nhánh cuối của một nhánh không tự nhập lại mà đi thẳng vào nút hợp
của khối bao ngoài, nên không còn hai nút hợp chồng nhau."""
import activity as act
from activity import A, R, If, Loop, Switch, wrap, tw, FS, GAP_Y, GAP_X, DIA, BOX_MAX

COND_MAX = 170
GW = tw('[Đúng]', FS - 1)
GMAX = 230


def gsize(text):
    lines = wrap('[' + text + ']', GMAX, FS - 1)
    return max(tw(l, FS - 1) for l in lines), len(lines) * (FS + 2)


class G(act.G):
    def guard(self, x, y, text, anchor='l'):
        self.labels.append((x, y, wrap('[' + text + ']', GMAX, FS - 1), anchor))

    def cond(self, x, y, text):
        self.labels.append((x, y, wrap(text, COND_MAX, FS - 1), 'r'))


def cond_size(text):
    lines = wrap(text, COND_MAX, FS - 1)
    return max(tw(l, FS - 1) for l in lines), len(lines) * (FS + 2)


def q(text):
    return text if text.endswith('?') else text + '?'


def is_term(n):
    """Hành động trả lỗi: nhánh kết thúc tại nút kết thúc riêng, không nhập lại luồng chính."""
    return isinstance(n, R) and (n.text.startswith('Trả lỗi') or n.text.startswith('Kết thúc'))


def term_else(n):
    return isinstance(n, If) and len(n.else_) == 1 and is_term(n.else_[0])


def core_right(items):
    """Bề rộng bên phải của phần luồng chính, không tính các nhánh lỗi (để nhánh lỗi xếp một cột, không lan dần sang phải)."""
    r = 0
    for n in items:
        if term_else(n):
            r = max(r, core_right(n.then), DIA + gsize(n.yes)[0] + 10, DIA + gsize(n.no)[0] + 16)
        else:
            r = max(r, lay(n)[1])
    return r


def lay_action(node):
    lines = wrap(node.text, BOX_MAX - 20)
    w = max(90, max(tw(l) for l in lines) + 24)
    h = len(lines) * (FS + 4) + 16
    term = is_term(node)
    H = h
    FX = 30   # nhánh kết thúc: nút kết thúc đặt bên phải hành động, không chiếm thêm chiều cao

    def emit(cx, y0, g):
        g.node('action', cx - w / 2, y0, w, h, '\n'.join(lines))
        if term and ONE_FINAL:          # một nút kết thúc: nhánh trả về dồn về nút hợp trước nút kết thúc
            g.terms.append((cx + w / 2, y0 + h / 2))
            return (cx, y0), []
        if term:
            g.node('final', cx + w / 2 + FX, y0 + h / 2 - 12, 24, 24)
            g.edge([(cx + w / 2, y0 + h / 2), (cx + w / 2 + FX, y0 + h / 2)])
            return (cx, y0), []
        return (cx, y0), [[(cx, y0 + h)]]
    return w / 2, w / 2 + ((10 if ONE_FINAL else FX + 24) if term else 0), H, emit


def connect_all(g, exits, top):
    """Nối mọi lối ra vào đỉnh khối sau như lưu đồ: các nhánh gặp nhau ngay trên khối, không vẽ nút hợp."""
    tx, ty = top
    jy = ty - GAP_Y / 2
    main = [e for e in exits if abs(e[-1][0] - tx) < 0.5]
    side = [e for e in exits if abs(e[-1][0] - tx) >= 0.5]
    if main:
        g.edge(main[0] + [top])
    else:
        g.edge([(tx, jy), top])
    for e in side:
        x = e[-1][0]
        g.edge(e + [(x, jy), (tx, jy)], arrow=False)


def connect(g, path, top):
    """Nối lối ra tới đỉnh khối sau; lệch trục thì đi xuống rồi sang ngang."""
    (x, y), (tx, ty) = path[-1], top
    if abs(x - tx) < 0.5:
        g.edge(path + [top])
    else:
        my = ty - GAP_Y / 2
        g.edge(path + [(x, my), (tx, my), top])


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
            if exits:
                connect_all(g, exits, top)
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
    if is_term(last):
        return 0
    if isinstance(last, If):
        n = n_exits(last.then) + n_exits(last.else_)
        return n if open_end else min(n, 1)
    if isinstance(last, Switch):
        return min(1, sum(n_exits(b) for _, b in last.cases))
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
    yw, yh = gsize(node.yes)
    nw, nh = gsize(node.no)
    t_right = max((core_right(node.then) if term_else(node) else T[1]) if T else 0, yw + 10)
    off = max(t_right + GAP_X + (E[0] if E else 0), DIA + nw + 16 + (E[0] if E else 0))
    L = max(T[0] if T else 0, DIA)
    Rr = off + (E[1] if E else 4)
    top_gap = max(GAP_Y, yh + 8)
    body_h = max(T[2] if T else 0, E[2] if E else 0)
    cnt = n_exits(node.then) + n_exits(node.else_)
    need_merge = MERGE and cnt >= 2   # UML: các nhánh gặp lại nhau ở nút hợp
    mh = merge_half(cnt - 1)
    H = 2 * DIA + top_gap + body_h + (GAP_Y + 2 * mh if need_merge else 0)

    def emit(cx, y0, g):
        g.node('decision', cx - DIA, y0, 2 * DIA, 2 * DIA)
        yb = y0 + 2 * DIA + top_gap
        exits = []
        if T:
            t_top, t_ex = T[3](cx, yb, g)
            g.edge([(cx, y0 + 2 * DIA), t_top])
            exits += t_ex
        else:
            exits.append([(cx, y0 + 2 * DIA)])
        g.guard(cx + 5, y0 + 2 * DIA + 2, node.yes)
        ex = cx + off
        if E:
            e_top, e_ex = E[3](ex, yb, g)
            g.edge([(cx + DIA, y0 + DIA), (ex, y0 + DIA), e_top])
            exits += e_ex
        else:
            exits.append([(cx + DIA, y0 + DIA), (ex, y0 + DIA)])
        g.guard(cx + DIA + 6, y0 + DIA - 3, node.no, 'lb')
        if not need_merge:
            return (cx, y0), exits
        my = yb + body_h + GAP_Y
        mw = max(DIA, mh * 0.7)
        g.node('merge', cx - mw, my, 2 * mw, 2 * mh)
        join(g, exits, cx, my, mh)
        return (cx, y0), [[(cx, my + 2 * mh)]]
    return L, Rr, H, emit


def lay_loop(node):
    B = lay_seq(node.body)
    gw, gh = gsize(node.guard)
    dw, dh = gsize(node.done)
    L = max(B[0], DIA) + GAP_X
    off = max(B[1], DIA + gw + 8, DIA + dw + 16) + GAP_X
    Rr = off + 4
    H = 2 * DIA + GAP_Y + 2 * DIA + GAP_Y + B[2] + GAP_Y

    def emit(cx, y0, g):
        g.node('merge', cx - DIA, y0, 2 * DIA, 2 * DIA)
        dy = y0 + 2 * DIA + GAP_Y
        g.node('decision', cx - DIA, dy, 2 * DIA, 2 * DIA)
        g.edge([(cx, y0 + 2 * DIA), (cx, dy)])
        yb = dy + 2 * DIA + GAP_Y
        b_top, b_ex = B[3](cx, yb, g)
        g.edge([(cx, dy + 2 * DIA), b_top])
        g.guard(cx + 5, dy + 2 * DIA + 2, node.guard)
        lx = cx - L
        by = max(e[-1][1] for e in b_ex) + GAP_Y / 2
        g.edge(b_ex[0] + [(b_ex[0][-1][0], by), (lx, by), (lx, y0 + DIA), (cx - DIA, y0 + DIA)])
        for e in b_ex[1:]:            # các nhánh khác trong thân lặp cùng quay về đầu vòng lặp
            g.edge(e + [(e[-1][0], by), (lx, by)], arrow=False)
        bottom = y0 + H
        ex = cx + off
        g.guard(cx + DIA + 6, dy + DIA - 3, node.done, 'lb')
        return (cx, y0), [[(cx + DIA, dy + DIA), (ex, dy + DIA), (ex, bottom - 8), (cx, bottom - 8), (cx, bottom)]]
    return L, Rr, H, emit


def lay_switch(node):
    assert len(node.cases) == 3
    B = [lay_seq(st, False) for _, st in node.cases]
    gs = [gsize(gd) for gd, _ in node.cases]
    offL = max(B[0][1] + GAP_X + B[1][0], DIA + gs[0][0] + 16)
    offR = max(B[1][1] + GAP_X + B[2][0], DIA + gs[2][0] + 16)
    L = offL + B[0][0]
    Rr = offR + B[2][1]
    top_gap = GAP_Y + max(g[1] for g in gs)
    body_h = max(b[2] for b in B)
    H = 2 * DIA + top_gap + body_h + GAP_Y + 2 * DIA

    def emit(cx, y0, g):
        g.node('decision', cx - DIA, y0, 2 * DIA, 2 * DIA)
        yb = y0 + 2 * DIA + top_gap
        my = yb + body_h + GAP_Y
        g.node('merge', cx - DIA, my, 2 * DIA, 2 * DIA)
        xs = [cx - offL, cx, cx + offR]
        for k, (x, b) in enumerate(zip(xs, B)):
            top, ex = b[3](x, yb, g)
            if k == 0:
                g.edge([(cx - DIA, y0 + DIA), (x, y0 + DIA), top])
                g.guard(cx - DIA - 6 - gs[0][0], y0 + DIA - 3, node.cases[0][0], 'lb')
                if ex:
                    g.edge(ex[0] + [(x, my + DIA), (cx - DIA, my + DIA)])
            elif k == 1:
                g.edge([(cx, y0 + 2 * DIA), top])
                g.guard(cx + 5, y0 + 2 * DIA + 2, node.cases[1][0])
                if ex:
                    g.edge(ex[0] + [(cx, my)])
            else:
                g.edge([(cx + DIA, y0 + DIA), (x, y0 + DIA), top])
                g.guard(cx + DIA + 6, y0 + DIA - 3, node.cases[2][0], 'lb')
                if ex:
                    g.edge(ex[0] + [(x, my + DIA), (cx + DIA, my + DIA)])
        return (cx, y0), [[(cx, my + 2 * DIA)]]
    return L, Rr, H, emit


def lay(n, open_end=False):
    if isinstance(n, Switch):
        return lay_switch(n)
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
    if exits:
        fy = max(e[-1][1] for e in exits) + GAP_Y
        g.node('final', cx - 12, fy, 24, 24)
        connect_all(g, exits, (cx, fy))
        H = fy + 24 + 6
    else:
        H = max(n[2] + n[4] for n in g.nodes) - 20 + 6
    g.frame = (20, 20, W, H, tl, title_w, title_h)
    g.size = (W + 40, H + 40)
    return g


# ------------------------------------------------------------------ activity có làn (swimlane)
LANE_PAD = 24
HEAD_H = 34
ONE_FINAL = False   # một nút kết thúc duy nhất (UML gọn)
FINAL_DIRECT = False   # một nút kết thúc, nhánh trả về nối thẳng vào nút kết thúc
MERGE = False   # bật khi vẽ theo chuẩn UML (nút hợp ở chỗ các nhánh gặp lại)


def _n_term(n):
    if isinstance(n, R):
        return 1 if is_term(n) else 0
    if isinstance(n, If):
        return sum(_n_term(x) for x in n.then + n.else_)
    if isinstance(n, Loop):
        return sum(_n_term(x) for x in n.body)
    if isinstance(n, Switch):
        return sum(_n_term(x) for _, b in n.cases for x in b)
    return 0


def build_lanes(title, lanes, items, frame=True, params=None):
    """lanes: tên các làn (trái → phải); items: [(chỉ số làn, nút)] theo thứ tự luồng.
    Mỗi nút cấp trên cùng nằm trong làn của nó; nhánh, vòng lặp nằm cùng làn với nút chứa.
    params: tham số vào, vẽ thành nút tham số trên viền trái activity (thay nút đầu).
    ONE_FINAL: mọi nhánh trả về gặp nhau ở một nút hợp rồi tới một nút kết thúc duy nhất."""
    if ONE_FINAL and isinstance(items[-1][1], R):      # trả về cuối luồng chính đi thẳng xuống
        items = items[:-1] + [(items[-1][0], A(items[-1][1].text))]
    blocks = [(k, lay(n)) for k, n in items]
    nterm = [sum(_n_term(n) for k, n in items if k == i) for i in range(len(lanes))]
    hw = [tw(nm) + 2 * LANE_PAD for nm in lanes]
    Ls = [max([b[0] for k, b in blocks if k == i] + [60]) for i in range(len(lanes))]
    Rs = [max([b[1] for k, b in blocks if k == i] + [60]) + (14 * nterm[i] + 16 if nterm[i] else 0)
          for i in range(len(lanes))]
    widths = [max(hw[i], Ls[i] + Rs[i] + 2 * LANE_PAD) for i in range(len(lanes))]
    g = G()
    g.terms = []
    uml = frame == 'uml'
    tl = wrap(title if uml else 'act ' + title, 700)
    title_w = max(tw(l) for l in tl) + 30
    title_h = len(tl) * (FS + 4) + 10
    x0 = 30 if uml else 20
    lx, cxs = x0, []
    for i, w in enumerate(widths):
        extra = (w - (Ls[i] + Rs[i])) / 2
        cxs.append(lx + extra + Ls[i])
        lx += w
    W = max(lx - x0, title_w + 20)
    if W > lx - x0:                     # khung rộng hơn tổng làn: giãn làn cuối
        widths[-1] += W - (lx - x0)
    if uml:
        W += 20
    lane_top = 20 + title_h + 10 if frame else 20
    y = lane_top + HEAD_H + 24
    first = items[0][0]
    if params:
        exits = []
        for k, pm in enumerate(params):
            bw = tw(pm) + 16
            py = y + k * 36
            g.node('param', 20 - bw / 2, py, bw, 26, pm)
            if k == 0:
                exits = [[(20 + bw / 2, py + 13), (cxs[first], py + 13)]]
            else:
                g.edge([(20 + bw / 2, py + 13), (cxs[first], py + 13)], arrow=False)
        y += 36 * (len(params) - 1) + 26 + GAP_Y
    else:
        g.node('initial', cxs[first] - 11, y, 22, 22)
        exits = [[(cxs[first], y + 22)]]
        y += 22 + GAP_Y
    for k, b in blocks:
        top, ex = b[3](cxs[k], y, g)
        connect_all(g, exits, top)
        exits = ex
        y += b[2] + GAP_Y
    last = items[-1][0]
    cx = cxs[last]
    if FINAL_DIRECT and (g.terms or len(exits) > 1):   # một nút kết thúc, các nhánh đi thẳng vào (không nút hợp)
        y += 6
        g.node('final', cx - 12, y, 24, 24)
        if exits:
            connect_all(g, exits, (cx, y))
        terms = sorted(g.terms, key=lambda t: t[1])
        base = max([t[0] for t in terms] + [cx + 12]) + 16
        n = len(terms)
        for k, (tx, ty) in enumerate(terms):
            gx = base + (n - 1 - k) * 14
            g.edge([(tx, ty), (gx, ty), (gx, y + 12), (cx + 12, y + 12)])
        y += 24
    elif g.terms or len(exits) > 1:
        g.node('merge', cx - DIA, y, 2 * DIA, 2 * DIA)
        if exits:
            connect_all(g, exits, (cx, y))
        terms = sorted(g.terms, key=lambda t: t[1])
        base = max([t[0] for t in terms] + [cx + DIA]) + 16
        n = len(terms)
        for k, (tx, ty) in enumerate(terms):
            gx = base + (n - 1 - k) * 14
            g.edge([(tx, ty), (gx, ty), (gx, y + DIA), (cx + DIA, y + DIA)])
        g.edge([(cx, y + 2 * DIA), (cx, y + 2 * DIA + GAP_Y)])
        y += 2 * DIA + GAP_Y
        g.node('final', cx - 12, y, 24, 24)
        y += 24
    elif exits:
        g.node('final', cx - 12, y, 24, 24)
        connect_all(g, exits, (cx, y))
        y += 24
    H = y + 24 - 20 + (10 if uml else 0)
    g.noframe = not frame
    g.uml = uml
    g.lanes = []
    lx = x0
    for nm, w in zip(lanes, widths):
        g.lanes.append((lx, lane_top, w, H + 20 - lane_top - (10 if uml else 0), nm))
        lx += w
    g.frame = (20, 20, W, H, tl, title_w, title_h)
    g.size = (W + 40, H + 40)
    pad = max([tw(pm) / 2 + 8 for pm in (params or [])] + [0]) - 10   # chừa chỗ cho nút tham số nằm trên viền trái
    if pad > 0:
        g.nodes = [(k, x + pad, y_, w, h, t) for k, x, y_, w, h, t in g.nodes]
        g.edges = [([(a + pad, b) for a, b in pts], ar) for pts, ar in g.edges]
        g.labels = [(x + pad, y_, ls, an) for x, y_, ls, an in g.labels]
        g.lanes = [(x + pad, y_, w, h, nm) for x, y_, w, h, nm in g.lanes]
        g.frame = (20 + pad, 20, W, H, tl, title_w, title_h)
        g.size = (W + 40 + pad, H + 40)
    return g
