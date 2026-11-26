"""Sinh toàn bộ hình mục 4.9: python gen.py  (đầu ra: docs/4.9_hinh, hai file draw.io, manifest.json)"""
import glob, json, os, re
import dsl, flow, seq_mvc, dsl_norm
CH3 = json.load(open("ch3.json", encoding="utf-8"))
from canvas import write_drawio

OUT = '../../docs/4.9_hinh'
os.makedirs(OUT, exist_ok=True)
for f in glob.glob(OUT + '/*.png'):
    os.remove(f)
num = 39
manifest = []
seq_pages, flow_pages = [], []
for path in sorted(glob.glob('dsl/UC*.txt')):
    figs = [dsl_norm.normalize(f) for f in dsl.parse(path)]
    k3 = 0
    uc = figs[0]['uc']
    def cap(kind, f):
        c = f['caption'].replace('@flow', '').strip()
        if c.startswith('tác vụ định kỳ'):
            return f'Lưu đồ logic {c}'
        return f'{kind} {uc}' + (f' – {c}' if c else '')
    for f in figs:
        if '@flow' in f['caption']:
            continue
        rows = CH3.get(f['uc'], [])
        s = seq_mvc.build(f, rows[k3] if k3 < len(rows) else [])
        k3 += 1
        name = f'Hinh_4.{num}.png'
        size = s.canvas.png(f'{OUT}/{name}')
        caption = f'Hình 4.{num}. ' + cap('Sequence diagram', f)
        seq_pages.append(s.canvas.drawio_page(caption, f'seq{num}'))
        manifest.append(dict(num=num, uc=uc, kind='seq', caption=caption, file=name, size=size,
                             calls=s.calls, nmsg=len([x for x in s.seq if x[0] == 'ev']), actor=f['actor'], part=f['caption']))
        num += 1
    for f in figs:
        cv = flow.render(f)
        name = f'Hinh_4.{num}.png'
        size = cv.png(f'{OUT}/{name}')
        caption = f'Hình 4.{num}. ' + cap('Lưu đồ logic', f)
        flow_pages.append(cv.drawio_page(caption, f'flow{num}'))
        manifest.append(dict(num=num, uc=uc, kind='flow', caption=caption, file=name, size=size, part=f['caption']))
        num += 1
write_drawio('../../docs/Chương 4 - Mục 4.9 - Sequence diagram (draw.io).drawio', seq_pages)
write_drawio('../../docs/Chương 4 - Mục 4.9 - Lưu đồ logic (draw.io).drawio', flow_pages)
json.dump(manifest, open('manifest.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
for m in manifest:
    print(m['caption'], m['size'])
