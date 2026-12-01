"""Dựng lại y hệt 8 sơ đồ SUC (Hình 1–8) từ SVG nhúng trong 'Đặc tả SUC - Hành Trình.docx',
thêm các quan hệ «liên quan» theo mục "Quan hệ với SUC khác", rồi xuất PNG (Pillow) và trang draw.io."""
import math
import re
import zipfile
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape
from PIL import Image, ImageDraw, ImageFont

NS = '{http://www.w3.org/2000/svg}'
FONT = {False: 'C:/Windows/Fonts/arial.ttf', True: 'C:/Windows/Fonts/arialbd.ttf'}
FONTI = 'C:/Windows/Fonts/ariali.ttf'
REL = '#0f766e'          # màu quan hệ «liên quan»


def load_figures(docx):
    z = zipfile.ZipFile(docx)
    relx = z.read('word/_rels/document.xml.rels').decode('utf8')
    rels = {}
    for m in re.finditer(r'<Relationship [^>]*>', relx):
        t = m.group(0)
        rels[re.search(r'Id="([^"]+)"', t).group(1)] = re.search(r'Target="([^"]+)"', t).group(1)
    doc = z.read('word/document.xml').decode('utf8')
    figs = {}
    for m in re.finditer(r'svgBlip[^>]*r:embed="(rId\d+)"', doc):
        plain = re.sub(r'<[^>]+>', '', doc[m.end():m.end() + 6000])
        cap = re.search(r'Hình (\d+)\. (Sơ đồ SUC (?:tổng quát|gói BUC0\d\. [^0-9]*?))(?=Hình \d|\d\.|$)', plain)
        if cap:
            figs[int(cap.group(1))] = (cap.group(2).strip(), z.read('word/' + rels[m.group(1)]))
    return figs


# ------------------------------------------------------------------ mô hình phần tử
def parse_svg(data):
    root = ET.fromstring(data)
    W, H = float(root.get('width')), float(root.get('height'))
    els = []
    for e in root.iter():
        tag = e.tag.replace(NS, '')
        if tag in ('svg', 'defs', 'marker') or e in ():
            continue
        if tag == 'rect' and e.get('width') == '100%':
            continue
        if tag == 'path' and e.get('d', '').startswith('M0,0 L11'):
            continue      # đầu mũi tên trong marker
        if tag == 'tspan':
            continue
        a = dict(e.attrib)
        if tag == 'text':
            runs = []
            if e.text and e.text.strip():
                runs.append((e.text, a.get('font-weight') == 'bold'))
            for t in e:
                runs.append((t.text or '', t.get('font-weight') == 'bold' or a.get('font-weight') == 'bold'))
                if t.tail:
                    runs.append((t.tail, a.get('font-weight') == 'bold'))
            a['runs'] = runs
        els.append((tag, a))
    return W, H, els


def bez(p0, c1, c2, p3, n=40):
    out = []
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        out.append((u ** 3 * p0[0] + 3 * u * u * t * c1[0] + 3 * u * t * t * c2[0] + t ** 3 * p3[0],
                    u ** 3 * p0[1] + 3 * u * u * t * c1[1] + 3 * u * t * t * c2[1] + t ** 3 * p3[1]))
    return out


def path_pts(d):
    nums = [float(v) for v in re.findall(r'-?\d+\.?\d*', d)]
    if 'C' in d:
        p0, c1, c2, p3 = (nums[0], nums[1]), (nums[2], nums[3]), (nums[4], nums[5]), (nums[6], nums[7])
        return bez(p0, c1, c2, p3), (p0, c1, c2, p3)
    pts = [(nums[i], nums[i + 1]) for i in range(0, len(nums), 2)]
    return pts, None


# ------------------------------------------------------------------ quan hệ «liên quan»
def rel_curve(ucs, a, b, bulge, side='r', label_dy=0):
    """đường cong nét đứt từ SUC a tới SUC b (đi vòng phía phải/trái các elip), có nhãn «liên quan»"""
    (ax, ay, rx, ry), (bx, by, _, _) = ucs[a], ucs[b]
    k = 135 / 165          # cùng tỉ lệ điểm mút như các mũi tên «extend» trong hình gốc
    up = by < ay
    if side == 'r':
        x0, x1 = ax + rx * k, bx + rx * k
        cx = max(x0, x1) + bulge
    else:
        x0, x1 = ax - rx * k, bx - rx * k
        cx = min(x0, x1) - bulge
    y0 = ay + (-1 if up else 1) * ry * 25 / 29
    y1 = by + (1 if up else -1) * ry * 25 / 29
    d = f'M{x0:.0f},{y0:.0f} C{cx:.0f},{y0:.0f} {cx:.0f},{y1:.0f} {x1:.0f},{y1:.0f}'
    path = ('path', {'d': d, 'fill': 'none', 'stroke': REL, 'stroke-width': '1.5', 'stroke-dasharray': '6,4',
                     'marker-end': 'url(#op)'})
    mx = (x0 + 3 * cx + 3 * cx + x1) / 8
    my = (y0 + y1) / 2 + label_dy
    anchor = 'start' if side == 'r' else 'end'
    lx = mx + (2 if side == 'r' else -2)
    text = ('text', {'x': f'{lx:.0f}', 'y': f'{my + 4:.0f}', 'font-size': '12', 'fill': REL, 'font-style': 'italic',
                     'text-anchor': anchor, 'runs': [('«liên quan»', False)], 'bg': '1'})
    return [path, text]


def uc_positions(els):
    pos = {}
    ell = [a for t, a in els if t == 'ellipse']
    for t, a in els:
        if t == 'text':
            txt = ''.join(r for r, _ in a['runs'])
            m = re.match(r'(UC\d\d)\.', txt)
            if m:
                x, y = float(a['x']), float(a['y'])
                for e in ell:
                    if abs(float(e['cx']) - x) < 2 and abs(float(e['cy']) - (y - 5)) < 3:
                        pos[m.group(1)] = (float(e['cx']), float(e['cy']), float(e['rx']), float(e['ry']))
    return pos


def add_relations(fig_no, els):
    ucs = uc_positions(els)
    extra = []
    if fig_no == 1:
        # quan hệ giữa các gói: UC20 phụ thuộc UC16 (A3), UC14/UC15 phụ thuộc UC20 (bước 8)
        # quan hệ giữa các gói: đi từ mép phải elip, uốn ra ngoài khung gói, lồng nhau
        for a, b, bulge, oa, ob, ly in (('UC20', 'UC16', 50, -6, 0, 1290),
                                        ('UC15', 'UC20', 80, 0, 2, 1230),
                                        ('UC14', 'UC20', 110, 0, 8, 1170)):
            (ax, ay, arx, _), (bx, by, brx, _) = ucs[a], ucs[b]
            x0, y0, x1, y1 = ax + arx + 1, ay + oa, bx + brx + 9, by + ob
            cx = max(x0, x1) + bulge
            d = f'M{x0:.0f},{y0:.0f} C{cx:.0f},{y0:.0f} {cx:.0f},{y1:.0f} {x1:.0f},{y1:.0f}'
            extra.append(('path', {'d': d, 'fill': 'none', 'stroke': REL, 'stroke-width': '1.5',
                                   'stroke-dasharray': '6,4', 'marker-end': 'url(#op)'}))
            extra.append(('text', {'x': f'{cx - bulge * 0.25 + 3:.0f}', 'y': f'{ly}', 'font-size': '11', 'fill': REL,
                                   'font-style': 'italic', 'text-anchor': 'start', 'runs': [('«liên quan»', False)], 'bg': '1'}))
    elif fig_no == 6:      # BUC05
        extra += rel_curve(ucs, 'UC14', 'UC16', 70, 'r', -20)
        extra += rel_curve(ucs, 'UC15', 'UC16', 45, 'r', 0)
    elif fig_no == 7:      # BUC06
        extra += rel_curve(ucs, 'UC17', 'UC18', 50, 'r', 0)
        extra += rel_curve(ucs, 'UC19', 'UC18', 50, 'r', 0)
    if fig_no == 1:
        return els + extra
    # vẽ chồng trước elip để elip nằm trên đường cong
    first_ell = next(i for i, (t, a) in enumerate(els) if t == 'ellipse')
    return els[:first_ell] + extra + els[first_ell:]


# ------------------------------------------------------------------ PNG
def color(c, default='#000000'):
    if not c or c == 'none':
        return None
    return c


def render_png(W, H, els, path, scale=2.0):
    S = scale
    im = Image.new('RGB', (int(W * S), int(H * S)), 'white')
    d = ImageDraw.Draw(im)

    def P(x, y):
        return (x * S, y * S)

    def dashed(pts, col, lw, dash):
        on, off = dash
        acc, draw_on, rem = 0, True, on
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            L = math.hypot(x1 - x0, y1 - y0)
            t = 0
            while t < L - 1e-9:
                step = min(rem, L - t)
                if draw_on:
                    a = (x0 + (x1 - x0) * t / L, y0 + (y1 - y0) * t / L)
                    b = (x0 + (x1 - x0) * (t + step) / L, y0 + (y1 - y0) * (t + step) / L)
                    d.line([P(*a), P(*b)], fill=col, width=lw)
                t += step
                rem -= step
                if rem <= 1e-9:
                    draw_on = not draw_on
                    rem = on if draw_on else off

    def arrow(p, q, col, lw):
        ang = math.atan2(q[1] - p[1], q[0] - p[0])
        L, Wd = 11, 5
        bx, by = q[0] - L * math.cos(ang), q[1] - L * math.sin(ang)
        l1 = (bx + Wd * math.sin(ang), by - Wd * math.cos(ang))
        l2 = (bx - Wd * math.sin(ang), by + Wd * math.cos(ang))
        d.line([P(*l1), P(*q), P(*l2)], fill=col, width=lw)

    for tag, a in els:
        sw = max(1, int(round(float(a.get('stroke-width', '1')) * S)))
        st = color(a.get('stroke'))
        fl = color(a.get('fill'))
        if tag == 'rect':
            x, y, w, h = (float(a[k]) for k in ('x', 'y', 'width', 'height'))
            r = float(a.get('rx', 0)) * S
            if r:
                d.rounded_rectangle([*P(x, y), *P(x + w, y + h)], radius=r, fill=fl, outline=st, width=sw)
            else:
                d.rectangle([*P(x, y), *P(x + w, y + h)], fill=fl, outline=st, width=sw)
        elif tag in ('ellipse', 'circle'):
            cx, cy = float(a['cx']), float(a['cy'])
            rx = float(a.get('rx', a.get('r')))
            ry = float(a.get('ry', a.get('r')))
            d.ellipse([*P(cx - rx, cy - ry), *P(cx + rx, cy + ry)], fill=fl, outline=st, width=sw)
        elif tag == 'line':
            d.line([P(float(a['x1']), float(a['y1'])), P(float(a['x2']), float(a['y2']))], fill=st, width=sw)
        elif tag == 'path':
            pts, _ = path_pts(a['d'])
            if a.get('stroke-dasharray'):
                on, off = (float(v) for v in a['stroke-dasharray'].split(','))
                dashed(pts, st, sw, (on, off))
            else:
                d.line([P(*p) for p in pts], fill=st, width=sw)
            if a.get('marker-end'):
                arrow(pts[-3], pts[-1], st, sw)
        elif tag == 'text':
            size = float(a.get('font-size', '12'))
            col = a.get('fill', '#111827')
            italic = a.get('font-style') == 'italic'
            fonts = [ImageFont.truetype(FONTI if italic else FONT[b], int(round(size * S))) for _, b in a['runs']]
            widths = [f.getlength(r) for (r, _), f in zip(a['runs'], fonts)]
            total = sum(widths)
            x, y = float(a['x']) * S, float(a['y']) * S
            anc = a.get('text-anchor', 'start')
            x0 = x - total / 2 if anc == 'middle' else (x - total if anc == 'end' else x)
            asc = fonts[0].getmetrics()[0]
            if a.get('bg'):
                d.rectangle([x0 - 2 * S, y - asc - 1 * S, x0 + total + 2 * S, y + 3 * S], fill='white')
            cx = x0
            for (r, _), f, w in zip(a['runs'], fonts, widths):
                d.text((cx, y - asc), r, font=f, fill=col)
                cx += w
    im.save(path, dpi=(192, 192))


# ------------------------------------------------------------------ draw.io
def a_(s):
    return escape(s, {'"': '&quot;'})


def drawio_page(W, H, els, name, pid):
    cells = []
    n = [1]

    def nid():
        n[0] += 1
        return f'u{n[0]}'

    ellipses = []
    used_text = set()
    # nhãn của elip gộp vào ô elip
    texts = [(i, a) for i, (t, a) in enumerate(els) if t == 'text']
    skip_lines = set()
    for i, (tag, a) in enumerate(els):
        if tag == 'circle':       # người que: vòng tròn + 4 nét kế tiếp
            for j in range(i + 1, i + 5):
                skip_lines.add(j)
    for i, (tag, a) in enumerate(els):
        if i in skip_lines:
            continue
        sw = a.get('stroke-width', '1')
        if tag == 'rect':
            x, y, w, h = (float(a[k]) for k in ('x', 'y', 'width', 'height'))
            rnd = 'rounded=1;arcSize=3;absoluteArcSize=1;arcSize=12;' if a.get('rx') else 'rounded=0;'
            cells.append(f'<mxCell id="{nid()}" value="" style="{rnd}whiteSpace=wrap;html=1;fillColor={a.get("fill")};'
                         f'strokeColor={a.get("stroke")};strokeWidth={sw};" vertex="1" parent="1">'
                         f'<mxGeometry x="{x}" y="{y}" width="{w}" height="{h}" as="geometry"/></mxCell>')
        elif tag == 'ellipse':
            cx, cy, rx, ry = (float(a[k]) for k in ('cx', 'cy', 'rx', 'ry'))
            label, size = '', 13
            for k, ta in texts:
                if abs(float(ta['x']) - cx) < 2 and abs(float(ta['y']) - 5 - cy) < 3:
                    used_text.add(k)
                    size = float(ta.get('font-size', 13))
                    label = ''.join(f'<b>{escape(r)}</b>' if b else escape(r) for r, b in ta['runs'])
            cells.append(f'<mxCell id="{nid()}" value="{a_(label)}" style="ellipse;whiteSpace=wrap;html=1;fontFamily=Arial;'
                         f'fontSize={size};fillColor={a.get("fill")};strokeColor={a.get("stroke")};strokeWidth={sw};" '
                         f'vertex="1" parent="1"><mxGeometry x="{cx - rx}" y="{cy - ry}" width="{2 * rx}" height="{2 * ry}" '
                         f'as="geometry"/></mxCell>')
        elif tag == 'circle':
            cx, cy = float(a['cx']), float(a['cy'])
            cells.append(f'<mxCell id="{nid()}" value="" style="shape=umlActor;html=1;strokeColor={a.get("stroke")};'
                         f'strokeWidth={sw};fillColor=#ffffff;" vertex="1" parent="1"><mxGeometry x="{cx - 17}" y="{cy - 10}" '
                         f'width="34" height="53" as="geometry"/></mxCell>')
        elif tag == 'line':
            cells.append(f'<mxCell id="{nid()}" value="" style="endArrow=none;html=1;strokeColor={a.get("stroke")};'
                         f'strokeWidth={sw};" edge="1" parent="1"><mxGeometry relative="1" as="geometry">'
                         f'<mxPoint x="{a["x1"]}" y="{a["y1"]}" as="sourcePoint"/><mxPoint x="{a["x2"]}" y="{a["y2"]}" '
                         f'as="targetPoint"/></mxGeometry></mxCell>')
        elif tag == 'path':
            pts, ctrl = path_pts(a['d'])
            p0, p3 = pts[0], pts[-1]
            mids = ''
            style = 'curved=1;' if ctrl else ''
            if ctrl:
                b = bez(*ctrl, n=4)
                mids = ''.join(f'<mxPoint x="{p[0]:.1f}" y="{p[1]:.1f}"/>' for p in b[1:-1])
            dash = 'dashed=1;dashPattern=6 4;' if a.get('stroke-dasharray') else ''
            end = 'endArrow=open;endSize=10;' if a.get('marker-end') else 'endArrow=none;'
            cells.append(f'<mxCell id="{nid()}" value="" style="{style}{end}{dash}html=1;strokeColor={a.get("stroke")};'
                         f'strokeWidth={sw};" edge="1" parent="1"><mxGeometry relative="1" as="geometry">'
                         f'<mxPoint x="{p0[0]}" y="{p0[1]}" as="sourcePoint"/><mxPoint x="{p3[0]}" y="{p3[1]}" as="targetPoint"/>'
                         f'<Array as="points">{mids}</Array></mxGeometry></mxCell>')
    for k, ta in texts:
        if k in used_text:
            continue
        size = float(ta.get('font-size', 12))
        label = ''.join(f'<b>{escape(r)}</b>' if b else escape(r) for r, b in ta['runs'])
        if ta.get('font-style') == 'italic':
            label = f'<i>{label}</i>'
        w = max(40, len(''.join(r for r, _ in ta['runs'])) * size * 0.62)
        x, y = float(ta['x']), float(ta['y'])
        anc = ta.get('text-anchor', 'start')
        x0 = x - w / 2 if anc == 'middle' else (x - w if anc == 'end' else x)
        al = {'middle': 'center', 'end': 'right', 'start': 'left'}[anc]
        bg = 'labelBackgroundColor=#ffffff;' if ta.get('bg') else ''
        cells.append(f'<mxCell id="{nid()}" value="{a_(label)}" style="text;html=1;fontFamily=Arial;fontSize={size};'
                     f'align={al};verticalAlign=middle;fontColor={ta.get("fill", "#111827")};{bg}" vertex="1" parent="1">'
                     f'<mxGeometry x="{x0:.1f}" y="{y - size * 1.05:.1f}" width="{w:.1f}" height="{size * 1.4:.1f}" '
                     f'as="geometry"/></mxCell>')
    return (f'<diagram name="{a_(name)}" id="{pid}"><mxGraphModel dx="1200" dy="800" grid="0" gridSize="10" guides="1" '
            f'tooltips="1" connect="0" arrows="1" fold="1" page="1" pageScale="1" pageWidth="{int(W)}" pageHeight="{int(H)}" '
            f'math="0" shadow="0"><root><mxCell id="0"/><mxCell id="1" parent="0"/>{"".join(cells)}</root></mxGraphModel></diagram>')


def build(docx, out_dir):
    figs = load_figures(docx)
    pages = []
    for no in sorted(figs):
        cap, data = figs[no]
        W, H, els = parse_svg(data)
        els = add_relations(no, els)
        slug = 'tong_quat' if no == 1 else f'BUC0{no - 1}'
        render_png(W, H, els, f'{out_dir}/Hinh_{no:02d}_SUC_{slug}.png')
        pages.append(drawio_page(W, H, els, f'Hình {no}. {cap}', f'p{no}'))
    return pages
