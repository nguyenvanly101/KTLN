"""Chuẩn hóa bảng đặc tả unit: chữ ký theo UML (Lớp.hàm(tham số: Kiểu): Kiểu), thêm unit mới, sửa lỗi nội dung."""
import json, re

S = json.load(open('specs_old.json', encoding='utf-8'))
KHONG = 'Không có.'


def spec(sig, cn, vao, ra, dl, tt, nl=KHONG):
    return {'Tên, chữ ký': sig, 'Chức năng': cn, 'Đầu vào': vao, 'Đầu ra': ra, 'Dữ liệu': dl, 'Thuật toán': tt, 'Ngoại lệ': nl}


REPLACE = {
    'ThongBao.taoThongBao': spec(
        'ThongBao.taoThongBao(nguoiNhan: Ma, noiDung: String): ThongBao',
        'Tạo một thông báo chưa đọc cho người nhận.',
        'nguoiNhan: Ma – tài khoản nhận; noiDung: String – nội dung thông báo, 1–500 ký tự.',
        'ThongBao. Một đối tượng ThongBao mới được thêm vào giao dịch.',
        'Thêm một dòng ThongBao (MaNguoiNhan, NoiDung, DaDoc, ThoiDiemTao).',
        '1. Tạo ThongBao(MaNguoiNhan = nguoiNhan, NoiDung = noiDung, DaDoc = 0, ThoiDiemTao = thời điểm hiện tại). / 2. Thêm vào giao dịch của hàm điều phối. / 3. Trả đối tượng vừa tạo.'),
    'DichVuDuLich.layGiaThamKhao': spec(
        'DichVuDuLich.layGiaThamKhao(maDichVu: Ma): Tien',
        'Lấy giá tham khảo của một dịch vụ.',
        'maDichVu: Ma.',
        'Tien. Không đổi dữ liệu; trả rỗng khi dịch vụ chưa có giá.',
        'Đọc DichVuDuLich (MaDichVu, GiaThamKhao).',
        '1. Đọc GiaThamKhao của DichVuDuLich có MaDichVu = maDichVu. / 2. Trả kết quả.'),
    'HoatDongLichTrinh.taoHoatDong': spec(
        'HoatDongLichTrinh.taoHoatDong(maKeHoach: Ma, hoatDong: DuLieuNhap): HoatDongLichTrinh',
        'Thêm một hoạt động vào lịch trình của kế hoạch.',
        'maKeHoach: Ma; hoatDong: DuLieuNhap – ngày, giờ, thứ tự, nội dung, chi phí dự kiến, mã địa điểm hoặc dịch vụ (nếu có).',
        'HoatDongLichTrinh. Một đối tượng mới được thêm vào giao dịch.',
        'Thêm một dòng HoatDongLichTrinh (Ngay, Gio, ThuTu, NoiDung, ChiPhiDuKien, TrangThai, PhienBan, MaKeHoach, MaDiaDiem, MaDichVu).',
        '1. Tạo HoatDongLichTrinh từ hoatDong, TrangThai = “Chưa thực hiện”, PhienBan = 1, MaKeHoach = maKeHoach. / 2. Thêm vào giao dịch của hàm điều phối. / 3. Trả đối tượng vừa tạo.'),
    'NhatKyAnToan.ghi': spec(
        'NhatKyAnToan.ghi(suKien: LoaiSuKienAnToan, maTaiKhoan: Ma, doiTuong: String, ketQua: KetQuaSuKien, lyDo: String): void',
        'Ghi một sự kiện an toàn (quyết định có lý do) vào nhật ký, cùng giao dịch với thao tác được ghi nhận (4.5.5).',
        'suKien: LoaiSuKienAnToan; maTaiKhoan: Ma – người thao tác; doiTuong: String – loại và mã đối tượng bị tác động; ketQua: KetQuaSuKien; lyDo: String (có thể rỗng).',
        'void. Một dòng NhatKyAnToan mới được thêm vào giao dịch.',
        'Thêm một dòng NhatKyAnToan (ThoiDiem, LoaiSuKien, DiaChiIP, LoaiDoiTuong, MaDoiTuong, KetQua, LyDo, MaNguoiThaoTac).',
        '1. Tạo NhatKyAnToan với ThoiDiem = thời điểm hiện tại, DiaChiIP của yêu cầu. / 2. Thêm vào giao dịch của hàm điều phối; nhật ký không có thao tác sửa, xóa.'),
    'DichVuDuLich.kiemTraDangTiepNhan': spec(
        'DichVuDuLich.kiemTraDangTiepNhan(): Boolean',
        'Kiểm tra dịch vụ còn được công bố, còn tiếp nhận yêu cầu và còn ít nhất một cơ sở phục vụ đang công bố.',
        'Không có tham số; dùng dịch vụ đã nạp theo mã.',
        'Boolean. Đúng khi còn đặt được; không đổi dữ liệu.',
        'Đọc DichVuDuLich (TrangThaiCongBo, TrangThaiTiepNhan), CoSoDichVu (TrangThai) của các cơ sở phục vụ.',
        '1. Đúng khi TrangThaiCongBo = “Đã công bố”, TrangThaiTiepNhan = “Đang tiếp nhận” và có CoSoDichVu phục vụ với TrangThai = “Đã công bố”. / 2. Ngược lại trả sai.',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành UC17-E1.'),
    'CoSoDichVu.layCoSoPhucVu': spec(
        'CoSoDichVu.layCoSoPhucVu(maDichVu: Ma): CoSoDichVu[0..*]',
        'Lấy các cơ sở đã công bố đang phục vụ một dịch vụ.',
        'maDichVu: Ma.',
        'CoSoDichVu[0..*]. Không đổi dữ liệu; có thể rỗng.',
        'Đọc CoSoDichVu nối DichVuCoSo (MaDichVu, MaCoSo, TrangThai).',
        '1. Đọc CoSoDichVu có TrangThai = “Đã công bố” và có DichVuCoSo(MaDichVu = maDichVu). / 2. Trả kết quả.'),
    'YeuCauDichVuService.tinhThanhTien': spec(
        'YeuCauDichVuService.tinhThanhTien(gia: Tien, soLuong: Integer): Tien',
        'Tính chi phí tạm tính của yêu cầu.',
        'gia: Tien – giá tham khảo (có thể rỗng); soLuong: Integer ≥ 1.',
        'Tien. Rỗng khi dịch vụ chưa có giá.',
        'Không truy cập cơ sở dữ liệu.',
        '1. Nếu gia rỗng: trả rỗng. / 2. Trả gia × soLuong, làm tròn tới đồng.'),
    'YeuCauDichVuService.kiemTraHopLe': spec(
        'YeuCauDichVuService.kiemTraHopLe(yeuCau: DuLieuNhap): Boolean',
        'Kiểm tra dữ liệu yêu cầu do khách nhập.',
        'yeuCau: DuLieuNhap – cơ sở, ngày bắt đầu, ngày kết thúc, giờ đến, giờ đi, số người, số lượng, ghi chú.',
        'Boolean. Đúng khi mọi điều kiện thỏa; sai kèm các trường không thỏa. Không đổi dữ liệu.',
        'Không truy cập cơ sở dữ liệu.',
        '1. Kiểm tra: đủ trường bắt buộc; ngày bắt đầu ≥ hôm nay; ngày kết thúc ≥ ngày bắt đầu; số người, số lượng ≥ 1; ghi chú ≤ 1000 ký tự. / 2. Trả đúng khi mọi điều kiện thỏa.',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành UC17-E2.'),
    'YeuCauDatDichVu.timTheoLuotGui': spec(
        'YeuCauDatDichVu.timTheoLuotGui(nguoiGui: Ma, maLuotGui: String): YeuCauDatDichVu',
        'Tìm yêu cầu đã tạo bởi cùng lượt gửi (chống gửi lặp, 4.6 M5).',
        'nguoiGui: Ma; maLuotGui: String.',
        'YeuCauDatDichVu. Rỗng khi chưa có; không đổi dữ liệu.',
        'Đọc YeuCauDatDichVu (MaNguoiGui, MaLuotGui); chỉ mục duy nhất UX_YeuCauDatDichVu_LuotGui.',
        '1. Đọc YeuCauDatDichVu có MaNguoiGui = nguoiGui và MaLuotGui = maLuotGui. / 2. Trả kết quả.'),
    'YeuCauDatDichVu.taoYeuCau': spec(
        'YeuCauDatDichVu.taoYeuCau(maKhach: Ma, yeuCau: DuLieuNhap, trangThaiMoi: TrangThaiYeuCau): YeuCauDatDichVu',
        'Tạo yêu cầu sử dụng dịch vụ mới.',
        'maKhach: Ma; yeuCau: DuLieuNhap – dữ liệu đã kiểm tra, kèm chi phí tạm tính và mã lượt gửi; trangThaiMoi: “Chờ phản hồi”.',
        'YeuCauDatDichVu. Một đối tượng mới được thêm vào giao dịch.',
        'Thêm một dòng YeuCauDatDichVu (các trường của yêu cầu, ChiPhiTamTinh, TrangThai, PhienBan, MaLuotGui, ThoiDiemGui, MaNguoiGui, MaDichVu, MaCoSo).',
        '1. Tạo YeuCauDatDichVu từ yeuCau, TrangThai = trangThaiMoi, PhienBan = 1, ThoiDiemGui = thời điểm hiện tại, MaNguoiGui = maKhach. / 2. Thêm vào giao dịch của hàm điều phối. / 3. Trả đối tượng vừa tạo.'),
    'YeuCauDatDichVu.layChiTiet': spec(
        'YeuCauDatDichVu.layChiTiet(maYeuCau: Ma, maKhach: Ma [0..1]): YeuCauDatDichVu',
        'Lấy đầy đủ một yêu cầu; khi có maKhach thì chỉ lấy yêu cầu của khách đó (mức 3, 4.5.3).',
        'maYeuCau: Ma; maKhach: Ma – có thể rỗng khi đã kiểm tra quyền bằng kiemTraThuocCoSo.',
        'YeuCauDatDichVu. Rỗng khi không tìm thấy; không đổi dữ liệu.',
        'Đọc YeuCauDatDichVu (MaYeuCau, MaNguoiGui và các trường của yêu cầu).',
        '1. Đọc YeuCauDatDichVu có MaYeuCau = maYeuCau, thêm điều kiện MaNguoiGui = maKhach khi maKhach có giá trị. / 2. Trả kết quả.',
        'Không ném lỗi; hàm điều phối đổi kết quả rỗng thành C03.'),
    'KeHoachChuyenDi.kiemTraCuaKhach': spec(
        'KeHoachChuyenDi.kiemTraCuaKhach(maKhach: Ma): Boolean',
        'Kiểm tra kế hoạch thuộc khách (chủ kế hoạch).',
        'maKhach: Ma.',
        'Boolean. Đúng khi kế hoạch có MaKhach = maKhach; không đổi dữ liệu.',
        'Đọc KeHoachChuyenDi (MaKeHoach, MaKhach).',
        '1. Trả đúng khi KeHoachChuyenDi.MaKhach = maKhach.',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành UC17-E5.'),
    'YeuCauDatDichVu.ganKeHoach': spec(
        'YeuCauDatDichVu.ganKeHoach(maKeHoach: Ma): void',
        'Gắn yêu cầu vào kế hoạch chuyến đi.',
        'maKeHoach: Ma.',
        'void. MaKeHoach của yêu cầu được cập nhật trong giao dịch.',
        'Cập nhật YeuCauDatDichVu (MaKeHoach).',
        '1. Đặt MaKeHoach = maKeHoach. / 2. Thay đổi được ghi cùng giao dịch của hàm điều phối.'),
    'YeuCauDatDichVu.kiemTraChoPhanHoi': spec(
        'YeuCauDatDichVu.kiemTraChoPhanHoi(): Boolean',
        'Kiểm tra yêu cầu còn ở trạng thái chờ phản hồi.',
        'Không có tham số; dùng yêu cầu đã nạp.',
        'Boolean. Đúng khi TrangThai = “Chờ phản hồi”; không đổi dữ liệu.',
        'Đọc YeuCauDatDichVu (TrangThai).',
        '1. Trả đúng khi TrangThai = “Chờ phản hồi”.',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành C05.'),
    'YeuCauDatDichVu.capNhat': spec(
        'YeuCauDatDichVu.capNhat(thayDoi: DuLieuNhap, phienBan: Integer): Integer',
        'Sửa hoặc rút yêu cầu đang chờ, chỉ khi phiên bản chưa đổi (4.6 M1).',
        'thayDoi: DuLieuNhap – các trường thay đổi hoặc cờ rút yêu cầu; phienBan: Integer – phiên bản khách đã xem.',
        'Integer. Số dòng được ghi (0 hoặc 1).',
        'Cập nhật YeuCauDatDichVu (các trường của yêu cầu, TrangThai, PhienBan).',
        '1. Cập nhật YeuCauDatDichVu theo thayDoi (rút: TrangThai = “Đã hủy”), PhienBan + 1, với điều kiện TrangThai = “Chờ phản hồi” và PhienBan = phienBan. / 2. Trả số dòng được ghi.',
        'Không ném lỗi; 0 dòng được hàm điều phối đổi thành C05.'),
    'YeuCauDatDichVu.apDungDeXuat': spec(
        'YeuCauDatDichVu.apDungDeXuat(dongY: Boolean, phienBan: Integer): Integer',
        'Ghi quyết định của khách với đề xuất điều kiện khác của nhà cung cấp, chỉ khi đề xuất chưa đổi (4.6 M1).',
        'dongY: Boolean; phienBan: Integer – phiên bản đề xuất khách đã xem.',
        'Integer. Số dòng được ghi (0 hoặc 1).',
        'Cập nhật YeuCauDatDichVu (điều kiện, TrangThai, PhienBan).',
        '1. Nếu dongY: chép điều kiện đề xuất vào yêu cầu, TrangThai = “Đã xác nhận”; ngược lại TrangThai = “Đã hủy”. / 2. PhienBan + 1, điều kiện PhienBan = phienBan. / 3. Trả số dòng được ghi.',
        'Không ném lỗi; 0 dòng được hàm điều phối đổi thành UC17-E3.'),
    'DeNghiDieuChinhDichVu.timTheoLuotGui': spec(
        'DeNghiDieuChinhDichVu.timTheoLuotGui(nguoiGui: Ma, maLuotGui: String): DeNghiDieuChinhDichVu',
        'Tìm đề nghị đã tạo bởi cùng lượt gửi (chống gửi lặp, 4.6 M5).',
        'nguoiGui: Ma; maLuotGui: String.',
        'DeNghiDieuChinhDichVu. Rỗng khi chưa có; không đổi dữ liệu.',
        'Đọc DeNghiDieuChinhDichVu (MaNguoiGui, MaLuotGui).',
        '1. Đọc DeNghiDieuChinhDichVu có MaNguoiGui = nguoiGui và MaLuotGui = maLuotGui. / 2. Trả kết quả.'),
    'YeuCauDatDichVu.kiemTraTruocNgaySuDung': spec(
        'YeuCauDatDichVu.kiemTraTruocNgaySuDung(): Boolean',
        'Kiểm tra hôm nay còn trước ngày sử dụng của yêu cầu.',
        'Không có tham số; dùng yêu cầu đã nạp và ngày hiện tại của máy chủ.',
        'Boolean. Đúng khi hôm nay < NgayBatDau; không đổi dữ liệu.',
        'Đọc YeuCauDatDichVu (NgayBatDau).',
        '1. Trả đúng khi ngày hiện tại < NgayBatDau.',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành UC17-E4 hoặc UC18-E4.'),
    'DeNghiDieuChinhDichVu.taoDeNghi': spec(
        'DeNghiDieuChinhDichVu.taoDeNghi(maYeuCau: Ma, dieuKienMoi: DuLieuNhap): DeNghiDieuChinhDichVu',
        'Tạo đề nghị điều chỉnh cho yêu cầu đã xác nhận.',
        'maYeuCau: Ma; dieuKienMoi: DuLieuNhap – điều kiện mới, kèm mã lượt gửi.',
        'DeNghiDieuChinhDichVu. Một đối tượng mới được thêm vào giao dịch.',
        'Thêm một dòng DeNghiDieuChinhDichVu (điều kiện mới, TrangThai, PhienBan, MaLuotGui, ThoiDiemGui, MaYeuCau).',
        '1. Tạo DeNghiDieuChinhDichVu từ dieuKienMoi, TrangThai = “Chờ phản hồi”, PhienBan = 1. / 2. Thêm vào giao dịch của hàm điều phối. / 3. Trả đối tượng vừa tạo.'),
    'YeuCauDatDichVu.capNhatTrangThai': spec(
        'YeuCauDatDichVu.capNhatTrangThai(trangThaiMoi: TrangThaiYeuCau, lyDo: String, phienBan: Integer [0..1]): Integer',
        'Chuyển trạng thái yêu cầu, chỉ từ trạng thái nguồn hợp lệ theo biểu đồ trạng thái Hình 4.32 (4.6 M2); khi có phienBan thì so cả phiên bản (M1).',
        'trangThaiMoi: TrangThaiYeuCau; lyDo: String – bắt buộc khi từ chối, hủy; phienBan: Integer – có thể rỗng.',
        'Integer. Số dòng được ghi (0 hoặc 1).',
        'Cập nhật YeuCauDatDichVu (TrangThai, LyDo, PhienBan); ràng buộc CK_YeuCauDatDichVu_LyDo.',
        '1. Lấy tập trạng thái nguồn hợp lệ của trangThaiMoi từ biểu đồ trạng thái. / 2. Cập nhật TrangThai = trangThaiMoi, LyDo = lyDo, PhienBan + 1 với điều kiện TrangThai thuộc tập nguồn và PhienBan = phienBan khi phienBan có giá trị. / 3. Trả số dòng được ghi.',
        'Không ném lỗi; 0 dòng được hàm điều phối đổi thành C05 hoặc UC18-E2.'),
    'YeuCauDichVuService.kiemTraLyDo': spec(
        'YeuCauDichVuService.kiemTraLyDo(lyDo: String): Boolean',
        'Kiểm tra lý do hủy.',
        'lyDo: String.',
        'Boolean. Đúng khi lyDo sau khi bỏ khoảng trắng có 10–500 ký tự; không đổi dữ liệu.',
        'Không truy cập cơ sở dữ liệu.',
        '1. Bỏ khoảng trắng hai đầu. / 2. Trả đúng khi độ dài trong 10–500.',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành UC17-E2.'),
    'YeuCauDatDichVu.timChuaChotQuaHan': spec(
        'YeuCauDatDichVu.timChuaChotQuaHan(homNay: Date, toiDa: Integer): YeuCauDatDichVu[0..*]',
        'Tìm các yêu cầu chưa chốt mà đã qua ngày sử dụng (BR17-3).',
        'homNay: Date; toiDa: Integer – số yêu cầu tối đa mỗi lần chạy.',
        'YeuCauDatDichVu[0..*]. Không đổi dữ liệu; có thể rỗng.',
        'Đọc YeuCauDatDichVu (TrangThai, NgayBatDau).',
        '1. Đọc tối đa toiDa YeuCauDatDichVu có TrangThai = “Chờ phản hồi” và NgayBatDau < homNay, sắp theo NgayBatDau. / 2. Trả kết quả.'),
    # thêm phiên bản (M1)
    'CoSoDichVu.capNhatThongTin': spec(
        'CoSoDichVu.capNhatThongTin(giaTriMoi: String, phienBan: Integer): Integer',
        'Sửa mục thông tin cơ sở bị báo sai, chỉ khi nội dung chưa bị người khác đổi (4.6 M1).',
        'giaTriMoi: String; phienBan: Integer – PhienBanNoiDung nhà cung cấp đã xem.',
        'Integer. Số dòng được ghi (0 hoặc 1).',
        'Cập nhật CoSoDichVu (cột của mục bị báo sai, PhienBanNoiDung).',
        '1. Cập nhật cột ứng với mục bị báo sai = giaTriMoi, PhienBanNoiDung + 1 với điều kiện PhienBanNoiDung = phienBan. / 2. Trả số dòng được ghi.',
        'Không ném lỗi; 0 dòng được hàm điều phối đổi thành C05.'),
    'HoSoXacMinhNhaCungCap.capNhatTrangThai': spec(
        'HoSoXacMinhNhaCungCap.capNhatTrangThai(trangThaiMoi: TrangThaiHoSo, phienBan: Integer [0..1]): Integer',
        'Chuyển trạng thái hồ sơ xác minh, chỉ từ “Chờ xác minh” và khi phiên bản chưa đổi (4.6 M1, M2).',
        'trangThaiMoi: TrangThaiHoSo – Đã xác minh, Cần bổ sung, Bị từ chối; phienBan: Integer – phiên bản quản trị viên đã xem; rỗng khi xác minh tự động lúc duyệt cơ sở đầu tiên (UC16).',
        'Integer. Số dòng được ghi (0 hoặc 1).',
        'Cập nhật HoSoXacMinhNhaCungCap (TrangThaiXuLy, PhienBan).',
        '1. Cập nhật TrangThaiXuLy = trangThaiMoi, PhienBan + 1 với điều kiện TrangThaiXuLy = “Chờ xác minh” và PhienBan = phienBan khi phienBan có giá trị. / 2. Trả số dòng được ghi.',
        'Không ném lỗi; 0 dòng được hàm điều phối đổi thành C05.'),
    'HoatDongLichTrinh.capNhat': spec(
        'HoatDongLichTrinh.capNhat(thayDoi: DuLieuNhap, phienBan: Integer [0..1]): Integer',
        'Sửa hoạt động lịch trình; khi có phienBan thì chỉ ghi nếu phiên bản chưa đổi (4.6 M1).',
        'thayDoi: DuLieuNhap – ngày, giờ, thứ tự, nội dung, chi phí; phienBan: Integer – có thể rỗng.',
        'Integer. Số dòng được ghi.',
        'Cập nhật HoatDongLichTrinh (Ngay, Gio, ThuTu, NoiDung, ChiPhiDuKien, PhienBan).',
        '1. Cập nhật các trường theo thayDoi, PhienBan + 1, thêm điều kiện PhienBan = phienBan khi phienBan có giá trị. / 2. Trả số dòng được ghi.',
        'Không ném lỗi; 0 dòng được hàm điều phối đổi thành C05.'),
    'KeHoachChuyenDi.capNhatTrangThai': spec(
        'KeHoachChuyenDi.capNhatTrangThai(trangThai: TrangThaiKeHoach, phienBan: Integer [0..1]): Integer',
        'Chuyển trạng thái kế hoạch (Nháp, Đã chấp nhận); khi có phienBan thì chỉ ghi nếu phiên bản chưa đổi (4.6 M1).',
        'trangThai: TrangThaiKeHoach; phienBan: Integer – có thể rỗng.',
        'Integer. Số dòng được ghi.',
        'Cập nhật KeHoachChuyenDi (TrangThai, PhienBan).',
        '1. Cập nhật TrangThai = trangThai, PhienBan + 1, thêm điều kiện PhienBan = phienBan khi phienBan có giá trị. / 2. Trả số dòng được ghi.',
        'Không ném lỗi; 0 dòng được hàm điều phối đổi thành C05.'),
    'NhaCungCapDichVu.capNhatQuyenHoatDong': spec(
        'NhaCungCapDichVu.capNhatQuyenHoatDong(trangThaiMoi: TrangThaiQuyenHoatDong, phienBan: Integer): Integer',
        'Đổi quyền hoạt động của nhà cung cấp (tạm đình chỉ, thu hồi), chỉ từ trạng thái nguồn hợp lệ và khi phiên bản chưa đổi (4.6 M1, M2).',
        'trangThaiMoi: TrangThaiQuyenHoatDong; phienBan: Integer – phiên bản quản trị viên đã xem.',
        'Integer. Số dòng được ghi (0 hoặc 1).',
        'Cập nhật NhaCungCapDichVu (TrangThaiQuyenHoatDong, PhienBan).',
        '1. Cập nhật TrangThaiQuyenHoatDong = trangThaiMoi, PhienBan + 1 với điều kiện trạng thái nguồn hợp lệ (Hình 4.33) và PhienBan = phienBan. / 2. Trả số dòng được ghi.',
        'Không ném lỗi; 0 dòng được hàm điều phối đổi thành C05.'),
}

NEW = {
    'CuocTroChuyen.kiemTraThanhVien': spec(
        'CuocTroChuyen.kiemTraThanhVien(maTaiKhoan: Ma): Boolean',
        'Kiểm tra tài khoản là một bên của cuộc trò chuyện (mức 3, 4.5.3).',
        'maTaiKhoan: Ma – người gửi, người đọc hoặc người chặn.',
        'Boolean. Đúng khi tài khoản thuộc cuộc trò chuyện; không đổi dữ liệu.',
        'Đọc ThanhVienCuocTroChuyen (MaCuoc, MaTaiKhoan).',
        '1. Trả đúng khi có ThanhVienCuocTroChuyen(MaCuoc = mã cuộc trò chuyện, MaTaiKhoan = maTaiKhoan).',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành C03.'),
    'DanhGiaDichVu.kiemTraChuCoSo': spec(
        'DanhGiaDichVu.kiemTraChuCoSo(maDanhGia: Ma, maTaiKhoan: Ma): Boolean',
        'Kiểm tra đánh giá thuộc dịch vụ của nhà cung cấp đang đăng nhập (mức 3, 4.5.3).',
        'maDanhGia: Ma; maTaiKhoan: Ma.',
        'Boolean. Đúng khi đánh giá thuộc dịch vụ của nhà cung cấp; không đổi dữ liệu.',
        'Đọc DanhGiaDichVu nối YeuCauDatDichVu, DichVuDuLich (MaNhaCungCap).',
        '1. Đọc DichVuDuLich của yêu cầu được đánh giá. / 2. Trả đúng khi MaNhaCungCap = nhà cung cấp của maTaiKhoan.',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành C03.'),
    'DeNghiDieuChinhDichVu.layDeNghi': spec(
        'DeNghiDieuChinhDichVu.layDeNghi(maDeNghi: Ma): DeNghiDieuChinhDichVu',
        'Lấy đề nghị điều chỉnh kèm mã yêu cầu và điều kiện mới.',
        'maDeNghi: Ma.',
        'DeNghiDieuChinhDichVu. Rỗng khi không tìm thấy; không đổi dữ liệu.',
        'Đọc DeNghiDieuChinhDichVu (MaDeNghi, MaYeuCau, điều kiện mới, TrangThai).',
        '1. Đọc DeNghiDieuChinhDichVu có MaDeNghi = maDeNghi. / 2. Trả kết quả.',
        'Không ném lỗi; kết quả rỗng được hàm điều phối đổi thành C03.'),
    'KeHoachChuyenDi.kiemTraChuChuyenVaNgay': spec(
        'KeHoachChuyenDi.kiemTraChuChuyenVaNgay(maKhach: Ma, homNay: Date): Boolean',
        'Kiểm tra khách là chủ chuyến đi và hôm nay nằm trong thời gian chuyến đi.',
        'maKhach: Ma; homNay: Date.',
        'Boolean. Không đổi dữ liệu.',
        'Đọc KeHoachChuyenDi (MaKhach, NgayBatDau, NgayKetThuc, TrangThai).',
        '1. Trả đúng khi MaKhach = maKhach, TrangThai = “Đã chấp nhận” và NgayBatDau ≤ homNay ≤ NgayKetThuc.',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành UC12-E1.'),
    'ThanhVienChuyenDi.kiemTraThuocChuyenDi': spec(
        'ThanhVienChuyenDi.kiemTraThuocChuyenDi(maKeHoach: Ma, maKhach: Ma): Boolean',
        'Kiểm tra khách là chủ hoặc thành viên đã tham gia của chuyến đi.',
        'maKeHoach: Ma; maKhach: Ma.',
        'Boolean. Không đổi dữ liệu.',
        'Đọc KeHoachChuyenDi (MaKhach), ThanhVienChuyenDi (MaKeHoach, MaKhachThamGia, TrangThaiThamGia).',
        '1. Trả đúng khi KeHoachChuyenDi(maKeHoach).MaKhach = maKhach hoặc có ThanhVienChuyenDi(MaKeHoach = maKeHoach, MaKhachThamGia = maKhach, TrangThaiThamGia = “Đã tham gia”).',
        'Không ném lỗi; hàm điều phối đổi kết quả sai thành UC13-E1.'),
    'TuyenDuong.layTheoKhach': spec(
        'TuyenDuong.layTheoKhach(maKhach: Ma): TuyenDuong[0..*]',
        'Lấy các tuyến đường khách đã lưu.',
        'maKhach: Ma.',
        'TuyenDuong[0..*]. Không đổi dữ liệu; có thể rỗng.',
        'Đọc TuyenDuong (MaKhach, TenTuyen, PhuongTien) kèm DiemTuyenDuong (ThuTu, ViDo, KinhDo).',
        '1. Đọc TuyenDuong có MaKhach = maKhach kèm DiemTuyenDuong sắp theo ThuTu. / 2. Trả kết quả.'),
}

TYPES = {'tieuChi': 'TieuChiTraCuu', 'noiDung': 'String', 'moTa': 'String', 'phanHoi': 'String', 'thongTin': 'DuLieuNhap',
         'lyDo': 'String', 'ngayChi': 'Date', 'maHoatDong': 'Ma', 'tep': 'Tep', 'coSo': 'DuLieuNhap', 'dichVu': 'DuLieuNhap',
         'hoSo': 'DuLieuNhap', 'nhuCau': 'DuLieuNhap', 'yeuCau': 'DuLieuNhap', 'soSao': 'Integer', 'dsTep': 'Tep[1..*]'}

out = {}
for k, v in S.items():
    v = dict(v)
    v.pop('uc', None)
    v.pop('Được gọi bởi', None)
    if k in REPLACE:
        v = REPLACE[k]
    else:
        cls, fn = k.split('.')
        sig = v['Tên, chữ ký']
        # hàm kiểm tra của Service: kiểu tham số và trả Boolean
        if cls.endswith('Service') and fn.startswith('kiemTra') and sig.endswith(': void'):
            ps = re.search(r'\((.*)\)', sig).group(1)
            ps2 = ', '.join(p.strip() if ':' in p else f'{p.strip()}: {TYPES.get(p.strip(), "DuLieuNhap")}' for p in ps.split(',') if p.strip())
            v['Tên, chữ ký'] = f'{k}({ps2}): Boolean'
            v['Đầu vào'] = ps2 + '.'
            v['Đầu ra'] = 'Boolean. Đúng khi mọi điều kiện thỏa; sai kèm các trường không thỏa để View báo lỗi tại trường, giữ dữ liệu đã nhập. Không đổi dữ liệu.'
        if re.match(r'(lay|tim|kiemTra|dem|loc)', fn):
            for f in ('Thuật toán', 'Chức năng'):
                v[f] = v[f].replace('Cập nhật: ', 'Đọc ').replace(' / 2. Thay đổi được ghi cùng giao dịch của hàm điều phối.', ' / 2. Trả kết quả.')
            if 'C05' in v['Ngoại lệ'] and fn.startswith(('lay', 'tim', 'loc')):
                v['Ngoại lệ'] = 'Không có; dòng được khóa ghi tới khi giao dịch kết thúc.' if fn == 'layDeGhi' else KHONG
        else:
            v['Thuật toán'] = re.sub(r'^1\. Đọc (Cập nhật|Chép|Ghi)', r'1. \1', v['Thuật toán'])
        if k == 'DiaDiemDuLich.timTheoTieuChi':
            v['Tên, chữ ký'] = v['Tên, chữ ký'].replace('): DiaDiemDuLich', '): DiaDiemDuLich[0..*]')
            v['Đầu ra'] = v['Đầu ra'].replace('DiaDiemDuLich.', 'DiaDiemDuLich[0..*].', 1)
    out[k] = v
for k, v in NEW.items():
    out[k] = v
for k in ('KeHoachChuyenDi.danhDauThayDoi', 'QuyetDinhQuyenHoatDong.layQuyetDinh'):
    out.pop(k, None)
json.dump(out, open('specs_new.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(out))

# --- hậu xử lý: câu chữ thuật toán ghi, kết quả của lệnh ghi có điều kiện
import glob, dsl
cw = set()
def walk(items, svc):
    for i, it in enumerate(items):
        if it.kind == 'call' and it.mode == 'cwrite':
            nxt = items[i + 1] if i + 1 < len(items) else None
            if nxt is not None and nxt.kind == 'frame' and any('0 dòng' in (op['guard'] or '') or 'dòng được ghi' in (op['guard'] or '') for op in nxt.operands):
                cw.add(f'{it.cls}.{it.text.split("(")[0]}')
        if it.kind == 'frame':
            for op in it.operands:
                walk(op['items'], svc)
for f in glob.glob('dsl/*.txt'):
    for fig in dsl.parse(f):
        walk(fig['items'], fig['service'])
for k, v in out.items():
    t = v['Thuật toán']
    t = t.replace('1. Cập nhật: Cập nhật ', '1. Cập nhật ').replace('1. Cập nhật: Chép', '1. Chép').replace('1. Cập nhật: Ghi riêng', '1. Ghi riêng').replace('1. Cập nhật: Đặt', '1. Đặt').replace('1. Cập nhật: ', '1. Cập nhật ')
    v['Thuật toán'] = t
    if k in cw and not v['Tên, chữ ký'].endswith(': Integer'):
        v['Tên, chữ ký'] = re.sub(r':\s*\w+(\[[^\]]*\])?$', ': Integer', v['Tên, chữ ký'])
        v['Đầu ra'] = 'Integer. Số dòng được ghi (0 hoặc 1); chỉ ghi khi trạng thái nguồn còn hợp lệ (4.6 M2).'
        if 'số dòng' not in v['Thuật toán']:
            v['Thuật toán'] = v['Thuật toán'].replace(' / 2. Thay đổi được ghi cùng giao dịch của hàm điều phối.', '') + ' / 2. Trả số dòng được ghi.'
        v['Ngoại lệ'] = 'Không ném lỗi; 0 dòng được hàm điều phối đổi thành mã lỗi tương ứng (C03 hoặc C05).'
        print('cwrite ->', k)
out['NhaCungCapDichVu.capNhatTrangThaiXacMinh']['Thuật toán'] = '1. Cập nhật NhaCungCapDichVu.TrangThaiXacMinh = trangThai, PhienBan + 1. / 2. Thay đổi được ghi cùng giao dịch của hàm điều phối.'
json.dump(out, open('specs_new.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
