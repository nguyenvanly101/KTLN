-- Nới độ dài cột theo đặc tả 4.9 (kiểm thử đơn vị): mô tả báo sai cơ sở (4.197), phản hồi phản ánh tra cứu (4.212),
-- lời giới thiệu đề nghị kết nối đồng hành (4.253) tối đa 2000 ký tự. Chạy lại an toàn.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.BaoSaiCoSo',N'Detail') IS NOT NULL AND COL_LENGTH(N'dbo.BaoSaiCoSo',N'Detail')<4000
 ALTER TABLE dbo.BaoSaiCoSo ALTER COLUMN Detail nvarchar(2000) NOT NULL;
IF COL_LENGTH(N'dbo.DiscoveryReport',N'Response') IS NOT NULL AND COL_LENGTH(N'dbo.DiscoveryReport',N'Response')<4000
 ALTER TABLE dbo.DiscoveryReport ALTER COLUMN Response nvarchar(2000) NULL;
IF COL_LENGTH(N'dbo.DeNghiKetNoiDongHanh',N'LoiGioiThieu') IS NOT NULL AND COL_LENGTH(N'dbo.DeNghiKetNoiDongHanh',N'LoiGioiThieu')<4000
 ALTER TABLE dbo.DeNghiKetNoiDongHanh ALTER COLUMN LoiGioiThieu nvarchar(2000) NULL;
-- Tọa độ của địa điểm du lịch (đặc tả 4.220 layViTri): ViDo, KinhDo; lấy sẵn từ mục tra cứu gắn với địa điểm.
IF COL_LENGTH(N'dbo.DiaDiemDuLich',N'ViDo') IS NULL
 ALTER TABLE dbo.DiaDiemDuLich ADD ViDo decimal(9,6) NULL, KinhDo decimal(9,6) NULL,
  CONSTRAINT CK_DiaDiemDuLich_ToaDo CHECK ((ViDo IS NULL AND KinhDo IS NULL) OR (ViDo BETWEEN -90 AND 90 AND KinhDo BETWEEN -180 AND 180));
GO
UPDATE d SET ViDo=e.Latitude, KinhDo=e.Longitude
FROM dbo.DiaDiemDuLich d CROSS APPLY (SELECT TOP 1 x.Latitude, x.Longitude FROM dbo.DiscoveryEntry x WHERE x.PlaceId=d.MaDiaDiem AND x.Latitude IS NOT NULL ORDER BY x.Id) e
WHERE d.ViDo IS NULL;
-- Mã lượt gửi (M5) cho các bản ghi do người dùng gửi: timTheoLuotGui (4.198, 4.244, 4.265, 4.294, 4.378, 4.402, 4.411, 4.428).
IF COL_LENGTH(N'dbo.BaoSaiCoSo',N'MaLuotGui') IS NULL ALTER TABLE dbo.BaoSaiCoSo ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_BaoSaiCoSo_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.BaoSaiCoSo'))
 CREATE UNIQUE INDEX UX_BaoSaiCoSo_MaLuotGui ON dbo.BaoSaiCoSo(ReporterId, MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
IF COL_LENGTH(N'dbo.KhoanChiChung',N'MaLuotGui') IS NULL ALTER TABLE dbo.KhoanChiChung ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_KhoanChiChung_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.KhoanChiChung'))
 CREATE UNIQUE INDEX UX_KhoanChiChung_MaLuotGui ON dbo.KhoanChiChung(CreatedBy, MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
IF COL_LENGTH(N'dbo.TinNhanChat',N'MaLuotGui') IS NULL ALTER TABLE dbo.TinNhanChat ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_TinNhanChat_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.TinNhanChat'))
 CREATE UNIQUE INDEX UX_TinNhanChat_MaLuotGui ON dbo.TinNhanChat(SenderId, MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
IF COL_LENGTH(N'dbo.BaoCaoBaiViet',N'MaLuotGui') IS NULL ALTER TABLE dbo.BaoCaoBaiViet ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_BaoCaoBaiViet_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.BaoCaoBaiViet'))
 CREATE UNIQUE INDEX UX_BaoCaoBaiViet_MaLuotGui ON dbo.BaoCaoBaiViet(ReporterId, MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
IF COL_LENGTH(N'dbo.DeNghiDieuChinhDichVu',N'MaLuotGui') IS NULL ALTER TABLE dbo.DeNghiDieuChinhDichVu ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_DeNghiDieuChinhDichVu_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.DeNghiDieuChinhDichVu'))
 CREATE UNIQUE INDEX UX_DeNghiDieuChinhDichVu_MaLuotGui ON dbo.DeNghiDieuChinhDichVu(MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
IF COL_LENGTH(N'dbo.DanhGiaDichVu',N'MaLuotGui') IS NULL ALTER TABLE dbo.DanhGiaDichVu ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_DanhGiaDichVu_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.DanhGiaDichVu'))
 CREATE UNIQUE INDEX UX_DanhGiaDichVu_MaLuotGui ON dbo.DanhGiaDichVu(MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
IF COL_LENGTH(N'dbo.HoSoXacMinhNhaCungCap',N'MaLuotGui') IS NULL ALTER TABLE dbo.HoSoXacMinhNhaCungCap ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_HoSoXacMinhNhaCungCap_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.HoSoXacMinhNhaCungCap'))
 CREATE UNIQUE INDEX UX_HoSoXacMinhNhaCungCap_MaLuotGui ON dbo.HoSoXacMinhNhaCungCap(MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
IF COL_LENGTH(N'dbo.GiaiTrinhNhaCungCap',N'MaLuotGui') IS NULL ALTER TABLE dbo.GiaiTrinhNhaCungCap ADD MaLuotGui uniqueidentifier NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_GiaiTrinhNhaCungCap_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.GiaiTrinhNhaCungCap'))
 CREATE UNIQUE INDEX UX_GiaiTrinhNhaCungCap_MaLuotGui ON dbo.GiaiTrinhNhaCungCap(MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
-- Trạng thái hiển thị của bài nhu cầu đồng hành và đề nghị kết nối để quản trị ẩn nội dung vi phạm (đặc tả 4.296, 4.301, 4.302).
IF COL_LENGTH(N'dbo.NhuCauDongHanh',N'TrangThaiHienThi') IS NULL
 ALTER TABLE dbo.NhuCauDongHanh ADD TrangThaiHienThi varchar(10) NOT NULL CONSTRAINT DF_NhuCauDongHanh_TrangThaiHienThi DEFAULT 'HienThi'
  CONSTRAINT CK_NhuCauDongHanh_TrangThaiHienThi CHECK (TrangThaiHienThi IN ('HienThi','DaAn'));
GO
IF COL_LENGTH(N'dbo.DeNghiKetNoiDongHanh',N'TrangThaiHienThi') IS NULL
 ALTER TABLE dbo.DeNghiKetNoiDongHanh ADD TrangThaiHienThi varchar(10) NOT NULL CONSTRAINT DF_DeNghiKetNoiDongHanh_TrangThaiHienThi DEFAULT 'HienThi'
  CONSTRAINT CK_DeNghiKetNoiDongHanh_TrangThaiHienThi CHECK (TrangThaiHienThi IN ('HienThi','DaAn'));
GO
