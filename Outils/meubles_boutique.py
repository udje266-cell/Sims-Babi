"""Modélise les gammes courantes de la boutique : un .glb par article, dans Resources/Modeles.

Usage : python3 meubles_boutique.py [id ...]
Même repère et mêmes outils que meubles_luxe.py. « tv » remplace le modèle d'origine de la télé de base.
"""
import math
import sys

import numpy as np

from meubles_luxe import Model, turn

ALL = {}

# Accrochés au mur : le nu du mur est à 6 cm du bord de la case.
ON_WALL = {'art_abstract', 'art_lagoon', 'art_portrait', 'art_triptych', 'art_wax', 'ac_big', 'ac_inverter', 'ac_one', 'basket_wall', 'curtains', 'framed_jersey', 'mask_trio', 'neon_sign', 'painting', 'spice_shelf',
           'wall_clock', 'wall_mask', 'wall_mirror', 'wall_shelf', 'water_heater', 'whiteboard', 'wood_panel'}


def item(function):
    ALL[function.__name__] = function
    return function


def legs(m, color, w, d, h, r=.02, z=0, x=0, low=0):
    for a in (-1, 1):
        for b in (-1, 1):
            m.rod(color, (x + a * w / 2, low, z + b * d / 2), (x + a * w / 2, h, z + b * d / 2), r)


def disc(m, color, x, y, z, r, n=18, rot=None, depth=.004):
    """Un rond face au joueur."""
    m.lathe(color, [(r, 0), (r, depth), (0, depth)], x, y, z, turn(x=-90) if rot is None else rot, n)


def handle(m, x, y, z, h, color='inox'):
    m.rod(color, (x, y, z), (x, y + h, z), .012, 6)


# ---------------------------------------------------------------- Télés et son

def picture(m, x, y, z, w, h, kind):
    """L'image d'un écran : un match, un clip, un soir ou les nouvelles."""
    t = .003
    if kind == 'match':
        m.box('pelouse', x, y, z, w, h, t)
        m.box('nuit', x, y + h * .78, z - t, w, h * .22, t)
        for k in (-.3, 0, .3):
            m.box('blanc', x + k * w, y, z - t, w * .008, h * .78, t)
        disc(m, 'blanc', x, y + h * .39, z - t, h * .14, 20)
        disc(m, 'pelouse', x, y + h * .39, z - t * 2.5, h * .125, 20)
        for a, b, color in ((-.38, .5, 'orange'), (-.18, .2, 'orange'), (-.08, .55, 'orange'), (.12, .3, 'orange'), (.2, .6, 'blanc'), (.36, .35, 'blanc'), (.05, .1, 'blanc')):
            m.box(color, x + a * w, y + b * h, z - t * 3, w * .022, h * .1, t)
        m.box('noir', x - w * .32, y + h * .88, z - t * 3, w * .26, h * .08, t)
    elif kind == 'clip':
        for k, color in enumerate(('violet', 'rose', 'orange', 'jaune', 'neon')):
            m.box(color, x + (k - 2) * w / 5, y, z, w / 5, h, t)
        for k, tall in enumerate((.35, .55, .7, .5, .3)):
            m.box('noir', x + (k - 2) * w * .13, y, z - t * 2, w * .07, h * tall, t)
            disc(m, 'noir', x + (k - 2) * w * .13, y + h * tall + w * .03, z - t, w * .032, 12)
    elif kind == 'infos':
        m.box('ciel', x, y, z, w, h, t)
        m.box('nuit', x + w * .22, y + h * .3, z - t, w * .46, h * .55, t)
        m.box('marron', x - w * .25, y + h * .42, z - t, w * .11, h * .24, t)
        m.box('blanc', x - w * .25, y + h * .12, z - t, w * .26, h * .3, t)
        m.box('rouge', x, y, z - t * 2, w, h * .16, t)
        m.box('blanc', x + w * .04, y + h * .06, z - t * 3, w * .8, h * .04, t)
    else:
        for low, high, color in ((0, .3, 'lagune'), (.3, .5, 'soir'), (.5, 1, 'ciel')):
            m.box(color, x, y + h * low, z, w, h * (high - low), t)
        disc(m, 'lumiere', x + w * .18, y + h * .5, z - t, h * .13)
        for k in range(8):
            m.box('tour', x - w * .45 + k * w * .115, y + h * .28, z - t * 3, w * .08, h * (.12 + .17 * ((k * 7) % 5) / 4), t)


def screen(m, inches, y, z, kind, x=0.):
    """Un téléviseur à sa vraie taille : la diagonale en pouces, en 16/9."""
    w = inches * .0254 * .8716
    h = w * 9 / 16
    m.soft('noir', x, y, z, w + .03, h + .035, .045, .01)
    picture(m, x, y + .02, z - .026, w, h, kind)
    return w, h


def television(inches, kind, wood='noyer'):
    def build(m):
        # La télé de base, 43 pouces, garde son grand meuble de deux cases.
        wide = inches >= 50 or inches == 43
        base = 1.76 if wide else .86
        if inches < 40:
            m.soft(wood, 0, .5, .14, base, .04, .46, .012)
            legs(m, 'noir', base - .1, .34, .5, .016, .14)
            m.soft(wood, 0, .2, .14, base - .08, .03, .4, .01)
            m.box('noir', .12, .23, .12, .32, .06, .24)
        else:
            m.soft(wood, 0, .1, .16, base, .34, .44, .02)
            for x in (-base * .25, base * .25):
                m.box('blanc' if wood == 'chene' else 'graphite', x, .13, -.067, base * .47, .27, .01)
                m.box('laiton' if inches > 60 else 'inox', x, .37, -.075, .12, .012, .012)
            legs(m, 'noir', base - .16, .32, .1, .018, .16)
        top = .54 if inches < 40 else .44
        w, _ = screen(m, inches, top + .07, .18, kind)
        for x in (-w * .3, w * .3):
            m.box('noir', x, top, .16, .03, .09, .16)
        if inches >= 65:
            m.soft('graphite', 0, top, .02, w * .55, .055, .08, .02)
    return build


for size, kind, wood in ((24, 'infos', 'chene'), (32, 'match', 'chene'), (40, 'clip', 'noyer'), (50, 'match', 'chene'), (55, 'soir', 'noyer'), (58, 'infos', 'noyer'), (65, 'match', 'noyer'), (75, 'clip', 'noyer'), (85, 'soir', 'noyer')):
    ALL[f'tv_{size}'] = television(size, kind, wood)

ALL['tv'] = television(43, 'soir', 'chene')


@item
def speaker(m):
    """Enceinte sans fil, sur sa sellette."""
    m.soft('chene', 0, .46, 0, .5, .04, .4, .012)
    legs(m, 'noir', .4, .3, .46, .014)
    m.soft('noir', 0, .52, 0, .42, .3, .24, .06)
    for x in (-.11, .11):
        m.lathe('orange', [(.085, 0), (.08, .012)], x, .67, -.12, turn(x=-90), 20)
        m.lathe('graphite', [(.08, .01), (.03, -.004), (0, .008)], x, .67, -.12, turn(x=-90), 20)
    m.rod('orange', (-.18, .82, 0), (-.18, .92, 0), .012)
    m.rod('orange', (.18, .82, 0), (.18, .92, 0), .012)
    m.rod('orange', (-.18, .92, 0), (.18, .92, 0), .012)


@item
def home_cinema(m):
    m.soft('noyer', 0, .08, .14, 1.1, .34, .42, .02)
    legs(m, 'noir', .96, .3, .08, .016, .14)
    m.box('graphite', 0, .12, -.075, 1.02, .25, .01)
    m.soft('noir', 0, .42, .02, 1.1, .08, .12, .03)
    m.soft('graphite', -.25, .42, .22, .4, .07, .24, .01)
    m.box('neon', -.25, .445, .097, .12, .02, .004)
    m.soft('noir', .3, .42, .22, .34, .34, .3, .03)
    m.lathe('graphite', [(.12, 0), (.05, -.02), (0, -.01)], .3, .59, .065, turn(x=-90), 20)
    for x in (-.82, .82):
        m.lathe('noir', [(.13, 0), (.13, .02), (.02, .03), (.02, .9), (0, .9)], x, z=.12)
        m.soft('noir', x, .9, .12, .13, .3, .13, .03)
        for y in (.98, 1.1):
            disc(m, 'graphite', x, y, .052, .045)


@item
def game_console(m):
    m.soft('blanc', 0, .1, .16, .86, .34, .44, .02)
    m.box('graphite', 0, .13, -.067, .8, .27, .01)
    legs(m, 'noir', .72, .32, .1, .016, .16)
    screen(m, 32, .52, .2, 'clip')
    m.box('noir', 0, .44, .2, .3, .09, .12)
    m.soft('blanc', -.3, .44, 0, .09, .26, .2, .03)
    m.box('neon', -.3, .5, -.104, .012, .14, .004)
    for x in (.08, .3):
        m.soft('noir' if x > .2 else 'blanc', x, .44, -.02, .16, .035, .09, .016)
        for k in (-1, 1):
            m.lathe('graphite', [(.014, 0), (.014, .02), (0, .02)], x + k * .035, .47, -.02, n=8)


@item
def projector(m):
    """Vidéoprojecteur et sa toile."""
    m.rod('graphite', (-.8, 2.05, .4), (.8, 2.05, .4), .035)
    m.box('blanc', 0, .92, .4, 1.6, 1.12, .012)
    m.box('noir', 0, .88, .4, 1.62, .05, .02)
    picture(m, 0, .98, .388, 1.5, .98, 'soir')
    for x in (-.7, .7):
        m.rod('graphite', (x, 0, .42), (x, 2.05, .42), .016)
        m.box('graphite', x, 0, .3, .04, .03, .4)
    m.soft('chene', 0, .38, -.22, .44, .03, .36, .01)
    legs(m, 'noir', .34, .26, .38, .012, -.22)
    m.soft('blanc', 0, .42, -.22, .3, .12, .24, .03)
    m.lathe('ecran', [(.05, 0), (.045, .03), (0, .02)], .06, .48, -.1, turn(x=90), 16)


# ---------------------------------------------------------------- Ordinateurs

def notebook(m, x, y, z, w=.36, color='graphite', keys='noir', kind='soir'):
    m.soft(color, x, y, z, w, .018, w * .68, .006)
    m.box(keys, x, y + .018, z + w * .06, w * .86, .003, w * .32)
    rot = turn(x=14)
    m.soft(color, x, y + .015, z + w * .4, w, w * .66, .014, .006, rot)
    # L'image, dans le plan de l'écran penché.
    for a, b, c, d, tint in ((0, .5, .92, .86, 'ciel'), (-.2, .62, .4, .3, 'blanc'), (.22, .4, .34, .5, 'nuit'), (-.2, .3, .4, .08, 'orange')) if kind != 'jeu' else ((0, .5, .92, .86, 'violet'), (0, .3, .92, .3, 'noir'), (.1, .5, .3, .4, 'neon'), (-.25, .6, .14, .14, 'orange')):
        p = rot @ np.array([a * w, (b - .5) * w * .66, -.009 - (0 if (a, b) == (0, .5) else .003)])
        m.soft(tint, x + p[0], y + .015 + w * .33 + p[1] - d * w * .33, z + w * .4 + p[2], c * w, d * w * .66, .003, .001, rot)


def chair(m, z, color, back=.42, x=0, base='graphite'):
    """Un siège de bureau, tourné vers la table (+Z)."""
    for k in range(5):
        a = k * 2 * math.pi / 5
        m.rod(base, (x, .09, z), (x + .24 * math.cos(a), .05, z + .24 * math.sin(a)), .018, 6)
        m.ball('noir', x + .24 * math.cos(a), .03, z + .24 * math.sin(a), .03, n=8)
    m.rod(base, (x, .08, z), (x, .4, z), .025)
    m.soft(color, x, .4, z, .46, .09, .44, .04)
    m.rod(base, (x, .42, z - .2), (x, .6, z - .24), .02)
    m.soft(color, x, .54, z - .22, .42, back, .07, .035, turn(x=-6))


@item
def laptop(m):
    """Un portable tout simple, sur une petite table."""
    m.soft('chene', 0, .7, .16, .86, .035, .5, .01)
    legs(m, 'blanc', .76, .4, .7, .018, .16)
    notebook(m, 0, .735, .12)
    m.soft('noir', .3, .735, .08, .05, .025, .08, .012)
    m.soft('ciel', 0, .42, -.26, .4, .04, .38, .015)
    legs(m, 'blanc', .32, .3, .42, .014, -.26)
    m.soft('ciel', 0, .6, -.45, .4, .24, .03, .012)
    legs(m, 'blanc', .32, 0, .7, .012, -.45)


@item
def laptop_pro(m):
    m.soft('noyer', 0, .7, .16, .94, .04, .5, .012)
    for x in (-.42, .42):
        m.box('noir', x, 0, .16, .03, .7, .44)
    m.box('inox', -.1, .74, .14, .3, .06, .2)
    notebook(m, -.1, .8, .12, .38, 'inox')
    m.soft('blanc', -.1, .74, -.02, .3, .014, .1, .005)
    m.soft('blanc', .16, .74, -.02, .05, .022, .08, .011)
    m.lathe('laiton', [(.06, 0), (.06, .015), (.01, .02), (.01, .3), (0, .3)], .34, .74, .28)
    m.lathe('laiton', [(.09, 0), (.04, .08), (0, .08)], .34, 1.02, .28)
    m.lathe('blanc', [(0, 0), (.03, 0), (.035, .08), (.028, .08)], .33, .74, .02, n=12)
    chair(m, -.2, 'cognac')


@item
def all_in_one(m):
    m.soft('blanc', 0, .7, .16, 1.1, .035, .52, .01)
    for x in (-.5, .5):
        m.box('chene', x, 0, .16, .035, .7, .46)
    m.box('inox', 0, .735, .24, .22, .012, .18)
    m.rod('inox', (0, .74, .28), (0, .95, .28), .02)
    m.soft('blanc', 0, .84, .25, .62, .42, .035, .012)
    picture(m, 0, .92, .229, .57, .32, 'soir')
    m.soft('blanc', 0, .735, .03, .38, .016, .13, .006)
    m.soft('blanc', .27, .735, .03, .06, .024, .1, .012)
    m.soft('ciel', -.44, .735, .22, .12, .18, .16, .01)
    chair(m, -.3, 'jean')


@item
def gamer_laptop(m):
    m.soft('noir', 0, .7, .16, .94, .04, .5, .012)
    m.box('violet', 0, .706, -.093, .9, .012, .004)
    for x in (-.4, .4):
        m.rod('noir', (x, 0, -.02), (x, .7, .16), .025)
        m.rod('noir', (x, 0, .36), (x, .7, .16), .025)
    notebook(m, -.06, .74, .12, .44, 'noir', 'violet', 'jeu')
    m.soft('noir', .3, .74, .06, .065, .03, .1, .015)
    m.box('neon', .3, .768, .08, .012, .004, .04)
    chair(m, -.2, 'violet', .6)
    m.box('noir', 0, .62, -.375, .12, .5, .004, turn(x=-6))


@item
def gamer_set(m):
    """Le set complet : tour, trois écrans, siège et lumières."""
    m.soft('noir', 0, .7, .14, 1.94, .045, .62, .012)
    m.box('neon', 0, .708, -.172, 1.9, .014, .004)
    for x in (-.88, .88):
        m.box('graphite', x, 0, .14, .05, .7, .5)
    m.box('violet', 0, .4, .43, 1.7, .012, .01)
    for x, angle in ((-.66, -24), (0, 0), (.66, 24)):
        rot = turn(y=angle)
        z = .3 if x == 0 else .2
        m.soft('noir', x, .92, z, .64, .4, .035, .01, rot)
        for a, b, c, d, tint in ((0, .02, .6, .36, 'violet'), (0, .02, .6, .13, 'noir'), (.08, .1, .2, .16, 'neon'), (-.16, .24, .1, .1, 'orange')):
            p = rot @ np.array([a, 0, -.02 - (.002 if d < .3 else 0) - (.002 if d == .1 else 0)])
            m.box(tint, x + p[0], .92 + b, z + p[2], c, d, .002, rot)
        m.rod('graphite', (x, .74, z + .06), (x, 1., z + .04), .018)
        m.lathe('graphite', [(.12, 0), (.12, .012), (0, .012)], x, .745, z + .06)
    m.soft('noir', 0, .745, -.02, .44, .025, .15, .008)
    for k, tint in enumerate(('violet', 'rose', 'orange', 'jaune', 'neon')):
        m.box(tint, -.16 + k * .08, .77, -.02, .07, .004, .11)
    m.soft('noir', .34, .745, -.02, .065, .03, .1, .015)
    m.soft('noir', .82, .745, .16, .2, .46, .44, .012)
    m.box('verre', .717, .775, .16, .004, .4, .38)
    for y in (.82, .96, 1.1):
        m.lathe('neon', [(.055, 0), (.055, .006), (.04, .006)], .82, y, -.064, turn(x=-90), 18)
    m.rod('graphite', (-.86, .745, .1), (-.86, 1.02, .1), .012)
    m.lathe('violet', [(.09, -.02), (.1, 0), (.09, .02)], -.86, 1.02, .1, turn(x=90), 18)
    chair(m, -.34, 'noir', .74)
    m.box('neon', 0, .6, -.61, .26, .5, .01, turn(x=-6))
    for x in (-.25, .25):
        m.soft('noir', x, .6, -.32, .06, .04, .26, .015)


@item
def creator_set(m):
    """Deux écrans pour travailler, et l'imprimante."""
    m.soft('chene', 0, .7, .14, 1.94, .04, .62, .012)
    for x in (-.86, .86):
        m.box('blanc', x, .02, .14, .06, .68, .08)
        m.box('blanc', x, 0, .14, .08, .025, .56)
    m.soft('blanc', -.6, .1, .2, .4, .56, .44, .015)
    for y in (.14, .33, .5):
        m.box('inox', -.6, y + .1, -.026, .12, .012, .012)
    m.soft('graphite', 0, .94, .28, .84, .4, .035, .01)
    picture(m, 0, .965, .259, .79, .345, 'soir')
    m.rod('graphite', (0, .74, .32), (0, 1.1, .32), .02)
    m.lathe('graphite', [(.14, 0), (.14, .012), (0, .012)], 0, .74, .3)
    m.soft('graphite', .56, .86, .24, .3, .5, .03, .01, turn(y=18))
    m.box('blanc', .555, .88, .221, .27, .46, .002, turn(y=18))
    for k in range(6):
        m.box('ciel', .553, 1.27 - k * .06, .2175, .2 - .05 * (k % 3), .02, .002, turn(y=18))
    m.rod('graphite', (.56, .74, .28), (.56, .9, .27), .018)
    m.lathe('graphite', [(.1, 0), (.1, .012), (0, .012)], .56, .74, .28)
    m.soft('blanc', -.68, .74, .18, .42, .16, .34, .02)
    m.box('graphite', -.68, .79, .005, .3, .03, .01)
    m.box('blanc', -.68, .76, -.06, .24, .006, .14)
    m.soft('graphite', 0, .74, 0, .4, .018, .13, .006)
    m.soft('graphite', .29, .74, 0, .06, .024, .1, .012)
    chair(m, -.34, 'emeraude', .6)


# ---------------------------------------------------------------- Fauteuils et canapés

@item
def plastic_chair(m):
    """La chaise en plastique de toutes les cours."""
    for x in (-.2, .2):
        m.rod('ciel', (x * 1.15, 0, -.2), (x, .43, -.16), .022)
        m.rod('ciel', (x * 1.15, 0, .24), (x, .43, .16), .022)
        m.rod('ciel', (x * 1.08, .64, -.17), (x * 1.08, .64, .2), .022)
        m.rod('ciel', (x * 1.05, .43, -.17), (x * 1.08, .64, -.17), .02)
    m.soft('ciel', 0, .42, 0, .46, .035, .44, .015)
    m.rod('ciel', (-.22, .84, .27), (.22, .84, .27), .024)
    for k in range(-2, 3):
        m.rod('ciel', (k * .08, .44, .2), (k * .085, .84, .27), .018 if abs(k) < 2 else .024)


@item
def pouf(m):
    m.lathe('orange', [(.22, 0), (.36, .08), (.38, .2), (.34, .33), (.2, .4), (0, .41)], n=22)
    for k in range(8):
        a = k * math.pi / 4
        previous = None
        for r, h in ((.365, .08), (.386, .2), (.346, .33), (.2, .405), (.02, .417)):
            p = (r * math.cos(a), h, r * math.sin(a))
            if previous:
                m.rod('laiton', previous, p, .006, 5)
            previous = p
    m.lathe('laiton', [(.03, 0), (0, .02)], y=.41)


@item
def armchair(m):
    for x in (-.3, .3):
        for z in (-.26, .3):
            m.rod('chene', (x * 1.05, 0, z), (x, .16, z), .022)
    m.soft('jean', 0, .15, .02, .78, .18, .7, .05)
    m.soft('jean', 0, .31, -.04, .52, .13, .56, .05)
    m.soft('jean', 0, .3, .3, .76, .56, .16, .07, turn(x=8))
    for x in (-.35, .35):
        m.soft('jean', x, .2, 0, .13, .4, .66, .055)
    m.soft('jaune', 0, .44, .16, .34, .32, .11, .05, turn(x=14))


@item
def rattan_chair(m):
    m.lathe('osier', [(.26, 0), (.18, .16), (.2, .3), (.36, .38)], n=16)
    for y, r in ((.03, .255), (.16, .185), (.34, .3)):
        m.lathe('chene', [(r, y - .012), (r + .014, y), (r, y + .012)], n=18)
    m.soft('blanc', 0, .38, -.02, .6, .1, .58, .05)
    # Le grand dossier rond, en rayons.
    for k in range(13):
        a = math.radians(-20 + k * 220 / 12)
        m.rod('osier', (.16 * math.cos(a), .46, .24), (.44 * math.cos(a), .84 + .44 * math.sin(a), .34), .012, 6)
    for r in (.3, .44):
        points = [(r * math.cos(math.radians(a)), .46 + .38 * r / .44 + r * math.sin(math.radians(a)), .24 + .1 * r / .44) for a in range(-20, 201, 20)]
        for a, b in zip(points, points[1:]):
            m.rod('chene', a, b, .02 if r > .4 else .012, 6)
    for x in (-.35, .35):
        m.rod('chene', (x, .5, -.2), (x, .62, .28), .02)
        m.rod('chene', (x, .36, -.2), (x, .5, -.2), .02)


@item
def recliner(m):
    """Fauteuil relax, le repose-pieds sorti."""
    m.soft('marron', 0, .06, .1, .8, .26, .7, .05)
    m.soft('marron', 0, .3, .02, .54, .16, .56, .06)
    m.soft('marron', 0, .38, .36, .6, .66, .18, .08, turn(x=16))
    m.soft('marron', 0, .82, .4, .46, .2, .16, .07, turn(x=16))
    for x in (-.36, .36):
        m.soft('marron', x, .16, .06, .16, .46, .7, .07)
    m.soft('marron', 0, .26, -.36, .5, .12, .24, .05)
    m.box('graphite', 0, .16, -.3, .3, .1, .06)
    m.soft('noir', .37, .61, -.12, .07, .03, .16, .012)


def couch(m, color, w, z=.08, depth=.8, seats=2, wood='chene', pillows=('jaune', 'nuit')):
    for x in (-w / 2 + .1, w / 2 - .1):
        for b in (-1, 1):
            m.rod(wood, (x, 0, z + b * depth * .38), (x, .13, z + b * depth * .38), .024)
    m.soft(color, 0, .12, z, w, .18, depth, .05)
    inner = w - .32
    for k in range(seats):
        x = -inner / 2 + inner * (k + .5) / seats
        m.soft(color, x, .28, z - .06, inner / seats - .01, .16, depth * .78, .055)
        m.soft(color, x, .4, z + depth * .3, inner / seats - .01, .4, .17, .07, turn(x=9))
    m.soft(color, 0, .25, z + depth * .43, w, .42, .16, .06)
    for x in (-w / 2 + .08, w / 2 - .08):
        m.soft(color, x, .18, z, .17, .4, depth * .94, .065)
    for k, tint in enumerate(pillows):
        side = -1 if k % 2 == 0 else 1
        m.soft(tint, side * (inner / 2 - .2 - .1 * (k // 2)), .44, z + .13, .34, .32, .11, .05, turn(x=16, z=side * -10))


@item
def sofa_bed(m):
    couch(m, 'gris', 1.9, seats=2, pillows=('orange', 'orange'))
    m.box('noir', 0, .27, -.325, 1.5, .012, .006)
    m.soft('lin', -.35, .445, -.12, .7, .025, .42, .01)


@item
def sofa_three(m):
    couch(m, 'emeraude', 2.6, seats=3, wood='laiton', pillows=('jaune', 'lin', 'lin'))


@item
def corner_sofa(m):
    """Salon d'angle en tissu : trois places et un retour à droite."""
    for x, z in ((-1.35, .85), (1.35, .85), (-1.35, .1), (1.35, -.8), (.6, -.8)):
        m.rod('noir', (x, 0, z), (x, .1, z), .025)
    m.soft('lin', 0, .09, .5, 2.86, .2, .88, .05)
    m.soft('lin', .97, .09, -.4, .92, .2, 1., .05)
    for x in (-.9, 0, .92):
        m.soft('lin', x, .26, .4, .92, .17, .72, .06)
        m.soft('lin', x, .4, .72, .9, .38, .18, .08, turn(x=10))
    m.soft('lin', .9, .26, -.42, .74, .17, .86, .06)
    m.soft('lin', 1.34, .22, -.05, .18, .42, 1.76, .06)
    m.soft('lin', 0, .24, .86, 2.86, .44, .18, .07)
    m.soft('lin', -1.36, .2, .44, .17, .36, .84, .06)
    for x, z, tint, angle in ((-1.08, .52, 'brique', 12), (-.72, .56, 'marron', -8), (.3, .56, 'brique', 8), (1.12, -.6, 'marron', 0)):
        m.soft(tint, x, .43, z, .38, .36, .12, .055, turn(x=16, y=0 if z > 0 else 70, z=angle))


# ---------------------------------------------------------------- Chambre

def pillow(m, x, y, z, w=.5, color='blanc'):
    m.soft(color, x, y, z, w, .12, .32, .055)


@item
def sleeping_mat(m):
    """La natte."""
    m.box('osier', 0, 0, 0, .86, .012, 1.8)
    for k in range(9):
        m.box('rouge' if k % 2 else 'nuit', 0, .012, -.8 + k * .2, .86, .002, .035)
    m.soft('lin', 0, .012, .7, .5, .09, .26, .04)


@item
def floor_mattress(m):
    m.soft('ciel', 0, 0, 0, .92, .18, 1.9, .05)
    for z in (-.6, -.2, .2, .6):
        m.box('blanc', 0, .181, z, .8, .002, .012)
    pillow(m, 0, .18, .7)
    m.soft('jaune', 0, .17, -.42, .94, .035, .9, .015)


@item
def metal_bed(m):
    for x in (-.86, .86):
        for z, h in ((-.94, .62), (.94, 1.05)):
            m.rod('noir', (x, 0, z), (x, h, z), .025)
            m.ball('laiton', x, h + .02, z, .035, n=8)
    for z, h in ((-.94, .6), (.94, 1.03)):
        for y in (.32, h):
            m.rod('noir', (-.86, y, z), (.86, y, z), .018)
        for k in range(-3, 4):
            m.rod('noir', (k * .22, .32, z), (k * .22, h, z), .01, 6)
    for x in (-.86, .86):
        m.rod('noir', (x, .32, -.94), (x, .32, .94), .02)
    m.soft('blanc', 0, .32, 0, 1.66, .2, 1.84, .05)
    m.soft('rose', 0, .5, -.24, 1.7, .05, 1.36, .022)
    for x in (-.42, .42):
        pillow(m, x, .5, .68, .6)


@item
def bunk_bed(m):
    for x in (-.44, .44):
        for z in (-.94, .94):
            m.box('chene', x, 0, z, .07, 1.7, .07)
    for y, cover in ((.28, 'feuille'), (1.15, 'ciel')):
        for x in (-.44, .44):
            m.box('chene', x, y, 0, .05, .12, 1.84)
        for z in (-.94, .94):
            m.box('chene', 0, y, z, .84, .12, .05)
        m.soft('blanc', 0, y + .06, 0, .82, .14, 1.8, .04)
        m.soft(cover, 0, y + .18, -.26, .84, .04, 1.28, .018)
        pillow(m, 0, y + .19, .7, .5)
    for x in (-.44, .44):
        m.box('chene', x, 1.48, .2, .04, .08, 1.5)
    for y in (.55, .85):
        m.rod('chene', (-.2, y, -.97), (.3, y, -.97), .02)
    for x in (-.2, .3):
        m.rod('chene', (x, 0, -.97), (x, 1.62, -.97), .024)


@item
def drawer_bed(m):
    """Lit double en bois, à tiroirs."""
    m.soft('acajou', 0, .04, -.02, 1.86, .3, 1.9, .02)
    for x in (-.45, .45):
        m.box('noyer', x, .08, -.975, .84, .2, .012)
        m.box('laiton', x, .19, -.985, .18, .014, .014)
    m.soft('acajou', 0, 0, .93, 1.92, 1.1, .1, .025)
    for x in (-.46, .46):
        m.soft('lin', x, .5, .87, .84, .5, .05, .03)
    m.soft('blanc', 0, .33, -.04, 1.7, .2, 1.8, .05)
    m.soft('nuit', 0, .51, -.28, 1.74, .05, 1.34, .022)
    m.soft('jaune', 0, .555, -.6, 1.75, .02, .4, .01)
    for x in (-.42, .42):
        pillow(m, x, .51, .66, .62)
        pillow(m, x, .55, .46, .4, 'jaune')


@item
def baby_crib(m):
    for x in (-.42, .42):
        for z in (-.3, .3):
            m.rod('blanc', (x, 0, z), (x, .92, z), .025)
    for z in (-.3, .3):
        for y in (.32, .88):
            m.rod('blanc', (-.42, y, z), (.42, y, z), .02)
        for k in range(-4, 5):
            m.rod('blanc', (k * .085, .32, z), (k * .085, .88, z), .009, 6)
    for x in (-.42, .42):
        m.box('blanc', x, .32, 0, .025, .56, .58)
    m.soft('lin', 0, .34, 0, .8, .1, .56, .03)
    m.soft('neon', -.12, .43, 0, .5, .04, .54, .018)
    pillow(m, .28, .43, 0, .2)
    m.rod('blanc', (.42, .9, .3), (.42, 1.5, .3), .012)
    m.rod('blanc', (.42, 1.5, .3), (.05, 1.5, 0), .012)
    for k, color in enumerate(('jaune', 'rose', 'feuille', 'ciel')):
        a = k * math.pi / 2
        x, z = .05 + .13 * math.cos(a), .13 * math.sin(a)
        m.rod('blanc', (.05, 1.5, 0), (x, 1.46, z), .006, 5)
        m.rod('blanc', (x, 1.46, z), (x, 1.32, z), .004, 5)
        m.ball(color, x, 1.29, z, .035, n=8)


@item
def dresser(m):
    m.soft('chene', 0, .08, .16, .92, .86, .46, .015)
    legs(m, 'noyer', .8, .34, .08, .02, .16)
    for k in range(4):
        m.box('blanc', 0, .12 + k * .2, -.077, .84, .18, .012)
        for x in (-.2, .2):
            m.lathe('laiton', [(.018, 0), (.014, .02), (0, .02)], x, .21 + k * .2, -.082, turn(x=-90), 10)
    m.box('noyer', -.24, .94, .26, .22, .28, .02, turn(x=8))
    m.box('ciel', -.24, .965, .246, .17, .23, .004, turn(x=8))
    m.lathe('orange', [(0, 0), (.05, 0), (.07, .08), (.03, .18), (.035, .2)], .26, .94, .16, n=14)
    for k in range(5):
        m.leaf('feuille', (.26, 1.12, .16), k * 1.26, .16, .05, .2, .08)


@item
def nightstand(m):
    m.soft('noyer', 0, .16, .12, .5, .36, .42, .015)
    legs(m, 'laiton', .38, .3, .16, .014, .12)
    for y in (.19, .35):
        m.box('chene', 0, y, -.097, .44, .14, .01)
        m.box('laiton', 0, y + .065, -.105, .1, .012, .012)
    m.lathe('blanc', [(.07, 0), (.08, .06), (.03, .14), (.012, .16), (.012, .24)], -.08, .52, .18, n=16)
    m.lathe('lumiere', [(.14, .22), (.09, .42), (0, .42)], -.08, .52, .18, n=18)
    m.box('rouge', .13, .52, .06, .14, .03, .19, turn(y=12))


def closet(m, w, color, doors, tall=1.95):
    m.soft(color, 0, .05, .16, w, tall, .58, .012)
    m.box('noir', 0, 0, .16, w - .06, .06, .5)
    for k, tint in enumerate(doors):
        x = -w / 2 + w * (k + .5) / len(doors)
        m.box(tint, x, .1, -.136, w / len(doors) - .02, tall - .1, .014)
        if tint == 'miroir':
            for a in (-.22, -.12):
                m.box('blanc', x + a, .5, -.145, .02, .9, .002, turn(z=-14))
        handle(m, x + (w / len(doors) / 2 - .06) * (1 if k % 2 == 0 else -1), .85, -.165, .24, 'laiton')


@item
def wardrobe(m):
    closet(m, 1.7, 'chene', ('chene', 'miroir', 'chene'))
    for x in (-.57, .57):
        for y in (.2, 1.12):
            m.box('osier', x, y, -.146, .42, .8, .006)


@item
def sliding_wardrobe(m):
    closet(m, 1.92, 'graphite', ('blanc', 'miroir'), 2.1)
    for y in (.72, 1.42):
        m.box('noyer', -.48, y, -.146, .93, .06, .006)
    m.box('inox', 0, .07, -.15, 1.9, .03, .03)
    m.box('inox', 0, 2.09, -.15, 1.9, .03, .03)


# ---------------------------------------------------------------- Ventilateurs et climatiseurs

def fan_head(m, x, y, z, r, cage='graphite', blade='ciel', rot=None):
    """La grille ronde et ses trois pales, face au joueur."""
    rot = turn(x=-90) if rot is None else rot
    for k, (radius, depth) in enumerate(((r, 0), (r * .98, .05), (r * .7, .075), (r * .4, .085))):
        m.lathe(cage, [(radius - .008, depth - .006), (radius + .006, depth), (radius - .008, depth + .006)], x, y, z, rot, 26)
    for k in range(12):
        a = k * math.pi / 6
        p = [rot @ np.array(v) for v in ((.03 * math.cos(a), .088, .03 * math.sin(a)), (r * .7 * math.cos(a), .075, r * .7 * math.sin(a)), (r * math.cos(a), .02, r * math.sin(a)))]
        for a1, b1 in zip(p, p[1:]):
            m.rod(cage, np.array((x, y, z)) + a1, np.array((x, y, z)) + b1, .003, 4)
    for k in range(3):
        a = k * 2 * math.pi / 3 + .4
        c, s = math.cos(a), math.sin(a)
        quad = [(.03 * c - .03 * s, .02, .03 * s + .03 * c), (r * .86 * c - r * .34 * s, .035, r * .86 * s + r * .34 * c), (r * .86 * c + r * .24 * s, .005, r * .86 * s - r * .24 * c), (.03 * c + .03 * s, .01, .03 * s - .03 * c)]
        m.flat(blade, [quad[0], quad[1], quad[2], quad[0], quad[2], quad[3], quad[0], quad[2], quad[1], quad[0], quad[3], quad[2]], (x, y, z), rot)
    m.lathe(cage, [(.045, -.06), (.05, .02), (.03, .095), (0, .1)], x, y, z, rot, 14)


@item
def table_fan(m):
    m.soft('chene', 0, .44, .05, .5, .035, .42, .012)
    legs(m, 'chene', .4, .32, .44, .018, .05)
    m.lathe('blanc', [(.13, 0), (.12, .03), (.03, .05), (.025, .16), (0, .16)], 0, .475, .1)
    fan_head(m, 0, .8, .08, .2, 'blanc', 'ciel')


@item
def charge_fan(m):
    """Rechargeable : il tourne encore pendant le délestage… et il éclaire."""
    m.soft('jaune', 0, 0, .05, .36, .26, .22, .05)
    m.box('noir', 0, .05, -.063, .24, .14, .006)
    for x in (-.07, 0, .07):
        m.box('lumiere', x, .07, -.068, .045, .1, .004)
    m.rod('noir', (0, .25, .08), (0, .82, .08), .02)
    fan_head(m, 0, 1.02, .05, .22, 'noir', 'jaune')
    m.rod('noir', (-.1, .26, .05), (-.1, .33, .05), .012)
    m.rod('noir', (.1, .26, .05), (.1, .33, .05), .012)
    m.rod('noir', (-.1, .33, .05), (.1, .33, .05), .014)


@item
def tower_fan(m):
    m.lathe('noir', [(.17, 0), (.17, .025), (.06, .05), (.05, .08)], n=22)
    m.soft('blanc', 0, .08, 0, .22, 1.02, .22, .08)
    m.box('graphite', 0, .2, -.107, .12, .74, .01)
    for k in range(18):
        m.box('blanc', 0, .215 + k * .04, -.114, .12, .01, .006)
    m.box('neon', 0, 1., -.108, .06, .035, .01)


@item
def mist_fan(m):
    """Brumisateur : un ventilateur et son réservoir d'eau."""
    m.soft('graphite', 0, .05, .02, .44, .42, .36, .04)
    m.box('eau', 0, .12, -.163, .3, .24, .008)
    for x in (-.16, .16):
        for z in (-.12, .16):
            m.ball('noir', x, .03, z, .032, n=8)
    m.rod('graphite', (0, .46, .06), (0, 1.02, .06), .025)
    fan_head(m, 0, 1.25, .04, .26, 'graphite', 'inox')
    rng = np.random.default_rng(3)
    for _ in range(16):
        a, r = rng.uniform(0, 6.28), rng.uniform(.03, .24)
        m.ball('mousse', r * math.cos(a), 1.25 + r * math.sin(a), -.1 - rng.uniform(0, .22), rng.uniform(.008, .018), n=6)


@item
def ceiling_fan(m):
    """Plafonnier : il pend à 2,4 m."""
    m.lathe('noyer', [(.07, 2.5), (.07, 2.46), (.02, 2.44), (.02, 2.32), (.1, 2.3), (.12, 2.24), (.1, 2.18), (0, 2.18)][::-1], n=18)
    m.lathe('lumiere', [(0, 2.08), (.07, 2.1), (.1, 2.18)], n=18)
    for k in range(4):
        rot = turn(y=k * 90)
        for a, b, w, color in ((.1, .24, .04, 'laiton'), (.22, .74, .14, 'noyer')):
            p = rot @ np.array([(a + b) / 2, 0, 0])
            m.soft(color, p[0], 2.225, p[2], b - a, .014, w, .006, rot @ turn(x=7))


def split(m, w, color, line, tag):
    """Unité murale, dos au mur, à 1,95 m."""
    m.soft(color, 0, 1.95, .34, w, .3, .22, .05)
    m.box(line, 0, 2.02, .228, w * .84, .008, .006)
    m.box('graphite', 0, 1.948, .27, w * .86, .012, .1)
    m.box('blanc', 0, 1.94, .235, w * .84, .012, .05, turn(x=30))
    m.box(tag, w * .33, 2.13, .226, .07, .03, .006)


@item
def ac_one(m):
    split(m, .76, 'blanc', 'gris', 'feuille')


@item
def ac_inverter(m):
    split(m, .86, 'blanc', 'neon', 'neon')
    m.box('inox', 0, 2.2, .226, .7, .012, .006)


@item
def ac_big(m):
    split(m, .98, 'graphite', 'laiton', 'neon')
    m.box('laiton', 0, 2.2, .226, .86, .01, .006)


@item
def portable_ac(m):
    m.soft('blanc', 0, .07, .02, .46, .76, .38, .06)
    for x in (-.17, .17):
        for z in (-.1, .14):
            m.ball('noir', x, .04, z, .04, n=8)
    m.box('graphite', 0, .62, -.168, .34, .12, .012)
    for k in range(4):
        m.box('blanc', 0, .635 + k * .027, -.178, .32, .008, .012)
    m.box('noir', 0, .81, -.02, .2, .03, .12)
    m.box('neon', 0, .842, -.02, .07, .003, .04)
    points = [(0, .55, .22), (0, .7, .34), (.02, .95, .4), (.02, 1.3, .42)]
    for a, b in zip(points, points[1:]):
        for t in np.linspace(0, 1, 7)[:-1]:
            p = np.array(a) * (1 - t) + np.array(b) * t
            q = p + (np.array(b) - np.array(a)) / 6 * .7
            m.rod('gris', p, q, .062, 10)


@item
def column_ac(m):
    m.soft('blanc', 0, 0, .1, .54, 1.8, .4, .03)
    m.box('graphite', 0, 1.36, -.104, .44, .26, .01)
    for k in range(7):
        m.box('blanc', 0, 1.38 + k * .034, -.112, .43, .01, .014)
    m.box('noir', 0, 1.2, -.104, .2, .08, .01)
    m.box('neon', 0, 1.225, -.111, .1, .03, .004)
    for k in range(9):
        m.box('gris', 0, .12 + k * .07, -.104, .42, .018, .01)


# ---------------------------------------------------------------- Cuisine

@item
def charcoal_stove(m):
    """Le fourneau à charbon et sa marmite."""
    m.lathe('brique', [(.18, 0), (.12, .1), (.14, .16), (.27, .3), (.28, .34), (.22, .34), (.18, .26), (0, .26)], n=18)
    rng = np.random.default_rng(2)
    for _ in range(14):
        a, r = rng.uniform(0, 6.28), rng.uniform(0, .17)
        m.ball('braise' if rng.random() < .5 else 'noir', r * math.cos(a), .3, r * math.sin(a), .035, n=6)
    for k in range(3):
        a = k * 2 * math.pi / 3
        m.rod('noir', (.25 * math.cos(a), .32, .25 * math.sin(a)), (.17 * math.cos(a), .41, .17 * math.sin(a)), .014)
    m.lathe('inox', [(0, .4), (.16, .4), (.23, .47), (.24, .6), (.25, .62), (.21, .62), (.2, .58), (0, .58)], n=22)
    m.lathe('orange', [(0, .59), (.2, .59)][::-1], n=20)
    for x in (-.26, .26):
        m.rod('inox', (x, .56, -.05), (x, .56, .05), .012)


@item
def gas_burner(m):
    """Réchaud deux feux, sur une table."""
    m.soft('blanc', 0, .62, .08, .84, .035, .5, .01)
    legs(m, 'graphite', .74, .4, .62, .018, .08)
    m.soft('inox', 0, .655, .08, .66, .08, .36, .015)
    for x in (-.17, .17):
        m.lathe('noir', [(.11, 0), (.11, .02), (.05, .025), (.045, .035), (0, .035)], x, .735, .1)
        for k in range(4):
            m.box('noir', x + .08 * math.cos(k * 1.57), .75, .1 + .08 * math.sin(k * 1.57), .06 if k % 2 == 0 else .012, .02, .012 if k % 2 == 0 else .06)
        m.lathe('noir', [(.024, 0), (.02, .025), (0, .025)], x, .69, -.1, turn(x=-90), 12)
    m.lathe('rouge', [(0, .77), (.1, .77), (.12, .84), (.125, .92), (.1, .92)], .17, 0, .1)
    # La bouteille de gaz, dessous.
    m.lathe('ciel', [(0, .02), (.13, .02), (.15, .08), (.15, .34), (.1, .42), (.04, .44), (.04, .5), (0, .5)], -.2, 0, .1)


@item
def five_burner(m):
    m.soft('inox', 0, .06, .1, .88, .82, .58, .012)
    m.box('noir', 0, 0, .1, .8, .06, .5)
    m.box('noir', 0, .16, -.198, .76, .44, .012)
    m.box('graphite', 0, .22, -.207, .6, .28, .006)
    m.rod('inox', (-.32, .64, -.24), (.32, .64, -.24), .014)
    for x in np.linspace(-.32, .32, 6):
        m.lathe('noir', [(.028, 0), (.024, .03), (0, .03)], x, .77, -.19, turn(x=-90), 12)
    m.box('noir', 0, .88, .1, .84, .012, .54)
    for x, z, r in ((-.27, -.04, .07), (.27, -.04, .06), (-.27, .24, .06), (.27, .24, .07), (0, .1, .1)):
        m.lathe('graphite', [(r, 0), (r, .015), (r * .5, .022), (0, .022)], x, .892, z)
        for a in (0, 90):
            m.box('noir', x, .912, z, r * 2.6, .012, .014, turn(y=a))
    m.box('verre', 0, .89, .385, .86, .4, .012)


@item
def microwave(m):
    m.soft('chene', 0, .1, .14, .8, .76, .46, .015)
    legs(m, 'noir', .7, .36, .1, .018, .14)
    for x in (-.195, .195):
        m.box('blanc', x, .13, -.097, .37, .7, .012)
        handle(m, x * .25, .42, -.115, .14)
    m.soft('noir', 0, .86, .12, .54, .31, .38, .015)
    m.box('graphite', -.07, .9, -.075, .34, .23, .008)
    m.box('neon', .19, 1.08, -.075, .09, .03, .006)
    for k in range(3):
        for j in range(2):
            m.box('gris', .17 + j * .04, .92 + k * .045, -.075, .026, .026, .006)


def cold(m, w, tall, color, doors, d=.6, handles='inox'):
    m.soft(color, 0, .04, .12, w, tall, d, .025)
    m.box('noir', 0, 0, .12, w * .9, .05, d * .85)
    front = .12 - d / 2
    for low, high, side in doors:
        m.box('gris', 0, high - .004, front - .002, w * .98, .012, .008)
        handle(m, side * (w / 2 - .06), low + (high - low) * .3, front - .03, (high - low) * .4, handles)
        for k in (.3, .7):
            y = low + (high - low) * k
            m.rod(handles, (side * (w / 2 - .06), y, front - .03), (side * (w / 2 - .06), y, front), .008, 5)


@item
def mini_fridge(m):
    cold(m, .5, .82, 'blanc', ((.06, .86, 1),), .5)
    m.lathe('verre', [(0, 0), (.04, 0), (.045, .2), (.02, .25), (.02, .3)], -.1, .86, .1, n=12)
    m.box('rouge', .1, .86, .1, .12, .09, .12)


@item
def combi_fridge(m):
    cold(m, .66, 1.8, 'inox', ((.06, .68, -1), (.7, 1.84, -1)))
    m.box('noir', .12, 1.3, -.186, .14, .2, .008)
    m.box('neon', .12, 1.43, -.192, .07, .03, .004)
    m.box('jaune', -.02, 1.6, -.186, .07, .07, .004)


@item
def side_fridge(m):
    """Frigo à deux portes, entrée de gamme américaine."""
    m.soft('graphite', 0, .04, .1, .92, 1.76, .64, .02)
    m.box('noir', 0, 0, .1, .84, .05, .56)
    m.box('noir', 0, .06, -.224, .01, 1.72, .008)
    for x in (-.05, .05):
        handle(m, x, .7, -.255, .7)
    m.box('noir', -.24, 1.05, -.226, .2, .34, .01)
    m.box('neon', -.24, 1.31, -.233, .1, .03, .004)


@item
def freezer(m):
    """Congélateur coffre."""
    m.soft('blanc', 0, .06, .06, .94, .78, .62, .03)
    m.soft('blanc', 0, .84, .06, .96, .07, .64, .025)
    m.box('gris', 0, .835, .06, .95, .01, .63)
    m.box('noir', 0, 0, .06, .86, .07, .54)
    m.box('inox', 0, .84, -.27, .2, .03, .03)
    for k in range(5):
        m.box('gris', .28, .14 + k * .03, -.254, .22, .01, .006)
    m.box('feuille', -.36, .2, -.254, .025, .025, .006)


@item
def kitchen_cabinet(m):
    """Meuble bas, évier et placards hauts."""
    m.soft('blanc', 0, .08, .16, 1.84, .76, .56, .012)
    m.box('noir', 0, 0, .18, 1.76, .08, .48)
    m.soft('graphite', 0, .84, .15, 1.88, .045, .6, .01)
    for k in range(4):
        x = -.69 + k * .46
        m.box('chene', x, .12, -.126, .44, .68, .014)
        handle(m, x + (.16 if k % 2 == 0 else -.16), .58, -.145, .14)
        m.box('chene', x, 1.45, .13, .44, .56, .014)
        handle(m, x + (.16 if k % 2 == 0 else -.16), 1.5, .11, .14)
    m.soft('blanc', 0, 1.43, .3, 1.84, .6, .33, .012)
    m.box('inox', .45, .884, .13, .56, .006, .4)
    m.box('gris', .45, .886, .13, .46, .006, .3)
    m.rod('inox', (.45, .88, .36), (.45, 1.14, .36), .014)
    m.rod('inox', (.45, 1.14, .36), (.45, 1.12, .18), .014)
    m.box('chene', -.35, .885, .1, .36, .02, .24)
    for k, color in enumerate(('rouge', 'rouge', 'feuille', 'jaune')):
        m.ball(color, -.46 + k * .07, .935, .1, .034, n=8)


@item
def dishwasher(m):
    m.soft('inox', 0, .06, .12, .6, .8, .6, .015)
    m.box('noir', 0, 0, .14, .54, .06, .5)
    m.soft('graphite', 0, .85, .12, .64, .035, .64, .01)
    m.box('noir', 0, .76, -.186, .56, .08, .01)
    m.box('neon', .16, .785, -.193, .09, .03, .004)
    m.rod('inox', (-.24, .72, -.22), (.24, .72, -.22), .014)
    for k in range(3):
        m.lathe('blanc', [(0, 0), (.08, 0), (.11, .02)], -.08, .885 + k * .016, .1)
    m.lathe('verre', [(.03, 0), (.036, .11)], .16, .885, .1, n=12)


@item
def water_cooler(m):
    m.soft('blanc', 0, .02, .06, .34, .96, .34, .03)
    m.box('graphite', 0, .62, -.113, .24, .22, .01)
    for x, color in ((-.06, 'rouge'), (.06, 'ciel')):
        m.box(color, x, .77, -.135, .035, .04, .05)
    m.box('gris', 0, .62, -.14, .24, .02, .06)
    m.lathe('eau', [(.05, .98), (.13, 1.06), (.14, 1.1), (.14, 1.36), (.12, 1.4), (0, 1.4)], 0, 0, .06, n=20)
    for y in (1.16, 1.26):
        m.lathe('ciel', [(.14, y), (.146, y + .012), (.14, y + .024)], 0, 0, .06, n=20)


# ---------------------------------------------------------------- Lavage

@item
def twin_washer(m):
    """Semi-automatique, à deux cuves."""
    m.soft('blanc', 0, .04, .08, .84, .8, .46, .04)
    m.soft('ciel', -.18, .84, .02, .42, .03, .34, .012)
    m.soft('ciel', .24, .84, .02, .28, .03, .34, .012)
    m.soft('ciel', 0, .84, .26, .82, .14, .1, .03)
    for x in (-.25, 0, .25):
        m.lathe('blanc', [(.035, 0), (.03, .025), (0, .025)], x, .91, .21, turn(x=-90), 14)
    m.box('gris', 0, .3, -.152, .7, .01, .006)
    m.rod('gris', (.38, .1, -.16), (.38, .6, -.16), .02)


@item
def top_washer(m):
    m.soft('gris', 0, .04, .08, .6, .88, .58, .04)
    m.soft('noir', 0, .92, .02, .52, .025, .42, .01)
    m.box('verre', 0, .946, .02, .4, .004, .3)
    m.soft('graphite', 0, .92, .3, .58, .1, .12, .03)
    m.box('neon', .1, .97, .238, .12, .03, .004)
    for x in (-.2, -.12, -.04):
        disc(m, 'blanc', x, .985, .24, .018, 10)


def porthole(m, y, z, r=.19):
    m.lathe('chrome', [(r + .035, 0), (r + .03, .03), (r, .035), (r, .01)], 0, y, z, turn(x=-90), 26)
    m.lathe('ecran', [(r, .012), (r * .6, .03), (0, .036)], 0, y, z, turn(x=-90), 26)
    for a, color in ((.3, 'orange'), (2.2, 'ciel'), (4.4, 'blanc')):
        disc(m, color, r * .5 * math.cos(a), y + r * .5 * math.sin(a), z - .032, r * .2, 10)


@item
def front_washer(m):
    m.soft('blanc', 0, .03, .1, .62, .84, .56, .02)
    porthole(m, .42, -.18)
    m.box('gris', 0, .74, -.183, .58, .1, .006)
    m.box('blanc', -.19, .755, -.19, .17, .07, .006)
    m.lathe('chrome', [(.035, 0), (.03, .025), (0, .025)], .02, .79, -.186, turn(x=-90), 16)
    m.box('neon', .18, .775, -.19, .12, .035, .004)
    m.soft('ciel', .08, .87, .12, .22, .22, .13, .03)


@item
def washer_dryer(m):
    """Lavante-séchante : la machine en bas, le séchoir au-dessus."""
    for low in (.03, .9):
        m.soft('graphite', 0, low, .1, .64, .86, .58, .02)
        porthole(m, low + .4, -.19, .2)
        m.box('noir', 0, low + .72, -.193, .6, .1, .006)
        m.box('neon', .16, low + .75, -.2, .14, .035, .004)
        m.lathe('chrome', [(.035, 0), (.03, .025), (0, .025)], -.05, low + .77, -.196, turn(x=-90), 16)


@item
def ironing_board(m):
    m.soft('ciel', .02, .84, 0, .8, .03, .32, .014)
    m.soft('ciel', -.4, .84, 0, .16, .03, .22, .014)
    for x in (-.28, -.05, .2):
        m.box('jaune', x, .8705, 0, .03, .002, .3)
    for z in (-.1, .1):
        m.rod('gris', (-.3, 0, z), (.28, .84, z), .014)
        m.rod('gris', (.3, 0, z), (-.28, .84, z), .014)
    for x in (-.3, .3):
        m.rod('gris', (x, .01, -.16), (x, .01, .16), .014)
    m.soft('inox', .24, .872, 0, .2, .02, .11, .008)
    m.soft('rouge', .25, .89, 0, .17, .06, .09, .025)
    m.rod('rouge', (.18, .97, 0), (.32, .97, 0), .014)
    m.rod('rouge', (.32, .97, 0), (.32, .92, 0), .012)


# ---------------------------------------------------------------- Salle d'eau

@item
def basin(m):
    m.lathe('blanc', [(.13, 0), (.09, .1), (.08, .55), (.12, .7), (0, .7)], 0, 0, .26, n=18)
    m.soft('blanc', 0, .7, .2, .56, .16, .44, .07)
    m.lathe('gris', [(0, 0), (.17, 0)][::-1], 0, .862, .16, n=22, sx=1.1)
    m.rod('chrome', (0, .85, .36), (0, 1., .36), .014)
    m.rod('chrome', (0, 1., .36), (0, .98, .22), .014)
    m.lathe('miroir', [(.24, 0), (.24, .02), (0, .02)], 0, 1.5, .41, turn(x=-90), 28)
    m.lathe('inox', [(.255, -.004), (.255, .014), (.24, .016)], 0, 1.5, .41, turn(x=-90), 28)


@item
def basin_unit(m):
    m.soft('chene', 0, .3, .2, .9, .5, .48, .015)
    for y in (.33, .57):
        m.box('blanc', 0, y, -.047, .84, .2, .012)
        m.box('noir', 0, y + .17, -.058, .26, .014, .014)
    m.soft('blanc', 0, .8, .19, .94, .1, .52, .03)
    m.box('gris', 0, .902, .15, .52, .003, .3)
    m.rod('noir', (0, .9, .38), (0, 1.08, .38), .014)
    m.rod('noir', (0, 1.08, .38), (0, 1.06, .22), .014)
    m.box('noir', 0, 1.2, .42, .82, .72, .02)
    m.box('miroir', 0, 1.22, .407, .78, .68, .008)
    m.box('lumiere', 0, 1.94, .39, .5, .035, .06)


@item
def bathtub(m):
    m.soft('blanc', 0, .02, .06, 1.78, .56, .8, .06)
    m.soft('eau', 0, .56, .06, 1.5, .03, .56, .012)
    m.box('blanc', 0, .57, -.29, 1.7, .035, .1)
    m.box('blanc', 0, .57, .41, 1.7, .035, .1)
    for x in (-.82, .82):
        m.box('blanc', x, .57, .06, .12, .035, .7)
    m.rod('chrome', (-.8, .6, .3), (-.8, .78, .3), .016)
    m.rod('chrome', (-.8, .78, .3), (-.64, .75, .24), .016)
    for x, z, r in ((.3, .1, .07), (.42, 0, .05), (.2, -.04, .05), (.5, .14, .06)):
        m.ball('mousse', x, .59, z, r, .6, 10)


@item
def shower_cabin(m):
    m.soft('blanc', 0, 0, 0, .94, .12, .94, .03)
    m.box('gris', 0, .12, 0, .84, .003, .84)
    for x in (-.45, .45):
        for z in (-.45, .45):
            m.box('inox', x, .1, z, .035, 1.95, .035)
    for y in (2.02,):
        for z in (-.45, .45):
            m.box('inox', 0, y, z, .92, .035, .035)
        for x in (-.45, .45):
            m.box('inox', x, y, 0, .035, .035, .92)
    m.box('ciel', 0, .12, .45, .88, 1.9, .012)
    for x in (-.45, .45):
        m.box('verre', x, .12, 0, .01, 1.9, .86)
    m.box('verre', -.22, .12, -.45, .44, 1.9, .01)
    m.box('inox', 0, .9, -.47, .02, .3, .03)
    m.rod('chrome', (0, 1.1, .42), (0, 1.96, .42), .014)
    m.rod('chrome', (0, 1.96, .42), (0, 1.94, .2), .012)
    m.lathe('chrome', [(0, 0), (.1, 0), (.04, .03)], 0, 1.91, .2, n=18)
    m.box('chrome', 0, 1.06, .425, .16, .05, .05)


@item
def wall_toilet(m):
    """WC suspendu, avec son coffrage."""
    m.soft('gris', 0, 0, .4, .66, 1.12, .18, .012)
    m.box('chene', 0, 1.12, .4, .68, .03, .2)
    m.soft('blanc', 0, .84, .3, .22, .13, .02, .008)
    m.soft('blanc', 0, .22, .1, .38, .2, .5, .08)
    m.lathe('blanc', [(0, .3), (.16, .3), (.2, .4), (.2, .43)], 0, 0, -.04, n=22, sz=1.25)
    m.lathe('blanc', [(.21, .43), (.21, .455), (0, .46)], 0, 0, -.03, n=22, sz=1.25)
    m.lathe('orange', [(0, 0), (.04, 0), (.05, .1), (.03, .12)], -.2, 1.15, .4, n=12)
    for k in range(5):
        m.leaf('feuille', (-.2, 1.26, .4), k * 1.26, .13, .04, .16, .06)


@item
def water_heater(m):
    """Accroché au mur, à 1,6 m."""
    m.lathe('blanc', [(0, -.4), (.17, -.38), (.2, -.32), (.2, .32), (.17, .38), (0, .4)], 0, 2.02, .27, n=22)
    m.lathe('gris', [(.2, -.02), (.206, 0), (.2, .02)], 0, 1.82, .27, n=22)
    m.box('noir', 0, 1.95, .068, .1, .06, .01)
    m.box('rouge', .02, 1.97, .062, .02, .02, .004)
    for x, color in ((-.07, 'ciel'), (.07, 'rouge')):
        m.rod('chrome', (x, 1.3, .3), (x, 1.63, .3), .012)
        m.box(color, x, 1.5, .28, .04, .03, .03)


# ---------------------------------------------------------------- Tables et rangements

@item
def coffee_table(m):
    m.soft('chene', 0, .36, 0, .92, .045, .56, .015)
    legs(m, 'noir', .78, .42, .36, .016)
    m.soft('chene', 0, .14, 0, .8, .025, .44, .01)
    m.box('rouge', -.2, .165, 0, .24, .03, .18)
    m.lathe('blanc', [(0, 0), (.09, 0), (.12, .05), (.11, .05)], .15, .405, 0)
    for k, color in enumerate(('orange', 'jaune', 'feuille')):
        m.ball(color, .15 + .045 * math.cos(k * 2.1), .45, .045 * math.sin(k * 2.1), .04, n=8)


@item
def glass_table(m):
    """Quatre places, plateau de verre."""
    m.box('verre', 0, .72, 0, 1.4, .02, .5)
    m.box('verre', 0, .74, 0, 1.4, .004, .5)
    for x in (-.45, .45):
        m.rod('chrome', (x - .2, 0, -.16), (x + .2, .72, .16), .02)
        m.rod('chrome', (x + .2, 0, -.16), (x - .2, .72, .16), .02)
    for x in (-.4, .4):
        for side in (-1, 1):
            z = side * .32
            m.soft('noir', x, .42, z, .4, .06, .3, .025)
            m.soft('noir', x, .48, z + side * .14, .38, .42, .04, .018)
            legs(m, 'chrome', .32, .24, .42, .012, z, x)
    m.lathe('orange', [(0, 0), (.06, 0), (.08, .1), (.04, .2), (.045, .22)], 0, .745, 0)
    for k in range(6):
        m.leaf('feuille', (0, .95, 0), k * 1.05, .2, .06, .22, .1)


@item
def sideboard(m):
    m.soft('noyer', 0, .16, .18, 1.8, .62, .44, .015)
    legs(m, 'laiton', 1.6, .32, .16, .018, .18)
    for k in range(3):
        x = -.59 + k * .59
        m.box('osier' if k != 1 else 'chene', x, .2, -.046, .56, .54, .012)
        handle(m, x + .2, .42, -.062, .12, 'laiton')
    m.lathe('blanc', [(0, 0), (.09, 0), (.13, .14), (.05, .28), (.06, .3)], -.6, .78, .18)
    m.lathe('lumiere', [(.14, .24), (.1, .44), (0, .44)], .6, .78, .18)
    m.lathe('laiton', [(.08, 0), (.02, .04), (.015, .26)], .6, .78, .18)
    for x, w, h, color in ((-.12, .3, .4, 'ciel'), (.16, .2, .28, 'orange')):
        m.box('noir', x, .78, .34 - w * .1, w, h, .02, turn(x=6))
        m.box(color, x, .8, .325 - w * .1, w - .05, h - .05, .004, turn(x=6))


@item
def shelf(m):
    for x in (-.4, .4):
        m.box('noir', x, 0, .28, .03, 1.8, .03)
        m.box('noir', x, 0, .0, .03, 1.8, .03)
    rng = np.random.default_rng(6)
    tints = ('rouge', 'ciel', 'jaune', 'emeraude', 'blanc', 'nuit', 'orange')
    for k in range(5):
        y = .08 + k * .42
        m.box('chene', 0, y, .14, .84, .03, .32)
        if k == 4:
            break
        x = -.36
        while x < (.1 if k % 2 else .3):
            w = rng.uniform(.03, .06)
            m.box(tints[rng.integers(7)], x + w / 2, y + .03, .14, w * .92, rng.uniform(.2, .3), .2)
            x += w
        if k % 2:
            m.lathe('laiton' if k == 1 else 'orange', [(0, 0), (.07, 0), (.1, .1), (.05, .2)], .24, y + .03, .14)


@item
def home_bar(m):
    """Le bar du salon : comptoir, bouteilles et tabourets."""
    m.soft('noyer', 0, 0, .06, 1.8, 1.02, .34, .015)
    m.soft('noir', 0, 1.02, 0, 1.9, .05, .5, .015)
    for k in range(9):
        m.box('chene', -.8 + k * .2, .06, -.116, .06, .9, .012)
    m.box('lumiere', 0, .98, -.12, 1.76, .02, .006)
    m.rod('laiton', (-.85, .18, -.2), (.85, .18, -.2), .018)
    m.box('noyer', 0, 1.35, .4, 1.7, .03, .16)
    m.box('noyer', 0, 1.7, .4, 1.7, .03, .16)
    for x in (-.86, .86):
        m.box('noyer', x, .9, .4, .04, 1.1, .18)
    rng = np.random.default_rng(8)
    for y in (1.38, 1.73):
        for k in range(9):
            tint = ('emeraude', 'cognac', 'rubis', 'verre', 'jaune')[rng.integers(5)]
            m.lathe(tint, [(0, 0), (.034, 0), (.036, .15), (.013, .2), (.013, .26), (0, .26)], -.7 + k * .175, y, .4, n=10)
    for x in (-.45, .45):
        m.lathe('laiton', [(.16, 0), (.16, .02), (.02, .03), (.02, .68), (0, .68)], x, 0, -.32)
        m.lathe('cognac', [(0, .67), (.15, .67), (.16, .71), (.14, .74), (0, .75)], x, 0, -.32)


# ---------------------------------------------------------------- Lumière et déco

@item
def ceiling_light(m):
    m.lathe('blanc', [(.24, 2.5), (.25, 2.46), (.22, 2.44)][::-1], n=26)
    m.lathe('lumiere', [(0, 2.4), (.12, 2.41), (.2, 2.43), (.23, 2.46)], n=26)


@item
def chandelier(m):
    m.lathe('laiton', [(0, 2.46), (.07, 2.46), (.07, 2.5)], n=16)
    m.rod('laiton', (0, 2.1, 0), (0, 2.47, 0), .012)
    m.lathe('laiton', [(0, 1.98), (.03, 2.), (.06, 2.06), (.03, 2.14), (0, 2.16)], n=14)
    for k in range(8):
        a = k * math.pi / 4
        c, s = math.cos(a), math.sin(a)
        points = [(.04, 2.06), (.16, 1.98), (.3, 2.02), (.34, 2.1)]
        for (r0, y0), (r1, y1) in zip(points, points[1:]):
            m.rod('laiton', (r0 * c, y0, r0 * s), (r1 * c, y1, r1 * s), .009, 6)
        m.lathe('laiton', [(0, 2.1), (.035, 2.1), (.04, 2.12)], .34 * c, 0, .34 * s, n=10)
        m.lathe('lumiere', [(0, 2.11), (.016, 2.12), (.016, 2.2), (0, 2.23)], .34 * c, 0, .34 * s, n=8)
        for r, y in ((.34, 2.05), (.2, 1.93)):
            m.ball('verre', r * c, y, r * s, .022, 1.5, 8)
            m.rod('laiton', (r * c, y + .02, r * s), (r * c, y + .06, r * s), .003, 4)


@item
def painting(m):
    """Un marché d'Abidjan, au mur."""
    m.box('noyer', 0, 1.3, .465, .82, .62, .03)
    m.box('jaune', 0, 1.34, .447, .74, .54, .006)
    m.box('orange', 0, 1.34, .443, .74, .2, .004)
    disc(m, 'rouge', .2, 1.74, .441, .07)
    for x, h, color in ((-.27, .3, 'nuit'), (-.14, .34, 'emeraude'), (0, .28, 'rubis'), (.13, .33, 'ciel'), (.27, .27, 'violet')):
        m.box(color, x, 1.36, .438, .085, h * .72, .004)
        disc(m, 'marron', x, 1.36 + h * .72 + .035, .438, .032, 12)
        m.box('osier', x, 1.36 + h * .72 + .065, .434, .1, .025, .004)


@item
def wall_mirror(m):
    m.lathe('laiton', [(.36, 0), (.36, .025), (.32, .03)], 0, 1.55, .48, turn(x=-90), 32)
    m.lathe('miroir', [(.32, .02), (0, .021)], 0, 1.55, .48, turn(x=-90), 32)
    for x, w in ((-.1, .03), (-.03, .015)):
        m.box('blanc', x, 1.4, .456, w, .34, .002, turn(z=-24))


@item
def wall_clock(m):
    m.lathe('noir', [(.2, 0), (.2, .03), (.175, .035)], 0, 1.75, .48, turn(x=-90), 28)
    m.lathe('blanc', [(.175, .02), (0, .021)], 0, 1.75, .48, turn(x=-90), 28)
    for k in range(12):
        a = k * math.pi / 6
        m.box('noir', .145 * math.sin(a), 1.75 + .145 * math.cos(a) - .01, .456, .01, .022, .003, turn(z=-math.degrees(a)))
    m.box('noir', 0, 1.75, .453, .012, .12, .003)
    m.box('noir', .04, 1.744, .45, .08, .012, .003)


@item
def curtains(m):
    m.rod('laiton', (-.48, 2.3, .4), (.48, 2.3, .4), .014)
    for x in (-.48, .48):
        m.ball('laiton', x, 2.3, .4, .03, n=8)
    for side in (-1, 1):
        for k in range(5):
            m.soft('brique' if k % 2 else 'orange', side * (.44 - k * .055), .12, .4 + .02 * (k % 2), .07, 2.17, .06, .028)
        m.box('laiton', side * .33, 1., .375, .3, .05, .09)


@item
def small_rug(m):
    m.box('brique', 0, 0, 0, 1.9, .014, .94)
    m.box('lin', 0, .014, 0, 1.76, .002, .8)
    for k in range(-3, 4):
        x = k * .24
        m.flat('nuit' if k % 2 else 'orange', [((x - .1, .0175, 0), (x, .0175, .26), (x + .1, .0175, 0)), ((x - .1, .0175, 0), (x + .1, .0175, 0), (x, .0175, -.26))])
    for x in (-.96, .96):
        for k in range(12):
            m.box('lin', x, .002, -.44 + k * .08, .05, .006, .015)


@item
def djembe(m):
    for x, z, s in ((-.12, .08, 1.), (.2, -.12, .74)):
        m.lathe('acajou', [(.13 * s, 0), (.11 * s, .1 * s), (.08 * s, .28 * s), (.11 * s, .36 * s), (.19 * s, .48 * s), (.2 * s, .62 * s)], x, 0, z, n=20)
        m.lathe('lin', [(.205 * s, .6 * s), (.2 * s, .635 * s), (0, .64 * s)], x, 0, z, n=20)
        for y in (.46, .58):
            m.lathe('noir', [(.19 * s, (y - .008) * s), (.206 * s, y * s), (.19 * s, (y + .008) * s)], x, 0, z, n=20)
        for k in range(10):
            a = k * math.pi / 5
            m.rod('blanc', (x + .19 * s * math.cos(a), .46 * s, z + .19 * s * math.sin(a)), (x + .206 * s * math.cos(a + .3), .59 * s, z + .206 * s * math.sin(a + .3)), .005, 4)


@item
def wooden_statue(m):
    """Statuette d'ébène sur son socle."""
    m.soft('chene', 0, 0, 0, .36, .62, .36, .012)
    m.lathe('noir', [(.09, .62), (.09, .65), (.05, .66), (.06, .8), (.09, .9), (.05, 1.), (.08, 1.12), (.035, 1.2), (.03, 1.26), (.065, 1.34), (.07, 1.42), (.04, 1.5), (.02, 1.56), (0, 1.57)], n=16)
    for x in (-1, 1):
        m.rod('noir', (x * .075, 1.12, 0), (x * .11, .98, -.03), .018)
        m.rod('noir', (x * .11, .98, -.03), (x * .03, .9, -.09), .016)
    for y in (1.22, 1.24):
        m.lathe('laiton', [(.034, y - .006), (.042, y), (.034, y + .006)], n=14)


# ---------------------------------------------------------------- Sport et jeux

@item
def foosball(m):
    m.soft('chene', 0, .56, 0, 1.3, .26, .76, .015)
    m.box('pelouse', 0, .821, 0, 1.25, .004, .68)
    for x in (-.65, .65):
        m.box('noyer', x, .8, 0, .05, .1, .76)
    for z in (-.36, .36):
        m.box('noyer', 0, .8, z, 1.3, .1, .05)
    legs(m, 'noyer', 1.12, .6, .58, .035)
    m.box('blanc', 0, .826, 0, .01, .002, .66)
    for k in range(8):
        x = -.5 + k * 1. / 7
        color = 'orange' if k in (0, 1, 3, 5) else 'blanc'
        side = -1 if color == 'orange' else 1
        m.rod('chrome', (x, .88, -.42), (x, .88, .42), .008, 6)
        m.rod('noir', (x, .88, side * .4), (x, .88, side * .48), .018, 8)
        for z in ((0,) if k in (0, 7) else (-.17, .17) if k in (1, 6) else (-.2, 0, .2)):
            m.soft(color, x, .828, z, .03, .09, .045, .012)
            m.ball(color, x, .925, z, .018, n=6)


@item
def ping_pong(m):
    m.box('lagune', 0, .72, 0, 2.6, .03, 1.4)
    for z in (-.69, 0, .69):
        m.box('blanc', 0, .7505, z, 2.6, .002, .02)
    for x in (-1.29, 1.29):
        m.box('blanc', x, .7505, 0, .02, .002, 1.4)
    m.box('noir', 0, .75, 0, .012, .14, 1.5)
    m.box('blanc', 0, .885, 0, .016, .014, 1.5)
    for x in (-.8, .8):
        legs(m, 'graphite', .3, 1.1, .72, .02, 0, x)
    for x, z, color in ((-.9, .3, 'rouge'), (.9, -.3, 'noir')):
        m.lathe(color, [(0, 0), (.08, 0), (.08, .012), (0, .012)], x, .753, z, n=18)
        m.box('chene', x, .755, z + .11, .025, .014, .09)
    m.ball('blanc', -.6, .775, .1, .02, n=8)


@item
def exercise_bike(m):
    for z in (-.36, .36):
        m.rod('noir', (-.22, .03, z), (.22, .03, z), .028)
    m.rod('graphite', (0, .05, -.36), (0, .05, .36), .03)
    m.lathe('rouge', [(.2, -.03), (.22, 0), (.2, .03)], 0, .34, .2, turn(z=90), 26)
    m.lathe('noir', [(0, -.034), (.2, -.03), (.2, .03), (0, .034)], 0, .34, .2, turn(z=90), 26)
    m.rod('graphite', (0, .08, -.04), (0, .7, -.22), .028)
    m.rod('graphite', (0, .12, .02), (0, .96, .26), .028)
    m.soft('noir', 0, .7, -.24, .18, .07, .27, .03)
    m.rod('noir', (-.2, 1., .22), (.2, 1., .22), .018)
    for x in (-.2, .2):
        m.rod('noir', (x, 1., .22), (x, 1.04, .08), .018)
    m.soft('noir', 0, 1.02, .3, .22, .15, .03, .01, turn(x=20))
    m.box('neon', 0, 1.05, .282, .16, .08, .004, turn(x=20))
    for x, y in ((-.12, .2), (.12, .42)):
        m.rod('inox', (0, .31, .02), (x, .31, .02), .012)
        m.rod('inox', (x, .31, .02), (x, y, .02), .012)
        m.box('noir', x * 1.35, y, .02, .1, .025, .08)


@item
def dumbbells(m):
    for x in (-.4, .4):
        m.rod('noir', (x, 0, -.2), (x, .72, .26), .024)
        m.rod('noir', (x, 0, .28), (x, .72, .26), .024)
    for y, z in ((.24, -.05), (.52, .13)):
        m.box('graphite', 0, y, z, .84, .03, .2, turn(x=-22))
        for k in range(4):
            x = -.3 + k * .2
            for side in (-1, 1):
                m.lathe('noir' if y < .4 else 'rouge', [(0, -.025), (.06, -.025), (.06, .025), (0, .025)], x, y + .09, z + side * .08, turn(x=90), 6)
            m.rod('chrome', (x, y + .09, z - .06), (x, y + .09, z + .06), .014)


@item
def small_treadmill(m):
    m.soft('graphite', 0, .04, -.05, .62, .1, 1.5, .03)
    m.box('noir', 0, .14, -.1, .44, .006, 1.36)
    for x in (-.28, .28):
        m.rod('gris', (x, .1, .6), (x, 1.12, .72), .026)
        m.rod('gris', (x, .92, .7), (x, .92, .36), .022)
    m.soft('noir', 0, 1.08, .7, .62, .18, .07, .025, turn(x=24))
    m.box('neon', 0, 1.13, .664, .2, .07, .004, turn(x=24))


@item
def awale(m):
    """L'awalé, sur son tabouret, avec deux sièges."""
    m.soft('acajou', 0, .34, 0, .3, .1, .84, .04)
    for x in (-.07, .07):
        for k in range(6):
            z = -.3 + k * .12
            m.lathe('noir', [(.045, 0), (0, .002)], x, .4405, z, n=14)
            for j in range(3):
                a = j * 2.1 + k
                m.ball('gris', x + .02 * math.cos(a), .45, z + .02 * math.sin(a), .012, n=6)
    legs(m, 'acajou', .2, .6, .36, .025)
    for x in (-.36, .36):
        m.soft('noyer', x, .24, 0, .24, .05, .34, .02)
        legs(m, 'noyer', .16, .24, .24, .018, 0, x)


# ---------------------------------------------------------------- Jardin

@item
def hammock(m):
    for x in (-.92, .92):
        m.rod('chene', (x, 0, 0), (x * .96, 1.2, 0), .04)
    for z in (-.3, .3):
        m.rod('chene', (-.92, .03, 0), (-.7, .03, z), .03)
        m.rod('chene', (.92, .03, 0), (.7, .03, z), .03)
    m.rod('chene', (-.9, .05, 0), (.9, .05, 0), .035)
    points = [(x, .42 + .62 * (x / .8) ** 2) for x in np.linspace(-.72, .72, 11)]
    for k, ((x0, y0), (x1, y1)) in enumerate(zip(points, points[1:])):
        color = ('orange', 'blanc', 'feuille')[k % 3]
        for a, b in ((-.34, -.17), (-.17, 0), (0, .17), (.17, .34)):
            da, db = .5 * a * a, .5 * b * b
            q = [(x0, y0 + da, a), (x0, y0 + db, b), (x1, y1 + db, b), (x1, y1 + da, a)]
            m.flat(color, [q[0], q[1], q[2], q[0], q[2], q[3], q[0], q[2], q[1], q[0], q[3], q[2]])
    for side in (-1, 1):
        for z in (-.3, -.1, .1, .3):
            m.rod('lin', (side * .72, .92 + .5 * z * z, z), (side * .885, 1.14, 0), .006, 5)


@item
def barbecue(m):
    """Le demi-fût à braiser."""
    legs(m, 'noir', .6, .34, .62, .018)
    for x in (-.38, .38):
        m.lathe('noir', [(.26, -.01), (.26, .01), (0, .012)], x, .72, 0, turn(z=90), 20)
    for k in range(10):
        a0, a1 = math.pi + k * math.pi / 10, math.pi + (k + 1) * math.pi / 10
        p, q = (.26 * math.cos(a0), .72 + .26 * math.sin(a0)), (.26 * math.cos(a1), .72 + .26 * math.sin(a1))
        a, b, c, d = (-.38, p[1], p[0]), (.38, p[1], p[0]), (.38, q[1], q[0]), (-.38, q[1], q[0])
        m.flat('graphite', [a, b, c, a, c, d, a, c, b, a, d, c])
    m.box('braise', 0, .64, 0, .72, .02, .42)
    for k in range(13):
        m.rod('inox', (-.36 + k * .06, .735, -.25), (-.36 + k * .06, .735, .25), .006, 5)
    for x, z in ((-.24, -.08), (-.06, .08), (.14, -.06), (.28, .1)):
        m.soft('cognac', x, .742, z, .13, .035, .09, .016)
    m.box('chene', .5, .72, 0, .16, .025, .4)


@item
def garden_bench(m):
    for x in (-.72, .72):
        m.box('noir', x, 0, -.16, .05, .42, .05)
        m.box('noir', x, 0, .24, .05, .86, .05)
        m.box('noir', x, .4, .04, .05, .04, .46)
        m.box('noir', x, .62, .02, .05, .04, .4)
    for z in (-.16, -.04, .08):
        m.soft('chene', 0, .44, z, 1.6, .035, .1, .012)
    for y in (.56, .7, .82):
        m.soft('chene', 0, y, .22, 1.6, .1, .03, .012)


# ---------------------------------------------------------------- D'autres styles de salon

@item
def palette_sofa(m):
    """Canapé en palettes, le bon plan des petits budgets."""
    for y in (0, .14):
        for z in (-.3, 0, .3):
            m.box('chene', 0, y, z + .02, 1.8, .03, .2)
        for x in (-.8, 0, .8):
            m.box('chene', x, y + .03, .02, .1, .08, .74)
        for z in (-.32, -.12, .08, .3):
            m.box('chene', 0, y + .11, z + .02, 1.8, .022, .14)
    for y in (.42, .58, .74):
        m.box('chene', 0, y, .4, 1.8, .1, .025, turn(x=8))
    for x in (-.45, .45):
        m.soft('jean', x, .27, -.02, .88, .15, .72, .05)
        m.soft('jean', x, .4, .3, .86, .36, .14, .06, turn(x=10))
    m.soft('jaune', -.7, .42, .14, .32, .3, .1, .045, turn(x=16, z=10))


@item
def scandi_sofa(m):
    """Deux places, pieds et accoudoirs en bois."""
    for x in (-.88, .88):
        m.rod('chene', (x, 0, -.3), (x, .56, -.26), .025)
        m.rod('chene', (x, 0, .36), (x, .6, .3), .025)
        m.soft('chene', x, .56, .02, .07, .035, .66, .015)
    m.box('chene', 0, .22, .02, 1.72, .05, .64)
    for x in (-.42, .42):
        m.soft('gris', x, .27, -.02, .83, .16, .68, .05)
        m.soft('gris', x, .4, .27, .82, .42, .15, .06, turn(x=12))
        for a in (-.2, .2):
            for b in (.55, .7):
                m.ball('graphite', x + a, b, .2 + (b - .55) * .2, .016, n=6)


@item
def chesterfield(m):
    """Capitonné, trois places, avec son pouf assorti."""
    for x, z in ((-1.3, -.1), (1.3, -.1), (-1.3, .86), (1.3, .86)):
        m.lathe('noyer', [(.03, 0), (.05, .05), (.03, .1)], x, 0, z, n=10)
    m.soft('emeraude', 0, .09, .38, 2.8, .24, 1., .05)
    for x in (-.8, 0, .8):
        m.soft('emeraude', x, .3, .26, .79, .15, .8, .05)
    m.soft('emeraude', 0, .28, .8, 2.76, .46, .16, .06)
    m.rod('emeraude', (-1.36, .76, .8), (1.36, .76, .8), .11, 14)
    for x in (-1.3, 1.3):
        m.soft('emeraude', x, .12, .36, .2, .5, .98, .06)
        m.rod('emeraude', (x, .66, -.12), (x, .66, .84), .11, 14)
        m.lathe('laiton', [(.03, 0), (0, .012)], x, .66, -.125, turn(x=-90), 10)
    for j, y in enumerate((.5, .62)):
        for k in range(12):
            m.ball('laiton', -1.1 + k * .2 - (j % 2) * .1 + .05, y, .71, .014, n=6)
    m.soft('emeraude', 0, .1, -.62, .9, .3, .5, .08)
    for x in (-.35, .35):
        for z in (-.78, -.46):
            m.lathe('noyer', [(.02, 0), (.035, .06), (.03, .12)], x, 0, z, n=8)
    for x, tint in ((-.95, 'lin'), (.95, 'lin')):
        m.soft(tint, x, .45, .55, .36, .34, .12, .05, turn(x=16, z=12 if x < 0 else -12))


@item
def round_sofa(m):
    """Canapé courbe en laine bouclée."""
    for k in range(9):
        a = math.radians(200 + k * 17.5)
        x, z = 1.05 * math.cos(a) * 1.12, -.15 - .85 * math.sin(a)
        rot = turn(y=math.degrees(math.atan2(math.cos(a), math.sin(a) * -1)) * 1.)
        m.soft('blanc', x, .06, z, .56, .36, .8, .12, rot)
        ox, oz = 1.36 * math.cos(a) * 1.02, -.15 - 1.04 * math.sin(a)
        m.soft('blanc', ox, .22, oz, .56, .5, .26, .11, rot)
    for x, z, tint in ((-.95, .4, 'cognac'), (-.55, .56, 'lin'), (.9, .42, 'cognac')):
        m.ball(tint, x, .55, z, .15)
    m.lathe('blanc', [(.26, .02), (.32, .1), (.32, .3), (.26, .38), (0, .39)], 0, 0, -.55, n=24)


@item
def wax_sofa(m):
    """Salon en bois sculpté, coussins en pagne."""
    for x in (-1.36, -.45, .45, 1.36):
        m.box('acajou', x, 0, .8, .08, .95, .08)
        m.ball('acajou', x, .98, .8, .06, n=10)
    for x in (-1.36, 1.36):
        m.box('acajou', x, 0, -.1, .08, .62, .08)
        m.soft('acajou', x, .6, .34, .12, .05, 1.02, .02)
        for z in (.1, .34, .58):
            m.rod('acajou', (x, .3, z), (x, .6, z), .02)
    m.box('acajou', 0, .24, .34, 2.76, .08, .96)
    m.box('acajou', 0, .86, .8, 2.76, .08, .05)
    for k in range(-6, 7):
        m.rod('acajou', (k * .2, .4, .8), (k * .2, .88, .8), .016, 6)
    tints = ('orange', 'ciel', 'orange')
    for x, tint in zip((-.9, 0, .9), tints):
        other = 'jaune' if tint == 'orange' else 'blanc'
        m.soft('orange', x, .32, .28, .88, .15, .84, .05)
        m.soft('orange', x, .45, .64, .84, .42, .16, .06, turn(x=8))
        for a in (-.24, 0, .24):
            m.lathe('nuit', [(.085, 0), (0, .001)], x + a, .4705, .08, n=16)
            m.lathe('jaune', [(.05, 0), (0, .001)], x + a, .472, .08, n=14)
            m.lathe('nuit', [(.085, 0), (0, .001)], x + a * .5 + .1, .4705, .34, n=16)
            m.lathe('jaune', [(.05, 0), (0, .001)], x + a * .5 + .1, .472, .34, n=14)
    # La petite table assortie, devant.
    m.soft('acajou', 0, .34, -.62, 1., .06, .5, .02)
    for a in (-.4, .4):
        m.lathe('acajou', [(.05, 0), (.08, .1), (.04, .22), (.07, .34)], a, 0, -.62, n=12)
    m.lathe('laiton', [(0, 0), (.1, 0), (.15, .06), (.14, .06)], 0, .4, -.62, n=16)


@item
def wing_chair(m):
    """Bergère à oreilles."""
    for x in (-.28, .28):
        for z in (-.26, .28):
            m.lathe('noyer', [(.018, 0), (.03, .18)], x, 0, z, n=8)
    m.soft('rubis', 0, .17, .02, .7, .16, .66, .05)
    m.soft('rubis', 0, .32, -.03, .54, .13, .56, .05)
    m.soft('rubis', 0, .3, .3, .68, .82, .14, .06, turn(x=8))
    for x in (-.33, .33):
        m.soft('rubis', x, .24, .02, .12, .36, .62, .05)
        m.soft('rubis', x, .66, .26, .1, .4, .26, .045, turn(x=8))
    for a in (-.16, 0, .16):
        for b in (.62, .8, .96):
            m.ball('laiton', a, b, .235 + (b - .62) * .14, .012, n=6)


@item
def egg_chair(m):
    """Fauteuil œuf suspendu à son arceau."""
    m.lathe('graphite', [(.42, 0), (.42, .025), (.38, .03), (0, .03)], 0, 0, .05, n=26)
    points = [(.0, .03, .42), (0, .9, .46), (0, 1.5, .42), (0, 1.82, .26), (0, 1.86, .02)]
    for a, b in zip(points, points[1:]):
        m.rod('graphite', a, b, .026)
    m.rod('graphite', (0, 1.62, .02), (0, 1.86, .02), .01)
    # La coque tressée, ouverte devant.
    for k in range(18):
        a = math.radians(-60 + k * 300 / 17 + 90 + 0)
        previous = None
        for t in np.linspace(0, math.pi, 9):
            r = .38 * math.sin(t)
            p = (r * math.cos(a) * 1.02, .42 + .6 * (1 - math.cos(t)), .03 + r * math.sin(a))
            if previous:
                m.rod('osier', previous, p, .009, 5)
            previous = p
    for t in (.5, .9, 1.3, 1.7, 2.1, 2.5):
        r, y = .38 * math.sin(t), .42 + .6 * (1 - math.cos(t))
        ring = [(r * math.cos(math.radians(d)), y, .03 + r * math.sin(math.radians(d))) for d in range(30, 331 + 0, 25)]
        ring = [(r * math.cos(math.radians(d - 90 + 120)), y, .03 + r * math.sin(math.radians(d - 90 + 120))) for d in range(-60, 241, 25)]
        for a, b in zip(ring, ring[1:]):
            m.rod('osier', a, b, .008, 5)
    m.soft('lin', 0, .5, .0, .56, .14, .52, .06)
    m.soft('lin', 0, .62, .26, .5, .46, .12, .055, turn(x=6))


@item
def rocking_chair(m):
    for x in (-.26, .26):
        points = [(x, .1, -.44), (x, .03, -.2), (x, .015, .05), (x, .04, .28), (x, .13, .48)]
        for a, b in zip(points, points[1:]):
            m.rod('chene', a, b, .022)
        m.rod('chene', (x, .03, -.18), (x, .62, -.2), .022)
        m.rod('chene', (x, .03, .22), (x, 1.12, .36), .022)
        m.soft('chene', x, .6, .02, .06, .03, .56, .012)
    m.soft('chene', 0, .4, .02, .54, .04, .5, .015)
    for k in range(-2, 3):
        m.rod('chene', (k * .1, .42, .25), (k * .1, 1.06, .35), .012, 6)
    m.soft('chene', 0, 1.04, .35, .56, .12, .03, .012)
    m.soft('jaune', 0, .435, .0, .48, .07, .44, .03)


@item
def bean_bag(m):
    m.lathe('violet', [(.3, 0), (.42, .06), (.43, .18), (.36, .34), (0, .36)], 0, 0, -.02, n=22)
    m.lathe('violet', [(.4, .14), (.38, .4), (.28, .62), (.12, .74), (0, .76)], 0, 0, .1, turn(x=6), n=22, sz=.72)


# ---------------------------------------------------------------- Tables basses

@item
def round_tables(m):
    """Deux tables rondes en bois, l'une sous l'autre."""
    for x, z, r, h in ((-.28, .06, .42, .44), (.42, -.1, .32, .34)):
        m.lathe('chene', [(0, h - .035), (r - .01, h - .035), (r, h - .015), (r - .01, h), (0, h)], x, 0, z, n=28)
        for k in range(3):
            a = k * 2 * math.pi / 3 + .5
            m.rod('noir', (x + r * .82 * math.cos(a), 0, z + r * .82 * math.sin(a)), (x + r * .6 * math.cos(a), h - .03, z + r * .6 * math.sin(a)), .018)
    m.lathe('blanc', [(0, 0), (.06, 0), (.09, .09), (.04, .17), (.045, .19)], -.3, .44, .1, n=14)
    for k in range(6):
        m.leaf('feuille', (-.3, .62, .1), k * 1.05, .16, .05, .2, .08)
    m.box('ciel', .42, .34, -.12, .2, .03, .15, turn(y=20))


@item
def trunk_table(m):
    """Une vieille malle de voyage."""
    m.soft('marron', 0, .06, 0, .9, .36, .56, .02)
    for x in (-.3, .3):
        m.box('noyer', x, .055, 0, .07, .372, .575)
    m.box('laiton', 0, .3, -.283, .1, .08, .012)
    for x in (-.44, .44):
        for z in (-.27, .27):
            m.box('laiton', x, .06, z, .04, .36, .035)
    m.box('rouge', -.2, .43, .04, .22, .03, .17, turn(y=-12))
    m.box('blanc', -.2, .46, .04, .2, .025, .15, turn(y=6))
    m.lathe('orange', [(0, 0), (.05, 0), (.055, .1), (.045, .1)], .2, .43, 0, n=14)


@item
def carved_table(m):
    """Table basse sculptée : un plateau rond porté par deux éléphants."""
    for x in (-.45, .45):
        elephant(m, 'acajou', x, 0, .62, 1 if x < 0 else -1)
    m.lathe('acajou', [(0, .4), (.8, .4), (.84, .43), (.8, .46), (0, .46)], n=32, sz=.56)
    m.lathe('laiton', [(.7, .461), (.66, .463)], n=32, sz=.56)
    m.lathe('laiton', [(0, 0), (.12, 0), (.18, .06), (.17, .06)], 0, .463, 0, n=18)
    for k, color in enumerate(('orange', 'jaune', 'orange')):
        m.ball(color, .06 * math.cos(k * 2.1), .52, .06 * math.sin(k * 2.1), .05, n=8)


def elephant(m, color, x, y, s, way=1, z=0):
    """Un éléphant de profil, de hauteur s."""
    m.lathe(color, [(0, -.42 * s), (.2 * s, -.36 * s), (.27 * s, -.1 * s), (.26 * s, .2 * s), (.16 * s, .38 * s), (0, .42 * s)], x, y + .62 * s, z, turn(z=90), 14)
    for a in (-.24, .24):
        for b in (-.12, .12):
            m.lathe(color, [(.085 * s, 0), (.08 * s, .45 * s)], x + a * s, y, z + b * s, n=10)
    head = x + way * .48 * s
    m.ball(color, head, y + .74 * s, z, .18 * s, 1.1, 12)
    for b in (-1, 1):
        m.lathe(color, [(0, 0), (.16 * s, .01 * s), (0, .025 * s)], head - way * .08 * s, y + .76 * s, z + b * .16 * s, turn(x=90, y=way * b * 25), 12)
        m.rod('blanc', (head + way * .12 * s, y + .64 * s, z + b * .07 * s), (head + way * .3 * s, y + .62 * s, z + b * .08 * s), .02 * s, 6)
    points = [(head + way * .14 * s, .72), (head + way * .24 * s, .5), (head + way * .26 * s, .28), (head + way * .34 * s, .16)]
    for k, ((x0, y0), (x1, y1)) in enumerate(zip(points, points[1:])):
        m.rod(color, (x0, y + y0 * s, z), (x1, y + y1 * s, z), (.065 - .013 * k) * s)


@item
def round_dining(m):
    """Table ronde et quatre chaises."""
    m.lathe('chene', [(0, .7), (.6, .7), (.62, .72), (.6, .745), (0, .745)], n=32)
    m.lathe('noir', [(.3, 0), (.3, .02), (.05, .05), (.05, .7)], n=22)
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        x, z, rot = .74 * math.cos(a), .74 * math.sin(a), turn(y=90 - math.degrees(a))
        m.soft('blanc', x, .42, z, .42, .05, .4, .02, rot)
        p = rot @ np.array([0, 0, .19])
        m.soft('blanc', x + p[0], .46, z + p[2], .4, .38, .04, .02, rot)
        for c in (-.15, .15):
            for d in (-.14, .14):
                q = rot @ np.array([c, 0, d])
                m.rod('chene', (x + q[0] * 1.15, 0, z + q[2] * 1.15), (x + q[0], .43, z + q[2]), .016, 6)
    m.lathe('ciel', [(0, 0), (.07, 0), (.1, .08), (.05, .16), (.055, .18)], 0, .745, 0, n=16)
    for k in range(5):
        m.leaf('feuille', (0, .91, 0), k * 1.26, .16, .05, .22, .06)


@item
def bistro_table(m):
    m.lathe('noir', [(.24, 0), (.24, .02), (.03, .05), (.03, .7), (0, .7)], n=20)
    m.lathe('marbre', [(0, .7), (.34, .7), (.35, .72), (.34, .735), (0, .735)], n=28)
    m.lathe('laiton', [(.352, .705), (.358, .72), (.352, .735)], n=28)
    for x in (-.02, .14):
        m.lathe('blanc', [(0, 0), (.03, 0), (.04, .06), (.034, .06)], x, .735, .06 - x, n=12)


@item
def farm_table(m):
    """Grande table en bois massif, deux bancs."""
    m.soft('noyer', 0, .7, 0, 2.6, .07, .9, .02)
    for z in (-.3, 0, .3):
        m.box('acajou', 0, .771, z, 2.5, .001, .012)
    for x in (-1.05, 1.05):
        m.box('noyer', x, .62, 0, .1, .08, .8)
        m.box('noyer', x, 0, 0, .1, .06, .8)
        m.rod('noyer', (x, .05, -.3), (x, .66, .3), .04)
        m.rod('noyer', (x, .05, .3), (x, .66, -.3), .04)
    for z in (-.74, .74):
        m.soft('noyer', 0, .42, z, 2.3, .055, .34, .015)
        for x in (-.9, .9):
            m.box('noyer', x, 0, z, .08, .42, .28)
    for x in (-.7, 0, .7):
        m.lathe('blanc', [(0, 0), (.1, 0), (.15, .015)], x, .772, -.24, n=20)
        m.lathe('blanc', [(0, 0), (.1, 0), (.15, .015)], x, .772, .24, n=20)
    m.box('orange', 0, .7725, 0, 2.2, .003, .2)
    m.lathe('laiton', [(0, 0), (.06, 0), (.03, .03), (.02, .2), (.035, .22)], -.35, .775, 0, n=12)
    m.lathe('laiton', [(0, 0), (.06, 0), (.03, .03), (.02, .2), (.035, .22)], .35, .775, 0, n=12)
    for x in (-.35, .35):
        m.lathe('blanc', [(.014, .99), (.014, 1.13), (0, 1.14)], x, 0, 0, n=8)


# ---------------------------------------------------------------- D'autres lits

def bedding(m, cover, w, y, throw=None, pillows=2, deep=1.84, second='blanc'):
    m.soft('blanc', 0, y, -.02, w, .2, deep, .05)
    m.soft(cover, 0, y + .18, -.28, w + .05, .05, deep * .72, .022)
    if throw:
        m.soft(throw, 0, y + .22, -.62, w + .06, .02, .4, .01)
    for k in range(pillows):
        x = (k - (pillows - 1) / 2) * w / pillows
        pillow(m, x, y + .18, .7, w / pillows - .14)
        pillow(m, x, y + .23, .5, w / pillows - .3, second)


@item
def tufted_bed(m):
    """Lit capitonné à grande tête de lit."""
    m.soft('rose', 0, .06, -.02, 1.86, .28, 1.92, .05)
    m.soft('rose', 0, .02, .93, 1.96, 1.24, .12, .05)
    for j in range(4):
        for k in range(7):
            m.ball('blanc', -.78 + k * .26, .58 + j * .17, .865, .017, n=6)
    bedding(m, 'blanc', 1.7, .3, 'rose', 2, second='rose')


@item
def pallet_bed(m):
    for z in (-.7, 0, .7):
        m.box('chene', 0, 0, z, 1.9, .03, .12)
        m.box('chene', 0, .03, z, 1.9, .09, .06)
    for k in range(9):
        m.box('chene', 0, .12, -.88 + k * .22, 1.9, .025, .15)
    for y in (.3, .5, .7):
        m.box('chene', 0, y, .95, 1.9, .14, .03)
    for x in (-.8, .8):
        m.box('chene', x, .1, .97, .08, .8, .03)
    bedding(m, 'jean', 1.6, .145, 'jaune', 2, 1.76)


@item
def platform_bed(m):
    """Lit japonais, très bas, chevets compris."""
    m.soft('noyer', 0, .06, 0, 1.96, .12, 1.96, .012)
    m.box('noir', 0, 0, 0, 1.6, .06, 1.6)
    m.box('noyer', 0, .18, .94, 1.96, .5, .05)
    for k in range(12):
        m.box('chene', -.88 + k * .16, .2, .912, .08, .46, .01)
    bedding(m, 'gris', 1.5, .18, 'nuit', 2, 1.76, 'gris')


@item
def car_bed(m):
    """Le lit voiture des petits."""
    m.soft('rouge', 0, .12, 0, .92, .34, 1.9, .06)
    m.soft('rouge', 0, .4, -.8, .92, .12, .28, .05)
    for x in (-.45, .45):
        for z in (-.58, .58):
            m.lathe('noir', [(0, -.05), (.2, -.05), (.2, .05), (0, .05)], x, .2, z, turn(z=90), 20)
            m.lathe('inox', [(0, -.056), (.1, -.056), (.1, .056), (0, .056)], x, .2, z, turn(z=90), 14)
    for x in (-.28, .28):
        disc(m, 'lumiere', x, .34, -.95, .075)
    m.box('noir', 0, .2, -.955, .4, .07, .01)
    m.soft('blanc', 0, .4, .1, .76, .12, 1.56, .04)
    m.soft('ciel', 0, .5, -.12, .78, .04, 1.1, .018)
    pillow(m, 0, .5, .68, .5)
    m.box('rouge', 0, .62, .93, .86, .05, .16)
    for x in (-.32, .32):
        m.box('rouge', x, .44, .93, .05, .2, .1)


@item
def canopy_bed(m):
    """Lit à baldaquin, voilages et chevets."""
    for x in (-.98, .98):
        for z in (-.94, .94):
            m.box('noyer', x, 0, z, .07, 2.15, .07)
    for z in (-.94, .94):
        m.box('noyer', 0, 2.1, z, 1.96, .07, .07)
    for x in (-.98, .98):
        m.box('noyer', x, 2.1, 0, .07, .07, 1.88)
    m.soft('noyer', 0, .1, 0, 1.9, .22, 1.86, .015)
    m.soft('lin', 0, .3, .9, 1.84, .86, .08, .035)
    bedding(m, 'lin', 1.72, .3, 'emeraude', 2, second='emeraude')
    for x in (-.98, .98):
        for z in (-.86, .86):
            for k in range(3):
                m.soft('blanc', x * .99, .16, z - math.copysign(k * .07, z), .05, 1.95, .06, .024)
            m.box('laiton', x * .99, .95, z - math.copysign(.07, z), .07, .04, .22)
    for x in (-1.25, 1.25):
        m.soft('noyer', x, .16, .7, .42, .34, .4, .015)
        legs(m, 'laiton', .32, .3, .16, .014, .7, x)
        m.lathe('blanc', [(.06, 0), (.08, .1), (.02, .2)], x, .5, .74, n=16)
        m.lathe('lumiere', [(.13, .2), (.09, .38), (0, .38)], x, .5, .74, n=18)


@item
def carved_bed(m):
    """Lit en bois sculpté, couverture en bogolan."""
    m.soft('acajou', 0, .08, 0, 2.02, .26, 1.94, .02)
    m.soft('acajou', 0, 0, .93, 2.1, 1.05, .1, .02)
    m.lathe('acajou', [(0, -.05), (.62, -.05), (.62, .05), (0, .05)], 0, 1.05, .93, turn(x=90), 32, sz=.55)
    for k in range(-2, 3):
        m.lathe('laiton', [(.1, 0), (.08, .012), (.05, .004)], k * .4, .78 if k else .98, .878, turn(x=-90), 20)
    m.soft('acajou', 0, 0, -.96, 2.06, .5, .07, .02)
    bedding(m, 'terre', 1.84, .28, None, 2, 1.8, 'orange')
    for j in range(5):
        for k in range(8):
            x, z = -.77 + k * .22, -.8 + j * .24
            m.flat('blanc', [((x - .07, .5125, z), (x, .5125, z + .06), (x + .07, .5125, z)), ((x - .05, .5125, z), (x + .05, .5125, z), (x, .5125, z - .05))] if (j + k) % 2 else [((x - .08, .5125, z - .012), (x - .08, .5125, z + .012), (x + .08, .5125, z + .012)), ((x - .08, .5125, z - .012), (x + .08, .5125, z + .012), (x + .08, .5125, z - .012))])
    for x in (-1.27, 1.27):
        m.lathe('acajou', [(.16, 0), (.1, .12), (.1, .3), (.19, .44), (.19, .48), (0, .48)], x, 0, .72, n=18)
        m.lathe('osier', [(.05, .48), (.13, .56), (.14, .68), (.06, .8), (0, .8)], x, 0, .72, n=16)


@item
def clothes_rack(m):
    """Portant : les habits se voient."""
    for x in (-.4, .4):
        m.rod('noir', (x, 0, .1), (x, 1.65, .1), .02)
        m.rod('noir', (x, .02, -.16), (x, .02, .36), .02)
    m.rod('noir', (-.4, 1.65, .1), (.4, 1.65, .1), .02)
    m.box('chene', 0, .16, .1, .78, .025, .36)
    for k, color in enumerate(('orange', 'nuit', 'blanc', 'emeraude', 'rubis', 'jean', 'jaune')):
        x = -.31 + k * .103
        m.rod('inox', (x, 1.6, .1), (x, 1.5, .1), .006, 5)
        m.soft(color, x, .82 + .12 * (k % 3), .1, .05, .68 - .12 * (k % 3), .4, .024)
    for x, color in ((-.2, 'cognac'), (.16, 'blanc')):
        for a in (-.06, .06):
            m.soft(color, x + a, .185, .04, .08, .07, .24, .03)


@item
def vanity_small(m):
    """Coiffeuse simple."""
    m.soft('blanc', 0, .62, .16, .88, .14, .42, .012)
    legs(m, 'chene', .76, .32, .62, .018, .16)
    for x in (-.21, .21):
        m.lathe('laiton', [(.016, 0), (.012, .02), (0, .02)], x, .69, -.052, turn(x=-90), 10)
    m.lathe('laiton', [(.29, 0), (.29, .02), (.26, .025)], 0, 1.12, .33, turn(x=-90), 28)
    m.lathe('miroir', [(.26, .015), (0, .016)], 0, 1.12, .33, turn(x=-90), 28)
    m.lathe('rose', [(0, .38), (.17, .38), (.18, .42), (.16, .46), (0, .46)], 0, 0, -.28, n=20)
    for k in range(4):
        a = k * 1.57 + .78
        m.rod('chene', (.16 * math.cos(a), 0, -.28 + .16 * math.sin(a)), (.12 * math.cos(a), .38, -.28 + .12 * math.sin(a)), .014, 6)
    for x, h, color in ((-.32, .12, 'rose'), (-.26, .08, 'laiton'), (.3, .14, 'violet')):
        m.lathe(color, [(.025, 0), (.025, h), (.01, h + .02), (0, h + .03)], x, .76, .18, n=10)


# ---------------------------------------------------------------- Chambre d'enfant

@item
def toy_chest(m):
    m.soft('ciel', 0, .03, .1, .84, .38, .46, .02)
    m.soft('jaune', 0, .41, .31, .86, .44, .035, .014, turn(x=-10))
    for k, color in enumerate(('rouge', 'jaune', 'feuille')):
        m.box(color, -.26 + k * .26, .13, -.136, .17, .17, .012)
    for x, z, r, color in ((-.24, .05, .1, 'rouge'), (.05, .1, .12, 'orange'), (.28, .02, .08, 'violet')):
        m.ball(color, x, .42, z, r)
    m.soft('feuille', -.02, .42, -.06, .13, .13, .13, .02, turn(y=30))


@item
def teddy_bear(m):
    """Le gros nounours."""
    m.ball('cognac', 0, .36, .05, .3, 1.05)
    m.ball('lin', 0, .36, -.08, .2, 1.05)
    m.ball('cognac', 0, .84, .02, .22)
    m.ball('lin', 0, .79, -.15, .1, .8)
    m.ball('noir', 0, .82, -.25, .035, n=8)
    for x in (-1, 1):
        m.ball('cognac', x * .17, 1.02, .04, .085)
        m.ball('noir', x * .08, .9, -.18, .024, n=8)
        m.ball('cognac', x * .3, .5, -.08, .11, 1.4)
        m.ball('cognac', x * .2, .12, -.2, .13)
        m.ball('lin', x * .2, .12, -.3, .075, n=10)
    m.soft('rouge', 0, .6, -.16, .2, .08, .05, .02)


@item
def kids_table(m):
    m.lathe('feuille', [(0, .44), (.32, .44), (.33, .46), (.32, .48), (0, .48)], 0, 0, .02, n=26)
    for k in range(3):
        a = k * 2.094 + .4
        m.rod('jaune', (.27 * math.cos(a), 0, .02 + .27 * math.sin(a)), (.2 * math.cos(a), .44, .02 + .2 * math.sin(a)), .022)
    for x, color in ((-.34, 'rouge'), (.34, 'ciel')):
        m.soft(color, x, .24, -.14, .24, .035, .24, .014)
        m.soft(color, x * 1.28, .26, -.14, .03, .24, .22, .012)
        legs(m, 'blanc', .17, .17, .24, .014, -.14, x)
    m.box('blanc', 0, .482, 0, .22, .003, .3, turn(y=12))
    for k, color in enumerate(('rouge', 'ciel', 'jaune')):
        m.rod(color, (.16 + k * .025, .49, -.06), (.2 + k * .025, .49, .08), .008, 6)


@item
def bookcase_house(m):
    """La bibliothèque en forme de maison."""
    for x in (-.4, .4):
        m.box('blanc', x, 0, .2, .03, 1.05, .3)
    for y in (.02, .36, .7, 1.04):
        m.box('blanc', 0, y, .2, .8, .025, .3)
    for x, angle in ((-.215, 45), (.215, -45)):
        m.box('rose', x, 1.235, .2, .64, .035, .34, turn(z=angle))
    rng = np.random.default_rng(12)
    for y in (.045, .385, .725):
        x = -.36
        while x < .16:
            w = rng.uniform(.03, .055)
            m.box(('rouge', 'ciel', 'jaune', 'feuille', 'violet')[rng.integers(5)], x + w / 2, y, .2, w * .9, rng.uniform(.18, .27), .2)
            x += w
        m.ball(('orange', 'neon', 'rose')[int(y * 3) % 3], .28, y + .07, .16, .07, n=10)


# ---------------------------------------------------------------- Bureau

@item
def filing_cabinet(m):
    m.soft('gris', 0, .02, .14, .46, 1.24, .52, .012)
    for k in range(4):
        y = .06 + k * .3
        m.box('blanc', 0, y, -.127, .42, .27, .012)
        m.box('noir', 0, y + .16, -.145, .14, .02, .025)
        m.box('jaune', 0, y + .2, -.136, .08, .035, .004)
    m.lathe('orange', [(.07, 0), (.09, .12), (0, .12)], 0, 1.26, .14, n=14)
    for k in range(7):
        m.leaf('plante', (0, 1.37, .14), k * .9, .2, .05, .24, .12)


@item
def printer_stand(m):
    m.soft('chene', 0, .1, .12, .6, .42, .46, .012)
    legs(m, 'noir', .5, .36, .1, .016, .12)
    m.box('blanc', 0, .14, -.117, .54, .34, .012)
    m.soft('graphite', 0, .52, .12, .46, .2, .38, .025)
    m.box('noir', 0, .58, -.075, .34, .04, .012)
    m.box('blanc', 0, .54, -.14, .24, .006, .16)
    m.box('blanc', 0, .7, .3, .24, .22, .01, turn(x=14))
    m.box('neon', .14, .665, -.075, .08, .025, .006)


@item
def whiteboard(m):
    """Au mur : les objectifs de la semaine."""
    m.box('inox', 0, 1.12, .47, .92, .66, .02)
    m.box('blanc', 0, 1.14, .457, .87, .61, .008)
    for k, (w, color) in enumerate(((.5, 'ciel'), (.36, 'noir'), (.44, 'noir'), (.28, 'rouge'))):
        m.box('feuille' if k < 2 else 'gris', -.36, 1.62 - k * .11, .451, .035, .035, .002)
        m.box(color, -.3 + w / 2, 1.63 - k * .11, .451, w, .014, .002)
    for k, h in enumerate((.06, .1, .15, .22)):
        m.box('orange', .16 + k * .07, 1.2, .451, .05, h, .002)
    m.box('inox', 0, 1.1, .44, .5, .02, .05)
    for x, color in ((-.12, 'rouge'), (0, 'ciel'), (.1, 'noir')):
        m.rod(color, (x, 1.13, .44), (x + .08, 1.13, .44), .009, 6)


# ---------------------------------------------------------------- Salle de bain

@item
def clawfoot_bath(m):
    """Baignoire ancienne sur pieds."""
    m.lathe('blanc', [(.3, .14), (.38, .3), (.42, .56), (.45, .6), (.42, .62)], 0, 0, 0, n=28, sx=2.05)
    m.lathe('eau', [(0, .5), (.38, .5)][::-1], n=28, sx=2.05)
    m.lathe('blanc', [(.41, .5), (.42, .62)][::-1], n=28, sx=2.05)
    m.lathe('blanc', [(0, .13), (.3, .14)], n=28, sx=2.05)
    for x in (-.52, .52):
        for z in (-.22, .22):
            m.lathe('laiton', [(.05, 0), (.03, .06), (.05, .16), (.03, .22)], x, 0, z, n=10)
    m.rod('laiton', (.7, 0, .36), (.7, .86, .36), .016)
    m.rod('laiton', (.7, .86, .36), (.6, .86, .16), .016)
    m.rod('laiton', (.6, .86, .16), (.6, .78, .14), .016)
    for x, z, r in ((-.3, .1, .07), (-.18, -.06, .06), (-.42, -.04, .05)):
        m.ball('mousse', x, .52, z, r, .6, 10)


@item
def vessel_basin(m):
    """Vasque ronde posée sur un vieux bois."""
    m.soft('noyer', 0, .62, .2, .94, .08, .48, .015)
    m.soft('noyer', 0, .16, .2, .86, .04, .42, .012)
    for x in (-.42, .42):
        m.box('noir', x, 0, .02, .035, .66, .035)
        m.box('noir', x, 0, .4, .035, .66, .035)
    m.lathe('terre', [(.1, .7), (.2, .78), (.23, .86), (.22, .86), (.17, .78), (0, .76)], 0, 0, .18, n=24)
    m.rod('noir', (0, .7, .42), (0, 1.02, .42), .014)
    m.rod('noir', (0, 1.02, .42), (0, .99, .24), .014)
    m.lathe('noir', [(.33, 0), (.33, .02), (.3, .025)], 0, 1.5, .42, turn(x=-90), 30)
    m.lathe('miroir', [(.3, .015), (0, .016)], 0, 1.5, .42, turn(x=-90), 30)
    for k, color in enumerate(('blanc', 'orange', 'blanc')):
        m.soft(color, -.2, .2 + k * .07, .2, .3, .065, .26, .025)
    m.lathe('osier', [(.1, 0), (.14, .1), (.13, .22), (.1, .22)], .22, .2, .2, n=16)


@item
def towel_ladder(m):
    for x in (-.24, .24):
        m.rod('chene', (x, 0, .1), (x, 1.75, .44), .022)
    for k, color in enumerate((None, 'orange', None, 'blanc', 'ciel')):
        y, z = .3 + k * .32, .16 + k * .062
        m.rod('chene', (-.24, y, z), (.24, y, z), .016)
        if color:
            m.soft(color, .02, y - .3, z - .015, .36, .32, .05, .02)


@item
def laundry_basket(m):
    m.lathe('osier', [(.17, 0), (.21, .3), (.22, .52), (.2, .52), (.19, .3), (0, .28)], n=20)
    for y in (.12, .26, .4, .5):
        m.lathe('chene', [(.185 + y * .07, y - .008), (.195 + y * .07, y), (.185 + y * .07, y + .008)], n=20)
    m.soft('blanc', -.04, .4, 0, .24, .16, .2, .06, turn(y=20))
    m.soft('ciel', .06, .44, .04, .2, .14, .18, .05, turn(y=-30))


# ---------------------------------------------------------------- Cuisine

@item
def kitchen_cart(m):
    """Desserte à roulettes."""
    for x in (-.36, .36):
        for z in (-.18, .22):
            m.rod('noir', (x, .06, z), (x, .84, z), .016)
            m.ball('noir', x, .035, z, .035, n=8)
    for y in (.16, .48):
        m.box('noir', 0, y, .02, .74, .02, .42)
    m.soft('chene', 0, .84, .02, .82, .045, .48, .012)
    for k, color in enumerate(('rouge', 'jaune', 'feuille', 'orange')):
        m.lathe(color, [(.05, 0), (.05, .13), (0, .13)], -.24 + k * .15, .5, .02, n=12)
        m.lathe('chene', [(.052, .13), (.052, .15), (0, .15)], -.24 + k * .15, .5, .02, n=12)
    m.lathe('inox', [(0, 0), (.13, 0), (.14, .14), (.13, .14)], -.15, .18, .02, n=18)
    m.lathe('ciel', [(0, 0), (.08, 0), (.15, .08), (.14, .08)], .12, .885, .02, n=18)
    for k, color in enumerate(('orange', 'jaune', 'orange')):
        m.ball(color, .12 + .06 * math.cos(k * 2.1), .96, .02 + .06 * math.sin(k * 2.1), .05, n=8)


@item
def spice_shelf(m):
    """Étagère à épices, au mur."""
    m.box('chene', 0, 1.35, .47, .84, .56, .02)
    for y in (1.38, 1.62):
        m.box('chene', 0, y, .39, .84, .025, .16)
        for k in range(6):
            tint = ('rouge', 'jaune', 'emeraude', 'orange', 'terre', 'brique')[(k + int(y * 3)) % 6]
            m.lathe(tint, [(.042, 0), (.042, .1), (0, .1)], -.33 + k * .132, y + .025, .39, n=10)
            m.lathe('blanc', [(.044, .1), (.044, .125), (0, .125)], -.33 + k * .132, y + .025, .39, n=10)
    for k, x in enumerate((-.24, 0, .24)):
        m.rod('inox', (x, 1.33, .4), (x, 1.14, .4), .008, 5)
        if k == 1:
            m.lathe('inox', [(0, -.01), (.05, 0), (0, .012)], x, 1.1, .4, turn(x=90), 14)
        else:
            m.box('chene' if k else 'inox', x, 1.04, .4, .05, .1, .012)


# ---------------------------------------------------------------- Décoration : tableaux

def frame(m, w, h, y, tint='noyer', back='blanc', x=0., border=.03):
    m.box(tint, x, y, .465, w, h, .03)
    m.box(back, x, y + border, .447, w - border * 2, h - border * 2, .006)
    return .443


def dot(m, color, x, y, z, r, sx=1., n=18):
    m.lathe(color, [(r, 0), (r, .002), (0, .002)], x, y, z, turn(x=-90), n, sx=sx)


@item
def art_abstract(m):
    z = frame(m, .9, .9, 1.12, 'noir', 'lin')
    dot(m, 'brique', -.12, 1.66, z, .24)
    dot(m, 'jaune', .2, 1.42, z - .003, .15)
    m.box('nuit', -.18, 1.24, z - .005, .26, .34, .002, turn(z=14))
    m.box('emeraude', .22, 1.62, z - .006, .1, .3, .002, turn(z=-28))
    for k in range(4):
        m.box('noir', -.06 + k * .09, 1.2 + k * .035, z - .009, .012, .5 - k * .06, .002, turn(z=-18))
    dot(m, 'blanc', -.12, 1.66, z - .008, .07)


@item
def art_portrait(m):
    """Portrait d'une femme au foulard."""
    z = frame(m, .72, .96, 1.06, 'laiton', 'emeraude')
    dot(m, 'jaune', 0, 1.6, z, .28)
    m.box('rubis', 0, 1.09, z - .003, .52, .16, .002)
    dot(m, 'rubis', 0, 1.24, z - .003, .145, 1.75)
    m.box('marron', 0, 1.36, z - .006, .1, .12, .002)
    dot(m, 'marron', 0, 1.56, z - .007, .13)
    m.box('marron', 0, 1.44, z - .007, .17, .1, .002)
    dot(m, 'orange', 0, 1.72, z - .01, .17, 1.1)
    dot(m, 'orange', .13, 1.82, z - .011, .08)
    for k in range(3):
        m.box('nuit', 0, 1.65 + k * .05, z - .014, .3 - k * .04, .014, .002, turn(z=8))
    for x in (-.045, .045):
        m.box('noir', x, 1.555, z - .012, .04, .012, .002)
    m.box('rouge', 0, 1.475, z - .012, .06, .018, .002)
    for x in (-.135, .135):
        dot(m, 'laiton', x, 1.44, z - .012, .035)


@item
def art_lagoon(m):
    """La lagune au soir, pirogue et palmiers."""
    z = frame(m, .94, .64, 1.28, 'chene', 'soir')
    m.box('orange', 0, 1.52, z, .88, .1, .002)
    dot(m, 'lumiere', .16, 1.6, z - .003, .1)
    m.box('lagune', 0, 1.31, z - .004, .88, .23, .002)
    for w, y in ((.2, 1.49), (.14, 1.45), (.08, 1.41)):
        m.box('soir', .16, y, z - .007, w, .012, .002)
    m.soft('noir', -.16, 1.37, z - .008, .34, .035, .004, .002)
    m.box('noir', -.2, 1.39, z - .008, .03, .1, .002)
    dot(m, 'noir', -.2, 1.505, z - .008, .022, n=10)
    m.box('noir', -.14, 1.36, z - .009, .008, .2, .002, turn(z=20))
    m.box('noir', -.36, 1.4, z - .008, .018, .34, .002, turn(z=-6))
    for angle in (-160, -120, -60, -20, 20, 160):
        a = math.radians(angle)
        m.box('noir', -.34 + .06 * math.cos(a), 1.73 + .06 * math.sin(a), z - .009, .13, .018, .002, turn(z=angle))


@item
def art_wax(m):
    """Trois carrés de pagne sous verre."""
    sets = (('orange', 'nuit', 'jaune'), ('ciel', 'blanc', 'orange'), ('feuille', 'jaune', 'rouge'))
    for k, (a, b, c) in enumerate(sets):
        y = 1.02 + k * .37
        z = frame(m, .34, .34, y, 'noir', a)
        for i in range(3):
            for j in range(3):
                x0, y0 = (i - 1) * .09, y + .17 + (j - 1) * .09
                dot(m, b, x0, y0, z, .038, n=14)
                dot(m, c, x0, y0, z - .003, .018, n=10)


@item
def art_triptych(m):
    """Une photo du plateau, en trois panneaux."""
    rng = np.random.default_rng(21)
    for k in range(3):
        cx = (k - 1) * .62
        m.box('noir', cx, 1.12, .465, .58, .84, .03)
        m.box('ciel', cx, 1.13, .447, .56, .82, .006)
        m.box('soir', cx, 1.13, .444, .56, .42, .002)
        m.box('lagune', cx, 1.13, .441, .56, .16, .002)
        x = cx - .27
        while x < cx + .2:
            w = rng.uniform(.05, .1)
            h = rng.uniform(.12, .5)
            m.box('tour', x + w / 2, 1.28, .438, w * .94, h, .002)
            for j in range(int(h / .05)):
                if rng.random() < .6:
                    m.box('lumiere', x + w * rng.uniform(.25, .7), 1.3 + j * .05, .435, .014, .014, .002)
            x += w
    m.box('blanc', 0, 1.26, .436, 1.8, .018, .002)


@item
def framed_jersey(m):
    """Le maillot encadré."""
    z = frame(m, .8, .92, 1.06, 'noir', 'blanc')
    m.box('orange', 0, 1.2, z, .42, .56, .002)
    for x, angle in ((-.25, 35), (.25, -35)):
        m.box('orange', x, 1.55, z, .16, .24, .002, turn(z=angle))
    m.box('blanc', 0, 1.72, z - .003, .14, .05, .002)
    m.box('feuille', 0, 1.7, z - .003, .16, .02, .002)
    m.box('blanc', -.06, 1.36, z - .004, .035, .2, .002)
    for y in (1.36, 1.45, 1.54):
        m.box('blanc', .06, y, z - .004, .09, .03, .002)
    for x in (.03, .09):
        m.box('blanc', x, 1.38, z - .004, .025, .18, .002)
    m.box('laiton', 0, 1.105, z - .003, .24, .04, .002)


def mask(m, x, y, s, wood, paint):
    """Un masque en bois, au mur."""
    m.lathe(wood, [(.0, -.24 * s), (.08 * s, -.2 * s), (.13 * s, -.02 * s), (.13 * s, .1 * s), (.09 * s, .2 * s), (0, .24 * s)], x, y, .46, n=18, sz=.62)
    front = .46 - .13 * s * .62
    m.box(wood, x, y - .06 * s, front - .012, .03 * s, .15 * s, .04)
    for side in (-1, 1):
        m.box('noir', x + side * .055 * s, y + .04 * s, front + .004, .055 * s, .02 * s, .02, turn(z=side * 8))
        m.box(paint, x + side * .07 * s, y - .06 * s, front + .012, .03 * s, .012 * s, .02)
        m.box(paint, x + side * .07 * s, y - .09 * s, front + .018, .03 * s, .012 * s, .02)
    m.box('noir', x, y - .13 * s, front + .012, .055 * s, .028 * s, .025)
    m.box(paint, x, y + .1 * s, front + .004, .018 * s, .09 * s, .02)


@item
def wall_mask(m):
    mask(m, 0, 1.55, 1.7, 'noyer', 'blanc')
    for side in (-1, 1):
        points = [(side * .14, 1.88), (side * .24, 2.02), (side * .2, 2.18), (side * .06, 2.22)]
        for a, b in zip(points, points[1:]):
            m.rod('noyer', (a[0], a[1], .45), (b[0], b[1], .45), .03)


@item
def mask_trio(m):
    """Trois masques : grand, moyen, petit."""
    mask(m, -.27, 1.6, 1.15, 'acajou', 'jaune')
    mask(m, .05, 1.74, 1., 'noir', 'rouge')
    mask(m, .3, 1.46, .9, 'cognac', 'blanc')
    for k in range(9):
        a = math.radians(20 + k * 17.5)
        m.rod('osier', (.05 + .1 * math.cos(a), 1.9 + .06 * math.sin(a), .47), (.05 + .19 * math.cos(a), 1.94 + .16 * math.sin(a), .47), .008, 5)


@item
def basket_wall(m):
    """Paniers tressés accrochés au mur."""
    for x, y, r, a, b in ((-.22, 1.72, .24, 'osier', 'nuit'), (.22, 1.8, .18, 'lin', 'brique'), (.16, 1.42, .2, 'osier', 'emeraude'), (-.2, 1.3, .15, 'lin', 'nuit')):
        for k, t in enumerate((1, .8, .6, .4, .2)):
            m.lathe(a if k % 2 == 0 else b, [(r * t, .012 * (5 - k)), (max(0, r * (t - .2)), .012 * (4 - k) )], x, y, .485, turn(x=-90), 24)
        for k in range(8):
            c = k * math.pi / 4
            m.box(b, x + r * .9 * math.cos(c), y + r * .9 * math.sin(c) - .015, .424, .03, .03, .004)


@item
def wood_panel(m):
    """Panneau de tasseaux, éclairé derrière."""
    m.box('noir', 0, .3, .488, .98, 1.95, .014)
    for k in range(14):
        m.box('noyer', -.455 + k * .07, .3, .465, .042, 1.95, .035)
    for x in (-.49, .49):
        m.box('lumiere', x, .3, .48, .012, 1.95, .02)


@item
def neon_sign(m):
    """« BABI » en néon."""
    def stroke(x0, y0, x1, y1):
        m.rod('neon', (x0, y0, .43), (x1, y1, .43), .013, 6)
    y, h = 1.45, .26
    x = -.42
    for letter in 'BABI':
        if letter == 'B':
            stroke(x, y, x, y + h)
            for a, b in ((0, .5), (.5, 1)):
                stroke(x, y + a * h, x + .11, y + a * h)
                stroke(x + .11, y + a * h, x + .16, y + (a + .13) * h)
                stroke(x + .16, y + (a + .13) * h, x + .16, y + (b - .13) * h)
                stroke(x + .16, y + (b - .13) * h, x + .11, y + b * h)
                stroke(x + .11, y + b * h, x, y + b * h)
            x += .25
        elif letter == 'A':
            stroke(x, y, x + .1, y + h)
            stroke(x + .1, y + h, x + .2, y)
            stroke(x + .04, y + h * .4, x + .16, y + h * .4)
            x += .27
        else:
            stroke(x, y, x, y + h)
    for a, b in (((-.46, 1.36), (.4, 1.36)), ((-.46, 1.8), (.4, 1.8))):
        m.rod('orange', (a[0], a[1], .43), (b[0], b[1], .43), .012, 6)
    for x in (-.4, .34):
        for z in (1.36, 1.8):
            m.rod('noir', (x, z, .43), (x, z, .49), .008, 5)


@item
def wall_shelf(m):
    for y, x, w in ((1.75, -.08, .74), (1.35, .08, .74)):
        m.box('chene', x, y, .39, w, .03, .18)
        for a in (-.28, .28):
            m.box('noir', x + a, y - .08, .47, .02, .08, .02)
    m.lathe('blanc', [(.04, 0), (.05, .07), (0, .07)], -.3, 1.78, .39, n=12)
    for k in range(6):
        m.leaf('feuille', (-.3, 1.85, .39), k * 1.05, .14, .04, .06, .16)
    for k, color in enumerate(('rouge', 'nuit', 'jaune', 'blanc')):
        m.box(color, .02 + k * .045, 1.78, .39, .038, .2 - .02 * (k % 3), .13)
    m.lathe('orange', [(.03, 0), (.06, .06), (.03, .14), (.035, .16)], -.12, 1.38, .39, n=12)
    m.box('noir', .16, 1.38, .42, .17, .22, .015, turn(x=8))
    m.box('ciel', .16, 1.395, .41, .14, .19, .004, turn(x=8))
    m.ball('laiton', .36, 1.42, .39, .045, n=10)


# ---------------------------------------------------------------- Décoration : statues, vases, objets

@item
def elephant_statue(m):
    m.soft('noyer', 0, 0, 0, .86, .3, .5, .015)
    elephant(m, 'graphite', -.04, .3, .74, 1)
    m.box('laiton', 0, .12, -.255, .22, .07, .006)


@item
def giraffe_statue(m):
    """Deux girafes de bois, la grande et la petite."""
    for x, z, s in ((-.14, .1, 1.), (.2, -.1, .66)):
        for a in (-.07, .07):
            for b in (-.05, .05):
                m.rod('cognac', (x + a * s, 0, z + b * s), (x + a * s * .8, .72 * s, z + b * s * .7), .022 * s, 6)
        m.lathe('cognac', [(0, -.15 * s), (.09 * s, -.1 * s), (.1 * s, .08 * s), (0, .15 * s)], x, .78 * s, z, turn(z=80), 12)
        m.lathe('cognac', [(.07 * s, 0), (.035 * s, .5 * s), (.04 * s, .85 * s)], x + .1 * s, .8 * s, z, turn(z=-8), 10)
        m.lathe('cognac', [(0, -.1 * s), (.03 * s, -.07 * s), (.05 * s, .03 * s), (0, .07 * s)], x + .25 * s, 1.67 * s, z, turn(z=70), 10)
        for b in (-.02, .02):
            m.rod('noyer', (x + .2 * s, 1.7 * s, z + b * s), (x + .19 * s, 1.79 * s, z + b * s), .008 * s, 5)
        rng = np.random.default_rng(5)
        for _ in range(16):
            t, c = rng.uniform(.1, .8), rng.uniform(0, 6.28)
            r = (.07 - .035 * t / .5 if t < .5 else .036) * s
            m.ball('noyer', x + (.1 + .14 * t) * s + r * math.cos(c), (.8 + t) * s, z + r * math.sin(c), .016 * s, n=5)


@item
def couple_statue(m):
    """Un couple enlacé, en bronze."""
    m.soft('noir', 0, 0, 0, .44, .7, .44, .012)
    m.box('laiton', 0, .36, -.225, .16, .06, .006)
    for x, lean, tall in ((-.07, -5, 1.), (.07, 6, .93)):
        rot = turn(z=lean)
        m.lathe('cognac', [(.085, 0), (.06, .12), (.05, .3), (.075, .42), (.05, .55), (.07, .68), (.025, .76), (.022, .8)], x, .7, 0, rot, 14, 1, .8)
        p = rot @ np.array([0, .87 * tall, 0])
        m.ball('cognac', x + p[0], .7 + p[1], 0, .052, 1.25, 12)
    for z in (-.05, .05):
        m.rod('cognac', (-.1, 1.34, z), (.1, 1.22, z * 1.4), .018)
        m.rod('cognac', (.12, 1.32, z), (-.08, 1.16, z * 1.4), .018)


@item
def bust(m):
    """Un buste de reine, sur sa colonne."""
    m.lathe('marbre', [(.2, 0), (.2, .06), (.15, .1), (.14, .8), (.19, .86), (.19, .92), (0, .92)], n=20)
    m.lathe('laiton', [(.13, .92), (.16, 1.), (.17, 1.08), (.06, 1.18), (.05, 1.28), (.09, 1.34), (.115, 1.44), (.1, 1.54), (0, 1.58)], n=20, sz=.86)
    m.lathe('laiton', [(.1, 1.5), (.13, 1.58), (.11, 1.68), (.06, 1.76), (0, 1.78)], 0, 0, .03, n=18)
    m.box('laiton', 0, 1.41, -.1, .028, .06, .03)
    for x in (-.115, .115):
        m.lathe('laiton', [(.035, -.006), (.042, 0), (.035, .006)], x, 1.34, 0, turn(z=90), 14)
    for y in (1.19, 1.22, 1.25):
        m.lathe('emeraude', [(.055, y - .01), (.066, y), (.055, y + .01)], n=16, sz=.9)


@item
def pottery_trio(m):
    for x, z, s, a, b in ((-.2, .12, 1.1, 'brique', 'noir'), (.2, .06, .8, 'terre', 'blanc'), (.02, -.22, .52, 'orange', 'nuit')):
        profile = [(0, 0), (.12, 0), (.21, .2), (.22, .36), (.13, .54), (.09, .62), (.12, .68), (.1, .68)]
        m.lathe(a, [(r * s, h * s) for r, h in profile], x, 0, z, n=22)
        for h, r in ((.3, .224), (.36, .224), (.42, .2)):
            m.lathe(b, [((r - .004) * s, (h - .012) * s), ((r + .003) * s, h * s), ((r - .01) * s, (h + .012) * s)], x, 0, z, n=22)


@item
def tall_vase(m):
    """Grand vase et herbes de la pampa."""
    m.lathe('blanc', [(0, 0), (.13, 0), (.19, .16), (.17, .4), (.08, .62), (.07, .74), (.1, .8), (.08, .8)], n=24)
    rng = np.random.default_rng(9)
    for k in range(11):
        a, r = k * .571 * 2, rng.uniform(.1, .28)
        top = np.array((r * math.cos(a), rng.uniform(1.35, 1.7), r * math.sin(a)))
        foot = np.array((.03 * math.cos(a), .76, .03 * math.sin(a)))
        m.rod('chene', foot, top, .006, 5)
        up = (top - foot) / np.linalg.norm(top - foot)
        for t in range(5):
            p = top - up * (.05 * t)
            m.ball('lin', *p, .026 + .009 * math.sin(t * .8), 1.3, 7)


@item
def candle_set(m):
    m.soft('noyer', 0, .4, 0, .6, .03, .32, .01)
    legs(m, 'noir', .48, .22, .4, .012)
    for x, z, h, r in ((-.17, .04, .28, .045), (-.05, -.05, .18, .05), (.08, .05, .34, .04), (.18, -.03, .12, .055)):
        m.lathe('laiton', [(r + .02, 0), (r + .02, .012), (0, .012)], x, .43, z, n=16)
        m.lathe('blanc', [(r, .01), (r, h), (r * .7, h - .008), (0, h - .01)], x, .43, z, n=16)
        m.rod('noir', (x, .43 + h - .01, z), (x, .43 + h + .015, z), .004, 5)
        m.lathe('lumiere', [(0, 0), (.014, .02), (.008, .045), (0, .065)], x, .43 + h + .008, z, n=8)


@item
def globe(m):
    m.lathe('noyer', [(.2, 0), (.2, .03), (.04, .07), (.03, .5), (.06, .56), (0, .56)], n=20)
    m.lathe('laiton', [(.32, -.012), (.335, 0), (.32, .012)], 0, .9, 0, turn(x=90, y=20), 30)
    m.ball('lagune', 0, .9, 0, .29, n=24)
    rng = np.random.default_rng(14)
    for a, b, r in ((.2, .1, .13), (.5, -.25, .1), (.0, .45, .11), (1.6, .3, .13), (2.2, .1, .1), (3.3, .35, .15), (3.7, -.1, .1), (4.6, .2, .12), (5.3, -.35, .09)):
        d = np.array((math.cos(b) * math.cos(a), math.sin(b), math.cos(b) * math.sin(a)))
        for _ in range(5):
            e = d + rng.normal(0, .12, 3)
            e /= np.linalg.norm(e)
            m.ball('feuille', *(np.array((0, .9, 0)) + e * .262), r * .36, n=8)
    m.rod('laiton', (.1, .57, 0), (.12, .6, 0), .03)


@item
def room_screen(m):
    """Paravent en trois panneaux tressés."""
    for x, z, angle in ((-.6, .12, 18), (0, .12, -18), (.6, .12, 18)):
        rot = turn(y=angle)
        for a in (-.29, .29):
            p = rot @ np.array([a, 0, 0])
            m.box('noyer', x + p[0], 0, z + p[2], .035, 1.75, .035, rot)
        for y in (.12, .9, 1.7):
            m.box('noyer', x, y, z, .58, .035, .03, rot)
        for y0 in (.155, .935):
            m.box('lin', x, y0, z, .54, .745 if y0 < .5 else .765, .008, rot)
            for k in range(-3, 4):
                p = rot @ np.array([k * .075, 0, -.007])
                m.box('osier', x + p[0], y0, z + p[2], .012, .74, .004, rot)


@item
def guitar_stand(m):
    m.rod('noir', (-.14, .02, -.1), (0, .4, .12), .014)
    m.rod('noir', (.14, .02, -.1), (0, .4, .12), .014)
    m.rod('noir', (0, .02, .28), (0, .95, .12), .014)
    lean = turn(x=10)
    for y, r in ((.32, .2), (.6, .15)):
        m.lathe('orange', [(0, -.045), (r, -.045), (r, .045), (0, .045)], 0, y, -.02 + (y - .3) * .18, lean @ turn(x=90), 26)
        m.lathe('noyer', [(r + .003, -.04), (r + .003, .04)], 0, y, -.02 + (y - .3) * .18, lean @ turn(x=90), 26)
    dot(m, 'noir', 0, .5, -.036, .05)
    m.box('noyer', 0, .7, .095, .05, .52, .025, lean)
    m.box('noir', 0, 1.2, .155, .075, .15, .02, lean)
    m.box('noir', 0, .26, -.075, .12, .025, .015, lean)
    for k in range(4):
        m.box('chrome', -.015 + k * .01, .28, .025, .002, .92, .002, lean)


@item
def indoor_fountain(m):
    """Fontaine d'intérieur : trois vasques et des galets."""
    m.lathe('graphite', [(.4, 0), (.42, .12), (.4, .2), (.36, .2), (.34, .12), (0, .1)], n=26)
    m.lathe('eau', [(.36, .17), (0, .172)], n=26)
    rng = np.random.default_rng(4)
    for _ in range(16):
        a, r = rng.uniform(0, 6.28), rng.uniform(.14, .32)
        m.ball('gris' if rng.random() < .6 else 'blanc', r * math.cos(a), .18, r * math.sin(a), rng.uniform(.03, .05), .6, 7)
    for y, r, x in ((.5, .2, .06), (.78, .15, -.06), (1.02, .1, .04)):
        m.lathe('graphite', [(.03, y - .3), (.04, y - .08), (r, y), (r - .02, y), (0, y - .03)], x * .4, 0, .06, n=20)
        m.lathe('eau', [(r - .02, y - .006), (0, y - .005)], x * .4, 0, .06, n=20)
        m.box('eau', x * .4, y - .26, .06 - r * .98, .06, .26, .008)


# ---------------------------------------------------------------- Plantes

def pot(m, color, r, h, x=0, z=0):
    m.lathe(color, [(0, 0), (r * .72, 0), (r, h), (r * .92, h), (r * .9, h - .03), (0, h - .03)], x, 0, z, n=20)
    m.lathe('terre', [(r * .9, h - .025), (0, h - .02)], x, 0, z, n=20)


@item
def monstera(m):
    pot(m, 'blanc', .2, .34)
    rng = np.random.default_rng(1)
    for k in range(13):
        a, r, y = k * 2.4, .12 + .22 * (k / 13), .6 + .06 * k
        tip = np.array((r * math.cos(a), y, r * math.sin(a)))
        m.rod('plante', (.02 * math.cos(a), .32, .02 * math.sin(a)), tip, .009, 5)
        d, side, s = np.array((math.cos(a), -.25, math.sin(a))), np.array((-math.sin(a), 0, math.cos(a))), rng.uniform(.13, .19)
        for u in (-1, 1):
            for f0, f1, g in ((0, .3, 1.), (.34, .62, 1.05), (.66, 1.05, .62)):
                p, q = tip + d * s * 1.5 * f0, tip + d * s * 1.5 * f1
                e, f = q + side * u * s * g - np.array((0, .02, 0)), p + side * u * s * (g * .8)
                color = 'feuille' if k % 3 else 'plante'
                m.flat(color, [(p, q, e), (p, e, f), (p, e, q), (p, f, e)])


@item
def snake_plant(m):
    pot(m, 'laiton', .17, .28)
    for k in range(12):
        a, r = k * 2.4, .03 + .008 * k
        x, z, h = r * math.cos(a), r * math.sin(a), .55 + .42 * ((k * 5) % 7) / 7
        for color, w in (('jaune', .036), ('plante', .026)):
            s, c = math.sin(a + 1) * w, math.cos(a + 1) * w
            lean = np.array((math.cos(a), 0, math.sin(a))) * .1
            p = [np.array((x - s, .25, z - c)), np.array((x + s, .25, z + c)), np.array((x + s, .25 + h * .7, z + c)) + lean * .6, np.array((x - s, .25 + h * .7, z - c)) + lean * .6, np.array((x, .25 + h, z)) + lean]
            off = np.array((math.cos(a), 0, math.sin(a))) * (.003 if color == 'plante' else 0)
            for o in ((off, -off) if color == 'plante' else (off,)):
                q = [v + o for v in p]
                m.flat(color, [(q[0], q[1], q[2]), (q[0], q[2], q[3]), (q[3], q[2], q[4]), (q[0], q[2], q[1]), (q[0], q[3], q[2]), (q[3], q[4], q[2])])


@item
def cactus(m):
    pot(m, 'brique', .19, .3)
    def arm(x, z, y0, y1, r):
        m.lathe('plante', [(r * .9, y0), (r, y0 + .1), (r, y1 - r), (r * .7, y1 - r * .3), (0, y1)], x, 0, z, n=12)
        for k in range(8):
            a = k * math.pi / 4
            m.rod('feuille', (x + r * math.cos(a), y0 + .06, z + r * math.sin(a)), (x + r * math.cos(a), y1 - r, z + r * math.sin(a)), .007, 4)
    arm(0, 0, .27, 1.35, .085)
    for side, y, top in ((-1, .7, 1.12), (1, .55, .95)):
        m.rod('plante', (0, y, 0), (side * .22, y + .04, 0), .055, 10)
        arm(side * .22, 0, y, top, .055)
    m.ball('rose', 0, 1.37, 0, .04, n=8)


@item
def banana_plant(m):
    pot(m, 'osier', .24, .36)
    for x, z, h, s in ((0, .02, 1.05, 1.), (.1, -.08, .6, .7)):
        m.lathe('feuille', [(.055 * s, .3), (.04 * s, h)], x, 0, z, n=10)
        for k in range(8 if s == 1 else 5):
            a = k * 2.4
            m.leaf('feuille' if k % 2 else 'plante', (x, h - .12 + .03 * k, z), a, .5 * s, .2 * s, .5 * s, .55 * s)


@item
def bonsai(m):
    m.soft('noyer', 0, .5, 0, .5, .03, .34, .01)
    legs(m, 'noyer', .4, .24, .5, .014)
    m.soft('nuit', 0, .53, 0, .34, .08, .22, .02)
    m.box('terre', 0, .605, 0, .3, .012, .18)
    points = [(0, .61, 0), (.05, .72, .01), (-.02, .82, 0), (.06, .93, 0)]
    for k, (a, b) in enumerate(zip(points, points[1:])):
        m.rod('marron', a, b, .026 - .006 * k)
    m.rod('marron', (.04, .74, 0), (.16, .8, .02), .012)
    m.rod('marron', (-.01, .82, 0), (-.13, .88, 0), .011)
    for x, y, r in ((.18, .82, .09), (-.15, .91, .1), (.06, .98, .12), (0, .94, .08)):
        m.ball('plante', x, y, 0, r, .55, 12)
        m.ball('feuille', x + .01, y + .02, -.02, r * .8, .5, 10)


@item
def hanging_plant(m):
    """Suspendue au plafond."""
    for k in range(3):
        a = k * 2.094
        m.rod('lin', (0, 2.48, 0), (.13 * math.cos(a), 2.06, .13 * math.sin(a)), .005, 5)
    m.lathe('blanc', [(0, 1.92), (.1, 1.93), (.15, 2.06), (.13, 2.06), (0, 2.04)], n=18)
    rng = np.random.default_rng(2)
    for k in range(12):
        a, p = k * .524, np.array((.12 * math.cos(k * .524), 2.06, .12 * math.sin(k * .524)))
        length = rng.uniform(.4, .9)
        for t in range(int(length / .09)):
            q = p + np.array((.02 * math.cos(a) * (3 - t), -.09, .02 * math.sin(a) * (3 - t)))
            m.rod('plante', p, q, .004, 4)
            m.leaf('feuille' if t % 2 else 'plante', q, a + (1 if t % 2 else -1), .08, .05, .02, .05)
            p = q


# ---------------------------------------------------------------- Lumières

@item
def tripod_lamp(m):
    for k in range(3):
        a = k * 2.094 + .5
        m.rod('chene', (.3 * math.cos(a), 0, .3 * math.sin(a)), (.03 * math.cos(a), 1.2, .03 * math.sin(a)), .018)
    m.lathe('laiton', [(.05, 1.17), (.05, 1.24), (0, 1.24)], n=14)
    m.lathe('lumiere', [(.24, 1.22), (.24, 1.56)], n=26)
    m.lathe('blanc', [(.245, 1.21), (.245, 1.24)], n=26)
    m.lathe('blanc', [(.245, 1.54), (.245, 1.57)], n=26)
    m.lathe('lumiere', [(0, 1.24), (.23, 1.24)][::-1], n=26)


@item
def paper_lamp(m):
    """Lampe en papier, à trois boules."""
    m.lathe('noir', [(.15, 0), (.15, .015), (0, .015)], n=18)
    m.rod('noir', (0, 0, 0), (0, 1.5, 0), .01)
    for y, r in ((.3, .2), (.74, .25), (1.2, .19)):
        m.ball('lumiere', 0, y, 0, r, .92, 18)
        for k in range(-3, 4):
            c = math.sqrt(max(0, 1 - (k / 4) ** 2)) * r
            m.lathe('lin', [(c, y + k * r * .23 - .003), (c + .004, y + k * r * .23), (c, y + k * r * .23 + .003)], n=18)


@item
def wicker_pendant(m):
    """Suspension en osier."""
    m.rod('noir', (0, 2.05, 0), (0, 2.5, 0), .008)
    m.lathe('noir', [(.06, 2.47), (.06, 2.5)], n=14)
    for k in range(20):
        a = k * math.pi / 10
        previous = None
        for r, y in ((.05, 2.12), (.22, 2.06), (.34, 1.92), (.38, 1.76)):
            p = (r * math.cos(a), y, r * math.sin(a))
            if previous:
                m.rod('osier', previous, p, .007, 4)
            previous = p
    for r, y in ((.12, 2.1), (.22, 2.06), (.29, 1.99), (.34, 1.92), (.365, 1.84), (.382, 1.76)):
        m.lathe('osier', [(r - .006, y - .008), (r + .006, y), (r - .006, y + .008)], n=26)
    m.ball('lumiere', 0, 1.92, 0, .07, n=12)


@item
def bogolan_rug(m):
    """Grand tapis aux motifs de bogolan."""
    m.box('terre', 0, 0, 0, 2.94, .016, 1.94)
    m.box('lin', 0, .016, 0, 2.78, .002, 1.78)
    m.box('terre', 0, .018, 0, 2.7, .002, 1.7)
    for j in range(5):
        z = -.68 + j * .34
        m.box('brique' if j % 2 else 'lin', 0, .02, z + .17 if j < 4 else z, 2.6, .0015, .02)
        for k in range(12):
            x, y = -1.2 + k * .218, .0225
            if j % 2:
                m.flat('lin', [((x - .07, y, z), (x, y, z + .08), (x + .07, y, z)), ((x - .07, y, z), (x + .07, y, z), (x, y, z - .08))])
            else:
                for a in (-.03, .03):
                    m.box('lin', x + a, .0205, z, .016, .0015, .14, turn(y=30))


if __name__ == '__main__':
    for name, build in ALL.items():
        if len(sys.argv) == 1 or name in sys.argv[1:]:
            model = Model()
            build(model)
            if name in ON_WALL:
                for part in model.parts.values():
                    part[0] = [points + [0, 0, -.065] for points in part[0]]
            model.save(name)
