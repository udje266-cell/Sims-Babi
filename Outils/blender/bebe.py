"""Le bébé, couché sur le dos : grenouillère, bonnet, et rien d'autre à voir que le visage et les mains.

Usage : python Outils/blender/bebe.py    (module bpy ; fait « bebe », réveillé, « bebe_dort », les yeux fermés, et « couffin »)
Repère : la tête vers +x, le ventre vers le haut, posé sur y = 0. Il mesure 64 cm.
Le jeu recolore la matière « peau », puis « pastel » : la grenouillère et le bonnet.
"""
import math
import sys

import bpy  # avant bmesh, qui en dépend
import bmesh
import numpy as np
from mathutils import Vector

import meubles
from meubles_luxe import COLORS

COLORS.update(peau='#7A4B33', fonce='#2A1A14', levre='#8E4B42', pastel='#9CCBE0')

HEAD, SIDES = np.array((.185, .088, 0)), (-1, 1)


def limb(m, color, path, radii):
    """Un membre potelé : des boules serrées le long du chemin, à fondre ensuite."""
    count = 0
    for a, b, r, s in zip(path, path[1:], radii, radii[1:]):
        for t in np.linspace(0, 1, 5):
            m.ball(color, *(np.array(a) * (1 - t) + np.array(b) * t), r * (1 - t) + s * t, detail=2)
            count += 1
    return count


def face(m, is_asleep):
    m.ball('peau', *HEAD, .086, .93, detail=4, sx=1.03, sz=.98)
    # Joues rondes, menton, un tout petit nez.
    m.ball('peau', .150, .122, .036, .040, detail=3)
    m.ball('peau', .150, .122, -.036, .040, detail=3)
    m.ball('peau', .122, .117, 0, .030, detail=3, sz=1.2)
    m.ball('peau', .150, .135, 0, .032, detail=3)
    m.ball('peau', .166, .1655, 0, .0105, detail=3, sz=1.15)
    count = 6
    for s in SIDES:
        m.ball('peau', .178, .080, s * .086, .018, 1.1, detail=2, sz=.5)
        count += 1
    m.fuse('peau', count, .0036, 3200, 7)
    for s in SIDES:
        if is_asleep:
            m.tube('fonce', [(.1885 - .0055 * math.sin(math.pi * k / 8), .1650 - .010 * abs(k / 8 - (.35 if s > 0 else .35)) ** 1.6, s * (.020 + .028 * k / 8)) for k in range(9)], .0016, 6)
        else:
            m.ball('blanc', .187, .1545, s * .033, .0135, .62, detail=2, sx=1.0, sz=1.12)
            m.ball('noir', .1868, .1580, s * .0325, .0100, .62, detail=2)
            m.ball('blanc', .1905, .1640, s * .0325 + .003, .0022, detail=1)
        # Un sourcil à peine marqué.
        m.tube('fonce', [(.212 + .004 * math.sin(math.pi * k / 6), .1630 - .009 * (k / 6) ** 2, s * (.022 + .024 * k / 6)) for k in range(7)], [.0011, .0015, .0017, .0017, .0015, .0012, .0009], 5)
    # La bouche sourit.
    m.tube('levre', [(.1345 + .0075 * (2 * k / 10 - 1) ** 2, .1650 - .0060 * (2 * k / 10 - 1) ** 2, .017 * (2 * k / 10 - 1)) for k in range(11)], [.0012] + [.0026] * 9 + [.0012], 7)


def bonnet(m):
    """Une calotte coupée en biais, au bord roulé, avec son petit pompon."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1)
    size = np.array((.0955, .087, .0915))
    for v in bm.verts:
        v.co = np.array(v.co) * size + HEAD
    normal = np.array((.80, -.60, 0))
    middle = HEAD + normal * .012
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=Vector(middle), plane_no=Vector(normal), clear_inner=True)
    rim = [np.array(v.co) for v in bm.verts if v.is_boundary]
    m.keep_bmesh('pastel', bm, 80)
    along = np.array((.60, .80, 0))
    rim.sort(key=lambda p: math.atan2(p[2], (p - middle) @ along))
    m.tube('blanc', [tuple(p) for p in rim[::2]], .0075, 7, closed=True)
    m.ball('blanc', *(HEAD + np.array((.103, -.018, 0))), .017, detail=2)


def body(m):
    count = 0
    for x, y, r, sy, sz in ((.075, .072, .066, .92, 1.12), (.03, .074, .074, .95, 1.10), (-.02, .074, .078, .98, 1.08), (-.065, .068, .070, .95, 1.10)):
        m.ball('pastel', x, y, 0, r, sy, detail=3, sz=sz)
        count += 1
    for s in SIDES:
        count += limb(m, 'pastel', [(.085, .078, s * .062), (.075, .070, s * .125), (.128, .083, s * .158)], [.036, .031, .025])
        count += limb(m, 'pastel', [(-.085, .066, s * .045), (-.150, .112, s * .085), (-.235, .058, s * .070)], [.046, .040, .029])
        # Le pied fait partie de la grenouillère.
        m.ball('pastel', -.252, .070, s * .070, .027, 1.55, detail=3, sz=.95)
        count += 1
    m.fuse('pastel', count, .0058, 3000, 7)
    for s in SIDES:
        # Le poignet, puis un petit poing fermé.
        m.ball('blanc', .134, .0845, s * .162, .0285, 1, detail=2, sx=.8)
        m.ball('peau', .160, .090, s * .176, .0225, .95, detail=3, sx=1.1)
        for k in range(4):
            m.ball('peau', .176 - .003 * abs(k - 1.5), .108 - k * .0105, s * .176, .0078, detail=2)
        m.ball('peau', .160, .108, s * .164, .0075, detail=2, sx=1.5)
    # Le col, et trois boutons sur le ventre.
    m.lathe('blanc', [(.040, -.006), (.050, -.005), (.053, .002), (.050, .009), (.040, .010)], .108, .080, 0, meubles.turn(z=-90), 24, sx=.92, sz=1.05)
    for x in (.066, .026, -.016):
        y = .1405 if x > .05 else .1465 if x > 0 else .1520
        m.ball('blanc', x, y, 0, .0075, .5, detail=2)


def baby(name, is_asleep):
    m = meubles.Workshop()
    face(m, is_asleep)
    bonnet(m)
    body(m)
    m.save(name)


def basket(m):
    """Le couffin, pour un bébé qui n'a pas encore son lit : osier tressé, petit matelas, deux anses."""
    for k in range(7):
        y, w, d = .02 + k * .028, .33 + k * .010, .185 + k * .008
        m.tube('osier' if k % 2 else 'chene', [(w * math.cos(a), y, d * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 28, endpoint=False)], .0165, 6, closed=True)
    m.lathe('chene', [(0, .004), (.95, .004), (1, .02), (0, .03)], n=28, sx=.33, sz=.185)
    m.lathe('blanc', [(.98, .06), (1.0, .10), (.93, .125), (0, .13)], n=28, sx=.335, sz=.19)
    for s in SIDES:
        m.tube('chene', [(.12 * math.cos(a), .19 + .075 * math.sin(a), s * .237) for a in np.linspace(0, math.pi, 9)], .009, 6)


if __name__ == '__main__':
    baby('bebe', False)
    baby('bebe_dort', True)
    couffin = meubles.Workshop()
    basket(couffin)
    couffin.save('couffin')
