"""Paired first-person captures. Keep lossless frames on the temporary volume until measured."""
import argparse, csv, hashlib, json, re, subprocess
from pathlib import Path
here=Path(__file__).resolve().parent
repo=here.parents[1]
def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("stage",type=Path)
    parser.add_argument("run")
    parser.add_argument("missions",nargs="+",type=int)
    parser.add_argument("--build",type=Path,default=repo/'apps/OpenIGI.Desktop/bin/Release/net10.0')
    parser.add_argument("--angles",action="store_true")
    parser.add_argument("--standing",action="store_true")
    parser.add_argument("--vanilla",action="store_true")
    args=parser.parse_args()
    assert sum([args.vanilla,args.angles,args.standing])<=1
    folder=args.stage/args.run
    folder.mkdir(exist_ok=True)
    for m in args.missions:
        path=folder/f'M{m}'
        dest=path.with_suffix('.log')
        cmd=['dotnet',args.build/'OpenIGI.Desktop.dll','-title','igi1','-mission',m,'-skipcutscene','-lockstep','-size','1152x648','-novsync','-nostreamline','-screenshot',path.with_suffix('.bmp'),'+gfx_preset','vanilla' if args.vanilla else 'high','+r_overrides',1,'+r_time_of_day',11,'+con_log_verbosity','verbose']
        def at(t,s):cmd.extend(['-runat',t,s])
        def shot(t):cmd.extend(['-shotat',t])
        if args.vanilla:
            shot(85)
            cmd.extend(['-frames',88])
        else:
            cmd.extend(['+r_pbr',1,'+r_model_inspection',3,'+r_weather_force',0,'+r_weather_enabled',0])
            poses=[None]
            if args.standing:
                # Player placement snaps to walkable ground. The camera, HUD,
                # weapon and collision remain those of normal first-person play.
                positions={1:'5992.36 -13657.91 42583.4 -2.3545',
                           5:'-6002.45 -8606.95 44118.8 -1.87',
                           9:'5748.45 -12448.77 42607.24 2.65',
                           11:'28038.62 -13804.85 42918.7 -.2373'}
                at(85,'setpos '+positions[m])
            if args.angles:
                cmd.append('-freecam')
                with (here/'weather-plan.csv').open(encoding='utf-8-sig') as f:
                    poses=[r['Pose'] for r in csv.DictReader(f) if int(r['Mission'])==m]
            for i,pose in enumerate(poses):
                t=151+92*i
                if pose:at(t-56,'camgoto '+pose)
                at(t-1,'campos')
                shot(t)
                at(t+1,'r_material_labels 2')
                shot(t+3)
                at(t+5,'r_material_labels 0')
                for j,mode in enumerate(('roughness','normal','albedo','lighting','ssr')):
                    at(t+6+j*5,'r_debug_view '+mode)
                    shot(t+9+j*5)
                at(t+31,'r_debug_view none')
            cmd.extend(['-frames',t+34])
        with dest.open('xb') as f:
            subprocess.run(list(map(str,cmd)),cwd=repo,stdout=f,stderr=subprocess.STDOUT,check=True)
        log=dest.read_text(errors='replace')
        assert not re.search('Skipping authored|Unknown command|Invalid value|needs a free camera',log),dest
        uploads=re.findall(r'Authored (?:model )?surface (\S+) \((\d+x\d+)\)',log)
        if args.vanilla:
            with (here/'vanilla.csv').open(encoding='utf-8-sig') as f:ref=next(r['Control'] for r in csv.DictReader(f) if int(r['Mission'])==m)
            assert not uploads and hashlib.sha256(path.with_suffix('.f000085.bmp').read_bytes()).hexdigest().upper()==ref,m
            print('Vanilla identical',m,flush=True)
            continue
        states=re.findall(r'Camera: Conditions (.+)',log)
        if args.standing:assert 'Camera: Standing at ' in log,dest
        cameras=re.findall(r'Camera: (-campos .+)',log)
        ids=[re.findall('Inspector: HDHit (.+)',s) for s in log.split('Camera: Conditions ')[1:]]
        assert len(states)==len(cameras)==len(poses) and all(s.endswith('rain=False snow=False storm=False blizzard=False') for s in states),states
        assert uploads and 'Traced reflections: on' in log and all(ids),dest
        assert len(list(folder.glob(f'M{m}.f*.bmp')))==len(poses)*7
        row=dict(mission=m,poses=cameras,weather=states,ids=ids,uploads=uploads)
        path.with_suffix('.json').write_text(json.dumps(row,indent=2))
        print(args.run,m,len(uploads),[i[-1] for i in ids],flush=True)
if __name__=='__main__':main()
