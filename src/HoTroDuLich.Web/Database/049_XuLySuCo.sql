-- Xu ly su co trong chuyen di den khi xong: muc do, giai doan, nguoi phu trach, han phan hoi, chuyen cap quan tri vien,
-- dich vu lien quan (nha cung cap tham gia), cac buoc xu ly co nguoi lam va han chot, nhat ky dong thoi gian,
-- quyet dinh cho tung hoat dong bi anh huong, nguoi lien he khan cap. Chay lai an toan.
SET NOCOUNT ON;
IF COL_LENGTH('dbo.TinhHuongPhatSinh','MucDo') IS NULL
 ALTER TABLE dbo.TinhHuongPhatSinh ADD
  MucDo varchar(8) NOT NULL CONSTRAINT DF_TinhHuong_MucDo DEFAULT 'Gap',
  GiaiDoan varchar(12) NOT NULL CONSTRAINT DF_TinhHuong_GiaiDoan DEFAULT 'KhacPhuc',
  ThoiDiemXayRa datetime2(0) NULL,
  ViDo decimal(9,6) NULL,
  KinhDo decimal(9,6) NULL,
  MaNguoiBao bigint NULL CONSTRAINT FK_TinhHuong_NguoiBao FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  MaYeuCau bigint NULL CONSTRAINT FK_TinhHuong_YeuCau FOREIGN KEY REFERENCES dbo.YeuCauDatDichVu(MaYeuCau),
  MaNguoiPhuTrach bigint NULL CONSTRAINT FK_TinhHuong_PhuTrach FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  DaChuyenCap bit NOT NULL CONSTRAINT DF_TinhHuong_DaChuyenCap DEFAULT 0,
  LyDoChuyenCap nvarchar(300) NULL,
  ThoiDiemChuyenCap datetime2(0) NULL,
  MaQuanTriXuLy bigint NULL CONSTRAINT FK_TinhHuong_QuanTri FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  PhanXu nvarchar(1000) NULL,
  BangChungJson nvarchar(2000) NULL,
  ThoiDiemChoXacNhan datetime2(0) NULL,
  ThoiDiemDong datetime2(0) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_TinhHuong_MucDo')
 ALTER TABLE dbo.TinhHuongPhatSinh ADD CONSTRAINT CK_TinhHuong_MucDo CHECK (MucDo IN ('KhanCap','Gap','Thuong'));
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_TinhHuong_GiaiDoan')
 ALTER TABLE dbo.TinhHuongPhatSinh ADD CONSTRAINT CK_TinhHuong_GiaiDoan CHECK (GiaiDoan IN ('UngPho','KhacPhuc','ChoXacNhan','DaXong','Dung'));
GO
-- Su co cu: giai doan theo trang thai xu ly da co.
UPDATE dbo.TinhHuongPhatSinh SET GiaiDoan=CASE TrangThaiXuLy WHEN 'DaGiaiQuyet' THEN 'DaXong' WHEN 'DungXuLy' THEN 'Dung' ELSE 'KhacPhuc' END
 WHERE GiaiDoan='KhacPhuc' AND TrangThaiXuLy IN ('DaGiaiQuyet','DungXuLy');
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_TinhHuong_HangDoi' AND object_id=OBJECT_ID(N'dbo.TinhHuongPhatSinh'))
 CREATE INDEX IX_TinhHuong_HangDoi ON dbo.TinhHuongPhatSinh(GiaiDoan,DaChuyenCap,MucDo) INCLUDE(MaKeHoach,ThoiDiemGhiNhan);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_TinhHuong_YeuCau' AND object_id=OBJECT_ID(N'dbo.TinhHuongPhatSinh'))
 CREATE INDEX IX_TinhHuong_YeuCau ON dbo.TinhHuongPhatSinh(MaYeuCau) WHERE MaYeuCau IS NOT NULL;
GO
IF COL_LENGTH('dbo.TinhHuongHoatDong','QuyetDinh') IS NULL
 ALTER TABLE dbo.TinhHuongHoatDong ADD QuyetDinh varchar(4) NULL, NgayMoi date NULL, GhiChu nvarchar(300) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_TinhHuongHoatDong_QuyetDinh')
 ALTER TABLE dbo.TinhHuongHoatDong ADD CONSTRAINT CK_TinhHuongHoatDong_QuyetDinh CHECK (QuyetDinh IS NULL OR QuyetDinh IN ('Giu','Doi','Thay','Huy'));
GO
IF OBJECT_ID(N'dbo.BuocXuLySuCo',N'U') IS NULL
 CREATE TABLE dbo.BuocXuLySuCo(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_BuocXuLySuCo PRIMARY KEY,
  MaTinhHuong bigint NOT NULL CONSTRAINT FK_BuocXuLySuCo_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  ThuTu int NOT NULL,
  NoiDung nvarchar(300) NOT NULL,
  HuongDan nvarchar(600) NULL,
  BatBuoc bit NOT NULL CONSTRAINT DF_BuocXuLySuCo_BatBuoc DEFAULT 0,
  VaiTro varchar(10) NOT NULL,
  HanhDong varchar(20) NULL,
  HanChot datetime2(0) NULL,
  TrangThai varchar(8) NOT NULL CONSTRAINT DF_BuocXuLySuCo_TrangThai DEFAULT 'Cho',
  KetQua nvarchar(500) NULL,
  MaNguoiLam bigint NULL CONSTRAINT FK_BuocXuLySuCo_NguoiLam FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ThoiDiemXong datetime2(0) NULL,
  DaNhac bit NOT NULL CONSTRAINT DF_BuocXuLySuCo_DaNhac DEFAULT 0,
  CONSTRAINT CK_BuocXuLySuCo_VaiTro CHECK (VaiTro IN ('NguoiGap','DiCung','NhaCungCap','QuanTri')),
  CONSTRAINT CK_BuocXuLySuCo_TrangThai CHECK (TrangThai IN ('Cho','Xong','KhongCan')),
  CONSTRAINT CK_BuocXuLySuCo_Xong CHECK (TrangThai='Cho' OR ThoiDiemXong IS NOT NULL));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_BuocXuLySuCo_TinhHuong' AND object_id=OBJECT_ID(N'dbo.BuocXuLySuCo'))
 CREATE INDEX IX_BuocXuLySuCo_TinhHuong ON dbo.BuocXuLySuCo(MaTinhHuong,ThuTu);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_BuocXuLySuCo_HanChot' AND object_id=OBJECT_ID(N'dbo.BuocXuLySuCo'))
 CREATE INDEX IX_BuocXuLySuCo_HanChot ON dbo.BuocXuLySuCo(TrangThai,HanChot) WHERE TrangThai='Cho' AND HanChot IS NOT NULL;
GO
IF OBJECT_ID(N'dbo.NhatKySuCo',N'U') IS NULL
 CREATE TABLE dbo.NhatKySuCo(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_NhatKySuCo PRIMARY KEY,
  MaTinhHuong bigint NOT NULL CONSTRAINT FK_NhatKySuCo_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  MaNguoi bigint NULL CONSTRAINT FK_NhatKySuCo_Nguoi FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  VaiTro varchar(10) NOT NULL,
  Loai varchar(16) NOT NULL,
  NoiDung nvarchar(1000) NOT NULL,
  ThoiDiem datetime2(0) NOT NULL CONSTRAINT DF_NhatKySuCo_ThoiDiem DEFAULT SYSUTCDATETIME());
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_NhatKySuCo_TinhHuong' AND object_id=OBJECT_ID(N'dbo.NhatKySuCo'))
 CREATE INDEX IX_NhatKySuCo_TinhHuong ON dbo.NhatKySuCo(MaTinhHuong,Id);
GO
IF OBJECT_ID(N'dbo.LienHeKhanCap',N'U') IS NULL
 CREATE TABLE dbo.LienHeKhanCap(
  MaTaiKhoan bigint NOT NULL CONSTRAINT PK_LienHeKhanCap PRIMARY KEY CONSTRAINT FK_LienHeKhanCap_TaiKhoan FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  HoTen nvarchar(100) NOT NULL,
  QuanHe nvarchar(50) NULL,
  SoDienThoai varchar(15) NOT NULL,
  ThoiDiemCapNhat datetime2(0) NOT NULL CONSTRAINT DF_LienHeKhanCap_CapNhat DEFAULT SYSUTCDATETIME());
GO
