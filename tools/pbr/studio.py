"""Execute in Blender MCP after Prepare-HD.ps1 with the selected mission number."""
from pathlib import Path
import bpy
import hashlib
import csv
import json
import numpy as np
import runpy
import struct
import zlib
from mathutils import Vector

here=Path(__file__).parent
root=here.parent.parent
mission=globals().get('mission',1)
source=root/'artifacts/pbr-audit'/str(mission)
out=root/'apps/OpenIGI.Composition/Assets/Pbr'
cliffs=globals().get('cliffs',False)
atlas=globals().get('atlas',False)
ground=atlas or globals().get('ground',False)
props=globals().get('props',0)
office=props or globals().get('office',False)
refine=office or globals().get('refine',False)
if office:
    source=source.with_name('1-office')
if refine and (mission!=1 or cliffs):
    raise ValueError('The revised finishes use Mission 1 UVs.')
stock=globals().get('stock',False)
sheds=globals().get('sheds',False)
if sheds:
    source=source.with_name(str(mission)+'-sheds')
if stock:
    source=source.with_name(str(mission)+'-stock')
fixtures=globals().get('fixtures',False)
yard=globals().get('yard',False)
if yard:
    source=source.with_name(str(mission)+'-yard')
if fixtures:
    source=source.with_name(str(mission)+'-fixtures')
casings=globals().get('casings',False)
campaign=6 if casings else globals().get('campaign',0)
rows=[] if cliffs or ground or campaign else json.loads((source/'slots.json').read_text())
finish=runpy.run_path(str(here/'finishes.py'))['finish']
if refine:
    finish=runpy.run_path(str(here/'mission1.py'))['finish']
names={1:['Fractured apron','Cast wall','Spalled fascia','Fine concrete return',
          'Grey washed boards','Painted steel and hex head','Weathered zinc wire'],
       2:['Enamel louvres','Tensioned canvas','Tyre and steel wheel','Windscreen'],
       3:['Pitted foundation'],4:['Pale fence planks','Shed siding'],5:['Weathered perimeter wall'],
       6:['Green freight ribs'],8:['Printed kraft board','Folded carton','Tensioned canvas'],
       7:['Cabin skin','Burnt tail','Scorched boom','Striped asphalt','Snow crust','Pine needles','Broken fuselage'],
       9:['Oxidised roof sheets'],10:['Green wagon planks','Rail heads and sleepers'],
       11:['Pine needles'],12:['Frosted blocks','Coping edge','Enamel wall light','Pressed tread'],
       13:['Broadleaf crown','Office ribbon windows'],
       14:['Stone paving','Slab floor','Formed panels','Crate timbers','Corner iron','Cast wall']}[mission]

if office:
    names=['Oiled oak parquet','Painted plaster and skirting','Acoustic ceiling','Powder-coated casing',
           'Tube and reflector','Laminate desktop','Desk edge','Drawer and handle','Veneer and kickplate',
           'Graphite lamp shade and foot','Desk lamp opal tubes']
if props:
    module=runpy.run_path(str(here/'office_props.py'))
    selections=module['groups'][props]
    sourceRows=json.loads((source/'props.json').read_text())
    rows=[sourceRows[k] for k in selections]
    names=list(selections.values())
    finish=module['finish']
if sheds:
    names={4:['Grey barn boards','Split planking'],8:['Oxide cap','Snowy crate','Rusted steel siding']}[mission]
if stock:
    names=['Wheel and axle','Dark steel edge','Bearing housing']
if yard:
    names={1:['Barbed strand'],2:['Defensive revetment','Tank end','Cargo doors'],6:['Bonded brick'],
           8:['Painted drum','Snowline and coping','Apron slab','Bed recess','Drop side','Canvas reverse','Lettered board'],
           9:['Green return','Stained boards'],10:['Blue ribs','Platform face','Hanging cable','Dark underframe']}[mission]
if fixtures:
    names={12:['Lamp housing','Twin tubes','Ceiling board','Two-tone lining','Red trim','Column'],
           14:['Blast door and hinge','Door lintel']}[mission]
if cliffs or ground:
    # Each slot is paired with an inspected reference. Only atlas pages with matching
    # dimensions, channel order, texel hash and the same UV layout can share its finish.
    terrainStudies={
      3:['M3.3','M3.4','M5.5','M3.6','M2.11','M3.12','M3.13'],
      1:['M3.7','M3.8','M3.9','M3.10','M1.14','M1.15'],
      7:['M7.0','M7.1','M7.8','M7.9','M8.11'],
      6:['M6.16','M6.17']}
    if atlas:
        module=runpy.run_path(str(here/'atlas_finishes.py'))
        selected=module['studies'][mission]
        finish=module['finish']
    else:
        selected=terrainStudies[mission]
    if refine:
        selected=['M1.14','M1.15']
    with (here/'igi1-hd.csv').open(encoding='utf-8-sig') as file:
        catalog={r['Key']:r for r in csv.DictReader(file) if r['Check']=='Terrain atlas'}
    names=[catalog[k]['Guess'] for k in selected]
    source=root/'artifacts/material-audit'
    with (root/'artifacts/pbr-audit/current.csv').open(encoding='utf-8-sig') as audit:
        verified={r['Key']:r for r in csv.DictReader(audit) if r['Key'] in catalog}
    for key in selected:
        item=verified[key]
        assert item['State']=='verified' and item['BGRA']==catalog[key]['Pixels']
        # A sloping test patch with the four clamp edges and two triangles sharing the diagonal.
        a,b,c,d=[-2,-2,0,0,1],[2,-2,0,1,1],[2,2,2,1,0],[-2,2,2,0,0]
        rows.append(dict(item,Entry=int(item['Entry']),Source=item['BGRA'],Width=512,Height=512,
                         Model='Slope study',Slot=int(item['Entry']),Vertices=[a,b,c,a,c,d]))


if campaign:
    module=runpy.run_path(str(here/'world_finishes.py'))
    rows=module['batch'](campaign)
    names=[r['Id']+' '+r['Guess'] for r in rows]
    finish=module['finish']
    if casings:
        profiles=runpy.run_path(str(here/'reflectors.py'))
        rows=[next(r for r in module['batch']((i-1)//18+1) if int(r['Id'])==i) for i in (106,202,435)]
        names=[profiles['titles'][r['Key']] for r in rows]
        finish=profiles['finish']

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def png(path,values):
    # Explicit unassociated, top-down 8-bit data. Keep alpha even in fully transparent texels.
    def chunk(tag,data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data))
    h,w,c=values.shape
    header=struct.pack('>IIBBBBB',w,h,8,6 if c==4 else 2,0,0,0)
    raw=np.rint(np.clip(values,0,1)*255).astype('uint8')
    data=zlib.compress(b''.join(b'\0'+line.tobytes() for line in raw),6)
    if campaign:
        sub=raw.copy()
        sub[:,1:]-=raw[:,:-1]
        data=min(data,zlib.compress(b''.join(b'\1'+line.tobytes() for line in sub),3),key=len)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',header)+chunk(b'IDAT',data)+chunk(b'IEND',b''))


def material(row,title):
    key=row['Key']
    file=source/(catalog[key]['Image'] if cliffs or ground else key+'.png')
    if office or campaign:
        file=root/'artifacts/material-audit'/row['Image']
    assert digest(file)==row['Png']
    art=bpy.data.images.load(str(file),check_existing=False)
    art.alpha_mode='CHANNEL_PACKED'
    w,h=art.size
    assert (w,h)==(row['Width'],row['Height'])
    linear=np.empty(w*h*4,dtype=np.float32)
    art.pixels.foreach_get(linear)
    linear=linear.reshape(h,w,4)[::-1]
    # Byte images expose encoded values through pixels. Decode once before linear calibration.
    encoded=linear[:,:,:3].astype(float)
    rgb=np.where(encoded<=.04045,encoded/12.92,((encoded+.055)/1.055)**2.4)
    if campaign:
        layers=finish(row,rgb,linear[:,:,3])
        art.pack()
        control=bpy.data.materials.new('HD '+title)
        control.use_nodes=True
        t=control.node_tree
        texture=t.nodes.new('ShaderNodeTexImage')
        texture.location=(-540,320)
        texture.image=art
        bs=t.nodes.get('Principled BSDF')
        t.links.new(texture.outputs[0],bs.inputs['Base Color'])
        bs.inputs['Roughness'].default_value=.60
        controls.append(control)
    elif props:
        layers=finish(key,rgb,row['Png'],linear[:,:,3])
    else:
        layers=finish(key,rgb,row['Png']) if refine or atlas else finish(key,rgb)
    if key.startswith(('902_','905_','302_03_','401_23_','605_01_','216_01_','216_06_')):
        coverage=linear[:,:,3]
        inner=np.minimum.reduce([np.roll(coverage,d,a) for d in (-1,0,1) for a in (0,1)])
        flat=np.array([0.,0.,1.])
        blended=flat+(2*layers['Normal']-1-flat)*inner[:,:,None]
        layers['Normal']=.5+.5*blended/np.linalg.norm(blended,axis=-1,keepdims=True)
    rgb=layers['Base']
    layers['Base']=np.dstack((np.where(rgb<=.0031308,12.92*rgb,
                                      1.055*np.maximum(rgb,0)**(1/2.4)-.055),linear[:,:,3]))
    glass=key=='600_30_1_argb8888'
    target=out/key/row['Source']
    if cliffs or ground:
        target=out/'Terrain'/row['Source']
    file=target.parent/'variants.json'
    if refine:
        target=target/'v2'
    if casings:
        target=target/'v3'
    target.mkdir(exist_ok=True,parents=True)
    spec={k:row[k] for k in ('Entry','Archive','Source','Width','Height','Png','Model','Slot')}
    if campaign:
        spec.update(StudyId=int(row['Id']),Finish=row['Finish'])
    if refine:
        spec['Revision']=2
    if casings:
        spec.update(Revision=3,HousingOn=row['Model'],Finish=title)
    mat=bpy.data.materials.new(key+' • '+title)
    mat.use_nodes=True
    mat['Source']=row['Source']
    mat['HD archive']=row['Archive']
    mat['Slot']=str(row['Model'])+'/'+str(row['Slot'])
    mat.asset_mark()
    tree=mat.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.location=(160,390)
    tree.nodes.get('Material Output').location=(490,390)
    def node(kind,pos,label):
        n=tree.nodes.new('ShaderNode'+kind)
        n.location=pos
        n.label=label
        return n
    connect=tree.links.new
    uv=node('TexCoord',(-1130,180),'Original mesh UV')
    textures={}
    for channel,layer in layers.items():
        guides=here/'masks'/'M1-v2' if refine else here/'masks'
        if campaign:
            guides=guides/'world'/row['Id']
        if casings:
            guides=guides/'v3'
        path=target/(channel+'.png') if channel!='Mask' else guides/(key+'.png')
        path.parent.mkdir(exist_ok=True,parents=True)
        png(path,layer)
        if channel!='Mask':
            spec[channel]=digest(path)
        img=bpy.data.images.load(str(path),check_existing=False)
        img.name=key+' '+channel
        img.colorspace_settings.name='sRGB' if channel=='Base' else 'Non-Color'
        img.pack()
        label={'ORM':'AO • Roughness • Metallic','Normal':'Tangent +Y','Base':'Dry albedo • sRGB',
               'Mask':'Paint guide • '+title}[channel]
        t=node('TexImage',(-840,500-len(textures)*320),label)
        t.image=img
        if ground or cliffs:
            t.extension='EXTEND'
        t.width=285
        connect(uv.outputs['UV'],t.inputs['Vector'])
        textures[channel]=t
    connect(textures['Base'].outputs['Color'],bs.inputs['Base Color'])
    if glass:
        bs.inputs['Transmission Weight'].default_value=1
        bs.inputs['IOR'].default_value=1.5
    elif key=='400_15_1_argb8888':
        pane=node('Math',(-325,-525),'Opaque painted bars, transmitting panes')
        pane.operation='LESS_THAN'
        pane.inputs[1].default_value=.98
        connect(textures['Base'].outputs['Alpha'],pane.inputs[0])
        connect(pane.outputs[0],bs.inputs['Transmission Weight'])
        bs.inputs['IOR'].default_value=1.5
    elif key.endswith('_argb8888') or (campaign and row['Blend']=='Translucent'):
        connect(textures['Base'].outputs['Alpha'],bs.inputs['Alpha'])
        if campaign: control.node_tree.links.new(texture.outputs['Alpha'],control.node_tree.nodes.get('Principled BSDF').inputs['Alpha'])
    if key=='252_01_1':
        connect(textures['Base'].outputs['Color'],bs.inputs['Emission Color'])
        bs.inputs['Emission Strength'].default_value=2.8
    # Match the lamp's casing to the model. The same image on a different
    # fitting (e.g. the garage ceiling strip) may itself be the light source.
    housings={'216_04_1':'216_01_1','216_05_1':'216_01_1','206_04_1':'226_01_1',
              '316_01_1':'316_01_1','316_02_1':'316_01_1'}
    if key in housings:
        spec['HousingOn']=housings[key]
    if key in ('236_01_1','316_04_1','216_03_1'):
        # UNORM8 U interval followed by up to two V intervals. Outside these the fitting is lit.
        spec['EmissionBounds']={'236_01_1':[74,255,166,224,166,224],
                                '316_04_1':[0,255,44,100,174,225],
                                '216_03_1':[9,246,61,108,155,201]}[key]
        bs.inputs['Emission Color'].default_value=(1,.883,.57,1)
        strength=node('Math',(-310,-465),'Luminous insert only')
        strength.operation='MULTIPLY'
        strength.inputs[1].default_value=4
        connect(textures['Mask'].outputs[0],strength.inputs[0])
        connect(strength.outputs[0],bs.inputs['Emission Strength'])
    normal=node('NormalMap',(-340,120),'OpenGL tangent space')
    connect(textures['Normal'].outputs[0],normal.inputs['Color'])
    connect(normal.outputs[0],bs.inputs['Normal'])
    split=node('SeparateColor',(-350,-155),'Red reserved for ambient occlusion')
    connect(textures['ORM'].outputs[0],split.inputs[0])
    connect(split.outputs[1],bs.inputs['Roughness'])
    connect(split.outputs[2],bs.inputs['Metallic'])
    tree.nodes.active=textures['Mask']
    variants=json.loads(file.read_text()) if file.exists() else []
    if casings:
        # Revise existing opt-ins only. Preserve every archive, model, and slot identifier.
        with (here/'world-evidence.csv').open(encoding='utf-8-sig') as f:
            bindings={(v['Archive'],v['Entry']) for v in csv.DictReader(f) if v['Key']==key and
                      v['Source']==row['Source'] and v['Png']==row['Png'] and v['Model']==row['Model']}
        assert bindings
        changed=set()
        for v in variants:
            pair=v['Archive'],v['Entry']
            if pair not in bindings:continue
            assert all(v[f]==spec[f] for f in ('Width','Height','Source','Png','StudyId'))
            for f in ('Revision','HousingOn','Finish','Base','Normal','ORM'):v[f]=spec[f]
            changed.add(pair)
        assert changed==bindings
        file.write_text(json.dumps(variants,indent=2)+'\n')
        return mat
    entries=[spec]
    if cliffs or ground:
        entries=[]
        for k,r in catalog.items():
            if refine and k!=key:
                continue
            extraHits={'M3.17','M4.13','M5.14','M5.17','M8.0','M10.17'}
            if r['Packs']=='14' or r['Pixels']!=row['Source'] or int(r['Entry'])!=row['Entry']:
                continue
            if not r['Inspector'] and k not in extraHits:
                group='01' if r['Packs'] in ('1','7','8') else '02'
                if not (root/f"artifacts/pbr-atlas-hd{group}/M{r['Packs']}.f000095.bmp").is_file():
                    continue
            ref=verified[k]
            assert ref['State']=='verified' and ref['BGRA']==row['Source'] and ref['Png']==digest(source/r['Image'])
            assert int(r['Width'])==w and int(r['Height'])==h
            entries.append(dict(spec,Archive=ref['Archive'],Png=ref['Png'],Study=key))
        assert entries
    pairs={(e['Archive'],e['Entry']) for e in entries}
    if not refine:
        # A legacy shared-tile export must not demote a mission-specific revision.
        keep={(v['Archive'],v['Entry']) for v in variants if v.get('Revision')}
        entries=[e for e in entries if (e['Archive'],e['Entry']) not in keep]
        pairs-=keep
    variants=[v for v in variants if (v['Archive'],v['Entry']) not in pairs]
    file.write_text(json.dumps(variants+entries,indent=2)+'\n')
    return mat


def mesh(name,verts,faces,uvs,mat,collection):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    data.update()
    uv=data.uv_layers.new(name='HD')
    for loop in data.loops:
        uv.data[loop.index].uv=uvs[loop.vertex_index]
    obj=bpy.data.objects.new(name,data)
    collection.objects.link(obj)
    data.materials.append(mat)
    return obj


def place(name,data,xyz,aim):
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    obj.location=xyz
    obj.rotation_euler=(Vector(aim)-Vector(xyz)).to_track_quat('-Z','Y').to_euler()
    return obj


scene=bpy.data.scenes.new({1:'Apron and tower',2:'Convoy',8:'Cargo'}.get(mission,names[0])+' • M'+str(mission))
if props or atlas:
    scene.name=names[0]+' • study'
scene.world=bpy.data.worlds.new('Cool open shade')
scene.world.color=(.38,.43,.52)
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.use_denoising=True
scene.render.resolution_x=1536
scene.render.resolution_y=832
if office:
    scene.render.resolution_y=1224
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
cam=bpy.data.cameras.new('Studio orthographic')
cam.type='ORTHO'
cam.ortho_scale=8.9 if len(rows)>2 else 4.65
scene.camera=place('Preview',cam,(0,-4,12),(0,0,0))
light=bpy.data.lights.new('Long raking key','AREA')
light.energy=1250
light.shape='DISK'
light.size=4
place('Raking key',light,(-5,2,4),(0,0,0))
slots=bpy.data.collections.new('Original model slots • metres • enable for UV inspection')
scene.collection.children.link(slots)
slots.hide_render=True
slots.hide_viewport=True
samples=bpy.data.collections.new('Dry finishes • repeat test')
scene.collection.children.link(samples)
report={}
authored={}
controls=[]
if campaign:
    scene.camera.location=(0,0,4.55)
    scene.camera.rotation_euler=(np.pi/2-1.55,0,0)
    cam.type='PERSP'
    cam.sensor_fit='HORIZONTAL'
    cam.sensor_width=36
    cam.lens=13.5
    scene.render.resolution_y=864
    scene.cycles.samples=6
    scene.name=f'Campaign {campaign:02} PBR'
    if casings:
        scene.name='Reflectors PBR'
        scene.cycles.samples=24
        scene.render.resolution_y=546
        cam.lens=25
    prefs=bpy.context.preferences.addons['cycles'].preferences
    if any(d.type=='OPTIX' for d in prefs.get_devices_for_type('OPTIX')):
        prefs.compute_device_type='OPTIX'
        for d in prefs.devices:d.use=d.type=='OPTIX'
        scene.cycles.device='GPU'
    light.type='SUN'
    light=bpy.data.lights[light.name]
    light.energy=3
    light.angle=.07
    next(o for o in scene.objects if o.type=='LIGHT').rotation_euler=(.44,-.86,-.22)
for i,row in enumerate(rows):
    key=row['Key']
    mat=material(row,names[i])
    authored[key]=mat
    verts=np.array(row['Vertices'])
    uv=np.column_stack((verts[:,3],1-verts[:,4]))
    faces=np.arange(len(verts)).reshape(-1,3)
    obj=mesh(key+' / '+row['Model']+' / '+str(row['Slot']),verts[:,:3].tolist(),
             faces.tolist(),uv.tolist(),mat,slots)
    a,b,c=uv[faces].transpose(1,0,2)
    det=(b-a)[:,0]*(c-a)[:,1]-(b-a)[:,1]*(c-a)[:,0]
    report[row['Id'] if campaign else key]=dict(triangles=len(faces),collapsed=int(sum(abs(det)<1e-8)),mirrored=int(sum(det<0)))
    # Centre one tile on the coupon with adjacent repeats visible on every edge.
    ratio=row['Width']/row['Height']
    r=.61/ratio
    corners=[(0,0),(1,0),(1,1),(0,1)] if cliffs or ground else [
             (.5-r,-.11),(.5+r,-.11),(.5+r,1.11),(.5-r,1.11)]
    sample=mesh(names[i],[(-1,-1,0),(1,-1,0),(1,1,0),(-1,1,0)],[(0,1,2,3)],
                corners,mat,samples)
    count=min(4,len(rows)-4*(i//4))
    sample.location=((i%4-(count-1)*.5)*2.16,(1.1 if i<4 else -1.1) if len(rows)>4 else 0,0)
    if campaign:
        position=(int(row['Id'])-1)%18
        sample.location=(2*(position%6)-5,2-2*(position//6),0)
        if casings:sample.location=(2*i-2,0,0)
        sample.scale=(.985,.985,1)
        for loop in sample.data.loops:
            sample.data.uv_layers.active.data[loop.index].uv=[(0,0),(1,0),(1,1),(0,1)][loop.vertex_index]
    if office and not props:
        count=min(4,len(rows)-4*(i//4))
        sample.location=((i%4-(count-1)*.5)*2.16,(1-i//4)*2.16,0)
tag=str(mission)+('-cliffs' if cliffs else '-ground' if ground else '-fixtures' if fixtures else '-yard' if yard else '')
if stock:
    tag+='-stock'
if sheds:
    tag+='-sheds'
if office:
    tag+='-office'
if props:
    tag+='-props'+str(props)
if atlas:
    tag=str(mission)+'-atlas'
if refine:
    tag+='-v2'
scene.render.filepath=str(root/f'artifacts/pbr-m{tag}-studio-v{globals().get("revision",4)}.png')
if campaign:
    label='Reflectors-v3' if casings else f'W{campaign:02}'
    scene.render.filepath=str(root/f'artifacts/pbr-{label}-PBR.png')
    hd=scene.copy()
    hd.name='Reflectors HD' if casings else f'Campaign {campaign:02} HD'
    hd.render.filepath=str(root/f'artifacts/pbr-{label}-HD.png')
    hd.collection.children.unlink(samples)
    control=bpy.data.collections.new('HD control')
    hd.collection.children.link(control)
    for obj,mat in zip(samples.objects,controls):
        dup=obj.copy()
        dup.data=obj.data.copy()
        dup.data.materials[0]=mat
        control.objects.link(dup)
    assert len(samples.objects)==len(control.objects)==len(rows)
    bpy.data.libraries.write(str(here/f'{label}.blend'),{scene,hd},fake_user=True,compress=True)
    (here/f'{label}.json').write_text(json.dumps(report,indent=2))
    for study in (hd,scene):bpy.ops.render.render(scene=study.name,write_still=True)
else:
    bpy.data.libraries.write(str(here/f'M{tag}.blend'),{scene},fake_user=True,compress=True)
result=dict(scene=scene.name,slots=report)
