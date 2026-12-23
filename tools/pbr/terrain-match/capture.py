"""Paired first person and debug captures. Pass a new directory on a drive with temporary space."""
from pathlib import Path
import argparse, subprocess, re, json

here = Path(__file__).resolve().parent
repo = here.parents[2]
exe = repo/'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
# Extra walking positions put the ground in view at missions with a vehicle or high ledge at spawn.
standing = {
    1:'5992.36 -13657.91 42583.4 -2.3545',
    5:'-6002.45 -8606.95 44118.8 -1.87',
    8:'11230 35526 42797.8 -1.55',
    9:'5748.45 -12448.77 42607.24 2.65',
    11:'28038.62 -13804.85 42918.7 -.2373',
    12:'27402 -10296 43835 0',
}
def run(dest,mode,mission):
    base=dest/f'M{mission}'
    dest.mkdir(parents=True,exist_ok=True)
    logfile=base.with_suffix('.log')
    args=['dotnet',exe,'-title','igi1','-mission',mission,'-skipcutscene','-lockstep','-size','1280x720',
          '-novsync','-nostreamline','-screenshot',base.with_suffix('.bmp'),'+gfx_preset','high',
          '+r_overrides',1,'+r_pbr',1,'+r_model_inspection',3,'+con_log_verbosity','verbose',
          '+r_weather_enabled',0,'+r_weather_force',0,'+r_time_of_day',11]
    if mode!='prior':args+=['+r_ground',mode]
    args+=['-runat',94,'campos','-shotat',95]
    if mission in standing:args+=['-runat',100,'setpos '+standing[mission]]
    args+=['-runat',171,'campos','-shotat',172,'-runat',173,'r_material_labels 2','-shotat',176,
           '-runat',177,'r_material_labels 0']
    for j,view in enumerate(['albedo','normal','roughness','lighting','ssr']):
        args+=['-runat',178+6*j,'r_debug_view '+view,'-shotat',182+6*j]
    args+=['-frames',210]
    with logfile.open('xb') as f:
        subprocess.run(list(map(str,args)),stdout=f,stderr=subprocess.STDOUT,cwd=repo,check=True)
    log=logfile.read_text(errors='replace')
    assert not re.search('Unknown command|Invalid value|Skipping authored|Skipping ground',log),logfile
    camera=re.findall(r'Camera: (-campos .+)',log)
    weather=re.findall(r'Camera: Conditions (.+)',log)
    assert len(camera)==len(weather)==2 and all('rain=False snow=False storm=False blizzard=False' in w for w in weather)
    assert len(list(dest.glob(f'M{mission}.f*.bmp')))==8
    ground=re.findall(r'Ground choices (.+)',log)
    assert mode=='prior' or ground,logfile
    result=dict(camera=camera,weather=weather,ground=ground,inspector=re.findall('Inspector: HDHit (.+)',log)[-1:],
                placed='Standing at ' in log,rt='Traced reflections: on' in log)
    base.with_suffix('.json').write_text(json.dumps(result,indent=2))
    print(mode,mission,len(ground),camera[1],result['placed'],flush=True)
if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('stage',type=Path)
    p.add_argument('mode',choices=['prior','0','1','2'])
    p.add_argument('missions',type=int,nargs='+')
    opts=p.parse_args()
    for mission in opts.missions:
        run(opts.stage/opts.mode,opts.mode,mission)
