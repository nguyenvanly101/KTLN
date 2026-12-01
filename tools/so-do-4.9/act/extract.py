"""Trích bảng đặc tả unit đang có trong Word 4.9 -> act/units_docx.json (theo thứ tự xuất hiện, kèm UC)."""
import json, re, sys, docx
from docx.table import Table
from docx.text.paragraph import Paragraph
d = docx.Document(sys.argv[1])
out = []; uc = None; cap = None
for el in d.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p':
        t = Paragraph(el, d).text.strip()
        m = re.match(r'4\.9\.\d+\. (UC\d\d)', t)
        if m: uc = m.group(1)
        cap = t
    elif tag == 'tbl' and cap and 'Đặc tả unit' in cap and cap.startswith('Bảng'):
        tb = Table(el, d)
        f = {r.cells[0].text.strip(): r.cells[1].text for r in tb.rows[1:]}
        out.append({'uc': uc, 'unit': cap.split('Đặc tả unit ')[1].strip(), 'f': f})
json.dump(out, open('act/units_docx.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(out))
