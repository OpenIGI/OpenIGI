"""Reconcile weak grid samples with placements and isolated native slots."""
from conditions import *
from collections import Counter

def main(folder):
    focus={(r['Mission'],r['Key']):r for r in records(here/'focus-review.csv')}
    cases=records(here/'targeted-review.csv')
    cells=[]
    results=[]
    html=[header,"""<title>IGI 1 · Model slot inspection</title><h1>Isolated model slots</h1>
<p>Each pair uses the same camera and the original MEF triangles, scale and UVs. These are isolated draws in the game. A crosshair hit identifies the slot even when alpha testing removes it. Background lighting and roughness can differ between builds. The grid and Cycles previews are in Close-ups.</p>
<nav><a href="cell-review.csv">30 camera pairs</a><a href="resolution.csv">60 grid flags</a><a href="exceptions.csv">256 exceptions</a></nav>"""]
    for r in cases:
        m,k=r['Mission'],r['Key']
        f=focus[m,k]
        assert f['Png']==r['Png'] and f['Source']==r['Source']
        with Image.open(art/'material-audit'/r['Image']) as img:
            alpha=img.convert('RGBA').getchannel('A')
            low,high=alpha.getextrema()
            coverage=round(100*sum(alpha.histogram()[128:])/(img.width*img.height),3)
        model=r['Pass']=='model'
        note=f['Notes']
        if model:
            note='Inspector confirmed the original isolated slot. No gameplay placement confirmed.'
        if r['Context']=='Collapsed UVs' and model:
            note+=' No UV area on this slot. '+('Candidate alternate: '+r['AlternateUV']+'.' if r['AlternateUV'] else 'No intact alternate found.')
        if high<128:note+=' All source texels fall below the ordinary 128 alpha cutoff. Check separate blend paths.'
        elif coverage<100:note+=f' {coverage}% of source texels reach 128 alpha.'
        results.append(dict(Mission=m,Key=k,Source=r['Source'],Context=r['Context'],Evidence='Isolated MEF' if model else f['Status'],
                            PlacedAngles=f['Angles'],IsolatedAngles=2 if model else 0,AlphaMin=low,AlphaMax=high,
                            Coverage128Pct=coverage,Alternate=r['AlternateUV'],Notes=note))
        if not model:continue
        views=[x for x in records(folder/f'M{m}.csv') if x['Key']==k]
        assert [x['Angle'] for x in views]==['0','1']
        html.append(f'<details><summary>M{m} · {k} &nbsp; / &nbsp; {r["Model"]} · slot {r["Slot"]} · {views[0]["Blend"]}</summary><p>{escape(note)}</p><section>')
        for v in views:
            assert v['HDHit']==v['PBRHit']==k
            assert all(v[tag]==r[tag] for tag in ('Geometry','Width','Height','Slot','Source','Archive','Entry','Model'))
            v.update(Png=r['Png'],AlphaMin=low,AlphaMax=high,Coverage128Pct=coverage,Notes=note)
            for tag in ['HD','PBR']:
                for name in ['Lit','ID','Rough']:photo(v[tag+name])
                img=link(v[tag+'Lit'],f'<img loading="lazy" alt="{k} {tag}" src="../../artifacts/{v[tag+"Lit"]}">')
                html.append(f'<figure>{tag} · view {int(v["Angle"])+1}{img}{link(v[tag+"ID"],"Inspector")} · {link(v[tag+"Rough"],"Roughness")}</figure>')
            cells.append(v)
        html.append('</section></details>')
    assert len(cells)==30 and len(results)==60
    write(here/'cell-review.csv',cells)
    write(here/'resolution.csv',results)
    (here/'cells.html').write_text('\n'.join(html)+'</html>',encoding='utf-8')
    print(Counter(r['Evidence'] for r in results))
    print('Below cutoff',Counter(r['Key'] for r in results if r['AlphaMax']<128))
if __name__=='__main__':main(art/('pbr-'+sys.argv[1]))
