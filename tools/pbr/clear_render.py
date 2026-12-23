"""Path trace the two controlled studies for each mission in a dedicated background Blender."""
import bpy,sys
from pathlib import Path
assert bpy.app.background
here=Path(__file__).resolve().parent
out=here.parents[1]/'artifacts/pbr-clear01'
for mission in map(int,sys.argv[sys.argv.index('--')+1:]):
    bpy.ops.wm.open_mainfile(filepath=str(here/f'Clear-{mission:02}.blend'),load_ui=False)
    for im in bpy.data.images:
        if im.source=='FILE' and im.filepath:
            assert Path(bpy.path.abspath(im.filepath)).is_file(),im.filepath
    for side in ['Before','After']:
        tag=f'M{mission}-wide-{side}'
        s=bpy.data.scenes[tag]
        assert all(obj.active_material.name.split()[-1]==side for obj in s.objects if obj.type=='MESH')
        s.render.threads_mode='FIXED'
        s.render.threads=6
        s.cycles.device='CPU'
        s.cycles.samples=8
        s.render.filepath=str(out/(tag+'.png'))
        bpy.ops.render.render(scene=s.name,write_still=True)
        print('Finished',tag,flush=True)
