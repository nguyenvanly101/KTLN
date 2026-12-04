-- Su co sat thuc te: phan biet dong do khach xac nhan va dong vi khong phan hoi (khong tinh la da giai quyet),
-- ket luan loi cua co so (noi voi ho so vi pham), doi hoat dong co dich vu da dat qua de nghi doi (don giu nguyen den khi co so chap nhan),
-- nhom yeu cau thay the khan (co so xac nhan dau tien nhan don, cac yeu cau con lai tu rut). Chay lai an toan.
SET NOCOUNT ON;
IF COL_LENGTH('dbo.TinhHuongPhatSinh','KieuDong') IS NULL
 ALTER TABLE dbo.TinhHuongPhatSinh ADD
  KieuDong varchar(12) NULL,
  LoiCoSo bit NULL,
  CoSoKhongThucHien bit NOT NULL CONSTRAINT DF_TinhHuong_CoSoKhongThucHien DEFAULT 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_TinhHuong_KieuDong')
 ALTER TABLE dbo.TinhHuongPhatSinh ADD CONSTRAINT CK_TinhHuong_KieuDong CHECK (KieuDong IS NULL OR KieuDong IN ('XacNhan','KhongPhanHoi','QuanTri'));
GO
-- Su co da dong truoc khi co cot nay: coi nhu khach da xac nhan (khong biet chac, giu nguyen ket qua cu).
UPDATE dbo.TinhHuongPhatSinh SET KieuDong='XacNhan' WHERE GiaiDoan='DaXong' AND KieuDong IS NULL;
GO
-- Doi hoat dong co dich vu da xac nhan: gui de nghi doi; don giu dieu kien cu, lich trinh chi doi khi co so chap nhan.
IF COL_LENGTH('dbo.TinhHuongHoatDong','MaDeNghi') IS NULL
 ALTER TABLE dbo.TinhHuongHoatDong ADD MaDeNghi bigint NULL CONSTRAINT FK_TinhHuongHoatDong_DeNghi FOREIGN KEY REFERENCES dbo.DeNghiDieuChinhDichVu(MaDeNghi);
GO
IF COL_LENGTH('dbo.TinhHuongHoatDong','KetQuaCoSo') IS NULL
 ALTER TABLE dbo.TinhHuongHoatDong ADD KetQuaCoSo varchar(8) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_TinhHuongHoatDong_KetQuaCoSo')
 ALTER TABLE dbo.TinhHuongHoatDong ADD CONSTRAINT CK_TinhHuongHoatDong_KetQuaCoSo CHECK (KetQuaCoSo IS NULL OR KetQuaCoSo IN ('ChapNhan','TuChoi'));
GO
IF OBJECT_ID(N'dbo.YeuCauThayThe',N'U') IS NULL
 CREATE TABLE dbo.YeuCauThayThe(
  MaYeuCau bigint NOT NULL CONSTRAINT PK_YeuCauThayThe PRIMARY KEY CONSTRAINT FK_YeuCauThayThe_YeuCau FOREIGN KEY REFERENCES dbo.YeuCauDatDichVu(MaYeuCau),
  MaTinhHuong bigint NOT NULL CONSTRAINT FK_YeuCauThayThe_TinhHuong FOREIGN KEY REFERENCES dbo.TinhHuongPhatSinh(MaTinhHuong),
  ThoiDiemGui datetime2(0) NOT NULL CONSTRAINT DF_YeuCauThayThe_Gui DEFAULT SYSUTCDATETIME());
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_YeuCauThayThe_TinhHuong' AND object_id=OBJECT_ID(N'dbo.YeuCauThayThe'))
 CREATE INDEX IX_YeuCauThayThe_TinhHuong ON dbo.YeuCauThayThe(MaTinhHuong);
GO
