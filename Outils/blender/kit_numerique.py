"""L'architecture « Techno » et le matériel des business d'informatique : cyber, réparation, boutique, agence web, studio de jeux et centre de données.

Mêmes travées et mêmes règles que kit_facades.py : 2,6 m de large, z = 0 au nu du mur, la rue du côté des z négatifs.
Les rôles Led brillent de jour comme de nuit.
"""
import math

from kit import BAY, GROUND, STOREY, module
from kit_facades import DEEP, SIDES, SPAN, deck, glass_rail, plain
from kit_objets import base, board, counter, posts

W, H, G = BAY, STOREY, GROUND


# ---------------------------------------------------------------- Façades

def strip(m, y, z=-.07, w=W, paint='Led', x=0.):
    """Un ruban lumineux dans sa gorge."""
    m.block('Dark', x, y - .035, z + .025, w, .11, .05)
    m.block(paint, x, y, z - .005, w, .04, .03)


def joints(m, high=H, step=.65):
    """Les joints creux des grands panneaux."""
    for i in range(1, round(W / step)):
        m.block('Deep', -W / 2 + step * i, .1, -.006, .018, high - .2, .012)
    m.block('Deep', 0, .62, -.006, W, .018, .012)


def code(m, x, y, z, w, h, rows=7, paints=('Led', 'LedGreen', 'LedPink', 'White')):
    """Un écran et ses lignes de code, décalées comme les vraies."""
    m.block('Rubber', x, y, z, w, h, .05, .012)
    m.slip('Screen', x, y + .04, w - .07, h - .08, z - .028)
    line = (h - .14) / rows
    indent = 0
    for i in range(rows):
        left = x - w / 2 + .08 + indent * .07 * w
        long = (w - .2) * (.25 + .45 * m.dice.random())
        long = min(long, x + w / 2 - .08 - left)
        top = y + h - .09 - line * (i + .7)
        part = long * (.25 + .3 * m.dice.random())
        m.slip(paints[i % len(paints)], left + part / 2, top, part, line * .38, z - .031)
        m.slip(paints[(i * 3 + 1) % len(paints)], left + part + .03 + (long - part) / 2, top, max(.03, long - part - .03), line * .38, z - .031)
        indent = max(0, min(3, indent + (1, 1, -1, 0, 1, -1, -1)[i % 7]))


@module('a8', W, H)
def tech_a(m):
    """Une fenêtre en ruban, son brise-soleil et sa ligne de lumière."""
    m.wall('Main', W, H, [(-1.24, 1.24, 1., 2.4)])
    m.pane(0, 1., 2.48, 1.4, cols=3, frame='Dark', bar=.05, curtain=False)
    joints(m)
    for i in range(3):
        m.box('Trim', (0, 2.56 - i * .16, -.3 + i * .02), (W, .025, .24), turn=(0, 18, 0))
    for x in (-1.05, 0, 1.05):
        m.block('Dark', x, 2.14, -.2, .03, .46, .38)
    strip(m, .84)
    m.block('Trim', 0, H - .16, -.02, W, .16, .2, .01)


@module('b8', W, H)
def tech_b(m):
    """Des lames verticales devant toute la vitre, plus ou moins sorties : la façade ondule."""
    m.wall('Main', W, H, [(-1.24, 1.24, .22, 2.86)])
    m.pane(0, .22, 2.48, 2.64, cols=4, frame='Dark', bar=.05, curtain=False)
    count = 9
    for i in range(count):
        out = .16 + .2 * (.5 + .5 * math.sin(2 * math.pi * i / count))
        x = -W / 2 + W * (i + .5) / count
        m.block('Accent' if i % 3 == 1 else 'Trim', x, .1, -out / 2 - .02, .05, H - .26, out, .008)
        if i % 3 == 1:
            m.block('Led', x, .3, -out - .03, .02, H - .7, .02)
    for y in (.1, H - .2):
        m.block('Dark', 0, y, -.12, W, .05, .2)
    m.block('Trim', 0, H - .16, -.02, W, .16, .2, .01)


@module('c8', W, H)
def tech_c(m):
    m.wall('Main', W, H, [(-1.2, 1.2, .12, 2.6)])
    m.pane(0, .12, 2.4, 2.48, cols=3, frame='Dark', bar=.05, curtain=False)
    deck(m, W - .06, .95, 'Trim', high=.18)
    strip(m, .07, -.96, W - .2)
    glass_rail(m, W - .1, .95, .18, .95)
    for side in SIDES:
        m.block('Accent', side * (W / 2 - .05), 0, -.34, .08, H - .1, .7, .01)
    m.planter(-.6, .18, -.58, .9, 'Dark', .32, .3, False)
    m.block('Trim', 0, H - .16, -.02, W, .16, .2, .01)


@module('g8', W, G)
def tech_ground(m):
    """La vitrine : deux écrans qui défilent et un socle éclairé."""
    m.wall('Main', W, G, [(-1.24, 1.24, .2, 2.86)])
    m.pane(0, .2, 2.48, 2.66, z=.17, cols=2, frame='Dark', bar=.05, curtain=False)
    m.block('StoneDeep', 0, 0, -.03, W, .18, .12, .01)
    strip(m, .2, -.05)
    code(m, -.58, 1.2, .2, .92, .64)
    code(m, .6, 1.45, .2, .8, 1.05, 11)
    for x, h in ((-.58, .62), (.6, .6)):
        m.block('White', x, .24, .2, .62, h, .05, .02)
        m.block('Accent', x, .24 + h, .19, .7, .05, .07, .01)
    m.block('Trim', 0, 2.86, -.06, W, .1, .2, .01)


@module('d8', W, G)
def tech_door(m):
    """Une porte coulissante dans un portique lumineux."""
    m.wall('Main', W, G, [(-1.02, 1.02, .02, 2.72)], reveal='Dark')
    for side in SIDES:
        m.glass(side * .48, .08, .92, 2.3, .11)
        m.block('Steel', side * .96, .06, .1, .05, 2.36, .06)
        m.block('Steel', side * .04, .06, .09, .035, 2.36, .05)
        m.block('Led', side * .13, .85, .06, .025, .75, .03)
        m.block('Accent', side * 1.13, 0, -.16, .22, 2.94, .4, .02)
        m.block('Led', side * 1.005, .1, -.34, .03, 2.66, .03)
    m.block('Dark', 0, 2.4, .1, 1.98, .3, .1, .01)
    m.block('Accent', 0, 2.74, -.16, 2.48, .22, .4, .02)
    m.block('Led', 0, 2.72, -.34, 2.02, .03, .03)
    # Le capteur et son voyant.
    m.block('Rubber', 0, 2.5, .03, .3, .09, .06, .02)
    m.block('LedGreen', .09, 2.53, -.004, .03, .03, .01)
    m.block('Rubber', 0, .02, -.45, 1.8, .025, .8)


@module('l8', W, H)
def tech_side(m):
    m.wall('Main', W, H, [(.5, .95, .5, 2.6)])
    m.pane(.725, .5, .45, 2.1, cols=1, rows=3, frame='Dark', bar=.045, curtain=False)
    joints(m)
    m.block('Accent', .36, .2, -.03, .12, H - .5, .06, .008)
    m.block('Trim', 0, H - .16, -.02, W, .16, .2, .01)


@module('t8', W, H)
def tech_tower(m):
    m.wall('Main', W, H, [(-1.24, 1.24, .8, 2.66)], thick=.14, light=True)
    m.light_pane(0, .8, 2.48, 1.86, cols=4, frame='Dark', bar=.06)
    m.slip('Led', 0, .62, W, .05, -.012)
    m.band('Trim', H - .18, .18, .12)


@module('u8', W, H)
def tech_tower_fin(m):
    m.wall('Main', W, H, [(-1.24, 1.24, .3, 2.72)], thick=.14, light=True)
    m.light_pane(0, .3, 2.48, 2.42, cols=3, frame='Dark', bar=.06)
    m.block('Accent', -W / 2, 0, -.2, .1, H, .42)
    m.block('Led', -W / 2, 0, -.42, .05, H, .03)
    m.band('Trim', H - .18, .18, .12)


plain(8, 'Main', (-1.24, 1.24, .9, 2.5), 'Dark', 3, 'Trim', 'Led')


@module('coin8', .36, H)
def tech_corner(m):
    m.block('Main', 0, 0, .16, .4, H, .4, .05, 2)
    m.block('Dark', 0, 0, -.045, .14, H, .03)
    m.block('Led', 0, .1, -.062, .05, H - .2, .02)
    m.block('Trim', 0, H - .16, .14, .5, .16, .5, .01)


@module('corniche8', W, .8)
def tech_top(m):
    m.block('Main', 0, 0, .1, W, .56, .2)
    strip(m, .3, -.01)
    m.block('Trim', 0, .56, .07, W, .1, .36, .015)
    m.block('Guard', 0, .66, .1, W - .04, .3, .025)
    m.block('Steel', 0, .95, .1, W, .035, .05)


@module('marquise8', SPAN, 3.44, DEEP, ground=True)
def tech_porch(m):
    """Un grand plateau qui flotte sur des poteaux en V."""
    m.block('Trim', 0, 3.14, -DEEP / 2, SPAN, .3, DEEP, .06, 2)
    m.block('Led', 0, 3.26, -DEEP - .005, SPAN - .3, .05, .02)
    for side in SIDES:
        m.block('Led', side * (SPAN / 2 + .002), 3.26, -DEEP / 2, .02, .05, DEEP - .2)
        for way in SIDES:
            m.beam('Steel', (side * 3.2, .1, -DEEP + .35), (side * 3.2 + way * .5, 3.16, -DEEP + .35), .09, .09, .01)
        m.block('StoneDeep', side * 3.2, 0, -DEEP + .35, .5, .14, .5, .03)
    for i in range(6):
        m.block('Bulb', -2.5 + i, 3.125, -DEEP / 2, .5, .02, .08)


@module('etal8', 4.4, 3.5, 3.6, ground=True)
def stall_tech(m):
    """Une capsule : sa coque claire, ses écrans au fond et son comptoir éclairé."""
    base(m, 'StoneDeep')
    def post(x, z):
        m.block('Dark', x, .1, z, .14, 2.45, .14, .03)
        m.block('Led', x, .3, z + (-.08 if z < 0 else .08), .03, 2., .02)
    posts(m, post)
    m.block('Main', 0, .1, 1.5, 3.9, 2.4, .12, .02)
    for side in SIDES:
        m.block('Main', side * 1.95, .1, .35, .1, 1.3, 2.2, .03)
        m.block('Guard', side * 1.95, 1.4, .35, .03, 1.1, 2.1)
    m.block('Trim', 0, 2.5, 0, 4.36, .22, 3.5, .08, 2)
    m.block('Led', 0, 2.58, -1.755, 4., .05, .02)
    for side in SIDES:
        m.block('Led', side * 2.185, 2.58, 0, .02, .05, 3.2)
        m.block('Bulb', side * .9, 2.48, -.3, 1.2, .02, .1)
    for i in range(3):
        code(m, -1.2 + i * 1.2, 1.45, 1.4, 1.1, .8, 8)
    counter(m, 'Main', 'White', fruits=False)
    m.block('Led', 0, .9, -1.13, 3.2, .035, .02)
    code(m, -.25, 1.02, -.75, .62, .42, 6)
    m.block('Dark', -.25, 1.0, -.7, .3, .03, .2)
    board(m, -1.95)


# ---------------------------------------------------------------- Ce qui dit le métier

def monitor(m, x, y, z, w=.56, h=.36, yaw=0., rows=6):
    with m.at(x, y, z, yaw):
        m.block('Dark', 0, 0, .02, .24, .02, .16, .005)
        m.block('Dark', 0, .02, .04, .05, .14, .03)
        code(m, 0, .12, 0, w, h, rows)


def gaming_chair(m, x, z, yaw, paint='Accent'):
    with m.at(x, 0, z, yaw):
        for i in range(5):
            a = 2 * math.pi * i / 5
            m.beam('Dark', (0, .06, 0), (math.cos(a) * .24, .04, math.sin(a) * .24), .04, .03)
        m.lathe('Steel', (0, .06, 0), [(.03, 0), (.03, .34)], 8)
        m.block('Rubber', 0, .4, 0, .44, .09, .44, .03)
        m.box('Rubber', (0, .78, .22), (.42, .66, .08), .03, turn=(0, -8, 0))
        for side in SIDES:
            m.box(paint, (side * .17, .78, .185), (.07, .62, .08), .02, turn=(0, -8, 0))


@module('poste', 1.9, 1.3, ground=True)
def desk(m):
    """Le cyber : deux ordinateurs allumés sur une table, et leurs fauteuils."""
    m.block('White', 0, .68, .1, 1.8, .05, .62, .012)
    for side in SIDES:
        m.block('Dark', side * .84, 0, .1, .05, .68, .56, .01)
    m.block('Led', 0, .7, -.215, 1.7, .018, .01)
    for side in SIDES:
        x = side * .44
        monitor(m, x, .73, .2, .6, .38)
        m.block('Rubber', x, .73, -.08, .4, .02, .14, .006)
        m.block('Dark', x + .27, .73, -.08, .06, .025, .1, .01)
        m.block('Dark', x + side * .2, .06, .2, .18, .42, .4, .015)
        m.block('Led' if side < 0 else 'LedPink', x + side * .2, .3, -.004, .1, .02, .01)
        gaming_chair(m, x, -.42, 180, 'Accent' if side < 0 else 'LedPink')


@module('totem_ecran', .9, 2.3, ground=True)
def screen_totem(m):
    """Une borne publicitaire, avec un écran de chaque côté."""
    m.block('Dark', 0, 0, 0, .86, .12, .46, .03)
    m.block('Dark', 0, .1, 0, .8, 2.1, .16, .04, 2)
    code(m, 0, .5, -.07, .7, 1.55, 15)
    with m.at(0, 0, 0, 180):
        code(m, 0, .5, -.07, .7, 1.55, 15)
    for side in SIDES:
        m.block('Led', side * .405, .2, 0, .015, 1.9, .05)
    m.block('Accent', 0, .2, -.085, .5, .16, .02, .008)


@module('etabli', 1.7, 1.5, ground=True)
def bench(m):
    """La réparation : un établi, une lampe loupe, un téléphone ouvert et un ordinateur démonté."""
    m.block('LightWood', 0, .76, .05, 1.6, .06, .66, .01)
    for sx in SIDES:
        for sz in SIDES:
            m.block('Dark', sx * .72, 0, .05 + sz * .27, .06, .76, .06)
    m.block('Teal', 0, .825, 0, .95, .012, .46)
    m.block('Steel', 0, .2, .05, 1.4, .03, .55)
    for i, paint in enumerate(('Red', 'Blue', 'Yellow')):
        m.block(paint, -.48 + i * .48, .23, .05, .38, .22, .4, .02)
    # Le téléphone ouvert : coque, batterie, carte.
    m.block('Rubber', -.22, .838, -.06, .17, .016, .32, .006)
    m.block('Dark', -.22, .852, .02, .1, .012, .15)
    m.block('LedGreen', -.22, .852, -.15, .12, .01, .08)
    m.block('Screen', .03, .838, -.06, .17, .012, .32, .006)
    # Le portable, le clavier soulevé.
    m.block('Steel', .46, .83, .0, .46, .025, .32, .008)
    m.box('Dark', (.46, 1.0, .17), (.46, .32, .02), turn=(0, -16, 0))
    for i in range(3):
        for j in range(2):
            m.block(('Green', 'Gold')[(i + j) % 2], .34 + i * .12, .856, -.06 + j * .12, .08, .012, .07)
    for i in range(4):
        m.beam(('Red', 'Yellow', 'Blue', 'Orange')[i], (-.62 + i * .05, .84, -.2), (-.6 + i * .05, .84, .04), .022, .022)
    m.lathe('Steel', (-.66, .82, .26), [(.07, 0), (.07, .03), (.015, .04)], 10)
    m.beam('Steel', (-.66, .84, .26), (-.6, 1.3, .2), .025, .025)
    m.beam('Steel', (-.6, 1.3, .2), (-.22, 1.38, -.04), .025, .025)
    with m.at(-.18, 1.3, -.06):
        m.lathe('White', (0, 0, 0), [(.15, 0), (.17, .03), (.14, .07)], 16)
        m.lathe('Bulb', (0, -.008, 0), [(.12, 0), (.12, .01)], 14)


@module('presentoir', 1.7, 1.5, ground=True)
def display(m):
    """La boutique : ordinateurs, casques et manettes sur des gradins éclairés."""
    for i in range(3):
        m.block('White', 0, 0, -.18 + i * .24, 1.6, .5 + i * .28, .26, .012)
        m.block('Led', 0, .47 + i * .28, -.315 + i * .24, 1.5, .018, .01)
    for i in range(3):
        x = -.52 + i * .52
        m.block('Steel', x, .78, .06, .36, .016, .2, .005)
        m.box('Dark', (x, .9, .14), (.36, .24, .016), turn=(0, -14, 0))
        m.box('Screen', (x, .9, .128), (.32, .2, .006), turn=(0, -14, 0))
        m.box(('Led', 'LedPink', 'LedGreen')[i], (x, .9, .122), (.16, .03, .004), turn=(0, -14, 0))
    for i in range(4):
        x = -.6 + i * .4
        m.block('Rubber', x, .5, -.18, .1, .012, .17, .005)
        m.block(('Accent', 'Mint', 'LedPink', 'Yellow')[i], x, .513, -.18, .085, .004, .15)
    for i in range(3):
        x = -.5 + i * .5
        m.lathe('Dark', (x, 1.06, .3), [(.06, 0), (.02, .02), (.015, .2)], 8)
        m.arc(('Accent', 'White', 'Berry')[i], x, 1.24, .1, .12, .025, .28, .32, 8)
        for side in SIDES:
            m.lathe('Rubber', (x + side * .12, 1.22, .28), [(.05, 0), (.055, .02), (.05, .05)], 10, 'z')


@module('balise', 1.6, 2., ground=True)
def code_sign(m):
    """L'agence web : deux chevrons et une barre, grands comme une personne, sur un socle."""
    m.block('Dark', 0, 0, 0, 1.6, .3, .6, .04)
    m.block('Led', 0, .14, -.305, 1.4, .04, .01)
    for side in SIDES:
        for way in SIDES:
            m.beam('Accent', (side * .66, 1.05, 0), (side * .34, 1.05 + way * .52, 0), .17, .24, .03)
            m.beam('Led', (side * .66, 1.05, -.13), (side * .34, 1.05 + way * .5, -.13), .05, .02)
    m.beam('White', (-.13, .46, 0), (.15, 1.66, 0), .15, .24, .03)
    m.beam('LedPink', (-.11, .52, -.13), (.13, 1.6, -.13), .045, .02)


@module('arcade', .9, 1.9, ground=True)
def arcade(m):
    """Le studio de jeux : une borne, avec sa manette et ses boutons."""
    side_view = [(-.38, 0), (.38, 0), (.38, 1.8), (-.2, 1.8), (-.3, 1.55), (-.02, 1.4), (.02, .98), (-.38, .82)]
    for side in SIDES:
        m.prism('Accent', side_view, side * .36 - .03, side * .36 + .03, .01)
        m.block('Led', side * .395, .1, -.1, .012, .65, .05)
    m.block('Dark', 0, 0, .05, .68, .84, .6, .01)
    m.block('Rubber', 0, .8, .22, .68, .98, .28)
    m.box('Screen', (0, 1.17, .04), (.62, .46, .02), turn=(0, -6, 0))
    for i, (x, y, paint) in enumerate(((-.16, 1.05, 'LedGreen'), (.1, 1.12, 'LedPink'), (.18, 1.28, 'Led'), (-.08, 1.25, 'Yellow'))):
        m.box(paint, (x, y, .022), (.08, .08, .01), turn=(0, -6, 0))
    for i in range(5):
        m.box('White', (-.24 + i * .12, .99, .022), (.07, .02, .01))
    m.box('Dark', (0, .9, -.18), (.68, .05, .4), turn=(0, 14, 0))
    m.lathe('Steel', (-.18, .91, -.2), [(.012, 0), (.012, .1)], 6)
    m.lathe('Red', (-.18, 1., -.2), [(.01, 0), (.04, .03), (.01, .07)], 10)
    for i in range(6):
        m.lathe(('Yellow', 'LedGreen', 'LedPink')[i % 3], (.04 + i % 3 * .09, .92 - .012 * (i // 3) * 2, -.14 - i // 3 * .1), [(.03, 0), (.028, .02), (.001, .022)], 9)
    m.block('Bulb', 0, 1.58, -.2, .66, .2, .05, .01)
    m.block('Berry', 0, 1.62, -.23, .5, .12, .01)
    m.block('Steel', 0, .3, -.255, .2, .26, .01)
    for side in SIDES:
        m.block('Rubber', side * .045, .44, -.262, .015, .07, .01)


@module('baie', 1.5, 2.2, ground=True)
def rack(m):
    """Le centre de données : deux armoires de serveurs et leurs voyants."""
    for side in SIDES:
        x = side * .36
        m.block('Dark', x, 0, 0, .68, 2.1, .7, .015)
        m.block('Rubber', x, .08, -.345, .6, 1.94, .02)
        for i in range(15):
            y = .12 + i * .125
            m.block('Steel' if i % 5 != 4 else 'StoneDeep', x, y, -.36, .56, .1, .02, .004)
            for k in range(5):
                if m.dice.random() < .75:
                    m.slip(('LedGreen', 'Led', 'LedGreen', 'Yellow', 'Led')[(i + k) % 5], x - .22 + k * .05, y + .06, .024, .016, -.374)
            m.slip('Rubber', x + .12, y + .03, .26, .04, -.3735)
        m.block('Led', x, 2.1, -.1, .5, .02, .3)
    for i in range(6):
        m.beam(('Blue', 'Yellow', 'Red')[i % 3], (-.3 + i * .12, 2.12, .1), (-.2 + i * .08, 2.2, .3), .03, .03)


@module('groupe', 2.4, 1.5, ground=True)
def generator(m):
    """Le groupe électrogène, pour les jours de délestage."""
    m.block('Dark', 0, 0, 0, 2.3, .2, .95, .02)
    m.block('Yellow', .05, .2, 0, 2.1, .95, .9, .04, 2)
    for i in range(7):
        m.block('Dark', -.72 + i * .11, .36, -.452, .07, .6, .012)
        m.block('Dark', -.72 + i * .11, .36, .452, .07, .6, .012)
    m.block('Rubber', .62, .48, -.455, .55, .42, .02, .01)
    m.slip('Screen', .55, .68, .26, .14, -.468)
    m.slip('LedGreen', .5, .74, .1, .025, -.47)
    for i in range(3):
        m.lathe(('LedGreen', 'Red', 'Yellow')[i], (.75 + i * .05, .74, -.48), [(.016, 0), (.016, .02)], 8, 'z')
    m.lathe('Steel', (-.8, 1.15, .2), [(.08, 0), (.08, .35), (.1, .36), (.1, .42)], 10)
    for side in SIDES:
        m.ring('Steel', side * .7, 1.2, 0, .07, .02, .03, 10)


# ---------------------------------------------------------------- Sur leurs toits

@module('parabole', 2.2, 2.5, ground=True)
def dish(m):
    m.block('StoneDeep', 0, 0, 0, 1.1, .16, 1.1, .03)
    m.lathe('Steel', (0, .16, 0), [(.2, 0), (.12, .1), (.1, .9), (.16, .95)], 12)
    for i in range(3):
        a = 2 * math.pi * i / 3
        m.beam('Steel', (math.cos(a) * .45, .16, math.sin(a) * .45), (math.cos(a) * .08, .8, math.sin(a) * .08), .05, .05)
    bowl = [(.06, .30), (.45, .22), (.75, .08), (.98, -.12), (1.0, -.14), (.98, -.10), (.74, .12), (.44, .27), (.06, .36)]
    rings = [(r, z) for r, z in bowl]
    sides, points, faces = 24, [], []
    tilt = math.radians(38)
    for r, z in rings:
        for i in range(sides):
            a = 2 * math.pi * i / sides
            x, y = math.cos(a) * r, math.sin(a) * r
            points.append((x, 1.45 + y * math.cos(tilt) - z * math.sin(tilt), y * math.sin(tilt) + z * math.cos(tilt)))
    for k in range(len(rings) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            faces.append((k * sides + i, k * sides + j, (k + 1) * sides + j, (k + 1) * sides + i))
    m.mesh('White', points, faces)
    tip = (0, 1.45 + .75 * math.sin(tilt), -.75 * math.cos(tilt))
    for i in range(3):
        a = 2 * math.pi * i / 3 + .5
        x, y = math.cos(a) * .8, math.sin(a) * .8
        m.beam('Steel', (x, 1.45 + y * math.cos(tilt), y * math.sin(tilt)), tip, .03, .03)
    m.box('Dark', tip, (.16, .16, .2), .03, turn=(0, 38, 0))
    m.box('Red', (0, tip[1] + .12, tip[2]), (.06, .06, .06))


@module('pylone', 1.2, 5.2, ground=True)
def mast(m):
    """Un petit pylône de réseau : treillis, panneaux d'antenne et feu rouge."""
    high, low, top = 4.6, .5, .14
    def leg(i, t):
        a = 2 * math.pi * i / 3 + math.pi / 2
        r = low + (top - low) * t
        return math.cos(a) * r, high * t, math.sin(a) * r
    for i in range(3):
        m.beam('Steel', leg(i, 0), leg(i, 1), .05, .05)
        for k in range(7):
            m.beam('Steel' if k % 2 else 'Red', leg(i, k / 7), leg((i + 1) % 3, (k + 1) / 7), .028, .028)
            m.beam('Steel', leg(i, (k + 1) / 7), leg((i + 1) % 3, (k + 1) / 7), .025, .025)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .4
        with m.at(math.cos(a) * .32, 3.5, math.sin(a) * .32, -math.degrees(a) - 90):
            m.block('White', 0, 0, 0, .16, .85, .09, .02)
    m.lathe('Steel', (0, high, 0), [(.03, 0), (.02, .45)], 6)
    m.lathe('LedRed', (0, high + .44, 0), [(.02, 0), (.06, .04), (.05, .12), (.01, .15)], 10)


@module('froid', 3.4, 1.5, 1.6, ground=True)
def chillers(m):
    """La climatisation d'une salle de serveurs : un grand bloc et ses ventilateurs sur le dessus."""
    for sx in SIDES:
        for sz in SIDES:
            m.block('Dark', sx * 1.5, 0, sz * .6, .16, .2, .16)
    m.block('White', 0, .2, 0, 3.3, 1., 1.45, .03)
    for z in SIDES:
        for i in range(14):
            m.block('Steel', -1.45 + i * .223, .3, z * .73, .16, .78, .02)
    for i in range(3):
        x = -1.08 + i * 1.08
        m.lathe('Dark', (x, 1.2, 0), [(.48, 0), (.48, .16), (.42, .16), (.42, .04), (.02, .04)], 20)
        for k in range(5):
            m.box('Steel', (x, 1.27, 0), (.8, .015, .11), turn=(k * 36, 0, 0))
    m.lathe('Steel', (-1.9, .35, .3), [(.06, 0), (.06, .4)], 8, 'x')
    m.block('Led', 1.2, .55, -.745, .3, .04, .01)
