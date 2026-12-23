"""Find real mission camera poses for the ambiguous inspection squares."""
from survey import *
from bind_world import check
import numpy as np
import math,sys,subprocess
from pathlib import Path

def poses(m):
    found=defaultdict(list)
    for line in (art/f'pbr-poses02/M{m}.log').read_text().splitlines():
        if 'World: HDPose ' not in line:continue
        ix,k,*coords=line.split('World: HDPose ')[1].split()
        a=np.array(coords,float)
        found[k].append((int(ix),a[:3],a[3:].reshape(3,3)))
    return found

def aim(r,found):
    key,model=r['Key'],r['Model']
    groups=[r]
    if r['Context']=='Collapsed UVs':
        groups=[x for x in records(here/'alternate-slots.csv') if x['Mission']==r['Mission'] and x['Key']==key]
        groups.sort(key=lambda x:check(x)['Triangles']-check(x)['Collapsed'],reverse=True)
    for group in groups:
        model=group['Model']
        if not found[model]:continue
        check(group)
        mesh=np.fromfile(art/'pbr-audit/geometry'/(group['Geometry']+'.bin'),'<f4').reshape(-1,3,5).astype(float)
        faces=mesh[:,:,:3]
        normal=np.cross(faces[:,1]-faces[:,0],faces[:,2]-faces[:,0])
        area=np.linalg.norm(normal,axis=1)
        uv=mesh[:,:,3:]
        usable=np.abs(np.linalg.det(uv[:,1:]-uv[:,:1]))>1e-8
        if not usable.any() or area.max()<1.e-6:continue
        face=int(np.argmax(area*usable))
        centre=faces[face].mean(0)
        n=normal[face]/area[face]
        dist=np.clip(math.sqrt(area[face])*1.9,.26,2.1)
        if key=='208_02_1':n,dist=np.array([.22,.14,-1.]),.66
        if key=='208_03_1':n,dist=np.array([.1,0.,-1.]),.84
        if key=='324_01_1':n,dist=np.array([.14,.6,-1.]),.59
        if key=='316_03_1':
            # Aim through the opening at the return, clear of the outer metal lip.
            centre=faces[0].mean(0)
            n,dist=np.array([.05,-1.,-.24]),.45
        if key=='455_04_1':dist=.85
        n=n/np.linalg.norm(n)
        tangent=np.cross(n,[0,0,1] if abs(n[2])<.9 else [0,1,0])
        tangent/=np.linalg.norm(tangent)
        for instance,(ix,org,rot) in enumerate(found[model][:2]):
            target=org+rot@centre
            for side,(a,b) in enumerate(((1,0),(1,.82),(-1,0),(-1,-.82))):
                offset=rot@(n*a+tangent*b)
                eye=target+offset*dist
                forward=-offset/np.linalg.norm(offset)
                yaw=math.atan2(forward[0],forward[1])
                pitch=math.asin(np.clip(forward[2],-1,1))
                pose=' '.join(f'{v:.6f}' for v in [*eye,yaw,np.clip(pitch,-1.55,1.55)])
                yield dict(Mission=r['Mission'],Key=key,Model=model,Slot=group['Slot'],Geometry=group['Geometry'],
                           Instance=ix,Side=side,Pose=pose,Width=r['Width'],Height=r['Height'])
        return

def run(stage,folder,m,plan,mode,hour=22):
    path=stage/f'{folder.name}-M{m}-{mode}'
    prefix=folder/f'M{m}-{mode}'
    assert not path.with_suffix('.log').exists()
    hd=mode.startswith('hd')
    exe=(stage/'hd' if hd else root/'apps/OpenIGI.Desktop/bin/Release/net10.0')/'OpenIGI.Desktop.dll'
    args=['dotnet',str(exe),'-title','igi1','-mission',m,'-lockstep','-skipcutscene','-freecam','-size',
          '768x432' if mode=='probe' else '960x540','-novsync','-nostreamline','+gfx_preset','high','+r_overrides','1',
          '+con_log_verbosity','verbose','+r_time_of_day',str(hour),'+r_model_inspection','3']
    if mode.endswith('off'):args+=['+r_lamp_emissive','0']
    if mode!='probe':args+=['-screenshot',str(path)+'.bmp']
    # Moving rotor transforms were sampled at tick 50. Match the ID tick exactly.
    first=36 if plan[0]['Key']=='716_01_1_argb8888' and mode!='probe' else 55
    start=first
    for i,r in enumerate(plan):
        args+=['-runat',start,'camgoto '+r['Pose']]
        if mode=='probe':
            args+=['-runat',start+1,'r_material_labels 2','-runat',start+3,'r_material_labels 0']
            start+=4
        else:
            args+=['-shotat',start+11,'-runat',start+12,'r_material_labels 2','-shotat',start+14,
                   '-runat',start+15,'r_material_labels 0','-runat',start+16,'r_debug_view roughness',
                   '-shotat',start+19,'-runat',start+20,'r_debug_view 0']
            start+=22
    switches=[]
    if mode=='live':
        for k in ('208_02_1','324_01_1','455_04_1'):
            r=next((v for v in plan if v['Key']==k),None)
            if not r:continue
            switches.append((r,start))
            args+=['-runat',start,'camgoto '+r['Pose'],'-shotat',start+11,
                   '-runat',start+12,'lamp_switch','-shotat',start+38,
                   '-runat',start+39,'r_material_labels 2','-shotat',start+41,
                   '-runat',start+42,'r_material_labels 0','-runat',start+43,'lamp_reset']
            start+=45
    with path.with_suffix('.log').open('xb') as f:
        subprocess.run(list(map(str,args+['-frames',start])),stdout=f,stderr=subprocess.STDOUT,check=True)
    lines=path.with_suffix('.log').read_text(errors='replace').splitlines()
    hits=[]
    log=[]
    for line in lines:
        if 'Skipping authored' in line:raise ValueError(line)
        if 'camgoto ' in line and 'Console: -runat ' in line:
            hits.append([])
            log.append(line)
        if 'Inspector: HDHit ' in line:
            hits[-1].append(line.split('HDHit ')[-1].split())
            log.append(line)
    assert len(hits)==len(plan)+len(switches) and all(hits),(m,len(hits),len(plan))
    prefix.with_suffix('.log').write_text('\n'.join(log))
    results=[]
    if mode!='probe':
        sources=sorted(path.parent.glob(path.name+'.f*.bmp'))
        assert len(sources)==3*(len(plan)+len(switches))
        subprocess.run(['magick','mogrify','-format','webp','-define','webp:method=2','-quality','96',*map(str,sources)],check=True)
    def frame(dt,tag):
        src=Path(str(path)+f'.f{dt:06d}.webp')
        dst=folder/f'M{m}-{mode}-{tag}.webp'
        with dst.open('xb') as out:out.write(src.read_bytes())
        return dst.relative_to(art).as_posix()
    for i,(r,h) in enumerate(zip(plan,hits)):
        hit,w,height,replaced,authored,glass,emission,depth=h[-1]
        ok=(hit,w,height,replaced,authored)==(r['Key'],r['Width'],r['Height'],'True',str(not hd))
        out=dict(**r,Hit=hit,Matched=ok,Glass=glass,Emission=emission,Depth=depth)
        if mode!='probe':
            for field,dt in [('Lit',11),('ID',14),('Rough',19)]:
                out[field]=frame(first+22*i+dt,f'{i}-{field}')
        results.append(out)
    write(prefix.with_suffix('.csv'),results)
    if switches:
        controls=[]
        for j,(r,tick) in enumerate(switches):
            hit,w,height,replaced,authored,glass,emission,depth=hits[len(plan)+j][-1]
            ok=(hit,w,height,replaced,authored)==(r['Key'],r['Width'],r['Height'],'True','True')
            controls.append(dict(**r,Hit=hit,Matched=ok,Emission=emission,Depth=depth,
                                 On=frame(tick+11,f'S{j}-on'),After=frame(tick+38,f'S{j}-after'),ID=frame(tick+41,f'S{j}-ID')))
        write(folder/f'M{m}-switch.csv',controls)
    print(m,mode,len(results),sum(r['Matched'] for r in results),'hits',flush=True)
    return results

if __name__=='__main__':
    stage,folder,mode,*missions=sys.argv[1:]
    stage=Path(stage)
    folder=art/('pbr-'+folder)
    folder.mkdir(exist_ok=True)
    targets=records(here/'focus-queue.csv')
    for m in missions:
        if mode=='probe':
            places=poses(m)
            plan=[v for r in targets if r['Mission']==m for v in aim(r,places)]
        else:
            plan=[v for v in records(here/'focus-poses.csv') if v['Mission']==m]
        if plan:
            for passname in (('hd','live') if mode=='pair' else (mode,)):
                run(stage,folder,m,plan,passname)
