-- Xac minh tai khoan bang email hoac so dien thoai: ma 6 so gui qua email/SMS, chi luu ban bam cua ma.
-- Thoi diem xac minh ghi tren TaiKhoan; doi so dien thoai thi xoa thoi diem xac minh so. Chay lai an toan.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.TaiKhoan',N'EmailXacMinhLuc') IS NULL
 ALTER TABLE dbo.TaiKhoan ADD EmailXacMinhLuc datetime2(0) NULL;
GO
IF COL_LENGTH(N'dbo.TaiKhoan',N'SoDienThoaiXacMinhLuc') IS NULL
 ALTER TABLE dbo.TaiKhoan ADD SoDienThoaiXacMinhLuc datetime2(0) NULL;
GO
IF OBJECT_ID(N'dbo.MaXacMinh',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.MaXacMinh(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_MaXacMinh PRIMARY KEY,
  MaTaiKhoan bigint NOT NULL CONSTRAINT FK_MaXacMinh_TaiKhoan REFERENCES dbo.TaiKhoan(MaTaiKhoan) ON DELETE CASCADE,
  Kenh varchar(5) NOT NULL CONSTRAINT CK_MaXacMinh_Kenh CHECK (Kenh IN ('Email','Sms')),
  DiaChi nvarchar(256) NOT NULL,
  MaBam varchar(64) NOT NULL,
  HetHan datetime2(0) NOT NULL,
  SoLanSai tinyint NOT NULL CONSTRAINT DF_MaXacMinh_SoLanSai DEFAULT 0,
  DaDung bit NOT NULL CONSTRAINT DF_MaXacMinh_DaDung DEFAULT 0,
  TaoLuc datetime2(0) NOT NULL CONSTRAINT DF_MaXacMinh_TaoLuc DEFAULT SYSUTCDATETIME(),
  CONSTRAINT CK_MaXacMinh_SoLanSai CHECK (SoLanSai BETWEEN 0 AND 10)
 );
 CREATE INDEX IX_MaXacMinh_TaiKhoan ON dbo.MaXacMinh(MaTaiKhoan,Kenh,TaoLuc DESC);
END
GO
