"""438_01_1, cast cement and the earlier steel alternative. See facade/README.md and tank-source/SOURCE.txt."""
import hashlib
from facade.cast import concrete as cast_concrete
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom

PROFILE = 'painted fuel tank'
CONCRETE = 'cast concrete tank'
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
    def scan(name, digest, mode):
        path = controls.parent/(name+'.jpg')
        assert hashlib.md5(path.read_bytes()).hexdigest() == digest
        with Image.open(path) as im:
            assert im.size == (1024, 1024)
            # One page covers 4.75 by 13.43 m. Repeat the seamless scan three times vertically.
            strip = Image.new(mode, (w, 3*w))
            for i in range(3):
                strip.paste(im.convert(mode), (0, i*w))
            return np.asarray(strip.resize((w, h), Image.Resampling.LANCZOS), dtype='f')
    def bell(d, radius):
        return np.exp(-np.square(d/radius))
    def unit(a):
        return np.clip(a, 0, 1)
    def byte(a):
        return np.clip(np.rint(a), 0, 255).astype('uint8')

    hd = np.asarray(Image.fromarray(base).resize((w, h), Image.Resampling.LANCZOS), dtype='f')
    # Preserve the HD paint variation, feather the two edges where U repeats around the shell.
    u = unit(np.minimum(x, w-x)/44)
    if 'Concrete roughness' in values:
        detail, slope, rough = cast_concrete('438_01_1', h, w, values['Pore strength'], values['Trowel relief'])
        # Soft mineral wash with gentle rain streaks at the rim and footing.
        # The tank UV changes direction at its cap. No painted joints or bolts.
        tone = gaussian_filter(hd[:,:,:3], (9, 7, 0), mode='wrap')
        tone = (tone - tone.mean(axis=(0,1))) * (.26 * u[:,:,None])
        rim = bell(np.minimum(y,h-y), 365)
        runoff = unit(.26+.17*noise(13, 61)+.14*noise(16, 215))
        wear = 10*rim + values['Rain wash']*42*runoff*(.28+.72*rim)
        colour = np.array([188,189,186],dtype='f') * values['Pale wash']
        hd[:,:,:3] = colour + tone + (1.24*detail - wear)[:,:,None]
        normal = np.dstack((slope, np.ones((h,w),dtype='f')))
        normal /= np.linalg.norm(normal,axis=2,keepdims=True)
        orm = np.zeros_like(normal, dtype='uint8')
        orm[:,:,0] = 255
        orm[:,:,1] = byte(255*np.clip(values['Concrete roughness']+1.24*rough+.022*rim, .64, .94))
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
