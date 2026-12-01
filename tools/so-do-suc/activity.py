"""Sơ đồ activity (swimlane) cho đặc tả SUC: đọc DSL, xếp hàng, đi đường nối vuông góc tránh nút, vẽ bằng Canvas.

DSL (mỗi dòng một nút):
    [~|+]id LANE[col] kind [văn bản] [> đích [điều kiện]; đích [điều kiện] ...]
    kind: s (bắt đầu) | e (kết thúc) | a (hành động) | d (quyết định) | m (gộp)
    ~  : cùng hàng với dòng trước, không là đích mặc định của dòng trước
    +  : hàng mới, không là đích mặc định của dòng trước
    Không có '>' thì nối tới dòng kế tiếp không có tiền tố ~ / +.
Dòng đầu tệp: "# UCxx – Tên", dòng "lanes: K=Tên | S=Hệ thống | ..."
"""
import re
from canvas import Canvas, wrap, text_w

COLW = 250          # độ rộng một cột con trong làn
ACT_W = 176
CORR = 30           # vùng hành lang hai bên mỗi làn
HEAD = 34           # tiêu đề làn
FS = 11             # cỡ chữ nút
GS = 10             # cỡ chữ điều kiện
SLOT = 9


class Node:
    def __init__(self, nid, lane, col, kind, text, edges, row):
        self.id, self.lane, self.col, self.kind, self.text = nid, lane, col, kind, text
        self.edges, self.row = edges, row
        self.lines = []
        if kind == 'a':
            self.lines = wrap(text, ACT_W - 14, FS)
            self.w, self.h = ACT_W, max(34, len(self.lines) * 13.5 + 14)
        elif kind == 'd':
            self.lines = wrap(text, 100, GS) if text else []
            if self.lines:
                tw = max(text_w(l, GS) for l in self.lines)
                self.w, self.h = max(90, tw * 1.4 + 28), len(self.lines) * 12.5 + 32
            else:
                self.w = self.h = 28
        elif kind == 'm':
            self.w = self.h = 26
        elif kind == 's':
            self.w = self.h = 20
        elif kind == 'e':
            self.w = self.h = 24


def parse(path):
    raw = [l.rstrip() for l in open(path, encoding='utf-8')]
    title, lanes, nodes = '', [], []
    row = -1
    pending_default = None
    for l in raw:
        if not l.strip() or l.lstrip().startswith('//'):
            continue
        if l.startswith('#'):
            title = l[1:].strip()
            continue
        if l.startswith('lanes:'):
            for part in l[6:].split('|'):
                k, v = part.split('=', 1)
                lanes.append((k.strip(), v.strip()))
            continue
        pre = ''
        if l[0] in '~+':
            pre, l = l[0], l[1:]
        body, _, etxt = l.partition(' > ')
        m = re.match(r'(\S+)\s+([A-Z]+)(\d*)\s+([seadm])\s*(.*)$', body)
        if not m:
            raise ValueError(f'{path}: dòng lỗi: {l}')
        nid, lane, col, kind, text = m.group(1), m.group(2), int(m.group(3) or 0), m.group(4), m.group(5).strip()
        edges = None
        if etxt:
            edges = []
            for part in etxt.split(';'):
                part = part.strip()
                mm = re.match(r'(\S+)\s*(?:\[(.*)\])?$', part)
                edges.append((mm.group(1), mm.group(2) or ''))
        if pre != '~':
            row += 1
        n = Node(nid, lane, col, kind, text, edges, row)
        if pending_default is not None and pre == '':
            pending_default.edges = [(nid, '')]
            pending_default.implicit = True
            pending_default = None
        if n.edges is None:
            n.edges = []
            if kind != 'e':
                if pending_default is not None:
                    raise ValueError(f'{path}: {pending_default.id} và {nid} cùng chờ đích mặc định')
                pending_default = n
        nodes.append(n)
    if pending_default is not None:
        raise ValueError(f'{path}: nút {pending_default.id} không có đích')
    return title, lanes, nodes


class Layout:
    def __init__(self, title, lanes, nodes):
        self.title, self.lanes, self.nodes = title, lanes, nodes
        self.by = {n.id: n for n in nodes}
        for n in nodes:
            for t, _ in n.edges:
                if t not in self.by:
                    raise ValueError(f'{title}: {n.id} -> {t} không tồn tại')
        # cột ngang
        self.lane_x = {}
        x = 0
        for k, _ in lanes:
            ncol = max([n.col for n in nodes if n.lane == k] + [0]) + 1
            self.lane_x[k] = (x, x + 2 * CORR + ncol * COLW, ncol)
            x += 2 * CORR + ncol * COLW
        # hành lang riêng ở lề phải cho các đường quay lại (mỗi đường một rãnh, đường dài nằm ngoài)
        backs = []
        for n in nodes:
            for i, (t, g) in enumerate(n.edges):
                tn = self.by[t]
                if tn.row < n.row:
                    backs.append((n.row - tn.row, n.id, t, i))
        backs.sort()
        last = lanes[-1][0]
        lx0, lx1, lnc = self.lane_x[last]
        self.back_x = {}
        for j, (_, sid, tid, i) in enumerate(backs):
            self.back_x[(sid, tid, i)] = lx1 + 12 + j * 11
        if backs:
            self.lane_x[last] = (lx0, lx1 + 24 + len(backs) * 11, lnc)
            x = self.lane_x[last][1]
        self.W = x
        for n in nodes:
            x0 = self.lane_x[n.lane][0]
            n.cx = x0 + CORR + n.col * COLW + COLW / 2
        self.R = max(n.row for n in nodes) + 1
        self.rows = [[n for n in nodes if n.row == r] for r in range(self.R)]
        # các x có thể dùng cho đoạn dọc
        xs = set()
        for k, (x0, x1, ncol) in self.lane_x.items():
            for i in range(1, 4):
                xs.add(x0 + i * 8)
                xs.add(x1 - i * 8)
            for c in range(ncol):
                xs.add(x0 + CORR + c * COLW + COLW / 2)
                if c > 0:
                    xs.add(x0 + CORR + c * COLW)
        self.cand_x = sorted(xs)
        self.vsegs = []       # (x, k0, k1, target)
        self.hrow = []        # (row, xa, xb)
        self.gap_slots = {}   # gap -> list of (slot, xa, xb)
        self.routes = []

    # khóa dọc trừu tượng
    @staticmethod
    def k_gap(g):
        return 2 * g

    @staticmethod
    def k_top(r):
        return 2 * r + 0.5

    @staticmethod
    def k_mid(r):
        return 2 * r + 1

    @staticmethod
    def k_bot(r):
        return 2 * r + 1.5

    def v_free(self, x, k0, k1, tgt, ignore=(), strict=True):
        lo, hi = min(k0, k1), max(k0, k1)
        if hi - lo < 1e-6:
            return True
        for n in self.nodes:
            if n.id in ignore:
                continue
            nlo, nhi = 2 * n.row + 0.5, 2 * n.row + 1.5
            if nlo < hi - 1e-6 and nhi > lo + 1e-6 and n.cx - n.w / 2 - 6 < x < n.cx + n.w / 2 + 6:
                return False
        if not strict:
            return True
        elo, ehi = lo - 0.45, hi + 0.45     # đoạn chạm khe chiếm cả bề dày khe
        for (vx, a, b, t) in self.vsegs:
            if abs(vx - x) < 5 and a - 0.45 < ehi and b + 0.45 > elo and t != tgt:
                return False
        return True

    def h_row_free(self, r, xa, xb, ignore):
        lo, hi = min(xa, xb), max(xa, xb)
        for n in self.rows[r]:
            if n.id in ignore:
                continue
            if n.cx + n.w / 2 + 4 > lo and n.cx - n.w / 2 - 4 < hi:
                return False
        for (rr, a, b) in self.hrow:
            if rr == r and a < hi and b > lo:
                return False
        return True

    def take_slot(self, g, xa, xb, commit, tgt=None):
        lo, hi = min(xa, xb) - 6, max(xa, xb) + 6
        used = self.gap_slots.setdefault(g, [])
        # cùng đích ở khe ngay trên đích: dùng chung một đường
        for (us, a, b, t) in used:
            if tgt is not None and t == tgt and g == self.by[tgt].row:
                if commit:
                    used.append((us, lo, hi, tgt))
                return us
        s = 0
        while any(us == s and a < hi and b > lo for (us, a, b, t) in used):
            s += 1
        if commit:
            used.append((s, lo, hi, tgt))
        return s

    def build(self, src, tgt, port, xv, entry='top'):
        """trả về danh sách điểm (x, ('k', key) | ('g', gap)) hoặc None"""
        s, t = src, tgt
        fwd = t.row > s.row
        if t.row == s.row:
            if port == 'r' and t.cx > s.cx:
                return [(s.cx + s.w / 2, ('row', s.row, 'mid')), (t.cx - t.w / 2, ('row', t.row, 'mid'))]
            if port == 'l' and t.cx < s.cx:
                return [(s.cx - s.w / 2, ('row', s.row, 'mid')), (t.cx + t.w / 2, ('row', t.row, 'mid'))]
            return None
        tx = t.cx
        P = []
        if entry == 'side':
            if xv is None or abs(xv - tx) < t.w / 2 + 6:
                return None
            tside = tx - t.w / 2 if xv < tx else tx + t.w / 2
            if port == 'b':
                P = [(s.cx, ('row', s.row, 'bot')), (s.cx, ('gap', s.row + 1)), (xv, ('gap', s.row + 1)),
                     (xv, ('row', t.row, 'mid')), (tside, ('row', t.row, 'mid'))]
                if t.row == s.row + 1 or t.row < s.row:
                    pass
            else:
                sx = s.cx + (s.w / 2 if port == 'r' else -s.w / 2)
                if port == 'r' and xv <= sx + 4 or port == 'l' and xv >= sx - 4:
                    return None
                P = [(sx, ('row', s.row, 'mid')), (xv, ('row', s.row, 'mid')), (xv, ('row', t.row, 'mid')),
                     (tside, ('row', t.row, 'mid'))]
            Q = []
            for p in P:
                if Q and abs(Q[-1][0] - p[0]) < 0.5 and Q[-1][1] == p[1]:
                    continue
                Q.append(p)
            return Q
        if port == 'b':
            P.append((s.cx, ('row', s.row, 'bot')))
            g1 = s.row + 1
            g2 = t.row
            if fwd and g1 == g2:
                P += [(s.cx, ('gap', g1)), (tx, ('gap', g1))]
            else:
                if xv is None:
                    return None
                P += [(s.cx, ('gap', g1)), (xv, ('gap', g1)), (xv, ('gap', g2)), (tx, ('gap', g2))]
        else:
            sx = s.cx + (s.w / 2 if port == 'r' else -s.w / 2)
            if xv is None:
                return None
            if port == 'r' and xv <= sx + 4:
                return None
            if port == 'l' and xv >= sx - 4:
                return None
            P.append((sx, ('row', s.row, 'mid')))
            P += [(xv, ('row', s.row, 'mid')), (xv, ('gap', t.row)), (tx, ('gap', t.row))]
        P.append((tx, ('row', t.row, 'top')))
        # bỏ điểm trùng liên tiếp
        Q = []
        for p in P:
            if Q and abs(Q[-1][0] - p[0]) < 0.5 and Q[-1][1] == p[1]:
                continue
            Q.append(p)
        return Q

    def key(self, yk):
        if yk[0] == 'gap':
            return self.k_gap(yk[1])
        r, w = yk[1], yk[2]
        return {'top': self.k_top(r), 'mid': self.k_mid(r), 'bot': self.k_bot(r)}[w]

    def check(self, P, src, tgt, strict=True):
        for (a, b) in zip(P, P[1:]):
            if abs(a[0] - b[0]) < 0.5:          # dọc
                if not self.v_free(a[0], self.key(a[1]), self.key(b[1]), tgt.id, strict=strict):
                    return False
            else:                                # ngang
                if a[1][0] == 'row':
                    if not self.h_row_free(a[1][1], a[0], b[0], (src.id, tgt.id)):
                        return False
        return True

    def cost(self, P):
        L, bends = 0, len(P) - 2
        for (a, b) in zip(P, P[1:]):
            L += abs(a[0] - b[0]) + abs(self.key(a[1]) - self.key(b[1])) * 45
        return L + bends * 60

    def commit(self, P, src, tgt, guard, port):
        slots = {}
        for (a, b) in zip(P, P[1:]):
            if abs(a[0] - b[0]) < 0.5:
                self.vsegs.append((a[0], min(self.key(a[1]), self.key(b[1])), max(self.key(a[1]), self.key(b[1])), tgt.id))
            elif a[1][0] == 'gap':
                g = a[1][1]
                slots[(g, a[0], b[0])] = self.take_slot(g, a[0], b[0], True, tgt.id)
            else:
                self.hrow.append((a[1][1], min(a[0], b[0]), max(a[0], b[0])))
        self.routes.append((P, slots, guard, port, src, tgt))

    def above_unrelated(self, s, t):
        for u in self.nodes:
            if u.row == t.row - 1 and abs(u.cx - t.cx) < 1 and u is not s:
                if not any(tt == t.id for tt, _ in u.edges):
                    return True
        return False

    def main_edge(self, s):
        """nhánh có đích thẳng bên dưới (gần nhất) giữ lối ra phía dưới"""
        best = None
        for i, (t, g) in enumerate(s.edges):
            tn = self.by[t]
            if tn.row > s.row and abs(tn.cx - s.cx) < 1:
                if best is None or tn.row < self.by[s.edges[best][0]].row:
                    best = i
        return best

    def route_all(self):
        edges = []
        for n in self.nodes:
            for i, (t, g) in enumerate(n.edges):
                edges.append((n, self.by[t], g, i))
        # cạnh ngắn, đi xuống trước
        def order(e):
            s, t, g, i = e
            back = t.row < s.row
            return (back, abs(t.row - s.row), abs(t.cx - s.cx))
        edges.sort(key=order)
        used_ports = {}
        for s, t, g, i in edges:
            best = None
            for strict in (True, False):
                ports = ['b', 'r', 'l'] if s.kind in ('a', 'm') else (['b'] if s.kind != 'd' else [p for p in ('b', 'r', 'l') if p not in used_ports.get(s.id, ())])
                if s.kind == 'd':
                    mi = self.main_edge(s)
                    if mi is not None and i != mi and 'b' in ports:
                        ports.remove('b')
                    if i == mi:
                        ports = ['b']
                bx = self.back_x.get((s.id, t.id, i))
                for port in ports:
                    xs = [None] if port == 'b' and t.row == s.row + 1 else []
                    xs += [bx] if (bx is not None and strict) else [t.cx, s.cx] + self.cand_x
                    for xv in xs:
                      for entry in ('top', 'side'):
                        if entry == 'side' and (t.kind in ('m', 's') or t.row == s.row):
                            continue
                        P = self.build(s, t, port, xv, entry)
                        if not P or not self.check(P, s, t, strict):
                            continue
                        c = self.cost(P) + ({'b': 0, 'r': 15, 'l': 25} if s.kind == 'd' else {'b': 0, 'r': 160, 'l': 180})[port]
                        if entry == 'side':
                            c += 120
                        elif self.above_unrelated(s, t):
                            c += 900
                        if best is None or c < best[0]:
                            best = (c, P, port)
                if best is not None:
                    break
            if best is None:
                raise RuntimeError(f'{self.title}: không đi được đường {s.id} -> {t.id}')
            _, P, port = best
            used_ports.setdefault(s.id, set()).add(port)
            self.commit(P, s, t, g, port)

    def place_y(self):
        band = [max(n.h for n in row) if row else 20 for row in self.rows]
        gap_h = []
        for g in range(self.R + 1):
            ns = max([s for (s, a, b, t) in self.gap_slots.get(g, [])] + [-1]) + 1
            gap_h.append(max(30, 18 + ns * SLOT))
        y = HEAD + 6
        self.gap_y, self.row_y = [], []
        for r in range(self.R):
            self.gap_y.append(y)
            y += gap_h[r]
            self.row_y.append((y, y + band[r]))
            y += band[r]
        self.gap_y.append(y)
        y += gap_h[self.R]
        self.H = y + 4
        self.gap_h = gap_h

    def ny(self, n, which):
        y0, y1 = self.row_y[n.row]
        m = (y0 + y1) / 2
        return {'top': m - n.h / 2, 'mid': m, 'bot': m + n.h / 2}[which]

    def y_of(self, yk, slot=0, node_lookup=None):
        if yk[0] == 'gap':
            return self.gap_y[yk[1]] + 9 + slot * SLOT
        r, w = yk[1], yk[2]
        return node_lookup(r, w)

    def draw(self, cv, ox=0, oy=0):
        # làn
        cv.text(ox, oy - 26, self.W, 20, self.title, size=13, style='b', align='left')
        for k, name in self.lanes:
            x0, x1, _ = self.lane_x[k]
            cv.box(ox + x0, oy, x1 - x0, HEAD, 'rect', name, size=12, style='b', fill='#f2f2f2')
            cv.box(ox + x0, oy + HEAD, x1 - x0, self.H - HEAD, 'rect', '', fill='#ffffff')
        # nút
        for n in self.nodes:
            x, y = ox + n.cx - n.w / 2, oy + self.ny(n, 'top')
            if n.kind == 'a':
                cv.box(x, y, n.w, n.h, 'action', '\n'.join(n.lines), size=FS)
            elif n.kind == 'd':
                cv.box(x, y, n.w, n.h, 'diamond', '\n'.join(n.lines), size=GS)
            elif n.kind == 'm':
                cv.box(x, y, n.w, n.h, 'diamond', '')
            elif n.kind == 's':
                cv.dot(ox + n.cx, oy + self.ny(n, 'mid'), r=10)
            elif n.kind == 'e':
                cv.box(x, y, n.w, n.h, 'circle', '')
                cv.dot(ox + n.cx, oy + self.ny(n, 'mid'), r=7)
        # cạnh
        for P, slots, guard, port, src, tgt in self.routes:
            pts = []
            for i, (x, yk) in enumerate(P):
                if yk[0] == 'gap':
                    # tìm slot của đoạn ngang chứa điểm này
                    s = 0
                    for (g, xa, xb), sv in slots.items():
                        if g == yk[1] and (abs(xa - x) < 0.5 or abs(xb - x) < 0.5):
                            s = sv
                    y = self.gap_y[yk[1]] + 9 + s * SLOT
                else:
                    nn = src if (yk[2] in ('bot', 'mid') and yk[1] == src.row) else tgt
                    y = self.ny(nn, yk[2])
                pts.append((ox + x, oy + y))
            cv.line(pts, arrow='open')
            if guard:
                gw = text_w(guard, GS) + 6
                (x0, y0), (x1, y1) = pts[0], pts[1]
                if port == 'b':
                    if abs(x0 - x1) < 0.5 and y1 - y0 >= 14:
                        cv.text(x0 + 3, y0 + 1, gw, 13, guard, size=GS, align='left', bg=True)
                    else:
                        # đoạn dọc ngắn rồi rẽ: đặt nhãn cạnh đoạn ngang
                        (x2, y2) = pts[2] if len(pts) > 2 else pts[1]
                        if x2 >= x0:
                            cv.text(x0 + 4, y1 - 14, gw, 13, guard, size=GS, align='left', bg=True)
                        else:
                            cv.text(x0 - gw - 4, y1 - 14, gw, 13, guard, size=GS, align='right', bg=True)
                else:
                    room = abs(x1 - x0) - 8
                    lines = [guard]
                    if gw > room and ' ' in guard:
                        lines = wrap(guard, max(40, room - 6), GS)
                    lw_ = max(text_w(l, GS) for l in lines) + 6
                    h_ = 13 * len(lines)
                    if port == 'r':
                        cv.text(x0 + 2, y0 + 1, lw_, h_, chr(10).join(lines), size=GS, align='left', bg=True)
                    else:
                        cv.text(x0 - lw_ - 2, y0 + 1, lw_, h_, chr(10).join(lines), size=GS, align='right', bg=True)


def misleading(L):
    """mũi tên vào đỉnh nút t mà ngay trên t (cùng cột) là nút u không nối với t và không có lối ra phía dưới"""
    out = []
    bottom_users = {src.id for (P, slots, g, port, src, tgt) in L.routes if port == 'b'}
    for (P, slots, g, port, src, tgt) in L.routes:
        if P[-1][1][2] != 'top':
            continue
        for u in L.nodes:
            if u.row == tgt.row - 1 and abs(u.cx - tgt.cx) < 1 and u is not src and u.id not in bottom_users:
                out.append(f'{L.title}: {src.id}->{tgt.id} đi vào ngay dưới {u.id}')
    return out


def render(path):
    title, lanes, nodes = parse(path)
    L = Layout(title, lanes, nodes)
    L.route_all()
    for w in misleading(L):
        print('CẢNH BÁO', w)
    L.place_y()
    cv = Canvas(hops=True)
    L.draw(cv, 0, 30)
    return title, cv
