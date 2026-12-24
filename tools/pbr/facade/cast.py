"""Shared cast cement detail. Match the HD layout and keep all four sampled channels registered."""
from pathlib import Path
import hashlib

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom

HERE = Path(__file__).parent
WALL = {
    'Diffuse': '0805d124f36cc6c8408b66e4c49b8c50',
    'nor_gl': '6f85128b9b5704228f865b090561163f',
    'Rough': '6579780dfb9a3ddf22bc883fb1af4cf4',
    'Displacement': '12943facfd8b1059dd3f8082c7157af5',
}
GRAIN = {
    'Diffuse': '005d50042c9d61cf9da9c71ce882e45f',
    'nor_gl': '924897193be071ce80c02cd58de27a08',
    'Rough': '5d973606ef2c7742c4b078683b995aae',
}


def _read(channel, grain):
    source = 'granular_concrete' if grain else 'concrete_wall_007'
    path = HERE / source / (channel + '.jpg')
    if hashlib.md5(path.read_bytes()).hexdigest() != (GRAIN if grain else WALL)[channel]:
        raise ValueError(f'Unexpected Poly Haven map: {path}')
    with Image.open(path) as im:
        assert im.size == (2048, 2048)
        return np.asarray(im.convert('RGB' if channel == 'nor_gl' else 'L'), dtype='f').copy()


def concrete(key, h, w, strength, relief=.10):
    # The cast lines already exist in IGI's formwork. On the tank they would
    # produce seven conspicuous rings per tile. Feather in nearby intact cement.
    rng = np.random.default_rng(int(key.replace('_', '')))
    count = 3 if key == '438_01_1' else h // w
    field = rng.standard_normal((7 * count, 7), dtype='f')
    mask = zoom(field, (h / len(field), w / 7), mode='grid-wrap', grid_mode=True)
    mask = .5 + .49 * np.tanh(mask * 1.85)
    offset = tuple(rng.integers(0, [h, w]))

    def sample(channel, grain=False):
        a = _read(channel, grain)
        lines = () if grain else (157, 444, 728, 1013, 1299, 1585, 1871)
        for i, center in enumerate(lines):
            y = np.arange(-33, 34)
            weight = np.clip((33 - abs(y)) / 19, 0, 1)
            weight = (weight**2 * (3 - 2*weight)).reshape((-1,) + (1,) * (a.ndim-1))
            ix = y + center
            a[ix] += weight * (a[ix + (92 if i % 2 else -94)] - a[ix])

        # Two different extraction scales and offsets. All coordinates close
        # on whole periods, including the tank's seven-unit UV discontinuity.
        def tile(repeats):
            size = w, round(h / repeats)
            im = Image.fromarray(a.astype('uint8')).resize(size, Image.Resampling.LANCZOS)
            strip = np.concatenate([np.asarray(im)] * repeats, axis=0)
            if len(strip) != h:
                strip = Image.fromarray(strip).resize((w, h), Image.Resampling.BICUBIC)
            return np.asarray(strip, dtype='f')
        a1 = np.roll(tile(count), offset, axis=(0, 1))
        a2 = np.roll(tile(count + 1), (317, 419), axis=(0, 1))
        return a1 + (a2 - a1) * (mask if a.ndim == 2 else mask[:,:,None])

    pigment = sample('Diffuse')
    # Remove the scan's colour cast and the largest stains. Retain the
    # aggregate and low-amplitude mineral clouds visible in indirect light.
    mid = gaussian_filter(pigment, 9, mode='wrap')
    aggregate = sample('Diffuse', grain=True)
    pores = aggregate - gaussian_filter(aggregate, 5, mode='wrap')
    detail = 15 * np.tanh((pigment - mid) / 27) + .54 * (mid - mid.mean()) + .76 * pores
    rough = sample('Rough')
    rough += sample('Rough', grain=True) * .85
    rough = np.clip((rough - rough.mean()) / 255, -.115, .115)
    normal = sample('nor_gl')
    slope = (normal[:,:,:2] - 127.5) / np.maximum(normal[:,:,2:3] - 127.5, 64)
    slope -= gaussian_filter(slope, (12, 12, 0), mode='wrap')
    height = gaussian_filter(sample('Displacement'), 3, mode='wrap') * (relief / 10)
    for axis, sign in ((0, 1), (1, -1)):
        slope[:,:,1-axis] += sign * .5 * (np.roll(height, -1, axis) - np.roll(height, 1, axis))
    # Keep casting scars shallow. Fine aggregate supplies most of the slope
    # at grazing angles without turning spalls into protruding rocks.
    grains = sample('nor_gl', grain=True)
    grain_slope = (grains[:,:,:2] - 127.5) / np.maximum(grains[:,:,2:3] - 127.5, 64)
    slope = strength * (.033 * np.tanh(slope / .075) + .155 * grain_slope)
    # Bound the vector length, particularly at the cylinder's sun terminator.
    limit = .046 if key == '438_01_1' else .059
    slope /= np.sqrt(1 + np.sum(slope*slope, axis=2, keepdims=True) / limit**2)
    return detail, slope, rough
