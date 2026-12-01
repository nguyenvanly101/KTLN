"""Mẫu activity diagram kiểu mới cho một hàm (UML 2.5.1 – activity là phương thức của operation):
- tham số vào/ra là nút tham số (activity parameter node) nằm trên viền khung act;
- mỗi lời gọi phương thức của lớp thực thể là một call operation action: tên phương thức, dòng dưới (Lớp::);
- bảng CSDL là nút «datastore» ở làn bên phải, mũi tên luồng đối tượng chỉ chiều đọc (bảng → hành động) hoặc ghi (hành động → bảng);
- mỗi nút quyết định một điều kiện; nhánh lỗi gán kết quả lỗi rồi đi tới nút nối (E) dẫn về tham số ra, không kéo đường dài.
Mẫu: BaoSaiService.guiBaoSai (UC04, thông điệp 3.1.1 – 3.8)."""
import sys
from PIL import Image, ImageDraw
from activity import font, tw, wrap

SC = 3
FS = 14
img = Image.new('RGB', (1340 * SC, 1600 * SC), 'white')
d = ImageDraw.Draw(img)
s = lambda v: v * SC
LW = 3
F = font(FS * SC)
FI = font(int((FS - 1) * SC))


def text_c(x, y, t, f=F):
    d.text((s(x), s(y)), t, font=f, fill='black', anchor='mm')


def line(pts, arrow=True, dash=False):
    P = [(s(a), s(b)) for a, b in pts]
    if dash:
        import math
        for (x1, y1), (x2, y2) in zip(P, P[1:]):
            L = math.hypot(x2 - x1, y2 - y1); t = 0
            while t < L:
                e = min(t + 24, L)
                d.line([(x1 + (x2 - x1) * t / L, y1 + (y2 - y1) * t / L), (x1 + (x2 - x1) * e / L, y1 + (y2 - y1) * e / L)], fill='black', width=LW)
                t += 40
    else:
        d.line(P, fill='black', width=LW, joint='curve')
    if arrow:
        import math
        (x1, y1), (x2, y2) = P[-2], P[-1]
        a = math.atan2(y2 - y1, x2 - x1)
        for da in (0.45, -0.45):
            d.line([(x2, y2), (x2 - s(9) * math.cos(a + da), y2 - s(9) * math.sin(a + da))], fill='black', width=LW)


def action(cx, y, lines, w=None):
    w = w or max(tw(l) for l in lines) + 30
    h = len(lines) * 19 + 16
    d.rounded_rectangle([s(cx - w / 2), s(y), s(cx + w / 2), s(y + h)], radius=s(12), outline='black', width=LW, fill='white')
    for i, l in enumerate(lines):
        text_c(cx, y + 8 + 19 * i + 10, l, F if i == 0 else FI)
    return (cx - w / 2, y, cx + w / 2, y + h)


def diamond(cx, y, r=20):
    d.polygon([(s(cx), s(y)), (s(cx + r), s(y + r)), (s(cx), s(y + 2 * r)), (s(cx - r), s(y + r))], outline='black', fill='white', width=LW)
    return y + 2 * r


def guard(x, y, t, anchor='la'):
    d.text((s(x), s(y)), '[' + t + ']', font=FI, fill='black', anchor=anchor)


def store(cx, y, name):
    w = max(tw(name), tw('«datastore»')) + 30
    d.rectangle([s(cx - w / 2), s(y), s(cx + w / 2), s(y + 46)], outline='black', width=LW, fill='white')
    text_c(cx, y + 14, '«datastore»', FI)
    text_c(cx, y + 32, name)
    return (cx - w / 2, y, cx + w / 2, y + 46)


def param(x, y, t, w=None, h=26):
    w = w or tw(t) + 16
    d.rectangle([s(x), s(y), s(x + w), s(y + h)], outline='black', width=LW, fill='white')
    text_c(x + w / 2, y + h / 2, t, FI)
    return (x, y, x + w, y + h)


def conn(cx, cy, t='E'):
    d.ellipse([s(cx - 12), s(cy - 12), s(cx + 12), s(cy + 12)], outline='black', width=LW, fill='white')
    text_c(cx, cy, t, FI)


# ---------------------------------------------------------------- khung
X0, Y0, X1 = 30, 40, 1300
SX, CX, EX, CH = 170, 520, 830, 1110      # cột: kho dữ liệu | luồng chính | nhánh lỗi | nhánh thông tin chung
title = 'act guiBaoSai'
tw0 = tw(title) + 24
# tham số vào trên viền trên
pins = ['loai: String', 'ma: Ma', 'muc: String', 'moTa: String']
px = [CX - 270, CX - 90, CX + 90, CX + 270]
for x, t in zip(px, pins):
    param(x - 60, Y0 - 13, t, 120)
a0 = action(CX, Y0 + 60, ['Nhận loai, ma, muc, moTa'], 600)
for x in px:
    line([(x, Y0 + 13), (x, a0[1])])
# 3.2
a1 = action(CX, a0[3] + 30, ['kiemTraMoTa(moTa)', '(BaoSaiService::) – 3.2'])
line([(CX, a0[3]), (CX, a1[1])])
yd = a1[3] + 30; line([(CX, a1[3]), (CX, yd)]); yb = diamond(CX, yd)
e1 = action(EX, yd, ['kq ← lỗi UC04-E1'])
line([(CX + 20, yd + 20), (e1[0], yd + 20)]); guard(CX + 26, yd + 16, 'thiếu mô tả', 'lb')
line([(e1[2], yd + 20), (e1[2] + 28, yd + 20)]); conn(e1[2] + 40, yd + 20)
guard(CX + 6, yb + 2, 'có mô tả')
# quyết định theo loại
yd2 = yb + 40; line([(CX, yb), (CX, yd2)]); yb2 = diamond(CX, yd2)
guard(CX + 6, yb2 + 2, 'loai = cơ sở')
guard(CX + 26, yd2 + 16, 'loai = địa điểm', 'lb')
# 3.3
b1 = action(CX, yb2 + 34, ['kiemTraDangCongBo(maCoSo)', '(CoSoDichVu::) – 3.3'])
line([(CX, yb2), (CX, b1[1])])
st = store(SX, b1[1] + 2, 'CoSoDichVu'); line([(st[2], b1[1] + 25), (b1[0], b1[1] + 25)])
yd3 = b1[3] + 30; line([(CX, b1[3]), (CX, yd3)]); yb3 = diamond(CX, yd3)
e3 = action(EX, yd3, ['kq ← lỗi UC04-E3'])
line([(CX + 20, yd3 + 20), (e3[0], yd3 + 20)]); guard(CX + 26, yd3 + 16, 'cơ sở không còn công bố', 'lb')
line([(e3[2], yd3 + 20), (e3[2] + 28, yd3 + 20)]); conn(e3[2] + 40, yd3 + 20)
guard(CX + 6, yb3 + 2, 'cơ sở còn công bố')
# 3.4
b2 = action(CX, yb3 + 34, ['kiemTraTrung(maKhach, maCoSo, muc)', '(BaoSaiCoSo::) – 3.4'])
line([(CX, yb3), (CX, b2[1])])
st2 = store(SX, b2[1] + 2, 'BaoSaiCoSo'); line([(st2[2], b2[1] + 25), (b2[0], b2[1] + 25)])
yd4 = b2[3] + 30; line([(CX, b2[3]), (CX, yd4)]); yb4 = diamond(CX, yd4)
e2 = action(EX, yd4, ['kq ← lỗi UC04-E2'])
line([(CX + 20, yd4 + 20), (e2[0], yd4 + 20)]); guard(CX + 26, yd4 + 16, 'đã có báo sai đang chờ', 'lb')
line([(e2[2], yd4 + 20), (e2[2] + 28, yd4 + 20)]); conn(e2[2] + 40, yd4 + 20)
guard(CX + 6, yb4 + 2, 'chưa có báo sai đang chờ')
# 3.5
b3 = action(CX, yb4 + 34, ['taoBaoSai(maKhach, maCoSo, muc, moTa)', '(BaoSaiCoSo::) – 3.5'])
line([(CX, yb4), (CX, b3[1])])
st3 = store(SX, b3[1] + 2, 'BaoSaiCoSo'); line([(b3[0], b3[1] + 25), (st3[2], b3[1] + 25)])
# nhánh thông tin chung (3.6), cột ngoài cùng
c1 = action(CH, b3[1], ['taoBaoSai(maKhach, maMuc, muc, moTa)', '(BaoSaiThongTinChung::) – 3.6'])
line([(CX + 20, yd2 + 20), (CH, yd2 + 20), (CH, c1[1])])
st4 = store(CH, c1[3] + 40, 'BaoSaiThongTinChung'); line([(CH + 90, c1[3]), (CH + 90, st4[1])])
# nút hợp
ym = b3[3] + 70; line([(CX, b3[3]), (CX, ym)]); diamond(CX, ym)
line([(CH - 90, c1[3]), (CH - 90, ym + 20), (CX + 20, ym + 20)])
# 3.7
b4 = action(CX, ym + 74, ['taoThongBao(nguoiXuLy, "Có báo sai mới")', '(ThongBao::) – 3.7'])
line([(CX, ym + 40), (CX, b4[1])])
st5 = store(SX, b4[1] + 2, 'ThongBao'); line([(b4[0], b4[1] + 25), (st5[2], b4[1] + 25)])
b5 = action(CX, b4[3] + 30, ['kq ← KetQua thành công'])
line([(CX, b4[3]), (CX, b5[1])])
yk = b5[3] + 30; line([(CX, b5[3]), (CX, yk)]); diamond(CX, yk)
conn(EX, yk + 20); line([(EX - 12, yk + 20), (CX + 20, yk + 20)])
text_c(EX, yk + 46, '(từ E1, E2, E3)', FI)
Y1 = yk + 110
line([(CX, yk + 40), (CX, Y1 - 13)])
d.rectangle([s(X0), s(Y0), s(X1), s(Y1)], outline='black', width=LW)
d.line([(s(X0), s(Y0 + 30)), (s(X0 + tw0), s(Y0 + 30)), (s(X0 + tw0 + 10), s(Y0 + 20)), (s(X0 + tw0 + 10), s(Y0))], fill='black', width=LW)
d.text((s(X0 + 8), s(Y0 + 7)), title, font=F, fill='black')
for x, t in zip(px, pins):
    param(x - 60, Y0 - 13, t, 120)
param(CX - 60, Y1 - 13, 'kq: KetQua', 120)
img = img.crop((0, 0, s(X1 + 30), s(Y1 + 30)))
img.save(sys.argv[1], dpi=(300, 300))
print(img.size)
