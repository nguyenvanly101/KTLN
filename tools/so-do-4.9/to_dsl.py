"""Chuyển model_raw.json sang mô tả DSL (một file .txt mỗi UC) để chỉnh tay."""
import json, re, sys, os

M = json.load(open('model_raw.json', encoding='utf-8'))
VIEW = [None]
SPLIT = {'chapNhanLoiMoi(maKeHoach)', 'xemBinhLuan(maNhuCau)', 'xemLoiMoi()', 'chonXuLyViPham(maNCC, loai, lyDo, canCu, thoiHan)'}


def is_ctrl(x): return x.endswith('Controller')
def is_svc(x): return x.endswith('Service')
def is_view(x): return x.endswith('View')


def conv(items, actors, out, ind):
    i = 0
    pad = '  ' * ind
    while i < len(items):
        it = items[i]
        if 'frame' in it:
            out.append(pad + it['frame'])
            for op in it['operands']:
                out.append(pad + '  [' + (op['guard'] or '').strip('[]') + ']')
                conv(op['items'], actors, out, ind + 2)
            out.append(pad + 'end')
            i += 1
            continue
        t, fr, to, k = it['text'], it['fr'].lstrip(':'), it['to'].lstrip(':'), it['kind']
        nxt = items[i + 1] if i + 1 < len(items) and 'm' in items[i + 1] else None
        if it['fr'] in actors:
            out.append(pad + 'actor ' + t)
        elif t.startswith('gửi yêu cầu '):
            out.append(pad + 'req ' + t[len('gửi yêu cầu '):])
            if nxt and is_ctrl(nxt['fr']) and is_svc(nxt['to']):
                i += 1
        elif is_svc(fr) and k == 'self':
            out.append(pad + 'self ' + t)
        elif is_svc(fr) and k == 'call':
            db = ''
            if nxt and nxt['fr'] == it['to'] and nxt['to'] == 'Database':
                db = {'đọc dữ liệu': ' read', 'ghi dữ liệu': ' write', 'ghi có điều kiện': ' cwrite',
                      'đọc kèm khóa ghi': ' lockread'}.get(nxt['text'], ' ??' + nxt['text'])
                i += 1
            out.append(pad + 'call ' + to + '.' + t + db)
        elif t in ('lỗi', 'kết quả', 'kết quả lần gửi đầu'):
            # gộp với render / chuyển hướng phía sau
            j = i + 1
            redirect = False
            render = None
            while j < len(items) and 'm' in items[j]:
                tt = items[j]['text']
                if tt.startswith('chuyển hướng'):
                    redirect = True
                elif tt.startswith('GET'):
                    pass
                elif tt.startswith('render '):
                    render = tt[len('render '):]
                    j += 1
                    break
                else:
                    break
                j += 1
            kw = 'err' if t == 'lỗi' else ('redirect' if redirect else 'ok')
            if render is not None:
                VIEW[0] = items[j-1]['to']
            if render is None:
                if redirect:
                    out.append(pad + kw + ' ?')
                else:
                    out.append(pad + ('fail' if t == 'lỗi' else 'ret'))
                    i += 1
                    continue
            else:
                out.append(pad + kw + ' ' + render)
            i = j
            continue
        elif t.startswith('render '):
            out.append(pad + 'render ' + t[len('render '):])
            if is_view(it['to'].lstrip(':')):
                VIEW[0] = it['to']
        elif t in ('trả HTML', 'hiển thị kết quả', 'hiển thị'):
            pass
        elif t.startswith('chuyển hướng') or t.startswith('GET'):
            out.append(pad + '# ' + t)
        else:
            out.append(pad + f'?? {t} [{fr}->{to} {k}]')
        i += 1


os.makedirs('dsl', exist_ok=True)
for u in M:
    code = u['uc'].split(' ')[0]
    out = ['# ' + u['uc'], 'lifelines: ' + ', '.join(u['lifelines']), '']
    for p in u['parts']:
        groups = [[]]
        for it in p['items']:
            if 'm' in it and it['text'] in SPLIT and groups[-1]:
                groups.append([])
            groups[-1].append(it)
        for g in groups:
            VIEW[0] = None
            body = []
            conv(g, u['actors'], body, 0)
            out.append('== ' + (p['actor'] or '?') + ' | ' + str(VIEW[0]))
            out.extend(body)
            out.append('')
    open(f'dsl/{code}.txt', 'w', encoding='utf-8').write('\n'.join(out))
print('ok')
