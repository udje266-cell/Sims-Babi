"""Les centres commerciaux à plusieurs niveaux : escalators, ascenseur, façades des boutiques, et le pain des supermarchés.

Façades : 6 m de large, l'enseigne au-dessus est posée par le jeu (Outils/enseignes_magasins.py).
Escalator : le pied vers l'avant (-Z), 5 m de montée ; la file de droite monte, celle de gauche descend.
"""
import math

import magasin
from atelier import Model

RISE, HALF = 5., 5.5


def make(name, size=1024, dirt=.25):
    m = Model(name, size, 35, dirt)
    m.has_words = False
    return m


def escalator():
    m = make('escalator')
    flat, low, high = 1.1, -HALF, HALF
    start, end = low + flat, high - flat
    slope = RISE / (end - start)

    def level(z):
        return min(RISE, max(0., (z - start) * slope))
    # Le ventre en tôle claire, d'une seule pièce.
    m.prism('Tin', [(low, 0), (start, 0), (end, RISE), (high, RISE), (high, RISE - .55), (end + .25, RISE - .55), (start + .55, -.02), (low, -.02)], -1.6, 1.6)
    for lane in (-.8, .8):
        steps = 22
        for i in range(steps):
            z = start + (i + .5) * (end - start) / steps
            y = level(z)
            m.box('DarkGrey', (lane, y + .02, z), (1., .2, (end - start) / steps + .02))
            m.box('Yellow', (lane, y + .125, z - (end - start) / steps / 2 + .02), (1., .012, .035))
        for z, y in ((low + flat / 2, 0), (high - flat / 2, RISE)):
            m.box('Grey', (lane, y + .02, z), (1.1, .05, flat))
            for k in range(6):
                m.box('Tin', (lane - .42 + k * .168, y + .05, z), (.03, .015, flat * .9))
    # Trois flancs vitrés et leurs mains courantes.
    for x in (-1.5, 0, 1.5):
        points = [(low + .15, 0), (start, 0), (end, RISE), (high - .15, RISE)]
        for (z0, y0), (z1, y1) in zip(points, points[1:]):
            m.prism('LightGlass', [(z0, y0 + .15), (z1, y1 + .15), (z1, y1 + .92), (z0, y0 + .92)], x - .02, x + .02)
            m.beam('Black', (x, y0 + .98, z0), (x, y1 + .98, z1), .1, .08, .02)
            m.beam('Tin', (x, y0 + .12, z0), (x, y1 + .12, z1), .16, .1, .01)
        for z, y in ((low + .15, 0), (high - .15, RISE)):
            m.lathe('Black', (x, y + .56, z), [(.44, -.045), (.44, .045)], 18, 'x')
    m.save()


def lift():
    m = make('ascenseur')
    for x in (-1.4, 1.4):
        for z in (-1.4, 1.4):
            m.block('Chrome', x, 0, z, .16, 4.9, .16, .02)
    m.block('White', 0, 4.6, 0, 3, .4, 3, .04)
    m.block('Grey', 0, 2.62, -1.38, 2.8, .16, .16)
    for x in (-1.42, 1.42):
        m.box('LightGlass', (x, 2.3, 0), (.04, 4.5, 2.7))
    m.box('LightGlass', (0, 3.7, -1.42), (2.7, 1.8, .04))
    m.box('LightGlass', (0, 2.3, 1.42), (2.7, 4.5, .04))
    m.block('DarkGrey', 0, 0, 0, 2.8, .08, 2.8)
    m.box('Yellow', (1.2, 1.25, -1.47), (.14, .3, .04), .01)
    for y in (1.18, 1.32):
        m.lathe('White', (1.2, y, -1.49), [(.035, 0), (.035, -.012)], 10, 'z')
    m.save()


def lift_door():
    """Un battant de l'ascenseur, à part : il coulisse (MallLift.cs). Son bord extérieur est à x = 0."""
    m = make('ascenseur_porte', 256)
    m.box('Chrome', (.48, 1.33, 0), (.96, 2.5, .05), .01)
    m.box('Black', (.955, 1.33, -.03), (.02, 2.5, .01))
    m.save()


# ---------------------------------------------------------------- Façades

def front(name, frame, back, decor, counter=True):
    def build():
        m = make('facade_' + name)
        m.block(back, 0, 0, .5, 6, 4.1, .16)
        m.block(frame, 0, 2.86, -.2, 6, 1.34, .56, .04)
        for x in (-2.88, 2.88):
            m.block(frame, x, 0, -.02, .24, 2.9, .94, .03)
        m.block('Tin', 0, 0, .0, 5.6, .05, .9)
        for k in range(6):
            m.lathe('Lemon', (-2.3 + k * .92, 2.86, .05), [(.09, 0), (.09, -.02)], 10)
        if counter:
            m.block(frame, .9, .05, -.3, 3.4, .92, .4, .03)
            m.block('White', .9, .97, -.3, 3.5, .06, .5, .015)
            m.block('Black', 2.2, 1.03, -.28, .34, .3, .05, .01)
        decor(m)
        m.save()
    return build


def shelves(m, x, width, paints, rows=4, tall=.3, thick=.12, step=.17):
    """Un mur d'étagères garnies : les couleurs tournent, les hauteurs varient."""
    for row in range(rows):
        y = .45 + row * .58
        m.block('White', x, y, .28, width, .035, .3)
        count = int((width - .1) / step)
        for i in range(count):
            h = tall * (.8 + .1 * ((i * 7 + row * 3) % 4))
            m.block(paints[(i * 3 + row) % len(paints)], x - width / 2 + .1 + i * step, y + .035, .28, thick, h, .16)


def resto(m):
    for k, paint in enumerate(('Orange', 'Yellow', 'Red')):
        m.box('Black', (-1.7 + k * 1.7, 2.3, .38), (1.5, .72, .04), .01)
        m.lathe(paint, (-2.1 + k * 1.7, 2.3, .355), [(.2, 0), (.2, -.015)], 12, 'z')
        for y in (2.45, 2.3, 2.15):
            m.box('White', (-1.45 + k * 1.7, y, .355), (.6, .035, .01))
    m.block('Tin', .4, .05, .3, 4.2, 1.35, .24, .02)
    for k in range(3):
        m.block('DarkGrey', -.9 + k * 1.2, 1.4, .3, .8, .25, .22, .02)
    for k in range(4):
        m.lathe('Red' if k % 2 else 'White', (-.4 + k * .32, 1.03, -.3), [(.05, 0), (.07, .2)], 10)
    stools(m, 'Red')


def stools(m, paint):
    for x in (-2.3, -1.6):
        m.column('Tin', x, 0, -.25, .16, .03, .62, 10)
        m.lathe(paint, (x, .62, -.25), [(.17, 0), (.18, .07), (.01, .09)], 14)


def sweets(m):
    shelves(m, .2, 4.8, ('Bronze', 'Cream', 'Pink', 'Red', 'Mint'), 4, .2, .15, .22)
    m.box('LightGlass', (.6, 1.25, -.3), (2.4, .42, .4), .02)
    for k, paint in enumerate(('Pink', 'Cream', 'Bronze', 'Mint', 'Yellow', 'Salmon', 'Purple')):
        m.dome(paint, -.4 + k * .32, 1.05, -.3, .13, .12, 10)
    stools(m, 'Wood')


def beauty(m):
    shelves(m, 0, 5.3, ('Pink', 'Lemon', 'Purple', 'White', 'SkyBlue', 'Copper'), 4, .2, .08, .14)
    m.box('SkyBlue', (-1.9, 1.6, -.1), (1., 1.4, .04), .02)
    m.box('Copper', (-1.9, 1.6, -.07), (1.1, 1.5, .03), .02)
    m.column('DarkGrey', -1.9, 0, -.12, .25, .04, .9, 12)


def books(m):
    shelves(m, 0, 5.5, ('Red', 'Navy', 'Ochre', 'Green', 'Cream', 'Teal', 'Purple'), 4, .36, .07, .085)
    m.block('Wood', -1.9, .05, -.25, 1.2, .5, .5, .02)
    for k in range(5):
        m.block(('Teal', 'Red', 'Yellow', 'Navy', 'Cream')[k], -1.9 + (k % 2) * .06, .55 + k * .05, -.25, .5, .05, .34)


def toys(m):
    shelves(m, 0, 5.5, ('Red', 'Yellow', 'Blue', 'Green', 'Orange', 'Pink'), 3, .34, .26, .32)
    for x, paint in ((-2.2, 'Blue'), (-1.5, 'Red')):
        m.dome(paint, x, .05, -.2, .3, .3, 14)
    m.dome('Yellow', -1.85, .32, -.2, .26, .4, 14)
    for k, paint in enumerate(('Red', 'Yellow', 'Blue')):
        m.lathe(paint, (1.2, 1.03 + k * .1, -.3), [(.18 - k * .05, 0), (.18 - k * .05, .09)], 14)


def phones(m):
    m.box('White', (0, 1.6, .4), (5.4, 1.9, .04))
    for row in range(3):
        for k in range(12):
            m.box(('Black', 'Teal', 'Orange', 'Purple')[(k + row) % 4], (-2.45 + k * .445, 1. + row * .55, .37), (.16, .34, .03), .01)
    m.block('White', -1.9, .05, -.25, 1.3, .85, .5, .04)
    for k in range(3):
        m.box('Black', (-2.3 + k * .4, .96, -.28), (.16, .02, .3), .005)


def jewels(m):
    m.box('Navy', (0, 1.6, .4), (5.4, 2., .04))
    for k in range(6):
        x = -2.2 + k * .88
        m.box('Black', (x, 1.7, .36), (.5, .7, .03), .01)
        m.lathe('Yellow' if k % 2 else 'Tin', (x, 1.7, .33), [(.13, -.012), (.16, -.012), (.16, .012), (.13, .012)], 18, 'z')
    for x in (-1.9, .9):
        m.box('LightGlass', (x, 1.2, -.3), (1.4 if x < 0 else 3.2, .3, .42), .02)
        for k in range(3 if x < 0 else 7):
            m.lathe('Yellow', (x + (k - (1 if x < 0 else 3)) * .42, 1.05, -.3), [(.05, 0), (.07, .02), (.05, .04)], 10)
    m.block('Navy', -1.9, .05, -.3, 1.4, 1., .42, .02)


def drugs(m):
    shelves(m, 0, 5.5, ('White', 'Mint', 'SkyBlue', 'Green', 'White'), 4, .22, .14, .19)
    for size in ((.24, .8), (.8, .24)):
        m.box('Green', (-1.9, 1.7, -.2 - size[0] * .02), (size[0], size[1], .1), .01)


def sport(m):
    shelves(m, .6, 4.2, ('Orange', 'Navy', 'White', 'Red', 'LightLeaf'), 3, .2, .26, .34)
    for k, paint in enumerate(('Orange', 'White', 'Yellow')):
        m.dome(paint, -2.3 + k * .42, .05, -.15, .19, .36, 14)
    for k, paint in enumerate(('Red', 'Teal', 'Yellow')):
        m.box(paint, (-2.3 + k * .5, 1.8, .2), (.42, .6, .06), .02)
        m.box(paint, (-2.3 + k * .5, 2.02, .2), (.62, .18, .06), .02)


def home(m):
    m.block('Teal', -1.7, .05, .1, 1.7, .42, .6, .08, 2)
    m.block('Teal', -1.7, .4, .36, 1.7, .55, .18, .08, 2)
    m.box('Yellow', (-2.2, .62, .2), (.4, .36, .12), .05, 2)
    m.box('Copper', (-1.7, 1.9, .39), (1.2, .8, .04), .01)
    m.box('Cream', (-1.7, 1.9, .365), (1.08, .68, .02))
    m.lathe('Orange', (-1.7, 1.9, .35), [(.2, 0), (.2, -.01)], 14, 'z')
    shelves(m, 1.2, 2.9, ('Copper', 'White', 'Teal', 'Cream', 'Yellow'), 4, .26, .2, .3)


def cinema(m):
    for k, paint in enumerate(('Red', 'Teal', 'Purple', 'Orange')):
        m.box('Black', (-2.1 + k * 1.4, 1.85, .39), (1.1, 1.5, .04), .01)
        m.box(paint, (-2.1 + k * 1.4, 1.85, .36), (.96, 1.36, .02))
        m.lathe('Lemon', (-2.1 + k * 1.4, 2., .345), [(.26, 0), (.26, -.01)], 16, 'z')
        m.box('White', (-2.1 + k * 1.4, 1.36, .345), (.7, .1, .01))
    m.box('LightGlass', (.3, 1.45, -.3), (.9, .8, .4), .02)
    for k in range(14):
        m.dome('Cream', -.05 + k % 7 * .11, 1.05 + k // 7 * .1, -.32, .08, .12, 7)
    for x in (-2.4, -1.3):
        m.column('Yellow', x, 0, -.4, .14, .03, .95, 10)
    m.beam('Red', (-2.4, .85, -.4), (-1.3, .85, -.4), .05, .07)


def games(m):
    for k, (x, paint) in enumerate(((-2.3, 'Blue'), (-1.5, 'Pink'), (0, 'Teal'), (1., 'Orange'), (2., 'Purple'))):
        m.block(paint, x, .05, .2, .7, 1.85, .5, .04)
        m.box('Black', (x, 1.4, -.07), (.54, .46, .04), .01)
        m.box('Lemon' if k % 2 else 'SkyBlue', (x, 1.4, -.095), (.4, .32, .01))
        m.block('Yellow', x, .95, -.1, .6, .07, .2, .02)


def fashion(m):
    for x, paint in ((-2.1, 'Orange'), (-1., 'Navy'), (1., 'Pink'), (2.1, 'Teal')):
        m.column('Grey', x, .05, -.1, .16, .02, .6, 8)
        m.lathe(paint, (x, .62, -.1), [(.25, 0), (.14, .42), (.2, .78), (.06, .86)], 14)
        m.lathe('Bark', (x, 1.48, -.1), [(.05, 0), (.09, .1), (.08, .2), (.02, .25)], 12)
    for x in (-2.1, 2.1):
        m.box('LightGlass', (x, 1.5, -.45), (1.3, 2.7, .03))
    m.beam('Tin', (-1.2, 1.9, .3), (1.2, 1.9, .3), .03, .03)
    for k in range(12):
        m.box(('Red', 'White', 'Teal', 'Yellow')[k % 4], (-1.1 + k * .2, 1.55, .3), (.06, .65, .3), .01)


def market(m):
    for x in (-1.6, 1.6):
        m.box('LightGlass', (x, 1.45, -.2), (1.7, 2.6, .04))
        m.block('Tin', x, 0, -.2, 1.8, .1, .1)
    for k in range(3):
        m.beam('Tin', (-.75 + k * .75, .05, -.4), (-.75 + k * .75, 1., -.4), .06, .06)
    shelves(m, 0, 5.3, ('Red', 'Yellow', 'Green', 'Orange', 'White', 'Blue'), 4, .3, .16, .2)


def service(m):
    m.box('SkyBlue', (0, 1.75, .39), (5.2, 1.7, .04))
    m.lathe('White', (-1.8, 1.8, .35), [(.4, 0), (.4, -.015)], 20, 'z')
    m.box('White', (1.2, 2.1, .36), (2.6, .16, .01))
    m.box('White', (1.2, 1.8, .36), (2., .1, .01))
    for x in (-2.3, -1.4):
        m.block('Navy', x, .4, -.1, .55, .1, .5, .03)
        m.block('Navy', x, .5, .12, .55, .5, .08, .03)
        m.block('Tin', x, .05, -.1, .1, .36, .1)


def closed(m):
    for i in range(22):
        m.block('Tin', 0, .06 + i * .127, -.2, 5.5, .11, .05, .012)
    m.box('Cream', (0, 1.5, -.26), (2.2, .6, .04), .02)
    m.text('DarkGrey', 'À LOUER', 0, 1.5, -.29, .3, width=1.9)


# ---------------------------------------------------------------- Au milieu de la galerie

def fountain():
    m = make('fontaine_galerie', 1024)
    m.lathe('Cream', (0, 0, 0), [(2.45, 0), (2.5, .5), (2.2, .52), (2.15, .3), (.01, .3)], 40)
    m.column('SkyBlue', 0, .26, 0, 2.17, 2.17, .13, 40)
    m.lathe('Cream', (0, .3, 0), [(.4, 0), (.22, .5), (.2, .9), (1.1, 1.15), (1.15, 1.25), (.2, 1.2), (.14, 1.7), (.5, 1.85), (.52, 1.92), (.01, 1.9)], 28)
    for k in range(16):
        a = k * math.pi / 8
        m.beam('SkyBlue', (math.cos(a) * 1.12, 1.54, math.sin(a) * 1.12), (math.cos(a) * 1.5, .4, math.sin(a) * 1.5), .035, .035)
    m.save()


def palm():
    m = make('palmier_galerie', 1024, 0)
    m.lathe('White', (0, 0, 0), [(1., 0), (1.15, .6), (1.02, .6), (1., .5)], 28)
    m.lathe('Bark', (0, .5, 0), [(1., 0), (.01, .06)], 20)
    m.lathe('Bark', (0, .5, 0), [(.16, 0), (.11, 1.4), (.09, 3.)], 12)
    for i in range(16):
        a, up = i * 2.4, .1 + i % 3 * .28
        x, z = math.cos(a), math.sin(a)
        points = [(.05, 3.45), (.45, 3.8 + up), (.85, 3.75 + up * .8), (1.15, 3.35 + up * .5)]
        for (r0, y0), (r1, y1) in zip(points, points[1:]):
            m.beam('Leaf2' if i % 2 else 'Leaf4', (x * r0, y0, z * r0), (x * r1, y1, z * r1), .025, .025)
            # Les folioles, de chaque côté de la nervure.
            for k in range(3):
                f = (k + .5) / 3
                r, y = r0 + (r1 - r0) * f, y0 + (y1 - y0) * f
                for side in (-1, 1):
                    long = .3 - .12 * abs(r - .55)
                    m.beam('Leaf2' if i % 2 else 'Leaf4', (x * r, y, z * r), (x * (r + .16) - z * side * long, y - .1, z * (r + .16) + x * side * long), .07, .01)
    m.save()


# ---------------------------------------------------------------- Au plafond (posés par ShopCeiling)

def skylight():
    """Une verrière : un cadre, des chevrons et le ciel derrière les vitres. Le plafond est à y = 1."""
    m = make('verriere_galerie', 512, 0)
    m.block('SkyBlue', 0, .94, 0, 7.6, .04, 4.6, .005)
    for z in (-2.4, 2.4):
        m.block('Chrome', 0, .7, z, 8, .3, .2, .02)
    for x in (-3.9, 3.9):
        m.block('Chrome', x, .7, 0, .2, .3, 5, .02)
    for i in range(5):
        m.block('Chrome', -2.6 + i * 1.3, .8, 0, .09, .18, 4.6, .01)
    for z in (-.8, .8):
        m.block('Chrome', 0, .84, z, 7.6, .1, .07, .01)
    m.save()


def pendant():
    """Trois anneaux de lumière à des hauteurs différentes. Le plafond est à y = 2."""
    m = make('suspension_galerie', 512, 0)
    m.column('Chrome', 0, 1.94, 0, .3, .3, .06, 20)
    for r, y in ((1.35, .95), (.95, 1.25), (.55, .65)):
        # L'anneau en segments : un tour plein aurait un fond.
        on = lambda i, y0: (math.cos(i * math.pi / 14) * r, y0, math.sin(i * math.pi / 14) * r)
        for i in range(28):
            m.beam('Copper', on(i - .05, y + .07), on(i + 1.05, y + .07), .1, .08)
            m.beam('White', on(i - .05, y + .01), on(i + 1.05, y + .01), .07, .05)
        for k in range(3):
            a = k * 2 * math.pi / 3 + r
            m.beam('Chrome', (math.cos(a) * r, y + .1, math.sin(a) * r), (0, 1.95, 0), .012, .012)
    m.save()


# ---------------------------------------------------------------- Le pain

def bread_stall():
    m = make('etal_pains')
    m.block('Wood', 0, 0, .1, 6, .8, 1.2, .02)
    m.block('DarkWood', 0, .8, .1, 6, .05, 1.3, .01)
    m.block('Wood', 0, .85, .66, 6, .85, .1, .02)
    for k in range(5):
        x = -2.4 + k * 1.2
        m.block('Copper', x, .85, 0, 1.05, .14, .8, .02)
        for i in range(6):
            if k in (0, 3):
                m.lathe('Ochre', (x - .4 + i * .16, 1.08, 0), [(.02, -.36), (.06, -.28), (.065, .28), (.02, .36)], 8, 'z')
            elif k in (1, 4):
                m.dome('Ochre', x - .34 + i % 3 * .34, .98, -.18 + i // 3 * .36, .15, .14, 10)
            else:
                m.box('Cream' if i % 2 else 'Bronze', (x - .34 + i % 3 * .34, 1.03, -.18 + i // 3 * .36), (.26, .12, .26), .03)
    m.save()


# ---------------------------------------------------------------- Photos des articles

def g_box(paint, second, words, shape=(.24, .3, .1), letters='White'):
    def build(m):
        m.box(paint, (0, shape[1] / 2, 0), shape, .012, 2)
        m.box(second, (0, shape[1] * .3, -.004), (shape[0] * .96, shape[1] * .3, shape[2]), .004)
        magasin.word(m, words, shape[1] * .7, -shape[2] / 2 - .003, shape[1] * .16, shape[0] * .84, letters)
    return build


def g_bottle(paint, cap, label, r=.05, h=.24, neck=.45):
    return lambda m: magasin.bottle(m, paint, cap, label, r, h, neck)


def g_cup(paint, inside, band='White', handle=False):
    def build(m):
        m.lathe(paint, (0, 0, 0), [(.05, 0), (.07, .16), (.0655, .16), (.0655, .13)], 24)
        m.lathe(inside, (0, .138, 0), [(.0635, 0), (.0635, .012), (.01, .013)], 24)
        m.lathe(band, (0, 0, 0), [(.0575, .05), (.0655, .11)], 24)
        if handle:
            ring = [(.062 + .042 * math.sin(k * math.pi / 8), .125 - .08 * k / 8) for k in range(9)]
            for (x0, y0), (x1, y1) in zip(ring, ring[1:]):
                m.beam(paint, (x0, y0, 0), (x1, y1, 0), .014, .014, .003)
    return build


def g_ticket(paint, words):
    def build(m):
        for k, x in enumerate((-.04, .05)):
            m.box(paint if k else 'Lemon', (x, .12 + k * .05, -k * .03), (.34, .16, .008), .006, turn=None)
            m.box('White', (x + .11, .12 + k * .05, -.006 - k * .03), (.008, .13, .008))
            magasin.word(m, words, .12 + k * .05, -.008 - k * .03, .05, .2, 'White' if k else 'Navy')
    return build


def g_burger(m):
    m.lathe('Ochre', (0, 0, 0), [(.11, 0), (.125, .02), (.12, .045), (.01, .045)], 28)
    m.lathe('Green', (0, .045, 0), [(.135, 0), (.14, .012), (.01, .014)], 14)
    m.lathe('Bronze', (0, .058, 0), [(.12, 0), (.125, .02), (.118, .036), (.01, .036)], 28)
    m.box('Yellow', (0, .098, 0), (.2, .008, .2), .002)
    m.lathe('Red', (0, .1, 0), [(.11, 0), (.11, .014), (.01, .014)], 24)
    m.dome('Ochre', 0, .114, 0, .125, .09, 28)
    for k in range(5):
        a = k * 2 * math.pi / 5
        m.block('Yellow', math.cos(a) * .06, .2, math.sin(a) * .06, .02, .05, .02)
    m.lathe('Yellow', (0, .195, 0), [(.068, 0), (.068, .02)], 20)


def g_fries(m):
    m.prism('Red', [(-.04, 0), (.04, 0), (.055, .14), (-.055, .1)], -.08, .08, .006)
    for k in range(18):
        x, z = -.065 + k % 6 * .026, -.025 + k // 6 * .025
        m.beam('Yellow', (x, .06, z), (x + (k % 3 - 1) * .012, .19 + (k * 7) % 5 * .012, z), .017, .017)


def g_wrap(paper):
    def build(m):
        m.lathe(paper, (0, .06, 0), [(.05, -.15), (.062, -.1), (.062, .02)], 24, 'x')
        m.lathe('Cream', (0, .06, 0), [(.058, .02), (.058, .12), (.05, .13)], 24, 'x')
        for k, paint in enumerate(('Green', 'Red', 'Bronze', 'Yellow', 'Green', 'Bronze', 'White')):
            a = k * 2.4
            m.dome(paint, .13, .045 + math.sin(a) * .028, math.cos(a) * .03, .018, .024, 9)
    return build


def g_plate(m):
    m.lathe('White', (0, 0, 0), [(.12, 0), (.18, .025), (.17, .028), (.12, .01), (.01, .01)], 32)
    m.dome('Attieke', -.06, .012, .02, .075, .05, 18)
    for k in range(6):
        m.box('Bronze', (.05 + k % 3 * .03, .025 + k // 3 * .015, -.04 + k * .012), (.05, .014, .03), .004)
    m.lathe('Red', (-.02, .012, -.08), [(.035, 0), (.03, .02), (.01, .022)], 14)
    for k in range(4):
        m.dome('Green', .05 + k * .018, .012, .08 - k * .01, .025, .03, 8)


def g_pizza(slices):
    def build(m):
        whole = slices == 8
        if whole:
            m.box('Copper', (0, .008, 0), (.42, .016, .42), .004)
        turn = 2 * math.pi / 8
        for k in range(slices):
            a = k * turn - (0 if whole else turn / 2) - math.pi / 2
            p = lambda r, b: (r * math.cos(b), r * math.sin(b))
            c, d = p(.19, a + .02), p(.19, a + turn - .02)
            m.mesh('Yellow', [(0, .03, 0), (c[0], .03, c[1]), (d[0], .03, d[1]), (0, .016, 0), (c[0], .016, c[1]), (d[0], .016, d[1])], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)])
            m.beam('Ochre', (c[0], .032, c[1]), (d[0], .032, d[1]), .03, .034, .01)
            for r, b in ((.09, a + turn / 2), (.145, a + turn * .3), (.15, a + turn * .72)):
                x, z = p(r, b)
                m.lathe('Red', (x, .03, z), [(.018, 0), (.016, .006), (.001, .007)], 12)
    return build


def g_bucket(m):
    m.lathe('Red', (0, 0, 0), [(.09, 0), (.12, .19), (.112, .19)], 28)
    m.lathe('White', (0, 0, 0), [(.1005, .06), (.1115, .13)], 28)
    pieces(m, .17, 9, .075)


def pieces(m, y, count, spread):
    for k in range(count):
        a = k * 2.4
        x, z, r = math.cos(a) * spread * (k / count) ** .5, math.sin(a) * spread * (k / count) ** .5, .036
        m.blob('Ochre' if k % 2 else 'Copper', (x, y + .02 + (count - k) * .004, z), r, .85, .2, k)


def g_chicken(m):
    m.box('Red', (0, .012, 0), (.34, .024, .22), .008)
    for k, x in enumerate((-.09, -.01, -.06)):
        m.blob('Ochre', (x, .05 + k * .015, .03 - k * .03), .045, .8, .2, k)
    with m.at(.1, .024, .02):
        g_fries(m)


def g_tacos(size):
    def build(m):
        for k in range(size):
            m.box('Cream', (0, .035 + k * .072, k * .015), (.24, .07, .11), .024, 3)
            for i in range(5):
                m.box('Bronze', (-.08 + i * .04, .072 + k * .072, k * .015), (.008, .003, .1))
        m.box('White', (-.07, .03 + size * .02, 0), (.12, .06 + size * .04, .13), .02, 2)
    return build


def g_tart(m):
    m.lathe('Ochre', (0, 0, 0), [(.12, 0), (.15, .04), (.14, .04), (.13, .028), (.01, .028)], 30)
    for k in range(19):
        a, r = k * 2.4, .115 * (k / 19) ** .5
        m.dome(('Orange', 'Yellow', 'Red')[k % 3], math.cos(a) * r, .028, math.sin(a) * r, .024, .024, 10)


def g_cone(m):
    m.lathe('Copper', (0, 0, 0), [(.004, 0), (.045, .15), (.04, .15)], 18)
    m.lathe('Ochre', (0, .14, 0), [(.05, 0), (.052, .02), (.01, .02)], 18)
    m.blob('Cream', (0, .195, 0), .055, .95, .06, 1)
    m.blob('Orange', (0, .265, 0), .05, .95, .06, 2)


def g_tub(m):
    m.lathe('SkyBlue', (0, 0, 0), [(.09, 0), (.11, .13), (.104, .13)], 28)
    m.lathe('White', (0, 0, 0), [(.0965, .03), (.107, .1)], 28)
    for k, paint in enumerate(('Cream', 'Pink', 'Bronze')):
        a = k * 2.1
        m.blob(paint, (math.cos(a) * .045, .145, math.sin(a) * .045), .05, .9, .06, k)


def g_bar(m):
    m.box('Copper', (0, .1, .012), (.15, .2, .008), .004)
    for i in range(3):
        for j in range(5):
            m.box('DarkWood', (-.045 + i * .045, .027 + j * .037, 0), (.04, .032, .016), .005)
    m.box('Green', (0, .055, -.002), (.155, .1, .022), .004)
    magasin.word(m, 'CACAO', .06, -.015, .028, .12, 'Yellow')


def g_chocolates(m):
    m.box('DarkRed', (0, .015, 0), (.28, .03, .2), .008)
    for i in range(5):
        for j in range(3):
            shape = 'DarkWood' if (i + j) % 3 else ('Cream' if i % 2 else 'Copper')
            m.dome(shape, -.1 + i * .05, .03, -.06 + j * .06, .021, .024, 10)
    m.box('DarkRed', (0, .12, .11), (.28, .2, .015), .006)
    m.box('Yellow', (0, .12, .1), (.03, .2, .012))


def g_perfume(m):
    m.box('Salmon', (0, .06, 0), (.12, .12, .05), .015, 3)
    m.box('Black', (0, .055, -.004), (.08, .04, .05), .003)
    m.block('Copper', 0, .12, 0, .04, .02, .03)
    m.block('Black', 0, .14, 0, .05, .045, .04, .006)


def g_cream(m):
    m.lathe('White', (0, 0, 0), [(.08, 0), (.085, .05), (.08, .055)], 28)
    m.lathe('Copper', (0, .055, 0), [(.086, 0), (.086, .03), (.01, .032)], 28)
    m.dome('Leaf2', .09, 0, -.06, .03, .02, 10)
    m.dome('Bark', .12, 0, -.03, .026, .034, 12)


def g_scissors(m):
    for s in (-1, 1):
        m.beam('Tin', (s * .012, .06, -.01 * s), (-s * .045, .26, -.01 * s), .02, .006, .002)
        m.lathe('Purple', (s * .035, .035, -.01 * s), [(.022, -.006), (.034, -.006), (.034, .006), (.022, .006)], 18, 'z')
    m.box('Teal', (.13, .13, 0), (.035, .24, .01), .004)
    for k in range(16):
        m.box('Teal', (.105, .03 + k * .0133, 0), (.04, .006, .008))


def g_braids(m):
    for k in range(5):
        x = -.08 + k * .04
        for i in range(9):
            m.dome('Black', x + (.006 if i % 2 else -.006), .26 - i * .028, 0, .014, .03, 9)
        m.dome(('Yellow', 'Red', 'Teal', 'Orange', 'White')[k], x, .005, 0, .013, .024, 10)
    m.box('Copper', (0, .29, 0), (.24, .02, .02), .006)


def g_book(paint, second, title):
    def build(m):
        m.box('White', (.004, .13, .0), (.17, .25, .032))
        for z in (-.019, .019):
            m.box(paint, (0, .13, z), (.185, .265, .006), .002)
        m.box(paint, (-.091, .13, 0), (.006, .265, .044), .002)
        m.lathe(second, (0, .1, -.022), [(.05, 0), (.05, -.003)], 24, 'z')
        magasin.word(m, title, .21, -.024, .026, .15, 'White')
    return build


def g_headset(m):
    for i in range(12):
        a, b = math.pi * i / 12, math.pi * (i + 1) / 12
        m.beam('Black', (math.cos(a) * .1, .12 + math.sin(a) * .11, 0), (math.cos(b) * .1, .12 + math.sin(b) * .11, 0), .026, .012, .003)
    for s in (-1, 1):
        m.lathe('Red', (s * .1, .1, 0), [(.05, -.016), (.05, .016), (.01, .018)], 24, 'x')
        m.lathe('DarkGrey', (s * .085, .1, 0), [(.046, -.014), (.046, .014)], 24, 'x')


def g_elephant(m):
    m.dome('Grey', 0, .0, 0, .085, .2, 22)
    m.blob('Grey', (0, .23, -.02), .07, .95, .02, 1)
    for s in (-1, 1):
        m.lathe('Pink', (s * .085, .235, 0), [(.055, -.008), (.055, .008), (.01, .01)], 18, 'z')
        m.dome('Black', s * .026, .245, -.086, .009, .01, 8)
        m.dome('Grey', s * .06, 0, -.07, .034, .05, 12)
    for i in range(5):
        m.lathe('Grey', (0, .2 - i * .026, -.09 - i * .008), [(.022 - i * .002, 0), (.022 - i * .002, .03)], 12)


def g_ball(m):
    m.lathe('White', (0, .11, 0), [(.11 * math.sin(math.pi * i / 16) + .0005, -.11 * math.cos(math.pi * i / 16)) for i in range(17)], 32)
    ratio = (1 + 5 ** .5) / 2
    for p in [(0, s, t * ratio) for s in (-1, 1) for t in (-1, 1)] + [(s, t * ratio, 0) for s in (-1, 1) for t in (-1, 1)] + [(s * ratio, 0, t) for s in (-1, 1) for t in (-1, 1)]:
        n = math.sqrt(sum(c * c for c in p))
        m.blob('Black', (p[0] / n * .088, .11 + p[1] / n * .088, p[2] / n * .088), .027, 1., 0., 0)


def g_game(m):
    m.box('Teal', (0, .02, 0), (.3, .04, .3), .006)
    for i in range(6):
        for j in range(6):
            if (i + j) % 2:
                m.box('Cream', (-.115 + i * .046, .042, -.115 + j * .046), (.044, .004, .044))
    for k, paint in enumerate(('Red', 'Yellow', 'Blue', 'Red')):
        x, z = -.07 + k * .046, -.07 + k * 37 % 5 * .035
        m.lathe(paint, (x, .044, z), [(.018, 0), (.008, .03), (.014, .042), (.001, .055)], 14)
    m.box('White', (.1, .065, .08), (.04, .04, .04), .006, 2)


def g_buds(m):
    m.box('White', (0, .035, .02), (.13, .07, .06), .025, 3)
    for s in (-1, 1):
        m.blob('White', (s * .035, .1, -.03), .02, .9, 0., 0)
        m.beam('White', (s * .035, .1, -.03), (s * .035, .045, -.045), .013, .013, .004)


def g_battery(m):
    m.box('Navy', (0, .1, 0), (.11, .2, .03), .012, 3)
    for k in range(4):
        m.box('LightLeaf' if k < 3 else 'Grey', (-.025 + k * .017, .165, -.016), (.01, .01, .003))
    m.beam('White', (.0, .2, 0), (.05, .24, 0), .009, .009)
    m.beam('White', (.05, .24, 0), (.1, .1, -.02), .009, .009)
    m.box('Tin', (.1, .085, -.02), (.014, .035, .008), .002)


def g_watch(m):
    m.box('Bronze', (0, .15, .006), (.05, .3, .008), .003)
    m.lathe('Copper', (0, .15, 0), [(.055, .008), (.055, -.014), (.047, -.018), (.047, -.012), (.001, -.012)], 32, 'z')
    m.lathe('White', (0, .15, -.013), [(.046, 0), (.001, -.001)], 32, 'z')
    m.beam('Black', (0, .15, -.017), (0, .183, -.017), .004, .003)
    m.beam('Black', (0, .15, -.017), (.024, .16, -.017), .004, .003)


def g_necklace(m):
    m.lathe('Navy', (0, 0, .03), [(.1, 0), (.09, .05), (.05, .16), (.05, .24), (.01, .245)], 28)
    for i in range(21):
        a = math.pi * (i / 20)
        m.dome('Yellow', math.cos(a) * .075, .19 - math.sin(a) * .1, -.025 - math.sin(a) * .05, .008, .015, 10)
    m.lathe('Yellow', (0, .068, -.085), [(.022, .003), (.022, -.004), (.001, -.005)], 20, 'z')


def g_glasses(m):
    for s in (-1, 1):
        m.box('Black', (s * .05, .06, 0), (.088, .066, .012), .02, 3)
        m.box('Navy', (s * .05, .06, -.005), (.07, .05, .006), .015, 3)
        m.beam('Black', (s * .092, .075, 0), (s * .088, .07, .13), .008, .012, .002)
    m.beam('Black', (-.01, .068, 0), (.01, .068, 0), .01, .01)


def g_vitamins(m):
    m.lathe('Orange', (0, 0, 0), [(.05, 0), (.052, .13), (.03, .145)], 26)
    m.lathe('White', (0, 0, 0), [(.0525, .03), (.0535, .1)], 26)
    m.lathe('White', (0, .14, 0), [(.042, 0), (.042, .035), (.01, .037)], 26)
    for k in range(3):
        m.lathe('Yellow', (.08 + k * .02, .008, -.05 + k * .03), [(.004, -.014), (.008, -.009), (.008, .009), (.004, .014)], 10, 'x')


def g_visit(m):
    m.box('Copper', (0, .15, .01), (.21, .3, .012), .006)
    m.box('White', (0, .14, 0), (.18, .25, .006))
    m.box('Tin', (0, .285, -.004), (.07, .03, .02), .006)
    for size in ((.05, .016), (.016, .05)):
        m.box('Green', (0, .22, -.005), (size[0], size[1], .004))
    for y in (.16, .135, .11, .085):
        m.box('Grey', (0, y, -.004), (.13, .006, .003))


def g_sport(m):
    magasin.bottle(m, 'Teal', 'Black', 'White', .04, .24, .6)
    for k in range(2):
        m.box('Orange' if k else 'White', (.12, .025 + k * .045, 0), (.14, .045, .16), .018, 3)


def g_rope(m):
    for i in range(26):
        a, b = 2 * math.pi * i / 13, 2 * math.pi * (i + 1) / 13
        r = .07 + i * .001
        m.beam('Yellow', (math.cos(a) * r, .012 + i * .0008, math.sin(a) * r), (math.cos(b) * r, .012 + i * .0008, math.sin(b) * r), .01, .01, .003)
    for s in (-1, 1):
        m.lathe('Red', (s * .03, .05, -.02), [(.014, -.06), (.012, .06)], 14, 'z')


def g_candle(m):
    m.lathe('LightGlass', (0, 0, 0), [(.05, 0), (.055, .1), (.05, .1)], 26)
    m.lathe('Cream', (0, 0, 0), [(.0555, .02), (.0555, .07)], 26)
    m.lathe('Salmon', (0, .08, 0), [(.049, 0), (.001, .002)], 26)
    m.lathe('Yellow', (0, .1, 0), [(.003, 0), (.012, .014), (.001, .045)], 12)


def g_cushion(m):
    m.box('Teal', (0, .13, 0), (.26, .26, .1), .045, 4)
    for k in range(4):
        m.box('Yellow', (0, .13, -.052), (.15 - k * .035, .15 - k * .035, .004 + k * .003), .002)
        m.box('Teal', (0, .13, -.053), (.13 - k * .035, .13 - k * .035, .004 + k * .003), .002)


def g_popcorn(m):
    m.lathe('White', (0, 0, 0), [(.07, 0), (.1, .2), (.095, .2)], 28)
    for k in range(9):
        a = 2 * math.pi * k / 9
        m.beam('Red', (math.cos(a) * .0715, .003, math.sin(a) * .0715), (math.cos(a) * .101, .197, math.sin(a) * .101), .028, .006)
    for k in range(34):
        a, r = k * 2.4, .09 * (k / 34) ** .5
        m.blob('Cream' if k % 3 else 'Yellow', (math.cos(a) * r, .225 - r * .4, math.sin(a) * r), .02, .9, .3, k)


def g_joystick(m):
    m.box('Purple', (0, .035, 0), (.26, .07, .16), .012, 2)
    m.lathe('Tin', (-.06, .07, 0), [(.01, 0), (.008, .09)], 12)
    m.blob('Red', (-.06, .175, 0), .028, 1., 0., 0)
    for k, paint in enumerate(('Yellow', 'Blue', 'Green')):
        m.lathe(paint, (.02 + k * .042, .07, .02 - k * .02), [(.016, 0), (.016, .012), (.001, .015)], 16)


def g_bowling(m):
    m.blob('Navy', (-.07, .09, 0), .09, 1., 0., 0)
    for x, y in ((-.09, .15), (-.055, .16), (-.07, .125)):
        m.blob('Black', (x, y, -.062 + (.15 - y) * .4), .011, 1., 0., 0)
    m.lathe('White', (.09, 0, 0), [(.026, 0), (.046, .08), (.032, .16), (.018, .2), (.026, .25), (.018, .28), (.001, .288)], 24)
    m.lathe('Red', (.09, 0, 0), [(.0205, .19), (.0195, .2), (.0195, .206)], 24)


def g_ride(m):
    m.lathe('Red', (0, 0, 0), [(.16, 0), (.16, .02), (.01, .022)], 28)
    m.lathe('Yellow', (0, .02, 0), [(.018, 0), (.018, .2)], 14)
    m.lathe('Orange', (0, .19, 0), [(.17, 0), (.001, .09)], 12)
    for k in range(6):
        a = k * math.pi / 3
        x, z = math.cos(a) * .12, math.sin(a) * .12
        m.beam('Tin', (x, .02, z), (x, .2, z), .006, .006)
        m.blob(('White', 'Pink', 'SkyBlue')[k % 3], (x, .09, z), .028, .8, .05, k)
        m.blob(('White', 'Pink', 'SkyBlue')[k % 3], (x - math.sin(a) * .03, .12, z + math.cos(a) * .03), .015, 1., .05, k)


def g_bumper(m):
    m.box('Black', (0, .025, 0), (.2, .04, .28), .02, 3)
    m.box('Red', (0, .06, 0), (.17, .06, .25), .025, 3)
    m.box('Black', (0, .09, .02), (.12, .04, .09), .012, 2)
    m.box('Yellow', (0, .115, .07), (.12, .08, .025), .01, 2)
    m.beam('Tin', (0, .08, .11), (0, .3, .11), .007, .007)
    for s in (-1, 1):
        m.lathe('Lemon', (s * .05, .06, -.126), [(.016, 0), (.001, -.008)], 14, 'z')


def g_baguette(m):
    for k in range(2):
        with m.at(k * .07 - .03, 0, 0, 12 - k * 20):
            m.lathe('Ochre', (0, .035, 0), [(.006, -.27), (.03, -.23), (.037, 0), (.03, .23), (.006, .27)], 18, 'z', .85)
            for i in range(6):
                m.box('Cream', (0, .066, -.18 + i * .07), (.034, .005, .016), .002)


def g_croissant(m):
    for i in range(11):
        a = math.pi * (.1 + .8 * i / 10)
        r = .024 + .032 * math.sin(math.pi * i / 10)
        m.blob('Ochre' if i % 2 else 'Copper', (math.cos(a) * .1, r * .85, -math.sin(a) * .08 + .05), r, .85, .03, i)


def g_loaf(m):
    m.box('Ochre', (0, .05, 0), (.26, .1, .12), .04, 4)
    m.box('Copper', (0, .085, 0), (.24, .05, .11), .024, 4)
    for i in range(5):
        m.box('Cream', (-.09 + i * .045, .111, 0), (.008, .004, .07), .002)


def g_cake(m):
    m.lathe('Bronze', (0, 0, 0), [(.12, 0), (.12, .05)], 32)
    m.lathe('Cream', (0, .05, 0), [(.122, 0), (.122, .014)], 32)
    m.lathe('Bronze', (0, .064, 0), [(.12, 0), (.12, .05), (.01, .051)], 32)
    m.lathe('Cream', (0, .113, 0), [(.123, 0), (.115, .012), (.01, .013)], 32)
    for k in range(8):
        a = k * math.pi / 4
        m.dome('Red', math.cos(a) * .09, .125, math.sin(a) * .09, .015, .024, 12)


# ---------------------------------------------------------------- Marchés à étages

def stairs():
    """Un escalier de marché, raide, en béton : même place au sol que l'escalator, une file monte, l'autre descend."""
    m = make('escalier_marche', dirt=.8)
    flat, low, high, steps = 1.1, -HALF, HALF, 26
    start, end = low + flat, high - flat
    m.prism('Concrete', [(start, 0), (end, RISE - .2), (high, RISE - .2), (high, RISE - .5), (end + .2, RISE - .5), (start + .7, -.02), (start, -.02)], -1.6, 1.6)
    for i in range(steps):
        z, y = start + (i + .5) * (end - start) / steps, RISE * (i + 1) / steps
        m.block('Concrete', 0, y - .22, z, 3.2, .22, (end - start) / steps + .02)
        m.box('Cream', (0, y + .003, z - (end - start) / steps / 2 + .04), (3.2, .008, .06))
    m.block('Concrete', 0, RISE - .2, high - flat / 2, 3.2, .2, flat)
    for x in (-1.52, 0, 1.52):
        for k in range(8):
            z = start + k * (end - start) / 7
            y = RISE * k / 7
            m.beam('Green', (x, y, z), (x, y + .95, z), .05, .05)
        for h in (.5, .95):
            m.beam('Green', (x, h, start), (x, RISE + h, end), .06, .06, .01)
            m.beam('Green', (x, RISE + h, end), (x, RISE + h, high - .1), .06, .06, .01)
    m.save()


def stall(name, cloth, second, decor):
    """Un box de marché : murs de parpaings, auvent rayé, table en bois débordante. L'enseigne se pose au-dessus, comme sur les galeries."""
    def build():
        m = make('facade_marche_' + name, dirt=.7)
        m.block('Beige', 0, 0, .5, 6, 4.1, .16)
        for x in (-2.9, 2.9):
            m.block('Concrete', x, 0, .05, .2, 4.1, .9, .02)
        m.block('DarkWood', 0, 2.86, -.2, 6, 1.34, .5, .03)
        m.beam('Bark', (-2.9, 2.75, .3), (2.9, 2.75, .3), .09, .09)
        # L'auvent, une bande sur deux.
        for i in range(12):
            m.beam(cloth if i % 2 else second, (-2.75 + i * .5, 2.86, .1), (-2.75 + i * .5, 2.6, -.58), .5, .04)
        # La table, une planche à gauche pour choisir, une à droite pour payer.
        for x, w in ((-1.45, 2.5), (1.55, 2.3)):
            m.block('Wood', x, .72, -.24, w, .08, .62, .01)
            m.block(cloth, x, .3, -.53, w, .42, .03)
            for s in (-1, 1):
                m.block('Bark', x + s * (w / 2 - .1), 0, -.24, .08, .72, .5)
        for k in range(2):
            m.lathe('Bulb', (-1.4 + k * 2.8, 2.5, -.2), [(.001, -.1), (.05, -.06), (.03, 0)], 10)
        decor(m)
        m.save()
    return build


def basin(m, x, z, paint, heap, r=.25, y=.8):
    """Une bassine en émail et son tas."""
    m.lathe(paint, (x, y, z), [(r * .75, 0), (r, .13), (r * 1.06, .14), (r * .95, .12)], 18)
    m.dome(heap, x, y + .11, z, r * .92, r * .62, 14)


def foods(m):
    for i, (paint, heap) in enumerate((('White', 'Red'), ('SkyBlue', 'Green'), ('White', 'Orange'), ('Pink', 'Purple'))):
        basin(m, -2.4 + i * .62, -.24, paint, heap)
    # Ignames empilées, régimes de banane pendus.
    for k in range(9):
        row = 0 if k < 4 else 1 if k < 7 else 2
        x = .8 + (k - (0, 4, 7)[row]) * .3 + row * .15
        m.lathe('Bark', (x, .92 + row * .17, -.24), [(.02, -.32), (.09, -.25), (.1, .2), (.03, .3)], 9, 'z')
    for x in (-2.2, -.6, .7, 2.3):
        for k in range(16):
            a = k * 2.4
            m.beam('Yellow' if k % 3 else 'LightLeaf', (x + math.cos(a) * .06, 2.5 - k * .045, .3 + math.sin(a) * .06), (x + math.cos(a) * .19, 2.62 - k * .045, .3 + math.sin(a) * .15), .085, .085, .02)
    for x in (-1.4, 0, 1.5):
        m.block('Ochre', x, 0, .2, .7, .5, .4, .02)
        m.dome('Orange' if x else 'LightLeaf', x, .48, .2, .34, .2, 12)


def spices(m):
    for i in range(8):
        for j in range(2):
            basin(m, -2.5 + i * .29, -.42 + j * .3, 'Tin', ('Red', 'Orange', 'Ochre', 'Bronze', 'DarkGreen', 'Yellow', 'Cream', 'DarkRed')[(i + j * 3) % 8], .14)
    shelves(m, 0, 5.4, ('Orange', 'Red', 'Bronze', 'Yellow', 'Ochre'), 3, .26, .13, .19)
    for x in (.8, 1.2, 1.6, 2.):
        m.lathe('Ochre', (x, .8, -.2), [(.09, 0), (.1, .2), (.05, .24)], 12)
        m.lathe('Green', (x, 1.03, -.2), [(.06, 0), (.06, .04), (.001, .042)], 12)


def butcher(m):
    m.block('White', 0, .1, .4, 5.4, 2.4, .03)
    m.beam('Tin', (-2.6, 2.3, .15), (2.6, 2.3, .15), .05, .05)
    for k in range(6):
        x = -2.3 + k * .92
        m.beam('Tin', (x, 2.3, .15), (x, 2.05, .15), .02, .02)
        if k % 2:
            m.blob('Cream', (x, 1.72, .15), .17, 1.3, .1, k)
            for s in (-1, 1):
                m.beam('Yellow', (x + s * .06, 1.9, .15), (x + s * .05, 2.08, .15), .03, .03, .01)
        else:
            m.lathe('DarkRed', (x, 1.35, .15), [(.05, 0), (.17, .15), (.13, .45), (.04, .68)], 12)
            m.lathe('Cream', (x, 1.33, .15), [(.03, 0), (.03, .1)], 8)
    m.lathe('Bark', (-1.9, .8, -.24), [(.27, 0), (.27, .16), (.001, .162)], 18)
    for k in range(5):
        m.box('Red' if k % 2 else 'DarkRed', (-1.35 + k * .24, .86, -.24 + k % 2 * .14), (.2, .1, .22), .03, 2)
    m.block('White', 1.8, .8, -.24, .4, .1, .3, .02)
    m.block('White', 1.8, .9, -.1, .3, .3, .05, .02)
    m.lathe('Tin', (1.8, .92, -.24), [(.12, 0), (.18, .03)], 14)


def fishes(m):
    m.block('SkyBlue', 0, .1, .4, 5.4, 1.4, .03)
    m.block('Tin', -1.45, .8, -.24, 2.45, .1, .58, .01)
    m.block('White', -1.45, .88, -.24, 2.3, .06, .5, .02)
    for k in range(9):
        x = -2.4 + k * .23
        paint = ('Tin', 'Grey', 'Salmon')[k % 3]
        m.lathe(paint, (x, .98, -.24), [(.01, -.24), (.055, -.14), (.07, 0), (.03, .16), (.07, .24)], 9, 'z', .55)
    for x in (.9, 1.5, 2.1):
        basin(m, x, -.24, 'SkyBlue', 'Salmon' if x == 1.5 else 'Grey')
    for x in (-2., -.7, .7, 2.):
        m.block('White', x, 0, .15, .9, .45, .5, .03)
        m.block('Blue', x, .45, .15, .94, .06, .54, .02)
    m.beam('Tin', (-2.4, 2.2, .3), (2.4, 2.2, .3), .03, .03)
    for k in range(8):
        m.lathe('Bronze', (-2.1 + k * .6, 1.75, .3), [(.01, 0), (.07, .12), (.05, .32), (.02, .42)], 8, 'y', .5)


PRINTS = ('Orange', 'Teal', 'Purple', 'Red', 'Yellow', 'Blue', 'Pink', 'Green', 'Navy', 'Lemon')


def cloths(m):
    # Des pagnes pendus, avec leur motif, et des piles pliées.
    for k in range(9):
        x, a, b = -2.44 + k * .61, PRINTS[k], PRINTS[(k * 3 + 4) % 10]
        m.block(a, x, 1.02, .34, .56, 1.6, .03)
        for i in range(4):
            for j in range(2):
                m.lathe(b, (x - .13 + j * .26, 1.24 + i * .39 + j * .1, .322), [(.09, 0), (.09, -.006)], 10, 'z')
                m.lathe('White', (x - .13 + j * .26, 1.24 + i * .39 + j * .1, .314), [(.035, 0), (.035, -.004)], 8, 'z')
    for i in range(5):
        for j in range(5):
            m.block(PRINTS[(i * 3 + j) % 10], -2.4 + i * .48, .8 + j * .065, -.24, .42, .06, .45, .012)
    for i in range(3):
        for j in range(4):
            m.block(PRINTS[(i * 2 + j * 3) % 10], .75 + i * .48, .8 + j * .065, -.24, .42, .06, .45, .012)


def pots(m):
    # Marmites en aluminium empilées, seaux et bassines pendus.
    for i, x in enumerate((-2.3, -1.65, -1.05, -.55)):
        y, r = .8, .27 - i * .035
        for k in range(3):
            m.lathe('Tin', (x, y, -.24), [(r * .7, 0), (r, r * .5), (r, r * 1.1), (r * 1.1, r * 1.15), (r * .9, r * 1.1)], 16)
            y += r * 1.15
            r *= .82
        m.dome('Tin', x, y, -.24, r * 1.1, r * .5, 14)
    for i, paint in enumerate(('Red', 'Blue', 'Green', 'Yellow', 'Pink', 'Teal', 'Orange')):
        x = -2.4 + i * .8
        m.lathe(paint, (x, 1.95, .28), [(.13, 0), (.19, .32), (.2, .34)], 14)
        m.beam('Tin', (x, 2.26, .28), (x, 2.6, .28), .02, .02)
    for i in range(6):
        m.beam('Wood', (2.1 + i * .1, .1, .3), (2.05 + i * .1, 1.7, .38), .03, .03)
        m.lathe('Straw', (2.1 + i * .1, .05, .3), [(.11, 0), (.04, .4)], 8)
    for i, paint in enumerate(('Blue', 'Red', 'Green')):
        m.lathe(paint, (.8 + i * .55, .8, -.24), [(.16, 0), (.25, .1), (.26, .11), (.22, .08)], 16)


def shea(m):
    shelves(m, 0, 5.4, ('Cream', 'Ochre', 'Pink', 'White', 'Bronze', 'Lemon'), 4, .2, .1, .16)
    for i in range(4):
        basin(m, -2.35 + i * .6, -.24, 'Ochre', ('Cream', 'Lemon', 'Cream', 'Black')[i])
    for i in range(3):
        for j in range(3 - i):
            m.box('Black', (.8 + j * .2 + i * .1, .85 + i * .1, -.24), (.18, .09, .3), .02)
    for i in range(5):
        m.lathe('Ochre', (1.6 + i * .2, .8, -.24), [(.06, 0), (.07, .1), (.04, .16)], 12)
        m.lathe('Copper', (1.6 + i * .2, .95, -.24), [(.045, 0), (.045, .04), (.001, .042)], 12)


def beads(m):
    m.block('Navy', 0, .9, .38, 5.4, 1.75, .04)
    for k in range(18):
        x, paint = -2.5 + k * .295, PRINTS[(k * 3) % 10]
        for i in range(11):
            a = math.pi * i / 10
            m.lathe(paint if i % 2 else PRINTS[(k + 5) % 10], (x - math.cos(a) * .1, 2.35 - math.sin(a) * (.5 + k % 3 * .22), .33), [(.001, -.036), (.036, 0), (.001, .036)], 6)
    for i in range(8):
        m.block('Wood', -2.5 + i * .3, .8, -.24, .26, .06, .5)
        for j in range(5):
            m.lathe(PRINTS[(i + j * 2) % 10], (-2.5 + i * .3, .87, -.43 + j * .1), [(.07, 0), (.07, .025), (.05, .025)], 12)
    m.lathe('Navy', (1.1, .8, -.24), [(.13, 0), (.11, .08), (.06, .22), (.06, .36), (.01, .37)], 16)
    m.lathe('Yellow', (1.1, .92, -.24), [(.12, 0), (.125, .02), (.1, .04)], 16)
    m.lathe('Red', (1.1, .98, -.24), [(.1, 0), (.105, .02), (.08, .04)], 16)


def masks(m):
    # Des masques inventés : un visage long, des cornes ou une crête, des couleurs différentes.
    for k in range(9):
        x, y = -2.4 + k * .6, 1.55 + k % 2 * .5
        wood, mark = ('Bronze', 'DarkWood', 'Bark')[k % 3], ('White', 'Red', 'Ochre')[k % 3]
        m.blob(wood, (x, y, .34), .16, 1.5, 0., k)
        m.box(wood, (x, y + .03, .19), (.035, .2, .06), .012, 2)
        for s in (-1, 1):
            m.box('Black', (x + s * .065, y + .07, .2), (.06, .02, .03), .004)
            m.box(mark, (x + s * .075, y - .04, .2), (.05, .018, .03), .004)
            if k % 3 == 0:
                m.beam(wood, (x + s * .08, y + .2, .34), (x + s * .17, y + .42, .34), .04, .04, .01)
        m.box('Black', (x, y - .13, .21), (.07, .03, .03), .008)
        if k % 3 == 1:
            m.box(mark, (x, y + .29, .34), (.06, .16, .05), .015)
    # Tam-tams sur le sol, statuettes sur la table.
    for i, x in enumerate((-2.2, -1.3, .9, 1.9)):
        m.lathe('Bronze' if i % 2 else 'DarkWood', (x, .8, -.24), [(.1, 0), (.08, .12), (.16, .36), (.15, .4)], 14)
        m.lathe('Cream', (x, 1.19, -.24), [(.155, 0), (.15, .015), (.001, .017)], 14)
    for x in (-1.8, -.8, 1.4, 2.4):
        m.lathe('DarkWood', (x, .8, -.24), [(.07, 0), (.07, .03), (.035, .05), (.05, .2), (.06, .3), (.025, .33), (.05, .4), (.045, .47), (.005, .5)], 12)


def g_yam(m):
    for k, (x, z, turn) in enumerate(((-.07, 0, 8), (.07, .02, -6))):
        with m.at(x, 0, z, turn):
            m.lathe('Bark', (0, .055, 0), [(.01, -.22), (.045, -.19), (.055, -.05), (.05, .12), (.02, .2)], 14, 'z')
    m.lathe('Cream', (-.095, .055, -.2), [(.043, 0), (.043, -.004), (.001, -.005)], 14, 'z')


def g_okra(m):
    m.lathe('SkyBlue', (0, 0, 0), [(.09, 0), (.14, .05), (.145, .055), (.12, .045)], 24)
    for k in range(22):
        a, r = k * 2.4, .1 * (k / 22) ** .5
        x, z, y = math.cos(a) * r, math.sin(a) * r, .1 - r * .5
        with m.at(x, 0, z, k * 47):
            m.lathe('Green' if k % 3 else 'LightLeaf', (0, y, 0), [(.004, -.05), (.013, .02), (.014, .035), (.005, .05)], 6, 'z')


def g_pineapple(m):
    m.lathe('Ochre', (0, 0, 0), [(.04, 0), (.085, .05), (.095, .12), (.08, .2), (.045, .235)], 20)
    for i in range(6):
        for j in range(10):
            a = 2 * math.pi * (j + i % 2 / 2) / 10
            r = (.075, .089, .096, .094, .086, .068)[i]
            m.blob('Yellow' if (i + j) % 3 else 'Orange', (math.cos(a) * r, .03 + i * .036, math.sin(a) * r), .014, .8, 0., 0, 1)
    for k in range(14):
        a, lean = k * 2.4, .02 + k * .006
        m.beam('Green' if k % 2 else 'DarkGreen', (0, .22, 0), (math.cos(a) * lean, .43 - k * .009, math.sin(a) * lean), .03, .008)


def g_paste(m):
    m.lathe('Ochre', (0, 0, 0), [(.06, 0), (.066, .02), (.066, .12), (.055, .135)], 28)
    m.lathe('Green', (0, .13, 0), [(.062, 0), (.062, .035), (.01, .037)], 28)
    m.lathe('Cream', (0, .035, 0), [(.0675, 0), (.0675, .06)], 28)
    for k in range(4):
        m.lathe('Ochre', (.11 + k % 2 * .03, .016, -.05 + k * .028), [(.004, -.024), (.015, -.014), (.011, 0), (.015, .014), (.004, .024)], 10, 'x')


def g_chili(m):
    m.lathe('Tin', (0, 0, 0), [(.09, 0), (.13, .05), (.135, .055), (.11, .045)], 24)
    for k in range(26):
        a, r = k * 2.4, .1 * (k / 26) ** .5
        with m.at(math.cos(a) * r, 0, math.sin(a) * r, k * 61):
            m.lathe('Red' if k % 3 else 'DarkRed', (0, .095 - r * .5, 0), [(.002, -.045), (.01, 0), (.012, .025), (.003, .03)], 6, 'z')


def g_beef(m):
    m.box('White', (0, .008, 0), (.32, .016, .22), .006, 2)
    m.blob('DarkRed', (-.05, .055, .01), .085, .55, .1, 2)
    m.blob('Red', (.07, .05, -.02), .07, .6, .1, 5)
    m.lathe('Cream', (-.05, .06, -.07), [(.026, 0), (.026, -.02), (.012, -.021)], 14, 'z')
    for x in (-.02, .06):
        m.box('Cream', (x, .095, -.01), (.012, .012, .1), .004)


def g_hen(m):
    m.blob('Bronze', (0, .12, .02), .1, .9, 0., 1)
    m.blob('Bark', (0, .14, .09), .07, 1.1, 0., 2)
    for k in range(4):
        m.beam('Black', (0, .17, .12), (-.045 + k * .03, .29 - abs(k - 1.5) * .02, .2), .03, .014)
    m.beam('Bronze', (0, .15, -.05), (0, .26, -.09), .06, .06, .02)
    m.blob('Bronze', (0, .27, -.095), .036, 1., 0., 0)
    m.box('Red', (0, .315, -.09), (.012, .035, .05), .004)
    m.beam('Yellow', (0, .268, -.125), (0, .26, -.155), .015, .015)
    for s in (-1, 1):
        m.blob('Black', (s * .03, .278, -.112), .006, 1., 0., 0, 1)
        m.blob('Bark', (s * .085, .13, .03), .055, .9, 0., 3)
        m.beam('Yellow', (s * .035, .06, .01), (s * .035, .005, -.005), .012, .012)
        m.box('Yellow', (s * .035, .005, -.02), (.035, .008, .05))


def g_fish(paint, belly):
    def build(m):
        m.box('White', (0, .01, 0), (.44, .02, .2), .008, 2)
        m.lathe(paint, (0, .055, 0), [(.01, -.19), (.04, -.15), (.062, -.05), (.05, .06), (.018, .13)], 18, 'x', .7)
        for s in (-1, 1):
            m.beam(paint, (.12, .055, 0), (.2, .055 + s * .045, 0), .035, .01)
        m.beam(paint, (-.03, .1, 0), (.05, .115, 0), .04, .008)
        m.lathe(belly, (-.13, .066, -.032), [(.011, 0), (.011, -.005), (.001, -.006)], 12, 'z')
        m.lathe('Black', (-.13, .066, -.037), [(.006, 0), (.006, -.003), (.001, -.004)], 10, 'z')
        m.lathe('Lemon', (.02, .025, -.07), [(.03, 0), (.03, .012), (.001, .013)], 16)
    return build


def g_shrimp(m):
    m.lathe('White', (0, 0, 0), [(.1, 0), (.16, .03), (.165, .034), (.14, .028)], 28)
    for k in range(9):
        a = k * 2 * math.pi / 8 if k < 8 else 0
        r = .085 if k < 8 else 0
        for i in range(8):
            b = a + math.pi * (-.55 + i * .16)
            m.blob('Salmon' if i % 2 else 'Orange', (math.cos(a) * r + math.cos(b) * .032, .046 if k < 8 else .066, math.sin(a) * r + math.sin(b) * .032), .017 - i * .0014, .9, 0., 0, 1)


def g_wax(m):
    for k in range(3):
        m.box(('Orange', 'Teal', 'Purple')[k], (0, .035 + k * .065, 0), (.3, .06, .22), .02, 3)
    for i in range(4):
        for j in range(3):
            x, z = -.105 + i * .07, -.07 + j * .07
            m.lathe('Yellow', (x, .195, z), [(.027, 0), (.027, .002), (.001, .0025)], 16)
            m.lathe('White', (x, .1975, z), [(.012, 0), (.012, .001), (.001, .0015)], 12)


def g_scarf(m):
    m.lathe('Bark', (0, 0, 0), [(.05, 0), (.04, .06), (.06, .1), (.075, .17), (.06, .23)], 24)
    m.lathe('Red', (0, .17, 0), [(.078, -.01), (.09, .03), (.085, .08), (.05, .11), (.01, .115)], 24)
    m.lathe('Yellow', (0, .19, 0), [(.0905, 0), (.0915, .02)], 24)
    for s in (-1, 1):
        m.blob('Red', (s * .055, .29, -.03), .042, .7, .05, 3)
    m.blob('Yellow', (0, .28, -.05), .024, 1., 0., 0)


def g_pot(m):
    m.lathe('Tin', (0, .02, 0), [(.08, 0), (.13, .05), (.135, .12), (.145, .125), (.13, .115)], 32)
    m.lathe('Tin', (0, .145, 0), [(.142, 0), (.12, .03), (.03, .05), (.001, .051)], 32)
    m.lathe('Tin', (0, .19, 0), [(.01, 0), (.018, .025), (.001, .035)], 14)
    for s in (-1, 1):
        m.beam('Tin', (s * .13, .11, -.03), (s * .175, .115, 0), .014, .014)
        m.beam('Tin', (s * .175, .115, 0), (s * .13, .11, .03), .014, .014)
    for k in range(3):
        a = k * 2 * math.pi / 3
        m.beam('Tin', (math.cos(a) * .06, .03, math.sin(a) * .06), (math.cos(a) * .085, 0, math.sin(a) * .085), .02, .02)


def g_broom(m):
    m.lathe('Blue', (-.06, 0, 0), [(.08, 0), (.115, .2), (.12, .205), (.1, .2)], 26)
    m.beam('Tin', (-.175, .2, 0), (-.06, .31, 0), .007, .007)
    m.beam('Tin', (.055, .2, 0), (-.06, .31, 0), .007, .007)
    for k in range(24):
        a, r = k * 2.4, .055 * (k / 24) ** .5
        m.beam('Straw', (.13 + math.cos(a) * r, 0, math.sin(a) * r), (.13 + math.cos(a) * r * .3, .36, math.sin(a) * r * .3), .008, .008)
    m.lathe('Red', (.13, .24, 0), [(.03, 0), (.028, .04)], 16)


def g_black_soap(m):
    for k in range(3):
        m.box('Black' if k % 2 else 'DarkGrey', ((-.06, .06, 0)[k], .03 + (.06 if k == 2 else 0), 0), (.11, .058, .15), .014, 3)
    m.lathe('White', (.1, .02, -.1), [(.018, -.018), (.018, .018)], 12)
    m.box('Cream', (0, .121, 0), (.07, .002, .05))


def g_shea(m):
    m.lathe('Bronze', (0, 0, 0), [(.06, 0), (.11, .05), (.12, .085), (.11, .08)], 28)
    m.dome('Cream', 0, .075, 0, .108, .055, 24)
    for k in range(3):
        m.blob('Bark', (.13 + k % 2 * .03, .018, -.08 + k * .035), .02, .8, .05, k)


def ring_of(m, x, y, z, r, count, size, paints, flat=False):
    for i in range(count):
        a = 2 * math.pi * i / count
        m.blob(paints[i % len(paints)], (x + math.cos(a) * r, y + (0 if flat else math.sin(a) * r), z + (math.sin(a) * r if flat else 0)), size, 1., 0., 0, 1)


def g_bracelet(m):
    ring_of(m, -.035, .014, 0, .055, 22, .0085, ('Red', 'Yellow', 'Teal'), True)
    ring_of(m, .045, .014, .03, .055, 22, .0085, ('Blue', 'White'), True)
    ring_of(m, .01, .03, .02, .055, 22, .0085, ('Orange', 'Black', 'Lemon'), True)


def g_beads(m):
    m.lathe('Bark', (0, 0, .03), [(.1, 0), (.09, .05), (.05, .16), (.05, .24), (.01, .245)], 28)
    for ring in range(3):
        for i in range(19):
            a = math.pi * i / 18
            m.blob(('Red', 'Yellow', 'Blue', 'White')[(i + ring) % 4], (math.cos(a) * (.066 + ring * .012), .2 - math.sin(a) * (.06 + ring * .032), -.02 - math.sin(a) * (.045 + ring * .016)), .0095, 1., 0., 0, 1)


def g_mask(m):
    m.blob('Bronze', (0, .2, .02), .1, 1.55, 0., 1)
    m.box('Bronze', (0, .215, -.085), (.026, .13, .04), .01, 3)
    m.box('White', (0, .3, -.065), (.12, .012, .02), .004)
    for s in (-1, 1):
        m.box('Black', (s * .042, .235, -.078), (.045, .013, .02), .005, 2)
        m.box('White', (s * .05, .185, -.072), (.03, .01, .02), .003)
        m.box('White', (s * .053, .165, -.066), (.024, .01, .02), .003)
        m.beam('DarkWood', (s * .05, .33, .02), (s * .11, .42, .02), .03, .03, .008)
        m.beam('DarkWood', (s * .11, .42, .02), (s * .07, .49, .02), .022, .022, .006)
    m.box('Black', (0, .12, -.07), (.045, .022, .02), .008, 2)
    m.lathe('DarkWood', (0, 0, .02), [(.07, 0), (.07, .02), (.015, .025), (.015, .07)], 20)


def g_drum(m):
    m.lathe('Bronze', (0, 0, 0), [(.075, 0), (.05, .12), (.055, .15), (.11, .29), (.11, .33)], 30)
    m.lathe('Cream', (0, .33, 0), [(.113, -.012), (.113, .003), (.001, .005)], 30)
    m.lathe('Red', (0, .3, 0), [(.113, 0), (.115, .012)], 30)
    for i in range(12):
        a, b = 2 * math.pi * i / 12, 2 * math.pi * (i + 1) / 12
        m.beam('White', (math.cos(a) * .115, .305, math.sin(a) * .115), (math.cos((a + b) / 2) * .072, .17, math.sin((a + b) / 2) * .072), .005, .005)
        m.beam('White', (math.cos(b) * .115, .305, math.sin(b) * .115), (math.cos((a + b) / 2) * .072, .17, math.sin((a + b) / 2) * .072), .005, .005)


GOODS = {
    'burger_roi': g_burger, 'frites': g_fries, 'galette_kebab': g_wrap('White'), 'assiette_kebab': g_plate, 'pizza_part': g_pizza(1), 'pizza_entiere': g_pizza(8),
    'poulet_seau': g_bucket, 'poulet_menu': g_chicken, 'tacos_simple': g_tacos(1), 'tacos_geant': g_tacos(2), 'expresso': g_cup('White', 'DarkWood', 'White', True),
    'chocolat_chaud': g_cup('Red', 'Bronze', 'Red', True), 'tarte': g_tart, 'glace_cornet': g_cone, 'glace_pot': g_tub, 'chocolat_tablette': g_bar, 'chocolat_boite': g_chocolates,
    'parfum': g_perfume, 'creme': g_cream, 'coupe': g_scissors, 'tresses': g_braids, 'roman': g_book('DarkGreen', 'Yellow', 'LE GBAKA'), 'bd': g_book('Orange', 'Lemon', 'BD'),
    'casque': g_headset, 'peluche': g_elephant, 'ballon': g_ball, 'jeu_societe': g_game, 'ecouteurs': g_buds, 'batterie': g_battery, 'montre': g_watch, 'collier': g_necklace,
    'solaires': g_glasses, 'vitamines': g_vitamins, 'gel_mains': g_bottle('SkyBlue', 'White', 'White', .035, .16, .5), 'consultation': g_visit, 'maillot': g_sport, 'corde': g_rope,
    'bougie': g_candle, 'coussin': g_cushion, 'seance': g_ticket('Red', 'CINÉMA'), 'popcorn': g_popcorn, 'partie': g_joystick, 'bowling': g_bowling, 'tour_manege': g_ride, 'autos': g_bumper,
    'baguette': g_baguette, 'croissant': g_croissant, 'pain_sucre': g_loaf, 'gateau': g_cake,
    'igname': g_yam, 'gombo_frais': g_okra, 'ananas': g_pineapple, 'arachide': g_paste, 'piment_sec': g_chili, 'gingembre': g_bottle('Lemon', 'Yellow', 'Green', .034, .2, .5), 'boeuf': g_beef,
    'poulet_bicyclette': g_hen, 'capitaine': g_fish('Tin', 'Yellow'), 'crevettes': g_shrimp, 'pagne': g_wax, 'foulard': g_scarf, 'marmite': g_pot, 'balai': g_broom,
    'savon_noir': g_black_soap, 'karite': g_shea, 'bracelet': g_bracelet, 'collier_perles': g_beads, 'masque': g_mask, 'tamtam': g_drum,
}

MODELS = {
    'escalator': escalator, 'ascenseur': lift, 'ascenseur_porte': lift_door, 'etal_pains': bread_stall, 'fontaine_galerie': fountain, 'palmier_galerie': palm, 'verriere_galerie': skylight, 'suspension_galerie': pendant,
    'facade_resto': front('resto', 'Orange', 'Cream', resto), 'facade_douceurs': front('douceurs', 'Bronze', 'Cream', sweets), 'facade_beaute': front('beaute', 'Black', 'Pink', beauty),
    'facade_livres': front('livres', 'Ochre', 'Cream', books), 'facade_jouets': front('jouets', 'Blue', 'Lemon', toys), 'facade_telephones': front('telephones', 'Teal', 'White', phones),
    'facade_bijoux': front('bijoux', 'Black', 'Cream', jewels), 'facade_pharmacie': front('pharmacie', 'Green', 'White', drugs), 'facade_sport': front('sport', 'Navy', 'White', sport),
    'facade_maison': front('maison', 'Blue', 'Cream', home), 'facade_cinema': front('cinema', 'Navy', 'DarkRed', cinema), 'facade_jeux': front('jeux', 'Purple', 'Navy', games, False),
    'facade_mode': front('mode', 'Teal', 'White', fashion, False), 'facade_super': front('super', 'Red', 'White', market, False), 'facade_service': front('service', 'DarkGrey', 'White', service),
    'escalier_marche': stairs, 'facade_marche_vivres': stall('vivres', 'Green', 'White', foods), 'facade_marche_epices': stall('epices', 'Orange', 'Cream', spices),
    'facade_marche_viande': stall('viande', 'Red', 'White', butcher), 'facade_marche_poisson': stall('poisson', 'Blue', 'White', fishes), 'facade_marche_pagnes': stall('pagnes', 'Yellow', 'Navy', cloths),
    'facade_marche_ustensiles': stall('ustensiles', 'Teal', 'White', pots), 'facade_marche_beaute': stall('beaute', 'Pink', 'Cream', shea), 'facade_marche_perles': stall('perles', 'Purple', 'Lemon', beads),
    'facade_marche_masques': stall('masques', 'Ochre', 'DarkRed', masks),
    'facade_fermee': front('fermee', 'Grey', 'White', closed, False),
}

magasin.GOODS.update(GOODS)

if __name__ == '__main__':
    import sys
    for good in sys.argv[1:] or GOODS:
        magasin.photo(good)
