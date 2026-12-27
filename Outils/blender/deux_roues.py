"""Deux-roues Yamadja : une moto de livreur et un scooter. Mêmes matières que les voitures, dessins originaux.

    python -B Outils/blender/deux_roues.py
"""
import math
import os
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import voiture
from carrosserie import Skin, cushion, flat, joined, lathe, mirrored, tube
from gamme import BIKES


def loft(sections, sides=20):
    """Coque lisse : une ellipse adoucie par poste (z, y du centre, demi-largeur, demi-haut, demi-bas)."""
    n = sides if voiture.DETAIL > 1 else 12 if voiture.DETAIL else 8
    if voiture.DETAIL > 1:  # postes intermédiaires en courbe
        at = np.arange(len(sections))
        fine = np.linspace(0, len(sections) - 1, (len(sections) - 1) * 3 + 1)
        table = np.array(sections, float)
        slope = np.gradient(table, axis=0)
        k = np.minimum(fine.astype(int), len(at) - 2)
        t = (fine - k)[:, None]
        sections = (2 * t ** 3 - 3 * t ** 2 + 1) * table[k] + (t ** 3 - 2 * t ** 2 + t) * slope[k] + (-2 * t ** 3 + 3 * t ** 2) * table[k + 1] + (t ** 3 - t ** 2) * slope[k + 1]
    v = []
    for z, y, half, up, down in sections:
        for a in np.linspace(0, 2 * math.pi, n, endpoint=False):
            c, s = math.cos(a), math.sin(a)
            v.append((max(half, .001) * math.copysign(abs(c) ** .8, c), y + (max(up, .001) if s > 0 else max(down, .001)) * math.copysign(abs(s) ** .8, s), z))
    m = len(sections)
    t = [f for i in range(m - 1) for j in range(n) for f in ((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n), (i * n + j, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))]
    for end, base in ((0, 0), (m - 1, (m - 1) * n)):
        v.append((0, sections[end][1], sections[end][0]))
        t += [(len(v) - 1, base + j, base + (j + 1) % n) for j in range(n)]
    v, t = np.array(v), np.array(t)
    n_ = np.zeros_like(v)
    face = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    center = np.array([[0, sections[min(int(i), m - 1)][1], sections[min(int(i), m - 1)][0]] for i in t[:, 1] // n])
    out = v[t].mean(1) - center
    out[-2 * n:-n, 2] -= 1
    out[-n:, 2] += 1
    face *= np.sign((face * out).sum(1) + 1e-12)[:, None]
    for k in range(3):
        np.add.at(n_, t[:, k], face)
    return Skin(v, n_ / np.maximum(np.linalg.norm(n_, axis=1), 1e-9)[:, None], t)


def across(s):
    """Pièce de révolution d'axe x : normales vers l'extérieur."""
    return s


def ring(radius, width, spokes, sides):
    tire = lathe([(-width * .8, radius - .075), (-width, radius - .045), (-width * .6, radius - .008), (0, radius), (width * .6, radius - .008), (width, radius - .045), (width * .8, radius - .075)], sides)
    rim = lathe([(-width * .8, radius - .072), (-width * .55, radius - .10), (width * .55, radius - .10), (width * .8, radius - .072)], sides)
    for piece, sign in ((tire, 1), (rim, -1)):
        if ((piece.v * (0, 1, 1)) * piece.n).sum() * sign < 0:
            piece.n = -piece.n
    hub = lathe([(-.055, 0), (-.055, .04), (.055, .04), (.055, 0)], 10)
    if ((hub.v * hub.n).sum()) < 0:
        hub.n = -hub.n
    bars = [tube([(d * .03 * (i % 2 * 2 - 1), .035 * math.cos(a), .035 * math.sin(a)), (0, (radius - .095) * math.cos(a + .12), (radius - .095) * math.sin(a + .12))], .012 if spokes < 8 else .004, 5 if spokes < 8 else 3) for i, a in enumerate(np.linspace(0, 2 * math.pi, spokes, endpoint=False)) for d in ((1,) if spokes >= 8 else (0,))]
    disc = lathe([(.066, .05), (.066, .105)], sides)
    disc.n[:] = (1, 0, 0)
    return {'pneu': [tire], 'jante': [rim, hub, *bars], 'chrome': [disc]}


def wheels(car, front, rear, radius, width, spokes):
    for name, z in (('roue_avant', front), ('roue_arriere', rear)):
        car.pivots[name] = (0, radius, z)
        for paint, pieces in ring(radius, width, spokes, (12, 20, 32)[voiture.DETAIL]).items():
            car.add(name, paint, *[p.moved((0, radius, z)) for p in pieces], both=False)


def handlebar(car, y, z, wide, head):
    """Fourche, guidon, rétroviseurs, phare : tout ce qui tourne avec la roue avant."""
    add = lambda paint, *s, both=True: car.add('guidon', paint, *s, both=both)
    add('noir', tube([(0, y, z), (.12, y + .02, z), (.24, y + .07, z + .04), (wide, y + .06, z + .13)], .011, 6))
    add('noir', tube([(wide - .12, y + .064, z + .105), (wide, y + .06, z + .135)], .017, 8))
    if voiture.DETAIL:
        add('chrome', tube([(.24, y + .068, z + .02), (wide - .02, y + .062, z + .06)], .005, 4))
        add('noir', tube([(.22, y + .07, z + .04), (.27, y + .20, z + .02)], .005, 4), cushion((.29, y + .235, z + .02), (.12, .075, .035), 0, 1, .4))
        add('miroir', cushion((.29, y + .235, z + .039), (.10, .06, .004), 0, 0, .7))
    add('noir', cushion((0, y + .075, head + .02), (.17, .10, .06), -35, 1), both=False)
    if voiture.DETAIL > 1:
        add('ecran', cushion((0, y + .095, head + .052), (.13, .07, .01), -35, 0), both=False)


def moto(car):
    """Moto de livreur : cadre ouvert, réservoir, longue selle, porte-bagages et caisson isotherme."""
    add = lambda paint, *s, both=True: car.add('caisse', paint, *s, both=both)
    front, rear, radius = -.64, .66, .305
    wheels(car, front, rear, radius, .05, 18 if voiture.DETAIL else 6)
    add('peinture', loft([(-.36, .80, .05, .05, .06), (-.30, .83, .11, .08, .10), (-.16, .845, .135, .10, .11), (-.02, .83, .115, .08, .09), (.08, .79, .07, .03, .05)]), both=False)
    add('tissu', loft([(.02, .795, .06, .02, .05), (.12, .775, .10, .03, .05), (.35, .765, .125, .035, .05), (.60, .785, .12, .035, .05), (.76, .80, .08, .025, .04)]), both=False)
    side = cushion((.115, .625, .20), (.035, .16, .30), 0, 2, .6)
    tail = cushion((.10, .725, .62), (.04, .10, .40), 6, 2, .6)
    add('peinture', side, tail)
    frame = [[(0, .78, -.38), (0, .52, -.32), (0, .30, -.22), (0, .27, .10), (0, .42, .26)], [(.07, .76, .10), (.09, .72, .45), (.09, .74, .78)], [(.05, .42, .26), (.08, .72, .40)]]
    add('noir', *[tube(p, .016, 6) for p in frame])
    # Moteur à ailettes, échappement, bras arrière, amortisseurs.
    add('jante', cushion((0, .36, .0), (.24, .17, .30), 0, 2), both=False)
    if voiture.DETAIL:
        add('jante', *[cushion((0, .46 + .024 * i, -.12), (.19 - .006 * abs(i - 3), .010, .17), -14, -1) for i in range(7)], both=False)
        add('noir', cushion((0, .54, -.12), (.11, .19, .10), -14, 0), both=False)
    add('chrome', tube([(-.04, .50, -.20), (-.08, .36, -.27), (-.12, .25, -.12), (-.14, .25, .15), (-.15, .29, .30)], .017, 8), tube([(-.15, .29, .30), (-.155, .33, .50), (-.16, .39, .82)], .036, 10), both=False)
    add('noir', tube([(.075, .33, .20), (.08, .305, rear)], .017, 6), tube([(.095, .32, rear - .03), (.10, .70, .48)], .010, 5))
    add('chrome', tube([(.095, .40, rear - .06), (.10, .58, .545)], .024, 7))
    add('noir', cushion((.0, .30, -.02), (.52, .025, .035), 0, 0), cushion((.0, .33, .42), (.44, .022, .03), 0, 0), both=False)
    # Garde-boue arrière, feu, plaque.
    arc = lambda r, a, b, z, w: strip([(radius + r * math.sin(t), z + r * math.cos(t)) for t in np.linspace(a, b, 9)], w)
    add('noir', arc(.345, .15, 1.9, rear, .075), both=False)
    add('feu', cushion((0, .74, .845), (.13, .06, .05), 0, 1), both=False)
    add('orange', cushion((.13, .72, .83), (.05, .035, .04), 0, 1))
    plate(car, (0, .60, .985), 'M 118 01')
    add('noir', tube([(0, .73, .84), (0, .56, .975)], .02, 5), both=False)
    # Porte-bagages et caisson.
    add('noir', tube([(.09, .74, .55), (.13, .845, .50), (.13, .845, .93), (0, .845, .96)], .010, 5))
    add('peinture', cushion((0, 1.075, .74), (.42, .40, .42), 0, 2, .93), both=False)
    add('brillant', cushion((0, 1.24, .74), (.426, .016, .426), 0, 0, .95), both=False)
    add('chrome', cushion((0, 1.215, .955), (.07, .05, .015), 0, 0), both=False)
    # Avant qui tourne.
    car.pivots['guidon'] = (0, .85, -.40)
    turn = lambda paint, *s, both=True: car.add('guidon', paint, *s, both=both)
    turn('chrome', tube([(.085, .92, -.385), (.085, .60, -.51)], .017, 7))
    turn('noir', tube([(.085, .62, -.50), (.085, .305, front)], .026, 7), cushion((0, .90, -.40), (.21, .03, .07), 0, 0), cushion((0, .74, -.455), (.21, .035, .07), 0, 0))
    turn('peinture', arc(.335, .55, 2.55, front, .07), both=False)
    turn('noir', tube([(.075, .62, front + .02), (.085, .60, -.51)], .01, 4))
    handlebar(car, .98, -.36, .36, -.42)
    turn('peinture', loft([(-.60, .86, .075, .08, .075), (-.54, .865, .105, .11, .10), (-.46, .87, .09, .10, .08), (-.41, .87, .05, .05, .05)]), both=False)
    turn('phare', cushion((0, .86, -.592), (.14, .13, .03), 0, 2, .4), both=False)
    turn('orange', cushion((.16, .83, -.52), (.05, .04, .05), 0, 1))
    car.pivots.update(place_conducteur=(0, .80, .22), place_arriere=(0, .82, .55))


def strip(path, half):
    """Lame courbe bombée, comme un garde-boue : chemin (y, z), demi-largeur."""
    v, t = [], []
    across_ = ((-1, -.028), (-.75, -.006), (0, .004), (.75, -.006), (1, -.028))
    path = np.array(path)
    along = np.gradient(path, axis=0)
    out = np.stack([along[:, 1], -along[:, 0]], 1)
    out /= np.linalg.norm(out, axis=1)[:, None]
    if ((path - path.mean(0)) * out).sum() < 0:
        out = -out
    k = len(across_)
    for (y, z), (ny, nz) in zip(path, out):
        v += [(x * half, y + d * ny, z + d * nz) for x, d in across_]
    for i in range(len(path) - 1):
        for j in range(k - 1):
            a = i * k + j
            t += [(a, a + 1, a + k + 1), (a, a + k + 1, a + k)]
    v, t = np.array(v), np.array(t)
    n = np.repeat(np.concatenate([np.zeros((len(path), 1)), out], 1), k, 0)
    top = Skin(v, n, t)
    return joined(top, Skin(v - n * .006, -n, t))


def plate(car, at, text):
    add = lambda paint, *s: car.add('caisse', paint, *s, both=False)
    add('plaque', cushion(at, (.20, .13, .008), 0, -1, .96))
    if voiture.DETAIL:
        add('encre', voiture.words(text, .045, .17).moved((at[0], at[1], at[2] + .006)))


def scooter(car):
    """Scooter : tablier, plancher plat, coque arrière pleine."""
    add = lambda paint, *s, both=True: car.add('caisse', paint, *s, both=both)
    front, rear, radius = -.66, .62, .265
    wheels(car, front, rear, radius, .06, 5)
    # Coque arrière et selle.
    add('peinture', loft([(.08, .46, .11, .16, .10), (.16, .50, .15, .20, .14), (.36, .55, .175, .17, .15), (.60, .62, .155, .12, .13), (.80, .69, .09, .06, .07), (.88, .72, .04, .03, .03)]), both=False)
    add('tissu', loft([(.0, .735, .07, .02, .05), (.08, .735, .12, .035, .05), (.28, .735, .15, .04, .05), (.46, .765, .145, .05, .06), (.70, .80, .11, .035, .05), (.80, .81, .06, .015, .03)]), both=False)
    add('noir', cushion((0, .30, -.10), (.34, .09, .52), 0, 2, .8), cushion((0, .27, .22), (.26, .16, .30), 0, 1), both=False)
    add('peinture', cushion((.165, .315, -.08), (.03, .10, .50), 0, 2, .6))
    if voiture.DETAIL > 1:
        add('brillant', *[cushion((-.10 + .05 * i, .348, -.10), (.02, .01, .40), 0, -1) for i in range(5)], both=False)
    # Tablier incliné, creusé côté jambes.
    def shield(v):
        k = np.clip(v[:, 1] / .32, -1, 1)
        return np.stack([v[:, 0] * (1 - .30 * k ** 2 - .12 * k), v[:, 1], v[:, 2] + .55 * (v[:, 0] ** 2) + .24 * v[:, 1]], 1)
    add('peinture', cushion((0, .60, -.41), (.46, .62, .07), 0, 2, .75, 0, shield), both=False)
    add('noir', cushion((0, .60, -.375), (.40, .54, .05), 0, 1, .75, 0, shield), both=False)
    add('peinture', loft([(-.60, .66, .03, .05, .05), (-.54, .67, .09, .13, .11), (-.45, .69, .13, .17, .16), (-.38, .70, .12, .15, .15)]), both=False)
    add('phare', *[cushion((d * .075, .685, -.545), (.075, .05, .05), 0, 2, .5) for d in (-1, 1)], both=False)
    add('orange', cushion((.165, .60, -.455), (.05, .10, .03), 0, 1))
    # Bloc moteur, échappement, garde-boue, feu.
    add('noir', cushion((.09, .29, .50), (.10, .15, .42), 0, 2), tube([(-.10, .34, .60), (-.12, .60, .52)], .02, 6), both=False)
    add('jante', tube([(-.10, .24, .22), (-.13, .22, .36)], .016, 6), tube([(-.14, .25, .36), (-.15, .30, .62), (-.15, .33, .80)], .045, 10), both=False)
    add('noir', strip([(radius + .30 * math.sin(t), rear + .30 * math.cos(t)) for t in np.linspace(.25, 1.5, 7)], .075), tube([(0, .62, .78), (0, .52, .955)], .022, 5), both=False)
    add('feu', cushion((0, .70, .875), (.20, .055, .06), 0, 2, .6), both=False)
    add('noir', tube([(.12, .80, .60), (.13, .86, .72), (.11, .865, .90), (0, .865, .94)], .012, 6))
    plate(car, (0, .555, .972), 'M 225 01')
    add('chrome', tube([(.05, .20, .10), (.15, .04, .20)], .010, 5))
    car.pivots['guidon'] = (0, .85, -.42)
    turn = lambda paint, *s, both=True: car.add('guidon', paint, *s, both=both)
    turn('noir', tube([(.075, .50, -.55), (.075, radius, front)], .022, 7), tube([(0, .95, -.375), (0, .55, -.52)], .025, 7), cushion((0, .51, -.55), (.20, .04, .06), 0, 0))
    turn('peinture', strip([(radius + .29 * math.sin(t), front + .29 * math.cos(t)) for t in np.linspace(.35, 2.7, 9)], .078), both=False)
    turn('peinture', loft([(-.48, .975, .05, .03, .03), (-.43, .99, .13, .05, .05), (-.36, .995, .14, .045, .05), (-.31, .985, .07, .02, .03)]), both=False)
    handlebar(car, .965, -.37, .33, -.36)
    if voiture.DETAIL:
        turn('verre', cushion((0, 1.12, -.46), (.26, .26, .008), 22, 1, .7), both=False)
    car.pivots.update(place_conducteur=(0, .77, .20), place_arriere=(0, .82, .58))


def produce(model):
    voiture.P = model
    for voiture.DETAIL in (2, 1, 0):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        car = voiture.Car()
        {'moto': moto, 'scooter': scooter}[model.kind](car)
        size = .02
        for d in (-1, 1):  # le nom sur les flancs
            if voiture.DETAIL > 1:
                x, y, z = {'moto': (.134, .63, .20), 'scooter': (.183, .315, -.08)}[model.kind]
                text = voiture.words(model.brand.upper(), .032, .24)
                turned = Skin(text.v[:, [2, 1, 0]] * (d, 1, -d), text.n[:, [2, 1, 0]] * (d, 1, -d), text.t).moved((d * x, y, z))
                car.add('caisse', 'chrome', turned, both=False)
        if voiture.DETAIL < 2:
            car.parts['caisse'] += car.parts.pop('guidon')
        voiture.write(car, model.id + ('_loin', '_moyen', '')[voiture.DETAIL], .45 if voiture.DETAIL == 0 else 1.)


if __name__ == '__main__':
    for bike in BIKES:
        if not sys.argv[1:] or bike.id in sys.argv[1:]:
            produce(bike)
