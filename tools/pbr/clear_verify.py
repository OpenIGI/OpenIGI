"""Validate PBR authoring inputs. ResExtract pack-materials checks archive readback."""
from pathlib import Path
import csv, hashlib, json, zipfile, re
from PIL import Image
here=Path(__file__).resolve().parent
repo=here.parents[1]
src=repo/'apps/OpenIGI.Composition/Assets/Pbr'
review=repo/'artifacts/pbr-clear01'
def read(p):
    with p.open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def check_model_finish(name,variant):
    from lift_fleet import missions, slots, CARS, PLATFORMS
    k=name.split('/')[0]
    assert k in CARS or k in PLATFORMS
    assert variant['ModelFinish'] is True
    assert variant['Archive'] in {f'missions/location0/level{m}/textures/level{m}.res' for m in missions(k)}
    folder=src.parent/'Vehicles'/('Model_'+k)
    spec=json.loads((folder/'finish.json').read_text())
    assert spec['Source']==variant['Source'] and spec['Png']==variant['Png']
    assert spec['PriorBase']==variant['Base'] and spec['Bindings']==slots(k)
    assert 'MapScale' not in spec
    dims=tuple(variant[axis]*variant.get('MapScale',1) for axis in ('Width','Height'))
    assert dims==(spec['Width'],spec['Height'])
    for channel in ('Base','Normal','ORM'):
        p=folder/spec['Source']/(channel+'.png')
        assert sha(p)==spec[channel],p
        with Image.open(p) as im:assert im.size==dims,p

def main():
    verified=read(repo/'artifacts/pbr-audit/current.csv')
    assert len(verified)==1672 and all(r['State']=='verified' for r in verified)
    hd={(r['Png'],r['BGRA'] if r['Key'].startswith('M') else r['Source']) for r in verified}
    rows=read(here/'clear-materials.csv')
    refs={(r['Archive'],r['Entry']):r for r in rows}
    assert len(refs)==len(rows)==7069
    seen={}
    checked=set()
    with zipfile.ZipFile(here/'clear-prior.zip') as archive:
        for name in archive.namelist():
            assert re.fullmatch(r'\w+/variants.json',name)
            before=json.loads(archive.read(name))
            after=json.loads((src/name).read_text(encoding='utf-8'))
            for old,new in zip(before,after,strict=True):
                key=new['Archive'],str(new['Entry'])
                assert key not in checked
                checked.add(key)
                r=refs[key]
                assert (new['Png'],new['Source']) in hd
                assert r['Png']==new['Png'] and r['Source']==new['Source']
                for field in set(old)|set(new):
                    if field=='ModelFinish':
                        check_model_finish(name,new)
                    elif field not in ('Revision','Base','Normal','ORM','MapScale'):
                        assert old.get(field)==new.get(field),(key,field)
                assert r['Status']==('Refined' if r['Current']!=r['Prior'] else 'Retained')
                for group,v,prefix in [('Current',new,''),('Prior',old,'Prior')]:
                    folder=name.split('/')[0]+'/'+v['Source']
                    if v.get('Revision'):folder+='/v'+str(v['Revision'])
                    assert r[group]==folder
                    for channel in ('Base','Normal','ORM'):
                        assert r[prefix+channel]==v[channel]
                        p=Path(folder)/(channel+'.png')
                        if (group,p) not in seen:
                            assert sha(src/p)==v[channel],p
                            scale=v.get('MapScale',1)
                            assert scale in (1,2,4) and ('MapScale' not in v or scale!=1)
                            with Image.open(src/p) as im:assert im.size==(v['Width']*scale,v['Height']*scale),p
                            seen[group,p]=v[channel]
                        assert seen[group,p]==v[channel]
    assert set(refs)==checked
    summaries=[]
    for m in range(1,15):
        local=[r for r in rows if f'/level{m}/' in r['Archive']]
        uv=read(review/f'M{m}-uv.csv')
        summaries.append(dict(Mission=m,LocalBindings=len(local),
            Refined=sum(r['Status']=='Refined' for r in local),
            Terrain=sum(r['Key'].startswith('M') for r in local),
            StudySlots=len(uv),Triangles=sum(int(r['Triangles']) for r in uv),
            CollapsedUV=sum(int(r['Collapsed']) for r in uv),
            ReversedUV=sum(int(r['NegativeArea']) for r in uv)))
    with (here/'clear-validation.csv').open('w',newline='') as f:
        w=csv.DictWriter(f,fieldnames=summaries[0]);w.writeheader();w.writerows(summaries)
    print('Verified',len(checked),'bindings,',sum(k[0]=='Current' for k in seen),'active map files.')
    print({k:sum(r[k] for r in summaries) for k in summaries[0] if k!='Mission'})
if __name__=='__main__':main()
