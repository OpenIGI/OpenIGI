"""Optional aged door study. Writes comparison assets only, never the active PBR directory."""
from pathlib import Path
import numpy as np
import hashlib,json
here=Path(__file__).resolve().parent
repo=here.parents[1]
out=repo/'artifacts/pbr-green-door02'
out.mkdir(exist_ok=True)
controls={'Paint roughness':.623,'Panel depth':1.68,'Rail relief':.63,'Orange peel':.018,
          'Handle polish':.148,'Edge wear':.57,'Dust':.60}
def masks(values):
    y,x=np.mgrid[:512,:256].astype('f')+.5
    def fade(v,a,b):
        t=np.clip((v-a)/(b-a),0,1)
        return t*t*(3-2*t)
    def box(l,t,r,b):
        return np.minimum.reduce([x-l,y-t,r-x,b-y])
    def ridge(a,s):
        return np.exp(-.5*(a/s)**2)
    def pad(l,t,r,b,s=1.1):
        return fade(box(l,t,r,b),-s,s)
    def oval(cx,cy,rx,ry):
        return ridge(x-cx,rx)*ridge(y-cy,ry)
    def stroke(u,v,p,q,w):
        t=np.clip(((x-u)*(p-u)+(y-v)*(q-v))/((p-u)**2+(q-v)**2),0,1)
        return ridge(np.hypot(x-u-t*(p-u),y-v-t*(q-v)),w)
    rng=np.random.default_rng(50301)
    def noise(sx,sy):
        # Bilinear interpolation of independent texel-scale fields.
        a=rng.standard_normal((2+512//sy,2+256//sx),dtype='f')
        u,v=(x/sx).astype(int),(y/sy).astype(int)
        fx,fy=x/sx-u,y/sy-v
        return (a[v,u]*(1-fx)+a[v,u+1]*fx)*(1-fy)+(a[v+1,u]*(1-fx)+a[v+1,u+1]*fx)*fy
    speck=noise(1,1)
    grain=noise(2,2)
    roller=noise(3,27)
    # Width and depth vary across the folded profile. The UV is mirrored in game.
    seam=np.maximum(box(26,16,230,272),box(29,281,231,507))
    rails=np.maximum(box(29,232,235,236),box(28,438,228,443))
    crest=ridge(seam+2.55,1.24)
    lip=ridge(rails+.65,.83)
    trough=ridge(seam-2.8,1.46)
    latch=pad(239,232,253,274)
    plate=pad(239,126,251,153)
    barrel=fade(np.hypot(x-244.5,y-126.3),7.2,5.25)
    hinge=pad(3,41,7,87)+pad(3,435,7,482)
    hardware=np.clip(latch+plate+barrel+hinge,0,1)
    touch=np.clip(.98*oval(231,249,21,24)+.34*oval(205,259,32,12)+.45*oval(243,137,14,18),0,1)
    # Abrasion concentrated on the latch side and at the lower rail.
    abrasions=sum(stroke(*line) for line in [
        (229,201,229,212,.73),(232,238,230,246,.69),(233,270,217,271,.64),
        (212,232,203,232,.55),(42,438,55,438,.64),(97,438,100,438,.73),
        (29,370,29,381,.69),(231,467,231,475,.64),(154,281,161,281,.65)])
    scratch=sum(stroke(*line) for line in [
        (216,251,205,254,.43),(223,251,215,253,.41),(217,265,215,265,.42),
        (181,414,164,421,.40),(160,422,156,424,.40),(77,457,66,463,.42),
        (93,456,80,463,.35),(65,154,73,150,.36),(134,482,152,478,.39)])
    chips=np.clip(abrasions*(.74+.36*grain+.43*speck)+.56*scratch+
                  (crest+lip)*fade(grain+.62*speck,.72,1.75),0,1)*values['Edge wear']
    # Deposits collect on narrow horizontal ledges and around the two hinge pins.
    dust=(ridge(y-230,1.62)+ridge(y-437,1.7)+.62*ridge(y-270,1.45))*pad(27,30,232,502,3)
    dust+=.85*fade(y,417,512)**2*(1+.18*roller+.17*grain)+.36*trough
    dust=np.clip(dust,0,1)*values['Dust']
    streaks=sum(stroke(*line) for line in [
        (6,86,6.6,107,.9),(242,152,241,185,1.35),(249,153,249,168,.89),
        (33,276,33,296,1.12),(222,279,222,308,.91),(29,443,30,474,.96)])
    paint=1-hardware
    height=-values['Panel depth']*fade(seam,-3.3,3.8)+.22*crest
    height+=values['Rail relief']*fade(rails,-2.35,1.98)+.46*(latch+plate)+.43*hinge
    boss=np.hypot(x-244.5,y-126.3)
    height+=.82*barrel+.38*oval(244,126,4,4)+.24*ridge(x-5,.96)*hinge
    height+=.23*ridge(boss-5.22,.65)-.24*pad(244,124,245.5,129,.72)
    height+=values['Orange peel']*(1.9*grain+speck+.53*roller)*paint-.17*chips
    dy,dx=np.gradient(height)
    n=np.dstack((-dx,dy,np.ones_like(x)))
    n/=np.linalg.norm(n,axis=2,keepdims=True)
    rough=values['Paint roughness']+.012*roller+.013*grain+.006*speck+.063*trough
    rough+=.135*dust+.033*streaks-.082*crest-.064*lip-values['Handle polish']*touch
    rough=paint*rough+hardware*(.40+.04*barrel+.029*grain)-.06*chips
    # Keep the weathered olive pigment. Expose a lighter primer only on the lip.
    multiplier=1+.016*roller+.011*grain+.071*crest-.054*trough-.075*touch-.065*streaks
    return n,np.clip(rough,.235,.89),multiplier,paint*chips,paint*dust,hardware,barrel

def bake():
    from PIL import Image
    from green_door import PNG
    controls_json=json.loads((out/'controls.json').read_text())
    hd=repo/'artifacts/material-audit/hd/1/503_01_1.png'
    assert hashlib.sha256(hd.read_bytes()).hexdigest().upper()==PNG
    pixels=np.array(Image.open(hd).convert('RGBA'))
    assert pixels.shape==(512,256,4)
    n,rough,gain,chips,dust,fittings,barrel=masks(controls_json)
    rgb=pixels[:,:,:3].astype('f')*gain[:,:,None]
    def blend(rgb,tint,amount):
        return rgb+(np.asarray(tint)-rgb)*amount[:,:,None]
    rgb=blend(rgb,[127,113,89],.36*dust)
    rgb=blend(rgb,[161,149,121],chips)
    rgb=blend(rgb,[158,151,134],fittings*.13)
    # A coated lock face keeps its pale pigment in shadow. Limit abrasion
    # to the rim and leave a slim recessed keyway at the centre.
    rgb=blend(rgb,[158,151,134],.52*barrel)
    y,x=np.mgrid[:512,:256].astype('f')+.5
    keyway=np.clip(1.11-np.abs(x-244.5),0,1)*np.clip(2.85-np.abs(y-126.4),0,1)
    rgb=blend(rgb,[41,38,33],keyway)
    base=pixels.copy()
    base[:,:,:3]=np.rint(np.clip(rgb,0,255))
    orm=np.rint(255*np.dstack((np.ones_like(rough),rough,np.zeros_like(rough)))).astype('uint8')
    normal=np.rint(127.5*(1+n)).astype('uint8')
    assert np.max(abs(np.linalg.norm(normal.astype('f')/127.5-1,axis=2)-1))<.01
    assert np.array_equal(base[:,:,3],pixels[:,:,3])
    for key,a in [('Base',base),('Normal',normal),('ORM',orm)]:
        Image.fromarray(a).save(out/(key+'.png'))
    print('Paint area mean colour delta',abs(pixels[40:200,45:210,:3].astype('f')-base[40:200,45:210,:3]).mean())
if __name__=='__main__':bake()
