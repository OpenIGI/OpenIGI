"""Compare native MEF slots in a diagnostic scene. No synthetic gameplay placements."""
from survey import *
import math,re,subprocess,sys
import numpy as np
from PIL import Image

def views(r,anchor):
    mesh=np.fromfile(art/'pbr-audit/geometry'/(r['Geometry']+'.bin'),'<f4').reshape(-1,3,5).astype(float)
    xyz=mesh[:,:,:3]
    normal=np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0])
    area=np.linalg.norm(normal,axis=1)
    valid=np.abs(np.linalg.det(mesh[:,1:,3:]-mesh[:,:1,3:]))>1e-8
    face=int(np.argmax(area*valid if (area*valid).max()>0 else area))
    assert area[face]>0
    n=normal[face]/area[face]
    tangent=np.cross(n,[0,0,1] if abs(n[2])<.9 else [0,1,0])
    tangent/=np.linalg.norm(tangent)
    gap=np.clip(math.sqrt(area[face])*1.3,.28,4.)
    for angle,slope in enumerate((.15,1.05)):
        offset=(n+slope*tangent)*gap
        f=-offset/np.linalg.norm(offset)
        eye=anchor+xyz[face].mean(0)+offset
        yield angle,' '.join(f'{v:.6f}' for v in [*eye,math.atan2(f[0],f[1]),np.clip(math.asin(f[2]),-1.55,1.55)])

def run(stage,out,m,group,mode):
    control=mode=='HD'
    exe=(stage/'hd' if control else root/'apps/OpenIGI.Desktop/bin/Release/net10.0')/'OpenIGI.Desktop.dll'
    base=stage/f'{out.name}-M{m}-{mode}'
    log=out/f'M{m}-{mode}.log'
    anchor=np.load(art/'pbr-views01'/f'M{m}.npz')['lens'][2:]+[0,0,20]
    args=['dotnet',exe,'-title','igi1','-mission',m,'-skipcutscene','-lockstep','-freecam','-size','960x540','-novsync',
          '-nostreamline','-screenshot',str(base)+'.bmp','+gfx_preset','high','+r_overrides',1,'+r_time_of_day',11,
          '-campos',','.join(map(str,anchor)),'-yaw',0,'-pitch',0,'+r_model_inspection',3,
          '+r_world_inspection',group[0]['Page'],'+r_model_cell',int(group[0]['Cell'])+1,'+con_log_verbosity','verbose']
    tick=65
    frames=[]
    for i,r in enumerate(group):
        if i:
            args+=['-runat',tick,'r_world_inspection 0','-runat',tick+1,'r_model_cell '+str(int(r['Cell'])+1),
                   '-runat',tick+2,'r_world_inspection '+r['Page']]
        for angle,pose in views(r,anchor):
            args+=['-runat',tick+3,'camgoto '+pose,'-shotat',tick+16,'-runat',tick+17,'r_material_labels 2',
                   '-shotat',tick+19,'-runat',tick+20,'r_material_labels 0','-runat',tick+21,'r_debug_view roughness',
                   '-shotat',tick+24,'-runat',tick+25,'r_debug_view 0']
            frames.append((r,angle,pose,tick))
            tick+=27
    with log.open('xb') as f:subprocess.run(list(map(str,args+['-frames',tick+2])),stdout=f,stderr=subprocess.STDOUT,check=True)
    data=log.read_text(errors='replace')
    assert 'Skipping authored' not in data
    blocks=re.split(r'Console: -runat [^\n]*camgoto ',data)[1:]
    hits=[re.findall(r'Inspector: HDHit (.+)',block)[-1] for block in blocks]
    assert len(hits)==len(frames),(m,len(hits))
    inspected={x['Key']:x for x in inspect(log,m)}
    result=[]
    for (r,angle,pose,t),hit in zip(frames,hits):
        key=r['Key']
        actual=inspected[key]
        fields=('Mission','Key','Model','Slot','Source','Archive','Entry','Width','Height','Page','Cell')
        assert all(str(actual[k])==r[k] for k in fields),(key,actual)
        assert actual['Authored']==str(not control)
        draw=re.findall(r'World: HDCell \d+ '+key+' '+r['Slot']+r' (\w+) (\d+)',data)
        assert draw,key
        item={k:r[k] for k in fields}
        item.update(Geometry=r['Geometry'],Collapsed=r['Collapsed'],Triangles=r['Triangles'],Blend=' '.join(sorted(set(x[0] for x in draw))),Angle=angle,Pose=pose)
        h=hit.split()
        if h[0]==key:assert h[1:5]==[r['Width'],r['Height'],'True',str(not control)]
        item[mode+'Hit']=h[0]
        for tag,n in [('Lit',16),('ID',19),('Rough',24)]:
            file=out/f'M{m}-{key}-{angle}-{mode}-{tag}.webp'
            with Image.open(str(base)+f'.f{t+n:06}.bmp') as img:
                assert img.size==(960,540)
                img.convert('RGB').save(file,quality=95,method=2)
            item[mode+tag]=file.relative_to(art).as_posix()
        result.append(item)
        print(m,key,angle,mode,h[0],flush=True)
    return result

if __name__=='__main__':
    stage=Path(sys.argv[1])
    out=art/('pbr-'+sys.argv[2])
    out.mkdir(exist_ok=True)
    for m in sys.argv[3:]:
        group=[r for r in records(here/'focus-queue.csv') if r['Mission']==m and r['Pass']=='model']
        live=run(stage,out,m,group,'PBR')
        hd=run(stage,out,m,group,'HD')
        write(out/f'M{m}.csv',[dict(a,**b) for a,b in zip(hd,live)])
