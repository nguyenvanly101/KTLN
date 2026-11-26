"""Đọc file mô tả (dsl/UCxx.txt) thành danh sách hình, mỗi hình một tác nhân.

Cú pháp:
  # tiêu đề UC
  service: <Tên>                      -> <Tên>Controller, <Tên>Service
  == <tác nhân> | <:View> | <phần chú thích hình>
  actor TEXT                          thao tác của tác nhân
  req OP(args)                        Browser gửi yêu cầu tới Controller, Controller gọi Service
  call Lop.ham(args) [read|write|cwrite|lockread]
  self ham(args)                      Service tự gọi hàm riêng
  ok R | err R | CODE | ret | render R | redirect R
  alt / opt / loop  +  [guard]  ...  end
"""
import re


class Item:
    def __init__(self, kind, **kw):
        self.kind = kind
        self.__dict__.update(kw)

    def __repr__(self):
        return f'{self.kind}({self.__dict__})'


def parse(path):
    lines = open(path, encoding='utf-8').read().split('\n')
    title = lines[0].lstrip('# ').strip()
    service = None
    figs = []
    stack = None
    for raw in lines[1:]:
        if not raw.strip():
            continue
        s = raw.strip()
        if s.startswith('service:'):
            service = s.split(':', 1)[1].strip()
            continue
        if s.startswith('=='):
            parts = [p.strip() for p in s[2:].split('|')]
            fig = dict(uc=title.split(' ')[0], title=title, actor=parts[0], view=parts[1],
                       caption=parts[2] if len(parts) > 2 else '', service=service, items=[])
            figs.append(fig)
            stack = [fig['items']]
            continue
        if s.startswith('#'):
            continue
        cur = stack[-1]
        if s in ('alt', 'opt', 'loop', 'break'):
            fr = Item('frame', ftype=s, operands=[])
            cur.append(fr)
            stack.append(fr)
            continue
        if s.startswith('[') and s.endswith(']'):
            fr = stack[-1]
            if isinstance(fr, list):
                # đóng operand trước
                stack.pop()
                fr = stack[-1]
            op = dict(guard=s[1:-1], items=[])
            fr.operands.append(op)
            stack.append(op['items'])
            continue
        if s == 'end':
            if isinstance(stack[-1], list):
                stack.pop()
            stack.pop()
            continue
        kw, _, rest = s.partition(' ')
        rest = rest.strip()
        if kw == 'actor':
            cur.append(Item('actor', text=rest))
        elif kw == 'req':
            cur.append(Item('req', text=rest))
        elif kw == 'call':
            m = re.match(r'(\w+)\.(\w+\(.*\))\s*(read|write|cwrite|lockread)?$', rest)
            assert m, (path, s)
            cur.append(Item('call', cls=m.group(1), text=m.group(2), mode=m.group(3)))
        elif kw == 'self':
            cur.append(Item('self', text=rest))
        elif kw in ('ok', 'render', 'redirect'):
            cur.append(Item(kw, text=rest))
        elif kw == 'err':
            t, _, code = rest.partition('|')
            cur.append(Item('err', text=t.strip(), code=code.strip()))
        elif kw == 'ret':
            cur.append(Item('ret'))
        elif kw == 'tx':
            cur.append(Item('tx', text=rest))
        elif kw == 'proc':
            cur.append(Item('proc', text=rest))
        elif kw == 'out':
            cur.append(Item('out', text=rest))
        else:
            raise ValueError(f'{path}: {s}')
    # stack phải đóng hết
    return figs
