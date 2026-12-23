"""Audit paired inspector captures and assemble a local, script-free gallery."""
from survey import *
from PIL import Image
import json,sys
import numpy as np
from statistics import median
from html import escape

def photo(path):
    with Image.open(art/path) as img:
        assert img.size==(960,540),path
        return np.asarray(img.convert('RGB'),dtype=np.int16)

def link(path,caption):
    assert (art/path).is_file()
    return f'<a href="../../artifacts/{escape(path)}">{caption}</a>'

header="""<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<style>body{color:#e2ebeb;background:#101718;font:15px/1.5 system-ui;max-width:1600px;margin:2em auto;padding:0 3vw}
h1{font-size:clamp(26px,4vw,48px);letter-spacing:-.04em;margin:.4em 0}a{color:#79e3cc;text-underline-offset:3px}
nav a{margin-right:1em;display:inline-block}p{max-width:84ch;color:#bdcbcd}summary{cursor:pointer;background:#1f3031;padding:1em;border-radius:6px;margin:.45em 0}
summary:hover{background:#324644}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,240px),1fr));gap:12px}
figure{margin:0 0 1em}img{width:100%;display:block;border-radius:4px;margin:.4em 0}small{color:#b4c6c7}details{scroll-margin:10px}</style>
<nav><a href="report.html">Material review</a><a href="focus.html">Close-ups</a><a href="cells.html">Isolated meshes</a><a href="conditions.html">Weather</a><a href="exceptions.html">Exceptions</a></nav>"""

def weather(base,retries=False):
    slots={(r['Mission'],r['Key']):r for tag in ['world','model'] for r in records(here/f'{tag}-evidence.csv')}
    total=[]
    perf=[]
    html=[header,"""<title>IGI 1 · Lighting and weather</title><h1>Lighting and weather</h1>
<p>Five conditions per camera. Each mission has three measured views. Missions 7 and 8 include extra views of the wreck and garage. Each ID link shows the inspector three ticks later. A moving target can leave the crosshair. Terrain hits identify the atlas only. Mission 14 is fully enclosed and stays dry even when rain or snow is requested.</p>
<p>Release · 960 × 540 · High with diagnostics (Custom) · traced reflections · 600 measured frames per mission. Teleports, inspector draws and image readbacks affect frame times. Peak MiB covers the entire adapter sampled approximately once a second.</p>
<nav><a href="weather.csv">Camera and ID records</a><a href="performance.csv">Frame and GPU data</a></nav>"""]
    for m in range(1,15):
        folder=({7:art/'pbr-conditions03',8:art/'pbr-conditions04',14:art/'pbr-conditions06'}.get(m,base)
                if retries else base)
        group=records(folder/f'M{m}.csv')
        p=records(folder/f'M{m}-perf.csv')[0]
        stats=json.loads((folder/f'M{m}.json').read_text())
        assert len(group)==15 and stats['FrameSampleCount']==600 and p['Traced']=='True'
        for key in ['FrameSampleCount','FramesPerSecond','OnePercentLowFramesPerSecond','FrameMilliseconds','P95FrameMilliseconds','PeakFrameMilliseconds','GpuTotalMilliseconds','GpuP95Milliseconds']:
            p[key]=round(stats[key],3)
        p['Run']=folder.name
        perf.append(p)
        html.append(f"""<details {'open' if m==1 else ''}><summary><strong>Mission {m:02}</strong> &nbsp; {p['FramesPerSecond']:.1f} fps · frame p95 {p['P95FrameMilliseconds']:.1f} ms · GPU p95 {p['GpuP95Milliseconds']:.1f} ms · peak {p['PeakAdapterMiB']} MiB</summary>""")
        if retries and m==7:
            for r in records(base/'M7.csv'):
                if r['View']!='Wide':
                    r['View']='Wreck '+r['View']
                    group.append(r)
        if retries and m==8:
            for r in records(art/'pbr-conditions03/M8.csv'):
                if r['View']=='Wide':
                    r['View']='Garage exterior'
                    group.append(r)
        for view in dict.fromkeys(r['View'] for r in group):
            rows=[r for r in group if r['View']==view]
            assert [r['Condition'] for r in rows]==['Sun','Dusk','Midnight','Rain','Blizzard']
            assert len(set(r['ActualPose'] for r in rows))==1,(m,view)
            html.append(f'<h3>{view}</h3><section>')
            first=photo(rows[0]['Lit'])
            for r in rows:
                lit=photo(r['Lit'])
                ident=photo(r['ID'])
                r['ChangeFromDay']=round(float(np.abs(lit-first).mean()),3)
                k=r['Hit']
                r['Source']=''
                if k not in ('-','terrain.tex'):
                    slot=slots[str(m),k]
                    assert (r['Width'],r['Height'])==(slot['Width'],slot['Height'])
                    assert r['Override']==r['Authored']==slot['Live']=='True' and np.any(ident!=lit),(m,k)
                    r['Source']=slot['Source']
                total.append(r)
                title='Day' if r['Condition']=='Sun' else r['Condition']
                if retries and m==14:
                    assert r['Rain']==r['Snow']=='False' and r['Sunless']=='True'
                    if title in ('Rain','Blizzard'):
                        title+=' requested · dry'
                img=link(r['Lit'],f'<img loading="lazy" alt="M{m} {view} {title}" src="../../artifacts/{r["Lit"]}">')
                html.append(f'<figure><strong>{title}</strong>{img}{link(r["ID"],"ID")} · <small>{k if k!="-" else "no hit"}</small></figure>')
            html.append('</section>')
        html.append('</details>')
    write(here/'weather.csv',total)
    write(here/'performance.csv',perf)
    (here/'conditions.html').write_text('\n'.join(html)+'</html>',encoding='utf-8')
    print(len(total),sum(bool(r['Source']) for r in total),'matched')
    for key in ['FramesPerSecond','P95FrameMilliseconds','GpuP95Milliseconds','PeakAdapterMiB']:
        vals=[float(p[key]) for p in perf]
        print(key,min(vals),median(vals),max(vals))

if __name__=='__main__':weather(art/('pbr-'+sys.argv[1]),'--retries' in sys.argv)
