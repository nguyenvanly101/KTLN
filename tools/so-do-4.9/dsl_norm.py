"""Chuẩn hóa cây mô tả để sơ đồ không vẽ lặp:
1. alt [lỗi] E [hợp lệ] X  →  break [lỗi] E ; X      (nhánh lỗi kết thúc luồng nên phần hợp lệ đi tiếp ngay sau)
2. Các nhánh của một alt có cùng đuôi → đưa đuôi chung ra sau khung.
3. alt có một nhánh rỗng → opt với nhánh còn lại; alt rỗng hết → bỏ.
"""
from dsl import Item


def sig(it):
    if it.kind == 'frame':
        return ('frame', it.ftype, tuple((op['guard'], tuple(sig(x) for x in op['items'])) for op in it.operands))
    return (it.kind, getattr(it, 'cls', None), getattr(it, 'text', None), getattr(it, 'mode', None), getattr(it, 'code', None))


def is_err_op(op):
    return any(x.kind == 'err' for x in op['items'])


def norm(items):
    out = []
    for it in items:
        if it.kind != 'frame':
            out.append(it)
            continue
        for op in it.operands:
            op['items'] = norm(op['items'])
        ops = it.operands
        # 1. lỗi + hợp lệ → break + tiếp tục
        if it.ftype == 'alt' and len(ops) == 2 and is_err_op(ops[0]) and not is_err_op(ops[1]):
            out.append(Item('frame', ftype='break', operands=[ops[0]]))
            out.extend(ops[1]['items'])
            continue
        if it.ftype == 'alt' and len(ops) >= 2 and not any(is_err_op(o) for o in ops):
            # 2. đuôi chung
            tail = []
            while all(o['items'] for o in ops) and len({sig(o['items'][-1]) for o in ops}) == 1:
                tail.insert(0, ops[0]['items'][-1])
                for o in ops:
                    o['items'].pop()
            ops = [o for o in ops if o['items']] if any(o['items'] for o in ops) else []
            if len(ops) == 1:
                out.append(Item('frame', ftype='opt', operands=ops))
            elif ops:
                out.append(Item('frame', ftype='alt', operands=ops))
            out.extend(tail)
            continue
        if it.ftype == 'alt' and len(ops) == 1 and not is_err_op(ops[0]):
            it.ftype = 'opt'
        out.append(it)
    return out


def normalize(fig):
    fig['items'] = norm(fig['items'])
    return fig
