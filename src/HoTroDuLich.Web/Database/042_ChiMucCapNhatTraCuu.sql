-- Trang quản lý tra cứu (/Discovery/Manage) lấy 200 mục mới cập nhật nhất (ORDER BY UpdatedAt DESC).
-- Không có chỉ mục thì SQL Server phải sắp xếp cả bảng và xin ~27 MB bộ nhớ; LocalDB ít bộ nhớ nên truy vấn
-- đứng chờ (RESOURCE_SEMAPHORE) tới quá giờ. Chỉ mục giảm dần theo UpdatedAt cho đọc thẳng 200 dòng đầu. Chạy lại an toàn.
SET NOCOUNT ON;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_DS_UpdatedAt' AND object_id=OBJECT_ID(N'dbo.DiscoveryEntry'))
 CREATE INDEX IX_DS_UpdatedAt ON dbo.DiscoveryEntry(UpdatedAt DESC);
GO
