-- Chia tien nhom theo thuc te: ghi lai lan da chuyen tien cho nhau ("Da tra") de bang ai tra ai giam dan ve 0. Chay lai an toan.
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.KhoanTraChiaTien',N'U') IS NULL AND OBJECT_ID(N'dbo.KeHoachChuyenDi',N'U') IS NOT NULL
 EXEC sys.sp_executesql N'CREATE TABLE dbo.KhoanTraChiaTien(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_KhoanTraChiaTien PRIMARY KEY,
  PlanId bigint NOT NULL CONSTRAINT FK_KtChia_Plan FOREIGN KEY REFERENCES dbo.KeHoachChuyenDi(MaKeHoach),
  FromId bigint NOT NULL CONSTRAINT FK_KtChia_From FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  ToId bigint NOT NULL CONSTRAINT FK_KtChia_To FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  Amount decimal(18,0) NOT NULL,
  PaidOn date NOT NULL,
  CreatedBy bigint NOT NULL CONSTRAINT FK_KtChia_By FOREIGN KEY REFERENCES dbo.TaiKhoan(MaTaiKhoan),
  CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_KtChia_Created DEFAULT SYSUTCDATETIME(),
  CONSTRAINT CK_KtChia_Amount CHECK (Amount>0 AND Amount<=1000000000),
  CONSTRAINT CK_KtChia_People CHECK (FromId<>ToId));
  CREATE INDEX IX_KtChia_Plan ON dbo.KhoanTraChiaTien(PlanId,Id DESC);';
GO
IF OBJECT_ID(N'dbo.KhoanTraChiaTien',N'U') IS NOT NULL AND DATABASE_PRINCIPAL_ID(N'r_ungdung') IS NOT NULL
 GRANT DELETE ON OBJECT::dbo.KhoanTraChiaTien TO [r_ungdung];
GO
