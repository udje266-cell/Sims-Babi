"""Tontonya Karité, voiture de référence. Berline : 4,60 m de long, 1,78 m de large, 1,45 m de haut, empattement 2,70 m.
Dessin original : aucune calandre, aucun phare ni logo repris d'un vrai modèle.

    python -B Outils/blender/karite.py          # écrit karite.glb, karite_moyen.glb, karite_loin.glb
"""
import math
import os
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from carrosserie import Skin, cushion, flat, inside, joined, lathe, mirrored, normals, rounded, smooth, tube

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'SimsBabi', 'Resources', 'Modeles')
DETAIL = 2  # 2 : de près ; 1 : dans la rue ; 0 : au loin
AXLES, RADIUS, TRACK = (-1.36, 1.34), .325, .765
# Couleur, métal, rugosité. Une seule petite texture partagée pour tout ce qui n'est ni peinture, ni verre, ni feu.
SWATCHES = {
    'noir': ('141517', 0, .55), 'brillant': ('08090A', 0, .12), 'chrome': ('D5D9DD', 1, .16), 'pneu': ('1B1B1C', 0, .9),
    'jante': ('AEB3B8', .9, .3), 'jante_creux': ('3A3D41', .6, .5), 'tissu': ('756C60', 0, .95), 'beige': ('B7A88F', 0, .85),
    'tableau': ('34363A', 0, .7), 'moquette': ('1E1D1C', 0, 1), 'plaque': ('F1EFE6', 0, .5), 'encre': ('15171C', 0, .6),
    'ecran': ('0E2733', 0, .15), 'orange': ('E8821E', 0, .3), 'or': ('C89B4A', 1, .25), 'miroir': ('C9D6DE', 1, .05),
}


# ---------------------------------------------------------------- la peau

def body(fine=True):
    # Lignes longitudinales : 0 bas de caisse, 1 bas de porte, 2 flanc, 3 pli d'épaule, 4 ceinture,
    # 5 pied de vitre ou bord de capot, 6 arête de toit, 7 et 8 vers l'axe.
    rows = [
        # z du flanc, x (0 à 4), y (0 à 4), puis (x, y, z) des lignes 5 à 8
        (-2.01, (.775, .825, .84, .835, .80), (.20, .33, .53, .70, .80), ((.715, .835, -2.09), (.54, .85, -2.205), (.28, .858, -2.255), (0, .86, -2.265))),
        (-1.72, (.80, .862, .885, .882, .83), (.19, .33, .54, .75, .855), ((.735, .885, -1.76), (.555, .912, -1.84), (.29, .922, -1.86), (0, .925, -1.87))),
        (-1.36, (.80, .87, .89, .893, .84), (.19, .33, .55, .785, .895), ((.75, .925, -1.37), (.575, .958, -1.41), (.30, .966, -1.43), (0, .97, -1.43))),
        (-1.02, (.80, .87, .884, .893, .845), (.19, .33, .56, .80, .915), ((.765, .945, -1.00), (.60, .972, -1.08), (.32, .998, -1.12), (0, 1.006, -1.13))),
        (-.66, (.80, .868, .876, .892, .85), (.19, .32, .57, .81, .925), ((.80, .962, -.70), (.70, 1.01, -.78), (.40, 1.035, -.93), (0, 1.045, -.97))),
        (-.10, (.80, .868, .872, .892, .85), (.19, .31, .57, .818, .935), ((.805, .975, -.12), (.585, 1.405, -.02), (.33, 1.452, -.12), (0, 1.466, -.15))),
        (.36, (.80, .868, .872, .893, .852), (.19, .31, .57, .826, .945), ((.808, .985, .36), (.592, 1.428, .38), (.335, 1.474, .36), (0, 1.488, .36))),
        (.84, (.80, .87, .878, .896, .854), (.19, .32, .58, .836, .956), ((.806, .998, .84), (.58, 1.405, .82), (.33, 1.452, .84), (0, 1.466, .85))),
        (1.18, (.80, .872, .89, .898, .852), (.20, .33, .59, .845, .97), ((.795, 1.015, 1.16), (.555, 1.33, 1.13), (.32, 1.385, 1.17), (0, 1.40, 1.19))),
        (1.62, (.79, .868, .89, .88, .838), (.22, .35, .61, .835, .98), ((.77, 1.035, 1.60), (.63, 1.075, 1.66), (.36, 1.098, 1.74), (0, 1.105, 1.77))),
        (1.92, (.77, .85, .872, .862, .82), (.24, .37, .61, .84, .985), ((.75, 1.04, 1.90), (.58, 1.072, 1.95), (.32, 1.092, 1.99), (0, 1.098, 2.0))),
        (2.08, (.735, .815, .84, .83, .79), (.26, .39, .61, .835, .985), ((.70, 1.045, 2.10), (.54, 1.082, 2.165), (.29, 1.103, 2.20), (0, 1.11, 2.21))),
    ]
    v, index = [], {}

    def add(key, p):
        index[key] = len(v)
        v.append(p)

    for s, (z, xs, ys, top) in enumerate(rows):
        for k in range(5):
            add((s, k), (xs[k], ys[k], z))
        for k in range(5, 9):
            add((s, k), top[k - 5])
    last = len(rows) - 1
    # Boucliers : les lignes du flanc tournent jusqu'à l'axe.
    face = [(.62, -2.17), (.50, -2.25), (.27, -2.295), (0, -2.305)]
    back = [(.62, 2.20), (.50, 2.255), (.27, 2.285), (0, 2.292)]
    for j, (x, z) in enumerate(face):
        for k, (y, push) in enumerate(((.20, .06), (.33, -.005), (.53, -.005), (.72, .012))):
            add(('a', j + 5, k), (x, y, z + push))
    for j, (x, z) in enumerate(back):
        for k, (y, push) in enumerate(((.26, -.07), (.39, .0), (.61, .012), (.84, -.03))):
            add(('r', j + 5, k), (x, y, z + push))
    faces = []
    for s in range(last):
        for k in range(8):
            faces.append((index[s, k], index[s, k + 1], index[s + 1, k + 1], index[s + 1, k]))
    for name, station, flip in (('a', 0, True), ('r', last, False)):
        spot = lambda j, k: index[station, k] if j == 4 else index[station, j] if k == 4 else index[name, j, k]
        for j in range(4, 8):
            for k in range(4):
                q = (spot(j, k), spot(j, k + 1), spot(j + 1, k + 1), spot(j + 1, k))
                faces.append(q[::-1] if flip else q)
    # L'autre moitié, pour que l'axe reste lisse.
    half = len(v)
    other = {}
    for i in range(half):
        x, y, z = v[i]
        if x == 0:
            other[i] = i
        else:
            other[i] = len(v)
            v.append((-x, y, z))
    faces += [tuple(other[i] for i in reversed(f)) for f in faces]
    creases = {}

    def crease(a, b, force):
        for p, q in ((a, b), (other[a], other[b])):
            creases[tuple(sorted((p, q)))] = force

    for s in range(last):
        crease(index[s, 3], index[s + 1, 3], .8)
        crease(index[s, 0], index[s + 1, 0], .5)
        crease(index[s, 5], index[s + 1, 5], .3 if 4 <= s < 9 else .1)
        if 4 <= s < 9:
            crease(index[s, 6], index[s + 1, 6], .35)
        if s < 4:
            crease(index[s, 6], index[s + 1, 6], .25)
    for k in range(5, 8):
        crease(index[4, k], index[4, k + 1], .55)
        crease(index[9, k], index[9, k + 1], .5)
        crease(index[0, k], index[0, k + 1], .4)
        crease(index[last, k], index[last, k + 1], .7)
    s = smooth(v, faces, creases, 2 if fine else 1)
    # Sens unique vers l'extérieur.
    outward = s.v - np.array([0, .75, 0]) * 1 - np.stack([np.zeros(len(s.v)), np.zeros(len(s.v)), s.v[:, 2] * .8], 1)
    if (outward * s.n).sum() < 0:
        s = s.turned()
    right = s.v[s.t][:, :, 0].min(1) > -1e-6
    s.tag[:] = 'corps'
    s.tag[~right] = 'jeter'
    s.drop('jeter')
    return s.take('corps')


# ---------------------------------------------------------------- les lignes

GLASS = rounded([(-.60, .995), (-.33, 1.17), (-.03, 1.335), (.16, 1.375), (.42, 1.385), (.72, 1.37), (.98, 1.315), (1.20, 1.215), (1.37, 1.09), (1.24, 1.045), (.4, 1.012)], 2)
FRONT_DOOR = rounded([(-.685, .30), (-.69, .60), (-.675, .945), (-.36, 1.18), (-.05, 1.352), (.15, 1.39), (.405, 1.399), (.40, .95), (.385, .30)], 2)
REAR_DOOR = rounded([(.395, .30), (.41, .95), (.415, 1.399), (.72, 1.385), (.99, 1.332), (1.16, 1.255), (1.135, 1.05), (1.10, .86), (.98, .66), (.90, .30)], 2)
SCREEN = rounded([(.655, 1.035), (.505, 1.408), (.25, 1.428), (-.25, 1.428), (-.505, 1.408), (-.655, 1.035), (-.3, 1.052), (.3, 1.052)], 2)
REAR_SCREEN = rounded([(.60, 1.115), (.475, 1.36), (.22, 1.392), (-.22, 1.392), (-.475, 1.36), (-.60, 1.115), (-.25, 1.125), (.25, 1.125)], 2)
# Phares : abscisse déroulée autour de l'angle avant.
LAMP = rounded([(.45, .667), (.47, .742), (.75, .785), (1.00, .812), (1.20, .822), (1.10, .765), (.84, .705), (.62, .668)], 2)
TAIL = rounded([(.40, .865), (.42, .945), (.72, .955), (1.02, .955), (1.22, .935), (1.12, .86), (.90, .80), (.66, .80)], 2)
GRILLE = rounded([(.64, .30), (.50, .52), (.3, .55), (-.3, .55), (-.50, .52), (-.64, .30), (-.4, .265), (.4, .265)], 2)


def front_u(x, z):
    return np.abs(x) + np.maximum(0, z + 2.27)


def rear_u(x, z):
    return np.abs(x) + np.maximum(0, 2.26 - z)


def side(contour, low=.35):
    return lambda x, y, z: np.maximum(inside(contour, z, y), low - x)


def limited(contour, u, v, keep):
    return lambda x, y, z: np.maximum(inside(contour, u(x, y, z), v(x, y, z)), keep(x, y, z))


class Car:
    """Pièces : nom de l'élément mobile -> [(matière, peau)]."""

    def __init__(self):
        self.parts, self.pivots = {}, {}

    def add(self, node, paint, *skins, both=True):
        skin = joined(*[s for s in skins if s is not None])
        self.parts.setdefault(node, []).append((paint, joined(skin, mirrored(skin)) if both else skin))


GAP = .004


def shell(car):
    s = body(DETAIL > 1)
    for z in AXLES:
        s.cut(lambda x, y, zz, z=z: np.maximum(np.hypot(zz - z, y - RADIUS) - .372, .5 - x), 'passage')
    s.drop('passage')
    s.cut(side(GLASS), 'vitre')
    s.cut(limited(SCREEN, lambda x, y, z: x, lambda x, y, z: y, lambda x, y, z: z - .1), 'parebrise')
    s.cut(limited(REAR_SCREEN, lambda x, y, z: x, lambda x, y, z: y, lambda x, y, z: .8 - z), 'lunette')
    s.cut(limited(LAMP, lambda x, y, z: front_u(x, z), lambda x, y, z: y, lambda x, y, z: z + 1.6), 'phare')
    s.cut(limited(TAIL, lambda x, y, z: rear_u(x, z), lambda x, y, z: y, lambda x, y, z: 1.6 - z), 'feu')
    s.cut(limited(GRILLE, lambda x, y, z: x, lambda x, y, z: y, lambda x, y, z: z + 1.9), 'calandre')
    # Filet noir entre les phares, bandeau de feu à l'arrière.
    s.cut(lambda x, y, z: np.maximum(x - .5, z + 2), 'nez', ['corps'])
    s.band(lambda x, y, z: y - .682, .015, 'filet', ['nez'])
    s.tag[s.tag == 'nez'] = 'corps'
    s.cut(lambda x, y, z: np.maximum(x - .45, 2 - z), 'dos', ['corps'])
    s.band(lambda x, y, z: y - .905, .017, 'bandeau', ['dos'])
    s.tag[s.tag == 'dos'] = 'corps'
    # Bas de caisse et bas de bouclier en plastique noir.
    s.cut(lambda x, y, z: y - np.where(z > 1.95, .40, .262), 'bas', ['corps'])
    # Portes : la pièce s'arrête un peu avant la ligne, le jour qui reste fait le joint.
    for name, contour in (('avant', FRONT_DOOR), ('arriere', REAR_DOOR)):
        field = side(contour)
        s.cut(lambda *p: field(*p) - GAP, 'joint', ['corps', 'bas'])
        s.cut(lambda *p: field(*p) + GAP, 'porte_' + name, ['joint'])
        s.cut(field, 'vitre_' + name, ['vitre'])
    hood = lambda x, y, z: np.maximum(x - (.725 + .02 * (z + 2)), np.where(y > .7, -2.155 + .55 * np.maximum(0, x - .15) ** 2.2 - z, .5))
    s.band(lambda x, y, z: np.maximum.reduce([hood(x, y, z), z + .955 - .55 * x ** 2]), GAP, 'joint', ['corps'])
    trunk = lambda x, y, z: np.maximum.reduce([x - np.where(y > 1.0, .655, .60 + (y - .7) * .15), .70 - y, 1.80 - .28 * x ** 2 - z])
    s.band(trunk, GAP, 'joint', ['corps'])
    s.cut(lambda x, y, z: np.maximum.reduce([np.hypot(z - 1.52, y - .80) - .068, .5 - x]) * 1, 'trappe', ['corps'])

    car.add('caisse', 'peinture', s.take('corps', 'trappe'))
    car.add('caisse', 'noir', s.take('bas'), s.take('joint'))
    # Vitres : posées en retrait, bordées de noir. Montants centraux en noir brillant.
    for zone, node in (('parebrise', 'caisse'), ('lunette', 'caisse'), ('vitre', 'caisse'), ('vitre_avant', 'porte_avant'), ('vitre_arriere', 'porte_arriere')):
        piece = s.take(zone)
        if not len(piece.t):
            continue
        if zone.startswith('vitre'):
            ring = side(GLASS)
            piece.cut(lambda *p: -(ring(*p) + .012), 'cadre')
            piece.band(lambda x, y, z: z - .405 - .03 * (y - 1.2), .045, 'cadre', ['corps'])
            if zone == 'vitre_arriere':
                piece.band(lambda x, y, z: z - 1.06 - .1 * (y - 1.2), .012, 'cadre', ['corps'])
        else:
            contour = SCREEN if zone == 'parebrise' else REAR_SCREEN
            piece.cut(lambda x, y, z: -(inside(contour, x, y) + .022), 'cadre')
        glass, frame = piece.take('corps').sunk(.004), piece.take('cadre')
        car.add(node, 'verre', glass)
        car.add(node, 'brillant', frame)
    # Optiques : boîtier sombre en creux, blocs lumineux, glace par-dessus.
    lamp, deep = s.take('phare'), s.take('phare').moved((-.02, 0, .05))
    car.add('caisse', 'noir', deep, lamp.rim(deep))
    if DETAIL > 1:
        car.add('caisse', 'verre', lamp)
    strip = s.take('phare')
    strip.cut(lambda x, y, z: inside(LAMP, front_u(x, z), y) + .012, 'dedans')
    strip.cut(lambda x, y, z: (.757 + .085 * (front_u(x, z) - .6)) - y, 'jour', ['dedans'])
    car.add('caisse', 'phare', strip.take('jour').moved((-.004, 0, .012)))
    for x, y, radius in () if not DETAIL else ((.575, .708, .03), (.675, .724, .03)):
        z = s.at(x, y, True) + .022
        angle = np.linspace(0, 2 * math.pi, 16 if DETAIL > 1 else 8, endpoint=False)
        ring = [(x + radius * math.cos(a), y + radius * math.sin(a), z + .3 * radius * math.cos(a)) for a in angle]
        lens = Skin([(x, y, z - .008)] + ring, np.tile([0, 0, -1.], (len(ring) + 1, 1)), [(0, 1 + i, 1 + (i + 1) % len(ring)) for i in range(len(ring))])
        car.add('caisse', 'phare', lens)
        if DETAIL > 1:
            car.add('caisse', 'chrome', tube(ring, .004, 4, True))
    rear = s.take('feu', 'bandeau')
    car.add('caisse', 'feu', rear)
    # Lames horizontales de la calandre.
    hole = s.take('calandre')
    deep = hole.moved((0, 0, .06))
    car.add('caisse', 'noir', deep, hole.rim(deep))
    car.add('caisse', 'brillant', s.take('filet').moved((0, 0, .006)), s.take('filet').rim(s.take('filet').moved((0, 0, .006))))
    for y in (.32, .37, .42, .47):
        width = .585 - (y - .30) * .55
        path = [(x, y, -2.292 + .19 * (abs(x) / .62) ** 2.6 + .012) for x in np.linspace(-width, width, 11)]
        car.add('caisse', 'noir', tube(path, .011, 3), both=False)
    for name in ('porte_avant', 'porte_arriere'):
        skin = s.take(name)
        inner = skin.moved((-.02, 0, 0))
        car.add(name, 'peinture', skin, skin.rim(inner))
        if DETAIL > 1:
            door_card(car, name, skin)
        elif name == 'porte_avant':
            mirror(car)
    return s


def door_card(car, name, skin):
    """Habillage intérieur de la porte, accoudoir, poignées."""
    low = Skin(skin.v, skin.n, skin.t)
    low.cut(lambda x, y, z: y - .985, 'carte')
    card = low.take('carte').moved((-.055, 0, 0)).turned()
    car.add(name, 'tissu', card)
    upper = low.take('corps').moved((-.03, 0, 0))
    if len(upper.t):
        car.add(name, 'tableau', upper.turned())
    z = -.12 if name == 'porte_avant' else .66
    car.add(name, 'tableau', cushion((.775, .70, z + .02), (.07, .045, .46), 0, 0), cushion((.772, .955, z + (.10 if name == 'porte_avant' else .0)), (.05, .035, .66 if name == 'porte_avant' else .5), 0, 0))
    car.add(name, 'chrome', cushion((.775, .80, z - .14), (.02, .025, .09), 0, 1))
    grip = .27 if name == 'porte_avant' else .95
    # La poignée suit le flanc.
    near = np.argmin((skin.v[:, 1] - .855) ** 2 + (skin.v[:, 2] - grip) ** 2)
    x = skin.v[near, 0]
    car.add(name, 'peinture', cushion((x + .018, .857, grip), (.022, .026, .19), 0, 2))
    car.add(name, 'brillant', cushion((x + .001, .853, grip + .005), (.012, .052, .13), 0, -1))
    if name == 'porte_avant':
        mirror(car)


def mirror(car):
    def sweep(v):
        v = v.copy()
        v[:, 2] += (v[:, 0] + .03) * .35 - .25 * v[:, 1] * (v[:, 2] < 0)
        v[:, 1] *= 1 - .9 * (v[:, 0] - .02)
        return v

    shape = cushion((.965, 1.045, -.52), (.20, .13, .13), 0, 2, .35, 0, sweep)
    shape.cut(lambda x, y, z: (-.485 + (x - .93) * .35) - z, 'dos')
    car.add('porte_avant', 'peinture', shape.take('corps'))
    car.add('porte_avant', 'brillant', shape.take('dos'))
    glass = cushion((0, 0, 0), (.165, .10, .004), 0, 0, .8, 0, lambda v: v + np.stack([0 * v[:, 0], 0 * v[:, 0], v[:, 0] * .35], 1))
    car.add('porte_avant', 'miroir', glass.moved((.965, 1.045, -.438)))
    car.add('porte_avant', 'brillant', cushion((.875, .985, -.545), (.11, .04, .07), 0, 1))


# ---------------------------------------------------------------- roues, dessous, habitacle

def wheel():
    sides = (10, 18, 28)[DETAIL]
    tire = lathe([(-.088, .222), (-.106, .27), (-.088, .317), (-.05, .325), (.05, .325), (.088, .317), (.106, .27), (.088, .222)], sides)
    barrel = lathe([(.092, .226), (.098, .218), (.084, .211), (-.05, .20)], sides)
    back = lathe([(.012, 0), (.008, .20)], sides // 2)
    v, t = [], []
    for i in range(5):
        # Branche en Y, creusée vers le moyeu.
        for sign in (-1, 1) if DETAIL else (0,):
            base = 2 * math.pi * i / 5
            path = [(.052, .035, sign * .05), (.066, .09, sign * .07), (.074, .15, sign * .125), (.086, .212, sign * .19)]
            wide = (.021, .017, .014, .016) if DETAIL else (.05, .04, .04, .05)
            start = len(v)
            for (x, r, a), w in zip(path, wide):
                c, d = math.cos(base + a), math.sin(base + a)
                for k, (dx, dw) in enumerate(((-.03, -1.25), (0, -.8), (0, .8), (-.03, 1.25))):
                    v.append((x + dx, r * c - dw * w * d, r * d + dw * w * c))
            for r in range(3):
                for k in range(3):
                    a = start + r * 4 + k
                    t += [(a, a + 1, a + 5), (a, a + 5, a + 4)]
    v, t = np.array(v), np.array(t)
    spokes = flat(Skin(v, np.zeros_like(v), t))
    turn = spokes.n[:, 0] < -.05
    spokes.n[turn] *= -1
    hub = lathe([(.075, 0), (.074, .024), (.066, .045), (.03, .055)], sides // 2)
    outward(tire, None)
    disc = lathe([(.022, .05), (.018, .15)], sides // 2)
    return {'pneu': tire, 'jante': joined(spokes, outward(barrel, 'in'), outward(hub, 'x')), 'jante_creux': outward(back, 'x'), 'chrome': outward(disc, 'x')}


def outward(s, mode):
    """Oriente les normales d'une pièce de révolution : vers l'axe, vers +x ou vers l'extérieur."""
    radial = s.v * (0, 1, 1)
    want = {None: radial, 'in': -radial + (.05, 0, 0), 'x': np.tile([1., 0, 0], (len(s.v), 1))}[mode]
    if (want * s.n).sum() < 0:
        s.n = -s.n
    return s


def under(car):
    """Passages de roue, plancher, montant central et seuils."""
    post = [(.80, .22), (.815, .60), (.80, .95), (.70, 1.17), (.585, 1.40)]
    for a, b in zip(post, post[1:]):
        v = [(x + dx, y, .40 + dz) for x, y in (a, b) for dx, dz in ((-.05, -.05), (0, -.05), (0, .05), (-.05, .05))]
        t = [f for k in range(4) for f in ((k, (k + 1) % 4, 4 + (k + 1) % 4), (k, 4 + (k + 1) % 4, 4 + k))]
        piece = flat(Skin(v, np.zeros((8, 3)), t))
        middle = np.array([(a[0] + b[0]) / 2 - .025, (a[1] + b[1]) / 2, .40])
        piece.n *= np.sign(((piece.v - middle) * piece.n).sum(1))[:, None]
        car.add('caisse', 'tableau', piece)
    car.add('caisse', 'tableau', cushion((.765, .265, 0), (.10, .11, 1.9), 0, 0))
    for z in AXLES:
        arc = np.linspace(-.18 * math.pi, 1.18 * math.pi, 17)
        v = [(x, max(.17, RADIUS + .372 * math.sin(a)), z + .372 * math.cos(a)) for a in arc for x in (.858 + .024 * max(0, math.sin(a)), .52)]
        t = [f for i in range(16) for f in ((i * 2, i * 2 + 1, i * 2 + 3), (i * 2, i * 2 + 3, i * 2 + 2))]
        v = np.array(v)
        n = np.array([0, RADIUS, z]) - v
        n[:, 0] = 0
        car.add('caisse', 'moquette', Skin(v, n / np.linalg.norm(n, axis=1)[:, None], t))
        disc = [(.52, .17, z - .5), (.52, .17, z + .5), (.52, .75, z + .5), (.52, .75, z - .5)]
        car.add('caisse', 'moquette', Skin(disc, np.tile([1., 0, 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]))
    v = [(-.79, .195, -2.1), (.79, .195, -2.1), (.79, .195, 2.1), (-.79, .195, 2.1)]
    down = [(-.50, .19, -2.1), (.50, .19, -2.1), (.50, .26, 2.1), (-.50, .26, 2.1)]
    car.add('caisse', 'moquette', Skin(down, np.tile([0, -1., 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    mid = [(-.80, .19, -.98), (.80, .19, -.98), (.80, .19, .96), (-.80, .19, .96)]
    car.add('caisse', 'moquette', Skin(mid, np.tile([0, -1., 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    car.add('caisse', 'moquette', Skin([(a, .26, c) for a, b, c in mid], np.tile([0, 1., 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    wall = [(-.79, .24, -.86), (.79, .24, -.86), (.79, .93, -.94), (-.79, .93, -.94)]
    car.add('caisse', 'moquette', Skin(wall, np.tile([0, 0, 1.], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    car.add('caisse', 'chrome', tube([(.45, .25, 2.1), (.45, .245, 2.245)], .03, 12))


def seat(x, z, wide=.50):
    base = cushion((x, .455, z - .02), (wide, .17, .54), 7, 2, .7, .012)
    back = cushion((x, .80, z + .285), (wide - .03, .66, .15), 17, 2, .7, 0, lambda v: v * np.stack([1 - .22 * np.clip(v[:, 1] / .33, 0, 1) ** 2, np.ones(len(v)), 1 - .25 * v[:, 1] / .33], 1))
    pads = [cushion((x + d * (wide / 2 - .045), .50, z - .03), (.085, .16, .46), 7, 0) for d in (-1, 1)]
    pads += [cushion((x + d * (wide / 2 - .06), .77, z + .235), (.085, .48, .13), 17, 0) for d in (-1, 1)]
    head = cushion((x, 1.215, z + .425), (.27, .17, .10), 13, 2)
    posts = [tube([(x + d * .055, 1.09, z + .39), (x + d * .055, 1.16, z + .41)], .007, 5) for d in (-1, 1)]
    foot = cushion((x, .32, z), (wide - .12, .14, .44), 0, 0)
    return joined(base, back, head), joined(*pads), joined(*posts), foot


def cabin(car, s):
    # Garniture : l'envers de la peau, un peu rentré.
    lining = body()
    for contour, u, v, keep in ((GLASS, 2, 1, lambda p: .35 - p[0]), (FRONT_DOOR, 2, 1, lambda p: .35 - p[0]), (REAR_DOOR, 2, 1, lambda p: .35 - p[0]), (SCREEN, 0, 1, lambda p: p[2] - .1), (REAR_SCREEN, 0, 1, lambda p: .8 - p[2])):
        lining.cut(lambda *p: np.maximum(inside(contour, p[u], p[v]), keep(p)), 'jour', ['corps'])
    lining.cut(lambda x, y, z: np.maximum.reduce([1.0 - y, z - 1.75, -.9 - z]), 'haut', ['corps'])
    car.add('habitacle', 'beige', lining.take('haut').sunk(.022).turned())
    for x in (-.37, .37):
        soft, pads, posts, foot = (piece.moved((0, -.07, 0)) for piece in seat(x, .0))
        car.add('habitacle', 'tissu', soft, both=False)
        car.add('habitacle', 'tableau', pads, foot, both=False)
        car.add('habitacle', 'chrome', posts, both=False)
    bench = [cushion((x, .46, .86), (.62, .20, .50), 6, 0, .75) for x in (-.33, .33)]
    bench += [cushion((x, .82, 1.17), (.62, .66, .15), 22, 0, .75) for x in (-.33, .33)]
    bench += [cushion((x, 1.17, 1.33), (.25, .13, .09), 16, 0) for x in (-.40, .40)]
    car.add('habitacle', 'tissu', *bench, both=False)
    car.add('habitacle', 'tableau', cushion((0, 1.055, 1.50), (1.22, .03, .42), -3, -1), both=False)
    # Planche de bord.
    outline = [(-.93, .955), (-.80, .99), (-.60, 1.00), (-.50, .965), (-.475, .92), (-.50, .87), (-.53, .80), (-.52, .72), (-.58, .60), (-.70, .50)]
    xs = np.linspace(-.80, .80, 13)
    v = [(x * (.80 if i < 2 else .97), y + (.022 * math.exp(-((x - .37) / .2) ** 2) if 1 <= i <= 4 else 0), z + .10 * abs(x / .8) ** 3 * (1 if z > -.7 else .4) * -1) for x in xs for i, (z, y) in enumerate(outline)]
    c = len(outline)
    t = [f for i in range(12) for k in range(c - 1) for f in ((i * c + k, i * c + k + 1, (i + 1) * c + k + 1), (i * c + k, (i + 1) * c + k + 1, (i + 1) * c + k))]
    v, t = np.array(v), np.array(t)
    n = normals(v, t)
    if n[:, 2].sum() < 0:
        n = -n
    dash = Skin(v, n, t)
    dash.band(lambda x, y, z: y - .845, .03, 'bande')
    car.add('habitacle', 'tableau', dash.take('corps'), both=False)
    car.add('habitacle', 'beige', dash.take('bande'), both=False)
    face = lambda x, y, z, w, h, paint, tilt=-12: car.add('habitacle', paint, cushion((x, y, z), (w, h, .022), tilt, 0, .9), both=False)
    face(0, .955, -.468, .27, .155, 'brillant')
    face(0, .955, -.4595, .245, .13, 'ecran')
    face(.37, .985, -.492, .33, .115, 'brillant', -20)
    for dx in (-.085, .085):
        ring = [(.37 + dx + .042 * math.cos(a), .985 + .042 * math.sin(a), -.478 + .042 * math.sin(a) * -.34) for a in np.linspace(0, 2 * math.pi, 16, endpoint=False)]
        car.add('habitacle', 'chrome', tube(ring, .0025, 4, True), both=False)
        car.add('habitacle', 'orange', tube([(.37 + dx, .985, -.477), (.37 + dx - .02, .962, -.47)], .002, 4), both=False)
    for x in (-.69, -.21, .21, .69):
        face(x, .905, -.478 - (.05 if abs(x) > .5 else 0), .10, .05, 'noir')
        for k in (-.012, .004):
            face(x, .905 + k, -.466 - (.05 if abs(x) > .5 else 0), .085, .005, 'chrome')
    for x in (-.055, 0, .055):
        car.add('habitacle', 'chrome', tube([(x, .795, -.52), (x, .79, -.485)], .017, 10), both=False)
    face(-.40, .72, -.515, .40, .14, 'tableau', 10)
    # Console, levier, frein, pédales.
    car.add('habitacle', 'tableau', cushion((0, .40, -.10), (.20, .28, .95), 0, 2, .85), cushion((0, .575, .16), (.17, .10, .30), 0, 2), both=False)
    car.add('habitacle', 'chrome', tube([(0, .53, -.26), (0, .66, -.24)], .008, 6), tube([(.065, .56, -.02), (.065, .60, .12)], .012, 6), both=False)
    car.add('habitacle', 'noir', cushion((0, .675, -.238), (.045, .06, .045), 0, 2), both=False)
    for x in (.29, .37, .46):
        car.add('habitacle', 'noir', cushion((x, .37, -.80), (.055, .075, .02), -35, 1), both=False)
    car.add('habitacle', 'tableau', tube([(0, 1.375, -.30), (0, 1.33, -.30)], .008, 5), cushion((0, 1.31, -.295), (.22, .065, .03), 0, 2), both=False)
    car.add('habitacle', 'miroir', cushion((0, 1.31, -.279), (.20, .05, .006), 0, 1), both=False)
    for x in (-.31, .31):
        car.add('habitacle', 'beige', cushion((x, 1.35, -.01), (.30, .012, .13), -12, -1), both=False)
    # Volant, autour de son axe.
    ring = [(.182 * math.cos(a), .182 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 26, endpoint=False)]
    car.add('volant', 'noir', tube(ring, .0145, 6, True), cushion((0, -.005, -.012), (.15, .115, .04), 0, 2), both=False)
    car.add('volant', 'tableau', *[tube([(.06 * math.cos(a), .06 * math.sin(a), -.012), (.175 * math.cos(a), .175 * math.sin(a), -.002)], .013, 6) for a in (.12, math.pi - .12, -math.pi / 2)], both=False)
    car.add('volant', 'or', emblem(.022, .010), both=False)
    car.add('habitacle', 'tableau', tube([(.37, .885, -.52), (.37, .905, -.40)], .03, 10), tube([(.30, .90, -.425), (.22, .915, -.415)], .007, 5), tube([(.44, .90, -.425), (.52, .915, -.415)], .007, 5), both=False)


def emblem(size, z):
    """La noix de karité et ses deux feuilles, dans le plan xy, tournée vers +z."""
    v, t = [], []

    def leaf(points, lift):
        k = len(v)
        v.append((*np.mean(points, 0), z + lift))
        v.extend((x, y, z) for x, y in points)
        t.extend((k, k + 1 + i, k + 1 + (i + 1) % len(points)) for i in range(len(points)))

    w = np.linspace(0, 2 * math.pi, 16, endpoint=False)
    leaf([(size * .52 * math.cos(a), size * (.72 * math.sin(a) - .12)) for a in w], size * .3)
    for d in (-1, 1):
        leaf([(d * size * x, size * y) for x, y in ((.10, .66), (.42, .95), (.95, 1.08), (1.28, .86), (.98, .60), (.5, .50))], size * .12)
    v, t = np.array(v), np.array(t)
    n = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    t[n[:, 2] < 0] = t[n[:, 2] < 0][:, ::-1]
    return flat(Skin(v, np.zeros_like(v), t))


def turned_front(s):
    return Skin(s.v * (-1, 1, -1), s.n * (-1, 1, -1), s.t)


def words(text, height, width):
    """Lettres plates, dans le plan xy, vues depuis +z."""
    curve = bpy.data.curves.new('t', 'FONT')
    from atelier import FONT
    curve.body, curve.size, curve.align_x, curve.align_y, curve.resolution_u = text, height * 1.5, 'CENTER', 'CENTER', 1
    if os.path.exists(FONT):
        curve.font = bpy.data.fonts.load(FONT, check_existing=True)
    item = bpy.data.objects.new('t', curve)
    bpy.context.scene.collection.objects.link(item)
    data = bpy.data.meshes.new_from_object(item.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(item)
    data.calc_loop_triangles()
    v = np.array([p.co[:] for p in data.vertices])
    v *= min(1, width / np.ptp(v[:, 0]))
    # Repère d'Unity, main gauche : vu depuis +z, la droite du lecteur est vers -x.
    v[:, 0] *= -1
    return Skin(v, np.tile([0, 0, 1.], (len(v), 1)), [p.vertices[:] for p in data.loop_triangles])


def details(car, s):
    plate = lambda: cushion((0, 0, 0), (.50, .11, .012), 0, -1, .96)
    text = words('0225 KR 01', .062, .43).moved((0, 0, .0085))
    car.add('caisse', 'plaque', turned_front(plate()).moved((0, .395, -2.312)), plate().moved((0, .555, 2.312)), both=False)
    if DETAIL:
        car.add('caisse', 'encre', turned_front(text).moved((0, .395, -2.312)), text.moved((0, .555, 2.312)), both=False)
    car.add('caisse', 'chrome', turned_front(emblem(.045, .006)).moved((0, .745, -2.275)), emblem(.04, .006).moved((0, .985, 2.252)), both=False)
    for label, height, x in (('KARITÉ', .05, .42), ('TONTONYA', .042, -.42)):
        if DETAIL > 1:
            letters = words(label, height, .34).moved((x, .765, 0))
            letters.v[:, 2] = [s.at(abs(a), b, False) + .004 for a, b, _ in letters.v]
            car.add('caisse', 'chrome', letters, both=False)
    # Antibrouillards, essuie-glaces, antenne, réflecteurs.
    lean = lambda slope: (lambda v: v + np.stack([0 * v[:, 0], 0 * v[:, 0], v[:, 0] * slope], 1))
    slope = (s.at(.74, .40, True) - s.at(.66, .40, True)) / .08
    car.add('caisse', 'noir', cushion((.70, .40, s.at(.70, .40, True) + .004), (.13, .075, .02), 0, 1, .7, 0, lean(slope)))
    car.add('caisse', 'phare', cushion((.70, .40, s.at(.70, .40, True) - .004), (.09, .022, .016), 0, 1, .7, 0, lean(slope)))
    slope = (s.at(.66, .46, False) - s.at(.58, .46, False)) / .08
    car.add('caisse', 'feu', cushion((.62, .46, s.at(.62, .46, False) + .002), (.15, .022, .015), 0, 1, .7, 0, lean(slope)))
    for x0, x1 in ((.52, .02), (-.08, -.56)) if DETAIL > 1 else ():
        car.add('caisse', 'noir', tube([(x0, 1.045, -.895 + .16 * x0 ** 2), (x1, 1.075, -.90 + .16 * x1 ** 2)], .007, 4), both=False)
    def fold(v):
        k = np.clip((v[:, 1] + .035) / .07, 0, 1)
        return np.stack([v[:, 0] * (1 - .7 * k), v[:, 1], v[:, 2] * (1 - .62 * k) + .05 * k], 1)

    fin = cushion((0, 1.482, .86), (.05, .075, .19), 0, 1, .6, 0, fold)
    car.add('caisse', 'peinture', fin, both=False)


# ---------------------------------------------------------------- écriture

def materials():
    side = 4
    names = list(SWATCHES)
    linear = lambda c: c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
    pixels, finish = np.ones((64, 64, 4), 'f4'), np.ones((64, 64, 4), 'f4')
    spots = {}
    for i, name in enumerate(names):
        color, metal, rough = SWATCHES[name]
        r, c = divmod(i, side)
        area = (slice(r * 16, r * 16 + 16), slice(c * 16, c * 16 + 16))
        pixels[area] = [int(color[k:k + 2], 16) / 255 for k in (0, 2, 4)] + [1]
        finish[area] = [1, rough, metal, 1]
        spots[name] = ((c + .5) / side, (r + .5) / side)
    images = []
    for name, data, space in (('palette', pixels, 'sRGB'), ('palette_fini', finish, 'Non-Color')):
        image = bpy.data.images.new(name, 64, 64)
        image.colorspace_settings.name = space
        image.pixels[:] = data.ravel()
        image.pack()
        images.append(image)

    def make(name, color=(1, 1, 1), metal=0., rough=.5, alpha=1., glow=0.):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        node = m.node_tree.nodes['Principled BSDF']
        node.inputs['Base Color'].default_value = (*map(linear, color), 1)
        node.inputs['Metallic'].default_value, node.inputs['Roughness'].default_value, node.inputs['Alpha'].default_value = metal, rough, alpha
        if alpha < 1:
            m.surface_render_method = 'BLENDED'
        if glow:
            node.inputs['Emission Color'].default_value, node.inputs['Emission Strength'].default_value = (*map(linear, color), 1), glow
        m.use_backface_culling = True
        return m, node

    palette, node = make('Palette')
    tree = palette.node_tree
    for image, kind in zip(images, 'cf'):
        texture = tree.nodes.new('ShaderNodeTexImage')
        texture.image, texture.interpolation = image, 'Closest'
        if kind == 'c':
            tree.links.new(texture.outputs[0], node.inputs['Base Color'])
        else:
            split = tree.nodes.new('ShaderNodeSeparateColor')
            tree.links.new(texture.outputs[0], split.inputs[0])
            tree.links.new(split.outputs[1], node.inputs['Roughness'])
            tree.links.new(split.outputs[2], node.inputs['Metallic'])
    return spots, {'palette': palette, 'peinture': make('Peinture', (.47, .055, .075), .35, .28)[0], 'verre': make('Verre', (.10, .14, .15), 0, .04, .42 if DETAIL > 1 else 1)[0],
                   'phare': make('Phare', (.95, .97, 1.), 0, .15, 1, .35)[0], 'feu': make('Feu', (.62, .02, .03), 0, .18, 1, .12)[0]}


def write(car, name, ratio=1.):
    spots, mats = materials()
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    total, objects = 0, [root]
    for node, pieces in car.parts.items():
        pivot = np.array(car.pivots.get(node, (0, 0, 0)), float)
        v, n, t, uv, slot, base = [], [], [], [], [], 0
        used = []
        for paint, s in pieces:
            key = paint if paint in mats else 'palette'
            if key not in used:
                used.append(key)
            v.append(s.v - pivot)
            n.append(s.n)
            t.append(s.t + base)
            # Peinture : dépliée de côté, pour la saleté et les rayures. Le reste vise sa pastille.
            uv.append(np.tile(spots[paint], (len(s.v), 1)) if key == 'palette' else np.stack([(s.v[:, 2] + 2.4) / 4.8, s.v[:, 1] / 1.6 * .5 + np.where(s.v[:, 0] < 0, .5, 0)], 1))
            slot += [used.index(key)] * len(s.t)
            base += len(s.v)
        v, n, t, uv = np.concatenate(v), np.concatenate(n), np.concatenate(t), np.concatenate(uv)
        v, n = v[:, [0, 2, 1]] * (-1, -1, 1), n[:, [0, 2, 1]] * (-1, -1, 1)
        face = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
        wrong = (face * n[t].sum(1)).sum(1) < 0
        t[wrong] = t[wrong][:, ::-1]
        good = np.linalg.norm(face, axis=1) > 1e-9
        t, slot = t[good], np.array(slot)[good]
        data = bpy.data.meshes.new(node)
        data.from_pydata(v.tolist(), [], t.tolist())
        layer = data.uv_layers.new(name='UVMap')
        layer.uv.foreach_set('vector', uv[t.ravel()].astype('f4').ravel())
        data.polygons.foreach_set('material_index', slot)
        data.polygons.foreach_set('use_smooth', [True] * len(t))
        for key in used:
            data.materials.append(mats[key])
        data.normals_split_custom_set([tuple(x) for x in n[t.ravel()]])
        item = bpy.data.objects.new(node, data)
        if ratio < 1:
            thin = item.modifiers.new('leger', 'DECIMATE')
            thin.ratio = ratio
        item.parent = root
        item.location = (-pivot[0], -pivot[2], pivot[1])
        bpy.context.scene.collection.objects.link(item)
        objects.append(item)
        total += int(len(t) * ratio)
    for spot, (x, y, z) in car.pivots.items():
        if spot.startswith('place_'):
            item = bpy.data.objects.new(spot, None)
            item.location, item.parent = (-x, -z, y), root
            bpy.context.scene.collection.objects.link(item)
            objects.append(item)
    bpy.ops.object.select_all(action='DESELECT')
    for item in objects:
        item.select_set(True)
    path = os.path.abspath(os.path.join(OUT, name + '.glb'))
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_apply=True, export_animations=False, export_yup=True)
    print(f'MODELE {name} : {total} triangles, {os.path.getsize(path) // 1024} Ko', flush=True)
    for node, pieces in car.parts.items():
        print('   ', node, {p: sum(len(s.t) for q, s in pieces if q == p) for p in dict.fromkeys(q for q, _ in pieces)})


def build():
    car = Car()
    s = shell(car)
    under(car)
    if DETAIL > 1:
        cabin(car, s)
    details(car, s)
    # Une porte de chaque côté : +x est la gauche du véhicule, côté conducteur.
    for name, z in (('porte_avant', -.685), ('porte_arriere', .395)):
        both = car.parts.pop(name)
        for suffix, sign in (('gauche', 1), ('droite', -1)):
            car.parts[f'{name}_{suffix}'] = [(p, Skin(q.v, q.n, q.t[q.v[q.t].mean(1)[:, 0] * sign > 0])) for p, q in both]
            car.pivots[f'{name}_{suffix}'] = (sign * .86, .65, z)
    for corner, z in zip(('avant', 'arriere'), AXLES):
        for suffix, sign in (('gauche', 1), ('droite', -1)):
            node = f'roue_{corner}_{suffix}'
            car.pivots[node] = (sign * TRACK, RADIUS, z)
            for paint, piece in wheel().items():
                car.add(node, paint, (piece if sign > 0 else mirrored(piece)).moved(np.array(car.pivots[node])), both=False)
    # Volant incliné face au conducteur.
    tilt = math.radians(-24)
    turn = np.array([[1, 0, 0], [0, math.cos(tilt), -math.sin(tilt)], [0, math.sin(tilt), math.cos(tilt)]])
    car.pivots['volant'] = (.37, .915, -.385)
    if DETAIL > 1:
        car.parts['volant'] = [(p, Skin(q.v @ turn.T + np.array(car.pivots['volant']), q.n @ turn.T, q.t)) for p, q in car.parts['volant']]
    car.pivots.update(place_conducteur=(.37, .47, .10), place_avant=(-.37, .47, .10), place_arriere_gauche=(.36, .55, .95), place_arriere_droite=(-.36, .55, .95))
    return car


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    write(build(), 'karite')
    # Versions allégées : habitacle absent, vitres sombres, une seule pièce plus les roues.
    for DETAIL, name in ((1, 'karite_moyen'), (0, 'karite_loin')):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        car = build()
        for node in [n for n in car.parts if n.startswith('porte')]:
            car.parts['caisse'] += car.parts.pop(node)
        write(car, name, 1. if DETAIL else .4)
