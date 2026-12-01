"""13 unit UC01 (xác định từ sequence 4.9) thiết kế lại theo mã website src/HoTroDuLich.Web.
Mỗi unit: tên trong thiết kế 4.7 ↔ hàm hiện thực trên website; luồng activity theo logic thật của mã.
Làn: 0 = Service (mã của hàm), 1 = Model (EF Core: sinh SQL, tạo đối tượng), 2 = CSDL."""
from activity import A, R, If, Loop

S, M, D = 0, 1, 2
LANES = ['Service', 'Model', 'CSDL']


def neu(c, k, *x):
    return If(c, k, list(x), [])


def chan(ok, bad, tra):
    return If(ok, bad, [], [R(tra)])


def doc(bang, sau='Tạo các đối tượng từ bản ghi'):
    """Model sinh SQL, CSDL thực hiện, Model tạo đối tượng."""
    return [(M, A('Sinh câu SQL từ truy vấn')), (D, A(f'SELECT {bang}')), (M, A(sau))]


U = [
    dict(tk='DiaDiemDuLich.layDanhSachDiemDen()', lop='DanhMucService', ham='LayDanhMucKhuVuc',
         sig='LayDanhMucKhuVuc(): List<string>', so='1.1.2', kieu='Phương thức public của DanhMucService (IDanhMucService)',
         muc_dich='Cung cấp danh sách khu vực (điểm đến) cho ô chọn khi mở tra cứu và để kiểm tra khu vực khách gửi.',
         chuc_nang='Lấy khu vực của địa điểm đang hiển thị và khu vực phục vụ của dịch vụ đang công bố, bỏ trùng, sắp xếp; lưu bộ nhớ đệm 10 phút.',
         con='PublicServices (U05)',
         goi='TimKiemThongTinService.MoTimKiemAsync, TimKiemThongTinService.TraCuuAsync (UC01); TravelService.Regions (các trang chọn khu vực)',
         vao='Không có', ra='Danh sách tên khu vực (string), không trùng, theo thứ tự chữ cái',
         tai_nguyen='Bộ nhớ đệm IMemoryCache (khóa "DanhMuc.KhuVuc"); CSDL', du_lieu='DiaDiemDuLich (KhuVuc, DangHienThi); DichVuDuLich (KhuVucPhucVu)',
         khac='Thiết kế trả danh sách DiaDiemDuLich; website trả danh sách tên khu vực, có bộ nhớ đệm.',
         flow=[(S, chan('chưa có trong bộ nhớ đệm', 'đã có trong bộ nhớ đệm', 'Trả danh sách khu vực đã lưu')),
               (S, A('Lấy KhuVuc của DiaDiemDuLich đang hiển thị')),
               (S, A('Hợp với KhuVucPhucVu của dịch vụ đang công bố (PublicServices)')),
               (S, A('Bỏ trùng, sắp xếp theo tên'))] + doc('DiaDiemDuLich UNION DichVuDuLich', 'Tạo danh sách khu vực') +
              [(S, A('Lưu vào bộ nhớ đệm 10 phút')), (S, R('Trả danh sách khu vực'))]),

    dict(tk='DiaDiemDuLich.timTheoTieuChi(tieuChi)', lop='DanhMucService', ham='TimDiaDiem',
         sig='TimDiaDiem(t: TieuChiTraCuu): List<DiaDiemDuLich>', so='3.3', kieu='Phương thức public của DanhMucService (IDiaDiem)',
         muc_dich='Tìm địa điểm du lịch khớp tiêu chí khách nhập (SUC bước 4).',
         chuc_nang='Lọc địa điểm đang hiển thị theo từ khóa (tên hoặc mô tả) và khu vực; tiêu chí chỉ dành cho dịch vụ thì trả rỗng; sắp theo tên; lấy một trang 20 dòng.',
         con='Không có', goi='TimKiemThongTinService.TraCuuAsync (UC01)',
         vao='t: TieuChiTraCuu (TuKhoa, KhuVuc, Loai, GiaTu, GiaDen, Trang)', ra='Tối đa 20 DiaDiemDuLich của trang t.Trang',
         tai_nguyen='CSDL', du_lieu='DiaDiemDuLich (MaDiaDiem, TenDiaDiem, MoTa, KhuVuc, DangHienThi)',
         khac='Thiết kế lọc theo LoaiDiaDiem; website coi địa điểm là một loại riêng ("DiaDiem"), chọn loại khác hoặc lọc giá thì không trả địa điểm; có phân trang.',
         flow=[(S, A('Lập truy vấn DiaDiemDuLich đang hiển thị')),
               (S, neu('có TuKhoa', 'không có TuKhoa', A('Thêm: TenDiaDiem hoặc MoTa chứa TuKhoa'))),
               (S, neu('có KhuVuc', 'không có KhuVuc', A('Thêm: KhuVuc = t.KhuVuc'))),
               (S, neu('Loai khác “DiaDiem”', 'Loai rỗng hoặc “DiaDiem”', A('Thêm điều kiện luôn sai'))),
               (S, neu('có lọc giá', 'không lọc giá', A('Thêm điều kiện luôn sai'))),
               (S, A('Sắp theo TenDiaDiem, MaDiaDiem; lấy trang 20 dòng'))] + doc('DiaDiemDuLich') +
              [(S, R('Trả danh sách DiaDiemDuLich'))]),

    dict(tk='CoSoDichVu.timDaCongBo(tieuChi)', lop='PlaceSearchService', ham='Search (phần lọc cơ sở)',
         sig='Search(f: PlaceSearchFilter, ct: CancellationToken): PlaceSearchPage', so='3.4',
         kieu='Phương thức public của PlaceSearchService',
         muc_dich='Tìm cơ sở dịch vụ đã công bố khớp bộ lọc trên trang khám phá (SUC bước 4–5).',
         chuc_nang='Kiểm tra bộ lọc; lấy cơ sở công bố (PublicBranches) rồi lọc theo địa giới, loại, từ khóa (không dấu, gồm cả tên dịch vụ của cơ sở) và tiện ích; tối đa 500 cơ sở, trang 20.',
         con='BranchService.PublicBranches, TravelService.PublicServices (U05), DiaGioiService.SubtreeQuery',
         goi='TraCuuThongTinController.MoTimKiem, TraCuu (UC01); PlacesController.Index (trang khám phá)',
         vao='f: PlaceSearchFilter (Q, Category, Area, Parking, VegetarianOptions, VeganOnly, AccessibleEntrance, Page, …)',
         ra='PlaceSearchPage: trang 20 cơ sở, tổng số, thông báo; lỗi 400 khi bộ lọc sai',
         tai_nguyen='CSDL', du_lieu='CoSoDichVu (Name, Address, Region, Summary, Type, DonViId, tiện ích); DichVuCoSo; DichVuDuLich (TenDichVu, LoaiDichVu)',
         khac='Thiết kế lọc TrangThai, TenCoSo, KhuVuc, LoaiHinh; website tìm không dấu trên nhiều cột, lọc theo cây địa giới và tiện ích, giới hạn 500.',
         flow=[(S, chan('bộ lọc hợp lệ', 'bộ lọc sai', 'Báo lỗi 400')),
               (S, A('Chuẩn hóa Q; suy ra Category từ Q nếu có')),
               (S, A('Lập truy vấn cơ sở công bố (PublicBranches)')),
               (S, neu('có Area', 'không có Area', A('Thêm: DonViId thuộc cây địa giới Area'))),
               (S, neu('có Category', 'không có Category', A('Thêm: Type = Category hoặc có dịch vụ cùng loại'))),
               (S, neu('có Q', 'không có Q', A('Thêm: tên, địa chỉ, khu vực, mô tả, tên dịch vụ chứa Q'))),
               (S, A('Thêm các tiện ích được chọn'))] + doc('CoSoDichVu (tối đa 501)') +
              [(S, neu('quá 500 cơ sở', 'không quá 500', A('Giữ 500; thêm thông báo thu hẹp'))),
               (S, R('Sắp theo tên; trả trang 20 cơ sở'))]),

    dict(tk='DichVuDuLich.timDaCongBo(tieuChi)', lop='QuanLyDichVuService', ham='TimDichVu',
         sig='TimDichVu(t: TieuChiTraCuu): List<DichVuDuLich>', so='3.5', kieu='Phương thức public của QuanLyDichVuService (IDichVu)',
         muc_dich='Tìm dịch vụ đang công bố khớp tiêu chí (SUC bước 4, BR01-1).',
         chuc_nang='Lấy dịch vụ đang công bố (PublicServices); lọc theo từ khóa, khu vực, loại và khoảng giá; sắp theo tên; trang 20.',
         con='PublicServices (U05), DanhMuc.Ten', goi='TimKiemThongTinService.TraCuuAsync (UC01)',
         vao='t: TieuChiTraCuu (TuKhoa, KhuVuc, Loai, GiaTu, GiaDen, Trang)', ra='Tối đa 20 DichVuDuLich của trang t.Trang',
         tai_nguyen='CSDL', du_lieu='DichVuDuLich (TenDichVu, MoTa, KhuVucPhucVu, LoaiDichVu, GiaThamKhao)',
         khac='Website thêm lọc giá từ–đến, tìm cả trong mô tả, nhận cả tên loại cũ; có phân trang.',
         flow=[(S, A('Lập truy vấn dịch vụ đang công bố (PublicServices)')),
               (S, neu('có TuKhoa', 'không có TuKhoa', A('Thêm: TenDichVu hoặc MoTa chứa TuKhoa'))),
               (S, neu('có KhuVuc', 'không có KhuVuc', A('Thêm: KhuVucPhucVu = t.KhuVuc'))),
               (S, neu('có Loai', 'không có Loai', A('Thêm: LoaiDichVu = mã hoặc tên cũ của Loai'))),
               (S, neu('có GiaTu', 'không có GiaTu', A('Thêm: GiaThamKhao ≥ GiaTu'))),
               (S, neu('có GiaDen', 'không có GiaDen', A('Thêm: GiaThamKhao ≤ GiaDen'))),
               (S, A('Sắp theo TenDichVu, MaDichVu; lấy trang 20 dòng'))] + doc('DichVuDuLich') +
              [(S, R('Trả danh sách DichVuDuLich'))]),

    dict(tk='NhaCungCapDichVu.locDangHoatDong(dsMaNCC)', lop='NghiepVuService', ham='PublicServices',
         sig='PublicServices(): IQueryable<DichVuDuLich>', so='3.6', kieu='Phương thức public của lớp cơ sở NghiepVuService (mọi Service kế thừa)',
         muc_dich='Chỉ giữ dịch vụ của nhà cung cấp đã xác minh, đang hoạt động (BR01-1); website không có hàm lọc nhà cung cấp riêng mà đưa điều kiện này vào truy vấn dịch vụ công bố.',
         chuc_nang='Dựng truy vấn dịch vụ đã duyệt của nhà cung cấp đã xác minh, đang hoạt động, tài khoản còn hoạt động; dịch vụ gắn cơ sở thì phải có cơ sở đã duyệt. Chưa chạy truy vấn.',
         con='Không có',
         goi='TimDichVu, LayChiTiet dịch vụ, LayDanhMucKhuVuc, XemChiTietAsync (UC01); LapKeHoachService, TripWorkspaceService (UC05); DatDichVuService (UC17); BranchService (UC14); ChatService (UC08); PostService; ProductService; DiscoveryService',
         vao='Không có', ra='IQueryable<DichVuDuLich> (truy vấn chưa thực hiện)', tai_nguyen='Không truy cập CSDL (chỉ dựng truy vấn)',
         du_lieu='DichVuDuLich (TrangThaiCongBo, MaNhaCungCap); NhaCungCapDichVu (TrangThaiXacMinh, TrangThaiQuyenHoatDong); TaiKhoan (TrangThai); DichVuCoSo; CoSoDichVu (Status)',
         khac='Thiết kế là hàm của NhaCungCapDichVu nhận dsMaNCC; website gộp điều kiện vào truy vấn dịch vụ công bố, dùng chung cho nhiều UC.',
         flow=[(S, A('Lập truy vấn DichVuDuLich: TrangThaiCongBo = “Đã duyệt”')),
               (S, A('Thêm: nhà cung cấp đã xác minh')),
               (S, A('Thêm: nhà cung cấp đang hoạt động')),
               (S, A('Thêm: tài khoản nhà cung cấp hoạt động')),
               (S, A('Thêm: chưa gắn cơ sở hoặc có cơ sở đã duyệt')),
               (S, R('Trả truy vấn dịch vụ công bố'))]),

    dict(tk='DiaDiemDuLich.timGanViTri(viTri, loaiCanTim)', lop='BranchService', ham='PublicLandmarks (dùng trong PlaceSearchService.Search)',
         sig='PublicLandmarks(): IQueryable<MocDiaDiem>', so='A1.2', kieu='Phương thức public của BranchService, dùng trong PlaceSearchService.Search',
         muc_dich='Cho khách các mốc địa điểm (điểm tham quan) để chọn làm vị trí tìm quanh (luồng A1).',
         chuc_nang='Lấy mốc đã công bố có mốc cha đã công bố; trong Search lọc theo địa giới và tên, sắp theo tên, lấy 8 mốc.',
         con='DiaGioiService.SubtreeQuery', goi='PlaceSearchService.Search, Anchor, LocalSuggestions (UC01); PlacesController (gợi ý mốc); BranchService.Landmarks',
         vao='Không có (bộ lọc Area, Q lấy từ PlaceSearchFilter của Search)', ra='Tối đa 8 MocDiaDiem',
         tai_nguyen='CSDL', du_lieu='MocDiaDiem (Name, Region, IsPublished, ParentId, DonViId)',
         khac='Thiết kế tìm địa điểm gần vị trí theo loại; website không tính khoảng cách cho địa điểm, chỉ đưa mốc để khách chọn làm tâm tìm.',
         flow=[(S, A('Lập truy vấn mốc đã công bố, mốc cha đã công bố')),
               (S, neu('có Area', 'không có Area', A('Thêm: DonViId thuộc cây địa giới Area'))),
               (S, neu('có Q', 'không có Q', A('Thêm: Name hoặc Region chứa Q'))),
               (S, A('Sắp theo Name; lấy 8 mốc'))] + doc('MocDiaDiem') + [(S, R('Trả danh sách mốc'))]),

    dict(tk='CoSoDichVu.timGanViTri(viTri)', lop='PlaceSearchService', ham='Search (phần tìm quanh mốc)',
         sig='Search(f: PlaceSearchFilter, ct: CancellationToken): PlaceSearchPage', so='A1.3', kieu='Phương thức public của PlaceSearchService',
         muc_dich='Tìm cơ sở đã công bố trong bán kính quanh vị trí khách chọn (luồng A1).',
         chuc_nang='Xác định mốc; với từng cơ sở lấy vị trí, tính khoảng cách tới mốc, bỏ cơ sở ngoài bán kính; thêm gợi ý Google hoặc Goong; sắp gần trước.',
         con='Anchor, BranchService.Position, Distance, GoogleMapsClient.Nearby, OpenMapPlaces.Nearby',
         goi='TraCuuThongTinController.TraCuu (UC01); PlacesController.Index (trang khám phá)',
         vao='f: PlaceSearchFilter (AnchorKind, AnchorId, Lat, Lng, RadiusKm 0,1–50, Mode, Sort, IncludeGoogle)',
         ra='PlaceSearchPage: cơ sở trong bán kính kèm khoảng cách, gợi ý bên ngoài, thông báo',
         tai_nguyen='CSDL; Google Maps / Goong', du_lieu='CoSoDichVu (Latitude, Longitude, LocationSource, LocationExpiresAt, GooglePlaceId)',
         khac='Thiết kế đọc cơ sở có tọa độ rồi tính khoảng cách; website lấy vị trí qua Google khi hết hạn (tối đa 10 lần), lọc theo bán kính và ghép gợi ý bên ngoài.',
         flow=[(S, A('Xác định mốc từ f')),
               (S, neu('không lấy được mốc', 'có mốc', A('Bỏ mốc; thêm thông báo chọn mốc khác'))),
               (S, A('Lấy các cơ sở đã lọc (U03)')),
               (S, Loop('còn cơ sở chưa xét', 'đã xét hết', [
                   A('Lấy vị trí cơ sở'), A('Tính khoảng cách tới mốc'),
                   If('trong bán kính', 'ngoài bán kính', [A('Thêm vào kết quả')], [])])),
               (S, neu('có mốc và cho phép gợi ý', 'không gợi ý', A('Thêm gợi ý Google hoặc Goong quanh mốc'))),
               (S, R('Sắp gần trước; trả trang 20 kết quả'))]),

    dict(tk='DiaDiemDuLich.layChiTiet(ma)', lop='DanhMucService', ham='LayChiTiet',
         sig='LayChiTiet(id: long): DiaDiemDuLich?', so='6.2', kieu='Phương thức public của DanhMucService (IDiaDiem)',
         muc_dich='Lấy một địa điểm khách chọn xem (SUC bước 7).', chuc_nang='Đọc địa điểm theo mã, chỉ khi đang hiển thị; không có thì trả null.',
         con='Không có', goi='TimKiemThongTinService.XemChiTietAsync (UC01, trang địa điểm ExploreController.Place)',
         vao='id: long – mã địa điểm', ra='DiaDiemDuLich hoặc null', tai_nguyen='CSDL', du_lieu='DiaDiemDuLich (mọi cột)',
         khac='Website thêm điều kiện DangHienThi; null được XemChiTietAsync đổi thành lỗi E2.',
         flow=[(S, A('Lập truy vấn DiaDiemDuLich: MaDiaDiem = id, đang hiển thị'))] + doc('DiaDiemDuLich', 'Lấy một bản ghi') +
              [(M, If('có bản ghi', 'không có bản ghi', [R('Trả đối tượng DiaDiemDuLich')], [R('Trả null')]))]),

    dict(tk='CoSoDichVu.layChiTiet(ma)', lop='BranchService', ham='Detail',
         sig='Detail(id: long, ct: CancellationToken): BranchPublicPage?', so='6.3', kieu='Phương thức public của BranchService',
         muc_dich='Lấy trang chi tiết một cơ sở đã công bố (SUC bước 7).',
         chuc_nang='Đọc cơ sở công bố theo mã; lấy các dịch vụ đang công bố của cơ sở, vị trí bản đồ và nhà cung cấp.',
         con='PublicBranches, PublicServices (U05), Position', goi='PlacesController.Branch (trang cơ sở /co-so/{id}, UC01)',
         vao='id: long – mã cơ sở', ra='BranchPublicPage (cơ sở, nhà cung cấp, dịch vụ, vị trí, cảnh báo) hoặc null',
         tai_nguyen='CSDL; Google Maps', du_lieu='CoSoDichVu; DichVuCoSo; DichVuDuLich; NhaCungCapDichVu',
         khac='Thiết kế chỉ trả CoSoDichVu; website trả trang gồm cả dịch vụ, nhà cung cấp, vị trí.',
         flow=[(S, A('Lập truy vấn cơ sở công bố theo id'))] + doc('CoSoDichVu', 'Lấy một bản ghi') +
              [(S, chan('có cơ sở', 'không có cơ sở', 'Trả null')),
               (S, A('Lập truy vấn dịch vụ công bố của cơ sở'))] + doc('DichVuDuLich') +
              [(S, A('Lấy vị trí bản đồ; lỗi thì ghi cảnh báo')),
               (S, A('Lập truy vấn nhà cung cấp của cơ sở'))] + doc('NhaCungCapDichVu', 'Lấy một bản ghi') +
              [(S, R('Trả trang chi tiết cơ sở'))]),

    dict(tk='DichVuDuLich.layChiTiet(ma)', lop='QuanLyDichVuService', ham='LayChiTiet',
         sig='LayChiTiet(id: long): DichVuDuLich?', so='6.4', kieu='Phương thức public của QuanLyDichVuService (IDichVu)',
         muc_dich='Lấy một dịch vụ đang công bố (SUC bước 7).', chuc_nang='Đọc dịch vụ theo mã trong tập dịch vụ đang công bố; không có thì trả null.',
         con='PublicServices (U05)',
         goi='TimKiemThongTinService.XemChiTietAsync, LayNhaCungCapAsync (UC01); TravelService.PublicService (đánh giá UC19, đặt dịch vụ UC17, kế hoạch UC05)',
         vao='id: long – mã dịch vụ', ra='DichVuDuLich hoặc null', tai_nguyen='CSDL', du_lieu='DichVuDuLich (mọi cột) và điều kiện của PublicServices',
         khac='Website chỉ trả dịch vụ đang công bố; dùng chung cho nhiều UC qua TravelService.PublicService.',
         flow=[(S, A('Lập truy vấn dịch vụ công bố (PublicServices): MaDichVu = id'))] + doc('DichVuDuLich', 'Lấy một bản ghi') +
              [(M, If('có bản ghi', 'không có bản ghi', [R('Trả đối tượng DichVuDuLich')], [R('Trả null')]))]),

    dict(tk='DanhGiaDichVu.layDanhGiaHienThi(ma)', lop='ReviewService', ham='PublicFeed',
         sig='PublicFeed(serviceId: long, page: int = 1): ReviewFeed', so='6.5', kieu='Phương thức public của ReviewService',
         muc_dich='Lấy đánh giá công khai của một dịch vụ (SUC bước 7).',
         chuc_nang='Đánh giá đã duyệt của yêu cầu đã xác nhận hoặc hoàn thành, không đang chờ kiểm tra kết quả; đếm, tính điểm trung bình; trang 20 mới nhất; chỉ hiện phản hồi đã duyệt.',
         con='TravelService.PublicService (→ LayChiTiet dịch vụ, U10)', goi='Views/Shared/_ServiceReviewSummary (trang chi tiết dịch vụ, UC01)',
         vao='serviceId: long; page: int (1–100000)', ra='ReviewFeed (dịch vụ, 20 đánh giá, tổng số, điểm trung bình, trang); lỗi khi dịch vụ không còn công bố hoặc trang sai',
         tai_nguyen='CSDL', du_lieu='DanhGiaDichVu (SoSao, NoiDung, TrangThai, PhanHoiNCC, TrangThaiPhanHoi, ThoiDiemTao); YeuCauDatDichVu (MaDichVu, TrangThai); KetQuaCungCapDichVu',
         khac='Website thêm điều kiện trạng thái yêu cầu và kết quả kiểm tra, trả điểm trung bình, phân trang.',
         flow=[(S, A('Lấy dịch vụ công bố (PublicService)')),
               (S, chan('dịch vụ còn công bố', 'không còn công bố', 'Báo lỗi dịch vụ không còn công bố')),
               (S, chan('page từ 1 đến 100000', 'page sai', 'Báo lỗi 400')),
               (S, A('Lập truy vấn đánh giá đã duyệt của yêu cầu hợp lệ'))] + doc('DanhGiaDichVu ⋈ YeuCauDatDichVu', 'Nhận số lượng, điểm trung bình, 20 đánh giá') +
              [(S, A('Bỏ phản hồi chưa duyệt')), (S, R('Trả ReviewFeed'))]),

    dict(tk='CauHoi.layTheoMuc(ma)', lop='QaService', ham='List',
         sig='List(donViId: long, page: int = 1): QaListPage', so='6.6', kieu='Phương thức public của QaService',
         muc_dich='Lấy câu hỏi về một điểm đến (SUC bước 7).',
         chuc_nang='Đọc điểm đến (đơn vị hành chính); lấy câu hỏi chưa xóa, mới nhất trước, trang 15; đếm câu trả lời; lấy tên người hỏi.',
         con='FriendService.Names', goi='QaController.List (/hoi-dap/{donViId}); Recent (khối câu hỏi gần đây trên trang điểm đến)',
         vao='donViId: long – mã đơn vị hành chính; page: int', ra='QaListPage (điểm đến, 15 câu hỏi kèm tác giả, số trả lời, đã giải đáp, tổng số); lỗi 404 khi không có điểm đến',
         tai_nguyen='CSDL', du_lieu='DonViHanhChinh; CauHoi (DonViId, AuthorId, AcceptedAnswerId, DeletedAt); TraLoi (QuestionId, DeletedAt)',
         khac='Thiết kế gắn câu hỏi theo mục (địa điểm, cơ sở, dịch vụ); website gắn theo điểm đến (đơn vị hành chính), trang 15.',
         flow=[(S, A('Lập truy vấn DonViHanhChinh theo donViId'))] + doc('DonViHanhChinh', 'Lấy một bản ghi') +
              [(S, chan('có điểm đến', 'không có điểm đến', 'Báo lỗi 404')),
               (S, A('Lập truy vấn CauHoi của điểm đến chưa xóa; mới nhất trước; trang 15'))] + doc('CauHoi') +
              [(S, A('Đếm câu trả lời chưa xóa của từng câu hỏi'))] + doc('TraLoi', 'Nhận số câu trả lời') +
              [(S, A('Lấy tên người hỏi')), (S, R('Trả QaListPage'))]),

    dict(tk='BaiKinhNghiem.layTheoMuc(ma)', lop='DiscoveryService', ham='Detail (phần kinh nghiệm)',
         sig='Detail(id: long, input: DiscoveryCommand?, topic: string?): DiscoveryDetailPage', so='6.7',
         kieu='Phương thức public của DiscoveryService',
         muc_dich='Lấy bài kinh nghiệm của người đã đi gắn với mục khám phá (SUC bước 7).',
         chuc_nang='Lấy kinh nghiệm của mục: đã công bố hoặc của chính người xem; lọc theo chủ đề nếu có; ngày đi gần nhất trước; tối đa 30.',
         con='Không có (phần truy vấn kinh nghiệm)', goi='DiscoveryController.Entry (trang mục khám phá); PlanBoardController',
         vao='id: long – mã mục khám phá; topic: string? – chủ đề', ra='Tối đa 30 DiscoveryExperience trong DiscoveryDetailPage',
         tai_nguyen='CSDL', du_lieu='DiscoveryExperience (EntryId, Status, OwnerId, Topics, VisitedOn)',
         khac='Thiết kế gắn bài theo mục tra cứu; website gắn theo mục khám phá, có kiểm duyệt và chủ đề, tối đa 30.',
         flow=[(S, A('Lập truy vấn kinh nghiệm của mục id')),
               (S, A('Thêm: đã công bố hoặc của người xem')),
               (S, neu('có topic', 'không có topic', A('Thêm: Topics chứa topic'))),
               (S, A('Sắp theo ngày đi giảm dần; lấy 30'))] + doc('DiscoveryExperience') + [(S, R('Trả danh sách kinh nghiệm'))]),
]
for i, u in enumerate(U, 1):
    u['ma'] = f'UC01-U{i:02d}'
