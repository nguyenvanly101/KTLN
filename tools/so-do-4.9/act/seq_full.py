"""Sequence 4.9 theo khuôn UC01 đã duyệt (sample_uc01_full.py), áp cho mọi UC.

Đường sống: tác nhân – View – Controller – Service – Model – CSDL.
- View → Controller, Controller → Service: hàm của Service (tên tham số theo Bảng 4.82).
- Service → Model: hàm của lớp thực thể (tên, tham số theo 4.7); Model → CSDL: 'SELECT/INSERT/UPDATE/DELETE <bảng>';
  CSDL trả 'các bản ghi <bảng>' (hoặc số bản ghi đã ghi); Model trả Service giá trị ghi bằng lời.
- Service tự gọi các hàm kiểm tra không đọc CSDL.
- Service trả Controller giá trị ghi bằng lời; Controller gọi View hiển thị.
- Luồng thay thế của tác nhân 'tại bước N' vẽ chung khung alt với bước N; còn lại vẽ khung opt.
Thứ tự thông điệp theo chương 3 (ch3.json) – dùng lại phần phân tích của gen_all.py."""
import json, os, re
import gen_all as G
from activity import A, R, If, Switch

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = json.load(open(os.path.join(HERE, 'ent47_spec.json'), encoding='utf-8'))

SHORT = {'DiaDiemDuLich': 'địa điểm', 'CoSoDichVu': 'cơ sở', 'DichVuDuLich': 'dịch vụ', 'NhaCungCapDichVu': 'nhà cung cấp',
         'DanhGiaDichVu': 'đánh giá', 'KeHoachChuyenDi': 'kế hoạch', 'HoatDongLichTrinh': 'hoạt động',
         'BaoSaiCoSo': 'báo sai thông tin cơ sở', 'BaoSaiThongTinChung': 'báo sai thông tin chung',
         'TraLoi': 'câu trả lời', 'TuyenDuong': 'tuyến đường', 'ChiaSeChuyenDi': 'chia sẻ chuyến đi',
         'BaiDangCoSo': 'bài đăng của cơ sở'}


def noun(e):
    if e in SHORT:
        return SHORT[e]
    t = SPEC[e]['mo_ta'].split('.')[0].strip()
    return t[:1].lower() + t[1:]


# giá trị Model trả Service ghi riêng (để đúng nghĩa của hàm)
RET_OVR = {('NhaCungCapDichVu', 'locDangHoatDong'): 'danh sách nhà cung cấp đang hoạt động',
           ('DiaDiemDuLich', 'timGanViTri'): 'danh sách địa điểm gần vị trí',
           ('CoSoDichVu', 'timGanViTri'): 'danh sách cơ sở gần vị trí'}


def ret_model(e, meth):
    if (e, meth) in RET_OVR:
        return RET_OVR[(e, meth)]
    m = SPEC.get(e, {}).get('pt', {}).get(meth)
    rt = m[0]['ret'] if m else 'void'
    sq = G.sql_of(meth)
    base = rt.replace('[0..*]', '')
    if rt.endswith('[0..*]') or re.match(r'(tim|loc|layDanhSach)', meth):
        return 'danh sách ' + (noun(base) if base in SPEC else noun(e))
    if base in SPEC:
        return noun(base) + ' vừa tạo' if sq == 'INSERT' else 'thông tin ' + noun(base)
    return {'Boolean': 'kết quả kiểm tra (đúng/sai)', 'Integer': 'số lượng', 'Tien': 'số tiền', 'ToaDo': 'vị trí',
            'Ma': 'mã ' + noun(e)}.get(rt, {'INSERT': 'đã lưu', 'UPDATE': 'đã cập nhật', 'DELETE': 'đã xóa', 'SELECT': 'kết quả'}[sq])


def ret_db(e, sq):
    return {'SELECT': 'các bản ghi ' + e, 'INSERT': 'số bản ghi đã thêm', 'UPDATE': 'số bản ghi đã cập nhật',
            'DELETE': 'số bản ghi đã xóa'}[sq]


ARG = {
    'anhHuong': 'ảnh hưởng', 'bai': 'bài viết', 'baiDang': 'bài đăng', 'banCu': 'bản cũ', 'banMoi': 'bản mới',
    'bangChung': 'bằng chứng', 'bangSoSanh': 'bảng so sánh', 'baoSai': 'báo sai', 'binhLuan': 'bình luận',
    'boLoc': 'bộ lọc', 'cauHoi': 'câu hỏi', 'chiPhi': 'chi phí', 'chiPhiTamTinh': 'chi phí tạm tính',
    'chiTiet': 'thông tin chi tiết', 'coSo': 'thông tin cơ sở', 'conNo': 'số tiền còn nợ', 'danhGia': 'đánh giá',
    'deXuatMoi': 'đề xuất mới', 'diaChi': 'địa chỉ', 'dichVu': 'thông tin dịch vụ', 'dsBai': 'danh sách bài viết',
    'dsBaoCao': 'danh sách báo cáo', 'dsBinhLuan': 'danh sách bình luận', 'dsCanhBao': 'danh sách cảnh báo',
    'dsCauHoi': 'danh sách câu hỏi', 'dsCoSo': 'danh sách cơ sở', 'dsDanhGia': 'danh sách đánh giá',
    'dsDichVuDaDat': 'danh sách dịch vụ đã đặt', 'dsDiemDen': 'danh sách địa điểm', 'dsGanViTri': 'danh sách nơi gần vị trí',
    'dsGhiChu': 'danh sách ghi chú', 'dsHoatDong': 'danh sách hoạt động', 'dsKetQua': 'danh sách kết quả',
    'dsKinhNghiem': 'danh sách bài kinh nghiệm', 'dsLoaiDichVu': 'danh sách loại dịch vụ', 'dsLoaiHinh': 'danh sách loại hình',
    'dsLoaiThongTin': 'danh sách loại thông tin', 'dsLoaiTinhHuong': 'danh sách loại tình huống', 'dsLoiMoi': 'danh sách lời mời',
    'dsLuaChon': 'danh sách lựa chọn', 'dsLyDo': 'danh sách lý do', 'dsMuc': 'danh sách mục thông tin', 'dsNguoi': 'danh sách người',
    'dsNoi': 'danh sách nơi', 'dsNoiDung': 'danh sách nội dung', 'dsNoiThayThe': 'danh sách nơi thay thế', 'dsSo': 'danh sách số khẩn cấp',
    'dsTaiLieu': 'danh sách tài liệu', 'dsTin': 'danh sách tin nhắn', 'dsTraLoi': 'danh sách câu trả lời', 'dsTuyen': 'danh sách tuyến đường',
    'dsYeuCau': 'danh sách yêu cầu', 'duongDan': 'đường dẫn', 'hoSo': 'hồ sơ', 'keHoach': 'kế hoạch', 'ketQua': 'kết quả',
    'khoanCoc': 'khoản cọc', 'lichTrinh': 'lịch trình', 'lyDo': 'lý do', 'moTa': 'mô tả', 'nhuCau': 'nhu cầu đồng hành',
    'noiDung': 'nội dung', 'phanHoi': 'phản hồi', 'phuongAn': 'phương án', 'taiKhoan': 'tài khoản', 'ten': 'tên',
    'thongTinHienTai': 'thông tin hiện tại', 'tienDo': 'tiến độ', 'tieuChiSai': 'tiêu chí sai', 'tin': 'tin nhắn',
    'tinhHuong': 'tình huống', 'tongChi': 'tổng chi', 'traLoi': 'câu trả lời', 'truongSai': 'trường sai', 'tuyen': 'tuyến đường',
    'viTri': 'vị trí', 'yeuCau': 'yêu cầu', 'banDo': None,
}
# giá trị Service trả Controller ghi riêng (UC01 đã duyệt)
RET_SVC = {('UC01', '1.1'): 'danh sách địa điểm, danh sách loại thông tin',
           ('UC01', '6.1'): 'thông tin chi tiết, danh sách đánh giá, câu hỏi, bài kinh nghiệm'}


def args_words(args):
    out = []
    for a in [x.strip() for x in re.split(r',\s*(?=(?:[^"]*"[^"]*")*[^"]*$)', args) if x.strip()]:
        if a.startswith('"'):
            continue
        w = ARG.get(a, a)
        if w:
            out.append(w)
    return ', '.join(out)


def ret_service(uc, f):
    if (uc, f['num']) in RET_SVC:
        return RET_SVC[(uc, f['num'])]
    show = next((s for s in f['shows'] if not s['guard']), f['shows'][0] if f['shows'] else None)
    w = args_words(show['args']) if show else ''
    return w or 'kết quả xử lý'


# luồng thay thế của tác nhân thay cho bước N: (uc, số bước) -> điều kiện của luồng chính
ALTMAIN = {('UC01', '3'): 'nhập tiêu chí', ('UC03', '1'): 'đặt câu hỏi', ('UC06', '5'): 'nhận lời',
           ('UC09', '6'): 'chấp nhận', ('UC10', '3'): 'sửa thông tin', ('UC11', '7'): 'có vi phạm',
           ('UC12', '4'): 'đánh dấu', ('UC13', '1'): 'ghi nhận tình huống', ('UC16', '5'): 'duyệt',
           ('UC18', '4'): 'xác nhận', ('UC18', '6'): 'khách đã dùng', ('UC20', '7'): 'hồ sơ hợp lệ'}
AGUARD = {('UC01', 'A1'): 'chọn vị trí trên bản đồ'}
COND = {('UC01', 'không có kết quả'): 'danh sách kết quả rỗng', ('UC01', 'có kết quả'): 'danh sách kết quả có phần tử'}

# lời gọi đọc dữ liệu thêm vào hàm mở chức năng (4.7 có hàm, chương 3 không vẽ)
EXTRA = {('UC04', '1.1'): [dict(num='1.1.2', ent='CoSoDichVu', name='layChiTiet', args='ma', guard='thông tin cơ sở'),
                           dict(num='1.1.3', ent='DiaDiemDuLich', name='layChiTiet', args='ma', guard='thông tin chung')]}
for k, v in EXTRA.items():
    G.EXTRA[k] = v


def cond(uc, c):
    return COND.get((uc, c), c)


def func_events(f, uc):
    """Thông điệp của một hàm Service: View → Controller → Service → Model → CSDL và trả về."""
    sig = G.label482(f['svc'], f['name'], f['args'])
    E = [('m', 'V', 'C', f'{f["num"]}: {sig}'), ('m', 'C', 'S', f'{f["num"]}.1: {sig}')]
    steps = {s['num']: s for s in f['steps']}

    def err(code):
        e = next(x for x in f['errors'] if code.endswith(x['code']))
        w = args_words(', '.join(a for a in e['args'].split(', ') if a.strip() in ('tieuChiSai', 'truongSai')))
        return [('r', 'S', 'C', f'lỗi {code}' + (f', {w}' if w else '')), ('m', 'C', 'V', f'{e["num"]}: {e["name"]}({e["args"]})')]

    def walk(nodes):
        for n in nodes:
            if isinstance(n, A):
                m = re.search(r'\(([\w.]+)\)$', n.text)
                st = steps.get(m.group(1)) if m else None
                if not st:
                    continue
                lp = (st['ent'], st['name'], st['args']) in G.LABEL
                if lp:
                    E.append(('f', 'loop', 'mỗi người trong danh sách người trả và người cùng chia'))
                lab = G.label47(st)
                if st['ent']:
                    sq = G.sql_of(st['name'])
                    E.extend([('m', 'S', 'M', f'{st["num"]}: {lab}'), ('m', 'M', 'DB', f'{st["num"]}.1: {sq} {st["ent"]}'),
                              ('r', 'DB', 'M', ret_db(st['ent'], sq)), ('r', 'M', 'S', ret_model(st['ent'], st['name']))])
                else:
                    E.append(('m', 'S', 'S', f'{st["num"]}: {lab}'))
                if lp:
                    E.append(('x',))
            elif isinstance(n, If):
                if n.else_ and isinstance(n.else_[0], R) and n.else_[0].text.startswith('Trả lỗi'):
                    E.append(('f', 'break', cond(uc, n.no)))
                    E.extend(err(n.else_[0].text.split()[-1]))
                    E.append(('x',))
                    walk(n.then)
                elif n.else_:
                    E.append(('f', 'alt', cond(uc, n.yes))); walk(n.then); E.append(('e', cond(uc, n.no))); walk(n.else_); E.append(('x',))
                else:
                    E.append(('f', 'opt', cond(uc, n.yes))); walk(n.then); E.append(('x',))
            elif isinstance(n, Switch):
                for k, (g, b) in enumerate(n.cases):
                    E.append(('f', 'alt', cond(uc, g)) if k == 0 else ('e', cond(uc, g))); walk(b)
                E.append(('x',))
            elif isinstance(n, R) and not n.text.startswith('Trả lỗi'):
                E.append(('r', 'S', 'C', ret_service(uc, f)))

    walk(f['algo_own'])
    if not any(e[0] == 'r' and e[1] == 'S' and not e[3].startswith('lỗi') for e in E):
        E.append(('r', 'S', 'C', ret_service(uc, f)))
    alts = f.get('alts', [])
    if alts:
        for k, a in enumerate(alts):
            g = cond(uc, G.one(a['guard']))
            E.append(('f', 'alt', g) if k == 0 else ('e', g))
            E.append(('m', 'C', 'V', f'{a["num"]}: {a["name"]}({a["args"]})'))
        E.append(('e', cond(uc, G.neg(G.one(alts[0]['guard'])))))
        for s in f['shows']:
            E.append(('m', 'C', 'V', f'{s["num"]}: {s["name"]}({s["args"]})'))
        E.append(('x',))
    else:
        for s in f['shows']:
            if s['guard']:
                E += [('f', 'opt', cond(uc, G.one(s['guard']))), ('m', 'C', 'V', f'{s["num"]}: {s["name"]}({s["args"]})'), ('x',)]
            else:
                E.append(('m', 'C', 'V', f'{s["num"]}: {s["name"]}({s["args"]})'))
    return E


def seq_of(fig, uc):
    actor, view, ctl, funcs, displays = fig
    svc = ctl.replace('Controller', 'Service')
    L = [('K', actor, 'actor'), ('V', ':' + view, 'obj'), ('C', ':' + ctl, 'obj'), ('S', ':' + svc, 'obj'),
         ('M', ':Model', 'obj'), ('DB', ':CSDL', 'obj')]
    # chia theo thông điệp của tác nhân
    blocks = []
    for f in funcs:
        if f['kind'] == 'actor':
            g, name, args = G.split_msg(f['msg'])
            blocks.append(dict(num=f['num'], guard=g, ev=[('m', 'K', 'V', f'{f["num"]}: {name}({args})')]))
        else:
            f['svc'] = svc
            blocks[-1]['ev'].extend(func_events(f, uc))
    thay = {t.split(' ')[0]: t for t in G.SUC[uc]['thay']}
    main = [b for b in blocks if not b['num'].startswith('A')]
    alt_of, opt_after = {}, {}
    for b in blocks:
        if not b['num'].startswith('A'):
            continue
        t = thay.get(b['num'], '')
        m = re.search(r'\((?:tại|sau) bước (\d+)', t)
        n = m.group(1) if m else None
        if n and (uc, n) in ALTMAIN and 'tại bước' in t and any(x['num'] == n for x in main):
            alt_of.setdefault(n, []).append(b)
        else:
            tgt = n if n and any(x['num'] == n for x in main) else None
            opt_after.setdefault(tgt, []).append(b)
    E = []

    def opt(b):
        return [('f', 'opt', AGUARD.get((uc, b['num']), b['guard'] or b['num']))] + b['ev'] + [('x',)]

    for b in main:
        if b['num'] in alt_of:
            E.append(('f', 'alt', ALTMAIN[(uc, b['num'])]))
            E.extend(b['ev'])
            for a in alt_of[b['num']]:
                E.append(('e', AGUARD.get((uc, a['num']), a['guard'])))
                E.extend(a['ev'])
            E.append(('x',))
        else:
            E.extend(b['ev'])
        for a in opt_after.get(b['num'], []):
            E.extend(opt(a))
    for a in opt_after.get(None, []):
        E.extend(opt(a))
    return L, E


if __name__ == '__main__':
    import sys
    for uc in sys.argv[1:]:
        figs, _ = G.build_uc(uc)
        for fig in figs:
            L, E = seq_of(fig, uc)
            print('##', uc, fig[0])
            for e in E:
                print(' ', e)
