"""Activity của QaService.Report – mã thật trong src/HoTroDuLich.Web/Services/QaService.cs (dòng 164–180).
Mỗi câu lệnh, mỗi Require/if của mã là một bước; Require không thỏa ném BusinessException (mã HTTP ghi kèm)."""
import sys
from activity import A, R, If, to_png, to_text
from layout_v3 import build
ST = [
    If('người dùng đã đăng nhập với vai trò khách du lịch', 'không phải khách du lịch', [
        If('luotGui có giá trị', 'luotGui rỗng', [
            A('Tìm BaoSaiCoSo của người dùng có MaLuotGui = luotGui (TimLuotGuiAsync)'),
            If('chưa có báo sai của lượt gửi này', 'đã có báo sai của lượt gửi này', [], [R('Kết thúc, không ghi thêm (đã nhận lượt gửi)')]),
        ], []),
        If('field thuộc danh sách WrongFields', 'field ngoài danh sách', [
            A('detail ← detail đã bỏ khoảng trắng hai đầu (rỗng nếu null)'),
            If('độ dài detail từ 1 đến 2000 ký tự', 'độ dài detail ngoài 1–2000', [
                A('branch ← CoSoDichVu có Id = branchId, Status = “Approved”, PublishedVersion khác rỗng'),
                If('tìm thấy branch', 'không tìm thấy branch', [
                    A('daBao ← có BaoSaiCoSo của người dùng cho cơ sở branchId, mục field, Status = “Open”'),
                    If('daBao = sai', 'daBao = đúng', [
                        A('since ← giờ hiện tại − 1 giờ'),
                        A('soLan ← số BaoSaiCoSo của người dùng có CreatedAt > since'),
                        If('soLan < 10', 'soLan ≥ 10', [
                            A('Mở giao dịch (Execute)'),
                            A('Thêm BaoSaiCoSo (BranchId, ReporterId, Field, Detail, CreatedAt, MaLuotGui)'),
                            A('owner ← NhaCungCapDichVu có MaNhaCungCap = branch.ProviderId'),
                            A('Tạo ThongBao cho owner.MaTaiKhoan: “Có khách báo thông tin chưa đúng ở …”'),
                            A('Ghi giao dịch vào CSDL'),
                        ], [R('Trả lỗi 429: “Bạn báo quá nhiều trong một giờ.”')]),
                    ], [R('Trả lỗi 409: “Bạn đã báo mục này, nhà cung cấp đang xem xét.”')]),
                ], [R('Trả lỗi 404: “Cơ sở không còn được công bố.”')]),
            ], [R('Trả lỗi 422: “Mô tả từ 1 đến 2000 ký tự.”')]),
        ], [R('Trả lỗi 422: “Chọn thông tin chưa đúng.”')]),
    ], [R('Trả lỗi 403: “Bạn không có quyền thực hiện thao tác này.”')]),
]
g = build('QaService.Report(branchId: long, field: string?, detail: string?, luotGui: Guid?): Task', ST)
print(to_png(g, sys.argv[1]))
print('\n'.join(to_text(ST)))
