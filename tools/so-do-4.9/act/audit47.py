"""Đối chiếu các sequence đã vẽ (bản 'làm lại') với thiết kế lớp 4.7."""
import json, re, docx
from docx.table import Table
from docx.text.paragraph import Paragraph
import gen_all as G
D = '../../../docs/'
d = docx.Document(D + 'Chương 4 - Mục 4.7 - Thiết kế lớp.docx'); cap = ''
ent, comp, svc = {}, [], []
for el in d.element.body.iterchildren():
    tag = el.tag.split('}')[1]
    if tag == 'p': cap = Paragraph(el, d).text
    elif tag == 'tbl' and 'Đặc tả lớp' in cap:
        cls = re.search(r'Đặc tả lớp (\w+)', cap).group(1)
        for r in Table(el, d).rows:
            c = [x.text for x in r.cells]
            if c[0].startswith('Phương thức'):
                m = re.search(r'[+-]\s*(\w+)\((.*?)\)\s*:?\s*([^\s†‡]*)', c[1])
                if m: ent.setdefault(cls, {})[m.group(1)] = dict(params=m.group(2), ret=m.group(3), static='(lớp)' in c[0])
    elif tag == 'tbl' and cap.startswith('Bảng 4.31'):
        comp = [[x.text for x in r.cells] for r in Table(el, d).rows[1:]]
    elif tag == 'tbl' and cap.startswith('Bảng 4.82'):
        svc = [[x.text for x in r.cells] for r in Table(el, d).rows[1:]]
ctl47 = {r[2].strip() for r in comp}
vm47 = {v.strip() for r in comp for v in r[3].split(',')}
svc47 = {re.split(r'\s*:', r[4])[0].strip() for r in comp}
pn = lambda s: [p.split(':')[0].strip() for p in s.split(',') if p.strip()]
out = []
def add(uc, num, loai, msg, ly):
    out.append((uc, num, loai, msg, ly))
for uc in sorted(G.CH3):
    figs, _ = G.build_uc(uc)
    for fig in figs:
        actor, view, ctl, funcs, _ = fig
        s = ctl.replace('Controller', 'Service')
        if view.replace('View', 'ViewModel') not in vm47:
            add(uc, '—', 'Lớp View', ':' + view, f'4.7 (Bảng 4.31) không có {view.replace("View", "ViewModel")} tương ứng')
        if ctl not in ctl47: add(uc, '—', 'Lớp Controller', ctl, 'không có trong Bảng 4.31')
        if s not in svc47: add(uc, '—', 'Lớp Model', s, 'không có trong Bảng 4.31')
        for f in funcs:
            if f['kind'] != 'func': continue
            row = next((r for r in svc if r[0] == s and r[1].startswith(f['name'] + '(')), None)
            if not row:
                add(uc, f['num'], 'Hàm Model', f'{s}.{f["name"]}', 'không có trong Bảng 4.82'); continue
            p47 = pn(re.search(r'\((.*)\)', row[1]).group(1)); p3 = pn(f['args'])
            if p47 != p3:
                add(uc, f['num'] + '.1', 'Tham số hàm Model', f'{f["name"]}({f["args"]})', f'4.82: {row[1]}')
            # hàm con mà 4.82 liệt kê so với các thông điệp đã vẽ
            calls47 = re.findall(r'(?:\[[^\]]*\]\s*)?(\w+)(?:\s*→\s*(\w+))?', row[2])
            calls47 = {(c[1] or 'self', c[0]) for c in calls47 if c[0] not in ('Nạp', 'dữ', 'liệu', 'hiển', 'thị')}
            drawn = {(st['ent'] or 'self', st['name']) for st in f['steps']}
            for c in sorted(calls47 - drawn):
                if c[1] in [x[1] for x in drawn]: continue
                add(uc, f['num'] + '.1', 'Thiếu lời gọi', f'{c[0]}.{c[1]}' if c[0] != 'self' else c[1], f'Bảng 4.82 ghi {f["name"]} gọi hàm này; sequence không vẽ')
            for st in f['steps']:
                e = st['ent']
                if e is None: continue
                if st['name'] not in ent.get(e, {}):
                    add(uc, st['num'], 'Phương thức thực thể', f'{e}.{st["name"]}', 'không có trong đặc tả lớp 4.7'); continue
                m = ent[e][st['name']]
                if pn(m['params']) != pn(st['args']):
                    add(uc, st['num'], 'Tham số phương thức', f'{e}.{st["name"]}({st["args"]})',
                        f'4.7: {st["name"]}({m["params"]})' + ('' if m['static'] else ' – phương thức của đối tượng, không nhận mã'))
# lỗi chung của cách vẽ
general = ['Câu lệnh tới CSDL vẽ dạng “SELECT/INSERT/UPDATE Lớp”, không ghi tên phương thức đã thiết kế ở 4.7 '
           '(ví dụ 3.3 vẽ “SELECT CoSoDichVu” thay vì CoSoDichVu.kiemTraDangCongBo()), nên không truy được về đặc tả lớp.',
           'Các phương thức kiểm tra private của Service (kiemTraMoTa, kiemTraTieuChi…) bị lược khỏi sequence (3.2, 6.2…).']
lines = ['# Kiểm tra sequence 4.9 (bản làm lại) với thiết kế lớp 4.7', '', '## Lỗi chung', ''] + [f'- {g}' for g in general] + ['', '## Chi tiết', '',
         '| UC | Thông điệp | Loại | Trên sequence | Lý do |', '|---|---|---|---|---|'] + [f'| {a} | {b} | {c} | `{m}` | {l} |' for a, b, c, m, l in out]
open(D + 'KIEM_TRA_SEQUENCE_4.9_THEO_4.7.md', 'w', encoding='utf-8').write('\n'.join(lines))
from collections import Counter
print(len(out), Counter(x[2] for x in out))
for x in out:
    if x[2] in ('Lớp View', 'Lớp Controller', 'Lớp Model', 'Hàm Model', 'Thiếu lời gọi', 'Phương thức thực thể'): print(x)
