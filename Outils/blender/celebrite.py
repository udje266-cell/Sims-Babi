"""Les objets des métiers célèbres : le chevalet du peintre, et la boîte aux lettres devant chaque maison.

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


if __name__ == '__main__':
    for name in sys.argv[1:] or ALL:
        workshop = meubles.Workshop()
        ALL[name](workshop)
        workshop.save(name)
