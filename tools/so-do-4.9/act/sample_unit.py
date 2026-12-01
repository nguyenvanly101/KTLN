"""Mẫu cách hiểu unit mới cho UC04 – khách du lịch:
- sequence: Model là MỘT đường sống; hàm điều phối guiBaoSai gọi các hàm con bằng thông điệp tự gọi trên Model
  (đúng các thông điệp chương 3), hàm con nào truy cập dữ liệu thì gửi câu lệnh tới CSDL;
- unit = hàm con nhỏ nhất (không gọi hàm nào khác), guiBaoSai là hàm điều phối nên không phải unit;
- activity của một unit chỉ có các bước bên trong hàm đó, không gọi hàm khác."""
import sys
from seqdraw import layout, to_png

L = [('K', 'Khách du lịch tự túc', 'actor'), ('V', ':BaoSaiView', 'obj'), ('C', ':BaoSaiController', 'obj'),
     ('M', ':BaoSaiService (Model)', 'obj'), ('DB', ':CSDL', 'obj')]
E = [
    ('m', 'K', 'V', '3: guiBaoSai(muc, moTa)'),
    ('m', 'V', 'C', '3.1: guiBaoSai(loai, ma, muc, moTa)'),
    ('m', 'C', 'M', '3.1.1: guiBaoSai(loai, ma, muc, moTa)'),
    ('m', 'M', 'M', '3.2: kiemTraMoTa(moTa)'),
    ('f', 'break', 'thiếu mô tả'),
    ('r', 'M', 'C', 'lỗi UC04-E1'), ('m', 'C', 'V', 'E1: baoLoi(moTa)'),
    ('x',),
    ('f', 'alt', 'thông tin cơ sở'),
    ('m', 'M', 'M', '3.3: kiemTraDangCongBo(maCoSo)'),
    ('m', 'M', 'DB', '3.3.1: SELECT CoSoDichVu'), ('r', 'DB', 'M', 'TrangThai'),
    ('f', 'break', 'cơ sở không còn công bố'),
    ('r', 'M', 'C', 'lỗi UC04-E3'), ('m', 'C', 'V', 'E3: thongBaoKhongBaoDuoc()'),
    ('x',),
    ('m', 'M', 'M', '3.4: kiemTraTrung(maKhach, maCoSo, muc)'),
    ('m', 'M', 'DB', '3.4.1: SELECT BaoSaiCoSo'), ('r', 'DB', 'M', 'số báo sai đang chờ'),
    ('f', 'break', 'đã có báo sai đang chờ'),
    ('r', 'M', 'C', 'lỗi UC04-E2'), ('m', 'C', 'V', 'E2: thongBaoDaBao()'),
    ('x',),
    ('m', 'M', 'M', '3.5: taoBaoSai(maKhach, maCoSo, muc, moTa)'),
    ('m', 'M', 'DB', '3.5.1: INSERT BaoSaiCoSo'), ('r', 'DB', 'M', 'số dòng'),
    ('e', 'thông tin chung'),
    ('m', 'M', 'M', '3.6: taoBaoSai(maKhach, maMuc, muc, moTa)'),
    ('m', 'M', 'DB', '3.6.1: INSERT BaoSaiThongTinChung'), ('r', 'DB', 'M', 'số dòng'),
    ('x',),
    ('m', 'M', 'M', '3.7: taoThongBao(nguoiXuLy, "Có báo sai mới")'),
    ('m', 'M', 'DB', '3.7.1: INSERT ThongBao'), ('r', 'DB', 'M', 'số dòng'),
    ('r', 'M', 'C', 'KetQua'),
    ('m', 'C', 'V', '3.8: thongBaoDaGui()'),
]

if __name__ == '__main__':
    G = layout(L, E)
    print(to_png(G, sys.argv[1]))
