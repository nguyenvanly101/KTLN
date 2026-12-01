import json, os, sys
from activity import to_png, to_drawio_page, drawio_file, to_text
from layout_v2 import build
from algo import ALGO
U = json.load(open('units_docx.json', encoding='utf-8'))
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
keys = [u['unit'] for u in U]
miss = [k for k in keys if k not in ALGO]; extra = [k for k in ALGO if k not in keys]
print('thiếu', miss, 'thừa', extra)
pages, sizes = [], {}
for i, u in enumerate(U):
    k = u['unit']; sig = u['f']['Tên, chữ ký'].strip()
    g = build(sig, ALGO[k])
    p = os.path.join(out, f'Activity - {k}.png')
    sizes[k] = to_png(g, p)
    pages.append(to_drawio_page(g, sig, f'u{i}'))
open(sys.argv[2], 'w', encoding='utf-8').write(drawio_file(pages))
json.dump(sizes, open('sizes.json', 'w'), indent=0)
big = sorted(sizes.items(), key=lambda x: -x[1][1])[:8]; print(big)
wide = sorted(sizes.items(), key=lambda x: -x[1][0])[:8]; print(wide)
