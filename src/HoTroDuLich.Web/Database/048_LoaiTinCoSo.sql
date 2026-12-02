-- Tin của cơ sở (nhà cung cấp): loại tin (ưu đãi, mới có, sự kiện, hình ảnh thực tế) và hạn ưu đãi. Chạy lại an toàn.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.BaiViet',N'LoaiTin') IS NULL ALTER TABLE dbo.BaiViet ADD LoaiTin varchar(10) NULL;
IF COL_LENGTH(N'dbo.BaiViet',N'UuDaiDen') IS NULL ALTER TABLE dbo.BaiViet ADD UuDaiDen date NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_BaiViet_LoaiTin')
 ALTER TABLE dbo.BaiViet ADD CONSTRAINT CK_BaiViet_LoaiTin CHECK ((LoaiTin IS NULL OR LoaiTin IN ('UuDai','MoiCo','SuKien','HinhAnh')) AND (UuDaiDen IS NULL OR LoaiTin='UuDai'));
GO
