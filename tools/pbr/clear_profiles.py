"""Principled starting points for the clear-weather study. Roughness is perceptual.
Each row has a median, wear contrast, broad relief, colour contrast, red/green/blue
multipliers in display space, and the strength of the low-frequency light removal.
The individual mesh studies supply the directional grooves, metal masks and seams.
"""
import re
PROFILES = {
    #                             rough spread relief contrast   R     G     B    de-light
    'formwork':                  (.72, .080, 1.72, .12, .98, 1.01, 1.03, .17),
    'render':                    (.77, .048, 1.35, .08, .99, 1.01, 1.03, .10),
    'brick':                     (.77, .082, 1.65, .12, 1.05, .99, .95, .15),
    'foundation':                (.75, .094, 1.55, .14, .99, .99, .98, .16),
    'paving':                    (.62, .088, 1.80, .14, .96, .99, 1.03, .19),
    'trowel':                    (.56, .075, 1.68, .10, 1.02, 1.03, 1.04, .16),
    'asphalt':                   (.78, .074, 1.69, .14, .92, .95, .98, .15),
    'boards':                    (.65, .075, 1.54, .12, 1.06, 1.01, .94, .18),
    'timber':                    (.53, .067, 1.43, .12, 1.06, 1.01, .97, .14),
    'oxidised':                  (.75, .088, 1.52, .12, 1.04, .97, .91, .12),
    'machined':                  (.36, .053, 1.27, .08, 1.06, 1.08, 1.09, .12),
    'blued':                     (.39, .041, 1.28, .10, .99, 1.03, 1.09, .14),
    'rolled':                    (.46, .066, 1.53, .12, .97, 1.01, 1.04, .14),
    'enamel':                    (.38, .051, 1.36, .09, 1.01, 1.02, 1.03, .13),
    'cargo':                     (.48, .064, 1.54, .11, 1.03, 1.06, 1.02, .16),
    'airframe':                  (.52, .078, 1.42, .12, 1.08, 1.06, 1.03, .15),
    'scorched':                  (.77, .074, 1.47, .12, 1.07, 1.01, .97, .12),
    'rubber':                    (.68, .056, 1.38, .08, 1.04, 1.05, 1.06, .13),
    'canvas':                    (.78, .057, 1.67, .09, 1.06, 1.07, 1.03, .18),
    'fabric':                    (.77, .048, 1.41, .07, 1.02, 1.02, 1.01, .09),
    'leather':                   (.52, .054, 1.44, .09, 1.05, 1.04, 1.02, .10),
    'polymer':                   (.46, .049, 1.26, .07, 1.02, 1.03, 1.04, .08),
    'paper':                     (.76, .036, 1.23, .05, .98, .98, .97, .07),
    'frost':                     (.81, .052, 1.43, .11, .98, 1.00, 1.02, .10),
    'needle':                    (.64, .051, 1.30, .11, .97, 1.04, .96, .08),
    'gravel':                    (.75, .085, 1.49, .15, .95, .96, .99, .16),
    'earth':                     (.79, .085, 1.55, .12, 1.03, .97, .91, .16),
    'grass':                     (.81, .054, 1.45, .11, .95, 1.05, .96, .11),
    'packed dirt':               (.66, .101, 1.62, .13, .94, .94, .93, .14),
    'rock':                      (.73, .084, 1.61, .15, .96, .98, 1.02, .18),
    'powder':                    (.90, .036, 1.49, .08, .98, .995, 1.01, .07),
    'crust':                     (.72, .092, 1.62, .13, .95, .98, 1.02, .09),
    'glaze':                     (.58, .078, 1.39, .10, .96, .99, 1.03, .11),
}
# Explicit assignments to the previously reviewed, numbered studies. Texture
# names alone are not unique across RES archives. Never route a map by substring.
GROUPS = {
 'formwork':'concrete form courses', 'render':'plaster coping', 'brick':'brick masonry blocks',
 'foundation':'stone', 'paving':'pavers tiles floor', 'boards':'boards planks crate',
 'timber':'woodv woodh stock wainscot', 'oxidised':'rust',
 'machined':'steel alloy brass bronze chrome fastener bolt bolts hinge hub wheelrim hammer tools gear thread',
 'blued':'blue bore rib', 'rolled':'grille hatch louvre brace panel frame vent ventdoor shutter bars rack rivets plate doors latch tread straps ladder lift recess',
 'cargo':'olive container corrug siding drum track yellowgrill camogrill cab trucktail bumper',
 'enamel':'coat enamel stripe yellow red white green redcar redfront blackcar ceramic vending',
 'rubber':'rubber grip treadrubber wheel', 'airframe':'airframe tail tailplane nose cockpitpanel',
 'scorched':'burnt', 'canvas':'canvas canvaswood','fabric':'twill cotton wool vest pouch knit harness strap',
 'leather':'leather boot glove', 'polymer':'plastic dash cap switch button keypad timer oven',
 'paper':'paper sign hazard', 'frost':'frostwall snowcap snowbase snowtop frostone frostbag frostbrick snowside',
 'powder':'snow','needle':'canopy','grass':'turf','earth':'dirt','rock':'shingles',
}
BY_STYLE={s:k for k,v in GROUPS.items() for s in v.split()}
DIRECT={
 'formwork':'Formed concrete|Concrete fascia|Concrete band|Concrete column|Office facade|Concrete panels',
 'foundation':'Rough foundation|Perimeter masonry','brick':'Brickwork|Defensive revetment',
 'trowel':'Grey slab floor|Concrete apron|Platform concrete','paving':'Stone paving',
 'asphalt':'Runway asphalt','boards':'Tower boards|Fence boards|Grey boards|Planks|Crate boards|Wagon boards|Truck rear board',
 'timber':'wood door','rolled':'Blast door hatch|Blast door panel|Corner straps|Corrugated roof|Steel panel|Pressed tread plate|Wagon underframe|Tower leg|Wheel housing|Truck tank end|Olive truck grille',
 'cargo':'Green container|Blue container|Weathered shed siding|Weathered siding|Green siding|Green fascia|Worn green barrel|Truck tailgate|Dark truck bed inset|Cargo door',
 'frost':'Snowy tarmac|Snowy coping|Snowy crate|Snowy plinth|Frosted masonry',
 'needle':'Pine branches|Leaf canopy','machined':'Rail and ballast|Chain link|Barbed wire|Overhead cable|train wheels',
 'oxidised':'Rust','rubber':'Tyre and hub|black trim','canvas':'Canvas truck cover|Truck canopy lining',
 'scorched':'Burnt airframe|Burnt tail|Scorched skin','airframe':'Wrecked airframe',
 'paper':'Printed carton|Cardboard boxes','render':'Two tone cabin lining','enamel':'Red cabin trim',
 'gravel':'Mossy gravel|Mossy grit|Grey gravel|Brown scree','earth':'Loose soil|Craggy dirt|Dry earth',
 'grass':'Grass path|Grass edge|Patchy grass','packed dirt':'Wet mud A|Wet mud B',
 'rock':'Cliff A|Cliff B|Ochre rock|Dry outcrop|Exposed rocks|Frozen cliff A|Frozen cliff B',
 'powder':'Fresh snow A|Fresh snow B','crust':'Rock in snow|Patchy snow|Packed snow A|Packed snow B|Snow patches|Icy ridge A|Icy ridge B|Icy ridge C|Icy ridge D',
 'glaze':'Patchy ice A|Patchy ice B',
}
BY_NAME={s:k for k,v in DIRECT.items() for s in v.split('|')}
def family(r):
    return BY_STYLE.get(re.sub(r'\d+$','',r['Finish'])) if r['Finish'] else BY_NAME.get(r['Name'])
