"""Close inspection of a servicing step, cockpit and helicopter poses."""
from flight import poses,sys,run,Path,np,math
def detail(m):
    def aim(tag,a,b):
        at=p+R@np.asarray(a)
        pos=p+R@np.asarray(b)
        f=(at-pos)/np.linalg.norm(at-pos)
        pose=' '.join(f'{v:.6f}' for v in [*pos,math.atan2(f[0],f[1]),math.asin(f[2])])
        return dict(model=k,instance=ix,angle=tag,pose=pose)
    for ix,k,p,R in poses(m):
        if k=='703_01_1' and m=='6':
            for j in range(3):
                at=(-1.25346,6.79868,1.47939+j*.53)
                yield aim('riser',at,(-1.69,6.81,at[2]+.03))
            yield aim('ladder',(-1.10,6.8,1.46),(-4.3,8.48,2.4))
            yield aim('engine',(.25,-8.7,2.22),(3.8,-13.7,3.8))
            yield aim('wing',(-3,0,2.3),(-7,1,7))
        if k=='709_01_1':
            yield aim('cabin',(0,1.1,.15),(7,7.8,2))
            yield aim('windows',(0,2.5,.3),(-4.6,5.1,1.2))
            yield aim('belly',(0,0,0),(-8,7,-4))
        if k=='700_01_1' and m=='6':
            yield aim('door',(.6,2,-1),(7,3,.6))
            yield aim('wheel',(2,-1.7,-3.3),(5.4,-1.8,-2.7))
            yield aim('pods',(3.6,-1.7,-2),(4.5,2,-1.8))
        if k=='614_01_1' and m=='7':
            yield aim('idler',(2.4,2.5,-.88),(5.1,3.4,.05))
            yield aim('deck',(0,.8,1.7),(3.8,1,5.3))
        if k=='702_01_1' and m=='3':
            yield aim('glass',(.1,6.7,3.36),(4.1,8.4,4.35))
            yield aim('intake',(.1,3,2.1),(4.1,9.3,2.1))

if __name__=='__main__':
    for m in sys.argv[3:]:run(Path(sys.argv[1]),sys.argv[2],m,detail)
