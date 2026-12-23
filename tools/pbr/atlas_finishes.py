"""Cold-weather ground studies. Stroke coordinates are in top-left HD texels."""
from pathlib import Path
import numpy as np

studies = {1:['M1.0','M1.1','M1.2'], 7:['M7.2','M7.3','M7.4','M7.5','M7.6','M7.7'],
           8:['M7.10','M7.11','M8.10']}

def finish(key,rgb,png):
    with np.load(Path(__file__).parents[2]/'artifacts/pbr-audit/relief'/(key+'.npz')) as guide:
        if str(guide['png'])!=png:raise ValueError(key)
        normal=guide['normal'].astype(float)
        dry=guide['rough'].astype(float)
    h,w=rgb.shape[:2]
    assert (h,w)==(512,512)
    y,x=np.mgrid[:h,:w].astype(float)
    rng=np.random.default_rng(int(png[:8],16))
    def field(rx,ry):
        radius=(np.fft.fftfreq(w)[None,:]*rx)**2+(np.fft.fftfreq(h)[:,None]*ry)**2
        f=np.fft.ifft2(np.fft.fft2(rng.normal(size=x.shape))*np.exp(-15*radius)).real
        return f/f.std()
    def clip(a):return np.clip(a,0,1)
    def band(cx,cy,s,t):return np.exp(-((x-cx)/s)**2-((y-cy)/t)**2)
    def stroke(points,r):
        m=x*0
        for (u,v),(s,t) in zip(points,points[1:]):
            dx,dy=s-u,t-v
            k=clip(((x-u)*dx+(y-v)*dy)/(dx*dx+dy*dy))
            m=np.maximum(m,np.exp(-((x-u-dx*k)**2+(y-v-dy*k)**2)/r**2))
        return m
    fine=field(.75,.75)
    grit=field(2.2,1.9)
    wind=field(12,1.7)
    # PBRify's normal and roughness estimates only contribute local variation.
    # Relief follows the surveyed ledges and hand-drawn fractures below.
    variation=np.clip(dry-np.median(dry),-.12,.12)
    ao=np.ones_like(x)
    if key in studies[1]:
        if key=='M1.0':
            lip=stroke([(0,62),(42,71),(96,51),(160,19),(217,8)],4)
            lip+=stroke([(0,281),(64,299),(152,303),(235,281),(326,283),(477,238)],3)
            drift=band(274,343,213,50)+band(356,91,92,28)
            strength=.54
        elif key=='M1.1':
            lip=stroke([(55,305),(127,283),(155,247),(221,224),(260,158)],4.2)
            lip+=stroke([(355,217),(399,166),(406,128),(472,87)],2.3)
            drift=band(98,66,114,71)+.42*band(334,267,95,107)
            strength=.68
        else:
            lip=stroke([(69,312),(146,224),(186,233),(265,178)],3.7)
            lip+=stroke([(206,397),(289,393),(355,421),(457,414)],3.1)
            drift=band(76,458,113,48)+.48*band(131,155,83,60)
            strength=.81
        # Isolate cold neutral remnants from ochre scree by chromaticity and a painted drift mask.
        neutral=clip(1.05-5.3*np.abs(rgb[:,:,0]-rgb[:,:,2]))
        mask=clip((np.min(rgb,axis=2)-.27)*3.2)*neutral
        z=-.85*lip+.13*grit+.037*fine+.27*drift+.04*wind
        rough=.757+.092*mask+.044*grit+.028*fine+.42*variation
        rgb=rgb*(1-.28*mask[:,:,None])+.025*(1-mask[:,:,None])
        ao-=.18*lip
    elif key in ('M7.2','M7.3','M7.4','M7.5'):
        # Frozen blue seams in a chalky cornice. Each page has a different fracture fan.
        lines,ice,strength={
          'M7.2':([(73,0),(90,72),(105,123),(112,197),(97,292),(55,428)],
                  band(108,192,60,130)+band(360,374,65,21),.61),
          'M7.3':([(233,0),(241,105),(260,165),(234,219),(298,303),(326,458)],
                  band(164,245,80,40)+band(359,453,36,82),.43),
          'M7.4':([(218,5),(174,79),(174,140),(140,209),(189,271),(193,356)],
                  band(220,28,101,32)+band(212,262,167,42),.72),
          'M7.5':([(339,0),(334,82),(361,149),(321,217),(327,320),(296,428)],
                  band(336,44,43,117)+band(380,421,117,43),.52)
        }[key]
        fissure=stroke(lines,2.1)
        mask=clip(.61*ice+.36*fissure+.12*grit+2.7*(rgb[:,:,2]-rgb[:,:,0])-.13)
        rough=.889-.39*mask+.018*fine+.37*variation
        z=.019*fine+.057*field(1.6,7)-.81*fissure-.15*ice
        rgb=rgb*np.array([.674,.705,.743])*(1+.012*wind[:,:,None])+.037
        ao-=.18*fissure
    elif key in ('M7.6','M7.7'):
        if key=='M7.6':
            rock=band(179,174,132,110)+band(256,308,54,104)+band(357,182,105,66)
            scar=stroke([(38,303),(121,239),(211,233),(258,200),(306,191)],3.6)
            strength=.75
        else:
            rock=band(171,209,111,85)+band(339,379,83,87)
            scar=stroke([(74,221),(117,196),(179,193),(226,147),(335,123)],2.3)
            strength=.55
        mask=clip(rock*.7+grit*.13+.28*scar)
        z=.076*wind+.083*grit*mask-.81*scar+.029*fine
        rough=.866-.159*mask+.021*fine+.54*variation
        ao-=.19*scar
        rgb=rgb*np.array([.87,.887,.92])+.022+.042*mask[:,:,None]
    elif key in ('M7.10','M7.11'):
        if key=='M7.10':
            fault=stroke([(334,0),(341,105),(317,153),(339,243),(312,307),(301,396)],4.1)
            fault+=stroke([(253,288),(316,292),(393,321),(510,325)],2.1)
            glaze=band(111,129,117,153)+band(439,411,61,73)
            strength=.83
        else:
            fault=stroke([(331,30),(339,105),(314,157),(322,208),(280,265),(285,341)],3.9)
            fault+=stroke([(0,184),(84,214),(134,226),(155,316)],2.3)
            glaze=band(346,220,89,108)+band(135,451,114,93)
            strength=.91
        mask=clip(glaze*.83+.15*field(3,8)-.22*fault)
        z=-1.05*fault+.098*field(1.9,5)+.043*fine
        rough=.698-.248*mask+.06*fault+.036*grit+.63*variation
        rgb=rgb*(.84-.18*glaze[:,:,None])+.054
        ao-=.22*fault
    elif key=='M8.10':
        scrape=stroke([(265,202),(305,232),(352,255),(369,294)],1.9)
        scrape+=stroke([(179,421),(244,383),(272,345),(311,323)],2.1)
        crust=band(208,190,126,60)+band(328,431,67,81)+band(488,254,64,76)
        mask=clip(.76*crust+.17*grit+.35*scrape+.06*wind)
        rough=.39+.368*mask+.021*fine+.49*variation
        z=.031*grit+.11*wind*mask-.29*scrape+.057*field(4,4)
        strength=.68
        rgb=rgb*np.array([.73,.79,.84])+.022
    else:
        raise KeyError(key)
    dy,dx=np.gradient(z)
    n=np.stack((-dx,dy),axis=2)+normal*strength
    n=np.concatenate((n,np.ones_like(z[:,:,None])),axis=2)
    n/=np.linalg.norm(n,axis=2,keepdims=True)
    return dict(Base=clip(rgb),Normal=.5+.5*n,
                ORM=np.stack((clip(ao),np.clip(rough,.22,.975),np.zeros_like(x)),axis=2),
                Mask=np.repeat(mask[:,:,None],3,axis=2))
