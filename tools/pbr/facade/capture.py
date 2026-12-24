"""Mission 1 security building and perimeter. Reproduce sunlight and identify each draw."""
from pathlib import Path
import re, json, subprocess, sys
root=Path(__file__).resolve().parents[3]
poses=[
 '5964.26 -13654.74 42584.57 1.38056 -.034907',
 '5964.26 -13654.74 42584.57 1.38056 .433',
 '5964.26 -13654.74 42584.57 1.38056 .078',
 '5964.26 -13654.74 42584.57 1.38056 -.299',
 '5969.52 -13657.40 42583.44 1.727 -.034',
 '5966.05 -13659.16 42583.6 .947 .082',
 '5969.5 -13655.8 42586.46 1.57 -.488']
perimeter_poses=[
 '6022.03 -13729.41 42582.97 1.563815 .020944',
 '6034.68 -13729.41 42582.97 1.563815 .020944',
 '6034.68 -13729.41 42584.72 1.5708 .139',
 '6034.68 -13729.41 42585.98 1.5708 -.376',
 '6033.86 -13732.54 42582.97 .67 .04',
 '6033.34 -13726.42 42582.97 2.455 -.18',
 '6031.73 -13734.33 42582.97 1.5708 -.018']
def run(stage,phase,preset,group='building',overlay=None):
    cameras={'building':poses,'perimeter':perimeter_poses}[group]
    stage.mkdir(exist_ok=True,parents=True)
    file=stage/phase
    args=['dotnet',root/'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll','-title','igi1','-mission',1,
          '-lockstep','-skipcutscene','-freecam','-size','1600x900','-novsync','-nostreamline','-screenshot',file.with_suffix('.bmp'),
          '+gfx_preset',preset,'+r_overrides',1,'+con_log_verbosity','verbose','+r_model_inspection',3,
          '+r_weather_enabled',0,'+r_weather_force',0,'+r_time_of_day',11]
    if overlay:args+=['-content',str(Path(overlay).resolve(strict=True))]
    if preset!='vanilla':args+=['+r_pbr',1]
    t=56
    for v in cameras:
        args+=['-runat',t,'camgoto '+v,'-runat',t+20,'campos','-shotat',t+21]
        if preset!='vanilla':
            args+=['-runat',t+22,'r_material_labels 2','-shotat',t+24,'-runat',t+25,'r_material_labels 0',
                   '-runat',t+26,'r_debug_view normal','-shotat',t+29,'-runat',t+30,'r_debug_view roughness',
                   '-shotat',t+33,'-runat',t+34,'r_debug_view 0']
        t+=36
    args+=['-frames',t+1]
    with file.with_suffix('.log').open('xb') as f:subprocess.run(list(map(str,args)),cwd=root,stdout=f,stderr=subprocess.STDOUT,check=True)
    log=file.with_suffix('.log').read_text(errors='replace')
    assert not re.search('Unknown command|Invalid value|Skipping authored',log)
    data=[dict(camera=c.splitlines()[0],frame=77+i*36,hits=re.findall('Inspector: HDHit (.+)',c)[:1])
          for i,c in enumerate(log.split('Camera: -campos ')[1:])]
    assert len(data)==len(cameras)
    file.with_suffix('.json').write_text(json.dumps(data,indent=2))
    print(data)
if __name__=='__main__':run(Path(sys.argv[1]),*sys.argv[2:])
