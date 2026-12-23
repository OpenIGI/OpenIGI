"""Exercise vehicle finishes in the actual High and Vanilla render paths."""
from capture import repo,cameras,Path,subprocess,re,sys

def run(stage,preset,air=False):
    d=stage/'conditions'
    d.mkdir(parents=True,exist_ok=True)
    file=d/preset
    hour={'dusk':18.5,'midnight':0}.get(preset,11)
    if air:
        from flight import cameras as flights
        poses={(c['model'][:3],c['angle']):c['pose'] for c in flights('7')}
        front,nose=poses['614','front'],poses['700','cockpit']
        mission,key=7,'700_01_1'
    else:
        front,nose=[c['pose'] for c in cameras('2') if c['model']=='610_01_1' and c['angle'] in ('front','nose')]
        mission,key=2,'600_03_1'
    args=['dotnet',repo/'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll','-title','igi1','-mission',mission,
          '-lockstep','-skipcutscene','-freecam','-size','1152x648','-novsync','-nostreamline','-screenshot',file.with_suffix('.bmp'),
          '+gfx_preset','vanilla' if preset=='vanilla' else 'high','+r_overrides',1,'+con_log_verbosity','verbose',
          '+r_weather_enabled',0,'+r_weather_force',0,'+r_time_of_day',hour]
    def shot(t,pose,*cmds):
        args.extend(['-runat',t,'camgoto '+pose])
        for i,cmd in enumerate(cmds):args.extend(['-runat',t+1+i,cmd])
        args.extend(['-runat',t+28,'campos','-shotat',t+29])
    shot(54,front if preset=='dusk' else nose)
    if preset=='high':
        shot(90,front,'r_debug_view probes')
        shot(128,nose,'r_debug_view ssr')
        shot(166,front,'r_debug_view 0','r_weather_enabled 1','r_weather_force 1','r_weather_kind rain','r_blizzard 0')
        shot(204,nose,'r_weather_kind snow','r_blizzard 1')
        shot(242,nose,'r_weather_enabled 0','r_weather_force 0','r_blizzard 0','toggle r_pbr')
        shot(280,nose,'toggle r_pbr')
        shot(318,nose,'r_overrides 0')
        shot(356,nose,'r_overrides 1')
        shot(394,nose,'overrides')
        args.extend(['-runat',432,f'mission {mission}'])
        shot(530,nose)
        if air:
            shot(570,poses['713','front'])
            shot(608,poses['713','front'],'r_weather_enabled 1','r_weather_force 1','r_weather_kind snow')
    args+=['-frames',(642 if air else 565) if preset=='high' else 88]
    with file.with_suffix('.log').open('xb') as f:subprocess.run(list(map(str,args)),cwd=repo,stdout=f,stderr=subprocess.STDOUT,check=True)
    log=file.with_suffix('.log').read_text(errors='replace')
    print(preset,log.count(f'Vehicle finish {key} ('),re.findall('Camera: Conditions (.*)',log),flush=True)
    assert not re.search('Unknown command|Invalid value|Skipping authored|Skipping vehicle',log)
    if preset=='vanilla':assert 'Materials: Vehicle finish ' not in log
    elif preset=='high':
        assert log.count(f'Vehicle finish {key} (')>=3
        assert 'rain=True' in log and 'blizzard=True' in log
        assert 'r_pbr 1 -> 0' in log and 'r_pbr 0 -> 1' in log
    else:assert f'Conditions M{mission} hour={hour:.3f}' in log
if __name__=='__main__':
    for preset in sys.argv[2:]:
        if preset!='--air':run(Path(sys.argv[1]),preset,'--air' in sys.argv)
