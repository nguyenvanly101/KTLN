namespace HoTroDuLich.Web.Domain;

public partial class TaiKhoan
{
    /// <summary>Thoi diem nguoi dung nhap dung ma gui toi email dang nhap.</summary>
    public DateTime? EmailXacMinhLuc { get; set; }
    /// <summary>Thoi diem nguoi dung nhap dung ma SMS gui toi SoDienThoai hien tai. Doi so thi tro ve null.</summary>
    public DateTime? SoDienThoaiXacMinhLuc { get; set; }
    /// <summary>Tai khoan dang ky moi: phai xac minh email hoac so dien thoai truoc khi dung cac chuc nang khac.</summary>
    public bool PhaiXacMinhLienHe { get; set; }
    /// <summary>Con bi chan cho toi khi xac minh duoc it nhat mot lien he.</summary>
    public bool ChuaXacMinhLienHe => PhaiXacMinhLienHe && EmailXacMinhLuc == null && SoDienThoaiXacMinhLuc == null;
}

/// <summary>Ma xac minh 6 so da gui. Chi luu ban bam (SHA-256 kem Id tai khoan va dia chi), khong luu ma goc.</summary>
public class MaXacMinh
{
    public long Id { get; set; }
    public long MaTaiKhoan { get; set; }
    public string Kenh { get; set; } = "Email";
    public string DiaChi { get; set; } = "";
    public string MaBam { get; set; } = "";
    public DateTime HetHan { get; set; }
    public byte SoLanSai { get; set; }
    public bool DaDung { get; set; }
    public DateTime TaoLuc { get; set; }
}
