"""Crosshair inspection of the shared metal rail on the Mission 3 tug."""
import capture
from capture import art,math,np,sys,Path

def closeups(m):
    for line in (art/f'pbr-poses02/M{m}.log').read_text(errors='replace').splitlines():
        if 'World: HDPose ' not in line:continue
        ix,k,*coords=line.split('World: HDPose ')[1].split()
        if k!='618_01_1':continue
        origin=np.asarray(coords[:3],float)
        rotation=np.asarray(coords[3:],float).reshape(3,3)
        at=origin+rotation@np.array([-.533,.783,1.142])
        for offset in ((.01,-.02,.58),(.15,-.3,.50),(-.09,.19,.4)):
            eye=at+rotation@np.asarray(offset)
            f=(at-eye)/np.linalg.norm(at-eye)
            pose=' '.join(f'{v:.6f}' for v in [*eye,math.atan2(f[0],f[1]),math.asin(f[2])])
            yield dict(model=k,instance=ix,angle='rail',pose=pose)
        return

if __name__=='__main__':
    capture.run(Path(sys.argv[1]),'detail','3',closeups)
