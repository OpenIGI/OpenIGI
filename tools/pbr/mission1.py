"""Mission 1 material recipes in HD pixel coordinates, exported by studio.py in Blender."""
from pathlib import Path
import runpy
import numpy as np

here=Path(__file__).parent
legacy=runpy.run_path(str(here/'finishes.py'))['finish']

def finish(key,rgb,png):
    h,w=rgb.shape[:2]
    y,x=np.mgrid[:h,:w].astype(float)
    rng=np.random.default_rng(int(png[:8],16))
    def grain(sx,sy):
        fx=np.fft.fftfreq(w)[None,:]*sx
        fy=np.fft.fftfreq(h)[:,None]*sy
        v=np.fft.ifft2(np.fft.fft2(rng.normal(size=(h,w)))*np.exp(-13*(fx*fx+fy*fy))).real
        return np.clip(v/max(v.std(),1e-8),-2.8,2.8)
    def line(v,c,r):return np.exp(-((v-c)/r)**2)
    def oval(cx,cy,rx,ry):return line(x,cx,rx)*line(y,cy,ry)
    def sat(t):return np.clip(t,0,1)
    def mix(a,b,t):return a+(b-a)*t[...,None]
    def rectangle(x0,x1,y0,y1,edge=1):
        return sat(.5+np.minimum.reduce([x-x0,x1-x,y-y0,y1-y])/edge)
    def border(a,size):
        return np.minimum(a+.5,size-.5-a)
    z=np.zeros_like(x)
    mask=z.copy()
    metal=z.copy()
    ao=np.ones_like(z)
    fine=grain(.68,.68)
    xy=np.zeros((h,w,2))
    texture=np.zeros_like(z)
    if key in ('409_11_1','409_19_1','409_18_1','508_01_1','402_23_1','400_02_1','409_03_1',
               '409_16_1','404_08_1','M1.14','M1.15'):
        with np.load(here.parents[1]/'artifacts/pbr-audit/relief'/(key+'.npz')) as guide:
            if str(guide['png'])!=png:raise ValueError('Stale PBRify guide for '+key)
            predicted=guide['normal'].astype(float)
            texture=guide['rough']-np.median(guide['rough'])
            texture=np.clip(texture,-.105,.105)

    if key=='409_11_1':
        # The parquet alternates its cut by 90 degrees. Board ends are staggered in
        # each quadrant. The long joints have a rolled shoulder and a narrow recess.
        vertical=(x<128)==(y<128)
        u=np.where(vertical,x,y)
        v=np.where(vertical,y,x)
        quarter=(x>=128)*1+(y>=128)*2
        seams=np.zeros_like(x)
        pieces=np.zeros_like(x)
        amber=np.zeros_like(x)
        board=np.zeros_like(x)
        for q,(cuts,tone) in enumerate((
            ([0,18,33,55,72,93,109,128],[.92,1.05,1.13,.91,1.02,.87,1.07]),
            ([0,17,35,54,70,89,108,128],[1.04,.91,1.11,.99,.88,1.08,.96]),
            ([0,17,34,52,73,93,112,128],[.88,1.07,.98,1.12,.89,1.08,.94]),
            ([0,15,32,49,67,86,105,128],[1.05,.87,1.13,.95,.90,1.07,1.01]))):
            for j,(a,b) in enumerate(zip(cuts,cuts[1:])):
                part=(quarter==q)&(u%128>=a)&(u%128<b)
                d=np.minimum(u%128+.5-a,b-.5-u%128)
                seams[part]=line(d,0,.79)[part]
                board[part]=line(d,0,1.52)[part]
                pieces[part]=tone[j]
                amber[part]=((q*7+j*3)%9-4)*.009
        ends=line(border(v%128,128),0,1.05)
        bevel=np.maximum(seams,ends)
        fibre=np.where(vertical,grain(.72,14),grain(14,.72))
        buff=np.where(vertical,grain(2.4,26),grain(26,2.4))
        cut=oval(184,71,31,1.7)+oval(70,87,1.2,22)+oval(88,240,31,1.3)
        mask=sat(.19+.15*buff+.08*fibre+.39*board+.68*cut)
        z=-.30*bevel-.12*board-.19*cut+.028*fibre+.011*fine+.041*buff
        xy=predicted*.36
        rough=.379+.136*mask+.104*bevel+.021*buff+.46*texture
        ao-=.19*bevel+.13*cut
        # Reduce the repeated amber bake while retaining the warm colour of oak.
        rgb=rgb*np.array([.60,.55,.53])*(pieces*(1-.38*bevel-.14*board+.051*fibre+.06*buff))[...,None]
        rgb[:,:,0]*=1+amber
        rgb[:,:,2]*=1-amber
    elif key=='409_19_1':
        # Chalky plaster above the paint line, smoother washable paint below it.
        lower=sat((y-307.5)*1.3)
        wood=sat(np.maximum(16-y,y-495))
        bead=line(y,5,1.35)+line(y,507,1.75)
        mask=lower*(1-wood)+.5*wood
        roller=grain(2,8)
        wear=oval(177,134,30,12)+oval(37,278,23,10)
        z=(.093*fine+.043*roller+.041*grain(1.7,1.7))*(1-.53*lower)
        z+=1.46*wood+.35*bead+.097*lower+.056*grain(15,.83)*wood
        xy=predicted*.50
        rough=.804-.306*lower+.033*roller+.023*fine+.032*wear+.65*texture
        rough=rough*(1-wood)+wood*(.442+.052*grain(12,1.1))
        ao-=.14*(line(y,16,2)+line(y,496,2))
        rgb=mix(rgb*np.array([1.13,1.10,1.04]),rgb*np.array([.63,.88,.92]),lower)
        rgb*= (1+.028*roller+.021*fine-.055*wear)[...,None]
        rgb=mix(rgb,rgb*np.array([1.05,.86,.61]),wood)
    elif key=='409_18_1':
        edge=np.minimum(border(x,w),border(y,h))
        seam=line(edge,0,1.65)
        mask=sat(line(edge,0,3.8)+oval(145,204,3,2)+oval(91,80,2,4))
        holes=sat((grain(.67,.67)-1.51)*1.87)
        z=-.62*mask-.52*seam-.25*holes+.053*fine
        rgb*= (.89-.17*mask-.14*holes+.029*fine)[...,None]
        rough=.842+.068*mask+.03*fine+.42*texture
        xy=predicted*.54
        ao-=.23*seam+.115*holes
    elif key=='207_01_1':
        lip=line(x,51,1.3)+line(x,126,1.15)+line(x,3,1)
        mask=sat((.87+.34*grain(1,8))*lip+.58*oval(61,178,4,2))
        metal=sat(1.4*mask-.22)
        z=.032*fine-.54*line(x,53,1.6)+.19*lip
        rough=.436+.032*grain(2,4)-.16*mask
        rgb=mix(rgb*np.array([1.18,1.24,1.29]),np.array([.44,.45,.46]),metal)
    elif key=='316_04_1':
        tube=line(y,18,6.1)+line(y,50,5.6)
        mask=sat((tube-.24)*2.1)
        z=1.42*tube+.018*fine*(1-mask)
        rough=.49-.305*tube+.014*fine
        rgb=mix(rgb*np.array([.54,.56,.58]),np.array([.86,.85,.77]),mask)
    elif key=='216_02_1':
        # Folded graphite enamel shade and weighted foot share this rectangular UV.
        # Restrict abrasion to the narrow turned lip and two small edge chips.
        edge=np.minimum(border(x,w),border(y,h))
        fold=line(edge,3.8,1.3)
        mask=sat(.77*oval(41,2,6,1.3)+oval(252,87,1.15,3.4)
                 +line(edge,1.8,1.1)*sat(.55*grain(2,2)-.22))
        metal=sat(1.45*mask-.21)
        z=.19*fold-.08*mask+.021*fine
        rough=.356+.024*fine+.023*grain(12,2)-.095*mask+.042*fold
        rgb=mix(rgb*np.array([1.13,1.2,1.28]),np.array([.37,.39,.41]),metal)
    elif key=='216_03_1':
        # Opal tubes, recessed reflector and black enamel end caps.
        ends=rectangle(8,248,5,57,3)
        tube=line(y,21,6.6)+line(y,44.5,6.7)
        mask=ends*sat((tube-.32)*3.1)
        z=1.38*tube*ends-.37*ends+.017*fine*(1-mask)
        rough=.465-.239*mask+.019*fine*(1-mask)
        ao-=.19*ends*line(y,32.8,2.4)
        rgb=mix(rgb*np.array([.51,.53,.58]),np.array([.85,.85,.77]),mask)
    elif key=='205_01_1':
        # Low-sheen grey desk laminate. Shallow orange peel and fine rubbed streaks.
        scuff=line(y-.123*x,34,.74)*line(x,173,68)+line(y+.055*x,89,.63)*line(x,380,43)
        mask=sat(oval(287,68,124,39)+.16*grain(14,3)+.58*scuff)
        rough=.414-.131*mask+.029*fine+.022*grain(10,2)
        rgb*=np.array([.74,.81,.87])*(1+.024*fine+.028*grain(10,2)+.087*scuff)[...,None]
        z=.027*fine+.016*grain(5,1.1)-.059*scuff
    elif key=='205_02_1':
        mask=sat(line(y,3,1.3)+line(y,61,1.1))
        metal=sat(mask*(.9+.3*grain(11,1))-.19)
        z=.38*mask+.021*fine
        rough=.48-.167*mask+.037*grain(1.5,6)
        rgb=mix(rgb*np.array([.85,.99,1.06]),np.array([.39,.40,.42]),metal)
    elif key=='205_03_1':
        inset=rectangle(7,248,8,121,3)
        pull=rectangle(65,192,32,45,1.6)
        # Reconstruct the finish behind the handle, removing the painted drop shadow.
        repair=rectangle(60,198,26,58,8)
        rgb=mix(rgb,np.roll(rgb,-40,axis=0),repair)
        rim=line(np.minimum(border(x,w),border(y,h)),4.5,1.6)
        z=.86*inset-.53*rim+.032*fine+1.25*pull+.31*line(y,34,2)*pull
        ao-=.20*rim+.21*line(y,42,3)*line(x,128,63)
        edge=sat(line(y,33.5,2.1)+.83*line(x,66,2)+.83*line(x,191,2))
        metal=pull*edge
        mask=pull
        rough=.491-.269*pull+.059*rim+.023*fine
        rgb=mix(rgb*np.array([.69,.75,.80]),np.array([.021,.025,.031]),pull)
        rgb=mix(rgb,np.array([.51,.535,.55]),metal)
    elif key=='508_01_1':
        panels=rectangle(72,443,45,401,4)+rectangle(72,443,500,852,4)
        rails=rectangle(61,450,28,415,4)+rectangle(61,450,482,868,4)
        plate=sat((y-871)/3)
        slots=rectangle(85,442,892,963,2)
        lever=rectangle(404,477,438,451,2)+oval(476,433,17,17)+oval(477,500,17,18)
        mask=sat(lever*1.65+plate*(1-slots))
        metal=mask
        grainline=grain(.9,18)
        z=.06*grainline+.55*rails-1.42*panels+.85*plate-1.52*slots+1.8*lever
        xy=.59*predicted
        rough=.411+.067*panels+.041*grainline+.51*texture-.131*metal
        rgb=mix(rgb*np.array([1.08,.91,.76]),np.array([.43,.44,.47]),mask*.75)
    else:
        return exterior(key,rgb,predicted if texture.any() else None,texture,grain,x,y)
    normal=np.stack([.5*(np.roll(z,1,1)-np.roll(z,-1,1))+xy[:,:,0],
                     .5*(np.roll(z,-1,0)-np.roll(z,1,0))+xy[:,:,1],np.ones_like(x)],axis=-1)
    normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    return dict(Base=rgb,Normal=.5+.5*normal,ORM=np.stack([sat(ao),np.clip(rough,.16,.985),sat(metal)],-1),
                Mask=np.repeat(sat(mask)[:,:,None],3,axis=2))


def exterior(key,rgb,predicted,texture,grain,x,y):
    maps=legacy(key,rgb.copy())
    mask=maps['Mask'][...,0]
    dry=maps['Base']
    ao,rough,metal=maps['ORM'].transpose(2,0,1)
    n=2*maps['Normal']-1
    slope=n[:,:,:2]/np.maximum(.3,n[:,:,2:])
    relief=x*0
    def line(v,c,r):return np.exp(-((v-c)/r)**2)
    def spot(cx,cy,dx,dy):return line(x,cx,dx)*line(y,cy,dy)
    def sat(t):return np.clip(t,0,1)
    fleck=grain(1.6,1.6)
    if key=='402_23_1':
        # Two abraded patches. Fine gravel projects through the cement skin in the breaks.
        erosion=sat(mask*.82+grain(6,5)*.24+fleck*.12)
        pit=sat((grain(1.3,1.2)-1.12)*1.6)*erosion
        relief=.092*grain(3.2,3.8)-.57*pit-.21*erosion
        slope=slope*1.37+predicted*(1.06+.55*erosion[:,:,None])
        dry*=np.array([.77,.88,.98])*(1-.18*erosion-.16*pit+.06*fleck+.038*grain(19,18))[...,None]
        rough=np.maximum(.847,.886+.075*erosion+.022*grain(5,4)+.48*texture)
        mask=erosion
        ao-=.17*pit
    elif key=='400_02_1':
        joint=line(x,245,1.5)*(y>94)
        grainline=grain(2.4,29)
        casting=sat(.24+.27*grainline+.12*grain(5,46)+.34*mask)
        relief=.17*grainline+.098*grain(1.2,18)-.63*joint
        slope=1.48*slope+.94*predicted
        dry*=np.array([1.13,1.10,1.045])*(1.09-.15*casting+.042*grainline)[...,None]
        rough=.664+.169*casting+.56*texture+.08*joint
        mask=casting
    elif key=='409_03_1':
        chip=sat(mask+.25*fleck)
        dry*=np.array([1.08,1.125,1.15])*(1+.064*fleck-.16*chip)[...,None]
        relief=.142*grain(3,3)-.61*chip
        slope=1.45*slope+predicted*1.36
        rough=.714+.092*chip+.67*texture+.036*fleck
    elif key=='409_16_1':
        relief=.083*grain(5,1.4)+.065*grain(1.9,1.8)
        slope=1.58*slope+.98*predicted
        dry*=np.array([1.26,1.265,1.24])*(1+.074*grain(6,2)-.08*mask)[...,None]
        rough=.702+.062*fleck+.69*texture
    elif key=='404_08_1':
        fibre=grain(.94,21)
        patch=sat(mask+.21*grain(3,18)+.21*fibre)
        dry*=np.array([1.22,1.01,.81])*(1+.09*fibre-.15*patch)[...,None]
        relief=.093*fibre-.32*patch+.077*grain(3,42)
        slope=1.35*slope+.45*predicted
        rough=.568+.161*patch+.054*fibre+.57*texture
        mask=patch
    elif key=='401_22_1':
        # Warm oxide stays dielectric, with a bright shoulder on the hex and narrow lip.
        oxide=sat(.73*spot(40,310,25,48)+.62*spot(82,254,26,34)+.18*grain(3,9))
        metal=sat(metal*(1-.68*oxide))
        dry=dry*(1-metal[:,:,None])*np.array([1.1,1.37,1.54])+metal[:,:,None]*np.array([.44,.45,.46])
        dry=dry*(1-.57*oxide[:,:,None])+oxide[:,:,None]*np.array([.114,.033,.011])
        rough=.479+.254*oxide+.046*fleck-.173*metal
        slope*=1.33
    elif key=='302_01_1_argb8888':
        # Wire radius follows the 16-pixel opaque core. Cross strands sit at different depths.
        u,v=x-131.5,y-131.5
        wire=lambda q:np.sqrt(sat(1-(q/9.3)**2))
        relief=6.9*(wire(v)+wire(u)*(1-line(v,0,10)))
        slope*=.23
        zinc=sat(.83+.151*grain(8,5)-.21*mask)
        metal=zinc
        rough=.376+.123*(1-zinc)+.039*fleck
        dry=np.array([.41,.44,.47])*(.86+.113*grain(6,5)-.19*spot(131,132,9,13))[...,None]
    elif key=='302_03_1_argb8888':
        relief=0*x
        for i,c in enumerate([45,126,205]):
            twist=y-c-2.25*np.sin(x*.117+i)
            relief+=3.4*np.sqrt(sat(1-(twist/5.6)**2))
        oxide=sat(.69*mask+.11*grain(6,3))
        dry=np.array([.34,.345,.33])*(1-.74*oxide+.12*fleck)[...,None]+oxide[:,:,None]*np.array([.089,.021,.008])
        rough=.388+.29*oxide+.046*fleck
        metal=sat(.94-oxide)
    elif key in ('M1.14','M1.15'):
        # Hand trace the moss cover separately from the exposed shale. Colour contributes
        # no height. The normal guide picks out the real stone boundaries at two scales.
        if key=='M1.14':
            mask=sat(mask+.24*grain(4,3)-.12*fleck)
        coarse=grain(4.6,3.1)
        relief=.31*coarse+.16*fleck+.27*mask*grain(1.7,1.3)
        slope=slope*1.03+predicted*(1.46-.61*mask[:,:,None])
        dry*=np.array([.90,.96,1.015])*(1+.049*coarse+.046*fleck)[...,None]
        dry*=1+mask[:,:,None]*np.array([-.018,.24,-.26])
        rough=.679+.155*mask+.059*coarse+.76*texture
    else:
        raise KeyError(key)
    slope[:,:,0]+=.5*(np.roll(relief,1,1)-np.roll(relief,-1,1))
    slope[:,:,1]+=.5*(np.roll(relief,-1,0)-np.roll(relief,1,0))
    n=np.dstack([slope,np.ones_like(x)])
    n/=np.linalg.norm(n,axis=-1,keepdims=True)
    return dict(Base=np.maximum(dry,0),Normal=.5+.5*n,ORM=np.stack([sat(ao),np.clip(rough,.21,.985),sat(metal)],-1),
                Mask=np.repeat(sat(mask)[:,:,None],3,axis=2))
