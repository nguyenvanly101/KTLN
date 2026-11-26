"""Viết lại nội dung bảng đặc tả unit theo một khuôn thống nhất, thêm Tiền điều kiện, Hậu điều kiện, Truy vết, Ca kiểm thử.

Mỗi giá trị là chuỗi, xuống dòng bằng '\\n' (mỗi dòng thành một đoạn trong ô bảng).
"""
import re

FIELDS = ['Tên, chữ ký', 'Chức năng', 'Đầu vào', 'Đầu ra', 'Tiền điều kiện', 'Hậu điều kiện', 'Dữ liệu',
          'Thuật toán', 'Ngoại lệ', 'Truy vết', 'Được gọi bởi', 'Ca kiểm thử']

TEMPLATE = {
    'Tên, chữ ký': 'Lớp chứa, tên hàm, tham số kèm kiểu, kiểu trả về; ghi đúng như thông điệp trên sequence diagram',
    'Chức năng': 'Một câu: hàm làm gì (không nói làm thế nào)',
    'Đầu vào': 'Mỗi tham số một dòng: tên, kiểu, ý nghĩa, miền giá trị hợp lệ',
    'Đầu ra': 'Kiểu và ý nghĩa của giá trị trả về, kể cả khi rỗng hoặc không ghi được',
    'Tiền điều kiện': 'Điều hàm gọi phải bảo đảm trước khi gọi (giao dịch, đối tượng đã nạp, tham số đã kiểm tra)',
    'Hậu điều kiện': 'Trạng thái dữ liệu sau khi hàm kết thúc',
    'Dữ liệu': 'Bảng, cột đọc hoặc ghi; điều kiện truy vấn',
    'Thuật toán': 'Các bước xử lý bằng giả mã, mỗi bước một dòng',
    'Ngoại lệ': 'Trường hợp không thực hiện được, kết quả trả về và mã lỗi hàm điều phối báo ra',
    'Truy vết': 'Luồng ngoại lệ của SUC, quy tắc nghiệp vụ (BR), cơ chế ở 4.5, 4.6 mà unit hiện thực',
    'Được gọi bởi': 'Hàm điều phối gọi tới unit, kèm số hình và số thông điệp',
    'Ca kiểm thử': 'Các ca kiểm thử đơn vị: tình huống → kết quả mong đợi (bình thường, biên, lỗi)',
}

# điều kiện của các hàm kiểm tra dữ liệu nhập (Service)
VALID = {
    'TraCuuThongTinService.kiemTraTieuChi': ('tiêu chí tra cứu', ['có ít nhất một tiêu chí (tuKhoa, diemDen hoặc loai)', 'tuKhoa dài tối đa 200 ký tự', 'loai thuộc danh mục loại thông tin']),
    'HoiDapService.kiemTraNoiDung': ('nội dung câu hỏi, câu trả lời', ['noiDung sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự']),
    'BaoSaiService.kiemTraMoTa': ('mô tả báo sai', ['moTa sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự']),
    'BaoSaiService.kiemTraPhanHoi': ('phản hồi của quản trị viên', ['phanHoi sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự']),
    'LapKeHoachService.kiemTraHopLe': ('thông tin chung của kế hoạch', ['ten và noiDen có giá trị', 'ngayKT ≥ ngayBD', 'nganSach ≥ 0 khi có nhập']),
    'TimBanDongHanhService.kiemTraNoiDung': ('nội dung bình luận', ['noiDung sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự']),
    'TimBanDongHanhService.kiemTraHopLe': ('bài tìm bạn đồng hành', ['diemDen, ngayDi, ngayVe có giá trị', 'ngayVe ≥ ngayDi ≥ hôm nay', 'phamVi thuộc PhamViChiaSe']),
    'NhanTinService.kiemTraNoiDung': ('nội dung tin nhắn', ['noiDung sau khi bỏ khoảng trắng hai đầu dài 1–1000 ký tự']),
    'HoSoCaNhanService.kiemTraHopLe': ('thông tin hồ sơ', ['tenHienThi dài 1–100 ký tự', 'soDienThoai gồm 10 chữ số khi có nhập', 'gioiThieu dài tối đa 500 ký tự', 'phamViChiaSe thuộc ThongTinChiaSe']),
    'HoSoCaNhanService.kiemTraTep': ('tệp ảnh tải lên', ['loại tệp xác định theo chữ ký nội dung là JPG, PNG hoặc WebP', 'kích thước tối đa 5 MB']),
    'BaoCaoViPhamService.kiemTraLyDo': ('lý do khóa tài khoản', ['lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự']),
    'ChuyenDiHomNayService.kiemTraNgayHoatDong': ('ngày của hoạt động được đánh dấu', ['HoatDongLichTrinh(maHoatDong).Ngay ≤ hôm nay']),
    'ChuyenDiHomNayService.kiemTraNgayChi': ('ngày chi', ['ngayChi ≤ hôm nay']),
    'QuanLyCoSoService.kiemTraBatBuoc': ('thông tin cơ sở gửi duyệt', ['ten, loaiHinh, diaChi, viTri có giá trị', 'viTri nằm trong lãnh thổ Việt Nam', 'anh và bangChung đúng loại, kích thước']),
    'QuanLyDichVuService.kiemTraBatBuoc': ('thông tin dịch vụ gửi duyệt', ['ten, loai, gia, donVi có giá trị', 'gia ≥ 0', 'dsCoSo có ít nhất một cơ sở']),
    'XetDuyetService.kiemTraLyDo': ('lý do yêu cầu sửa hoặc từ chối', ['lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự']),
    'YeuCauDichVuService.kiemTraHopLe': ('dữ liệu yêu cầu sử dụng dịch vụ', ['maCoSo, ngayBD, soNguoi, soLuong có giá trị', 'ngayBD ≥ hôm nay và ngayKT ≥ ngayBD', 'soNguoi, soLuong ≥ 1', 'ghiChu dài tối đa 1000 ký tự']),
    'YeuCauDichVuService.kiemTraLyDo': ('lý do hủy', ['lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự']),
    'XuLyYeuCauService.kiemTraLyDo': ('lý do từ chối, hủy', ['lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự']),
    'DanhGiaService.kiemTraHopLe': ('đánh giá', ['soSao là số nguyên 1–5', 'noiDung sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự']),
    'DanhGiaService.kiemTraLyDo': ('lý do ẩn nội dung', ['lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự']),
    'QuanLyNhaCungCapService.kiemTraHoSo': ('hồ sơ xác minh', ['thongTinDonVi, nguoiDaiDien có giá trị', 'dsTep có 1–10 tệp PDF, JPG hoặc PNG, mỗi tệp tối đa 10 MB']),
    'QuanLyNhaCungCapService.kiemTraLyDo': ('lý do quyết định', ['lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự']),
}

RATE = {'BaoSaiCoSo': ('1 giờ', 10, 'cộng cả BaoSaiThongTinChung'), 'TinNhan': ('1 phút', 30, ''),
        'BaoCaoViPham': ('1 giờ', 10, ''), 'HoSoXacMinhNhaCungCap': ('1 ngày', 5, '')}

LEVEL3 = re.compile(r'kiemTra(ChuCoSo|ChuChuyen|ChuChuyenVaNgay|ChuHoSo|ChuHoSoXacMinh|Thuoc\w*|LaThanhVien|ThanhVien|CuaKhach|DaLuu|QuanHe)$')
LEVEL4 = re.compile(r'kiemTra(QuyenHoatDong|DangHoatDong|DangTiepNhan|ChoPhanHoi|TruocNgaySuDung|DenNgaySuDung|ChuaKetThuc|DangCongBo|DangCho|DaDanhGia|ConHienThi|BiChan|LaNhom)$')


def params(sig):
    m = re.search(r'\((.*)\)', sig)
    a = m.group(1).strip() if m else ''
    if not a:
        return []
    out, d, cur = [], 0, ''
    for ch in a:
        if ch in '([':
            d += 1
        if ch in ')]':
            d -= 1
        if ch == ',' and d == 0:
            out.append(cur.strip())
            cur = ''
        else:
            cur += ch
    out.append(cur.strip())
    return out


def ret_type(sig):
    m = re.search(r'\)\s*:\s*(.+)$', sig)
    return m.group(1).strip() if m else 'void'


def steps(t):
    """tách giả mã ' / ' thành các dòng, đánh số lại bước cấp 1"""
    parts = [p.strip() for p in re.split(r'\s/\s', t) if p.strip()]
    out, n = [], 0
    for p in parts:
        m = re.match(r'^(\d+)\.\s+(.*)', p)
        sub = re.match(r'^(\d+\.\d+)\.?\s+(.*)', p)
        if sub and not m:
            out.append('   ' + p)
        elif m:
            n += 1
            out.append(f'{n}. {m.group(2)}')
        else:
            out.append(p)
    # bỏ dòng lặp "không ghi được dòng nào…" khi đã có "Trả số dòng"
    out = [o for o in out if not o.split('. ', 1)[-1].startswith('Không ghi được dòng nào')]
    return renum(out)


def renum(lines):
    n = 0
    res = []
    for l in lines:
        m = re.match(r'^(\d+)\.\s+(.*)', l)
        if m:
            n += 1
            res.append(f'{n}. {m.group(2)}')
        else:
            res.append(l)
    return '\n'.join(res)


def cols(data):
    m = re.search(r'\(([^)]*)\)', data)
    return m.group(1) if m else ''


def kind(unit, s):
    cls, fn = unit.split('.')
    rt = ret_type(s['Tên, chữ ký'])
    if cls.endswith('Service'):
        return 'valid' if fn.startswith('kiemTra') else 'svc'
    if fn == 'timTheoLuotGui':
        return 'm5'
    if fn == 'demGuiGanDay':
        return 'rate'
    if rt == 'Integer' and not fn.startswith('dem'):
        return 'cwrite'
    if fn.startswith('kiemTra'):
        return 'check'
    if fn.startswith('dem'):
        return 'count'
    if re.match(r'(lay|tim|loc)', fn):
        return 'read'
    if re.match(r'(tao|luu|ghiKetQua|taoHoacCapNhat)', fn) or fn in ('luu',):
        return 'create'
    return 'update'


def param_lines(s):
    ps = params(s['Tên, chữ ký'])
    if not ps:
        return 'Không có tham số; dùng đối tượng đã nạp theo mã trong hàm điều phối.'
    old = s.get('Đầu vào', '')
    desc = {}
    for part in re.split(r';\s*|\.\s+', old):
        m = re.match(r'\s*(\w+)\s*(?::\s*[\w\[\]\.\*]+)?\s*[–:-]\s*(.+)', part)
        if m and '–' in part:
            desc[m.group(1)] = part.split('–', 1)[1].strip().rstrip('.')
    lines = []
    for p in ps:
        name = p.split(':')[0].strip()
        lines.append(p + (f' – {desc[name]}' if name in desc else ''))
    return '\n'.join(lines)


def enrich(unit, s, codes, brs, callers):
    cls, fn = unit.split('.')
    k = kind(unit, s)
    sig = s['Tên, chữ ký']
    rt = ret_type(sig)
    out = {f: '' for f in FIELDS}
    out['Tên, chữ ký'] = sig
    out['Được gọi bởi'] = '\n'.join(callers) if callers else '—'
    out['Đầu vào'] = param_lines(s)
    data = s.get('Dữ liệu', '').strip()
    out['Dữ liệu'] = data
    code_txt = ', '.join(codes)
    has_pb = 'phienBan' in sig
    # ---- theo loại
    if k == 'valid':
        what, conds = VALID.get(unit, ('dữ liệu nhập', [s['Chức năng'].replace('Trả đúng khi:', '').strip().rstrip('.')]))
        out['Chức năng'] = f'Kiểm tra {what} do người dùng nhập trước khi xử lý.'
        out['Đầu ra'] = 'Boolean – đúng khi mọi điều kiện thỏa; sai kèm danh sách trường không thỏa để View báo lỗi tại trường và giữ dữ liệu đã nhập.'
        out['Tiền điều kiện'] = 'Không có; hàm không phụ thuộc trạng thái, gọi trước khi mở giao dịch.'
        out['Hậu điều kiện'] = 'Không đổi dữ liệu.'
        out['Dữ liệu'] = 'Không truy cập cơ sở dữ liệu.' if 'NgayHoatDong' not in unit else 'Đọc HoatDongLichTrinh (MaHoatDong, Ngay).'
        al = ['1. loi ← danh sách rỗng.']
        for i, c in enumerate(conds, 2):
            al.append(f'{i}. Nếu không thỏa “{c}” thì thêm trường đó vào loi.')
        al.append(f'{len(conds) + 2}. Trả đúng khi loi rỗng; ngược lại trả sai kèm loi.')
        out['Thuật toán'] = '\n'.join(al)
        out['Ngoại lệ'] = (f'Không ném lỗi; kết quả sai được hàm điều phối báo {code_txt} và quay lại bước nhập.' if codes
                           else 'Không ném lỗi; kết quả sai được hàm điều phối báo lỗi tại trường.')
        cases = ['KT1 – dữ liệu thỏa mọi điều kiện → đúng, loi rỗng.']
        n = 2
        for c in conds:
            cases.append(f'KT{n} – vi phạm “{c}” → sai, loi chứa trường tương ứng.')
            n += 1
        for c in conds:
            m = re.search(r'(\d+)–(\d+) ký tự', c)
            if m:
                a, b = int(m.group(1)), int(m.group(2))
                cases.append(f'KT{n} – biên độ dài: {a} và {b} ký tự → đúng; {a - 1} và {b + 1} ký tự → sai.')
                n += 1
            m = re.search(r'tối đa (\d+) ký tự', c)
            if m:
                b = int(m.group(1))
                cases.append(f'KT{n} – biên độ dài: {b} ký tự → đúng; {b + 1} ký tự → sai.')
                n += 1
        out['Ca kiểm thử'] = '\n'.join(cases)
    elif k == 'svc':
        out['Chức năng'] = s['Chức năng'] if not s['Chức năng'].startswith('dsLoai') else 'Lấy danh mục loại thông tin cố định để hiển thị tiêu chí tra cứu.'
        out['Đầu ra'] = s['Đầu ra']
        if fn == 'ghiTepVaoKhoTep':
            out['Tiền điều kiện'] = 'Các tệp đã qua hàm kiểm tra tệp (loại theo chữ ký nội dung, kích thước); chưa ghi bản ghi nào chứa khóa tệp (4.8.6).'
            out['Hậu điều kiện'] = 'Nội dung các tệp nằm trong kho tệp, đã mã hóa khi maHoa; cơ sở dữ liệu chưa đổi.'
            out['Ca kiểm thử'] = ('KT1 – maHoa = đúng → tệp trong kho khác nội dung gốc; giải mã bằng khóa cấu hình ra đúng nội dung gốc.\n'
                                  'KT2 – maHoa = sai → tệp trong kho trùng nội dung gốc.\n'
                                  'KT3 – dsTep có 2 tệp → trả 2 khóa khác nhau, đúng thứ tự dsTep.')
        elif fn == 'tinhThanhTien':
            out['Tiền điều kiện'] = 'soLuong đã qua kiểm tra (≥ 1).'
            out['Hậu điều kiện'] = 'Không đổi dữ liệu.'
            out['Ca kiểm thử'] = 'KT1 – gia = 500 000, soLuong = 3 → 1 500 000.\nKT2 – gia rỗng, soLuong = 3 → rỗng.\nKT3 – gia = 0, soLuong = 2 → 0.'
        else:
            out['Tiền điều kiện'] = 'Không có.'
            out['Hậu điều kiện'] = 'Không đổi dữ liệu.'
            out['Ca kiểm thử'] = ('KT1 – tham số hợp lệ → trả đúng danh mục cố định tương ứng.\n'
                                  'KT2 – tham số không thuộc danh mục → trả danh sách rỗng.') if params(sig) else 'KT1 – gọi hàm → trả đúng danh mục cố định, không rỗng.'
        out['Thuật toán'] = steps(s['Thuật toán'].replace('1. Đọc dsLoaiThongTin', '1. dsLoaiThongTin'))
        out['Ngoại lệ'] = s['Ngoại lệ'] or 'Không có.'
    elif k == 'm5':
        out['Chức năng'] = f'Tìm {cls} đã tạo bởi cùng một lượt gửi, để lượt gửi lặp lại trả kết quả lần đầu thay vì tạo bản ghi mới.'
        out['Đầu ra'] = f'{rt} – bản ghi đã có; rỗng khi đây là lượt gửi đầu tiên.'
        out['Tiền điều kiện'] = 'Đang trong giao dịch do hàm điều phối mở; maLuotGui do View sinh khi hiển thị biểu mẫu.'
        out['Hậu điều kiện'] = 'Không đổi dữ liệu.'
        out['Dữ liệu'] = f'Đọc {cls} (MaNguoiGui, MaLuotGui); chỉ mục duy nhất trên (MaNguoiGui, MaLuotGui).'
        out['Thuật toán'] = f'1. Đọc {cls} có MaNguoiGui = nguoiGui và MaLuotGui = maLuotGui.\n2. Trả bản ghi tìm thấy hoặc rỗng.'
        out['Ngoại lệ'] = 'Không có.'
        out['Ca kiểm thử'] = ('KT1 – đã có bản ghi cùng nguoiGui và maLuotGui → trả bản ghi đó.\n'
                              'KT2 – cùng maLuotGui nhưng khác nguoiGui → rỗng.\n'
                              'KT3 – chưa có bản ghi nào → rỗng.')
    elif k == 'rate':
        win, lim, extra = RATE.get(cls, ('khoảng thời gian giới hạn', 10, ''))
        out['Chức năng'] = f'Đếm số {cls} người dùng đã gửi trong {win} qua, để áp giới hạn tần suất (tối đa {lim} lần, 4.5.4).'
        out['Đầu ra'] = 'Integer – số lần gửi trong khoảng thời gian.'
        out['Tiền điều kiện'] = 'Đang trong giao dịch do hàm điều phối mở.'
        out['Hậu điều kiện'] = 'Không đổi dữ liệu.'
        out['Dữ liệu'] = f'Đọc {cls} (MaNguoiGui, ThoiDiemGui)' + (f', {extra}' if extra else '') + '.'
        out['Thuật toán'] = f'1. Đếm {cls} có MaNguoiGui = maNguoiGui và ThoiDiemGui > thời điểm hiện tại − {win}' + (f' ({extra})' if extra else '') + '.\n2. Trả số đếm.'
        out['Ngoại lệ'] = f'Không ném lỗi; khi số đếm ≥ {lim} hàm điều phối báo C07.'
        out['Ca kiểm thử'] = (f'KT1 – {lim - 1} lần gửi trong {win} qua → {lim - 1} (còn được gửi).\n'
                              f'KT2 – {lim} lần gửi trong {win} qua → {lim} (hàm điều phối báo C07).\n'
                              f'KT3 – lần gửi cũ hơn {win} → không được đếm.')
    elif k == 'cwrite':
        out['Chức năng'] = s['Chức năng']
        out['Đầu ra'] = 'Integer – số dòng được ghi: 1 khi ghi thành công, 0 khi điều kiện ghi không còn đúng.'
        out['Tiền điều kiện'] = f'Đang trong giao dịch do hàm điều phối mở; {cls} đã xác định theo mã và các kiểm tra quyền đi trước đã thỏa.'
        out['Hậu điều kiện'] = f'Trả 1: dòng {cls} đổi như mục Thuật toán, được lưu khi hàm điều phối xác nhận giao dịch.\nTrả 0: dữ liệu giữ nguyên.'
        out['Thuật toán'] = steps(s['Thuật toán'])
        if 'Trả số dòng' not in out['Thuật toán']:
            out['Thuật toán'] += f'\n{out["Thuật toán"].count(chr(10)) + 2}. Trả số dòng được ghi.'
        out['Ngoại lệ'] = (f'Không ném lỗi; trả 0 khi trạng thái nguồn{" hoặc phiên bản" if has_pb else ""} đã đổi, hàm điều phối hủy giao dịch và báo {code_txt or "C05"}.')
        cases = ['KT1 – trạng thái nguồn đúng như điều kiện' + (' và phienBan bằng PhienBan hiện tại' if has_pb else '') + ' → trả 1, dữ liệu đổi như mô tả.',
                 'KT2 – trạng thái nguồn đã bị người khác đổi trước → trả 0, dữ liệu giữ nguyên.']
        if has_pb:
            cases.append('KT3 – phienBan khác PhienBan hiện tại → trả 0, dữ liệu giữ nguyên.')
        out['Ca kiểm thử'] = '\n'.join(cases)
        if fn.startswith('xoa'):
            out['Đầu ra'] = 'Integer – số dòng bị xóa: 1 khi xóa thành công, 0 khi điều kiện xóa không còn đúng.'
            out['Hậu điều kiện'] = f'Trả 1: dòng {cls} bị xóa, có hiệu lực khi hàm điều phối xác nhận giao dịch.\nTrả 0: dữ liệu giữ nguyên.'
            out['Ca kiểm thử'] = out['Ca kiểm thử'].replace('dữ liệu đổi như mô tả', 'dòng bị xóa')
    elif k in ('check', 'count'):
        alg = s['Thuật toán']
        m = re.search(r'Trả đúng khi:?\s*(.+?)(?:; ngược lại trả sai)?\.?(?:\s/|$)', alg)
        cond = m.group(1).strip().rstrip('.') if m else s['Chức năng'].rstrip('.')
        out['Chức năng'] = s['Chức năng'] if not s['Chức năng'].startswith(('Kiểm tra chưa', 'Kiểm tra đã lưu')) or not m else f'Kiểm tra {cond}.'
        if unit == 'LuaChonDaLuu.kiemTraDaLuu':
            out['Chức năng'] = 'Kiểm tra khách chưa lưu mục này (chặn lưu trùng, BR02-1).'
        out['Đầu ra'] = f'{rt} – ' + ('đúng khi ' + cond + '; ngược lại sai.' if rt == 'Boolean' else s['Đầu ra'])
        noparam = not params(sig)
        out['Tiền điều kiện'] = (f'Đối tượng {cls} đã được nạp theo mã trong hàm điều phối.' if noparam
                                 else 'Được gọi trong hàm điều phối; tham số đã qua kiểm tra kiểu ở Controller.')
        out['Hậu điều kiện'] = 'Không đổi dữ liệu.'
        c = cols(data)
        out['Thuật toán'] = (f'1. Đọc {cls}' + (f' ({c})' if c else '') + (' của đối tượng đã nạp' if noparam else ' theo tham số') + '.\n'
                             f'2. Trả đúng khi {cond}; ngược lại trả sai.') if rt == 'Boolean' else steps(alg)
        out['Ngoại lệ'] = (f'Không ném lỗi; kết quả sai được hàm điều phối báo {code_txt}.' if codes else 'Không có.')
        out['Ca kiểm thử'] = (f'KT1 – dữ liệu thỏa “{cond}” → đúng.\nKT2 – dữ liệu không thỏa → sai.' if rt == 'Boolean'
                              else 'KT1 – có bản ghi thỏa điều kiện → trả đúng số lượng.\nKT2 – không có bản ghi → 0.')
    elif k == 'read':
        alg = s['Thuật toán']
        m = re.search(r'Trả đúng khi:?\s*(.+?)(?:; ngược lại trả sai)', alg)
        if m:   # hàm lấy dữ liệu bị viết như hàm kiểm tra
            cond = m.group(1).strip()
            alg = f'1. Đọc {cls} thỏa: {cond}. / 2. Trả bản ghi tìm thấy hoặc rỗng.'
            out['Chức năng'] = f'Lấy {cls} thỏa: {cond}.'
        else:
            out['Chức năng'] = s['Chức năng']
        out['Đầu ra'] = s['Đầu ra'].replace('trả kết quả, có thể rỗng', 'rỗng khi không có bản ghi thỏa điều kiện')
        if fn == 'layDeGhi':
            out['Tiền điều kiện'] = 'Đang trong giao dịch do hàm điều phối mở.'
            out['Hậu điều kiện'] = f'Dòng {cls} bị khóa ghi tới khi giao dịch kết thúc (4.6 M3); dữ liệu không đổi.'
        else:
            out['Tiền điều kiện'] = 'Được gọi trong hàm điều phối; tham số đã qua kiểm tra kiểu ở Controller.'
            out['Hậu điều kiện'] = 'Không đổi dữ liệu.'
        out['Thuật toán'] = steps(alg)
        out['Ngoại lệ'] = (f'Không ném lỗi; kết quả rỗng được hàm điều phối báo {code_txt}.' if codes else 'Không có; kết quả rỗng là hợp lệ.')
        many = '[0..*]' in rt
        out['Ca kiểm thử'] = ('KT1 – có bản ghi thỏa điều kiện truy vấn → trả đúng các bản ghi đó' + (', đúng thứ tự sắp' if 'sắp' in alg else '') + '.\n'
                              'KT2 – có bản ghi không thỏa điều kiện (khác mã hoặc khác trạng thái) → không có trong kết quả.\n'
                              'KT3 – không có bản ghi nào → ' + ('danh sách rỗng.' if many else 'rỗng.'))
    elif k == 'create':
        out['Chức năng'] = s['Chức năng']
        out['Đầu ra'] = s['Đầu ra'].replace('Một đối tượng', f'{rt} – một đối tượng', 1) if rt != 'void' else 'void.'
        out['Tiền điều kiện'] = 'Đang trong giao dịch do hàm điều phối mở; dữ liệu nhập đã qua kiểm tra và các kiểm tra quyền, trạng thái đi trước đã thỏa.'
        out['Hậu điều kiện'] = f'Thêm dòng {cls} mới vào giao dịch; dòng được lưu khi hàm điều phối xác nhận giao dịch và bị bỏ khi hủy giao dịch.'
        out['Thuật toán'] = steps(s['Thuật toán'])
        if rt == 'void':
            out['Thuật toán'] = renum([l for l in out['Thuật toán'].split('\n') if 'Trả đối tượng vừa tạo' not in l])
        out['Ngoại lệ'] = 'Không có lỗi nghiệp vụ; vi phạm ràng buộc cơ sở dữ liệu (khóa, duy nhất) ném ngoại lệ, hàm điều phối hủy giao dịch.'
        out['Ca kiểm thử'] = (f'KT1 – dữ liệu hợp lệ, giao dịch được xác nhận → có đúng một dòng {cls} mới, các cột như mục Dữ liệu.\n'
                              f'KT2 – giao dịch bị hủy sau khi gọi → không có dòng {cls} mới.')
    else:  # update
        out['Chức năng'] = s['Chức năng']
        out['Đầu ra'] = s['Đầu ra'] if not s['Đầu ra'].startswith('void') else 'void.'
        out['Tiền điều kiện'] = f'Đang trong giao dịch do hàm điều phối mở; {cls} đã xác định theo mã và các kiểm tra đi trước đã thỏa.'
        out['Hậu điều kiện'] = f'Các cột ghi ở mục Dữ liệu của {cls} mang giá trị mới trong giao dịch; được lưu khi hàm điều phối xác nhận giao dịch.'
        out['Thuật toán'] = steps(s['Thuật toán'])
        out['Ngoại lệ'] = 'Không có lỗi nghiệp vụ; lỗi cơ sở dữ liệu ném ngoại lệ, hàm điều phối hủy giao dịch.'
        out['Ca kiểm thử'] = (f'KT1 – gọi với dữ liệu hợp lệ, giao dịch được xác nhận → các cột ở mục Dữ liệu mang giá trị mới.\n'
                              f'KT2 – giao dịch bị hủy sau khi gọi → {cls} giữ nguyên.')
    # chuẩn hóa câu chữ chung
    for f in ('Chức năng', 'Đầu ra'):
        t = out[f].strip()
        if t and not t.endswith('.'):
            t += '.'
        if f == 'Đầu ra':
            t = re.sub(r'^([\w\[\]\.\*]+)\. (.)', lambda m: m.group(1) + ' – ' + m.group(2).lower(), t)
        if not re.match(r'^(void|[A-Z]\w*[\s\[–.])', t):
            t = t[:1].upper() + t[1:]
        out[f] = t
    # ---- truy vết
    tr = []
    tr += codes
    tr += brs
    if LEVEL3.search(fn):
        tr.append('4.5.3 mức 3 (quan hệ với đối tượng)')
    if LEVEL4.search(fn):
        tr.append('4.5.3 mức 4 (trạng thái, phạm vi)')
    if k == 'm5':
        tr.append('4.6 M5 (chống gửi lặp)')
    if k == 'rate':
        tr.append('4.5.4 giới hạn tần suất (C07)')
    if k == 'cwrite':
        tr.append('4.6 M1 (khóa lạc quan theo phiên bản)' if has_pb else '4.6 M2 (ghi có điều kiện theo trạng thái nguồn)')
    if fn == 'layDeGhi':
        tr.append('4.6 M3 (đọc kèm khóa ghi)')
    if fn == 'ghiTepVaoKhoTep':
        tr.append('4.5.4 lưu tệp, mã hóa giấy tờ; 4.8.6')
    if cls == 'NhatKyAnToan':
        tr.append('4.5.5 nhật ký an toàn')
    ucs = sorted({c.split(' ')[0] for c in callers})
    if not tr:
        tr.append(', '.join(ucs) + ' – luồng chính' if ucs else '—')
    out['Truy vết'] = '; '.join(dict.fromkeys(tr))
    return out
