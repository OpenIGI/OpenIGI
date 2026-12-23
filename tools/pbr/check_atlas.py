"""Verify the paired inspector studies before adding new atlas evidence to review.csv."""
import csv, json, re
from pathlib import Path
import numpy as np
from PIL import Image

here=Path(__file__).resolve().parent
root=here.parents[1]
art=root/'artifacts'
with (here/'igi1-hd.csv').open(encoding='utf-8-sig') as file:
    catalog={r['Key']:r for r in csv.DictReader(file) if r['Check']=='Terrain atlas'}
with (here/'review.csv').open(encoding='utf-8-sig') as file:
    reviews=list(csv.DictReader(file))
existing={(r['Key'],r['Png']) for r in reviews}
evidence=[]
variants=json.loads((root/'apps/OpenIGI.Composition/Assets/Pbr/Terrain/variants.json').read_text())
for m in range(1,14):
    family=7 if m==7 else 8 if m in (8,11,12) else 2
    before='pbr-atlas-hd01' if m in (1,7,8) else 'pbr-atlas-hd02'
    after='pbr-atlas-live01'
    log=(art/after/f'M{m}.log').read_text()
    bound=re.findall(rf'Authored terrain missions/location0/level{m}/terrain/terrain.tex tile (\d+) \(512x512\)',log)
    count=18 if family==2 else 12
    if sorted(map(int,bound))!=list(range(count)):raise ValueError((m,bound))
    frames={}
    for folder in (before,after):
        for frame in (85,95,101,107,0):
            name=f'M{m}'+(f'.f{frame:06d}' if frame else '')+'.bmp'
            with Image.open(art/folder/name) as image:
                assert image.size==(1536,864)
                frames[folder,frame]=np.asarray(image.convert('RGB'))
    for i in range(count):
        key=f'M{m}.{i}'
        row=catalog[key]
        # Ignore seams and the sky. The camera pitch stops at -1.55.
        x,y=map(round,(768+126.6*(2*(i%6)-5),444-126.6*(2-2*(i//6))))
        crop=np.s_[y-109:y+109,x-109:x+109]
        def diff(f):
            return round(float(np.abs(frames[after,f][crop].astype(float)-frames[before,f][crop]).mean()),4)
        name=f'{after}/M{m}.f000095.bmp'
        entry=next(v for v in variants if v['Archive']==f'missions/location0/level{m}/terrain/terrain.tex' and v['Entry']==i)
        assert entry['Source']==row['Pixels'] and entry['Png']==row['Hash']
        data=dict(Key=key,Name=row['Guess'],Study=entry['Study'],Game=diff(85),Roughness=diff(101),Normal=diff(0),Albedo=diff(107),
                  HD=f'{before}/M{m}.f000085.bmp',PBR=f'{after}/M{m}.f000085.bmp',
                  Inspector=name,CyclesHD=f'pbr-atlas-cycles-01/HD{family}.png',
                  CyclesPBR=f'pbr-atlas-cycles-01/PBR{1 if m==1 else family}.png')
        for f in ('CyclesHD','CyclesPBR'):
            if not (art/data[f]).is_file():raise ValueError(data[f])
        if min(data['Normal'],data['Roughness'])==0:raise ValueError(data)
        evidence.append(data)
        if (key,row['Hash']) not in existing:
            reviews.append(dict(Key=key,Png=row['Hash'],Stage='atlas verified - landscape QA',Missions=str(m),Ids=name,
                Notes=f"{row['Guess']}. Tile {i}, row {1+i//6}, column {1+i%6} in the in-game inspection grid. Check landscape use, blending and weather separately."))
    print(m,count,'tiles, smallest roughness change',min(t['Roughness'] for t in evidence[-count:]))
for name,rows in [('atlas.csv',evidence),('review.csv',sorted(reviews,key=lambda r:(r['Key'],r['Png'])))]:
    with (here/name).open('w',newline='',encoding='utf-8') as file:
        writer=csv.DictWriter(file,list(rows[0]),quoting=csv.QUOTE_ALL)
        writer.writeheader()
        writer.writerows(rows)
