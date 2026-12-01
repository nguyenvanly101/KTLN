# -*- coding: utf-8 -*-
"""Đối chiếu chéo: phân tích động ↔ 4.7 ↔ 4.8 ↔ các hình (draw.io). In báo cáo lỗi/nghi vấn."""
import re, sys, collections
import xml.etree.ElementTree as ET
import docx

D = r'D:\KLTN\docs'
tk = docx.Document(D + r'\Chương 4 - Mục 4.7 - Thiết kế lớp.docx')
db = docx.Document(D + r'\Chương 4 - Mục 4.8 - Thiết kế cơ sở dữ liệu.docx')
pd = docx.Document(D + r'\Phân tích động - Hành Trình v5.docx')
T, B = tk.tables, db.tables
issues = collections.defaultdict(list)


def say(sec, msg):
    issues[sec].append(msg)


def txt(c):
    return c.text.strip()


# ================================================================ 4.7: đọc
ent = collections.OrderedDict()
for t in T[6:54]:
    m = re.match(r'«entity» (\w+) – gói Model\.(P\d+)(?:; kế thừa (.+))?', txt(t.rows[1].cells[1]))
    e = {'pkg': m.group(2), 'base': m.group(3) or '', 'attrs': [], 'links': [], 'meths': {}, 'msig': []}
    for r in t.rows[2:]:
        k, v = txt(r.cells[0]), txt(r.cells[1])
        if k == 'Thuộc tính':
            a = re.match(r'– (\w+): ([\w\[\]\.\*]+)', v)
            e['attrs'].append((a.group(1), a.group(2)))
        elif k == 'Liên kết':
            a = re.match(r'– (\w+): (\w+) \[([^\]]+)\]', v)
            e['links'].append((a.group(1), a.group(2), a.group(3), txt(r.cells[2])))
        elif k.startswith('Phương thức'):
            a = re.match(r'\+ (\w+)\((.*)\): (.+)$', v)
            if not a:
                say('4.7 đặc tả', '%s: chữ ký phương thức không đúng dạng: %s' % (m.group(1), v))
                continue
            e['meths'][a.group(1)] = v
            e['msig'].append(v)
    ent[m.group(1)] = e
enums = {txt(r.cells[0]): [x.strip().rstrip('†') for x in txt(r.cells[1]).split(',')] for r in T[5].rows[1:]}
vms = {txt(r.cells[0]): txt(r.cells[1]) for r in T[54].rows[1:]}
svc = collections.OrderedDict()
for r in T[55].rows[1:]:
    svc.setdefault(txt(r.cells[0]), []).append((txt(r.cells[1]), txt(r.cells[2]), txt(r.cells[3])))
iface = collections.OrderedDict()
for r in T[56].rows[1:]:
    iface[txt(r.cells[0])] = {'impl': txt(r.cells[1]).split()[0], 'meths': [x.strip() for x in re.split(r';\s+(?=\w+\()', txt(r.cells[2]))],
                              'users': [u.strip() for u in txt(r.cells[3]).split(',')]}
comp = collections.OrderedDict()
for r in T[4].rows[1:]:
    c = [txt(x) for x in r.cells]
    comp[c[0].split()[0]] = {'ctrl': c[2], 'vms': [v.strip() for v in c[3].split(',')], 'svc': c[4].split(':')[0].strip(),
                             'prov': re.findall(r'(I\w+) \(bởi', c[4]), 'used': [u.strip() for u in c[5].split(',') if u.strip().startswith('I')]}
shared = {'ThucTheCoPhienBan', 'ThucTheCoLuotGui', 'KetQua', 'LoiNghiepVu', 'LoiKhongCoQuyen', 'LoiKhongTimThay', 'LoiXungDot',
          'KiemSoatTruyCap', 'XacThucService', 'DuLieuNhap', 'NhatKyService'}

# ================================================================ phân tích động: đọc
buc_of, cur = {}, None
for p in pd.paragraphs:
    m = re.match(r'3\.\d+\. (UC\d+)\.', p.text.strip())
    if m:
        cur = m.group(1)
    m = re.search(r'Gói: (BUC\d+)', p.text)
    if m and cur:
        buc_of[cur] = m.group(1)
uc_of_tab, msgs = [], []
k = 0
for el in pd.element.body.iterchildren():
    pass
# đọc bảng thông điệp theo thứ tự, gắn UC theo tiêu đề gần nhất
from docx.table import Table
from docx.text.paragraph import Paragraph
cur = None
for el in pd.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p':
        m = re.match(r'3\.\d+\. (UC\d+)\.', Paragraph(el, pd).text.strip())
        if m:
            cur = m.group(1)
    elif tag == 'tbl':
        t = Table(el, pd)
        if [txt(c) for c in t.rows[0].cells] == ['STT', 'Từ đối tượng', 'Đến đối tượng', 'Thông điệp']:
            for r in t.rows[1:]:
                msgs.append((cur, txt(r.cells[0]), txt(r.cells[1]).lstrip(':'), txt(r.cells[2]).lstrip(':'), txt(r.cells[3])))
uc_views = {txt(r.cells[0]): [v.strip() for v in txt(r.cells[2]).split(',')] for r in pd.tables[2].rows[1:]}


def mname(msg):
    return re.sub(r'^\[[^\]]*\]\s*', '', msg).split('(')[0].strip()


# ================================================================ A. 4.7 ↔ phân tích động
cnt = collections.Counter()
ctl_ent = [(uc, a, b.rstrip('*'), mname(m)) for uc, s, a, b, m in msgs if a.endswith('Controller') and re.match(r'^[A-Z]\w*\*?$', b) and not b.endswith(('View', 'Controller'))]
miss = [x for x in ctl_ent if x[2] in ent and x[3] not in ent[x[2]]['meths']]
nolass = [x for x in ctl_ent if x[2] not in ent]
say('A. 4.7 ↔ phân tích động', 'Thông điệp điều khiển → thực thể: %d (duy nhất %d); thiếu phương thức ở lớp nhận: %d; lớp không có: %d'
    % (len(ctl_ent), len(set(ctl_ent)), len(set(miss)), len(nolass)))
for x in sorted(set(miss)):
    say('A. 4.7 ↔ phân tích động', '  THIẾU %s.%s() (từ %s, %s)' % (x[2], x[3], x[1], x[0]))
b2c = [(uc, a, b, mname(m)) for uc, s, a, b, m in msgs if a.endswith('View') and b.endswith('Controller')]
svc_of_ctrl = {c['ctrl']: c['svc'] for c in comp.values()}
m2 = []
for uc, a, b, m in b2c:
    names = [s.split('(')[0] for s, _, _ in svc.get(svc_of_ctrl.get(b, ''), [])]
    if m not in names:
        m2.append((uc, a, b, m))
say('A. 4.7 ↔ phân tích động', 'Thông điệp biên → điều khiển: %d (duy nhất %d); thiếu ở Controller/Service: %d'
    % (len(b2c), len(set((b, m) for _, _, b, m in b2c)), len(set(m2))))
for x in sorted(set(m2)):
    say('A. 4.7 ↔ phân tích động', '  THIẾU %s.%s() (từ %s, %s)' % (svc_of_ctrl.get(x[2], x[2]), x[3], x[1], x[0]))
# thông điệp tới lớp thực thể của nhóm khác phải đi qua I<Entity>
cross, cross_bad = set(), set()
for uc, a, b, m in ctl_ent:
    if b not in ent:
        continue
    if 'P0' + buc_of[uc][-1] != ent[b]['pkg']:
        cross.add((uc, b, m))
        i = 'I' + b
        ok = i in iface and any(x.startswith(m + '(') for x in iface[i]['meths']) and i in comp[uc]['used']
        if not ok:
            cross_bad.add((uc, b, m, i in iface, i in comp[uc]['used']))
say('A. 4.7 ↔ phân tích động', 'Thông điệp tới lớp của nhóm khác: %d (duy nhất); không đi qua I<Entity> phù hợp: %d' % (len(cross), len(cross_bad)))
for uc, b, m, hasI, used in sorted(cross_bad):
    say('A. 4.7 ↔ phân tích động', '  %s → %s.%s(): %s' % (uc, b, m, 'I%s chưa có phương thức này' % b if hasI and used else
        ('component chưa khai I%s ở Bảng 4.31' % b if hasI else 'chưa có giao diện I%s' % b)))
# view của phân tích động có ViewModel
for uc, vs in uc_views.items():
    for v in vs:
        if v.replace('View', 'ViewModel') not in vms:
            say('A. 4.7 ↔ phân tích động', '%s: View %s không có ViewModel ở Bảng 4.81' % (uc, v))
    for v in comp[uc]['vms']:
        if v not in vms:
            say('A. 4.7 ↔ phân tích động', '%s: ViewModel %s (Bảng 4.31) không có ở Bảng 4.81' % (uc, v))

# ================================================================ B. 4.7 nội bộ
nE = len(ent)
nVM = len(vms)
cnt30 = {txt(r.cells[1]): txt(r.cells[2]) for r in T[3].rows[1:]}
say('B. 4.7 nội bộ', 'Đếm: lớp thực thể %d, ViewModel %d, Controller %d, Service %d, I<Entity> %d, kiểu liệt kê %d — Bảng 4.30 ghi: %s'
    % (nE, nVM, len(comp), len(svc), len(iface), len(enums), '; '.join('%s=%s' % kv for kv in cnt30.items())))
nlink = sum(len(e['links']) for e in ent.values())
say('B. 4.7 nội bộ', 'Liên kết khai trong đặc tả: %d (+2 kế thừa = %d); 4.7.6 ghi 68' % (nlink, nlink + 2))
for n, e in ent.items():
    for role, tgt, mult, d in e['links']:
        if tgt not in ent:
            say('B. 4.7 nội bộ', '%s liên kết tới lớp không tồn tại %s' % (n, tgt))
# kiểu dùng trong thuộc tính/chữ ký đều được định nghĩa
basic = {'Ma', 'String', 'Date', 'DateTime', 'Time', 'Tien', 'Integer', 'Boolean', 'ToaDo', 'TieuChiTraCuu', 'Tep', 'void',
         'KhoaTep', 'DuLieuNhap'}
known = basic | set(enums) | set(ent) | set(vms) | shared


def types_in(s):
    return set(re.findall(r':\s*([A-Z]\w*)', s))


undef = collections.Counter()
for n, e in ent.items():
    for a, ty in e['attrs']:
        for t0 in types_in(': ' + ty):
            if t0 not in known and not t0.endswith('Item'):
                undef[(t0, n)] += 1
    for s in e['msig']:
        for t0 in types_in(s):
            if t0 not in known and not t0.endswith('Item'):
                undef[(t0, n)] += 1
for s, lst in svc.items():
    for sig, _, _ in lst:
        for t0 in types_in(sig):
            if t0 not in known and not t0.endswith('Item'):
                undef[(t0, s)] += 1
for (t0, where), c in sorted(undef.items()):
    say('B. 4.7 nội bộ', 'Kiểu chưa định nghĩa: %s (ở %s)' % (t0, where))
# kiểu liệt kê: cột "Dùng ở" khớp nơi dùng thực tế
used_enum = collections.defaultdict(set)
for n, e in ent.items():
    for a, ty in e['attrs']:
        if ty in enums:
            used_enum[ty].add(n)
for r in T[5].rows[1:]:
    en, where = txt(r.cells[0]), {w.strip() for w in txt(r.cells[2]).split(',')}
    if used_enum[en] != where:
        say('B. 4.7 nội bộ', 'Kiểu liệt kê %s: Bảng 4.32 ghi dùng ở %s, thực tế thuộc tính ở %s'
            % (en, sorted(where), sorted(used_enum[en]) or '(không thuộc tính nào)'))
# I<Entity>: phương thức có ở lớp hiện thực; người dùng khớp Bảng 4.31
for i, f in iface.items():
    for m in f['meths']:
        nm = m.split('(')[0]
        if nm not in ent[f['impl']]['meths']:
            say('B. 4.7 nội bộ', '%s.%s() không có ở lớp hiện thực %s' % (i, nm, f['impl']))
    users31 = sorted(uc for uc, c in comp.items() if i in c['used'])
    if users31 != sorted(f['users']):
        say('B. 4.7 nội bộ', '%s: Bảng 4.83 ghi component dùng %s; Bảng 4.31 cho %s' % (i, f['users'], users31))
    prov = [uc for uc, c in comp.items() if i in c['prov']]
    if len(prov) != 1:
        say('B. 4.7 nội bộ', '%s: được khai "cung cấp" ở %s component (Bảng 4.31)' % (i, prov or 'không'))
for uc, c in comp.items():
    for u in c['used']:
        if u not in iface:
            say('B. 4.7 nội bộ', '%s dùng %s nhưng Bảng 4.83 không có giao diện này' % (uc, u))
# Service: "→ Lớp" gọi phương thức có ở lớp đó; lớp ghi nằm trong nhóm
for s, lst in svc.items():
    for sig, xl, gd in lst:
        for m in re.finditer(r'(\w+) → (\w+)', xl):
            meth, cls = m.group(1), m.group(2)
            if cls not in ent:
                say('B. 4.7 nội bộ', '%s.%s: gọi lớp không có %s' % (s, sig.split('(')[0], cls))
            elif meth not in ent[cls]['meths']:
                say('B. 4.7 nội bộ', '%s.%s: gọi %s.%s() nhưng lớp không có phương thức này' % (s, sig.split('(')[0], cls, meth))
        for cls in re.findall(r'\b([A-Z]\w+)', gd):
            if cls in ent and not re.search(r'→ %s\b' % cls, xl):
                say('B. 4.7 nội bộ', '%s.%s: cột giao dịch ghi lớp %s nhưng xử lý không có thông điệp tới lớp đó' % (s, sig.split('(')[0], cls))
# ViewModel: tham số của chữ ký Service có trong ViewModel của component
for uc, c in comp.items():
    fields = set()
    for v in c['vms']:
        fields |= set(re.findall(r'(?:^|;\s+)(\w+):', vms.get(v, '')))
    for sig, _, _ in svc[c['svc']]:
        for p, ty in re.findall(r'(\w+): ([\w\[\]\.\*]+)', sig):
            if ty == 'DuLieuNhap':          # dữ liệu biểu mẫu gom từ các trường của ViewModel (Bảng 4.84)
                continue
            if p not in fields:
                say('B. 4.7 nội bộ', '%s.%s: tham số %s không có trong ViewModel %s' % (c['svc'], sig.split('(')[0], p, '/'.join(c['vms'])))

# ================================================================ C. 4.8 ↔ 4.7
rel_schema = {}
for r in B[3].rows[1:]:
    rel_schema[txt(r.cells[0])] = txt(r.cells[1])
dic = collections.OrderedDict()
title = None
from docx.table import Table as TT
for el in db.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p':
        m = re.match(r'Bảng 4\.\d+\. Bảng (\w+)$', Paragraph(el, db).text.strip())
        title = m.group(1) if m else None
    elif tag == 'tbl' and title:
        t = TT(el, db)
        dic[title] = [[txt(c) for c in r.cells] for r in t.rows[1:]]
        title = None
say('C. 4.8 ↔ 4.7', 'Số bảng trong từ điển dữ liệu: %d; lược đồ Bảng 4.88: %d' % (len(dic), len(rel_schema)))
for n in rel_schema:
    if n not in dic:
        say('C. 4.8 ↔ 4.7', 'Quan hệ %s có ở Bảng 4.88 nhưng không có từ điển dữ liệu' % n)
for n in dic:
    if n not in rel_schema:
        say('C. 4.8 ↔ 4.7', 'Bảng %s có từ điển dữ liệu nhưng không có ở Bảng 4.88' % n)
for n in ent:
    if n not in dic:
        say('C. 4.8 ↔ 4.7', 'Lớp %s không có bảng' % n)
# lược đồ 4.88 ↔ cột từ điển
for n, s in rel_schema.items():
    cols = re.findall(r'#?(\w+)(?: \(PK\))?', s.split('(', 1)[1]) if '(' in s else []
    cols = [c for c in cols if c != 'PK']
    if n in dic:
        dc = [r[0] for r in dic[n]]
        if set(cols) != set(dc):
            say('C. 4.8 ↔ 4.7', 'Bảng %s: lược đồ 4.88 khác từ điển – chỉ ở 4.88: %s; chỉ ở từ điển: %s'
                % (n, sorted(set(cols) - set(dc)), sorted(set(dc) - set(cols))))
# thuộc tính lớp → cột
STRUCT = {'viTri': ['ViDo', 'KinhDo']}


def pascal(a):
    return a[0].upper() + a[1:]


fk = [[txt(c) for c in r.cells] for r in B[63].rows[1:]]
fk_cols = collections.defaultdict(set)
for child, col, parent, mult, rel in fk:
    fk_cols[child].add(col)
for n, e in ent.items():
    if n not in dic:
        continue
    cols = [r[0] for r in dic[n]]
    for a, ty in e['attrs']:
        if a == 'ma':
            continue
        cand = [pascal(a)]
        if ty == 'ToaDo':
            cand = ['ViDo', 'KinhDo']
        if ty == 'Tep':
            cand = [pascal(a) + x for x in ('Ten', 'Loai', 'KichThuoc', 'KhoaTep')]
        if ty.endswith('[0..*]') or ty.endswith('[1..*]'):
            continue
        if not all(c in cols for c in cand) and not any(c in cols for c in cand):
            say('C. 4.8 ↔ 4.7', 'Lớp %s: thuộc tính %s: %s không có cột tương ứng trong bảng %s' % (n, a, ty, n))
    # khóa ngoại cho liên kết
    for role, tgt, mult, d in e['links']:
        has = any(p == tgt and c == n for c, col, p, m, r in fk) or \
              any(p == tgt and c == n for c, col, p, m, r in fk)
        if not has:
            # nhiều–nhiều qua bảng trung gian
            mid = [c for c, col, p, m, r in fk if p in (n, tgt) and any(c2 == c and p2 in (n, tgt) and p2 != p for c2, _, p2, _, _ in fk)]
            if not mid and not (tgt in ('TaiKhoan',) and any(c == n for c, *_ in fk)):
                say('C. 4.8 ↔ 4.7', 'Liên kết %s → %s [%s] (%s) chưa thấy khóa ngoại' % (n, tgt, mult, d))
# FK: bản số phía cha ↔ NULL
for child, col, parent, mult, rel in fk:
    row = [r for r in dic.get(child, []) if r[0] == col]
    if not row:
        say('C. 4.8 ↔ 4.7', 'Khóa ngoại %s.%s → %s: cột không có trong từ điển' % (child, col, parent))
        continue
    nn = 'NOT NULL' in row[0][2]
    if (mult == '1') != nn:
        say('C. 4.8 ↔ 4.7', 'Khóa ngoại %s.%s → %s: bản số phía cha %s nhưng cột %s' % (child, col, parent, mult, row[0][2] or 'NULL'))
    if 'FK' not in row[0][3] and 'PK' not in row[0][3]:
        say('C. 4.8 ↔ 4.7', 'Từ điển %s.%s không ghi FK trong cột Ràng buộc' % (child, col))
for t, rows in dic.items():
    for r in rows:
        if 'FK' in r[3] and r[0] not in fk_cols[t]:
            say('C. 4.8 ↔ 4.7', 'Từ điển ghi FK ở %s.%s nhưng Bảng 4.148 không có' % (t, r[0]))
say('C. 4.8 ↔ 4.7', 'Khóa ngoại Bảng 4.148: %d; cặp bảng: %d (văn bản ghi 78 / 74)' % (len(fk), len({(c, p) for c, _, p, _, _ in fk})))
# kiểu liệt kê → CHECK đúng kiểu
for n, e in ent.items():
    for a, ty in e['attrs']:
        if ty in enums and n in dic:
            row = [r for r in dic[n] if r[0] == pascal(a)]
            if row and ty not in row[0][3]:
                say('C. 4.8 ↔ 4.7', '%s.%s kiểu %s nhưng ràng buộc ghi: %s' % (n, pascal(a), ty, row[0][3] or '(trống)'))
# đếm chỉ mục, CHECK
say('C. 4.8 ↔ 4.7', 'Ràng buộc duy nhất Bảng 4.147: %d; chỉ mục Bảng 4.149: %d; CHECK liên thuộc tính 4.146: %d; miền 4.145: %s'
    % (len(B[62].rows) - 1, len(B[64].rows) - 1, len(B[61].rows) - 1, sum(int(txt(r.cells[1])) for r in B[60].rows[1:])))

# ================================================================ D. các hình
src = ET.parse(D + r'\Chương 4 - Mục 4.8 - Sơ đồ cơ sở dữ liệu (draw.io).drawio').getroot()[0].find('.//root')
cells = list(src)
kids = collections.defaultdict(list)
for c in cells:
    kids[c.get('parent')].append(c)
tables, tid2n = {}, {}
for c in cells:
    if c.get('parent') == '1' and (c.get('style') or '').startswith('swimlane'):
        rows = collections.defaultdict(dict)
        for k in kids[c.get('id')]:
            g = k.find('mxGeometry')
            y, x, st = float(g.get('y')), float(g.get('x')), k.get('style') or ''
            part = 'key' if x < 20 else ('type' if 'align=right' in st else 'name')
            rows[y][part] = k.get('value')
        tables[c.get('value')] = [(rows[y].get('key', ''), rows[y].get('name'), rows[y].get('type')) for y in sorted(rows)]
        tid2n[c.get('id')] = c.get('value')
say('D. Hình 4.38', 'Số bảng trên hình: %d; từ điển: %d; cột trên hình: %d; từ điển: %d'
    % (len(tables), len(dic), sum(len(v) for v in tables.values()), sum(len(v) for v in dic.values())))
for n in sorted(set(dic) ^ set(tables)):
    say('D. Hình 4.38', 'Bảng chỉ có ở %s: %s' % ('từ điển' if n in dic else 'hình', n))
fkc = collections.defaultdict(set)
for child, col, parent, mult, rel in fk:
    for c in col.split(','):
        fkc[child].add(c.strip())
for n, rows in tables.items():
    if n not in dic:
        continue
    want = []
    for r in dic[n]:
        k = ('PK,FK' if 'PK' in r[3] and r[0] in fkc[n] else 'PK' if 'PK' in r[3] else 'FK' if r[0] in fkc[n] else '')
        ty = 'BIGINT (tính toán)' if r[1].startswith('AS ') else r[1].replace(' IDENTITY(1,1)', ' IDENTITY')
        want.append((k, r[0], ty))
    if want != rows:
        diff = [(w, g) for w, g in zip(want, rows) if w != g] or [(len(want), len(rows))]
        say('D. Hình 4.38', 'Bảng %s khác từ điển: %s' % (n, diff[:3]))
uq = set()
for r in B[62].rows[1:]:
    m = re.match(r'(\w+) \(([^)]+)\)', txt(r.cells[1]))
    if m and txt(r.cells[2]) in ('—', ''):
        uq.add((m.group(1), m.group(2).replace(' ', '')))
pairs_fk = collections.defaultdict(list)
for child, col, parent, mult, rel in fk:
    pairs_fk[frozenset((child, parent))].append((child, parent, mult, col.replace(' ', '')))
seen = set()
nbad = 0
for e in cells:
    if e.get('edge') != '1':
        continue
    a, b = tid2n.get(e.get('source')), tid2n.get(e.get('target'))
    st = e.get('style')
    end = {a: re.search(r'startArrow=(\w+)', st).group(1), b: re.search(r'endArrow=(\w+)', st).group(1)}
    p = frozenset((a, b))
    seen.add(p)
    if p not in pairs_fk:
        say('D. Hình 4.38', 'Đường nối không ứng với khóa ngoại: %s – %s' % (a, b))
        continue
    fks = pairs_fk[p]
    child, parent = fks[0][0], fks[0][1]
    wp = 'ERmandOne' if any(f[2] == '1' for f in fks) else 'ERzeroToOne'
    one = (child in ('KhachDuLich', 'NhaCungCapDichVu') and parent == 'HoSoNguoiDung') or any((child, f[3]) in uq for f in fks)
    okc = end[child] == 'ERzeroToOne' if one else end[child] in ('ERzeroToMany', 'ERoneToMany')
    if end[parent] != wp or not okc:
        nbad += 1
        say('D. Hình 4.38', '%s – %s: ký hiệu cha %s (đúng %s), con %s' % (child, parent, end[parent], wp, end[child]))
for p in set(pairs_fk) - seen:
    say('D. Hình 4.38', 'Cặp khóa ngoại chưa có đường: %s' % ' – '.join(sorted(p)))
say('D. Hình 4.38', 'Đường nối: %d / cặp khóa ngoại %d; đường sai ký hiệu: %d' % (len(seen), len(pairs_fk), nbad))

# Hình 4.37 (bản phóng to ở file 4.7)
f47 = ET.parse(D + r'\Chương 4 - Mục 4.7 - Sơ đồ thiết kế lớp (draw.io).drawio').getroot()
pg = [d for d in f47 if d.get('name', '').startswith('Hình 4.37')][0].find('.//root')
cs = list(pg)
nm = {}
for c in cs:
    if c.get('parent') == '1' and (c.get('style') or '').startswith('swimlane'):
        m = re.search(r'font-size:15px">(?:<i>)?([A-Za-z]+)', c.get('value') or '')
        nm[c.get('id')] = m.group(1) if m else None
say('D. Hình 4.37', 'Số lớp trên hình: %d (cần 48)' % len([v for v in nm.values() if v]))
for n in sorted(set(ent) - set(nm.values())):
    say('D. Hình 4.37', 'Thiếu lớp %s' % n)
# nội dung từng lớp trên hình = đặc tả (thuộc tính, phương thức, gạch chân)
kid = collections.defaultdict(list)
for c in cs:
    kid[c.get('parent')].append(c)
nsai = 0
for i, n in nm.items():
    if not n:
        continue
    texts = [k.get('value') or '' for k in kid[i] if (k.get('style') or '').startswith('text')]
    import html as _h
    lines = [re.sub(r'<[^>]+>', '', x) for t in texts for x in re.split(r'<br>', _h.unescape(t).replace('<div style="line-height:16px">', '').replace('</div>', ''))]
    lines = [_h.unescape(x) for x in lines if x]
    want_a = ['- %s: %s' % a for a in ent[n]['attrs']]
    if not all(any(l.startswith(w) for l in lines) for w in want_a) or not all(re.sub(r'\s*[~†‡]+$', '', s) in lines for s in ent[n]['msig']):
        nsai += 1
        say('D. Hình 4.37', 'Lớp %s: thuộc tính/phương thức trên hình khác đặc tả' % n)
under = sum(len(re.findall(r'&lt;u&gt;|<u>', k.get('value') or '')) for k in cs)
say('D. Hình 4.37', 'Lớp khớp đặc tả: %d/48; phương thức gạch chân trên hình: %d (đặc tả "(lớp)": 122)' % (48 - nsai, under))
fig_pairs = collections.Counter()
for c in cs:
    if c.get('edge') == '1':
        s, t = nm.get(c.get('source')), nm.get(c.get('target'))
        if s and t:
            fig_pairs[frozenset((s, t))] += 1
spec_pairs = collections.Counter(frozenset((n, l[1])) for n, e in ent.items() for l in e['links'])
spec_pairs.update([frozenset(('KhachDuLich', 'HoSoNguoiDung')), frozenset(('NhaCungCapDichVu', 'HoSoNguoiDung'))])
say('D. Hình 4.37', 'Đường nối giữa hai lớp: %d; đặc tả: %d' % (sum(fig_pairs.values()), sum(spec_pairs.values())))
for p in sorted(set(spec_pairs) | set(fig_pairs), key=sorted):
    if spec_pairs[p] != fig_pairs[p]:
        say('D. Hình 4.37', '%s: đặc tả %d, hình %d' % (' – '.join(sorted(p)), spec_pairs[p], fig_pairs[p]))

# biểu đồ trạng thái 4.32–4.36: trạng thái = giá trị kiểu liệt kê; sự kiện = phương thức
STATE = {'4.32': ('YeuCauDatDichVu', 'TrangThaiYeuCau'), '4.33': ('NhaCungCapDichVu', None),
         '4.34': ('HoSoXacMinhNhaCungCap', 'TrangThaiHoSo'), '4.35': ('KeHoachChuyenDi', 'TrangThaiKeHoach'),
         '4.36': ('BanCapNhat', 'TrangThaiDuyet')}
for d in f47:
    m = re.match(r'Hình (4\.3[2-6])', d.get('name', ''))
    if not m:
        continue
    cls, en = STATE[m.group(1)]
    r = d.find('.//root')
    vals = [re.sub(r'<[^>]+>', ' ', c.get('value') or '').strip() for c in r if c.get('vertex') == '1']
    states = {v for v in vals if v and len(v) < 40 and not re.search(r'[()\[\]/:]', v) and not v.startswith('Biểu đồ')}
    ens = set(enums[en]) if en else set(enums['TrangThaiXacMinh']) | set(enums['TrangThaiQuyenHoatDong'])
    for s in sorted(ens - states):
        say('D. Hình 4.32–4.36', 'Hình %s (%s): thiếu trạng thái "%s"' % (m.group(1), cls, s))
    for s in sorted(states - ens):
        say('D. Hình 4.32–4.36', 'Hình %s (%s): trạng thái/nhãn "%s" không có trong kiểu liệt kê' % (m.group(1), cls, s))
    for v in vals:
        for ev in re.findall(r'\b([a-z]\w+)(?=\(|\s*\[|\s*/|\s*$|,)', v):
            if ev in ('phienBan', 'lyDo', 'qua', 'tác', 'định', 'từ', 'trước', 'phiên') or not re.match(r'^[a-z]+[A-Z]', ev):
                continue
            svc_names = {s.split('(')[0] for lst in svc.values() for s, _, _ in lst}
            if ev not in ent[cls]['meths'] and ev not in svc_names:
                say('D. Hình 4.32–4.36', 'Hình %s (%s): sự kiện %s() không có ở lớp lẫn Service (Bảng 4.82)'
                    % (m.group(1), cls, ev))

# ================================================================ in
for sec in sorted(issues):
    print('\n## ' + sec)
    for x in issues[sec]:
        print('- ' + x)
