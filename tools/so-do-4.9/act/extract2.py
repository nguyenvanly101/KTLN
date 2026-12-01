import json, re, sys, docx
from docx.table import Table
from docx.text.paragraph import Paragraph
d = docx.Document(sys.argv[1])
out = {}; uc=None; cap=None
for el in d.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p':
        t = Paragraph(el, d).text.strip()
        m = re.match(r'4\.9\.\d+\. (UC\d\d)', t)
        if m: uc = m.group(1)
        cap = t
    elif tag == 'tbl' and cap and cap.startswith('Bảng') and 'Các unit của' in cap:
        tb = Table(el, d)
        out[uc] = [[c.text for c in r.cells] for r in tb.rows[1:]]
json.dump(out, open('act/unit_tables.json','w',encoding='utf-8'), ensure_ascii=False, indent=1)
