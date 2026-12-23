"""Dry materials. Coordinates are centres in the audited HD images, origin top left.
Run inside Blender from studio.py. No height or conductor signal is taken from colour.
"""
import numpy as np


def finish(key, rgb):
    h,w=rgb.shape[:2]
    y,x=np.mgrid[:h,:w].astype(float)
    seed=int(key[1:].replace('.','0')) if key.startswith('M') else int(key[:3])*100+int(key[4:6])
    rng=np.random.default_rng(int(key[-2:])+6000 if key.startswith('M6.') else seed)

    def field(sx,sy=None):
        # Periodic aggregate, with independent along/across grain radii.
        sy=sx if sy is None else sy
        u=np.fft.fftfreq(w)[None,:]*sx
        v=np.fft.fftfreq(h)[:,None]*sy
        a=np.fft.ifft2(np.fft.fft2(rng.normal(size=x.shape))*np.exp(-16*(u*u+v*v))).real
        return a/max(a.std(),1e-6)

    def spot(cx,cy,rx,ry):
        return np.exp(-((x-cx)/rx)**2-((y-cy)/ry)**2)

    def line(a,c,r):
        return np.exp(-((a-c)/r)**2)

    def stroke(points,r):
        marks=x*0
        for (u,v),(s,t) in zip(points,points[1:]):
            dx,dy=s-u,t-v
            f=np.clip(((x-u)*dx+(y-v)*dy)/(dx*dx+dy*dy),0,1)
            marks=np.maximum(marks,np.exp(-((x-u-f*dx)**2+(y-v-f*dy)**2)/(r*r)))
        return marks

    fine=field(.75)
    pores=np.clip((field(1.35)-1.65)*1.3,0,1)
    metal=x*0
    ao=1+metal
    mask=metal.copy()
    if key in ('M6.16','M6.17'):
        # Two faces share the crown. The lower strata, gullies and bright planes differ.
        crack=stroke([(242,0),(248,48),(254,84),(269,130),(258,164)],3.3)
        crack+=stroke([(339,0),(327,44),(331,81),(334,106)],3.8)
        sun=spot(82,96,79,64)+.52*spot(226,157,48,42)
        shade=spot(172,88,36,95)+.56*spot(312,132,42,38)
        if key=='M6.16':
            sun+=.77*spot(56,288,64,114)+.62*spot(354,182,104,34)
            shade+=spot(238,416,60,106)+.56*spot(374,264,95,21)
            crack+=stroke([(301,261),(350,258),(420,267),(452,283)],3.1)
            crack+=stroke([(330,273),(320,310),(305,357),(286,393)],2.3)
            crack+=stroke([(156,339),(136,373),(114,419),(116,448)],2.1)
        else:
            sun+=.85*spot(308,361,72,80)+.79*spot(471,136,51,95)+.65*spot(413,434,57,57)
            shade+=.92*spot(168,155,40,87)+.77*spot(217,308,90,65)+.67*spot(385,345,29,53)
            crack+=stroke([(7,224),(66,216),(117,211),(166,241),(230,265),(276,268)],3.4)
            crack+=stroke([(244,267),(233,301),(241,339),(260,386)],2.5)
            crack+=stroke([(421,272),(400,295),(397,328),(386,358)],3.1)
        mask=np.clip(sun,0,1)
        # Compress broad highlights in linear colour only. Keep the mineral flecks chromatic.
        rgb*=((1+.58*shade)*(1-.34*mask))[:,:,None]
        peak=rgb.max(axis=2)
        rgb/=1+np.maximum(peak-.12,0)[:,:,None]*3.8
        cleavage=field(3,8)+.53*field(9,3)
        z=.09*fine+.31*cleavage+.19*field(1.7,3)-.82*crack-.24*pores
        rough=.878+.019*cleavage+.024*fine+.052*crack
        ao-=.17*crack+.065*pores
    elif key in ('M3.3','M3.4','M5.5','M3.6'):
        # Four individual erosion patterns. Sunward rock faces and sheltered earth are separate.
        if key=='M3.3':
            crest=stroke([(153,514),(210,396),(336,340),(446,218),(520,166)],61)
            gully=stroke([(261,5),(279,68),(326,171),(330,202),(305,249)],6)
            gully+=stroke([(56,209),(78,269),(95,325),(141,363)],4)
            strata=field(1.7,7)
            dry=.834
        elif key=='M3.4':
            crest=stroke([(-12,236),(102,111),(160,61),(250,45),(316,2)],52)+.62*spot(203,405,105,73)
            gully=stroke([(23,284),(92,241),(175,225),(216,167),(263,169)],4)
            gully+=stroke([(235,346),(261,398),(319,436)],7)
            strata=field(3.3,1.3)
            dry=.853
        elif key=='M5.5':
            crest=spot(414,57,121,152)+.46*spot(272,75,93,64)
            gully=stroke([(289,13),(328,98),(371,158),(335,224),(363,287)],5)
            gully+=stroke([(108,127),(89,191),(126,276),(85,381)],7)
            strata=field(2.4,8)
            dry=.871
        else:
            crest=spot(71,181,98,166)+spot(218,245,80,74)
            gully=stroke([(85,280),(129,324),(112,346),(158,353)],8)
            strata=field(1.3,3)
            dry=.907
        mask=np.clip(crest+.15*field(11),0,1)
        z=.075*fine+.14*strata+.23*field(5)-.38*pores-.72*gully
        rough=dry+.026*fine-.039*mask+.041*gully
        ao-=.15*gully+.072*pores
        rgb*=(1+.32*gully-.31*mask)[:,:,None]
        rgb/=1+np.maximum(rgb.max(2)-.23,0)[:,:,None]*2.1
    elif key in ('M3.7','M3.8','M3.9','M3.10'):
        # The path bends across the tile. The substrate is dry broken soil under the turf.
        if key=='M3.7':
            grass=(x-209+74*np.sin((y-86)/132))/97
            grass+=.91*spot(176,444,91,97)
            colour=.94
        elif key=='M3.8':
            grass=(411-x+33*np.sin(y/63))/93-.78*spot(247,67,84,86)
            colour=.91
        elif key=='M3.9':
            grass=1.41*spot(280,76,166,107)+spot(80,305,129,117)-.29*spot(400,294,127,116)
            colour=1.02
        else:
            grass=1.45*spot(85,117,127,146)+1.15*spot(355,263,125,161)-.68*spot(85,430,121,79)
            colour=.89
        mask=np.clip(grass+.31*field(6)+.176*field(1.7),0,1)
        stems=.107*field(.9,4)+.065*field(5,1.3)
        z=.081*fine+.12*field(2.4)+mask*(.31+stems)-.18*pores
        rough=.904-.085*mask+.023*fine+.021*field(8)
        ao-=.055*pores+.042*(1-mask)
        rgb*=(1+(colour-1)*mask)[:,:,None]
        rgb/=1+np.maximum(rgb.max(2)-.29,0)[:,:,None]*1.65
    elif key=='M2.11':
        # Friable loose earth. Small dry clods over the two compacted sweeps.
        sweep=stroke([(31,407),(162,244),(221,217),(343,161),(433,0)],29)
        mask=np.clip(field(2.6)*.58-.52,0,1)*(1-.68*sweep)
        z=.08*fine+.26*mask+.095*field(5)-.16*pores
        rough=.916-.063*sweep+.026*fine
        ao-=.083*pores
    elif key in ('M3.12','M3.13'):
        # Old pressed mud and fibres. New surface water belongs to the weather pass.
        if key=='M3.12':
            smooth=spot(174,96,126,60)+spot(110,354,86,79)+spot(378,196,91,141)
            split=stroke([(345,158),(350,186),(332,196),(318,213)],3.8)
        else:
            smooth=spot(89,200,132,81)+spot(328,100,98,63)+spot(386,337,132,138)
            split=stroke([(272,63),(241,102),(237,148),(203,198)],2)
        mask=np.clip(smooth+.22*field(6),0,1)
        z=.046*fine+.163*field(2,7)*(1-.54*mask)-.64*split
        rough=.758-.164*mask+.029*fine
        ao-=.16*split+.054*pores
        rgb*=(1+.13*split-.12*mask)[:,:,None]
    elif key in ('M1.14','M1.15'):
        if key=='M1.14':
            moss=spot(81,118,92,44)+spot(204,297,112,96)+spot(395,164,92,55)+spot(412,371,59,96)
            mask=np.clip(moss+.18*field(4),0,1)
            crack=stroke([(308,217),(330,198),(365,199),(381,220)],3.1)
        else:
            mask=0*x
            crack=stroke([(217,277),(274,300),(319,349),(389,417)],5.4)
        gravel=np.clip(.71*field(2.4)+.28*field(4),-.49,.84)
        z=.087*fine+.26*gravel*(1-mask)+.13*mask*field(2)-.28*crack
        rough=.859+.041*mask+.031*fine+.026*gravel
        ao-=.084*pores+.083*crack
        rgb*=(.97+.19*crack)[:,:,None]
    elif key in ('M7.0','M7.1'):
        # Ribbed, compacted snow. Flatten the strongest blue cast in the old rake lines.
        if key=='M7.0':
            v=y-.63*x+.00049*(x-264)**2+5*field(31)
            bank=spot(291,287,194,163)+.53*spot(68,79,79,148)
        else:
            v=y-.41*x+14*np.sin(x/73)+7*field(24)
            bank=spot(416,263,130,179)+spot(142,445,117,113)
        mask=np.clip(bank+.18*field(5),0,1)
        ripple=np.sin(v*.68)*mask
        z=.076*field(3.3)+.089*ripple+.037*fine
        rough=.923-.054*mask+.019*fine
        rgb=rgb*.66+np.array([.146,.146,.14])
    elif key in ('M7.8','M7.9'):
        if key=='M7.8':
            crust=stroke([(34,107),(57,191),(87,251),(89,337),(112,418)],5.8)
            crust+=stroke([(212,361),(249,381),(292,421)],2.3)
        else:
            crust=stroke([(363,23),(357,82),(337,142),(319,180)],3.4)
            crust+=stroke([(119,308),(182,310),(232,319)],2.1)
        mask=np.clip(crust+.11*field(13),0,1)
        z=.055*fine+.125*field(3)+.22*field(17)-.37*mask
        rough=.951+.014*fine-.073*mask
        rgb=rgb*.75+np.array([.089,.091,.092])
        ao-=.042*mask
    elif key=='M8.11':
        # Granular snow islands around a translucent-looking, scuffed ice core.
        patches=spot(129,111,113,74)+spot(92,374,69,99)+spot(366,240,54,136)+spot(458,87,73,125)
        mask=np.clip(1.6*patches+.21*field(9),0,1)
        z=.019*fine+.18*mask+.063*mask*field(1.6)
        rough=.395+.51*mask+.041*field(5)
        rgb*=(.89+.06*mask)[:,:,None]
    elif key=='402_23_1':
        # The two fracture forks and the broken patch at the right lip.
        crack=stroke([(181,199),(187,214),(210,231),(228,231),(241,224),
                      (252,231),(265,230),(270,247),(258,261),(239,263)],1.35)
        crack+=stroke([(265,230),(280,221),(285,239),(282,253),(290,282),(300,296)],1.05)
        crack+=stroke([(425,182),(429,201),(435,214),(465,218),(481,214)],1.8)
        mask=np.clip(spot(254,232,107,82)+spot(437,199,62,54)+field(14)*.11,0,1)
        z=.052*fine+.061*field(2.5)-(.10+.13*mask)*pores-.38*crack
        rough=np.maximum(.90,.933+.012*field(17)+.018*fine+.03*mask+.023*pores)
        rgb*=.46
        ao-=.14*crack+.055*pores
    elif key=='400_02_1':
        # Lift the directional shadow beneath the cast cap and roll off its sunward edge.
        fall=np.exp(-np.maximum(y-94,0)/27)*(y>=94)
        rgb*=((.95+1.23*fall)*(1-.32*line(y,60,2.4)))[:,:,None]
        joints=sum(line(y,c,1.7) for c in (30,198,400,434,607,819,854,1020))
        centre=line(x,245.5,2.2)*(y>94)
        cap=line(y,55,3)+line(y,91,3.8)
        mask=spot(242,827,62,46)+.45*spot(389,385,36,99)
        z=.054*fine+.081*field(1.1,13)-.19*pores-.28*joints-.88*centre-1.08*cap
        z+=.115*mask*field(1.8)
        rough=.823+.028*field(5,60)+.035*fine+.085*mask+.045*joints
        ao-=.14*centre+.18*cap+.06*joints+.04*pores
    elif key=='409_03_1':
        # Pick out the broken aggregate at the actual large spalls.
        mask=sum(spot(*p) for p in [(146,52,5,3),(127,129,9,6),(237,170,7,5),
                  (26,155,6,6),(116,58,4,3),(100,72,5,5),(151,157,7,5)])
        z=.075*fine+.11*field(2.2)-.25*pores-.44*mask
        rough=.878+.032*field(9)+.024*fine+.08*mask
        rgb*= (.90+.26*line(y,255,6))[:,:,None]
        ao-=.11*mask+.06*pores
    elif key=='409_16_1':
        # Narrow precast return. Dense finer grit, minimal depth on the long runs.
        mask=spot(87,87,15,4)+spot(23,15,12,4)
        z=.046*fine+.048*field(3,1)-.14*pores-.085*mask
        rough=.894+.015*field(7,3)+.022*fine+.025*mask
        rgb*=.90
        ao-=.045*pores
    elif key=='404_08_1':
        # Grey wash, worn through to dry wood. Grooves follow the four cut boards.
        joints=sum(line(x,c,2.7) for c in (0,149.5,249,409,510,512))
        mask=sum(spot(*p) for p in [(48,385,11,6),(125,79,10,5),(460,196,10,8),
                                     (402,289,4,15),(202,210,9,4),(256,416,4,11)])
        split=stroke([(328,218),(327,240),(330,256),(327,285),(328,338),(326,390)],1.1)
        fibre=field(.78,24)
        z=.071*fibre+.045*field(2,70)+.021*fine-.93*joints-.25*split-.12*mask
        rough=.808+.021*fibre+.017*fine+.09*mask+.11*joints+.026*field(14,86)
        ao-=.21*joints+.09*split
        rgb*=(.96+.12*line(y,401,61))[:,:,None]
    elif key=='401_22_1':
        # Hex fastener, worn raised rails and oxidised painted web.
        a,b=x-63,y-272
        hexagon=np.maximum(abs(b),.866*abs(a)+.5*abs(b))
        bolt=np.clip((21.5-hexagon)/3,0,1)
        shoulder=line(hexagon,18,3)
        lip=line(x,12,2.2)+line(x,114,2.1)
        rails=np.clip((abs(x-63)-47)/5,0,1)
        mask=np.clip(.94*shoulder+.66*bolt+.94*lip-.32*pores,0,1)
        metal=np.clip((mask-.45)*3.8,0,1)
        z=.038*fine+.047*field(2.4)+rails*.96+lip*.36+bolt*1.72+.35*shoulder
        rough=.69+.03*field(7)+.02*fine-.24*mask+.086*pores
        ao-=.17*line(hexagon,24,4)+.11*(line(x,17,3)+line(x,108,3))
        # Replace the bolt's cast shadow with the adjacent painted web.
        repair=np.clip(spot(63,301,35,19)*1.55,0,1)*(1-bolt)
        rgb+=repair[:,:,None]*(np.roll(rgb,87,axis=0)-rgb)
        rgb*= (1+.42*line(x,19,9)-.34*lip)[:,:,None]
        rgb+=metal[:,:,None]*.115
    elif key=='302_01_1_argb8888':
        # The slot UVs rotate this cross. Extend the rounded profile beyond alpha for filtering.
        u,v=x-131.5,y-131.5
        wire=lambda d: np.sqrt(np.clip(1-(d/10)**2,0,1))
        mask=np.exp(-(v/12)**4)
        z=3.1*(wire(v)+wire(u)*(1-mask))+.045*field(2)
        rough=.631+.041*field(6)+.026*fine+.047*pores
        metal=np.clip(.84+.11*field(8)-.65*pores,0,1)
        # Flatten the hard painted-in opposing highlights across the wire, extend into holes.
        core=rgb[124:140,124:140].mean(axis=(0,1))
        rgb=core*(1+.07*field(11)[:,:,None])+.115
        ao-=.13*spot(131,132,11,17)
    elif key=='600_03_1':
        # Louvres converge slightly toward the foot of the grille.
        edge=np.minimum(x-20-.038*y,231-x-.028*y)
        grille=np.clip(edge/2,0,1)*np.clip(np.minimum(y-21,232-y)/2,0,1)
        bars=sum(line(y,c,3.8) for c in (38,56,74,92,110,129,146,164,182,200,218))
        centre=np.sqrt(((x-126)/15)**2+((y-117)/21)**2)
        badge=np.clip((1-centre)*9,0,1)
        ridge=line(centre,.88,.13)+line(x+.28*(y-117),125,2)*badge
        mask=np.clip(badge+.37*ridge,0,1)
        metal=mask*(1-pores)
        z=.033*fine+grille*(1-badge)*(1.36*bars-1.05)+1.55*badge+.32*ridge
        rough=.626+.022*fine+.025*field(11)+grille*(.169-.23*bars)-.30*badge
        ao-=grille*(1-badge)*(.235-.19*bars)
        # Remove the strip of baked sunlight from the olive enamel. Leave the badge bright.
        paint=np.array([.094,.083,.05])*(1+.095*field(7)[:,:,None])
        cover=(grille*(1-badge))[:,:,None]
        rgb=rgb*(1-cover)+cover*(paint*(.34+.67*bars[:,:,None])+.085*rgb)
        rgb=rgb*(1-.59*badge[:,:,None])+.22*badge[:,:,None]
    elif key=='600_23_1':
        # Tension folds radiating from three tie points. A rolled hem crosses the lower edge.
        left=stroke([(5,4),(12,25),(29,41),(49,47),(66,41),(82,17)],3.7)
        centre=stroke([(84,3),(93,23),(104,40),(120,44),(137,32),(153,9)],4)
        right=stroke([(164,4),(184,17),(213,51),(224,64),(251,34)],3.9)
        hem=line(y,250,1.35)
        mask=left+centre+right
        weave=np.sin(np.pi*x*.5)*np.sin(np.pi*y*.5)
        z=.025*weave+.023*fine+.23*field(4,42)+.38*field(11,83)+.39*mask+.39*hem
        rough=.871+.017*weave+.022*fine+.014*field(12,65)-.055*hem
        ao-=.065*line(y,253,1.5)+.043*mask
        rgb*=(.93*(1-.13*mask-.21*hem+.12*line(x,163,10)))[:,:,None]
    elif key=='600_34_1':
        # The sidewall, rolled rim, four vents, eight lug seats and hub cap share one disc.
        radius=np.hypot(x-259,y-258)
        rim=np.clip((157-radius)/2,0,1)
        lip=line(radius,152,3.1)
        bead=line(radius,162,2.2)
        vents=x*0
        for u,v in [(162,205),(304,159),(349,304),(207,350)]:
            theta=np.arctan2(v-258,u-259)
            a=(x-u)*np.cos(theta)+(y-v)*np.sin(theta)
            b=-(x-u)*np.sin(theta)+(y-v)*np.cos(theta)
            vents+=np.clip(4*(1-(a/14)**2-(b/27)**2),0,1)
        lugs=sum(spot(u,v,10,10) for u,v in [(258,194),(301,213),(317,259),(299,303),
                      (251,318),(207,299),(193,252),(212,206)])
        mask=np.clip(.92*lip+.96*lugs+.85*line(radius,37,2.6),0,1)
        metal=np.clip(1.7*mask-.33-.3*pores,0,1)
        rubber=.04*fine+.075*field(1.4)+.19*line(radius,182,1.6)+.14*line(radius,223,1.8)
        z=(1-rim)*rubber+rim*(.032*fine+.89*lip-1.16*vents+1.5*lugs+.69*line(radius,79,3))
        z+=1.2*np.clip((47-radius)/6,0,1)-.37*bead
        rough=(1-rim)*(.842+.024*fine+.031*field(18))+rim*(.649+.026*fine-.207*mask+.21*vents)
        ao-=.16*bead+.29*vents+.14*line(radius,50,5)
        rgb*= (1+.64*rim*line(y,181,70)-.38*lip)[:,:,None]
        rgb+=((.012+.003*field(18))*(1-rim)+.028*rim*(1-vents)+.10*metal)[:,:,None]
    elif key=='219_01_1':
        # Faded red ink sits on the face. The compressed crease runs down its left edge.
        mask=np.clip((rgb[:,:,0]-rgb[:,:,1]-.029)*28,0,1)*(y<62)*(y>16)
        crease=stroke([(42,5),(40,49),(39,84),(40,129),(40,184)],1.9)
        z=.039*fine+.027*field(1,4)-.19*crease-.155*line(y,19,1.6)
        rough=.886+.017*fine+.019*field(14)-.116*mask
        rgb*=(.95+.28*spot(39,70,69,117))[:,:,None]
        ao-=.07*crease
    elif key=='219_02_1':
        # The two folds and paper label are on the top and bottom faces only.
        mask=np.clip(np.minimum.reduce((x-180,235-x,y-29,71-y)),0,1)
        seam=np.maximum(line(x,126,2.1),line(y,134,2))
        z=.036*fine+.032*field(1,3)-.77*seam+.22*mask
        rough=.893+.019*fine+.013*field(12)-.146*mask+.05*seam
        ao-=.18*seam
        rgb*=(.95+.14*line(x,123,9)+.09*line(y,138,7))[:,:,None]
    elif key=='401_11_1':
        # Pinholes, larger air voids and a few small chips in the cast base.
        mask=sum(spot(*p) for p in [(378,17,3,4),(331,142,4,4),(352,177,4,4),
                 (124,220,4,2),(236,90,6,9),(293,380,3,3),(279,487,5,3)])
        z=.063*fine+.083*field(2.1)-.52*mask-.19*pores
        rough=.906+.021*field(12)+.02*fine+.06*mask+.044*pores
        ao-=.08*pores+.13*mask
        rgb*=.90
    elif key=='331_01_1':
        joints=sum(line(x,c,2.4) for c in (177,322,497,674,925))
        check=stroke([(821,64),(837,90),(849,116),(853,163),(860,192)],2)
        mask=spot(259,269,82,300)+spot(550,240,39,340)+spot(842,192,50,157)
        grain=field(.9,18)
        z=.042*fine+(.086+.061*mask)*grain+.105*field(3,76)-.87*joints-.47*check
        rough=.805+.023*grain+.021*fine+.082*mask+.08*joints
        ao-=.19*joints+.083*check
        rgb*=(.96-.116*mask)[:,:,None]
    elif key=='409_09_1':
        # The Mission 4 version has two tall joints and a horizontal sill at row 498.
        joints=line(x,77,2)+line(x,177,2.3)+line(y,498,2.5)
        mask=spot(137,210,6,4)+spot(197,370,4,4)+spot(33,486,4,7)+spot(246,466,5,11)
        z=.081*field(.9,17)+.105*field(2.5,91)+.029*fine-.76*joints-.35*mask
        rough=.796+.035*field(4,86)+.02*fine+.11*joints+.076*mask
        ao-=.13*joints+.1*mask
        rgb*=(.96+.69*line(y,2,52)+.18*line(y,463,41))[:,:,None]
    elif key=='311_01_1':
        # Level 5 local wall. Recessed horizontal courses and a coping, no conductor.
        seam=sum(line(y,c,1.8) for c in (68,127,226,335,395,507,564,647,736,792,918,974))
        seam+=line(x,260,1.4)*np.clip((y-384)/190,0,1)
        mask=stroke([(0,633),(41,630),(66,634),(102,642),(142,635),(185,631),(201,635),(222,647)],2)
        mask+=.42*spot(371,658,51,21)+.52*spot(160,662,47,19)
        z=.054*fine+.056*field(3)-.22*seam-.38*mask-.58*line(y,68,4)-.16*pores
        ao-=.065*seam+.103*mask
        rough=.858+.031*field(24)+.024*fine+.08*mask
        rgb*=(.95+1.48*np.exp(-np.maximum(y-69,0)/42)*(y>=69)-.23*line(y,4,7))[:,:,None]
    elif key=='319_10_1':
        # Worn green enamel with a dark return under the header. Wear here is oxide.
        mask=np.clip(.7*line(y,459,5)*line(x,82,27)+.49*line(y,487,34)+.5*line(y,24,7),0,1)
        valleys=sum(line(x,c,2.1) for c in (2,18,37,55,73,91,109,126,143,160,177,193,209,225,241))
        z=.026*fine-.91*valleys-.51*line(y,15,2)+.052*field(1.2,45)-.082*mask
        rough=.674+.029*field(3,59)+.017*fine+.155*mask+.047*valleys
        ao-=.08*valleys+.107*line(y,21,6)
        rgb*=(1+.85*line(y,24,8)+.31*line(y,506,46))[:,:,None]
    elif key=='410_02_1':
        # Sheet overlap at the break in the vertical runoff. Weathered coating remains insulating.
        lap=line(y,187,2.3)
        mask=np.clip(spot(378,345,103,179)+spot(56,449,70,94)+.36*lap,0,1)
        flutes=np.cos(2*np.pi*(x-13)/32)
        z=.69*flutes+.037*field(1.25,18)+.039*fine-.71*lap-.09*pores*mask
        rough=.681+.045*field(4,53)+.021*fine+.119*mask+.065*lap
        ao-=.11*lap+.026*(1-flutes)
        rgb*=(1+.22*line(y,8,47)-.1*line(y,108,76))[:,:,None]
    elif key=='608_01_1':
        joints=sum(line(y,c,2.1) for c in (1,74,185,258,366,438,510))
        check=stroke([(201,121),(242,127),(287,131),(327,130),(361,128)],1.2)
        mask=spot(310,213,38,12)+spot(309,49,27,13)+spot(268,339,19,10)+spot(345,377,7,5)
        grain=field(23,.85)
        z=.076*grain+.034*fine-.78*joints-.26*check-.14*mask
        rough=.76+.026*grain+.019*fine+.124*mask+.097*joints
        ao-=.17*joints+.09*check
        rgb*=.96
    elif key=='322_01_1':
        # Polished running lines, oxidised webs, ties and crushed rock are isolated by hand.
        rails=line(y,279,24)+line(y,724,25)
        heads=np.maximum(line(y,264,8),line(y,711,7))
        ties=sum(np.clip((34-abs(x-c))/4,0,1) for c in (51,225,409,564,724,902))
        ties*=np.clip((278-abs(y-491))/20,0,1)
        mask=np.clip((heads-.22)*1.95,0,1)
        metal=mask*(1-.18*pores)
        stone=np.clip(1-ties-rails*1.6,0,1)
        z=stone*(.179*fine+.25*field(3)+.33*field(7))+.04*fine+.51*ties+1.44*rails+1.08*heads
        rough=.819+.033*fine+.064*stone-.098*rails-.399*mask+.017*field(5)
        ao-=.096*stone*pores+.1*(line(y,302,5)+line(y,748,6))
        rgb*=(1-.31*line(y,271,2)-.29*line(y,715,2))[:,:,None]
        rgb+=.146*mask[:,:,None]
    elif key.startswith('713_'):
        # Glazing remnants on the cockpit, dark openings along the broken flank,
        # painted numbers on the tail. Only narrow abraded edges conduct.
        soot=x*0
        glazing=x*0
        stencil=x*0
        if key=='713_01_1':
            aperture=np.clip(np.minimum.reduce((x,143-x,y-30,102-y)),0,1)
            stencil=np.clip(spot(192,89,43,9)*2+spot(199,55,8,7),0,1)
            soot=np.clip(line(y,114,19)+.32*line(y,26,6)+aperture,0,1)
            metal=np.clip(stroke([(142,32),(143,58),(143,94)],1.2)*(.44+.6*field(2)),0,1)
            z=.046*fine-.49*aperture-.2*line(y,23,1.3)
            rgb+=.006*line(y,105,19)[:,:,None]
        elif key=='713_02_1':
            pane=np.clip(np.minimum.reduce((x-68,84-x,y-17,54-y)),0,1)
            slope=np.clip(np.minimum.reduce((x+.46*y-76,65-x,y-17,54-y)),0,1)
            quarter=np.clip(np.minimum.reduce((x+.62*y-60,72-x-.55*y,y-11,53-y)),0,1)
            glazing=np.maximum.reduce((pane,slope,quarter))
            soot=np.clip(.95*line(y,116,32)+.34*spot(23,51,19,44),0,1)
            metal=stroke([(66,21),(66,47),(66,54)],.7)*.63
            z=.048*fine*(1-glazing)-.32*glazing
            rgb+=.007*line(y,110,24)[:,:,None]
        elif key=='713_03_1':
            stencil=np.clip(spot(74,29,23,5)*1.6,0,1)
            soot=np.clip(.77*line(y,53,28)+.39*spot(165,21,50,21),0,1)
            metal=stroke([(10,13),(12,17),(15,19)],.75)*.72
            z=.034*fine+.027*field(6,1)-.087*spot(13,38,5,4)
            rgb+=.005*line(y,49,26)[:,:,None]
        else:
            soot=np.clip(.84*spot(99,80,54,94)+.44*line(y,116,23),0,1)
            score=stroke([(114,21),(108,39),(101,53),(89,73),(84,91)],1.2)
            metal=score*np.clip(.75+.4*field(3),0,1)
            z=.056*fine-.23*score+.045*field(3)
        mask=np.clip(soot+.12*field(5),0,1)*(1-glazing)*(1-stencil)
        metal*=1-glazing
        rough=(.728+.192*mask+.027*fine-.27*metal)*(1-glazing)+.219*glazing
        rgb=rgb*.94+metal[:,:,None]*.16
        ao-=.079*mask
    elif key=='328_02_1':
        # Yellow paint stops at the actual four breaks and stays dielectric.
        lane=np.clip(np.minimum(x-495,528-x),0,1)
        mask=lane*((y<80)|((y>=132)&(y<244))|((y>=300)&(y<412))|(y>=464))
        bank=np.clip((abs(x-512)-424+field(12)*3)/29,0,1)
        z=.052*fine+.056*field(1.7)-.14*pores+.11*mask+.124*bank*field(6)
        rough=.925+.018*fine-.151*mask+.028*bank
        rgb*=(.96-.08*bank)[:,:,None]
        ao-=.04*pores
    elif key=='328_04_1':
        # Old compacted tracks. Fresh precipitation is a separate runtime layer.
        track=stroke([(216,198),(257,199),(321,222),(363,236)],2.3)
        track+=stroke([(203,285),(262,311),(354,345),(405,372)],2.1)
        mask=np.clip(spot(245,286,215,140)+.21*field(7),0,1)
        z=.045*fine+.087*field(3.2)-.32*track
        rough=.955-.048*mask+.014*fine
        ao-=.07*track
        rgb*=.90
    elif key in ('902_01_1_argb8888','905_01_1_argb8888'):
        pine=key.startswith('902')
        # Two crossed billboard halves. Preserve all transparent gaps and neutralise
        # normals at the cut boundary. The bark guide follows the taper in each source.
        centre=255 if pine else 539-12*y/h
        trunk=np.clip((13 if pine else 18)*y/h+2-abs(x-centre),0,1)
        mask=trunk*np.clip((y-(653 if pine else 705))/115,0,1)
        crown=field(3 if pine else 7,7 if pine else 6)
        z=(.034*fine+.116*crown)*(1-mask)+.077*field(1.3,18)*mask
        rough=(.808 if pine else .755)+.033*crown+.025*fine+.096*mask
        rgb*=(1+.14*line(y,782,190))[:,:,None]
    elif key=='487_01_1':
        # Opaque facade atlas. Six ribbon windows, aluminium dividers and concrete spandrels.
        mask=x*0
        trim=x*0
        for top,bottom in [(102,155),(267,320),(420,474),(574,626),(724,779),(875,930)]:
            mask+=np.clip(np.minimum(y-top,bottom-y),0,1)
            trim+=line(y,top,2.4)+line(y,bottom,2.4)
        mullion=np.maximum.reduce([line(x,26+54*j,1.35) for j in range(19)])*mask
        metal=mullion*.74
        z=(.041*fine+.036*field(7,1))*(1-mask)-.66*mask+.49*mullion+.22*trim
        rough=(.781+.027*fine)*(1-mask)+mask*(.197+.015*field(9))+.214*mullion
        ao-=.113*trim
        rgb=rgb*(1-.39*mask[:,:,None])+np.array([.019,.025,.039])*mask[:,:,None]
    elif key=='463_01_1':
        # Ledges traced on the stacked blocks, with a crystalline lip and drips.
        shelves=[(6,66,33),(72,76,103),(205,29,260),(302,43,338),(308,116,407),
                 (418,63,482),(6,151,82),(175,177,228),(289,198,344),(444,205,486),
                 (97,223,159),(356,251,427),(447,274,496),(103,300,157),(171,302,228),
                 (319,336,375),(14,381,49),(216,374,274),(452,382,492),(379,446,417),
                 (116,505,183),(216,510,278),(343,526,450),(38,555,78),(213,599,277),
                 (339,618,376),(460,603,505),(55,641,110),(119,685,158),(234,711,334),
                 (402,680,491),(77,802,120),(91,837,197),(408,885,489),(265,898,307)]
        lip=x*0
        drip=x*0
        for a,b,c in shelves:
            lip[b-10:b+11,a:c]=line(y[b-10:b+11,a:c],b,3.8)
            drip+=line(x,c,1.3)*np.clip(1-(y-b)/65,0,1)*(y>b)
        mask=np.clip((lip+drip)*(.97+.17*field(2)),0,1)
        z=.045*fine+.107*field(1.7,11)+.62*lip+.24*drip-.19*pores
        rough=.761+.024*fine+.027*field(9)+.145*mask
        rgb*=(1-.31*lip)[:,:,None]
        ao-=.082*pores+.10*np.roll(lip,5,0)
    elif key=='463_02_1':
        mask=np.clip((14+field(2,5)*2-y)/5,0,1)
        drips=sum(line(x,a,1.05) for a in (13,24,29,58,77,91,114,134,157,189))*line(y,21,19)
        z=.082*field(1,6)+.041*fine+.53*mask+.37*drips-.36*line(y,56,1)
        rough=.828+.123*mask-.15*drips+.021*fine
        rgb*=(1-.17*mask-.26*line(y,57,1.5))[:,:,None]
    elif key=='236_01_1':
        # The luminous insert occupies only the lowest of the three apertures.
        mask=np.clip(np.minimum.reduce([x-73,255-x,y-332,450-y])/3,0,1)
        enamel=np.clip(np.minimum.reduce([x-71,y-194,310-y]),0,1)
        studs=spot(21,27,8,6)+spot(29,480,9,6)
        lips=sum(line(y,c,1.4) for c in (54,174,193,311,326,453))*(x>68)
        metal=np.clip(studs*1.6+.77*lips+.48*line(x,47,1.7),0,1)
        z=.026*fine*(1-mask)+.82*studs-.77*line(x,44,2)+.32*lips-.43*enamel+.34*mask
        rough=.633+.027*fine-.34*mask-.39*enamel-.21*metal
        ao-=.21*line(x,44,2)
    elif key=='200_04_1':
        # Forged chevrons. Rows alternate handedness and have a half-pitch offset.
        ridge=x*0
        for i in range(-1,5):
            for j in range(-1,6):
                u,v=51.2*j+10,64*i+7
                ridge=np.maximum(ridge,stroke([(u,v),(u+14,v+13),(u+20,v+29)],3.3))
                ridge=np.maximum(ridge,stroke([(u+24,v+61),(u+36,v+48),(u+42,v+34)],3.2))
        traffic=spot(118,123,136,157)
        mask=np.clip(ridge*(.76+.22*field(2))+.12*pores,0,1)
        metal=np.clip(.54+.36*mask-.32*spot(70,13,16,26)+.068*field(4),0,1)
        z=.92*ridge+.041*fine-.14*pores
        rough=.516+.046*field(4)-.23*mask*traffic
        rgb*=(1+.26*np.roll(ridge,2,1))[:,:,None]
    elif key=='463_04_1':
        joints=sum(line(y,b,2.1) for b in (129,263,399))
        for a,b,beds in [(0,129,[81,184,457]),(129,263,[13,260,404]),
                         (263,399,[80,222,314]),(399,512,[172,397])]:
            joints+=sum(line(x,c,2.6) for c in beds)*(y>=a)*(y<b)
        mask=np.clip(joints+.08*field(2),0,1)
        chips=pores*(.22+.41*spot(329,173,63,51)+.26*spot(68,345,53,66))
        z=.069*field(2)+.054*fine-.65*mask-chips
        rough=.773+.098*mask+.033*fine+.07*chips
        ao-=.19*mask+.13*chips
    elif key=='402_22_1':
        mask=np.clip(spot(153,170,112,148)+spot(397,386,87,162)+.09*field(13),0,1)
        z=.039*fine+.035*field(3)-pores*(.16-.07*mask)
        rough=.943-.048*mask+.017*fine
        ao-=.038*pores
    elif key=='434_01_1':
        joints=sum(line(y,b,1.6) for b in (198,229,399,434,606,641,815,855,1016))
        mask=np.clip(joints+.23*line(x,200,4)+.19*line(x,457,5),0,1)
        z=.043*fine+.049*field(2,11)-.28*mask-.18*pores
        rough=.914+.024*fine+.022*pores+.024*mask
        ao-=.10*mask+.06*pores
        rgb*=.86
    elif key=='301_01_1':
        side=(x<31)|(x>477)
        mask=(side&(y>29)&(y<485)).astype(float)
        gaps=sum(line(y,a,1.9) for a in (81,153,237,279,335,410))*(1-side.astype(float))
        gaps+=line(y,30,2)+line(y,486,2)+(line(x,32,2)+line(x,478,2))*((y>30)&(y<486))
        fibre=field(17,1.3)*(1-mask)+field(1.4,16)*mask
        z=.064*fibre+.036*fine-.71*gaps+.27*mask
        rough=.941+.021*fibre+.01*fine
        ao-=.162*gaps
        rgb*=(1+.81*line(y,38,12)+.33*line(x,37,11))[:,:,None]
    elif key=='601_18_1':
        recess=np.clip(np.minimum(x-107,145-x)/2,0,1)*((y<93)|(y>171))
        bosses=spot(126,75,11,10)+spot(126,188,11,10)
        rim=line(x,32,1.8)+line(x,219,1.8)
        mask=np.clip(3.2*bosses*(1-bosses)+.38*rim,0,1)
        metal=mask*np.clip(.81+.18*field(1.4),0,1)
        z=.029*fine-.66*recess+.92*bosses+.42*rim
        rough=.567+.048*field(4)+.132*recess-.281*mask
        ao-=.21*recess
        rgb*=(1+.27*recess)[:,:,None]
    elif key=='207_01_1':
        # Folded housing with a two-piece cover. Oxide and paint isolate the broad faces.
        fold=line(x,52,1.8)+line(x,3,1.4)+line(x,125,1.4)
        mask=np.clip((.49+.22*field(1.7,6))*fold+.58*spot(61,178,4,2),0,1)
        z=.024*fine-.49*fold+.21*line(x,49,1.5)
        metal=mask
        rough=.598+.033*field(3)-.22*mask
        rgb*=(1+.41*fold-.21*line(x,49,1.6))[:,:,None]
        ao-=.10*fold
    elif key=='316_04_1':
        # Twin warm fluorescent tubes. The dark valley is the reflector behind the glass.
        glass=line(y,18,6)+line(y,50,5.6)
        mask=np.clip((glass-.24)*2.1,0,1)
        z=.94*glass+.012*fine*(1-mask)
        rough=.476-.294*glass+.014*fine
        rgb=rgb*(.45+.53*mask[:,:,None])
    elif key=='409_18_1':
        mask=np.maximum.reduce([line(x,2,1.9),line(x,253,1.9),line(y,2,1.7),line(y,254,1.8)])
        divot=spot(146,206,3,2)+spot(90,81,1.5,3)
        z=.036*fine+.051*field(1.4,4)-.34*mask-.15*divot
        rough=.875+.026*fine+.035*mask
        ao-=.12*mask+.069*divot
        rgb*=.92
    elif key=='409_19_1':
        lower=np.clip((y-306)*.8,0,1)
        mask=np.clip(np.maximum(16-y,y-496),0,1)
        bead=line(y,5,1.3)+line(y,507,1.7)
        z=.027*fine+.049*field(11,1)*mask+.42*mask+.19*bead+.059*lower
        rough=.768-.155*lower+.03*fine+.059*mask
        rgb*=(1+.22*line(y,17,5))[:,:,None]
        ao-=.092*(line(y,16,2)+line(y,496,2))
    elif key=='426_01_1':
        stripe=np.clip(np.minimum(y-332,348-y),0,1)
        chip=stroke([(116,365),(135,369),(151,375),(191,379)],1.2)
        chip+=stroke([(117,414),(135,424),(171,425)],1.8)
        mask=np.clip(chip*(.63+.23*field(1.8)),0,1)
        metal=mask*.77
        z=.022*fine+.033*field(1.1,5)+.113*stripe-.19*chip
        rough=.543+.037*field(2,7)+.094*stripe-.148*mask
        rgb*=(1+.39*line(y,510,24))[:,:,None]
    elif key=='463_06_1':
        mask=np.clip(line(x,9,7)+line(x,249,7)+.31*spot(181,178,17,163)+.13*field(6,23),0,1)
        holes=pores*(.17+.28*mask)
        z=.047*fine+.08*field(2,11)-holes-.22*mask
        rough=.87+.03*fine+.062*mask
        rgb*=(1-.22*mask)[:,:,None]
        ao-=.27*holes
    elif key=='456_01_1':
        # Sliding steel leaf, pressed vents and separate machined hinge on the left.
        hinge=np.clip(np.minimum.reduce([x-38,89-x,y-401,689-y])*.4,0,1)
        barrel=hinge*np.sqrt(np.maximum(0,1-((x-64)/27)**2))
        collars=sum(line(y,c,3) for c in (439,478,526,560,584,614,646))*hinge
        vents=sum(line(y,c,1.9) for c in [*range(322,406,12),*range(490,605,12)])*((x>234)&(x<348))
        badges=spot(116,478,10,9)+spot(118,598,9,10)
        border=stroke([(386,35),(386,146),(493,176),(493,258),(389,295),(389,687),
                       (285,735),(285,879),(386,913),(386,999),(28,999),(28,714),(204,638)],2.3)
        mask=np.clip(.71*barrel+.24*collars+.55*badges+.34*border,0,1)
        metal=np.clip(mask*(1+.09*field(2)),0,1)
        z=.034*fine+.043*field(1.4,19)+1.2*barrel-.31*collars-.35*vents+.26*border-.49*badges
        rough=.632+.049*field(5,12)-.39*mask+.08*vents
        rgb*=(1-.33*line(x,50,6)*hinge+.71*line(x,78,6)*hinge+.38*line(y,705,8))[:,:,None]
        ao-=.12*vents+.09*collars
    elif key=='458_05_1':
        # Overhanging jamb lip. Lift its projected shadow without filling the fracture at x190.
        mask=line(y,71,2.4)+.68*line(y,118,2.1)
        split=stroke([(218,5),(207,22),(189,41),(193,55),(180,70)],1.2)
        z=.055*fine+.047*field(5,1.6)-.21*pores-.53*mask-.32*split
        rough=.788+.036*fine+.069*mask
        rgb*=(1+.94*line(y,79,14)-.19*line(y,65,3))[:,:,None]
        ao-=.14*mask+.057*pores
    elif key=='302_03_1_argb8888':
        wire=sum(line(y,c+2.25*np.sin(x*.117),3.3) for c in (46,127,205))
        wraps=spot(127,44,17,8)+spot(27,128,14,9)+spot(205,205,15,9)
        mask=np.clip(wraps+.25*field(5),0,1)
        metal=np.clip(.83+.12*field(2)-.45*mask-.42*pores,0,1)
        rough=.54+.17*mask+.041*fine
        z=.61*wire+.36*wraps+.023*fine
        rgb=np.array([.207,.182,.157])*(1-.35*mask+.11*field(4))[:,:,None]
    elif key=='408_01_1':
        # Follow the courses and broken top lips in the HD revetment. No metallic signal.
        relief=x*0
        for u,v,rx,ry in [(53,22,82,57),(165,18,85,56),(325,58,102,72),(416,20,81,61),
                           (76,109,69,41),(222,120,98,28),(404,149,86,32),(445,85,65,41),
                           (31,188,58,53),(154,200,79,56),(303,201,83,42),(472,198,79,49),
                           (68,283,88,45),(231,291,98,38),(398,282,110,59),(116,351,81,48),
                           (272,355,93,42),(431,351,89,35),(28,414,53,52),(160,431,84,53),
                           (314,420,91,39),(463,415,77,34),(68,482,88,41),(249,494,99,36),(399,482,91,46)]:
            relief=np.maximum(relief,spot(u,v,rx,ry))
        split=stroke([(82,180),(148,200),(221,202)],1.8)+stroke([(69,426),(177,424),(218,425)],1.7)
        mask=np.clip((.46-relief)*3.1,0,1)
        z=3.85*relief-.45*split+.071*field(1.7)+.043*fine
        rough=.854+.028*fine+.053*mask
        ao-=.24*mask+.11*split
        rgb*=(1+.72*mask-3.1*np.gradient(relief,axis=0))[:,:,None]
    elif key=='600_28_1':
        radius=np.hypot(x-63,y-59)
        rim=line(radius,48,1.9)
        stripe=np.clip(np.minimum(y-49,81-y),0,1)
        mask=rim*np.clip(.61+.23*field(3),0,1)
        z=.51*rim+.64*np.clip((49-radius)/6,0,1)+.018*fine
        metal=.84*mask
        rough=.559+.047*stripe-.21*mask+.026*fine
        rgb*=(1-.64*rim+.61*line(y,106,16)-.23*spot(62,42,33,64))[:,:,None]
    elif key=='621_04_1':
        # Paired sunken pockets with a bevel on all four sides.
        well=x*0
        edge=x*0
        for l,r in [(13,203),(306,494)]:
            for t,b in [(17,228),(250,436)]:
                depth=np.minimum.reduce([x-l,r-x,y-t,b-y])
                well+=np.clip(depth/9,0,1)
                edge+=line(depth,1,1.9)
        marks=spot(474,410,7,10)+spot(47,415,25,8)
        mask=np.clip(edge*(.42+.26*field(5))*(1-marks),0,1)
        z=.025*fine-.97*well+.37*edge-.34*line(x,255,1.9)
        rough=.64+.044*field(2,11)-.24*mask
        metal=mask
        ao-=.15*edge
        rgb*=(1+.69*well*(line(y,31,18)+line(y,262,16)))[:,:,None]
    elif key=='409_02_1':
        # Mortar beds and offset perpend joints. Keep the mineral stains in the lower courses.
        joints=x*0
        bed,perp=field(20)*.69,field(1,31)*.6
        for j,c in enumerate([29,82,139,193,248,303,358,414,469,524,580,636,693,747,802,859,914,967,1018]):
            row=slice(c-9,c+61)
            joints[row]+=line(y[row],c+bed[row],2.1)
            for u in range(80 if j%2 else 1,1024,152):
                joints[row]+=line(x[row],u+perp[row],1.45)*(y[row]>c)*(y[row]<c+54)
        mask=np.clip(joints,0,1)
        z=.057*fine+.11*field(3,2)-.52*mask-.21*pores
        rough=.841+.042*mask+.031*fine
        ao-=.137*mask+.054*pores
        rgb*=(1+.38*line(y,1019,61)-.12*line(y,305,166))[:,:,None]
    elif key=='300_06_1':
        # Oxidised green drum. Dirt and red oxide remain insulating across both stiffening beads.
        bead=sum(line(y,c,8.5) for c in (28,319,658,1004))
        mask=np.clip(spot(151,302,70,23)+spot(91,773,133,26)+spot(135,932,114,42)+.18*field(5),0,1)
        metal=np.clip((bead-.61)*1.7,0,1)*(1-mask)*np.clip(.33+.44*field(3),0,1)
        z=1.44*bead+.029*fine+.085*mask*field(2)-.13*pores
        rough=.641+.172*mask+.026*fine-.19*metal
        rgb*=(1+.61*np.roll(bead,13,0)-.26*bead)[:,:,None]
    elif key=='311_02_1':
        mask=np.clip(np.maximum(54-y,y-857+field(8)*34)/67,0,1)
        cap=line(y,65,4.4)+line(y,123,3)
        joint=sum(line(y,c,1.8) for c in (172,225,279,337,396,451,513,573,633,697,761,811))
        z=.051*fine+.087*field(3)-.19*pores+.44*mask+.58*cap-.24*joint*(1-mask)
        rough=.867+.096*mask+.019*fine
        rgb*=(1+.92*line(y,85,31)-.18*mask)[:,:,None]
        ao-=.09*joint*(1-mask)
    elif key=='359_01_1':
        mask=np.clip(line(x,6,6)+line(y,6,5)+spot(454,221,36,22)+.078*field(7),0,1)
        z=.051*fine+.059*field(2)-.17*pores-.22*mask
        rough=.94+.014*fine+.023*mask
        ao-=.06*pores
        rgb*=(.73-.16*mask)[:,:,None]
    elif key=='600_06_1':
        mask=line(y,4,2.3)+line(y,60,2.2)
        z=.32*mask+.018*fine
        rough=.77-.11*mask+.037*fine
        rgb=rgb*.58+np.array([.012,.01,.009])
    elif key=='600_24_1':
        latch=stroke([(88,0),(132,44),(178,0)],2.2)+spot(132,37,8,7)+spot(133,70,5,4)
        frame=np.minimum.reduce([x-15,240-x,y-89,234-y])
        mask=np.clip(.85*latch+.2*line(frame,0,1.3),0,1)
        metal=mask
        z=.031*fine-.71*np.clip(frame/5,0,1)+.57*latch
        rough=.567+.033*field(4)-.27*mask
        rgb*=(1+.69*line(frame,6,5)+.37*np.roll(latch,7,0))[:,:,None]
        ao-=.11*line(frame,1,2.7)
    elif key=='600_25_1':
        mask=line(x,82,25)+line(x,194,30)
        weave=np.sin(x*2.7)*np.cos(y*2.2)
        z=.055*weave+.035*fine+.21*mask+.057*field(1.7,14)
        rough=.886+.015*weave+.022*fine
        rgb*=(.86+.25*mask)[:,:,None]
    elif key=='600_31_1':
        stays=line(x,84,2.8)+line(x,405,2.6)
        grip=spot(143,83,16,3)+spot(362,83,16,3)
        mask=np.clip(.84*grip+.2*stays,0,1)
        metal=mask
        z=.024*fine+.53*stays+.74*grip+.39*line(y,18,2.2)+.32*line(y,118,2.3)
        rough=.611+.036*field(7,2)-.241*mask
        rgb*=(1+.56*line(y,51,13)+.29*line(y,100,17))[:,:,None]
    elif key=='405_02_1':
        mask=line(y,25,2.4)+line(y,104,1.8)+line(y,121,2)
        z=.029*fine+.044*field(22,1.5)+.45*mask-.63*line(y,40,9)
        rough=.726+.033*fine-.052*mask
        rgb*=(1+.98*line(y,38,10)-.22*mask)[:,:,None]
        ao-=.083*line(y,31,3)
    elif key=='405_03_1':
        mask=stroke([(87,60),(152,63),(211,61),(291,66),(353,63)],1.05)
        z=.061*field(24,1.4)+.034*fine-.23*mask
        rough=.78+.046*field(14,3)+.089*mask
        ao-=.12*mask
        rgb*=(1+.24*line(y,7,17))[:,:,None]
    elif key=='319_01_1':
        valleys=sum(line(x,c,2.05) for c in range(7,256,17))
        mask=np.clip(valleys+.32*line(y,22,5),0,1)
        z=.024*fine-.79*mask+.35*line(y,462,2.5)
        rough=.611+.048*field(3,11)+.077*mask
        ao-=.11*mask
        rgb*=(1+.31*mask+.84*line(y,24,9)+.52*line(y,491,34))[:,:,None]
    elif key=='401_02_1':
        mask=np.clip(spot(342,592,321,91)+spot(810,613,186,66)+.11*field(12),0,1)
        z=.053*fine+.064*field(2,4)-(.165+.18*mask)*pores
        rough=.91+.023*fine+.027*mask
        rgb*=(.84+.27*line(y,7,21))[:,:,None]
        ao-=.08*pores
    elif key=='401_23_1_argb8888':
        # Insulated catenary. The narrow twisted spans are cut out by the source coverage.
        mask=line(y,5+61*(1-((x-277)/277)**2),4)
        z=.26*mask+.021*field(4,1)
        rough=.752+.022*fine
        rgb=np.array([.032,.029,.026])*(1+.07*field(5)[:,:,None])
    elif key=='608_02_1':
        mask=line(x,3,1.4)+line(x,125,1.7)
        z=.024*fine-.23*mask+.036*field(2)
        rough=.678+.049*field(3)-.149*mask
        metal=np.clip(mask*(.37+.21*fine),0,1)
        rgb*=(1+.37*line(x,5,2))[:,:,None]
    elif key=='605_01_1_argb8888':
        # Wheel flanges emerge from behind the bogie on the lower arc only.
        flange=x*0
        hub=x*0
        for u in (83,428):
            radius=np.hypot(x-u,y-171)
            flange+=line(radius,73,6.8)*np.clip((y-189)/25+np.abs(x-u)/68,0,1)
            hub+=spot(u,172,18,21)
        rod=stroke([(229,123),(229,175),(288,175)],2.3)+stroke([(329,122),(329,171)],1.9)
        mask=np.clip(flange+.54*hub+.78*rod,0,1)
        metal=np.clip(mask*(.94+.062*field(2)),0,1)
        z=.45*flange+.79*hub+.31*rod+.027*fine
        rough=.653-.37*mask+.041*field(4)
        rgb=rgb*(1-.41*mask[:,:,None])+np.array([.114,.105,.093])*mask[:,:,None]
        ao-=.07*line(y,85,2.1)
    elif key=='605_02_1':
        # Small painted edge strip. Keep the two-pixel wear band inside the atlas gutter.
        mask=line(x,3,1.3)+line(x,28,1.6)
        z=.115*mask+.017*fine
        rough=.606-.15*mask+.025*fine
        metal=.31*mask
        rgb+=.009
    elif key=='605_08_1':
        pocket=np.clip(np.minimum.reduce([x-151,360-x,y-101,208-y])/7,0,1)
        rails=(line(x,82,2.1)+line(x,430,2.1))*np.clip(np.minimum(y-40,230-y),0,1)
        bolt=spot(102,82,5,5)+spot(411,82,5,5)
        vent=sum(line(y,c,1.9) for c in (137,154,171))*(spot(37,149,18,54)+spot(474,149,18,54))
        mask=np.clip(.62*rails+.84*bolt+.37*vent,0,1)
        metal=mask
        z=.031*fine-.78*pocket+.41*rails+.71*bolt-.43*vent
        rough=.584+.077*pocket-.226*mask+.035*field(3)
        rgb=rgb*(1+.37*line(y,56,19)[:,:,None])+.009
        ao-=.084*pocket+.11*vent
    elif key=='412_01_1':
        # Grey wash exposing pale wood. Moss comes up from the base, below the split.
        joint=sum(line(x,c,2.4) for c in (42,144,249,351,452))
        mask=np.clip((y-890)/105+.15*field(5,16)+.34*spot(198,199,48,53),0,1)
        split=stroke([(178,275),(186,356),(179,440),(189,509),(197,549)],1.8)
        split+=stroke([(129,337),(127,389),(131,439)],1.9)
        z=.064*field(1.3,19)+.043*fine-.63*joint-.32*split
        rough=.807+.04*field(2,19)+.094*mask+.021*fine
        ao-=.14*joint+.11*split
        rgb*=(1+.31*joint-.13*line(y,231,124))[:,:,None]
    elif key=='429_09_1':
        seams=sum(line(x,u,2.3) for u in (11,119,232,355,477,591,701,811,920))
        mask=stroke([(986,27),(963,61),(959,99),(940,127)],2.2)
        mask+=stroke([(427,52),(421,82),(419,168),(436,214)],2.5)
        mask+=stroke([(124,152),(115,191),(127,205)],3.3)
        z=.072*field(1.5,23)+.032*fine-.61*seams-.36*mask
        rough=.83+.028*fine+.061*mask
        ao-=.147*seams+.13*mask
        rgb*=(1-.23*line(x,306,39)+.32*line(x,396,47)+.25*seams)[:,:,None]
    elif key=='300_02_1':
        mask=np.clip(.71+.22*field(6)-.72*spot(184,40,42,49)-.43*spot(96,219,23,51),0,1)
        z=.029*fine+.067*mask*field(1.6)-.08*pores
        rough=.633+.226*mask+.027*fine
        # Residual primer covers the dull grey patches, so even these are dielectric.
    elif key=='301_03_1':
        gap=sum(line(y,c,1.9) for c in (80,152,236,279,335,409,486))*(x>33)*(x<477)
        rail=np.clip(np.maximum(36-x,x-475),0,1)
        mask=np.clip(np.maximum(36-y+9*np.cos(x/31),y-492+8*np.sin(x/47))/5,0,1)
        mask=np.maximum(mask,np.roll(gap,-4,0)*np.clip(1.6*rail+line(x,48,27)+line(x,457,34)+.27*field(12),0,1))
        z=(.065*field(17,1.3)*(1-rail)+.066*field(1.4,15)*rail-.62*gap)*(1-mask)+.82*mask+.041*fine
        rough=.842+.125*mask+.018*fine
        ao-=.15*gap*(1-mask)
        rgb*=(1+.91*line(y,47,10)*(1-mask)-.17*mask)[:,:,None]
    elif key=='413_01_1':
        straps=line(x,153,3.8)+line(x,377,3.8)
        rivets=line((y+9)%18,9,1.45)*(line(x,162,1.6)+line(x,386,1.6))
        oxide=spot(112,141,96,24)+spot(275,137,118,39)+spot(169,538,138,116)
        oxide+=spot(319,974,107,61)+spot(112,819,60,117)
        mask=np.clip(oxide+.17*field(7,12),0,1)
        metal=np.clip(.74*rivets+.21*straps,0,1)*(1-mask)
        z=.028*fine+.32*straps+.41*rivets+.081*field(2.1)*mask-.22*line(y,742,1.7)
        rough=.633+.208*mask+.023*fine-.239*metal
        rgb*=(.92+.19*line(x,148,4)+.17*line(x,371,5))[:,:,None]
        ao-=.073*straps
    elif key=='600_30_1_argb8888':
        # Forward glazing uses the mapped transmittance and the traced pane layer.
        mask=np.clip(.54*line(x,14,5)+.42*line(x,111,12)+.51*line(y,107,14)+.085*field(3),0,1)
        z=.008*mask*field(2,8)
        rough=.063+.17*mask
        rgb=np.array([.84,.89,.93])*(1-.23*mask[:,:,None])
    else:
        raise KeyError(key)

    dx=(np.roll(z,-1,1)-np.roll(z,1,1))*.5
    dy=(np.roll(z,-1,0)-np.roll(z,1,0))*.5
    normal=np.stack((-dx,dy,np.ones_like(z)),axis=-1)
    normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    orm=np.stack((ao,np.clip(rough,.03,.985),metal),axis=-1)
    return dict(Base=rgb,Normal=.5+.5*normal,ORM=orm,Mask=np.repeat(mask[:,:,None],3,axis=2))
