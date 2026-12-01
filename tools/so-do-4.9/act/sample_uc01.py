"""Bản mẫu UC01 để duyệt: tách mục 4.9.2 từ file 4.9 (activity), viết lại 4.9.2.2 Xác định unit
bằng cách xét từng thông điệp trên sequence diagram: hàm nào là hàm nhỏ nhất (không gọi hàm nào khác
của hệ thống, không phải hàm có sẵn của framework) thì là unit.

python sample_uc01.py <docx 4.9 activity> <docx mẫu>
"""
import copy, re, sys
import docx
from docx.table import Table

SRC, DST = sys.argv[1:3]
W = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
d = docx.Document(SRC)
body = d.element.body


def ptext(el):
    return ''.join(t.text or '' for t in el.iter(W + 't'))


def set_text(p_el, text):
    runs = p_el.findall(W + 'r')
    for r in runs[1:]:
        p_el.remove(r)
    ts = runs[0].findall(W + 't')
    for t in ts[1:]:
        runs[0].remove(t)
    ts[0].text = text
    ts[0].set('{http://www.w3.org/XML/1998/namespace}space', 'preserve')


# ---------------------------------------------------------------- chỉ giữ mục UC01
keep = False
for el in list(body.iterchildren()):
    if el.tag == W + 'sectPr':
        continue
    t = ptext(el) if el.tag == W + 'p' else ''
    if t.startswith('4.9.2. UC01'):
        keep = True
    elif re.match(r'4\.9\.3\. ', t):
        keep = False
    if not keep:
        body.remove(el)

# ---------------------------------------------------------------- xét từng thông điệp của Hình 4.39
UNIT = 'Unit'
DP = 'Không – hàm điều phối'
FW = 'Không – có sẵn của framework'
UI = 'Không – thao tác của người dùng'
rows = [
    ('1, 3, 6, A1', 'Khách → View', 'chonTraCuu(), nhapTieuChi(…), chonKetQua(…), chonViTri(…)', '—', UI),
    ('1.1', 'View → Controller', 'TraCuuThongTinController.moTraCuu()', '1.1.1', DP),
    ('1.1.1', 'Controller → Model', 'TraCuuThongTinService.moTraCuu()', '1.1.2, 1.1.3', DP),
    ('1.1.2', 'Model → Model', 'DiaDiemDuLich.layDanhSachDiemDen()', 'chỉ SELECT', UNIT),
    ('1.1.3', 'Model → Model', 'TraCuuThongTinService.layLoaiThongTin()', 'không', UNIT),
    ('1.2', 'Controller → View', 'hienThiTieuChi(dsDiemDen, dsLoaiThongTin)', '—', FW),
    ('3.1', 'View → Controller', 'TraCuuThongTinController.traCuu(tieuChi)', '3.1.1', DP),
    ('3.1.1', 'Controller → Model', 'TraCuuThongTinService.traCuu(tieuChi)', '3.2 – 3.6', DP),
    ('3.2', 'Model → Model', 'TraCuuThongTinService.kiemTraTieuChi(tieuChi)', 'không', UNIT),
    ('3.3', 'Model → Model', 'DiaDiemDuLich.timTheoTieuChi(tieuChi)', 'chỉ SELECT', UNIT),
    ('3.4', 'Model → Model', 'CoSoDichVu.timDaCongBo(tieuChi)', 'chỉ SELECT', UNIT),
    ('3.5', 'Model → Model', 'DichVuDuLich.timDaCongBo(tieuChi)', 'chỉ SELECT', UNIT),
    ('3.6, A1.3.2', 'Model → Model', 'NhaCungCapDichVu.locDangHoatDong(dsMaNCC)', 'chỉ SELECT', UNIT),
    ('E1, A2, 3.7', 'Controller → View', 'baoLoi(tieuChiSai), thongBaoKhongCoKetQua(), hienThiKetQua(dsKetQua, banDo)', '—', FW),
    ('6.1', 'View → Controller', 'TraCuuThongTinController.xemChiTiet(loai, ma)', '6.1.1', DP),
    ('6.1.1', 'Controller → Model', 'TraCuuThongTinService.xemChiTiet(loai, ma)', '6.2 – 6.7', DP),
    ('6.2', 'Model → Model', 'DiaDiemDuLich.layChiTiet(ma)', 'chỉ SELECT', UNIT),
    ('6.3', 'Model → Model', 'CoSoDichVu.layChiTiet(ma)', 'chỉ SELECT', UNIT),
    ('6.4', 'Model → Model', 'DichVuDuLich.layChiTiet(ma)', 'chỉ SELECT', UNIT),
    ('6.5', 'Model → Model', 'DanhGiaDichVu.layDanhGiaHienThi(ma)', 'chỉ SELECT', UNIT),
    ('6.6', 'Model → Model', 'CauHoi.layTheoMuc(ma)', 'chỉ SELECT', UNIT),
    ('6.7', 'Model → Model', 'BaiKinhNghiem.layTheoMuc(ma)', 'chỉ SELECT', UNIT),
    ('E2, 6.8', 'Controller → View', 'thongBaoKhongConHienThi(), hienThiChiTiet(…)', '—', FW),
    ('A1.1', 'View → Controller', 'TraCuuThongTinController.timGanViTri(viTri)', 'A1.1.1', DP),
    ('A1.1.1', 'Controller → Model', 'TraCuuThongTinService.timGanViTri(viTri)', 'A1.2, A1.3, A1.3.2', DP),
    ('A1.2', 'Model → Model', 'DiaDiemDuLich.timGanViTri(viTri, loaiCanTim)', 'chỉ SELECT', UNIT),
    ('A1.3', 'Model → Model', 'CoSoDichVu.timGanViTri(viTri)', 'chỉ SELECT', UNIT),
    ('x.1 (SELECT …)', 'Model → Database', 'câu lệnh đọc của unit đứng ngay trên', '—', FW),
    ('KetQua', 'Model → Controller', 'giá trị trả về của hàm Service', '—', 'Không – thông điệp trả về'),
]

secs = {}
cur = None
for el in body.iterchildren():
    if el.tag == W + 'p' and re.match(r'4\.9\.2\.\d\. ', ptext(el)):
        cur = ptext(el)
        secs[cur] = [el]
    elif cur:
        secs[cur].append(el)

xd = secs['4.9.2.2. Xác định unit']
paras = [e for e in xd if e.tag == W + 'p']
cap_unit = [p for p in paras if ptext(p).startswith('Bảng') and 'Các unit' in ptext(p)][0]
unit_tbl = [e for e in xd if e.tag == W + 'tbl'][0]
body_p = [p for p in paras[1:] if p is not cap_unit]
tmpl_p = body_p[0]
for p in body_p:
    body.remove(p)


def para(text):
    p = copy.deepcopy(tmpl_p)
    set_text(p, text)
    return p


intro1 = [
    'Unit là hàm nhỏ nhất do nhóm viết: hàm không gọi tới hàm nào khác của hệ thống. Để tìm unit của UC01, xét lần lượt mọi thông điệp '
    'trên sequence diagram ở Hình 4.39 theo ba câu hỏi: thông điệp đó có phải là một hàm của hệ thống không; nếu có, trên sơ đồ hàm đó có '
    'gửi tiếp thông điệp gọi hàm khác không; và hàm đó do nhóm viết hay là hàm có sẵn của framework (ASP.NET Core MVC, Entity Framework Core).',
    'Thao tác của khách trên giao diện (1, 3, 6, A1) không phải hàm. Action của TraCuuThongTinController và hàm cùng tên của '
    'TraCuuThongTinService đều gửi tiếp thông điệp gọi hàm khác nên chưa phải hàm nhỏ nhất; chúng là hàm điều phối, trình tự gọi của chúng '
    'chính là sequence diagram. Các thao tác hiển thị của View được dựng bằng Razor view qua View() của ASP.NET Core MVC, câu lệnh SELECT '
    'do Entity Framework Core sinh khi unit đọc dữ liệu, nên đều không tách thành unit. Còn lại các thông điệp tự gọi trên Model: sau mỗi '
    'thông điệp này chỉ còn câu lệnh gửi tới Database (hoặc không có gì), tức hàm không gọi hàm nào khác của hệ thống, nên là unit '
    '(Bảng 4.153).',
]
anchor = xd[0]
for t in intro1:
    p = para(t)
    anchor.addnext(p)
    anchor = p
cap_x = copy.deepcopy(cap_unit)
set_text(cap_x, 'Bảng 4.153. Xét các thông điệp trên sequence diagram UC01')
anchor.addnext(cap_x)
anchor = cap_x

# bảng xét thông điệp: chép bảng unit 4 cột rồi thêm một cột
tx = copy.deepcopy(unit_tbl)
grid = tx.find(W + 'tblGrid')
cols = grid.findall(W + 'gridCol')
total = sum(int(c.get(W + 'w')) for c in cols)
cols[1].addnext(copy.deepcopy(cols[1]))
widths = [int(total * f) for f in (0.11, 0.15, 0.36, 0.14, 0.24)]
for c, w in zip(grid.findall(W + 'gridCol'), widths):
    c.set(W + 'w', str(w))
trs = tx.findall(W + 'tr')
for tr in trs[2:]:
    tx.remove(tr)
for tr in trs[:2]:
    tcs = tr.findall(W + 'tc')
    tcs[0].addnext(copy.deepcopy(tcs[1]))
    for tc, w in zip(tr.findall(W + 'tc'), widths):
        tw = tc.find(f'{W}tcPr/{W}tcW')
        if tw is not None:
            tw.set(W + 'w', str(w))
row_tmpl = trs[1]
tx.remove(row_tmpl)
hdr = trs[0].findall(W + 'tc')
for tc, t in zip(hdr, ('Số', 'Gửi → nhận', 'Thông điệp (hàm)', 'Gọi tiếp', 'Là unit?')):
    set_text(tc.find(W + 'p'), t)
for r in rows:
    tr = copy.deepcopy(row_tmpl)
    for tc, t in zip(tr.findall(W + 'tc'), r):
        set_text(tc.find(W + 'p'), t)
    tx.append(tr)
anchor.addnext(tx)
anchor = tx

p = para('Kết quả UC01 có 15 unit (Bảng 4.154). Thông điệp 3.6 và A1.3.2 cùng gọi NhaCungCapDichVu.locDangHoatDong nên chỉ tính một unit. '
         'Cả 15 unit lần đầu xuất hiện ở UC01 nên đều được thiết kế ở 4.9.2.3 và vẽ activity diagram ở 4.9.2.4.')
anchor.addnext(p)
set_text(cap_unit, 'Bảng 4.154. Các unit của UC01')

# ---------------------------------------------------------------- đánh lại số bảng trong mẫu (thêm một bảng nên +1 từ 4.154)
n = 152
for el in body.iter(W + 'p'):
    t = ptext(el)
    m = re.match(r'Bảng 4\.(\d+)\. Thiết kế unit', t)
    if m:
        n += 1
for el in body.iter(W + 'p'):
    t = ptext(el)
    m = re.match(r'Bảng 4\.(\d+)\. (Thiết kế unit.*)', t)
    if m:
        set_text(el, f'Bảng 4.{int(m.group(1)) + 1}. {m.group(2)}')
    elif '(Bảng 4.154 – 4.168)' in t:
        set_text(el, t.replace('(Bảng 4.154 – 4.168)', '(Bảng 4.155 – 4.169)'))
d.save(DST)
print('ok')
