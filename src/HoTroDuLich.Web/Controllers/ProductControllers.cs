using HoTroDuLich.Web.Models;
using HoTroDuLich.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HoTroDuLich.Web.Controllers;

[Authorize(Roles=TravelService.Traveler)]
public sealed class SavedController(TravelService travel,ProductService product,DiscoveryService discovery,BranchService branches):AppController(travel)
{
    public async Task<IActionResult> Index()
    {
        var fromDiscovery=await discovery.QuickSaved();ViewBag.FromDiscovery=fromDiscovery;
        ViewBag.BranchInfo=await branches.SavedInfo(fromDiscovery.Where(e=>e.BranchId!=null).Select(e=>e.BranchId!.Value).ToList());
        return View(await product.Saved());
    }
    // UC02: luu co so roi mo danh sach lua chon.
    [HttpPost] public async Task<IActionResult> AddBranch(long branchId){var added=await discovery.SaveBranch(branchId);return Done("/Saved",added?"Đã lưu cơ sở vào danh sách lựa chọn.":"Cơ sở này đã có trong danh sách lựa chọn.");}
    // Khach vang lai bam "Luu lua chon" -> dang nhap -> quay ve day: luu ngay roi mo danh sach (luu lai mot muc da co thi khong doi gi).
    [HttpGet("/Saved/SauDangNhap")] public async Task<IActionResult> AfterLogin(long? coSo,long? dichVu,long? diaDiem)
    {
        if(coSo is long b){var added=await discovery.SaveBranch(b);TempData["Success"]=added?"Đã lưu cơ sở vào danh sách lựa chọn.":"Cơ sở này đã có trong danh sách lựa chọn.";}
        else if(dichVu!=null||diaDiem!=null){await product.Save(new SavedInput{ServiceId=dichVu,PlaceId=diaDiem});TempData["Success"]="Đã lưu lựa chọn của bạn.";}
        return Redirect("/Saved");
    }
    [HttpPost] public async Task<IActionResult> RemoveEntry(CommandInput input){await discovery.QuickRemove(input.Id);return Done("/Saved","Đã bỏ khỏi danh sách đã lưu.");}
    [HttpPost] public async Task<IActionResult> Add(SavedInput input){await product.Save(input);return Done(Url.IsLocalUrl(input.ReturnUrl)?input.ReturnUrl!:"/Saved","Đã lưu lựa chọn của bạn.");}
    [HttpPost] public async Task<IActionResult> Remove(CommandInput input){await product.RemoveSaved(input.Id);return Done("/Saved","Đã bỏ mục khỏi danh sách lưu.");}
    [HttpGet] public async Task<IActionResult> Compare(long[] ids){var rows=await product.Compare(ids);if(rows.Count<2){TempData["Success"]="Chỉ so sánh dịch vụ bạn đã lưu và còn được công bố.";return RedirectToAction("Index");}return View(rows);}
}
[Authorize(Roles=TravelService.Traveler)]
[SucAuthorize(SucAccess.TripPlan)]
public sealed class PreparationController(TravelService travel,ProductService product):AppController(travel)
{
    public async Task<IActionResult> Index(long planId,long edit=0){var model=await product.Preparation(planId);if(edit>0){var item=model.Items.SingleOrDefault(x=>x.MaMuc==edit)??throw new BusinessException("Không tìm thấy công việc.",404);model=model with{Input=new(){Id=item.MaMuc,PlanId=planId,Version=TravelService.Token(item.RowVersion),Title=item.NoiDung,Category=item.Nhom,Due=item.HanHoanThanh,Remind=item.NhacHan}};}return View(model);}
    [HttpPost] public async Task<IActionResult> Save(ChecklistInput input){await product.SavePreparation(input);return Done("/Preparation?planId="+input.PlanId);}
    [HttpPost] public async Task<IActionResult> Action(long planId,CommandInput input){await product.PreparationAction(planId,input);return Done("/Preparation?planId="+planId);}
    [HttpPost] public async Task<IActionResult> Defaults(long planId){await product.AddPreparationDefaults(planId);return Done("/Preparation?planId="+planId,"Đã thêm những việc gợi ý còn thiếu.");}
}
[Authorize(Roles=TravelService.Traveler)]
[SucAuthorize(SucAccess.TripPlan)]
public sealed class ExpensesController(TravelService travel,ProductService product):AppController(travel)
{
    public async Task<IActionResult> Index(long planId,long edit=0){var model=await product.Expenses(planId);if(edit>0){var item=model.Items.SingleOrDefault(x=>x.MaKhoanChi==edit)??throw new BusinessException("Không tìm thấy khoản chi.",404);model=model with{Input=new(){Id=item.MaKhoanChi,PlanId=planId,Version=TravelService.Token(item.RowVersion),SubmissionId=item.MaLuotGhi,Title=item.NoiDung,Category=item.LoaiChi,Amount=item.SoTien,SpentOn=item.NgayChi,Notes=item.GhiChu}};}return View(model);}
    [HttpPost] public async Task<IActionResult> Save(ExpenseInput input){await product.SaveExpense(input);return Done("/Expenses?planId="+input.PlanId,"Đã ghi khoản chi thực tế.");}
    [HttpPost] public async Task<IActionResult> Delete(long planId,CommandInput input){await product.DeleteExpense(planId,input);return Done("/Expenses?planId="+planId,"Đã xóa khoản chi.");}
}
