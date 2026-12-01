import os, sys, re, json, importlib
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE,'uc49'))
from flowdsl import A, Err, If, Loop, Ret
seq={}
for line in open(os.path.join(HERE,'seq_msgs.txt'),encoding='utf-8'):
    uc=line[:4]; msgs=line.split('|',1)[1].strip()
    for m in msgs.split(' ; '):
        if not m: continue
        so,rest=m.split(': ',1); seq.setdefault(uc,[]).append((so,rest.split('(')[0]))
def walk(items):
    for it in items:
        yield it
        if isinstance(it,If): yield from walk(it.then); yield from walk(it.els)
        if isinstance(it,Loop): yield from walk(it.body)
for k in range(1,21):
    uc=f'UC{k:02d}'; mod=importlib.import_module(uc.lower()); U=mod.UNITS
    pairs=[(so,fn) for so,fn in seq[uc]]
    mine=[(u['so'],u['tk'].split('.')[1].split('(')[0]) for u in U]
    if sorted(pairs)!=sorted(mine): print(uc,'LỆCH THÔNG ĐIỆP', set(pairs)^set(mine))
    for i,u in enumerate(U,1):
        tag=f'{uc}-U{i:02d}'
        if not u['sig'].startswith(u['ham']+'('): print(tag,'sig không khớp hàm',u['ham'],u['sig'][:30])
        nodes=list(walk(u['flow']))
        if any(isinstance(n,A) and n.lane=='B' for n in nodes) and len(u['lanes'])<4: print(tag,'dùng làn B nhưng thiếu làn')
        if any(isinstance(n,A) and n.lane in 'MD' for n in nodes) and len(u['lanes'])<3: print(tag,'dùng làn Model/CSDL nhưng thiếu làn')
        if not isinstance(u['flow'][-1],Ret): print(tag,'không kết thúc bằng Ret')
        codes=set()
        for n in nodes:
            if isinstance(n,Err):
                for c in re.findall(r'throw "?([\d/x-]+)',n.text): codes.add(c)
        for c in codes:
            parts=[p for p in re.split(r'/',c) if p]
            if not any(p in u['ra'] for p in parts): print(tag,'mã lỗi',c,'không có trong mục Ra:',u['ra'][:80])
