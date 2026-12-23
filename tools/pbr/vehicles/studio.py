"""Blender MCP, factory session. Export value controls first, then run with preview=True after the bake."""
import bpy,csv,json,math,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector
here=Path(__file__).resolve().parent
repo=here.parents[2]
art=repo/'artifacts'
air=globals().get('air',False)
dst=art/('air-live' if air else 'vehicle-live')
source=repo/'apps/OpenIGI.Composition/Assets/Vehicles'
def read(filename):
    with (here/filename).open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
presets=read('finishes.csv')
road='600 602 603 604 610 611 616 617 618 622'.split()
scope='601 614 621 623 700 702 703 709 711 712 713 714 716'.split() if air else road
slots=[r for r in read('slots.csv') if r['Model'][:3] in scope and not r['Model'].startswith('702_16_') and r['Key']!='702_12_1']
if air:
    shared={r['Key'] for r in slots}
    presets=read('armour.csv')+[r for r in presets if r['Key'] in shared]
controls={}
materials={}
for r in presets:
    k=r['Key']
    name=k+' • '+r['Part'][:36]
    m=bpy.data.materials.get(name)
    if not m:
        m=bpy.data.materials.new(name)
        m.use_nodes=True
        m['Part']=r['Part']
        for i,n in enumerate(('Roughness','Metallic','Relief','Lift')):
            node=m.node_tree.nodes.new('ShaderNodeValue')
            node.label=node.name=n
            node.outputs[0].default_value=float(r[n])
            node.location=(-1270,400-i*165)
    controls[k]={n:round(m.node_tree.nodes[n].outputs[0].default_value,5) for n in ('Roughness','Metallic','Relief','Lift')}
    materials[k]=m
control=here/('armour.json' if air else 'controls.json')
if air:
    # Controls for the twelve shared surfaces live in the road project.
    controls={r['Key']:controls[r['Key']] for r in read('armour.csv')}
result={'materials':len(materials)}
if not globals().get('preview'):
    control.write_text(json.dumps(controls,indent=2)+'\n')
else:
    assert controls==json.loads(control.read_text())
    scene=bpy.data.scenes.new('Motor pool')
    def add(data,loc):
        o=bpy.data.objects.new(data.name,data)
        scene.collection.objects.link(o)
        o.location=loc
        return o
    for k,m in materials.items():
        path=source/k
        meta=json.loads((path/'finish.json').read_text())
        m['HD']=meta['Png']
        m['Slots']=json.dumps(meta['Bindings'])
        t=m.node_tree
        for n in list(t.nodes):
            if n.type not in ('VALUE','BSDF_PRINCIPLED','OUTPUT_MATERIAL'):t.nodes.remove(n)
        bs=t.nodes.get('Principled BSDF')
        bs.location=(0,340)
        t.nodes.get('Material Output').location=(380,340)
        def tex(ch,y):
            f=path/meta['Source']/(ch+'.png')
            assert hashlib.sha256(f.read_bytes()).hexdigest().upper()==meta[ch]
            n=t.nodes.new('ShaderNodeTexImage')
            n.location=(-940,y)
            n.image=bpy.data.images.load(str(f),check_existing=False)
            n.image.colorspace_settings.name='sRGB' if ch=='Base' else 'Non-Color'
            return n
        link=t.links.new
        base=tex('Base',520)
        link(base.outputs[0],bs.inputs['Base Color'])
        if k.endswith('argb8888'):link(base.outputs[1],bs.inputs['Alpha'])
        if k=='600_30_1_argb8888':
            bs.inputs['Transmission Weight'].default_value=.86
            bs.inputs['IOR'].default_value=1.5
        norm=t.nodes.new('ShaderNodeNormalMap')
        norm.location=(-450,-220)
        link(tex('Normal',-200).outputs[0],norm.inputs['Color'])
        link(norm.outputs[0],bs.inputs['Normal'])
        split=t.nodes.new('ShaderNodeSeparateColor')
        split.location=(-450,175)
        link(tex('ORM',166).outputs[0],split.inputs[0])
        link(split.outputs[1],bs.inputs['Roughness'])
        link(split.outputs[2],bs.inputs['Metallic'])
    def geometry(name,mission):
        for row in slots:
            if row['Mission']==str(mission) and row['Model']==name:
                raw=(art/'vehicle-live/mesh'/(row['Geometry']+'.bin')).read_bytes()
                assert hashlib.sha256(raw).hexdigest().upper()==row['Geometry']
                yield row,np.frombuffer(raw,'<f4').reshape(-1,3,5)
    def poses(m):
        for line in (art/f'pbr-poses02/M{m}.log').read_text(errors='replace').splitlines():
            if 'World: HDPose ' not in line:continue
            ix,k,*coords=line.split('World: HDPose ')[1].split()
            a=np.array(coords,float)
            yield k,a[:3],a[3:].reshape(3,3)
    inspected=set()
    # Use actual transforms of glass, wheels and accessory meshes near the selected vehicle.
    lineup=[(600,3),(604,2),(616,6),(617,7),(618,3),(610,2),(602,6),(603,6),(611,2),(622,1)]
    if air:lineup=[(601,7),(614,7),(623,11),(621,8),(614,13),(700,7),(709,3),(702,3),(703,6),(713,7)]
    for i,(family,mission) in enumerate(lineup):
        name='614_08_1' if family==614 and mission==13 else str(family)+'_01_1'
        placed=list(poses(mission))
        _,pos,rot=next(p for p in placed if p[0]==name)
        parts=[]
        for model,loc,R in placed:
            local=rot.T@(loc-pos)
            if air:
                # Detached turrets, track bands and rotors use their own origins.
                allowed={623:[614],709:[711,712]}.get(family,[])
                if model!=name:
                    if model[:3] not in [str(family),*map(str,allowed)]:continue
                    if model[4:6]=='01' and model[:3] not in ('711','712'):continue
                    if np.linalg.norm(local)>{700:19,709:10}.get(family,6):continue
                    if family in (713,703,702) or name=='614_08_1':continue
                elif np.linalg.norm(local)>.001:continue
            elif np.linalg.norm(local)>.001:
                shared=family in (602,603,610,622) and model.startswith('600_')
                if not (model.startswith(str(family)+'_') or shared or (family==622 and model=='610_02_1')):continue
                if model[4:6]=='01' or abs(local[0])>1.58 or abs(local[1])>4.65 or abs(local[2])>3:continue
            elif model!=name:continue
            for row,a in geometry(model,mission):
                p=a[:,:,0:3]@(rot.T@R).T+local
                uv=a[:,:,3:].copy()
                uv[:,:,1]=1-uv[:,:,1]
                parts.append((row,p,uv))
        coords=np.vstack([p.reshape(-1,3) for _,p,_ in parts])
        size=6.9/max(np.ptp(coords,axis=0))
        centre=(coords.max(0)+coords.min(0))/2
        centre[2]=coords[:,2].min()
        angle=2.44 if air else (2.23 if family not in (617,611) else -.91)
        for row,p,uv in parts:
            k=row['Key']
            mesh=bpy.data.meshes.new(row['Model']+' / '+row['Slot']+' / '+k)
            # Original winding faces inward in Blender. Reverse vertices and UVs together.
            mesh.from_pydata(((p.reshape(-1,3)-centre)*size).tolist(),[],[(j+2,j+1,j) for j in range(0,len(p)*3,3)])
            mesh.update()
            mesh.uv_layers.new(name='HD').data.foreach_set('uv',np.ascontiguousarray(uv[:,::-1,:]).reshape(-1))
            mesh.materials.append(materials[k])
            obj=add(mesh,((i%5-2)*8.55,(.5-i//5)*11,0))
            obj.rotation_euler.z=angle
            obj['slot']=row['Slot']
            obj['geometry']=row['Geometry']
            inspected.add(k)
    for k in materials:
        if k in inspected:continue
        row=next(r for r in slots if r['Key']==k)
        a=next(a for r,a in geometry(row['Model'],row['Mission']) if r['Key']==k)
        mesh=bpy.data.meshes.new('LOD '+k)
        mesh.from_pydata(a[:,:,:3].reshape(-1,3).tolist(),[],[(j+2,j+1,j) for j in range(0,len(a)*3,3)])
        mesh.update()
        uv=a[:,::-1,3:].copy()
        uv[:,:,1]=1-uv[:,:,1]
        mesh.uv_layers.new(name='HD').data.foreach_set('uv',np.ascontiguousarray(uv).reshape(-1))
        mesh.materials.append(materials[k])
        obj=add(mesh,(0,0,-10))
        obj.hide_render=True
        obj.hide_set(True,view_layer=scene.view_layers[0])
    plane=bpy.data.meshes.new('Floor')
    plane.from_pydata([(-60,-60,0),(60,-60,0),(60,60,0),(-60,60,0)],[],[(0,1,2,3)])
    floor=bpy.data.materials.new('Studio grey')
    floor.diffuse_color=(.115,.128,.145,1)
    plane.materials.append(floor)
    add(plane,(0,0,-.02))
    scene.world=bpy.data.worlds.new('Overcast fill')
    scene.world.color=(.53,.61,.73)
    sun=add(bpy.data.lights.new('Soft sun','SUN'),(-8,-9,12))
    sun.data.energy=3
    sun.data.angle=.3
    sun.rotation_euler=(-sun.location).to_track_quat('-Z','Y').to_euler()
    for y in (-7,7):
        soft=add(bpy.data.lights.new('Stripbox','AREA'),(0,y,10))
        soft.data.shape='RECTANGLE'
        soft.data.size=38
        soft.data.size_y=2.5
        soft.data.energy=3300
    camera=add(bpy.data.cameras.new('Vehicle overview'),(0,-39,22))
    camera.rotation_euler=(Vector((0,0,1.4))-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO'
    camera.data.ortho_scale=43
    scene.camera=camera
    scene.render.engine='CYCLES'
    scene.cycles.samples=6
    scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage=1920,720,100
    scene.render.filepath='//../../../artifacts/'+dst.name+'/studio.png'
    bpy.data.libraries.write(str(here/('Armour.blend' if air else 'Vehicles.blend')),{scene},fake_user=True,compress=True,path_remap='RELATIVE_ALL')
    scene.render.filepath=str(dst/'studio.png')
    result.update(placed=len(inspected),meshes=len(scene.objects))
    bpy.ops.render.render(scene=scene.name,write_still=True)
