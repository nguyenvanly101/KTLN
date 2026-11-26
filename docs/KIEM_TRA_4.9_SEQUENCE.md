# Kiểm tra mục 4.9 – Thiết kế chi tiết xử lý (sequence diagram)

Ngày kiểm tra: 26/11/2026. Đối chiếu ba nguồn:

- **Chương 3** – `Phân tích động - Hành Trình v5.docx` (bảng thông điệp của 20 SUC).
- **4.7** – `Chương 4 - Mục 4.7 - Thiết kế lớp.docx` (chữ ký phương thức của lớp thực thể, Bảng 4.82 Service).
- **4.9** – `Chương 4 - Mục 4.9 - Thiết kế chi tiết xử lý.docx` (bảng đặc tả unit, hàm lá) và `Chương 4 - Mục 4.9 - Sequence và lưu đồ (draw.io).drawio` (61 hình sequence).

Cách làm: trích toàn bộ nhãn thông điệp trong file draw.io, so tên và số tham số với chương 3, 4.7 và bảng hàm lá/unit; xem trực tiếp ảnh ở những chỗ nghi ngờ (UC01, UC04, UC20).

## Những phần đã đúng

- Đủ thông điệp: mọi thông điệp của chương 3 (20 SUC) đều có trong sequence. Chỗ lệch chỉ là các tham số thiết kế thêm (`maLuotGui`, `phienBan`).
- Mọi unit trong bảng đặc tả unit đều có trong sequence dưới dạng thông điệp *gửi yêu cầu* → Controller → Service, và ngược lại. Ngoại lệ duy nhất là `YeuCauDichVuService.tuKetThucQuaHan`; văn bản đã ghi rõ đây là background job.
- Các lớp đúng thứ tự Tác nhân → Browser → Controller → Service → Thực thể → Database → render View → trả HTML. Dùng alt/opt hợp lý, và mã lượt gửi (M5) cùng chuyển hướng PRG được vẽ thống nhất ở những SUC có `maLuotGui`.

---

## A. Lỗi về logic, hàm và luồng (nên sửa)

### A1. Kiểm tra quyền sở hữu (mức 3) dùng mã chưa có ở thời điểm gọi
| Hình | Thông điệp | Vấn đề |
|---|---|---|
| 4.48 UC03 – NCC | 17: `kiemTraChuCoSo(maCoSo, maTaiKhoan)` | Yêu cầu chỉ có `maCauHoi`. `maCoSo` chỉ biết sau khi đọc CauHoi (thông điệp 25 `layCauHoi`). Ngoài ra kiểm tra này đặt vô điều kiện, nên chặn luôn **khách đã đi** trả lời (chương 3 ghi khách được trả lời qua HoiDapView) và chặn câu hỏi về **địa điểm** (câu hỏi đó không có cơ sở). Cần `opt [người trả lời là NCC và mục là cơ sở]`. Bảng unit `traLoi` bước 3 cũng mắc lỗi này. |
| 4.52 UC04 – NCC | 4: `kiemTraChuCoSo(maCoSo, …)` trước 8: `layChiTiet(maBaoSai)` | `maCoSo` lấy từ BaoSaiCoSo, nhưng BaoSaiCoSo được đọc sau bước kiểm tra. |
| 4.52 UC04 – NCC | 19: `kiemTraChuCoSo(maCoSo, …)` trong `xuLyBaoSaiCoSo` | Cả nhánh không đọc BaoSaiCoSo lần nào, nên không có `maCoSo`. |
| 4.135 UC18 | 126: `kiemTraThuocCoSo(maYeuCau, …)` trong `xuLyDeNghi(maDeNghi, dongY)` | Chỉ có `maDeNghi`, chưa đọc DeNghiDieuChinhDichVu để lấy `maYeuCau`. |

Hướng sửa: đọc đối tượng trước rồi mới kiểm tra. Cách khác là kiểm tra theo mã đang có, giống UC19 đã làm: `kiemTraChuCoSo(maDanhGia, maTaiKhoan)`. Theo đó dùng `kiemTraChuCoSo(maBaoSai, …)` và `kiemTraThuocCoSo(maDeNghi, …)`.

### A2. Khung alt có điều kiện lỗi nhưng không có thông điệp kiểm tra phía trước
| Hình | Vị trí | Vấn đề |
|---|---|---|
| 4.100 UC12 | nhánh hoàn tác, sau 74 `danhDau(maHoatDong, "Hoàn tác")` | Có `alt [hoạt động của ngày sau hôm nay]` nhưng thiếu `kiemTraNgayHoatDong`. Hơn nữa "Hoàn tác" không phải giá trị của `TrangThaiHoatDong` (Chưa thực hiện, Đã thực hiện, Bỏ qua), nên lệch kiểu tham số `ketQua: TrangThaiHoatDong`. |
| 4.136 UC18 | nhánh khách không đến, 167 → 169 | Có `alt [chưa tới ngày sử dụng]` nhưng thiếu `kiemTraDenNgaySuDung`. Thứ tự cũng ngược với nhánh "Đã dùng" (4.133): kiểm tra ngày đứng **trước** `kiemTraThuocCoSo`. |
| 4.149 / 4.150 UC20 | 14 `xuLyHoSo(maHoSo, "Xác minh", phienBan)`, 61 `xuLyHoSo(…, "Từ chối", …)` | Có `alt [thiếu lý do]` nhưng thiếu `kiemTraLyDo`. Riêng nhánh *Xác minh* không bắt buộc lý do, nên khung alt này thừa. Thông điệp 30 `ghi(…, lyDo)` lại dùng `lyDo`, trong khi nhánh này không truyền tham số đó. |
| 4.124 UC17 | 65 `kiemTraChoPhanHoi(maYeuCau)` | Không có alt cho trường hợp yêu cầu không còn "Chờ phản hồi"; đi thẳng sang 66 `kiemTraPhienBan`. |

### A3. Gọi phương thức mà lớp không có
- UC04 – NCC, 27: `CoSoDichVu.kiemTraPhienBan(phienBan)`. CoSoDichVu không kế thừa `ThucTheCoPhienBan`; theo 4.7, chỉ 6 lớp sau kế thừa: KeHoachChuyenDi, HoatDongLichTrinh, YeuCauDatDichVu, DeNghiDieuChinhDichVu, NhaCungCapDichVu, HoSoXacMinhNhaCungCap. CoSoDichVu chỉ có thuộc tính `phienBanNoiDung`. Cần thêm phương thức vào Bảng 4.65, hoặc cho lớp kế thừa ThucTheCoPhienBan.

### A4. Bảng unit 4.9 lệch với sequence và 4.7
| Unit | 4.9 (bảng unit) | Sequence và 4.7 |
|---|---|---|
| `HoSoCaNhanService.layHoSo` | `layHoSo()` | `layHoSo(maTaiKhoan)` |
| `BaoCaoViPhamService.khoaTaiKhoan` | `khoaTaiKhoan(lyDo)` – thiếu tài khoản bị khóa | `khoaTaiKhoan(maTaiKhoan, lyDo)` |
| `QuanLyNhaCungCapService.xuLyHoSo` | 4 tham số `(maHoSo, ketQua, lyDo, phienBan)` | Hình 4.149, thông điệp 13–14 chỉ truyền 3: `(maHoSo, "Xác minh", phienBan)` |

### A5. Cùng một unit nhưng hai sơ đồ vẽ khác nhau – UC08 `guiTin`
- Khách (4.79): `kiemTraNoiDung` → `[nội dung trống]` `baoLoi("Cần nhập nội dung")` → … → `kiemTraBiChan` → `taoTin` → `capNhatTinCuoi` → `taoThongBao`.
- NCC (4.81): `[dữ liệu không hợp lệ]` `baoLoi(truongSai)`, **thiếu** `kiemTraBiChan` và `capNhatTinCuoi`.
- Unit `NhanTinService.chan`: bước 2 kiểm tra "người gửi thuộc ThanhVienCuocTroChuyen" rồi trả E3 *chặn trong nhóm*. Điều kiện này không khớp sequence (`kiemTraLaNhom`). Cột ngoại lệ của `chan` và `docTin` ghi C07 nhưng không có bước nào sinh ra C07.

### A6. Thứ tự kiểm tra sau khi ghi – UC16 `duyet` (4.119)
- Thông điệp 36 `capNhatTrangThaiXacMinh("Đã xác minh")` ghi trước 38 `kiemTraDangCho(maNCC)`; giả mã unit bước 7.1 → 7.2 cũng theo thứ tự này. Nên kiểm tra trước rồi mới ghi.
- 39 `taoQuyetDinh(maHoSo, "Xác minh", căn cứ)`: tham số thứ ba là "căn cứ", nhưng 4.7 ghi `taoQuyetDinh(maHoSo, ketQua, lyDo)`.

### A7. Mâu thuẫn điều kiện – UC12 `danhDau`
Giả mã unit yêu cầu "hoạt động thuộc lịch trình **hôm nay**", nhưng thông báo lỗi trên sơ đồ là "Chỉ đánh dấu hoạt động hôm nay **hoặc đã qua**", còn mã E2 là "ngày **sau** hôm nay". Cần thống nhất.

---

## B. Chữ ký phương thức lệch có hệ thống (sequence ↔ 4.7 ↔ bảng hàm lá 4.9)

### B1. Phương thức đối tượng được gọi kèm mã của chính đối tượng
4.7 khai báo đây là phương thức của đối tượng, nên không có tham số mã; sequence (chép từ chương 3) vẫn truyền mã:

| Sequence | 4.7 / hàm lá |
|---|---|
| `LuaChonDaLuu.xoa(maLuaChon)` (UC02) | `xoa()` |
| `KeHoachChuyenDi.kiemTraTrongKhoangNgay(maKeHoach, ngay)`, `kiemTraNganSach(maKeHoach)` (UC05) | `(ngay)`, `()` |
| `KeHoachChuyenDi.kiemTraChuChuyen(maKeHoach, maKhach)`, `kiemTraChuaKetThuc(maKeHoach)` (UC06) | `(maKhach)`, `()` – UC06 hình 4.66 lại gọi `kiemTraChuaKetThuc()`, tức trong cùng SUC có hai cách viết |
| `KeHoachChuyenDi.kiemTraChuChuyenVaNgay(maKeHoach, homNay)` (UC12) | `(homNay)` |
| `CoSoDichVu.kiemTraDangCongBo(maCoSo)`, `capNhatThongTin(maCoSo, giaTriMoi)` (UC04) | `()`, `(giaTriMoi)` |
| `CoSoDichVu/DichVuDuLich.capNhatVanHanh(ma, thongTin)`, `apDungBan(ma, noiDung)` (UC14–16) | `(thongTin)`, `(noiDung)` |
| `CuocTroChuyen.kiemTraBiChan(maCuoc)`, `kiemTraLaNhom(maCuoc)`, `capNhatTinCuoi(maCuoc)`, `ganNguoiChan(maCuoc, nguoiChan)` (UC08) | `()`, `()`, `()`, `(nguoiChan)` |
| `NhuCauDongHanh/DeNghiKetNoiDongHanh/TinNhan.anNoiDung(ma)`, `kiemTraConHienThi(ma)`, `TinNhan.kiemTraThuocCuoc(ma, maKhach)` (UC11) | `()`, `()`, `(maKhach)` |
| `NhaCungCapDichVu.kiemTraQuyenHoatDong(maTaiKhoan / maNCC)`, `kiemTraDangHoatDong(maNCC)` (UC03, 04, 14, 15, 19) | `()` – UC14 hình 4.107 có cả `(maNCC)` ở bước 4 lẫn `()` ở bước 21 |
| `YeuCauDatDichVu.kiemTraChoPhanHoi / kiemTraTruocNgaySuDung / kiemTraDenNgaySuDung(maYeuCau)`, `ganKeHoach(maYeuCau, maKeHoach)` (UC17, 18) | `()`, `(maKeHoach)` |
| `YeuCauDatDichVu.kiemTraPhienBan(maYeuCau, phienBan)` (UC17 bước 81, UC18 bước 34) | `(phienBan)` – UC18 bước 98 và UC17 bước 66 lại viết `(phienBan)` |
| `DichVuDuLich.kiemTraDangTiepNhan(maDichVu)` (UC17), `DanhGiaDichVu.ghiPhanHoi(maDanhGia, noiDung)` (UC19) | `()`, `(noiDung)` |

Đề xuất: chọn một quy ước rồi sửa đồng loạt. Cách gọn nhất là bỏ mã ở nhãn sequence: lifeline đã là đối tượng, và việc đọc đối tượng theo mã được thể hiện bằng thông điệp đọc phía trước. Khi đó thêm một câu vào 4.9.1: "tên thông điệp giữ theo chương 3, tham số theo chữ ký ở 4.7".

### B2. Lệch số hoặc kiểu tham số (không phải do mã đối tượng)
| Sequence | 4.7 / hàm lá |
|---|---|
| UC01 bước 81 `DiaDiemDuLich.timGanViTri(viTri)` | `timGanViTri(viTri, loaiCanTim)` |
| UC07 bước 4 `NhuCauDongHanh.timConHan(homNay)` | `timConHan(tieuChi, homNay)` (bước 17 cùng hình truyền đủ 2 tham số) |
| UC05 bước 82 `HoatDongLichTrinh.capNhat(maHoatDong, thayDoi)` | `capNhat(dsThayDoi: Ma[0..*])` – kiểu `Ma[0..*]` cho "thay đổi" cũng không hợp lý |
| UC14, UC15 `BanCapNhat.taoBan(ma, noiDung)` | `taoBan(maCoSo, noiDung, bangChung)` – thiếu `bangChung`; UC15 truyền `maDichVu` vào tham số tên `maCoSo` |
| UC14–16 `BanCapNhat.capNhatKetQua("Đã thay thế" / "Đã duyệt")` | `capNhatKetQua(ketQua, lyDo)` |
| UC17, UC18 `YeuCauDatDichVu.capNhatTrangThai("Đã xác nhận")`… | `capNhatTrangThai(trangThaiMoi, lyDo)` |
| UC20 `QuyetDinhXacMinh.taoQuyetDinh(maHoSo, "Xác minh")` | `taoQuyetDinh(maHoSo, ketQua, lyDo)` |
| Mọi SUC có M5: `X.timTheoLuotGui(maNguoiGui, maLuotGui)` | Lớp cơ sở `ThucTheCoLuotGui.timTheoLuotGui()` (Bảng 4.7.5) – không có tham số |
| `kiemTraPhienBan(phienBan)` | Lớp cơ sở `ThucTheCoPhienBan.kiemTraPhienBan()` – không có tham số; YeuCauDatDichVu lại có `(phienBan)` |

### B3. Hàm có trong sequence và 4.7 nhưng thiếu dòng trong bảng hàm lá 4.9
Mục 4.9.1 viết "hàm lá là phương thức của lớp thực thể và hàm riêng của Service", nhưng các hàm sau không có dòng đặc tả:
- `CoSoDichVu.kiemTraChuCoSo`, `DichVuDuLich.kiemTraChuCoSo`, `DanhGiaDichVu.kiemTraChuCoSo` (UC03, 04, 14, 15, 19)
- `YeuCauDatDichVu.kiemTraThuocCoSo` (UC18); `HoSoNguoiDung.kiemTraChuHoSo` (UC10); `QuyetDinhQuyenHoatDong.kiemTraChuHoSoXacMinh` (UC20)
- `demGuiGanDay` của BaoSaiCoSo, TinNhan, BaoCaoViPham, HoSoXacMinhNhaCungCap
- `NhatKyAnToan.ghi` (UC11, 16, 17, 18, 19, 20)
- `timTheoLuotGui`, `kiemTraPhienBan` của lớp cơ sở (chỉ BaoSaiCoSo có dòng riêng)
- Hàm riêng của Service: `HoSoCaNhanService.ghiTepVaoKhoTep`, `QuanLyNhaCungCapService.ghiTepVaoKhoTep`

---

## C. Quy ước ở 4.9.1 không khớp với hình

1. 4.9.1 viết các bước bổ sung "đánh số a, b… sau thông điệp của chương 3", nhưng **không hình nào dùng a, b**: mọi hình đánh số nguyên liên tục. Sửa câu chữ hoặc sửa hình.
2. 4.9.1 viết "Thao tác tạo dữ liệu từ biểu mẫu kết thúc bằng chuyển hướng tới trang kết quả (M5)", nhưng các thao tác sau **không** chuyển hướng: UC02 `luuLuaChon`, `luuTuyen`; UC03 `guiCauHoi`, `dangKinhNghiem`; UC05 `taoKeHoach`; UC07 `dangNhuCau`, `guiBinhLuan`; UC09 `guiLoiMoi`; UC14 `guiCoSo`, `dangTin`; UC15 `guiDichVu`. Nên đổi câu thành "…của 11 lớp có mã lượt gửi (ThucTheCoLuotGui)" cho khớp với hình.
3. 4.9.1 viết "chỉ vẽ Database ở bước đọc dữ liệu cần hiển thị", nhưng UC20 `xemAnhHuong` (các thông điệp đếm 4–6, kết quả được hiển thị qua `hienThiAnhHuong`) lại không vẽ "đọc dữ liệu".

---

## D. Kiểm soát truy cập (nên xem lại, liên quan 4.5)

1. **Mã người dùng hiện tại bị truyền từ Browser**, trái với 4.5 (danh tính lấy từ phiên): UC06 `roiChuyenDi(maKeHoach, maKhach)`; UC07 `layBaiConHan(nguoiXem)`; UC08 `moCuocTroChuyen(nguoiGui, …)`, `docTin(maCuoc, nguoiDoc)`, `chan(maCuoc, nguoiChan)`; UC09 `guiLoiMoi(nguoiGui, …)`, `layLoiMoiDen(nguoiNhan)`; UC10 `layHoSo(maTaiKhoan)`; UC18 `layYeuCau(maNCC, …)`; UC19 `layDichVuChoDanhGia(maKhach)`. Nên bỏ tham số này khỏi thông điệp *gửi yêu cầu*; Controller lấy nó từ phiên.
2. **Không có kiểm tra mức 3**, cả trên sơ đồ lẫn trong giả mã, ở các thao tác nhận mã đối tượng từ người dùng: UC05 `themHoatDong`, `luuChuanBi`, `chapNhan`, `taoChiaSe`, `suaHoatDong` (không kiểm tra kế hoạch thuộc khách); UC06 `moiThanhVien` (chỉ kiểm tra ở `moMoi`, không kiểm tra lại ở yêu cầu ghi), `phanHoiLoiMoi`, `ghiKhoanChiChung` (chỉ kiểm tra người trả và người chia, không kiểm tra người gửi); UC08 `guiTin`, `docTin` (không kiểm tra là thành viên cuộc trò chuyện); UC12 `danhDau`, `ghiKhoanChi`; UC17 `capNhatYeuCau`, `phanHoiDeXuat`, `deNghiDieuChinh`, `huy`. 4.5.3 có câu "truy vấn luôn lọc theo tài khoản hiện tại", nhưng giả mã đọc `KeHoachChuyenDi(maKeHoach)` mà không lọc theo khách. Cần thêm thông điệp kiểm tra, hoặc ghi rõ điều kiện lọc trong giả mã.
3. UC14 `dangTin` không kiểm tra quyền hoạt động (C04), nên nhà cung cấp bị đình chỉ vẫn đăng tin được.

---

## E. Lỗi nhỏ

- UC06 hình 4.65: hai khung alt liền nhau (sau `kiemTraChuaKetThuc` và `kiemTraDaMoi`) dùng cùng một điều kiện "[kế hoạch đã kết thúc, đã là thành viên hoặc đã được mời]". Mỗi khung nên ghi đúng điều kiện của bước kiểm tra trước nó.
- UC11 hình 4.94: nhánh tin nhắn dùng `kiemTraThuocCuoc` nhưng điều kiện ghi "[nội dung không còn hoặc của chính khách]".
- UC17 hình 4.125 và UC18 hình 4.132: một lần `kiemTraPhienBan` dẫn ra hai điều kiện ("đề xuất / yêu cầu đã thay đổi" và "phiên bản đã thay đổi") mà không rõ hai điều kiện khác nhau ở đâu.
- UC01: gọi `DanhGiaDichVu.layDanhGiaHienThi(ma)` cho cả **địa điểm** và **cơ sở**, trong khi đánh giá chỉ gắn với dịch vụ. Giả mã cũng ghi "DanhGiaDichVu của dịch vụ".
- UC04: cột ngoại lệ của `xemBaoSaiCoSo` ghi C04, C05 nhưng không bước nào sinh ra hai mã này.
- 4.7 / hàm lá: `DiaDiemDuLich.timTheoTieuChi(...)` trả về `DiaDiemDuLich`, nên là `DiaDiemDuLich[0..*]`. `LuaChonDaLuu.kiemTraDaLuu` "trả đúng khi **chưa** lưu", tức tên hàm ngược nghĩa.
- 4.7 Bảng 4.82: hai dòng `xemBaoSaiCoSo` / `xemBaoSaiChung` và `xuLyBaoSaiCoSo` / `xuLyBaoSaiChung` có cột "Xử lý" bị gộp chung nội dung của cả hai unit, kể cả cột "5 lớp ghi".

## Thứ tự sửa đề xuất
1. Nhóm A, vì đây là lỗi logic thật sự.
2. B1 và B2: chọn quy ước tham số rồi sửa đồng loạt nhãn trong file draw.io.
3. B3: bổ sung các dòng hàm lá.
4. C: sửa câu chữ 4.9.1.
5. D: thống nhất với 4.5.
