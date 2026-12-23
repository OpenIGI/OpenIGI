"""Paired default-camera quality checks from uncompressed originals and Cycles."""
import json,sys,hashlib
import numpy as np
from survey import *
from PIL import Image
from pathlib import Path
src=Path(sys.argv[1])
folder=art/'pbr-views01'
def compare(a,b):
    def load(f):
        with Image.open(f) as im:
            assert im.size==(1152,648),f
            return np.asarray(im.convert('RGB'),dtype=np.int16)
    delta=abs(load(a)-load(b))
    return round(delta.mean().item(),2),round(100*(delta.max(axis=2)>5).mean().item(),2)
interior_run = ('pbr-rig-review01' if '--refresh-interior' in sys.argv else
                'pbr-door-review01' if '--refresh-door' in sys.argv else None)
previous=records(here/'scenes.csv') if interior_run else []
stats=[]
for m in range(1,15):
    if interior_run and m!=14:
        assert int(previous[m-1]['Mission'])==m
        stats.append(previous[m-1])
        continue
    name=f'M{m}'
    game=art/interior_run if interior_run else folder
    with np.load(folder/(name+'.npz')) as scene:
        keys=[k for k in scene.files if k!='lens']
        tiles=sum(k.startswith('M') for k in keys)
        lens=scene['lens'].tolist()
        triangles=sum(len(scene[k])//3 for k in keys)
    mean,pct=compare(*[src/(name+'-'+v+'.f000085.bmp') for v in ('hd','live')])
    mean2,pct2=compare(*[folder/(name+'-wide-'+v+'.png') for v in ('HD','PBR')])
    hd,live=[(game/(name+'-'+v+'.log')).read_text().splitlines() for v in ('hd','live')]
    assert not any('Authored model surface ' in l or 'Authored surface ' in l for l in hd)
    assert not any('Skipping authored' in l for l in live)
    def pose(lines):
        return [s.split('Camera: ')[1] for s in lines if 'Camera: -campos ' in s]
    assert pose(live)==pose(hd) and pose(live),(m,pose(live),pose(hd))
    if interior_run:
        assert pose(live)==[previous[13]['Camera']]
        assert any('Authored surface 456_01_1 (512x1024)' in l for l in live)
        assert any('Traced reflections: on' in l for l in live)
    assert (here/f'Landscape-{m:02}.blend').exists()
    entry=dict(Mission=m,Keys=len(keys)-tiles,Tiles=tiles,Triangles=triangles,GameMean=mean,GamePct=pct,CyclesMean=mean2,CyclesPct=pct2,
               Camera=pose(live)[0],FocalLength=round(18*lens[0],4))
    for category in ('Weapon','Soldier','ViewModel'):
        entry[category]=len(set(l.split('surface ')[-1] for l in live if category+': Authored model surface ' in l))
    print(m,mean,pct,mean2,pct2)
    entry['GameRun']=game.name
    stats.append(entry)
for row in stats:
    row.setdefault('GameRun','pbr-views01')
    for field in ('Mission','Keys','Tiles','Triangles','Weapon','Soldier','ViewModel'):
        row[field]=int(row[field])
    for field in ('GameMean','GamePct','CyclesMean','CyclesPct','FocalLength'):
        row[field]=float(row[field])
write(here/'scenes.csv',stats)
page=(here/'scenes.template.html').read_text(encoding='utf-8')
(here/'scenes.html').write_text(page.replace('/*STATS*/[]',json.dumps(stats)),encoding='utf-8')
