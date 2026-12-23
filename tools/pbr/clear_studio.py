"""Blender MCP. Create a separate editable surface library and export the controls for the baker.
With 'source' set to an edited profile .blend the values are read back from that library.
"""
from pathlib import Path
import bpy,runpy,json
here=Path(__file__).parent
controls=runpy.run_path(str(here/'clear_profiles.py'))['PROFILES']
labels=['Roughness','Wear contrast','Broad relief','Pigment contrast','Red','Green','Blue','Remove lighting']
prefix='Clear • '
if globals().get('source'):
    with bpy.data.libraries.load(str(source)) as (lib, selected):
        selected.materials=[k for k in lib.materials if k.startswith(prefix)]
    mats=selected.materials
else:
    mats=[]
    for family,values in controls.items():
        m=bpy.data.materials.new(prefix+family)
        m.use_nodes=True
        tree=m.node_tree
        bs=tree.nodes.get('Principled BSDF')
        bs.location=(140,280)
        tree.nodes.get('Material Output').location=(490,280)
        for i,(label,v) in enumerate(zip(labels,values)):
            val=tree.nodes.new('ShaderNodeValue')
            val.name=val.label=label
            val.outputs[0].default_value=v
            val.location=(-810+210*(i%2),300-(i//2)*160)
            if i==0:tree.links.new(val.outputs[0],bs.inputs['Roughness'])
        tint=tree.nodes.new('ShaderNodeCombineColor')
        tint.location=(-300,250)
        for j in range(3):tree.links.new(tree.nodes[labels[j+4]].outputs[0],tint.inputs[j])
        tree.links.new(tint.outputs[0],bs.inputs['Base Color'])
        m['Purpose']='Transfer parameters for clear_bake.py. The per-mesh PBR materials use baked maps.'
        mats.append(m)
    bpy.data.libraries.write(str(here/'Clear-Profiles.blend'),set(mats),fake_user=True,compress=True)
data={m.name[len(prefix):]:[round(m.node_tree.nodes[k].outputs[0].default_value,5) for k in labels] for m in mats}
assert set(data)==set(controls)
(here/'clear-profiles.json').write_text(json.dumps(data,indent=2,sort_keys=True)+'\n')
result={'profiles':len(data),'controls':labels}
