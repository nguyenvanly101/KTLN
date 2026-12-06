using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HoTroDuLich.Web.Domain
{
    /// <summary>Anh chup lich trinh sau moi lan phuc hoi (v1 la lich goc truoc lan doi dau tien).</summary>
    public sealed class PhienBanLichTrinh
    {
        public long Id { get; set; }
        public long MaKeHoach { get; set; }
        public int SoPhienBan { get; set; }
        public long? MaTinhHuong { get; set; }
        public string LyDo { get; set; } = "";
        public string DuLieuJson { get; set; } = "[]";
        public long? MaNguoiTao { get; set; }
        public DateTime ThoiDiemTao { get; set; }
    }

    /// <summary>Nhanh cua chuyen khi nhom tach (mot phan o lai, mot phan di tiep).</summary>
    public sealed class NhanhChuyenDi
    {
        public long Id { get; set; }
        public long MaKeHoach { get; set; }
        public long? MaTinhHuong { get; set; }
        public string Ten { get; set; } = "";
        public DateOnly TuNgay { get; set; }
        public long MaNguoiTao { get; set; }
        public DateTime ThoiDiemTao { get; set; }
        public bool DaGop { get; set; }
        public DateTime? ThoiDiemGop { get; set; }
    }

    public sealed class ThanhVienNhanh
    {
        public long MaNhanh { get; set; }
        public long MaTaiKhoan { get; set; }
    }

    public sealed class HoatDongNhanh
    {
        public long MaHoatDong { get; set; }
        public long MaNhanh { get; set; }
    }
}

namespace HoTroDuLich.Web.Data.Configurations
{
    using HoTroDuLich.Web.Domain;

    public sealed class NhatKyChuoiBamConfiguration : IEntityTypeConfiguration<NhatKySuCo>
    {
        public void Configure(EntityTypeBuilder<NhatKySuCo> e)
        {
            // Bang co trigger chi ghi them: EF khong dung OUTPUT khi cap nhat.
            e.ToTable("NhatKySuCo", t => t.HasTrigger("TR_NhatKySuCo_ChiGhiThem"));
        }
    }

    public sealed class PhienBanLichTrinhConfiguration : IEntityTypeConfiguration<PhienBanLichTrinh>
    {
        public void Configure(EntityTypeBuilder<PhienBanLichTrinh> e)
        {
            e.ToTable("PhienBanLichTrinh"); e.HasKey(x => x.Id);
            e.Property(x => x.LyDo).HasColumnType("nvarchar(300)").HasMaxLength(300).IsRequired();
            e.Property(x => x.DuLieuJson).HasColumnType("nvarchar(max)").IsRequired();
            e.Property(x => x.ThoiDiemTao).HasColumnType("datetime2(0)");
            e.HasIndex(x => new { x.MaKeHoach, x.SoPhienBan }).IsUnique();
        }
    }

    public sealed class NhanhChuyenDiConfiguration : IEntityTypeConfiguration<NhanhChuyenDi>
    {
        public void Configure(EntityTypeBuilder<NhanhChuyenDi> e)
        {
            e.ToTable("NhanhChuyenDi"); e.HasKey(x => x.Id);
            e.Property(x => x.Ten).HasColumnType("nvarchar(60)").HasMaxLength(60).IsRequired();
            e.Property(x => x.ThoiDiemTao).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemGop).HasColumnType("datetime2(0)");
        }
    }

    public sealed class ThanhVienNhanhConfiguration : IEntityTypeConfiguration<ThanhVienNhanh>
    {
        public void Configure(EntityTypeBuilder<ThanhVienNhanh> e) { e.ToTable("ThanhVienNhanh"); e.HasKey(x => new { x.MaNhanh, x.MaTaiKhoan }); }
    }

    public sealed class HoatDongNhanhConfiguration : IEntityTypeConfiguration<HoatDongNhanh>
    {
        public void Configure(EntityTypeBuilder<HoatDongNhanh> e) { e.ToTable("HoatDongNhanh"); e.HasKey(x => x.MaHoatDong); e.Property(x => x.MaHoatDong).ValueGeneratedNever(); }
    }
}
