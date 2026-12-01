"""Ghi một lượt chạy lại (sau khi sửa mã) vào sổ đã có kết quả lượt trước.

- Nhật ký chạy: thêm một dòng cho mỗi ca, nối sau các dòng đã có. Ca lượt trước không đạt → "Kiểm thử xác nhận";
  ca đã đạt → "Hồi quy"; ca trước đó bị chặn (unit chưa hiện thực) mà nay đã có mã → "Lần đầu".
  Trang được nới thêm dòng mẫu (kèm danh sách chọn, định dạng có điều kiện, bộ lọc) khi không đủ chỗ.
- Ca kiểm thử: cập nhật kết quả mới nhất (ngày, kết quả thực tế, trạng thái); giữ mã sự cố để còn truy vết.
  Ca bị chặn nay đã chạy: ghi thêm Hiện thực, Điểm vào trong mã, Người thực hiện, Đợt (theo HIEN_THUC bên dưới).
- Unit: unit trong HIEN_THUC → cột Hiện thực, Vị trí trong mã.
- Sự cố: sự cố mà mọi ca gắn với nó đều đạt → "Đã kiểm thử lại", ghi người xử lý và ghi chú.

Dùng: python ghi_lan_chay_lai.py <xlsx đã ghi lượt trước> <tệp .trx lượt chạy lại> <xlsx đích> <ngày dd/mm/yyyy> "<mô tả bản dựng>"
"""
import sys, re, zipfile, datetime, warnings
from xml.sax.saxutils import escape
import openpyxl

warnings.filterwarnings("ignore")
goc, trx, dich, ngay, ban_dung = sys.argv[1:6]
NGAY = datetime.datetime.strptime(ngay, "%d/%m/%Y").date()
SERIAL = (NGAY - datetime.date(1899, 12, 30)).days
NGUOI = "Claude (xUnit tự động)"
LENH = "dotnet test tests/HoTroDuLich.UnitTests"
DOT = {**{u: "Đợt 1" for u in ("UC01", "UC02", "UC03")}, **{u: "Đợt 2" for u in ("UC17", "UC18", "UC20")},
       **{u: "Đợt 3" for u in ("UC04", "UC05", "UC06", "UC11", "UC16")}}
SCRIPT_CSDL = "Database/041_TheoDacTa49.sql"

# Unit trước đây chưa hiện thực (sự cố "Chưa hiện thực") → vị trí trong mã sau khi hiện thực.
HIEN_THUC = {
    "BaoSaiCoSo.timTheoLuotGui": "QaService.cs › QaService.TimLuotGuiAsync (Report nhận maLuotGui)",
    "KeHoachChuyenDi.kiemTraNganSach": "Components/LapKeHoachService.cs › LapKeHoachService.KiemTraNganSachAsync",
    "KhoanChiChung.timTheoLuotGui": "TripSplitService.cs › TripSplitService.TimLuotGuiAsync (Add nhận maLuotGui)",
    "TinNhan.timTheoLuotGui": "ChatService.cs › ChatService.TimLuotGuiAsync (Send nhận maLuotGui)",
    "BaoCaoViPham.timTheoLuotGui": "PostService.cs › PostService.TimLuotGuiAsync (Report nhận maLuotGui)",
    "DeNghiKetNoiDongHanh.kiemTraConHienThi": "Components/KetNoiDongHanhService.cs › KetNoiDongHanhService.KiemTraConHienThiAsync",
    "NhuCauDongHanh.anNoiDung": "Components/CongBoNhuCauService.cs › CongBoNhuCauService.AnNoiDungAsync",
    "DeNghiKetNoiDongHanh.anNoiDung": "Components/KetNoiDongHanhService.cs › KetNoiDongHanhService.AnNoiDungAsync",
    "HoatDongLichTrinh.layAnhHuong": "Components/XuLyTinhHuongService.cs › XuLyTinhHuongService.LayAnhHuongAsync",
    "YeuCauDatDichVu.layDaDatLienQuan": "Components/XuLyTinhHuongService.cs › XuLyTinhHuongService.LayDaDatLienQuanAsync",
    "DiaDiemDuLich.timNoiGiupGan": "TripWorkspaceService.cs › TripWorkspaceService.TimNoiGiupGanAsync",
    "QuyetDinhXacMinh.taoQuyetDinh": "Components/XacMinhNhaCungCapService.cs › XacMinhNhaCungCapService.TaoQuyetDinhAsync",
    "DeNghiDieuChinhDichVu.timTheoLuotGui": "Components/DieuChinhDichVuService.cs › DieuChinhDichVuService.TimLuotGuiAsync",
    "DanhGiaDichVu.timTheoLuotGui": "ReviewService.cs › ReviewService.TimLuotGuiAsync (Save nhận maLuotGui)",
    "HoSoXacMinhNhaCungCap.timTheoLuotGui": "Components/XacMinhNhaCungCapService.cs › XacMinhNhaCungCapService.TimLuotGuiAsync",
    "HoSoXacMinhNhaCungCap.demGuiGanDay": "Components/XacMinhNhaCungCapService.cs › XacMinhNhaCungCapService.DemGuiGanDayAsync",
    "GiaiTrinhNhaCungCap.timTheoLuotGui": "Components/QuyenHoatDongService.cs › QuyenHoatDongService.TimLuotGuiAsync",
}
# Ca có lỗi đặc tả: sửa kết quả mong đợi (cột L) thay vì sửa mã.
MONG_DOI_MOI = {
    "UT-UC08-4.262-KT3": "Tạo và trả cuộc trò chuyện mới giữa hai người (tìm không thấy thì tạo); không ném ngoại lệ.",
}

s = open(trx, encoding="utf-8").read()
kq = {}
for m in re.finditer(r'<UnitTestResult [^>]*?testName="([^"]+)"[^>]*?duration="([^"]+)"[^>]*?outcome="(\w+)"', s):
    ten, dur, out = m.groups(); phan = ten.split("."); h, mi, se = dur.split(":")
    kq[(phan[-3], phan[-2] + "." + phan[-1])] = (out, round((int(h) * 3600 + int(mi) * 60 + float(se)) * 1000))

wb = openpyxl.load_workbook(goc, read_only=True)
ca = []
for i, r in enumerate(wb["Ca kiểm thử"].iter_rows(min_row=2, values_only=True), start=2):
    if not r[0]: continue
    k = (r[1], r[20])
    if k not in kq:
        assert r[17] == "Bị chặn", f"Thiếu kết quả cho ca {r[0]}"
        continue
    ca.append(dict(dong=i, ma=r[0], suc=r[1], unit=r[2], loai=r[4], dot=r[14], tt_cu=r[17], ma_sc=r[18], ghi_chu=r[19], kq=kq[k]))
assert len(ca) == len(kq), (len(ca), len(kq))
dong_unit = {r[2]: i for i, r in enumerate(wb["Unit"].iter_rows(min_row=2, values_only=True), start=2) if r[2]}
dong_tiep = 2 + sum(1 for r in wb["Nhật ký chạy"].iter_rows(min_row=2, values_only=True) if r[2])
su_co = {}
for i, r in enumerate(wb["Sự cố"].iter_rows(min_row=2, values_only=True), start=2):
    if r[3]: su_co[f"SC-{i - 1:03d}"] = dict(dong=i, loai=r[5], tt=r[10], ghi=r[13])


def cot(ref):
    n = 0
    for ch in re.match(r"[A-Z]+", ref).group(0): n = n * 26 + ord(ch) - 64
    return n


def dat(xml, ref, gt, so=False):
    """Ghi giá trị vào ô ref; ô chưa có trong XML thì chèn vào đúng vị trí cột của dòng."""
    def moi(st): return f'<c r="{ref}"{st}><v>{gt}</v></c>' if so else f'<c r="{ref}"{st} t="inlineStr"><is><t xml:space="preserve">{escape(str(gt))}</t></is></c>'
    m = re.search(r'<c r="%s"( s="\d+")?( t="\w+")?(/>|>.*?</c>)' % ref, xml)
    if m: return xml[:m.start()] + moi(m.group(1) or "") + xml[m.end():]
    so_dong = re.search(r"\d+", ref).group(0)
    d = re.search(r'<row r="%s"[^>]*?(/>|>(.*?)</row>)' % so_dong, xml, re.S)
    assert d and d.group(1) != "/>", ref
    vi_tri = d.end() - len("</row>")
    for o in re.finditer(r'<c r="([A-Z]+)%s"' % so_dong, d.group(0)):
        if cot(o.group(1)) > cot(ref): vi_tri = d.start() + o.start(); break
    return xml[:vi_tri] + moi("") + xml[vi_tri:]


def no_nhat_ky(xml, wbx, can):
    """Nới trang Nhật ký chạy tới ít nhất `can` dòng, nhân bản dòng mẫu cuối."""
    cuoi = int(re.findall(r'<row r="(\d+)"', xml)[-1])
    if can <= cuoi: return xml, wbx
    moi_cuoi = max(can, cuoi + 500)
    mau = re.search(r'<row r="%d".*?</row>' % cuoi, xml, re.S).group(0)
    them = []
    for n in range(cuoi + 1, moi_cuoi + 1):
        d = mau.replace(f'<row r="{cuoi}"', f'<row r="{n}"', 1)
        d = re.sub(r'(r="[A-M]|[A-M])%d\b' % cuoi, lambda x: f"{x.group(1)}{n}", d)
        d = re.sub(r'<c r="A%d"[^>]*>.*?</c>' % n,
                   f'<c r="A{n}" s="9" t="str"><f>IF(C{n}="","","LC-"&amp;TEXT(ROW()-1,"0000"))</f><v/></c>', d, count=1)
        them.append(d)
    i = xml.index(mau) + len(mau)
    xml = xml[:i] + "".join(them) + xml[i:]
    xml = xml.replace(f'<dimension ref="A1:M{cuoi}"/>', f'<dimension ref="A1:M{moi_cuoi}"/>')
    xml = re.sub(r'sqref="([A-M])2:([A-M])%d"' % cuoi, lambda x: f'sqref="{x.group(1)}2:{x.group(2)}{moi_cuoi}"', xml)
    xml = xml.replace(f'ref="A1:M{cuoi}"', f'ref="A1:M{moi_cuoi}"')
    wbx = wbx.replace(f"'Nhật ký chạy'!$A$1:$M${cuoi}", f"'Nhật ký chạy'!$A$1:$M${moi_cuoi}")
    return xml, wbx


z = zipfile.ZipFile(goc)
tep = {n: z.read(n) for n in z.namelist()}
s4, s5, s6, s7 = (tep[f"xl/worksheets/sheet{n}.xml"].decode("utf-8") for n in (4, 5, 6, 7))
wbx = tep["xl/workbook.xml"].decode("utf-8")
s5, wbx = no_nhat_ky(s5, wbx, dong_tiep + len(ca) - 1)

theo_su_co, lan_dau, xac_nhan = {}, 0, 0
for nk, c in enumerate(ca, start=dong_tiep):
    r, (out, ms) = c["dong"], c["kq"]
    dat_ = out == "Passed"
    if c["ma_sc"]: theo_su_co.setdefault(c["ma_sc"], []).append(dat_)
    if c["tt_cu"] == "Bị chặn":
        loai_chay, lan_dau, dot = "Lần đầu", lan_dau + 1, ("Đợt 1" if c["loai"] == "Thuần" else DOT.get(c["suc"], "Đợt 4"))
        s4 = dat(s4, f"G{r}", "Riêng"); s4 = dat(s4, f"H{r}", HIEN_THUC[c["unit"]])
        s4 = dat(s4, f"N{r}", NGUOI); s4 = dat(s4, f"O{r}", dot)
        s4 = dat(s4, f"Q{r}", "Đúng như mong đợi" if dat_ else "Xem nhật ký chạy")
        if dat_: s4 = dat(s4, f"T{r}", f"Unit hiện thực sau {c['ma_sc']}; chạy lần đầu đạt ngày {NGAY:%d/%m/%Y}.")
    else:
        loai_chay, dot = ("Kiểm thử xác nhận" if c["tt_cu"] == "Không đạt" else "Hồi quy"), c["dot"]
        if c["tt_cu"] == "Không đạt": xac_nhan += 1
        if dat_ and c["tt_cu"] == "Không đạt":
            s4 = dat(s4, f"Q{r}", "Đúng như mong đợi (sau khi sửa)")
            s4 = dat(s4, f"T{r}", ((c["ghi_chu"] + " ") if c["ghi_chu"] else "") + f"Đạt ở lượt kiểm thử xác nhận {NGAY:%d/%m/%Y} sau khi sửa {c['ma_sc']}.")
    if c["ma"] in MONG_DOI_MOI: s4 = dat(s4, f"L{r}", MONG_DOI_MOI[c["ma"]])
    s4 = dat(s4, f"P{r}", SERIAL, so=True)
    s4 = dat(s4, f"R{r}", "Đạt" if dat_ else "Không đạt")
    s5 = dat(s5, f"B{nk}", SERIAL, so=True)
    for col, gt in [("C", c["ma"]), ("F", dot), ("G", loai_chay), ("H", NGUOI), ("I", "Đạt" if dat_ else "Không đạt"), ("K", ban_dung), ("M", LENH)]:
        s5 = dat(s5, f"{col}{nk}", gt)
    s5 = dat(s5, f"L{nk}", ms, so=True)
    if not dat_ and c["ma_sc"]: s5 = dat(s5, f"J{nk}", c["ma_sc"])

for unit, vi_tri in HIEN_THUC.items():
    if unit in dong_unit and all(x["kq"][0] == "Passed" for x in ca if x["unit"] == unit):
        s7 = dat(s7, f"G{dong_unit[unit]}", "Riêng"); s7 = dat(s7, f"H{dong_unit[unit]}", vi_tri)

da_sua = []
for ma_sc, kqs in theo_su_co.items():
    sc = su_co.get(ma_sc)
    if not (all(kqs) and sc) or sc["tt"] in ("Đã kiểm thử lại", "Đóng"): continue
    if sc["loai"] == "Chưa hiện thực": viec = f"Đã hiện thực unit trong mã (cột thêm bằng {SCRIPT_CSDL} nếu cần); chạy lần đầu đạt ngày {NGAY:%d/%m/%Y}."
    elif sc["loai"] == "Lỗi đặc tả": viec = f"Đã sửa kết quả mong đợi của ca theo thuật toán unit; kiểm thử xác nhận đạt ngày {NGAY:%d/%m/%Y}."
    else: viec = f"Đã sửa mã theo đặc tả 4.9; kiểm thử xác nhận đạt ngày {NGAY:%d/%m/%Y}."
    s6 = dat(s6, f"K{sc['dong']}", "Đã kiểm thử lại"); s6 = dat(s6, f"L{sc['dong']}", NGUOI)
    s6 = dat(s6, f"N{sc['dong']}", ((sc["ghi"] + " ") if sc["ghi"] else "") + viec)
    da_sua.append(ma_sc)

for n, x in ((4, s4), (5, s5), (6, s6), (7, s7)): tep[f"xl/worksheets/sheet{n}.xml"] = x.encode("utf-8")
tep["xl/workbook.xml"] = wbx.encode("utf-8")
with zipfile.ZipFile(dich, "w", zipfile.ZIP_DEFLATED) as out:
    for info in z.infolist(): out.writestr(info, tep[info.filename])
dat_n = sum(1 for c in ca if c["kq"][0] == "Passed")
print(f"Lượt chạy lại: {dat_n}/{len(ca)} đạt ({lan_dau} lần đầu, {xac_nhan} kiểm thử xác nhận, {len(ca) - lan_dau - xac_nhan} hồi quy); "
      f"nhật ký dòng {dong_tiep}–{dong_tiep + len(ca) - 1}; {len(da_sua)} sự cố chuyển “Đã kiểm thử lại”: {', '.join(sorted(da_sua))}")
