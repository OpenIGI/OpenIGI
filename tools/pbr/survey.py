"""Join active world overrides to the HD catalog by actual resource digest, never key alone."""
from pathlib import Path
import csv,hashlib
from collections import defaultdict
here=Path(__file__).resolve().parent
root=here.parents[1]
art=root/'artifacts'
def records(p):
    with p.open(encoding='utf-8-sig') as file:return list(csv.DictReader(file))
def write(p,rows):
    with p.open('w',newline='',encoding='utf-8') as file:
        w=csv.DictWriter(file,list(rows[0]),quoting=csv.QUOTE_ALL)
        w.writeheader()
        w.writerows(rows)
def inspect(log,m):
    for line in log.read_text().splitlines():
        if 'World: Inspection ' not in line:continue
        ix,k,model,slot,w,h,pbr,blend,path,entry,sha=line.split('World: Inspection ')[1].split()
        yield dict(Mission=m,Page=int(ix)//18+1,Cell=int(ix)%18,Key=k,Archive=path,Entry=entry,
                   Source=sha,Width=int(w),Height=int(h),Model=model,Slot=int(slot),Blend=blend,Authored=pbr)

def main():
    import sys
    models='--models' in sys.argv
    tag='model' if models else 'world'
    folder='pbr-model-survey01' if models else 'pbr-campaign-survey01'
    catalog={(r['Key'],r['Hash']):r for r in records(here/'igi1-hd.csv')}
    verified={(r['Key'],r['Source']):r for r in records(art/'pbr-audit/current.csv') if r['State']=='verified'}
    rows=[]
    pages=defaultdict(set)
    for m in range(1,15):
        hits=list(inspect(art/folder/f'M{m}.log',m))
        assert hits and len({r['Key'] for r in hits})==len(hits)
        for r in hits:
            k=r['Key']
            src=verified[k,r['Source']]
            ref=catalog[k,src['Png']]
            assert (r['Width'],r['Height'])==(int(ref['Width']),int(ref['Height']))
            assert hashlib.sha256((art/'material-audit'/ref['Image']).read_bytes()).hexdigest().upper()==ref['Hash']
            r.update(Png=ref['Hash'],Image=ref['Image'],Guess=ref['Guess'])
            rows.append(r)
            if ref['Check']!='Special pass' and r['Authored']=='False':
                pages[m,r['Page']].add((k,r['Source']))
    write(here/f'{tag}-slots.csv',rows)
    # Select enough pages to cover each unique live artwork at least once.
    remaining=set().union(*pages.values())
    plan=[]
    while remaining:
        p=max(pages,key=lambda p:len(remaining & pages[p]))
        plan.append(dict(Mission=p[0],Page=p[1],Count=len(remaining & pages[p])))
        remaining-=pages.pop(p)
    write(here/f'{tag}-pages.csv',sorted(plan,key=lambda r:(r['Mission'],r['Page'])))
    print(len(rows),'placements by key and mission,',len(plan),'candidate pages')
if __name__=='__main__':main()
