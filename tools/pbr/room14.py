"""Mission 14 divider room. Bake after the campaign, office and elevator passes."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import shutil
import urllib.request

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

import elevator
import office_plaster

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WORK = ROOT/'artifacts/room14'
ARCHIVE = 'missions/location0/level14/textures/level14.res'
REV = 43
PLASTER = 'white_plaster_02'
MINERAL = 'smooth_concrete_floor'
PAINT = 'blue_metal_plate'
# Scan, map scale, finish and audited HD digest. One UV period on the wall spans
# 2.51 x 3.03 m. Its smaller divider reuses the same sheet at 1.67 x 1.56 m.
FINISHES = {
    '462_02_1': (PLASTER, 2, 'matte plaster', '80CDDFCD997194ABEF6515895293728480117B13EB5BE4A5FB8AB149D37539E6'),
    '462_02_3': (PLASTER, 2, 'satin dado', 'E2346B5B6BE3DF18394ED62FCD476EA09ACEC1107EBAAD190CBF409CB1F7C304'),
    '401_15_1': (MINERAL, 4, 'ceiling panels', '9DE5D09C478925ED46C0CF16D03FC609E47CE0D18641D1384BB67D2DEABA07BB'),
    '490_08_1': (MINERAL, 4, 'sealed tiles', '6B75CD34AB9A09D5EECB574D832368C42F7405652EA470DFCA24245E6223330E'),
    '242_03_1': (PAINT, 2, 'cabinet enamel', 'E73D87E09B8D168A69AB75B5A6AE1E43BC946E361950511A0B686A425F53B4DB'),
}
CONCRETE = ('3b9f88588c6fec0110f7e112163a8986', '94895c9460504dc4e4a3275e9eb84aee', 'de59a5a792ba784d4dbeb9cb2044ee2b')


def scan_inputs(fetch):
    for name, folder, checks in [(PLASTER, office_plaster.WORK/PLASTER, office_plaster.SCANS[PLASTER]),
                                  (MINERAL, WORK/MINERAL, CONCRETE),
                                  (PAINT, elevator.WORK/'scans'/PAINT, None)]:
        for i, (channel, suffix) in enumerate([('Diffuse','diff'), ('nor_gl','nor_gl'), ('Rough','rough')]):
            path = folder/(channel+'.jpg')
            if fetch and not path.exists():
                url = f'https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/{name}/{name}_{suffix}_2k.jpg'
                with urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent':'OpenIGI-Material-Tools/1.0'}),timeout=60) as response:
                    data = response.read()
            else:
                data = path.read_bytes()
            if checks:
                valid = hashlib.md5(data).hexdigest() == checks[i]
            else:
                valid = hashlib.sha256(data).hexdigest() == elevator.INPUTS['scans'][f'{name}/{path.name}']
            if not valid:
                raise ValueError(f'Unexpected scan {path}')
            if not path.exists():
                folder.mkdir(parents=True, exist_ok=True)
                path.write_bytes(data)
        yield name, folder


def joints(x, y):
    # Centre lines measured in the 256 x 256 HD sheet. A full grid would
    # cut across unbroken tiles. Wrap the border strokes into the next tile.
    d = np.full_like(x, 256)
    def line(a, b, centre, start, end):
        across = abs((a-centre+128)%256-128)
        along = np.maximum(0, abs((b-(start+end)/2+128)%256-128)-(end-start)/2)
        np.minimum(d, np.hypot(across,along), out=d)
    for args in [(1,53,153),(1,202,256),(53,0,53),(53,153,256),(109,0,202),
                 (161,0,256),(213,0,102),(213,202,256)]:
        line(x,y,*args)
    for args in [(0,0,256),(53,0,161),(53,213,256),(102,161,256),(153,0,109),(202,53,256)]:
        line(y,x,*args)
    return d


def bake(key, source, scan, scale):
    with Image.open(source) as image:
        w,h = image.size
        size = w*scale,h*scale
        hd = np.asarray(image.convert('RGBA').resize(size,Image.Resampling.BICUBIC),dtype='f')
    y,x = (np.indices(hd.shape[:2],dtype='f')+.5)/scale

    def channel(tag):
        with Image.open(scan/(tag+'.jpg')) as im:
            # One registration for all channels, cropped inside a painted sheet on the cabinet.
            if key=='242_03_1':
                im = im.crop((930,220,1680,1700))
            im = im.convert('RGB' if tag=='nor_gl' else 'L')
            return np.asarray(im.resize(size,Image.Resampling.LANCZOS),dtype='f')

    # Use the measured fine surface, leaving broad stains out of the paint tint.
    diffuse = channel('Diffuse')
    fine = gaussian_filter(diffuse, 6, mode='wrap')
    grain = diffuse - fine
    grain = np.tanh(grain/max(1.,2*grain.std()))
    # This scale survives the first few mips. Limit the contrast so a large
    # area lit by several tubes does not turn back into a mottled wall.
    mid = fine - gaussian_filter(fine, (26,19), mode='wrap')
    mid = np.tanh(mid/max(.5,1.85*mid.std()))
    normal = channel('nor_gl')[:,:,:2]-127.5
    normal -= normal.mean(axis=(0,1))
    normal = np.tanh(normal/24)*24
    rough = channel('Rough')
    variation = np.tanh((rough-rough.mean())/max(2.,2*rough.std()))
    rgb = hd[:,:,:3].copy()

    if key in ('462_02_1','462_02_3'):
        lower = key=='462_02_3'
        body = (y>24)&(y<1006) if lower else np.ones_like(y,dtype=bool)
        tint = rgb[body].mean(0,dtype='d')
        rgb[body] = (.31*rgb[body]+.69*tint + grain[body,None]*(8 if lower else 11)
                     + mid[body,None]*(3.2 if lower else 4.8))
        rough = np.where(body, (.57 if lower else .79)+.041*variation, .51)
        normal *= body[:,:,None]*(.51 if lower else .82)
        relief = .14*(np.tanh((22-y)/1.7)+np.tanh((y-1014)/1.5)) if lower else np.zeros_like(y)
    elif key=='401_15_1':
        # Recess along the two original panel edges. Do not retain the painted
        # highlight beside them or the old pockmarks under every fluorescent.
        d = np.minimum(abs((x-2+128)%256-128), .34*abs((y-3+256)%512-256))
        line = np.exp(-(d/1.15)**2)
        tint = rgb[60*scale:-60*scale,16*scale:].mean((0,1),dtype='d')
        wear = np.clip(rgb-tint,-32,20)*((x>8)&(y>13))[:,:,None]
        rgb[:] = tint + .22*wear + (7*grain+3.4*mid-46*line)[:,:,None]
        rough = .81+.035*variation+.06*line
        normal *= .74
        relief = -.32*np.exp(-(d/1.65)**2)
    elif key=='490_08_1':
        d = joints(x,y)
        grout = np.exp(-(d/.82)**2)
        tint = rgb.mean((0,1),dtype='d')
        rgb[:] = tint + .5*np.clip(rgb-tint,-12,12) + (7*grain+3*mid-38*grout)[:,:,None]
        rough = .435+.044*variation+.36*grout
        normal *= .57
        relief = -.21*np.exp(-(d/1.22)**2)
    else:
        # Keep the original louvers, side returns, lower plinth and panel seam.
        body = (y>192)&(y<976)&(x>7)&(x<503)
        tint = np.median(rgb[body],axis=0)
        rgb[body] = .42*rgb[body]+.58*tint+5*grain[body,None]+2*mid[body,None]
        rough = np.where(body,.48+.04*variation,.64)
        normal *= body[:,:,None]*.42
        relief = -.16*np.exp(-((y-186)/2.)**2)

    # Central differences wrap at the UV boundary. Export GL tangent Y, the
    # material packer accounts for the engine convention exactly once.
    for axis, sign in ((0,1),(1,-1)):
        normal[:,:,1-axis] += sign*127.5*scale*.5*(np.roll(relief,-1,axis)-np.roll(relief,1,axis))
    z = np.sqrt(np.maximum(0,127.5**2-np.sum(normal**2,axis=2)))
    orm = np.zeros_like(rgb)
    orm[:,:,0] = 255
    orm[:,:,1] = rough*255
    maps = {'Base':np.dstack((rgb,hd[:,:,3])), 'Normal':127.5+np.dstack((normal,z)), 'ORM':orm}
    folder = WORK/'maps'/key
    folder.mkdir(parents=True, exist_ok=True)
    hashes = {}
    for channel, pixels in maps.items():
        path = folder/(channel+'.png')
        Image.fromarray(np.clip(np.rint(pixels),0,255).astype('uint8')).save(path,compress_level=3)
        hashes[channel] = office_plaster.digest(path)
    return hashes,round(float(rough.mean()),4)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--fetch', action='store_true')
    parser.add_argument('--install', action='store_true')
    args = parser.parse_args()
    scans = dict(scan_inputs(args.fetch))
    audit = HERE/'clear-materials.csv'
    with audit.open(encoding='utf-8-sig',newline='') as f:
        rows = list(csv.DictReader(f))
    bindings = {r['Key']:r for r in rows if r['Archive']==ARCHIVE}
    updates = {}
    for key,(name,scale,profile,expected) in FINISHES.items():
        source = ROOT/'artifacts/material-audit/hd/14'/(key+'.png')
        manifest = elevator.ASSETS/key/'variants.json'
        variants = json.loads(manifest.read_text())
        v, = [item for item in variants if item['Archive']==ARCHIVE]
        row = bindings[key]
        with Image.open(source) as im:
            if not (office_plaster.digest(source)==expected==v['Png']==row['Png']
                    and im.size==(v['Width'],v['Height']) and v['Entry']==row['Entry'] and v['Source']==row['Source']):
                raise ValueError(f'Unverified HD source for {key}')
        hashes,rough = bake(key,source,scans[name],scale)
        v.update(hashes,Revision=REV,MapScale=scale)
        row.update(hashes,Profile=profile,Current=f"{key}/{v['Source']}/v{REV}",
                   LiveRevision=REV,Roughness=rough,Status='Refined')
        updates[manifest] = json.dumps(variants,indent=2)+'\n'
        if args.install:
            dst = manifest.parent/v['Source']/f'v{REV}'
            dst.mkdir(parents=True,exist_ok=True)
            for tag in hashes:
                shutil.copyfile(WORK/'maps'/key/(tag+'.png'),dst/(tag+'.png'))
        print(key,profile,rough,flush=True)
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
    main()
