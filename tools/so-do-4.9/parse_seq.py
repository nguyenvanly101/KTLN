"""Đọc 4.9_SequenceDiagram.drawio (mỗi UC một trang) thành mô hình cây, tách theo tác nhân."""
import re, html, json, sys


def clean(v):
    v = html.unescape(v)
    v = re.sub(r'<br\s*/?>', ' ', v)
    v = re.sub(r'<[^>]+>', '', v)
    return re.sub(r'\s+', ' ', v).strip()


def parse_page(d):
    name = re.search(r'name="([^"]*)"', d).group(1)
    cells = []
    for m in re.finditer(r'<mxCell (.*?)(/>|>(.*?)</mxCell>)', d, re.S):
        a = m.group(1)
        inner = m.group(3) or ''

        def attr(k):
            r = re.search(k + r'="([^"]*)"', a)
            return r.group(1) if r else None
        geo = re.search(r'<mxGeometry ([^>]*)', inner)
        ga = geo.group(1) if geo else ''

        def num(k):
            r = re.search(r'\b' + k + r'="([-\d.]+)"', ga)
            return float(r.group(1)) if r else None
        sp = re.search(r'<mxPoint x="([-\d.]+)" y="([-\d.]+)" as="sourcePoint"', inner)
        tp = re.search(r'<mxPoint x="([-\d.]+)" y="([-\d.]+)" as="targetPoint"', inner)
        cells.append(dict(val=clean(attr('value') or ''), style=attr('style') or '', edge='edge="1"' in a,
                          x=num('x'), y=num('y'), w=num('width'), h=num('height'),
                          sp=tuple(map(float, sp.groups())) if sp else None,
                          tp=tuple(map(float, tp.groups())) if tp else None))
    lls = [c for c in cells if 'umlLifeline' in c['style']]
    for c in lls:
        c['cx'] = c['x'] + c['w'] / 2
        c['actor'] = 'umlActor' in c['style']

    def ll(x):
        c = min(lls, key=lambda c: abs(c['cx'] - x))
        assert abs(c['cx'] - x) < 3, (name, x)
        return c['val']
    events = []
    for c in cells:
        if c['edge'] and c['val'] and c['sp']:
            fr = ll(c['sp'][0])
            to = ll(c['tp'][0])
            kind = 'self' if fr == to else ('ret' if 'dashed=1' in c['style'] else 'call')
            m = re.match(r'^(\d+):\s*(.*)$', c['val'])
            events.append(dict(y=c['sp'][1], n=int(m.group(1)), text=m.group(2), fr=fr, to=to, kind=kind))
    frames = []
    for c in cells:
        if 'umlFrame' in c['style']:
            frames.append(dict(type=c['val'], y0=c['y'], y1=c['y'] + c['h'], x0=c['x'], seps=[], guards=[]))
    for c in cells:
        if c['edge'] and 'endArrow=none' in c['style'] and 'dashed=1' in c['style'] and c['sp']:
            y = c['sp'][1]
            x = c['sp'][0]
            fs = [f for f in frames if f['y0'] < y < f['y1'] and abs(f['x0'] - x) < 1]
            assert len(fs) == 1, (name, y)
            fs[0]['seps'].append(y)
    guards = [c for c in cells if c['style'].startswith('text') and c['val'].startswith('[')]
    for gd in guards:
        best = None
        for f in frames:
            for b in [f['y0']] + sorted(f['seps']):
                if -2 <= gd['y'] - b < 14 and gd['x'] > f['x0']:
                    if best is None or (f['x0'] > best[0]['x0']):
                        best = (f, b)
        assert best, (name, gd['val'], gd['y'])
        best[0]['guards'].append((best[1], gd['val']))
    events.sort(key=lambda e: e['n'])
    actors = [c['val'] for c in lls if c['actor']]
    order = [c['val'] for c in sorted(lls, key=lambda c: c['cx'])]
    return name, order, actors, events, frames


def build_tree(events, frames):
    def operands(f):
        bounds = [f['y0']] + sorted(f['seps']) + [f['y1']]
        ops = []
        for i in range(len(bounds) - 1):
            g = [t for b, t in f['guards'] if abs(b - bounds[i]) < 1]
            ops.append(dict(y0=bounds[i], y1=bounds[i + 1], guard=g[0] if g else None))
        return ops

    def contains(o, f):
        return o is not f and o['x0'] < f['x0'] and o['y0'] <= f['y0'] and f['y1'] <= o['y1']

    def build(y0, y1, frs):
        tops = [f for f in frs if y0 <= f['y0'] and f['y1'] <= y1 and not any(contains(o, f) for o in frs)]
        evs = [e for e in events if y0 <= e['y'] < y1 and not any(f['y0'] <= e['y'] < f['y1'] for f in tops)]
        seq = [(e['y'], 0, e) for e in evs] + [(f['y0'], 1, f) for f in tops]
        items = []
        for y, k, o in sorted(seq, key=lambda t: t[0]):
            if k == 0:
                items.append(dict(m=o['n'], fr=o['fr'], to=o['to'], kind=o['kind'], text=o['text']))
            else:
                inner = [f for f in frs if contains(o, f)]
                ops = [dict(guard=op['guard'], items=build(op['y0'], op['y1'], inner)) for op in operands(o)]
                items.append(dict(frame=o['type'], operands=ops))
        return items
    return build(-1e9, 1e9, frames)


def first_msg(items):
    for it in items:
        if 'm' in it:
            return it
        for op in it['operands']:
            r = first_msg(op['items'])
            if r:
                return r


def split_by_actor(tree, actors):
    out = []
    for it in tree:
        fm = first_msg([it])
        a = fm['fr'] if fm and fm['fr'] in actors else (out[-1][0] if out else None)
        if out and out[-1][0] == a:
            out[-1][1].append(it)
        else:
            out.append([a, [it]])
    return out


if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]
    s = open(src, encoding='utf-8').read()
    model = []
    for d in s.split('<diagram ')[1:]:
        name, order, actors, events, frames = parse_page(d)
        tree = build_tree(events, frames)
        model.append(dict(uc=name, lifelines=order, actors=actors,
                          parts=[dict(actor=a, items=its) for a, its in split_by_actor(tree, actors)],
                          nmsg=len(events)))
    json.dump(model, open(dst, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    for u in model:
        print(u['uc'], u['nmsg'], [(p['actor'], len(p['items'])) for p in u['parts']])
