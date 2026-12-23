"""Hand-authored fixture returns. Positions are measured on the decoded HD artwork."""
import numpy as np
from pathlib import Path
import runpy

titles={'208_03_1':'Porcelain enamel reflector','316_03_1':'Ivory recessed trim',
        '455_03_1_argb8888':'Chipped tower light shroud'}
base_finish=runpy.run_path(str(Path(__file__).with_name('world_finishes.py')))['finish']

def finish(row,rgb,alpha):
    k=row['Key']
    layers=base_finish(row,rgb,alpha)
    h,w=alpha.shape
    y,x=np.mgrid[:h,:w].astype(float)
    x,y=(x+.5)/w,(y+.5)/h
    def soften(a,steps):
        for i in range(steps):
            for d in (0,1):
                t=np.arange(a.shape[d])
                a=(2*a+np.take(a,t-2**i,axis=d,mode='clip')+np.take(a,t+2**i,axis=d,mode='clip'))*.25
        return a
    def band(a,b,c,d,r):
        dx,dy=c-a,d-b
        t=np.clip(((x-a)*dx+(y-b)*dy)/(dx*dx+dy*dy),0.,1.)
        return np.clip(.5+min(h,w)*(r-np.hypot(x-a-t*dx,y-b-t*dy)),0.,1.)
    rng=np.random.default_rng(216316)
    grain=rng.normal(size=alpha.shape)
    bare=chip=np.zeros_like(alpha)
    slope=layers['Normal'][:,:,:2]*2-1
    if k=='208_03_1':
        # The baked white disk belongs to the old bulb. Blend back the enamel scatter
        # on the raised centre, keeping the HD pitting and wear around the outer lip.
        radius=np.hypot((x-.488)/.315,(y-.514)/.351)
        patch=np.clip((1.21-radius)*5,0,1)
        ring=np.exp(-((radius-1.42)/.10)**2)
        field=soften(rgb,4)
        wear=np.clip(rgb-field,-.07,.08)*(1-patch[:,:,None])
        rgb=np.array([.428,.419,.406])+wear+.013*grain[:,:,None]-.055*ring[:,:,None]
        rough=.345+.065*ring+.028*grain
        slope*=.17*(1-patch[:,:,None])
        chip=patch
        relief=.006*grain
    elif k=='316_03_1':
        # The return wraps four times around the lamp opening. Flatten the
        # painted gradient and keep a fine rolled lip along each long edge.
        lip=np.exp(-((y-.045)/.021)**2)+np.exp(-((y-.936)/.019)**2)
        rgb=np.array([.527,.516,.477])+.78*(rgb-soften(rgb,3))+.009*grain[:,:,None]
        rough=.36-.082*lip+.014*grain
        chip=lip
        relief=.053*lip+.004*grain
        slope*=.32
    elif k=='455_03_1_argb8888':
        # Bare slivers at the inner ends of paint chips. Leave red oxide dielectric.
        bare=np.maximum.reduce([band(*s) for s in (
            (.373,.327,.423,.318,.005),(.43,.318,.47,.329,.004),
            (.494,.46,.543,.438,.005),(.307,.566,.365,.54,.005),
            (.847,.451,.866,.46,.004),(.511,.517,.534,.514,.004))])
        rust=np.maximum.reduce([band(*s) for s in (
            (.503,.346,.504,.372,.022),(.927,.51,.952,.521,.02),
            (.13,.46,.092,.537,.009),(.27,.573,.326,.551,.008))])
        vents=np.maximum.reduce([band(a,.242,a+.112,.242,.018) for a in (.039,.239,.445,.656,.835)])
        chip=np.maximum(rust,bare)
        field=soften(rgb,5)
        rgb=rgb*np.clip((.245/(.025+field))**.45,.62,1.52)
        rgb=rgb*(1-bare[:,:,None])+bare[:,:,None]*np.array([.51,.49,.462])
        rough=.55+.26*rust-.214*bare+.036*grain+.064*vents
        relief=.011*grain-.14*chip-.18*vents
        slope*=.55
    else:raise KeyError(k)
    cover=np.clip(alpha*5,0,1)
    gy,gx=np.gradient(relief)
    slope=(slope+np.dstack((-gx,gy)))*cover[:,:,None]
    slope[:,[0,-1]]=0
    slope[[0,-1],:]=0
    n=np.dstack((slope,np.ones_like(alpha)))
    n/=np.linalg.norm(n,axis=2,keepdims=True)
    return dict(Base=np.clip(rgb,0,1),Normal=.5+.5*n,
                ORM=np.dstack((np.ones_like(alpha),np.clip(rough,.16,.94),bare*cover)),
                Mask=np.dstack((chip,bare,cover)))
