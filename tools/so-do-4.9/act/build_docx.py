"""Dựng lại mục 4.9 theo trình tự: sequence diagram -> xác định unit -> thiết kế unit -> activity diagram của unit.

python build_docx.py <docx 4.9 cũ> <docx mới> <thư mục PNG activity>
- bỏ 4.9.x.2 Lưu đồ logic và 4.9.x.4 Hàm điều phối;
- 4.9.x.3 -> 4.9.x.2 Xác định unit (bảng unit kèm số thông điệp trên sequence diagram);
- 4.9.x.5 -> 4.9.x.3 Thiết kế unit (mục Thuật toán sinh từ algo.py);
- thêm 4.9.x.4 Activity diagram của unit (hình sinh từ cùng algo.py);
- đánh số lại hình, bảng của 4.9 và các chỗ dẫn tới chúng.
"""
import copy, json, os, re, sys
import docx
from docx.shared import Cm, Emu
from docx.text.paragraph import Paragraph
from docx.table import Table
from activity import to_text
from algo import ALGO, DATA, FIX

SRC, DST, PNG = sys.argv[1:4]
HERE = os.path.dirname(os.path.abspath(__file__))
W = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'
MAN = json.load(open(os.path.join(HERE, '..', 'manifest.json'), encoding='utf-8'))
SIZES = json.load(open(os.path.join(HERE, 'sizes.json')))

d = docx.Document(SRC)
body = d.element.body


def ptext(el):
    return ''.join(t.text or '' for t in el.iter(W + 't'))


def is_p(el):
    return el.tag == W + 'p'


def style(el):
    s = el.find(f'{W}pPr/{W}pStyle')
    return s.get(W + 'val') if s is not None else ''


def set_text(p_el, text):
    runs = p_el.findall(W + 'r')
    for r in runs[1:]:
        p_el.remove(r)
    r = runs[0]
    ts = r.findall(W + 't')
    for t in ts[1:]:
        r.remove(t)
    ts[0].text = text
    ts[0].set('{http://www.w3.org/XML/1998/namespace}space', 'preserve')


def section_ranges():
    """[(uc, sec_no, heading3_el, {sub_title: [elements incl. heading4]})]"""
    out, cur, sub = [], None, None
    for el in list(body.iterchildren()):
        if is_p(el) and style(el) == 'Heading3':
            m = re.match(r'4\.9\.(\d+)\. (UC\d\d)', ptext(el))
            cur = None
            if m:
                cur = (m.group(2), int(m.group(1)), el, {})
                out.append(cur)
            sub = None
            continue
        if cur is None:
            continue
        if is_p(el) and style(el) == 'Heading4':
            sub = re.sub(r'^4\.9\.\d+\.\d+\. ', '', ptext(el))
            cur[3][sub] = [el]
        elif sub:
            cur[3][sub].append(el)
    return out


# ---------------------------------------------------------------- mẫu đoạn văn để sao chép
ref = {}
for el in body.iterchildren():
    if not is_p(el):
        continue
    t = ptext(el)
    if style(el) == 'Heading4' and 'h4' not in ref:
        ref['h4'] = el
    elif t.startswith('Hình 4.') and 'cap' not in ref:
        ref['cap'] = el
    elif t.startswith('Tra cứu là chức năng') and 'body' not in ref:
        ref['body'] = el
    elif el.find(f'.//{W}drawing') is not None and 'img' not in ref:
        ref['img'] = el


def new_p(kind, text=None):
    p = copy.deepcopy(ref[kind])
    if text is not None:
        set_text(p, text)
    return p


# ---------------------------------------------------------------- dữ liệu từ sequence diagram
SEQ = {}          # uc -> [(old fig num, calls)]
for m in MAN:
    if m['kind'] == 'seq':
        SEQ.setdefault(m['uc'], []).append(m)

secs = section_ranges()
first_uc = {}     # unit -> uc lần đầu đặc tả
for uc, no, h3, subs in secs:
    for el in subs.get('Đặc tả unit', []):
        t = ptext(el)
        if is_p(el) and t.startswith('Bảng') and 'Đặc tả unit ' in t:
            first_uc.setdefault(t.split('Đặc tả unit ')[1].strip(), (uc, no))

act_fig = {}      # unit -> token hình activity
tok = 0
for uc, no, h3, subs in secs:
    seqs = SEQ[uc]
    figs = [m['num'] for m in seqs]
    disp = []
    for m in seqs:
        for c in m['calls']:
            if c[0] not in disp:
                disp.append(c[0])
    service = None
    # ---------------------------------------------------- bỏ lưu đồ logic và hàm điều phối
    for key in ('Lưu đồ logic', 'Hàm điều phối'):
        for el in subs.pop(key, []):
            body.remove(el)
    # ---------------------------------------------------- 4.9.x.2 Xác định unit
    els = subs['Cây gọi hàm và các unit']
    set_text(els[0], f'4.9.{no}.2. Xác định unit')
    paras = [e for e in els[1:] if is_p(e)]
    tbl_el = [e for e in els if e.tag == W + 'tbl'][0]
    cap = [p for p in paras if ptext(p).startswith('Bảng')][0]
    old_intro = ptext(paras[0])
    mserv = re.search(r'là một hàm của (\w+Service)', old_intro)
    service = mserv.group(1) if mserv else 'Service'
    mctl = re.search(r'sang (\w+Controller)', old_intro)
    ctl = mctl.group(1) if mctl else 'Controller'
    for p in paras:
        if p is not cap:
            body.remove(p)
    tb = Table(tbl_el, d)
    rows = [[c.text for c in r.cells] for r in tb.rows[1:]]
    n_new = sum(1 for r in rows if r[2].startswith('tại'))
    hinh = ', '.join(f'Hình 4.{f}' for f in figs)
    intro = [
        f'Unit được xác định trực tiếp trên sequence diagram của {uc} ({hinh}). Mỗi lời gọi từ View sang {ctl} là một action; '
        f'mỗi lời gọi từ Controller sang Model là một hàm của {service} ({len(disp)} hàm: {", ".join(disp)}). '
        'Các hàm này chỉ gọi tiếp các hàm khác theo trình tự vẽ trên sơ đồ nên là hàm điều phối, không đặc tả riêng; '
        'trình tự gọi, điều kiện rẽ nhánh và điểm dừng khi có lỗi của chúng đọc thẳng trên sequence diagram.',
        'Mỗi thông điệp tự gọi trên đường sống Model (hàm kiểm tra của Service hoặc hàm của lớp thực thể, ghi dạng Lớp.hàm(tham số)) '
        'là một hàm không gọi tới hàm nào khác của hệ thống, ngay sau nó chỉ còn câu lệnh gửi tới Database. Mỗi hàm như vậy là một unit. '
        'Một hàm xuất hiện ở nhiều thông điệp chỉ tính một unit; unit đã thiết kế ở SUC trước thì dẫn lại bảng thiết kế.',
        f'Kết quả {uc} có {len(rows)} unit (Bảng {ptext(cap).split(".")[0].split(" ")[1]}.{ptext(cap).split(".")[1]}), '
        f'trong đó {n_new} unit lần đầu xuất hiện được thiết kế ở 4.9.{no}.3 và vẽ activity diagram ở 4.9.{no}.4. '
        'Cột “Thông điệp” ghi số hình và số thông điệp trên sequence diagram nơi unit được gọi.']
    anchor = els[0]
    for t in intro:
        p = new_p('body', t)
        anchor.addnext(p)
        anchor = p
    # bảng 4 cột: Unit | Thông điệp | Hàm điều phối gọi | Thiết kế
    msgs = {}
    for m in seqs:
        for disp_name, cls, fn, num in m['calls']:
            k = f'{cls}.{fn}'
            lst = msgs.setdefault(k, {})
            lst.setdefault(m['num'], [])
            if num not in lst[m['num']]:
                lst[m['num']].append(num)
    tbl = tbl_el
    grid = tbl.find(W + 'tblGrid')
    cols = grid.findall(W + 'gridCol')
    total = sum(int(c.get(W + 'w')) for c in cols)
    widths = [int(total * f) for f in (0.38, 0.22, 0.24, 0.16)]
    newcol = copy.deepcopy(cols[1])
    cols[1].addnext(newcol)
    for c, w in zip(grid.findall(W + 'gridCol'), widths):
        c.set(W + 'w', str(w))
    for tr in tbl.findall(W + 'tr'):
        tcs = tr.findall(W + 'tc')
        tcs[0].addnext(copy.deepcopy(tcs[1]))
        for tc, w in zip(tr.findall(W + 'tc'), widths):
            tw_ = tc.find(f'{W}tcPr/{W}tcW')
            if tw_ is not None:
                tw_.set(W + 'w', str(w)); tw_.set(W + 'type', 'dxa')
    tb = Table(tbl_el, d)
    hdr = tb.rows[0].cells
    for c, t in zip(hdr, ('Unit', 'Thông điệp trên sequence diagram', 'Hàm điều phối gọi', 'Thiết kế')):
        set_text(c.paragraphs[0]._p, t)
    for r, old in zip(tb.rows[1:], rows):
        unit = old[0]
        ms = msgs.get(unit)
        mtxt = '; '.join(f'Hình 4.{f}: {", ".join(v)}' for f, v in ms.items()) if ms else '— (tác vụ nền, không có thông điệp)'
        des = f'4.9.{no}.3, Hình 4.A{unit}' if old[2].startswith('tại') else old[2]
        for c, t in zip(r.cells, (unit, mtxt, old[1], des)):
            set_text(c.paragraphs[0]._p, t)
    # ---------------------------------------------------- 4.9.x.3 Thiết kế unit
    els = subs['Đặc tả unit']
    set_text(els[0], f'4.9.{no}.3. Thiết kế unit')
    units_here = []
    last = els[-1]
    for el in els[1:]:
        t = ptext(el)
        if is_p(el) and t.startswith('Bảng') and 'Đặc tả unit ' in t:
            units_here.append(t.split('Đặc tả unit ')[1].strip())
            set_text(el, t.replace('Đặc tả unit', 'Thiết kế unit'))
    for el in els[1:]:
        if is_p(el) and re.match(r'\d+ unit lần đầu', ptext(el)):
            set_text(el, f'{len(units_here)} unit lần đầu xuất hiện ở {uc} được thiết kế theo mẫu ở Bảng 4.152 (@RANGE{no}@). '
                         'Mục Thuật toán viết bằng giả mã, mỗi bước là một hành động hoặc một nút quyết định của activity diagram '
                         f'cùng tên ở 4.9.{no}.4; điều kiện của nút quyết định ghi sau chữ “Nếu”.')
    tables = [Table(e, d) for e in els if e.tag == W + 'tbl']
    for unit, tbx in zip(units_here, tables):
        for row in tbx.rows:
            key = row.cells[0].text.strip()
            cell = row.cells[1]
            if key == 'Thuật toán':
                lines = to_text(ALGO[unit])
                ps = cell.paragraphs
                tmpl = ps[0]._p
                for p in ps:
                    p._p.getparent().remove(p._p)
                for ln in lines:
                    lvl = (len(ln) - len(ln.lstrip(' '))) // 3
                    p = copy.deepcopy(tmpl)
                    set_text(p, ln.strip())
                    ppr = p.find(W + 'pPr')
                    if lvl:
                        ind = ppr.makeelement(W + 'ind', {W + 'left': str(340 * lvl)})
                        ppr.append(ind)
                    cell._tc.append(p)
            elif key == 'Dữ liệu' and unit in DATA:
                set_text(cell.paragraphs[0]._p, DATA[unit])
            elif key in FIX.get(unit, {}):
                ps = cell.paragraphs
                tmpl = ps[0]._p
                for p in ps:
                    p._p.getparent().remove(p._p)
                for ln in FIX[unit][key].split(chr(10)):
                    p = copy.deepcopy(tmpl)
                    set_text(p, ln)
                    cell._tc.append(p)
    # ---------------------------------------------------- 4.9.x.4 Activity diagram của unit
    anchor = last
    h = new_p('h4', f'4.9.{no}.4. Activity diagram của unit')
    anchor.addnext(h); anchor = h
    p = new_p('body', f'Mỗi unit thiết kế ở 4.9.{no}.3 được vẽ một activity diagram theo UML 2.5.1 (@FIGRANGE{no}@). '
                      'Khung act ghi chữ ký của unit; luồng đi từ nút bắt đầu qua các hành động đúng thứ tự giả mã, '
                      'nút quyết định để trống và điều kiện ghi trong ngoặc vuông trên mỗi nhánh, các nhánh nhập lại ở nút hợp '
                      'trước khi tới nút kết thúc duy nhất.')
    anchor.addnext(p); anchor = p
    for unit in units_here:
        path = os.path.join(PNG, f'Activity - {unit}.png')
        wpx, hpx = SIZES[unit]
        wcm, hcm = wpx / 3 * 0.0265, hpx / 3 * 0.0265
        k = min(1, 15.5 / wcm, 21.5 / hcm)
        ip = new_p('img')
        for r in ip.findall(W + 'r'):
            ip.remove(r)
        para = Paragraph(ip, d._body)
        para.add_run().add_picture(path, width=Cm(wcm * k))
        anchor.addnext(ip); anchor = ip
        c = new_p('cap', f'Hình 4.A{unit}. Activity diagram {unit}')
        anchor.addnext(c); anchor = c

# ---------------------------------------------------------------- 4.9 và 4.9.1
INTRO = {
    'Thiết kế chi tiết xử lý mô tả': 'Thiết kế chi tiết xử lý mô tả cách hệ thống thực hiện từng SUC ở mức hàm. Từ communication diagram của phân tích động, các lớp đã thiết kế ở 4.7 và lược đồ cơ sở dữ liệu ở 4.8, mỗi SUC được vẽ thành sequence diagram để thấy các đối tượng gọi nhau theo trình tự nào. Trên sequence diagram xác định các unit của SUC; mỗi unit được thiết kế đến mức lập trình và kiểm thử đơn vị được, rồi vẽ activity diagram để thấy các bước xử lý và điều kiện rẽ nhánh bên trong unit.',
    'Cách làm dựa theo': 'Cách làm dựa theo quá trình thiết kế chi tiết của ISO/IEC/IEEE 12207, trong đó mỗi thành phần phần mềm được chia nhỏ thành các unit có giao diện rõ ràng và truy vết được về yêu cầu. Nội dung thiết kế unit theo phần thiết kế chi tiết của MIL-STD-498 (Software Design Description). Ký pháp sequence diagram và activity diagram theo UML 2.5.1.',
    'Unit là hàm nhỏ nhất': 'Unit là hàm nhỏ nhất do nhóm thiết kế, tức là hàm không gọi tới hàm nào khác của hệ thống mà chỉ dùng thư viện có sẵn của nền tảng đã chọn ở 4.3. Đây cũng là đơn vị được kiểm thử đơn vị. Hàm của Controller và Service gọi tới nhiều unit theo một trình tự nhất định nên được gọi là hàm điều phối; trình tự đó chính là sequence diagram nên hàm điều phối không đặc tả riêng. Các hàm có sẵn của nền tảng (lưu thay đổi, trả trang, chuyển trang) không phải unit và không được thiết kế.',
    'Mỗi SUC được thiết kế qua': 'Mỗi SUC được thiết kế qua bốn bước.',
    'Bước 2. Vẽ lưu đồ logic': 'Bước 2. Xác định unit từ sequence diagram. Mỗi thông điệp tự gọi trên đường sống Model là một hàm do Model thực hiện: hàm kiểm tra của Service hoặc hàm của lớp thực thể. Hàm này không gọi tới hàm nào khác của hệ thống (ngay sau nó chỉ còn câu lệnh gửi tới Database) nên là unit. Lời gọi từ Controller sang Model là hàm điều phối. Thông điệp lặp lại ở nhiều chỗ chỉ tính một unit. Phép tính hay phép kiểm tra mà đặc tả SUC đòi hỏi nhưng sơ đồ chưa có thông điệp riêng thì được bổ sung thành một unit. Riêng thông điệp kiemTraPhienBan không tách thành unit: phiên bản được so ngay trong điều kiện của câu lệnh ghi đi sau nó, vì đọc ra so rồi mới ghi thì vẫn còn khe hở cho người khác chen vào (4.6.3, M1). Kết quả ghi vào bảng các unit của SUC, kèm số hình và số thông điệp nơi unit được gọi.',
    'Bước 3. Lập cây gọi hàm': 'Bước 3. Thiết kế unit theo mẫu ở Bảng 4.152: chữ ký, chức năng, đầu vào, đầu ra, tiền và hậu điều kiện, dữ liệu đọc ghi, thuật toán, ngoại lệ, truy vết và ca kiểm thử. Thuật toán viết bằng giả mã, mỗi bước một dòng; mệnh đề “Nếu …:” là một điều kiện rẽ nhánh. Một unit được nhiều SUC dùng chung chỉ thiết kế một lần, ở SUC đầu tiên gọi tới nó; các SUC sau dẫn lại số bảng.',
    'Bước 4. Thiết kế hàm điều phối': 'Bước 4. Vẽ activity diagram cho từng unit vừa thiết kế, mỗi unit một hình. Mỗi bước của thuật toán là một hành động hoặc một nút quyết định, theo đúng thứ tự giả mã, nên đọc hình và đọc bảng thiết kế cho cùng một luồng xử lý; mỗi đường đi từ nút bắt đầu tới nút kết thúc là một nhánh mà ca kiểm thử đơn vị phải phủ.',
    'Bước 5. Đặc tả unit': None,
    'Ký hiệu lưu đồ theo ISO 5807': 'Ký hiệu activity diagram theo UML 2.5.1: khung act ghi chữ ký của unit; chấm tròn đặc là nút bắt đầu, chấm tròn có viền là nút kết thúc, mỗi hình đúng một nút bắt đầu và một nút kết thúc; hình chữ nhật bo góc là hành động; hình thoi để trống là nút quyết định khi có hai cạnh đi ra, mỗi cạnh mang một điều kiện trong ngoặc vuông (nhánh đúng đi thẳng xuống, nhánh còn lại rẽ sang phải), và là nút hợp khi có nhiều cạnh đi vào; vòng lặp vẽ bằng một nút hợp và một nút quyết định, thân vòng lặp quay về nút hợp. Mã lỗi ghi theo luồng ngoại lệ của đặc tả SUC (UC17-E1…) hoặc mã thông báo chung C03 – C07 (Bảng ở 4.9.22). Tên hàm giữ như 4.7.',
}
for el in list(body.iterchildren()):
    if not is_p(el):
        continue
    t = ptext(el)
    for k, v in INTRO.items():
        if t.startswith(k):
            if v is None:
                body.remove(el)
            else:
                set_text(el, v)
            break
    if t.startswith('Bước 1. Vẽ sequence diagram'):
        set_text(el, t.replace(' Nhờ vậy mỗi hàm trên sequence diagram tương ứng đúng một khối trên lưu đồ logic, cùng số và cùng nhãn.',
                               ' Nhờ vậy mỗi unit trên sequence diagram nhận ra ngay bằng thông điệp tự gọi trên Model.'))
    if t.startswith('Mục 4.9.1 trình bày'):
        set_text(el, 'Mục 4.9.1 trình bày khái niệm, quy trình và quy ước thiết kế. Các mục 4.9.2 đến 4.9.21 lần lượt thiết kế 20 SUC, mỗi SUC gồm sequence diagram, xác định unit, thiết kế unit và activity diagram của unit. Mục 4.9.22 tổng hợp quy tắc nghiệp vụ, mã lỗi và unit thực hiện chúng.')
    if 'Mẫu đặc tả unit' in t:
        set_text(el, t.replace('Mẫu đặc tả unit', 'Mẫu thiết kế unit'))

# ---------------------------------------------------------------- đánh số lại hình và bảng
fig_map, tab_map = {}, {}
nf, nt = 39, None
for el in body.iterchildren():
    if not is_p(el):
        continue
    t = ptext(el)
    m = re.match(r'Hình 4\.(A[\w.]+|\d+)\. ', t)
    if m:
        fig_map[m.group(1)] = nf; nf += 1
        continue
    m = re.match(r'Bảng 4\.(\d+)\. ', t)
    if m and int(m.group(1)) >= 152:
        if nt is None:
            nt = int(m.group(1))
        tab_map[m.group(1)] = nt; nt += 1


def remap(s):
    s = re.sub(r'Hình 4\.(A[A-Za-z]+\.[A-Za-z]+|\d+)',
               lambda m: f'Hình 4.{fig_map[m.group(1)]}' if m.group(1) in fig_map and (m.group(1).startswith('A') or int(m.group(1)) >= 39) else m.group(0), s)
    s = re.sub(r'Bảng 4\.(\d+)', lambda m: f'Bảng 4.{tab_map[m.group(1)]}' if m.group(1) in tab_map else m.group(0), s)
    return s


# khoảng số bảng thiết kế / hình activity từng UC
rng_tab, rng_fig = {}, {}
for uc, no, h3, subs in secs:
    pass

PAT = r'(Hình|Bảng) 4\.(A[A-Za-z]+\.[A-Za-z]+|\d+)'
for p_el in body.iter(W + 'p'):
    full = ptext(p_el)
    nfull = len(re.findall(PAT, full))
    if not nfull:
        continue
    ts = [t for t in p_el.iter(W + 't') if t.text]
    if nfull == sum(len(re.findall(PAT, t.text)) for t in ts):
        for t in ts:
            t.text = remap(t.text)
    else:                                            # tham chiếu bị tách qua nhiều run
        set_text(p_el, remap(full))

# điền khoảng: bảng thiết kế unit và hình activity của mỗi UC
cur = None
tabs, figs = {}, {}
for el in body.iterchildren():
    if not is_p(el):
        continue
    t = ptext(el)
    m = re.match(r'4\.9\.(\d+)\. UC', t)
    if m:
        cur = m.group(1)
    m = re.match(r'Bảng (4\.\d+)\. Thiết kế unit', t)
    if m and cur:
        tabs.setdefault(cur, []).append(m.group(1))
    m = re.match(r'Hình (4\.\d+)\. Activity diagram', t)
    if m and cur:
        figs.setdefault(cur, []).append(m.group(1))


def rng(kind, lst):
    return f'{kind} {lst[0]}' if len(lst) == 1 else f'{kind} {lst[0]} – {lst[-1]}'


for el in body.iterchildren():
    if not is_p(el):
        continue
    t = ptext(el)
    if '@RANGE' in t or '@FIGRANGE' in t:
        t = re.sub(r'@RANGE(\d+)@', lambda m: rng('Bảng', tabs[m.group(1)]), t)
        t = re.sub(r'@FIGRANGE(\d+)@', lambda m: rng('Hình', figs[m.group(1)]), t)
        set_text(el, t)

d.save(DST)
print('hình', nf - 39, 'bảng', nt - 152 if nt else 0)
