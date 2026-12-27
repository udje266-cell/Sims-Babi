"""Bâtiments connus d'Abidjan, refaits d'après photos (sources : Docs/RECHERCHES.md), noms et enseignes parodiés.
« Plausible » dans une description veut dire : aucune photo fiable trouvée, la forme est inventée. La façade regarde -z."""
import math

from atelier import Model
from batiments import cooler, door, flag, parapet, shutter, tank, window


# ---------------------------------------------------------------- Outils

def ring(m, paint, plan, y, height, top=None):
    """Tranche de tour : contour (x, z) monté de y à y + height, vers un autre contour s'il y en a un."""
    top, n = top or plan, len(plan)
    points = [(x, y, z) for x, z in plan] + [(x, y + height, z) for x, z in top]
    m.mesh(paint, points, [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])


def grown(plan, by):
    return [(x + by * (x > 0) - by * (x < 0), z + by * (z > 0) - by * (z < 0)) for x, z in plan]


def sides(m, sx, sz, x=0., z=0.):
    """Parcourt les quatre faces d'un volume : (largeur) avec le repère posé sur la face, tournée vers -z."""
    for yaw, width, depth in ((0, sx, sz), (90, sz, sx), (180, sx, sz), (270, sz, sx)):
        with m.at(x, 0, z, yaw):
            with m.at(0, 0, -depth / 2):
                yield width


def mast(m, x, y, z, height):
    m.lathe('Red', (x, y, z), [(.13, 0), (.04, height)], 6)
    for k in range(1, 4):
        m.block('White', x, y + height * k / 4, z, .22, height * .07, .22)


DOTS = {
    'G': '01110 10001 10000 10111 10001 10001 01110', 'A': '01110 10001 10001 11111 10001 10001 10001',
    'L': '10000 10000 10000 10000 10000 10000 11111', 'X': '10001 01010 01010 00100 01010 01010 10001',
    'I': '111 010 010 010 010 010 111', 'E': '11111 10000 10000 11110 10000 10000 11111',
}


def bulbs(m, word, x, y, z, height):
    """Mot écrit en ampoules rondes."""
    step = height / 6.4
    width = sum(len(DOTS[c].split()[0]) + 1.4 for c in word) * step
    left = x - width / 2
    for c in word:
        rows = DOTS[c].split()
        for r, row in enumerate(rows):
            for k, on in enumerate(row):
                if on == '1':
                    m.lathe('Bulb', (left + (k + .5) * step, y + (6 - r) * step, z), [(step * .42, 0), (step * .36, -.09)], 7, 'z')
        left += (len(rows[0]) + 1.4) * step


def doors(m, x, y, z, count, frame='DarkGrey'):
    m.block('Void', x, y, z + .04, count * 1.05 + .2, 2.5, .06)
    for i in range(count):
        cx = x + (i - (count - 1) / 2) * 1.05
        m.block('Glass', cx, y + .05, z - .02, .92, 2.3, .04)
        for side in (-1, 1):
            m.block(frame, cx + side * .49, y, z - .03, .06, 2.4, .08)
    m.block(frame, x, y + 2.38, z - .03, count * 1.05 + .2, .1, .1)


def storefront(m, x, y, z, width, height, frame='DarkGrey', step=1.5):
    m.block('DarkGlass', x, y, z, width, height, .1)
    n = max(2, round(width / step))
    for i in range(n + 1):
        m.block(frame, x - width / 2 + width * i / n, y, z - .06, .08, height, .1)
    m.block(frame, x, y + height * .72, z - .06, width, .07, .1)


# ---------------------------------------------------------------- Les tours du Plateau

def pyramid():
    """Pyramide à profil creux, jupes de lames inclinées, tour de béton peinte sur le flanc, couronne sombre au sommet."""
    m = Model('pyramide', 2048, 30, 1.)
    floors, rise, base = 10, 2.55, 3.2
    half = lambda i: 3.1 + 8.9 * (1 - i / floors) ** 1.35
    m.block('DarkGrey', 0, 0, 0, 21.4, base, 21.4)
    for width in sides(m, 21.4, 21.4):
        storefront(m, 0, .25, -.06, width - 1, 2.6, 'Black', 1.7)
    for i in range(floors):
        y, w = base + i * rise, half(i)
        m.block('DarkGlass', 0, y, 0, w * 2 - 1.5, rise, w * 2 - 1.5)
        m.block('Concrete', 0, y, 0, w * 2 - .3, .3, w * 2 - .3)
        # La jupe : un tronc de pyramide mince, puis ses lames.
        low, high = w + .75, w - .35
        ring(m, 'Bronze', [(-low, -low), (low, -low), (low, low), (-low, low)], y + .1, 1.5, [(-high, -high), (high, -high), (high, high), (-high, high)])
        for yaw in (0, 90, 180, 270):
            with m.at(0, 0, 0, yaw):
                for k in range(5):
                    t = (k + .35) / 5
                    a = low + (high - low) * t
                    m.beam(('Stone', 'Beige')[k % 2], (-a, y + .12 + 1.5 * t, -a - .05), (a, y + .12 + 1.5 * t, -a - .05), .13, .12)
    top = base + floors * rise
    m.block('Concrete', 0, top, 0, 5.2, 1.5, 5.2, .06)
    ring(m, 'Concrete', [(-2.6, -2.6), (2.6, -2.6), (2.6, 2.6), (-2.6, 2.6)], top + 1.3, .8, [(-4, -4), (4, -4), (4, 4), (-4, 4)])
    m.block('Stone', 0, top + 2.1, 0, 8, 1.1, 8, .05)
    for width in sides(m, 8, 8):
        for i in range(6):
            m.block('Void', -3.1 + i * 1.24, top + 2.4, -.03, .85, .5, .06)
    # Couronne de lames sombres, qui penche vers l'avant.
    c0, c1 = 4.4, 5.
    ring(m, 'Black', [(-c0, -c0), (c0, -c0), (c0, c0), (-c0, c0)], top + 3.3, 5.6, [(-c1, -c1), (c1, -c1), (c1, c1), (-c1, c1)])
    for yaw in (0, 90, 180, 270):
        with m.at(0, 0, 0, yaw):
            for i in range(17):
                t = -1 + i / 8
                m.beam('Bronze', (t * c0, top + 3.2, -c0 - .1), (t * c1, top + 9.1, -c1 - .1), .1, .3)
    # La tour de service, plus haute que tout, et sa fresque : rayons d'un soleil au-dessus des toits (dessin original).
    x, z, w, d, h = -9.1, -8.6, 6.2, 6.4, 37.
    m.block('Concrete', x, 0, z, w, h, d, .05)
    for k in range(12):
        m.block('Stone', x, 3 + k * 2.8, z, w + .04, .06, d + .04)
        for s in (-1, 1):
            m.block('Void', x - w / 2 - .01, 3.9 + k * 2.8, z + s * 1.4, .06, .7, .45)
    front, left, right = z - d / 2, x - w / 2, x + w / 2
    m.block('Red', x, .1, front - .02, w, h - .1, .05)
    sun = (x + .6, 19.)
    colors = ['DeepOrange', 'Orange', 'Yellow', 'Red', 'Orange', 'DeepOrange', 'Yellow', 'Orange']
    edge = []
    for i in range(33):
        a = 2 * math.pi * i / 32
        dx, dy = math.cos(a), math.sin(a)
        reach = min(((right if dx > 0 else left) - sun[0]) / dx if abs(dx) > 1e-6 else 99, ((h if dy > 0 else .1) - sun[1]) / dy if abs(dy) > 1e-6 else 99)
        edge.append((sun[0] + dx * reach, sun[1] + dy * reach))
    for i in range(32):
        if i % 4 != 3:
            m.front(colors[i % 8], [sun, edge[i], edge[i + 1]], front - .08, front - .03)
        if i % 2 == 0:
            m.beam('Navy', (sun[0], sun[1], front - .1), (*edge[i], front - .1), .04, .16)
    m.lathe('Yellow', (*sun, front - .08), [(1.5, 0), (1.5, -.08)], 20, 'z')
    m.lathe('Navy', (*sun, front - .12), [(1.05, 0), (1.05, -.08)], 20, 'z')
    for i in range(5):
        m.front('Navy' if i % 2 else 'Yellow', [(left + i * 1.24, .1), (left + i * 1.24, 5 + i % 3 * 1.6), (left + i * 1.24 + .62, 7.4 + i % 3 * 1.6), (left + (i + 1) * 1.24, 5 + i % 3 * 1.6), (left + (i + 1) * 1.24, .1)], front - .15, front - .1)
    # Entrée d'angle.
    m.block('Black', 2.6, 2.7, -12, 11, 1.35, 1.8, .04)
    m.text('Salmon', 'LA PIRAMYDE', 2.6, 3.38, -12.94, 1.1, width=10)
    doors(m, 2.6, .1, -10.9, 5)
    mast(m, 1.5, top + 8.9, 1.5, 3.4)
    m.save()


def postal_tower():
    """Cylindre de verre rose à lames verticales, fendu de deux gorges sombres."""
    m = Model('tour_postel', 2048, 25, .3)
    n, r, plan, dark = 72, 7.9, [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        gap = min(abs((a - .5) % math.pi), math.pi - abs((a - .5) % math.pi)) < .1
        radius = 6.7 if gap else r + (.0 if i % 2 else .3)
        plan.append((math.cos(a) * radius, math.sin(a) * radius))
    ring(m, 'RoseGlass', plan, 3.6, 48.4)
    m.column('DarkGlass', 0, 0, 0, 6.9, 6.9, 53, 40)
    for i in range(n):
        if i % 2 == 0 and math.hypot(*plan[i]) > 7:
            x, z = plan[i]
            m.beam('RoseShine' if i % 6 else 'Cream', (x * 1.004, 3.5, z * 1.004), (x * 1.004, 52.1, z * 1.004), .13, .13)
    for k in range(13):
        ring(m, 'Bronze', [(x * 1.006, z * 1.006) for x, z in plan], 5.4 + k * 3.7, .1)
    for i in range(16):
        a = 2 * math.pi * i / 16
        m.block('Stone', math.cos(a) * 7.5, 0, math.sin(a) * 7.5, .5, 3.7, .5, .05)
    m.lathe('Stone', (0, 3.4, 0), [(8.2, 0), (8.2, .35)], 40)
    m.lathe('Concrete', (0, 53, 0), [(3.4, 0), (3.4, .6), (4.4, .9), (4.4, 1.3), (3.2, 1.5)], 24)
    for x, z, h in ((0, 0, 6), (1.8, .8, 3.5), (-1.6, 1, 3), (-.6, -1.9, 2.4)):
        mast(m, x, 54.4, z, h)
    m.block('Concrete', 0, 2.9, -8.1, 6.4, .3, 2.4, .05)
    m.text('Navy', 'LA POSTE RESTANTE', 0, 3.05, -9.32, .22, width=5.8)
    doors(m, 0, .05, -7., 4)
    m.save()


def screen_tower():
    """Grande lame gris-bleu quadrillée de brise-soleil, sur pilotis blancs, haut aveugle."""
    m = Model('tour_quadrillee', 2048, 30, .5)
    sx, sz, low, high = 18., 9., 5., 41.
    m.block('DarkGlass', 0, low, 0, sx - .7, high - low, sz - .7)
    m.block('Slate', 0, high - 3.2, 0, sx, 3.2, sz, .05)
    m.block('Slate', 0, low - .3, 0, sx, .7, sz, .05)
    for width in sides(m, sx, sz):
        n = round(width / .9)
        for i in range(n + 1):
            m.block('Slate', -width / 2 + width * i / n, low, .02, .13, high - low - 3, .5)
        for k in range(24):
            m.block('Slate', 0, low + .9 + k * 1.33, .06, width, .2, .4)
            if k % 2:
                m.block('White', 0, low + 1.1 + k * 1.33, -.02, width, .05, .3)
        for i in range(round(width / 2.2) + 1):
            m.block('White', -width / 2 + .4 + (width - .8) * i / round(width / 2.2), 0, .5, .45, low, .6, .05)
    m.block('DarkGlass', 0, 0, 0, sx - 3, low, sz - 3)
    doors(m, 0, .05, -sz / 2 + 1.42, 5)
    for x in (-6, 1, 5):
        m.block('Grey', x, high, 1, 2.4, 1.2, 2, .05)
    mast(m, -4, high, -1.5, 4.5)
    m.save()


def ribbed_tower():
    """Bloc de verre noir aux nervures blanches filant du sol au bandeau sombre du sommet."""
    m = Model('tour_nervures', 2048, 30, .3)
    sx, sz, high = 17., 13., 43.
    m.block('DarkGlass', 0, 0, 0, sx, high, sz)
    m.block('Black', 0, high - 1.8, 0, sx + .5, 2.2, sz + .5, .05)
    for width in sides(m, sx, sz):
        n = round(width / 1.42)
        for i in range(n + 1):
            m.block('White', -width / 2 + width * i / n, 3.6, -.08, .16, high - 5.4, .34)
        for k in range(17):
            m.block('Black', 0, 4 + k * 2.2, -.02, width, .75, .06)
        m.block('Stone', 0, 3.1, -.2, width + .6, .55, .7, .04)
        for i in range(0, n + 1, 2):
            m.block('Stone', -width / 2 + width * i / n, 0, -.2, .4, 3.2, .5, .04)
    doors(m, 0, .05, -sz / 2 - .1, 5)
    for x, z in ((-5, 2), (4, -2)):
        m.block('Grey', x, high + .4, z, 3, 1.3, 2.4, .05)
    for x, h in ((-6.5, 3), (-1, 6.5), (.6, 5.6), (6.5, 1.6)):
        mast(m, x, high + .4, 1.5, h)
    m.save()


def mirror_tower():
    """Lame aux deux grandes faces miroir et aux pignons blancs, couronnée d'une loge (27 étages, 94 m en vrai)."""
    m = Model('tour_miroir', 2048, 30, .35, True)
    sx, sz, high = 17., 8.4, 47.
    m.block('LightGlass', 0, 3.8, 0, sx - 2, high - 5, sz)
    for side in (-1, 1):
        m.block('White', side * (sx / 2 - .7), 0, 0, 1.4, high, sz + .5, .06)
        for k in range(15):
            m.block('Void', side * (sx / 2), 5 + k * 2.7, 0, .06, 1.1, .7)
    for face in (0, 180):
        with m.at(0, 0, 0, face):
            for i in range(1, 11):
                m.block('Slate', -sx / 2 + 1.4 + (sx - 2.8) * i / 11, 3.8, -sz / 2 - .02, .05, high - 5, .07)
            for k in range(20):
                m.block('Slate', 0, 5.6 + k * 1.95, -sz / 2 - .02, sx - 2.8, .06, .07)
            m.block('White', 0, 3.2, -sz / 2 - .1, sx, .8, .5, .05)
            m.block('White', 0, high - 1.5, -sz / 2 - .1, sx, 1.5, .4, .05)
            for i in range(5):
                m.block('White', -5.2 + i * 2.6, 0, -sz / 2 + .1, .6, 3.4, .6, .05)
    m.block('DarkGlass', 0, 0, 0, sx - 2.8, 3.3, sz - 1.4)
    m.block('White', 0, high, 0, 9, 1.9, 5.4, .06)
    m.block('Void', 0, high + .5, 0, 9.04, .8, 5.44)
    doors(m, 0, .05, -sz / 2 + .62, 4)
    mast(m, 2, high + 1.9, 0, 4)
    m.save()


def bank_tower():
    """Siège à redents : deux volumes clairs à pans coupés, bandes de verre bleu, bandeau d'enseigne en tête."""
    m = Model('siege_banque', 2048, 30, .4, True)

    def cut(sx, sz, c):
        a, b = sx / 2, sz / 2
        return [(-a, -b + c), (-a + c, -b), (a - c, -b), (a, -b + c), (a, b - c), (a - c, b), (-a + c, b), (-a, b - c)]

    for x, z, sx, sz, high in ((3.4, 1, 11, 11, 34.), (-5, .4, 8.4, 9, 28.)):
        plan = cut(sx, sz, 2.2)
        with m.at(x, 0, z):
            ring(m, 'White', plan, 0, high)
            for i in range(8):
                (ax, az), (bx, bz) = plan[i], plan[(i + 1) % 8]
                length, yaw = math.hypot(bx - ax, bz - az), math.degrees(math.atan2(-(bz - az), bx - ax))
                with m.at((ax + bx) / 2, 0, (az + bz) / 2, yaw):
                    for sign in (-1,):
                        m.block('Glass', 0, 4.4, sign * .03, length * .66, high - 8.4, .12)
                        for k in range(int((high - 9) / 1.9)):
                            m.block('White', 0, 6 + k * 1.9, sign * .1, length * .68, .42, .1)
                        for t in (-.17, .17):
                            m.block('Slate', length * t, 4.4, sign * .14, .1, high - 8.4, .1)
            ring(m, 'Slate', grown(plan, .18), high - 3.6, .3)
            ring(m, 'White', grown(plan, .2), high - .2, .7)
    m.block('White', 3.4, 30.7, -4.72, 6.2, 2.4, .16, .03)
    m.text('Teal', 'BICICLI', 3.4, 31.9, -4.83, 1.3, width=5.6)
    m.block('Stone', 0, 0, -.2, 19.4, 3.9, 11.4, .06)
    storefront(m, 0, .3, -5.94, 17, 3, 'White', 1.6)
    m.block('White', 0, 3.7, -6, 19.6, .7, 1.2, .05)
    m.text('Red', 'BANQUE BICICLI', 0, 4.05, -6.64, .46, width=9)
    doors(m, 0, .05, -6.05, 4)
    mast(m, 4, 34.5, 2, 4)
    m.save()


def city_tower(name, style, sx, sz, high):
    """Tours de la cité administrative : jaunes à claustras, rouge brique à petites fenêtres, sombres à montants clairs."""
    m = Model(name, 1024, 30, .5)
    body = {'jaune': 'Straw', 'brique': 'Brick', 'montants': 'DarkGlass'}[style]
    m.block(body if style != 'jaune' else 'DarkGrey', 0, 3, 0, sx, high - 3, sz)
    m.block('DarkGlass', 0, 0, 0, sx - 2, 3.1, sz - 2)
    for width in sides(m, sx, sz):
        if style == 'jaune':
            for k in range(int((high - 4) / 1.5)):
                m.block('Straw', 0, 3.4 + k * 1.5, -.12, width + .3, .95, .3, .03)
            for i in range(round(width / 1.3) + 1):
                m.block('Ochre', -width / 2 + width * i / round(width / 1.3), 3, -.3, .14, high - 3.6, .14)
        elif style == 'brique':
            n, floors = round(width / 1.25), int((high - 7) / 1.9)
            for k in range(floors):
                for i in range(n):
                    m.block('Void', -width / 2 + width * (i + .5) / n, 4.2 + k * 1.9, -.02, .62, .95, .08)
                m.block('Brick', 0, 5.4 + k * 1.9, -.06, width, .14, .14)
            m.block('Void', 0, high - 2.6, -.02, width - 1.4, .9, .08)
        else:
            n = round(width / 2.1)
            for i in range(n + 1):
                for t in (-.24, .24):
                    m.block('Cream', -width / 2 + width * i / n + t, 3, -.12, .2, high - 4.4, .34)
            for k in range(int((high - 5) / 1.9)):
                m.block('Beige', 0, 4.4 + k * 1.9, -.03, width, .5, .1)
        for i in range(5):
            m.block('Concrete', -width / 2 + .4 + (width - .8) * i / 4, 0, .4, .7, 3.2, .7, .05)
    m.block('Concrete' if style != 'montants' else 'DarkGrey', 0, high - .6, 0, sx + .5, .9, sz + .5, .06)
    m.block('Concrete', 0, high + .3, 0, sx * .45, 1.7, sz * .45, .05)
    mast(m, 1, high + 2, 0, 5)
    m.save()


def mask_tower():
    """La Tour F : verre à facettes, ventrue aux deux tiers, pans coupés qui dessinent un long masque, flèche au sommet."""
    m = Model('tour_f', 2048, 20, 0., True)
    # (hauteur, demi-largeur, pan coupé)
    levels = [(0, 9.6, 1.2), (20, 10.6, 3.4), (62, 12.6, 6.2), (92, 11., 5.4), (112, 7.6, 2.6)]

    def cut(a, c):
        return [(-a, -a + c), (-a + c, -a), (a - c, -a), (a, -a + c), (a, a - c), (a - c, a), (-a + c, a), (-a, a - c)]

    def plan(y):
        for (y0, a0, c0), (y1, a1, c1) in zip(levels, levels[1:]):
            if y <= y1:
                t = (y - y0) / (y1 - y0)
                return cut(a0 + (a1 - a0) * t, c0 + (c1 - c0) * t)
        return cut(*levels[-1][1:])

    for (y0, *_), (y1, *_) in zip(levels, levels[1:]):
        low, high = plan(y0), plan(y1)
        for i in range(8):
            j = (i + 1) % 8
            m.mesh('LightGlass' if i % 2 else 'Glass', [(low[i][0], y0, low[i][1]), (low[j][0], y0, low[j][1]), (high[j][0], y1, high[j][1]), (high[i][0], y1, high[i][1])], [(0, 1, 2, 3)], recalc=False)
    # Peau de métal : arêtes, montants et planchers.
    for i in range(8):
        for (y0, *_), (y1, *_) in zip(levels, levels[1:]):
            a, b = plan(y0), plan(y1)
            j = (i + 1) % 8
            m.beam('White', (a[i][0], y0, a[i][1]), (b[i][0], y1, b[i][1]), .4, .4)
            for t in (.25, .5, .75):
                m.beam('Chrome', (a[i][0] + (a[j][0] - a[i][0]) * t, y0, a[i][1] + (a[j][1] - a[i][1]) * t), (b[i][0] + (b[j][0] - b[i][0]) * t, y1, b[i][1] + (b[j][1] - b[i][1]) * t), .16, .16)
    for k in range(1, 28):
        ring(m, 'Chrome', [(x * 1.006, z * 1.006) for x, z in plan(k * 4)], k * 4, .22)
    # Le masque : grandes diagonales, menton doré.
    for yaw in (0, 90, 180, 270):
        with m.at(0, 0, 0, yaw):
            at = lambda y, u: (u * (plan(y)[2][0]), y, plan(y)[2][1] - .12)
            for u in (-1, 1):
                m.beam('White', at(62, u), at(34, 0), .45, .3)
                m.beam('White', at(62, u), at(100, 0), .45, .3)
                m.beam('Copper', at(20, u), at(34, 0), .4, .3)
            glass = lambda y, u: (at(y, u)[0], y, at(y, u)[2] + .09)
            m.panel('GoldGlass', [glass(20, -1), glass(34, 0), glass(20, 1)], .02)
            m.panel('GoldGlass', [glass(2, -1), glass(20, -1), glass(20, 1), glass(2, 1)], .02)
    m.lathe('Chrome', (0, 112, 0), [(5, 0), (4.4, 4), (1.2, 5), (.7, 8), (.12, 26)], 12)
    m.block('White', 0, 0, 0, 21, 3.4, 21, .1)
    for width in sides(m, 21, 21):
        storefront(m, 0, .2, -.06, width - 1.2, 2.7, 'Chrome', 1.8)
    m.save()


# ---------------------------------------------------------------- Centres commerciaux

def cosmos():
    """Boîte bleu nuit à grandes ampoules, rez-de-chaussée vitré sombre, totem jaune."""
    m = Model('galaxie_yop', 2048, 35, .3)
    m.block('DarkGrey', 0, 0, .8, 28, 4.2, 14.2, .05)
    m.block('Navy', 0, 4, .6, 28.4, 6.4, 14.8, .06)
    for width in sides(m, 28.4, 14.8, 0, .6):
        for i in range(round(width / 1.4) + 1):
            m.block('Blue', -width / 2 + width * i / round(width / 1.4), 4.05, -.02, .05, 6.3, .07)
        for i in range(round(width / 2.8)):
            m.lathe('Bulb', (-width / 2 + 1.4 + i * 2.8, 4.75, -.03), [(.13, 0), (.1, -.08)], 8, 'z')
    storefront(m, 0, .2, -6.32, 27.4, 3.6, 'Black', 1.6)
    m.block('Concrete', 0, 0, -7.1, 28, .16, 1.6, .04)
    m.block('Black', 0, 3.75, -7.2, 28.2, .28, 1.6, .04)
    bulbs(m, 'GALAXIE', -2., 6.45, -6.85, 2.6)
    # Une planète et son anneau, à la place d'un logo.
    m.lathe('Pink', (10.6, 7.8, -6.85), [(1.25, 0), (1.25, -.14)], 24, 'z')
    m.beam('Red', (8.4, 7.05, -7.05), (12.8, 8.55, -7.05), .16, .24)
    m.text('Salmon', 'YOPOUGON', 4.6, 5.45, -6.88, 1.15, width=7)
    doors(m, 0, .16, -6.45, 6)
    m.block('Yellow', -9.6, 1.6, -7.5, 1.7, 4.2, .3, .04)
    m.block('Grey', -9.6, 0, -7.5, .3, 1.8, .3)
    m.block('Orange', -9.6, 1.8, -7.66, 1.4, 3.8, .05)
    m.text('White', 'MIAM', -9.6, 4.8, -7.72, .42, width=1.25)
    m.lathe('Green', (-9.6, 3.2, -7.68), [(.5, 0), (.5, -.04)], 14, 'z')
    for x, word, paint in ((-5.6, 'TOMBOLA', 'Red'), (5.4, 'BURGER ROITELET', 'Orange'), (9.6, 'MODESTIC', 'Purple'), (-12.4, 'FRACAS', 'Ochre')):
        m.block(paint, x, 3.02, -6.55, 2.7, .55, .08, .03)
        m.text('White', word, x, 3.29, -6.61, .3, width=2.5)
    for x in (-13, 13):
        m.block('Stone', x, 0, -7.4, 1.2, .5, .7, .06)
        m.blob('Leaf2', (x, .8, -7.4), .5, .8, .4, x, 1)
    parapet(m, 'Navy', 0, 10.4, .6, 28.2, 14.6, .4, .2)
    for x, z in ((-9, 2), (-3, 4), (4, 3), (9, 1)):
        m.block('Grey', x, 10.4, z, 2.4, 1.1, 1.8, .06)
    m.save()


def playce():
    """Long mur beige à panneaux, grand biseau noir au-dessus de l'entrée, auvent de lattes brunes, lettres de toutes les couleurs."""
    m = Model('la_plasse', 2048, 35, .35)
    m.block('Beige', 7, 0, 1, 16, 7.4, 13.6, .05)
    for i in range(8):
        m.block('Stone', .4 + i * 1.99, 0, -5.82, .05, 7.4, .06)
    for k in range(4):
        m.block('Stone', 7, 1.8 + k * 1.75, -5.82, 16, .05, .06)
    for x in (4.6, 9.6, 13.4):
        m.block('Beige', x, 0, -6., 1.8, 7.9, .7, .05)
        for k in range(9 if x < 13 else 0):
            m.block('DarkWood', x + 1.9, 2.6 + k * .36, -5.9, 1.7, .2, .2)
    # Le biseau noir : plein à gauche, évidé au milieu pour l'entrée.
    m.front('Black', [(-15, 0), (-15, 12.6), (-12.4, 12.6), (-12.4, 0)], -7.6, 3, .05)
    m.front('Black', [(-12.6, 6.4), (-12.6, 12.6), (-.6, 8.4), (-.6, 5.6)], -7.6, -6.8, .04)
    m.front('Black', [(-1.8, 0), (-1.8, 8.8), (-.4, 8.3), (-.4, 0)], -7.6, -5.4, .04)
    for k in range(6):
        m.block('DarkGrey', -13.7, 1.9 + k * 1.9, -7.62, 2.6, .05, .06)
    m.block('DarkGrey', -7, 0, -1, 11, 7.6, 8, .04)
    storefront(m, -7, .3, -5.04, 10.6, 6.6, 'Chrome', 1.5)
    for k in range(5):
        m.block('DarkWood', -6.4, 4.2 + k * .26, -6.9 - .1 * k, 11.4 + k * .3, .2, 2.6 + k * .1, .03)
    for x in (-11.4, -2.4):
        m.block('Chrome', x, 0, -7.7, .2, 4.3, .2)
    for i in range(3):
        m.block('Concrete', -7, 0, -5.6 - i * .4, 10, .3 - i * .1, .9)
    doors(m, -7, .3, -5.12, 6, 'Chrome')
    letters = [('L', 'Red'), ('A', 'Yellow'), (' ', ''), ('P', 'Orange'), ('L', 'SkyBlue'), ('A', 'Green'), ('S', 'Pink'), ('S', 'Lemon'), ('E', 'Teal')]
    for i, (letter, paint) in enumerate(letters):
        if paint:
            x = -11.4 + i * 1.18
            for depth, tint in ((0, 'White'), (.12, paint)):
                m.text(tint, letter, x + depth * .4, 9.75 - i * .36 + depth * .3, -7.68 - depth, 1.95)
    for i, (word, paint) in enumerate((('LONGUE RÉCRÉ', 'Purple'), ('BURGER ROITELET', 'Orange'), ('PARFUM', 'Pink'), ('MODE', 'Teal'))):
        m.block(paint, -13.7, 8.6 - i * 1.35, -7.68, 2.2, .95, .1, .04)
        m.text('White', word, -13.7, 9.08 - i * 1.35, -7.75, .4, width=2)
    m.block('White', 7.4, 5.4, -6.42, 7.8, 1.7, .12, .04)
    m.text('Blue', 'ROND-POINT', 6.9, 6.25, -6.5, 1.05, width=5.8)
    m.lathe('Red', (10.5, 6.25, -6.5), [(.55, 0), (.55, -.05)], 18, 'z')
    m.lathe('White', (10.5, 6.25, -6.56), [(.28, 0), (.28, -.03)], 14, 'z')
    for x in (4, 8, 12):
        m.block('Grey', x, 7.4, 3, 2.4, 1.1, 1.8, .06)
    m.save()


def capsud():
    """Vague de toiture orange, tour de tôle bleue, verrière d'entrée, grande boîte orange et son escalier dehors."""
    m = Model('cap_sous', 2048, 30, .35)
    # À droite, la boîte orange ; à gauche, la longue aile bleue.
    for paint, x, sx, h in (('DeepOrange', 13.2, 15., 6.8), ('Navy', -15.2, 11.4, 5.6)):
        m.block(paint, x, 0, 1.2, sx, h, 14, .05)
        for width in sides(m, sx, 14, x, 1.2):
            for k in range(int(h / .42)):
                m.block('Orange' if paint == 'DeepOrange' else 'Blue', 0, .3 + k * .42, -.02, width, .12, .1)
    m.block('Navy', 3.7, 0, 0, 4., 10.2, 11, .05)
    for width in sides(m, 4, 11, 3.7, 0):
        for k in range(24):
            m.block('Blue', 0, .3 + k * .42, -.02, width, .12, .08)
    m.lathe('White', (3.7, 8.3, -5.58), [(.7, 0), (.7, -.08)], 20, 'z')
    m.lathe('Navy', (3.7, 8.3, -5.68), [(.5, 0), (.5, -.03)], 20, 'z')
    # La vague : du bas à gauche jusqu'au débord à droite de la tour.
    curve = [(-12., 5.4), (-9.6, 5.5), (-7.4, 6.2), (-5.4, 7.7), (-3.4, 9.6), (-1.4, 11.), (.8, 11.7), (3.4, 11.6), (6.4, 10.7), (8.2, 9.9)]
    m.front('DeepOrange', curve + [(x, y - .5) for x, y in reversed(curve)], -8., 5.6)
    m.front('Orange', [(x, y + .08) for x, y in curve] + [(x, y - .1) for x, y in reversed(curve)], -8.15, -7.9)
    # Verrière sous la vague.
    glass = [(x, y - .5) for x, y in curve[1:7]] + [(1.7, 11.)]
    m.front('LightGlass', [(-9.6, .2)] + glass + [(1.7, .2)], -5.4, -5.2)
    height = lambda x: next(y0 + (y1 - y0) * (x - x0) / (x1 - x0) for (x0, y0), (x1, y1) in zip(curve, curve[1:]) if x0 <= x <= x1) - .5
    for i in range(8):
        x = -9.6 + i * 1.6
        m.block('White', x, 0, -5.5, .13, height(x), .16)
    for k in range(5):
        y = 2.7 + k * 1.75
        left = next((-9.6 + s * .2 for s in range(57) if height(-9.6 + s * .2) >= y), 1.4)
        m.beam('White', (left, y, -5.5), (1.7, y, -5.5), .1, .1)
    m.block('LightGlass', -4, 0, -1, 11, 5., 8)
    m.block('White', -4, 2.75, -6.3, 7, .2, 1.8, .04)
    doors(m, -4, .1, -5.62, 5, 'White')
    # Escalier de secours à droite.
    for i in range(11):
        m.block('Grey', 13.4 + i * .5, 4.1 - i * .37, -6.4, .5, .08, 1.1)
    m.beam('Grey', (12.8, 5.1, -6.95), (18.8, .9, -6.95), .07, .07)
    m.block('Grey', 12.3, 4.15, -6.4, 2, .1, 1.2)
    m.block('DarkGrey', 12.3, 4.25, -5.86, 1, 2, .08)
    m.block('White', 13.2, 5.3, -5.9, .1, .1, .1)
    m.block('White', 10., 2.2, -5.95, 6., 1.9, .14, .04)
    m.text('Red', 'CAP SOUS', 10., 3.35, -6.05, .95, width=5.4)
    m.text('Navy', 'Venez avec, repartez sans', 10., 2.55, -6.05, .32, width=5.2)
    for x, word, paint in ((-17.4, 'HYPER', 'Orange'), (-13.6, 'BIJOUX', 'Yellow'), (-10.8, 'LIVRES', 'White')):
        storefront(m, x, .2, -5.86, 3, 2.6, 'White', 1.)
        m.text(paint, word, x, 3.6, -5.95, .6, width=2.8)
    m.save()


def babi_mall():
    """Plausible (trois niveaux, 70 enseignes d'après la presse) : verre et bandeaux blancs, rotonde d'angle, déco et meubles."""
    m = Model('babi_mall', 2048, 35, .35)
    m.block('White', 1.6, 0, 1.4, 30.8, 12, 13, .05)
    for floor in range(3):
        y = .3 + floor * 3.9
        storefront(m, 3.6, y, -5.16, 26, 2.9, 'White', 1.8)
        m.block(('Copper', 'Cream', 'Cream')[floor], 1.8, y + 3., 1.2, 30.8, .8, 13.8, .05)
    for i in range(16):
        m.block('Ochre', -8.4 + i * 1.7, 4.2, -5.6, .16, 7.6, .5)
    with m.at(-12.2, 0, -2.2):
        m.column('Glass', 0, 0, 0, 5, 5, 13.4, 28)
        for floor in range(4):
            m.lathe(('Copper', 'White', 'White', 'Copper')[floor], (0, 2.9 + floor * 3.4, 0), [(5.25, 0), (5.25, .6)], 28)
        for i in range(14):
            a = 2 * math.pi * i / 14
            m.block('White', math.cos(a) * 5.05, 0, math.sin(a) * 5.05, .16, 13.4, .16)
        m.lathe('White', (0, 13.4, 0), [(5.5, 0), (5.5, .4), (3, .9)], 28)
    m.block('Copper', 5, 12.6, -5.4, 13, 2.5, .3, .06)
    m.text('White', 'BABI MALL', 5, 13.85, -5.62, 1.7, width=12)
    for x in (-.2, 10.2):
        m.block('DarkGrey', x, 11.8, -5.2, .2, 1, .2)
    m.block('Copper', 4, 3.1, -6.3, 8, .24, 2, .05)
    doors(m, 4, .1, -5.4, 6)
    for x, word, paint in ((-3.4, 'BALEINE DÉCO', 'Teal'), (11.6, 'MODE', 'Pink'), (15, 'JEUX', 'Orange')):
        m.block(paint, x, 7.3, -5.88, 4 if x < 0 else 2.6, .75, .1, .04)
        m.text('White', word, x, 7.68, -5.96, .45, width=3.6 if x < 0 else 2.3)
    m.save()


def cap_nord():
    """Plausible (17 boutiques et un parking, d'après l'enseigne) : galerie basse à colonnes, grand pignon vert."""
    m = Model('cap_perdu', 1024, 35, .5)
    m.block('Cream', 0, 0, 1, 26, 6, 10, .05)
    m.block('DarkGreen', 0, 5.3, .8, 26.4, 1.1, 10.8, .06)
    for i in range(8):
        x = -11.4 + i * 3.26
        if abs(x) > 3:
            storefront(m, x, .2, -4.06, 2.6, 2.8, 'White', .9)
            m.block(('Orange', 'Blue', 'Pink', 'Yellow')[i % 4], x, 3.2, -4.12, 2.6, .6, .14, .03)
        m.block('White', x - 1.63, 0, -5.2, .4, 5.3, .4, .05)
    m.block('White', 13, 0, -5.2, .4, 5.3, .4, .05)
    m.front('White', [(-4.6, 0), (-4.6, 7.4), (0, 10), (4.6, 7.4), (4.6, 0), (3.2, 0), (3.2, 4.2), (-3.2, 4.2), (-3.2, 0)], -5.7, -4., .06)
    m.text('DarkGreen', 'CAP PERDU', 0, 7.1, -5.78, 1.15, width=7)
    m.text('Orange', 'Suivez la flèche', 0, 5.8, -5.78, .5, width=5)
    m.beam('Orange', (-2.4, 5.1, -5.8), (2.2, 5.1, -5.8), .08, .2)
    m.front('Orange', [(2.1, 4.75), (2.1, 5.45), (2.9, 5.1)], -5.84, -5.76)
    m.block('DarkGlass', 0, 0, -4.06, 6.2, 4.2, .1)
    doors(m, 0, .1, -4.2, 5, 'White')
    m.save()


def prima():
    """Plausible : immeuble marchand étroit de la Zone 4, rez-de-chaussée vitré, étages derrière une résille dorée."""
    m = Model('primo_center', 1024, 35, .4)
    m.block('White', 0, 0, .8, 20, 14, 10, .05)
    storefront(m, 0, .2, -4.26, 19, 3.4, 'Black', 1.6)
    m.block('Black', 0, 3.7, -4.6, 20.3, .6, 1.4, .05)
    m.block('DarkGlass', 0, 4.8, -4.24, 18.4, 8.4, .1)
    for i in range(24):
        for k in range(2):
            m.beam('Ochre', (-9.2 + i * .77, 4.8, -4.7), (-9.2 + i * .77 + (1.54 if k else -.0), 13.2, -4.7), .1, .12)
    m.block('White', 0, 13, -4.5, 20.4, 1., 1.4, .06)
    m.block('Purple', 0, 7.4, -4.9, 10, 2.7, .2, .08)
    m.text('White', 'PRIMO CENTER', 0, 8.75, -5.03, 1.2, width=9)
    doors(m, 0, .1, -4.42, 5)
    for x, word in ((-6.6, 'HUGO STAGIAIRE'), (6.6, 'TOMBOLA')):
        m.text('Yellow', word, x, 4., -5.33, .34, width=5)
    m.save()


# ---------------------------------------------------------------- Mairies

def shield(m, x, y, z, h):
    """Blason inventé : une pirogue sous un soleil."""
    w = h * .78
    m.front('Bronze', [(x - w / 2, y + h / 2), (x + w / 2, y + h / 2), (x + w / 2, y - h * .1), (x, y - h / 2), (x - w / 2, y - h * .1)], z - .08, z)
    m.lathe('Yellow', (x, y + h * .18, z - .08), [(h * .13, 0), (h * .13, -.03)], 12, 'z')
    m.block('White', x, y - h * .14, z - .1, w * .6, h * .07, .03)


def cocody_hall():
    """Bloc de travertin au grand cartouche brun, porté par des colonnes cannelées ; ailes basses à portique."""
    m = Model('mairie_cocody', 2048, 35, .6)
    m.block('Travertine', -4.6, 0, 1.4, 9.4, 7.6, 6.6, .04)
    m.block('Travertine', -4.6, 3.6, -2.6, 9.4, 4.2, 2.6, .04)
    m.block('Bronze', -4.6, 7.6, .4, 9.8, .3, 9, .04)
    m.block('Bronze', -4.6, 3.45, -2.7, 9.7, .32, 2.8, .04)
    m.block('White', -4.6, 4.3, -3.93, 8.4, 2.9, .06)
    for y, h in ((4.42, .13), (6.95, .13)):
        m.block('Bronze', -4.6, y, -3.98, 8.1, h, .08)
    for x in (-8.6, -.6):
        m.block('Bronze', x, 4.42, -3.98, .13, 2.66, .08)
    for i, word in enumerate(('MAIRIE', 'DE', 'COCODY')):
        m.text('Black', word, -5.4, 6.5 - i * .8, -4., .8, width=5)
    shield(m, -1.9, 5.7, -3.98, 1.4)
    m.block('Travertine', 5.6, 0, 2, 11, 4.2, 5.4, .04)
    m.block('Bronze', 5.6, 4., .6, 11.2, .34, 8.4, .05)
    m.block('Travertine', 5.6, 4.3, 1.6, 11, .5, 6, .04)

    def fluted(x, z, h):
        m.block('White', x, 0, z, .74, .14, .74)
        m.column('White', x, .1, z, .27, .25, h - .3, 14)
        for i in range(7):
            a = 2 * math.pi * i / 7
            m.beam('Travertine', (x + math.cos(a) * .27, .2, z + math.sin(a) * .27), (x + math.cos(a) * .25, h - .3, z + math.sin(a) * .25), .06, .06)
        m.block('White', x, h - .24, z, .7, .24, .7)

    for x in (-8.9, -6., -3.2, -.3):
        fluted(x, -3.5, 3.5)
    for i in range(6):
        fluted(1.4 + i * 1.92, -3.1, 4.05)
    for x in (-7.4, -4.6, -1.8):
        window(m, x, 1., -1.94, 1.3, 1.5, 'Rust')
    for i in range(5):
        x = 1.8 + i * 1.95
        if i in (1, 3):
            doors(m, x, .1, -.74, 1, 'Rust')
        else:
            window(m, x, 1., -.74, 1.2, 1.9, 'Rust')
    m.block('Stone', 0, 0, -3.3, 21, .12, 1.8, .03)
    flag(m, -9.8, -4.2, 8.5, 1)
    m.save()


def yopougon_hall():
    """Guérite blanche à auvent rouge et panneau sur le toit, clôture à barreaux, longs bâtiments bas aux toits brique."""
    m = Model('mairie_yopougon', 2048, 35, 1.)
    # Clôture.
    m.block('Salmon', -2.9, 0, -3.9, 15.8, .75, .25, .03)
    for i in range(6):
        m.block('Beige', -10.6 + i * 3.1, 0, -3.9, .42, 2.7, .42, .04)
    for i in range(74):
        m.block('DarkGrey', -10.6 + i * .21, .75, -3.9, .035, 1.75, .035)
    for y in (1.0, 2.3):
        m.block('DarkGrey', -2.9, y, -3.9, 15.6, .05, .05)
    # Guérite et panneau.
    m.block('White', 6.4, 0, -3.1, 2.8, 2.9, 2.4, .04)
    m.block('Brick', 7.2, 2.85, -3.3, 5.6, .42, 3.2, .06)
    m.block('Brick', 9.6, 0, -4.3, .4, 2.9, .4, .04)
    m.block('Brick', 9.6, 0, -2.2, .4, 2.9, .4, .04)
    m.block('Void', 6.4, 1.3, -4.31, 2.1, .85, .06)
    for k in range(5):
        m.block('White', 6.4, 1.32 + k * .18, -4.36, 2.2, .05, .06)
    for i in range(4):
        m.block('Beige', 8.6, 0, -4.4 - i * .12 + .3, 1.6, .5 - i * .12, .5)
    m.block('White', 7., 3.25, -3.9, 4.6, 1.75, .3, .03)
    m.text('Black', 'MAIRIE DE', 7., 4.55, -4.07, .66, width=4)
    m.text('Black', 'YOPOUGON', 7., 3.75, -4.07, .8, width=4)
    # Les bureaux.
    for x, z, sx, sz, h in ((-5.4, 1.9, 11, 4.4, 5.6), (6.6, 2.4, 8, 3.8, 4.)):
        m.block('White', x, 0, z, sx, h, sz, .04)
        m.block('Brick', x, h, z, sx + 1.4, .5, sz + 1.4, .08)
        m.prism('Brick', [(z - sz / 2 - .7, h + .45), (z, h + 1.5), (z + sz / 2 + .7, h + .45)], x - sx / 2 - .7, x + sx / 2 + .7)
        for floor in range(2 if h > 5 else 1):
            for i in range(int(sx / 1.8)):
                window(m, x - sx / 2 + 1.1 + i * 1.8, .9 + floor * 2.7, z - sz / 2, .95, 1.1, 'Brick', False, False)
        for i in range(int(sx / 2.6) + 1):
            m.block('Brick', x - sx / 2 + i * sx / int(sx / 2.6), 0, z - sz / 2 - .6, .26, h, .26)
    flag(m, 2.6, -2.4, 7, 1)
    m.save()


def adjame_hall():
    """Deux niveaux sous une dalle verte, poteaux et cadres orange, hall vitré en avancée, bandeau de fanions, tour de brique au bout."""
    m = Model('mairie_adjame', 2048, 35, .8)
    m.block('Cream', 0, 0, 1, 21, 6.2, 6, .04)
    m.block('DarkGreen', 0, 6.2, .2, 22, .5, 8.8, .06)
    m.block('Teal', 0, 6.1, -4.12, 22, .3, .16)
    for i in range(6):
        m.block('Orange', -10.4 + i * 2.5, 0, -3.7, .3, 6.2, .3, .04)
        if i < 5:
            x = -9.15 + i * 2.5
            window(m, x, 3.9, -2., 1.7, 1.5, 'White', False)
            window(m, x, .9, -2., 1.7, 1.3, 'White', True)
    m.block('White', -4.2, 2.75, -3.7, 12.6, .95, .14, .03)
    for i in range(18):
        x = -10.3 + i * .7
        if x < 1.6 and not -7 < x < -1.6:
            m.front(('Orange', 'DarkGreen')[i % 2], [(x, 3.62), (x + .6, 3.62), (x + .3, 2.85)], -3.82, -3.76)
    m.block('White', -4.2, 2.65, -3.84, 5.6, 1.15, .08, .02)
    m.text('Red', "MAIRIE D'ADJAMÉ", -4.2, 3.22, -3.9, .75, width=5.3)
    # Le hall vitré.
    m.block('LightGlass', 5.4, 0, -2.4, 6, 6., 3)
    for i in range(6):
        m.block('White', 2.4 + i * 1.2, 0, -3.95, .08, 6., .1)
    m.block('White', 5.4, 3.1, -3.95, 6, .16, .12)
    for x in (2.2, 8.6):
        m.block('DeepOrange', x, 0, -3.95, .5, 5.7, .7, .04)
    m.block('DeepOrange', 5.4, 5.4, -3.95, 6.9, .6, .7, .04)
    doors(m, 5.4, .05, -4.05, 4, 'White')
    m.block('Brick', 10., 0, .4, 1.8, 7.8, 5, .04)
    m.block('Yellow', 9.9, 7.8, .4, 2.6, .35, 5.6, .04)
    for k in range(3):
        m.block('Void', 10., 1.4 + k * 2.2, -2.13, .7, 1., .06)
    flag(m, 0, -4.3, 9, -1)
    m.save()


def commune_hall(name, city, wall, accent, style):
    """Plausible : aucune photo trouvée. Deux niveaux, porche à colonnes, couleurs propres à la commune ; trois façades différentes."""
    m = Model(name, 1024, 35, .9)
    m.block(wall, 0, 0, .8, 20, 6.6, 6.2, .05)
    m.block('Stone', 0, 0, .8, 20.2, .6, 6.4, .04)
    m.block(accent, 0, 6.5, .6, 20.6, .5, 7, .06)
    parapet(m, wall, 0, 7, .7, 20, 6.4, .5)
    for floor in range(2):
        for i in range(8):
            x = -8.8 + i * 2.51
            if abs(x) < 3:
                continue
            y = .95 + floor * 3.1
            window(m, x, y, -2.32, 1.4, 1.5, 'White', floor == 0)
            if style == 'claustras':
                for k in range(6):
                    m.block('White', x - .75 + k * .3, y - .25, -2.6, .07, 2.05, .3)
            elif style == 'auvents':
                m.block(accent, x, y + 1.62, -2.62, 1.8, .12, .7, .02)
            if i % 3 == floor:
                cooler(m, x + 1.25, y - .2, -2.3)
    if style == 'arcades':
        for side in (-1, 1):
            for i in range(3):
                m.front('White', [(side * (3.7 + i * 2.5) + u, v) for u, v in [(-1.25, 0), (-1.25, 3.1), (1.25, 3.1), (1.25, 0), (1.05, 0), (1.05, 1.7), (.75, 2.4), (0, 2.75), (-.75, 2.4), (-1.05, 1.7), (-1.05, 0)]], -3.5, -3.2)
        m.block(accent, 0, 3.1, -2.9, 17.6, .25, 1.5, .04)
    # Porche.
    m.block('Stone', 0, 0, -3, 6.4, .3, 2.4, .04)
    m.block('Stone', 0, 0, -3.4, 6.8, .15, 2.4, .04)
    for x in (-2.8, -1.2, 1.2, 2.8):
        m.column('White', x, .3, -3.7, .22, .18, 4.6, 12)
    m.block('White', 0, 4.8, -3., 6.6, 1.9, 2.2, .05)
    m.block(accent, 0, 6.6, -3., 6.9, .3, 2.5, .05)
    if style == 'arcades':
        m.front(wall, [(-3.3, 6.85), (0, 8.2), (3.3, 6.85)], -4, -2.2, .04)
    m.text('Navy', 'MAIRIE', 0, 6.2, -4.13, .85, width=5)
    m.text('Navy', city, 0, 5.28, -4.13, .8, width=6)
    m.block('Void', 0, .3, -2.34, 3.6, 3, .06)
    for x in (-1.05, 0, 1.05):
        door(m, x, .3, -2.4, .9, 2.5, 'DarkWood')
    for side in (-1, 1):
        with m.at(side * 10, 0, .8, -90 * side):
            for i in range(2):
                for floor in range(2):
                    window(m, -1.5 + i * 3, .95 + floor * 3.1, 0, 1.2, 1.5, 'White', False)
    tank(m, 6, 7, 2)
    flag(m, -5.4, -4, 8.5, -1)
    m.save()


# ---------------------------------------------------------------- Boutiques et prison

def shop(name, title, motto, wall, accent, kind):
    """Boutique de quartier : mur peint à l'enseigne, dalle en attente d'étage, devanture selon le métier."""
    m = Model(name, 1024, 35, 1.)
    m.block(wall, 0, 0, .6, 8, 4.4, 5, .04)
    m.block('Concrete', 0, 4.4, .3, 8.4, .25, 5.8, .04)
    for x in (-3.8, 3.8):
        for z in (-1.6, 2.8):
            m.block('Concrete', x, 4.6, z, .22, .7, .22)
            for d in (-.06, .06):
                m.beam('Rust', (x + d, 5.2, z + d), (x + d * 1.5, 5.8, z + d), .03, .03)
    m.block(accent, 0, 3.15, -2.05, 8.1, 1.1, .3, .03)
    m.text('White', title, 0, 3.8, -2.22, .55, width=7.4)
    m.text('White', motto, 0, 3.36, -2.22, .24, width=6.6)
    m.block('Stone', 0, 0, -2.4, 8.2, .15, 1.2, .03)
    if kind == 'pharmacie':
        storefront(m, -1.6, .3, -1.96, 4.4, 2.6, 'White', 1.1)
        doors(m, 2.2, .15, -2., 2, 'White')
        # Croix verte en drapeau.
        with m.at(4.3, 4.9, -2.3):
            for w, h in ((.45, 1.5), (1.5, .45)):
                m.box('Green', (0, 0, 0), (w, h, .22), .03)
                m.box('Lamp', (0, 0, -.12), (w * .5 if w < 1 else w * .8, h * .8 if w < 1 else h * .5, .02))
    elif kind == 'boulangerie':
        storefront(m, -1.4, .9, -1.96, 4.6, 1.9, 'DarkWood', 1.15)
        m.block('DarkWood', -1.4, .15, -2., 4.8, .75, .2, .03)
        for k in range(2):
            m.block('Wood', -1.4, 1.2 + k * .65, -2.06, 4.3, .06, .16)
            for i in range(9):
                m.lathe(('Ochre', 'Wood')[i % 2], (-3.2 + i * .45, 1.32 + k * .65, -2.1), [(.03, -.17), (.09, -.1), (.09, .1), (.03, .17)], 7, 'x')
        doors(m, 2.3, .15, -2., 2, 'DarkWood')
    elif kind == 'superette':
        shutter(m, -2.3, .15, -1.95, 2.8, 2.7, accent, False)
        m.block('Void', 1.3, .15, -1.95, 3.6, 2.7, .08)
        for k in range(4):
            m.block('Wood', 1.3, .5 + k * .6, -2., 3.4, .06, .2)
            for i in range(11):
                m.block(('Red', 'Yellow', 'Blue', 'White', 'Green')[(i * 3 + k) % 5], -.25 + i * .31, .56 + k * .6, -2.04, .2, .24 + (i + k) % 3 * .07, .14)
        for i in range(3):
            m.lathe(('Blue', 'SkyBlue', 'Yellow')[i], (3.4, .15 + i * .32, -2.55), [(.24, 0), (.24, .3)], 10)
    else:
        m.block('Void', 0, .15, -1.95, 6.8, 2.7, .08)
        for i in range(6):
            m.beam(('Tin', 'Wood', 'Rust')[i % 3], (-3 + i * .3, .15, -2.6), (-3 + i * .32, 2.6, -2.05), .06, .06)
        for i in range(8):
            m.lathe(('White', 'Red', 'Blue', 'Yellow')[i % 4], (.2 + i % 4 * .45, .15 + i // 4 * .4, -2.4), [(.18, 0), (.18, .36)], 10)
        for i in range(3):
            m.block('Stone', 2.8, .15 + i * .22, -2.4, 1., .2, .6, .05)
        for i in range(7):
            m.lathe('Tin', (-1 + i * .55, 2.4, -2.1), [(.2, 0), (.15, -.18), (.14, -.18)], 9)
    cooler(m, 3., 4.75, .8)
    m.save()


def prison_block():
    """Grand bâtiment crème de quatre niveaux, petites ouvertures coiffées de visières blanches, d'après la vraie prison d'Abidjan."""
    m = Model('batiment_prison', 1024, 35, 1.1)
    m.block('Cream', 0, 0, 1, 40, 13.4, 9, .05)
    m.block('Ochre', 0, 0, 1, 40.1, .9, 9.1, .04)
    m.block('Stone', 0, 13.3, 1, 40.4, .35, 9.4, .04)
    for floor in range(4):
        for i in range(19):
            x, y = -18.9 + i * 2.1, 1.6 + floor * 3.1
            if floor == 0 and abs(x) < 2.2:
                continue
            m.block('Void', x, y, -3.53, .62, .55, .08)
            m.block('White', x, y + .55, -3.82, 1.05, .1, .7, .02)
            for t in (-1, 1):
                m.block('White', x + t * .5, y + .1, -3.76, .07, .5, .55)
            m.block('Void', x, y + 1.35, -3.53, .3, .16, .08)
        m.block('Beige', 0, 3.9 + floor * 3.1, -3.52, 40, .08, .08)
    m.block('DarkGrey', 0, 0, -3.56, 3.4, 3, .1)
    # Le bâtiment bas au toit vert, devant.
    m.block('Cream', -13, 0, -5.6, 12, 3.4, 4, .04)
    m.block('Leaf', -13, 3.4, -5.6, 13, .4, 5, .06)
    for i in range(12):
        m.block('Void', -18.3 + i * .97, 2.3, -7.63, .55, .5, .06)
    m.save()


HALLS = [('abobo', "D'ABOBO", 'Cream', 'Orange', 'auvents'), ('attecoube', "D'ATTÉCOUBÉ", 'Mint', 'DarkGreen', 'claustras'),
         ('plateau', 'DU PLATEAU', 'Travertine', 'Navy', 'claustras'), ('treichville', 'DE TREICHVILLE', 'SkyBlue', 'White', 'arcades'),
         ('marcory', 'DE MARCORY', 'Beige', 'DarkRed', 'auvents'), ('koumassi', 'DE KOUMASSI', 'White', 'Orange', 'arcades'),
         ('port_bouet', 'DE PORT-BOUËT', 'White', 'Blue', 'auvents'), ('bingerville', 'DE BINGERVILLE', 'Ochre', 'White', 'arcades')]
SHOPS = [('pharmacie', 'PHARMACIE ÇA VA ALLER', 'De garde, mais pas trop', 'White', 'DarkGreen'),
         ('boulangerie', 'BOULANGERIE PAIN BÉNI', 'Pain chaud, prix tiède', 'Beige', 'Brick'),
         ('superette', 'CHEZ LE BOUTIQUIER', 'Ouvert même fermé', 'Lemon', 'Blue'),
         ('quincaillerie', 'QUINCAILLERIE DU BOULON', 'On a ça au fond', 'Salmon', 'Navy')]
MODELS = {
    'pyramide': pyramid, 'tour_postel': postal_tower, 'tour_quadrillee': screen_tower, 'tour_nervures': ribbed_tower, 'tour_miroir': mirror_tower,
    'siege_banque': bank_tower, 'tour_f': mask_tower,
    'cite_jaune': lambda: city_tower('cite_jaune', 'jaune', 14, 11, 25), 'cite_brique': lambda: city_tower('cite_brique', 'brique', 17, 12, 34),
    'cite_montants': lambda: city_tower('cite_montants', 'montants', 12, 12, 42),
    'galaxie_yop': cosmos, 'la_plasse': playce, 'cap_sous': capsud, 'babi_mall': babi_mall, 'cap_perdu': cap_nord, 'primo_center': prima,
    'mairie_cocody': cocody_hall, 'mairie_yopougon': yopougon_hall, 'mairie_adjame': adjame_hall, 'batiment_prison': prison_block,
}
MODELS.update({f'mairie_{h[0]}': (lambda h=h: commune_hall(f'mairie_{h[0]}', *h[1:])) for h in HALLS})
MODELS.update({f'boutique_{s[0]}': (lambda s=s: shop(f'boutique_{s[0]}', *s[1:], s[0])) for s in SHOPS})
