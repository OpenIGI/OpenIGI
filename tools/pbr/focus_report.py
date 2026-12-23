"""Verify the frozen follow-up queue against inspector logs and matching views."""
from focus_placed import *
import json,sys
from PIL import Image,ImageChops,ImageStat
from collections import Counter
from functools import lru_cache

draft='--draft' in sys.argv
targets=records(here/'focus-queue.csv')
isolated=records(here/'cell-review.csv')
assert len(targets)==84
slots={(r['Mission'],r['Key']):r for tag in ('world','model') for r in records(here/(tag+'-evidence.csv'))}
def uid(r):return r['Mission'],r['Key'],r['Pose']
def index(folder,name):
    return {uid(r):r for f in (art/f'pbr-focus-{folder}01').glob(f'M*-{name}.csv') for r in records(f) if r['Matched']=='True'}
previous=index('prior','prior')
after=index('revised','revised')
sw=index('pair','switch')
dayhd=index('day','hd')
daylive=index('day','live')
placements=defaultdict(list)
for a,b in paired():placements[b['Mission'],b['Key']].append((a,b))
studios={}
@lru_cache(None)
def verify(path):
    with Image.open(art/path) as im:
        im.load()
        assert im.size in ((960,540),(1536,864)),(path,im.size)
    return path

def diff(x,y):
    with Image.open(art/x) as a, Image.open(art/y) as b:
        d=ImageChops.difference(a.convert('RGB'),b.convert('RGB'))
        assert d.size==(960,540)
        return round(sum(ImageStat.Stat(d.crop((432,222,528,318))).mean)/3,3)

def visibility(path):
    with Image.open(art/path) as image:
        sample=image.convert('L').crop((432,222,528,318))
        return ImageStat.Stat(sample).mean[0]

@lru_cache(None)
def hitlog(log):
    hits={}
    for line in (art/log).read_text().splitlines():
        if 'camgoto ' in line:pose=line.split('camgoto ')[1].strip()
        if 'Inspector: HDHit ' in line:hits.setdefault(pose,[]).append(line.split('HDHit ')[-1].split())
    return hits

def checkhit(r,authored,off=False):
    path=r['ID'].split('-S')[0] if off else r['ID'].rsplit('-',2)[0]
    hits=hitlog(path+'.log')[r['Pose']]
    assert hits[-1 if off else 0][:5]==[r['Key'],r['Width'],r['Height'],'True',str(authored)],(path,hits)
    if off:assert float(hits[-1][-2])==0

summary=[]
data=[]
for t in targets:
    m,k=t['Mission'],t['Key']
    r=slots[m,k]
    for f in ('Png','Archive','Source','Entry','Width','Height','Geometry','Model','Slot'):
        assert t[f]==r[f],(m,k,f)
    assert r['Live']=='True'
    g=t['Geometry']
    model=t['Pass']=='model'
    note=''
    frames=[]
    cameras=placements.get((m,k),[])
    if model:
        assert not cameras
        studio=studios.setdefault(g,t)
        assert all(studio[f]==r[f] for f in ('Source','Png','Key','Model','Slot'))
        status='Pack preview'
        tests=[test for test in isolated if (test['Mission'],test['Key'])==(m,k)]
        assert len(tests)==2 and all(test['Geometry']==g and test['Source']==r['Source'] for test in tests)
        note=tests[0]['Notes']+' The studio view uses matching HD art and geometry from M'+studio['Mission']+'.'
        cameras=[(None,None)]
    else:
        assert cameras,(m,k)
        status='Placed surface'
        note='Two cameras hit the same HD variant.' if len(cameras)>1 else 'Only one camera confirmed this placement.'
        if t['Context']=='Collapsed UVs':
            status='Alternate UV'
            note+=' The original slot has collapsed UVs. The camera targets an intact slot on another mesh.'
        elif k=='700_12_1':
            note+=' Source alpha is almost zero. A geometry hit does not demonstrate visible coverage.'
        elif t['Blend']=='Translucent':
            note+=' The crosshair identifies geometry. Check coverage in the lit view because the deferred roughness pass can show the background.'
    for a,b in cameras:
        view={}
        def add(label,x,y,left,right):
            view[label]=[verify(x),verify(y),left,right]
        if model:
            for i,test in enumerate(tests,1):
                for label,field in [('Mesh','Lit'),('Mesh ID','ID'),('Mesh roughness','Rough')]:
                    add(f'{label} {i}',test['HD'+field],test['PBR'+field],'HD · isolated','PBR · isolated')
            prefix=f"M{studio['Mission']}-{k}-studio"
            blend='models'
            pose=''
            target=r
            delta=''
        else:
            assert (b['Width'],b['Height'])==(r['Width'],r['Height'])
            checkhit(a,False)
            checkhit(b,True)
            pose=b['Pose']
            target=b
            prefix=f"M{m}-{k}-{b['Side']}"
            blend=batch(b)
            add('Game',a['Lit'],b['Lit'],'Game · HD','Game · PBR')
            add('Crosshair',a['ID'],b['ID'],'HD inspector','PBR inspector')
            add('Roughness',a['Rough'],b['Rough'],'HD roughness','PBR roughness')
            if uid(b) in dayhd and uid(b) in daylive:
                dh,dp=dayhd[uid(b)],daylive[uid(b)]
                for d in (dh,dp):
                    assert all(d[f]==b[f] for f in ('Mission','Key','Model','Slot','Geometry','Pose','Instance','Width','Height','Hit'))
                assert abs(float(dh['Depth'])-float(dp['Depth']))<.002
                checkhit(dh,False)
                checkhit(dp,True)
                add('Daylight',dh['Lit'],dp['Lit'],'11:00 · HD','11:00 · PBR')
                add('Daylight ID',dh['ID'],dp['ID'],'11:00 · HD inspector','11:00 · PBR inspector')
                add('Daylight roughness',dh['Rough'],dp['Rough'],'11:00 · HD roughness','11:00 · PBR roughness')
            delta=diff(a['Lit'],b['Lit'])
            if uid(b) in previous and uid(b) in after:
                add('Revision',previous[uid(b)]['Lit'],after[uid(b)]['Lit'],'Earlier PBR','Revised PBR')
            if k in ('208_03_1','316_03_1','455_03_1_argb8888'):
                assert r['Revision']=='3' and float(b['Emission'])==0
                status='Reflector'
                note='Revision 3. The housing has zero emission. Inspect the finish beside the active bulb.'
            if uid(b) in sw:
                z=sw[uid(b)]
                checkhit(z,True,True)
                assert float(b['Emission'])>0 and float(z['Emission'])==0
                status='Switched bulb'
                note=f"Inspector emission changed from {float(b['Emission']):.2f} to zero. The switch test uses the first camera."
                add('Switch',z['On'],z['After'],'Lamp on','Lamp switched off')
                add('Emission',b['ID'],z['ID'],'On · inspector','Off · inspector')
        x,y=['pbr-focus-cycles01/'+prefix+'-'+v+'.png' for v in ('HD','PBR')]
        source='Focus-'+blend+'.blend'
        if not draft or all((art/p).exists() for p in (x,y)):
            assert (here/source).exists(),source
            add('Cycles',x,y,'Cycles · HD','Cycles · PBR')
            if b and k in ('614_01_1','601_03_1','702_01_1') and (m,k)!=('8','614_01_1'):
                fill=[p.replace('focus-cycles01','focus-fill01') for p in (x,y)]
                if not draft or all((art/p).exists() for p in fill):
                    add('Studio fill',*fill,'HD · Inspection light','PBR · Inspection light')
            if b:
                add('PBR comparison',b['Lit'],y,'Game · PBR','Cycles · PBR')
                add('HD comparison',a['Lit'],x,'Game · HD','Cycles · HD')
                if 'Daylight' in view:
                    add('Day vs Cycles',view['Daylight'][1],y,'11:00 · PBR','Cycles · PBR')
        add('Grid',r['BeforeID'],r['AfterID'],'Control · inspector','Installed · inspector')
        limits=[]
        if b:
            for label in ('Game','Daylight','Cycles'):
                if label not in view:continue
                level=visibility(view[label][1])
                if level<16:limits.append(label+' has a dark centre')
                if level>245:limits.append(label+' has a very bright centre')
        warning=('. '.join(limits)+'. Check the edges before judging the finish.') if limits else ''
        frames.append(dict(view=view,pose=pose,blend=source,model=target['Model'],slot=target['Slot'],delta=delta,warning=warning,
                           instance=b['Instance'] if b else '',geometry=target['Geometry']))
    data.append(dict(m=int(m),key=k,name=r['Guess'],status=status,note=note,frames=frames,archive=r['Archive'],
                     image=r['Image'],size=r['Width']+' × '+r['Height'],source=r['Source'],page=r['Page'],cell=int(r['Cell'])))
    def files(label,i):return ' '.join(f['view'][label][i] for f in frames if label in f['view'])
    summary.append(dict(Mission=m,Key=k,Pass=t['Pass'],Status=status,Angles=0 if model else len(frames),
                    Archive=r['Archive'],Entry=r['Entry'],Source=r['Source'],Png=r['Png'],Revision=r['Revision'],
                    GridBefore=r['BeforeID'],GridAfter=r['AfterID'],HDid=files('Crosshair',0),PBRid=files('Crosshair',1),
                    HD=files('Game',0),PBR=files('Game',1),On=files('Switch',0),Off=files('Switch',1),
                    DayHD=files('Daylight',0),DayPBR=files('Daylight',1),
                    FillHD=files('Studio fill',0),FillPBR=files('Studio fill',1),
                    CyclesHD=files('Cycles',0),CyclesPBR=files('Cycles',1),Blend=source,Notes=note,
                    Visibility=' '.join(f"View {i+1}. {v['warning']}" for i,v in enumerate(frames) if v['warning'])))
print(Counter(v['Status'] for v in summary),sum(v['Angles'] for v in summary),'matched pairs',verify.cache_info())
if not draft:
    assert sum(v['Angles'] for v in summary)==132 and len(placements)==69
    assert sum(bool(v['Off']) for v in summary)==29
    assert len({name for row in summary for name in row['CyclesPBR'].split()})==143
    assert sum(len(row['DayHD'].split()) for row in summary)==30
    assert sum(len(row['FillHD'].split()) for row in summary)==11
    data.sort(key=lambda i:(i['m'],i['key']))
    page=(here/'focus.template.html').read_text(encoding='utf8')
    write(here/'focus-review.csv',summary)
    (here/'focus.html').write_text(page.replace('/*ROWS*/[]',json.dumps(data,separators=(',',':')).replace('<',r'\u003c')),encoding='utf8')
