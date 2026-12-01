#!/bin/bash
# Chạy một nhóm test, in ca không đạt kèm thông báo ngắn. Dùng: ./chay.sh <bộ lọc> <tên trx>
dotnet test --no-build --filter "$1" --logger "trx;LogFileName=$2.trx" --results-directory TestResults > /dev/null 2>&1
python -c "
import re,html,sys
s=open('TestResults/$2.trx',encoding='utf-8').read()
n=re.findall(r'outcome=\"(\w+)\"',s.split('<Results>')[1].split('</Results>')[0])
print('Passed',n.count('Passed'),'Failed',n.count('Failed'))
for m in re.finditer(r'testName=\"([^\"]+)\"[^>]*outcome=\"Failed\".*?<Message>(.*?)</Message>',s,re.S):
  print('==',m.group(1).split('.',3)[-1]); print('  ',html.unescape(m.group(2))[:420].replace(chr(10),' | '))
"
