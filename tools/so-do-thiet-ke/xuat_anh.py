# -*- coding: utf-8 -*-
"""Xuất một trang draw.io ra PNG đúng khung ảnh cũ trong Word (để thay ảnh mà không méo).

python xuat_anh.py <file.drawio> <tên trang bắt đầu bằng…> <ra.png> <rộng> <cao> <thư mục tạm> <cổng>
Dùng trình xem draw.io (viewer-static) trong Chrome không giao diện; cần một máy chủ tĩnh phục vụ <thư mục tạm>."""
import sys, json, subprocess, os
import xml.etree.ElementTree as ET
from html import escape
from PIL import Image

f, page, out, W, H, tmp, port = sys.argv[1:8]
W, H = int(W), int(H)
CHROME = r'C:\Program Files\Google\Chrome\Application\chrome.exe'
root = ET.parse(f).getroot()
d = next(x for x in root if x.get('name', '').startswith(page))

# khung nội dung (đỉnh cấp 1 và điểm của đường)
xs, ys = [], []
for c in d.find('.//root'):
    g = c.find('mxGeometry')
    if g is None:
        continue
    if c.get('vertex') == '1' and c.get('parent') == '1':
        x, y = float(g.get('x', 0)), float(g.get('y', 0))
        xs += [x, x + float(g.get('width', 0))]
        ys += [y, y + float(g.get('height', 0))]
    for p in g.iter('mxPoint'):
        if p.get('as') != 'offset' and p.get('x') is not None:
            xs.append(float(p.get('x')))
            ys.append(float(p.get('y')))
bw, bh = max(xs) - min(xs), max(ys) - min(ys)
z = min(W / bw, H / bh) * 1.02
win_w, win_h = int(bw * z + 200), int(bh * z + 200)
one = '<mxfile>' + ET.tostring(d, encoding='unicode') + '</mxfile>'
cfg = {'xml': one, 'toolbar': '', 'zoom': z, 'resize': False, 'center': False}
html = os.path.join(tmp, 'xuat.html')
open(html, 'w', encoding='utf-8').write(
    '<!doctype html><meta charset="utf-8"><body style="margin:0;background:#fff">'
    '<div class="mxgraph" style="width:%dpx" data-mxgraph="%s"></div>'
    '<script src="https://viewer.diagrams.net/js/viewer-static.min.js"></script>' % (win_w, escape(json.dumps(cfg))))
shot = os.path.join(tmp, 'xuat_shot.png')
if os.path.exists(shot):
    os.remove(shot)
for lan in range(4):                    # Chrome không giao diện đôi khi thoát mà không chụp: thử lại
    try:
        subprocess.run([CHROME, '--headless=new', '--disable-gpu', '--hide-scrollbars',
                        '--user-data-dir=' + os.path.join(tmp, 'chrome-xuat'),
                        '--window-size=%d,%d' % (win_w, win_h), '--virtual-time-budget=20000', '--screenshot=' + shot,
                        'http://localhost:%s/xuat.html' % port],
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=150)
    except subprocess.TimeoutExpired:
        pass
    if os.path.exists(shot) and os.path.getsize(shot) > 0:
        break
else:
    raise SystemExit('Chrome không xuất được ảnh')
im = Image.open(shot).convert('RGB')
bb = Image.eval(im.convert('L'), lambda v: 255 if v < 250 else 0).getbbox()
im = im.crop(bb)
m = 24
r = min((W - 2 * m) / im.width, (H - 2 * m) / im.height)
im = im.resize((int(im.width * r), int(im.height * r)), Image.LANCZOS)
canvas = Image.new('RGB', (W, H), 'white')
canvas.paste(im, ((W - im.width) // 2, (H - im.height) // 2))
canvas.save(out)
print(out, 'nội dung %dx%d trong khung %dx%d (thu %.2f)' % (im.width, im.height, W, H, r))
