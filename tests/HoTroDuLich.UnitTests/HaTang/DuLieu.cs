using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Services;

namespace HoTroDuLich.UnitTests.HaTang;

/// <summary>Dựng bản ghi tối thiểu hợp lệ cho từng bảng; mỗi giá trị chuỗi mang dấu riêng để không lẫn với dữ liệu sẵn có.</summary>
public sealed class DuLieu(AppDbContext db)
{
    public readonly string Dau = "kt" + Guid.NewGuid().ToString("N")[..10];
    int dem;
    string Moi(string tien) => $"{tien} {Dau} {++dem}";

    public TaiKhoan TaiKhoan(VaiTro vaiTro = VaiTro.KHACH_DU_LICH, TrangThaiTaiKhoan trangThai = TrangThaiTaiKhoan.HoatDong)
    {
        var a = new TaiKhoan { Email = $"{Dau}.{++dem}@kiemthu.test", MatKhauBam = "x", VaiTro = vaiTro, TrangThai = trangThai, ThoiDiemNgung = trangThai == TrangThaiTaiKhoan.DaNgung ? DateTime.UtcNow : null };
        db.Add(a);
        return a;
    }

    public NhaCungCapDichVu NhaCungCap(TrangThaiXacMinh xacMinh = TrangThaiXacMinh.DaXacMinh,
        TrangThaiQuyenHoatDong? quyen = TrangThaiQuyenHoatDong.DangHoatDong, TaiKhoan? taiKhoan = null)
    {
        // Theo CK_NhaCungCapDichVu_TrangThai: chưa xác minh → quyền NULL; thu hồi quyền đi cùng xác minh DaThuHoi.
        if (xacMinh is TrangThaiXacMinh.ChoXacMinh or TrangThaiXacMinh.CanBoSung or TrangThaiXacMinh.TuChoi) quyen = null;
        if (quyen == TrangThaiQuyenHoatDong.DaThuHoi) xacMinh = TrangThaiXacMinh.DaThuHoi;
        taiKhoan ??= TaiKhoan(VaiTro.NHA_CUNG_CAP);
        db.SaveChanges();
        var p = new NhaCungCapDichVu
        {
            MaTaiKhoan = taiKhoan.MaTaiKhoan, TenDonVi = Moi("NCC"), LoaiHinh = "Doanh nghiệp", NguoiLienHe = "Người liên hệ",
            DiaChi = "Địa chỉ", SoDienThoai = "0900000" + (dem % 1000).ToString("000"), EmailLienHe = $"lienhe.{Dau}.{dem}@kiemthu.test",
            TrangThaiXacMinh = xacMinh, TrangThaiQuyenHoatDong = quyen,
        };
        db.Add(p);
        return p;
    }

    public DiaDiemDuLich DiaDiem(string? ten = null, bool hienThi = true, string? khuVuc = null, string? moTa = null)
    {
        var d = new DiaDiemDuLich { TenDiaDiem = ten ?? Moi("Địa điểm"), LoaiDiaDiem = "Tham quan", KhuVuc = khuVuc ?? "Vùng " + Dau, MoTa = moTa, DiaChi = "Số 1", DangHienThi = hienThi };
        db.Add(d);
        return d;
    }

    public DichVuDuLich DichVu(NhaCungCapDichVu ncc, string? ten = null, TrangThaiCongBo congBo = TrangThaiCongBo.DaDuyet,
        string loai = "LuuTru", string? khuVuc = null)
    {
        db.SaveChanges();
        var s = new DichVuDuLich
        {
            MaNhaCungCap = ncc.MaNhaCungCap, TenDichVu = ten ?? Moi("Dịch vụ"), LoaiDichVu = loai, KhuVucPhucVu = khuVuc ?? "Vùng " + Dau,
            GiaThamKhao = 500000, DonViGia = "đêm", TrangThaiCongBo = congBo, TrangThaiTiepNhan = TrangThaiTiepNhan.TiepNhan, PhienBanCongBo = 1,
        };
        db.Add(s);
        return s;
    }

    public CoSoDichVu CoSo(NhaCungCapDichVu ncc, string? ten = null, string trangThai = "Approved", int? phienBan = 1,
        decimal? viDo = null, decimal? kinhDo = null)
    {
        db.SaveChanges();
        var b = new CoSoDichVu
        {
            ProviderId = ncc.MaNhaCungCap, Name = ten ?? Moi("Cơ sở"), Type = "LuuTru", Region = "Vùng " + Dau, Address = "Số 2",
            Latitude = viDo, Longitude = kinhDo, LocationSource = "Provider", Status = trangThai, PublishedVersion = phienBan,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
        };
        db.Add(b);
        return b;
    }

    public YeuCauDatDichVu YeuCau(DichVuDuLich dv, TaiKhoan khach, TrangThaiYeuCau trangThai = TrangThaiYeuCau.ChoPhanHoi, DateOnly? ngayBatDau = null, int phienBan = 1, string? lyDo = null, long? keHoach = null)
    {
        db.SaveChanges();
        var y = new YeuCauDatDichVu
        {
            MaTaiKhoan = khach.MaTaiKhoan, MaDichVu = dv.MaDichVu, NgayBatDau = ngayBatDau ?? DateOnly.FromDateTime(DateTime.Today).AddDays(30), SoNguoi = 2, SoLuong = 1,
            PhienBan = phienBan, TrangThai = trangThai, LyDo = lyDo ?? (trangThai == TrangThaiYeuCau.TuChoi ? "Lý do từ chối" : null), MaKeHoach = keHoach, GhiChu = "Ghi chú " + Dau,
            // CK_YeuCauDatDichVu_PhanHoi, CK_YeuCauDatDichVu_DeXuat
            ThoiDiemPhanHoi = trangThai == TrangThaiYeuCau.ChoPhanHoi ? null : DateTime.UtcNow.AddHours(-1),
            DieuKienDeXuat = trangThai == TrangThaiYeuCau.DeXuatKhac ? "Đổi sang phòng đôi" : null,
        };
        db.Add(y);
        return y;
    }

    public KeHoachChuyenDi KeHoach(TaiKhoan chu)
    {
        db.SaveChanges();
        var k = new KeHoachChuyenDi { MaTaiKhoan = chu.MaTaiKhoan, TenKeHoach = Moi("Chuyến"), NoiDen = "Đà Lạt", NgayBatDau = DateOnly.FromDateTime(DateTime.Today).AddDays(20), NgayKetThuc = DateOnly.FromDateTime(DateTime.Today).AddDays(25) };
        db.Add(k);
        return k;
    }

    public DanhGiaDichVu DanhGia(DichVuDuLich dv, TaiKhoan khach, string trangThai = "DaDuyet", TrangThaiYeuCau trangThaiYeuCau = TrangThaiYeuCau.HoanThanh)
    {
        db.SaveChanges();
        var y = new YeuCauDatDichVu { MaTaiKhoan = khach.MaTaiKhoan, MaDichVu = dv.MaDichVu, NgayBatDau = new DateOnly(2026, 10, 1), SoNguoi = 2, SoLuong = 1, PhienBan = 1, TrangThai = trangThaiYeuCau };
        db.Add(y);
        db.SaveChanges();
        var r = new DanhGiaDichVu { MaYeuCau = y.MaYeuCau, SoSao = 5, NoiDung = Moi("Đánh giá"), TrangThai = trangThai };
        db.Add(r);
        return r;
    }

    public CauHoi CauHoi(long donViId, TaiKhoan tacGia, bool daXoa = false)
    {
        db.SaveChanges();
        var c = new CauHoi { DonViId = donViId, AuthorId = tacGia.MaTaiKhoan, Title = Moi("Câu hỏi"), CreatedAt = DateTime.UtcNow, DeletedAt = daXoa ? DateTime.UtcNow : null };
        db.Add(c);
        return c;
    }

    public DiscoveryEntry MucTraCuu(string kind = "Place", string status = "Published", decimal? viDo = null, decimal? kinhDo = null, long? coSo = null)
    {
        var e = new DiscoveryEntry
        {
            Slug = Dau + "-" + (++dem), Kind = kind, Title = Moi("Mục"), Region = "Vùng " + Dau, Summary = "Tóm tắt", Body = "Nội dung",
            Latitude = viDo, Longitude = kinhDo, SourceName = "Kiểm thử", Status = status, BranchId = coSo, UpdatedAt = DateTime.UtcNow,
            CheckedOn = new DateOnly(2026, 11, 1), Tags = "",
        };
        db.Add(e);
        return e;
    }

    public DiscoveryExperience KinhNghiem(DiscoveryEntry muc, TaiKhoan tacGia, string status = "Published")
    {
        db.SaveChanges();
        var x = new DiscoveryExperience
        {
            EntryId = muc.Id, OwnerId = tacGia.MaTaiKhoan, Title = Moi("Kinh nghiệm"), Body = "Nội dung kinh nghiệm đủ dài để hợp lệ.", Topics = "",
            VisitedOn = new DateOnly(2026, 10, 1), Rating = 4, Status = status, SubmissionId = Guid.NewGuid(), CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
        };
        db.Add(x);
        return x;
    }
}
