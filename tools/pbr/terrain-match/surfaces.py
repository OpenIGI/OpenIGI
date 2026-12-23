"""Build the world-scale terrain library from the pinned Poly Haven scans.
Run after bake.py. One seamless surface per connected family of atlas pages.
"""
import json
from pathlib import Path
import sys
import numpy as np
from PIL import Image

from bake import audit, output, groups, library, study, sha, field, ramp, unit, byte

# Surface name, main scan, secondary scan, proportion, repetitions per 256 m.
# Preserve native footprints on soil. Keep cliff faces broad on the mountains.
recipes = {
    'powder': ('snow_02', None, 0, 128),
    'talus': ('rocks_ground_09', 'rock_face_04', .28, 84),
    'upland': ('rock_face_03', 'rocks_ground_08', .38, 92),
    'meadow': ('grass_ground', 'grass_path_3', .26, 100),
    'track': ('brown_mud', 'rock_ground', .41, 156),
    'mud': ('brown_mud_02', 'brown_mud_03', .24, 196),
    'gravel': ('rock_ground_02', 'gravel_stones', .37, 92),
    'rock': ('rock_face_04', None, 0, 128),
    'ridge': ('snow_02', 'marble_cliff_05', .21, 64),
    'frost': ('snow_02', 'rock_face_04', .19, 124),
    'cliff': ('marble_cliff_06', 'marble_cliff_05', .35, 32),
    'ice': ('snow_field_aerial', 'snow_02', .29, 12),
}
families = {
    'dry': ['powder', 'talus', 'upland', 'meadow', 'track', 'mud', 'gravel', 'rock'],
    'winter': ['powder', 'ridge', 'frost', 'powder', 'cliff', 'ice'],
}


def read_scan(name):
    def channel(key, mode='L'):
        path = audit / 'maps' / name / (key + '.jpg')
        assert sha(path) == library[name]['maps'][key]['sha256'], path
        with Image.open(path) as image:
            assert image.size == (1024, 1024)
            return np.asarray(image.convert(mode), dtype='f') / 255

    # Height ranges differ between photogrammetry sets. Bring the relief
    # onto a common scale before using it to choose the exposed texels.
    height = channel('Displacement')
    low, high = np.percentile(height, (2, 98))
    relief = unit((height - low) / max(high - low, .03))
    return np.dstack((channel('Diffuse', 'RGB'), channel('nor_gl', 'RGB'),
                      channel('AO'), channel('Rough'), relief)).astype('f')


def surface(name, folder):
    primary, secondary, fraction, cycles = recipes[name]
    data = read_scan(primary)
    if secondary:
        other = read_scan(secondary)
        if name in ('gravel', 'track', 'mud'):
            # Bring different soils into the same local palette. Avoid
            # stamping a bright island everywhere the substrate changes.
            rgb = other[:, :, :3]
            ratio = data[:, :, :3].mean((0, 1)) / rgb.mean((0, 1))
            rgb *= ratio ** .78
        rng = np.random.default_rng(int.from_bytes(name.encode(), 'little'))
        # Periodic patches keep the map tileable. Low material settles in
        # depressions while high stones project through at the transition.
        mask = field(rng, 1024, 1024, 5, 5) + .36 * field(rng, 1024, 1024, 19, 19)
        score = mask + 1.15 * (other[:, :, 8] - data[:, :, 8])
        threshold = np.quantile(score, 1 - fraction)
        w = ramp(score, threshold - .15, threshold + .15)[:, :, None].astype('f')
        data += (other - data) * w

    normal = data[:, :, 3:6] * 2 - 1
    normal /= np.maximum(.001, np.linalg.norm(normal, axis=2, keepdims=True))
    data[:, :, 3:6] = normal * .5 + .5
    spec = dict(Repeats=cycles, Sources=[s for s in (primary, secondary) if s])
    for i, key in enumerate(('Base', 'Normal', 'ARH')):
        path = folder / f'{name}-{key}.jpg'
        image = Image.fromarray(byte(data[:, :, 3*i:3*i+3] * 255))
        image.save(path, quality=94, subsampling=0)
        spec[key] = sha(path)
    return spec


def credits(folder):
    lines = [
        '# Terrain scan library', '',
        'These surfaces use [Poly Haven CC0 assets](https://polyhaven.com/en/license).',
        'Run `python tools/pbr/terrain-match/surfaces.py` from the repository root to rebuild them.',
        'The script uses the source hashes in `tools/pbr/terrain-match/sources.json`.',
        'Each surface combines diffuse, OpenGL normal, ambient occlusion, roughness and height maps.',
        'The ARH image stores the last three channels in RGB order. The manifest maps HD terrain',
        'fingerprints to surfaces and specifies how many times the near texture repeats over 256 metres.',
        '', '| Source | Artists |', '|---|---|',
    ]
    for key in sorted({s for pair in recipes.values() for s in pair[:2] if s}):
        scan = library[key]
        lines.append(f"| [{scan['name']}]({scan['url']}) | {', '.join(scan['authors'])} |")
    (folder / 'README.md').write_text('\n'.join(lines) + '\n', encoding='utf-8')


def build(folder):
    folder.mkdir(parents=True, exist_ok=True)
    surfaces = {name: surface(name, folder) for name in recipes}
    pages = {}
    for climate, names in families.items():
        for keys, name in zip(groups[climate], names, strict=True):
            for key in keys:
                pages[study(key)['Fingerprint']] = name
    assert len(pages) == 32
    credits(folder)
    (folder / 'library.json').write_text(json.dumps(dict(Surfaces=surfaces, Pages=pages), indent=2) + '\n')
    print(len(pages), 'pages', len(surfaces), 'surfaces', sum(p.stat().st_size for p in folder.glob('*.jpg')), 'bytes')


if __name__ == '__main__':
    build(Path(sys.argv[1]) if len(sys.argv) > 1 else output / 'Surfaces')
