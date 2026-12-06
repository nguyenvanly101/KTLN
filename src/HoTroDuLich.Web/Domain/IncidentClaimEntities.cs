using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HoTroDuLich.Web.Domain
{
    /// <summary>Chung tu cua ho so bao hiem: mot anh hoac tep PDF, gan voi mot loai giay to trong danh muc theo tinh huong (IncidentClaims).</summary>
    public sealed class ChungTuSuCo
    {
        public long Id { get; set; }
        public long MaTinhHuong { get; set; }
        public string LoaiGiayTo { get; set; } = "";
        public string TenTep { get; set; } = "";
        public string DuongDan { get; set; } = "";
        public string KieuTep { get; set; } = "";
        public long MaNguoiTai { get; set; }
        public DateTime ThoiDiemTai { get; set; }
    }
}

namespace HoTroDuLich.Web.Data.Configurations
{
    using HoTroDuLich.Web.Domain;

    public sealed class ChungTuSuCoConfiguration : IEntityTypeConfiguration<ChungTuSuCo>
    {
        public void Configure(EntityTypeBuilder<ChungTuSuCo> e)
        {
            e.ToTable("ChungTuSuCo"); e.HasKey(x => x.Id);
            e.Property(x => x.LoaiGiayTo).HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.TenTep).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
            e.Property(x => x.DuongDan).HasColumnType("nvarchar(400)").HasMaxLength(400).IsRequired();
            e.Property(x => x.KieuTep).HasColumnType("varchar(40)").HasMaxLength(40).IsUnicode(false);
            e.Property(x => x.ThoiDiemTai).HasColumnType("datetime2(0)");
        }
    }
}
