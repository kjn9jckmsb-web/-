"""Offline ranking of public counters collected and visually checked by Codex."""
import argparse
import json
import re
import sys
from decimal import Decimal
from pathlib import Path
from urllib.parse import urlsplit

LABELS={'likes':'点赞','saves':'收藏','plays':'播放','views':'浏览'}
KINDS={'image':'图片','model':'模型','video':'视频'}
MODES={'anime':'动漫版','sculpt':'精雕版'}

def count(raw):
    if raw is None or raw == '': return None
    s=str(raw).strip().lower().replace(' ','')
    m=re.fullmatch(r'((?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d+)?)([km万亿千]?)\+?',s)
    if not m: raise ValueError(f'热度格式无法判断，请保留纯数字、k、M、万、亿或 null: {raw}')
    v=Decimal(m[1].replace(',',''))*{'':1,'k':1000,'千':1000,'m':1000000,'万':10000,'亿':100000000}[m[2]]
    if v!=int(v): raise ValueError(f'非整数计数: {raw}')
    return int(v)

def modes(job):
    requested=job.get('mode','auto')
    if requested=='both':return list(MODES)
    if requested in MODES:return [requested]
    if requested!='auto':raise ValueError('mode must be auto / both / anime / sculpt')
    if job['subject'] not in ('anime','real','other'):raise ValueError('subject must be anime / real / other')
    return ['sculpt' if job['subject']=='real' or job.get('detail') is True else 'anime']

def assess(job,scout=False):
    keys=set(); groups={}; ready=[]; queue=[]
    for i,r in enumerate(job.get('sources',[]),1):
        kind=r['kind']; site=r['site'].strip().casefold(); url=r['url'].strip()
        u=urlsplit(url)
        if not (u.scheme in ('https','http') and u.hostname and site and r['title'].strip() and kind in KINDS):
            raise ValueError(f'参考 {i} 缺少作品名、分类、平台或有效链接')
        key=(u.netloc.lower(),u.path.rstrip('/'),u.query)
        if key in keys:raise ValueError(f'请合并重复来源 {i}: {url}')
        keys.add(key)
        status=r.get('status','pending')
        if status not in ('match','pending','reject','unavailable'):raise ValueError(status)
        if status=='pending': queue.append(i)
        if status=='match':
            if not r.get('note','').strip():raise ValueError(f'请填写第 {i} 条实际看见的特点和建模用途')
            ready.append(i)
        if status!='match' and not (scout and status=='pending'): continue
        for metric in LABELS:
            val=count(r.get(metric))
            if val is None:continue
            groups.setdefault((site,kind,metric),[]).append((val,i))
    return ready,queue,{key:sorted(v,key=lambda pair:(-pair[0],pair[1])) for key,v in groups.items()}

def report(job,scout=False):
    ready,queue,groups=assess(job,scout)
    lines=[job['name']+'  /  '+'、'.join(MODES[x] for x in modes(job)),
           '用户图与要求  '+job.get('user_notes',''), '检索记录  '+job.get('search',''),
           '预测候选顺序，尚未完成视觉核对' if scout else '同平台、同类作品、同一指标下已核对候选的排序。缩写为近似值，未公开的数据略去。']
    for (site,k,m),values in sorted(groups.items()):
        labels=[f"#{i} ({job['sources'][i-1][m]})" for v,i in values]
        winners=[f'#{i}' for v,i in values if v==values[0][0]]
        lines.append(f"{site} / {KINDS[k]} / {LABELS[m]}    最高 {'、'.join(winners)}    排序 "+'  '.join(labels))
    if not groups:lines.append('没有可比较的公开计数。')
    if queue:lines.append('待核对  '+str(queue))
    for k in ('image','model'):
        if not any(job['sources'][i-1]['kind']==k for i in ready):lines.append('无已核对的'+KINDS[k]+'来源。')
    lines.append('建模取舍  '+job.get('decisions',''))
    for i,r in enumerate(job.get('sources',[]),1):
        lines.append(f"\n#{i}  {r['title']} · {r['site']} · {r.get('status','pending')}  {r.get('date','')}")
        lines.append(r['url'])
        if r.get('note'):lines.append(r['note'])
    return '\n'.join(lines)+'\n'

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('brief',type=Path)
    parser.add_argument('--scout',action='store_true')
    args=parser.parse_args()
    sys.stdout.reconfigure(encoding='utf-8')
    print(report(json.loads(args.brief.read_text(encoding='utf-8-sig')),args.scout))
