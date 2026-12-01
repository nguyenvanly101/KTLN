"""Kiểm tra logic DSL activity: liên thông, nút gộp, nút quyết định."""
import glob, os, sys
from activity import parse

bad = 0
for f in sorted(glob.glob(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'dsl', 'UC*.txt'))):
    title, lanes, nodes = parse(f)
    by = {n.id: n for n in nodes}
    lane_keys = {k for k, _ in lanes}
    inc = {n.id: [] for n in nodes}
    for n in nodes:
        if n.lane not in lane_keys:
            print(f'{title}: {n.id} làn {n.lane} không có'); bad += 1
        for t, g in n.edges:
            inc[t].append(n)
    starts = [n for n in nodes if n.kind == 's']
    # đi tới được từ bắt đầu
    seen, st = set(), [starts[0].id]
    while st:
        x = st.pop()
        if x in seen: continue
        seen.add(x); st += [t for t, _ in by[x].edges]
    for n in nodes:
        if n.id not in seen:
            print(f'{title}: {n.id} không đi tới được từ nút bắt đầu'); bad += 1
    # tới được kết thúc
    rev = {n.id: [] for n in nodes}
    for n in nodes:
        for t, _ in n.edges: rev[t].append(n.id)
    seen2, st = set(), [n.id for n in nodes if n.kind == 'e']
    while st:
        x = st.pop()
        if x in seen2: continue
        seen2.add(x); st += rev[x]
    for n in nodes:
        if n.id not in seen2:
            print(f'{title}: {n.id} không tới được nút kết thúc'); bad += 1
    for n in nodes:
        if n.kind == 'm':
            if len(inc[n.id]) < 2:
                print(f'{title}: nút gộp {n.id} chỉ có {len(inc[n.id])} đường vào'); bad += 1
            if not any(p.row <= n.row for p in inc[n.id]):
                print(f'{title}: nút gộp {n.id} không có đường vào từ phía trên hoặc cùng hàng'); bad += 1
            if len(n.edges) != 1:
                print(f'{title}: nút gộp {n.id} có {len(n.edges)} đường ra'); bad += 1
        if n.kind == 'd':
            if len(n.edges) < 2 or any(not g for _, g in n.edges):
                print(f'{title}: quyết định {n.id} thiếu nhánh hoặc điều kiện'); bad += 1
        if n.kind in ('a', 's') and len(n.edges) != 1:
            print(f'{title}: {n.id} có {len(n.edges)} đường ra'); bad += 1
        if n.kind not in ('s',) and not inc[n.id]:
            print(f'{title}: {n.id} không có đường vào'); bad += 1
    cells = {}
    for n in nodes:
        k = (n.row, n.lane, n.col)
        if k in cells:
            print(f'{title}: {n.id} và {cells[k]} cùng một ô'); bad += 1
        cells[k] = n.id
    import re as _re
    for n in nodes:
        if getattr(n, 'implicit', False):
            t = by[n.edges[0][0]]
            if _re.match(r'[AE]\d', t.text) and not _re.match(r'[AE]\d', n.text):
                print(f'{title}: {n.id} nối mặc định vào nhánh {t.id} ({t.text[:30]})'); bad += 1
print('lỗi:', bad)
sys.exit(1 if bad else 0)
