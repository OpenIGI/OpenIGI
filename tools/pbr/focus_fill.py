"""Light the occluded sides of the MCP-built mesh studies equally in both variants."""
from pathlib import Path
import bpy,csv
from mathutils import Vector
here=Path(__file__).parent
out=here.parents[1]/'artifacts/pbr-focus-fill01'
out.mkdir()
source=here/'Focus-fill.blend'
assert not source.exists()
bpy.ops.wm.read_factory_settings(use_empty=True)
prefs=bpy.context.preferences.addons['cycles'].preferences
if prefs.get_devices_for_type('OPTIX'):
    prefs.compute_device_type='OPTIX'
    for d in prefs.devices:d.use=d.type=='OPTIX'
scenes=[]
for r in csv.DictReader((here/'focus-placed.csv').open()):
    if r['Key'] not in ('614_01_1','601_03_1','702_01_1'):continue
    if r['Mission']=='8' and r['Key']=='614_01_1':continue
    names=[f"M{r['Mission']}-{r['Key']}-{r['Side']}-{mode}" for mode in ('HD','PBR')]
    with bpy.data.libraries.load(str(here/f"Focus-{r['Batch']}.blend")) as (src,dst):
        assert set(names)<=set(src.scenes)
        dst.scenes=names
    for s in dst.scenes:
        cam=s.camera
        assert s['Game camera']==r['Pose']
        dist=float(r['Depth'])
        bulb=bpy.data.lights.new('Inspection fill','POINT')
        bulb.energy=dist*dist*64
        bulb.shadow_soft_size=dist*.12
        ob=bpy.data.objects.new('Inspection fill',bulb)
        s.collection.objects.link(ob)
        ob.location=cam.location+cam.rotation_euler.to_matrix()@Vector((-.20*dist,.12*dist,-.05*dist))
        s.render.filepath=str(out/(s.name+'.png'))
        scenes.append(s)
assert len(scenes)==22
bpy.data.libraries.write(str(source),set(scenes),fake_user=True,compress=True)
for s in scenes:bpy.ops.render.render(write_still=True,scene=s.name)
