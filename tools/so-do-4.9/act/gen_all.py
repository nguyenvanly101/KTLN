"""Sinh dữ liệu 4.9 cho mọi UC theo khuôn UC01 đã duyệt:
- sequence 5 đường sống (tác nhân, View, Controller, Model = <X>Service, CSDL) từ bảng thông điệp chương 3 (ch3.json);
- unit = hàm của Model mà Controller gọi (mỗi thông điệp View → Controller);
- thuật toán unit lấy đúng các thông điệp chương 3 của bước đó; ngoại lệ E lấy từ đặc tả SUC ('tại bước N');
- mỗi nút quyết định một điều kiện, điều kiện canh gác ghi trên cạnh.
Kết quả: ucdata.json-like dict qua hàm build_uc(uc)."""
import json, os, re
from activity import A, R, If, Switch

HERE = os.path.dirname(os.path.abspath(__file__))
CH3 = json.load(open(os.path.join(HERE, '..', 'ch3.json'), encoding='utf-8'))
SUC = json.load(open(os.path.join(HERE, 'suc.json'), encoding='utf-8'))
SVC = json.load(open(os.path.join(HERE, 'svc482.json'), encoding='utf-8'))
ENT47 = json.load(open(os.path.join(HERE, 'ent47_full.json'), encoding='utf-8'))


def bind(params, args, missing_empty=True):
    """Ghi tham số theo chữ ký 4.7: tên tham số của 4.7; đối số chương 3 khác tên thì ghi 'thamSo = doiSo'."""
    a = [x.strip() for x in args.split(',') if x.strip()]
    if len(a) > len(params):                      # bỏ mã của đối tượng đã nạp / mã thừa
        a = [x for x in a if x in params] + [x for x in a if x not in params and not x.startswith('ma')]
        a = a[:len(params)] if len(a) >= len(params) else a
    used, out = set(), []
    for i, p in enumerate(params):
        if p in a:
            out.append(p); used.add(p); continue
        rest = [x for x in a if x not in used and x not in params]
        if rest:
            x = rest[0]; used.add(x); out.append(x)
        else:
            out.append('null' if missing_empty else p)   # chương 3 không truyền tham số này
    return ', '.join(out)


LABEL = {   # lời gọi phải ghi riêng để đúng nghĩa với chữ ký 4.7
    ('ThanhVienChuyenDi', 'kiemTraLaThanhVien', 'nguoiTra, dsNguoiChia'):
        ('kiemTraLaThanhVien(maKeHoach, nguoi)', 0),
}
CHECK = []   # (lớp 4.7, hàm, nhãn, số mã đối tượng đứng đầu) để kiểm tra lại


def label47(st):
    """Nhãn thông điệp của một bước: tên hàm và đúng tên tham số trong chữ ký 4.7 (không ghi giá trị)."""
    if st['ent'] is None:
        return f'{st["name"]}({st["args"]})'
    m = ENT47.get(st['ent'], {}).get(st['name'])
    if not m:
        return f'{st["name"]}({st["args"]})'
    lab = f'{st["name"]}({", ".join(m["params"])})'
    CHECK.append((st['ent'], st['name'], lab, 0))
    return lab


def label482(svc, name, args):
    sig = svc_sig(svc, name)
    if not sig:
        return f'{name}({args})'
    params = [p.split(':')[0].strip() for p in re.search(r'\((.*)\)', sig).group(1).split(',') if p.strip()]
    return f'{name}({", ".join(params)})'   # đúng tên tham số Bảng 4.82

SQL = [('kiemTra', 'SELECT'), ('lay', 'SELECT'), ('tim', 'SELECT'), ('dem', 'SELECT'), ('loc', 'SELECT'), ('doc', 'SELECT'),
       ('tao', 'INSERT'), ('luu', 'INSERT'), ('ghiKetQua', 'INSERT'), ('ghiKhoiHanh', 'INSERT'), ('them', 'INSERT'),
       ('xoa', 'DELETE'), ('boKhoi', 'DELETE')]
VERB = {'SELECT': 'Đọc', 'INSERT': 'Thêm', 'UPDATE': 'Cập nhật', 'DELETE': 'Xóa'}


def sql_of(method):
    for p, s in SQL:
        if method.startswith(p):
            return s
    return 'UPDATE'


def split_msg(msg):
    g = None
    m = re.match(r'\[([^\]]+)\]\s*(.*)', msg)
    if m:
        g, msg = m.group(1), m.group(2)
    m = re.match(r'(\w+)\((.*)\)', msg)
    return g, m.group(1), m.group(2)


# Điều kiện của chương 3 viết lại thành MỘT ý (lỗi, nhánh còn lại); nội dung chi tiết ghi ở mục Ngoại lệ
GUARD = {
    'nội dung trống hoặc quá dài': ('nội dung không hợp lệ', 'nội dung hợp lệ'),
    'đã báo cùng mục, chưa xử lý': ('đã có báo sai đang chờ', 'chưa có báo sai đang chờ'),
    'hoạt động ngoài khoảng ngày': ('hoạt động ngoài khoảng ngày', 'hoạt động trong khoảng ngày'),
    'kế hoạch đã kết thúc, đã là thành viên hoặc đã được mời': ('không mời được', 'mời được'),
    'người trả, người cùng chia không phải thành viên': ('có người không phải thành viên', 'đều là thành viên'),
    'bình luận trống': ('bình luận trống', 'bình luận có nội dung'),
    'đang bị chặn': ('đang bị chặn', 'không bị chặn'),
    'nội dung trống': ('nội dung trống', 'nội dung có giá trị'),
    'đã là bạn hoặc đã có lời mời': ('đã có quan hệ kết bạn', 'chưa có quan hệ kết bạn'),
    'nội dung không còn hoặc của chính khách': ('không báo cáo được nội dung', 'báo cáo được nội dung'),
    'đã báo cáo, đang chờ xử lý': ('đã có báo cáo đang chờ', 'chưa có báo cáo đang chờ'),
    'chưa tới hoặc đã qua thời gian chuyến đi': ('ngoài thời gian chuyến đi', 'trong thời gian chuyến đi'),
    'hoạt động của ngày sau hôm nay': ('hoạt động của ngày sau hôm nay', 'hoạt động của hôm nay hoặc trước'),
    'ngày chi sau hôm nay': ('ngày chi sau hôm nay', 'ngày chi không sau hôm nay'),
    'thông tin thiếu hoặc sai': ('thông tin không hợp lệ', 'thông tin hợp lệ'),
    'dịch vụ không còn công bố, cơ sở không nhận yêu cầu': ('dịch vụ không nhận yêu cầu', 'dịch vụ nhận yêu cầu'),
    'thông tin không hợp lệ, thời gian đã qua': ('thông tin không hợp lệ', 'thông tin hợp lệ'),
    'thiếu số sao hoặc nội dung': ('đánh giá không hợp lệ', 'đánh giá hợp lệ'),
    'thiếu thông tin hoặc giấy tờ': ('hồ sơ không hợp lệ', 'hồ sơ hợp lệ'),
    'cơ sở đầu tiên, nhà cung cấp chờ xác minh': ('cơ sở đầu tiên của nhà cung cấp chờ xác minh', 'ngược lại'),
    'vi phạm, bài tìm bạn': ('vi phạm – bài tìm bạn', None),
    'vi phạm, bình luận': ('vi phạm – bình luận', None),
    'vi phạm, tin nhắn': ('vi phạm – tin nhắn', None),
    'đang có hồ sơ chờ xác minh': ('đang có hồ sơ chờ xác minh', 'không có hồ sơ chờ xác minh'),
    'còn cảnh báo': ('còn cảnh báo', 'không còn cảnh báo'),
    'khôi phục': ('khôi phục', 'giữ nguyên quyết định'),
    'địa điểm': ('loai = địa điểm', None), 'cơ sở': ('loai = cơ sở', None), 'dịch vụ': ('loai = dịch vụ', None),
}


EXCL = [{'loai = địa điểm', 'loai = cơ sở', 'loai = dịch vụ'}, {'thông tin cơ sở', 'thông tin chung'},
        {'bài tìm bạn', 'bình luận', 'tin nhắn'}, {'vi phạm – bài tìm bạn', 'vi phạm – bình luận', 'vi phạm – tin nhắn'}]


def one(cond):
    return GUARD.get(cond.strip(), (cond.strip(), None))[0]


def neg(cond):
    """Điều kiện của nhánh còn lại."""
    for k, (e, ok) in GUARD.items():
        if cond.strip() in (k, e) and ok:
            return ok
    c = cond.strip()
    for a, b in (('không còn ', 'còn '), ('không ', ''), ('chưa ', 'đã '), ('đã ', 'chưa '), ('quá ', 'không quá '),
                 ('thiếu ', 'đủ '), ('sai ', 'đúng ')):
        if c.startswith(a) or f' {a}' in c:
            i = c.find(a)
            return (c[:i] + b + c[i + len(a):]).strip()
    return 'không ' + c


def ent(name):
    return name.lstrip(':').rstrip('*')


def step_no(num):
    m = re.match(r'(\d+)', num)
    return int(m.group(1)) if m else None


# ------------------------------------------------------------------ ngoại lệ của SUC theo bước
def suc_ex(uc):
    out = []
    for t in SUC[uc]['ngoai']:
        m = re.match(r'(E\d+)\s*–\s*(.*?)\s*\(tại ([^)]*)\)\s*:?\s*(.*)', t)
        if m:
            steps = [x if x.startswith('A') else int(x) for x in re.findall(r'A\d+|\d+', m.group(3))]
            out.append(dict(code=m.group(1), ten=m.group(2), steps=steps, xu_ly=m.group(4)))
    return out


def svc_sig(service, method):
    for r in SVC:
        if r[0] == service and r[1].startswith(method + '('):
            return r[1]
    return None


# ------------------------------------------------------------------ một sơ đồ (một tác nhân)
def parse_fig(rows):
    actor, view = ent(rows[0][1]), ent(rows[0][2])
    ctl = next(ent(r[2]) for r in rows if 'Controller' in r[2])
    funcs, cur, displays, extra = [], None, [], []
    for num, src, dst, msg in rows:
        s, d = ent(src), ent(dst)
        if s == actor:
            cur = None
            funcs.append(dict(kind='actor', num=num, msg=msg))
        elif d == ctl and s == view:
            g, name, args = split_msg(msg)
            cur = dict(kind='func', num=num, name=name, args=args, guard=g, steps=[], shows=[])
            funcs.append(cur)
        elif s == ctl and d == view:
            g, name, args = split_msg(msg)
            item = dict(num=num, name=name, args=args, guard=g)
            if num[0] in 'AE' and not (cur and num.startswith(cur['num'].split('.')[0] + '.')):
                displays.append(item)                      # A/E ghi riêng ở cuối bảng
            elif cur:
                cur['shows'].append(item)
        elif s == ctl:
            g, name, args = split_msg(msg)
            if cur is None:
                continue
            cur['steps'].append(dict(num=num, ent=None if '(tự gọi)' in dst else d, name=name, args=args, guard=g))
    return actor, view, ctl, funcs, displays


def assign(uc, figs):
    """Gắn ngoại lệ E (theo 'tại bước/tại A…' của SUC) và hiển thị A có điều kiện vào hàm."""
    exs = suc_ex(uc)
    allf = [f for fig in figs for f in fig[3] if f['kind'] == 'func']
    for f in allf:
        f['errors'], f['alts'] = [], []
    for fig in figs:
        actor, view, ctl, funcs, displays = fig
        myf = [f for f in funcs if f['kind'] == 'func']
        for dsp in displays:
            code = re.match(r'([AE]\d+)', dsp['num']).group(1)
            dsp['code'] = code
            if code.startswith('E'):
                ex = next((e for e in exs if e['code'] == code), None)
                targets = []
                for st in (ex['steps'] if ex else []):
                    if isinstance(st, str):
                        targets += [f for f in myf if f['num'].startswith(st + '.')]
                    else:
                        cands = [f for f in allf if step_no(f['num']) and step_no(f['num']) <= st]
                        if cands:
                            best = max(step_no(f['num']) for f in cands)
                            targets += [f for f in cands if step_no(f['num']) == best and f in myf]
                for t in targets:
                    if code not in [e['code'] for e in t['errors']]:
                        t['errors'].append(dict(dsp, ten=ex['ten'] if ex else dsp['guard'], xu_ly=ex['xu_ly'] if ex else ''))
            else:
                cands = [f for f in myf if f['shows']]
                ex_a = [t for t in SUC[uc]['thay'] if t.startswith(code + ' ')]
                st = re.search(r'tại bước (\d+)', ex_a[0]) if ex_a else None
                if st:
                    cands = [f for f in myf if step_no(f['num']) and step_no(f['num']) < int(st.group(1))] or cands
                if cands:
                    cands[-1]['alts'].append(dsp)
    return exs


# ------------------------------------------------------------------ thuật toán của một hàm
def step_text(st):
    if st['ent'] is None:
        return f'Kiểm tra {st["args"]} ({st["num"]})' if st['name'].startswith('kiemTra') else f'{st["name"]}({st["args"]}) ({st["num"]})'
    e, sq = st['ent'], sql_of(st['name'])
    if st['name'].startswith('kiemTra'):
        return f'Đọc {e} để {st["name"]}({st["args"]}) ({st["num"]})'
    if sq == 'SELECT':
        return f'Đọc {e} – {st["name"]}({st["args"]}) ({st["num"]})'
    return f'{VERB[sq]} {e} – {st["name"]}({st["args"]}) ({st["num"]})'


import unicodedata


def plain(t):
    t = unicodedata.normalize('NFD', t.replace('đ', 'd').replace('Đ', 'D'))
    return ''.join(c for c in t if unicodedata.category(c) != 'Mn').lower()


def score(e, st):
    words = set(re.findall(r'[a-z]+', plain((e['guard'] or '') + ' ' + e['ten'])))
    parts = set(w.lower() for w in re.findall(r'[A-Z]?[a-z]+', st['name'] + ' ' + st['args']))
    return len(words & parts)


OVR = {   # (uc, mã E, tên hàm) -> số thông điệp kiểm tra đứng trước nút quyết định; '>n' = sau nhóm nhánh chứa n; 'start'
    ('UC11', 'E1', 'guiBaoCao'): '>3.2',
    ('UC11', 'E2', 'guiBaoCao'): '3.5',
}


def algo_of(f):
    S = f['steps']
    errs = list(f['errors'])
    checks = [i for i, s in enumerate(S) if s['name'].startswith('kiemTra')]
    place, after_run = {}, {}
    free = list(checks)
    match = {}
    for e in errs:
        ov = OVR.get((f['uc'], e['code'], f['name']))
        if ov is not None and ov.startswith('>'):
            j = next(i for i, s_ in enumerate(S) if s_['num'] == ov[1:])
            while j + 1 < len(S) and S[j + 1]['guard']:
                j += 1
            after_run.setdefault(j, []).append(e)
            match[id(e)] = None
            continue
        if ov is not None:
            match[id(e)] = next((i for i, s in enumerate(S) if s['num'] == ov), -1) if ov != 'start' else -1
            if match[id(e)] in free:
                free.remove(match[id(e)])
    for e in errs:
        if id(e) in match:
            continue
        best = max(free, key=lambda i: score(e, S[i]), default=None)
        if best is not None and (score(e, S[best]) > 0 or len(free) >= len([x for x in errs if id(x) not in match])):
            match[id(e)] = best
            free.remove(best)
    for e in errs:
        if id(e) in match and match[id(e)] is None:
            continue
        if id(e) in match:
            place.setdefault(match[id(e)], []).append(e)
        else:
            first_read = next((j for j, s in enumerate(S) if s['ent'] and sql_of(s['name']) == 'SELECT'), None)
            if first_read is None:
                place.setdefault(-1, []).append(e)
            else:
                j = first_read
                while j + 1 < len(S) and S[j]['guard'] and S[j + 1]['guard']:
                    j += 1
                place.setdefault(j, []).append(e)
    # kiểm tra đặt vào bước nằm trong nhóm nhánh -> kiểm tra sau khi ra khỏi cả nhóm nhánh
    for j in [j for j in list(place) if j >= 0 and S[j]['guard'] and not S[j]['name'].startswith('kiemTra')]:
        k = j
        while k + 1 < len(S) and S[k + 1]['guard']:
            k += 1
        after_run.setdefault(k, []).extend(place.pop(j))
    ret_show = next((s for s in f['shows'] if not s['guard']), f['shows'][0] if f['shows'] else None)
    ret = R(f'Trả KetQua({ret_show["args"]})' if ret_show and ret_show['args'] else 'Trả KetQua')
    code = lambda e: f'{f["uc"]}-{e["code"]}'

    def guard_clause(errs_here, rest):
        node = None
        for e in reversed(errs_here):
            cond = one(e.get('cond') or e['guard'] or e['ten'])
            inner = rest if node is None else [node]
            node = If(neg(cond), cond, inner, [R(f'Trả lỗi {code(e)}')])
        return [node]

    def build(idx, top, inbranch=False):
        out, k = [], 0
        while k < len(idx):
            i = idx[k]
            if S[i]['guard'] and not inbranch:
                run = []
                while k < len(idx) and S[idx[k]]['guard'] and not inbranch:
                    run.append(idx[k]); k += 1
                # một dãy có thể gồm nhóm loại trừ và điều kiện độc lập: chỉ xét phần đầu cùng loại
                g0 = one(S[run[0]]['guard'])
                ex0 = next((ex for ex in EXCL if g0 in ex), None)
                cut = 1
                while cut < len(run) and ((ex0 and one(S[run[cut]]['guard']) in ex0) or (not ex0 and one(S[run[cut]]['guard']) == g0)):
                    cut += 1
                if cut < len(run):
                    k -= len(run) - cut
                    run = run[:cut]
                br = {}
                for j in run:
                    br.setdefault(one(S[j]['guard']), []).append(j)
                if not any(set(br) <= ex for ex in EXCL):
                    # điều kiện độc lập: mỗi điều kiện một nút quyết định, nhánh còn lại đi thẳng
                    for g, lst in br.items():
                        out.append(If(g, neg(g), build(lst, False, True), []))
                    if run[-1] in after_run:
                        return out + guard_clause(after_run[run[-1]], build(idx[k:], top, inbranch))
                    continue
                subs = [(g, build(lst, False, True)) for g, lst in br.items()]
                if len(subs) == 1:
                    g, b = subs[0]
                    out.append(If(g, neg(g), b, []))
                elif len(subs) == 2:
                    out.append(If(subs[0][0], subs[1][0], subs[0][1], subs[1][1]))
                else:
                    out.append(Switch(subs))
                if run[-1] in after_run:
                    rest = build(idx[k:], top, inbranch)
                    return out + guard_clause(after_run[run[-1]], rest)
                continue
            out.append(A(step_text(S[i])))
            k += 1
            if i in place:
                rest = build(idx[k:], top, inbranch)
                return out + guard_clause(place[i], rest)
        if top:
            out.append(ret)
        return out

    allidx = list(range(len(S)))
    if -1 in place:
        return guard_clause(place[-1], build(allidx, True))
    return build(allidx, True)


# ------------------------------------------------------------------ sequence của một sơ đồ
def seq_of(fig, uc):
    actor, view, ctl, funcs, displays = fig
    svc = ctl.replace('Controller', 'Service')
    L = [('K', actor, 'actor'), ('V', ':' + view, 'obj'), ('C', ':' + ctl, 'obj'), ('M', f':{svc} (Model)', 'obj'), ('DB', ':CSDL', 'obj')]
    E = []
    for f in funcs:
        if f['kind'] == 'actor':
            g, name, args = split_msg(f['msg'])
            E.append(('m', 'K', 'V', f'{f["num"]}: {name}({args})'))
            continue
        E.append(('m', 'V', 'C', f'{f["num"]}: {label482(svc, f["name"], f["args"])}'))
        E.append(('m', 'C', 'M', f'{f["num"]}.1: {label482(svc, f["name"], f["args"])}'))
        E.extend(seq_steps(f, uc))
        # hiển thị
        alts = f.get('alts', [])
        normal = [s for s in f['shows']]
        if alts:
            for k, a in enumerate(alts):
                E.append(('f' if k == 0 else 'e',) + (('alt', one(a['guard'])) if k == 0 else (one(a['guard']),)))
                E.append(('m', 'C', 'V', f'{a["num"]}: {a["name"]}({a["args"]})'))
            E.append(('e', neg(one(alts[0]['guard']))))
            for s in normal:
                E.append(('m', 'C', 'V', f'{s["num"]}: {s["name"]}({s["args"]})'))
            E.append(('x',))
        else:
            for s in normal:
                if s['guard']:
                    E += [('f', 'opt', one(s['guard'])), ('m', 'C', 'V', f'{s["num"]}: {s["name"]}({s["args"]})'), ('x',)]
                else:
                    E.append(('m', 'C', 'V', f'{s["num"]}: {s["name"]}({s["args"]})'))
    return L, E


def seq_steps(f, uc):
    """Các thông điệp Model → CSDL theo đúng thứ tự thuật toán, ngoại lệ đặt trong khung break."""
    out = []

    def walk(nodes):
        for n in nodes:
            if isinstance(n, A):
                m = re.search(r'\(([\w.]+)\)$', n.text)
                st = next((s for s in f['steps'] if m and s['num'] == m.group(1)), None)
                lp = st and (st['ent'], st['name'], st['args']) in LABEL
                if lp:
                    out.append(('f', 'loop', 'mỗi nguoi trong nguoiTra, dsNguoiChia'))
                if st:
                    out.append(('m', 'M', 'M', f'{st["num"]}: {label47(st)}'))
                if st and st['ent']:
                    sq = sql_of(st['name'])
                    out.append(('m', 'M', 'DB', f'{st["num"]}.1: {sq} {st["ent"]}'))
                    out.append(('r', 'DB', 'M', st['ent'] if sq == 'SELECT' else 'số dòng'))
                if lp:
                    out.append(('x',))
            elif isinstance(n, If):
                if n.else_ and isinstance(n.else_[0], R) and n.else_[0].text.startswith('Trả lỗi'):
                    code = n.else_[0].text.split()[-1]
                    out.append(('f', 'break', n.no))
                    out.append(('r', 'M', 'C', f'lỗi {code}'))
                    e = next(x for x in f['errors'] if code.endswith(x['code']))
                    out.append(('m', 'C', 'V', f'{e["num"]}: {e["name"]}({e["args"]})'))
                    out.append(('x',))
                    walk(n.then)
                elif n.else_:
                    out.append(('f', 'alt', n.yes)); walk(n.then); out.append(('e', n.no)); walk(n.else_); out.append(('x',))
                else:
                    out.append(('f', 'opt', n.yes)); walk(n.then); out.append(('x',))
            elif isinstance(n, Switch):
                for k, (g, b) in enumerate(n.cases):
                    out.append(('f', 'alt', g) if k == 0 else ('e', g)); walk(b)
                out.append(('x',))
            elif isinstance(n, R):
                if not n.text.startswith('Trả lỗi'):
                    out.append(('r', 'M', 'C', 'KetQua'))
    walk(f.get('algo_own', f['algo']))
    return out


MERGE = {   # (uc, tên hàm) -> điều kiện của từng lần xuất hiện (theo thứ tự trong chương 3)
    ('UC06', 'phanHoiLoiMoi'): ['khách nhận lời', 'khách từ chối'],
    ('UC09', 'phanHoi'): ['chấp nhận', 'từ chối'],
    ('UC12', 'danhDau'): ['ketQua khác “Hoàn tác”', 'ketQua = “Hoàn tác”'],
    ('UC13', 'luuPhuongAn'): None,                      # hai lần gọi cùng một luồng
    ('UC08', 'guiTin'): None,                           # khách và nhà cung cấp gọi cùng một hàm
    ('UC18', 'ghiNhanSuDung'): ['ketQua = “Đã dùng”', 'ketQua = “Không đến”'],
    ('UC20', 'xuLyHoSo'): ['ketQua = “Xác minh”', 'ketQua = “Bổ sung”', 'ketQua = “Từ chối”'],
}
MOVE = {('UC16', 'A2'): ('duyet', '5.4')}
# lời gọi có trong thiết kế lớp 4.7 nhưng chương 3 không vẽ: (uc, số thông điệp của hàm) -> bước thêm vào đầu hàm
EXTRA = {('UC01', '1.1'): [dict(num='1.1.2', ent='DiaDiemDuLich', name='layDanhSachDiemDen', args='', guard=None)]}        # bước ghi ở cuối bảng chương 3 -> đặt vào hàm, sau thông điệp


def build_uc(uc):
    figs = [parse_fig(rows) for rows in CH3[uc]]
    for fig in figs:
        for f in fig[3]:
            if f['kind'] != 'func':
                continue
            f['steps'] = EXTRA.get((uc, f['num']), []) + f['steps']
            for st in list(f['steps']):
                mv = MOVE.get((uc, st['num']))
                if mv and f['name'] != mv[0]:
                    f['steps'].remove(st)
                    tgt = next(x for fg in figs for x in fg[3] if x['kind'] == 'func' and x['name'] == mv[0])
                    i = next(i for i, s_ in enumerate(tgt['steps']) if s_['num'] == mv[1])
                    tgt['steps'].insert(i + 1, st)
    exs = assign(uc, figs)
    for fig in figs:
        for f in fig[3]:
            if f['kind'] == 'func':
                f['uc'] = uc
                f['algo'] = algo_of(f)
                f['algo_own'] = f['algo']
                f['nums'] = [f['num']]
                f['unit'] = True
    # gộp hàm trùng tên của cùng một Controller thành một unit
    allf = [f for fig in figs for f in fig[3] if f['kind'] == 'func']
    for (u, name), guards in MERGE.items():
        if u != uc:
            continue
        same = [f for f in allf if f['name'] == name]
        head = same[0]
        head['nums'] = [f['num'] for f in same]
        for f in same[1:]:
            f['unit'] = False
            f['merged_into'] = head
        head['errors_all'] = [e for f in same for e in f['errors']]
        if guards:
            cases = [(g, f['algo']) for g, f in zip(guards, same)]
            head['algo'] = [Switch(cases)] if len(cases) == 3 else [If(cases[0][0], cases[1][0], cases[0][1], cases[1][1])]
    return figs, exs


if __name__ == '__main__':
    import sys
    from activity import to_text
    for uc in sys.argv[1:]:
        figs, exs = build_uc(uc)
        for fig in figs:
            print('##', fig[0], fig[2])
            for f in fig[3]:
                if f['kind'] == 'func':
                    print(' -', f['num'], f['name'], '| E:', [e['code'] for e in f['errors']], '| A:', [a['code'] for a in f['alts']])
                    print('\n'.join('     ' + l for l in to_text(f['algo'])))


def low_first(t):
    w = t.split(' ')[0] if t else ''
    return t[:1].lower() + t[1:] if w and not any(c.isupper() for c in w[1:]) else t
