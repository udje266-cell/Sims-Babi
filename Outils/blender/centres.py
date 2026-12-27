"""Centres commerciaux d'Abidjan absents du premier lot de repères. Ce qui suit une photo et ce qui est composé est
dit dans Docs/COMMERCES.md. La façade regarde -z ; le trottoir est compris, le parking est à part."""
import math

from atelier import Model
from batiments import cooler, dish, parapet, tank, window
from supermarches import (F, CURB, air, billboard, bollards, chassis, disc, entrance, glazing, joints, logo_haste, logo_pair, logo_ring, pavement,
                          ribbon, roof, service, shell, shops, shrub, skylight, trolleys, words)


def slab(m, paint, plan, y, h, bevel=0.):
    """Dalle ou volume dont le plan (x, z) est quelconque."""
    n = len(plan)
    m.mesh(paint, [(x, v, z) for v in (y, y + h) for x, z in plan], [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], bevel)


def spread(plan, k):
    cx, cz = sum(p[0] for p in plan) / len(plan), sum(p[1] for p in plan) / len(plan)
    out = []
    for x, z in plan:
        d = math.hypot(x - cx, z - cz)
        out.append((x + (x - cx) / d * k, z + (z - cz) / d * k))
    return out


def on_side(m, plan, i, gap=0.):
    """Repère posé sur le côté i du plan, façade vers l'extérieur. Rend aussi la largeur et le lacet du côté."""
    (ax, az), (bx, bz) = plan[i], plan[(i + 1) % len(plan)]
    cx, cz = sum(p[0] for p in plan) / len(plan), sum(p[1] for p in plan) / len(plan)
    mx, mz = (ax + bx) / 2, (az + bz) / 2
    nx, nz = bz - az, ax - bx
    size = math.hypot(nx, nz)
    nx, nz = nx / size, nz / size
    if nx * (mx - cx) + nz * (mz - cz) < 0:
        nx, nz = -nx, -nz
    # -z tourné de yaw autour de y donne (-sin yaw, -cos yaw).
    yaw = math.degrees(math.atan2(-nx, -nz))
    return m.at(mx + nx * gap, 0, mz + nz * gap, yaw), size, yaw


def la_plasse_palmeraie():
    """Extérieur sans photo trouvée ; même famille que La Plasse : murs crème à grands panneaux, joue noire oblique, lames de bois."""
    m = Model('la_plasse_palmeraie', 1024, 35, .25)
    z = -8.6
    pavement(m, -20, 20, -11., z + .3)
    m.block('Cream', 0, 0, 1.4, 39.2, 7., 18.8, .04)
    for x0, x1, nx in ((-19.6, -6.4, 6), (9.6, 19.6, 5)):
        joints(m, 'Beige', (x0 + x1) / 2, 0, z + .6, x1 - x0, 7., nx, 5)
    # Grande proue : mur de lames de bois, puis joue noire penchée qui porte le nom.
    m.front('Anthracite', [(-6.4, 0), (-3.9, 0), (-2.4, 6.1), (9.4, 6.1), (9.4, 9.9), (-7.8, 8.9)], z - 1.2, z + 1.4)
    for k in range(4):
        m.block('Black', 1.2, 6.5 + k * .8, z - 1.21, 15., .035, .02)
    for i, letter in enumerate('LA PLASSE'):
        if letter != ' ':
            x = -4.7 + i * 1.5
            words(m, 'PrisOrange', letter, x, 7.95 + .1 * (i % 2), z - 1.22, 1.75, 2., .22)
            words(m, 'White', letter, x, 7.95 + .1 * (i % 2), z - 1.47, 1.75, 2.)
    words(m, 'White', 'PALMERAIE', 5.2, 6.62, z - 1.24, .5, 6.)
    for k in range(9):
        m.beam('NutBrown', (9.3, .5 + k * 1., z - 1.1 + .02 * k), (19.7, .5 + k * .74, z - .4), .12, .34)
    m.block('Anthracite', 14.5, .1, z + .2, 10., 6.6, .3)
    glazing(m, -3.4, 9., .14, z + .3, 5.7, 'Anthracite', 'VcVcVcVc', 2, 3.)
    entrance(m, 2.6, .12, z + .1, 6., 2.8, 'Anthracite', 'PrisOrange', 'BIENVENUE', 1.2)
    # L'hypermarché du bout, et trois vitrines.
    m.block('RingBlue', -15.6, 0, z + .3, 1.4, 7.6, .8, .03)
    logo_ring(m, -10.4, 5.5, z + .56, 1.1)
    words(m, 'RingBlue', 'Rond-Point', -10.6, 3.7, z + .56, 1.15, 7.4, .1)
    m.block('White', -18.2, .8, z + .56, 1.7, 4.2, .08)
    words(m, 'RingRed', 'FRAIS', -18.2, 3.6, z + .5, .5, 1.5)
    for x, paint in ((-12.8, 'Black'), (-10.4, 'Black'), (-8., 'Black')):
        m.block('DarkGlass', x, .3, z + .56, 2., 2.4, .08)
    m.block('Concrete', 0, 7., 1.4, 38.8, .06, 18.4)
    parapet(m, 'Cream', 0, 7., 1.4, 39.2, 18.8, .6, .22)
    m.prism('LightGlass', [(-3., 7.1), (2., 8.7), (7., 7.1)], -9., 9.)
    for x in (-15, 15):
        air(m, x, 7.06, 4., 2.4, 1.8, 1.2)
        skylight(m, x, 7.06, -2., 3., 3.)
    for x in (-15.6, -9.2, 11.4, 17.6):
        shrub(m, x, -10.3, 3., .7, int(x) % 5)
    trolleys(m, -4.6, -10.1, 6, 'RingBlue')
    bollards(m, (.2, 1.4, 3.8, 5.), -10.75, 'White')
    service(m, 19.65, 5., 270)
    m.save()


def jardin_place():
    """Sans photo trouvée, composé : galerie en U autour d'une cour plantée, coursive à l'étage."""
    m = Model('jardin_place', 1024, 35, .35)
    pavement(m, -16, 16, -10., 9.6)
    m.block('White', 0, 0, 7., 31.4, 8., 5.4, .04)
    for side, names in ((-1, (('PAGNE', 'KingGold'), ('CAFÉ', 'NutBrown'))), (1, (('COIFFURE', 'DejaPink'), ('PHARMA', 'IciGreen')))):
        x = side * 11.9
        m.block('White', x, 0, -1.6, 7.6, 8., 12.4, .04)
        shops(m, x - 3.7, x + 3.7, .12, -7.86, names, 3.3, 3 + side)
        ribbon(m, x, 4.7, -7.86, 6.8, 1.9, 'IciGreen', 1.7)
        # Bacs de verdure en cascade sur l'étage.
        m.block('NutBrown', x, 4.05, -8.1, 7.7, .5, .5)
        for i in range(6):
            m.blob(('Leaf2', 'Leaf4', 'Leaf3')[i % 3], (x - 3.1 + i * 1.24, 4.5, -8.2), .55, .8, .4, i + 7, 1)
        with m.at(side * 8.06, 0, -1.6, 90 * side):
            shops(m, -5.6, 5.6, .12, 0, (('LIVRES', 'DejaSky'), ('GLACES', 'DejaPink'), ('MODE', 'EchoViolet')), 3.3, 5, out=.7, yaw=90 * side)
            m.block('Cladding', 0, 3.9, -.7, 12., .16, 1.6)
            m.block('LightGlass', 0, 4.06, -1.45, 12., .95, .05)
            ribbon(m, 0, 4.4, 0, 11., 2.3, 'White', 2.2)
    shops(m, -7.9, 7.9, .12, 4.24, (('MAISON', 'NutGreen'), ('JARDIN PLACÉ', 'IciGreen'), ('TÉLÉPHONE', 'PrisOrange')), 3.3, 9)
    ribbon(m, 0, 4.4, 4.24, 15., 2.3, 'White', 1.9)
    # Portique d'entrée et enseigne.
    for x in (-7.4, 7.4):
        m.block('IciGreen', x, .1, -8.6, .6, 6.4, .6, .04)
    m.block('IciGreen', 0, 6.2, -8.6, 15.4, 1.7, .5, .05)
    words(m, 'White', 'Jardin Placé', -.2, 7.05, -8.87, 1.35, 12.6, .12)
    # Cour : pelouse, allée, palmiers, fontaine.
    for x in (-4.6, 4.6):
        m.block('Stone', x, .1, -2., 4.6, .22, 8.4)
        m.block('Leaf3', x, .3, -2., 4.3, .1, 8.1)
        for dz in (-4.6, .8):
            m.column('Wood', x, .3, dz, .16, .11, 4.6, 7)
            for k in range(7):
                a = 2 * math.pi * k / 7
                tip = (x + math.cos(a) * 1.7, 4.3, dz + math.sin(a) * 1.7)
                mid = (x + math.cos(a) * .9, 5.4, dz + math.sin(a) * .9)
                m.beam('Leaf2', (x, 4.9, dz), mid, .34, .05)
                m.beam('Leaf4', mid, tip, .26, .05)
    m.lathe('Stone', (0, .1, 0), [(1.7, 0), (1.7, .5), (1.4, .5), (1.4, .3), (.2, .3), (.15, 1.2), (.7, 1.35), (.1, 1.3)], 16)
    m.block('Concrete', 0, 8., 7., 31., .06, 5.)
    for i in range(4):
        air(m, -10 + i * 6.6, 8.06, 7.4, 1.9, 1.5)
    for x in (-11.9, 11.9):
        skylight(m, x, 8., -1.6, 3.6, 6.)
    m.save()


def la_djembe():
    """Sans photo trouvée. D'après les faits publiés : supermarché au rez-de-chaussée, une quinzaine de boutiques, étage de bureaux."""
    m = Model('la_djembe', 1024, 35, .35)
    z = -7.4
    pavement(m, -16, 16, -10., z + .3)
    shell(m, 'White', -15.7, 15.7, z, 10., 8.6, [(-15., -2.6), (-2.4, 2.4), (2.6, 15.)], 3.6)
    shops(m, -15., -2.8, .12, z, (('SUPER EUX', 'EuxBlue'), ('SUPER EUX', 'EuxBlue')), 3.5, 3, look='rc')
    shops(m, 2.8, 15., .12, z, (('BANQUE', 'DejaSky'), ('PAIN', 'NutBrown'), ('OPTIQUE', 'EchoViolet'), ('PRESSING', 'IciGreen')), 3.5, 8, look='rc')
    entrance(m, 0, .12, z, 4.6, 2.7, 'Anthracite', 'SokoTerra', 'ENTRÉE')
    ribbon(m, -9.2, 4.9, z, 12., 2.2, 'Anthracite', 1.5)
    ribbon(m, 9.2, 4.9, z, 12., 2.2, 'Anthracite', 1.5)
    # Lames verticales ocre devant les bureaux.
    for side in (-1, 1):
        for i in range(12):
            m.block('SokoTerra', side * (3.6 + i * 1.06), 4.6, z - .5, .1, 2.9, .5)
        m.block('SokoTerra', side * 9.4, 7.5, z - .3, 12.8, .22, 1.)
        m.block('SokoTerra', side * 9.4, 4.4, z - .3, 12.8, .16, 1.)
    # Le djembé : un fût de bois en guise de tour d'entrée.
    m.lathe('NutBrown', (0, 3.4, z + .4), [(1.5, 0), (1.35, 1.1), (1.7, 1.9), (2.7, 4.6), (2.75, 5.6)], 24)
    m.lathe('Cream', (0, 9., z + .4), [(2.85, 0), (2.85, .35), (2.5, .5), (.05, .55)], 24)
    for i in range(12):
        a, b = 2 * math.pi * i / 12, 2 * math.pi * (i + .5) / 12
        for t in (a, a + math.pi / 6):
            m.beam('Cream', (math.cos(t) * 2.86, 9.05, z + .4 + math.sin(t) * 2.86), (math.cos(b) * 1.86, 5.4, z + .4 + math.sin(b) * 1.86), .07, .07)
    m.lathe('HasteRed', (0, 8.7, z + .4), [(2.84, 0), (2.84, .2)], 24)
    chassis(m, 'SokoTerra', 'La Djembé', 9.4, 8.6, z + .6, 1.7, 9.6, .5)
    words(m, 'EuxBlue', 'SUPER EUX', -9.4, 9.8, z + .7, 1.3, 9., .14)
    logo_pair(m, -9.4, 5.95, z - .6, .9)
    roof(m, 0, 8.6, 1.6, 31.4, 16.8, 'White', 5, 2, 3)
    tank(m, 13., 8.7, 8.)
    for x in (-12.4, -6.4, 6.4, 12.4):
        shrub(m, x, -9.5, 2.6, .6, int(x) % 7)
    bollards(m, (-3., -1.6, 1.6, 3.), -9.75)
    service(m, 15.75, 4., 270)
    m.save()


def cocorico_mall():
    """D'après la photo du chantier (dalles filantes, angles coupés, cour ouverte) et celle de l'entrée : mur de verre entre deux
    piliers clairs, flancs habillés de lames noires."""
    m = Model('cocorico_mall', 1024, 35, .25, tall=True)
    pavement(m, -17, 17, -11., 11.)
    n, step = 6, 3.4
    wings = ([(-16.4, 10.4), (-16.4, -6.6), (-14.2, -8.8), (-5.2, -8.8), (-5.2, 10.4)], [(16.4, 10.4), (16.4, -6.6), (14.2, -8.8), (5.2, -8.8), (5.2, 10.4)])
    top = .12 + n * step
    for wing in wings:
        slab(m, 'DarkGlass', spread(wing, -1.), 0, top)
        for k in range(1, n + 1):
            slab(m, 'Cladding', wing, k * step - .3, .55)
        # Lames noires du premier au troisième étage, puis à nu : on lit les dalles.
        for side in (0, 1, 2):
            frame, wide, _ = on_side(m, wing, side, -.35)
            with frame:
                for k in range(9 if side else 7):
                    m.block('Black', 0, 3.75 + k * .74, 0, wide - .3, .4, .16)
                count = max(1, round(wide / 3.6))
                for i in range(count + 1):
                    m.block('Cladding', -wide / 2 + .2 + i * (wide - .4) / count, 0, .1, .3, top, .3)
    m.block('Concrete', 0, 0, 7.4, 10.3, top - .5, 6., .03)
    # Entrée vitrée entre deux piliers clairs.
    m.block('Glass', 0, 3.6, -8., 9.4, 13.6, .5)
    for i in range(6):
        m.block('Anthracite', -4.6 + i * 1.84, 3.6, -8.28, .07, 13.6, .08)
    for k in range(9):
        m.block('Anthracite', 0, 3.6 + k * 1.7, -8.28, 9.4, .07, .08)
    for x in (-5.2, 5.2):
        m.block('Cladding', x, .1, -8.3, 1.3, 18.6, 1.6, .03)
    m.block('Cladding', 0, 17.2, -8.2, 9.2, 1.5, 1.6, .03)
    m.block('White', 0, 3.3, -9.3, 9.2, .3, 2.6, .04)
    glazing(m, -4.5, 4.5, .14, -8., 3., 'Anthracite', 'V..V')
    entrance(m, 0, .12, -8., 4.4, 2.5, 'Anthracite', 'RingRed', 'BIENVENUE', .6)
    words(m, 'RingRed', 'Rond-Point', -.7, 14.8, -8.36, 1.35, 7., .12)
    words(m, 'RingRed', 'marché', .6, 13.6, -8.36, .85, 4., .1)
    m.block('RingRed', 0, 7.2, -8.34, 4., 1.2, .08)
    words(m, 'White', 'bienvenue', 0, 7.8, -8.4, .62, 3.6)
    for x, paint, title, sub in ((-7.4, 'RingRed', 'FRAIS', 'du marché'), (7.4, 'DejaSky', '1 000', 'produits')):
        billboard(m, x, 4.2, -9., 2.5, 3.4, paint, title, sub)
    chassis(m, 'KingGold', 'Cocorico Mall', .8, 20.9, -8.6, 2.3, 15., .3)
    # Le coq, en tôle pliée.
    cock = [(-1.1, -.9), (-1.5, .5), (-.9, .1), (-.2, .1), (.3, 1.), (.75, 1.35), (1.35, 1.), (1., .8), (.95, -.2), (.4, -.95)]
    m.front('HasteRed', [(-8.6 + u * 1.2, 22.6 + v * 1.2) for u, v in cock], -8.25, -8.1)
    m.front('KingGold', [(-8.6 + u * 1.2, 22.6 + v * 1.2) for u, v in ((.45, 1.3), (.5, 1.75), (.7, 1.45), (.9, 1.75), (.98, 1.3))], -8.27, -8.12)
    m.beam('Grey', (-8.6, 20.6, -8.2), (-8.6, 21.6, -8.2), .12, .12)
    for x in (-10.8, 10.8):
        m.block('Cladding', x, top, 4., 5., 2.2, 5., .03)
        air(m, x, top, -2.6, 2.4, 1.8, 1.2)
    for x in (-13., -8.6, 8.6, 13.):
        shrub(m, x, -10.3, 2.4, .6, int(x) % 5)
    m.save()


def le_pentagone():
    """Sans photo trouvée ; le plan à cinq côtés vient du nom. Trois niveaux, boutiques au pied."""
    m = Model('le_pentagone', 1024, 35, .35)
    R = 14.6
    plan = [(R * math.cos(math.radians(a)), R * math.sin(math.radians(a)) + 1.2) for a in (-126, -54, 18, 90, 162)]
    slab(m, 'Concrete', spread(plan, .9), 0, .12)
    slab(m, 'Cream', plan, 0, 12.4)
    for y, h, k, paint in ((3.6, .5, .9, 'EchoViolet'), (7.7, .4, .5, 'Cladding'), (12.3, .9, .4, 'EchoViolet')):
        slab(m, paint, spread(plan, k), y, h)
    titles = ((('BIJOUX', 'KingGold'), None, ('MODE', 'DejaPink')), (('TAILLEUR', 'DejaSky'), ('TISSUS', 'PrisOrange'), ('COIFFURE', 'IciGreen')),
              (('CAFÉ', 'NutBrown'), ('PHOTO', 'DejaSky'), ('JOUETS', 'HasteRed')), (('MEUBLES', 'NutGreen'), ('RADIO', 'EchoViolet'), ('CUIR', 'SokoTerra')),
              (('SPORT', 'RingBlue'), ('LIVRES', 'PrisOrange'), ('FLEURS', 'DejaPink')))
    for i in range(5):
        frame, wide, yaw = on_side(m, plan, i)
        with frame:
            step = (wide - 1.2) / 3
            for k, shop in enumerate(titles[i]):
                x = -step + k * step
                if shop:
                    if i in (0, 1, 4):
                        glazing(m, x - step / 2 + .15, x + step / 2 - .15, .14, -.04, 2.5, 'White', 'cv', k)
                    else:
                        m.block('Grey', x, .14, -.05, step - .5, 2.6, .08)
                    m.block(shop[1], x, 2.7, -.2, step - .3, .8, .3)
                    if i in (0, 1, 4):
                        # Texte tourné avec son côté.
                        words(m, 'White', shop[0], x, 3.1, -.36, .42, step - 1., 0., yaw)
            for y in (4.7, 8.7):
                ribbon(m, 0, y, 0, wide - 1.6, 2.2, 'EchoViolet', 2.3, 'DarkGlass' if y > 8 else 'Glass')
        x, z = plan[i]
        m.column('Cladding', x * 1.0, .1, (z - 1.2) * 1.0 + 1.2, .5, .5, 12.6, 10)
    z = plan[0][1]
    entrance(m, 0, .12, z, 4.6, 2.6, 'White', 'EchoViolet', 'ENTRÉE', 1.)
    m.block('Glass', 0, 4.2, z - .3, 4.8, 8., .5)
    for k in range(5):
        m.block('EchoViolet', 0, 4.2 + k * 2., z - .56, 4.8, .1, .06)
    for x in (-2.4, 0, 2.4):
        m.block('EchoViolet', x, 4.2, z - .56, .12, 8., .08)
    words(m, 'White', 'Le Pentagone', 0, 12.76, z - .46, 1., 13., .08)
    # Cinq côtés, cinq couleurs : l'étoile posée sur le toit.
    for k, paint in enumerate(('EchoViolet', 'DejaPink', 'PrisOrange', 'KingGold', 'IciGreen')):
        a, b = math.radians(90 + k * 72), math.radians(162 + k * 72)
        m.beam(paint, (math.cos(a) * 1.8, 15.6 + math.sin(a) * 1.8, z + .6), (math.cos(b) * 1.8, 15.6 + math.sin(b) * 1.8, z + .6), .3, .5)
    m.block('Grey', 0, 13.2, z + .6, .16, 1., .16)
    skylight(m, 0, 13.2, 1.6, 7., 7.)
    for x in (-6.4, 6.4):
        air(m, x, 13.2, 3., 2.2, 1.7, 1.1)
    m.save()


def cercle_center():
    """Sans photo trouvée, composé : le « carré » de la zone 4 tourné en rond, tour de verre et anneau d'enseigne."""
    m = Model('cercle_center', 1024, 35, .3)
    pavement(m, -13, 13, -11., 10.6)
    m.block('White', 0, 0, 5., 25.4, 8., 11.4, .04)
    m.column('Glass', 0, .1, -2., 8.2, 8.2, 11., 40)
    for i in range(20):
        a = 2 * math.pi * i / 20
        if math.sin(a) < .5:
            m.block('White', math.cos(a) * 8.24, .1, -2 + math.sin(a) * 8.24, .16, 11., .16)
    for y, r, h, paint in ((3.5, 9., .45, 'RingRed'), (7.3, 8.6, .3, 'White'), (10.9, 9., .7, 'White'), (11.6, 8.4, .3, 'Cladding')):
        m.lathe(paint, (0, y, -2.), [(r, 0), (r, h)], 40)
    for side, names in ((-1, (('MODE', 'DejaPink'),)), (1, (('RESTO', 'PrisOrange'),))):
        shops(m, side * 10.4 - 2.2, side * 10.4 + 2.2, .12, -.72, names, 3.3, 4 + side)
        ribbon(m, side * 10.4, 4.7, -.72, 4.2, 2., 'RingRed', 1.4)
    entrance(m, 0, .12, -9.8, 4.6, 2.7, 'White', 'RingRed', 'ENTRÉE', .7)
    # Anneau dressé au-dessus de la porte.
    disc(m, 'RingRed', 0, 13.9, -8., 2.5, .5, 32, 1.95)
    m.block('Grey', 0, 11.6, -7.8, .3, .6, .3)
    words(m, 'RingRed', 'C', 0, 13.9, -8.2, 2.1, 2.4, .2)
    m.front('White', [(-5.6, 8.1), (5.6, 8.1), (5.6, 9.9), (-5.6, 9.9)], -10.35, -10.1)
    words(m, 'Anthracite', 'Cercle Center', 0, 9., -10.37, 1.25, 10., .1)
    m.block('Concrete', 0, 8., 5., 25., .06, 11.)
    parapet(m, 'White', 0, 8., 5., 25.4, 11.4, .5, .2)
    for x in (-9.6, 9.6):
        air(m, x, 8.06, 6., 2.2, 1.7, 1.1)
        shrub(m, x, -3.4, 4., .9, int(x) % 4)
    service(m, 12.75, 6., 270)
    m.save()


def mall_z_presque_5():
    """Sans photo trouvée, composé : trois niveaux décalés, un grand Z de métal, terrasse au dernier étage."""
    m = Model('mall_z_presque_5', 1024, 35, .3)
    z = -7.4
    pavement(m, -13, 13, -10., z + .3)
    m.block('Anthracite', 0, 0, 1.4, 25.4, 3.9, 17., .03)
    m.block('White', -1., 3.9, .9, 23.4, 3.7, 17.4, .03)
    m.block('Anthracite', 1.6, 7.6, 1.8, 21.6, 3.5, 15.6, .03)
    shops(m, -12.4, -2.6, .12, z + .26, (('BASKETS', 'HasteRed'), ('PARFUM', 'DejaPink'), ('SUSHI', 'IciGreen')), 3.4, 3)
    shops(m, 2.8, 12.4, .12, z + .26, (('TÉLÉ', 'DejaSky'), ('CAFÉ', 'NutBrown'), ('BIJOUX', 'KingGold')), 3.4, 8)
    entrance(m, .1, .12, z + .3, 4.6, 2.7, 'White', 'PrisOrange', 'ENTRÉE')
    ribbon(m, -1., 4.5, -7.86, 21.6, 2.4, 'Anthracite', 1.8)
    ribbon(m, 5.4, 8.1, -6.06, 13.4, 2.4, 'White', 1.7, 'DarkGlass')
    # Le grand Z penché, en travers de la façade.
    bars = [((-10.6, 10.9), (-3.4, 10.9)), ((-3.6, 10.7), (-10.4, 4.5)), ((-10.6, 4.3), (-3.4, 4.3))]
    for k, ((x0, y0), (x1, y1)) in enumerate(bars):
        m.beam('PrisOrange', (x0, y0, -8.35 + (k == 1) * .12), (x1, y1, -8.35 + (k == 1) * .12), .5, .9)
    words(m, 'PrisOrange', 'MALL Z', 5.4, 12.1, -6.5, 1.9, 9., .16)
    words(m, 'PrisOrange', 'presque 5', 5.4, 7.27, -7.84, .55, 6.)
    m.block('White', 5.4, 11.1, -6.3, 13.6, .14, .7)
    # Terrasse du toit : garde-corps de verre, parasols.
    m.block('LightGlass', 1.6, 11.1, -5.9, 21.4, .9, .06)
    for x, paint in ((-6.4, 'PrisOrange'), (-2.8, 'White'), (10.4, 'PrisOrange')):
        m.block('Grey', x, 11.1, -3.6, .06, 2.2, .06)
        m.lathe(paint, (x, 13.1, -3.6), [(1.5, 0), (.04, .6)], 10)
        m.lathe('White', (x, 11.8, -3.6), [(.6, 0), (.6, .05)], 10)
    m.block('Cladding', 6., 11.1, 5.4, 6., 2.4, 4.6, .03)
    air(m, -5., 11.1, 5.6, 2.4, 1.8, 1.2)
    bollards(m, (-2.6, -1.2, 1.4, 2.8), -9.75, 'PrisOrange')
    service(m, 12.75, 3.4, 270)
    m.save()


def hyper_hate_plateau():
    """Sans photo de façade trouvée. Magasin de 1988 au pied d'un immeuble du centre : brise-soleil de béton, enseigne rouge et verte."""
    m = Model('hyper_hate_plateau', 1024, 35, .4, tall=True)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'Beige', -11.7, 11.7, F, 8., 5., [(-11.2, -3.), (-2.8, 2.8), (3., 11.2)], 3.4)
    m.block('EuxBlue', 0, 3.45, F - .3, 23.8, 1.55, .8, .04)
    for k in range(4):
        m.block('RingBlue', 0, 3.6 + k * .34, F - .72, 23.8, .13, .06)
    words(m, 'White', 'Hyper HÂTE', 1., 4.25, F - .77, 1.2, 11., .1)
    logo_haste(m, -7.4, 4.2, F - .76, .7)
    glazing(m, -11.2, -3., .14, F, 3.1, 'White', 'rvrv', 3, 2.4)
    glazing(m, 3., 11.2, .14, F, 3.1, 'White', 'vrvr', 5, 2.4)
    entrance(m, 0, .12, F, 5., 2.6, 'White', 'IciGreen')
    # Six niveaux de bureaux derrière une résille de béton.
    m.block('DarkGlass', 0, 5., 1.6, 22., 19.2, 12.)
    for k in range(7):
        m.block('Beige', 0, 5. + k * 3.2, 1.4, 23., .4, 13.6)
    for x in range(-5, 6):
        m.block('Beige', x * 2.25, 5., -5.05, .26, 19.4, .8)
        m.block('Beige', x * 2.25, 5., 8., .26, 19.4, .3)
    for side in (-1, 1):
        m.block('Beige', side * 11.2, 5., 1.6, .4, 19.4, 12.6)
        for k in range(6):
            for v in (-2.4, 1.6, 5.2):
                m.block('Glass', side * 11.42, 6.1 + k * 3.2, v, .06, 1.4, 1.7)
    for k in range(6):
        cooler(m, -8.9 + (k * 5 % 9) * 2.25, 5.6 + k * 3.2, -4.75)
    parapet(m, 'Beige', 0, 24.6, 1.4, 23., 13.6, .7, .2)
    m.block('Beige', -4., 24.6, 3., 6., 3., 5., .03)
    tank(m, 5.4, 24.7, 3.)
    dish(m, 8., 25.2, -3.)
    trolleys(m, 8.8, -7.3, 5, 'IciGreen', roof=False)
    bollards(m, [-10 + i * 2.2 for i in range(4)], -7.75, 'White')
    m.save()


def galerie_du_parking():
    """Sans photo trouvée, composé : galerie d'angle du centre, arcades, étage de bureaux, rampe de parking sur le côté."""
    m = Model('galerie_du_parking', 1024, 35, .4)
    z = -7.
    pavement(m, -14, 14, -10., z + 2.)
    m.block('Cream', 0, 0, 2.6, 27.4, 4.2, 14.6, .03)
    m.block('Cream', 0, 4.2, 1.3, 27.4, 7.4, 17.2, .03)
    shops(m, -13.4, 6.4, .12, z + 2.24, (('TABAC', 'NutBrown'), ('CHEMISES', 'DejaSky'), ('GALERIE', 'NutGreen'), ('MONTRES', 'KingGold'), ('LIVRES', 'HasteRed')), 3.6, 4, out=0)
    # Arcades sur colonnes, face au boulevard.
    for i in range(8):
        m.column('Cream', -13.1 + i * 26.2 / 7, .1, z + .1, .34, .34, 3.4, 12)
    m.block('NutGreen', -3.6, 3.7, z - .2, 20., 1.25, .5, .03)
    words(m, 'White', 'Galerie du Parking', -3.6, 4.32, z - .47, .95, 17., .1)
    # Sortie du parking, sous l'immeuble.
    m.block('Void', 10., .1, z + 2.2, 6., 3.4, .12)
    m.block('EchoYellow', 10., 3.1, z + .9, 6.2, .4, .3)
    words(m, 'Anthracite', 'PARKING 2,10 m', 10., 3.3, z + .73, .3, 5.4)
    m.block('RingBlue', 12.8, 4.7, z - .95, 1.5, 1.5, .2, .06)
    words(m, 'White', 'P', 12.8, 5.45, z - 1.07, 1.1)
    m.beam('White', (7.6, 1.1, z + .5), (12., 1.1, z + .5), .1, .14)
    for k in range(4):
        m.block('HasteRed', 8.2 + k * 1.1, 1.02, z + .42, .5, .16, .02)
    m.block('EchoYellow', 12.3, .1, z + .5, .5, 1.1, .5, .03)
    for k in range(2):
        y = 5.6 + k * 3.1
        ribbon(m, 0, y, z - .3, 25.6, 1.7, 'NutGreen', 1.7, 'DarkGlass')
        m.block('Cladding', 0, y + 1.75, z - .5, 26.6, .16, .7)
        m.block('Cladding', 0, y - .15, z - .4, 26.6, .14, .5)
    roof(m, 0, 11.6, 1.3, 27.4, 17.2, 'Cream', 4, 2, 3)
    chassis(m, 'NutGreen', 'La Galerie', -5., 11.8, z + .4, 1.5, 9., .8)
    tank(m, 10., 11.7, 6.)
    for x in (-10.5, -5.2, .2):
        shrub(m, x, -9.4, 2.4, .6, int(x) % 5, 'NutGreen')
    m.save()


def galerie_marchande():
    """Modèle commun aux petites galeries sans photo : rangée de boutiques, étage à balcon, toit de tôle."""
    m = Model('galerie_marchande', 1024, 35, .55)
    pavement(m, -12, 12, -7., -4.7)
    m.block('Cream', 0, 0, 1.2, 23.4, 7.2, 11.8, .03)
    shops(m, -11.6, -2.2, .12, -4.76, (('PHARMACIE', 'IciGreen'), ('PAGNES', 'PrisOrange'), ('BEAUTÉ', 'DejaPink')), 3.3, 3)
    shops(m, 2.2, 11.6, .12, -4.76, (('TÉLÉPHONE', 'DejaSky'), ('QUINCAILLE', 'NutBrown'), ('GLACIER', 'EchoViolet')), 3.3, 7)
    m.block('Void', 0, .12, -4.7, 4., 3.1, .1)
    for k in range(6):
        m.block('Stone', 0, .12 + k * .42, -4.72 + .001 * k, 2.4, .06, .14)
    m.block('SokoTerra', 0, 3.3, -5.1, 23.9, .22, 1.1)
    m.block('White', 0, 3.6, -5.55, 23.6, .1, .08)
    for i in range(33):
        m.block('White', -11.7 + i * .731, 3.5, -5.55, .05, .9, .05)
    m.block('White', 0, 4.4, -5.55, 23.6, .1, .1)
    for i in range(8):
        window(m, -10.4 + i * 2.97, 4.7, -4.7, 1.5, 1.4, 'SokoTerra')
        if i % 3 == 0:
            cooler(m, -9. + i * 2.97, 5.6, -4.7)
    m.block('SokoTerra', 0, 6.3, -5., 10.4, 1.8, .5, .04)
    words(m, 'White', 'GALERIE', 0, 7.2, -5.27, 1.2, 8.8, .1)
    m.prism('Tin', [(-5.2, 7.2), (1.2, 8.7), (7.6, 7.2), (7.6, 7.1), (-5.2, 7.1)], -12., 12.)
    m.save()


def ivoire_troc_center():
    """Les quatre corps et leurs deux liaisons viennent de l'emprise d'OpenStreetMap, à demi-échelle ; sans photo de la façade trouvée, elle est composée."""
    m = Model('ivoire_troc_center', 1024, 35, .25)
    pavement(m, -19, 19, -18.4, 18.4)
    # Le socle des commerces : la place d'entrée s'ouvre entre les deux premiers corps.
    m.block('Cladding', 0, 0, 1.6, 35.7, 3.98, 31., .04)
    for side, names in ((-1, (('CAFÉ', 'NutBrown'), ('MODE', 'Anthracite'), ('BANQUE', 'NutGreen'))), (1, (('RESTO', 'SokoTerra'), ('MARCHÉ', 'IciGreen'), ('GLACES', 'DejaPink')))):
        x = side * 11.4
        m.block('Cladding', x, 0, -10., 13.2, 4., 11., .04)
        shops(m, x - 6.4, x + 6.4, .12, -15.56, names, 3.4, 4 + side)
    for x in (-11.4, 11.4):
        for front, z in ((True, -9.2), (False, 9.4)):
            depth = 12.4 if front else 13.4
            m.block('White', x, 4., z, 13.4, 12.8, depth, .05)
            for floor in range(4):
                y = 4.5 + floor * 3.1
                ribbon(m, x, y, z - depth / 2, 12.4, 2.2, 'Anthracite', 1.55, 'DarkGlass' if floor % 2 else 'Glass')
                for s in (-1, 1):
                    with m.at(x + s * 6.7, 0, z, -90 * s):
                        ribbon(m, 0, y, 0, depth - 1.2, 2.2, 'Anthracite', 1.9)
                m.block('Copper', x, y - .28, z - depth / 2 - .2, 13.6, .2, .5)
            # Lames verticales : l'ombre sur les vitres.
            for k in range(9):
                m.block('Copper', x - 5.9 + k * 1.475, 4.4, z - depth / 2 - .32, .1, 12.2, .34)
            m.block('Concrete', x, 16.8, z, 13.1, .06, depth - .3)
            parapet(m, 'White', x, 16.8, z, 13.4, depth, .7, .22)
            for k in range(2):
                air(m, x - 2.6 + k * 5, 16.9, z + 1.6, 2., 1.6)
    # Les deux passerelles vitrées, et le bar sur le toit de la première.
    for z in (-6., 8.):
        m.block('Anthracite', 0, 7., z, 9.6, .3, 4.4)
        ribbon(m, 0, 7.3, z - 2.1, 9.6, 5.6, 'Anthracite', 1.6)
        m.block('White', 0, 12.9, z, 9.6, .4, 4.6)
    for x in (-3, 0, 3):
        m.block('Straw', x, 15.1, -6., 2.2, .12, 2.6)
        m.beam('Wood', (x, 13.3, -6.), (x, 15.1, -6.), .12, .12)
        m.block('Wood', x, 13.3, -7.4, 1., .75, .6)
    m.block('LightGlass', 0, 13.3, -8.2, 9.6, 1., .06)
    # L'entrée, son auvent et ses jardinières.
    glazing(m, -4.4, 4.4, .12, -13.96, 3.2, 'Anthracite', 'VvvvV')
    entrance(m, 0, .12, -13.9, 4.4, 2.7, 'Anthracite', 'Copper', 'ENTRÉE', 1.)
    m.block('Copper', 0, 4., -14.4, 9.4, 1.5, .8, .05)
    words(m, 'White', 'Ivoire Troc Center', 0, 4.78, -14.84, .8, 8.6, .08)
    for x in (-3.9, 3.9):
        shrub(m, x, -16.6, 1.6, .8, int(x))
    m.save()


MODELS = {f.__name__: f for f in (la_plasse_palmeraie, jardin_place, la_djembe, cocorico_mall, le_pentagone, cercle_center, mall_z_presque_5, hyper_hate_plateau,
                                  galerie_du_parking, galerie_marchande, ivoire_troc_center)}
