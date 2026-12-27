"""Immeubles, maisons et lieux connus. La façade regarde -z ; les enseignes sont posées par le jeu."""
import math
import random

from atelier import Model

CLOTHES = ['Red', 'Yellow', 'Blue', 'White', 'Green', 'Orange', 'Purple', 'SkyBlue', 'Pink']


# ---------------------------------------------------------------- Détails communs

def window(m, x, y, z, w, h, frame='White', bars=False, sill=True, split=True):
    m.block('Glass', x, y, z - .01, w, h, .06)
    for side in (-1, 1):
        m.block(frame, x + side * w / 2, y - .05, z - .03, .09, h + .1, .12)
        m.block(frame, x, y + (h / 2 + side * h / 2) - .045, z - .03, w, .09, .12)
    if split:
        m.block(frame, x, y, z - .03, .05, h, .08)
    if sill:
        m.block('Concrete', x, y - .16, z - .08, w + .28, .1, .24, .02)
    if bars:
        for i in range(1, 6):
            m.block('Black', x - w / 2 + w * i / 6, y, z - .1, .025, h, .025)
        for k in (.3, .7):
            m.block('Black', x, y + h * k, z - .1, w, .025, .025)


def door(m, x, y, z, w, h, paint, frame='White'):
    m.block(paint, x, y, z - .01, w, h, .08)
    for i in range(2):
        for side in (-1, 1):
            m.block(paint, x + side * w * .23, y + .15 + i * h * .47, z - .05, w * .34, h * .38, .05, .015)
    for side in (-1, 1):
        m.block(frame, x + side * (w / 2 + .05), y, z - .04, .1, h + .1, .14)
    m.block(frame, x, y + h, z - .04, w + .2, .1, .14)
    m.box('Chrome', (x + w * .38, y + h * .46, z - .08), (.05, .12, .06))


def shutter(m, x, y, z, w, h, paint, opened=False):
    """Rideau de boutique, à lames."""
    if opened:
        m.block('Void', x, y, z + .02, w, h, .05)
        m.block('Wood', x, y, z - .02, w * .9, h * .38, .12, .02)
        for i in range(9):
            m.box(CLOTHES[i * 4 % 9], (x - w * .38 + i * w * .095, y + h * .45, z - .02), (w * .07, h * .1, .1))
            m.box(CLOTHES[i * 5 % 9], (x - w * .38 + i * w * .095, y + h * .68, z - .01), (w * .07, h * .12, .06))
        m.block(paint, x, y + h - .3, z - .06, w, .3, .16)
    else:
        m.block(paint, x, y, z, w, h, .06)
        for i in range(int(h / .16)):
            m.beam(paint, (x - w / 2 + .05, y + .1 + i * .16, z - .045), (x + w / 2 - .05, y + .1 + i * .16, z - .045), .035, .05)
    for side in (-1, 1):
        m.block('DarkGrey', x + side * (w / 2 + .05), y, z - .03, .1, h + .1, .14)


def awning(m, x, y, z, w, depth, paint, other='White'):
    """Auvent de toile à rayures, avec lambrequin."""
    n = max(4, int(w / .45))
    for i in range(n):
        px, step = x - w / 2 + w * (i + .5) / n, w / n
        color = paint if i % 2 == 0 else other
        m.beam(color, (px, y, z), (px, y - depth * .35, z - depth), step, .04)
        m.box(color, (px, y - depth * .35 - .1, z - depth), (step, .22, .03))


def railing(m, x0, x1, y, z, paint='White', height=.95, step=.24):
    m.beam(paint, (x0, y + height, z), (x1, y + height, z), .1, .08)
    m.beam(paint, (x0, y + .12, z), (x1, y + .12, z), .06, .05)
    n = int((x1 - x0) / step)
    for i in range(n + 1):
        m.block(paint, x0 + (x1 - x0) * i / n, y + .1, z, .045, height - .1, .045)


def cooler(m, x, y, z):
    m.block('White', x, y, z - .18, .8, .55, .36, .04, 2)
    m.lathe('Grey', (x - .14, y + .28, z - .37), [(.2, 0), (.2, .02), (.04, .03)], 12, 'z')
    m.block('Rust', x, y - .06, z - .18, .7, .06, .4)
    m.beam('DarkGrey', (x + .3, y, z - .1), (x + .3, y - .9, z - .03), .035, .035)


def tank(m, x, y, z):
    m.lathe('Black', (x, y + .35, z), [(.6, 0), (.63, .1), (.6, .5), (.63, .55), (.6, .95), (.45, 1.15), (.16, 1.22), (.16, 1.3)], 16)
    for a in range(4):
        m.block('Rust', x + (-1) ** a * .4, y, z + (-1) ** (a // 2) * .4, .08, .36, .08)


def dish(m, x, y, z, yaw=20):
    with m.at(x, y, z, yaw):
        m.block('Grey', 0, 0, 0, .06, .7, .06)
        m.lathe('White', (0, .85, -.1), [(.08, .1), (.3, .05), (.46, -.06), (.44, -.07), (.28, .02), (.05, .06)], 14, 'z')
        m.beam('Grey', (0, .8, 0), (0, .85, -.45), .03, .03)


def laundry(m, x, y, z, width, seed):
    r = random.Random(seed)
    m.beam('Cloth', (x - width / 2, y, z), (x + width / 2, y, z), .015, .015)
    at = x - width / 2 + .12
    while at < x + width / 2 - .3:
        w, h = r.uniform(.28, .5), r.uniform(.45, .8)
        m.box(r.choice(CLOTHES), (at + w / 2, y - h / 2, z), (w, h, .03), .012)
        at += w + r.uniform(.03, .14)


def sheets(m, x0, x1, start, end, seed=0, pitch=1., overhang=.05):
    """Plaques de tôle côte à côte ; start et end = (y, z) du faîtage et de l'égout."""
    n = max(1, round((x1 - x0) / pitch))
    for i in range(n):
        x, w = x0 + (x1 - x0) * (i + .5) / n, (x1 - x0) / n
        lift = .012 * (i % 2)
        m.beam('Rust' if (i * 7 + seed * 3) % 5 == 0 else 'Tin', (x, start[0] + lift, start[1]), (x, end[0] + lift, end[1]), w + overhang, .045)


def parapet(m, paint, x, y, z, sx, sz, h=.5, t=.2):
    for side in (-1, 1):
        m.block(paint, x, y, z + side * (sz / 2 - t / 2), sx, h, t, .04)
        m.block(paint, x + side * (sx / 2 - t / 2), y, z, t, h, sz - 2 * t, .04)


def arch(m, paint, x, z, w, h, depth=.08, y=0., rim=None):
    if rim:
        m.front(rim, m.arch(w + .3, h + .2, x=x, y=y), z - .03, z + .05)
        z -= .05
    m.front(paint, m.arch(w, h, x=x, y=y), z - depth, z)


def flag(m, x, z, h, side):
    m.column('Grey', x, 0, z, .07, .04, h, 8)
    for i, paint in enumerate(('Orange', 'White', 'Green')):
        a, b = x + side * (.05 + i * .65), x + side * (.7 + i * .65)
        wave = lambda k: math.sin(k * 1.7) * .1
        m.panel(paint, [(a, h - 1.4, z + wave(i)), (a, h - .1, z + wave(i)), (b, h - .15, z + wave(i + 1)), (b, h - 1.45, z + wave(i + 1))], .03)


# ---------------------------------------------------------------- Le quartier

def balconies(name, wall, trim, floors, seed):
    m, r = Model(name, 1024), random.Random(seed)
    top = 3.4 + floors * 2.9
    m.block(wall, 0, 0, .6, 11.6, top, 6.8, .08)
    for x in (-5.72, 5.72):
        m.block(trim, x, 0, -2.72, .3, top, .36, .05)
    m.block('Stone', 0, 3.02, -2.86, 11.6, .22, .2)
    for i in range(4):
        x = -4.3 + i * 2.87
        shutter(m, x, .08, -2.82, 2.2, 2.35, r.choice(['Blue', 'Green', 'DeepOrange', 'Teal', 'Red', 'Yellow']), i == seed % 4 or i == (seed + 2) % 4)
        awning(m, x, 2.95, -2.84, 2.5, 1.05, r.choice(['Red', 'Blue', 'Green', 'Orange', 'Yellow', 'Teal']))
        m.block('Concrete', x, 0, -3.05, 2.5, .1, .5)
    for floor in range(floors):
        y = 3.2 + floor * 2.9
        m.block('Concrete', 0, y, -3.3, 11.7, .18, 1.25, .04)
        if (floor + seed) % 2:
            railing(m, -5.75, 5.75, y + .16, -3.84, trim)
        else:
            m.block(trim, 0, y + .18, -3.86, 11.7, .8, .13, .03)
            m.block('White', 0, y + .96, -3.86, 11.8, .09, .2, .02)
            for i in range(9):
                m.box('Void', (-5.2 + i * 1.3, y + .58, -3.92), (.5, .16, .04))
        for x in (-5.72, 0, 5.72):
            m.block(wall, x, y + .18, -3.72, .2, 2.72, .2, .03)
        for i in range(4):
            x = -4.3 + i * 2.87
            door(m, x - .55, y + .18, -2.82, .85, 2.05, r.choice(['DarkWood', 'Wood', 'DarkGreen', 'Navy']))
            window(m, x + .65, y + 1.05, -2.82, .95, 1.1, 'White', r.random() < .5)
            if r.random() < .35:
                cooler(m, x + .65, y + 2.28, -2.82)
        for i in range(2):
            laundry(m, r.uniform(-4.2, 4.2), y + 2.35, -3.62, r.uniform(1.8, 2.8), seed * 10 + floor * 3 + i)
        for i in range(2):
            x = r.uniform(-5, 5)
            m.lathe('DeepOrange', (x, y + .18, -3.6), [(.13, 0), (.19, .28), (.17, .28)], 10)
            m.blob('Leaf2', (x, y + .62, -3.6), .27, 1., .4, i + seed, 1)
        for side in (-1, 1):
            with m.at(side * 5.8, 0, .6, -90 * side):
                for i in range(3):
                    window(m, -2.1 + i * 2.1, y + .95, 0, .9, 1.1, 'White', False)
                if floor:
                    cooler(m, .95, y + .3, 0)
    m.block(trim, 0, top, -.02, 11.9, .22, 8.3, .05)
    parapet(m, wall, 0, top + .2, .6, 11.6, 6.8, .55)
    tank(m, 3.6, top + .2, 1.6)
    dish(m, -3.4, top + .2, -.4, 30)
    dish(m, -.6, top + .2, .8, -15)
    laundry(m, .4, top + 1.7, 2.4, 3.2, seed + 50)
    for x in (-1.3, 2.1):
        m.block('Rust', x, top + .2, 2.4, .06, 1.6, .06)
    m.beam('Black', (5.5, 3, -2.95), (5.5, top, -2.95), .06, .06)
    m.save()


def courtyard(name, wall, paint, seed):
    m, r = Model(name, 1024), random.Random(seed)
    m.block(wall, 0, 0, .7, 9.6, 2.55, 5.2, .06)
    m.block('Concrete', 0, 0, .7, 9.75, .32, 5.35, .05)
    for side in (-1, 1):
        # Pignons.
        m.prism(wall, [(-1.9, 2.5), (.7, 3.22), (3.3, 2.5)], side * 4.8 - .1, side * 4.8 + .1)
    sheets(m, -5.05, 5.05, (3.36, .7), (2.42, -3.05), seed)
    sheets(m, -5.05, 5.05, (3.36, .7), (2.5, 3.65), seed + 1)
    m.beam('Rust', (-5.05, 3.4, .7), (5.05, 3.4, .7), .35, .06)
    for i in range(4):
        m.box(r.choice(['Tire', 'Concrete', 'Stone']), (r.uniform(-4.5, 4.5), 3.02, r.uniform(-1.4, -.4)), (.32, .14, .24), .03, 1, (r.uniform(0, 90), -14, 0))
    m.beam('DarkWood', (-4.9, 2.42, -2.85), (4.9, 2.42, -2.85), .1, .14)
    for x in (-4.7, -1.6, 1.6, 4.7):
        m.block('DarkWood', x, 0, -2.85, .13, 2.4, .13)
    m.block('Concrete', 0, 0, -2.4, 9.75, .12, 1.2, .03)
    for x in (-2.9, 2.9):
        door(m, x, .12, -1.9, .95, 2.05, paint, 'Wood')
        # Rideau de porte à demi tiré.
        m.box(r.choice(CLOTHES), (x + .18, 1.2, -2.03), (.45, 1.75, .04), .015)
        window(m, x + (1.55 if x < 0 else -1.55), 1.05, -1.9, 1., .9, paint, True)
    # Vie de la cour : bassines, bidons, mortier, foyer.
    for i, (color, x) in enumerate((('Blue', -4.2), ('Red', -3.75), ('Yellow', 4.1))):
        m.lathe(color, (x, .12, -2.35 - i % 2 * .15), [(.2, 0), (.28, .22), (.25, .22), (.18, .04)], 12)
    m.block('Yellow', .2, .12, -2.2, .28, .45, .2, .05, 2)
    m.block('Yellow', .55, .12, -2.25, .28, .45, .2, .05, 2)
    m.lathe('Wood', (-.5, .12, -2.2), [(.2, 0), (.13, .12), (.22, .5), (.17, .5), (.12, .2)], 12)
    m.beam('DarkWood', (-.5, .3, -2.2), (-.35, 1.3, -2.1), .06, .06)
    for side in (-1, 1):
        with m.at(side * 4.8, 0, .7, -90 * side):
            window(m, 0, 1.1, 0, .9, .85, paint, True)
    dish(m, 3.9, 2.95, -.5, 25)
    m.save()


# ---------------------------------------------------------------- Lieux connus

def mall(name, accent, second):
    m = Model(name, 1024, 35, .6)
    m.block('White', 0, 0, .6, 28, 8.6, 12.8, .1)
    m.block(accent, 0, 8.45, .6, 28.3, .75, 13.1, .08)
    parapet(m, accent, 0, 9.1, .6, 28.2, 13, .5, .25)
    m.block('Concrete', 0, 0, -6.2, 28, .18, 1.5, .04)
    # Hall vitré à structure fine, coiffé d'un volume coloré.
    m.block('LightGlass', 0, .18, -5.4, 9, 8.9, 2.55)
    for i in range(7):
        m.block('White', -4.5 + i * 1.5, 0, -6.72, .13, 9, .12)
    for k in range(6):
        m.block('White', 0, 1.5 * k + 1.4, -6.72, 9, .1, .1)
    for side in (-1, 1):
        for z in (-6, -5, -4.4):
            m.block('White', side * 4.52, 0, z, .1, 9, .1)
    m.block(accent, 0, 9, -5.4, 9.8, 2.1, 2.85, .12, 2)
    m.block('White', 0, 8.95, -5.4, 10, .14, 3.0, .03)
    # Portes coulissantes et marquise.
    m.block('Void', 0, .18, -6.76, 3.1, 2.3, .08)
    for x in (-1.15, 0, 1.15):
        m.block('Glass', x, .2, -6.8, .95, 2.2, .04)
    m.block(accent, 0, 2.62, -6.42, 5.4, .22, 1.1, .05)
    for x in (-2.4, 2.4):
        m.beam('Chrome', (x, 2.8, -6.85), (x, 4.1, -6.72), .05, .05)
    for side in (-1, 1):
        # Vitrines avec mannequins et marchandises.
        m.block('Glass', side * 9.3, .35, -5.84, 8.4, 2.65, .08)
        for i in range(5):
            m.block('White', side * (5.1 + i * 2.1), .25, -5.9, .12, 2.85, .12)
        m.block('DarkGrey', side * 9.3, .18, -5.88, 8.5, .2, .16)
        awning(m, side * 9.3, 3.6, -5.85, 8.7, .85, accent)
        for i, x in enumerate((6.8, 11.8)):
            color = (second, accent)[i]
            m.block('Grey', side * x, 4.45, -5.86, 2.9, 3.5, .1, .03)
            m.block(color, side * x, 4.6, -5.92, 2.6, 3.2, .06)
            m.lathe('White', (side * x, 6.4, -5.96), [(.8, 0), (.8, -.03)], 18, 'z')
            m.lathe(('Yellow', 'SkyBlue')[i], (side * x, 6.4, -6.0), [(.5, 0), (.5, -.03)], 18, 'z')
            m.block('White', side * x, 4.9, -5.96, 1.9, .28, .03)
        m.block(accent, side * 9.3, 4.6, -5.86, 1.4, 3.2, .08)
        # Bacs plantés et potelets.
        for x in (5.3, 13.2):
            m.block('Stone', side * x, 0, -6.55, .95, .5, .6, .06)
            m.blob('Leaf2', (side * x, .75, -6.55), .48, .8, .4, x, 1)
        with m.at(side * 14, 0, .6, -90 * side):
            for i in range(4):
                m.block(('Stone', accent)[i % 2], -4.5 + i * 3, 4.6, -.02, 2.2, 2.8, .1, .03)
            m.block('Grey', 3.8, 0, -.03, 2.4, 2.6, .1)
    for x, z in ((-9, 3), (-3, 4), (7, 3), (3, 1)):
        m.block('Grey', x, 9.2, z, 2.2, 1.15, 1.8, .06)
        m.lathe('DarkGrey', (x, 10.35, z), [(.6, 0), (.6, .1), (.1, .1)], 14)
    m.save()


def market_hall(name, band, wall):
    m, r = Model(name, 1024, 35, 1.), random.Random(3)
    m.block(wall, 0, 0, .4, 21, 10, 10.8, .05)
    for floor in range(3):
        y = floor * 3.3
        m.block(band, 0, y + 2.75, 0, 22, .85, 12, .07)
        m.block('Concrete', 0, y + 2.62, 0, 21.8, .14, 11.8)
        for i in range(7):
            x = -10.4 + i * 3.47
            m.block('Concrete', x, y, -5.6, .42, 2.7, .42, .05)
            if i == 6:
                continue
            if floor == 0:
                shutter(m, x + 1.73, 0, -5.02, 2.6, 2.4, r.choice(['Blue', 'Green', 'Red', 'Teal', 'Orange']), i in (1, 4) or r.random() < .3)
            else:
                # Claustras et garde-corps des étages ouverts.
                m.block('Void', x + 1.73, y + .2, -5.02, 2.9, 2.35, .06)
                for k in range(8):
                    m.block(wall, x + .5 + k * .35, y + 1.1, -5.1, .1, 1.45, .12)
                m.block(wall, x + 1.73, y + 1.75, -5.12, 2.8, .09, .1)
                m.block(band, x + 1.73, y + .3, -5.12, 2.9, .75, .1, .02)
                if r.random() < .5:
                    m.box(r.choice(CLOTHES), (x + r.uniform(1, 2.4), y + .8, -5.25), (.9, .9, .04), .01)
        for side in (-1, 1):
            with m.at(side * 10.5, 0, .4, -90 * side):
                for i in range(4):
                    window(m, -4 + i * 2.7, y + .8, 0, 1.5, 1.4, wall, False)
    parapet(m, band, 0, 9.9, 0, 22, 12, .8, .3)
    for x, z in ((-7, 2), (6, 3)):
        tank(m, x, 9.95, z)
    # Grand panneau et brise-soleil d'angle.
    m.block('White', 0, 4.9, -5.95, 11.6, 3.05, .14, .03)
    for side in (-1, 1):
        for i in range(5):
            m.block(band, side * (6.6 + i * .5), 3.7, -5.98, .14, 2.7, .3, .02)
    m.save()


def minaret(m, x, z, wall, roof, height):
    shaft = height * .78
    m.block(wall, x, 0, z, 2.1, shaft, 2.1, .06)
    m.block('Stone', x, 0, z, 2.5, 1.1, 2.5, .08)
    for yaw in range(0, 360, 90):
        with m.at(x, 0, z, yaw):
            for k in range(3):
                arch(m, 'DarkGrey' if k == 2 else 'Cream', 0, -1.06, .8, 3., .05, 2. + k * 4.6, 'Cream')
            for k in range(3):
                m.block(roof, 0, 5.7 + k * 4.6, -1.08, 2.14, .22, .08)
            for k in range(7):
                m.block('Cream', -1.17 + k * .39, shaft + .42, -1.32, .14, .75, .08)
            m.block('Cream', 0, shaft + 1.1, -1.32, 2.75, .1, .14)
    m.lathe('Cream', (x, shaft - .6, z), [(1.1, 0), (1.5, .5), (1.65, .62), (1.65, .95)], 8)
    m.block('Cream', x, shaft + .2, z, 2.8, .22, 2.8, .04)
    m.column(wall, x, shaft + .4, z, .75, .72, height * .1, 12)
    for i in range(6):
        a = i * math.pi / 3
        m.box('DarkGrey', (x + math.cos(a) * .72, shaft + .4 + height * .055, z + math.sin(a) * .72), (.22, 1.3, .22))
    m.lathe('Cream', (x, shaft + .4 + height * .1, z), [(.8, 0), (1.1, .15), (1.1, .3)], 16)
    m.dome(roof, x, shaft + .7 + height * .1, z, .85, 1.45, 16, .18)
    m.lathe('Yellow', (x, shaft + 2.1 + height * .1, z), [(.05, 0), (.05, .3), (.16, .4), (.05, .55), (.02, 1.1)], 8)


def battlements(m, paint, sx, sz, y, z):
    for side in (-1, 1):
        for i in range(int(sx / .95)):
            m.block(paint, -sx / 2 + .55 + i * (sx - 1.1) / (int(sx / .95) - 1), y, z + side * (sz / 2 - .12), .5, .6, .24, .05)
        for i in range(int(sz / .95)):
            m.block(paint, side * (sx / 2 - .12), y, z - sz / 2 + .55 + i * (sz - 1.1) / (int(sz / .95) - 1), .24, .6, .5, .05)


def mosque():
    m = Model('mosquee', 1024, 40, .7)
    m.block('Stone', 0, 0, .8, 15, .45, 13, .06)
    m.block('Beige', 0, .3, 1, 14, 6.2, 11.6, .08)
    m.block('Cream', 0, 6.15, 1, 14.3, .35, 11.9, .05)
    battlements(m, 'Cream', 14, 11.6, 6.45, 1)
    m.block('Beige', 0, 6.5, 1, 9, 2.2, 8.5, .06)
    battlements(m, 'Cream', 9, 8.5, 8.7, 1)
    m.lathe('Cream', (0, 8.7, 1), [(3.9, 0), (3.9, .2), (3.6, .3), (3.6, 1.1), (3.85, 1.2), (3.85, 1.35)], 28)
    for i in range(16):
        a = i * math.pi / 8
        m.box('Glass', (math.cos(a) * 3.58, 9.42, 1 + math.sin(a) * 3.58), (.42, .5, .42), 0, 1, (-math.degrees(a), 0, 0))
    m.dome('Blue', 0, 10, 1, 3.65, 3.7, 32, .06)
    for i in range(16):
        a = i * math.pi / 8
        rib = [(math.cos(a) * 3.67 * math.cos(b) * (1 + .06 * math.sin(2 * b)), 10 + 3.72 * math.sin(b), 1 + math.sin(a) * 3.67 * math.cos(b) * (1 + .06 * math.sin(2 * b))) for b in (math.pi / 2 * k / 6 for k in range(7))]
        for p, q in zip(rib, rib[1:]):
            m.beam('SkyBlue', p, q, .07, .05)
    m.lathe('Yellow', (0, 13.6, 1), [(.1, 0), (.1, .3), (.3, .5), (.1, .75), (.18, .95), (.03, 1.2), (.02, 1.9)], 10)
    for x in (-5.4, 5.4):
        m.lathe('Cream', (x, 6.5, -3.4), [(.8, 0), (.8, .5)], 14)
        m.dome('Blue', x, 7, -3.4, .8, .95, 14, .12)
    # Porche bleu à trois retraits.
    m.block('Blue', 0, .3, -5.2, 5.2, 5.6, 1.1, .05)
    m.block('Cream', 0, 5.85, -5.2, 5.5, .3, 1.3, .05)
    for w, h, z, paint in ((3.9, 5., -5.78, 'Cream'), (3.3, 4.4, -5.85, 'SkyBlue'), (2.7, 3.9, -5.92, 'Cream')):
        m.front(paint, m.arch(w, h, x=0, y=.3), z, z + .1)
    m.front('DarkWood', m.arch(2.1, 3.4, x=0, y=.3), -5.98, -5.9)
    m.block('Yellow', 0, .3, -6., .06, 2.6, .05)
    for x in (-.6, .6):
        for k in range(3):
            m.block('Wood', x, .6 + k * .8, -6., .6, .55, .05, .015)
    for i in range(3):
        m.block('Stone', 0, 0, -6. - i * .28, 5 + i * .3, .33 - i * .1, .6)
    for x in (-5.6, -3.7, 3.7, 5.6):
        arch(m, 'Glass', x, -4.8, .95, 3.7, .06, .9, 'Cream')
        m.block('Cream', x, .9, -4.92, .07, 3.3, .05)
        for k in range(4):
            m.block('Cream', x, 1.5 + k * .65, -4.92, .95, .05, .05)
    for side in (-1, 1):
        with m.at(side * 7, 0, 1, -90 * side):
            for i in range(5):
                arch(m, 'Glass', -4.4 + i * 2.2, 0, .95, 3.7, .06, .9, 'Cream')
    minaret(m, -6.6, 5.4, 'Beige', 'Blue', 22)
    m.save()


def square_mosque():
    m = Model('mosquee_carree', 1024, 40, .8)
    m.block('Cream', 0, 0, 1, 15, 6, 11.6, .06)
    # Tuiles vertes : rangs successifs.
    for side in (-1, 1):
        for i in range(7):
            t0, t1 = i / 7, (i + 1.15) / 7
            m.beam('DarkGreen', (-7.8, 7.9 - 1.9 * t0, 1 + side * 6 * t0), (7.8, 7.9 - 1.9 * t0, 1 + side * 6 * t0), .3, .12)
        m.panel('Green', [(-7.8, 6., 1 + side * 6.05), (-7.8, 7.9, 1), (7.8, 7.9, 1), (7.8, 6., 1 + side * 6.05)][::-side], .1)
        m.prism('Cream', [(-4.6, 6), (1, 7.8), (6.6, 6)], side * 7.4 - .1, side * 7.4 + .1)
    for i in range(24):
        m.beam('DarkGreen', (-7.5 + i * .65, 5.95, -5.25), (-7.5 + i * .65, 6.25, -4.7), .3, .12)
    m.block('Wood', 0, 5.55, -4.95, 15.2, .28, .3)
    # Portail sculpté.
    m.block('Stone', 0, 0, -5.2, 5.2, 6.7, 1, .06)
    m.block('DarkGreen', 0, 6.7, -5.2, 5.7, .35, 1.4, .06)
    for w, h, z, paint in ((4., 5.7, -5.75, 'Ochre'), (3.6, 5.3, -5.81, 'DarkGreen'), (3.1, 4.8, -5.87, 'Cream')):
        m.front(paint, m.arch(w, h, x=0, spring=.6), z, z + .1)
    m.front('Bronze', m.arch(2.4, 4.1, x=0, spring=.6), -5.93, -5.85)
    for x in (-.55, .55):
        for k in range(4):
            m.lathe('Yellow', (x, .7 + k * .75, -5.94), [(.09, 0), (.05, -.03)], 8, 'z')
    for x in (-6, -4, 4, 6):
        arch(m, 'Bronze', x, -4.8, 1.2, 3.7, .06, 0, 'Ochre')
        for k in range(5):
            m.block('Cream', x - .4 + k * .2, .1, -4.92, .04, 2.6, .04)
    for side in (-1, 1):
        with m.at(side * 7.5, 0, 1, -90 * side):
            for i in range(4):
                arch(m, 'Glass', -3.9 + i * 2.6, 0, .9, 2.6, .06, 1.8, 'Ochre')
    # Minaret carré à la marocaine : réseau de losanges et frise verte.
    x, z = 5.4, 4.6
    m.block('Cream', x, 0, z, 4, 19, 4, .08)
    for yaw in range(0, 360, 90):
        with m.at(x, 0, z, yaw):
            for k in range(3):
                y = 3.4 + k * 5.1
                m.block('Ochre', 0, y, -2.03, 3., 4., .08, .03)
                m.block('Cream', 0, y + .15, -2.06, 2.7, 3.7, .08)
                for i in range(5):
                    for j in range(6):
                        m.box('Ochre' if k < 2 else 'DarkGreen', (-1.05 + i * .525, y + .55 + j * .58, -2.1), (.32, .32, .05), 0, 1, (0, 0, 45))
                arch(m, 'Void', 0, -2.12, .8, 1.9, .05, y + .8, 'Cream')
            m.block('DarkGreen', 0, 17.9, -2.04, 3.9, .8, .1)
            for i in range(6):
                m.block('Cream', -1.65 + i * .66, 19.4, -2.05, .38, .6, .22, .04)
    m.block('DarkGreen', x, 18.95, z, 4.4, .45, 4.4, .06)
    m.block('Cream', x, 19.4, z, 2.1, 3.6, 2.1, .06)
    for yaw in range(0, 360, 90):
        with m.at(x, 0, z, yaw):
            arch(m, 'DarkGreen', 0, -1.05, .9, 2.1, .05, 19.9, 'Ochre')
    m.lathe('DarkGreen', (x, 23., z), [(1.65, 0), (1.5, .12), (.05, 1.7)], 4)
    m.lathe('Yellow', (x, 24.5, z), [(.05, 0), (.2, .2), (.06, .42), (.14, .6), (.04, .75), (.02, 1.4)], 8)
    m.save()


def cathedral():
    m = Model('cathedrale', 1024, 30, .8)
    roof = lambda t: 6 + 13 * t ** 3
    wide = lambda t: 7 - 4.5 * t
    at = lambda t: 12.5 - 17 * t
    n = 14
    for i in range(n):
        a, b = i / n, (i + 1) / n
        points = [(at(t), y, 1 + s * wide(t)) for t in (a, b) for s in (-1, 1) for y in (0, roof(t))]
        m.mesh('Stone', points, [(0, 1, 5, 4), (2, 6, 7, 3)] + ([(0, 2, 3, 1)] if i == 0 else []) + ([(4, 5, 7, 6)] if i == n - 1 else []), recalc=False)
        # Toiture tendue, en léger débord.
        c = [(at(t), roof(t) + .1, 1 + s * (wide(t) + .3)) for t in (a, b) for s in (-1, 1)]
        m.panel('LightGlass' if i % 2 else 'SkyBlue', [c[0], c[1], c[3], c[2]], .14)
        for s in (-1, 1):
            m.beam('White', c[0] if s < 0 else c[1], c[2] if s < 0 else c[3], .28, .3)
            if i % 2 == 0:
                m.beam('Concrete', (at(a), 0, 1 + s * (wide(a) + .12)), (at(a), roof(a), 1 + s * (wide(a) + .12)), .26, .3)
    # Vitrail en vague : panneaux de couleurs vives dans une résille.
    side = lambda x: 1 - wide((12.5 - x) / 17) - .08
    colors = ['Red', 'Yellow', 'Blue', 'Green', 'Orange', 'SkyBlue', 'Purple', 'Lemon']
    for i in range(16):
        x0, x1 = 2.6 + i * .56, 2.6 + (i + 1) * .56
        crest = lambda x: 2.9 + 1.2 * math.sin((x - 2.6) * .55)
        for k in range(4):
            y0, y1 = .7 + (crest(x0) - .7) * k / 4, .7 + (crest(x0) - .7) * (k + 1) / 4
            z0, z1 = side(x0), side(x1)
            m.panel(colors[(i * 3 + k * 5) % 8], [(x0 + .04, y0 + .04, z0 - .05), (x0 + .04, y1 - .03, z0 - .05), (x1 - .04, y1 - .03, z1 - .05), (x1 - .04, y0 + .04, z1 - .05)], .04)
        m.beam('White', (x0, crest(x0) + .1, side(x0) - .1), (x1, crest(x1) + .1, side(x1) - .1), .16, .16)
    m.panel('Void', [(2.6, .65, side(2.6) - .02), (2.6, 2.8, side(2.6) - .02), (11.5, 2.5, side(11.5) - .02), (11.5, .65, side(11.5) - .02)], .02)
    # Entrée.
    m.block('Concrete', .6, 0, -5, 2.6, .2, 1.4, .04)
    m.block('White', .6, 2.75, -4.9, 2.6, .22, 1.3, .05)
    for x in (.2, 1.):
        door(m, x, .2, side(.6) - .12, .75, 2.4, 'DarkWood')
    # La croix aux bras ouverts.
    heart = (-10., 19., 1.)
    for z in (-2.6, 2.6):
        m.beam('White', (-11, 0, 1 + z), (-10, 20, 1 + z * .2), 2., 1.8, .3)
        m.block('Concrete', -11, 0, 1 + z, 2.8, .4, 2.6, .08)
    m.beam('White', heart, (-9.4, 29.5, 1), 1.7, 1.7, .28)
    m.beam('White', (-10.6, 20.4, -3.7), (-10.6, 20.4, 5.7), 1.2, 1.5, .25)
    for s in (-1, 1):
        m.beam('White', (-10.5, 20.6, 1 + s * 4.4), (-10.5, 18.5, 1 + s * 5.7), 1.2, 1.2, .25)
    for i in range(9):
        m.beam('DarkGrey', (-9.6, 21 + i * .75, 1 - .5 + i * .12), (-4.3, 18.9, -1.4 + i * .6), .09, .09)
    m.save()


def pyramid():
    m = Model('pyramide', 1024, 30, 1.)
    m.block('DarkGrey', 0, 0, 0, 23.6, 3, 23.6)
    floors = 9
    for yaw in range(0, 360, 90):
        with m.at(0, 0, 0, yaw):
            for i in range(8):
                m.block('Concrete', -11.2 + i * 3.2, 0, -12., .6, 3, .8, .05)
                if i < 7:
                    m.block('Glass', -9.6 + i * 3.2, .3, -11.83, 2.4, 2.4, .08)
    for i in range(floors):
        y, w = 3 + i * 2.6, 24.5 - i * 1.95
        m.block('Glass', 0, y, 0, w - 1.4, 2.6, w - 1.4)
        m.block('Concrete', 0, y, 0, w, .85, w, .07)
        m.block('Stone', 0, y + .85, 0, w + .1, .1, w + .1)
        for yaw in range(0, 360, 90):
            with m.at(0, 0, 0, yaw):
                # Lames brise-soleil de bronze, posées en biais.
                for k in range(3):
                    m.beam('Bronze', (-w / 2 + .4, y + 1.35 + k * .38, -w / 2 + .3), (w / 2 - .4, y + 1.35 + k * .38, -w / 2 + .3), .34, .06)
                for k in range(int(w / 2.2) + 1):
                    m.block('Copper', -w / 2 + .5 + k * (w - 1) / int(w / 2.2), y + .9, -w / 2 + .35, .1, 1.7, .4)
    top = 3 + floors * 2.6
    m.block('Concrete', 0, top, 0, 7.5, 3.4, 7.5, .12)
    m.block('Void', 0, top + 1., 0, 7.56, 1.1, 7.56)
    for i in range(9):
        for yaw in range(0, 360, 90):
            with m.at(0, 0, 0, yaw):
                m.block('Concrete', -3.4 + i * .85, top + .95, -3.8, .16, 1.2, .1)
    for yaw in range(0, 360, 90):
        with m.at(0, 0, 0, yaw):
            for i in (-1, 0, 1):
                m.beam('Stone', (i * 7, 0, -12.7), (i * 2.6, top + 1, -3.9), .7, 1., .08)
    m.block('Void', 0, 0, -12.35, 8, 2.9, .5)
    for i in range(6):
        m.block('Glass', -3.3 + i * 1.32, .1, -12.62, 1.2, 2.6, .06)
    m.block('Concrete', 0, 2.95, -12.55, 9.2, 1.7, .7, .06)
    m.beam('Grey', (1.5, top + 3.4, 1), (1.5, top + 5.2, 1), .12, .12)
    m.save()


def tower(name, glass, fin, base):
    m = Model(name, 1024, 30, .5)
    m.block(base, 0, 0, 0, 13, 4, 13, .1)
    for yaw in range(0, 360, 90):
        with m.at(0, 0, 0, yaw):
            for i in range(6):
                m.block('Glass', -5.2 + i * 2.08, .35, -6.48, 1.7, 2.9, .08)
                m.block(fin, -6.24 + i * 2.08, 0, -6.55, .22, 3.6, .25)
            m.block(fin, 6.24, 0, -6.55, .22, 3.6, .25)
            for i in range(9):
                m.block(fin, -5.6 + i * 1.4, 4, -5.85, .26, 41, .5, .04)
            for k in range(14):
                y = 4.9 + k * 2.8
                m.block(base, 0, y, -5.72, 11.4, .5, .12)
                m.block('DarkGrey', 0, y + 1.7, -5.72, 11.4, .07, .08)
    m.block(glass, 0, 4, 0, 11.4, 40, 11.4)
    m.block(fin, 0, 44, 0, 12.6, 1.1, 12.6, .12)
    m.block(base, 0, 45, 0, 7, 1.6, 7, .08)
    m.block('Void', 0, .1, -6.55, 3.6, 2.9, .1)
    m.block(fin, 0, 3.15, -7., 7.4, .25, 1.6, .06)
    m.lathe('Red', (2.4, 46.6, 2.4), [(.12, 0), (.05, 3.5)], 8)
    m.save()


def hotel():
    m = Model('hotel', 1024, 30, .5)
    m.block('Cream', 0, 0, .5, 34, 4.4, 13, .08)
    m.block('Glass', 0, .3, -6.03, 33, 3.3, .1)
    for i in range(17):
        m.block('White', -16 + i * 2, 0, -6.2, .32, 4.4, .45, .05)
    m.block('White', 0, 4.35, .3, 34.3, .55, 13.6, .08)
    m.block('DarkWood', 0, 3.2, -6.75, 9.4, .4, 1.3, .06)
    for x in (-4.3, 4.3):
        m.column('Copper', x, 0, -6.75, .16, .16, 3.2, 12)
    # La tour : résille blanche serrée, balcons d'angle.
    x, z = -8, 1.5
    m.block('Glass', x, 4.9, z, 9, 39, 9)
    for yaw in range(0, 360, 90):
        with m.at(x, 0, z, yaw):
            for i in range(7):
                m.block('White', -4.2 + i * 1.4, 4.9, -4.66, .62, 39.5, .42, .06)
            for k in range(14):
                m.block('White', 0, 6 + k * 2.75, -4.55, 9.1, .55, .2)
                m.block('Stone', 0, 6.55 + k * 2.75, -4.6, 9.1, .07, .26)
    m.block('White', x, 44.4, z, 10, 1.1, 10, .12)
    m.block('Cream', x, 45.4, z, 5, 2, 5, .08)
    m.block('Void', x, 45.9, z, 5.04, .8, 5.04)
    # La barre aux longs balcons.
    m.block('Glass', 8, 4.9, 2.5, 15, 19, 6)
    for i in range(7):
        y = 5.4 + i * 2.8
        m.block('White', 8, y, 2.5, 15.6, .24, 7.4, .04)
        m.block('White', 8, y + .24, -1.1, 15.6, .8, .12, .02)
        m.block('DarkWood', 8, y + 1.04, -1.1, 15.7, .08, .2)
        if i < 6:
            for k in range(8):
                m.block('Cream', .9 + k * 2.03, y + .24, -.6, .16, 2.56, 1.1)
            for k in (1, 3, 6):
                m.box('Cloth', (1.6 + k * 2.03, y + 1.4, -.52), (.5, 2.2, .05), .01)
    m.block('White', 8, 23.7, 2.5, 15.8, .7, 7.6, .08)
    for i in range(8):
        px = -15 + i * 4.3
        m.block('Stone', px, 0, -6.75, 1.3, .45, .5, .05)
        m.blob('Leaf2', (px, .7, -6.75), .42, .8, .4, i, 1)
    m.save()


def university():
    m = Model('universite', 1024, 35, 1.)
    for side in (-1, 1):
        x = side * 8.6
        m.block('Cream', x, 0, .6, 8.6, 8, 7, .06)
        for floor in range(3):
            y = floor * 2.6
            m.block('White', x, y + 2.15, .3, 9, .42, 7.9, .05)
            for i in range(5):
                m.block('Cream', x - 4.1 + i * 2.05, y, -3.3, .24, 2.2, .3, .03)
                if i == 4:
                    continue
                cx = x - 3.07 + i * 2.05
                m.block('Void', cx, y + .5, -2.94, 1.7, 1.5, .06)
                if i % 2:
                    window(m, cx, y + .7, -2.95, 1.5, 1.2, 'White', False)
                else:
                    # Claustra de béton en losanges.
                    for a in range(5):
                        for b in range(4):
                            m.box('Ochre', (cx - .66 + a * .33, y + .7 + b * .36, -3.02), (.2, .2, .1), 0, 1, (0, 0, 45))
                m.block('Cream', cx, y, -3.35, 1.8, .5, .1, .02)
        for z in (-1.5, 1, 3):
            with m.at(side * 12.9, 0, 0, -90 * side):
                for floor in range(3):
                    window(m, side * z, floor * 2.6 + .7, 0, 1.4, 1.2, 'White', False)
    m.block('Stone', 0, 0, .8, 9, 9.6, 6.4, .08)
    m.block('White', 0, 9.5, .8, 9.5, .35, 6.9, .05)
    m.block('Glass', 0, .3, -2.42, 6.2, 5.3, .1)
    for i in range(6):
        m.block('White', -3.1 + i * 1.24, .3, -2.5, .09, 5.3, .1)
    for k in range(3):
        m.block('White', 0, 1.9 + k * 1.6, -2.5, 6.2, .08, .1)
    door(m, -.45, .3, -2.52, .8, 2.3, 'Teal')
    door(m, .45, .3, -2.52, .8, 2.3, 'Teal')
    for i in range(4):
        m.lathe('White', (-3.6 + i * 2.4, .3, -3.9), [(.42, 0), (.42, .15), (.28, .3), (.25, 5.6), (.4, 5.9)], 14)
    m.block('White', 0, 6.2, -2.9, 9.6, .6, 2.9, .07)
    for i in range(3):
        m.block('Concrete', 0, 0, -4.1 - i * .15, 9.4 - i * .1, .3 - i * .1, .9)
    flag(m, 0, -4.2, 9, -1)
    m.save()


def town_hall():
    m = Model('mairie', 1024, 35, .9)
    m.block('Cream', 0, 0, .6, 21, 7, 7, .06)
    m.block('Stone', 0, 0, .6, 21.2, .7, 7.2, .05)
    m.block('White', 0, 3.3, .6, 21.15, .22, 7.15, .03)
    m.block('Orange', 0, 6.8, .4, 21.7, .5, 7.9, .07)
    parapet(m, 'Cream', 0, 7.3, .5, 21, 7.2, .55)
    for floor in range(2):
        for i in range(8):
            x = -9.2 + i * 2.63
            if abs(x) < 2.6 and floor == 0:
                continue
            window(m, x, 1. + floor * 3.1, -2.92, 1.4, 1.65, 'White', floor == 0)
            m.block('Orange', x, 2.78 + floor * 3.1, -3.05, 1.8, .12, .5, .02)
            if (i + floor) % 3 == 0:
                cooler(m, x + 1.3, .8 + floor * 3.1, -2.9)
    m.block('Void', 0, .4, -2.95, 3.4, 3., .06)
    for x in (-1.1, 0, 1.1):
        door(m, x, .4, -3., .95, 2.5, 'DarkWood')
    for i in range(4):
        m.lathe('White', (-2.7 + i * 1.8, .4, -3.9), [(.34, 0), (.34, .14), (.22, .25), (.19, 4.6), (.32, 4.85), (.32, 5.)], 14)
        m.block('Stone', 0, 0, -3.2 - i * .16, 6.9 - i * .1, .4 - i * .1, 2.1)
    m.block('White', 0, 5.4, -3.4, 6.7, 2.15, 1.7, .06)
    m.front('White', [(-3.5, 7.55), (0, 8.6), (3.5, 7.55)], -4.3, -2.6, .04)
    m.lathe('Orange', (0, 7.95, -4.33), [(.24, 0), (.24, -.05)], 14, 'z')
    for side in (-1, 1):
        with m.at(side * 10.5, 0, .6, -90 * side):
            for i in range(3):
                for floor in range(2):
                    window(m, -2.2 + i * 2.2, 1. + floor * 3.1, 0, 1.2, 1.6, 'White', False)
    flag(m, -7, -4, 8.5, 1)
    m.save()


def lighthouse():
    """Le phare carré de Port-Bouët : tour blanche en retrait, trois galeries, claustras et lanterne noire."""
    m = Model('phare', 1024, 35, 1.1)

    def gallery(y, w):
        m.block('White', 0, y - .28, 0, w, .28, w, .04)
        for yaw in range(0, 360, 90):
            with m.at(0, 0, 0, yaw):
                railing(m, -w / 2 + .05, w / 2 - .05, y, -w / 2 + .08, 'DarkGrey', 1.6, .9)

    def bays(y, w, height, screens):
        """Deux travées en creux par face, encadrées de piliers."""
        for yaw in range(0, 360, 90):
            with m.at(0, 0, 0, yaw):
                for x in (-w / 2 + .22, 0, w / 2 - .22):
                    m.block('White', x, y, -w / 2 - .06, .44, height - .02, .28)
                m.block('White', 0, y + height - .4, -w / 2 - .09, w - .06, .4, .28)
                for side in (-1, 1):
                    x = side * (w / 4 - .02)
                    for low in screens:
                        m.block('Void', x, y + low, -w / 2 - .01, w * .22, 1.35, .05)
                        for i in range(3):
                            m.block('White', x - w * .11 + w * .22 * i / 2, y + low, -w / 2 - .05, .07, 1.35, .06)
                        for i in range(3):
                            m.block('White', x, y + low + .1 + i * .55, -w / 2 - .05, w * .22, .07, .06)

    m.block('Stone', 0, 0, 0, 6.8, .3, 6.8, .05)
    m.block('White', 0, .2, 0, 6.2, 8.6, 6.2, .05)
    bays(.3, 6.2, 3.7, ())
    for yaw in range(0, 360, 90):
        with m.at(0, 0, 0, yaw):
            m.block('Glass', -1.55, 1.2, -3.12, 1.9, 1.2, .06)
            m.block('DarkGrey', -1.55, 1.75, -3.16, 1.9, .07, .06)
            if yaw:
                m.block('Glass', 1.55, 1.2, -3.12, 1.9, 1.2, .06)
    door(m, 1.5, .3, -3.12, 1.2, 2.2, 'DarkGrey')
    gallery(4.3, 7.9)
    bays(4.3, 6.2, 4.3, (1.,))
    for side in (-1, 1):
        m.block('DarkGrey', side * 1.5, 7., -3.75, 1.7, .12, 1.2, .03)
    gallery(8.8, 7.9)
    m.block('White', 0, 8.8, 0, 6., 3., 6., .05)
    gallery(11.9, 6.2)
    m.block('White', 0, 11.9, 0, 4.5, 8.8, 4.5, .05)
    bays(11.9, 4.5, 4.6, (.4,))
    bays(16.5, 4.5, 4.2, (1.9,))
    gallery(20.8, 4.8)
    m.lathe('DarkGrey', (0, 20.8, 0), [(1.15, 0), (1.15, .9)], 14)
    m.lathe('LightGlass', (0, 21.7, 0), [(1.02, 0), (1.02, 1.3)], 14)
    m.lathe('Lamp', (0, 21.8, 0), [(.4, 0), (.4, 1.)], 10)
    for i in range(12):
        a = i * math.pi / 6
        m.block('DarkGrey', math.cos(a) * 1.05, 21.7, math.sin(a) * 1.05, .06, 1.3, .06)
    m.lathe('DarkGrey', (0, 23., 0), [(1.3, 0), (1.3, .12), (.8, .6), (.2, .9), (.2, 1.1), (.03, 1.2), (.03, 2.6)], 16)
    m.save()


def palace():
    m = Model('palais', 1024, 35, 1.)
    m.block('Cream', 0, 0, 1.6, 22, 9.4, 7.4, .05)
    m.block('Stone', 0, 0, -.2, 24.2, .25, 11, .04)
    for floor in range(2):
        y = floor * 4.7
        m.block('White', 0, y + 4.38, -.2, 24.3, .36, 11 - floor * .4, .05)
        for i in range(11):
            x = -11.4 + i * 2.28
            m.lathe('White', (x, y + .1, -5.35), [(.26, 0), (.26, .2), (.17, .3), (.14, 3.6), (.26, 3.85), (.26, 4.3)], 10)
            if i == 10:
                continue
            # Arcs de la véranda, persiennes ouvrantes.
            for side in (-1, 1):
                m.beam('White', (x + 1.14 + side * 1.05, y + 3.55, -5.35), (x + 1.14 + side * .5, y + 4.3, -5.35), .1, .16)
            m.block('Void', x + 1.14, y + .3, -2.1, 1.1, 3., .06)
            for side in (-1, 1):
                m.block('Teal', x + 1.14 + side * .62, y + .3, -2.2, .56, 3., .07, .015)
                for k in range(9):
                    m.beam('DarkGreen', (x + .92 + side * .62, y + .55 + k * .31, -2.26), (x + 1.36 + side * .62, y + .55 + k * .31, -2.26), .04, .06)
            m.block('White', x + 1.14, y + 3.32, -2.16, 1.9, .16, .16, .02)
            if floor:
                railing(m, x + .2, x + 2.08, y + .1, -5.35, 'White', .9, .3)
    for side in (-1, 1):
        # Toit de tuiles en rangs, pignons.
        for i in range(10):
            t = i / 10
            m.beam('Tile' if i % 2 else 'Rust', (-12.4, 12.9 - 3.05 * t, .6 + side * 5.35 * t), (12.4, 12.9 - 3.05 * t, .6 + side * 5.35 * t), .72, .16)
        m.prism('Cream', [(-4.4, 9.7), (.6, 12.6), (5.6, 9.7)], side * 11.6 - .12, side * 11.6 + .12)
        with m.at(side * 11.72, 0, .6, -90 * side):
            m.lathe('White', (0, 10.9, 0), [(.6, 0), (.6, -.08)], 16, 'z')
            m.lathe('Glass', (0, 10.9, -.06), [(.42, 0), (.42, -.08)], 16, 'z')
    m.beam('Rust', (-12.4, 13., .6), (12.4, 13., .6), .4, .2)
    # Escalier à double volée.
    m.block('Stone', 0, 0, -4.05, 5, 4.75, 2.3, .06)
    arch(m, 'DarkWood', 0, -5.2, 1.7, 3., .06, 0, 'White')
    for side in (-1, 1):
        for i in range(12):
            m.block('Stone' if i % 2 else 'White', side * (2.7 + i * .37), 0, -4.35, .38, 4.7 - (i + 1) * .37, 1.7, .02)
        m.beam('White', (side * 2.6, 5.4, -5.12), (side * 6.9, 1.25, -5.12), .12, .14)
        for i in range(8):
            t = i / 7
            m.block('White', side * (2.6 + 4.2 * t), 4.5 - 4.1 * t, -5.12, .07, .95, .07)
    railing(m, -2.5, 2.5, 4.7, -5.12, 'White', .95, .28)
    m.save()


def stage():
    m = Model('scene', 1024, 40, .7)
    m.block('Beige', 0, -.5, .5, 18, 1.6, 11, .08)
    for i in range(3):
        m.block('Stone', 0, 0, -5.15 - i * .22, 8 - i * .3, .8 - i * .26, .5)
    m.block('Navy', 0, 1.1, 5.35, 16, 5, .4)
    for i in range(14):
        m.box('DarkRed' if i % 2 else 'Red', (-7.6 + i * 1.17, 3.6, 5.05), (1.1, 5, .22), .1, 2)
    m.block('DarkWood', 0, 1.1, .3, 15.6, .08, 9.6)
    n = 16
    for i in range(n):
        a0, a1 = math.pi * i / n, math.pi * (i + 1) / n
        P = lambda a, z, grow: (-math.cos(a) * 8.8, 1 + math.sin(a) * (7 + grow), z)
        rows = [(-6., 2.4), (-2, 1.3), (2, .5), (5.8, 0.)]
        for (z0, g0), (z1, g1) in zip(rows, rows[1:]):
            m.panel('White' if i % 2 else 'Cream', [P(a0, z0, g0), P(a0, z1, g1), P(a1, z1, g1), P(a1, z0, g0)], .16)
        m.beam('White', P(a0, -6.05, 2.45), P(a1, -6.05, 2.45), .45, .4)
        if i % 2 == 0:
            for (z0, g0), (z1, g1) in zip(rows, rows[1:]):
                m.beam('Grey', P(a0, z0, g0 + .08), P(a0, z1, g1 + .08), .12, .12)
    for z in (-4.4, -1.5):
        m.beam('Black', (-6, 7.6, z), (6, 7.6, z), .14, .14)
        for i in range(7):
            x = -4.8 + i * 1.6
            m.lathe('Black', (x, 7.1, z), [(.12, .4), (.2, 0)], 10)
            m.lathe(['Red', 'Lemon', 'SkyBlue', 'Green'][i % 4], (x, 7.08, z), [(.18, 0), (.18, .03)], 10)
    for side in (-1, 1):
        for k in range(3):
            m.block('Black', side * 6.4, 1.15 + k * 1.05, -3.6, 1.5, 1., 1.3, .06)
            m.lathe('DarkGrey', (side * 6.4, 1.65 + k * 1.05, -4.26), [(.4, 0), (.36, .06), (.1, .1)], 14, 'z')
    m.block('White', 0, 4.1, 5.0, 11.4, 2.2, .1, .02)
    m.save()


def chapel():
    m = Model('chapelle', 1024, 35, 1.)
    m.block('Pink', 0, 0, .8, 7.6, 6, 11, .06)
    m.block('Stone', 0, 0, .8, 7.8, .5, 11.2, .04)
    for side in (-1, 1):
        for i in range(6):
            t = i / 6
            m.beam('Tile' if i % 2 else 'Rust', (side * 4.05 * t, 7.45 - 1.4 * t, -4.6), (side * 4.05 * t, 7.45 - 1.4 * t, 6.5), .85, .14)
    m.front('Pink', [(-3.8, 6), (0, 7.3), (3.8, 6)], 6.1, 6.3)
    # Fronton à redents.
    for w, y, h in ((7.6, 5.4, .9), (6.2, 6.2, 1.5), (3.9, 7.7, 1.45)):
        m.block('Pink', 0, y, -4.62, w, h, .5, .05)
        m.block('Red', 0, y + h, -4.7, w + .4, .2, .8, .04)
    m.lathe('White', (0, 8.45, -4.9), [(.5, 0), (.5, -.06)], 18, 'z')
    m.lathe('SkyBlue', (0, 8.45, -4.94), [(.36, 0), (.36, -.06)], 18, 'z')
    m.block('DarkRed', 0, 9.3, -4.6, .22, 2.3, .22, .03)
    m.block('DarkRed', 0, 10.6, -4.6, 1.3, .22, .22, .03)
    # Porche.
    m.block('White', 0, 3.6, -5.5, 6.2, .4, 1.9, .05)
    m.front('Red', [(-3.2, 4), (0, 5.1), (3.2, 4)], -6.45, -4.7, .04)
    for x in (-2.7, -1.1, 1.1, 2.7):
        m.lathe('White', (x, .3, -6.2), [(.3, 0), (.3, .14), (.2, .24), (.17, 3.), (.28, 3.2), (.28, 3.32)], 14)
    for i in range(3):
        m.block('Stone', 0, 0, -5.55 - i * .16, 6.6 - i * .1, .3 - i * .1, 2.)
    arch(m, 'DarkWood', 0, -4.72, 1.6, 2.7, .06, .3, 'White')
    m.block('Yellow', 0, .3, -4.86, .05, 2.2, .04)
    for x in (-2.6, 2.6):
        arch(m, 'Blue', x, -4.72, .9, 1.9, .06, 1., 'White')
    for side in (-1, 1):
        with m.at(side * 3.8, 0, .8, -90 * side):
            for i in range(4):
                arch(m, ('Blue', 'Red', 'Yellow', 'Green')[i], -3.6 + i * 2.4, 0, .85, 2.4, .06, 1.7, 'White')
            for i in range(5):
                m.block('Pink', -4.8 + i * 2.4, 0, -.12, .4, 5.2, .3, .04)
    m.save()


def station():
    m = Model('station', 1024, 35, .7)
    m.block('Concrete', 0, 0, 0, 12, .12, 9, .03)
    for x in (-3.4, 3.4):
        m.block('Stone', x, .1, -1.8, 1.3, .22, 3.6, .08, 2)
        m.block('White', x, .3, -1.8, .55, 3.9, .55, .08, 2)
        m.block('Red', x, 1.9, -1.8, .59, .3, .59, .04)
        for z in (-2.95, -.65):
            m.block('Red', x, .32, z, .7, 1.65, .5, .07, 2)
            for side in (-1, 1):
                m.block('White', x, 1.2, z + side * .24, .5, .5, .05, .02)
                m.block('Void', x, 1.42, z + side * .27, .38, .2, .03)
                m.block('Yellow', x + .37 * side, .75, z, .1, .4, .14, .02)
                m.beam('Black', (x + .39 * side, 1.1, z), (x + .45 * side, .5, z + .1), .05, .05)
    m.block('White', 0, 4.2, -1.6, 12, .7, 5.8, .12, 2)
    m.block('Red', 0, 4.12, -1.6, 12.06, .22, 5.86, .06)
    for x in (-4.5, -1.5, 1.5, 4.5):
        for z in (-3, -.4):
            m.block('Lamp', x, 4.09, z, .8, .05, .4)
    m.block('Cream', 0, 0, 3.3, 11, 3.4, 2.4, .06)
    m.block('Red', 0, 3.3, 3.3, 11.3, .35, 2.7, .05)
    m.block('Glass', -1, .35, 2.06, 7.4, 2.3, .08)
    for i in range(6):
        m.block('White', -4.7 + i * 1.48, .3, 2.0, .08, 2.4, .1)
    door(m, 4, .1, 2.08, 1., 2.2, 'Red')
    for i in range(5):
        m.block(CLOTHES[i], -4.4 + i * .34, .12, 1.75, .28, .55 + i % 2 * .1, .28, .04)
    m.block('SkyBlue', 5.3, .1, -3.4, .4, 1.2, .4, .05)
    m.save()


WALLS = [('Beige', 'DeepOrange', 2), ('Mint', 'Teal', 3), ('Ochre', 'White', 2), ('Salmon', 'DarkRed', 3)]
MODELS = {f'immeuble_balcons_{i}': (lambda i=i, w=w: balconies(f'immeuble_balcons_{i}', *w, i + 1)) for i, w in enumerate(WALLS)}
MODELS.update({f'cour_{i}': (lambda i=i, w=w: courtyard(f'cour_{i}', *w, i + 1)) for i, w in enumerate(
    [('Beige', 'Blue'), ('Mint', 'DarkRed'), ('Pink', 'DarkGreen'), ('Ochre', 'Teal')])})
MODELS.update({
    'centre_commercial_rouge': lambda: mall('centre_commercial_rouge', 'Red', 'Orange'),
    'centre_commercial_violet': lambda: mall('centre_commercial_violet', 'Purple', 'Pink'),
    'centre_commercial_vert': lambda: mall('centre_commercial_vert', 'Teal', 'Green'),
    'halle_orange': lambda: market_hall('halle_orange', 'DeepOrange', 'White'),
    'halle_verte': lambda: market_hall('halle_verte', 'Teal', 'Cream'),
    'halle_ocre': lambda: market_hall('halle_ocre', 'Ochre', 'Cream'),
    'mosquee': mosque, 'mosquee_carree': square_mosque, 'cathedrale': cathedral, 'pyramide': pyramid,
    'tour_cuivre_0': lambda: tower('tour_cuivre_0', 'LightGlass', 'White', 'Stone'),
    'tour_cuivre_1': lambda: tower('tour_cuivre_1', 'Bronze', 'Copper', 'Beige'),
    'hotel': hotel, 'universite': university, 'mairie': town_hall, 'phare': lighthouse, 'palais': palace,
    'scene': stage, 'chapelle': chapel, 'station': station,
})
