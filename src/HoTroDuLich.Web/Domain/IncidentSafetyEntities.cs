using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HoTroDuLich.Web.Domain
{
    public partial class TinhHuongPhatSinh
    {
        /// <summary>Khach (nguoi trong chuyen bao), HeThong (tin hieu: co so huy sat ngay, bi dinh chi, chua nhan phong, tre lich), HenGio (qua hen gio an toan).</summary>
        public string NguonTao { get; set; } = "Khach";
    }

    /// <summary>Hen gio an toan cho hoat dong rui ro: qua gio hen ma khong bam "Da ve" thi hoi lai, roi tu tao su co khan cap.</summary>
    public sealed class HenGioAnToan
    {
        public long Id { get; set; }
        public long MaKeHoach { get; set; }
        public long MaTaiKhoan { get; set; }
        public long? MaHoatDong { get; set; }
        public string NoiDung { get; set; } = "";
        public DateTime BatDau { get; set; }
        public DateTime HenVe { get; set; }
        public decimal? ViDo { get; set; }
        public decimal? KinhDo { get; set; }
        /// <summary>DangDi, DaVe, SuCo, Huy.</summary>
        public string TrangThai { get; set; } = "DangDi";
        public bool DaHoi { get; set; }
        public DateTime? ThoiDiemVe { get; set; }
        public long? MaTinhHuong { get; set; }
    }

    /// <summary>Diem danh an toan cua tung nguoi trong chuyen khi co su co khan cap.</summary>
    public sealed class DiemDanhAnToan
    {
        public long MaTinhHuong { get; set; }
        public long MaTaiKhoan { get; set; }
        /// <summary>Cho, AnToan, CanGiup.</summary>
        public string TrangThai { get; set; } = "Cho";
        public string? GhiChu { get; set; }
        public DateTime ThoiDiemTao { get; set; }
        public DateTime? ThoiDiemTraLoi { get; set; }
        public bool DaNhac { get; set; }
    }

    /// <summary>Viec nguoi trong nhom tu giao cho nhau khi xu ly su co ("Lan dua Minh di vien").</summary>
    public sealed class ViecNhomSuCo
    {
        public long Id { get; set; }
        public long MaTinhHuong { get; set; }
        public string NoiDung { get; set; } = "";
        public long MaNguoiLam { get; set; }
        public long MaNguoiGiao { get; set; }
        /// <summary>Cho, Xong, Huy.</summary>
        public string TrangThai { get; set; } = "Cho";
        public DateTime? Han { get; set; }
        public string? KetQua { get; set; }
        public DateTime ThoiDiemTao { get; set; }
        public DateTime? ThoiDiemXong { get; set; }
    }

    /// <summary>Thong tin y te va bao hiem khach tu khai: nguoi di cung chi xem duoc khi co su co khan cap dang mo, moi lan xem duoc ghi nhat ky.</summary>
    public sealed class HoSoYTe
    {
        public long MaTaiKhoan { get; set; }
        public string? NhomMau { get; set; }
        public string? DiUng { get; set; }
        public string? BenhNen { get; set; }
        public string? ThuocDangDung { get; set; }
        public string? BaoHiemHang { get; set; }
        public string? BaoHiemSoHopDong { get; set; }
        public string? BaoHiemHotline { get; set; }
        public DateTime ThoiDiemCapNhat { get; set; }
    }

    /// <summary>Tin hieu he thong hoi khach (chua nhan phong, tre lich): moi tin hieu hoi mot lan; khach bao co van de thi tao su co.</summary>
    public sealed class TinHieuSuCo
    {
        public long Id { get; set; }
        /// <summary>NhanPhong, TreLich.</summary>
        public string Loai { get; set; } = "";
        public long MaKeHoach { get; set; }
        public long MaTaiKhoan { get; set; }
        public long? MaYeuCau { get; set; }
        public long? MaHoatDong { get; set; }
        public DateOnly Ngay { get; set; }
        public string NoiDung { get; set; } = "";
        public DateTime ThoiDiemHoi { get; set; }
        /// <summary>null chua tra loi, On, SuCo.</summary>
        public string? TraLoi { get; set; }
        public DateTime? ThoiDiemTraLoi { get; set; }
        public long? MaTinhHuong { get; set; }
    }
}

namespace HoTroDuLich.Web.Data.Configurations
{
    using HoTroDuLich.Web.Domain;

    public sealed class TinhHuongNguonConfiguration : IEntityTypeConfiguration<TinhHuongPhatSinh>
    {
        public void Configure(EntityTypeBuilder<TinhHuongPhatSinh> e) =>
            e.Property(x => x.NguonTao).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false).HasDefaultValueSql("'Khach'");
    }

    public sealed class HenGioAnToanConfiguration : IEntityTypeConfiguration<HenGioAnToan>
    {
        public void Configure(EntityTypeBuilder<HenGioAnToan> e)
        {
            e.ToTable("HenGioAnToan"); e.HasKey(x => x.Id);
            e.Property(x => x.NoiDung).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
            e.Property(x => x.BatDau).HasColumnType("datetime2(0)");
            e.Property(x => x.HenVe).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemVe).HasColumnType("datetime2(0)");
            e.Property(x => x.ViDo).HasColumnType("decimal(9,6)");
            e.Property(x => x.KinhDo).HasColumnType("decimal(9,6)");
            e.Property(x => x.TrangThai).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
        }
    }

    public sealed class DiemDanhAnToanConfiguration : IEntityTypeConfiguration<DiemDanhAnToan>
    {
        public void Configure(EntityTypeBuilder<DiemDanhAnToan> e)
        {
            e.ToTable("DiemDanhAnToan"); e.HasKey(x => new { x.MaTinhHuong, x.MaTaiKhoan });
            e.Property(x => x.TrangThai).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
            e.Property(x => x.GhiChu).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.ThoiDiemTao).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemTraLoi).HasColumnType("datetime2(0)");
        }
    }

    public sealed class ViecNhomSuCoConfiguration : IEntityTypeConfiguration<ViecNhomSuCo>
    {
        public void Configure(EntityTypeBuilder<ViecNhomSuCo> e)
        {
            e.ToTable("ViecNhomSuCo"); e.HasKey(x => x.Id);
            e.Property(x => x.NoiDung).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
            e.Property(x => x.TrangThai).HasColumnType("varchar(6)").HasMaxLength(6).IsUnicode(false);
            e.Property(x => x.KetQua).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.Han).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemTao).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemXong).HasColumnType("datetime2(0)");
        }
    }

    public sealed class HoSoYTeConfiguration : IEntityTypeConfiguration<HoSoYTe>
    {
        public void Configure(EntityTypeBuilder<HoSoYTe> e)
        {
            e.ToTable("HoSoYTe"); e.HasKey(x => x.MaTaiKhoan);
            e.Property(x => x.MaTaiKhoan).ValueGeneratedNever();
            e.Property(x => x.NhomMau).HasColumnType("varchar(4)").HasMaxLength(4).IsUnicode(false);
            e.Property(x => x.DiUng).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.BenhNen).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.ThuocDangDung).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.BaoHiemHang).HasColumnType("nvarchar(100)").HasMaxLength(100);
            e.Property(x => x.BaoHiemSoHopDong).HasColumnType("varchar(50)").HasMaxLength(50).IsUnicode(false);
            e.Property(x => x.BaoHiemHotline).HasColumnType("varchar(15)").HasMaxLength(15).IsUnicode(false);
            e.Property(x => x.ThoiDiemCapNhat).HasColumnType("datetime2(0)");
        }
    }

    public sealed class TinHieuSuCoConfiguration : IEntityTypeConfiguration<TinHieuSuCo>
    {
        public void Configure(EntityTypeBuilder<TinHieuSuCo> e)
        {
            e.ToTable("TinHieuSuCo"); e.HasKey(x => x.Id);
            e.Property(x => x.Loai).HasColumnType("varchar(12)").HasMaxLength(12).IsUnicode(false);
            e.Property(x => x.NoiDung).HasColumnType("nvarchar(300)").HasMaxLength(300).IsRequired();
            e.Property(x => x.Ngay).HasColumnType("date");
            e.Property(x => x.ThoiDiemHoi).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemTraLoi).HasColumnType("datetime2(0)");
            e.Property(x => x.TraLoi).HasColumnType("varchar(6)").HasMaxLength(6).IsUnicode(false);
        }
    }
}
