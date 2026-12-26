"""Villas, petits immeubles et tours de bureaux, aux dimensions de StreetModels. La façade regarde -z."""
import random

from atelier import Model
from batiments import cooler, dish, door, laundry, parapet, railing, tank, window


def hip_roof(m, x, y, z, w, d, h, paint='Tile'):
    """Toit à quatre pans, en rangs de tuiles."""
    n = 7
    for i in range(n):
        t0, t1 = i / n, (i + 1.35) / n
        a, b = 1 - t0, 1 - min(1, t1)
        ridge = max(0., w - d)
        def ring(k, lift):
            return [(x + sx * (ridge / 2 + d / 2 * k), y + h * (1 - k) + lift, z + sz * d / 2 * k) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        low, high = ring(a, 0), ring(b, .03)
        base = [(p[0], p[1] - .1, p[2]) for p in low]
        color = paint if i % 2 else ('Rust' if paint == 'Tile' else paint)
        m.mesh(color, base + low + high, [(k, (k + 1) % 4, 4 + (k + 1) % 4, 4 + k) for k in range(4)] + [(4 + k, 4 + (k + 1) % 4, 8 + (k + 1) % 4, 8 + k) for k in range(4)] + [(8, 9, 10, 11), (0, 1, 2, 3)])


def villa(name, w, d, h, wall, trim, floors, roof, seed):
    m, r = Model(name, 1024, 35, .7), random.Random(seed)
    storey = 2.9
    top = floors * storey + .3
    bw, bd = w - .5, d - 1.7
    z = .7
    front = z - bd / 2
    m.block('Stone', 0, 0, z, bw + .15, .32, bd + .15, .04)
    m.block(wall, 0, .3, z, bw, top - .3, bd, .06)
    side = 1 if seed % 2 else -1
    # Avant-corps, et bandeau entre les étages.
    ww = bw * .38
    m.block(wall, side * (bw - ww) / 2, .3, front - .25, ww, top - .3, .7, .05)
    for floor in range(1, floors):
        m.block(trim, 0, floor * storey + .15, z, bw + .1, .18, bd + .1, .03)
        m.block(trim, side * (bw - ww) / 2, floor * storey + .15, front - .25, ww + .1, .18, .8, .03)
    for floor in range(floors):
        y = .3 + floor * storey
        window(m, side * (bw - ww) / 2, y + .85, front - .62, ww * .55, 1.25, 'White', floor == 0)
        x0 = -side * bw / 2 + side * .3
        free = bw - ww - .4
        cx = -side * (bw / 2 - free / 2 - .1)
        if floor == 0:
            door(m, cx + free * .22, y, front - .02, .95, 2.1, r.choice(['DarkWood', 'Navy', 'DarkGreen']))
            window(m, cx - free * .22, y + .85, front - .02, free * .34, 1.15, 'White', True)
            # Terrasse couverte.
            m.block('Stone', cx, 0, front - .55, free + .2, .3, 1.1, .03)
            for px in (cx - free / 2, cx + free / 2):
                m.lathe('White', (px, .3, front - .95), [(.17, 0), (.17, .15), (.11, .25), (.1, 2.4), (.17, 2.55)], 12)
            m.block(trim, cx, 2.85, front - .55, free + .35, .2, 1.15, .04)
            for i in range(2):
                m.lathe('DeepOrange', (cx + (i * 2 - 1) * free * .42, .3, front - .6), [(.15, 0), (.21, .3), (.19, .3)], 12)
                m.blob('Leaf2', (cx + (i * 2 - 1) * free * .42, .82, front - .6), .28, 1.1, .4, i + seed, 1)
        else:
            m.block('Void', cx, y + .1, front - .02, free * .5, 2.05, .05)
            for i in (-1, 0, 1):
                m.block('White', cx + i * free * .25, y + .1, front - .06, .07, 2.05, .08)
            m.block('LightGlass', cx, y + .1, front - .03, free * .5, 2.05, .04)
            railing(m, cx - free / 2, cx + free / 2, y + (.02 if floor == 1 else 0), front - 1.02, 'White' if seed % 3 else 'Black', .9, .2)
        for s in (-1, 1):
            with m.at(s * bw / 2, 0, z, -90 * s):
                window(m, -bd * .24, y + .9, 0, .95, 1.15, 'White', floor == 0)
                window(m, bd * .24, y + .9, 0, .95, 1.15, 'White', floor == 0)
                if floor == floors - 1:
                    cooler(m, 0, y + 1.2, 0)
        with m.at(0, 0, z + bd / 2, 180):
            for k in (-1, 0, 1):
                window(m, k * bw * .3, y + .9, 0, .9, 1.1, 'White', floor == 0)
    if roof == 'tuiles':
        m.block('White', 0, top - .05, z - .1, bw + .5, .16, bd + .8, .03)
        hip_roof(m, 0, top + .1, z - .1, bw + .7, bd + 1., max(.9, h - top - .15))
    else:
        m.block(trim, 0, top, z - .1, bw + .35, .2, bd + .5, .05)
        parapet(m, wall, 0, top + .18, z, bw, bd, .55)
        tank(m, side * bw * .25, top + .2, z + bd * .2)
        dish(m, -side * bw * .3, top + .2, z, 25)
        if h - top > 2:
            m.block(wall, -side * bw * .2, top + .2, z + bd * .15, bw * .35, min(2.3, h - top - .3), bd * .45, .05)
    m.save()


def flats(name, w, d, h, wall, trim, seed):
    """Petit immeuble moderne : balcons décalés, cage d'escalier vitrée, boutique au pied."""
    m, r = Model(name, 1024, 35, .9), random.Random(seed)
    floors = max(2, round((h - .8) / 2.85))
    storey = (h - .9) / floors
    bd, z = d - 1.3, .55
    front = z - bd / 2
    top = floors * storey
    m.block(wall, 0, 0, z, w - .2, top, bd, .06)
    m.block('Stone', 0, 0, z, w - .05, .4, bd + .15, .04)
    side = 1 if seed % 2 else -1
    stair = side * (w / 2 - .85)
    m.block(trim, stair, 0, front - .2, 1.3, top + .5, .6, .05)
    for k in range(int(top / .62)):
        m.block('LightGlass', stair, 1.0 + k * .6 if 1.0 + k * .6 < top - .4 else top - .4, front - .52, .8, .4, .06)
    free = w - 1.9
    cx = -side * (w / 2 - free / 2 - .1)
    bays = max(1, int(free / 2.3))
    for floor in range(floors):
        y = floor * storey
        for i in range(bays):
            x = cx - free / 2 + free * (i + .5) / bays
            if floor == 0:
                m.block('Void', x, .1, front - .02, free / bays - .4, 2.1, .06)
                m.block(('Glass', 'Teal', 'DeepOrange')[(i + seed) % 3], x, .15, front - .05, free / bays - .5, 2., .05)
                m.block(trim, x, 2.25, front - .3, free / bays - .2, .16, .7, .03)
            else:
                deep = .95 if (i + floor + seed) % 2 else .55
                m.block('Concrete', x, y, front - deep / 2, free / bays - .1, .16, deep, .03)
                if (floor + seed) % 2:
                    m.block(trim, x, y + .16, front - deep + .05, free / bays - .1, .75, .09, .02)
                else:
                    railing(m, x - free / bays / 2 + .1, x + free / bays / 2 - .1, y + .1, front - deep + .06, 'White', .85, .2)
                m.block('LightGlass', x - .3, y + .16, front - .02, .95, 2., .05)
                m.block('White', x - .3, y + .16, front - .05, .06, 2., .06)
                m.block('White', x - .3, y + 2.12, front - .05, 1.1, .08, .08)
                if r.random() < .5:
                    cooler(m, x + .7, y + 1.3, front)
                elif r.random() < .6:
                    laundry(m, x, y + 2.05, front - deep + .15, free / bays - .5, seed * 7 + floor + i)
        for s in (-1, 1):
            with m.at(s * (w / 2 - .1), 0, z, -90 * s):
                for k in (-1, 1):
                    window(m, k * bd * .25, y + .9, 0, .95, 1.1, 'White', floor == 0)
        with m.at(0, 0, z + bd / 2, 180):
            for k in range(3):
                window(m, (k - 1) * w * .3, y + .9, 0, .85, 1.1, 'White', floor == 0)
        if floor:
            m.block(trim, 0, y - .06, z, w - .1, .14, bd + .1, .02)
    m.block(trim, 0, top, z - .1, w, .2, bd + .4, .04)
    parapet(m, wall, 0, top + .18, z, w - .2, bd, .5)
    tank(m, -side * w * .2, top + .2, z + bd * .15)
    m.save()


def office(name, w, d, h, wall, glass, vertical):
    m = Model(name, 1024, 30, .5)
    m.block('Stone', 0, 0, 0, w, 4.6, d, .1)
    m.block(glass, 0, 4.6, 0, w - 1.4, h - 7, d - 1.4)
    count = int((h - 7) / 3.1)
    for yaw in range(0, 360, 90):
        a, b = (w, d) if yaw % 180 == 0 else (d, w)
        with m.at(0, 0, 0, yaw):
            for i in range(6):
                m.block('Glass', -a / 2 + a * (i + .5) / 6, .4, -b / 2, a / 6 - .5, 3.4, .1)
            for k in range(count + 1):
                y = 4.6 + k * 3.1
                m.block(wall, 0, y, -b / 2 + .55, a - 1.1, .35 if vertical else 1.2, .5, .03)
            if vertical:
                for i in range(9):
                    m.block(wall, -a / 2 + .7 + (a - 1.4) * i / 8, 4.6, -b / 2 + .42, .4, h - 7, .55, .04)
            else:
                for i in range(12):
                    m.block('White', -a / 2 + .7 + (a - 1.4) * i / 11, 4.6, -b / 2 + .66, .07, h - 7, .1)
    m.block(wall, 0, h - 2.5, 0, w - .6, 1.1, d - .6, .1)
    m.block('Grey', 0, h - 1.5, 0, w * .45, 1.5, d * .45, .06)
    m.block('Void', 0, .1, -d / 2 - .03, 3.4, 3, .1)
    m.block(wall, 0, 3.3, -d / 2 - .5, 6, .3, 1.4, .05)
    m.save()


MODELS = {
    'maison_a': lambda: villa('maison_a', 9.1, 7.2, 5.8, 'Cream', 'White', 1, 'tuiles', 1),
    'maison_e': lambda: villa('maison_e', 8.4, 6.7, 7.4, 'White', 'Ochre', 2, 'plat', 2),
    'maison_h': lambda: villa('maison_h', 8.4, 6., 4.8, 'Pink', 'White', 1, 'tuiles', 3),
    'maison_k': lambda: villa('maison_k', 6., 6.6, 7.5, 'Beige', 'Teal', 2, 'plat', 4),
    'maison_n': lambda: villa('maison_n', 12.5, 9.6, 8., 'Cream', 'Stone', 2, 'tuiles', 5),
    'maison_s': lambda: villa('maison_s', 9.8, 7.6, 8., 'Ochre', 'White', 2, 'tuiles', 6),
    'immeuble_a': lambda: flats('immeuble_a', 6.2, 6.6, 9.1, 'Cream', 'Teal', 1),
    'immeuble_c': lambda: flats('immeuble_c', 6.2, 7.6, 6.3, 'Beige', 'DeepOrange', 2),
    'immeuble_e': lambda: flats('immeuble_e', 11.5, 7.1, 6.3, 'White', 'Ochre', 3),
    'immeuble_h': lambda: flats('immeuble_h', 6.2, 7.1, 9.1, 'Mint', 'White', 4),
    'tour_a': lambda: office('tour_a', 16.3, 16.3, 34.6, 'Stone', 'Glass', False),
    'tour_c': lambda: office('tour_c', 15.4, 16.7, 49., 'Beige', 'LightGlass', True),
}
