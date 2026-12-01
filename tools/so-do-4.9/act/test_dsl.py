import activity; activity.FONT='C:/Windows/Fonts/times.ttf'
import grid_act
from flowdsl import A, Err, If, Loop, Ret, Opt, build_flow
U03=[A('S','hopLe = KiemTra(f)'), Err('!hopLe','throw 400'),
     A('S','f.Q = ChuanHoa(f.Q)'),
     Opt('f.Category == ""',[A('S','f.Category = SuyLoai(f.Q)')]),
     A('M','moc = Anchor(f)'), A('D','SELECT MocDiaDiem, CoSoDichVu'),
     Opt('lỗi 422, 503',[A('S','moc = null')]),
     A('M','rows = LocCoSo(f, moc)'), A('D','SELECT CoSoDichVu'),
     Opt('rows.Count > 500',[A('S','rows = rows.Take(500)')]),
     Loop('b in rows',[A('S','d = Distance(moc, b)'), If('moc == null or d <= R',[A('S','hits.Add(b)')],[])]),
     Opt('moc != null',[A('B','goiY = Nearby(moc)'),A('S','hits.AddRange(goiY)')]),
     A('S','hits.Sort(f.Sort)'), A('M','mocGoiY = LayMoc(f, 8)'), A('D','SELECT MocDiaDiem'),
     Ret('return Page(hits, f.Page)')]
U04=[Err('loai not in {DiaDiem, DichVu}','throw "0101-03"'),
     If('loai == DiaDiem',[A('M','muc = LayDiaDiem(maMuc)'),A('D','SELECT DiaDiemDuLich')],[A('M','muc = LayDichVu(maMuc)'),A('D','SELECT DichVuDuLich')]),
     Err('muc == null','throw "0101-03"'),
     If('loai == DiaDiem',[A('M','phu = DichVuTaiDiem(maMuc)'),A('D','SELECT DichVuDuLich')],[A('M','phu = LayNCC(muc)'),A('D','SELECT NhaCungCapDichVu')]),
     Ret('return (muc, phu)')]
import sys
out=sys.argv[1]
for nm,fl,ln in [('U03',U03,['PlaceSearchService','Model','CSDL','Google Maps / Goong']),('U04',U04,['TimKiemThongTinService','Model','CSDL'])]:
    n,e=build_flow(fl); g=grid_act.build('test '+nm, ln, n, e); activity.to_png(g, f'{out}/{nm}.png')
print('ok')
