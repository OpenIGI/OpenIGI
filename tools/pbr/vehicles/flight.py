"""Camera orbits in the local frame of each actual armoured vehicle and aircraft."""
from capture import art,Path,run,sys,math,np
def poses(m):
    for line in (art/f'pbr-poses02/M{m}.log').read_text(errors='replace').splitlines():
        if 'World: HDPose ' not in line:continue
        ix,k,*coords=line.split('World: HDPose ')[1].split()
        yield ix,k,np.asarray(coords[:3],float),np.asarray(coords[3:],float).reshape(3,3)

def cameras(m):
    seen=set()
    for ix,k,pos,R in poses(m):
        kind=k[:6]
        if kind in seen:continue
        if kind not in ['601_01','601_11','601_08','614_01','614_08','621_01','623_01','700_01','702_01','702_02','703_01','709_01','713_01','714_01']:continue
        seen.add(kind)
        n=k[:3]
        length,cy,cz={'700':(13,-1,-1.2),'709':(6,-1,.3),'713':(6,-1,.3),'702':(11,1,1.9 if kind=='702_01' else .2),
                      '703':(11,1,1.9),'714':(3,0,0),'621':(7,0,3.8)}.get(n,(5.5,0,.53))
        shots=[('front',1.22,1.58,.59,.22),('side',-1.63,.37,.31,0),('rear',-.95,-1.58,.61,-.45),
               ('nose',-.58,1.28,.27,.68)]
        if n=='700':shots[-1]=('cockpit',-.41,.94,.18,.54)
        if n in ['702','703']:shots[-1]=('canopy',-.51,.89,.34,.47)
        if n in ['614','623','601']:shots.append(('tracks',1.23,.62,.045,.15))
        if n=='714':shots=shots[:1]
        for tag,x,y,z,look in shots:
            eye=pos+R@np.array([length*x,cy+length*y,cz+length*z])
            at=pos+R@np.array([0,cy+length*look,cz if tag!='tracks' else -.76])
            f=at-eye
            f/=np.linalg.norm(f)
            pose=' '.join(f'{v:.6f}' for v in [*eye,math.atan2(f[0],f[1]),math.asin(f[2])])
            yield dict(model=k,instance=ix,angle=tag,pose=pose)

if __name__=='__main__':
    for m in sys.argv[3:]:run(Path(sys.argv[1]),sys.argv[2],m,cameras)
