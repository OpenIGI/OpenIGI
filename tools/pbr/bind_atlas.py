"""Extend previously inspected terrain studies to identical active IGI 1 atlas slots."""
from pathlib import Path
import csv
import hashlib
import json

here=Path(__file__).resolve().parent
root=here.parents[1]
manifest=root/'apps/OpenIGI.Composition/Assets/Pbr/Terrain/variants.json'
variants=json.loads(manifest.read_text())
def records(p):
    with p.open(encoding='utf-8-sig') as file:
        return list(csv.DictReader(file))
def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest().upper()

active=[r for r in records(here/'igi1-hd.csv') if r['Check']=='Terrain atlas' and r['Packs']!='14']
verified={r['Key']:r for r in records(root/'artifacts/pbr-audit/current.csv') if r['State']=='verified'}
bound={(v['Archive'],v['Entry']):v for v in variants}
if len(bound)!=len(variants):raise ValueError('Duplicate atlas binding')
studies={(v['Source'],v['Entry']):v for v in variants if 'Revision' not in v}
for r in active:
    m=int(r['Packs'])
    control=root/'artifacts'/('pbr-atlas-hd01' if m in (1,7,8) else 'pbr-atlas-hd02')/f'M{m}'
    if not Path(str(control)+'.f000095.bmp').is_file():raise ValueError(control)
    if 'of 512x512' not in control.with_suffix('.log').read_text():raise ValueError(control)
    tile=int(r['Entry'])
    source=verified[r['Key']]
    archive=f'missions/location0/level{m}/terrain/terrain.tex'
    if (source['BGRA']!=r['Pixels'] or source['Archive']!=archive or int(source['Entry'])!=tile
            or source['Png']!=r['Hash'] or digest(root/'artifacts/material-audit'/r['Image'])!=r['Hash']):
        raise ValueError(r['Key'])
    v=bound.get((archive,tile))
    if not v:
        v=dict(studies[r['Pixels'],tile],Archive=archive,Png=r['Hash'])
        variants.append(v)
    if (v['Width'],v['Height'],v['Source'],v['Png'])!=(int(r['Width']),int(r['Height']),r['Pixels'],r['Hash']):
        raise ValueError(r['Key'])
    folder=manifest.parent/v['Source']
    if 'Revision' in v:folder=folder/f"v{int(v['Revision'])}"
    for channel in ('Base','Normal','ORM'):
        if digest(folder/(channel+'.png'))!=v[channel]:raise ValueError(r['Key']+channel)
if len(variants)!=len(active):raise ValueError('Unexpected inactive or stale atlas entry')
manifest.write_text(json.dumps(variants,indent=2)+'\n')
print(len(variants),'live atlas slots,',len(studies),'base studies')
