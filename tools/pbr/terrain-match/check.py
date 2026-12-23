"""Validate ground maps, HD provenance and directed joins before packing."""
import json, hashlib
from bake import assets, audit, output, sha, prior, np, Image, controls, rows, repo, channels, vary, courses
from surfaces import recipes, library, study

levels=json.loads((audit/'routing.json').read_text())
folder=output/'Surfaces'
manifest=json.loads((folder/'library.json').read_text())
pages=manifest['Pages']
assert set(pages)=={r['Fingerprint'] for r in rows if r['Kind']=='Terrain'}
assert set(pages.values())==set(manifest['Surfaces'])==set(recipes)
for name,spec in manifest['Surfaces'].items():
    primary,secondary,_,cycles=recipes[name]
    assert spec['Repeats']==cycles and 4<=cycles<=512 and cycles%4==0,name
    assert spec['Sources']==[s for s in (primary,secondary) if s]
    for source in spec['Sources']:
        for ch in ('Diffuse','nor_gl','AO','Rough','Displacement'):
            assert sha(audit/'maps'/source/(ch+'.jpg'))==library[source]['maps'][ch]['sha256']
    for ch in ('Base','Normal','ARH'):
        p=folder/f'{name}-{ch}.jpg'
        assert sha(p)==spec[ch],p
        with Image.open(p) as im:
            assert im.mode=='RGB' and im.size==(1024,1024),p
            im.load()
surface={k:pages[study(k)['Fingerprint']] for k in controls if k.startswith('M')}
edges={}
footprints={}
border_bias=[]
assert len(rows)==255
assert set(controls)==set(r['Study'] for r in rows)
assert len({r['Fingerprint'] for r in rows})==len(controls)
for r in rows:
    k=r['Study']
    old=prior(r)
    assert sha(audit.parent/'material-audit'/r['HD'])==r['HD_SHA256']==old['Png']
    root=output/r['Fingerprint']
    data=json.loads((root/'variants.json').read_text())
    assert len(data)==2
    for v,entry in enumerate(data,1):
        assert entry['Study']==k and entry['Revision']==v
        assert entry['Source']==old['Source']==r['Fingerprint'] and entry['Png']==r['HD_SHA256']
        assert old['Base'] in entry['PriorBases']
        if (k,v) in edges:continue
        samples=[]
        for ch in channels:
            p=root/f'v{v}'/(ch+'.png')
            assert sha(p)==entry[ch],p
            with Image.open(p) as im:
                assert im.size==(entry['Width'],entry['Height'])
                raw=np.asarray(im)
            if ch=='Normal':
                length=np.linalg.norm(raw.astype('f')/127.5-1,axis=2)
                assert np.max(np.abs(length-1))<.008,(k,length.min(),length.max())
            elif ch=='Base':
                with Image.open(assets/'Pbr'/old['Current']/'Base.png') as baseline:
                    assert np.array_equal(np.asarray(baseline.convert('RGBA'))[:,:,3],raw[:,:,3])
            # Mesh alpha is a separate original coverage mask. Compare it to HD above.
            samples.append(raw[:,:,:3] if ch=='Base' and not k.startswith('M') else raw)
        m=np.concatenate(samples,axis=2)
        edges[k,v]=[m[0].copy(),m[-1].copy(),m[:,0].copy(),m[:,-1].copy()]
        if k.startswith('M'):
            # Compare entire repeat-filter footprints at both lookups through
            # the 32-pixel mip, including colour, alpha, normal and ORM.
            bands=[]
            level=m.astype('f')
            while len(level)>=32:
                for axis,shift in ((0,5),(1,3)):
                    n=level.shape[axis]
                    radius=n//32
                    for centre in (0,n*shift//8):
                        strip=np.take(level,np.arange(centre-radius,centre+radius),axis=axis,mode='wrap')
                        bands.append(hashlib.sha256(strip.tobytes()).digest())
                h,w,c=level.shape
                level=level.reshape(h//2,2,w//2,2,c).mean((1,3))
            footprints[k,v]=tuple(bands)
            # Equal edge pixels alone allow a light or dark band at every join.
            rgb=m[:,:,:3].astype('f')
            avg=rgb.mean((0,1),dtype=np.float64)
            for axis,shift in ((0,5),(1,3)):
                for centre in (0,len(rgb)*shift//8):
                    strip=np.take(rgb,np.arange(centre-8,centre+8),axis=axis,mode='wrap')
                    border_bias.append(float(abs(strip.mean((0,1))-avg).max()))
        if k in vary or (k in courses and v==2):
            assert np.array_equal(m[0],m[-1]) and np.array_equal(m[:,0],m[:,-1]),k

grids=joins=0
for level in levels:
    mission=level['mission']
    table={int(i):r['Study'] for r in rows if r['Kind']=='Terrain' and r['Packs']==str(mission)
           for i in r['RawIndices'].split()}
    if not table:
        assert mission==14
        continue
    for grid in level['grids']:
        cells=[table[i] for i in grid['tiles']]
        assert len(cells)==64
        grids+=1
        for i,k in enumerate(cells):
            right=cells[(i//8)*8+(i+1)%8]
            below=cells[(i+8)%64]
            assert surface[k]==surface[right]==surface[below],(k,right,below)
            for v in (1,2):
                assert np.array_equal(edges[k,v][3],edges[right,v][2]),(k,right)
                assert np.array_equal(edges[k,v][1],edges[below,v][0]),(k,below)
                assert footprints[k,v]==footprints[right,v]==footprints[below,v],(k,right,below)
                joins+=2
assert grids==100 and joins==25600
print(len(pages),'pages',len(recipes),'shared scans',grids*64*2,'world-space neighbours')
print(len(rows),'bindings',len(edges),'sets',grids,'grids',joins,'pixel-exact joins')
print('Maximum 16-pixel border colour bias',round(max(border_bias),2),'of 255')
assert max(border_bias)<10
