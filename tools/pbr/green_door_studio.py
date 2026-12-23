"""Blender MCP. Export door controls first, run clear_bake.py group 6, then run with preview=True."""
import bpy,hashlib,json,math
from pathlib import Path
import numpy as np
from mathutils import Vector
here=Path(__file__).resolve().parent
repo=here.parents[1]
title='503_01_1 • Olive enamel'
params={'Enamel roughness':.69,'Hardware roughness':.37,'Panel depth':.82,'Rail height':.36}
material=bpy.data.materials.get(title)
if not material:
    material=bpy.data.materials.new(title)
    material.use_nodes=True
    for i,(label,v) in enumerate(params.items()):
        node=material.node_tree.nodes.new('ShaderNodeValue')
        node.name=node.label=label
        node.outputs[0].default_value=v
        node.location=(-1360,460-i*168)
values={k:round(material.node_tree.nodes[k].outputs[0].default_value,5) for k in params}
settings=here/'green-door.json'
if not globals().get('preview'):
    settings.write_text(json.dumps(values,indent=2)+'\n')
    result=values
else:
    assert values==json.loads(settings.read_text())
    geom='8ADE8278F2541561825FD25AB56EE934D78975DA19A489E6378549390A8731DD'
    raw=(repo/'artifacts/pbr-audit/geometry'/(geom+'.bin')).read_bytes()
    assert hashlib.sha256(raw).hexdigest().upper()==geom
    v=np.frombuffer(raw,'<f4').reshape(-1,5)
    mesh=bpy.data.meshes.new('503_01_1 • Slot 0')
    mesh.from_pydata(v[:,:3].tolist(),[],np.arange(len(v)).reshape(-1,3).tolist())
    mesh.update()
    uv=mesh.uv_layers.new(name='HD')
    coords=np.column_stack((v[:,3],1-v[:,4])).astype('f').ravel()
    uv.data.foreach_set('uv',coords)
    check=np.empty_like(coords)
    uv.data.foreach_get('uv',check)
    assert np.array_equal(check,coords) and np.all((check>=0)&(check<=1))
    scene=bpy.data.scenes.new('Green door • Previous and corrected')
    def add(data,loc):
        ob=bpy.data.objects.new(data.name,data)
        scene.collection.objects.link(ob)
        ob.location=loc
        return ob
    root=repo/'apps/OpenIGI.Composition/Assets/Pbr/503_01_1'
    asset=json.loads((root/'variants.json').read_text())[0]
    assert asset['Revision']==31
    for rev,mat,offset in [(30,bpy.data.materials.new('Previous • rolled'),.15),(31,material,-1.19)]:
        mat.use_nodes=True
        mat['HD source']=asset['Png']
        mat['Revision']=rev
        tree=mat.node_tree
        bs=tree.nodes.get('Principled BSDF')
        bs.location=(0,340)
        tree.nodes.get('Material Output').location=(370,340)
        def texture(name,y):
            path=root/asset['Source']/f'v{rev}'/(name+'.png')
            if rev==31:assert hashlib.sha256(path.read_bytes()).hexdigest().upper()==asset[name]
            tex=tree.nodes.new('ShaderNodeTexImage')
            tex.location=(-965,y)
            tex.image=bpy.data.images.load(str(path),check_existing=False)
            tex.image.colorspace_settings.name='sRGB' if name=='Base' else 'Non-Color'
            return tex.outputs[0]
        link=tree.links.new
        link(texture('Base',520),bs.inputs['Base Color'])
        n=tree.nodes.new('ShaderNodeNormalMap')
        n.location=(-450,-170)
        link(texture('Normal',-160),n.inputs['Color'])
        link(n.outputs[0],bs.inputs['Normal'])
        split=tree.nodes.new('ShaderNodeSeparateColor')
        split.location=(-440,155)
        link(texture('ORM',180),split.inputs[0])
        link(split.outputs[1],bs.inputs['Roughness'])
        link(split.outputs[2],bs.inputs['Metallic'])
        if rev==30:mesh.materials.append(mat)
        ob=add(mesh,(offset,0,0))
        ob.material_slots[0].link='OBJECT'
        ob.material_slots[0].material=mat
        ob.name=mat.name
    scene.world=bpy.data.worlds.new('Door studio')
    scene.world.color=(.54,.59,.65)
    cam=add(bpy.data.cameras.new('Exterior face'),(0,4.2,1.08))
    cam.rotation_euler=Vector((0,-1,0)).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'
    cam.data.ortho_scale=2.86
    scene.camera=cam
    light=add(bpy.data.lights.new('Soft side light','AREA'),(-3,2.1,3.8))
    light.rotation_euler=(Vector((0,0,1.08))-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy=430
    light.data.size=2.4
    scene.render.engine='CYCLES'
    scene.cycles.samples=12
    scene.cycles.use_denoising=True
    scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage=840,690,100
    scene.render.filepath='//../../artifacts/pbr-green-door01/studio.png'
    bpy.data.libraries.write(str(here/'GreenDoor.blend'),{scene},fake_user=True,compress=True,path_remap='RELATIVE_ALL')
    scene.render.filepath=str(repo/'artifacts/pbr-green-door01/studio.png')
    bpy.ops.render.render(scene=scene.name,write_still=True)
    result={'triangles':len(mesh.polygons),'uv':len(check)//2,'values':values}
