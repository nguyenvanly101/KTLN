-- Su co dot 1: bao theo tac dong, diem nghiem trong va han chot theo muc, de xuat co cau truc cua co so, so cam ket. Chay lai an toan.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.TinhHuongPhatSinh',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'DiemNghiemTrong') IS NULL
 EXEC sys.sp_executesql N'ALTER TABLE dbo.TinhHuongPhatSinh ADD
  MaNguoiGap bigint NULL CONSTRAINT FK_TinhHuong_NguoiGap FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  NguyHiem bit NOT NULL CONSTRAINT DF_TinhHuong_NguyHiem DEFAULT 0,
  MatChoO bit NOT NULL CONSTRAINT DF_TinhHuong_MatChoO DEFAULT 0,
  MatDichVu bit NOT NULL CONSTRAINT DF_TinhHuong_MatDichVu DEFAULT 0,
  TreLichPhut int NULL CONSTRAINT CK_TinhHuong_TreLich CHECK (TreLichPhut BETWEEN 0 AND 1440),
  ThietHai decimal(14,0) NULL CONSTRAINT CK_TinhHuong_ThietHai CHECK (ThietHai >= 0),
  SoNguoiAnhHuong int NULL CONSTRAINT CK_TinhHuong_SoNguoi CHECK (SoNguoiAnhHuong BETWEEN 1 AND 100),
  DiemNghiemTrong int NOT NULL CONSTRAINT DF_TinhHuong_Diem DEFAULT 0,
  HanPhuongAn datetime2(0) NULL,
  ThoiDiemCoPhuongAn datetime2(0) NULL,
  HanKetLuan datetime2(0) NULL,
  MucNhacHan tinyint NOT NULL CONSTRAINT DF_TinhHuong_NhacHan DEFAULT 0;';
GO
IF OBJECT_ID(N'dbo.BuocXuLySuCo',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.BuocXuLySuCo',N'DaCanhBao') IS NULL
 EXEC sys.sp_executesql N'ALTER TABLE dbo.BuocXuLySuCo ADD DaCanhBao bit NOT NULL CONSTRAINT DF_BuocXuLy_CanhBao DEFAULT 0;';
GO
IF OBJECT_ID(N'dbo.DeXuatCoSo',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.DeXuatCoSo(
  MaDeXuat bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_DeXuatCoSo PRIMARY KEY,
  MaTinhHuong bigint NOT NULL CONSTRAINT FK_DeXuat_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  MaNguoiGui bigint NOT NULL CONSTRAINT FK_DeXuat_NguoiGui FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  Loai varchar(12) NOT NULL CONSTRAINT CK_DeXuat_Loai CHECK (Loai IN (''KhacPhuc'',''DoiDichVu'',''HoanTien'',''KhongDongY'')),
  NoiDung nvarchar(500) NOT NULL,
  SoTien decimal(14,0) NULL CONSTRAINT CK_DeXuat_SoTien CHECK (SoTien > 0),
  CachHoan nvarchar(100) NULL,
  HanThucHien datetime2(0) NULL,
  TrangThai varchar(8) NOT NULL CONSTRAINT DF_DeXuat_TrangThai DEFAULT ''Cho'' CONSTRAINT CK_DeXuat_TrangThai CHECK (TrangThai IN (''Cho'',''ChapNhan'',''TuChoi'',''HetHan'')),
  ThoiDiemGui datetime2(0) NOT NULL,
  ThoiDiemTraLoi datetime2(0) NULL,
  LyDoTuChoi nvarchar(500) NULL);
 CREATE INDEX IX_DeXuatCoSo_TinhHuong ON dbo.DeXuatCoSo(MaTinhHuong,MaDeXuat);';
GO
IF OBJECT_ID(N'dbo.CamKetSuCo',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.CamKetSuCo(
  MaCamKet bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_CamKetSuCo PRIMARY KEY,
  MaTinhHuong bigint NOT NULL CONSTRAINT FK_CamKet_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  MaDeXuat bigint NULL CONSTRAINT FK_CamKet_DeXuat FOREIGN KEY REFERENCES dbo.DeXuatCoSo(MaDeXuat),
  Nguon varchar(8) NOT NULL CONSTRAINT CK_CamKet_Nguon CHECK (Nguon IN (''DeXuat'',''PhanXu'')),
  NoiDung nvarchar(600) NOT NULL,
  SoTien decimal(14,0) NULL,
  MaBenThucHien bigint NOT NULL CONSTRAINT FK_CamKet_BenThucHien FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  Han datetime2(0) NOT NULL,
  TrangThai varchar(8) NOT NULL CONSTRAINT DF_CamKet_TrangThai DEFAULT ''Cho'' CONSTRAINT CK_CamKet_TrangThai CHECK (TrangThai IN (''Cho'',''CoSoBao'',''DaNhan'',''ChuaNhan'',''Huy'')),
  ThoiDiemCoSoBao datetime2(0) NULL,
  ThoiDiemKhachTraLoi datetime2(0) NULL,
  GhiChu nvarchar(500) NULL,
  DaHoi bit NOT NULL CONSTRAINT DF_CamKet_DaHoi DEFAULT 0,
  ThoiDiemTao datetime2(0) NOT NULL);
 CREATE INDEX IX_CamKetSuCo_TinhHuong ON dbo.CamKetSuCo(MaTinhHuong);
 CREATE INDEX IX_CamKetSuCo_Han ON dbo.CamKetSuCo(Han) WHERE TrangThai IN (''Cho'',''CoSoBao'');';
GO
