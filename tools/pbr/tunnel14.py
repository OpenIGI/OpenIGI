"""Mission 14 utility tunnels. Run after the hall, with the elevator scan cache."""
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

from hall14 import ROOT, SMOOTH, PAINT, SCANS, measured, export_maps, author

WORK = ROOT/'artifacts/tunnel14'
ZINC = 'elevator-lights/scans/galvanized_sheet_metal'
INPUTS = {
    SMOOTH: SCANS[SMOOTH],
    PAINT: SCANS[PAINT],
    ZINC: ('d698a86195f2e38a596c41de84ff503d', '988173749e0178e7a18429c0e24f4c12', '37b0d00bd695a07d2c69b0bda1756f59'),
}
FINISHES = {
    '402_01_1': (SMOOTH, 'sealed precast lining'),
    '201_06_1': (PAINT, 'safety enamel'),
    '201_10_1': (PAINT, 'steel portal'),
    '401_20_1': (ZINC, 'galvanized pipe'),
    '200_05_1': (PAINT, 'pipe saddle'),
    '401_22_1': (ZINC, 'drain surround'),
    '401_20_1_argb8888': (ZINC, 'open steel grating'),
}


def bake(key,source,scan):
    with Image.open(source) as im:
        w,h = im.size
        size = w*2,h*2
        hd = np.array(im.convert('RGBA').resize(size,Image.Resampling.BICUBIC),dtype='f')
    rgb = hd[:,:,:3]
    y,x = (np.indices(rgb.shape[:2],dtype='f')+.5)/2
    fine,mid,var,n = measured(scan,size)
    metal = np.zeros_like(x)

    def wrap(a,period):
        return abs((a+.5*period)%period-.5*period)

    def bead(d,width):
        return np.exp(-(d/width)**2)

    def colour(tint,grain):
        return np.asarray(tint,dtype='f')+grain[:,:,None]

    if key=='402_01_1':
        # 430_02 wraps six 2.77 m bays along the run. The same V span covers
        # the wall, floor and overhead facets, so no orientation-specific stains.
        u,v = wrap(x,w),wrap(y,h)*.24
        gap = bead(np.minimum(u,v),1.12)
        socket = np.hypot(u-36,v-29)
        tie = bead(socket,2.85)
        ring = bead(socket-3.6,.79)
        face = np.clip(rgb-rgb.mean((0,1),dtype='d'),-20,20)
        rgb[:] = colour([153,163,178],11*fine+5*mid-56*gap-43*tie-18*ring)+.10*face
        rough = .528+.054*var+.14*gap+.08*tie
        relief = -.35*gap-.37*tie-.08*ring
        n *= .46
    elif key=='201_06_1':
        # The mesh shears this sheet into diagonal stripes. Keep its exact
        # half-width split and original phase around bends.
        yellow = rgb[:,:,0]>rgb[:,:,2]+46
        paint = np.where(yellow[:,:,None],[233,181,38],[37,44,48])
        rgb[:] = paint+(6*fine+4*mid)[:,:,None]
        rough = .50+.04*var
        relief = .02*gaussian_filter(yellow.astype('f'),1,mode='wrap')
        n *= .22
    elif key=='201_10_1':
        # Inner edge is V=0 on the portal face. Keep the two pressed lips
        # away from the seam where some mitres extend slightly past V=1.
        lip = (y>18)&(y<37)
        inlay = (y>45)&(y<52)
        outer = (y>217)&(y<232)
        seam = np.minimum.reduce([abs(y-t) for t in (17,38,215,233)])
        recess = bead(seam,1.9)
        bolt = np.hypot(wrap(x-128,w),y-149)
        head = bolt<6.4
        washer = bead(bolt-8.3,1.35)
        grain = 7*fine+4*mid
        rgb[:] = colour([67,88,103],grain-32*recess-23*washer)
        rgb[lip|outer|head] = colour([157,170,174],grain)[lip|outer|head]
        rgb[inlay] = colour([220,146,40],grain)[inlay]
        rough = np.where(lip|outer|head,.36,.48)+.043*var+.12*recess
        metal[lip|outer|head] = .66
        relief = .64*gaussian_filter((lip|outer).astype('f'),2)-.22*recess+.32*bead(bolt,6)-.16*washer
        n *= .28
    elif key=='401_20_1':
        # U closes around each octagonal pipe. V repeats roughly every 66 cm.
        # A shallow rolled joint reads as a sleeve instead of a rusty patch.
        d = wrap(y,h)
        cuff = d<13
        seal = (d>9)&(d<13)
        line = bead(d-13,1.4)
        grain = 10*fine+6*mid
        rgb[:] = colour([157,171,178],grain-40*line)
        rgb[cuff] = colour([74,103,114],grain)[cuff]
        rgb[seal] = colour([111,141,148],grain)[seal]
        rough = np.where(cuff,.47,.39)+.062*var
        metal[~cuff] = .64
        relief = .36*np.tanh((13-d)/1.9)-.12*line
        n *= .34
    elif key=='200_05_1':
        edge = np.minimum(wrap(x,w),wrap(y,h))
        nut = np.hypot(wrap(x,w)-36,wrap(y,h)-36)
        trim = (edge<13)|(nut<13)
        groove = bead(edge-15,2)+bead(nut-14,2)
        rgb[:] = colour([70,91,101],6*fine+4*mid-31*groove)
        rgb[trim] = colour([147,159,165],8*fine)[trim]
        metal[trim] = .65
        rough = np.where(trim,.39,.5)+.047*var
        relief = .48*gaussian_filter(trim.astype('f'),2,mode='wrap')-.2*groove
        n *= .29
    elif key=='401_22_1':
        # The countersunk fastener and rim repeat around each drain frame.
        d = wrap(x,w)
        nut = np.hypot(x-64,(y-266)*.93)
        bevel = bead(d-12,2.4)+bead(nut-24,2.7)
        trim = (d<10)|(nut<21)
        grain = 8*fine+5*mid
        rgb[:] = colour([87,104,111],grain-41*bevel)
        rgb[trim] = colour([155,168,173],grain)[trim]
        metal[:] = np.where(trim,.68,.39)
        rough = .43+.05*var
        relief = .43*np.tanh((10-d)/3)+.38*np.tanh((21-nut)/3)-.19*bevel
        n *= .36
    else:
        # Keep the HD openings. The crossing strips are centred on 66 and
        # 194 in both axes. Extend steel colour into transparent pixels for mips.
        u,v = wrap(x-66,128),wrap(y-66,128)
        d = np.minimum(u,v)
        rgb[:] = colour([82,101,116],9*fine+5*mid-24*bead(d-13,2.5))
        metal[:] = .52
        rough = .44+.066*var
        relief = .42*np.tanh((13-d)/3)+.10*np.tanh((13-u)/3)
        n *= .36

    return export_maps(WORK,key,hd,n,relief,rough,metal)


if __name__=='__main__':
    author(__doc__,WORK,45,FINISHES,INPUTS,bake,(30,32))
