"""Vẽ activity diagram có làn theo lưới: mỗi nút đặt ở (làn, hàng, cột phụ trong làn), cạnh đi vuông góc.
Cho phép nhánh rẽ đi sang làn khác (Service → Model → CSDL) – điều bộ vẽ cây không làm được.

Nút:  N(id, kind, lane, row, col=0, text='')   kind: initial | final | action | decision
Cạnh: E(src, dst, guard=None, out='bottom', inn='top', back=None, at='start')
  out/inn: bottom|right|left / top|right|left – điểm ra khỏi nút nguồn, điểm vào nút đích
  back:    số thứ tự kênh trái (0, 1, …) cho cạnh quay lui lên trên (vòng lặp)
  at:      'start' ghi điều kiện ngay chỗ ra; 'end' ghi ngay trên nút đích (khi một hình thoi tách nhiều nhánh)
"""
from dataclasses import dataclass
import activity
from activity import G, wrap, tw, FS

BOX_MAX = 230
ROW_GAP = 40
COL_PAD = 22
HEAD_H = 34


@dataclass
class N:
    id: str
    kind: str
    lane: int
    row: int
    col: int = 0
    text: str = ''


@dataclass
class E:
    src: str
    dst: str
    guard: str = None
    out: str = 'bottom'
    inn: str = 'top'
    back: int = None
    at: str = 'start'
    off: int = 18
    chan: str = None


def _size(n):
    if n.kind == 'action':
        lines = wrap(n.text, BOX_MAX - 20)
        return max(80, max(tw(l) for l in lines) + 24), len(lines) * (FS + 4) + 14, lines
    if n.kind == 'decision':
        return 44, 44, []
    return 24, 24, []          # initial, final


def build(title, lanes, nodes, edges):
    g = G()
    sz = {n.id: _size(n) for n in nodes}
    nl = len(lanes)
    ncol = [max([n.col for n in nodes if n.lane == i] + [0]) + 1 for i in range(nl)]
    colw = {}
    for n in nodes:
        k = (n.lane, n.col)
        colw[k] = max(colw.get(k, 0), sz[n.id][0] + 2 * COL_PAD)
    for i in range(nl):
        for c in range(ncol[i]):
            colw.setdefault((i, c), 60)
    # nới cột để chữ điều kiện trên cạnh ngang (sang cột kế bên cùng làn) không đè lên ô đích
    from activity import guard_size
    byid = {n.id: n for n in nodes}
    for e in edges:
        sn, dn = byid[e.src], byid[e.dst]
        if e.guard and e.out in ('right', 'left') and sn.lane == dn.lane and sn.row == dn.row                 and dn.col == sn.col + (1 if e.out == 'right' else -1):
            need = guard_size(e.guard)[0] + 24
            have = (colw[(sn.lane, sn.col)] - sz[sn.id][0]) / 2 + (colw[(dn.lane, dn.col)] - sz[dn.id][0]) / 2
            if need > have:
                colw[(dn.lane, dn.col)] += 2 * (need - have)
    # chữ điều kiện dưới hình thoi (nhánh đi xuống) không tràn sang làn bên cạnh
    for e in edges:
        sn = byid[e.src]
        if e.guard and e.out == 'bottom' and e.at == 'start':
            need = guard_size(e.guard)[0] + 16
            k_ = (sn.lane, sn.col)
            if sn.col == ncol[sn.lane] - 1 and colw[k_] / 2 < need:
                colw[k_] = 2 * need
    lane_w = []
    for i, nm in enumerate(lanes):
        w = sum(colw[(i, c)] for c in range(ncol[i])) + 30   # 30: kênh vòng lặp bên trái
        lane_w.append(max(w, tw(nm) + 40))
    nrow = max(n.row for n in nodes) + 1
    rowh = [max([sz[n.id][1] for n in nodes if n.row == r] + [0]) for r in range(nrow)]

    tl = wrap(title, 900)
    title_h = len(tl) * (FS + 4) + 10
    fx, fy = 20, 20
    lane_top = fy + title_h + 10
    y0 = lane_top + HEAD_H + 26
    rowy, y = [], y0
    for r in range(nrow):
        rowy.append(y)
        y += (rowh[r] + ROW_GAP) if rowh[r] else 12
    body_bottom = y
    lx = [fx + 10]
    for w in lane_w[:-1]:
        lx.append(lx[-1] + w)
    colx = {}
    for i in range(nl):
        x = lx[i] + 30
        for c in range(ncol[i]):
            colx[(i, c)] = x + colw[(i, c)] / 2
            x += colw[(i, c)]

    box = {}
    for n in nodes:
        w, h, lines = sz[n.id]
        cx = colx[(n.lane, n.col)]
        cy = rowy[n.row] + rowh[n.row] / 2
        x, yy = cx - w / 2, cy - h / 2
        box[n.id] = (x, yy, w, h)
        g.node(n.kind, x, yy, w, h, '\n'.join(lines))

    def pt(nid, side):
        x, yy, w, h = box[nid]
        return {'top': (x + w / 2, yy), 'bottom': (x + w / 2, yy + h),
                'right': (x + w, yy + h / 2), 'left': (x, yy + h / 2)}[side]

    for e in edges:
        s, t = pt(e.src, e.out), pt(e.dst, e.inn)
        if e.chan == 'left':                           # nhánh lỗi: kênh sát mép trái làn về nút kết thúc chung
            lane = next(n.lane for n in nodes if n.id == e.src)
            ch = lx[lane] + 8
            path = [s, (ch, s[1]), (ch, t[1]), t]
        elif e.back is not None:                         # quay lui: xuống, sang kênh trái của làn, lên, vào nút đích
            lane = next(n.lane for n in nodes if n.id == e.src)
            ch = lx[lane] + 18 + 9 * e.back
            path = [s, (s[0], s[1] + 14), (ch, s[1] + 14), (ch, t[1]), t]
        elif e.out == 'bottom' and e.inn == 'top':
            path = [s, t] if abs(s[0] - t[0]) < .5 else [s, (s[0], t[1] - 16), (t[0], t[1] - 16), t]
        elif e.inn == 'top' and e.out != 'bottom' and t[1] > s[1] + 60 and e.off != 18:
            # ra cạnh bên, đi kênh bên phải các nút ở giữa, vào đỉnh nút đích từ trên
            rs = sorted([nd.row for nd in nodes if nd.id in (e.src, e.dst)])
            lane = byid[e.src].lane
            col = byid[e.src].col
            mids = [box[nd.id][0] + box[nd.id][2] for nd in nodes if nd.lane == lane and nd.col == col and rs[0] <= nd.row <= rs[1]]
            for e2 in edges:
                n2 = byid[e2.src]
                if e2.guard and n2.lane == lane and n2.col == col and rs[0] <= n2.row <= rs[1] and e2 is not e:
                    gx = box[n2.id][0] + (box[n2.id][2] / 2 if e2.out == 'bottom' else box[n2.id][2])
                    mids.append(gx + 6 + guard_size(e2.guard)[0])
                if e2.out == 'right' and e2.inn == 'right' and n2.lane == lane and rs[0] <= n2.row <= rs[1] and e2 is not e:
                    mids.append(box[n2.id][0] + box[n2.id][2] + 60)   # kênh của cạnh khác nằm trong đoạn
            ch = max(mids + [s[0]]) + e.off
            path = [s, (ch, s[1]), (ch, t[1] - 16), (t[0], t[1] - 16), t]
        elif e.inn == 'top':                           # ra cạnh bên, đi ngang rồi xuống
            path = [s, (t[0], s[1]), t]
        elif e.out == 'bottom':                        # xuống rồi vào cạnh bên nút đích
            path = [s, (s[0], t[1]), t]
        elif abs(s[1] - t[1]) < .5:                    # cạnh bên → cạnh bên cùng hàng
            path = [s, t]
        else:                                          # cạnh bên → cạnh bên: đi theo kênh bên phải các nút ở giữa
            rs = sorted([nd.row for nd in nodes if nd.id in (e.src, e.dst)])
            lane = next(nd.lane for nd in nodes if nd.id == e.dst)
            col = next(nd.col for nd in nodes if nd.id == e.dst)
            mids = [box[nd.id][0] + box[nd.id][2] for nd in nodes
                    if nd.lane == lane and nd.col == col and rs[0] <= nd.row <= rs[1]]
            for e2 in edges:                           # chừa chỗ cho chữ điều kiện dưới các hình thoi trong đoạn
                n2 = byid[e2.src]
                if e2.guard and e2.out == 'bottom' and n2.lane == lane and n2.col == col and rs[0] <= n2.row <= rs[1]:
                    mids.append(box[n2.id][0] + box[n2.id][2] / 2 + 6 + guard_size(e2.guard)[0])
            ch = max(mids + [s[0], t[0]]) + e.off
            path = [s, (ch, s[1]), (ch, t[1]), t]
        g.edge(path, arrow=True)
        if e.guard:
            if e.at == 'end':
                g.label(t[0] + 6, t[1] - 16, e.guard, 'lb')
            elif e.out == 'bottom':
                g.label(s[0] + 6, s[1] + 2, e.guard, 'l')
            else:
                if e.out == 'right':
                    g.label(s[0] + 6, s[1] - 2, e.guard, 'lb')
                else:                                  # nhánh sang trái: chữ đặt phía trên đường dây
                    g.label(s[0] - 6, s[1] - 3 - guard_size(e.guard)[1] / 2, e.guard, 'r')

    W = sum(lane_w) + 20
    W = max(W, max(tw(l) for l in tl) + 40)
    H = body_bottom - fy + 4
    g.lanes = []
    for i, nm in enumerate(lanes):
        g.lanes.append((lx[i], lane_top, lane_w[i], body_bottom - lane_top - 6, nm))
    g.frame = (fx, fy, W, H, tl, 0, title_h)
    g.uml = True
    g.size = (W + 40, H + 40)
    return g
