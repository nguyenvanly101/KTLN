"""Thiết kế 14 unit của UC01 (trừ mục Thuật toán, sinh từ algo.py). Ca kiểm thử đi theo các nhánh của activity diagram."""

DOC_KHONG_DOI = 'Không đổi dữ liệu.'

SPEC01 = {
    'DiaDiemDuLich.layDanhSachDiemDen': {
        'Tên, chữ ký': 'DiaDiemDuLich.layDanhSachDiemDen(): DiaDiemDuLich[0..*]',
        'Chức năng': 'Lấy danh sách địa điểm để khách chọn điểm đến khi nhập tiêu chí tra cứu.',
        'Đầu vào': 'Không có.',
        'Đầu ra': 'DiaDiemDuLich[0..*] sắp theo TenDiaDiem tăng dần; rỗng khi chưa có địa điểm nào.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc DiaDiemDuLich (MaDiaDiem, TenDiaDiem, KhuVuc).',
        'Ngoại lệ': 'Không có; danh sách rỗng là hợp lệ.',
        'Truy vết': 'UC01 bước 1.2 – hiển thị tiêu chí tra cứu.',
        'Ca kiểm thử': 'KT1 – có ba địa điểm “Huế”, “Đà Lạt”, “Sa Pa” → trả đủ ba, theo thứ tự Đà Lạt, Huế, Sa Pa.\n'
                       'KT2 – chưa có địa điểm nào → trả danh sách rỗng.',
    },
    'TraCuuThongTinService.kiemTraTieuChi': {
        'Tên, chữ ký': 'TraCuuThongTinService.kiemTraTieuChi(tieuChi: TieuChiTraCuu): Boolean (private)',
        'Chức năng': 'Kiểm tra tiêu chí tra cứu khách nhập trước khi tìm.',
        'Đầu vào': 'tieuChi: TieuChiTraCuu – tuKhoa: String, diemDen: String, loai: LoaiMucDaLuu; mỗi trường có thể rỗng.',
        'Đầu ra': 'Boolean – đúng khi không vi phạm quy tắc nào; sai kèm loi (danh sách trường vi phạm) để View báo lỗi tại trường và giữ dữ liệu đã nhập.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Không truy cập cơ sở dữ liệu.',
        'Ngoại lệ': 'Không ném lỗi; kết quả sai được hàm điều phối traCuu trả KetQua.loi(UC01-E1).',
        'Truy vết': 'UC01-E1 – tiêu chí không hợp lệ.',
        'Ca kiểm thử': 'KT1 – tuKhoa “Huế”, diemDen và loai rỗng → đúng, loi rỗng.\n'
                       'KT2 – cả ba trường rỗng → sai, loi = [tieuChi].\n'
                       'KT3 – tuKhoa dài 200 ký tự → đúng (biên).\n'
                       'KT4 – tuKhoa dài 201 ký tự → sai, loi = [tuKhoa].\n'
                       'KT5 – loai = “Nhà hàng” (không thuộc LoaiMucDaLuu) → sai, loi = [loai].',
    },
    'DiaDiemDuLich.timTheoTieuChi': {
        'Tên, chữ ký': 'DiaDiemDuLich.timTheoTieuChi(tieuChi: TieuChiTraCuu): DiaDiemDuLich[0..*]',
        'Chức năng': 'Tìm địa điểm du lịch khớp từ khóa và điểm đến khách nhập.',
        'Đầu vào': 'tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
        'Đầu ra': 'DiaDiemDuLich[0..*] sắp theo TenDiaDiem; rỗng khi không có địa điểm khớp.',
        'Tiền điều kiện': 'tieuChi đã qua kiemTraTieuChi.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc DiaDiemDuLich (TenDiaDiem, MoTa, KhuVuc).',
        'Ngoại lệ': 'Không có; kết quả rỗng là hợp lệ (hàm điều phối hiển thị A2).',
        'Truy vết': 'UC01 bước 3.3; UC01-A2.',
        'Ca kiểm thử': 'KT1 – tuKhoa “biển”, diemDen rỗng → chỉ các địa điểm có TenDiaDiem hoặc MoTa chứa “biển”.\n'
                       'KT2 – tuKhoa rỗng, diemDen “Đà Nẵng” → chỉ các địa điểm có KhuVuc = Đà Nẵng.\n'
                       'KT3 – tuKhoa “biển”, diemDen “Đà Nẵng” → địa điểm thỏa cả hai.\n'
                       'KT4 – tuKhoa không khớp địa điểm nào → danh sách rỗng.',
    },
    'CoSoDichVu.timDaCongBo': {
        'Tên, chữ ký': 'CoSoDichVu.timDaCongBo(tieuChi: TieuChiTraCuu): CoSoDichVu[0..*]',
        'Chức năng': 'Tìm cơ sở dịch vụ đã công bố khớp từ khóa và điểm đến.',
        'Đầu vào': 'tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
        'Đầu ra': 'CoSoDichVu[0..*] kèm MaNhaCungCap để hàm điều phối lọc tiếp; rỗng khi không có cơ sở khớp.',
        'Tiền điều kiện': 'tieuChi đã qua kiemTraTieuChi.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc CoSoDichVu (TenCoSo, KhuVuc, TrangThai, MaNhaCungCap).',
        'Ngoại lệ': 'Không có; kết quả rỗng là hợp lệ.',
        'Truy vết': 'UC01 bước 3.4; BR20-1 (chỉ nội dung đã công bố).',
        'Ca kiểm thử': 'KT1 – cơ sở “Đã công bố” có TenCoSo chứa tuKhoa → có trong kết quả.\n'
                       'KT2 – cơ sở khớp tuKhoa nhưng TrangThai = “Chờ duyệt” → không có trong kết quả.\n'
                       'KT3 – tuKhoa rỗng, diemDen “Huế” → chỉ cơ sở đã công bố có KhuVuc = Huế.\n'
                       'KT4 – không có cơ sở khớp → danh sách rỗng.',
    },
    'NhaCungCapDichVu.locDangHoatDong': {
        'Tên, chữ ký': 'NhaCungCapDichVu.locDangHoatDong(dsMaNCC: Ma[0..*]): NhaCungCapDichVu[0..*]',
        'Chức năng': 'Giữ lại những nhà cung cấp đã xác minh và đang hoạt động trong danh sách mã cho trước.',
        'Đầu vào': 'dsMaNCC: Ma[0..*] – mã nhà cung cấp của các cơ sở, dịch vụ vừa tìm được.',
        'Đầu ra': 'NhaCungCapDichVu[0..*] thỏa cả hai trạng thái; rỗng khi dsMaNCC rỗng hoặc không nhà cung cấp nào thỏa.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc NhaCungCapDichVu (MaNhaCungCap, TrangThaiXacMinh, TrangThaiQuyenHoatDong).',
        'Ngoại lệ': 'Không có.',
        'Truy vết': 'UC01 bước 3.6; BR20-1.',
        'Ca kiểm thử': 'KT1 – dsMaNCC = [1, 2, 3]; NCC 1 “Đã xác minh”, “Đang hoạt động”; NCC 2 “Tạm đình chỉ”; NCC 3 “Chờ xác minh” → trả [NCC 1].\n'
                       'KT2 – dsMaNCC rỗng → trả danh sách rỗng, không đọc cơ sở dữ liệu.',
    },
    'DichVuDuLich.timDaCongBo': {
        'Tên, chữ ký': 'DichVuDuLich.timDaCongBo(tieuChi: TieuChiTraCuu): DichVuDuLich[0..*]',
        'Chức năng': 'Tìm dịch vụ du lịch đã công bố khớp từ khóa và điểm đến.',
        'Đầu vào': 'tieuChi: TieuChiTraCuu – đã qua kiemTraTieuChi.',
        'Đầu ra': 'DichVuDuLich[0..*] kèm MaNhaCungCap; rỗng khi không có dịch vụ khớp.',
        'Tiền điều kiện': 'tieuChi đã qua kiemTraTieuChi.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc DichVuDuLich (TenDichVu, KhuVucPhucVu, TrangThaiCongBo, MaNhaCungCap).',
        'Ngoại lệ': 'Không có; kết quả rỗng là hợp lệ.',
        'Truy vết': 'UC01 bước 3.5; BR20-1.',
        'Ca kiểm thử': 'KT1 – dịch vụ “Đã công bố” có TenDichVu chứa tuKhoa → có trong kết quả.\n'
                       'KT2 – dịch vụ khớp tuKhoa nhưng TrangThaiCongBo = “Ngừng công bố” → không có.\n'
                       'KT3 – tuKhoa rỗng, diemDen “Hội An” → chỉ dịch vụ đã công bố có KhuVucPhucVu = Hội An.\n'
                       'KT4 – không có dịch vụ khớp → danh sách rỗng.',
    },
    'DiaDiemDuLich.layChiTiet': {
        'Tên, chữ ký': 'DiaDiemDuLich.layChiTiet(ma: Ma): DiaDiemDuLich',
        'Chức năng': 'Lấy đầy đủ thông tin một địa điểm du lịch theo mã.',
        'Đầu vào': 'ma: Ma – mã địa điểm khách chọn.',
        'Đầu ra': 'DiaDiemDuLich; rỗng khi không có địa điểm mang mã này.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc DiaDiemDuLich (MaDiaDiem và các trường hiển thị).',
        'Ngoại lệ': 'Không ném lỗi; kết quả rỗng được hàm điều phối xemChiTiet trả KetQua.loi(UC01-E2).',
        'Truy vết': 'UC01 bước 6.2; UC01-E2.',
        'Ca kiểm thử': 'KT1 – ma của một địa điểm có thật → trả đúng địa điểm đó.\n'
                       'KT2 – ma không tồn tại → rỗng.',
    },
    'CoSoDichVu.layChiTiet': {
        'Tên, chữ ký': 'CoSoDichVu.layChiTiet(ma: Ma): CoSoDichVu',
        'Chức năng': 'Lấy đầy đủ thông tin một cơ sở dịch vụ đang công bố theo mã.',
        'Đầu vào': 'ma: Ma – mã cơ sở khách chọn.',
        'Đầu ra': 'CoSoDichVu; rỗng khi không có cơ sở mang mã này hoặc cơ sở không còn công bố.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc CoSoDichVu (MaCoSo, TrangThai và các trường hiển thị).',
        'Ngoại lệ': 'Không ném lỗi; kết quả rỗng được hàm điều phối trả KetQua.loi(UC01-E2).',
        'Truy vết': 'UC01 bước 6.3; UC01-E2; BR20-1.',
        'Ca kiểm thử': 'KT1 – cơ sở có TrangThai = “Đã công bố” → trả cơ sở đó.\n'
                       'KT2 – cơ sở có TrangThai = “Ngừng công bố” → rỗng.\n'
                       'KT3 – ma không tồn tại → rỗng.',
    },
    'DichVuDuLich.layChiTiet': {
        'Tên, chữ ký': 'DichVuDuLich.layChiTiet(ma: Ma): DichVuDuLich',
        'Chức năng': 'Lấy đầy đủ thông tin một dịch vụ du lịch đang công bố theo mã.',
        'Đầu vào': 'ma: Ma – mã dịch vụ khách chọn.',
        'Đầu ra': 'DichVuDuLich; rỗng khi không có dịch vụ mang mã này hoặc dịch vụ không còn công bố.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc DichVuDuLich (MaDichVu, TrangThaiCongBo và các trường hiển thị).',
        'Ngoại lệ': 'Không ném lỗi; kết quả rỗng được hàm điều phối trả KetQua.loi(UC01-E2).',
        'Truy vết': 'UC01 bước 6.4; UC01-E2; BR20-1.',
        'Ca kiểm thử': 'KT1 – dịch vụ có TrangThaiCongBo = “Đã công bố” → trả dịch vụ đó.\n'
                       'KT2 – dịch vụ có TrangThaiCongBo = “Chờ duyệt” → rỗng.\n'
                       'KT3 – ma không tồn tại → rỗng.',
    },
    'DanhGiaDichVu.layDanhGiaHienThi': {
        'Tên, chữ ký': 'DanhGiaDichVu.layDanhGiaHienThi(ma: Ma): DanhGiaDichVu[0..*]',
        'Chức năng': 'Lấy các đánh giá đang hiển thị của một dịch vụ.',
        'Đầu vào': 'ma: Ma – mã dịch vụ.',
        'Đầu ra': 'DanhGiaDichVu[0..*] mới nhất trước; rỗng khi dịch vụ chưa có đánh giá hiển thị.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc DanhGiaDichVu (SoSao, NoiDung, TrangThai, PhanHoiNCC, TrangThaiPhanHoi) nối YeuCauDatDichVu (MaDichVu).',
        'Ngoại lệ': 'Không có.',
        'Truy vết': 'UC01 bước 6.5.',
        'Ca kiểm thử': 'KT1 – dịch vụ có hai đánh giá “Hiển thị” và một đánh giá “Ẩn” → trả hai đánh giá hiển thị, mới nhất trước.\n'
                       'KT2 – dịch vụ chưa có đánh giá → danh sách rỗng.',
    },
    'CauHoi.layTheoMuc': {
        'Tên, chữ ký': 'CauHoi.layTheoMuc(ma: Ma): CauHoi[0..*]',
        'Chức năng': 'Lấy các câu hỏi đang hiển thị của một mục (địa điểm, cơ sở hoặc dịch vụ).',
        'Đầu vào': 'ma: Ma – mã mục khách đang xem.',
        'Đầu ra': 'CauHoi[0..*] mới nhất trước; rỗng khi mục chưa có câu hỏi hiển thị.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc CauHoi (NoiDung, TrangThai, ThoiDiemTao, MaMuc).',
        'Ngoại lệ': 'Không có.',
        'Truy vết': 'UC01 bước 6.6.',
        'Ca kiểm thử': 'KT1 – mục có một câu hỏi “Hiển thị” và một câu hỏi “Ẩn” → chỉ trả câu hỏi hiển thị.\n'
                       'KT2 – mục chưa có câu hỏi → danh sách rỗng.',
    },
    'BaiKinhNghiem.layTheoMuc': {
        'Tên, chữ ký': 'BaiKinhNghiem.layTheoMuc(ma: Ma): BaiKinhNghiem[0..*]',
        'Chức năng': 'Lấy các bài kinh nghiệm đang hiển thị của một mục.',
        'Đầu vào': 'ma: Ma – mã mục khách đang xem.',
        'Đầu ra': 'BaiKinhNghiem[0..*] mới nhất trước; rỗng khi mục chưa có bài hiển thị.',
        'Tiền điều kiện': 'Không có.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc BaiKinhNghiem (TieuDe, NoiDung, NgayDi, TrangThai, MaMuc).',
        'Ngoại lệ': 'Không có.',
        'Truy vết': 'UC01 bước 6.7.',
        'Ca kiểm thử': 'KT1 – mục có một bài “Hiển thị” và một bài “Ẩn” → chỉ trả bài hiển thị.\n'
                       'KT2 – mục chưa có bài → danh sách rỗng.',
    },
    'DiaDiemDuLich.timGanViTri': {
        'Tên, chữ ký': 'DiaDiemDuLich.timGanViTri(viTri: ToaDo, loaiCanTim: String): DiaDiemDuLich[0..*]',
        'Chức năng': 'Tìm địa điểm trong bán kính 10 km quanh vị trí của khách, có thể lọc theo loại.',
        'Đầu vào': 'viTri: ToaDo – vị trí hiện tại; loaiCanTim: String – loại địa điểm cần tìm, rỗng khi tìm mọi loại (UC01 truyền rỗng).',
        'Đầu ra': 'DiaDiemDuLich[0..*] sắp theo khoảng cách tăng dần; rỗng khi không có địa điểm trong bán kính.',
        'Tiền điều kiện': 'viTri có vĩ độ, kinh độ hợp lệ (đã kiểm tra kiểu ở Controller).',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc DiaDiemDuLich (ViDo, KinhDo, LoaiDiaDiem).',
        'Ngoại lệ': 'Không có.',
        'Truy vết': 'UC01-A1 bước A1.2.',
        'Ca kiểm thử': 'KT1 – có địa điểm cách 5 km và 15 km, loaiCanTim rỗng → chỉ trả địa điểm cách 5 km.\n'
                       'KT2 – địa điểm cách đúng 10 km → có trong kết quả (biên).\n'
                       'KT3 – loaiCanTim “Bãi biển”, trong bán kính có bãi biển và chùa → chỉ trả bãi biển.\n'
                       'KT4 – không có địa điểm trong bán kính → danh sách rỗng.',
    },
    'CoSoDichVu.timGanViTri': {
        'Tên, chữ ký': 'CoSoDichVu.timGanViTri(viTri: ToaDo): CoSoDichVu[0..*]',
        'Chức năng': 'Tìm cơ sở dịch vụ đã công bố trong bán kính 10 km quanh vị trí của khách.',
        'Đầu vào': 'viTri: ToaDo – vị trí hiện tại.',
        'Đầu ra': 'CoSoDichVu[0..*] sắp theo khoảng cách tăng dần; rỗng khi không có cơ sở thỏa.',
        'Tiền điều kiện': 'viTri có vĩ độ, kinh độ hợp lệ.',
        'Hậu điều kiện': DOC_KHONG_DOI,
        'Dữ liệu': 'Đọc CoSoDichVu (ViDo, KinhDo, TrangThai).',
        'Ngoại lệ': 'Không có.',
        'Truy vết': 'UC01-A1 bước A1.3; BR20-1.',
        'Ca kiểm thử': 'KT1 – cơ sở đã công bố cách 3 km → có trong kết quả.\n'
                       'KT2 – cơ sở cách 3 km nhưng TrangThai = “Chờ duyệt” → không có.\n'
                       'KT3 – không có cơ sở trong bán kính → danh sách rỗng.',
    },
}
