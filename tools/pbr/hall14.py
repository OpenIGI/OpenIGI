"""Mission 14 loading hall. Author from audited HD sheets and cached Poly Haven scans."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import shutil

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

from room14 import ROOT, HERE, ARCHIVE, CONCRETE
from elevator import ASSETS
from office_plaster import digest

WORK = ROOT/'artifacts/hall14'
REV = 44
SMOOTH = 'room14/smooth_concrete_floor'
HANGAR = 'terrain-match/maps/hangar_concrete_floor'
PAINT = 'elevator-lights/scans/blue_metal_plate'
WOOD = 'wood-doors/walnut_veneer'
SCANS = {
    SMOOTH: CONCRETE,
    HANGAR: ('a073051aeaf7242f5e354ca4c89ac179', '28309c8eaf4dbf8647255d75a5bb8282', '785ce74ed3a3c00dead34424c5e23749'),
    PAINT: ('6189f7c443f0b7767d3e046f021b5495', 'c460b1b25b5d418218982d8b100822b8', '4be6436df5c7c5ecce9febb927051d52'),
    WOOD: ('48000eac719ccbae27319f942ab5bf2c', '987a6cf092f9ab65705416dda264b0ff', 'cff9cdcca482f6c71d7ecf49b3789f9e'),
}
FINISHES = {
    '400_02_1': (SMOOTH, 'precast wall'),
    '434_01_1': (SMOOTH, 'precast lining'),
    '402_22_1': (HANGAR, 'sealed hangar slab'),
    '463_04_1': (HANGAR, 'non-slip threshold'),
    '311_01_1': (SMOOTH, 'concrete curb'),
    '456_01_1': (PAINT, 'hydraulic hatch'),
    '458_05_1': (PAINT, 'door reveal'),
    '414_01_1': (PAINT, 'steel coffers'),
    '301_01_1': (WOOD, 'shipping timber'),
    '219_01_1': (None, 'printed kraft'),
    '219_02_1': (None, 'folded kraft'),
}
CARGO = {
    '01': (79,112,142), '03': (79,112,142),
    '04': (183,76,51), '06': (183,76,51),
    '07': (210,153,49), '08': (210,153,49),
    '10': (72,128,112), '12': (72,128,112), '13': (72,128,112),
}
for sheet in CARGO:
    FINISHES[f'319_{sheet}_1'] = (PAINT, 'corrugated enamel')


def measured(scan, size):
    def read(name, mode):
        with Image.open(ROOT/'artifacts'/scan/(name+'.jpg')) as im:
            if scan == PAINT:
                im = im.crop((930,220,1680,1700))
            if scan == WOOD:
                im = im.transpose(Image.Transpose.ROTATE_90)
            return np.array(im.convert(mode).resize(size,Image.Resampling.LANCZOS),dtype='f')

    lum = read('Diffuse','L')
    smooth = gaussian_filter(lum, 4, mode='wrap')
    # Preserve aggregate and trowel marks but keep the large stains off the panels.
    mid = smooth-gaussian_filter(smooth, 25, mode='wrap')
    fine = lum-smooth
    rough = read('Rough','L')
    normal = read('nor_gl','RGB')[:,:,:2]-127.5
    if scan == WOOD:
        normal = np.stack((-normal[:,:,1],normal[:,:,0]),axis=2)
    normal -= normal.mean((0,1))
    yy,xx = np.indices(lum.shape,dtype='f')
    edge = np.minimum(np.minimum(xx,size[0]-1-xx),np.minimum(yy,size[1]-1-yy))
    # Ease cropped and resampled scans into their mean only at the wrap.
    blend = np.minimum(1,edge/10)
    def limit(a):
        return np.tanh(a/max(.6,1.9*a.std()))*blend
    return (limit(fine),limit(mid),limit(rough-rough.mean()),
            25*np.tanh(normal/25)*blend[:,:,None])


def bake(key, source, scan):
    with Image.open(source) as image:
        w,h = image.size
        size = w*2,h*2
        hd = np.array(image.convert('RGBA').resize(size,Image.Resampling.BICUBIC),dtype='f')
    rgb = hd[:,:,:3]
    y,x = (np.indices(rgb.shape[:2],dtype='f')+.5)/2
    lum = rgb.mean(axis=2)
    metal = np.zeros_like(x)
    if scan:
        fine,mid,var,n = measured(scan,size)
    else:
        n = np.zeros((*x.shape,2),dtype='f')
    def column(a):
        return a[:,:,None]
    def distance(a,step):
        return abs((a+.5*step)%step-.5*step)
    def groove(d,width):
        return np.exp(-(d/width)**2)
    def mix(a,b,t):
        return a+column(t)*(b-a)

    if key in ('400_02_1','434_01_1'):
        # The wide airlock lining covers ~13 x 10 m per repeat. In the
        # warehouse one repeat covers a whole storey including its steel rail.
        rail = key=='400_02_1'
        sx,sy = (256,512) if rail else (256,256)
        u,v = distance(x,sx),distance(y,sy)
        d = np.minimum(u, v*.51)
        joint = groove(d,1.08 if rail else .74)
        tie = np.hypot(u-.085*sx,(v-.105*sy)*.51)
        socket = groove(tie,.010*sx)
        tint = [191,196,195] if rail else [171,181,185]
        rgb[:] = tint + column(12*fine+8*mid-58*joint-52*socket)
        rough = .71+.065*var+.09*joint
        relief = -.32*joint-.55*socket
        n *= .66 if rail else .43
        if rail:
            band = (y>42)&(y<94)
            lip = (y>50)&(y<56)
            trim = (y>83)&(y<88)
            rgb[band] = [87,107,117]+column(6*fine+3*mid)[band]
            rgb[lip] = [153,173,179]
            rgb[trim] = [216,148,57]
            rough[band] = .44+.034*var[band]
            relief += .54*(np.tanh((y-42)/3)-np.tanh((y-94)/3))
            n[band] *= .26
    elif key in ('402_22_1','463_04_1'):
        apron = key=='402_22_1'
        if apron:
            # One UV repeat spans 6.3 x 8 m. Two cuts per axis give slab-sized bays.
            d = np.minimum(distance(x,256),distance(y,256)*1.25)
            tint = [131,143,147]
        else:
            # Stagger the heavy threshold courses as on the HD paving.
            d = np.minimum(distance(x+64*(np.floor(y/64)%2),128),distance(y,64))
            tint = [100,113,120]
        joint = groove(d,.62 if apron else .96)
        rgb[:] = tint + column(13*fine+7*mid-47*joint)
        relief = -.31*groove(d,1.04)
        rough = (.395 if apron else .58)+.078*var+.24*joint
        n *= .51 if apron else .84
    elif key=='311_01_1':
        coping = groove(y-68,7)+groove(y-977,4)
        rgb[:] = [155,163,165]+column(9*fine+5*mid-36*coping)
        rough = .72+.047*var
        n *= .5
        relief = -.46*coping
    elif key=='456_01_1':
        # The two door leaves mirror a single atlas. Retain the actual hinge,
        # locking piston, indicators and stepped steel rim from the HD sheet.
        piston = (x<194)&(y>340+.45*x)&(y<748-.43*x)
        flags = (rgb[:,:,0]-rgb[:,:,2]>58)&(rgb[:,:,0]>115)
        edge = (x<31)|(y<38)|(y>998)|(lum>156)|(lum<36)
        bevel = gaussian_filter(lum,1)-gaussian_filter(lum,7)
        panel = [110,136,149]+column(.23*(lum-108)+.64*bevel+5*fine+3*mid)
        inset = (x>226)&(x<354)&(y>298)&(y<607)
        louver = inset & (distance(y-307,13)<2.9) & (abs(y-448)>38)
        panel[inset] *= .68
        panel[louver] *= .52
        rail = (x>196)&(x<209)&(y>42)&(y<987)
        panel[rail] = [219,151,53]+column(4*fine+3*mid)[rail]
        hardware = piston|edge
        steel = rgb*1.12+column(12*piston)
        rgb[:] = mix(panel,steel,hardware|flags)
        rough = np.where(hardware,.35,.465)+.044*var
        metal[hardware & ~flags] = .46
        n *= .34
        relief = .22*np.tanh(bevel/12)-.4*gaussian_filter(louver.astype('f'),1.8)
    elif key in ('458_05_1','414_01_1'):
        rgb[:] = [100,120,128]+column(.76*(lum-lum.mean())+6*fine+3*mid)
        rough = .46+.04*var
        relief = .47*np.tanh((gaussian_filter(lum,2)-lum.mean())/32)
        n *= .32
    elif key=='301_01_1':
        frame = (x<36)|(x>475)|(y<43)|(y>476)|(abs(y-267)<18)
        wood = mix(np.array([185,147,98],dtype='f'),np.array([120,84,53],dtype='f'),frame)
        rgb[:] = wood+column(.67*(lum-np.where(frame,60,117))+17*fine+13*mid)
        rough = .61+.085*var
        relief = .46*np.tanh((gaussian_filter(lum,1.8)-75)/24)
        n *= .7
    elif key.startswith('319_'):
        sheet = key.split('_')[1]
        doors = sheet in ('03','06','08','12')
        ink = (lum>140)&(rgb.max(2)-rgb.min(2)<47)
        ribs = gaussian_filter(np.minimum(lum,100),1.6)
        body = np.median(lum)
        shade = np.clip((lum-body)*.91,-64,43)+5*fine+3*mid
        paint = CARGO[sheet]+column(shade)
        # Keep serials, warning labels and hatch hardware distinct from paint.
        hardware = (lum<18) if doors else (y<33)|(y>495)
        rgb[:] = mix(paint,rgb*1.09,ink|hardware)
        rough = np.where(hardware,.39,.49)+.047*var
        metal[hardware] = .39
        relief = .44*np.tanh((ribs-body)/14)
        relief[ink] = 0
        n *= .32
    else:
        rgb[:] = 1.07*rgb+[14,11,7]
        rough = .84+.046*np.tanh((lum-103)/27)
        relief = .22*np.tanh((gaussian_filter(lum,1)-82)/24)

    return export_maps(WORK,key,hd,n,relief,rough,metal)


def export_maps(work,key,hd,n,relief,rough,metal):
    """Write the two-times HD sheet with wrapped GL tangent slopes."""
    for axis,sign in ((0,1),(1,-1)):
        n[:,:,1-axis] += sign*127.5*(np.roll(relief,-1,axis)-np.roll(relief,1,axis))
    z = np.sqrt(np.maximum(0,127.5**2-np.sum(n*n,axis=2)))
    maps = {'Base':hd,'Normal':127.5+np.dstack((n,z)),
            'ORM':255*np.stack((np.ones_like(rough),rough,metal),axis=2)}
    folder = work/'maps'/key
    folder.mkdir(parents=True,exist_ok=True)
    hashes = {}
    for channel,pixels in maps.items():
        path = folder/(channel+'.png')
        Image.fromarray(np.clip(np.rint(pixels),0,255).astype('uint8')).save(path,compress_level=3)
        hashes[channel] = digest(path)
    return hashes,round(float(rough.mean()),4)


def author(description,work,revision,finishes,scans,baker,prior):
    parser = argparse.ArgumentParser(description=description)
    parser.add_argument('--install', action='store_true', help=f'Select v{revision} in the authoring tree')
    args = parser.parse_args()
    for name,checks in scans.items():
        for tag,md5 in zip(('Diffuse','nor_gl','Rough'),checks,strict=True):
            path = ROOT/'artifacts'/name/(tag+'.jpg')
            if hashlib.md5(path.read_bytes()).hexdigest()!=md5:
                raise ValueError(f'Unexpected scan {path}')

    audit = HERE/'clear-materials.csv'
    with audit.open(encoding='utf-8-sig',newline='') as f:
        rows = list(csv.DictReader(f))
    bindings = {r['Key']:r for r in rows if r['Archive']==ARCHIVE}
    updates = {}
    for key,(scan,profile) in finishes.items():
        source = ROOT/'artifacts/material-audit/hd/14'/(key+'.png')
        manifest = ASSETS/key/'variants.json'
        variants = json.loads(manifest.read_text())
        v, = [item for item in variants if item['Archive']==ARCHIVE]
        row = bindings[key]
        with Image.open(source) as im:
            if not (digest(source)==v['Png']==row['Png'] and im.size==(v['Width'],v['Height'])
                    and v['Entry']==row['Entry'] and v['Source']==row['Source']
                    and v.get('Revision') in (*prior,revision)):
                raise ValueError(f'Unverified HD source or revision for {key}')
        hashes,rough = baker(key,source,scan)
        v.update(hashes,Revision=revision,MapScale=2)
        row.update(hashes,Profile=profile,Current=f"{key}/{v['Source']}/v{revision}",
                   LiveRevision=revision,Roughness=rough,Status='Refined')
        updates[manifest] = json.dumps(variants,indent=2)+'\n'
        print(key,profile,rough,flush=True)

    # A preview must preserve all sibling bindings on keys shared with other missions.
    preview = work/'input'
    (preview/'Vehicles').mkdir(parents=True,exist_ok=True)
    terrain = preview/'Ground/Surfaces'
    terrain.mkdir(parents=True,exist_ok=True)
    (terrain/'library.json').write_text('{"Surfaces":{},"Pages":{}}')
    (terrain/'README.md').write_text('Preview only. Do not mount this empty library.')
    for manifest,data in updates.items():
        key = manifest.parent.name
        target = preview/'Pbr'/key
        target.mkdir(parents=True,exist_ok=True)
        (target/'variants.json').write_text(data)
        for v in json.loads(data):
            folder = Path(v['Source'])/f"v{v['Revision']}"
            current = v['Archive']==ARCHIVE
            src = work/'maps'/key if current else manifest.parent/folder
            shutil.copytree(src,target/folder,dirs_exist_ok=True)
            if args.install and current:
                shutil.copytree(src,manifest.parent/folder,dirs_exist_ok=True)
    if args.install:
        for manifest,data in updates.items():
            tmp = manifest.with_suffix('.json.tmp')
            tmp.write_text(data)
            tmp.replace(manifest)
        tmp = audit.with_suffix('.csv.tmp')
        with tmp.open('w',encoding='utf8',newline='') as f:
            writer = csv.DictWriter(f, fieldnames=rows[0])
            writer.writeheader()
            writer.writerows(rows)
        tmp.replace(audit)


if __name__=='__main__':
    author(__doc__,WORK,REV,FINISHES,SCANS,bake,(30,36))
