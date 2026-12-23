"""Measure original game frames before making compact review copies. Run again to assemble the gallery."""
import csv,hashlib,json,sys,subprocess
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import numpy as np
from PIL import Image

here=Path(__file__).resolve().parent
out=here.parents[1]/'artifacts/pbr-clear01'
stage=Path(sys.argv[1])
modes={'Lit':0,'Inspector':3,'Roughness':9,'Normal':14,'Albedo':19,'Lighting':24,'Reflections':29}
def final_run(m,view):
    # The post-reboot run includes the final cabin paint and the interrupted M13.
    return 'batch5' if m in (12,13) and view=='Play' else 'batch3'
def suffix_for(view):
    return {'Play':'','Standing':'-standing'}.get(view,'-angles')
def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def compact(src,dst):
    if not dst.exists() or dst.stat().st_mtime<src.stat().st_mtime:
        subprocess.run(['magick',str(src),'-quality','96',str(dst)],check=True)
    with Image.open(dst) as im:assert im.size==(1152,648)
def compare(job):
    m,view,n,passname,old,new,i=job
    tag=f'M{m}-{view}-{passname}'
    info=dict(Mission=m,View=view,Pass=passname,Frame=n,Pose=old['poses'][i],Weather=old['weather'][i])
    pixels=[]
    for side,run,d in [('Before','before',old),('After',final_run(m,view),new)]:
        src=stage/(run+suffix_for(view))/f'M{m}.f{n:06}.bmp'
        dst=out/f'{tag}-{side}.webp'
        with Image.open(src) as im:
            assert im.size==(1152,648)
            pixels.append(np.asarray(im.convert('RGB'),dtype=np.int16))
        compact(src,dst)
        info[side]=dst.name
        info[side+'SHA256']=digest(src)
        info[side+'ID']=d['ids'][i][-1]
        info[side+'Uploads']=len(d['uploads'])
        info[side+'White']=round(float((pixels[-1].min(axis=2)>=250).mean()*100),3)
    diff=abs(pixels[1]-pixels[0])
    info.update(MAD=round(float(diff.mean()),3),Changed=round(float((diff.max(axis=2)>5).mean()*100),2))
    return info
def collect():
    jobs=[]
    for m in range(1,15):
        for views in [('Play',),('Wide','Close','Oblique'),('Standing',)]:
            suffix=suffix_for(views[0])
            latest=final_run(m,views[0])
            if not (stage/(latest+suffix)/f'M{m}.json').exists():continue
            frames=[]
            for run in ['before',latest]:
                raw=(stage/(run+suffix)/f'M{m}.json').read_bytes()
                (out/f'M{m}-{run}{suffix}.json').write_bytes(raw)
                frames.append(json.loads(raw))
            old,new=frames
            assert all('hour=11.000' in s and s.endswith('rain=False snow=False storm=False blizzard=False')
                       for s in new['weather'])
            assert len(new['poses'])==len(views) and old['uploads'] and new['uploads']
            assert sorted(old['uploads'])==sorted(new['uploads']),(m,views,'upload set')
            for key in ['mission','poses','weather','ids']:
                assert old[key]==new[key],(m,key,old[key],new[key])
            for i,view in enumerate(views):
                for name,offset in modes.items():
                    jobs.append((m,view,151+92*i+offset,name,old,new,i))
    with ThreadPoolExecutor(max_workers=3) as pool:
        rows=list(pool.map(compare,jobs))
    for r in rows:
        if r['Pass']=='Lit':print(r['Mission'],r['View'],r['Changed'],r['MAD'],r['AfterID'].split()[0],
              'different hit' if r['BeforeID'].split()[:5]!=r['AfterID'].split()[:5] else '')
    if len(rows)!=420:
        print(len(rows),'pairs available, waiting for all 420 pairs')
        return
    with (here/'clear-comparison.csv').open('w',newline='') as f:
        w=csv.DictWriter(f,fieldnames=rows[0])
        w.writeheader()
        w.writerows(rows)
    for m in range(1,15):
        for side in ['Before','After']:
            with Image.open(out/f'M{m}-wide-{side}.png') as im:assert im.size==(864,486)
    data={f"{r['Mission']}-{r['View']}-{r['Pass']}":[r[k] for k in ['Changed','MAD','BeforeID','AfterID','Pose']] for r in rows}
    page=(here/'clear.template.html').read_text(encoding='utf-8')
    (here/'clear.html').write_text(page.replace('/*DATA*/{}',json.dumps(data)),encoding='utf-8')
if __name__=='__main__':collect()
