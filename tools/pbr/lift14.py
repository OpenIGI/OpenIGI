"""Finish the Mission 14 passenger lift after the hall and tunnel passes."""
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

from hall14 import ROOT, PAINT, SCANS, HANGAR, measured, export_maps, author
from tunnel14 import ZINC, INPUTS as TUNNEL_SCANS

WORK = ROOT/'artifacts/lift14'
INPUTS = {PAINT:SCANS[PAINT], HANGAR:SCANS[HANGAR], ZINC:TUNNEL_SCANS[ZINC]}
FINISHES = {
    '245_02_1': (PAINT, 'lift wall enamel'),
    '245_03_1': (ZINC, 'lift skirting'),
    '245_04_1': (HANGAR, 'studded safety flooring'),
    '245_05_1': (ZINC, 'brushed handrail'),
    '505_01_1': (PAINT, 'sliding lift doors'),
    '202_01_1': (ZINC, 'switch bezel'),
    '202_05_1': (ZINC, 'switch casing'),
    '202_02_1': (ZINC, 'red lens'),
    '202_06_1': (ZINC, 'green lens'),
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

    def groove(d,width):
        return np.exp(-(d/width)**2)

    def colour(tint,grain):
        return np.asarray(tint,dtype='f')+grain[:,:,None]

    def stripe(a,b):
        return (y>=a)&(y<b)

    if key=='245_02_1':
        # Two sheets across each cab wall. V runs from the ceiling to the
        # skirting. The handrail sits at V=.66, the switch spans .58 to .73.
        edge = wrap(x,w)
        seam = groove(edge,1.5)
        seam += groove(wrap(y,h),2.3)
        lower = y>=786
        reveal = stripe(777,786)
        pin = stripe(791,800)
        line = groove(y-777,1.1)+groove(y-786,1.1)
        grain = 6*fine+3*mid
        rgb[:] = colour([169,183,201],grain)
        rgb[lower] = colour([63,86,106],grain)[lower]
        rgb[reveal] = colour([107,127,141],grain)[reveal]
        rgb[pin] = colour([214,145,48],grain)[pin]
        rgb -= (seam*61+line*31)[:,:,None]
        # Six countersunk fasteners per panel, in the HD positions.
        dx = np.minimum(abs(x-14),abs(x-495))
        dy = np.minimum.reduce([abs(y-t) for t in (17,478,1006)])
        r = np.hypot(dx,dy*.89)
        screw = r<4.2
        seat = groove(r-4.9,1.05)
        rgb[screw] = colour([122,137,150],7*fine)[screw]
        rgb -= (seat*43)[:,:,None]
        metal[reveal|screw] = .66
        rough = np.where(lower,.47,.525)+.047*var
        rough[reveal|screw] = .36
        n *= .25
        relief = -.35*seam-.20*line-.17*seat-.14*groove(r,5)
    elif key=='245_04_1':
        # The floor is 3x3 UV repeats. Low, radiused rubber studs catch the
        # ceiling light without the deep normal shadows of the old aggregate.
        r = np.hypot(wrap(x-8,16),wrap(y-8,16))
        stud = .5+.5*np.tanh((4.8-r)/.9)
        joint = groove(np.minimum(wrap(x,w),wrap(y,h)),.76)
        rgb[:] = colour([67,79,91],5*fine+3*mid+9*stud-19*joint)
        rough = .64+.042*var-.16*stud+.09*joint
        relief = .32*stud-.16*joint
        n *= .24
    elif key in ('245_03_1','245_05_1','202_05_1'):
        rail = key=='245_05_1'
        trim = key=='245_03_1'
        # The old rail has a painted highlight. Let the moving lamp and
        # reflections define its cylindrical section instead.
        brush = gaussian_filter(fine,(.4,4),mode='wrap')
        grain = 15*brush+4*fine+2*mid
        rgb[:] = colour([179,190,200] if rail else [93,115,131],grain)
        metal[:] = .82 if rail else .54
        rough = (.31 if rail else .41)+.049*var+.05*brush
        relief = .012*brush
        if trim:
            bead = groove(wrap(y,h)-6,1.25)
            rgb[wrap(y,h)<5] += 42
            relief -= .24*bead
        n *= .23
    elif key=='505_01_1':
        # The sliding leaves also sample the centre strip along their returns.
        # Retain the small inspection tab and the original threshold chevrons.
        tab = (x>189)&(x<218)&stripe(28,47)
        keep = (y>478)|tab
        grain = 6*fine+3*mid
        bevel = np.minimum.reduce([abs(x-t) for t in (6,125,244)])
        lip = stripe(0,14)|stripe(468,479)|(bevel<2.8)
        line = groove(bevel,1.18)+groove(y-14,1.2)+groove(y-468,1.2)
        paint = colour([106,130,148],grain-39*line)
        paint[lip] = colour([66,82,99],grain-29*line)[lip]
        # The return uses a cropped V range. Keep the amber line on the cab
        # panels only so it cannot appear twice at different heights here.
        rgb[~keep] = paint[~keep]
        metal[lip&~keep] = .52
        rough = .46+.04*var
        relief = -.26*line
        n *= .32
    else:
        # The front plate and two live lens inserts have separate, mirrored
        # UVs. Keep both red/green states registered with the switch geometry.
        if key=='202_01_1':
            lens = (x<85)&(stripe(43,89)|stripe(154,206))
            socket = (x<98)&(stripe(29,103)|stripe(142,222))
        else:
            lens = (x<105)&stripe(13,51)
            socket = (x<114)&stripe(8,57)
        lum = rgb.mean(axis=2)
        bezel = colour([129,148,162],.59*(lum-127)+5*fine)
        rgb[~socket] = bezel[~socket]
        metal[~socket] = .68
        rough = np.where(lens,.295,.41)+.023*var
        relief = gaussian_filter(.29*lens-.14*socket,1.5)
        n *= .23*(~socket)[:,:,None]

    return export_maps(WORK,key,hd,n,relief,rough,metal)


if __name__=='__main__':
    author(__doc__,WORK,46,FINISHES,INPUTS,bake,(30,))
