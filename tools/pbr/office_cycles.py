"""Camera-matched room in Blender. Run through MCP, optionally passing the authored studio materials."""
import bpy
import json
import math
from mathutils import Matrix, Vector
from pathlib import Path
import numpy as np

here=Path(__file__).parent
root=here.parents[1]
artifacts=root/'artifacts'
room=json.loads((artifacts/'pbr-audit/1-office/room.json').read_text())
authored=globals().get('authored',{})
variant='PBR' if authored else 'HD'
label=globals().get('label',variant)
scene=bpy.data.scenes.new('Office • '+variant)
scene.render.engine='CYCLES'
scene.cycles.samples=globals().get('samples',48)
scene.cycles.use_denoising=True
scene.cycles.max_bounces=8
scene.cycles.diffuse_bounces=5
scene.cycles.seed=42
scene.cycles.sample_clamp_indirect=12
prefs=bpy.context.preferences.addons['cycles'].preferences
if any(d.type=='OPTIX' for d in prefs.get_devices_for_type('OPTIX')):
    prefs.compute_device_type='OPTIX'
    for d in prefs.devices: d.use=d.type=='OPTIX'
    scene.cycles.device='GPU'
scene.render.resolution_x=1152
scene.render.resolution_y=648
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.filepath=str(artifacts/f'pbr-office-cycles-{label}.png')
scene.view_settings.view_transform='AgX'
scene.world=bpy.data.worlds.new('Night outside')
scene.world.color=(.006,.009,.021)
fx,fy,*origin=room['lens']
scene['IGI camera metres']=origin
scene['IGI yaw and pitch']=[-2.3545,-.1361]
assert abs(fy/fx-16/9)<1e-4
lens=bpy.data.cameras.new('IGI free camera')
lens.sensor_fit='HORIZONTAL'
lens.sensor_width=36
lens.lens=18*fx
lens.clip_start=.035
cam=bpy.data.objects.new('Camera • 22h',lens)
scene.collection.objects.link(cam)
cam.rotation_euler.x=math.pi/2
scene.camera=cam

def axes(yaw,pitch):
    s,c=math.sin(yaw),math.cos(yaw)
    v,u=math.sin(pitch),math.cos(pitch)
    return Matrix(((c,-s,0),(s*u,c*u,v),(-s*v,-c*v,u)))

# The surveyed room is relative to the primary camera. Rotate the desk camera into
# this same basis so the two renders share every surface and light.
reference=axes(-2.3545,-.1361)
desk=bpy.data.objects.new('Camera • desk',lens)
scene.collection.objects.link(desk)
desk.location=reference @ Vector([p-q for p,q in zip((5989.2,-13661.18,42583.16),origin)])
desk.rotation_euler=(reference @ axes(3.13,-.39).transposed() @ Matrix.Rotation(math.pi/2,3,'X')).to_euler()

def hd_material(key):
    m=bpy.data.materials.new('HD / '+key)
    m.use_nodes=True
    nodes=m.node_tree.nodes
    connect=m.node_tree.links.new
    bs=nodes.get('Principled BSDF')
    tex=nodes.new('ShaderNodeTexImage')
    tex.location=(-720,340)
    image=bpy.data.images.load(str(artifacts/'material-audit'/room['images'][key]),check_existing=False)
    image.colorspace_settings.name='sRGB'
    image.alpha_mode='CHANNEL_PACKED'
    image.pack()
    tex.image=image
    connect(tex.outputs['Color'],bs.inputs['Base Color'])
    bs.inputs['Roughness'].default_value=.60
    if key.endswith('argb8888'):
        if key.startswith('400_15'):
            # Thin pane with opaque muntins. The outdoor yard is outside this room study.
            cut=nodes.new('ShaderNodeMath')
            cut.operation='LESS_THAN'
            cut.inputs[1].default_value=.98
            cut.location=(-445,20)
            connect(tex.outputs['Alpha'],cut.inputs[0])
            connect(cut.outputs[0],bs.inputs['Transmission Weight'])
            inv=nodes.new('ShaderNodeMath')
            inv.operation='MULTIPLY_ADD'
            inv.location=(-440,-210)
            inv.inputs[1].default_value=-.48
            inv.inputs[2].default_value=.57
            connect(cut.outputs[0],inv.inputs[0])
            connect(inv.outputs[0],bs.inputs['Roughness'])
        else:
            connect(tex.outputs['Alpha'],bs.inputs['Alpha'])
    if key=='252_01_1':
        connect(tex.outputs['Color'],bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value=2.8
    return m

mats={}
for k in room['images']:
    m=authored[k].copy() if k in authored else hd_material(k)
    mats[k]=m
    if k in ('316_04_1','216_03_1'):
        # Identical physical emitters for both studies. Use the same two UV intervals
        # as the renderer. The HD texture remains on the reflector and case.
        tree=m.node_tree
        bs=tree.nodes.get('Principled BSDF')
        bs.inputs['Emission Color'].default_value=(1,.9066042,.58699185,1)
        uv=tree.nodes.new('ShaderNodeTexCoord')
        uv.location=(-1720,-760)
        sep=tree.nodes.new('ShaderNodeSeparateXYZ')
        sep.location=(-1480,-760)
        tree.links.new(uv.outputs['UV'],sep.inputs[0])
        def mathnode(op,x,y,a,b):
            n=tree.nodes.new('ShaderNodeMath')
            n.operation=op
            n.location=(x,y)
            tree.links.new(a,n.inputs[0])
            if isinstance(b,float): n.inputs[1].default_value=b
            else: tree.links.new(b,n.inputs[1])
            return n.outputs[0]
        u,v=sep.outputs['X'],sep.outputs['Y']
        desk_light=k=='216_03_1'
        bands=((61,108),(155,201)) if desk_light else ((44,100),(174,225))
        emit=[]
        for i,(lo,hi) in enumerate(bands):
            a=mathnode('GREATER_THAN',-1250,-680-390*i,v,1-hi/255)
            b=mathnode('LESS_THAN',-1250,-870-390*i,v,1-lo/255)
            emit.append(mathnode('MULTIPLY',-1000,-710-390*i,a,b))
        both=mathnode('ADD',-760,-860,*emit)
        if desk_light:
            left=mathnode('GREATER_THAN',-1250,-1480,u,9/255)
            right=mathnode('LESS_THAN',-1250,-1670,u,246/255)
            span=mathnode('MULTIPLY',-1000,-1540,left,right)
            both=mathnode('MULTIPLY',-760,-1300,both,span)
        power=mathnode('MULTIPLY',-480,-860,both,34.)
        tree.links.new(power,bs.inputs['Emission Strength'])

groups={}
for part in room['parts']:
    key=part['key']
    name=part['id']+' • '+part['model']
    if name not in groups:
        groups[name]=bpy.data.collections.new(name)
        scene.collection.children.link(groups[name])
    verts=np.array(part['vertices'])
    mesh=bpy.data.meshes.new(key+' • slot '+str(part['slot']))
    mesh.from_pydata(verts[:,[0,2,1]].tolist(),[],np.arange(len(verts)).reshape(-1,3).tolist())
    mesh.update()
    uv=mesh.uv_layers.new(name='HD')
    for loop in mesh.loops:
        p=verts[loop.vertex_index]
        uv.data[loop.index].uv=(p[3],1-p[4])
    mesh.materials.append(mats[key])
    obj=bpy.data.objects.new(mesh.name,mesh)
    groups[name].objects.link(obj)
    obj['Slot']=part['slot']
    obj['HD key']=key
project=here/f'M1-office-{variant}.blend'
bpy.data.libraries.write(str(project),{scene},fake_user=True,compress=True)
result=dict(scene=scene.name,desk=desk.name,parts=len(room['parts']),materials=len(mats),authored=len(authored),
            camera=lens.lens,device=scene.cycles.device,output=scene.render.filepath)
