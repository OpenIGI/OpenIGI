"""Only transfer camera-space positions and UVs from the in-game inspection log."""
import base64, numpy as np,sys
from survey import *
from pathlib import Path
from collections import defaultdict

def extract(source,m,run):
    out=art/f'pbr-{run}'
    data=defaultdict(list)
    lens=None
    for line in (source/f'M{m}-live.log').read_text().splitlines():
        if 'World: HDLens ' in line:
            assert lens is None
            lens=list(map(float,line.split('World: HDLens ')[-1].split()))
        if 'World: HDMesh ' not in line:continue
        model,key,b=line.split('World: HDMesh ')[-1].split()
        vertices=np.frombuffer(base64.b64decode(b,validate=True),dtype='<f4').reshape(-1,3,5)
        assert np.isfinite(vertices).all()
        # Retain distant terrain and buildings as well as near off-axis shadow casters.
        z=vertices[:,:,2]
        keep=z.max(axis=1)>-3
        if keep.any():data[key].append(vertices[keep])
    assert lens and data
    ground=source/f'M{m}-ground.log'
    if (source/f'M{m}-horizon.log').exists():ground=source/f'M{m}-horizon.log'
    if ground.is_file():
        chunks=defaultdict(list)
        for line in ground.read_text().splitlines():
            if 'World: HDLens ' in line:
                camera=list(map(float,line.split('World: HDLens ')[-1].split()))
                assert np.allclose(lens,camera,rtol=0,atol=.0002),(lens,camera)
            if 'Terrain: HDGround ' not in line:continue
            chunk,tile,b=line.split('Terrain: HDGround ')[1].split()
            verts=np.frombuffer(base64.b64decode(b,validate=True),dtype='<f4').reshape(-1,3,6)
            chunks[chunk].append((tile,verts))
        assert chunks
        for passes in chunks.values():
            weights=np.stack([v[:,:,5].sum(axis=1) for _,v in passes])
            best=weights.argmax(axis=0)
            for n,(tile,v) in enumerate(passes):
                z=v[:,:,2]
                use=(best==n)&(z.max(axis=1)>-3)
                # Keep nearby off-camera occluders. Cull only distant patches wholly outside the expanded view.
                for axis in (0,1):
                    for sign in (-1,1):
                        use&=~(sign*v[:,:,axis]*lens[axis]>np.maximum(50.,z*1.28)).all(axis=1)
                if use.any():data[f'M{m}.{tile}'].append(v[use,:,:5])
    packed={}
    for k,arrays in data.items():
        a=np.concatenate(arrays)
        xyz=a[:,:,:3]
        # Coincident back skins can produce flicker in path tracing. Keep one face with its original UVs.
        sig=np.sort(np.ascontiguousarray(xyz).view('|V12').reshape(-1,3),axis=1)
        _,ix=np.unique(sig,axis=0,return_index=True)
        packed[k]=a[np.sort(ix)].reshape(-1,5)
    np.savez_compressed(out/f'M{m}.npz',lens=lens,**packed)
    print(m,len(packed),sum(len(a)//3 for a in packed.values()),flush=True)
if __name__=='__main__':
    source=Path(sys.argv[1])
    for m in sys.argv[2:]:extract(source,int(m),source.name)
