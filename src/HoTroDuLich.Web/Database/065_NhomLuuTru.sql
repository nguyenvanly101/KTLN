-- Truoc day hang muc khong gan dich vu (khach san lay tu dia diem/ban do hoac tu nhap) khong duoc giu nhom "Stay",
-- nen trang lich trinh van bao "Dem n chua co cho o" du lich da co khach san. Gan lai nhom cho cac hang muc cu:
-- dia diem loai Luu tru, hoac ten ro la cho o. Chi sua dong chua co nhom; chay lai an toan.
SET NOCOUNT ON;
UPDATE h SET NhomHoatDong='Stay'
FROM dbo.HoatDongLichTrinh h
LEFT JOIN dbo.DiaDiemDuLich d ON d.MaDiaDiem=h.MaDiaDiem
WHERE h.MaDichVu IS NULL AND h.NhomHoatDong IS NULL
  AND (d.LoaiDiaDiem=N'Lưu trú'
       OR (h.MaDiaDiem IS NULL AND (h.NoiDung LIKE N'%khách sạn%' OR h.NoiDung LIKE N'%hotel%' OR h.NoiDung LIKE N'%homestay%'
           OR h.NoiDung LIKE N'%resort%' OR h.NoiDung LIKE N'%nhà nghỉ%' OR h.NoiDung LIKE N'%hostel%')));
GO
