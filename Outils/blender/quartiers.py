"""Repères des quartiers et des cités : ce qui les fait reconnaître. Aucun vrai nom, seulement des mots communs. La façade regarde -z."""
import math
import random

from atelier import Model
from batiments import CLOTHES, arch, awning, cooler, dish, door, flag, laundry, parapet, railing, sheets, shutter, tank, window
from marche import bench


def water_tower():
    """Château d'eau de béton : fût nervuré, cuve évasée, coursive et antennes."""
    m = Model('chateau_eau', 1024, 40, .8)
    m.lathe('Stone', (0, 0, 0), [(4.4, 0), (4.4, .3), (3.4, .5)], 24)
    m.lathe('Concrete', (0, .4, 0), [(2.1, 0), (1.85, 2), (1.75, 13.2), (2.3, 14.4)], 20)
    for i in range(8):
        a = math.pi / 4 * i
        x, z = math.cos(a), math.sin(a)
        m.beam('Beige', (x * 2.5, .3, z * 2.5), (x * 1.95, 13.8, z * 1.95), .42, .42, .04)
        m.beam('Beige', (x * 1.95, 13.6, z * 1.95), (x * 4.9, 17.5, z * 4.9), .4, .4, .04)
    m.lathe('Concrete', (0, 14.2, 0), [(2.2, 0), (4.95, 3.4), (5.25, 4.1), (5.25, 6.6), (4.9, 7.1), (2.2, 7.9), (.9, 8.05)], 32)
    m.lathe('SkyBlue', (0, 18.75, 0), [(5.29, 0), (5.29, .75)], 32)
    m.lathe('White', (0, 18.45, 0), [(5.31, 0), (5.31, .24)], 32)
    m.lathe('Concrete', (0, 22.2, 0), [(.95, 0), (.95, .75), (.2, 1.)], 14)
    # Garde-corps du sommet.
    for i in range(16):
        a, b = math.pi / 8 * i, math.pi / 8 * (i + 1)
        p, q = (math.cos(a) * 4.6, math.sin(a) * 4.6), (math.cos(b) * 4.6, math.sin(b) * 4.6)
        m.beam('White', (p[0], 21.3, p[1]), (p[0], 22.25, p[1]), .05, .05)
        m.beam('White', (p[0], 22.25, p[1]), (q[0], 22.25, q[1]), .05, .05)
    for x, z, h in ((1.8, 1, 1.4), (-1.6, 1.4, 1.)):
        m.beam('Grey', (x, 21.7, z), (x, 21.9 + h, z), .07, .07)
        m.block('White', x, 21.8 + h * .5, z - .1, .22, h * .5, .12)
    # Porte, échelle à crinoline, conduite.
    door(m, 0, .45, -2.08, 1., 2.1, 'Blue', 'White')
    for s in (-1, 1):
        m.beam('Rust', (2.15, .5, s * .22), (2.05, 14.4, s * .22), .05, .05)
    for i in range(26):
        m.beam('Rust', (2.14, 1 + i * .52, -.22), (2.14, 1 + i * .52, .22), .035, .035)
    m.lathe('Teal', (-2.35, .4, -.6), [(.17, 0), (.17, 13.4)], 10)
    m.block('Concrete', -3, 0, -.6, 1.5, 1., 1.2, .05)
    m.lathe('Red', (-3, 1.35, -.6), [(.26, -.03), (.26, .03)], 12, 'z')
    m.save()


def big_block():
    """Le grand bloc de logements des années soixante : quatre étages de loggias, cages d'escalier ajourées."""
    m, r = Model('grand_bloc', 1024, 35, 1.1), random.Random(5)
    top = 15.4
    m.block('Cream', 0, 0, .7, 29.6, top, 7.4, .06)
    m.block('Stone', 0, 0, .7, 29.8, .5, 7.6, .04)
    for x in (-9.9, 0, 9.9):
        # Cage d'escalier : claustra de haut en bas.
        m.block('Ochre', x, 0, -3.35, 2.6, top + .9, 1.1, .05)
        m.block('Void', x, .1, -3.93, 1.3, 2.3, .06)
        m.block('Concrete', x, 2.6, -4.3, 2.2, .14, 1., .03)
        for k in range(4):
            y = 3.4 + k * 3
            m.block('Void', x, y, -3.92, 1.7, 2.1, .06)
            for i in range(3):
                m.block('Cream', x - .45 + i * .45, y, -3.97, .1, 2.1, .08)
            for i in range(2):
                m.block('Cream', x, y + .4 + i * .6, -3.97, 1.7, .1, .08)
    for floor in range(5):
        y = .3 + floor * 3
        for x0, x1 in ((-14.7, -11.3), (-8.5, -1.4), (1.4, 8.5), (11.3, 14.7)):
            w, x = x1 - x0, (x0 + x1) / 2
            n = 2 if w > 5 else 1
            if floor:
                m.block('Concrete', x, y - .16, -3.5, w, .18, 1.1)
                paint = ('Ochre', 'White', 'Salmon', 'White')[floor % 4]
                m.block(paint, x, y + .02, -4., w, .85, .1)
                m.block('White', x, y + .87, -4., w + .04, .08, .18)
            for i in range(n):
                cx = x0 + w * (i + .5) / n
                if floor == 0 and r.random() < .3:
                    shutter(m, cx, .1, -3.03, 2.2, 1.2, r.choice(['Blue', 'Green', 'Teal', 'Red']))
                    m.block('White', cx, 1.3, -3.03, 2.2, 1.1, .1)
                    continue
                m.block(r.choice(['DarkWood', 'Wood', 'DarkGreen']), cx - .75, y, -3.02, .85, 2.05, .08)
                m.block('White', cx + .65, y + .82, -3.0, 1.25, 1.3, .06)
                m.block('Glass', cx + .65, y + .9, -3.05, 1.05, 1.1, .06)
            if floor % 2 and r.random() < .25:
                laundry(m, x + r.uniform(-.6, .6), y + 2.3, -3.85, min(w - .8, 2.6), floor * 9 + int(x0))
        # Arrière et pignons.
        with m.at(0, 0, 4.4, 180):
            for i in range(9):
                if i < 8:
                    m.block('Glass', -11.4 + i * 3.25, y + .95, -.01, 1.2, 1.1, .06)
                if (i * 2 + floor * 3) % 22 == 4:
                    cooler(m, -13 + i * 3.25 + 1.3, y + 1., 0)
        for s in (-1, 1):
            with m.at(s * 14.8, 0, .7, -90 * s):
                m.block('Ochre', 0, y - .1, -.01, 1.5, 2.8, .1)
                m.block('Glass', 0, y + .9, -.05, .8, 1.1, .08)
    m.block('Concrete', 0, top, .3, 30, .2, 8.6, .04)
    parapet(m, 'Cream', 0, top + .2, .7, 29.6, 7.4, .5)
    for x, z in ((-12, 2),):
        tank(m, x, top + .2, z)
    for i, x in enumerate((7.5,)):
        dish(m, x, top + .2, 0, 20 - i * 25)
    m.save()


def red_row(name, wall, trim, seed):
    """Quatre logements accolés sous un même toit de tuiles rouges, chacun son perron et son jardinet."""
    m, r = Model(name, 1024, 35, .9), random.Random(seed)
    m.block(wall, 0, 0, 1., 23.4, 2.95, 6.2, .05)
    m.block('Stone', 0, 0, 1., 23.6, .3, 6.4, .03)
    for x in (-11.7, 11.7):
        m.prism(wall, [(-2.1, 2.9), (1., 4.75), (4.1, 2.9)], x - .1, x + .1)
    # Rangs de tuiles sur les deux pans.
    for s in (-1, 1):
        for i in range(6):
            t0, t1 = i / 6, (i + 1.18) / 6
            z0, z1 = 1 + s * 4.05 * t0, 1 + s * 4.05 * min(1, t1)
            y0, y1 = 5.02 - 2.36 * t0, 5.02 - 2.36 * min(1, t1)
            m.beam('Tile' if i % 2 else 'Red', (0, y0, z0), (0, y1, z1), 24, .1)
    m.lathe('Rust', (0, 5.06, 1.), [(.14, -12), (.14, 12)], 8, 'x')
    for i in range(4):
        x = -8.78 + i * 5.85
        paint = r.choice(['Blue', 'DarkGreen', 'DarkWood', 'Teal'])
        door(m, x - 1.25, .3, -2.12, .95, 2.1, paint)
        window(m, x + 1., 1.15, -2.12, 1.4, 1.15, paint, True)
        m.block('Concrete', x - 1.25, 0, -2.6, 1.7, .22, 1., .03)
        # Séparation, avec un muret et sa grille devant.
        if i:
            m.block(wall, x - 2.93, 0, -2.95, .16, 1.5, 1.7, .03)
        m.block(trim, x + .55, 0, -3.95, 4.2, .75, .16, .03)
        for k in range(9):
            m.block('White', x - 1.35 + k * .47, .75, -3.95, .05, .55, .05)
        m.beam('White', (x - 1.5, 1.32, -3.95), (x + 2.6, 1.32, -3.95), .06, .05)
        m.block(paint, x - 2.15, .05, -3.95, 1., 1.25, .06, .02)
        if i % 2 == seed % 2:
            m.blob('Leaf2', (x + 1.6, .6, -3.2), .55, 1., .4, i + seed, 1)
            m.blob('Pink', (x + 1.75, .95, -3.35), .28, .8, .5, i + seed, 1)
        else:
            laundry(m, x + .9, 1.95, -3.1, 2.2, seed * 3 + i)
            for k in (-.3, 2.1):
                m.beam('Rust', (x + k, 0, -3.1), (x + k, 2., -3.1), .05, .05)
        dish(m, x + .3, 3.9, -.6, 15 + 20 * i)
    for s in (-1, 1):
        with m.at(s * 11.7, 0, 1, -90 * s):
            window(m, 0, 1.15, 0, 1.1, 1.1, 'White', True)
    with m.at(0, 0, 4.1, 180):
        for i in range(8):
            window(m, -10.2 + i * 2.92, 1.35, 0, .8, .8, 'White', False, False, False)
    m.save()


def market():
    """Le marché couvert du quartier : charpente métallique, double toit, ouvert de tous les côtés."""
    m = Model('marche_quartier', 1024, 35, .9)
    m.block('Concrete', 0, 0, 0, 19.6, .07, 11.6)
    for x in (-9.3, -3.1, 3.1, 9.3):
        for z in (-5.3, 0, 5.3):
            if z == 0 and abs(x) < 5:
                continue
            m.block('Concrete', x, 0, z, .42, .55, .42, .04)
            m.block('Teal', x, .5, z, .2, 3.5 if z else 5., .2)
        # Ferme triangulée.
        for s in (-1, 1):
            m.beam('Teal', (x, 3.95, s * 5.9), (x, 5.45, s * 1.5), .12, .16)
            m.beam('Teal', (x, 3.95, s * 2.8), (x, 4.95, s * 2.8), .07, .07)
            m.beam('Teal', (x, 3.95, s * 2.8), (x, 5.45, s * 1.5), .07, .07)
        m.beam('Teal', (x, 3.95, -5.9), (x, 3.95, 5.9), .1, .12)
        for s in (-1, 1):
            m.beam('Teal', (x, 5.4, s * 1.4), (x, 5.95, s * 1.4), .1, .1)
    for s in (-1, 1):
        sheets(m, -10, 10, (5.52, s * 1.3), (3.98, s * 6), 3 + s, 1.25)
        sheets(m, -10, 10, (6.45, 0), (5.92, s * 1.9), 5 + s, 1.25)
        m.beam('Teal', (-9.9, 3.92, s * 5.4), (9.9, 3.92, s * 5.4), .1, .16)
        m.box('Yellow', (0, 3.75, s * 6.02), (20, .36, .06), .01)
        for i in range(20):
            m.box('Red' if i % 2 else 'White', (-9.5 + i, 3.5, s * 6.03), (.9, .18, .04))
    # Murets d'angle, et ampoules sous le faîtage.
    for x in (-9.6, 9.6):
        m.block('Ochre', x, .05, 0, .18, .8, 6.5, .03)
    for i in range(4):
        m.beam('Black', (-7.5 + i * 5, 5.3, 0), (-7.5 + i * 5, 3.9, 0), .02, .02)
        m.lathe('Lamp', (-7.5 + i * 5, 3.75, 0), [(.22, 0), (.08, .16)], 10)
    m.save()


def church():
    """Église de quartier : nef claire, clocher de côté, croix, vitraux. Rien d'un modèle réel."""
    m = Model('eglise_quartier', 1024, 35, .7)
    m.block('White', -.6, 0, 1.2, 9., 5.6, 14.6, .06)
    m.block('Stone', -.6, 0, 1.2, 9.2, .5, 14.8, .04)
    for s in (-1, 1):
        slope = lambda t, up: (-.6 + s * 5.15 * t, 9.12 - 3.62 * t + up)
        m.front('Tile', [slope(0, 0), slope(1, 0), slope(1, .16), slope(0, .16)], -6.6, 8.8)
        # Rangs de tuiles, du faîte à l'égout.
        for i in range(5):
            m.front('Rust', [slope(i / 5 + .16, .14), slope(i / 5 + .2, .14), slope(i / 5 + .2, .24), slope(i / 5 + .16, .24)], -6.6, 8.85)
    m.block('Ochre', -.6, 9.14, 1.1, .4, .22, 15.5, .04)
    m.front('White', [(-5.1, 5.55), (-.6, 8.85), (3.9, 5.55)], 8.2, 8.5)
    m.front('White', [(-5.1, 0), (-5.1, 5.7), (-.6, 9.3), (3.9, 5.7), (3.9, 0)], -6.55, -6.1, .05)
    m.front('Ochre', [(-5.35, 5.6), (-5.35, 5.95), (-.6, 9.75), (4.15, 5.95), (4.15, 5.6), (-.6, 9.3)], -6.7, -6., .03)
    # Porte sous une grande ogive et rosace.
    arch(m, 'SkyBlue', -.6, -6.56, 3.3, 6.2, .06, .45, 'Ochre')
    for x in (-1.4, -.6, .2):
        m.block('White', x, 3., -6.72, .1, 3.2, .08)
    m.block('White', -.6, 3., -6.72, 3.2, .14, .1)
    for i, x in enumerate((-1.25, .05)):
        m.block('DarkWood', x, .45, -6.68, 1.2, 2.5, .1, .02)
        for k in range(3):
            m.block('Wood', x, .65 + k * .75, -6.76, .85, .55, .05, .015)
    m.lathe('Ochre', (-.6, 7.75, -6.55), [(.62, 0), (.62, -.12)], 20, 'z')
    m.lathe('Blue', (-.6, 7.75, -6.6), [(.47, 0), (.47, -.1)], 20, 'z')
    for i in range(4):
        m.box('White', (-.6, 7.75, -6.72), (.95, .06, .04), 0, 1, (0, 0, i * 45))
    # Clocher.
    m.block('White', 4.35, 0, -5.3, 2.7, 11.6, 2.7, .06)
    m.block('Stone', 4.35, 0, -5.3, 2.9, .5, 2.9, .04)
    for y in (4.2, 8.2, 11.5):
        m.block('Ochre', 4.35, y, -5.3, 2.95, .24, 2.95, .04)
    for yaw in range(0, 360, 90):
        with m.at(4.35, 0, -5.3, yaw):
            arch(m, 'Void', 0, -1.36, 1.3, 2.5, .05, 8.7, 'Ochre')
            for k in range(5):
                m.block('Cream', 0, 8.95 + k * .38, -1.43, 1.1, .09, .06)
            m.block('SkyBlue', 0, 5.1, -1.36, .4, 2.3, .06)
    m.lathe('Tile', (4.35, 11.74, -5.3), [(2.05, 0), (.9, 1.9), (.12, 3.4)], 4)
    m.block('White', 4.35, 14.9, -5.3, .16, 1.9, .16, .02)
    m.block('White', 4.35, 15.95, -5.3, 1., .16, .16, .02)
    for i in range(3):
        m.block('Stone', -.6, 0, -7. - i * .34, 5.4 + i * .4, .42 - i * .14, .8 + i * .02, .02)
    for s, x in ((-1, -5.1), (1, 3.9)):
        with m.at(x, 0, 1.2, -90 * s):
            for i in range(5):
                arch(m, ('Blue', 'Yellow', 'Red', 'Green', 'Blue')[i], -5.4 + i * 2.7, 0, .9, 2.9, .06, 1.5, 'Ochre')
            for i in range(6):
                m.block('White', -6.75 + i * 2.7, 0, -.2, .4, 4.6, .45, .04)
    m.save()


def tower_of_prayer(m, x, z, wall, trim, roof, height):
    """Minaret carré : galerie, haut-parleurs et coupole."""
    m.block(wall, x, 0, z, 2., height, 2., .05)
    m.block(trim, x, 0, z, 2.16, .9, 2.16, .04)
    for y in (height * .34, height * .68):
        m.block(roof, x, y, z, 2.08, .22, 2.08, .02)
    m.block(wall, x, height - .1, z, 2.7, .3, 2.7, .05)
    for yaw in range(0, 360, 90):
        with m.at(x, 0, z, yaw):
            for y in (height * .14, height * .42, height * .755) if height > 9 else (height * .14, height * .74):
                arch(m, roof, 0, -1.01, .55, min(1.7, height * .16), .05, y, trim)
            railing(m, -1.25, 1.25, height + .15, -1.27, 'White', .75, .62 if height < 9 else .25)
    m.lathe(wall, (x, height + .2, z), [(.75, 0), (.7, 2.2), (.95, 2.35), (.95, 2.55)], 12 if height > 9 else 10)
    m.dome(roof, x, height + 2.7, z, .85, 1.3, 14 if height > 9 else 10, .12)
    m.lathe('Yellow', (x, height + 3.9, z), [(.06, 0), (.13, .3), (.03, .5), (.02, 1.1)], 8)
    for a in range(4):
        with m.at(x, height + 1.8, z, a * 90 + 45):
            m.lathe('Grey', (0, 0, -.8), [(.09, 0), (.26, -.35)], 10 if height > 9 else 5, 'z')


def mosque(name='mosquee_quartier', wall='White', trim='Mint', roof='DarkGreen', style=0):
    """Petite mosquée de quartier. 0 : grand dôme et un minaret ; 1 : toit plat, trois petites coupoles, minaret à gauche ; 2 : deux minarets bas et dôme bas."""
    m = Model(name, 1024, 35, .7)
    side = -1 if style == 1 else 1
    hx = -.8 * side if style < 2 else 0
    m.block(wall, hx, 0, .6, 10.8, 5, 9.6, .06)
    m.block(trim, hx, 0, .6, 11, .9, 9.8, .04)
    m.block(roof, hx, 4.85, .6, 11.2, .22, 10, .04)
    parapet(m, wall, hx, 5.05, .6, 10.9, 9.7, .55)
    if style != 1:
        for i in range(12):
            m.block(wall, hx - 5.1 + i * .93, 5.6, -4.13, .42, .36, .2, .03)
    if style == 1:
        for x in (-3.3, 0, 3.3):
            m.lathe(wall, (hx + x, 5.05, -1.6), [(1.35, 0), (1.35, .7)], 16)
            m.dome(roof, hx + x, 5.7, -1.6, 1.32, 1.35, 16, .1)
            m.lathe('Yellow', (hx + x, 7., -1.6), [(.06, 0), (.12, .3), (.03, .5), (.02, .9)], 8)
        m.block(wall, hx, 5.05, -4.2, 3.2, 1.35, .3, .05)
        arch(m, roof, hx, -4.36, 1.1, 1., .05, 5.2, trim)
    else:
        low = style == 2
        m.lathe(wall, (hx, 5.05, 1), [(3.1 if low else 2.75, 0), (3.1 if low else 2.75, .6 if low else 1.05)], 20)
        m.dome(roof, hx, 5.6 if low else 6.05, 1, 3.05 if low else 2.7, 1.75 if low else 2.7, 16 if low else 22, .04 if low else .1)
        m.lathe('Yellow', (hx, 7.3 if low else 8.7, 1), [(.1, 0), (.06, .5), (.2, .65), (.05, .85), (.03, 1.3)], 8)
    # Portique à trois arcs.
    wide = 7.4 if style == 2 else 8.2
    m.block(wall, hx, 3.6, -4.75, wide, .9, 1.4, .05)
    m.block(roof, hx, 4.45, -4.75, wide + .2, .16, 1.55, .03)
    step = (wide - .4) / 3
    for i in range(4):
        m.lathe(wall, (hx + (i - 1.5) * step, 0, -5.2), [(.3, 0), (.3, .25), (.2, .35), (.18, 3.), (.32, 3.3), (.32, 3.65)], 8 if style == 2 else 12)
    for i in range(3):
        arch(m, roof if i == 1 else 'Glass', hx + (i - 1) * step, -4.2, 1.4, 2.8, .06, .1, trim)
    m.block('Stone', hx, 0, -4.9, wide + .4, .14, 2., .03)
    for s in (-1, 1):
        with m.at(hx + s * 5.4, 0, .6, -90 * s):
            for i in range(3 if style == 2 else 4):
                arch(m, 'Glass', (-2.9 + i * 2.9) if style == 2 else -3.4 + i * 2.25, 0, .95, 2.3, .06, 1.4, trim)
    if style == 2:
        for s in (-1, 1):
            tower_of_prayer(m, s * 5.3, -4.1, wall, trim, roof, 7.2)
    else:
        tower_of_prayer(m, 5.3 * side, -3.6, wall, trim, roof, 10.6)
    m.save()


def footbridge():
    """Passerelle pour piétons au-dessus d'une voie rapide : tablier de béton, garde-corps bleu, escalier à chaque bout. 28 m de long."""
    m = Model('passerelle', 1024, 30, 1.1)
    top = 5.6
    m.block('Concrete', 0, top - .55, 0, 28, .5, 2.4, .04)
    m.block('Stone', 0, top - .06, 0, 28, .06, 2.1)
    for s in (-1, 1):
        m.block('Concrete', s * 12.6, 0, 0, .8, top - .5, 1.5, .06)
        m.block('Concrete', s * 12.6, 0, 0, 1.5, .35, 2.1, .05)
        # L'escalier longe la route, il descend vers l'avant à gauche, vers l'arrière à droite.
        for i in range(26):
            y = top - .2 - i * .21
            m.block('Concrete' if i % 2 else 'Stone', s * 13, y, s * (1.35 + i * .33), 2., .2, .36)
        for side in (-.98, .98):
            x = s * 13 + side
            m.beam('Concrete', (x, top - .3, s * 1.1), (x, .1, s * 9.8), .14, .5)
            for h in (.55, 1.):
                m.beam('Blue', (x, top + h, s * 1.2), (x, h + .3, s * 9.7), .06, .06)
            for i in range(8):
                t = i / 7
                m.block('Blue', x, top - .1 - (top - .4) * t, s * (1.2 + 8.5 * t), .06, 1.1, .06)
        m.block('Concrete', s * 13, 0, s * 5.6, 1.4, 2.5, .3, .04)
        for h in (.5, .95):
            m.beam('Blue', (s * 11.95, top + h, s * 1.15), (s * -13.95, top + h, s * 1.15), .06, .06)
        for i in range(18):
            m.block('Blue', s * (11.95 - i * 1.523), top, s * 1.15, .07, 1., .07)
        for h in (.5, .95):
            m.beam('Blue', (s * 13.95, top + h, -1.15), (s * 13.95, top + h, 1.15), .06, .06)
    m.save()


def grandstand():
    """Tribune de stade : six gradins de béton, escalier au milieu, toit de tôle sur poteaux. Le terrain est du côté de la façade."""
    m, r = Model('tribune', 1024, 30, 1.), random.Random(4)
    for i in range(6):
        m.block('Concrete', 0, 0, -2.1 + i * .85, 19, .75 + i * .45, .87, .02)
        for x in (-5.3, 5.3):
            m.block(('Orange', 'White', 'Green')[i % 3], x, .75 + i * .45, -2.1 + i * .85, 7.6, .07, .42, .02)
        for k in (-.22, .22):
            m.block('Stone', 0, .75 + (i - .5 + k) * .45, -2.45 + i * .85 + k * .5, 1.5, .24, .4, .01)
    m.block('Concrete', 0, 0, 2.85, 19, 4.3, .22, .02)
    for i in range(7):
        x = -9.3 + i * 3.1
        m.block('White', x, 0, 2.7, .22, 6.1, .22, .02)
        m.beam('White', (x, 6.05, 2.8), (x, 6.75, -2.3), .12, .16)
        m.beam('White', (x, 4.6, 2.7), (x, 6.35, .6), .08, .08)
    sheets(m, -9.8, 9.8, (6.9, -2.6), (6.15, 3.1), 3, 1.2)
    m.beam('Blue', (-9.4, 1.35, -2.55), (9.4, 1.35, -2.55), .07, .07)
    for i in range(13):
        m.block('Blue', -9.4 + i * 1.567, 0, -2.55, .06, 1.35, .06)
    for i in range(9):
        k = r.randrange(6)
        x, y, z = r.choice((-1, 1)) * r.uniform(2, 8.6), .82 + k * .45, -2.05 + k * .85
        shirt = CLOTHES[i % len(CLOTHES)]
        m.block(shirt, x, y, z, .42, .55, .26, .06)
        m.block('Navy', x, y, z - .3, .38, .16, .45, .04)
        m.lathe('Skin', (x, y + .57, z), [(.05, 0), (.13, .08), (.13, .2), (.05, .28)], 8)
    m.save()


def patch(m, paint, x, z, rx, rz, y, r, points=22, rim=None, spread=1.4):
    """Tache de sol aux bords irréguliers, presque plate."""
    waves = [(r.uniform(.05, .16) / (k * .6 + .6), k + 2, r.uniform(0, 6.3)) for k in range(5)]
    ring = []
    for i in range(points):
        a = 2 * math.pi * i / points
        k = 1 + sum(w * math.sin(n * a + p) for w, n, p in waves) + r.uniform(-.07, .07)
        ring.append((x + math.cos(a) * rx * k, z + math.sin(a) * rz * k))
    n = len(ring)
    if rim:
        # Un liseré de teinte moyenne, plus large et déchiqueté : la tache se fond dans le sol.
        wide = [(x + (px - x) * k, z + (pz - z) * k) for px, pz in ring for k in (r.uniform(1.06, spread),)]
        m.mesh(rim, [(px, y - .006, pz) for px, pz in wide] + [(px, 0, pz) for px, pz in wide], [tuple(range(n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])
    m.mesh(paint, [(px, y, pz) for px, pz in ring] + [(x + (px - x) * 1.05, 0, z + (pz - z) * 1.05) for px, pz in ring], [tuple(range(n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])
    return ring


def bare_land(name, width, depth, base, spots, seed):
    """Terrain vierge : terre battue et herbe rase par plaques, touffes et gravats sur les bords seulement (une maison peut être posée au milieu)."""
    m, r = Model(name, 1024, 30, .35), random.Random(seed)
    if base:
        patch(m, base, 0, 0, width / 2 * .7, depth / 2 * .7, .014, r, 48, 'EarthGrass', 1.18)
    for i in range(spots):
        # Peu de taches, de tailles inégales, jamais alignées.
        big = i < 3
        rx = r.uniform(1.5, 2.6) if big else r.uniform(.35, 1.1)
        x, z = r.uniform(-1, 1) * (width / 2 - rx * 1.4), r.uniform(-1, 1) * (depth / 2 - rx * 1.3)
        patch(m, ('ScrubDry', 'Scrub', 'ScrubDry')[i % 3], x, z, rx, rx * r.uniform(.5, .85), .018 + i * .0012, r, 34 if big else 18, 'EarthScrub')
    for i in range(34):
        edge = r.random() < .5
        x = r.choice((-1, 1)) * (width / 2 - r.uniform(.3, .75)) if edge else r.uniform(-1, 1) * (width / 2 - .4)
        z = r.uniform(-1, 1) * (depth / 2 - .4) if edge else r.choice((-1, 1)) * (depth / 2 - r.uniform(.3, .75))
        if z < -depth / 2 + 1.2 and abs(x) < 2.4:
            continue
        for k in range(5):
            a, h = r.uniform(0, 6.3), r.uniform(.12, .3)
            bx, bz = x + r.uniform(-.13, .13), z + r.uniform(-.13, .13)
            tip = (bx + math.cos(a) * h * .5, h, bz + math.sin(a) * h * .5)
            m.mesh(('Scrub', 'ScrubDry', 'Leaf4')[(i + k) % 3], [(bx + math.cos(a + t) * .035, 0, bz + math.sin(a + t) * .035) for t in (0, 2.1, 4.2)] + [tip], [(0, 1, 2), (0, 1, 3), (1, 2, 3), (2, 0, 3)])
        # Quelques brins très courts sur les plaques du milieu, plus bas que le sol d'une maison.
    for i in range(70):
        x, z, a = r.gauss(0, width * .2), r.gauss(0, depth * .2), r.uniform(0, 6.3)
        if abs(x) < width / 2 - .6 and abs(z) < depth / 2 - .6:
            m.mesh(('Scrub', 'ScrubDry')[i % 2], [(x + math.cos(a + t) * .05, 0, z + math.sin(a + t) * .05) for t in (0, 2.1, 4.2)] + [(x + math.cos(a) * .05, .055, z + math.sin(a) * .05)], [(0, 1, 2), (0, 1, 3), (1, 2, 3), (2, 0, 3)])
    # Un petit tas de gravats dans un coin, quelques pierres.
    cx, cz = width / 2 - .75, depth / 2 - .7
    for i in range(16):
        a, d = r.uniform(0, 6.3), r.uniform(0, .62)
        s = r.uniform(.09, .24)
        m.box(('Concrete', 'Stone', 'Tile')[i % 3], (cx + math.cos(a) * d, s * .35 + (.62 - d) * .22, cz + math.sin(a) * d * .8), (s * 1.4, s * .8, s), .015, 1, (r.uniform(0, 90), r.uniform(-25, 25), r.uniform(-25, 25)))
    # Bornes de ciment aux quatre coins.
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.block('Concrete', sx * (width / 2 - .12), 0, sz * (depth / 2 - .12), .16, .32, .16, .02)
            m.block('Red', sx * (width / 2 - .12), .32, sz * (depth / 2 - .12), .15, .05, .15, .01)
    m.save()


def school():
    """École : une rangée de classes, coursive, claustras, mât aux couleurs et mur peint."""
    m = Model('ecole', 1024, 35, .9)
    m.block('Cream', 0, 0, 1.2, 23.4, 3.3, 5.6, .05)
    m.block('Red', 0, 0, 1.2, 23.5, .95, 5.7, .03)
    m.block('Concrete', 0, 0, -2.35, 23.6, .2, 1.7, .03)
    sheets(m, -12, 12, (4.85, 1.), (3.1, -3.4), 1, 1.2)
    sheets(m, -12, 12, (4.85, 1.), (3.25, 4.3), 2, 1.2)
    for x in (-11.7, 11.7):
        m.prism('Cream', [(-1.6, 3.2), (1., 4.7), (4., 3.2)], x - .1, x + .1)
    for i in range(9):
        m.block('White', -11.6 + i * 2.9, .15, -3.05, .2, 3., .2, .02)
    m.beam('Wood', (-11.8, 3.15, -3.05), (11.8, 3.15, -3.05), .12, .18)
    for i in range(4):
        x = -8.7 + i * 5.8
        door(m, x - 2.05, .2, -1.62, 1., 2.15, 'Blue', 'White')
        for dx in (-.35, 1.65):
            m.block('Void', x + dx, 1.2, -1.62, 1.6, 1.3, .06)
            for k in range(6):
                m.box('White', (x + dx, 1.3 + k * .22, -1.67), (1.6, .06, .12), 0, 1, (0, 35, 0))
        m.block(('Yellow', 'SkyBlue', 'Green', 'Orange')[i], x - 2.05, 2.55, -1.66, .5, .4, .06, .02)
        with m.at(x, 0, 4., 180):
            for dx in (-1.6, 0, 1.6):
                window(m, dx, 1.3, 0, 1.1, 1.2, 'Blue', False, False, False)
    # Fresque du pignon : soleil, collines, enfants.
    for s in (-1, 1):
        with m.at(s * 11.7, 0, 1.2, -90 * s):
            m.block('SkyBlue', 0, 1., -.02, 4.6, 2., .05)
            m.lathe('Yellow', (1.4, 2.45, -.05), [(.38, 0), (.38, -.03)], 14, 'z')
            for k, c in enumerate(('Green', 'DarkGreen', 'Leaf')):
                m.lathe(c, (-1.5 + k * 1.4, 1.02, -.05 - k * .008), [(.75, 0), (.75, -.02)], 14, 'z')
    m.text('White', 'ÉCOLE', 0, 3.72, -3.02, .42)
    flag(m, 10.8, -3.8, 5.5, -1)
    m.save()


def pharmacy():
    m = Model('pharmacie', 1024, 35, .6)
    m.block('White', 0, 0, .5, 7.7, 4., 5.8, .06)
    m.block('Green', 0, 3., -.1, 7.9, 1.05, 6.6, .06)
    m.block('White', 0, 3.12, -3.42, 7.5, .8, .06, .02)
    m.text('DarkGreen', 'PHARMACIE', -.4, 3.52, -3.47, .5, 0, 5.8)
    parapet(m, 'White', 0, 4., .5, 7.7, 5.8, .4)
    m.block('Concrete', 0, 0, -2.9, 7.8, .16, 1.1, .03)
    m.block('Glass', -1.9, .5, -2.42, 3.2, 2.2, .08)
    m.block('Glass', 2.4, .5, -2.42, 2.3, 2.2, .08)
    for x, w in ((-1.9, 3.2), (2.4, 2.3)):
        for k in range(4):
            m.block('White', x - w / 2 + w * k / 3, .45, -2.47, .08, 2.3, .1)
        for k in range(3):
            m.block('White', x, .75 + k * .6, -2.36, w, .05, .2)
            for i in range(7):
                m.block(('Red', 'Blue', 'Green', 'Yellow')[(i + k) % 4], x - w * .42 + i * w * .14, .8 + k * .6, -2.44, .2, .28, .06)
    m.block('LightGlass', .55, .16, -2.45, 1.25, 2.5, .06)
    m.block('White', .55, .16, -2.5, .06, 2.5, .08)
    # Croix verte en drapeau.
    with m.at(4.05, 4.55, -3.05, 0):
        m.block('Grey', -.15, -.9, 0, .1, 1., .1)
        for z in (-.09, .09):
            m.box('White', (-.45, .45, z * .6), (1.5, .62, .1), .02)
            m.box('White', (-.45, .45, z * .6), (.62, 1.5, .1), .02)
            m.box('Green', (-.45, .45, z * 1.3), (1.3, .44, .08), .02)
            m.box('Green', (-.45, .45, z * 1.3), (.44, 1.3, .08), .02)
    for s in (-1, 1):
        with m.at(s * 3.85, 0, .5, -90 * s):
            window(m, 0, 1.3, 0, 1.1, 1.1, 'White', True)
            cooler(m, 1.6, 2., 0)
    m.save()


def taxi_stand():
    """Gare de taxis : auvent sur poteaux, bancs, guérite du chargeur, damier."""
    m = Model('gare_taxis', 1024, 35, .9)
    m.block('Concrete', 0, 0, 0, 11.6, .14, 3.7, .03)
    for x in (-5.3, -1.8, 1.8, 5.3):
        m.block('Grey', x, .1, 1.2, .16, 3., .16, .02)
        m.beam('Grey', (x, 2.9, 1.2), (x, 3.25, -1.7), .1, .14)
    sheets(m, -5.95, 5.95, (3.02, 1.7), (3.36, -1.95), 4, 1.2)
    m.box('Yellow', (0, 3.45, -1.96), (11.9, .62, .1), .02)
    for i in range(26):
        for k in range(2):
            if (i + k) % 2:
                m.box('Black', (-5.75 + i * .46, 3.22 + k * .16, -2.02), (.46, .16, .03))
    m.text('Black', 'GARE DE TAXIS', 0, 3.6, -2.03, .26)
    for x in (-3.7, .1):
        bench(m, x, .9, 2.9)
    m.block('DeepOrange', 4., .14, .5, 1.7, 2.25, 1.5, .05)
    m.block('Void', 4., 1.1, -.27, 1.1, .85, .06)
    m.block('Wood', 4., 1.02, -.4, 1.3, .07, .35, .01)
    m.block('White', 4., 2.39, .5, 1.85, .1, 1.7, .03)
    m.lathe('Tire', (-5.5, .3, -.9), [(.16, -.1), (.32, -.1), (.32, .1), (.16, .1)], 14)
    m.save()


def roundabout():
    """Terre-plein de rond-point : bordure noire et blanche, gazon, haies, palmier et grand mât d'éclairage."""
    m = Model('giratoire', 1024, 35, .9)
    n = 28
    for i in range(n):
        a = 2 * math.pi * i / n
        with m.at(0, 0, 0, math.degrees(a)):
            m.box('White' if i % 2 else 'Black', (0, .16, -4.82), (2 * 4.82 * math.tan(math.pi / n) + .02, .32, .34), .03)
    m.lathe('Leaf', (0, 0, 0), [(4.7, .26), (3.4, .42), (1.7, .62), (.2, .68)], 28)
    m.lathe('Stone', (0, .5, 0), [(1.35, 0), (1.35, .55), (1.15, .55), (1.1, .2)], 18)
    for i in range(12):
        a = math.pi / 6 * i
        m.blob('Leaf3' if i % 2 else 'Leaf2', (math.cos(a) * 3.6, .62, math.sin(a) * 3.6), .52, .75, .35, i, 1)
        if i % 2:
            m.blob('Red' if i % 4 == 1 else 'Yellow', (math.cos(a) * 3.62, .95, math.sin(a) * 3.62), .24, .6, .5, i, 1)
    m.lathe('Grey', (0, .6, 0), [(.2, 0), (.1, 10.2)], 10)
    for i in range(4):
        with m.at(0, 10.5, 0, i * 90):
            m.beam('Grey', (0, 0, 0), (0, .3, -1.5), .08, .08)
            m.box('White', (0, .32, -1.7), (.32, .12, .7), .03)
            m.box('Lamp', (0, .25, -1.7), (.24, .03, .55))
    m.save()


def slope_houses(name, seed, walls, lift=0.):
    """Un bout de pente, 16 x 14 m : mur de soutènement en pierres, pneus en gradins et maisons accrochées sur deux terrasses."""
    m, r = Model(name, 1024, 30, 1.2), random.Random(seed)

    def hut(x, y, z, w, d, h, wall, tin):
        front = z - d / 2
        m.block(wall, x, y, z, w, h, d, .05)
        sheets(m, x - w / 2 - .3, x + w / 2 + .3, (y + h + .75, z + d / 2 + .3), (y + h + .04, front - .9), tin, 1.2)
        for t in (-1, 1):
            m.block('DarkWood', x + t * (w / 2 - .1), y, front - .75, .12, h + .02, .12)
        door(m, x - w * .02, y, front - .02, .95, 2.1, r.choice(['Blue', 'DarkGreen', 'Wood']), 'Wood')
        for t in (-1, 1):
            m.block('White', x + t * w * .32, y + .93, front - .02, 1.25, 1.2, .08)
            m.block('Glass', x + t * w * .32, y + 1., front - .05, 1.1, 1.05, .08)
            for k in range(3):
                m.block('Black', x + t * w * .32 - .3 + k * .3, y + 1., front - .11, .03, 1.05, .03)
        for i in range(2):
            m.box(r.choice(['Tire', 'Concrete']), (x + r.uniform(-w * .4, w * .4), y + h + .55, z + r.uniform(-.8, .8)), (.4, .18, .32))

    if lift:
        # Le rang du haut repose sur la même colline.
        m.block('Rust', 0, 0, .15, 16, lift, 13.4)
    with m.at(0, lift, 0):
        # Le talus : terre rouge, deux terrasses.
        m.prism('Rust', [(-6.6, 0), (-6.3, 2.4), (-.5, 2.7), (.1, 5.4), (6.9, 5.6), (6.9, 0)], -8, 8, .05)
        for i in range(11):
            for k in range(3):
                w = r.uniform(1.2, 1.62)
                m.box(r.choice(['Stone', 'Concrete', 'Beige']), (-7.2 + i * 1.45 + r.uniform(-.08, .08), .42 + k * .76, -6.62 + k * .1), (w, .74, .5), .1 if k == 2 else 0, 1, (r.uniform(-6, 6), 0, 0))
        for i in range(10):
            for k in range(2):
                m.lathe('Tire', (-7.2 + i * 1.6 + k * .3, 2.75 + k * .65 + (i % 2) * .22, -.72 + k * .32), [(.2, 0), (.46, .02), (.46, .26), (.2, .28)], 8)
        hut(-4.1, 2.55, -3., 6.7, 4.1, 2.75, walls[0], 1)
        hut(4., 2.55, -3., 6.9, 4.1, 2.75, walls[1], 2)
        hut(-3.9, 5.45, 3.6, 7.3, 5.4, 2.8, walls[2], 3)
        hut(4.1, 5.45, 3.8, 6.9, 5., 3., walls[0], 4)
        laundry(m, 0, 4.9, -5.3, 2.8, seed)
        for x in (-1.45, 1.45):
            m.beam('Rust', (x, 2.5, -5.3), (x, 4.95, -5.3), .06, .06)
        laundry(m, -4., 7.6, .3, 2.6, seed + 3)
        for i in range(5):
            x = r.uniform(-7.4, 7.4)
            m.blob('Leaf2' if i % 2 else 'Leaf3', (x, 5.7 if i < 3 else 2.8, .5 if i < 3 else -5.9), r.uniform(.4, .65), .8, .4, i + seed, 1)
        dish(m, 1.6, 8.6, 3.2, 20)
        # Citerne noire sur son socle.
        m.block('Concrete', .15, 5.5, 5.4, 1.1, .9, 1.3)
        m.lathe('Tire', (.15, 6.4, 5.4), [(.55, 0), (.55, 1.), (.4, 1.2), (.15, 1.28)], 12)
        if lift:
            # La crête : le vert de la colline ferme l'horizon.
            for i in range(6):
                m.blob('Leaf2' if i % 2 else 'Leaf3', (-6.9 + i * 2.75 + r.uniform(-.4, .4), 6.6 + r.uniform(0, .8), 6.6), r.uniform(1.2, 1.6), .9, .35, i + seed + 7, 1)
    m.save()


def stairs(name, lift=0.):
    """Escalier de béton qui grimpe la pente, rampe et caniveau : 4 x 14 m."""
    m = Model(name, 512, 30, 1.2)
    if lift:
        m.block('Rust', 0, 0, .15, 4, lift, 13.4)
    with m.at(0, lift, 0):
        for i in range(27):
            m.block('Concrete' if i % 3 else 'Stone', 0, 0, -6.7 + i * .51, 2.4, .2 + i * .205, .55)
        for s in (-1, 1):
            m.prism('Rust', [(-6.8, 0), (-6.8, .4), (6.9, 5.8), (6.9, 0)], s * 1.6 - .4, s * 1.6 + .4, .04)
            m.beam('Beige', (s * 1.25, .4, -6.85), (s * 1.25, 5.9, 6.8), .2, .3, .03)
            for i in range(8):
                m.blob('Leaf2' if i % 2 else 'Leaf3', (s * 1.75, .7 + i * .7, -6. + i * 1.75), .34, .8, .4, i + s, 1)
        for i in range(9):
            m.block('Teal', 1.2, .5 + i * .655, -6.5 + i * 1.6, .06, .95, .06)
        m.beam('Teal', (1.2, 1.45, -6.5), (1.2, 6.7, 6.3), .07, .07)
    m.save()


def palaver_hut():
    """Apatam : grand toit de palmes sur poteaux, tabourets et banc des anciens."""
    m, r = Model('apatam', 1024, 40, .8), random.Random(2)
    m.lathe('Beige', (0, 0, 0), [(3.75, 0), (3.7, .12)], 24)
    for i in range(8):
        a = math.pi / 4 * i + .39
        m.lathe('DarkWood', (math.cos(a) * 3.3, 0, math.sin(a) * 3.3), [(.12, 0), (.09, 2.6)], 8)
    for k, (low, high, y0, y1) in enumerate(((4., 2.5, 2.25, 3.35), (2.8, 1.3, 3.2, 4.25), (1.55, .08, 4.1, 5.25))):
        m.lathe(('Bamboo', 'Bronze', 'Bamboo')[k], (0, 0, 0), [(low, y0 - .16), (low, y0), (high, y1)], 26)
        for i in range(26):
            a = 2 * math.pi * (i + .5 * (k % 2)) / 26
            m.beam('Bronze' if (i + k) % 2 else 'Bamboo', (math.cos(a) * low * .97, y0 + .06, math.sin(a) * low * .97), (math.cos(a) * (low + .08), y0 - .42 - r.uniform(0, .14), math.sin(a) * (low + .08)), low * .2, .05)
    for i in range(6):
        a = math.pi / 3 * i
        m.lathe('Wood', (math.cos(a) * 2.1, .12, math.sin(a) * 2.1), [(.24, 0), (.13, .12), (.13, .3), (.27, .4)], 10)
    m.lathe('Wood', (0, .12, 0), [(.4, 0), (.3, .1), (.3, .45), (.6, .5), (.6, .56)], 14)
    m.save()


def warehouse():
    """Entrepôt : bardage de tôle, quai, portails et lucarnes."""
    m = Model('entrepot', 1024, 35, 1.1)
    m.block('SkyBlue', 0, 0, .5, 21.4, 6, 11.4, .04)
    m.block('Concrete', 0, 0, .5, 21.6, 1.1, 11.6, .04)
    for s in (-1, 1):
        for i in range(18):
            m.block('Tin' if i % 4 else 'White', -10.2 + i * 1.2, 1.1, .5 + s * 5.75, .5, 4.9, .08)
        m.prism('SkyBlue', [(-5.2, 5.95), (.5, 8.35), (6.2, 5.95)], s * 10.7 - .1, s * 10.7 + .1)
    sheets(m, -11, 11, (8.6, .5), (5.95, -5.9), 1, 1.35)
    sheets(m, -11, 11, (8.6, .5), (5.95, 6.45), 2, 1.35)
    m.beam('Rust', (-11, 8.66, .5), (11, 8.66, .5), .5, .08)
    m.block('Concrete', 0, 0, -5.85, 20, 1., 1.1, .05)
    for i, x in enumerate((-6.8, 0, 6.8)):
        shutter(m, x, 1., -5.36, 3.8, 3.6, ('Blue', 'DeepOrange', 'Blue')[i], i == 1)
        m.block('Yellow', x, 4.75, -5.7, 4.4, .14, .9, .02)
        for s in (-1, 1):
            m.block('Yellow', x + s * 2.3, 1., -5.8, .14, .9, .14, .02)
    for i, (x, c) in enumerate(((-3.3, 'Wood'), (-2.5, 'Wood'), (3.2, 'Blue'), (9.6, 'Wood'))):
        m.block(c, x, 1., -5.85, .75, .7 + i % 2 * .3, .7, .03)
    m.block('White', -9.4, 5.1, -5.45, 1.6, .9, .06, .02)
    m.text('Navy', str(12), -9.4, 5.55, -5.5, .5)
    m.save()


def goal():
    m = Model('but_quartier', 512, 35, .6)
    for x in (-2.55, 2.55):
        m.lathe('White', (x, 0, -.6), [(.07, 0), (.07, 2.05)], 8)
        m.beam('White', (x, 2., -.6), (x, 1.75, .1), .05, .05)
        m.beam('White', (x, 1.75, .1), (x, 0, .7), .05, .05)
    m.beam('White', (-2.6, 2.03, -.6), (2.6, 2.03, -.6), .13, .13)
    m.beam('White', (-2.55, .04, .7), (2.55, .04, .7), .05, .05)
    for i in range(13):
        x = -2.5 + i * .417
        m.beam('Cloth', (x, 2., -.55), (x, 1.75, .1), .02, .02)
        m.beam('Cloth', (x, 1.75, .1), (x, 0, .7), .02, .02)
    for i in range(6):
        t = i / 6
        m.beam('Cloth', (-2.5, 1.75 - 1.75 * t, .1 + .6 * t), (2.5, 1.75 - 1.75 * t, .1 + .6 * t), .02, .02)
    m.save()


def shack(name, seed, paints):
    """Baraque de planches et de tôles de récupération, bâche et bidons."""
    m, r = Model(name, 1024, 30, 1.3), random.Random(seed)
    w, d = 6.4, 4.6
    m.block('Void', 0, 0, .5, w - .2, 2.2, d - .2)
    m.block('Concrete', 0, 0, .5, w + .1, .14, d + .1, .03)
    x = -w / 2
    while x < w / 2 - .1:
        step = min(r.uniform(.22, .5), w / 2 - x)
        paint = r.choice(['Wood', 'DarkWood', 'Tin', 'Rust', 'Bark'] + paints)
        m.block(paint, x + step / 2, .1, .5 - d / 2 + r.uniform(-.03, .03), step - .02, r.uniform(2.1, 2.3), .08)
        m.block(r.choice(['Tin', 'Rust', 'Wood']), x + step / 2, .1, .5 + d / 2, step - .02, 2.2, .06)
        x += step
    for s in (-1, 1):
        z = .5 - d / 2
        while z < .5 + d / 2 - .1:
            step = min(r.uniform(.3, .75), .5 + d / 2 - z)
            m.block(r.choice(['Tin', 'Rust', 'Wood', 'Tin'] + paints), s * w / 2, .1, z + step / 2, .07, r.uniform(2.1, 2.35), step - .02)
            z += step
    sheets(m, -w / 2 - .3, w / 2 + .3, (2.95, 3.0), (2.25, -2.6), seed, .8)
    m.block(paints[0], -1.3, .1, -1.88, .95, 1.95, .07, .01)
    m.box(r.choice(CLOTHES), (-1.05, 1.15, -1.97), (.5, 1.75, .04), .015)
    window(m, 1.4, 1., -1.88, .85, .75, 'Wood', True, False)
    for i in range(6):
        m.box(r.choice(['Tire', 'Concrete', 'Stone']), (r.uniform(-2.8, 2.8), 2.72 + i % 2 * .1, r.uniform(-.8, 2)), (.4, .16, .3), .04, 1, (r.uniform(0, 90), -7, 0))
    # Auvent de bâche sur deux perches.
    m.panel(('Blue', 'Orange', 'Teal')[seed % 3], [(-3.1, 2.3, -2.), (.3, 2.3, -2.), (.3, 1.98, -2.95), (-3.1, 1.98, -2.95)], .03)
    for px in (-3., .2):
        m.lathe('Bark', (px, 0, -2.9), [(.05, 0), (.04, 2.)], 6)
    for i, c in enumerate(('Blue', 'Yellow', 'Yellow')):
        m.block(c, 2.1 + i * .36, .02, -2.35, .28, .45, .2, .05)
    m.lathe('Red', (.9, .02, -2.4), [(.2, 0), (.29, .22), (.26, .22), (.18, .04)], 12)
    laundry(m, 1.75, 2.05, -2.5, 2.4, seed)
    m.beam('Bark', (2.95, 0, -2.5), (2.95, 2.1, -2.5), .06, .06)
    m.save()


def freighter():
    """Le cargo qui remonte le canal : coque rouge et noire, conteneurs, château blanc. L'étrave est vers la gauche."""
    m, r = Model('cargo', 1024, 35, 1.), random.Random(9)

    def hull(paint, y0, y1, grow0, grow1):
        ring = lambda y, g: [(-21.8 - g, y, 0), (-17, y, -3.6 - g * .4), (-12, y, -4.3 - g * .2), (20.6, y, -4.3 - g * .2), (21.6, y, -3.4), (21.6, y, 3.4), (20.6, y, 4.3 + g * .2), (-12, y, 4.3 + g * .2), (-17, y, 3.6 + g * .4)]
        n = 9
        m.mesh(paint, ring(y0, grow0) + ring(y1, grow1), [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [tuple(range(n)), tuple(range(n, 2 * n))])
    hull('DarkRed', -.45, .9, -1.3, -.8)
    hull('White', .9, 1.05, -.8, -.75)
    hull('Navy', 1.05, 4.1, -.75, .2)
    hull('Rust', 4.1, 4.2, -.2, -.2)
    for s in (-1, 1):
        railing(m, -11.5, 20.5, 4.1, s * 4.25, 'White', .9, 1.6)
        m.beam('Navy', (-21.6, 5.2, 0), (-13, 4.6, s * 4.2), .14, 1.3)
    for i in range(4):
        for j in range(3):
            for k in range(r.choice([1, 2, 2, 3])):
                x, z, y = -12.6 + i * 6.2, -2.7 + j * 2.7, 4.2 + k * 2.5
                c = r.choice(['Red', 'Blue', 'DarkGreen', 'Orange', 'Teal', 'Ochre', 'White'])
                m.block(c, x, y, z, 5.9, 2.42, 2.5, .04)
                for n in range(5):
                    for s in (-1, 1):
                        m.block(c, x - 2.4 + n * 1.2, y + .15, z + s * 1.27, .22, 2.1, .06)
    # Château arrière et cheminée.
    m.block('White', 15.8, 4.1, 0, 6.6, 6., 7.8, .08)
    m.block('White', 15., 10.1, 0, 4.6, 2.5, 9., .08)
    m.block('Glass', 12.66, 10.95, 0, .08, 1., 8.2)
    for s in (-1, 1):
        m.block('Glass', 14.8, 10.95, s * 4.5, 3.8, 1., .08)
        for f in range(2):
            for i in range(5):
                m.block('Glass', 13.5 + i * 1.15, 5.2 + f * 2.6, s * 3.92, .5, .6, .06)
    for f in range(2):
        for i in range(5):
            m.block('Glass', 12.48, 5.4 + f * 2.6, -2.8 + i * 1.4, .06, .8, .7)
    m.block('Orange', 18., 10.1, 0, 2., 4., 2.6, .1)
    m.block('Navy', 18., 13.2, 0, 2.05, .8, 2.65, .1)
    m.lathe('White', (15, 12.6, 0), [(.14, 0), (.07, 4.)], 8)
    m.beam('White', (15, 15.4, -1.4), (15, 15.4, 1.4), .1, .1)
    m.lathe('Orange', (19.8, 6., 4.3), [(.6, -1.2), (.75, -.5), (.75, .5), (.6, 1.2)], 10, 'x')
    m.lathe('Yellow', (-15.6, 4.1, 0), [(.16, 0), (.1, 5.6)], 8)
    m.save()


MODELS = {
    'chateau_eau': water_tower, 'grand_bloc': big_block, 'marche_quartier': market, 'eglise_quartier': church, 'mosquee_quartier': mosque, 'mosquee_coupoles': lambda: mosque('mosquee_coupoles', 'Cream', 'SkyBlue', 'Blue', 1), 'mosquee_minarets': lambda: mosque('mosquee_minarets', 'Beige', 'White', 'Ochre', 2),
    'passerelle': footbridge, 'tribune': grandstand, 'terrain_nu': lambda: bare_land('terrain_nu', 13.4, 11.4, None, 13, 3), 'terrain_herbe': lambda: bare_land('terrain_herbe', 17.4, 15.4, 'Laterite', 12, 9), 'ecole': school,
    'pharmacie': pharmacy, 'gare_taxis': taxi_stand, 'giratoire': roundabout, 'escalier_pente': lambda: stairs('escalier_pente'), 'escalier_haut': lambda: stairs('escalier_haut', 5.6), 'apatam': palaver_hut, 'entrepot': warehouse, 'but_quartier': goal, 'cargo': freighter,
    'bande_rouge_0': lambda: red_row('bande_rouge_0', 'Cream', 'Beige', 1), 'bande_rouge_1': lambda: red_row('bande_rouge_1', 'White', 'SkyBlue', 2),
    'pente_maisons_0': lambda: slope_houses('pente_maisons_0', 4, ('Cream', 'SkyBlue', 'Pink')), 'pente_maisons_1': lambda: slope_houses('pente_maisons_1', 8, ('Mint', 'Beige', 'Ochre')),
    'pente_haute_0': lambda: slope_houses('pente_haute_0', 12, ('Salmon', 'Cream', 'Mint'), 5.6), 'pente_haute_1': lambda: slope_houses('pente_haute_1', 15, ('Beige', 'Teal', 'Cream'), 5.6),
    'baraque_0': lambda: shack('baraque_0', 1, ['SkyBlue', 'Teal']), 'baraque_1': lambda: shack('baraque_1', 2, ['Green', 'Ochre']), 'baraque_2': lambda: shack('baraque_2', 3, ['Blue', 'Salmon']),
}
