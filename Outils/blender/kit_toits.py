"""Toits, sommets de tours, auvents et équipements de toiture."""
import math

from kit import BAY, module
from kit_facades import SIDES, iron_rail

W = BAY


def tiles(m, paint, dark, w0, w1, z0, y0, z1, y1, rows, x=0.):
    """Un pan de tuiles : des rangs qui se chevauchent et des bourrelets ronds, du bord (z0, y0) au faîte (z1, y1)."""
    length = math.hypot(z1 - z0, y1 - y0)
    for r in range(rows):
        a, b = r / rows, (r + 1) / rows
        half = (w0 + (w1 - w0) * a) / 2
        top = (w0 + (w1 - w0) * b) / 2
        za, ya, zb, yb = z0 + (z1 - z0) * a, y0 + (y1 - y0) * a, z0 + (z1 - z0) * b, y0 + (y1 - y0) * b
        count = max(2, round(half * 2 / .52))
        points, faces = [], []
        for i in range(count):
            for part, rise in ((0, .0), (.5, .075)):
                t = (i + part) / count
                points += [(x - half + 2 * half * t, ya + .07 + rise, za), (x - top + 2 * top * t, yb + .01 + rise * .8, zb)]
        points += [(x + half, ya + .07, za), (x + top, yb + .01, zb)]
        k = count * 2
        faces = [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(k)]
        if z1 < z0:
            faces = [f[::-1] for f in faces]
        for i in range(k):
            m.mesh(paint if (i // 2 * 5 + r * 3) % 7 else dark, [points[j] for j in faces[i]], [(0, 1, 2, 3)], recalc=False)
        # Le nez du rang, qui suit les bourrelets.
        for i in range(k):
            (ax, ay, az), (bx, by, bz) = points[2 * i], points[2 * i + 2]
            m.quad(dark, [(ax, ya - .05, az), (bx, ya - .05, bz), (bx, by, bz), (ax, ay, az)], (0, 0, -1 if z1 > z0 else 1))
    # Le dessous du pan : rien ne se voit à travers.
    under = -.03
    m.quad(dark, [(x - w0 / 2, y0 + under, z0), (x + w0 / 2, y0 + under, z0), (x + w1 / 2, y1 + under, z1), (x - w1 / 2, y1 + under, z1)], (0, abs(z1 - z0) + .01, -abs(y1 - y0) if z1 > z0 else abs(y1 - y0)))
    m.quad(dark, [(x - w0 / 2, y0 + under - .02, z0), (x + w0 / 2, y0 + under - .02, z0), (x + w1 / 2, y1 + under - .02, z1), (x - w1 / 2, y1 + under - .02, z1)], (0, -1, 0))


def hip(m, w, d, rise, flat, paint='Clay', dark='ClayDeep', rows=6):
    tw, td = w * flat, d * flat
    tiles(m, paint, dark, w, tw, -d / 2, 0, -td / 2, rise, rows)
    tiles(m, paint, dark, w, tw, d / 2, 0, td / 2, rise, rows)
    for yaw in (90, -90):
        with m.at(0, 0, 0, yaw):
            tiles(m, paint, dark, d, td, -w / 2, 0, -tw / 2, rise, rows)
    for sx in SIDES:
        for sz in SIDES:
            m.beam(dark, (sx * w / 2, .1, sz * d / 2), (sx * tw / 2, rise + .08, sz * td / 2), .2, .14, .03)
    m.block(dark, 0, rise - .02, 0, tw + .2, .16, td + .2, .03)
    m.block('White', 0, -.12, 0, w + .1, .1, d + .1)


@module('toit_croupe', 8., 1.9, 6.)
def hip_roof(m):
    hip(m, 8., 6., 1.7, .34)
    # Une lucarne, et sa girouette.
    m.block('White', 0, .45, -2.1, 1.1, .75, .9)
    m.glass(0, .6, .7, .5, -2.56)
    for side in SIDES:
        m.panel('ClayDeep', [(side * .75, 1.1, -2.7), (0, 1.62, -2.7), (0, 1.62, -1.2), (side * .75, 1.1, -1.2)], .06)
    m.front('White', [(-.55, 1.18), (0, 1.56), (.55, 1.18)], -2.55, -2.4)
    m.lathe('Dark', (0, 1.8, 0), [(.03, 0), (.02, .9)], 6)
    m.box('Gold', (.12, 2.5, 0), (.5, .16, .02))


@module('toit_pans', 8., 1.9, 6.)
def gable_roof(m):
    for side in SIDES:
        tiles(m, 'Clay', 'ClayDeep', 8., 8., side * 3., 0, 0, 1.75, 6)
    m.lathe('ClayDeep', (-4., 1.8, 0), [(.13, 0), (.13, 8.)], 8, 'x')
    for side in SIDES:
        m.mesh('Main', [(side * 3.75, 0, -2.7), (side * 3.75, 1.6, 0), (side * 3.75, 0, 2.7), (side * 3.6, 0, -2.7), (side * 3.6, 1.6, 0), (side * 3.6, 0, 2.7)], [(0, 1, 2), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)])
        m.lathe('Dark', (side * 3.77, .75, 0), [(.26, -.02), (.26, .02)], 14, 'x')
        for z in SIDES:
            m.beam('White', (side * 4., 0, z * 3.02), (side * 4., 1.78, 0), .06, .2)
    for side in SIDES:
        m.block('White', side * 1.9, .35, -2., 1., .75, 1.1)
        m.glass(side * 1.9, .5, .62, .5, -2.56)
        m.panel('ClayDeep', [(side * 1.9 - .65, 1.05, -2.7), (side * 1.9 + .65, 1.05, -2.7), (side * 1.9 + .65, 1.3, -1.), (side * 1.9 - .65, 1.3, -1.)][::-1], .06)
    m.block('Main', 2.6, .9, 1., .6, 1.5, .6, .01)
    m.block('ClayDeep', 2.6, 2.35, 1., .74, .12, .74, .01)


def cone(m, half, deep, rise, y=.0):
    """Le fond d'un toit de chaume, sous ses gerbes."""
    corners = [(-half, y, -deep), (half, y, -deep), (half, y, deep), (-half, y, deep)]
    for i in range(4):
        a, b = corners[i], corners[(i + 1) % 4]
        out = ((a[0] + b[0]), half, (a[2] + b[2]))
        m.quad('ThatchDeep', [a, b, (0, y + rise, 0)], out)


@module('toit_chaume', 8., 2.6, 6.)
def thatch_roof(m):
    layers, rise = 5, 2.3
    for k in range(layers):
        a, b = k / layers, (k + 1.35) / layers
        for side, half, deep, yaws in ((0, 4., 3., (0, 180)), (1, 3., 4., (90, -90))):
            for yaw in yaws:
                with m.at(0, 0, 0, yaw):
                    near, far = deep * (1 - a * .88), deep * (1 - min(1, b) * .88)
                    wide, top = half * (1 - a * .88), half * (1 - min(1, b) * .88)
                    count = max(3, round(wide * 2 / .62))
                    for i in range(count):
                        s, t = i / count, (i + 1) / count
                        dip = m.dice.uniform(-.1, .03)
                        y0, y1 = rise * a + dip, rise * min(1, b)
                        m.mesh('Thatch' if (i * 3 + k) % 4 else 'ThatchDeep',
                               [(-wide + 2 * wide * s, y0, -near), (-wide + 2 * wide * t, y0, -near), (-wide + 2 * wide * t, y0 + .17, -near - .02), (-wide + 2 * wide * s, y0 + .17, -near - .02),
                                (-top + 2 * top * s, y1 + .1, -far), (-top + 2 * top * t, y1 + .1, -far)],
                               [(0, 1, 2, 3), (3, 2, 5, 4)], recalc=False)
    cone(m, 3.9, 2.9, rise - .02)
    m.lathe('ThatchDeep', (0, rise - .05, 0), [(.6, 0), (.5, .2), (.18, .45), (.12, .7), (.2, .78), (.03, 1.)], 12)
    m.block('WoodDeep', 0, -.05, 0, 7.4, .06, 5.4)
    for i in range(9):
        for side in SIDES:
            m.beam('Wood', (-3.6 + i * .9, -.1, side * 3.05), (-3.6 + i * .9, .2, side * 2.4), .08, .08)


@module('toit_scie', 2.6, 1.6, 6.)
def saw_roof(m):
    m.mesh('Dark', [(-1.3, 1.4, -3), (1.3, 0, -3), (1.3, 0, 3), (-1.3, 1.4, 3), (-1.3, 1.5, -3.05), (1.34, .1, -3.05), (1.34, .1, 3.05), (-1.3, 1.5, 3.05)],
           [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
    for i in range(7):
        m.beam('Steel', (-1.28, 1.53, -2.8 + i * .93), (1.32, .13, -2.8 + i * .93), .05, .05)
    for side in SIDES:
        m.quad('Main', [(-1.3, 0, side * 2.98), (1.3, 0, side * 2.98), (-1.3, 1.4, side * 2.98)], (0, 0, side))
    m.quad('Glass', [(-1.29, 0, -2.98), (-1.29, 1.4, -2.98), (-1.29, 1.4, 2.98), (-1.29, 0, 2.98)], (-1, 0, 0))
    for i in range(8):
        m.block('Dark', -1.32, 0, -2.96 + i * .846, .06, 1.42, .05)
    m.block('Dark', -1.32, .68, 0, .06, .05, 5.9)


@module('fronton', 7., 3.4, .8)
def deco_crest(m):
    """Le fronton à gradins de l'Art déco."""
    for k, (w, h) in enumerate(((5.2, .55), (3.9, 1.05), (2.7, 1.6), (1.5, 2.15))):
        m.block(('Trim', 'Accent', 'Trim', 'Main')[k], 0, 0, .06 + k * .03, w, h, .5 - k * .07, .02)
        for side in SIDES:
            m.block('Gold', side * (w / 2 - .06), .06, -.2 + k * .06, .05, h - .12, .05)
    for i in range(9):
        a = math.pi * (i + .5) / 9
        m.front('Gold' if i % 2 == 0 else 'Accent', [(math.cos(a) * .2, .9 + math.sin(a) * .2), (math.cos(a - .1) * .95, .9 + math.sin(a - .1) * .95), (math.cos(a + .1) * .95, .9 + math.sin(a + .1) * .95)], -.3, .0)
    m.lathe('Gold', (0, 2.15, .06), [(.16, 0), (.12, .2), (.05, .3), (.02, 1.25)], 10)


# ---------------------------------------------------------------- Le sommet des grandes tours, sur un plan de 8 x 7 m

@module('cime0', 8., 6., 7.)
def crown_lantern(m):
    m.block('Trim', 0, 0, 0, 6.4, .3, 5.4, .03)
    for k, (w, d, y, h) in enumerate(((5.6, 4.6, .3, 2.5), (3.9, 3.1, 3.1, 1.6))):
        m.block('Glass', 0, y, 0, w, h, d)
        for i in range(7):
            for side in SIDES:
                m.block('Gold', -w / 2 + w * i / 6, y, side * d / 2, .1, h, .12)
        for i in range(5):
            for side in SIDES:
                m.block('Gold', side * w / 2, y, -d / 2 + d * i / 4, .12, h, .1)
        m.block('Accent', 0, y + h, 0, w + .5, .3, d + .5, .03)
    m.lathe('Steel', (0, 5., 0), [(.5, 0), (.34, .4), (.14, .7), (.1, 3.), (.03, 7.)], 12)
    m.lathe('Bulb', (0, 12., 0), [(.05, 0), (.14, .12), (.05, .26)], 8)
    for i in range(3):
        m.lathe('Steel', (0, 6.3 + i * 1.5, 0), [(.5 - .12 * i, 0), (.5 - .12 * i, .08)], 12)


@module('cime1', 8., 7., 7.)
def crown_steps(m):
    w, d, y = 6.4, 5.4, 0.
    for k in range(5):
        h = 1.25
        m.block('Main' if k % 2 == 0 else 'Accent', 0, y, 0, w, h, d, .03)
        m.block('Gold', 0, y + h - .12, 0, w + .16, .14, d + .16, .02)
        for side in SIDES:
            for i in range(5 - k // 2):
                x = (i - (4 - k // 2) / 2) * w / 6
                m.block('Glass', x, y + .2, side * (d / 2 + .01), w / 11, h - .45, .04)
            for i in range(3):
                m.block('Glass', side * (w / 2 + .01), y + .2, (i - 1) * d / 4, .04, h - .45, d / 9)
        y += h
        w, d = w * .74, d * .74
    m.lathe('Gold', (0, y, 0), [(.5, 0), (.3, .5), (.1, .9), (.02, 6.)], 10)


@module('cime2', 8., 6., 7.)
def crown_earth(m):
    for sx in SIDES:
        for sz in SIDES:
            m.lathe('Main', (sx * 3.1, 0, sz * 2.6), [(.75, 0), (.66, 1.2), (.46, 2.3), (.16, 3.1), (.03, 3.4)], 12)
            for y in (.7, 1.5):
                for a in range(4):
                    with m.at(sx * 3.1, y, sz * 2.6, a * 90 + 45):
                        m.lathe('Wood', (0, 0, -.95), [(.06, 0), (.06, .5)], 6, 'z')
    m.lathe('Main', (0, 0, 0), [(2.1, 0), (1.9, 1.6), (1.45, 3.2), (.8, 4.7), (.25, 5.7), (.05, 6.1)], 18)
    for k, (y, r) in enumerate(((1., 2.05), (2.3, 1.75), (3.5, 1.35))):
        for a in range(8):
            with m.at(0, y, 0, a * 45 + k * 22):
                m.lathe('Wood', (0, 0, -r - .4), [(.07, 0), (.07, .7)], 6, 'z')
    m.lathe('Gold', (0, 6., 0), [(.05, 0), (.16, .2), (.05, .4), (.02, 1.)], 8)


@module('cime3', 8., 6., 7.)
def crown_hip(m):
    hip(m, 8.2, 7.2, 3.2, .36, 'Clay', 'ClayDeep', 8)
    for side in SIDES:
        for x in (-1.7, 1.7):
            m.block('White', x, .6, side * 2.7, 1.2, 1.1, 1.)
            m.block('Glass', x, .8, side * 3.21, .8, .7, .03)
            m.front('White', [(x - .7, 1.7), (x, 2.2), (x + .7, 1.7)], side * 3.24 - .04, side * 3.24 + .04)
            m.mesh('ClayDeep', [(x - .75, 1.68, side * 3.35), (x, 2.24, side * 3.35), (x + .75, 1.68, side * 3.35), (x - .75, 1.68, side * 1.8), (x, 2.24, side * 1.8), (x + .75, 1.68, side * 1.8)], [(0, 1, 4, 3), (1, 2, 5, 4)])
    m.block('White', 0, 3.2, 0, 1.9, 1.5, 1.7, .02)
    for a in range(4):
        with m.at(0, 3.2, 0, a * 90):
            m.block('Glass', 0, .25, -.9, .9, .95, .06)
    m.lathe('Gold', (0, 4.7, 0), [(1.25, 0), (1.1, .3), (.6, .75), (.15, 1.05), (.05, 3.4)], 14)


@module('cime4', 8., 4., 7.)
def crown_garden(m):
    m.block('Wood', 0, 0, 0, 7.4, .1, 6.4)
    m.block('Glass', 0, .1, .8, 5., 2.4, 3.2)
    for i in range(6):
        for side in SIDES:
            m.block('Wood', -2.5 + i, .1, .8 + side * 1.6, .12, 2.5, .12)
    for side in SIDES:
        m.panel('Dark', [(-2.8, 2.5, .8 + side * 1.9), (2.8, 2.5, .8 + side * 1.9), (2.8, 3.5, .8), (-2.8, 3.5, .8)][::side], .08)
        m.mesh('Glass', [(side * 2.5, 2.5, -.8), (side * 2.5, 3.4, .8), (side * 2.5, 2.5, 2.4)], [(0, 1, 2)])
    for i in range(9):
        m.bush(-3.3 + i * .82, .5, -2.7 + .3 * (i % 2), .55 + .2 * m.dice.random(), ('Leaf', 'LeafLight', 'LeafDeep')[i % 3], 2)
    for x in (-3., 3.):
        m.lathe('Wood', (x, 0, .6), [(.13, 0), (.09, 1.6), (.1, 3.)], 8)
        m.leaves(x, 2.95, .6, 11, 1.7, .55, 'Leaf', .16, .35)
    for x in (-2.8, -1.5, 0, 1.2, 2.6):
        m.vine(x, .1, -3.25, 1.2)


# ---------------------------------------------------------------- Auvents, au mètre de travée

def scallops(m, y, z, count, drop=.2):
    for i in range(count):
        w = W / count
        x = -W / 2 + w * (i + .5)
        paint = 'Accent' if i % 2 == 0 else 'White'
        m.front(paint, [(x - w / 2, y), (x - w / 2, y - drop * .55)] + [(x - w / 2 * math.cos(math.pi * k / 5), y - drop * .55 - math.sin(math.pi * k / 5) * drop * .5) for k in range(1, 5)] + [(x + w / 2, y - drop * .55), (x + w / 2, y)], z - .012, z + .012)


def cloth(m, rails, count=6):
    """Une toile rayée tendue entre des lignes (z, y)."""
    w = W / count
    for i in range(count):
        x = -W / 2 + w * i
        paint = 'Accent' if i % 2 == 0 else 'White'
        for (z0, y0), (z1, y1) in zip(rails, rails[1:]):
            m.quad(paint, [(x, y0, z0), (x + w, y0, z0), (x + w, y1, z1), (x, y1, z1)], (0, 1, -1))
            m.quad(paint, [(x, y0 - .012, z0), (x + w, y0 - .012, z0), (x + w, y1 - .012, z1), (x, y1 - .012, z1)], (0, -1, 1))


@module('store_raye', W, .6, 1.)
def striped_awning(m):
    cloth(m, [(-1., -.42), (-.5, -.19), (0, .0)])
    scallops(m, -.42, -1., 6)
    m.lathe('Steel', (-W / 2, -.42, -.99), [(.02, 0), (.02, W)], 6, 'x')
    for side in SIDES:
        m.beam('Steel', (side * 1.2, -.42, -.97), (side * 1.2, -.62, 0), .03, .03)
    m.lathe('White', (-W / 2, .01, -.05), [(.06, 0), (.06, W)], 8, 'x')


@module('store_capote', W, .7, 1.)
def dome_awning(m):
    """La capote ronde des vieux cafés, une par travée."""
    steps, count = 6, 8
    for i in range(count):
        a, b = math.pi * i / count, math.pi * (i + 1) / count
        for k in range(steps):
            p, q = math.pi / 2 * k / steps, math.pi / 2 * (k + 1) / steps
            def at(around, up):
                return (-math.cos(around) * W * .47 * math.cos(up) ** .6 if up < 1.5 else 0, -.55 + .6 * math.sin(up), -math.sin(around) * math.cos(up))
            m.quad('Accent' if i % 2 == 0 else 'White', [at(a, p), at(b, p), at(b, q), at(a, q)], (-math.cos((a + b) / 2), .6, -math.sin((a + b) / 2)))
    for i in range(count):
        a, b = math.pi * i / count, math.pi * (i + 1) / count
        m.quad('Accent' if i % 2 == 0 else 'White', [(-math.cos(t) * W * .47, y, -math.sin(t)) for t, y in ((a, -.55), (b, -.55), (b, -.72), (a, -.72))], (-math.cos((a + b) / 2), 0, -math.sin((a + b) / 2)))


@module('store_plat', W, .6, 1.)
def flat_awning(m):
    m.block('Accent', 0, -.16, -.5, W, .14, 1., .015)
    m.block('Trim', 0, -.14, -1.01, W, .05, .03)
    for side in SIDES:
        m.lathe('Bulb', (side * .7, -.19, -.55), [(.1, 0), (.1, .035)], 10)
        m.beam('Dark', (side * 1.1, .55, -.02), (side * 1.1, 0, -.9), .03, .03)
        m.lathe('Dark', (side * 1.1, .55, -.03), [(.06, 0), (.06, .04)], 8, 'z')


@module('store_tuile', W, .6, 1.)
def tile_awning(m):
    tiles(m, 'Clay', 'ClayDeep', W, W, -1.05, -.5, 0, 0, 3)
    m.block('Wood', 0, -.56, -.98, W, .1, .1)
    for side in SIDES:
        m.beam('Wood', (side * .9, -.54, -.95), (side * .9, -1., 0), .09, .09)


@module('store_chaume', W, .6, 1.)
def thatch_awning(m):
    for k in range(3):
        z0, y0 = -1.1 + k * .36, -.56 + k * .18
        for i in range(7):
            x = -W / 2 + W * (i + .5) / 7
            dip = m.dice.uniform(-.07, .02)
            m.prism('Thatch' if (i + k) % 3 else 'ThatchDeep', [(z0 - dip * .5, y0 + dip), (min(0, z0 + .5), y0 + .26), (min(0, z0 + .5), y0 + .36), (z0 - dip * .5, y0 + .14 + dip)], x - W / 14 - .01, x + W / 14 + .01)
    m.lathe('Wood', (-W / 2, -.56, -.9), [(.05, 0), (.05, W)], 7, 'x')
    for side in SIDES:
        m.beam('Wood', (side * .9, -.54, -.88), (side * .9, -1., 0), .07, .07)


# ---------------------------------------------------------------- Sur les toits plats

@module('reservoir', 1.6, 3., ground=True)
def tank(m):
    for sx in SIDES:
        for sz in SIDES:
            m.beam('Steel', (sx * .62, 0, sz * .62), (sx * .5, 1.1, sz * .5), .07, .07)
            m.beam('Steel', (sx * .6, .25, sz * .6), (-sx * .52, .95, sz * .52), .035, .035) if sx > 0 else None
    m.block('Dark', 0, 1.08, 0, 1.3, .08, 1.3)
    m.lathe('White', (0, 1.16, 0), [(.66, 0), (.7, .08), (.66, .2), (.7, .4), (.66, .6), (.7, .8), (.66, 1.), (.68, 1.2), (.4, 1.45), (.22, 1.5), (.22, 1.6), (.05, 1.62)], 18)
    m.lathe('Steel', (.72, 0, 0), [(.03, 0), (.03, 1.5)], 6)


@module('chateau', 2., 4., ground=True)
def water_tower(m):
    """Le réservoir de bois des ateliers."""
    for sx in SIDES:
        for sz in SIDES:
            m.beam('Dark', (sx * .8, 0, sz * .8), (sx * .6, 1.5, sz * .6), .1, .1)
        m.beam('Dark', (sx * .76, .3, -.76), (-sx * .62, 1.4, -.62), .04, .04)
    m.block('WoodDeep', 0, 1.48, 0, 1.9, .1, 1.9)
    for i in range(18):
        a = 2 * math.pi * i / 18
        with m.at(0, 1.58, 0, math.degrees(a)):
            m.block('Wood' if i % 3 else 'LightWood', 0, 0, -.88, .3, 1.5, .06, .01)
    for y in (1.75, 2.3, 2.85):
        m.lathe('Steel', (0, y, 0), [(.925, 0), (.925, .05)], 18)
    m.lathe('Dark', (0, 3.08, 0), [(1.05, 0), (.5, .45), (.04, .75)], 18)


@module('solaire', 2., 1.3, ground=True)
def solar(m):
    for side in SIDES:
        m.beam('Steel', (side * .7, 0, .5), (side * .7, 1., .5), .05, .05)
        m.beam('Steel', (side * .7, 0, -.55), (side * .7, .3, -.55), .05, .05)
    m.box('Steel', (0, .68, 0), (1.9, .05, 1.44), turn=(0, -31, 0))
    with m.at(0, 0, 0):
        for i in range(4):
            for j in range(3):
                m.box('Solar', (-.69 + i * .46, .72 + (j - 1) * .232, -.02 + (j - 1) * .386), (.43, .03, .42), turn=(0, -31, 0))


@module('pergola', 4., 2.5, 3., ground=True)
def pergola(m):
    for sx in SIDES:
        for sz in SIDES:
            m.block('Wood', sx * 1.8, 0, sz * 1.3, .14, 2.2, .14, .01)
            m.beam('Wood', (sx * 1.8, 1.8, sz * 1.3), (sx * 1.4, 2.2, sz * 1.3), .08, .08)
    for sz in SIDES:
        m.block('Wood', 0, 2.2, sz * 1.3, 4.1, .16, .1, .01)
    for i in range(11):
        m.block('LightWood', -1.9 + i * .38, 2.34, 0, .08, .14, 3.1, .005)
    m.block('LightWood', -.5, .0, .7, 2., .4, .7, .02)
    m.block('Curtain', -.5, .4, .7, 1.95, .14, .66, .04)
    m.block('Curtain', -.5, .5, 1., 1.95, .4, .16, .04)
    for x in (-1.1, 0):
        m.box('Accent', (x, .68, .86), (.4, .34, .12), .03, turn=(0, -15, 0))
    m.block('Wood', -.5, 0, -.35, 1., .34, .5, .01)
    for x in (-1.7, -.9, .3, 1.2, 1.8):
        m.vine(x, 2.4, -1.45, m.dice.uniform(.3, .8))


@module('terrasse', 4., 2.8, 3., ground=True)
def roof_bar(m):
    for side in SIDES:
        m.lathe('White', (side * 1.1, 0, 0), [(.3, 0), (.3, .07), (.04, .1), (.035, 2.1)], 10)
        rim = 8
        for i in range(rim):
            a, b = 2 * math.pi * i / rim, 2 * math.pi * (i + 1) / rim
            c = (side * 1.1, 2.5, 0)
            p, q = [(side * 1.1 + math.cos(t) * 1.1, 2.1, math.sin(t) * 1.1) for t in (a, b)]
            m.quad('Accent' if i % 2 else 'White', [p, q, c], (0, 1, 0))
            m.quad('Accent' if i % 2 else 'White', [p, q, (c[0], c[1] - .03, c[2])], (0, -1, 0))
            m.quad('Accent' if i % 2 else 'White', [p, q, (q[0], 1.95, q[2]), (p[0], 1.95, p[2])], (math.cos((a + b) / 2), 0, math.sin((a + b) / 2)))
        for z in (-.75, .75):
            # Deux chaises longues par parasol.
            with m.at(side * 1.1, 0, z):
                m.block('LightWood', 0, .24, 0, 1.3, .05, .5, .01)
                m.block('Curtain', -.14, .29, 0, 1., .07, .46, .02)
                m.box('Curtain', (.52, .46, 0), (.5, .07, .46), .02, turn=(0, 0, 45))
                for x in (-.55, .4):
                    m.block('LightWood', x, 0, 0, .05, .25, .44)


@module('jardin_toit', 4., 1.6, 1.2, ground=True)
def roof_garden(m):
    for i in range(3):
        m.planter(-1.35 + i * 1.35, 0, 0, 1.15, 'Wood', .45, .7)
        m.leaves(-1.35 + i * 1.35, .5, .05, 9, .8, .45, 'Leaf' if i % 2 else 'LeafLight', .07, 1.)


@module('climatiseurs', 2.4, 1.1, ground=True)
def coolers(m):
    for side in SIDES:
        m.block('White', side * .62, .12, 0, 1.05, .85, .75, .02)
        m.block('Dark', side * .62, 0, 0, .9, .12, .6)
        m.lathe('Dark', (side * .62, .55, -.39), [(.33, 0), (.33, .02)], 16, 'z')
        for r in (.3, .2, .1):
            m.ring('Steel', side * .62, .55, -.4, r, .025, .02, 14)
        for k in range(3):
            m.box('Steel', (side * .62, .55, -.4), (.62, .02, .015), turn=(0, 0, k * 60))


@module('antennes', 1.4, 2.6, ground=True)
def aerials(m):
    m.lathe('Steel', (0, 0, 0), [(.04, 0), (.03, 2.4)], 6)
    for i in range(5):
        m.block('Steel', 0, 1.7 + i * .15, 0, .9 - i * .12, .02, .02)
    m.lathe('Steel', (.4, 0, 0), [(.035, 0), (.035, .8)], 6)
    with m.at(.4, .95, 0, 25):
        m.lathe('White', (0, 0, -.1), [(.42, -.12), (.34, -.02), (.2, .05), (.02, .08)], 16, 'z')
        m.beam('Steel', (0, -.3, -.15), (0, 0, -.45), .02, .02)


@module('piscine', 6., 1.1, 4., ground=True)
def pool(m):
    m.block('White', 0, 0, 0, 5.8, .34, 3.4, .03)
    m.block('Mint', 0, .34, 0, 5.1, .01, 2.7)
    m.block('Water', 0, .345, 0, 5., .02, 2.6)
    for side in SIDES:
        m.lathe('Steel', (-2.2, .34, side * .22), [(.03, 0), (.03, .75)], 7)
        m.lathe('Steel', (-2.75, .34, side * .22), [(.03, 0), (.03, .6)], 7)
        m.beam('Steel', (-2.2, 1.08, side * .22), (-2.75, .94, side * .22), .05, .05)
    for i in range(3):
        m.block('White', -2.42, .2 + i * .1, 0, .1, .03, .44)
    m.lathe('Accent', (1.2, .36, .5), [(.34, 0), (.4, .05), (.34, .11), (.2, .09), (.2, .02)], 14)
    m.leaves(2.6, .34, 1.4, 9, .9, .4, 'Leaf', .08, .9)
    m.leaves(-2.6, .34, 1.4, 9, .9, .4, 'LeafLight', .08, .9)


@module('cheminee', 1., 2.2, ground=True)
def stack(m):
    m.lathe('Steel', (0, 0, 0), [(.3, 0), (.26, .1), (.26, 1.6), (.38, 1.65), (.38, 1.75), (.1, 2.05)], 14)
    m.lathe('Steel', (.6, 0, 0), [(.18, 0), (.18, .8), (.26, .85), (.02, 1.05)], 12)
