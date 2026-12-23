"""Paired stock/HD window, windscreen and canopy validation without forcing the preset's PBR setting."""
from capture import repo,Path,subprocess,re,sys,json
views={
  1:['5989.34 -13667.2 42583.37 0 .025','5992.13 -13666.2 42583.34 -.923 .042',
     '5989.37 -13661.18 42583.42 3.13 -.06','5965.6 -13681.6 42583.23 3.14 .032'],
  2:['31015.299439 -9230.091864 42800.500031 -1.471617 -0.273630',
     '31013.54 -9230.2 42798.30 -1.47162 .21'],
  3:['6027.802346 -13485.945900 42586.260156 1.168925 -0.223961']}
def run(stage,preset,m,hd,hour,pbr=None):
    file=stage/f'{preset}-{m}-{hd}-{hour}'
    if pbr is not None:file=file.with_name(file.name+'-pbr'+str(pbr))
    args=['dotnet',repo/'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll','-title','igi1','-mission',m,
          '-lockstep','-skipcutscene','-freecam','-size','1152x648','-novsync','-nostreamline','-screenshot',file.with_suffix('.bmp'),
          '+gfx_preset',preset,'+r_overrides',hd,'+con_log_verbosity','verbose',
          '+r_weather_enabled',0,'+r_weather_force',0,'+r_time_of_day',hour]
    if pbr is not None:args+=['+r_pbr',pbr]
    t=53
    for v in views[m]:
        args+=['-runat',t,'camgoto '+v,'-runat',t+20,'campos','-shotat',t+21]
        if preset!='vanilla':
            args+=['-runat',t+22,'r_debug_view glass','-shotat',t+26,'-runat',t+27,'r_debug_view 0',
                   '-runat',t+28,'r_material_labels 2','-shotat',t+31,'-runat',t+32,'r_material_labels 0']
            if pbr is not None:
                # The pane normal debug view isolates reflection direction from
                # the changed materials on objects in front of and behind it.
                args+=['-runat',t+32,'r_debug_view 25','-shotat',t+33,'-runat',t+34,'r_debug_view 0']
        t+=34
    args+=['-frames',t+1]
    with file.with_suffix('.log').open('xb') as f:subprocess.run(list(map(str,args)),cwd=repo,stdout=f,stderr=subprocess.STDOUT,check=True)
    log=file.with_suffix('.log').read_text(errors='replace')
    assert not re.search('Unknown command|Invalid value|Skipping ground|Skipping authored|Skipping vehicle',log)
    result=dict(camera=re.findall('Camera: -campos (.+)',log),panes=re.findall(r'Glazing: (\d+) pane draw',log),
                hits=re.findall('Inspector: HDHit (.+)',log))
    assert len(result['camera'])==len(views[m])
    file.with_suffix('.json').write_text(json.dumps(result,indent=2))
    print(file.stem,len(result['panes']),[s.split()[0] for s in result['hits'][:4]],flush=True)
if __name__=='__main__':
    stage=Path(sys.argv[1])
    stage.mkdir(exist_ok=True,parents=True)
    for task in sys.argv[2:]:
        preset,m,hd,hour,*pbr=task.split('-')
        run(stage,preset,int(m),int(hd),int(hour),*map(int,pbr))
