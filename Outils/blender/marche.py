"""Commerces de rue, étals, maquis, bateaux et petit mobilier."""
import math
import random

from atelier import Model
from batiments import CLOTHES, awning, railing, sheets


def bottle(m, x, y, z, paint):
    m.lathe(paint, (x, y, z), [(.036, 0), (.038, .15), (.016, .2), (.015, .27)], 7)


def chair(m, paint, x, z, yaw):
    """Chaise en plastique moulé, dossier ajouré. Dossier vers +z."""
    with m.at(x, 0, z, yaw):
        m.box(paint, (0, .425, 0), (.46, .045, .44), .02, 2)
        for sx in (-1, 1):
            m.beam(paint, (sx * .19, .41, -.18), (sx * .23, 0, -.22), .05, .05)
            m.beam(paint, (sx * .19, .41, .18), (sx * .22, 0, .25), .05, .05)
            m.beam(paint, (sx * .2, .42, .2), (sx * .2, .88, .27), .05, .05)
            m.beam(paint, (sx * .23, .62, -.16), (sx * .22, .64, .22), .06, .035)
            m.beam(paint, (sx * .22, .42, -.17), (sx * .23, .62, -.16), .04, .04)
        for i in range(3):
            m.box(paint, (-.1 + i * .1, .66, .235), (.045, .4, .025))
        m.box(paint, (0, .88, .27), (.45, .09, .04), .02, 2)


def bench(m, x, z, length, paint='Wood', top=.43):
    for dz in (-.13, .13):
        m.block(paint, x, top - .06, z + dz, length, .06, .2, .015)
    for dx in (-1, 1):
        m.block('DarkWood', x + dx * (length / 2 - .25), 0, z, .1, top - .06, .34, .015)


def table(name, paint):
    m = Model(name, 512, 40, .3)
    m.lathe('White', (0, .69, 0), [(.5, 0), (.52, .02), (.52, .045), (.49, .055)], 24)
    m.lathe('White', (0, 0, 0), [(.3, 0), (.28, .04), (.07, .12), (.055, .69)], 14)
    bottle(m, .12, .745, .16, 'DarkGreen')
    bottle(m, -.2, .745, -.05, 'Bronze')
    bottle(m, -.12, .745, .2, 'Bronze')
    m.lathe('White', (.17, .745, -.2), [(.09, 0), (.18, .035), (.17, .035), (.08, .01)], 16)
    m.blob('Attieke', (.15, .775, -.2), .09, .5, .3, 1, 1)
    m.box('Copper', (.24, .785, -.19), (.12, .04, .06), .015, 1, (30, 0, 0))
    m.blob('Red', (.18, .78, -.29), .03, .7, 0, 0, 1)
    for x, z in ((.02, -.32), (-.3, .14)):
        m.lathe('LightGlass', (x, .745, z), [(.03, 0), (.038, .11)], 8)
    for x, z, yaw in ((.85, 0, 90), (-.85, 0, -90), (0, .85, 0)):
        chair(m, paint, x, z, yaw)
    m.save()


def maquis(name, band, second):
    m, r = Model(name, 1024, 35, .9), random.Random(7)
    m.block('Concrete', 0, 0, 0, 9.8, .06, 6.8)
    for x in (-4.6, 0, 4.6):
        for z in (-3.1, 3.1):
            m.lathe('DarkWood', (x, 0, z), [(.12, 0), (.1, 1.5), (.09, 3.05)], 8)
            m.block('Concrete', x, 0, z, .35, .25, .35, .04)
    sheets(m, -5, 5, (3.28, -3.5), (2.84, 3.5), 2)
    for z, y in ((-3.1, 3.06), (0, 2.88), (3.1, 2.72)):
        m.beam('Wood', (-4.9, y, z), (4.9, y, z), .1, .14)
    m.box(band, (0, 3.12, -3.52), (10.1, .5, .1), .02)
    for i in range(20):
        m.box(second if i % 2 else 'White', (-4.75 + i * .5, 2.82, -3.54), (.42, .16, .04), .02)
    # Fond peint : fresque, comptoir, frigo et casiers.
    m.block(band, 0, 0, 3.3, 9.7, 1.1, .16, .02)
    m.block('Cream', 0, 1.1, 3.3, 9.7, 1.15, .13)
    m.block('White', 0, 1.07, 3.24, 9.7, .07, .1)
    for i in range(7):
        x = -4.1 + i * 1.36
        m.lathe((second, 'Yellow', 'Green')[i % 3], (x, 1.68, 3.22), [(.34, 0), (.34, -.03)], 14, 'z')
        bottle(m, x, 1.52, 3.17, 'Bronze')
    m.block('Wood', -2.4, .06, 2.1, 3.2, .95, .6, .03)
    m.block('DarkWood', -2.4, 1.01, 2.05, 3.4, .07, .8, .02)
    for i in range(6):
        m.block(band, -3.75 + i * .54, .2, 1.78, .44, .65, .03, .01)
    for i in range(9):
        bottle(m, -3.8 + i * .3, 1.08, 2.1, ('Bronze', 'DarkGreen')[i % 2])
    m.block('Red', 1.2, .06, 2.7, .95, 1.8, .7, .05, 2)
    m.block('LightGlass', 1.2, .35, 2.34, .75, 1.35, .04)
    for k in range(3):
        for i in range(4):
            bottle(m, .92 + i * .18, .5 + k * .4, 2.31, ('Bronze', 'Orange', 'DarkGreen')[k])
    for k in range(3):
        for i in range(2):
            m.block(('Red', 'Yellow', 'Green')[(k + i) % 3], 2.3 + i * .62, .06 + k * .32, 2.8, .55, .29, .42, .02)
    # Enceintes, ampoules et guirlande.
    for x in (-4.4, 4.4):
        for k in range(2):
            m.block('Black', x, .06 + k * .75, 2.7, .6, .72, .55, .03)
            m.lathe('Grey', (x, .42 + k * .75, 2.42), [(.24, 0), (.2, .05), (.05, .02)], 14, 'z')
    for z in (-2.9, -.2):
        for i in range(18):
            t = i / 17
            m.box(CLOTHES[i % 9], (-4.5 + 9 * t, 2.66 - .16 * abs(math.sin(t * math.pi * 3)), z), (.2, .24, .02), 0, 1, (0, 0, r.uniform(-12, 12)))
    for x in (-2.5, 2.5):
        m.beam('Black', (x, 2.9, -.8), (x, 2.45, -.8), .02, .02)
        m.blob('Lamp', (x, 2.38, -.8), .08, 1, 0, 0, 1)
    m.save()


def garbadrome(name, wall):
    m = Model(name, 1024, 35, 1.)
    for i in range(16):
        m.block(wall, -2.25 + i * .3, 0, 1.5, .28, 2.5, .07, .012)
    for x in (-2.4, 2.4):
        for i in range(7):
            m.block(wall, x, 0, -.35 + i * .3, .07, 2.5, .28, .012)
        m.block('DarkWood', x, 0, -1.5, .12, 2.6, .12, .01)
        m.beam('DarkWood', (x, 2.65, -1.7), (x, 2.4, 1.6), .1, .1)
    sheets(m, -2.6, 2.6, (2.78, -1.8), (2.5, 1.8), 1, .75)
    # Comptoir garni.
    m.block('Wood', 0, 0, .5, 4.3, .86, .7, .02)
    m.block('DarkWood', 0, .86, .48, 4.5, .06, .85, .02)
    for i in range(8):
        m.block(wall, -1.9 + i * .54, .1, .13, .46, .62, .03, .01)
    m.lathe('SkyBlue', (-1.35, .92, .5), [(.34, 0), (.5, .24), (.47, .24), (.3, .04)], 20)
    m.blob('Attieke', (-1.35, 1.12, .5), .43, .6, .25, 3, 2)
    m.block('Tin', .1, .92, .5, 1.15, .06, .62, .02)
    for i in range(8):
        m.box('Copper', (-.3 + i % 4 * .27, 1.02 + i // 4 * .05, .36 + i // 4 * .26), (.24, .1, .17), .03, 2, (i * 37 % 40 - 20, 0, 0))
    for x, color in ((1.05, 'Green'), (1.42, 'Red'), (1.8, 'Pink')):
        m.lathe('White', (x, .92, .45), [(.1, 0), (.18, .1), (.165, .1), (.08, .02)], 14)
        m.blob(color, (x, 1., .45), .14, .5, .4, x, 1)
    m.lathe('Black', (1.3, .92, .74), [(.2, 0), (.24, .1), (.22, .1)], 14)
    # Étagère, bidon d'huile, ardoise.
    m.block('Wood', 0, 1.75, 1.36, 3.8, .05, .25, .01)
    for i in range(9):
        bottle(m, -1.6 + i * .4, 1.8, 1.35, ('Yellow', 'Red', 'Orange')[i % 3])
    m.block('Yellow', 2., 0, 1., .3, .5, .24, .05, 2)
    bench(m, 0, -1, 3.6)
    m.save()


def kiosk(name, wall, second):
    m = Model(name, 1024, 35, .8)
    m.block('Concrete', 0, 0, .1, 3.35, .1, 2.15, .02)
    m.block(wall, 0, .1, .1, 3.2, 2.3, 2, .06, 2)
    m.block(second, 0, .1, .1, 3.23, .35, 2.03, .03)
    m.block('Void', 0, 1.05, -.91, 2.45, .82, .05)
    for i in range(12):
        m.box(CLOTHES[i * 5 % 9], (-1.05 + i * .19, 1.24 + i % 2 * .32, -.93), (.15, .2, .03), .008)
    m.block('White', 0, 1.42, -.93, 2.4, .04, .06)
    for side in (-1, 1):
        m.block(second, side * 1.27, .98, -.93, .1, .95, .1, .02)
    m.block('Wood', 0, .95, -1.06, 2.65, .08, .42, .02)
    for i, c in enumerate(('Red', 'Yellow', 'Green')):
        m.lathe('LightGlass', (-1. + i * .25, 1.03, -1.08), [(.08, 0), (.09, .16), (.07, .2)], 10)
        m.lathe(c, (-1. + i * .25, 1.23, -1.08), [(.075, 0), (.075, .04)], 10)
    for k in range(3):
        m.beam('DarkGrey', (-1.4, .55 + k * .12, -.92), (1.4, .55 + k * .12, -.92), .03, .025)
    awning(m, 0, 2.02, -.9, 3.2, .75, wall, 'White' if wall != 'White' else second)
    m.block('Tin', 0, 2.4, 0, 3.6, .09, 2.5, .03)
    m.block(second, 0, 2.32, -1.25, 3.6, .14, .05)
    with m.at(1.6, 0, .1, -90):
        m.block(second, 0, .12, -.02, .85, 1.95, .05, .02)
        m.box('Chrome', (.32, 1.1, -.06), (.04, .14, .04))
    with m.at(-1.6, 0, .1, 90):
        m.block('White', 0, .7, -.02, 1.3, 1.2, .03, .02)
        m.lathe(second, (0, 1.3, -.04), [(.4, 0), (.4, -.02)], 18, 'z')
    m.save()


def stalls(name, kind, seed):
    m, r = Model(name, 1024, 40, .8), random.Random(seed)
    for i in range(4):
        x = -3 + i * 2
        cover = ['Blue', 'Yellow', 'Cloth', 'Orange', 'Green', 'Red'][(seed * 2 + i * 5) % 6]
        for px in (-.9, .9):
            m.lathe('DarkWood', (x + px, 0, 0), [(.045, 0), (.035, 2.35)], 6)
            m.beam('DarkWood', (x + px, 2.1, -1.1), (x + px, 2.32, 0), .04, .04)
        # Bâche tendue, qui creuse entre ses attaches.
        tilt = .12 if i % 2 == 0 else -.1
        grid = [[(x - .98 + a * .49, 2.4 + (b - 2) * tilt / 2 - .16 * math.sin(math.pi * a / 4) * (.4 + .6 * abs(b - 2) / 2), -1.25 + b * .625) for a in range(5)] for b in range(5)]
        points = [p for row in grid for p in row]
        faces = [(b * 5 + a, b * 5 + a + 1, (b + 1) * 5 + a + 1, (b + 1) * 5 + a) for a in range(4) for b in range(4)]
        n = len(points)
        m.mesh(cover, points + [(p[0], p[1] - .025, p[2]) for p in points], faces + [tuple(n + k for k in f[::-1]) for f in faces] +
               [(k, k + 1, n + k + 1, n + k) for k in (0, 1, 2, 3, 20, 21, 22, 23)] + [(k, k + 5, n + k + 5, n + k) for k in (0, 5, 10, 15, 4, 9, 14, 19)])
        for z in (-.5, .5):
            for k in range(4):
                m.block('Wood', x - .66 + k * .44, .69, z, .42, .05, .8, .01)
            for side in (-.75, .75):
                m.block('DarkWood', x + side, 0, z * 1.5, .07, .7, .07)
        cloth = r.choice(['DarkGreen', 'Navy', 'DarkRed', 'Teal'])
        for z in (-.89, .89):
            m.block(cloth, x, .22, z, 1.72, .5, .02)
        if kind == 'vivres':
            goods = ['Red', 'Green', 'Yellow', 'Orange', 'Purple', 'LightLeaf', 'DeepOrange']
            for k in range(6):
                px, pz, color = x - .55 + k % 3 * .55, -.46 if k < 3 else .46, r.choice(goods)
                m.lathe(r.choice(['SkyBlue', 'Red', 'White', 'Yellow']), (px, .74, pz), [(.17, 0), (.25, .1), (.23, .1), (.15, .02)], 14)
                for q in range(7):
                    a = q * 1.047
                    d = 0 if q == 6 else .12
                    m.blob(color, (px + math.cos(a) * d, .85 + (.09 if q == 6 else 0), pz + math.sin(a) * d), .085, .9, .15, q, 1)
            for side in (-1, 1):
                m.block('Cloth', x + side * .45, 0, 1.12, .5, .5, .32, .14, 2)
                m.blob(r.choice(['Attieke', 'Ochre', 'DarkRed']), (x + side * .45, .5, 1.12), .19, .4, .1, 1, 1)
        elif kind == 'pagnes':
            for k in range(8):
                px, pz = x - .62 + k % 4 * .42, -.45 if k < 4 else .45
                for q in range(r.randint(2, 5)):
                    m.block(r.choice(CLOTHES), px, .74 + q * .06, pz, .38, .055, .58, .02)
            for k in range(3):
                px = x - .55 + k * .55
                a, b = r.sample(CLOTHES + ['Teal', 'Navy'], 2)
                m.box(a, (px, 1.68, 0), (.5, 1.05, .035), .012)
                for q in range(3):
                    for side in (-1, 1):
                        m.lathe(b, (px, 1.33 + q * .34, side * .018), [(.13, 0), (.13, side * .008)], 8, 'z')
        else:
            m.block('White', x, .74, 0, 1.5, .5, .28, .02)
            for k in range(12):
                px, pz = x - .7 + k % 6 * .28, -.52 if k < 6 else .52
                m.block('Black', px, .75, pz, .16, .025, .3, .008)
                m.block(r.choice(['SkyBlue', 'Purple', 'Teal', 'Orange']), px, .772, pz, .13, .006, .25)
            for k in range(8):
                for side in (-1, 1):
                    m.box(r.choice(CLOTHES), (x - .62 + k * .178, 1.02, side * .16), (.13, .24, .03), .008)
            m.block('Navy', x, 1.62, 0, 1.6, .45, .05, .01)
            for side in (-1, 1):
                for k in range(3):
                    m.block('White', x - .45 + k * .45, 1.72, side * .035, .3, .24, .02)
            for k in range(7):
                m.beam(r.choice(CLOTHES), (x - .75 + k * .25, 1.62, .04), (x - .75 + k * .25, 1.3, .04), .02, .02)
    m.save()


def counter():
    m = Model('comptoir', 512, 35, .6)
    m.block('Wood', 0, 0, -.2, 4.6, 1, .6, .03)
    for i in range(9):
        m.block(('Orange', 'White', 'Green')[i % 3], -2.05 + i * .51, .12, -.52, .44, .75, .04, .012)
    m.block('DarkWood', 0, 1, -.25, 4.8, .08, .85, .03)
    for i in range(9):
        bottle(m, -1.9 + i * .28, 1.08, -.2, 'DarkGreen' if i % 3 == 0 else 'Bronze')
    m.block('White', 1.7, 0, .4, .95, 1.65, .5, .05, 2)
    m.block('LightGlass', 1.7, .4, .14, .75, 1.1, .03)
    for i, x in enumerate((-1.6, -.9)):
        for k in range(3):
            m.block(('Red', 'Yellow')[(i + k) % 2], x, k * .31, .4, .62, .29, .42, .02)
    m.save()


def grill():
    m = Model('gril', 512, 35, 1.)
    for x in (-.7, .7):
        for z in (-.25, .25):
            m.beam('DarkGrey', (x, .6, z * .7), (x * 1.08, 0, z * 1.2), .05, .05)
    n = 10
    for i in range(n):
        a, b = math.pi + math.pi * i / n, math.pi + math.pi * (i + 1) / n
        P = lambda t, x: (x, .88 + math.sin(t) * .38, math.cos(t) * .38)
        m.panel('Black', [P(a, -.85), P(b, -.85), P(b, .85), P(a, .85)], .03)
    for x in (-.85, .85):
        m.lathe('DarkGrey', (x, .88, 0), [(.38, -.015), (.38, .015)], 20, 'x')
    m.block('Ember', 0, .74, 0, 1.6, .05, .6)
    for i in range(22):
        m.blob('Black' if i % 3 else 'Ember', (-.72 + i % 11 * .145, .8, -.14 + i // 11 * .28), .06, .8, .4, i, 1)
    for i in range(12):
        m.beam('Grey', (-.77 + i * .14, .92, -.38), (-.77 + i * .14, .92, .38), .015, .015)
    for i in range(3):
        # Carpe braisée : corps, queue, œil.
        x = -.55 + i * .3
        m.lathe('Fish' if i % 2 else 'Copper', (x, .96, 0), [(.01, -.24), (.075, -.15), (.09, -.02), (.05, .12), (.02, .17), (.08, .25)], 10, 'z', .5)
    for i in range(2):
        x = .38 + i * .28
        m.blob('Copper', (x, .99, -.05), .12, .7, .2, i, 2)
        for side in (-1, 1):
            m.beam('Copper', (x + side * .05, .98, .02), (x + side * .09, .96, .2), .055, .05, .015)
    m.save()


def fence():
    m = Model('cloture', 512, 35, 1.2)
    m.block('White', 0, 0, 0, 10, 1.9, .2, .03)
    m.block('Stone', 0, 0, 0, 10, .35, .3, .03)
    m.block('Ochre', 0, 1.9, 0, 10, .12, .36, .03)
    for x in (-4.9, -2.45, 0, 2.45, 4.9):
        m.block('Ochre', x, 0, 0, .34, 2.1, .4, .03)
        m.block('White', x, 2.1, 0, .44, .08, .5, .02)
    for i in range(20):
        m.beam('Black', (-4.75 + i * .5, 2., 0), (-4.75 + i * .5, 2.3, 0), .025, .025)
    for i in range(9):
        m.blob(('Purple', 'Leaf2', 'Pink')[i % 3], (-3.9 + i * .38, 1.95 - i % 2 * .3, -.12), .42, .75, .5, i, 1)
    m.save()


def small_bench():
    m = Model('banc', 512, 35, .7)
    for i in range(4):
        m.block('Wood', 0, .37, -.18 + i * .12, 2, .06, .1, .015)
    for x in (-.75, .75):
        m.block('Concrete', x, 0, 0, .2, .37, .42, .04)
    m.save()


def platform():
    m = Model('quai_gare', 1024, 35, .9)
    m.block('Stone', 0, 0, 0, 13.6, .06, 4)
    for x in (-6, -2, 2, 6):
        m.block('Blue', x, 0, 1.6, .16, 3.1, .16, .02)
        m.block('Concrete', x, 0, 1.6, .4, .2, .4, .03)
        m.beam('Blue', (x, 2.4, 1.6), (x, 3.25, -.6), .1, .1)
        m.beam('Blue', (x, 3.02, 2.2), (x, 3.32, -2.2), .1, .14)
    sheets(m, -7, 7, (3.44, -2.25), (3.1, 2.25), 1)
    m.block('Orange', 0, 3.2, -2.25, 14, .32, .08, .02)
    for x in (-4, 0, 4):
        bench(m, x, 1.1, 2.4, 'Wood', .47)
    for x, c in ((-5.4, 'Blue'), (-1.8, 'DarkRed'), (2.6, 'Ochre'), (5.2, 'Cloth')):
        m.box(c, (x, .28, .4), (.7, .44, .45), .1, 2, (x * 9, 0, 0))
    m.save()


def canoe(name, paint, second):
    m = Model(name, 512, 40, .5)
    n = 14
    ribs = []
    for i in range(n + 1):
        t = i / n * 2 - 1
        w, sheer, keel = .58 * max(.03, (1 - abs(t) ** 2.6)), .5 + .5 * abs(t) ** 3, .02 + .5 * abs(t) ** 5
        ribs.append([(t * 3.5, sheer, -w), (t * 3.5, (sheer + keel) / 2, -w * .85), (t * 3.5, keel, 0), (t * 3.5, (sheer + keel) / 2, w * .85), (t * 3.5, sheer, w)])
    for a, b in zip(ribs, ribs[1:]):
        for k in range(4):
            m.panel(paint if k in (0, 3) else second, [a[k], a[k + 1], b[k + 1], b[k]], .05)
        for k in (0, 4):
            m.beam('White', a[k], b[k], .09, .08)
    for x in (-1.8, -.5, .8, 2):
        m.block('Wood', x, .4, 0, .26, .05, 1.05, .01)
    m.beam('Wood', (-2, .5, .2), (1.4, .56, -.1), .06, .05)
    m.box('Cloth', (1.4, .3, .1), (.8, .25, .6), .1, 2)
    m.save()


def ferry():
    m = Model('bateau_bus', 1024, 35, .6)
    hull = [(-4.2, -1.6), (5.6, -1.6), (5.8, -1.3), (5.8, 1.3), (5.6, 1.6), (-4.2, 1.6), (-5.4, .8), (-6., 0), (-5.4, -.8)]
    k = len(hull)
    for paint, low, high, s in (('DarkRed', -.6, -.1, .93), ('Green', -.1, .6, 1.), ('White', .6, .78, 1.02)):
        points = [(x * (s if y == low and paint != 'White' else 1), y, z * (s if y == low and paint != 'White' else 1)) for y in (low, high) for x, z in hull]
        m.mesh(paint, points, [tuple(range(k)), tuple(range(k, 2 * k))] + [(i, (i + 1) % k, k + (i + 1) % k, k + i) for i in range(k)], .03)
    m.block('White', 1, .7, 0, 9, .75, 2.96, .04)
    m.block('Glass', 1, 1.4, 0, 8.7, .95, 2.75)
    for i in range(9):
        for z in (-1.4, 1.4):
            m.block('White', -3.4 + i * 1.1, 1.4, z, .13, .95, .1)
    m.block('Orange', 1, 2.3, 0, 9.5, .2, 3.25, .05)
    m.block('White', -1.8, 2.5, 0, 1.7, 1.05, 1.9, .1, 2)
    m.block('Glass', -2.62, 2.85, 0, .1, .5, 1.6)
    for side in (-1, 1):
        m.block('Glass', -1.9, 2.85, side * .93, 1.1, .5, .06)
        for i in range(4):
            m.lathe('Tire', (-2.6 + i * 2.2, .25, side * 1.62), [(.26, -.07), (.3, 0), (.26, .07), (.14, .05), (.14, -.05)], 14, 'z')
        m.lathe('DeepOrange', (2.4, 2.75, side * 1.2), [(.26, -.05), (.3, 0), (.26, .05), (.15, .04), (.15, -.04)], 14, 'z')
        railing(m, -.6, 5.6, 2.5, side * 1.5, 'White', .65, .5)
    m.beam('White', (-1.8, 3.5, 0), (-1.8, 4.3, 0), .07, .07)
    m.save()


def ferry_stop():
    m = Model('gare_lagunaire', 1024, 35, .9)
    m.block('Concrete', 0, -.5, 0, 9, .6, 5, .05)
    for x in (-4, 4):
        for z in (-2, 2):
            m.block('White', x, .1, z, .2, 3, .2, .03)
            m.beam('White', (x, 2.4, z), (x * .85, 3.05, z), .1, .1)
    sheets(m, -4.7, 4.7, (4.35, 0), (3.02, -2.75), 3)
    sheets(m, -4.7, 4.7, (4.35, 0), (3.02, 2.75), 4)
    for x in (-4.4, 4.4):
        m.prism('Green', [(-2.4, 3.1), (0, 4.2), (2.4, 3.1)], x - .06, x + .06)
    m.block('White', 0, .1, 2.1, 8, 1.1, .12, .03)
    m.block('Green', 0, 1.2, 2.1, 8.1, .1, .2, .02)
    m.block('Orange', 0, 2.72, -2.45, 9.1, .4, .1, .02)
    for x in (-2.4, 1.4):
        bench(m, x, 1.5, 2.4, 'Wood', .55)
    m.block('White', 3.4, .1, 1.2, 1.1, 2., 1.3, .05)
    m.block('Glass', 3.4, 1., .54, .8, .7, .06)
    for x in (-4.2, 4.2):
        m.lathe('Yellow', (x, .1, -2.3), [(.16, 0), (.16, .4), (.22, .45), (.22, .55)], 10)
    m.save()



def cash_machine():
    """Le distributeur de La Vague : une borne corail sous son auvent, écran et clavier en creux, deux petites joues pour cacher son code."""
    m = Model('distributeur', 512, 40, .3)
    m.block('Concrete', 0, 0, 0, 1.5, .1, 1.1, .02)
    m.block('Salmon', 0, .1, .16, 1.24, 2.04, .72, .07, 3)
    m.block('Navy', 0, .1, .15, 1.27, .26, .75, .03)
    m.block('White', 0, .5, -.205, .98, 1.42, .05, .05, 2)
    # Écran et son cadre, penchés vers le client.
    m.box('Black', (-.1, 1.53, -.235), (.6, .46, .05), .02, 2, turn=(0, 8, 0))
    m.box('SkyBlue', (-.1, 1.53, -.263), (.52, .38, .012), turn=(0, 8, 0))
    m.box('White', (-.1, 1.62, -.274), (.4, .05, .006), turn=(0, 8, 0))
    for i, paint in enumerate(('Salmon', 'White')):
        m.box(paint, (-.1, 1.51 - i * .09, -.274 + i * .012), (.34, .055, .006), turn=(0, 8, 0))
    # Lecteur de carte, qui luit.
    m.block('DarkGrey', .34, 1.36, -.24, .15, .3, .05, .015)
    m.block('Green', .34, 1.5, -.268, .1, .03, .012)
    m.block('Void', .34, 1.44, -.268, .1, .018, .012)
    # Tablette et clavier.
    m.box('DarkGrey', (0, 1.13, -.33), (.86, .045, .25), .015, 2, turn=(0, -14, 0))
    for row in range(4):
        for k in range(3):
            m.box('Chrome', (-.17 + k * .075, 1.166 + row * .012, -.41 + row * .046), (.056, .018, .034), .005, turn=(0, -14, 0))
        m.box(('Red', 'Yellow', 'Green', 'Chrome')[row], (.09, 1.166 + row * .012, -.41 + row * .046), (.09, .018, .034), .005, turn=(0, -14, 0))
    # Sortie des billets, et un reçu oublié.
    m.block('DarkGrey', -.02, .82, -.24, .56, .14, .05, .02)
    m.block('Void', -.02, .87, -.268, .46, .035, .012)
    m.box('White', (.35, .97, -.26), (.08, .12, .006), turn=(0, 12, 0))
    m.block('Void', .35, 1.03, -.235, .12, .02, .012)
    for side in (-1, 1):
        m.block('Navy', side * .6, .5, -.3, .045, 1.42, .3, .02, 2)
    # Auvent, lampe et caméra.
    m.block('White', 0, 2.14, -.05, 1.44, .3, 1., .06, 2)
    m.block('Salmon', 0, 2.1, -.05, 1.46, .07, 1.02, .025)
    m.block('Lamp', 0, 2.085, -.32, .8, .02, .16)
    m.dome('Black', .5, 2.09, -.4, .05, -.05, 12)
    m.save()


MODELS = {
    'distributeur': cash_machine,
    'comptoir': counter, 'gril': grill, 'cloture': fence, 'banc': small_bench, 'quai_gare': platform, 'bateau_bus': ferry, 'gare_lagunaire': ferry_stop,
    'maquis_0': lambda: maquis('maquis_0', 'Orange', 'Green'), 'maquis_1': lambda: maquis('maquis_1', 'Blue', 'Yellow'), 'maquis_2': lambda: maquis('maquis_2', 'Red', 'Teal'),
}
MODELS.update({f'tablee_{i}': (lambda i=i, p=p: table(f'tablee_{i}', p)) for i, p in enumerate(('White', 'Blue', 'Red', 'Green'))})
MODELS.update({f'garbadrome_{i}': (lambda i=i, p=p: garbadrome(f'garbadrome_{i}', p)) for i, p in enumerate(('Blue', 'Green', 'Teal'))})
MODELS.update({f'pirogue_{i}': (lambda i=i, p=p: canoe(f'pirogue_{i}', *p)) for i, p in enumerate((('Blue', 'Yellow'), ('Red', 'Green'), ('Teal', 'Orange')))})
MODELS.update({f'kiosque_{n}': (lambda n=n, p=p: kiosk(f'kiosque_{n}', *p)) for n, p in {
    'mandarine': ('Green', 'Black'), 'atn': ('Purple', 'Black'), 'bouj': ('Teal', 'Black'), 'vague': ('Salmon', 'Navy'), 'coiffure': ('Purple', 'Pink'), 'cafe': ('Red', 'Yellow'), 'journaux': ('Navy', 'Yellow')}.items()})
MODELS.update({f'etals_{k}_{i}': (lambda k=k, i=i: stalls(f'etals_{k}_{i}', k, i + 1)) for k in ('vivres', 'pagnes', 'telephones') for i in range(2)})
