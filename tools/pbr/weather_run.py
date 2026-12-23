"""Collect paired lit/ID frames and GPU diagnostics. Raw BMPs go into a new staging folder."""
from survey import *
import subprocess,sys,time,re
from PIL import Image
conditions=[('Sun',11,'clear'),('Dusk',18.5,'clear'),('Midnight',0,'clear'),('Rain',11,'rain'),('Blizzard',11,'snow')]
def main(run,missions):
    out=art/('pbr-'+run)
    out.mkdir(exist_ok=True)
    stage=out/'raw'
    stage.mkdir(exist_ok=True)
    exe=root/'apps/OpenIGI.Desktop/bin/Release/net10.0/OpenIGI.Desktop.dll'
    for m in missions:
        group=[r for r in records(here/'weather-plan.csv') if r['Mission']==m]
        assert len(group)==3
        base=stage/f'M{m}'
        dest=out/f'M{m}.log'
        assert not dest.exists() and not list(stage.glob(f'M{m}.*'))
        args=['dotnet',exe,'-title','igi1','-mission',m,'-skipcutscene','-lockstep','-freecam','-size','960x540','-novsync',
              '-nostreamline','-screenshot',str(base)+'.bmp','+gfx_preset','high','+r_overrides',1,'+r_weather_enabled',0,
              '+r_time_of_day',11,'+r_weather_force',1,'+r_blizzard',1,'+r_storm',1,'+r_perflog',1,'+r_model_inspection',3,
              '+con_log_verbosity','verbose']
        def command(t,s):args.extend(['-runat',t,s])
        benchmark=run!='conditions01'
        if benchmark:args.extend(['-benchmark',out/f'M{m}.json'])
        tick=90 if benchmark else 35
        frames=[]
        for name,hour,kind in conditions:
            command(tick,'settime '+str(hour))
            if kind=='rain':
                command(tick+1,'r_weather_kind rain')
                command(tick+2,'r_weather_enabled 1')
            if kind=='snow':command(tick+1,'r_weather_kind snow')
            for j,r in enumerate(group):
                command(tick+3,'camgoto '+r['Pose'])
                shot=tick+(37 if j==0 else 17)
                command(shot-1,'campos')
                args.extend(['-shotat',shot])
                command(shot+1,'r_material_labels 2')
                args.extend(['-shotat',shot+3])
                command(shot+4,'r_material_labels 0')
                tick=shot+5
                frames.append((r,name,hour,shot))
        duration=722 if benchmark else tick+2
        cmd=list(map(str,args+['-frames',duration]))
        samples=[]
        start=time.monotonic()
        def memory():
            result=subprocess.run(['nvidia-smi','--query-gpu=memory.used','--format=csv,noheader,nounits'],capture_output=True,text=True)
            return int(result.stdout.strip().splitlines()[0])
        before=memory()
        with dest.open('xb') as f:
            p=subprocess.Popen(cmd,stdout=f,stderr=subprocess.STDOUT)
            while p.poll() is None:
                samples.append(memory())
                try:p.wait(timeout=1)
                except subprocess.TimeoutExpired:pass
        elapsed=time.monotonic()-start
        assert p.returncode==0,(m,p.returncode)
        log=dest.read_text(errors='replace')
        assert 'Skipping authored' not in log and 'Authored surface ' in log,m
        states=re.findall(r'Camera: Conditions M(\d+) hour=([\d.]+) sunless=(\w+) rain=(\w+) snow=(\w+) storm=(\w+) blizzard=(\w+)',log)
        poses=re.findall('Camera: (-campos .+)',log)
        assert len(poses)==len(states)==len(frames),(m,poses,states)
        blocks=log.split('Camera: Conditions ')[1:]
        data=[]
        for (r,name,hour,shot),pose,state,block in zip(frames,poses,states,blocks):
            assert state[0]==m and abs(float(state[1])-hour)<.1,(name,state)
            enclosed=m=='14'
            assert state[2]==str(enclosed),(m,name,state)
            expected=(str(not enclosed and name=='Rain'),str(not enclosed and name=='Blizzard'))
            assert state[3:]==expected*2,(m,name,state)
            ids=re.findall('Inspector: HDHit (.+)',block)
            assert ids
            hit,w,h,replaced,authored,glass,emission,depth=ids[-1].split()
            photos=[]
            for n in (shot,shot+3):
                raw=stage/f'M{m}.f{n:06}.bmp'
                path=out/(raw.stem+'.webp')
                with Image.open(raw) as image:
                    assert image.size==(960,540)
                    image.convert('RGB').save(path,quality=95,method=2)
                photos.append(path.relative_to(art).as_posix())
            data.append(dict(**r,Condition=name,ActualPose=pose,Hour=state[1],Sunless=state[2],Rain=state[3],Snow=state[4],
                             Hit=hit,Width=w,Height=h,Override=replaced,Authored=authored,Glass=glass,Emission=emission,Depth=depth,
                             Lit=photos[0],ID=photos[1]))
        write(out/f'M{m}.csv',data)
        gpu=re.search(r'GPU total avg ([\d.]+) ms  p95 ([\d.]+) ms  peak ([\d.]+) ms',log)
        stats=dict(Mission=m,Seconds=round(elapsed,2),Frames=duration,StartMiB=before,PeakAdapterMiB=max(samples),
                   GpuMeanMs=gpu[1] if gpu else '',GpuP95Ms=gpu[2] if gpu else '',GpuPeakMs=gpu[3] if gpu else '',
                   Traced='Traced reflections: on' in log,Uploads=log.count('Authored surface '))
        write(out/f'M{m}-perf.csv',[stats])
        print(stats,[r['Hit'] for r in data[:3]],flush=True)
if __name__=='__main__':main(sys.argv[1],sys.argv[2:])
