"""Validate and publish matched images of the terrain with and without lighting."""
from pathlib import Path
from PIL import Image
import csv, json, re, sys
import numpy as np
from capture import repo,here

out=repo/'artifacts/terrain-seams'
assets=repo/'apps/OpenIGI.Composition/Assets/Ground'
def frame(stage,m,f):
    with Image.open(stage/f'M{m}.f{f:06d}.bmp') as im:
        assert im.size==(1280,720)
        return np.asarray(im.convert('RGB'))

def compare(stage,m):
    shots=[]
    for run in ('before','final'):
        base=stage/run/f'M{m}'
        shots.append(json.loads(base.with_suffix('.json').read_text()))
        log=base.with_suffix('.log').read_text(errors='replace')
        assert len(re.findall('Camera: Conditions .*rain=False snow=False storm=False blizzard=False',log))==9
        assert 'Skipping ground' not in log and 'Skipping authored' not in log
        assert len(set(re.findall(r'Ground choices .*?tile (\d+) ',log)))==(12 if m in (7,8,11,12) else 18)
    assert shots[0]==shots[1] and len(shots[0])==9
    info=[]
    for shot in shots[0]:
        mode=shot['mode']
        for view,offset in [('lit',0),('albedo',5)]:
            f=shot['frame']+offset
            a,b=[frame(stage/run,m,f) for run in ('before','final')]
            diff=np.abs(a.astype(np.int16)-b)
            entry=dict(shot,view=view,frame=f,meanDelta=round(float(diff.mean()),4),
                       fractionOverFour=round(float(np.mean(diff.max(axis=2)>4)),6))
            if mode and (view=='lit' or shot['height']==75):
                key=f'M{m}-{mode}-{shot["height"]}-{view}'
                entry['key']=key
                for i,img in enumerate((a,b)):
                    Image.fromarray(img).save(out/f'{key}-{i}.webp',quality=89,method=3)
            info.append(entry)
    assert all(any(e['fractionOverFour']>.01 for e in info if e['mode']==v) for v in (1,2))
    (out/f'M{m}.json').write_text(json.dumps(info,indent=2))
    print('M',m,'HD control MAE',max(e['meanDelta'] for e in info if not e['mode']),flush=True)

def publish():
    records={m:json.loads((out/f'M{m}.json').read_text()) for m in range(1,14)}
    for rows in records.values():
        for r in rows:
            if 'key' in r:
                for i in range(2):
                    with Image.open(out/f'{r["key"]}-{i}.webp') as im:im.verify()
    html=(here/'aerial.html').read_text(encoding='utf-8')
    if not (out/'verification.json').is_file():
        html=html.replace('<a href="verification.json">Verification</a>','')
    (out/'index.html').write_text(html,encoding='utf-8')
    path=here/'live.csv'
    with path.open(encoding='utf-8',newline='') as f:live=list(csv.DictReader(f))
    for row in live:
        if not row['Study'].startswith('M'):continue
        v=json.loads((assets/row['Fingerprint']/'variants.json').read_text())
        assert all(item['Study']==row['Study'] for item in v)
        row.update(BlendBase=v[0]['Base'],ScanBase=v[1]['Base'])
    with path.open('w',encoding='utf-8',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=list(live[0]),lineterminator='\n')
        writer.writeheader()
        writer.writerows(live)

if __name__=='__main__':
    out.mkdir(exist_ok=True)
    for n in sys.argv[2:]:
        if n=='publish':publish()
        else:compare(Path(sys.argv[1]),int(n))
