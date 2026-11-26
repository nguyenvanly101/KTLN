# Sinh hình và bảng mục 4.9

Nguồn duy nhất là các file mô tả `dsl/UCxx.txt` (cú pháp ở đầu `dsl.py`); đặc tả unit ở `specs_patch.py` → `specs_new.json`.

```
python specs_patch.py                 # chuẩn hóa đặc tả unit -> specs_new.json
python gen.py                         # vẽ sequence + lưu đồ -> docs/4.9_hinh/*.png, 2 file draw.io, manifest.json
python update_docx.py <docx gốc> <tạm.docx>        # thay hình, chú thích, câu dẫn, 4.9.1
python build_tables.py <tạm.docx> <docx kết quả>    # sinh lại 4.9.x.3–4.9.x.5, đánh số lại bảng
```

Quy tắc vẽ: mỗi tác nhân một sequence diagram và một lưu đồ; hình thoi để trống, điều kiện ghi bên cạnh;
mỗi lưu đồ một điểm kết thúc; lỗi do dữ liệu nhập quay lại bước nhập bằng nét đứt.
