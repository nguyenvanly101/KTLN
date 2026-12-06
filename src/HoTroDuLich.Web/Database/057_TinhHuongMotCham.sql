-- Bao su co mot cham: luu tinh huong cu the khach da chon (matphong, dangtre, om...) de trang su co hien dung cach giup. Chay lai an toan.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.TinhHuongPhatSinh', N'TinhHuongCuThe') IS NULL
 ALTER TABLE dbo.TinhHuongPhatSinh ADD TinhHuongCuThe varchar(20) NULL;
GO
