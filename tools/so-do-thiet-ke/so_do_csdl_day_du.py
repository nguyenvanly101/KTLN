# -*- coding: utf-8 -*-
"""Hình 4.38 – sơ đồ cơ sở dữ liệu đầy đủ: 52 bảng, mỗi bảng ghi mọi cột cùng kiểu dữ liệu (từ điển dữ liệu
Bảng 4.93–4.144), đánh dấu PK/FK (Bảng 4.148); 74 đường nối cho 78 khóa ngoại, ký hiệu chân quạ theo bản số
(phía cha: ‖ bắt buộc / o| có thể không có; phía con: chân quạ, hoặc o| với khóa ngoại duy nhất).
Bố cục: giữ cột và thứ tự các bảng như hình 4.38 cũ (file draw.io chung)."""
import re, sys, copy, collections
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape
import docx
from docx.table import Table
from docx.text.paragraph import Paragraph

sys.argv = sys.argv[:1] + sys.argv[1:]
import tach_so_do as T

DOCS = T.DOCS
OUT = T.OUT_48
FS, ROW, HEAD = 13, 21, 30


def A(s):
    return escape(s, {'"': '&quot;'})


# ---------------------------------------------------------------- dữ liệu 4.8
db = docx.Document(T.DB)
cols = collections.OrderedDict()
title = None
for el in db.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p':
        m = re.match(r'Bảng 4\.\d+\. Bảng (\w+)$', Paragraph(el, db).text.strip())
        title = m.group(1) if m else None
    elif tag == 'tbl' and title:
        rows = [[c.text.strip() for c in r.cells] for r in Table(el, db).rows[1:]]
        for r in rows:                      # cột tính toán: ghi gọn, biểu thức ở từ điển dữ liệu
            if r[1].startswith('AS '):
                r[1] = 'BIGINT (tính toán)'
        cols[title] = rows
        title = None
fkrows = [[c.text.strip() for c in r.cells] for r in db.tables[63].rows[1:]]
fkcol = collections.defaultdict(set)
for child, col, parent, mult, rel in fkrows:
    for c in col.split(','):
        fkcol[child].add(c.strip())
assert len(cols) == 52, len(cols)

# ---------------------------------------------------------------- bố cục + ký hiệu từ hình cũ (đã sửa)
src = ET.parse(T.SRC).getroot()
old = copy.deepcopy(next(d for d in src if d.get('name') == 'Hình 4.38'))
T.scale_page(old, erd=True)
T.fix_438(old)
cs = list(old.find('.//root'))
kids = collections.defaultdict(list)
for c in cs:
    kids[c.get('parent')].append(c)
pos, tid = {}, {}
for c in cs:
    if c.get('parent') == '1' and (c.get('style') or '').startswith('rounded=0'):
        h = [k.get('value') for k in kids[c.get('id')] if (k.get('style') or '').startswith('rounded=0')]
        if h:
            g = c.find('mxGeometry')
            pos[h[0]] = (float(g.get('x')), float(g.get('y')))
            tid[c.get('id')] = h[0]
marks = []      # (bảng nguồn, bảng đích, ký hiệu nguồn, ký hiệu đích)
for e in cs:
    if e.get('edge') == '1':
        st = e.get('style')
        marks.append((tid[e.get('source')], tid[e.get('target')],
                      re.search(r'startArrow=(\w+)', st).group(1), re.search(r'endArrow=(\w+)', st).group(1)))
legend = next(c.get('value') for c in cs if (c.get('value') or '').startswith('Ký hiệu chân quạ'))
legend_style = next(c.get('style') for c in cs if (c.get('value') or '').startswith('Ký hiệu chân quạ'))

xs = sorted({round(x) for x, y in pos.values()})
colidx = {n: xs.index(round(x)) for n, (x, y) in pos.items()}
bycol = collections.defaultdict(list)
for n in pos:
    bycol[colidx[n]].append(n)
for k in bycol:
    bycol[k].sort(key=lambda n: pos[n][1])


# ---------------------------------------------------------------- kích thước bảng
def tw(s, px=FS):
    return int(len(s) * px * 0.56) + 6


def key(t, r):
    pk = 'PK' in r[3]
    fk = r[0] in fkcol[t]
    return 'PK,FK' if pk and fk else 'PK' if pk else 'FK' if fk else ''


size = {}
for t, rows in cols.items():
    w = max([tw(t, 15) + 30] + [52 + tw(r[0]) + 24 + tw(r[1], 12) + 12 for r in rows])
    size[t] = (max(w, 250), HEAD + len(rows) * ROW + 8)
GX, GY = 110, 70
X, x = {}, 40
for k in sorted(bycol):
    X[k] = x
    x += max(size[n][0] for n in bycol[k]) + GX
geo = {}
for k, names in bycol.items():
    y = 40
    for n in names:
        geo[n] = (X[k], y)
        y += size[n][1] + GY
W = x
H = max(geo[n][1] + size[n][1] for n in geo) + 40

# ---------------------------------------------------------------- vẽ
cells, ecells = [], []
nid = [1]


def new():
    nid[0] += 1
    return 'c%d' % nid[0]


ids = {}
for t, rows in cols.items():
    x, y = geo[t]
    w, h = size[t]
    i = new()
    ids[t] = i
    cells.append('<mxCell id="%s" value="%s" style="swimlane;html=1;fontStyle=1;align=center;verticalAlign=middle;'
                 'startSize=%d;horizontal=1;collapsible=0;fillColor=#e6e6e6;swimlaneFillColor=#ffffff;strokeColor=#222222;'
                 'strokeWidth=1.2;fontFamily=Arial;fontSize=15;fontColor=#111111;" vertex="1" parent="1">'
                 '<mxGeometry x="%d" y="%d" width="%d" height="%d" as="geometry"/></mxCell>' % (i, A(t), HEAD, x, y, w, h))
    for j, r in enumerate(rows):
        ry = HEAD + 4 + j * ROW
        k = key(t, r)
        bold = 'PK' in k
        base = ('text;html=1;strokeColor=none;fillColor=none;verticalAlign=middle;spacingLeft=0;spacingRight=0;'
                'whiteSpace=nowrap;overflow=hidden;fontFamily=Arial;')
        if k:
            cells.append('<mxCell id="%s" value="%s" style="%salign=left;fontSize=11;fontColor=#444444;" vertex="1" '
                         'parent="%s"><mxGeometry x="8" y="%d" width="44" height="%d" as="geometry"/></mxCell>'
                         % (new(), k, base, i, ry, ROW))
        cells.append('<mxCell id="%s" value="%s" style="%salign=left;fontSize=%d;fontColor=#111111;fontStyle=%d;" '
                     'vertex="1" parent="%s"><mxGeometry x="54" y="%d" width="%d" height="%d" as="geometry"/></mxCell>'
                     % (new(), A(r[0]), base, FS, 1 if bold else 0, i, ry, w - 60, ROW))
        cells.append('<mxCell id="%s" value="%s" style="%salign=right;fontSize=12;fontColor=#555555;" vertex="1" '
                     'parent="%s"><mxGeometry x="54" y="%d" width="%d" height="%d" as="geometry"/></mxCell>'
                     % (new(), A(r[1].replace(' IDENTITY(1,1)', ' IDENTITY')), base, i, ry, w - 62, ROW))

for a, b, sa, ea in marks:
    ecells.append('<mxCell id="%s" value="" style="html=1;rounded=0;endFill=0;startFill=0;strokeColor=#555555;'
                  'strokeWidth=1.2;startArrow=%s;startSize=14;endArrow=%s;endSize=14;" edge="1" parent="1" source="%s" '
                  'target="%s"><mxGeometry relative="1" as="geometry"/></mxCell>' % (new(), sa, ea, ids[a], ids[b]))

legend = ('Ký hiệu chân quạ: ba nhánh – nhiều; gạch – một; vòng tròn – có thể không có. Mỗi bảng ghi đủ các cột cùng '
          'kiểu dữ liệu; PK – khóa chính, FK – khóa ngoại; NULL, mặc định và ràng buộc của từng cột ở từ điển dữ liệu (4.8.3).')
cells.append('<mxCell id="%s" value="%s" style="text;html=1;align=left;verticalAlign=top;fontFamily=Arial;fontSize=15;'
             'fontStyle=2;fontColor=#333333;strokeColor=none;fillColor=none;" vertex="1" parent="1"><mxGeometry x="40" '
             'y="%d" width="%d" height="26" as="geometry"/></mxCell>' % (new(), A(legend), H, W - 80))
H += 40
xml = ('<mxfile host="app.diagrams.net" type="device"><diagram id="hinh438" name="Hình 4.38. Sơ đồ cơ sở dữ liệu tổng thể">'
       '<mxGraphModel dx="1600" dy="900" grid="0" gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" fold="1" '
       'page="1" pageScale="1" pageWidth="%d" pageHeight="%d" background="#ffffff" math="0" shadow="0"><root>'
       '<mxCell id="0"/><mxCell id="1" parent="0"/>%s</root></mxGraphModel></diagram></mxfile>'
       % (W, H, ''.join(ecells + cells)))
open(OUT, 'w', encoding='utf-8').write(xml)
print('Hình 4.38: %d bảng, %d cột, %d đường; khung %dx%d (tỉ lệ %.2f) -> %s'
      % (len(cols), sum(len(r) for r in cols.values()), len(marks), W, H, W / H, OUT))
