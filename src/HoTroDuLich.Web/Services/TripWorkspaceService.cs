using HoTroDuLich.Web.Data;
using HoTroDuLich.Web.Domain;
using HoTroDuLich.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace HoTroDuLich.Web.Services;

// Journey composition is an extension of the FullText components, not a second booking workflow.
public sealed class TripWorkspaceService(AppDbContext db, TravelService travel, PlanCheckService checks)
{
    public async Task<TripWorkspace?> Open(long id)
    {
        if (!await db.KeHoachChuyenDi.AnyAsync(x => x.MaKeHoach == id)) { travel.RoleRequired(TravelService.Traveler); return null; }
        var plan = await travel.SharedPlan(id);
        var activities = await travel.Activities(id);
        // Chuyen di chung: ca nhom thay moi don da gan vao chuyen (ai dat cung vay), chi nguoi dat mo va thao tac duoc don cua minh.
        var bookings = await db.YeuCauDatDichVu.AsNoTracking()
            .Where(x => x.MaKeHoach == id)
            .OrderByDescending(x => x.ThoiDiemGui).ThenByDescending(x => x.MaYeuCau).ToListAsync();
        var others = bookings.Where(x => x.MaTaiKhoan != travel.UserId).ToList();
        var bookerNames = others.Count == 0 ? new Dictionary<long, string>() : await db.HoSoNguoiDung.AsNoTracking().Where(x => others.Select(o => o.MaTaiKhoan).Contains(x.MaTaiKhoan)).ToDictionaryAsync(x => x.MaTaiKhoan, x => x.TenHienThi);
        var bookers = others.ToDictionary(x => x.MaYeuCau, x => bookerNames.GetValueOrDefault(x.MaTaiKhoan, "Thành viên khác"));
        var serviceIds = bookings.Select(x => x.MaDichVu).Distinct().ToList();
        var names = await db.DichVuDuLich.Where(x => serviceIds.Contains(x.MaDichVu))
            .ToDictionaryAsync(x => x.MaDichVu, x => x.TenDichVu);
        // Su co cua chuyen: moi nguoi trong chuyen deu thay va theo doi (nguoi gap su co co the la thanh vien, khong phai chu chuyen).
        var incidents = await db.TinhHuongPhatSinh.AsNoTracking().Where(x => x.MaKeHoach == id).OrderByDescending(x => x.ThoiDiemGhiNhan).ThenByDescending(x => x.MaTinhHuong).ToListAsync();
        var tasks = new List<TripTask>();
        foreach (var booking in bookings.Where(x => x.TrangThai == TrangThaiYeuCau.DeXuatKhac && x.MaTaiKhoan == travel.UserId))
            tasks.Add(new("Có điều kiện dịch vụ cần bạn xem lại", names[booking.MaDichVu],
                "/Bookings/Detail/" + booking.MaYeuCau, "Xem đề xuất", true));
        foreach (var incident in incidents.Where(x => x.TrangThaiXuLy is not (TrangThaiXuLyTinhHuong.DaGiaiQuyet or TrangThaiXuLyTinhHuong.DungXuLy)))
            tasks.Add(new("Tình huống cần xử lý", DanhMuc.Ten(incident.LoaiTinhHuong),
                "/Support/Detail/" + incident.MaTinhHuong, "Tiếp tục xử lý", true));
        // Don da xac nhan cua minh ma dich vu bi ngung cong bo hoac co so bi dinh chi/thu hoi: nhac lien he xac nhan lai.
        var mineLive = bookings.Where(x => x.MaTaiKhoan == travel.UserId && x.TrangThai == TrangThaiYeuCau.DaXacNhan && PlanRules.LastDay(x) >= TravelService.Today).Select(x => x.MaDichVu).Distinct().ToList();
        if (mineLive.Count > 0)
        {
            var risky = await (from sv in db.DichVuDuLich.AsNoTracking() join pr in db.NhaCungCapDichVu.AsNoTracking() on sv.MaNhaCungCap equals pr.MaNhaCungCap
                               where mineLive.Contains(sv.MaDichVu) && (sv.TrangThaiCongBo != TrangThaiCongBo.DaDuyet || pr.TrangThaiQuyenHoatDong != TrangThaiQuyenHoatDong.DangHoatDong)
                               select sv.MaDichVu).ToListAsync();
            foreach (var b in bookings.Where(x => x.MaTaiKhoan == travel.UserId && x.TrangThai == TrangThaiYeuCau.DaXacNhan && risky.Contains(x.MaDichVu) && PlanRules.LastDay(x) >= TravelService.Today))
                tasks.Add(new("Dịch vụ đã đặt đang có vấn đề", $"“{names[b.MaDichVu]}” ({b.NgayBatDau:dd/MM}) đã ngừng công bố hoặc cơ sở đang bị đình chỉ. Nhắn cơ sở xác nhận lại hoặc tìm phương án khác.", "/Bookings/Detail/" + b.MaYeuCau, "Xem đơn", true));
        }
        // Kiem tra lich theo thuc te (PlanCheckService): don ngoai ngay di, chong gio theo thoi luong + di chuyen, gio dong cua, dem chua co cho o, vuot ngan sach.
        var issues = await checks.Issues(plan, activities);
        foreach (var issue in issues.Where(x => x.Code == "BookingOutside" && !bookers.ContainsKey(x.BookingId ?? 0)))
            tasks.Add(new("Ngày dịch vụ nằm ngoài chuyến đi", issue.Text, "/Bookings/Detail/" + issue.BookingId, "Kiểm tra ngày", true));
        if (activities.Count == 0)
            tasks.Add(new("Thêm điểm dừng đầu tiên", "Chọn một nơi muốn đến hoặc tự thêm hoạt động.",
                "/Plans/Activity/" + id, "Thêm hoạt động"));
        void Group(string code, string title, string url, string action)
        {
            var hit = issues.Where(x => x.Code == code).ToList();
            if (hit.Count > 0) tasks.Add(new(title + (hit.Count > 1 ? " (" + hit.Count + ")" : ""), hit[0].Text + (hit.Count > 1 ? " …" : ""), url, action, true));
        }
        Group("Overlap", "Có hoạt động chồng giờ", "#itinerary", "Xem lịch trình");
        Group("Closed", "Hoạt động rơi vào giờ đóng cửa", "#itinerary", "Xem lịch trình");
        Group("TravelTight", "Không kịp di chuyển giữa hai điểm", "#itinerary", "Xem lịch trình");
        Group("NoStay", "Có đêm chưa có chỗ ở", "#trip-budget", "Thêm chỗ ở");
        var overBudget = issues.FirstOrDefault(x => x.Code == "OverBudget");
        if (overBudget != null)
            tasks.Add(new("Dự trù đang vượt ngân sách", overBudget.Text + " Tạm tính gồm giá của dịch vụ đã đặt.", "#trip-budget", "Xem ngân sách", true));
        if (activities.Count > 0 && plan.TrangThai == TrangThaiKeHoach.Nhap)
            tasks.Add(new("Lịch trình đang là bản nháp", "Kiểm tra các hoạt động rồi xác nhận khi bạn sẵn sàng.", "#plan-decision", "Kiểm tra lịch trình"));
        var activityServices = activities.Where(x => x.MaDichVu != null).Select(x => x.MaDichVu!.Value).Distinct().ToList();
        var requestable = await travel.PublicServices().Where(x => activityServices.Contains(x.MaDichVu)
            && x.TrangThaiTiepNhan == TrangThaiTiepNhan.TiepNhan
            && db.NhaCungCapDichVu.Any(p => p.MaNhaCungCap == x.MaNhaCungCap && p.TrangThaiQuyenHoatDong == TrangThaiQuyenHoatDong.DangHoatDong))
            .Select(x => x.MaDichVu).ToListAsync();
        var preparation=await db.MucChuanBi.Where(x=>x.MaKeHoach==id).ToListAsync();
        var spent=await db.KhoanChiChuyenDi.Where(x=>x.MaKeHoach==id).SumAsync(x=>x.SoTien);
        var overdue=preparation.Count(x=>!x.DaHoanThanh&&x.HanHoanThanh<TravelService.Today);
        if(overdue>0)tasks.Insert(0,new("Có việc chuẩn bị đã quá hạn",overdue+" việc cần bạn kiểm tra.","/Preparation?planId="+id,"Xem danh sách",true));
        if(plan.NganSachDuKien is decimal limit&&spent>limit)tasks.Insert(0,new("Thực chi đã vượt ngân sách",Ui.ActualMoney(spent-limit)+" vượt ngân sách đặt ra.","/Expenses?planId="+id,"Xem khoản chi",true));
        return new(plan, activities, bookings, names, await Locations(activities), requestable.ToHashSet(), incidents, tasks, preparation.Count, preparation.Count(x=>x.DaHoanThanh),spent, bookers);
    }

    private async Task<Dictionary<long, TripLocation>> Locations(List<HoatDongLichTrinh> activities)
    {
        var placeIds = activities.Where(x => x.MaDiaDiem != null).Select(x => x.MaDiaDiem!.Value).ToList();
        var serviceIds = activities.Where(x => x.MaDichVu != null).Select(x => x.MaDichVu!.Value).ToList();
        var services = await travel.PublicServices().Where(x => serviceIds.Contains(x.MaDichVu)).ToListAsync();
        placeIds.AddRange(services.Where(x => x.MaDiaDiem != null).Select(x => x.MaDiaDiem!.Value));
        var places = await db.DiaDiemDuLich.Where(x => placeIds.Contains(x.MaDiaDiem) && x.DangHienThi).ToDictionaryAsync(x => x.MaDiaDiem);
        var result = new Dictionary<long, TripLocation>();
        // Toa do chung voi lo trinh: co so cua dich vu, dia diem, hoac diem lay tu ban do (quan an, khach san tu Goong).
        var points = await new PlanCheckService(db).Coords(activities);
        foreach (var activity in activities)
        {
            if (points.TryGetValue(activity.MaHoatDong, out var pt))
            {
                result[activity.MaHoatDong] = new(FormattableString.Invariant($"{pt.Lat},{pt.Lng}"), true, (decimal)pt.Lat, (decimal)pt.Lng);
                continue;
            }
            var service = services.FirstOrDefault(x => x.MaDichVu == activity.MaDichVu);
            var placeId = activity.MaDiaDiem ?? service?.MaDiaDiem;
            if (placeId is long key && places.TryGetValue(key, out var place))
                result[activity.MaHoatDong] = place.ViDo is decimal vd && place.KinhDo is decimal kd
                    ? new(FormattableString.Invariant($"{vd},{kd}"), true, vd, kd) // có tọa độ: chỉ đường đúng điểm
                    : new(Ui.PlaceQuery(place), !string.IsNullOrWhiteSpace(place.DiaChi));
            else if (service != null)
                result[activity.MaHoatDong] = !string.IsNullOrWhiteSpace(service.DiaChiPhucVu) ? new(service.DiaChiPhucVu+", "+service.KhuVucPhucVu+", Việt Nam",true) : new(service.KhuVucPhucVu + ", Việt Nam", false);
        }
        return result;
    }

    public async Task<PlanInput> NewPlan(long? serviceId, long? placeId)
    {
        travel.RoleRequired(TravelService.Traveler);
        await ValidateSelection(serviceId, placeId);
        var input = new PlanInput { ContinueServiceId = serviceId, ContinuePlaceId = placeId };
        if (serviceId is long service)
            input.Destination = (await travel.PublicService(service)).KhuVucPhucVu;
        if (placeId is long place)
            input.Destination = (await travel.Place(place)).KhuVuc;
        if (!string.IsNullOrWhiteSpace(input.Destination)) input.Name = ("Khám phá " + input.Destination)[..Math.Min(150, input.Destination.Length + 9)];
        return input;
    }

    public async Task ValidateSelection(long? serviceId, long? placeId)
    {
        travel.Require(serviceId is null or > 0 && placeId is null or > 0 && (serviceId == null || placeId == null),
            "Vui lòng chọn một dịch vụ hoặc địa điểm hợp lệ.", 400);
        if (serviceId is long service) await travel.PublicService(service);
        if (placeId is long place) await travel.Place(place);
    }

    public static string AfterPlanSaved(long id, PlanInput input) => input.Id == 0 && (input.ContinueServiceId != null || input.ContinuePlaceId != null)
        ? "/Plans/Activity/" + id + (input.ContinueServiceId is long service ? "?serviceId=" + service : "?placeId=" + input.ContinuePlaceId)
        : "/ke-hoach/" + id;

    public async Task<BookingInput> BookingForm(long serviceId, long? planId = null, long? activityId = null)
    {
        var service = await travel.BookableService(serviceId);
        var input = new BookingInput { ServiceId = serviceId, Version = TravelService.Token(service.RowVersion), PlanId = planId };
        travel.Require(activityId == null || planId != null, "Chọn chuyến đi trước khi chọn hoạt động.", 400);
        if (planId is long id)
        {
            var plan = await travel.OwnPlan(id);
            var date = plan.NgayBatDau;
            if (activityId is long activity)
            {
                var item = await db.HoatDongLichTrinh.SingleOrDefaultAsync(x => x.MaHoatDong == activity && x.MaKeHoach == id && x.MaDichVu == serviceId)
                    ?? throw new BusinessException("Hoạt động không thuộc dịch vụ và chuyến đi đã chọn.", 404);
                date = item.Ngay;
                input.ArrivalDeparture = item.Gio?.ToString("HH:mm");
            }
            input.Start = date < TravelService.Today ? TravelService.Today : date;
            // A lodging request can span the trip; other experiences start on their activity day.
            if (DanhMuc.ChuanHoa(service.LoaiDichVu) == "LuuTru" && plan.NgayKetThuc >= input.Start)
                input.End = plan.NgayKetThuc;
        }
        return input;
    }

    public async Task AssignBooking(long id, string version, long? planId)
    {
        travel.RoleRequired(TravelService.Traveler);
        await travel.Execute(async () =>
        {
            var booking = await db.YeuCauDatDichVu.SingleOrDefaultAsync(x => x.MaYeuCau == id && x.MaTaiKhoan == travel.UserId)
                ?? throw new BusinessException("Không tìm thấy yêu cầu của bạn.", 404);
            travel.CheckVersion(booking, version);
            if (planId is long plan)
            {
                var p = await travel.OwnPlan(plan);
                // Don con hieu luc phai nam trong ngay di: gan nham chuyen thi lich va tam tinh sai.
                travel.Require(!PlanRules.Live(booking) || !PlanRules.Outside(booking, p.NgayBatDau, p.NgayKetThuc),
                    $"Yêu cầu này cho ngày {booking.NgayBatDau:dd/MM/yyyy}{(booking.NgayKetThuc is DateOnly e && e != booking.NgayBatDau ? " – " + e.ToString("dd/MM/yyyy") : "")}, nằm ngoài chuyến “{p.TenKeHoach}” ({p.NgayBatDau:dd/MM} – {p.NgayKetThuc:dd/MM}). Chọn chuyến khác hoặc đổi ngày yêu cầu trước.", 422);
            }
            var before = booking.MaKeHoach;
            booking.MaKeHoach = planId;
            travel.Audit("GanYeuCauVaoChuyenDi", "YeuCauDatDichVu", id, before?.ToString(), planId?.ToString());
        });
    }

    /// <summary>Loại địa điểm trợ giúp khẩn cấp: y tế, công an, cứu hộ.</summary>
    public static readonly string[] LoaiNoiGiup = ["Y tế", "Công an", "Cứu hộ"];
    /// <summary>Đặc tả 4.332 timNoiGiupGan: tối đa 5 địa điểm đang hiển thị có loại thuộc dsLoai, gần vị trí nhất (khoảng cách xấp xỉ trên mặt phẳng, đã hiệu chỉnh theo vĩ độ).</summary>
    public async Task<List<DiaDiemDuLich>> TimNoiGiupGanAsync(decimal viDo, decimal kinhDo, IEnumerable<string>? dsLoai = null)
    {
        var loai = (dsLoai ?? LoaiNoiGiup).ToList();
        var heSo = (decimal)Math.Cos((double)viDo * Math.PI / 180);
        var k2 = heSo * heSo;
        return await db.DiaDiemDuLich.AsNoTracking().Where(x => x.DangHienThi && x.ViDo != null && x.KinhDo != null && loai.Contains(x.LoaiDiaDiem))
            .OrderBy(x => (x.ViDo!.Value - viDo) * (x.ViDo!.Value - viDo) + k2 * (x.KinhDo!.Value - kinhDo) * (x.KinhDo!.Value - kinhDo)).ThenBy(x => x.MaDiaDiem)
            .Take(5).ToListAsync();
    }
}
