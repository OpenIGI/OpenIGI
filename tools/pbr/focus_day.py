"""Repeat the dark exterior tests at 11:00 with the original camera and inspection ticks."""
from focus import *
stage=Path(sys.argv[1])
folder=art/('pbr-'+sys.argv[2])
folder.mkdir(exist_ok=True)
for m in sys.argv[3:]:
    plan=[{k:v for k,v in r.items() if k in ('Mission','Key','Model','Slot','Geometry','Instance','Side','Pose','Width','Height')}
          for r in records(here/'focus-placed.csv') if r['Batch']=='placedM'+m]
    plan.sort(key=lambda r:r['Key']!='716_01_1_argb8888')
    assert plan
    for mode in ('hd','live'):run(stage,folder,m,plan,mode,11)
