-- Hoat dong tu nhap (vd. quan an goi y tu ban do Goong) giu toa do va nhom (an uong, tham quan...) de tinh duong di,
-- canh bao di xa va uoc tinh thoi gian di chuyen giua cac diem. Chay lai an toan.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.HoatDongLichTrinh',N'ViDo') IS NULL
 ALTER TABLE dbo.HoatDongLichTrinh ADD
  ViDo decimal(9,6) NULL,
  KinhDo decimal(9,6) NULL,
  NhomHoatDong varchar(12) NULL;
GO
IF OBJECT_ID(N'dbo.CK_HoatDong_ToaDo',N'C') IS NULL
 ALTER TABLE dbo.HoatDongLichTrinh WITH CHECK ADD CONSTRAINT CK_HoatDong_ToaDo CHECK ((ViDo IS NULL AND KinhDo IS NULL) OR (ViDo BETWEEN 5 AND 24 AND KinhDo BETWEEN 101.5 AND 118.5));
GO
