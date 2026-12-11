-- Thu hoi khong gioi han thoi gian (giu ban sao an cho quan tri xem khi co bao cao),
-- go tin o phia minh va xoa cuoc tro chuyen o phia minh. Chay lai an toan.
SET NOCOUNT ON;
IF COL_LENGTH(N'dbo.TinNhanChat', N'NoiDungThuHoi') IS NULL
 ALTER TABLE dbo.TinNhanChat ADD NoiDungThuHoi nvarchar(2000) NULL;
GO
IF COL_LENGTH(N'dbo.TinNhanChat', N'TepThuHoi') IS NULL
 ALTER TABLE dbo.TinNhanChat ADD TepThuHoi nvarchar(300) NULL;
GO
-- Tin mot nguoi da go o phia minh: nguoi khac van thay.
IF OBJECT_ID(N'dbo.TinNhanDaGo', N'U') IS NULL
CREATE TABLE dbo.TinNhanDaGo(
 MessageId bigint NOT NULL,
 AccountId bigint NOT NULL,
 CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_TinNhanDaGo_CreatedAt DEFAULT SYSUTCDATETIME(),
 CONSTRAINT PK_TinNhanDaGo PRIMARY KEY(AccountId, MessageId),
 CONSTRAINT FK_TinNhanDaGo_Tin FOREIGN KEY(MessageId) REFERENCES dbo.TinNhanChat(Id) ON DELETE CASCADE
);
GO
-- Moc xoa cuoc tro chuyen o phia mot nguoi: chi an tin co Id <= DenTin; co tin moi thi cuoc tro chuyen hien lai.
IF OBJECT_ID(N'dbo.CuocTroChuyenDaXoa', N'U') IS NULL
CREATE TABLE dbo.CuocTroChuyenDaXoa(
 ConversationId bigint NOT NULL,
 AccountId bigint NOT NULL,
 DenTin bigint NOT NULL,
 XoaLuc datetime2(0) NOT NULL CONSTRAINT DF_CuocTroChuyenDaXoa_XoaLuc DEFAULT SYSUTCDATETIME(),
 CONSTRAINT PK_CuocTroChuyenDaXoa PRIMARY KEY(AccountId, ConversationId),
 CONSTRAINT FK_CuocTroChuyenDaXoa_Chat FOREIGN KEY(ConversationId) REFERENCES dbo.CuocTroChuyen(Id) ON DELETE CASCADE
);
GO
