"""Mẫu 4.9 – UC01: xác định unit từ sequence (seq_full.py), thiết kế unit và activity diagram (có làn) của từng unit.
Unit = hàm nhận thông điệp mà không gửi tiếp thông điệp gọi hàm khác của hệ thống:
  - hàm của Model mà Service gọi (Model chỉ gửi câu lệnh xuống CSDL);
  - hàm kiểm tra Service tự gọi.
Làn của activity theo đường sống trên sequence: bên gọi (Service) | lớp Model | CSDL.
Chữ ký theo 4.7, bảng và cột theo 4.8, giá trị trạng thái theo Bảng 4.32."""
from activity import A, R, If, Loop
import layout_v3

layout_v3.is_term = lambda n: isinstance(n, R) and n.text.startswith(('Trả lỗi', 'Kết thúc', 'Trả sai', 'Trả danh sách rỗng'))
SVC = 'TraCuuThongTinService'


def ghep(lop, tinh_kc=False):
    body = [A('Lấy bản ghi kế tiếp'), A(f'Tạo đối tượng {lop} từ bản ghi')]
    if tinh_kc:
        body.append(A('Tính khoảng cách từ (ViDo, KinhDo) tới viTri'))
    body.append(A('Thêm đối tượng vào danh sách kết quả'))
    return [A('Tạo danh sách kết quả rỗng'), Loop('còn bản ghi chưa xét', 'đã xét hết bản ghi', body)]


def neu(cond, other, *steps):
    return If(cond, other, list(steps), [])


def chan(ok, bad, tra):
    """Kiểm tra một điều kiện: sai thì trả ngay và kết thúc."""
    return If(ok, bad, [], [R(tra)])


def model(ham, lop, bang, truoc, sau, nhan, lenh='SELECT'):
    """Luồng một unit của Model: Service gọi → Model dựng truy vấn → CSDL thực hiện → Model xử lý kết quả → Service nhận."""
    return (['Bên gọi: ' + SVC, 'Model: ' + lop, 'CSDL'],
            [(0, A(f'Gọi {ham}'))] + [(1, s) for s in truoc] +
            [(2, A(f'Thực hiện {lenh} trên bảng {bang}')), (2, A('Trả các bản ghi')), (1, A('Nhận các bản ghi'))] +
            [(1, s) for s in sau] + [(0, A(f'Nhận {nhan}'))])


def tim_tieu_chi(lop, ten, khu_vuc, loai, cong_bo=None):
    truoc = [A('Nhận tieuChi'), A(f'Tạo truy vấn trên bảng {lop}')]
    if cong_bo:
        truoc.append(A(f'Thêm điều kiện: {cong_bo[0]} = “{cong_bo[1]}”'))
    truoc += [neu('tuKhoa có giá trị', 'tuKhoa rỗng', A(f'Thêm điều kiện: {ten} chứa tuKhoa')),
              neu('diemDen có giá trị', 'diemDen rỗng', A(f'Thêm điều kiện: {khu_vuc} = diemDen')),
              neu('loai có giá trị', 'loai rỗng', A(f'Thêm điều kiện: {loai} = loai')),
              A(f'Sắp xếp theo {ten} tăng dần')]
    return truoc, ghep(lop) + [R('Trả danh sách kết quả')]


def chi_tiet(lop, khoa):
    return ([A('Nhận ma'), A(f'Tạo truy vấn trên bảng {lop}'), A(f'Thêm điều kiện: {khoa} = ma'), A('Chỉ lấy bản ghi đầu tiên')],
            [If('tìm thấy bản ghi', 'không tìm thấy bản ghi',
                [A(f'Tạo đối tượng {lop} từ bản ghi'), R(f'Trả đối tượng {lop}')], [R('Trả null')])])


def gan_vi_tri(lop, them):
    truoc = [A('Nhận viTri' + (', loaiCanTim' if lop == 'DiaDiemDuLich' else '')),
             chan('viTri có giá trị', 'viTri = null', 'Trả danh sách rỗng'), A(f'Tạo truy vấn trên bảng {lop}')]
    truoc += them + [A('Thêm điều kiện: ViDo có giá trị'), A('Thêm điều kiện: KinhDo có giá trị')]
    return truoc, ghep(lop, True) + [A('Sắp xếp danh sách kết quả theo khoảng cách tăng dần'), R('Trả danh sách kết quả')]


U = [
    dict(so='1.1.2', lop='DiaDiemDuLich', sig='layDanhSachDiemDen(): DiaDiemDuLich[0..*]',
         muc_dich='Trả danh sách địa điểm du lịch làm danh sách điểm đến cho khách chọn khi tra cứu (SUC bước 2).',
         vao='Không có', ra='Danh sách DiaDiemDuLich, sắp theo tên; rỗng nếu chưa có địa điểm',
         du_lieu='DiaDiemDuLich (MaDiaDiem, TenDiaDiem, LoaiDiaDiem, KhuVuc, DiaChi, MoTa, ViDo, KinhDo)',
         flow=model('layDanhSachDiemDen()', 'DiaDiemDuLich', 'DiaDiemDuLich',
                    [A('Tạo truy vấn trên bảng DiaDiemDuLich'), A('Sắp xếp theo TenDiaDiem tăng dần')],
                    ghep('DiaDiemDuLich') + [R('Trả danh sách kết quả')], 'danh sách địa điểm')),
    dict(so='3.2', lop=SVC, sig='kiemTraTieuChi(tieuChi: TieuChiTraCuu): Boolean',
         muc_dich='Kiểm tra tiêu chí khách nhập trước khi tìm (SUC bước 4, ngoại lệ E1). Ràng buộc theo TraCuuThongTinViewModel (4.7).',
         vao='tieuChi: TieuChiTraCuu (tuKhoa, diemDen, loai)', ra='Đúng nếu tiêu chí hợp lệ; sai nếu không',
         du_lieu='Không đọc CSDL; danh mục điểm đến, loại thông tin đã nạp ở bước 1.1.2',
         flow=([f'Bên gọi: {SVC}.traCuu', f'{SVC}.kiemTraTieuChi'],
               [(0, A('Gọi kiemTraTieuChi(tieuChi)')), (1, A('Nhận tieuChi')),
                (1, chan('tieuChi có giá trị', 'tieuChi = null', 'Trả sai')),
                (1, A('Bỏ khoảng trắng hai đầu tuKhoa')),
                (1, chan('tuKhoa không quá 200 ký tự', 'tuKhoa quá 200 ký tự', 'Trả sai')),
                (1, neu('diemDen có giá trị', 'diemDen rỗng',
                        chan('diemDen thuộc danh mục điểm đến', 'diemDen không thuộc danh mục điểm đến', 'Trả sai'))),
                (1, neu('loai có giá trị', 'loai rỗng',
                        chan('loai thuộc danh mục loại thông tin', 'loai không thuộc danh mục loại thông tin', 'Trả sai'))),
                (1, neu('tuKhoa rỗng', 'tuKhoa có giá trị', chan('diemDen có giá trị', 'diemDen rỗng', 'Trả sai'))),
                (1, R('Trả đúng')), (0, A('Nhận kết quả kiểm tra'))])),
    dict(so='3.3', lop='DiaDiemDuLich', sig='timTheoTieuChi(tieuChi: TieuChiTraCuu): DiaDiemDuLich',
         muc_dich='Tìm các địa điểm du lịch khớp tiêu chí tra cứu (SUC bước 4).',
         vao='tieuChi: TieuChiTraCuu (tuKhoa, diemDen, loai)', ra='Danh sách DiaDiemDuLich khớp tiêu chí; rỗng nếu không có',
         du_lieu='DiaDiemDuLich (TenDiaDiem, KhuVuc, LoaiDiaDiem)',
         flow=model('timTheoTieuChi(tieuChi)', 'DiaDiemDuLich', 'DiaDiemDuLich',
                    *tim_tieu_chi('DiaDiemDuLich', 'TenDiaDiem', 'KhuVuc', 'LoaiDiaDiem'), 'danh sách địa điểm')),
    dict(so='3.4', lop='CoSoDichVu', sig='timDaCongBo(tieuChi: TieuChiTraCuu): CoSoDichVu[0..*]',
         muc_dich='Tìm các cơ sở dịch vụ đã công bố khớp tiêu chí (SUC bước 4, BR01-1).',
         vao='tieuChi: TieuChiTraCuu (tuKhoa, diemDen, loai)', ra='Danh sách CoSoDichVu đã công bố khớp tiêu chí',
         du_lieu='CoSoDichVu (TenCoSo, KhuVuc, LoaiHinh, TrangThai)',
         flow=model('timDaCongBo(tieuChi)', 'CoSoDichVu', 'CoSoDichVu',
                    *tim_tieu_chi('CoSoDichVu', 'TenCoSo', 'KhuVuc', 'LoaiHinh', ('TrangThai', 'Đã công bố')), 'danh sách cơ sở')),
    dict(so='3.5', lop='DichVuDuLich', sig='timDaCongBo(tieuChi: TieuChiTraCuu): DichVuDuLich[0..*]',
         muc_dich='Tìm các dịch vụ du lịch đã công bố khớp tiêu chí (SUC bước 4, BR01-1).',
         vao='tieuChi: TieuChiTraCuu (tuKhoa, diemDen, loai)', ra='Danh sách DichVuDuLich đã công bố khớp tiêu chí',
         du_lieu='DichVuDuLich (TenDichVu, KhuVucPhucVu, LoaiDichVu, TrangThaiCongBo); chỉ mục IX_DichVu_TimKiem',
         flow=model('timDaCongBo(tieuChi)', 'DichVuDuLich', 'DichVuDuLich',
                    *tim_tieu_chi('DichVuDuLich', 'TenDichVu', 'KhuVucPhucVu', 'LoaiDichVu', ('TrangThaiCongBo', 'Đã công bố')),
                    'danh sách dịch vụ')),
    dict(so='3.6', lop='NhaCungCapDichVu', sig='locDangHoatDong(dsMaNCC: Ma[0..*]): NhaCungCapDichVu[0..*]',
         muc_dich='Trong các nhà cung cấp của cơ sở, dịch vụ tìm được, chỉ giữ nhà cung cấp đã xác minh và đang hoạt động (BR01-1).',
         vao='dsMaNCC: Ma[0..*]', ra='Danh sách NhaCungCapDichVu đã xác minh, đang hoạt động',
         du_lieu='NhaCungCapDichVu (MaNhaCungCap, TrangThaiXacMinh, TrangThaiQuyenHoatDong)',
         flow=model('locDangHoatDong(dsMaNCC)', 'NhaCungCapDichVu', 'NhaCungCapDichVu',
                    [A('Nhận dsMaNCC'), chan('dsMaNCC có phần tử', 'dsMaNCC rỗng', 'Trả danh sách rỗng'),
                     A('Tạo truy vấn trên bảng NhaCungCapDichVu'), A('Thêm điều kiện: MaNhaCungCap thuộc dsMaNCC'),
                     A('Thêm điều kiện: TrangThaiXacMinh = “Đã xác minh”'),
                     A('Thêm điều kiện: TrangThaiQuyenHoatDong = “Đang hoạt động”')],
                    ghep('NhaCungCapDichVu') + [R('Trả danh sách kết quả')], 'danh sách nhà cung cấp đang hoạt động')),
    dict(so='A1.2', lop='DiaDiemDuLich', sig='timGanViTri(viTri: ToaDo, loaiCanTim: String): DiaDiemDuLich[0..*]',
         muc_dich='Tìm các địa điểm du lịch gần vị trí khách chọn trên bản đồ (luồng A1).',
         vao='viTri: ToaDo; loaiCanTim: String (có thể rỗng)', ra='Danh sách DiaDiemDuLich sắp theo khoảng cách tăng dần',
         du_lieu='DiaDiemDuLich (LoaiDiaDiem, ViDo, KinhDo)',
         flow=model('timGanViTri(viTri, loaiCanTim)', 'DiaDiemDuLich', 'DiaDiemDuLich',
                    *gan_vi_tri('DiaDiemDuLich', [neu('loaiCanTim có giá trị', 'loaiCanTim rỗng',
                                                      A('Thêm điều kiện: LoaiDiaDiem = loaiCanTim'))]),
                    'danh sách địa điểm gần vị trí')),
    dict(so='A1.3', lop='CoSoDichVu', sig='timGanViTri(viTri: ToaDo): CoSoDichVu[0..*]',
         muc_dich='Tìm các cơ sở dịch vụ đã công bố gần vị trí khách chọn trên bản đồ (luồng A1, BR01-1).',
         vao='viTri: ToaDo', ra='Danh sách CoSoDichVu đã công bố sắp theo khoảng cách tăng dần',
         du_lieu='CoSoDichVu (TrangThai, ViDo, KinhDo)',
         flow=model('timGanViTri(viTri)', 'CoSoDichVu', 'CoSoDichVu',
                    *gan_vi_tri('CoSoDichVu', [A('Thêm điều kiện: TrangThai = “Đã công bố”')]), 'danh sách cơ sở gần vị trí')),
    dict(so='6.2', lop='DiaDiemDuLich', sig='layChiTiet(ma: Ma): DiaDiemDuLich',
         muc_dich='Trả đầy đủ thông tin một địa điểm du lịch khách chọn xem (SUC bước 7).',
         vao='ma: Ma – mã địa điểm', ra='Đối tượng DiaDiemDuLich; null nếu không có', du_lieu='DiaDiemDuLich (mọi cột)',
         flow=model('layChiTiet(ma)', 'DiaDiemDuLich', 'DiaDiemDuLich', *chi_tiet('DiaDiemDuLich', 'MaDiaDiem'), 'thông tin địa điểm')),
    dict(so='6.3', lop='CoSoDichVu', sig='layChiTiet(ma: Ma): CoSoDichVu',
         muc_dich='Trả đầy đủ thông tin một cơ sở dịch vụ, gồm trạng thái công bố để Service kiểm tra E2 (SUC bước 7).',
         vao='ma: Ma – mã cơ sở', ra='Đối tượng CoSoDichVu; null nếu không có', du_lieu='CoSoDichVu (mọi cột)',
         flow=model('layChiTiet(ma)', 'CoSoDichVu', 'CoSoDichVu', *chi_tiet('CoSoDichVu', 'MaCoSo'), 'thông tin cơ sở')),
    dict(so='6.4', lop='DichVuDuLich', sig='layChiTiet(ma: Ma): DichVuDuLich',
         muc_dich='Trả đầy đủ thông tin một dịch vụ du lịch, gồm trạng thái công bố để Service kiểm tra E2 (SUC bước 7).',
         vao='ma: Ma – mã dịch vụ', ra='Đối tượng DichVuDuLich; null nếu không có', du_lieu='DichVuDuLich (mọi cột)',
         flow=model('layChiTiet(ma)', 'DichVuDuLich', 'DichVuDuLich', *chi_tiet('DichVuDuLich', 'MaDichVu'), 'thông tin dịch vụ')),
    dict(so='6.5', lop='DanhGiaDichVu', sig='layDanhGiaHienThi(ma: Ma): DanhGiaDichVu[0..*]',
         muc_dich='Trả các đánh giá đang hiển thị của khách đã dùng dịch vụ (SUC bước 7).',
         vao='ma: Ma – mã dịch vụ', ra='Danh sách DanhGiaDichVu đang hiển thị; phản hồi đã ẩn không trả về',
         du_lieu='DanhGiaDichVu (MaYeuCau, TrangThai, PhanHoiNCC, TrangThaiPhanHoi); YeuCauDatDichVu (MaYeuCau, MaDichVu)',
         flow=model('layDanhGiaHienThi(ma)', 'DanhGiaDichVu', 'DanhGiaDichVu, YeuCauDatDichVu',
                    [A('Nhận ma'), A('Tạo truy vấn trên bảng DanhGiaDichVu'), A('Kết nối bảng YeuCauDatDichVu theo MaYeuCau'),
                     A('Thêm điều kiện: YeuCauDatDichVu.MaDichVu = ma'), A('Thêm điều kiện: DanhGiaDichVu.TrangThai = “Hiển thị”')],
                    [A('Tạo danh sách kết quả rỗng'),
                     Loop('còn bản ghi chưa xét', 'đã xét hết bản ghi', [
                         A('Lấy bản ghi kế tiếp'), A('Tạo đối tượng DanhGiaDichVu từ bản ghi'),
                         neu('TrangThaiPhanHoi = “Ẩn”', 'TrangThaiPhanHoi khác “Ẩn”', A('Bỏ phanHoiNCC của đối tượng')),
                         A('Thêm đối tượng vào danh sách kết quả')]),
                     R('Trả danh sách kết quả')], 'danh sách đánh giá')),
    dict(so='6.6', lop='CauHoi', sig='layTheoMuc(ma: Ma): CauHoi[0..*]',
         muc_dich='Trả các câu hỏi đang hiển thị gắn với mục khách đang xem (SUC bước 7).',
         vao='ma: Ma – mã mục (địa điểm, cơ sở hoặc dịch vụ)', ra='Danh sách CauHoi đang hiển thị, mới nhất trước',
         du_lieu='CauHoi (MaMuc, TrangThai, ThoiDiemTao)',
         flow=model('layTheoMuc(ma)', 'CauHoi', 'CauHoi',
                    [A('Nhận ma'), A('Tạo truy vấn trên bảng CauHoi'), A('Thêm điều kiện: MaMuc = ma'),
                     A('Thêm điều kiện: TrangThai = “Hiển thị”'), A('Sắp xếp theo ThoiDiemTao giảm dần')],
                    ghep('CauHoi') + [R('Trả danh sách kết quả')], 'danh sách câu hỏi')),
    dict(so='6.7', lop='BaiKinhNghiem', sig='layTheoMuc(ma: Ma): BaiKinhNghiem[0..*]',
         muc_dich='Trả các bài kinh nghiệm đang hiển thị gắn với mục khách đang xem (SUC bước 7).',
         vao='ma: Ma – mã mục (địa điểm, cơ sở hoặc dịch vụ)', ra='Danh sách BaiKinhNghiem đang hiển thị, chuyến đi gần nhất trước',
         du_lieu='BaiKinhNghiem (MaMuc, TrangThai, NgayDi)',
         flow=model('layTheoMuc(ma)', 'BaiKinhNghiem', 'BaiKinhNghiem',
                    [A('Nhận ma'), A('Tạo truy vấn trên bảng BaiKinhNghiem'), A('Thêm điều kiện: MaMuc = ma'),
                     A('Thêm điều kiện: TrangThai = “Hiển thị”'), A('Sắp xếp theo NgayDi giảm dần')],
                    ghep('BaiKinhNghiem') + [R('Trả danh sách kết quả')], 'danh sách bài kinh nghiệm')),
]
# thuật toán ghi trong bảng: các bước của unit (bỏ làn bên gọi)
for u in U:
    u['algo'] = [n for k, n in u['flow'][1] if k != 0]
