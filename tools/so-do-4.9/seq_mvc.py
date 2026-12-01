"""Sequence diagram theo kiến trúc MVC + CSDL (4.2): Tác nhân → «View» → «Controller» → «Model» → «CSDL».

- Giữ số thứ tự thông điệp của chương 3; bước bổ sung ở thiết kế đánh số con của bước chương 3 đứng trước.
- Lời gọi tới lớp thực thể, hàm riêng của Service là thông điệp tự gọi trên đường sống Model, ghi Lớp.hàm(tham số).
- Model gửi câu lệnh SQL tới CSDL; CSDL trả về bằng mũi tên nét đứt.
- Model trả KetQua cho Controller; Controller gọi thao tác hiển thị của View.
Hàm gán số (it.num, it.svcnum, it.txnum, it.endtx) để lưu đồ dùng chung đúng số này.
"""
import json, re
from canvas import Canvas, text_w
import flow
from seq_fw import INSTANCE, ID

FS = 12
ROW = 28
SELF_H = 16
SPECS = json.load(open('specs_new.json', encoding='utf-8'))
CH3 = json.load(open('ch3.json', encoding='utf-8'))


def pascal(s):
    return s[:1].upper() + s[1:]


def args_of(text):
    a = text.split('(', 1)[1].rsplit(')', 1)[0].strip()
    if not a:
        return []
    out, d, cur = [], 0, ''
    for ch in a:
        if ch in '([':
            d += 1
        if ch in ')]':
            d -= 1
        if ch == ',' and d == 0:
            out.append(cur.strip())
            cur = ''
        else:
            cur += ch
    out.append(cur.strip())
    return out


def where(params):
    conds = [f'{pascal(p)} = @{p}' for p in params if re.match(r'^[a-z]\w*$', p) and p not in ('null',)]
    return ' AND '.join(conds)


def cols_written(unit):
    d = SPECS.get(unit, {}).get('Dữ liệu', '')
    m = re.search(r'\(([^)]*)\)', d)
    return [c.strip() for c in m.group(1).split(',')] if m else []


def sql_for(it, unit, is_inst):
    """câu lệnh SQL (ghi ngắn gọn) mà lời gọi it gửi tới Database; None nếu không truy cập Database"""
    fn = it.text.split('(')[0]
    if fn == 'timHoacTao':
        return 'FIND_OR_INSERT'
    if fn in ('taoHoacCapNhat', 'luu') and it.cls in ('KhoanCoc', 'GhiChuNgay'):
        return 'UPSERT'
    if fn.startswith('xoa') or fn.startswith('boKhoi'):
        return 'DELETE ...'
    if fn == 'ghi' or fn.startswith('themVao'):
        return 'INSERT ...'
    if it.mode in ('cwrite',):
        return 'UPDATE ...'
    if it.mode == 'write':
        if fn.startswith('xoa'):
            return 'DELETE ...'
        if re.match(r'(tao|luu|ghiKetQua|ghiKhoiHanh|ghiKetThuc)', fn):
            return 'INSERT ...'
        return 'UPDATE ...'
    if it.mode in ('read', 'lockread') or not is_inst or fn.startswith(('kiemTra', 'lay', 'tim', 'loc', 'dem')):
        return 'SELECT ...'
    return None


class SeqMVC:
    def __init__(self, fig, ch3rows):
        self.fig = fig
        svc = fig['service']
        self.A = fig['actor']
        self.V = 'View'
        self.C = 'Controller'
        self.M = 'Model'
        self.DB = 'Database'
        self.rows = ch3rows or []
        self.used = set()
        self.seq = []
        self.calls = []
        self.subcnt = {}

    # ----------------------------------------------------------- đánh số
    def ch3(self, kind, name, cls=None, args=None):
        def argset(t):
            m = re.search(r'\((.*)\)', t)
            return {a.strip().lower() for a in m.group(1).split(',') if a.strip()} if m else set()
        mine = argset(args or '') - {'makehoach'}
        top = str(getattr(self, 'main', '0')).split('.')[0]
        cands = []
        for i, r in enumerate(self.rows):
            stt, fr, to, msg = r
            nm = re.sub(r'^\[[^\]]*\]\s*', '', msg).split('(')[0].strip()
            to2 = to.strip(':*').strip()
            fr2 = fr.strip(':*').strip()
            ok = nm == name and (
                (kind == 'actor' and not fr2.endswith(('View', 'Controller'))) or
                (kind == 'req' and fr2.endswith('View') and to2.endswith('Controller')) or
                (kind == 'call' and to2 == cls) or
                (kind == 'self' and to == '(tự gọi)') or
                (kind == 'view' and fr2.endswith('Controller') and to2.endswith('View')))
            if ok and kind in ('call', 'self'):
                rtop = str(r[0]).split('.')[0]
                if rtop != top and not rtop[:1].isalpha():
                    ok = False      # dòng của lượt khác
                theirs = argset(msg) - {'makehoach'}
                if ok and name.startswith('kiemTra') and 'makhach' in mine and theirs and not any(a in b or b in a for a in mine for b in theirs):
                    ok = False      # cùng tên hàm nhưng khác đối tượng kiểm tra
            if ok:
                cands.append(i)
        if not cands:
            return None
        fresh = [i for i in cands if i not in self.used]
        if fresh:
            i = fresh[0]
        else:
            same = [i for i in cands if str(self.rows[i][0]).split('.')[0] == top]
            if not same or getattr(self, '_inloop', False):
                return None       # dòng đã dùng ở lượt khác: đánh số con
            i = same[-1]
        self.used.add(i)
        return self.rows[i][0]

    def sub(self, parent):
        self.subcnt[parent] = self.subcnt.get(parent, 0) + 1
        return f'{parent}.{self.subcnt[parent]}'

    def msg(self, fr, to, text, kind='call', num=None):
        e = dict(n=num, fr=fr, to=to, text=text, kind=kind)
        self.seq.append(('ev', e))
        return e

    # ----------------------------------------------------------- mở rộng
    def expand(self):
        A, V, C, M, DB = self.A, self.V, self.C, self.M, self.DB
        svc = self.fig['service']
        self.main = '0'

        def num_main(kind, name, cls=None, args=None):
            n = self.ch3(kind, name, cls, args)
            if n is not None:
                self.main = n
                self.subcnt[n] = 0
                return n
            return self.sub(self.main)

        def end_tx(st, it, ok):
            return

        def respond(it, err=False):
            name = it.text.split('(')[0]
            code = getattr(it, 'code', '') if err else ''
            if err and code and not re.match(r'UC\d+-E\d+$', code):
                n = code              # mã thông báo chung (C03–C07): không có trong chương 3
            elif err and code:
                want = code.split('-')[1]
                n = want if any(r[0] == want for r in self.rows) else code
            else:
                n = self.ch3('view', name)
            if n is None:
                n = it.code if (err and getattr(it, 'code', '')) else self.sub(self.main)
            it.num = n
            self.msg(C, V, it.text, 'call', n)

        def block(items, depth, st):
            for i, it in enumerate(items):
                k = it.kind
                if k == 'actor':
                    it.num = num_main('actor', it.text.split('(')[0])
                    self.msg(A, V, it.text, 'call', it.num)
                elif k == 'req':
                    op = it.text.split('(')[0]
                    it.num = num_main('req', op)
                    self.msg(V, C, it.text, 'call', it.num)
                    it.svcnum = self.sub(it.num)
                    self.msg(C, M, it.text, 'call', it.svcnum)
                    self.cur_req = op
                    st.update(svc_open=True, sel=set())
                elif k in ('call', 'self'):
                    self._inloop = st.get('inloop', False)
                    fn = it.text.split('(')[0]
                    if k == 'self':
                        unit = f'{svc}Service.{fn}'
                        it.num = num_main('self', fn, None, it.text)
                        it.seqlabel, it.isdb = it.text, False
                        self.msg(M, M, it.text, 'self', it.num)
                    else:
                        unit = f'{it.cls}.{fn}'
                        it.num = num_main('call', fn, it.cls, it.text)
                        has_args = bool(args_of(it.text))
                        is_inst = INSTANCE.get(unit, not has_args)
                        q = sql_for(it, unit, is_inst)
                        if q and is_inst and not has_args and it.mode is None and it.cls in st.setdefault('sel', set()):
                            q = None
                        if q:
                            # Model gọi hàm của lớp thực thể (cùng số với chương 3 và lưu đồ),
                            # hàm đó gửi câu lệnh tới Database (số con)
                            it.seqlabel, it.isdb = f'{it.cls}.{it.text}', True
                            self.msg(M, M, it.seqlabel, 'self', it.num)
                            if q in ('FIND_OR_INSERT', 'UPSERT'):
                                # tìm trước; chưa có thì thêm (UPSERT: đã có thì cập nhật)
                                self.msg(M, DB, 'SELECT ...', 'call', self.sub(str(it.num)))
                                self.msg(DB, M, '', 'ret')
                                fr = dict(type='opt' if q == 'FIND_OR_INSERT' else 'alt', depth=depth)
                                self.seq.append(('fstart', fr, 'chưa có'))
                                self.msg(M, DB, 'INSERT ...', 'call', self.sub(str(it.num)))
                                self.msg(DB, M, '', 'ret')
                                if q == 'UPSERT':
                                    self.seq.append(('fsep', fr, 'đã có'))
                                    self.msg(M, DB, 'UPDATE ...', 'call', self.sub(str(it.num)))
                                    self.msg(DB, M, '', 'ret')
                                self.seq.append(('fend', fr))
                                q = 'SELECT'
                            else:
                                self.msg(M, DB, q, 'call', self.sub(str(it.num)))
                                self.msg(DB, M, '', 'ret')
                            if q.startswith('SELECT'):
                                st['sel'].add(it.cls)
                        else:
                            it.seqlabel, it.isdb = f'{it.cls}.{it.text}', False
                            self.msg(M, M, it.seqlabel, 'self', it.num)
                    it.unit = unit
                    self.calls.append((self.cur_req, unit.split('.')[0], fn, it.num))
                elif k in ('ok', 'ret', 'redirect'):
                    end_tx(st, it, True)
                    self.msg(M, C, 'KetQua', 'ret')
                    st['svc_open'] = False
                    if k != 'ret':
                        respond(it)
                elif k == 'err':
                    end_tx(st, it, False)
                    self.msg(M, C, f'KetQua({it.code})' if it.code else 'KetQua', 'ret')
                    st['svc_open'] = False
                    respond(it, err=True)
                elif k == 'render':
                    if st.get('svc_open'):
                        self.msg(M, C, 'KetQua', 'ret')
                        st['svc_open'] = False
                    respond(it)
                elif k == 'frame':
                    ftype = it.ftype
                    if ftype == 'alt' and len(it.operands) == 1:
                        ftype = 'break' if any(x.kind == 'err' for x in it.operands[0]['items']) else 'opt'
                    f = dict(type=ftype, depth=depth)
                    self.seq.append(('fstart', f, it.operands[0]['guard']))
                    outs = []
                    main0 = self.main
                    for j, op in enumerate(it.operands):
                        if j:
                            self.seq.append(('fsep', f, op['guard']))
                            if ftype == 'alt':
                                self.main = main0     # nhánh song song: số con tính từ bước đứng trước khung
                        st2 = dict(st)
                        st2['sel'] = set(st.get('sel', set()))
                        st2['inloop'] = st.get('inloop') or ftype == 'loop'
                        ended = block(op['items'], depth + 1, st2)
                        outs.append((ended, st2))
                    self.seq.append(('fend', f))
                    live = [s2 for e2, s2 in outs if not e2]
                    if live:
                        keep = live[-1]
                        st.update(svc_open=keep.get('svc_open'), sel=keep.get('sel', set()))
            return bool(items) and items[-1].kind in ('ok', 'err', 'redirect', 'render')

        self.cur_req = None
        block(self.fig['items'], 0, dict(tx=False, wrote=False))

    # ----------------------------------------------------------- dàn trang
    def layout(self):
        parts = [self.A, self.V, self.C, self.M, self.DB]
        stereo = {self.V: '«View»', self.C: '«Controller»', self.M: '«Model»', self.DB: '«database»'}
        self.stereo = stereo
        self.parts = parts
        idx = {p: i for i, p in enumerate(parts)}
        hw = [max(70, text_w(p, FS, 'b') + 20) for p in parts]
        hw[0] = max(70, text_w(self.A, FS, 'b') + 12)
        n = len(parts)
        req = [[0] * n for _ in range(n)]
        for i in range(n - 1):
            req[i][i + 1] = (hw[i] + hw[i + 1]) / 2 + 20
        for it in self.seq:
            if it[0] != 'ev':
                continue
            e = it[1]
            lab = (f"{e['n']}: " if e['n'] else '') + e['text']
            if e['kind'] == 'self':
                i = idx[e['fr']]
                req[i][i + 1] = max(req[i][i + 1], text_w(lab, FS) + 40)
                continue
            i, j = sorted((idx[e['fr']], idx[e['to']]))
            req[i][j] = max(req[i][j], text_w(lab, FS) + 30)
        cx = [0.0] * n
        cx[0] = hw[0] / 2 + 30
        for j in range(1, n):
            cx[j] = max(cx[i] + req[i][j] for i in range(j) if req[i][j])
        self.cx = {p: cx[i] for i, p in enumerate(parts)}
        self.hw = {p: hw[i] for i, p in enumerate(parts)}
        y = 100
        open_f = []
        self.frames = []
        for it in self.seq:
            if it[0] == 'ev':
                e = it[1]
                y += ROW if e['text'] or e['kind'] != 'ret' else ROW - 8
                e['y'] = y
                if e['kind'] == 'self':
                    y += SELF_H - 2
                for f in open_f:
                    f.setdefault('parts', set()).update((e['fr'], e['to']))
            elif it[0] == 'fstart':
                f = it[1]
                y += 16
                f['y0'] = y
                f['ops'] = [(y, it[2])]
                y += 12
                open_f.append(f)
            elif it[0] == 'fsep':
                y += 16
                it[1]['ops'].append((y, it[2]))
                y += 12
            else:
                f = it[1]
                y += 14
                f['y1'] = y
                open_f.remove(f)
                self.frames.append(f)
        self.H = y + 30

    def draw(self):
        cv = Canvas()
        top = 20
        for p in self.parts:
            x = self.cx[p]
            if p == self.A:
                cv.stickman(x, top, p, FS)
                y0 = top + 56
            else:
                w = self.hw[p]
                cv.box(x - w / 2, top + 14, w, 32, 'actorbox', p, size=FS, style='b')
                y0 = top + 46
            cv.line([(x, y0), (x, self.H)], dashed=True)
        self._activations(cv)
        left = self.cx[self.A] - 45
        right = self.cx[self.DB] + self.hw[self.DB] / 2 + 15
        for f in sorted(self.frames, key=lambda f: f['depth']):
            x0 = left + 9 * f['depth']
            x1 = right - 9 * f['depth']
            cv.box(x0, f['y0'], x1 - x0, f['y1'] - f['y0'], 'frame', f['type'], size=FS, style='b')
            for k, (oy, g) in enumerate(f['ops']):
                if k:
                    cv.line([(x0, oy), (x1, oy)], dashed=True)
                if g:
                    gx = x0 + (text_w(f['type'], FS, 'b') + 20 if k == 0 else 6)
                    cv.text(gx, oy + 1, text_w('[' + g + ']', FS, 'i') + 10, 16, '[' + g + ']', size=FS, style='i', bg=True)
        for it in self.seq:
            if it[0] != 'ev':
                continue
            e = it[1]
            lab = (f"{e['n']}: " if e['n'] else '') + e['text']
            y = e['y']
            if e['kind'] == 'self':
                x = self.cx[e['fr']] + 5
                cv.line([(x, y), (x + 26, y), (x + 26, y + SELF_H), (x + 6, y + SELF_H)], arrow='block')
                cv.text(x + 30, y - 9, text_w(lab, FS) + 8, 16, lab, size=FS, bg=True)
                continue
            xa, xb = self.cx[e['fr']], self.cx[e['to']]
            off = lambda p: 0 if p == self.A else 5
            if xb > xa:
                xa += off(e['fr'])
                xb -= off(e['to'])
            else:
                xa -= off(e['fr'])
                xb += off(e['to'])
            cv.line([(xa, y), (xb, y)], arrow='open' if e['kind'] == 'ret' else 'block', dashed=e['kind'] == 'ret')
            if lab:
                w = text_w(lab, FS, 'i' if e['kind'] == 'ret' else '') + 8
                cv.text((xa + xb) / 2 - w / 2, y - 17, w, 16, lab, size=FS, style='i' if e['kind'] == 'ret' else '',
                        align='center', bg=True)
        self.canvas = cv
        return cv

    def _activations(self, cv):
        evs = [it[1] for it in self.seq if it[0] == 'ev']
        turns, cur = [], []
        for e in evs:
            if e['fr'] == self.A and cur:
                turns.append(cur)
                cur = []
            cur.append(e)
        if cur:
            turns.append(cur)
        for t in turns:
            for p in (self.V, self.C, self.M):
                ys = [e['y'] + (SELF_H if e['kind'] == 'self' else 0) for e in t if p in (e['fr'], e['to'])]
                if ys:
                    y0 = min(e['y'] for e in t if p in (e['fr'], e['to']))
                    cv.box(self.cx[p] - 5, y0, 10, max(max(ys) - y0, 8), 'activation')
        for i, e in enumerate(evs):
            if e['to'] == self.DB:
                y1 = evs[i + 1]['y'] if i + 1 < len(evs) and evs[i + 1]['fr'] == self.DB else e['y'] + 8
                cv.box(self.cx[self.DB] - 5, e['y'], 10, y1 - e['y'], 'activation')
            if e['kind'] == 'self':
                cv.box(self.cx[e['fr']] + 1, e['y'] + 6, 10, SELF_H, 'activation')


def build(fig, ch3rows):
    s = SeqMVC(fig, ch3rows)
    s.expand()
    s.layout()
    s.draw()
    return s
