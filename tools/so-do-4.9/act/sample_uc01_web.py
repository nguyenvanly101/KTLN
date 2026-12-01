"""Sequence tra cứu UC01 vẽ theo mã website đang chạy:
DiscoveryController.Index -> DiscoveryService.Search (Services/DiscoveryService.cs:87).
Chỉ vẽ trường hợp khách nhập từ khóa (không chọn tiện ích, vị trí, khung bản đồ, giờ mở cửa)."""
import sys
from seqdraw import layout, to_png

L = [('K', 'Khách du lịch tự túc', 'actor'), ('V', ':Discovery/Search (View)', 'obj'),
     ('C', ':DiscoveryController', 'obj'), ('S', ':DiscoveryService', 'obj'), ('DB', ':CSDL', 'obj')]
E = [
    ('m', 'K', 'V', '1: nhập từ khóa Q, bấm Tìm thông tin'),
    ('m', 'V', 'C', '1.1: Index(f)  [GET /Discovery?Q=...]'),
    ('m', 'C', 'S', '1.1.1: Search(f, duyetTatCa = false)'),
    ('m', 'S', 'S', '1.2: Need(coTieuChi)'),
    ('f', 'break', 'không có tiêu chí nào'),
    ('r', 'S', 'C', 'BusinessException 400'),
    ('m', 'C', 'V', '1.3: InvalidForm("Nhập từ khóa, chọn điểm đến hoặc loại thông tin để tìm.")'),
    ('x',),
    ('m', 'S', 'S', '1.4: Need(Q tối đa 200 ký tự)'),
    ('f', 'break', 'Q dài quá 200 ký tự'),
    ('r', 'S', 'C', 'BusinessException 400'),
    ('m', 'C', 'V', '1.5: InvalidForm("Điều kiện tìm kiếm không hợp lệ.")'),
    ('x',),
    ('m', 'S', 'S', '1.6: KnownRegions()'),
    ('m', 'S', 'DB', '1.6.1: SELECT DISTINCT Region FROM DiscoveryEntry (giữ 5 phút)'),
    ('r', 'DB', 'S', 'knownRegions'),
    ('m', 'S', 'S', '1.7: FindPlaceUnit(phrase)'),
    ('m', 'S', 'DB', '1.7.1: SELECT DonViHanhChinh khớp tên trong Q'),
    ('r', 'DB', 'S', 'place (mã, tên) hoặc null'),
    ('f', 'opt', 'place khác null'),
    ('m', 'S', 'S', '1.8: f.Area = place.Id'),
    ('x',),
    ('m', 'S', 'S', '1.9: Public()'),
    ('m', 'S', 'DB', '1.9.1: SELECT COUNT(*) FROM DiscoveryEntry đã công bố, khớp Q, Area'),
    ('r', 'DB', 'S', 'total'),
    ('m', 'S', 'DB', '1.9.2: SELECT TOP 1500 Id ... ORDER BY'),
    ('r', 'DB', 'S', 'ids'),
    ('m', 'S', 'DB', '1.9.3: SELECT DiscoveryEntry WHERE Id IN ids'),
    ('r', 'DB', 'S', 'list'),
    ('m', 'S', 'S', '1.10: Hydrate(list)'),
    ('m', 'S', 'DB', '1.10.1: SELECT DiaDiemDuLich theo PlaceId'),
    ('r', 'DB', 'S', 'places'),
    ('m', 'S', 'DB', '1.10.2: SELECT DichVuDuLich đã công bố theo ServiceId'),
    ('r', 'DB', 'S', 'services'),
    ('m', 'S', 'S', '1.11: sắp xếp theo Relevance(e, Q, words)'),
    ('m', 'S', 'DB', '1.12: SELECT DiscoveryQuestion đã trả lời khớp từ khóa'),
    ('r', 'DB', 'S', 'dsHoiDap'),
    ('f', 'opt', 'cards rỗng'),
    ('m', 'S', 'S', '1.13: NearbyHint(f, phrase, intentWords)'),
    ('m', 'S', 'DB', '1.13.1: SELECT nơi gần đơn vị trong Q'),
    ('r', 'DB', 'S', 'hint'),
    ('x',),
    ('r', 'S', 'C', 'DiscoverySearchPage(cards, total, dsHoiDap, hint)'),
    ('f', 'alt', 'cards rỗng'),
    ('m', 'C', 'V', '1.14: V("Discovery/Search", page): "Chưa có thông tin đáp ứng"'),
    ('e', 'cards có phần tử'),
    ('m', 'C', 'V', '1.15: V("Discovery/Search", page): danh sách 20 kết quả'),
    ('x',),
]

if __name__ == '__main__':
    print(to_png(layout(L, E), sys.argv[1]))
