"""Thiết kế 14 unit của UC01 – chỉ dựa trên nguồn đã có, không thêm bước tự nghĩ:
  [C3]  Phân tích động, Bảng 4 (thông điệp UC01) và sơ đồ giao tiếp UC01;
  [SUC] Đặc tả SUC UC01 (luồng chính, A1, A2, E1, E2, BR01-1);
  [4.7] Đặc tả lớp (tên, chữ ký, mô tả phương thức) và Bảng 4.81 (kiểm tra của ViewModel);
  [4.8] Cột của các bảng DiaDiemDuLich, CoSoDichVu, DichVuDuLich, NhaCungCapDichVu, DanhGiaDichVu,
        YeuCauDatDichVu, CauHoi, BaiKinhNghiem.
Mỗi bước trong 'algo' là một hành động hoặc một nút quyết định một điều kiện (then = [Đúng], else_ = [Sai])."""
from activity import A, R, If, Loop

HIEN = '“Hiển thị”'
CB = '“Đã công bố”'
KD = 'Không đổi dữ liệu.'
LOAI_TT = 'tham quan, lưu trú, ăn uống, di chuyển, dịch vụ khác'

U = {}


def tim(bang, cot_ten, cot_kv, cot_loai, cong_bo=None):
    st = [A(f'Khởi tạo truy vấn trên {bang}')]
    if cong_bo:
        st.append(A(f'Thêm điều kiện: {cong_bo} = {CB}'))
    st += [
        If('tuKhoa có giá trị', 'tuKhoa rỗng', [A(f'Thêm điều kiện: {cot_ten} chứa tuKhoa')], []),
        If('diemDen có giá trị', 'diemDen rỗng', [A(f'Thêm điều kiện: {cot_kv} = diemDen')], []),
        If('loai có giá trị', 'loai rỗng', [A(f'Thêm điều kiện: {cot_loai} = loai')], []),
        A('Thực hiện truy vấn'),
        R(f'Trả danh sách {bang}')]
    return st


def chi_tiet(bang, cot_ma, cot_tt=None):
    return [A(f'Đọc {bang} có {cot_ma} = ma'),
            If(f'Tìm thấy {bang}', 'không tìm thấy', [R(f'Trả {bang}')], [R('Trả rỗng')])]


def gan(ten):
    return [A('dsKetQua ← danh sách rỗng'),
            Loop(f'Còn {ten} chưa xét', 'đã xét hết', [
                A(f'd ← khoảng cách từ (ViDo, KinhDo) của {ten} tới viTri'),
                If('d ≤ bán kính tìm kiếm', 'xa hơn bán kính', [A(f'Thêm {ten} vào dsKetQua')], [])]),
            R('Trả dsKetQua')]


U['DiaDiemDuLich.layDanhSachDiemDen'] = dict(
    sig='DiaDiemDuLich.layDanhSachDiemDen(): DiaDiemDuLich[0..*]',
    chuc_nang='Trả danh sách điểm đến (tỉnh, thành, khu du lịch) để hiển thị ở tiêu chí tra cứu.',
    dau_vao='Không có.',
    dau_ra='DiaDiemDuLich[0..*] – mỗi phần tử có TenDiaDiem, KhuVuc; rỗng khi chưa có địa điểm.',
    tien='Không có.', hau=KD,
    du_lieu='Đọc DiaDiemDuLich (MaDiaDiem, TenDiaDiem, KhuVuc).',
    ngoai_le='Không có.',
    truy_vet='SUC UC01 bước 2; C3 thông điệp 1.2 (dsDiemDen); 4.7 Bảng 4.33.',
    algo=[A('Đọc MaDiaDiem, TenDiaDiem, KhuVuc của các DiaDiemDuLich'),
          R('Trả danh sách điểm đến')],
    ca=['KT1 – có ba địa điểm → trả đủ ba địa điểm với TenDiaDiem, KhuVuc.',
        'KT2 – bảng DiaDiemDuLich chưa có dòng nào → trả danh sách rỗng.'])

U['TraCuuThongTinService.kiemTraTieuChi'] = dict(
    sig='TraCuuThongTinService.kiemTraTieuChi(tieuChi: TieuChiTraCuu): Boolean',
    chuc_nang='Kiểm tra tiêu chí tra cứu khách gửi trước khi tìm (phương thức private của Service).',
    dau_vao='tieuChi: TieuChiTraCuu – tuKhoa, diemDen, loai; độ dài và văn bản thuần đã được ViewModel kiểm tra (4.7, Bảng 4.81).',
    dau_ra='Boolean – đúng khi tiêu chí hợp lệ; sai kèm loi (tiêu chí sai) để View báo lỗi tại tiêu chí đó.',
    tien='Không có.', hau=KD,
    du_lieu='Không truy cập cơ sở dữ liệu.',
    ngoai_le='Không ném lỗi; khi trả sai, hàm điều phối traCuu trả lỗi UC01-E1.',
    truy_vet=f'C3 thông điệp 3.2, E1; SUC UC01 bước 3 (nhập từ khóa hoặc chọn điểm đến, loại thông tin), bước 2 (loại thông tin: {LOAI_TT}); 4.7 Bảng 4.81.',
    algo=[A('loi ← danh sách rỗng'),
          If('tieuChi có ít nhất một giá trị', 'tieuChi rỗng', [], [A('Thêm tieuChi vào loi')]),
          If('loai thuộc {rỗng, ' + LOAI_TT + '}', 'ngoài danh mục', [], [A('Thêm loai vào loi')]),
          If('loi rỗng', 'loi có phần tử', [R('Trả đúng')], [R('Trả sai kèm loi')])],
    ca=['KT1 – tuKhoa “Huế”, diemDen và loai rỗng → đúng.',
        'KT2 – tuKhoa, diemDen, loai đều rỗng → sai, loi = [tieuChi].',
        'KT3 – loai = “lưu trú” → đúng.',
        'KT4 – loai = “mua sắm” (không thuộc danh mục) → sai, loi = [loai].'])

U['DiaDiemDuLich.timTheoTieuChi'] = dict(
    sig='DiaDiemDuLich.timTheoTieuChi(tieuChi: TieuChiTraCuu): DiaDiemDuLich[0..*]',
    chuc_nang='Tìm địa điểm du lịch theo tiêu chí tra cứu.',
    dau_vao='tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
    dau_ra='DiaDiemDuLich[0..*]; rỗng khi không có địa điểm thỏa tiêu chí.',
    tien='tieuChi đã qua kiemTraTieuChi.', hau=KD,
    du_lieu='Đọc DiaDiemDuLich (TenDiaDiem, KhuVuc, LoaiDiaDiem).',
    ngoai_le='Không có; danh sách rỗng dẫn tới A2 ở hàm điều phối.',
    truy_vet='C3 thông điệp 3.3; SUC UC01 bước 4; A2.',
    algo=tim('DiaDiemDuLich', 'TenDiaDiem', 'KhuVuc', 'LoaiDiaDiem'),
    ca=['KT1 – tuKhoa “Bà Nà” → trả các địa điểm có TenDiaDiem chứa “Bà Nà”.',
        'KT2 – diemDen “Đà Nẵng” → chỉ địa điểm có KhuVuc = Đà Nẵng.',
        'KT3 – loai “tham quan” → chỉ địa điểm có LoaiDiaDiem = tham quan.',
        'KT4 – không có địa điểm thỏa → danh sách rỗng.'])

U['CoSoDichVu.timDaCongBo'] = dict(
    sig='CoSoDichVu.timDaCongBo(tieuChi: TieuChiTraCuu): CoSoDichVu[0..*]',
    chuc_nang='Tìm cơ sở dịch vụ đã công bố theo tiêu chí tra cứu.',
    dau_vao='tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
    dau_ra='CoSoDichVu[0..*] (kèm MaNhaCungCap); rỗng khi không có cơ sở thỏa.',
    tien='tieuChi đã qua kiemTraTieuChi.', hau=KD,
    du_lieu='Đọc CoSoDichVu (TenCoSo, KhuVuc, LoaiHinh, TrangThai, MaNhaCungCap).',
    ngoai_le='Không có.',
    truy_vet='C3 thông điệp 3.4; SUC UC01 bước 4; BR01-1 (đã được duyệt).',
    algo=tim('CoSoDichVu', 'TenCoSo', 'KhuVuc', 'LoaiHinh', 'TrangThai'),
    ca=['KT1 – cơ sở “Đã công bố” có TenCoSo chứa tuKhoa → có trong kết quả.',
        'KT2 – cơ sở thỏa tiêu chí nhưng TrangThai = “Chờ duyệt” → không có trong kết quả.',
        'KT3 – diemDen “Huế”, loai “lưu trú” → chỉ cơ sở đã công bố có KhuVuc = Huế, LoaiHinh = lưu trú.',
        'KT4 – không có cơ sở thỏa → danh sách rỗng.'])

U['DichVuDuLich.timDaCongBo'] = dict(
    sig='DichVuDuLich.timDaCongBo(tieuChi: TieuChiTraCuu): DichVuDuLich[0..*]',
    chuc_nang='Tìm dịch vụ du lịch đã công bố theo tiêu chí tra cứu.',
    dau_vao='tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
    dau_ra='DichVuDuLich[0..*] (kèm MaNhaCungCap, GiaThamKhao); rỗng khi không có dịch vụ thỏa.',
    tien='tieuChi đã qua kiemTraTieuChi.', hau=KD,
    du_lieu='Đọc DichVuDuLich (TenDichVu, KhuVucPhucVu, LoaiDichVu, GiaThamKhao, TrangThaiCongBo, MaNhaCungCap).',
    ngoai_le='Không có.',
    truy_vet='C3 thông điệp 3.5; SUC UC01 bước 4, 5 (giá tham khảo); BR01-1.',
    algo=tim('DichVuDuLich', 'TenDichVu', 'KhuVucPhucVu', 'LoaiDichVu', 'TrangThaiCongBo'),
    ca=['KT1 – dịch vụ “Đã công bố” có TenDichVu chứa tuKhoa → có trong kết quả.',
        'KT2 – dịch vụ thỏa tiêu chí nhưng TrangThaiCongBo = “Ngừng công bố” → không có.',
        'KT3 – diemDen “Hội An” → chỉ dịch vụ đã công bố có KhuVucPhucVu = Hội An.',
        'KT4 – không có dịch vụ thỏa → danh sách rỗng.'])

U['NhaCungCapDichVu.locDangHoatDong'] = dict(
    sig='NhaCungCapDichVu.locDangHoatDong(dsMaNCC: Ma[0..*]): NhaCungCapDichVu[0..*]',
    chuc_nang='Lọc danh sách nhà cung cấp, chỉ giữ nhà cung cấp đã xác minh và đang hoạt động.',
    dau_vao='dsMaNCC: Ma[0..*] – mã nhà cung cấp của các cơ sở, dịch vụ vừa tìm được.',
    dau_ra='NhaCungCapDichVu[0..*] thỏa BR01-1; rỗng khi không có nhà cung cấp nào thỏa.',
    tien='Không có.', hau=KD,
    du_lieu='Đọc NhaCungCapDichVu (MaNhaCungCap, TrangThaiXacMinh, TrangThaiQuyenHoatDong).',
    ngoai_le='Không có.',
    truy_vet='C3 thông điệp 3.6; SUC UC01 bước 4; BR01-1; 4.7 Bảng 4.74.',
    algo=[A('Khởi tạo truy vấn trên NhaCungCapDichVu'),
          A('Thêm điều kiện: MaNhaCungCap thuộc dsMaNCC'),
          A('Thêm điều kiện: TrangThaiXacMinh = “Đã xác minh”'),
          A('Thêm điều kiện: TrangThaiQuyenHoatDong = “Đang hoạt động”'),
          A('Thực hiện truy vấn'),
          R('Trả danh sách NhaCungCapDichVu')],
    ca=['KT1 – nhà cung cấp “Đã xác minh”, “Đang hoạt động” → có trong kết quả.',
        'KT2 – nhà cung cấp “Chờ xác minh” → không có.',
        'KT3 – nhà cung cấp “Đã xác minh”, “Tạm đình chỉ” → không có.',
        'KT4 – dsMaNCC rỗng → danh sách rỗng.'])

U['DiaDiemDuLich.layChiTiet'] = dict(
    sig='DiaDiemDuLich.layChiTiet(ma: Ma): DiaDiemDuLich',
    chuc_nang='Trả đầy đủ thông tin một địa điểm du lịch theo mã.',
    dau_vao='ma: Ma – mã địa điểm khách chọn.',
    dau_ra='DiaDiemDuLich (tên, loại, khu vực, địa chỉ, mô tả, vị trí); rỗng khi không có địa điểm mang mã này.',
    tien='Không có.', hau=KD,
    du_lieu='Đọc DiaDiemDuLich (TenDiaDiem, LoaiDiaDiem, KhuVuc, DiaChi, MoTa, ViDo, KinhDo) theo MaDiaDiem.',
    ngoai_le='Không ném lỗi; kết quả rỗng được hàm điều phối xemChiTiet báo UC01-E2.',
    truy_vet='C3 thông điệp 6.2 [địa điểm]; SUC UC01 bước 7; E2.',
    algo=chi_tiet('DiaDiemDuLich', 'MaDiaDiem'),
    ca=['KT1 – ma của địa điểm có trong bảng → trả địa điểm đó.',
        'KT2 – ma không có trong bảng → rỗng.'])

U['CoSoDichVu.layChiTiet'] = dict(
    sig='CoSoDichVu.layChiTiet(ma: Ma): CoSoDichVu',
    chuc_nang='Trả đầy đủ thông tin một cơ sở dịch vụ theo mã.',
    dau_vao='ma: Ma – mã cơ sở khách chọn.',
    dau_ra='CoSoDichVu (tên, loại hình, địa chỉ, vị trí, số điện thoại, giờ mở cửa, tiện ích, ảnh); rỗng khi không có bản ghi mang mã này.',
    tien='Không có.', hau=KD,
    du_lieu='Đọc CoSoDichVu (TenCoSo, LoaiHinh, DiaChi, ViDo, KinhDo, SoDienThoai, GioMoCua, TienIch, ảnh, TrangThai) theo MaCoSo.',
    ngoai_le='Không có. Hàm điều phối xemChiTiet xét TrangThai của kết quả để báo UC01-E2 (khung break trên sequence diagram).',
    truy_vet='C3 thông điệp 6.3 [cơ sở]; SUC UC01 bước 7; 4.7 Bảng 4.65.',
    algo=chi_tiet('CoSoDichVu', 'MaCoSo', 'TrangThai'),
    ca=['KT1 – ma của cơ sở có trong bảng → trả cơ sở đó, kèm TrangThai.',
        'KT2 – ma không có trong bảng → rỗng.'])

U['DichVuDuLich.layChiTiet'] = dict(
    sig='DichVuDuLich.layChiTiet(ma: Ma): DichVuDuLich',
    chuc_nang='Trả đầy đủ thông tin một dịch vụ du lịch theo mã.',
    dau_vao='ma: Ma – mã dịch vụ khách chọn.',
    dau_ra='DichVuDuLich (tên, loại, mô tả, giá tham khảo, thời gian phục vụ, điều kiện phục vụ); rỗng khi không có bản ghi mang mã này.',
    tien='Không có.', hau=KD,
    du_lieu='Đọc DichVuDuLich (TenDichVu, LoaiDichVu, MoTa, GiaThamKhao, ThoiGianPhucVu, DieuKienPhucVu, TrangThaiCongBo) theo MaDichVu.',
    ngoai_le='Không có. Hàm điều phối xemChiTiet xét TrangThaiCongBo của kết quả để báo UC01-E2 (khung break trên sequence diagram).',
    truy_vet='C3 thông điệp 6.4 [dịch vụ]; SUC UC01 bước 7; 4.7 Bảng 4.66.',
    algo=chi_tiet('DichVuDuLich', 'MaDichVu', 'TrangThaiCongBo'),
    ca=['KT1 – ma của dịch vụ có trong bảng → trả dịch vụ đó, kèm TrangThaiCongBo.',
        'KT2 – ma không có trong bảng → rỗng.'])

U['DanhGiaDichVu.layDanhGiaHienThi'] = dict(
    sig='DanhGiaDichVu.layDanhGiaHienThi(ma: Ma): DanhGiaDichVu[0..*]',
    chuc_nang='Trả danh sách đánh giá đang hiển thị của một dịch vụ.',
    dau_vao='ma: Ma – mã dịch vụ.',
    dau_ra='DanhGiaDichVu[0..*] (số sao, nội dung, phản hồi của nhà cung cấp); rỗng khi chưa có đánh giá hiển thị.',
    tien='Không có.', hau=KD,
    du_lieu='Đọc DanhGiaDichVu (SoSao, NoiDung, TrangThai, PhanHoiNCC) nối YeuCauDatDichVu (MaDichVu) qua MaYeuCau.',
    ngoai_le='Không có.',
    truy_vet='C3 thông điệp 6.5; SUC UC01 bước 7 (đánh giá của khách đã dùng).',
    algo=[A('Khởi tạo truy vấn DanhGiaDichVu nối YeuCauDatDichVu'),
          A('Thêm điều kiện: YeuCauDatDichVu.MaDichVu = ma'),
          A(f'Thêm điều kiện: DanhGiaDichVu.TrangThai = {HIEN}'),
          A('Thực hiện truy vấn'),
          R('Trả danh sách đánh giá')],
    ca=['KT1 – dịch vụ có một đánh giá “Hiển thị” và một đánh giá “Ẩn” → chỉ trả đánh giá hiển thị.',
        'KT2 – dịch vụ chưa có đánh giá → danh sách rỗng.'])

for cls, cot, so, nd in (('CauHoi', 'NoiDung, ThoiDiemTao', '6.6', 'câu hỏi'),
                         ('BaiKinhNghiem', 'TieuDe, NoiDung, NgayDi', '6.7', 'bài kinh nghiệm')):
    U[f'{cls}.layTheoMuc'] = dict(
        sig=f'{cls}.layTheoMuc(ma: Ma): {cls}[0..*]',
        chuc_nang=f'Trả danh sách {nd} đang hiển thị theo mục.',
        dau_vao='ma: Ma – mã mục (địa điểm, cơ sở, dịch vụ) khách đang xem.',
        dau_ra=f'{cls}[0..*]; rỗng khi mục chưa có {nd} hiển thị.',
        tien='Không có.', hau=KD,
        du_lieu=f'Đọc {cls} ({cot}, TrangThai, MaMuc).',
        ngoai_le='Không có.',
        truy_vet=f'C3 thông điệp {so}; SUC UC01 bước 7 (câu hỏi và kinh nghiệm của người đã đi).',
        algo=[A(f'Khởi tạo truy vấn {cls}'),
              A('Thêm điều kiện: MaMuc = ma'),
              A(f'Thêm điều kiện: TrangThai = {HIEN}'),
              A('Thực hiện truy vấn'),
              R(f'Trả danh sách {nd}')],
        ca=[f'KT1 – mục có một {nd} “Hiển thị” và một {nd} “Ẩn” → chỉ trả {nd} hiển thị.',
            f'KT2 – mục chưa có {nd} → danh sách rỗng.'])

U['DiaDiemDuLich.timGanViTri'] = dict(
    sig='DiaDiemDuLich.timGanViTri(viTri: ToaDo, loaiCanTim: String): DiaDiemDuLich[0..*]',
    chuc_nang='Tìm danh sách địa điểm du lịch gần vị trí; lọc theo loại khi có loaiCanTim (UC01 không truyền, UC13 có truyền).',
    dau_vao='viTri: ToaDo – vị trí khách chọn trên bản đồ; loaiCanTim: String – có thể rỗng.',
    dau_ra='DiaDiemDuLich[0..*] trong bán kính tìm kiếm; rỗng khi không có.',
    tien='Không có.', hau=KD,
    du_lieu='Đọc DiaDiemDuLich (TenDiaDiem, LoaiDiaDiem, ViDo, KinhDo).',
    ngoai_le='Không có.',
    truy_vet='C3 thông điệp A1.2; SUC UC01 A1; 4.7 Bảng 4.33.',
    algo=[A('Khởi tạo truy vấn trên DiaDiemDuLich'),
          If('loaiCanTim có giá trị', 'loaiCanTim rỗng', [A('Thêm điều kiện: LoaiDiaDiem = loaiCanTim')], []),
          A('Thực hiện truy vấn'),
          *gan('địa điểm')],
    ca=['KT1 – một địa điểm trong bán kính, một địa điểm ngoài bán kính → chỉ trả địa điểm trong bán kính.',
        'KT2 – loaiCanTim “bãi biển” → chỉ trả địa điểm loại bãi biển trong bán kính.',
        'KT3 – không có địa điểm trong bán kính → danh sách rỗng.'])

U['CoSoDichVu.timGanViTri'] = dict(
    sig='CoSoDichVu.timGanViTri(viTri: ToaDo): CoSoDichVu[0..*]',
    chuc_nang='Tìm danh sách cơ sở dịch vụ đã công bố gần vị trí.',
    dau_vao='viTri: ToaDo – vị trí khách chọn trên bản đồ.',
    dau_ra='CoSoDichVu[0..*] đã công bố trong bán kính tìm kiếm; rỗng khi không có.',
    tien='Không có.', hau=KD,
    du_lieu='Đọc CoSoDichVu (TenCoSo, LoaiHinh, ViDo, KinhDo, TrangThai).',
    ngoai_le='Không có.',
    truy_vet='C3 thông điệp A1.3; SUC UC01 A1; BR01-1.',
    algo=[A('Khởi tạo truy vấn trên CoSoDichVu'),
          A(f'Thêm điều kiện: TrangThai = {CB}'),
          A('Thực hiện truy vấn'),
          *gan('cơ sở')],
    ca=['KT1 – cơ sở đã công bố trong bán kính → có trong kết quả.',
        'KT2 – cơ sở trong bán kính nhưng TrangThai = “Chờ duyệt” → không có.',
        'KT3 – cơ sở đã công bố ngoài bán kính → không có.'])

FIELD = [('Tên, chữ ký', 'sig'), ('Chức năng', 'chuc_nang'), ('Đầu vào', 'dau_vao'), ('Đầu ra', 'dau_ra'),
         ('Tiền điều kiện', 'tien'), ('Hậu điều kiện', 'hau'), ('Dữ liệu', 'du_lieu'), ('Thuật toán', None),
         ('Ngoại lệ', 'ngoai_le'), ('Truy vết', 'truy_vet'), ('Được gọi bởi', None), ('Ca kiểm thử', 'ca')]
