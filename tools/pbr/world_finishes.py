"""Campaign finishes. All painting coordinates are normalized, top left origin, on the full HD map."""
from pathlib import Path
import numpy as np
import csv, hashlib
here=Path(__file__).parent
audit=here.parents[1]/'artifacts/pbr-audit'
listing=here/'world-studies.csv'
assert hashlib.sha256(listing.read_bytes().replace(b'\r\n',b'\n')).hexdigest()=='9fe9d02cce88d88fe356a98e0e85332316b18e1cbfc38b495e67e935eb75f6ef'
with listing.open(encoding='utf-8-sig') as file: studies=list(csv.DictReader(file))
codes=(here/'world-finishes.txt').read_text().split()
assert len(studies)==len(codes)
def batch(index):
    if index>40:
        listing=here/'model-studies.csv'
        assert hashlib.sha256(listing.read_bytes().replace(b'\r\n',b'\n')).hexdigest()=='cbd3c9d2d1c322c19055b24e7bc5fd654646fb234ceb246833267c0c8ad421bd'
        with listing.open(encoding='utf-8-sig') as file: extra=list(csv.DictReader(file))
        more=(here/'model-finishes.txt').read_text().split()
        assert len(more)==len(extra)
        index-=40
        pool,finishes,first=extra,more,721
    else:
        pool,finishes,first=studies,codes,1
    rows=[dict(r) for r in pool[(index-1)*18:index*18] if finishes[int(r['Id'])-first]!='special99']
    for r in rows:
        geom=np.fromfile(audit/'geometry'/(r['Geometry']+'.bin'),dtype='<f4').reshape(-1,5)
        assert np.isfinite(geom).all() and len(geom)%3==0
        r.update(Width=int(r['Width']),Height=int(r['Height']),Slot=int(r['Slot']),
                 Vertices=geom,Finish=finishes[int(r['Id'])-first])
    return rows

# Surface inserts. A metal contact or chrome lip does not make the surrounding paint conductive.
inserts={
  951:[(.54,.06,.65,.25)],994:[(.19,.16,.79,.34),(.23,.66,.76,.80)],
  998:[(.06,.24,.34,.86)],1020:[(.08,.09,.46,.54)],1027:[(.04,.04,.47,.35)],
  1039:[(.43,.29,.51,.46)],1040:[(.32,.43,.47,.56)],1049:[(.06,.47,.28,.7),(.4,.47,.59,.7)],
  1077:[(.08,.24,.20,.47)],1078:[(.46,.22,.59,.47),(.46,.68,.59,.92)],
  1079:[(.50,.40,.62,.60)],1087:[(.03,.31,.94,.82)],1090:[(.1,.06,.20,.18),(.81,.06,.91,.18)],
  1091:[(.15,.06,.23,.18),(.48,.06,.56,.18)],1092:[(.42,.06,.49,.18),(.77,.06,.86,.18)],
  1093:[(.14,.08,.23,.18),(.80,.08,.89,.18)],1106:[(.05,.06,.37,.45)],
  70:[(.15,.26,.81,.47)],79:[(.29,.06,.84,.18)],93:[(.39,.24,.59,.43),(.39,.53,.59,.74)],
  94:[(0,.15,.65,.36),(0,.57,.65,.79)],95:[(0,.18,.81,.78)],97:[(0,.2,.86,.81)],
  107:[(.06,.08,.23,.30),(.59,.15,.71,.36)],108:[(.06,.13,.22,.38),(.07,.55,.21,.8),(.74,.58,.84,.72)],
  111:[(.17,.14,.83,.31)],115:[(.2,.07,.53,.54)],118:[(.24,.50,.63,.74)],
  121:[(.64,.12,.72,.44)],156:[(.10,.09,.78,.62)],
  514:[(.21,.52,.71,.76)],518:[(.25,.36,.53,.77)],556:[(.21,.08,.31,.47),(.7,.08,.8,.47)],
  567:[(.06,.13,.16,.34),(.89,.13,.99,.34)],568:[(.25,.27,.54,.67)],571:[(.03,.07,.33,.24)],
  618:[(.34,.02,.99,.44)],624:[(.84,.59,.94,.71)],628:[(.02,.11,.99,.88)],
  631:[(0,0,1,.48)],632:[(.01,.04,.37,.31)],633:[(.37,.06,.68,.18)],
  637:[(.46,.29,.88,.86)],642:[(.03,.60,.23,.77),(.78,.60,.96,.77)],
  643:[(.03,.60,.23,.77),(.78,.60,.96,.77)],654:[(.66,.38,.99,.57)],658:[(.01,.02,.35,.37)],
  669:[(.33,.31,.72,.86)],688:[(0,.25,.54,.78)],692:[(.29,.26,.76,.53)]}
def finish(row,rgb,alpha):
    i=int(row['Id'])
    style=row['Finish'][:-2]
    base=float(row['Finish'][-2:])*.01
    with np.load(audit/'world-guides'/(row['Png']+'.npz')) as file:
        assert file['png'].item()==row['Png']
        xy=file['xy'].astype(np.float32)/127
        dry=file['dry'].astype(np.float32)/255
        wrap=file['wrap']
    h,w=alpha.shape
    assert (h,w)==dry.shape
    y,x=np.ogrid[0:h,0:w]
    x,y=(x+.5)/w,(y+.5)/h
    def box(a,b,c,d):
        return ((x>a)&(x<c)&(y>b)&(y<d)).astype('f')
    def oval(a,b,c,d):
        return np.clip((1-((x-a)/c)**2-((y-b)/d)**2)*min(w*c,h*d)*.5,0,1)
    def blur(t,axis,r):
        if not wrap[1-axis]:
            pads=[(0,0)]*t.ndim
            pads[axis]=(r,r)
            ext=np.pad(t,pads,mode='edge')
            return .25*(np.take(ext,range(t.shape[axis]),axis=axis)+np.take(ext,range(2*r,t.shape[axis]+2*r),axis=axis))+.5*t
        return (np.roll(t,r,axis)+np.roll(t,-r,axis)+2*t)*.25
    def low(t,steps):
        for j in range(steps):
            for axis in (0,1): t=blur(t,axis,2**j)
        return t
    flat=np.zeros_like(dry)
    smooth=style in 'glass lens reflection lamp screen diffuser glow red green alpha white falloff display ceramic'.split()
    mineral=style in 'pavers form masonry brick plaster concrete dirt turf tiles blocks courses coping stone shingles'.split()
    timber=style in 'woodh woodv floor planks stock boards crate wainscot siding'.split()
    grit=style in 'rust burnt canvas canvaswood leather track treadrubber rubber'.split()
    frost=style.startswith(('snow','frost'))
    # No relief from letterforms, printed maps, signage, decals or monitor content.
    printwork=style in 'paper sign stripe plate display screen keypad'.split()
    relief=.044 if smooth else .13 if printwork else .78 if mineral or grit or timber else .54
    if style in 'grille shutter louvre corrug vent rib tire hatch tread'.split():relief=.86
    if style in ('alpha','falloff','white','reflection'):relief=0
    var=np.clip(dry-np.median(dry),-.32,.32)
    rough=base+var*(.12 if smooth else .23 if printwork else .52 if grit else .39)
    cavity=flat.copy()
    metal=flat.copy()
    varnish=flat.copy()
    coat=flat.copy()
    if style in 'steel alloy brass bronze chrome cap fastener latch hinge bolt thread brass straps'.split():
        metal[:]=dict(chrome=.98,brass=.94,bronze=.76,alloy=.85,steel=.73).get(style,.81)
    elif style in ('blue','bore'):
        metal[:]=.37 if style=='blue' else .51
    if style=='hammer':
        metal=box(.64,.13,.93,.87)*.82
    if style=='track': metal[:]=.22
    if i==90:metal=.87*oval(.50,.45,.21,.29)
    if i==478:metal=.87*(oval(.50,.087,.15,.088)+oval(.51,.64,.15,.089))
    if i==462:
        for xx in (.15,.35,.53,.75,.96):
            for yy in (.11,.43):metal+=.73*oval(xx,yy,.027,.049)
    if i==503 or i==670:
        hub=oval(.50,.50,.317 if i==503 else .257,.317 if i==503 else .257)
        rough=.72+var*.35-hub*(.23 if i==503 else .32)
        metal=hub*(.16 if i==503 else .58)
    if i in (529,530):
        hub=oval(.5,.5,.15,.15)
        ring=oval(.5,.5,.49,.49)-oval(.5,.5,.43,.43)
        rough=.43+var*.31+.2*ring
        metal=.24*(1-ring)*(1-hub)
    if i==559:rough=.53+var*.4-metal*.21
    if i in (516,609):
        rough+=.08*np.abs(np.sin(2*np.pi*x*2))
    if i==562:metal[:]=0
    if i==154:cavity=oval(.5,.5,.205,.205)-oval(.5,.5,.16,.16)
    if i==169:cavity=oval(.50,.5,.30,.15)
    if i==961:cavity=oval(.50,.5,.30,.15)
    if i==972:cavity=oval(.50,.38,.28,.20)
    if i==948:cavity=oval(.5,.5,.34,.37)
    if i in (921,935):cavity=oval(.5,.5,.47,.47)
    if i==871:metal=.74*(box(0,0,.209,1)+box(.958,0,1,1))
    if i==873:metal=.57*(box(0,0,.084,1)+box(.40,.81,1,1))
    if i==870:metal=.42*box(.35,0,.59,1)
    if i==737:varnish=box(.11,.13,.98,.85)
    if i==951:varnish=oval(.24,.23,.09,.10)
    if i==871:rough+=.09*metal
    if i==1020:metal=.52*(oval(.62,.67,.085,.12)+oval(.86,.67,.085,.12))
    if i==1019:metal=.83*oval(.50,.49,.39,.39)
    if i in (1104,1105,1106):metal=box(.02,.05,.38,.3)*.10
    if i==723:
        for u in (.12,.36,.62,.86):metal+=.72*oval(u,.26,.042,.068)
    if i==725:metal=.79*box(.42,.68,.57,.79)
    if i==729:metal=.65*box(.34,.14,.67,.23)
    if i==742:metal=.82*(box(.16,.06,.34,.26)+box(.54,.30,.72,.51))
    if i==817:metal=.78*box(.63,.09,.82,.59)
    if i==845:metal=.77*oval(.52,.84,.079,.069)
    if i==777:varnish=oval(.49,.16,.28,.14)
    if style=='skin':
        relief=.17
        rough=base+.23*var
        if i==813:rough-=.16*box(0,0,.49,.74)
        if i==754:rough+=.21*box(0,0,1,.34)
        if i==766:rough+=.21*box(0,.61,1,1)
        if i==836:rough-=.08*box(0,0,1,.25)
    woven=style in 'twill cotton knit wool vest harness'.split()
    if woven:
        relief=.37
        rough=base+.24*var
        if i==734:rough-=.18*(box(.21,0,.27,1)+box(.68,0,.73,1))
        if i==847:rough-=.21*box(.77,.28,1,.38)
    if style in ('boot','glove','strap','pouch'):
        rough=base+.44*var
        if i in (727,792,848):rough+=.19*box(0,.91,1,1)
    if i==137:cavity=oval(.5,.5,.34,.34)
    if i==135:
        cavity+=box(0,.222,1,.269)+box(0,.584,1,.643)+box(0,.937,1,1)
    if i in (176,177):
        cavity+=box(.06,.13,.94,.17)+box(.06,.85,.94,.89)
    if i in (170,171):
        for v in (.315,.65):cavity+=box(0,v,1,v+.033)
    if i==85:
        for v in (.06,.19,.32,.45,.58,.71,.84):cavity+=box(.23,v,.76,v+.043)
    if i==508:
        for v in (.13,.25,.37,.49,.61,.73):cavity+=box(.16,v,.81,v+.05)
    if i==642:
        for v in (.10,.19,.28,.37):cavity+=box(.09,v,.91,v+.048)
    for rect in inserts.get(i,[]):varnish=np.maximum(varnish,box(*rect))
    if i==73:varnish=oval(.51,.50,.06,.06)
    if i==142:varnish=oval(.5,.5,.17,.17)
    if i==687:varnish=box(.38,.14,.66,.42)+box(.75,.21,.92,.43)
    if i in (451,481,485):
        varnish=box(.066,.06,.94,.92)
        for t in ({451:[.31,.5,.69],481:[.17,.33,.5,.67,.835],485:[.5]}[i]):
            varnish*=1-box(t-.014,0,t+.014,1)
        for t in ({451:[.27,.34,.50,.72],481:[.46,.65],485:[.19,.36,.5,.66,.83]}[i]):
            varnish*=1-box(0,t-.013,1,t+.013)
        rough=.53+.22*var
    if frost:
        # Baked snow at fixed courses, independent of dynamic snow cover.
        v={422:.34,424:.58,425:.81,427:.72,428:.94,465:.28,421:.89,423:.91,420:.82}.get(i,.19)
        edge=x if style=='snowside' else y
        coat=np.broadcast_to(np.clip(.5+(edge-v)*35,0,1),(h,w)).copy()
        if style in ('snowtop','snowcap','frostwall','frostbrick','frostone','frostbag') and i not in (424,425,421):coat=1-coat
        if style=='snow':coat[:]=1
        if i in (421,424,425):coat=np.maximum(coat,box(0,0,1,.096))
        rough=rough*(1-coat)+(.89+.16*var)*coat
    # Analytic slope of bevels painted above plus aligned wood pore and textile microstructure.
    rng=np.random.default_rng(int(row['Png'][:8],16))
    grain=rng.standard_normal(dry.shape,dtype=np.float32)
    if timber:
        axis=0 if style in ('woodv','wainscot') else 1
        for radius in (1,2,4):grain=blur(grain,axis,radius)
        rough+=grain*.058
    amp=.059 if mineral or grit else .043 if timber else .024 if frost else .009 if not smooth else 0
    height=(grain*amp-.46*low(cavity,1))
    if woven:
        yarn=2*np.pi*(x*max(1,w//4)+y*max(1,h//6))
        height+=.026*np.sin(yarn)+.016*grain
    if style=='skin':height+=.006*grain
    gy,gx=np.gradient(height)
    slope=xy*relief*(1-.48*coat[:,:,None])+np.dstack((-gx,gy))
    rough=rough*(1-varnish)+(.205+.17*var)*varnish+.105*cavity
    if i==777:rough=rough*(1-varnish)+.57*varnish
    slope*=1-.88*varnish[:,:,None]
    metal*=1-varnish
    # Keep cutout borders and atlas padding flat, even when the centre is transparent.
    if row['Blend']=='Translucent':
        edge=np.minimum.reduce([np.roll(alpha,k,axis) for k in (-1,0,1) for axis in (0,1)])
        slope*=np.clip(edge[:,:,None]*5,0,1)
        metal*=np.clip(edge*5,0,1)
    if not wrap[0]: slope[:,[0,-1]]=0
    if not wrap[1]: slope[[0,-1],:]=0
    n=np.dstack((slope,1+flat))
    n/=np.linalg.norm(n,axis=2,keepdims=True)
    # Only use luminance for base colour calibration. Retain markings and chroma.
    luma=rgb@np.array([.213,.715,.072])
    if not smooth and not printwork and style not in ('skin','timer','keypad','stripe'):
        field=low(luma,max(1,min(6,int(np.log2(min(w,h)))-2)))
        reduction=.20 if mineral or timber or grit else .11
        gain=np.clip(((np.median(field)+.034)/(field+.034))**reduction,.82,1.19)
        rgb=rgb*(1+(gain-1)*(1-varnish))[:,:,None]
    if style not in ('glow','lamp','reflection','alpha','white','falloff'):
        rgb/=1+np.maximum(0,luma-.53)[:,:,None]*(.43 if not printwork else .16)
    return dict(Base=rgb,Normal=.5+.5*n,ORM=np.dstack((1-.26*cavity,np.clip(rough,.065,.97),metal)),
                Mask=np.dstack((varnish,np.maximum(coat,cavity),metal)))
