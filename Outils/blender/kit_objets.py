"""Plantes, terrasses, objets de chaque métier, et l'étal du premier niveau dans les huit architectures."""
import math

from kit import module
from kit_facades import SIDES, boards, lattice, toron
from kit_toits import cloth, scallops


# ---------------------------------------------------------------- Plantes, pour une taille de 1

@module('plante0', 1., 2., ground=True)
def cypress(m):
    m.block('Stone', 0, 0, 0, .66, .5, .66, .04)
    m.block('StoneDeep', 0, .5, 0, .74, .08, .74, .02)
    m.lathe('Leaf', (0, .58, 0), [(.3, 0), (.4, .2), (.36, .6), (.24, 1.), (.1, 1.35), (.02, 1.5)], 10)
    for i in range(12):
        a = i * 2.4
        m.bush(math.cos(a) * .28 * (1 - i / 16), .75 + i * .09, math.sin(a) * .28 * (1 - i / 16), .17, 'LeafDeep' if i % 2 else 'LeafLight')


@module('plante1', 1., 1.6, ground=True)
def round_bush(m):
    m.lathe('Clay', (0, 0, 0), [(.24, 0), (.34, .42), (.38, .5), (.38, .6), (.3, .6)], 14)
    for i, (x, y, z, r) in enumerate(((0, 1., 0, .46), (.28, .84, -.16, .28), (-.3, .86, .1, .28), (.05, 1.3, .02, .26), (-.12, .84, -.3, .24))):
        m.bush(x, y, z, r, ('Leaf', 'LeafLight', 'LeafDeep')[i % 3], 2 if i == 0 else 1)
    for i in range(9):
        a = i * 2.4
        m.box('Flower', (math.cos(a) * .42, .9 + (i % 4) * .12, math.sin(a) * .42), (.09, .09, .09), turn=(45, 35, i * 30))


@module('plante2', 1.8, 2.4, ground=True)
def palm(m):
    m.block('Dark', 0, 0, 0, .68, .5, .68, .04)
    m.block('Soil', 0, .48, 0, .6, .04, .6)
    m.lathe('Wood', (0, .5, 0), [(.1, 0), (.08, .2), (.1, .22), (.075, .5), (.09, .52), (.07, .85), (.08, .87), (.06, 1.15)], 8)
    m.leaves(0, 1.6, 0, 9, .95, .5, 'Leaf', .11, .55, segments=4)
    m.leaves(0, 1.66, 0, 6, .7, .25, 'LeafLight', .09, .85, .4)


@module('plante3', 1.5, 1.1, ground=True)
def flower_box(m):
    m.planter(0, 0, 0, 1.45, 'Accent', .45, .46)
    for i in range(6):
        m.box(('Flower', 'FlowerSun', 'White')[i % 3], (-.6 + i * .24, .84, -.08 + .12 * (i % 2)), (.1, .1, .1), turn=(45, 35, i * 40))


# ---------------------------------------------------------------- Terrasses

def stool(m, x, z, yaw, seat, back=True):
    with m.at(x, 0, z, yaw):
        m.block(seat, 0, .42, 0, .4, .05, .4, .02)
        for sx in SIDES:
            for sz in SIDES:
                m.beam(seat, (sx * .19, 0, sz * .19), (sx * .16, .44, sz * .16), .04, .04)
        if back:
            for sx in SIDES:
                m.beam(seat, (sx * .17, .44, .18), (sx * .17, .88, .24), .04, .04)
            for y in (.58, .7, .82):
                m.block(seat, 0, y, .2 + (y - .44) * .13, .34, .07, .025)


@module('table0', 2., .9, ground=True)
def round_table(m):
    m.lathe('Dark', (0, 0, 0), [(.26, 0), (.24, .04), (.05, .08), (.04, .7)], 12)
    m.lathe('LightWood', (0, .7, 0), [(.4, 0), (.43, .02), (.43, .05), (.4, .06)], 18)
    for a, r in ((.4, .2), (2.6, .22)):
        m.lathe('White', (math.cos(a) * r, .76, math.sin(a) * r), [(.05, 0), (.1, .02), (.1, .03)], 10)
        m.lathe('Accent', (math.cos(a + .9) * r, .76, math.sin(a + .9) * r), [(.03, 0), (.035, .1), (.0301, .1)], 8)
    stool(m, .68, 0, 90, 'Main')
    stool(m, -.68, 0, -90, 'Main')


@module('table1', 2., .9, ground=True)
def square_table(m):
    for sx in SIDES:
        for sz in SIDES:
            m.beam('Wood', (sx * .33, 0, sz * .26), (sx * .31, .7, sz * .24), .055, .055)
    m.block('AccentPale', 0, .7, 0, .84, .04, .68, .01)
    m.block('Accent', 0, .705, 0, .3, .04, .69)
    m.lathe('Clay', (0, .74, 0), [(.05, 0), (.07, .1), (.05, .1)], 10)
    m.leaves(0, .82, 0, 7, .15, .3, 'Leaf', .03, 1.)
    m.lathe('Green', (.24, .74, .1), [(.035, 0), (.035, .17), (.014, .22), (.014, .28)], 8)
    stool(m, .7, 0, 90, 'Main', False)
    stool(m, -.7, 0, -90, 'Main', False)


@module('parasol', 1.9, 2.6, ground=True)
def umbrella(m):
    m.lathe('StoneDeep', (0, 0, 0), [(.22, 0), (.2, .08), (.04, .1), (.03, 2.45)], 10)
    for i in range(8):
        a, b = 2 * math.pi * i / 8, 2 * math.pi * (i + 1) / 8
        p, q = [(math.cos(t) * .95, 2.02, math.sin(t) * .95) for t in (a, b)]
        r, s = [(math.cos(t) * .5, 2.28, math.sin(t) * .5) for t in (a, b)]
        paint, out = 'Accent' if i % 2 else 'White', (math.cos((a + b) / 2), 0, math.sin((a + b) / 2))
        for dy, up in ((0, 1), (-.012, -1)):
            m.quad(paint, [(x, y + dy, z) for x, y, z in (p, q, s, r)], (out[0] * .2 * up, up, out[2] * .2 * up))
            m.quad(paint, [(x, y + dy, z) for x, y, z in (r, s, (0, 2.42, 0))], (0, up, 0))
        m.quad(paint, [p, q, (q[0], 1.88, q[2]), (p[0], 1.88, p[2])], out)
        m.beam('Steel', (0, 2.1, 0), (p[0], 2., p[2]), .015, .015)


# ---------------------------------------------------------------- L'objet qui dit le métier

@module('fourneau', .9, 1.1, ground=True)
def stove(m):
    """Le garba : la bassine d'huile et l'attiéké."""
    for a in range(3):
        m.beam('Dark', (math.cos(a * 2.1) * .34, 0, math.sin(a * 2.1) * .34), (math.cos(a * 2.1) * .26, .4, math.sin(a * 2.1) * .26), .05, .05)
    m.lathe('Dark', (0, .28, 0), [(.16, 0), (.24, .05), (.27, .16)], 14)
    m.lathe('Bulb', (0, .38, 0), [(.2, 0), (.2, .02)], 12)
    m.lathe('Steel', (0, .44, 0), [(.16, 0), (.34, .06), (.42, .2), (.44, .2), (.4, .18), (.36, .12)], 18)
    m.lathe('Bread', (0, .55, 0), [(.37, 0), (.37, .02)], 18)
    for i in range(7):
        a = i * 2.4
        m.box('BreadDeep', (math.cos(a) * .2, .6, math.sin(a) * .2), (.2, .05, .11), .015, turn=(i * 50, 0, 8))
    m.beam('Steel', (.2, .6, -.1), (.55, .95, -.2), .02, .02)


@module('cornet', .9, 2., ground=True)
def cone(m):
    m.lathe('StoneDeep', (0, 0, 0), [(.3, 0), (.28, .1), (.06, .14), (.05, .3)], 14)
    m.lathe('Bread', (0, .22, 0), [(.03, 0), (.36, .96), (.39, .97), (.39, 1.06), (.34, 1.06)], 16)
    for k in range(4):
        for i in range(8):
            a = i * math.pi / 4 + k * .39
            r = .1 + k * .085
            m.box('BreadDeep', (math.cos(a) * r, .44 + k * .22, math.sin(a) * r), (.1, .018, .03), turn=(-math.degrees(a) + 90, 0, 45 if k % 2 else -45))
    m.lathe('Main', (0, 1.22, 0), [(.4, 0), (.43, .1), (.38, .3), (.22, .42), (.02, .46)], 16)
    m.lathe('Pink', (.02, 1.54, 0), [(.3, 0), (.34, .1), (.28, .26), (.12, .34), (.01, .36)], 14)
    m.lathe('WoodDeep', (.02, 1.74, 0), [(.26, 0), (.25, .08), (.12, .17), (.01, .19)], 14)
    m.lathe('Red', (.04, 1.92, 0), [(.02, 0), (.08, .07), (.02, .14)], 10)
    m.beam('Bread', (.1, 1.6, .05), (.42, 2.1, .1), .07, .07)


@module('barbier', .5, 1.7, ground=False)
def barber(m):
    """Le poteau rayé du coiffeur, au mur."""
    turns, sides = 10, 12
    for k in range(turns):
        for i in range(sides):
            a, b = 2 * math.pi * i / sides, 2 * math.pi * (i + 1) / sides
            y0, y1 = .25 + k * .1, .35 + k * .1
            paint = ('Red', 'White', 'Blue', 'White')[(i * 4 // sides + k) % 4]
            m.quad(paint, [(math.cos(a) * .12, y0, math.sin(a) * .12 - .24), (math.cos(b) * .12, y0, math.sin(b) * .12 - .24), (math.cos(b) * .12, y1, math.sin(b) * .12 - .24), (math.cos(a) * .12, y1, math.sin(a) * .12 - .24)], (math.cos((a + b) / 2), 0, math.sin((a + b) / 2)))
    m.lathe('Steel', (0, .08, -.24), [(.02, 0), (.1, .06), (.16, .12), (.16, .18)], 14)
    m.lathe('Steel', (0, 1.24, -.24), [(.16, 0), (.16, .06), (.1, .14), (.02, .2)], 14)
    m.lathe('Bulb', (0, 1.42, -.24), [(.04, 0), (.11, .08), (.1, .16), (.02, .22)], 10)
    for y in (.16, 1.26):
        m.block('Steel', 0, y, -.1, .07, .05, .2)


@module('pains', 1., 1.3, ground=True)
def breads(m):
    for i in range(4):
        m.block('LightWood', 0, .08 + i * .11, 0, .86 + i * .02, .08, .5 + i * .015, .01)
    for sx in SIDES:
        m.block('Wood', sx * .42, 0, 0, .05, .5, .46)
    for i in range(9):
        x = -.33 + i * .082
        m.beam('Bread' if i % 2 else 'BreadDeep', (x, .4, .05 - (i % 3) * .1), (x + .05, 1.05 + .05 * (i % 2), .1 - (i % 3) * .05), .07, .06, .018)
    for i in range(3):
        m.bush(-.25 + i * .25, .56, -.16, .11, 'Bread', 1, .65)


@module('portant', 1.4, 1.5, ground=True)
def rail(m):
    for side in SIDES:
        m.beam('Steel', (side * .6, 0, -.25), (side * .6, 1.4, 0), .035, .035)
        m.beam('Steel', (side * .6, 0, .25), (side * .6, 1.4, 0), .035, .035)
    m.lathe('Steel', (-.64, 1.4, 0), [(.022, 0), (.022, 1.28)], 7, 'x')
    for i in range(7):
        x = -.48 + i * .16
        paint = ('Orange', 'Teal', 'Berry', 'Yellow', 'Blue', 'Accent', 'Mint')[i]
        # Une robe ou une chemise, évasée, avec ses manches.
        low = .45 if i % 2 else .62
        m.mesh(paint, [(x - .02, 1.33, -.17), (x + .02, 1.33, -.17), (x + .02, 1.33, .17), (x - .02, 1.33, .17), (x - .05, low, -.26), (x + .05, low, -.26), (x + .05, low, .26), (x - .05, low, .26)], [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], .012)
        for z in SIDES:
            m.beam(paint, (x, 1.28, z * .15), (x, 1.02, z * .3), .05, .1)
        m.ring('Steel', x, 1.4, 0, .035, .01, .01, 7)


@module('cageots', 1.8, 1.1, ground=True)
def crates(m):
    for i in range(3):
        x = (i - 1) * .58
        y = .22 if i != 1 else .34
        m.block('Wood', x, 0, .05, .46, y, .4)
        for side in SIDES:
            for k in range(3):
                m.box('LightWood', (x, y + .05 + k * .09, side * .24), (.52, .07, .02))
                m.box('LightWood', (x + side * .25, y + .05 + k * .09, 0), (.02, .07, .48))
        for k in range(12):
            a, b = k % 4, k // 4
            m.bush(x - .18 + a * .12, y + .27 + .03 * ((a + b) % 2), -.14 + b * .14, .078, ('Orange', 'Green', 'Red')[i], 1, 1.)
    m.leaves(.58, .62, .1, 5, .2, .2, 'LeafLight', .03, .9)
    m.block('White', 0, .78, .2, .4, .22, .02, .005)


@module('velo', 1.7, 1.1, ground=True)
def bicycle(m):
    for x in (-.52, .52):
        m.ring('Rubber', x, .34, 0, .34, .045, .045, 20)
        m.ring('Steel', x, .34, 0, .295, .015, .03, 18)
        for i in range(6):
            a = i * math.pi / 6
            m.beam('Steel', (x - math.cos(a) * .29, .34 - math.sin(a) * .29, 0), (x + math.cos(a) * .29, .34 + math.sin(a) * .29, 0), .008, .008)
        m.lathe('Steel', (x, .34, -.05), [(.03, 0), (.03, .1)], 8, 'z')
    for a, b in (((-.52, .34), (-.12, .78)), ((-.52, .34), (-.05, .32)), ((-.05, .32), (-.14, .86)), ((-.05, .32), (.36, .76)), ((-.13, .76), (.36, .8)), ((.52, .34), (.34, .92))):
        m.beam('Accent', (*a, 0), (*b, 0), .045, .045, .01)
    m.box('Rubber', (-.15, .9, 0), (.26, .05, .13), .02)
    m.beam('Dark', (.33, .94, -.22), (.33, .94, .22), .03, .03)
    m.lathe('Dark', (-.05, .32, -.05), [(.1, 0), (.1, .02)], 12, 'z')
    for side in SIDES:
        m.beam('Steel', (-.05, .32, side * .06), (-.05 + side * .1, .32 - side * .12, side * .08), .025, .025)


@module('chariot', 1.1, 1.8, ground=True)
def trolley(m):
    """Le chariot à bagages des grands hôtels."""
    m.block('Carpet', 0, .18, 0, 1., .05, .56, .01)
    m.block('Gold', 0, .15, 0, 1.06, .04, .62, .01)
    for sx in SIDES:
        for sz in SIDES:
            m.lathe('Rubber', (sx * .42, .08, sz * .22 - .03), [(.08, 0), (.08, .06)], 10, 'z')
            m.beam('Gold', (sx * .48, .2, sz * .26), (sx * .48, 1.3, sz * .26), .04, .04)
            m.beam('Gold', (sx * .48, 1.3, sz * .26), (sx * .2, 1.66, sz * .1), .04, .04)
    m.beam('Gold', (-.22, 1.66, 0), (.22, 1.66, 0), .05, .2)
    m.block('Wood', -.2, .23, 0, .42, .34, .3, .03)
    m.block('Accent', .24, .23, .04, .3, .5, .34, .03)
    m.block('Teal', -.18, .57, 0, .36, .24, .26, .03)
    for x in (-.3, -.1):
        m.block('Gold', x, .23, -.155, .03, .34, .01)


@module('drapeau', 1.2, 4.4, ground=True)
def flag(m):
    m.lathe('Stone', (0, 0, 0), [(.16, 0), (.14, .12)], 10)
    m.lathe('Steel', (0, .1, 0), [(.045, 0), (.028, 4.2)], 8)
    m.lathe('Gold', (0, 4.28, 0), [(.02, 0), (.06, .06), (.02, .12)], 8)
    n = 7
    for i in range(n):
        x0, x1 = .05 + i * 1. / n, .05 + (i + 1) * 1. / n
        z0, z1 = math.sin(i * 1.1) * .07 * i / n, math.sin((i + 1) * 1.1) * .07 * (i + 1) / n
        for paint, y, h in (('Accent', 3.5, .7), ('White', 3.28, .22), ('Accent', 2.9, .38)):
            for way in SIDES:
                m.quad(paint, [(x0, y - .03 * i, z0 + way * .002), (x1, y - .03 * (i + 1), z1 + way * .002), (x1, y + h - .03 * (i + 1), z1 + way * .002), (x0, y + h - .03 * i, z0 + way * .002)], (0, 0, way))


@module('totem', 2.2, 3., ground=True)
def totem(m):
    """Le panneau au nom du patron : ses poteaux et son cadre ; l'enseigne se pose au milieu, de 1,5 à 2,12 m."""
    for side in SIDES:
        m.block('Stone', side * 1., 0, 0, .3, .14, .3, .02)
        m.block('Dark', side * 1., .1, 0, .09, 2.3, .09, .01)
        m.lathe('Gold', (side * 1., 2.4, 0), [(.06, 0), (.08, .06), (.02, .14)], 10)
    for y in (1.38, 2.2):
        m.block('AccentDeep', 0, y, .02, 2.2, .08, .16, .015)
    m.block('AccentDeep', 0, 1.44, .05, 1.96, .78, .05)
    m.front('Accent', [(-.8, 2.28)] + [(.8 * -math.cos(math.pi * k / 8), 2.28 + .34 * math.sin(math.pi * k / 8)) for k in range(1, 8)] + [(.8, 2.28)], -.03, .05)
    for side in SIDES:
        m.beam('Dark', (side * .6, 2.3, -.02), (side * .6, 2.42, -.34), .025, .025)
        m.lathe('Bulb', (side * .6, 2.34, -.36), [(.05, 0), (.07, .06), (.03, .1)], 8)


@module('bordure0', .95, .6, ground=True)
def edge_blocks(m):
    for i in range(3):
        m.block('Accent' if i % 2 == 0 else 'White', -.3 + i * .3, 0, 0, .28, .42, .24, .03)


@module('bordure1', .95, .7, ground=True)
def edge_wall(m):
    m.block('Main', 0, 0, 0, .95, .5, .2, .015)
    for i in range(3):
        m.ring('White', -.3 + i * .3, .27, -.1, .11, .03, .03, 12)
    m.block('Accent', 0, .5, 0, .99, .08, .28, .02)


@module('bordure2', .95, .8, ground=True)
def edge_planter(m):
    m.planter(0, 0, 0, .9, 'Wood', .34, .38)


@module('bordure3', .95, .9, ground=True)
def edge_rail(m):
    for side in SIDES:
        m.lathe('White', (side * .42, 0, 0), [(.05, 0), (.04, .74), (.07, .78), (.02, .88)], 8)
    for y in (.3, .66):
        m.beam('Accent', (-.44, y, 0), (.44, y, 0), .05, .05)
    for way in SIDES:
        m.beam('Accent', (-.42, .32 if way > 0 else .66, 0), (.42, .66 if way > 0 else .32, 0), .035, .035)


# ---------------------------------------------------------------- L'étal du premier niveau : 4,4 x 3,6 m, l'enseigne à 2,62 m

GOODS = ('Orange', 'Teal', 'Yellow', 'Berry', 'Green', 'Mint', 'Red')


def shelf(m, z=1.28, w=3.2):
    for y in (1.02, 1.5, 1.98):
        m.block('LightWood', 0, y, z, w, .05, .32, .008)
        for i in range(9):
            x = -w / 2 + .2 + i * (w - .4) / 8
            k = m.dice.randrange(3)
            paint = GOODS[m.dice.randrange(7)]
            if k == 0:
                m.lathe(paint, (x, y + .05, z), [(.07, 0), (.08, .05), (.08, .2), (.035, .25), (.035, .3)], 8)
            elif k == 1:
                m.block(paint, x, y + .05, z, .17, .2 + .08 * m.dice.random(), .17, .01)
            else:
                for j in range(2):
                    m.block(GOODS[(i + j) % 7], x, y + .05 + j * .13, z, .22, .12, .2, .01)


def counter(m, paint='Accent', top='LightWood', z=-.85, w=3.3, fruits=True):
    m.block(paint, 0, .1, z, w, .84, .5, .015)
    for i in range(6):
        m.block('Trim', -w / 2 + w * (i + .5) / 6, .2, z - .25, w / 6 - .1, .62, .025, .01)
    m.block(top, 0, .94, z - .02, w + .16, .07, .68, .015)
    # La balance, la caisse et un bocal.
    m.block('Dark', .95, 1.01, z + .05, .34, .16, .28, .02)
    m.box('Steel', (.95, 1.24, z + .12), (.3, .16, .03), turn=(0, -20, 0))
    m.lathe('Guard', (-1.1, 1.01, z), [(.1, 0), (.11, .05), (.11, .22), (.07, .26)], 10)
    m.lathe('Red', (-1.1, 1.27, z), [(.08, 0), (.08, .04)], 10)
    for i in range(5 if fruits else 0):
        m.bush(-.55 + i * .2, 1.08, z - .05, .085, GOODS[i % 3], 1, 1.)


def bulbs(m, y, z, w=3.6, count=9):
    for i in range(count):
        t = i / (count - 1)
        x, yy = -w / 2 + w * t, y - .22 * 4 * t * (1 - t)
        m.lathe('Bulb', (x, yy - .11, z), [(.02, .1), (.05, .05), (.02, 0)], 7)
        if i < count - 1:
            u = (i + 1) / (count - 1)
            m.beam('Rubber', (x, yy, z), (-w / 2 + w * u, y - .22 * 4 * u * (1 - u), z), .012, .012)


def board(m, z=-1.84):
    """Le fond de l'enseigne."""
    m.block('AccentDeep', 0, 2.56, z + .08, 3.9, .74, .1, .02)


def base(m, paint='Stone'):
    m.block(paint, 0, 0, 0, 4.4, .1, 3.6, .02)


def posts(m, draw, xs=(-1.95, 1.95), zs=(-1.5, 1.5)):
    for x in xs:
        for z in zs:
            draw(x, z)


def front_awning(m, z=-1.45, y=2.5):
    with m.at(0, y, z):
        for side in SIDES:
            with m.at(side * 1.02, 0, 0):
                # Deux travées de toile, ramenées à la largeur de l'étal.
                count, w = 4, 2.04
                for i in range(count):
                    x = -w / 2 + w / count * i
                    paint = 'Accent' if i % 2 == 0 else 'White'
                    for (z0, y0), (z1, y1) in (((-.7, -.34), (-.35, -.15)), ((-.35, -.15), (0, 0))):
                        m.quad(paint, [(x, y0, z0), (x + w / count, y0, z0), (x + w / count, y1, z1), (x, y1, z1)], (0, 1, -1))
                        m.quad(paint, [(x, y0 - .012, z0), (x + w / count, y0 - .012, z0), (x + w / count, y1 - .012, z1), (x, y1 - .012, z1)], (0, -1, 1))
                    m.front(paint, [(x, -.34), (x, -.46), (x + w / count / 2, -.54), (x + w / count, -.46), (x + w / count, -.34)], -.712, -.69)


@module('etal0', 4.4, 3.5, 3.6, ground=True)
def stall_modern(m):
    base(m)
    posts(m, lambda x, z: m.block('Steel', x, .1, z, .1, 2.45, .1, .015))
    m.block('Main', 0, .1, 1.5, 3.9, 2.4, .1, .01)
    for side in SIDES:
        m.block('Main', side * 1.95, .1, .55, .08, 1.1, 1.8, .01)
    m.block('Accent', 0, 2.52, 0, 4.36, .14, 3.5, .03)
    m.block('Trim', 0, 2.46, 0, 4.1, .06, 3.3)
    front_awning(m)
    shelf(m)
    counter(m)
    board(m)
    for side in SIDES:
        m.lathe('Bulb', (side * 1., 2.42, -.4), [(.14, 0), (.14, .04)], 12)


@module('etal1', 4.4, 3.5, 3.6, ground=True)
def stall_colonial(m):
    base(m)
    posts(m, lambda x, z: m.lathe('White', (x, .1, z), [(.16, 0), (.16, .1), (.1, .16), (.085, 2.1), (.14, 2.2), (.14, 2.4)], 12))
    m.block('Main', 0, .1, 1.5, 3.8, 2.4, .1)
    for side in SIDES:
        m.block('White', side * 1.95, .9, 0, .08, .07, 3.)
        for i in range(8):
            m.block('White', side * 1.95, .1, -1.2 + i * .36, .05, .82, .05)
    m.block('White', 0, 2.46, 0, 4.3, .14, 3.5, .02)
    from kit_toits import tiles
    for side in SIDES:
        tiles(m, 'Clay', 'ClayDeep', 4.5, 4.5, side * 1.85, 2.6, 0, 3.35, 4)
        m.quad('Main', [(side * 2.1, 2.6, -1.7), (side * 2.1, 3.3, 0), (side * 2.1, 2.6, 1.7)], (side, 0, 0))
    m.lathe('ClayDeep', (-2.25, 3.4, 0), [(.09, 0), (.09, 4.5)], 8, 'x')
    shelf(m)
    counter(m, 'LightWood', 'White')
    board(m, -1.95)


@module('etal2', 4.4, 3.5, 3.6, ground=True)
def stall_sahel(m):
    base(m, 'Main')
    posts(m, lambda x, z: m.lathe('Main', (x, .1, z), [(.3, 0), (.25, 1.4), (.22, 2.5), (.2, 2.9), (.1, 3.2), (.02, 3.35)], 12))
    m.block('Main', 0, .1, 1.5, 3.8, 2.4, .2, .03)
    for side in SIDES:
        m.block('Main', side * 1.95, .1, .4, .18, 1., 2.1, .05, 2)
    m.block('Main', 0, 2.44, 0, 4.1, .34, 3.3, .06, 2)
    for i in range(7):
        with m.at(0, 0, -1.6):
            toron(m, -1.65 + i * .55, 2.5, .3)
    for i in range(6):
        m.front('Pale', [(-1.7 + i * .58, 2.5), (-1.45 + i * .58, 2.72), (-1.2 + i * .58, 2.5)], -1.7, -1.6) if i % 2 else None
    shelf(m, 1.22)
    counter(m, 'Main', 'Wood')
    board(m, -2.02)


@module('etal3', 4.4, 3.5, 3.6, ground=True)
def stall_glass(m):
    base(m, 'StoneDeep')
    posts(m, lambda x, z: m.block('Steel', x, .1, z, .09, 2.45, .09, .01))
    m.glass(0, .1, 3.9, 2.4, 1.5)
    m.block('Steel', 0, 1.25, 1.46, 3.9, .05, .06)
    for side in SIDES:
        m.block('Guard', side * 1.95, .2, .2, .03, 1.5, 2.4)
        m.block('Steel', side * 1.95, 1.7, .2, .06, .05, 2.5)
    for i in range(5):
        m.box('Guard', (-1.76 + i * .88, 2.68, -.1), (.84, .03, 3.7), turn=(0, -4, 0))
    for i in range(6):
        m.beam('Steel', (-2.2 + i * .88, 2.52, 1.7), (-2.2 + i * .88, 2.76, -1.95), .05, .1)
    m.block('Accent', 0, 2.48, -1.6, 4.3, .1, .1, .01)
    shelf(m)
    counter(m, 'Accent', 'White')
    board(m, -1.95)


@module('etal4', 4.4, 3.5, 3.6, ground=True)
def stall_box(m):
    """Un conteneur dont la paroi s'ouvre en comptoir et en auvent."""
    base(m)
    for z, yaw, w in ((1.55, 180, 4.2), (.2, 90, 2.7), (.2, -90, 2.7)):
        with m.at(0 if yaw == 180 else (1 if yaw < 0 else -1) * 2.08, .1, z if yaw == 180 else .2, yaw):
            m.corrugated('Main', -w / 2, w / 2, 0, 2.5, .3)
    m.block('Deep', 0, .1, 1.5, 4., 2.5, .05)
    m.block('Main', 0, 2.55, .2, 4.24, .12, 2.9, .01)
    for x in (-2.04, 2.04):
        for z in (-1.15, 1.55):
            m.block('Dark', x, .1, z, .16, 2.55, .16, .01)
    m.box('Accent', (0, 2.68, -1.62), (4., .06, 1.15), .01, turn=(0, 6, 0))
    for side in SIDES:
        m.beam('Steel', (side * 1.9, 1.7, -1.2), (side * 1.9, 2.62, -2.05), .04, .04)
    shelf(m)
    counter(m, 'Accent')
    bulbs(m, 2.5, -1.3)
    with m.at(0, .16, 0):
        board(m, -2.1)


@module('etal5', 4.4, 3.5, 3.6, ground=True)
def stall_thatch(m):
    base(m, 'LightWood')
    posts(m, lambda x, z: m.lathe('Wood', (x, .1, z), [(.1, 0), (.08, 1.2), (.09, 2.5)], 8))
    for i in range(22):
        m.lathe('Thatch' if i % 4 else 'ThatchDeep', (-1.85 + i * .176, .1, 1.5), [(.085, 0), (.085, 2.2)], 7)
    for side in SIDES:
        for i in range(10):
            m.lathe('Thatch' if i % 3 else 'ThatchDeep', (side * 1.95, .1, -.4 + i * .18), [(.085, 0), (.085, .9)], 7)
    for k in range(4):
        a, b = k / 4, (k + 1.3) / 4
        for half, deep, yaws in ((2.4, 2., (0, 180)), (2., 2.4, (90, -90))):
            for yaw in yaws:
                with m.at(0, 2.42, 0, yaw):
                    near, far, wide, top = deep * (1 - a * .9), deep * (1 - min(1, b) * .9), half * (1 - a * .9), half * (1 - min(1, b) * .9)
                    count = max(3, round(wide * 2 / .5))
                    for i in range(count):
                        s, t, dip = i / count, (i + 1) / count, m.dice.uniform(-.08, .02)
                        y0, y1 = 1.15 * a + dip, 1.15 * min(1, b)
                        m.mesh('Thatch' if (i * 3 + k) % 4 else 'ThatchDeep', [(-wide + 2 * wide * s, y0, -near), (-wide + 2 * wide * t, y0, -near), (-wide + 2 * wide * t, y0 + .13, -near), (-wide + 2 * wide * s, y0 + .13, -near),
                               (-top + 2 * top * s, y1 + .08, -far), (-top + 2 * top * t, y1 + .08, -far)], [(0, 1, 2, 3), (3, 2, 5, 4)], recalc=False)
    from kit_toits import cone
    cone(m, 2.3, 1.95, 1.14, 2.42)
    m.lathe('ThatchDeep', (0, 3.5, 0), [(.3, 0), (.22, .14), (.08, .3), (.02, .4)], 10)
    shelf(m, 1.22)
    counter(m, 'LightWood', 'Wood')
    m.vine(1.9, 2.4, -1.6, 1.)
    m.vine(-1.9, 2.4, -1.6, .7)
    board(m, -2.12)


@module('etal6', 4.4, 3.5, 3.6, ground=True)
def stall_brick(m):
    base(m, 'StoneDeep')
    def pier(x, z):
        m.block('Main', x, .1, z, .36, 2.3, .36, .01)
        for i in range(5):
            m.block('Deep', x, .2 + i * .44, z, .39, .1, .39)
        m.block('Stone', x, 2.38, z, .44, .1, .44, .02)
    posts(m, pier, (-1.9, 1.9), (-1.45, 1.45))
    m.block('Main', 0, .1, 1.5, 3.6, 2.3, .14)
    for i in range(16):
        m.block('Deep', -1.5 + m.dice.randrange(11) * .3, .3 + m.dice.randrange(16) * .12, 1.42, .28, .1, .03)
    m.block('Dark', 0, 2.48, 0, 4.3, .12, 3.5, .01)
    for z in (-1.7, 1.7):
        m.block('Dark', 0, 2.46, z, 4.3, .2, .08, .01)
    for side in SIDES:
        m.block('Main', side * 1.9, .1, .1, .2, .95, 2.6, .01)
        m.block('Stone', side * 1.9, 1.05, .1, .28, .07, 2.6, .01)
    shelf(m, 1.25)
    counter(m, 'Main', 'Stone')
    bulbs(m, 2.44, -1.6)
    front_awning(m, -1.7, 2.48)
    board(m, -1.95)


@module('etal7', 4.4, 3.7, 3.6, ground=True)
def stall_deco(m):
    base(m)
    def post(x, z):
        m.block('Trim', x, .1, z, .26, 2.4, .26, .02)
        m.block('Gold', x, .1, z - .13, .06, 2.4, .03)
        m.block('Accent', x, .1, z, .34, .3, .34, .02)
    posts(m, post)
    m.block('Main', 0, .1, 1.5, 3.8, 2.4, .1)
    for side in SIDES:
        m.block('Main', side * 1.95, .1, .4, .1, .95, 2.)
        m.block('Gold', side * 1.95, 1.05, .4, .14, .05, 2.)
    m.block('Trim', 0, 2.48, 0, 4.3, .14, 3.5, .03)
    for k in range(3):
        m.block(('Accent', 'Trim', 'Gold')[k], 0, 2.62 + k * .0, .3 + k * .25, 3.6 - k * .9, .34 + k * .26, 1.6 - k * .4, .02)
    shelf(m)
    counter(m, 'Accent', 'Trim')
    for i in range(5):
        a = math.pi * (i + .5) / 5
        m.front('Gold', [(math.cos(a) * .1, .22 + math.sin(a) * .1), (math.cos(a - .18) * .55, .22 + math.sin(a - .18) * .55), (math.cos(a + .18) * .55, .22 + math.sin(a + .18) * .55)], -1.15, -1.1)
    bulbs(m, 2.46, -1.66)
    board(m, -1.95)
