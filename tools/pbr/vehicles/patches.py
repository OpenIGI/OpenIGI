"""Show each vehicle page that the existing inspector resolves to a vehicle model."""
from capture import repo,here,Path,subprocess,re,sys
import csv,json
def read(path):
    with path.open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))

def run(stage,air=False,keys=None):
    d=stage/('air-patches' if air else 'patches')
    d.mkdir(parents=True,exist_ok=True)
    from bake import slots,families,armour
    selected_slots=[r for r in slots if r['Model'][:3] in (armour if air else families)]
    missing={r['Key'] for r in selected_slots}
    if keys:missing.intersection_update(keys)
    models={r['Model'] for r in selected_slots}
    eyes={2:'30794,-9229,42900',3:'5944,-13180,42720',6:'6047,21244,42720',7:'-1774,22254,42740'}
    if air:
        for v in json.loads((repo/'artifacts/ground-live/views.json').read_text()):
            eyes.setdefault(v['mission'],v['camera'].split()[1])
    plan=[]
    for category in ('world','model'):
        groups=read(here.parent/(category+'-slots.csv'))
        for m in ((3,7,8,6,11,10,13,12,2,1,4,5,9,14) if air else (2,6,7,3)):
            selected=[r for r in groups if int(r['Mission'])==m and r['Model'] in models and r['Key'] in missing]
            if not selected:continue
            base=d/f'{category}{m}'
            args=['dotnet',repo/'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll','-title','igi1',
                  '-mission',m,'-skipcutscene','-lockstep','-freecam','-campos',eyes[m],'-yaw',0,'-pitch','-1.55',
                  '-size','1536x864','-novsync','-nostreamline','-screenshot',base.with_suffix('.bmp'),
                  '+gfx_preset','high','+r_overrides',1,'+r_pbr',1,'+r_model_inspection',int(category=='model'),
                  '+con_log_verbosity','verbose','+r_time_of_day',11,'+r_weather_enabled',0,'+r_weather_force',0]
            t=64
            for page in sorted({int(r['Page']) for r in selected}):
                args+=['-runat',t,'r_world_inspection '+str(page),'-shotat',t+12,
                       '-runat',t+13,'r_material_labels 1','-shotat',t+15,
                       '-runat',t+16,'r_material_labels 0','-runat',t+17,'r_debug_view roughness',
                       '-shotat',t+19,'-runat',t+20,'r_debug_view albedo','-shotat',t+22,
                       '-runat',t+23,'r_debug_view normal','-shotat',t+25,'-runat',t+26,'r_debug_view 0']
                for r in selected:
                    if int(r['Page'])==page:plan.append(dict(key=r['Key'],model=r['Model'],slot=r['Slot'],view=base.stem,
                                                               cell=int(r['Cell']),page=page,frame=t+12))
                t+=28
            args+=['-frames',t]
            with base.with_suffix('.log').open('xb') as f:subprocess.run(list(map(str,args)),stdout=f,stderr=subprocess.STDOUT,cwd=repo,check=True)
            log=base.with_suffix('.log').read_text(errors='replace')
            assert 'Skipping vehicle' not in log
            for r in selected:
                k=r['Key']
                assert f'Vehicle finish {k} (' in log,k
                assert f"Inspection {(int(r['Page'])-1)*18+int(r['Cell'])} {k} {r['Model']} {r['Slot']} " in log,k
                missing.remove(k)
            print(category,m,len(selected),flush=True)
            (d/'plan.json').write_text(json.dumps(plan,indent=2))
    print('Shared pages checked on placed vehicles',sorted(missing))
if __name__=='__main__':run(Path(sys.argv[1]),'--air' in sys.argv,[k for k in sys.argv[2:] if k!='--air'])
