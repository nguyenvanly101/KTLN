-- Su co dot 3 (phan con giu): nhat ky su co chi ghi them, phien ban lich trinh, tach nhom. Chay lai an toan.
-- Canh bao dien rong, kich ban, hang ra soat, canh bao co so va chuoi bam da go o 058_GoDieuPhoiSuCo.sql.
SET NOCOUNT ON;
-- Chi ghi them: khong sua, khong xoa.
IF OBJECT_ID(N'dbo.TR_NhatKySuCo_ChiGhiThem',N'TR') IS NULL
 EXEC sys.sp_executesql N'CREATE TRIGGER dbo.TR_NhatKySuCo_ChiGhiThem ON dbo.NhatKySuCo AFTER UPDATE, DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.Id = d.Id
  WHERE i.Id IS NULL OR i.MaTinhHuong <> d.MaTinhHuong OR ISNULL(i.MaNguoi,-1) <> ISNULL(d.MaNguoi,-1)
   OR ISNULL(i.VaiTro,) <> ISNULL(d.VaiTro,) OR ISNULL(i.Loai,) <> ISNULL(d.Loai,) OR i.NoiDung <> d.NoiDung OR i.ThoiDiem <> d.ThoiDiem)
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
