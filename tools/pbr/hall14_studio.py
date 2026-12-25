"""Make a self-contained Cycles UV study from an in-game inspection log."""
import base64
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector

tunnel = globals().get('tunnel',False)
lift = globals().get('lift',False)
fleet = globals().get('fleet')
if fleet:
    folder,view = 'lift-fleet','final-'+fleet
    title,filename,pitch,indices,count = {
        'cabin':('Service lift','ServiceLift.blend',-.18,{'550','551','554','555'},12),
        'gondola':('Cable car','Gondola.blend',-.23,{'1411'},8),
        'reactor':('Coolant drive','Coolant.blend',-.44,{'1806'},9),
    }[fleet]
elif lift:
    folder,view,title,filename,pitch = 'lift14','Lift','Passenger lift','PassengerLift.blend',.01396
elif tunnel:
    folder,view,title,filename,pitch = 'tunnel14','Tunnel','Utility tunnels','Tunnels.blend',.05585
else:
    folder,view,title,filename,pitch = 'hall14','Apron','Freight hall','FreightHall.blend',.2
work = Path(__file__).resolve().parents[2]/'artifacts'/folder
study = bpy.data.scenes.new(title if fleet else 'Mission 14 • '+title)
maps = work.parent/'elevator-lights/maps' if fleet=='cabin' else work/'maps'


def sheet(key):
    if fleet=='reactor' and key in ('401_22_1','201_10_1'):
        return work.parent/'tunnel14/maps'/key
    return maps/key


def place(data, location=(0,0,0)):
    obj = bpy.data.objects.new(data.name, data)
    study.collection.objects.link(obj)
    obj.location = location
    return obj


def finish(key):
    mat = bpy.data.materials.new('M14 • '+key)
    mat.use_nodes = True
    tree = mat.node_tree
    link = tree.links.new
    bsdf = tree.nodes.get('Principled BSDF')
    bsdf.location = (250,300)
    tree.nodes.get('Material Output').location = (600,300)

    def node(kind, x, y):
        n = tree.nodes.new('ShaderNode'+kind)
        n.location = (x,y)
        return n

    uv = node('UVMap',-1200,100)
    uv.uv_map = 'HD'
    for channel,y in [('Base',620),('ORM',260),('Normal',-100)]:
        tex = node('TexImage',-890,y)
        tex.image = bpy.data.images.load(str(sheet(key)/(channel+'.png')),check_existing=False)
        tex.image.colorspace_settings.name = 'sRGB' if channel=='Base' else 'Non-Color'
        tex.image.alpha_mode = 'CHANNEL_PACKED'
        tex.image.pack()
        link(uv.outputs[0],tex.inputs[0])
        if channel=='Base':
            link(tex.outputs[0],bsdf.inputs['Base Color'])
            if key.endswith('_argb8888'):
                link(tex.outputs['Alpha'],bsdf.inputs['Alpha'])
        elif channel=='ORM':
            split = node('SeparateColor',-480,y)
            link(tex.outputs[0],split.inputs[0])
            link(split.outputs['Green'],bsdf.inputs['Roughness'])
            link(split.outputs['Blue'],bsdf.inputs['Metallic'])
        else:
            normal = node('NormalMap',-480,y)
            normal.uv_map = 'HD'
            link(tex.outputs[0],normal.inputs['Color'])
            link(normal.outputs[0],bsdf.inputs['Normal'])
    return mat


materials = {}
parts = []
with (work/(view+'.log')).open(encoding='utf-8-sig') as log:
    for row in log:
        if 'HDMesh ' in row:
            i,key,blob = row.split('HDMesh ')[1].split()
            if fleet and i not in indices:
                continue
            if (sheet(key)/'Base.png').is_file() or ((lift or tunnel) and key=='316_04_1'):
                parts.append((i,key,blob))

c,s = np.cos(pitch),np.sin(pitch)
for index,key,blob in parts:
    x,y,z,u,v = np.frombuffer(base64.b64decode(blob),'<f4').reshape(-1,5).T
    vertices = np.stack((x,z*c-y*s,z*s+y*c),axis=1)
    if not np.all(np.isfinite(vertices)) or not np.all(np.isfinite([u,v])):
        raise ValueError(f'Bad coordinates on {index} {key}')
    if key=='316_04_1':
        fixture = bpy.data.lights.new('Tube','AREA')
        fixture.shape = 'RECTANGLE'
        fixture.size,fixture.size_y,fixture.energy = (.26,.60,82) if lift else (1.15,.16,39)
        p = vertices.mean(0)
        light = place(fixture,p-[0,0,.08])
        if not lift:
            light.rotation_euler = Vector((-np.sign(p[0]),0,-1)).to_track_quat('-Z','Y').to_euler()
        continue
    mesh = bpy.data.meshes.new(index+' • '+key)
    mesh.from_pydata(vertices.tolist(),[],np.arange(len(x)).reshape(-1,3).tolist())
    mesh.uv_layers.new(name='HD').data.foreach_set('uv',np.stack((u,1-v),axis=1).ravel())
    if key not in materials:
        materials[key] = finish(key)
    mesh.materials.append(materials[key])
    mesh.update()
    place(mesh)['HD key'] = key

if fleet:
    if len(materials)!=(count+2 if fleet=='reactor' else count):
        raise ValueError('Check the model indices and sheets in the inspector log.')
    lights = {'cabin':[(1,1,1.22,70)], 'gondola':[(0,1,.59,86)],
              'reactor':[(2,7,5,2200),(-6,11,0,1200)]}
    for x,y,z,power in lights[fleet]:
        fixture = bpy.data.lights.new('Study light','AREA')
        fixture.size,fixture.energy = (5 if fleet=='reactor' else 1.15),power
        place(fixture,(x,y,z))
elif lift:
    if len(materials)!=9:
        raise ValueError('Expected the nine lift sheets including both switch lenses.')
elif tunnel:
    if len(materials)!=7:
        raise ValueError('Expected seven tunnel sheets including the portal and grating.')
else:
    if not {'400_02_1','402_22_1','434_01_1','456_01_1','301_01_1'}<=materials.keys():
        raise ValueError('Expected the Mission 14 hall, airlock and cargo.')
    # The cartons sit behind this camera. Keep their editable nodes in the library.
    for key in ('219_01_1','219_02_1'):
        if key not in materials:
            materials[key] = finish(key)
            materials[key].use_fake_user = True
    # Broad studio light for inspecting surface response independent of game exposure.
    for loc in [(-7,12,16),(7,28,16),(8,-3,10)]:
        fixture = bpy.data.lights.new('Softbox','AREA')
        fixture.size,fixture.energy = 8,3500
        place(fixture,loc)
study.camera = place(bpy.data.cameras.new(view))
study.camera.data.lens = 17
study.camera.rotation_euler = Vector((0,c,s)).to_track_quat('-Z','Y').to_euler()
study.world = bpy.data.worlds.new('Indirect fill')
study.world.color = (.08,.08,.08)
study.render.engine = 'CYCLES'
study.cycles.samples = 8
study.cycles.use_denoising = True
study.render.resolution_x,study.render.resolution_y = 960,540
study.render.resolution_percentage = 100
study.render.filepath = str(work/((fleet or 'cycles')+'.png'))
bpy.data.libraries.write(str(work/filename), {study,*materials.values()}, fake_user=True, compress=True)
bpy.ops.render.render(scene=study.name, write_still=True)
result = dict(materials=list(materials),objects=len(study.objects),preview=study.render.filepath)
