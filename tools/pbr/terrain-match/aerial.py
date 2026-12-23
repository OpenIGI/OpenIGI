"""Matched aerial seam checks, with the terrain colour isolated from lighting."""
from capture import repo,exe,Path,subprocess,re,json,argparse
def run(dest,mission,modes):
    dest.mkdir(exist_ok=True,parents=True)
    file=dest/f'M{mission}'
    data=json.loads((repo/'artifacts/ground-live/views.json').read_text())
    x,y,z=map(float,data[mission-1]['camera'].split()[1].split(','))
    args=['dotnet',exe,'-title','igi1','-mission',mission,'-skipcutscene','-lockstep','-freecam','-size','1280x720',
          '-novsync','-nostreamline','-screenshot',file.with_suffix('.bmp'),'+gfx_preset','high',
          '+r_overrides',1,'+r_pbr',1,'+r_model_inspection',3,'+con_log_verbosity','verbose',
          '+r_weather_enabled',0,'+r_weather_force',0,'+r_time_of_day',11]
    t=55
    poses=[]
    for mode in modes:
        args+=['-runat',t-3,'r_ground '+str(mode)]
        for height,yaw,pitch in [(75,0,-1.56),(17,.32,-1.55),(9,.42,-.49)]:
            pose=f'{x} {y} {z+height} {yaw} {pitch}'
            args+=['-runat',t,'camgoto '+pose,'-runat',t+18,'campos','-shotat',t+19,
                   '-runat',t+20,'r_debug_view albedo','-shotat',t+24,'-runat',t+25,'r_debug_view 0']
            poses.append(dict(mode=mode,height=height,pose=pose,frame=t+19))
            t+=28
    args+=['-frames',t+1]
    with file.with_suffix('.log').open('xb') as f:
        subprocess.run(list(map(str,args)),stdout=f,stderr=subprocess.STDOUT,cwd=repo,check=True)
    log=file.with_suffix('.log').read_text(errors='replace')
    assert not re.search('Unknown command|Invalid value|Skipping ground|Skipping authored',log)
    cams=re.findall('Camera: -campos (.+)',log)
    assert len(cams)==len(poses) and 'Ground choices ' in log
    for p,c in zip(poses,cams):
        p['actual']=c
        assert (dest/f'M{mission}.f{p["frame"]+5:06d}.bmp').exists()
    file.with_suffix('.json').write_text(json.dumps(poses,indent=2))
    print(file.stem,len(poses),cams[0],flush=True)

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('stage',type=Path)
    p.add_argument('missions',type=int,nargs='+')
    p.add_argument('--modes',type=int,nargs='+',default=[1,2,0])
    opts=p.parse_args()
    for mission in opts.missions:run(opts.stage,mission,opts.modes)
