-- Mã lượt gửi cho bài viết: bấm Đăng hai lần hoặc trình duyệt gửi lại khi mạng chậm thì vẫn chỉ có một bài.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.BaiViet',N'MaLuotGui') IS NULL ALTER TABLE dbo.BaiViet ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_BaiViet_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.BaiViet'))
 CREATE UNIQUE INDEX UX_BaiViet_MaLuotGui ON dbo.BaiViet(AuthorId, MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
