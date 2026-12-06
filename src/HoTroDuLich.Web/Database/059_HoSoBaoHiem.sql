-- Hồ sơ bảo hiểm của sự cố: mỗi ảnh hoặc tệp PDF chứng từ gắn với một loại giấy tờ trong danh mục theo tình huống
-- (giấy xác nhận trình báo, giấy khám, hóa đơn viện phí, vé, xác nhận trễ...). Trang hồ sơ đếm loại nào còn thiếu. Chạy lại an toàn.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.ChungTuSuCo',N'U') IS NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.ChungTuSuCo(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChungTuSuCo PRIMARY KEY,
  MaTinhHuong bigint NOT NULL CONSTRAINT FK_ChungTu_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  LoaiGiayTo varchar(20) NOT NULL,
  TenTep nvarchar(200) NOT NULL,
  DuongDan nvarchar(400) NOT NULL,
  KieuTep varchar(40) NOT NULL,
  MaNguoiTai bigint NOT NULL CONSTRAINT FK_ChungTu_NguoiTai FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ThoiDiemTai datetime2(0) NOT NULL);
 CREATE INDEX IX_ChungTuSuCo_TinhHuong ON dbo.ChungTuSuCo(MaTinhHuong,LoaiGiayTo);';
GO
