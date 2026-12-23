"""Additional hand-drawn wear and finish passes on the existing HD studies.
All deposits, seams and wear fields use HD texel coordinates. No colour-to-height
or colour-to-metal conversion. The old masks remain authoritative for exposed metal.
"""
import numpy as np
from scipy.ndimage import uniform_filter
def clamp(x): return np.clip(x,0,1)
def surface(row,profile,values,base,norm,orm):
    target,spread,relief,contrast,r,g,b,delight=values
    h,w=base.shape[:2]
    y,x=np.mgrid[:h,:w].astype('f')+.5
    k,title=row['Key'],row['Name']
    seed=int(row['Png'][:8],16)
    rng=np.random.default_rng(seed)
    atlas=k.startswith('M')
    alpha=base[:,:,3].astype('f')/255
    edge='nearest' if atlas or alpha.min()<1 else 'wrap'
    def smooth(a,size):return uniform_filter(a,size,mode=edge)
    def field(sx,sy=None):
        a=rng.standard_normal((h,w),dtype='f')
        size=(max(1,int(sy or sx)|1),max(1,int(sx)|1))
        a=smooth(smooth(a,size),size)
        return np.clip((a-a.mean())/max(.0001,a.std()),-2.7,2.7)
    def line(v,centre,s):return np.exp(-.5*((v-centre)/s)**2)
    def band(v,a,b,f):return clamp(np.minimum(v-a,b-v)/f)
    def oval(u,v,a,b):return line(x,u,a)*line(y,v,b)
    def lines(v,centres,width):return sum(line(v,t,width) for t in centres)
    # Use the same signed broad normal field through the lower mips. Keeping
    # subtexel roughness separate avoids a layer of sparkling high frequency grain.
    src=base[:,:,:3].astype('f')/255
    n=norm[:,:,:3].astype('f')/127.5-1
    old=orm[:,:,1].astype('f')/255
    metal=orm[:,:,2].astype('f')/255
    cavity=1-orm[:,:,0].astype('f')/255
    long=max(3,min(23,int(min(w,h)/25)))|1
    cloud=field(long)
    small=field(4)
    wear=clamp(.49+.205*cloud+.094*small)
    broad=field(9)
    fibre=field(16,2) if profile in ('boards','timber','blued','machined') else field(3,19)
    size=max(3,long//3)|1
    tilt=n[:,:,:2]/np.maximum(.35,n[:,:,2:])
    middle=smooth(tilt,(size,size,1))
    # Limit strong old bevels. Broad slopes on subdued finishes need more
    # reinforcement than pre-existing large edge normals.
    slope=tilt*1.07+middle*(relief-.89)
    med=float(np.median(old))
    rough=target+(old-med)*1.06+spread*(.64*cloud+.34*small)+.14*cavity
    patina=.032*cloud+.014*small
    z=.105*broad+.042*small
    if profile in ('formwork','render','foundation','brick','paving','rock','gravel','earth','asphalt','trowel','packed dirt'):
        z+=.29*cloud+.082*field(3)
        patina+=.019*broad
        rough+=.04*broad
    if profile in ('boards','timber','cargo','rolled','blued','machined'):
        z+=.092*fibre
        rough+=.033*fibre
        patina+=.032*fibre
    if profile in ('grass','earth','gravel','rock','packed dirt'):
        # Ground materials tile at landscape scale. Mix broad patches and
        # crushed grains at independent wavelengths. Keep soil non-metallic.
        stones=clamp((small-.74)*1.44)
        z+=.22*stones+.13*field(5)
        rough+=.052*stones-.046*wear
        patina+=.055*stones-.04*(1-wear)
        if profile=='packed dirt':
            pan=clamp(1.7*wear-.55)
            rough-=.112*pan
            patina-=.084*pan
        if profile=='grass':
            z+=.11*field(3,8)
            patina+=.019*field(6,14)
    if profile in ('crust','powder','glaze'):
        drift=field(31,7)
        packed=clamp(.36+.24*drift+.17*cloud)
        z+=.25*drift+.17*field(14,3)
        rough+=.042-.126*packed
        patina+=.039*drift-.053*packed
        if 'Fresh' in title:rough=np.maximum(rough,.775)
        if 'Rock' in title or 'Patch' in title:rough+=.09*(old-med)
    if profile in ('fabric','canvas','paper','leather'):
        z=.075*fibre+.065*cloud+.049*small
        patina*=.54
    if profile in ('machined','blued','rolled','airframe','scorched','cargo','enamel','rubber','polymer','frost'):
        # Existing paint and exposed substrates keep their own distinct response.
        rough=rough*(1-metal)+metal*np.clip(.89*old+.02+.029*fibre,.21,.56)
        if profile=='frost':rough=np.where(old>.86,np.maximum(.84,old+.019*small),rough-.085)
    if profile in ('needle','paper','polymer','rubber'):z*=.46
    # Hero work. Use the reviewed finish as well as the key so another
    # archive with the same numeric name cannot inherit the wrong region.
    if title=='Concrete apron':
        buff=clamp(oval(.28*w,.36*h,.21*w,.35*h)+oval(.78*w,.77*h,.22*w,.27*h)+.16*cloud)
        grit=clamp(.42+.21*small+.17*broad)
        # A long view into the sun is the limiting case. Keep the aggregate
        # broken up without turning the dry footpath into a white strip.
        rough=np.clip(.832+.059*grit-.096*buff+.019*cloud+.31*(old-med),.724,.94)
        z=.65*z+.072*field(7,3)-.12*grit
        slope*=.79
        patina+=.071*buff-.089*grit
        if k=='402_23_1':r,g,b=1.035,1.065,1.06
    elif title=='Concrete panels':
        seams=lines(y,(198,229,399,434,606,641,815,855,1016),3.1)
        streaks=lines(x,(83,200,457),7)*clamp(.48+.19*fibre+.18*cloud)
        lift=lines(y,(203,234,405,439,612,647,821,861),2.8)
        rough=.696+.15*seams+.06*streaks+.057*cloud+.023*fibre
        z+=.19*fibre-1.08*seams-.14*streaks+.25*lift
        patina+=.036*fibre-.12*seams-.085*streaks+.047*lift
        r,g,b=.93,1.01,1.05
    elif title=='Formed concrete':
        z+=.18*field(3,38)
        patina+=.04*fibre-.085*line(x,245,3.8)*band(y,94,h,10)
    elif title=='Grey slab floor':
        track=clamp(.76*oval(153,170,112,148)+.94*oval(397,386,87,162)+.17*cloud+.08*broad)
        rough=.65-.18*track+.031*small
        z=.142*broad+.066*small+.12*cloud
        patina=.68*patina+.045*track+.021*field(6,32)
        r,g,b=1.06,1.06,1.03
    elif title=='Stone paving':
        beds=lines(y,(129,263,399),3.4)
        stone=x*0
        for a,bottom,ends,tones in [(0,129,[81,184,457],[.02,-.05,.08,.02]),(129,263,[13,260,404],[.03,.095,-.07,.03]),
                                  (263,399,[80,222,314],[-.03,.09,.02,-.03]),(399,512,[172,397],[.02,-.05,.02])]:
            inside=(y>=a)&(y<bottom)
            beds+=lines(x,ends,3.6)*inside
            for u,v,t in zip([0]+ends,ends+[w],tones):stone+=inside*(x>=u)*(x<v)*t
        joint=clamp(beds)
        rough=.58-.9*stone+.28*joint+.046*cloud+.027*broad
        z+=.23*broad-1.24*joint
        patina+=stone-.22*joint+.035*broad
        r,g,b=1.14,1.13,1.08
    elif title=='Blast door hatch':
        hinge=band(x,38,89,4)*band(y,401,689,6)
        slots=lines(y,[*range(322,406,12),*range(490,605,12)],2.3)*band(x,234,348,3)
        wiped=clamp(oval(169,498,71,155)+.19*cloud)
        rough=.51+.096*wear-.135*wiped+.18*slots-.16*hinge-.094*metal
        z+=.15*field(3,32)-.53*slots+.39*hinge
        patina+=.11*wiped-.17*slots+.048*hinge
        r,g,b=1.06,1.08,1.09
    elif title=='Blast door panel':
        seam=line(y,74,4)
        rough=.52+.107*wear-.083*line(y,69,2)
        z-=.63*seam
        patina-=.104*seam
    elif title in ('Crate boards','Fence boards','Wagon boards'):
        vertical=title=='Fence boards'
        cuts={'Crate boards':[30,81,153,237,279,335,410,486],'Fence boards':[177,322,497,674,925],'Wagon boards':[1,74,185,258,366,438,510]}[title]
        plank=x if vertical else y
        joints=lines(plank,cuts,3)
        if title=='Crate boards':
            joints*=band(x,32,478,2)
            joints+=lines(x,[32,478],2.7)
        fibre=field(2,27) if vertical else field(27,2)
        z+=.14*fibre-.57*joints
        patina+=.071*fibre-.15*joints
        rough=.62+.07*fibre+.16*joints+.055*cloud
    elif title=='Olive truck grille':
        ribs=lines(y,[38,56,74,92,110,129,146,164,182,200,218],3.2)*band(x,27,222,5)
        rim=line(np.hypot((x-126)/15,(y-117)/21),.88,.18)
        patina+=.094*ribs+.11*rim
        z+=.85*ribs+.28*rim
        rough=.56-.16*ribs-.13*metal+.042*cloud
        r,g,b=1.19,1.21,1.18
    elif title in ('Canvas truck cover','Truck canopy lining'):
        hem=line(y,h-6,2)
        folds=field(6,46)
        patina+=.065*folds-.075*hem
        z+=.48*folds+.35*hem
        rough=.775+.045*folds-.12*hem+.026*cloud
        r,g,b=1.13,1.14,1.10
    elif title=='Tyre and hub':
        radius=np.hypot(x-259,y-258)
        rim=clamp((158-radius)/3)
        bead=lines(radius,[152,162,183,222],2.5)
        rough=.728-.28*rim-.11*metal+.034*small-.068*bead
        z+=.29*bead
        patina+=.13*rim+.053*bead
    elif title=='Rail and ballast':
        heads=clamp(line(y,264,9)+line(y,711,8))
        ties=lines(x,[51,225,409,564,724,902],27)*band(y,213,769,12)
        rough=.83-.165*ties-.48*heads+.041*broad
        z+=.47*heads+.23*ties+.18*small*(1-heads)
        patina-=.093*ties
    elif title=='Runway asphalt':
        lane=band(x,495,528,2)*((y<80)|((y>=132)&(y<244))|((y>=300)&(y<412))|(y>=464))
        shoulders=clamp((abs(x-512)-423+cloud*3)/31)
        rough=.763-.235*lane+.152*shoulders+.046*cloud
        z+=.24*lane+.24*shoulders*small
        patina+=.05*lane-.065*(1-shoulders)
    elif title in ('Wrecked airframe','Burnt airframe','Burnt tail','Scorched skin'):
        # Preserve the window and soot masks in the airframe study.
        soot=clamp((old-.64)*4.5)
        rough=.86*old+.032+.047*cloud+.035*soot
        patina+=.083*(1-soot)+.026*fibre
        z=.10*broad+.07*small
        r,g,b=1.16,1.16,1.14
    elif title=='Corrugated roof':
        z+=.43*np.cos((x-13)*np.pi/16)-.48*line(y,187,3)
        rough=.505+.144*wear+.07*line(y,187,5)
    elif title=='Office facade':
        windows=sum(band(y,a,c,2) for a,c in [(102,155),(267,320),(420,474),(574,626),(724,779),(875,930)])
        mullions=clamp(lines(x,[26+54*j for j in range(19)],1.8))*windows
        rough=(.73+.05*cloud)*(1-windows)+windows*(.285+.032*broad+.13*mullions)
        z=z*(1-windows)+.41*mullions
        patina=patina*(1-windows)+.06*mullions
    elif title=='Two tone cabin lining':
        # A painted interior. Keep the thin wood rails clean. Roller marks
        # run down the sheet, scuffs follow the waist-height colour break.
        paint=clamp((y-306)/2)
        sheet=band(y,16,496,3)
        roller=field(3,43)
        scuff=clamp(.65+.26*field(27,4))*line(y,322,25)
        rough=(.735-.29*paint+.025*roller-.084*scuff+.012*small)*sheet+old*(1-sheet)
        z=sheet*(.041*small+.035*roller+.057*broad+.19*line(y,307,1.3))
        patina=sheet*(.009*cloud+.007*roller-.071*paint-.053*scuff)
    # Keep masked ornaments and optics smooth when a page mixes finishes.
    glossy=clamp((.36-old)*8) if med>.46 else 0
    rough=rough*(1-glossy)+old*glossy
    z*=1-glossy
    # Guard transparent cutouts and the borders of clamp-addressed atlas tiles.
    gate=clamp((alpha-.08)*3)
    if atlas:gate*=clamp(np.minimum.reduce((x,y,w-x,h-y))/12)**2
    dy,dx=np.gradient(z)
    slope+=np.stack((-dx,dy),axis=2)
    slope=np.clip(slope,-1.45,1.45)
    slope=tilt+(slope-tilt)*gate[:,:,None]
    unit=np.dstack((slope,np.ones_like(x)))
    unit/=np.linalg.norm(unit,axis=2,keepdims=True)
    # Remove low frequency baked light without converting luminance into geometry.
    luma=src[:,:,0]*.213+src[:,:,1]*.715+src[:,:,2]*.072
    lit=smooth(luma*alpha,long*3)/np.maximum(.001,smooth(alpha,long*3))
    gain=np.clip(((np.median(lit)+.09)/(lit+.09))**delight,.875,1.15)
    change=patina+contrast*(luma-smooth(luma,long))*2.3
    if profile in ('paper','fabric','needle','polymer'):change*=.63
    if atlas:
        # Gradually return to the exact original edges of each atlas tile.
        change*=gate
    corrected=src*np.array([r,g,b],dtype='f')*(gain*np.clip(1+change,.63,1.35))[:,:,None]
    # Roll off near-white pigments instead of clipping the hue.
    corrected=np.minimum(corrected,src+.55*(1-src))
    mix=gate[:,:,None]
    newbase=base.copy()
    newbase[:,:,:3]=np.rint(255*clamp(src+mix*(corrected-src)))
    neworm=orm.copy()
    neworm[:,:,1]=np.rint(255*(old+gate*(np.clip(rough,.155,.974)-old)))
    normal=norm.copy()
    normal[:,:,:3]=np.rint(127.5*(1+unit))
    if atlas:
        for a,original in ((newbase,base),(normal,norm),(neworm,orm)):
            a[[0,-1]]=original[[0,-1]]
            a[:,[0,-1]]=original[:,[0,-1]]
    return newbase,normal,neworm
