"""Verify catalog and live bindings, then cache normal and roughness estimates by PNG hash."""
from survey import root,here,art,records,write
from pathlib import Path
import sys,hashlib
from collections import defaultdict
import numpy as np
from PIL import Image
sys.path.insert(0,str(here.parent/'texture-forge'))
from texture_forge import models,runner

refs={(r['Key'],r['Hash']):r for r in records(here/'igi1-hd.csv')}
current={(r['Key'],r['Png']):r for r in records(art/'pbr-audit/current.csv') if r['State']=='verified'}
tag='model' if '--models' in sys.argv else 'world'
allslots=records(here/f'{tag}-geometry.csv')
targets=here/f'{tag}-studies.csv'
if not targets.exists():
    known={(r['Key'],r['Png']) for r in records(here/'review.csv')}
    if tag=='model':
        known.update((r['Key'],r['Png']) for r in records(here/'world-geometry.csv'))
    chosen={}
    for r in allslots:
        identity=r['Key'],r['Png']
        if refs[identity]['Check']=='Special pass' or r['Key'].split('_')[0] in ('1000','1002','1005','1007','1008','1010','1013','1797','1798','1799'):continue
        if identity in known or identity in chosen or not r['Geometry']:continue
        chosen[identity]=r
    write(targets,[dict(Id=i,**chosen[k]) for i,k in enumerate(sorted(chosen),721 if tag=='model' else 1)])
cache=art/'pbr-audit/world-guides'
cache.mkdir(exist_ok=True,parents=True)
tasks=defaultdict(list)
for r in records(targets):
    k=r['Key'],r['Png']
    if refs[k]['Check']=='Special pass':continue
    f=art/'material-audit'/r['Image']
    if (r['Source']!=current[k]['Source'] or hashlib.sha256(f.read_bytes()).hexdigest().upper()!=r['Png']
        or r['Image']!=refs[k]['Image']):raise ValueError(k)
    if not (cache/(r['Png']+'.npz')).exists():
        tasks[int(r['Width']),int(r['Height'])].append(r)
if '--list' in sys.argv:sys.exit(0)
from contextlib import ExitStack
with ExitStack() as stack:
    nets={}
    for kind in ('normal','roughness'):
        spec=models.lookup(kind)
        path=models.cache_root()/spec.filename
        if hashlib.sha256(path.read_bytes()).hexdigest()!=spec.sha256:raise ValueError(path)
        nets[kind]=stack.enter_context(runner.Runner(path,half=False))
    for (w,h),group in sorted(tasks.items(),key=lambda item:item[0][0]*item[0][1]):
        step=min(24,max(1,2097152//(w*h)))
        for i in range(0,len(group),step):
            batch=group[i:i+step]
            pics=[]
            wrap=[]
            for r in batch:
                with Image.open(art/'material-audit'/r['Image']) as im:
                    assert im.size==(w,h)
                    pics.append(np.asarray(im.convert('RGB'),dtype=np.float32)/255)
                uv=np.fromfile(art/'pbr-audit/geometry'/(r['Geometry']+'.bin'),dtype='<f4').reshape(-1,5)[:,3:]
                wrap.append(tuple(bool(v>1.02) for v in np.ptp(uv,axis=0)))
            ns=nets['normal'].run(pics,wrap=wrap)
            rs=nets['roughness'].run(pics,wrap=wrap)
            for row,n,r,t in zip(batch,ns,rs,wrap):
                xy=(n[:,:,:2]*2-1)*np.array([1,-1],dtype=np.float32)
                np.savez_compressed(cache/(row['Png']+'.npz'),xy=np.rint(np.clip(xy,-1,1)*127).astype(np.int8),
                    dry=np.rint(np.clip(r.mean(axis=2),0,1)*255).astype(np.uint8),wrap=t,png=row['Png'])
        print(w,h,len(group),flush=True)
