"""Render the r_terrain_inspection layout from verified HD sources and actual game maps via MCP."""
import bpy, csv, hashlib, json, math
from pathlib import Path

here=Path(__file__).resolve().parent
root=here.parents[1]
assets=root/'apps/OpenIGI.Composition/Assets/Pbr/Terrain'
artifacts=root/'artifacts'
out=artifacts/('pbr-atlas-cycles-'+run)
out.mkdir(exist_ok=True)
with (here/'igi1-hd.csv').open(encoding='utf-8-sig') as file:
    audit={r['Key']:r for r in csv.DictReader(file) if r['Check']=='Terrain atlas'}
variants=json.loads((assets/'variants.json').read_text())
cache={}
def material(item,hd):
    p=assets/item['Source']
    if 'Revision' in item:p=p/f"v{item['Revision']}"
    ref=audit[item['Study']]
    key=(item['Source'],0 if hd else item.get('Revision',1))
    if key in cache:return cache[key]
    m=bpy.data.materials.new(('HD ' if hd else 'PBR ')+ref['Guess'])
    m.use_nodes=True
    tree=m.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.90
    def texture(path,sha,y,colour=False):
        image=bpy.data.images.load(str(path),check_existing=False)
        image.colorspace_settings.name='sRGB' if colour else 'Non-Color'
        image.pack()
        assert hashlib.sha256(image.packed_file.data).hexdigest().upper()==sha
        t=tree.nodes.new('ShaderNodeTexImage')
        t.image=image
        t.extension='EXTEND'
        t.location=(-980,y)
        return t.outputs[0]
    base=texture(artifacts/'material-audit'/ref['Image'],ref['Hash'],480,True) if hd else texture(p/'Base.png',item['Base'],480,True)
    link=tree.links.new
    link(base,bs.inputs['Base Color'])
    if not hd:
        normal=tree.nodes.new('ShaderNodeNormalMap')
        normal.location=(-540,-300)
        link(texture(p/'Normal.png',item['Normal'],-185),normal.inputs['Color'])
        link(normal.outputs[0],bs.inputs['Normal'])
        orm=tree.nodes.new('ShaderNodeSeparateColor')
        orm.location=(-530,80)
        link(texture(p/'ORM.png',item['ORM'],150),orm.inputs[0])
        link(orm.outputs[1],bs.inputs['Roughness'])
        link(orm.outputs[2],bs.inputs['Metallic'])
    cache[key]=m
    return m

def build(mission,hd):
    title=('HD' if hd else 'PBR')+str(mission)
    scene=bpy.data.scenes.new('Terrain • '+title)
    scene.render.engine='CYCLES'
    scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage=1536,864,100
    scene.render.image_settings.file_format='PNG'
    scene.render.filepath=str(out/(title+'.png'))
    scene.cycles.samples=32
    scene.cycles.use_denoising=True
    scene.cycles.seed=42
    prefs=bpy.context.preferences.addons['cycles'].preferences
    if any(d.type=='OPTIX' for d in prefs.get_devices_for_type('OPTIX')):
        prefs.compute_device_type='OPTIX'
        for d in prefs.devices:d.use=d.type=='OPTIX'
        scene.cycles.device='GPU'
    scene.world=bpy.data.worlds.new('Overcast fill')
    scene.world.color=(.33,.39,.5)
    def add(data,name,position):
        obj=bpy.data.objects.new(name,data)
        scene.collection.objects.link(obj)
        obj.location=position
        return obj
    lens=bpy.data.cameras.new(title)
    lens.sensor_fit='HORIZONTAL'
    lens.sensor_width=36
    lens.lens=13.5
    scene.camera=add(lens,'Inspection camera',(0,0,4.55))
    scene.camera.rotation_euler.x=math.pi/2-1.55
    light=bpy.data.lights.new('Sun','SUN')
    light.energy=3.0
    light.angle=.07
    add(light,'Raking sunlight',(0,0,6)).rotation_euler=(.44,-.86,-.22)
    rows=[v for v in variants if v['Archive']==f'missions/location0/level{mission}/terrain/terrain.tex']
    for item in rows:
        i=item['Entry']
        mesh=bpy.data.meshes.new(f'Tile {i}')
        mesh.from_pydata([(-.985,.985,0),(-.985,-.985,0),(.985,-.985,0),(.985,.985,0)],[],[(0,1,2),(0,2,3)])
        mesh.update()
        uv=mesh.uv_layers.new(name='Atlas')
        for loop in mesh.loops:
            uv.data[loop.index].uv=[(0,1),(0,0),(1,0),(1,1)][loop.vertex_index]
        mesh.materials.append(material(item,hd))
        obj=add(mesh,f"Tile {i} • {item['Study']}",(2*(i%6)-5,2-2*(i//6),0))
        obj['Decoded HD SHA256']=item['Source']
    return scene

scenes=[build(m,True) for m in (2,7,8)]+[build(m,False) for m in (1,2,7,8)]
bpy.data.libraries.write(str(here/'Terrain-comparison.blend'),set(scenes),fake_user=True,compress=True)
result={'scenes':[s.name for s in scenes],'materials':len(cache)}
