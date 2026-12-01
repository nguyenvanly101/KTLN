"""Khai báo luồng activity tuần tự rồi tự xếp lên lưới (grid_act): không phải tự đặt hàng/cột.

Phần tử:
  A(lane, text)                      hành động; lane: 'S' (lớp unit), 'M' (Model), 'D' (CSDL), 'B' (dịch vụ ngoài)
  Err(guard, text)                   hình thoi ở Service: [guard] → ô lỗi bên trái → nút kết thúc chung; [else] đi tiếp
  If(guard, then, els, eg='else')    hình thoi: [guard] đi xuống (then), [eg] sang phải (els); hợp lại ở hình thoi hợp
  Loop(guard, body, eg='else')       vòng lặp: hình thoi hợp + hình thoi điều kiện; thân đi xuống, quay lui bên trái
  Opt(guard, items)                  [guard] sang phải làm items, [else] đi thẳng xuống
  Ret(text)                          ô trả về rồi nút kết thúc chung
Làn Service: cột 0 ô lỗi, cột 1 luồng chính, cột 2 nhánh phụ. Làn khác: cột 0 chính, cột 1 nhánh phụ.
"""
from dataclasses import dataclass, field
from grid_act import N, E

LANE = {'S': 0, 'M': 1, 'D': 2, 'B': 3}


@dataclass
class A:
    lane: str
    text: str


@dataclass
class Err:
    guard: str
    text: str


@dataclass
class If:
    guard: str
    then: list = field(default_factory=list)
    els: list = field(default_factory=list)
    eg: str = 'else'


@dataclass
class Loop:
    guard: str
    body: list = field(default_factory=list)
    eg: str = 'else'


def Opt(guard, items):
    """Bước làm thêm khi [guard]: nhánh [guard] sang phải làm items, [else] đi thẳng xuống hình thoi hợp."""
    return If('else', [], list(items), eg=guard)


@dataclass
class Ret:
    text: str


class _C:
    def __init__(self):
        self.nodes, self.edges, self.r, self.n, self.back = [], [], 1, 0, 0

    def id(self, p):
        self.n += 1
        return f'{p}{self.n}'

    def col(self, lane, side):
        return (2 if side else 1) if lane == 0 else (1 if side else 0)

    def connect(self, exits, tid):
        byid = {n.id: n for n in self.nodes}
        for src, out, guard, kind in exits:
            sn, tn = byid.get(src), byid.get(tid)
            if out == 'bottom' and kind is None and sn and tn and sn.lane != 0 and sn.col == 1 and tn.lane > sn.lane:
                out = 'right'                         # nhánh phụ đi sang làn bên phải: ra cạnh phải, tránh chồng dây
            if kind == 'loopexit':
                self.edges.append(E(src, tid, guard, out='right', inn='top', off=60))
            elif kind == 'merge_right':
                self.edges.append(E(src, tid, guard, out=out, inn='right', off=20 if out == 'right' else 18))
            else:
                self.edges.append(E(src, tid, guard, out=out))

    def seq(self, items, exits, side=False):
        for it in items:
            exits = self.emit(it, exits, side)
        return exits

    def emit(self, it, exits, side):
        if isinstance(it, A):
            ln = LANE[it.lane]
            i = self.id('a')
            self.nodes.append(N(i, 'action', ln, self.r, self.col(ln, side), it.text))
            self.r += 1
            self.connect(exits, i)
            return [(i, 'bottom', None, None)]
        if isinstance(it, Ret):
            i = self.id('r')
            self.nodes.append(N(i, 'action', 0, self.r, self.col(0, side), it.text))
            self.r += 1
            self.connect(exits, i)
            return [(i, 'bottom', None, 'ret')]
        if isinstance(it, Err):
            k, e = self.id('k'), self.id('e')
            self.nodes.append(N(k, 'decision', 0, self.r, self.col(0, side)))
            self.nodes.append(N(e, 'action', 0, self.r, 0, it.text))
            self.r += 1
            self.connect(exits, k)
            self.edges.append(E(k, e, it.guard, out='left', inn='right'))
            self.edges.append(E(e, 'f', out='left', inn='left', chan='left'))
            return [(k, 'bottom', 'else', None)]
        if isinstance(it, If):
            k = self.id('k')
            self.nodes.append(N(k, 'decision', 0, self.r, self.col(0, side)))
            self.connect(exits, k)
            self.r += 1
            r0 = self.r
            te = self.seq(it.then, [(k, 'bottom', it.guard, None)], side)
            rt = self.r
            self.r = r0
            if it.els:
                ee = self.seq(it.els, [(k, 'right', it.eg, None)], True)
            else:
                ee = [(k, 'right', it.eg, 'merge_right')]
            self.r = max(rt, self.r)
            g = self.id('g')
            self.nodes.append(N(g, 'decision', 0, self.r, self.col(0, side)))
            self.r += 1
            self.connect(te, g)
            self.connect([(s, o, gd, kd if kd else 'merge_right') for s, o, gd, kd in ee], g)
            return [(g, 'bottom', None, None)]
        if isinstance(it, Loop):
            lp, k = self.id('l'), self.id('k')
            self.nodes.append(N(lp, 'decision', 0, self.r, self.col(0, side)))
            self.connect(exits, lp)
            self.r += 1
            self.nodes.append(N(k, 'decision', 0, self.r, self.col(0, side)))
            self.edges.append(E(lp, k))
            self.r += 1
            be = self.seq(it.body, [(k, 'bottom', it.guard, None)], side)
            byid = {n.id: n for n in self.nodes}
            if any(byid[s_].lane != 0 for s_, *_ in be):   # thân kết thúc ở làn khác: hợp về làn Service rồi mới quay lui
                g = self.id('g')
                self.nodes.append(N(g, 'decision', 0, self.r, self.col(0, side)))
                self.r += 1
                self.connect(be, g)
                be = [(g, 'bottom', None, None)]
            for s, o, gd, kd in be:
                self.edges.append(E(s, lp, gd, out='bottom', inn='left', back=self.back))
            self.back += 1
            return [(k, 'right', it.eg, 'loopexit')]
        raise TypeError(it)


def build_flow(items):
    """items → (nodes, edges) cho grid_act.build; luôn có nút đầu 'i' và một nút kết thúc 'f'."""
    c = _C()
    c.nodes.append(N('i', 'initial', 0, 0, 1))
    ex = c.seq(items, [('i', 'bottom', None, None)])
    c.nodes.append(N('f', 'final', 0, c.r, 1))
    c.connect([(s, o, g, None) for s, o, g, k in ex], 'f')
    return c.nodes, c.edges
