# -*- coding: utf-8 -*-
"""Tách sơ đồ mục 4.7 (Hình 4.32–4.37) và 4.8 (Hình 4.38) từ 'Chương 4 - Sơ đồ (draw.io).drawio'
thành hai file draw.io riêng, giữ đúng bố cục hình trong Word.

- Hình 4.37, 4.38 trong file chung được dò ở tỉ lệ rất nhỏ (chữ 5–7px) và ô lớp ở 4.37 bị gán nhầm nhãn
  (bản số "0..*" hiện giữa ô, «entity» chồng lên tên lớp). Ở đây phóng to toàn bộ ×K và bỏ nhãn thừa của ô.
- Bỏ dòng tiêu đề "Hình 4.xx. …" chèn trên trang vì hình trong Word không có (chú thích nằm dưới hình).
- Sửa sau kiểm tra (kiem_tra_47_48.py):
  * Hình 4.38: ký hiệu chân quạ đặt lại theo khóa ngoại (Bảng 4.147, 4.148); đường gắn vào bảng.
  * Hình 4.37: tách hai liên kết KhachDuLich – ThanhVienChuyenDi ("tham gia", "mời") thành hai đường.
  * Hình 4.32–4.34: nhãn sự kiện ghi đúng tên phương thức Service (Bảng 4.82)."""
import re, sys, copy, collections
import xml.etree.ElementTree as ET
import docx

DOCS = sys.argv[1] if len(sys.argv) > 1 else r'D:\KLTN\docs'
SRC = DOCS + r'\Chương 4 - Sơ đồ (draw.io).drawio'
OUT_47 = DOCS + r'\Chương 4 - Mục 4.7 - Sơ đồ thiết kế lớp (draw.io).drawio'
OUT_48 = DOCS + r'\Chương 4 - Mục 4.8 - Sơ đồ cơ sở dữ liệu (draw.io).drawio'
DB = DOCS + r'\Chương 4 - Mục 4.8 - Thiết kế cơ sở dữ liệu.docx'
K = 2.3

# nhãn sự kiện theo tên phương thức Service (Bảng 4.82)
LABELS = {
    'Hình 4.32': {
        'ghiNhanSuDung [từ ngày sử dụng]<br>(UC18 bước 6)': 'ghiNhanSuDung(“Đã dùng”) [từ ngày sử dụng]<br>(UC18 bước 6)',
        'ghiNhanKhongDen (UC18 A6)': 'ghiNhanSuDung(“Không đến”) (UC18 A6)'},
    'Hình 4.33': {
        'xác minh (UC20 bước 7) hoặc<br>cơ sở đầu tiên được duyệt<br>(UC16 A2)':
            'xuLyHoSo(“Xác minh”) (UC20 bước 7)<br>hoặc cơ sở đầu tiên được duyệt<br>(UC16 A2)',
        'từ chối hồ sơ (UC20 A2)': 'xuLyHoSo(“Từ chối”, lyDo) (UC20 A2)',
        'nộp hồ sơ mới': 'nopHoSo (hồ sơ mới)',
        'đình chỉ(lyDo) (UC20 bước 11)': 'raQuyetDinh(“Tạm đình chỉ”, lyDo)<br>(UC20 bước 11)',
        'khôi phục<br>(UC20 bước 14)': 'xemXet(“Khôi phục”)<br>(UC20 bước 14)',
        'thu hồi(lyDo)<br>(UC20 bước 11)': 'raQuyetDinh(“Bị thu hồi”, lyDo)<br>(UC20 bước 11)',
        'thu hồi(lyDo)': 'raQuyetDinh(“Bị thu hồi”, lyDo)',
        'khôi phục sau giải trình<br>(UC20 bước 14)': 'xemXet(“Khôi phục”) sau giải trình<br>(UC20 bước 14)'},
    'Hình 4.34': {
        'nộpHồSơ [không có hồ sơ<br>đang chờ] (UC20 E2)': 'nopHoSo [không có hồ sơ<br>đang chờ] (UC20 E2)',
        'bổ sung giấy tờ<br>/ soLanBoSung + 1': 'nopHoSo (bổ sung giấy tờ)<br>/ soLanBoSung + 1'},
}


def set_style(style, key, fn):
    parts = style.split(';')
    for i, p in enumerate(parts):
        if p.startswith(key + '='):
            parts[i] = '%s=%s' % (key, fn(p.split('=', 1)[1]))
    return ';'.join(parts)


def fmt(v):
    return ('%.1f' % v).rstrip('0').rstrip('.')


def drop_title(root):
    for c in list(root):
        if c.get('vertex') == '1' and c.get('parent') == '1' and re.match(r'Hình 4\.\d+\. ', c.get('value') or ''):
            root.remove(c)
            return re.sub(r'<[^>]+>', '', c.get('value'))


def scale_page(d, erd):
    model = d.find('mxGraphModel')
    for k in ('pageWidth', 'pageHeight'):
        model.set(k, str(int(float(model.get(k)) * K)))
    root = model.find('root')
    t = drop_title(root)
    if t:
        d.set('name', t)
    kids = {}
    for c in root:
        kids.setdefault(c.get('parent'), []).append(c)
    for c in root:
        st = c.get('style') or ''
        st = set_style(st, 'fontSize', lambda v: fmt(float(v) * K))
        st = set_style(st, 'strokeWidth', lambda v: fmt(1.2 if float(v) <= 0.6 else float(v) * 2))
        if c.get('edge') == '1':
            sz = 16 if erd else 20
            st = set_style(st, 'endSize', lambda v: str(sz))
            st = set_style(st, 'startSize', lambda v: str(sz))
        c.set('style', st)
        g = c.find('mxGeometry')
        if g is not None:
            rel = g.get('relative') == '1'
            for k in ('x', 'y', 'width', 'height'):
                if g.get(k) is None or (rel and k == 'x'):
                    continue
                g.set(k, fmt(float(g.get(k)) * K))
            for p in g.iter('mxPoint'):
                for k in ('x', 'y'):
                    if p.get(k) is not None:
                        p.set(k, fmt(float(p.get(k)) * K))
    # ô lớp ở 4.37: ghép lại nhãn từ ô con + nhãn ô (bản dò gán lẫn khuôn mẫu, tên, bản số)
    if not erd:
        for c in list(root):
            st = c.get('style') or ''
            if not (c.get('vertex') == '1' and c.get('parent') == '1' and st.startswith('rounded=0')):
                continue
            ch = [k for k in kids.get(c.get('id'), []) if (k.get('style') or '').startswith('text')]
            if not ch:
                continue
            texts = [(k.get('value') or '', k.get('style')) for k in ch]
            own = c.get('value') or ''
            stereo = next((t for t, _ in texts if t.startswith('«')), own if own.startswith('«') else '')
            name, nst = next(((t, y) for t, y in texts if not t.startswith('«')), ('', ''))
            fs = re.search(r'fontStyle=(\d+)', nst)
            italic = fs and int(fs.group(1)) & 2
            nm = '<b>%s</b>' % name if not italic else '<b><i>%s</i></b>' % name
            c.set('value', '<span style="font-size:12px;color:#333333">%s</span><br>'
                           '<span style="font-size:16px">%s</span>' % (stereo, nm))
            c.set('style', set_style(st, 'fontSize', lambda v: '16') + 'verticalAlign=middle;fontColor=#111111;')
            for k in ch:
                root.remove(k)


def fix_labels(d, name):
    fix = LABELS.get(name, {})
    done = set()
    root = d.find('.//root')
    for c in list(root):
        v = c.get('value')
        if v in fix:
            c.set('value', fix[v])
            st = c.get('style') or ''
            if 'labelBackgroundColor' not in st:
                c.set('style', st.rstrip(';') + ';labelBackgroundColor=#ffffff;')
            if c.get('vertex') == '1':        # vẽ sau cùng để nền nhãn che đường kẻ
                root.remove(c)
                root.append(c)
            done.add(v)
    miss = set(fix) - done
    if miss:
        raise SystemExit('Không tìm thấy nhãn ở %s: %s' % (name, miss))
    # nhãn dài hơn bản cũ: dời sang phải đường kẻ đứng (Bị từ chối → Chờ xác minh)
    for c in root:
        if c.get('value') == 'nopHoSo (hồ sơ mới)':
            c.find('mxGeometry').set('x', '326')


def drop_arrows(st):
    return ';'.join(p for p in st.split(';') if p and p.split('=')[0] not in
                    ('startArrow', 'endArrow', 'startFill', 'endFill', 'startSize', 'endSize'))


def fix_437(d):
    """Hai liên kết KhachDuLich – ThanhVienChuyenDi ("tham gia", "mời") vẽ thành hai đường."""
    root = d.find('.//root')
    cs = list(root)
    name = {}
    for c in cs:
        m = re.search(r'font-size:16px">(?:<b>)?(?:<b><i>)?([A-Za-z]+)', c.get('value') or '')
        if m:
            name[c.get('id')] = m.group(1)
    e = next(c for c in cs if c.get('edge') == '1' and
             {name.get(c.get('source')), name.get(c.get('target'))} == {'KhachDuLich', 'ThanhVienChuyenDi'})
    labs = [c for c in cs if c.get('parent') == e.get('id')]
    if len(labs) != 4:
        raise SystemExit('Hình 4.37: không thấy bộ nhãn lặp trên đường KhachDuLich – ThanhVienChuyenDi')
    new = copy.deepcopy(e)
    new.set('id', e.get('id') + 'b')
    st = new.get('style')
    st = set_style(st, 'exitX', lambda v: '0.1700')
    st = set_style(st, 'entryX', lambda v: '1.0000')
    st = set_style(st, 'entryY', lambda v: '0.5000')
    new.set('style', st)
    g = new.find('mxGeometry')
    for p in list(g):
        g.remove(p)
    # chèn ngay sau đường cũ để nằm cùng lớp vẽ
    root.insert(list(root).index(e) + 1, new)
    for lab in labs[2:]:              # bộ nhãn lặp chuyển sang đường thứ hai
        lab.set('parent', new.get('id'))
    print('Hình 4.37: thêm đường thứ hai KhachDuLich – ThanhVienChuyenDi')


def fix_438(d):
    """Đặt lại ký hiệu chân quạ theo khóa ngoại và gắn đường vào bảng."""
    B = docx.Document(DB).tables
    fk = [[c.text.strip() for c in r.cells] for r in B[63].rows[1:]]
    uq = set()
    for r in B[62].rows[1:]:
        m = re.match(r'(\w+) \(([^)]+)\)', r.cells[1].text.strip())
        if m and r.cells[2].text.strip() in ('—', ''):
            uq.add((m.group(1), m.group(2).replace(' ', '')))
    pair = collections.defaultdict(list)
    for child, col, parent, mult, rel in fk:
        pair[frozenset((child, parent))].append((child, parent, mult, col.replace(' ', '')))
    root = d.find('.//root')
    cs = list(root)
    kids = collections.defaultdict(list)
    for c in cs:
        kids[c.get('parent')].append(c)
    tb = {}
    for c in cs:
        if c.get('parent') == '1' and (c.get('style') or '').startswith('rounded=0'):
            h = [k.get('value') for k in kids[c.get('id')] if (k.get('style') or '').startswith('rounded=0')]
            if h:
                g = c.find('mxGeometry')
                tb[h[0]] = (c.get('id'),) + tuple(float(g.get(k)) for k in ('x', 'y', 'width', 'height'))

    def owner(p):
        best = None
        for n, (i, bx, by, w, h) in tb.items():
            dd = max(bx - p[0], 0, p[0] - bx - w, by - p[1], 0, p[1] - by - h)
            if dd < 6 * K and (best is None or dd < best[0]):
                best = (dd, n)
        return best[1]
    n = 0
    for e in cs:
        if e.get('edge') != '1':
            continue
        g = e.find('mxGeometry')
        sp, tp = g.find("mxPoint[@as='sourcePoint']"), g.find("mxPoint[@as='targetPoint']")
        P = [(float(sp.get('x')), float(sp.get('y'))), (float(tp.get('x')), float(tp.get('y')))]
        a, b = owner(P[0]), owner(P[1])
        st = e.get('style')
        old = {a: re.search(r'startArrow=(\w+)', st).group(1), b: re.search(r'endArrow=(\w+)', st).group(1)}
        fks = pair[frozenset((a, b))]
        child, parent = fks[0][0], fks[0][1]
        mand = any(f[2] == '1' for f in fks)
        sub = child in ('KhachDuLich', 'NhaCungCapDichVu') and parent == 'HoSoNguoiDung'
        one_child = sub or any((child, f[3]) in uq for f in fks)
        mk = {parent: 'ERmandOne' if mand else 'ERzeroToOne',
              child: 'ERzeroToOne' if one_child else
              (old[child] if old[child] in ('ERzeroToMany', 'ERoneToMany') else 'ERzeroToMany')}
        st = drop_arrows(st)
        pts = [P[0]] + [(float(q.get('x')), float(q.get('y'))) for q in g.findall('Array/mxPoint')] + [P[1]]
        seg = min(abs(p[0] - q[0]) + abs(p[1] - q[1]) for p, q in ((pts[0], pts[1]), (pts[-2], pts[-1])))
        sz = 16 if seg >= 120 else 9          # đường ngắn: ký hiệu nhỏ để không lấn sang bảng bên kia
        st += ';startArrow=%s;startFill=0;startSize=%d;endArrow=%s;endFill=0;endSize=%d;' % (mk[a], sz, mk[b], sz)
        # gắn vào bảng, giữ đúng điểm cũ
        for end, nm, p in (('exit', a, P[0]), ('entry', b, P[1])):
            i, bx, by, w, h = tb[nm]
            st = re.sub(r'%s(X|Y|Dx|Dy|Perimeter)=[^;]*;?' % end, '', st)
            st += '%sX=%.4f;%sY=%.4f;%sDx=0;%sDy=0;%sPerimeter=0;' % (end, (p[0] - bx) / w, end, (p[1] - by) / h,
                                                                     end, end, end)
        e.set('style', st.replace(';;', ';'))
        e.set('source', tb[a][0])
        e.set('target', tb[b][0])
        n += 1
    print('Hình 4.38: %d đường đặt lại ký hiệu và gắn vào bảng' % n)


def build(pages, out):
    mf = ET.Element('mxfile', {'host': 'app.diagrams.net', 'type': 'device'})
    for d in pages:
        mf.append(d)
    ET.ElementTree(mf).write(out, encoding='utf-8', xml_declaration=False)
    print('->', out, [d.get('name') for d in pages])


if __name__ == '__main__':
    # File draw.io mục 4.7 do so_do_lop_tong_the.py ghi (trang 4.32–4.36 dùng hàm ở đây + Hình 4.37 đầy đủ);
    # Hình 4.38 do so_do_csdl_day_du.py ghi. Chạy hai script đó.
    import runpy
    runpy.run_path('so_do_lop_tong_the.py')
    runpy.run_path('so_do_csdl_day_du.py')
