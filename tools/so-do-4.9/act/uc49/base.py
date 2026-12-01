"""Dữ liệu unit 4.9: mỗi UC một tệp ucXX.py khai báo UNITS = [U(...), ...].
Unit = hàm Service mà Controller gọi ở một bước SUC (thông điệp x.1.1 trên sequence), thiết kế theo mã website.
Activity viết bằng câu lệnh ngắn (flowdsl); làn mặc định <lớp> | Model | CSDL."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from flowdsl import A, Err, If, Loop, Opt, Ret  # noqa: F401  (dùng lại trong các tệp UC)


def U(so, tk, lop, ham, sig, muc_dich, chuc_nang, vao, ra, du_lieu, khac, flow,
      con='Không có', goi='', lanes=None, ngoai=None, tai_nguyen=None):
    """so: số thông điệp trên sequence; tk: hàm thiết kế 4.7; lop/ham/sig: hàm trên website.
    ngoai: tên làn dịch vụ ngoài (nếu có, dùng lane 'B')."""
    ln = lanes or ([lop, 'Model', 'CSDL'] + ([ngoai] if ngoai else []))
    tn = ['CSDL'] + ([ngoai] if ngoai else [])
    return dict(so=so, tk=tk, lop=lop, ham=ham, sig=sig, muc_dich=muc_dich, chuc_nang=chuc_nang,
                vao=vao, ra=ra, du_lieu=du_lieu, khac=khac, flow=flow, con=con, goi=goi,
                lanes=ln, tai_nguyen=tai_nguyen or '; '.join(tn), kieu=f'Phương thức public của {lop}')
