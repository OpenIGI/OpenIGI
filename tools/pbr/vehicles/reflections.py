"""Compare both sides of the M1 office window and the view back into each scene."""
import json
import re
import subprocess
import sys
from math import pi
from pathlib import Path

import numpy as np
from PIL import Image

repo = Path(__file__).resolve().parents[3]

poses = [
    (5989.37, -13663.02, 42583.42, 3.13, -.06),
    (5989.34, -13665.45, 42583.37, 0, .025),
    (5989.37, -13663.43, 42583.42, 2.45, .02),
    (5992.13, -13666.2, 42583.34, -.923, .042),
    (5989.37, -13661.18, 42583.42, 3.13, -.06),
    (5989.34, -13667.2, 42583.37, 0, .025),
]

def missing_pixels(base, frames):
    """View 23 marks hits lacking an albedo layer in magenta."""
    counts = []
    for row in frames:
        with Image.open(base.with_suffix(f".f{row['albedo']:06d}.bmp")) as image:
            rgb = np.asarray(image.convert('RGB'))
            missing = (rgb[..., 0] > 200) & (rgb[..., 1] < 55) & (rgb[..., 2] > 200)
            counts.append(int(missing.sum()))
    return counts


def run(stage, label, preset='high', hd=1, pbr=1):
    stage = stage.resolve()
    stage.mkdir(exist_ok=True, parents=True)
    game=stage/'game/OpenIGI.Desktop.dll'
    if not game.exists():game=repo/'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
    base=stage/label
    args=['dotnet',game,'-title','igi1','-mission',1,'-skipcutscene','-lockstep','-freecam',
          '-size','1152x648','-novsync','-nostreamline','-screenshot',base.with_suffix('.bmp'),
          '+gfx_preset',preset,'+r_overrides',hd,'+r_pbr',pbr,'+r_weather_enabled',0,
          '+r_weather_force',0,'+r_time_of_day',11,'+con_log_verbosity','verbose']
    t=55
    frames=[]
    for i,(x,y,z,yaw,pitch) in enumerate(poses):
        args+=['-runat',t,f'camgoto {x} {y} {z} {yaw} {pitch}','-runat',t+18,'campos']
        t+=20
        row={}
        for name,view in [('lit',0),('raw',21),('route',22),('albedo',23),('direction',24)]:
            args+=['-runat',t,'r_debug_view '+str(view),'-shotat',t+4]
            row[name]=t+4
            t+=5
        args+=['-runat',t,'r_debug_view 0','-runat',t+1,f'camgoto {x} {y} {z} {pi-yaw} {pitch}','-shotat',t+18]
        row['reverse']=t+18
        frames.append(row)
        t+=20
    args+=['-frames',t+1]
    with base.with_suffix('.log').open('xb') as f:
        subprocess.run(list(map(str,args)),stdout=f,stderr=subprocess.STDOUT,cwd=repo,check=True)
    log=base.with_suffix('.log').read_text(errors='replace')
    camera=re.findall('Camera: -campos (.+)',log)
    assert len(camera)==len(poses) and 'Unknown command' not in log
    counts = missing_pixels(base, frames)
    report = dict(camera=camera, frames=frames, missing_pixels=counts, preset=preset, hd=int(hd), pbr=int(pbr))
    base.with_suffix('.json').write_text(json.dumps(report, indent=2))
    print(label, len(camera), 'camera positions checked, missing pixels', counts)

if __name__=='__main__':run(Path(sys.argv[1]),*sys.argv[2:])
