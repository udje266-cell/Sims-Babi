"""Maisons et immeubles des quartiers, à leur vraie taille : étage de 3 à 3,2 m, porte de 2,1 m.

Emprises d'après 21 932 bâtiments d'OpenStreetMap autour des 66 lieux : 14,8 x 8,6 m en médiane,
de 10,6 à 20,8 m de long et de 5,8 à 11,9 m de large pour la moitié du milieu. La façade regarde -z.
"""
import random

from atelier import Model
from batiments import CLOTHES, dish, parapet, railing, sheets, tank
from villas import hip_roof

SHUTTERS = ['Blue', 'Green', 'DeepOrange', 'Teal', 'Red', 'Yellow', 'Navy']
DOORS = ['DarkWood', 'Wood', 'DarkGreen', 'Navy', 'Blue']


def cooler(m, x, y, z):
    m.block('White', x, y, z - .2, .85, .58, .38)
    m.lathe('Grey', (x - .14, y + .29, z - .4), [(.21, 0), (.21, .02)], 10, 'z')
    m.block('DarkGrey', x + .33, y - .9, z - .05, .04, .9, .04)


def laundry(m, x, y, z, width, seed):
    r = random.Random(seed)
    m.beam('Cloth', (x - width / 2, y, z), (x + width / 2, y, z), .02, .02)
    at = x - width / 2 + .1
    while at < x + width / 2 - .4:
        w, h = r.uniform(.35, .6), r.uniform(.55, .95)
        m.box(r.choice(CLOTHES), (at + w / 2, y - h / 2, z), (w, h, .04))
        at += w + r.uniform(.05, .2)


def awning(m, x, y, z, w, depth, paint, other='White'):
    n = 5
    for i in range(n):
        px, color = x - w / 2 + w * (i + .5) / n, other if i % 2 else paint
        m.beam(color, (px, y, z), (px, y - depth * .33, z - depth), w / n, .05)
        m.box(color, (px, y - depth * .33 - .12, z - depth), (w / n, .26, .04))


def shutter(m, x, y, z, w, h, paint, opened=False):
    """Boutique : rideau à lames baissé, ou comptoir garni."""
    if opened:
        m.block('Void', x, y, z + .02, w, h, .05)
        m.block('Wood', x, y, z - .06, w * .9, .95, .2)
        for k in range(2):
            for i in range(8):
                m.box(CLOTHES[(i * 4 + k * 5) % 9], (x - w * .39 + i * w * .11, y + 1.12 + k * .62, z - .03), (w * .08, .28 + .1 * (i % 2), .1))
            m.block('Wood', x, y + .93 + k * .62, z - .02, w * .92, .05, .14)
        m.block(paint, x, y + h - .32, z - .06, w, .32, .16)
    else:
        m.block(paint, x, y, z, w, h, .06)
        for i in range(8):
            m.block(paint, x, y + .15 + i * (h - .2) / 8, z - .05, w - .1, .06, .05)
    for side in (-1, 1):
        m.block('DarkGrey', x + side * (w / 2 + .06), y, z - .03, .12, h + .1, .14)


def pane(m, x, y, z, w=1.2, h=1.25, bars=False, frame='White'):
    """Fenêtre légère : cadre, vitre, montant et appui."""
    m.block(frame, x, y - .07, z - .02, w + .16, h + .14, .08)
    m.block('Glass', x, y, z - .05, w, h, .06)
    m.block(frame, x, y, z - .08, .06, h, .04)
    m.block('Concrete', x, y - .17, z - .1, w + .3, .1, .26)
    if bars:
        for i in range(1, 5):
            m.block('Black', x - w / 2 + w * i / 5, y, z - .13, .03, h, .03)
        m.block('Black', x, y + h * .5, z - .13, w, .03, .03)


def leaf(m, x, y, z, paint, w=.95, h=2.1, frame='White'):
    """Porte à deux panneaux."""
    m.block(frame, x, y, z - .02, w + .2, h + .1, .08)
    m.block(paint, x, y, z - .05, w, h, .08)
    for i in range(2):
        m.block(paint, x, y + .2 + i * .98, z - .09, w * .66, .78, .04)
    m.box('Chrome', (x + w * .38, y + 1., z - .12), (.05, .14, .06))


def pot(m, x, y, z, seed):
    m.lathe('DeepOrange', (x, y, z), [(.15, 0), (.22, .32), (.2, .32)], 8)
    m.blob('Leaf2', (x, y + .62, z), .3, 1.1, .4, seed, 1)


def concession(name, wall, paint, seed):
    """Une cour commune, 12 x 10 m : le long logement au fond, la cuisine sur le côté, le mur et son portail de tôle."""
    m, r = Model(name, 1024, 35, 1.1), random.Random(seed)
    s = 1 if seed % 2 else -1
    # Logement du fond : trois chambres-salons en enfilade.
    m.block(wall, 0, 0, 2.2, 11.8, 2.85, 5.4, .05)
    m.block('Concrete', 0, 0, 2.2, 11.9, .3, 5.5)
    for side in (-1, 1):
        m.prism(wall, [(-.5, 2.8), (2.2, 3.72), (4.9, 2.8)], side * 5.9 - .1, side * 5.9 + .1)
    sheets(m, -6.1, 6.1, (3.86, 2.2), (2.68, -1.5), seed, 1.2)
    sheets(m, -6.1, 6.1, (3.86, 2.2), (2.8, 5.1), seed + 1, 1.2)
    m.beam('Rust', (-6.1, 3.9, 2.2), (6.1, 3.9, 2.2), .4, .06)
    for x in (-5.7, -1.9, 1.9, 5.7):
        m.block('DarkWood', x, 0, -1.3, .14, 2.72, .14)
    m.block('Concrete', 0, 0, -.95, 11.8, .15, .95)
    for i in range(3):
        x = -3.9 + i * 3.9
        leaf(m, x - .85, .15, -.52, paint)
        m.box(r.choice(['Red', 'Yellow', 'Blue', 'Green', 'Orange', 'Purple']), (x - .7, 1.25, -.7), (.5, 1.85, .04))
        pane(m, x + .85, 1.1, -.52, 1.25, 1.15, True, paint)
    # Cuisine et douche sous leur appentis.
    m.block(wall, s * 4.3, 0, -3., 3., 2.3, 2.6, .04)
    sheets(m, s * 4.3 - 1.75, s * 4.3 + 1.75, (2.72, -1.5), (2.35, -4.5), seed + 2, 1.2)
    with m.at(s * 2.8, 0, -3., 90 * s):
        leaf(m, -.55, .02, 0, 'Rust', .8, 1.9, 'Wood')
        m.block('Void', .7, 1.3, -.02, .7, .45, .05)
    # Mur de rue, portail de tôle entrouvert.
    for x0, x1 in ((-6, -s * 1.9 - 1.25), (-s * 1.9 + 1.25, 6)):
        m.block(wall, (x0 + x1) / 2, 0, -4.88, x1 - x0, 1.75, .18, .03)
        m.block('Concrete', (x0 + x1) / 2, 1.75, -4.88, x1 - x0 + .06, .1, .28)
    for t in (-1, 1):
        m.block('Concrete', -s * 1.9 + t * 1.35, 0, -4.88, .3, 2.2, .3, .03)
    m.block(paint, -s * 1.9 - .62, .08, -4.86, 1.2, 1.95, .06)
    for k in range(4):
        m.block(paint, -s * 1.9 - 1.1 + k * .32, .1, -4.91, .05, 1.9, .05)
    m.beam(paint, (-s * 1.9 + 1.2, 1.05, -4.8), (-s * 1.9 + .75, 1.05, -3.75), 1.95, .06)
    for side in (-1, 1):
        m.block(wall, side * 5.92, 0, -2.7, .16, 1.75, 4.4)
    # La cour vit : linge, bassines, mortier, bidons, tabourets.
    laundry(m, -s * 2.6, 2.1, -2.7, 4.2, seed)
    for t in (-2.2, 2.2):
        m.block('Rust', -s * 2.6 + t, 0, -2.7, .06, 2.2, .06)
    for i, color in enumerate(('Blue', 'Red', 'White')):
        m.lathe(color, (-s * 4.6 + i * .62, 0, -3.9 + (i % 2) * .4), [(.24, 0), (.34, .26), (.3, .26), (.2, .05)], 10)
    for i in range(3):
        m.block('Yellow', s * 1.9 + i * .34, .0, -3.6, .28, .46, .2)
    m.lathe('Wood', (-s * .3, 0, -2.4), [(.24, 0), (.15, .12), (.26, .58), (.2, .58)], 10)
    m.beam('DarkWood', (-s * .3, .3, -2.4), (-s * .1, 1.55, -2.3), .07, .07)
    for i in range(4):
        m.box(r.choice(['Tire', 'Concrete', 'Stone']), (r.uniform(-5, 5), 3.35, r.uniform(-.2, .8)), (.36, .16, .28), 0, 1, (r.uniform(0, 90), -18, 0))
    for side in (-1, 1):
        with m.at(side * 5.9, 0, 2.2, -90 * side):
            pane(m, 0, 1.15, 0, 1.1, 1., True, paint)
    with m.at(0, 0, 4.9, 180):
        for i in range(3):
            pane(m, -3.9 + i * 3.9, 1.5, 0, .9, .7, False, paint)
    dish(m, s * 5., 3.1, -.3, 25)
    m.save()


def low_house(name, wall, paint, kind, seed):
    """Petite maison basse en dur, 7 x 6 m, entre deux immeubles : logement, échoppe à rideau, ou logement à toit plat en attente d'un étage."""
    m, r = Model(name, 1024, 35, 1.1), random.Random(seed)
    flat, shop = kind == 2, kind == 1
    front = -2.15
    m.block(wall, 0, 0, .35, 6.6, 3., 5., .05)
    m.block('Concrete', 0, 0, .35, 6.7, .3, 5.1)
    if flat:
        m.block('Concrete', 0, 2.95, .35, 6.8, .2, 5.2, .03)
        parapet(m, wall, 0, 3.1, .35, 6.7, 5.1, .45)
        for x in (-2.9, 2.9):
            for z in (-1.75, 2.45):
                m.block('Concrete', x, 3.1, z, .28, .9, .28)
                for k in (-.07, .07):
                    m.block('Rust', x + k, 4., z + k, .03, .55, .03)
        tank(m, 1.4, 3.15, 1.2)
    else:
        for side in (-1, 1):
            m.prism(wall, [(-2.1, 2.95), (2.8, 3.75), (2.8, 2.95)], side * 3.3 - .1, side * 3.3 + .1)
        m.block(wall, 0, 2.95, 2.75, 6.6, .82, .16)
        sheets(m, -3.45, 3.45, (3.92, 2.95), (2.98, -2.75), seed, 1.15)
        for i in range(3):
            m.box('Concrete', (r.uniform(-2.7, 2.7), 3.45, r.uniform(-.2, .8)), (.36, .16, .28), 0, 1, (r.uniform(0, 90), -9, 0))
    m.block('Concrete', 0, 0, front - .42, 6.6, .15, .8)
    if shop:
        shutter(m, -1.35, .16, front, 2.9, 2.35, paint, seed % 2 == 0)
        awning(m, -1.35, 2.8, front, 3.2, .85, paint)
        leaf(m, 1.5, .16, front, 'DarkWood', .9)
        pane(m, 2.65, 1.2, front, .7, .9, True, paint)
    else:
        leaf(m, -.2, .16, front, paint)
        m.box(r.choice(CLOTHES), (-.05, 1.25, front - .16), (.5, 1.85, .04))
        for x in (-2.1, 2.):
            pane(m, x, 1.1, front, 1.2, 1.1, True, paint)
        laundry(m, 2., 2.55, front - .5, 2.2, seed)
        pot(m, -1.2, .16, front - .5, seed)
    for side in (-1, 1):
        with m.at(side * 3.3, 0, .4, -90 * side):
            pane(m, .4 * side, 1.3, 0, 1., .85, True, paint)
            m.block('Tin', 1.9, .1, -.06, .09, 2.9, .09)
    with m.at(0, 0, 2.85, 180):
        pane(m, -1.6, 1.5, 0, .8, .6, False, paint)
        leaf(m, 1.3, .1, 0, 'Rust', .8, 1.95, 'Wood')
    dish(m, 2.5, 3.3 if not flat else 3.6, -1.2, 25)
    m.save()


def upstairs(name, wall, trim, seed):
    """Maison à étage, 11 x 10 m : la boutique et le portail en bas, le grand balcon des propriétaires en haut."""
    m, r = Model(name, 1024, 35, 1.), random.Random(seed)
    s = 1 if seed % 2 else -1
    front, top = -3.4, 6.5
    m.block(wall, 0, 0, .75, 10.8, top, 8.3, .06)
    m.block('Stone', 0, 0, .75, 10.95, .45, 8.45)
    # Rez-de-chaussée : une boutique ouverte, une fermée, l'entrée.
    for i, x in enumerate((-s * 3.6, -s * .5)):
        shutter(m, x, .15, front - .04, 2.5, 2.45, r.choice(SHUTTERS), i == 0)
        awning(m, x, 3.05, front - .02, 2.8, 1.25, r.choice(['Red', 'Blue', 'Green', 'Orange', 'Teal']))
        m.block('Concrete', x, 0, front - .4, 2.7, .15, .7)
    leaf(m, s * 2.7, .15, front, r.choice(DOORS), 1.05, 2.15)
    pane(m, s * 4.35, 1.15, front, 1.1, 1.2, True)
    m.block('Concrete', s * 2.7, 0, front - .35, 1.5, .15, .7)
    # Balcon filant à colonnes.
    y = 3.25
    m.block('Concrete', 0, y - .1, front - .75, 10.8, .2, 1.6)
    m.block(trim, 0, y + .1, front - 1.48, 10.8, .5, .12)
    railing(m, -5.35, 5.35, y + .55, front - 1.48, 'White', .5, .45)
    for x in (-5.25, -1.75, 1.75, 5.25):
        m.block(wall, x, y + .1, front - 1.42, .26, 2.95, .26)
    for i in range(3):
        x = -3.5 + i * 3.5
        leaf(m, x - .8, y + .1, front, r.choice(DOORS), .95, 2.1)
        pane(m, x + .75, y + 1., front, 1.25, 1.25)
    cooler(m, -s * 4.95, y + 2.3, front)
    laundry(m, s * 2.6, y + 2.5, front - 1.25, 3.2, seed)
    pot(m, -s * 4.7, y + .1, front - 1.1, seed)
    pot(m, s * .2, y + .1, front - 1.1, seed + 3)
    # Toit-terrasse : fers en attente, citerne, antenne.
    m.block(trim, 0, top - .05, -.05, 11., .25, 9.9)
    parapet(m, wall, 0, top + .2, .75, 10.8, 8.3, .7)
    for x in (-5.2, 5.2):
        for z in (-3.1, 4.6):
            for k in (-.09, .09):
                m.block('Rust', x + k, top + .85, z + k, .035, .8, .035)
    tank(m, s * 3.6, top + .2, 2.8)
    dish(m, -s * 3.4, top + .2, 0, 25)
    for side in (-1, 1):
        with m.at(side * 5.4, 0, .75, -90 * side):
            for floor in range(2):
                for i in range(3):
                    pane(m, -2.6 + i * 2.6, floor * 3.15 + 1.2, 0, 1., 1.15)
            cooler(m, 1.3, 4., 0)
    with m.at(0, 0, 4.9, 180):
        for floor in range(2):
            for i in range(3):
                pane(m, -3.4 + i * 3.4, floor * 3.15 + 1.2, 0, 1.1, 1.1)
    m.save()


def tenement(name, wall, trim, second, floors, seed):
    """Immeuble de rapport, 18 x 12 m : cinq boutiques, puis deux ou trois étages de balcons autour de la cage d'escalier."""
    m, r = Model(name, 1024, 35, 1.), random.Random(seed)
    base, storey, front = 3.6, 3.05, -4.5
    top = base + floors * storey
    m.block(wall, 0, 0, .7, 17.6, top, 10.4, .06)
    m.block('Stone', 0, 0, .7, 17.75, .4, 10.55)
    opened = {seed % 5, (seed + 2) % 5}
    for i in range(5):
        x = -7. + i * 3.5
        if i == 2:
            leaf(m, x, .15, front, r.choice(DOORS), 1.5, 2.35)
            m.block('Concrete', x, 2.75, front - .6, 2.4, .14, 1.2)
        else:
            shutter(m, x, .12, front - .04, 2.75, 2.6, r.choice(SHUTTERS), i in opened)
            awning(m, x, 3.2, front - .02, 3.1, 1.3, r.choice(['Red', 'Blue', 'Green', 'Orange', 'Yellow', 'Teal']), 'White')
        if i:
            m.block(trim, x - 1.75, 0, front - .1, .32, base, .3)
    m.block('Concrete', 0, 0, front - .5, 17.6, .12, .95)
    # Cage d'escalier en saillie, claustra de haut en bas.
    m.block(second, 0, base - .1, front - .3, 2.7, top - base + 1.5, .8, .05)
    for floor in range(floors):
        y = base + floor * storey
        m.block('Void', 0, y + .5, front - .72, 1.8, 1.9, .06)
        for i in range(4):
            m.block(wall, -.66 + i * .44, y + .5, front - .76, .12, 1.9, .08)
        for i in range(3 if floors < 3 else 2):
            m.block(wall, 0, y + .85 + i * .7, front - .77, 1.8, .1, .08)
        for side in (-1, 1):
            cx = side * 5.1
            m.block('Concrete', cx, y - .1, front - .7, 7.4, .2, 1.45)
            if (floor + (side > 0)) % 2:
                m.block(trim, cx, y + .1, front - 1.36, 7.4, .9, .12)
                m.block('White', cx, y + 1., front - 1.36, 7.4, .08, .2)
            else:
                m.block(trim, cx, y + .1, front - 1.36, 7.4, .35, .12)
                railing(m, cx - 3.65, cx + 3.65, y + .35, front - 1.36, 'White', .65 if floors < 3 else 1.2, .62)
            for x in (cx - 3.6, cx, cx + 3.6):
                m.block(wall, x, y + .1, front - 1.3, .2, storey - .2, .22)
            for i in (-1, 1):
                leaf(m, cx + i * 1.8 - .75, y + .1, front, r.choice(DOORS), .9, 2.1)
                pane(m, cx + i * 1.8 + .6, y + .95, front, 1.2, 1.2)
            if (floor + side + seed) % 3 == 0:
                cooler(m, cx + 3.05, y + 2.25, front)
            if (floor * 2 + (side > 0) + seed) % 3:
                laundry(m, cx + r.uniform(-1.6, 1.6), y + 2.45, front - 1.15, 2.6, seed * 9 + floor * 2 + side)
            else:
                pot(m, cx + side * 3., y + .1, front - 1.05, seed + floor)
        for side in (-1, 1):
            with m.at(side * 8.8, 0, .7, -90 * side):
                for i in range(3 if floors < 3 else 2):
                    pane(m, -3.3 + i * (3.3 if floors < 3 else 6.6), y + .95, 0, 1.1, 1.2)
        with m.at(0, 0, 5.9, 180):
            for i in range(5 if floors < 3 else 4):
                x = -7 + i * (3.5 if floors < 3 else 4.67)
                if floors < 3:
                    m.block('White', x, y + .88, -.02, 1.36, 1.3, .08)
                m.block('Glass', x, y + .95, -.05, 1.2, 1.15, .06)
    m.block(trim, 0, top - .05, 0, 17.9, .25, 11.9)
    parapet(m, wall, 0, top + .2, .7, 17.6, 10.4, .75)
    m.block(wall, 0, top + .2, 2.6, 3., 2.3, 3.2, .05)
    m.block('Concrete', 0, top + 2.5, 2.6, 3.4, .15, 3.6)
    leaf(m, 0, top + .2, 1., 'Rust', .85, 1.95)
    tank(m, 5.6, top + .2, 3.2)
    dish(m, -3.4, top + .2, 0, 30)
    if floors < 3:
        tank(m, -6., top + .2, 3.)
        laundry(m, 5., top + 1.9, -.6, 3.6, seed + 50)
        for x in (3.1, 6.9):
            m.block('Rust', x, top + .2, -.6, .06, 1.8, .06)
    m.save()


def walled_villa(name, wall, trim, roof, seed):
    """Villa close, 18 x 15 m avec sa clôture : avant-corps, terrasse à colonnes, garage, toit de tuiles et jardinet."""
    m, r = Model(name, 1024, 35, .7), random.Random(seed)
    s = 1 if seed % 2 else -1
    top, z, front = 6.5, 2., -2.8
    m.block('Stone', 0, 0, z, 14.2, .4, 9.8)
    m.block(wall, 0, .3, z, 14., top - .3, 9.6, .06)
    m.block(wall, s * 4.4, .3, front - .5, 5.2, top - .3, 1.4, .05)
    m.block(trim, 0, 3.3, z, 14.15, .2, 9.75)
    m.block(trim, s * 4.4, 3.3, front - .5, 5.35, .2, 1.5)
    hip_roof(m, 0, top, z, 15.2, 10.8, 2.5, roof)
    hip_roof(m, s * 4.4, top, front + .4, 6., 4.4, 1.6, roof)
    for floor in range(2):
        for i in (-1, 1):
            pane(m, s * 4.4 + i * 1.25, floor * 3.2 + 1.2, front - 1.2, 1.5, 1.45, floor == 0)
    # Séjour vitré derrière la terrasse couverte, balcon au-dessus.
    cx = -s * 2.6
    m.block('Stone', cx, 0, front - .9, 8.6, .35, 2.2)
    leaf(m, cx + s * 2.6, .35, front, r.choice(['DarkWood', 'Navy']), 1.1, 2.2)
    m.block('White', cx - s * .8, .35, front - .02, 3.9, 2.35, .1)
    for i in range(3):
        m.block('Glass', cx - s * .8 - 1.25 + i * 1.25, .42, front - .06, 1.15, 2.2, .08)
    for x in (-4., 0, 4.):
        m.lathe('White', (cx + x, .35, front - 1.75), [(.24, 0), (.24, .2), (.15, .32), (.14, 2.6), (.24, 2.78)], 10)
    m.block(trim, cx, 3.1, front - .9, 8.7, .25, 2.2)
    railing(m, cx - 4.25, cx + 4.25, 3.35, front - 1.9, 'White', .95, .55)
    for i in range(3):
        x = cx - 2.8 + i * 2.8
        if i == 1:
            m.block('White', x, 3.4, front - .02, 1.9, 2.3, .1)
            for k in (-1, 1):
                m.block('Glass', x + k * .45, 3.48, front - .06, .84, 2.15, .08)
        else:
            pane(m, x, 4.35, front, 1.3, 1.3)
    cooler(m, cx + s * 4., 5.6, front)
    for side in (-1, 1):
        with m.at(side * 7., 0, z, -90 * side):
            for floor in range(2):
                for i in range(3):
                    pane(m, -3 + i * 3, floor * 3.2 + 1.2, 0, 1.1, 1.25)
    with m.at(0, 0, 6.8, 180):
        for floor in range(2):
            for i in range(4):
                pane(m, -4.8 + i * 3.2, floor * 3.2 + 1.2, 0, 1.1, 1.2)
    # Clôture enduite, portail coulissant, portillon, lampes.
    gate = s * 4.6
    for x0, x1 in ((-9, min(gate - 1.9, gate + 1.9)), (max(gate - 1.9, gate + 1.9), 9)):
        a, b = x0, x1
        if x0 < -s * 1. < x1:
            a, b = (x0, -s * 1. - .55), (-s * 1. + .55, x1)
            for p, q in (a, b):
                m.block(wall, (p + q) / 2, 0, -7.35, q - p, 1.9, .2)
                m.block(trim, (p + q) / 2, 1.9, -7.35, q - p, .12, .32)
        else:
            m.block(wall, (a + b) / 2, 0, -7.35, b - a, 1.9, .2)
            m.block(trim, (a + b) / 2, 1.9, -7.35, b - a, .12, .32)
    m.block('Navy', gate, .1, -7.33, 3.8, 2., .08)
    for i in range(9):
        m.block('Chrome', gate - 1.7 + i * .425, .15, -7.4, .05, 1.9, .04)
    leaf(m, -s * 1., .05, -7.36, 'Navy', .95, 1.95, 'Stone')
    for x in (gate - 2.05, gate + 2.05):
        m.block('Stone', x, 0, -7.35, .4, 2.35, .4, .03)
        m.lathe('Lamp', (x, 2.35, -7.35), [(.08, 0), (.19, .14), (.19, .26), (.06, .4)], 8)
    for side in (-1, 1):
        m.block(wall, side * 8.92, 0, 0, .16, 1.9, 14.6)
    m.block(wall, 0, 0, 7.32, 17.8, 1.9, .16)
    m.block('Concrete', gate, 0, -5.6, 3.6, .05, 3.4)
    for i, x in enumerate((-8., -5.6, -3.2, 1.2)):
        m.blob('Leaf2' if i % 2 else 'Leaf3', (-s * abs(x) if x < 0 else s * x, .6, -6.5), .62, .9, .4, i + seed, 1)
    m.blob('Pink', (-s * 8.2, 2.1, -7.2), .75, .7, .5, seed, 1)
    m.save()


def residence(name, wall, trim, second, floors, seed):
    """Petite résidence moderne, 20 x 12 m : hall vitré, balcons en verre, bandeaux de couleur."""
    m, r = Model(name, 1024, 35, .7), random.Random(seed)
    base, storey, front = 3.6, 3.1, -4.6
    top = base + floors * storey
    m.block(wall, 0, 0, .7, 19.6, top, 10.4, .06)
    m.block('Stone', 0, 0, .7, 19.75, .5, 10.55)
    m.block('DarkGrey', 0, 0, front - .03, 3.6, 3., .1)
    for i in range(3):
        m.block('Glass', -1.15 + i * 1.15, .15, front - .08, 1.05, 2.6, .06)
    m.block(second, 0, 3.05, front - .9, 5.2, .28, 1.9, .04)
    for side in (-1, 1):
        for i in range(2):
            x = side * (4.2 + i * 3.7)
            m.block('White', x, .4, front - .02, 3.1, 2.5, .08)
            m.block('Glass', x, .5, front - .06, 2.9, 2.3, .08)
            m.block('White', x, .5, front - .1, .08, 2.3, .06)
            m.block(second, x, 2.95, front - .08, 3.3, .45, .14)
        pot(m, side * 2.4, 0, front - .6, seed + side)
    m.block(second, 0, base, front - .15, 3., top - base + 1.2, .5, .04)
    for floor in range(floors):
        y = base + floor * storey
        m.block('Glass', 0, y + .5, front - .42, 2., 1.9, .06)
        m.block('White', 0, y + .5, front - .46, .08, 1.9, .04)
        for side in (-1, 1):
            for i in range(2):
                x = side * (3.75 + i * 4.1)
                m.block('White', x, y - .12, front - .75, 3.7, .24, 1.6)
                m.block('LightGlass', x, y + .15, front - 1.48, 3.6, .85, .05)
                m.block('Chrome', x, y + 1., front - 1.48, 3.7, .06, .08)
                m.block('White', x - .55, y + .1, front - .02, 2.1, 2.3, .08)
                for k in (-1, 1):
                    m.block('Glass', x - .55 + k * .5, y + .16, front - .06, .94, 2.15, .08)
                m.block(second if (i + floor) % 2 else trim, x + 1.25, y + .1, front - .02, 1.1, 2.6, .08)
                if (i + floor + seed) % 3 == 0:
                    cooler(m, x + 1.2, y + .25, front - .05)
                if (i * 2 + floor + side + seed) % 4 == 0:
                    pot(m, x + 1.3, y + .12, front - 1.15, i + floor)
            with m.at(side * 9.8, 0, .7, -90 * side):
                for i in range(3):
                    pane(m, -3.3 + i * 3.3, y + .95, 0, 1.3, 1.25)
        with m.at(0, 0, 5.9, 180):
            for i in range(6):
                m.block('White', -8 + i * 3.2, y + .88, -.02, 1.36, 1.3, .08)
                m.block('Glass', -8 + i * 3.2, y + .95, -.05, 1.2, 1.15, .06)
    m.block(trim, 0, top - .05, .3, 19.9, .3, 11.4)
    parapet(m, wall, 0, top + .25, .7, 19.6, 10.4, .8)
    m.block(wall, 3., top + .25, 2.8, 3.4, 2.4, 3.4, .05)
    m.block(trim, 3., top + 2.65, 2.8, 3.8, .16, 3.8)
    for i in range(3):
        m.block('Grey', -6.5 + i * 2.2, top + .25, 2.4, 1.5, 1., 1.1)
    tank(m, 7.6, top + .25, 3.)
    m.save()


def offices(name, wall, glass, accent, floors, seed):
    """Immeuble de bureaux du Plateau, 20 x 14 m : arcade, bandeaux de vitres et brise-soleil."""
    m = Model(name, 1024, 35, .8)
    base, storey, front = 4.6, 3.3, -6.3
    top = base + floors * storey
    m.block(wall, 0, 0, 1.2, 19, base, 11.2, .05)
    m.block('Glass', 0, .3, -4.46, 17.6, 3.6, .12)
    for i in range(6):
        m.block('White', -7.5 + i * 3., .3, -4.55, .12, 3.6, .1)
    m.block(wall, 0, base, .2, 19.6, top - base, 13., .06)
    for i in range(7):
        m.block('Stone', -9.3 + i * 3.1, 0, -5.9, .7, base, .7, .04)
    m.block('Concrete', 0, 0, -.1, 19.8, .15, 13.4)
    m.block(accent, 0, base - .5, front - .05, 19.7, .6, .2)
    for floor in range(floors):
        y = base + floor * storey
        for yaw, wide, deep in ((0, 18.8, 6.3), (180, 18.8, 6.7)):
            with m.at(0, 0, 0, yaw):
                m.block(glass, 0, y + .95, -deep - .02, wide, 1.85, .08)
                n = 13 if yaw == 0 else 7
                for i in range(n):
                    m.block('White' if yaw else wall, -wide / 2 + wide * i / (n - 1), y + .3, -deep - (.05 if yaw else .28), .16, 3., .16 if yaw else .5)
                if yaw == 0:
                    m.block('White', 0, y + 2.85, -deep - .3, wide + .4, .14, .7)
        for side in (-1, 1):
            with m.at(side * 9.8, 0, .2, -90 * side):
                m.block(glass, 0, y + .95, -.02, 11.6, 1.85, .08)
                for i in range(6):
                    m.block('White', -5.8 + i * 2.32, y + .95, -.06, .12, 1.85, .08)
    m.block(accent, 0, top, .2, 20, .5, 13.4, .05)
    parapet(m, wall, 0, top + .5, .2, 19.6, 13, .7)
    m.block(wall, -3, top + .5, 2., 6, 2.6, 5, .06)
    for i in range(3):
        m.block('Grey', 3. + i * 2.3, top + .5, 2.6, 1.7, 1.3, 2.2, .04)
    m.lathe('Grey', (-3, top + 3.1, 2.), [(.12, 0), (.05, 5.)], 8)
    dish(m, 6.5, top + .5, -2.5, 20)
    m.save()


def slab_tower(name):
    """Tour de logements des années soixante-dix, 24 x 13 m et douze étages : loges creusées entre des voiles clairs, pignon peint."""
    m, r = Model(name, 1024, 30, .8), random.Random(5)
    base, storey, floors, front = 3.8, 2.95, 12, -5.6
    top = base + floors * storey
    m.block('Cream', 0, 0, .9, 23, top, 10.6, .06)
    m.block('Stone', 0, 0, .9, 23.2, .5, 10.8)
    for i in range(5):
        x = -9.2 + i * 4.6
        if i == 2:
            leaf(m, x, .12, -4.42, 'DarkWood', 2., 2.4)
            m.block('Concrete', x, 2.8, -5.4, 4., .18, 2.2)
        else:
            shutter(m, x, .1, -4.45, 3., 2.6, r.choice(SHUTTERS))
    # Neuf voiles sur toute la hauteur : huit travées de loges.
    for i in range(9):
        m.block('Beige', -11.36 + i * 2.84, 0, front + .55, .3, top + .3, 1.5)
    for floor in range(floors):
        y = base + floor * storey
        m.block('White', 0, y - .1, front + .6, 23, .2, 1.4)
        m.block('Beige', 0, y + .1, front + .02, 22.9, .85, .14)
        m.block('Void', 0, y + .95, -4.45, 22.6, 1.9, .06)
        for i in range(8):
            x = -9.94 + i * 2.84
            m.block(DOORS[r.randrange(len(DOORS))] if r.random() < .4 else 'Glass', x - .5, y + .1, -4.52, .95, 2.1, .06)
            if r.random() < .22:
                m.block(r.choice(['Red', 'Blue', 'Yellow', 'White', 'Green']), x + .5, y + .75, front - .1, .9, .75, .04)
        with m.at(0, 0, 6.2, 180):
            for i in range(6):
                m.block('Glass', -9.6 + i * 3.84, y + .9, -.03, 1.3, 1.2, .06)
            m.block('White', 0, y - .1, -.03, 23, .16, .08)
    # Les pignons peints : de grandes bandes de couleur.
    for side in (-1, 1):
        for i, paint in enumerate(('DarkGreen', 'Green', 'Teal')):
            m.block(paint, side * 11.52, 4.5 + i * 1.5, -1.8 + i * 2.7, .06, top - 7. - i * 4, 2.4)
    m.block('White', 0, top, .3, 23.6, .3, 12)
    parapet(m, 'Cream', 0, top + .3, .9, 23, 10.6, .8)
    m.block('Cream', -4, top + .3, 1.5, 6, 3.2, 5, .06)
    m.block('Concrete', -4, top + 3.5, 1.5, 6.5, .2, 5.5)
    tank(m, 4, top + .3, 2.5)
    tank(m, 7, top + .3, 2.5)
    m.lathe('Grey', (-4, top + 3.7, 1.5), [(.12, 0), (.05, 5.)], 8)
    m.save()


def _all():
    found = {}
    for i, (wall, paint) in enumerate((('Cream', 'Blue'), ('Salmon', 'DarkGreen'), ('Mint', 'DarkWood'), ('Beige', 'Teal'))):
        found[f'concession_{i}'] = lambda i=i, a=wall, b=paint: concession(f'concession_{i}', a, b, i + 1)
    for i, (wall, paint, kind) in enumerate((('Beige', 'Teal', 0), ('SkyBlue', 'Red', 1), ('Cream', 'DarkGreen', 2))):
        found[f'maison_basse_{i}'] = lambda i=i, a=wall, b=paint, k=kind: low_house(f'maison_basse_{i}', a, b, k, i + 1)
    for i, (wall, trim) in enumerate((('Cream', 'DeepOrange'), ('SkyBlue', 'White'), ('Ochre', 'Cream'))):
        found[f'maison_etage_{i}'] = lambda i=i, a=wall, b=trim: upstairs(f'maison_etage_{i}', a, b, i + 2)
    for i, (wall, trim, second, floors) in enumerate((('Salmon', 'White', 'Cream', 3), ('Cream', 'Teal', 'Ochre', 2), ('Mint', 'White', 'Teal', 3), ('Ochre', 'Cream', 'DeepOrange', 2), ('Concrete', 'Cream', 'Beige', 3))):
        found[f'immeuble_rue_{i}'] = lambda i=i, a=wall, b=trim, c=second, f=floors: tenement(f'immeuble_rue_{i}', a, b, c, f, i + 1)
    for i, (wall, trim, roof) in enumerate((('Cream', 'White', 'Tile'), ('White', 'Beige', 'Tile'), ('Beige', 'White', 'Roof'))):
        found[f'villa_close_{i}'] = lambda i=i, a=wall, b=trim, c=roof: walled_villa(f'villa_close_{i}', a, b, c, i + 1)
    for i, (wall, trim, second, floors) in enumerate((('White', 'Grey', 'Teal', 3), ('Cream', 'White', 'DeepOrange', 4))):
        found[f'residence_{i}'] = lambda i=i, a=wall, b=trim, c=second, f=floors: residence(f'residence_{i}', a, b, c, f, i + 1)
    for i, (wall, glass, accent, floors) in enumerate((('Cream', 'Glass', 'Navy', 6), ('White', 'LightGlass', 'Teal', 8))):
        found[f'bureaux_{i}'] = lambda i=i, a=wall, b=glass, c=accent, f=floors: offices(f'bureaux_{i}', a, b, c, f, i)
    found['tour_logis'] = lambda: slab_tower('tour_logis')
    return found


MODELS = _all()
