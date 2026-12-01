# -*- coding: utf-8 -*-
"""Sơ đồ lớp thiết kế chi tiết (một sơ đồ tổng thể) theo đặc tả mục 4.7.

Nguồn dữ liệu (không tự thêm nội dung):
- 48 lớp thực thể: Bảng 4.33–4.80 (thuộc tính có kiểu, phương thức có chữ ký, "(lớp)" = gạch chân, liên kết).
- ViewModel: Bảng 4.81. Controller/Service: Bảng 4.82 (cùng tên, cùng tham số; Service trả KetQua;
  kiểm tra tự gọi kiemTra… là phương thức private của Service – Bảng 4.27). Giao diện I<Entity>: Bảng 4.83.
- Component, giao diện cung cấp/sử dụng: Bảng 4.31.
- View và thông điệp hiển thị: sơ đồ giao tiếp của phân tích động (Bảng 4.27: hienThi…, thongBao…, baoLoi…
  thành phần hiển thị của View).
- Bản số đầu lớp giữ tham chiếu: phân tích tĩnh (lớp E); lớp S mặc định 0..* (ngoại lệ theo Hình 4.37).
"""
import re, sys, math, collections
import docx
from xml.sax.saxutils import escape

DOCS = sys.argv[1] if len(sys.argv) > 1 else r'D:\KLTN\docs'
TK = DOCS + r'\Chương 4 - Mục 4.7 - Thiết kế lớp.docx'
PD = DOCS + r'\Phân tích động - Hành Trình v5.docx'
PT = DOCS + r'\Phân tích tĩnh - Hành Trình (theo hồ sơ khảo sát) v2.docx'
OUT = DOCS + r'\Chương 4 - Mục 4.7 - Sơ đồ lớp thiết kế chi tiết (draw.io).drawio'

FS, LH, CW = 12, 17, 6.7          # cỡ chữ, chiều cao dòng, độ rộng ký tự trung bình


def tw(s):
    return int(len(s) * CW) + 24


def H(s):
    return escape(s)


def A(s):
    return escape(s, {'"': '&quot;'})


def clean(s):
    return re.sub(r'\s*[~†‡]+\s*$', '', s.strip()).replace('–', '-', 1) if s.strip().startswith('–') else s.strip()


# ============================================================ đọc đặc tả 4.7
tk = docx.Document(TK)
T = tk.tables
ent = collections.OrderedDict()      # tên -> dict
for t in T[6:54]:
    head = t.rows[1].cells[1].text.strip()
    m = re.match(r'«entity» (\w+) – gói Model\.(P\d+)(?:; kế thừa (.+))?', head)
    name, pkg, base = m.group(1), m.group(2), m.group(3) or ''
    e = {'name': name, 'pkg': pkg, 'base': [b.strip() for b in base.split(',') if b.strip()],
         'attrs': [], 'links': [], 'meths': []}
    for r in t.rows[2:]:
        k, v = r.cells[0].text.strip(), r.cells[1].text.strip()
        if k == 'Thuộc tính':
            e['attrs'].append(re.sub(r'\s*[~†‡]+$', '', v).replace('– ', '- ', 1))
        elif k == 'Liên kết':
            lm = re.match(r'– (\w+): (\w+) \[([^\]]+)\]', v)
            e['links'].append((lm.group(1), lm.group(2), lm.group(3), r.cells[2].text.strip()))
        elif k.startswith('Phương thức'):
            e['meths'].append((re.sub(r'\s*[~†‡]+$', '', v), '(lớp)' in k))
    ent[name] = e
ABSTRACT = {'HoSoNguoiDung'}

# ViewModel (Bảng 4.81)
vm = collections.OrderedDict()
for r in T[54].rows[1:]:
    n, s = r.cells[0].text.strip(), r.cells[1].text.strip()
    items = re.split(r';\s+(?=\w+: )', s)
    vm[n] = ['+ ' + re.split(r'\s+–\s+', it)[0].strip() for it in items if ':' in it]

# Service / Controller (Bảng 4.82)
svc = collections.OrderedDict()      # tên service -> list (chữ ký, xử lý)
for r in T[55].rows[1:]:
    s, sig, xl = (c.text.strip() for c in r.cells[:3])
    svc.setdefault(s, []).append((sig, xl))

# Giao diện I<Entity> (Bảng 4.83)
iface = collections.OrderedDict()
for r in T[56].rows[1:]:
    n, impl, ms = (c.text.strip() for c in r.cells[:3])
    iface[n] = {'impl': impl.split()[0], 'meths': [m.strip() for m in re.split(r';\s+(?=\w+\()', ms)]}

# Component (Bảng 4.31)
comp = collections.OrderedDict()
for r in T[4].rows[1:]:
    c = [x.text.strip() for x in r.cells]
    uc = c[0].split()[0]
    used = [u.strip() for u in c[5].split(',') if u.strip().startswith('I')]
    comp[uc] = {'ctrl': c[2], 'vms': [v.strip() for v in c[3].split(',')],
                'svc': c[4].split(':')[0].strip(), 'used': used}

# ============================================================ View (phân tích động)
pd = docx.Document(PD)
uc_views = collections.OrderedDict()
for r in pd.tables[2].rows[1:]:
    uc_views[r.cells[0].text.strip()] = [v.strip() for v in r.cells[2].text.split(',')]
buc_of = {}
cur = None
for p in pd.paragraphs:
    m = re.match(r'3\.\d+\. (UC\d+)\.', p.text.strip())
    if m:
        cur = m.group(1)
    m = re.search(r'Gói: (BUC\d+)', p.text)
    if m and cur:
        buc_of[cur] = m.group(1)
view_ops = collections.defaultdict(list)
for t in pd.tables[3:36]:
    if [c.text.strip() for c in t.rows[0].cells] != ['STT', 'Từ đối tượng', 'Đến đối tượng', 'Thông điệp']:
        continue
    for r in t.rows[1:]:
        a, b, msg = r.cells[1].text.strip(), r.cells[2].text.strip(), r.cells[3].text.strip()
        if a.endswith('Controller') and b.endswith('View'):
            op = '+ ' + re.sub(r'^\[[^\]]*\]\s*', '', msg)
            if op.split('(')[0] not in [o.split('(')[0] for o in view_ops[b[1:]]]:
                view_ops[b[1:]].append(op)

# ============================================================ bản số đầu lớp giữ tham chiếu
pt = docx.Document(PT)
CODE = {'Địa điểm du lịch': 'DiaDiemDuLich', 'Cơ sở dịch vụ': 'CoSoDichVu', 'Dịch vụ du lịch': 'DichVuDuLich',
        'Kế hoạch chuyến đi': 'KeHoachChuyenDi', 'Hoạt động lịch trình': 'HoatDongLichTrinh',
        'Thành viên chuyến đi': 'ThanhVienChuyenDi', 'Khoản chi chuyến đi': 'KhoanChiChuyenDi',
        'Nhu cầu đồng hành': 'NhuCauDongHanh', 'Đề nghị kết nối đồng hành': 'DeNghiKetNoiDongHanh',
        'Tình huống phát sinh': 'TinhHuongPhatSinh', 'Yêu cầu đặt dịch vụ': 'YeuCauDatDichVu',
        'Đề nghị điều chỉnh dịch vụ': 'DeNghiDieuChinhDichVu', 'Tài khoản': 'TaiKhoan',
        'Hồ sơ người dùng': 'HoSoNguoiDung', 'Khách du lịch': 'KhachDuLich',
        'Nhà cung cấp dịch vụ': 'NhaCungCapDichVu', 'Hồ sơ xác minh nhà cung cấp': 'HoSoXacMinhNhaCungCap',
        'Tài liệu xác minh': 'TaiLieuXacMinh', 'Quyết định xác minh': 'QuyetDinhXacMinh'}
static = {}
COMPOSE = set()
for r in pt.tables[32].rows[1:]:
    c = [x.text.strip() for x in r.cells]
    a, b = CODE[c[0][4:]], CODE[c[2][4:]]
    if c[5] == 'Kế thừa':
        continue
    static[(a, b, c[1])] = (c[3], c[4])
    if c[5] == 'Hợp thành':
        COMPOSE.add((a, b))
# lớp S/bổ sung: đầu giữ tham chiếu theo Hình 4.37
S_MULT = {('TienDoChuyenDi', 'KeHoachChuyenDi'): '0..1', ('DanhGiaDichVu', 'YeuCauDatDichVu'): '0..1',
          ('KhoanCoc', 'YeuCauDatDichVu'): '0..1', ('CuocTroChuyen', 'KeHoachChuyenDi'): '0..1'}
COMPOSE |= {('GiaiTrinhNhaCungCap', 'TaiLieuGiaiTrinh')}      # hình thoi ở Hình 4.37

assoc = []        # (holder, target, mult_holder, mult_target, verb)
for e in ent.values():
    for role, tgt, mt, desc in e['links']:
        verb = desc.split('–')[1].strip() if '–' in desc else ''
        mh = None
        for (a, b, v), (ma, mb) in static.items():
            if (a, b) == (tgt, e['name']) and v == verb:
                mh = mb
            elif (a, b) == (e['name'], tgt) and v == verb:
                mh = ma
        if mh is None:
            mh = S_MULT.get((e['name'], tgt), '1' if (e['name'], tgt) == ('HoSoNguoiDung', 'TaiKhoan') else '0..*')
        assoc.append((e['name'], tgt, mh, mt, verb))
GEN = [('KhachDuLich', 'HoSoNguoiDung'), ('NhaCungCapDichVu', 'HoSoNguoiDung')]

# ============================================================ vẽ
cells = []
ecells = []
fcells = []
nid = [1]


def new():
    nid[0] += 1
    return 'c%d' % nid[0]


STY = {'view': ('#dae8fc', '«view»'), 'vm': ('#e1d5e7', '«viewModel»'), 'ctrl': ('#ffe6cc', '«controller»'),
       'isvc': ('#fff2cc', '«interface»'), 'svc': ('#fad9d5', '«service»'), 'ient': ('#fff2cc', '«interface»'),
       'ent': ('#d5e8d4', '«entity»')}


def box_size(name, attrs, meths, extra_head=0):
    lines = attrs + [m for m, _ in meths]
    w = max([tw(name) + 20, 220] + [tw(s) for s in lines])
    h = 46 + extra_head + max(len(attrs) * LH + 8, 10) + 1 + max(len(meths) * LH + 8, 10)
    return w, h


def comp_text(lines):
    if not lines:
        return ''
    return A('<div style="line-height:%dpx">%s</div>' % (LH, '<br>'.join(lines)))


def draw_box(kind, name, attrs, meths, x, y, w, italic=False, note=''):
    """meths: list (chữ ký, gạch chân?)"""
    fill, stereo = STY[kind]
    head = 46 + (14 if note else 0)
    h1 = max(len(attrs) * LH + 8, 10)
    h2 = max(len(meths) * LH + 8, 10)
    Ht = head + h1 + 1 + h2
    i = new()
    nm = '<i>%s</i>' % H(name) if italic else H(name)
    val = ('<span style="font-size:11px;font-weight:normal">%s</span><br><b style="font-size:14px">%s</b>%s'
           % (H(stereo), nm, '<br><span style="font-size:10px;font-weight:normal">%s</span>' % H(note) if note else ''))
    cells.append('<mxCell id="%s" value="%s" style="swimlane;html=1;fontStyle=0;align=center;verticalAlign=top;'
                 'childLayout=stackLayout;horizontal=1;startSize=%d;horizontalStack=0;resizeParent=1;'
                 'resizeParentMax=0;resizeLast=0;collapsible=0;marginBottom=0;whiteSpace=wrap;fillColor=%s;'
                 'swimlaneFillColor=#ffffff;strokeColor=#333333;strokeWidth=1.2;fontFamily=Arial;spacingTop=2;" '
                 'vertex="1" parent="1"><mxGeometry x="%d" y="%d" width="%d" height="%d" as="geometry"/></mxCell>'
                 % (i, A(val), head, fill, x, y, w, Ht))
    tst = ('text;html=1;strokeColor=none;fillColor=none;align=left;verticalAlign=top;spacingLeft=8;spacingTop=2;'
           'whiteSpace=nowrap;overflow=hidden;rotatable=0;fontFamily=Arial;fontSize=%d;' % FS)
    cells.append('<mxCell id="%s" value="%s" style="%s" vertex="1" parent="%s"><mxGeometry y="%d" width="%d" '
                 'height="%d" as="geometry"/></mxCell>' % (new(), comp_text([H(a) for a in attrs]), tst, i, head, w, h1))
    cells.append('<mxCell id="%s" value="" style="line;strokeWidth=1;fillColor=none;align=left;verticalAlign=middle;'
                 'rotatable=0;labelPosition=right;points=[];portConstraint=eastwest;strokeColor=#333333;" vertex="1" '
                 'parent="%s"><mxGeometry y="%d" width="%d" height="1" as="geometry"/></mxCell>' % (new(), i, head + h1, w))
    ml = ['<u>%s</u>' % H(m) if u else H(m) for m, u in meths]
    cells.append('<mxCell id="%s" value="%s" style="%s" vertex="1" parent="%s"><mxGeometry y="%d" width="%d" '
                 'height="%d" as="geometry"/></mxCell>' % (new(), comp_text(ml), tst, i, head + h1 + 1, w, h2))
    return i, Ht


def edge(s, t, style, labels=()):
    i = new()
    ecells.append('<mxCell id="%s" value="" style="html=1;rounded=0;strokeColor=#444444;strokeWidth=1.1;%s" edge="1" '
                 'parent="1" source="%s" target="%s"><mxGeometry relative="1" as="geometry"/></mxCell>'
                 % (i, style, s, t))
    for x, txt in labels:
        ecells.append('<mxCell id="%s" value="%s" style="edgeLabel;html=1;align=center;verticalAlign=middle;'
                     'resizable=0;points=[];fontSize=12;fontFamily=Arial;labelBackgroundColor=#ffffff;" vertex="1" '
                     'connectable="0" parent="%s"><mxGeometry x="%.2f" y="-10" relative="1" as="geometry">'
                     '<mxPoint as="offset"/></mxGeometry></mxCell>' % (new(), A(txt), i, x))


# ---- nội dung từng lớp
def svc_lines(sname):
    pub, priv = [], []
    for sig, xl in svc[sname]:
        pub.append(('+ %s: KetQua' % sig, False))
        for part in xl.split(';'):
            part = re.sub(r'^\s*\[[^\]]*\]\s*', '', part.strip())
            if re.match(r'^kiemTra\w*$', part):
                p = '- %s(): Boolean' % part
                if (p, False) not in priv:
                    priv.append((p, False))
    return pub, priv


def svc_targets(sname):
    out = []
    for sig, xl in svc[sname]:
        for m in re.finditer(r'→ (\w+)', xl):
            if m.group(1) in ent and m.group(1) not in out:
                out.append(m.group(1))
    return out


content = {}       # tên -> (kind, attrs, meths, italic, note)
for uc, c in comp.items():
    for v in uc_views[uc]:
        content[v] = ('view', [], [(o, False) for o in view_ops[v]], False, '')
    for m in c['vms']:
        content[m] = ('vm', vm.get(m, []), [], False, '')
    pub, priv = svc_lines(c['svc'])
    content[c['ctrl']] = ('ctrl', ['- service: I%s' % c['svc']], [(p.replace(': KetQua', ''), u) for p, u in pub], False, '')
    content['I' + c['svc']] = ('isvc', [], pub, False, '')
    content[c['svc']] = ('svc', [], pub + priv, False, '')
for n, f in iface.items():
    content[n] = ('ient', [], [('+ ' + m, False) for m in f['meths']], False, '')
for n, e in ent.items():
    note = ('{abstract}' if n in ABSTRACT else '') + ((' ' if n in ABSTRACT else '') + 'kế thừa ' + ', '.join(
        b for b in e['base'] if b != 'HoSoNguoiDung') if [b for b in e['base'] if b != 'HoSoNguoiDung'] else '')
    content[n] = ('ent', e['attrs'], e['meths'], n in ABSTRACT, note.strip())
size = {}
for n, (k, at, me, it, note) in content.items():
    w, h = box_size(n, at, me, 14 if note else 0)
    size[n] = (w, h)

# ---- bố cục: băng ngang theo gói (BUC0k ↔ Model.P0k)
GAPX, GAPY, BAND_GAP = 90, 40, 220
bands = collections.OrderedDict()
for uc in comp:
    bands.setdefault(buc_of[uc], []).append(uc)
BUC_NAME = {'BUC01': 'Tra cứu thông tin du lịch', 'BUC02': 'Lập kế hoạch chuyến đi', 'BUC03': 'Tìm người đồng hành',
            'BUC04': 'Xử lý tình huống phát sinh trong chuyến đi', 'BUC05': 'Công bố thông tin dịch vụ du lịch',
            'BUC06': 'Đặt dịch vụ du lịch', 'BUC07': 'Quản lý nhà cung cấp dịch vụ'}
colw = {k: 0 for k in ('vm', 'view', 'ctrl', 'isvc', 'svc', 'ient')}
for n, (k, *_r) in content.items():
    if k in colw:
        colw[k] = max(colw[k], size[n][0])
X = {}
x = 80
for k in ('vm', 'view', 'ctrl', 'isvc', 'svc'):
    X[k] = x
    x += colw[k] + (GAPX if k != 'svc' else 260)
X['ient'] = x
X['ent'] = x + colw['ient'] + 200
ENT_W = max(size[n][0] for n in ent)
pos, geo = {}, {}
y = 80
frames = []
for buc, ucs in bands.items():
    top = y
    ys = top + 50
    # cụm component
    for uc in ucs:
        c = comp[uc]
        views = uc_views[uc]
        pairs = []
        for v in views:
            m = v.replace('View', 'ViewModel')
            pairs.append((v, m if m in content else None))
        hp = sum(max(size[v][1], size[m][1] if m else 0) for v, m in pairs) + GAPY * (len(pairs) - 1)
        hr = max(hp, size[c['ctrl']][1], size['I' + c['svc']][1], size[c['svc']][1])
        yy = ys
        for v, m in pairs:
            ph = max(size[v][1], size[m][1] if m else 0)
            geo[v] = (X['view'], yy)
            if m:
                geo[m] = (X['vm'], yy)
            yy += ph + GAPY
        geo[c['ctrl']] = (X['ctrl'], ys)
        geo['I' + c['svc']] = (X['isvc'], ys)
        geo[c['svc']] = (X['svc'], ys)
        ys += hr + 90
    left_bottom = ys - 90
    # thực thể của gói, xếp lưới cột
    pk = 'P0' + buc[-1]
    es = [n for n, e in ent.items() if e['pkg'] == pk]
    tot = sum(size[e][1] for e in es) + GAPY * len(es)
    avail = max(left_bottom - top - 50, 900)
    ncol = max(1, min(6, math.ceil(tot / avail)))
    cols = [[] for _ in range(ncol)]
    hcol = [0] * ncol
    for e in es:
        j = hcol.index(min(hcol))
        cols[j].append(e)
        hcol[j] += size[e][1] + GAPY
    ent_bottom = top
    for j, col in enumerate(cols):
        yy = top + 50
        for e in col:
            geo[e] = (X['ent'] + j * (ENT_W + 160), yy)
            yy += size[e][1] + GAPY
        ent_bottom = max(ent_bottom, yy)
    # giao diện I<Entity> của gói: cạnh lớp hiện thực
    yi = top + 50
    for n, f in iface.items():
        if f['impl'] in es:
            yi = max(yi, geo[f['impl']][1])
            geo[n] = (X['ient'], yi)
            yi += size[n][1] + GAPY
    bottom = max(left_bottom, ent_bottom, yi)
    frames.append((buc, top, bottom + 30, ncol))
    y = bottom + BAND_GAP

right = max(gx + size[n][0] for n, (gx, gy) in geo.items()) + 60
for buc, top, bottom, ncol in frames:
    fcells.append('<mxCell id="%s" value="%s" style="shape=folder;fontStyle=1;tabWidth=420;tabHeight=34;tabPosition=left;'
                 'html=1;boundedLbl=1;labelInHeader=1;container=0;align=left;verticalAlign=top;spacingLeft=10;'
                 'fillColor=none;strokeColor=#999999;dashed=1;fontSize=15;fontFamily=Arial;fontColor=#555555;" '
                 'vertex="1" parent="1"><mxGeometry x="40" y="%d" width="%d" height="%d" as="geometry"/></mxCell>'
                 % (new(), A('%s. %s – Model.P0%s' % (buc, BUC_NAME[buc], buc[-1])), top - 20, right - 40, bottom - top + 20))
for n, (k, at, me, it, note) in content.items():
    gx, gy = geo[n]
    pos[n], _ = draw_box(k, n, at, me, gx, gy, size[n][0], it, note)

# ---- quan hệ
LR = 'exitX=1;exitY=0.5;exitDx=0;exitDy=0;entryX=0;entryY=0.5;entryDx=0;entryDy=0;edgeStyle=orthogonalEdgeStyle;'
for uc, c in comp.items():
    for v in uc_views[uc]:
        m = v.replace('View', 'ViewModel')
        if m in pos:   # View → ViewModel (liên kết có hướng)
            edge(pos[v], pos[m], 'endArrow=open;endSize=10;exitX=0;exitY=0.25;exitDx=0;exitDy=0;entryX=1;entryY=0.25;'
                 'entryDx=0;entryDy=0;edgeStyle=orthogonalEdgeStyle;', [(-0.7, '1'), (0.7, '1')])
        edge(pos[v], pos[c['ctrl']], 'endArrow=open;endSize=10;dashed=1;' + LR, [(0, '«use»')])
    edge(pos[c['ctrl']], pos['I' + c['svc']], 'endArrow=open;endSize=10;' + LR, [(0.6, 'service')])
    edge(pos[c['svc']], pos['I' + c['svc']], 'endArrow=block;endFill=0;endSize=14;dashed=1;'
         'exitX=0;exitY=0.15;exitDx=0;exitDy=0;entryX=1;entryY=0.15;entryDx=0;entryDy=0;edgeStyle=orthogonalEdgeStyle;')
    used = set(c['used'])
    seen = set()
    for t in svc_targets(c['svc']):
        tgt = 'I' + t if 'I' + t in used else t
        if tgt in seen or tgt not in pos:
            continue
        seen.add(tgt)
        edge(pos[c['svc']], pos[tgt], 'endArrow=open;endSize=10;dashed=1;strokeColor=#7a7a7a;')
for n, f in iface.items():
    edge(pos[f['impl']], pos[n], 'endArrow=block;endFill=0;endSize=14;dashed=1;'
         'exitX=0;exitY=0.06;exitDx=0;exitDy=0;entryX=1;entryY=0.5;entryDx=0;entryDy=0;')
for h, t, mh, mt, verb in assoc:
    if (t, h) in COMPOSE:     # t là toàn thể: hình thoi ở phía t
        st = 'startArrow=none;endArrow=diamondThin;endFill=1;endSize=16;'
    else:
        st = 'endArrow=open;endSize=10;'
    edge(pos[h], pos[t], st, [(-0.85, mh), (0.85, mt)])
for sub, sup in GEN:
    edge(pos[sub], pos[sup], 'endArrow=block;endFill=0;endSize=16;')

xml = ('<mxfile host="app.diagrams.net" type="device"><diagram id="lop-chi-tiet" name="Sơ đồ lớp thiết kế chi tiết">'
       '<mxGraphModel dx="1600" dy="900" grid="0" gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" '
       'fold="1" page="0" pageScale="1" math="0" shadow="0"><root><mxCell id="0"/><mxCell id="1" parent="0"/>%s'
       '</root></mxGraphModel></diagram></mxfile>' % ''.join(fcells + ecells + cells))
open(OUT, 'w', encoding='utf-8').write(xml)
cnt = collections.Counter(k for k, *_ in content.values())
print('lớp:', dict(cnt), '| tổng', sum(cnt.values()))
print('liên kết thực thể:', len(assoc), '+ kế thừa', len(GEN))
print('View thiếu ViewModel:', [v for uc in comp for v in uc_views[uc] if v.replace('View', 'ViewModel') not in content])
print('ViewModel thừa:', [m for m in vm if m not in content])
print('kích thước:', right, y)
print('->', OUT)
