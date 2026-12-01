# -*- coding: utf-8 -*-
"""Hình 4.37 – sơ đồ lớp thiết kế tổng thể (tầng thực thể) ĐẦY ĐỦ: 48 lớp với thuộc tính có kiểu và phương thức
có chữ ký (Bảng 4.33–4.80; phương thức phạm vi lớp gạch chân), 66 liên kết có hướng ghi bản số hai đầu, hợp thành
(hình thoi đặc ở lớp toàn thể) và 2 kế thừa (tam giác rỗng). Bố cục giữ cột, thứ tự các lớp như Hình 4.37 cũ.

Ghi file draw.io của mục 4.7: các trang biểu đồ trạng thái 4.32–4.36 (từ tach_so_do) + trang 4.37 mới."""
import re, sys, io, copy, runpy, contextlib, collections
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape
import tach_so_do as T

with contextlib.redirect_stdout(io.StringIO()):
    G = runpy.run_path('so_do_lop_chi_tiet.py')      # đọc đặc tả 4.7, liên kết, bản số (dùng chung)
ent, assoc, COMPOSE, GEN, ABSTRACT = G['ent'], G['assoc'], G['COMPOSE'], G['GEN'], G['ABSTRACT']

FS, LH, CW = 12, 16, 6.9
EXTRA = {'PhienDangNhap', 'NhatKyAnToan', 'TaiLieuGiaiTrinh'}      # lớp bổ sung ở 4.5 (nền xám)


def H(s):
    return escape(s)


def A(s):
    return escape(s, {'"': '&quot;'})


def tw(s):
    return int(len(s) * CW) + 22


# ---------------------------------------------------------------- bố cục + mã lớp từ Hình 4.37 cũ
src = ET.parse(T.SRC).getroot()
old = copy.deepcopy(next(d for d in src if d.get('name') == 'Hình 4.37'))
T.scale_page(old, erd=False)
pos, code = {}, {}
for c in old.find('.//root'):
    m = re.search(r'color:#333333">([^<]*)</span><br><span style="font-size:16px">(?:<b>)?(?:<b><i>)?([A-Za-z]+)',
                  c.get('value') or '')
    if m:
        g = c.find('mxGeometry')
        pos[m.group(2)] = (float(g.get('x')), float(g.get('y')))
        code[m.group(2)] = m.group(1)
assert set(pos) == set(ent), set(ent) ^ set(pos)
legend_old = next(c for c in old.find('.//root') if (c.get('value') or '').startswith('Liên kết ghi bản số'))
xs = sorted({round(x) for x, y in pos.values()})
bycol = collections.defaultdict(list)
for n, (x, y) in pos.items():
    bycol[xs.index(round(x))].append(n)
for k in bycol:
    bycol[k].sort(key=lambda n: pos[n][1])


# ---------------------------------------------------------------- nội dung lớp
def content(n):
    e = ent[n]
    at = [a for a in e['attrs']]
    me = [(m, u) for m, u in e['meths']]
    bases = [b for b in e['base'] if b != 'HoSoNguoiDung']
    note = 'kế thừa ' + ', '.join(bases) if bases else ''      # {abstract} đã nằm ở dòng khuôn mẫu
    return at, me, note


size = {}
for n in ent:
    at, me, note = content(n)
    w = max([tw(n) + 30, 230] + [tw(a) for a in at] + [tw(m) for m, _ in me])
    head = 44 + (14 if note else 0)
    size[n] = (w, head + len(at) * LH + 8 + 1 + len(me) * LH + 8, head)
GX, GY = 150, 80
ASPECT = 1.75                         # khung ảnh trên trang ngang: rộng 24,5 cm
order = [n for k in sorted(bycol) for n in bycol[k]]     # thứ tự đọc của hình cũ: từng cột, trên xuống


def flow(ncol):
    """Rải các lớp theo thứ tự vào ncol cột, mỗi cột cao xấp xỉ nhau."""
    total = sum(size[n][1] + GY for n in order)
    cap = total / ncol
    cols, cur, h = [], [], 0
    for n in order:
        if cur and h + size[n][1] / 2 > cap and len(cols) < ncol - 1:
            cols.append(cur)
            cur, h = [], 0
        cur.append(n)
        h += size[n][1] + GY
    cols.append(cur)
    geo, x = {}, 40
    for c in cols:
        y = 40
        for n in c:
            geo[n] = (x, y)
            y += size[n][1] + GY
        x += max(size[n][0] for n in c) + GX
    return geo, x, max(geo[n][1] + size[n][1] for n in geo) + 40


def grid():
    """Giữ đúng ô lưới (hàng, cột) của Hình 4.37 cũ; nới mỗi cột, mỗi hàng vừa lớp lớn nhất trong đó."""
    xs = sorted({round(x) for x, y in pos.values()})
    ys = sorted({round(y) for x, y in pos.values()})
    cw = [max(size[n][0] for n, (x, y) in pos.items() if round(x) == X) for X in xs]
    rh = [max(size[n][1] for n, (x, y) in pos.items() if round(y) == Y) for Y in ys]
    cx = [40 + sum(cw[:i]) + GX * i for i in range(len(cw))]
    ry = [40 + sum(rh[:i]) + GY * i for i in range(len(rh))]
    geo = {n: (cx[xs.index(round(x))], ry[ys.index(round(y))]) for n, (x, y) in pos.items()}
    return geo, cx[-1] + cw[-1] + 40, ry[-1] + rh[-1] + 40


LAYOUT = sys.argv[1] if len(sys.argv) > 1 else 'luoi'
if LAYOUT == 'luoi':
    geo, W, H_ = grid()
else:
    geo, W, H_ = min((flow(k) for k in range(3, 12)), key=lambda r: abs(r[1] / r[2] - ASPECT))

# ---------------------------------------------------------------- vẽ
cells, ecells = [], []
nid = [1]


def new():
    nid[0] += 1
    return 'c%d' % nid[0]


def text_block(lines):
    return A('<div style="line-height:%dpx">%s</div>' % (LH, '<br>'.join(lines))) if lines else ''


ids = {}
for n in ent:
    at, me, note = content(n)
    x, y = geo[n]
    w, h, head = size[n]
    i = new()
    ids[n] = i
    nm = '<i>%s</i>' % H(n) if n in ABSTRACT else H(n)
    val = ('<span style="font-size:11px">%s</span><br><b style="font-size:15px">%s</b>%s'
           % (H(code[n]), nm, '<br><span style="font-size:10px">%s</span>' % H(note) if note else ''))
    fill = '#f2f2f2' if n in EXTRA else '#ffffff'
    cells.append('<mxCell id="%s" value="%s" style="swimlane;html=1;fontStyle=0;align=center;verticalAlign=top;'
                 'startSize=%d;horizontal=1;collapsible=0;childLayout=stackLayout;horizontalStack=0;resizeParent=1;'
                 'resizeLast=0;marginBottom=0;fillColor=%s;swimlaneFillColor=#ffffff;strokeColor=#222222;strokeWidth=1.2;'
                 'fontFamily=Arial;fontColor=#111111;spacingTop=2;" vertex="1" parent="1"><mxGeometry x="%d" y="%d" '
                 'width="%d" height="%d" as="geometry"/></mxCell>' % (i, A(val), head, fill, x, y, w, h))
    tst = ('text;html=1;strokeColor=none;fillColor=none;align=left;verticalAlign=top;spacingLeft=8;spacingTop=2;'
           'whiteSpace=nowrap;overflow=hidden;rotatable=0;fontFamily=Arial;fontSize=%d;fontColor=#111111;' % FS)
    h1 = len(at) * LH + 8
    cells.append('<mxCell id="%s" value="%s" style="%s" vertex="1" parent="%s"><mxGeometry y="%d" width="%d" '
                 'height="%d" as="geometry"/></mxCell>' % (new(), text_block([H(a) for a in at]), tst, i, head, w, h1))
    cells.append('<mxCell id="%s" value="" style="line;strokeWidth=1;fillColor=none;rotatable=0;labelPosition=right;'
                 'points=[];portConstraint=eastwest;strokeColor=#222222;" vertex="1" parent="%s"><mxGeometry y="%d" '
                 'width="%d" height="1" as="geometry"/></mxCell>' % (new(), i, head + h1, w))
    ml = ['<u>%s</u>' % H(m) if u else H(m) for m, u in me]
    cells.append('<mxCell id="%s" value="%s" style="%s" vertex="1" parent="%s"><mxGeometry y="%d" width="%d" '
                 'height="%d" as="geometry"/></mxCell>' % (new(), text_block(ml), tst, i, head + h1 + 1, w,
                                                          len(me) * LH + 8))


def center(n):
    x, y = geo[n]
    return x + size[n][0] / 2, y + size[n][1] / 2


def edge(a, b, style, labels, pts=()):
    i = new()
    arr = ''.join('<mxPoint x="%.1f" y="%.1f"/>' % p for p in pts)
    ecells.append('<mxCell id="%s" value="" style="html=1;rounded=0;strokeColor=#444444;strokeWidth=1.2;%s" edge="1" '
                  'parent="1" source="%s" target="%s"><mxGeometry relative="1" as="geometry">%s</mxGeometry></mxCell>'
                  % (i, style, ids[a], ids[b], '<Array as="points">%s</Array>' % arr if arr else ''))
    for xr, txt in labels:
        ecells.append('<mxCell id="%s" value="%s" style="edgeLabel;html=1;align=center;verticalAlign=middle;resizable=0;'
                      'points=[];fontSize=13;fontFamily=Arial;labelBackgroundColor=#ffffff;" vertex="1" connectable="0" '
                      'parent="%s"><mxGeometry x="%.2f" y="-11" relative="1" as="geometry"><mxPoint as="offset"/>'
                      '</mxGeometry></mxCell>' % (new(), A(txt), i, xr))


dup = collections.Counter(frozenset((h, t)) for h, t, *_ in assoc)
seen = collections.Counter()
for h, t, mh, mt, verb in assoc:
    p = frozenset((h, t))
    seen[p] += 1
    pts = ()
    if dup[p] > 1:                    # hai liên kết cùng cặp lớp: tách đường bằng một điểm gấp lệch sang bên
        (x1, y1), (x2, y2) = center(h), center(t)
        L = ((x2 - x1) ** 2 + (y2 - y1) ** 2) ** 0.5
        off = (seen[p] - 1.5) * 70
        pts = (((x1 + x2) / 2 - (y2 - y1) / L * off, (y1 + y2) / 2 + (x2 - x1) / L * off),)
    if (t, h) in COMPOSE:
        st = 'startArrow=none;endArrow=diamondThin;endFill=1;endSize=18;'
    else:
        st = 'startArrow=none;endArrow=open;endSize=12;'
    edge(h, t, st, [(-0.82, mh), (0.82, mt)], pts)
for sub, sup in GEN:
    edge(sub, sup, 'startArrow=none;endArrow=block;endFill=0;endSize=18;', [])

legend = ('Liên kết có hướng từ lớp giữ tham chiếu, ghi bản số ở hai đầu; hình thoi đặc – hợp thành (ở lớp toàn thể); '
          'tam giác rỗng – kế thừa; phương thức gạch chân – phạm vi lớp; lớp nền xám bổ sung ở 4.5. '
          'Ý nghĩa, ràng buộc của từng thuộc tính, phương thức ở bảng đặc tả 4.7.3.')
cells.append('<mxCell id="%s" value="%s" style="text;html=1;align=left;verticalAlign=top;fontFamily=Arial;fontSize=15;'
             'fontStyle=2;fontColor=#333333;strokeColor=none;fillColor=none;whiteSpace=wrap;" vertex="1" parent="1">'
             '<mxGeometry x="40" y="%d" width="%d" height="26" as="geometry"/></mxCell>' % (new(), A(legend), H_, W - 80))
H_ += 40
page = ET.fromstring(
    '<diagram id="hinh437" name="Hình 4.37. Sơ đồ lớp thiết kế tổng thể"><mxGraphModel dx="1600" dy="900" grid="0" '
    'gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" fold="1" page="1" pageScale="1" pageWidth="%d" '
    'pageHeight="%d" background="#ffffff" math="0" shadow="0"><root><mxCell id="0"/><mxCell id="1" parent="0"/>%s'
    '</root></mxGraphModel></diagram>' % (W, H_, ''.join(ecells + cells)))

# ---------------------------------------------------------------- ghi file mục 4.7
byname = {d.get('name'): d for d in src}
pages = []
for n in range(32, 37):
    d = copy.deepcopy(byname['Hình 4.%d' % n])
    T.fix_labels(d, d.get('name'))
    t = T.drop_title(d.find('.//root'))
    if t:
        d.set('name', t)
    pages.append(d)
pages.append(page)
T.build(pages, T.OUT_47)
print('Hình 4.37: %d lớp, %d thuộc tính, %d phương thức, %d liên kết + %d kế thừa; khung %dx%d (tỉ lệ %.2f)'
      % (len(ent), sum(len(e['attrs']) for e in ent.values()), sum(len(e['meths']) for e in ent.values()),
         len(assoc), len(GEN), W, H_, W / H_))
