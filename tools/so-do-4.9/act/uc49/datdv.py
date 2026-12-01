"""Luồng dùng chung cho DatDichVuService.ChapNhanAsync (UC17, UC18): một hàm xử lý mọi quyết định trên yêu cầu đặt.
Mỗi unit chỉ vẽ nhánh của quyết định nó dùng."""
from base import A, Err, If, Opt, Ret

DAU = [A('M', 'y = ChiTietAsync(i.Id); s, p = DichVu, NhaCungCap(y)'), A('D', 'SELECT YeuCauDatDichVu, DichVuDuLich, NhaCungCapDichVu'),
       Err('y.Version != i.Version or y.PhienBan != i.BusinessVersion', 'throw "0701-05"')]
CUOI = [A('M', 'SaveChanges; ThongBao.Tao(bên kia); NhatKy'), A('D', 'UPDATE YeuCauDatDichVu; INSERT ThongBao, NhatKy'),
        Ret('return')]

HUY = DAU + [
    Err('UserId không phải khách hoặc NCC của y', 'throw 404'),
    Err('Reason rỗng or !KiemTraLyDo(Reason)', 'throw 422'),
    Err('y.TrangThai not in {ChoPhanHoi, DeXuatKhac, DaXacNhan}', 'throw 409'),
    Err('y.TrangThai == DaXacNhan and y.NgayBatDau <= HomNay', 'throw 409'),
    A('S', 'y.TrangThai = DaHuy; y.LyDo = Reason'),
] + CUOI

KHACH_PHAN_HOI = DAU + [
    Err('y.MaTaiKhoan != UserId or y.TrangThai != DeXuatKhac', 'throw "0701-05"'),
    A('M', 'conNhan = ProviderActive(p) and s đang tiếp nhận, đã duyệt'), A('D', 'SELECT NhaCungCapDichVu, DichVuDuLich'),
    If('Decision == KhachDongY and conNhan', [A('S', 'y.TrangThai = DaXacNhan')], [A('S', 'y.TrangThai = KhongTiepTuc')]),
] + CUOI

NCC_DAU = DAU + [
    Err('p.MaTaiKhoan != UserId', 'throw 404'),
    Err('y.TrangThai != ChoPhanHoi', 'throw "0701-05"'),
    Err('Decision not in {DaXacNhan, TuChoi, DeXuatKhac}', 'throw 400'),
]

XAC_NHAN = NCC_DAU + [
    A('M', 'MoDatDichVuAsync(y.MaDichVu)'), A('D', 'SELECT DichVuDuLich'),
    Err('dịch vụ không còn nhận', 'throw "0701-01/02"'),
    A('S', 'y.TrangThai = DaXacNhan'),
] + CUOI

TU_CHOI = NCC_DAU + [
    Err('Reason rỗng or !KiemTraLyDo(Reason)', 'throw "0701-06"'),
    A('S', 'y.TrangThai = TuChoi; y.LyDo = Reason'),
] + CUOI

DE_XUAT = NCC_DAU + [
    A('M', 'MoDatDichVuAsync(y.MaDichVu)'), A('D', 'SELECT DichVuDuLich'),
    Err('Text rỗng or Text.Length > 2000', 'throw 400'),
    A('S', 'dk = điều kiện mới (ngày, số người, số lượng, chi phí, lựa chọn)'),
    Err('dk không hợp lệ', 'throw "0701-03"'),
    Err('dk không khác y', 'throw "0701-07"'),
    A('S', 'Copy(dk, y); y.DieuKienDeXuat = Text; y.TrangThai = DeXuatKhac'),
] + CUOI

GHI_NHAN_SU_DUNG = DAU + [
    Err('p.MaTaiKhoan != UserId', 'throw 404'),
    Err('y.TrangThai != DaXacNhan or y.NgayBatDau > HomNay', 'throw 409'),
    If('Decision == DaPhucVu', [A('S', 'y.TrangThai = HoanThanh')], [A('S', 'y.TrangThai = KhongThucHien')]),
] + CUOI
