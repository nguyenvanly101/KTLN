"""Vẽ lại 33 sequence theo chữ ký 4.7 và kiểm tra lại nhãn với 4.7, 4.82."""
import os, re, sys, json
import gen_all as G, seqdraw
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
pages, bad, n = [], [], 0
for uc in sorted(G.CH3):
    figs, _ = G.build_uc(uc)
    for i, fig in enumerate(figs):
        L, E = G.seq_of(fig, uc)
        actor = fig[0]
        Gr = seqdraw.layout(L, E)
        name = f'Sequence {uc}' + (f' - {i + 1}' if len(figs) > 1 else '')
        seqdraw.to_png(Gr, os.path.join(OUT, name + '.png'))
        pages.append(seqdraw.to_drawio_page(Gr, f'{uc} – {actor}', f'{uc}s{i}'))
        svc = fig[2].replace('Controller', 'Service')
        for e in E:
            if e[0] != 'm': continue
            n += 1
            lab = e[3].split(': ', 1)[1]
            m = re.match(r'(?:(\w+)\.)?(\w+)\((.*)\)$', lab)
            if not m: continue
            cls, meth, args = m.groups()
            got = [a.split('=')[0].strip() for a in args.split(',') if a.strip()]
            if e[1] == 'C' and e[2] == 'M':
                sig = G.svc_sig(svc, meth)
                want = [p.split(':')[0].strip() for p in re.search(r'\((.*)\)', sig).group(1).split(',') if p.strip()] if sig else None
                if want is None or want != got: bad.append((uc, e[3], sig))
            elif False:
                want = G.ENT47.get(cls, {}).get(meth, {}).get('params')
                if want is None or want != got: bad.append((uc, e[3], want))
for cls, meth, lab, k in G.CHECK:
    args = re.match(r'\w+\((.*)\)$', lab).group(1)
    got = [a.split('=')[0].strip() for a in re.split(r',\s*(?![^()]*\))', args) if a.strip()][k:]
    if G.ENT47[cls][meth]['params'] != got: bad.append((cls, lab, G.ENT47[cls][meth]['params']))
print('hàm lớp thực thể đã kiểm:', len(G.CHECK))
open(os.path.join(OUT, 'Sequence 4.9 (theo 4.7).drawio'), 'w', encoding='utf-8').write('<mxfile host="app.diagrams.net">' + ''.join(pages) + '</mxfile>')
print(len(pages), 'hình,', n, 'thông điệp gọi; lệch 4.7/4.82:', len(bad))
for b in bad: print(' ', b)
