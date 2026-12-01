"""Activity của unit CoSoDichVu.kiemTraDangCongBo(maCoSo): Boolean – chỉ các bước bên trong hàm, không gọi hàm khác."""
import sys, math
from PIL import Image, ImageDraw
from activity import font, tw

SC, FS, LW = 3, 14, 3
W_, H_ = 760, 620
img = Image.new('RGB', (W_ * SC, H_ * SC), 'white'); d = ImageDraw.Draw(img)
s = lambda v: v * SC
F, FI = font(FS * SC), font((FS - 1) * SC)


def tc(x, y, t, f=F): d.text((s(x), s(y)), t, font=f, fill='black', anchor='mm')


def line(p, arrow=True):
    P = [(s(a), s(b)) for a, b in p]; d.line(P, fill='black', width=LW)
    if arrow:
        (x1, y1), (x2, y2) = P[-2], P[-1]; a = math.atan2(y2 - y1, x2 - x1)
        for da in (0.45, -0.45):
            d.line([(x2, y2), (x2 - s(9) * math.cos(a + da), y2 - s(9) * math.sin(a + da))], fill='black', width=LW)


def act(cx, y, lines):
    w = max(tw(l) for l in lines) + 32; h = len(lines) * 19 + 16
    d.rounded_rectangle([s(cx - w / 2), s(y), s(cx + w / 2), s(y + h)], radius=s(12), outline='black', width=LW, fill='white')
    for i, l in enumerate(lines): tc(cx, y + 18 + 19 * i, l)
    return cx - w / 2, y, cx + w / 2, y + h


def box(x, y, w, h, lines, f=FI):
    d.rectangle([s(x), s(y), s(x + w), s(y + h)], outline='black', width=LW, fill='white')
    for i, l in enumerate(lines): tc(x + w / 2, y + h / 2 + (i - (len(lines) - 1) / 2) * 18, l, f if i == 0 and len(lines) > 1 else F)


def dia(cx, y, r=20):
    d.polygon([(s(cx), s(y)), (s(cx + r), s(y + r)), (s(cx), s(y + 2 * r)), (s(cx - r), s(y + r))], outline='black', fill='white', width=LW)


def guard(x, y, t, a='la'): d.text((s(x), s(y)), '[' + t + ']', font=FI, fill='black', anchor=a)


X0, Y0, X1, Y1 = 30, 40, 730, 590
CX = 300
title = 'act kiemTraDangCongBo'
d.rectangle([s(X0), s(Y0), s(X1), s(Y1)], outline='black', width=LW)
t0 = tw(title) + 24
d.line([(s(X0), s(Y0 + 30)), (s(X0 + t0), s(Y0 + 30)), (s(X0 + t0 + 10), s(Y0 + 20)), (s(X0 + t0 + 10), s(Y0))], fill='black', width=LW)
d.text((s(X0 + 8), s(Y0 + 7)), title, font=F, fill='black')
# tham số vào trên viền trên
box(CX - 70, Y0 - 13, 140, 26, ['maCoSo: Ma'])
a1 = act(CX, Y0 + 70, ['TrangThai ← TrangThai của CoSoDichVu', 'có MaCoSo = maCoSo (rỗng nếu không có)'])
line([(CX, Y0 + 13), (CX, a1[1])])
# kho dữ liệu
box(560, a1[1] + 4, 130, 46, ['«datastore»', 'CoSoDichVu'])
line([(560, a1[1] + 27), (a1[2], a1[1] + 27)])
yd = a1[3] + 40; line([(CX, a1[3]), (CX, yd)]); dia(CX, yd)
t_ok = act(CX, yd + 90, ['kq ← đúng'])
t_no = act(CX + 230, yd + 90, ['kq ← sai'])
line([(CX, yd + 40), (CX, t_ok[1])]); guard(CX + 6, yd + 44, 'TrangThai = “Đã công bố”')
line([(CX + 20, yd + 20), (CX + 230, yd + 20), (CX + 230, t_no[1])]); guard(CX + 26, yd + 16, 'TrangThai khác “Đã công bố”', 'lb')
ym = t_ok[3] + 40; dia(CX, ym)
line([(CX, t_ok[3]), (CX, ym)])
line([(CX + 230, t_no[3]), (CX + 230, ym + 20), (CX + 20, ym + 20)])
line([(CX, ym + 40), (CX, Y1 - 13)])
box(CX - 70, Y1 - 13, 140, 26, ['kq: Boolean'])
img.save(sys.argv[1], dpi=(300, 300)); print(img.size)
