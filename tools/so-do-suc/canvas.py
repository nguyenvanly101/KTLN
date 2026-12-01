"""Một lớp vẽ chung: cùng một lời gọi sinh ra ô draw.io và nét vẽ PNG (Pillow), nên ảnh luôn khớp file draw.io."""
from PIL import Image, ImageDraw, ImageFont
from xml.sax.saxutils import escape


def attr(text, html=True):
    """giá trị thuộc tính value của draw.io (html=1): mã hóa nội dung HTML rồi mã hóa thêm một lần cho thuộc tính XML"""
    inner = escape(text).replace(chr(10), '<br>') if html else text
    return escape(inner, {'"': '&quot;'})
import math

FONT_DIR = 'C:/Windows/Fonts/'
FONT_FILES = {'': 'arial.ttf', 'b': 'arialbd.ttf', 'i': 'ariali.ttf', 'bi': 'arialbi.ttf'}
_cache = {}


def font(size, style=''):
    k = (size, style)
    if k not in _cache:
        _cache[k] = ImageFont.truetype(FONT_DIR + FONT_FILES[style], size)
    return _cache[k]


def text_w(t, size=12, style=''):
    return font(size, style).getlength(t)


def wrap(t, maxw, size=12, style=''):
    """Ngắt dòng theo khoảng trắng, không vượt maxw (đơn vị px ở tỉ lệ 1)."""
    words = t.split(' ')
    lines, cur = [], ''
    for w in words:
        cand = (cur + ' ' + w).strip()
        if cur and text_w(cand, size, style) > maxw:
            lines.append(cur)
            cur = w
        else:
            cur = cand
    if cur:
        lines.append(cur)
    return lines


class Canvas:
    def __init__(self, hops=False):
        self.hops = hops   # vẽ cầu vượt ở chỗ hai đường nối cắt nhau (lưu đồ)
        self.ops = []      # (kind, args)
        self.cells = []    # chuỗi xml mxCell
        self.n = 2

    def _id(self):
        self.n += 1
        return f'c{self.n}'

    # ---------- primitives ----------
    def box(self, x, y, w, h, shape, text='', size=12, style='', align='center', dashed=False, fill='#ffffff', valign='middle',
            stroke='#000000', lw=1):
        self.ops.append(('box', dict(x=x, y=y, w=w, h=h, shape=shape, text=text, size=size, style=style,
                                     align=align, dashed=dashed, fill=fill, valign=valign, stroke=stroke, lw=lw)))
        st = {
            'action': 'rounded=1;arcSize=22;',
            'rect': 'rounded=0;',
            'terminal': 'rounded=1;arcSize=50;',
            'io': 'shape=parallelogram;perimeter=parallelogramPerimeter;size=0.12;fixedSize=0;',
            'process': 'shape=process;size=0.035;backgroundOutline=1;',
            'diamond': 'rhombus;',
            'loopstart': 'shape=loopLimit;size=12;',
            'loopend': 'shape=loopLimit;size=12;direction=west;',
            'actorbox': 'rounded=0;',
            'activation': 'rounded=0;',
            'frame': 'shape=umlFrame;width=44;height=18;boundedLbl=1;',
            'circle': 'ellipse;',
        }[shape]
        fs = {'': 0, 'b': 1, 'i': 2, 'bi': 3}[style]
        s = (st + f'whiteSpace=wrap;html=1;fontFamily=Arial;fontSize={size};fontStyle={fs};align={align};'
             f'verticalAlign={"top" if shape == "frame" else valign};strokeColor={stroke};strokeWidth={lw};'
             f'fillColor={fill if shape != "frame" else "none"};'
             + ('dashed=1;' if dashed else ''))
        val = attr(text)
        self.cells.append(f'<mxCell id="{self._id()}" value="{val}" style="{s}" vertex="1" parent="1">'
                          f'<mxGeometry x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" as="geometry"/></mxCell>')

    def text(self, x, y, w, h, text, size=12, style='', align='left', valign='middle', bg=False, color='#000000'):
        self.ops.append(('text', dict(x=x, y=y, w=w, h=h, text=text, size=size, style=style, align=align, valign=valign, bg=bg,
                                      color=color)))
        fs = {'': 0, 'b': 1, 'i': 2, 'bi': 3}[style]
        s = (f'text;html=1;whiteSpace=wrap;fontFamily=Arial;fontSize={size};fontStyle={fs};align={align};'
             f'verticalAlign={valign};strokeColor=none;fillColor=none;fontColor={color};'
             + ('labelBackgroundColor=#ffffff;' if bg else ''))
        self.cells.append(f'<mxCell id="{self._id()}" value="{attr(text)}" style="{s}" vertex="1" parent="1">'
                          f'<mxGeometry x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" as="geometry"/></mxCell>')

    def line(self, pts, arrow=None, dashed=False, label=None, label_pos=None, size=12, width=1, color='#000000'):
        """pts: danh sách điểm; arrow: None | 'block' (gọi) | 'open' (trả về)."""
        self.ops.append(('line', dict(pts=pts, arrow=arrow, dashed=dashed, width=width, color=color)))
        end = {'block': 'endArrow=block;endFill=1;endSize=7;', 'open': 'endArrow=open;endSize=8;',
               None: 'endArrow=none;'}[arrow]
        s = f'html=1;rounded=0;{end}startArrow=none;strokeColor={color};strokeWidth={width};' + ('dashed=1;' if dashed else '') \
            + ('jumpStyle=arc;jumpSize=10;' if self.hops else '')
        mid = ''.join(f'<mxPoint x="{p[0]:.1f}" y="{p[1]:.1f}"/>' for p in pts[1:-1])
        arr = f'<Array as="points">{mid}</Array>' if mid else ''
        self.cells.append(f'<mxCell id="{self._id()}" value="" style="{s}" edge="1" parent="1"><mxGeometry relative="1" as="geometry">'
                          f'<mxPoint x="{pts[0][0]:.1f}" y="{pts[0][1]:.1f}" as="sourcePoint"/>'
                          f'<mxPoint x="{pts[-1][0]:.1f}" y="{pts[-1][1]:.1f}" as="targetPoint"/>{arr}</mxGeometry></mxCell>')
        if label:
            lx, ly, lw, lh, al = label_pos
            self.text(lx, ly, lw, lh, label, size=size, align=al)

    def dot(self, x, y, r=2.5):
        self.ops.append(('dot', dict(x=x, y=y, r=r)))
        self.cells.append(f'<mxCell id="{self._id()}" value="" style="ellipse;fillColor=#000000;strokeColor=#000000;" vertex="1" parent="1">'
                          f'<mxGeometry x="{x - r:.1f}" y="{y - r:.1f}" width="{2 * r:.1f}" height="{2 * r:.1f}" as="geometry"/></mxCell>')

    def stickman(self, x, y, label, size=12):
        """người que, (x, y) là tâm đỉnh đầu."""
        self.ops.append(('stick', dict(x=x, y=y)))
        self.cells.append(f'<mxCell id="{self._id()}" value="" style="shape=umlActor;verticalLabelPosition=bottom;html=1;strokeColor=#000000;" vertex="1" parent="1">'
                          f'<mxGeometry x="{x - 10:.1f}" y="{y:.1f}" width="20" height="36" as="geometry"/></mxCell>')
        w = text_w(label, size, 'b') + 10
        self.text(x - w / 2, y + 37, w, 16, label, size=size, style='b', align='center')

    # ---------- xuất ----------
    def bounds(self):
        xs, ys = [], []
        for k, a in self.ops:
            if k in ('box', 'text'):
                xs += [a['x'], a['x'] + a['w']]
                ys += [a['y'], a['y'] + a['h']]
            elif k == 'line':
                xs += [p[0] for p in a['pts']]
                ys += [p[1] for p in a['pts']]
            elif k == 'dot':
                xs += [a['x']]
                ys += [a['y']]
            elif k == 'stick':
                xs += [a['x'] - 12, a['x'] + 12]
                ys += [a['y'], a['y'] + 36]
        return min(xs), min(ys), max(xs), max(ys)

    def drawio_page(self, name, pid):
        x0, y0, x1, y1 = self.bounds()
        body = ''.join(self.cells)
        return (f'<diagram name="{attr(name, html=False)}" id="{pid}"><mxGraphModel dx="1200" dy="800" grid="0" gridSize="10" guides="1" '
                f'tooltips="1" connect="0" arrows="1" fold="1" page="1" pageScale="1" pageWidth="{int(x1 + 40)}" pageHeight="{int(y1 + 40)}" '
                f'math="0" shadow="0"><root><mxCell id="0"/><mxCell id="1" parent="0"/>{body}</root></mxGraphModel></diagram>')

    def png(self, path, scale=2.0, margin=8):
        x0, y0, x1, y1 = self.bounds()
        W = int((x1 - x0 + 2 * margin) * scale)
        H = int((y1 - y0 + 2 * margin) * scale)
        im = Image.new('RGB', (W, H), 'white')
        d = ImageDraw.Draw(im)
        T = lambda x, y: ((x - x0 + margin) * scale, (y - y0 + margin) * scale)
        lw = max(1, int(round(scale)))
        for k, a in self.ops:
            if k == 'box':
                self._png_box(d, a, T, scale, lw)
            elif k == 'text':
                self._png_text(d, a, T, scale)
            elif k == 'line':
                self._png_line(d, a, T, scale, lw)
            elif k == 'dot':
                cx, cy = T(a['x'], a['y'])
                r = a['r'] * scale
                d.ellipse([cx - r, cy - r, cx + r, cy + r], fill='black')
            elif k == 'stick':
                cx, cy = T(a['x'], a['y'])
                s = scale
                d.ellipse([cx - 5 * s, cy, cx + 5 * s, cy + 10 * s], outline='black', width=lw)
                d.line([cx, cy + 10 * s, cx, cy + 24 * s], fill='black', width=lw)
                d.line([cx - 10 * s, cy + 15 * s, cx + 10 * s, cy + 15 * s], fill='black', width=lw)
                d.line([cx, cy + 24 * s, cx - 9 * s, cy + 36 * s], fill='black', width=lw)
                d.line([cx, cy + 24 * s, cx + 9 * s, cy + 36 * s], fill='black', width=lw)
        im.save(path, dpi=(int(96 * scale), int(96 * scale)))
        return im.size

    def _png_text_block(self, d, text, x, y, w, h, size, style, align, valign, scale, color='black'):
        f = font(int(round(size * scale)), style)
        lines = text.split('\n')
        lh = size * 1.2 * scale
        total = lh * len(lines)
        if valign == 'top':
            ty = y + 2 * scale
        else:
            ty = y + (h - total) / 2
        for ln in lines:
            tw = f.getlength(ln)
            if align == 'center':
                tx = x + (w - tw) / 2
            elif align == 'right':
                tx = x + w - tw - 2 * scale
            else:
                tx = x + 2 * scale
            d.text((tx, ty + (lh - size * scale) / 2 - 1 * scale), ln, font=f, fill=color)
            ty += lh

    def _png_text(self, d, a, T, scale):
        x, y = T(a['x'], a['y'])
        if a.get('bg') and a['text']:
            tw = max(text_w(l, a['size'], a['style']) for l in a['text'].split(chr(10))) * scale
            if a['align'] == 'center':
                bx = x + (a['w'] * scale - tw) / 2
            else:
                bx = x + 2 * scale
            nl = len(a['text'].split(chr(10)))
            th = a['size'] * 1.2 * scale * nl
            by = y + (a['h'] * scale - th) / 2
            d.rectangle([bx - 1 * scale, by, bx + tw + 1 * scale, by + th], fill='white')
        self._png_text_block(d, a['text'], x, y, a['w'] * scale, a['h'] * scale, a['size'], a['style'],
                             a['align'], a['valign'], scale, a.get('color', 'black'))

    def _png_box(self, d, a, T, scale, lw):
        x, y = T(a['x'], a['y'])
        w, h = a['w'] * scale, a['h'] * scale
        sh = a['shape']
        fill = a['fill']
        sc = a.get('stroke', 'black')
        lw = max(1, int(round(a.get('lw', 1) * scale)))
        if sh in ('rect', 'actorbox', 'activation'):
            d.rectangle([x, y, x + w, y + h], outline=sc, width=lw, fill=fill)
        elif sh == 'action':
            d.rounded_rectangle([x, y, x + w, y + h], radius=min(w, h) * 0.22, outline=sc, width=lw, fill=fill)
        elif sh == 'terminal':
            d.rounded_rectangle([x, y, x + w, y + h], radius=h / 2, outline='black', width=lw, fill=fill)
        elif sh == 'io':
            sk = w * 0.12
            d.polygon([(x + sk, y), (x + w, y), (x + w - sk, y + h), (x, y + h)], outline='black', fill=fill, width=lw)
        elif sh == 'process':
            d.rectangle([x, y, x + w, y + h], outline='black', width=lw, fill=fill)
            inset = w * 0.035
            d.line([x + inset, y, x + inset, y + h], fill='black', width=lw)
            d.line([x + w - inset, y, x + w - inset, y + h], fill='black', width=lw)
        elif sh == 'diamond':
            d.polygon([(x + w / 2, y), (x + w, y + h / 2), (x + w / 2, y + h), (x, y + h / 2)], outline=sc, fill=fill, width=lw)
        elif sh in ('loopstart', 'loopend'):
            c = 12 * scale
            if sh == 'loopstart':
                pts = [(x + c, y), (x + w - c, y), (x + w, y + c), (x + w, y + h), (x, y + h), (x, y + c)]
            else:
                pts = [(x, y), (x + w, y), (x + w, y + h - c), (x + w - c, y + h), (x + c, y + h), (x, y + h - c)]
            d.polygon(pts, outline='black', fill=fill, width=lw)
        elif sh == 'circle':
            d.ellipse([x, y, x + w, y + h], outline=sc, width=lw, fill=fill)
        elif sh == 'frame':
            d.rectangle([x, y, x + w, y + h], outline='black', width=lw)
            tw = (text_w(a['text'], a['size'], 'b') + 14) * scale
            th = 18 * scale
            d.polygon([(x, y), (x + tw, y), (x + tw, y + th - 6 * scale), (x + tw - 6 * scale, y + th), (x, y + th)],
                      outline='black', fill='white', width=lw)
            self._png_text_block(d, a['text'], x, y, tw - 4 * scale, th, a['size'], 'b', 'center', 'middle', scale)
            return
        if a['text']:
            self._png_text_block(d, a['text'], x, y, w, h, a['size'], a['style'], a['align'], a['valign'], scale)

    def _verticals(self):
        if not hasattr(self, '_vcache'):
            vs = []
            for k, a in self.ops:
                if k == 'line':
                    for p, q in zip(a['pts'], a['pts'][1:]):
                        if abs(p[0] - q[0]) < 0.5 and abs(p[1] - q[1]) > 0.5:
                            vs.append((p[0], min(p[1], q[1]), max(p[1], q[1])))
            self._vcache = vs
        return self._vcache

    def _png_line(self, d, a, T, scale, lw):
        col = a.get('color', 'black')
        lw = max(1, int(round(a.get('width', 1) * scale)))
        pts = [T(*p) for p in a['pts']]
        raw = a['pts']
        for i in range(len(pts) - 1):
            p, q = pts[i], pts[i + 1]
            rp, rq = raw[i], raw[i + 1]
            cuts = []
            if self.hops and abs(rp[1] - rq[1]) < 0.5 and abs(rp[0] - rq[0]) > 0.5:
                x0, x1 = sorted((rp[0], rq[0]))
                y = rp[1]
                for vx, vy0, vy1 in self._verticals():
                    if x0 + 6 < vx < x1 - 6 and vy0 + 1 < y < vy1 - 1:
                        cuts.append(vx)
            if cuts:
                r = 5
                xs = sorted(cuts, reverse=rp[0] > rq[0])
                cur = rp[0]
                sign = 1 if rq[0] > rp[0] else -1
                Tp = lambda x: T(x, rp[1])
                for cx in xs:
                    d.line([Tp(cur), Tp(cx - sign * r)], fill=col, width=lw)
                    bx0, by0 = T(cx - r, rp[1] - r)
                    bx1, by1 = T(cx + r, rp[1] + r)
                    d.arc([bx0, by0, bx1, by1], 180, 360, fill=col, width=lw)
                    cur = cx + sign * r
                d.line([Tp(cur), Tp(rq[0])], fill=col, width=lw)
                continue
            if a['dashed']:
                self._dash(d, p, q, 6 * scale, 4 * scale, lw, col)
            else:
                d.line([p, q], fill=col, width=lw)
        if a['arrow']:
            p, q = pts[-2], pts[-1]
            ang = math.atan2(q[1] - p[1], q[0] - p[0])
            L = 9 * scale
            Wd = 4 * scale
            bx, by = q[0] - L * math.cos(ang), q[1] - L * math.sin(ang)
            l1 = (bx + Wd * math.sin(ang), by - Wd * math.cos(ang))
            l2 = (bx - Wd * math.sin(ang), by + Wd * math.cos(ang))
            if a['arrow'] == 'block':
                d.polygon([q, l1, l2], fill=col)
            else:
                d.line([l1, q, l2], fill=col, width=lw)

    @staticmethod
    def _dash(d, p, q, on, off, lw, col='black'):
        dx, dy = q[0] - p[0], q[1] - p[1]
        L = math.hypot(dx, dy)
        if L == 0:
            return
        ux, uy = dx / L, dy / L
        t = 0
        while t < L:
            e = min(t + on, L)
            d.line([(p[0] + ux * t, p[1] + uy * t), (p[0] + ux * e, p[1] + uy * e)], fill=col, width=lw)
            t = e + off


def write_drawio(path, pages):
    open(path, 'w', encoding='utf-8').write('<mxfile host="drawio" version="24.0.0">' + ''.join(pages) + '</mxfile>')
