from base import U, A, Err, If, Loop, Opt, Ret

_gui = [
    A('S', 'Type = ChuanHoa(Type); chuẩn hóa tên, khu vực, giá'),
    A('M', 'p = MyProvider(); ValidateServiceBranches(BranchIds)'), A('D', 'SELECT NhaCungCapDichVu, CoSoDichVu'),
    Err('dữ liệu, loại, giá sai', 'throw "0601-04"'),
    Err('tạm ngưng sai', 'throw "0601-03"'),
    Err('Operation not in {GuiDang, LuuNhap}', 'throw 400'),
    A('M', 'hd = ProviderActive(p)'), A('D', 'SELECT NhaCungCapDichVu, TaiKhoan'),
    Err('!hd', 'throw "0601-01"'),
    If('i.Id == 0',
       [A('M', 's = new DichVu(Nhap, TiepNhan); Add(s)')],
       [A('M', 's = XemDichVuAsync(i.Id)'), A('D', 'SELECT DichVuDuLich, BanCapNhatDichVu')]),
    Err('sai phiên bản or có bản chờ duyệt or không đổi gì', 'throw "0601-05/06/07"'),
    If('đã công bố and chỉ đổi thông tin nhẹ',
       [A('M', 'Copy(trường nhẹ, s)'), A('D', 'UPDATE DichVuDuLich')],
       [A('M', 'Copy(i, s); GuiDang: Add(BanCapNhatDichVu(ChoDuyet))'), A('D', 'INSERT | UPDATE DichVuDuLich, BanCapNhatDichVu, DichVuCoSo')]),
    Ret('return')]
_gui_vao = 'i: ServiceInput (Id, Operation GuiDang/LuuNhap, Type, Name, Region, Address, Price, PriceUnit, BranchIds, PlaceId, ảnh, tạm ngưng, Version)'
_gui_ra = 'Không trả giá trị; lỗi 0601-02 không phải dịch vụ của mình, 0601-04 dữ liệu sai, 0601-03 tạm ngưng sai, 400 thao tác sai, 0601-01 NCC không hoạt động, 0601-05 có bản chờ duyệt, 0601-06 không đổi, 0601-07 phiên bản cũ'
_gui_dl = 'DichVuDuLich; BanCapNhatDichVu (SoPhienBan, TrangThaiDuyet); DichVuCoSo; CoSoDichVu; NhaCungCapDichVu'
_gui_con = 'MyProvider, BranchService.ValidateServiceBranches, ServiceKinds.ValidateService, ProviderActive, XemDichVuAsync, PreparePhotos, BranchService.ReplaceServiceBranches'

UNITS = [
    U('1.1.1', 'QuanLyDichVuService.moThemDichVu()', 'QuanLyDichVuService', 'MoBieuMauAsync',
      'MoBieuMauAsync(id: long = 0, chiNhap: bool = true): ServiceInput',
      'Mở biểu mẫu thêm dịch vụ (SUC bước 1–2, gọi với id = 0).',
      'Kiểm tra vai trò; nhà cung cấp phải đủ điều kiện đăng dịch vụ; trả biểu mẫu loại mặc định LuuTru.',
      'id = 0', 'ServiceInput trống; lỗi 0601-01 khi chưa đủ điều kiện',
      'NhaCungCapDichVu; TaiKhoan',
      'Website dùng chung MoBieuMauAsync cho thêm và sửa.',
      [A('M', 'duDieuKien = KiemTraDieuKienDangAsync()'), A('D', 'SELECT NhaCungCapDichVu, TaiKhoan'),
       Err('!duDieuKien', 'throw "0601-01"'),
       Ret('return new ServiceInput(Type = LuuTru)')],
      con='KiemTraDieuKienDangAsync'),

    U('4.1.1', 'QuanLyDichVuService.guiDichVu(dichVu)', 'QuanLyDichVuService', 'GuiDangAsync',
      'GuiDangAsync(i: ServiceInput): void',
      'Gửi dịch vụ mới để xét duyệt hoặc lưu nháp (SUC bước 4–6).',
      'Chuẩn hóa dữ liệu, lấy khu vực từ cơ sở áp dụng; kiểm tra loại, giá (khi gửi), tạm ngưng, thao tác; nhà cung cấp đang hoạt động; '
      'tạo dịch vụ Nhap; gửi thì chuyển ChoDuyet và thêm bản cập nhật chờ duyệt; gắn cơ sở áp dụng.',
      _gui_vao, _gui_ra, _gui_dl,
      'Website cho lưu nháp, gắn dịch vụ với cơ sở; mỗi lần gửi là một bản cập nhật.',
      _gui, con=_gui_con),

    U('7.1.1', 'QuanLyDichVuService.layKetQua(maDichVu)', 'QuanLyDichVuService', 'LayLichSuAsync',
      'LayLichSuAsync(id: long): List<BanCapNhatDichVu>',
      'Xem kết quả xét duyệt dịch vụ (SUC bước 7).',
      'Dịch vụ phải thuộc nhà cung cấp; lấy các bản cập nhật, mới nhất trước (kèm trạng thái duyệt và lý do).',
      'id: long – mã dịch vụ', 'List<BanCapNhatDichVu>; lỗi 0601-02 khi không phải dịch vụ của mình',
      'BanCapNhatDichVu (SoPhienBan, TrangThaiDuyet, LyDo); DichVuDuLich',
      'Khớp thiết kế.',
      [A('M', 's = XemDichVuAsync(id)'), A('D', 'SELECT DichVuDuLich'),
       Err('s == null', 'throw "0601-02"'),
       A('M', 'ds = BanCapNhatDichVu.Where(id).OrderByDescending(SoPhienBan)'), A('D', 'SELECT BanCapNhatDichVu'),
       Ret('return ds')],
      con='XemDichVuAsync'),

    U('A1.1.1', 'QuanLyDichVuService.guiLai(maDichVu, noiDungSua)', 'QuanLyDichVuService', 'CapNhatDichVuAsync',
      'CapNhatDichVuAsync(i: ServiceInput): void',
      'Sửa và gửi lại dịch vụ bị từ chối (luồng A1).',
      'Phải là dịch vụ đã có (Id > 0); gọi GuiDangAsync: kiểm tra phiên bản, không có bản chờ duyệt, có thay đổi; tạo bản cập nhật chờ duyệt mới.',
      _gui_vao, _gui_ra, _gui_dl,
      'Website gọi lại GuiDangAsync.',
      [Err('i.Id <= 0', 'throw "0601-02"')] + _gui, con='GuiDangAsync (U02)'),

    U('A2.1.1', 'QuanLyDichVuService.capNhatVanHanh(maDichVu, thongTin)', 'QuanLyDichVuService', 'CapNhatDichVuAsync',
      'CapNhatDichVuAsync(i: ServiceInput): void',
      'Cập nhật thông tin vận hành (giá, giờ, điều kiện, tạm ngưng) của dịch vụ đã công bố (luồng A2).',
      'Dùng chung CapNhatDichVuAsync: dịch vụ đã duyệt, chỉ đổi trường nhẹ và không đổi cơ sở thì cập nhật ngay, không chờ duyệt.',
      _gui_vao, _gui_ra, _gui_dl,
      'Website phân biệt trường nhẹ (áp dụng ngay) và nội dung chính (chờ duyệt).',
      [Err('i.Id <= 0', 'throw "0601-02"')] + _gui, con='GuiDangAsync (U02)'),

    U('A3.1.1', 'QuanLyDichVuService.doiNoiDungChinh(maDichVu, noiDungMoi)', 'QuanLyDichVuService', 'CapNhatDichVuAsync',
      'CapNhatDichVuAsync(i: ServiceInput): void',
      'Đổi nội dung chính (tên, loại, khu vực, mô tả, ảnh, cơ sở) của dịch vụ đã công bố (luồng A3).',
      'Dùng chung CapNhatDichVuAsync: thay đổi nội dung chính thì tạo bản cập nhật chờ duyệt; dịch vụ vẫn hiển thị bản đã công bố.',
      _gui_vao, _gui_ra, _gui_dl,
      'Khớp thiết kế.',
      [Err('i.Id <= 0', 'throw "0601-02"')] + _gui, con='GuiDangAsync (U02)'),
]
