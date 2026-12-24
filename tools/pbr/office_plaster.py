"""Bake and stage the two-tone 409_19_1 finish. See PACKAGING.md for inputs."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import shutil

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / 'artifacts/office-plaster'
KEY = '409_19_1'
ASSET = ROOT / 'apps/OpenIGI.Composition/Assets/Pbr' / KEY
HD = '75407868A38F95B8889F1BD8933450B96A7A6C9B1C1F47F574A834A0FB861A68'
SOURCE = 'DD69804CF092A7E9E2FF1871B22BDC0ABE127D77739B61D2CD3BE7C1F13E8AD2'
SCANS = {
    'white_stucco': ('9f8369b068a4fee870f4f2f19a6cb66f', 'aded1a765eca8ced74d4b8d1b6367818', 'bc891db382a77a74c17d81dfa6c9af73'),
    'white_plaster_02': ('35f9c96c16aa0d934da7884b232f6d07', 'a9fa643c4a200686ad89598b545b2adc', '47f989e9fd3e69e667244ff4b9f406f8'),
}
SCALE = 4
W, H = 256 * SCALE, 512 * SCALE


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def scan(name):
    # One U period measures 1.04 m on the office mesh. V covers the 3.07 m storey.
    # Keep the three scan channels registered. Only U wraps across adjacent panels.
    for channel, md5 in zip(('Diffuse', 'nor_gl', 'Rough'), SCANS[name]):
        path = WORK / name / (channel + '.jpg')
        if hashlib.md5(path.read_bytes()).hexdigest() != md5:
            raise ValueError(f'Unexpected scan {path}')
        with Image.open(path) as image:
            if name == 'white_stucco':
                # The Poly Haven tile spans 1.998 m. At the office UV density a
                # full scan spans nearly two panels. Join opposite strips inside
                # the scan so the U boundary itself runs through adjacent texels.
                scan_w = round(W * 1.998 / 1.03845)
                scan_h = round(H * 1.998 / 3.06879)
                src = np.asarray(image.convert('L' if channel == 'Rough' else 'RGB')
                                 .resize((scan_w, scan_h), Image.Resampling.LANCZOS), dtype='f')
                x = np.arange(W)
                u = x + scan_w//2 - W
                fade = np.clip((x - W//2 + 72) / 144, 0, 1)
                fade = (fade**2 * (3 - 2*fade)).astype('f')
                if src.ndim == 3:
                    fade = fade[:,None]
                tile = (1-fade)*src[:,(u+W)%scan_w] + fade*src[:,u%scan_w]
                yield tile[np.arange(H) % scan_h]
                continue
            image = image.convert('RGB' if channel == 'nor_gl' else 'L')
            tile = np.asarray(image.resize((W, round(H / 3)), Image.Resampling.LANCZOS), dtype='f')
        # Offset each repeat over a short feather to avoid vertical stacks of identical flecks.
        n = len(tile)
        strip = np.tile(tile, (4, 1) if tile.ndim == 2 else (4, 1, 1))[:H].copy()
        for i, shift in enumerate((317, 689), 1):
            begin = i*n - 64
            weight = np.clip(np.arange(H-begin, dtype='f') / 128, 0, 1)
            weight = (weight**2 * (3 - 2*weight)).reshape((-1,) + (1,)*(tile.ndim-1))
            strip[begin:] += weight * (np.roll(strip[begin:], shift, axis=1) - strip[begin:])
        yield strip


def bake(name, source):
    diffuse, normal, rough = scan(name)
    with Image.open(source) as image:
        image = image.convert('RGBA')
        # Resize inside each paint region so teal never bleeds into the plaster or trim.
        hd = np.concatenate([np.asarray(image.crop((0, a, 256, b)).resize(
            (W, (b-a)*SCALE), Image.Resampling.BICUBIC), dtype='f')
            for a,b in ((0,16),(16,308),(308,496),(496,512))])
    y = (np.arange(H, dtype='f')[:, None] + .5) / SCALE
    paint = (y >= 16) & (y < 496)
    lower = y >= 308
    rgb = hd[:, :, :3]
    xy = normal[:, :, :2] - 127.5
    if name == 'white_stucco':
        # Repaint the measured surface. Only the two colour swatches and wood
        # rails come from HD. No legacy wall pixels remain under the plaster.
        neutral = diffuse / diffuse.mean(axis=(0,1), dtype='d').astype('f')
        for top, end in ((16,308),(308,496)):
            rows = slice(top*SCALE, end*SCALE)
            tint = rgb[rows].mean(axis=(0,1), dtype='d')
            rgb[rows] = tint * neutral[rows]
        # Respect the encoded tangent normal and measured roughness variation.
        # The lower enamel coat fills some of the pores and has a broader sheen.
        xy *= (paint * np.where(lower,.78,1.0))[:,:,None]
        paint_roughness = np.where(lower,.605,.81) + (rough - rough.mean())/255
    else:
        # Preserve the alternate plaster study for comparisons.
        grain = diffuse - gaussian_filter(diffuse, 5, mode='wrap')
        grain = np.tanh(grain / max(1., 1.9*grain.std()))
        rgb *= (1 + paint * grain * np.where(lower, .013, .018))[:, :, None]
        xy -= gaussian_filter(xy, (6,6,0), mode='wrap')
        xy *= np.minimum(1, np.where(lower, 1.35, 2.15) / max(float(xy.std()), .01))[:, :, None]
        xy = 7*np.tanh(xy/7) * paint[:, :, None]
        variation = np.tanh((rough-np.median(rough)) / max(2.,2*rough.std()))
        paint_roughness = np.where(lower,.69,.815)+.029*variation
    # Hand-shaped bevel on the wood, with no relief along the colour change.
    bead = np.exp(-((y-5)/1.4)**2) + np.exp(-((y-507)/1.6)**2)
    rail = np.tanh((16-y)*1.25) + np.tanh((y-496)*1.25)
    xy[:, :, 1] += 127.5 * np.gradient(.26*rail + .19*bead, 1/SCALE, axis=0)
    normal = np.dstack((127.5+xy,127.5+np.sqrt(np.maximum(0,127.5**2 - (xy*xy).sum(axis=2)))))
    finish = np.where(paint, paint_roughness, .48-.035*bead)
    orm = np.zeros_like(normal)
    orm[:,:,0] = 255
    orm[:,:,1] = 255*finish
    folder = WORK / name / 'maps'
    folder.mkdir(exist_ok=True)
    hashes = {}
    for channel,data in [('Base', hd), ('Normal', normal), ('ORM', orm)]:
        path = folder / (channel+'.png')
        Image.fromarray(np.clip(np.rint(data),0,255).astype('uint8')).save(path)
        hashes[channel] = digest(path)
    return hashes


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('scan', choices=SCANS)
    parser.add_argument('--install', action='store_true', help='Select this revision for the next HD pack build')
    args = parser.parse_args()
    variants = json.loads((ASSET/'variants.json').read_text())
    for entry in variants:
        mission = entry['Archive'].split('/')[2].removeprefix('level')
        source = ROOT / 'artifacts/material-audit/hd' / mission / (KEY+'.png')
        if (entry['Source'] != SOURCE or entry['Png'] != HD or digest(source) != HD
                or (entry['Width'],entry['Height']) != (256,512)):
            raise ValueError(f'Unexpected HD artwork for {mission}')
    hashes = bake(args.scan, source)
    revision = 39 if args.scan == 'white_stucco' else 38
    overlay = WORK / args.scan / 'overlay/openigi/materials'
    overlay.mkdir(parents=True, exist_ok=True)
    for entry in variants:
        entry.update(hashes, Revision=revision, MapScale=SCALE)
    manifest = json.dumps(variants, indent=2)+'\n'
    if args.install:
        audit = Path(__file__).with_name('clear-materials.csv')
        with audit.open(encoding='utf-8-sig', newline='') as source_file:
            records = list(csv.DictReader(source_file))
        bindings = [r for r in records if r['Key'] == KEY]
        if sorted((r['Archive'],r['Entry'],r['Source'],r['Png']) for r in bindings) != sorted(
                (v['Archive'],v['Entry'],v['Source'],v['Png']) for v in variants):
            raise ValueError('Reconcile clear-materials.csv with the wall manifest before selecting a finish.')
        with Image.open(WORK / args.scan / 'maps/ORM.png') as orm:
            mean = round(float(np.asarray(orm)[:,:,1].mean()/255), 4)
        for r in bindings:
            r.update(hashes, Profile=args.scan, Current=f'{KEY}/{SOURCE}/v{revision}',
                     LiveRevision=revision, Roughness=mean, Status='Refined')
    for channel in hashes:
        filename = channel+'.png'
        path = WORK / args.scan / 'maps' / filename
        shutil.copyfile(path, overlay/f'Pbr~{KEY}~{SOURCE}~v{revision}~{filename}')
        if args.install:
            folder = ASSET/SOURCE/f'v{revision}'
            folder.mkdir(exist_ok=True)
            shutil.copyfile(path, folder/filename)
    (overlay/f'Pbr~{KEY}~variants.json').write_text(manifest)
    if args.install:
        tmp = ASSET/'variants.json.tmp'
        tmp.write_text(manifest)
        tmp.replace(ASSET/'variants.json')
        tmp = audit.with_suffix('.csv.tmp')
        with tmp.open('w', encoding='utf-8', newline='') as target:
            writer = csv.DictWriter(target, fieldnames=records[0])
            writer.writeheader()
            writer.writerows(records)
        tmp.replace(audit)
    print(args.scan, 'revision', revision, len(variants), 'HD bindings', W, H)


if __name__ == '__main__':
    main()
