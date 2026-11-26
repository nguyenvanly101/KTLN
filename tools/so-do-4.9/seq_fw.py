"""Lệnh framework (Entity Framework Core) trong sequence diagram."""
import json, re

INSTANCE = json.load(open('instance.json', encoding='utf-8'))
INSTANCE.update({'CuocTroChuyen.kiemTraThanhVien': True, 'DanhGiaDichVu.kiemTraChuCoSo': False,
                 'DeNghiDieuChinhDichVu.layDeNghi': False, 'ThanhVienChuyenDi.kiemTraThuocChuyenDi': False,
                 'TuyenDuong.layTheoKhach': False})
SPECS = json.load(open('specs_new.json', encoding='utf-8'))
ID = {'KeHoachChuyenDi': 'maKeHoach', 'CoSoDichVu': 'maCoSo', 'DichVuDuLich': 'maDichVu', 'YeuCauDatDichVu': 'maYeuCau',
      'CuocTroChuyen': 'maCuoc', 'NhuCauDongHanh': 'ma', 'DeNghiKetNoiDongHanh': 'ma', 'TinNhan': 'ma',
      'NhaCungCapDichVu': 'maNCC', 'LuaChonDaLuu': 'maLuaChon', 'HoatDongLichTrinh': 'maHoatDong',
      'ThanhVienChuyenDi': 'maKeHoach, maKhach', 'KetBan': 'maLoiMoi', 'BaoSaiCoSo': 'maBaoSai',
      'BaoSaiThongTinChung': 'maBaoSai', 'BanCapNhat': 'maBan', 'HoSoXacMinhNhaCungCap': 'maHoSo',
      'GiaiTrinhNhaCungCap': 'maGiaiTrinh', 'DanhGiaDichVu': 'maDanhGia', 'TinhHuongPhatSinh': 'maTinhHuong',
      'KhachDuLich': 'maKhach', 'TaiKhoan': 'maTaiKhoan', 'BaoCaoViPham': 'maBaoCao',
      'DeNghiDieuChinhDichVu': 'maDeNghi', 'HoSoNguoiDung': 'maHoSo'}


def ef_call(it, full, is_inst):
    """lệnh Entity Framework Core mà phương thức của lớp thực thể dùng để đọc, ghi (None: không truy cập CSDL)"""
    fn = it.text.split('(')[0]
    sig = SPECS.get(full, {}).get('Tên, chữ ký', '')
    m = re.search(r'\)\s*:\s*(.+)$', sig)
    rt = m.group(1) if m else ''
    low = it.cls[:1].lower() + it.cls[1:]
    if it.mode == 'lockread':
        return 'FromSql(SELECT … WITH (UPDLOCK)).FirstAsync()'
    if it.mode == 'cwrite':
        return 'ExecuteUpdateAsync(…)'
    if it.mode == 'write':
        if re.match(r'(tao|luu|ghiKetQua|ghiKhoiHanh|ghiKetThuc)', fn):
            return f'Add({low})'
        if fn.startswith('xoa'):
            return f'Remove({low})'
        if fn in ('ngungTiepNhan', 'moLaiTiepNhan', 'huyTheoTaiKhoan', 'boHienHanh', 'danhDauDaXem', 'boKhoiNhomChuyenDi'):
            return 'ExecuteUpdateAsync(…)'
        return f'Update({low})'
    if fn.startswith('dem'):
        return 'CountAsync(…)'
    if it.mode == 'read' or not is_inst:
        if '[0..*]' in rt or '[1..*]' in rt:
            return 'Where(…).ToListAsync()'
        if rt == 'Boolean':
            return 'AnyAsync(…)'
        if rt == 'Integer':
            return 'CountAsync(…)'
        return 'FirstOrDefaultAsync(…)'
    return None
