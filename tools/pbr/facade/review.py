"""Check actual uploads, matched poses and Vanilla pixels before removing raw frames."""
from pathlib import Path
import numpy as np
from PIL import Image
import sys,json
from capture import root,poses,perimeter_poses

stage=Path(sys.argv[1])
perimeter=sys.argv[2:3]==['perimeter']
if perimeter:poses=perimeter_poses
dest=root/'artifacts'/('perimeter-live' if perimeter else 'facade-live')
dest.mkdir(exist_ok=True)
assets=root/'apps/OpenIGI.Composition/Assets/Pbr'
records=[]
def load(phase,preset):
    return json.loads((stage/(phase+preset+'.json')).read_text())
def pixels(phase,preset,t):
    with Image.open(stage/f'{phase}{preset}.f{t:06}.bmp') as im:return np.array(im.convert('RGB'))
for preset in ('vanilla','high'):
    final=sys.argv[3] if len(sys.argv)>3 else 'final'
    a,b=load('old',preset),load(final,preset)
    assert len(a)==len(b)==len(poses)
    for i,(before,after) in enumerate(zip(a,b)):
        t=before['frame']
        assert t==after['frame'] and before['camera']==after['camera']
        changed=np.count_nonzero(np.any(pixels('old',preset,t)!=pixels('final',preset,t),axis=2))
        if preset=='vanilla':
            assert not changed,(i,changed)
            continue
        key,w,h,*flags=after['hits'][0].split()
        assert key==before['hits'][0].split()[0] and flags[:2]==['True','True']
        assert changed>500
        v=next(r for r in json.loads((assets/key/'variants.json').read_text()) if '/level1/' in r['Archive'])
        assert v['Revision']==(35 if perimeter else 34) and (int(w),int(h))==(v['Width']*v['MapScale'],v['Height']*v['MapScale'])
        record=dict(**after,previous=before['hits'][0],changed=int(changed),vanillaChanged=0)
        for tag,phase,offset in [('before','old',0),('after',final,0),('label',final,3),('normal',final,8),('roughness',final,12)]:
            file=dest/f'{i}-{tag}.webp'
            Image.fromarray(pixels(phase,preset,t+offset)).save(file,quality=95,method=3)
            record[tag]=file.name
        records.append(record)
expected={'311_01_1'} if perimeter else {'400_02_1','409_03_1','409_16_1'}
assert {r['hits'][0].split()[0] for r in records}==expected
(dest/'views.json').write_text(json.dumps(records,indent=2)+'\n')
print(len(records),'verified High and Vanilla pairs')
