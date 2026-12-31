"""Atelier commun des voitures. La Tontonya Karité sert de gabarit : 4,60 m de long, 1,78 m de large, 1,45 m de haut.
Chaque modèle de `gamme.py` choisit une silhouette, des mesures, une face avant, des feux, des jantes et un emblème ;
`Shape` déforme ensuite le gabarit. Dessins originaux : aucune calandre, aucun phare ni logo repris d'un vrai modèle.
"""
import math
import os
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from carrosserie import Skin, cushion, flat, inside, joined, lathe, mirrored, normals, rounded, smooth, tube
import carrosserie
import prestige

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'SimsBabi', 'Resources', 'Modeles')
P = None  # le modèle en cours, voir `gamme.py`
DETAIL = 2  # 2 : de près ; 1 : dans la rue ; 0 : au loin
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
    end = 9  # rang où finit le toit
    if P.family == 'deux':
        end = 10
        rows[8] = (1.18, (.80, .872, .89, .898, .853), (.20, .33, .59, .845, .965), ((.802, 1.01, 1.16), (.575, 1.395, 1.16), (.33, 1.445, 1.18), (0, 1.46, 1.19)))
        rows[9] = (1.62, (.79, .868, .89, .885, .845), (.22, .35, .61, .84, .98), ((.79, 1.03, 1.62), (.56, 1.368, 1.60), (.32, 1.422, 1.64), (0, 1.437, 1.65)))
        rows[10] = (1.93, (.77, .85, .872, .868, .825), (.24, .37, .61, .84, .99), ((.765, 1.05, 1.95), (.53, 1.325, 1.84), (.30, 1.388, 1.92), (0, 1.402, 1.95)))
        rows[11] = (2.10, (.735, .815, .84, .835, .79), (.26, .39, .61, .835, .99), ((.70, 1.05, 2.16), (.54, 1.06, 2.21), (.29, 1.065, 2.25), (0, 1.067, 2.26)))
    elif P.family == 'benne':
        end = 8
        rows[8] = (.98, (.80, .872, .888, .898, .854), (.20, .33, .59, .84, .96), ((.80, 1.0, .985), (.57, 1.385, .96), (.33, 1.432, .975), (0, 1.446, .98)))
        rows[9] = (1.09, (.80, .872, .89, .898, .86), (.21, .34, .60, .84, .965), ((.80, .998, 1.075), (.62, 1.003, 1.075), (.36, 1.003, 1.08), (0, 1.003, 1.08)))
        rows[10] = (1.80, (.80, .87, .888, .896, .86), (.23, .36, .61, .84, .965), ((.80, .998, 1.80), (.62, 1.003, 1.80), (.34, 1.003, 1.80), (0, 1.003, 1.80)))
        rows[11] = (2.16, (.79, .85, .87, .875, .84), (.27, .40, .61, .84, .965), ((.78, .996, 2.19), (.58, 1.0, 2.225), (.30, 1.0, 2.24), (0, 1.0, 2.245)))
    coupe = prestige.FAMILIES.get(P.family)
    if coupe:
        rows, end = coupe.rows, coupe.end
    box = prestige.BOXES.get(P.family)
    if box:
        rows, end = box.rows, box.end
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
    low, high = (coupe.face, coupe.back) if coupe else ((.20, .33, .53, .72), (.26, .39, .61, .84))
    if box:
        face, back, low, high = box.face, box.back, box.low, box.high
    for j, (x, z) in enumerate(face):
        for k, (y, push) in enumerate(zip(low, (.06, -.005, -.005, .012))):
            add(('a', j + 5, k), (x, y, z + push))
    for j, (x, z) in enumerate(back):
        for k, (y, push) in enumerate(zip(high, (-.07, .0, .012, -.03))):
            add(('r', j + 5, k), (x, y, z + push))
    if P.sculpt:
        v = [prestige.SCULPTS[P.sculpt](*p) for p in v]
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
            creases[tuple(sorted((p, q)))] = min(1, force * P.sharp)

    for s in range(last):
        crease(index[s, 3], index[s + 1, 3], .8)
        crease(index[s, 0], index[s + 1, 0], .5)
        crease(index[s, 5], index[s + 1, 5], .3 if 4 <= s < end else .1)
        if 4 <= s < end:
            crease(index[s, 6], index[s + 1, 6], .35 + 3 * P.boxy)
        if s < 4:
            crease(index[s, 6], index[s + 1, 6], .25)
    for k in range(5, 8):
        crease(index[4, k], index[4, k + 1], .55)
        crease(index[end, k], index[end, k + 1], .5)
        crease(index[0, k], index[0, k + 1], .4)
        crease(index[last, k], index[last, k + 1], .7)
    if P.prestige:
        prestige.fold(crease, index)
    # Carrures de 4x4 : bouclier, ailes et hayon plus plats.
    if P.boxy > .1:
        for i, (x, y, z) in enumerate(v):
            if abs(z) > 1.95 and .3 < y < .9:
                v[i] = (x * 1.035, y, z - math.copysign(.05 * max(0, .55 - abs(x)), z))
            if y > 1.3 and z > 1.3:
                v[i] = (x * 1.05, y + .025, z)
    s = smooth(v, faces, creases, 2 if fine else 1)
    sharp = s.sharp
    # Sens unique vers l'extérieur.
    outward = s.v - np.array([0, .75, 0]) * 1 - np.stack([np.zeros(len(s.v)), np.zeros(len(s.v)), s.v[:, 2] * .8], 1)
    if (outward * s.n).sum() < 0:
        s = s.turned()
    right = s.v[s.t][:, :, 0].min(1) > -1e-6
    s.tag[:] = 'corps'
    s.tag[~right] = 'jeter'
    s.drop('jeter')
    used = np.unique(s.t)
    new = {a: i for i, a in enumerate(used)}
    s = s.take('corps')
    s.sharp = {(new[a], new[b]) for a, b in sharp if a in new and b in new}
    return s


# ---------------------------------------------------------------- les lignes

SEDAN_SCREEN = rounded([(.655, 1.035), (.505, 1.408), (.25, 1.428), (-.25, 1.428), (-.505, 1.408), (-.655, 1.035), (-.3, 1.052), (.3, 1.052)], 2)
SEDAN_DOOR = rounded([(-.685, .30), (-.69, .60), (-.675, .945), (-.36, 1.18), (-.05, 1.352), (.15, 1.39), (.405, 1.399), (.40, .95), (.385, .30)], 2)
AHEAD = [(-.60, .995), (-.33, 1.17), (-.03, 1.335), (.16, 1.375), (.42, 1.385)]
# Par silhouette : vitres latérales, porte arrière, lunette.
SIDES = {
    'berline': (AHEAD + [(.72, 1.37), (.98, 1.315), (1.20, 1.215), (1.37, 1.09), (1.24, 1.045), (.4, 1.012)],
                [(.395, .30), (.41, .95), (.415, 1.399), (.72, 1.385), (.99, 1.332), (1.16, 1.255), (1.135, 1.05), (1.10, .86), (.98, .66), (.90, .30)],
                [(.60, 1.115), (.475, 1.36), (.22, 1.392), (-.22, 1.392), (-.475, 1.36), (-.60, 1.115), (-.25, 1.125), (.25, 1.125)]),
    'deux': (AHEAD + [(.80, 1.38), (1.20, 1.36), (1.52, 1.315), (1.70, 1.23), (1.76, 1.10), (1.5, 1.05), (.4, 1.012)],
             [(.395, .30), (.41, .95), (.415, 1.399), (.72, 1.394), (1.02, 1.382), (1.12, 1.34), (1.14, 1.05), (1.10, .86), (.98, .66), (.90, .30)],
             [(.59, 1.11), (.475, 1.30), (.22, 1.345), (-.22, 1.345), (-.475, 1.30), (-.59, 1.11), (-.25, 1.10), (.25, 1.10)]),
    'benne': (AHEAD + [(.70, 1.375), (.83, 1.35), (.90, 1.24), (.915, 1.08), (.84, 1.035), (.4, 1.012)],
              [(.395, .30), (.41, .95), (.415, 1.399), (.70, 1.390), (.87, 1.365), (.945, 1.24), (.95, 1.0), (.95, .80), (.94, .30)],
              [(.62, 1.07), (.50, 1.34), (.22, 1.375), (-.22, 1.375), (-.50, 1.34), (-.62, 1.07), (-.25, 1.07), (.25, 1.07)]),
}
# Phares, abscisse déroulée autour de l'angle avant : contour, feu de jour (hauteur, pente), blocs lumineux (x, y, rayon).
LAMPS = {
    'amande': ([(.45, .667), (.47, .742), (.75, .785), (1.00, .812), (1.20, .822), (1.10, .765), (.84, .705), (.62, .668)], (.757, .085), [(.575, .708, .03), (.675, .724, .03)]),
    'fin': ([(.42, .715), (.44, .772), (.75, .798), (1.02, .815), (1.18, .818), (1.05, .775), (.80, .735), (.60, .715)], (.768, .06), [(.54, .744, .022), (.61, .749, .022), (.68, .755, .022)]),
    'large': ([(.47, .64), (.45, .775), (.70, .80), (.98, .81), (1.06, .78), (1.02, .70), (.86, .645), (.62, .625)], (.77, .03), [(.565, .705, .043), (.685, .71, .035)]),
    'carre': ([(.50, .635), (.50, .80), (.68, .81), (.92, .81), (.96, .78), (.95, .67), (.90, .635), (.70, .63)], (.78, .0), [(.60, .715, .05), (.715, .715, .032)]),
    'goutte': ([(.50, .65), (.46, .72), (.62, .80), (.90, .865), (1.16, .885), (1.12, .82), (.92, .715), (.70, .655)], (.775, .16), [(.595, .72, .036), (.695, .752, .028)]),
    'biseau': ([(.40, .74), (.42, .785), (.80, .80), (1.12, .80), (1.10, .74), (.92, .66), (.72, .645), (.58, .69)], (.77, .02), [(.60, .725, .03), (.70, .715, .034)]),
}
TAILS = {
    'large': [(.40, .865), (.42, .945), (.72, .955), (1.02, .955), (1.22, .935), (1.12, .86), (.90, .80), (.66, .80)],
    'fin': [(.36, .875), (.37, .925), (.72, .945), (1.05, .95), (1.25, .935), (1.10, .895), (.90, .865), (.66, .86)],
    'haut': [(.60, .72), (.585, .93), (.64, 1.01), (.80, 1.02), (.98, .99), (1.06, .93), (.90, .80), (.76, .72)],
    'carre': [(.60, .70), (.60, .93), (.66, .94), (.90, .94), (.93, .92), (.93, .74), (.88, .70), (.70, .69)],
    'coude': [(.44, .85), (.45, .93), (.74, .95), (1.12, .955), (1.10, .87), (.94, .80), (.86, .70), (.70, .71), (.68, .84)],
}
# Calandre : contour, sens des lames, nombre.
GRILLES = {
    'basse': ([(.64, .30), (.50, .52), (.3, .55), (-.3, .55), (-.50, .52), (-.64, .30), (-.4, .265), (.4, .265)], 'x', 4),
    'fente': ([(.60, .31), (.55, .42), (.3, .44), (-.3, .44), (-.55, .42), (-.60, .31), (-.4, .285), (.4, .285)], 'x', 3),
    'bouclier': ([(.34, .30), (.43, .50), (.38, .70), (.2, .725), (-.2, .725), (-.38, .70), (-.43, .50), (-.34, .30)], 'x', 7),
    'barres': ([(.47, .57), (.47, .78), (.3, .79), (-.3, .79), (-.47, .78), (-.47, .57), (-.3, .56), (.3, .56)], 'y', 11),
    'nid': ([(.50, .32), (.58, .46), (.42, .66), (.2, .68), (-.2, .68), (-.42, .66), (-.58, .46), (-.50, .32)], 'xy', 5),
    'sourire': ([(.60, .44), (.62, .56), (.3, .53), (-.3, .53), (-.62, .56), (-.60, .44), (-.35, .33), (.35, .33)], 'x', 3),
}

LAMPS.update(prestige.LAMPS)
TAILS.update(prestige.TAILS)
GRILLES.update(prestige.GRILLES)


def contours():
    """Contours du modèle en cours, posés dans les noms que lisent les découpes."""
    global GLASS, FRONT_DOOR, REAR_DOOR, SCREEN, REAR_SCREEN, LAMP, TAIL, GRILLE
    coupe = prestige.FAMILIES.get(P.family)
    # Un coupé n'a pas de porte arrière : son contour part loin de la voiture.
    box = prestige.BOXES.get(P.family)
    glass, door, screen = (box.glass, box.rear_door, box.rear) if box else (coupe.glass, [(9, 0), (9, 1), (10, 1), (10, 0)], coupe.rear) if coupe else SIDES[P.family]
    FRONT_DOOR, SCREEN = (rounded(coupe.door, 2), rounded(coupe.screen, 2)) if coupe else (rounded(box.door, 1), rounded(box.screen, 2)) if box else (SEDAN_DOOR, SEDAN_SCREEN)
    GLASS, REAR_DOOR, REAR_SCREEN = rounded(glass, 2), rounded(door, 2), rounded(screen, 2)
    if P.corner < 2 and coupe:
        GLASS, FRONT_DOOR, REAR_SCREEN, SCREEN = (rounded(c, P.corner) for c in (glass, coupe.door, screen, coupe.screen))
    lamp = [(u, y + .5 * max(0, u - .89)) for u, y in LAMPS[P.lamp][0]] if coupe and P.lamp not in prestige.FRONTAL else LAMPS[P.lamp][0]
    LAMP, TAIL, GRILLE = rounded(lamp, 2), rounded(TAILS[P.tail], 2 if coupe else P.corner), rounded(GRILLES[P.grille][0], 2 if coupe else P.corner)


class Shape:
    """Passe du gabarit aux vraies mesures du modèle : longueurs, hauteurs, largeur, pare-brise, museau, pavillon."""

    def __init__(self):
        half = P.wheelbase / 2
        shift = (P.rear - P.front) / 2
        self.axles = (-half - shift, half - shift)
        front, back = self.axles
        self.z = self.table((-2.31, -1.36, REAR_AXLE.get(P.family, 1.34), 2.31), (front - P.front, front, back, back + P.rear), .22)
        self.y = self.table(prestige.FAMILIES[P.family].heights if P.family in prestige.FAMILIES else (0, .19, .95, 1.47), (0, P.clearance, P.belt, P.height - .02), .06)
        self.wide = P.width / 1.78

    @staticmethod
    def table(source, target, blur):
        x = np.linspace(-3.5, 3.5, 2801)
        slopes = np.diff(target) / np.diff(source)
        slope = slopes[np.clip(np.searchsorted(source, x) - 1, 0, len(slopes) - 1)]
        k = int(blur / (x[1] - x[0]))
        slope = np.convolve(np.pad(slope, k, 'edge'), np.ones(2 * k + 1) / (2 * k + 1), 'valid')
        y = np.concatenate([[0], np.cumsum((slope[1:] + slope[:-1]) / 2 * np.diff(x))])
        # Le décalage laissé par l'adoucissement est réparti entre les repères.
        gap = np.array(target) - np.interp(source, x, y)
        return x, y + np.interp(x, source, gap)

    def __call__(self, v):
        x, y, z = np.asarray(v, float).T
        if P.family in prestige.FAMILIES:
            return np.stack([x * self.wide, np.interp(y, *self.y), np.interp(z, *self.z)], 1)
        up = np.clip((y - .98) / .42, 0, 1.2)
        ahead = np.clip((.45 - z) / .5, 0, 1)
        behind = np.clip((z - 1.25) / .5, 0, 1)
        ahead, behind = ahead * ahead * (3 - 2 * ahead), behind * behind * (3 - 2 * behind)
        nose = np.clip((-.62 - z) / .9, 0, 1)
        nose = nose * nose * (3 - 2 * nose)
        lift = P.nose * nose * np.clip((y - .45) / .3, 0, 1)
        zz = z - P.upright * up * ahead + P.back * up * behind
        return np.stack([x * self.wide * (1 + P.boxy * np.clip(up, 0, 1)), np.interp(y + lift, *self.y), np.interp(zz, *self.z)], 1)

    def apply(self, s):
        if not len(s.v):
            return s
        h = 1e-3
        jacobian = np.stack([(self(s.v + h * e) - self(s.v - h * e)) / (2 * h) for e in np.eye(3)], 2)
        n = np.einsum('nji,nj->ni', np.linalg.inv(jacobian), s.n)
        return Skin(self(s.v), n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None], s.t)

    def back_to_model(self, v):
        """Point du gabarit qui donne `v` une fois déformé."""
        v = np.asarray(v, float)
        p = v.copy()
        for _ in range(40):
            p = p - (self(p) - v) * .8
        return p


REAR_AXLE = {'benne': 1.50}


def front_u(x, z):
    return np.abs(x) + np.maximum(0, z + 2.27)


def lamp_u(x, z):
    """Phares ronds : dessinés de face. Les autres suivent l'angle de l'aile."""
    return np.abs(x) if P.lamp in prestige.FRONTAL else front_u(x, z)


def lamp_v(x, y, z):
    """Hauteur dans le dessin du phare. Sur le dessus presque plat d'une aile basse, la longueur prend le relais."""
    return y + .5 * np.maximum(0, z + 2.10) if P.family in prestige.FAMILIES and P.lamp not in prestige.FRONTAL else y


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
        skins = [s for s in skins if s is not None and len(s.t)]
        if not skins:
            return
        skin = joined(*skins)
        self.parts.setdefault(node, []).append((paint, joined(skin, mirrored(skin)) if both else skin))


GAP = .004


def shell(car):
    s = body(DETAIL > 1)
    base = Skin(s.v.copy(), s.n.copy(), s.t.copy())
    base.sharp = s.sharp
    whole = Skin(s.v, s.n, s.t)
    whole.top = lambda x, z: whole.v[:, 1][np.argsort((whole.v[:, 0] - x) ** 2 + (whole.v[:, 2] - z) ** 2 + 9 * (whole.v[:, 1] < 1.1))[:3]].mean()
    s.whole = whole
    s.near = lambda x, y: whole.at(x, y, True)
    arch = lambda x, y, z, axle: np.hypot(*(SHAPE(np.stack([x, y, z], 1)).T[[2, 1]] - np.array([[axle], [P.wheel]]))) - P.wheel - .047
    (prestige.carve if P.family in prestige.FAMILIES else carve)(s, arch)
    if P.prestige:
        prestige.crisp(s, base)
    dress(car, s)
    return s


def open_lid(car, s):
    """Le coffre devient une pièce mobile, avec ce qu'il porte ; derrière, un bac."""
    lid, whole = s.lid, P.family in ('deux', 'cube')

    def field(x, y, z):
        f = lid(np.abs(x), y, z)
        # Un hayon emporte sa vitre.
        return np.minimum(f, np.maximum(inside(REAR_SCREEN, np.abs(x), y) - .004, 1. - z)) if whole else f

    moving = []
    for i, (paint, q) in enumerate(car.parts['caisse']):
        middle = q.v[q.t].mean(1)
        hit = (field(*middle.T) < 0) & (middle[:, 2] > .9)
        if not hit.any():
            continue
        if paint == 'feu':
            # Un bandeau de feux se partage net au bord du coffre.
            q.cut(field, 'mobile')
            hit = q.tag == 'mobile'
        moving.append((paint, Skin(q.v, q.n, q.t[hit])))
        car.parts['caisse'][i] = (paint, Skin(q.v, q.n, q.t[~hit]))
    if not moving:
        return
    skin = [q for paint, q in moving if paint == 'peinture']
    points = np.concatenate([q.v[q.t].reshape(-1, 3) for paint, q in moving if whole or paint == 'peinture'])
    if P.family == 'benne':
        name, hinge = 'coffre_bas', points[points[:, 1].argmin()]
    elif whole:
        name, hinge = 'coffre', points[points[:, 1].argmax()]
    else:
        name, hinge = 'coffre', points[points[:, 2].argmin()]
    car.parts[name] = moving
    car.add(name, 'noir', *[q.sunk(.02).turned() for q in skin], both=False)
    car.pivots[name] = (0, hinge[1], hinge[2])
    if P.family == 'benne':
        return
    low, high, front, back = (.46, .99, 1.30, 2.12) if not whole else (.46, .98, 1.38, 2.14)
    if P.family in prestige.FAMILIES:
        low, high, front, back = hinge[1] - .32, hinge[1] - .10, hinge[2] + .04, 2.0
    mid, deep = (front + back) / 2, back - front
    walls = [cushion((0, low, mid), (1.14, .02, deep), 0, -1), cushion((0, (low + high) / 2, front), (1.14, high - low, .02), 0, -1), cushion((0, low + .10, back), (1.14, .20, .02), 0, -1)]
    walls += [cushion((x, (low + high) / 2, mid), (.02, high - low, deep), 0, -1) for x in (-.575, .575)]
    car.add('caisse', 'moquette' if P.prestige else 'noir', *walls, both=False)


def carve(s, arch):
    """Vitres, feux, calandre, portes et joints, tracés sur la peau."""
    for z in SHAPE.axles:
        s.cut(lambda x, y, zz, z=z: np.maximum(arch(x, y, zz, z), .5 - x), 'passage')
    s.drop('passage')
    s.cut(side(GLASS), 'vitre')
    s.cut(limited(SCREEN, lambda x, y, z: x, lambda x, y, z: y, lambda x, y, z: z - .1), 'parebrise')
    s.cut(limited(REAR_SCREEN, lambda x, y, z: x, lambda x, y, z: y, lambda x, y, z: .8 - z), 'lunette')
    s.cut(limited(LAMP, lambda x, y, z: lamp_u(x, z), lambda x, y, z: y, lambda x, y, z: z + 1.6), 'phare')
    s.cut(limited(TAIL, lambda x, y, z: rear_u(x, z), lambda x, y, z: y, lambda x, y, z: 1.6 - z), 'feu')
    s.cut(limited(GRILLE, lambda x, y, z: x, lambda x, y, z: y, lambda x, y, z: z + 1.9), 'calandre')
    # Filet noir entre les phares, bandeau de feu à l'arrière.
    if P.panel:
        s.cut(lambda x, y, z: (.36 if P.ambulance else 1.15) - z, 'tole', ['vitre'])
        s.tag[s.tag == 'tole'] = 'corps'
    s.cut(lambda x, y, z: np.maximum(x - .5, z + 2), 'nez', ['corps'])
    if P.strip:
        s.band(lambda x, y, z: y - .725 if P.lamp in ('fin', 'biseau') else y - .682, .015, 'filet', ['nez'])
    s.tag[s.tag == 'nez'] = 'corps'
    s.cut(lambda x, y, z: np.maximum(x - .45, 2 - z), 'dos', ['corps'])
    if P.bar:
        s.band(lambda x, y, z: y - .905, .017, 'bandeau', ['dos'])
    s.tag[s.tag == 'dos'] = 'corps'
    # Bas de caisse et bas de bouclier en plastique noir.
    s.cut(lambda x, y, z: y - (np.interp(z, (1.7, 2.05), (.262, .40)) if P.prestige else np.where(z > 1.95, .40, .262)) - P.cladding * .07, 'bas', ['corps'])
    # Portes : la pièce s'arrête un peu avant la ligne, le jour qui reste fait le joint.
    for name, contour in (('avant', FRONT_DOOR), ('arriere', REAR_DOOR)):
        field = side(contour)
        s.cut(lambda *p: field(*p) - GAP, 'joint', ['corps', 'bas'])
        s.cut(lambda *p: field(*p) + GAP, 'porte_' + name, ['joint'])
        s.cut(field, 'vitre_' + name, ['vitre'])
        if P.prestige:
            s.tag[(s.tag == 'joint') & (field(*s.v[s.t].mean(1).T) < -2 * GAP)] = 'porte_' + name
    hood = lambda x, y, z: np.maximum(x - (.725 + .02 * (z + 2)), np.where(y > .7, -2.155 + .55 * np.maximum(0, x - .15) ** 2.2 - z, .5))
    s.band(lambda x, y, z: np.maximum.reduce([hood(x, y, z), z + .955 - .55 * x ** 2]), GAP, 'joint', ['corps'])
    if P.cladding:
        for z in SHAPE.axles:
            s.cut(lambda x, y, zz, z=z: np.maximum(arch(x, y, zz, z) - .05, .5 - x), 'bas', ['corps'])
    trunk = lambda x, y, z: np.maximum.reduce([x - np.where(y > 1.0, .655, .60 + (y - .7) * .15), .70 - y, 1.80 - .28 * x ** 2 - z])
    if P.family in ('deux', 'cube'):
        trunk = lambda x, y, z: np.maximum.reduce([x - np.where(y > 1.0, .62, .60), .62 - y, 1.86 - z])
    if P.family == 'benne':
        trunk = lambda x, y, z: np.maximum.reduce([x - .70, .60 - y, 2.05 - z])
        s.cut(lambda x, y, z: np.maximum.reduce([x - .70, 1.13 - z, z - 2.13, .93 - y]), 'benne', ['corps'])
        s.drop('benne')
    s.band(trunk, GAP, 'joint', ['corps'])
    s.lid = trunk
    s.cut(lambda x, y, z: np.maximum.reduce([np.hypot(z - (1.52 if P.family != 'benne' else 1.12), y - .80) - .068, .5 - x]) * 1, 'trappe', ['corps'])


def dress(car, s):
    """Range chaque zone découpée dans sa pièce et sa matière."""
    pillar = prestige.FAMILIES[P.family].pillar if P.family in prestige.FAMILIES else .405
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
            piece.band(lambda x, y, z: z - pillar - .03 * (y - 1.2), .045, 'cadre', ['corps'])
            if zone == 'vitre_arriere':
                piece.band(lambda x, y, z: z - 1.06 - .1 * (y - 1.2), .012, 'cadre', ['corps'])
        else:
            contour = SCREEN if zone == 'parebrise' else REAR_SCREEN
            piece.cut(lambda x, y, z: -(inside(contour, x, y) + .022), 'cadre')
        glass, frame = piece.take('corps').sunk(.004), piece.take('cadre')
        if P.prestige and DETAIL > 1 and node.startswith('porte') and len(frame.t):
            car.add(node, 'noir', frame.moved((-.006, 0, 0)).turned())  # l'envers du cadre se voit porte ouverte
        car.add(node, 'verre', glass)
        car.add(node, 'brillant', frame)
    # Optiques : boîtier sombre en creux, blocs lumineux, glace par-dessus.
    lamp, deep = s.take('phare'), s.take('phare').moved((-.02, 0, .05))
    thin = prestige.thinned if P.prestige else lambda piece: piece
    car.add('caisse', 'noir', thin(deep), lamp.rim(deep))
    if DETAIL > 1:
        car.add('caisse', 'verre', lamp)
    strip = s.take('phare')
    strip.cut(lambda x, y, z: inside(LAMP, lamp_u(x, z), lamp_v(x, y, z)) + .012, 'dedans')
    strip.cut(lambda x, y, z: (LAMPS[P.lamp][1][0] + LAMPS[P.lamp][1][1] * (lamp_u(x, z) - .6)) - lamp_v(x, y, z), 'jour', ['dedans'])
    car.add('caisse', 'phare', strip.take('jour').moved((-.004, 0, .012)))
    coupe = P.family in prestige.FAMILIES
    if coupe:
        prestige.lenses(car, lamp, LAMPS[P.lamp][2])
    for x, y, radius in () if not DETAIL or coupe else LAMPS[P.lamp][2]:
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
    car.add('caisse', 'noir', thin(deep), hole.rim(deep))
    if P.strip:
        car.add('caisse', 'brillant', s.take('filet').moved((0, 0, .006)), s.take('filet').rim(s.take('filet').moved((0, 0, .006))))
    outline, way, count = np.array(GRILLES[P.grille][0]), GRILLES[P.grille][1], GRILLES[P.grille][2]
    paint = 'chrome' if P.shiny else 'noir'
    low, high = outline[:, 1].min(), outline[:, 1].max()
    grid = np.linspace(-.66, .66, 133)
    near = s.near
    if P.prestige:
        front = prestige.relief(s.whole, np.array([(x, y, 0) for x in np.linspace(-.6, .6, 9) for y in (low, (low + high) / 2, high)]), True, True)
        near = lambda x, y: front([(x, y)])[0]
    if 'x' in way:
        for y in np.linspace(low, high, count + 2)[1:-1]:
            inner = grid[inside(GRILLE, grid, np.full(len(grid), y)) < -.012]
            if len(inner):
                car.add('caisse', paint, tube([(x, y, near(abs(x), y) + .014) for x in np.linspace(inner[0], inner[-1], 5 if count > 8 and P.prestige else 11)], .011 if count < 9 else .006, 3), both=False)
    if 'y' in way:
        for x in np.linspace(-abs(outline[:, 0]).max(), abs(outline[:, 0]).max(), (count if way == 'y' else 9 if count < 9 else 13) + 2)[1:-1]:
            tall = np.linspace(low, high, 41)
            inner = tall[inside(GRILLE, np.full(41, x), tall) < -.01]
            if len(inner):
                car.add('caisse', paint, tube([(x, y, near(abs(x), y) + .014) for y in (inner[0], np.mean(inner), inner[-1])], .012 if way == 'y' or count < 9 else .006, 3), both=False)
    for name in ('porte_avant', 'porte_arriere'):
        skin = s.take(name)
        if not len(skin.t):
            continue
        inner = skin.moved((-.02, 0, 0))
        car.add(name, 'peinture', skin, skin.rim(inner))
        if DETAIL > 1:
            door_card(car, name, skin)
        elif name == 'porte_avant':
            mirror(car)


def door_card(car, name, skin):
    """Habillage intérieur de la porte, accoudoir, poignées."""
    low = Skin(skin.v, skin.n, skin.t)
    coupe = prestige.FAMILIES.get(P.family)
    fit = (lambda piece: prestige.settle(piece).moved((-.045, 0, 0))) if coupe else lambda piece: piece
    low.cut(lambda x, y, z: y - (coupe.sill if coupe else .985), 'carte')
    card = low.take('carte').moved((-.055, 0, 0)).turned()
    if P.prestige:
        card = prestige.thinned(card, .45)
    car.add(name, 'tissu', card)
    upper = low.take('corps').moved((-.03, 0, 0))
    if len(upper.t):
        car.add(name, 'tableau', upper.turned())
    z = -.12 if name == 'porte_avant' else .66
    car.add(name, 'tableau', fit(cushion((.775, .70, z + .02), (.07, .045, .46), 0, 0)), fit(cushion((.772, .955, z + (.10 if name == 'porte_avant' else .0)), (.05, .035, .66 if name == 'porte_avant' else .5), 0, 0)))
    car.add(name, 'chrome', fit(cushion((.775, .80, z - .14), (.02, .025, .09), 0, 1)))
    grip = .27 if name == 'porte_avant' else .95
    high = .855
    if coupe:
        grip, high = coupe.pillar - .13, coupe.heights[2] - .055
    # La poignée suit le flanc.
    near = np.argmin((skin.v[:, 1] - high) ** 2 + (skin.v[:, 2] - grip) ** 2)
    x = skin.v[near, 0]
    if not coupe:
        car.add(name, 'peinture', cushion((x + .018, high + .002, grip), (.022, .026, .19), 0, 2))
        car.add(name, 'brillant', cushion((x + .001, .853, grip + .005), (.012, .052, .13), 0, -1))
    else:  # affleurante
        car.add(name, 'brillant', cushion((x + .001, high, grip), (.012, .030, .17), 0, -1))
    if name == 'porte_avant':
        mirror(car)


def mirror(car):
    by = prestige.FAMILIES[P.family].mirror if P.family in prestige.FAMILIES else (0, 0, 0)
    if P.prestige:
        return prestige.mirror(car, np.array(by))

    def sweep(v):
        v = v.copy()
        v[:, 2] += (v[:, 0] + .03) * .35 - .25 * v[:, 1] * (v[:, 2] < 0)
        v[:, 1] *= 1 - .9 * (v[:, 0] - .02)
        return v

    shape = cushion((.965, 1.045, -.52), (.20, .13, .13), 0, 2, .35, 0, sweep)
    shape.cut(lambda x, y, z: (-.485 + (x - .93) * .35) - z, 'dos')
    car.add('porte_avant', 'peinture', shape.take('corps').moved(by))
    car.add('porte_avant', 'brillant', shape.take('dos').moved(by))
    glass = cushion((0, 0, 0), (.165, .10, .004), 0, 0, .8, 0, lambda v: v + np.stack([0 * v[:, 0], 0 * v[:, 0], v[:, 0] * .35], 1))
    car.add('porte_avant', 'miroir', glass.moved((.965, 1.045, -.438)).moved(by))
    car.add('porte_avant', 'brillant', cushion((.875, .985, -.545), (.11, .04, .07), 0, 1).moved(by))


# ---------------------------------------------------------------- roues, dessous, habitacle

# Jantes : branches doubles ou simples, nombre, demi-largeurs du moyeu au bord.
RIMS = {'y': (True, 5, (.021, .017, .014, .016)), 'dix': (False, 10, (.013, .013, .015, .021)), 'six': (False, 6, (.030, .034, .038, .046)), 'tole': (False, 8, (.026, .044, .056, .062)), 'lame': (True, 7, (.014, .013, .012, .02)), 'cinq': (False, 5, (.034, .030, .034, .055)), **prestige.RIMS}


def wheel(tread=1.):
    sides = (10, 16, 26)[DETAIL] if P.prestige else (10, 18, 28)[DETAIL]
    tire = lathe([(-.088, .222), (-.106, .27), (-.088, .317), (-.05, .325), (.05, .325), (.088, .317), (.106, .27), (.088, .222)], sides)
    barrel = lathe([(.092, .226), (.098, .218), (.084, .211), (-.05, .20)], sides)
    back = lathe([(.012, 0), (.008, .20)], sides // 2)
    v, t = [], []
    twin, count, wide = RIMS[P.rim][:3]
    twist = RIMS[P.rim][3] if len(RIMS[P.rim]) > 3 else 0
    for i in range(count):
        # Branche en Y ou droite, creusée vers le moyeu.
        for sign in (-1, 1) if DETAIL and twin else (0,):
            base = 2 * math.pi * i / count
            path = [(.052, .035, sign * .05), (.066, .09, sign * .07), (.074, .15, sign * .125), (.086, .212, sign * .19)]
            if twist:
                path = [(x, r, a + twist * (r / .212) ** 2) for x, r, a in path]
            start = len(v)
            for (x, r, a), w in zip(path, wide):
                c, d = math.cos(base + a), math.sin(base + a)
                for k, (dx, dw) in enumerate(((-.03, -1.25), (0, -.8), (0, .8), (-.03, 1.25))):
                    v.append((x + dx, r * c - dw * w * (1 if DETAIL or not twin else 2.6) * d, r * d + dw * w * (1 if DETAIL or not twin else 2.6) * c))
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
    if P.low != 1:
        # Pneu taille basse : la jante grandit, le pneu garde son rayon.
        tire.v[:, 1:] *= (1 + (P.low - 1) * np.clip((.325 - np.hypot(tire.v[:, 1], tire.v[:, 2])) / .103, 0, 1))[:, None]
        for piece in (spokes, barrel, hub, back, disc):
            piece.v[:, 1:] *= P.low
    if tread != 1:
        tire.v[:, 0] *= tread
        for piece in (spokes, barrel, hub, back, disc):
            piece.v[:, 0] += .092 * (tread - 1)
    return {'pneu': tire, 'jante': joined(spokes, outward(barrel, 'in'), outward(hub, 'x')), 'jante_creux': outward(back, 'x'), 'chrome': outward(disc, 'x')}


def outward(s, mode):
    """Oriente les normales d'une pièce de révolution : vers l'axe, vers +x ou vers l'extérieur."""
    radial = s.v * (0, 1, 1)
    want = {None: radial, 'in': -radial + (.05, 0, 0), 'x': np.tile([1., 0, 0], (len(s.v), 1))}[mode]
    if (want * s.n).sum() < 0:
        s.n = -s.n
    return s


def under(car, s):
    """Passages de roue, plancher, montant central et seuils."""
    coupe = prestige.FAMILIES.get(P.family)
    post, back = (coupe.post, coupe.post_z) if coupe else ([(.80, .22), (.815, .60), (.80, .95), (.70, 1.17), (.585, 1.40)], .40)
    for a, b in zip(post, post[1:]):
        v = [(x + dx, y, back + dz) for x, y in (a, b) for dx, dz in ((-.05, -.05), (0, -.05), (0, .05), (-.05, .05))]
        t = [f for k in range(4) for f in ((k, (k + 1) % 4, 4 + (k + 1) % 4), (k, 4 + (k + 1) % 4, 4 + k))]
        piece = flat(Skin(v, np.zeros((8, 3)), t))
        middle = np.array([(a[0] + b[0]) / 2 - .025, (a[1] + b[1]) / 2, back])
        piece.n *= np.sign(((piece.v - middle) * piece.n).sum(1))[:, None]
        car.add('caisse', 'tableau', piece)
    drop = coupe.floor - .19 if coupe else 0
    car.add('caisse', 'tableau', cushion((.735 if coupe else .785 if P.prestige else .765, .265 + drop, 0), (.10, .11, 1.9), 0, 0))
    for z in SHAPE.axles:
        center = SHAPE.back_to_model([(0, P.wheel, z)])[0]
        if P.prestige:
            car.add('caisse', 'moquette', prestige.arch_lining(s, z, center, *((.62, coupe.heights[2] - .11) if coupe else (.52, .80))))
            continue
        arc = np.linspace(-.18 * math.pi, 1.18 * math.pi, 17)
        round_ = P.wheel + .047
        v = SHAPE.back_to_model([((.858 + .024 * max(0, math.sin(a))) * SHAPE.wide if out else .52 * SHAPE.wide, max(.17, P.wheel + round_ * math.sin(a)), z + round_ * math.cos(a)) for a in arc for out in (1, 0)])
        t = [f for i in range(16) for f in ((i * 2, i * 2 + 1, i * 2 + 3), (i * 2, i * 2 + 3, i * 2 + 2))]
        v = np.array(v)
        n = center - v
        n[:, 0] = 0
        car.add('caisse', 'moquette', Skin(v, n / np.linalg.norm(n, axis=1)[:, None], t))
        z = center[2]
        disc = [(.52, .17, z - .5), (.52, .17, z + .5), (.52, .75, z + .5), (.52, .75, z - .5)]
        car.add('caisse', 'moquette', Skin(disc, np.tile([1., 0, 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]))
    down = [(-.50, .19 + drop, -2.1), (.50, .19 + drop, -2.1), (.50, .26 + drop, 2.1), (-.50, .26 + drop, 2.1)]
    car.add('caisse', 'moquette', Skin(down, np.tile([0, -1., 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    mid = [(-.80, .19 + drop, -.98), (.80, .19 + drop, -.98), (.80, .19 + drop, .96), (-.80, .19 + drop, .96)]
    car.add('caisse', 'moquette', Skin(mid, np.tile([0, -1., 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    car.add('caisse', 'moquette', Skin([(a, .26 + drop * .8, c) for a, b, c in mid], np.tile([0, 1., 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    wall = [(-.79, .24, -.86), (.79, .24, -.86), (.79, .93, -.94), (-.79, .93, -.94)]
    if coupe:
        wall = [prestige.place(p) for p in wall]
    car.add('caisse', 'moquette', Skin(wall, np.tile([0, 0, 1.], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    if not P.prestige:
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
    coupe = prestige.FAMILIES.get(P.family)
    lining = body()
    for contour, u, v, keep in ((GLASS, 2, 1, lambda p: .35 - p[0]), (FRONT_DOOR, 2, 1, lambda p: .35 - p[0]), (REAR_DOOR, 2, 1, lambda p: .35 - p[0]), (SCREEN, 0, 1, lambda p: p[2] - (coupe.header if coupe else .1)), (REAR_SCREEN, 0, 1, lambda p: (coupe.rear_from if coupe else .8) - p[2])):
        lining.cut(lambda *p: np.maximum(inside(contour, p[u], p[v]), keep(p)), 'jour', ['corps'])
    bottom, end = coupe.lining if coupe else (1.0, {'berline': 1.75, 'benne': 1.0}.get(P.family, 2.2))
    lining.cut(lambda x, y, z: np.maximum.reduce([bottom - y, z - end, -.9 - z]), 'haut', ['corps'])
    roof = lining.take('haut').sunk(.022).turned()
    car.add('habitacle', 'beige', prestige.thinned(roof, .4) if P.prestige else roof)
    if coupe:
        prestige.back_of_cabin(car)
    done = len(car.parts['habitacle'])
    if coupe:
        for x in (-.37, .37):
            soft, pads, foot = prestige.bucket(x, .0)
            car.add('habitacle', 'tissu', soft, both=False)
            car.add('habitacle', 'tableau', pads, foot, both=False)
    else:
        rows_of_seats(car)
    dashboard(car)
    if coupe:
        car.parts['habitacle'][done:] = [(paint, prestige.settle(piece)) for paint, piece in car.parts['habitacle'][done:]]


def rows_of_seats(car):
    for x in (-.37, .37):
        soft, pads, posts, foot = (piece.moved((0, -.07, 0)) for piece in seat(x, .0))
        car.add('habitacle', 'tissu', soft, both=False)
        car.add('habitacle', 'tableau', pads, foot, both=False)
        car.add('habitacle', 'chrome', posts, both=False)
    bench = [cushion((x, .46, .86), (.62, .20, .50), 6, 0, .75) for x in (-.33, .33)]
    bench += [cushion((x, .82, 1.17), (.62, .66, .15), 22, 0, .75) for x in (-.33, .33)]
    bench += [cushion((x, 1.17, 1.33), (.25, .13, .09), 16, 0) for x in (-.40, .40)]
    if P.family == 'benne':
        bench = [b.moved((0, 0, -.36)) for b in bench]
    car.add('habitacle', 'tissu', *bench, both=False)
    if P.family != 'benne':
        car.add('habitacle', 'tableau', cushion((0, 1.03, 1.55), (1.22, .03, .42), -3, -1), both=False)


def dashboard(car):
    """Planche de bord, console, pédales et volant."""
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
    done = len(car.parts['habitacle'])
    car.add('habitacle', 'tableau', tube([(0, 1.375, -.30), (0, 1.33, -.30)], .008, 5), cushion((0, 1.31, -.295), (.22, .065, .03), 0, 2), both=False)
    car.add('habitacle', 'miroir', cushion((0, 1.31, -.279), (.20, .05, .006), 0, 1), both=False)
    if P.family in prestige.FAMILIES:  # pare-brise très couché : le rétroviseur recule
        car.parts['habitacle'][done:] = [(paint, piece.moved((0, -.04, .09))) for paint, piece in car.parts['habitacle'][done:]]
    for x in () if P.family in prestige.FAMILIES else (-.31, .31):
        car.add('habitacle', 'beige', cushion((x, 1.35, -.01), (.30, .012, .13), -12, -1), both=False)
    # Volant, autour de son axe.
    ring = [(.182 * math.cos(a), .182 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 26, endpoint=False)]
    car.add('volant', 'noir', tube(ring, .0145, 6, True), cushion((0, -.005, -.012), (.15, .115, .04), 0, 2), both=False)
    car.add('volant', 'tableau', *[tube([(.06 * math.cos(a), .06 * math.sin(a), -.012), (.175 * math.cos(a), .175 * math.sin(a), -.002)], .013, 6) for a in (.12, math.pi - .12, -math.pi / 2)], both=False)
    car.add('volant', 'or', emblem(.022, .010), both=False)
    car.add('habitacle', 'tableau', tube([(.37, .885, -.52), (.37, .905, -.40)], .03, 10), tube([(.30, .90, -.425), (.22, .915, -.415)], .007, 5), tube([(.44, .90, -.425), (.52, .915, -.415)], .007, 5), both=False)


def emblem(size, z):
    """Emblème de la marque, dans le plan xy, tourné vers +z. Dessins originaux."""
    v, t = [], []

    def leaf(points, lift):
        k = len(v)
        v.append((*np.mean(points, 0), z + lift))
        v.extend((x, y, z) for x, y in points)
        t.extend((k, k + 1 + i, k + 1 + (i + 1) % len(points)) for i in range(len(points)))

    w = np.linspace(0, 2 * math.pi, 16, endpoint=False)
    pair = lambda points, lift=.12: [leaf([(d * size * x, size * y) for x, y in points], size * lift) for d in (-1, 1)]
    one = lambda points, lift=.2: leaf([(size * x, size * y) for x, y in points], size * lift)
    if P.brand in prestige.EMBLEMS:
        prestige.EMBLEMS[P.brand](leaf, one, pair, w, size)
    elif P.brand == 'Tontonya':  # noix de karité et deux feuilles
        leaf([(size * .52 * math.cos(a), size * (.72 * math.sin(a) - .12)) for a in w], size * .3)
        pair(((.10, .66), (.42, .95), (.95, 1.08), (1.28, .86), (.98, .60), (.5, .50)))
    elif P.brand == 'Soussouki':  # deux pièces de monnaie qui se chevauchent
        for d in (-1, 1):
            leaf([(size * (.72 * math.cos(a) + d * .55), size * .72 * math.sin(a)) for a in w], size * (.2 + .1 * d))
    elif P.brand == 'Yundemain':  # soleil qui se lève
        one([(math.cos(a) * .7, math.sin(a) * .7 - .3) for a in np.linspace(0, math.pi, 9)])
        for a in np.linspace(.35, math.pi - .35, 5):
            one([(math.cos(a + d) * k, math.sin(a + d) * k - .3) for d, k in ((-.09, .85), (.09, .85), (.05, 1.35), (-.05, 1.35))], .1)
    elif P.brand == 'Kiadi':  # bulle de parole
        one(((-1.2, .75), (1.2, .75), (1.3, .5), (1.3, -.25), (1.1, -.45), (-.2, -.45), (-.7, -.95), (-.62, -.45), (-1.1, -.45), (-1.3, -.25), (-1.3, .5)))
    elif P.brand == 'Repneau':  # pneu et sa rustine
        for k in range(8):
            one([(math.cos(a) * m, math.sin(a) * m) for a, m in ((k * math.pi / 4, .6), (k * math.pi / 4 + .68, .6), (k * math.pi / 4 + .68, 1), (k * math.pi / 4, 1))], .15)
        one(((-.3, -.3), (.3, -.3), (.3, .3), (-.3, .3)))
    elif P.brand == 'Peujo':  # margouillat dressé
        leaf([(size * .28 * math.cos(a), size * (.62 * math.sin(a) + .1)) for a in w], size * .25)
        leaf([(size * .24 * math.cos(a), size * (.26 * math.sin(a) + .95)) for a in w], size * .25)
        pair(((.2, .45), (.75, .7), (.8, .55), (.25, .25)))
        pair(((.2, -.15), (.75, -.45), (.7, -.6), (.15, -.35)))
        one(((-.12, -.45), (.12, -.45), (.05, -1.0), (.3, -1.3), (.2, -1.35), (-.08, -1.05)))
    elif P.brand == 'Mitsoubliée':  # sablier
        one(((-.85, 1), (.85, 1), (.75, .75), (.06, 0), (-.06, 0), (-.75, .75)))
        one(((-.85, -1), (.85, -1), (.75, -.75), (.06, 0), (-.06, 0), (-.75, -.75)))
    elif P.brand == 'Mercidès':  # main ouverte qui dit merci
        one(((-.55, -.9), (.45, -.9), (.62, -.3), (.6, .1), (-.6, .1)))
        for i, high in enumerate((.85, 1.1, 1.15, .95)):
            x = -.48 + .3 * i
            one(((x - .11, .1), (x + .13, .1), (x + .11, high), (x - .09, high)), .12)
        one(((.62, -.3), (1.05, .25), (.92, .4), (.6, .1)), .12)
    elif P.brand == 'BMV':  # billet plié en éventail
        for k in range(5):
            a = .5 + k * .43
            one([(math.cos(a + d) * m, math.sin(a + d) * m - .55) for d, m in ((-.17, .3), (.17, .3), (.17, 1.5), (-.17, 1.38))], .16)
    else:
        leaf([(size * .8 * math.cos(a), size * .8 * math.sin(a)) for a in w], size * .2)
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
    if P.family in prestige.FAMILIES:
        return prestige.fittings(car, s)
    for x, y, radius in P.exhaust:
        prestige.pipe(car, x, y, radius, s.at(abs(x), y, False))
    plate = lambda: cushion((0, 0, 0), (.50, .11, .012), 0, -1, .96)
    # Sous la roue de secours, sinon elle la cache.
    behind = (0, .378, s.whole.at(0, .378, False) + .012) if P.spare and P.prestige else (0, .555, 2.312)
    text = words(P.plate, .062, .43).moved((0, 0, .0085))
    car.add('caisse', 'plaque', turned_front(plate()).moved((0, .395, s.near(0, .395) - .012)), plate().moved(behind), both=False)
    if DETAIL:
        car.add('caisse', 'encre', turned_front(text).moved((0, .395, s.near(0, .395) - .012)), text.moved(behind), both=False)
    car.add('caisse', 'chrome', turned_front(emblem(.045, .006)).moved((0, P.badge, s.near(.02, P.badge) - .012)), None if P.spare and P.prestige else emblem(.04, .006).moved((0, .985 if P.family == 'berline' else .93, 2.262)), both=False)
    room, away = (.16, .47) if P.spare and P.prestige else (.34, .42)
    for label, height, x in ((P.name.upper(), .05, away), (P.brand.upper(), .042, -away)):
        if DETAIL > 1 and not P.ambulance:
            letters = words(label, height, room).moved((x, .765 if P.family == 'berline' else .67, 0))
            letters.v[:, 2] = prestige.relief(s.whole, letters.v, False) + .004 if P.prestige else [s.at(abs(a), b, False) + .004 for a, b, _ in letters.v]
            car.add('caisse', 'lettrage' if P.prestige else 'chrome', letters, both=False)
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

    fin = cushion((0, 1.482 - .02 * (P.family == 'deux'), {'berline': .86, 'benne': .70}.get(P.family, 1.45)), (.05, .075, .19), 0, 1, .6, 0, fold)
    car.add('caisse', 'peinture', fin, both=False)
    if P.rails:
        whole = s.whole
        x = .50 + .012 * P.boxy
        rail = [(x, whole.top(x, z) + up * .028 - .006, z) for z, up in ((.0, 0), (.08, 1), (.3, 1), (.6, 1), (.9, 1), (1.2, 1), (1.42, 1), (1.50, 0))]
        car.add('caisse', 'jante', tube(rail, .014, 6))
    if P.family == 'benne':
        load_bed(car)
        if P.crane:
            crane(car)
    if P.sign:
        car.add('caisse', 'orange', cushion((0, 1.535, .36), (.36, .11, .13), 0, 1, .6), both=False)
        letters = words('TAXI', .07, .28)
        if DETAIL:
            car.add('caisse', 'encre', letters.moved((0, 1.535, .428)), turned_front(letters).moved((0, 1.535, .292)), both=False)
    if P.family in prestige.BOXES:
        prestige.bolted(car, s)
    if P.steps:
        car.add('caisse', 'noir', cushion((.90, .235, 0), (.13, .035, 1.55), 0, 0))
    if P.spare and P.prestige:
        prestige.spare(car)
    elif P.spare:
        tire = lathe([(-.09, 0), (-.095, .24), (-.05, .315), (.05, .315), (.09, .25), (.095, 0)], 24 if DETAIL > 1 else 12)
        cover = Skin(tire.v[:, [2, 1, 0]], tire.n[:, [2, 1, 0]], tire.t).moved((0, .76, 2.375))
        cover.n *= np.where((((cover.v - (0, .76, 2.375)) * cover.n).sum(1) < 0)[:, None], -1, 1)
        car.add('caisse', 'noir', cover, both=False)


def crane(car):
    """Dépanneuse : potence, flèche au-dessus du hayon, câble et crochet, treuil, barre lumineuse éteinte sur le toit."""
    def beam(a, b, wide, paint='noir'):
        a, b = np.array(a, float), np.array(b, float)
        d = (b - a) / np.linalg.norm(b - a)
        up = np.array([1., 0, 0]) if abs(d[0]) < .9 else np.array([0, 1., 0])
        u = np.cross(d, up); u /= np.linalg.norm(u)
        w = np.cross(d, u)
        ring = [(u * i + w * j) * wide / 2 for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for i in range(4):
            p, q = ring[i], ring[(i + 1) % 4]
            n = (p + q) / np.linalg.norm(p + q)
            face = np.array([a + p, a + q, b + q, b + p])
            flat = np.dot(np.cross(face[1] - face[0], face[2] - face[0]), n) > 0
            car.add('caisse', paint, Skin(face, np.tile(n, (4, 1)), [(0, 1, 2), (0, 2, 3)] if flat else [(0, 2, 1), (0, 3, 2)]), both=False)
        for end, n in ((a, -d), (b, d)):
            face = np.array([end + r for r in ring])
            flat = np.dot(np.cross(face[1] - face[0], face[2] - face[0]), n) > 0
            car.add('caisse', paint, Skin(face, np.tile(n, (4, 1)), [(0, 1, 2), (0, 2, 3)] if flat else [(0, 2, 1), (0, 3, 2)]), both=False)
    for x in (-.42, .42):
        beam((x, .60, 1.30), (x * .45, 1.62, 1.42), .09, 'orange')
        beam((x, .60, 1.95), (x * .45, 1.60, 1.46), .07, 'orange')
        beam((x * .40, 1.60, 1.40), (x * .22, 1.92, 2.42), .085, 'orange')
    beam((-.24, 1.61, 1.43), (.24, 1.61, 1.43), .11)
    beam((-.14, 1.92, 2.42), (.14, 1.92, 2.42), .10)
    beam((-.26, .74, 1.32), (.26, .74, 1.32), .22, 'jante')
    beam((0, .80, 1.36), (0, 1.60, 1.42), .02)
    beam((0, 1.90, 2.44), (0, 1.16, 2.44), .022)
    beam((0, 1.17, 2.44), (0, 1.03, 2.44), .07, 'jante')
    beam((0, 1.03, 2.44), (0, 1.00, 2.52), .05, 'jante')
    # Barre lumineuse éteinte, sur le toit de la cabine.
    car.add('caisse', 'noir', cushion((0, 1.495, .30), (.52, .05, .11), 0, 1, .6), both=False)
    for x in (-.32, .32):
        car.add('caisse', 'orange', cushion((x, 1.56, .30), (.19, .05, .095), 0, 1, .6), both=False)


def load_bed(car):
    """Benne ouverte : fond nervuré, parois et passages de roue."""
    x, front, rear, floor, top = .70, 1.13, 2.13, .60, 1.0
    def wall(points, n):
        car.add('caisse', 'moquette' if n[1] else 'noir', Skin(points, np.tile(np.array(n, float), (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    wall([(-x, floor, front), (x, floor, front), (x, floor, rear), (-x, floor, rear)], (0, 1, 0))
    wall([(-x, floor, front), (x, floor, front), (x, top, front), (-x, top, front)], (0, 0, 1))
    wall([(-x, floor, rear), (x, floor, rear), (x, top, rear), (-x, top, rear)], (0, 0, -1))
    for d in (-1, 1):
        wall([(d * x, floor, front), (d * x, floor, rear), (d * x, top, rear), (d * x, top, front)], (-d, 0, 0))
        car.add('caisse', 'noir', cushion((d * .60, .66, 1.52), (.22, .20, .60), 0, 0), both=False)
    for i in range(7):
        car.add('caisse', 'noir', cushion((-.45 + .15 * i, .606, 1.63), (.05, .018, .96), 0, -1), both=False)


# ---------------------------------------------------------------- écriture

def rgb(code):
    return tuple(int(code[k:k + 2], 16) / 255 for k in (0, 2, 4))


def materials():
    side = 4
    names = list(SWATCHES)
    linear = lambda c: c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
    pixels, finish = np.ones((64, 64, 4), 'f4'), np.ones((64, 64, 4), 'f4')
    spots = {}
    for i, name in enumerate(names):
        color, metal, rough = P.trim.get(name, SWATCHES[name])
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
    return spots, {'palette': palette, 'peinture': make('Peinture', rgb(P.colors[0][1]), .35, .28)[0], 'verre': make('Verre', (.10, .14, .15), 0, .04, .42 if DETAIL > 1 else 1)[0],
                   'lettrage': make('Lettrage', (.84, .85, .87) if np.dot(rgb(P.colors[0][1]), (.30, .59, .11)) < .4 else (.05, .05, .06), .6, .25)[0],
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
            uv.append(np.tile(spots.get(paint, (0, 0)), (len(s.v), 1)) if key in ('palette', 'lettrage') else np.stack([(s.v[:, 2] + 2.4) / 4.8, s.v[:, 1] / 1.6 * .5 + np.where(s.v[:, 0] < 0, .5, 0)], 1))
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


def build():
    global SHAPE
    prestige.V = sys.modules[__name__]
    contours()
    carrosserie.COARSE = P.prestige and DETAIL < 2
    SHAPE = Shape()
    car = Car()
    s = shell(car)
    under(car, s)
    if DETAIL > 1:
        cabin(car, s)
        if P.prestige:
            prestige.kick_panels(car, s)
    details(car, s)
    if DETAIL > 1:
        open_lid(car, s)
    wheel_rim = car.parts.pop('volant', None)
    # Une porte de chaque côté : +x est la gauche du véhicule, côté conducteur.
    coupe = prestige.FAMILIES.get(P.family)
    for name, z in (('porte_avant', coupe.hinge if coupe else -.685), ('porte_arriere', .395)):
        if name not in car.parts:
            continue
        both = car.parts.pop(name)
        for suffix, sign in (('gauche', 1), ('droite', -1)):
            car.parts[f'{name}_{suffix}'] = [(p, Skin(q.v, q.n, q.t[q.v[q.t].mean(1)[:, 0] * sign > 0])) for p, q in both]
            car.pivots[f'{name}_{suffix}'] = (sign * .86, coupe.heights[2] - .10 if coupe else .65, z)
    car.pivots['volant'] = (.37, .915, -.385)
    car.pivots.update(place_conducteur=(.37, .47, .10), place_avant=(-.37, .47, .10))
    if coupe:
        for spot in ('volant', 'place_conducteur', 'place_avant'):
            car.pivots[spot] = prestige.place(car.pivots[spot])
    else:
        bench = .95 - .36 * (P.family == 'benne')
        car.pivots.update(place_arriere_gauche=(.36, .55, bench), place_arriere_droite=(-.36, .55, bench))
    # Du gabarit aux vraies mesures. Roues et volant gardent leur rond.
    for node, pieces in car.parts.items():
        car.parts[node] = [(p, SHAPE.apply(q)) for p, q in pieces]
    car.pivots = {k: tuple(SHAPE([p])[0]) for k, p in car.pivots.items()}
    size = P.wheel / .325
    for corner, z, tread in zip(('avant', 'arriere'), SHAPE.axles, P.tread):
        for suffix, sign in (('gauche', 1), ('droite', -1)):
            node = f'roue_{corner}_{suffix}'
            car.pivots[node] = (sign * (P.width / 2 - .125 * size - .106 * (tread - 1) * size), P.wheel, z)
            for paint, piece in wheel(tread).items():
                piece = Skin(piece.v * size, piece.n, piece.t)
                car.add(node, paint, (piece if sign > 0 else mirrored(piece)).moved(np.array(car.pivots[node])), both=False)
    prestige.calipers(car)
    if P.ambulance:
        livery(car)
    # Volant incliné face au conducteur.
    if wheel_rim:
        tilt = math.radians(-24)
        turn = np.array([[1, 0, 0], [0, math.cos(tilt), -math.sin(tilt)], [0, math.sin(tilt), math.cos(tilt)]])
        car.parts['volant'] = [(p, Skin(q.v @ turn.T + np.array(car.pivots['volant']), q.n @ turn.T, q.t)) for p, q in wheel_rim]
    return car


def livery(car):
    """Ambulance : bande bleue et filet orange tout autour, son nom sur trois côtés, un coeur, une rampe éteinte sur le toit."""
    low, high = P.belt - .27, P.belt - .06
    for node in list(car.parts):
        pieces = []
        for paint, q in car.parts[node]:
            if paint != 'peinture':
                pieces.append((paint, q))
                continue
            q = Skin(q.v, q.n, q.t)
            aside = lambda x, z: np.minimum(.62 - np.abs(x), P.wheelbase / 2 + .1 - z)
            # Une ligne à la fois : une bande fine coupée d'un coup laisse des dents.
            for name, top, bottom in (('or', high, low), ('orange', low - .025, low - .075)):
                q.cut(lambda x, y, z: y - top, name + '?', ['corps'])
                q.cut(lambda x, y, z: bottom - y, name, [name + '?'])
                q.tag[q.tag == name + '?'] = 'corps'
                q.cut(lambda x, y, z: -aside(x, z), 'corps', [name])
            pieces += [(name if name != 'corps' else 'peinture', q.take(name)) for name in ('corps', 'or', 'orange') if (q.tag == name).any()]
        car.parts[node] = pieces
    skins = [q for pieces in car.parts.values() for paint, q in pieces if paint in ('peinture', 'or', 'orange')]
    points, facing = np.concatenate([q.v for q in skins]), np.concatenate([q.n for q in skins])
    if not DETAIL:
        return

    def lay(letters, axis, sign, paint):
        """Pose des lettres plates sur la tôle la plus proche, le long de l'axe donné."""
        other = 2 if axis == 0 else 0
        near = points[facing[:, axis] * sign > .5]
        v = letters.v.copy()
        for i, p in enumerate(v):
            d = np.hypot(near[:, 1] - p[1], near[:, other] - p[other])
            k = np.argsort(d)[:4]
            w = 1 / (d[k] + .02)
            v[i, axis] = (near[k, axis] * w).sum() / w.sum() + sign * .022
        car.add('caisse', paint, Skin(v, letters.n, letters.t), both=False)

    turned = lambda s, a: Skin(s.v @ a.T, s.n @ a.T, s.t)
    left, right = np.array([[0, 0, 1.], [0, 1, 0], [-1, 0, 0]]), np.array([[0, 0, -1.], [0, 1, 0], [1, 0, 0]])
    a = np.linspace(0, 2 * np.pi, 25)[:-1]
    heart = np.stack([.0095 * 16 * np.sin(a) ** 3, .0095 * (13 * np.cos(a) - 5 * np.cos(2 * a) - 2 * np.cos(3 * a) - np.cos(4 * a)), 0 * a], 1)
    heart = Skin(np.vstack([heart, [[0, 0, 0]]]), np.tile([0, 0, 1.], (25, 1)), [(i, (i + 1) % 24, 24) for i in range(24)])
    y = P.belt + .36
    for sign, turn in ((1, left), (-1, right)):
        lay(turned(words('AMBULANCE', .19, 1.05), turn).moved((0, y, .92)), 0, sign, 'or')
        lay(turned(heart, turn).moved((0, y - .01, 1.74)), 0, sign, 'orange')
    lay(words('AMBULANCE', .13, .8).moved((0, P.belt - .165, 0)), 2, 1, 'plaque')


def produce(model, levels=(2, 1, 0)):
    """Écrit le modèle et ses versions allégées : habitacle absent, vitres sombres, une seule pièce plus les roues."""
    global P, DETAIL
    P = model
    for DETAIL in levels:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        car = build()
        if DETAIL < 2:
            for node in [n for n in car.parts if n.startswith('porte')]:
                car.parts['caisse'] += car.parts.pop(node)
        write(car, P.id + ('_loin', '_moyen', '')[DETAIL], .4 if DETAIL == 0 else 1.)
