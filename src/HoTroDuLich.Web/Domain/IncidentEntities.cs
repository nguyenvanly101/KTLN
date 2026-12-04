using HoTroDuLich.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HoTroDuLich.Web.Domain
{
    /// <summary>Phan mo rong cua tinh huong phat sinh: xu ly nhu mot ho so co muc do, giai doan, nguoi phu trach va han chot (049_XuLySuCo.sql).</summary>
    public partial class TinhHuongPhatSinh
    {
        /// <summary>KhanCap (tinh mang, an toan), Gap (hong viec hom nay/ngay mai), Thuong.</summary>
        public string MucDo { get; set; } = "Gap";
        /// <summary>UngPho → KhacPhuc → ChoXacNhan → DaXong; hoac Dung.</summary>
        public string GiaiDoan { get; set; } = "KhacPhuc";
        public DateTime? ThoiDiemXayRa { get; set; }
        public decimal? ViDo { get; set; }
        public decimal? KinhDo { get; set; }
        public long? MaNguoiBao { get; set; }
        public long? MaYeuCau { get; set; }
        public long? MaNguoiPhuTrach { get; set; }
        public bool DaChuyenCap { get; set; }
        public string? LyDoChuyenCap { get; set; }
        public DateTime? ThoiDiemChuyenCap { get; set; }
        public long? MaQuanTriXuLy { get; set; }
        public string? PhanXu { get; set; }
        public string? BangChungJson { get; set; }
        public DateTime? ThoiDiemChoXacNhan { get; set; }
        public DateTime? ThoiDiemDong { get; set; }
        /// <summary>XacNhan (nguoi gap su co xac nhan da on), KhongPhanHoi (tu dong khi khach im lang, khong tinh la da giai quyet), QuanTri.</summary>
        public string? KieuDong { get; set; }
        /// <summary>Ket luan cua quan tri vien: null chua ket luan, true co so co loi, false khong co loi hoac khong du can cu.</summary>
        public bool? LoiCoSo { get; set; }
        /// <summary>Co so qua han khong thuc hien viec theo ket luan (can cu de xem xet tam dinh chi).</summary>
        public bool CoSoKhongThucHien { get; set; }
    }

    public partial class TinhHuongHoatDong
    {
        /// <summary>Giu, Doi (sang NgayMoi), Thay (bang hoat dong khac), Huy.</summary>
        public string? QuyetDinh { get; set; }
        public DateOnly? NgayMoi { get; set; }
        public string? GhiChu { get; set; }
        /// <summary>Doi hoat dong co dich vu da xac nhan: de nghi doi gui co so (don giu dieu kien cu); lich trinh chi doi khi co so chap nhan.</summary>
        public long? MaDeNghi { get; set; }
        /// <summary>null dang cho co so, ChapNhan, TuChoi (co so tu choi hoac don khong con hieu luc).</summary>
        public string? KetQuaCoSo { get; set; }
    }

    /// <summary>Yeu cau dat dich vu thay the gui khan tu mot su co: co so xac nhan dau tien nhan don, cac yeu cau con lai tu rut.</summary>
    public sealed class YeuCauThayThe
    {
        public long MaYeuCau { get; set; }
        public long MaTinhHuong { get; set; }
        public DateTime ThoiDiemGui { get; set; }
    }

    /// <summary>Mot buoc xu ly su co: ai lam, han chot, co bat buoc truoc khi dong khong.</summary>
    public sealed class BuocXuLySuCo
    {
        public long Id { get; set; }
        public long MaTinhHuong { get; set; }
        public int ThuTu { get; set; }
        public string NoiDung { get; set; } = "";
        public string? HuongDan { get; set; }
        public bool BatBuoc { get; set; }
        /// <summary>NguoiGap, DiCung, NhaCungCap, QuanTri.</summary>
        public string VaiTro { get; set; } = "NguoiGap";
        public string? HanhDong { get; set; }
        public DateTime? HanChot { get; set; }
        /// <summary>Cho, Xong, KhongCan.</summary>
        public string TrangThai { get; set; } = "Cho";
        public string? KetQua { get; set; }
        public long? MaNguoiLam { get; set; }
        public DateTime? ThoiDiemXong { get; set; }
        public bool DaNhac { get; set; }
    }

    /// <summary>Dong thoi gian cua su co: ai lam gi luc nao (co so de phan xu va lam ho so bao hiem).</summary>
    public sealed class NhatKySuCo
    {
        public long Id { get; set; }
        public long MaTinhHuong { get; set; }
        public long? MaNguoi { get; set; }
        /// <summary>NguoiGap, DiCung, NhaCungCap, QuanTri, HeThong.</summary>
        public string VaiTro { get; set; } = "HeThong";
        public string Loai { get; set; } = "GhiChu";
        public string NoiDung { get; set; } = "";
        public DateTime ThoiDiem { get; set; }
    }

    /// <summary>Nguoi than cua khach, de bao nhanh khi co su co nghiem trong.</summary>
    public sealed class LienHeKhanCap
    {
        public long MaTaiKhoan { get; set; }
        public string HoTen { get; set; } = "";
        public string? QuanHe { get; set; }
        public string SoDienThoai { get; set; } = "";
        public DateTime ThoiDiemCapNhat { get; set; }
    }
}

namespace HoTroDuLich.Web.Data.Configurations
{
    public sealed class TinhHuongXuLyConfiguration : IEntityTypeConfiguration<TinhHuongPhatSinh>
    {
        public void Configure(EntityTypeBuilder<TinhHuongPhatSinh> e)
        {
            e.Property(x => x.MucDo).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false).HasDefaultValueSql("'Gap'");
            e.Property(x => x.GiaiDoan).HasColumnType("varchar(12)").HasMaxLength(12).IsUnicode(false).HasDefaultValueSql("'KhacPhuc'");
            e.Property(x => x.ThoiDiemXayRa).HasColumnType("datetime2(0)");
            e.Property(x => x.ViDo).HasColumnType("decimal(9,6)");
            e.Property(x => x.KinhDo).HasColumnType("decimal(9,6)");
            e.Property(x => x.LyDoChuyenCap).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.ThoiDiemChuyenCap).HasColumnType("datetime2(0)");
            e.Property(x => x.PhanXu).HasColumnType("nvarchar(1000)").HasMaxLength(1000);
            e.Property(x => x.BangChungJson).HasColumnType("nvarchar(2000)").HasMaxLength(2000);
            e.Property(x => x.ThoiDiemChoXacNhan).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemDong).HasColumnType("datetime2(0)");
            e.Property(x => x.KieuDong).HasColumnType("varchar(12)").HasMaxLength(12).IsUnicode(false);
        }
    }

    public sealed class TinhHuongHoatDongQuyetDinhConfiguration : IEntityTypeConfiguration<TinhHuongHoatDong>
    {
        public void Configure(EntityTypeBuilder<TinhHuongHoatDong> e)
        {
            e.Property(x => x.QuyetDinh).HasColumnType("varchar(4)").HasMaxLength(4).IsUnicode(false);
            e.Property(x => x.NgayMoi).HasColumnType("date");
            e.Property(x => x.GhiChu).HasColumnType("nvarchar(300)").HasMaxLength(300);
            e.Property(x => x.KetQuaCoSo).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
        }
    }

    public sealed class YeuCauThayTheConfiguration : IEntityTypeConfiguration<YeuCauThayThe>
    {
        public void Configure(EntityTypeBuilder<YeuCauThayThe> e)
        {
            e.ToTable("YeuCauThayThe"); e.HasKey(x => x.MaYeuCau);
            e.Property(x => x.MaYeuCau).ValueGeneratedNever();
            e.Property(x => x.ThoiDiemGui).HasColumnType("datetime2(0)");
            e.HasIndex(x => x.MaTinhHuong, "IX_YeuCauThayThe_TinhHuong");
        }
    }

    public sealed class BuocXuLySuCoConfiguration : IEntityTypeConfiguration<BuocXuLySuCo>
    {
        public void Configure(EntityTypeBuilder<BuocXuLySuCo> e)
        {
            e.ToTable("BuocXuLySuCo"); e.HasKey(x => x.Id);
            e.Property(x => x.NoiDung).HasColumnType("nvarchar(300)").HasMaxLength(300).IsRequired();
            e.Property(x => x.HuongDan).HasColumnType("nvarchar(600)").HasMaxLength(600);
            e.Property(x => x.VaiTro).HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
            e.Property(x => x.HanhDong).HasColumnType("varchar(20)").HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.TrangThai).HasColumnType("varchar(8)").HasMaxLength(8).IsUnicode(false);
            e.Property(x => x.KetQua).HasColumnType("nvarchar(500)").HasMaxLength(500);
            e.Property(x => x.HanChot).HasColumnType("datetime2(0)");
            e.Property(x => x.ThoiDiemXong).HasColumnType("datetime2(0)");
            e.HasOne<TinhHuongPhatSinh>().WithMany().HasForeignKey(x => x.MaTinhHuong).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.MaTinhHuong, x.ThuTu }, "IX_BuocXuLySuCo_TinhHuong");
        }
    }

    public sealed class NhatKySuCoConfiguration : IEntityTypeConfiguration<NhatKySuCo>
    {
        public void Configure(EntityTypeBuilder<NhatKySuCo> e)
        {
            e.ToTable("NhatKySuCo"); e.HasKey(x => x.Id);
            e.Property(x => x.VaiTro).HasColumnType("varchar(10)").HasMaxLength(10).IsUnicode(false);
            e.Property(x => x.Loai).HasColumnType("varchar(16)").HasMaxLength(16).IsUnicode(false);
            e.Property(x => x.NoiDung).HasColumnType("nvarchar(1000)").HasMaxLength(1000).IsRequired();
            e.Property(x => x.ThoiDiem).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            e.HasOne<TinhHuongPhatSinh>().WithMany().HasForeignKey(x => x.MaTinhHuong).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => new { x.MaTinhHuong, x.Id }, "IX_NhatKySuCo_TinhHuong");
        }
    }

    public sealed class LienHeKhanCapConfiguration : IEntityTypeConfiguration<LienHeKhanCap>
    {
        public void Configure(EntityTypeBuilder<LienHeKhanCap> e)
        {
            e.ToTable("LienHeKhanCap"); e.HasKey(x => x.MaTaiKhoan);
            e.Property(x => x.MaTaiKhoan).ValueGeneratedNever();
            e.Property(x => x.HoTen).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired();
            e.Property(x => x.QuanHe).HasColumnType("nvarchar(50)").HasMaxLength(50);
            e.Property(x => x.SoDienThoai).HasColumnType("varchar(15)").HasMaxLength(15).IsUnicode(false);
            e.Property(x => x.ThoiDiemCapNhat).HasColumnType("datetime2(0)");
        }
    }
}
