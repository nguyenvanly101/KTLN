"""UC01 theo khuôn 'Thiết kế xử lý chi tiết.docx' của người dùng:
mỗi hàm trên sequence là một unit UC01-Unn; bảng 7 mục (Tên class, Tên Unit, Modifier, Purpose, Input, Output, Process);
Process là activity chia làn theo lớp; lời gọi unit khác ghi «call» <mã unit> Lớp.hàm(...) trong làn của lớp được gọi."""
from activity import A, R, If, Switch
import uc01_units as MU
import uc01_service as SU
import layout_v3
layout_v3.is_term = lambda n: isinstance(n, R)   # mọi hành động trả về đều dẫn tới nút kết thúc duy nhất

SVC, CTL, VIEW = 'TraCuuThongTinService', 'TraCuuThongTinController', 'TraCuuThongTinView'

# thứ tự unit theo thông điệp trên sequence
# kiemTraTieuChi (3.2) chỉ là các điều kiện if/else trong traCuu, không phải unit
# unit = hàm lá trên sequence (không gọi tiếp hàm nào của hệ thống); hàm Controller, Service gọi hàm con nên không phải unit
ORDER = [('M', so) for so in ('1.1.2', '3.3', '3.4', '3.5', '3.6', 'A1.2', 'A1.3', '6.2', '6.3', '6.4', '6.5', '6.6', '6.7')]
CODE = {k: f'UC01-U{i:02d}' for i, k in enumerate(ORDER, 1)}
MBYSO = {u['so']: u for u in MU.U}
SBYNAME = {u['sig'].split('(')[0]: u for u in SU.SV}


def call(so, args):
    u = MBYSO[so]
    return f'«call» {CODE[("M", so)]} {u["lop"]}.{u["sig"].split("(")[0]}({args})'


def model_flow(u):
    """Luồng theo khuôn mẫu (uc01_luong.py): làn 0 = lớp chứa hàm, làn 1 = CSDL; kiemTraTieuChi một làn."""
    import uc01_luong
    items = uc01_luong.LUONG[u['so']]
    if u['lop'] == SVC:
        return [SVC], items
    return [u['lop'], 'CSDL'], items


# ------------------------------------------------------------------ Service: làn 0 Service, làn 1 Model
def svc_flow(name):
    S, M = 0, 1
    if name == 'moTraCuu':
        it = [(S, A('Nhận yêu cầu mở tra cứu')), (M, A(call('1.1.2', ''))),
              (S, A('Lập danh sách loại thông tin: tham quan, lưu trú, ăn uống, di chuyển, dịch vụ khác')),
              (S, R('Trả danh sách địa điểm, danh sách loại thông tin'))]
    elif name == 'traCuu':
        it = [(S, A('Nhận tieuChi')), (S, A(f'«call» {CODE[("M", "3.2")]} kiemTraTieuChi(tieuChi)')),
              (S, If('tiêu chí hợp lệ', 'tiêu chí không hợp lệ', [], [R('Trả lỗi UC01-E1')])),
              (M, A(call('3.3', 'tieuChi'))), (M, A(call('3.4', 'tieuChi'))), (M, A(call('3.5', 'tieuChi'))),
              (S, A('Lập dsMaNCC từ MaNhaCungCap của các cơ sở, dịch vụ tìm được')),
              (M, A(call('3.6', 'dsMaNCC')))] + [(S, n) for k, n in SBYNAME['traCuu']['flow'][1] if type(n).__name__ == 'Loop'] + [
              (S, A('Gộp địa điểm, cơ sở, dịch vụ còn lại thành danh sách kết quả')), (S, R('Trả danh sách kết quả'))]
    elif name == 'timGanViTri':
        it = [(S, A('Nhận viTri')), (S, A('Gán loaiCanTim rỗng (tìm mọi loại địa điểm)')),
              (M, A(call('A1.2', 'viTri, loaiCanTim'))), (M, A(call('A1.3', 'viTri'))),
              (S, A('Gộp địa điểm, cơ sở thành danh sách nơi gần vị trí')),
              (S, A('Sắp xếp danh sách theo khoảng cách tăng dần')), (S, R('Trả danh sách nơi gần vị trí'))]
    else:   # xemChiTiet
        it = [(S, A('Nhận loai, ma')),
              (M, Switch([('loai = địa điểm', [A(call('6.2', 'ma'))]), ('loai = cơ sở', [A(call('6.3', 'ma'))]),
                          ('loai = dịch vụ', [A(call('6.4', 'ma'))])])),
              (S, If('chiTiet có giá trị', 'chiTiet = null', [], [R('Trả lỗi UC01-E2')])),
              (S, If('loai khác địa điểm', 'loai = địa điểm',
                     [If('trạng thái công bố = “Đã công bố”', 'trạng thái công bố khác “Đã công bố”', [], [R('Trả lỗi UC01-E2')])], [])),
              (M, A(call('6.5', 'ma'))), (M, A(call('6.6', 'ma'))), (M, A(call('6.7', 'ma'))),
              (S, R('Trả thông tin chi tiết, danh sách đánh giá, câu hỏi, bài kinh nghiệm'))]
    return [SVC, 'Model'], it


# ------------------------------------------------------------------ Controller: làn 0 Controller, 1 Service, 2 View
def ctl_flow(name):
    C, S, V = 0, 1, 2
    sc = lambda args: f'«call» {CODE[("S", name)]} {SVC}.{name}({args})'
    if name == 'moTraCuu':
        it = [(C, A('Nhận yêu cầu mở tra cứu')), (S, A(sc(''))),
              (V, R('Trả View: hienThiTieuChi(dsDiemDen, dsLoaiThongTin)'))]
    elif name == 'traCuu':
        it = [(C, A('Nhận tieuChi từ TraCuuThongTinViewModel')), (S, A(sc('tieuChi'))),
              (C, If('kết quả không có lỗi', 'kết quả là lỗi UC01-E1', [], [R('Trả View: baoLoi(tieuChiSai)')])),
              (C, If('danh sách kết quả có phần tử', 'danh sách kết quả rỗng', [], [R('Trả View: thongBaoKhongCoKetQua()')])),
              (V, R('Trả View: hienThiKetQua(dsKetQua, banDo)'))]
    elif name == 'timGanViTri':
        it = [(C, A('Nhận viTri từ TraCuuThongTinViewModel')), (S, A(sc('viTri'))),
              (V, R('Trả View: hienThiKetQua(dsGanViTri, banDo)'))]
    else:
        it = [(C, A('Nhận loai, ma từ đường dẫn')), (S, A(sc('loai, ma'))),
              (C, If('kết quả không có lỗi', 'kết quả là lỗi UC01-E2', [], [R('Trả View: thongBaoKhongConHienThi()')])),
              (V, R('Trả View: hienThiChiTiet(chiTiet, dsDanhGia, dsCauHoi, dsKinhNghiem)'))]
    return [CTL, SVC, VIEW], it


CTLINFO = {
    'moTraCuu': ('moTraCuu(): ActionResult', 'Nhận yêu cầu mở chức năng tra cứu, lấy dữ liệu tiêu chí từ Service và trả trang tra cứu (SUC bước 1–2).',
                 'Không có', 'Trang tra cứu hiển thị ô từ khóa, danh sách điểm đến, danh sách loại thông tin (hienThiTieuChi).'),
    'traCuu': ('traCuu(tieuChi: TieuChiTraCuu): ActionResult', 'Nhận tiêu chí khách gửi, gọi Service tìm và trả trang kết quả hoặc thông báo (SUC bước 3–5; E1, A2).',
               'tieuChi: TieuChiTraCuu (tuKhoa, diemDen, loai) từ TraCuuThongTinViewModel',
               'Trang kết quả (hienThiKetQua); báo lỗi tại tiêu chí sai (E1); thông báo không có kết quả (A2).'),
    'timGanViTri': ('timGanViTri(viTri: ToaDo): ActionResult', 'Nhận vị trí khách chọn trên bản đồ, gọi Service tìm nơi gần và trả trang kết quả (luồng A1).',
                    'viTri: ToaDo từ TraCuuThongTinViewModel', 'Trang kết quả các nơi gần vị trí kèm bản đồ (hienThiKetQua).'),
    'xemChiTiet': ('xemChiTiet(loai: String, ma: Ma): ActionResult', 'Nhận mục khách chọn, gọi Service lấy chi tiết và trả trang chi tiết (SUC bước 6–7; E2).',
                   'loai: String; ma: Ma lấy từ đường dẫn', 'Trang chi tiết (hienThiChiTiet); thông báo mục không còn hiển thị (E2).'),
}


def build():
    out = []
    for key in ORDER:
        kind, k = key
        if kind == 'M':
            u = MBYSO[k]
            lanes, items = model_flow(u)
            meth = u['sig'].split('(')[0]
            mod = 'private' if u['lop'] == SVC else 'public static'
            out.append(dict(ma=CODE[key], so=k, lop=u['lop'], ten=meth, sig=u['sig'], mod=mod, purpose=u['muc_dich'],
                            vao=u['vao'], ra=u['ra'], lanes=lanes, items=items))
        elif kind == 'S':
            u = SBYNAME[k]
            lanes, items = svc_flow(k)
            out.append(dict(ma=CODE[key], lop=SVC, ten=k, sig=u['sig'], mod='public (ITraCuuThongTinService)', purpose=u['muc_dich'],
                            vao=u['vao'], ra=u['ra'], lanes=lanes, items=items))
        else:
            sig, pur, vao, ra = CTLINFO[k]
            lanes, items = ctl_flow(k)
            out.append(dict(ma=CODE[key], lop=CTL, ten=k, sig=sig, mod='public', purpose=pur, vao=vao, ra=ra, lanes=lanes, items=items))
    return out
