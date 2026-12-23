"""Cross-check live uploads, original geometry, rendered inspection hits and both five-pass captures."""
from survey import *
import numpy as np
from PIL import Image
import sys, json, re
from collections import Counter

def frames(tag,kind,m,p):
    prefix=f'pbr-{tag}-{kind}01/M{m}.f'
    return [prefix+f'{64+(int(p)-1)*28+i:06}.webp' for i in [12,15,19,22,25]]

def capture(tag,kind,m,slots,pages=None):
    log=art/f'pbr-{tag}-{kind}01/M{m}.log'
    live={r['Key']:r for r in inspect(log,m)}
    assert len(live)==len(slots),(log,len(live),len(slots))
    samples=Counter()
    for line in log.read_text().splitlines():
        if 'World: Inspector sample ' in line:
            page,x,y,key,active=line.split('World: Inspector sample ')[-1].split()
            samples[int(page),key,active]+=1
    for row in slots:
        if pages is not None and int(row['Page']) not in pages:continue
        r=live[row['Key']]
        for field in ('Page','Cell','Archive','Source','Entry','Width','Height','Model','Slot','Blend'):
            assert str(r[field])==row[field],(m,r['Key'],field,r[field],row[field])
        if kind in ('live','housing','reflector'):
            expect=str(row['Action']!='effects')
            assert r['Authored']==expect,(m,r,'authoring')
            row['Samples']=samples[r['Page'],r['Key'],expect]
            assert row['Samples']>0,(m,r,'inspector')
        row['Live' if kind in ('housing','reflector') else kind.title()]=r['Authored']

def compare(tag,rows,retakes=None,kind='housing'):
    groups=defaultdict(list)
    for r in rows:groups[int(r['Mission']),int(r['Page'])].append(r)
    for (m,page),cells in groups.items():
        names=[frames(tag,k,m,page) for k in ('control','live')]
        if retakes and page in retakes[m]:
            names[1]=frames(tag,kind,m,1+retakes[m].index(page))
        for c in cells:
            c['BeforeID'],c['AfterID']=[group[1] for group in names]
        for j,channel in enumerate(('Lit','Inspector','Roughness','Albedo','Normal')):
            pair=[]
            for group in names:
                with Image.open(art/group[j]) as img:
                    assert img.size==(1536,864)
                    pair.append(np.array(img.convert('RGB'),dtype=np.uint8))
            # HUD content varies. Confirm an overlay is present on both frames, exclude it from the light metrics.
            if j==0:lit=pair
            if j==1:
                for a,b in zip(lit,pair):
                    assert (np.abs(a.astype(np.int16)-b)>32).sum()>5000,(m,page,tag)
                continue
            delta=np.abs(pair[0].astype(np.int16)-pair[1])
            for c in cells:
                idx=int(c['Cell'])
                x,y=round(768+253*(idx%6-2.5)),round(448+253*(idx//6-1))
                c[channel+'Diff']=round(float(delta[y-90:y+90,x-90:x+90].mean()),3)
        if page==1:print(tag,m,flush=True)

def main(tag):
    refresh='--refresh' in sys.argv and tag=='world'
    rows=records(here/(tag+('-evidence.csv' if refresh else '-bindings.csv')))
    bymission=defaultdict(list)
    for r in rows:bymission[int(r['Mission'])].append(r)
    assert len(bymission)==14
    retakes=defaultdict(list)
    if tag=='world' and (art/'pbr-world-housing01').is_dir():
        for r in records(here/'housing-pages.csv'):
            retakes[int(r['Mission'])].append(int(r['Page']))
    if not refresh:
        for m,slots in bymission.items():
            for kind in ('control','live'):capture(tag,kind,m,slots)
            if retakes[m]:capture(tag,'housing',m,slots,retakes[m])
        compare(tag,rows,retakes)
    if tag=='world' and (art/'pbr-world-reflector01').is_dir():
        retakes=defaultdict(list)
        for p in records(here/'reflector-pages.csv'):
            retakes[int(p['Mission'])].append(int(p['Page']))
        for m,slots in bymission.items():
            if retakes[m]:capture(tag,'reflector',m,slots,retakes[m])
        subset=[r for r in rows if int(r['Page']) in retakes[int(r['Mission'])]]
        revised=Counter()
        for key in ('208_03_1','316_03_1','455_03_1_argb8888'):
            variants=json.loads((root/'apps/OpenIGI.Composition/Assets/Pbr'/key/'variants.json').read_text())
            for r in rows:
                if r['Key']!=key:continue
                v,=[v for v in variants if all(v[f]==r[f] for f in ('Archive','Source','Entry','Png'))]
                assert v['Revision']==3 and v['HousingOn']==r['Model'] and r in subset
                r.update(Revision='3',Guess=v['Finish'])
                revised[key]+=1
        assert sum(revised.values())==28,revised
        print('Revised reflectors',revised)
        compare(tag,subset,retakes,'reflector')
    write(here/(tag+'-evidence.csv'),rows)
    print(tag,Counter((r['Control'],r['Live']) for r in rows))
    print('Weak changes in lit and roughness',sum(float(r['LitDiff'])<1 and float(r['RoughnessDiff'])<1 and r['Control']!=r['Live'] for r in rows))
    byid={(r['Mission'],r['Key'],r['Png']):r for r in rows}
    updates=[]
    for study in records(here/(tag+'-studies.csv')):
        r=byid[study['Mission'],study['Key'],study['Png']]
        if r['Action']=='effects':continue
        assert r['StudyId']==study['Id'] and r['Control']=='False' and r['Live']=='True',r
        i=int(r['StudyId'])
        label=f'W{(i-1)//18+1:02}'
        uv=json.loads((here/f'{label}.json').read_text())[str(i)]
        assert int(r['Triangles'])==uv['triangles']
        for view in ('HD','PBR'):assert (art/f'pbr-{label}-{view}.png').exists()
        cell=int(r['Cell'])
        note=f"{tag.title()} inspection page {r['Page']}, row {1+cell//6}, column {1+cell%6}. {r['Samples']} hits. Mean absolute change in the central square, lit {r['LitDiff']}/255, roughness {r['RoughnessDiff']}/255."
        if int(r['Collapsed']):note+=f" {r['Collapsed']} of {r['Triangles']} triangles have collapsed UVs."
        if r['Blend']!='Opaque':note+=' Check alpha and oblique views separately.'
        if tag=='model':note+=' Pack preview only. Check the original actor, weapon or alternate mesh pass.'
        updates.append(dict(Key=r['Key'],Png=r['Png'],Stage=tag+' grid - gameplay QA',Missions=r['Mission'],
                            Ids=r['AfterID'],Notes=note))
    keys={(r['Key'],r['Png']) for r in updates}
    review=[r for r in records(here/'review.csv') if (r['Key'],r['Png']) not in keys]+updates
    write(here/'review.csv',sorted(review,key=lambda r:(r['Key'],r['Png'])))
    print('New studies verified',len(updates))

if __name__=='__main__':
    for tag in [v for v in sys.argv[1:] if v!='--refresh'] or ('world','model'): main(tag)
