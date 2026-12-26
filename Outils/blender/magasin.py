"""La galerie marchande et le supermarché Tombola : rayons, caisses, vitrines fermées, et les photos des articles.

Photos : python -B Outils/blender/magasin.py [articles...]  →  Resources/Objets/article_<nom>.png
Emballages inventés : jamais une vraie marque.
"""
import math
import os
import sys

from atelier import Model, ROOT

SIDES = 9


def bottle(m, paint, cap, label, r, h, neck=.4, sides=None):
    """Bouteille : corps, épaule, goulot, bouchon et étiquette."""
    s = sides or SIDES
    m.lathe(paint, (0, 0, 0), [(r * .92, 0), (r, h * .04), (r, h * .62), (r * neck, h * .84), (r * neck, h * .92)], s)
    m.lathe(cap, (0, 0, 0), [(r * neck * 1.15, h * .91), (r * neck * 1.15, h)], s)
    if label:
        m.lathe(label, (0, 0, 0), [(r * 1.02, h * .2), (r * 1.02, h * .5)], s)


def can(m, paint, r, h):
    m.lathe('Tin', (0, 0, 0), [(r, 0), (r, h)], SIDES)
    m.lathe(paint, (0, 0, 0), [(r * 1.02, h * .1), (r * 1.02, h * .9)], SIDES)


def word(m, text, y, z, height, width, paint='White'):
    if m.has_words:
        m.text(paint, text, 0, y, z, height, width=width)


def rice(m):
    m.box('White', (0, .19, 0), (.3, .38, .12), .05, 2)
    m.box('Green', (0, .19, -.012), (.26, .16, .12), .02)
    word(m, 'RIZ', .21, -.075, .085, .2)
    word(m, 'local · 5 kg', .145, -.075, .03, .2, 'Yellow')


def pasta(m):
    m.box('Yellow', (0, .15, 0), (.16, .3, .07), .02, 2)
    m.box('Red', (0, .2, -.005), (.165, .09, .07), .005)
    word(m, 'PÂTES', .2, -.044, .045, .14)


def oil(m):
    bottle(m, 'Yellow', 'Red', 'Orange', .055, .33, .38)
    word(m, 'HUILE', .115, -.06, .03, .09)


def tomato(m):
    can(m, 'Red', .05, .12)
    word(m, 'TOMATE', .06, -.055, .022, .09)


def biscuits(m):
    m.box('Purple', (0, .06, 0), (.24, .12, .06), .015)
    for x in (-.06, .06):
        m.lathe('Ochre', (x, .055, -.032), [(.036, 0), (.036, -.01)], SIDES, 'z')


def attieke(m):
    m.lathe('Attieke', (0, 0, 0), [(.07, 0), (.12, .04), (.125, .1), (.07, .17), (.02, .2)], SIDES)
    m.lathe('Green', (0, 0, 0), [(.026, .19), (.022, .205), (.05, .245)], SIDES)


def eggs(m):
    m.box('Beige', (0, .02, 0), (.32, .04, .27), .01)
    for i in range(6):
        for j in range(5):
            x, z = -.13 + i * .052, -.104 + j * .052
            m.lathe('Salmon' if (i * 3 + j) % 4 else 'Cream', (x, .035, z), [(.012, 0), (.022, .014), (.018, .036), (.004, .05)], 7 if SIDES > 9 else 5)


def chicken(m):
    m.box('White', (0, .015, 0), (.3, .03, .22), .01)
    m.lathe('Salmon', (0, .09, 0), [(.02, -.12), (.07, -.09), (.085, 0), (.06, .08), (.02, .11)], SIDES, 'x', .8)
    for s in (-1, 1):
        m.beam('Salmon', (.04, .09, s * .07), (.13, .11, s * .05), .05, .05, .015)
        m.beam('Cream', (.12, .11, s * .05), (.16, .115, s * .045), .02, .02)


def fish(m):
    m.box('White', (0, .015, 0), (.36, .03, .16), .01)
    m.lathe('Fish', (0, .06, 0), [(.006, -.17), (.03, -.13), (.042, -.05), (.036, .04), (.012, .12)], SIDES, 'x', .6)
    m.mesh('Navy', [(.11, .06, 0), (.175, .06, -.05), (.155, .06, 0), (.175, .06, .05), (.11, .07, 0), (.175, .068, -.05), (.155, .068, 0), (.175, .068, .05)],
           [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])


def banana(m):
    for k in range(4):
        x = -.05 + k * .034
        points = [(x + .012 * k, .03 + .05 * math.sin(math.pi * i / 5), -.13 + .26 * i / 5) for i in range(6)]
        for i in range(5):
            m.beam('Yellow' if k % 2 else 'LightLeaf', points[i], points[i + 1], .034, .036, .008)
    m.box('Bark', (.02, .03, .14), (.09, .035, .03), .01)


def mango(m):
    for x, z, paint in ((-.06, .01, 'Orange'), (.06, -.02, 'LightLeaf')):
        m.lathe(paint, (x, 0, z), [(.02, 0), (.055, .025), (.06, .06), (.04, .1), (.008, .12)], SIDES)


def water(m):
    bottle(m, 'SkyBlue', 'Blue', 'White', .05, .33, .36)
    word(m, 'EAU', .115, -.055, .035, .08, 'Blue')


def bissap(m):
    bottle(m, 'DarkRed', 'White', 'Pink', .045, .27, .42)


def coffee(m):
    m.lathe('Bronze', (0, 0, 0), [(.042, 0), (.052, .17)], SIDES)
    m.lathe('White', (0, 0, 0), [(.056, .17), (.05, .195)], SIDES)
    m.lathe('Beige', (0, 0, 0), [(.049, .055), (.0525, .125)], SIDES)


def soap(m):
    m.box('Mint', (0, .035, 0), (.15, .07, .09), .015, 2)
    m.box('White', (0, .035, -.004), (.1, .045, .088), .004)
    word(m, 'SAVON', .035, -.05, .022, .09, 'Teal')


def toothpaste(m):
    m.box('White', (0, .03, 0), (.24, .06, .06), .006)
    m.box('Red', (-.07, .03, -.001), (.09, .061, .061), .004)
    word(m, 'DENTS', .03, -.034, .022, .1, 'Blue')


def shampoo(m):
    bottle(m, 'Purple', 'White', 'Pink', .042, .23, .5)


def deodorant(m):
    m.lathe('Teal', (0, 0, 0), [(.03, 0), (.032, .02), (.032, .13), (.024, .145)], SIDES)
    m.lathe('White', (0, 0, 0), [(.027, .145), (.027, .19)], SIDES)


def bleach(m):
    m.box('White', (0, .12, 0), (.17, .24, .1), .03, 2)
    m.box('Blue', (0, .1, -.004), (.14, .11, .098), .005)
    m.lathe('Red', (-.03, .235, 0), [(.024, 0), (.024, .04)], SIDES)
    m.beam('White', (.0, .25, 0), (.07, .22, 0), .025, .025, .006)
    word(m, 'JAVEL', .1, -.056, .034, .12)


def sponges(m):
    for y, a, b in ((.0, 'Green', 'Yellow'), (.055, 'Blue', 'Pink')):
        m.block(b, 0, y, 0, .14, .036, .09, .006)
        m.block(a, 0, y + .036, 0, .14, .014, .09, .004)


def powder(m):
    m.box('Blue', (0, .13, 0), (.2, .26, .1), .012)
    m.lathe('White', (0, .15, -.045), [(.065, 0), (.065, -.01)], SIDES, 'z')
    word(m, 'LESSIVE', .15, -.06, .025, .11, 'Red')


GOODS = {
    'riz': rice, 'pates': pasta, 'huile': oil, 'tomate': tomato, 'biscuits': biscuits, 'attieke': attieke, 'oeufs': eggs, 'poulet': chicken, 'poisson': fish,
    'banane': banana, 'mangue': mango, 'eau': water, 'bissap': bissap, 'cafe': coffee, 'savon': soap, 'dentifrice': toothpaste, 'shampoing': shampoo,
    'deodorant': deodorant, 'javel': bleach, 'eponges': sponges, 'lessive': powder,
}
# Largeur d'un exemplaire en rayon.
WIDE = {'riz': .36, 'pates': .2, 'huile': .15, 'tomate': .13, 'biscuits': .28, 'eau': .14, 'bissap': .13, 'cafe': .14, 'savon': .19, 'dentifrice': .28, 'shampoing': .13,
        'deodorant': .1, 'javel': .22, 'eponges': .19, 'lessive': .25, 'attieke': .28, 'oeufs': .38, 'poulet': .36, 'poisson': .4, 'banane': .24, 'mangue': .26}


def make(name, size=1024, dirt=.15):
    m = Model(name, size, 35, dirt)
    m.has_words = False
    return m


def row(m, good, x0, x1, y, z, deep=1):
    """Une rangée d'articles, avec quelques trous comme dans un vrai rayon."""
    step = WIDE[good]
    count = int((x1 - x0) / step)
    for i in range(count):
        if (i * 7 + int(y * 10)) % 11 == 10:
            continue
        for k in range(deep):
            with m.at(x0 + (i + .5) * (x1 - x0) / count, y, z + k * .2):
                GOODS[good](m)


def gondola(name, paint, title, levels):
    """Rayon double face : la même offre devant et derrière. levels = articles par étage, du bas vers le haut."""
    m = make(name, 2048)
    m.block('Grey', 0, 0, 0, 6, .14, 1.05, .01)
    m.block('White', 0, .1, 0, 5.94, 1.5, .06)
    for x in (-2.97, 2.97):
        m.block(paint, x, 0, 0, .06, 1.62, 1.05, .015)
    heights = (.14, .58, .96, 1.32)
    for side in (0, 180):
        with m.at(yaw=side):
            for y, goods in zip(heights, levels):
                if y > .2:
                    m.block('White', 0, y - .03, -.27, 5.88, .03, .46)
                m.block(paint, 0, y - .035, -.505, 5.88, .05, .02)
                for i in range(12):
                    m.block('Yellow', -2.7 + i * .49, y - .03, -.518, .13, .04, .008)
                span = 5.8 / len(goods)
                for i, good in enumerate(goods):
                    row(m, good, -2.9 + i * span + .02, -2.9 + (i + 1) * span - .02, y, -.32)
            m.block(paint, 0, 1.6, -.1, 6, .3, .06, .02)
            m.text('White', title, 0, 1.75, -.14, .19, width=4)
    m.save()


def grocery():
    gondola('rayon_epicerie', 'Red', 'ÉPICERIE', [['riz', 'riz'], ['huile', 'pates'], ['pates', 'tomate', 'biscuits'], ['tomate', 'biscuits']])


def hygiene():
    gondola('rayon_hygiene', 'Teal', 'HYGIÈNE', [['savon', 'shampoing'], ['shampoing', 'savon'], ['dentifrice', 'deodorant'], ['deodorant', 'savon']])


def household():
    gondola('rayon_menage', 'Purple', 'MÉNAGE', [['javel', 'lessive'], ['lessive', 'javel'], ['eponges', 'javel'], ['eponges', 'eponges']])


def drinks():
    gondola('rayon_boissons', 'Blue', 'BOISSONS', [['eau', 'eau'], ['eau', 'bissap'], ['bissap', 'eau'], ['cafe', 'cafe']])


def fresh():
    m = make('etal_frais', 2048)
    m.block('Wood', 0, 0, 0, 5.9, .55, 1.3, .02)
    for x in (-2.4, -1.2, 0, 1.2, 2.4):
        m.block('DarkWood', x, .05, -.66, .06, .45, .02)
    for i, goods in enumerate(('mangue', 'banane', 'attieke', 'mangue', 'banane')):
        x = -2.36 + i * 1.18
        m.box('Bamboo', (x, .74, 0), (1.1, .06, 1.3), 0, 1, (0, -14, 0))
        for s in (-1, 1):
            m.box('Wood', (x + s * .55, .8, 0), (.04, .16, 1.32), 0, 1, (0, -14, 0))
        for r in range(4):
            z = -.46 + r * .3
            row(m, goods, x - .5, x + .5, .77 + z * .25, z)
    for x in (-2.9, 2.9):
        m.block('Green', x, 0, .6, .06, 1.25, .06)
    m.block('Green', 0, 1.1, .62, 5.86, .26, .05, .015)
    m.text('White', 'FRUITS ET LÉGUMES', 0, 1.23, .585, .18, width=4)
    m.save()


def fridge():
    m = make('frigo_mural', 2048)
    m.block('White', 0, 0, .2, 6, 2.05, .5, .02)
    m.block('Grey', 0, 0, -.1, 6, .3, .7, .02)
    m.block('White', 0, 1.98, -.1, 6, .32, .7, .03)
    m.block('Blue', 0, 2.03, -.46, 5.9, .22, .02)
    m.text('White', 'FRAIS', 0, 2.14, -.48, .16, width=3)
    m.block('Lamp', 0, 1.95, -.36, 5.8, .03, .08)
    for x in (-2.97, -1, 1, 2.97):
        m.block('White', x, .3, -.1, .05, 1.7, .65)
    for y, goods in ((.3, ('poulet', 'poisson', 'oeufs')), (.86, ('eau', 'poulet', 'bissap')), (1.4, ('bissap', 'eau', 'cafe'))):
        for i, good in enumerate(goods):
            x = -1.98 + i * 1.98
            if y > .4:
                m.block('LightGlass', x, y - .03, -.15, 1.9, .03, .5)
            row(m, good, x - .92, x + .92, y, -.25)
    m.save()


def till(name, closed):
    m = make(name)
    m.block('White', -.35, 0, 0, .8, .82, 2.9, .03)
    m.block('Red', -.35, .55, 0, .82, .12, 2.92, .02)
    m.block('Black', -.35, .82, -.35, .6, .03, 1.7)
    m.block('Tin', -.35, .82, 1., .7, .03, .8, .01)
    m.block('DarkGrey', .02, .82, .55, .2, .12, .3, .02)
    m.beam('DarkGrey', (.05, .9, .55), (.05, 1.2, .55), .05, .05)
    m.box('Black', (.05, 1.3, .55), (.04, .26, .36), .01, 1, (25, 0, 0))
    m.box('SkyBlue', (.075, 1.3, .54), (.02, .2, .3), 0, 1, (25, 0, 0))
    m.column('Grey', -.6, .8, -1.3, .02, .02, .95, 6)
    m.box('Red' if closed else 'Green', (-.6, 1.72, -1.3), (.5, .22, .05), .02)
    m.text('White', 'FERMÉE' if closed else 'OUVERTE', -.6, 1.72, -1.335, .1, width=.44)
    if closed:
        m.beam('Yellow', (-.95, .7, -1.38), (.75, .7, -1.38), .03, .06)
        m.block('Grey', .8, 0, -1.38, .06, .95, .06)
    else:
        for good, z in (('riz', -.9), ('eau', -.6), ('savon', -.35), ('pates', -.1)):
            with m.at(-.35, .85, z, 90):
                GOODS[good](m)
    m.save()


def trolleys():
    m = make('caddies', 1024)
    for k in range(4):
        x = -1. + k * .55
        for z in (-.24, .24):
            m.beam('Tin', (x - .3, .95, z), (x + .42, .82, z), .025, .025)
            m.beam('Tin', (x - .26, .5, z * .85), (x + .36, .5, z * .85), .025, .025)
            m.beam('Tin', (x - .26, .18, z), (x + .38, .18, z), .03, .03)
            m.beam('Tin', (x - .3, .95, z), (x - .26, .18, z), .025, .025)
            for w in (-.24, .34):
                m.lathe('Tire', (x + w, .06, z), [(.06, -.015), (.06, .015)], 9, 'z')
            for i in range(6):
                m.beam('Tin', (x - .24 + i * .12, .5, z * .87), (x - .24 + i * .13, .93 - i * .02, z), .012, .012)
        for i in range(5):
            m.beam('Tin', (x + .38, .5 + i * .08, -.22), (x + .38, .5 + i * .08, .22), .012, .012)
        m.beam('Red', (x - .33, 1., -.25), (x - .33, 1., .25), .045, .045, .01)
    m.save()


def shop_wall():
    m = make('mur_magasin', 256)
    m.block('Cream', 0, 0, 0, 4, 3.5, .2, .01)
    m.block('Purple', 0, 0, 0, 4.01, .35, .25, .01)
    m.block('Purple', 0, 3.1, 0, 4.01, .14, .23, .01)
    m.save()


def doors():
    m = make('porte_galerie', 512)
    for x in (-3.9, 3.9):
        m.block('Purple', x, 0, 0, .2, 3.4, .4, .02)
    for x in (-3.1, 3.1):
        m.block('LightGlass', x, .05, .1, 1.3, 2.5, .05)
        m.block('Tin', x, 2.55, .1, 1.35, .08, .08)
    m.block('Purple', 0, 3., 0, 8, .4, .4, .03)
    m.text('White', 'MERCI DE TA VISITE', 0, 3.2, -.22, .2, width=5)
    with m.at(yaw=180):
        m.text('White', 'SORTIE', 0, 3.2, -.22, .24, width=5)
    m.save()


def store(name, title, slogan, paint, letters, decor):
    m = make('vitrine_' + name, 1024)
    m.block('White', 0, 0, .1, 6, 4., .75, .02)
    m.block(paint, 0, 2.95, -.32, 5.9, 1., .14, .04)
    m.text(letters, title, 0, 3.55, -.41, .42, width=5.4)
    m.text(letters if paint == 'Mint' else 'White', slogan, 0, 3.15, -.41, .17, width=5.2)
    for x in (-2.9, 2.9):
        m.block(paint, x, 0, -.32, .2, 2.95, .14, .02)
    # Le rideau de fer, et la pancarte qui l'explique.
    for i in range(22):
        m.block('Tin', 0, .04 + i * .13, -.29, 5.6, .11, .05, .012)
    m.block('DarkGrey', 0, 0, -.32, 5.6, .06, .08)
    m.box('Yellow', (0, 1.55, -.36), (2.5, .8, .05), .02)
    m.text('Black', 'BIENTÔT', 0, 1.68, -.4, .3, width=2.3)
    m.text('Black', 'rideau fermé pour le moment', 0, 1.33, -.4, .11, width=2.3)
    decor(m)
    m.save()


def burger(m):
    with m.at(-2.2, .0, -.45):
        m.lathe('Ochre', (0, 1.02, 0), [(.3, 0), (.32, .08)], 14)
        m.lathe('Green', (0, 1.1, 0), [(.34, 0), (.34, .03)], 14)
        m.lathe('Bronze', (0, 1.13, 0), [(.31, 0), (.31, .08)], 14)
        m.dome('Ochre', 0, 1.21, 0, .32, .2, 14)
        m.column('DarkRed', 0, 0, 0, .2, .2, 1.02, 10)


def kebab(m):
    m.column('DarkGrey', -2.2, 0, -.45, .2, .2, .9, 10)
    m.lathe('Copper', (-2.2, .9, -.45), [(.05, 0), (.14, .06), (.24, .6), (.1, .7)], 12)


def cinema(m):
    for x in (-2.2, 2.2):
        m.box('Black', (x, 1.6, -.38), (.8, 1.2, .04), .01)
        m.box('Red' if x < 0 else 'Teal', (x, 1.6, -.405), (.68, 1.06, .01))
        m.lathe('Yellow', (x, 1.7, -.41), [(.18, 0), (.18, -.01)], 14, 'z')


def games(m):
    for x, paint in ((-2.2, 'Blue'), (2.2, 'Pink')):
        m.block(paint, x, 0, -.5, .6, 1.5, .35, .03)
        m.box('Black', (x, 1.15, -.69), (.44, .4, .02))
        m.block('Yellow', x, .8, -.72, .5, .06, .12, .01)


def fashion(m):
    for x, paint in ((-2.2, 'Orange'), (2.2, 'Teal')):
        m.column('Grey', x, 0, -.5, .16, .02, .6, 8)
        m.lathe(paint, (x, .6, -.5), [(.24, 0), (.14, .42), (.2, .78), (.06, .86)], 12)
        m.lathe('Bark', (x, 1.46, -.5), [(.05, 0), (.09, .1), (.08, .2), (.02, .25)], 10)


def clinic(m):
    for x in (-2.2, 2.2):
        m.box('Green', (x, 1.6, -.38), (.22, .7, .06), .01)
        m.box('Green', (x, 1.6, -.38), (.7, .22, .062), .01)


def planter():
    m = make('bac_plante', 512, 0)
    m.lathe('White', (0, 0, 0), [(.32, 0), (.42, .5), (.36, .5), (.34, .44)], 14)
    m.lathe('Bark', (0, .4, 0), [(.35, 0), (.01, .03)], 12)
    for i in range(13):
        a, lean, h = i * 2.4, .16 + i % 3 * .12, .75 + i % 4 * .15
        x, z = math.cos(a), math.sin(a)
        m.beam('Leaf2' if i % 2 else 'Leaf4', (x * .06, .42, z * .06), (x * lean, .42 + h * .7, z * lean), .07, .012)
        m.beam('Leaf3' if i % 2 else 'Leaf2', (x * lean, .42 + h * .7, z * lean), (x * (lean + .2), .42 + h, z * (lean + .2)), .06, .01)
    m.save()


def star(m, x, y, z, r, paint):
    points = [(x + math.sin(math.pi * i / 5) * r * (1 if i % 2 == 0 else .45), y + math.cos(math.pi * i / 5) * r * (1 if i % 2 == 0 else .45)) for i in range(10)]
    m.front(paint, points, z, z + .04)


def totem():
    m = make('totem_tombola', 512)
    m.block('Red', 0, 0, 0, .95, 3., .35, .06, 2)
    m.block('White', 0, .2, 0, .96, .06, .36)
    star(m, 0, 2.45, -.22, .32, 'Yellow')
    for i, letter in enumerate('TOMBOLA'):
        m.text('White', letter, 0, 1.98 - i * .25, -.19, .19)
    m.save()


def sign():
    m = make('enseigne_tombola', 512)
    m.block('Red', 0, 2.5, 0, 7, 1.7, .25, .08, 2)
    m.text('White', 'TOMBOLA', .5, 3.5, -.14, .85, width=5)
    m.text('Yellow', 'Tout le monde gagne. Surtout nous.', 0, 2.78, -.14, .22, width=6)
    star(m, -2.8, 3.5, -.17, .45, 'Yellow')
    for x in (-3, 3):
        m.block('Grey', x, 0, .05, .12, 2.6, .12)
    m.save()


MODELS = {
    'rayon_epicerie': grocery, 'rayon_hygiene': hygiene, 'rayon_menage': household, 'rayon_boissons': drinks, 'etal_frais': fresh, 'frigo_mural': fridge,
    'caisse': lambda: till('caisse', False), 'caisse_fermee': lambda: till('caisse_fermee', True), 'caddies': trolleys, 'mur_magasin': shop_wall, 'porte_galerie': doors,
    'vitrine_burger': lambda: store('burger', 'BURGER ROITELET', 'Petit roi, grosse faim', 'Orange', 'Yellow', burger),
    'vitrine_kebab': lambda: store('kebab', 'IRRÉEL KEBAB', 'Trop bon pour être vrai', 'DarkGreen', 'Yellow', kebab),
    'vitrine_cinema': lambda: store('cinema', 'MODESTIC', 'Le grand écran, sans se vanter', 'Navy', 'White', cinema),
    'vitrine_jeux': lambda: store('jeux', 'PARADIS PIXEL', 'Encore une partie', 'Purple', 'Lemon', games),
    'vitrine_mode': lambda: store('mode', 'KIABIEN', 'Bien habillé, bien vu', 'Teal', 'White', fashion),
    'vitrine_clinique': lambda: store('clinique', 'CLINIQUE ÇA VA ALLER', 'Assieds-toi, ça va aller', 'Mint', 'DarkGreen', clinic),
    'bac_plante': planter, 'totem_tombola': totem, 'enseigne_tombola': sign,
}


def photo(good):
    """L'article seul, éclairé, sur fond transparent."""
    global SIDES
    SIDES = 28
    import bpy
    from mathutils import Vector
    m = Model('photo', 64, 40, 0)
    m.has_words = True
    GOODS[good](m)
    for material in bpy.data.materials:
        tree = material.node_tree
        shine = next((n for n in tree.nodes if n.type == 'EMISSION'), None)
        if shine is None:
            continue
        matter = tree.nodes.new('ShaderNodeBsdfPrincipled')
        matter.inputs['Roughness'].default_value = .38
        tree.links.new(shine.inputs[0].links[0].from_socket, matter.inputs['Base Color'])
        tree.links.new(matter.outputs[0], next(n for n in tree.nodes if n.type == 'OUTPUT_MATERIAL').inputs[0])
    scene = bpy.context.scene
    bpy.context.view_layer.update()
    corners = [part.matrix_world @ v.co for part in m.parts for v in part.data.vertices]
    for part in m.parts:
        for face in part.data.polygons:
            face.use_smooth = False
        bpy.context.view_layer.objects.active = part
        part.select_set(True)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
    low, high = Vector([min(c[i] for c in corners) for i in range(3)]), Vector([max(c[i] for c in corners) for i in range(3)])
    middle, reach = (low + high) / 2, (high - low).length

    def aim(item, place):
        item.location = place
        item.rotation_euler = (middle - item.location).to_track_quat('-Z', 'Y').to_euler()
        scene.collection.objects.link(item)

    lens = bpy.data.cameras.new('objectif')
    lens.type, lens.ortho_scale = 'ORTHO', reach * 1.02
    camera = bpy.data.objects.new('camera', lens)
    # Dans le repère de Blender, l'avant du modèle regarde +y.
    aim(camera, middle + Vector((.45, 1., .5)).normalized() * 3)
    scene.camera = camera
    for place, power, size in (((1.2, 1.4, 2.), 42, 1.4), ((-1.8, 1., .8), 14, 2.)):
        lamp = bpy.data.lights.new('lampe', 'AREA')
        lamp.energy, lamp.size = power, size
        aim(bpy.data.objects.new('lampe', lamp), middle + Vector(place))
    world = bpy.data.worlds.new('fond')
    scene.world = world
    world.use_nodes = True
    fond = world.node_tree.nodes.get('Background') or world.node_tree.nodes.new('ShaderNodeBackground')
    fond.inputs[0].default_value, fond.inputs[1].default_value = (.85, .9, 1, 1), .55
    scene.render.engine, scene.cycles.device, scene.cycles.samples = 'CYCLES', 'CPU', 48
    scene.view_settings.view_transform = 'Standard'
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = 256
    scene.render.threads_mode, scene.render.threads = 'FIXED', 2
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.filepath = os.path.join(ROOT, 'Assets/SimsBabi/Resources/Objets', f'article_{good}.png')
    bpy.ops.render.render(write_still=True)
    print('PHOTO', good, flush=True)


if __name__ == '__main__':
    for good in sys.argv[1:] or GOODS:
        photo(good)
