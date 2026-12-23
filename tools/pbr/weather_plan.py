"""Recover candidate camera poses from the verified HD inspection mesh, without sampling any artwork."""
from survey import *
import math, numpy as np
keys=['400_02_1','600_03_1','401_11_1','409_09_1','319_10_1','319_10_1','713_02_1','600_03_1','608_01_1','322_01_1','902_01_1_argb8888','236_01_1','905_01_1_argb8888','463_04_1']
def plan(row,k):
    m=row['Mission']
    with np.load(art/'pbr-views01'/('M'+m+'.npz')) as file:
        origin=file['lens'][2:]
        xyz=file[k].astype(float).reshape(-1,3,5)[:,:,:3]
    yaw=float(row['Camera'].split()[3])
    assert float(row['Camera'].split()[-1])==0
    rot=np.array([[math.cos(yaw),-math.sin(yaw),0],[0,0,1],[math.sin(yaw),math.cos(yaw),0]])
    centre=xyz.mean(1)
    n=np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0])
    area=np.linalg.norm(n,axis=1)
    n/=np.maximum(1.e-10,area[:,None])
    gap=np.linalg.norm(centre,axis=1)
    facing=np.sum(-centre*n,axis=1)/np.maximum(.001,gap)
    score=np.minimum(area,12)*abs(facing)/np.maximum(2,gap)**2
    i=int(np.argmax(score))
    normal=n[i] if facing[i]>0 else -n[i]
    target=origin+centre[i]@rot
    normal=normal@rot
    tangent=np.cross([0,0,1],normal)
    if np.linalg.norm(tangent)<.01:tangent=np.cross([0,1,0],normal)
    tangent/=np.linalg.norm(tangent)
    d=np.clip(np.sqrt(area[i])*1.4,.85,3.8)
    def pose(angle):
        offset=d*(normal+angle*tangent)
        look=-offset/np.linalg.norm(offset)
        return ' '.join(f'{v:.6f}' for v in [*(target+offset),math.atan2(look[0],look[1]),np.clip(math.asin(look[2]),-1.54,1.54)])
    return pose(.10),pose(1.12)
out=[]
for row,k in zip(records(here/'scenes.csv'),keys,strict=True):
    m=row['Mission']
    wide=' '.join(row['Camera'].replace(',',' ').split()[1:4]+row['Camera'].split()[3::2])
    c,a=plan(row,k)
    if m=='1':c,a='5999.65 -13638.1 42582.62 -2.6 -.21','5992.36 -13657.91 42583.4 -2.3545 -.1361'
    if m=='2':a='30794.17 -9232.45 42831.09 2.073 .016'
    if m=='7':
        c='-1756.2 22249.3 42668.45 -1.15 -.49'
        a='-1766.0 22257.1 42671.2 -2.665 .10'
    if m=='8':
        wide='11228.8 35536.0 42796.74 -1.60 -.06'
        c='11224.0 35541.08 42795.96 3.14 -.2'
        a='11225.3 35541.12 42796.04 -2.025 -.16'
    if m=='11':a=plan(row,'401_11_1')[1]
    if m=='14':a='6032.99 -13667.41 42503.2 1.38 -.39'
    for view,pose in [('Wide',wide),('Close',c),('Angle',a)]:
        assert len(pose.split())==5
        out.append(dict(Mission=m,View=view,Pose=pose))
write(here/'weather-plan.csv',out)
