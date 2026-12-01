from base import U, A, Err, If, Loop, Opt, Ret

_duyet_dau = [
    A('M', 'v = BanCapNhatDichVu.Find(i.Id); maxVer = Max(SoPhienBan)'), A('D', 'SELECT BanCapNhatDichVu'),
    Err('v.TrangThai != ChoDuyet or i.Version != v.SoPhienBan or v.SoPhienBan != maxVer', 'throw "0602-03"'),
    A('M', 's = DichVuDuLich.Find(v.MaDichVu)'), A('D', 'SELECT DichVuDuLich'),
    Err('Decision not in {DaDuyet, TuChoi, CanSua}', 'throw 400')]

UNITS = [
    U('1.1.1', 'XetDuyetService.layChoDuyet()', 'XetDuyetDichVuService', 'MoDanhSachChoDuyetAsync',
      'MoDanhSachChoDuyetAsync(q: string?, status: string, page: int): FilteredPage<AdminReviewRow>',
      'Quản trị viên mở danh sách bản cập nhật dịch vụ cần xét duyệt (SUC bước 1–2).',
      'Kiểm tra vai trò; chuẩn hóa từ khóa; trạng thái lọc thuộc ChoDuyet/DaDuyet/CanSua/TuChoi (hoặc rỗng); lấy bản cập nhật kèm tên nhà cung cấp, '
      'lọc theo trạng thái và từ khóa (tên dịch vụ, tên nhà cung cấp), mới gửi trước; phân trang.',
      'q: string? – từ khóa; status: string; page: int', 'FilteredPage<AdminReviewRow>; lỗi 403, 400 khi bộ lọc sai',
      'BanCapNhatDichVu; DichVuDuLich; NhaCungCapDichVu',
      'Thiết kế chỉ lấy bản chờ duyệt; website có lọc trạng thái, tìm kiếm, phân trang.',
      [Err('!RoleRequired(Admin)', 'throw 403'),
       A('S', 'q = SearchText(q)'),
       Err('status not in {"", ChoDuyet, DaDuyet, CanSua, TuChoi}', 'throw 400'),
       A('M', 'rows = BanCapNhat JOIN DichVu JOIN NhaCungCap .Where(status, q).OrderByDescending(ThoiDiemGui)'),
       A('M', 'trang = PageOf(rows, page)'), A('D', 'SELECT BanCapNhatDichVu, DichVuDuLich, NhaCungCapDichVu'),
       Ret('return trang')],
      con='SearchText, ValidFilter, PageOf'),

    U('3.1.1', 'XetDuyetService.xemChiTiet(maBan)', 'XetDuyetDichVuService', 'XemNoiDungAsync',
      'XemNoiDungAsync(id: long): (BanCapNhatDichVu, DichVuDuLich, NhaCungCapDichVu)?',
      'Xem nội dung bản cập nhật cần duyệt cùng bản đang công bố và nhà cung cấp (SUC bước 3–4).',
      'Đọc bản cập nhật; không có thì trả null; đọc dịch vụ hiện tại và nhà cung cấp để so sánh.',
      'id: long – mã bản cập nhật', '(bản chờ duyệt, dịch vụ hiện tại, nhà cung cấp) hoặc null; lỗi 403 khi không phải quản trị viên',
      'BanCapNhatDichVu; DichVuDuLich; NhaCungCapDichVu',
      'Khớp thiết kế.',
      [Err('!RoleRequired(Admin)', 'throw 403'),
       A('M', 'v = BanCapNhatDichVu.Single(id)'), A('D', 'SELECT BanCapNhatDichVu'),
       Err('v == null', 'return null'),
       A('M', 's = DichVuDuLich.Find(v.MaDichVu); p = NhaCungCap.Find(s.MaNhaCungCap)'), A('D', 'SELECT DichVuDuLich, NhaCungCapDichVu'),
       Ret('return (v, s, p)')]),

    U('5.1.1', 'XetDuyetService.duyet(maBan)', 'XetDuyetDichVuService', 'DuyetAsync',
      'DuyetAsync(i: CommandInput): void',
      'Duyệt bản cập nhật dịch vụ (SUC bước 5–6, Decision = DaDuyet).',
      'Bản cập nhật phải đang chờ, đúng phiên bản và là bản mới nhất; nhà cung cấp phải đang hoạt động; ghi kết quả duyệt; '
      'chép nội dung bản vào dịch vụ, gắn cơ sở theo bản, đặt phiên bản công bố, DaDuyet, TiepNhan; báo cho nhà cung cấp.',
      'i: CommandInput (Id, Version, Decision = DaDuyet)', 'Không trả giá trị; lỗi 0602-03 bản không còn chờ/không mới nhất, 0602-04 NCC không hoạt động, 400 quyết định sai',
      'BanCapNhatDichVu (TrangThaiDuyet, MaAdminDuyet, ThoiDiemDuyet); DichVuDuLich; DichVuCoSo; ThongBao',
      'Website dùng chung DuyetAsync cho duyệt, từ chối, yêu cầu sửa.',
      _duyet_dau + [
          A('M', 'hd = ProviderActive(s.MaNhaCungCap)'), A('D', 'SELECT NhaCungCapDichVu'),
          Err('!hd', 'throw "0602-04"'),
          A('M', 'v.TrangThai = DaDuyet; ReplaceServiceBranches; Copy(v, s); s.TrangThaiCongBo = DaDuyet'),
          A('D', 'UPDATE BanCapNhatDichVu, DichVuDuLich, DichVuCoSo'),
          A('M', 'ThongBao.Tao(NCC)'), A('D', 'INSERT ThongBao'),
          Ret('return')],
      con='ProviderActive, BranchService.ReplaceServiceBranches, ThongBaoService.Tao'),

    U('A1.1.1', 'XetDuyetService.tuChoi(maBan, ketQua, lyDo)', 'XetDuyetDichVuService', 'DuyetAsync',
      'DuyetAsync(i: CommandInput): void',
      'Từ chối hoặc yêu cầu sửa bản cập nhật dịch vụ (luồng A1, Decision = TuChoi | CanSua).',
      'Kiểm tra bản như U03; phải có lý do hợp lệ; ghi kết quả và lý do; dịch vụ chưa từng công bố thì đổi trạng thái theo quyết định; báo cho nhà cung cấp.',
      'i: CommandInput (Id, Version, Decision = TuChoi | CanSua, Reason)', 'Không trả giá trị; lỗi 0602-03, 400, 0602-02 thiếu lý do',
      'BanCapNhatDichVu (TrangThaiDuyet, LyDo); DichVuDuLich; ThongBao',
      'Thiết kế tách tuChoi; website dùng chung DuyetAsync.',
      _duyet_dau + [
          Err('Reason rỗng or !KiemTraLyDo(Reason)', 'throw "0602-02"'),
          A('S', 'v.TrangThai = Decision; v.LyDo = Reason'),
          Opt('s.PhienBanCongBo == null', [A('S', 's.TrangThaiCongBo = Decision')]),
          A('M', 'SaveChanges; ThongBao.Tao(NCC)'), A('D', 'UPDATE BanCapNhatDichVu, DichVuDuLich; INSERT ThongBao'),
          Ret('return')],
      con='KiemTraLyDo, ThongBaoService.Tao'),
]
