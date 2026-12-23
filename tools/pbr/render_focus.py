"""Render packed MCP studies in a separate background Blender session."""
from pathlib import Path
import bpy,sys
here=Path(__file__).parent
output=here.parents[1]/'artifacts/pbr-focus-cycles01'
output.mkdir(exist_ok=True)
for batch in sys.argv[sys.argv.index('--')+1:]:
    path=here/f'Focus-{batch}.blend'
    assert path.is_file()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    prefs=bpy.context.preferences.addons['cycles'].preferences
    if prefs.get_devices_for_type('OPTIX'):
        prefs.compute_device_type='OPTIX'
        for d in prefs.devices:d.use=d.type=='OPTIX'
    with bpy.data.libraries.load(str(path)) as (src,dst):
        dst.scenes=list(src.scenes)
    for scene in dst.scenes:
        assert scene.render.engine=='CYCLES' and scene.name.startswith('M')
        dest=output/(scene.name+'.png')
        if dest.exists():continue
        scene.render.filepath=str(dest)
        bpy.ops.render.render(write_still=True,scene=scene.name)
        assert dest.is_file()
