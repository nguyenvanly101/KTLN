# -*- coding: utf-8 -*-
"""Mục 4.7.6: câu mô tả Hình 4.37 đổi theo hình mới (lớp ghi đủ thuộc tính, phương thức). Chạy lại an toàn."""
import sys
import docx

F = (sys.argv[1] if len(sys.argv) > 1 else r'D:\KLTN\docs') + r'\Chương 4 - Mục 4.7 - Thiết kế lớp.docx'
OLD = ('Hình 4.37 là sơ đồ lớp thiết kế tổng thể của tầng thực thể: 48 lớp cùng 68 liên kết, ghi bản số ở hai đầu, '
       'hợp thành và kế thừa theo UML 2.5.1. Thuộc tính, phương thức của từng lớp ở bảng đặc tả 4.7.3.')
NEW = ('Hình 4.37 là sơ đồ lớp thiết kế tổng thể của tầng thực thể theo UML 2.5.1: 48 lớp, mỗi lớp ghi đủ thuộc tính '
       'có kiểu và phương thức có chữ ký (phương thức gạch chân có phạm vi lớp), cùng 68 quan hệ – 66 liên kết có '
       'hướng từ lớp giữ tham chiếu, ghi bản số ở hai đầu (hình thoi đặc ở lớp toàn thể với hợp thành), và 2 kế thừa. '
       'Ý nghĩa, ràng buộc của từng thuộc tính, phương thức ở bảng đặc tả 4.7.3.')
d = docx.Document(F)
n = 0
for p in d.paragraphs:
    if OLD in p.text:
        full = ''.join(r.text for r in p.runs).replace(OLD, NEW)
        for i, r in enumerate(p.runs):
            r.text = full if i == 0 else ''
        n += 1
d.save(F)
print('đã sửa', n, 'đoạn' if n else '(câu đã được sửa trước đó)')
