using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace HoTroDuLich.Web.Data.Configurations;
public sealed class MaXacMinhConfiguration:IEntityTypeConfiguration<MaXacMinh>
{
 public void Configure(EntityTypeBuilder<MaXacMinh> e)
 {
  e.ToTable("MaXacMinh");e.HasKey(x=>x.Id);
  e.Property(x=>x.Kenh).HasColumnType("varchar(5)").HasMaxLength(5).IsUnicode(false).IsRequired();
  e.Property(x=>x.DiaChi).HasColumnType("nvarchar(256)").HasMaxLength(256).IsRequired();
  e.Property(x=>x.MaBam).HasColumnType("varchar(64)").HasMaxLength(64).IsUnicode(false).IsRequired();
  e.Property(x=>x.HetHan).HasColumnType("datetime2(0)");
  e.Property(x=>x.SoLanSai).HasColumnType("tinyint");
  e.Property(x=>x.TaoLuc).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
  e.HasIndex(x=>new{x.MaTaiKhoan,x.Kenh,x.TaoLuc},"IX_MaXacMinh_TaiKhoan");
 }
}
