"""M1 office details. Coordinates refer to the unmodified HD top mip, with Y down."""
import numpy as np

groups={
  1:{'205_04_1':'Desk foot trim','206_01_1':'Enamel locker face','206_02_1':'Locker side',
     '206_03_1':'Folded return','206_04_1':'Locker back','206_05_1':'Vent slats',
     '215_01_1':'Task chair and piston','222_01_1':'First aid cabinet'},
  2:{'216_01_1_argb8888':'Lamp cord','216_04_1':'Lamp pivot plate','216_05_1':'Brushed linkage',
     '216_06_1_argb8888':'Spring winding','217_01_1':'Telephone keys','217_02_1':'Telephone LCD',
     '217_03_1':'ABS phone shell','1216_01_1':'Twin outlet'},
  3:{'218_01_1':'Printed memo','218_02_1':'Pinned photograph','218_03_1':'Pinned drawing',
     '218_04_1':'Noticeboard frame','218_05_1':'Frame corner','218_06_1':'Pressed cork',
     '400_15_1_argb8888':'Window panes and enamel rails','252_01_1':'CRT face glass'},
  4:{'203_01_1':'Aged workstation ABS','203_03_1':'Workstation trim','203_04_1':'Speaker slots',
     '203_05_1':'Computer vents','203_06_1':'Keyboard and keycaps','203_07_1':'Keyboard front',
     '203_08_1':'Green indicator lens','203_12_1':'Grey monitor foot'}}

def finish(key,rgb,png,alpha):
    h,w=alpha.shape
    y,x=np.mgrid[:h,:w].astype(float)
    rng=np.random.default_rng(int(png[-12:],16))
    def field(rx,ry):
        radius=(np.fft.fftfreq(w)[None,:]*rx)**2+(np.fft.fftfreq(h)[:,None]*ry)**2
        f=np.fft.ifft2(np.fft.fft2(rng.normal(size=x.shape))*np.exp(-15*radius)).real
        return f/f.std()
    def sat(t):return np.clip(t,0,1)
    def line(v,c,r):return np.exp(-((v-c)/r)**2)
    def spot(u,v,a,b):return line(x,u,a)*line(y,v,b)
    def rect(l,r,t,b,s=1.3):
        return sat(.5+np.minimum.reduce([x-l,r-x,y-t,b-y])/s)
    def ellipse(u,v,a,b):
        return sat(.5+(1-((x-u)/a)**2-((y-v)/b)**2)*min(a,b)*.42)
    def mix(t,a,b):return a+(b-a)*t[:,:,None]
    def buttons(columns,rows,width,height):
        out=np.zeros_like(x)
        for u in columns:
            for v in rows:
                out=np.maximum(out,rect(u,u+width,v,v+height,2.4))
        return out
    fine=field(.68,.68)
    coarse=field(3.2,3.8)
    edge=np.minimum.reduce([x,w-1-x,y,h-1-y])
    mask=x*0
    metal=mask.copy()
    ao=1+mask
    z=.016*fine
    if key=='205_04_1':
        mask=line(y,29,9)
        rough=.537+.03*fine+.108*mask
        z+=.2*line(y,31,2)+.012*field(.9,10)
        rgb=rgb*.7+np.array([.012,.013,.014])
    elif key in ('206_01_1','206_02_1','206_03_1','206_04_1'):
        # Powder coat stays dielectric. Expose a narrow nick at selected bends only.
        fold,patch,base={
            '206_01_1':(line(edge,4,1.4),spot(54,246,24,7)+spot(202,249,25,5),.44),
            '206_02_1':(line(y,250,1.9),spot(88,251,31,3),.502),
            '206_03_1':(line(y,3,1)+line(y,29,1.4),spot(28,3,15,2),.405),
            '206_04_1':(line(x,117,1.2),spot(117,72,2,42),.546)}[key]
        metal=sat(patch*fold*(.4+.68*fine))
        mask=patch
        z+=.26*fold-.08*metal+.014*coarse
        rough=base+.03*fine+.16*patch-.232*metal
        if key=='206_01_1':
            bosses=ellipse(52,65,4.6,6)+ellipse(207,65,4.6,6)
            z+=1.38*bosses
            metal=sat(metal+bosses)
            rough-=.175*bosses
        rgb=mix(metal,rgb*np.array([.83,.88,.86]),np.array([.38,.394,.403]))
    elif key=='206_05_1':
        # Remove the painted white stripe across the slats, preserving the cap and end stops.
        phase=(y-6.8)%8
        mask=sat(1.6-line(phase,5,1.65)*1.8)*rect(1,126,6,254)
        metal=sat(.66*line(phase,1.2,.72)*mask)
        rgb=mix(mask,rgb*.22,np.array([.32,.34,.36])*(1+.024*fine[:,:,None]))
        z+=.68*mask-.42*line(phase,5,1.2)
        rough=.545-.22*metal+.024*fine
        ao-=.4*(1-mask)
    elif key=='215_01_1':
        mask=rect(126,226,223,248,3)
        metal=sat(mask+ellipse(42,70,21,30)*.49)
        z+=.076*field(2,2)+.6*ellipse(42,70,22,32)
        z-=.44*line(x,114,1.5)+.37*line(y,122,1.3)
        rgb=mix(mask,rgb*.82+.009,np.array([.49,.51,.51]))
        rough=.63+.046*fine-.413*metal
    elif key=='222_01_1':
        mask=rect(27,30,39,68,1.3)
        seam=line(x,63.5,1.6)+line(y,92,1.2)
        metal=mask
        z+=.76*mask-.48*seam
        rough=.458+.032*coarse+.063*seam-.162*metal
        rgb=mix(mask,rgb*.81,np.array([.37,.38,.38]))
    elif key=='216_01_1_argb8888':
        mask=sat(alpha*1.35)
        rough=.69+.023*fine
        z=.011*fine*mask
        rgb=rgb*.57+.009
    elif key=='216_06_1_argb8888':
        mask=rect(1,79,0,63)+rect(176,254,0,63)
        metal=mask*sat((alpha-.7)*4)
        rough=.375+.036*field(.6,5)
        z+=.16*(line(x,4,1)+line(x,179,1))
        rgb=rgb*.51+.087*metal[:,:,None]
    elif key=='216_04_1':
        mask=sum(ellipse(u,v,10,14) for u,v in [(23,23),(230,20),(75,226),(181,226)])
        metal=sat(.95-.55*mask-.19*line(edge,3,1))
        rough=.373+.036*field(.7,8)+.145*mask
        z+=1.15*mask+.021*field(.65,7)
        rgb=mix(mask,.27*rgb+np.array([.303,.319,.325]),np.array([.075,.079,.085]))
    elif key=='216_05_1':
        mask=line(edge,2,1.2)
        metal=1-.28*mask
        z+=.025*field(.6,8)+.14*mask
        rough=.318+.05*field(.8,8)+.064*mask
        rgb=.26*rgb+.34
    elif key=='217_01_1':
        screen=rect(28,130,10,23)
        mask=buttons([276,316,359],[132,151,170,189],35,14)
        mask+=buttons([178,418,462],[133,151,169,188],34,13)
        mask+=buttons([330,365,399,434,469],[5],29,27)
        ledges=buttons([169,210,252,293,335,377,419,460],[65,86,106],32,9)
        z+=1.14*mask+.42*ledges-.31*screen-.74*rect(11,154,42,235)
        rough=.501-.179*mask-.325*screen+.029*fine-.1*ledges
        ao-=.15*ledges
        rgb*=.84
    elif key=='217_02_1':
        mask=rect(228,462,15,105)
        z+=.35*mask-.42*rect(14,167,10,74)
        rough=.47-.326*mask+.025*fine*(1-mask)
        rgb*=.84
    elif key=='217_03_1':
        mask=line(y,23,1.6)
        z-=.22*mask
        rough=.476+.015*fine+.08*mask
        rgb*=.82
    elif key=='1216_01_1':
        mask=ellipse(64,39,22,22)+ellipse(64,88,22,22)
        holes=sum(ellipse(u,v,3,2.5) for u in (56,72) for v in (39,88))
        z+=.47*rect(17,111,12,116,3)-.88*mask-.8*holes
        ao-=.28*holes+.1*mask
        rough=.34+.071*mask+.026*fine
        rgb=rgb*.83+.017
    elif key in ('218_01_1','218_02_1','218_03_1'):
        pins,curl={
            '218_01_1':([(8,8),(110,8)],spot(120,115,8,24)),
            '218_02_1':([(9,9),(116,6),(8,118),(116,118)],spot(98,126,29,7)),
            '218_03_1':([(64,10)],spot(4,110,9,24))}[key]
        mask=sum(ellipse(u,v,4.2,4.2) for u,v in pins)
        photo=rect(79,116,16,45) if key=='218_02_1' else 0
        z=.009*fine+1.05*mask+.37*curl+.15*photo
        rough=.821+.021*fine-.547*mask-.435*photo
        rgb*=.86
    elif key in ('218_04_1','218_05_1'):
        mask=line(edge,3,1) if key=='218_05_1' else line(y,4,1.3)+line(y,29,1)
        rough=.51-.12*mask+.018*fine
        z+=.23*mask
        rgb=rgb*.91+.018
    elif key=='218_06_1':
        mask=sat((coarse-1.3)*1.2)
        rough=.836+.043*fine+.05*mask
        z=.074*fine+.085*coarse-.23*mask
        ao-=.21*mask
        rgb*=np.array([1.04,.92,.84])
    elif key=='400_15_1_argb8888':
        # Keep the HD coverage used by the glazing pass. Clean glass is neutral.
        frame=sat((alpha-.84)*7.15)
        dirt=sat(.57*line(x,25,10)+.43*line(y,457,36)+.18*field(11,22))
        mask=frame
        rough=frame*(.439+.032*fine)+(1-frame)*(.078+.147*dirt)
        z=.21*frame+.026*fine*frame+.004*coarse*dirt
        rgb=mix(frame,np.array([.81,.874,.915])*(1-.18*dirt[:,:,None]),rgb*.84)
    elif key=='252_01_1':
        mask=rect(4,507,4,507,5)
        z=.11*mask+.003*coarse
        rough=.139+.023*coarse+.158*(1-mask)
    elif key in ('203_01_1','203_03_1','203_07_1','203_12_1'):
        r,tint,mask={
            '203_01_1':(.492,[.83,.82,.78],line(y,4,1.8)+line(y,124,1.3)),
            '203_03_1':(.52,[.85,.83,.8],line(x,2,1.4)),
            '203_07_1':(.48,[.85,.83,.8],line(y,23,1.9)),
            '203_12_1':(.56,[.79,.81,.84],line(y,122,1.6)+line(y,4,2))}[key]
        z+=.19*mask+.01*coarse
        rough=r+.023*fine+.052*mask
        rgb=rgb*np.array(tint)+.006
    elif key=='203_04_1':
        mask=ellipse(127,148,91,88)*line((y-64)%14.5,4,3.7)
        z-=.88*mask
        rough=.524+.249*mask+.021*fine
        ao-=.48*mask
        rgb*=.86
    elif key=='203_05_1':
        mask=buttons([58,112,166],[50,66,82,98],34,6)
        z+=.13*rect(10,62,220,241)-.8*mask-.26*rect(182,210,221,240)
        rough=.52+.28*mask+.018*fine
        ao-=.41*mask
        rgb*=.851
    elif key=='203_06_1':
        # Distinguish the function row, typewriter block, space bar, arrows and number pad.
        mask=buttons([55,92,129,166,203,272,309,346,383,420,492,529,566,603,677,714,751,822,859,896,933],[34],31,24)
        mask+=buttons([85+36*i for i in range(13)],[80,113,146],31,27)
        mask+=buttons([126+36*i for i in range(11)],[177],31,26)
        mask+=buttons([677,714,751],[78,112,175],31,26)+rect(712,743,144,172)
        mask+=buttons([822,859,896,933],[78,111,144,177,210],31,26)
        mask+=rect(177,495,209,235,3)+rect(583,616,114,170)
        mask=sat(mask)
        z+=1.29*mask
        rough=.576-.179*mask-.068*spot(345,221,99,15)+.025*fine
        rgb=rgb*.835+.018*mask[:,:,None]
    elif key=='203_08_1':
        mask=rect(1,30,1,30,3)
        z=.15*mask+.009*fine
        rough=.218+.014*fine
    else:raise KeyError(key)
    dy,dx=np.gradient(z)
    normal=np.stack([-dx,dy,np.ones_like(z)],axis=-1)
    normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    return dict(Base=sat(rgb),Normal=.5+.5*normal,
        ORM=np.stack([sat(ao),np.clip(rough,.06,.98),sat(metal)],axis=-1),
        Mask=np.repeat(sat(mask)[:,:,None],3,axis=2))
