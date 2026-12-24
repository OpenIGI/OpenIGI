"""Bake the clear-weather layer from verified existing HD studies, never from a game frame.
Run Verify-HD.ps1 first. Use clear-prior.zip or a copy of the pre-refinement Release Assets/Pbr.
All source and map hashes are checked before switching a manifest.
"""
import json,csv,hashlib,sys,os,re,zipfile
from pathlib import Path
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
import numpy as np
from clear_profiles import family
from clear_surface import surface
import green_door
import fuel_tank
from facade import finish as facade
here=Path(__file__).resolve().parent
repo=here.parents[1]
assets=repo/'apps/OpenIGI.Composition/Assets/Pbr'
profiles=json.loads((here/'clear-profiles.json').read_text())
channels=('Base','Normal','ORM')
concrete_profiles=(facade.PERIMETER,facade.PROFILE,fuel_tank.CONCRETE)
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def data(p):
    with p.open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def write(path,rows):
    with path.open('w',newline='',encoding='utf-8') as f:
        out=csv.DictWriter(f,fieldnames=rows[0]);out.writeheader();out.writerows(rows)
def sub(v):
    return v['Source']+('/v'+str(v['Revision']) if v.get('Revision') else '')
def profile(row,rev=36):
    if row and rev in (34,35,36) and (kind:=facade.profile(row)):return kind
    if row and fuel_tank.matches(row):return fuel_tank.PROFILE if rev==32 else fuel_tank.CONCRETE
    if row and green_door.matches(row):return green_door.PROFILE
    return family(row) if row else None
def revision(v,kind):
    if kind in concrete_profiles:return 36
    if kind==fuel_tank.PROFILE:return 32
    return 31 if kind==green_door.PROFILE else 30+v.get('Revision',0)
def image(path,mode):
    with Image.open(path) as im:return np.asarray(im.convert(mode))
def bake(job):
    v,row,folder,output,category=job
    assert digest(repo/row['Source'])==row['Png']==v['Png'],row['Key']
    for channel in channels:assert digest(folder/(channel+'.png'))==v[channel],folder
    old=[image(folder/(c+'.png'),'RGBA' if c=='Base' else 'RGB') for c in channels]
    assert all(im.shape[:2]==(v['Height'],v['Width']) for im in old)
    if category in (fuel_tank.PROFILE,fuel_tank.CONCRETE):
        controls=fuel_tank.controls
        if category==fuel_tank.CONCRETE:controls=controls.parent/'concrete/controls.json'
        result=fuel_tank.finish(image(repo/row['Source'],'RGBA'),json.loads(controls.read_text()))
        old=[a.repeat(fuel_tank.SCALE,0).repeat(fuel_tank.SCALE,1) for a in old]
        assert all(a.shape==b.shape for a,b in zip(old,result))
    elif category in (facade.PROFILE,facade.PERIMETER):
        scale=facade.parts[row['Key']][2]
        result=facade.finish(row['Key'],image(repo/row['Source'],'RGBA'),old[2])
        old=[a.repeat(scale,0).repeat(scale,1) for a in old]
    elif category==green_door.PROFILE:
        result=green_door.finish(image(repo/row['Source'],'RGBA'),old[2],json.loads(green_door.controls.read_text()))
    else:
        result=surface(row,category,profiles[category],*old)
    assert np.array_equal(old[0][:,:,3],result[0][:,:,3])
    assert np.array_equal(old[2][:,:,[0,2]],result[2][:,:,[0,2]])
    length=np.linalg.norm(result[1].astype('f')/127.5-1,axis=2)
    assert np.max(abs(length-1))<.012,folder
    output.mkdir(exist_ok=True)
    stats={}
    for channel,new in zip(channels,result):
        path=output/(channel+'.png')
        Image.fromarray(new).save(path,compress_level=4)
        stats[channel]=digest(path)
    stats.update(OldRough=round(float(old[2][:,:,1].mean()/255),4),NewRough=round(float(result[2][:,:,1].mean()/255),4),
                 ColourMAD=round(float(abs(old[0][:,:,:3].astype('f')-result[0][:,:,:3]).mean()),3))
    return stats
def manifests(original):
    if original.is_dir():
        for f in sorted(original.glob('*/variants.json')):
            yield f.parent.name,json.loads(f.read_text())
    else:
        with zipfile.ZipFile(original) as z:
            for name in sorted(z.namelist()):
                assert re.fullmatch(r'\w+/variants.json',name)
                yield name.split('/')[0],json.loads(z.read(name))
def main(original,batch):
    verified=data(repo/'artifacts/pbr-audit/current.csv')
    assert len(verified)==1672 and all(r['State']=='verified' for r in verified)
    hd={(r['Png'],r['BGRA'] if r['Key'].startswith('M') else r['Source']) for r in verified}
    route={str((repo/r['Base']).parent.relative_to(assets).as_posix()):r for r in data(here/'bindings.csv')}
    allpaths={}
    seen=set()
    jobs={}
    records=[]
    for key,manifest in manifests(original):
        dst=assets/key/'variants.json'
        old=json.loads(dst.read_text())
        assert len(old)==len(manifest),key
        for v,current in zip(manifest,old):
            assert (v['Png'],v['Source']) in hd
            assert all(current[t]==v[t] for t in ('Source','Archive','Entry','Png')),key
            path=key+'/'+sub(v)
            row=route.get(path)
            kind=profile(row,32 if batch==7 else 36)
            if row is None:assert key=='208_03_1',key
            index=int(row['Mission']) if row else 1
            group=1 if index in (1,14) else 2 if index in (2,7,8,12) else 3
            if kind and (group==batch or (batch==4 and row['Name'] in ('Concrete apron','Grey slab floor')) or
                         (batch==5 and row['Name']=='Two tone cabin lining') or
                         (batch==6 and kind==green_door.PROFILE) or
                         (batch==7 and kind==fuel_tank.PROFILE) or
                         (batch==11 and kind in concrete_profiles) or
                         (batch==8 and kind==fuel_tank.CONCRETE) or
                         (batch==9 and kind==facade.PROFILE) or
                         (batch==10 and kind==facade.PERIMETER)) and path not in jobs:
                # Reserve distinct revision numbers for alternate finishes on identical bytes.
                out=assets/key/v['Source']/('v'+str(revision(v,kind)))
                jobs[path]=(v,row,assets/path,out,kind)
            allpaths.setdefault(dst,[]).append((path,v,current))
            seen.add(path)
    assert len(seen)==1246 and len(jobs)>0
    print('group',batch,'unique sets',len(jobs),flush=True)
    updates={}
    with ProcessPoolExecutor(max_workers=5) as pool:
        for i,(path,stats) in enumerate(zip(jobs,pool.map(bake,jobs.values(),chunksize=2))):
            updates[path]=stats
            if i%50==0:print('mapped',i+1,flush=True)
    for dst,items in allpaths.items():
        copies=[]
        edited=False
        for path,v,current in items:
            if path in updates:
                stats=updates[path]
                current=dict(v,Revision=revision(v,jobs[path][-1]),**{c:stats[c] for c in channels})
                if jobs[path][-1] in (fuel_tank.PROFILE,fuel_tank.CONCRETE):current['MapScale']=fuel_tank.SCALE
                if jobs[path][-1] in (facade.PROFILE,facade.PERIMETER):current['MapScale']=facade.parts[dst.parent.name][2]
                edited=True
            copies.append(current)
            row=route.get(path)
            revised=current.get('Revision',0)>=30
            category=profile(row,current.get('Revision'))
            active=dst.parent/sub(current)
            for c in channels:
                assert (active/(c+'.png')).is_file()
            if revised:
                with Image.open(active/'ORM.png') as im:rough=round(float(np.asarray(im)[:,:,1].mean()/255),4)
            else:rough=row['RoughMean'] if row else ''
            slot=row['Key'] if row else '208_03_1'
            if dst.parent.name=='Terrain':
                slot='M'+re.search(r'level(\d+)/',v['Archive'])[1]+'.'+str(v['Entry'])
            name='Enamelled fuel tank' if category==fuel_tank.PROFILE else row['Name'] if row else 'Earlier lamp backing'
            if category==fuel_tank.CONCRETE:name='Cast concrete tank' if current.get('Revision')==36 else 'Brushed concrete tank'
            records.append(dict(Key=slot,Name=name,
                Profile=category or 'Retained',Archive=v['Archive'],Entry=v['Entry'],Source=v['Source'],Png=v['Png'],
                Prior=path,Current=active.relative_to(assets).as_posix(),LiveRevision=current.get('Revision',0),
                PreviousRoughness=row['RoughMean'] if row else '',Roughness=rough,
                Status='Refined' if revised else ('Awaiting batch' if category else 'Retained'),
                **{'Prior'+c:v[c] for c in channels},**{c:current[c] for c in channels}))
        if edited:
            tmp=dst.with_suffix('.json.tmp')
            tmp.write_text(json.dumps(copies,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
            os.replace(tmp,dst)
    write(here/'clear-materials.csv',records)
    print('activated',len(updates),'sets',sum(r['Status']=='Refined' for r in records),'bindings',flush=True)
if __name__=='__main__':main(Path(sys.argv[1]),int(sys.argv[2]))
