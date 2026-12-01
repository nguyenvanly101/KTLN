"""Sinh sơ đồ SUC: 1 sơ đồ tổng quát + 7 sơ đồ gói + 20 sơ đồ activity.
Đầu ra: docs/SUC_hinh/*.png và docs/SUC - Sơ đồ (draw.io).drawio
Chạy: python build.py [UC01 UC02 ...]  (không đối số: tất cả)
"""
import os
import sys
import glob
from canvas import write_drawio
import usecase_svg
import activity

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'docs', 'SUC_hinh')
DRAWIO = os.path.join(ROOT, 'docs', 'SUC - Sơ đồ (draw.io).drawio')
HERE = os.path.dirname(os.path.abspath(__file__))
SRC_DOCX = os.path.join(ROOT, 'docs', 'Đặc tả SUC - Hành Trình.docx')


def main(only):
    os.makedirs(OUT, exist_ok=True)
    pages = []
    if not only or 'uc' in only:
        pages += usecase_svg.build(SRC_DOCX, OUT)
    files = sorted(glob.glob(os.path.join(HERE, 'dsl', 'UC*.txt')))
    for f in files:
        uc = os.path.basename(f)[:-4]
        if only and uc not in only and 'act' not in only:
            continue
        title, cv = activity.render(f)
        cv.png(os.path.join(OUT, f'Activity_{uc}.png'))
        pages.append(cv.drawio_page(f'Activity {uc}', f'a_{uc}'))
    if not only:
        write_drawio(DRAWIO, pages)
        print('drawio:', DRAWIO, len(pages), 'trang')
    print('xong', len(pages))


if __name__ == '__main__':
    main(sys.argv[1:])
