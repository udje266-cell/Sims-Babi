"""Arbres et palmiers."""
import math
import random

from mathutils import Vector

from atelier import Model


def limb(m, paint, points, radii, sides=8):
    """Tronc ou branche suivant une ligne brisée."""
    rings, faces = [], []
    for i, p in enumerate(points):
        p = Vector(p)
        ahead = (Vector(points[min(i + 1, len(points) - 1)]) - Vector(points[max(i - 1, 0)])).normalized()
        side = ahead.cross(Vector((0, 0, 1)) if abs(ahead.z) < .9 else Vector((1, 0, 0))).normalized()
        up = side.cross(ahead)
        rings += [tuple(p + (side * math.cos(a) + up * math.sin(a)) * radii[i]) for a in (2 * math.pi * k / sides for k in range(sides))]
    for i in range(len(points) - 1):
        faces += [(i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k) for k in range(sides)]
    faces += [tuple(range(sides)), tuple((len(points) - 1) * sides + k for k in range(sides))]
    m.mesh(paint, rings, faces)


def tree(name, seed):
    """Amandier des trottoirs : branches étalées, feuillage en étages."""
    m, r = Model(name, 512, 80, .3), random.Random(seed)
    limb(m, 'Bark', [(0, 0, 0), (.05, .7, .03), (.1, 1.7, -.04), (.04, 3.6, .02)], [.3, .19, .16, .09])
    for i in range(4):
        a = i * math.pi / 2 + .5
        limb(m, 'Bark', [(0, .5, 0), (math.cos(a) * .24, .12, math.sin(a) * .24), (math.cos(a) * .5, -.05, math.sin(a) * .5)], [.12, .1, .04], 6)
    for i in range(6):
        a, reach, h = i * 1.047 + r.uniform(-.25, .25), r.uniform(1.25, 1.75), 2.9 + i % 3 * .75
        end = (math.cos(a) * reach, h + .35, math.sin(a) * reach)
        limb(m, 'Bark', [(.07, h - .9, 0), (end[0] * .5, h - .1, end[2] * .5), end], [.1, .07, .04], 6)
        m.blob(('Leaf2', 'Leaf4', 'Leaf3')[i % 3], end, r.uniform(1., 1.2), .66, .3, seed + i)
    for i in range(12):
        a, reach = r.uniform(0, 6.28), r.uniform(1.6, 2.3)
        m.blob(('Leaf3', 'Leaf2')[i % 2], (math.cos(a) * reach, r.uniform(2.95, 4.6), math.sin(a) * reach), r.uniform(.35, .6), .75, .35, seed + 40 + i, 1)
    for i in range(3):
        a = i * 2.1 + seed
        m.blob(('Leaf3', 'Leaf2', 'Leaf3')[i], (math.cos(a) * .6, 4.6 + i * .35, math.sin(a) * .6), 1.25 - i * .12, .72, .28, seed + 20 + i)
    m.save()


def palm(name, seed, height):
    """Cocotier : stipe courbé, palmes découpées, noix."""
    m, r = Model(name, 512, 50, .2), random.Random(seed)
    lean = r.uniform(.5, .9)
    trunk = [(lean * (t ** 2), height * t, .15 * math.sin(t * 3)) for t in (i / 9 for i in range(10))]
    limb(m, 'Bark', trunk, [.24, .17, .15, .14, .135, .13, .125, .12, .12, .14], 8)
    top = Vector(trunk[-1])
    for i in range(1, 16):
        t = i / 17
        c = (lean * t * t, height * t, .15 * math.sin(t * 3))
        m.lathe('DarkWood', c, [(.165 - .035 * t, 0), (.175 - .035 * t, .03), (.15 - .035 * t, .06)], 8)
    for i in range(13):
        a = i * 2.399
        droop, length = .35 + (i % 4) * .28, 2.35 + r.uniform(-.2, .2)
        out, side = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        def spine(t):
            return top + out * (length * t * (1 - .13 * droop * t)) + Vector((0, (.75 - droop * .45) * t * 1.5 - droop * 2.1 * t * t, 0))
        paint = ('Leaf2', 'Leaf4', 'Leaf3')[i % 3]
        leaves, faces = [], []
        steps = 13
        for k in range(steps):
            t = .1 + .9 * k / steps
            p, q, tip = spine(t), spine(t + .062), spine(min(1.08, t + .16))
            width = .62 * math.sin(math.pi * min(1, t * .8 + .17)) ** .8
            for s in (-1, 1):
                end = tip + side * s * width - Vector((0, .2 * width + .1 * droop, 0))
                n = len(leaves)
                leaves += [tuple(p), tuple(q), tuple(end)] + [tuple(v - Vector((0, .004, 0))) for v in (p, q, end)]
                faces += [(n, n + 1, n + 2), (n + 5, n + 4, n + 3)] if s > 0 else [(n + 2, n + 1, n), (n + 3, n + 4, n + 5)]
        # Le repère du jeu est en miroir de celui de Blender : on tourne les faces à la main.
        m.mesh(paint, leaves, [f[::-1] for f in faces], recalc=False)
        limb(m, 'LightLeaf', [tuple(spine(t)) for t in (0, .3, .6, .95)], [.045, .03, .02, .008], 4)
    for i in range(5):
        a = i * 1.257
        m.blob('Ochre' if i % 2 else 'Leaf', tuple(top + Vector((math.cos(a) * .21, -.2, math.sin(a) * .21))), .15, 1.15, 0, 0, 1)
    m.save()


def giant():
    m, r = Model('fromager', 1024, 80, .3), random.Random(4)
    limb(m, 'Bark', [(0, 0, 0), (0, 2.5, 0), (.1, 6, .05), (0, 11, 0)], [1.05, .8, .66, .4], 12)
    for i in range(7):
        a = i * .898
        o = Vector((math.cos(a), 0, math.sin(a)))
        w = Vector((-math.sin(a), 0, math.cos(a))) * .13
        rim = [o * .5 + Vector((0, 4.2, 0)), o * .85 + Vector((0, 2.2, 0)), o * 1.25 + Vector((0, .9, 0)), o * 1.95, o * .3]
        points = [tuple(p + w * s) for s in (-1, 1) for p in rim]
        m.mesh('Bark', points, [(0, 1, 2, 3, 4), (5, 6, 7, 8, 9)] + [(k, (k + 1) % 5, 5 + (k + 1) % 5, 5 + k) for k in range(5)], .05, 1)
    for i in range(9):
        a, h = i * .72, 8.3 + i % 3 * 1.4
        end = (math.cos(a) * (3.6 - i % 3 * .6), h + 2.4, math.sin(a) * (3.6 - i % 3 * .6))
        limb(m, 'Bark', [(0, h - .8, 0), (end[0] * .45, h + .8, end[2] * .45), end], [.36, .24, .1], 7)
        m.blob(('Leaf4', 'Leaf2', 'Leaf3')[i % 3], end, r.uniform(1.9, 2.4), .66, .32, i, 2)
        m.blob(('Leaf2', 'Leaf4', 'Leaf2')[i % 3], (end[0] * .55, end[1] + .7, end[2] * .55), 1.7, .64, .32, 30 + i, 2)
    m.blob('Leaf3', (0, 13.8, 0), 2.6, .62, .5, 77, 2)
    m.save()


def bamboo():
    m, r = Model('bambou', 512, 50, .3), random.Random(8)
    for i in range(15):
        a, d = r.uniform(0, 6.28), r.uniform(.1, .85)
        foot = Vector((math.cos(a) * d, 0, math.sin(a) * d))
        out = foot.normalized() * r.uniform(.5, 1.7)
        h = r.uniform(5.6, 7.8)
        at = lambda t: foot + Vector((0, h * t, 0)) + out * t ** 2.4
        limb(m, ('Bamboo', 'LightLeaf', 'Bamboo')[i % 3], [tuple(at(t)) for t in (0, .35, .7, 1)], [.07, .062, .045, .015], 6)
        for k in range(1, 7):
            m.lathe('Leaf', tuple(at(k / 8)), [(.074 - k * .003, 0), (.074 - k * .003, .05)], 6)
        leaves, faces = [], []
        for k in range(16):
            t = r.uniform(.42, 1)
            p, b = at(t), r.uniform(0, 6.28)
            d1 = Vector((math.cos(b), r.uniform(-.5, .1), math.sin(b))) * r.uniform(.5, .85)
            w = Vector((-math.sin(b), 0, math.cos(b))) * .09
            n = len(leaves)
            leaves += [tuple(p), tuple(p + d1 * .4 + w), tuple(p + d1), tuple(p + d1 * .4 - w)]
            leaves += [tuple(Vector(v) - Vector((0, .004, 0))) for v in leaves[-4:]]
            faces += [(n, n + 1, n + 2, n + 3), (n + 7, n + 6, n + 5, n + 4)]
        m.mesh(('Leaf2', 'Leaf3')[i % 2], leaves, [f[::-1] for f in faces], recalc=False)
    m.save()


MODELS = {
    'arbre_0': lambda: tree('arbre_0', 1), 'arbre_1': lambda: tree('arbre_1', 5),
    'palmier_a': lambda: palm('palmier_a', 2, 5.), 'palmier_b': lambda: palm('palmier_b', 9, 4.2),
    'fromager': giant, 'bambou': bamboo,
}
