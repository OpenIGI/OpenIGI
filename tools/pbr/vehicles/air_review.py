"""Audit deployed vehicle finishes and compare matched game frames. Run after the capture scripts."""
from check import check,here,art,sources,read,slots,armour
from glass import views
from pathlib import Path
import csv,json,sys
import numpy as np
from PIL import Image

stage=Path(sys.argv[1])
dest=art/'air-live'
frames=dest/'frames'
frames.mkdir(parents=True,exist_ok=True)
channels=('Lit','Labels','RoughnessView','AlbedoView','NormalView')
shared=read(here/'live.csv')
air=[s for s in slots if s['Model'][:3] in armour]
keys={s['Key'] for s in air}
def savecsv(file,rows):
    with file.open('w',newline='',encoding='utf-8') as fp:
        w=csv.DictWriter(fp,fieldnames=list(dict.fromkeys(k for r in rows for k in r)))
        w.writeheader()
        w.writerows(rows)

def bmp(folder,name,t):
    return folder/f'{name}.f{t:06d}.bmp'

def webp(folder,name,t,label):
    target=frames/(label+'.webp')
    with Image.open(bmp(folder,name,t)) as im:
        im.convert('RGB').save(target,quality=91,method=2)
    return 'frames/'+target.name

def compare(a,b,name,t):
    with Image.open(bmp(a,name,t)) as ia,Image.open(bmp(b,name,t)) as ib:
        return int(np.any(np.asarray(ia.convert('RGB'))!=np.asarray(ib.convert('RGB')),axis=2).sum())

def audit():
    allrows={r['Key']:r for r in check()}
    data={k:allrows[k] for k in sorted(keys)}
    # Carry current hashes for the shared windscreen into the road register.
    for r in shared:
        fresh=allrows[r['Key']]
        for ch in ('Base','Normal','ORM','RoughnessMin','RoughnessMax'):r[ch]=fresh[ch]
        if r['Key']=='600_30_1_argb8888':
            r['Lit']='../air-live/frames/truck-HD-74.webp'
    seen=set()
    plan={}
    for root in (stage,stage/'revised'):
        d=root/'air-patches'
        if not (d/'plan.json').exists():continue
        for p in json.loads((d/'plan.json').read_text()):plan[p['key']]=(p,d)
    assert len(plan)==138,len(plan)
    for k,(p,d) in plan.items():
        r=data[k]
        view=p['view']
        log=(d/(view+'.log')).read_text(errors='replace')
        idx=(p['page']-1)*18+p['cell']
        prefix=f"Inspection {idx} {k} {p['model']} {p['slot']} {r['Width']} {r['Height']} True "
        line=next(l for l in log.splitlines() if prefix in l)
        assert line.endswith(r['Source']) and f'Vehicle finish {k} (' in log,k
        r.update(Inspector=view,Page=p['page'],Cell=p['cell'],Upload=line.split('Inspection ')[-1])
        slug=view+'-'+str(p['page'])+('-revision' if d.parent!=stage else '')
        for ch,offset in zip(channels,(0,3,7,10,13)):
            name=slug+'-'+ch
            if name not in seen:
                webp(d,view,p['frame']+offset,name)
                seen.add(name)
            r[ch]='frames/'+name+'.webp'
    for k,m,f in [('200_01_1','M6',147),('200_04_1','M6',173),('600_30_1_argb8888','M3',69)]:
        d=stage/'closeNew'
        r=data[k]
        cam=next(c for c in json.loads((d/(m+'.json')).read_text()) if c['frame']==f)
        assert cam['hit'][0].startswith(f"{k} {r['Width']} {r['Height']} True True "),cam
        assert f'Vehicle finish {k} (' in (d/(m+'.log')).read_text(errors='replace')
        r.update(Inspector=m+' crosshair',Upload=cam['hit'][0]+' @ '+cam['actual'])
        for ch,offset in zip(channels,[0,3,8]):r[ch]=webp(d,m,f+offset,k+'-'+ch)
    for k in ('015_13_1','600_02_1'):
        r=data[k]
        prev=next(v for v in shared if v['Key']==k)
        assert prev['Source']==r['Source'] and prev['Png']==r['Png']
        assert any(f'Vehicle finish {k} (' in log.read_text(errors='replace') for log in (stage/'after').glob('*.log'))
        r.update(Inspector='Shared '+prev['Inspector'],Upload=prev['Upload'],Page=prev['Page'],Cell=prev['Cell'])
        for ch in channels:
            if prev[ch]:r[ch]='../vehicle-live/'+prev[ch]
    for k,r in data.items():
        hd=sources[k,r['Png']]
        r.update(Packs=hd['Packs'],Archive=hd['Archive'],Entry=hd['Entry'],AuditFrames=hd['Screens'],
                 Missions=' '.join(map(str,sorted({int(s['Mission']) for s in air if s['Key']==k}))))
        assert (dest/r['Labels']).is_file()
    savecsv(here/'armour-live.csv',list(data.values()))
    savecsv(here/'live.csv',shared)
    print(len(data),'checked textures',len(air),'mission slots',flush=True)
    return list(data.values())

def pairs():
    shots={11:[69,173],7:[69,199,303,355,407,433],8:[199,329,433],12:[173],2:[69],
           3:[69,147],6:[329,407,433,459,485],10:[69]}
    result=[]
    for close,sets in [(True,{3:[69],13:[69],6:[69,95,121],7:[69,95]}),(False,shots)]:
        for m,times in sets.items():
            name='M'+str(m)
            d1,d2=(stage/'close',stage/'closeNew') if close else (stage/'before',stage/'after')
            if not close and (stage/'revised'/(name+'.json')).exists():d2=stage/'revised'
            a,b=[{r['frame']:r for r in json.loads((d/(name+'.json')).read_text())} for d in (d1,d2)]
            for f in times:
                assert all(a[f][k]==b[f][k] for k in ('model','instance','actual','pose','angle'))
                key=b[f]['hit'][0].split()[0]
                assert key==a[f]['hit'][0].split()[0] and key in keys,(m,f,key)
                changed=compare(d1,d2,name,f)
                assert changed>100,(m,f,changed)
                item=dict(mission=m,changedPixels=changed,**b[f])
                for d,ch,offset in [(d1,'before',0),(d2,'current',0),(d2,'roughness',8),(d2,'label',3)]:
                    item[ch]=webp(d,name,f+offset,f'{d1.name}-{name}-{f}-{ch}')
                result.append(item)
    (dest/'views.json').write_text(json.dumps(result,indent=2))
    print(len(result),'matched vehicle cameras',flush=True)
    return result

def glazing():
    old,new=stage/'glassold',stage/'glassnew'
    output=[]
    for m,hour in [(1,11),(1,22),(3,11)]:
        presets=['high','enhanced','ultra','vanilla'] if m==1 and hour==11 else ['high']
        for preset in presets:
            for hd in ([1,0] if hour==11 else [1]):
                name=f'{preset}-{m}-{hd}-{hour}'
                a,b=[json.loads((d/(name+'.json')).read_text()) for d in (old,new)]
                assert a['camera']==b['camera'] and len(b['camera'])==len(views[m])
                assert bool(b['panes'])==(preset!='vanilla')
                for i,pose in enumerate(b['camera']):
                    f=74+i*34
                    n=compare(old,new,name,f)
                    assert n==0 if preset=='vanilla' else n>100
                    row=dict(case=name,mission=m,hour=hour,preset=preset,hd=hd,frame=f,camera=pose,changedPixels=n)
                    for d,ch in [(old,'before'),(new,'current')]:
                        row[ch]=webp(d,name,f,f'{name}-{f}-{ch}')
                    if preset!='vanilla':row['reflection']=webp(new,name,f+5,f'{name}-{f}-reflection')
                    output.append(row)
    for hd,kind in [(1,'HD'),(0,'Stock')]:
        name=f'high-2-{hd}-11'
        d=stage/'truck'
        for f in (74,108):webp(d,name,f,f'truck-{kind}-{f}')
    (dest/'glass.json').write_text(json.dumps(output,indent=2))
    print(len(output),'glass pairs',flush=True)
    return output

def publish(rows,vehicles,glass):
    from html import escape
    from re import findall
    doc=['''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Glazing, armour and aircraft · IGI 1</title>
<style>
*{box-sizing:border-box}body{margin:auto;max-width:1840px;padding:3vw;background:#10171a;color:#eeeae2;font:16px/1.5 system-ui}
a,summary{color:#92d3cc;cursor:pointer;text-underline-offset:.2em}a{margin-right:1em}
h1{font-size:clamp(34px,5vw,71px);letter-spacing:-.04em;margin:.2em 0;line-height:1.04}
h2{font-size:30px;margin:2em 0 .4em;letter-spacing:-.03em}p{max-width:83ch}
nav{position:sticky;top:0;z-index:2;background:#10171a;padding:14px 0;border-bottom:1px solid #3c5151}
section{scroll-margin-top:74px}article,details{padding:18px 0;border-bottom:1px solid #3c5151}
h3{margin:0 0 12px;font-size:18px}small{color:#b4c3c6;letter-spacing:.1em;text-transform:uppercase}
.pair{display:grid;grid-template-columns:1fr 1fr;gap:8px}figure{margin:0}figure a{display:block;margin:0}
img{display:block;width:100%;height:auto}figcaption{padding:8px 0;color:#cedad8}
table{width:100%;border-collapse:collapse;font-size:14px}td{padding:9px 5px;border-bottom:1px solid #36434a}
.scroll{overflow:auto}input{font:inherit;width:min(460px,100%);background:#243236;color:white;border:1px solid #455853;padding:.7em}
@media(max-width:720px){.pair{grid-template-columns:1fr}nav{font-size:13px}}
</style>
<small>IGI 1 &nbsp; / &nbsp; Release build &nbsp; / &nbsp; Material review</small>
<h1>Glass, armour and aircraft</h1>
<p>Each pair uses a fixed game camera and simulation frame. Open either image for the full capture. All comparisons use the existing remastered artwork or stock textures as indicated.</p>
<nav><a href="#glass">Glass</a><a href="#fleet">Vehicles</a><a href="#conditions">Conditions</a><a href="#register">Inspector</a><a href="studio.png">Cycles preview</a></nav>
<section id="glass"><h2>Reflections and visibility</h2>
<p>Look at the buildings reflected in the windows and the ceiling lights reflected above the desk. Raw reflection shows the light reaching the glass before its angle-dependent share is applied.</p>''']
    def fig(url,title):
        assert (dest/url).is_file()
        return f'<figure><a href="{url}"><img width="1152" height="648" loading="lazy" src="{url}" alt="{escape(title)}"></a><figcaption>{escape(title)}</figcaption></figure>'
    def pair(title,r,extra=''):
        doc.append(f'<article><h3>{escape(title)}</h3><div class="pair">'+fig(r['before'],'Before')+fig(r['current'],'Updated')+'</div>'+extra+'</article>')
    labels={74:'Office facade',108:'Oblique exterior',142:'View from the desk',176:'Barracks'}
    for group in ('Daylight','Night','Jet canopy','Vanilla'):
        if group!='Daylight':doc.append(f'<details><summary>{group}</summary>')
        for v in glass:
            isvanilla=v['preset']=='vanilla'
            batch='Vanilla' if isvanilla else 'Jet canopy' if v['mission']==3 else 'Night' if v['hour']==22 else 'Daylight'
            if batch!=group:continue
            place=labels[v['frame']] if v['mission']==1 else 'Hangar'
            source='HD' if v['hd'] else 'Stock'
            extra='Pixel-identical in the raw frames' if isvanilla else f'<a href="{v["reflection"]}">Raw reflection</a>'
            title=f'M{v["mission"]} · {place} · {v["preset"].title()} · {source}'
            if group=='Daylight' and v['frame']!=108:doc.append(f'<details><summary>{title}</summary>')
            pair(title,v,extra)
            if group=='Daylight' and v['frame']!=108:doc.append('</details>')
        if group!='Daylight':doc.append('</details>')
    doc.append('<h3>Truck windscreen · Updated High preset</h3><div class="pair">')
    for f in (74,108):
        for kind in ('Stock','HD'):doc.append(fig(f'frames/truck-{kind}-{f}.webp',kind))
    doc.append('</div><a href="glass.json">Camera records and pixel checks</a></section><section id="fleet"><h2>Vehicles in the field</h2><p>Both sides use High, HD and PBR. The left shows the earlier finishes. On the right, inspect the wheel hubs, metal panels and cockpit reflections. Precipitation is off. Each mission keeps its own atmospheric haze.</p><a href="views.json">Camera and hit records</a>')
    names={'601':'Armoured carrier','614':'Tank','623':'Tank','621':'Mobile radar','702':'Jet','703':'Service jet','709':'Light helicopter','700':'Helicopter','713':'Wreck'}
    for r in vehicles:
        title=f'M{r["mission"]} · {names[r["model"][:3]]} · {r["angle"]} · {r["hit"][0].split()[0]}'
        pair(title,r,f'<a href="{r["label"]}">Crosshair ID</a><a href="{r["roughness"]}">Roughness</a>')
    doc.append('</section><section id="conditions"><h2>Mission 7 checks</h2><div class="pair">')
    d=stage/'conditions'
    records=[]
    for mode in ('dusk','midnight','vanilla','high'):
        log=(d/(mode+'.log')).read_text(errors='replace')
        records.extend(mode+' '+line for line in findall('Camera: (Conditions .+|-campos .+)',log))
    (dest/'conditions.log').write_text('\n'.join(records)+'\n')
    for mode,t,title in [('dusk',83,'Dusk'),('midnight',83,'Midnight'),('high',195,'Rain'),('high',233,'Blizzard'),
                         ('high',271,'HD · PBR off'),('high',309,'HD · PBR on'),('high',347,'Stock'),('high',423,'Reloaded HD'),
                         ('vanilla',83,'Vanilla'),('high',559,'High after restart'),('high',599,'Wreck · Clear'),('high',637,'Wreck · Snow')]:
        doc.append(fig(webp(d,mode,t,f'{mode}-{t}'),title))
    doc.append('</div><a href="conditions.log">Lighting and weather records</a></section><section id="register"><h2>143 texture pages</h2><p>138 inspector grid results, three direct crosshair checks and two earlier inspections of shared textures. Grid cells count from zero.</p><a href="../../tools/pbr/vehicles/armour-live.csv">Source and map register</a><a href="../../tools/pbr/vehicles/Armour.blend">Blender project</a><p><input type="search" aria-label="Filter materials" placeholder="Find a part or texture" oninput="for(let r of document.querySelectorAll(\'tr\')) r.hidden=!r.textContent.toLowerCase().includes(this.value.toLowerCase())"></p><div class="scroll"><table>')
    for r in rows:
        loc=r['Inspector']+(f' · cell {r["Cell"]}' if str(r.get('Cell','')) else '')
        links=''.join(f'<a href="{r[ch]}">{ch.replace("View","")}</a>' for ch in channels if r.get(ch))
        doc.append(f'<tr><td>{r["Key"]}</td><td>{escape(r["Part"])}</td><td>{loc}</td><td>{links}</td></tr>')
    doc.append('</table></div></section></html>')
    (dest/'index.html').write_text('\n'.join(doc),encoding='utf-8')

if __name__=='__main__':
    glass=glazing()
    publish(audit(),pairs(),glass)
