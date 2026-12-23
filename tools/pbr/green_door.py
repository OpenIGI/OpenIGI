"""Hand-positioned enamel and hardware masks for the 256 x 512 HD 503_01_1 door."""
import json
from pathlib import Path
import numpy as np

PNG='17815224D16E86D7483855D3B3BB98C4B87E5CCBA5746C71807287B9C1CACA89'
PROFILE='olive door'
controls=Path(__file__).with_name('green-door.json')

def matches(row):
    return row['Key']=='503_01_1' and row['Png']==PNG and row['Finish']=='hatch49'

def finish(base,orm,values):
    assert base.shape==(512,256,4) and orm.shape==(512,256,3)
    y,x=np.mgrid[:512,:256].astype('f')+.5
    def ramp(v,a,b):
        t=np.clip((v-a)/(b-a),0,1)
        return t*t*(3-2*t)
    def rect(l,t,r,b,width):
        d=np.minimum.reduce([x-l,y-t,r-x,b-y])
        return ramp(d,-width,width)
    def oval(cx,cy,rx,ry):
        return 1-ramp(np.hypot((x-cx)/rx,(y-cy)/ry),.82,1.10)
    # The upper and lower recesses stop at different rails. Keep the hardware
    # at image right even though the game mirrors this UV island on the outside.
    recess=rect(27,17,230,272,3.8)+rect(29,281,231,507,3.5)
    rails=rect(29,232,235,236,2)+rect(28,438,228,443,2.1)
    spindle=oval(244.5,126,6.6,6.7)
    plates=rect(239,126,251,153,1.1)+rect(239,232,253,274,1.2)
    hinges=rect(3,41,7,87,1.1)+rect(3,435,7,482,1.1)
    fittings=np.clip(spindle+plates+hinges,0,1)
    height=-values['Panel depth']*recess+values['Rail height']*rails
    height+=.35*plates+.82*spindle+.41*hinges
    dy,dx=np.gradient(height)
    # Quiet, almost flat enamel. No colour-derived height or cloudy noise.
    normal=np.dstack((-dx,dy,np.ones_like(x)))
    normal/=np.linalg.norm(normal,axis=2,keepdims=True)
    normal=np.rint(127.5*(1+normal)).astype('uint8')
    hand=oval(241,246,27,42)
    edge=np.clip(np.hypot(dx,dy)*4,0,1)
    paint=values['Enamel roughness']+.016*recess-.037*edge-.026*rails-.042*hand
    rough=paint*(1-fittings)+values['Hardware roughness']*fittings
    packed=orm.copy()
    packed[:,:,1]=np.rint(255*np.clip(rough,.2,.91))
    return base.copy(),normal,packed
