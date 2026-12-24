"""Blender MCP. Export both perimeter modes before batch 11, then set preview=True."""
from pathlib import Path
import bpy,csv,json,hashlib
import numpy as np
from mathutils import Vector
here=Path(__file__).resolve().parent
repo=here.parents[2]
assets=repo/'apps/OpenIGI.Composition/Assets/Pbr'
art=repo/'artifacts'
perimeter=globals().get('perimeter',False)
model='312_01_1' if perimeter else '400_20_1'
revision=36
review=art/('perimeter-cast' if perimeter else 'facade-cast')
review.mkdir(exist_ok=True)
controls=here/('perimeter.json' if perimeter else 'controls.json')
design={
    '400_02_1':('Formed panels',.80,.71,1.14,.81),
    '409_03_1':('Exposed fascia',.825,.62,1.10,.70),
    '409_16_1':('Horizontal return',.835,.60,1.05,.64)}
if perimeter:
    design={'311_01_1':('Weathered perimeter concrete',.815,.65,1.08,.88)}
mats={}
settings={}
for key,(name,*values) in design.items():
    label=key+' · '+name
    m=bpy.data.materials.get(label)
    if not m:
        m=bpy.data.materials.new(label)
        m.use_nodes=True
        for i,(tag,value) in enumerate(zip(('Roughness','Pore relief','Scan detail','HD contrast'),values)):
            n=m.node_tree.nodes.new('ShaderNodeValue')
            n.name=n.label=tag
            n.outputs[0].default_value=value
            n.location=(-1400,350-i*162)
    m['Detail']='Poly Haven · Concrete Wall 007 + Granular Concrete · CC0'
    mats[key]=m
    settings[key]={n.name:round(n.outputs[0].default_value,5) for n in m.node_tree.nodes if n.type=='VALUE'}
result=dict(controls=settings)
if not globals().get('preview'):
    controls.write_text(json.dumps(settings,indent=2)+'\n')
else:
    assert settings==json.loads(controls.read_text())
    scene=bpy.data.scenes.new('Perimeter concrete' if perimeter else 'Security building · sun study')
    def put(data,pos=(0,0,0)):
        obj=bpy.data.objects.new(data.name,data)
        scene.collection.objects.link(obj)
        obj.location=pos
        return obj
    with (here.parent/'world-geometry.csv').open(encoding='utf-8-sig') as f:
        rows=[r for r in csv.DictReader(f) if r['Model']==model and r['Mission']=='1']
    triangles=0
    for key,m in mats.items():
        row=next(r for r in rows if r['Key']==key)
        v=next(v for v in json.loads((assets/key/'variants.json').read_text()) if v['Archive']==row['Archive'])
        assert v['Source']==row['Source'] and v['Revision']==revision
        t=m.node_tree
        for n in list(t.nodes):
            if n.type not in ('VALUE','BSDF_PRINCIPLED','OUTPUT_MATERIAL'):t.nodes.remove(n)
        bs=t.nodes.get('Principled BSDF')
        bs.location=(0,400)
        t.nodes.get('Material Output').location=(380,400)
        link=t.links.new
        def tex(ch,y):
            path=assets/key/v['Source']/f'v{revision}'/(ch+'.png')
            assert hashlib.sha256(path.read_bytes()).hexdigest().upper()==v[ch]
            n=t.nodes.new('ShaderNodeTexImage')
            n.location=(-1000,y)
            n.image=bpy.data.images.load(str(path),check_existing=False)
            n.image.colorspace_settings.name='sRGB' if ch=='Base' else 'Non-Color'
            return n.outputs[0]
        link(tex('Base',520),bs.inputs['Base Color'])
        norm=t.nodes.new('ShaderNodeNormalMap')
        norm.location=(-450,-310)
        link(tex('Normal',-170),norm.inputs['Color'])
        link(norm.outputs[0],bs.inputs['Normal'])
        split=t.nodes.new('ShaderNodeSeparateColor')
        split.location=(-460,140)
        link(tex('ORM',170),split.inputs[0])
        link(split.outputs[1],bs.inputs['Roughness'])
        link(split.outputs[2],bs.inputs['Metallic'])
        raw=art/'pbr-audit/geometry'/(row['Geometry']+'.bin')
        assert hashlib.sha256(raw.read_bytes()).hexdigest().upper()==row['Geometry']
        verts=np.fromfile(raw,dtype='<f4').reshape(-1,5)
        mesh=bpy.data.meshes.new(key)
        mesh.from_pydata(verts[:,:3].tolist(),[],np.arange(len(verts)).reshape(-1,3).tolist())
        mesh.materials.append(m)
        uv=mesh.uv_layers.new()
        for loop in mesh.loops:
            u,vv=verts[loop.vertex_index,3:]
            uv.data[loop.index].uv=(u,1-vv)
        mesh.update()
        triangles+=len(mesh.polygons)
        put(mesh)
    scene.world=bpy.data.worlds.new('Overcast fill')
    scene.world.color=(.32,.37,.45)
    sun=put(bpy.data.lights.new('Low sidelight','SUN'))
    sun.data.energy=5
    sun.data.angle=.018
    sun.rotation_euler=Vector((-.20,-.94,-.44)).to_track_quat('-Z','Y').to_euler()
    camera=put(bpy.data.cameras.new('Building 1118'),(19.657,0.979,3.238))
    camera.rotation_euler=Vector((-.98196,-.189,-.0349)).to_track_quat('-Z','Y').to_euler()
    camera.data.lens=17
    if perimeter:
        sun.rotation_euler=Vector((.93,-.17,-.37)).to_track_quat('-Z','Y').to_euler()
        camera.location=(2.65,8.5,3.8)
        camera.rotation_euler=(Vector((0,0,1.9))-camera.location).to_track_quat('-Z','Y').to_euler()
        camera.data.lens=25
    scene.camera=camera
    scene.render.engine='CYCLES'
    scene.cycles.samples=10
    scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage=1280,720,100
    scene.render.filepath=f'//../../../artifacts/{review.name}/studio.png'
    project=here/('PerimeterCast.blend' if perimeter else 'SecurityCast.blend')
    bpy.data.libraries.write(str(project),{scene},fake_user=True,compress=True,path_remap='RELATIVE_ALL')
    scene.render.filepath=str(review/'studio.png')
    result.update(triangles=triangles)
    bpy.ops.render.render(scene=scene.name,write_still=True)
