"""Run via Blender MCP after the inspection in PACKAGING.md."""
import base64
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector

work = Path(__file__).resolve().parents[2]/'artifacts/room14'
study = bpy.data.scenes.new('Mission 14 • Divider room')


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
        tex.image = bpy.data.images.load(str(work/'maps'/key/(channel+'.png')),check_existing=False)
        tex.image.colorspace_settings.name = 'sRGB' if channel=='Base' else 'Non-Color'
        tex.image.alpha_mode = 'CHANNEL_PACKED'
        tex.image.pack()
        link(uv.outputs[0],tex.inputs[0])
        if channel=='Base':
            link(tex.outputs[0],bsdf.inputs['Base Color'])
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
lights = 0
c,s = np.cos(-.13614),np.sin(-.13614)
parts = {}
with (work/'room.log').open(encoding='utf-8-sig') as log:
    for row in log:
        if 'HDMesh ' in row:
            i,key,blob = row.split('HDMesh ')[1].split()
            parts[i,key] = blob
for (index,key),blob in parts.items():
    lamp = key=='207_01_1'
    if not lamp and key not in ('462_02_1','462_02_3','401_15_1','490_08_1','242_03_1'):
        continue
    x,y,z,u,v = np.frombuffer(base64.b64decode(blob),'<f4').reshape(-1,5).T
    vertices = np.stack((x,z*c-y*s,z*s+y*c),axis=1)
    if lamp:
        if vertices[:,2].mean() < 0:
            continue
        fixture = bpy.data.lights.new('Fluorescent','AREA')
        fixture.shape = 'RECTANGLE'
        fixture.size, fixture.size_y, fixture.energy = 3.2,.3,320
        lamp_obj = place(fixture,vertices.mean(0)-[0,0,.15])
        lamp_obj.rotation_euler.z = -.77842
        lights += 1
        continue
    mesh = bpy.data.meshes.new(index+' • '+key)
    mesh.from_pydata(vertices.tolist(),[],np.arange(len(x)).reshape(-1,3).tolist())
    mesh.uv_layers.new(name='HD').data.foreach_set('uv',np.stack((u,1-v),axis=1).ravel())
    if key not in materials:
        materials[key] = finish(key)
    mesh.materials.append(materials[key])
    mesh.update()
    place(mesh)['HD key'] = key

if len(materials)!=5 or lights==0:
    raise ValueError('Expected the Mission 14 dividers, cabinet, floor, ceiling and overhead lights.')
study.camera = place(bpy.data.cameras.new('Inspection'))
study.camera.data.lens = 18
study.camera.rotation_euler = Vector((0,c,s)).to_track_quat('-Z','Y').to_euler()
study.world = bpy.data.worlds.new('Indirect fill')
study.world.color = (.19,.19,.19)
study.render.engine = 'CYCLES'
study.cycles.samples = 8
study.cycles.use_denoising = True
study.render.resolution_x, study.render.resolution_y = 960,540
study.render.resolution_percentage = 100
study.render.filepath = str(work/'cycles.png')
bpy.data.libraries.write(str(work/'DividerRoom.blend'), {study}, fake_user=True, compress=True)
bpy.ops.render.render(scene=study.name, write_still=True)
result = dict(materials=list(materials),lights=lights,objects=len(study.objects),preview=study.render.filepath)
