"""Thiết kế mới 14 unit của UC01. Căn cứ: đặc tả SUC UC01 (luồng chính, A1, A2, E1, E2, BR01-1), chữ ký lớp ở 4.7,
cột bảng ở 4.8. Mỗi unit gồm các mục của mẫu thiết kế và cây thuật toán 'algo' (activity.py: A, R, If, Loop);
mục Thuật toán trong bảng và activity diagram cùng sinh từ cây này.
Quy ước: mỗi nút quyết định chỉ một điều kiện; nhánh then = [Đúng], else_ = [Sai]."""
from activity import A, R, If, Loop

HIEN = '“Hiển thị”'
CB = '“Đã công bố”'
KD = 'Không đổi dữ liệu.'


def chuan_tu_khoa():
    return [A('tuKhoa ← tieuChi.tuKhoa đã cắt khoảng trắng hai đầu'),
            A('diemDen ← tieuChi.diemDen đã cắt khoảng trắng hai đầu')]


def loc_tu_khoa(cot):
    return If('tuKhoa có giá trị', 'tuKhoa rỗng', [
        A('dsTu ← tách tuKhoa theo khoảng trắng'),
        Loop('Còn từ chưa xét trong dsTu', 'đã xét hết', [
            A(f'Thêm điều kiện: {cot} chứa từ đang xét')])], [])


def gan_vi_tri(ent):
    return [A(f'dsKetQua ← danh sách rỗng'),
            Loop(f'Còn {ent} chưa xét', 'đã xét hết', [
                A('d ← khoảng cách Haversine từ (ViDo, KinhDo) tới viTri'),
                If('d ≤ 10 km', 'd > 10 km', [A(f'Thêm ({ent}, d) vào dsKetQua')], [])]),
            A('Sắp dsKetQua theo d tăng dần'),
            R('Trả dsKetQua')]


KHUNG = [A('dVi ← 0,09° (khoảng 10 km theo vĩ độ)'),
         A('dKinh ← 0,09° / cos(vĩ độ của viTri) (khoảng 10 km theo kinh độ)')]
KHUNG_DK = [A('Thêm điều kiện: ViDo trong [vĩ độ − dVi; vĩ độ + dVi]'),
            A('Thêm điều kiện: KinhDo trong [kinh độ − dKinh; kinh độ + dKinh]')]


U = {}

# ---------------------------------------------------------------------------------------------- 1
U['DiaDiemDuLich.layDanhSachDiemDen'] = dict(
    sig='DiaDiemDuLich.layDanhSachDiemDen(): DiaDiemDuLich[0..*]',
    chuc_nang='Lấy danh sách điểm đến (tỉnh, thành, khu du lịch) để khách chọn khi nhập tiêu chí tra cứu.',
    dau_vao='Không có.',
    dau_ra='DiaDiemDuLich[0..*] gồm MaDiaDiem, TenDiaDiem, KhuVuc; chỉ địa điểm có khu vực; sắp theo KhuVuc rồi TenDiaDiem; rỗng khi chưa có địa điểm nào.',
    tien='Không có.',
    hau=KD,
    du_lieu='Đọc DiaDiemDuLich (MaDiaDiem, TenDiaDiem, KhuVuc), chỉ đọc, không theo dõi thay đổi.',
    ngoai_le='Không có; danh sách rỗng là hợp lệ (View hiển thị ô điểm đến trống).',
    truy_vet='UC01 bước 2 (luồng chính); thông điệp 1.1.2.',
    algo=[
        A('dsKetQua ← danh sách rỗng'),
        A('Đọc MaDiaDiem, TenDiaDiem, KhuVuc của mọi DiaDiemDuLich'),
        If('Có ít nhất một bản ghi', 'bảng rỗng', [
            Loop('Còn địa điểm chưa xét', 'đã xét hết', [
                If('KhuVuc của địa điểm có giá trị', 'KhuVuc rỗng', [A('Thêm địa điểm vào dsKetQua')], [])]),
            A('Sắp dsKetQua theo TenDiaDiem tăng dần'),
            A('Sắp ổn định dsKetQua theo KhuVuc tăng dần'),
            R('Trả dsKetQua')],
           [R('Trả dsKetQua rỗng')])],
    ca=['KT1 – có “Huế” (KhuVuc Thừa Thiên Huế), “Bà Nà” (Đà Nẵng), “Mỹ Khê” (Đà Nẵng) → trả Bà Nà, Mỹ Khê, Huế.',
        'KT2 – có một địa điểm KhuVuc rỗng → địa điểm đó không có trong kết quả.',
        'KT3 – bảng DiaDiemDuLich rỗng → trả danh sách rỗng.'])

# ---------------------------------------------------------------------------------------------- 2
U['TraCuuThongTinService.kiemTraTieuChi'] = dict(
    sig='TraCuuThongTinService.kiemTraTieuChi(tieuChi: TieuChiTraCuu): Boolean',
    chuc_nang='Kiểm tra tiêu chí tra cứu khách nhập trước khi tìm; phương thức private của Service.',
    dau_vao='tieuChi: TieuChiTraCuu – tuKhoa: String, diemDen: String, loai: String; mỗi trường có thể rỗng.',
    dau_ra='Boolean – đúng khi không vi phạm quy tắc nào; sai kèm loi (danh sách trường vi phạm và lý do) để View báo lỗi tại trường, giữ dữ liệu đã nhập.',
    tien='Không có.',
    hau=KD,
    du_lieu='Không truy cập cơ sở dữ liệu.',
    ngoai_le='Không ném lỗi; khi trả sai, hàm điều phối traCuu trả KetQua.loi(UC01-E1) và không tìm.',
    truy_vet='UC01-E1; thông điệp 3.2.',
    algo=[
        A('loi ← danh sách rỗng'),
        If('tieuChi có giá trị', 'tieuChi rỗng', [
            *chuan_tu_khoa(),
            A('soTieuChi ← số trường có giá trị trong tuKhoa, diemDen, loai'),
            If('soTieuChi = 0', 'có tiêu chí', [A('Thêm (tieuChi, “cần ít nhất một tiêu chí”) vào loi')], []),
            If('Độ dài tuKhoa ≤ 200 ký tự', 'quá dài', [], [A('Thêm (tuKhoa, “tối đa 200 ký tự”) vào loi')]),
            If('Độ dài diemDen ≤ 200 ký tự', 'quá dài', [], [A('Thêm (diemDen, “tối đa 200 ký tự”) vào loi')]),
            If('loai có giá trị', 'loai rỗng', [
                If('loai thuộc {Địa điểm, Cơ sở, Dịch vụ}', 'ngoài danh mục', [], [A('Thêm (loai, “không thuộc danh mục”) vào loi')])], []),
            If('loi rỗng', 'loi có phần tử', [R('Trả đúng')], [R('Trả sai kèm loi')])],
           [A('Thêm (tieuChi, “cần ít nhất một tiêu chí”) vào loi'), R('Trả sai kèm loi')])],
    ca=['KT1 – tuKhoa “  Huế ”, diemDen, loai rỗng → đúng (tuKhoa được cắt thành “Huế”).',
        'KT2 – tieuChi rỗng → sai, loi = [tieuChi].',
        'KT3 – cả ba trường rỗng hoặc chỉ có khoảng trắng → sai, loi = [tieuChi].',
        'KT4 – tuKhoa dài 200 ký tự → đúng; 201 ký tự → sai, loi = [tuKhoa] (biên).',
        'KT5 – diemDen dài 201 ký tự → sai, loi = [diemDen].',
        'KT6 – loai = “Cơ sở” → đúng; loai = “Nhà hàng” → sai, loi = [loai].',
        'KT7 – tuKhoa 201 ký tự và loai = “Nhà hàng” → sai, loi có cả tuKhoa và loai.'])

# ---------------------------------------------------------------------------------------------- 3
U['DiaDiemDuLich.timTheoTieuChi'] = dict(
    sig='DiaDiemDuLich.timTheoTieuChi(tieuChi: TieuChiTraCuu): DiaDiemDuLich[0..*]',
    chuc_nang='Tìm địa điểm du lịch có tên chứa các từ khóa và thuộc điểm đến khách chọn.',
    dau_vao='tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
    dau_ra='DiaDiemDuLich[0..*], tối đa 50 bản ghi, sắp theo TenDiaDiem; rỗng khi không có địa điểm khớp.',
    tien='tieuChi đã qua kiemTraTieuChi.',
    hau=KD,
    du_lieu='Đọc DiaDiemDuLich (MaDiaDiem, TenDiaDiem, LoaiDiaDiem, KhuVuc, ViDo, KinhDo).',
    ngoai_le='Không có; kết quả rỗng là hợp lệ (hàm điều phối hiển thị A2).',
    truy_vet='UC01 bước 4; UC01-A2; thông điệp 3.3.',
    algo=[
        *chuan_tu_khoa(),
        A('Khởi tạo truy vấn trên DiaDiemDuLich'),
        loc_tu_khoa('TenDiaDiem'),
        If('diemDen có giá trị', 'diemDen rỗng', [A('Thêm điều kiện: KhuVuc = diemDen')], []),
        A('Sắp theo TenDiaDiem tăng dần, lấy tối đa 50 bản ghi'),
        A('Thực hiện truy vấn, nhận dsDiaDiem'),
        R('Trả dsDiaDiem')],
    ca=['KT1 – tuKhoa “biển xanh”, diemDen rỗng → chỉ địa điểm có TenDiaDiem chứa cả “biển” và “xanh”.',
        'KT2 – tuKhoa rỗng, diemDen “Đà Nẵng” → chỉ địa điểm có KhuVuc = Đà Nẵng.',
        'KT3 – tuKhoa “biển”, diemDen “Đà Nẵng” → địa điểm thỏa cả hai điều kiện.',
        'KT4 – có 60 địa điểm khớp → trả đúng 50 địa điểm đầu theo TenDiaDiem (biên).',
        'KT5 – không có địa điểm khớp → danh sách rỗng.'])

# ---------------------------------------------------------------------------------------------- 4
U['CoSoDichVu.timDaCongBo'] = dict(
    sig='CoSoDichVu.timDaCongBo(tieuChi: TieuChiTraCuu): CoSoDichVu[0..*]',
    chuc_nang='Tìm cơ sở dịch vụ đã công bố có tên chứa các từ khóa và thuộc điểm đến khách chọn.',
    dau_vao='tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
    dau_ra='CoSoDichVu[0..*] kèm MaNhaCungCap để hàm điều phối lọc nhà cung cấp, tối đa 50 bản ghi; rỗng khi không có cơ sở khớp.',
    tien='tieuChi đã qua kiemTraTieuChi.',
    hau=KD,
    du_lieu='Đọc CoSoDichVu (MaCoSo, TenCoSo, LoaiHinh, KhuVuc, ViDo, KinhDo, TrangThai, MaNhaCungCap).',
    ngoai_le='Không có; kết quả rỗng là hợp lệ.',
    truy_vet='UC01 bước 4; BR01-1 (chỉ cơ sở đã được duyệt); thông điệp 3.4.',
    algo=[
        *chuan_tu_khoa(),
        A(f'Khởi tạo truy vấn trên CoSoDichVu với điều kiện TrangThai = {CB}'),
        loc_tu_khoa('TenCoSo'),
        If('diemDen có giá trị', 'diemDen rỗng', [A('Thêm điều kiện: KhuVuc = diemDen')], []),
        A('Sắp theo TenCoSo tăng dần, lấy tối đa 50 bản ghi'),
        A('Thực hiện truy vấn, nhận dsCoSo kèm MaNhaCungCap'),
        R('Trả dsCoSo')],
    ca=['KT1 – cơ sở “Đã công bố” có TenCoSo chứa tuKhoa → có trong kết quả, kèm MaNhaCungCap.',
        'KT2 – cơ sở khớp tuKhoa nhưng TrangThai = “Chờ duyệt” hoặc “Ngừng công bố” → không có.',
        'KT4 – tuKhoa rỗng, diemDen “Huế” → chỉ cơ sở đã công bố có KhuVuc = Huế.',
        'KT5 – không có cơ sở khớp → danh sách rỗng.'])

# ---------------------------------------------------------------------------------------------- 5
U['NhaCungCapDichVu.locDangHoatDong'] = dict(
    sig='NhaCungCapDichVu.locDangHoatDong(dsMaNCC: Ma[0..*]): NhaCungCapDichVu[0..*]',
    chuc_nang='Từ danh sách mã nhà cung cấp, giữ lại những nhà cung cấp đã xác minh và đang hoạt động (BR01-1).',
    dau_vao='dsMaNCC: Ma[0..*] – mã nhà cung cấp của các cơ sở, dịch vụ vừa tìm được; có thể trùng, có thể rỗng.',
    dau_ra='NhaCungCapDichVu[0..*], mỗi nhà cung cấp một lần; rỗng khi dsMaNCC rỗng hoặc không nhà cung cấp nào thỏa.',
    tien='Không có.',
    hau=KD,
    du_lieu='Đọc NhaCungCapDichVu (MaNhaCungCap, TrangThaiXacMinh, TrangThaiQuyenHoatDong).',
    ngoai_le='Không có.',
    truy_vet='UC01 bước 4; BR01-1; thông điệp 3.6.',
    algo=[
        If('dsMaNCC có phần tử', 'dsMaNCC rỗng', [
            A('dsMa ← dsMaNCC đã bỏ mã trùng'),
            A('Đọc NhaCungCapDichVu có MaNhaCungCap thuộc dsMa'),
            A('dsKetQua ← danh sách rỗng'),
            Loop('Còn nhà cung cấp chưa xét', 'đã xét hết', [
                If('TrangThaiXacMinh = “Đã xác minh”', 'chưa xác minh hoặc bị từ chối', [
                    If('TrangThaiQuyenHoatDong = “Đang hoạt động”', 'tạm đình chỉ hoặc bị thu hồi',
                       [A('Thêm nhà cung cấp vào dsKetQua')], [])], [])]),
            R('Trả dsKetQua')],
           [R('Trả danh sách rỗng')])],
    ca=['KT1 – dsMaNCC = [1, 2, 3, 1]; NCC 1 đã xác minh, đang hoạt động; NCC 2 đã xác minh, tạm đình chỉ; NCC 3 chờ xác minh → trả [NCC 1], một lần.',
        'KT2 – mọi nhà cung cấp đều bị thu hồi → danh sách rỗng.',
        'KT3 – dsMaNCC rỗng → danh sách rỗng, không đọc cơ sở dữ liệu.'])

# ---------------------------------------------------------------------------------------------- 6
U['DichVuDuLich.timDaCongBo'] = dict(
    sig='DichVuDuLich.timDaCongBo(tieuChi: TieuChiTraCuu): DichVuDuLich[0..*]',
    chuc_nang='Tìm dịch vụ du lịch đã công bố có tên chứa các từ khóa và phục vụ ở điểm đến khách chọn.',
    dau_vao='tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
    dau_ra='DichVuDuLich[0..*] kèm MaNhaCungCap, GiaThamKhao, tối đa 50 bản ghi; rỗng khi không có dịch vụ khớp.',
    tien='tieuChi đã qua kiemTraTieuChi.',
    hau=KD,
    du_lieu='Đọc DichVuDuLich (MaDichVu, TenDichVu, LoaiDichVu, MoTa, KhuVucPhucVu, GiaThamKhao, TrangThaiCongBo, MaNhaCungCap).',
    ngoai_le='Không có; kết quả rỗng là hợp lệ.',
    truy_vet='UC01 bước 4, 5 (giá tham khảo); BR01-1; thông điệp 3.5.',
    algo=[
        *chuan_tu_khoa(),
        A(f'Khởi tạo truy vấn trên DichVuDuLich với điều kiện TrangThaiCongBo = {CB}'),
        loc_tu_khoa('TenDichVu'),
        If('diemDen có giá trị', 'diemDen rỗng', [A('Thêm điều kiện: KhuVucPhucVu = diemDen')], []),
        A('Sắp theo TenDichVu tăng dần, lấy tối đa 50 bản ghi'),
        A('Thực hiện truy vấn, nhận dsDichVu kèm MaNhaCungCap, GiaThamKhao'),
        R('Trả dsDichVu')],
    ca=['KT1 – dịch vụ “Đã công bố” có TenDichVu chứa tuKhoa → có trong kết quả, kèm GiaThamKhao.',
        'KT2 – dịch vụ khớp tuKhoa nhưng TrangThaiCongBo = “Chờ duyệt” → không có.',
        'KT3 – tuKhoa rỗng, diemDen “Hội An” → chỉ dịch vụ đã công bố có KhuVucPhucVu = Hội An.',
        'KT4 – không có dịch vụ khớp → danh sách rỗng.'])

# ---------------------------------------------------------------------------------------------- 7
U['DiaDiemDuLich.layChiTiet'] = dict(
    sig='DiaDiemDuLich.layChiTiet(ma: Ma): DiaDiemDuLich',
    chuc_nang='Lấy đầy đủ thông tin một địa điểm du lịch để hiển thị trang chi tiết.',
    dau_vao='ma: Ma – mã địa điểm khách chọn.',
    dau_ra='DiaDiemDuLich (tên, loại, khu vực, địa chỉ, mô tả, viTri); viTri rỗng khi địa điểm chưa có tọa độ; rỗng khi ma không hợp lệ hoặc không tồn tại.',
    tien='Không có.',
    hau=KD,
    du_lieu='Đọc DiaDiemDuLich (mọi cột) theo MaDiaDiem.',
    ngoai_le='Không ném lỗi; kết quả rỗng được hàm điều phối xemChiTiet trả KetQua.loi(UC01-E2).',
    truy_vet='UC01 bước 7; UC01-E2; thông điệp 6.2.',
    algo=[
        If('ma > 0', 'ma ≤ 0', [
            A('Đọc DiaDiemDuLich có MaDiaDiem = ma'),
            If('Tìm thấy địa điểm', 'không tìm thấy', [
                If('Địa điểm có tọa độ (ViDo, KinhDo)', 'chưa có tọa độ',
                   [A('viTri ← ToaDo(ViDo, KinhDo)')], [A('viTri ← rỗng (trang chi tiết không ghim bản đồ)')]),
                R('Trả DiaDiemDuLich')],
               [R('Trả rỗng')])],
           [R('Trả rỗng')])],
    ca=['KT1 – ma của địa điểm có tọa độ → trả địa điểm, viTri có giá trị.',
        'KT2 – địa điểm chưa có ViDo, KinhDo → trả địa điểm, viTri rỗng.',
        'KT3 – ma không tồn tại → rỗng.',
        'KT4 – ma = 0 → rỗng, không đọc cơ sở dữ liệu.'])


def chi_tiet_cong_bo(ent, ma_col, tt_col, them=None):
    body = [
        If(f'{tt_col} = {CB}', 'chưa hoặc ngừng công bố', [
            If('Nhà cung cấp có TrangThaiXacMinh = “Đã xác minh”', 'chưa xác minh', [
                If('Nhà cung cấp có TrangThaiQuyenHoatDong = “Đang hoạt động”', 'tạm đình chỉ hoặc bị thu hồi',
                   (them or []) + [R(f'Trả {ent}')], [R('Trả rỗng')])],
               [R('Trả rỗng')])],
           [R('Trả rỗng')])]
    return [
        If('ma > 0', 'ma ≤ 0', [
            A(f'Đọc {ent} có {ma_col} = ma kèm NhaCungCapDichVu sở hữu'),
            If(f'Tìm thấy {ent}', 'không tìm thấy', body, [R('Trả rỗng')])],
           [R('Trả rỗng')])]


# ---------------------------------------------------------------------------------------------- 8
U['CoSoDichVu.layChiTiet'] = dict(
    sig='CoSoDichVu.layChiTiet(ma: Ma): CoSoDichVu',
    chuc_nang='Lấy đầy đủ thông tin một cơ sở dịch vụ để hiển thị, chỉ khi cơ sở đã công bố và nhà cung cấp đã xác minh, đang hoạt động.',
    dau_vao='ma: Ma – mã cơ sở khách chọn.',
    dau_ra='CoSoDichVu (tên, loại hình, địa chỉ, viTri, số điện thoại, giờ mở cửa, tiện ích, ảnh); rỗng khi không thỏa.',
    tien='Không có.',
    hau=KD,
    du_lieu='Đọc CoSoDichVu (mọi cột) theo MaCoSo, kèm NhaCungCapDichVu (TrangThaiXacMinh, TrangThaiQuyenHoatDong).',
    ngoai_le='Không ném lỗi; kết quả rỗng được hàm điều phối trả KetQua.loi(UC01-E2).',
    truy_vet='UC01 bước 7; UC01-E2; BR01-1; thông điệp 6.3.',
    algo=chi_tiet_cong_bo('CoSoDichVu', 'MaCoSo', 'TrangThai', [
        If('Có AnhKhoaTep', 'chưa có ảnh', [A('anh ← đường dẫn tải ảnh theo AnhKhoaTep')], [A('anh ← ảnh mặc định')])]),
    ca=['KT1 – cơ sở “Đã công bố”, nhà cung cấp đã xác minh, đang hoạt động, có ảnh → trả cơ sở kèm đường dẫn ảnh.',
        'KT2 – như KT1 nhưng chưa có ảnh → trả cơ sở, anh là ảnh mặc định.',
        'KT3 – cơ sở “Ngừng công bố” → rỗng.',
        'KT4 – nhà cung cấp “Chờ xác minh” → rỗng.',
        'KT5 – nhà cung cấp “Tạm đình chỉ” → rỗng.',
        'KT6 – ma không tồn tại → rỗng; ma = 0 → rỗng, không đọc cơ sở dữ liệu.'])

# ---------------------------------------------------------------------------------------------- 9
U['DichVuDuLich.layChiTiet'] = dict(
    sig='DichVuDuLich.layChiTiet(ma: Ma): DichVuDuLich',
    chuc_nang='Lấy đầy đủ thông tin một dịch vụ để hiển thị, kèm các cơ sở đang công bố cung cấp dịch vụ; chỉ khi dịch vụ đã công bố và nhà cung cấp đã xác minh, đang hoạt động.',
    dau_vao='ma: Ma – mã dịch vụ khách chọn.',
    dau_ra='DichVuDuLich (tên, loại, mô tả, giá tham khảo, thời gian và điều kiện phục vụ, dsCoSo); rỗng khi không thỏa.',
    tien='Không có.',
    hau=KD,
    du_lieu='Đọc DichVuDuLich (mọi cột) theo MaDichVu, kèm NhaCungCapDichVu; đọc CoSoCungCapDichVu nối CoSoDichVu (TenCoSo, DiaChi, ViDo, KinhDo, TrangThai).',
    ngoai_le='Không ném lỗi; kết quả rỗng được hàm điều phối trả KetQua.loi(UC01-E2).',
    truy_vet='UC01 bước 7; UC01-E2; BR01-1; thông điệp 6.4.',
    algo=chi_tiet_cong_bo('DichVuDuLich', 'MaDichVu', 'TrangThaiCongBo', [
        A('Đọc các CoSoDichVu cung cấp dịch vụ qua CoSoCungCapDichVu'),
        A('dsCoSo ← các cơ sở đó có TrangThai = “Đã công bố”')]),
    ca=['KT1 – dịch vụ “Đã công bố”, nhà cung cấp hợp lệ, có hai cơ sở cung cấp (một đã công bố, một chờ duyệt) → trả dịch vụ, dsCoSo chỉ có cơ sở đã công bố.',
        'KT2 – dịch vụ “Chờ duyệt” → rỗng.',
        'KT3 – nhà cung cấp “Bị từ chối” xác minh → rỗng.',
        'KT4 – nhà cung cấp “Bị thu hồi” → rỗng.',
        'KT5 – ma không tồn tại → rỗng; ma = 0 → rỗng.'])

# ---------------------------------------------------------------------------------------------- 10
U['DanhGiaDichVu.layDanhGiaHienThi'] = dict(
    sig='DanhGiaDichVu.layDanhGiaHienThi(ma: Ma): DanhGiaDichVu[0..*]',
    chuc_nang='Lấy các đánh giá đang hiển thị của một dịch vụ, kèm phản hồi của nhà cung cấp nếu phản hồi đang hiển thị.',
    dau_vao='ma: Ma – mã dịch vụ.',
    dau_ra='DanhGiaDichVu[0..*] (số sao, nội dung, phản hồi), mới nhất trước, tối đa 20; rỗng khi chưa có đánh giá hiển thị.',
    tien='Không có.',
    hau=KD,
    du_lieu='Đọc DanhGiaDichVu (MaDanhGia, SoSao, NoiDung, TrangThai, PhanHoiNCC, TrangThaiPhanHoi) nối YeuCauDatDichVu (MaDichVu).',
    ngoai_le='Không có.',
    truy_vet='UC01 bước 7 (đánh giá của khách đã dùng); thông điệp 6.5.',
    algo=[
        A('Khởi tạo truy vấn DanhGiaDichVu nối YeuCauDatDichVu'),
        A('Thêm điều kiện: MaDichVu = ma'),
        A(f'Thêm điều kiện: TrangThai = {HIEN}'),
        A('Sắp theo MaDanhGia giảm dần, lấy tối đa 20 bản ghi'),
        A('Thực hiện truy vấn, nhận dsDanhGia'),
        Loop('Còn đánh giá chưa xét trong dsDanhGia', 'đã xét hết', [
            If(f'TrangThaiPhanHoi = {HIEN}', 'phản hồi bị ẩn hoặc chưa có', [], [A('Bỏ PhanHoiNCC khỏi đánh giá')])]),
        R('Trả danh sách đánh giá')],
    ca=['KT1 – dịch vụ có ba đánh giá: hai “Hiển thị”, một “Ẩn” → trả hai đánh giá hiển thị, mới nhất trước.',
        'KT2 – một đánh giá có phản hồi bị ẩn → đánh giá vẫn được trả, PhanHoiNCC rỗng.',
        'KT3 – có 25 đánh giá hiển thị → trả 20 đánh giá mới nhất (biên).',
        'KT4 – dịch vụ chưa có đánh giá → danh sách rỗng.'])

# ---------------------------------------------------------------------------------------------- 11, 12
for cls, col, cot_sap, extra in (
        ('CauHoi', 'NoiDung, ThoiDiemTao', 'ThoiDiemTao', 'câu hỏi'),
        ('BaiKinhNghiem', 'TieuDe, NoiDung, NgayDi', 'MaBaiKinhNghiem', 'bài kinh nghiệm')):
    U[f'{cls}.layTheoMuc'] = dict(
        sig=f'{cls}.layTheoMuc(ma: Ma): {cls}[0..*]',
        chuc_nang=f'Lấy các {extra} đang hiển thị gắn với mục khách đang xem.',
        dau_vao='ma: Ma – mã mục (địa điểm, cơ sở hoặc dịch vụ) khách đang xem.',
        dau_ra=f'{cls}[0..*] mới nhất trước, tối đa 20; rỗng khi mục chưa có {extra} hiển thị.',
        tien='Không có.',
        hau=KD,
        du_lieu=f'Đọc {cls} ({col}, TrangThai, MaMuc).',
        ngoai_le='Không có.',
        truy_vet='UC01 bước 7 (câu hỏi và kinh nghiệm của người đã đi); thông điệp ' + ('6.6.' if cls == 'CauHoi' else '6.7.'),
        algo=[
            If('ma > 0', 'ma ≤ 0', [
                A(f'Khởi tạo truy vấn {cls}'),
                A('Thêm điều kiện: MaMuc = ma'),
                A(f'Thêm điều kiện: TrangThai = {HIEN}'),
                A(f'Sắp theo {cot_sap} giảm dần, lấy tối đa 20 bản ghi'),
                A('Thực hiện truy vấn'),
                R(f'Trả danh sách {extra}')],
               [R('Trả danh sách rỗng')])],
        ca=[f'KT1 – mục có một {extra} “Hiển thị” và một {extra} “Ẩn” → chỉ trả {extra} hiển thị.',
            f'KT2 – mục có 25 {extra} hiển thị → trả 20 {extra} mới nhất (biên).',
            f'KT3 – mục chưa có {extra} → danh sách rỗng.',
            'KT4 – ma = 0 → danh sách rỗng, không đọc cơ sở dữ liệu.'])

# ---------------------------------------------------------------------------------------------- 13
U['DiaDiemDuLich.timGanViTri'] = dict(
    sig='DiaDiemDuLich.timGanViTri(viTri: ToaDo, loaiCanTim: String): DiaDiemDuLich[0..*]',
    chuc_nang='Tìm địa điểm trong bán kính 10 km quanh vị trí khách chọn trên bản đồ, có thể lọc theo loại.',
    dau_vao='viTri: ToaDo – vị trí khách chọn; loaiCanTim: String – loại địa điểm cần tìm, rỗng khi tìm mọi loại (UC01 truyền rỗng).',
    dau_ra='DiaDiemDuLich[0..*] kèm khoảng cách, sắp theo khoảng cách tăng dần; rỗng khi viTri không hợp lệ hoặc không có địa điểm trong bán kính.',
    tien='Không có.',
    hau=KD,
    du_lieu='Đọc DiaDiemDuLich (MaDiaDiem, TenDiaDiem, LoaiDiaDiem, ViDo, KinhDo).',
    ngoai_le='Không có.',
    truy_vet='UC01-A1; thông điệp A1.2.',
    algo=[
        If('Vĩ độ của viTri thuộc [−90; 90]', 'ngoài phạm vi', [
            If('Kinh độ của viTri thuộc [−180; 180]', 'ngoài phạm vi', [
                *KHUNG,
                A('Khởi tạo truy vấn DiaDiemDuLich'), *KHUNG_DK,
                If('loaiCanTim có giá trị', 'loaiCanTim rỗng', [A('Thêm điều kiện: LoaiDiaDiem = loaiCanTim')], []), A('Thực hiện truy vấn'),
                *gan_vi_tri('địa điểm')],
               [R('Trả danh sách rỗng')])],
           [R('Trả danh sách rỗng')])],
    ca=['KT1 – có địa điểm cách 5 km và 15 km, loaiCanTim rỗng → chỉ trả địa điểm cách 5 km.',
        'KT2 – địa điểm cách đúng 10 km → có trong kết quả; cách 10,1 km → không có (biên).',
        'KT3 – loaiCanTim “Bãi biển”, trong bán kính có bãi biển và chùa → chỉ trả bãi biển.',
        'KT4 – hai địa điểm cách 7 km và 2 km → thứ tự 2 km trước, 7 km sau.',
        'KT5 – viTri có vĩ độ 95 → danh sách rỗng, không đọc cơ sở dữ liệu.',
        'KT6 – không có địa điểm trong bán kính → danh sách rỗng.'])

# ---------------------------------------------------------------------------------------------- 14
U['CoSoDichVu.timGanViTri'] = dict(
    sig='CoSoDichVu.timGanViTri(viTri: ToaDo): CoSoDichVu[0..*]',
    chuc_nang='Tìm cơ sở dịch vụ đã công bố trong bán kính 10 km quanh vị trí khách chọn trên bản đồ.',
    dau_vao='viTri: ToaDo – vị trí khách chọn.',
    dau_ra='CoSoDichVu[0..*] kèm khoảng cách, sắp theo khoảng cách tăng dần; rỗng khi viTri không hợp lệ hoặc không có cơ sở thỏa.',
    tien='Không có.',
    hau=KD,
    du_lieu='Đọc CoSoDichVu (MaCoSo, TenCoSo, LoaiHinh, ViDo, KinhDo, TrangThai, MaNhaCungCap).',
    ngoai_le='Không có.',
    truy_vet='UC01-A1; BR01-1; thông điệp A1.3.',
    algo=[
        If('Vĩ độ của viTri thuộc [−90; 90]', 'ngoài phạm vi', [
            If('Kinh độ của viTri thuộc [−180; 180]', 'ngoài phạm vi', [
                *KHUNG,
                A('Khởi tạo truy vấn CoSoDichVu'), A(f'Thêm điều kiện: TrangThai = {CB}'), *KHUNG_DK, A('Thực hiện truy vấn'),
                *gan_vi_tri('cơ sở')],
               [R('Trả danh sách rỗng')])],
           [R('Trả danh sách rỗng')])],
    ca=['KT1 – cơ sở đã công bố cách 3 km → có trong kết quả, kèm khoảng cách.',
        'KT2 – cơ sở cách 3 km nhưng TrangThai = “Chờ duyệt” → không có.',
        'KT3 – cơ sở đã công bố cách đúng 10 km → có; cách 10,1 km → không có (biên).',
        'KT4 – viTri có kinh độ 200 → danh sách rỗng.',
        'KT5 – không có cơ sở trong bán kính → danh sách rỗng.'])

FIELD = [('Tên, chữ ký', 'sig'), ('Chức năng', 'chuc_nang'), ('Đầu vào', 'dau_vao'), ('Đầu ra', 'dau_ra'),
         ('Tiền điều kiện', 'tien'), ('Hậu điều kiện', 'hau'), ('Dữ liệu', 'du_lieu'), ('Thuật toán', None),
         ('Ngoại lệ', 'ngoai_le'), ('Truy vết', 'truy_vet'), ('Được gọi bởi', None), ('Ca kiểm thử', 'ca')]
