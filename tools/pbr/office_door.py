"""Rebuild the 508_01_1 walnut door and 409_17_1 casing from verified HD templates and a CC0 scan."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import shutil

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / 'artifacts/wood-doors'
KEY = '508_01_1'
ASSETS = ROOT / 'apps/OpenIGI.Composition/Assets/Pbr'
SOURCE = 'A26E2382837FB160EAEC0C8EA01E70DB99988D0D9222F843B922EB671534EFB8'
HD = '5D9980E19820E278BA50E6A8CCD72B1B6408028C8E0599040DA06795440FB205'
SCAN = 'walnut_veneer'
CHANNELS = {'Diffuse': '48000eac719ccbae27319f942ab5bf2c',
            'nor_gl': '987a6cf092f9ab65705416dda264b0ff',
            'Rough': 'cff9cdcca482f6c71d7ecf49b3789f9e'}
REVISION = 40
SCALE = 2
TRIM = '409_17_1'
TRIM_SOURCE = 'CDB08AA667162FCF599DE59176AADA896276712BC638876B17C17C2B4044EB59'
TRIM_HD = 'BFAAD6081A7F207ABCD2735CB3A4A3A8AF10F748ACEB335D34C208DD3B37C029'
TRIM_SCALE = 4


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def scan():
    for channel, expected in CHANNELS.items():
        path = WORK / SCAN / (channel + '.jpg')
        if hashlib.md5(path.read_bytes()).hexdigest() != expected:
            raise ValueError(f'Unexpected scan {path}')
        with Image.open(path) as image:
            yield np.asarray(image, dtype='f')


def bake(source):
    # Work in the HD door's UV coordinates. The mesh mirrors the back face.
    h, w = 1024*SCALE, 512*SCALE
    with Image.open(source) as image:
        hd = np.asarray(image.convert('RGBA').resize((w, h), Image.Resampling.LANCZOS), dtype='f')
    y, x = np.indices((h, w), dtype='f') / SCALE + .5/SCALE

    def step(v, width):
        t = np.clip(.5 + .5*v/width, 0, 1)
        return t*t*(3-2*t)

    def box(left, top, right, bottom, width=1.0):
        return step(np.minimum.reduce((x-left, y-top, right-x, bottom-y)), width)

    def disk(cx, cy, radius):
        return step(radius-np.hypot(x-cx, y-cy), .8)

    diffuse, normal, rough = scan()
    # Cut the two inset panels, stiles and rails from different parts of the
    # same sheet. Rotate the tangent vectors with the grain on the cross rails.
    panels = box(72, 42, 443, 401, 3) + box(72, 498, 443, 853, 3)
    moulding = box(57, 14, 454, 416, 2.5) + box(57, 482, 454, 868, 2.5)
    inset = box(69, 39, 446, 404) + box(69, 495, 446, 856)
    cross = (x > 57) & (x < 454) & ((y < 40) | ((y > 401) & (y < 497)) | (y > 853))
    u = np.where(cross, 2*y+197, 2*x + np.where(moulding < .5, 846, np.where(y < 450, 49, 697)))
    v = np.where(cross, 1720-2*x, 2*y)
    uv = (v.astype(int) % 2048, u.astype(int) % 2048)
    grain = diffuse[uv] / diffuse.mean(axis=(0, 1))
    # Match the existing brown stain without copying the baked handle shadow.
    stain = np.median(hd[180:680,200:800,:3], axis=(0, 1))
    colour = stain * np.clip(1 + 1.14*(grain-1), .53, 1.53)
    # Fine, dark joint where a floating panel meets its surround. Set the
    # line inside the bevel so it also reads under the office's soft light.
    inner = box(73,43,442,400) + box(73,499,442,852)
    border = box(59,16,452,414) + box(59,484,452,866)
    colour *= (1.18 - .21*panels + .055*moulding - .40*(inset-inner)
               - .27*np.maximum(moulding-border,0))[:,:,None]
    wood_rough = np.clip(.56 + .5*(rough[uv]-rough.mean())/255, .43, .69)
    nx, ny = ((normal[uv][:,:,:2]-127.5)/127.5).transpose(2,0,1)
    # Image-space Y runs down. The tangent normal is OpenGL (+Y up).
    wood_x = np.where(cross, ny, nx)
    wood_y = np.where(cross, -nx, ny)

    # The lock and lever are painted onto the mesh. Keep their HD highlights
    # within the fitting outlines. The dark polygon below the lever is a shadow.
    lever = box(406,432,475,440,.7)
    rose = disk(476,432,16)
    lock = disk(476,498,16)
    fitting = np.maximum.reduce((lever,rose,lock))
    plate = step(y-876,.8)
    opening = box(83,891,444,957,1)
    lip = box(72,884,453,974,2)
    metal = fitting + plate
    # Satin silver finish on the hardware and painted kickplate. Preserve the
    # vent's recessed slats, with a separate nonconducting finish in the gaps.
    colour = colour*(1-plate[:,:,None])+hd[:,:,:3]*plate[:,:,None]
    colour = colour*(1-fitting[:,:,None])+np.maximum(hd[:,:,:3],105)*fitting[:,:,None]
    gloss = wood_rough*(1-metal) + .36*fitting + .51*plate + .20*opening
    edge = np.maximum(disk(476,432,16)-disk(476,432,14),lock-disk(476,498,14))
    conductive = .85*edge + .18*(fitting-edge)
    # Relief follows the joinery and measured grain only. No colour-to-height pass.
    height = .51*moulding - 1.10*panels + .48*plate - .29*lip - .68*opening
    height += .075*opening*np.sin((y-891)*2*np.pi/15.5)
    height += .67*rose + .59*lock + .48*lever
    dy, dx = np.gradient(height, 1/SCALE)
    strength = .52*(1-metal)
    n = np.dstack((strength*wood_x-dx, strength*wood_y+dy, np.ones_like(dx)))
    n /= np.linalg.norm(n,axis=2,keepdims=True)
    orm = np.dstack((np.ones_like(dx),gloss,conductive))
    return save_maps(WORK/'maps', np.dstack((colour,hd[:,:,3])), n, orm)


def bake_trim(source):
    # The header uses two full U periods and each upright uses one. Use the
    # complete length of a seamless strip and rotate the GL normal with it.
    h, w = 128*TRIM_SCALE, 256*TRIM_SCALE
    with Image.open(source) as image:
        hd = np.asarray(image.convert('RGBA').resize((w,h), Image.Resampling.BICUBIC), dtype='f')

    def strip(data):
        tile = np.rot90(data[:,704:1216], -1)
        return .5*(tile[:,::2]+tile[:,1::2])

    grain, normal, rough = (strip(channel) for channel in scan())
    # Keep the warmer HD trim stain. The two grooves and stop follow the
    # original cross section, with no highlights painted onto the bevels.
    stain = np.median(hd[160:368,:,:3],axis=(0,1))
    y = (np.arange(h, dtype='f')[:,None]+.5)/TRIM_SCALE
    def band(top,bottom,width):
        return .5*(np.tanh((y-top)/width)-np.tanh((y-bottom)/width))

    stop = band(9,33,1.3)
    rebate = band(97,101,1.2) + band(121,124,1.1)
    profile = 1 - .095*stop - .29*rebate - .09*band(101,121,1.3)
    colour = stain * profile[:,:,None] * (.28 + .72*grain/grain.mean(axis=(0,1)))
    # Broad satin response under grazing light. Keep the thin bevel explicit
    # and avoid amplifying the wood fibres on the stretched side jambs.
    dy = np.gradient(.075*stop - .14*rebate, 1/TRIM_SCALE, axis=0)
    nx, ny = ((normal[:,:,:2]-127.5)/127.5).transpose(2,0,1)
    n = np.dstack((.23*ny, dy-.23*nx, np.ones_like(nx)))
    n /= np.linalg.norm(n,axis=2,keepdims=True)
    gloss = np.clip(.67+.24*(rough-rough.mean())/255+.035*rebate,.60,.77)
    orm = np.dstack((np.ones_like(gloss), gloss, np.zeros_like(gloss)))
    return save_maps(WORK/'trim', np.dstack((colour,hd[:,:,3])), n, orm)


def save_maps(maps, base, n, orm):
    maps.mkdir(exist_ok=True)
    hashes = {}
    for channel, data in [('Base',base),('Normal',127.5*(1+n)),('ORM',255*orm)]:
        path = maps / (channel+'.png')
        Image.fromarray(np.clip(np.rint(data),0,255).astype('uint8')).save(path)
        hashes[channel] = digest(path)
    return hashes, round(float(orm[:,:,1].mean()),4)


def stage(key, fingerprint, hd_hash, dimensions, scale, revision, bake_maps, maps, install):
    asset = ASSETS/key
    variants = json.loads((asset/'variants.json').read_text())
    for entry in variants:
        mission = entry['Archive'].split('/')[2].removeprefix('level')
        source = ROOT/'artifacts/material-audit/hd'/mission/(key+'.png')
        if (entry['Source'] != fingerprint or entry['Png'] != hd_hash or digest(source) != hd_hash
                or (entry['Width'],entry['Height']) != dimensions):
            raise ValueError(f'Unexpected {key} HD artwork in mission {mission}')
    hashes, roughness = bake_maps(source)
    for entry in variants:
        entry.update(hashes, Revision=revision, MapScale=scale)
    manifest = json.dumps(variants, indent=2)+'\n'
    overlay = WORK/'overlay/openigi/materials'
    overlay.mkdir(parents=True, exist_ok=True)
    for channel in hashes:
        shutil.copyfile(maps/(channel+'.png'), overlay/f'Pbr~{key}~{fingerprint}~v{revision}~{channel}.png')
    (overlay/f'Pbr~{key}~variants.json').write_text(manifest)
    if install:
        audit = Path(__file__).with_name('clear-materials.csv')
        with audit.open(encoding='utf-8-sig', newline='') as f:
            records = list(csv.DictReader(f))
        bindings = [r for r in records if r['Key']==key]
        def identity(r):
            return r['Archive'],r['Entry'],r['Source'],r['Png']
        if sorted(map(identity,bindings)) != sorted(map(identity,variants)):
            raise ValueError('Door manifest and material audit disagree')
        for r in bindings:
            r.update(hashes, Profile=SCAN, Current=f'{key}/{fingerprint}/v{revision}',
                     LiveRevision=revision, Roughness=roughness, Status='Refined')
        folder = asset/fingerprint/f'v{revision}'
        folder.mkdir(exist_ok=True)
        for channel in hashes:
            shutil.copyfile(maps/(channel+'.png'), folder/(channel+'.png'))
        tmp = audit.with_suffix('.csv.tmp')
        with tmp.open('w', encoding='utf-8', newline='') as f:
            writer = csv.DictWriter(f, fieldnames=records[0])
            writer.writeheader()
            writer.writerows(records)
        tmp.replace(audit)
        tmp = asset/'variants.json.tmp'
        tmp.write_text(manifest)
        tmp.replace(asset/'variants.json')
    print(key, SCAN, len(variants), 'bindings, revision', revision, 'mean roughness', roughness)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--install', action='store_true', help='Select the verified door and casing for the next HD pack')
    args = parser.parse_args()
    stage(KEY, SOURCE, HD, (512,1024), SCALE, REVISION, bake, WORK/'maps', args.install)
    stage(TRIM, TRIM_SOURCE, TRIM_HD, (256,128), TRIM_SCALE, 41, bake_trim, WORK/'trim', args.install)


if __name__ == '__main__':
    main()
