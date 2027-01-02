"""Les objets des métiers célèbres : le chevalet, la boîte aux lettres, la scène, le studio, le tournage, le cinéma et les appareils de la maison.

Usage : python Outils/blender/celebrite.py [nom ...]    (tout, sans nom)
Mêmes règles et mêmes outils que meubles.py : une matière unie par couleur, sans texture, l'avant vers -z.
"""
import math
import sys

import numpy as np

import meubles
from meubles import smooth, turn

ALL = {}


def item(function):
    ALL[function.__name__] = function
    return function


@item
def easel(m):
    """Un chevalet d'atelier, sa toile en cours et sa palette."""
    lean = turn(x=-9)

    def at(x, y, z=0.):
        """Un point du plan de la toile, un peu penchée en arrière."""
        p = lean @ np.array((x, y, z))
        return p[0], p[1], p[2] + .02

    def board(color, y, z, w, h, d, r):
        """Une planche dans ce plan, de sa base à son sommet : soft() tourne autour du milieu."""
        cx, cy, cz = at(0, y + h / 2, z)
        m.soft(color, cx, cy - h / 2, cz, w, h, d, r, lean, seg=1)

    for side in (-1, 1):
        m.tube('chene', [at(side * .33, .0), at(side * .2, .95), at(side * .07, 1.78)], [.02, .019, .016], 8)
        m.soft('noir', *np.array(at(side * .33, 0)) * (1, 0, 1), .05, .02, .05, .008, seg=1)
    m.tube('chene', [(0, 0, .44), (0, .9, .27), (0, 1.62, .25)], [.02, .018, .015], 8)
    m.soft('noir', 0, 0, .44, .05, .02, .05, .008, seg=1)
    m.tube('chene', [at(0, .5), at(0, 1.92)], [.017, .015], 8)
    for y, w in ((.46, .6), (1.3, .36)):
        board('chene', y, .012, w, .045, .03, .008)
    board('chene', .68, -.06, .74, .035, .12, .01)
    board('chene', 1.44, -.03, .09, .06, .08, .012)
    for side in (-1, 1):
        m.lathe('laiton', smooth([(0, 0), (.02, 0), (.022, .012), (.012, .02), (0, .02)], .004, 1), *at(side * .024, 1.47, -.07), lean @ turn(x=-90), 10)

    # La toile : un soir sur la lagune, encore à moitié peint.
    w, tall, foot = .82, .72, .715
    board('blanc', foot, -.04, w, tall, .034, .006)

    def paint(color, outline, rank=1):
        points = [at(a, foot + b, -.058 - .0012 * rank) for a, b in outline]
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(outline, outline[1:] + outline[:1]))
        m.keep(color, points, [tuple(range(len(points)))[::-1 if area > 0 else 1]], weld=0)

    def disc(cx, cy, r, n=20):
        return [(cx + r * math.cos(2 * math.pi * k / n), cy + r * math.sin(2 * math.pi * k / n)) for k in range(n)]

    a, top = w / 2 - .03, tall - .03
    paint('soir', [(-a, .3), (a, .3), (a, top), (-a + .1, top), (-a, top - .05)])
    paint('jaune', [(-a, .3), (a, .3), (a, .42), (.1, .46), (-.15, .41), (-a, .45)], 2)
    paint('orange', disc(.13, .46, .085), 3)
    paint('lagune', [(-a, .1), (-.2, .07), (.05, .11), (.24, .2), (a, .24), (a, .31), (-a, .31)], 4)
    for k, (cx, cy, wide) in enumerate(((.13, .27, .15), (.1, .235, .1), (.15, .205, .06), (-.24, .25, .1), (-.3, .18, .07))):
        paint('orange' if k < 3 else 'ciel', [(cx - wide / 2, cy), (cx + wide / 2, cy + .003), (cx + wide / 2 - .01, cy + .014), (cx - wide / 2 + .01, cy + .012)], 5)
    # Une pirogue et son pêcheur.
    paint('terre', [(-.19, .2), (.06, .2), (.09, .235), (.03, .222), (-.16, .222), (-.22, .24)], 6)
    paint('noir', [(-.08, .22), (-.04, .22), (-.045, .31), (-.075, .31)], 6)
    paint('noir', disc(-.06, .325, .019, 12), 6)
    paint('noir', [(-.02, .15), (-.014, .15), (-.07, .4), (-.076, .4)], 7)
    # Le palmier du premier plan.
    paint('terre', [(-.315, .1), (-.285, .1), (-.268, .5), (-.286, .5)], 7)
    for k in range(7):
        angle = math.radians(-20 + k * 37)
        tip = (-.277 + .1 * math.cos(angle), .5 + .09 * math.sin(angle) - .012)
        side = (-.014 * math.sin(angle), .014 * math.cos(angle))
        paint('plante', [(-.277 - side[0], .5 - side[1]), ((-.277 + tip[0]) / 2 - side[0] * 1.6, (.5 + tip[1]) / 2 + .02 - side[1] * 1.6), tip,
                         ((-.277 + tip[0]) / 2 + side[0] * 1.6, (.5 + tip[1]) / 2 + .02 + side[1] * 1.6), (-.277 + side[0], .5 + side[1])], 8)

    # La palette et les pinceaux, posés sur la tablette.
    flat = turn(x=-78, y=14)
    outline = [(.15 * math.cos(t) * (1 - .14 * math.sin(t)), .1 * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 23)[:-1]]
    px, py, pz = .2, .74, -.15
    under, over = [flat @ np.array((u, v, .006)) for u, v in outline], [flat @ np.array((u, v, -.006)) for u, v in outline]
    n = len(outline)
    faces = [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(k, k + n, (k + 1) % n + n, (k + 1) % n) for k in range(n)]
    m.keep('acajou', under + over, faces, (px, py, pz))
    for k, color in enumerate(('rouge', 'jaune', 'ciel', 'emeraude', 'blanc')):
        u, v = .1 * math.cos(.4 + k * .62), .062 * math.sin(.4 + k * .62)
        spot = flat @ np.array((u, v, .008)) + np.array((px, py, pz))
        m.lathe(color, smooth([(.02, 0), (.017, .008), (.006, .012), (0, .012)], .004, 1), *spot, flat @ turn(x=90), 9)
    for k, color in enumerate(('rouge', 'ciel', 'laiton')):
        x = -.3 + k * .05
        m.tube('noyer', [(x, .735, -.1), (x + .17, .738, -.115 - k * .01)], [.005, .0065], 6)
        m.tube('inox', [(x + .17, .738, -.115 - k * .01), (x + .2, .738, -.118 - k * .01)], .0075, 6)
        m.tube(color, [(x + .2, .738, -.118 - k * .01), (x + .225, .738, -.12 - k * .01), (x + .24, .738, -.121 - k * .01)], [.009, .008, .002], 6)


@item
def boite_lettres(m):
    """La boîte aux lettres d'une maison : son poteau, son couvercle arrondi et son petit drapeau."""
    m.soft('gris', 0, 0, 0, .34, .05, .34, .015)
    m.soft('noyer', 0, .04, .02, .085, .94, .085, .012, seg=1)
    for z, y in ((-.12, .86), (.16, .86)):
        m.tube('noyer', [(0, .68, .02 + .03 * np.sign(z)), (0, y + .09, z)], .018, 7)
    m.soft('noyer', 0, .94, .02, .22, .035, .46, .01, seg=1)

    # Le corps : une arche poussée d'avant en arrière.
    half, side, n = .135, .15, 11
    arch = [(-half, 0), (-half, side)] + [(-half * math.cos(t), side + half * math.sin(t)) for t in np.linspace(0, math.pi, n)[1:-1]] + [(half, side), (half, 0)]
    count, near, far = len(arch), -.235, .25

    def shell(color, grow, a, b, lift=0.):
        points = [(x * grow, .975 + lift + y * grow, z) for z in (a, b) for x, y in arch]
        faces = [(k, k + count, (k + 1) % count + count, (k + 1) % count) for k in range(count)]
        m.keep(color, points, faces + [tuple(range(count))[::-1], tuple(range(count, 2 * count))])

    shell('rouge', 1., near, far)
    shell('blanc', 1.05, near - .012, near + .022, -.004)
    shell('rouge', .9, near - .022, near, .012)
    shell('blanc', 1.05, far - .03, far + .006, -.004)
    # La fente, la poignée et une lettre qui dépasse.
    m.soft('noir', 0, 1.135, near - .024, .17, .02, .012, .004, seg=1)
    m.slab('blanc', -.01, 1.145, near - .03, .13, .004, .09, turn(x=10), 0)
    m.slab('ciel', .035, 1.1495, near - .05, .02, .001, .02, turn(x=10), 0)
    m.tube('laiton', [(-.03, 1.06, near - .024), (-.03, 1.06, near - .05), (.03, 1.06, near - .05), (.03, 1.06, near - .024)], .006, 6)
    # Le drapeau levé : il y a du courrier.
    m.lathe('laiton', smooth([(0, 0), (.022, 0), (.022, .02), (0, .02)], .004, 1), half, 1.1, -.02, turn(z=-90), 10)
    m.soft('jaune', half + .024, 1.09, -.02, .012, .27, .022, .004, seg=1)
    m.soft('jaune', half + .024, 1.27, .03, .012, .09, .12, .004, seg=1)


# ---------------------------------------------------------------- Scène, studio, tournage et cinéma

def rect(cx, cy, w, h):
    return [(cx - w / 2, cy - h / 2), (cx + w / 2, cy - h / 2), (cx + w / 2, cy + h / 2), (cx - w / 2, cy + h / 2)]


def round_plate(cx, cy, r, n=24):
    return [(cx + r * math.cos(2 * math.pi * k / n), cy + r * math.sin(2 * math.pi * k / n)) for k in range(n)]


def truss(m, a, b, r=.16, color='inox'):
    """Une poutre de concert : quatre tubes et leurs croisillons."""
    a, b = np.array(a, float), np.array(b, float)
    along = (b - a) / np.linalg.norm(b - a)
    side = np.cross(along, (0, 0, 1))
    other = np.cross(along, side)
    corners = [side * i * r + other * j * r for i, j in ((1, 1), (-1, 1), (-1, -1), (1, -1))]
    for c in corners:
        m.tube(color, [a + c, b + c], .028, 6)
    count = max(2, int(np.linalg.norm(b - a) / .5))
    for k in range(count):
        p, q = a + (b - a) * k / count, a + (b - a) * (k + 1) / count
        for i in range(4):
            m.tube(color, [p + corners[i], q + corners[(i + 1) % 4]], .014, 5)


def spot(m, x, y, z, tilt, color, r=.13):
    """Un projecteur suspendu, son faisceau coloré vers le bas et l'avant."""
    rot = turn(x=tilt)
    m.tube('noir', [(x - r - .03, y, z), (x - r - .03, y + .2, z), (x + r + .03, y + .2, z), (x + r + .03, y, z)], .012, 5)
    m.lathe('noir', smooth([(0, .2), (r * .7, .2), (r, .08), (r, -.14), (r * .86, -.14), (r * .86, -.1), (0, -.1)][::-1], .01, 1), x, y, z, rot, 14)
    m.lathe(color, [(0, -.12), (r * .84, -.12)][::-1], x, y, z, rot, 14)


def speakers(m, x, z, count=3, y=0.):
    """Une pile d'enceintes de concert."""
    for k in range(count):
        base = y + k * .78
        m.soft('noir', x, base, z, .92, .75, .7, .03)
        for cx, cy, r in ((-.2, .36, .17), (.2, .36, .17), (0, .64, .07)):
            m.plate('graphite', round_plate(x + cx, base + cy, r), z - .353)
            m.plate('gris', round_plate(x + cx, base + cy, r * .42), z - .357)


@item
def scene_concert(m):
    """Le fond d'une scène : les poutres, l'écran de lumière, les projecteurs et les enceintes."""
    for side in (-1, 1):
        truss(m, (side * 4.55, 0, .1), (side * 4.55, 4.7, .1))
        speakers(m, side * 3.85, -.2)
        m.soft('noir', side * 4.55, 0, .1, .7, .06, .7, .02)
    truss(m, (-4.7, 4.55, .1), (4.7, 4.55, .1))
    m.soft('noir', 0, .75, .3, 6.5, 3.35, .14, .03)
    m.plate('tour', rect(0, 2.42, 6.3, 3.14), .222)
    # L'image : un soleil sur la lagune et les barres du son.
    m.plate('violet', rect(0, 1.55, 6.3, 1.4), .218)
    m.plate('soir', round_plate(0, 2.5, .86, 36), .214)
    m.plate('jaune', round_plate(0, 2.5, .6, 32), .21)
    heights = (.5, .9, .7, 1.3, 1., 1.55, .8, 1.2, .6, 1.05, .75, 1.4, .95, .6)
    for k, tall in enumerate(heights):
        m.plate('neon' if k % 2 else 'rose', rect(-2.86 + k * .44, .92 + tall / 2, .26, tall), .206)
    for k, color in enumerate(('jaune', 'neon', 'rose', 'lumiere', 'rose', 'neon', 'jaune')):
        spot(m, -3 + k, 4.2, -.05, 28, color)


@item
def plancher_scene(m):
    """Le plancher noir, au ras du sol, avec son bord de lumière."""
    m.soft('noir', 0, 0, 0, 9, .03, 4.4, .01, seg=1, bottom=False)
    for z in (-2.16, 2.16):
        m.soft('neon', 0, .01, z, 8.9, .035, .05, .01, seg=1, bottom=False)
    for x in (-4.46, 4.46):
        m.soft('neon', x, .01, 0, .05, .035, 4.3, .01, seg=1, bottom=False)
    for x in range(-3, 4, 2):
        m.soft('graphite', x, .03, 0, .02, .002, 4.2, .0009, seg=1, bottom=False)


@item
def micro_pied(m):
    """Un micro sur son pied droit."""
    m.lathe('noir', smooth([(0, 0), (.15, 0), (.15, .02), (.02, .04), (0, .04)], .01, 1), n=20)
    m.tube('chrome', [(0, .03, 0), (0, 1.42, 0)], .011, 8)
    m.tube('noir', [(0, 1.4, .02), (0, 1.5, -.06)], [.02, .024], 10)
    m.ball('gris', 0, 1.525, -.08, .038, detail=2)
    m.tube('noir', [(0, 1.4, .02), (.05, 1.2, .05), (.04, .5, .05), (.12, .02, .14), (.5, .008, .3)], .006, 5)


@item
def podium_mode(m):
    """Un podium de défilé, blanc et bordé de lumière."""
    m.soft('blanc', 0, 0, 0, 2.4, .04, 9, .012, seg=1, bottom=False)
    for x in (-1.14, 1.14):
        m.soft('lumiere', x, .01, 0, .06, .045, 8.8, .01, seg=1, bottom=False)
    m.soft('laiton', 0, .01, -4.44, 2.3, .045, .06, .01, seg=1, bottom=False)


@item
def table_mixage(m):
    """La grande table de mixage d'un studio, ses curseurs, ses écrans et ses deux enceintes."""
    lean = turn(x=-12)
    for side in (-1, 1):
        m.soft('noyer', side * 1.2, 0, .02, .09, .98, .86, .02)
    m.soft('graphite', 0, .66, .02, 2.34, .14, .8, .02)
    m.soft('noir', 0, .8, .0, 2.3, .05, .74, .012, lean, seg=1)

    def on(x, z, lift=.03):
        q = lean @ np.array((x, lift, z))
        return q[0], q[1] + .825, q[2]

    for k in range(20):
        x = -1.02 + k * .107
        m.slab('gris', *on(x, -.12, .026), .012, .004, .34, lean, 0)
        m.slab('blanc' if k % 4 else 'rouge', *on(x, -.22 + (k * 7 % 11) * .02, .03), .05, .022, .034, lean)
        for j, color in enumerate(('neon', 'jaune', 'orange')):
            m.lathe(color if (k + j) % 3 else 'gris', [(0, .02), (.016, .018), (.018, 0)][::-1], *on(x, .12 + j * .075, .026), lean, 8)
    for side in (-1, 1):
        m.soft('noir', side * .98, .96, .36, .34, .5, .3, .025)
        m.plate('jaune', round_plate(side * .98, 1.14, .1), .208)
        m.plate('graphite', round_plate(side * .98, 1.35, .045), .208)
    m.soft('noir', 0, 1.02, .38, 1.2, .56, .05, .015)
    m.plate('tour', rect(0, 1.3, 1.14, .5), .353)
    for row, color in enumerate(('neon', 'rose', 'jaune', 'feuille')):
        x = -.52
        for k in range(5):
            w = .1 + (k * 5 + row * 3) % 4 * .035
            m.plate(color, rect(x + w / 2, 1.46 - row * .11, w, .07), .35)
            x += w + .03
    m.tube('noir', [(0, .95, .4), (0, 1.1, .41)], .02, 6)


@item
def mur_mousse(m):
    """Le fond d'une cabine de chant : panneaux de mousse, et le micro suspendu avec son filtre."""
    m.soft('noyer', 0, 0, .12, 3.2, 2.4, .12, .02)
    for row in range(4):
        for k in range(6):
            color = 'graphite' if (row + k) % 2 else 'nuit'
            m.soft(color, -1.3 + k * .52, .16 + row * .55, .03, .48, .5, .08, .03, seg=1)
            for j in range(4):
                m.soft(color, -1.3 + k * .52, .2 + row * .55 + j * .115, -.02, .46, .05, .05, .02, seg=1)
    m.tube('noir', [(1.2, 2.3, .05), (1.1, 2.34, -.7), (.1, 2.3, -1.35), (0, 1.96, -1.4)], .016, 7)
    m.lathe('chrome', smooth([(0, 0), (.035, 0), (.042, .05), (.042, .17), (.03, .2), (0, .2)], .01, 1), 0, 1.68, -1.4, None, 14)
    m.lathe('noir', smooth([(0, 0), (.036, 0), (.04, .1), (0, .1)], .01, 1), 0, 1.88, -1.4, None, 12)
    m.tube('noir', [(.1 * math.cos(t), 1.62 + .1 * math.sin(t), -1.24) for t in np.linspace(0, 2 * math.pi, 21)[:-1]], .008, 6, closed=True)
    m.plate('graphite', round_plate(0, 1.62, .096), -1.24)
    m.tube('noir', [(.09, 1.68, -1.24), (.07, 1.8, -1.34), (.02, 1.92, -1.4)], .006, 5)


@item
def vitre_studio(m):
    """La vitre entre la cabine et la régie, avec son voyant rouge."""
    m.soft('noyer', 0, 0, 0, 4, .95, .18, .02)
    m.soft('noyer', 0, 2.2, 0, 4, .25, .18, .02)
    for x in (-1.93, 0, 1.93):
        m.soft('noyer', x, .9, 0, .14, 1.35, .18, .02)
    for x in (-.97, .97):
        m.soft('verre', x, .95, 0, 1.8, 1.25, .03, .006, seg=1)
    m.soft('noir', 0, 2.25, -.1, .7, .15, .05, .015)
    m.soft('rouge', 0, 2.275, -.128, .62, .1, .02, .008, seg=1)


@item
def camera_cine(m):
    """Une caméra de cinéma sur son chariot et ses rails."""
    for x in (-.34, .34):
        m.tube('inox', [(x, .05, -1.5), (x, .05, 1.5)], .025, 8)
    for k in range(7):
        m.soft('chene', 0, 0, -1.35 + k * .45, .9, .03, .1, .008, seg=1)
    m.soft('graphite', 0, .13, .1, .8, .05, .9, .02)
    for x in (-.34, .34):
        for z in (-.25, .45):
            m.lathe('noir', smooth([(0, -.025), (.07, -.025), (.07, .025), (0, .025)], .006, 1), x, .12, z, turn(z=90), 14)
    for a in (90, 210, 330):
        t = math.radians(a)
        m.tube('noir', [(.3 * math.cos(t), .18, .1 + .3 * math.sin(t)), (.05 * math.cos(t), 1.14, .1 + .05 * math.sin(t))], [.022, .028], 8)
    m.lathe('inox', smooth([(0, 0), (.1, 0), (.1, .06), (.05, .12), (0, .12)], .01, 1), 0, 1.13, .1, None, 16)
    m.soft('noir', 0, 1.27, .12, .2, .26, .46, .03)
    m.soft('graphite', .13, 1.3, .14, .07, .2, .34, .02)
    m.lathe('noir', smooth([(0, 0), (.075, 0), (.075, .2), (.09, .22), (.09, .3), (0, .3)], .008, 1), 0, 1.4, -.1, turn(x=-90), 18)
    m.lathe('ciel', [(.078, .303), (0, .303)], 0, 1.4, -.1, turn(x=-90), 18)
    m.soft('noir', 0, 1.3, -.46, .34, .24, .1, .02, seg=1)
    for x in (-.075, .075):
        m.lathe('graphite', smooth([(0, -.035), (.13, -.035), (.13, .035), (0, .035)], .01, 1), 0, 1.64, .12 + x * 1.9, turn(z=90), 20)
    m.tube('noir', [(.1, 1.2, .25), (.2, 1.14, .5), (.22, 1.13, .62)], .014, 7)
    m.soft('noir', -.2, 1.5, .1, .03, .14, .22, .01, seg=1)
    m.soft('neon', -.218, 1.515, .1, .006, .11, .19, .002, seg=1)


@item
def projecteur_cine(m):
    """Un gros projecteur de tournage sur son pied, volets ouverts."""
    for a in (90, 210, 330):
        t = math.radians(a)
        m.tube('noir', [(.36 * math.cos(t), .02, .36 * math.sin(t)), (0, .55, 0)], .016, 7)
    m.tube('inox', [(0, .3, 0), (0, 1.9, 0)], [.022, .016], 8)
    lean = turn(x=14)
    m.lathe('graphite', smooth([(0, -.2), (.2, -.2), (.24, -.1), (.24, .16), (.2, .18), (.2, .14), (0, .14)], .015, 1), 0, 2.05, 0, lean @ turn(x=-90), 20)
    m.lathe('lumiere', [(.2, .15), (0, .15)], 0, 2.05, 0, lean @ turn(x=-90), 20)
    for a in range(4):
        t = math.pi / 2 * a
        q = lean @ np.array((.25 * math.cos(t), .25 * math.sin(t), -.26))
        m.soft('noir', q[0], 2.05 + q[1] - (.14 if a % 2 == 0 else .01), q[2], .02 if a % 2 == 0 else .3, .28 if a % 2 == 0 else .02, .2, .006, lean, seg=1)
    m.tube('noir', [(-.27, 2.05, 0), (-.27, 1.85, 0), (.27, 1.85, 0), (.27, 2.05, 0)], .014, 6)


@item
def chaise_realisateur(m):
    """La chaise pliante du réalisateur, toile rouge."""
    for z in (-.2, .2):
        m.tube('chene', [(-.27, .02, z), (.27, .52, z)], .016, 7)
        m.tube('chene', [(.27, .02, z + .02), (-.27, .52, z + .02)], .016, 7)
    for x in (-.28, .28):
        m.soft('chene', x, 0, 0, .035, .03, .5, .008, seg=1)
        for z in (-.22, .22):
            m.tube('chene', [(x, .5, z), (x, .74 if z < 0 else 1.06, z)], .016, 7)
        m.soft('chene', x, .73, 0, .06, .025, .5, .008, seg=1)
    m.cloth('rouge', [[(x, .53 - .03 * (1 - (x / .27) ** 2), z) for x in np.linspace(-.27, .27, 7)] for z in (-.22, 0, .22)])
    m.cloth('rouge', [[(x, y, .22 + .03 * (1 - (x / .28) ** 2)) for x in np.linspace(-.28, .28, 7)] for y in (.84, .95, 1.06)])


@item
def decor_salon(m):
    """Un faux salon : un mur peint, une fenêtre sur un faux soir, et les étais qui tiennent le tout."""
    m.soft('emeraude', 0, 0, .2, 5, 2.7, .08, .01, seg=1)
    m.soft('blanc', 0, 0, .14, 5, .14, .05, .01, seg=1)
    for side in (-1, 1):
        m.tube('chene', [(side * 2.3, 2.2, .24), (side * 2.3, .04, .9)], .03, 6)
        m.soft('chene', side * 2.3, 0, .55, .09, .05, .8, .01, seg=1)
    m.soft('blanc', -1.1, .95, .14, 1.5, 1.35, .06, .015, seg=1)
    m.plate('soir', rect(-1.1, 1.62, 1.34, 1.2), .106)
    m.plate('tour', [(-1.77, 1.03), (-.43, 1.03), (-.43, 1.35), (-.7, 1.35), (-.7, 1.6), (-.95, 1.6), (-.95, 1.28), (-1.2, 1.28), (-1.2, 1.75), (-1.45, 1.75), (-1.45, 1.3), (-1.77, 1.3)], .102)
    for x in (-1.1,):
        m.soft('blanc', x, 1.02, .09, .04, 1.2, .03, .008, seg=1)
    for side in (-1, 1):
        m.cloth('rubis', [[(-1.1 + side * (.95 + .04 * math.cos(k * 1.9)) + dx * .1, y, .07 + .03 * math.sin(k * 1.9)) for k, dx in enumerate(range(-2, 3))] for y in (.7, 1.5, 2.4)])
    m.tube('laiton', [(-2.2, 2.42, .07), (0, 2.42, .07)], .018, 7)
    m.soft('laiton', 1.15, 1.35, .13, .95, .7, .05, .015, seg=1)
    m.plate('lin', rect(1.15, 1.7, .83, .58), .1)
    m.plate('orange', round_plate(1.3, 1.78, .12), .096)
    m.plate('plante', [(.78, 1.45), (1.52, 1.45), (1.3, 1.66), (1.1, 1.54), (.95, 1.7)], .094)
    m.soft('noyer', 1.15, .8, .02, 1.3, .05, .3, .01)
    for k, color in enumerate(('rouge', 'ciel', 'jaune', 'blanc', 'violet')):
        m.soft(color, .68 + k * .09, .85, .02, .07, .26 - .03 * (k % 3), .2, .006, seg=1)


@item
def plateau_direct(m):
    """Le bureau d'une émission, devant ses panneaux lumineux."""
    for k, (x, color) in enumerate(((-1.75, 'violet'), (0, 'ciel'), (1.75, 'violet'))):
        m.soft('noir', x, 0, .95, 1.66, 2.7, .12, .03)
        m.plate(color, rect(x, 1.4, 1.52, 2.5), .886)
        for j in range(5):
            m.plate('neon' if (j + k) % 2 else 'rose', rect(x, .45 + j * .48, 1.52, .05), .882)
    m.plate('jaune', round_plate(0, 1.95, .4, 30), .878)
    m.plate('rouge', round_plate(0, 1.95, .3, 30), .874)
    m.plate('blanc', [(-.1, 1.8), (.17, 1.95), (-.1, 2.1)], .87)
    bend = lambda p: np.array((p[0], p[1], p[2] + .18 * (p[0] / 1.4) ** 2))
    m.soft('blanc', 0, 0, -.25, 2.8, .82, .6, .05, cells=(10, 1, 1), form=bend)
    m.soft('noyer', 0, .82, -.25, 3., .05, .74, .02, cells=(10, 1, 1), form=bend)
    m.soft('neon', 0, .36, -.56, 2.6, .05, .03, .01, cells=(10, 1, 1), form=bend)
    for x in (-.7, .7):
        m.tube('noir', [(x, .87, -.2), (x, 1.05, -.28)], .008, 6)
        m.ball('noir', x, 1.07, -.29, .025, detail=1)
        m.lathe('verre', [(.03, 0), (.035, .11)], x + .2, .87, -.2, None, 10)


@item
def grand_ecran(m):
    """Le grand écran d'un cinéma entre ses rideaux : un taxi sur un pont, au soleil couchant."""
    m.soft('tour', 0, 0, .25, 9.4, 4.8, .12, .02)
    m.plate('blanc', rect(0, 2.75, 7.1, 3.3), .182)
    m.plate('soir', rect(0, 3.05, 6.9, 2.5), .178)
    m.plate('jaune', round_plate(1.3, 2.6, .6, 32), .174)
    m.plate('lagune', rect(0, 1.55, 6.9, .72), .17)
    m.plate('tour', [(-3.45, 1.9), (-2.9, 1.9), (-2.9, 2.9), (-2.55, 2.9), (-2.55, 2.3), (-2.1, 2.3), (-2.1, 3.3), (-1.75, 3.3), (-1.75, 2.1), (-1.2, 2.1), (-1.2, 1.85), (-3.45, 1.85)], .168)
    m.plate('noir', rect(0, 1.98, 6.9, .1), .166)
    for k in range(7):
        m.plate('noir', rect(-3 + k, 1.6, .1, .7), .164)
    m.plate('orange', rect(.1, 2.18, 1., .24), .162)
    m.plate('orange', [(-.2, 2.3), (.36, 2.3), (.24, 2.52), (-.1, 2.52)], .16)
    m.plate('verre', [(-.12, 2.32), (.28, 2.32), (.2, 2.48), (-.06, 2.48)], .158)
    for x in (-.2, .4):
        m.plate('noir', round_plate(x, 2.07, .1), .156)
    for side in (-1, 1):
        m.cloth('rubis', [[(side * (3.75 + .18 * k) - side * .0, y, .1 + .07 * math.sin(k * 1.7)) for k in range(6)] for y in (.02, 2.3, 4.6)][::side])
    m.cloth('rubis', [[(x, y, .06 + .05 * math.sin(x * 4)) for x in np.linspace(-4.7, 4.7, 48)] for y in (4.35, 4.8)])
    m.soft('laiton', 0, 4.32, .05, 9.4, .05, .06, .015, seg=1)


@item
def fauteuil_cine(m):
    """Un fauteuil de cinéma rouge, avec son porte-gobelet."""
    m.seat('rubis', 0, .36, -.04, .52, .14, .5, .05)
    m.soft('rubis', 0, .42, .24, .54, .72, .13, .05, turn(x=-8), crown=.02)
    for x in (-.32, .32):
        m.soft('noir', x, 0, .04, .07, .6, .46, .02)
        m.soft('noyer', x, .6, .0, .09, .04, .48, .015)
    m.lathe('noir', smooth([(.03, 0), (.045, 0), (.045, .05), (.036, .05), (.034, .01)], .004, 1), .32, .62, -.2, None, 12)


@item
def comptoir_popcorn(m):
    """Le comptoir du cinéma et sa machine à pop-corn."""
    m.soft('rouge', 0, 0, 0, 2.6, .95, .8, .03)
    for k in range(7):
        m.soft('blanc', -1.14 + k * .38, .1, -.395, .16, .76, .03, .01, seg=1)
    m.soft('noyer', 0, .95, 0, 2.7, .05, .9, .02)
    m.soft('rouge', -.7, 1., .05, .8, .18, .6, .02)
    m.soft('verre', -.7, 1.18, .05, .74, .62, .54, .01, seg=1)
    m.soft('rouge', -.7, 1.8, .05, .8, .14, .6, .03)
    m.soft('laiton', -.7, 1.94, .05, .5, .05, .4, .015, seg=1)
    for k in range(46):
        a, r = k * 2.4, .3 * math.sqrt((k % 23 + .5) / 23)
        m.ball('mousse' if k % 3 else 'lumiere', -.7 + r * math.cos(a), 1.22 + (k // 23) * .07 + .1 * (1 - r / .3), .05 + r * .75 * math.sin(a), .045, detail=1)
    for k in range(4):
        x = .15 + k * .26
        m.lathe('blanc' if k % 2 else 'rouge', [(.0, 0), (.055, 0), (.085, .2), (.07, .2)], x, 1., -.1, None, 12)
        for j in range(4):
            m.ball('lumiere', x + .035 * math.cos(j * 1.57), 1.21, -.1 + .035 * math.sin(j * 1.57), .035, detail=1)
    m.soft('noir', .9, 1., .2, .34, .26, .1, .015, turn(x=-10), seg=1)


@item
def affiche_cine(m):
    """Une affiche éclairée dans son cadre, devant la porte."""
    m.soft('noir', 0, 0, 0, .9, .05, .5, .02)
    for x in (-.38, .38):
        m.soft('laiton', x, .03, 0, .05, 2., .08, .015, seg=1)
    m.soft('noir', 0, .35, 0, .86, 1.66, .1, .02)
    m.plate('lumiere', rect(0, 1.18, .76, 1.54), -.052)
    m.plate('nuit', rect(0, 1.2, .7, 1.4), -.055)
    m.plate('soir', round_plate(0, 1.45, .25, 24), -.058)
    m.plate('tour', [(-.35, .9), (.35, .9), (.35, 1.2), (.2, 1.2), (.2, 1.38), (.06, 1.38), (.06, 1.16), (-.1, 1.16), (-.1, 1.5), (-.24, 1.5), (-.24, 1.18), (-.35, 1.18)], -.061)
    m.plate('blanc', rect(0, .76, .54, .09), -.064)
    m.plate('jaune', rect(0, .63, .36, .04), -.064)
    for k in range(7):
        m.ball('lumiere', -.36 + k * .12, 2.02, -.02, .025, detail=1)


@item
def tribune_pleine(m):
    """Quatre rangs de tribune, avec des supporters de toutes les couleurs."""
    for k in range(4):
        m.soft('gris', 0, 0, -.9 + k * .62, 8, .34 + k * .36, .6, .015, seg=1)
        m.soft('orange' if k % 2 else 'blanc', 0, .34 + k * .36, -.9 + k * .62, 7.9, .04, .36, .01, seg=1)
    shirts = ('orange', 'blanc', 'feuille', 'orange', 'jaune', 'ciel', 'rouge', 'rose')
    for k in range(4):
        for j in range(11):
            if (k * 5 + j * 3) % 7 == 0:
                continue
            x, y, z = -3.6 + j * .72 + .12 * math.sin(j * 5 + k), .36 + k * .36, -.86 + k * .62
            skin = ('terre', 'marron', 'noyer')[(j + k) % 3]
            m.soft(shirts[(j * 3 + k * 5) % 8], x, y + .02, z, .36, .5, .24, .09, seg=1)
            m.ball(skin, x, y + .66, z, .115, 1.15, 1)
            if (j + k) % 3 == 0:
                for side in (-1, 1):
                    m.tube(skin, [(x + side * .18, y + .44, z), (x + side * .26, y + .9, z - .05)], .04, 5)


# ---------------------------------------------------------------- À la maison

@item
def home_studio(m):
    """Un petit studio chez soi : le clavier à pads, l'écran, le micro et son filtre, et deux enceintes."""
    for x in (-.7, .7):
        m.soft('noyer', x, 0, 0, .05, .72, .56, .012, seg=1)
    m.soft('chene', 0, .72, 0, 1.5, .04, .66, .012)
    m.soft('noir', 0, .76, .2, .2, .02, .16, .008, seg=1)
    m.tube('noir', [(0, .77, .22), (0, .96, .23)], .018, 7)
    m.soft('noir', 0, .92, .2, .72, .42, .035, .012, seg=1)
    m.plate('tour', rect(0, 1.13, .68, .38), .181)
    for row, color in enumerate(('neon', 'rose', 'jaune')):
        x = -.31
        for k in range(4):
            w = .08 + (k * 3 + row * 2) % 3 * .035
            m.plate(color, rect(x + w / 2, 1.24 - row * .1, w, .06), .178)
            x += w + .025
    for side in (-1, 1):
        m.soft('noir', side * .58, .76, .18, .2, .32, .2, .018, seg=1)
        m.plate('jaune', round_plate(side * .58, .88, .065, 18), .078)
        m.plate('graphite', round_plate(side * .58, 1.02, .03, 14), .078)
    m.soft('graphite', -.05, .76, -.14, .66, .035, .24, .01, seg=1)
    for row in range(2):
        for k in range(8):
            m.slab(('neon', 'rose', 'jaune', 'feuille')[(k + row * 3) % 4] if (k * 3 + row) % 4 else 'blanc', -.315 + k * .075, .795, -.19 + row * .09, .06, .01, .07)
    m.lathe('noir', smooth([(0, 0), (.06, 0), (.06, .02), (0, .03)], .006, 1), .58, .76, -.1, None, 14)
    m.tube('noir', [(.58, .78, -.1), (.6, 1.12, -.06), (.42, 1.2, -.2)], .01, 6)
    m.lathe('chrome', smooth([(0, 0), (.026, 0), (.03, .03), (.03, .1), (0, .12)], .006, 1), .4, 1.16, -.21, turn(x=20), 12)
    m.tube('noir', [(.33 + .06 * math.cos(t), 1.22 + .06 * math.sin(t), -.28) for t in np.linspace(0, 2 * math.pi, 17)[:-1]], .005, 5, closed=True)
    m.plate('graphite', round_plate(.33, 1.22, .057, 16), -.28)
    # Le casque posé.
    m.tube('rouge', [(-.62 + .09 * math.cos(t), .84 + .1 * math.sin(t), -.16) for t in np.linspace(-.2, math.pi + .2, 12)], .012, 7)
    for side in (-1, 1):
        m.lathe('noir', smooth([(0, -.02), (.045, -.02), (.045, .02), (0, .02)], .008, 1), -.62 + side * .09, .81, -.16, turn(z=90), 14)


@item
def ring_light(m):
    """Un anneau de lumière sur trépied, avec le téléphone au milieu."""
    for a in (90, 210, 330):
        t = math.radians(a)
        m.tube('noir', [(.3 * math.cos(t), .02, .3 * math.sin(t)), (0, .5, 0)], .013, 7)
        m.ball('noir', .3 * math.cos(t), .02, .3 * math.sin(t), .02, detail=1)
    m.tube('inox', [(0, .3, 0), (0, 1.22, 0)], [.018, .014], 8)
    ring = [(.22 * math.cos(t), 1.46 + .22 * math.sin(t), 0) for t in np.linspace(0, 2 * math.pi, 33)[:-1]]
    m.tube('blanc', ring, .034, 8, closed=True)
    m.tube('lumiere', [(x, y, -.02) for x, y, z in ring], .026, 8, closed=True)
    m.tube('noir', [(0, 1.22, 0), (0, 1.34, -.02)], .012, 6)
    m.soft('noir', 0, 1.34, -.02, .11, .22, .014, .006, seg=1)
    m.plate('ecran', rect(0, 1.45, .1, .2), -.0285)
    m.plate('rose', rect(0, 1.47, .09, .12), -.031)
    m.plate('rouge', round_plate(0, 1.375, .012, 12), -.031)


if __name__ == '__main__':
    for name in sys.argv[1:] or ALL:
        workshop = meubles.Workshop()
        ALL[name](workshop)
        workshop.save(name)
