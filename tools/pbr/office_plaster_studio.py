"""Run with Blender MCP in a background scene after office_plaster.py."""
from pathlib import Path
import bpy

root = Path(__file__).resolve().parents[2]
work = root / 'artifacts/office-plaster'
key = '409_19_1'
scene_name = 'Office • PBR'
if scene_name not in bpy.data.scenes:
    with bpy.data.libraries.load(str(root/'tools/pbr/M1-office-PBR.blend')) as (src, dst):
        dst.scenes = [scene_name]
room = bpy.data.scenes[scene_name]
walls = [o for o in room.objects if o.get('HD key') == key]
assert walls and all(o.data.uv_layers.active.name == 'HD' for o in walls)


def wall_material(scan):
    material = bpy.data.materials.new('409_19_1 • ' + scan)
    material.use_nodes = True
    tree = material.node_tree
    bsdf = tree.nodes.get('Principled BSDF')
    bsdf.location = (140, 320)
    tree.nodes.get('Material Output').location = (510, 320)
    uv = tree.nodes.new('ShaderNodeUVMap')
    uv.uv_map = 'HD'
    uv.location = (-1020, 130)
    link = tree.links.new
    for channel, y in (('Base',510), ('ORM',155), ('Normal',-235)):
        tex = tree.nodes.new('ShaderNodeTexImage')
        tex.location = (-760, y)
        tex.image = bpy.data.images.load(str(work/scan/'maps'/(channel+'.png')), check_existing=False)
        tex.image.colorspace_settings.name = 'sRGB' if channel == 'Base' else 'Non-Color'
        tex.image.alpha_mode = 'CHANNEL_PACKED'
        tex.image.pack()
        tex.label = channel + ' • ' + scan
        link(uv.outputs['UV'], tex.inputs['Vector'])
        if channel == 'Base':
            link(tex.outputs['Color'], bsdf.inputs['Base Color'])
        elif channel == 'ORM':
            split = tree.nodes.new('ShaderNodeSeparateColor')
            split.location = (-305, y)
            link(tex.outputs['Color'], split.inputs[0])
            link(split.outputs['Green'], bsdf.inputs['Roughness'])
            link(split.outputs['Blue'], bsdf.inputs['Metallic'])
        else:
            normal = tree.nodes.new('ShaderNodeNormalMap')
            normal.uv_map = 'HD'
            normal.location = (-305, y)
            link(tex.outputs['Color'], normal.inputs['Color'])
            link(normal.outputs['Normal'], bsdf.inputs['Normal'])
    material['Scan'] = 'https://polyhaven.com/a/' + scan
    return material


candidate = globals().get('candidate', 'white_stucco')
assert candidate in ('white_stucco', 'white_plaster_02')
# Keep the office library and its mesh datablocks untouched.
preview = room.copy()
preview.name = 'Paint study • ' + candidate
material = wall_material(candidate)
for wall in walls:
    copy = wall.copy()
    copy.data = wall.data.copy()
    copy.data.materials[0] = material
    preview.collection.objects.link(copy)
    for collection in list(preview.collection.children):
        if wall.name in collection.objects:
            local = collection.copy()
            local.objects.unlink(wall)
            preview.collection.children.link(local)
            preview.collection.children.unlink(collection)
assert all(wall.name not in preview.objects for wall in walls)
preview.render.engine = 'CYCLES'
preview.cycles.samples = globals().get('samples', 12)
preview.cycles.use_denoising = True
preview.render.resolution_percentage = 75
preview.render.filepath = str(work/candidate/'cycles.png')
if globals().get('save_study', False):
    bpy.data.libraries.write(str(work/candidate/'OfficeWall.blend'), {preview}, fake_user=True, compress=True)
bpy.ops.render.render(scene=preview.name, write_still=True)
result = dict(finish=material.name, walls=len(walls), file=preview.render.filepath)
