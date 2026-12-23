"""Sample the remaining world slots, avoiding intervening hulls and test-only LOD geometry."""
from focus import *
def additional(m,r):
    k=r['Key']
    found=poses(m)
    options=[v for v in records(here/'alternate-slots.csv') if v['Key']==k and v['Mission']==m] or [r]
    for v in options:
        model=v['Model']
        if not found[model] or check(v)['Collapsed']==check(v)['Triangles']:continue
        g=np.fromfile(art/'pbr-audit/geometry'/(v['Geometry']+'.bin'),'<f4').reshape(-1,3,5).astype(float)
        faces=g[:,:,:3]
        normal=np.cross(faces[:,1]-faces[:,0],faces[:,2]-faces[:,0])
        score=np.linalg.norm(normal,axis=1)
        score[np.abs(np.linalg.det(g[:,1:,3:]-g[:,:1,3:]))<1e-8]=0
        for index,org,rot in found[model][:4]:
            for face in np.argsort(-score)[:4]:
                if score[face]<1e-7:continue
                target=org+rot@faces[face].mean(0)
                n=rot@normal[face]/score[face]
                t=rot@(faces[face,1]-faces[face,0])
                t/=np.linalg.norm(t)
                gap=.21 if k.startswith(('614','601','702')) else .54
                for side,(a,b) in enumerate(((1,0),(1,.82),(-1,0),(-1,-.82))):
                    off=(a*n+b*t)*gap
                    eye=target+off
                    f=-off/np.linalg.norm(off)
                    pose=' '.join(f'{x:.6f}' for x in [*eye,math.atan2(f[0],f[1]),np.clip(math.asin(f[2]),-1.55,1.55)])
                    yield dict(Mission=m,Key=k,Model=model,Slot=v['Slot'],Geometry=v['Geometry'],
                               Instance=index,Side=side,Pose=pose,Width=r['Width'],Height=r['Height'])
def main(stage,tag,missions):
    folder=art/('pbr-'+tag)
    folder.mkdir(exist_ok=True)
    done={(r['Mission'],r['Key']) for r in records(here/'focus-poses.csv')}
    for m in missions:
        pending=[r for r in records(here/'focus-queue.csv') if r['Mission']==m and r['Pass']=='world' and (m,r['Key']) not in done]
        poses2=[]
        scan=[]
        for r in pending:
            if r['Key']=='716_01_1_argb8888':
                # Look at the nearest complete pair of rotor blades instead of the remote flight.
                f=poses(m)
                f[r['Model']]=[f[r['Model']][2]]
                poses2.extend(list(aim(r,f))[:1])
            else:scan+=list(additional(m,r))[:64]
        if scan:
            hits=run(stage,folder,m,scan,'probe')
            for k in dict.fromkeys(r['Key'] for r in scan):
                valid=[r for r,p in zip(scan,hits) if p['Matched'] and r['Key']==k]
                if not valid:continue
                poses2.append(valid[0])
                alt=next((v for v in valid[1:] if v['Side']%2!=valid[0]['Side']%2),None)
                if alt:poses2.append(alt)
        if poses2:
            for mode in ('hd','live'):run(stage,folder,m,poses2,mode)
if __name__=='__main__':main(Path(sys.argv[1]),sys.argv[2],sys.argv[3:])
