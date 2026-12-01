"""Ghi kết quả một lượt chạy xUnit vào sổ "Theo dõi kiểm thử đơn vị.xlsx".

Sửa thẳng XML trong tệp .xlsx (không qua openpyxl) để giữ nguyên định dạng, danh sách chọn, công thức và biểu đồ.
Ghi: trang "Ca kiểm thử" (cột N–T), "Nhật ký chạy" (mỗi ca một dòng), "Sự cố" (sự cố mới từ su_co.py; xác nhận sự cố đã có).

Dùng: python ghi_ket_qua.py <xlsx gốc chưa ghi kết quả> <tệp .trx> <xlsx đích> [ngày dd/mm/yyyy]
"""
import sys, re, zipfile, datetime, warnings, importlib.util, pathlib
from xml.sax.saxutils import escape
import openpyxl

warnings.filterwarnings("ignore")
goc, trx, dich = sys.argv[1:4]
NGAY = datetime.datetime.strptime(sys.argv[4], "%d/%m/%Y").date() if len(sys.argv) > 4 else datetime.date.today()
SERIAL = (NGAY - datetime.date(1899, 12, 30)).days
NGUOI = "Claude (xUnit tự động)"
COMMIT = "650dd49 + thay đổi chưa commit"
LENH = "dotnet test tests/HoTroDuLich.UnitTests"
DOT = {**{u: "Đợt 1" for u in ("UC01", "UC02", "UC03")}, **{u: "Đợt 2" for u in ("UC17", "UC18", "UC20")},
       **{u: "Đợt 3" for u in ("UC04", "UC05", "UC06", "UC11", "UC16")}}

spec = importlib.util.spec_from_file_location("su_co", pathlib.Path(__file__).with_name("su_co.py"))
sc = importlib.util.module_from_spec(spec); spec.loader.exec_module(sc)

# ---- kết quả xUnit: (SUC, Lớp.PhươngThức) → (kết quả, ms)
s = open(trx, encoding="utf-8").read()
kq = {}
for m in re.finditer(r'<UnitTestResult [^>]*?testName="([^"]+)"[^>]*?duration="([^"]+)"[^>]*?outcome="(\w+)"', s):
    ten, dur, out = m.groups()
    phan = ten.split(".")
    h, mi, se = dur.split(":")
    kq[(phan[-3], phan[-2] + "." + phan[-1])] = (out, round((int(h) * 3600 + int(mi) * 60 + float(se)) * 1000))

# ---- các ca trong sổ
wb = openpyxl.load_workbook(goc, read_only=True)
ca = []
for i, r in enumerate(wb["Ca kiểm thử"].iter_rows(min_row=2, values_only=True), start=2):
    if not r[0]: continue
    if r[17] == "Bị chặn": continue
    k = (r[1], r[20])
    assert k in kq, f"Thiếu kết quả xUnit cho {r[0]} ({r[20]})"
    ca.append((i, r[0], r[1], r[4], kq[k]))
assert len(ca) == len(kq), (len(ca), len(kq))

# ---- sự cố: mã ca → (mã sự cố, kết quả thực tế)
moi, theo_ca = [], {}
for n, (loai, muc, ds, mo_ta, mong, thuc) in enumerate(sc.SU_CO):
    ma = f"SC-{27 + n:03d}"
    moi.append((28 + n, ma, loai, muc, ds, mo_ta, mong, thuc))
    for c in ds: theo_ca[c] = (ma, thuc)
for c, (ma, thuc) in sc.CO_SAN.items(): theo_ca[c] = (ma, thuc)
for (_, ma_ca, _, _, (out, _)) in ca:
    assert (out == "Passed") == (ma_ca not in theo_ca), f"Ca {ma_ca}: kết quả {out} không khớp sổ sự cố"

def dat(xml, ref, gt, so=False):
    m = re.search(r'<c r="%s"( s="\d+")?( t="\w+")?(/>|>.*?</c>)' % ref, xml)
    assert m, ref
    st = m.group(1) or ""
    moi_c = f'<c r="{ref}"{st}><v>{gt}</v></c>' if so else f'<c r="{ref}"{st} t="inlineStr"><is><t xml:space="preserve">{escape(str(gt))}</t></is></c>'
    return xml[:m.start()] + moi_c + xml[m.end():]

z = zipfile.ZipFile(goc)
tep = {n: z.read(n) for n in z.namelist()}
s4, s5, s6 = (tep[f"xl/worksheets/sheet{n}.xml"].decode("utf-8") for n in (4, 5, 6))

for nk, (r, ma_ca, suc, loai_unit, (out, ms)) in enumerate(ca, start=2):
    dat_ = out == "Passed"
    dot = "Đợt 1" if loai_unit == "Thuần" else DOT.get(suc, "Đợt 4")
    for col, gt in [("N", NGUOI), ("O", dot), ("Q", "Đúng như mong đợi" if dat_ else theo_ca[ma_ca][1]), ("R", "Đạt" if dat_ else "Không đạt")]:
        s4 = dat(s4, f"{col}{r}", gt)
    s4 = dat(s4, f"P{r}", SERIAL, so=True)
    if not dat_: s4 = dat(s4, f"S{r}", theo_ca[ma_ca][0])
    if ma_ca in sc.GHI_CHU: s4 = dat(s4, f"T{r}", sc.GHI_CHU[ma_ca])
    s5 = dat(s5, f"B{nk}", SERIAL, so=True)
    for col, gt in [("C", ma_ca), ("F", dot), ("G", "Lần đầu"), ("H", NGUOI), ("I", "Đạt" if dat_ else "Không đạt"), ("K", COMMIT), ("M", LENH)]:
        s5 = dat(s5, f"{col}{nk}", gt)
    s5 = dat(s5, f"L{nk}", ms, so=True)
    if not dat_: s5 = dat(s5, f"J{nk}", theo_ca[ma_ca][0])

for (r6, ma, loai, muc, ds, mo_ta, mong, thuc) in moi:
    for col, gt in [("B", NGAY.strftime("%d/%m/%Y")), ("C", NGUOI), ("D", ds[0]), ("F", loai), ("G", muc), ("H", mo_ta), ("I", mong), ("J", thuc), ("K", "Mới")]:
        s6 = dat(s6, f"{col}{r6}", gt)
    if len(ds) > 1: s6 = dat(s6, f"N{r6}", "Cùng nguyên nhân với các ca: " + ", ".join(ds[1:]))
for ma_ca, (ma, thuc) in sc.CO_SAN.items():
    r6 = int(ma[3:]) + 1  # mã sự cố = "SC-" & (ROW() - 1)
    s6 = dat(s6, f"J{r6}", thuc)
    s6 = dat(s6, f"K{r6}", "Đã xác nhận")
    s6 = dat(s6, f"N{r6}", f"Xác nhận khi chạy {ma_ca} ngày {NGAY:%d/%m/%Y}")

tep["xl/worksheets/sheet4.xml"], tep["xl/worksheets/sheet5.xml"], tep["xl/worksheets/sheet6.xml"] = (x.encode("utf-8") for x in (s4, s5, s6))
wbx = tep["xl/workbook.xml"].decode("utf-8")
wbx = re.sub(r'<calcPr ([^/]*?)/>', lambda m: m.group(0) if "fullCalcOnLoad" in m.group(0) else f'<calcPr {m.group(1)} fullCalcOnLoad="1"/>', wbx)
tep["xl/workbook.xml"] = wbx.encode("utf-8")
with zipfile.ZipFile(dich, "w", zipfile.ZIP_DEFLATED) as out:
    for info in z.infolist(): out.writestr(info, tep[info.filename])

dat_n = sum(1 for c in ca if c[4][0] == "Passed")
print(f"{len(ca)} ca: {dat_n} đạt, {len(ca) - dat_n} không đạt; {len(moi)} sự cố mới (SC-027 – SC-{26 + len(moi):03d}), {len(sc.CO_SAN)} sự cố có sẵn được xác nhận → {dich}")
