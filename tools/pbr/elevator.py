"""Author and stage the Mission 3 elevator family after the clear-weather bake."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import shutil
import urllib.request

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WORK = ROOT/'artifacts/elevator-lights'
ASSETS = ROOT/'apps/OpenIGI.Composition/Assets/Pbr'
INPUTS = json.loads((HERE/'elevator-inputs.json').read_text())
MISSIONS = (3,5,8,11,12,13)
ARCHIVES = {f'missions/location0/level{m}/textures/level{m}.res':m for m in MISSIONS}
REVISION = 42
PLATE = 'metal_plate_03'
SHEET = 'galvanized_sheet_metal'
PAINT = 'blue_metal_plate'
OLIVE = 'green_metal_rust'
SCALES = {'200_10_1':2, '200_11_1':2, '505_01_1':4, '200_02_1_argb8888':1,
          '458_05_1':2, '463_15_1':4, '202_05_1':4}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read_scans(fetch):
    scans = {}
    for name,expected in INPUTS['scans'].items():
        path = WORK/'scans'/name
        key, channel = path.parent.name, path.stem
        if fetch and not path.exists():
            path.parent.mkdir(parents=True,exist_ok=True)
            suffix = {'Diffuse':'diff','Rough':'rough','Metal':'metal','nor_gl':'nor_gl'}[channel]
            url = f'https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/{key}/{key}_{suffix}_2k.jpg'
            req = urllib.request.Request(url,headers={'User-Agent':'OpenIGI-Material-Tools/1.0'})
            with urllib.request.urlopen(req,timeout=60) as response:
                data = response.read()
            if hashlib.sha256(data).hexdigest()!=expected:
                raise ValueError(f'Unexpected download for {key} {channel}')
            path.write_bytes(data)
        if digest(path)!=expected:
            raise ValueError(f'Unexpected scan {path}')
        with Image.open(path) as image:
            scans.setdefault(key,{})[channel] = image.convert('RGB' if channel=='nor_gl' else 'L')
    return scans


def bake(key, source, scans):
    scale = SCALES.get(key, 2)
    with Image.open(source) as image:
        width,height = image.size
        size = width*scale,height*scale
        hd = np.asarray(image.convert('RGBA').resize(size,Image.Resampling.LANCZOS),dtype='f')
    y,x = np.indices(hd.shape[:2],dtype='f')/scale+.5/scale
    rgb = hd[:,:,:3].copy()
    normal = np.zeros((*x.shape,2),dtype='f')
    relief = np.zeros_like(x)
    rough = np.full_like(x,.6)
    metal = np.zeros_like(x)

    def rect(l,t,r,b,feather=1.):
        d = np.minimum.reduce((x-l,r-x,y-t,b-y))
        return np.clip(.5+.5*d/feather,0,1)

    def surface(name,mask,colour,finish,strength,conductivity=0.,contrast=1.,crop=None):
        # All channels share a crop. Recolour the scan in the game's palette.
        def sample(channel):
            im = scans[name][channel]
            if crop:
                im = im.crop(crop)
            return np.asarray(im.resize(size,Image.Resampling.LANCZOS),dtype='f')
        value = sample('Diffuse')
        gain = np.clip(1+contrast*(value/value.mean()-1),.6,1.4)
        rgb[:] += mask[:,:,None]*(colour*gain[:,:,None]-rgb)
        n = sample('nor_gl')[:,:,:2]/127.5-1
        normal[:] += mask[:,:,None]*(strength*n-normal)
        r = sample('Rough')/255
        rough[:] += mask*(finish+.64*(r-r.mean())-rough)
        if conductivity:
            metal[:] += mask*(conductivity*sample('Metal')/255-metal)
        else:
            metal[:] *= 1-mask

    all_pixels = np.ones_like(x)
    if key=='200_10_1':
        # Cabin atlas. Leave the inaccessible service recess, vents, fasteners
        # and handles in the original coordinates. The rails are separate UVs.
        shell = (1-rect(140,46,878,209))*(1-rect(140,222,878,586))*(y<617)
        rivets = (x<37)| (abs(x-131)<7) | (abs(x-883)<8) | (abs(x-993)<6)
        shell *= np.where(rivets,.22,.85)
        surface(PAINT,shell,[130,135,135],.57,.63,crop=(674,110,1480,1710))
        panel = rect(169,249,533,551,3)
        surface(OLIVE,panel,[101,101,90],.59,.56,crop=(140,180,1580,1270))
        relief -= .44*panel
        # All three walls reuse this row. Avoid the scan's distinctive gouge
        # in the first panel and keep a little of the HD edge wear.
        for l,r,offset in ((34,342,440),(359,691,163),(707,1001,326)):
            face = rect(l,626,r,935,3)
            pull = rect((l+r)/2-41,621,(l+r)/2+41,648)
            face *= 1-pull
            surface(OLIVE,face*.81,[83,94,80],.61,.57,crop=(offset,0,1500+offset,1900))
            relief += .44*face-.42*pull
        edge = rect(140,46,878,209)-rect(159,60,862,185)
        edge += rect(140,222,878,586)-rect(159,237,862,564)
        surface(SHEET,.75*edge,[163,164,159],.43,.67,.68)
        relief += .56*edge
        relief += .34*rect(0,943,1024,955)+.24*rect(0,983,1024,1003)
    elif key=='200_11_1':
        # One tread sheet across the full cabin floor. Keep the warning paint
        # in its UV strip, independent of wear on the bare checker plate.
        surface(PLATE,all_pixels,[130,134,133],.61,.69,.85,1.55)
        band = rect(-1,912,1025,1008,.65)
        stripe = np.clip(((x+y-932)%111-54)*2+.5,0,1)
        paint = np.array([34,33,30],dtype='f')+stripe[:,:,None]*[181,151,7]
        # Recover legible stripes under the old chipping while retaining wear.
        colour = .75*paint+.25*hd[:,:,:3]
        rgb += band[:,:,None]*(colour-rgb)
        metal *= 1-band
        rough += band*(.62-rough)
    elif key=='505_01_1':
        # Paired sliding leaves. Retain the threshold, printed tab and seams.
        for l,r in [(8,122),(129,241)]:
            face = rect(l,17,r,469,2)*(1-rect(190,29,217,46))
            surface(PAINT,.90*face,[143,141,136],.56,.52,crop=(708,0,1360,2048))
            relief += .48*face
        relief += .28*rect(0,474,256,482)
    elif key=='200_12_1':
        # These two white inserts match the vertical mask in materials.json.
        tubes = rect(28,-1,44,257,.8)+rect(88,-1,103.5,257,.8)
        surface(SHEET,.84*(1-tubes),[166,159,137],.52,.38,.48)
        rough += tubes*(.33-rough)
        relief = .51*tubes
    elif key=='200_02_1_argb8888':
        # Repeated 55 x 20. Retain the exact source coverage and edge colours.
        surface(SHEET,.56*all_pixels,[123,129,130],.51,.19,.72)
        relief = .2*rect(-1,-1,14,129)+.2*rect(-1,-1,129,14)
    elif key=='110_06_1':
        recess = rect(13,16,115,239,2)
        surface(PAINT,.59*recess,[59,60,58],.64,.35,crop=(685,0,1460,1580))
        relief = -.42*recess
    elif key in ('458_05_1','463_15_1'):
        # Preserve the longitudinal profiles on the threshold and edge strips.
        if key=='458_05_1':
            surface(OLIVE,.45*all_pixels,[115,121,110],.60,.45)
            relief = .33*rect(-2,-2,514,70,2)
        else:
            surface(SHEET,.42*all_pixels,[144,148,150],.5,.4,.79)
            relief = -.44*rect(-2,18,258,45,2)
    elif key=='202_05_1':
        surface(SHEET,.82*all_pixels,[94,95,89],.58,.36,.59)
    elif key in ('202_01_1','202_02_1','202_06_1'):
        # Keep the switch state legible. The button lenses are coloured plastic.
        if key=='202_01_1':
            lens = rect(0,43,82,89)+rect(0,154,84,206)
            surround = rect(0,29,97,103)+rect(0,142,97,222)
        else:
            lens = rect(-1,13,105,51)
            surround = rect(-1,8,114,57)
        surface(SHEET,.23*(1-surround),[148,148,142],.44,.37,.74)
        rough += lens*(.32-rough)
        relief = .54*lens-.28*surround
    else:
        raise ValueError(key)

    # Only hand-laid profiles and the measured GL normals contribute relief.
    dy,dx = np.gradient(relief,1/scale)
    normal[:,:,0] -= dx
    normal[:,:,1] += dy
    n = np.dstack((normal,np.sqrt(np.maximum(.1,1-np.sum(normal**2,axis=2)))))
    n /= np.linalg.norm(n,axis=2,keepdims=True)
    orm = np.dstack((all_pixels,np.clip(rough,.29,.85),metal))
    folder = WORK/'maps'/key
    folder.mkdir(parents=True,exist_ok=True)
    hashes = {}
    for channel,data in [('Base',np.dstack((rgb,hd[:,:,3]))),('Normal',127.5*(1+n)),('ORM',255*orm)]:
        path = folder/(channel+'.png')
        Image.fromarray(np.clip(np.rint(data),0,255).astype('uint8')).save(path,compress_level=3)
        hashes[channel] = digest(path).upper()
    return hashes,round(float(orm[:,:,1].mean()),4),scale


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--fetch',action='store_true',help='Download missing Poly Haven scans and verify against the lock file')
    parser.add_argument('--install',action='store_true',help='Select the verified maps for the next pack')
    args = parser.parse_args()
    scans = read_scans(args.fetch)
    audit = HERE/'clear-materials.csv'
    with audit.open(encoding='utf-8-sig',newline='') as f:
        records = list(csv.DictReader(f))
    by_id = {(r['Archive'],r['Entry']):r for r in records}
    overlay = WORK/'overlay/openigi/materials'
    overlay.mkdir(parents=True,exist_ok=True)
    manifests = {}
    for key,hd_hash in INPUTS['hd'].items():
        manifest = ASSETS/key/'variants.json'
        variants = json.loads(manifest.read_text())
        chosen = [v for v in variants if v['Archive'] in ARCHIVES]
        if len(chosen)!=len(ARCHIVES) or {v['Archive'] for v in chosen}!=set(ARCHIVES):
            raise ValueError(f'Unexpected elevator bindings for {key}')
        fingerprint = chosen[0]['Source']
        for v in chosen:
            mission = ARCHIVES[v['Archive']]
            source = ROOT/'artifacts/material-audit/hd'/str(mission)/(key+'.png')
            r = by_id[v['Archive'],v['Entry']]
            with Image.open(source) as im:
                if not (digest(source).upper()==v['Png']==r['Png']==hd_hash and im.size==(v['Width'],v['Height'])
                        and v['Source']==fingerprint==r['Source'] and r['Key']==key):
                    raise ValueError(f'Unexpected source for {key} in M{mission}')
        hashes,rough,scale = bake(key,source,scans)
        for v in chosen:
            v.update(hashes,Revision=REVISION)
            if scale>1:
                v['MapScale'] = scale
            r = by_id[v['Archive'],v['Entry']]
            r.update(hashes,Profile='elevator',Current=f'{key}/{fingerprint}/v{REVISION}',
                     LiveRevision=REVISION,Roughness=rough,Status='Refined')
        manifests[manifest] = json.dumps(variants,indent=2)+'\n'
        (overlay/f'Pbr~{key}~variants.json').write_text(manifests[manifest])
        for channel in hashes:
            file = WORK/'maps'/key/(channel+'.png')
            shutil.copyfile(file,overlay/f'Pbr~{key}~{fingerprint}~v{REVISION}~{file.name}')
            if args.install:
                target = manifest.parent/fingerprint/f'v{REVISION}'
                target.mkdir(exist_ok=True)
                shutil.copyfile(file,target/file.name)
        print(key,scale,rough,flush=True)
    if args.install:
        for path,content in manifests.items():
            tmp = path.with_suffix('.json.tmp')
            tmp.write_text(content)
            tmp.replace(path)
        tmp = audit.with_suffix('.csv.tmp')
        with tmp.open('w',encoding='utf-8',newline='') as f:
            writer = csv.DictWriter(f, fieldnames=records[0])
            writer.writeheader()
            writer.writerows(records)
        tmp.replace(audit)


if __name__=='__main__':
    main()
