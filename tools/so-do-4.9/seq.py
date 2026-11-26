"""Sinh sequence diagram từ mô tả: thêm các thông điệp chuẩn, đánh số liên tục, dàn trang, xuất draw.io + PNG."""
from canvas import Canvas, text_w
import flow
from seq_fw import INSTANCE, ID, ef_call

FS = 12          # cỡ chữ
ROW = 26         # khoảng cách giữa hai thông điệp
SELF_H = 16      # chiều cao vòng tự gọi


class Seq:
    def __init__(self, fig):
        self.fig = fig
        svc = fig['service']
        self.A = fig['actor']
        self.B = 'Browser'
        self.V = fig['view']
        self.C = f':{svc}Controller'
        self.S = f':{svc}Service'
        self.events = []      # dict(n, fr, to, text, kind, y)
        self.marks = []       # ('fstart', frame) / ('fsep', frame, guard) / ('fend', frame)
        self.entities = []
        self.uses_db = False
        self.DB = ':AppDbContext'
        self.n = 0
        self.seq = []         # dòng thời gian: ('ev', e) | ('fstart', f) | ('fsep', f, guard) | ('fend', f)
        self.calls = []       # (n, cls, text) – để tra số thông điệp cho docx

    def msg(self, fr, to, text, kind='call'):
        self.n += 1
        e = dict(n=self.n, fr=fr, to=to, text=text, kind=kind)
        self.seq.append(('ev', e))
        return e

    def expand(self):
        """Mở rộng mô tả thành thông điệp. Mọi thông điệp là lời gọi hàm: hàm của hệ thống (unit, hàm điều phối,
        thao tác của View) hoặc hàm có sẵn của framework (HTTP, ASP.NET Core MVC, Entity Framework Core)."""
        DB = self.DB
        svc = self.fig['service']

        def pascal(n):
            return n[:1].upper() + n[1:]

        def view_name(r):
            return pascal(r.split('(')[0])

        def finish(st, ok):
            if st.get('tx'):
                if ok and st.get('wrote'):
                    self.msg(self.S, DB, 'SaveChangesAsync()')
                    self.msg(self.S, DB, 'Database.CommitTransactionAsync()')
                else:
                    self.msg(self.S, DB, 'Database.RollbackTransactionAsync()')
                st['tx'] = False

        def respond(r):
            self.msg(self.C, self.V, r, 'call')
            self.msg(self.V, self.B, 'HTTP 200 (text/html)', 'ret')

        def block(items, depth, st):
            for i, it in enumerate(items):
                k = it.kind
                if k == 'actor':
                    self.msg(self.A, self.B, it.text)
                elif k == 'req':
                    op = it.text.split('(')[0]
                    args = it.text[len(op):]
                    need = flow.writes_ahead(items, i)
                    self.msg(self.B, self.C, f"{'POST' if need else 'GET'} /{svc}/{pascal(op)}{args}")
                    self.msg(self.C, self.S, it.text)
                    self.cur_req = op
                    st.update(tx=False, wrote=False, need=need, loaded=set(), svc_open=True)
                elif k == 'call':
                    if it.cls not in self.entities:
                        self.entities.append(it.cls)
                    if st.get('need') and not st.get('tx'):
                        self.uses_db = True
                        self.msg(self.S, DB, 'Database.BeginTransactionAsync()')
                        st['tx'] = True
                    fn = it.text.split('(')[0]
                    full = f'{it.cls}.{fn}'
                    has_args = it.text.split('(', 1)[1].strip() != ')'
                    is_inst = INSTANCE.get(full, not has_args)
                    if is_inst and it.cls not in st.setdefault('loaded', set()):
                        self.uses_db = True
                        self.msg(self.S, DB, f'{it.cls}.FindAsync({ID.get(it.cls, "ma")})')
                    st['loaded'].add(it.cls)
                    e = self.msg(self.S, ':' + it.cls, it.text)
                    self.calls.append((self.cur_req, it.cls, fn, e['n']))
                    fw = ef_call(it, full, is_inst)
                    if fw:
                        self.uses_db = True
                        self.msg(':' + it.cls, DB, fw)
                    if it.mode in ('write', 'cwrite', 'lockread'):
                        st['wrote'] = True
                elif k == 'self':
                    e = self.msg(self.S, self.S, it.text, 'self')
                    self.calls.append((self.cur_req, self.S[1:], it.text.split('(')[0], e['n']))
                elif k in ('ok', 'ret', 'redirect'):
                    finish(st, True)
                    self.msg(self.S, self.C, 'KetQua.ThanhCong(duLieu)', 'ret')
                    st['svc_open'] = False
                    if k == 'redirect':
                        self.msg(self.C, self.B, f'RedirectToAction("{view_name(it.text)}")', 'ret')
                        self.msg(self.B, self.C, f'GET /{svc}/{view_name(it.text)}')
                    if k != 'ret':
                        respond(it.text)
                elif k == 'err':
                    finish(st, False)
                    self.msg(self.S, self.C, f'KetQua.Loi("{it.code}")' if it.code else 'KetQua.Loi(maLoi)', 'ret')
                    st['svc_open'] = False
                    respond(it.text)
                elif k == 'render':
                    if st.get('svc_open'):
                        self.msg(self.S, self.C, 'KetQua.ThanhCong(duLieu)', 'ret')
                        st['svc_open'] = False
                    respond(it.text)
                elif k == 'frame':
                    ftype = it.ftype
                    if ftype == 'alt' and len(it.operands) == 1:
                        ftype = 'break' if any(x.kind == 'err' for x in it.operands[0]['items']) else 'opt'
                    f = dict(type=ftype, guards=[op['guard'] for op in it.operands], depth=depth)
                    self.seq.append(('fstart', f, it.operands[0]['guard']))
                    outs = []
                    for j, op in enumerate(it.operands):
                        if j:
                            self.seq.append(('fsep', f, op['guard']))
                        st2 = dict(st)
                        st2['loaded'] = set(st.get('loaded', set()))
                        ended = block(op['items'], depth + 1, st2)
                        outs.append((ended, st2))
                    self.seq.append(('fend', f))
                    live = [s2 for e2, s2 in outs if not e2]
                    if live:
                        keep = live[-1]
                        st.update(tx=keep.get('tx'), wrote=any(s2.get('wrote') for _, s2 in outs) or st.get('wrote'),
                                  loaded=keep.get('loaded', set()), svc_open=keep.get('svc_open'))
            return bool(items) and items[-1].kind in ('ok', 'err', 'redirect', 'render')

        self.cur_req = None
        block(self.fig['items'], 0, dict(tx=False, wrote=False, loaded=set()))

    # ------------------------------------------------------------------
    def layout(self):
        parts = [self.A, self.B, self.V, self.C, self.S] + [':' + e for e in self.entities]
        if self.uses_db:
            parts.append(self.DB)
        self.parts = parts
        idx = {p: i for i, p in enumerate(parts)}
        hw = []
        for p in parts:
            if p == self.A:
                hw.append(max(60, text_w(p, FS, 'b') + 12))
            else:
                hw.append(max(90, text_w(p, FS, 'b') + 18))
        n = len(parts)
        req = [[0] * n for _ in range(n)]
        for i in range(n - 1):
            req[i][i + 1] = (hw[i] + hw[i + 1]) / 2 + 14
        for item in self.seq:
            if item[0] != 'ev':
                continue
            e = item[1]
            if e['kind'] == 'self':
                i = idx[e['fr']]
                if i + 1 < n:
                    req[i][i + 1] = max(req[i][i + 1], text_w(f"{e['n']}: {e['text']}", FS) + 30)
                continue
            i, j = sorted((idx[e['fr']], idx[e['to']]))
            req[i][j] = max(req[i][j], text_w(f"{e['n']}: {e['text']}", FS) + 24)
        cx = [0.0] * n
        cx[0] = hw[0] / 2 + 20
        for j in range(1, n):
            cx[j] = max(cx[i] + req[i][j] for i in range(j) if req[i][j]) if any(req[i][j] for i in range(j)) else cx[j - 1] + 100
        self.cx = {p: cx[i] for i, p in enumerate(parts)}
        self.hw = {p: hw[i] for i, p in enumerate(parts)}
        # trục dọc
        y = 90
        frames_open = []
        self.frame_geo = []
        for item in self.seq:
            if item[0] == 'ev':
                e = item[1]
                y += ROW
                e['y'] = y
                if e['kind'] == 'self':
                    y += SELF_H - 4
                for f in frames_open:
                    f.setdefault('parts', set()).update((e['fr'], e['to']))
            elif item[0] == 'fstart':
                f = item[1]
                y += 14
                f['y0'] = y
                f['ops'] = [(y, item[2])]
                y += 12
                frames_open.append(f)
            elif item[0] == 'fsep':
                f = item[1]
                y += 16
                f['ops'].append((y, item[2]))
                y += 10
            elif item[0] == 'fend':
                f = item[1]
                y += 14
                f['y1'] = y
                frames_open.remove(f)
                self.frame_geo.append(f)
        self.H = y + 30

    def draw(self):
        cv = Canvas()
        title_y = 10
        top = 30
        # đầu đường sống
        for p in self.parts:
            x = self.cx[p]
            if p == self.A:
                cv.stickman(x, top, p, FS)
                y0 = top + 56
            else:
                cv.box(x - self.hw[p] / 2, top + 14, self.hw[p], 34, 'actorbox', p, size=FS, style='b')
                y0 = top + 48
            cv.line([(x, y0), (x, self.H)], dashed=True)
        # thanh kích hoạt
        self._activations(cv)
        # khung
        left_base = self.cx[self.A] - 40
        maxx = max(self.cx[p] + self.hw[p] / 2 for p in self.parts) + 16
        for f in sorted(self.frame_geo, key=lambda f: f['depth']):
            involved = [self.cx[p] for p in f.get('parts', [])] or [maxx]
            x0 = left_base + 9 * f['depth']
            x1 = min(max(involved) + 70, maxx + 20) - 9 * f['depth']
            f['x0'], f['x1'] = x0, x1
            cv.box(x0, f['y0'], x1 - x0, f['y1'] - f['y0'], 'frame', f['type'], size=FS, style='b')
            for k, (oy, g) in enumerate(f['ops']):
                if k:
                    cv.line([(x0, oy), (x1, oy)], dashed=True)
                if g:
                    gx = x0 + (text_w(f['type'], FS, 'b') + 20 if k == 0 else 6)
                    cv.text(gx, oy + 1, text_w('[' + g + ']', FS, 'i') + 10, 16, '[' + g + ']', size=FS, style='i', bg=True)
        # thông điệp
        for item in self.seq:
            if item[0] != 'ev':
                continue
            e = item[1]
            label = f"{e['n']}: {e['text']}"
            y = e['y']
            if e['kind'] == 'self':
                x = self.cx[e['fr']] + 5
                pts = [(x, y), (x + 24, y), (x + 24, y + SELF_H), (x + 2, y + SELF_H)]
                cv.line(pts, arrow='block')
                cv.text(x + 28, y - 9, text_w(label, FS) + 8, 16, label, size=FS, bg=True)
                continue
            xa, xb = self.cx[e['fr']], self.cx[e['to']]
            off = lambda p: 0 if p in (self.A, self.DB) else 5
            if xb > xa:
                xa += off(e['fr']); xb -= off(e['to'])
            else:
                xa -= off(e['fr']); xb += off(e['to'])
            cv.line([(xa, y), (xb, y)], arrow='open' if e['kind'] == 'ret' else 'block', dashed=e['kind'] == 'ret')
            w = text_w(label, FS) + 8
            cv.text((xa + xb) / 2 - w / 2, y - 17, w, 16, label, size=FS, align='center', bg=True)
        self.canvas = cv
        return cv

    def _activations(self, cv):
        evs = [it[1] for it in self.seq if it[0] == 'ev']
        # chia lượt theo thao tác tác nhân
        turns, cur = [], []
        for e in evs:
            if e['fr'] == self.A and cur:
                turns.append(cur)
                cur = []
            cur.append(e)
        if cur:
            turns.append(cur)
        for t in turns:
            for p in (self.B, self.C, self.S):
                ys = [e['y'] for e in t if p in (e['fr'], e['to'])]
                if not ys:
                    continue
                y0, y1 = min(ys), max(ys)
                if p == self.S:
                    ys2 = [e['y'] + (SELF_H if e['kind'] == 'self' else 0) for e in t if p in (e['fr'], e['to'])]
                    y1 = max(ys2)
                cv.box(self.cx[p] - 5, y0, 10, max(y1 - y0, 8), 'activation')
        for i, e in enumerate(evs):
            if e['kind'] == 'call' and e['fr'] == self.S and e['to'] != self.S:
                y1 = e['y'] + 8
                if i + 1 < len(evs) and evs[i + 1]['fr'] == e['to'] and evs[i + 1]['to'] == self.DB:
                    y1 = evs[i + 1]['y'] + 6
                cv.box(self.cx[e['to']] - 5, e['y'], 10, y1 - e['y'], 'activation')
            if e['kind'] == 'self':
                cv.box(self.cx[e['fr']] + 1, e['y'] + 6, 10, SELF_H, 'activation')


def build(fig):
    s = Seq(fig)
    s.expand()
    s.layout()
    s.draw()
    return s
