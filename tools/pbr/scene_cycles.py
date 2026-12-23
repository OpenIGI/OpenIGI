"""Use the same game camera, visible UVs and HD keys with a controlled Cycles light rig."""
import bpy,numpy as np,math,csv,json,hashlib
from mathutils import Vector
from pathlib import Path
here=Path(__file__).parent
root=here.parents[1]
assets=root/'apps/OpenIGI.Composition/Assets/Pbr'
art=root/'artifacts'
out=art/'pbr-views01'
refine=globals().get('clear_pair',False)
def read(name):
    with (here/name).open(encoding='utf-8-sig') as file:return list(csv.DictReader(file))
slots={r['Key']:r for r in read('world-bindings.csv')+read('model-bindings.csv') if int(r['Mission'])==mission and r['Action']!='effects'}
audit={r['Key']:r for r in read('igi1-hd.csv') if r['Check']=='Terrain atlas'}
geo=np.load(out/f'M{mission}.npz')
if refine:
    out=art/'pbr-clear01'
    out.mkdir(exist_ok=True)
    review={(r['Archive'],r['Entry']):r for r in read('clear-materials.csv')}
    uvcheck=[]
fx,fy,*origin=geo['lens']
assert abs(fy/fx-16/9)<.001

meshes={}
def build(hd):
    suffix=('Before' if hd else 'After') if refine else ('HD' if hd else 'PBR')
    tag=f'M{mission}-wide-{suffix}'
    scene=bpy.data.scenes.new(tag)
    scene.render.engine='CYCLES'
    scene.cycles.samples=12
    scene.cycles.max_bounces=5
    scene.cycles.transparent_max_bounces=12
    scene.cycles.use_denoising=True
    scene.cycles.seed=42
    scene.cycles.sample_clamp_indirect=10
    if any(d.type=='OPTIX' for d in prefs.get_devices_for_type('OPTIX')):
        prefs.compute_device_type='OPTIX'
        for d in prefs.devices:d.use=d.type=='OPTIX'
        scene.cycles.device='GPU'
    scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage=1152,648,100
    scene.render.filepath=str(out/(tag+'.png'))
    if refine:
        scene.render.filepath='//../../artifacts/pbr-clear01/'+tag+'.png'
        scene.render.resolution_percentage=75
    scene.render.image_settings.file_format='PNG'
    scene.view_settings.view_transform='AgX'
    scene.world=bpy.data.worlds.new('Cool open sky')
    scene.world.color=(.52,.62,.8)
    scene.world.use_nodes=True
    sky=scene.world.node_tree
    env=sky.nodes.get('Background')
    env.inputs['Strength'].default_value=1.2
    direction=sky.nodes.new('ShaderNodeTexCoord')
    axes=sky.nodes.new('ShaderNodeSeparateXYZ')
    angle=sky.nodes.new('ShaderNodeMath')
    angle.operation='ABSOLUTE'
    ramp=sky.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color=(1.03,1.08,1.13,1)
    ramp.color_ramp.elements[1].color=(.22,.36,.63,1)
    ramp.color_ramp.elements[1].position=.87
    for j,node in enumerate((ramp,angle,axes,direction)):node.location=(-540-j*260,100)
    sky.links.new(direction.outputs['Normal'],axes.inputs[0])
    sky.links.new(axes.outputs['Z'],angle.inputs[0])
    sky.links.new(angle.outputs[0],ramp.inputs[0])
    sky.links.new(ramp.outputs[0],env.inputs['Color'])
    def obj(data,name=''):
        o=bpy.data.objects.new(name or data.name,data)
        scene.collection.objects.link(o)
        return o
    lens=bpy.data.cameras.new('Game projection')
    lens.sensor_fit='HORIZONTAL'
    lens.sensor_width=36
    lens.lens=18*fx
    lens.clip_start=.035
    lens.clip_end=4096
    scene.camera=obj(lens)
    scene.camera.rotation_euler.x=math.pi/2
    scene['IGI origin']=list(origin)
    sun=bpy.data.lights.new('Directional light','SUN')
    sun.energy=3.6
    sun.angle=.05
    sun.color=(1,.855,.7)
    obj(sun).rotation_euler=Vector((.12,-1,-.46)).to_track_quat('-Z','Y').to_euler()
    if refine and mission==14:
        # A controlled ceiling panel in the indoor study. No outdoor sun.
        sun.energy=0
        env.inputs['Strength'].default_value=.06
        lamp=bpy.data.lights.new('Soft ceiling panel','AREA')
        lamp.shape='RECTANGLE'
        lamp.size,lamp.size_y=2.4,.85
        lamp.energy=95
        obj(lamp).location=(0,1.3,1.05)
    def material(k):
        tile=k in audit
        ref=audit[k] if tile else slots[k]
        archive=f'missions/location0/level{mission}/terrain/terrain.tex' if tile else ref['Archive']
        path=assets/('Terrain' if tile else k)
        variants=json.loads((path/'variants.json').read_text())
        v,=[v for v in variants if v['Archive']==archive and str(v['Entry'])==ref['Entry']]
        assert v['Source']==ref['Pixels' if tile else 'Source'] and v['Png']==ref['Hash' if tile else 'Png']
        folder=path/v['Source']
        if v.get('Revision'):folder=folder/f"v{v['Revision']}"
        m=bpy.data.materials.new(k+' '+suffix)
        m.use_nodes=True
        m['HD SHA256']=v['Source']
        m['Archive']=archive
        if refine:
            study=review[archive,str(v['Entry'])]
            assert study['Source']==v['Source'] and study['Png']==v['Png']
            m['Finish']=study['Profile']
            m['Revision']=study['Prior' if hd else 'Current']
            folder=assets/m['Revision']
        tree=m.node_tree
        link=tree.links.new
        bs=tree.nodes.get('Principled BSDF')
        bs.inputs['Roughness'].default_value=.9 if tile else .6
        def image(name,y):
            source=art/'material-audit'/ref['Image'] if name=='Png' else folder/(name+'.png')
            expected=study['Prior'+name] if refine and hd else v[name]
            assert hashlib.sha256(source.read_bytes()).hexdigest().upper()==expected,source
            t=tree.nodes.new('ShaderNodeTexImage')
            t.location=(-980,y)
            t.image=bpy.data.images.load(str(source),check_existing=False)
            t.image.colorspace_settings.name='sRGB' if name in ('Png','Base') else 'Non-Color'
            t.image.alpha_mode='CHANNEL_PACKED'
            if tile:t.extension='EXTEND'
            return t.outputs
        base=image('Png' if hd and not refine else 'Base',450)
        link(base[0],bs.inputs['Base Color'])
        if not tile and (k.endswith('argb8888') or ref['Blend']=='Translucent'):
            link(base[1],bs.inputs['Alpha'])
        if not hd or refine:
            normal=tree.nodes.new('ShaderNodeNormalMap')
            normal.location=(-470,-290)
            link(image('Normal',-155)[0],normal.inputs['Color'])
            link(normal.outputs[0],bs.inputs['Normal'])
            split=tree.nodes.new('ShaderNodeSeparateColor')
            split.location=(-480,60)
            link(image('ORM',143)[0],split.inputs[0])
            link(split.outputs[1],bs.inputs['Roughness'])
            link(split.outputs[2],bs.inputs['Metallic'])
        if k=='252_01_1':
            link(base[0],bs.inputs['Emission Color'])
            bs.inputs['Emission Strength'].default_value=2.8
        if v.get('EmissionBounds'):
            u0,u1,v0,v1,w0,w1=[x/255 for x in v['EmissionBounds']]
            uv=tree.nodes.new('ShaderNodeTexCoord')
            uv.location=(-1730,-850)
            sep=tree.nodes.new('ShaderNodeSeparateXYZ')
            sep.location=(-1480,-850)
            link(uv.outputs['UV'],sep.inputs[0])
            def op(code,a,b,x,y):
                n=tree.nodes.new('ShaderNodeMath')
                n.location=(x,y)
                n.operation=code
                link(a,n.inputs[0])
                if isinstance(b,float):n.inputs[1].default_value=b
                else:link(b,n.inputs[1])
                return n.outputs[0]
            def band(t,a,b,y):
                return op('MULTIPLY',op('GREATER_THAN',t,a,-1250,y),op('LESS_THAN',t,b,-1250,y-185),-1040,y)
            uvspan=band(sep.outputs['X'],u0,u1,-620)
            hi=band(sep.outputs['Y'],1-v1,1-v0,-1000)
            lo=band(sep.outputs['Y'],1-w1,1-w0,-1380)
            mask=op('MULTIPLY',uvspan,op('MAXIMUM',hi,lo,-840,-1200),-630,-900)
            bs.inputs['Emission Color'].default_value=(1,.91,.59,1)
            link(op('MULTIPLY',mask,18.,-410,-820),bs.inputs['Emission Strength'])
        return m
    count=0
    for k in geo.files:
        if k=='lens':continue
        v=geo[k]
        count+=len(v)//3
        if hd:
            mesh=bpy.data.meshes.new(k)
            mesh.from_pydata(v[:,[0,2,1]].tolist(),[],np.arange(len(v)).reshape(-1,3).tolist())
            mesh.update()
            uv=mesh.uv_layers.new(name='HD')
            uv.data.foreach_set('uv',np.column_stack((v[:,3],1-v[:,4])).astype(np.float32).ravel())
            if refine:
                coords=np.empty(len(v)*2,dtype='f')
                uv.data.foreach_get('uv',coords)
                st=coords.reshape(-1,3,2)
                assert np.isfinite(st).all() and np.allclose(st.reshape(-1,2)[:,0],v[:,3])
                assert np.allclose(st.reshape(-1,2)[:,1],1-v[:,4])
                a,b=st[:,1]-st[:,0],st[:,2]-st[:,0]
                area=a[:,0]*b[:,1]-a[:,1]*b[:,0]
                uvcheck.append([mission,k,len(area),int((abs(area)<1e-10).sum()),int((area<0).sum())])
            mesh.materials.append(material(k))
            meshes[k]=mesh
            obj(mesh,k)
        else:
            other=obj(meshes[k],k)
            other.material_slots[0].link='OBJECT'
            other.material_slots[0].material=material(k)
    scene['Triangles']=count
    return scene

prefs=bpy.context.preferences.addons['cycles'].preferences
scenes=[build(hd) for hd in (True,False)]
target=here/(('Clear' if refine else 'Landscape')+f'-{mission:02}.blend')
bpy.data.libraries.write(str(target),set(scenes),fake_user=True,compress=True,path_remap='RELATIVE_ALL')
result=dict(mission=mission,keys=len(geo.files)-1,tiles=sum(k in audit for k in geo.files),triangles=scenes[0]['Triangles'])
geo.close()
if refine:
    with (out/f'M{mission}-uv.csv').open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(['Mission','Slot','Triangles','Collapsed','NegativeArea'])
        w.writerows(uvcheck)
    result['collapsed']=sum(r[3] for r in uvcheck)
if globals().get('render_views',True):
    for s in scenes:
        if refine:s.render.filepath=str(out/(s.name+'.png'))
        bpy.ops.render.render(scene=s.name,write_still=True)
