"""Verify the additional office slots using game records and real UVs."""
import json, csv, runpy
from survey import art,here,inspect,records,write
import numpy as np

rooms=json.loads((art/'pbr-audit/1-office/props.json').read_text())
groups=runpy.run_path(str(here/'office_props.py'))['groups']
reviews=records(here/'review.csv')
new=[]
def hits(name):
    return {r['Key']:r for r in inspect(art/f'pbr-fixtures-{name}01/M1.log',1)}
before,after=hits('hd'),hits('pbr')
pages=[int(r['Page']) for r in records(art/'pbr-audit/office-pages.csv')]
for group,items in groups.items():
    for k,title in items.items():
        slot=rooms[k]
        a,b=before[k],after[k]
        assert all(a[t]==b[t]==slot[t] for t in ('Archive','Source','Entry','Width','Height')),k
        assert (a['Page'],a['Cell'])==(b['Page'],b['Cell'])
        assert a['Authored']=='False' and b['Authored']=='True',k
        first=64+28*pages.index(b['Page'])
        uv=np.array(slot['Vertices'])[:,3:].reshape(-1,3,2)
        areas=np.linalg.det(uv[:,1:]-uv[:,:1])
        collapsed=int((abs(areas)<1e-8).sum())
        note=f"{title}. World inspection page {b['Page']}, row {1+b['Cell']//6}, column {1+b['Cell']%6}."
        if collapsed:note+=f' Source has {collapsed} collapsed UV triangles. Check edge response.'
        if b['Blend']=='Translucent':note+=' Check the separate translucent or window pass from an oblique angle.'
        new.append(dict(Key=k,Png=slot['Png'],Stage='integrated - further QA',Missions='1',
            Ids=f'pbr-fixtures-pbr01/M1.f{first+15:06d}.bmp',Notes=note))
assert len(new)==32
ids={(r['Key'],r['Png']) for r in new}
reviews=[r for r in reviews if (r['Key'],r['Png']) not in ids]+new
write(here/'review.csv',sorted(reviews,key=lambda r:(r['Key'],r['Png'])))
write(here/'office-props.csv',[dict(Key=k,Group=g,Name=name) for g,items in groups.items() for k,name in items.items()])
