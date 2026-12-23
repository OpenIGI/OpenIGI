"""Make a compact offline comparison from three lockstep capture passes."""
import sys, json, csv
from pathlib import Path
import numpy as np
from PIL import Image

here=Path(__file__).resolve().parent
stage=Path(sys.argv[1])
out=here.parents[2]/'artifacts/ground-live'
out.mkdir(parents=True,exist_ok=True)
titles=['Water tower apron','Truck approach','Radar ridge','Tree line','Freight yard',
        'Rocky crest','Crash site','Hangar apron','Rail ballast','Verge by the train',
        'Snow under the pines','Cable station','Grassland','Underground paving']
notes=['Watch the gravel beside the fence and the concrete under the building shadow.',
       'Compare the dirt under the truck with the grassy bank on the left.',
       'Follow the green and brown slopes towards the radar dome.',
       'Look along the tyre track and the sunlit edge of the road.',
       'Check the worn ground on both sides of the crates.',
       'Compare the exposed rock with the grass on the crest.',
       'Inspect the packed snow beside the rotor shadow.',
       'Look for the transition from the icy foreground to the concrete apron.',
       'Watch the ballast beneath the wagon and the strip of soil in front of it.',
       'Compare grass in direct light and in the shadow of the train.',
       'Check the snow texture under the branches.',
       'Compare the stone surfaces below the arch. The wall uses its own material.',
       'Follow the grass and exposed gravel towards the foot of the hill.',
       'This level uses mesh floors. Check the grey lane and the stone strip on its right.']
pages=[]
seen=set()
for mission in range(1,15):
    name=f'M{mission}'
    root=stage/'second' if mission==12 and (stage/'second').exists() else stage
    baseline='0' if (root/'0'/f'{name}.json').exists() and mission==12 else 'prior'
    if not (root/baseline/f'{name}.json').exists():baseline='0'
    paths=[root/baseline,root/'1',(stage/'final' if (stage/'final').exists() else root)/'2']
    info=[json.loads((p/f'{name}.json').read_text()) for p in paths]
    for entry in info:
        assert entry['camera']==info[0]['camera'] and entry['weather']==info[0]['weather']
        assert entry['rt']
    assert sorted(info[1]['ground'])==sorted(info[2]['ground'])
    seen.update(item.split('(')[1][:8] for item in info[1]['ground'])
    tick=95 if mission==1 else 172
    frames=[]
    for i,path in enumerate(paths):
        with Image.open(path/f'{name}.f{tick:06d}.bmp') as raw:
            image=raw.convert('RGB')
            assert image.size==(1280,720)
            image.save(out/f'{name}-{i}.webp',quality=94,method=4)
            frames.append(np.asarray(image,dtype='f'))
    def changed(a,b):
        d=abs(a-b).mean(2)
        return round(float((d[390:680,70:920]>4).mean())*100,1)
    changes=[changed(frames[a],frames[b]) for a,b in [(0,1),(0,2),(1,2)]]
    assert min(changes)>1,(name,changes)
    tiles=sum(' tile ' in k for k in info[1]['ground'])
    assert tiles==(0 if mission==14 else 12 if mission in (7,8,11,12) else 18)
    pages.append(dict(mission=mission,title=titles[mission-1],note=notes[mission-1],
                      frame=tick,baseline=baseline,ground=info[1]['ground'],tiles=tiles,
                      camera=info[1]['camera'][tick==172],weather=info[1]['weather'][tick==172],
                      differences=changes))
    print(name,changes,flush=True)
with (out.parent/'terrain-match/matches.csv').open(encoding='utf-8-sig') as f:
    rows=[r for r in csv.DictReader(f) if r['State']=='Active']
    assert seen=={r['Fingerprint'][:8] for r in rows}
    assert len(seen)==len(set(r['Fingerprint'] for r in rows))==77
with (here/'live.csv').open('w',encoding='utf-8',newline='') as f:
    w=csv.writer(f,lineterminator='\n')
    w.writerow(['Key','Name','Study','Family','HD','Scan','Secondary','PairedUploadsIn','BlendBase','ScanBase','Fingerprint',
                'Folder','HD colour','Normal gain','Dry roughness','Grain'])
    controls=json.loads((here/'controls.json').read_text())
    for r in rows:
        fingerprint=r['Fingerprint']
        path=here.parents[2]/'apps/OpenIGI.Composition/Assets/Ground'/fingerprint
        blend,scan=json.loads((path/'variants.json').read_text())
        uploads=[p['mission'] for p in pages if any(fingerprint[:8] in item for item in p['ground'])
                 and (r['Kind']!='Terrain' or p['mission']==int(r['Packs']))]
        assert uploads,r['Key']
        values=controls[r['Study']]
        w.writerow([r['Key'],r['Name'],r['Study'],r['Family'],r['HD_SHA256'],r['Primary'],r['Secondary'],
                    ' '.join(map(str,uploads)),blend['Base'],scan['Base'],fingerprint,
                    path.relative_to(here.parents[2]).as_posix(),values['HD colour'],values['Normal gain'],
                    values['Dry roughness'],values['Grain']])
(out/'views.json').write_text(json.dumps(pages,indent=2)+'\n')
html=(here/'review.html').read_text(encoding='utf-8')
(out/'index.html').write_text(html.replace('__PAGES__',json.dumps(pages)),encoding='utf-8')
