# Chạy test và in kết quả dễ đọc: có tiêu đề "Hàm kiểm thử", mỗi ca cách nhau một dòng trống, không dùng màu.
# Đặt file này trong thư mục tests\HoTroDuLich.Tests rồi chạy:
#   powershell -ExecutionPolicy Bypass -File .\chay-ket-qua.ps1 -Ma U01          (một unit)
#   powershell -ExecutionPolicy Bypass -File .\chay-ket-qua.ps1 -Ma IT_PLN       (một nhóm tích hợp)
#   powershell -ExecutionPolicy Bypass -File .\chay-ket-qua.ps1 -Ma IT_PLN_011   (một ca, kèm từng bước)
#   powershell -ExecutionPolicy Bypass -File .\chay-ket-qua.ps1 -Unit            (chỉ unit U01-U11)
#   powershell -ExecutionPolicy Bypass -File .\chay-ket-qua.ps1 -TichHop         (chỉ tích hợp IT_)
#   powershell -ExecutionPolicy Bypass -File .\chay-ket-qua.ps1 -Tat             (tất cả)
#   thêm -Xuat để ghi ket-qua-unit.csv (dán vào Excel unit) và ket-qua-tich-hop.csv (dán vào Excel tích hợp), sheet DU LIEU CHAY ô A2
param(
    [string]$Ma = "",
    [switch]$Tat,
    [switch]$Unit,
    [switch]$TichHop,
    [switch]$Xuat
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$tenHam = @{
    "U01"    = "PlanInput.Validate  (kiểm tra ngày bắt đầu, ngày kết thúc của kế hoạch)"
    "U02"    = "RegisterInput.Validate  (kiểm tra thông tin đăng ký)"
    "U03"    = "NghiepVuService.NormalizePhone  (sơ đồ: capNhatSoDienThoai)"
    "U04"    = "NghiepVuService.ValidPassword  (sơ đồ: capNhat(hoSo))"
    "U05"    = "TextClean.Name  (sơ đồ: kiemTraBatBuoc)"
    "U06"    = "DanhMuc.ChuanHoa  (sơ đồ: kiemTraTieuChi)"
    "U07"    = "QuickEntry.SlotTime  (sơ đồ: taoHoatDong, nhãn buổi)"
    "U08"    = "QuickEntry.Parse  (sơ đồ: taoHoatDong, phân tích câu nhập)"
    "U09"    = "CompanionBudgetBinder.BindModelAsync  (sơ đồ: kiemTraHopLe(nhuCau))"
    "U10"    = "ExpenseAmountBinder.BindModelAsync  (sơ đồ: taoKhoanChi)"
    "U11"    = "Ràng buộc thuộc tính trong Models/Inputs.cs  (sơ đồ: kiemTraHopLe(thongTin))"
    "IT_ACC" = "Nhóm tích hợp: Tài khoản và hồ sơ  (DangKyService, DangNhapService, HoSoNguoiDungService)"
    "IT_PLN" = "Nhóm tích hợp: Lập kế hoạch chuyến đi  (LapKeHoachService)"
    "IT_DV"  = "Nhóm tích hợp: Đặt dịch vụ  (DatDichVuService)"
    "IT_DH"  = "Nhóm tích hợp: Tìm bạn đồng hành  (CongBoNhuCauService, KetNoiDongHanhService)"
}

if ($Unit) { $loc = "DisplayName~U0|DisplayName~U1"; $Ma = "tất cả unit" }
elseif ($TichHop) { $loc = "DisplayName~IT_"; $Ma = "tất cả tích hợp" }
elseif ($Tat -or $Ma -eq "") { $loc = "DisplayName~U0|DisplayName~U1|DisplayName~IT_" }
else { $loc = "DisplayName~$Ma" }

Write-Host ""
Write-Host "Đang chạy test ($Ma) ... lần đầu có thể chậm vì phải tạo cơ sở dữ liệu."

$thuMuc = Join-Path ([System.IO.Path]::GetTempPath()) ("kq_" + [guid]::NewGuid().ToString("N"))
dotnet test --filter $loc --nologo --verbosity quiet --logger "trx;LogFileName=kq.trx" --results-directory $thuMuc 2>&1 | Out-Null
$trx = Join-Path $thuMuc "kq.trx"

if (-not (Test-Path $trx)) {
    Write-Host "Không đọc được kết quả. Hãy chạy lại bằng: dotnet test --filter `"$loc`" để xem lỗi biên dịch."
    return
}

[xml]$x = Get-Content $trx -Raw -Encoding UTF8
$ketQua = @($x.TestRun.Results.UnitTestResult)

function Khoa($ten) {
    if ($ten -match '(IT_[A-Z]+)_\d+') { return $Matches[1] }
    if ($ten -match '(U\d+)-\d+') { return $Matches[1] }
    return "KHAC"
}
function MaCa($ten) {
    if ($ten -match '(IT_[A-Z]+_\d+|U\d+-\d+)') { return $Matches[1] }
    return ""
}
function MoTa($ten, $ma) {
    # Ca viết bằng [Fact]: tên có dạng "U01-03 mô tả → kết quả". Ca viết bằng [Theory]: lấy dieuKien trong tham số.
    if ($ten -match 'dieuKien: "([^"]*)"') { return $Matches[1] }
    if ($ten -match '^(IT_[A-Z]+_\d+|U\d+-\d+)\s+(.*)$') { return $Matches[2] }
    return $ten
}

$vach = ('=' * 90)
$sap = $ketQua | Sort-Object { (Khoa $_.testName) }, { (MaCa $_.testName) }

$khoaTruoc = ""
$dat = 0; $hong = 0
$bang = @()
foreach ($r in $sap) {
    $ten = $r.testName
    $khoa = Khoa $ten
    if ($khoa -ne $khoaTruoc) {
        Write-Host ""
        Write-Host $vach
        $h = $tenHam[$khoa]
        if ($null -eq $h) { $h = $khoa }
        if ($khoa -like "IT_*") { Write-Host " $h" } else { Write-Host " HÀM KIỂM THỬ ($khoa): $h" }
        Write-Host $vach
        $khoaTruoc = $khoa
    }
    $ma = MaCa $ten
    $moTa = MoTa $ten $ma
    $giay = ([TimeSpan]::Parse($r.duration)).TotalSeconds
    Write-Host ""
    if ($r.outcome -eq "Passed") { $nhan = "PASS"; $dat++ } elseif ($r.outcome -eq "Failed") { $nhan = "FAIL"; $hong++ } else { $nhan = "SKIP" }
    Write-Host (" [{0}] {1}" -f $nhan, $ma)
    if ($moTa -match '^(.*?)\s*→\s*(.*)$') {
        Write-Host ("        Tình huống  : " + $Matches[1])
        Write-Host ("        Mong đợi    : " + $Matches[2])
    } else {
        Write-Host ("        Tình huống  : " + $moTa)
    }
    $thucTe = ""
    $log = $r.Output.StdOut
    if ($log) {
        foreach ($b in ($log -split "`r?`n")) {
            if ($b.Trim() -ne "") {
                Write-Host ("        " + $b.Trim())
                if ($b -match 'Thực tế\s*:\s*(.*)$') { $thucTe = $Matches[1].Trim() }
            }
        }
    }
    $loi = ""
    if ($nhan -eq "FAIL") {
        $loi = $r.Output.ErrorInfo.Message
        if ($loi) { Write-Host ("        Lỗi         : " + ($loi -split "`r?`n")[0]) }
    }
    if ($thucTe -eq "") { if ($nhan -eq "PASS") { $thucTe = "Đúng như mong đợi" } else { $thucTe = ($loi -split "`r?`n")[0] } }
    Write-Host ("        Thời gian   : {0:N3} giây" -f $giay)
    $bang += [pscustomobject]@{ "Mã ca" = $ma; "Kết quả xUnit" = $nhan; "Kết quả thực tế" = $thucTe; "Lỗi" = $loi }
}

Write-Host ""
Write-Host $vach
Write-Host (" TỔNG KẾT: {0} ca  |  PASS: {1}  |  FAIL: {2}" -f $ketQua.Count, $dat, $hong)
Write-Host $vach
Write-Host ""

if ($Xuat) {
    # Tách làm hai file: unit dán vào Excel unit, tích hợp dán vào Excel tích hợp
    $nhom = @(
        @{ Ten = "ket-qua-unit.csv";     Loc = { $_."Mã ca" -like "U*" };   Excel = "Excel unit" },
        @{ Ten = "ket-qua-tich-hop.csv"; Loc = { $_."Mã ca" -like "IT_*" }; Excel = "Excel tích hợp" }
    )
    foreach ($n in $nhom) {
        $phan = @($bang | Where-Object $n.Loc)
        if ($phan.Count -eq 0) { continue }
        $duongDan = Join-Path (Get-Location) $n.Ten
        $phan | Export-Csv -Path $duongDan -NoTypeInformation -Encoding UTF8
        Write-Host ("Đã ghi {0} ({1} ca): dán vào ô A2 của sheet DU LIEU CHAY trong {2}." -f $duongDan, $phan.Count, $n.Excel)
    }
    Write-Host "Mở file csv, chép các dòng dữ liệu (bỏ dòng tiêu đề) rồi dán."
    Write-Host ""
}
Remove-Item $thuMuc -Recurse -Force -ErrorAction SilentlyContinue