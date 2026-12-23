"""Bake two ground choices from the checked Poly Haven library and the current HD PBR studies.
Run with no arguments to bake all families, or pass dry, winter and/or world for a review batch.
"""
import csv, hashlib, json, os, sys
from pathlib import Path
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image
from scipy.ndimage import uniform_filter, zoom

here=Path(__file__).resolve().parent
repo=here.parents[2]
audit=repo/'artifacts/terrain-match'
assets=repo/'apps/OpenIGI.Composition/Assets'
output=assets/'Ground'
controls=json.loads((here/'controls.json').read_text())
library=json.loads((here/'sources.json').read_text())
channels=('Base','Normal','ORM')
def read(path):
    with path.open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def unit(x):return np.clip(x,0,1)
def mix(a,b,x):return a+(b-a)*x
def ramp(x,a,b):
    v=unit((x-a)/(b-a))
    return v*v*(3-2*v)
def byte(x):return np.clip(np.rint(x),0,255).astype('uint8')
def blur(a,n):
    return uniform_filter(a,(n,n,1) if a.ndim==3 else n,mode='wrap')
def field(rng,h,w,rows,cols):
    a=rng.standard_normal((rows,cols),dtype='f')
    return zoom(a,(h/rows,w/cols),grid_mode=True,mode='grid-wrap',order=3)
def average(rgb):return rgb.mean((0,1),dtype=np.float64).astype('f')

# The 8x8 script grids repeat these blocks. The last two pairs are different images
# on the two winter variants. Ice and the airborne cliff never share a file.
dry=[[0],[1,2],[3,4,5,6],[7,8,9,10],[11],[12,13],[14,15],[16,17]]
winter=[[0,1],[2,3,4,5],[6,7],[8,9],[10,11]]
groups={'dry':[['M1.'+str(i) for i in g] for g in dry],
        'winter':[['M7.'+str(i) for i in g] for g in winter]+[['M8.10','M8.11']],
        'world':[[k] for k in controls if not k.startswith('M')]}
# Some diffuse pages have several roles. Only their registered building/road models may
# use the alternatives. Horizontal shared pages also require an upward-facing subset.
restrict={'400_06_1':'403','400_10_1':'403','401_02_1':'323 325 368 401 402 413',
          '401_11_1':'325 364 401 402 403 452 471','401_15_1':'401 452 472 490',
          '402_01_1':'402 430','402_21_1':'327','402_22_1':'327 400 402 420 425 438 440 456 462 464 470 488 490',
          '409_10_1':'400 401 402 403 409 458 490','429_02_1':'400 401 403 404 405 409 412 413 416 418 419 420 421 422 423 424 426 427 428 429 432 435 442 443 444 446 447 448 449 459 463 470',
          '446_01_1':'446','463_01_1':'463'}
flat=set('400_06_1 400_10_1 401_02_1 401_11_1 401_15_1 402_01_1 402_22_1 402_23_1 402_24_1 409_10_1 413_03_1 417_01_1 423_02_1 429_02_1 446_01_1 463_01_1 463_04_1'.split())
# Structured artwork must keep its own joints, sleepers and road paint. Only
# plain repeatable sheets use the second phase on meshes.
vary=set('359_01_1 364_03_1 401_02_1 401_11_1 401_15_1 402_22_1 402_23_1 409_10_1 413_03_1 429_02_1 446_01_1 449_01_1 463_03_1 490_06_1'.split())

def scan(name,h,w,seed,single=False):
    """Sample all maps in lockstep. Use de-correlated offsets with two scales of noise on a torus."""
    def sample(ch,mode):
        path=audit/'maps'/name/(ch+'.jpg')
        assert sha(path)==library[name]['maps'][ch]['sha256'],path
        with Image.open(path) as im:
            a=im.convert(mode)
            if a.size!=(w,h):a=a.resize((w,h),Image.Resampling.LANCZOS)
            return np.asarray(a,dtype='f')
    rgb=sample('Diffuse','RGB')
    normal=(sample('nor_gl','RGB')[:,:,:2]-127.5)/127.5
    rough=sample('Rough','L')/255
    height=sample('Displacement','L')/255
    ao=sample('AO','L')/255
    # Keep AO separate. Use the actual displacement field for shallow longer slopes.
    z=blur(height,5)
    normal[:,:,0]-=.35*(np.roll(z,-1,1)-np.roll(z,1,1))
    normal[:,:,1]+=.35*(np.roll(z,-1,0)-np.roll(z,1,0))
    data=np.dstack((rgb,normal,rough,ao))
    rng=np.random.default_rng(seed)
    yy,xx=np.ogrid[:h,:w]
    def offset():
        return np.roll(data,(rng.integers(h),rng.integers(w)),axis=(0,1))
    # Do not rotate the scan without rotating the tangent vectors. Locations
    # and phase weights are identical for colour, normals, roughness and AO.
    a=offset()
    if single:
        # A second phase would superimpose an unrelated set of mortar lines.
        return a
    b=offset()
    mask=ramp(field(rng,h,w,6,6)+.28*field(rng,h,w,17,17),-.72,.74)
    data=mix(a,b,mask[:,:,None])
    return data

def pair(key,hd,a,b,noise,blend):
    """Two scan masks. The scan comparison has no HD colour in the terrain substrate."""
    value=hd.mean(2)
    green=hd[:,:,1]-hd[:,:,0]
    snow=ramp(value,112,185)
    grey=ramp(value,144,211)
    masks={
      'M1.0':(1-snow,.22),'M1.1':(snow,.19),'M1.2':(snow,.065),
      'M1.3':(.23,.23),'M1.4':(.34,.34),'M1.5':(.32,.32),'M1.6':(.27,.27),
      'M1.7':(ramp(green,7,-6),.42),'M1.8':(ramp(green,1,15)*.59,.38),
      'M1.9':(ramp(green,8,-9)*.81,.32),'M1.10':(ramp(green,-4,9),.48),
      'M1.11':(.24,.24),'M1.13':(.24,.24),'M1.14':(ramp(green,10,-4),.53),
      'M1.16':(.27,.27),'M1.17':(.26,.26),
      'M7.2':(grey,.77),'M7.3':(1-grey,.12),'M7.4':(grey,.79),'M7.5':(1-grey,.10),
      'M7.6':(snow,.71),'M7.7':(1-snow,.12),'M7.10':(grey*.5,.34),'M7.11':(.38,.38),
      'M8.10':(grey,.29),'M8.11':(1-grey,.51),
      '322_01_1':(.35,.35),'328_02_1':(snow,.12),'328_04_1':((1-snow)*.32,.08),
      '359_01_1':(.25,.25),'364_03_1':(.34,.34),'402_22_1':(.26,.26),'402_23_1':(.28,.28),
      '402_24_1':(.28,.28),'423_02_1':(.26,.26),'449_01_1':(.45,.45)}
    # Snow lips and banks have HD-defined outlines on meshes, shared by both modes.
    explicit=key in ('328_02_1','328_04_1') or (not key.startswith('M') and key not in masks and key in snow_edges)
    weight=masks.get(key,(snow,.32) if key in snow_edges else (.3,.3))[0 if blend or explicit else 1]
    if np.isscalar(weight):weight=ramp(noise+float(weight)*2-1,-1,1)
    return mix(a,b,weight[:,:,None])

snow_edges=set('359_02_1 409_22_1 422_03_1 422_04_1 429_03_1 444_01_1 444_02_1 447_02_1 463_01_1'.split())
courses={'400_06_1','400_10_1','364_02_1','423_02_1','463_04_1','463_01_1'}
trim={'325_01_1','417_01_1','402_21_1'}
def substrate(key,hd,metal,blend):
    """One means ground. Retain all other atlas regions unchanged in both versions."""
    h,w=metal.shape
    y,x=np.ogrid[:h,:w]
    y=(y+.5)/h
    x=(x+.5)/w
    v=hd.mean(2)
    if key=='322_01_1':
        # The two rails run horizontally. Protect the timber sleepers between them.
        rails=(np.abs(y-.258)<.047)|(np.abs(y-.743)<.047)
        timber=(np.abs((x*6+.20)%1-.5)<.232)&(y>.26)&(y<.74)
        return (~rails&~timber)*ramp(metal,30,4)
    if key=='327_01_1':return ramp(v,143,102)
    if key=='328_02_1':return 1-ramp(hd[:,:,0]-hd[:,:,2],10,44)
    if key=='338_02_1':return np.full_like(v,.18)
    if key=='409_05_1':return ramp(y-x*.43,.08,.115)*ramp(v,18,38)*(x>.16)
    if key in ('443_02_1','459_07_1','463_10_1'):return ramp(v,145,194)
    if not blend:
        # Retain geometry-defining bands only. The stone and brick scans have
        # their own courses and must not also show the old mortar underneath.
        if key=='417_01_1':return ramp(np.minimum(x,1-x),.096,.125)
        if key=='325_01_1':return ramp(np.abs(y-.37),.066,.093)*ramp(y,.08,.13)*ramp(y,.955,.92)
        if key=='402_21_1':return ramp(np.abs(y-.69),.065,.13)*ramp(y,.1,.16)*ramp(y,.94,.87)
        return np.ones_like(v)
    if key in courses:
        return .72-.50*ramp(np.abs(v-blur(v,13)),7,24)
    if key in trim:return .62*ramp(v,49,103)
    return np.ones_like(v)

rows=[r for r in read(audit/'matches.csv') if r['State']=='Active']
previous={(r['Key'],r['Png']):r for r in read(here.parent/'clear-materials.csv')}
def prior(r):return previous[r['Key'],r['HD_SHA256']]
def study(k):return next(r for r in rows if r['Study']==k)
def material(key):
    r=study(key)
    old=prior(r)
    assert old['Source']==r['Fingerprint']
    def fetch(ch,mode):
        path=assets/'Pbr'/old['Current']/(ch+'.png')
        assert sha(path)==old[ch]
        with Image.open(path) as im:return np.asarray(im.convert(mode),dtype='f')
    base=fetch('Base','RGBA')
    hd=base[:,:,:3]
    n=(fetch('Normal','RGB')[:,:,:2]-127.5)/127.5
    orm=fetch('ORM','RGB')/255
    h,w=hd.shape[:2]
    seed=int(r['Fingerprint'][:8],16)
    rng=np.random.default_rng(seed)
    ctl=controls[key]
    a=scan(r['Primary'],h,w,seed+7)
    b=scan(r['Secondary'],h,w,seed+13) if r['Secondary'] else None
    noise=.67*field(rng,h,w,4,4)+.32*field(rng,h,w,12,12)
    original=np.dstack((hd,n,orm))
    def finish(blend):
        mask=substrate(key,hd,orm[:,:,2]*255,blend)[:,:,None] if not key.startswith('M') else 1.
        s=pair(key,hd,a,b,noise,blend) if b is not None else a
        if key in courses and not blend:
            s=scan(r['Primary'],h,w,seed+7,single=True)
            if key=='463_01_1':s=mix(s,b,ramp(noise,.25,1.2)[:,:,None])
        rgb=s[:,:,:3]
        grain=rgb-blur(rgb,7)
        if blend:
            power=ctl['HD colour']
            # Match the calibrated palette while keeping the scan's small scale contrast.
            graded=rgb*np.clip((average(hd)+5)/(average(rgb)+5),.57,2.1)
            rgb=mix(graded,hd,power)+power*grain*ctl['Grain']
        rgb=rgb+grain*(ctl['Grain']-1)*.52
        xy=s[:,:,3:5]*ctl['Normal gain']+(.19*n if blend else 0)
        xy=xy/np.maximum(1,np.linalg.norm(xy,axis=2,keepdims=True)/.42)
        rough=ctl['Dry roughness']+.64*(s[:,:,5]-s[:,:,5].mean())
        if blend:rough=mix(rough,orm[:,:,1],.21)
        out=np.dstack((rgb,xy,s[:,:,6],np.clip(rough,.32,.98),np.zeros_like(rough)))
        return mix(original,out,mask).astype('f')
    return base[:,:,3],finish(True),finish(False)

def loop(tile):
    # Bring each opposite pair to the same value at the boundary, feather inward.
    out=tile.copy()
    for a in (out,out.transpose(1,0,2)):
        d=max(2,len(a)//18)
        t=(.5*ramp(np.arange(d,dtype='f'),d,0))[:,None,None]
        l,r=a[:d],a[:-d-1:-1]
        delta=t*(r-l)
        l+=delta
        r-=delta
        r[0]=l[0]
    return out

def terrain_family(images,seed):
    """Keep both texture samples continuous where two different tile IDs meet."""
    h,w=images[0].shape[:2]
    assert h==w and h%32==0 and all(a.shape==images[0].shape for a in images)
    rng=np.random.default_rng(seed)
    mean=np.mean([average(a) for a in images],axis=0)
    mean[3:5]=0
    y,x=np.ogrid[:h,:w]
    def distance(u):
        return np.minimum(u,1-u)
    u,v=(x+.5)/w,(y+.5)/h
    # The shifted lookup in GBuffer.slang crosses the interior at 3/8 and 5/8.
    # Match the entire footprint around both phases, including the mip filter.
    dx=np.minimum(distance(u),abs(u-.375))
    dy=np.minimum(distance(v),abs(v-.625))
    d=np.minimum(dx,dy).astype('f')
    def balance(m):
        # A broad colour cast or baked shadow becomes a stripe when a page
        # repeats. Keep real grain and wear, leaving broad variation to the
        # continuous world-space field. Equalise before constructing joins.
        n=h//16+1
        local=blur(blur(m,n),n)
        amount=np.array([.88,.88,.88,.75,.75,.73,.68,0],dtype='f')
        avg=average(m)
        return m+(mean-avg)-(local-avg)*amount

    def patch(a,b,t):
        # Restore the small-scale contrast lost when two unrelated grains mix.
        f=t[:,:,None]
        result=mix(a,b,f)
        gain=1/np.sqrt(f*f+(1-f)**2)-1
        return result+gain*(result-blur(result,7))

    # Build a continuous reference from interiors, never from a mirrored edge.
    # Offset by half a page first so that the original cuts lie in the middle.
    pages=[balance(a) for a in images]
    def interior(a):
        # Crossing the centre of one axis can also cross an outer border of
        # the other. Stitch one axis at a time to keep the corners continuous.
        for axis,coord in ((0,v),(1,u)):
            mask=ramp(abs(coord-.5).astype('f'),.06,.17)
            a=patch(a,np.roll(a,h//2,axis),mask)
        return a
    shared=interior(pages[0])
    for j,page in enumerate(pages[1:],1):
        mask=ramp(field(rng,h,w,5,5)-.46*(j-1),-.48,.48)
        shared=patch(shared,interior(page),mask)
    shared+=mean-average(shared)
    # Pick a periodic translation with ordinary colour in *both* strips.
    # This keeps a broad snow patch or a dark rut from lining up across the map.
    for axis,shift in ((0,5),(1,3)):
        profile=shared[:,:,:3].mean(axis=1-axis)-mean[:3]
        score=np.zeros(h)
        for width in (8,16,32):
            bias=np.max(abs(uniform_filter(profile,(width,1),mode='wrap')),axis=1)
            score+=bias+np.roll(bias,-h*shift//8)
        shared=np.roll(shared,-int(score.argmin()),axis)
    # A full 16 texels to either side are identical on 512 px pages. Use an
    # irregular transition outside that zone instead of outlining each square.
    for page in pages:
        width=np.clip(.083+.018*field(rng,h,w,9,9),.055,.13)
        m=patch(shared,page,ramp(d,1/32,width))
        # Match the exact endpoint as well as the surrounding filter footprint.
        for a in (m,m.transpose(1,0,2)):
            a[0]=a[-1]=(a[0]+a[-1])*.5
        yield m

def assemble(keys):
    prepared=[material(k) for k in keys]
    manifests=[[] for k in keys]
    for version in (1,2):
        terrain=keys[0].startswith('M')
        if terrain:
            family=terrain_family([p[version] for p in prepared],int(study(keys[0])['Fingerprint'][:8],16))
        for i,k in enumerate(keys):
            r=study(k)
            old=prior(r)
            alpha=prepared[i][0]
            m=prepared[i][version]
            h,w=m.shape[:2]
            if terrain:
                m=next(family)
            elif k in vary or (version==2 and k in courses):
                m=loop(m)
            z=np.sqrt(unit(1-(m[:,:,3:5]**2).sum(2)))
            packed=(np.dstack((m[:,:,:3],alpha)),(np.dstack((m[:,:,3:5],z))+1)*127.5,m[:,:,5:]*255)
            bases=sorted({prior(t)['Base'] for t in rows if t['Study']==k})
            entry=dict(Source=r['Fingerprint'],Width=w,Height=h,Png=r['HD_SHA256'],PriorBases=bases,
                       Revision=version,Study=k,Models=restrict.get(k,'').split(),Flat=k in flat,Vary=k in vary)
            folder=output/r['Fingerprint']/('v'+str(version))
            folder.mkdir(parents=True,exist_ok=True)
            for name,data in zip(channels,packed):
                path=folder/(name+'.png')
                Image.fromarray(byte(data)).save(path,compress_level=6)
                entry[name]=sha(path)
            manifests[i].append(entry)
    for k,data in zip(keys,manifests):
        (output/study(k)['Fingerprint']/'variants.json').write_text(json.dumps(data,indent=2)+'\n')
    return keys

if __name__=='__main__':
    todo=[g for family in (sys.argv[1:] or groups) for g in groups[family]]
    assert sorted(controls)==sorted(k for gs in groups.values() for g in gs for k in g)
    for r in rows:
        assert prior(r)['Source']==study(r['Study'])['Fingerprint'],r['Key']
    with ProcessPoolExecutor(3) as pool:
        for keys in pool.map(assemble,todo):print(' '.join(keys),flush=True)
