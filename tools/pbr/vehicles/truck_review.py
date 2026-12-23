"""Refresh just the inspected truck pages and compare the placed trucks under matched lighting."""
import csv,json,sys
from pathlib import Path
from PIL import Image
from review import audit_grid
from check import check,here,art,read

def register(stage):
    live=here/'live.csv'
    rows=read(live)
    data={r['Key']:r for r in rows}
    keys={r['key'] for r in json.loads((stage/'patches/plan.json').read_text())}
    assert keys and all(k.startswith('600_') for k in keys)
    for r in check():
        k=r['Key']
        if k not in data:continue
        row=data[k]
        if k in keys:
            for field,value in r.items():
                if field not in ('Slots','UvBindings'):row[field]=value
        if k.startswith('600_'):
            assert all(row[field]==r[field] for field in ('Base','Normal','ORM')),k
    audit_grid(stage,data)
    with live.open('w',newline='',encoding='utf-8') as fp:
        w=csv.DictWriter(fp,fieldnames=list(rows[0]))
        w.writeheader()
        w.writerows(rows)
    print(len(keys),'verified truck pages')

def compare(stage):
    dest=art/'perimeter-live'
    dest.mkdir(exist_ok=True)
    records=[]
    for m,model in [(1,'622_01_1'),(2,'610_01_1')]:
        folders=[stage/d for d in ('truckOld','truckFinal')]
        old,new=[json.loads((d/f'M{m}.json').read_text()) for d in folders]
        assert len(old)==len(new)
        for a,b in zip(old,new):
            if b['model']!=model or b['angle']=='left' and m==1:continue
            assert a==b and b['hit'][0].startswith('600_') and 'True True' in b['hit'][0],b
            t=b['frame']
            row=dict(mission=m,**b)
            for tag,d in zip(('before','after'),folders):
                with Image.open(d/f'M{m}.f{t:06}.bmp') as f:
                    path=dest/f'truck-M{m}-{t}-{tag}.webp'
                    f.convert('RGB').save(path,quality=94,method=3)
                row[tag]=path.name
            records.append(row)
    assert len(records)==14
    (dest/'truck.json').write_text(json.dumps(records,indent=2)+'\n')
    print(len(records),'paired views')

if __name__=='__main__':
    stage=Path(sys.argv[1])
    compare(stage)
    register(stage)
