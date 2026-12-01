-- Gỡ chức năng Lịch trình mẫu: xóa hai bảng LichTrinhMauMuc (các mục) và LichTrinhMau (lịch mẫu) cùng toàn bộ dữ liệu.
-- Bảng mục tham chiếu bảng lịch mẫu nên xóa trước. Chạy lại an toàn.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.LichTrinhMauMuc',N'U') IS NOT NULL DROP TABLE dbo.LichTrinhMauMuc;
IF OBJECT_ID(N'dbo.LichTrinhMau',N'U') IS NOT NULL DROP TABLE dbo.LichTrinhMau;
GO
