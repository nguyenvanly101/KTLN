-- Su co dot 3: canh bao dien rong, kich ban do quan tri vien cau hinh (co phien ban), hang ra soat, canh bao co so nhieu su co,
-- nhat ky chi ghi them co chuoi bam (bien ban xac minh duoc), phien ban lich trinh, tach nhom. Chay lai an toan.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.CanhBaoKhuVuc',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.CanhBaoKhuVuc(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_CanhBaoKhuVuc PRIMARY KEY,
  TieuDe nvarchar(150) NOT NULL,
  Loai varchar(24) NOT NULL CONSTRAINT CK_CanhBao_Loai CHECK (Loai IN (''ThoiTiet'',''DiemDenKhongPhucVu'')),
  NguyHiem bit NOT NULL CONSTRAINT DF_CanhBao_NguyHiem DEFAULT 0,
  KhuVuc nvarchar(100) NOT NULL,
  ViDo decimal(9,6) NULL, KinhDo decimal(9,6) NULL, BanKinhKm int NULL,
  TuNgay date NOT NULL, DenNgay date NOT NULL,
  NoiDung nvarchar(1000) NOT NULL,
  MaNguoiTao bigint NOT NULL CONSTRAINT FK_CanhBao_NguoiTao FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ThoiDiemTao datetime2(0) NOT NULL,
  TrangThai varchar(10) NOT NULL CONSTRAINT DF_CanhBao_TrangThai DEFAULT ''DangChay'' CONSTRAINT CK_CanhBao_TrangThai CHECK (TrangThai IN (''DangChay'',''DaKetThuc'')),
  ThoiDiemKetThuc datetime2(0) NULL,
  CONSTRAINT CK_CanhBao_Ngay CHECK (DenNgay >= TuNgay));
 CREATE INDEX IX_CanhBaoKhuVuc_TrangThai ON dbo.CanhBaoKhuVuc(TrangThai,DenNgay);';
GO
IF OBJECT_ID(N'dbo.KichBanSuCo',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.KichBanSuCo(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_KichBanSuCo PRIMARY KEY,
  Khoa varchar(40) NOT NULL,
  PhienBan int NOT NULL,
  TenHienThi nvarchar(100) NOT NULL,
  MucDo varchar(8) NOT NULL CONSTRAINT CK_KichBan_MucDo CHECK (MucDo IN (''Thuong'',''Gap'',''KhanCap'')),
  LoaiDichVu nvarchar(40) NULL,
  ChiKhiCoDon bit NOT NULL CONSTRAINT DF_KichBan_ChiKhiCoDon DEFAULT 0,
  BuocJson nvarchar(max) NOT NULL,
  MauThongBao nvarchar(300) NULL,
  PhuongAnMacDinh varchar(8) NULL CONSTRAINT CK_KichBan_PhuongAn CHECK (PhuongAnMacDinh IS NULL OR PhuongAnMacDinh IN (''giu'',''bo'',''doi'',''sap'',''thay'')),
  GhiChu nvarchar(300) NULL,
  MaTinhHuongNguon bigint NULL,
  DangDung bit NOT NULL CONSTRAINT DF_KichBan_DangDung DEFAULT 1,
  MaNguoiTao bigint NOT NULL CONSTRAINT FK_KichBan_NguoiTao FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ThoiDiemTao datetime2(0) NOT NULL,
  CONSTRAINT UQ_KichBanSuCo_Khoa UNIQUE (Khoa,PhienBan));';
GO
IF OBJECT_ID(N'dbo.TinhHuongPhatSinh',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'MaCanhBao') IS NULL
 EXEC sys.sp_executesql N'ALTER TABLE dbo.TinhHuongPhatSinh ADD
  MaCanhBao bigint NULL CONSTRAINT FK_TinhHuong_CanhBao FOREIGN KEY REFERENCES dbo.CanhBaoKhuVuc(Id),
  MaKichBan bigint NULL CONSTRAINT FK_TinhHuong_KichBan FOREIGN KEY REFERENCES dbo.KichBanSuCo(Id),
  NhanRaSoat nvarchar(60) NULL,
  ThoiDiemRaSoat datetime2(0) NULL,
  MaNguoiRaSoat bigint NULL CONSTRAINT FK_TinhHuong_NguoiRaSoat FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  MaXacMinh char(12) NULL;';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TinhHuong_MaXacMinh')
 EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UX_TinhHuong_MaXacMinh ON dbo.TinhHuongPhatSinh(MaXacMinh) WHERE MaXacMinh IS NOT NULL;
 CREATE INDEX IX_TinhHuong_CanhBao ON dbo.TinhHuongPhatSinh(MaCanhBao) WHERE MaCanhBao IS NOT NULL;';
GO
-- Nguon tao them "CanhBao" (canh bao dien rong cua quan tri vien).
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TinhHuong_NguonTao' AND definition NOT LIKE N'%CanhBao%')
BEGIN
 ALTER TABLE dbo.TinhHuongPhatSinh DROP CONSTRAINT CK_TinhHuong_NguonTao;
 ALTER TABLE dbo.TinhHuongPhatSinh ADD CONSTRAINT CK_TinhHuong_NguonTao CHECK (NguonTao IN ('Khach','HeThong','HenGio','CanhBao'));
END
GO
IF OBJECT_ID(N'dbo.CanhBaoCoSoSuCo',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.CanhBaoCoSoSuCo(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_CanhBaoCoSoSuCo PRIMARY KEY,
  MaNhaCungCap bigint NOT NULL CONSTRAINT FK_CanhBaoCoSo_NCC FOREIGN KEY REFERENCES dbo.NhaCungCapDichVu(MaNhaCungCap),
  SoSuCo int NOT NULL,
  ThoiDiem datetime2(0) NOT NULL,
  XuLy varchar(8) NULL CONSTRAINT CK_CanhBaoCoSo_XuLy CHECK (XuLy IS NULL OR XuLy IN (''TamNgung'',''BoQua'')),
  MaNguoiXuLy bigint NULL CONSTRAINT FK_CanhBaoCoSo_NguoiXuLy FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ThoiDiemXuLy datetime2(0) NULL);
 CREATE INDEX IX_CanhBaoCoSoSuCo_NCC ON dbo.CanhBaoCoSoSuCo(MaNhaCungCap,ThoiDiem);';
GO
-- Nhat ky su co: chuoi bam SHA-256 (MaBam) theo thu tu niem phong (ThuTuBam).
IF COL_LENGTH(N'dbo.NhatKySuCo',N'MaBam') IS NULL
 EXEC sys.sp_executesql N'ALTER TABLE dbo.NhatKySuCo ADD MaBam char(64) NULL, ThuTuBam int NULL;';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NhatKySuCo_ChuaBam')
 EXEC sys.sp_executesql N'CREATE INDEX IX_NhatKySuCo_ChuaBam ON dbo.NhatKySuCo(MaTinhHuong,Id) WHERE MaBam IS NULL;';
GO
-- Chi ghi them: khong sua, khong xoa; chi duoc niem phong mot lan (MaBam, ThuTuBam tu NULL sang co gia tri).
IF OBJECT_ID(N'dbo.TR_NhatKySuCo_ChiGhiThem',N'TR') IS NULL
 EXEC sys.sp_executesql N'CREATE TRIGGER dbo.TR_NhatKySuCo_ChiGhiThem ON dbo.NhatKySuCo AFTER UPDATE, DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.Id = d.Id
  WHERE i.Id IS NULL OR d.MaBam IS NOT NULL OR d.ThuTuBam IS NOT NULL OR i.MaTinhHuong <> d.MaTinhHuong OR ISNULL(i.MaNguoi,-1) <> ISNULL(d.MaNguoi,-1)
   OR ISNULL(i.VaiTro,'''') <> ISNULL(d.VaiTro,'''') OR ISNULL(i.Loai,'''') <> ISNULL(d.Loai,'''') OR i.NoiDung <> d.NoiDung OR i.ThoiDiem <> d.ThoiDiem)
  THROW 51056, N''Nhật ký sự cố chỉ được ghi thêm, không sửa hoặc xóa.'', 1;
END';
GO
IF OBJECT_ID(N'dbo.PhienBanLichTrinh',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.PhienBanLichTrinh(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_PhienBanLichTrinh PRIMARY KEY,
  MaKeHoach bigint NOT NULL CONSTRAINT FK_PhienBan_KeHoach FOREIGN KEY REFERENCES dbo.KeHoachChuyenDi(MaKeHoach),
  SoPhienBan int NOT NULL,
  MaTinhHuong bigint NULL CONSTRAINT FK_PhienBan_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  LyDo nvarchar(300) NOT NULL,
  DuLieuJson nvarchar(max) NOT NULL,
  MaNguoiTao bigint NULL CONSTRAINT FK_PhienBan_NguoiTao FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ThoiDiemTao datetime2(0) NOT NULL,
  CONSTRAINT UQ_PhienBanLichTrinh UNIQUE (MaKeHoach,SoPhienBan));';
GO
IF OBJECT_ID(N'dbo.NhanhChuyenDi',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.NhanhChuyenDi(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_NhanhChuyenDi PRIMARY KEY,
  MaKeHoach bigint NOT NULL CONSTRAINT FK_Nhanh_KeHoach FOREIGN KEY REFERENCES dbo.KeHoachChuyenDi(MaKeHoach),
  MaTinhHuong bigint NULL CONSTRAINT FK_Nhanh_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  Ten nvarchar(60) NOT NULL,
  TuNgay date NOT NULL,
  MaNguoiTao bigint NOT NULL CONSTRAINT FK_Nhanh_NguoiTao FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ThoiDiemTao datetime2(0) NOT NULL,
  DaGop bit NOT NULL CONSTRAINT DF_Nhanh_DaGop DEFAULT 0,
  ThoiDiemGop datetime2(0) NULL);
 CREATE INDEX IX_NhanhChuyenDi_KeHoach ON dbo.NhanhChuyenDi(MaKeHoach,DaGop);';
GO
IF OBJECT_ID(N'dbo.ThanhVienNhanh',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.ThanhVienNhanh(
  MaNhanh bigint NOT NULL CONSTRAINT FK_ThanhVienNhanh_Nhanh FOREIGN KEY REFERENCES dbo.NhanhChuyenDi(Id),
  MaTaiKhoan bigint NOT NULL CONSTRAINT FK_ThanhVienNhanh_TaiKhoan FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  CONSTRAINT PK_ThanhVienNhanh PRIMARY KEY (MaNhanh,MaTaiKhoan));';
GO
IF OBJECT_ID(N'dbo.HoatDongNhanh',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.HoatDongNhanh(
  MaHoatDong bigint NOT NULL CONSTRAINT PK_HoatDongNhanh PRIMARY KEY CONSTRAINT FK_HoatDongNhanh_HoatDong FOREIGN KEY REFERENCES dbo.HoatDongLichTrinh(MaHoatDong) ON DELETE CASCADE,
  MaNhanh bigint NOT NULL CONSTRAINT FK_HoatDongNhanh_Nhanh FOREIGN KEY REFERENCES dbo.NhanhChuyenDi(Id));';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NhatKySuCo_ThuTuBam')
 EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UX_NhatKySuCo_ThuTuBam ON dbo.NhatKySuCo(MaTinhHuong,ThuTuBam) WHERE ThuTuBam IS NOT NULL;';
GO
