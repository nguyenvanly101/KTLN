-- Gắn thẻ bài viết: một bài gắn được nhiều địa điểm du lịch và dịch vụ (tối đa 5), thay cho hai cột đơn PlaceId/ServiceId.
-- Chép thẻ cũ sang bảng mới để bài đã đăng vẫn giữ thẻ. Chạy lại an toàn.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.BaiVietGanThe',N'U') IS NULL
 CREATE TABLE dbo.BaiVietGanThe(
  PostId bigint NOT NULL CONSTRAINT FK_BaiVietGanThe_BaiViet FOREIGN KEY REFERENCES dbo.BaiViet(Id),
  LoaiThe varchar(7) NOT NULL,
  MaThe bigint NOT NULL,
  ThuTu tinyint NOT NULL CONSTRAINT DF_BaiVietGanThe_ThuTu DEFAULT 0,
  CONSTRAINT PK_BaiVietGanThe PRIMARY KEY (PostId,LoaiThe,MaThe),
  CONSTRAINT CK_BaiVietGanThe_Loai CHECK (LoaiThe IN ('place','service')),
  CONSTRAINT CK_BaiVietGanThe_ThuTu CHECK (ThuTu BETWEEN 0 AND 4));
GO
INSERT INTO dbo.BaiVietGanThe(PostId,LoaiThe,MaThe,ThuTu)
SELECT b.Id,'place',b.PlaceId,0 FROM dbo.BaiViet b
WHERE b.PlaceId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BaiVietGanThe t WHERE t.PostId=b.Id AND t.LoaiThe='place' AND t.MaThe=b.PlaceId);
INSERT INTO dbo.BaiVietGanThe(PostId,LoaiThe,MaThe,ThuTu)
SELECT b.Id,'service',b.ServiceId,CASE WHEN b.PlaceId IS NULL THEN 0 ELSE 1 END FROM dbo.BaiViet b
WHERE b.ServiceId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BaiVietGanThe t WHERE t.PostId=b.Id AND t.LoaiThe='service' AND t.MaThe=b.ServiceId);
GO
