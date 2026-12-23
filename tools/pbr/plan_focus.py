"""Select cameras using actual mission crosshair probes and verified replacement poses."""
from focus import *
targets=records(here/'focus-queue.csv')
plan=[]
for m in map(str,range(1,15)):
    places=poses(m)
    probes=records(art/f'pbr-focus-probe01/M{m}-probe.csv')
    for r in targets:
        if r['Mission']!=m or r['Pass']!='world':continue
        k=r['Key']
        choices=list(aim(r,places))
        hits={p['Pose'] for p in probes if p['Key']==k and p['Matched']=='True'}
        pairs=[v for v in choices if v['Pose'] in hits]
        if k=='316_03_1' or not any(p['Key']==k for p in probes):
            pairs=choices[:2]
        if not pairs:continue
        plan.append(pairs[0])
        angle=next((v for v in pairs[1:] if int(v['Side'])%2!=int(pairs[0]['Side'])%2),None)
        if angle:plan.append(angle)
write(here/'focus-poses.csv',plan)
print(len(plan),'angles covering',len(set((r['Mission'],r['Key']) for r in plan)),'bindings')
