"""438_01_1, pale enamel on welded steel. See tank-source/SOURCE.txt for detail credits."""
import hashlib
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom

PROFILE = 'painted fuel tank'
CONCRETE = 'brushed concrete tank'
SCALE = 4
controls = Path(__file__).with_name('tank-source')/'controls.json'

def matches(row):
    return (row['Key'] == row['Model'] == '438_01_1' and row['Slot'] == '1'
            and row['Png'] == '5F3CDDFEDD7EE86871E9BA8B22929CF655E5241651E90051BAFD7ACDA02519E4')

def finish(base, values):
    assert base.shape == (1024, 256, 4) and base[:,:,3].min() == 255
    h, w = 4096, 1024
    rng = np.random.default_rng(43801)
    y, x = np.ogrid[:h, :w]
    y, x = y.astype('f')+.5, x.astype('f')+.5

    def noise(rows, cols):
        return zoom(rng.standard_normal((rows, cols), dtype='f'), (h/rows, w/cols),
                    order=3, mode='grid-wrap', grid_mode=True)
    concrete = 'Concrete roughness' in values
    def scan(name, digest, mode):
        source = controls.parent/'concrete' if concrete else controls.parent
        path = source/(name+'.jpg')
        assert hashlib.md5(path.read_bytes()).hexdigest() == digest
        with Image.open(path) as im:
            assert im.size == (1024, 1024)
            # One page covers 4.75 by 13.43 m. Repeat the seamless scan three times vertically.
            strip = Image.new(mode, (w, 3*w))
            for i in range(3):
                strip.paste(im.convert(mode), (0, i*w))
            if not concrete:
                return np.asarray(strip.resize((w, h), Image.Resampling.LANCZOS), dtype='f')
            # Use identical offsets and masks in every channel. Each scale and the
            # weights wrap over the whole page, including at the mesh's seven-U jump.
            samples = []
            for count, offset in [(1, (0, 0)), (2, (579, 163)), (2, (-215, 308))]:
                a = np.asarray(strip.resize((w//count, h//count), Image.Resampling.LANCZOS), dtype='f')
                a = np.roll(a, offset, axis=(0, 1))
                samples.append(np.tile(a, (count, count)+(1,)*(a.ndim-2)))
            return sum(a*(mask[:,:,None] if a.ndim==3 else mask) for a,mask in zip(samples, weights))
    def bell(d, radius):
        return np.exp(-np.square(d/radius))
    def unit(a):
        return np.clip(a, 0, 1)
    def byte(a):
        return np.clip(np.rint(a), 0, 255).astype('uint8')

    hd = np.asarray(Image.fromarray(base).resize((w, h), Image.Resampling.LANCZOS), dtype='f')
    # Preserve the HD paint variation, feather the two edges where U repeats around the shell.
    u = unit(np.minimum(x, w-x)/44)
    if concrete:
        # Cross-fade uneven patches so no single stain prints down the barrel.
        blend = unit(.5+.32*noise(17, 5)+.1*noise(41, 12))
        coarse = unit(.27+.18*noise(12, 4))
        weights = [coarse, (1-coarse)*blend, (1-coarse)*(1-blend)]
        # A continuous field of fine pores over broad trowel marks. The displacement
        # scan drives only the long slopes, leaving the high frequencies to nor_gl.
        rgb = scan('Diffuse', 'a8dcaf190900eff56de4571eef76cb7d', 'RGB')
        relief = scan('Displacement', '36e5df76221ca74609692dfaa683231c', 'L')
        normal = scan('nor_gl', '83544a8457287355d3c854791b7e7915', 'RGB')
        rough = scan('Rough', 'c77b5b219f98aa5e458d183c9700fde2', 'L')
        # Preserve the hue of the HD coating. Suppress the scan's repeated brown
        # stains while keeping individual stones visible on both sides of the tank.
        wash = values['Pale wash']
        tint = 193 + .38*gaussian_filter(hd[:,:,:3]-193, (16,12,0), mode='wrap')
        pigment = wash*tint + (1-wash)*rgb
        grain = rgb[:,:,1]
        micro = grain-gaussian_filter(grain, 14, mode='wrap')
        pigment += (29*np.tanh(micro/23)+.31*(grain-105))[:,:,None]
        # Continuous cement wash. No explicit course or plate lines in any channel.
        dirt = unit(.22+.24*noise(17, 256)+.19*noise(11, 55))
        rim = bell(np.minimum(y,h-y), 405)
        washout = dirt*(.24+.76*rim)*values['Rain wash']
        footing = rim*unit(.58+.12*noise(23, 36))
        variation = (2.4*noise(16, 11) + 1.55*noise(14, 215) - 41*washout - 18*footing)
        hd[:,:,:3] = pigment + variation[:,:,None]
        height = (gaussian_filter(relief, 5, mode='wrap')-128)/32*values['Trowel relief']
        dy, dx = [(.5*np.roll(height,-1,i)-.5*np.roll(height,1,i)) for i in (0,1)]
        xy = normal[:,:,:2]-128
        xy -= .65*gaussian_filter(xy, (4,4,0), mode='wrap')
        xy *= values['Pore strength']/127.5
        xy[:,:,0] -= dx
        xy[:,:,1] += dy
        # Limit the steepest pore slopes so they cannot recreate the broken terminator.
        xy *= (.105/np.sqrt(.105**2+np.sum(xy*xy, axis=2, keepdims=True)))
        normal[:,:,:2] = xy
        normal[:,:,2] = np.sqrt(1-np.sum(xy*xy, axis=2))
        orm = np.zeros_like(normal, dtype='uint8')
        orm[:,:,0] = 255
        orm[:,:,1] = byte(255*np.clip(values['Concrete roughness']+(rough-213)/178
                                      +.05*footing, .57, .95))
        return byte(hd), byte(127.5*(1+normal)), orm

    pigment = (hd[:,:,:3]-193)*(.48*u[:,:,None]) + 193*values['Paint retention']
    scan_rgb = scan('Diffuse', '476bff9959bc727bd4b83c0a9ac4aeaa', 'RGB')
    oxide = unit((scan_rgb[:,:,0]-scan_rgb[:,:,2]-24)/105)
    grain = scan_rgb[:,:,1] - gaussian_filter(scan_rgb[:,:,1], 3, mode='wrap')
    flecks = noise(1320, 425)
    trails = noise(23, 315)
    patina = noise(29, 22)
    # Six courses with staggered butt welds. Eave at V=.031728, skirt at V=.9995.
    joints = np.array([161, 804, 1458, 2112, 2766, 3420, 4068], dtype='f')
    course = np.searchsorted(joints[1:-1], y)
    joint_x = np.array([214, 761, 274, 726, 186, 680], dtype='f')[course]
    vertical = np.abs((x-joint_x+512)%1024-512)*1.45
    horiz = np.min(abs(y-joints), axis=1, keepdims=True)
    d = np.minimum(horiz, vertical)+.22*flecks
    bead = bell(d, 2.45)
    toe = bell(d-3.5, 1.24)
    lip = unit((161-y)/3)+unit((y-4068)/3)
    drip = unit(.37*trails+.20*patina+.15)*np.exp(-np.maximum(y-joints[course], 0)/187)
    grime = unit((y-3740)/350+.06*patina)
    wear = unit(oxide*.86+.22*flecks+.16*patina-.44)
    rust = values['Oxide coverage']*unit(wear*(.43+2.35*bell(d, 15)+drip+grime)+.43*drip)
    variation = (.18*grain + 1.45*flecks + 2.3*patina + 1.8*trails - 7*oxide
                 - values['Rain wash']*72*drip - 22*lip - 27*grime - 21*toe - 8*bead - 7*bell(d, 10))
    pigment += variation[:,:,None]
    pigment += (scan_rgb*.60-pigment)*rust[:,:,None]
    hd[:,:,:3] = pigment

    # Authored crown and small scan normals only. Keep the coating and oxide dielectric.
    height = values['Weld crown']*(bead-.19*toe+.1*lip)
    dy, dx = np.gradient(height)
    detail = scan('nor_gl', '8d6dc7e26f2708ec59e2a739711c612b', 'RGB')/127.5-1
    n = np.ones_like(detail)
    n[:,:,0] = -dx + detail[:,:,0]*values['Pit strength']
    n[:,:,1] =  dy + detail[:,:,1]*values['Pit strength']
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    orm = np.zeros_like(n, dtype='uint8')
    orm[:,:,0] = 255
    rough = scan('Rough', '75551ad404e29489f9b75876da95a13a', 'L')/255
    orm[:,:,1] = byte(255*np.clip(values['Enamel roughness']+.28*(rough-rough.mean())
                                  +.24*rust+.055*grime+.032*toe-.06*bead, .49, .85))
    return byte(hd), byte(127.5*(1+n)), orm
