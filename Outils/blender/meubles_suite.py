"""Deuxième série de meubles refaits dans Blender : sièges, lits, cuisine, repas, rangement, douche et télés.

Usage : python Outils/blender/meubles_suite.py [nom ...]    (tout, sans nom)
Mêmes règles et mêmes outils que meubles.py : cotes de l'ancien modèle, une matière unie par couleur, sans texture.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np

import meubles
from meubles import SIZES, evening, smooth, turn

ALL = {}
SIZES.update(json.loads((Path(__file__).parent / 'meubles_tailles.json').read_text()))


def item(function):
    ALL[function.__name__] = function
    return function


# ---------------------------------------------------------------- Pièces communes

def feet(m, color, xs, zs, h, low=.013, top=.022, splay=.03, n=8):
    """Pieds fuselés, un peu écartés."""
    for x in xs:
        for z in zs:
            middle = (min(zs) + max(zs)) / 2
            m.tube(color, [(x + math.copysign(splay, x), 0, z + math.copysign(splay, z - middle)), (x, h, z)], [low, top], n)


def plump(m, color, x, y, z, w, h, d, tilt=10, r=None, belly=.035, rise=.02, cells=(3, 2, 1), yaw=0):
    """Coussin de dossier : le milieu gonfle vers l'avant, le haut s'arrondit."""
    def form(p):
        across, up = 1 - (2 * p[0] / w) ** 2, p[1] / (h / 2)
        return p[0] * (1 - .05 * max(0, up) ** 2), p[1] + rise * across * max(0, up), p[2] - (belly * across * (1 - up * up) if p[2] < 0 else 0)
    m.soft(color, x, y, z, w, h, d, r or d * .43, turn(y=yaw) @ turn(x=tilt), cells=cells, form=form, bottom=False)


def tufted(m, color, across, up, place, cut=4, shift=0., flip=False, buttons=None, size=.014, tilt=turn(x=-90)):
    """Capiton en losanges. place(s, t, creux) donne le point : s et t de 0 à 1, creux de 0 (bouton) à 1."""
    nx, ny = int(across * cut), int(round(up * cut))
    points, faces, first = [], [], int(round(shift * cut))
    for i in range(nx + 1):
        for j in range(ny + 1):
            u, v = i / cut, j / cut + shift
            puff = (abs(math.sin(math.pi * (u + v))) * abs(math.sin(math.pi * (u - v)))) ** .45
            points.append(place(i / nx, j / ny, puff))
    for i in range(nx):
        for j in range(ny):
            a, b, c, d = i * (ny + 1) + j, (i + 1) * (ny + 1) + j, (i + 1) * (ny + 1) + j + 1, i * (ny + 1) + j + 1
            pair = [(a, c, b), (a, d, c)] if (i - j - first) % cut == 0 else [(a, d, b), (b, d, c)]
            faces += [f[::-1] for f in pair] if flip else pair
    m.keep(color, points, faces, angle=65)
    if buttons:
        half = cut // 2
        for i in range(half, nx, half):
            for j in range(0, ny + 1):
                if (i + j + first) % cut == 0 and (i - j - first) % cut == 0 and 0 < j < ny:
                    m.lathe(buttons, [(size, -size * .3), (size * .6, size * .7), (0, size)], *place(i / nx, j / ny, .12), tilt, 6)


def drape(height, half_w, half_d, ripple=.012):
    """Une étoffe posée sur un lit : le bas s'évase en plis."""
    def form(p):
        fall = min(1, max(0, .5 - p[1] / height)) ** 1.3
        x, z = p[0], p[2]
        if abs(x) > half_w * .9:
            x += math.copysign(ripple * fall * (1 + math.sin(z * 23)), x)
        if z < -half_d * .9:
            z -= ripple * fall * (1 + math.sin(p[0] * 21))
        return x, p[1] + (.005 * math.sin(p[0] * 6 + p[2] * 9) if p[1] > 0 else 0), z
    return form


def bedding(m, cover, w, y, throw=None, second='blanc', deep=1.84, sheet='blanc'):
    """Matelas, couette au drap rabattu, plaid et quatre oreillers. Le dessus est à y + 0,23."""
    m.soft('blanc', 0, y, -.02, w, .2, deep, .06, bottom=False)
    m.soft(cover, 0, y + .06, -.02 - deep * .19, w + .05, .172, deep * .63, .05, cells=(7, 1, 3), form=drape(.172, w / 2 + .025, deep * .315), bottom=False)
    m.soft(sheet, 0, y + .09, -.02 + deep * .13, w + .065, .15, .2, .045, cells=(3, 1, 1), form=drape(.15, w / 2 + .03, 9, .007), seg=1, bottom=False)
    if throw:
        m.soft(throw, 0, y + .075, -.62, w + .085, .168, .36, .045, cells=(8, 1, 1), form=drape(.168, w / 2 + .04, 9), seg=1, bottom=False)
    for x in (-w * .245, w * .245):
        m.pillow('blanc', x, y + .075, .65, w * .45, .4, .19, turn(x=68))
        m.pillow(second, x, y + .125, .45, w * .34, .31, .16, turn(x=58))


def bedside(m, x, z=.7, lamp='laiton'):
    """Chevet à deux tiroirs et sa lampe."""
    m.soft('noyer', x, .15, z, .42, .355, .4, .02, seg=1)
    for low, high in ((.17, .325), (.335, .49)):
        m.soft('noyer', x, low, z - .204, .385, high - low, .02, .008, bottom=False)
        m.ball('laiton', x, (low + high) / 2, z - .222, .014, detail=1)
    m.lathe(lamp, smooth([(0, .505), (.06, .505), (.082, .58), (.05, .66), (.018, .7), (.014, .74)], .02, 1), x, 0, z + .03, n=14)
    m.lathe('lumiere', [(.118, .7), (.13, .7), (.135, .706), (.09, .877), (.084, .882), (0, .884)], x, 0, z + .03, n=16)


def motif(m, x, z, r, height, tilt=None, at=None):
    """Un rond de pagne, posé sur le tissu qui bombe."""
    for color, size, lift in (('nuit', r, .0025), ('jaune', r * .58, .004), ('orange', r * .24, .0055)):
        n = 14 if size == r else 9
        ring = [(x, z)] + [(x + size * k * math.cos(a), z + size * k * math.sin(a)) for k in ((.55, 1.) if size == r else (1.,)) for a in np.linspace(0, 2 * math.pi, n + 1)[:-1]]
        points = [(px, height(px, pz) + lift, pz) for px, pz in ring]
        faces = [(0, 1 + (k + 1) % n, 1 + k) for k in range(n)] + ([(1 + k, 1 + (k + 1) % n, n + 1 + (k + 1) % n, n + 1 + k) for k in range(n)] if size == r else [])
        m.keep(color, points, faces, at or (0, 0, 0), tilt)


def door_handle(m, color, a, b, out=(0, 0, -.03), r=.011, n=8):
    """Poignée en barre, ses deux pattes comprises."""
    a, b, out = np.array(a, float), np.array(b, float), np.array(out, float)
    way = (b - a) / np.linalg.norm(b - a)
    m.tube(color, [a, a + out * .7, a + out + way * .018, b + out - way * .018, b + out * .7, b], r, n)


def panel(m, color, x, y, w, h, z, r=.02, step=30):
    """Rectangle plat aux coins ronds, vu de l'avant."""
    m.plate(color, [(x + sx * (w / 2 - r) + r * math.cos(a), y + sy * (h / 2 - r) + r * math.sin(a))
                    for sx, sy, start in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)) for a in (math.radians(start + k) for k in range(0, 91, step))], z)


# ---------------------------------------------------------------- Canapés

@item
def sofa_three(m):
    """Trois places en velours cannelé : dossier en boudins verticaux, accoudoirs bas et arrondis."""
    m.soft('laiton', 0, .0, .1, 2.2, .03, .56, .01, seg=1)
    for x in (-1., 1.):
        m.soft('laiton', x, .02, .1, .05, .12, .5, .01, seg=1)
    m.soft('emeraude', 0, .12, .08, 2.56, .16, .78, .06, seg=1)
    # Les boudins tournent avec les coins.
    spots = [(-1.19, -.1 + k * .15, 90) for k in range(3)] + [(-1.145, .345, 45)] + [(-.975 + k * .195, .41, 0) for k in range(11)] + [(1.145, .345, -45)] + [(1.19, .2 - k * .15, 90) for k in range(3)]
    for x, z, yaw in spots:
        tall = .8 if yaw == 0 else .74 if abs(yaw) == 45 else .6 + .12 * max(0, (z + .1) / .3)
        m.lathe('emeraude', smooth([(.075, .14), (.112, .3), (.112, tall - .09), (.06, tall)], .05, 2) + [(0, tall)], x, 0, z, turn(x=4) if yaw == 0 else None, 10, angle=80)
    for x in (-.71, 0, .71):
        m.seat('emeraude', x, .27, -.02, .705, .165, .68, .06, .028, cells=(2, 1, 2))
    m.lathe('jaune', smooth([(0, -.17), (.085, -.17), (.085, .17), (0, .17)], .03, 2), -.82, .53, .15, turn(z=90), 16)
    m.pillow('lin', .82, .43, .12, .4, .37, .17, turn(x=17, z=-11))


@item
def scandi_sofa(m):
    """Deux places : une charpente de bois clair et des coussins boutonnés."""
    for x in (-.87, .87):
        m.tube('chene', [(x, 0, -.32), (x, .3, -.29), (x, .54, -.27)], [.016, .024, .022], 8)
        m.tube('chene', [(x, 0, .36), (x, .3, .33), (x, .56, .3)], [.016, .024, .022], 8)
        m.soft('chene', x, .545, .01, .085, .034, .7, .015, cells=(1, 1, 5), form=lambda p: (p[0] * (1 + .25 * math.cos(p[2] * 5)), p[1] + .02 * (abs(p[2]) / .35) ** 2 * (1 if p[2] > 0 else -.6), p[2]))
        m.tube('chene', [(x, .25, -.29), (x, .25, .33)], .02, 8)
    for z in (-.27, .3):
        m.soft('chene', 0, .215, z, 1.72, .06, .035, .012)
    for y, z in ((.44, .335), (.62, .37)):
        m.soft('chene', 0, y, z, 1.74, .055, .025, .01)
    for x in (-.42, .42):
        m.seat('gris', x, .265, -.03, .83, .16, .68, .055, .022, cells=(3, 1, 2))
        plump(m, 'gris', x, .41, .24, .82, .41, .17, 12, belly=.02, cells=(4, 2, 1))
        for a in (-.2, .2):
            for b in (-.055, .09):
                p = turn(x=12) @ np.array((a, b, -.097 - (.006 if b < 0 else 0))) + (x, .615, .24)
                m.ball('graphite', *p, .017, detail=1, sz=.6)


@item
def palette_sofa(m):
    """Deux palettes empilées, de gros coussins : le bon plan des petits budgets."""
    for y in (0, .14):
        for z in (-.33, .02, .37):
            m.slab('chene', 0, y, z, 1.8, .022, .1, chamfer=.003)
            for x in (-.8, 0, .8):
                m.slab('chene', x, y + .02, z, .14, .075, .1, chamfer=.003)
        for x in (-.8, 0, .8):
            m.slab('chene', x, y + .094, .02, .14, .018, .8, chamfer=.003)
        for k in range(6):
            m.slab('chene', 0, y + .111, -.32 + k * .136, 1.8, .024, .105, chamfer=.004)
    lean = turn(x=8)
    for x in (-.72, 0, .72):
        m.soft('chene', x, .27, .398, .09, .56, .022, .006, lean)
    for y in (.44, .58, .73):
        m.soft('chene', 0, y, .37 + (y - .5) * .14, 1.8, .105, .022, .008, lean)
    for x in (-.45, .45):
        m.seat('jean', x, .272, -.05, .88, .16, .7, .06, .025, cells=(3, 1, 2), seam=.009)
        plump(m, 'jean', x, .41, .25, .86, .38, .16, 12)
        for a in (-.2, .2):
            m.ball('jean', x + a, .452, -.05, .022, .5, detail=1)
    m.pillow('jaune', -.66, .42, .08, .38, .36, .16, turn(x=18, z=11))


@item
def sofa_bed(m):
    """Convertible carré : le lit est à moitié tiré, le drap dépasse."""
    feet(m, 'chene', (-.84, .84), (-.2, .4), .1, .03, .03, .0, 4)
    m.soft('gris', 0, .09, .12, 1.88, .18, .74, .02, seg=1)
    # Le tiroir-lit : cadre, matelas mince et sangle.
    m.soft('noir', 0, .1, -.27, 1.5, .03, .06, .008, seg=1)
    m.soft('lin', 0, .135, -.262, 1.48, .09, .09, .03)
    m.soft('gris', 0, .1, -.31, 1.56, .055, .03, .01, seg=1)
    m.cloth('noir', [[(x, .15 - .03 * k, -.328 - .012 * math.sin(math.pi * k / 2)) for k in range(3)] for x in (.05, -.05)], .004)
    m.soft('gris', 0, .2, .425, 1.86, .49, .13, .025, cells=(1, 1, 1))
    for side in (-1, 1):
        m.soft('gris', side * .875, .1, .08, .15, .5, .8, .025)
        m.tube('gris', [(side * .875 + a, .595, z) for a, z in ((-.07, -.31), (.07, -.31), (.07, .47), (-.07, .47))], .008, 5, closed=True)
    for x in (-.4, .4):
        m.seat('gris', x, .275, -.0, .795, .165, .7, .03, .006, cells=(1, 1, 1))
        m.soft('gris', x, .435, .28, .79, .36, .16, .035, turn(x=9), bottom=False)
    for side in (-1, 1):
        m.pillow('orange', side * .6, .43, .1, .4, .37, .17, turn(x=17, z=side * -11))
    for k, color in enumerate(('lin', 'lin', 'orange')):
        m.soft(color, .04, .447 + k * .03, -.12, .4 - k * .01, .032, .32 - k * .01, .015, seg=1, bottom=False)


@item
def corner_sofa(m):
    """Salon d'angle en tissu, retour à droite."""
    feet(m, 'noir', (-1.3, 1.32), (.14, .85), .1, .02, .026, .01)
    feet(m, 'noir', (.62, 1.32), (-.82, -.8), .1, .02, .026, .01)
    m.soft('lin', 0, .09, .48, 2.84, .18, .9, .04, seg=1)
    m.soft('lin', .97, .09, -.42, .9, .18, .96, .04, seg=1)
    m.soft('lin', 0, .2, .85, 2.84, .47, .18, .08, turn(x=3))
    m.soft('lin', -1.34, .16, .42, .18, .42, .92, .08, cells=(1, 1, 3), crown=.015)
    m.soft('lin', 1.35, .16, -.02, .18, .46, 1.82, .08, cells=(1, 1, 2), crown=.015)
    for x in (-.83, .0):
        m.seat('lin', x, .26, .33, .82, .17, .78, .06, .025, cells=(2, 1, 2))
        plump(m, 'lin', x, .41, .68, .82, .41, .2, 11)
    m.seat('lin', .84, .26, -.08, .83, .17, 1.6, .06, .025, cells=(1, 1, 3))
    plump(m, 'lin', .83, .41, .68, .8, .41, .2, 11)
    for z in (.28, -.42):
        plump(m, 'lin', 1.19, .41, z, .66, .37, .17, 11, yaw=90, cells=(2, 2, 1))
    for x, z, color, angle, yaw in ((-1.1, .5, 'brique', 11, 0), (-.76, .47, 'marron', -11, 0), (.32, .48, 'brique', 8, 0), (1.03, -.42, 'marron', 5, 80)):
        m.pillow(color, x, .42, z, .42, .39, .18, turn(y=yaw) @ turn(x=17, z=angle))


@item
def wax_sofa(m):
    """Salon en bois sculpté, coussins en pagne à grands ronds."""
    def post(x, z, h, knob=.05):
        m.lathe('acajou', [(.03, 0), (.045, .03), (.036, .09), (.05, .2), (.05, .34), (.032, .4), (.042, h * .72), (.03, h - .05), (0, h - .04)], x, 0, z, n=10)
        m.ball('acajou', x, h - .005, z, knob, detail=1 if knob < .04 else 2)

    for x in (-1.34, 1.34):
        post(x, -.12, .56, .03)
        post(x, .78, .99, .05)
        m.soft('acajou', x, .565, .32, .13, .05, 1.02, .02, cells=(1, 1, 4), form=lambda p: (p[0], p[1] - .03 * max(0, -p[2] / .5 - .5), p[2]), seg=1)
        for z in (.12, .33, .54):
            m.lathe('acajou', [(.014, .3), (.026, .43), (.014, .57)], x, 0, z, n=6)
    for x in (-.45, .45):
        post(x, .78, .95, .035)
    m.soft('acajou', 0, .235, .33, 2.7, .085, .94, .02)
    # Traverse haute en arc, et ses fuseaux.
    m.soft('acajou', 0, .84, .785, 2.72, .1, .05, .018, cells=(12, 1, 1), form=lambda p: (p[0], p[1] + (.035 * math.cos(p[0] / .45 * math.pi) ** 2 if p[1] > 0 else 0), p[2]))
    for k in range(-6, 7):
        m.lathe('acajou', [(.011, .32), (.02, .62), (.011, .86)], k * .2 + (.02 if k > 0 else -.02 if k < 0 else 0), 0, .785, n=5)
    lean = turn(x=9)
    for x in (-.88, 0, .88):
        m.seat('orange', x, .315, .27, .86, .15, .84, .05, .02, cells=(2, 1, 2), seam=.008)
        m.soft('orange', x, .45, .64, .83, .42, .15, .055, lean, seg=1, bottom=False)
        for a, b, r in ((-.22, .08, .105), (.2, .02, .105), (0, .36, .105)):
            # Le rond suit le bombé de l'assise.
            motif(m, a, b - .27, r, lambda px, pz: .465 + .02 * (1 - (px / .43) ** 2) * (1 - (pz / .42) ** 2), at=(x, 0, .27))
        for a, b in ((-.21, .06), (.21, -.02)):
            # Sur le dossier : le même rond, debout.
            motif(m, a, b, .1, lambda px, pz: .075, turn(x=9 - 90), (x, .66, .64))
    # La table assortie.
    m.soft('acajou', 0, .345, -.62, 1., .055, .48, .022)
    m.soft('acajou', 0, .3, -.62, .86, .05, .36, .012, bottom=False)
    for a in (-.38, .38):
        for z in (-.75, -.49):
            m.lathe('acajou', [(.018, 0), (.03, .04), (.02, .1), (.032, .22), (.026, .32)], a, 0, z, n=8)
    m.lathe('laiton', [(.05, .4), (.1, .415), (.15, .46), (.145, .463), (.09, .425), (0, .415)], 0, 0, -.62, n=18)


@item
def chesterfield(m):
    """Capitonné, dossier et accoudoirs en rouleau, avec son pouf assorti."""
    for x in (-1.28, 1.28):
        for z in (-.06, .84):
            m.lathe('noyer', [(.026, 0), (.046, .03), (.046, .06), (.034, .1)], x, 0, z, n=10)
    m.soft('emeraude', 0, .09, .37, 2.72, .2, .98, .04, seg=1)
    # Le profil monte, puis s'enroule vers l'arrière.
    roll = [(.0, .28), (.005, .42), (.0, .56), (-.01, .68), (.02, .79), (.09, .845), (.17, .83), (.215, .76), (.21, .68)]

    def profile(t):
        k = min(len(roll) - 2, int(t * (len(roll) - 1)))
        f = t * (len(roll) - 1) - k
        return tuple(roll[k][i] * (1 - f) + roll[k + 1][i] * f for i in (0, 1))

    def back(s, t, puff):
        depth, y = profile(t * .72)
        swell = .035 * puff
        return (s - .5) * 2.5, y + swell * t * .6, .69 + depth - swell * (1 - t * .5)

    tufted(m, 'emeraude', 9, 2, back, buttons='laiton')
    m.lathe('emeraude', smooth([(0, -1.37), (.1, -1.37), (.1, 1.37), (0, 1.37)], .03, 1), .0, .755, .8, turn(z=90), 12)
    m.soft('emeraude', 0, .2, .82, 2.7, .55, .14, .04, seg=1)
    for side in (-1, 1):
        m.soft('emeraude', side * 1.27, .16, .34, .16, .52, .9, .05, cells=(1, 1, 1))
        m.lathe('emeraude', smooth([(0, -.5), (.108, -.5), (.108, .5), (0, .5)], .03, 1), side * 1.297, .66, .36, turn(x=90), 16)
        m.lathe('emeraude', [(.075, 0), (.07, .008), (.02, .002)], side * 1.297, .66, -.14, turn(x=-90), 16)
        m.lathe('laiton', [(.022, 0), (.016, .009), (0, .011)], side * 1.297, .66, -.141, turn(x=-90), 10)
        # Clous de tapissier au bord de l'accoudoir.
        for k in range(4):
            m.ball('laiton', side * 1.27, .23 + k * .09, -.112, .012, detail=1)
    for x in (-.795, 0, .795):
        m.seat('emeraude', x, .28, .27, .785, .17, .84, .05, .022, cells=(2, 1, 2))
    # Pouf capitonné.
    m.soft('emeraude', 0, .1, -.62, .88, .2, .48, .04, seg=1)

    def top(s, t, puff):
        edge = min(1, 7 * min(s, 1 - s)) * min(1, 5 * min(t, 1 - t))
        return (s - .5) * .9, .3 + .06 * edge ** .5 + .03 * puff * edge, -.62 + (t - .5) * .5

    tufted(m, 'emeraude', 4, 2, top, buttons='laiton', tilt=None)
    for x in (-.36, .36):
        for z in (-.78, -.46):
            m.lathe('noyer', [(.02, 0), (.036, .04), (.028, .11)], x, 0, z, n=8)
    for side in (-1, 1):
        m.pillow('lin', side * .97, .44, .48, .4, .37, .17, turn(x=17, z=side * -11))


@item
def round_sofa(m):
    """Canapé en arc, dossier cannelé, et son pouf rond."""
    def arc(color, rx, rz, profile, first, last, steps, wave=0, waves=0):
        """Fait tourner un profil (écart au rayon, hauteur) ; les deux bouts s'arrondissent."""
        center = np.mean(profile, 0)
        stations = [(first, .35, -.07), (first, .8, -.045), (first, 1., 0)] + [(a, 1., 0) for a in np.linspace(first, last, steps)[1:-1]] + [(last, 1., 0), (last, .8, .045), (last, .35, .07)]
        points, n = [], len(profile)
        for a, scale, push in stations:
            t = math.radians(a) + push * 1.1
            for r, y in profile:
                r2, y2 = center[0] + (r - center[0]) * scale, center[1] + (y - center[1]) * (scale if y > center[1] else (1 + scale) / 2)
                r2 -= wave * abs(math.sin(math.radians(a - first) * waves)) * (r < center[0]) * (scale == 1)
                points.append(((rx + r2) * math.cos(t), y2, -.15 + (rz + r2) * math.sin(t)))
        faces = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(len(stations) - 1) for i in range(n)]
        faces += [tuple(range(n))[::-1], tuple((len(stations) - 1) * n + i for i in range(n))]
        m.keep(color, points, faces, angle=70)

    def loop(w, low, high, r, crown=0.):
        """Section arrondie, dans le sens qui met les faces dehors."""
        out = []
        for cx, cy, start in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
            for k in (0, 45, 90):
                t = math.radians(start + k)
                out.append((cx * (w / 2 - r) + r * math.cos(t), (high - r if cy > 0 else low + r) + r * math.sin(t)))
            if (cx, cy) == (1, 1):
                out.append((0, high + crown))
        return out

    arc('blanc', 1.12, .82, loop(.74, .03, .26, .05), 8, 172, 15)
    arc('blanc', 1.1, .8, loop(.78, .25, .425, .075, .015), 9, 171, 15)
    arc('blanc', 1.4, 1.11, loop(.27, .06, .7, .12, .01), 0, 180, 45, .02, 180 / 180 * 11)
    for x, z, color, r in ((-.98, .3, 'cognac', .15), (-.66, .5, 'lin', .125), (.95, .32, 'cognac', .15)):
        m.ball(color, x, .425 + r * .86, z, r, .92)
    m.lathe('blanc', smooth([(0, .02), (.29, .02), (.325, .2), (.29, .37), (0, .395)], .09, 3), 0, 0, -.55, n=24)
    m.tube('blanc', [(.318 * math.cos(a), .205, -.55 + .318 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 25)[:-1]], .012, 5, closed=True)


# ---------------------------------------------------------------- Fauteuils

@item
def armchair(m):
    """Fauteuil club en jean, pieds de bois."""
    feet(m, 'chene', (-.29, .29), (-.22, .28), .16)
    m.soft('jean', 0, .14, .03, .76, .15, .68, .045, seg=1)
    m.soft('jean', 0, .24, .31, .74, .6, .16, .075, turn(x=8), cells=(3, 2, 1), form=lambda p: (p[0] * (1 - .08 * max(0, p[1] / .3) ** 2), p[1] - .05 * (abs(p[0]) / .37) ** 3 * max(0, p[1] / .3), p[2]))
    for side in (-1, 1):
        m.soft('jean', side * .335, .16, 0, .15, .43, .64, .072, cells=(1, 1, 2), crown=.018, form=lambda p: (p[0], p[1] + .03 * p[2] / .32 * max(0, p[1] / .2), p[2]))
    m.seat('jean', 0, .28, -.06, .53, .165, .58, .055, .025, cells=(3, 1, 3))
    plump(m, 'jean', 0, .4, .2, .52, .4, .15, 11)
    m.pillow('jaune', 0, .43, .08, .37, .33, .15, turn(x=17, z=6))


@item
def wing_chair(m):
    """Bergère à oreilles, dossier capitonné."""
    for x in (-.28, .28):
        m.lathe('noyer', [(.014, 0), (.024, .02), (.017, .05), (.032, .13), (.03, .18)], x, 0, -.25, n=10)
        m.tube('noyer', [(x, 0, .33), (x, .1, .29), (x, .18, .27)], [.016, .022, .028], 8)
    m.soft('rubis', 0, .16, .02, .7, .15, .64, .04, seg=1)
    lean = turn(x=8)
    m.soft('rubis', 0, .26, .33, .68, .84, .1, .045, lean, cells=(3, 2, 1), form=lambda p: (p[0] * (1 - .06 * max(0, p[1] / .42)), p[1] - .06 * (abs(p[0]) / .34) ** 2.5 * max(0, p[1] / .42), p[2]))

    def back(s, t, puff):
        x = (s - .5) * .5
        q = lean @ np.array((x, (t - .5) * .62 - .045 * (abs(s - .5) * 2) ** 2.5 * t, -.05 - .045 * puff * min(1, 8 * min(s, 1 - s)))) + (0, .73, .33)
        return q

    tufted(m, 'rubis', 3, 3, back, buttons='laiton', size=.013)
    for side in (-1, 1):
        # L'oreille descend en courbe jusqu'à l'accoudoir.
        def ear(p, side=side):
            up = p[1] / .23
            return p[0] + side * .03 * (-p[2] / .13), p[1] - .05 * max(0, -p[2] / .13) * max(0, up) ** 2, p[2] * (1 - .25 * max(0, -up)) + .05 * max(0, up - .3)
        m.soft('rubis', side * .32, .6, .2, .085, .46, .27, .04, lean, cells=(1, 3, 2), form=ear)
        m.soft('rubis', side * .32, .18, -.01, .11, .39, .6, .05, cells=(1, 1, 1))
        m.lathe('rubis', smooth([(0, -.3), (.062, -.3), (.062, .3), (0, .3)], .02, 1), side * .328, .56, -.005, turn(x=90), 12)
        m.lathe('laiton', [(.016, 0), (.012, .007), (0, .008)], side * .328, .56, -.306, turn(x=-90), 8)
    m.seat('rubis', 0, .3, -.05, .53, .15, .56, .05, .022, cells=(3, 1, 3))


@item
def rattan_chair(m):
    """Fauteuil paon : pied en sablier et grand dossier en éventail."""
    n = 32
    m.lathe('osier', [(.262, 0), (.27, .02), (.22, .09), (.19, .17), (.21, .26), (.3, .34), (.335, .385), (0, .385)], n=n, form=lambda p: p)
    for y, r in ((.022, .268), (.17, .192), (.375, .335)):
        m.tube('chene', [(r * math.cos(a), y, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 21)[:-1]], .015, 6, closed=True)
    for k in range(10):
        a = k * math.pi / 5
        m.tube('chene', [(r * math.cos(a), y, r * math.sin(a)) for r, y in ((.268, .02), (.192, .17), (.33, .37))], .007, 4)

    def fan(r, degrees):
        """Un point du dossier, creusé comme une coquille."""
        a = math.radians(degrees)
        return np.array((r * math.cos(a) * 1.02, .83 + r * math.sin(a), .22 + .13 * r / .44 - .1 * abs(math.cos(a)) * (r / .44) ** 2))

    angles = np.linspace(-38, 218, 21)
    m.cloth('osier', [[fan(r, a) for a in angles] for r in (.1, .27, .4)], .008)
    m.cloth('osier', [[fan(.105, a) for a in np.linspace(-90, 270, 13)], [fan(.012, a) for a in np.linspace(-90, 270, 13)]][::-1], .008)
    m.tube('chene', [(-.2, .4, .2)] + [fan(.42, a) for a in np.linspace(222, -42, 25)] + [(.2, .4, .2)], .024, 7)
    m.tube('chene', [fan(.27, a) - (0, 0, .006) for a in np.linspace(218, -38, 17)], .011, 5)
    m.tube('chene', [fan(.105, a) - (0, 0, .006) for a in np.linspace(-90, 270, 15)[:-1]], .011, 5, closed=True)
    for a in np.linspace(-26, 206, 13):
        m.tube('chene', [fan(r, a) - (0, 0, .006) for r in (.105, .26, .41)], .007, 4)
    m.soft('osier', 0, .39, .2, .4, .36, .02, .008, cells=(2, 1, 1), form=lambda p: (p[0] * (1.1 - .2 * abs(p[1]) / .18), p[1], p[2] + .03))
    for x in (-1, 1):
        m.tube('chene', [(x * .27, .38, -.2), (x * .34, .55, -.22), (x * .37, .62, -.12), (x * .385, .64, .08), (x * .36, .7, .27)], .018, 7)
    m.lathe('blanc', smooth([(0, .385), (.31, .385), (.31, .49), (0, .505)], .045, 3), 0, 0, -.02, n=24, sz=.94)
    m.pillow('blanc', 0, .5, .13, .36, .34, .13, turn(x=14))


@item
def egg_chair(m):
    """Fauteuil œuf tressé, suspendu à son arceau."""
    m.lathe('graphite', smooth([(.415, 0), (.415, .025), (.3, .035), (0, .035)], .01, 1), 0, 0, .05, n=28)
    curve = [(0, .03, .4), (0, .4, .455), (0, .85, .465), (0, 1.3, .45), (0, 1.62, .37), (0, 1.8, .23), (0, 1.86, .06), (0, 1.84, -.03)]
    m.tube('graphite', curve, [.03, .028, .026, .025, .024, .022, .02, .012], 10)
    m.tube('graphite', [(0, 1.855, .02), (0, 1.75, .02)], .008, 6)
    for k in range(4):
        m.ball('graphite', 0, 1.735 - k * .03, .02, .014, detail=1)

    def shell(t, degrees, grow=1.):
        """Œuf : t de 0 en bas à pi en haut ; 90 degrés est le fond."""
        r = .39 * math.sin(t) ** .85 * (1 - .12 * math.cos(math.pi - t)) * grow
        a = math.radians(degrees)
        return r * math.cos(a), .42 + .6 * (1 - math.cos(t)) * 1.01, .03 + r * math.sin(a)

    up = np.linspace(.12, math.pi - .1, 9)
    for a in np.linspace(-50, 230, 15)[1:-1]:
        m.tube('osier', [shell(t, a) for t in up], .008, 4)
    for t in np.linspace(.42, 2.75, 8):
        m.tube('osier', [shell(t, a, 1.01) for a in np.linspace(-50, 230, 13)], .008, 4)
    # Le bourrelet de l'ouverture.
    edge = np.linspace(.1, math.pi - .1, 12)
    m.tube('osier', [shell(t, -50) for t in edge] + [shell(t, 230) for t in edge[::-1]], .021, 7, closed=True)
    m.lathe('osier', smooth([(0, .42), (.1, .42), (.24, .5), (0, .51)], .03, 1), 0, 0, .03, n=16)
    m.lathe('lin', smooth([(0, .5), (.27, .5), (.31, .6), (.25, .655), (0, .665)], .05, 2), 0, 0, .02, n=22)
    m.soft('lin', 0, .64, .22, .5, .5, .13, .06, turn(x=5), cells=(3, 2, 1), form=lambda p: (p[0] * (1 - .25 * max(0, p[1] / .25) ** 2), p[1], p[2] - 1.1 * p[0] ** 2), bottom=False)
    m.pillow('lin', 0, .65, .07, .32, .29, .13, turn(x=16, z=7))


@item
def bean_bag(m):
    """Pouf poire, affaissé, coutures marquées."""
    def slump(p):
        a = math.atan2(p[2], p[0])
        up = p[1] / .75
        # Six quartiers cousus.
        seam = 1 - .055 * math.exp(-((((a / (2 * math.pi) * 6) % 1) - .5) / .09) ** 2) * math.sin(math.pi * min(1, up + .12))
        fold = 1 + .018 * math.sin(a * 11 + up * 7) * (1 - up)
        x, z = p[0] * seam * fold, p[2] * seam * fold
        dent = math.exp(-((x / .24) ** 2 + ((z + .2) / .22) ** 2))
        return x, p[1] - .13 * dent * up, z * (1 - .1 * up) + .17 * up ** 1.4
    m.lathe('violet', smooth([(0, .0), (.33, 0), (.435, .09), (.42, .24), (.33, .43), (.2, .62), (.085, .72), (0, .73)], .08, 3), n=36, form=slump, angle=80)
    m.tube('violet', [(-.05, .7, .17), (-.035, .755, .172), (.035, .755, .172), (.05, .7, .17)], .013, 6)


@item
def rocking_chair(m):
    """Fauteuil à bascule en bois, coussin jaune."""
    for x in (-.255, .255):
        m.tube('chene', [(x, .135, -.44), (x, .065, -.3), (x, .025, -.1), (x, .02, .08), (x, .05, .28), (x, .13, .48)], [.016, .022, .024, .024, .022, .016], 8)
        m.lathe('chene', [(.016, .04), (.022, .1), (.015, .2), (.025, .32), (.016, .4), (.02, .5), (.015, .6)], x, 0, -.19, n=8)
        m.tube('chene', [(x, .045, .2), (x, .4, .235), (x, .75, .29), (x, 1.12, .37)], [.02, .024, .021, .015], 8)
        m.ball('chene', x, 1.13, .372, .024, detail=1)
        m.soft('chene', x, .595, .02, .07, .03, .58, .013, cells=(1, 1, 4), form=lambda p: (p[0] * (1 + .35 * max(0, -p[2] / .29)), p[1] - .025 * max(0, -p[2] / .29) ** 3, p[2]))
    for z, y in ((-.19, .2), (.215, .22)):
        m.tube('chene', [(-.255, y, z), (0, y, z), (.255, y, z)], [.011, .017, .011], 7)
    m.soft('chene', 0, .39, .02, .54, .045, .5, .018, cells=(2, 1, 2), crown=-.012)
    m.soft('chene', 0, .98, .345, .52, .15, .028, .012, turn(x=11), cells=(6, 1, 1), form=lambda p: (p[0], p[1] + (.035 * math.cos(p[0] * 6) if p[1] > 0 else 0), p[2] + .4 * (.0676 - p[0] ** 2)))
    for k in range(-2, 3):
        x, bend = k * .092, .4 * (.0676 - (k * .092) ** 2)
        m.tube('chene', [(x, .42, .23), (x, .7, .275 + bend * .7), (x * 1.05, 1.0, .335 + bend)], [.009, .014, .009], 6)
    m.seat('jaune', 0, .432, .0, .48, .075, .45, .034, .018, cells=(3, 1, 3), seam=.006)
    m.pillow('jaune', 0, .53, .185, .38, .34, .1, turn(x=11))


@item
def recliner(m):
    """Fauteuil relax, dossier baissé et repose-pieds sorti."""
    m.soft('graphite', 0, .06, .1, .62, .08, .52, .02)
    m.soft('marron', 0, .12, .1, .74, .2, .68, .04, seg=1)
    lean = turn(x=16)
    for side in (-1, 1):
        m.soft('marron', side * .355, .12, .04, .17, .47, .72, .08, cells=(1, 2, 3), crown=.02, form=lambda p: (p[0] * (1 + .1 * max(0, p[1] / .23)), p[1] - .04 * max(0, -p[2] / .36 - .4), p[2]))
    m.seat('marron', 0, .29, .0, .55, .175, .58, .06, .03, cells=(3, 1, 3))
    m.soft('marron', 0, .3, .4, .62, .7, .12, .055, lean, cells=(2, 1, 1))
    # Trois boudins, puis l'appui-tête.
    for y, z, h, d in ((.39, .27, .2, .17), (.56, .32, .19, .165), (.72, .365, .18, .155)):
        m.soft('marron', 0, y, z, .57, h, d, .075, lean, cells=(3, 1, 1), crown=.004)
    m.soft('marron', 0, .84, .385, .48, .19, .17, .08, lean, cells=(3, 1, 1), crown=.012)
    m.seat('marron', 0, .27, -.37, .54, .13, .22, .05, .015, turn(x=-8), cells=(3, 1, 1), seam=.006)
    for x in (-.17, .17):
        m.tube('graphite', [(x, .16, -.16), (x, .22, -.3), (x, .3, -.36)], .013, 6)
    m.soft('noir', .365, .605, -.08, .055, .022, .15, .009, bottom=False)
    m.ball('graphite', .365, .628, -.12, .012, .4, detail=1)


@item
def plastic_chair(m):
    """La chaise en plastique de toutes les cours, moulée d'une pièce."""
    # Un seul jonc : pied, accoudoir, dossier, accoudoir, pied.
    half = [(.245, 0, -.205), (.226, .3, -.185), (.222, .5, -.18), (.226, .6, -.165), (.236, .635, -.12), (.24, .645, .04), (.235, .67, .15), (.222, .745, .215), (.19, .82, .25), (.11, .85, .272)]
    m.tube('ciel', half + [(0, .856, .278)] + [(-x, y, z) for x, y, z in half[::-1]], [.017, .019, .02] + [.022] * 15 + [.02, .019, .017], 8)
    for side in (-1, 1):
        m.tube('ciel', [(side * .24, 0, .27), (side * .215, .25, .22), (side * .2, .43, .185), (side * .228, .66, .16)], [.017, .021, .022, .018], 8)
        m.soft('ciel', side * .234, .636, 0, .05, .022, .3, .01, cells=(1, 1, 2))
    m.soft('ciel', 0, .405, -.005, .45, .032, .43, .015, cells=(4, 1, 4), form=lambda p: (p[0], p[1] - .014 * (1 - (p[0] / .225) ** 2) - .035 * max(0, -p[2] / .215 - .6), p[2]))
    m.soft('ciel', 0, .38, -.195, .42, .045, .02, .008)
    # Lames du dossier, en éventail.
    for k in range(-2, 3):
        x = k * .068
        rows = []
        for t in np.linspace(0, 1, 5):
            c = np.array((x * (1 + .3 * t), .42 + .425 * t - .012 * abs(k) * t, .19 + .088 * t - .02 * math.sin(math.pi * t) + .03 * (1 - (k / 2.6) ** 2) * math.sin(math.pi * t)))
            rows.append([c + (-.021, 0, 0), c + (.021, 0, 0)])
        m.cloth('ciel', rows, .012)


# ---------------------------------------------------------------- Lits

@item
def tufted_bed(m):
    """Lit capitonné, la tête en arc avec un jonc tout autour."""
    feet(m, 'rose', (-.8, .8), (-.8, .8), .1, .025, .03, 0)
    m.soft('rose', 0, .06, -.03, 1.86, .28, 1.88, .06, cells=(1, 1, 1))
    m.tube('rose', [(-.93, .2, .8), (-.93, .2, -.9), (-.88, .2, -.965), (.88, .2, -.965), (.93, .2, -.9), (.93, .2, .8)], .01, 5)

    def crest(s):
        return .06 * math.sin(math.pi * s) ** .8

    m.soft('rose', 0, .02, .945, 1.92, 1.16, .075, .035, cells=(8, 1, 1), form=lambda p: (p[0], p[1] + (crest(p[0] / 1.92 + .5) if p[1] > 0 else 0), p[2]))

    def head(s, t, puff):
        edge = min(1, 9 * min(s, 1 - s, (1 - t) * .5 + .02))
        return (s - .5) * 1.8, .42 + t * (.72 + crest(s)), .915 - .05 * puff * edge

    tufted(m, 'rose', 7, 3, head, buttons='blanc', size=.017)
    rim = [(-.93, .3, .9)] + [(-.93 + .03 * (k == 1), .3 + .84 * 1, .9) for k in (0, 1)] + [((s - .5) * 1.86, 1.175 + crest(s), .9) for s in np.linspace(.05, .95, 9)] + [(.9, 1.14, .9), (.93, 1.14, .9), (.93, .3, .9)]
    m.tube('rose', rim, .035, 7, angle=80)
    bedding(m, 'blanc', 1.7, .3, 'rose', 'rose')


@item
def platform_bed(m):
    """Lit japonais, très bas, tête à claire-voie."""
    m.soft('noir', 0, 0, 0, 1.6, .07, 1.6, .01)
    m.soft('noyer', 0, .06, 0, 1.96, .12, 1.95, .025)
    m.soft('noyer', 0, .16, .95, 1.96, .07, .055, .012)
    m.soft('noyer', 0, .625, .945, 1.96, .055, .07, .018)
    for x in (-.955, .955):
        m.soft('noyer', x, .16, .95, .05, .5, .055, .012)
    m.slab('noyer', 0, .2, .962, 1.88, .44, .012)
    for k in range(13):
        m.slab('chene', -.87 + k * .145, .22, .94, .075, .42, .022, chamfer=.005)
    m.soft('blanc', 0, .175, -.02, 1.5, .19, 1.76, .06, bottom=False)
    m.soft('gris', 0, .22, -.355, 1.55, .195, 1.12, .055, cells=(8, 1, 5), form=drape(.195, .775, .56), bottom=False)
    m.soft('blanc', 0, .25, .22, 1.565, .17, .2, .05, cells=(5, 1, 1), form=drape(.17, .78, 9, .007), bottom=False)
    m.soft('nuit', 0, .235, -.6, 1.58, .192, .38, .05, cells=(8, 1, 1), form=drape(.192, .79, 9), bottom=False)
    for x in (-.37, .37):
        m.pillow('blanc', x, .235, .66, .68, .38, .18, turn(x=68))
        m.pillow('gris', x, .285, .47, .5, .3, .15, turn(x=58))
    # Sur le rebord : un livre et un petit bol.
    m.soft('nuit', -.865, .18, .5, .13, .022, .18, .004)
    m.lathe('blanc', [(.03, .18), (.055, .225), (.05, .225), (.02, .19), (0, .19)], .865, 0, .55, n=14)


@item
def drawer_bed(m):
    """Lit double en bois, à tiroirs, tête en deux panneaux de tissu."""
    m.soft('acajou', 0, .03, -.02, 1.86, .3, 1.86, .025)
    m.soft('acajou', 0, .3, -.02, 1.9, .035, 1.9, .015)
    m.slab('noyer', 0, 0, -.02, 1.78, .05, 1.78)
    for x in (-.46, .46):
        m.soft('noyer', x, .065, -.955, .86, .215, .03, .012)
        m.soft('acajou', x, .1, -.968, .74, .145, .016, .006)
        door_handle(m, 'laiton', (x - .1, .175, -.972), (x + .1, .175, -.972), (0, 0, -.02), .008, 6)
    for x in (-.93, .93):
        m.soft('acajou', x, 0, .94, .075, 1.06, .08, .02)
        m.ball('acajou', x, 1.075, .94, .034)
    m.soft('acajou', 0, .3, .95, 1.8, .74, .045, .012)
    m.soft('acajou', 0, .98, .94, 1.82, .09, .07, .025, cells=(8, 1, 1), form=lambda p: (p[0], p[1] + (.03 * math.cos(p[0] * 1.72) if p[1] > 0 else 0), p[2]))
    for x in (-.455, .455):
        plump(m, 'lin', x, .5, .905, .84, .45, .07, 0, .034, .02, 0, (3, 2, 1))
        for y in (.65, .8):
            m.tube('lin', [(x + s * .4, y, .868 - .018 * (1 - s * s)) for s in np.linspace(-1, 1, 7)], .006, 4)
    bedding(m, 'nuit', 1.7, .3, 'jaune', 'jaune')


@item
def canopy_bed(m):
    """Lit à baldaquin : poteaux tournés, voilages retenus par une embrasse, chevets."""
    for x in (-.96, .96):
        for z in (-.92, .92):
            m.lathe('noyer', [(.045, 0), (.045, .34), (.028, .38), (.036, .46), (.024, .7), (.03, 1.3), (.022, 1.9), (.034, 2.0), (.034, 2.11), (.018, 2.14), (0, 2.17)], x, 0, z, n=7)
    for z in (-.92, .92):
        m.soft('noyer', 0, 2.03, z, 1.9, .06, .045, .014)
    for x in (-.96, .96):
        m.soft('noyer', x, 2.03, 0, .045, .06, 1.8, .014)
    m.soft('noyer', 0, .1, 0, 1.9, .22, 1.84, .03)
    m.soft('noyer', 0, .3, .92, 1.84, .86, .04, .015)

    def head(s, t, puff):
        edge = min(1, 9 * min(s, 1 - s, 1 - t + .02))
        return (s - .5) * 1.74, .42 + t * .7, .894 - .045 * puff * edge

    tufted(m, 'lin', 5, 2, head, buttons='laiton', size=.013)
    # Chaque voilage : une colonne de plis, serrée à la taille.
    for sx in (-1, 1):
        for sz in (-1, 1):
            levels = [(.15, .135, .05), (.7, .1, .04), (.98, .05, .026), (1.12, .08, .034), (2.03, .15, .04)]
            points, n = [], 10
            for y, wide, deep in levels:
                slide = .15 if y > 1 or y < .7 else .1
                for k in range(n):
                    a = 2 * math.pi * k / n
                    fold = 1 + (.28 if k % 2 else -.28) * (wide / .15)
                    points.append((sx * .972 + deep * math.cos(a) * fold, y, sz * (.89 - slide) + wide * math.sin(a)))
            faces = [(i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n) for i in range(len(levels) - 1) for k in range(n)]
            m.keep('blanc', points, faces + [tuple(range(n)), tuple((len(levels) - 1) * n + k for k in range(n))[::-1]], angle=80)
            m.tube('laiton', [(sx * .972 + .036 * math.cos(a), .98, sz * .79 + .06 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 11)[:-1]], .012, 5, closed=True)
    bedding(m, 'lin', 1.68, .3, 'emeraude', 'emeraude')
    for x in (-1.25, 1.25):
        bedside(m, x, .72, 'blanc')
        for a in (-.15, .15):
            for z in (.58, .86):
                m.tube('laiton', [(x + a, 0, z), (x + a, .16, z)], [.01, .015], 6)


# ---------------------------------------------------------------- Cuisine

@item
def gas_burner(m):
    """Réchaud deux feux sur sa table, la bouteille de gaz dessous."""
    m.soft('blanc', 0, .615, .08, .84, .04, .5, .018)
    for x in (-.36, .36):
        for z in (-.12, .28):
            m.tube('graphite', [(x * 1.06, 0, z + math.copysign(.01, z - .08)), (x, .62, z)], [.013, .019], 8)
        m.tube('graphite', [(x * 1.02, .2, -.12), (x * 1.02, .2, .28)], .01, 6)
    m.tube('graphite', [(-.367, .2, .28), (.367, .2, .28)], .01, 6)
    m.soft('inox', 0, .665, .08, .66, .075, .36, .022)
    for x in (-.22, .22):
        for z in (-.05, .21):
            m.lathe('noir', [(.022, .652), (.018, .67)], x * 1.2, 0, z, n=8)
    for x in (-.165, .165):
        m.lathe('graphite', smooth([(.115, .738), (.115, .744), (.09, .741), (0, .741)], .002, 1), x, 0, .1, n=20)
        m.lathe('noir', smooth([(.05, .74), (.05, .757), (.03, .765), (0, .765)], .005, 1), x, 0, .1, n=14)
        for k in range(4):
            a = k * math.pi / 2 + math.pi / 4
            c, s = math.cos(a), math.sin(a)
            m.tube('noir', [(x + .11 * c, .742, .1 + .11 * s), (x + .1 * c, .772, .1 + .1 * s), (x + .035 * c, .772, .1 + .035 * s)], .006, 5)
        m.lathe('noir', smooth([(.025, 0), (.021, .024), (0, .024)], .005, 1), x, .7, -.1, turn(x=-90), 14)
        m.slab('inox', x, .7, -.127, .005, .018, .006)
    # Marmite rouge et son couvercle.
    m.lathe('rouge', smooth([(0, .778), (.1, .778), (.118, .88), (.118, .885)], .015, 2), .165, 0, .1, n=20)
    m.lathe('inox', [(.122, .88), (.122, .888), (.08, .902), (.012, .905), (.016, .92), (0, .922)], .165, 0, .1, n=20)
    for side in (-1, 1):
        m.tube('noir', [(.165 + side * .112, .865, .075), (.165 + side * .145, .865, .08), (.165 + side * .145, .865, .12), (.165 + side * .112, .865, .125)], .007, 6)
    m.lathe('ciel', smooth([(0, .02), (.125, .02), (.15, .05), (.15, .33), (.11, .42), (.045, .445), (0, .445)], .03, 2), -.19, 0, .1, n=20)
    m.lathe('ciel', [(.12, 0), (.125, .03)], -.19, 0, .1, n=16)
    m.lathe('noir', smooth([(.024, .44), (.024, .475), (.036, .48), (.036, .5), (0, .505)], .004, 1), -.19, 0, .1, n=10)
    m.tube('ciel', [(-.19 + .085 * math.cos(a), .425 + .045 * (abs(math.sin(a * 2)) < 2), .1 + .085 * math.sin(a)) for a in np.linspace(.4, 2 * math.pi - .4, 11)], .008, 5)
    m.tube('noir', [(-.16, .485, .12), (-.05, .47, .2), (.02, .55, .28), (.0, .69, .27)], .008, 6)


@item
def five_burner(m):
    """Cuisinière à cinq feux, four vitré et couvercle levé."""
    m.soft('noir', 0, 0, .1, .8, .08, .5, .008)
    m.soft('inox', 0, .06, .11, .88, .81, .55, .02)
    m.soft('inox', 0, .235, -.185, .85, .47, .05, .02)
    m.soft('inox', 0, .075, -.185, .85, .145, .045, .018)
    m.soft('inox', 0, .72, -.18, .87, .135, .055, .02)
    panel(m, 'noir', 0, .44, .68, .29, -.2115, .025)
    panel(m, 'graphite', 0, .44, .6, .22, -.2125, .02)
    for a, b in ((-.2, .06), (-.13, .035)):
        m.plate('noir', [(a, .345), (a + b, .345), (a + b + .1, .535), (a + .1, .535)], -.2135)
    for y in (.4, .47):
        m.slab('inox', 0, y, -.2135, .54, .005, .001, chamfer=0)
    door_handle(m, 'inox', (-.33, .645, -.208), (.33, .645, -.208), (0, 0, -.036), .011)
    door_handle(m, 'inox', (-.16, .165, -.205), (.16, .165, -.205), (0, 0, -.028), .009, 6)
    for k, x in enumerate(np.linspace(-.35, .35, 6)):
        m.lathe('noir', smooth([(.029, 0), (.024, .028), (0, .028)], .006, 1), x, .79, -.206, turn(x=-90), 14)
        m.slab('inox', x, .79, -.236, .005, .02, .004, turn(z=(0, 40, 0, -30, 0, 0)[k]))
    m.soft('noir', 0, .862, .1, .84, .018, .54, .007)
    for x, z, r in ((-.27, -.04, .055), (.27, -.04, .045), (-.27, .24, .045), (.27, .24, .055), (0, .1, .075)):
        m.lathe('graphite', smooth([(r, .878), (r, .893), (r * .6, .902), (0, .902)], .004, 1), x, 0, z, n=14)
    # Trois grilles de fonte.
    for x in (-.27, 0, .27):
        w, y = .118, .912
        m.tube('noir', [(x - w, y, -.14), (x + w, y, -.14), (x + w, y, .34), (x - w, y, .34)], .007, 5, closed=True, angle=30)
        m.tube('noir', [(x, y, -.14), (x, y, .34)], .006, 5)
        for z in ((-.04, .24) if x else (.1,)):
            m.tube('noir', [(x - w, y, z), (x + w, y, z)], .006, 5)
    m.soft('verre', 0, .9, .383, .86, .39, .012, .005)
    m.soft('inox', 0, 1.275, .383, .86, .016, .016, .005)
    for x in (-.3, .3):
        m.soft('inox', x, .87, .378, .06, .05, .026, .008)


def fridge(m, w, tall, color, back, front, doors, r=.03):
    """Caisse et portes bombées. doors : (gauche, droite, bas, haut)."""
    thick = .06
    m.soft('noir', 0, 0, (back + front) / 2 + .03, w * .9, .07, back - front - .12, .008)
    m.soft(color, 0, .045, (back + front + thick) / 2 + .004, w - .008, tall - .05, back - front - thick - .008, .022)
    m.soft('noir', 0, .07, front + thick + .004, w * .96, tall - .1, .02, .004)
    for a, b, low, high in doors:
        m.soft(color, (a + b) / 2, low, front + thick / 2, b - a, high - low, thick, r * .8, seg=2, cells=(3, 1, 1), form=lambda p, wide=b - a: (p[0], p[1], p[2] - (.008 * (1 - (2 * p[0] / wide) ** 2) if p[2] < 0 else 0)))


@item
def combi_fridge(m):
    """Frigo combiné : le congélateur en bas."""
    fridge(m, .66, 1.835, 'inox', .42, -.185, ((-.33, .33, .06, .685), (-.33, .33, .7, 1.835)))
    door_handle(m, 'inox', (-.265, .8, -.186), (-.265, 1.25, -.186), (0, 0, -.03), .012)
    door_handle(m, 'inox', (-.265, .4, -.186), (-.265, .62, -.186), (0, 0, -.03), .012)
    m.soft('noir', .23, 1.825, -.13, .09, .02, .09, .006)
    panel(m, 'noir', .1, 1.42, .17, .085, -.1955, .02)
    for k in range(3):
        panel(m, 'neon', .055 + k * .045, 1.42, .018 + .01 * (k == 1), .028, -.1965, .006)
    # Un mot et deux aimants.
    m.plate('jaune', [(-.09, 1.52), (.02, 1.505), (.035, 1.61), (-.075, 1.625)], -.1955)
    m.lathe('neon', [(.014, 0), (.011, .006), (0, .007)], -.025, 1.61, -.196, turn(x=-90), 10)
    for y in (1.56, 1.585):
        m.plate('gris', [(-.065, y - .008), (.0, y - .017), (.001, y - .012), (-.064, y - .003)], -.1965)
    panel(m, 'gris', .0, 1.76, .12, .02, -.1965, .008)


@item
def side_fridge(m):
    """Frigo à deux portes, distributeur sur celle de gauche."""
    fridge(m, .92, 1.785, 'graphite', .42, -.226, ((-.46, -.005, .06, 1.785), (.005, .46, .06, 1.785)))
    for x in (-.055, .055):
        door_handle(m, 'inox', (x, .62, -.23), (x, 1.46, -.23), (0, 0, -.0255), .0115)
    for x in (-.38, .38):
        m.soft('noir', x, 1.774, -.16, .1, .024, .12, .008)
    m.soft('noir', -.255, 1.02, -.233, .21, .4, .016, .007, seg=1)
    panel(m, 'graphite', -.255, 1.16, .165, .22, -.2422, .02)
    panel(m, 'neon', -.255, 1.36, .13, .04, -.2422, .012)
    for k in (-1, 0, 1):
        panel(m, 'noir', -.255 + k * .038, 1.36, .02, .02, -.2434, .009)
    m.soft('inox', -.255, 1.225, -.248, .05, .04, .022, .008)
    m.soft('inox', -.255, 1.045, -.25, .16, .014, .028, .005)
    panel(m, 'inox', .27, 1.66, .12, .022, -.236, .009)


# ---------------------------------------------------------------- Repas

@item
def round_dining(m):
    """Table ronde sur pied central et quatre chaises coques."""
    m.lathe('chene', smooth([(0, .7), (.57, .7), (.62, .72), (.615, .748), (0, .748)], .014, 1), n=36)
    m.lathe('noir', [(.29, 0), (.29, .014), (.24, .03), (.09, .07), (.045, .16), (.038, .4), (.06, .6), (.16, .69), (.2, .7)], n=20)
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        x, z, rot = .7 * math.cos(a), .7 * math.sin(a), turn(y=90 - math.degrees(a))
        # Coque d'une pièce : l'assise remonte en dossier.
        rows = []
        for depth, y, wide in ((-.215, .425, .17), (-.19, .448, .2), (-.03, .44, .215), (.11, .445, .215), (.175, .5, .21), (.205, .62, .205), (.225, .74, .185), (.24, .81, .14)):
            row = []
            for s in np.linspace(-1, 1, 7):
                side = abs(s) ** 2.5
                row.append(rot @ np.array((s * wide, y + side * (.035 if depth < .15 else -.0), depth - side * (.075 if depth > .15 else 0))) + (x, 0, z))
            rows.append(row)
        m.cloth('blanc', rows, .014)
        m.soft('blanc', x, .452, z, .33, .03, .32, .014, rot, seg=1, cells=(2, 1, 2), crown=.008, bottom=False)
        for c in (-1, 1):
            for d in (-1, 1):
                foot, head = rot @ np.array((c * .185, 0, d * .185 + .0)) + (x, 0, z), rot @ np.array((c * .1, .435, d * .1)) + (x, 0, z)
                m.tube('chene', [foot, head], [.011, .018], 7)
            low, high = rot @ np.array((c * .15, .2, -.15)) + (x, 0, z), rot @ np.array((c * .15, .2, .15)) + (x, 0, z)
            m.tube('noir', [low, high], .006, 4)
    m.lathe('ciel', smooth([(0, .748), (.055, .748), (.1, .82), (.045, .9), (.06, .93), (.05, .93), (.035, .9)], .02, 1), n=18)
    for k in range(9):
        a, tall = k * 2.4, .04 * (k % 3)
        c, s = math.cos(a), math.sin(a)
        path = [np.array((0, .9, 0)), np.array((.05 * c, .97 + tall * .6, .05 * s)), np.array((.1 * c, 1.0 + tall, .1 * s))]
        m.tube('feuille', path, .004, 3)
        side = np.array((-s, 0, c)) * .028
        for t, lift in ((1, .0), (2, .0)):
            p = path[t]
            tip = p + np.array((c * .1, .035 - .03 * t, s * .1))
            middle = (p + tip) / 2 + (0, .014, 0)
            m.blade('feuille', p, middle + side, tip, middle - side)


@item
def farm_table(m):
    """Grande table en planches, piétement croisé, deux bancs."""
    for k in range(4):
        m.soft('noyer', 0, .7, -.3375 + k * .225, 2.6 - .03 * (k % 2), .07, .222, .016)
    for x in (-1.02, 1.02):
        m.soft('noyer', x, .625, 0, .1, .08, .8, .02)
        m.soft('noyer', x, 0, 0, .11, .07, .84, .025)
        for side in (-1, 1):
            m.tube('noyer', [(x + side * .02, .05, -.31 * side), (x - side * .02, .65, .31 * side)], .042, 6, angle=20)
    m.soft('noyer', 0, .3, 0, 2.0, .09, .05, .018)
    for x in (-1.1, 1.1):
        m.soft('acajou', x * .97, .32, 0, .05, .05, .11, .012)
    for z in (-.74, .74):
        for k in (-1, 1):
            m.soft('noyer', 0, .42, z + k * .085, 2.3, .055, .166, .016)
        for x in (-.88, .88):
            for k in (-1, 1):
                m.tube('noyer', [(x, 0, z + k * .15), (x, .42, z + k * .09)], [.03, .034], 6, angle=30)
            m.soft('noyer', x, .16, z, .04, .05, .25, .012)
        m.soft('acajou', 0, .165, z, 1.8, .04, .035, .01)
    # Chemin de table, ses franges, six assiettes et deux bougeoirs.
    path = [(-1.312, .63), (-1.311, .72), (-1.3, .771), (-1.0, .773), (0, .773), (1.0, .773), (1.3, .771), (1.311, .72), (1.312, .63)]
    m.cloth('orange', [[(x * .991, y, z) for z in (.11, .037, -.037, -.11)] for x, y in path], .004)
    for x in (-.7, 0, .7):
        for z in (-.28, .28):
            m.lathe('blanc', [(.07, .771), (.133, .784), (.135, .789), (.09, .78), (0, .779)], x, 0, z, n=16)
    for x in (-.35, .35):
        m.lathe('laiton', [(.062, .776), (.055, .79), (.018, .81), (.013, .9), (.022, .93), (.012, .96), (.034, .985), (.03, .99), (0, .985)], x, 0, 0, n=14)
        m.lathe('blanc', [(.013, .985), (.013, 1.115), (0, 1.12)], x, 0, 0, n=10)
        m.lathe('orange', [(0, 1.115), (.006, 1.122), (0, 1.14)], x, 0, 0, n=6)
    m.lathe('acajou', smooth([(.06, .776), (.14, .815), (.15, .84), (.14, .84), (.06, .79), (0, .79)], .01, 1), 0, 0, 0, n=18)
    for k in range(4):
        m.ball('orange', .06 * math.cos(k * 1.57), .832, .06 * math.sin(k * 1.57), .042, detail=2)


# ---------------------------------------------------------------- Rangement, bain

@item
def wardrobe(m):
    """Armoire à trois portes : cannage et grand miroir."""
    m.soft('noir', 0, .03, .15, 1.6, .06, .5, .008)
    for x in (-.78, .78):
        for z in (-.07, .37):
            m.lathe('chene', [(.022, 0), (.034, .02), (.03, .08)], x, 0, z, n=10)
    m.soft('chene', 0, .07, .16, 1.66, 1.85, .54, .018)
    m.soft('chene', 0, .06, .15, 1.7, .06, .59, .018)
    m.soft('chene', 0, 1.93, .15, 1.7, .07, .6, .025)
    front = -.128
    for k in (-1, 0, 1):
        x, w, low, high = k * .55, .535, .13, 1.92
        # Cadre de porte en quatre pièces, autour du panneau.
        for a in (-1, 1):
            m.soft('chene', x + a * (w / 2 - .035), low, front, .07, high - low, .03, .01)
        for y, h in ((low, .09), (high - .08, .08)) + (((1.0, .06),) if k else ()):
            m.soft('chene', x, y, front, w - .12, h, .026, .008)
        if k:
            for y0, y1 in ((.21, 1.01), (1.05, 1.85)):
                m.slab('osier', x, y0, front + .004, .41, y1 - y0, .02, chamfer=0)
                # Le cannage : des brins en losanges, en léger relief.
                cx, cy, hw, hh = x, (y0 + y1) / 2, .2, (y1 - y0) / 2 - .005
                for step in np.arange(-.55, .56, .11):
                    for way in (-1, 1):
                        a = max(-hw, step - hh)
                        b = min(hw, step + hh)
                        if b - a > .03:
                            p, q = (cx + way * a, cy + a - step), (cx + way * b, cy + b - step)
                            t = .004
                            m.plate('chene', [(p[0] - way * t, p[1] + t), (q[0] - way * t, q[1] + t), (q[0] + way * t, q[1] - t), (p[0] + way * t, p[1] - t)], front - .0072)
        else:
            m.slab('miroir', x, .21, front + .002, .41, 1.64, .02, chamfer=0)
            for a, wide in ((-.1, .035), (-.02, .014)):
                m.plate('blanc', [(a - .06, .75), (a - .06 + wide, .75), (a + .12 + wide, 1.45), (a + .12, 1.45)], front - .0092)
    for x in (-.335, .215, .335):
        door_handle(m, 'laiton', (x, .88, front - .012), (x, 1.12, front - .012), (0, 0, -.03), .008, 7)


@item
def shower_cabin(m):
    """Cabine de douche : fond carrelé, parois de verre et porte coulissante."""
    m.soft('blanc', 0, 0, 0, .94, .12, .94, .04, crown=-.0)
    m.soft('gris', 0, .115, -.0, .82, .008, .8, .003)
    m.lathe('chrome', [(.045, .123), (.04, .127), (0, .127)], 0, 0, -.1, n=16)
    m.soft('ciel', 0, .12, .443, .87, 1.9, .012, .003)
    # Carreaux au relief doux.
    for i in range(5):
        for j in range(10):
            x, y = -.344 + i * .172, .215 + j * .187
            a, b, e = .082, .0895, .008
            outer = [(x - a, y - b, .437), (x + a, y - b, .437), (x + a, y + b, .437), (x - a, y + b, .437)]
            inner = [(x - a + e, y - b + e, .43), (x + a - e, y - b + e, .43), (x + a - e, y + b - e, .43), (x - a + e, y + b - e, .43)]
            m.keep('ciel', outer + inner, [(7, 6, 5, 4)] + [(4 + k, 4 + (k + 1) % 4, (k + 1) % 4, k) for k in range(4)], angle=20)
    for x in (-.45, .45):
        for z in (-.45, .45):
            m.soft('inox', x, .11, z, .036, 1.93, .036, .009, seg=1)
        m.soft('inox', x, 2.015, 0, .038, .04, .93, .012)
        m.soft('verre', x, .13, 0, .01, 1.89, .86, .002)
    for z in (-.45, .45):
        m.soft('inox', 0, 2.015, z, .93, .04, .038, .012)
    m.soft('verre', -.21, .13, -.445, .45, 1.88, .01, .002)
    for y in (.13, 1.975):
        m.soft('inox', -.21, y, -.452, .45, .03, .02, .006)
    for x in (-.44, .012):
        m.soft('inox', x, .13, -.452, .022, 1.87, .02, .006)
    door_handle(m, 'inox', (.012, .92, -.46), (.012, 1.22, -.46), (0, 0, -.018), .008, 7)
    # Colonne de douche, pomme de pluie, mitigeur et tablette.
    m.tube('chrome', [(0, 1.0, .4), (0, 1.86, .4), (0, 1.92, .385), (0, 1.945, .34), (0, 1.945, .16)], .012, 8)
    m.lathe('chrome', smooth([(0, 1.895), (.115, 1.895), (.115, 1.91), (.03, 1.925), (.018, 1.95), (0, 1.95)], .005, 1), 0, 0, .15, n=22)
    m.tube('chrome', [(-.09, 1.04, .395), (.09, 1.04, .395)], .022, 10)
    for x in (-1, 1):
        m.lathe('chrome', smooth([(.027, 0), (.027, .022), (0, .025)], .006, 1), x * .09, 1.04, .395, turn(z=-90 * x), 12)
    m.tube('chrome', [(.03, 1.02, .39), (.1, .75, .36), (.17, .85, .36), (.13, 1.2, .385), (.06, 1.36, .39)], .006, 6)
    m.tube('chrome', [(.05, 1.33, .385), (.045, 1.47, .355), (.04, 1.5, .33)], [.011, .013, .03], 8)
    m.soft('inox', -.27, 1.15, .385, .24, .014, .1, .005)
    for x, h, color in ((-.33, .13, 'blanc'), (-.26, .1, 'gris'), (-.2, .14, 'blanc')):
        m.lathe(color, smooth([(.024, 0), (.024, h * .75), (.01, h * .82), (.01, h), (0, h)], .006, 1), x, 1.164, .385, n=10)


# ---------------------------------------------------------------- Télés

def screen(m, inches, low, z, top, picture, spread=.3):
    """Une dalle fine à sa vraie taille, sur deux pieds."""
    w = inches * .0254 * .8716
    h = w * 9 / 16
    m.soft('noir', 0, low - .015, z, w + .032, h + .036, .03, .012)
    m.soft('noir', 0, low + .06, z + .025, w * .6, h * .55, .045, .018, bottom=False)
    for x in (-w * spread, w * spread):
        side = math.copysign(1, x)
        m.tube('noir', [(x + side * .035, top + .008, z - .115), (x, top + .03, z - .045), (x, low + .005, z), (x, top + .03, z + .045), (x + side * .035, top + .008, z + .12)], .009, 6)
    picture(m, w, h, low + .003, z - .0162)


def match(m, w, h, y, z):
    """À l'écran : un match au stade."""
    def shape(color, points, layer):
        m.plate(color, [(px * w, y + py * h) for px, py in points], z - layer * .0012)

    def disc(cx, cy, r, n=16, flat=1.):
        return [(cx + r * math.cos(a) * h / w, cy + r * flat * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n + 1)[:-1]]

    def box(a, b, c, d):
        return [(a, b), (c, b), (c, d), (a, d)]

    shape('nuit', box(-.5, .6, .5, 1), 0)
    # La tribune, pleine de supporters.
    for row in range(3):
        for k in range(17):
            shape(('orange', 'blanc', 'orange', 'pelouse')[(k * 5 + row * 3) % 4], disc(-.47 + k * .058 + .029 * (row % 2), .69 + row * .07, .026, 6), 1)
    for x in (-.38, .38):
        shape('blanc', box(x - .07, .92, x + .07, .97), 1)
    shape('blanc', box(-.5, .6, .5, .635), 1)
    shape('pelouse', box(-.5, 0, .5, .6), 1)
    # Lignes en perspective.
    for line in ([(-.5, .555), (.5, .555), (.5, .565), (-.5, .565)], [(-.004, 0), (.006, 0), (.004, .56), (-.002, .56)]):
        shape('blanc', line, 2)
    shape('blanc', disc(0, .28, .2, 22, .55), 2)
    shape('pelouse', disc(0, .28, .185, 22, .53), 3)
    shape('blanc', box(-.004, .17, .005, .39), 4)
    shape('blanc', box(.4, .3, .5, .312), 2)
    shape('blanc', [(.4, .3), (.408, .3), (.43, .1), (.42, .1)], 2)
    shape('blanc', box(.42, .1, .5, .112), 2)
    for cx, cy, color, s in ((-.36, .4, 'orange', .85), (-.2, .2, 'orange', 1.1), (-.1, .42, 'blanc', .85), (.08, .16, 'orange', 1.15), (.2, .4, 'blanc', .85), (.3, .2, 'blanc', 1.05)):
        shape('noir', disc(cx, cy - .085 * s, .035 * s, 8, .35), 5)
        lean = .012 * (1 if color == 'orange' else -1)
        shape('nuit', [(cx - .014 * s, cy), (cx - .02 * s, cy - .085 * s), (cx - .008 * s, cy - .085 * s), (cx, cy - .03 * s), (cx + .012 * s, cy - .08 * s), (cx + .022 * s, cy - .075 * s), (cx + .014 * s, cy)], 6)
        shape(color, [(cx - .016 * s, cy - .005), (cx + .016 * s, cy - .005), (cx + .02 * s + lean, cy + .085 * s), (cx - .018 * s + lean, cy + .085 * s)], 7)
        shape('noir', disc(cx + lean, cy + .112 * s, .027 * s, 8), 7)
    shape('blanc', disc(.155, .11, .02, 10), 7)
    shape('noir', box(-.46, .87, -.2, .95), 3)
    shape('orange', box(-.455, .88, -.385, .94), 4)
    shape('blanc', box(-.275, .88, -.205, .94), 4)
    for x in (-.36, -.31):
        shape('blanc', box(x, .885, x + .018, .935), 4)


def clip(m, w, h, y, z):
    """À l'écran : un clip, des danseurs devant des bandes de couleur."""
    def shape(color, points, layer):
        m.plate(color, [(px * w, y + py * h) for px, py in points], z - layer * .0012)

    for k, color in enumerate(('violet', 'rose', 'orange', 'jaune', 'neon')):
        shape(color, [(-.5 + k * .2, 0), (-.3 + k * .2, 0), (-.3 + k * .2, 1), (-.5 + k * .2, 1)], 0)
    shape('jaune', [(.72 * h / w * math.cos(a) * .5, .55 + .36 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 23)[:-1]], 1)
    shape('violet', [(-.5, 0), (.5, 0), (.5, .1), (.2, .13), (-.2, .13), (-.5, .1)], 2)
    k = h / w
    for cx, s, arms in ((-.3, .72, 1), (-.15, .85, -1), (0, 1.08, 1), (.16, .85, 1), (.31, .72, -1)):
        def body(points, layer=3):
            shape('noir', [(cx + a * s * k * arms, .06 + b * s) for a, b in (points if arms > 0 else points[::-1])], layer)
        body([(-.13, 0), (-.06, 0), (.0, .3), (.1, .02), (.17, .02), (.08, .38), (.1, .6), (-.09, .6), (-.07, .36)])
        body([(.06, .52), (.24, .7), (.2, .86), (.15, .85), (.17, .71), (.05, .6)], 4)
        body([(-.08, .6), (-.06, .52), (-.23, .42), (-.27, .47)], 4)
        shape('noir', [(cx + (.01 + .065 * math.cos(a)) * s * k * arms, .06 + (.7 + .075 * math.sin(a)) * s) for a in np.linspace(0, 2 * math.pi, 11)[:-1][::arms]], 4)


def news(m, w, h, y, z):
    """À l'écran : le journal, sa présentatrice et son bandeau."""
    def shape(color, points, layer):
        m.plate(color, [(px * w, y + py * h) for px, py in points], z - layer * .0012)

    def round_(cx, cy, r, tall=1., n=14):
        return [(cx + r * math.cos(a) * h / w, cy + r * tall * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n + 1)[:-1]]

    shape('ciel', [(-.5, 0), (.5, 0), (.5, 1), (-.5, 1)], 0)
    shape('nuit', [(.02, .3), (.45, .3), (.45, .88), (.02, .88)], 1)
    # La carte : une lagune et ses bords.
    shape('ciel', [(.05, .42), (.15, .5), (.24, .44), (.34, .55), (.42, .52), (.42, .36), (.05, .36)], 2)
    shape('blanc', round_(.2, .68, .055), 2)
    shape('rouge', round_(.2, .68, .035), 3)
    shape('noir', round_(-.25, .6, .17, 1.05), 1)
    shape('marron', [(-.275, .42), (-.225, .42), (-.225, .55), (-.275, .55)], 2)
    shape('marron', round_(-.25, .6, .115, 1.2), 3)
    shape('blanc', [(-.4, .15), (-.1, .15), (-.12, .36), (-.16, .42), (-.225, .45), (-.25, .39), (-.275, .45), (-.34, .42), (-.38, .36)], 4)
    shape('rouge', [(-.5, 0), (.5, 0), (.5, .17), (-.5, .17)], 5)
    shape('blanc', [(-.33, .06), (.4, .06), (.4, .1), (-.33, .1)], 6)
    shape('blanc', [(-.46, .04), (-.38, .04), (-.38, .13), (-.46, .13)], 6)


def shelf_table(m, kit):
    """Petite console à deux plateaux, pieds de métal."""
    feet(m, 'noir', (-.37, .37), (-.01, .3), .5, .011, .018, .02)
    m.soft('chene', 0, .5, .14, .86, .04, .46, .014)
    m.soft('chene', 0, .2, .14, .78, .028, .4, .01)
    for side in (-1, 1):
        m.tube('noir', [(side * .378, .21, -.01), (side * .378, .21, .3)], .008, 6)
    m.soft('noir', -.02 if kit else .1, .228, .12, .34, .055, .24, .014, bottom=False)


def cabinet(m, w, wood, front, metal, style, slot='noir'):
    """Meuble bas pour la télé. style : 'lames', 'plein' ou 'tiroirs'."""
    side = w / 2
    if style == 'pont':
        # Deux coffres et une longue planche qui les relie.
        m.soft(wood, 0, .4, .16, w, .045, .44, .016)
        for s in (-1, 1):
            x = s * (side - .27)
            m.soft('noir', x, 0, .17, .4, .05, .34, .006, seg=1)
            m.soft(wood, x, .04, .165, .48, .365, .42, .012)
            for y in (.06, .23):
                m.soft(front, x, y, -.05, .45, .16, .02, .008, bottom=False)
                door_handle(m, metal, (x - .08, y + .12, -.058), (x + .08, y + .12, -.058), (0, 0, -.02), .006, 6)
        m.soft(wood, 0, .15, .2, w - 1., .03, .34, .008, seg=1)
        for k, color in enumerate((front, 'noir', front)):
            m.soft(color, -.18 + k * .2, .18, .2, .16, .1 - .02 * (k % 2), .22, .012, seg=1, bottom=False)
        return
    if style == 'galbe':
        # Bouts arrondis, façade entièrement lamée, socle en retrait.
        m.soft('noir', 0, 0, .18, w - .3, .06, .3, .01, seg=1)
        outline = [(-side + .2 + .2 * math.cos(a), .14 + .2 * math.sin(a)) for a in np.linspace(math.pi, math.pi * 1.5, 7)] + [(side - .2 + .2 * math.cos(a), .14 + .2 * math.sin(a)) for a in np.linspace(math.pi * 1.5, math.pi * 2, 7)]
        for low, high, color, inset in ((.05, .085, wood, 0), (.085, .405, 'noir', .022), (.405, .445, wood, 0)):
            ring = [(x * (1 - inset / side), z + inset) for x, z in outline] + [(side * (1 - inset / side), .38), (-side * (1 - inset / side), .38)]
            n = len(ring)
            m.keep(color, [(x, y, z) for y in (low, high) for x, z in ring], [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(k, n + k, n + (k + 1) % n, (k + 1) % n) for k in range(n)], angle=40)
        path = [np.array(p) for p in outline]
        for a, b in zip(path, path[1:]):
            long = np.linalg.norm(b - a)
            for t in (np.arange(.02, long, .042) / long if long > .3 else (.5,)):
                x, z = a + (b - a) * t
                m.slab(front, x * .993, .087, z + .008, .03, .316, .02, turn(y=-math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))), .006)
        for x in (-.03, .03):
            door_handle(m, metal, (x, .2, -.062), (x, .31, -.062), (0, 0, -.022), .006, 6)
        return
    feet(m, 'noir', (-side + .12, side - .12), (.0, .32), .12, .011, .02, .02)
    m.soft(wood, 0, .405, .16, w, .04, .44, .014)
    m.soft(wood, 0, .105, .16, w, .035, .44, .012)
    for x in (-side + .018, side - .018):
        m.soft(wood, x, .115, .16, .034, .31, .434, .01, seg=1)
    m.slab(wood, 0, .13, .34, w - .06, .28, .03)
    if style == 'lames':
        for x in (-.29, .29):
            m.slab(wood, x, .13, .17, .024, .28, .4)
        for s in (-1, 1):
            count = round((side - .33) / .0425)
            for k in range(count):
                m.slab(front, s * (.32 + k * .0425), .142, -.038, .034, .262, .024, chamfer=.006)
            middle = .32 + (count - 1) * .02125
            door_handle(m, metal, (s * middle - .07, .3, -.05), (s * middle + .07, .3, -.05), (0, 0, -.026), .006, 6)
        m.slab(wood, 0, .272, .17, .56, .016, .36)
        m.soft(slot, 0, .289, .12, .4, .055, .24, .014, bottom=False)
    else:
        count = 2 if w < 1.3 else 3 if style == 'tiroirs' else 4
        wide = (w - .07) / count
        for k in range(count):
            x = -w / 2 + .035 + wide * (k + .5)
            m.soft(front, x, .143, -.043, wide - .01, .26, .026, .009)
            if style == 'tiroirs' or count == 2:
                door_handle(m, metal, (x - .07, .355, -.055), (x + .07, .355, -.055), (0, 0, -.024), .006, 6)
            else:
                a = x + (wide / 2 - .045) * (1 if k % 2 == 0 else -1)
                door_handle(m, metal, (a, .24, -.055), (a, .36, -.055), (0, 0, -.024), .006, 6)


def television(inches, picture, wood='noyer', front='graphite', metal='inox', style='lames', bar=False):
    def build(m):
        if inches < 40:
            shelf_table(m, inches == 32)
            if inches == 32:
                m.ball('orange', .11, .254, -.003, .006, detail=1)
                for k, color in enumerate(('nuit', 'orange', 'blanc')):
                    m.soft(color, .27, .228 + k * .026, .12 + .008 * k, .15 - .012 * k, .025, .2, .005, bottom=False)
                m.soft('noir', .24, .541, -.0, .045, .016, .15, .006, bottom=False)
            else:
                m.lathe('blanc', smooth([(0, .228), (.06, .228), (.085, .3), (.045, .39), (.05, .41), (0, .405)], .015, 1), -.24, 0, .12, n=16)
                m.soft('noir', .3, .541, .0, .045, .016, .15, .006, turn(y=14), bottom=False)
            screen(m, inches, .618, .185, .54, picture)
            return
        cabinet(m, 1.76 if inches >= 50 else .86, wood, front, metal, style)
        if style == 'lames':
            for k, color in enumerate((front, wood, 'noir', front)):
                m.slab(color, -.09 + k * .034, .14, .14, .029, .105 + .01 * (k % 2), .16)
        if bar:
            m.soft('noir', 0, .446, .02, .74 if inches < 60 else 1., .05, .075, .02)
        screen(m, inches, .5155, .19, .445, picture, .36 if inches < 80 else .4)
    return build


for size, *choice in ((24, news), (32, match), (40, clip, 'noyer', 'graphite', 'inox', 'plein'), (50, match, 'chene', 'blanc'), (55, lambda *a: evening(*a, cloud='lumiere'), 'noyer', 'graphite', 'inox', 'lames', True),
                      (58, news, 'noyer', 'graphite', 'inox', 'plein'), (65, match, 'noyer', 'graphite', 'laiton', 'tiroirs', True), (75, clip, 'noyer', 'graphite', 'laiton', 'galbe', True),
                      (85, lambda *a: evening(*a, cloud='lumiere'), 'noyer', 'graphite', 'laiton', 'pont', True)):
    ALL[f'tv_{size}'] = television(size, *choice)


@item
def giant_tv(m):
    """98 pouces sur un long meuble bas, deux enceintes de part et d'autre."""
    m.soft('noyer', 0, .1, .12, 2.8, .32, .5, .02)
    m.soft('laiton', 0, .06, .12, 2.6, .05, .4, .006)
    for x in (-.925, 0, .925):
        m.soft('noir', x, .135, -.135, .9, .25, .03, .01)
        door_handle(m, 'laiton', (x - .15, .345, -.15), (x + .15, .345, -.15), (0, 0, -.02), .006, 6)
    m.soft('noir', 0, .5, .2, 2.23, 1.28, .05, .014)
    m.slab('ecran', 0, .515, .176, 2.2, 1.25, .004, chamfer=.001)
    evening(m, 2.17, 1.22, .53, .172, 'lumiere')
    for x in (-.7, .7):
        m.soft('graphite', x, .415, .2, .3, .1, .16, .015)
    m.soft('graphite', 0, .42, -.02, 1.3, .07, .1, .03)
    for x in (-1.25, 1.25):
        m.soft('noir', x, .42, .12, .16, .62, .2, .025)
        for y, r in ((.55, .056), (.74, .056), (.92, .036)):
            speaker_cone(m, x, y, .021, r)


def speaker_cone(m, x, y, z, r, ring='graphite', cone='graphite', n=16):
    """Haut-parleur : un jonc, un cône creux et son dôme, face au joueur."""
    m.lathe(ring, smooth([(r, 0), (r, .01), (r * .84, .01), (r * .8, .002)], .002, 1), x, y, z, turn(x=-90), n)
    m.lathe(cone, [(r * .82, .004), (r * .4, .0015), (r * .32, .007), (0, .01)], x, y, z, turn(x=-90), n)


@item
def lounge_chair(m):
    """Fauteuil pivotant : une coque enveloppante sur un pied de laiton."""
    m.lathe('laiton', smooth([(.3, 0), (.3, .02), (.1, .035), (.045, .07), (.04, .22)], .015, 1), n=28)
    m.soft('emeraude', 0, .19, -.03, .74, .16, .68, .07, cells=(2, 1, 2))

    # La coque : un U d'épaisseur ronde, plus haut derrière.
    rows = []
    for t in np.linspace(-1, 1, 15):
        a = t * 2.0
        depth, high = math.cos(a), .5 + .4 * max(0, math.cos(a * .62)) ** 1.6
        cx, cz = .37 * math.sin(a) * (1 if abs(a) < 1.57 else 1), .06 + .27 * depth - (.0 if depth > 0 else .22 * (abs(a) - 1.57))
        nx, nz = math.sin(a), max(0., depth)
        k = math.hypot(nx, nz) or 1
        nx, nz = nx / k, nz / k
        lean = .08 * max(0, depth)
        section = [(-.055, .22), (-.065, .4), (-.055, high - .06), (-.02, high - .008), (.03, high - .004), (.065, high - .05), (.07, .4), (.05, .22)]
        rows.append([(cx + nx * o, y, cz + nz * o + lean * (y - .22) / .5) for o, y in section])
    n = len(rows[0])
    points = [p for row in rows for p in row]
    faces = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(rows) - 1) for j in range(n)]
    faces += [tuple(range(n))[::-1], tuple((len(rows) - 1) * n + j for j in range(n))]
    m.keep('emeraude', points, faces, angle=70)
    m.seat('emeraude', 0, .33, -.07, .6, .14, .6, .055, .025, cells=(3, 1, 3))
    plump(m, 'emeraude', 0, .45, .2, .54, .4, .13, 13)
    m.pillow('laiton', 0, .47, .08, .4, .27, .13, turn(x=18))


@item
def hifi(m):
    """Platine sur son ampli, entre deux colonnes."""
    m.soft('noyer', 0, .06, .1, 1.05, .5, .46, .02)
    for x in (-.45, .45):
        m.soft('noir', x, .03, .1, .06, .04, .36, .01)
    m.soft('noir', 0, .1, -.13, .99, .42, .022, .008)
    m.soft('laiton', 0, .31, -.143, .97, .01, .008, .003)
    for x, r in ((-.32, .032), (-.12, .032), (.12, .046), (.36, .024)):
        m.lathe('laiton', smooth([(r, 0), (r * .9, .025), (0, .025)], .005, 1), x, .42, -.14, turn(x=-90), 16)
        m.slab('noir', x, .42 + r * .3, -.166, .005, r * .5, .003, chamfer=0)
    panel(m, 'lumiere', 0, .22, .44, .07, -.1425, .012)
    m.plate('rouge', [(.06, .19), (.065, .19), (.085, .25), (.08, .25)], -.1435)
    for k in range(5):
        m.slab('noir', -.16 + k * .08, .235, -.1435, .004, .014, .001, chamfer=0)
    m.soft('graphite', 0, .56, .1, .5, .065, .38, .018)
    m.lathe('noir', smooth([(.165, .625), (.165, .645), (.158, .647), (.055, .645)], .003, 1), -.03, 0, .1, n=28)
    for r in (.135, .11, .085):
        m.tube('graphite', [(-.03 + r * math.cos(a), .6455, .1 + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 25)[:-1]], .0015, 3, closed=True)
    m.lathe('rouge', [(.055, .645), (.055, .6485), (0, .6485)], -.03, 0, .1, n=18)
    m.ball('chrome', -.03, .65, .1, .006, detail=1)
    m.lathe('chrome', smooth([(.024, .625), (.024, .66), (0, .662)], .005, 1), .195, 0, .23, n=12)
    m.tube('chrome', [(.195, .668, .26), (.195, .668, .2), (.18, .668, .05), (.12, .66, .015)], [.012, .006, .006, .01], 6)
    for x in (-.8, .8):
        m.soft('noir', x, .03, .08, .3, 1.2, .36, .03)
        m.soft('noyer', x, .055, -.102, .275, 1.15, .02, .012)
        for y, r in ((.28, .11), (.6, .11), (.88, .07), (1.07, .035)):
            speaker_cone(m, x, y, -.112, r + .01, 'laiton', n=18)


def leaves(m, x, y, z, reach=.2, lift=.22, count=8, wide=.03, seed=0, color='feuille', droop=.35):
    """Une touffe de feuilles arquées, chacune en deux pans."""
    rng = np.random.default_rng(seed)
    for k in range(count):
        a, far, up = k * 2.4 + seed, reach * rng.uniform(.75, 1.), lift * rng.uniform(.7, 1.)
        c, s = math.cos(a), math.sin(a)
        side = np.array((-s, 0, c)) * wide
        base = np.array((x + .01 * c, y, z + .01 * s))
        knee = base + (c * far * .55, up, s * far * .55)
        tip = base + (c * far, up * (1 - droop), s * far)
        m.tube(color, [base, base + (c * far * .16, up * .5, s * far * .16)], .003, 3)
        low = base + (c * far * .14, up * .42, s * far * .14)
        m.blade(color, low, knee + side, tip, knee - side)


def vase(m, color, x, y, z, r, h, n=16):
    """Vase rond à col étroit, l'intérieur sombre compris."""
    m.lathe(color, smooth([(0, 0), (r * .62, 0), (r, h * .42), (r * .42, h * .86), (r * .5, h), (r * .4, h), (r * .32, h * .88), (0, h * .86)], r * .16, 1), x, y, z, n=n)


def books(m, colors, x, y, z, width, tall=(.2, .3), deep=.2, seed=0, lean=True):
    """Une rangée de livres aux dos ronds ; le dernier s'appuie sur les autres."""
    rng = np.random.default_rng(seed)
    end, last = x + width, None
    while x < end - .03:
        w, h = rng.uniform(.03, .055), rng.uniform(*tall)
        choice = colors[rng.integers(len(colors))]
        choice = colors[(colors.index(choice) + 1) % len(colors)] if choice == last else choice
        last = choice
        if lean and x + w * 2.3 > end:
            m.slab(choice, x + .035, y + .003, z, w * .9, h * .94, deep, turn(z=9), .005)
            break
        m.slab(choice, x + w / 2, y, z + rng.uniform(-.012, .012), w * .95, h, deep, chamfer=.005)
        x += w


def bowl(m, color, x, y, z, r, h, n=18):
    m.lathe(color, smooth([(0, 0), (r * .45, 0), (r * .85, h * .5), (r, h), (r * .93, h), (r * .75, h * .5), (r * .4, h * .2), (0, h * .16)], r * .06, 1), x, y, z, n=n)


def fruit(m, colors, x, y, z, r, spread):
    for k, color in enumerate(colors):
        a = k * 2 * math.pi / max(1, len(colors) - 1)
        out = 0 if k == len(colors) - 1 else spread
        m.ball(color, x + out * math.cos(a), y + (r * .9 if not out else 0), z + out * math.sin(a), r, .95, detail=2 if len(colors) < 6 else 1)


@item
def library(m):
    """Bibliothèque murale éclairée, trois travées."""
    m.slab('noyer', 0, 0, .3, 1.94, 2.1, .03)
    m.soft('noyer', 0, 0, .14, 1.96, .07, .35, .012, seg=1)
    m.soft('noyer', 0, 2.08, .14, 1.98, .06, .38, .02)
    for x in (-.96, -.32, .32, .96):
        m.soft('noyer', x, .06, .135, .045, 2.03, .34, .01, seg=1)
    colors, cell = ['nuit', 'rubis', 'lin', 'emeraude', 'cognac', 'blanc', 'graphite'], 0
    for row, y in enumerate((.075, .47, .88, 1.29, 1.7)):
        if row:
            m.slab('noyer', 0, y - .035, .14, 1.9, .035, .33, chamfer=.004)
        m.slab('lumiere', 0, y + .345, .26, 1.86, .012, .02, chamfer=0)
        for column in range(3):
            left = -.93 + column * .64
            cell += 1
            if (row + column) % 4 == 2:
                if column == 1:
                    vase(m, 'laiton', left + .15, y, .13, .09, .24, 14)
                    m.slab('cognac', left + .4, y, .12, .2, .03, .2, turn(y=8), .004)
                    m.slab('lin', left + .4, y + .031, .12, .18, .028, .18, turn(y=-6), .004)
                else:
                    vase(m, 'blanc', left + .42, y, .13, .08, .22, 14)
                    books(m, colors, left, y, .11, .26, (.2, .29), .2, cell)
                continue
            books(m, colors, left, y, .11, .56 if cell % 2 else .46, (.2, .3), .2, cell)


@item
def marble_table(m):
    """Deux tables rondes : marbre sur cage de laiton, noyer sur tambour noir."""
    for y, r in ((.012, .3), (.35, .3)):
        m.tube('laiton', [(-.35 + r * math.cos(a), y, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 25)[:-1]], .012, 6, closed=True)
    for k in range(12):
        a = 2 * math.pi * k / 12
        m.tube('laiton', [(-.35 + .3 * math.cos(a), .012, .3 * math.sin(a)), (-.35 + .3 * math.cos(a + .52), .35, .3 * math.sin(a + .52))], .008, 5)
    m.lathe('marbre', smooth([(0, .36), (.43, .36), (.45, .39), (.44, .42), (0, .42)], .012, 2), -.35, n=36)
    m.lathe('noir', smooth([(.2, 0), (.235, .15), (.2, .31)], .06, 2), .5, z=.08, n=24)
    m.lathe('noyer', smooth([(0, .3), (.31, .3), (.33, .33), (.32, .35), (0, .35)], .01, 1), .5, z=.08, n=30)
    m.soft('nuit', -.42, .42, .1, .3, .03, .22, .005, turn(y=14), bottom=False)
    m.soft('blanc', -.42, .45, .1, .26, .025, .19, .005, turn(y=4), bottom=False)
    bowl(m, 'laiton', -.2, .42, -.14, .1, .06)
    vase(m, 'blanc', .52, .35, .1, .08, .21)
    leaves(m, .52, .54, .1, .19, .14, 9, .03, 1)


@item
def projector(m):
    """La toile tendue sur son trépied, le projecteur devant."""
    m.tube('graphite', [(-.8, 2.045, .4), (.8, 2.045, .4)], .034, 12)
    for x in (-1, 1):
        m.lathe('noir', smooth([(.036, 0), (.03, .012), (0, .012)], .004, 1), x * .797, 2.045, .4, turn(z=-90 * x), 12)
    m.slab('blanc', 0, .93, .4, 1.56, 1.1, .012, chamfer=.002)
    m.soft('noir', 0, .885, .4, 1.6, .05, .026, .01)
    evening(m, 1.44, .96, 1., .3925, 'lumiere')
    for x in (-.72, .72):
        side = math.copysign(1, x)
        m.tube('graphite', [(x, .06, .425), (x, 2.05, .425)], .013, 8)
        for z in (.16, .49):
            m.tube('graphite', [(x, .22, .425), (x + side * .02, .012, z)], .011, 6)
        m.soft('noir', x, .2, .425, .04, .06, .04, .01)
    m.soft('chene', 0, .38, -.22, .44, .03, .34, .012)
    feet(m, 'noir', (-.16, .16), (-.33, -.11), .38, .009, .014, .02)
    m.soft('blanc', 0, .418, -.22, .3, .1, .24, .032)
    for x in (-.11, .11):
        for z in (-.3, -.14):
            m.lathe('noir', [(.014, 0), (.014, .012)], x, .408, z, n=8)
    # L'objectif regarde la toile.
    m.lathe('noir', smooth([(.046, 0), (.044, .022), (.034, .022), (.03, .012)], .004, 1), .06, .468, -.1, turn(x=90), 18)
    m.lathe('ecran', [(.032, .012), (.02, .018), (0, .02)], .06, .468, -.1, turn(x=90), 16)
    for k in range(4):
        m.slab('noir', -.08, .445 + k * .014, -.341, .09, .005, .003, chamfer=0)
    m.ball('noir', .08, .519, -.24, .016, .3, detail=1)


@item
def speaker(m):
    """Enceinte nomade à poignée, sur sa sellette."""
    m.soft('chene', 0, .46, 0, .5, .04, .4, .014)
    feet(m, 'noir', (-.19, .19), (-.14, .14), .46, .01, .017, .02)
    m.soft('noir', 0, .505, 0, .43, .29, .23, .085, cells=(2, 2, 1), seg=3)
    m.soft('graphite', 0, .565, -.106, .36, .17, .026, .012, seg=1)
    for x in (-.093, .093):
        speaker_cone(m, x, .65, -.12, .083, 'orange', 'graphite', 22)
        m.ball('noir', x, .65, -.128, .022, .9, sz=.5)
    m.tube('orange', [(-.165, .74, 0), (-.172, .85, 0), (-.13, .92, 0), (.13, .92, 0), (.172, .85, 0), (.165, .74, 0)], .013, 8)
    m.tube('noir', [(-.08, .92, 0), (.08, .92, 0)], .018, 8)
    for k in range(4):
        m.lathe('graphite', [(.012, 0), (.01, .006), (0, .007)], -.06 + k * .04, .792, -.02, n=8)


@item
def home_cinema(m):
    """Ampli, barre de son, caisson et deux colonnes satellites."""
    feet(m, 'noir', (-.46, .46), (.0, .29), .1, .011, .018, .015)
    m.soft('noyer', 0, .08, .14, 1.1, .34, .42, .016)
    m.slab('noir', 0, .11, -.068, 1.04, .28, .006, chamfer=0)
    for k in range(3):
        m.soft('graphite', -.345 + k * .345, .12, -.076, .335, .262, .02, .008)
    m.soft('noir', -.02, .42, .0, 1.02, .07, .1, .032, seg=3)
    for x in (-.42, -.3, .26, .38):
        m.lathe('graphite', [(.022, 0), (.012, .003), (0, .001)], x, .455, -.05, turn(x=-90), 12)
    m.soft('graphite', -.27, .425, .2, .42, .085, .24, .012)
    panel(m, 'neon', -.3, .475, .13, .022, .0785, .006)
    m.lathe('noir', smooth([(.024, 0), (.02, .02), (0, .02)], .005, 1), -.12, .472, .08, turn(x=-90), 14)
    m.soft('noir', .33, .42, .2, .34, .34, .3, .035)
    speaker_cone(m, .33, .59, .05, .13, 'graphite', 'graphite', 24)
    for x in (-.82, .82):
        m.lathe('noir', smooth([(.13, 0), (.13, .012), (.03, .03), (.014, .06), (.012, .9)], .01, 1), x, z=.12, n=20)
        m.soft('noir', x, .88, .12, .125, .32, .12, .03)
        for y, r in ((.98, .046), (1.1, .036)):
            speaker_cone(m, x, y, .061, r, n=14)


@item
def game_console(m):
    """Console et sa manette, la télé allumée sur un meuble blanc."""
    feet(m, 'noir', (-.34, .34), (.0, .3), .11, .012, .02, .015)
    m.soft('blanc', 0, .1, .16, .86, .34, .44, .022)
    m.slab('noir', 0, .13, -.061, .8, .28, .004, chamfer=0)
    for x in (-.198, .198):
        m.soft('graphite', x, .14, -.066, .388, .26, .02, .008)
        m.soft('noir', x, .372, -.077, .12, .012, .008, .003)
    screen(m, 32, .53, .2, .435, clip)
    # La console, une lame blanche galbée autour d'un cœur noir.
    for side in (-1, 1):
        m.soft('blanc', -.3 + side * .034, .46, .02, .02, .27, .2, .009, turn(z=-side * 2), cells=(1, 3, 1), form=lambda p: (p[0] + side * .012 * (p[1] / .13) ** 2, p[1], p[2]))
    m.soft('noir', -.3, .455, .02, .05, .25, .18, .012)
    m.soft('noir', -.3, .44, .02, .13, .02, .13, .008)
    for side in (-1, 1):
        m.slab('neon', -.3 + side * .018, .5, -.0715, .005, .16, .002, chamfer=0)
    for x, color, yaw in ((.1, 'blanc', 14), (.31, 'noir', -16)):
        rot = turn(y=yaw)
        body = lambda p: (p[0], p[1] - .01 * (abs(p[0]) / .08) ** 2, p[2] - .035 * (abs(p[0]) / .08) ** 2 + .02)
        m.soft(color, x, .446, -.0, .165, .032, .075, .015, rot, cells=(4, 1, 1), form=body, bottom=False)
        for a in (-1, 1):
            p = rot @ np.array((a * .035, 0, -.0)) + (x, .47, .0)
            m.lathe('graphite', smooth([(.007, 0), (.007, .01), (.013, .013), (.012, .02), (0, .019)], .002, 1), *p, n=10)
            p = rot @ np.array((a * .058, 0, .03)) + (x, .474, .0)
            m.ball('neon' if a > 0 else 'graphite', *p, .008, .5, detail=1)


@item
def pouf(m):
    """Pouf rond en cuir, quartiers bombés et coutures claires."""
    n = 36

    def puff(p):
        a = math.atan2(p[2], p[0]) * 9
        bulge = 1 + .06 * (abs(math.cos(a / 2)) - .75) * math.sin(math.pi * min(1, max(0, p[1] / .42)))
        return p[0] * bulge, p[1], p[2] * bulge
    m.lathe('orange', smooth([(0, 0), (.27, 0), (.385, .12), (.385, .26), (.3, .39), (.1, .425), (0, .42)], .1, 3), n=n, form=puff, angle=70)
    for k in range(9):
        a = (k + .5) * 2 * math.pi / 9
        m.tube('laiton', [((r + .004) * math.cos(a), h, (r + .004) * math.sin(a)) for r, h in ((.29, .015), (.355, .08), (.379, .14), (.383, .2), (.373, .27), (.335, .34), (.27, .39), (.17, .418), (.05, .426))], .007, 5)
    m.lathe('laiton', smooth([(.05, .412), (.04, .43), (0, .433)], .006, 1), n=14)


@item
def coffee_table(m):
    """Table basse en chêne, son plateau du bas et sa coupe de fruits."""
    m.soft('chene', 0, .36, 0, .92, .045, .56, .018)
    feet(m, 'noir', (-.38, .38), (-.21, .21), .37, .012, .02, .03)
    m.soft('chene', 0, .14, 0, .78, .026, .42, .01)
    m.soft('rouge', -.2, .166, 0, .24, .032, .18, .006, turn(y=8), bottom=False)
    m.soft('blanc', -.2, .198, 0, .21, .025, .16, .005, turn(y=-6), bottom=False)
    bowl(m, 'blanc', .15, .405, 0, .13, .05)
    fruit(m, ('orange', 'jaune', 'feuille', 'orange'), .15, .438, 0, .034, .045)


@item
def trunk_table(m):
    """Malle de voyage : sangles, coins de laiton et serrure."""
    m.soft('marron', 0, .055, 0, .89, .255, .55, .02)
    m.soft('marron', 0, .315, 0, .89, .105, .55, .035, cells=(2, 1, 2), crown=.006)
    m.soft('noyer', 0, .3, 0, .9, .022, .558, .006)
    for x in (-.28, .28):
        m.soft('noyer', x, .056, 0, .062, .371, .566, .012, seg=1)
        for y in (.25, .345):
            m.soft('laiton', x, y, -.285, .044, .036, .01, .004)
    m.soft('laiton', 0, .27, -.279, .11, .09, .012, .006)
    m.lathe('noyer', [(.012, 0), (.011, .003), (0, .003)], 0, .315, -.286, turn(x=-90), 10)
    for x in (-.43, .43):
        for z in (-.262, .262):
            for y in (.055, .375):
                m.soft('laiton', x, y, z, .062, .05, .055, .014, seg=1)
        m.tube('noyer', [(x * 1.03, .2, -.08), (x * 1.06, .22, -.05), (x * 1.06, .22, .05), (x * 1.03, .2, .08)], .012, 6)
    m.soft('rouge', -.1, .428, .04, .22, .028, .17, .005, turn(y=-12), bottom=False)
    m.soft('blanc', -.1, .456, .04, .2, .024, .15, .005, turn(y=6), bottom=False)
    m.lathe('orange', smooth([(0, 0), (.045, 0), (.052, .1), (.045, .1), (.04, .02), (0, .018)], .006, 1), .13, .428, -.02, n=18)
    m.tube('orange', [(.178, .51, -.02), (.205, .505, -.02), (.205, .46, -.02), (.176, .455, -.02)], .006, 6)


@item
def round_tables(m):
    """Deux tables rondes en bois, l'une plus basse que l'autre."""
    for x, z, r, h in ((-.28, .06, .42, .44), (.42, -.1, .32, .34)):
        m.lathe('chene', smooth([(0, h - .036), (r - .02, h - .036), (r, h - .014), (r - .008, h), (0, h)], .008, 1), x, 0, z, n=36)
        m.lathe('noir', [(r * .62, h - .055), (r * .62, h - .034)], x, 0, z, n=24)
        for k in range(3):
            a = k * 2 * math.pi / 3 + .5
            m.tube('noir', [(x + r * .84 * math.cos(a), 0, z + r * .84 * math.sin(a)), (x + r * .58 * math.cos(a), h - .036, z + r * .58 * math.sin(a))], [.011, .02], 8)
    vase(m, 'blanc', -.3, .44, .1, .085, .18)
    leaves(m, -.3, .6, .1, .17, .14, 9, .028, 2)
    m.soft('ciel', .42, .34, -.12, .2, .03, .15, .005, turn(y=20), bottom=False)


@item
def carved_table(m):
    """Plateau ovale porté par deux éléphants sculptés."""
    for side in (-1, 1):
        c, before, x = 'acajou', len(m.parts), side * .45
        f = -side
        m.ball(c, x, .255, 0, .15, sx=1.25, sy=.92, sz=.92, detail=3)
        m.ball(c, x - f * .17, .29, 0, .1, detail=3)
        for a, b in ((-.1, .085), (-.1, -.085), (.12, .085), (.12, -.085)):
            m.tube(c, [(x + a, 0, b), (x + a, .06, b), (x + a, .24, b * .85)], [.055, .047, .06], 10)
        m.tube(c, [(x - f * .22, .3, 0), (x - f * .3, .22, 0), (x - f * .32, .13, 0), (x - f * .29, .06, 0), (x - f * .25, .07, 0)], [.06, .044, .034, .027, .024], 10)
        for b in (-1, 1):
            m.ball(c, x - f * .13, .28, b * .1, .09, sx=.8, sy=1.05, sz=.25, detail=3, rot=turn(y=b * f * -24))
        m.tube(c, [(x, .36, 0), (x, .415, 0)], [.1, .13], 12)
        m.fuse(c, len(m.parts) - before, .011, 1100, 4)
    for side in (-1, 1):
        for b in (-1, 1):
            m.tube('blanc', [(side * .66, .24, b * .045), (side * .71, .2, b * .055), (side * .735, .215, b * .055)], [.011, .009, .003], 6)
    m.lathe('acajou', smooth([(0, .4), (.76, .4), (.84, .43), (.82, .458), (0, .46)], .015, 2), n=40, sz=.56)
    m.lathe('laiton', [(.712, .458), (.7, .4635), (.67, .4635), (.658, .458)], n=40, sz=.56)
    bowl(m, 'laiton', 0, .46, 0, .18, .065, 22)
    fruit(m, ('orange', 'jaune', 'orange', 'jaune', 'orange'), 0, .52, 0, .044, .068)


@item
def shelf(m):
    """Étagère ouverte, cinq tablettes."""
    for x in (-.4, .4):
        for z in (.0, .28):
            m.tube('noir', [(x, 0, z), (x, 1.795, z)], .015, 8)
        for y in (.06, 1.75):
            m.tube('noir', [(x, y, 0), (x, y, .28)], .01, 6)
    colors = ['rouge', 'ciel', 'jaune', 'emeraude', 'blanc', 'nuit', 'orange']
    for k in range(5):
        y = .08 + k * .42
        m.soft('chene', 0, y, .14, .84, .03, .32, .01)
        if k < 4:
            books(m, colors, -.37, y + .03, .14, .46 if k % 2 else .66, (.2, .3), .2, k + 3)
        if k % 2:
            vase(m, 'laiton' if k == 1 else 'orange', .25, y + .03, .14, .095, .22)


@item
def room_screen(m):
    """Paravent en trois panneaux de toile tendue, brins d'osier devant."""
    for x, angle in ((-.6, 18), (0, -18), (.6, 18)):
        rot = turn(y=angle)
        at = np.array((x, 0, .12))
        for a in (-.285, .285):
            p = rot @ np.array([a, 0, 0]) + at
            m.soft('noyer', *p, .036, 1.75, .036, .01, rot, seg=1)
        for y in (.1, .88, 1.67):
            m.soft('noyer', *(at + (0, y, 0)), .55, .04, .026, .008, rot)
        for y0, y1 in ((.13, .9), (.91, 1.69)):
            m.slab('lin', *(at + (0, y0, 0)), .54, y1 - y0, .006, rot, 0)
            for k in range(-3, 4):
                p = [rot @ np.array([k * .073, y, -.009]) + at for y in (y0, y1)]
                m.tube('osier', p, .006, 5)
            p = [rot @ np.array([a, (y0 + y1) / 2, -.014]) + at for a in (-.27, .27)]
            m.tube('osier', p, .006, 5)


@item
def sideboard(m):
    """Buffet à portes cannelées ; dessus : vase, cadres et lampe."""
    feet(m, 'laiton', (-.78, .78), (.02, .34), .17, .011, .02, .015)
    m.soft('noyer', 0, .16, .18, 1.8, .62, .44, .018)
    for k in range(3):
        x = -.59 + k * .59
        if k == 1:
            for j in range(3):
                m.soft('chene', x, .2 + j * .182, -.046, .565, .174, .022, .008)
                m.ball('laiton', x, .287 + j * .182, -.066, .014, detail=1)
        else:
            m.soft('osier', x, .2, -.044, .565, .54, .018, .006, seg=1)
            for j in range(13):
                m.slab('osier', x - .258 + j * .043, .21, -.057, .033, .52, .014, chamfer=.006)
            side = 1 if k == 0 else -1
            door_handle(m, 'laiton', (x + side * .255, .42, -.062), (x + side * .255, .56, -.062), (0, 0, -.018), .007, 6)
    vase(m, 'blanc', -.6, .78, .18, .13, .3, 20)
    m.lathe('laiton', smooth([(0, 0), (.075, 0), (.075, .015), (.02, .03), (.014, .1), (.03, .15), (.012, .2), (.01, .27)], .01, 1), .6, .78, .18, n=16)
    m.lathe('lumiere', [(.13, .235), (.142, .235), (.146, .242), (.102, .432), (.096, .438), (0, .44)], .6, .78, .18, n=22)
    for x, w, h, z, color in ((-.12, .3, .4, .31, 'ciel'), (.14, .2, .28, .26, 'orange')):
        rot = turn(x=7)
        m.soft('noir', x, .78, z, w, h, .02, .006, rot, seg=1)
        for tint, a, lift in ((color, .84, .0115), ('blanc', .4, .013)):
            p = rot @ np.array((0, 0, -lift)) + (x, .78 + h / 2, z)
            m.plate(tint, [(-w * a / 2, -h * a / 2), (w * a / 2, -h * a / 2), (w * a / 2, h * a / 2), (-w * a / 2, h * a / 2)], 0, p, rot)


def board(m, color, outline, front, back, angle=30):
    """Planche découpée : un contour (x, y) dans le sens direct, et son épaisseur."""
    n = len(outline)
    points = [(x, y, front) for x, y in outline] + [(x, y, back) for x, y in outline]
    m.keep(color, points, [tuple(range(n))[::-1], tuple(range(n, 2 * n))] + [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)], angle=angle)


def wheel(m, color, x, y, z, r, half=.012, n=14):
    """Roue pleine, d'axe gauche-droite."""
    m.lathe(color, smooth([(0, -half), (r, -half), (r, half), (0, half)], half * .5, 1), x, y, z, turn(z=90), n)


def veins(m, top, lines, color='veine'):
    """Fins rubans sur un plan de marbre. lines : (x, z, longueur, dérive)."""
    for seed, (x, z, along, across) in enumerate(lines):
        rng = np.random.default_rng(seed)
        line = [(x + along * t, z + across * t + rng.uniform(-.03, .03)) for t in np.linspace(0, 1, 7)]
        for a, b in zip(line, line[1:]):
            m.keep(color, [(a[0], top, a[1] - .003), (a[0], top, a[1] + .003), (b[0], top, b[1] + .003), (b[0], top, b[1] - .003)], [(0, 1, 2, 3)])


# ---------------------------------------------------------------- Chambre

def garment(m, color, x, top, z, h, deep=.36, thick=.036, bar=None, cells=4):
    """Un vêtement sur son cintre, vu de côté : épaules tombantes, bas plus large."""
    def form(p):
        up = p[1] / (h / 2)
        shoulder = max(0, up - .55) / .45
        return p[0] * (1 + .25 * max(0, -up)), p[1], p[2] * (.92 - .5 * shoulder ** 1.3 + .1 * max(0, -up))
    m.soft(color, x, top - h, z, thick, h, deep, thick * .42, cells=(1, cells, 1), form=form, seg=1)
    if bar:
        m.tube(bar, [(x, top - .01, z), (x, top + .03, z), (x, top + .055, z + .012)], .005, 4)


def shoes(m, color, x, y, z, seg=1):
    for a in (-.05, .05):
        if not seg:
            m.slab(color, x + a, y, z, .075, .06, .23, chamfer=.022)
            continue
        m.soft(color, x + a, y, z, .078, .075, .24, .03, form=lambda p: (p[0] * (1 - .25 * max(0, p[2] / .12)), p[1] - .025 * max(0, -p[2] / .12) * max(0, p[1] / .0375), p[2]), cells=(1, 1, seg), seg=seg)


@item
def dressing(m):
    """Dressing éclairé : deux penderies, une colonne de chaussures."""
    m.slab('noyer', 0, 0, .33, 2.94, 2.2, .03, chamfer=0)
    m.soft('noyer', 0, 2.15, .1, 2.94, .06, .5, .016)
    m.soft('noyer', 0, 0, .1, 2.94, .085, .5, .012)
    for x in (-1.45, -.5, .5, 1.45):
        m.slab('noyer', x, .06, .1, .042, 2.12, .49)
        m.slab('lumiere', x + (.027 if x < 1 else -.027), .1, .27, .012, 2.03, .012, chamfer=0)
    colors, rng = ['blanc', 'nuit', 'lin', 'rubis', 'emeraude', 'graphite', 'cognac'], np.random.default_rng(3)
    for s, (left, right) in enumerate(((-1.42, -.54), (.54, 1.42))):
        m.tube('laiton', [(left, 1.98, .08), (right, 1.98, .08)], .013, 8)
        for k in range(9):
            garment(m, colors[(k * 3 + s * 2) % 7], left + .1 + k * .085, 1.95, .08, rng.uniform(.62, .98), .37, .042, cells=2)
        for y in (.095, .375):
            m.soft('chene', (left + right) / 2, y, .08, .87, .265, .42, .012)
            m.soft('chene', (left + right) / 2, y + .025, -.128, .8, .215, .012, .005, bottom=False)
            door_handle(m, 'laiton', ((left + right) / 2 - .11, y + .19, -.134), ((left + right) / 2 + .11, y + .19, -.134), (0, 0, -.02), .006, 6)
    for y in (.45, .8, 1.15, 1.5, 1.85):
        m.slab('noyer', 0, y - .03, .1, .96, .03, .46, chamfer=.004)
        for k in range(3):
            x = -.3 + k * .3
            if y < .9:
                # Sacs à main.
                color = ('cognac', 'noir', 'rubis')[(k + int(y * 2)) % 3]
                m.soft(color, x, y, .02, .21, .15, .11, .025, form=lambda p: (p[0] * (1 - .12 * p[1] / .075), p[1], p[2] * (1 - .25 * p[1] / .075)), bottom=False)
                m.tube(color, [(x - .05, y + .14, .02), (x - .045, y + .2, .02), (x, y + .225, .02), (x + .045, y + .2, .02), (x + .05, y + .14, .02)], .007, 5)
                m.slab('laiton', x, y + .085, -.034, .03, .022, .006, chamfer=0)
            else:
                shoes(m, ('blanc', 'cognac', 'noir')[(k + int(y * 3)) % 3], x, y, .0, 0)
    for k, color in enumerate(('noir', 'cognac', 'blanc')):
        m.soft(color, -.3 + k * .3, .09, .02, .25, .13, .3, .01, seg=1)
        m.soft(color, -.3 + k * .3, .2, .02, .265, .05, .315, .01, seg=1, bottom=False)


def flask(m, color, x, y, z, r, h):
    """Flacon de parfum et son bouchon."""
    m.lathe(color, smooth([(0, 0), (r, 0), (r, h * .62), (r * .4, h * .7), (r * .4, h * .76), (r * .55, h * .76), (r * .55, h), (0, h)], r * .15, 1), x, y, z, n=12)


def round_mirror(m, frame, x, y, z, r, thick=.03, n=32):
    m.tube(frame, [(x + r * math.cos(a), y + r * math.sin(a), z) for a in np.linspace(0, 2 * math.pi, n + 1)[:-1]], thick / 2, 7, closed=True)
    m.lathe(frame, [(r, .006), (0, .006)], x, y, z, turn(x=90), n)
    m.lathe('miroir', [(r, .003), (0, .003)], x, y, z, turn(x=-90), n)


@item
def vanity(m):
    """Coiffeuse de star : miroir rond cerné d'ampoules et tabouret."""
    m.soft('blanc', 0, .62, .16, .94, .14, .5, .022)
    for x in (-.225, .225):
        m.soft('blanc', x, .64, -.095, .43, .1, .016, .006, bottom=False)
        door_handle(m, 'laiton', (x - .06, .69, -.102), (x + .06, .69, -.102), (0, 0, -.016), .005, 6)
    feet(m, 'laiton', (-.4, .4), (-.03, .35), .63, .009, .017, .02)
    for x in (-.2, .2):
        m.tube('laiton', [(x, .75, .39), (x * 1.05, .92, .4)], .011, 6)
    round_mirror(m, 'laiton', 0, 1.18, .4, .352, .036)
    for k in range(12):
        a = 2 * math.pi * k / 12
        m.ball('lumiere', .352 * math.cos(a), 1.18 + .352 * math.sin(a), .372, .024, detail=1)
    for x, r, h, color in ((-.3, .032, .13, 'rubis'), (-.21, .026, .09, 'laiton'), (.27, .04, .075, 'lin'), (.36, .022, .15, 'nuit')):
        flask(m, color, x, .76, .12, r, h)
    m.lathe('laiton', smooth([(.17, 0), (.17, .015), (.05, .035), (.022, .08), (.018, .3), (.06, .4)], .012, 1), 0, z=-.28, n=22)
    m.lathe('rubis', smooth([(0, .39), (.2, .39), (.225, .445), (.19, .505), (0, .515)], .03, 2), 0, z=-.28, n=26)
    m.tube('laiton', [(.212 * math.cos(a), .408, -.28 + .212 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 23)[:-1]], .006, 5, closed=True)


@item
def vanity_small(m):
    """Coiffeuse simple, en bois et blanc."""
    m.soft('blanc', 0, .62, .16, .88, .14, .42, .02)
    m.soft('blanc', 0, .642, -.054, .8, .096, .016, .006, bottom=False)
    feet(m, 'chene', (-.36, .36), (0, .32), .63, .012, .022, .025)
    for x in (-.21, .21):
        m.ball('laiton', x, .69, -.07, .016, detail=1)
    m.soft('laiton', 0, .75, .33, .16, .03, .06, .01)
    m.tube('laiton', [(0, .76, .335), (0, .86, .335)], .012, 8)
    round_mirror(m, 'laiton', 0, 1.12, .33, .275, .026)
    m.lathe('rose', smooth([(0, .375), (.165, .375), (.185, .42), (.16, .46), (0, .47)], .02, 2), 0, 0, -.28, n=24)
    for k in range(4):
        a = k * math.pi / 2 + .78
        m.tube('chene', [(.17 * math.cos(a), 0, -.28 + .17 * math.sin(a)), (.12 * math.cos(a), .385, -.28 + .12 * math.sin(a))], [.01, .018], 8)
    for x, r, h, color in ((-.33, .027, .13, 'rose'), (-.25, .024, .09, 'laiton'), (.31, .026, .16, 'violet')):
        flask(m, color, x, .76, .16, r, h)


@item
def sleeping_mat(m):
    """La natte tressée, ses rayures et ses franges."""
    ripple = lambda x, z: .003 * math.sin(z * 9 + x * 2)
    zs, xs = np.linspace(-.87, .87, 28), np.linspace(-.42, .42, 5)
    m.cloth('osier', [[(x, .002 + max(0, ripple(x, z)), z) for x in xs] for z in zs][::-1], .01)
    for k in range(9):
        c = -.78 + k * .195
        for wide, shift, color in ((.034, 0, 'rouge' if k % 2 else 'nuit'), (.008, .032, 'nuit' if k % 2 else 'rouge')):
            m.keep(color, [(x, .0135 + max(0, ripple(x, z)), z) for z in (c + shift - wide / 2, c + shift + wide / 2) for x in xs], [(j, 5 + j, 6 + j, j + 1) for j in range(4)])
    for side in (-1, 1):
        for x in np.linspace(-.41, .41, 24):
            m.slab('osier', x, 0, side * .885, .014, .006, .03, chamfer=0)
    m.soft('lin', 0, .012, .68, .5, .082, .27, .04, cells=(3, 1, 2), crown=.008, bottom=False)


@item
def floor_mattress(m):
    """Matelas posé au sol, plaid jaune et oreiller."""
    m.soft('ciel', 0, 0, 0, .9, .18, 1.88, .05, cells=(2, 1, 4), crown=.006)
    for y in (.03, .15):
        m.tube('blanc', [(-.44, y, -.93), (.44, y, -.93), (.452, y, -.9), (.452, y, .9), (.44, y, .943), (-.44, y, .943), (-.452, y, .9), (-.452, y, -.9)], .007, 5, closed=True)
    for z in (-.2, .1, .4):
        for x in (-.25, 0, .25):
            m.ball('blanc', x, .184, z, .016, .4, detail=1)
    m.soft('jaune', 0, .035, -.5, .915, .165, .84, .045, cells=(6, 1, 4), form=drape(.165, .457, .42), bottom=False)
    m.soft('jaune', 0, .19, -.12, .9, .026, .12, .012, bottom=False)
    m.pillow('blanc', 0, .035, .69, .62, .38, .15, turn(x=82))


@item
def pallet_bed(m):
    """Lit double sur palettes, dossier de planches."""
    for z in (-.86, 0, .86):
        m.slab('chene', 0, 0, z, 1.9, .025, .12, chamfer=.004)
        for x in (-.85, 0, .85):
            m.slab('chene', x, .025, z, .16, .085, .12, chamfer=.004)
    for x in (-.85, 0, .85):
        m.slab('chene', x, .108, 0, .14, .018, 1.84, chamfer=0)
    for k in range(11):
        m.slab('chene', 0, .125, -.88 + k * .176, 1.9, .022, .13, chamfer=.004)
    for k, y in enumerate((.26, .46, .66, .8)):
        m.soft('chene', 0, y, .945, 1.9 - .05 * (k % 2), .15 if k < 3 else .1, .026, .008)
    for x in (-.8, .8):
        m.soft('chene', x, .1, .97, .09, .8, .026, .008)
        for y in (.33, .53, .73):
            m.ball('chene', x, y, .931, .012, detail=1)
    bedding(m, 'jean', 1.6, .145, 'jaune', 'blanc', 1.76)


@item
def metal_bed(m):
    """Lit en fer forgé, boules de laiton."""
    for z, h in ((-.94, .62), (.94, 1.05)):
        for x in (-.86, .86):
            m.lathe('noir', [(.03, 0), (.022, .03), (.022, h)], x, 0, z, n=10)
            m.lathe('laiton', smooth([(.028, 0), (.028, .015), (.014, .02), (.034, .045), (.03, .075), (0, .09)], .008, 1), x, h - .01, z, n=12)
        lift = .1 if h > 1 else .04
        arch = lambda x: h - .06 + lift * math.cos(x / .86 * math.pi / 2)
        m.tube('noir', [(x, arch(x), z) for x in np.linspace(-.86, .86, 11)], .016, 8)
        m.tube('noir', [(-.86, .33, z), (.86, .33, z)], .016, 8)
        for k in range(-3, 4):
            m.tube('noir', [(k * .215, .33, z), (k * .215, arch(k * .215), z)], .009, 6)
            m.ball('noir', k * .215, (.33 + arch(k * .215)) / 2, z, .02, 1.3, detail=1)
    for x in (-.86, .86):
        m.tube('noir', [(x, .32, -.94), (x, .32, .94)], .02, 8)
    bedding(m, 'rose', 1.64, .32, None, 'blanc', 1.8)


def closet(m, w, color, h=2., base='noir'):
    """Caisse d'armoire : socle, côtés, plateau."""
    m.soft(base, 0, 0, .16, w - .08, .08, .5, .008)
    m.soft(color, 0, .06, .16, w, h - .06, .56, .016)


@item
def carved_bed(m):
    """Lit d'acajou sculpté, couverture en bogolan, deux chevets en djembé."""
    m.soft('acajou', 0, .06, 0, 2.02, .28, 1.9, .03)
    outline = [(-1.05, 0), (1.05, 0), (1.05, .74), (1.0, .82), (.86, .86)] + [(.72 * math.cos(a), .88 + .5 * math.sin(a)) for a in np.linspace(0, math.pi, 17)] + [(-.86, .86), (-1.0, .82), (-1.05, .74)]
    board(m, 'acajou', outline, .88, .98)
    m.tube('acajou', [(x, y, .88) for x, y in outline[2:]], .03, 6, angle=80)
    # Un soleil, et ses rayons creusés.
    for x, y, q in ((0, .98, .15), (-.8, .66, .085), (.8, .66, .085), (-.46, .78, .085), (.46, .78, .085)):
        m.lathe('laiton', smooth([(q, 0), (q * .85, .02), (q * .6, .012), (q * .5, .004), (q * .3, .02), (0, .026)], .004, 1) if q > .1 else [(q, 0), (q * .85, .02), (q * .55, .008), (q * .3, .02), (0, .026)], x, y, .879, turn(x=-90), 18)
    for a in np.linspace(.35, math.pi - .35, 9):
        m.tube('acajou', [(.2 * math.cos(a), .98 + .2 * math.sin(a) * .9, .874), (.52 * math.cos(a), .94 + .38 * math.sin(a), .874)], [.012, .024], 6)
    m.soft('acajou', 0, 0, -.955, 2.06, .5, .07, .028, cells=(8, 1, 1), form=lambda p: (p[0], p[1] + (.03 * math.cos(p[0] * 1.5) if p[1] > 0 else 0), p[2]))
    for k in range(-3, 4):
        m.keep('acajou', [(k * .27 + a, y, z) for a, y, z in ((-.12, .26, -.99), (0, .13, -.99), (.12, .26, -.99), (0, .39, -.99), (0, .26, -1.012))], [(4, 1, 0), (4, 2, 1), (4, 3, 2), (4, 0, 3)], angle=10)
    bedding(m, 'terre', 1.84, .28, None, 'orange', 1.76)
    top = .5165
    for j in range(5):
        for k in range(8):
            x, z = -.77 + k * .22, -.78 + j * .2
            if (j + k) % 2:
                m.keep('blanc', [(x + a, top, z + b) for a, b in ((-.07, 0), (0, .055), (.07, 0), (0, -.055), (-.035, 0), (0, .027), (.035, 0), (0, -.027))], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
            else:
                for b in (-.03, .0, .03):
                    m.keep('blanc', [(x + a, top, z + b + c) for a, c in ((-.07, -.007), (-.07, .007), (.07, .007), (.07, -.007))], [(0, 1, 2, 3)])
    for x in (-1.27, 1.27):
        m.lathe('acajou', smooth([(.16, 0), (.12, .1), (.095, .2), (.12, .3), (.19, .42), (.19, .475), (0, .48)], .02, 1), x, 0, .72, n=14)
        for y, q in ((.2, .098), (.43, .192)):
            m.tube('acajou', [(x + q * math.cos(a), y, .72 + q * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 15)[:-1]], .009, 4, closed=True)
        m.lathe('osier', smooth([(.05, .48), (.12, .54), (.145, .64), (.11, .75), (.05, .8), (0, .8)], .03, 1), x, 0, .72, n=14)


@item
def clothes_rack(m):
    """Portant : les habits se voient."""
    for x in (-.4, .4):
        m.tube('noir', [(x, .02, .1), (x, 1.62, .1)], .016, 8)
        m.tube('noir', [(x, .018, -.16), (x, .018, .36)], .016, 8)
        for z in (-.15, .35):
            m.ball('noir', x, .024, z, .024, detail=1)
    m.tube('noir', [(-.4, 1.6, .1), (-.385, 1.64, .1), (-.35, 1.65, .1), (.35, 1.65, .1), (.385, 1.64, .1), (.4, 1.6, .1)], .016, 8)
    m.soft('chene', 0, .16, .1, .79, .028, .36, .01)
    for k, color in enumerate(('orange', 'nuit', 'blanc', 'emeraude', 'rubis', 'jean', 'jaune')):
        garment(m, color, -.31 + k * .103, 1.56, .1, (.72, .6, .5, .74, .58, .46, .8)[k], .38, .055, 'inox')
    shoes(m, 'cognac', -.2, .187, .06, 2)
    shoes(m, 'blanc', .16, .187, .06, 2)


@item
def sliding_wardrobe(m):
    """Armoire à portes coulissantes, l'une en miroir."""
    m.soft('noir', 0, 0, .16, 1.88, .07, .5, .008)
    m.soft('graphite', 0, .05, .17, 1.92, 2.07, .54, .02)
    for y in (.065, 2.075):
        m.soft('inox', 0, y, -.125, 1.89, .032, .05, .008)
    m.soft('inox', -.02, .09, -.122, .03, 2.0, .035, .008, seg=1)
    # Porte pleine devant, en trois panneaux séparés par du noyer.
    for low, high in ((.1, .72), (.78, 1.42), (1.48, 2.075)):
        m.soft('blanc', -.475, low, -.125, .9, high - low, .028, .01)
    for y in (.722, 1.422):
        m.soft('noyer', -.475, y, -.125, .9, .056, .024, .006)
    m.soft('graphite', .46, .1, -.108, .93, 1.975, .02, .008, seg=1)
    m.slab('miroir', .46, .13, -.118, .87, 1.915, .006, chamfer=0)
    for a, wide in ((.3, .05), (.4, .018)):
        m.plate('blanc', [(a, .7), (a + wide, .7), (a + .26 + wide, 1.6), (a + .26, 1.6)], -.1218)
    for x in (-.07, .035):
        door_handle(m, 'laiton', (x, .95, -.13), (x, 1.25, -.13), (0, 0, -.022), .009, 7)


@item
def nightstand(m):
    """Chevet à deux tiroirs, lampe et livre."""
    feet(m, 'laiton', (-.19, .19), (-.03, .27), .17, .009, .015, .015)
    m.soft('noyer', 0, .16, .12, .5, .36, .42, .02)
    for y in (.185, .345):
        m.soft('chene', 0, y, -.094, .445, .15, .02, .009, bottom=False)
        door_handle(m, 'laiton', (-.05, y + .08, -.103), (.05, y + .08, -.103), (0, 0, -.017), .006, 6)
    m.lathe('blanc', smooth([(0, 0), (.055, 0), (.082, .06), (.05, .13), (.014, .16), (.012, .24)], .02, 2), -.08, .52, .18, n=20)
    m.lathe('lumiere', [(.13, .215), (.142, .215), (.146, .222), (.1, .41), (.094, .417), (0, .42)], -.08, .52, .18, n=24)
    m.soft('rouge', .13, .52, .06, .14, .03, .19, .006, turn(y=12), bottom=False)
    m.slab('blanc', *(turn(y=12) @ np.array((.004, .0, -.004)) + (.13, .5255, .06)), .135, .019, .186, turn(y=12), 0)


@item
def dresser(m):
    """Commode à quatre tiroirs ; dessus, un cadre et une plante."""
    feet(m, 'noyer', (-.38, .38), (.02, .3), .09, .016, .024, .012)
    m.soft('chene', 0, .08, .16, .92, .86, .46, .02)
    for k in range(4):
        m.soft('blanc', 0, .115 + k * .2, -.074, .85, .188, .022, .009, bottom=False)
        for x in (-.22, .22):
            m.lathe('laiton', smooth([(.007, 0), (.007, .008), (.018, .012), (.016, .022), (0, .023)], .003, 1), x, .21 + k * .2, -.084, turn(x=-90), 12)
    rot = turn(x=8)
    m.soft('noyer', -.24, .94, .26, .22, .28, .02, .006, rot, seg=1)
    for color, w, h, lift in (('ciel', .17, .23, .0112), ('chene', .17, .07, .0122)):
        p = rot @ np.array((0, -.08 if h < .1 else 0, -lift)) + (-.24, 1.08, .26)
        m.plate(color, [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)], 0, p, rot)
    vase(m, 'orange', .26, .94, .16, .078, .19)
    leaves(m, .26, 1.11, .16, .17, .17, 9, .028, 3)


# ---------------------------------------------------------------- Cuisine

def tap(m, color, x, y, z, h=.28, reach=.17, r=.012):
    """Robinet en col de cygne, tourné vers l'avant."""
    m.lathe(color, smooth([(r * 2.1, 0), (r * 2.1, .02), (r * 1.2, .03)], .004, 1), x, y, z, n=12)
    arc = [(x, y + h - reach / 2 + reach / 2 * math.sin(a), z - reach / 2 + reach / 2 * math.cos(a)) for a in np.linspace(0, math.pi, 8)]
    m.tube(color, [(x, y, z)] + arc + [(x, y + h - reach / 2 - .04, z - reach)], r, 8)
    m.tube(color, [(x + r, y + .05, z), (x + .05, y + .065, z)], r * .6, 6)


def sunk_basin(m, rim, inside, x, y, z, w, d, deep=.0, r=.04):
    """Cuve encastrée : le bord brillant, le fond plus sombre et la bonde."""
    def ring(a, b, q, h):
        return [(x + sx * (a / 2 - q) + q * math.cos(t), h, z + sz * (b / 2 - q) + q * math.sin(t)) for sx, sz, start in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)) for t in (math.radians(start + k) for k in (0, 30, 60, 90))]
    def skin(color, rings, cap):
        n = len(rings[0])
        faces = [(i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n) for i in range(len(rings) - 1) for k in range(n)]
        m.keep(color, [p for q in rings for p in q], faces + ([tuple((len(rings) - 1) * n + k for k in range(n))[::-1]] if cap else []), angle=40)
    skin(rim, [ring(w, d, r, y - .001), ring(w, d, r, y + .007), ring(w - .04, d - .04, r * .8, y + .007), ring(w - .06, d - .06, r * .7, y + .002)], False)
    skin(inside, [ring(w - .06, d - .06, r * .7, y + .002), ring(w - .12, d - .12, r * .6, y + .0015)], True)
    m.lathe(rim, [(.026, 0), (.022, .003), (0, .002)], x, y + .002, z, n=12)


def marble_top(m, x, y, z, w, h, d, r=.012):
    """Plan de marbre, avec quelques veines."""
    m.soft('marbre', x, y, z, w, h, d, r)


def dome_pot(m, color, x, y, z, r, h, handles=None, lid=None):
    """Marmite : le bord roulé, l'intérieur visible ou son couvercle."""
    m.lathe(color, smooth([(0, 0), (r * .85, 0), (r, h * .25), (r, h * .95), (r * 1.05, h), (r * .95, h), (r * .92, h * .3), (0, h * .25)] if not lid else [(0, 0), (r * .85, 0), (r, h * .25), (r, h)], r * .08, 1), x, y, z, n=22)
    if lid:
        m.lathe(lid, [(r * 1.03, h - .003), (r * 1.03, h + .006), (r * .6, h + .02), (r * .12, h + .024), (r * .16, h + .04), (0, h + .043)], x, y, z, n=22)
    if handles:
        for side in (-1, 1):
            m.tube(handles, [(x + side * r * .97, y + h * .8, z - .035), (x + side * (r + .03), y + h * .8, z - .028), (x + side * (r + .03), y + h * .8, z + .028), (x + side * r * .97, y + h * .8, z + .035)], .007, 6)


@item
def pro_range(m):
    """Piano de cuisson et sa hotte."""
    m.soft('inox', 0, 0, .1, .9, .1, .6, .01)
    m.soft('noir', 0, .08, .07, .96, .8, .7, .016)
    for x in (-.235, .235):
        m.soft('noir', x, .13, -.285, .45, .56, .04, .016)
        panel(m, 'ecran', x, .4, .34, .28, -.3065, .03)
        for y in (.34, .42):
            m.slab('inox', x, y, -.308, .3, .005, .001, chamfer=0)
        door_handle(m, 'laiton', (x - .18, .635, -.303), (x + .18, .635, -.303), (0, 0, -.036), .012)
    m.soft('noir', 0, .71, -.285, .94, .14, .045, .016)
    for k in range(6):
        m.lathe('laiton', smooth([(.031, 0), (.026, .032), (0, .032)], .006, 1), -.38 + k * .152, .78, -.306, turn(x=-90), 14)
        m.slab('noir', -.38 + k * .152, .785, -.34, .005, .02, .003, chamfer=0)
    m.soft('inox', 0, .875, .06, .97, .035, .73, .01)
    for x in (-.32, 0, .32):
        for z in (-.1, .22):
            m.lathe('noir', smooth([(.12, .908), (.12, .918), (.1, .918), (.09, .912), (0, .912)], .003, 1), x, 0, z, n=18)
            m.lathe('laiton', smooth([(.045, .91), (.045, .926), (0, .93)], .005, 1), x, 0, z, n=14)
            for k in range(4):
                a = k * math.pi / 2 + math.pi / 4
                c, s = math.cos(a), math.sin(a)
                m.tube('noir', [(x + .11 * c, .914, z + .11 * s), (x + .1 * c, .938, z + .1 * s), (x + .035 * c, .938, z + .035 * s)], .006, 4)
    m.soft('inox', 0, .9, .415, .97, .52, .022, .008)
    dome_pot(m, 'cognac', -.32, .938, -.1, .115, .13, 'laiton')
    # Hotte en cloche, d'un seul tenant.
    rings = []
    for y, w, d in ((1.62, .97, .93), (1.7, .97, .93), (1.76, .78, .8), (1.84, .5, .6), (1.93, .32, .48), (2.24, .3, .46)):
        z = .6 - d / 2
        rings += [(w / 2, y, z + d / 2), (-w / 2, y, z + d / 2), (-w / 2, y, z - d / 2), (w / 2, y, z - d / 2)]
    m.keep('inox', rings, [(i * 4 + 4 + k, i * 4 + 4 + (k + 1) % 4, i * 4 + (k + 1) % 4, i * 4 + k) for i in range(5) for k in range(4)] + [(0, 1, 2, 3), (23, 22, 21, 20)], angle=50)
    m.tube('laiton', [(-.475, 1.66, -.332), (.475, 1.66, -.332)], .009, 6)


def cupboard(m, color, x, y, z, w, h, metal, side=0, low=False, thick=.022, r=.008):
    """Porte de placard et sa poignée. side : -1, 1, ou 0 pour une barre horizontale."""
    m.soft(color, x, y, z, w, h, thick, r, bottom=False)
    front = z - thick / 2 + .003
    if side == 0:
        level = y + .05 if low else y + h - .06
        door_handle(m, metal, (x - .12, level, front), (x + .12, level, front), (0, 0, -.026), .008, 6)
    else:
        a = x + side * (w / 2 - .05)
        level = y + .06 if low else y + h - .2
        door_handle(m, metal, (a, level, front), (a, level + .14, front), (0, 0, -.026), .008, 6)


@item
def fitted_kitchen(m):
    """Linéaire de trois mètres : évier, colonne de fours, placards hauts, crédence de marbre."""
    m.soft('noir', 0, 0, .16, 2.9, .11, .52, .006, seg=1)
    m.soft('nuit', -.5, .1, .15, 1.96, .765, .6, .01, seg=1)
    marble_top(m, -.5, .86, .12, 1.98, .05, .68)
    m.slab('marbre', -.5, .905, .45, 1.98, .6, .02, chamfer=0)
    veins(m, .9106, ((-1.05, -.1, .5, .3), (-.35, .3, .8, -.4)))
    for k in range(4):
        x = -1.235 + k * .49
        cupboard(m, 'nuit', x, .135, -.155, .48, .71, 'laiton')
        cupboard(m, 'nuit' if k % 3 else 'miroir', x, 1.53, .092, .48, .57, 'laiton', low=True)
    sunk_basin(m, 'inox', 'noir', -.75, .91, .1, .62, .42)
    tap(m, 'laiton', -.75, .91, .37, .33, .2, .013)
    m.soft('nuit', -.5, 1.5, .28, 1.96, .62, .36, .01, seg=1)
    m.slab('lumiere', -.5, 1.488, .2, 1.9, .014, .03, chamfer=0)
    m.soft('noyer', .98, .1, .15, .96, 2.02, .6, .014)
    cupboard(m, 'noyer', .98, .135, -.155, .92, .44, 'laiton')
    cupboard(m, 'noyer', .98, 1.64, -.155, .92, .46, 'laiton', low=True)
    for y, h in ((.62, .52), (1.18, .42)):
        m.soft('noir', .98, y, -.16, .76, h, .03, .012)
        panel(m, 'ecran', .98, y + h * .43, .62, h - .2, -.1762, .02)
        door_handle(m, 'laiton', (.68, y + h - .06, -.173), (1.28, y + h - .06, -.173), (0, 0, -.034), .01, 7)
    m.slab('lumiere', .98, 1.45, -.1765, .1, .02, .002, chamfer=0)
    # Machine à café et sa tasse.
    m.soft('graphite', .02, .91, .24, .24, .34, .2, .025)
    m.soft('graphite', .02, .91, .07, .22, .03, .18, .01)
    m.soft('graphite', .02, 1.13, .08, .22, .12, .16, .025)
    m.lathe('laiton', [(.018, 1.1), (.022, 1.14)], .02, 0, .06, n=10)
    m.lathe('blanc', smooth([(0, 0), (.026, 0), (.036, .06), (.03, .06), (0, .02)], .004, 1), .02, .94, .06, n=14)
    bowl(m, 'laiton', -1.25, .91, .12, .16, .075)
    fruit(m, ('jaune', 'orange', 'jaune', 'orange'), -1.25, .98, .12, .046, .062)


@item
def kitchen_island(m):
    """Îlot de marbre, trois tabourets de bar."""
    m.soft('noir', 0, 0, .3, 2.3, .09, .6, .006, seg=1)
    m.soft('noyer', 0, .08, .31, 2.44, .8, .74, .014)
    for k in range(27):
        m.slab('noyer', -1.17 + k * .09, .1, -.07, .066, .76, .03, chamfer=.01)
    m.slab('noir', 0, .1, -.058, 2.4, .76, .004, chamfer=0)
    marble_top(m, 0, .88, .16, 2.76, .07, 1.14, .018)
    veins(m, .9506, ((-1.25, -.2, .9, .5), (.2, .66, 1., -.45), (-.3, -.33, .8, .5), (.95, -.1, .35, .4)))
    m.soft('noir', .6, .946, .3, .62, .008, .42, .003, seg=1)
    for x in (.45, .75):
        for q in (.1, .06):
            m.lathe('graphite', [(q, .9545), (q - .008, .9548)], x, 0, .3, n=20)
    for x in (-.85, 0, .85):
        m.lathe('laiton', smooth([(.2, 0), (.2, .014), (.05, .03), (.022, .06), (.019, .58), (.05, .61)], .01, 1), x, z=-.62, n=20)
        m.tube('laiton', [(x + .135 * math.cos(a), .27, -.62 + .135 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 19)[:-1]], .009, 5, closed=True)
        m.tube('laiton', [(x - .135, .27, -.62), (x + .135, .27, -.62)], .008, 5)
        m.soft('cognac', x, .6, -.62, .4, .085, .37, .04)
        m.soft('cognac', x, .67, -.785, .39, .2, .055, .024, seg=1, cells=(4, 1, 1), form=lambda p: (p[0], p[1], p[2] + 1.2 * p[0] ** 2))
    bowl(m, 'laiton', -.7, .95, .2, .22, .095, 22)
    fruit(m, ('orange', 'feuille', 'jaune', 'orange', 'rouge', 'jaune'), -.7, 1.045, .2, .06, .1)


@item
def charcoal_stove(m):
    """Le fourneau à charbon et sa marmite de sauce."""
    m.lathe('brique', smooth([(.185, 0), (.175, .03), (.12, .12), (.15, .18), (.265, .28), (.285, .335), (.25, .345), (.215, .29), (0, .26)], .018, 1), n=26)
    m.tube('brique', [(.127 * math.cos(a), .135, .127 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 21)[:-1]], .014, 6, closed=True)
    rng = np.random.default_rng(2)
    for k in range(20):
        a, q = k * 2.4, .045 * math.sqrt(k)
        m.ball('braise' if k % 5 in (0, 3) else 'noir', q * math.cos(a), .3, q * math.sin(a), .036, detail=1, sx=rng.uniform(.8, 1.2), sy=.8, rot=turn(y=k * 40, x=k * 25))
    for k in range(3):
        a = k * 2 * math.pi / 3 + math.pi / 2
        m.tube('noir', [(.262 * math.cos(a), .335, .262 * math.sin(a)), (.24 * math.cos(a), .39, .24 * math.sin(a)), (.15 * math.cos(a), .405, .15 * math.sin(a))], .013, 6)
    m.lathe('inox', smooth([(0, .4), (.15, .4), (.225, .46), (.24, .6), (.255, .618), (.225, .62), (.215, .58), (.2, .57)], .012, 1), n=30)
    m.lathe('orange', [(.218, .588), (.12, .592), (0, .59)], n=26)
    for k in range(7):
        a = k * 2.4
        m.ball('orange', .055 * math.sqrt(k + 1) * math.cos(a), .592, .055 * math.sqrt(k + 1) * math.sin(a), .022, .5, detail=1)
    for side in (-1, 1):
        m.tube('inox', [(side * .236, .56, -.05), (side * .275, .57, -.035), (side * .275, .57, .035), (side * .236, .56, .05)], .01, 7)


@item
def microwave(m):
    """Micro-ondes sur son petit buffet."""
    feet(m, 'noir', (-.34, .34), (-.02, .3), .11, .014, .021, .012)
    m.soft('chene', 0, .1, .14, .8, .76, .46, .016)
    for x in (-.193, .193):
        cupboard(m, 'blanc', x, .125, -.092, .378, .71, 'inox', -1 if x > 0 else 1)
    m.soft('noir', 0, .868, .12, .54, .295, .36, .022)
    for x in (-.22, .22):
        m.slab('noir', x, .855, .12, .04, .02, .3, chamfer=0)
    m.soft('noir', -.075, .885, -.066, .37, .26, .02, .01)
    panel(m, 'graphite', -.075, 1.015, .3, .2, -.0765, .03)
    door_handle(m, 'gris', (.1, .92, -.074), (.1, 1.11, -.074), (0, 0, -.022), .007, 6)
    panel(m, 'neon', .195, 1.105, .1, .036, -.0615, .008)
    for k in range(3):
        for j in range(3):
            panel(m, 'gris', .162 + j * .034, .92 + k * .045, .024, .028, -.0615, .006, 45)


@item
def mini_fridge(m):
    """Petit frigo, une bouteille et une boîte dessus."""
    fridge(m, .5, .86, 'blanc', .37, -.13, ((-.25, .25, .06, .86),), .035)
    door_handle(m, 'inox', (.19, .42, -.133), (.19, .72, -.133), (0, 0, -.03), .011)
    panel(m, 'gris', -.14, .79, .1, .02, -.1395, .008)
    m.lathe('verre', smooth([(0, 0), (.04, 0), (.044, .17), (.018, .25), (.018, .3), (0, .3)], .012, 1), -.1, .858, .1, n=16)
    m.soft('rouge', .1, .858, .1, .13, .075, .12, .012, bottom=False)
    m.soft('rouge', .1, .93, .1, .137, .024, .127, .008, bottom=False)


@item
def water_cooler(m):
    """Fontaine à eau et sa bonbonne."""
    m.soft('blanc', 0, .02, .06, .34, .95, .34, .045, cells=(2, 3, 2), seg=2)
    m.lathe('blanc', smooth([(.12, .96), (.115, .985), (.06, .985)], .01, 1), 0, 0, .06, n=20)
    m.soft('graphite', 0, .6, -.106, .25, .25, .02, .009, seg=1)
    for x, color in ((-.06, 'rouge'), (.06, 'ciel')):
        m.soft('gris', x, .765, -.13, .034, .03, .05, .01, seg=1)
        m.soft(color, x, .792, -.14, .042, .022, .05, .008, bottom=False)
        m.tube('gris', [(x, .77, -.145), (x, .735, -.145)], .008, 7)
    m.soft('gris', 0, .605, -.135, .22, .024, .07, .008)
    m.lathe('eau', smooth([(.045, .98), (.07, 1.02), (.135, 1.06), (.14, 1.14), (.13, 1.16), (.14, 1.18), (.14, 1.25), (.13, 1.27), (.14, 1.29), (.14, 1.36), (.1, 1.4), (0, 1.4)], .012, 1), 0, 0, .06, n=24)
    for y in (1.15, 1.26):
        m.tube('ciel', [(.137 * math.cos(a), y + .01, .06 + .137 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 25)[:-1]], .008, 5, closed=True)


@item
def freezer(m):
    """Congélateur coffre."""
    m.soft('noir', 0, 0, .06, .86, .08, .54, .008)
    m.soft('blanc', 0, .06, .06, .94, .77, .62, .035)
    m.soft('gris', 0, .82, .06, .925, .025, .605, .006)
    m.soft('blanc', 0, .84, .06, .96, .07, .64, .028, cells=(3, 1, 2), crown=.006)
    door_handle(m, 'inox', (-.1, .872, -.258), (.1, .872, -.258), (0, 0, -.022), .01, 7)
    m.lathe('inox', [(.016, 0), (.014, .004), (0, .004)], 0, .79, -.25, turn(x=-90), 12)
    for k in range(6):
        m.slab('gris', .28, .13 + k * .03, -.2505, .22, .013, .008, chamfer=.003)
    m.soft('gris', -.32, .16, -.25, .13, .09, .008, .003, seg=1)
    m.ball('feuille', -.355, .205, -.256, .012, detail=1)
    m.lathe('inox', smooth([(.02, 0), (.017, .012), (0, .012)], .004, 1), -.3, .205, -.254, turn(x=-90), 12)
    for x in (-.36, .36):
        m.soft('gris', x, .83, .38, .08, .06, .02, .006, seg=1)


@item
def spice_shelf(m):
    """Étagère à épices, au mur, et trois ustensiles pendus."""
    outline = [(-.42, 1.35), (.42, 1.35), (.42, 1.86)] + [(x, 1.86 + .05 * math.cos(x / .42 * math.pi / 2)) for x in np.linspace(.4, -.4, 9)] + [(-.42, 1.86)]
    board(m, 'chene', outline, .458, .48)
    for y in (1.38, 1.62):
        m.soft('chene', 0, y, .39, .84, .024, .16, .008)
        m.tube('chene', [(-.41, y + .06, .318), (.41, y + .06, .318)], .006, 5)
        for x in (-.41, .41):
            m.soft('chene', x, y, .39, .018, .085, .15, .006, seg=1)
        for k in range(6):
            tint = ('rouge', 'jaune', 'emeraude', 'orange', 'terre', 'brique')[(k + int(y * 3)) % 6]
            m.lathe(tint, smooth([(.042, 0), (.042, .09), (.032, .105)], .01, 1), -.33 + k * .132, y + .023, .39, n=12)
            m.lathe('blanc', smooth([(.036, .1), (.038, .128), (0, .13)], .005, 1), -.33 + k * .132, y + .023, .39, n=12)
    m.tube('inox', [(-.36, 1.33, .4), (.36, 1.33, .4)], .007, 6)
    for x in (-.24, 0, .24):
        m.tube('inox', [(x, 1.325, .392), (x, 1.31, .392), (x, 1.15, .4)], .006, 5)
    m.soft('inox', -.24, 1.04, .4, .06, .11, .008, .003)
    m.lathe('inox', smooth([(.045, 0), (.03, .018), (0, .024)], .005, 1), 0, 1.11, .39, turn(x=90), 16)
    m.lathe('inox', [(.045, 0), (0, 0)], 0, 1.11, .3905, turn(x=-90), 16)
    m.soft('chene', .24, 1.04, .4, .055, .12, .012, .005, form=lambda p: (p[0] * (1 - .35 * max(0, p[1] / .06)), p[1], p[2]))


@item
def kitchen_cart(m):
    """Desserte à roulettes, bocaux et marmite."""
    for x in (-.36, .36):
        for z in (-.18, .22):
            m.tube('noir', [(x, .07, z), (x, .85, z)], .013, 8)
            wheel(m, 'noir', x, .034, z, .034)
    for y in (.16, .48):
        m.soft('noir', 0, y, .02, .74, .02, .42, .007)
        for z in (-.18, .22):
            m.tube('noir', [(-.36, y + .07, z), (.36, y + .07, z)], .006, 5)
    m.soft('chene', 0, .84, .02, .82, .045, .48, .016)
    for k, color in enumerate(('rouge', 'jaune', 'feuille', 'orange')):
        m.lathe(color, smooth([(.05, 0), (.052, .1), (.04, .13)], .012, 1), -.24 + k * .15, .5, .02, n=14)
        m.lathe('chene', smooth([(.044, .125), (.046, .15), (0, .152)], .006, 1), -.24 + k * .15, .5, .02, n=14)
    dome_pot(m, 'inox', -.15, .18, .02, .135, .14, 'inox', 'inox')
    bowl(m, 'ciel', .12, .885, .02, .15, .08, 22)
    fruit(m, ('orange', 'jaune', 'orange', 'jaune', 'orange'), .12, .955, .02, .043, .062)


@item
def kitchen_cabinet(m):
    """Meuble bas, évier et placards hauts."""
    m.soft('noir', 0, 0, .18, 1.76, .09, .48, .006, seg=1)
    m.soft('blanc', 0, .08, .17, 1.84, .765, .54, .012, seg=1)
    m.soft('graphite', 0, .84, .15, 1.88, .045, .6, .014)
    m.soft('blanc', 0, 1.43, .3, 1.84, .6, .33, .014, seg=1)
    for k in range(4):
        x = -.69 + k * .46
        side = 1 if k % 2 == 0 else -1
        cupboard(m, 'chene', x, .115, -.108, .448, .7, 'inox', side)
        cupboard(m, 'chene', x, 1.45, .126, .448, .56, 'inox', side, True)
    sunk_basin(m, 'inox', 'gris', .45, .885, .13, .56, .4)
    tap(m, 'inox', .45, .885, .37, .27, .19)
    m.soft('chene', -.4, .885, .1, .36, .02, .24, .008)
    for k, color in enumerate(('rouge', 'rouge', 'feuille', 'jaune')):
        m.ball(color, -.5 + k * .068, .934, .1 + .03 * (k % 2), .033, .92)


@item
def dishwasher(m):
    """Lave-vaisselle, assiettes et verre dessus."""
    m.soft('noir', 0, 0, .14, .54, .07, .5, .006, seg=1)
    m.soft('inox', 0, .06, .13, .6, .8, .58, .016)
    m.soft('inox', 0, .075, -.165, .59, .67, .03, .012)
    m.soft('noir', 0, .755, -.165, .59, .09, .03, .01)
    m.soft('graphite', 0, .85, .12, .64, .035, .64, .012)
    panel(m, 'neon', .17, .8, .1, .032, -.181, .008)
    for k in range(4):
        m.lathe('inox', [(.012, 0), (.01, .004), (0, .004)], -.22 + k * .05, .8, -.18, turn(x=-90), 10)
    door_handle(m, 'inox', (-.24, .69, -.177), (.24, .69, -.177), (0, 0, -.034), .012)
    for k in range(4):
        m.lathe('blanc', smooth([(0, 0), (.075, 0), (.12, .016), (.12, .02), (.075, .008), (0, .008)], .003, 1), -.08, .885 + k * .012, .1, n=22)
    m.lathe('verre', smooth([(0, 0), (.03, 0), (.037, .11), (.033, .11), (.027, .01), (0, .01)], .003, 1), .16, .885, .1, n=16)


# ---------------------------------------------------------------- Salle de bains

@item
def rain_shower(m):
    """Douche à l'italienne : sol d'ardoise, mur de marbre, pluie de laiton."""
    m.soft('graphite', 0, 0, 0, .98, .04, .98, .008)
    for k in range(6):
        m.slab('noir', -.4 + k * .16, .0395, 0, .01, .003, .92, chamfer=0)
    m.lathe('laiton', [(.045, .04), (.04, .045), (0, .045)], .0, 0, -.05, n=16)
    m.soft('marbre', 0, .035, .47, .98, 2.105, .03, .006, seg=1)
    for y in (.56, 1.09, 1.62):
        m.slab('graphite', 0, y, .4545, .97, .004, .002, chamfer=0)
    m.tube('laiton', [(.25, .9, .43), (.25, 1.96, .43), (.24, 2.03, .4), (.21, 2.05, .34), (.02, 2.05, .02)], .013, 8)
    for y in (.98, 1.75):
        m.tube('laiton', [(.25, y, .43), (.25, y, .455)], .018, 8)
    m.lathe('laiton', smooth([(0, 1.995), (.2, 1.995), (.2, 2.01), (.04, 2.022), (.02, 2.06), (0, 2.06)], .005, 1), 0, 0, .02, n=30)
    m.tube('laiton', [(.14, 1.08, .42), (.36, 1.08, .42)], .024, 12)
    for x in (-1, 1):
        m.lathe('laiton', smooth([(.029, 0), (.029, .024), (0, .026)], .005, 1), .25 + x * .11, 1.08, .42, turn(z=-90 * x), 14)
    m.soft('noyer', -.26, .95, .4, .34, .028, .12, .008)
    for x, color, h in ((-.36, 'emeraude', .16), (-.27, 'blanc', .13), (-.18, 'emeraude', .1)):
        pump(m, color, x, .978, .4, .028, h)
    m.soft('verre', -.48, .04, 0, .014, 2.0, .94, .004, seg=1)
    m.soft('laiton', -.48, 2.03, 0, .025, .028, .96, .007)
    m.soft('laiton', -.48, .035, 0, .022, .02, .95, .005, seg=1)


def pump(m, color, x, y, z, r, h):
    """Flacon pompe."""
    m.lathe(color, smooth([(0, 0), (r, 0), (r, h * .7), (r * .35, h * .78), (r * .35, h * .92), (0, h * .92)], r * .25, 1), x, y, z, n=12)
    m.tube(color, [(x, y + h * .9, z), (x, y + h, z), (x, y + h, z - r * 1.1)], r * .16, 5)


def toilet_bowl(m, x, z, low, high, back, w=.2, long=.27):
    """Cuvette : l'ovale s'affine vers le pied, la lunette et l'abattant par-dessus."""
    sections = [(low, .62, .7, .1), (low + (high - low) * .12, .6, .68, .1), (low + (high - low) * .5, .68, .76, .06), (low + (high - low) * .85, .98, .98, .0), (high, 1., 1., 0)]
    n, points = 26, []
    for y, a, b, slide in sections:
        points += [(x + w * a * math.cos(t), y, z + slide + long * b * math.sin(t) * (1 if math.sin(t) < 0 else .8)) for t in np.linspace(0, 2 * math.pi, n + 1)[:-1]]
    faces = [(k * n + i, k * n + n + i, k * n + n + (i + 1) % n, k * n + (i + 1) % n) for k in range(len(sections) - 1) for i in range(n)]
    m.keep('blanc', points, faces, angle=60)


def seat_ring(m, x, z, y, w, long, color='blanc'):
    """Lunette ouverte, et l'eau au fond."""
    n, rings = 26, [(1., 0), (1.03, .012), (.98, .028), (.78, .03), (.72, .018), (.66, -.05)]
    points = [(x + w * a * math.cos(t), y + h, z + long * a * math.sin(t) * (1 if math.sin(t) < 0 else .8)) for a, h in rings for t in np.linspace(0, 2 * math.pi, n + 1)[:-1]]
    m.keep(color, points, [(k * n + i, k * n + n + i, k * n + n + (i + 1) % n, k * n + (i + 1) % n) for k in range(len(rings) - 1) for i in range(n)], angle=50)


@item
def smart_toilet(m):
    """WC japonais : un galet blanc, son panneau de commande et une lueur au sol."""
    m.soft('blanc', 0, .02, .16, .38, .36, .5, .09, cells=(1, 1, 1), form=lambda p: (p[0] * (1 - .12 * max(0, -p[1] / .18)), p[1], p[2]))
    toilet_bowl(m, 0, -.04, .02, .385, .3, .205, .27)
    seat_ring(m, 0, -.04, .385, .205, .27)
    m.lathe('eau', [(.7, .355), (0, .355)], 0, 0, -.055, n=22, sx=.19, sz=.23)
    m.soft('blanc', 0, .36, .33, .44, .155, .23, .05, cells=(2, 1, 1), crown=.006)
    # Le couvercle, relevé.
    rot = turn(x=-80)
    m.lathe('blanc', smooth([(0, 0), (.19, 0), (.207, .016), (.19, .034), (0, .04)], .01, 1), 0, .72, .24, rot, 30, sz=1.15)
    m.lathe('blanc', smooth([(.165, .036), (.155, .044), (0, .044)], .004, 1), 0, .72, .24, rot, 26, sz=1.15)
    m.soft('noir', .232, .39, .3, .022, .085, .2, .009)
    for k in range(3):
        m.ball('ciel', .243, .445, .24 + k * .055, .011, detail=1, sx=.4)
    m.slab('ciel', .2435, .405, .295, .002, .02, .12, chamfer=0)
    m.soft('lumiere', 0, .008, .03, .37, .016, .56, .006, seg=1)
    # Le dérouleur, au mur.
    m.tube('laiton', [(-.38, .62, .4), (-.38, .62, .27), (-.32, .62, .27)], .009, 7)
    m.tube('laiton', [(-.38, .62, .27), (-.44, .62, .27)], .009, 7)
    m.lathe('laiton', smooth([(0, 0), (.028, 0), (.026, .01), (0, .01)], .003, 1), -.38, .62, .4, turn(x=-90), 14)
    m.lathe('blanc', smooth([(.018, -.05), (.055, -.05), (.055, .05), (.018, .05), (.018, -.05)], .004, 1), -.38, .62, .27, turn(z=90), 20)


def counter_basin(m, color, x, y, z, r, h, n=26):
    """Vasque à poser, fond et bonde compris."""
    m.lathe(color, smooth([(r * .5, 0), (r * .62, h * .06), (r * .93, h * .62), (r, h), (r * .95, h), (r * .86, h * .62), (r * .5, h * .22), (0, h * .16)], r * .07, 2), x, y, z, n=n)


def bent_tap(m, color, x, y, z, h, reach, r=.012):
    """Mitigeur coudé, bec vers l'avant."""
    m.lathe(color, smooth([(r * 2.1, 0), (r * 2.1, .012), (r * 1.3, .018)], .004, 1), x, y, z, n=12)
    m.tube(color, [(x, y, z), (x, y + h - .035, z), (x, y + h - .01, z - .01), (x, y + h, z - .035), (x, y + h - .012, z - reach), (x, y + h - .03, z - reach - .004)], [r, r, r, r, r, r * .95], 8)
    m.tube(color, [(x + r * .8, y + h * .45, z), (x + .05, y + h * .5, z)], r * .55, 6)


def framed_mirror(m, frame, x, y, z, w, h, edge=.016, thick=.022):
    """Miroir encadré, son reflet en biais."""
    for a in (-1, 1):
        m.slab(frame, x + a * (w / 2 - edge / 2), y, z, edge, h, thick)
        m.slab(frame, x, y + (h - edge if a > 0 else 0), z, w - edge * 2, edge, thick)
    m.slab('miroir', x, y + edge, z + .003, w - edge * 2, h - edge * 2, .01, chamfer=0)
    m.slab(frame, x, y + .004, z + thick / 2 - .003, w - .008, h - .008, .004, chamfer=0)


@item
def double_basin(m):
    """Meuble suspendu, deux vasques et deux miroirs éclairés."""
    m.soft('noyer', 0, .34, .17, 1.86, .44, .48, .012, seg=1)
    for x in (-.465, .465):
        for y in (.355, .57):
            m.soft('noyer', x, y, -.078, .915, .2, .024, .008, bottom=False)
            door_handle(m, 'laiton', (x - .15, y + .155, -.088), (x + .15, y + .155, -.088), (0, 0, -.02), .006, 6)
        counter_basin(m, 'blanc', x, .83, .12, .225, .14)
        m.lathe('laiton', [(.02, .024), (.016, .027), (0, .027)], x, .83, .12, n=12)
        bent_tap(m, 'laiton', x, .83, .375, .27, .17)
        framed_mirror(m, 'laiton', x, 1.22, .4, .78, .84)
        m.soft('lumiere', x, 2.07, .38, .6, .035, .05, .014)
    m.soft('marbre', 0, .78, .15, 1.9, .05, .54, .012)
    veins(m, .8306, ((-.8, -.08, .5, .3), (.1, .3, .45, -.35), (.7, -.05, .22, .35)))
    m.soft('lin', 0, .83, .1, .2, .05, .26, .022, bottom=False)
    m.soft('lin', 0, .876, .1, .19, .05, .25, .022, bottom=False)
    pump(m, 'emeraude', -.17, .83, .24, .03, .16)


@item
def wall_toilet(m):
    """WC suspendu, avec son coffrage."""
    m.soft('gris', 0, 0, .4, .66, 1.12, .18, .012, seg=1)
    for y in (.38, .75):
        m.slab('gris', 0, y + .003, .309, .645, .36, .006, chamfer=.003)
    m.soft('chene', 0, 1.115, .4, .68, .035, .2, .012)
    m.soft('blanc', 0, .84, .302, .24, .15, .018, .007, seg=1)
    for x, w in ((-.045, .115), (.06, .075)):
        m.soft('blanc', x, .862, .292, w, .106, .01, .004, seg=1)
    # Cuvette suspendue : elle rentre dans le mur sous un angle.
    n, points = 26, []
    for y, w, front, back in ((.235, .11, .02, .31), (.25, .135, -.02, .31), (.32, .17, -.17, .31), (.39, .195, -.255, .31), (.42, .2, -.27, .31)):
        for t in np.linspace(0, 2 * math.pi, n + 1)[:-1]:
            c, q = math.cos(t), math.sin(t)
            points.append((w * c, y, .08 + (.08 - front) * q if q < 0 else .08 + (back - .08) * min(1, q * 1.6)))
    m.keep('blanc', points, [(k * n + i, k * n + n + i, k * n + n + (i + 1) % n, k * n + (i + 1) % n) for k in range(4) for i in range(n)] + [tuple(range(n))], angle=60)
    m.soft('blanc', 0, .27, .2, .36, .155, .24, .03, seg=1)
    m.lathe('blanc', smooth([(.2, 0), (.206, .008), (.2, .016)], .004, 1), 0, .42, .01, n=26, sz=1.36)
    m.lathe('blanc', smooth([(.2, 0), (.207, .008), (.19, .024), (0, .03)], .006, 1), 0, .437, .01, n=26, sz=1.36)
    m.lathe('orange', smooth([(0, 0), (.034, 0), (.05, .1), (.042, .1), (.038, .085), (0, .085)], .006, 1), -.2, 1.15, .4, n=14)
    leaves(m, -.2, 1.23, .4, .13, .16, 9, .02, 4)


@item
def basin(m):
    """Lavabo sur colonne et miroir rond."""
    m.lathe('blanc', smooth([(.14, 0), (.13, .03), (.085, .12), (.08, .5), (.13, .73), (0, .735)], .03, 2), 0, 0, .27, n=22)
    # Vasque : un rectangle rond qui se creuse.
    n = 28
    def ring(w, d, y, power=3.2):
        out = []
        for t in np.linspace(0, 2 * math.pi, n + 1)[:-1]:
            c, q = math.cos(t), math.sin(t)
            k = (abs(c) ** power + abs(q) ** power) ** (-1 / power)
            out.append((w * c * k, y, .2 + d * q * k))
        return out
    rings = [ring(.13, .11, .69), ring(.2, .15, .72), ring(.265, .205, .8), ring(.28, .22, .84), ring(.275, .215, .862), ring(.225, .16, .862, 2.4), ring(.205, .145, .845, 2.3)]
    m.keep('blanc', [p for q in rings for p in q], [(k * n + i, k * n + n + i, k * n + n + (i + 1) % n, k * n + (i + 1) % n) for k in range(6) for i in range(n)] + [tuple(range(n))], angle=60)
    m.keep('gris', ring(.206, .146, .8455, 2.3) + [(0, .838, .2)], [(28, (i + 1) % n, i) for i in range(n)], angle=60)
    m.lathe('chrome', [(.022, .841), (.018, .845), (0, .845)], 0, 0, .2, n=12)
    bent_tap(m, 'chrome', 0, .858, .385, .15, .14)
    round_mirror(m, 'inox', 0, 1.5, .41, .247, .018)


@item
def basin_unit(m):
    """Meuble vasque à deux tiroirs, miroir éclairé."""
    m.soft('chene', 0, .3, .2, .9, .5, .48, .014)
    for y in (.32, .56):
        m.soft('blanc', 0, y, -.042, .87, .225, .022, .009, bottom=False)
        door_handle(m, 'noir', (-.13, y + .175, -.051), (.13, y + .175, -.051), (0, 0, -.022), .007, 6)
    m.soft('blanc', 0, .8, .19, .94, .1, .52, .03)
    basin_hollow(m, 'gris', 0, .9005, .15, .54, .32)
    bent_tap(m, 'noir', 0, .898, .385, .19, .17)
    framed_mirror(m, 'noir', 0, 1.2, .42, .82, .72)
    m.soft('lumiere', 0, 1.935, .39, .5, .035, .06, .014)


def basin_hollow(m, color, x, y, z, w, d):
    """Le creux d'une vasque moulée, vu d'en haut."""
    n = 28
    def ring(a, b, h):
        out = []
        for t in np.linspace(0, 2 * math.pi, n + 1)[:-1]:
            c, q = math.cos(t), math.sin(t)
            k = (abs(c) ** 5 + abs(q) ** 5) ** -.2
            out.append((x + a * c * k, h, z + b * q * k))
        return out
    m.keep('blanc', ring(w / 2 + .012, d / 2 + .012, y) + ring(w / 2 + .004, d / 2 + .004, y + .006) + ring(w / 2, d / 2, y + .002), [(k * n + i, k * n + n + i, k * n + n + (i + 1) % n, k * n + (i + 1) % n) for k in range(2) for i in range(n)], angle=60)
    m.keep(color, ring(w / 2, d / 2, y + .002) + [(x, y + .001, z)], [(n, (i + 1) % n, i) for i in range(n)], angle=60)
    m.lathe('blanc', [(.022, 0), (.018, .004), (0, .004)], x, y + .001, z, n=12)


@item
def vessel_basin(m):
    """Vasque ronde posée sur un vieux bois."""
    m.soft('noyer', 0, .62, .2, .94, .08, .48, .02)
    m.soft('noyer', 0, .16, .2, .86, .04, .42, .012)
    for x in (-.42, .42):
        for z in (.02, .4):
            m.soft('noir', x, 0, z, .034, .63, .034, .006, seg=1)
        m.soft('noir', x, .59, .21, .03, .034, .38, .006, seg=1)
    counter_basin(m, 'terre', 0, .7, .18, .23, .16, 28)
    m.lathe('noir', [(.02, .027), (.016, .03), (0, .03)], 0, .7, .18, n=12)
    bent_tap(m, 'noir', 0, .7, .42, .32, .19)
    round_mirror(m, 'noir', 0, 1.5, .425, .318, .026)
    for k, color in enumerate(('blanc', 'orange', 'blanc')):
        m.soft(color, -.2, .2 + k * .068, .2, .3, .068, .26, .031, bottom=False)
    m.lathe('osier', smooth([(0, 0), (.1, 0), (.14, .1), (.13, .22), (.115, .22), (.12, .1), (0, .03)], .015, 1), .22, .2, .2, n=20)
    for y in (.05, .11, .17):
        m.tube('osier', [(.22 + q * math.cos(a), .2 + y, .2 + q * math.sin(a)) for q in (.142 - abs(y - .11) * .25,) for a in np.linspace(0, 2 * math.pi, 19)[:-1]], .007, 4, closed=True)
    m.soft('blanc', .22, .33, .2, .15, .09, .13, .04, turn(z=12))


def tub(m, color, sections, n=36, power=4.):
    """Baignoire : des anneaux (demi-largeur, demi-profondeur, hauteur), du pied au fond intérieur."""
    points = []
    for w, d, y in sections:
        for t in np.linspace(0, 2 * math.pi, n + 1)[:-1]:
            c, q = math.cos(t), math.sin(t)
            k = (abs(c) ** power + abs(q) ** power) ** (-1 / power)
            points.append((w * c * k, y, d * q * k))
    m.keep(color, points, [(k * n + i, k * n + n + i, k * n + n + (i + 1) % n, k * n + (i + 1) % n) for k in range(len(sections) - 1) for i in range(n)], angle=60)


def foam(m, places, y):
    for x, z, r in places:
        m.ball('mousse', x, y, z, r, .6, detail=2)


@item
def bathtub(m):
    """Baignoire encastrée, l'eau et la mousse."""
    tub(m, 'blanc', [(.88, .39, .02), (.885, .395, .08), (.885, .395, .54), (.89, .4, .56), (.89, .4, .595), (.87, .38, .612), (.79, .31, .612), (.765, .285, .6), (.74, .265, .5)], power=9)
    m.soft('blanc', 0, .1, -.392, 1.5, .38, .012, .005, seg=1)
    m.keep('eau', [(.755 * c * k, .565, .278 * q * k) for t in np.linspace(0, 2 * math.pi, 37)[:-1] for c, q in ((math.cos(t), math.sin(t)),) for k in ((abs(c) ** 9 + abs(q) ** 9) ** (-1 / 9),)], [tuple(range(36))[::-1]])
    m.tube('chrome', [(-.83, .6, .26), (-.83, .74, .26), (-.815, .775, .25), (-.78, .785, .235), (-.68, .765, .19), (-.67, .74, .186)], .015, 8)
    for z in (.12, .33):
        m.lathe('chrome', smooth([(.02, .0), (.016, .03), (.026, .035), (.026, .05), (0, .052)], .004, 1), -.83, .608, z - .01, n=12)
    foam(m, ((.3, .1, .075), (.42, 0, .055), (.2, -.04, .055), (.5, .12, .065), (.38, .16, .05), (.33, -.0, .05), (.56, .03, .045)), .57)


@item
def clawfoot_bath(m):
    """Baignoire ancienne, ses pattes de lion et son robinet sur pied."""
    n = 40
    outer = [(.0, .13), (.22, .135), (.32, .2), (.375, .32), (.405, .48), (.42, .56), (.45, .585), (.455, .605), (.43, .62), (.405, .605), (.395, .53)]
    m.lathe('blanc', smooth(outer, .02, 1), n=n, sx=2.02)
    m.lathe('eau', [(.4, .545), (0, .545)], n=n, sx=2.02)
    for x in (-.52, .52):
        for z in (-.22, .22):
            side, front = math.copysign(1, x), math.copysign(1, z)
            m.tube('laiton', [(x - side * .02, .24, z - front * .01), (x + side * .02, .2, z + front * .03), (x + side * .035, .12, z + front * .045), (x + side * .015, .055, z + front * .025), (x + side * .03, .025, z + front * .04)], [.03, .042, .028, .02, .032], 8)
            m.ball('laiton', x + side * .032, .024, z + front * .042, .034, .7, detail=2)
    m.lathe('laiton', smooth([(.04, 0), (.036, .014), (.016, .022)], .004, 1), .7, 0, .36, n=14)
    m.tube('laiton', [(.7, 0, .36), (.7, .8, .36), (.695, .85, .345), (.68, .86, .31), (.61, .86, .17), (.6, .845, .145), (.6, .77, .14)], .015, 8)
    m.tube('laiton', [(.63, .72, .36), (.77, .72, .36)], .013, 8)
    for x in (.63, .77):
        m.ball('laiton', x, .72, .36, .024, detail=1)
    foam(m, ((-.3, .1, .075), (-.18, -.06, .06), (-.42, -.04, .06), (-.28, -.03, .05), (-.4, .1, .05), (-.12, .06, .045)), .55)


@item
def towel_ladder(m):
    """Échelle de bois, trois serviettes pliées dessus."""
    for x in (-.24, .24):
        m.tube('chene', [(x, 0, .1), (x, 1.75, .44)], [.022, .019], 10)
    for k, color in enumerate((None, 'orange', None, 'blanc', 'ciel')):
        y, z = .3 + k * .32, .158 + k * .0622
        m.tube('chene', [(-.24, y, z), (.24, y, z)], .015, 8)
        if color:
            drop, rows = (.3, .27, .29)[k % 3], []
            for along, h, out in ((0, -drop, -.02), (0, -drop * .5, -.022), (0, -.02, -.02), (0, .012, -.012), (0, .021, .0), (0, .012, .014), (0, -.02, .022), (0, -drop * .75, .02)):
                rows.append([(.0 + a, y + h, z + out + .003 * math.sin(a * 40) * min(1, abs(h) * 5)) for a in np.linspace(-.18, .18, 7)])
            m.cloth(color, rows, .012)
            band = 'blanc' if color != 'blanc' else 'ciel'
            m.slab(band, 0, y - drop + .035, z - .036, .35, .012, .002, chamfer=0)


@item
def water_heater(m):
    """Ballon d'eau chaude, au mur."""
    m.lathe('blanc', smooth([(0, -.4), (.14, -.39), (.2, -.32), (.2, .32), (.14, .39), (0, .4)], .05, 3), 0, 2.02, .27, n=30)
    for y in (1.77, 2.27):
        m.tube('gris', [(.2 * math.cos(a), y, .27 + .2 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 31)[:-1]], .006, 5, closed=True)
    m.soft('noir', 0, 1.92, .073, .13, .09, .02, .009, seg=1)
    m.lathe('gris', smooth([(.022, 0), (.018, .014), (0, .014)], .004, 1), -.03, 1.965, .064, turn(x=-90), 14)
    m.ball('rouge', .035, 1.965, .063, .009, detail=1)
    for x, color in ((-.07, 'ciel'), (.07, 'rouge')):
        m.tube('chrome', [(x, 1.3, .3), (x, 1.66, .28)], .012, 8)
        m.lathe('chrome', [(.018, 1.56), (.018, 1.59)], x, 0, .285, n=6)
        m.lathe(color, smooth([(0, -.018), (.02, -.018), (.02, .018), (0, .018)], .005, 1), x, 1.49, .27, turn(x=-90), 12)
        m.soft(color, x, 1.48, .245, .055, .016, .012, .004, bottom=False)


# ---------------------------------------------------------------- Bureau

def flat(m, color, x, y, w, h, at, rot, lift):
    """Rectangle posé sur un écran penché ou tourné : x, y depuis son centre."""
    m.plate(color, [(x - w / 2, y - h / 2), (x + w / 2, y - h / 2), (x + w / 2, y + h / 2), (x - w / 2, y + h / 2)], -lift, rot=rot, at=at)


def notebook(m, x, y, z, w=.36, color='graphite', keys='noir', kind='travail'):
    """Portable ouvert."""
    d = w * .68
    m.soft(color, x, y, z, w, .018, d, .006, bottom=False)
    for row in range(4):
        m.slab(keys, x, y + .0165, z + w * (.2 - row * .062), w * .86, .003, w * .048, chamfer=.001)
    m.soft(keys, x, y + .0165, z - w * .19, w * .3, .002, w * .16, .001, seg=1, bottom=False)
    rot, h = turn(x=14), w * .64
    at = np.array((x, y + .012 + h / 2 * math.cos(math.radians(14)), z + d / 2 - .012 + h / 2 * math.sin(math.radians(14))))
    m.soft(color, at[0], at[1] - h / 2, at[2], w, h, .012, .005, rot, seg=1)
    if kind == 'jeu':
        shapes = (('violet', 0, 0, .93, .9), ('noir', 0, -.32, .93, .26), ('neon', .1, .03, .28, .4), ('neon', .1, .28, .14, .14), ('orange', -.25, .18, .13, .16), ('orange', .33, -.12, .08, .16))
    else:
        shapes = (('ciel', 0, 0, .93, .9), ('blanc', -.18, .1, .44, .5), ('nuit', .26, 0, .3, .7), ('orange', -.18, -.3, .44, .1), ('ciel', -.18, .22, .36, .06), ('ciel', -.22, .1, .28, .05))
    for k, (tint, a, b, c, e) in enumerate(shapes):
        flat(m, tint, a * w, b * h, c * w, e * h, at, rot, .0065 + k * .0008)


def office_chair(m, z, color, back=.42, x=0, base='graphite', arms=None, look='simple'):
    """Siège à roulettes, tourné vers la table (+Z)."""
    for k in range(5):
        a = k * 2 * math.pi / 5 + math.pi / 2
        c, s = math.cos(a), math.sin(a)
        m.tube(base, [(x + .02 * c, .1, z + .02 * s), (x + .13 * c, .085, z + .13 * s), (x + .25 * c, .06, z + .25 * s)], [.024, .019, .014], 6)
        m.lathe('noir', smooth([(0, -.014), (.028, -.014), (.028, .014), (0, .014)], .006, 1), x + .25 * c, .028, z + .25 * s, turn(y=-math.degrees(a)) @ turn(x=90), 10)
    m.lathe(base, [(.03, .08), (.03, .24), (.018, .245), (.018, .4)], x, 0, z, n=10)
    m.soft(base, x, .375, z, .24, .03, .22, .01, seg=1)
    m.soft(color, x, .4, z, .47, .09, .45, .042, cells=(2, 1, 2), crown=.012)
    if look == 'coque':
        # Une coque basse qui se referme en accoudoirs.
        rows = []
        for t in np.linspace(-1, 1, 13):
            a, high = t * 1.75, .62 + (back - .1) * max(0, math.cos(t * 1.5)) ** 1.2
            c, q = math.sin(a), -math.cos(a)
            rows.append([(x + (.235 + o) * c, y, z + .02 + (.235 + o) * q - .1 * max(0, -q) * (y - .42)) for o, y in ((-.02, .42), (-.03, .5), (-.024, high - .02), (0, high), (.024, high - .02), (.032, .5), (.02, .42))])
        n = 7
        m.keep(color, [p for row in rows for p in row], [(i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n) for i in range(12) for j in range(n)] + [tuple(range(n)), tuple(12 * n + j for j in range(n))[::-1]], angle=70)
        return
    if look == 'filet':
        # Dossier ajouré : un cadre, une toile et l'appui-tête.
        frame = [(-.17, .56), (-.2, .75), (-.18, .54 + back - .06), (-.1, .54 + back), (.1, .54 + back), (.18, .54 + back - .06), (.2, .75), (.17, .56), (.08, .53), (-.08, .53)]
        place = lambda a, b: (x + a, b, z - .235 - .1 * (b - .54) + 1.1 * a * a - .02 * math.sin((b - .54) / back * math.pi) * -1)
        m.tube(base, [place(a, b) for a, b in frame], .014, 7, closed=True)
        for b in np.linspace(.58, .54 + back - .05, 9):
            m.tube(color, [place(a, b) for a in (-.185, -.09, 0, .09, .185)], .011, 5)
        m.tube(base, [(x, .4, z - .1), (x, .4, z - .24), (x, .5, z - .27), place(0, .78)], [.018, .02, .02, .014], 7)
        m.soft(color, x, .56 + back, z - .31, .28, .12, .06, .028, turn(x=-6), cells=(3, 1, 1), form=lambda p: (p[0], p[1], p[2] + 1. * p[0] ** 2))
        for side in (-1, 1):
            m.tube(base, [(x + side * .2, .41, z), (x + side * .27, .43, z), (x + side * .275, .6, z - .02)], .014, 6)
            m.soft(base, x + side * .275, .6, z, .06, .03, .25, .012, seg=1)
        return
    m.tube(base, [(x, .39, z - .1), (x, .4, z - .25), (x, .5, z - .285), (x, .54 + back * .5, z - .275)], [.018, .02, .02, .014], 7)
    m.soft(color, x, .54, z - .235, .43, back, .075, .036, turn(x=-6), cells=(3, 2, 1), form=lambda p: (p[0] * (1 - .12 * max(0, p[1] / back * 2) ** 2), p[1], p[2] + 1. * p[0] ** 2 + .015 * math.cos(p[1] / back * math.pi)))
    if arms:
        for side in (-1, 1):
            m.tube(base, [(x + side * .2, .41, z), (x + side * .27, .43, z), (x + side * .275, .6, z - .02)], .014, 6)
            m.soft(arms, x + side * .275, .6, z, .06, .035, .28, .015)


def mouse(m, color, x, y, z):
    m.ball(color, x, y + .004, z, .036, .5, detail=2, sx=.72, sz=1.15)


def monitor(m, frame, x, y, z, w, h, yaw=0, foot=None, top=.76):
    """Écran sur pied. y est le bas de la dalle. Renvoie son centre et sa rotation."""
    rot = turn(y=yaw)
    m.soft(frame, x, y, z, w, h, .03, .01, rot, seg=1)
    if foot:
        behind = rot @ np.array((0, 0, .06)) + (x, 0, z)
        m.tube(foot, [(behind[0], top, behind[2]), (behind[0], y + h * .45, behind[2]), rot @ np.array((0, 0, .01)) + (x, y + h * .5, z)], [.016, .015, .02], 7)
        m.lathe(foot, smooth([(.11, 0), (.11, .008), (.02, .016)], .004, 1), behind[0], top, behind[2], n=20)
    return np.array((x, y + h / 2, z)), rot


@item
def laptop(m):
    """Un portable tout simple, sur une petite table."""
    m.soft('chene', 0, .7, .16, .86, .035, .5, .014)
    feet(m, 'blanc', (-.37, .37), (-.03, .35), .71, .013, .021, .015)
    notebook(m, 0, .735, .1, .37)
    mouse(m, 'noir', .3, .737, .08)
    # La chaise : assise et dossier moulés.
    m.soft('ciel', 0, .42, -.26, .41, .035, .38, .015, cells=(3, 1, 3), crown=-.008)
    feet(m, 'blanc', (-.155, .155), (-.4, -.12), .43, .011, .016, .015)
    m.soft('ciel', 0, .56, -.46, .4, .24, .028, .012, turn(x=-7), cells=(5, 1, 1), form=lambda p: (p[0], p[1] + (.02 * math.cos(p[0] * 7) if p[1] > 0 else 0), p[2] + 1.0 * p[0] ** 2 - .03))
    for x in (-.155, .155):
        m.tube('blanc', [(x, .43, -.4), (x, .6, -.445), (x, .72, -.46)], .012, 7)


@item
def laptop_pro(m):
    """Portable sur support, bureau de noyer, lampe d'architecte et café."""
    m.soft('noyer', 0, .7, .16, .94, .04, .5, .014)
    for x in (-.42, .42):
        m.soft('noir', x, 0, .16, .032, .7, .44, .008, seg=1)
    m.soft('noir', 0, .5, .36, .82, .16, .02, .006, seg=1)
    for x in (-.2, .0):
        m.tube('inox', [(x, .745, .02), (x, .8, .08), (x, .8, .22), (x, .745, .24)], .009, 6)
    notebook(m, -.1, .803, .1, .38, 'inox')
    m.soft('blanc', -.1, .739, -.03, .3, .014, .1, .006, bottom=False)
    for row in range(3):
        m.slab('noir', -.1, .7515, -.058 + row * .027, .27, .003, .02, chamfer=0)
    mouse(m, 'blanc', .14, .742, -.02)
    m.lathe('laiton', smooth([(.062, 0), (.062, .012), (.012, .022)], .005, 1), .34, .74, .28, n=18)
    m.tube('laiton', [(.34, .75, .28), (.37, .92, .3), (.34, 1.06, .27)], .008, 6)
    m.lathe('laiton', smooth([(.085, 0), (.09, .004), (.045, .085), (.02, .1), (0, .1)], .01, 1), .335, 1.02, .255, turn(x=12), 18)
    m.lathe('blanc', smooth([(0, 0), (.028, 0), (.037, .08), (.031, .08), (.027, .02), (0, .02)], .004, 1), .34, .74, .03, n=14)
    m.tube('blanc', [(.374, .8, .03), (.395, .795, .03), (.392, .765, .03), (.368, .76, .03)], .005, 5)
    office_chair(m, -.2, 'cognac', .4, look='coque')


@item
def all_in_one(m):
    """L'ordinateur tient dans l'écran."""
    m.soft('blanc', 0, .7, .16, 1.1, .035, .52, .012)
    for x in (-.5, .5):
        m.soft('chene', x, 0, .16, .035, .7, .46, .008, seg=1)
    m.soft('chene', 0, .52, .37, .98, .16, .018, .005, seg=1)
    m.soft('inox', 0, .734, .24, .22, .012, .18, .004)
    m.soft('inox', 0, .74, .29, .1, .24, .012, .005, turn(x=-8))
    m.soft('blanc', 0, .84, .25, .62, .42, .032, .013)
    evening(m, .57, .32, .925, .2332, 'lumiere')
    m.ball('inox', 0, .882, .235, .009, detail=1, sz=.3)
    m.soft('blanc', 0, .734, .03, .38, .016, .13, .006, bottom=False)
    for row in range(4):
        m.slab('inox', 0, .749, -.012 + row * .028, .35, .0025, .021, chamfer=0)
    mouse(m, 'blanc', .27, .736, .03)
    for k, (h, color) in enumerate(((.2, 'ciel'), (.17, 'blanc'), (.19, 'ciel'))):
        m.slab(color, -.46 + k * .036, .735, .24, .033, h, .15, chamfer=.004)
    office_chair(m, -.3, 'jean')


@item
def gamer_laptop(m):
    """Portable de jeu, bureau à pieds croisés et siège baquet."""
    m.soft('noir', 0, .7, .16, .94, .04, .5, .014)
    m.slab('violet', 0, .71, -.0925, .9, .014, .004, chamfer=0)
    for x in (-.4, .4):
        m.tube('noir', [(x, 0, -.05), (x, .7, .12)], .02, 8)
        m.tube('noir', [(x, 0, .38), (x, .7, .2)], .02, 8)
        m.tube('noir', [(x, .3, .02), (x, .3, .305)], .012, 6)
        m.slab('violet', x + math.copysign(.021, x), .15, .335, .002, .3, .01, turn(x=-14), 0)
    notebook(m, -.06, .74, .12, .44, 'noir', 'violet', 'jeu')
    mouse(m, 'noir', .3, .742, .06)
    m.ball('neon', .3, .757, .035, .008, .4, detail=1)
    racing_chair(m, -.2, 'violet', 'noir')


def racing_chair(m, z, color, stripe, back=.6):
    """Siège baquet : bourrelets, ouvertures et appui-tête."""
    office_chair(m, z, color, back)
    rot = turn(x=-6)
    top = np.array((0, .54 + back / 2, z - .235))
    for side in (-1, 1):
        m.soft(color, side * .2, .475, z, .075, .055, .4, .025, seg=1)
        q = rot @ np.array((side * .19, -.06, .05)) + top
        m.soft(color, q[0], q[1] - back * .32, q[2], .07, back * .64, .07, .03, rot, seg=1)
    # Bandes du dossier, devant et derrière.
    for lift, flip in ((-.062, 1),):
        m.soft(stripe, *(rot @ np.array((0, -back * .42, lift + .016)) + top), .13, back * .84, .01, .004, rot, seg=1)
    m.soft(stripe, *(rot @ np.array((0, back * .24, .052)) + top), .24, .1, .05, .022, rot, seg=1)


@item
def creator_set(m):
    """Deux écrans pour travailler, et l'imprimante."""
    m.soft('chene', 0, .7, .14, 1.94, .04, .62, .014)
    for x in (-.86, .86):
        m.soft('blanc', x, .02, .14, .06, .68, .08, .012, seg=1)
        m.soft('blanc', x, 0, .14, .08, .028, .56, .012, seg=1)
    m.soft('blanc', -.6, .1, .2, .4, .56, .44, .014)
    for k in range(3):
        m.soft('blanc', -.6, .115 + k * .18, -.026, .38, .172, .02, .008, seg=1, bottom=False)
        door_handle(m, 'inox', (-.65, .245 + k * .18, -.035), (-.55, .245 + k * .18, -.035), (0, 0, -.016), .005, 5)
    monitor(m, 'graphite', 0, .94, .28, .84, .4, 0, 'graphite', .74)
    evening(m, .8, .36, .962, .2635, 'lumiere')
    at, rot = monitor(m, 'graphite', .59, .86, .24, .3, .5, 18, 'graphite', .74)
    flat(m, 'blanc', 0, 0, .275, .47, at, rot, .0158)
    for k in range(7):
        flat(m, 'ciel', -.02 - .025 * (k % 3) / 2, .18 - k * .06, .2 - .05 * (k % 3), .02, at, rot, .0168)
    m.soft('blanc', -.68, .74, .2, .42, .16, .34, .024)
    m.soft('graphite', -.68, .795, .034, .3, .035, .012, .004, seg=1)
    m.slab('blanc', -.68, .775, -.02, .24, .005, .13, turn(x=-5), 0)
    m.slab('blanc', -.68, .86, .32, .24, .17, .006, turn(x=14), 0)
    m.soft('graphite', 0, .739, 0, .4, .018, .13, .007, bottom=False)
    for row in range(4):
        m.slab('noir', 0, .7555, -.043 + row * .028, .37, .003, .021, chamfer=0)
    mouse(m, 'graphite', .29, .741, 0)
    office_chair(m, -.34, 'emeraude', .5, look='filet')


@item
def pro_desk(m):
    """Bureau de direction : trois écrans et un grand fauteuil de cuir."""
    m.soft('noyer', 0, .7, .06, 1.92, .06, .72, .02)
    m.soft('noir', .72, .05, .08, .42, .65, .6, .014)
    for k in range(3):
        y = .07 + k * .205
        m.soft('noir', .72, y, -.225, .4, .195, .022, .009, bottom=False)
        door_handle(m, 'laiton', (.64, y + .12, -.234), (.8, y + .12, -.234), (0, 0, -.018), .006, 6)
    m.soft('laiton', -.88, 0, .06, .04, .7, .6, .008, seg=1)
    m.soft('noyer', -.18, .35, .33, 1.4, .34, .025, .008, seg=1)
    for index, (x, angle) in enumerate(((-.64, -24), (0, 0), (.64, 24))):
        at, rot = monitor(m, 'noir', x, 1., .28 - abs(x) * .12, .62, .37, angle, 'graphite')
        flat(m, ('ciel', 'lagune', 'emeraude')[index], 0, 0, .59, .34, at, rot, .016)
        for k in range(4):
            h = .08 + .055 * ((k * 2 + index) % 4)
            flat(m, ('jaune', 'blanc', 'feuille', 'blanc')[k], -.2 + k * .1, -.13 + h / 2, .06, h, at, rot, .017)
        flat(m, 'blanc', .205, .06, .1, .012, at, rot, .017)
        flat(m, 'blanc', .205, .02, .1, .012, at, rot, .017)
    m.soft('graphite', -.1, .759, -.08, .46, .022, .16, .008, bottom=False)
    for row in range(4):
        m.slab('noir', -.1, .779, -.132 + row * .034, .43, .003, .026, chamfer=0)
    mouse(m, 'blanc', .24, .761, -.08)
    m.lathe('laiton', smooth([(.072, 0), (.072, .014), (.012, .024), (.01, .27)], .005, 1), -.84, .76, -.1, n=16)
    m.lathe('lumiere', [(.095, .245), (.105, .245), (.108, .25), (.066, .375), (.06, .38), (0, .38)], -.84, .76, -.1, n=20)
    office_chair(m, -.42, 'noir', .68, -.02, 'graphite', 'noir')
    rot = turn(x=-6)
    for k in range(3):
        q = rot @ np.array((0, -.17 + k * .16, .03)) + (-.02, .88, -.655)
        m.soft('noir', q[0], q[1] - .07, q[2] + .012, .34 - .02 * k, .14, .06, .028, rot, seg=1)


@item
def whiteboard(m):
    """Au mur : les objectifs de la semaine."""
    for a in (-1, 1):
        m.soft('inox', a * .448, 1.12, .465, .024, .66, .026, .008, seg=1)
        m.soft('inox', 0, 1.12 if a < 0 else 1.756, .465, .92, .024, .026, .008, seg=1)
        for y in (1.125, 1.747):
            m.soft('gris', a * .444, y, .462, .034, .034, .032, .01, seg=1)
    m.slab('blanc', 0, 1.13, .468, .88, .635, .014, chamfer=0)
    z = .4595
    def stroke(color, points, wide=.012):
        """Un trait de feutre, un peu tremblé."""
        for a, b in zip(points, points[1:]):
            dx, dy = b[0] - a[0], b[1] - a[1]
            k = wide / 2 / math.hypot(dx, dy)
            n = (-dy * k, dx * k)
            m.plate(color, [(a[0] - n[0], a[1] - n[1]), (b[0] - n[0], b[1] - n[1]), (b[0] + n[0], b[1] + n[1]), (a[0] + n[0], a[1] + n[1])], z)
    for k, (w, color) in enumerate(((.5, 'ciel'), (.36, 'noir'), (.44, 'noir'), (.28, 'rouge'))):
        y = 1.65 - k * .1
        if k < 2:
            stroke('feuille', [(-.385, y + .005), (-.37, y - .012), (-.34, y + .025)])
        else:
            stroke('gris', [(-.38, y - .015), (-.345, y - .015), (-.345, y + .018), (-.38, y + .018), (-.38, y - .015)], .006)
        stroke(color, [(-.3 + w * t, y + .004 * math.sin(t * 9 + k)) for t in np.linspace(0, 1, 5)], .014)
    stroke('noir', [(.12, 1.42), (.12, 1.18), (.42, 1.18)], .006)
    for k, h in enumerate((.06, .1, .14, .2)):
        m.plate('orange', [(.15 + k * .066, 1.185), (.196 + k * .066, 1.185), (.196 + k * .066, 1.185 + h), (.15 + k * .066, 1.185 + h)], z)
    m.soft('inox', 0, 1.1, .435, .5, .016, .06, .006)
    for x, color in ((-.15, 'rouge'), (-.02, 'ciel'), (.1, 'noir')):
        m.tube(color, [(x, 1.125, .43), (x + .075, 1.125, .43), (x + .078, 1.125, .43), (x + .1, 1.125, .43)], [.009, .009, .0105, .0105], 7)


@item
def filing_cabinet(m):
    """Classeur à quatre tiroirs, une plante dessus."""
    m.soft('noir', 0, 0, .15, .42, .04, .46, .006, seg=1)
    m.soft('gris', 0, .02, .15, .46, 1.24, .5, .014)
    for k in range(4):
        y = .045 + k * .302
        m.soft('blanc', 0, y, -.112, .43, .292, .03, .012, bottom=False)
        m.soft('noir', 0, y + .15, -.132, .15, .024, .024, .009, bottom=False)
        m.soft('gris', 0, y + .2, -.1275, .1, .05, .004, .0015, seg=1)
        m.plate('jaune', [(-.042, y + .208), (.042, y + .208), (.042, y + .242), (-.042, y + .242)], -.1302)
    m.lathe('orange', smooth([(0, 0), (.062, 0), (.085, .1), (.09, .1), (.09, .125), (.076, .125), (.07, .105), (0, .105)], .006, 1), 0, 1.26, .14, n=18)
    leaves(m, 0, 1.36, .14, .22, .14, 11, .028, 6, 'plante', .45)


@item
def printer_stand(m):
    """Imprimante sur son petit meuble."""
    feet(m, 'noir', (-.24, .24), (-.04, .28), .11, .013, .019, .012)
    m.soft('chene', 0, .1, .12, .6, .42, .46, .016)
    m.soft('blanc', 0, .13, -.113, .56, .36, .022, .009, bottom=False)
    door_handle(m, 'noir', (-.06, .43, -.123), (.06, .43, -.123), (0, 0, -.02), .006, 6)
    m.soft('graphite', 0, .52, .12, .46, .2, .38, .03, cells=(2, 1, 2), crown=.004)
    m.soft('noir', 0, .57, -.066, .35, .055, .012, .005, seg=1)
    m.soft('graphite', 0, .535, -.12, .27, .012, .14, .004, turn(x=-6), seg=1)
    m.slab('blanc', 0, .553, -.13, .24, .005, .16, turn(x=-6), 0)
    for k in range(3):
        m.slab('graphite', -.02 * k, .5605 - k * .0025, -.17 + k * .03, .16 - .03 * k, .001, .006, turn(x=-6), 0)
    m.slab('blanc', 0, .69, .285, .24, .22, .006, turn(x=14), 0)
    m.soft('graphite', 0, .7, .31, .27, .12, .012, .005, turn(x=14), seg=1)
    m.soft('noir', .14, .716, -.02, .13, .01, .08, .004, seg=1, bottom=False)
    m.slab('neon', .15, .7235, -.02, .08, .004, .05, chamfer=0)


# ---------------------------------------------------------------- Froid

def fan_head(m, x, y, z, r, cage='graphite', blade='ciel', wires=16):
    """La cage ronde et ses trois pales, face au joueur."""
    def at(q, a, depth):
        return (x + q * math.cos(a), y + q * math.sin(a), z - depth)

    for q, depth, thick in ((r, .0, .009), (r * .96, .045, .004), (r * .62, .078, .004), (r * .96, -.045, .004)):
        m.tube(cage, [at(q, a, depth) for a in np.linspace(0, 2 * math.pi, 29)[:-1]], thick, 5, closed=True)
    for k in range(wires):
        a = k * 2 * math.pi / wires
        m.tube(cage, [at(q, a, d) for q, d in ((.03, .086), (r * .62, .078), (r * .96, .045), (r, 0))], .0025, 3)
        if k % 2 == 0:
            m.tube(cage, [at(q, a, d) for q, d in ((r, 0), (r * .96, -.045), (.05, -.06))], .0025, 3)
    for k in range(3):
        a = k * 2 * math.pi / 3 + .4
        rows = [[at(q * r, a + spread * wide, .012 + twist * wide) for wide in (-1, -.35, .35, 1)] for q, spread, twist in ((.13, .7, .012), (.4, .62, .02), (.72, .56, .022), (.86, .42, .018))]
        leaf_sheet(m, blade, [p for row in rows for p in row], [(i * 4 + j, (i + 1) * 4 + j, (i + 1) * 4 + j + 1, i * 4 + j + 1) for i in range(3) for j in range(3)])
    m.lathe(cage, smooth([(0, -.13), (.04, -.13), (.055, -.09), (.055, -.03), (.03, 0), (.036, .084), (.03, .1), (0, .104)], .012, 1), x, y, z, turn(x=-90), 16)


@item
def table_fan(m):
    """Ventilateur posé sur une petite table."""
    m.soft('chene', 0, .44, .05, .5, .035, .42, .014)
    feet(m, 'chene', (-.2, .2), (-.11, .21), .45, .014, .022, .012)
    m.lathe('blanc', smooth([(.13, 0), (.13, .015), (.1, .035), (.03, .055), (.022, .09), (.022, .26)], .012, 1), 0, .475, .11, n=22)
    for k in range(3):
        m.soft('blanc', -.04 + k * .04, .5, .015, .024, .014, .02, .005, seg=1)
    fan_head(m, 0, .8, .085, .2, 'blanc', 'ciel')


@item
def ceiling_fan(m):
    """Plafonnier : il pend à 2,4 m."""
    m.lathe('noyer', smooth([(0, 2.17), (.1, 2.17), (.125, 2.21), (.125, 2.25), (.08, 2.3), (.02, 2.31), (.016, 2.43), (.045, 2.45), (.075, 2.5), (0, 2.5)], .012, 1), n=22)
    m.lathe('laiton', smooth([(.105, 2.165), (.108, 2.18), (.1, 2.19)], .004, 1), n=22)
    m.lathe('lumiere', smooth([(0, 2.075), (.06, 2.085), (.095, 2.13), (.1, 2.17)], .02, 2), n=20)
    for k in range(4):
        rot = turn(y=k * 90 + 20)
        m.soft('laiton', *(rot @ np.array((.17, 2.222, 0))), .16, .01, .045, .004, rot, seg=1, form=lambda p: (p[0], p[1], p[2] * (1 + .5 * p[0] / .08)))
        m.soft('noyer', *(rot @ np.array((.49, 2.226, 0))), .54, .014, .15, .006, rot @ turn(x=9), cells=(3, 1, 1), form=lambda p: (p[0], p[1], p[2] * (1 + .16 * p[0] / .27) * (1 if p[0] < .25 else .8)))


@item
def charge_fan(m):
    """Rechargeable : il tourne encore pendant le délestage, et il éclaire."""
    m.soft('jaune', 0, 0, .05, .36, .26, .22, .05, cells=(1, 1, 1), seg=3)
    m.soft('noir', 0, .045, -.057, .25, .15, .014, .006, seg=1)
    for x in (-.072, 0, .072):
        m.soft('lumiere', x, .06, -.063, .056, .12, .01, .004, seg=1)
    for x in (-.17, .17):
        for z in (-.035, .13):
            m.soft('noir', x * .9, -.002, z, .05, .03, .04, .008, seg=1)
    m.lathe('noir', smooth([(.034, .25), (.03, .3), (.018, .31), (.018, .9), (0, .91)], .006, 1), 0, 0, .1, n=12)
    fan_head(m, 0, 1.02, .055, .22, 'noir', 'jaune')
    m.tube('noir', [(-.1, .25, .05), (-.1, .32, .05), (-.08, .335, .05), (.08, .335, .05), (.1, .32, .05), (.1, .25, .05)], .012, 7)


@item
def tower_fan(m):
    """Colonne d'air fine et ronde."""
    m.lathe('noir', smooth([(.17, 0), (.17, .018), (.07, .035), (.05, .09)], .01, 1), n=28)
    m.soft('blanc', 0, .08, 0, .22, 1.02, .22, .1, cells=(1, 1, 1), seg=4)
    m.soft('graphite', 0, .19, -.097, .13, .75, .028, .012)
    for k in range(18):
        m.slab('blanc', 0, .21 + k * .0405, -.112, .118, .009, .012, turn(x=-20), 0)
    m.soft('noir', 0, .98, -.104, .085, .055, .014, .006, seg=1)
    panel(m, 'neon', 0, 1.008, .055, .025, -.1118, .006)


@item
def mist_fan(m):
    """Brumisateur : un ventilateur et son réservoir d'eau."""
    m.soft('graphite', 0, .05, .02, .44, .42, .36, .05, cells=(1, 1, 1), seg=3)
    m.soft('noir', 0, .11, -.156, .33, .27, .014, .006, seg=1)
    m.soft('eau', 0, .125, -.163, .3, .2, .01, .004, seg=1)
    m.tube('inox', [(-.06, .47, .02), (.06, .47, .02)], .02, 8)
    for x in (-.16, .16):
        for z in (-.11, .15):
            wheel(m, 'noir', x, .03, z, .032, .014, 12)
    m.lathe('graphite', smooth([(.04, .46), (.036, .5), (.02, .52), (.02, 1.15), (0, 1.16)], .008, 1), 0, 0, .09, n=12)
    fan_head(m, 0, 1.25, .045, .26, 'graphite', 'inox')
    rng = np.random.default_rng(3)
    for _ in range(18):
        a, q, far = rng.uniform(0, 6.28), rng.uniform(.02, .2), rng.uniform(0, .22)
        m.ball('mousse', q * (1 + far) * math.cos(a), 1.25 + q * (1 + far) * math.sin(a), -.1 - far, rng.uniform(.008, .017), detail=1)


def split(m, w, color, line, tag, band=None, shape='rond'):
    """Unité murale galbée, dos au mur, à 1,95 m, volet ouvert."""
    profile = {'rond': [(.445, 1.95), (.3, 1.95), (.262, 1.985), (.235, 2.05), (.228, 2.14), (.24, 2.21), (.27, 2.245), (.32, 2.25), (.445, 2.25)],
               'vague': [(.445, 1.96), (.33, 1.95), (.28, 1.965), (.246, 2.0), (.232, 2.03), (.229, 2.06), (.24, 2.12), (.262, 2.18), (.29, 2.23), (.33, 2.25), (.445, 2.25)],
               'taille': [(.445, 1.95), (.29, 1.95), (.228, 2.0), (.228, 2.2), (.262, 2.25), (.445, 2.25)]}[shape]
    n, points = len(profile), []
    for x, squeeze in ((-w / 2, .93), (-w / 2 + .012, 1.), (w / 2 - .012, 1.), (w / 2, .93)):
        points += [(x, 2.1 + (y - 2.1) * squeeze, .445 + (z - .445) * squeeze) for z, y in profile]
    faces = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(3) for k in range(n)]
    m.keep(color, points, faces + [tuple(range(n))[::-1], tuple(3 * n + k for k in range(n))], angle=35)
    m.slab('graphite', 0, 1.947, .3, w * .86, .012, .085, chamfer=.003)
    m.soft('blanc', 0, 1.945, .235, w * .84, .01, .075, .004, turn(x=28), seg=1)
    if shape == 'rond':
        m.slab(line, 0, 2.02, .2432, w * .92, .007, .008, turn(x=22), 0)
        panel(m, tag, w * .34, 2.13, .075, .034, .2275, .01)
    elif shape == 'vague':
        # Une vague lumineuse en travers de la façade.
        m.tube(line, [(x, 2.045 + .012 * math.sin(x * 7), .229) for x in np.linspace(-w * .46, w * .46, 15)], .005, 5)
        for k in range(3):
            m.slab(band, 0, 2.15 + k * .022, .252 + k * .009, w * .5 - k * .06, .006, .008, turn(x=-22), 0)
        panel(m, tag, w * .36, 2.085, .05, .03, .2305, .012)
    else:
        for y in (2.035, 2.185):
            m.soft(line, 0, y, .2275, w * .95, .01, .01, .003, seg=1)
        for k in range(14):
            m.slab('graphite', -w * .4 + k * w * .046, 2.06, .226, .012, .11, .012, chamfer=.004)
        panel(m, tag, w * .37, 2.115, .085, .05, .2268, .012)
        for x in (-1, 1):
            m.soft(line, x * (w / 2 - .012), 1.96, .3, .008, .28, .13, .003, seg=1)


@item
def ac_one(m):
    """Petit split d'entrée de gamme."""
    split(m, .76, 'blanc', 'gris', 'feuille')


@item
def ac_inverter(m):
    """Split à liseré bleu."""
    split(m, .86, 'blanc', 'neon', 'neon', 'inox', 'vague')


@item
def ac_big(m):
    """Grand split noir et laiton."""
    split(m, .98, 'graphite', 'laiton', 'neon', 'laiton', 'taille')


def louvers(m, frame, slat, x, y, z, w, h, count, tilt=25):
    """Une grille : le fond sombre et ses lames penchées."""
    m.soft(frame, x, y, z, w, h, .016, .006, seg=1)
    for k in range(count):
        m.slab(slat, x, y + h * (k + .5) / count - .008, z - .01, w * .93, .012, .018, turn(x=tilt), .003)


@item
def tower_ac(m):
    """Climatiseur colonne : un cylindre galbé, sa bouche en hauteur."""
    m.soft('noir', 0, 0, .2, .46, .05, .28, .008, seg=1)
    front = lambda x: .36 - .355 * math.sqrt(max(0, 1 - (x / .262) ** 2)) ** .8
    n = 17
    xs = [-.26 * math.cos(a) for a in np.linspace(0, math.pi, n)]
    def ring(k, y):
        return [(x * k, y, .36 - (.36 - front(x)) * k) for x in xs] + [(.26 * k, y, .36), (-.26 * k, y, .36)]
    levels = [ring(.94, .04), ring(1, .07), ring(1, 1.76), ring(.95, 1.805), ring(.8, 1.82)]
    c = n + 2
    m.keep('blanc', [p for q in levels for p in q], [(i * c + k, (i + 1) * c + k, (i + 1) * c + (k + 1) % c, i * c + (k + 1) % c) for i in range(4) for k in range(c)] + [tuple(4 * c + k for k in range(c))[::-1], tuple(range(c))], angle=50)
    # La bouche et ses lames suivent la courbe.
    def curved(color, y, h, half, out):
        pts = np.linspace(-half, half, 9)
        m.keep(color, [(x, v, front(x) - out) for v in (y, y + h) for x in pts], [(k, 9 + k, 10 + k, k + 1) for k in range(8)], angle=70)
    curved('noir', 1.16, .5, .19, .002)
    for k in range(9):
        m.tube('inox', [(x, 1.19 + k * .054, front(x) - .006) for x in np.linspace(-.18, .18, 9)], .007, 5)
    curved('noir', 1.02, .08, .09, .002)
    curved('eau', 1.035, .05, .07, .003)
    m.tube('laiton', [(x, .94, front(x) - .001) for x in np.linspace(-.24, .24, 13)], .006, 5)
    for k in range(8):
        m.tube('gris', [(x, .14 + k * .06, front(x)) for x in np.linspace(-.19, .19, 9)], .008, 5)


@item
def column_ac(m):
    """Armoire froide de 3 chevaux, pour un grand salon."""
    m.soft('graphite', 0, 0, .1, .5, .06, .36, .008, seg=1)
    m.soft('blanc', 0, .05, .1, .54, 1.75, .4, .035, cells=(2, 1, 1))
    m.soft('blanc', 0, 1.62, -.1, .46, .12, .016, .007, seg=1)
    louvers(m, 'graphite', 'blanc', 0, 1.32, -.1, .46, .28, 7)
    m.soft('noir', 0, 1.18, -.1, .22, .1, .014, .006, seg=1)
    panel(m, 'neon', 0, 1.23, .12, .04, -.1078, .01)
    m.soft('blanc', 0, .1, -.1, .47, .8, .014, .006, seg=1)
    for k in range(10):
        m.soft('gris', 0, .14 + k * .073, -.108, .41, .03, .008, .003, seg=1)


@item
def portable_ac(m):
    """Climatiseur mobile et sa gaine."""
    m.soft('blanc', 0, .07, .02, .46, .76, .38, .07, seg=3)
    for x in (-.16, .16):
        for z in (-.1, .14):
            wheel(m, 'noir', x, .036, z, .036, .015, 12)
    louvers(m, 'graphite', 'blanc', 0, .6, -.166, .35, .14, 5, 20)
    for k in range(5):
        m.soft('blanc', 0, .18 + k * .045, -.17, .3, .02, .01, .004, seg=1)
    m.soft('noir', 0, .822, -.02, .22, .016, .13, .006, bottom=False)
    m.slab('neon', 0, .8365, -.02, .08, .003, .045, chamfer=0)
    for a in (-.075, .075):
        m.ball('blanc', a, .838, -.02, .012, .4, detail=1)
    # La gaine annelée : le rayon ondule le long d'une courbe douce.
    knots = [(0, .5, .2), (0, .62, .3), (.005, .8, .355), (.015, 1.0, .375), (.02, 1.3, .38)]
    path, radii = [], []
    count = 41
    for k in range(count):
        t = k / (count - 1) * (len(knots) - 1)
        i = min(len(knots) - 2, int(t))
        f = t - i
        path.append(tuple(np.array(knots[i]) * (1 - f) + np.array(knots[i + 1]) * f))
        radii.append(.064 if k % 2 else .046)
    m.tube('gris', path, radii, 14, angle=30)


# ---------------------------------------------------------------- Repas (suite)

@item
def bistro_table(m):
    """Guéridon de marbre cerclé de laiton, deux cafés."""
    m.lathe('noir', smooth([(.24, 0), (.24, .015), (.12, .035), (.05, .06), (.028, .12), (.026, .55), (.05, .64), (.16, .695), (.16, .702)], .015, 1), n=24)
    m.lathe('marbre', smooth([(0, .7), (.345, .7), (.345, .735), (0, .735)], .004, 1), n=36)
    m.tube('laiton', [(.347 * math.cos(a), .718, .347 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 37)[:-1]], .012, 6, closed=True)
    for x, z in ((-.08, .09), (.12, -.08)):
        m.lathe('blanc', smooth([(0, 0), (.045, 0), (.062, .01), (.045, .006), (0, .006)], .002, 1), x, .735, z, n=18)
        m.lathe('blanc', smooth([(.02, .006), (.038, .055), (.033, .055), (.018, .014), (0, .014)], .004, 1), x, .735, z, n=16)
        m.tube('blanc', [(x + .034, .78, z), (x + .052, .775, z), (x + .046, .757, z), (x + .03, .755, z)], .004, 5)


@item
def glass_table(m):
    """Quatre places, plateau de verre sur piètement croisé."""
    m.soft('verre', 0, .72, 0, 1.4, .022, .5, .008)
    for x in (-.45, .45):
        for a, b in ((-1, 1), (1, -1)):
            m.tube('chrome', [(x + a * .2, 0, -.16), (x + a * .02, .36, -.0 + a * .012), (x + b * .2, .72, .16)], .016, 8)
        m.lathe('chrome', smooth([(.03, .34), (.03, .38), (0, .38)], .006, 1), x, 0, 0, n=12)
    m.tube('chrome', [(-.45, .36, 0), (.45, .36, 0)], .012, 8)
    for x in (-.4, .4):
        for side in (-1, 1):
            z, rot = side * .32, turn(y=0 if side > 0 else 180)
            m.soft('noir', x, .42, z, .4, .06, .3, .026, cells=(2, 1, 2), crown=.006)
            m.soft('noir', x, .47, z + side * .145, .38, .43, .035, .016, rot @ turn(x=5), cells=(3, 1, 1), form=lambda p: (p[0] * (1 - .08 * max(0, p[1] / .21)), p[1], p[2] + .5 * (.036 - p[0] ** 2)), seg=1)
            for a in (-.16, .16):
                for b in (-.12, .12):
                    m.tube('chrome', [(x + a * 1.06, 0, z + b * 1.1), (x + a, .43, z + b)], .01, 6)
    vase(m, 'orange', 0, .742, 0, .085, .21, 18)
    leaves(m, 0, .93, 0, .2, .2, 10, .03, 5)


@item
def home_bar(m):
    """Le bar du salon : comptoir, bouteilles et tabourets."""
    m.soft('noyer', 0, 0, .06, 1.8, 1.02, .34, .012, seg=1)
    m.soft('noir', 0, 1.015, 0, 1.9, .055, .5, .02)
    for k in range(21):
        m.slab('chene', -.84 + k * .084, .07, -.116, .056, .88, .02, chamfer=.008)
    m.slab('lumiere', 0, .97, -.122, 1.76, .018, .008, chamfer=0)
    m.tube('laiton', [(-.86, .18, -.2), (.86, .18, -.2)], .016, 8)
    for x in (-.7, 0, .7):
        m.tube('laiton', [(x, .18, -.2), (x, .18, -.11)], .01, 6)
    m.soft('noyer', 0, 1.35, .4, 1.7, .03, .16, .008, seg=1)
    m.soft('noyer', 0, 1.7, .4, 1.7, .03, .16, .008, seg=1)
    for x in (-.86, .86):
        m.soft('noyer', x, .9, .4, .04, 1.1, .18, .01, seg=1)
    tints, shapes = ('emeraude', 'cognac', 'rubis', 'verre', 'jaune'), ([(0, 0), (.034, 0), (.036, .15), (.013, .2), (.013, .26), (0, .26)], [(0, 0), (.044, 0), (.046, .1), (.014, .15), (.014, .22), (0, .22)], [(0, 0), (.03, 0), (.03, .17), (.012, .21), (.012, .28), (0, .28)])
    for row, y in enumerate((1.38, 1.73)):
        for k in range(9):
            m.lathe(tints[(k * 3 + row * 2) % 5], smooth(shapes[(k + row) % 3], .008, 1), -.7 + k * .175, y, .4, n=10)
    for x in (-.45, .45):
        m.lathe('laiton', smooth([(.16, 0), (.16, .014), (.05, .03), (.018, .06), (.016, .66), (.06, .69)], .01, 1), x, 0, -.32, n=18)
        m.tube('laiton', [(x + .11 * math.cos(a), .26, -.32 + .11 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 17)[:-1]], .008, 5, closed=True)
        m.lathe('cognac', smooth([(0, .67), (.15, .67), (.165, .71), (.14, .745), (0, .755)], .02, 1), x, 0, -.32, n=22)


# ---------------------------------------------------------------- Décoration

WALL = .415


def disc(cx, cy, r, tall=1., n=20):
    return [(cx + r * math.cos(a), cy + r * tall * math.sin(a)) for a in np.linspace(0, 2 * math.pi, n + 1)[:-1]]


def box2(x, y, w, h):
    return [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]


def framed(m, wood, ground, x, y, w, h, edge=.03, deep=.034, inset=0., mat=None):
    """Cadre mouluré. Renvoie de quoi peindre : paint(couleur, contour, couche), en mètres depuis le milieu du tableau."""
    for a in (-1, 1):
        m.soft(wood, x + a * (w / 2 - edge / 2), y, WALL - deep / 2, edge, h, deep, .007, seg=1)
        m.soft(wood, x, y + (h - edge if a > 0 else 0), WALL - deep / 2, w - edge * 1.6, edge, deep, .007, seg=1)
    front = WALL - deep * .45
    m.keep(wood, [(x + a * (w / 2 - edge * .6), y + h / 2 + b * (h / 2 - edge * .6), WALL - .003) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2, 3)])
    m.plate(mat or ground, box2(x - w / 2 + edge * .8, y + edge * .8, w - edge * 1.6, h - edge * 1.6), front)
    cy = y + h / 2

    def paint(color, outline, layer=1):
        m.plate(color, [(x + a, cy + b) for a, b in outline], front - layer * .0009)
    if mat:
        paint(ground, box2(-w / 2 + edge + inset, -h / 2 + edge + inset, w - 2 * (edge + inset), h - 2 * (edge + inset)), .5)
    return paint


@item
def art_wax(m):
    """Trois carrés de pagne, trois motifs différents."""
    paint = framed(m, 'noir', 'orange', 0, 1.02, .34, .34, .022)
    for i in range(3):
        for j in range(3):
            x, y = (i - 1) * .096, (j - 1) * .096
            paint('nuit', disc(x, y, .043, n=16))
            paint('jaune', disc(x, y, .029, n=14), 2)
            paint('nuit', disc(x, y, .011, n=8), 3)
    paint = framed(m, 'noir', 'ciel', 0, 1.39, .34, .34, .022)
    for j in range(4):
        for i in range(4):
            x, y = -.108 + i * .072, -.108 + j * .072
            up = 1 if (i + j) % 2 else -1
            paint('blanc' if (i + j) % 2 else 'orange', [(x - .03, y - .026 * up), (x + .03, y - .026 * up), (x, y + .03 * up)])
    paint = framed(m, 'noir', 'feuille', 0, 1.76, .34, .34, .022)
    for k in range(12):
        a = k * math.pi / 6
        c, q = math.cos(a), math.sin(a)
        paint('jaune', [(.04 * c - .02 * q, .04 * q + .02 * c), (.135 * c, .135 * q), (.04 * c + .02 * q, .04 * q - .02 * c), (.03 * c, .03 * q)])
    paint('rouge', disc(0, 0, .042, n=16), 2)
    paint('jaune', disc(0, 0, .018, n=10), 3)
    for x in (-.112, .112):
        for y in (-.112, .112):
            paint('rouge', disc(x, y, .024, n=10))


@item
def art_lagoon(m):
    """La lagune au soir, pirogue et palmiers."""
    paint = framed(m, 'chene', 'soir', 0, 1.28, .94, .64, .032)
    w, h = .438, .288
    paint('orange', [(-w, -.07)] + [(x, .06 + .03 * math.sin(x * 8)) for x in np.linspace(-w, w, 13)] + [(w, -.07)])
    paint('lumiere', disc(.16, -.0, .095, n=24), 2)
    paint('noir', [(-w, -.04)] + [(x, -.03 + .02 * abs(math.sin(x * 14))) for x in np.linspace(-w, -.02, 9)] + [(.1, -.055), (-w, -.055)], 3)
    paint('lagune', box2(-w, -h, 2 * w, h - .05), 4)
    for k, half in enumerate((.1, .075, .09, .05)):
        y = -.085 - k * .035
        paint('soir', [(.16 - half, y), (.16 - half * .6, y - .006), (.16 + half * .6, y - .006), (.16 + half, y), (.16 + half * .6, y + .006), (.16 - half * .6, y + .006)], 5)
    paint('noir', [(-.36, -.13), (-.3, -.175), (-.08, -.175), (.0, -.12), (-.09, -.148), (-.29, -.15)], 6)
    paint('noir', [(-.2, -.15), (-.165, -.15), (-.16, -.07), (-.18, -.05), (-.2, -.07)], 6)
    paint('noir', disc(-.18, -.03, .018, n=10), 6)
    paint('noir', [(-.165, -.09), (-.09, -.2), (-.083, -.195), (-.16, -.08)], 6)
    for x, y, s, bend in ((-.3, .13, 1., .04), (-.235, .05, .7, -.03)):
        paint('noir', [(x - .012 * s + bend, -.13), (x + .014 * s + bend, -.13), (x + .008, y), (x - .006, y)], 7)
        for angle in (-55, -15, 25, 70, 115, 160, 200, 235):
            a = math.radians(angle)
            c, q, far = math.cos(a), math.sin(a), .12 * s
            paint('noir', [(x, y), (x + far * .5 * c - .013 * q, y + far * .5 * q + .013 * abs(c) + .012), (x + far * c, y + far * q - .025 * s), (x + far * .5 * c, y + far * .5 * q - .008)], 7)


@item
def painting(m):
    """Un marché d'Abidjan, au mur."""
    paint = framed(m, 'noyer', 'jaune', 0, 1.3, .82, .62, .04)
    w, h = .362, .264
    paint('rouge', disc(.24, .16, .07, n=20))
    paint('orange', [(-w, -h), (w, -h), (w, -.09), (.1, -.06), (-.15, -.1), (-w, -.07)], 2)
    # Un auvent rayé au fond.
    for k in range(6):
        x = -w + k * .07
        paint('rouge' if k % 2 else 'osier', [(x, .13), (x + .07, .13), (x + .06, .2), (x + .01, .2)], 2)
    for k in (0, 6):
        paint('noyer', box2(-w + .004 + k * .069, -.1, .008, .24), 2)
    for k, (x, tall, color) in enumerate(((-.28, .3, 'nuit'), (-.145, .35, 'emeraude'), (0, .29, 'rubis'), (.135, .34, 'ciel'), (.28, .28, 'violet'))):
        y, s = -.24 + .015 * (k % 2), tall / .32
        paint(color, [(x - .06 * s, y), (x + .06 * s, y), (x + .042 * s, y + .12 * s), (x + .05 * s, y + .2 * s), (x + .02, y + .225 * s), (x - .02, y + .225 * s), (x - .05 * s, y + .2 * s), (x - .042 * s, y + .12 * s)], 3)
        paint('jaune' if k % 2 else 'orange', [(x - .045 * s, y + .09 * s), (x + .047 * s, y + .11 * s), (x + .046 * s, y + .13 * s), (x - .044 * s, y + .11 * s)], 4)
        head = y + .262 * s
        paint('marron', disc(x, head, .03, 1.15, 14), 4)
        side = 1 if k % 2 else -1
        paint('marron', [(x + side * .045 * s, y + .19 * s), (x + side * .075, y + .24 * s), (x + side * .05, head + .045), (x + side * .035, head + .04), (x + side * .055, y + .24 * s), (x + side * .025 * s, y + .2 * s)], 4)
        paint(color, [(x - .032, head + .008), (x + .032, head + .008), (x + .024, head + .034), (x - .024, head + .034)], 5)
        paint('osier', [(x - .06, head + .06), (x - .045, head + .034), (x + .045, head + .034), (x + .06, head + .06)], 6)
        for j in range(3):
            paint(('rouge', 'orange', 'emeraude')[(j + k) % 3], disc(x - .034 + j * .034, head + .066, .018, n=8), 5)


@item
def art_abstract(m):
    """Toile abstraite : grandes formes et traits."""
    paint = framed(m, 'noir', 'lin', 0, 1.12, .9, .9, .02)
    paint('brique', disc(-.13, .11, .235, n=30))
    paint('jaune', [(.2 + .16 * math.cos(a) * (1 + .12 * math.sin(3 * a)), -.17 + .16 * math.sin(a) * (1 + .1 * math.cos(2 * a))) for a in np.linspace(0, 2 * math.pi, 25)[:-1]], 2)
    paint('nuit', [(-.35, -.34), (-.02, -.31), (-.05, -.02), (-.1, .04), (-.3, .02), (-.36, -.06)], 3)
    paint('emeraude', [(.12, .06), (.2, .03), (.34, .3), (.27, .34)], 4)
    paint('blanc', disc(-.13, .15, .07, n=20), 4)
    for k in range(4):
        x, y, far = -.07 + k * .085, -.33 + k * .03, .46 - .05 * k
        paint('noir', [(x, y), (x + .012, y - .002), (x + .16 + .012, y + far), (x + .16 + .004, y + far + .004)], 5)
    for k in range(5):
        paint('noir', disc(-.32 + k * .035, .33 + .012 * (k % 2), .008, n=7), 5)


@item
def art_portrait(m):
    """« La reine » : une femme au foulard noué."""
    paint = framed(m, 'laiton', 'emeraude', 0, 1.06, .72, .96, .035)
    paint('jaune', disc(0, .06, .275, n=36))
    paint('rubis', [(-.32, -.445), (.32, -.445), (.31, -.33), (.24, -.25), (.1, -.205), (-.1, -.205), (-.24, -.25), (-.31, -.33)], 2)
    for k in range(3):
        paint('jaune', [(math.cos(a) * (.13 - .02 * k), -.2 + math.sin(a) * (.09 - .014 * k)) for a in np.linspace(math.pi, 2 * math.pi, 12)], 3 + k) if k % 2 == 0 else paint('rubis', [(math.cos(a) * (.13 - .02 * k), -.2 + math.sin(a) * (.09 - .014 * k)) for a in np.linspace(math.pi, 2 * math.pi, 12)], 3 + k)
    paint('marron', [(-.06, -.24), (0, -.265), (.06, -.24), (.05, -.05), (-.05, -.05)], 6)
    paint('marron', [(.125 * math.cos(a) * (1 if math.sin(a) > 0 else .92 - .25 * abs(math.sin(a))), .04 + (.15 if math.sin(a) > 0 else .17) * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 29)[:-1]], 7)
    # Le foulard : une grande torsade et son nœud.
    paint('orange', [(-.13, .1), (-.06, .135), (.06, .135), (.13, .1), (.19, .2), (.17, .31), (.06, .37), (-.08, .36), (-.18, .28), (-.18, .18)], 8)
    paint('orange', disc(.12, .33, .075, n=16), 11)
    paint('nuit', disc(.12, .33, .022, n=12), 12)
    for k in range(4):
        paint('nuit', [(-.17 + k * .01, .165 + k * .05), (.16 - k * .012, .2 + k * .046), (.16 - k * .012, .212 + k * .046), (-.17 + k * .01, .178 + k * .05)], 9)
    for q in (-1, 1):
        paint('noir', [(q * .025, .035), (q * .05, .048), (q * .082, .034), (q * .052, .024)], 8)
        paint('noir', [(q * .02, .072), (q * .055, .09), (q * .09, .074), (q * .055, .081)], 8)
        paint('laiton', disc(q * .128, -.055, .034, n=16), 9)
        paint('emeraude', disc(q * .128, -.055, .015, n=10), 10)
    paint('noir', [(-.012, -.02), (0, -.028), (.012, -.02), (0, -.017)], 8)
    paint('rouge', [(-.04, -.062), (-.015, -.05), (0, -.055), (.015, -.05), (.04, -.062), (.015, -.084), (-.015, -.084)], 8)


@item
def framed_jersey(m):
    """Le maillot encadré, sa plaque dessous."""
    paint = framed(m, 'noir', 'blanc', 0, 1.06, .8, .92, .03, .042)
    front = WALL - .042 * .45
    # Le maillot a une vraie épaisseur.
    body = [(-.19, -.3), (.19, -.3), (.2, .1), (.305, .02), (.36, .13), (.24, .29), (.09, .335), (.05, .29), (-.05, .29), (-.09, .335), (-.24, .29), (-.36, .13), (-.305, .02), (-.2, .1)]
    board(m, 'orange', [(x, 1.52 + y) for x, y in body], front - .012, front, 40)
    def print_(color, outline, layer=1):
        m.plate(color, [(x, 1.52 + y) for x, y in outline], front - .012 - layer * .0009)
    print_('feuille', [(-.09, .335), (-.05, .29), (.05, .29), (.09, .335), (.065, .335), (.04, .31), (-.04, .31), (-.065, .335)])
    for q in (-1, 1):
        print_('feuille', [(q * .305, .02), (q * .36, .13), (q * .343, .152), (q * .288, .04)])
        print_('blanc', [(q * .205, .09), (q * .19, .09), (q * .18, -.3), (q * .19, -.3)])
    # Le numéro 10.
    print_('blanc', [(-.095, -.12), (-.055, -.12), (-.055, .13), (-.085, .13), (-.115, .095), (-.115, .07), (-.095, .08)])
    print_('blanc', disc(.055, .005, .07, 1.8, 24))
    print_('orange', disc(.055, .005, .033, 2.6, 20), 2)
    m.soft('laiton', 0, 1.115, front - .005, .24, .045, .01, .004, seg=1)


@item
def art_triptych(m):
    """La nuit sur le Plateau, en trois panneaux."""
    rng = np.random.default_rng(21)
    skyline, x = [], -.95
    while x < .95:
        w = rng.uniform(.07, .13)
        skyline.append((x, w, rng.uniform(.14, .54), rng.integers(4)))
        x += w + rng.uniform(0, .015)
    for k in range(3):
        cx = (k - 1) * .622
        m.soft('noir', cx, 1.12, WALL - .018, .58, .84, .034, .008, seg=1)
        front, low, high = WALL - .0355, cx - .28, cx + .28
        def paint(color, outline, layer):
            """Garde ce qui tient dans le panneau, en longueur."""
            inside = [(min(high, max(low, a)), b) for a, b in outline]
            if max(a for a, _ in inside) - min(a for a, _ in inside) > .004:
                m.plate(color, inside, front - layer * .0009)
        paint('ciel', box2(low, 1.13, .56, .82), 0)
        paint('soir', [(low, 1.13), (high, 1.13)] + [(a, 1.56 + .03 * math.sin(a * 5)) for a in np.linspace(high, low, 9)], 1)
        if k == 2:
            paint('lumiere', disc(.72, 1.8, .06, n=20), 1)
        for a, w, h, top in skyline:
            roof = [(a + w, 1.28 + h), (a, 1.28 + h)] if top < 2 else [(a + w, 1.28 + h * .9), (a + w * .5, 1.28 + h * 1.08), (a, 1.28 + h * .9)] if top == 2 else [(a + w, 1.28 + h), (a + w * .56, 1.28 + h), (a + w * .5, 1.3 + h * 1.15), (a + w * .44, 1.28 + h), (a, 1.28 + h)]
            paint('tour', [(a, 1.26), (a + w, 1.26)] + roof, 2)
            for j in range(int(h / .055) - 1):
                for q in (.28, .68):
                    if rng.random() < .55 and low < a + w * q - .01 and a + w * q + .01 < high:
                        paint('lumiere', box2(a + w * q - .008, 1.31 + j * .055, .016, .022), 3)
        paint('lagune', box2(low, 1.13, .56, .13), 4)
        paint('blanc', box2(low, 1.258, .56, .012), 5)
        for j in range(3):
            c = cx - .17 + j * .16
            paint('lumiere', [(c - .035, 1.17 + .025 * (j % 2)), (c + .035, 1.17 + .025 * (j % 2)), (c + .025, 1.177 + .025 * (j % 2)), (c - .025, 1.177 + .025 * (j % 2))], 5)


@item
def wall_clock(m):
    """Horloge ronde, douze repères et trois aiguilles."""
    rot = turn(x=-90)
    m.lathe('noir', smooth([(0, 0), (.19, 0), (.2, .008), (.2, .026), (.186, .036), (.176, .034), (.174, .018)], .005, 1), 0, 1.75, WALL, rot, 40)
    m.lathe('blanc', [(.176, .018), (0, .018)], 0, 1.75, WALL, rot, 40)
    face = WALL - .019
    for k in range(12):
        a = k * math.pi / 6
        r0, wide = (.128, .009) if k % 3 == 0 else (.142, .005)
        c, q = math.sin(a), math.cos(a)
        m.plate('noir', [(r0 * c + wide * q, 1.75 + r0 * q - wide * c), (.162 * c + wide * q, 1.75 + .162 * q - wide * c), (.162 * c - wide * q, 1.75 + .162 * q + wide * c), (r0 * c - wide * q, 1.75 + r0 * q + wide * c)], face)
    for angle, far, wide, lift in ((305, .085, .009, .003), (54, .13, .006, .006), (190, .14, .002, .009)):
        a = math.radians(angle)
        c, q = math.sin(a), math.cos(a)
        m.plate('noir', [(-.3 * far * c + wide * q, 1.75 - .3 * far * q - wide * c), (far * c + wide * .5 * q, 1.75 + far * q - wide * .5 * c), (far * c - wide * .5 * q, 1.75 + far * q + wide * .5 * c), (-.3 * far * c - wide * q, 1.75 - .3 * far * q + wide * c)], face - lift)
    m.lathe('noir', smooth([(.013, 0), (.011, .013), (0, .014)], .003, 1), 0, 1.75, face, rot, 14)


@item
def wall_shelf(m):
    """Deux tablettes : plante, livres, vase, photo."""
    for y, x in ((1.75, -.08), (1.35, .08)):
        m.soft('chene', x, y, .33, .74, .032, .18, .011)
        for a in (-.26, .26):
            m.tube('noir', [(x + a, y - .08, .435), (x + a, y - .004, .435), (x + a, y - .004, .27)], .008, 6)
    m.lathe('blanc', smooth([(0, 0), (.036, 0), (.052, .08), (.045, .08), (.042, .068), (0, .068)], .006, 1), -.3, 1.782, .33, n=16)
    for k in range(9):
        a = k * 2.4
        c, q = math.cos(a), math.sin(a)
        reach, drop = .11 + .03 * (k % 3), .03 + .055 * (k % 3)
        knee, tip = np.array((-.3 + c * reach * .6, 1.9 - .012 * (k % 3), .33 + q * reach * .5)), np.array((-.3 + c * reach, 1.87 - drop, .33 + q * reach * .7))
        m.tube('feuille', [(-.3, 1.85, .33), knee], .003, 3)
        side = np.array((-q, 0, c)) * .022
        m.blade('feuille', (np.array((-.3, 1.86, .33)) + knee) / 2, knee + side, tip, knee - side)
    x = .02
    for k, color in enumerate(('rouge', 'nuit', 'jaune', 'blanc')):
        m.slab(color, x + .02, 1.782, .33, .037, .2 - .02 * (k % 3), .13, turn(z=0 if k < 3 else 10), .004)
        x += .04 if k < 2 else .058
    vase(m, 'orange', -.14, 1.382, .33, .06, .16)
    rot = turn(x=8)
    m.soft('noir', .13, 1.382, .36, .17, .22, .015, .005, rot, seg=1)
    for color, a, b, w, h, lift in (('ciel', 0, 0, .14, .19, .0085), ('jaune', .03, .04, .035, .035, .0095), ('blanc', 0, -.06, .14, .07, .0095)):
        m.plate(color, box2(a - w / 2, b - h / 2, w, h), -lift, (.13, 1.492, .36), rot)
    m.ball('laiton', .35, 1.426, .33, .045)


@item
def curtains(m):
    """Deux rideaux aux plis profonds, retenus par une embrasse."""
    m.tube('laiton', [(-.48, 2.3, .33), (.48, 2.3, .33)], .013, 8)
    for x in (-.48, .48):
        m.ball('laiton', x, 2.3, .33, .03, detail=1)
    n = 21
    for side in (-1, 1):
        rows = []
        for y, inner, outer, deep in ((2.27, .13, .47, .026), (2.0, .14, .47, .034), (1.5, .2, .475, .034), (1.15, .27, .48, .026), (1.03, .33, .48, .018), (.9, .28, .48, .026), (.5, .2, .475, .034), (.12, .17, .475, .036)):
            row = []
            for k in range(n):
                t = k / (n - 1)
                row.append((side * (outer + (inner - outer) * t), y, .33 + deep * math.cos(k * math.pi / 2)))
            rows.append(row if side > 0 else row)
        m.cloth('orange', rows if side < 0 else rows[::-1], .008)
        # Le galon plus foncé du bas et le bandeau du haut.
        for y, h, inner in ((.13, .09, .171), (2.17, .09, .133)):
            strip = [[(side * (.476 + (inner - .476) * k / (n - 1)), v, .33 + .036 * math.cos(k * math.pi / 2) - .0095) for k in range(n)] for v in (y + h, y)]
            m.cloth('brique', strip if side < 0 else strip[::-1], .002)
        m.tube('laiton', [(side * (.405 + .085 * math.cos(a)), 1.03 + .018 * math.sin(a), .33 + .036 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 15)[:-1]], .012, 6, closed=True)
        for k in range(5):
            m.tube('laiton', [(side * (.17 + k * .07) + .018 * math.cos(a) * 0, 2.3 + .02 * math.sin(a), .33 + .02 * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 9)[:-1]], .004, 4, closed=True)


@item
def wall_mirror(m):
    """Miroir rond, cadre de laiton en rayons."""
    rot = turn(x=-90)
    m.lathe('laiton', smooth([(0, 0), (.35, 0), (.36, .012), (.35, .028), (.325, .026), (.318, .014)], .006, 1), 0, 1.55, WALL, rot, 40)
    m.lathe('miroir', [(.32, .014), (0, .014)], 0, 1.55, WALL, rot, 40)
    for a, wide in ((-.13, .04), (-.055, .014)):
        m.plate('blanc', [(a - .06, 1.38), (a - .06 + wide, 1.38), (a + .1 + wide, 1.72), (a + .1, 1.72)], WALL - .0155)


def carved_mask(m, x, y, s, wood, paint, long=1., brow=0., triangles=900):
    """Masque sculpté d'un bloc : front bombé, arcades, nez, bouche en saillie. Les yeux et les peintures par-dessus."""
    z, before = .395, len(m.parts)
    m.ball(wood, x, y + .07 * s, z, .135 * s, sy=1.15 * long, sz=.62, detail=3)
    m.ball(wood, x, y - .09 * s * long, z, .105 * s, sy=1.35 * long, sz=.7, detail=3)
    for q in (-1, 1):
        m.tube(wood, [(x, y + .06 * s, z - .088 * s), (x + q * .05 * s, y + .085 * s, z - .088 * s), (x + q * .1 * s, y + .06 * s, z - .06 * s)], [.014 * s, .016 * s, .008 * s], 8)
        m.ball(wood, x + q * .062 * s, y - .06 * s, z - .058 * s, .034 * s, detail=2)
        m.ball(wood, x + q * .134 * s, y + .01 * s, z - .008 * s, .026 * s, sy=1.7, sz=.7, detail=2)
    m.tube(wood, [(x, y + .1 * s, z - .082 * s), (x, y, z - .105 * s), (x, y - .055 * s, z - .118 * s)], [.011 * s, .014 * s, .022 * s], 8)
    m.ball(wood, x, y - .13 * s * long, z - .072 * s, .036 * s, sx=1.15, sy=.75, detail=2)
    if brow:
        m.ball(wood, x, y + .16 * s * long, z - .02 * s, .1 * s, sy=brow, sz=.8, detail=3)
    m.fuse(wood, len(m.parts) - before, .0085 * s, triangles, 3)
    for q in (-1, 1):
        m.ball('noir', x + q * .05 * s, y + .035 * s, z - .076 * s, .026 * s, sx=1.2, sy=.42, sz=.45, detail=2, rot=turn(z=q * 8))
        for k in range(3):
            m.soft(paint, x + q * .075 * s, y - (.05 + .026 * k) * s, z - .079 * s + .006 * k * s, .036 * s, .01 * s, .02 * s, .003 * s, turn(y=q * -28), seg=1)
    m.ball('noir', x, y - .13 * s * long, z - .094 * s, .022 * s, sx=1.2, sy=.55, sz=.5, detail=1)
    m.soft(paint, x, y + .1 * s, z - .092 * s, .016 * s, .085 * s, .02 * s, .004 * s, seg=1)


@item
def wall_mask(m):
    """Grand masque de bois à cornes."""
    for side in (-1, 1):
        m.tube('noyer', [(side * .1, 1.8, .4), (side * .2, 1.94, .395), (side * .238, 2.06, .39), (side * .2, 2.18, .385), (side * .08, 2.232, .38)], [.045, .04, .034, .024, .008], 10)
        for t, (x, y) in enumerate(((.2, 1.94), (.232, 2.02), (.235, 2.1))):
            m.tube('blanc', [(side * x + .037 * math.cos(a) * .9, y + .037 * math.sin(a) * side * .3, .393 + .037 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 13)[:-1]], .005, 4, closed=True)
    carved_mask(m, 0, 1.55, 1.7, 'noyer', 'blanc', 1., 0, 2200)


@item
def mask_trio(m):
    """Trois masques : le rond, le noir à crête d'osier, le petit long."""
    carved_mask(m, -.27, 1.6, 1.15, 'acajou', 'jaune', .95, 0, 900)
    carved_mask(m, .05, 1.74, 1., 'noir', 'rouge', 1.1, 1.1, 900)
    carved_mask(m, .3, 1.46, .9, 'cognac', 'blanc', 1.2, 0, 900)
    for k in range(13):
        a = math.radians(14 + k * 12.7)
        c, q = math.cos(a), math.sin(a)
        m.tube('osier', [(.05 + .09 * c, 1.88 + .06 * q, .4), (.05 + .15 * c, 1.92 + .13 * q, .39), (.05 + .18 * c, 1.93 + .17 * q, .37)], [.006, .008, .003], 5)


@item
def basket_wall(m):
    """Paniers tressés, chacun son dessin."""
    rot = turn(x=-90)
    for index, (x, y, r, a, b) in enumerate(((-.22, 1.72, .24, 'osier', 'nuit'), (.22, 1.8, .18, 'lin', 'brique'), (.16, 1.42, .2, 'osier', 'emeraude'), (-.2, 1.3, .15, 'lin', 'nuit'))):
        depth = lambda t: .012 + .038 * t ** 2.2
        m.lathe(a, smooth([(0, 0), (r * .5, 0), (r, depth(1) - .006), (r, depth(1)), (r * .75, depth(.75)), (r * .5, depth(.5)), (r * .2, depth(.2)), (0, depth(0))], .003, 1), x, y, WALL, rot, 28)
        for t in np.linspace(.4, 1, 3 if r < .19 else 4):
            m.tube(b if t > .99 else a, [(x + r * t * math.cos(c), y + r * t * math.sin(c), WALL - depth(t) - .001) for c in np.linspace(0, 2 * math.pi, 25)[:-1]], .006 if t > .99 else .003, 4, closed=True)
        def on(t, c, lift=.0025):
            return (x + r * t * math.cos(c), y + r * t * math.sin(c), WALL - depth(t) - lift)
        def patch(quad):
            m.keep(b, quad, [(0, 3, 2, 1)] if len(quad) == 4 else [(0, 2, 1)])
        if index == 0:      # une étoile
            for k in range(10):
                c = k * math.pi / 5
                patch([on(.25, c + .3), on(.25, c - .3), on(.82, c)])
        elif index == 1:    # des triangles vers le centre
            for k in range(12):
                c = k * math.pi / 6
                patch([on(.92, c - .2), on(.92, c + .2), on(.55, c)][::1])
            m.lathe(b, [(r * .3, .0165), (0, .0145)], x, y, WALL, rot, 18)
        elif index == 2:    # une spirale
            for k in range(26):
                c, t = k * .5, .16 + k * .029
                patch([on(t, c), on(t + .1, c), on(t + .129, c + .5), on(t + .029, c + .5)])
        else:               # une croix en damier
            for k in range(8):
                for t in (.3, .66):
                    c = k * math.pi / 4 + (.39 if t > .5 else 0)
                    patch([on(t, c - .2), on(t + .24, c - .2), on(t + .24, c + .2), on(t, c + .2)])


@item
def neon_sign(m):
    """« BABI » en néon."""
    z, y, h, x = .368, 1.45, .26, -.42

    def loop(points, closed=False):
        m.tube('neon', [(a, b, z) for a, b in points], .0125, 7, closed=closed)

    def round_(cx, cy, rx, ry, start, stop, count=7):
        return [(cx + rx * math.cos(a), cy + ry * math.sin(a)) for a in np.linspace(math.radians(start), math.radians(stop), count)]

    for letter in 'BABI':
        if letter == 'B':
            loop([(x, y), (x, y + h)] + round_(x + .09, y + h * .76, .06, h * .24, 90, -90) + [(x + .005, y + h * .52)])
            loop([(x + .01, y + h * .52)] + round_(x + .095, y + h * .26, .07, h * .26, 90, -90) + [(x, y)])
            x += .25
        elif letter == 'A':
            loop([(x, y), (x + .085, y + h - .01), (x + .1, y + h), (x + .115, y + h - .01), (x + .2, y)])
            loop([(x + .04, y + h * .36), (x + .16, y + h * .36)])
            x += .27
        else:
            loop([(x, y), (x, y + h)])
    for bar in (1.36, 1.8):
        m.tube('orange', [(-.445, bar, z), (.385, bar, z)], .0115, 7)
        for a in (-.445, .385):
            m.tube('noir', [(a - .015 * (1 if a < 0 else -1), bar, z), (a + .01 * (1 if a < 0 else -1), bar, z)], .014, 7)
        for a in (-.36, .3):
            m.tube('noir', [(a, bar, z + .008), (a, bar, WALL)], .007, 6)
            m.lathe('noir', [(0, 0), (.018, 0), (.016, .006), (0, .006)], a, bar, WALL, turn(x=-90), 10)


@item
def wood_panel(m):
    """Panneau de tasseaux, éclairé derrière."""
    m.slab('noir', 0, .3, .423, .97, 1.95, .012, chamfer=0)
    for k in range(17):
        m.soft('noyer', -.455 + k * .0569, .3, .4, .036, 1.95, .035, .008, seg=1)
    for x in (-.488, .488):
        m.slab('lumiere', x, .3, .418, .014, 1.95, .02, chamfer=0)


@item
def aquarium(m):
    """Grand aquarium sur meuble noir : algues, rochers, poissons."""
    m.soft('noir', 0, .02, .05, 1.8, .59, .52, .014)
    for x in (-.45, .45):
        m.soft('noir', x, .04, -.215, .875, .53, .02, .008, bottom=False)
        door_handle(m, 'laiton', (x - .1, .5, -.224), (x + .1, .5, -.224), (0, 0, -.004), .004, 5)
    m.soft('laiton', 0, .6, .05, 1.82, .024, .54, .006, seg=1)
    m.slab('lin', 0, .62, .05, 1.76, .05, .47, chamfer=.004)
    m.slab('eau', 0, .665, .06, 1.75, .54, .45, chamfer=0)
    m.soft('noir', 0, 1.2, .05, 1.82, .06, .54, .016)
    front = -.172
    rng = np.random.default_rng(6)
    for x, h, color in ((-.72, .34, 'feuille'), (-.58, .24, 'plante'), (.6, .38, 'plante'), (.74, .26, 'feuille'), (.12, .2, 'feuille'), (-.05, .15, 'plante')):
        for k in range(4):
            bend, tall, a = (k - 1.5) * .035, h * rng.uniform(.7, 1.), x + (k - 1.5) * .026
            m.plate(color, [(a - .009, .66), (a + .009, .66), (a + bend * .5 + .012 + .01, .66 + tall * .5), (a + bend * 1.2, .66 + tall), (a + bend * .5 - .012 + .008, .66 + tall * .5)], front - .0015 * k)
    for x, color, q in ((-.36, 'rubis', .06), (-.25, 'gris', .085), (.36, 'gris', .055), (.45, 'orange', .05)):
        m.ball(color, x, .675, front + .02, q, .8, detail=2, sz=.55)
    for x, y, color, s, way in ((-.42, .96, 'orange', 1.1, 1), (-.12, 1.08, 'jaune', .9, -1), (.25, .87, 'orange', 1., -1), (.47, 1.05, 'blanc', 1.1, 1), (0, .84, 'rouge', .8, 1), (.72, 1.1, 'jaune', .8, -1)):
        m.ball(color, x, y, front, .05 * s, .62, detail=2, sz=.22)
        m.keep(color, [(x - way * .04 * s, y, front - .004), (x - way * .09 * s, y + .036 * s, front - .004), (x - way * .075 * s, y, front - .004), (x - way * .09 * s, y - .036 * s, front - .004)], [(0, 1, 2), (0, 2, 3)] if way < 0 else [(0, 2, 1), (0, 3, 2)])
        m.keep('noir', [(x + way * .028 * s + .006 * math.cos(a), y + .009 + .006 * math.sin(a), front - .0115) for a in np.linspace(0, 2 * math.pi, 7)[:-1]], [tuple(range(6))[::-1]])
    for k in range(7):
        m.ball('blanc', -.27 + .012 * (k % 2), .78 + k * .055, front - .002, .007 + .001 * k, detail=1, sz=.4)


@item
def sculpture(m):
    """Ruban de laiton noué sur un bloc de marbre."""
    m.soft('marbre', 0, 0, 0, .5, .75, .5, .018)
    m.soft('laiton', 0, .745, 0, .36, .025, .36, .006, seg=1)
    path, radii = [], []
    for t in np.linspace(0, 2 * math.pi, 45)[:-1]:
        path.append(((.13 + .055 * math.cos(3 * t)) * math.cos(2 * t) * 1.0, 1.17 + .33 * math.sin(t + .4) + .05 * math.sin(3 * t), (.13 + .055 * math.cos(3 * t)) * math.sin(2 * t)))
        radii.append(.036 + .013 * math.sin(3 * t))
    m.tube('laiton', path, radii, 12, closed=True, angle=80)


def rug(m, color, w, d, thick=.012, fringe=None):
    """Tapis fin aux bords ronds, avec ses franges."""
    m.soft(color, 0, 0, 0, w, thick, d, min(.02, thick * .45), seg=1, bottom=False)
    if fringe:
        for side in (-1, 1):
            for k in range(26):
                m.slab(fringe, side * (w / 2 + .012), 0, -d * .48 + k * d * .96 / 25, .035, .006, .012, chamfer=0)


def inlay(m, color, points, y):
    """Motif à plat, vu de dessus."""
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(points, points[1:] + points[:1]))
    m.keep(color, [(x, y, z) for x, z in (points[::-1] if area > 0 else points)], [tuple(range(len(points)))])


def border(m, color, w, d, wide, y):
    """Un filet rectangulaire."""
    for a in (-1, 1):
        inlay(m, color, box2(-w / 2, a * (d / 2 - wide / 2) - wide / 2, w, wide), y)
        inlay(m, color, box2(a * (w / 2 - wide / 2) - wide / 2, -d / 2 + wide, wide, d - 2 * wide), y)


@item
def big_rug(m):
    """Grand tapis à trois médaillons."""
    m.soft('lin', 0, 0, 0, 2.94, .018, 1.94, .007, seg=1, bottom=False)
    border(m, 'nuit', 2.76, 1.76, .07, .0195)
    border(m, 'laiton', 2.56, 1.56, .015, .0195)
    top = .0195
    for x in (-.82, 0, .82):
        steps = []
        for k in range(5):
            steps += [(.36 - k * .072, .072 * k * 1.7), (.36 - k * .072, .072 * (k + 1) * 1.7)]
        ring = steps + [(-a, b) for a, b in steps[::-1]] + [(-a, -b) for a, b in steps] + [(a, -b) for a, b in steps[::-1]]
        inlay(m, 'nuit', [(x + a, b) for a, b in ring], top)
        inlay(m, 'laiton', [(x + .24 * a, .38 * b) for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))], top + .0018)
        inlay(m, 'nuit', [(x + .12 * a, .19 * b) for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))], top + .0036)
    for x in (-1.22, -.41, .41, 1.22):
        for z in (-.56, .56):
            inlay(m, 'laiton', [(x + .09 * a, z + .13 * b) for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))], top)
            inlay(m, 'nuit', [(x + .04 * a, z + .06 * b) for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))], top + .0018)


@item
def small_rug(m):
    """Tapis de couloir, losanges alternés et franges."""
    m.soft('brique', 0, 0, 0, 1.9, .013, .94, .005, seg=1, bottom=False)
    inlay(m, 'lin', box2(-.87, -.39, 1.74, .78), .0145)
    border(m, 'nuit', 1.66, .7, .012, .016)
    for k in range(-3, 4):
        x, color = k * .235, 'nuit' if k % 2 else 'orange'
        for scale, tint, lift in ((1, color, 0), (.62, 'lin', .0015), (.34, 'brique', .003)):
            inlay(m, tint, [(x + .105 * scale * a, .27 * scale * b) for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))], .016 + lift)
    for side in (-1, 1):
        for k in range(24):
            m.slab('lin', side * .965, .001, -.44 + k * .0383, .045, .006, .012, chamfer=0)


@item
def bogolan_rug(m):
    """Grand tapis aux signes de bogolan."""
    m.soft('terre', 0, 0, 0, 2.94, .016, 1.94, .006, seg=1, bottom=False)
    border(m, 'lin', 2.78, 1.78, .04, .0175)
    border(m, 'brique', 2.66, 1.66, .02, .0175)
    y = .0175
    for j in range(5):
        z = -.64 + j * .32
        if j < 4:
            inlay(m, 'brique' if j % 2 else 'lin', box2(-1.28, z + .153, 2.56, .014), y)
        if j % 2 == 0:
            zig = [(-1.26 + k * .105, z + (.09 if k % 2 else -.09)) for k in range(25)]
            for a, b in zip(zig, zig[1:]):
                inlay(m, 'lin', [(a[0], a[1] - .013), (b[0], b[1] - .013), (b[0], b[1] + .013), (a[0], a[1] + .013)], y)
            for k in range(1, 24, 2):
                inlay(m, 'lin', disc(-1.26 + k * .105, z - .03, .017, n=7), y)
        else:
            for k in range(9):
                x = -1.13 + k * .2825
                if k % 2:
                    for a in (45, -45):
                        c, q = math.cos(math.radians(a)), math.sin(math.radians(a))
                        inlay(m, 'lin', [(x + c * u - q * v, z + q * u + c * v) for u, v in ((-.1, -.012), (.1, -.012), (.1, .012), (-.1, .012))], y if a > 0 else y + .001)
                else:
                    for scale, tint, lift in ((1, 'lin', 0), (.68, 'terre', .0015), (.36, 'brique', .003)):
                        inlay(m, tint, [(x + .12 * scale * a, z + .11 * scale * b) for a, b in ((1, 0), (0, 1), (-1, 0), (0, -1))], y + lift)


@item
def soft_rug(m):
    """Tapis moelleux, aux bouts arrondis et aux boucles douces."""
    n = 44
    base = [(math.copysign(abs(math.cos(a)) ** .5, math.cos(a)), math.copysign(abs(math.sin(a)) ** .5, math.sin(a))) for a in np.linspace(0, 2 * math.pi, n + 1)[:-1]]
    def mat(color, rings):
        """Anneaux (largeur, profondeur, hauteur), du bord vers le milieu."""
        points = [(x * w, y, z * d) for w, d, y in rings for x, z in base]
        faces = [(i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n) for i in range(len(rings) - 1) for k in range(n)]
        m.keep(color, points, faces + [tuple((len(rings) - 1) * n + k for k in range(n))[::-1]], angle=60)
    mat('chene', [(1.48, .98, .012), (1.475, .975, .014)])
    mat('blanc', [(1.45, .95, .0142), (1.44, .94, .018), (1.38, .88, .0195)])
    mat('lin', [(1.2, .7, .0197), (1.19, .69, .0202)])
    mat('blanc', [(1.13, .63, .0203), (1.12, .62, .0209)])


@item
def wooden_statue(m):
    """Statuette d'ébène : une femme debout, une calebasse sur la tête."""
    m.soft('chene', 0, 0, 0, .36, .6, .36, .014)
    m.soft('chene', 0, .59, 0, .28, .03, .28, .01, seg=1)
    c, before = 'noir', len(m.parts)
    for q in (-1, 1):
        m.tube(c, [(q * .03, .62, 0), (q * .032, .72, .0), (q * .036, .84, 0), (q * .032, .93, 0)], [.03, .022, .036, .045], 10)
        m.ball(c, q * .03, .63, -.03, .026, .6, detail=2, sz=1.7)
        m.tube(c, [(q * .07, 1.16, 0), (q * .115, 1.08, .0), (q * .1, .98, -.03), (q * .035, .97, -.06)], [.022, .018, .016, .014], 8)
    m.ball(c, 0, .95, .01, .068, .9, detail=3)
    m.tube(c, [(0, .95, 0), (0, 1.04, 0), (0, 1.13, 0), (0, 1.18, 0)], [.05, .036, .058, .03], 12)
    m.tube(c, [(0, 1.17, 0), (0, 1.27, 0)], [.024, .021], 10)
    m.ball(c, 0, 1.325, -.004, .056, 1.3, detail=3)
    m.tube(c, [(0, 1.335, -.055), (0, 1.305, -.066)], [.006, .011], 6)
    m.fuse(c, len(m.parts) - before, .0075, 1900, 3)
    m.lathe(c, smooth([(0, 1.39), (.03, 1.39), (.055, 1.42), (.09, 1.46), (.092, 1.5), (.06, 1.55), (.03, 1.57), (0, 1.57)], .012, 1), n=18)
    for y in (1.21, 1.226, 1.242):
        m.tube('laiton', [(.027 * math.cos(a), y, .027 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 13)[:-1]], .006, 5, closed=True)


@item
def giraffe_statue(m):
    """Deux girafes de bois, la grande et la petite."""
    for x, z, s, triangles in ((-.14, .1, 1., 1700), (.2, -.1, .66, 1300)):
        c, before = 'cognac', len(m.parts)
        at = lambda a, b, d: (x + a * s, b * s, z + d * s)
        for a, lean in ((-.09, -.012), (.085, .012)):
            for b in (-.048, .048):
                m.tube(c, [at(a + lean, 0, b), at(a + lean, .03, b), at(a + lean * .6, .32, b * .95), at(a, .74, b * .75)], [.02 * s, .013 * s, .015 * s, .03 * s], 8)
        m.ball(c, *at(0, .8, 0), .1 * s, .82, detail=3, sx=1.55, sz=.75)
        m.tube(c, [at(.09, .82, 0), at(.14, 1.0, 0), at(.19, 1.3, 0), at(.225, 1.62, 0)], [.068 * s, .046 * s, .034 * s, .03 * s], 10)
        m.ball(c, *at(.235, 1.655, 0), .046 * s, .9, detail=2, sx=1.1, sz=.85)
        m.tube(c, [at(.24, 1.655, 0), at(.315, 1.615, 0), at(.335, 1.605, 0)], [.036 * s, .025 * s, .024 * s], 8)
        for b in (-1, 1):
            m.tube(c, [at(.215, 1.69, b * .02), at(.21, 1.755, b * .024)], [.009 * s, .008 * s], 6)
            m.ball(c, *at(.2, 1.675, b * .055), .024 * s, .55, detail=1, sx=.6, sz=1.3)
        m.fuse(c, len(m.parts) - before, .0085 * s, triangles, 2)
        for b in (-1, 1):
            m.ball('noyer', *at(.21, 1.765, b * .024), .014 * s, detail=1)
            m.ball('noyer', *at(.262, 1.665, b * .037), .008 * s, detail=1)
        m.tube('noyer', [at(-.145, .82, 0), at(-.175, .72, 0), at(-.17, .6, 0)], [.007 * s, .005 * s, .012 * s], 5)
        # Des taches rondes posées sur la robe.
        rng = np.random.default_rng(5)
        for k in range(20):
            if k < 10:
                t = .06 + k * .085
                px, py, q = .1 + .14 * t, .86 + .8 * t, .062 * (1 - t) ** 1.5 + .032
                b = 1 if k % 2 else -1
                m.ball('noyer', *at(px + rng.uniform(-.006, .006), py, b * q * .9), .019 * s, 1.2, detail=1, sz=.35)
            else:
                b, a = 1 if k % 2 else -1, -.11 + ((k - 10) // 2) * .05
                h = .8 + .03 * (1 if (k // 2) % 2 else -1)
                side = .073 * math.sqrt(max(.2, 1 - (a / .155) ** 2))
                m.ball('noyer', *at(a, h, b * side), .022 * s, .9, detail=1, sz=.3)


@item
def couple_statue(m):
    """Un couple enlacé, en bronze."""
    m.soft('noir', 0, 0, 0, .44, .7, .44, .016)
    m.soft('laiton', 0, .36, -.222, .16, .06, .008, .003, seg=1)
    c, before = 'cognac', len(m.parts)
    m.lathe(c, smooth([(0, .69), (.15, .69), (.14, .72), (0, .72)], .01, 1), n=20, sz=.8)
    # Elle, à gauche, en robe ; lui, à droite.
    m.tube(c, [(-.075, .71, 0), (-.07, .8, 0), (-.06, .98, 0), (-.055, 1.1, 0), (-.06, 1.24, 0), (-.052, 1.31, 0)], [.085, .075, .06, .042, .058, .028], 12)
    m.tube(c, [(-.05, 1.3, 0), (-.04, 1.4, 0)], [.022, .02], 8)
    m.ball(c, -.028, 1.45, 0, .047, 1.2, detail=2)
    m.ball(c, -.065, 1.49, 0, .032, detail=2)
    for b in (-1, 1):
        m.tube(c, [(.075, .71, b * .035), (.07, .86, b * .034), (.066, 1.03, b * .025)], [.028, .026, .042], 8)
    m.tube(c, [(.066, 1.02, 0), (.062, 1.14, 0), (.07, 1.31, 0), (.062, 1.38, 0)], [.05, .046, .068, .028], 12)
    m.tube(c, [(.06, 1.37, 0), (.05, 1.48, 0)], [.024, .021], 8)
    m.ball(c, .04, 1.55, 0, .05, 1.25, detail=2)
    for b in (-1, 1):
        m.tube(c, [(.085, 1.33, b * .045), (.02, 1.25, b * .085), (-.08, 1.2, b * .06), (-.11, 1.19, b * .02)], [.024, .019, .016, .014], 8)
        m.tube(c, [(-.07, 1.27, b * .04), (-.0, 1.2, b * .075), (.07, 1.24, b * .075), (.12, 1.28, b * .03)], [.018, .015, .013, .012], 8)
    m.fuse(c, len(m.parts) - before, .008, 2600, 3)


@item
def bust(m):
    """Un buste de reine, sur sa colonne cannelée."""
    m.soft('marbre', 0, 0, 0, .4, .05, .4, .01, seg=1)
    m.lathe('marbre', smooth([(.185, .05), (.185, .08), (.15, .11), (.15, .12)], .01, 1), n=24)
    flute = lambda p: tuple(np.array(p) * ((1 - .035 * (1 + math.cos(math.atan2(p[2], p[0]) * 14)) / 2), 1, (1 - .035 * (1 + math.cos(math.atan2(p[2], p[0]) * 14)) / 2)))
    m.lathe('marbre', [(.148, .11), (.138, .82)], n=56, form=flute, angle=80)
    m.lathe('marbre', smooth([(.142, .81), (.17, .85), (.19, .86), (.19, .92), (0, .92)], .008, 1), n=24)
    c, before = 'laiton', len(m.parts)
    m.lathe(c, smooth([(0, .92), (.085, .92), (.09, .95), (.055, .98), (.05, 1.0)], .008, 1) + [(0, 1.0)], n=18)
    m.ball(c, 0, 1.05, .01, .1, .62, detail=3, sx=1.62, sz=.85)
    m.tube(c, [(0, 1.0, .01), (0, 1.12, .01), (0, 1.2, .01)], [.1, .085, .05], 12)
    m.tube(c, [(0, 1.1, .01), (0, 1.2, .01), (0, 1.3, 0)], [.062, .047, .046], 12)
    m.ball(c, 0, 1.4, -.006, .083, 1.3, detail=3, sz=1.02)
    m.ball(c, 0, 1.325, -.045, .034, .8, detail=2)
    m.tube(c, [(0, 1.425, -.088), (0, 1.385, -.107)], [.01, .017], 8)
    for q in (-1, 1):
        m.ball(c, q * .036, 1.345, -.062, .024, detail=2)
        m.tube(c, [(q * .015, 1.435, -.088), (q * .045, 1.447, -.08), (q * .068, 1.43, -.056)], [.007, .008, .005], 6)
        m.ball(c, q * .084, 1.39, .008, .02, 1.6, detail=2, sx=.5)
    m.tube(c, [(-.018, 1.352, -.082), (0, 1.349, -.09), (.018, 1.352, -.082)], [.006, .011, .006], 6)
    # La haute coiffure, nouée en arrière.
    m.tube(c, [(0, 1.47, .0), (0, 1.55, .02), (0, 1.65, .035), (0, 1.76, .045)], [.086, .098, .112, .122], 16)
    m.fuse(c, len(m.parts) - before, .0085, 2800, 2)
    for q in (-1, 1):
        m.tube('laiton', [(q * .092, 1.335 + .034 * math.sin(a), .005 + .034 * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 15)[:-1]], .006, 5, closed=True)
    for k, y in enumerate((1.165, 1.195, 1.225, 1.255)):
        r = .066 - .004 * k
        m.tube('emeraude', [(r * math.cos(a), y, .008 + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 19)[:-1]], .012, 6, closed=True)
    m.tube('emeraude', [(.108 * math.cos(a), 1.5 + .02 * math.sin(a), .008 + .104 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 23)[:-1]], .009, 5, closed=True)


@item
def candle_set(m):
    """Quatre bougies sur une petite console."""
    m.soft('noyer', 0, .4, 0, .6, .03, .32, .012)
    feet(m, 'noir', (-.24, .24), (-.11, .11), .405, .008, .013, .02)
    rng = np.random.default_rng(2)
    for x, z, h, r in ((-.17, .04, .27, .045), (-.05, -.05, .17, .05), (.08, .05, .33, .04), (.18, -.03, .11, .055)):
        m.lathe('laiton', smooth([(0, 0), (r + .012, 0), (r + .024, .014), (r + .018, .016), (r, .008), (0, .008)], .003, 1), x, .43, z, n=20)
        m.lathe('blanc', smooth([(r, .008), (r, h), (r * .82, h), (r * .6, h - .012), (0, h - .012)], .005, 1), x, .43, z, n=18)
        for _ in range(3):
            a, drop = rng.uniform(0, 6.28), rng.uniform(.03, .08)
            m.tube('blanc', [(x + r * math.cos(a), .43 + h - .003, z + r * math.sin(a)), (x + r * math.cos(a), .43 + h - drop, z + r * math.sin(a))], [.007, .009], 5)
        m.tube('noir', [(x, .43 + h - .014, z), (x + .002, .43 + h + .014, z)], .003, 5)
        m.lathe('lumiere', smooth([(0, 0), (.013, .016), (.007, .042), (0, .066)], .006, 1), x, .43 + h + .008, z, n=10)


@item
def pottery_trio(m):
    """Trois canaris de terre, chacun sa forme."""
    n = 22
    def jar(color, x, z, profile):
        m.lathe(color, smooth(profile, .03, 2), x, 0, z, n=n)
    def ring(color, x, z, r, y, thick=.008):
        m.tube(color, [(x + r * math.cos(a), y, z + r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 23)[:-1]], thick, 4, closed=True)
    # Le grand, à col large.
    jar('brique', -.2, .12, [(0, 0), (.13, 0), (.24, .25), (.235, .42), (.14, .6), (.1, .67), (.135, .748), (.115, .748), (.08, .66), (0, .5)])
    for y, r in ((.3, .244), (.345, .246), (.39, .242)):
        ring('noir', -.2, .12, r, y)
    for k in range(12):
        a = k * math.pi / 6
        c, q = math.cos(a), math.sin(a)
        m.tube('noir', [(-.2 + .205 * c, .49, .12 + .205 * q), (-.2 + .176 * math.cos(a + .13), .545, .12 + .176 * math.sin(a + .13)), (-.2 + .205 * math.cos(a + .26), .49, .12 + .205 * math.sin(a + .26))], .005, 4)
    # Le moyen, trapu, avec deux anses.
    jar('terre', .2, .06, [(0, 0), (.1, 0), (.18, .16), (.18, .27), (.12, .39), (.09, .44), (.115, .54), (.095, .54), (.07, .44), (0, .35)])
    for q in (-1, 1):
        m.tube('terre', [(.2 + q * .1, .49, .06), (.2 + q * .175, .47, .06), (.2 + q * .185, .4, .06), (.2 + q * .155, .335, .06)], .013, 7)
    for y, r in ((.17, .185), (.215, .189), (.26, .186)):
        ring('blanc', .2, .06, r, y, .006)
    for k in range(14):
        a = k * math.pi / 7
        m.ball('blanc', .2 + .163 * math.cos(a), .315, .06 + .163 * math.sin(a), .011, detail=1)
    # Le petit, en gourde.
    jar('orange', .02, -.22, [(0, 0), (.065, 0), (.115, .1), (.1, .19), (.045, .25), (.04, .3), (.062, .355), (.05, .355), (.03, .3), (0, .22)])
    for y, r in ((.085, .112), (.12, .115)):
        ring('nuit', .02, -.22, r, y, .005)


@item
def tall_vase(m):
    """Grand vase et herbes de la pampa."""
    m.lathe('blanc', smooth([(0, 0), (.13, 0), (.19, .18), (.17, .4), (.08, .62), (.07, .74), (.1, .8), (.085, .8), (.055, .73), (0, .66)], .04, 2), n=28)
    for y in (.24, .28):
        m.tube('blanc', [(.187 * math.cos(a), y, .187 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 29)[:-1]], .006, 4, closed=True)
    rng = np.random.default_rng(9)
    for k in range(11):
        a, far = k * 1.142, rng.uniform(.1, .25)
        foot = np.array((.03 * math.cos(a), .74, .03 * math.sin(a)))
        top = np.array((far * math.cos(a), rng.uniform(1.4, 1.66), far * math.sin(a)))
        middle = foot * .45 + top * .55 - (.25 * far * math.cos(a), 0, .25 * far * math.sin(a))
        m.tube('chene', [foot, middle, top - (0, .2, 0)], .005, 4)
        droop = np.array((math.cos(a), 0, math.sin(a))) * .05
        m.tube('lin', [top - (0, .27, 0) - droop * .8, top - (0, .2, 0) - droop * .6, top - (0, .11, 0) - droop * .2, top - (0, .03, 0) + droop * .4, top + (0, .02, 0) + droop], [.006, .026, .036, .027, .004], 7, angle=80)


@item
def globe(m):
    """Mappemonde sur pied tourné."""
    m.lathe('noyer', smooth([(.2, 0), (.2, .02), (.12, .04), (.05, .08), (.028, .16), (.045, .26), (.028, .36), (.03, .48), (.06, .54), (0, .56)], .015, 1), n=22)
    m.lathe('laiton', smooth([(.035, .55), (.03, .58), (0, .585)], .005, 1), n=14)
    m.lathe('lagune', [(.28 * math.sin(a), -.28 * math.cos(a)) for a in np.linspace(0, math.pi, 15)], 0, .9, 0, n=28, angle=80)
    tilt = turn(z=-20)
    # Les terres : des taches découpées, posées sur la sphère.
    lands = (([(-17, 20), (-5, 34), (10, 37), (32, 31), (43, 11), (51, 11), (40, -5), (39, -18), (28, -33), (18, -34), (12, -17), (9, 3), (-7, 5)], 0),
             ([(-9, 38), (-8, 44), (0, 50), (8, 56), (25, 60), (30, 70), (60, 70), (100, 76), (150, 70), (175, 66), (155, 58), (140, 50), (125, 38), (118, 24), (106, 12), (100, 14), (90, 22), (80, 9), (73, 20), (57, 25), (48, 30), (35, 37), (20, 38)], 0),
             ([(-165, 65), (-130, 70), (-90, 70), (-62, 56), (-66, 44), (-80, 30), (-83, 26), (-97, 26), (-90, 17), (-80, 8), (-105, 20), (-117, 32), (-125, 48), (-150, 60)], 0),
             ([(-78, 8), (-62, 10), (-50, 0), (-35, -7), (-40, -22), (-55, -35), (-68, -53), (-74, -45), (-70, -18), (-81, -5)], 0),
             ([(114, -23), (130, -12), (142, -11), (153, -27), (146, -38), (130, -32), (116, -34)], 0))
    for outline, _ in lands:
        # Triangulation en éventail depuis le centre, assez fine pour suivre la sphère.
        outline = [np.array(p, float) for p in outline]
        middle = np.mean(outline, 0)
        dense = []
        for a, b in zip(outline, outline[1:] + outline[:1]):
            for t in np.linspace(0, 1, max(2, int(np.linalg.norm(b - a) / 14) + 1))[:-1]:
                dense.append(a + (b - a) * t)
        shells, points = (0, .34, .67, 1.), []
        for q in shells[1:]:
            points += [middle + (p - middle) * q for p in dense]
        points.append(middle)
        n = len(dense)
        def on(p, r=.2835):
            # L'Afrique regarde l'avant (-Z).
            lon, lat = math.radians(p[0] - 5), math.radians(p[1])
            return tilt @ np.array((r * math.cos(lat) * math.sin(lon), r * math.sin(lat), -r * math.cos(lat) * math.cos(lon))) + (0, .9, 0)
        faces = [(3 * n, k, (k + 1) % n) for k in range(n)] + [(i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n) for i in range(2) for k in range(n)]
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(dense, dense[1:] + dense[:1]))
        m.keep('feuille', [on(p) for p in points], [f[::-1] for f in faces] if area > 0 else faces, angle=80)
    # L'arc de laiton et son axe.
    arc = [tilt @ np.array((.318 * math.cos(a), .318 * math.sin(a), 0)) + (0, .9, 0) for a in np.linspace(-math.pi / 2, math.pi / 2, 19)]
    m.tube('laiton', arc, .011, 7)
    for q in (-1, 1):
        m.tube('laiton', [tilt @ np.array((0, q * h, 0)) + (0, .9, 0) for h in (.275, .333)], .012, 7)
    m.tube('laiton', [(0, .575, 0), (0, .59, 0)], .02, 8)


@item
def indoor_fountain(m):
    """Fontaine d'intérieur : trois vasques et des galets."""
    m.lathe('graphite', smooth([(.38, 0), (.42, .08), (.42, .2), (.385, .2), (.375, .15), (0, .14)], .02, 2), n=36)
    m.lathe('eau', [(.38, .172), (0, .172)], n=30)
    rng = np.random.default_rng(4)
    for k in range(18):
        a, r = k * 2.4, .16 + .17 * (k % 4) / 3
        m.ball('gris' if k % 5 < 3 else 'blanc', r * math.cos(a), .178, r * math.sin(a), rng.uniform(.03, .048), .55, detail=1 if k % 3 else 2, sx=rng.uniform(.8, 1.2), rot=turn(y=k * 50))
    levels = ((.5, .2, .024), (.78, .15, -.024), (1.02, .1, .016))
    m.lathe('graphite', smooth([(.075, .14), (.05, .22), (.035, .4), (.04, .47)], .02, 1), .01, 0, .06, n=16)
    for k, (y, r, x) in enumerate(levels):
        m.lathe('graphite', smooth([(.03, y - .06), (r * .7, y - .035), (r, y), (r - .014, y), (r * .7, y - .018), (0, y - .02)], .008, 1), x, 0, .06, n=24)
        if k:
            m.lathe('graphite', smooth([(.03, levels[k - 1][0] - .02), (.02, y - .1), (.032, y - .05)], .01, 1), x * .5, 0, .06, n=12)
        m.lathe('eau', [(r - .012, y - .004), (0, y - .002)], x, 0, .06, n=22)
        # Le filet d'eau retombe en s'évasant.
        low = levels[k - 1][0] if k else .172
        rows = []
        for t in np.linspace(0, 1, 6):
            z = .06 - r + .004 - .05 * t ** .6
            half = .03 + .018 * t
            rows.append([(x - half, y + .002 - (y - low) * t ** 1.5, z), (x, y + .002 - (y - low) * t ** 1.5, z - .012), (x + half, y + .002 - (y - low) * t ** 1.5, z)])
        m.cloth('eau', rows, .006)


def flowerpot(m, color, r, h, n=26, style='simple'):
    """Pot et sa terre. style : 'simple', 'raye' ou 'tresse'."""
    m.lathe(color, smooth([(0, 0), (r * .7, 0), (r * .97, h * .86), (r, h * .87), (r, h), (r * .87, h), (r * .85, h * .9)], .012, 1), n=n)
    m.lathe('terre', [(r * .87, h * .9), (0, h * .92)], n=n)
    if style == 'tresse':
        for k in range(9):
            t = (k + .5) / 9
            q = r * (.7 + .27 * t) + .003
            m.tube(color, [((q + .006 * (-1) ** (i + k)) * math.cos(a), h * .86 * t, (q + .006 * (-1) ** (i + k)) * math.sin(a)) for i, a in enumerate(np.linspace(0, 2 * math.pi, 21)[:-1])], .012, 4, closed=True)
    elif style == 'raye':
        for t in (.3, .42):
            q = r * (.7 + .27 * t / .86) + .002
            m.tube(color, [(q * math.cos(a), h * t, q * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 27)[:-1]], .007, 5, closed=True)


def leaf_sheet(m, color, points, faces, off=.0001):
    """Une feuille à deux faces, écartées selon la normale de chaque point."""
    points, normal = np.array(points, float), np.zeros((len(points), 3))
    faces = [(f[0], f[i], f[i + 1]) for f in faces for i in range(1, len(f) - 1)]
    for f in faces:
        q = points[list(f)]
        area = sum(np.cross(q[i] - q[0], q[i + 1] - q[0]) for i in range(1, len(q) - 1))
        for i in f:
            normal[i] += area
    normal /= np.maximum(np.linalg.norm(normal, axis=1), 1e-9)[:, None]
    m.keep(color, points + normal * off, faces, weld=1e-6, angle=80)
    m.keep(color, points - normal * off, [tuple(f)[::-1] for f in faces], weld=1e-6, angle=80)


@item
def snake_plant(m):
    """Sansevière : longues lames dressées, lisérées de jaune."""
    flowerpot(m, 'laiton', .18, .29, style='raye')
    for k in range(12):
        a, out = k * 2.4, .025 + .0085 * k
        tall = .6 + .28 * ((k * 5) % 7) / 6
        way, lean = np.array((math.cos(a), 0, math.sin(a))), .05 + .006 * k
        yaw = a + 1.2
        side = np.array((math.cos(yaw), 0, math.sin(yaw)))
        normal = np.array((-math.sin(yaw), 0, math.cos(yaw)))
        rows = []
        for t, wide in ((0, .024), (.35, .036), (.7, .03), (.9, .015), (1., .003)):
            base = way * (out + lean * t * t) + (0, .26 + tall * t, 0) + normal * .012 * math.sin(t * 5 + k)
            rows.append([base - side * wide + normal * .008, base, base + side * wide + normal * .008])
        points = np.array(rows).reshape(-1, 3)
        faces = [q for i in range(4) for q in ((i * 3, i * 3 + 1, i * 3 + 4, i * 3 + 3), (i * 3 + 1, i * 3 + 2, i * 3 + 5, i * 3 + 4))]
        def sheet(color, scale, off):
            middle = points.reshape(-1, 3, 3)[:, 1:2]
            q = ((points.reshape(-1, 3, 3) - middle) * (scale, 1, scale) + middle).reshape(-1, 3)
            leaf_sheet(m, color, q, faces, off)
        sheet('jaune', 1., .0001)
        sheet('plante', .68, .0012)


@item
def cactus(m):
    """Cactus candélabre, côtes et fleur rose."""
    flowerpot(m, 'brique', .19, .3)
    ribs = 9
    def ribbed(path, r):
        """Un tube côtelé qui suit un chemin et se ferme en dôme."""
        n, points = ribs * 2, []
        for k, (p, q) in enumerate(path):
            ahead = np.array(path[min(k + 1, len(path) - 1)][0], float) - np.array(path[max(k - 1, 0)][0], float)
            ahead /= np.linalg.norm(ahead)
            u = np.cross(ahead, (0, 0, 1.))
            u /= np.linalg.norm(u)
            v = np.cross(ahead, u)
            for i in range(n):
                a = 2 * math.pi * i / n
                s = r * q * (1 if i % 2 == 0 else .8)
                points.append(np.array(p) + u * s * math.cos(a) + v * s * math.sin(a))
        faces = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(len(path) - 1) for i in range(n)]
        test = np.cross(points[1] - points[0], points[n] - points[0]) @ (points[0] - np.array(path[0][0]))
        m.keep('plante', points, faces if test > 0 else [f[::-1] for f in faces], angle=40)
        for i in range(0, n, 2):
            for k in range(1, len(path) - 2):
                a, b = np.array(points[k * n + i]), np.array(points[(k + 1) * n + i])
                for t in ((.25, .75) if np.linalg.norm(b - a) > .12 else (.5,)):
                    m.ball('feuille', *(a + (b - a) * t), .0085, detail=1) if i % 4 == 0 else None
    ribbed([((0, .26, 0), .9), ((0, .5, 0), 1.), ((0, .9, 0), 1.03), ((0, 1.24, 0), .95), ((0, 1.33, 0), .7), ((0, 1.37, 0), .3), ((0, 1.375, 0), .02)], .095)
    for side, y, top in ((-1, .68, 1.12), (1, .53, .95)):
        ribbed([((side * .05, y, 0), .9), ((side * .15, y + .005, 0), 1.), ((side * .205, y + .04, 0), 1.), ((side * .222, y + .11, 0), 1.), ((side * .222, top - .09, 0), .97), ((side * .222, top - .03, 0), .72), ((side * .222, top - .004, 0), .3), ((side * .222, top, 0), .02)], .06)
    for k in range(7):
        a = k * 2 * math.pi / 7
        c, q = math.cos(a), math.sin(a)
        base = np.array((.008 * c, 1.365, .008 * q))
        side = np.array((-q, 0, c)) * .014
        m.blade('rose', base, base + (.024 * c, .025, .024 * q) + side, base + (.042 * c, .042, .042 * q), base + (.024 * c, .025, .024 * q) - side)
    m.ball('rose', 0, 1.378, 0, .013, detail=1)


@item
def hanging_plant(m):
    """Suspendue au plafond : un pot, trois cordes, une cascade."""
    for k in range(3):
        a = k * 2.094 + .5
        m.tube('lin', [(0, 2.47, 0), (.07 * math.cos(a), 2.26, .07 * math.sin(a)), (.146 * math.cos(a), 2.055, .146 * math.sin(a))], .005, 5)
    m.tube('lin', [(.018 * math.cos(a), 2.468 + .014 * math.sin(a), 0) for a in np.linspace(0, 2 * math.pi, 9)[:-1]], .004, 4, closed=True)
    m.lathe('blanc', smooth([(0, 1.9), (.07, 1.9), (.135, 1.96), (.152, 2.06), (.138, 2.06), (.13, 2.035), (0, 2.03)], .02, 1), n=26)
    rng = np.random.default_rng(2)
    for k in range(13):
        a = k * .4833
        length = .3 + .42 * ((k * 5) % 13) / 12
        c, q = math.cos(a), math.sin(a)
        steps = int(length / .085)
        path = [np.array((.1 * c, 2.05, .1 * q)), np.array((.165 * c, 2.07, .165 * q))]
        for t in range(steps):
            r = .185 + .05 * math.sin(t * .6 + k) * (1 if t else .2)
            path.append(np.array((r * math.cos(a + .05 * math.sin(t)), 2.0 - t * .085, r * math.sin(a + .05 * math.sin(t)))))
        m.tube('plante', path, .0035, 3)
        for t, p in enumerate(path[1:]):
            side = 1 if t % 2 else -1
            b = a + side * .9
            way = np.array((math.cos(b), -.55, math.sin(b)))
            across = np.array((-math.sin(b), 0, math.cos(b))) * .024
            size = .07 if t < steps - 1 else .05
            m.blade('feuille' if (t + k) % 3 else 'plante', p, p + way * size * .45 + across + (0, .012, 0), p + way * size, p + way * size * .45 - across + (0, .012, 0))


@item
def monstera(m):
    """Monstera : grandes feuilles découpées sur de longues tiges."""
    flowerpot(m, 'blanc', .2, .34)
    # Le contour d'une demi-feuille : (le long, en travers), avec ses entailles.
    half = [(0, 0), (-.1, .16), (-.02, .38), (.14, .5), (.24, .5), (.22, .22), (.34, .5), (.46, .5), (.42, .2), (.54, .46), (.66, .42), (.62, .15), (.74, .33), (.84, .24), (1., 0)]
    for k in range(12):
        a = k * 2.4
        out, y = .12 + .2 * (k / 12) ** .6, 1.27 - .06 * k
        c, q = math.cos(a), math.sin(a)
        size = .27 + .05 * ((k * 3) % 4) / 3
        tip = np.array((c * out, y, q * out))
        m.tube('plante', [(.025 * c, .3, .025 * q), (.05 * c + .3 * out * c, .3 + (y - .3) * .6, .05 * q + .3 * out * q), tip], [.01, .008, .006], 4)
        ahead, side = np.array((c, 0, q)), np.array((-q, 0, c))
        def on(u, v):
            """Pose la feuille : elle retombe vers la pointe et se plie sur la nervure."""
            return tip + ahead * size * (u - .06) * .95 + side * size * v - (0, size * (.32 * u * u + .25 * v * v - .06), 0)
        color = 'feuille' if k % 3 else 'plante'
        for s in (-1, 1):
            outline = [on(u, v * s) for u, v in half]
            spine = [on(u, 0) for u in (0, .22, .42, .62, 1.)]
            # Chaque lobe est un petit éventail depuis la nervure.
            lobes = [(spine[0], [1, 2, 3, 4, 5], spine[1]), (spine[1], [5, 6, 7, 8], spine[2]), (spine[2], [8, 9, 10, 11], spine[3]), (spine[3], [11, 12, 13, 14], None)]
            points, faces = [], []
            for root, chain, end in lobes:
                start = len(points)
                points += [root] + [outline[i] for i in chain] + ([end] if end is not None else [])
                faces += [(start, start + j + 1, start + j) for j in range(1, len(points) - start - 1)]
            leaf_sheet(m, color, points, faces)


@item
def banana_plant(m):
    """Bananier en panier : de longues palmes qui retombent."""
    flowerpot(m, 'osier', .235, .36, style='tresse')
    for x, z, tall, s, count, turn_ in ((0, .02, .98, 1., 8, 0.), (.1, -.08, .56, .66, 5, 1.)):
        m.lathe('feuille', smooth([(.058 * s, .3), (.05 * s, .3 + (tall - .3) * .5), (.034 * s, tall), (0, tall + .02)], .01, 1), x, 0, z, n=12)
        for k in range(count):
            a = k * 2.4 + turn_
            c, q = math.cos(a), math.sin(a)
            side, high = np.array((-q, 0, c)), tall - .1 + .02 * k
            young = k == count - 1
            far, rise = (.5 * s, .2 * s) if not young else (.14 * s, .27 * s)
            rib = lambda t: np.array((x + c * far * t, high + rise * math.sin(min(1.9, t * 1.9)) - (.0 if young else .22 * s * t ** 3), z + q * far * t))
            m.tube('feuille', [rib(t) for t in (0, .12, .3)], [.014 * s, .01 * s, .007 * s], 4)
            stations = [(.16, .02), (.3, .75), (.45, 1.), (.62, 1.), (.78, .85), (.9, .55), (1., .03)]
            for half in (-1, 1):
                points = []
                for t, wide in stations:
                    p = rib(t)
                    points += [p, p + side * half * wide * .1 * s + (0, -.028 * s * wide - .01 * s * (len(points) % 4 == 0), 0)]
                points = np.array(points)
                faces = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(stations) - 1)]
                leaf_sheet(m, 'plante' if k % 2 else 'feuille', points, faces)


@item
def bonsai(m):
    """Bonsaï sur sa sellette, nuages de feuilles."""
    m.soft('noyer', 0, .5, 0, .5, .03, .34, .012)
    feet(m, 'noyer', (-.2, .2), (-.12, .12), .505, .009, .016, .015)
    m.soft('nuit', 0, .535, 0, .36, .075, .23, .022, seg=1, form=lambda p: (p[0] * (1 + .1 * p[1] / .037), p[1], p[2] * (1 + .1 * p[1] / .037)))
    for x in (-.13, .13):
        m.soft('nuit', x, .527, 0, .05, .02, .18, .005, seg=1)
    m.ball('terre', 0, .598, 0, .15, .16, detail=2, sz=.6)
    m.tube('marron', [(-.02, .6, 0), (.03, .68, .012), (.045, .74, .01), (0, .8, 0), (-.015, .84, -.005), (.03, .9, 0), (.055, .95, 0)], [.036, .027, .023, .021, .018, .014, .01], 9)
    for q in (-1, 1):
        m.tube('marron', [(-.01, .625, 0), (q * .06, .604, .025)], [.02, .006], 6)
    m.tube('marron', [(.04, .735, .01), (.11, .78, .02), (.18, .8, .02)], [.014, .01, .006], 6)
    m.tube('marron', [(-.012, .83, 0), (-.08, .87, -.01), (-.15, .885, 0)], [.013, .009, .006], 6)
    rng = np.random.default_rng(8)
    for x, y, z, r in ((.18, .815, .02, .085), (-.155, .905, 0, .09), (.06, .985, 0, .11)):
        for color, lift, scale in (('plante', 0, 1.), ('feuille', .02, .86)):
            for k in range(5):
                a = k * 2 * math.pi / 5
                m.ball(color, x + r * .48 * scale * math.cos(a), y + lift, z + r * .48 * scale * math.sin(a), r * .52 * scale, .62, detail=1 if color == 'plante' else 2)
            m.ball(color, x, y + lift * 1.5 + r * .1, z, r * .66 * scale, .7, detail=2)


# ---------------------------------------------------------------- Luminaires

@item
def paper_lamp(m):
    """Lampe en papier, à trois boules plissées."""
    m.lathe('noir', smooth([(.15, 0), (.15, .012), (.02, .02)], .004, 1), n=22)
    m.tube('noir', [(0, 0, 0), (0, 1.5, 0)], .009, 7)
    for y, r in ((.3, .2), (.74, .25), (1.2, .19)):
        folds, profile = 8, []
        for k in range(folds * 2 + 1):
            a = math.pi * (.06 + .88 * k / (folds * 2))
            profile.append((r * math.sin(a) * (1 if k % 2 else .955), y - r * .92 * math.cos(a)))
        m.lathe('lumiere', profile, n=24, angle=60)
        for end in (-1, 1):
            q = r * math.sin(math.pi * .06)
            m.lathe('lin', smooth([(q + .012, -.006), (q + .012, .006), (.009, .008)] if end > 0 else [(.009, -.008), (q + .012, -.006), (q + .012, .006)], .002, 1), 0, y + end * r * .92 * math.cos(math.pi * .06), 0, n=16)


@item
def tripod_lamp(m):
    """Lampe trépied en bois, grand abat-jour."""
    for k in range(3):
        a = k * 2.094 + .5
        c, q = math.cos(a), math.sin(a)
        m.tube('chene', [(.3 * c, 0, .3 * q), (.03 * c, 1.2, .03 * q)], [.012, .019], 8)
        m.tube('laiton', [(.2 * c, .44, .2 * q), (0, .44, 0)], .006, 5)
    m.ball('laiton', 0, .44, 0, .018, detail=1)
    m.lathe('laiton', smooth([(0, 1.165), (.055, 1.165), (.055, 1.2), (.02, 1.215), (.012, 1.3)], .006, 1), n=18)
    m.lathe('lumiere', [(.232, 1.232), (.25, 1.232), (.2, 1.55), (.186, 1.55), (.236, 1.236)], n=30)
    m.lathe('lumiere', [(0, 1.27), (.03, 1.29), (.04, 1.34), (.02, 1.39), (0, 1.395)], n=12)
    for y, r in ((1.226, .2505), (1.555, .2)):
        m.tube('blanc', [(r * math.cos(a), y, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 31)[:-1]], .009, 6, closed=True)
    m.tube('laiton', [(-.2, 1.535, 0), (.2, 1.535, 0)], .004, 5)


@item
def ceiling_light(m):
    """Plafonnier rond à double anneau."""
    m.lathe('blanc', smooth([(.19, 2.445), (.232, 2.44), (.25, 2.465), (.25, 2.485), (.21, 2.5), (0, 2.5)], .008, 1), n=36)
    m.lathe('lumiere', smooth([(0, 2.4), (.13, 2.406), (.19, 2.425), (.206, 2.45)], .02, 1), n=32)
    m.tube('blanc', [(.215 * math.cos(a), 2.44, .215 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 37)[:-1]], .008, 6, closed=True)
    m.lathe('blanc', smooth([(0, 2.392), (.014, 2.394), (.016, 2.41)], .003, 1), n=12)


@item
def wicker_pendant(m):
    """Suspension en osier : une grande cloche tressée."""
    m.tube('noir', [(0, 2.05, 0), (0, 2.49, 0)], .006, 6)
    m.lathe('noir', smooth([(.02, 2.465), (.06, 2.475), (.06, 2.5), (0, 2.5)], .005, 1), n=18)
    m.lathe('noir', smooth([(.028, 1.99), (.028, 2.06), (.01, 2.08)], .005, 1), n=12)
    profile = [(.05, 2.11), (.13, 2.095), (.22, 2.05), (.3, 1.97), (.35, 1.87), (.378, 1.76)]
    # Les montants vont par deux et se croisent.
    for k in range(18):
        for way in (-1, 1):
            m.tube('osier', [(r * math.cos(k * math.pi / 9 + way * .09 * i), y, r * math.sin(k * math.pi / 9 + way * .09 * i)) for i, (r, y) in enumerate(profile)], .0045, 3)
    for r, y, thick in ((.05, 2.11, .009), (.175, 2.075, .006), (.265, 2.01, .006), (.328, 1.92, .006), (.38, 1.762, .012)):
        m.tube('osier', [(r * math.cos(a), y, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 31)[:-1]], thick, 5, closed=True)
    m.ball('lumiere', 0, 1.93, 0, .065, 1.1, detail=2)


@item
def chandelier(m):
    """Lustre à huit branches et pampilles de verre."""
    m.lathe('laiton', smooth([(.015, 2.44), (.07, 2.47), (.07, 2.5), (0, 2.5)], .008, 1), n=18)
    for k in range(9):
        m.tube('laiton', [(.012 * math.cos(a) * (k % 2), 2.265 + k * .0215 + .014 * math.sin(a), .012 * math.cos(a) * ((k + 1) % 2)) for a in np.linspace(0, 2 * math.pi, 7)[:-1]], .003, 3, closed=True)
    m.lathe('laiton', smooth([(0, 1.955), (.02, 1.965), (.012, 1.985), (.05, 2.02), (.055, 2.06), (.022, 2.1), (.018, 2.16), (.04, 2.2), (.012, 2.25), (0, 2.26)], .008, 1), n=16)
    for k in range(8):
        a = k * math.pi / 4
        c, s = math.cos(a), math.sin(a)
        m.tube('laiton', [(r * c, y, r * s) for r, y in ((.04, 2.05), (.1, 2.0), (.18, 1.975), (.27, 1.99), (.325, 2.04), (.34, 2.1))], .0075, 5)
        m.lathe('laiton', smooth([(.01, 2.09), (.038, 2.108), (.034, 2.114), (.014, 2.108), (.014, 2.13), (0, 2.13)], .003, 1), .34 * c, 0, .34 * s, n=12)
        m.lathe('lumiere', smooth([(.011, 2.125), (.011, 2.18), (.016, 2.2), (.006, 2.235), (0, 2.245)], .004, 1), .34 * c, 0, .34 * s, n=8)
        for r, y in ((.34, 2.055), (.2, 1.93)):
            m.lathe('verre', [(0, -.036), (.016, -.014), (.012, .008), (0, .022)], r * c, y, r * s, n=6, angle=10)
            m.tube('laiton', [(r * c, y + .018, r * s), (r * c, y + .05, r * s)], .002, 3)
        # Un rang de perles de verre entre les branches.
        b = a + math.pi / 4
        for t in (.25, .5, .75):
            m.ball('verre', .34 * (c * (1 - t) + math.cos(b) * t), 2.1 - .16 * t * (1 - t) * 1.6, .34 * (s * (1 - t) + math.sin(b) * t), .011, detail=1)


# ---------------------------------------------------------------- Loisirs

def plank(m, color, outline, y0, y1, r=0., at=(0, 0, 0), rot=None, angle=35, bottom=True):
    """Une planche découpée, à plat : un contour (x, z), de y0 à y1, au dessus un peu adouci."""
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(outline, outline[1:] + outline[:1])) < 0:
        outline = outline[::-1]
    n, middle = len(outline), np.mean(outline, 0)
    rings = [(y0, 0.), (y1, 0.)] if not r else [(y0, 0.), (y1 - r, 0.), (y1, r)]
    points = []
    for y, inset in rings:
        for p in outline:
            way = np.array(p) - middle
            q = np.array(p) - way / max(1e-6, np.linalg.norm(way)) * inset
            points.append((q[0], y, q[1]))
    top = (len(rings) - 1) * n
    faces = [tuple(top + k for k in range(n))[::-1]] + ([tuple(range(n))] if bottom else [])
    faces += [(i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n) for i in range(len(rings) - 1) for k in range(n)]
    m.keep(color, points, faces, at, rot, angle)


def hoop(m, color, x, y, z, r, thick, axis='y', n=24, sides=6, squash=1.):
    """Un anneau d'axe x, y ou z."""
    path = []
    for a in np.linspace(0, 2 * math.pi, n + 1)[:-1]:
        c, q = r * math.cos(a), r * math.sin(a) * squash
        path.append({'y': (x + c, y, z + q), 'x': (x, y + c, z + q), 'z': (x + c, y + q, z)}[axis])
    m.tube(color, path, thick, sides, closed=True)


def curve(points, step=6):
    """Courbe fermée et lisse passant par les points donnés."""
    p, out = [np.array(q, float) for q in points], []
    for k in range(len(p)):
        a, b, c, d = p[k - 1], p[k], p[(k + 1) % len(p)], p[(k + 2) % len(p)]
        for t in np.linspace(0, 1, step + 1)[:-1]:
            out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - 3 * c + d - a) * t ** 3)))
    return out


@item
def grand_piano(m):
    """Piano à queue ouvert : cordes, pupitre, clavier et banquette."""
    side = [(.75, -.3), (.75, -.02), (.7, .16), (.58, .28), (.42, .37), (.28, .5), (.19, .68), (.06, .83), (-.16, .9), (-.42, .9), (-.62, .87), (-.73, .78), (-.75, .66), (-.75, -.3)]
    plank(m, 'noir', side, .58, .62)
    # La ceinture, puis la table d'harmonie en creux.
    middle = np.array((-.1, .2))
    inner = [tuple(middle + (np.array(p) - middle) * .93) for p in side]
    n = len(side)
    ring = [(x, y, z) for y, line in ((.6, side), (.87, side), (.87, inner), (.79, inner)) for x, z in line]
    m.keep('noir', ring, [(i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n) for i in range(3) for k in range(n)], angle=35)
    m.keep('laiton', [(x, .795, z) for x, z in inner], [tuple(range(n))[::-1]])
    for k in range(13):
        x = -.6 + k * .085
        far = .78 - .62 * max(0, (x + .3) / .85) ** 1.1
        m.tube('noir', [(x, .803, -.15), (x - .02, .803, far)], .003, 3)
    m.soft('noir', 0, .8, -.17, 1.38, .025, .05, .008, seg=1)
    # Le couvercle, tenu par sa béquille.
    lid = turn(z=38)
    plank(m, 'noir', [(x + .75, z) for x, z in side], 0, .024, .006, (-.75, .875, 0), lid)
    m.tube('laiton', [(.42, .87, .15), (.17, 1.585, .15)], .009, 6)
    # Le clavier entre ses deux joues.
    m.soft('noir', 0, .58, -.44, 1.5, .09, .3, .012)
    for x in (-.725, .725):
        m.soft('noir', x, .6, -.44, .05, .2, .3, .02)
    m.soft('noir', 0, .66, -.31, 1.44, .2, .035, .008, seg=1)
    m.slab('blanc', 0, .67, -.47, 1.39, .02, .2, chamfer=.003)
    for k in range(1, 28):
        m.slab('noir', -.695 + k * 1.39 / 28, .6895, -.47, .002, .0012, .2, chamfer=0)
        if k % 7 not in (3, 0):
            m.slab('noir', -.695 + k * 1.39 / 28, .688, -.435, .026, .014, .125, chamfer=.004)
    m.soft('noir', 0, .865, -.25, .72, .25, .018, .008, turn(x=16))
    for x, yaw in ((-.105, 4), (.105, -4)):
        m.soft('blanc', x, .888, -.272, .2, .2, .008, .003, turn(x=16) @ turn(y=yaw), seg=1)
    for x, z in ((-.62, -.3), (.62, -.3), (-.35, .68)):
        m.lathe('noir', smooth([(.03, .05), (.045, .12), (.04, .2), (.07, .42), (.075, .5), (.06, .52), (.075, .58)], .01, 1), x, 0, z, n=14)
        wheel(m, 'laiton', x, .03, z, .03, .013, 12)
    m.tube('noir', [(0, .58, -.05), (0, .12, -.05)], .022, 8)
    m.soft('noir', 0, .1, -.08, .22, .04, .1, .012, seg=1)
    for k in range(3):
        m.soft('laiton', -.06 + k * .06, .085, -.15, .028, .014, .1, .006, seg=1)
    m.seat('noir', 0, .4, -.82, .72, .09, .3, .035, .01, cells=(3, 1, 2))
    feet(m, 'noir', (-.29, .29), (-.92, -.72), .42, .013, .022, .01)


@item
def treadmill(m):
    """Tapis de course de salle : arche massive et grand écran."""
    m.soft('graphite', 0, .06, .02, .8, .09, 1.6, .03)
    m.soft('graphite', 0, .08, .62, .8, .17, .42, .06, form=lambda p: (p[0], p[1] - (.05 if p[1] > 0 and p[2] < -.1 else 0), p[2]))
    m.soft('noir', 0, .14, -.15, .58, .035, 1.46, .014)
    for k in range(9):
        m.slab('graphite', 0, .1745, -.78 + k * .15, .5, .0015, .008, chamfer=0)
    for x in (-.35, .35):
        m.soft('laiton', x, .135, -.15, .09, .035, 1.4, .012, seg=1)
        for k in range(5):
            m.slab('noir', x, .1695, -.7 + k * .28, .05, .002, .12, chamfer=0)
        way = math.copysign(1, x)
        m.tube('graphite', [(way * .37, .1, .66), (way * .38, .6, .72), (way * .37, 1.1, .76), (way * .32, 1.24, .76)], [.05, .042, .036, .036], 8)
        m.tube('noir', [(way * .37, 1.06, .74), (way * .37, 1.03, .6), (way * .37, 1.0, .3), (way * .365, .97, .25)], [.02, .026, .026, .018], 8)
    tilt = turn(x=14)
    m.soft('graphite', 0, 1.06, .7, .74, .12, .16, .04)
    m.soft('noir', 0, 1.18, .765, .84, .43, .05, .022, tilt)
    at = lambda x, y, off=.027: tuple(tilt @ np.array((x, y - .215, -off)) + (0, 1.395, .765))
    def view(color, outline, layer):
        m.plate(color, outline, -.0258 - layer * .0012, (0, 1.395, .765), tilt)
    view('ciel', box2(-.37, -.17, .74, .34), 0)
    view('feuille', [(-.37, -.17), (.37, -.17), (.37, -.03), (.22, .02), (.05, -.02), (-.12, .05), (-.26, .0), (-.37, .03)], 1)
    view('gris', [(-.12, -.17), (.12, -.17), (.022, -.0), (-.008, -.0)], 2)
    view('laiton', disc(.24, .1, .035, n=16), 1)
    view('noir', box2(-.35, .115, .2, .035), 2)
    for k, color in enumerate(('feuille', 'laiton')):
        view(color, box2(-.342 + k * .1, .124, .08, .016), 3)
    m.soft('laiton', 0, 1.13, .628, .05, .05, .02, .008, seg=1)
    for x in (-.32, .32):
        wheel(m, 'noir', x, .1, -.74, .04, .03, 12)


@item
def small_treadmill(m):
    """Tapis pliable : cadre en tube, console fine, vérin."""
    for x in (-.28, .28):
        m.tube('graphite', [(x, .075, -.77), (x, .075, .5), (x, .085, .62)], .03, 8)
        way = math.copysign(1, x)
        m.tube('gris', [(x, .06, .3), (x, .05, .72), (x, .1, .74), (x, .7, .7), (x, 1.12, .68)], .021, 8)
        m.tube('gris', [(x, .94, .69), (x, .95, .5), (x, .94, .38)], .018, 8)
        m.tube('noir', [(x, .952, .56), (x, .94, .36)], .025, 8)
        m.lathe('noir', smooth([(0, 0), (.034, 0), (.03, .014), (0, .015)], .004, 1), x + way * .012, .085, .62, turn(z=-90 * way), 12)
    m.soft('noir', 0, .085, -.1, .46, .05, 1.36, .02)
    for k in range(3):
        m.slab('gris', 0, .1345, -.55 + k * .4, .44, .001, .008, chamfer=0)
    for z in (-.76, .5):
        m.tube('graphite', [(-.28, .075, z), (.28, .075, z)], .022, 6)
    m.soft('graphite', 0, .08, .55, .5, .11, .16, .035)
    m.tube('gris', [(.2, .1, .3), (.2, .34, .7)], .012, 6)
    m.tube('noir', [(.2, .2, .47), (.2, .34, .7)], .018, 6)
    tilt = turn(x=30)
    m.soft('noir', 0, 1.09, .68, .62, .2, .04, .018, tilt)
    centre = (0, 1.19, .68)
    m.plate('graphite', box2(-.27, -.075, .54, .15), -.0212, centre, tilt)
    m.plate('neon', box2(-.1, -.02, .2, .07), -.0224, centre, tilt)
    for x in (-.2, -.15, .15, .2):
        m.plate('gris', disc(x, .01, .017, n=10), -.0224, centre, tilt)
    m.plate('noir', box2(-.1, -.06, .2, .022), -.0224, centre, tilt)


@item
def home_gym(m):
    """Cage de musculation, banc, barre chargée et haltères."""
    m.soft('graphite', 0, 0, 0, 1.9, .03, .94, .01, seg=1)
    for x in (-.8, .12):
        for z in (-.36, .36):
            m.soft('noir', x, .03, z, .065, 2.03, .065, .01, seg=1)
            for k in range(4):
                m.lathe('chrome', [(.009, 0), (0, .001)], x, 1.0 + k * .13, z - .033, turn(x=-90), 8)
        m.soft('noir', x, 2.05, 0, .065, .065, .79, .01, seg=1)
        m.soft('noir', x, .03, 0, .065, .06, .79, .01, seg=1)
        # Les crochets qui portent la barre.
        m.tube('laiton', [(x, 1.27, -.39), (x, 1.27, -.455), (x, 1.31, -.462)], .014, 6)
    for z in (-.36, .36):
        m.soft('noir', -.34, 2.05, z, .9, .065, .065, .01, seg=1)
    m.tube('chrome', [(-.8, 1.98, 0), (-.62, 1.98, 0), (-.56, 1.93, 0), (-.12, 1.93, 0), (-.06, 1.98, 0), (.12, 1.98, 0)], .016, 7)
    m.soft('laiton', -.34, 1.95, .36, .5, .09, .02, .006, seg=1)
    m.tube('chrome', [(-1.03, 1.3, -.425), (.35, 1.3, -.425)], .013, 8)
    for q, x in ((-1, -.86), (1, .18)):
        for k, (r, color) in enumerate(((.045, 'chrome'), (.22, 'graphite'), (.185, 'rouge'), (.13, 'laiton'))):
            wide = .012 if k == 0 else .017
            c = x + q * (.01 + k * .036)
            m.lathe(color, [(0, -wide), (r * .3, -wide), (r * .34, -wide * .5), (r * .8, -wide * .5), (r * .86, -wide), (r, -wide), (r, wide), (r * .86, wide), (r * .8, wide * .5), (r * .34, wide * .5), (r * .3, wide), (0, wide)] if k else [(0, -wide), (r, -wide), (r, wide), (0, wide)], c, 1.3, -.425, turn(z=90), 16 if k else 10)
    # Le banc, dossier un peu relevé.
    m.soft('noir', -.34, .3, .0, .06, .06, .82, .01, seg=1)
    for z in (-.33, .3):
        m.tube('noir', [(-.5, .045, z), (-.18, .045, z)], .022, 7)
        m.tube('noir', [(-.34, .05, z), (-.34, .33, z * .8)], .025, 7)
    m.seat('cognac', -.34, .37, -.25, .3, .08, .32, .03, .008, cells=(2, 1, 2), seg=1)
    m.seat('cognac', -.34, .46, .17, .3, .08, .52, .03, .008, turn(x=-20), cells=(2, 1, 2), seg=1)
    m.tube('noir', [(-.34, .33, .12), (-.34, .5, .27)], .016, 6)
    # Le rangement des haltères et le ballon.
    for x in (.42, .95):
        m.tube('noir', [(x, .03, .05), (x, .8, .36)], .02, 7)
        m.tube('noir', [(x, .03, .4), (x, .8, .36)], .02, 7)
    for y, z in ((.3, .16), (.6, .28)):
        m.soft('noir', .685, y, z, .55, .03, .22, .008, turn(x=-18), seg=1)
        for k in range(4):
            x = .49 + k * .13
            for q in (-1, 1):
                m.lathe('graphite', [(0, -.026), (.042, -.026), (.05, -.018), (.05, .018), (.042, .026), (0, .026)], x, y + .082 - q * -.026, z + q * .072, turn(x=90 - 18), 6, angle=20)
            m.tube('chrome', [(x, y + .056, z - .075), (x, y + .108, z + .075)], .012, 6)
    m.lathe('emeraude', [(.21 * math.sin(a), -.21 * math.cos(a)) for a in np.linspace(0, math.pi, 10)], .7, .24, -.22, n=16, angle=80)


@item
def pool_table(m):
    """Billard américain, triangle de boules et porte-queues."""
    for x in (-.93, .93):
        for z in (-.42, .42):
            m.lathe('noyer', smooth([(.055, 0), (.06, .04), (.045, .08), (.07, .2), (.095, .42), (.075, .46), (.1, .5), (.1, .58)], .012, 1), x, 0, z, n=12)
    m.soft('noyer', 0, .55, 0, 2.2, .2, 1.18, .03)
    m.soft('noyer', 0, .54, 0, 2.24, .035, 1.22, .012, seg=1)
    m.slab('tapis', 0, .775, 0, 2.14, .012, 1.08, chamfer=0)
    # Les bandes laissent la place des poches.
    for z in (-1, 1):
        for x in (-.52, .52):
            m.soft('noyer', x, .75, z * .597, .9, .1, .116, .022)
            m.soft('tapis', x, .787, z * .522, .86, .042, .044, .014, seg=1)
    for x in (-1, 1):
        m.soft('noyer', x * 1.122, .75, 0, .116, .1, .96, .022)
        m.soft('tapis', x * 1.046, .787, 0, .044, .042, .88, .014, seg=1)
    for x in (-1.09, 0, 1.09):
        for z in (-1, 1):
            c = z * (.555 if x else .585)
            m.lathe('noyer', [(.06, .72), (.093, .75), (.09, .85), (.066, .85), (.058, .8), (0, .79)], x, 0, c, n=16)
            m.lathe('noir', [(.062, .81), (0, .805)], x, 0, c, n=16)
            hoop(m, 'laiton', x, .851, c, .07, .009, n=16, sides=4)
    for x in (-.75, -.5, -.25, .25, .5, .75):
        for z in (-1, 1):
            m.lathe('blanc', [(.009, 0), (0, .001)], x, .8505, z * .605, n=6)
    colors, k = ('jaune', 'nuit', 'rouge', 'rubis', 'orange', 'emeraude', 'noir', 'blanc', 'lagune', 'cognac'), 0
    for row in range(4):
        for i in range(row + 1):
            m.ball(colors[k], .45 + row * .054, .817, (i - row / 2) * .062, .03, detail=1)
            k += 1
    m.ball('blanc', -.55, .817, .05, .03)
    m.tube('chene', [(-1.345, .92, -.115), (-.62, .83, .035)], [.014, .007], 7)
    m.tube('noir', [(-1.35, .9205, -.116), (-1.08, .887, -.06)], [.0155, .0135], 7)
    m.soft('noir', 1.395, 0, .1, .05, .06, .34, .01, seg=1)
    m.soft('noir', 1.41, .03, .1, .02, 1.27, .3, .008, seg=1)
    m.soft('noir', 1.385, 1.0, .1, .06, .03, .3, .008, seg=1)
    for z in (0, .1, .2):
        m.tube('chene', [(1.38, .06, z), (1.385, 1.42, z)], [.015, .006], 7)


@item
def awale(m):
    """L'awalé : un plateau sculpté sur quatre pieds, douze trous et leurs graines."""
    def boat(p):
        return p[0] * (1 - .12 * (p[2] / .42) ** 4), p[1] + .02 * (abs(p[2]) / .42) ** 4, p[2]
    m.soft('acajou', 0, .335, 0, .32, .105, .84, .036, cells=(2, 1, 6), form=boat)
    rng = np.random.default_rng(3)
    for x in (-.073, .073):
        for k in range(6):
            z = -.29 + k * .116
            m.lathe('noir', [(.047, .001), (.03, .0008), (0, .0006)], x, .44, z, n=16)
            hoop(m, 'acajou', x, .4405, z, .049, .006, n=16, sides=5)
            for j in range(4 - (k + (x > 0)) % 2):
                a = j * 1.7 + k
                m.ball('gris', x + .021 * math.cos(a), .447, z + .021 * math.sin(a), .0125, .85, detail=1)
    for z in (-.37, .37):
        m.lathe('noir', [(.036, .4605), (0, .46)], 0, 0, z, n=14, sx=1.9)
    for x in (-.1, .1):
        for z in (-.26, .26):
            m.lathe('acajou', smooth([(.024, 0), (.03, .05), (.02, .09), (.032, .2), (.026, .3), (.034, .36)], .008, 1), x, 0, z, n=10)
    # Deux tabourets à l'assise creusée.
    for x in (-.36, .36):
        m.soft('noyer', x, .24, 0, .24, .055, .36, .02, cells=(1, 1, 5), form=lambda p: (p[0], p[1] + .035 * (p[2] / .18) ** 2 - .02, p[2]))
        for z in (-1, 1):
            m.soft('noyer', x, 0, z * .11, .18, .25, .035, .012, turn(x=z * 7), seg=1)
        m.tube('noyer', [(x, .1, -.12), (x, .1, .12)], .012, 6)


@item
def foosball(m):
    """Baby-foot : caisse, barres chromées et joueurs."""
    for x in (-.55, .55):
        for z in (-.29, .29):
            m.soft('noyer', x, 0, z, .085, .6, .085, .015, form=lambda p: (p[0] * (1 + .3 * p[1]), p[1], p[2] * (1 + .3 * p[1])))
    m.soft('chene', 0, .56, 0, 1.3, .25, .76, .015, bottom=True)
    for z in (-.383,):
        m.soft('noyer', 0, .6, z, 1.1, .16, .01, .004, seg=1)
        for x in (-.35, 0, .35):
            m.soft('orange', x, .635, z - .004, .22, .09, .008, .003, seg=1)
    m.slab('pelouse', 0, .81, 0, 1.24, .008, .7, chamfer=0)
    for x in (-.65, .65):
        m.soft('noyer', x, .8, 0, .05, .1, .77, .012)
        q = -math.copysign(1, x)
        m.soft('noir', x + q * .026, .82, 0, .006, .06, .2, .002, seg=1)
    for z in (-.36, .36):
        m.soft('noyer', 0, .8, z, 1.3, .1, .05, .012)
    border(m, 'blanc', 1.22, .66, .008, .8186)
    inlay(m, 'blanc', box2(-.004, -.33, .008, .66), .8186)
    outer = disc(0, 0, .11, n=24)
    for (ax, az), (bx, bz) in zip(outer, outer[1:] + outer[:1]):
        inlay(m, 'blanc', [(ax, az), (bx, bz), (bx * .93, bz * .93), (ax * .93, az * .93)], .8188)
    m.ball('blanc', .06, .829, .07, .011, detail=1)
    rng = np.random.default_rng(1)
    for k in range(8):
        x = -.5 + k / 7
        color = 'orange' if k in (0, 1, 3, 5) else 'blanc'
        side = -1 if color == 'orange' else 1
        m.tube('chrome', [(x, .885, -side * .42), (x, .885, side * .42)], .007, 6)
        m.lathe('noir', [(0, -.045), (.014, -.045), (.018, -.02), (.014, .0), (.018, .03), (.012, .045), (0, .045)], x, .885, side * .435, turn(x=90), 9)
        kick = turn(z=float(rng.uniform(-14, 14)))
        for z in ((0,) if k in (0, 7) else (-.17, .17) if k in (1, 6) else (-.2, 0, .2)):
            at = lambda y: tuple(kick @ np.array((0, y, 0)) + (x, .885, z))
            m.slab(color, *(np.array(at(-.01)) - (0, .026, 0)), .024, .052, .042, kick, .006)
            m.slab(color, *(np.array(at(-.045)) - (0, .013, 0)), .03, .026, .028, kick, .004)
            m.ball(color, *at(.032), .0165, detail=1)


@item
def ping_pong(m):
    """Table de ping-pong pliante, deux raquettes et une balle."""
    for x in (-.652, .652):
        m.soft('lagune', x, .72, 0, 1.296, .03, 1.4, .008, seg=1)
        q = math.copysign(1, x)
        m.slab('blanc', x, .7492, 0, 1.28, .0015, .014, chamfer=0)
        for z in (-.685, .685):
            m.slab('blanc', x, .7492, z, 1.28, .0015, .022, chamfer=0)
        m.slab('blanc', q * 1.285, .7492, 0, .022, .0015, 1.39, chamfer=0)
        for z in (-.6, .6):
            m.soft('graphite', x, .675, z, 1.16, .045, .03, .008, seg=1)
            m.tube('graphite', [(q * 1.02, .06, z), (q * 1.02, .68, z)], .02, 7)
            m.tube('graphite', [(q * .28, .06, z), (q * .28, .68, z)], .02, 7)
            m.tube('graphite', [(q * .28, .25, z), (q * .72, .68, z)], .01, 5)
            wheel(m, 'noir', q * .28, .035, z, .035, .014, 12)
            m.lathe('noir', [(.03, 0), (.024, .03), (.02, .06)], q * 1.02, 0, z, n=10)
        m.tube('graphite', [(q * 1.02, .2, -.6), (q * 1.02, .2, .6)], .014, 6)
        m.tube('graphite', [(q * .28, .2, -.6), (q * .28, .2, .6)], .014, 6)
    # Le filet : une maille et ses deux poteaux.
    for z in (-.735, .735):
        m.tube('noir', [(0, .7, z), (0, .895, z)], .01, 6)
        m.soft('noir', 0, .7, z * .97, .05, .05, .06, .01, seg=1)
    for y in np.linspace(.758, .87, 5):
        m.tube('noir', [(0, y, -.735), (0, y, .735)], .0022, 3)
    for z in np.linspace(-.71, .71, 33):
        m.tube('noir', [(0, .752, z), (0, .88, z)], .002, 3)
    m.soft('blanc', 0, .876, 0, .012, .02, 1.46, .004, seg=1)
    for x, z, yaw, color in ((-.9, .3, 25, 'rouge'), (.9, -.3, 200, 'noir')):
        rot = turn(y=yaw)
        m.lathe('chene', smooth([(0, .002), (.078, .002), (.078, .009), (0, .009)], .002, 1), x, .75, z, n=22, sz=1.06)
        m.lathe(color, smooth([(.076, .009), (.076, .013), (0, .013)], .002, 1), x, .75, z, n=22, sz=1.06)
        p = rot @ np.array((0, 0, .115)) + (x, 0, z)
        m.soft('chene', p[0], .752, p[2], .027, .018, .1, .008, rot, seg=1)
    m.ball('blanc', -.6, .771, .1, .02)


@item
def dumbbells(m):
    """Huit haltères hexagonaux sur leur rack incliné."""
    for x in (-.4, .4):
        m.tube('noir', [(x, .012, -.2), (x, .71, .25)], .021, 8)
        m.tube('noir', [(x, .012, .28), (x, .71, .25)], .021, 8)
        m.tube('noir', [(x, .2, -.08), (x, .2, .275)], .014, 6)
        for z in (-.2, .28):
            m.lathe('noir', smooth([(.026, -.012), (.024, .018), (0, .018)], .004, 1), x, 0, z, n=10)
    m.tube('noir', [(-.4, .1, .278), (.4, .1, .278)], .014, 6)
    tilt = turn(x=-24)
    for y, z, color, big in ((.23, -.045, 'noir', 1.1), (.5, .13, 'rouge', .95)):
        for off in (-.06, .06):
            p = tilt @ np.array((0, 0, off)) + (0, y, z)
            m.soft('graphite', 0, p[1], p[2], .82, .022, .045, .006, tilt, seg=1)
        for k in range(4):
            x, s = -.3 + k * .2, big * (1 - .06 * k)
            centre = tilt @ np.array((0, .012 + .058 * s, 0)) + (x, y + .012, z)
            for q in (-1, 1):
                p = tilt @ np.array((0, 0, q * .075)) + centre
                m.lathe(color, smooth([(0, -.034), (.05 * s, -.034), (.064 * s, -.02), (.064 * s, .02), (.05 * s, .034), (0, .034)], .003, 1), *p, tilt @ turn(x=90), 6, angle=20)
                m.lathe('chrome', [(.024 * s, 0), (0, .001)], *(p + tilt @ np.array((0, 0, q * .0345))), tilt @ turn(x=90 * q), 12)
            a, b = (tilt @ np.array((0, 0, q)) + centre for q in (-.05, .05))
            m.tube('chrome', [a, (a + b) / 2, b], [.012, .0155, .012], 8)


@item
def exercise_bike(m):
    """Vélo d'intérieur : volant d'inertie, selle, guidon et compteur."""
    for z in (-.36, .37):
        m.tube('noir', [(-.215, .032, z), (.215, .032, z)], .026, 8)
        for x in (-.2, .2):
            m.lathe('noir', [(0, -.02), (.032, -.02), (.034, 0), (.032, .02), (0, .02)], x, .034, z, turn(z=90), 10)
    m.tube('graphite', [(0, .045, -.36), (0, .1, -.1), (0, .1, .12), (0, .045, .37)], .03, 8)
    # Le volant, cerclé de rouge.
    m.lathe('noir', smooth([(0, -.022), (.05, -.022), (.06, -.01), (.16, -.01), (.17, -.022), (.2, -.022), (.2, .022), (.17, .022), (.16, .01), (.06, .01), (.05, .022), (0, .022)], .003, 1), 0, .34, .2, turn(z=90), 30)
    m.lathe('rouge', smooth([(.185, -.023), (.196, -.028), (.215, -.02), (.215, .02), (.196, .028), (.185, .023)], .004, 1), 0, .34, .2, turn(z=90), 30)
    for x in (-.034, .034):
        m.tube('graphite', [(x, .1, .06), (x, .34, .2), (x * .6, .62, .2)], [.014, .017, .016], 7)
    m.tube('graphite', [(0, .1, -.02), (0, .4, -.12), (0, .56, -.17)], .032, 8)
    m.tube('inox', [(0, .5, -.15), (0, .7, -.215)], .018, 8)
    m.lathe('rouge', smooth([(.02, 0), (.018, .025), (0, .026)], .004, 1), 0, .53, -.195, turn(x=-100), 10)
    m.tube('graphite', [(0, .24, .02), (0, .58, .17), (0, .98, .25)], [.03, .034, .024], 8)
    m.soft('noir', 0, .71, -.24, .2, .07, .27, .032, cells=(2, 1, 3), form=lambda p: (p[0] * (1 if p[2] < -.02 else .5 + .5 * math.exp(-(p[2] + .02) * 14)), p[1] + .012 * (p[2] / .13) ** 2, p[2]))
    m.tube('noir', [(-.18, 1.05, .05), (-.2, 1.03, .12), (-.16, 1.0, .22), (0, .985, .25), (.16, 1.0, .22), (.2, 1.03, .12), (.18, 1.05, .05)], .015, 7)
    for x in (-1, 1):
        m.tube('graphite', [(x * .18, 1.05, .055), (x * .197, 1.034, .11)], .02, 8)
    tilt = turn(x=24)
    m.soft('noir', 0, 1.0, .27, .22, .15, .035, .014, tilt)
    m.plate('neon', box2(-.085, -.02, .17, .08), -.0182, (0, 1.075, .27), tilt)
    m.plate('inox', box2(-.06, -.05, .12, .016), -.0182, (0, 1.075, .27), tilt)
    m.lathe('graphite', smooth([(0, -.045), (.07, -.045), (.075, -.03), (.075, .03), (.07, .045), (0, .045)], .006, 1), 0, .3, .0, turn(z=90), 20)
    for q in (-1, 1):
        end = np.array((q * .075, .3 + q * .13, -.0 - q * .06))
        m.tube('inox', [(q * .04, .3, 0), (q * .062, .3, 0), end], .012, 6)
        m.soft('noir', q * .125, end[1] - .012, end[2], .085, .025, .095, .008, seg=1)


@item
def djembe(m):
    """Deux djembés : fût tourné, cordes en zigzag, peau claire."""
    for x, z, s in ((-.12, .08, 1.), (.2, -.12, .74)):
        m.lathe('acajou', smooth([(.1 * s, 0), (.135 * s, 0), (.12 * s, .08 * s), (.085 * s, .24 * s), (.09 * s, .3 * s), (.17 * s, .42 * s), (.195 * s, .53 * s), (.195 * s, .61 * s)], .02 * s, 2), x, 0, z, n=26)
        for y in (.09, .275):
            r = {.09: .119, .275: .088}[y]
            hoop(m, 'noir', x, y * s, z, r * s, .006 * s, n=22, sides=5)
        m.lathe('lin', smooth([(.199 * s, .575 * s), (.2 * s, .628 * s), (.19 * s, .638 * s), (0, .64 * s)], .006 * s, 1), x, 0, z, n=28)
        for y, r in ((.42, .172), (.565, .203)):
            hoop(m, 'noir', x, y * s, z, r * s, .009 * s, n=26, sides=5)
        for k in range(12):
            a, b = k * math.pi / 6, (k + .5) * math.pi / 6
            top, low = lambda t: (x + .206 * s * math.cos(t), .56 * s, z + .206 * s * math.sin(t)), lambda t: (x + .177 * s * math.cos(t), .425 * s, z + .177 * s * math.sin(t))
            middle = lambda t: (x + .2 * s * math.cos(t), .5 * s, z + .2 * s * math.sin(t))
            m.tube('blanc', [top(a), middle(a + .13), low(b), middle(b + .13), top(a + math.pi / 6)], .0045 * s, 4)


@item
def guitar_stand(m):
    """Guitare folk sur son pied."""
    lean = turn(x=9)
    base = np.array((0, .3, .0))
    place = lambda x, y, z: tuple(lean @ np.array((x, y, z)) + base)
    # Le contour d'une vraie guitare : grande hanche, taille, petite hanche.
    outline = curve([(0, -.17), (.1, -.155), (.18, -.07), (.193, .03), (.155, .12), (.122, .19), (.138, .27), (.12, .35), (.05, .385), (-.05, .385), (-.12, .35), (-.138, .27), (-.122, .19), (-.155, .12), (-.193, .03), (-.18, -.07), (-.1, -.155)], 3)
    n = len(outline)
    def shell(color, rings, caps):
        points = [place(x * k, .1 + (y - .1) * k, z) for z, k in rings for x, y in outline]
        faces = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(len(rings) - 1) for k in range(n)]
        if caps:
            faces += [tuple(range(n))[::-1], tuple((len(rings) - 1) * n + k for k in range(n))]
        m.keep(color, points, faces, angle=40)
    shell('noyer', [(-.044, .985), (-.038, 1.012), (.044, 1.0), (.05, .97)], True)
    shell('orange', [(-.0465, .965), (-.044, .985)], True)
    front = -.0475
    flat_ = lambda color, pts, layer: m.keep(color, [place(x, y, front - layer * .0012) for x, y in pts], [tuple(range(len(pts)))[::-1]])
    flat_('noyer', disc(0, .215, .062, n=24), 0)
    flat_('noir', disc(0, .215, .05, n=24), 1)
    flat_('noir', [(.02, .16), (.075, .1), (.1, .13), (.095, .19), (.064, .215), (.045, .17)], .5)
    m.soft('noir', *(np.array(place(0, .035, front - .006)) - (0, .013, 0)), .13, .026, .014, .005, lean, seg=1)
    mid = lambda y, h: np.array(place(0, y + h / 2, 0)) - (0, h / 2, 0)
    p = np.array(place(0, .6, -.045)) - (0, .24, 0)
    m.soft('noyer', *p, .05, .48, .026, .009, lean)
    p = np.array(place(0, .565, -.0595)) - (0, .275, 0)
    m.soft('noir', *p, .046, .55, .006, .002, lean, seg=1)
    for k in range(9):
        p = np.array(place(0, .83 - .3 * (1 - .86 ** k) * 1.35, -.0632)) - (0, .001, 0)
        m.slab('chrome', *p, .045, .002, .0015, lean, 0)
    head = [(-.026, 0), (.026, 0), (.042, .05), (.038, .16), (.014, .172), (0, .162), (-.014, .172), (-.038, .16), (-.042, .05)]
    points = [place(x, .845 + y, z + .06 * y) for z in (-.056, -.038) for x, y in head]
    c = len(head)
    m.keep('noir', points, [tuple(range(c))[::-1], tuple(c + k for k in range(c))] + [(k, (k + 1) % c, c + (k + 1) % c, c + k) for k in range(c)], angle=30)
    for q in (-1, 1):
        for k in range(3):
            m.tube('chrome', [place(q * .036, .905 + k * .04, -.044), place(q * .058, .905 + k * .04, -.044)], [.004, .008], 6)
    for k in range(6):
        x = -.016 + k * .0064
        m.tube('chrome', [place(x * 1.3, .035, front - .0145), place(x, .845, -.0665)], .0011, 3)
    # Le pied en A et ses bras.
    for q in (-1, 1):
        m.tube('noir', [(q * .19, .024, -.1), (q * .05, .3, .1), (0, .42, .13)], .012, 7)
        m.tube('noir', [(q * .09, .22, .045), (q * .09, .115, .0), (q * .09, .11, -.075), (q * .09, .14, -.1)], .011, 7)
        m.lathe('noir', smooth([(.013, -.012), (.013, .02), (0, .02)], .003, 1), q * .19, .024, -.1, n=8)
    m.tube('noir', [(-.09, .22, .045), (.09, .22, .045)], .01, 6)
    m.tube('noir', [(0, .024, .28), (0, .42, .13), (0, .86, .125)], .012, 7)
    m.tube('noir', [(-.06, .9, .05), (-.055, .87, .12), (.055, .87, .12), (.06, .9, .05)], .01, 6)


# ---------------------------------------------------------------- Jardin

@item
def summer_kitchen(m):
    """Cuisine d'été : gril à capot, évier et rangements."""
    m.soft('graphite', 0, .06, .1, 1.88, .8, .68, .015)
    m.soft('marbre', 0, .86, .1, 1.94, .05, .74, .014)
    for line in ([(-.94, .3), (-.8, .2), (-.6, .33), (-.52, .44)], [(.56, -.24), (.66, -.12), (.8, -.16), (.95, -.05)], [(-.9, -.2), (-.75, -.12), (-.55, -.24)]):
        for a, b in zip(line, line[1:]):
            m.tube('veine', [(a[0], .9085, a[1]), (b[0], .9085, b[1])], .004, 4)
    for x in (-.71, .71):
        for y, h in ((.1, .5), (.62, .2)):
            m.soft('noyer', x, y, -.25, .43, h, .022, .008, bottom=False)
            door_handle(m, 'laiton', (x - .09, y + h - .05, -.262), (x + .09, y + h - .05, -.262), (0, 0, -.022), .008, 6)
    for x in (-.228, .228):
        m.soft('noir', x, .1, -.25, .445, .72, .022, .008, bottom=False)
        q = -math.copysign(1, x)
        door_handle(m, 'laiton', (x + q * .18, .4, -.262), (x + q * .18, .64, -.262), (0, 0, -.022), .008, 6)
    m.soft('inox', 0, .905, .1, .92, .11, .56, .016)
    for k in range(4):
        m.lathe('laiton', smooth([(.032, 0), (.028, .024), (0, .026)], .004, 1), -.3 + k * .2, .96, -.18, turn(x=-90), 14)
    # Le capot bombé.
    arc = [(-.17 + .25 - .25 * math.cos(a) * 1.0, .0 + .27 * math.sin(a) ** .8) for a in np.linspace(0, math.pi, 11)]
    n = len(arc)
    points = [(x * (1 if inset == 0 else 1), 1.01 + y * (1 - inset), .13 + (z - .08) * (1 - inset)) for x, inset in ((-.42, .12), (-.405, 0), (.405, 0), (.42, .12)) for z, y in arc]
    m.keep('inox', points, [(i * n + k, i * n + k + 1, (i + 1) * n + k + 1, (i + 1) * n + k) for i in range(3) for k in range(n - 1)] + [tuple(range(n))[::-1], tuple(3 * n + k for k in range(n))], angle=40)
    door_handle(m, 'laiton', (-.27, 1.115, -.105), (.27, 1.115, -.105), (0, -.01, -.045), .012, 7)
    m.lathe('laiton', smooth([(0, 0), (.045, 0), (.042, .01), (0, .012)], .003, 1), 0, 1.2, -.052, turn(x=-60), 16)
    # L'évier et son robinet.
    m.lathe('inox', smooth([(.155, 0), (.172, .006), (.16, .01), (.15, .003), (0, .002)], .003, 1), .72, .91, .06, n=24)
    m.lathe('noir', [(.02, .0035), (0, .0035)], .72, .91, .06, n=10)
    m.tube('laiton', [(.72, .91, .34), (.72, 1.12, .34), (.72, 1.165, .31), (.72, 1.165, .2), (.72, 1.12, .17)], .012, 7)
    m.tube('laiton', [(.72, .95, .34), (.79, .97, .33)], .008, 6)
    m.soft('noyer', -.7, .91, .08, .34, .025, .24, .008, turn(y=6), seg=1)
    fruit(m, ('rouge', 'rouge', 'feuille', 'rouge'), -.74, .968, .08, .034, .05)
    m.soft('inox', -.58, .936, .07, .02, .003, .15, .001, turn(y=12), seg=1)
    m.soft('noir', -.592, .934, -.03, .02, .012, .08, .004, turn(y=12), seg=1)


@item
def jacuzzi(m):
    """Jacuzzi carré habillé de bois, sièges moulés et bulles."""
    m.soft('noir', 0, 0, 0, 1.86, .06, 1.86, .02, seg=1)
    m.soft('noyer', 0, .04, 0, 1.9, .72, 1.9, .06)
    for side in range(4):
        rot = turn(y=side * 90)
        for k in range(15):
            p = rot @ np.array((-.84 + k * .12, 0, -.95))
            m.slab('noyer', p[0], .06, p[2], .112, .68, .028, rot, .008)
    # La coque : rebord large, puis la paroi qui plonge.
    n = 44
    def ring(a, y, power):
        return [(math.copysign(abs(math.cos(t)) ** (2 / power), math.cos(t)) * a, y, math.copysign(abs(math.sin(t)) ** (2 / power), math.sin(t)) * a) for t in np.linspace(0, 2 * math.pi, n + 1)[:-1]]
    rings = [ring(.96, .74, 14), ring(.99, .76, 14), ring(.99, .82, 14), ring(.97, .842, 14), ring(.78, .846, 6), ring(.75, .83, 6), ring(.72, .7, 6)]
    m.keep('blanc', [p for q in rings for p in q], [(i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n) for i in range(len(rings) - 1) for k in range(n)], angle=50)
    m.keep('eau', ring(.745, .795, 6), [tuple(range(n))[::-1]])
    rng = np.random.default_rng(8)
    for x, z in ((-.45, -.45), (.45, -.45), (-.45, .45), (.45, .45), (0, 0)):
        for k in range(6):
            a, out = k * 1.05 + x, .1 * (k % 3) / 2 + .02
            m.ball('mousse', x + out * math.cos(a), .797, z + out * math.sin(a), rng.uniform(.03, .058), .5, detail=1)
    for x, z in ((-.67, -.67), (.67, -.67), (-.67, .67), (.67, .67)):
        yaw = 45 if x * z > 0 else -45
        m.soft('graphite', x, .815, z, .32, .055, .15, .024, turn(y=yaw), cells=(3, 1, 1), form=lambda p: (p[0], p[1] - .012 * (1 - (p[0] / .16) ** 2) * max(0, p[1] / .0275), p[2]))
    m.soft('ecran', 0, .84, -.885, .28, .012, .13, .005, seg=1)
    m.slab('ciel', -.03, .8515, -.885, .16, .001, .07, chamfer=0)
    for k in range(2):
        m.lathe('lumiere', [(.011, 0), (0, .001)], .08 + k * .035, .852, -.885, n=10)
    for x in (-.885, .885):
        m.slab('lumiere', x, .8445, 0, .024, .002, 1.2, chamfer=0)
    for k in range(2):
        m.lathe('blanc', smooth([(.03, 0), (.028, .02), (0, .021)], .004, 1), -.25 - k * .1, .84, -.885, n=14)


@item
def sun_lounger(m):
    """Bain de soleil en bois, matelas matelassé et dossier relevé."""
    for x in (-.32, .32):
        m.soft('chene', x, .2, -.05, .045, .075, 1.77, .014)
        for z in (-.72, .3):
            m.soft('chene', x, 0, z, .05, .22, .06, .012, seg=1)
        m.tube('chene', [(x * .8, .24, .74), (x * .8, .46, .56)], .014, 6)
    for z in (-.72, .3, .8):
        m.soft('chene', 0, .205, z, .6, .05, .04, .01, seg=1)
    for k in range(8):
        m.soft('chene', 0, .265, -.86 + k * .145, .66, .018, .1, .006, seg=1)
    tilt = turn(x=-32)
    m.soft('chene', 0, .431, .555, .655, .038, .7, .008, tilt, seg=1)
    # Le matelas en trois coussins cousus.
    for z, d in ((-.7, .4), (-.29, .4), (.09, .34)):
        m.seat('blanc', 0, .283, z, .66, .085, d, .035, .012, seam=.005, cells=(3, 1, 2))
    for off in (-.17, .17):
        p = tilt @ np.array((0, .06, off)) + (0, .4475, .55)
        m.seat('blanc', 0, p[1] - .0425, p[2], .66, .085, .335, .035, .012, tilt, .005, cells=(3, 1, 2))
    p = tilt @ np.array((0, .024, 0)) + (0, .4475, .55)
    m.soft('blanc', 0, p[1] - .013, p[2], .65, .026, .67, .01, tilt, seg=1)
    p = tilt @ np.array((0, .14, .2)) + (0, .4475, .55)
    m.seat('emeraude', 0, p[1] - .045, p[2], .46, .09, .2, .04, .01, tilt, .005, cells=(3, 1, 2))
    m.soft('emeraude', 0, .375, -.7, .69, .02, .3, .009, seg=1)
    for z in (-.8, -.6):
        m.slab('blanc', 0, .3945, z, .68, .001, .02, chamfer=0)
    m.soft('emeraude', 0, .3, -.7, .698, .09, .28, .009, seg=1, bottom=False)


@item
def garden_lounge(m):
    """Salon d'extérieur : canapé en bois, table basse et parasol déporté."""
    for x in (-1.3, 1.3):
        q = math.copysign(1, x)
        for z in (.2, .92):
            m.soft('chene', x, 0, z, .075, .53 if z < .5 else .68, .075, .012, seg=1)
        m.soft('chene', x, .53, .54, .12, .035, .84, .012)
        for y in (.22, .37):
            m.soft('chene', x, y, .56, .03, .08, .68, .008, seg=1)
    for z in (.18, .92):
        m.soft('chene', 0, .14, z, 2.56, .1, .05, .012, seg=1)
    m.slab('chene', 0, .22, .55, 2.54, .02, .7, chamfer=0)
    for y in (.36, .5, .63):
        m.soft('chene', 0, y, .945, 2.56, .08, .03, .01, seg=1)
    for x in (-.835, 0, .835):
        m.seat('blanc', x, .245, .5, .815, .17, .7, .055, .025, cells=(1, 1, 1))
        plump(m, 'blanc', x, .4, .81, .79, .38, .16, 12, .06, cells=(2, 2, 1))
    for x, color, z in ((-1.02, 'orange', -8), (.3, 'emeraude', 8), (1.04, 'orange', 10)):
        m.pillow(color, x, .42, .63, .37, .35, .16, turn(x=18, z=z), 4)
    # La table basse.
    for x in (-.4, .4):
        m.soft('graphite', x, 0, -.4, .05, .3, .44, .012, seg=1)
    m.soft('graphite', 0, .08, -.4, .8, .025, .4, .008, seg=1)
    for k in range(5):
        m.slab('chene', 0, .3, -.632 + k * .116, 1.1, .035, .105, chamfer=.006)
    m.lathe('verre', smooth([(.028, 0), (.036, .13)], .004, 1), .22, .335, -.33, n=14)
    m.lathe('orange', smooth([(0, .004), (.026, .004), (.031, .09), (0, .09)], .003, 1), .22, .335, -.33, n=14)
    bowl(m, 'blanc', -.2, .335, -.42, .14, .06)
    fruit(m, ('orange', 'orange', 'orange', 'orange'), -.2, .385, -.42, .036, .06)
    # Le parasol déporté.
    m.lathe('graphite', smooth([(.26, 0), (.26, .05), (.05, .075), (.035, .12), (0, .12)], .01, 1), -1.2, 0, -.45, n=26)
    m.tube('graphite', [(-1.2, .06, -.45), (-1.2, 1.9, -.45), (-1.16, 2.25, -.42), (-1.0, 2.42, -.3), (-.6, 2.455, 0)], .026, 8)
    m.tube('graphite', [(-1.2, 1.55, -.45), (-.9, 2.38, -.225)], .015, 6)
    m.tube('graphite', [(-.6, 2.46, 0), (-.6, 1.98, 0)], .014, 6)
    n = 8
    rim = [(-.6 + math.cos(a), 1.98, math.sin(a)) for a in np.linspace(0, 2 * math.pi, n + 1)[:-1]]
    top = (-.6, 2.4, 0)
    points, faces = [top], []
    def ring_(t, sag):
        out = []
        for k in range(n * 2):
            a = k * math.pi / n
            r = t * (1 if k % 2 == 0 else math.cos(math.pi / n) * (1 - .03 * t))
            out.append((-.6 + r * math.cos(a), 2.4 - .4 * t - .02 * math.sin(math.pi * t) * (k % 2) + sag, r * math.sin(a)))
        return out
    c = n * 2
    for k, t in enumerate((.12, .5, 1.)):
        points += ring_(t, 0)
    points += [(x + (x + .6) * .003, y - .1, z * 1.003) for x, y, z in ring_(1., 0)]
    faces = [(0, 1 + (k + 1) % c, 1 + k) for k in range(c)] + [(1 + i * c + k, 1 + i * c + (k + 1) % c, 1 + (i + 1) * c + (k + 1) % c, 1 + (i + 1) * c + k) for i in range(3) for k in range(c)]
    leaf_sheet(m, 'lin', points, faces, .003)
    for k in range(n):
        a = k * 2 * math.pi / n
        m.tube('chene', [(-.6 + .03 * math.cos(a), 2.375, .03 * math.sin(a)), (-.6 + .97 * math.cos(a), 1.996, .97 * math.sin(a))], .009, 5)


@item
def hammock(m):
    """Hamac à rayures entre deux montants cintrés."""
    m.tube('chene', [(-.93, 1.19, 0), (-.9, .75, 0), (-.8, .3, 0), (-.6, .06, 0), (-.3, .035, 0), (.3, .035, 0), (.6, .06, 0), (.8, .3, 0), (.9, .75, 0), (.93, 1.19, 0)], [.026, .034, .036, .036, .034, .034, .036, .036, .034, .026], 9)
    for x in (-.5, .5):
        m.tube('chene', [(x, .036, -.32), (x, .036, .32)], .032, 8)
    rows, bands = 13, 7
    across = np.linspace(-.3, .3, bands * 2 + 1)
    def at(x, z):
        t = x / .72
        gather = 1 - .32 * t ** 4
        return (x, .4 + .56 * t * t + 1.25 * z * z * (1 - .55 * t * t), z * gather)
    xs = np.linspace(-.72, .72, rows)
    for k in range(bands):
        zs = across[k * 2:k * 2 + 3]
        m.cloth(('orange', 'blanc', 'feuille')[k % 3], [[at(x, z) for z in zs[::-1]] for x in xs], .008)
    for q in (-1, 1):
        m.tube('chene', [at(q * .725, z) for z in (-.31, -.15, 0, .15, .31)], .013, 6)
        ringed = (q * .885, 1.1, 0)
        for z in np.linspace(-.28, .28, 7):
            m.tube('lin', [at(q * .72, z), ringed], .0045, 4)
        m.tube('lin', [ringed, (q * .925, 1.15, 0)], .009, 5)
    for z in (-.3, .3):
        for x in np.linspace(-.6, .6, 13):
            p = np.array(at(x, z))
            m.tube('lin', [p, p - (0, .07, 0)], [.006, .003], 3)


@item
def garden_bench(m):
    """Banc de jardin : lattes de bois, flancs de fonte arrondis."""
    for x in (-.72, .72):
        m.tube('noir', [(x, 0, -.18), (x, .1, -.15), (x, .3, -.17), (x, .42, -.16)], [.026, .02, .02, .024], 8)
        m.tube('noir', [(x, 0, .24), (x, .12, .19), (x, .4, .16), (x, .62, .2), (x, .9, .25)], [.026, .02, .024, .02, .014], 8)
        m.tube('noir', [(x, .41, -.17), (x, .4, .17)], .022, 7)
        m.tube('noir', [(x, .42, -.16), (x, .56, -.18), (x, .64, -.14), (x, .65, 0), (x, .64, .2)], .018, 7)
        hoop(m, 'noir', x, .22, .01, .1, .011, 'x', 18, 5)
        for a, b in (((.22, -.09), (.24, -.16)), ((.22, .11), (.24, .175))):
            m.tube('noir', [(x, *a), (x, *b)], .01, 5)
    m.tube('noir', [(-.72, .2, .175), (.72, .2, .175)], .012, 6)
    for k in range(5):
        m.soft('chene', 0, .43 + (.012 if k == 0 else 0) - .004 * k, -.165 + k * .078, 1.6, .03, .066, .01, seg=1)
    for k in range(4):
        m.soft('chene', 0, .52 + k * .1, .172 + k * .018, 1.6, .08, .026, .01, turn(x=11), seg=1)
    for x in (-.72, .72):
        for k in range(5):
            m.ball('noir', x, .462 - .004 * k + (.012 if k == 0 else 0), -.165 + k * .078, .008, .5, detail=1)


@item
def barbecue(m):
    """Le demi-fût à braiser, ses braises et ses brochettes."""
    n = 13
    def half(r, x):
        return [(x, .72 + r * math.sin(a), r * math.cos(a)) for a in np.linspace(math.pi, 2 * math.pi, n)]
    # La cuve : dehors graphite, dedans aussi, un bord roulé.
    outer, inner = half(.255, -.38) + half(.255, .38), half(.25, -.377) + half(.25, .377)
    m.keep('graphite', outer, [(k, n + k, n + k + 1, k + 1) for k in range(n - 1)] + [tuple(range(n)), tuple(n + k for k in range(n))[::-1]], angle=40)
    m.keep('graphite', inner, [(k, k + 1, n + k + 1, n + k) for k in range(n - 1)] + [tuple(range(n))[::-1], tuple(n + k for k in range(n))], angle=40)
    for x in (-.24, .24):
        m.tube('graphite', [(x, .72 + .258 * math.sin(a), .258 * math.cos(a)) for a in np.linspace(math.pi, 2 * math.pi, n)], .009, 5)
    m.tube('noir', [(-.38, .722, -.25), (.38, .722, -.25), (.38, .722, .25), (-.38, .722, .25)], .01, 6, closed=True)
    # Un dosseret arrondi à chaque bout.
    for x in (-.382, .382):
        arc = [(.25 * math.cos(a), .72 + .25 * math.sin(a)) for a in np.linspace(0, math.pi, 13)]
        c = len(arc)
        pts = [(x + o, y, z) for o in (-.008, .008) for z, y in arc]
        m.keep('noir', pts, [tuple(range(c)), tuple(c + k for k in range(c))[::-1]] + [(k, c + k, c + (k + 1) % c, (k + 1) % c) for k in range(c)], angle=40)
    m.slab('noir', 0, .58, 0, .72, .03, .38, chamfer=0)
    rng = np.random.default_rng(5)
    for k in range(26):
        m.ball('braise' if k % 3 else 'noir', -.32 + .107 * (k % 7) + rng.uniform(-.02, .02), .625, -.15 + .1 * (k // 7) + rng.uniform(-.02, .02), rng.uniform(.03, .045), .7, detail=1)
    for k in range(15):
        m.tube('inox', [(-.35 + k * .05, .735, -.245), (-.35 + k * .05, .735, .245)], .0045, 4)
    # Deux brochettes et deux morceaux de viande.
    for x, z in ((-.2, -.09), (-.2, .0)):
        m.tube('chene', [(x - .15, .757, z), (x + .2, .757, z)], .004, 4)
        for k in range(4):
            m.soft('cognac', x - .09 + k * .062, .742, z, .05, .034, .045, .013, turn(y=k * 25), seg=1)
    for x, z, yaw in ((.2, -.07, 20), (.16, .11, -30)):
        m.soft('cognac', x, .742, z, .15, .034, .1, .016, turn(y=yaw), cells=(3, 1, 2), form=lambda p: (p[0], p[1], p[2] * (1 - 1.6 * p[0])))
    for x in (-.3, .3):
        for z in (-.17, .17):
            q = math.copysign(1, z)
            m.tube('noir', [(x * 1.12, 0, z * 1.25), (x, .56, z)], [.014, .018], 7)
        m.tube('noir', [(x * 1.07, .24, -.2), (x * 1.07, .24, .2)], .01, 5)
    m.tube('noir', [(-.32, .24, 0), (.32, .24, 0)], .01, 5)
    m.soft('chene', .49, .715, 0, .18, .025, .42, .01, seg=1)
    for z in (-.14, .14):
        m.tube('noir', [(.38, .6, z), (.52, .712, z)], .008, 5)


# ---------------------------------------------------------------- Enfants

@item
def baby_crib(m):
    """Lit à barreaux, têtes arrondies et mobile."""
    for x in (-.42, .42):
        for z in (-.3, .3):
            m.tube('blanc', [(x, 0, z), (x, .3, z), (x, .88, z)], [.016, .024, .024], 8)
            m.ball('blanc', x, .895, z, .025, detail=1)
        # La tête de lit, au bord en arche.
        arch = [(-.29, .3), (.29, .3), (.29, .82)] + [(.29 * math.cos(a), .82 + .09 * math.sin(a)) for a in np.linspace(.25, math.pi - .25, 9)] + [(-.29, .82)]
        n = len(arch)
        pts = [(x + o, y, z) for o in (-.011, .011) for z, y in arch]
        m.keep('blanc', pts, [tuple(range(n)), tuple(n + k for k in range(n))[::-1]] + [(k, n + k, n + (k + 1) % n, (k + 1) % n) for k in range(n)], angle=30)
        q = math.copysign(1, x)
        heart = [(0, .5), (.05, .555), (.05, .59), (.028, .606), (0, .585), (-.028, .606), (-.05, .59), (-.05, .555)]
        m.keep('rose', [(x + q * .0118, y, z * q) for z, y in heart], [tuple(range(len(heart)))[::-1]])
    for z in (-.3, .3):
        for y in (.31, .86):
            m.tube('blanc', [(-.42, y, z), (.42, y, z)], .018, 7)
        for k in range(-4, 5):
            m.tube('blanc', [(k * .083, .31, z), (k * .083, .86, z)], .0085, 6)
    m.soft('blanc', 0, .29, 0, .82, .03, .57, .008, seg=1)
    m.soft('lin', 0, .32, 0, .8, .11, .55, .035)
    m.soft('neon', -.13, .36, 0, .5, .095, .565, .03, cells=(3, 1, 2), form=lambda p: (p[0], p[1] + .006 * math.sin(p[0] * 20 + p[2] * 9), p[2]), bottom=False)
    m.soft('blanc', .12, .375, 0, .07, .084, .57, .025, seg=1, bottom=False)
    m.pillow('blanc', .28, .345, 0, .34, .2, .08, turn(y=90) @ turn(x=80))
    # Le mobile : une étoile, une lune, un nuage, un ballon.
    m.tube('blanc', [(.42, .86, .3), (.42, 1.4, .3), (.38, 1.48, .27), (.05, 1.5, 0)], .011, 7)
    m.ball('blanc', .05, 1.495, 0, .017, detail=1)
    for k, color in enumerate(('jaune', 'rose', 'feuille', 'ciel')):
        a = k * math.pi / 2 + .3
        x, z = .05 + .14 * math.cos(a), .14 * math.sin(a)
        m.tube('blanc', [(.05, 1.49, 0), (x, 1.45, z)], .005, 4)
        m.tube('blanc', [(x, 1.45, z), (x, 1.3, z)], .002, 3)
        shape = [[(.045 * (1 if j % 2 == 0 else .45) * math.sin(j * math.pi / 5), .045 * (1 if j % 2 == 0 else .45) * math.cos(j * math.pi / 5)) for j in range(10)][::-1], None, None, None][k]
        if shape:
            board(m, color, [(x + u, 1.27 + v) for u, v in shape], z - .008, z + .008)
        elif k == 1:
            m.ball(color, x, 1.27, z, .032, 1.15)
        else:
            for u, v, r in ((-.024, 0, .022), (.024, 0, .022), (0, .012, .028)):
                m.ball(color, x + u, 1.265 + v, z, r, detail=1)


@item
def car_bed(m):
    """Le lit voiture des petits : capot, ailes, roues et aileron."""
    n = 17
    zs = [-.93, -.9, -.8, -.6, -.4, .0, .4, .6, .8, .93]
    top = [.33, .4, .44, .47, .455, .46, .5, .53, .52, .48]
    wide = [.36, .42, .445, .46, .455, .45, .455, .46, .455, .43]
    section = []
    for z, h, w in zip(zs, top, wide):
        section.append([(-w * .94, .12, z), (-w, .17, z), (-w, h - .05, z), (-w * .95, h, z), (-w * .8, h + .003, z), (w * .8, h + .003, z), (w * .95, h, z), (w, h - .05, z), (w, .17, z), (w * .94, .12, z)])
    c = 10
    m.keep('rouge', [p for row in section for p in row], [(i * c + k, (i + 1) * c + k, (i + 1) * c + (k + 1) % c, i * c + (k + 1) % c) for i in range(len(zs) - 1) for k in range(c)] + [tuple(range(c)), tuple((len(zs) - 1) * c + k for k in range(c))[::-1]], angle=40)
    for x in (-1, 1):
        for z in (-.58, .58):
            c_, y = x * .447, .2
            wheel(m, 'noir', c_, y, z, .2, .052, 24)
            m.lathe('inox', smooth([(.125, 0), (.12, .008), (.1, .004), (.03, .006), (.025, .012), (0, .012)], .003, 1), x * .497, y, z, turn(z=-90 * x), 20)
            for k in range(5):
                a = k * 2 * math.pi / 5
                p = [(.03, -.18), (.03, .18), (.1, .16), (.1, -.16)]
                pts = [(x * .5055, y + r * math.cos(a + d), z + r * math.sin(a + d)) for r, d in p]
                m.keep('noir', pts, [(3, 2, 1, 0) if x > 0 else (0, 1, 2, 3)])
            # L'aile qui borde la roue.
            m.tube('rouge', [(c_ + x * .012, y + .222 * math.sin(a), z + .222 * math.cos(a)) for a in np.linspace(.05, math.pi - .05, 11)], .03, 7)
        m.lathe('lumiere', smooth([(0, 0), (.075, 0), (.07, .014), (0, .02)], .004, 1), x * .27, .335, -.926, turn(x=-82), 18)
        hoop(m, 'inox', x * .27, .335, -.93, .077, .009, 'z', 20, 5)
        m.soft('rouge', x * .33, .47, .9, .05, .17, .09, .016)
        m.slab('blanc', x * .452, .3, 0, .004, .05, .7, chamfer=0)
    m.soft('noir', 0, .2, -.935, .36, .075, .03, .012, seg=1)
    for k in range(3):
        m.soft('inox', 0, .213 + k * .02, -.948, .32, .006, .012, .002, seg=1)
    m.soft('inox', 0, .13, -.93, .8, .04, .05, .015)
    m.soft('rouge', 0, .62, .92, .9, .045, .18, .018, turn(x=6))
    for x in (-.446, .446):
        m.soft('rouge', x, .585, .92, .025, .1, .19, .01, seg=1)
    m.soft('blanc', 0, .4, .1, .75, .12, 1.5, .04, bottom=False)
    m.soft('ciel', 0, .42, -.12, .775, .115, 1.06, .035, cells=(5, 1, 4), form=drape(.115, .387, .53, .006), bottom=False)
    m.soft('blanc', 0, .43, .37, .785, .1, .15, .03, seg=1, bottom=False)
    for k in range(3):
        m.ball('blanc', -.2 + k * .2, .533, -.35 + .2 * (k % 2), .035, .12, detail=2)
    m.pillow('blanc', 0, .4, .64, .54, .34, .14, turn(x=74))


@item
def bunk_bed(m):
    """Lits superposés : deux couchages, barrière et échelle."""
    for x in (-.44, .44):
        for z in (-.94, .94):
            m.soft('chene', x, 0, z, .07, 1.68, .07, .014)
            m.soft('chene', x, 1.67, z, .055, .03, .055, .012, seg=1)
    for y, cover in ((.26, 'feuille'), (1.13, 'ciel')):
        for x in (-.44, .44):
            m.soft('chene', x, y, 0, .04, .15, 1.84, .012, seg=1)
        for z in (-.94, .94):
            m.soft('chene', 0, y, z, .84, .15, .04, .012, seg=1)
            for h in ((.24, .36) if z > 0 else (.24,)):
                m.soft('chene', 0, y + h, z, .84, .075, .03, .01, seg=1)
        m.slab('chene', 0, y + .03, 0, .84, .02, 1.84, chamfer=0)
        m.soft('blanc', 0, y + .06, 0, .81, .15, 1.8, .05, bottom=False)
        m.soft(cover, 0, y + .1, -.26, .835, .13, 1.27, .04, cells=(5, 1, 4), form=drape(.13, .417, .63, .006), bottom=False)
        m.soft('blanc', 0, y + .115, .3, .84, .122, .16, .035, seg=1, bottom=False)
        m.pillow('blanc', 0, y + .08, .69, .56, .36, .15, turn(x=74))
        # Un motif simple sur chaque couette.
        for i in range(2):
            for j in range(3):
                m.ball('blanc', -.18 + i * .36 + .09 * (j % 2), y + .231, -.72 + j * .32, .035, .1, detail=1)
    for x in (-.44, .44):
        for y in (1.38, 1.51):
            m.soft('chene', x, y, .1 if x < 0 else 0, .028, .07, 1.66 if x < 0 else 1.84, .01, seg=1)
        if x < 0:
            m.soft('chene', x, 1.27, -.71, .028, .3, .05, .01, seg=1)
    for x in (-.2, .3):
        m.tube('chene', [(x, 0, -.972), (x, 1.6, -.972)], .021, 8)
        m.ball('chene', x, 1.602, -.972, .021, detail=1)
    for k in range(5):
        m.tube('chene', [(-.2, .24 + k * .27, -.972), (.3, .24 + k * .27, -.972)], .016, 7)


@item
def teddy_bear(m):
    """Le gros nounours, assis, son nœud rouge."""
    before = len(m.parts)
    c = 'cognac'
    m.ball(c, 0, .33, .06, .27, 1.14, detail=3, sz=.95)
    m.ball(c, 0, .82, .02, .215, .95, detail=3, sx=1.08)
    for x in (-1, 1):
        m.ball(c, x * .175, 1.005, .04, .08, detail=2, sz=.6)
        m.tube(c, [(x * .19, .53, .02), (x * .29, .42, -.06), (x * .32, .32, -.13)], [.08, .078, .07], 10)
        m.ball(c, x * .325, .3, -.14, .078, detail=2)
        m.tube(c, [(x * .13, .15, -.02), (x * .2, .13, -.18), (x * .22, .13, -.25)], [.13, .11, .1], 10)
        m.ball(c, x * .225, .15, -.27, .108, 1.25, detail=2, sz=.75)
    m.fuse(c, len(m.parts) - before, .016, 2600, 3)
    m.ball('lin', 0, .35, -.055, .175, 1.15, detail=3, sz=.92)
    m.ball('lin', 0, .775, -.155, .098, .78, detail=3, sz=.95)
    m.ball('noir', 0, .815, -.24, .034, .75, detail=2, sz=.7)
    m.tube('noir', [(0, .79, -.243), (0, .755, -.244)], .005, 5)
    m.tube('noir', [(-.035, .742, -.228), (-.018, .735, -.238), (0, .755, -.243), (.018, .735, -.238), (.035, .742, -.228)], .005, 5)
    for x in (-1, 1):
        m.ball('noir', x * .083, .885, -.163, .024, detail=2)
        m.ball('lin', x * .176, 1.008, .0, .05, detail=2, sz=.35)
        m.ball('lin', x * .227, .155, -.333, .07, 1.2, detail=2, sz=.3)
        # Le nœud papillon.
        m.keep('rouge', [(x * .012, .615, -.19), (x * .012, .59, -.215), (x * .012, .565, -.19), (x * .105, .655, -.18), (x * .11, .59, -.215), (x * .105, .535, -.18), (x * .1, .59, -.15), (x * .012, .59, -.16)],
               [f if x > 0 else f[::-1] for f in ((0, 3, 4, 1), (1, 4, 5, 2), (0, 7, 6, 3), (2, 5, 6, 7), (3, 6, 5, 4))], angle=30)
    m.ball('rouge', 0, .59, -.2, .027, detail=2)


@item
def toy_chest(m):
    """Coffre à jouets ouvert, débordant de jouets."""
    m.soft('ciel', 0, .06, -.115, .84, .35, .035, .012, seg=1)
    m.soft('ciel', 0, .06, .315, .84, .35, .035, .012, seg=1)
    for x in (-.403, .403):
        m.soft('ciel', x, .06, .1, .035, .35, .43, .012, seg=1)
        q = math.copysign(1, x)
        m.tube('jaune', [(x + q * .017, .3, .02), (x + q * .024, .27, .04), (x + q * .024, .27, .16), (x + q * .017, .3, .18)], .009, 6)
    m.slab('ciel', 0, .22, .1, .78, .02, .42, chamfer=0)
    m.soft('ciel', 0, .03, .1, .86, .04, .47, .012, seg=1)
    m.soft('jaune', 0, .405, .325, .86, .43, .03, .012, turn(x=-10) @ np.eye(3), cells=(1, 1, 1))
    star = [(.1 * (1 if j % 2 == 0 else .45) * math.sin(j * math.pi / 5), .1 * (1 if j % 2 == 0 else .45) * math.cos(j * math.pi / 5)) for j in range(10)]
    m.plate('orange', star, -.0162, (0, .62, .325), turn(x=-10))
    # Trois formes sur la façade.
    front = -.1335
    board(m, 'rouge', disc(-.26, .235, .085, n=20), front - .01, front, 40)
    board(m, 'jaune', [(-.085, .16), (.085, .16), (0, .315)], front - .01, front, 40)
    board(m, 'feuille', box2(.185, .16, .15, .15), front - .01, front, 40)
    m.ball('rouge', -.25, .42, .06, .11, detail=3)
    hoop(m, 'jaune', -.25, .42, .06, .1105, .006, n=20, sides=4)
    m.ball('orange', .04, .42, .14, .1, detail=2)
    m.ball('orange', .04, .53, .11, .06, detail=2)
    for x in (-1, 1):
        m.ball('orange', .04 + x * .045, .575, .115, .022, detail=1)
    m.soft('feuille', -.06, .385, -.02, .12, .12, .12, .014, turn(y=30, x=14))
    m.lathe('violet', smooth([(0, 0), (.05, 0), (.06, .05), (.02, .16), (0, .17)], .008, 1), .28, .4, .04, turn(z=-24, x=-10), 16)
    m.soft('jaune', .19, .39, -.03, .1, .07, .07, .012, turn(y=-20), seg=1)
    m.ball('violet', .3, .4, .2, .07, detail=2)


@item
def kids_table(m):
    """Table ronde et deux petites chaises au dossier découpé."""
    m.lathe('feuille', smooth([(0, .438), (.3, .438), (.33, .452), (.33, .47), (.315, .48), (0, .48)], .006, 1), 0, 0, .02, n=34)
    for k in range(3):
        a = k * 2.094 + .4
        m.tube('jaune', [(.275 * math.cos(a), 0, .02 + .275 * math.sin(a)), (.2 * math.cos(a), .44, .02 + .2 * math.sin(a))], [.017, .027], 9)
    for x, color, ears in ((-.34, 'rouge', True), (.34, 'ciel', False)):
        q = math.copysign(1, x)
        m.soft(color, x, .235, -.14, .23, .035, .25, .015)
        feet(m, 'blanc', (x - .08, x + .08), (-.22, -.06), .24, .011, .016, 0)
        # Le dossier : un lapin à gauche, une couronne à droite.
        if ears:
            outline = [(-.11, .27), (.11, .27), (.115, .4)] + [(.075 + .03 * math.cos(a), .44 + .055 * math.sin(a)) for a in np.linspace(0, math.pi, 7)] + [(0, .405)] + [(-.075 + .03 * math.cos(a), .44 + .055 * math.sin(a)) for a in np.linspace(0, math.pi, 7)] + [(-.115, .4)]
        else:
            outline = [(-.11, .27), (.11, .27), (.12, .42), (.115, .495), (.06, .43), (0, .5), (-.06, .43), (-.115, .495), (-.12, .42)]
        n = len(outline)
        pts = [(x + q * (.1 + o) + q * .1 * (y - .27), y, -.14 + z) for o in (0, .022) for z, y in outline]
        faces = [tuple(range(n)), tuple(n + k for k in range(n))[::-1]] + [(k, n + k, n + (k + 1) % n, (k + 1) % n) for k in range(n)]
        m.keep(color, pts, faces if q > 0 else [f[::-1] for f in faces], angle=30)
    m.soft('blanc', -.03, .4803, .0, .22, .002, .3, .0009, turn(y=12), seg=1)
    rot = turn(y=12)
    for color, pts in (('jaune', disc(.05, .09, .03, n=12)), ('rouge', [(-.07, -.1), (.03, -.1), (.03, -.02), (-.07, -.02)]), ('feuille', [(-.085, -.02), (.045, -.02), (-.02, .045)])):
        inlay(m, color, [tuple((rot @ np.array((a, 0, b)))[[0, 2]] + (-.03, 0)) for a, b in pts], .4832)
    for k, color in enumerate(('rouge', 'ciel', 'jaune')):
        a, b = np.array((.15 + k * .028, .487, -.05 + .02 * k)), np.array((.19 + k * .028, .487, .08 + .01 * k))
        m.tube(color, [a, b], .0065, 6)
        m.tube(color, [b, b + (b - a) * .13], [.0065, .001], 6)


@item
def bookcase_house(m):
    """La bibliothèque en forme de maison : livres, toit et cheminée."""
    for x in (-.4, .4):
        m.soft('blanc', x, 0, .2, .03, 1.06, .3, .008, seg=1)
    m.slab('blanc', 0, 0, .338, .79, 1.06, .012, chamfer=0)
    for y in (.03, .37, .71, 1.04):
        m.soft('blanc', 0, y, .2, .79, .025, .3, .006, seg=1)
    m.soft('blanc', 0, 0, .075, .78, .035, .02, .006, seg=1)
    # Le pignon, sa lucarne et le toit.
    board(m, 'blanc', [(-.4, 1.06), (.4, 1.06), (0, 1.455)], .32, .345)
    board(m, 'violet', disc(0, 1.2, .085, n=20), .3, .322, 40)
    board(m, 'jaune', disc(0, 1.2, .062, n=20), .296, .302, 40)
    m.slab('violet', 0, 1.14, .293, .012, .12, .006, chamfer=0)
    m.slab('violet', 0, 1.194, .293, .12, .012, .006, chamfer=0)
    for q in (-1, 1):
        m.soft('rose', q * .223, 1.227, .2, .63, .036, .34, .01, turn(z=-q * 44.6), seg=1)
        for k in range(4):
            t = -.24 + k * .15
            p = turn(z=-q * 44.6) @ np.array((t * q, .02, 0)) + (q * .223, 1.245, 0)
            m.soft('rose', p[0], p[1] - .006, .2, .02, .012, .335, .004, turn(z=-q * 44.6), seg=1)
    colors = ['rouge', 'ciel', 'jaune', 'feuille', 'violet', 'orange']
    for k, (y, left, wide) in enumerate(((.057, -.37, .5), (.397, -.2, .56), (.737, -.37, .46))):
        books(m, colors[k:] + colors[:k], left, y, .17, wide, (.17, .25), .19, 12 + k)
    m.ball('orange', .27, .127, .15, .07, detail=3)
    m.lathe('neon', smooth([(0, 0), (.06, 0), (.07, .05), (.03, .1), (.04, .13), (0, .15)], .01, 1), -.29, .397, .15, n=16)
    m.ball('rose', .24, .79, .15, .055, detail=2)
    m.ball('rose', .24, .87, .14, .04, detail=2)
    for x in (-1, 1):
        m.ball('rose', .24 + x * .028, .905, .145, .015, detail=1)
    m.soft('neon', 0, 1.066, .16, .13, .09, .1, .012, turn(y=15), seg=1)
    m.soft('rouge', -.17, 1.066, .17, .09, .09, .09, .012, turn(y=-12), seg=1)


# ---------------------------------------------------------------- Linge

def porthole(m, y, z, r=.19, ring='chrome', turned=0.):
    """Hublot : cerclage, verre bombé et linge qui tourne derrière."""
    rot = turn(x=-90)
    m.lathe(ring, smooth([(r + .04, 0), (r + .036, .024), (r + .012, .034), (r - .004, .026), (r - .008, .008)], .005, 1), 0, y, z, rot, 32)
    m.lathe('ecran', smooth([(r, .008), (r * .82, .012), (r * .5, .024), (0, .028)], .01, 1), 0, y, z, rot, 28)
    lift = lambda d: .0135 + .0145 * max(0, 1 - (d / (r * .78)) ** 2)
    for k, (color, a, out, size) in enumerate((('orange', .5, .42, .3), ('ciel', 2.5, .4, .33), ('blanc', 4.5, .42, .3))):
        a += turned
        cx, cy = r * out * math.cos(a), r * out * math.sin(a)
        ring_ = [(cx + r * size * (1 + .22 * math.sin(3 * t + k)) * math.cos(t), cy + r * size * .72 * (1 + .22 * math.cos(2 * t + k)) * math.sin(t)) for t in np.linspace(0, 2 * math.pi, 15)[:-1]]
        pts = [(cx, y + cy, z - lift(math.hypot(cx, cy)) - .002)] + [(u, y + v, z - lift(math.hypot(u, v)) - .002) for u, v in ring_]
        n = len(ring_)
        m.keep(color, pts, [(0, 1 + (i + 1) % n, 1 + i) for i in range(n)], angle=80)
    m.soft(ring, r + .012, y - .035, z - .042, .024, .07, .018, .007, seg=1)


def knob(m, color, x, y, z, r=.035, deep=.028, rot=None):
    m.lathe(color, smooth([(r, 0), (r * .92, deep * .8), (r * .8, deep), (0, deep)], .003, 1), x, y, z, turn(x=-90) if rot is None else rot, 18)


@item
def twin_washer(m):
    """Semi-automatique à deux cuves : lavage à gauche, essorage à droite."""
    m.soft('blanc', 0, .06, .07, .84, .77, .48, .045)
    m.soft('gris', 0, .04, .07, .78, .05, .42, .012, seg=1)
    # Les nervures du plastique.
    for k in range(4):
        m.soft('blanc', 0, .2 + k * .045, -.17, .7, .016, .02, .007, seg=1)
    m.soft('gris', 0, .77, -.17, .82, .012, .012, .004, seg=1)
    # Les deux couvercles, une poignée creusée chacun.
    for x, w in ((-.175, .43), (.225, .33)):
        m.soft('ciel', x, .825, .0, w, .03, .34, .013)
        m.soft('ciel', x, .848, -.12, w * .4, .018, .05, .008, seg=1)
    m.lathe('blanc', smooth([(.13, 0), (.12, .006), (0, .007)], .002, 1), .225, .852, .05, n=24)
    m.lathe('gris', [(.06, 0), (0, .001)], .225, .8595, .05, n=20)
    tilt = turn(x=16)
    m.soft('ciel', 0, .81, .25, .84, .16, .1, .035, tilt)
    centre = np.array((0, .89, .25))
    for k, x in enumerate((-.27, -.02, .23)):
        p = tilt @ np.array((x, .005, -.05)) + centre
        m.lathe('gris', [(.05, .0), (.049, .002), (0, .002)], *p, tilt @ turn(x=-90), 20)
        knob(m, 'blanc', *p, .034, .03, tilt @ turn(x=-90))
        q = tilt @ np.array((x, .008, -.0808)) + centre
        m.slab('gris', *q, .005, .02, .001, tilt, 0)
    # Le tuyau de vidange, accroché au flanc avant.
    m.tube('gris', [(.36, .66, -.165), (.375, .55, -.165), (.375, .15, -.165), (.33, .075, -.165), (.2, .06, -.165)], .014, 7)


@item
def top_washer(m):
    """Machine à chargement par le dessus, couvercle vitré."""
    m.soft('gris', 0, .06, .08, .6, .86, .58, .04)
    m.soft('graphite', 0, .04, .08, .54, .04, .52, .01, seg=1)
    for x in (-.2, .2):
        m.soft('gris', x, .14, -.21, .012, .66, .012, .005, seg=1)
    m.soft('gris', 0, .3, -.21, .3, .3, .012, .005, seg=1)
    m.soft('noir', 0, .91, .01, .54, .035, .41, .014)
    m.lathe('verre', smooth([(.17, 0), (.165, .008), (0, .012)], .003, 1), 0, .945, .02, n=30)
    m.lathe('graphite', [(.185, 0), (.183, .003), (.168, .003)], 0, .9445, .02, n=30)
    m.soft('graphite', 0, .945, -.17, .16, .014, .035, .006, seg=1)
    tilt = turn(x=30)
    m.soft('graphite', 0, .9, .3, .58, .12, .11, .03, tilt)
    centre = np.array((0, .96, .3))
    m.plate('noir', box2(-.26, -.035, .52, .07), -.0555, centre, tilt)
    m.plate('neon', box2(.04, -.02, .14, .04), -.0565, centre, tilt)
    for k in range(4):
        m.plate('blanc', disc(-.22 + k * .055, 0, .015, n=12), -.0565, centre, tilt)
    knob(m, 'gris', *(tilt @ np.array((.222, 0, -.055)) + centre), .024, .016, tilt @ turn(x=-90))


@item
def front_washer(m):
    """Machine à hublot, une pile de serviettes et sa lessive dessus."""
    m.soft('gris', 0, .03, .1, .58, .03, .5, .008, seg=1)
    m.soft('blanc', 0, .05, .1, .62, .82, .56, .022)
    porthole(m, .42, -.18)
    m.soft('gris', 0, .735, -.178, .6, .11, .014, .006, seg=1)
    m.soft('blanc', -.19, .75, -.187, .19, .08, .012, .006, seg=1)
    m.soft('gris', -.19, .755, -.195, .1, .014, .008, .003, seg=1)
    knob(m, 'chrome', .01, .79, -.185, .036, .03)
    panel(m, 'neon', .18, .81, .13, .035, -.1862, .006)
    for k in range(4):
        m.lathe('blanc', smooth([(.01, 0), (.009, .004), (0, .005)], .001, 1), .13 + k * .035, .765, -.185, turn(x=-90), 10)
    m.soft('gris', .22, .09, -.181, .11, .08, .008, .003, seg=1)
    for k, (color, w) in enumerate((('ciel', .27), ('blanc', .26), ('orange', .27), ('ciel', .25))):
        m.soft(color, -.12, .868 + k * .042, .12, w, .044, .2, .02, turn(y=(-3, 4, -2, 3)[k]), bottom=False)
    m.soft('ciel', .16, .868, .12, .13, .16, .08, .03)
    m.lathe('orange', smooth([(.03, 0), (.028, .045), (0, .048)], .005, 1), .14, 1.025, .12, n=14)
    m.tube('ciel', [(.18, 1.02, .12), (.2, 1.045, .12), (.225, 1.03, .12), (.223, .96, .12)], .01, 6)
    m.soft('blanc', .16, .91, .078, .09, .07, .006, .002, seg=1)


@item
def washer_dryer(m):
    """Lavante-séchante en colonne : hublots et bandeau noir au milieu."""
    m.soft('noir', 0, .03, .1, .6, .03, .52, .008, seg=1)
    m.soft('graphite', 0, .05, .1, .64, .79, .58, .022)
    m.soft('graphite', 0, .97, .1, .64, .79, .58, .022)
    # Le tableau de commande, commun aux deux.
    m.soft('noir', 0, .838, .1, .63, .134, .575, .012, seg=1)
    panel(m, 'neon', 0, .905, .17, .055, -.189, .008)
    for x in (-.2, .2):
        knob(m, 'chrome', x, .905, -.187, .038, .032)
        for k in range(3):
            m.lathe('blanc', [(.005, 0), (0, .001)], x - .075 if x > 0 else x + .075, .885 + k * .02, -.1885, turn(x=-90), 8)
    porthole(m, .46, -.19, .2)
    porthole(m, 1.33, -.19, .2, turned=1.4)
    for y in (.1, 1.68):
        m.soft('graphite', 0, y, -.191, .5, .05, .008, .003, seg=1)
    m.soft('chrome', -.2, 1.655, -.193, .1, .014, .006, .002, seg=1)


@item
def laundry_basket(m):
    """Panier à linge tressé, deux anses, du linge en vrac."""
    n = 28
    tall, count = .5, 13
    radius = lambda t: .165 + .045 * t
    m.lathe('osier', [(0, .02), (.165, .02), (.206, tall), (.196, tall), (.19, .36), (0, .36)], n=n)
    for k in range(count):
        t = (k + .5) / count
        m.tube('osier' if k % 4 != 2 else 'chene', [((radius(t) + .0055 * (-1) ** (i + k)) * math.cos(a), .02 + (tall - .02) * t, (radius(t) + .0055 * (-1) ** (i + k)) * math.sin(a)) for i, a in enumerate(np.linspace(0, 2 * math.pi, 29)[:-1])], .0175, 4, closed=True, angle=60)
    hoop(m, 'chene', 0, .012, 0, .168, .014, n=28)
    hoop(m, 'chene', 0, tall, 0, .208, .016, n=28)
    for q in (-1, 1):
        m.tube('chene', [(-.055, tall, q * .206), (-.05, .55, q * .205), (0, .572, q * .2), (.05, .55, q * .205), (.055, tall, q * .206)], .011, 6)
    lump = lambda s: (lambda p: (p[0] + .014 * math.sin(p[2] * 40 + s), p[1] * (1 - 14 * (p[0] ** 2 + p[2] ** 2)) + .016 * math.sin(p[0] * 38 + s) * math.cos(p[2] * 30), p[2] + .012 * math.sin(p[0] * 36 + s)))
    m.soft('blanc', -.05, .4, .03, .26, .15, .25, .06, turn(y=20, z=6), cells=(5, 1, 5), form=lump(0), bottom=False)
    m.soft('ciel', .065, .39, -.045, .22, .15, .22, .055, turn(y=-30, z=-8), cells=(5, 1, 5), form=lump(2), bottom=False)
    # Une manche qui pend par-dessus le bord.
    m.cloth('ciel', [[(.02 + w * .07, y, z) for w in (1, 0, -1)] for y, z in ((.49, -.12), (.525, -.19), (.518, -.225), (.45, -.236), (.36, -.224), (.3, -.218))][::-1], .012)


@item
def ironing_board(m):
    """Table à repasser au nez arrondi, son fer posé."""
    outline = [(.42, -.13), (.42, .13), (.39, .16), (-.1, .16), (-.28, .135), (-.4, .085), (-.462, .04), (-.48, 0), (-.462, -.04), (-.4, -.085), (-.28, -.135), (-.1, -.16), (.39, -.16)]
    plank(m, 'ciel', outline, .838, .87, .012)
    for x in (-.24, -.05, .14):
        half = .13 if x < -.2 else .152
        inlay(m, 'jaune', box2(x - .014, -half, .028, 2 * half), .8708)
    m.tube('gris', [(x * .96, .832, z * .93) for x, z in outline], .008, 5, closed=True)
    for z in (-1, 1):
        m.tube('gris', [(-.3, .01, z * .13), (-.02, .43, z * .09), (.27, .835, z * .07)], .011, 7)
        m.tube('gris', [(.3, .01, z * .13), (.0, .43, z * .065), (-.27, .835, z * .05)], .011, 7)
    m.tube('gris', [(-.01, .43, -.1), (-.01, .43, .1)], .009, 6)
    for x in (-.3, .3):
        m.tube('gris', [(x, .01, -.155), (x, .01, .155)], .013, 7)
        for z in (-.15, .15):
            m.lathe('jaune', [(0, -.012), (.017, -.012), (.018, 0), (.017, .012), (0, .012)], x, .01, z * .97, turn(x=90), 10)
    # Le fer : semelle pointue, corps rouge, poignée en arche.
    sole = [(.33, -.05), (.33, .05), (.25, .056), (.17, .035), (.13, 0), (.17, -.035), (.25, -.056)]
    plank(m, 'inox', sole, .871, .884)
    middle = np.array((.26, 0))
    n = len(sole)
    rings = [(.884, .95), (.905, .93), (.93, .74), (.936, .6)]
    m.keep('rouge', [(middle[0] + (x - middle[0]) * k, y, z * k) for y, k in rings for x, z in sole], [(i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n) for i in range(3) for k in range(n)] + [tuple(3 * n + k for k in range(n))[::-1]], angle=40)
    m.tube('rouge', [(.315, .915, 0), (.322, .955, 0), (.29, .972, 0), (.21, .968, 0), (.19, .945, 0), (.2, .925, 0)], .0115, 7)
    m.lathe('jaune', smooth([(.018, 0), (.016, .008), (0, .009)], .002, 1), .255, .934, 0, n=12)


if __name__ == '__main__':
    for name in [n for n in sys.argv[1:] if n != '-v'] or ALL:
        workshop = meubles.Workshop()
        ALL[name](workshop)
        workshop.save(name)
