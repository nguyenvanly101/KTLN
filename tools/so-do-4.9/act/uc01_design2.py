"""Thiết kế 4 unit của UC01 (hàm của Model mà Controller gọi). Căn cứ: Bảng 4 chương 3 (thông điệp UC01),
đặc tả SUC UC01, 4.7 (Bảng 4.82 phương thức Service, Bảng 4.81 kiểm tra ViewModel), 4.8 (cột các bảng).
Mỗi nút quyết định chỉ một điều kiện; then = [Đúng], else_ = [Sai]."""
from activity import A, R, If, Switch

KD = 'Không đổi dữ liệu.'
LOAI_TT = 'tham quan, lưu trú, ăn uống, di chuyển, dịch vụ khác'

U = {}

U['TraCuuThongTinService.moTraCuu'] = dict(
    sig='TraCuuThongTinService.moTraCuu(): KetQua',
    chuc_nang='Nạp dữ liệu cho màn hình tiêu chí tra cứu: danh sách điểm đến và danh sách loại thông tin.',
    dau_vao='Không có.',
    dau_ra='KetQua chứa dsDiemDen (DiaDiemDuLich[0..*]: TenDiaDiem, KhuVuc) và dsLoaiThongTin.',
    tien='Không cần đăng nhập (SUC UC01).', hau=KD,
    du_lieu='Đọc DiaDiemDuLich (MaDiaDiem, TenDiaDiem, KhuVuc).',
    ngoai_le='Không có.',
    truy_vet=f'C3 thông điệp 1.1, 1.2; SUC UC01 bước 1, 2 (loại thông tin: {LOAI_TT}); 4.7 Bảng 4.82.',
    goi='TraCuuThongTinController.moTraCuu – thông điệp 1.1.1',
    algo=[A('Đọc MaDiaDiem, TenDiaDiem, KhuVuc của các DiaDiemDuLich (1.1.2)'),
          A('dsDiemDen ← danh sách vừa đọc'),
          A(f'dsLoaiThongTin ← {LOAI_TT}'),
          R('Trả KetQua(dsDiemDen, dsLoaiThongTin)')],
    ca=['KT1 – có ba địa điểm → dsDiemDen có ba phần tử, dsLoaiThongTin có năm loại.',
        'KT2 – chưa có địa điểm nào → dsDiemDen rỗng, dsLoaiThongTin vẫn có năm loại.'])

U['TraCuuThongTinService.traCuu'] = dict(
    sig='TraCuuThongTinService.traCuu(tieuChi: TieuChiTraCuu): KetQua',
    chuc_nang='Kiểm tra tiêu chí rồi tìm địa điểm, cơ sở, dịch vụ đã được duyệt của nhà cung cấp đã xác minh và đang hoạt động.',
    dau_vao='tieuChi: TieuChiTraCuu – tuKhoa, diemDen, loai; độ dài và văn bản thuần đã được ViewModel kiểm tra (Bảng 4.81).',
    dau_ra='KetQua chứa dsKetQua (địa điểm, cơ sở, dịch vụ); KetQua lỗi UC01-E1 kèm tiêu chí sai; dsKetQua rỗng ứng với A2.',
    tien='Không cần đăng nhập.', hau=KD,
    du_lieu='Đọc DiaDiemDuLich (TenDiaDiem, KhuVuc, LoaiDiaDiem); CoSoDichVu (TenCoSo, KhuVuc, LoaiHinh, TrangThai = “Đã công bố”, MaNhaCungCap); '
            'DichVuDuLich (TenDichVu, KhuVucPhucVu, LoaiDichVu, GiaThamKhao, TrangThaiCongBo = “Đã công bố”, MaNhaCungCap); '
            'NhaCungCapDichVu (TrangThaiXacMinh = “Đã xác minh”, TrangThaiQuyenHoatDong = “Đang hoạt động”). '
            'Tiêu chí: tên chứa tuKhoa, khu vực = diemDen, loại = loai; tiêu chí rỗng thì bỏ qua.',
    ngoai_le='UC01-E1 – tiêu chí không hợp lệ (không có tiêu chí nào, hoặc loai ngoài danh mục loại thông tin): trả lỗi kèm tiêu chí sai, không đọc cơ sở dữ liệu.',
    truy_vet='C3 thông điệp 3.1 – 3.7, E1, A2; SUC UC01 bước 3 – 5; BR01-1; 4.7 Bảng 4.82.',
    goi='TraCuuThongTinController.traCuu – thông điệp 3.1.1',
    algo=[A('Kiểm tra tieuChi (3.2)'),
          If('tiêu chí hợp lệ', 'tiêu chí không hợp lệ', [
              A('Đọc DiaDiemDuLich theo tieuChi (3.3)'),
              A('Đọc CoSoDichVu đã công bố theo tieuChi (3.4)'),
              A('Đọc DichVuDuLich đã công bố theo tieuChi (3.5)'),
              A('Đọc NhaCungCapDichVu đang hoạt động của các cơ sở, dịch vụ vừa đọc (3.6)'),
              A('Bỏ cơ sở, dịch vụ của nhà cung cấp không đang hoạt động'),
              A('dsKetQua ← địa điểm, cơ sở, dịch vụ còn lại'),
              R('Trả KetQua(dsKetQua)')],
             [R('Trả lỗi UC01-E1 kèm tiêu chí sai')])],
    ca=['KT1 – tuKhoa “Huế”; có một địa điểm, một cơ sở đã công bố của nhà cung cấp hợp lệ khớp → dsKetQua có hai mục.',
        'KT2 – tuKhoa, diemDen, loai đều rỗng → lỗi UC01-E1 (tieuChi).',
        'KT3 – loai = “mua sắm” → lỗi UC01-E1 (loai).',
        'KT4 – cơ sở khớp tiêu chí nhưng TrangThai = “Chờ duyệt” → không có trong dsKetQua.',
        'KT5 – dịch vụ đã công bố khớp tiêu chí nhưng nhà cung cấp “Tạm đình chỉ” → không có trong dsKetQua.',
        'KT6 – không có mục nào khớp → dsKetQua rỗng (A2).'])

U['TraCuuThongTinService.xemChiTiet'] = dict(
    sig='TraCuuThongTinService.xemChiTiet(loai: String, ma: Ma): KetQua',
    chuc_nang='Lấy chi tiết một kết quả khách chọn cùng đánh giá, câu hỏi và kinh nghiệm của mục đó.',
    dau_vao='loai: String – địa điểm, cơ sở hoặc dịch vụ; ma: Ma – mã mục khách chọn.',
    dau_ra='KetQua chứa chiTiet, dsDanhGia, dsCauHoi, dsKinhNghiem; hoặc lỗi UC01-E2.',
    tien='Không cần đăng nhập.', hau=KD,
    du_lieu='Đọc DiaDiemDuLich theo MaDiaDiem; CoSoDichVu đã công bố theo MaCoSo; DichVuDuLich đã công bố theo MaDichVu; '
            'DanhGiaDichVu (TrangThai = “Hiển thị”) nối YeuCauDatDichVu (MaDichVu = ma); CauHoi, BaiKinhNghiem (MaMuc = ma, TrangThai = “Hiển thị”).',
    ngoai_le='UC01-E2 – mục không còn được công bố (không đọc được mục, hoặc trạng thái công bố của cơ sở, dịch vụ khác “Đã công bố”): trả lỗi, không đọc đánh giá, câu hỏi, kinh nghiệm.',
    truy_vet='C3 thông điệp 6.1 – 6.8, E2; SUC UC01 bước 6, 7; 4.7 Bảng 4.82.',
    goi='TraCuuThongTinController.xemChiTiet – thông điệp 6.1.1',
    algo=[Switch([('loai = địa điểm', [A('Đọc DiaDiemDuLich có MaDiaDiem = ma (6.2)')]),
                  ('loai = cơ sở', [A('Đọc CoSoDichVu có MaCoSo = ma (6.3)')]),
                  ('loai = dịch vụ', [A('Đọc DichVuDuLich có MaDichVu = ma (6.4)')])]),
          If('mục còn công bố', 'mục không còn công bố', [
              A('Đọc DanhGiaDichVu đang hiển thị của mục (6.5)'),
              A('Đọc CauHoi đang hiển thị của mục (6.6)'),
              A('Đọc BaiKinhNghiem đang hiển thị của mục (6.7)'),
              R('Trả KetQua(chiTiet, dsDanhGia, dsCauHoi, dsKinhNghiem)')],
             [R('Trả lỗi UC01-E2')])],
    ca=['KT1 – loai = địa điểm, ma có trong bảng → trả chi tiết địa điểm kèm câu hỏi, kinh nghiệm hiển thị.',
        'KT2 – loai = cơ sở, cơ sở “Đã công bố” → trả chi tiết cơ sở.',
        'KT3 – loai = cơ sở, cơ sở “Ngừng công bố” → lỗi UC01-E2.',
        'KT4 – loai = dịch vụ, dịch vụ “Đã công bố” có hai đánh giá, một bị ẩn → trả chi tiết và một đánh giá.',
        'KT5 – loai = dịch vụ, ma không có trong bảng → lỗi UC01-E2.'])

U['TraCuuThongTinService.timGanViTri'] = dict(
    sig='TraCuuThongTinService.timGanViTri(viTri: ToaDo): KetQua',
    chuc_nang='Tìm các địa điểm và cơ sở đã công bố gần vị trí khách chọn trên bản đồ.',
    dau_vao='viTri: ToaDo – vị trí khách chọn.',
    dau_ra='KetQua chứa dsGanViTri (địa điểm, cơ sở); có thể rỗng.',
    tien='Không cần đăng nhập.', hau=KD,
    du_lieu='Đọc DiaDiemDuLich (TenDiaDiem, ViDo, KinhDo); CoSoDichVu (TenCoSo, ViDo, KinhDo, TrangThai = “Đã công bố”); '
            'chỉ lấy bản ghi trong bán kính tìm kiếm quanh viTri.',
    ngoai_le='Không có.',
    truy_vet='C3 thông điệp A1 – A1.4; SUC UC01 A1; 4.7 Bảng 4.82.',
    goi='TraCuuThongTinController.timGanViTri – thông điệp A1.1.1',
    algo=[A('Đọc DiaDiemDuLich gần viTri (A1.2)'),
          A('Đọc CoSoDichVu đã công bố gần viTri (A1.3)'),
          A('dsGanViTri ← địa điểm và cơ sở vừa đọc'),
          R('Trả KetQua(dsGanViTri)')],
    ca=['KT1 – có một địa điểm và một cơ sở đã công bố trong bán kính → dsGanViTri có hai mục.',
        'KT2 – cơ sở trong bán kính nhưng “Chờ duyệt” → không có trong dsGanViTri.',
        'KT3 – không có gì trong bán kính → dsGanViTri rỗng.'])

FIELD = [('Tên, chữ ký', 'sig'), ('Chức năng', 'chuc_nang'), ('Đầu vào', 'dau_vao'), ('Đầu ra', 'dau_ra'),
         ('Tiền điều kiện', 'tien'), ('Hậu điều kiện', 'hau'), ('Dữ liệu', 'du_lieu'), ('Thuật toán', None),
         ('Ngoại lệ', 'ngoai_le'), ('Truy vết', 'truy_vet'), ('Được gọi bởi', None), ('Ca kiểm thử', 'ca')]
