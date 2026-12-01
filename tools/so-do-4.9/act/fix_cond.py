"""Sửa câu chữ điều kiện trong algo.py: mỗi nút quyết định một điều kiện, nói rõ điều kiện gì (chạy một lần)."""
import re
p = 'algo.py'
s = open(p, encoding='utf-8').read()

R = [
    # mẫu dùng chung
    ("st.append(If('thỏa', f'không thỏa “{r}”', [], [A(f'Thêm {f} vào loi')]))",
     "st.append(If(r, f'không thỏa “{r}”', [], [A(f'Thêm {f} vào loi')]))"),
    ("st.append(If('loi rỗng', 'loi có phần tử', [R('Trả đúng')], [R('Trả sai kèm loi')]))",
     "st.append(If('Danh sách loi rỗng', 'loi có phần tử', [R('Trả đúng')], [R('Trả sai kèm loi')]))"),
    ("    return P(*ps) + [A(read), If('tìm thấy', 'không tìm thấy', inner, [R(miss)])]",
     "    return P(*ps) + [A(read), If(f'Có bản ghi {ent(read)}', 'không tìm thấy', inner, [R(miss)])]"),
    ("def CHECK(ps, read, yes, no, found=('tìm thấy', 'không tìm thấy')):",
     "def CHECK(ps, read, yes, no, found=None):"),
    ("    return P(*ps) + [A(read), If(found[0], found[1], [If(yes, no, [R('Trả đúng')], [R('Trả sai')])], [R('Trả sai')])]",
     "    return P(*ps) + [A(read), If(f'Có bản ghi {ent(read)}', 'không tìm thấy', [If(yes, no, [R('Trả đúng')], [R('Trả sai')])], [R('Trả sai')])]"),
    ("def NOTEXIST(ps, read, yes='không có bản ghi', no='đã có bản ghi'):\n    return P(*ps) + [A(read), If(yes, no, [R('Trả đúng')], [R('Trả sai')])]",
     "def NOTEXIST(ps, read, yes=None, no=None, exists_true=False):\n"
     "    \"\"\"Đọc bản ghi theo điều kiện; điều kiện quyết định là có bản ghi hay không.\"\"\"\n"
     "    r = [R('Trả đúng')], [R('Trả sai')]\n"
     "    if not exists_true:\n"
     "        r = r[::-1]\n"
     "    return P(*ps) + [A(read), If(f'Có bản ghi {ent(read)} thỏa điều kiện vừa đọc', 'không có bản ghi', r[0], r[1])]"),
    ("        If('tìm thấy', 'không tìm thấy', [R(f'Trả {E} đã ghi ở lần gửi trước')], [R('Trả rỗng')])]",
     "        If(f'Có {E} cùng nguoiGui, maLuotGui', 'không tìm thấy', [R(f'Trả {E} đã ghi ở lần gửi trước')], [R('Trả rỗng')])]"),
    ("        If('tìm thấy', 'không tìm thấy', [\n            A('Đọc NhaCungCapDichVu có MaTaiKhoan = maTaiKhoan'),\n            If('mã nhà cung cấp trùng nhau', 'khác nhà cung cấp', [R('Trả đúng')], [R('Trả sai')])],",
     "        If(f'Có bản ghi {E}', 'không tìm thấy', [\n            A('Đọc NhaCungCapDichVu có MaTaiKhoan = maTaiKhoan'),\n            If(f'Mã nhà cung cấp của {E} = MaNhaCungCap của maTaiKhoan', 'khác nhà cung cấp', [R('Trả đúng')], [R('Trả sai')])],"),
    # NOTEXIST dùng exists_true
    ("'Đọc ThanhVienCuocTroChuyen có MaCuoc của cuộc đã nạp và MaTaiKhoan = maTaiKhoan', 'tìm thấy', 'không tìm thấy')",
     "'Đọc ThanhVienCuocTroChuyen có MaCuoc của cuộc đã nạp và MaTaiKhoan = maTaiKhoan', exists_true=True)"),
    # điều kiện ghép -> tách
    ("    ('ten, noiDen', 'ten và noiDen có giá trị'), ('ngayKT', 'ngayKT ≥ ngayBD')",
     "    ('ten', 'ten có giá trị'), ('noiDen', 'noiDen có giá trị'), ('ngayKT', 'ngayKT ≥ ngayBD')"),
    ("    ('diemDen, ngayDi, ngayVe', 'diemDen, ngayDi, ngayVe có giá trị'), ('ngayDi, ngayVe', 'ngayVe ≥ ngayDi ≥ hôm nay'),",
     "    ('diemDen', 'diemDen có giá trị'), ('ngayDi', 'ngayDi có giá trị'), ('ngayVe', 'ngayVe có giá trị'),\n"
     "    ('ngayDi', 'ngayDi ≥ hôm nay'), ('ngayVe', 'ngayVe ≥ ngayDi'),"),
    ("    ('ten, loaiHinh, diaChi, viTri', 'ten, loaiHinh, diaChi, viTri có giá trị'), ('viTri', 'viTri nằm trong lãnh thổ Việt Nam'),\n    ('anh, bangChung', 'anh và bangChung đúng loại, kích thước'))",
     "    ('ten', 'ten có giá trị'), ('loaiHinh', 'loaiHinh có giá trị'), ('diaChi', 'diaChi có giá trị'), ('viTri', 'viTri có giá trị'),\n"
     "    ('viTri', 'viTri nằm trong lãnh thổ Việt Nam'), ('anh', 'anh là JPG, PNG hoặc WebP, tối đa 5 MB'),\n"
     "    ('bangChung', 'bangChung là PDF, JPG hoặc PNG, tối đa 10 MB'))"),
    ("    ('ten, loai, gia, donVi', 'ten, loai, gia, donVi có giá trị'), ('gia', 'gia ≥ 0'), ('dsCoSo', 'dsCoSo có ít nhất một cơ sở'))",
     "    ('ten', 'ten có giá trị'), ('loai', 'loai có giá trị'), ('gia', 'gia có giá trị'), ('donVi', 'donVi có giá trị'),\n"
     "    ('gia', 'gia ≥ 0'), ('dsCoSo', 'dsCoSo có ít nhất một cơ sở'))"),
    ("    ('maCoSo, ngayBD, soNguoi, soLuong', 'maCoSo, ngayBD, soNguoi, soLuong có giá trị'), ('ngayBD, ngayKT', 'ngayBD ≥ hôm nay và ngayKT ≥ ngayBD'),\n    ('soNguoi, soLuong', 'soNguoi, soLuong ≥ 1'),",
     "    ('maCoSo', 'maCoSo có giá trị'), ('ngayBD', 'ngayBD có giá trị'), ('soNguoi', 'soNguoi ≥ 1'), ('soLuong', 'soLuong ≥ 1'),\n"
     "    ('ngayBD', 'ngayBD ≥ hôm nay'), ('ngayKT', 'ngayKT ≥ ngayBD'),"),
    ("    ('thongTinDonVi, nguoiDaiDien', 'thongTinDonVi, nguoiDaiDien có giá trị'),\n    ('dsTep', 'dsTep có 1–10 tệp PDF, JPG hoặc PNG, mỗi tệp tối đa 10 MB'))",
     "    ('thongTinDonVi', 'thongTinDonVi có giá trị'), ('nguoiDaiDien', 'nguoiDaiDien có giá trị'),\n"
     "    ('dsTep', 'dsTep có từ 1 đến 10 tệp'), ('dsTep', 'mọi tệp là PDF, JPG hoặc PNG'), ('dsTep', 'mọi tệp tối đa 10 MB'))"),
    ("    ('tieuChi', 'có ít nhất một tiêu chí (tuKhoa, diemDen hoặc loai)'),",
     "    ('tieuChi', 'tieuChi có ít nhất một trong tuKhoa, diemDen, loai'),"),
    # câu chữ chưa rõ
    ("If('maHoa', 'không mã hóa'", "If('maHoa = đúng', 'không mã hóa'"),
    ("If('ghi được', 'lỗi ghi'", "If('Ghi tệp vào kho thành công', 'lỗi ghi'"),
    ("If('dongY', 'không đồng ý'", "If('dongY = đúng', 'không đồng ý'"),
    ("If('đã có', 'chưa có', [A('Đặt SoTien = soTien, TrangThai = trangThai')]", "If('Có bản ghi KhoanCoc của maYeuCau', 'chưa có', [A('Đặt SoTien = soTien, TrangThai = trangThai')]"),
    ("If('đã có nhóm', 'chưa có nhóm'", "If('Có CuocTroChuyen nhóm của maKeHoach', 'chưa có nhóm'"),
    ("If('có nhóm', 'chưa có nhóm'", "If('Có CuocTroChuyen nhóm của maKeHoach', 'chưa có nhóm'"),
    ("If('đã có ghi chú', 'chưa có ghi chú'", "If('Có bản ghi GhiChuNgay của ngày này', 'chưa có ghi chú'"),
    ("If('chưa có', 'đã khởi hành'", "If('Chưa có bản ghi TienDoChuyenDi của maKeHoach', 'đã khởi hành'"),
    ("If('tìm thấy', 'chưa có', [], [A('Tạo CuocTroChuyen(maNho, maLon)", "If('Có CuocTroChuyen của cặp (maNho, maLon)', 'chưa có', [], [A('Tạo CuocTroChuyen(maNho, maLon)"),
    ("If('tìm thấy', 'không phải thành viên', [R('Trả đúng')], [R('Trả sai')])]", "If('Có bản ghi ThanhVienCuocTroChuyen của maKhach', 'không phải thành viên', [R('Trả đúng')], [R('Trả sai')])]"),
    ("If('tìm thấy', 'không có hồ sơ'", "If('Có bản ghi HoSoXacMinhNhaCungCap', 'không có hồ sơ'"),
    ("If('tìm thấy', 'không tìm thấy', [A('Đánh dấu xóa đối tượng')", "If('Có bản ghi ThanhVienChuyenDi', 'không tìm thấy', [A('Đánh dấu xóa đối tượng')"),
    ("If('không có bản ghi', 'đã có lời mời hoặc đã là bạn', [R('Trả đúng')], [R('Trả sai')])",
     "If('Có bản ghi KetBan của cặp này', 'chưa có', [R('Trả sai')], [R('Trả đúng')])"),
    ("A('Đọc KetBan có MaNguoiNho = maNho, MaNguoiLon = maLon, TrangThai ∈ {“Chờ”, “Là bạn bè”}')",
     "A('Đọc KetBan có MaNguoiNho = maNho, MaNguoiLon = maLon, TrangThai thuộc {“Chờ”, “Là bạn bè”}')"),
    ("If('có hai hoạt động cùng Gio', 'không trùng giờ'", "If('Có hai hoạt động trùng Gio', 'không trùng giờ'"),
    ("If('n ≥ 1', 'không còn cơ sở phục vụ'", "If('n ≥ 1', 'không còn cơ sở phục vụ'"),
    ("If('phan = đánh giá', 'phan = phản hồi'", "If('phan = “đánh giá”', 'phan = phản hồi'"),
    ("If('loai = cơ sở', 'loai = địa điểm'", "If('loai = “cơ sở”', 'loai = địa điểm'"),
    ("If('loai = tin nhắn', 'nhu cầu hoặc đề nghị'", "If('loai = “tin nhắn”', 'nhu cầu hoặc đề nghị'"),
    ("If('loaiAnh = ảnh đại diện', 'ảnh bìa'", "If('loaiAnh = “ảnh đại diện”', 'ảnh bìa'"),
    ("If('thayDoi là rút yêu cầu', 'sửa nội dung'", "If('thayDoi là rút yêu cầu', 'sửa nội dung'"),
    ("If('phamVi gồm ngân sách', 'không gồm ngân sách'", "If('phamVi có chia sẻ ngân sách', 'không gồm ngân sách'"),
    ("If('thongTin có trường đó', 'không nhập'", "If('thongTin có nhập trường này', 'không nhập'"),
    ("If('gia có giá trị', 'gia rỗng'", "If('gia có giá trị', 'gia rỗng'"),
]
for a, b in R:
    if a not in s:
        print('KHÔNG THẤY:', a[:90])
    s = s.replace(a, b)

# điều kiện ghép còn lại: tách thành nhiều nút
s = s.replace("""    If('có tenHienThi hoặc gioiThieu', 'không đổi', [A('Đặt TenHienThi, GioiThieu của HoSoNguoiDung')], []),
    If('có NoiSinhSong, SoThich hoặc ThongTinChiaSe', 'không đổi', [A('Đặt các trường đó của KhachDuLich')], []),""",
"""    EACH('Còn trường trong {TenHienThi, GioiThieu, NoiSinhSong, SoThich, ThongTinChiaSe}', 'hết trường',
         If('hoSo có nhập trường này', 'không nhập', [A('Đặt trường đó (TenHienThi, GioiThieu ở HoSoNguoiDung; còn lại ở KhachDuLich)')], [])),""")
s = s.replace("""         If('PhamViChiaSe = “Công khai” hoặc (“Chỉ bạn bè” và người đăng ∈ dsBan) hoặc người xem là người đăng',
            'không được xem', [A('Thêm bài vào ketQua')], [])),""",
"""         If('PhamViChiaSe = “Công khai”', 'không công khai', [A('Thêm bài vào ketQua')], [
             If('PhamViChiaSe = “Chỉ bạn bè”', 'riêng tư', [
                 If('Người đăng thuộc dsBan', 'không phải bạn', [A('Thêm bài vào ketQua')], [])], [
                 If('Người xem là người đăng', 'người khác', [A('Thêm bài vào ketQua')], [])])])),""")
s = s.replace("""    A('Đọc KeHoachChuyenDi(maKeHoach) kèm ThanhVienChuyenDi của maKhach',
    'maKhach là chủ hoặc thành viên “Đã tham gia”', 'không phải thành viên')""", "XX")
s = s.replace("""ALGO['ThanhVienChuyenDi.kiemTraLaThanhVien'] = CHECK(('maKeHoach', 'maKhach'),
    'Đọc KeHoachChuyenDi(maKeHoach) kèm ThanhVienChuyenDi của maKhach',
    'maKhach là chủ hoặc thành viên “Đã tham gia”', 'không phải thành viên')""",
"""ALGO['ThanhVienChuyenDi.kiemTraLaThanhVien'] = P('maKeHoach', 'maKhach') + [
    A('Đọc MaChuKeHoach của KeHoachChuyenDi theo maKeHoach'),
    If('MaChuKeHoach = maKhach', 'không phải chủ', [R('Trả đúng')], [
        A('Đọc ThanhVienChuyenDi có MaKeHoach = maKeHoach, MaKhachThamGia = maKhach'),
        If('TrangThaiThamGia = “Đã tham gia”', 'không phải thành viên', [R('Trả đúng')], [R('Trả sai')])])]""")

# hàm lấy tên lớp thực thể trong câu "Đọc …"
s = s.replace("# ------------------------------------------------------------------ mẫu dùng chung", """# ------------------------------------------------------------------ mẫu dùng chung
import re as _re
_LOP = None


def ent(read):
    \"\"\"Tên lớp thực thể đầu tiên xuất hiện trong câu đọc dữ liệu.\"\"\"
    for w in _re.findall(r'[A-Z][a-z]+(?:[A-Z][a-z]*)+', read):
        if w not in ('MaDiaDiem', 'MaDichVu', 'MaCoSo', 'MaYeuCau', 'MaKeHoach', 'MaNguoiGui', 'MaLuotGui', 'TrangThai',
                     'ViDo', 'KinhDo', 'GiaThamKhao', 'MaCauHoi', 'MaBaoSai', 'MaBan', 'MaHoSo', 'MaDeNghi', 'MaTaiKhoan',
                     'TenDiaDiem', 'MaMuc', 'MaLuaChon', 'MaTinhHuong', 'MaNhaCungCap', 'MaChuKeHoach', 'TrangThaiCongBo'):
            return w
    return 'cần đọc'
""")
open(p, 'w', encoding='utf-8').write(s)
print('xong')
