"""Le repas à la maison : l'assiette, les six plats, ce qu'il en reste, la bassine et l'éponge.

Usage : python Outils/blender/repas.py [nom ...]    (tout, sans nom)
Mêmes outils que meubles.py. Un plat est posé à part de son assiette : il diminue pendant que l'on mange (voir PlateView.cs).
"""
import math
import random
import sys

import numpy as np

import meubles
from meubles import smooth, turn
from meubles_luxe import COLORS

COLORS.update(aubergine=(.11, .02, .13), faience=(.88, .87, .82), filet=(.05, .22, .42), oeuf=(.93, .66, .12), dore=(.72, .33, .05), mie=(.90, .74, .48), croute=(.50, .22, .06), semoule=(.90, .80, .50),
              rizblanc=(.90, .87, .76), arachide=(.44, .19, .05), graine=(.62, .12, .02), tomatec=(.72, .08, .04), oignon=(.86, .80, .74), persil=(.10, .34, .05), braise=(.20, .11, .06),
              viande=(.27, .10, .05), foutou=(.88, .70, .28), poivron=(.10, .38, .07), bassinebleue=(.06, .30, .66), mousseblanche=(.90, .95, .98), eauclaire=(.30, .60, .74), epongejaune=(.93, .72, .10),
              epongeverte=(.07, .36, .13))
TOP = .014
ALL = {}


def item(function):
    ALL[function.__name__] = function
    return function


def lump(m, color, x, z, r, tall, seed, y=TOP, n=26, rough=.09):
    """Un petit tas bosselé, plus haut au milieu."""
    dice = random.Random(seed)
    waves = [(dice.randint(2, 7), dice.uniform(0, 6.3), dice.uniform(.3, 1)) for _ in range(4)]

    def shape(p):
        a = math.atan2(p[2], p[0])
        k = 1 + rough * sum(w * math.sin(f * a + s) for f, s, w in waves) / 2
        bump = 1 + rough * .8 * math.sin(p[0] * 190 + seed) * math.sin(p[2] * 170 + seed)
        return p[0] * k, p[1] * bump, p[2] * k

    m.lathe(color, [(0, 0), (r, 0), (r * 1.02, tall * .12), (r * .9, tall * .45), (r * .62, tall * .8), (r * .3, tall * .97), (0, tall)], x, y, z, None, n, angle=75, form=shape)


def crumbs(m, color, count, seed, low, high, y, size=.006, sy=.6):
    """Des grains ou des feuilles semés en couronne."""
    dice = random.Random(seed)
    for _ in range(count):
        a, r = dice.uniform(0, 2 * math.pi), math.sqrt(dice.uniform(low * low, high * high))
        s = size * dice.uniform(.7, 1.25)
        m.ball(color, r * math.cos(a), y, r * math.sin(a), s, sy, 1, sx=dice.uniform(.8, 1.5), rot=turn(y=math.degrees(a)))


@item
def assiette(m):
    """Une assiette creuse en faïence, un filet bleu au bord."""
    m.lathe('faience', smooth([(0, 0), (.074, 0), (.08, .004), (.128, .021), (.13, .0245), (.126, .0255), (.088, .013), (.08, .0115), (0, .0115)], .004, 2), n=40)
    m.tube('filet', [(.112 * math.cos(t), .0212, .112 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 41)[:-1]], .0016, 5, closed=True)


@item
def repas_omelette(m):
    """Une omelette pliée, deux tranches de pain et du persil."""
    def fold(p):
        return p[0], p[1] * (1 + .16 * math.sin(p[0] * 75) * math.cos(p[2] * 60)), p[2] * (1 + .1 * math.sin(p[0] * 60))

    m.lathe('oeuf', smooth([(0, 0), (.062, 0), (.068, .012), (.05, .028), (0, .032)], .008, 2), -.018, TOP, .012, turn(y=18), 30, sx=1.08, sz=.66, angle=70, form=fold)
    for x, z, s in ((-.05, .005, 1.), (-.012, .024, 1.3), (.022, .0, .9), (-.03, -.012, .8)):
        m.ball('dore', x, TOP + .024, z, .011 * s, .5, 2, sx=1.5)
    for k, (x, z, a) in enumerate(((.056, -.034, 28), (.064, -.008, 44))):
        rot = turn(y=a) @ turn(x=-14)
        m.soft('croute', x, TOP - .002 + k * .012, z, .062, .014, .046, .007, rot, seg=2)
        m.soft('mie', x, TOP + .005 + k * .012, z, .051, .009, .036, .004, rot, seg=1)
    crumbs(m, 'persil', 12, 3, 0, .045, TOP + .031, .0035)
    for x, z in ((-.062, -.045), (-.04, -.06)):
        m.lathe('tomatec', smooth([(0, 0), (.017, 0), (.017, .007), (0, .008)], .002, 1), x, TOP, z, turn(x=6), 18)


@item
def repas_alloco(m):
    """Des bananes plantains bien dorées, un peu d'oignon et de piment."""
    dice = random.Random(8)
    for k in range(26):
        layer = k // 12
        a, r = k * 2.4, (.066 - .022 * layer) * math.sqrt(((k % 12) + .6) / 12)
        rot = turn(y=dice.uniform(0, 360)) @ turn(x=dice.uniform(-24, 24)) @ turn(z=dice.uniform(-16, 16))
        m.soft('dore' if k % 3 else 'oeuf', r * math.cos(a), TOP + .001 + layer * .0115, r * math.sin(a), .041, .0125, .025, .006, rot, seg=2)
    for x, z, a in ((-.02, .02, 0), (.03, -.02, 50), (.012, .035, 110)):
        ring = [(.013 * math.cos(t), 0, .013 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 15)[:-1]]
        rot = turn(y=a) @ turn(x=14)
        m.tube('oignon', [rot @ np.array(p) + (x, TOP + .041, z) for p in ring], .0024, 5, closed=True)
    m.tube('tomatec', [(-.045, TOP + .034, -.022), (-.03, TOP + .038, -.032), (-.01, TOP + .037, -.036)], [.0028, .0044, .0012], 7)


@item
def repas_poisson(m):
    """L'attiéké, le poisson braisé entier, tomate et oignon."""
    lump(m, 'semoule', -.03, .03, .056, .04, 2, rough=.07)
    crumbs(m, 'semoule', 34, 5, .05, .083, TOP + .003, .0036)
    rot = turn(y=-24)

    def fish(p):
        x = p[0] / .088
        return p[0], p[1] * max(.1, 1 - x * x * .9) + .002, p[2] * max(.16, 1 - abs(x) ** 2.2)

    points = lambda *p: rot @ np.array(p) + (.02, TOP + .006, -.034)
    m.lathe('braise', smooth([(0, 0), (.088, 0), (.09, .008), (.06, .023), (0, .027)], .006, 2), .02, TOP + .002, -.034, rot, 30, sz=.36, angle=70, form=fish)
    m.keep('braise', [points(.074, .004, 0), points(.108, .008, .024), points(.1, .01, 0), points(.108, .008, -.024), points(.074, .012, 0)], [(0, 1, 2), (0, 2, 3), (4, 2, 1), (4, 3, 2), (0, 4, 1), (0, 3, 4)], angle=10)
    for k in range(3):
        x = -.03 + k * .026
        m.tube('dore', [points(x - .004, .021, -.016), points(x + .002, .0255, 0), points(x + .008, .021, .015)], .0019, 5)
    m.ball('blanc', *points(-.066, .0155, .006), .0042, .7, 2)
    m.ball('noir', *points(-.067, .0185, .006), .0021, .7, 1)
    for x, z, a in ((.062, .03, 10), (.045, .055, -14), (.076, .008, 8)):
        m.lathe('tomatec', smooth([(0, 0), (.019, 0), (.019, .006), (0, .007)], .002, 1), x, TOP, z, turn(x=a), 18)
    for x, z in ((.05, .032), (.03, .066)):
        m.tube('oignon', [(x + .014 * math.cos(t), TOP + .012, z + .014 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 15)[:-1]], .0024, 5, closed=True)
    crumbs(m, 'poivron', 9, 9, .03, .07, TOP + .01, .004)


def sauce(m, color, x, z, r, seed, y=TOP):
    dice = random.Random(seed)
    waves = [(k, dice.uniform(0, 6.3)) for k in (2, 3, 5)]

    def spill(p):
        a = math.atan2(p[2], p[0])
        k = 1 + .07 * sum(math.sin(f * a + s) for f, s in waves)
        return p[0] * k, p[1], p[2] * k

    m.lathe(color, smooth([(0, 0), (r, 0), (r, .005), (r * .93, .0085), (0, .0095)], .003, 2), x, y, z, None, 32, angle=75, form=spill)


@item
def repas_arachide(m):
    """Du riz blanc en dôme et la sauce arachide avec ses morceaux de viande."""
    sauce(m, 'arachide', .026, -.006, .063, 4)
    lump(m, 'rizblanc', -.038, .012, .05, .043, 6, rough=.06)
    crumbs(m, 'rizblanc', 46, 7, 0, .03, TOP + .04, .0032, 1.)
    dice = random.Random(3)
    for x, z in ((.03, -.03), (.055, .0), (.036, .03), (.01, -.05)):
        m.soft('viande', x, TOP + .004, z, .025, .018, .021, .006, turn(y=dice.uniform(0, 90)) @ turn(x=8), seg=2)
    m.tube('tomatec', [(.062, TOP + .011, -.032), (.071, TOP + .014, -.016), (.072, TOP + .011, .002)], [.003, .0052, .0014], 7)


@item
def repas_kedjenou(m):
    """Poulet à l'étouffée, tomate, aubergine, et sa part d'attiéké."""
    sauce(m, 'tomatec', .02, .0, .068, 11)
    lump(m, 'semoule', -.048, .022, .04, .034, 12, rough=.07)
    for x, z, a, long in ((.018, -.03, 20, .05), (.045, .02, 115, .046), (.0, .043, -35, .04)):
        rot = turn(y=a)
        end = lambda s, h=0.: rot @ np.array((s, h, 0)) + (x, TOP + .017, z)
        m.tube('dore', [end(-long * .5, -.002), end(-long * .32, .001), end(0, .002), end(long * .3, 0), end(long * .46, 0)], [.006, .0155, .0175, .01, .005], 14, angle=70)
        m.tube('faience', [end(long * .44), end(long * .72, .001)], [.0038, .0036], 7)
        m.ball('faience', *end(long * .74, .001), .0056, .9, 1)
    for x, z in ((.066, -.018), (-.008, -.058), (.03, .0)):
        m.soft('poivron', x, TOP + .007, z, .019, .008, .009, .003, turn(y=x * 2000), seg=1)
    for x, z in ((.058, -.046), (.02, .066)):
        m.ball('aubergine', x, TOP + .011, z, .0105, .8, 2)
    crumbs(m, 'persil', 10, 13, 0, .06, TOP + .03, .003)


@item
def repas_graine(m):
    """Deux boules de foutou dans la sauce graine."""
    sauce(m, 'graine', .0, .0, .079, 15)
    for x, z, r in ((-.033, .012, .037), (.03, .026, .03)):
        m.ball('foutou', x, TOP + r * .62, z, r, .8, 3)
    dice = random.Random(6)
    for x, z in ((.02, -.032), (-.014, -.046), (.05, -.014)):
        m.soft('viande', x, TOP + .005, z, .027, .019, .022, .006, turn(y=dice.uniform(0, 90)) @ turn(x=-7), seg=2)
    m.ball('tomatec', -.052, TOP + .012, -.03, .0098, .85, 2)
    crumbs(m, 'graine', 9, 16, .03, .07, TOP + .0095, .0042, .5)


@item
def repas_restes(m):
    """Ce qui reste au fond : des traces de sauce, trois grains et la cuillère."""
    for x, z, r, seed in ((.012, .01, .034, 21), (-.03, -.028, .018, 22), (.045, -.03, .013, 23)):
        dice = random.Random(seed)
        waves = [(k, dice.uniform(0, 6.3)) for k in (2, 3, 4, 7)]
        ring = []
        for t in np.linspace(0, 2 * math.pi, 31)[:-1]:
            k = r * (1 + .17 * sum(math.sin(f * t + s) for f, s in waves))
            ring.append((x + k * math.cos(t), TOP - .0014, z + k * math.sin(t)))
        m.keep('graine' if seed == 21 else 'arachide', ring, [tuple(range(len(ring)))[::-1]], weld=0)
    crumbs(m, 'rizblanc', 11, 24, .01, .07, TOP, .0032, .9)
    rot = turn(y=38)
    at = lambda s, h: rot @ np.array((s, h, 0)) + (0, TOP, -.004)
    m.lathe('inox', smooth([(0, 0), (.011, .0008), (.0165, .0048), (.0158, .0056), (0, .0026)], .001, 1), *at(-.034, .0), rot, 18, sx=1.5)
    m.tube('inox', [at(-.012, .005), at(.03, .009), at(.12, .0185)], [.0026, .0024, .0036], 7)


@item
def bassine_vaisselle(m):
    """La bassine d'eau savonneuse sur son tabouret, et l'égouttoir à côté."""
    for x in (-.17, .17):
        for z in (-.13, .13):
            m.tube('chene', [(x * 1.16, 0, z * 1.16), (x, .55, z)], [.016, .019], 9)
    for z in (-.14, .14):
        m.tube('chene', [(-.18, .2, z * 1.05), (.18, .2, z * 1.05)], .011, 7)
    m.soft('chene', 0, .545, 0, .46, .035, .38, .012, seg=2)
    m.lathe('bassinebleue', smooth([(0, .58), (.15, .58), (.158, .585), (.205, .725), (.222, .73), (.222, .738), (.2, .74), (.152, .6), (0, .598)], .006, 2), n=40, sz=.9)
    m.lathe('eauclaire', [(0, .676), (.183, .676), (.184, .6755)], n=36, sz=.9)
    dice = random.Random(31)
    for _ in range(46):
        a, r = dice.uniform(0, 2 * math.pi), .165 * math.sqrt(dice.uniform(.1, 1))
        s = dice.uniform(.009, .024)
        m.ball('mousseblanche', r * math.cos(a), .677 + s * .25, r * math.sin(a) * .9, s, .72, 2)


@item
def eponge(m):
    """Une éponge, sa face verte vers l'assiette, et un peu de mousse."""
    m.soft('epongejaune', 0, -.002, 0, .085, .024, .056, .008, seg=2)
    m.soft('epongeverte', 0, -.0095, 0, .083, .009, .054, .003, seg=1)
    for x, z, r in ((.036, .02, .011), (-.03, -.024, .013), (.01, .03, .009), (-.042, .014, .008)):
        m.ball('mousseblanche', x, -.004, z, r, .8, 2)


if __name__ == '__main__':
    for name in sys.argv[1:] or ALL:
        workshop = meubles.Workshop()
        ALL[name](workshop)
        workshop.save(name)
