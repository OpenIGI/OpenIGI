"""Run via Blender MCP after office_door_studio.py with a Mission 1 inspector log."""
import base64
from pathlib import Path
import bpy
from mathutils import Matrix, Vector
import numpy as np

work = Path(__file__).resolve().parents[2]/'artifacts/wood-doors'
parts = {}
with Path(inspector_log).open() as log:
    for line in log:
        if 'HDMesh ' not in line:
            continue
        index, key, payload = line.split('HDMesh ')[1].split()
        if (index,key) in [('181','409_17_1'),('238','508_01_1')]:
            parts[key] = np.frombuffer(base64.b64decode(payload),'<f4').reshape(-1,5)

# Put the casing in the same frame as the library door using their shared
# eye-space coordinates. The first door triangle spans the entire UV sheet.
frame = parts['409_17_1']
assert frame.shape == (24,5) and 1.99 < frame[:,3].max() < 2.01
with bpy.data.libraries.load(str(work/'OfficeDoor.blend')) as (src, dst):
    dst.scenes = [src.scenes[0]]
scene = dst.scenes[0]
scene.name = 'Walnut • Head and jambs'
door, = [o for o in scene.objects if o.get('HD key')=='508_01_1']


def axes(a,b,c):
    right, up = (b-a).normalized(), (a-c).normalized()
    return Matrix((right,up,right.cross(up))).transposed()


a,b,c = [door.matrix_world @ door.data.vertices[i].co for i in door.data.polygons[0].vertices]
p,q,r = [Vector((x,y,-z)) for x,y,z in parts['508_01_1'][:3,:3]]
rotation = axes(a,b,c) @ axes(p,q,r).transposed()
vertices = [a + rotation @ (Vector((x,y,-z))-p) for x,y,z in frame[:,:3]]
mesh = bpy.data.meshes.new('409_17_1 • M1 office opening')
mesh.from_pydata(vertices,[],[(i,i+1,i+2) for i in range(0,len(frame),3)])
uv = mesh.uv_layers.new(name='HD')
for loop, (u,v) in zip(uv.data,frame[:,3:],strict=True):
    loop.uv = (u,1-v)
mesh.update()
trim = bpy.data.objects.new('Walnut • Lining',mesh)
trim['HD key'] = '409_17_1'
scene.collection.objects.link(trim)
finish = door.data.materials[0].copy()
finish.name = '409_17_1 • Satin walnut casing'
for node in finish.node_tree.nodes:
    if node.type == 'TEX_IMAGE':
        path = work/'trim'/Path(node.image.filepath).name
        space = node.image.colorspace_settings.name
        node.image = bpy.data.images.load(str(path),check_existing=False)
        node.image.colorspace_settings.name = space
        node.image.alpha_mode = 'CHANNEL_PACKED'
        node.image.pack()
mesh.materials.append(finish)
scene.render.resolution_x, scene.render.resolution_y = 960, 400
scene.camera.location = (a+b)*.5 + axes(a,b,c) @ Vector((0,-.55,1.97))
scene.camera.rotation_euler = (axes(a,b,c) @ Matrix.Rotation(.21,3,'X')).to_euler()
scene.render.filepath = str(work/'casing-cycles.png')
bpy.data.libraries.write(str(work/'OfficeCasing.blend'), {scene}, fake_user=True, compress=True)
bpy.ops.render.render(scene=scene.name, write_still=True)
result = dict(finish=finish.name, triangles=len(mesh.polygons), preview=scene.render.filepath)
