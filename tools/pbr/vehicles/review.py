"""Publish small matched game views and one inspector record per vehicle page."""
from pathlib import Path
import csv,json,sys
import numpy as np
from PIL import Image
from check import check,here,art,sources

dest=art/'vehicle-live'
shots={6:[251,459,381,407],2:[251,147,173,329],7:[381,459,69,173],3:[69,121,303,381,407],
       8:[173,251],1:[147],4:[173,225],9:[147,121,251],11:[69],12:[147],13:[69]}
models={'600':'Canvas truck','602':'Covered truck','603':'Fuel tanker','604':'Jeep','610':'Cargo truck',
        '611':'Forklift','616':'Limousine','617':'Red saloon','618':'Airfield tug','622':'Transport truck'}

def webp(parent,name,frame,slug):
    dst=dest/'frames'/(slug+'.webp')
    with Image.open(parent/f'{name}.f{frame:06d}.bmp') as im:
        im.convert('RGB').save(dst,quality=93,method=3)
    return dst.relative_to(dest).as_posix()

def audit_grid(stage,data):
    seen=set()
    d=stage/'patches'
    for p in json.loads((d/'plan.json').read_text()):
        k=p['key']
        r=data[k]
        view=p['view']
        log=(d/(view+'.log')).read_text(errors='replace')
        idx=(p['page']-1)*18+p['cell']
        prefix=f"Inspection {idx} {k} {p['model']} {p['slot']} {r['Width']} {r['Height']} True "
        line=next(l for l in log.splitlines() if prefix in l)
        assert line.endswith(r['Source']) and f'Vehicle finish {k} (' in log,k
        r.update(Inspector=view,Page=p['page'],Cell=p['cell'],Upload=line.split('Inspection ')[-1])
        slug=view+'-'+str(p['page'])
        for ch,offset in [('Lit',0),('Labels',3),('RoughnessView',7),('AlbedoView',10),('NormalView',13)]:
            name=slug+'-'+ch
            if name not in seen:
                webp(d,view,p['frame']+offset,name)
                seen.add(name)
            r[ch]='frames/'+name+'.webp'

def audit(stage,rows):
    data={r['Key']:r for r in rows}
    audit_grid(stage,data)
    for k,mode,m,f in [('015_13_1','final','M7',381),('600_30_1_argb8888','final','M2',173),
                       ('201_10_1','detail','M3',95)]:
        d=stage/mode
        r=data[k]
        cam=next(c for c in json.loads((d/(m+'.json')).read_text()) if c['frame']==f)
        assert cam['hit'][0].startswith(f"{k} {r['Width']} {r['Height']} True True "),cam
        assert f'Vehicle finish {k} (' in (d/(m+'.log')).read_text(errors='replace')
        r.update(Inspector=m+' crosshair',Upload=cam['hit'][0]+' @ '+cam['actual'])
        for ch,offset in [('Lit',0),('Labels',3),('RoughnessView',8)]:
            r[ch]=webp(d,m,f+offset,k+'-'+ch)
    for r in rows:
        hd=sources[r['Key'],r['Png']]
        r.update(Packs=hd['Packs'],Archive=hd['Archive'],Entry=hd['Entry'],AuditFrames=hd['Screens'])
        assert (dest/r['Labels']).is_file()
    with (here/'live.csv').open('w',newline='',encoding='utf-8') as fp:
        w=csv.DictWriter(fp,fieldnames=list(dict.fromkeys(k for r in rows for k in r)))
        w.writeheader()
        w.writerows(rows)

def views(stage):
    result=[]
    for m,frames in shots.items():
        name=f'M{m}'
        before,after=[{r['frame']:r for r in json.loads((stage/s/(name+'.json')).read_text())} for s in ('before','final')]
        for f in frames:
            a,b=before[f],after[f]
            assert all(a[t]==b[t] for t in ['model','pose','actual','instance','angle'])
            k=b['hit'][0].split()[0]
            assert k==a['hit'][0].split()[0] and k[:3] in (*models,'015'),(m,f,k)
            item=dict(mission=m,**b)
            for s,ch,offset in [('before','before',0),('final','current',0),('final','roughness',8)]:
                item[ch]=webp(stage/s,name,f+offset,f'{name}-{f}-{ch}')
            images=[]
            for s in ('before','final'):
                with Image.open(stage/s/f'{name}.f{f:06d}.bmp') as im:images.append(np.array(im.convert('RGB'),dtype=int))
            item['changedPixels']=int(np.any(images[0]!=images[1],axis=2).sum())
            assert item['changedPixels']>100,(m,f)
            result.append(item)
    assert {v['model'][:3] for v in result}==set(models)
    (dest/'views.json').write_text(json.dumps(result,indent=2))
    print(len(result),'matched views in',len(shots),'missions')
    return result

def publish(stage,matched,rows):
    html=['''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Motor pool · Vehicle finishes</title>
<style>
*{box-sizing:border-box}body{margin:auto;max-width:1730px;padding:2vw 3vw 6vw;background:#131819;color:#f1eee4;font:16px/1.5 system-ui}
a{color:#c3dfca;text-underline-offset:.2em}h1{font-size:clamp(36px,5vw,72px);line-height:1;letter-spacing:-.05em;margin:.4em 0}
h2{font-size:26px;margin:1.75em 0 .45em;letter-spacing:-.02em}h3{margin:0 0 .75em;font-weight:500}p{max-width:85ch}
header,article,details{padding:1.1em 0;border-bottom:1px solid #384243}
nav{display:flex;flex-wrap:wrap;gap:12px;padding:12px 0;background:#131819;position:sticky;top:0;z-index:1}
nav a{font-size:15px;text-decoration:none;padding:4px 10px;background:#28302e;border-radius:4px}
nav a:hover{background:#46544a}h2,details{scroll-margin-top:135px}
.pair{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:10px}img{width:100%;display:block;border-radius:3px}
figure{margin:0}figcaption,small{color:#b4c3bd;font-size:14px}figcaption{margin-bottom:5px}
strong{color:#f4cd76;font-weight:600;letter-spacing:.08em;text-transform:uppercase;font-size:14px}
summary{cursor:pointer;font-size:21px}td{border-bottom:1px solid #384243;padding:.5em}td a{margin-right:.72em}
table{width:100%;border-collapse:collapse;font-size:14px}details{overflow:auto}
@media(max-width:700px){.pair{grid-template-columns:1fr}nav{position:static}body{padding:4vw}}
</style>
<header><strong>IGI 1 &nbsp; / &nbsp; Remastered HD &nbsp; / &nbsp; Material review</strong>
<h1>Vehicle finishes</h1>''',
    f'<p>{len(matched)} matched game views · {len(models)} vehicle families · {len(rows)} HD textures</p>',
    '''<p>Compare the original PBR pass with the revised vehicle materials. Both use High, the same mission camera, 11 a.m. and precipitation off. Level fog and indoor lighting remain in place. Select any image for the full frame.</p>
<a href="studio.png">Blender Cycles overview</a> &nbsp; · &nbsp; <a href="views.json">Camera records</a> &nbsp; · &nbsp; <a href="../../tools/pbr/vehicles/live.csv">Source and map register</a></header>''',
    '<nav>'+''.join(f'<a href="#M{m}">M{m}</a>' for m in sorted(shots))+'<a href="#checks">Conditions</a><a href="#parts">Parts</a></nav>']
    def figure(path,caption):
        return f'<figure><figcaption>{caption}</figcaption><a href="{path}"><img width="1152" height="648" style="height:auto" alt="{caption}" loading="lazy" src="{path}"></a></figure>'
    last=None
    for v in matched:
        m=v['mission']
        if last!=m:
            html.append(f'<h2 id="M{m}">Mission {m:02}</h2>')
            last=m
        label=models[v['model'][:3]]+' · '+v['angle']
        html.extend([f'<article><h3>{label} &nbsp; <small>{v["model"]}</small></h3><div class="pair">',
                     figure(v['before'],'Previous PBR'),figure(v['current'],'Revised PBR'),'</div>',
                     f'<small>Crosshair &nbsp; {v["hit"][0].split()[0]} &nbsp; · &nbsp; <a href="{v["roughness"]}">Revised roughness</a></small></article>'])
    html.append('<h2 id="checks">Mission 02 · Conditions and reloads</h2><div class="pair">')
    d=stage/'checks/conditions'
    checks=[]
    for mode in ('high','dusk','midnight','vanilla'):
        log=(d/(mode+'.log')).read_text(errors='replace').splitlines()
        checks.append(mode+' vehicle uploads '+str(sum('Materials: Vehicle finish ' in l for l in log)))
        checks.extend(l for l in log if any(needle in l for needle in (
            'Camera: Conditions M2','Materials: Vehicle finish 600_03_1 (','Console: -runat',
            'CVar changed: r_pbr','CVar changed: r_overrides','Desktop: Shutting down')))
    (dest/'conditions.log').write_text('\n'.join(checks)+'\n')
    for mode,f,label in [('dusk',83,'Dusk'),('midnight',83,'Midnight'),('high',195,'Rain'),('high',233,'Blizzard'),
                         ('high',271,'HD · PBR off'),('high',309,'HD · PBR on'),('high',423,'Override reload'),
                         ('high',559,'Mission restart'),('vanilla',83,'Vanilla'),('high',83,'High')]:
        html.append(figure(webp(d,mode,f,f'check-{mode}-{f}'),label))
    html.append('</div><h2 id="parts">Vehicle parts</h2><p>The inspector grid uses zero-based cells, counted from the upper left. Three shared textures were checked directly under the crosshair. The two alternate model pages are marked separately.</p><table>')
    for r in rows:
        loc=r['Inspector']+(f' · cell {r["Cell"]}' if 'Cell' in r else '')
        links=' '.join(f'<a href="{r[k]}">{k.replace("View","")}</a>' for k in ('Lit','Labels','RoughnessView','AlbedoView','NormalView') if r.get(k))
        html.append(f'<tr><td>{r["Key"]}</td><td>{r["Part"]}</td><td>{loc}</td><td>{links}</td></tr>')
    html.append('</table></html>')
    (dest/'index.html').write_text('\n'.join(html),encoding='utf-8')

if __name__=='__main__':
    stage=Path(sys.argv[1])
    (dest/'frames').mkdir(exist_ok=True)
    from bake import read
    road={r['Key'] for r in read(here/'finishes.csv')}
    rows=[r for r in check() if r['Key'] in road]
    audit(stage,rows)
    publish(stage,views(stage),rows)
