-- Tin tìm bạn đồng hành trên bảng tin: thêm ngân sách dự kiến, hình thức đi, số người cần tìm và trạng thái "đã đủ người";
-- bảng BaiVietMuonDiCung ghi người bấm "Muốn đi cùng" để người đăng xem và liên hệ. Chạy lại an toàn.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.BaiViet',N'NganSach') IS NULL ALTER TABLE dbo.BaiViet ADD NganSach decimal(14,0) NULL;
IF COL_LENGTH(N'dbo.BaiViet',N'HinhThucDi') IS NULL ALTER TABLE dbo.BaiViet ADD HinhThucDi varchar(12) NULL;
IF COL_LENGTH(N'dbo.BaiViet',N'SoNguoiCan') IS NULL ALTER TABLE dbo.BaiViet ADD SoNguoiCan tinyint NULL;
IF COL_LENGTH(N'dbo.BaiViet',N'DaDuNguoi') IS NULL ALTER TABLE dbo.BaiViet ADD DaDuNguoi bit NOT NULL CONSTRAINT DF_BaiViet_DaDuNguoi DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_BaiViet_DongHanh')
 ALTER TABLE dbo.BaiViet ADD CONSTRAINT CK_BaiViet_DongHanh CHECK (
  (NganSach IS NULL OR NganSach BETWEEN 0 AND 1000000000)
  AND (HinhThucDi IS NULL OR HinhThucDi IN ('TuTuc','Phuot','NghiDuong','Khac'))
  AND (SoNguoiCan IS NULL OR SoNguoiCan BETWEEN 1 AND 10));
GO
IF OBJECT_ID(N'dbo.BaiVietMuonDiCung',N'U') IS NULL
 CREATE TABLE dbo.BaiVietMuonDiCung(
  PostId bigint NOT NULL CONSTRAINT FK_BaiVietMuonDiCung_BaiViet FOREIGN KEY REFERENCES dbo.BaiViet(Id),
  AccountId bigint NOT NULL CONSTRAINT FK_BaiVietMuonDiCung_TaiKhoan FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_BaiVietMuonDiCung_CreatedAt DEFAULT SYSUTCDATETIME(),
  CONSTRAINT PK_BaiVietMuonDiCung PRIMARY KEY (PostId,AccountId));
GO
