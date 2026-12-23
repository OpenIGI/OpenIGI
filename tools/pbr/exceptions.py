"""Keep unmatched override variants and effect-only bindings out of the lit material queue."""
from survey import *
from PIL import Image
from collections import Counter
import re
from conditions import header,link,escape

def main():
    variants=records(here/'progress.csv')
    catalog={(r['Key'],r['Hash']):r for r in records(here/'igi1-hd.csv')}
    verified={(r['Key'],r['Png']):r for r in records(art/'pbr-audit/current.csv') if r['State']=='verified'}
    assert len(variants)==len(catalog)==len(verified)==1672
    slots=defaultdict(list)
    for tag in ('world','model'):
        for r in records(here/f'{tag}-evidence.csv'):slots[r['Key']].append(r)
    actors=defaultdict(set)
    for m in range(1,15):
        for key in re.findall(r'Authored model surface (\S+) \(', (art/f'pbr-views01/M{m}-live.log').read_text(errors='replace')):
            actors[key].add(m)
    specials={(r['Key'],r['Hash']):r['Review'] for r in records(here/'special-passes.csv')}
    rows=[]
    for r in variants:
        k=r['Key']
        id=(k,r['Png'])
        if id not in specials and not r['Stage'].startswith(('common.res','inactive atlas')):continue
        ref=catalog[id]
        v=verified[id]
        assert v['Source']==r['EntrySHA256']
        file=art/'material-audit'/ref['Image']
        assert hashlib.sha256(file.read_bytes()).hexdigest().upper()==r['Png']
        with Image.open(file) as img:
            assert img.size==(int(ref['Width']),int(ref['Height']))
            a=img.convert('RGBA').getchannel('A')
            low,high=a.getextrema()
            pct=round(100*(1-a.histogram()[255]/(img.width*img.height)),3)
        same=[x for x in slots[k] if x['Png']==r['Png'] and x['Source']==r['EntrySHA256']]
        if id in specials:
            assert all(x['Action']=='effects' and x['Live']=='False' for x in same)
            status='Special pass'
            note=specials[id]
        elif r['Stage'].startswith('inactive'):
            status='Inactive atlas'
            note='M14 rejects the terrain octree. No active tile draw.'
        else:
            assert not same and all(x['Source']!=r['EntrySHA256'] and x['Png']!=r['Png'] for x in slots[k])
            status='Different live artwork' if slots[k] else 'No matching slot name'
            note='Keep isolated. A model upload by name alone does not establish a source match.'
        rows.append(dict(Key=k,Name=ref['Guess'],Status=status,Archive=v['Archive'],Entry=v['Entry'],Digest=v['Source'],
                         PNG=r['Png'],Image=ref['Image'],AlphaMin=low,AlphaMax=high,PercentBelow255=pct,
                         SameNameMissions=' '.join(x['Mission'] for x in slots[k]),
                         ActorNameOnly=' '.join(map(str,sorted(actors[k]))),
                         MatchingBindings=len(same),BeforeID=' '.join(x['BeforeID'] for x in same),
                         AfterID=' '.join(x['AfterID'] for x in same),Review=note))
    print(Counter(r['Status'] for r in rows),sum(x['MatchingBindings'] for x in rows))
    print(Counter(x['Status'] for x in rows if x['ActorNameOnly']))
    assert len(rows)==256
    write(here/'exceptions.csv',rows)
    gallery=[header,"""<title>IGI 1 · HD exceptions</title><h1>HD exceptions</h1>
<p>Each image is the verified override. Effects use separate render passes. Inspector links compare the model grid with and without authored maps installed. The grid tests the binding. It cannot show animation, decal projection or water motion.</p>
<p>For common and inactive variants, use the archive and digest in the CSV to check future bindings. An identical name can refer to different artwork in another pack.</p>
<nav><a href="exceptions.csv">Fingerprints and IDs</a><a href="special-passes.csv">Effect notes</a></nav>"""]
    for prefix,count in [('1006_anim',26),('1010_anim',3)]:
        selected=[x for x in rows if x['Key'].startswith(prefix)]
        assert sorted(int(x['Key'][len(prefix):len(prefix)+3]) for x in selected)==list(range(count))
    for status in ('Special pass','Different live artwork','No matching slot name','Inactive atlas'):
        selected=[x for x in rows if x['Status']==status]
        gallery.append(f'<details {"open" if status=="Special pass" else ""}><summary>{status} · {len(selected)}</summary><section>')
        for row in selected:
            path='material-audit/'+row['Image']
            key=escape(row['Key'])
            image=link(path,f'<img style="height:124px;object-fit:contain;background:#263333" loading="lazy" alt="{key}" src="../../artifacts/{escape(path)}">')
            ids=[]
            for m,a,b in zip(row['SameNameMissions'].split(),row['BeforeID'].split(),row['AfterID'].split()):
                ids.append(f'M{m} {link(a,"HD")} / {link(b,"PBR")}')
            gallery.append(f'<figure><strong>{key}</strong>{image}<small>{escape(row["Name"])} · α {row["AlphaMin"]}–{row["AlphaMax"]}<br>{escape(row["Review"])}</small><br>{" · ".join(ids)}</figure>')
        gallery.append('</section></details>')
    (here/'exceptions.html').write_text('\n'.join(gallery)+'</html>',encoding='utf-8')
if __name__=='__main__':main()
