# 4.9 theo activity diagram của unit

Trình tự mỗi SUC: sequence diagram → xác định unit (thông điệp tự gọi trên Model) → thiết kế unit → activity diagram của unit.
Thuật toán của mọi unit nằm ở `algo.py` dưới dạng cây (`activity.py`); mục Thuật toán trong bảng và hình cùng sinh từ đó.

```
python extract.py "<docx 4.9 bản sửa>"                 # đọc bảng đặc tả cũ -> units_docx.json
python render_all.py <thư mục PNG> <file .drawio>        # vẽ 239 activity diagram (PNG + một file draw.io nhiều trang)
python build_docx.py "<docx 4.9 bản sửa>" "<docx mới>" <thư mục PNG>
```
