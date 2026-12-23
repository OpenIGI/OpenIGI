"""Resolve slot-space maps only for exact, byte-verified HD art, without replacing existing revisions."""
from survey import *
import numpy as np
import json
from collections import Counter

def signature(r):
    return r['Png'],r['Source'],int(r['Width']),int(r['Height'])

def check(r):
    geom=(art/'pbr-audit/geometry'/(r['Geometry']+'.bin')).read_bytes()
    assert hashlib.sha256(geom).hexdigest().upper()==r['Geometry']
    tris=np.frombuffer(geom,'<f4').reshape(-1,3,5)
    assert np.isfinite(tris).all()
    uv=tris[:,:,3:].astype(float)
    det=np.linalg.det(uv[:,1:]-uv[:,:1])
    return dict(Triangles=len(uv),Mirrored=int((det<0).sum()),Collapsed=int((np.abs(det)<1e-8).sum()),
                RepeatU=np.ptp(uv[:,:,0])>1.02,RepeatV=np.ptp(uv[:,:,1])>1.02)

if __name__=='__main__':
    import sys
    plan=records(here/('model-geometry.csv' if '--models' in sys.argv else 'world-geometry.csv'))
    bykey=defaultdict(list)
    for r in plan:bykey[r['Key']].append(r)
    updates={}
    effects=set()
    if '--models' in sys.argv:
        included={(r['Key'],r['Png']) for r in records(here/'world-geometry.csv')}
        for r,code in zip(records(here/'model-studies.csv'),(here/'model-finishes.txt').read_text().split(),strict=True):
            if code!='special99':included.add((r['Key'],r['Png']))
        effects={(r['Key'],r['Png']) for r in plan}-included
    audit=[]
    paths=root/'apps/OpenIGI.Composition/Assets/Pbr'
    total=Counter()
    for key,slots in bykey.items():
        path=paths/key/'variants.json'
        variants=json.loads(path.read_text()) if path.exists() else []
        original=variants.copy()
        for row in slots:
            stats=check(row)
            if (key,row['Png']) in effects:
                total['effects']+=1
                audit.append(dict(**row,**stats,Action='effects',StudyId='',Revision=''))
                continue
            choices=[v for v in original if signature(v)==signature(row)]
            same=[v for v in variants if v['Archive']==row['Archive'] and v['Entry']==row['Entry']]
            if same:
                assert len(same)==1 and signature(same[0])==signature(row),key
                chosen=same[0]
                action='existing'
            elif choices:
                # The material, including any inserts, is defined in original diffuse UV coordinates.
                # Rigid transforms, subcharts and additional integer repeats preserve that domain.
                chosen=max(choices,key=lambda v:(v['Model']==row['Model'] and int(v['Slot'])==int(row['Slot']),v.get('Revision',1)))
                chosen=dict(chosen,Archive=row['Archive'],Entry=row['Entry'],Model=row['Model'],Slot=int(row['Slot']))
                variants.append(chosen)
                action='reuse'
            else:
                chosen={}
                action='missing'
            total[action]+=1
            audit.append(dict(**row,**stats,Action=action,StudyId=chosen.get('StudyId',''),Revision=chosen.get('Revision',1)))
        if len(variants)!=len(original):updates[path]=variants
    print(total,'Fully collapsed UVs:',sum(r['Collapsed']==r['Triangles'] for r in audit))
    if '--apply' in sys.argv:
        assert not total['missing']
        for path,variants in updates.items():path.write_text(json.dumps(variants,indent=2)+'\n')
        write(here/('model-bindings.csv' if '--models' in sys.argv else 'world-bindings.csv'),audit)
