"""Confirm that mapped frames do not steer reflections or stain clear panes."""
from pathlib import Path
import sys,json
import numpy as np
from PIL import Image

stage=Path(sys.argv[1])
dest=Path(__file__).resolve().parents[3]/'artifacts/perimeter-live'
dest.mkdir(exist_ok=True,parents=True)
def load(d,name):
    return json.loads((stage/d/(name+'.json')).read_text())

def frame(d,name,t):
    with Image.open(stage/d/f'{name}.f{t:06}.bmp') as f:return np.array(f.convert('RGB'))

records=[]
for name in ('high-1-1-11-pbr1','high-1-1-11-pbr0','high-1-0-11-pbr1',
             'high-1-1-22-pbr1','high-3-1-11-pbr1','high-3-1-11-pbr0'):
    old,new=[load(d,name) for d in ('gBefore','gAfter')]
    assert old['camera']==new['camera'] and old['panes'] and new['panes']
    for i,pose in enumerate(new['camera']):
        t=74+34*i
        a,b=[frame(d,name,t) for d in ('gBefore','gAfter')]
        count=int(np.count_nonzero(np.any(a!=b,axis=2)))
        assert (count==0)==(name.endswith('pbr0') or '-0-11-' in name),(name,t,count)
        row=dict(test=name,frame=t,camera=pose,changedPixels=count)
        if name.endswith('-1-11-pbr1'):
            reference=name[:-1]+'0'
            assert pose==load('gNormals',reference)['camera'][i]==load('gNormals',name)['camera'][i]
            n0,n1=[frame('gNormals',key,t+12) for key in (reference,name)]
            # Exclude HUD and background. Compare the pane interior without
            # requiring the lighting of the objects behind the glass to match.
            active=(n0.max(2)>100)&(n1.max(2)>100)
            assert active.sum()>500
            error=np.abs(n0.astype(float)-n1)[active].mean()
            row.update(normalError=round(float(error),5),normalSamples=int(active.sum()))
            assert error<1.0,(name,t,error)
        if count:
            for tag,pixels in [('old',a),('new',b)]:
                path=dest/f'glass-{name}-{t}-{tag}.webp'
                Image.fromarray(pixels).save(path,quality=95,method=3)
                row[tag]=path.name
        records.append(row)
(dest/'glass.json').write_text(json.dumps(records,indent=2)+'\n')
print(len(records),'paired frames,',sum(r['changedPixels']==0 for r in records),'unchanged controls')
print([r['normalError'] for r in records if 'normalError' in r])
