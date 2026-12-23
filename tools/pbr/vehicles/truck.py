"""Daylight and garage views of the transport truck. Use actual child attachments for wheels."""
from flight import poses,sys,run,Path,np,math
from capture import cameras
def inspect(m):
    if m!='1':
        yield from cameras(m)
        return
    ix,k,p,R=next(v for v in poses(m) if v[1]=='622_01_1')
    def aim(tag,eye,target):
        origin=p+R@np.asarray(eye)
        f=R@(np.asarray(target)-eye)
        pose=' '.join(f'{v:.6f}' for v in [*origin,math.atan2(f[0],f[1]),math.atan2(f[2],np.linalg.norm(f[:2]))])
        return dict(model=k,instance=ix,angle=tag,pose=pose)
    for tag,eye,target in [
        ('approach',(-1.83,5.85,1.88),(0,3.3,1.12)),
        ('front',(.37,5.93,1.49),(0,3.5,1.05)),
        ('bonnet',(-.74,4.52,2.1),(0,3.06,1.45)),
        ('lamp',(-1.47,4.74,1.04),(-.78,3.45,.89)),
        ('bumper',(.94,4.81,.68),(.18,3.63,.546)),
        ('driver',(-2.04,3.12,1.45),(-.89,1.82,1.19)),
        ('tyre',(-2.14,3.39,.69),(-1.04,2.83,.46)),
        ('fuel',(-2.09,1.33,.87),(-1.01,.5,.60)),
        ('canvas',(-2.08,.93,1.56),(-1.14,-.27,1.86)),
        ('left',(2.41,4.52,1.62),(.83,2.81,1.23)),
        ('windscreen',(.42,4.42,2.03),(0,2.37,1.8))]:
        yield aim(tag,eye,target)
if __name__=='__main__':
    for m in sys.argv[3:]:run(Path(sys.argv[1]),sys.argv[2],m,inspect)
