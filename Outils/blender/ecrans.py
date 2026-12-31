"""Les écrans éteints : pour chaque télé et chaque ordinateur, une vitre sombre à poser devant les images allumées (HouseView.cs).

Usage : python Outils/blender/ecrans.py [nom ...]    (tout, sans nom) ; à relancer quand un écran de meubles.py ou de meubles_suite.py change.
"""
import sys

import numpy as np

import meubles
import meubles_suite
from meubles_luxe import Model

ALL = {**meubles.ALL, **meubles_suite.ALL}
SCREENS = ['desk', 'tv', 'giant_tv', 'projector', 'laptop', 'laptop_pro', 'gamer_laptop', 'pro_desk', 'all_in_one', 'creator_set', 'gamer_set'] + [n for n in ALL if n.startswith('tv_')]
GAP = .002
# De biais, l'image dépasserait derrière la vitre.
EDGE = .006
BEHIND = .012


class Recorder(meubles.Workshop):
    """Monte le meuble en notant où sont ses images."""

    def __init__(self):
        super().__init__()
        self.seen = {}

    def plate(self, color, outline, z, at=(0, 0, 0), rot=None):
        super().plate(color, outline, z, at, rot)
        turned = np.eye(3) if rot is None else rot
        key = tuple(np.round(at, 4)) + tuple(np.round(turned, 4).ravel())
        self.seen.setdefault(key, [np.array(at, float), turned, []])[2].extend((x, y, z) for x, y in outline)


def cover(name):
    import bpy
    shop = Recorder()
    ALL[name](shop)
    points = []
    graph = bpy.context.evaluated_depsgraph_get()
    graph.update()
    for _, thing in shop.parts:
        mesh = thing.evaluated_get(graph).to_mesh()
        points.append(np.array([v.co for v in mesh.vertices]))
    low, high = np.concatenate(points).min(0), np.concatenate(points).max(0)
    a, scale = low, np.ones(3)
    if name in meubles.SIZES:
        a, b = (np.array(v) for v in meubles.SIZES[name])
        scale = (b - a) / (high - low)
    model = Model()
    for at, rot, dots in shop.seen.values():
        dots = np.array(dots)
        (x0, y0, z), (x1, y1, _) = dots.min(0), dots.max(0)
        x0, y0, x1, y1 = x0 - EDGE, y0 - EDGE, x1 + EDGE, y1 + EDGE
        # Devant l'image, puis un bord qui revient derrière elle : de côté, rien ne brille.
        ring = [(x0, y0), (x0, y1), (x1, y1), (x1, y0)]
        def placed(depth):
            return (np.array([(x, y, depth) for x, y in ring]) @ rot.T + at - low) * scale + a
        front, back = placed(z - GAP), placed(z + BEHIND)
        faces = [(front[0], front[1], front[2]), (front[0], front[2], front[3])]
        for k in range(4):
            n = (k + 1) % 4
            faces += [(front[k], back[k], back[n]), (front[k], back[n], front[n])]
        model.flat('blanc' if name == 'projector' else 'ecran', faces)
    print(name, len(shop.seen), 'écran(s)')
    model.save('eteint_' + name)


def desk():
    """Le portable du bureau de départ, gris sur le modèle : pour lui, c'est l'image allumée que l'on pose."""
    model = Model()
    low, high = np.array((0, .774, .173)), np.array((0, .948, .251))
    away = np.array((0, .409, -.912))
    for k, (color, x0, x1, y0, y1) in enumerate((('ciel', -.171, .171, 0, 1), ('blanc', -.15, .02, .3, .9), ('ciel', -.135, .0, .68, .78), ('orange', -.15, .02, .1, .2), ('nuit', .05, .15, .15, .9))):
        p, q, r, t = (np.array((x, 0, 0)) + low + (high - low) * y + away * (.003 + k * .001) for x, y in ((x0, y0), (x0, y1), (x1, y1), (x1, y0)))
        model.flat(color, [(p, q, r), (p, r, t)])
    model.save('allume_desk')


if __name__ == '__main__':
    for one in sys.argv[1:] or SCREENS:
        desk() if one == 'desk' else cover(one)
