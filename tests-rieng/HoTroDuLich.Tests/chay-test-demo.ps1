# Chay test tich hop va in ket qua de nhin: moi ca mot khung, co ket luan PASS/FAIL (khong dung mau).
# Dat file nay trong thu muc tests\HoTroDuLich.Tests roi chay:
#   powershell -ExecutionPolicy Bypass -File .\chay-test-demo.ps1 -Ma IT_ACC_003     (mot ca, de demo)
#   powershell -ExecutionPolicy Bypass -File .\chay-test-demo.ps1 -Tat                (tat ca ca IT_, theo thu tu ma)
param(
    [string]$Ma = "",
    [switch]$Tat
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

if ($Tat -or $Ma -eq "") { $loc = "DisplayName~IT_" } else { $loc = "DisplayName~$Ma" }

Write-Host ""
Write-Host "Dang chay test ($loc) ... lan dau co the cham vi phai tao CSDL."

$dong = dotnet test --filter $loc --logger "console;verbosity=detailed" 2>&1 | ForEach-Object { "$_" }

# Tach ket qua thanh tung ca
$cacCa = @()
$hienTai = $null
foreach ($d in $dong) {
    if ($d -match '^\s*(Passed|Failed|Skipped)\s+(IT_[A-Z]+_\d+)\s*(.*?)\s*(\[\d+\s*m?s\])?\s*$') {
        $hienTai = [pscustomobject]@{
            TrangThai = $Matches[1]
            Ma        = $Matches[2]
            Ten       = $Matches[3]
            Buoc      = New-Object System.Collections.Generic.List[string]
            Loi       = New-Object System.Collections.Generic.List[string]
        }
        $cacCa += $hienTai
        continue
    }
    if ($null -eq $hienTai) { continue }
    if ($d -match '^\s*\[(Ham 1|Ham 2|CSDL|Ket qua)\]') { $hienTai.Buoc.Add($d.Trim()); continue }
    if ($d -match '\[IT_[A-Z]+_\d+\]') { $hienTai.Loi.Add($d.Trim()) }
}

if ($cacCa.Count -eq 0) {
    Write-Host "Khong doc duoc ket qua. In nguyen van 40 dong cuoi de kiem tra:"
    $dong | Select-Object -Last 40
    return
}

$vach = ('=' * 78)
$gach = ('-' * 78)

foreach ($ca in ($cacCa | Sort-Object Ma)) {
    Write-Host ""
    Write-Host $vach
    Write-Host (" {0}  {1}" -f $ca.Ma, $ca.Ten)
    Write-Host $gach
    foreach ($b in $ca.Buoc) { Write-Host (" " + $b) }
    if ($ca.TrangThai -eq 'Passed') {
        Write-Host " >>> PASS - ket qua dung nhu mong doi"
    }
    elseif ($ca.TrangThai -eq 'Failed') {
        Write-Host " >>> FAIL"
        foreach ($l in $ca.Loi) { Write-Host (" " + $l) }
    }
    else {
        Write-Host " >>> BO QUA"
    }
}

$dat = ($cacCa | Where-Object { $_.TrangThai -eq 'Passed' }).Count
$hong = ($cacCa | Where-Object { $_.TrangThai -eq 'Failed' }).Count
Write-Host ""
Write-Host $vach
Write-Host (" TONG KET: {0} ca  |  PASS: {1}  |  FAIL: {2}" -f $cacCa.Count, $dat, $hong)
Write-Host $vach
Write-Host ""
