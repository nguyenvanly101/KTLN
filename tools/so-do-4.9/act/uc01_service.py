"""Đặc tả 4 hàm của TraCuuThongTinService (UC01): Controller gọi, Service gửi tiếp lời gọi tới Model.
ALL = mọi hàm trên sequence UC01 (Service, kiểm tra, Model) theo thứ tự thông điệp."""
from activity import A, R, If, Loop, Switch
from uc01_units import U, SVC

CTL = 'TraCuuThongTinController'


def service(ham, items, nhan):
    return (['Bên gọi: ' + CTL, SVC, 'Model'], [(0, A(f'Gọi {ham}'))] + items + [(0, A(f'Nhận {nhan}'))])


def goi_model(sig47, tra, nhan):
    """Service gọi một hàm Model (đặc tả ở mục của hàm đó), Model trả, Service nhận."""
    return [(2, A(sig47)), (2, A(tra)), (1, A(nhan))]


SV = [
    dict(so='1.1.1', lop=SVC, sig='moTraCuu()',
         muc_dich='Nạp dữ liệu cho màn hình tra cứu: danh sách điểm đến và các loại thông tin (SUC bước 1–2; Bảng 4.82).',
         vao='Không có', ra='Danh sách địa điểm (điểm đến); danh sách loại thông tin',
         du_lieu='Qua DiaDiemDuLich.layDanhSachDiemDen (1.1.2); danh sách loại thông tin cố định theo SUC bước 2',
         goi='layDanhSachDiemDen (DiaDiemDuLich)',
         flow=service('moTraCuu()',
                      [(1, A('Nhận yêu cầu mở tra cứu'))] +
                      goi_model('layDanhSachDiemDen(): DiaDiemDuLich[0..*]', 'Trả danh sách địa điểm', 'Nhận danh sách địa điểm') +
                      [(1, A('Lập danh sách loại thông tin: tham quan, lưu trú, ăn uống, di chuyển, dịch vụ khác')),
                       (1, R('Trả danh sách địa điểm, danh sách loại thông tin'))],
                      'danh sách địa điểm, danh sách loại thông tin')),
    dict(so='3.1.1', lop=SVC, sig='traCuu(tieuChi: TieuChiTraCuu)',
         muc_dich='Tìm địa điểm, cơ sở, dịch vụ đã công bố của nhà cung cấp đã xác minh, đang hoạt động theo tiêu chí (SUC bước 3–5; BR01-1; E1).',
         vao='tieuChi: TieuChiTraCuu (tuKhoa, diemDen, loai)',
         ra='Danh sách kết quả (địa điểm, cơ sở, dịch vụ); lỗi UC01-E1 nếu tiêu chí sai',
         du_lieu='Qua DiaDiemDuLich, CoSoDichVu, DichVuDuLich, NhaCungCapDichVu (3.3–3.6)',
         goi='kiemTraTieuChi; timTheoTieuChi (DiaDiemDuLich); timDaCongBo (CoSoDichVu); timDaCongBo (DichVuDuLich); locDangHoatDong (NhaCungCapDichVu)',
         flow=service('traCuu(tieuChi)',
                      [(1, A('Nhận tieuChi')), (1, A('Gọi kiemTraTieuChi(tieuChi), nhận kết quả kiểm tra')),
                       (1, If('tiêu chí hợp lệ', 'tiêu chí không hợp lệ', [], [R('Trả lỗi UC01-E1')]))] +
                      goi_model('timTheoTieuChi(tieuChi): DiaDiemDuLich', 'Trả danh sách địa điểm', 'Nhận danh sách địa điểm') +
                      goi_model('timDaCongBo(tieuChi): CoSoDichVu[0..*]', 'Trả danh sách cơ sở', 'Nhận danh sách cơ sở') +
                      goi_model('timDaCongBo(tieuChi): DichVuDuLich[0..*]', 'Trả danh sách dịch vụ', 'Nhận danh sách dịch vụ') +
                      [(1, A('Lập dsMaNCC từ MaNhaCungCap của các cơ sở, dịch vụ đã nhận'))] +
                      goi_model('locDangHoatDong(dsMaNCC): NhaCungCapDichVu[0..*]', 'Trả danh sách nhà cung cấp đang hoạt động',
                                'Nhận danh sách nhà cung cấp đang hoạt động') +
                      [(1, Loop('còn cơ sở, dịch vụ chưa xét', 'đã xét hết', [
                          A('Lấy cơ sở, dịch vụ kế tiếp'),
                          If('nhà cung cấp của mục có trong danh sách đang hoạt động',
                             'nhà cung cấp của mục không có trong danh sách', [], [A('Bỏ mục khỏi danh sách')])])),
                       (1, A('Gộp địa điểm, cơ sở, dịch vụ còn lại thành danh sách kết quả')),
                       (1, R('Trả danh sách kết quả'))],
                      'danh sách kết quả')),
    dict(so='A1.1.1', lop=SVC, sig='timGanViTri(viTri: ToaDo)',
         muc_dich='Tìm địa điểm, cơ sở gần vị trí khách chọn trên bản đồ (luồng A1).',
         vao='viTri: ToaDo', ra='Danh sách nơi gần vị trí, sắp theo khoảng cách tăng dần',
         du_lieu='Qua DiaDiemDuLich, CoSoDichVu (A1.2–A1.3)',
         goi='timGanViTri (DiaDiemDuLich); timGanViTri (CoSoDichVu)',
         flow=service('timGanViTri(viTri)',
                      [(1, A('Nhận viTri')), (1, A('Gán loaiCanTim rỗng (tìm mọi loại địa điểm)'))] +
                      goi_model('timGanViTri(viTri, loaiCanTim): DiaDiemDuLich[0..*]', 'Trả danh sách địa điểm gần vị trí',
                                'Nhận danh sách địa điểm gần vị trí') +
                      goi_model('timGanViTri(viTri): CoSoDichVu[0..*]', 'Trả danh sách cơ sở gần vị trí',
                                'Nhận danh sách cơ sở gần vị trí') +
                      [(1, A('Gộp địa điểm, cơ sở thành danh sách nơi gần vị trí')),
                       (1, A('Sắp xếp danh sách theo khoảng cách tăng dần')), (1, R('Trả danh sách nơi gần vị trí'))],
                      'danh sách nơi gần vị trí')),
    dict(so='6.1.1', lop=SVC, sig='xemChiTiet(loai: String, ma: Ma)',
         muc_dich='Lấy chi tiết mục khách chọn kèm đánh giá, câu hỏi, bài kinh nghiệm (SUC bước 6–7; E2).',
         vao='loai: String (địa điểm, cơ sở, dịch vụ); ma: Ma',
         ra='Thông tin chi tiết, danh sách đánh giá, câu hỏi, bài kinh nghiệm; lỗi UC01-E2 nếu mục không còn công bố',
         du_lieu='Qua DiaDiemDuLich, CoSoDichVu, DichVuDuLich, DanhGiaDichVu, CauHoi, BaiKinhNghiem (6.2–6.7)',
         goi='layChiTiet (DiaDiemDuLich, CoSoDichVu, DichVuDuLich); layDanhGiaHienThi (DanhGiaDichVu); layTheoMuc (CauHoi, BaiKinhNghiem)',
         flow=service('xemChiTiet(loai, ma)',
                      [(1, A('Nhận loai, ma')),
                       (1, Switch([('loai = địa điểm', [A('Gọi layChiTiet(ma): DiaDiemDuLich')]),
                                   ('loai = cơ sở', [A('Gọi layChiTiet(ma): CoSoDichVu')]),
                                   ('loai = dịch vụ', [A('Gọi layChiTiet(ma): DichVuDuLich')])])),
                       (2, A('layChiTiet(ma) của lớp được gọi')), (2, A('Trả thông tin chi tiết')),
                       (1, A('Nhận thông tin chi tiết')),
                       (1, If('chiTiet có giá trị', 'chiTiet = null', [], [R('Trả lỗi UC01-E2')])),
                       (1, If('loai khác địa điểm', 'loai = địa điểm',
                              [If('trạng thái công bố = “Đã công bố”', 'trạng thái công bố khác “Đã công bố”', [],
                                  [R('Trả lỗi UC01-E2')])], []))] +
                      goi_model('layDanhGiaHienThi(ma): DanhGiaDichVu[0..*]', 'Trả danh sách đánh giá', 'Nhận danh sách đánh giá') +
                      goi_model('layTheoMuc(ma): CauHoi[0..*]', 'Trả danh sách câu hỏi', 'Nhận danh sách câu hỏi') +
                      goi_model('layTheoMuc(ma): BaiKinhNghiem[0..*]', 'Trả danh sách bài kinh nghiệm', 'Nhận danh sách bài kinh nghiệm') +
                      [(1, R('Trả thông tin chi tiết, danh sách đánh giá, câu hỏi, bài kinh nghiệm'))],
                      'thông tin chi tiết, danh sách đánh giá, câu hỏi, bài kinh nghiệm')),
]
for u in SV:
    u['algo'] = [n for k, n in u['flow'][1] if k == 1]


def _key(so):
    a = so.startswith('A')
    nums = [int(x) for x in so.lstrip('A').split('.')]
    return (3.5 if a else nums[0],) + tuple(nums[1:])


ALL = sorted(U + SV, key=lambda u: _key(u['so']))
