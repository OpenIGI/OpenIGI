"""Run via Blender MCP after office_door.py. Use a background session."""
from pathlib import Path
import bpy
from mathutils import Matrix, Vector

root = Path(__file__).resolve().parents[2]
work = root/'artifacts/wood-doors'
if 'Office • PBR' not in bpy.data.scenes:
    with bpy.data.libraries.load(str(root/'tools/pbr/M1-office-PBR.blend')) as (src, dst):
        dst.scenes = ['Office • PBR']
original, = [o for o in bpy.data.scenes['Office • PBR'].objects if o.get('HD key')=='508_01_1']
assert original.data.uv_layers.active.name == 'HD'
study = bpy.data.scenes.new('Office door • Walnut')
door = original.copy()
door.data = original.data.copy()
study.collection.objects.link(door)
mat = bpy.data.materials.new('508_01_1 • Satin walnut and silver fittings')
mat.use_nodes = True
mat['Scan'] = 'https://polyhaven.com/a/walnut_veneer'
door.data.materials[0] = mat
tree = mat.node_tree
bsdf = tree.nodes.get('Principled BSDF')
bsdf.location = (190, 310)
tree.nodes.get('Material Output').location = (535, 310)
uv = tree.nodes.new('ShaderNodeUVMap')
uv.uv_map = 'HD'
uv.location = (-1050, 100)
link = tree.links.new
for channel, y in (('Base', 520), ('ORM', 150), ('Normal', -250)):
    tex = tree.nodes.new('ShaderNodeTexImage')
    tex.location = (-775, y)
    tex.image = bpy.data.images.load(str(work/'maps'/(channel+'.png')), check_existing=False)
    tex.image.colorspace_settings.name = 'sRGB' if channel == 'Base' else 'Non-Color'
    tex.image.alpha_mode = 'CHANNEL_PACKED'
    tex.image.pack()
    tex.label = 'Walnut • ' + channel
    link(uv.outputs['UV'], tex.inputs['Vector'])
    if channel == 'Base':
        link(tex.outputs['Color'], bsdf.inputs['Base Color'])
    elif channel == 'ORM':
        split = tree.nodes.new('ShaderNodeSeparateColor')
        split.location = (-340, y)
        link(tex.outputs['Color'], split.inputs[0])
        link(split.outputs['Green'], bsdf.inputs['Roughness'])
        link(split.outputs['Blue'], bsdf.inputs['Metallic'])
    else:
        normal = tree.nodes.new('ShaderNodeNormalMap')
        normal.uv_map = 'HD'
        normal.location = (-340, y)
        link(tex.outputs['Color'], normal.inputs['Color'])
        link(normal.outputs['Normal'], bsdf.inputs['Normal'])

# Build the camera frame from the first HD triangle (top left, top right, bottom left).
a, b, c = [door.matrix_world @ door.data.vertices[i].co for i in door.data.polygons[0].vertices]
right, up = (b-a).normalized(), (a-c).normalized()
out = right.cross(up).normalized()
centre = (b+c)*.5
basis = Matrix((right,up,out)).transposed()


def place(data, offset):
    obj = bpy.data.objects.new(data.name, data)
    study.collection.objects.link(obj)
    obj.location = centre + basis @ Vector(offset)
    view = Vector(offset).normalized()
    horizontal = Vector((0,1,0)).cross(view).normalized()
    camera_basis = Matrix((horizontal,view.cross(horizontal),view)).transposed()
    obj.rotation_euler = (basis @ camera_basis).to_euler()
    return obj


study.camera = place(bpy.data.cameras.new('Door elevation'), (.42,.09,3.55))
study.camera.data.lens = 52
for name, offset, power, size in [('Window',(-1.9,1.3,1.9),175,1.6), ('Fill',(1.6,.6,1.3),60,2.1)]:
    light = bpy.data.lights.new(name, 'AREA')
    light.energy, light.size = power, size
    place(light,offset)
study.world = bpy.data.worlds.new('Neutral room')
study.world.color = (.23,.23,.23)
study.render.engine = 'CYCLES'
study.cycles.samples = 10
study.cycles.use_denoising = True
study.render.resolution_x, study.render.resolution_y = 500, 880
study.render.resolution_percentage = 100
study.render.filepath = str(work/'cycles.png')
bpy.data.libraries.write(str(work/'OfficeDoor.blend'), {study}, fake_user=True, compress=True)
bpy.ops.render.render(scene=study.name, write_still=True)
result = dict(finish=mat.name, faces=len(door.data.polygons), preview=study.render.filepath)
