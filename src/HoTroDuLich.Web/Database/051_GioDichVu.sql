-- Gio dung dich vu theo thuc te: de nghi doi co the doi gio (vd. doi ban 18:00 sang 19:30) ngoai ngay va so nguoi.
-- Gio cua yeu cau dat (YeuCauDatDichVu.ThoiGianDenDi) tu nay luu dang HH:mm de lich chuyen di doc duoc. Chay lai an toan.
SET NOCOUNT ON;
IF COL_LENGTH('dbo.DeNghiDieuChinhDichVu','GioMoi') IS NULL
 ALTER TABLE dbo.DeNghiDieuChinhDichVu ADD GioMoi varchar(5) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_DeNghiDieuChinhDichVu_GioMoi')
 ALTER TABLE dbo.DeNghiDieuChinhDichVu ADD CONSTRAINT CK_DeNghiDieuChinhDichVu_GioMoi CHECK (GioMoi IS NULL OR GioMoi LIKE '[0-2][0-9]:[0-5][0-9]');
GO
-- De nghi chi doi gio cung la de nghi thay doi hop le.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_DeNghiDieuChinhDichVu_DieuKienMoi' AND definition NOT LIKE '%GioMoi%')
 ALTER TABLE dbo.DeNghiDieuChinhDichVu DROP CONSTRAINT CK_DeNghiDieuChinhDichVu_DieuKienMoi;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_DeNghiDieuChinhDichVu_DieuKienMoi')
 ALTER TABLE dbo.DeNghiDieuChinhDichVu WITH CHECK ADD CONSTRAINT CK_DeNghiDieuChinhDichVu_DieuKienMoi CHECK (LoaiDeNghi <> 'ThayDoi' OR NgayBatDauMoi IS NOT NULL OR NgayKetThucMoi IS NOT NULL OR SoNguoiMoi IS NOT NULL OR SoLuongMoi IS NOT NULL OR GioMoi IS NOT NULL OR (DieuKienMoi IS NOT NULL AND LEN(LTRIM(DieuKienMoi)) > 0));
GO
-- De nghi huy khong mang gio moi.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_DeNghiDieuChinhDichVu_Huy' AND definition NOT LIKE '%GioMoi%')
 ALTER TABLE dbo.DeNghiDieuChinhDichVu DROP CONSTRAINT CK_DeNghiDieuChinhDichVu_Huy;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_DeNghiDieuChinhDichVu_Huy')
 ALTER TABLE dbo.DeNghiDieuChinhDichVu WITH CHECK ADD CONSTRAINT CK_DeNghiDieuChinhDichVu_Huy CHECK (LoaiDeNghi <> 'Huy' OR (NgayBatDauMoi IS NULL AND NgayKetThucMoi IS NULL AND SoNguoiMoi IS NULL AND SoLuongMoi IS NULL AND GioMoi IS NULL));
GO
