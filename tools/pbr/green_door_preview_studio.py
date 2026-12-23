"""Blender MCP. Export controls, bake with green_door_preview.py, then run with render=True."""
import bpy,runpy,json,numpy as np
from pathlib import Path
here=Path(__file__).resolve().parent
study=runpy.run_path(str(here/'green_door_preview.py'))
out=study['out']
name='Olive door • Contact wear'
mat=bpy.data.materials.get(name)
if not mat:
    with bpy.data.libraries.load(str(here/'GreenDoor.blend')) as (src,add):
        add.scenes=['Green door • Previous and corrected']
    scene=add.scenes[0]
    scene.name='Door finish comparison'
    front=next(o for o in scene.objects if o.type=='MESH' and o.location.x<0)
    left=next(o for o in scene.objects if o.type=='MESH' and o.location.x>0)
    left.material_slots[0].material=front.active_material
    mat=front.active_material.copy()
    front.material_slots[0].material=mat
    mat.name=name
    mat['Revision']=32
    tree=mat.node_tree
    for node in list(tree.nodes):
        if node.type=='VALUE':tree.nodes.remove(node)
    for i,(k,value) in enumerate(study['controls'].items()):
        v=tree.nodes.new('ShaderNodeValue')
        v.name=v.label=k
        v.outputs[0].default_value=value
        v.location=(-1410,520-i*141)
values={k:round(mat.node_tree.nodes[k].outputs[0].default_value,5) for k in study['controls']}
if not globals().get('render'):
    (out/'controls.json').write_text(json.dumps(values,indent=2))
    result=values
else:
    scene=bpy.data.scenes['Door finish comparison']
    assert json.loads((out/'controls.json').read_text())==values
    for node in mat.node_tree.nodes:
        if node.type!='TEX_IMAGE':continue
        f=Path(node.image.filepath).name
        node.image=bpy.data.images.load(str(out/f),check_existing=False)
        node.image.colorspace_settings.name='sRGB' if f=='Base.png' else 'Non-Color'
        assert tuple(node.image.size)==(256,512)
    objects=sorted([o for o in scene.objects if o.type=='MESH'],key=lambda o:o.location.x,reverse=True)
    assert [o.active_material['Revision'] for o in objects]==[31,32]
    assert objects[0].data==objects[1].data
    mesh=objects[0].data
    coords=np.empty(len(mesh.loops)*2,'f')
    mesh.uv_layers['HD'].data.foreach_get('uv',coords)
    assert len(coords)==48 and np.all((coords>=0)&(coords<=1))
    scene.render.resolution_x,scene.render.resolution_y=1180,965
    scene.cycles.samples=20
    scene.render.filepath='//studio.png'
    bpy.data.libraries.write(str(out/'OliveDoor.blend'),{scene},fake_user=True,compress=True,path_remap='RELATIVE_ALL')
    scene.render.filepath=str(out/'studio.png')
    bpy.ops.render.render(scene=scene.name,write_still=True)
    result={'triangles':len(mesh.polygons),'uv':len(coords)//2,'revisions':[31,32]}
