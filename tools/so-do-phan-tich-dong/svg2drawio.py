# -*- coding: utf-8 -*-
"""Dựng lại biểu đồ lớp BCE (Hình 34–41) y hệt bản SVG nhúng trong 'Phân tích động - Hành Trình v5.docx'
thành file draw.io chỉnh sửa được: giữ nguyên vị trí, kích thước ô, chữ và đường nối."""
import re, sys, zipfile
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

DOCS = sys.argv[1] if len(sys.argv) > 1 else r'D:\KLTN\docs'
SRC = DOCS + r'\Phân tích động - Hành Trình v5.docx'
OUT = DOCS + r'\Phân tích động - Biểu đồ lớp BCE (draw.io).drawio'
NS = '{http://www.w3.org/2000/svg}'


def attr(s):
    return escape(s, {'"': '&quot;'})


def h(s):                      # chữ thường trong nhãn html=1
    return escape(s)


# ---------------------------------------------------------------- tìm SVG + chú thích hình
z = zipfile.ZipFile(SRC)
relx = z.read('word/_rels/document.xml.rels').decode('utf8')
rels = {}
for m in re.finditer(r'<Relationship [^>]*>', relx):
    t = m.group(0)
    rels[re.search(r'Id="([^"]+)"', t).group(1)] = re.search(r'Target="([^"]+)"', t).group(1)
doc = z.read('word/document.xml').decode('utf8')
figs = []
for m in re.finditer(r'svgBlip[^>]*r:embed="(rId\d+)"', doc):
    plain = re.sub(r'<[^>]+>', '', doc[m.end():m.end() + 20000])
    cap = re.search(r'Hình (\d+)\. (Biểu đồ lớp BCE.*?)(?=\d+\.\d|$)', plain)
    if cap:
        figs.append((cap.group(1), cap.group(2).strip(), 'word/' + rels[m.group(1)]))


def pts(s):
    return [tuple(float(v) for v in p.split(',')) for p in s.split()]


def convert(svg_bytes, name):
    root = ET.fromstring(svg_bytes)
    els = list(root)
    W, H = float(root.get('width')), float(root.get('height'))
    cells = []
    nid = [1]

    def new():
        nid[0] += 1
        return 'c%d' % nid[0]

    # ---- gom phần tử thành ô lớp / tác nhân / đường nối
    boxes, actors, polys = [], [], []
    i = 0
    while i < len(els):
        e = els[i]
        tag = e.tag.replace(NS, '')
        if tag == 'rect' and e.get('width') != '100%' and e.get('fill') == '#fff':
            x, y, w, hh = (float(e.get(k)) for k in ('x', 'y', 'width', 'height'))
            hd = els[i + 1]
            box = {'x': x, 'y': y, 'w': w, 'h': hh, 'hh': float(hd.get('height')), 'fill': hd.get('fill'),
                   'stereo': '', 'name': '', 'attrs': [], 'meths': [], 'line': None}
            j = i + 2
            while j < len(els):
                t = els[j]
                tg = t.tag.replace(NS, '')
                if tg == 'text' and t.get('font-style') == 'italic' and not box['stereo']:
                    box['stereo'] = t.text
                elif tg == 'text' and t.get('font-weight') == 'bold' and not box['name']:
                    box['name'] = t.text
                elif tg == 'line' and box['line'] is None and abs(float(t.get('x1')) - x) < 0.5:
                    box['line'] = float(t.get('y1'))
                elif tg == 'text' and (t.text or '').startswith(('- ', '+ ')) and \
                        abs(float(t.get('x')) - x - 10) < 1:
                    (box['attrs'] if box['line'] is None else box['meths']).append((t.text, float(t.get('y'))))
                else:
                    break
                j += 1
            boxes.append(box)
            i = j
            continue
        if tag == 'circle':
            cx, cy = float(e.get('cx')), float(e.get('cy'))
            lab = els[i + 5]
            actors.append({'cx': cx, 'cy': cy, 'name': lab.text})
            i += 6
            continue
        if tag == 'polyline':
            polys.append(pts(e.get('points')))
        i += 1

    # ---- ô lớp
    for b in boxes:
        b['id'] = new()
        line = b['line'] if b['line'] is not None else b['y'] + b['hh'] + 10
        head = b['hh']
        h1 = line - (b['y'] + head)
        h2 = b['y'] + b['h'] - line
        st = ('swimlane;html=1;fontStyle=0;align=center;verticalAlign=top;childLayout=stackLayout;horizontal=1;'
              'startSize=%g;horizontalStack=0;resizeParent=1;resizeParentMax=0;resizeLast=0;collapsible=0;'
              'marginBottom=0;whiteSpace=wrap;fillColor=%s;swimlaneFillColor=#ffffff;strokeColor=#333333;'
              'strokeWidth=1.5;fontFamily=Arial;spacingTop=2;' % (head, b['fill']))
        val = ('<span style="font-size:13px;font-style:italic;color:#333333">%s</span><br>'
               '<b style="font-size:16px">%s</b>' % (h(b['stereo']), h(b['name'])))
        cells.append('<mxCell id="%s" value="%s" style="%s" vertex="1" parent="1"><mxGeometry x="%g" y="%g" '
                      'width="%g" height="%g" as="geometry"/></mxCell>'
                      % (b['id'], attr(val), st, b['x'], b['y'], b['w'], b['h']))
        tst = ('text;html=1;strokeColor=none;fillColor=none;align=left;verticalAlign=top;spacingLeft=10;'
               'spacingTop=1;whiteSpace=nowrap;overflow=hidden;rotatable=0;fontFamily=Arial;fontSize=14;')
        lst = ('line;strokeWidth=1.2;fillColor=none;align=left;verticalAlign=middle;spacingTop=-1;rotatable=0;'
               'labelPosition=right;points=[];portConstraint=eastwest;strokeColor=#333333;')

        def body(lines):
            if not lines:
                return ''
            return attr('<div style="line-height:19px">%s</div>' % '<br>'.join(h(t) for t, _ in lines))
        cells.append('<mxCell id="%s" value="%s" style="%s" vertex="1" parent="%s"><mxGeometry y="%g" '
                     'width="%g" height="%g" as="geometry"/></mxCell>' % (new(), body(b['attrs']), tst, b['id'],
                                                                         head, b['w'], h1))
        cells.append('<mxCell id="%s" value="" style="%s" vertex="1" parent="%s"><mxGeometry y="%g" width="%g" '
                     'height="1" as="geometry"/></mxCell>' % (new(), lst, b['id'], head + h1, b['w']))
        cells.append('<mxCell id="%s" value="%s" style="%s" vertex="1" parent="%s"><mxGeometry y="%g" '
                     'width="%g" height="%g" as="geometry"/></mxCell>' % (new(), body(b['meths']), tst, b['id'],
                                                                         head + h1 + 1, b['w'], h2 - 1))
    # ---- tác nhân: hình người cao 50 (đầu r=8, chân tới cy+42), nhãn bên dưới
    for a in actors:
        a['id'] = new()
        a['x'], a['y'], a['w'], a['h'] = a['cx'] - 14, a['cy'] - 8, 28, 50
        cells.append('<mxCell id="%s" value="%s" style="shape=umlActor;verticalLabelPosition=bottom;'
                     'verticalAlign=top;html=1;outlineConnect=0;strokeWidth=1.5;strokeColor=#222222;fontStyle=1;'
                     'fontSize=15;fontFamily=Arial;spacingTop=-4;" vertex="1" parent="1"><mxGeometry x="%g" y="%g" '
                     'width="%g" height="%g" as="geometry"/></mxCell>'
                     % (a['id'], attr(h(a['name'])), a['x'], a['y'], a['w'], a['h']))

    # ---- đường nối: gắn vào ô ở hai đầu, giữ nguyên các điểm gấp
    def owner(p):
        x, y = p
        for b in boxes:
            if b['y'] - 0.5 <= y <= b['y'] + b['h'] + 0.5 and (abs(x - b['x']) < 1 or abs(x - b['x'] - b['w']) < 1):
                return b
        best = min(actors, key=lambda a: abs(a['cy'] + 15 - y) + abs(a['cx'] - x) * 0.2) if actors else None
        return best

    for pl in polys:
        s, t = owner(pl[0]), owner(pl[-1])
        fx = lambda o, p: ((p[0] - o['x']) / o['w'], (p[1] - o['y']) / o['h'])
        ex, ey = fx(s, pl[0])
        nx, ny = fx(t, pl[-1])
        st = ('endArrow=none;html=1;rounded=0;edgeStyle=none;strokeWidth=1.2;strokeColor=#555555;'
              'exitX=%.5f;exitY=%.5f;exitDx=0;exitDy=0;exitPerimeter=0;'
              'entryX=%.5f;entryY=%.5f;entryDx=0;entryDy=0;entryPerimeter=0;' % (ex, ey, nx, ny))
        mid = ''.join('<mxPoint x="%g" y="%g"/>' % q for q in pl[1:-1])
        cells.append('<mxCell id="%s" value="" style="%s" edge="1" parent="1" source="%s" target="%s">'
                     '<mxGeometry relative="1" as="geometry"><Array as="points">%s</Array></mxGeometry></mxCell>'
                     % (new(), st, s['id'], t['id'], mid))
    xml = ('<diagram id="%s" name="%s"><mxGraphModel dx="1600" dy="900" grid="0" gridSize="10" guides="1" '
           'tooltips="1" connect="1" arrows="1" fold="1" page="1" pageScale="1" pageWidth="%d" pageHeight="%d" '
           'background="#ffffff" math="0" shadow="0"><root><mxCell id="0"/><mxCell id="1" parent="0"/>%s</root>'
           '</mxGraphModel></diagram>' % (attr(name[:20]), attr(name), W, H, ''.join(cells)))
    return xml, len(boxes), len(actors), len(polys)


pages = []
for num, title, path in figs:
    short = title.replace('Biểu đồ lớp BCE – ', '').replace('Biểu đồ lớp BCE ', '')
    xml, nb, na, ne = convert(z.read(path), 'Hình %s. %s' % (num, short[0].upper() + short[1:]))
    pages.append(xml)
    print('Hình', num, short, '| lớp', nb, '| tác nhân', na, '| đường', ne)
open(OUT, 'w', encoding='utf-8').write('<mxfile host="app.diagrams.net" type="device">%s</mxfile>' % ''.join(pages))
print('->', OUT)
