"""Compile the offline comparison and validate each HD, Poly Haven and terrain routing reference."""
import csv
import hashlib
import json
import shutil
import sys
import subprocess
from collections import Counter, defaultdict
from pathlib import Path
from PIL import Image

here = Path(__file__).resolve().parent
repo = here.parents[2]
audit = repo/'artifacts/material-audit'
out = repo/'artifacts/terrain-match'
channels = ('Diffuse', 'nor_gl', 'Rough', 'AO', 'Displacement')
lock = here/'sources.json'


def read(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f))


def write(path, data):
    with path.open('w', encoding='utf-8-sig', newline='') as f:
        writer = csv.DictWriter(f, fieldnames=data[0])
        writer.writeheader()
        writer.writerows(data)


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def collect(source, ids):
    catalogue = json.loads((source/'textures.json').read_text(encoding='utf-8'))
    assets = {}
    for key in ids:
        meta = catalogue[key]
        files = json.loads((source/(key+'.json')).read_text(encoding='utf-8'))
        assets[key] = dict(name=meta['name'], authors=list(meta['authors']),
                           metres=[round(x/1000, 3) for x in meta['dimensions']],
                           url='https://polyhaven.com/a/'+key, license='https://polyhaven.com/en/license',
                           api='https://api.polyhaven.com/files/'+key, maps={})
        for ch in channels:
            data = files[ch]['1k']['jpg']
            path = source/f'{key}-{ch}.jpg'
            assert path.stat().st_size == data['size'] and hashlib.md5(path.read_bytes()).hexdigest() == data['md5']
            assets[key]['maps'][ch] = dict(**data, sha256=sha(path), png2k=files[ch]['2k']['png']['url'])
    lock.write_text(json.dumps(assets, indent=2, ensure_ascii=False)+'\n', encoding='utf-8')


def maps(ids, source):
    if source:
        collect(source, ids)
    assets = json.loads(lock.read_text(encoding='utf-8'))
    assert sorted(assets) == ids
    records = []
    for key, asset in assets.items():
        folder = out/'maps'/key
        folder.mkdir(exist_ok=True, parents=True)
        for ch in channels:
            meta = asset['maps'][ch]
            target = folder/(ch+'.jpg')
            if source:
                shutil.copyfile(source/f'{key}-{ch}.jpg', target)
            if not target.exists() and '--fetch' in sys.argv:
                assert meta['url'].startswith('https://dl.polyhaven.org/file/ph-assets/Textures/')
                subprocess.run(['curl.exe', '-fsSL', '--retry', '2', '-A', 'OpenIGI/1.0 (local terrain material study)',
                                meta['url'], '-o', str(target)], check=True)
            assert sha(target) == meta['sha256'] and target.stat().st_size == meta['size'], target
            with Image.open(target) as im:
                im.load()
                assert im.size == (1024, 1024) and im.format == 'JPEG'
            records.append(dict(Asset=key, Name=asset['name'], Authors=', '.join(asset['authors']),
                                Channel=ch, Space='sRGB' if ch=='Diffuse' else 'Non-Color',
                                WidthMetres=asset['metres'][0], HeightMetres=asset['metres'][1],
                                License='CC0', Page=asset['url'], Local=target.relative_to(out).as_posix(),
                                JPG1K=meta['url'], PNG2K=meta['png2k'], SHA256=meta['sha256'], MD5=meta['md5']))
    write(out/'maps.csv', records)
    return assets


def routes(terrain):
    # Mirror TerrainChunkMesh.Project's modulo for the four 12-image atlases.
    uses = defaultdict(set)
    table = []
    missions = json.loads((out/'routing.json').read_text(encoding='utf-8-sig'))
    assert [m['mission'] for m in missions] == list(range(1,15))
    for mission in missions:
        m = mission['mission']
        length = sum(r['Packs']==str(m) for r in terrain)
        grids = {g['id']:g['tiles'] for g in mission['grids']}
        for material in mission['materials']:
            index = material['id']
            bands = defaultdict(list)
            for band in material['bands']:
                if band['enabled']:
                    for layer in (0,1):
                        bands[band['map'+str(layer)],layer,band['scale'+str(layer)]].append(band['band'])
            for (grid, layer, scale), levels in sorted(bands.items()):
                raw = sorted(set(grids[grid]))
                assert len(grids[grid]) == 64
                keys = [f'M{m}.{tile%length}' for tile in raw]
                for tile, key in zip(raw, keys):
                    uses[key].add((index, grid, tile))
                table.append(dict(Mission=m, State='Inactive' if m==14 else 'Active', Material=index,
                                  TileMap=grid, Pass='Detail' if layer else 'Base', Scale=scale,
                                  Bands=' '.join(map(str,levels)), Raw=' '.join(map(str,raw)),
                                  Resolved=' '.join(keys)))
    write(out/'material-routes.csv', table)
    return uses


def main():
    choices = read(here/'selections.csv')
    ids = sorted({c[k] for c in choices for k in ('Primary','Secondary') if c[k]})
    source = Path(sys.argv[2]) if sys.argv[1:2]==['--import'] else None
    assets = maps(ids, source)
    hd = read(here.parent/'igi1-hd.csv')
    current = {(r['Key'],r['Png']):r for r in read(repo/'artifacts/pbr-audit/current.csv')}
    live = defaultdict(list)
    for r in read(here.parent/'clear-materials.csv'):
        live[r['Key'],r['Png']].append(r)
    terrain = [r for r in hd if r['Key'].startswith('M')]
    uses = routes(terrain)
    rows, groups = [], []
    for study in choices:
        example, = [r for r in hd if r['Key']==study['Study'] and r['Hash'].startswith(study['HDPrefix'])]
        is_tile = example in terrain
        related = [r for r in terrain if r['Hash']==example['Hash']] if is_tile else [example]
        group = dict(study, name=example['Guess'], hash=example['Hash'], kind='Terrain' if is_tile else 'World',
                     image='../material-audit/'+example['Image'], size=example['Width']+' × '+example['Height'],
                     entries=[])
        for r in related:
            key, digest = r['Key'], r['Hash']
            entry = current[key,digest]
            assert entry['State']=='verified' and sha(audit/r['Image'])==digest, key
            bindings = live[key,digest]
            route = sorted(uses[key])
            if is_tile:
                assert entry['BGRA']==r['Pixels']
                assert bool(bindings)==(r['Packs']!='14')
                if bindings:
                    assert route and len(bindings)==1 and bindings[0]['Source']==r['Pixels']
            state = ('Excluded' if not study['Primary'] else
                     'Active' if bindings else 'Inactive' if is_tile else 'Unbound')
            assert (study['Fit']=='Skip') == (state=='Excluded')
            materials = sorted({mat for mat,g,t in route})
            grids = sorted({g for mat,g,t in route})
            raw = sorted({t for mat,g,t in route})
            missions = [int(x) for x in r['Packs'].split(',') if x.isdigit()]
            group['entries'].append(dict(key=key, missions=missions, state=state,
                                         mats=materials, grids=grids, raw=raw, image='../material-audit/'+r['Image']))
            rows.append(dict(Key=key, Name=r['Guess'], Kind=group['kind'], State=state, Packs=r['Packs'],
                             Material=' '.join(map(str,materials)), TileMap=' '.join(map(str,grids)),
                             RawIndices=' '.join(map(str,raw)), HD=r['Image'], HD_SHA256=digest,
                             Fingerprint=entry['BGRA' if is_tile else 'Source'], Archive=entry['Archive'],
                             Entry=entry['Entry'], BoundArchives=' | '.join(b['Archive'] for b in bindings),
                             Inspector=r['Inspector'], Models=r['Models'], Family=study['Family'],
                             Study=study['Study'], Primary=study['Primary'], Secondary=study['Secondary'],
                             PrimaryURL=assets.get(study['Primary'],{}).get('url',''),
                             SecondaryURL=assets.get(study['Secondary'],{}).get('url',''),
                             Fit=study['Fit'], Notes=study['Notes']))
        groups.append(group)
    atlas = [r for r in rows if r['Kind']=='Terrain']
    assert len(terrain)==len(atlas)==len({r['Key'] for r in atlas})==228
    assert {r['Key'] for r in terrain}=={r['Key'] for r in atlas}
    assert Counter(r['State'] for r in atlas)=={'Active':210,'Inactive':16,'Excluded':2}
    assert len(set((r['Key'],r['HD_SHA256']) for r in rows))==len(rows)
    write(out/'matches.csv',rows)
    matrices = {str(m['mission']):{str(grid['id']):grid['tiles'] for grid in m['grids']}
                for m in json.loads((out/'routing.json').read_text(encoding='utf-8-sig'))}
    payload = json.dumps(dict(groups=groups,assets=assets,matrices=matrices),ensure_ascii=False,separators=(',',':'))
    template = (here/'viewer.html').read_text(encoding='utf-8')
    (out/'index.html').write_text(template.replace('/*DATA*/',payload),encoding='utf-8')
    print(len(groups),'studies,',len(assets),'scans,',len(assets)*len(channels),'verified maps')
    print(Counter((r['Kind'],r['State']) for r in rows))
    print(sum(meta['size'] for a in assets.values() for meta in a['maps'].values()),'bytes')

if __name__=='__main__':
    main()
