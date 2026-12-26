"""Commissariat et prison : bâtiments, murs, cellules et mobilier. La façade regarde -z."""
from atelier import Model
from batiments import cooler, door, flag, parapet, window


def bars(m, x0, x1, z, height=2.3, gap=.16, paint='DarkGrey'):
    """Grille à barreaux verticaux, d'un poteau à l'autre."""
    n = max(2, round((x1 - x0) / gap))
    for i in range(n + 1):
        m.column(paint, x0 + (x1 - x0) * i / n, 0, z, .018, .018, height, 5)
    for y in (.08, height * .5, height):
        m.block(paint, (x0 + x1) / 2, y - .03, z, x1 - x0 + .06, .06, .06)


def barbed(m, x0, x1, y, z):
    """Trois fils et leurs potences, au sommet d'un mur."""
    n = round((x1 - x0) / 2.5)
    for i in range(n + 1):
        x = x0 + .05 + (x1 - x0 - .1) * i / n
        m.beam('DarkGrey', (x, y, z), (x, y + .55, z - .3), .05, .05)
    for k in range(3):
        a = .18 + k * .17
        m.beam('Tin', (x0, y + a, z - a * .55), (x1, y + a, z - a * .55), .025, .025)


def police_station():
    m = Model('commissariat', 1024, 35, .9)
    m.block('White', 0, 0, .5, 11.6, 6.4, 6.6, .05)
    m.block('Blue', 0, 0, .5, 11.7, 1.05, 6.7, .04)
    m.block('Blue', 0, 3.15, .5, 11.75, .22, 6.75, .03)
    parapet(m, 'White', 0, 6.4, .5, 11.6, 6.6, .5)
    for floor in range(2):
        for x in (-4.4, -2.5, 2.5, 4.4):
            window(m, x, 1.25 + floor * 3.05, -2.82, 1.15, 1.35, 'Blue', floor == 0)
        cooler(m, 5.3 if floor else -5.3, .9 + floor * 3.1, -2.8)
    window(m, 0, 4.3, -2.82, 1.7, 1.35, 'Blue')
    m.block('Void', 0, .18, -2.82, 2.1, 2.35, .06)
    for side in (-1, 1):
        door(m, side * .52, .18, -2.86, 1., 2.3, 'Navy', 'White')
        m.column('White', side * 1.75, .18, -3.7, .13, .11, 2.75, 10)
        with m.at(side * 5.8, 0, .5, -90 * side):
            for z in (-1.8, .2, 2.2):
                window(m, z, 4.3, 0, 1., 1.3, 'Blue', False)
    m.block('Concrete', 0, 0, -3.4, 4.6, .18, 1.2, .03)
    m.block('Blue', 0, 2.93, -3.35, 4.4, .26, 1.35, .03)
    m.block('Navy', 0, 3.42, -2.95, 8.4, .78, .14, .02)
    m.text('White', 'COMMISSARIAT DE POLICE', 0, 3.81, -3.04, .4, width=7.9)
    flag(m, -4.9, -3.5, 6.6, 1)
    m.save()


def prison_gate():
    m = Model('prison_porte', 1024, 35, 1.1)
    m.block('Beige', 0, 0, .4, 11.8, 5.2, 6.4, .05)
    m.block('Bronze', 0, 0, .4, 11.9, .8, 6.5, .04)
    parapet(m, 'Beige', 0, 5.2, .4, 11.8, 6.4, .6)
    for side in (-1, 1):
        m.block('Stone', side * 2.5, 0, -2.95, .8, 6.6, .9, .05)
        for floor in range(2):
            window(m, side * 4.5, 1.4 + floor * 2.1, -2.82, .9, .8, 'DarkGrey', True)
    m.block('Stone', 0, 4.7, -2.95, 5.8, 1.5, .8, .05)
    m.block('Navy', 0, 4.9, -3.38, 5.2, 1.05, .08, .02)
    m.text('White', "MAISON D'ARRÊT", 0, 5.62, -3.44, .36, width=4.8)
    m.text('Yellow', 'ET DE RÉFLEXION', 0, 5.16, -3.44, .26, width=4.4)
    # Le portail plein, et son portillon pour les visites.
    for side in (-1, 1):
        m.block('Teal', side * 1.03, .05, -2.9, 2.02, 4.4, .12, .02)
        for y in (.9, 2.3, 3.7):
            m.block('DarkGrey', side * 1.03, y, -2.98, 1.95, .1, .06)
    m.block('DarkGreen', -.95, .08, -3.0, .95, 2.05, .06, .02)
    m.block('Void', -.95, 1.5, -3.05, .4, .2, .04)
    barbed(m, -5.8, 5.8, 5.8, -2.6)
    m.save()


def prison_wall():
    m = Model('mur_prison', 512, 35, 1.2)
    m.block('Beige', 0, 0, 0, 10, 3.9, .35, .03)
    m.block('Bronze', 0, 0, 0, 10.02, .7, .42, .02)
    m.block('Stone', 0, 3.85, 0, 10.05, .16, .5, .02)
    for x in (-4.8, 0, 4.8):
        m.block('Stone', x, 0, 0, .4, 3.9, .55, .03)
    barbed(m, -5, 5, 4., 0)
    m.save()


def watchtower():
    m = Model('mirador', 512, 35, .9)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.beam('Concrete', (sx * 1.2, 0, sz * 1.2), (sx * .95, 5.2, sz * .95), .28, .28)
    for y in (1.7, 3.5):
        for s in (-1, 1):
            m.block('Concrete', 0, y, s * 1.08, 2.2, .14, .14)
            m.block('Concrete', s * 1.08, y, 0, .14, .14, 2.2)
    m.block('Concrete', 0, 5.2, 0, 2.9, .2, 2.9, .03)
    for s in (-1, 1):
        m.block('Beige', 0, 5.4, s * 1.35, 2.8, .95, .12, .02)
        m.block('Beige', s * 1.35, 5.4, 0, .12, .95, 2.8, .02)
        for t in (-1, 1):
            m.block('White', s * 1.3, 6.3, t * 1.3, .13, 1.15, .13)
    m.prism('Rust', [(-1.8, 7.4), (0, 8.1), (1.8, 7.4), (1.8, 7.3), (-1.8, 7.3)], -1.8, 1.8)
    m.beam('DarkGrey', (.9, 6.4, -1.4), (.9, 6.35, -1.7), .1, .1)
    m.lathe('Lamp', (.9, 6.36, -1.7), [(.12, 0), (.2, -.18)], 12, 'z')
    for i in range(16):
        m.beam('DarkGrey', (-.25, .3 + i * .31, 1.25 - i * .016), (.25, .3 + i * .31, 1.25 - i * .016), .04, .04)
    m.save()


def cell_block():
    m = Model('bloc_cellules', 1024, 35, 1.)
    m.block('Ochre', 0, 0, .6, 19.6, 6.6, 6.4, .05)
    m.block('Bronze', 0, 0, .6, 19.7, .9, 6.5, .04)
    parapet(m, 'Ochre', 0, 6.6, .6, 19.6, 6.4, .5)
    m.block('Concrete', 0, 3.2, -3.1, 19.4, .18, 1.2, .03)
    n = 78
    m.beam('Teal', (-9.6, 4.35, -3.62), (9.6, 4.35, -3.62), .07, .07)
    for i in range(n + 1):
        m.block('Teal', -9.6 + 19.2 * i / n, 3.38, -3.62, .035, .95, .035)
    for i in range(5):
        m.column('Concrete', -9.4 + i * 4.7, 0, -3.55, .14, .14, 3.2, 8)
    for floor in range(2):
        y = floor * 3.38
        for i in range(7):
            x = -8.4 + i * 2.8
            m.block('Teal', x - .5, y + .03, -2.62, .95, 2.05, .1, .02)
            m.block('Void', x - .5, y + 1.45, -2.69, .42, .24, .04)
            m.block('Chrome', x - .15, y + 1., -2.7, .12, .16, .05)
            window(m, x + .65, y + 1.45, -2.62, .7, .55, 'DarkGrey', True, False, False)
            m.text('White', str(floor * 7 + i + 1), x - .5, y + 2.25, -2.63, .2)
    m.save()


def inner_wall():
    m = Model('mur_interieur', 256, 35, .5)
    m.block('White', 0, 0, 0, 4, 2.6, .2, .01)
    m.block('Blue', 0, 0, 0, 4.01, 1.1, .23, .01)
    m.save()


def lockup():
    """Cellule de garde à vue : trois murs, une grille, un bat-flanc."""
    m = Model('cellule', 512, 35, .8)
    m.block('Stone', 0, 0, 1.4, 4, 2.6, .2, .01)
    for side in (-1, 1):
        m.block('Stone', side * 1.9, 0, 0, .2, 2.6, 3, .01)
    bars(m, -1.8, 1.8, -1.35, 2.5)
    m.block('Concrete', 0, 0, 1.05, 3.5, .42, .55, .03)
    m.block('Navy', -.6, .9, -1.4, .16, .24, .1)
    m.save()


def counter():
    m = Model('guichet', 512, 35, .4)
    m.block('Wood', 0, 0, 0, 4, 1.02, .8, .03)
    m.block('DarkWood', 0, 1.02, -.05, 4.2, .07, 1., .02)
    for i in range(4):
        m.block('DarkWood', -1.5 + i, .15, -.41, .8, .72, .04, .015)
    m.block('Navy', 0, 2.15, 0, 2.4, .4, .06, .02)
    m.text('White', 'ACCUEIL', 0, 2.35, -.05, .26)
    for side in (-1, 1):
        m.column('Grey', side * 1.1, 1.09, 0, .03, .03, 1.1, 6)
    # Main courante, tampon et combiné.
    m.box('Navy', (-.9, 1.12, -.1), (.42, .05, .3), .01)
    m.box('White', (-.4, 1.1, -.12), (.24, .02, .32), .003)
    m.column('Red', .1, 1.09, -.15, .05, .03, .1, 8)
    m.box('Black', (1.2, 1.14, .05), (.26, .1, .22), .02)
    m.beam('Black', (1.08, 1.23, .05), (1.32, 1.23, .05), .06, .05)
    m.save()


def desk():
    m = Model('bureau_plaintes', 512, 35, .3)
    m.block('Wood', 0, .72, 0, 1.8, .06, .85, .015)
    for side in (-1, 1):
        m.block('DarkWood', side * .72, 0, .02, .34, .72, .75, .015)
    # La machine à écrire et sa feuille.
    m.box('Teal', (-.1, .84, .08), (.44, .14, .36), .03, 2)
    m.lathe('Black', (-.36, .95, .2), [(.04, 0), (.04, .52)], 8, 'x')
    m.box('White', (-.1, 1.06, .24), (.24, .26, .01), turn=(0, 12, 0))
    for i in range(4):
        m.box('Cream' if i % 2 else 'Orange', (.6, .77 + i * .035, .05), (.32, .03, .42), .004, turn=(i * 5 - 6, 0, 0))
    m.save()


def workbench():
    m = Model('etabli', 512, 35, .4)
    m.block('Wood', 0, .8, 0, 2.4, .1, .9, .02)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.block('DarkWood', sx * 1.05, 0, sz * .33, .12, .8, .12, .01)
    m.block('Wood', 0, .25, 0, 2.1, .05, .6)
    for i in range(4):
        m.box('Copper' if i % 2 else 'Wood', (0, .33 + i * .06, .05), (1.8 - i * .2, .05, .16), .005, turn=(i * 3 - 4, 0, 0))
    m.box('DarkGrey', (-.95, .97, -.3), (.2, .16, .26), .02)
    # Un tabouret en cours, une scie, un maillet.
    m.block('Wood', .55, 1.22, .05, .42, .05, .42, .01)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.beam('DarkWood', (.55 + sx * .15, 1.22, .05 + sz * .15), (.55 + sx * .19, .9, .05 + sz * .19), .045, .045)
    m.box('Tin', (-.25, .915, -.1), (.6, .012, .13), turn=(20, 0, 0))
    m.box('DarkWood', (-.57, .925, .02), (.13, .04, .14), .01, turn=(20, 0, 0))
    m.save()


def sewing():
    m = Model('table_couture', 512, 35, .3)
    m.block('Wood', 0, .72, 0, 1.3, .05, .65, .015)
    for side in (-1, 1):
        m.block('Black', side * .52, 0, 0, .05, .72, .5)
    m.block('Black', 0, .12, 0, 1., .04, .3)
    m.box('Black', (.05, .8, 0), (.52, .06, .2), .01)
    m.box('Black', (.27, .92, 0), (.11, .26, .13), .02)
    m.box('Black', (.05, 1.04, 0), (.5, .1, .12), .03, 2)
    m.box('Chrome', (-.16, .92, 0), (.05, .2, .06), .01)
    m.lathe('Chrome', (.34, 1., 0), [(.1, 0), (.1, .03)], 14, 'x')
    m.box('Orange', (-.32, .765, .02), (.55, .025, .5), .008)
    m.panel('Orange', [(-.6, .76, -.25), (-.05, .76, -.33), (-.08, .35, -.36), (-.55, .3, -.34)], .012)
    m.save()


def goal():
    m = Model('but', 256, 35, .3)
    for side in (-1, 1):
        m.column('White', side * 1.5, 0, 0, .05, .05, 1.95, 8)
        m.beam('White', (side * 1.5, 1.92, 0), (side * 1.5, .05, .95), .05, .05)
    m.beam('White', (-1.55, 1.95, 0), (1.55, 1.95, 0), .1, .1)
    for i in range(11):
        x = -1.5 + i * .3
        m.beam('Stone', (x, 1.92, .02), (x, .05, .95), .015, .015)
    for i in range(6):
        k = i / 6
        m.beam('Stone', (-1.5, 1.92 - 1.87 * k, .95 * k), (1.5, 1.92 - 1.87 * k, .95 * k), .015, .015)
    m.save()


def garden():
    """Planches de légumes : gombo, piment, salade."""
    m = Model('potager', 512, 40, .5)
    for row in range(3):
        z = -.95 + row * .95
        m.block('Bark', 0, 0, z, 5.8, .16, .6, .07, 2)
        for i in range(9):
            x = -2.6 + i * .65
            if row == 0:
                m.blob('LightLeaf', (x, .22, z), .2, .55, .5, i, 1)
            elif row == 1:
                m.column('Leaf', x, .1, z, .025, .015, .6, 5)
                m.blob('Leaf2', (x, .62, z), .2, .7, .5, i, 1)
            else:
                m.blob('Leaf3', (x, .36, z), .2, .9, .5, i, 1)
                m.blob('Red', (x + .1, .38, z - .17), .045, 1.2, 0, i, 1)
    m.save()


def canteen():
    m = Model('cantine', 512, 35, .5)
    for x in (-1.9, 1.9):
        for z in (-.6, .6):
            m.column('DarkWood', x, 0, z, .06, .05, 2.35, 6)
    m.prism('Tin', [(-1., 2.3), (1., 2.55), (1., 2.6), (-1., 2.35)], -2.2, 2.2)
    m.block('Concrete', 0, 0, -.2, 3.6, .85, .7, .03)
    m.block('Tin', 0, .85, -.2, 3.7, .04, .8, .01)
    for x, paint in ((-1.1, 'Attieke'), (0, 'DeepOrange'), (1.1, 'Attieke')):
        m.lathe('Tin', (x, .89, -.2), [(.26, 0), (.32, .1), (.32, .36), (.29, .36), (.27, .28)], 16)
        m.lathe(paint, (x, 1.16, -.2), [(.27, 0), (.2, .05)], 14)
    for i in range(6):
        m.lathe('Yellow' if i % 2 else 'SkyBlue', (1.62, .89 + i * .03, -.35), [(.1, 0), (.14, .04)], 12)
    m.save()


def shower():
    m = Model('douches', 512, 35, .8)
    m.block('White', 0, 0, .5, 4, 2.2, .16, .01)
    m.block('Teal', 0, 0, .5, 4.01, .9, .19, .01)
    for i in range(4):
        m.block('White', -2 + i * 4 / 3, 0, 0, .1, 1.7, 1.1, .01)
    for i in range(3):
        x = -4 / 3 + i * 4 / 3
        m.beam('Chrome', (x, 2.05, .4), (x, 2.05, .05), .04, .04)
        m.lathe('Chrome', (x, 1.98, .05), [(.1, 0), (.03, .07)], 10)
        m.column('Chrome', x, 1.05, .38, .02, .02, 1., 6)
    m.lathe('Black', (1.2, 2.2, .5), [(.5, 0), (.52, .1), (.52, .6), (.3, .75), (.12, .8)], 16)
    m.save()


MODELS = {'commissariat': police_station, 'prison_porte': prison_gate, 'mur_prison': prison_wall, 'mirador': watchtower,
          'bloc_cellules': cell_block, 'mur_interieur': inner_wall, 'cellule': lockup, 'guichet': counter, 'bureau_plaintes': desk,
          'etabli': workbench, 'table_couture': sewing, 'but': goal, 'potager': garden, 'cantine': canteen, 'douches': shower}
