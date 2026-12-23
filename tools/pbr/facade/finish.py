"""Preserve registered IGI formwork and use scanned fine detail without its panel layout."""
from pathlib import Path
import hashlib,json
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

here=Path(__file__).resolve().parent
PROFILE='cast security concrete'
PERIMETER='weathered perimeter concrete'
# The separate indoor M14 study shares the wall PNG but uses different UVs.
parts={
    '311_01_1':('311_01_1','0',2,'9461810BC2E82040890EFA4C5B55ECAA993400175E377E4E011F667F7C1EDF15'),
    '400_02_1':('400_20_1','2',2,'204320D74DD10B6A9FF95ECE395E60042DA6E5DEC2756541D64BAA8E94E4CE8A'),
    '409_03_1':('400_20_1','0',4,'9FAA90EB9FDFF9A315FFF09691785BB39D5B113C78052EEB41F171C1F3590992'),
    '409_16_1':('400_20_1','1',4,'022DD70D8574D61977647233EFCF96B488628D2B292C1FAF5D7C32D8AB9C9EF9')}
def profile(row):
    binding=parts.get(row['Key'])
    if binding and (row['Model'],row['Slot'],row['Png'])==(binding[0],binding[1],binding[3]):
        return PERIMETER if row['Key']=='311_01_1' else PROFILE

def byte(a):return np.clip(np.rint(a),0,255).astype('uint8')

def weld(a,axis,span):
    # Join both sides using the same edge average over a short cosine falloff.
    b=np.moveaxis(a,axis,0)
    avg=(b[0]+b[-1])*.5
    for i in range(span):
        weight=.5+.5*np.cos(np.pi*i/span)
        for j in (i,-1-i):b[j]+=weight*(avg-b[j])

def finish(key,hd,prior_orm):
    scale=parts[key][2]
    h,w=np.array(hd.shape[:2])*scale
    perimeter=key=='311_01_1'
    controls=here/('perimeter.json' if perimeter else 'controls.json')
    cfg=json.loads(controls.read_text())[key]
    assert hd[:,:,3].min()==255 and not prior_orm[:,:,2].any()
    wall=key=='400_02_1'
    def scan(name,md5):
        path=here/'concrete_wall_009'/(name+'.jpg')
        assert hashlib.md5(path.read_bytes()).hexdigest()==md5
        a=np.array(Image.open(path),dtype='f')
        # Replace the scan's own slab boundaries with a neighbouring strip
        # of concrete. Use identical coordinates in all three channels.
        def patch(axis,center,radius,shift):
            b=np.moveaxis(a,axis,0)
            dx=np.arange(-radius,radius+1)
            w=np.clip(2-2*np.abs(dx)/radius,0,1)
            w=(w*w*(3-2*w)).reshape((-1,)+(1,)*(a.ndim-1))
            ix=(center+dx)%1024
            b[ix]+=w*(b[(ix+shift)%1024]-b[ix])
        patch(1,0,58,92)
        patch(0,0,52,84)
        for center in (341,683):patch(0,center,26,72)
        if not wall:
            # Avoid repeating rows of tie bolts on narrow extruded trims.
            for cx in (157,507,851):patch(1,cx,48,75)
        return a
    def resize(a):
        if a.ndim==3:return np.stack([resize(ch) for ch in a.transpose(2,0,1)],axis=-1)
        return np.asarray(Image.fromarray(a).resize((w,h),Image.Resampling.BICUBIC),dtype='f').copy()
    pigment=scan('Diffuse','183930f83ca9b70797b1226833d64bf3')
    slope=(scan('nor_gl','68c543079c71fd14e9f0b38b126eb116')[:,:,:2]-127.5)/127.5
    rough=scan('Rough','4b5da97ce2a223738a67457ff9b75081')/255
    # In tangent space only the fine slope comes from the survey. Broad panel
    # relief is drawn explicitly at the HD joints. No height from pigment.
    slope-=gaussian_filter(slope,(9,9,0),mode='wrap')
    slope=resize(.19*np.tanh(slope/.19))*cfg['Pore relief']
    if wall or perimeter:
        x=(np.arange(w,dtype='f')+.5)/scale
        y=(np.arange(h,dtype='f')+.5)/scale
        def groove(u,loc,width):
            q=(u-loc)/width
            return q*np.exp(-.5*q*q)
    if perimeter:
        # A single page wraps both faces and the coping. Keep the top 56
        # source rows for the cap. The face repeats three times per 10 m.
        def segment(u,start,end):
            return np.clip(np.minimum(u-start,end-u)/7,0,1)
        # Short form impressions are much shallower than the expansion joints.
        for u,lo,hi,depth in ((259,0,68,.086),(34,393,507,.022),(477,392,509,.012),
                              (406,402,511,.016),(261,495,745,.061),(258,808,1024,.052)):
            slope[:,:,0]-=depth*groove(x,u,1.22)*segment(y,lo,hi)[:,None]
        for v,depth in ((9,.06),(64,.10),(68,.19),(127,.035),(281,.035),
                        (396,.036),(507,.047),(564,.04),(791,.03),(918,.035)):
            slope[:,:,1]+=depth*groove(y,v,1.38)[:,None]
        # Follow the broken cold joint below the moss, including its step
        # at the middle panel. Avoid a uniform stripe across the whole wall.
        line=np.interp(x,[0,43,98,128,172,198,215,257,298,323,379,446,512],
                        [634,631,642,635,633,636,644,646,639,638,640,633,634])
        slope[:,:,1]+=.092*groove(y[:,None],line,1.6)*segment(x,0,395)
    elif wall:
        slope[:,:,0]-=.255*groove(x,245.5,1.52)[None,:]*(y[:,None]>92)
        for center in (56,91,198,401,435,605,641,819,854):
            main=center in (56,91)
            slope[:,:,1]+=(.225 if main else .049)*groove(y,center,1.55 if main else .94)[:,None]
    else:
        slope[:,:,1]*=.77
    fine=pigment-gaussian_filter(pigment,(12,12,0),mode='wrap')
    detail=resize(36*np.tanh(fine/36))
    src=resize(hd[:,:,:3].astype('f'))
    average=src.mean((0,1))
    # Keep the weathering and the cool grey cast. Desaturate just the tan scan.
    color=average+(src-average)*cfg['HD contrast']+cfg['Scan detail']*detail
    color+=np.array([1,3,5] if perimeter else [2,4,4] if wall else [3,8,11],dtype='f')
    rough=cfg['Roughness']+.72*(resize(rough)-rough.mean())
    if perimeter:
        # Exposed cap is smoother than the weathered strip in its lee.
        rough+=.047*segment(y,86,184)[:,None]-.055*segment(y,0,65)[:,None]
    for a in (slope,color,rough):
        weld(a,1,14)
        if not (wall or perimeter):weld(a,0,14)
    n=np.dstack((slope,np.ones((h,w),dtype='f')))
    n/=np.linalg.norm(n,axis=2,keepdims=True)
    normal=byte((1+n)*127.5)
    orm=prior_orm.repeat(scale,0).repeat(scale,1)
    orm[:,:,1]=byte(255*np.clip(rough,.64,.94))
    return np.dstack((byte(color),np.full((h,w),255,dtype='uint8'))),normal,orm
