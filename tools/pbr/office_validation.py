"""Measure raw game frames before discarding the local staging directory."""
from survey import *
from PIL import Image
import numpy as np
import sys
stage=Path(sys.argv[1])
folder=art/'pbr-fixture-rays01'
def rgb(file):
    with Image.open(file) as im:
        assert im.size==(1152,648)
        return np.array(im.convert('RGB'),dtype=np.int16)
def diff(a,b):return round(float(np.abs(a-b).mean()),5)
for tag in ('on','off','reload'):
    log=(folder/(tag+'.log')).read_text(errors='replace')
    assert 'Traced reflections: on' in log and 'Skipping authored' not in log
    assert 'Shutting down after' in log
blocks=log.split('Console: -runat ')
counts=[s.count('Authored surface ') for s in blocks]
assert counts[0]>0 and counts[1:]==[0]+counts[:1]*3 and 'Textures and ground reloaded.' in blocks[3]
assert 'mission 1' in blocks[4]
print('Reload',counts)
rows=[]
for n,name in zip(range(85,126,8),['Lit','Lighting','Lamp light','SSGI','Probes','SSR']):
    tick=f'.f{n:06}'
    on,off=[rgb(stage/f'office-{t}{tick}.bmp') for t in ('on','off')]
    prev=art/f'pbr-office-light01/live{tick}.bmp'
    paths=[folder/f'office-{t}{tick}.webp' for t in ('on','off')]
    for file in paths:rgb(file)
    rows.append(dict(Pass=name,Frame=n,OnOffMAD=diff(on,off),PreviousOnMAD=diff(rgb(prev),on),
                     Previous=prev.relative_to(art).as_posix(),On=paths[0].relative_to(art).as_posix(),
                     Off=paths[1].relative_to(art).as_posix()))
write(here/'office-validation.csv',rows)
for row in rows:print(row['Pass'],row['OnOffMAD'],row['PreviousOnMAD'])
