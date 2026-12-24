"""Run in Blender MCP first to export controls, then with preview=True after batch 11 (concrete) or 7 (steel)."""
import bpy, hashlib, json
from pathlib import Path
import numpy as np
from mathutils import Vector

here = Path(__file__).resolve().parent
repo = here.parents[1]
title = '438_01_1 • Welded tank'
controls = here/'tank-source/controls.json'
params = {'Enamel roughness': .635, 'Paint retention': .90, 'Pit strength': .045,
          'Weld crown': .24, 'Oxide coverage': .45, 'Rain wash': .32}
concrete = globals().get('concrete', False)
revision = 36 if concrete else 32
project = 'CastTank' if concrete else 'FuelTank'
render = 'cast-studio.png' if concrete else 'studio.png'
if concrete:
    title = '438_01_1 • Cast concrete'
    controls = controls.parent/'concrete/controls.json'
    params = {'Concrete roughness': .805, 'Pale wash': .925, 'Pore strength': .80,
              'Trowel relief': .08, 'Rain wash': .48}
mat = bpy.data.materials.get(title)
if not mat:
    mat = bpy.data.materials.new(title)
    mat.use_nodes = True
    for i, (name, value) in enumerate(json.loads(controls.read_text()).items() if controls.exists() else params.items()):
        node = mat.node_tree.nodes.new('ShaderNodeValue')
        node.name = node.label = name
        node.outputs[0].default_value = value
        node.location = (-1360, 480-i*162)
values = {k: round(mat.node_tree.nodes[k].outputs[0].default_value, 5) for k in params}
if not globals().get('preview'):
    controls.write_text(json.dumps(values, indent=2)+'\n')
    result = values
else:
    assert values == json.loads(controls.read_text())
    geom = 'F44236EAF2C5A8C2DC724DA10F3B276CC6A082DD69654713560572956F0EB7C5'
    raw = (repo/'artifacts/pbr-audit/geometry'/(geom+'.bin')).read_bytes()
    assert hashlib.sha256(raw).hexdigest().upper() == geom
    v = np.frombuffer(raw, '<f4').reshape(-1, 3, 5)[:, ::-1].copy()
    assert v.shape == (48, 3, 5)
    scene = bpy.data.scenes.new(title)
    mesh = bpy.data.meshes.new('438_01_1 • Slot 1')
    xyz = v[:, :, :3].reshape(-1, 3)
    mesh.from_pydata(xyz.tolist(), [], np.arange(len(xyz)).reshape(-1, 3).tolist())
    mesh.update()
    uv = mesh.uv_layers.new(name='HD')
    coords = np.stack((v[:,:,3], 1-v[:,:,4]), axis=-1).ravel()
    uv.data.foreach_set('uv', coords)
    check = np.empty_like(coords)
    uv.data.foreach_get('uv', check)
    assert np.array_equal(check, coords) and np.isclose(np.ptp(v[:32,:,3]), 7)
    normals = xyz.copy()
    normals[:, :2] -= [.01587, -.45655]
    normals[:, 2] = 0
    normals[96:] = [0, 0, 1]
    normals /= np.linalg.norm(normals, axis=1, keepdims=True)
    for face in mesh.polygons:
        face.use_smooth = True
    mesh.normals_split_custom_set_from_vertices(normals.tolist())
    def add(data, loc):
        ob = bpy.data.objects.new(data.name, data)
        scene.collection.objects.link(ob)
        ob.location = loc
        return ob
    root = repo/'apps/OpenIGI.Composition/Assets/Pbr/438_01_1'
    asset = json.loads((root/'variants.json').read_text())[0]
    assert asset['Revision'] == revision and asset['MapScale'] == 4
    mat['Source'] = asset['Png']
    mat['Detail'] = 'Poly Haven • Concrete Wall 007 + Granular Concrete • CC0' if concrete else 'Poly Haven • Rusty Metal 02 • CC0'
    tree = mat.node_tree
    for node in list(tree.nodes):
        if node.type not in ('VALUE', 'BSDF_PRINCIPLED', 'OUTPUT_MATERIAL'):
            tree.nodes.remove(node)
    bs = tree.nodes.get('Principled BSDF')
    bs.location = (0, 340)
    tree.nodes.get('Material Output').location = (370, 340)
    def texture(name, y):
        path = root/asset['Source']/f'v{revision}'/(name+'.png')
        assert hashlib.sha256(path.read_bytes()).hexdigest().upper() == asset[name]
        tex = tree.nodes.new('ShaderNodeTexImage')
        tex.location = (-965, y)
        tex.image = bpy.data.images.load(str(path), check_existing=False)
        tex.image.colorspace_settings.name = 'sRGB' if name == 'Base' else 'Non-Color'
        return tex.outputs[0]
    link = tree.links.new
    link(texture('Base', 520), bs.inputs['Base Color'])
    n = tree.nodes.new('ShaderNodeNormalMap')
    n.location = (-450, -170)
    link(texture('Normal', -160), n.inputs['Color'])
    link(n.outputs[0], bs.inputs['Normal'])
    split = tree.nodes.new('ShaderNodeSeparateColor')
    split.location = (-440, 155)
    link(texture('ORM', 180), split.inputs[0])
    link(split.outputs[1], bs.inputs['Roughness'])
    link(split.outputs[2], bs.inputs['Metallic'])
    mesh.materials.append(mat)
    add(mesh, (0, 0, 0))
    scene.world = bpy.data.worlds.new('Overcast fill')
    scene.world.color = (.39, .44, .54)
    cam = add(bpy.data.cameras.new('Tank inspection'), (7, -21, 10))
    scene.camera = cam
    cam.data.lens = 35
    cam.rotation_euler = (Vector((0,-.45,7))-cam.location).to_track_quat('-Z','Y').to_euler()
    sun = add(bpy.data.lights.new('Side sun', 'SUN'), (-20,-15,21))
    sun.rotation_euler = (-sun.location).to_track_quat('-Z','Y').to_euler()
    sun.data.energy = 4
    sun.data.angle = .055
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 8
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = 780, 840, 100
    scene.render.filepath = '//../../artifacts/pbr-tank01/'+render
    bpy.data.libraries.write(str(here/(project+'.blend')), {scene}, fake_user=True, compress=True, path_remap='RELATIVE_ALL')
    scene.render.filepath = str(repo/'artifacts/pbr-tank01'/render)
    bpy.ops.render.render(scene=scene.name, write_still=True)
    result = {'triangles':len(mesh.polygons), 'uv':len(check)//2, 'values':values}
