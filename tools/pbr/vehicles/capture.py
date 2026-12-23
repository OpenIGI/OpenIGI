"""Paired stock PBR and road vehicle inspections, with camera poses from the actual level."""
from pathlib import Path
import numpy as np
import sys,math,re,subprocess,json
here=Path(__file__).resolve().parent
repo=here.parents[2]
art=repo/'artifacts'
def cameras(m):
    lines=(art/f'pbr-poses02/M{m}.log').read_text(errors='replace').splitlines()
    chosen=set()
    for line in lines:
        if 'World: HDPose ' not in line:continue
        ix,k,*coords=line.split('World: HDPose ')[1].split()
        if not k.endswith('_01_1'):continue
        n=k[:3]
        if n not in ('600','602','603','604','610','611','616','617','618','621','622'):continue
        if n in chosen:continue
        chosen.add(n)
        origin=np.array(coords[:3],float)
        rotation=np.array(coords[3:],float).reshape(3,3)
        size={'616':4.7,'617':2.5,'604':2.1,'611':1.72,'618':2.2,'621':7}.get(n,3.8)
        height={'616':0,'617':0,'604':.83,'611':1.12,'618':.62,'621':3}.get(n,1.42)
        sign=-1 if n=='617' else 1
        shots=[('front',1.06,1.48,.46,.23),('rear',-1.11,-1.34,.42,-.33),
               ('side',-1.64,.15,.25,0),('nose',-.48,1.54,.12,.87)]
        if n=='621':shots=shots[:1]
        for tag,x,y,z,look in shots:
            eye=origin+rotation@np.array([size*x,size*y*sign,height+size*z])
            at=origin+rotation@np.array([0,look*sign*size,height if tag!='nose' else height*.79])
            f=at-eye
            f/=np.linalg.norm(f)
            pose=' '.join(f'{v:.6f}' for v in [*eye,math.atan2(f[0],f[1]),math.asin(f[2])])
            yield dict(model=k,instance=ix,angle=tag,pose=pose)

def run(stage,mode,m,views=cameras):
    path=stage/mode
    path.mkdir(exist_ok=True,parents=True)
    file=path/f'M{m}'
    cams=list(views(m))
    if not cams:return
    args=['dotnet',repo/'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll','-title','igi1','-mission',m,
          '-lockstep','-skipcutscene','-freecam','-size','1152x648','-novsync','-nostreamline','-screenshot',file.with_suffix('.bmp'),
          '+gfx_preset','high','+r_overrides',1,'+r_pbr',1,'+r_model_inspection',3,'+con_log_verbosity','verbose',
          '+r_weather_enabled',0,'+r_weather_force',0,'+r_time_of_day',11]
    t=54
    for cam in cams:
        args+=['-runat',t,'camgoto '+cam['pose'],'-runat',t+14,'campos','-shotat',t+15,
               '-runat',t+16,'r_material_labels 2','-shotat',t+18,'-runat',t+19,'r_material_labels 0',
               '-runat',t+20,'r_debug_view roughness','-shotat',t+23,'-runat',t+24,'r_debug_view 0']
        cam['frame']=t+15
        t+=26
    args+=['-frames',t+1]
    with file.with_suffix('.log').open('xb') as f:subprocess.run(list(map(str,args)),cwd=repo,stdout=f,stderr=subprocess.STDOUT,check=True)
    log=file.with_suffix('.log').read_text(errors='replace')
    assert not re.search('Unknown command|Invalid value|Skipping authored|Skipping vehicle',log),file
    chunks=log.split('Camera: -campos ')[1:]
    assert len(chunks)==len(cams),(len(cams),len(chunks))
    for c,chunk in zip(cams,chunks):
        c['actual']=chunk.splitlines()[0]
        c['hit']=re.findall('Inspector: HDHit (.+)',chunk)[:1]
        assert 'rain=False snow=False storm=False blizzard=False' in chunk
        assert (path/f'M{m}.f{c["frame"]:06d}.bmp').exists()
    file.with_suffix('.json').write_text(json.dumps(cams,indent=2))
    print(mode,m,len(cams),len([c for c in cams if c['hit']]),flush=True)
if __name__=='__main__':
    for m in sys.argv[3:]:run(Path(sys.argv[1]),sys.argv[2],m)
