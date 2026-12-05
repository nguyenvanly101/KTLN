-- Su co dot 2: hen gio an toan, diem danh an toan, viec trong nhom, ho so y te va bao hiem, tin hieu he thong tu tao su co. Chay lai an toan.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.TinhHuongPhatSinh',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'NguonTao') IS NULL
 EXEC sys.sp_executesql N'ALTER TABLE dbo.TinhHuongPhatSinh ADD NguonTao varchar(8) NOT NULL CONSTRAINT DF_TinhHuong_NguonTao DEFAULT ''Khach''
  CONSTRAINT CK_TinhHuong_NguonTao CHECK (NguonTao IN (''Khach'',''HeThong'',''HenGio''));';
GO
IF OBJECT_ID(N'dbo.HenGioAnToan',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.HenGioAnToan(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_HenGioAnToan PRIMARY KEY,
  MaKeHoach bigint NOT NULL CONSTRAINT FK_HenGio_KeHoach FOREIGN KEY REFERENCES dbo.KeHoachChuyenDi(MaKeHoach),
  MaTaiKhoan bigint NOT NULL CONSTRAINT FK_HenGio_TaiKhoan FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  MaHoatDong bigint NULL,
  NoiDung nvarchar(200) NOT NULL,
  BatDau datetime2(0) NOT NULL,
  HenVe datetime2(0) NOT NULL,
  ViDo decimal(9,6) NULL, KinhDo decimal(9,6) NULL,
  TrangThai varchar(8) NOT NULL CONSTRAINT DF_HenGio_TrangThai DEFAULT ''DangDi'' CONSTRAINT CK_HenGio_TrangThai CHECK (TrangThai IN (''DangDi'',''DaVe'',''SuCo'',''Huy'')),
  DaHoi bit NOT NULL CONSTRAINT DF_HenGio_DaHoi DEFAULT 0,
  ThoiDiemVe datetime2(0) NULL,
  MaTinhHuong bigint NULL CONSTRAINT FK_HenGio_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong));
 CREATE INDEX IX_HenGioAnToan_DangDi ON dbo.HenGioAnToan(HenVe) WHERE TrangThai=''DangDi'';
 CREATE INDEX IX_HenGioAnToan_Nguoi ON dbo.HenGioAnToan(MaTaiKhoan,Id);';
GO
IF OBJECT_ID(N'dbo.DiemDanhAnToan',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.DiemDanhAnToan(
  MaTinhHuong bigint NOT NULL CONSTRAINT FK_DiemDanh_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  MaTaiKhoan bigint NOT NULL CONSTRAINT FK_DiemDanh_TaiKhoan FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  TrangThai varchar(8) NOT NULL CONSTRAINT DF_DiemDanh_TrangThai DEFAULT ''Cho'' CONSTRAINT CK_DiemDanh_TrangThai CHECK (TrangThai IN (''Cho'',''AnToan'',''CanGiup'')),
  GhiChu nvarchar(300) NULL,
  ThoiDiemTao datetime2(0) NOT NULL,
  ThoiDiemTraLoi datetime2(0) NULL,
  DaNhac bit NOT NULL CONSTRAINT DF_DiemDanh_DaNhac DEFAULT 0,
  CONSTRAINT PK_DiemDanhAnToan PRIMARY KEY (MaTinhHuong,MaTaiKhoan));';
GO
IF OBJECT_ID(N'dbo.ViecNhomSuCo',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.ViecNhomSuCo(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ViecNhomSuCo PRIMARY KEY,
  MaTinhHuong bigint NOT NULL CONSTRAINT FK_ViecNhom_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  NoiDung nvarchar(200) NOT NULL,
  MaNguoiLam bigint NOT NULL CONSTRAINT FK_ViecNhom_NguoiLam FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  MaNguoiGiao bigint NOT NULL CONSTRAINT FK_ViecNhom_NguoiGiao FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  TrangThai varchar(6) NOT NULL CONSTRAINT DF_ViecNhom_TrangThai DEFAULT ''Cho'' CONSTRAINT CK_ViecNhom_TrangThai CHECK (TrangThai IN (''Cho'',''Xong'',''Huy'')),
  Han datetime2(0) NULL,
  KetQua nvarchar(300) NULL,
  ThoiDiemTao datetime2(0) NOT NULL,
  ThoiDiemXong datetime2(0) NULL);
 CREATE INDEX IX_ViecNhomSuCo_TinhHuong ON dbo.ViecNhomSuCo(MaTinhHuong,Id);';
GO
IF OBJECT_ID(N'dbo.HoSoYTe',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.HoSoYTe(
  MaTaiKhoan bigint NOT NULL CONSTRAINT PK_HoSoYTe PRIMARY KEY CONSTRAINT FK_HoSoYTe_TaiKhoan FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  NhomMau varchar(4) NULL,
  DiUng nvarchar(300) NULL,
  BenhNen nvarchar(300) NULL,
  ThuocDangDung nvarchar(300) NULL,
  BaoHiemHang nvarchar(100) NULL,
  BaoHiemSoHopDong varchar(50) NULL,
  BaoHiemHotline varchar(15) NULL,
  ThoiDiemCapNhat datetime2(0) NOT NULL);';
GO
IF OBJECT_ID(N'dbo.TinHieuSuCo',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.TinHieuSuCo(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_TinHieuSuCo PRIMARY KEY,
  Loai varchar(12) NOT NULL CONSTRAINT CK_TinHieu_Loai CHECK (Loai IN (''NhanPhong'',''TreLich'')),
  MaKeHoach bigint NOT NULL CONSTRAINT FK_TinHieu_KeHoach FOREIGN KEY REFERENCES dbo.KeHoachChuyenDi(MaKeHoach),
  MaTaiKhoan bigint NOT NULL CONSTRAINT FK_TinHieu_TaiKhoan FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  MaYeuCau bigint NULL,
  MaHoatDong bigint NULL,
  Ngay date NOT NULL,
  NoiDung nvarchar(300) NOT NULL,
  ThoiDiemHoi datetime2(0) NOT NULL,
  TraLoi varchar(6) NULL CONSTRAINT CK_TinHieu_TraLoi CHECK (TraLoi IN (''On'',''SuCo'')),
  ThoiDiemTraLoi datetime2(0) NULL,
  MaTinhHuong bigint NULL CONSTRAINT FK_TinHieu_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong));
 CREATE UNIQUE INDEX UX_TinHieuSuCo_Khoa ON dbo.TinHieuSuCo(Loai,MaKeHoach,Ngay,MaYeuCau) WHERE MaYeuCau IS NOT NULL;
 CREATE UNIQUE INDEX UX_TinHieuSuCo_TreLich ON dbo.TinHieuSuCo(Loai,MaKeHoach,Ngay) WHERE Loai=''TreLich'';';
GO
