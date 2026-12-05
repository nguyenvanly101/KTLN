-- Co so ghi "Da phuc vu" / "Khach khong den" ma khach khong dong y: khach chuyen quan tri vien, quan tri vien ket luan cuoi. Chay lai an toan.
SET NOCOUNT ON;
-- Ban thu truoc gan khieu nai vao KetQuaCungCapDichVu (luong ket qua tung hang muc da tat): bo cac cot do.
IF COL_LENGTH(N'dbo.KetQuaCungCapDichVu',N'KhieuNaiQuanTri') IS NOT NULL
 EXEC sys.sp_executesql N'DROP INDEX IF EXISTS IX_KetQua_KhieuNai ON dbo.KetQuaCungCapDichVu;
  ALTER TABLE dbo.KetQuaCungCapDichVu DROP CONSTRAINT IF EXISTS FK_KetQua_QuanTriKetLuan;
  ALTER TABLE dbo.KetQuaCungCapDichVu DROP COLUMN KhieuNaiQuanTri,ThoiDiemKhieuNai,KetLuanQuanTri,ThoiDiemKetLuan,MaQuanTriKetLuan;';
GO
IF OBJECT_ID(N'dbo.YeuCauDatDichVu',N'U') IS NOT NULL AND COL_LENGTH(N'dbo.YeuCauDatDichVu',N'KhieuNaiKetQua') IS NULL
 EXEC sys.sp_executesql N'ALTER TABLE dbo.YeuCauDatDichVu ADD
  KhieuNaiKetQua nvarchar(1000) NULL,
  ThoiDiemKhieuNai datetime2(0) NULL,
  KetLuanQuanTri nvarchar(1000) NULL,
  ThoiDiemKetLuan datetime2(0) NULL,
  MaQuanTriKetLuan bigint NULL CONSTRAINT FK_YeuCau_QuanTriKetLuan FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan);';
GO
IF OBJECT_ID(N'dbo.YeuCauDatDichVu',N'U') IS NOT NULL AND NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name=N'IX_YeuCau_KhieuNai' AND object_id=OBJECT_ID(N'dbo.YeuCauDatDichVu'))
 EXEC sys.sp_executesql N'CREATE INDEX IX_YeuCau_KhieuNai ON dbo.YeuCauDatDichVu(ThoiDiemKhieuNai) WHERE KhieuNaiKetQua IS NOT NULL AND KetLuanQuanTri IS NULL;';
GO
