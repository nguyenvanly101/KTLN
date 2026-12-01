"""Trích nguồn cho 4.9: đặc tả SUC (luồng chính, A/E kèm 'tại bước', BR, tiền điều kiện) và Bảng 4.82 của 4.7."""
import json, re, docx
from docx.table import Table
from docx.text.paragraph import Paragraph
D = '../../../docs/'
d = docx.Document(D + 'Đặc tả SUC - Hành Trình.docx')
suc, cur, sec = {}, None, None
for el in d.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p':
        p = Paragraph(el, d); t = p.text.strip()
        m = re.match(r'[\d.]+\s+(UC\d\d)\s+–\s+(.*)', t)
        if m and p.style.name.startswith('Heading'):
            cur = suc.setdefault(m.group(1), dict(ten=m.group(2), chinh=[], thay=[], ngoai=[], br=[], info={}))
            sec = None; continue
        if not cur or not t:
            continue
        if t.startswith('Luồng sự kiện chính'): sec = 'chinh'; continue
        if t.startswith('Luồng thay thế'): sec = 'thay'; continue
        if t.startswith('Luồng ngoại lệ'): sec = 'ngoai'; continue
        if t.startswith('Quy tắc nghiệp vụ'): sec = 'br'; continue
        if t.startswith('Quan hệ với'): sec = None; continue
        if sec: cur[sec].append(t)
    elif tag == 'tbl' and cur:
        for r in Table(el, d).rows:
            cs = [c.text.strip() for c in r.cells]
            if len(cs) >= 2: cur['info'][cs[0]] = cs[-1]
json.dump(suc, open('suc.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
d = docx.Document(D + 'Chương 4 - Mục 4.7 - Thiết kế lớp.docx'); cap = ''; svc = []
for el in d.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p': cap = Paragraph(el, d).text
    elif tag == 'tbl' and cap.startswith('Bảng 4.82'):
        for r in Table(el, d).rows[1:]:
            svc.append([c.text.strip() for c in r.cells])
json.dump(svc, open('svc482.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(suc), len(svc))
