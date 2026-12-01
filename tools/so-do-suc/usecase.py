"""Sơ đồ use case: sơ đồ từng gói BUC và sơ đồ SUC tổng quát (màu theo hình gốc trong SUC.docx)."""
import math
from canvas import Canvas, text_w

UC_FILL = '#dee6ff'
UC_STROKE = '#423aad'
EXT = '#8c52d6'
LINE = '#4d5560'
BOX = '#192131'

ACTORS = {
    'ACT01': 'Khách du lịch\ntự túc',
    'ACT02': 'Nhà cung cấp\ndịch vụ',
    'ACT03': 'Quản trị viên',
}

UCS = {
    'UC01': 'Tra cứu thông tin du lịch', 'UC02': 'Quản lý lựa chọn đã lưu', 'UC03': 'Trao đổi thông tin du lịch',
    'UC04': 'Phản ánh thông tin sai', 'UC05': 'Lập kế hoạch chuyến đi', 'UC06': 'Quản lý thành viên chuyến đi',
    'UC07': 'Tìm bạn đồng hành', 'UC08': 'Nhắn tin', 'UC09': 'Kết bạn', 'UC10': 'Quản lý hồ sơ cá nhân',
    'UC11': 'Báo cáo vi phạm', 'UC12': 'Theo dõi chuyến đi trong ngày', 'UC13': 'Xử lý tình huống phát sinh',
    'UC14': 'Quản lý cơ sở', 'UC15': 'Quản lý dịch vụ', 'UC16': 'Xét duyệt nội dung công bố',
    'UC17': 'Quản lý yêu cầu sử dụng dịch vụ', 'UC18': 'Xử lý yêu cầu sử dụng dịch vụ', 'UC19': 'Đánh giá dịch vụ',
    'UC20': 'Quản lý nhà cung cấp',
}

PACKAGES = [
    ('BUC01', 'Tra cứu thông tin du lịch', ['UC01', 'UC02', 'UC03', 'UC04']),
    ('BUC02', 'Lập kế hoạch chuyến đi', ['UC05', 'UC06']),
    ('BUC03', 'Tìm người đồng hành', ['UC07', 'UC08', 'UC09', 'UC10', 'UC11']),
    ('BUC04', 'Xử lý tình huống phát sinh trong chuyến đi', ['UC12', 'UC13']),
    ('BUC05', 'Công bố thông tin dịch vụ du lịch', ['UC14', 'UC15', 'UC16']),
    ('BUC06', 'Đặt dịch vụ du lịch', ['UC17', 'UC18', 'UC19']),
    ('BUC07', 'Quản lý nhà cung cấp dịch vụ', ['UC20']),
]

# tác nhân chính + tác nhân tham gia (Bảng 2)
ASSOC = {
    'UC01': ['ACT01'], 'UC02': ['ACT01'], 'UC03': ['ACT01', 'ACT02'], 'UC04': ['ACT01', 'ACT02', 'ACT03'],
    'UC05': ['ACT01'], 'UC06': ['ACT01'], 'UC07': ['ACT01'], 'UC08': ['ACT01', 'ACT02'], 'UC09': ['ACT01'],
    'UC10': ['ACT01'], 'UC11': ['ACT01', 'ACT03'], 'UC12': ['ACT01'], 'UC13': ['ACT01'], 'UC14': ['ACT02'],
    'UC15': ['ACT02'], 'UC16': ['ACT03'], 'UC17': ['ACT01'], 'UC18': ['ACT02'], 'UC19': ['ACT01', 'ACT02', 'ACT03'],
    'UC20': ['ACT03', 'ACT02'],
}

# (SUC mở rộng, SUC cơ sở) theo mục "Quan hệ với SUC khác"
EXTENDS = [
    ('UC02', 'UC01'), ('UC03', 'UC01'), ('UC04', 'UC01'),
    ('UC06', 'UC05'), ('UC17', 'UC05'),
    ('UC08', 'UC07'), ('UC11', 'UC07'), ('UC11', 'UC08'),
    ('UC13', 'UC12'), ('UC17', 'UC13'), ('UC17', 'UC08'),
]

EW, EH = 270, 42


def ellipse_pt(cx, cy, tx, ty):
    """điểm trên viền elip hướng về (tx, ty)"""
    a, b = EW / 2, EH / 2
    dx, dy = tx - cx, ty - cy
    t = 1 / math.sqrt((dx / a) ** 2 + (dy / b) ** 2)
    return cx + dx * t, cy + dy * t


def ell_at(cx, cy, deg):
    r = math.radians(deg)
    return cx + EW / 2 * math.cos(r), cy - EH / 2 * math.sin(r)


def draw_uc(cv, code, cx, cy):
    cv.box(cx - EW / 2, cy - EH / 2, EW, EH, 'circle', f'{code}. {UCS[code]}', size=12, fill=UC_FILL, stroke=UC_STROKE,
           lw=1.5)


def actor(cv, x, y, code, label_side='below'):
    """(x, y): tâm thân người; trả về điểm nối"""
    cv.stickman(x, y - 18, '', size=12)
    lines = ACTORS[code].split(chr(10))
    w = max(text_w(l, 12) for l in lines) + 10
    h = 15 * len(lines)
    if label_side == 'below':
        cv.text(x - w / 2, y + 20, w, h, ACTORS[code], size=12, align='center')
    elif label_side == 'left':
        cv.text(x - 16 - w, y - h / 2, w, h, ACTORS[code], size=12, align='right')
    else:
        cv.text(x + 16, y - h / 2, w, h, ACTORS[code], size=12, align='left')
    return x, y - 3


def diagram(ucs_groups, boundary_title, ext_list, actor_sides, gap_y=60, frame_pad=24, side_labels=False):
    """ucs_groups: [(tiêu đề gói | None, [UC...])]; actor_sides: {'ACT01': 'l', ...}"""
    cv = Canvas()
    nch = len(ext_list)
    chan_w = 22 + nch * 16 if nch else 0
    inner_w = EW + 2 * 40 + chan_w
    bx0 = 200
    by0 = 0
    ucx = bx0 + 40 + EW / 2 + (0 if not ucs_groups[0][0] else 14)
    pos = {}
    y = by0 + 44
    frames = []
    for title, ucs in ucs_groups:
        if title:
            fy0 = y
            y += 34
        for u in ucs:
            pos[u] = (ucx, y + EH / 2)
            y += gap_y
        if title:
            frames.append((title, fy0, y - gap_y + EH + 14))
            y += -gap_y + EH + 14 + 18
    by1 = y - gap_y + EH + 30 if not ucs_groups[0][0] else y + 4
    bw = inner_w + (28 if ucs_groups[0][0] else 0)
    cv.box(bx0, by0, bw, by1 - by0, 'rect', '', fill='#ffffff', stroke=BOX, lw=1)
    cv.text(bx0, by0 + 8, bw, 22, boundary_title, size=13, style='b', align='center')
    for title, fy0, fy1 in frames:
        cv.box(bx0 + 12, fy0, bw - 24, fy1 - fy0, 'rect', '', fill='#ffffff', stroke='#7a8490', lw=1, dashed=True)
        cv.text(bx0 + 20, fy0 + 4, bw - 40, 20, title, size=12, style='b', align='left')
    for u, (cx, cy) in pos.items():
        draw_uc(cv, u, cx, cy)
    # tác nhân
    act_pos = {}
    for side in ('l', 'r'):
        acts = [a for a, s in actor_sides.items() if s == side]
        want = []
        for a in acts:
            ys = [pos[u][1] for u in pos if a in ASSOC[u]]
            want.append([a, sum(ys) / len(ys)])
        want.sort(key=lambda v: v[1])
        for i in range(1, len(want)):
            if want[i][1] - want[i - 1][1] < 150:
                want[i][1] = want[i - 1][1] + 150
        ax = bx0 - 110 if side == 'l' else bx0 + bw + 110
        for a, yy in want:
            act_pos[a] = actor(cv, ax, yy, a, ('left' if side == 'l' else 'right') if side_labels else 'below')
    # đường liên kết
    for u, (cx, cy) in pos.items():
        same = {}
        for a in ASSOC[u]:
            if a in act_pos:
                same.setdefault(actor_sides[a], []).append(a)
        for a in ASSOC[u]:
            if a not in act_pos:
                continue
            ax, ay = act_pos[a]
            side = actor_sides[a]
            ax += 12 if side == 'l' else -12
            grp = sorted(same[side], key=lambda q: act_pos[q][1])
            k = grp.index(a)
            spread = 0 if len(grp) == 1 else (-14 + 28 * k / (len(grp) - 1))
            deg = (180 + spread) if side == 'l' else (0 - spread)
            px, py = ell_at(cx, cy, deg)
            cv.line([(ax, ay), (px, py)], color=LINE, width=1)
    # «extend»: đi ra bên phải vào hành lang rồi vào SUC cơ sở
    chans = sorted(ext_list, key=lambda e: abs(pos[e[0]][1] - pos[e[1]][1]))
    out_n, in_n = {}, {}
    for i, (ext, base) in enumerate(chans):
        (ex, ey), (bxx, byy) = pos[ext], pos[base]
        cxl = ucx + EW / 2 + 22 + i * 16
        down = ey > byy          # SUC mở rộng nằm dưới SUC cơ sở
        ko = out_n.get(ext, 0); out_n[ext] = ko + 1
        ki = in_n.get(base, 0); in_n[base] = ki + 1
        p0 = ell_at(ex, ey, (16 + 9 * ko) if down else -(16 + 9 * ko))
        p1 = ell_at(bxx, byy, -(16 + 9 * ki) if down else (16 + 9 * ki))
        pts = [p0, (cxl, p0[1]), (cxl, p1[1]), p1]
        cv.line(pts, arrow='open', dashed=True, color=EXT, width=1.2)
        my = (p0[1] + p1[1]) / 2
        cv.text(cxl + 2, my - 7, 56, 14, '«extend»', size=10, style='i', color=EXT, bg=True)
    return cv


def package_diagram(code, name, ucs):
    sides = {}
    for u in ucs:
        for i, a in enumerate(ASSOC[u]):
            if a not in sides:
                sides[a] = 'l' if a == ASSOC[ucs[0]][0] else 'r'
    exts = [e for e in EXTENDS if e[0] in ucs and e[1] in ucs]
    return diagram([(None, ucs)], f'Gói {code}. {name}', exts, sides)


def overall_diagram():
    groups = [(f'Gói {c}. {n}', u) for c, n, u in PACKAGES]
    return diagram(groups, 'Hệ thống hỗ trợ du lịch tự túc “Hành Trình”', EXTENDS,
                   {'ACT01': 'l', 'ACT02': 'r', 'ACT03': 'r'}, gap_y=54, side_labels=True)
