"""Run in Blender MCP. Export controls, bake, then run with preview=True to inspect the HD blend."""
import bpy, csv, json, hashlib, math
from pathlib import Path
from mathutils import Vector

here = Path(__file__).resolve().parent
repo = here.parents[2]
root = repo/'apps/OpenIGI.Composition/Assets/Ground'
def read(p):
    with p.open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))

# HD colour contribution, normal slope gain, target dry roughness, fine albedo contrast.
profiles = {
    'Snow on rock': (.39,.60,.78,1.00), 'Upland rock': (.39,.74,.81,1.12),
    'Grass': (.37,.86,.83,1.24), 'Soil and mud': (.34,.63,.74,1.07),
    'Gravel': (.33,.71,.79,1.10), 'Cliff': (.37,.66,.77,1.09),
    'Packed snow': (.36,.68,.69,1.18), 'Fresh snow': (.33,.59,.79,1.22),
    'Icy ridge': (.46,.46,.58,.87), 'Frozen cliff': (.38,.61,.68,.93),
    'Patchy ice': (.46,.42,.49,.82), 'Paving': (.55,.51,.76,.98),
    'Apron': (.43,.56,.73,1.12), 'Runway': (.37,.55,.72,1.19),
    'Rail and road': (.42,.65,.76,1.10), 'Bank and edge': (.52,.52,.79,1.03),
    'Snow cover': (.48,.49,.76,1.04)
}
p = here/'controls.json'
controls = json.loads(p.read_text()) if p.exists() else {}
live = {}
for r in read(repo/'artifacts/terrain-match/matches.csv'):
    if r['State']=='Active':
        live.setdefault(r['Study'],r)
assert len(live)==77
studies = {}
for k,r in live.items():
    label = k+' • '+r['Name']
    mat = bpy.data.materials.get(label)
    if not mat:
        mat = bpy.data.materials.new(label)
        mat.use_nodes = True
        defaults = profiles[r['Family']]
        if k in ('M1.12','M1.13'): defaults=(.36,.52,.51,1.06)
        if k=='M1.11': defaults=(.33,.75,.80,1.13)
        if k=='M1.10': defaults=(.38,.73,.80,1.10)
        if k=='M1.15': defaults=(.32,.68,.82,1.19)
        if k=='M7.6': defaults=(.40,.53,.74,1.01)
        if k=='322_01_1': defaults=(.35,.76,.82,1.06)
        if k=='364_02_1': defaults=(.63,.43,.78,.85)
        if k=='402_23_1': defaults=(.44,.62,.75,1.15)
        if k=='463_04_1': defaults=(.54,.46,.71,1.05)
        for i,(name,v) in enumerate(zip(('HD colour','Normal gain','Dry roughness','Grain'),defaults)):
            node=mat.node_tree.nodes.new('ShaderNodeValue')
            node.label=node.name=name
            node.outputs[0].default_value=controls.get(k,{}).get(name,v)
            node.location=(-1420,420-i*157)
    mat['Poly Haven']=r['Primary']+' '+r['Secondary']
    mat['HD hash']=r['HD_SHA256']
    mat['Finish']=r['Notes']
    studies[k]=mat
    controls[k]={name:round(mat.node_tree.nodes[name].outputs[0].default_value,5)
                 for name in ('HD colour','Normal gain','Dry roughness','Grain')}
if not globals().get('preview'):
    p.write_text(json.dumps(controls,indent=2)+'\n')
    result={'studies':len(studies),'controls':str(p)}
else:
    assert controls==json.loads(p.read_text())
    scene=bpy.data.scenes.new('Ground • HD blend')
    def add(data,loc):
        obj=bpy.data.objects.new(data.name,data)
        scene.collection.objects.link(obj)
        obj.location=loc
        return obj
    for i,(key,mat) in enumerate(studies.items()):
        r=live[key]
        path=root/r['Fingerprint']
        manifest=json.loads((path/'variants.json').read_text())
        tree=mat.node_tree
        for n in list(tree.nodes):
            if n.type not in ('VALUE','BSDF_PRINCIPLED','OUTPUT_MATERIAL'): tree.nodes.remove(n)
        bs=tree.nodes.get('Principled BSDF')
        bs.location=(0,340)
        tree.nodes.get('Material Output').location=(370,340)
        def texture(name,y):
            f=path/'v1'/(name+'.png')
            assert hashlib.sha256(f.read_bytes()).hexdigest().upper()==manifest[0][name]
            tex=tree.nodes.new('ShaderNodeTexImage')
            tex.location=(-1000,y)
            tex.image=bpy.data.images.load(str(f),check_existing=False)
            tex.image.colorspace_settings.name='sRGB' if name=='Base' else 'Non-Color'
            return tex.outputs[0]
        link=tree.links.new
        link(texture('Base',510),bs.inputs['Base Color'])
        n=tree.nodes.new('ShaderNodeNormalMap')
        n.location=(-460,-185)
        link(texture('Normal',-185),n.inputs['Color'])
        link(n.outputs[0],bs.inputs['Normal'])
        split=tree.nodes.new('ShaderNodeSeparateColor')
        split.location=(-460,140)
        link(texture('ORM',166),split.inputs[0])
        link(split.outputs[1],bs.inputs['Roughness'])
        link(split.outputs[2],bs.inputs['Metallic'])
        mesh=bpy.data.meshes.new(key)
        mesh.from_pydata([(-1,-1,0),(1,-1,0),(1,1,0),(-1,1,0)],[],[(0,1,2,3)])
        mesh.update()
        uv=mesh.uv_layers.new(name='Surface')
        uv.data.foreach_set('uv',[0,0,1,0,1,1,0,1])
        mesh.materials.append(mat)
        add(mesh,((i%11-5)*2.09,(3-i//11)*2.09,0))
    scene.world=bpy.data.worlds.new('Outdoor fill')
    scene.world.color=(.43,.49,.54)
    cam=add(bpy.data.cameras.new('Studies'),(0,0,24))
    cam.data.type='ORTHO'
    cam.data.ortho_scale=23.35
    scene.camera=cam
    light=add(bpy.data.lights.new('Raking sun','SUN'),(-12,5,9))
    light.rotation_euler=(-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy=3
    scene.render.engine='CYCLES'
    scene.cycles.samples=4
    scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage=1375,875,100
    scene.render.filepath='//../../../artifacts/ground-live/studio.png'
    bpy.data.libraries.write(str(here/'Ground.blend'),{scene},fake_user=True,compress=True,path_remap='RELATIVE_ALL')
    scene.render.filepath=str(repo/'artifacts/ground-live/studio.png')
    bpy.ops.render.render(scene=scene.name,write_still=True)
    result={'studies':len(studies),'maps':len(studies)*3}
