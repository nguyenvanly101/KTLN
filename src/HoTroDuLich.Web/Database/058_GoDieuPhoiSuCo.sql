-- Gỡ phần điều phối sự cố đợt 3 không dùng tới: cảnh báo diện rộng nhập tay, kịch bản có phiên bản, hàng rà soát ca thật,
-- cảnh báo và tự tạm ngừng cơ sở, chuỗi băm nhật ký (biên bản xác minh). Giữ nhật ký chỉ ghi thêm, phiên bản lịch trình, tách nhóm.
-- Chạy lại an toàn.
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_TinhHuong_MaXacMinh') DROP INDEX UX_TinhHuong_MaXacMinh ON dbo.TinhHuongPhatSinh;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TinhHuong_CanhBao') DROP INDEX IX_TinhHuong_CanhBao ON dbo.TinhHuongPhatSinh;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_NhatKySuCo_ChuaBam') DROP INDEX IX_NhatKySuCo_ChuaBam ON dbo.NhatKySuCo;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NhatKySuCo_ThuTuBam') DROP INDEX UX_NhatKySuCo_ThuTuBam ON dbo.NhatKySuCo;
IF OBJECT_ID(N'dbo.FK_TinhHuong_CanhBao',N'F') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP CONSTRAINT FK_TinhHuong_CanhBao;
IF OBJECT_ID(N'dbo.FK_TinhHuong_KichBan',N'F') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP CONSTRAINT FK_TinhHuong_KichBan;
IF OBJECT_ID(N'dbo.FK_TinhHuong_NguoiRaSoat',N'F') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP CONSTRAINT FK_TinhHuong_NguoiRaSoat;
GO
IF COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'MaCanhBao') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP COLUMN MaCanhBao;
IF COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'MaKichBan') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP COLUMN MaKichBan;
IF COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'NhanRaSoat') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP COLUMN NhanRaSoat;
IF COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'ThoiDiemRaSoat') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP COLUMN ThoiDiemRaSoat;
IF COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'MaNguoiRaSoat') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP COLUMN MaNguoiRaSoat;
IF COL_LENGTH(N'dbo.TinhHuongPhatSinh',N'MaXacMinh') IS NOT NULL ALTER TABLE dbo.TinhHuongPhatSinh DROP COLUMN MaXacMinh;
GO
-- Trigger cu kiem cot MaBam, ThuTuBam: tao lai ban chi ghi them khong co chuoi bam.
IF EXISTS (SELECT 1 FROM sys.sql_modules m WHERE m.object_id = OBJECT_ID(N'dbo.TR_NhatKySuCo_ChiGhiThem') AND m.definition LIKE N'%MaBam%')
 DROP TRIGGER dbo.TR_NhatKySuCo_ChiGhiThem;
GO
IF COL_LENGTH(N'dbo.NhatKySuCo',N'MaBam') IS NOT NULL ALTER TABLE dbo.NhatKySuCo DROP COLUMN MaBam;
IF COL_LENGTH(N'dbo.NhatKySuCo',N'ThuTuBam') IS NOT NULL ALTER TABLE dbo.NhatKySuCo DROP COLUMN ThuTuBam;
GO
IF OBJECT_ID(N'dbo.TR_NhatKySuCo_ChiGhiThem',N'TR') IS NULL
 EXEC sys.sp_executesql N'CREATE TRIGGER dbo.TR_NhatKySuCo_ChiGhiThem ON dbo.NhatKySuCo AFTER UPDATE, DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.Id = d.Id
  WHERE i.Id IS NULL OR i.MaTinhHuong <> d.MaTinhHuong OR ISNULL(i.MaNguoi,-1) <> ISNULL(d.MaNguoi,-1)
   OR ISNULL(i.VaiTro,'''') <> ISNULL(d.VaiTro,'''') OR ISNULL(i.Loai,'''') <> ISNULL(d.Loai,'''') OR i.NoiDung <> d.NoiDung OR i.ThoiDiem <> d.ThoiDiem)
  THROW 51056, N''Nhật ký sự cố chỉ được ghi thêm, không sửa hoặc xóa.'', 1;
END';
GO
IF OBJECT_ID(N'dbo.CanhBaoCoSoSuCo',N'U') IS NOT NULL DROP TABLE dbo.CanhBaoCoSoSuCo;
IF OBJECT_ID(N'dbo.KichBanSuCo',N'U') IS NOT NULL DROP TABLE dbo.KichBanSuCo;
IF OBJECT_ID(N'dbo.CanhBaoKhuVuc',N'U') IS NOT NULL DROP TABLE dbo.CanhBaoKhuVuc;
GO
-- Nguon tao "CanhBao" khong con: su co cu tao tu canh bao dien rong coi nhu he thong tu tao.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_TinhHuong_NguonTao' AND definition LIKE N'%CanhBao%')
BEGIN
 UPDATE dbo.TinhHuongPhatSinh SET NguonTao = 'HeThong' WHERE NguonTao = 'CanhBao';
 ALTER TABLE dbo.TinhHuongPhatSinh DROP CONSTRAINT CK_TinhHuong_NguonTao;
 ALTER TABLE dbo.TinhHuongPhatSinh ADD CONSTRAINT CK_TinhHuong_NguonTao CHECK (NguonTao IN ('Khach','HeThong','HenGio'));
END
GO
