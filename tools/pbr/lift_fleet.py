"""Mission 11/12 gondolas and Mission 14 twin coolant platforms. Run after elevator.py and lift14.py."""
import argparse
import csv
import hashlib
import json
from pathlib import Path
import shutil
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

from hall14 import HERE, ROOT, ASSETS, PAINT, SCANS, measured, export_maps, digest
from tunnel14 import ZINC, INPUTS
from elevator import INPUTS as CAB, ARCHIVES, REVISION

WORK = ROOT/'artifacts/lift-fleet'
CARS = {
    '426_01_1':'signal red enamel', '426_02_1':'roller housing',
    '409_19_1':'gondola lining', '409_13_1':'window gaskets',
    '200_04_1':'tread plate', '401_20_1':'roof and sill',
    '401_22_1':'hanger straps', '201_10_1':'hanger frame',
}
PLATFORMS = {
    '200_01_1':'guide steel', '611_09_1':'ribbed deck',
    '615_02_1':'access panels', '615_06_1':'cooling slots',
    '615_07_1':'drive ring', '125_06_1':'recess',
    '433_02_1':'hazard drum', '433_10_1':'warning plate', '233_01_1':'red strip',
}


def bake(key, source, size):
    with Image.open(source) as im:
        hd = np.array(im.convert('RGBA').resize(size,Image.Resampling.LANCZOS),dtype='f')
    rgb = hd[:,:,:3]
    w,h = size
    y,x = (np.indices((h,w),dtype='f')+.5)
    u,v = x/w,y/h
    paint = key in ('426_01_1','409_19_1','433_02_1','615_02_1','201_10_1','433_10_1')
    fine,mid,var,n = measured(PAINT if paint else ZINC,size)
    grain = 5*fine+2.6*mid
    rough = .49+.04*var
    relief = np.zeros_like(u)
    metal = np.zeros_like(u)
    n *= .24

    def colour(tint,detail=grain):
        return np.asarray(tint,dtype='f')+detail[:,:,None]

    def groove(d,width):
        return np.exp(-(d/width)**2)

    def wrap(a):
        return abs((a+.5)%1-.5)

    def band(a,b):
        return (v>=a)&(v<b)

    if key=='409_19_1':
        # The 4x office sheet spans one full wall height. The window cutouts
        # end at V=.57. Run the belt rail and stripe continuously below them.
        joint = groove(wrap(u)*w,2.4)
        rail = band(.601,.626)
        base = band(.95,1)
        pin = band(.633,.645)
        rgb[:] = colour([166,179,192])
        rgb[v>=.6] = colour([61,84,105])[v>=.6]
        rgb[rail|base] = colour([104,125,140])[rail|base]
        rgb[pin] = colour([223,152,52])[pin]
        lines = sum(groove((v-t)*h,2.4) for t in (.601,.626,.95,.975))
        rgb -= (47*joint+28*lines)[:,:,None]
        metal[rail|base] = .64
        rough[rail|base] -= .11
        relief = -.39*joint-.29*lines
    elif key=='426_01_1':
        # Keep the original red livery, broken by a white visibility stripe.
        edge = groove(wrap(u)*w,1)
        rgb[:] = colour([161,40,37])
        rgb[v>.68] = colour([124,34,32])[v>.68]
        rgb[band(.648,.675)] = colour([214,219,218])[band(.648,.675)]
        rgb[band(.683,.69)] = colour([221,144,43])[band(.683,.69)]
        rgb[v>.94] = colour([53,67,81])[v>.94]
        rgb -= (27*edge)[:,:,None]
        relief = -.16*edge-.14*groove(y-.94*h,1)
        rough -= .065
    elif key=='200_04_1':
        # Eight alternating ribs per period, made from rounded capsule profiles.
        a,b = (u+v)*4,(u-v)*4
        def rib(i,j):
            d = np.hypot(np.maximum(0,wrap(i)-.275),wrap(j))
            return .5+.5*np.tanh((.065-d)/.028)
        tread = rib(a,b)+rib(b+.5,a+.5)
        rgb[:] = colour([70,84,99],grain+26*tread)
        rough += .072-.143*tread
        metal[:] = .35+.31*tread
        relief = .32*tread
    elif key in ('401_20_1','401_22_1','201_10_1','200_01_1','409_13_1','426_02_1'):
        tint = {'401_20_1':[83,104,121],'401_22_1':[103,117,129],
                '201_10_1':[51,70,89],'200_01_1':[131,149,162],
                '409_13_1':[49,61,73],'426_02_1':[97,116,132]}[key]
        brush = gaussian_filter(fine,(.4,4),mode='wrap')
        grain += 14*brush
        metal[:] = .0 if paint else .61
        rough -= .02 if paint else .08
        keep = np.zeros_like(u,dtype=bool)
        if key=='401_22_1':
            keep = np.hypot(x-64,y-262)<39
            relief += .27*keep
        elif key=='409_13_1':
            grain[band(.38,.62)] -= 24
            metal[band(.38,.62)] = 0
            relief -= .25*groove(y-32,6)
        elif key=='426_02_1':
            keep = (x>14)&(x<115)&band(.10,.88)
            relief -= .33*keep
        rgb[~keep] = colour(tint)[~keep]
    elif key=='433_02_1':
        # Separate the painted bands from the shell and its centre seam.
        keep = band(.174,.27)|band(.798,.897)
        seam = groove(x-236,1.7)
        rgb[~keep] = colour([54,108,124],grain-39*seam)[~keep]
        rgb[keep] = .62*rgb[keep]+.38*np.where((rgb[:,:,0][keep]>110)[:,None],
                                              [238,180,43],[32,37,43])
        relief = -.32*seam+.15*keep
        rough[keep] += .085
    elif key=='611_09_1':
        # The original slats have a black baked highlight falloff.
        edge = groove(wrap((x-3)/64)*64,3.8)
        bolt = np.hypot(wrap((x-32)/64)*64,y-29)<9
        rgb[~bolt] = colour([106,127,144],grain-71*edge)[~bolt]
        metal[:] = .44
        metal[bolt] = .72
        rough -= .04
        relief = -.54*edge+.36*bolt
    elif key in ('615_02_1','615_06_1','615_07_1','125_06_1'):
        # Keep lettering, vent slots and the circular inspection openings.
        if key=='615_02_1':
            marking = (x>244)&(x<385)&band(.56,.64)
            panel = (x>15)&(x<497)&band(.12,.98)&~marking
            rgb[panel] = .55*rgb[panel]+.45*colour([107,138,158])[panel]
            relief = -.23*groove(x-231,1.4)
        else:
            rgb[:] = rgb*[.72,.80,.85]+colour([12,18,23])
            metal[:] = .48
            if key=='615_06_1':
                relief = -.45*band(.32,.85)
                metal[band(.32,.85)] = .14
            elif key=='125_06_1':
                relief = -.38*groove(np.hypot(x-64,y-64),48)
    elif key in ('433_10_1','233_01_1'):
        # Printed trefoil and translucent red insert. No extra light sources.
        rgb[:] += (grain*.4)[:,:,None]
        if key=='233_01_1':
            rough -= .18
            relief = .3*groove(y-29,9)
        else:
            rgb[:] = np.clip((rgb-75)*1.12+75,0,255)
        n *= .35
    else:
        raise ValueError(key)
    return export_maps(WORK,key,hd,n,relief,rough,metal)[0]


def missions(key):
    return (11,12) if key in CARS else (14,)


def slots(key):
    prefix = '426_02_' if key in CARS else '433_06_'
    with (HERE/'igi1-hd.csv').open(encoding='utf-8-sig') as file:
        pairs = {s for r in csv.DictReader(file) if r['Key']==key for s in r['Models'].split(',') if s.startswith(prefix)}
    result = {}
    for pair in sorted(pairs):
        model,slot = pair.split('/')
        result.setdefault(model,[]).append(int(slot))
    if prefix+'1' not in result:
        raise ValueError(f'No inspector slot for {key}')
    return result


def build(install):
    for scan,checks in ((PAINT,SCANS[PAINT]),(ZINC,INPUTS[ZINC])):
        for tag,expected in zip(('Diffuse','nor_gl','Rough'),checks,strict=True):
            if hashlib.md5((ROOT/'artifacts'/scan/(tag+'.jpg')).read_bytes()).hexdigest()!=expected:
                raise ValueError(f'Changed scan {scan}/{tag}')
    work = WORK/'input'
    (work/'Ground/Surfaces').mkdir(parents=True,exist_ok=True)
    (work/'Ground/Surfaces/library.json').write_text('{"Surfaces":{},"Pages":{}}')
    (work/'Ground/Surfaces/README.md').write_text('Empty preview. Mount Pbr and Vehicles only.')
    updates = {}
    for key,part in {**CARS,**PLATFORMS,**dict.fromkeys(CAB['hd'])}.items():
        manifest = ASSETS/key/'variants.json'
        variants = json.loads(manifest.read_text())
        folder = work/'Pbr'/key
        folder.mkdir(parents=True,exist_ok=True)
        for item in variants:
            sub = Path(item['Source'])
            if item.get('Revision'):
                sub /= f"v{item['Revision']}"
            shutil.copytree(ASSETS/key/sub,folder/sub,dirs_exist_ok=True)
        if part is None:
            if {v['Archive'] for v in variants if v.get('Revision')==REVISION}!=set(ARCHIVES):
                raise ValueError(f'Run elevator.py --install first for {key}')
        else:
            binding = None
            for mission in missions(key):
                archive = f'missions/location0/level{mission}/textures/level{mission}.res'
                v, = [v for v in variants if v['Archive']==archive]
                source = ROOT/f'artifacts/material-audit/hd/{mission}/{key}.png'
                scale = v.get('MapScale',1)
                with Image.open(source) as image:
                    if digest(source)!=v['Png'] or image.size!=(v['Width'],v['Height']):
                        raise ValueError(f'Wrong artwork {source}')
                spec = dict(Source=v['Source'],Png=v['Png'],PriorBase=v['Base'],
                            Width=v['Width']*scale,Height=v['Height']*scale,Part=part,Bindings=slots(key))
                if binding and spec!=binding:
                    raise ValueError(f'Incompatible shared sheet {key}')
                binding = spec
                v['ModelFinish'] = True
            spec.update(bake(key,source,(spec['Width'],spec['Height'])))
            destination = work/'Vehicles'/('Model_'+key)
            shutil.copytree(WORK/'maps'/key,destination/spec['Source'],dirs_exist_ok=True)
            (destination/'finish.json').write_text(json.dumps(spec,indent=2)+'\n')
            updates[manifest] = destination
            print(key,part,spec['Bindings'],flush=True)
        (folder/'variants.json').write_text(json.dumps(variants,indent=2)+'\n')
    if install:
        for path,finish in updates.items():
            shutil.copytree(finish,ASSETS.parent/'Vehicles'/finish.name,dirs_exist_ok=True)
            tmp = path.with_suffix('.json.tmp')
            shutil.copyfile(work/'Pbr'/path.parent.name/path.name,tmp)
            tmp.replace(path)


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--install',action='store_true')
    build(parser.parse_args().install)
