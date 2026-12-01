"""Vẽ sequence mọi UC theo khuôn UC01 (seq_full.py): PNG từng hình + một file draw.io nhiều trang."""
import os, sys, re
import gen_all as G, seq_full as Q, seqdraw
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
DIO = sys.argv[2] if len(sys.argv) > 2 else OUT  # thư mục chứa file draw.io chung
pages, n, bad = [], 0, []
for uc in sorted(G.CH3):
    figs, _ = G.build_uc(uc)
    for i, fig in enumerate(figs):
        L, E = Q.seq_of(fig, uc)
        Gr = seqdraw.layout(L, E)
        name = f'Sequence {uc}' + (f' - {i + 1}' if len(figs) > 1 else '')
        seqdraw.to_png(Gr, os.path.join(OUT, name + '.png'))
        pages.append(seqdraw.to_drawio_page(Gr, name, f'{uc}s{i}'))
        n += 1
        for e in E:
            if e[0] == 'm' and e[1] == 'C' and e[2] == 'S':
                meth = re.match(r'[\w.]+: (\w+)\(', e[3]).group(1)
                if not G.svc_sig(fig[2].replace('Controller', 'Service'), meth): bad.append((uc, e[3]))
            if e[0] == 'r' and re.search(r'[a-z][A-Z]', e[3]) and not e[3].startswith('các bản ghi'): bad.append((uc, 'trả về còn tên biến: ' + e[3]))
for cls, meth, lab, k in G.CHECK:
    args = re.match(r'\w+\((.*)\)$', lab).group(1)
    got = [a.strip() for a in args.split(',') if a.strip()]
    if G.ENT47[cls][meth]['params'] != got: bad.append((cls, lab))
os.makedirs(DIO, exist_ok=True)
open(os.path.join(DIO, 'Sequence 4.9.drawio'), 'w', encoding='utf-8').write('<mxfile host="app.diagrams.net">' + ''.join(pages) + '</mxfile>')
print(n, 'hình; lệch:', len(bad)); [print(' ', b) for b in bad]
