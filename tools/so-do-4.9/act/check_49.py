"""Rà tự động activity 4.9: dây cắt qua ô (trừ ô nguồn/đích), chữ điều kiện đè lên ô, dây chồng khít lên nhau.
Chạy: python check_49.py → in danh sách unit có vấn đề."""
import os, sys, importlib
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'uc49'))
import activity
activity.FONT = 'C:/Windows/Fonts/times.ttf'
import grid_act
from flowdsl import build_flow
from activity import tw, FS


def seg_hits_rect(p, q, r, pad=2):
    (x1, y1), (x2, y2) = p, q
    rx, ry, rw, rh = r
    rx += pad; ry += pad; rw -= 2 * pad; rh -= 2 * pad
    if abs(x1 - x2) < .5:      # dọc
        return rx < x1 < rx + rw and max(min(y1, y2), ry) < min(max(y1, y2), ry + rh)
    if abs(y1 - y2) < .5:      # ngang
        return ry < y1 < ry + rh and max(min(x1, x2), rx) < min(max(x1, x2), rx + rw)
    return False


def check(g):
    issues = []
    boxes = [(k, (x, y, w, h), t) for k, x, y, w, h, t in g.nodes if k in ('action', 'decision', 'final', 'initial')]
    for pts, _ in g.edges:
        for a, b in zip(pts, pts[1:]):
            for k, r, t in boxes:
                # bỏ qua ô mà đoạn dây chạm ở đầu mút (ô nguồn/đích)
                ends = [pts[0], pts[-1]]
                inside_end = any(r[0] - 1 <= e[0] <= r[0] + r[2] + 1 and r[1] - 1 <= e[1] <= r[1] + r[3] + 1 for e in ends)
                if inside_end:
                    continue
                if seg_hits_rect(a, b, r):
                    issues.append(f'dây cắt qua {k} "{t[:30]}"')
    segs = []
    for ei, (pts, _) in enumerate(g.edges):
        for a, b in zip(pts, pts[1:]):
            segs.append((ei, a, b, pts[-1]))
    for i1 in range(len(segs)):
        for i2 in range(i1 + 1, len(segs)):
            e1, a1, b1, t1 = segs[i1]; e2, a2, b2, t2 = segs[i2]
            if e1 == e2 or (abs(t1[0] - t2[0]) < 1 and abs(t1[1] - t2[1]) < 1): continue   # cùng đổ về một điểm: dây hợp
            if abs(a1[1] - b1[1]) < .5 and abs(a2[1] - b2[1]) < .5 and abs(a1[1] - a2[1]) < 1:
                lo = max(min(a1[0], b1[0]), min(a2[0], b2[0])); hi = min(max(a1[0], b1[0]), max(a2[0], b2[0]))
                if hi - lo > 8: issues.append(f'hai dây chồng ngang tại y={a1[1]:.0f}')
            if abs(a1[0] - b1[0]) < .5 and abs(a2[0] - b2[0]) < .5 and abs(a1[0] - a2[0]) < 1:
                lo = max(min(a1[1], b1[1]), min(a2[1], b2[1])); hi = min(max(a1[1], b1[1]), max(a2[1], b2[1]))
                if hi - lo > 8: issues.append(f'hai dây chồng dọc tại x={a1[0]:.0f}')
    for x, y, lines, anchor in g.labels:
        lh = FS + 2; wmax = max(tw(l, FS - 1) for l in lines); hh = len(lines) * lh
        if anchor == 'lb': y0 = y - hh; x0 = x
        elif anchor == 'r': y0 = y - hh / 2; x0 = x - wmax
        else: y0 = y; x0 = x
        for k, r, t in boxes:
            if k == 'action' and x0 < r[0] + r[2] - 2 and x0 + wmax > r[0] + 2 and y0 < r[1] + r[3] - 2 and y0 + hh > r[1] + 2:
                issues.append(f'chữ "{lines[0][:25]}" đè ô "{t[:25]}"')
    return sorted(set(issues))


if __name__ == '__main__':
  tot = 0
  for k in range(1, 21):
      try:
          mod = importlib.import_module(f'uc{k:02d}')
      except ModuleNotFoundError:
          continue
      for i, u in enumerate(mod.UNITS, 1):
          n, e = build_flow(u['flow'])
          g = grid_act.build('t', u['lanes'], n, e)
          iss = check(g)
          if iss:
              tot += 1
              print(f'UC{k:02d}-U{i:02d} {u["ham"]}:', '; '.join(iss[:6]))
  print('unit có vấn đề:', tot)
