# -*- coding: utf-8 -*-
"""Mục 4.8.5: câu mô tả Hình 4.38 đổi theo hình mới (đủ cột, kiểu dữ liệu). Chạy lại an toàn."""
import sys
import docx

F = (sys.argv[1] if len(sys.argv) > 1 else r'D:\KLTN\docs') + r'\Chương 4 - Mục 4.8 - Thiết kế cơ sở dữ liệu.docx'
OLD = ('Mỗi bảng ghi khóa chính và khóa ngoại – đủ để đọc cấu trúc liên kết; kiểu, NULL và ràng buộc của từng cột '
       'ở từ điển dữ liệu (4.8.3).')
NEW = ('Mỗi bảng ghi đủ các cột cùng kiểu dữ liệu, đánh dấu khóa chính (PK) và khóa ngoại (FK); NULL, giá trị mặc '
       'định và ràng buộc của từng cột ở từ điển dữ liệu (4.8.3).')
d = docx.Document(F)
n = 0
for p in d.paragraphs:
    if OLD in p.text:
        # thay trong run chứa câu (giữ định dạng); nếu câu trải nhiều run thì gộp vào run đầu
        runs = p.runs
        full = ''.join(r.text for r in runs)
        start = full.index(OLD)
        pos = 0
        new_full = full.replace(OLD, NEW)
        first = True
        for r in runs:
            if first:
                r.text = new_full
                first = False
            else:
                r.text = ''
        n += 1
d.save(F)
print('đã sửa', n, 'đoạn' if n else '(câu đã được sửa trước đó)')
