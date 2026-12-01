-- Báo cáo dịch vụ: khách du lịch hoặc nhà cung cấp báo một dịch vụ đang công bố có dấu hiệu vi phạm
-- (lừa đảo, không tồn tại, sai sự thật, giá ẩn, không an toàn, nội dung cấm) để quản trị viên xem xét.
-- Quản trị viên xử lý theo từng dịch vụ: không vi phạm, yêu cầu sửa hoặc ngừng công bố. Chạy lại an toàn.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.BaoCaoDichVu',N'U') IS NULL
 CREATE TABLE dbo.BaoCaoDichVu(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_BaoCaoDichVu PRIMARY KEY,
  MaDichVu bigint NOT NULL CONSTRAINT FK_BaoCaoDichVu_DichVu FOREIGN KEY REFERENCES dbo.DichVuDuLich(MaDichVu),
  MaNguoiBaoCao bigint NOT NULL CONSTRAINT FK_BaoCaoDichVu_NguoiBaoCao FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  LyDo varchar(12) NOT NULL,
  MoTa nvarchar(2000) NOT NULL,
  DaSuDung bit NOT NULL CONSTRAINT DF_BaoCaoDichVu_DaSuDung DEFAULT 0,
  BangChungJson nvarchar(1000) NULL,
  TrangThai varchar(10) NOT NULL CONSTRAINT DF_BaoCaoDichVu_TrangThai DEFAULT 'ChoXuLy',
  KetQua varchar(12) NULL,
  PhanHoi nvarchar(500) NULL,
  MaNguoiXuLy bigint NULL CONSTRAINT FK_BaoCaoDichVu_NguoiXuLy FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ThoiDiemGui datetime2(0) NOT NULL CONSTRAINT DF_BaoCaoDichVu_ThoiDiemGui DEFAULT SYSUTCDATETIME(),
  ThoiDiemXuLy datetime2(0) NULL,
  MaLuotGui uniqueidentifier NULL,
  CONSTRAINT CK_BaoCaoDichVu_LyDo CHECK (LyDo IN ('LuaDao','KhongTonTai','SaiSuThat','GiaAn','KhongAnToan','NoiDungCam','Khac')),
  CONSTRAINT CK_BaoCaoDichVu_TrangThai CHECK (TrangThai IN ('ChoXuLy','DaXuLy')),
  CONSTRAINT CK_BaoCaoDichVu_KetQua CHECK (KetQua IS NULL OR KetQua IN ('KhongViPham','YeuCauSua','NgungCongBo')),
  CONSTRAINT CK_BaoCaoDichVu_XuLy CHECK ((TrangThai='ChoXuLy' AND KetQua IS NULL AND MaNguoiXuLy IS NULL AND ThoiDiemXuLy IS NULL)
   OR (TrangThai='DaXuLy' AND KetQua IS NOT NULL AND MaNguoiXuLy IS NOT NULL AND ThoiDiemXuLy IS NOT NULL)));
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_BaoCaoDichVu_DichVu' AND object_id=OBJECT_ID(N'dbo.BaoCaoDichVu'))
 CREATE INDEX IX_BaoCaoDichVu_DichVu ON dbo.BaoCaoDichVu(MaDichVu,TrangThai,Id DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_BaoCaoDichVu_NguoiBaoCao' AND object_id=OBJECT_ID(N'dbo.BaoCaoDichVu'))
 CREATE INDEX IX_BaoCaoDichVu_NguoiBaoCao ON dbo.BaoCaoDichVu(MaNguoiBaoCao,ThoiDiemGui DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_BaoCaoDichVu_MaLuotGui' AND object_id=OBJECT_ID(N'dbo.BaoCaoDichVu'))
 CREATE UNIQUE INDEX UX_BaoCaoDichVu_MaLuotGui ON dbo.BaoCaoDichVu(MaNguoiBaoCao,MaLuotGui) WHERE MaLuotGui IS NOT NULL;
GO
