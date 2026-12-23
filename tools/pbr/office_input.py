"""Rebuild the M1 camera-space office mesh from the one-shot geometry and binding audits.
The log contains only positions, UVs and names. All artwork comes from verified overrides.
"""
import base64
import csv
import hashlib
import json
from pathlib import Path
import numpy as np

here = Path(__file__).resolve().parent
root = here.parents[1]
out = root/'artifacts/pbr-audit/1-office'
out.mkdir(parents=True,exist_ok=True)
def records(p):
    with p.open(encoding='utf-8-sig') as file:
        return list(csv.DictReader(file))

catalog = {(r['Key'],r['Hash']):r for r in records(here/'igi1-hd.csv')}
verified = {(r['Key'],r['Source']):r for r in records(out.parent/'current.csv') if r['State']=='verified'}
live={}
for line in (root/'artifacts/pbr-office-hd01.log').read_text().splitlines():
    if 'OfficeSource ' in line:
        k,archive,w,h,sha=line.split('OfficeSource ')[-1].split()
        live[k]=(archive,int(w),int(h),sha)

# Instance 172 is the office shell. 173–175 are the three fluorescent fittings.
# Other placements supply the two desks, electronics, chairs, lockers, windows and door.
ids={152,153,*range(172,181),*range(200,204),*range(208,212),*range(218,224),236,243,244}
targets={'409_11_1':172,'409_19_1':172,'409_18_1':172,'207_01_1':174,'316_04_1':174,
         '205_01_1':208,'205_02_1':208,'205_03_1':208,'508_01_1':236,
         '216_02_1':210,'216_03_1':210}
parts=[]
slots={}
props={}
images={}
seen=set()
for line in (root/'artifacts/pbr-office-geo01.log').read_text().splitlines():
    if 'Office: Lens ' in line:
        lens=list(map(float,line.split('Office: Lens ')[1].split()))
    if 'Office: Mesh ' not in line:
        continue
    idx,model,slot,k,buf=line.split('Office: Mesh ')[1].split(' ',4)
    if int(idx) not in ids:
        continue
    archive,w,h,sha=live[k]
    audit=verified[k,sha]
    ref=catalog[k,audit['Png']]
    path=root/'artifacts/material-audit'/ref['Image']
    if hashlib.sha256(path.read_bytes()).hexdigest().upper()!=audit['Png'] or (w,h)!=(int(ref['Width']),int(ref['Height'])):
        raise ValueError(k)
    images[k]=ref['Image']
    # Drop duplicate skins, retaining just one triangle where a mesh is double-sided.
    vertices=[]
    for face in np.frombuffer(base64.b64decode(buf),dtype='<f4').reshape(-1,3,5):
        sig=(idx,k,tuple(sorted(v.tobytes() for v in face[:,:3])))
        if sig in seen: continue
        seen.add(sig)
        vertices.extend(face.tolist())
    if not vertices: continue
    parts.append(dict(id=idx,model=model,key=k,slot=int(slot),vertices=vertices))
    if int(idx)==targets.get(k):
        slots[k]=dict(Key=k,Archive=archive,Source=sha,Entry=ref['Entry'],Width=w,Height=h,
                      Png=audit['Png'],Image=ref['Image'],Model=model,Slot=int(slot),Vertices=vertices)
    if k not in targets and k not in props:
        props[k]=dict(Key=k,Archive=archive,Source=sha,Entry=ref['Entry'],Width=w,Height=h,
                      Png=audit['Png'],Image=ref['Image'],Model=model,Slot=int(slot),Vertices=vertices)
assert len(slots)==len(targets)
(out/'props.json').write_text(json.dumps(props))
(out/'slots.json').write_text(json.dumps([slots[k] for k in targets]))
(out/'room.json').write_text(json.dumps(dict(lens=lens,parts=parts,images=images)))
print(len(images),'HD textures,',len(parts),'subsets,',sum(len(p['vertices'])//3 for p in parts),'triangles')
for k in targets: print(k,slots[k]['Model'],slots[k]['Slot'])
