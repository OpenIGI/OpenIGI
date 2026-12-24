"""Blender MCP study from the M3 inspector at yaw -1.62, pitch -0.07."""
import base64
import json
from pathlib import Path

import bpy
from mathutils import Vector
import numpy as np

here = Path(__file__).resolve().parent
work = here.parents[1]/'artifacts/elevator-lights'
geometry = work/'geometry.log'
if 'inspector_log' in globals():
    with open(inspector_log, encoding='utf8') as log:
        rows = [line.split('HDMesh ')[1] for line in log if 'HDMesh ' in line
                and line.split('HDMesh ')[1].split()[0] in ('550','551','554','555')]
    if {r.split()[1] for r in rows} != set(json.loads((here/'elevator-inputs.json').read_text())['hd']):
        raise ValueError('Expected the Mission 3 elevator, switch and two door leaves')
    geometry.write_text(''.join(rows))

study = bpy.data.scenes.new('Elevator 330 • Mission 3')


def place(data, location=(0,0,0)):
    obj = bpy.data.objects.new(data.name, data)
    study.collection.objects.link(obj)
    obj.location = location
    return obj


def finish(key):
    mat = bpy.data.materials.new('Elevator • '+key)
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
    if key=='200_12_1':
        axes = node('SeparateXYZ',-935,-550)
        link(uv.outputs[0],axes.inputs[0])
        tubes = node('Math',-270,-550)
        tubes.operation = 'ADD'
        for i,centre in enumerate((71.5,190.5)):
            strip = node('Math',-650,-470-220*i)
            strip.operation = 'COMPARE'
            link(axes.outputs['X'],strip.inputs[0])
            strip.inputs[1].default_value = centre/255
            strip.inputs[2].default_value = 15.5/255
            link(strip.outputs[0],tubes.inputs[i])
        link(tubes.outputs[0],bsdf.inputs['Emission Color'])
        bsdf.inputs['Emission Strength'].default_value = 4
    return mat


materials = {}
c,s = np.cos(-.07),np.sin(-.07)
for row in geometry.read_text().splitlines():
    index,key,blob = row.split()
    x,y,z,u,v = np.frombuffer(base64.b64decode(blob),'<f4').reshape(-1,5).T
    vertices = np.stack((x,z*c-y*s,z*s+y*c),axis=1)
    mesh = bpy.data.meshes.new(index+' • '+key)
    mesh.from_pydata(vertices.tolist(),[],np.arange(len(x)).reshape(-1,3).tolist())
    mesh.uv_layers.new(name='HD').data.foreach_set('uv',np.stack((u,1-v),axis=1).ravel())
    if key not in materials:
        materials[key] = finish(key)
    mesh.materials.append(materials[key])
    mesh.update()
    place(mesh)['HD key'] = key
    if key=='200_12_1':
        for side in [x<x.mean(),x>=x.mean()]:
            bank = vertices[side]
            lamp = bpy.data.lights.new('Twin fluorescent','AREA')
            lamp.shape = 'RECTANGLE'
            lamp.size, lamp.size_y, lamp.energy = .18,1.34,22
            place(lamp,(bank.min(0)+bank.max(0))/2-[0,0,.038])

study.camera = place(bpy.data.cameras.new('Inspection'))
study.camera.data.lens = 13.5
study.camera.rotation_euler = Vector((0,c,s)).to_track_quat('-Z','Y').to_euler()
study.world = bpy.data.worlds.new('Shaft')
study.world.color = (.18,.18,.18)
study.render.engine = 'CYCLES'
study.cycles.samples = 10
study.cycles.use_denoising = True
study.render.resolution_x, study.render.resolution_y = 832,468
study.render.resolution_percentage = 100
study.render.filepath = str(work/'cycles.png')
bpy.data.libraries.write(str(work/'Elevator.blend'), {study}, fake_user=True, compress=True)
bpy.ops.render.render(scene=study.name, write_still=True)
result = dict(materials=len(materials), objects=len(study.objects), preview=study.render.filepath)
