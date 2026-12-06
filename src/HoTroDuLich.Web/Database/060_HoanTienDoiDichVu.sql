-- Đề xuất của cơ sở tác động thẳng vào đơn và chia tiền:
--  * Đổi phòng/dịch vụ: cơ sở chọn dịch vụ khác của mình và giá mới; khách đồng ý thì đơn và hoạt động trong lịch tự đổi.
--  * Hoàn tiền: khách bấm "đã nhận" thì đơn ghi số tiền đã hoàn; có thể trừ vào chia tiền nhóm bằng một khoản hoàn (LaHoanTien).
-- Chạy lại an toàn.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.DeXuatCoSo',N'MaDichVuMoi') IS NULL
 ALTER TABLE dbo.DeXuatCoSo ADD
  MaDichVuMoi bigint NULL CONSTRAINT FK_DeXuat_DichVuMoi FOREIGN KEY REFERENCES dbo.DichVuDuLich(MaDichVu),
  ChiPhiMoi decimal(14,0) NULL,
  XacNhanNhan varchar(8) NULL CONSTRAINT CK_DeXuat_XacNhanNhan CHECK (XacNhanNhan IS NULL OR XacNhanNhan IN ('DaNhan','ChuaNhan')),
  ThoiDiemXacNhan datetime2(0) NULL;
GO
IF COL_LENGTH(N'dbo.YeuCauDatDichVu',N'SoTienDaHoan') IS NULL
 ALTER TABLE dbo.YeuCauDatDichVu ADD SoTienDaHoan decimal(14,0) NULL CONSTRAINT CK_YeuCau_SoTienDaHoan CHECK (SoTienDaHoan IS NULL OR SoTienDaHoan >= 0);
GO
IF COL_LENGTH(N'dbo.KhoanChiChung',N'LaHoanTien') IS NULL
 ALTER TABLE dbo.KhoanChiChung ADD
  LaHoanTien bit NOT NULL CONSTRAINT DF_KcChung_LaHoanTien DEFAULT 0,
  MaTinhHuong bigint NULL CONSTRAINT FK_KcChung_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong);
GO
