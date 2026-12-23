"""Validate vehicle bindings, channel data and HD provenance before packing."""
from bake import *
from collections import defaultdict

def check():
    pairs=defaultdict(set)
    meshes=set()
    report=[]
    for r in slots:
        k=r['Key']
        assert r['Bound']=='True' and k in parts
        pairs[k].add((r['Model'],int(r['Slot'])))
        f=art/'vehicle-live/mesh'/(r['Geometry']+'.bin')
        if f not in meshes:
            assert sha(f)==r['Geometry']
            coords=np.fromfile(f,'<f4').reshape(-1,3,5)
            assert len(coords) and np.isfinite(coords).all()
            meshes.add(f)
    assert len(parts)==len(pairs)==224
    for k in parts:
        meta=out/k/'finish.json'
        entry=json.loads(meta.read_text())
        assert pairs[k]=={(n,i) for n,ids in entry['Bindings'].items() for i in ids}
        variants=json.loads((assets/'Pbr'/k/'variants.json').read_text())
        for v in variants:
            for field in ('Png','Width','Height','Source'):assert entry[field]==v[field]
            assert entry['PriorBase']==v['Base']
        source=sources[k,entry['Png']]
        original=art/'material-audit'/source['Image']
        assert sha(original)==entry['Png']
        with Image.open(original) as image:hd=np.asarray(image.convert('RGBA'))
        images=[]
        for ch in ('Base','Normal','ORM'):
            p=out/k/entry['Source']/(ch+'.png')
            assert sha(p)==entry[ch]
            with Image.open(p) as image:
                assert image.size==(entry['Width'],entry['Height'])
                images.append(np.asarray(image))
        color,normal,orm=images
        assert np.array_equal(color[:,:,3],hd[:,:,3])
        n=normal.astype('f')/127.5-1
        assert np.max(np.abs(np.linalg.norm(n,axis=2)-1))<.008 and np.all(n[:,:,2]>.5),k
        assert orm[:,:,1].min()>=20
        if k[:6] in ('600_01','600_34','616_02'):
            assert orm[0,0,2]==0 and orm[0,0,1]>175 and orm[:,:,2].max()>160
        if k[:6] in ('600_04','600_23','616_03','616_12','617_04','618_07'):
            assert not orm[:,:,2].any() and np.std(n[:,:,:2])<.055
        if k=='600_30_1_argb8888':assert color[:,:,:3].mean()>220 and color[:,:,3].max()<128
        if k=='600_23_1':assert orm[:,:,1].mean()>190
        if k in ('614_02_1','614_03_1','614_07_1','700_05_1','709_01_1','702_04_1','702_06_1'):
            assert orm[:,:,2].max()==0 and np.std(n[:,:,:2])<.055,k
        if k in ('700_20_1','601_26_1','614_21_1','702_05_1','702_08_1'):
            assert orm[:,:,2].max()>128 and orm[:,:,2].min()==0,k
        if k in ('614_10_1','700_23_1','713_01_1'):
            assert orm[:,:,1].mean()>195 and orm[:,:,2].max()==0,k
        report.append(dict(Key=k,Part=entry['Part'],HD=source['Image'],Png=entry['Png'],Source=entry['Source'],
                          Width=entry['Width'],Height=entry['Height'],Slots=len(pairs[k]),**controls[k],
                          RoughnessMin=int(orm[:,:,1].min()),RoughnessMax=int(orm[:,:,1].max()),
                          UvBindings=' '.join(f'{name}/{i}' for name,i in sorted(pairs[k])),
                          Folder=(out/k/entry['Source']).relative_to(repo).as_posix(),Base=entry['Base'],
                          Normal=entry['Normal'],ORM=entry['ORM']))
    print(len(meshes),'unique UV meshes',len(slots),'mission slots',sum(map(len,pairs.values())),'distinct bindings',
          len(report),'verified pages',len(report)*3,'map files')
    return report

if __name__=='__main__':check()
