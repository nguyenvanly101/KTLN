"""Vẽ sequence diagram (UML 2.5.1) từ danh sách sự kiện, xuất PNG và draw.io.

Sự kiện:
  ('m', nguồn, đích, nhãn)        thông điệp đồng bộ (nét liền, mũi đặc); nguồn == đích là tự gọi
  ('r', nguồn, đích, nhãn)        thông điệp trả về (nét đứt, mũi mở)
  ('f', loại, điều kiện)          mở khung alt / opt / break / loop
  ('e', điều kiện)                ngăn tiếp theo của khung alt
  ('x',)                          đóng khung
"""
import math
from PIL import Image, ImageDraw, ImageFont
from xml.sax.saxutils import escape as _esc


def escape(s):
    return _esc(s, {"\"": "&quot;"})

FONT = 'C:/Windows/Fonts/times.ttf'
FS = 13
SC = 3
COLW = 120
TOP = 30
HEAD_H = 40
STEP = 30
_f = {}


def font(px):
    if px not in _f:
        _f[px] = ImageFont.truetype(FONT, px)
    return _f[px]


def tw(s, px=FS):
    return font(px).getlength(s)


def layout(lifelines, events, colw=None):
    """lifelines: [(khóa, tên hiển thị, kiểu 'actor'|'obj')]. Trả dict hình học."""
    # bề rộng cột theo nhãn dài nhất của thông điệp giữa hai cột kề
    keys = [k for k, _, _ in lifelines]
    idx = {k: i for i, k in enumerate(keys)}
    gap = [max(COLW, tw(n) + 30) for _, n, _ in lifelines]
    need = [0.0] * len(keys)
    for ev in events:
        if ev[0] in 'mr' and ev[1] != ev[2]:
            a, b = sorted((idx[ev[1]], idx[ev[2]]))
            span = b - a
            w = tw(ev[3]) + 24
            for i in range(a, b):
                need[i] = max(need[i], w / span)
        elif ev[0] == 'm':
            i = idx[ev[1]]
            need[i] = max(need[i], tw(ev[3]) + 50)
    xs, x = [], 40 + gap[0] / 2
    for i in range(len(keys)):
        xs.append(x)
        if i + 1 < len(keys):
            x += max((gap[i] + gap[i + 1]) / 2, need[i])
    X = {k: xs[i] for i, k in enumerate(keys)}
    y = TOP + HEAD_H + 50
    items, frames, stack = [], [], []
    for ev in events:
        k = ev[0]
        if k in 'mr':
            a, b = X[ev[1]], X[ev[2]]
            if ev[1] == ev[2]:
                items.append(('self', a, y, ev[3]))
                for fr in stack:
                    fr['x0'] = min(fr['x0'], a); fr['x1'] = max(fr['x1'], a + 40 + tw(ev[3]))
                y += STEP + 14
            else:
                items.append(('call' if k == 'm' else 'ret', a, b, y, ev[3]))
                for fr in stack:
                    fr['x0'] = min(fr['x0'], a, b); fr['x1'] = max(fr['x1'], a, b)
                y += STEP
        elif k == 'f':
            fr = dict(type=ev[1], guards=[(y + 2, ev[2])], y0=y - 6, x0=1e9, x1=-1e9, depth=len(stack))
            stack.append(fr)
            y += 44
        elif k == 'e':
            stack[-1]['guards'].append((y, ev[1]))
            y += 40
        elif k == 'x':
            fr = stack.pop()
            fr['y1'] = y - 8
            frames.append(fr)
            if stack:
                stack[-1]['x0'] = min(stack[-1]['x0'], fr['x0'] - 12)
                stack[-1]['x1'] = max(stack[-1]['x1'], fr['x1'] + 12)
            y += 10
    for fr in frames:
        pad = 30
        fr['x0'] -= pad; fr['x1'] += pad
        # khung phải đủ rộng cho nhãn điều kiện
        for gy, g in fr['guards']:
            fr['x1'] = max(fr['x1'], fr['x0'] + 60 + tw('[' + g + ']') + 20)
    W = max(xs[-1] + gap[-1] / 2 + 40, max([f['x1'] for f in frames] + [0]) + 30)
    H = y + 30
    return dict(lifelines=lifelines, X=X, items=items, frames=frames, W=W, H=H)


def _arrow(d, x1, y1, x2, y2, s, lw, filled):
    ang = math.atan2(y2 - y1, x2 - x1)
    L = s(10)
    p1 = (x2 - L * math.cos(ang + 0.4), y2 - L * math.sin(ang + 0.4))
    p2 = (x2 - L * math.cos(ang - 0.4), y2 - L * math.sin(ang - 0.4))
    if filled:
        d.polygon([(x2, y2), p1, p2], fill='black')
    else:
        d.line([p1, (x2, y2), p2], fill='black', width=lw)


def _dashed(d, x1, y1, x2, y2, lw, dash=12, gap_=8):
    L = math.hypot(x2 - x1, y2 - y1)
    if L == 0:
        return
    ux, uy = (x2 - x1) / L, (y2 - y1) / L
    t = 0
    while t < L:
        e = min(t + dash, L)
        d.line([(x1 + ux * t, y1 + uy * t), (x1 + ux * e, y1 + uy * e)], fill='black', width=lw)
        t += dash + gap_


def to_png(G, path, title=None):
    W, H = G['W'], G['H']
    img = Image.new('RGB', (int(W * SC), int(H * SC)), 'white')
    d = ImageDraw.Draw(img)
    s = lambda v: v * SC
    lw = max(1, int(1.1 * SC))
    f = font(int(FS * SC))
    fb = font(int(FS * SC))
    # khung tổ hợp
    for fr in sorted(G['frames'], key=lambda q: q['depth']):
        x0, x1, y0, y1 = fr['x0'], fr['x1'], fr['y0'], fr['y1']
        d.rectangle([s(x0), s(y0), s(x1), s(y1)], outline='black', width=lw)
        tag = fr['type']
        tw_ = tw(tag) + 16
        d.line([(s(x0), s(y0 + 18)), (s(x0 + tw_), s(y0 + 18)), (s(x0 + tw_ + 8), s(y0 + 10)), (s(x0 + tw_ + 8), s(y0))], fill='black', width=lw)
        d.text((s(x0 + 6), s(y0 + 2)), tag, font=fb, fill='black')
        for i, (gy, g) in enumerate(fr['guards']):
            if i:
                _dashed(d, s(x0), s(gy - 4), s(x1), s(gy - 4), lw)
            d.text((s(x0 + tw_ + 14), s(gy + (2 if i == 0 else 0))), '[' + g + ']', font=f, fill='black')
    # đầu đường sống
    for k, name, kind in G['lifelines']:
        x = G['X'][k]
        if kind == 'actor':
            cy = TOP
            d.ellipse([s(x - 7), s(cy), s(x + 7), s(cy + 14)], outline='black', width=lw)
            d.line([(s(x), s(cy + 14)), (s(x), s(cy + 28))], fill='black', width=lw)
            d.line([(s(x - 12), s(cy + 19)), (s(x + 12), s(cy + 19))], fill='black', width=lw)
            d.line([(s(x), s(cy + 28)), (s(x - 10), s(cy + 40))], fill='black', width=lw)
            d.line([(s(x), s(cy + 28)), (s(x + 10), s(cy + 40))], fill='black', width=lw)
            d.text((s(x), s(cy + 44)), name, font=f, fill='black', anchor='ma')
            ly = cy + 62
        else:
            w = tw(name) + 20
            d.rectangle([s(x - w / 2), s(TOP), s(x + w / 2), s(TOP + HEAD_H)], outline='black', width=lw, fill='white')
            d.text((s(x), s(TOP + HEAD_H / 2)), name, font=f, fill='black', anchor='mm')
            ly = TOP + HEAD_H
        _dashed(d, s(x), s(ly), s(x), s(H - 15), lw, 8, 6)
    for it in G['items']:
        if it[0] == 'self':
            _, x, y, lab = it
            d.line([(s(x), s(y)), (s(x + 30), s(y)), (s(x + 30), s(y + 16)), (s(x + 2), s(y + 16))], fill='black', width=lw)
            _arrow(d, s(x + 30), s(y + 16), s(x + 2), s(y + 16), s, lw, True)
            d.text((s(x + 36), s(y - 4)), lab, font=f, fill='black')
        else:
            kind, a, b, y, lab = it
            if kind == 'call':
                d.line([(s(a), s(y)), (s(b), s(y))], fill='black', width=lw)
                _arrow(d, s(a), s(y), s(b), s(y), s, lw, True)
            else:
                _dashed(d, s(a), s(y), s(b), s(y), lw)
                _arrow(d, s(a), s(y), s(b), s(y), s, lw, False)
            d.text((s((a + b) / 2), s(y - 3)), lab, font=f, fill='black', anchor='md')
    img.save(path, dpi=(300, 300))
    return img.size


def to_drawio_page(G, name, pid):
    c = ['<mxCell id="0"/>', '<mxCell id="1" parent="1"/>'.replace('parent="1"', 'parent="0"')]
    n = [0]

    def nid():
        n[0] += 1
        return f'{pid}-{n[0]}'
    T = 'fontFamily=Times New Roman;fontSize=13;'
    for fr in G['frames']:
        x0, x1, y0, y1 = fr['x0'], fr['x1'], fr['y0'], fr['y1']
        c.append(f'<mxCell id="{nid()}" value="{fr["type"]}" style="shape=umlFrame;whiteSpace=wrap;html=1;width={tw(fr["type"]) + 24:.0f};height=18;{T}align=left;spacingLeft=4;verticalAlign=top;" vertex="1" parent="1"><mxGeometry x="{x0:.0f}" y="{y0:.0f}" width="{x1 - x0:.0f}" height="{y1 - y0:.0f}" as="geometry"/></mxCell>')
        for i, (gy, g) in enumerate(fr['guards']):
            if i:
                c.append(f'<mxCell id="{nid()}" style="endArrow=none;dashed=1;html=1;" edge="1" parent="1"><mxGeometry relative="1" as="geometry"><mxPoint x="{x0:.0f}" y="{gy - 4:.0f}" as="sourcePoint"/><mxPoint x="{x1:.0f}" y="{gy - 4:.0f}" as="targetPoint"/></mxGeometry></mxCell>')
            c.append(f'<mxCell id="{nid()}" value="{escape("[" + g + "]")}" style="text;html=1;align=left;verticalAlign=top;{T}" vertex="1" parent="1"><mxGeometry x="{x0 + tw(fr["type"]) + 38:.0f}" y="{gy:.0f}" width="{tw("[" + g + "]") + 10:.0f}" height="18" as="geometry"/></mxCell>')
    for k, name_, kind in G['lifelines']:
        x = G['X'][k]
        w = max(tw(name_) + 20, 60)
        if kind == 'actor':
            c.append(f'<mxCell id="{nid()}" value="{escape(name_)}" style="shape=umlLifeline;participant=umlActor;perimeter=lifelinePerimeter;whiteSpace=wrap;html=1;container=0;collapsible=0;verticalAlign=top;spacingTop=36;{T}" vertex="1" parent="1"><mxGeometry x="{x - 20:.0f}" y="{TOP:.0f}" width="40" height="{G["H"] - TOP - 15:.0f}" as="geometry"/></mxCell>')
        else:
            c.append(f'<mxCell id="{nid()}" value="{escape(name_)}" style="shape=umlLifeline;perimeter=lifelinePerimeter;whiteSpace=wrap;html=1;container=0;collapsible=0;size={HEAD_H};{T}" vertex="1" parent="1"><mxGeometry x="{x - w / 2:.0f}" y="{TOP:.0f}" width="{w:.0f}" height="{G["H"] - TOP - 15:.0f}" as="geometry"/></mxCell>')
    for it in G['items']:
        if it[0] == 'self':
            _, x, y, lab = it
            c.append(f'<mxCell id="{nid()}" value="{escape(lab)}" style="html=1;endArrow=block;endFill=1;rounded=0;align=left;spacingLeft=4;{T}" edge="1" parent="1"><mxGeometry relative="1" as="geometry"><mxPoint x="{x:.0f}" y="{y:.0f}" as="sourcePoint"/><mxPoint x="{x + 2:.0f}" y="{y + 16:.0f}" as="targetPoint"/><Array as="points"><mxPoint x="{x + 30:.0f}" y="{y:.0f}"/><mxPoint x="{x + 30:.0f}" y="{y + 16:.0f}"/></Array></mxGeometry></mxCell>')
        else:
            kind, a, b, y, lab = it
            st = 'endArrow=block;endFill=1;' if kind == 'call' else 'endArrow=open;dashed=1;'
            c.append(f'<mxCell id="{nid()}" value="{escape(lab)}" style="html=1;{st}rounded=0;verticalAlign=bottom;{T}" edge="1" parent="1"><mxGeometry relative="1" as="geometry"><mxPoint x="{a:.0f}" y="{y:.0f}" as="sourcePoint"/><mxPoint x="{b:.0f}" y="{y:.0f}" as="targetPoint"/></mxGeometry></mxCell>')
    return (f'<diagram name="{escape(name)}" id="{pid}"><mxGraphModel dx="1000" dy="800" grid="1" gridSize="10" guides="1" tooltips="1" connect="1" arrows="1" fold="1" page="1" pageScale="1" pageWidth="{G["W"]:.0f}" pageHeight="{G["H"]:.0f}" math="0" shadow="0"><root>'
            + ''.join(c) + '</root></mxGraphModel></diagram>')
