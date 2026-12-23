"""Blender MCP. Frame each inspected fixture from the same world pose and projection."""
from pathlib import Path
import bpy,math,hashlib,json,csv
import numpy as np
from mathutils import Matrix,Vector

here=Path(__file__).parent
root=here.parents[1]
art=root/'artifacts'
output=art/'pbr-focus-cycles01'
output.mkdir(exist_ok=True)
def rows(name):
    with (here/name).open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
allslots=rows('focus-meshes.csv')
data={(r['Mission'],r['Key']):r for tag in ('world','model') for r in rows(tag+'-evidence.csv') if r['Live']=='True'}
cameras=rows('focus-poses.csv')
controls=rows('focus-queue.csv')
cache={}
prefs=bpy.context.preferences.addons['cycles'].preferences
gpu=any(d.type=='OPTIX' for d in prefs.get_devices_for_type('OPTIX'))
if gpu:
    prefs.compute_device_type='OPTIX'
    for d in prefs.devices:d.use=d.type=='OPTIX'

def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def material(m,key,hd,light):
    row=data[m,key]
    path=root/'apps/OpenIGI.Composition/Assets/Pbr'/key
    v,=[a for a in json.loads((path/'variants.json').read_text()) if
         a['Archive']==row['Archive'] and a['Entry']==row['Entry'] and a['Source']==row['Source']]
    assert v['Png']==row['Png']
    path=path/v['Source']
    if v.get('Revision'):path=path/('v'+str(v['Revision']))
    mk=(m,key,hd,light)
    if mk in cache:return cache[mk]
    mat=bpy.data.materials.new(('HD ' if hd else 'PBR ')+key)
    mat.use_nodes=True
    mat['Source']=row['Source']
    mat['Archive']=row['Archive']
    tree=mat.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.location=(140,420)
    tree.nodes.get('Material Output').location=(490,420)
    link=tree.links.new
    def node(t,x,y):
        a=tree.nodes.new('ShaderNode'+t)
        a.location=(x,y)
        return a
    def channel(name,y):
        f=art/'material-audit'/row['Image'] if name=='Png' else path/(name+'.png')
        assert digest(f)==v[name]
        tex=node('TexImage',-840,y)
        tex.image=bpy.data.images.load(str(f),check_existing=False)
        tex.image.colorspace_settings.name='sRGB' if name in ('Png','Base') else 'Non-Color'
        tex.image.alpha_mode='CHANNEL_PACKED'
        assert tuple(tex.image.size)==(v['Width'],v['Height'])
        tex.image.pack()
        return tex.outputs
    base=channel('Png' if hd else 'Base',450)
    link(base[0],bs.inputs['Base Color'])
    if key=='600_30_1_argb8888':
        bs.inputs['Transmission Weight'].default_value=1
        bs.inputs['IOR'].default_value=1.5
    elif key.endswith('argb8888') or row['Blend']=='Translucent':
        link(base[1],bs.inputs['Alpha'])
    bs.inputs['Roughness'].default_value=.60
    if not hd:
        normal=node('NormalMap',-410,-270)
        link(channel('Normal',-185)[0],normal.inputs['Color'])
        link(normal.outputs['Normal'],bs.inputs['Normal'])
        split=node('SeparateColor',-350,90)
        link(channel('ORM',120)[0],split.inputs[0])
        link(split.outputs[1],bs.inputs['Roughness'])
        link(split.outputs[2],bs.inputs['Metallic'])
    if light:
        # Keep the physical light source fixed in the two Cycles studies.
        bs.inputs['Emission Color'].default_value=(1,.89,.66,1)
        if key=='316_04_1':
            uv=node('TexCoord',-1670,-670)
            sep=node('SeparateXYZ',-1450,-670)
            link(uv.outputs['UV'],sep.inputs[0])
            def op(code,x,y,a,b):
                n=node('Math',x,y)
                n.operation=code
                link(a,n.inputs[0])
                if isinstance(b,float):n.inputs[1].default_value=b
                else:link(b,n.inputs[1])
                return n.outputs[0]
            bands=[]
            for j,(lo,hi) in enumerate([(44,100),(174,225)]):
                y=-660-390*j
                a=op('GREATER_THAN',-1200,y,sep.outputs[1],1-hi/255)
                b=op('LESS_THAN',-1200,y-185,sep.outputs[1],1-lo/255)
                bands.append(op('MULTIPLY',-1000,y,a,b))
            link(op('MULTIPLY',-500,-720,op('MAXIMUM',-745,-720,*bands),14.),bs.inputs['Emission Strength'])
        else:bs.inputs['Emission Strength'].default_value=22.
    cache[mk]=mat
    return mat

def object_in(s,block,name):
    ob=bpy.data.objects.new(name,block)
    s.collection.objects.link(ob)
    return ob

def build(r,hd,template=False):
    m,k,model=r['Mission'],r['Key'],r['Model']
    label=f"M{m}-{k}-"+('studio' if template else r['Side'])+('-HD' if hd else '-PBR')
    s=bpy.data.scenes.new(label)
    s.render.engine='CYCLES'
    s.cycles.samples=24
    s.cycles.seed=42
    s.cycles.max_bounces=6
    s.cycles.use_denoising=True
    s.cycles.sample_clamp_indirect=10
    if gpu:s.cycles.device='GPU'
    s.render.resolution_x,s.render.resolution_y,s.render.resolution_percentage=960,540,100
    s.render.filepath=str(output/(label+'.png'))
    s.render.image_settings.file_format='PNG'
    s.view_settings.view_transform='AgX'
    s.world=bpy.data.worlds.new('Studio fill')
    s.world.color=(.135,.152,.181)
    items=[x for x in allslots if x['Mission']==m and x['Model']==model]
    origin,=[x['Origin'] for x in items if x['Geometry']==r['Geometry'] and x['Key']==k][:1]
    items=[x for x in items if x['Origin']==origin]
    if template:
        orientation=np.eye(3)
    else:
        text=(art/f'pbr-poses02/M{m}.log').read_text()
        line,=[v for v in text.splitlines() if f"World: HDPose {r['Instance']} {model} " in v]
        t=np.array(line.split('HDPose ')[1].split()[2:],float)
        orientation=t[3:].reshape(3,3)
    verts=[]
    for item in items:
        key=item['Key']
        f=art/'pbr-audit/geometry'/(item['Geometry']+'.bin')
        assert digest(f)==item['Geometry']
        g=np.fromfile(f,'<f4').reshape(-1,5)
        xyz=g[:,:3]@orientation.T
        verts.append(xyz)
        mesh=bpy.data.meshes.new(key)
        mesh.from_pydata(xyz.tolist(),[],np.arange(len(g)).reshape(-1,3).tolist())
        mesh.update()
        uv=mesh.uv_layers.new(name='HD')
        uv.data.foreach_set('uv',np.column_stack((g[:,3],1-g[:,4])).astype(np.float32).ravel())
        light=key in ('208_02_1','316_04_1','324_01_1','455_04_1')
        mesh.materials.append(material(m,key,hd,light))
        ob=object_in(s,mesh,model+' / '+item['Slot']+' / '+key)
        ob['Slot']=int(item['Slot'])
        ob['Geometry']=item['Geometry']
    xyz=np.concatenate(verts)
    centre=Vector((xyz.max(0)+xyz.min(0))/2)
    span=max(.01,float(np.ptp(xyz,axis=0).max()))
    lamp=bpy.data.lights.new('Softbox','AREA')
    lamp.energy=span**2*16
    lamp.shape='DISK'
    lamp.size=span*1.35
    ob=object_in(s,lamp,'Key')
    ob.location=centre+Vector((.85,-1.2,.65))*span
    ob.rotation_euler=(centre-ob.location).to_track_quat('-Z','Y').to_euler()
    lens=bpy.data.cameras.new('Audit camera')
    lens.clip_start=.0001
    lens.sensor_fit='HORIZONTAL'
    lens.sensor_width=36
    cam=object_in(s,lens,'Camera')
    s.camera=cam
    if template:
        lens.type='ORTHO'
        lens.ortho_scale=span*1.58
        cam.location=centre+Vector((1.1,-1.6,.6))*span
        cam.rotation_euler=(centre-cam.location).to_track_quat('-Z','Y').to_euler()
    else:
        lens.lens=13.5
        a=np.array(r['Pose'].split(),float)
        yaw,pitch=a[3:]
        cy,sy,cp,sp=math.cos(yaw),math.sin(yaw),math.cos(pitch),math.sin(pitch)
        rot=Matrix(((cy,-sy,0),(-sy*sp,-cy*sp,cp),(-sy*cp,-cy*cp,-sp))).transposed()
        cam.location=a[:3]-t[:3]
        cam.rotation_euler=rot.to_euler()
        s['Game camera']=r['Pose']
    return s

def execute(batch):
    panels=[]
    if batch.startswith('placed'):
        selected=rows('focus-placed.csv')
        panels=[(r,False) for r in selected if r['Batch']==batch]
        assert panels
    elif batch=='fixtures':
        for r in cameras:
            if (r['Mission']=='1' or (r['Mission']=='3' and r['Model']=='455_06_1')):
                panels.append((r,False))
    else:
        seen=set()
        for r in controls:
            if r['Pass']!='model' or r['Geometry'] in seen:continue
            seen.add(r['Geometry'])
            panels.append((r,True))
    scenes=[build(r,h,template) for r,template in panels for h in (True,False)]
    bpy.data.libraries.write(str(here/('Focus-'+batch+'.blend')),set(scenes),fake_user=True,compress=True)
    return dict(scenes=[s.name for s in scenes],materials=len(cache))
result=execute(batch)
