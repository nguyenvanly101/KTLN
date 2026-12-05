using HoTroDuLich.Web.Domain;

namespace HoTroDuLich.Web.Models;

public sealed record TripTask(string Title, string Description, string Url, string Action, bool Attention = false);
public sealed record TripLocation(string Query, bool HasAddress, decimal? Lat = null, decimal? Lng = null);
public sealed record TripWorkspace(
    KeHoachChuyenDi Plan,
    List<HoatDongLichTrinh> Activities,
    List<YeuCauDatDichVu> Bookings,
    Dictionary<long, string> ServiceNames,
    Dictionary<long, TripLocation> Locations,
    HashSet<long> RequestableServices,
    List<TinhHuongPhatSinh> Incidents,
    List<TripTask> Tasks, int PreparationCount=0, int PreparationDone=0, decimal ActualSpent=0,
    Dictionary<long, string>? Bookers=null)
{
    /// <summary>Don do thanh vien khac dat (ma yeu cau -> ten nguoi dat): ca nhom xem duoc, chi nguoi dat mo trang don.</summary>
    public string? BookedBy(long requestId) => Bookers != null && Bookers.TryGetValue(requestId, out var n) ? n : null;
    /// <summary>Lien ket trang don, null khi don cua nguoi khac.</summary>
    public string? BookingLink(long requestId) => BookedBy(requestId) == null ? "/Bookings/Detail/" + requestId : null;
}
