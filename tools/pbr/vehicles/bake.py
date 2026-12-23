"""Calibrated vehicle finishes. Only the matching remastered HD exports supply artwork."""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
import csv,hashlib,json

here=Path(__file__).resolve().parent
repo=here.parents[2]
art=repo/'artifacts'
assets=repo/'apps/OpenIGI.Composition/Assets'
out=assets/'Vehicles'
families='600 602 603 604 610 611 616 617 618 622'.split()
armour='601 614 621 623 700 702 703 709 711 712 713 714 716'.split()
def read(p):
    with p.open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def applicable(r):
    # Pilot, cargo, exhaust sprites and navigation glow keep their dedicated passes.
    return r['Model'][:3] in families+armour and not r['Model'].startswith('702_16_') and r['Key']!='702_12_1'
slots=[r for r in read(here/'slots.csv') if applicable(r)]
controls=json.loads((here/'controls.json').read_text())
controls.update(json.loads((here/'armour.json').read_text()))
sources={(r['Key'],r['Hash']):r for r in read(here.parent/'igi1-hd.csv')}
parts={r['Key']:r['Part'] for r in read(here/'finishes.csv')+read(here/'armour.csv')}
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest().upper()
def mix(a,b,x):return a+(b-a)*x
def ramp(x,a,b):
    v=np.clip((x-a)/(b-a),0,1)
    return v*v*(3-2*v)
def byte(x):return np.clip(np.rint(x),0,255).astype('uint8')

def patina(shape,seed):
    """Broken-up chalking, runoff and fine tooth in the existing panel UVs."""
    rng=np.random.default_rng(seed)
    def field(scale):
        v=gaussian_filter(rng.standard_normal(shape,dtype='f'),scale,mode='wrap')
        return v/max(.0001,v.std())
    return (.58*field(min(shape)*.054)+.36*field(3.2)+.18*field((7,.7)),
            field(.67))
def finish(key,pixels):
    ctl=controls[key]
    k=key[:6]
    h,w=pixels.shape[:2]
    y,x=np.mgrid[:h,:w].astype('f')+.5
    x/=w
    y/=h
    e=.7/min(w,h)
    def box(l,t,r,b,feather=e):
        return ramp(np.minimum.reduce((x-l,r-x,y-t,b-y)),-feather,feather)
    def oval(cx,cy,rx,ry):
        return ramp(np.hypot((x-cx)/rx,(y-cy)/ry),1+e/min(rx,ry),1-e/min(rx,ry))
    def band(s,p,width):
        return ramp(np.abs(s-p),width+e,max(0,width-e))
    def bar(a,b):return box(-1,a,2,b)
    def column(a,b):return box(a,-1,b,2)
    def frame(l,t,r,b,size):
        return box(l,t,r,b)-box(l+size,t+size,r-size,b-size)
    rgb=pixels[:,:,:3].astype('f')
    # Preserve the HD registration, fine lettering, wear and alpha. Compress the
    # baked glints before moving brightwork and windows to the reflection pass.
    color=rgb.copy()
    lift=ctl['Lift']
    color+=lift*(1-rgb/255)**2
    lum=rgb.mean(2)
    rough=np.full_like(x,ctl['Roughness'])
    metal=np.full_like(x,ctl['Metallic'])
    height=np.zeros_like(x)
    cavity=np.ones_like(x)
    def coat(mask,r,m=0,albedo=None,amount=1):
        a=np.clip(mask,0,1)
        rough[:]=mix(rough,r,a)
        metal[:]=mix(metal,m,a)
        if albedo is not None:color[:]=mix(color,np.asarray(albedo,dtype='f'),(a*amount)[:,:,None])
    def chrome(mask,r=.255,albedo=186):
        coat(mask,r,.94,albedo,.67)
    def lens(mask,r=.205):
        coat(mask,r)
        height[:]+=.145*mask
    def vent(mask,r=.7):
        coat(mask,r,0,19,.39)
        height[:]-=.44*mask
        cavity[:]*=1-.23*mask
    def flutes(mask,axis,n,depth):
        height[:]+=mask*depth*np.cos(axis*2*np.pi*n)
    def seam(mask,depth=.24):
        height[:]-=depth*mask
        rough[:]+=.038*mask
    def polish(mask):
        # The HD clearcoat carries white reflection bands. Reduce only those
        # on painted panels so that highlights can move with the viewer.
        color[:]=mix(color,gaussian_filter(color,(1.6,1.6,0)),.23*mask[:,:,None])
    if k in ('600_01','600_34','616_02'):
        d=np.hypot(x-.503,y-.505)
        side=1-ramp(d,.312,.324)
        coat(1-side,.82,0,[39,37,35],.64)
        if k=='616_02':
            chrome(1-ramp(d,.266,.281),.285,202)
            chrome(band(d,.357,.009),.3,146)
            height+=.32*band(d,.23,.023)+.24*band(d,.35,.009)+.7*oval(.50,.50,.165,.165)
            vent(band(d,.183,.013))
        else:
            if k=='600_34':
                dust,grain=patina(x.shape,34)
                coat(side,.607,0,[92,88,71],.38)
                rough+=.044*dust
                color+=(4*dust+2*grain)[:,:,None]
            else:coat(side,.50,0,[98,86,76],.42)
            chrome(band(d,.298,.009),.44,115)
            coat(band(d,.275,.018),.48,.24)
            coat(oval(.503,.505,.127,.127),.56,.31,[64,58,51],.45)
            height+=.52*band(d,.296,.014)+.25*band(d,.258,.011)+.34*oval(.503,.505,.124,.124)
            # Five stampings are rotated relative to the bolt circle.
            for j in range(5):
                a=(j*72-62)*np.pi/180
                u=(x-.503)*np.cos(a)+(y-.505)*np.sin(a)
                v=(y-.505)*np.cos(a)-(x-.503)*np.sin(a)
                hole=ramp(np.hypot((u-.224)/.030,v/.066),1.09,.84)
                vent(hole)
            for j in range(8):
                a=j*np.pi/4
                bolt=oval(.504+.122*np.cos(a),.505+.122*np.sin(a),.021,.021)
                coat(bolt,.405,.78,[112,106,94],.67)
                height+=.52*bolt
        height+=.12*band(d,.386,.011)+.06*band(d,.432,.006)
    if k in ('600_02','616_09'):
        color[:]=mix(color,[39,37,35],.23)
        if k=='616_09':
            seam(band((x*4)%1,.5,.055)+band((y*3)%1,.5,.047),.16)
    if k in ('600_03','600_04','600_05','600_08','600_09','600_10','600_11','600_12',
             '600_14','600_15','600_16','600_17','600_21','600_23','600_24','600_27','600_31'):
        dust,grain=patina(x.shape,int(k[-2:]))
        if k=='600_23':
            # Keep the original folds and hem. A little sun bleaching on the upper cloth.
            color+=(2.6*dust+1.6*grain+6*(.45-y))[:,:,None]
            rough+=.04*dust+.018*grain
        elif k=='600_16':
            # Suppress the horizontal white studio reflection in the artwork.
            coat(np.ones_like(x),rough,metal,[123,121,112],.9)
            color+=(2*dust+1.4*grain)[:,:,None]
            rough+=.025*dust+.009*grain
        elif k=='600_17':
            color[:]=[16,17,16]+.21*rgb+(3*dust+1.6*grain)[:,:,None]
            rough+=.067*dust+.02*grain
        else:
            # Faded olive enamel. Leave the letter shapes, seals and relief independent.
            paint=np.ones_like(x)
            if k=='600_12':paint-=box(.38,.667,.74,.915)
            if k=='600_27':paint-=box(.113,.114,.87,.878)
            if k=='600_31':paint-=box(.21,.42,.8,.90)
            worn=grain*.34+dust
            enamel=color*[.849,.921,.929]+(3.2*dust+1.32*grain)[:,:,None]
            color[:]=mix(color,enamel,paint[:,:,None])
            rough+=.043*worn*paint
    if k=='600_03':
        badge=oval(.493,.461,.061,.092)
        slats=box(.082,.085,.91,.906)*(1-badge)
        # Painted louvre edges over a dark core. Keep a little HD edge wear
        # but avoid a permanent white reflection on every blade.
        color[:]=mix(color,6+rgb*.395,slats[:,:,None])
        height-=slats*.21
        cavity*=1-.24*slats
        rough+=slats*.10
        for yc in [.15,.222,.293,.364,.435,.506,.577,.648,.719,.79,.862]:
            lip=band(y,yc,.010)*slats
            coat(lip,.455+.025*dust,.29,[98,94,83],.51)
            cavity+=.20*lip
            height+=lip*.72
        height+=frame(.055,.058,.935,.933,.025)*.35
        coat(badge,.4,.65,rgb*.71+13,.95)
        height+=.76*badge
    if k=='600_04':
        # Bonnet crease follows the trapezoid, never a generic paint texture.
        panel=ramp(.422-.139*y-np.abs(x-.506),-.006,.006)*ramp(y,.84,.824)
        height+=panel*.34
        seam(box(.34,-1,.671,.226,.017),.16)
        # Grime collects below the pressing. Its exposed rim wears smoother.
        distance=np.minimum(.422-.139*y-np.abs(x-.506),.835-y)
        dirt=ramp(distance,-.058,-.009)*ramp(distance,.007,-.009)
        rim=band(distance,.006,.005)*ramp(grain+dust,-.65,1.3)
        color*=1-.29*dirt[:,:,None]
        cavity-=.14*dirt
        coat(rim,.45,0,[124,116,91],.59)
    if k=='600_05':seam(bar(.01,.042),.17)
    if k=='600_08':
        for j in range(6):
            slot=box(.15,.117+j*.126,.818,.153+j*.126)
            vent(slot)
        height+=frame(.05,.024,.98,.98,.032)*.27
    if k=='600_09':height+=.31*bar(.012,.06)
    if k=='600_10':height+=box(.348,.45,.69,1.2)*.24
    if k=='600_12':
        seal=frame(.027,.027,.964,.974,.015)
        seam(seal,.44)
        handle=box(.106,.195,.337,.248)+oval(.22,.279,.017,.016)
        chrome(handle,.34,162)
        height+=.57*handle
        coat(box(.38,.667,.74,.915),.68)
    if k=='600_14':
        vent(box(.137,.453,.83,.827,.025))
        glass=box(.22,.529,.715,.762)
        lens(glass,.19)
        coat(glass,.205,0,rgb*.68+8,1)
        flutes(glass,x,29,.052)
        chrome(frame(.216,.527,.72,.765,.011),.31,147)
        for u in (.10,.82):
            for v in (.372,.87):
                screw=oval(u,v,.008,.009)
                coat(screw,.43,.75,110,.75)
                height+=.31*screw
    if k=='600_15':
        vent(box(.116,.27,.87,.728))
        height+=.3*bar(.47,.51)
    if k=='600_16':
        for p in [.13,.526,.885]:
            strap=band(x,p,.021)
            coat(strap,.58,.54,[67,64,56],.86)
            height+=strap*.41
    if k in ('600_18','604_13'):
        for j in range(3):lens(oval(.29+j*.091,.448,.041,.19),.25)
        coat(box(.54,.26,.68,.39),.34)
    if k=='600_20':flutes(np.ones_like(x),x,6,.086)
    if k=='600_21':height+=.31*(bar(.064,.12)+bar(.81,.852))
    if k in ('600_23','600_25'):
        # A shallow woven response over the original tarp folds.
        flutes(np.ones_like(y),x,w//4,.009)
        flutes(np.ones_like(y),y,h//4,.008)
        if k=='600_23':
            height+=.24*bar(.936,.971)
            coat(bar(.94,.99),.73)
    if k=='600_24':
        seam(frame(.05,.365,.947,.976,.017))
        latch=box(.457,.116,.553,.316)
        chrome(latch,.37,111)
        height+=.45*latch
    if k=='600_27':
        coat(box(.113,.114,.87,.878),.14,.79,[168,177,183],.86)
        height+=.22*frame(.066,.065,.922,.927,.048)
    if k=='600_28':
        coat(oval(.486,.473,.44,.44),.51,.72,[116,113,107],.82)
        height+=.42*band(np.hypot(x-.486,y-.473),.43,.017)
    if k=='600_29':
        glass=box(.108,.244,.827,.745)
        color*=.78
        lens(glass)
        flutes(glass,x,21,.053)
    if k=='600_30':
        if key.endswith('argb8888'):
            # Keep the calibrated Blender preview tint. Clear panes in game read coverage only.
            residue=np.abs(lum-gaussian_filter(lum,4))
            color[:]=[218,233,238]+(rgb-gaussian_filter(rgb,(5,5,0)))*.08
            rough[:]=.083+.072*ramp(residue,7,39)
        else:color[:]=mix(rgb,[56,68,76],.66)
    if k=='600_31':seam(frame(.02,.115,.98,.897,.018))
    if k=='600_32':
        color*=.72
        seam(frame(.036,.073,.96,.91,.014),.16)
    if k in ('600_33','616_05','616_06','616_11'):
        flutes(np.ones_like(x),x,w//7,.044)
        seam(bar(.036,.07)+bar(.93,.964),.115)
    if k=='600_35':
        d=np.hypot(x-.5,y-.5)
        chrome((1-ramp(d,.40,.424))*ramp(d,.085,.115),.39,123)
    if k=='601_10':
        seam(column(.48,.52))
        chrome(box(.442,.51,.56,.58),.41,117)
    if k=='603_01':height+=.32*bar(.269,.303)
    if k=='603_02':height+=.22*band(np.hypot(x-.5,y-.5),.44,.012)
    if k=='604_01':
        for j in range(6):
            vent(box(.37 if j<2 else .349,.111+j*.115,.631 if j<2 else .649,.203+j*.115,.01))
        for p in (.28,.72):
            bezel=oval(p,.191,.069,.151)
            glass=oval(p,.191,.052,.126)
            chrome(bezel,.35,152)
            height+=bezel*.35
            lens(glass)
            coat(glass,.21,0,rgb*.80+38,.84)
            flutes(glass,x,48,.025)
    if k=='604_02':
        seam(column(.18,.189)+column(.816,.825),.115)
    if k=='604_04':
        wood=box(.07,.17,.756,.401)
        coat(wood,.63)
        chrome(box(.753,.117,.964,.532),.46,92)
        height+=.15*wood
    if k=='604_12':
        for p in (.081,.918):lens(oval(p,.215,.044,.123))
        seam(frame(.2,.166,.79,.595,.013))
    if k=='611_01':
        lamp=box(0,.39,.188,.505)
        lens(lamp)
        seam(bar(.585,.607))
    if k=='611_03':
        grill=box(.213,.373,.797,.535)
        vent(grill)
        flutes(grill,y,31,.158)
        seam(bar(.566,.582))
    if k=='611_07':flutes(np.ones_like(x),y,16,.06)
    if k=='611_09':
        for p in (.14,.378,.595,.84):height+=band(x,p,.065)*.32
    if k in ('616_01','616_14'):
        # Shared black paint, pillar glass and trim use *different* sub-rectangles.
        # The red car also reads the limousine mirror at u=.33..43, v=.29..48.
        front=k=='616_01'
        y0=.565 if front else .564
        glass=box(.633 if front else -1,-1,2,.48)
        lacquer=(1-glass)*bar(.49,.91)
        color[:]=mix(color,[30,33,38],.44*lacquer[:,:,None])
        coat(glass,.145,0,[25,33,41],.87)
        chrome(bar(.958,.986),.305,139)
        chrome(band(y,y0,.006),.26,158)
        handle=box(.315,.557,.382,.601) if front else box(.436,.547,.578,.601)
        chrome(handle,.24,161)
        height+=.34*handle
        if front:
            coat(box(.303,.251,.433,.487),.17,.71,rgb*.58+94,.9)
            chrome(box(.241,.125,.297,.372),.31,160)
            coat(box(.002,.106,.215,.32),.43)
            lens(box(.65,.864,.686,.901))
            seam(column(.295,.302)*bar(.44,.94))
        else:
            seam(bar(.49,.98)*(column(.402,.413)+column(.763,.774)))
            coat(oval(.28,1.05,.086,.217),.81,0,[39,37,35],.65)
            chrome(oval(.28,1.05,.062,.166),.28)
    if k in ('616_03','616_10','616_12'):
        color[:]=mix(color,[32,35,41],.36)
        if k=='616_03':
            seam(box(.66,.09,1,.17),.10)
            vent(box(.67,.128,1,.177))
    if k=='616_07':
        chrome(bar(.307,.342)+bar(.442,.481),.25,188)
        lens(box(.623,.582,.837,.722))
    if k=='616_08':
        height-=.22*box(.615,.086,1,.94)
        for j in range(26):
            lip=box(.622,.11+j*.032,1,.119+j*.032)
            coat(lip,.42,.36,121,.72)
            height+=.164*lip
        chrome(frame(.532,.053,1.16,.975,.050),.22,189)
        chrome(bar(.246,.27)*column(-1,.532),.25)
        lens(box(.084,.793,.356,.89))
    if k=='616_13':chrome(np.ones_like(x),.235,185)
    if k in ('617_01','617_02','617_03','617_04','617_06'):
        # A worn red enamel. Keep the stamping and paint losses, suppress the
        # broad static white stripe that would otherwise reflect twice.
        red=ramp(rgb[:,:,0]-rgb[:,:,1],27,74)
        color[:]=mix(color,rgb*[1.10,.85,.82]+[32,18,14],.79*red[:,:,None])
        rough+=.047*red
        if k in ('617_01','617_02'):
            b=k=='617_02'
            handle=box(.037 if b else .573,.476,.126 if b else .65,.537)
            chrome(handle,.32,108)
            height+=handle*.34
            seam(column(.437 if b else .54,.453 if b else .556)*bar(.39,.84),.21)
            coat(bar(.822,.945),.52)
            chrome(bar(.911,.921),.37,139)
            if b:
                height-=.31*box(.679,.014,1,.199)
                for j in range(5):
                    lip=box(.679,.026+j*.038,1,.036+j*.038)
                    coat(lip,.35,.38,152,.72)
                    height+=.28*lip
                lens(box(.366,.036,.66,.186),.19)
                lens(box(.858,.561,.93,.596))
            else:
                lens(box(0,.021,.387,.311))
                vent(box(0,.70,.102,.814))
        if k=='617_03':vent(box(.7,.1,.999,.19))
        if k=='617_06':
            lens(box(.546,.104,.967,.896))
            flutes(box(.546,.104,.967,.896),x,36,.036)
            seam(frame(.015,.09,.43,.92,.026))
    if k=='617_05':
        coat(bar(.23,.48),.315,.49,180,.55)
        coat(bar(.59,1.1),.31,0,[156,26,25],.55)
    if k=='618_01':
        dirt=ramp(y,.46,.99)
        rough+=.16*dirt
        seam(column(.354,.357),.17)
    if k=='618_02':flutes(np.ones_like(y),x,10,.155)
    if k=='618_03':
        vent(box(.405,.11,.647,.824))
        flutes(box(.405,.11,.647,.824),x,27,.12)
    if k in ('618_05','618_06'):
        if k=='618_05':
            for j in range(5):
                vent(box(.075,.114+j*.082,.917,.151+j*.082))
            for p in (.077,.827):
                lens(box(p,.62,p+.18,.785))
        else:
            for p in (.027,.794):lens(box(p,.668,p+.173,.848))
        rough+=.133*ramp(y,.79,1)
    # Armoured vehicles. HD olive paint has directional streaks and white
    # scuffs. Keep the markings but roll the old glints into the local paint.
    def rolled(base,amount,limit):
        return mix(color,base,amount*ramp(lum,limit,240)[:,:,None])
    if k in ('601_04','601_05','601_06','601_07','601_08','601_09','601_19',
             '614_02','614_03','614_04','614_05','614_06','614_07','614_08'):
        olive=[99,99,66] if k.startswith('614') else [91,86,63]
        color[:]=rolled(olive,.69,122)
        color[:]=mix(color,olive,.105)
    if k=='601_01':
        d=np.hypot(x-.502,y-.495)
        coat(oval(.502,.495,.441,.441),.515,0,[85,79,61],.36)
        seam(band(d,.421,.012),.27)
        height+=.38*oval(.502,.495,.197,.197)
        # Axle end, steel fasteners and broad painted wheel disc.
        coat(oval(.502,.495,.116,.116),.39,.65,[117,114,101],.68)
        for i in range(8):
            a=i*np.pi/4
            nut=oval(.502+.31*np.cos(a),.495+.31*np.sin(a),.025,.025)
            coat(nut,.425,.65,[130,125,108],.6)
            height+=.68*nut
    if k=='601_02':
        coat(bar(.40,.58),.68,.16)
        seam(bar(.404,.444)+bar(.542,.58),.37)
    if k=='601_03':
        coat(column(.552,.78),.46,.63,[114,104,84],.58)
        seam(column(.24,.273)+column(.49,.53),.36)
        for p in (.093,.498,.89):seam(bar(p,p+.026))
    if k=='601_04':
        g=box(.008,.646,.257,.974)
        vent(g)
        flutes(g,y,41,.19)
        for p in (.345,.605,.83):seam(column(p,p+.003)*bar(.195,.845),.18)
    if k=='601_05':
        g=bar(.015,.217)
        vent(g)
        flutes(g,x,32,.21)
        seam(frame(.043,.218,.962,.93,.01))
    if k=='601_06':
        for p in (.034,.522):seam(frame(p,.053,p+.439,.51,.015))
        seam(bar(.55,.564))
    if k in ('601_07','621_03'):
        d=np.hypot(x-.79,y-.205)
        seam(band(d,.119,.017))
        coat(oval(.79,.205,.048,.048),.39,.67,99,.48)
    if k=='601_08':
        for a,b in ((.167,.239),(.802,.239),(.234,.568),(.764,.568)):
            pin=oval(a,b,.046,.046)
            height+=.34*pin
            coat(pin,.42,.48,101,.44)
        vent(box(.32,.54,.678,.62))
    if k=='601_09':
        seam(band(np.hypot(x-.51,y-.49),.403,.014),.47)
        height+=.38*box(.41,.19,.59,.274)
        seam(bar(.65,.678)*column(.14,.873))
    if k=='601_12':
        for p in (.655,.78):lens(oval(.518,p,.155,.066))
    if k=='601_13':height+=.31*band(x+y,.998,.041)
    if k=='601_14':
        m=box(.374,.303,.622,.416)*ramp(rgb[:,:,0]-rgb[:,:,1],8,39)
        lens(m)
        coat(m,.18,0,[142,12,10],.49)
    if k=='601_15':seam(frame(.01,.17,.725,.75,.014))
    if k=='601_16':
        seam(frame(.535,.025,.971,.837,.013))
        for p in (.243,.42,.609):vent(box(.627,p,.933,p+.043))
    if k=='601_17':color[:]=mix(color,[41,56,59],.78)
    if k=='601_18':
        for p in (.31,.69):seam(column(p,p+.018))
        for p in (.245,.785):coat(oval(.5,p,.048,.048),.39,.66,112,.49)
    if k=='601_19':seam(bar(.259,.277)+bar(.656,.674))
    if k=='601_20':
        for a,b in ((.223,.285),(.74,.67)):
            m=oval(a,b,.149,.106)
            coat(m,.43,.65,136,.52)
            height+=m*.49
    if k in ('601_26','614_21'):
        # These are complete lower chassis cutouts. The UV discs are elliptical
        # on the flat map and round only after projection onto the running gear.
        carrier=k=='601_26'
        color[:]=mix(color,[43,38,33],.26)
        coat(bar(.034,.12)+bar(.916,.985),.58,.35,74,.35)
        hubs=(.174,.288,.446,.593,.713,.859) if carrier else (.155,.271,.406,.536,.667,.799)
        for u in hubs:
            v=.671 if carrier else .604
            d=np.hypot((x-u)/.055,(y-v)/(.253 if carrier else .336))
            tyre=ramp(d,.62,.76)*ramp(d,1.04,.935)
            coat(tyre,.83,0,[38,36,32],.59)
            coat(ramp(d,.81,.72),.56,0,[81,79,54],.43)
            coat(ramp(d,.27,.20),.419,.59,100,.42)
            height+=.27*ramp(d,.91,.85)+.43*ramp(d,.30,.23)
            seam(band(d,.765,.035))
    if k=='614_01':
        # Cast shoes with a zigzag pin gap, alternating across two rows.
        u=(x*4+.11)%1
        gap=band(u,.41+.125*ramp(y,.45,.54),.038)
        seam(gap,.64)
        coat(gap,.81,.06,33,.52)
        lip=band(u,.473+.125*ramp(y,.45,.54),.027)
        coat(lip,.485,.54,98,.34)
        height+=.36*lip
    if k=='614_02':
        for u in (.072,.201,.331,.462,.598,.735,.87):
            seam(column(u,u+.003)*bar(.46,.97),.25)
        for i in range(22):
            p=.086+i*.037
            vent(box(p,.376,p+.016,.424))
        rough+=.084*ramp(y,.68,1)
    if k=='614_03':
        g=box(.042,.635,.224,.964)
        vent(g)
        flutes(g,x,73,.18)
        seam(frame(.24,.171,.705,.888,.008),.2)
        height+=.21*bar(.568,.612)*column(.274,.879)
    if k=='614_04':seam(frame(.156,.585,.946,.949,.011))
    if k=='614_05':
        # Suppress the central baked reflection on the painted cast shell.
        color[:]=mix(color,[104,106,65],.46*oval(.38,.62,.37,.45)[:,:,None])
    if k=='614_06':
        vent(oval(.339,.445,.152,.04))
        seam(frame(.12,.387,.563,.503,.008))
        seam(column(.855,.867)*bar(.018,.876))
        flutes(box(.14,.769,.831,.92),y,62,.098)
    if k=='614_07':
        for p in (.237,.641,.877):
            seam(bar(p,p+.023))
            height+=.235*bar(p-.043,p-.008)
        color[:]=mix(color,[99,98,63],.34)
    if k=='614_08':seam(bar(.494,.516))
    if k in ('615_04','615_09'):
        vent(bar(.578,.89))
        flutes(bar(.59,.9),x,31,.135)
    if k=='621_01':seam(frame(.11,.15,.885,.814,.01))
    if k=='621_02':
        g=box(.081,.123,.896,.824)
        vent(g)
        flutes(g,y,9,.185)
    if k=='621_04':
        for u in (.038,.509):seam(frame(u,.074,u+.411,.938,.014))
    if k=='621_06':
        for v in (.11,.316):vent(box(.112,v,.891,v+.147))
    if k=='621_07':seam(frame(.079,.114,.903,.82,.025),.36)
    if k=='621_08':height+=.35*bar(.635,.694)*column(.28,.726)
    if k=='621_09':height+=.29*(band(x-y,0,.029)+band(x+y,1,.029))
    if k=='621_10':
        for u in (.165,.374):flutes(box(u,.078,u+.154,.265),y,27,.175)
        height+=.284*bar(.417,.468)*column(.076,.884)
    # Helicopter. Keep the two unit numbers and the painted insignia flat.
    # Mask the opaque surrogate windows separately from the real clear panes.
    def inset(mask):
        lens(mask,.145)
        coat(mask,.145,0,[30,44,50],.73)
    if k=='700_01':
        glare=box(.0,.0,.496,.49)*ramp(lum,71,219)
        coat(glare,.51,0,[91,91,77],.84)
        vent(box(.318,.321,.359,.383))
        for u in (.722,.86):
            inset(box(u,.588,u+.078,.717))
            seam(frame(u-.009,.578,u+.087,.728,.009))
        seam(bar(.525,.533)*column(.654,1))
        seam(column(.644,.653)*bar(.538,.992))
    if k=='700_05':
        for v in (.229,.261,.294,.326,.358):
            vent(box(.51,v,.66,v+.014))
        seam(column(.293,.303)*bar(.003,.438))
        seam(bar(.437,.448)*column(.013,.71))
        inset(box(.13,.591,.22,.719))
    if k=='700_06':
        coat(box(0,0,.367,.454),.64,0,31,.18)
        lens(box(.156,.026,.325,.388),.217)
        seam(frame(.138,.004,.339,.428,.016))
    if k=='700_08':
        # Recesses share the pod face UVs. Keep the metal off the bores.
        coat(oval(.5,.5,.456,.456),.425,.73,158,.53)
        for j,count in enumerate((3,5,7,7,7,5,3)):
            for i in range(count):
                u=.506+(i-count//2)*.119
                v=.496+(j-3)*.123
                vent(oval(u,v,.044,.044),.81)
    if k=='700_14':flutes(np.ones_like(x),y,10,.11)
    if k=='700_16':flutes(np.ones_like(x),x,6,.145)
    if k=='700_20':
        d=np.hypot(x-.502,y-.501)
        coat(oval(.502,.501,.254,.254),.39,.72,[154,151,143],.69)
        height+=.44*oval(.502,.501,.252,.252)
        seam(band(d,.203,.01),.28)
        seam(band(d,.083,.012),.33)
        for i in range(10):
            a=i*np.pi/5
            vent(oval(.502+.155*np.sin(a),.501+.155*np.cos(a),.024,.027))
    if k in ('700_21','702_02'):
        color[:]=mix(color,[149,149,145],.77)
    if k in ('700_28','716_01'):
        color[:]=rolled(63,.82,80)

    # Jet paint, carbon, actuators and heat-stained exhaust share UV pages.
    if k=='702_03':inset(ramp(lum,44,11))
    if k=='702_04':
        for u,w in ((.058,.044),(.139,.052),(.21,.1)):
            grille=box(u,.596,u+w,.706)
            vent(grille)
            flutes(grille,x,76,.134)
        vent(box(.059,.798,.1,.919))
        seam(frame(.305,.474,.445,.997,.008))
    if k=='702_05':
        coat(box(0,.229,.241,.849),.435,.76,[111,96,86],.32)
        flutes(box(.148,.251,.235,.829),y,20,.158)
        seam(frame(.734,.421,.821,.879,.007),.39)
        vent(box(.343,.382,.362,.644))
        vent(box(.958,.05,.988,.142)+box(.958,.164,.988,.231))
    if k=='702_08':
        coat(box(.261,.002,.557,.297),.645,0,32,.16)
        lens(box(.385,.067,.507,.163))
        for l,t,r,b in ((.668,.203,.746,.405),(.76,.086,.859,.551)):
            g=box(l,t,r,b)
            vent(g)
            flutes(g,y,51,.177)
        coat(box(.403,.709,.749,1),.333,.78,148,.58)
        d=np.hypot((x-.82)/.073,(y-.854)/.146)
        coat(ramp(d,1.015,.973),.814,0,31,.42)
        coat(ramp(d,.522,.47),.414,.68,124,.51)
        height+=.42*ramp(d,.536,.448)
        seam(band(d,.27,.055))
    if k=='702_09':flutes(np.ones_like(x),x,12,.125)
    if k=='703_01':
        # Painted inspection plate with bare screw heads and actuator.
        plate=box(.247,.236,.654,.801)*ramp(x+.56*y,.576,.596)*ramp(x+.565*y,1.043,1.027)
        coat(plate,.477,0,[127,132,126],.58)
        for u,v in ((.302,.537),(.294,.746),(.524,.72),(.607,.503),(.63,.27)):
            bolt=oval(u,v,.026,.032)
            coat(bolt,.364,.78,136,.5)
            height+=.32*bolt
        coat(box(.631,.744,.719,.929),.32,.82,147,.81)
        for v in (.387,.465,.539,.613,.688):
            seam(oval(.457,v,.017,.024))
    if k=='709_01':
        pane=box(.258,.071,.675,.448)*ramp(lum,41,12)
        inset(pane)
        seam(frame(.37,.105,.692,.84,.009)*ramp(y,.152,.429))
        vent(box(.772,.17,.849,.245))
    if k=='709_02':
        vent(box(0,.248,.556,.79),.775)
        for u in (.598,.757):
            g=box(u,.043,u+.12,.167)
            vent(g)
            flutes(g,y,44,.143)
    if k=='709_10':
        lens(ramp(rgb[:,:,1]-rgb[:,:,0],6,28),.231)
    if k in ('709_13','709_16'):
        coat(ramp(lum,20,61),.503)
        inset(ramp(lum,33,8))
    if k=='713_01':
        vent(box(0,.248,.556,.79),.88)
        for u in (.598,.757):
            g=box(u,.043,u+.12,.167)
            vent(g,.812)
            flutes(g,y,44,.143)
        coat(box(.613,.613,.938,.801),.735)
    if k=='713_02':
        # Open, charred sockets and remnants of the cockpit frame.
        inside=box(.258,.071,.675,.448)*ramp(lum,19,4)
        coat(inside,.91,0,9,.78)
        cavity*=1-.32*inside
        lip=box(.492,.135,.531,.423)+box(.657,.133,.672,.429)
        coat(lip,.626,.36,73,.34)
        height+=.25*lip
    if k=='713_03':
        coat(box(.20,.368,.376,.544),.737)

    # Do not convert dark paint or baked highlights into bumps. Only the drawn
    # profiles, lip masks and a small surface-specific fine relief perturb the normal.
    height=gaussian_filter(height,.77,mode='nearest')
    dy,dx=np.gradient(height)
    rng=np.random.default_rng(int(key[:3])*100+int(key[4:6]))
    def fine():
        return gaussian_filter(rng.standard_normal(x.shape,dtype='f'),.49,mode='wrap')*ctl['Relief']
    nx=-dx+fine()
    ny=dy+fine()
    # A shallow crown on the long flat panels makes reflections roll over
    # the bonnet and roof. Keep it independent of the pigment and decals.
    if k in ('600_04','604_02','616_03','616_12','617_03','617_04'):
        amount=.034 if k[:3] in ('600','604') else .059
        nx+=amount*np.sin((x-.5)*np.pi)
        ny-=amount*.6*np.sin((y-.5)*np.pi)
    if k in ('616_01','616_14','617_01','617_02'):
        door=bar(.50,.90) if k.startswith('616') else bar(.34,.81)
        ny+=.042*door*np.sin((.65-y)*7)
    if k=='616_02':
        cap=1-ramp(d,.165,.25)
        nx+=.54*(x-.5)*cap
        ny-=.54*(y-.5)*cap
    if k in ('200_04','604_14'):
        # Match the raised lozenges in these two stamped deck textures.
        for n in (1,-1):
            u,v=(x+y*n)*16,(x-y*n)*16
            diamonds=np.cos(2*np.pi*u)*ramp(np.abs(v%2-1),.82,.56)
            nx+=diamonds*.047
            ny-=diamonds*n*.047
    normal=np.dstack((nx,ny,np.ones_like(x)))
    normal/=np.linalg.norm(normal,axis=2,keepdims=True)
    normal=byte((1+normal)*127.5)
    rough+=fine()*.39
    orm=byte(np.dstack((cavity,np.clip(rough,.08,.91),np.clip(metal,0,1)))*255)
    return np.dstack((byte(color),pixels[:,:,3])),normal,orm

def bake(key):
    directory=assets/'Pbr'/key
    variants=json.loads((directory/'variants.json').read_text())
    assert len({(v['Png'],v['Source'],v['Base'],v['Width'],v['Height']) for v in variants})==1,key
    p=variants[0]
    hd=sources[key,p['Png']]
    path=art/'material-audit'/hd['Image']
    assert sha(path)==p['Png']
    with Image.open(path) as im: pixels=np.array(im.convert('RGBA'))
    assert pixels.shape==(p['Height'],p['Width'],4)
    bindings={}
    for s in slots:
        if s['Key']!=key:continue
        bindings.setdefault(s['Model'],set()).add(int(s['Slot']))
    meta=dict(Source=p['Source'],Png=p['Png'],PriorBase=p['Base'],Width=p['Width'],Height=p['Height'],
              Part=parts[key],Bindings={k:sorted(v) for k,v in sorted(bindings.items())})
    result=finish(key,pixels)
    dst=out/key/p['Source']
    dst.mkdir(parents=True,exist_ok=True)
    for channel,img in zip(('Base','Normal','ORM'),result):
        target=dst/(channel+'.png')
        Image.fromarray(img).save(target)
        meta[channel]=sha(target)
    (dst.parent/'finish.json').write_text(json.dumps(meta,indent=2)+'\n')

if __name__=='__main__':
    assert set(parts)==set(controls)=={r['Key'] for r in slots}
    for key in parts:bake(key)
    print(len(parts),'verified HD sources and vehicle finishes')
