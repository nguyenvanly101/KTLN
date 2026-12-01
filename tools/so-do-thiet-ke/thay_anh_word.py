# -*- coding: utf-8 -*-
"""Thay ảnh hình trong file Word bằng ảnh mới (giữ nguyên mọi phần khác của tệp).
Nếu tỉ lệ ảnh mới khác ảnh cũ: giữ chiều rộng khung, tính lại chiều cao khung (wp:extent, a:ext).

python thay_anh_word.py <file.docx> <word/media/imageN.png>=<ảnh mới.png> [...]"""
import sys, zipfile, shutil, os, re, tempfile
from PIL import Image

docx_path = sys.argv[1]
repl = dict(a.split('=', 1) for a in sys.argv[2:])
z = zipfile.ZipFile(docx_path)
doc = z.read('word/document.xml').decode('utf-8')
rels = z.read('word/_rels/document.xml.rels').decode('utf-8')
for k, v in repl.items():
    old, new = Image.open(z.open(k)), Image.open(v)
    if abs(old.width / old.height - new.width / new.height) < 0.005:
        continue
    rid = re.search(r'Id="(rId\d+)"[^>]*Target="%s"' % re.escape(k[len('word/'):]), rels) or \
          re.search(r'Target="%s"[^>]*Id="(rId\d+)"' % re.escape(k[len('word/'):]), rels)
    rid = rid.group(1)
    changed = False
    for m in re.finditer(r'<w:drawing>.*?</w:drawing>', doc, re.S):
        blk = m.group(0)
        if 'r:embed="%s"' % rid not in blk:
            continue
        cx = int(re.search(r'<wp:extent cx="(\d+)"', blk).group(1))
        cy = int(round(cx * new.height / new.width))
        nb = re.sub(r'(<wp:extent cx="\d+" cy=")\d+', r'\g<1>%d' % cy, blk)
        nb = re.sub(r'(<a:ext cx="\d+" cy=")\d+', r'\g<1>%d' % cy, nb)
        doc = doc.replace(blk, nb)
        changed = True
        print('%s: khung %.1f × %.1f cm' % (k, cx / 360000, cy / 360000))
    if not changed:
        raise SystemExit('Không tìm thấy khung ảnh của ' + k)
fd, tmp = tempfile.mkstemp(suffix='.docx', dir=os.path.dirname(docx_path))
os.close(fd)
with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_DEFLATED) as out:
    for it in z.infolist():
        if it.filename in repl:
            data = open(repl[it.filename], 'rb').read()
        elif it.filename == 'word/document.xml':
            data = doc.encode('utf-8')
        else:
            data = z.read(it.filename)
        out.writestr(it, data)
z.close()
shutil.move(tmp, docx_path)
print('đã thay', len(repl), 'ảnh trong', os.path.basename(docx_path))
