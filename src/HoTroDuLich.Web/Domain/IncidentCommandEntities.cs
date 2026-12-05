using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HoTroDuLich.Web.Domain
{
    public partial class TinhHuongPhatSinh
    {
        /// <summary>Canh bao dien rong da tao su co nay (nguon CanhBao).</summary>
        public long? MaCanhBao { get; set; }
        /// <summary>Phien ban kich ban cua quan tri vien dung khi tao; su co giu dung phien ban nay du kich ban sau do duoc sua.</summary>
        public long? MaKichBan { get; set; }
        /// <summary>Nhan quan tri vien gan khi ra soat (hoc tu ca that).</summary>
        public string? NhanRaSoat { get; set; }
        public DateTime? ThoiDiemRaSoat { get; set; }
        public long? MaNguoiRaSoat { get; set; }
        /// <summary>Ma tra cuu cong khai cua bien ban (/xac-minh/{ma}).</summary>
        public string? MaXacMinh { get; set; }
    }

    public sealed partial class NhatKySuCo
    {
        /// <summary>SHA-256 (hex) cua dong nay noi voi ma cua dong niem phong truoc: sua mot chu la lech ca chuoi.</summary>
        public string? MaBam { get; set; }
        public int? ThuTuBam { get; set; }
    }

    /// <summary>Canh bao dien rong quan tri vien phat cho mot khu vuc va khoang ngay ("Bao so 5, Da Nang, 06-08/12").</summary>
    public sealed class CanhBaoKhuVuc
    {
        public long Id { get; set; }
        public string TieuDe { get; set; } = "";
        /// <summary>ThoiTiet, DiemDenKhongPhucVu.</summary>
        public string Loai { get; set; } = "ThoiTiet";
        public bool NguyHiem { get; set; }
        public string KhuVuc { get; set; } = "";
        public decimal? ViDo { get; set; }
        public decimal? KinhDo { get; set; }
        public int? BanKinhKm { get; set; }
        public DateOnly TuNgay { get; set; }
        public DateOnly DenNgay { get; set; }
        public string NoiDung { get; set; } = "";
        public long MaNguoiTao { get; set; }
        public DateTime ThoiDiemTao { get; set; }
        /// <summary>DangChay, DaKetThuc.</summary>
        public string TrangThai { get; set; } = "DangChay";
        public DateTime? ThoiDiemKetThuc { get; set; }
    }

    /// <summary>Kich ban xu ly do quan tri vien cau hinh. Moi lan sua la mot phien ban moi; ban cu giu nguyen cho su co da tao.</summary>
    public sealed class KichBanSuCo
    {
        public long Id { get; set; }
        /// <summary>Loai su co (ThoiTiet...) hoac tinh huong cu the (thientai, lacnhom...).</summary>
        public string Khoa { get; set; } = "";
        public int PhienBan { get; set; }
        public string TenHienThi { get; set; } = "";
        public string MucDo { get; set; } = "Gap";
        /// <summary>Chi ap dung khi dich vu lien quan thuoc loai nay (null: moi loai).</summary>
        public string? LoaiDichVu { get; set; }
        public bool ChiKhiCoDon { get; set; }
        public string BuocJson { get; set; } = "[]";
        public string? MauThongBao { get; set; }
        public string? PhuongAnMacDinh { get; set; }
        public string? GhiChu { get; set; }
        public long? MaTinhHuongNguon { get; set; }
        public bool DangDung { get; set; } = true;
        public long MaNguoiTao { get; set; }
        public DateTime ThoiDiemTao { get; set; }
    }

    /// <summary>Canh bao co so co nhieu su co trong 7 ngay (tu dong, moi co so toi da mot lan moi 7 ngay).</summary>
    public sealed class CanhBaoCoSoSuCo
    {
        public long Id { get; set; }
        public long MaNhaCungCap { get; set; }
        public int SoSuCo { get; set; }
        public DateTime ThoiDiem { get; set; }
        /// <summary>null chua xu ly, TamNgung, BoQua.</summary>
        public string? XuLy { get; set; }
        public long? MaNguoiXuLy { get; set; }
        public DateTime? ThoiDiemXuLy { get; set; }
    }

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

    public sealed class TinhHuongDieuPhoiConfiguration : IEntityTypeConfiguration<TinhHuongPhatSinh>
    {
        public void Configure(EntityTypeBuilder<TinhHuongPhatSinh> e)
        {
            e.Property(x => x.NhanRaSoat).HasColumnType("nvarchar(60)").HasMaxLength(60);
            e.Property(x => x.ThoiDiemRaSoat).HasColumnType("datetime2(0)");
            e.Property(x => x.MaXacMinh).HasColumnType("char(12)").HasMaxLength(12).IsUnicode(false).IsFixedLength();
        }
    }

    public sealed class NhatKyChuoiBamConfiguration : IEntityTypeConfiguration<NhatKySuCo>
    {
        public void Configure(EntityTypeBuilder<NhatKySuCo> e)
        {
            // Bang co trigger chi ghi them: EF khong dung OUTPUT khi cap nhat.
            e.ToTable("NhatKySuCo", t => t.HasTrigger("TR_NhatKySuCo_ChiGhiThem"));
            e.Property(x => x.MaBam).HasColumnType("char(64)").HasMaxLength(64).IsUnicode(false).IsFixedLength();
        }
    }

    public sealed class CanhBaoKhuVucConfiguration : IEntityTypeConfiguration<CanhBaoKhuVuc>
    {
        public void Configure(EntityTypeBuilder<CanhBaoKhuVuc> e)
        {
            e.ToTable("CanhBaoKhuVuc"); e.HasKey(x => x.Id);
            e.Property(x => x.TieuDe).HasColumnType("nvarchar(150)").HasMaxLength(150).IsRequired();
            e.Property(x => x.Loai).HasColumnType("varchar(24)").HasMaxLength(24).IsUnicode(false);
            e.Property(x => x.KhuVuc).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired();
            e.Property(x => x.ViDo).HasColumnType("decimal(9,6)");
            e.Property(x => x.KinhDo).HasColumnType("decimal(9,6)");
            e.Property(x => x.NoiDung).HasColumnType("nvarchar(1000)").HasMaxLength(1000).IsRequired();
            e.Property(x => x.ThoiDiemTao).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemKetThuc).HasColumnType("datetime2(0)");
            e.Property(x => x.TrangThai).HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
        }
    }

    public sealed class KichBanSuCoConfiguration : IEntityTypeConfiguration<KichBanSuCo>
    {
        public void Configure(EntityTypeBuilder<KichBanSuCo> e)
        {
            e.ToTable("KichBanSuCo"); e.HasKey(x => x.Id);
            e.Property(x => x.Khoa).HasColumnType("varchar(40)").HasMaxLength(40).IsUnicode(false);
            e.Property(x => x.TenHienThi).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired();
            e.Property(x => x.MucDo).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
            e.Property(x => x.LoaiDichVu).HasColumnType("nvarchar(40)").HasMaxLength(40);
            e.Property(x => x.BuocJson).HasColumnType("nvarchar(max)").IsRequired();
            e.Property(x => x.MauThongBao).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.PhuongAnMacDinh).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
            e.Property(x => x.GhiChu).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.ThoiDiemTao).HasColumnType("datetime2(0)");
            e.HasIndex(x => new { x.Khoa, x.PhienBan }).IsUnique();
        }
    }

    public sealed class CanhBaoCoSoSuCoConfiguration : IEntityTypeConfiguration<CanhBaoCoSoSuCo>
    {
        public void Configure(EntityTypeBuilder<CanhBaoCoSoSuCo> e)
        {
            e.ToTable("CanhBaoCoSoSuCo"); e.HasKey(x => x.Id);
            e.Property(x => x.ThoiDiem).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemXuLy).HasColumnType("datetime2(0)");
            e.Property(x => x.XuLy).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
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
