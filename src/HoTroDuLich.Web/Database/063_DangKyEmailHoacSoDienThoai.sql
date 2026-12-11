-- Dang ky bang email HOAC so dien thoai (it nhat mot). Tai khoan dang ky moi phai xac minh lien he truoc khi dung.
-- Email cho phep NULL; chi muc duy nhat chuyen sang loc khi co email. Chay lai an toan.
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TaiKhoan_Email' AND object_id = OBJECT_ID(N'dbo.TaiKhoan') AND has_filter = 0)
 DROP INDEX UX_TaiKhoan_Email ON dbo.TaiKhoan;
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TaiKhoan_Email' AND definition NOT LIKE N'%IS NULL%')
 ALTER TABLE dbo.TaiKhoan DROP CONSTRAINT CK_TaiKhoan_Email;
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.TaiKhoan') AND name = N'Email' AND is_nullable = 0)
 ALTER TABLE dbo.TaiKhoan ALTER COLUMN Email nvarchar(256) NULL;
GO
IF OBJECT_ID(N'dbo.CK_TaiKhoan_Email', N'C') IS NULL
 ALTER TABLE dbo.TaiKhoan WITH CHECK ADD CONSTRAINT CK_TaiKhoan_Email CHECK ([Email] IS NULL OR ([Email] LIKE '%_@_%._%' AND [Email] NOT LIKE '% %'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TaiKhoan_Email' AND object_id = OBJECT_ID(N'dbo.TaiKhoan'))
 CREATE UNIQUE INDEX UX_TaiKhoan_Email ON dbo.TaiKhoan(Email) WHERE Email IS NOT NULL;
GO
IF OBJECT_ID(N'dbo.CK_TaiKhoan_CoLienHe', N'C') IS NULL
 ALTER TABLE dbo.TaiKhoan WITH CHECK ADD CONSTRAINT CK_TaiKhoan_CoLienHe CHECK ([Email] IS NOT NULL OR [SoDienThoai] IS NOT NULL);
GO
-- Tai khoan tao truoc tinh nang nay khong bi chan; tai khoan dang ky moi dat 1 cho toi khi xac minh duoc email hoac so.
IF COL_LENGTH(N'dbo.TaiKhoan', N'PhaiXacMinhLienHe') IS NULL
 ALTER TABLE dbo.TaiKhoan ADD PhaiXacMinhLienHe bit NOT NULL CONSTRAINT DF_TaiKhoan_PhaiXacMinhLienHe DEFAULT 0;
GO
