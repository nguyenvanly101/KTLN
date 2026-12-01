"""Thuật toán của 239 unit dưới dạng cây (activity.py). Bảng đặc tả (mục Thuật toán) và activity diagram
cùng sinh từ đây nên luôn khớp nhau. Khóa là Lớp.hàm như trên sequence diagram."""
from activity import A, R, If, Loop

HIEN = '“Hiển thị”'


# ------------------------------------------------------------------ mẫu dùng chung
import re as _re
_LOP = None


def found(read):
    """Câu hỏi của nút quyết định sau bước đọc: có bản ghi nào thỏa điều kiện đọc không."""
    E = ent(read)
    if ' theo ' in read:
        return f'Có {E} với ' + read.split(' theo ', 1)[1].split(' kèm ')[0]
    return f'Có bản ghi {E} thỏa điều kiện đọc'


def ent(read):
    """Tên lớp thực thể đầu tiên xuất hiện trong câu đọc dữ liệu."""
    for w in _re.findall(r'[A-Z][a-z]+(?:[A-Z][a-z]*)+', read):
        if w not in ('MaDiaDiem', 'MaDichVu', 'MaCoSo', 'MaYeuCau', 'MaKeHoach', 'MaNguoiGui', 'MaLuotGui', 'TrangThai',
                     'ViDo', 'KinhDo', 'GiaThamKhao', 'MaCauHoi', 'MaBaoSai', 'MaBan', 'MaHoSo', 'MaDeNghi', 'MaTaiKhoan',
                     'TenDiaDiem', 'MaMuc', 'MaLuaChon', 'MaTinhHuong', 'MaNhaCungCap', 'MaChuKeHoach', 'TrangThaiCongBo'):
            return w
    return 'cần đọc'

def P(*ps):
    return [A('Nhận tham số ' + ', '.join(ps))] if ps else []


def VALID(inp, *rules):
    """Hàm kiểm tra dữ liệu nhập: mỗi quy tắc một nút quyết định, vi phạm thì ghi vào loi."""
    st = P(inp) + [A('loi ← danh sách rỗng')]
    for f, r in rules:
        st.append(If(r, f'không thỏa “{r}”', [], [A(f'Thêm {f} vào loi')]))
    st.append(If('Danh sách loi rỗng', 'loi có phần tử', [R('Trả đúng')], [R('Trả sai kèm loi')]))
    return st


def ONE(ps, read, ret, *checks, miss='Trả rỗng'):
    """Đọc một bản ghi; không tìm thấy hoặc không qua điều kiện thì trả rỗng."""
    inner = [R(ret)]
    for yes, no in reversed(checks):
        inner = [If(yes, no, inner, [R(miss)])]
    return P(*ps) + [A(read), If(found(read), 'không tìm thấy', inner, [R(miss)])]


def LIST(ps, read, *extra, ret='Trả danh sách (rỗng khi không có bản ghi)'):
    return P(*ps) + [A(read)] + [A(e) for e in extra] + [R(ret)]


def CHECK(ps, read, yes, no):
    """Đọc rồi so điều kiện; không có bản ghi cũng trả sai."""
    return P(*ps) + [A(read), If(found(read), 'không tìm thấy', [If(yes, no, [R('Trả đúng')], [R('Trả sai')])], [R('Trả sai')])]


def LOADED(read, yes, no, ps=()):
    """Kiểm tra trên đối tượng đã được hàm điều phối nạp."""
    return P(*ps) + [A(read), If(yes, no, [R('Trả đúng')], [R('Trả sai')])]


def NOTEXIST(ps, read, yes=None, no=None, exists_true=False):
    """Đọc bản ghi theo điều kiện; điều kiện quyết định là có bản ghi hay không."""
    r = [R('Trả đúng')], [R('Trả sai')]
    if not exists_true:
        r = r[::-1]
    return P(*ps) + [A(read), If(f'Có bản ghi {ent(read)} thỏa điều kiện vừa đọc', 'không có bản ghi', r[0], r[1])]


def SUB(E):
    return P('nguoiGui', 'maLuotGui') + [
        A(f'Đọc {E} có MaNguoiGui = nguoiGui và MaLuotGui = maLuotGui'),
        If(f'Có {E} cùng nguoiGui, maLuotGui', 'không tìm thấy', [R(f'Trả {E} đã ghi ở lần gửi trước')], [R('Trả rỗng')])]


def COUNT(E, window, extra=None):
    st = P('maNguoiGui') + [A(f'moc ← thời điểm hiện tại − {window}'),
                            A(f'Đếm {E} có MaNguoiGui = maNguoiGui và ThoiDiemGui > moc')]
    if extra:
        st += [A(extra), A('Cộng hai số đếm')]
    return st + [R('Trả số đếm')]


def CREATE(ps, E, gan, macdinh=None, loop=None, ret=True):
    st = P(*ps) + [A(f'Tạo đối tượng {E} mới'), A(f'Gán {gan}')]
    if macdinh:
        st.append(A(f'Gán {macdinh}'))
    if loop:
        st.append(loop)
    st.append(A(f'Thêm {E} vào giao dịch của hàm điều phối'))
    if ret:
        st.append(R(f'Trả {E} vừa tạo'))
    return st


def EACH(guard, done, *body):
    return Loop(guard, done, list(body))


def UPDATE(ps, set_, where=None, pb=None, ret='Trả số dòng được ghi'):
    """Ghi có điều kiện bằng một câu UPDATE (4.6, M1/M2); 0 dòng nghĩa là điều kiện không còn đúng."""
    st = P(*ps) + [A(f'Đặt {set_}')]
    if where:
        st.append(A(f'Thêm điều kiện ghi: {where}'))
    if pb == 'opt':
        st.append(If('phienBan có giá trị', 'phienBan rỗng', [A('Thêm điều kiện PhienBan = phienBan')], []))
    elif pb == 'req':
        st.append(A('Thêm điều kiện PhienBan = phienBan'))
    st.append(A('Thực hiện câu UPDATE'))
    if ret:
        st.append(R(ret))
    return st


def SETOBJ(ps, *sets):
    return P(*ps) + [A(s) for s in sets] + [A('Ghi thay đổi cùng giao dịch của hàm điều phối')]


def OWNER(ps, E, key, via):
    """Kiểm tra quyền sở hữu của nhà cung cấp (mức 3, 4.5)."""
    return P(*ps) + [
        A(f'Đọc {E} theo {key}, lấy mã nhà cung cấp sở hữu{via}'),
        If(f'Có bản ghi {E}', 'không tìm thấy', [
            A('Đọc NhaCungCapDichVu có MaTaiKhoan = maTaiKhoan'),
            If(f'Mã nhà cung cấp của {E} = MaNhaCungCap của maTaiKhoan', 'khác nhà cung cấp', [R('Trả đúng')], [R('Trả sai')])],
           [R('Trả sai')])]


ALGO = {}
DATA = {}   # sửa mục Dữ liệu ghi sai ở bản trước

# ------------------------------------------------------------------ UC01
ALGO['DiaDiemDuLich.layDanhSachDiemDen'] = LIST((), 'Đọc tất cả DiaDiemDuLich', 'Sắp theo TenDiaDiem tăng dần')
ALGO['TraCuuThongTinService.layLoaiThongTin'] = [A('dsLoai ← danh mục cố định: Địa điểm, Cơ sở, Dịch vụ'), R('Trả dsLoai')]
ALGO['TraCuuThongTinService.kiemTraTieuChi'] = VALID('tieuChi',
    ('tieuChi', 'tieuChi có ít nhất một trong tuKhoa, diemDen, loai'),
    ('tuKhoa', 'tuKhoa dài tối đa 200 ký tự'),
    ('loai', 'loai thuộc {rỗng, Địa điểm, Cơ sở, Dịch vụ}'))
ALGO['DiaDiemDuLich.timTheoTieuChi'] = P('tieuChi') + [
    A('Lập truy vấn DiaDiemDuLich'),
    If('có tuKhoa', 'không có tuKhoa', [A('Lọc TenDiaDiem hoặc MoTa chứa tuKhoa')], []),
    If('có diemDen', 'không có diemDen', [A('Lọc KhuVuc = diemDen')], []),
    A('Thực hiện truy vấn, sắp theo TenDiaDiem'),
    R('Trả danh sách (rỗng khi không có bản ghi)')]
ALGO['CoSoDichVu.timDaCongBo'] = P('tieuChi') + [
    A('Lập truy vấn CoSoDichVu có TrangThai = “Đã công bố”'),
    If('có tuKhoa', 'không có tuKhoa', [A('Lọc TenCoSo chứa tuKhoa')], []),
    If('có diemDen', 'không có diemDen', [A('Lọc KhuVuc = diemDen')], []),
    A('Thực hiện truy vấn'),
    R('Trả danh sách (rỗng khi không có bản ghi)')]
ALGO['NhaCungCapDichVu.locDangHoatDong'] = P('dsMaNCC') + [
    If('dsMaNCC có phần tử', 'dsMaNCC rỗng', [
        A('Đọc NhaCungCapDichVu có MaNhaCungCap ∈ dsMaNCC, TrangThaiXacMinh = “Đã xác minh” và TrangThaiQuyenHoatDong = “Đang hoạt động”'),
        R('Trả danh sách đọc được')], [R('Trả danh sách rỗng')])]
ALGO['DichVuDuLich.timDaCongBo'] = P('tieuChi') + [
    A('Lập truy vấn DichVuDuLich có TrangThaiCongBo = “Đã công bố”'),
    If('có tuKhoa', 'không có tuKhoa', [A('Lọc TenDichVu chứa tuKhoa')], []),
    If('có diemDen', 'không có diemDen', [A('Lọc KhuVucPhucVu = diemDen')], []),
    A('Thực hiện truy vấn'),
    R('Trả danh sách (rỗng khi không có bản ghi)')]
ALGO['DiaDiemDuLich.layChiTiet'] = ONE(('ma',), 'Đọc DiaDiemDuLich theo MaDiaDiem = ma', 'Trả DiaDiemDuLich')
ALGO['CoSoDichVu.layChiTiet'] = ONE(('ma',), 'Đọc CoSoDichVu theo MaCoSo = ma', 'Trả CoSoDichVu',
                                    ('TrangThai = “Đã công bố”', 'chưa công bố'))
ALGO['DichVuDuLich.layChiTiet'] = ONE(('ma',), 'Đọc DichVuDuLich theo MaDichVu = ma', 'Trả DichVuDuLich',
                                      ('TrangThaiCongBo = “Đã công bố”', 'chưa công bố'))
ALGO['DanhGiaDichVu.layDanhGiaHienThi'] = LIST(('ma',), f'Đọc DanhGiaDichVu nối YeuCauDatDichVu có MaDichVu = ma và TrangThai = {HIEN}', 'Sắp theo thời điểm tạo giảm dần')
ALGO['CauHoi.layTheoMuc'] = LIST(('ma',), f'Đọc CauHoi có MaMuc = ma và TrangThai = {HIEN}', 'Sắp theo ThoiDiemTao giảm dần')
ALGO['BaiKinhNghiem.layTheoMuc'] = LIST(('ma',), f'Đọc BaiKinhNghiem có MaMuc = ma và TrangThai = {HIEN}', 'Sắp theo thời điểm đăng giảm dần')
ALGO['DiaDiemDuLich.timGanViTri'] = P('viTri', 'loaiCanTim') + [
    A('Đọc DiaDiemDuLich có khoảng cách từ (ViDo, KinhDo) tới viTri ≤ 10 km'),
    If('loaiCanTim có giá trị', 'loaiCanTim rỗng', [A('Lọc LoaiDiaDiem = loaiCanTim')], []),
    A('Sắp theo khoảng cách tăng dần'),
    R('Trả danh sách (rỗng khi không có bản ghi)')]
ALGO['CoSoDichVu.timGanViTri'] = LIST(('viTri',), 'Đọc CoSoDichVu có TrangThai = “Đã công bố” và khoảng cách từ (ViDo, KinhDo) tới viTri ≤ 10 km',
                                      'Sắp theo khoảng cách tăng dần')

# ------------------------------------------------------------------ UC02
ALGO['LuaChonDaLuu.kiemTraDaLuu'] = NOTEXIST(('maKhach', 'loai', 'ma'),
    'Đọc LuaChonDaLuu có MaNguoiLuu = maKhach, LoaiMuc = loai, MaMuc = ma', 'chưa lưu', 'đã lưu')
ALGO['LuaChonDaLuu.taoLuaChon'] = CREATE(('maKhach', 'loai', 'ma', 'tenMuc'), 'LuaChonDaLuu',
    'MaNguoiLuu = maKhach, LoaiMuc = loai, MaMuc = ma, TenMuc = tenMuc', 'ThoiDiemLuu = thời điểm hiện tại')
ALGO['LuaChonDaLuu.layTheoKhach'] = LIST(('maKhach',), 'Đọc LuaChonDaLuu có MaNguoiLuu = maKhach', 'Sắp theo ThoiDiemLuu giảm dần')
ALGO['TuyenDuong.layTheoKhach'] = LIST(('maKhach',), 'Đọc TuyenDuong có MaKhach = maKhach kèm DiemTuyenDuong', 'Sắp điểm của mỗi tuyến theo ThuTu')
ALGO['DiaDiemDuLich.layTomTat'] = P('dsMaDiaDiem') + [
    If('dsMaDiaDiem có phần tử', 'dsMaDiaDiem rỗng',
       [A('Đọc TenDiaDiem, KhuVuc của DiaDiemDuLich có MaDiaDiem ∈ dsMaDiaDiem'), R('Trả danh sách đọc được')],
       [R('Trả danh sách rỗng')])]
ALGO['DichVuDuLich.layTomTat'] = P('dsMaDichVu') + [
    If('dsMaDichVu có phần tử', 'dsMaDichVu rỗng',
       [A('Đọc TenDichVu, GiaThamKhao của DichVuDuLich có MaDichVu ∈ dsMaDichVu'), R('Trả danh sách đọc được')],
       [R('Trả danh sách rỗng')])]
ALGO['DiaDiemDuLich.layThongTinSoSanh'] = LIST(('dsMaDiaDiem',), 'Đọc tên, loại, khu vực, địa chỉ của DiaDiemDuLich có MaDiaDiem ∈ dsMaDiaDiem',
                                               'Giữ thứ tự như dsMaDiaDiem', ret='Trả danh sách để so sánh')
ALGO['DichVuDuLich.layThongTinSoSanh'] = LIST(('dsMaDichVu',), 'Đọc giá, thời gian, điều kiện phục vụ của DichVuDuLich có MaDichVu ∈ dsMaDichVu',
                                              'Giữ thứ tự như dsMaDichVu', ret='Trả danh sách để so sánh')
ALGO['TuyenDuong.taoTuyen'] = CREATE(('maKhach', 'ten', 'dsDiem', 'phuongTien'), 'TuyenDuong',
    'TenTuyen = ten, PhuongTien = phuongTien, MaKhach = maKhach', 'thuTu ← 1',
    loop=EACH('còn điểm trong dsDiem', 'hết điểm',
              A('Tạo DiemTuyenDuong(ThuTu = thuTu, ViDo, KinhDo) gắn vào tuyến'), A('thuTu ← thuTu + 1')))
ALGO['LuaChonDaLuu.layLuaChon'] = ONE(('maLuaChon',), 'Đọc LuaChonDaLuu theo MaLuaChon = maLuaChon', 'Trả LuaChonDaLuu (LoaiMuc, MaMuc)')
ALGO['LuaChonDaLuu.xoa'] = [A('Lấy LuaChonDaLuu đã nạp'), A('Đánh dấu xóa đối tượng'),
                           A('Ghi thay đổi cùng giao dịch của hàm điều phối')]

# ------------------------------------------------------------------ UC03
ALGO['HoiDapService.kiemTraNoiDung'] = VALID('noiDung', ('noiDung', 'noiDung sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự'))
ALGO['CauHoi.taoCauHoi'] = CREATE(('maKhach', 'maMuc', 'noiDung'), 'CauHoi',
    'MaKhach = maKhach, MaMuc = maMuc, NoiDung = noiDung', f'TrangThai = {HIEN}, ThoiDiemTao = thời điểm hiện tại')
ALGO['TraLoi.layTheoCauHoi'] = LIST(('maCauHoi',), 'Đọc TraLoi có MaCauHoi = maCauHoi', 'Sắp theo ThoiDiemTao tăng dần')
ALGO['BaiKinhNghiem.taoBai'] = CREATE(('maKhach', 'maMuc', 'baiViet'), 'BaiKinhNghiem',
    'TieuDe, NoiDung, NgayDi từ baiViet; MaMuc = maMuc, MaKhach = maKhach', f'TrangThai = {HIEN}')
ALGO['CauHoi.layCauHoi'] = ONE(('maCauHoi',), 'Đọc CauHoi theo MaCauHoi = maCauHoi', 'Trả CauHoi', (f'TrangThai = {HIEN}', 'đã ẩn'))
ALGO['CoSoDichVu.kiemTraChuCoSo'] = OWNER(('maCoSo', 'maTaiKhoan'), 'CoSoDichVu', 'MaCoSo = maCoSo', ' (MaNhaCungCap)')
DATA['CoSoDichVu.kiemTraChuCoSo'] = 'Đọc CoSoDichVu (MaCoSo, MaNhaCungCap), NhaCungCapDichVu (MaTaiKhoan).'
ALGO['NhaCungCapDichVu.kiemTraQuyenHoatDong'] = [
    A('Lấy TrangThaiXacMinh, TrangThaiQuyenHoatDong của NhaCungCapDichVu đã nạp'),
    If('TrangThaiXacMinh = “Đã xác minh”', 'chưa xác minh', [
        If('TrangThaiQuyenHoatDong = “Đang hoạt động”', 'bị tạm ngừng hoặc thu hồi', [R('Trả đúng')], [R('Trả sai')])],
       [R('Trả sai')])]
ALGO['TraLoi.taoTraLoi'] = CREATE(('maCauHoi', 'maNguoiTraLoi', 'noiDung'), 'TraLoi',
    'MaCauHoi = maCauHoi, MaNguoiTraLoi = maNguoiTraLoi, NoiDung = noiDung', 'LaHuuIch = 0, ThoiDiemTao = thời điểm hiện tại')
ALGO['ThongBao.taoThongBao'] = CREATE(('nguoiNhan', 'noiDung'), 'ThongBao',
    'MaNguoiNhan = nguoiNhan, NoiDung = noiDung', 'DaDoc = 0, ThoiDiemTao = thời điểm hiện tại')

# ------------------------------------------------------------------ UC04
ALGO['BaoSaiService.layDanhSachMuc'] = P('loai') + [
    If('loai = “cơ sở”', 'loai = địa điểm', [A('dsMuc ← tên, địa chỉ, giờ mở cửa, số điện thoại, tiện ích')],
       [A('dsMuc ← tên, địa chỉ, mô tả, vị trí')]), R('Trả dsMuc')]
ALGO['BaoSaiService.kiemTraMoTa'] = VALID('moTa', ('moTa', 'moTa sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự'))
ALGO['BaoSaiCoSo.timTheoLuotGui'] = SUB('BaoSaiCoSo')
ALGO['BaoSaiCoSo.demGuiGanDay'] = COUNT('BaoSaiCoSo', '1 giờ', 'Đếm BaoSaiThongTinChung cùng điều kiện')
ALGO['CoSoDichVu.kiemTraDangCongBo'] = LOADED('Lấy TrangThai của CoSoDichVu đã nạp', 'TrangThai = “Đã công bố”', 'khác “Đã công bố”')
ALGO['BaoSaiCoSo.kiemTraTrung'] = NOTEXIST(('maKhach', 'maCoSo', 'muc'),
    'Đọc BaoSaiCoSo có MaNguoiBao = maKhach, MaCoSo = maCoSo, MucThongTin = muc, TrangThai = “Chờ xử lý”',
    'không có báo sai đang chờ', 'đã có báo sai đang chờ')
ALGO['BaoSaiCoSo.taoBaoSai'] = CREATE(('maKhach', 'maCoSo', 'muc', 'moTa'), 'BaoSaiCoSo',
    'MaNguoiBao = maKhach, MaCoSo = maCoSo, MucThongTin = muc, NoiDung = moTa, MaLuotGui',
    'TrangThai = “Chờ xử lý”, ThoiDiemGui = thời điểm hiện tại')
ALGO['BaoSaiThongTinChung.timTheoLuotGui'] = SUB('BaoSaiThongTinChung')
ALGO['BaoSaiThongTinChung.demGuiGanDay'] = COUNT('BaoSaiThongTinChung', '1 giờ')
ALGO['BaoSaiThongTinChung.taoBaoSai'] = CREATE(('maKhach', 'maMuc', 'muc', 'moTa'), 'BaoSaiThongTinChung',
    'MaNguoiBao = maKhach, MaDiaDiem = maMuc, Loai = muc, NoiDung = moTa, MaLuotGui',
    'TrangThai = “Chờ xử lý”, ThoiDiemGui = thời điểm hiện tại')
ALGO['BaoSaiCoSo.layChiTiet'] = ONE(('maBaoSai',), 'Đọc BaoSaiCoSo theo MaBaoSai = maBaoSai', 'Trả BaoSaiCoSo (MucThongTin, NoiDung, MaCoSo)')
ALGO['CoSoDichVu.layThongTinHienTai'] = ONE(('maCoSo',), 'Đọc CoSoDichVu theo MaCoSo = maCoSo', 'Trả CoSoDichVu (giá trị hiện tại, PhienBanNoiDung)')
ALGO['CoSoDichVu.capNhatThongTin'] = UPDATE(('giaTriMoi', 'phienBan'), 'cột ứng với mục bị báo sai = giaTriMoi, PhienBanNoiDung + 1',
                                            'MaCoSo của đối tượng đã nạp và PhienBanNoiDung = phienBan')
ALGO['BaoSaiCoSo.capNhatKetQua'] = UPDATE(('ketQua', 'phanHoi'), 'TrangThai = ketQua, PhanHoi = phanHoi', 'TrangThai = “Chờ xử lý” (M2)')
ALGO['BaoSaiThongTinChung.layChiTiet'] = ONE(('maBaoSai',), 'Đọc BaoSaiThongTinChung theo MaBaoSai = maBaoSai', 'Trả BaoSaiThongTinChung (Loai, NoiDung, MaDiaDiem)')
ALGO['DiaDiemDuLich.layThongTinHienTai'] = ONE(('maMuc',), 'Đọc DiaDiemDuLich theo MaDiaDiem = maMuc', 'Trả DiaDiemDuLich')
ALGO['BaoSaiService.kiemTraPhanHoi'] = VALID('phanHoi', ('phanHoi', 'phanHoi sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự'))
ALGO['DiaDiemDuLich.capNhatThongTin'] = SETOBJ(('maMuc', 'giaTriMoi'), 'Đọc DiaDiemDuLich theo MaDiaDiem = maMuc',
                                               'Đặt cột ứng với mục bị báo sai = giaTriMoi')
ALGO['BaoSaiThongTinChung.capNhatKetQua'] = UPDATE(('ketQua', 'phanHoi'), 'TrangThai = ketQua, PhanHoi = phanHoi', 'TrangThai = “Chờ xử lý” (M2)')

# ------------------------------------------------------------------ UC05
ALGO['LapKeHoachService.kiemTraHopLe'] = VALID('thongTin',
    ('ten', 'ten có giá trị'), ('noiDen', 'noiDen có giá trị'), ('ngayKT', 'ngayKT ≥ ngayBD'), ('nganSach', 'nganSach ≥ 0 khi có nhập'))
ALGO['KeHoachChuyenDi.taoKeHoach'] = CREATE(('maKhach', 'thongTin', 'trangThaiMoi'), 'KeHoachChuyenDi',
    'TenKeHoach, NoiDen, NgayBatDau, NgayKetThuc, NganSachDuKien từ thongTin; MaChuKeHoach = maKhach',
    'TrangThai = trangThaiMoi, PhienBan = 1')
ALGO['KeHoachChuyenDi.kiemTraChuChuyen'] = LOADED('Lấy MaChuKeHoach của KeHoachChuyenDi đã nạp', 'MaChuKeHoach = maKhach', 'khác maKhach', ('maKhach',))
ALGO['DiaDiemDuLich.layViTri'] = ONE(('maDiaDiem',), 'Đọc ViDo, KinhDo của DiaDiemDuLich theo MaDiaDiem = maDiaDiem', 'Trả ToaDo(ViDo, KinhDo)')
ALGO['DichVuDuLich.layGiaThamKhao'] = ONE(('maDichVu',), 'Đọc GiaThamKhao của DichVuDuLich theo MaDichVu = maDichVu', 'Trả GiaThamKhao')
ALGO['KeHoachChuyenDi.kiemTraTrongKhoangNgay'] = LOADED('Lấy NgayBatDau, NgayKetThuc của KeHoachChuyenDi đã nạp',
                                                       'NgayBatDau ≤ ngay ≤ NgayKetThuc', 'ngoài khoảng ngày', ('ngay',))
ALGO['HoatDongLichTrinh.taoHoatDong'] = CREATE(('maKeHoach', 'hoatDong'), 'HoatDongLichTrinh',
    'Ngay, Gio, ThuTu, NoiDung, ChiPhiDuKien, MaDiaDiem, MaDichVu từ hoatDong; MaKeHoach = maKeHoach',
    'TrangThai = “Chưa thực hiện”, PhienBan = 1')
ALGO['HoatDongLichTrinh.kiemTraTrungGio'] = P('maKeHoach', 'ngay') + [
    A('Đọc HoatDongLichTrinh có MaKeHoach = maKeHoach, Ngay = ngay'),
    If('Có hai hoạt động trùng Gio', 'không trùng giờ', [R('Trả đúng (để hàm điều phối cảnh báo)')], [R('Trả sai')])]
ALGO['KeHoachChuyenDi.kiemTraNganSach'] = [
    A('Lấy NganSachDuKien của KeHoachChuyenDi đã nạp'),
    If('có NganSachDuKien', 'không nhập ngân sách', [
        A('tong ← tổng ChiPhiDuKien của các hoạt động'),
        If('tong > NganSachDuKien', 'trong ngân sách', [R('Trả đúng (để hàm điều phối cảnh báo)')], [R('Trả sai')])],
       [R('Trả sai')])]
ALGO['MucChuanBi.taoMuc'] = CREATE(('maKeHoach', 'muc'), 'MucChuanBi',
    'NoiDung, Nhom, HanHoanThanh từ muc; MaKeHoach = maKeHoach', 'DaHoanThanh = 0')
ALGO['GhiChuNgay.luu'] = P('maKeHoach', 'ngay', 'noiDung') + [
    A('Đọc GhiChuNgay có MaKeHoach = maKeHoach, NgayThu = ngay'),
    If('Có bản ghi GhiChuNgay của ngày này', 'chưa có ghi chú', [A('Đặt NoiDung = noiDung')],
       [A('Tạo GhiChuNgay(MaKeHoach, NgayThu = ngay, NoiDung = noiDung)')]),
    A('Ghi thay đổi cùng giao dịch của hàm điều phối')]
ALGO['KeHoachChuyenDi.capNhatTrangThai'] = UPDATE(('trangThai', 'phienBan'), 'TrangThai = trangThai, PhienBan = PhienBan + 1',
                                                  'MaKeHoach của đối tượng đã nạp', pb='opt')
ALGO['ChiaSeChuyenDi.taoChiaSe'] = CREATE(('maKeHoach', 'maTruyCap', 'hanDung', 'phamVi'), 'ChiaSeChuyenDi',
    'MaKeHoach = maKeHoach, MaTruyCap = maTruyCap, HanSuDung = hanDung', 'DaThuHoi = 0',
    loop=If('phamVi có chia sẻ ngân sách', 'không gồm ngân sách', [A('ChiaSeNganSach = 1')], [A('ChiaSeNganSach = 0')]))
ALGO['HoatDongLichTrinh.capNhat'] = UPDATE(('thayDoi', 'phienBan'), 'các trường có trong thayDoi, PhienBan = PhienBan + 1',
                                           'MaHoatDong của đối tượng đã nạp', pb='opt')

# ------------------------------------------------------------------ UC06
ALGO['KetBan.layDanhSachBan'] = LIST(('maKhach',), 'Đọc KetBan có maKhach là MaNguoiNho hoặc MaNguoiLon và TrangThai = “Là bạn bè”',
                                     'Lấy người còn lại của mỗi cặp')
ALGO['CuocTroChuyen.layNguoiDaTroChuyen'] = LIST(('maKhach',), 'Đọc CuocTroChuyen hai người có maKhach là thành viên',
                                                 'Lấy người còn lại của mỗi cuộc')
ALGO['KeHoachChuyenDi.kiemTraChuaKetThuc'] = [
    A('Đọc TienDoChuyenDi của KeHoachChuyenDi đã nạp (kèm khóa ghi)'),
    If('chưa có ThoiDiemKetThuc', 'đã kết thúc', [R('Trả đúng')], [R('Trả sai')])]
ALGO['ThanhVienChuyenDi.kiemTraDaMoi'] = NOTEXIST(('maKeHoach', 'maKhachDuocMoi'),
    'Đọc ThanhVienChuyenDi có MaKeHoach = maKeHoach, MaKhachThamGia = maKhachDuocMoi', 'chưa mời', 'đã mời hoặc đã tham gia')
ALGO['ThanhVienChuyenDi.taoLoiMoi'] = CREATE(('maKeHoach', 'maKhachDuocMoi', 'nguoiMoi'), 'ThanhVienChuyenDi',
    'MaKeHoach = maKeHoach, MaKhachThamGia = maKhachDuocMoi, MaNguoiMoi = nguoiMoi', 'TrangThaiThamGia = “Chờ nhận lời”')
ALGO['ThanhVienChuyenDi.xoa'] = P('maKeHoach', 'maKhach') + [
    A('Đọc ThanhVienChuyenDi có MaKeHoach = maKeHoach, MaKhachThamGia = maKhach'),
    If('Có bản ghi ThanhVienChuyenDi', 'không tìm thấy', [A('Đánh dấu xóa đối tượng'), A('Ghi thay đổi cùng giao dịch của hàm điều phối')], [])]
ALGO['CuocTroChuyen.boKhoiNhomChuyenDi'] = P('maKeHoach', 'maKhach') + [
    A('Đọc CuocTroChuyen loại “Nhóm chuyến đi” của maKeHoach'),
    If('Có CuocTroChuyen nhóm của maKeHoach', 'chưa có nhóm', [A('Xóa ThanhVienCuocTroChuyen có MaTaiKhoan = maKhach khỏi nhóm'),
                                    A('Ghi thay đổi cùng giao dịch của hàm điều phối')], [])]
ALGO['ThanhVienChuyenDi.capNhatTrangThai'] = UPDATE(('trangThaiMoi',), 'TrangThaiThamGia = trangThaiMoi, ThoiDiemThamGia = thời điểm hiện tại',
                                                    'TrangThaiThamGia = “Chờ nhận lời” (M2)')
ALGO['CuocTroChuyen.themVaoNhomChuyenDi'] = P('maKeHoach', 'maKhach') + [
    A('Đọc CuocTroChuyen loại “Nhóm chuyến đi” của maKeHoach'),
    If('Có CuocTroChuyen nhóm của maKeHoach', 'chưa có nhóm', [], [A('Tạo CuocTroChuyen loại “Nhóm chuyến đi” gắn maKeHoach')]),
    A('Tạo ThanhVienCuocTroChuyen(MaTaiKhoan = maKhach) trong nhóm'),
    A('Ghi thay đổi cùng giao dịch của hàm điều phối')]
ALGO['ThanhVienChuyenDi.kiemTraLaThanhVien'] = P('maKeHoach', 'maKhach') + [
    A('Đọc MaChuKeHoach của KeHoachChuyenDi theo maKeHoach'),
    If('MaChuKeHoach = maKhach', 'không phải chủ', [R('Trả đúng')], [
        A('Đọc ThanhVienChuyenDi có MaKeHoach = maKeHoach, MaKhachThamGia = maKhach'),
        If('TrangThaiThamGia = “Đã tham gia”', 'không phải thành viên', [R('Trả đúng')], [R('Trả sai')])])]
ALGO['KeHoachChuyenDi.layKeHoach'] = ONE(('maKeHoach',), 'Đọc KeHoachChuyenDi theo MaKeHoach = maKeHoach kèm HoatDongLichTrinh và thành viên', 'Trả KeHoachChuyenDi')
ALGO['KhoanChiChung.timTheoLuotGui'] = SUB('KhoanChiChung')
ALGO['KhoanChiChung.taoKhoanChi'] = CREATE(('maKeHoach', 'nguoiTra', 'noiDung', 'soTien', 'ngayChi'), 'KhoanChiChung',
    'MaKeHoach = maKeHoach, MaNguoiTra = nguoiTra, NoiDung = noiDung, SoTien = soTien, NgayChi = ngayChi, MaLuotGui', 'ChiaDeu = 1')
ALGO['PhanChiaKhoanChi.taoPhanChia'] = P('maKhoanChi', 'dsNguoiChia', 'soTienMoiNguoi') + [
    EACH('còn người trong dsNguoiChia', 'hết người',
         A('Tạo PhanChiaKhoanChi(MaKhoanChi = maKhoanChi, MaNguoiChiu, SoTien = soTienMoiNguoi)'),
         A('Thêm vào giao dịch của hàm điều phối')),
    R('Trả danh sách PhanChiaKhoanChi vừa tạo')]
ALGO['ThanhVienChuyenDi.xoaLoiMoi'] = P('maKeHoach', 'maKhach') + [
    A('Xóa ThanhVienChuyenDi có MaKeHoach = maKeHoach, MaKhachThamGia = maKhach'),
    A('Thêm điều kiện xóa: TrangThaiThamGia = “Chờ nhận lời” (M2)'),
    A('Thực hiện câu DELETE'), R('Trả số dòng bị xóa')]

# ------------------------------------------------------------------ UC07
ALGO['NhuCauDongHanh.timConHan'] = P('tieuChi', 'homNay') + [
    A(f'Lập truy vấn NhuCauDongHanh có NgayKetThuc ≥ homNay và TrangThaiHienThi = {HIEN}'),
    If('có diemDen', 'không có diemDen', [A('Lọc DiemDen = diemDen')], []),
    A('Thực hiện truy vấn, sắp theo ThoiDiemDang giảm dần'),
    R('Trả danh sách (rỗng khi không có bản ghi)')]
ALGO['NhuCauDongHanh.locTheoPhamVi'] = P('dsBai', 'dsBan') + [
    A('ketQua ← danh sách rỗng'),
    EACH('còn bài trong dsBai', 'hết bài',
         If('PhamViChiaSe = “Công khai”', 'không công khai', [A('Thêm bài vào ketQua')], [
             If('PhamViChiaSe = “Chỉ bạn bè”', 'riêng tư', [
                 If('Người đăng thuộc dsBan', 'không phải bạn', [A('Thêm bài vào ketQua')], [])], [
                 If('Người xem là người đăng', 'người khác', [A('Thêm bài vào ketQua')], [])])])),
    R('Trả ketQua')]
ALGO['KhachDuLich.layThongTinChiaSe'] = P('dsNguoiDang') + [
    A('Đọc KhachDuLich kèm HoSoNguoiDung của các người trong dsNguoiDang'),
    EACH('còn người', 'hết người', A('Giữ tên hiển thị, ảnh; giữ các phần hồ sơ ThongTinChiaSe cho phép')),
    R('Trả danh sách thông tin chia sẻ')]
ALGO['TimBanDongHanhService.kiemTraNoiDung'] = VALID('noiDung', ('noiDung', 'noiDung sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự'))
ALGO['NhuCauDongHanh.kiemTraConHienThi'] = LOADED('Lấy TrangThaiHienThi của NhuCauDongHanh đã nạp', f'TrangThaiHienThi = {HIEN}', 'đã ẩn')
ALGO['DeNghiKetNoiDongHanh.taoBinhLuan'] = CREATE(('maNhuCau', 'nguoiGui', 'noiDung'), 'DeNghiKetNoiDongHanh',
    'MaNhuCau = maNhuCau, MaNguoiGui = nguoiGui, LoiGioiThieu = noiDung', f'TrangThai = {HIEN}, ThoiDiemGui = thời điểm hiện tại')
ALGO['TimBanDongHanhService.kiemTraHopLe'] = VALID('nhuCau',
    ('diemDen', 'diemDen có giá trị'), ('ngayDi', 'ngayDi có giá trị'), ('ngayVe', 'ngayVe có giá trị'),
    ('ngayDi', 'ngayDi ≥ hôm nay'), ('ngayVe', 'ngayVe ≥ ngayDi'),
    ('phamVi', 'phamVi thuộc PhamViChiaSe'))
ALGO['NhuCauDongHanh.taoNhuCau'] = CREATE(('maKhach', 'nhuCau'), 'NhuCauDongHanh',
    'NoiDung, DiemDen, NgayBatDau, NgayKetThuc, HinhThucDi, MongMuonDongHanh, PhamViChiaSe từ nhuCau; MaNguoiDang = maKhach',
    f'TrangThaiHienThi = {HIEN}, ThoiDiemDang = thời điểm hiện tại')
ALGO['DeNghiKetNoiDongHanh.layTheoNhuCau'] = LIST(('maNhuCau',), f'Đọc DeNghiKetNoiDongHanh có MaNhuCau = maNhuCau và TrangThaiHienThi = {HIEN}',
                                                  'Sắp theo ThoiDiemGui tăng dần')

# ------------------------------------------------------------------ UC08
ALGO['CoSoDichVu.layNhaCungCap'] = ONE(('maCoSo',), 'Đọc CoSoDichVu theo MaCoSo = maCoSo kèm NhaCungCapDichVu sở hữu', 'Trả MaTaiKhoan của nhà cung cấp')
ALGO['CuocTroChuyen.timHoacTao'] = P('nguoiGui', 'doiTuong') + [
    A('(maNho, maLon) ← sắp hai mã nguoiGui, doiTuong tăng dần'),
    A('Đọc CuocTroChuyen có MaNguoiNho = maNho và MaNguoiLon = maLon'),
    If('Có CuocTroChuyen của cặp (maNho, maLon)', 'chưa có', [], [A('Tạo CuocTroChuyen(maNho, maLon) và hai ThanhVienCuocTroChuyen'),
                                   A('Thêm vào giao dịch (UX_CuocTroChuyen_Cap)')]),
    R('Trả CuocTroChuyen')]
ALGO['TinNhan.layTinGanDay'] = LIST(('maCuoc',), f'Đọc 50 TinNhan mới nhất có MaCuoc = maCuoc và TrangThaiHienThi = {HIEN}',
                                   'Đảo lại theo ThoiDiemGui tăng dần')
ALGO['NhanTinService.kiemTraNoiDung'] = VALID('noiDung', ('noiDung', 'noiDung sau khi bỏ khoảng trắng hai đầu dài 1–1000 ký tự'))
ALGO['TinNhan.timTheoLuotGui'] = SUB('TinNhan')
ALGO['TinNhan.demGuiGanDay'] = COUNT('TinNhan', '1 phút')
ALGO['CuocTroChuyen.kiemTraThanhVien'] = NOTEXIST(('maTaiKhoan',),
    'Đọc ThanhVienCuocTroChuyen có MaCuoc của cuộc đã nạp và MaTaiKhoan = maTaiKhoan', exists_true=True)
ALGO['CuocTroChuyen.kiemTraBiChan'] = [A('Đọc MaNguoiDaChan của CuocTroChuyen đã nạp (kèm khóa ghi)'),
                                       If('MaNguoiDaChan trống', 'đã bị chặn', [R('Trả đúng')], [R('Trả sai')])]
ALGO['TinNhan.taoTin'] = CREATE(('maCuoc', 'nguoiGui', 'noiDung'), 'TinNhan',
    'MaCuoc = maCuoc, MaTaiKhoan = nguoiGui, NoiDung = noiDung, MaLuotGui',
    f'Loai = “Văn bản”, DaXem = 0, TrangThaiHienThi = {HIEN}, ThoiDiemGui = thời điểm hiện tại')
ALGO['CuocTroChuyen.capNhatTinCuoi'] = [A('Lấy ThoiDiemGui của tin vừa tạo'),
    A('Đặt ThoiDiemTinCuoi = ThoiDiemGui'), A('Thêm điều kiện ghi: ThoiDiemTinCuoi hiện có nhỏ hơn hoặc trống (M2)'),
    A('Thực hiện câu UPDATE')]
ALGO['CuocTroChuyen.kiemTraLaNhom'] = LOADED('Lấy loại của CuocTroChuyen đã nạp', 'cuộc trò chuyện nhóm', 'cuộc hai người')
ALGO['CuocTroChuyen.ganNguoiChan'] = SETOBJ(('nguoiChan',), 'Đặt MaNguoiDaChan = nguoiChan cho CuocTroChuyen đã nạp')
ALGO['CuocTroChuyen.danhDauDaXem'] = P('nguoiDoc') + [
    A('Đặt DaXem = 1 cho TinNhan của cuộc đã nạp có DaXem = 0 và người gửi khác nguoiDoc'),
    A('Ghi thay đổi cùng giao dịch của hàm điều phối')]

# ------------------------------------------------------------------ UC09
ALGO['KetBan.kiemTraQuanHe'] = P('nguoiGui', 'nguoiNhan') + [
    If('nguoiGui ≠ nguoiNhan', 'tự kết bạn', [
        A('(maNho, maLon) ← sắp hai mã tăng dần'),
        A('Đọc KetBan có MaNguoiNho = maNho, MaNguoiLon = maLon, TrangThai thuộc {“Chờ”, “Là bạn bè”}'),
        If('Có bản ghi KetBan của cặp này', 'chưa có', [R('Trả sai')], [R('Trả đúng')])],
       [R('Trả sai')])]
ALGO['KetBan.taoLoiMoi'] = CREATE(('nguoiGui', 'nguoiNhan'), 'KetBan',
    'MaNguoiGui = nguoiGui, MaNguoiNhan = nguoiNhan, cặp (MaNguoiNho, MaNguoiLon)', 'TrangThai = “Chờ”, ThoiDiemGui = thời điểm hiện tại')
ALGO['KetBan.layChoChapNhan'] = LIST(('nguoiNhan',), 'Đọc KetBan có MaNguoiNhan = nguoiNhan và TrangThai = “Chờ”', 'Sắp theo ThoiDiemGui giảm dần')
ALGO['KetBan.capNhatTrangThai'] = UPDATE(('trangThaiMoi',), 'TrangThai = trangThaiMoi, ThoiDiemPhanHoi = thời điểm hiện tại', 'TrangThai = “Chờ” (M2)')

# ------------------------------------------------------------------ UC10
ALGO['TaiKhoan.layThongTinDangNhap'] = ONE(('maTaiKhoan',), 'Đọc Email, SoDienThoai của TaiKhoan theo MaTaiKhoan = maTaiKhoan', 'Trả TaiKhoan')
ALGO['KhachDuLich.layHoSo'] = ONE(('maTaiKhoan',), 'Đọc HoSoNguoiDung kèm KhachDuLich của maTaiKhoan', 'Trả KhachDuLich')
ALGO['HoSoCaNhanService.kiemTraHopLe'] = VALID('hoSo',
    ('tenHienThi', 'tenHienThi dài 1–100 ký tự'), ('soDienThoai', 'soDienThoai gồm 10 chữ số khi có nhập'),
    ('gioiThieu', 'gioiThieu dài tối đa 500 ký tự'), ('phamViChiaSe', 'phamViChiaSe thuộc ThongTinChiaSe'))
ALGO['HoSoNguoiDung.kiemTraChuHoSo'] = CHECK(('maHoSo', 'maTaiKhoan'), 'Đọc HoSoNguoiDung theo MaHoSo = maHoSo',
                                             'MaTaiKhoan = maTaiKhoan', 'hồ sơ của người khác')
DATA['HoSoNguoiDung.kiemTraChuHoSo'] = 'Đọc HoSoNguoiDung (MaHoSo, MaTaiKhoan).'
ALGO['KhachDuLich.capNhat'] = P('hoSo') + [
    EACH('Còn trường trong {TenHienThi, GioiThieu, NoiSinhSong, SoThich, ThongTinChiaSe}', 'hết trường',
         If('hoSo có nhập trường này', 'không nhập', [A('Đặt trường đó (TenHienThi, GioiThieu ở HoSoNguoiDung; còn lại ở KhachDuLich)')], [])),
    A('Ghi thay đổi cùng giao dịch của hàm điều phối')]
ALGO['TaiKhoan.capNhatSoDienThoai'] = SETOBJ(('soDienThoai',), 'Đặt SoDienThoai = soDienThoai cho TaiKhoan đã nạp (UX_TaiKhoan_SoDienThoai)')
ALGO['HoSoCaNhanService.kiemTraTep'] = VALID('tep',
    ('loại tệp', 'loại tệp xác định theo chữ ký nội dung là JPG, PNG hoặc WebP'), ('kích thước', 'kích thước tối đa 5 MB'))
GHI_TEP = P('dsTep', 'maHoa') + [
    A('dsKhoa ← danh sách rỗng'),
    EACH('còn tệp chưa ghi', 'đã ghi hết tệp',
         A('Sinh khóa tệp ngẫu nhiên (Guid)'),
         A('MaBam ← SHA-256 của nội dung gốc'),
         If('maHoa = đúng', 'không mã hóa', [A('Mã hóa nội dung bằng AES-256-GCM (nonce 12 byte, thẻ 16 byte)')], []),
         A('Ghi nội dung vào kho tệp dưới tên là khóa tệp'),
         If('Ghi tệp vào kho thành công', 'lỗi ghi', [A('Thêm (khóa tệp, MaBam) vào dsKhoa')],
            [A('Xóa các tệp đã ghi trong lần gọi này'), A('Báo lỗi ghi tệp')])),
    R('Trả dsKhoa')]
ALGO['HoSoCaNhanService.ghiTepVaoKhoTep'] = GHI_TEP
ALGO['KhachDuLich.capNhatAnh'] = P('loaiAnh', 'duongDan') + [
    If('loaiAnh = “ảnh đại diện”', 'ảnh bìa', [A('Đặt bốn cột ảnh đại diện (Ten, Loai, KichThuoc, KhoaTep)')],
       [A('Đặt bốn cột ảnh bìa (Ten, Loai, KichThuoc, KhoaTep)')]),
    A('Ghi thay đổi cùng giao dịch của hàm điều phối')]

# ------------------------------------------------------------------ UC11
ALGO['BaoCaoViPhamService.layDanhSachLyDo'] = P('loai') + [
    A('dsLyDo ← lý do chung: spam, lừa đảo, xúc phạm'),
    If('loai = “tin nhắn”', 'nhu cầu hoặc đề nghị', [A('Thêm lý do: quấy rối')], [A('Thêm lý do: thông tin sai lệch')]),
    R('Trả dsLyDo')]
ALGO['BaoCaoViPham.timTheoLuotGui'] = SUB('BaoCaoViPham')
ALGO['BaoCaoViPham.demGuiGanDay'] = COUNT('BaoCaoViPham', '1 giờ')
ALGO['DeNghiKetNoiDongHanh.kiemTraConHienThi'] = LOADED('Lấy TrangThaiHienThi của DeNghiKetNoiDongHanh đã nạp', f'TrangThaiHienThi = {HIEN}', 'đã ẩn')
ALGO['TinNhan.kiemTraThuocCuoc'] = P('maKhach') + [
    A('Lấy MaCuoc của TinNhan đã nạp'),
    A('Đọc ThanhVienCuocTroChuyen có MaCuoc đó và MaTaiKhoan = maKhach'),
    If('Có bản ghi ThanhVienCuocTroChuyen của maKhach', 'không phải thành viên', [R('Trả đúng')], [R('Trả sai')])]
ALGO['BaoCaoViPham.kiemTraTrung'] = NOTEXIST(('maKhach', 'loai', 'ma'),
    'Đọc BaoCaoViPham có MaNguoiBao = maKhach, LoaiDoiTuong = loai, MaDoiTuong = ma, TrangThai = “Chờ xử lý”',
    'chưa báo cáo', 'đã có báo cáo đang chờ')
ALGO['BaoCaoViPham.taoBaoCao'] = CREATE(('maKhach', 'loai', 'ma', 'lyDo', 'ghiChu'), 'BaoCaoViPham',
    'MaNguoiBao = maKhach, LoaiDoiTuong = loai, MaDoiTuong = ma, LyDo = lyDo, GhiChu = ghiChu, MaLuotGui',
    'TrangThai = “Chờ xử lý”, ThoiDiemGui = thời điểm hiện tại')
ALGO['BaoCaoViPham.layTheoTrangThai'] = LIST(('trangThai',), 'Đọc BaoCaoViPham có TrangThai = trangThai', 'Sắp theo ThoiDiemGui tăng dần')
for _E in ('NhuCauDongHanh', 'DeNghiKetNoiDongHanh', 'TinNhan'):
    ALGO[f'{_E}.anNoiDung'] = SETOBJ((), f'Đặt TrangThaiHienThi = “Ẩn” cho {_E} đã nạp')
ALGO['BaoCaoViPham.capNhatKetQua'] = UPDATE(('ketQua', 'ghiChu'), 'TrangThai = ketQua, GhiChuXuLy = ghiChu, ThoiDiemXuLy = thời điểm hiện tại',
                                            'TrangThai = “Chờ xử lý” (M2)')
ALGO['NhatKyAnToan.ghi'] = P('suKien', 'maTaiKhoan', 'doiTuong', 'ketQua', 'lyDo') + [
    A('Tạo NhatKyAnToan(LoaiSuKien = suKien, MaNguoiThaoTac = maTaiKhoan, đối tượng, KetQua = ketQua, LyDo = lyDo)'),
    A('Gán ThoiDiem = thời điểm hiện tại, DiaChiIP của yêu cầu'),
    A('Thêm vào giao dịch của hàm điều phối (chỉ thêm, không sửa, xóa)')]
ALGO['BaoCaoViPhamService.kiemTraLyDo'] = VALID('lyDo', ('lyDo', 'lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự'))
ALGO['TaiKhoan.capNhatTrangThai'] = UPDATE(('trangThaiMoi', 'lyDo'), 'TrangThai = trangThaiMoi, LyDoNgung = lyDo, ThoiDiemNgung = thời điểm hiện tại',
                                           'TrangThai = “Hoạt động” (M2)', ret=None)
ALGO['PhienDangNhap.huyTheoTaiKhoan'] = SETOBJ(('maTaiKhoan',), 'Đặt TrangThai = “Bị hủy” cho mọi PhienDangNhap “Hoạt động” của maTaiKhoan')
ALGO['BaoCaoViPham.capNhatTrangThai'] = UPDATE(('trangThaiMoi',), 'TrangThai = trangThaiMoi, ThoiDiemXuLy = thời điểm hiện tại',
                                               'TrangThai = “Chờ xử lý” (M2)')

# ------------------------------------------------------------------ UC12
ALGO['TienDoChuyenDi.ghiKhoiHanh'] = P('maKeHoach', 'thoiDiem') + [
    A('Đọc TienDoChuyenDi có MaKeHoach = maKeHoach'),
    If('Chưa có bản ghi TienDoChuyenDi của maKeHoach', 'đã khởi hành', [A('Tạo TienDoChuyenDi(MaKeHoach = maKeHoach, ThoiDiemKhoiHanh = thoiDiem)'),
                                    A('Thêm vào giao dịch (UX_TienDoChuyenDi_KeHoach)')], []),
    A('Ghi thay đổi cùng giao dịch của hàm điều phối')]
ALGO['HoatDongLichTrinh.layTheoNgay'] = LIST(('maKeHoach', 'ngay'), 'Đọc HoatDongLichTrinh có MaKeHoach = maKeHoach và Ngay = ngay', 'Sắp theo Gio, ThuTu')
ALGO['ChuyenDiHomNayService.kiemTraNgayHoatDong'] = P('maHoatDong') + [
    A('Đọc Ngay của HoatDongLichTrinh theo MaHoatDong = maHoatDong'),
    If('Ngay ≤ hôm nay', 'hoạt động của ngày sau', [R('Trả đúng')], [R('Trả sai')])]
ALGO['HoatDongLichTrinh.capNhatTrangThai'] = P('trangThai') + [
    A('Đặt TrangThai = trangThai cho HoatDongLichTrinh đã nạp'),
    If('trangThai = “Đã thực hiện”', 'khác “Đã thực hiện”', [A('HoanThanhLuc ← thời điểm hiện tại, BoQuaLuc ← trống')], [
        If('trangThai = “Bỏ qua”', 'trangThai = “Chưa thực hiện” (hoàn tác)', [A('BoQuaLuc ← thời điểm hiện tại, HoanThanhLuc ← trống')],
           [A('Xóa HoanThanhLuc và BoQuaLuc')])]),
    A('Ghi thay đổi cùng giao dịch của hàm điều phối')]
ALGO['ChuyenDiHomNayService.kiemTraNgayChi'] = VALID('ngayChi', ('ngayChi', 'ngayChi ≤ hôm nay'))
ALGO['KhoanChiChuyenDi.timTheoLuotGui'] = SUB('KhoanChiChuyenDi')
ALGO['KhoanChiChuyenDi.taoKhoanChi'] = CREATE(('maKeHoach', 'khoanChi'), 'KhoanChiChuyenDi',
    'NoiDung, LoaiChi, SoTien, NgayChi, GhiChu từ khoanChi; MaKeHoach = maKeHoach, MaLuotGui')
ALGO['TienDoChuyenDi.ghiKetThuc'] = UPDATE(('maKeHoach', 'thoiDiem'), 'ThoiDiemKetThuc = thoiDiem cho TienDoChuyenDi của maKeHoach',
                                           'ThoiDiemKhoiHanh có giá trị và ThoiDiemKetThuc trống (M2)', ret=None)

# ------------------------------------------------------------------ UC13
ALGO['ThanhVienChuyenDi.kiemTraThuocChuyenDi'] = P('maKeHoach', 'maKhach') + [
    A('Đọc MaChuKeHoach của KeHoachChuyenDi theo maKeHoach'),
    If('MaChuKeHoach = maKhach', 'không phải chủ', [R('Trả đúng')], [
        A('Đọc ThanhVienChuyenDi có MaKeHoach = maKeHoach, MaKhachThamGia = maKhach'),
        If('TrangThaiThamGia = “Đã tham gia”', 'không phải thành viên', [R('Trả đúng')], [R('Trả sai')])])]
ALGO['HoatDongLichTrinh.layTheoKeHoach'] = LIST(('maKeHoach',), 'Đọc HoatDongLichTrinh có MaKeHoach = maKeHoach', 'Sắp theo Ngay, Gio, ThuTu')
ALGO['HoatDongLichTrinh.kiemTraThuocKeHoach'] = P('dsHoatDong', 'maKeHoach') + [
    A('n ← số HoatDongLichTrinh có MaHoatDong ∈ dsHoatDong và MaKeHoach = maKeHoach'),
    If('n = số phần tử của dsHoatDong', 'có hoạt động ngoài kế hoạch', [R('Trả đúng')], [R('Trả sai')])]
ALGO['TinhHuongPhatSinh.taoTinhHuong'] = CREATE(('maKeHoach', 'tinhHuong', 'dsHoatDong'), 'TinhHuongPhatSinh',
    'LoaiTinhHuong, MoTa, ViDo, KinhDo từ tinhHuong; MaKeHoach = maKeHoach', 'TrangThaiXuLy = “Chờ xử lý”, ThoiDiemGhiNhan = thời điểm hiện tại',
    loop=EACH('còn hoạt động trong dsHoatDong', 'hết hoạt động', A('Tạo TinhHuongHoatDong gắn tình huống với hoạt động')))
ALGO['HoatDongLichTrinh.layAnhHuong'] = LIST(('maTinhHuong',), 'Đọc HoatDongLichTrinh nối TinhHuongHoatDong có MaTinhHuong = maTinhHuong', 'Sắp theo Ngay, Gio')
ALGO['YeuCauDatDichVu.layDaDatLienQuan'] = LIST(('maKeHoach',), 'Đọc YeuCauDatDichVu có MaKeHoach = maKeHoach và TrangThai = “Đã xác nhận”', 'Sắp theo NgayBatDau')
ALGO['TinhHuongPhatSinh.layDeGhi'] = ONE(('maTinhHuong',), 'Đọc TinhHuongPhatSinh theo MaTinhHuong = maTinhHuong kèm khóa ghi (M3)', 'Trả TinhHuongPhatSinh')
ALGO['PhuongAnXuLy.boHienHanh'] = SETOBJ(('maTinhHuong',), 'Đặt LaHienHanh = 0 cho PhuongAnXuLy có MaTinhHuong = maTinhHuong và LaHienHanh = 1')
ALGO['PhuongAnXuLy.taoPhuongAn'] = CREATE(('maTinhHuong', 'noiDung', 'laHienHanh'), 'PhuongAnXuLy',
    'MaTinhHuong = maTinhHuong, NoiDung = noiDung, LaHienHanh = laHienHanh', 'ThoiDiemChon = thời điểm hiện tại')
ALGO['TinhHuongPhatSinh.capNhatKetQua'] = UPDATE(('ketQua',), 'TrangThaiXuLy = ketQua cho TinhHuongPhatSinh đã nạp')
ALGO['DiaDiemDuLich.timNoiGiupGan'] = LIST(('viTri', 'dsLoai'), 'Đọc DiaDiemDuLich có LoaiDiaDiem ∈ dsLoai (y tế, công an, cứu hộ)',
                                           'Sắp theo khoảng cách tới viTri tăng dần', 'Giữ 5 nơi gần nhất')

# ------------------------------------------------------------------ UC14
ALGO['QuanLyCoSoService.kiemTraBatBuoc'] = VALID('coSo',
    ('ten', 'ten có giá trị'), ('loaiHinh', 'loaiHinh có giá trị'), ('diaChi', 'diaChi có giá trị'), ('viTri', 'viTri có giá trị'),
    ('viTri', 'viTri nằm trong lãnh thổ Việt Nam'), ('anh', 'anh là JPG, PNG hoặc WebP, tối đa 5 MB'),
    ('bangChung', 'bangChung là PDF, JPG hoặc PNG, tối đa 10 MB'))
ALGO['CoSoDichVu.taoCoSo'] = CREATE(('maNCC', 'coSo', 'trangThaiMoi'), 'CoSoDichVu',
    'thông tin từ coSo; MaNhaCungCap = maNCC', 'TrangThai = trangThaiMoi, PhienBanNoiDung = 1')
ALGO['BanCapNhat.taoBan'] = P('maCoSo', 'noiDung', 'bangChung') + [
    A('Đọc PhienBanNoiDung của đối tượng (cơ sở hoặc dịch vụ)'),
    A('Tạo BanCapNhat(SoPhienBan = PhienBanNoiDung + 1, NoiDungMoi = noiDung, bằng chứng)'),
    A('Gán TrangThaiDuyet = “Chờ duyệt”, ThoiDiemGui = thời điểm hiện tại'),
    A('Thêm BanCapNhat vào giao dịch của hàm điều phối'), R('Trả BanCapNhat vừa tạo')]
ALGO['BanCapNhat.layKetQua'] = LIST(('maCoSo',), 'Đọc BanCapNhat của maCoSo (TrangThaiDuyet, LyDo)', 'Sắp theo ThoiDiemGui giảm dần')
ALGO['BaiDangCoSo.taoBaiDang'] = CREATE(('maCoSo', 'baiDang'), 'BaiDangCoSo',
    'Loai, NoiDung, ảnh từ baiDang; MaCoSo = maCoSo', 'ThoiDiemDang = thời điểm hiện tại')
ALGO['DiaDiemDuLich.layThongTin'] = ONE(('maDiaDiem',), 'Đọc DiaDiemDuLich theo MaDiaDiem = maDiaDiem', 'Trả DiaDiemDuLich')
ALGO['BanCapNhat.capNhatKetQua'] = UPDATE(('ketQua', 'lyDo'), 'TrangThaiDuyet = ketQua, LyDo = lyDo, ThoiDiemDuyet, MaNguoiDuyet',
                                          'TrangThaiDuyet = “Chờ duyệt” (M2)')
ALGO['CoSoDichVu.capNhatVanHanh'] = P('thongTin') + [
    EACH('còn trường trong {GioMoCua, SoDienThoai, TienIch}', 'hết trường',
         If('thongTin có nhập trường này', 'không nhập', [A('Đặt trường tương ứng của CoSoDichVu đã nạp')], [])),
    A('Ghi thay đổi cùng giao dịch (không qua duyệt)')]

# ------------------------------------------------------------------ UC15
ALGO['NhaCungCapDichVu.kiemTraDangHoatDong'] = [
    A('Đọc TrangThaiXacMinh, TrangThaiQuyenHoatDong của NhaCungCapDichVu đã nạp (kèm khóa ghi)'),
    If('TrangThaiXacMinh = “Đã xác minh”', 'chưa xác minh', [
        If('TrangThaiQuyenHoatDong = “Đang hoạt động”', 'không đang hoạt động', [R('Trả đúng')], [R('Trả sai')])],
       [R('Trả sai')])]
ALGO['CoSoDichVu.layTheoNhaCungCap'] = LIST(('maNCC',), 'Đọc CoSoDichVu có MaNhaCungCap = maNCC', 'Sắp theo TenCoSo')
ALGO['QuanLyDichVuService.kiemTraBatBuoc'] = VALID('dichVu',
    ('ten', 'ten có giá trị'), ('loai', 'loai có giá trị'), ('gia', 'gia có giá trị'), ('donVi', 'donVi có giá trị'),
    ('gia', 'gia ≥ 0'), ('dsCoSo', 'dsCoSo có ít nhất một cơ sở'))
ALGO['DichVuDuLich.taoDichVu'] = CREATE(('maNCC', 'dsCoSo', 'trangThaiMoi'), 'DichVuDuLich',
    'thông tin dịch vụ; MaNhaCungCap = maNCC', 'TrangThaiCongBo = trangThaiMoi, TrangThaiTiepNhan = “Đang tiếp nhận”',
    loop=EACH('còn cơ sở trong dsCoSo', 'hết cơ sở', A('Tạo CoSoCungCapDichVu gắn dịch vụ với cơ sở')))
ALGO['DichVuDuLich.kiemTraChuCoSo'] = OWNER(('maDichVu', 'maTaiKhoan'), 'DichVuDuLich', 'MaDichVu = maDichVu', ' (MaNhaCungCap)')
DATA['DichVuDuLich.kiemTraChuCoSo'] = 'Đọc DichVuDuLich (MaDichVu, MaNhaCungCap), NhaCungCapDichVu (MaTaiKhoan).'
ALGO['DichVuDuLich.capNhatVanHanh'] = P('thongTin') + [
    EACH('còn trường trong {GiaThamKhao, ThoiGianPhucVu, TrangThaiTiepNhan}', 'hết trường',
         If('thongTin có nhập trường này', 'không nhập', [A('Đặt trường tương ứng của DichVuDuLich đã nạp')], [])),
    A('Ghi thay đổi cùng giao dịch (không qua duyệt)')]

# ------------------------------------------------------------------ UC16
ALGO['BanCapNhat.layChoDuyet'] = LIST((), 'Đọc BanCapNhat có TrangThaiDuyet = “Chờ duyệt”', 'Sắp theo ThoiDiemGui tăng dần')
ALGO['BanCapNhat.layChiTiet'] = ONE(('maBan',), 'Đọc BanCapNhat theo MaBan = maBan', 'Trả BanCapNhat (NoiDungMoi, bằng chứng, đối tượng)')
ALGO['CoSoDichVu.layBanDangCongBo'] = ONE(('maCoSo',), 'Đọc CoSoDichVu theo MaCoSo = maCoSo', 'Trả nội dung đang công bố và PhienBanNoiDung')
ALGO['DichVuDuLich.layBanDangCongBo'] = ONE(('maDichVu',), 'Đọc DichVuDuLich theo MaDichVu = maDichVu', 'Trả nội dung đang công bố và PhienBanNoiDung')
for _E, _tt in (('CoSoDichVu', 'TrangThai'), ('DichVuDuLich', 'TrangThaiCongBo')):
    ALGO[f'{_E}.apDungBan'] = SETOBJ(('noiDung',), f'Chép noiDung vào các trường của {_E} đã nạp',
                                     f'Đặt {_tt} = “Đã công bố”, PhienBanNoiDung = PhienBanNoiDung + 1')
ALGO['HoSoXacMinhNhaCungCap.kiemTraDangCho'] = P('maNCC') + [
    A('Đọc HoSoXacMinhNhaCungCap mới nhất của maNCC (kèm khóa ghi)'),
    If('Có bản ghi HoSoXacMinhNhaCungCap', 'không có hồ sơ', [If('TrangThaiXuLy = “Chờ xác minh”', 'đã xử lý', [R('Trả đúng')], [R('Trả sai')])], [R('Trả sai')])]
ALGO['QuyetDinhXacMinh.taoQuyetDinh'] = P('maHoSo', 'ketQua', 'lyDo') + [
    A('lan ← số QuyetDinhXacMinh của maHoSo + 1'),
    A('Tạo QuyetDinhXacMinh(MaHoSo = maHoSo, LanXuLy = lan, KetQua = ketQua, LyDo = lyDo)'),
    A('Gán ThoiDiemQuyetDinh = thời điểm hiện tại, MaNguoiRa = người duyệt'),
    A('Thêm QuyetDinhXacMinh vào giao dịch của hàm điều phối'), R('Trả QuyetDinhXacMinh vừa tạo')]
ALGO['HoSoXacMinhNhaCungCap.capNhatTrangThai'] = UPDATE(('trangThaiMoi', 'phienBan'), 'TrangThaiXuLy = trangThaiMoi, PhienBan = PhienBan + 1',
                                                        'TrangThaiXuLy = “Chờ xác minh”', pb='opt')
ALGO['NhaCungCapDichVu.capNhatTrangThaiXacMinh'] = SETOBJ(('trangThai',), 'Đặt TrangThaiXacMinh = trangThai, PhienBan = PhienBan + 1 cho NhaCungCapDichVu đã nạp')
ALGO['XetDuyetService.kiemTraLyDo'] = VALID('lyDo', ('lyDo', 'lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự'))

# ------------------------------------------------------------------ UC17
ALGO['DichVuDuLich.kiemTraDangTiepNhan'] = [
    A('Lấy TrangThaiCongBo, TrangThaiTiepNhan của DichVuDuLich đã nạp'),
    If('TrangThaiCongBo = “Đã công bố”', 'chưa công bố', [
        If('TrangThaiTiepNhan = “Đang tiếp nhận”', 'ngừng tiếp nhận', [
            A('n ← số cơ sở phục vụ có TrangThai = “Đã công bố”'),
            If('n ≥ 1', 'không còn cơ sở phục vụ', [R('Trả đúng')], [R('Trả sai')])], [R('Trả sai')])],
       [R('Trả sai')])]
ALGO['CoSoDichVu.layCoSoPhucVu'] = LIST(('maDichVu',), 'Đọc CoSoDichVu nối DichVuCoSo có MaDichVu = maDichVu và TrangThai = “Đã công bố”', 'Sắp theo TenCoSo')
ALGO['YeuCauDichVuService.tinhThanhTien'] = P('gia', 'soLuong') + [
    If('gia có giá trị', 'gia rỗng', [A('thanhTien ← gia × soLuong'), A('Làm tròn tới đồng'), R('Trả thanhTien')], [R('Trả rỗng')])]
ALGO['YeuCauDichVuService.kiemTraHopLe'] = VALID('yeuCau',
    ('maCoSo', 'maCoSo có giá trị'), ('ngayBD', 'ngayBD có giá trị'), ('soNguoi', 'soNguoi ≥ 1'), ('soLuong', 'soLuong ≥ 1'),
    ('ngayBD', 'ngayBD ≥ hôm nay'), ('ngayKT', 'ngayKT ≥ ngayBD'), ('ghiChu', 'ghiChu dài tối đa 1000 ký tự'))
ALGO['YeuCauDatDichVu.timTheoLuotGui'] = SUB('YeuCauDatDichVu')
ALGO['YeuCauDatDichVu.taoYeuCau'] = CREATE(('maKhach', 'yeuCau', 'trangThaiMoi'), 'YeuCauDatDichVu',
    'các trường từ yeuCau, ChiPhiTamTinh, MaNguoiGui = maKhach, MaLuotGui', 'TrangThai = trangThaiMoi, PhienBan = 1, ThoiDiemGui = thời điểm hiện tại')
ALGO['YeuCauDatDichVu.layChiTiet'] = P('maYeuCau', 'maKhach') + [
    A('Lập truy vấn YeuCauDatDichVu có MaYeuCau = maYeuCau'),
    If('maKhach có giá trị', 'maKhach rỗng', [A('Thêm điều kiện MaNguoiGui = maKhach')], []),
    A('Thực hiện truy vấn'),
    If('tìm thấy', 'không tìm thấy', [R('Trả YeuCauDatDichVu')], [R('Trả rỗng')])]
ALGO['KeHoachChuyenDi.kiemTraCuaKhach'] = LOADED('Lấy MaChuKeHoach của KeHoachChuyenDi đã nạp', 'MaChuKeHoach = maKhach', 'kế hoạch của người khác', ('maKhach',))
ALGO['YeuCauDatDichVu.ganKeHoach'] = SETOBJ(('maKeHoach',), 'Đặt MaKeHoach = maKeHoach cho YeuCauDatDichVu đã nạp')
ALGO['YeuCauDatDichVu.kiemTraChoPhanHoi'] = LOADED('Lấy TrangThai của YeuCauDatDichVu đã nạp', 'TrangThai = “Chờ phản hồi”', 'khác “Chờ phản hồi”')
ALGO['YeuCauDatDichVu.capNhat'] = P('thayDoi', 'phienBan') + [
    If('thayDoi là rút yêu cầu', 'sửa nội dung', [A('Đặt TrangThai = “Đã hủy”')], [A('Đặt các trường có trong thayDoi')]),
    A('Đặt PhienBan = PhienBan + 1'),
    A('Thêm điều kiện ghi: TrangThai = “Chờ phản hồi” và PhienBan = phienBan'),
    A('Thực hiện câu UPDATE'), R('Trả số dòng được ghi')]
ALGO['YeuCauDatDichVu.apDungDeXuat'] = P('dongY', 'phienBan') + [
    If('dongY = đúng', 'không đồng ý', [A('Chép điều kiện đề xuất vào yêu cầu'), A('Đặt TrangThai = “Đã xác nhận”')], [A('Đặt TrangThai = “Đã hủy”')]),
    A('Đặt PhienBan = PhienBan + 1'), A('Thêm điều kiện ghi: PhienBan = phienBan'),
    A('Thực hiện câu UPDATE'), R('Trả số dòng được ghi')]
ALGO['DeNghiDieuChinhDichVu.timTheoLuotGui'] = SUB('DeNghiDieuChinhDichVu')
ALGO['YeuCauDatDichVu.kiemTraTruocNgaySuDung'] = LOADED('Lấy NgayBatDau của YeuCauDatDichVu đã nạp', 'hôm nay < NgayBatDau', 'đã tới ngày sử dụng')
ALGO['DeNghiDieuChinhDichVu.taoDeNghi'] = CREATE(('maYeuCau', 'dieuKienMoi'), 'DeNghiDieuChinhDichVu',
    'điều kiện mới từ dieuKienMoi; MaYeuCau = maYeuCau, MaLuotGui', 'TrangThai = “Chờ phản hồi”, PhienBan = 1, ThoiDiemGui = thời điểm hiện tại')
ALGO['YeuCauDatDichVu.capNhatTrangThai'] = P('trangThaiMoi', 'lyDo', 'phienBan') + [
    A('dsNguon ← các trạng thái được chuyển sang trangThaiMoi theo biểu đồ trạng thái'),
    A('Đặt TrangThai = trangThaiMoi, LyDo = lyDo, PhienBan = PhienBan + 1'),
    A('Thêm điều kiện ghi: TrangThai ∈ dsNguon'),
    If('phienBan có giá trị', 'phienBan rỗng', [A('Thêm điều kiện PhienBan = phienBan')], []),
    A('Thực hiện câu UPDATE'), R('Trả số dòng được ghi')]
ALGO['YeuCauDichVuService.kiemTraLyDo'] = VALID('lyDo', ('lyDo', 'lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự'))
ALGO['YeuCauDatDichVu.timChuaChotQuaHan'] = LIST(('homNay', 'toiDa'), 'Đọc YeuCauDatDichVu có TrangThai = “Chờ phản hồi” và NgayBatDau < homNay',
                                                 'Sắp theo NgayBatDau, giữ tối đa toiDa bản ghi')

# ------------------------------------------------------------------ UC18
ALGO['YeuCauDatDichVu.layTheoCoSo'] = P('dsCoSo', 'trangThai') + [
    If('dsCoSo có phần tử', 'dsCoSo rỗng', [
        A('Đọc YeuCauDatDichVu có MaCoSo ∈ dsCoSo và TrangThai = trangThai'), A('Sắp theo ThoiDiemGui tăng dần'),
        R('Trả danh sách đọc được')], [R('Trả danh sách rỗng')])]
ALGO['YeuCauDatDichVu.kiemTraThuocCoSo'] = OWNER(('maYeuCau', 'maTaiKhoan'), 'YeuCauDatDichVu', 'MaYeuCau = maYeuCau', ' qua CoSoDichVu (MaCoSo)')
DATA['YeuCauDatDichVu.kiemTraThuocCoSo'] = 'Đọc YeuCauDatDichVu (MaYeuCau, MaCoSo) nối CoSoDichVu (MaNhaCungCap), NhaCungCapDichVu (MaTaiKhoan).'
ALGO['DichVuDuLich.layThongTin'] = ONE(('maDichVu',), 'Đọc DichVuDuLich theo MaDichVu = maDichVu', 'Trả tên, ThoiGianPhucVu, DieuKienPhucVu')
ALGO['YeuCauDatDichVu.kiemTraDenNgaySuDung'] = LOADED('Lấy NgayBatDau của YeuCauDatDichVu đã nạp', 'hôm nay ≥ NgayBatDau', 'chưa tới ngày sử dụng')
ALGO['KetQuaCungCapDichVu.ghiKetQua'] = P('maYeuCau', 'ketQua') + [
    A('Tạo KetQuaCungCapDichVu(MaYeuCau = maYeuCau, HangMuc, KetQuaThucHien = ketQua)'),
    A('Thêm vào giao dịch của hàm điều phối (UX_KetQua_HangMuc)')]
ALGO['XuLyYeuCauService.kiemTraLyDo'] = VALID('lyDo', ('lyDo', 'lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự'))
ALGO['YeuCauDatDichVu.ghiDeXuat'] = UPDATE(('dieuKien', 'phienBanMoi'), 'DieuKienDeXuat = dieuKien, PhienBan = phienBanMoi',
                                           'PhienBan = phienBanMoi − 1, tức phiên bản đã xem (M1)')
ALGO['KhoanCoc.taoHoacCapNhat'] = P('maYeuCau', 'soTien', 'trangThai') + [
    A('Đọc KhoanCoc có MaYeuCau = maYeuCau'),
    If('Có bản ghi KhoanCoc của maYeuCau', 'chưa có', [A('Đặt SoTien = soTien, TrangThai = trangThai')],
       [A('Tạo KhoanCoc(MaYeuCau = maYeuCau, SoTien = soTien, TrangThai = trangThai)')]),
    If('trangThai = “Đã nhận”', 'chưa nhận', [A('ThoiDiemNhan ← thời điểm hiện tại')], []),
    A('Ghi thay đổi cùng giao dịch (UX_KhoanCoc_YeuCau)'), R('Trả KhoanCoc')]
ALGO['DeNghiDieuChinhDichVu.layDeNghi'] = ONE(('maDeNghi',), 'Đọc DeNghiDieuChinhDichVu theo MaDeNghi = maDeNghi', 'Trả DeNghiDieuChinhDichVu (MaYeuCau, điều kiện mới, TrangThai)')
ALGO['DeNghiDieuChinhDichVu.capNhatTrangThai'] = UPDATE(('ketQua',), 'TrangThai = ketQua', 'TrangThai = “Chờ phản hồi” (M2)')
ALGO['YeuCauDatDichVu.apDungThayDoi'] = SETOBJ(('dieuKienMoi',), 'Chép dieuKienMoi vào các trường của YeuCauDatDichVu đã nạp',
                                               'Đặt PhienBan = PhienBan + 1')

# ------------------------------------------------------------------ UC19
ALGO['YeuCauDatDichVu.layDaSuDungChuaDanhGia'] = LIST(('maKhach',), 'Đọc YeuCauDatDichVu có MaNguoiGui = maKhach, TrangThai = “Đã sử dụng” và chưa có DanhGiaDichVu',
                                                      'Sắp theo NgayBatDau giảm dần')
ALGO['DanhGiaDichVu.kiemTraDaDanhGia'] = NOTEXIST(('maYeuCau',), 'Đọc DanhGiaDichVu có MaYeuCau = maYeuCau', 'chưa đánh giá', 'đã đánh giá')
ALGO['DanhGiaService.kiemTraHopLe'] = VALID('soSao, noiDung',
    ('soSao', 'soSao là số nguyên 1–5'), ('noiDung', 'noiDung sau khi bỏ khoảng trắng hai đầu dài 1–2000 ký tự'))
ALGO['DanhGiaDichVu.timTheoLuotGui'] = SUB('DanhGiaDichVu')
ALGO['DanhGiaDichVu.taoDanhGia'] = CREATE(('maYeuCau', 'soSao', 'noiDung'), 'DanhGiaDichVu',
    'MaYeuCau = maYeuCau, SoSao = soSao, NoiDung = noiDung, MaLuotGui', f'TrangThai = {HIEN}')
ALGO['DanhGiaDichVu.kiemTraChuCoSo'] = OWNER(('maDanhGia', 'maTaiKhoan'), 'DanhGiaDichVu', 'MaDanhGia = maDanhGia', ' qua YeuCauDatDichVu, DichVuDuLich')
ALGO['DanhGiaDichVu.ghiPhanHoi'] = SETOBJ(('noiDung',), f'Đặt PhanHoiNCC = noiDung, TrangThaiPhanHoi = {HIEN} cho DanhGiaDichVu đã nạp (ghi theo trường, M2)')
ALGO['DanhGiaService.kiemTraLyDo'] = VALID('lyDo', ('lyDo', 'lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự'))
ALGO['DanhGiaDichVu.capNhatHienThi'] = P('phan', 'hienThi', 'lyDo') + [
    If('phan = “đánh giá”', 'phan = phản hồi', [A('Đặt TrangThai = hienThi')], [A('Đặt TrangThaiPhanHoi = hienThi')]),
    A('Đặt LyDoAn = lyDo'), A('Thực hiện câu UPDATE theo trường'), R('Trả số dòng được ghi')]

# ------------------------------------------------------------------ UC20
ALGO['QuanLyNhaCungCapService.kiemTraHoSo'] = VALID('hoSo, dsTep',
    ('thongTinDonVi', 'thongTinDonVi có giá trị'), ('nguoiDaiDien', 'nguoiDaiDien có giá trị'),
    ('dsTep', 'dsTep có từ 1 đến 10 tệp'), ('dsTep', 'mọi tệp là PDF, JPG hoặc PNG'), ('dsTep', 'mọi tệp tối đa 10 MB'))
ALGO['HoSoXacMinhNhaCungCap.timTheoLuotGui'] = SUB('HoSoXacMinhNhaCungCap')
ALGO['HoSoXacMinhNhaCungCap.demGuiGanDay'] = COUNT('HoSoXacMinhNhaCungCap', '1 ngày')
ALGO['QuanLyNhaCungCapService.ghiTepVaoKhoTep'] = GHI_TEP
ALGO['HoSoXacMinhNhaCungCap.taoHoSo'] = CREATE(('maNCC', 'hoSo', 'trangThaiMoi'), 'HoSoXacMinhNhaCungCap',
    'NoiDungDangKy, NguoiDaiDien từ hoSo; MaNhaCungCap = maNCC, MaLuotGui',
    'TrangThaiXuLy = trangThaiMoi, SoLanBoSung = 0, PhienBan = 1, ThoiDiemNop = thời điểm hiện tại')
ALGO['TaiLieuXacMinh.luuTep'] = P('maHoSo', 'dsTep', 'lanNop') + [
    EACH('còn tệp trong dsTep', 'hết tệp',
         A('Tạo TaiLieuXacMinh(TenTaiLieu, LoaiTep, KichThuoc, KhoaTep, MaBam, LanNop = lanNop, MaHoSo = maHoSo)'),
         A('Gán ThoiDiemTaiLen = thời điểm hiện tại'), A('Thêm vào giao dịch của hàm điều phối'))]
ALGO['HoSoXacMinhNhaCungCap.layChiTiet'] = ONE(('maHoSo',), 'Đọc HoSoXacMinhNhaCungCap theo MaHoSo = maHoSo', 'Trả HoSoXacMinhNhaCungCap kèm PhienBan')
ALGO['TaiLieuXacMinh.layTheoHoSo'] = LIST(('maHoSo',), 'Đọc TaiLieuXacMinh có MaHoSo = maHoSo', 'Sắp theo LanNop, ThoiDiemTaiLen',
                                          ret='Trả danh sách (nội dung tệp chỉ giải mã khi tải về qua kiểm tra quyền)')
ALGO['QuanLyNhaCungCapService.kiemTraLyDo'] = VALID('lyDo', ('lyDo', 'lyDo sau khi bỏ khoảng trắng hai đầu dài 10–500 ký tự'))
ALGO['CoSoDichVu.demTheoNhaCungCap'] = P('maNCC') + [A('Đếm CoSoDichVu có MaNhaCungCap = maNCC và TrangThai = “Đã công bố”'), R('Trả số đếm')]
ALGO['DichVuDuLich.demDangCongBo'] = P('maNCC') + [A('Đếm DichVuDuLich có MaNhaCungCap = maNCC và TrangThaiCongBo = “Đã công bố”'), R('Trả số đếm')]
ALGO['YeuCauDatDichVu.demDangMo'] = P('maNCC') + [A('Đếm YeuCauDatDichVu của dịch vụ thuộc maNCC có TrangThai ∈ {“Chờ phản hồi”, “Đã xác nhận”}'), R('Trả số đếm')]
ALGO['QuyetDinhQuyenHoatDong.taoQuyetDinh'] = P('maNCC', 'loai', 'lyDo', 'canCu', 'thoiHan') + [
    A('Đọc TrangThaiQuyenHoatDong hiện tại của maNCC'),
    A('Tạo QuyetDinhQuyenHoatDong(TrangThaiTruoc = trạng thái hiện tại, TrangThaiSau = loai, LyDo, CanCu, ThoiHan)'),
    A('Gán MaNhaCungCap = maNCC, MaNguoiRa = người xử lý, ThoiDiem = thời điểm hiện tại'),
    A('Thêm vào giao dịch của hàm điều phối'), R('Trả QuyetDinhQuyenHoatDong vừa tạo')]
ALGO['NhaCungCapDichVu.capNhatQuyenHoatDong'] = P('trangThaiMoi', 'phienBan') + [
    A('dsNguon ← trạng thái được chuyển sang trangThaiMoi (Hình 4.33)'),
    A('Đặt TrangThaiQuyenHoatDong = trangThaiMoi, PhienBan = PhienBan + 1'),
    A('Thêm điều kiện ghi: TrangThaiQuyenHoatDong ∈ dsNguon và PhienBan = phienBan'),
    A('Thực hiện câu UPDATE'), R('Trả số dòng được ghi')]
ALGO['DichVuDuLich.ngungTiepNhan'] = SETOBJ(('maNCC',), 'Đặt TrangThaiTiepNhan = “Ngừng tiếp nhận” cho mọi DichVuDuLich có MaNhaCungCap = maNCC')
ALGO['GiaiTrinhNhaCungCap.capNhatKetQua'] = UPDATE(('ketQua',), 'TrangThai = “Đã xử lý”, KetQuaXemXet = ketQua', 'TrangThai = “Chờ xử lý” (M2)')
ALGO['NhaCungCapDichVu.khoiPhucQuyenHoatDong'] = SETOBJ((), 'Đặt TrangThaiQuyenHoatDong = “Đang hoạt động”, PhienBan = PhienBan + 1 cho NhaCungCapDichVu đã nạp')
ALGO['DichVuDuLich.moLaiTiepNhan'] = SETOBJ(('maNCC',), 'Đặt TrangThaiTiepNhan = “Đang tiếp nhận” cho mọi DichVuDuLich có MaNhaCungCap = maNCC')
ALGO['GiaiTrinhNhaCungCap.timTheoLuotGui'] = SUB('GiaiTrinhNhaCungCap')
ALGO['QuyetDinhQuyenHoatDong.kiemTraChuHoSoXacMinh'] = OWNER(('maQuyetDinh', 'maTaiKhoan'), 'QuyetDinhQuyenHoatDong', 'MaQuyetDinh = maQuyetDinh', ' (MaNhaCungCap)')
DATA['QuyetDinhQuyenHoatDong.kiemTraChuHoSoXacMinh'] = 'Đọc QuyetDinhQuyenHoatDong (MaQuyetDinh, MaNhaCungCap), NhaCungCapDichVu (MaTaiKhoan).'
ALGO['GiaiTrinhNhaCungCap.taoGiaiTrinh'] = CREATE(('maQuyetDinh', 'noiDung', 'dsTaiLieu'), 'GiaiTrinhNhaCungCap',
    'MaQuyetDinh = maQuyetDinh, NoiDung = noiDung, MaLuotGui', 'TrangThai = “Chờ xử lý”, ThoiDiemGui = thời điểm hiện tại')
ALGO['TaiLieuGiaiTrinh.luuTep'] = P('maGiaiTrinh', 'dsTep') + [
    EACH('còn tệp trong dsTep', 'hết tệp',
         A('Tạo TaiLieuGiaiTrinh(TenTaiLieu, LoaiTep, KichThuoc, KhoaTep, MaBam, MaGiaiTrinh = maGiaiTrinh)'),
         A('Gán ThoiDiemTaiLen = thời điểm hiện tại'), A('Thêm vào giao dịch của hàm điều phối'))]

# ------------------------------------------------------------------ sửa các mục khác bị lỗi chữ ở bản trước (unit kiểm tra quyền sở hữu)
FIX = {}
for _u, _obj, _who in (
        ('CoSoDichVu.kiemTraChuCoSo', 'cơ sở maCoSo', 'nhà cung cấp sở hữu cơ sở'),
        ('DichVuDuLich.kiemTraChuCoSo', 'dịch vụ maDichVu', 'nhà cung cấp sở hữu dịch vụ'),
        ('YeuCauDatDichVu.kiemTraThuocCoSo', 'yêu cầu maYeuCau', 'nhà cung cấp sở hữu cơ sở nhận yêu cầu'),
        ('QuyetDinhQuyenHoatDong.kiemTraChuHoSoXacMinh', 'quyết định maQuyetDinh', 'nhà cung cấp chịu quyết định'),
        ('DanhGiaDichVu.kiemTraChuCoSo', 'đánh giá maDanhGia', 'nhà cung cấp sở hữu dịch vụ được đánh giá')):
    FIX[_u] = {
        'Chức năng': f'Kiểm tra tài khoản maTaiKhoan có phải {_who} hay không (quyền mức 3, 4.5.3).',
        'Đầu ra': f'Boolean – đúng khi {_obj} tồn tại và thuộc nhà cung cấp của maTaiKhoan; sai khi không tìm thấy hoặc thuộc nhà cung cấp khác. Không đổi dữ liệu.',
        'Ca kiểm thử': f'KT1 – {_obj} thuộc nhà cung cấp của maTaiKhoan → đúng.\nKT2 – {_obj} không tồn tại → sai.\nKT3 – {_obj} thuộc nhà cung cấp khác → sai.',
    }
FIX['HoSoNguoiDung.kiemTraChuHoSo'] = {
    'Chức năng': 'Kiểm tra hồ sơ maHoSo có thuộc tài khoản maTaiKhoan hay không.',
    'Đầu ra': 'Boolean – đúng khi hồ sơ tồn tại và MaTaiKhoan = maTaiKhoan; sai khi không tìm thấy hoặc là hồ sơ của người khác. Không đổi dữ liệu.',
    'Ca kiểm thử': 'KT1 – hồ sơ của chính maTaiKhoan → đúng.\nKT2 – maHoSo không tồn tại → sai.\nKT3 – hồ sơ của tài khoản khác → sai.',
}
