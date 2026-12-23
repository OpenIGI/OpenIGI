"""Small offline index with one paired game view per active mission/key and per-study Cycles renders."""
from survey import *
import json
import numpy as np
from PIL import Image
from bind_world import check

lamps=json.loads((root/'apps/OpenIGI.Composition/Assets/lamps.json').read_text())['lamps']
fixtures={(item['model'],key) for item in lamps for key in item.get('textures',[])}
alts=defaultdict(list)
if (here/'alternate-slots.csv').exists():
    for candidate in records(here/'alternate-slots.csv'):
        uv=check(candidate)
        if not uv['Collapsed']:
            alts[candidate['Mission'],candidate['Key']].append((uv['Triangles'],candidate['Model'],candidate['Slot']))

def diagnose(row):
    with Image.open(art/'material-audit'/row['Image']) as image:
        alpha=np.array(image.convert('RGBA'))[:,:,3]
    cell=int(row['Cell'])
    x,y=round(768+253*(cell%6-2.5)),round(448+253*(cell//6-1))
    # Stay inside the plate and measure the region omitted by the central sample.
    metrics={}
    for channel,offset in [('Lit',-3),('Roughness',4)]:
        samples=[]
        for field in ('BeforeID','AfterID'):
            path=row[field]
            stem,number=path.rsplit('.f',1)
            source=art/(stem+f'.f{int(number.split(".")[0])+offset:06d}.webp')
            with Image.open(source) as image:
                samples.append(np.array(image.crop((x-115,y-115,x+115,y+115)).convert('RGB'),np.int16))
        delta=np.abs(samples[1]-samples[0])
        outer=np.ones(delta.shape[:2],bool)
        outer[25:-25,25:-25]=False
        metrics[channel+'OuterDiff']=round(float(delta[outer].mean()),3)
    if row['Collapsed']==row['Triangles']:
        reason='Collapsed UVs'
    elif (row['Model'],row['Key']) in fixtures:
        reason='Lamp manifest'
    elif row['Blend']=='Translucent':
        reason='Translucent draw'
    else:
        reason='Opaque draw'
    options=alts[row['Mission'],row['Key']]
    alternate=''
    if options:
        n,model,slot=max(options)
        alternate=f'{model} slot {slot} ({n} triangles)'
    return dict(Context=reason,AlternateUV=alternate,AlphaBelow255Pct=round(100*float((alpha<255).mean()),2),**metrics)
index=[]
for tag in ('world','model'):
    for row in records(here/(tag+'-evidence.csv')):
        index.append([int(row['Mission']),row['Key'],row['Guess'],tag,int(row['Page']),int(row['Cell']),
                      int(row['StudyId'] or 0),int(row['Samples']),row['Control']=='True',row['Live']=='True',
                      row['LitDiff'],row['RoughnessDiff'],row['Model'],row['Slot'],row['Collapsed'],row['Blend'],
                      row['AfterID'] if '-housing01/' in row['AfterID'] or '-reflector01/' in row['AfterID'] else ''])
index.sort(key=lambda i:(i[0],i[1]))
page=(here/'campaign.template.html').read_text(encoding='utf-8')
print(len(index),'mission bindings',sum(i[9] for i in index),'authored')
queue=[]
for tag in ('world','model'):
    for r in records(here/(tag+'-evidence.csv')):
        reasons=[]
        if r['Live']!='True':continue
        if r['Collapsed']==r['Triangles']:reasons.append('Entire representative slot has collapsed UVs')
        if r['Control']!=r['Live'] and max(float(r['LitDiff']),float(r['RoughnessDiff']))<1:
            reasons.append('Under 1/255 change in central lit and roughness samples. Check alpha, emission and off-centre regions')
        if reasons:queue.append(dict(Pass=tag,Review='. '.join(reasons),**diagnose(r),**r))
write(here/'targeted-review.csv',queue)
by_key={(int(r['Mission']),r['Key']):r for r in queue}
for row in index:
    if (r:=by_key.get((row[0],row[1]))):
        context=r['Context']
        note={
            'Collapsed UVs':'The original slot has no usable UV area. '+('Try '+r['AlternateUV']+'.' if r['AlternateUV'] else 'No intact alternate was found in the mission packs.'),
            'Lamp manifest':'See Close-ups for the switched bulb or non-emitting reflector test.',
            'Translucent draw':'Check this material in the original translucent pass.',
            'Opaque draw':'The source contains alpha. Check the original mesh at its cutout edges.'
        }[context]
        if r['Revision']=='3' and r['StudyId'] in ('106','202','435'):
            note='Revision 3 reflector. The housing has zero emission.'
        row.append(f"{note} Outer band changes · Lit {r['LitOuterDiff']} · Roughness {r['RoughnessOuterDiff']}")
(here/'campaign.html').write_text(page.replace('/*ROWS*/[]',json.dumps(index,separators=(',',':')).replace('<',r'\u003c')),encoding='utf-8')
print(len(queue),'targeted checks')
