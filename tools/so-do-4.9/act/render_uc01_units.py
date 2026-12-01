import os, sys, glob
import uc01_service as S
from activity import to_png, to_drawio_page, drawio_file
from layout_v3 import build_lanes
OUT = sys.argv[1] if __name__ == "__main__" else "D:/KLTN/docs/4.9_lam_lai_v2/UC01_ham"
os.makedirs(OUT, exist_ok=True)
for f in glob.glob(os.path.join(OUT, 'Activity UC01 - *.png')): os.remove(f)
pages = []
for i, u in enumerate(S.ALL, 1):
    lanes, items = u['flow']
    g = build_lanes(u['sig'], lanes, items)
    u['png'] = os.path.join(OUT, f'Activity UC01 - {i:02d} {u["sig"].split("(")[0]} ({u["lop"]}).png')
    to_png(g, u['png'])
    pages.append(to_drawio_page(g, u['sig'], f'u{i}'))
open(os.path.join(OUT, 'Activity UC01.drawio'), 'w', encoding='utf-8').write(drawio_file(pages))
