"""Les magasins de vêtements : Kiabien, Hugo Stagiaire et la friperie. Marques et enseignes inventées."""
import math
import random

from atelier import Model

BRIGHT = ['Red', 'Yellow', 'Teal', 'White', 'Navy', 'Pink', 'Green', 'Orange', 'SkyBlue', 'Purple', 'Cream', 'Black']
SOBER = ['Navy', 'Black', 'DarkGrey', 'Beige', 'White', 'Bark', 'Grey']


def make(name, size=1024, dirt=.1):
    return Model(name, size, 35, dirt)


def hanger(m, paint, x, y, z, long=.72, wide=.46, thick=.05, legs=False):
    """Un vêtement sur cintre, vu de la tranche quand on longe le portant. (z, y) = silhouette."""
    w = wide / 2
    outline = [(z - .05, y), (z - w * .8, y - .07), (z - w * 1.05, y - .38), (z - w * .78, y - .36), (z - w * .72, y - long), (z + w * .72, y - long), (z + w * .78, y - .36), (z + w * 1.05, y - .38), (z + w * .8, y - .07), (z + .05, y)]
    if legs:
        # Un pantalon plié en deux sur sa barre.
        outline = [(z - w * .8, y - .06), (z - w * .72, y - long), (z + w * .72, y - long), (z + w * .8, y - .06)]
    m.prism(paint, outline, x - thick / 2, x + thick / 2, .012)
    m.beam('Tin', (x, y, z), (x, y + .07, z), .012, .012)


def rail(m, r, x0, x1, y, z, paints, step=.115, long=.72, metal='Tin', legs=False):
    """Une tringle pleine. Les vêtements vont par petits groupes de même couleur."""
    m.beam(metal, (x0, y + .06, z), (x1, y + .06, z), .03, .03)
    x, paint, left = x0 + .1, r.choice(paints), 0
    while x < x1 - .06:
        if left == 0:
            paint, left = r.choice(paints), r.randint(2, 5)
        hanger(m, paint, x, y, z, long + r.uniform(-.06, .06), thick=r.uniform(.04, .06), legs=legs)
        x += step + r.uniform(-.015, .02)
        left -= 1


def pile(m, r, x, y, z, paints, count=4, yaw=0):
    with m.at(x, y, z, yaw):
        for k in range(count):
            m.block(r.choice(paints), r.uniform(-.01, .01), k * .052, 0, .36, .05, .3, .018, 2)


def shirt(m, paint, x, y, z, size=1., face=-1):
    """Un haut accroché de face."""
    k = size
    m.front(paint, [(x - .1 * k, y), (x - .24 * k, y - .06 * k), (x - .4 * k, y - .3 * k), (x - .3 * k, y - .36 * k), (x - .22 * k, y - .24 * k), (x - .22 * k, y - .7 * k),
                    (x + .22 * k, y - .7 * k), (x + .22 * k, y - .24 * k), (x + .3 * k, y - .36 * k), (x + .4 * k, y - .3 * k), (x + .24 * k, y - .06 * k), (x + .1 * k, y), (x, y - .06 * k)], z, z + face * .05, .015)


def trousers(m, paint, x, y, z, size=1.):
    """Un pantalon accroché de face par la ceinture."""
    k = size
    m.front(paint, [(x - .19 * k, y), (x - .24 * k, y - .9 * k), (x - .05 * k, y - .9 * k), (x, y - .3 * k), (x + .05 * k, y - .9 * k), (x + .24 * k, y - .9 * k), (x + .19 * k, y)], z, z - .05, .012)


def skirt(m, paint, x, y, z, size=1.):
    k = size
    m.front(paint, [(x - .17 * k, y), (x - .32 * k, y - .62 * k), (x + .32 * k, y - .62 * k), (x + .17 * k, y)], z, z - .06, .012)


def shoe(m, paint, x, y, z, sole='White'):
    m.prism(sole, [(z - .14, y), (z + .13, y), (z + .13, y + .03), (z - .14, y + .03)], x - .045, x + .045, .01)
    m.prism(paint, [(z - .135, y + .03), (z - .12, y + .07), (z - .02, y + .085), (z + .04, y + .13), (z + .12, y + .135), (z + .125, y + .03)], x - .042, x + .042, .015)


def mannequin(m, x, z, top, bottom, skirt=False, yaw=0):
    """Mannequin sans visage, habillé."""
    with m.at(x, 0, z, yaw):
        m.lathe('Tin', (0, 0, 0), [(.2, 0), (.2, .02), (.02, .03)], 16)
        if skirt:
            m.lathe(bottom, (0, 0, 0), [(.24, .55), (.2, .8), (.15, 1.)], 16, squash=.75)
            for s in (-1, 1):
                m.lathe('Cream', (s * .075, 0, 0), [(.03, .04), (.045, .3), (.055, .56)], 10)
        else:
            for s in (-1, 1):
                m.lathe(bottom, (s * .08, 0, 0), [(.055, .06), (.06, .4), (.085, .78), (.1, 1.)], 12)
        m.lathe(top, (0, 0, 0), [(.17, .92), (.145, 1.08), (.175, 1.28), (.19, 1.38), (.12, 1.47), (.05, 1.5)], 16, squash=.7)
        for s in (-1, 1):
            m.beam(top, (s * .17, 1.42, 0), (s * .25, 1.12, .02), .085, .085, .03)
            m.beam('Cream', (s * .25, 1.13, .02), (s * .26, .86, -.04), .05, .05, .02)
        m.lathe('Cream', (0, 0, 0), [(.045, 1.48), (.045, 1.56), (.085, 1.62), (.095, 1.72), (.07, 1.82), (.01, 1.85)], 14)


# ---------------------------------------------------------------- Devantures

def front(name, title, slogan, paint, letters, dolls, frame='White'):
    m = make('boutique_' + name)
    m.block(frame, 0, 0, .1, 6, 4., .6, .02)
    m.block(paint, 0, 2.95, -.32, 5.9, 1., .14, .04)
    m.text(letters, title, 0, 3.55, -.41, .42, width=5.4)
    m.text('White' if paint != 'White' else letters, slogan, 0, 3.15, -.41, .17, width=5.2)
    for x in (-2.9, 2.9):
        m.block(paint, x, 0, -.32, .2, 2.95, .14, .02)
    # Deux vitrines éclairées, et la porte ouverte au milieu.
    for s in (-1, 1):
        m.box('Cream', (s * 1.9, 1.45, -.21), (1.75, 2.7, .02))
        m.block(paint, s * 1.9, 0, -.45, 1.8, .22, .5, .02)
        m.block('Lamp', s * 1.9, 2.8, -.4, 1.6, .04, .12)
        with m.at(0, .22, 0):
            dolls(m, s * 1.9, -.45, s)
        m.block('Tin', s * .98, 0, -.3, .07, 2.9, .3, .01)
    m.box('Void', (0, 1.42, -.205), (1.85, 2.84, .02))
    m.box('Lamp', (0, 2.55, -.22), (1.2, .05, .02))
    for x, c in ((-.55, 'Teal'), (-.2, 'Red'), (.2, 'Yellow'), (.55, 'White')):
        shirt(m, c if name == 'kiabien' else 'DarkGrey', x, 1.9, -.215, .42)
    m.block('DarkGrey', 0, 0, -.55, 1.8, .015, .7)
    m.save()


def dolls_kiabien(m, x, z, s):
    mannequin(m, x - .4, z, 'Orange' if s < 0 else 'Yellow', 'Navy', s > 0)
    mannequin(m, x + .4, z, 'White' if s < 0 else 'Red', 'Blue' if s < 0 else 'Black')


def dolls_hugo(m, x, z, s):
    mannequin(m, x, z, 'Navy' if s < 0 else 'Beige', 'Navy' if s < 0 else 'Bark')
    m.front('White', [(x - .05, 1.47), (x + .05, 1.47), (x, 1.15)], z - .15, z - .13)
    m.box('DarkRed', (x, 1.3, z - .155), (.03, .3, .01))


# ---------------------------------------------------------------- Kiabien

def rack(name, paints, long, metal, ends):
    """Portant double, servi des deux côtés."""
    m = make(name, 2048)
    r = random.Random(name)
    for z in (-.32, .32):
        rail(m, r, -1.95, 1.95, 1.42, z, paints, long=long, metal=metal, legs=name == 'portant_bas')
    for x in (-1.98, 1.98):
        m.beam(metal, (x, .05, -.32), (x, 1.5, -.32), .04, .04)
        m.beam(metal, (x, .05, .32), (x, 1.5, .32), .04, .04)
        m.block(metal, x, 0, 0, .06, .06, .95, .01)
        m.beam(metal, (x, 1.48, -.32), (x, 1.48, .32), .03, .03)
    m.block(ends, 0, .06, 0, 3.9, .04, .5, .01)
    for k in range(7):
        pile(m, r, -1.65 + k * .55, .1, 0, paints, r.randint(2, 4))
    m.box(ends, (0, 1.72, 0), (1.3, .26, .04), .02)
    m.text('White', {'portant_hauts': 'HAUTS', 'portant_bas': 'BAS'}.get(name, ''), 0, 1.72, -.03, .15, width=1.1)
    for z in (0,):
        m.beam(metal, (0, 1.48, z), (0, 1.62, z), .03, .03)
    m.beam(metal, (-1.98, 1.48, 0), (1.98, 1.48, 0), .03, .03)
    m.save()


def fold_table(name, wood, paints):
    m = make(name)
    r = random.Random(name)
    m.block(wood, 0, .72, 0, 2.4, .06, 1.2, .015)
    m.block(wood, 0, .25, 0, 2.2, .04, 1., .01)
    for x in (-1.1, 1.1):
        for z in (-.5, .5):
            m.block(wood, x, 0, z, .07, .72, .07)
    for i in range(5):
        for z in (-.3, .3):
            pile(m, r, -.92 + i * .46, .78, z, paints, r.randint(2, 6))
        pile(m, r, -.92 + i * .46, .29, 0, paints, 4)
    m.save()


def wall(name, back, trim, paints, title, letters, shoes=False, legs=False):
    """Meuble mural de quatre mètres : tringle en bas, étagères et pièces de face en haut ; ou un mur de chaussures."""
    m = make(name, 2048)
    r = random.Random(name)
    m.block(back, 0, 0, .3, 4, 2.9, .08)
    for x in (-1.97, 0, 1.97):
        m.block(trim, x, 0, .1, .06, 2.5, .42, .01)
    m.block(trim, 0, 2.5, .1, 4, .4, .46, .02)
    m.text(letters, title, 0, 2.7, -.14, .22, width=3.6)
    m.block('Lamp', 0, 2.47, -.05, 3.8, .03, .06)
    m.block(trim, 0, 0, .1, 4, .1, .46, .01)
    if shoes:
        for row in range(5):
            y = .32 + row * .43
            m.block(trim, 0, y - .03, .1, 3.9, .03, .4)
            for i in range(14):
                if (i * 5 + row * 3) % 11 == 10 or i in (6.5,):
                    continue
                x = -1.82 + i * .28
                paint = r.choice(paints)
                for s in (-.05, .05):
                    shoe(m, paint, x + s, y, .08, 'White' if back == 'White' else 'Black')
    else:
        for x in (-1, 1):
            rail(m, r, x - .93, x + .93, 1.12, .08, paints, long=.78, metal='Tin' if back == 'White' else 'Copper', legs=legs)
            m.block(trim, x, 1.3, .1, 1.9, .03, .4)
            for k in range(4):
                pile(m, r, x - .68 + k * .45, 1.33, .08, paints, r.randint(2, 4))
        for i in range(5):
            if not legs:
                shirt(m, r.choice(paints), -1.5 + i * .75, 2.4, .24, .85)
            elif back == 'White' and i % 2:
                skirt(m, r.choice(paints), -1.5 + i * .75, 2.36, .24, .9)
            else:
                trousers(m, r.choice(paints), -1.5 + i * .75, 2.42, .24, .85)
    m.save()


def cabins(name, paint, frame):
    """Deux cabines d'essayage et leur miroir."""
    m = make(name)
    m.block(frame, 0, 0, .55, 4, 2.4, .08)
    for x in (-1.96, -.66, .66, 1.96):
        m.block(frame, x, 0, 0, .08, 2.4, 1.15, .01)
    for x in (-1.31, 1.31):
        m.beam('Tin', (x - .62, 2.2, -.5), (x + .62, 2.2, -.5), .03, .03)
        for k in range(9):
            m.lathe(paint, (x - .55 + k * .1, 0, -.5 + (k % 2) * .05), [(.06, .12), (.055, 2.18)], 7)
        m.block('Wood', x + .3, .42, .3, .5, .05, .35, .01)
    m.box('Tin', (0, 1.2, .48), (1.1, 2.1, .04), .01)
    m.box('LightGlass', (0, 1.2, .455), (1., 2., .02))
    m.block(frame, 0, 2.4, 0, 4, .35, 1.2, .02)
    m.text('White' if frame != 'White' else 'DarkGrey', 'ESSAYAGE', 0, 2.57, -.62, .2, width=3)
    m.save()


def counter(name, body, top, title, letters):
    m = make(name)
    m.block(body, 0, 0, 0, 1.9, .95, 2.6, .03)
    m.block(top, 0, .95, 0, 2., .05, 2.7, .015)
    m.box('DarkGrey', (.1, 1.06, -.5), (.35, .12, .4), .02)
    m.box('SkyBlue', (.0, 1.25, -.5), (.03, .28, .4), .01, 1, (0, 0, -12))
    for k, paint in enumerate(('Teal', 'Orange', 'White') if name == 'comptoir_kiabien' else ('Black', 'DarkRed')):
        m.block(paint, -.3 + k * .1, 1., .3 + k * .32, .16, .34, .26, .01)
    with m.at(yaw=90):
        m.text(letters, title, 0, .55, -.97, .26, 90, width=2.2)
    m.save()


def dolls_island(name, base, sets):
    m = make(name)
    m.block(base, 0, 0, 0, 2.6, .25, 1.3, .03)
    with m.at(0, .25, 0):
        for i, (top, bottom, skirt) in enumerate(sets):
            mannequin(m, -.8 + i * .8, .12 * (i % 2) - .06, top, bottom, skirt, -14 + i * 14)
    m.save()


# ---------------------------------------------------------------- Hugo Stagiaire

def luxury_table():
    m = make('table_luxe')
    m.block('DarkWood', 0, 0, 0, 2.2, .85, 1.1, .02)
    m.block('LightGlass', 0, .85, 0, 2.2, .04, 1.1, .01)
    m.block('Copper', 0, .8, 0, 2.24, .05, 1.14, .01)
    for i, paint in enumerate(('DarkRed', 'Navy', 'Purple', 'DarkGreen', 'Ochre', 'Black')):
        m.box(paint, (-.85 + i * .17, .905, -.25), (.07, .02, .42), .006)
    for x, paint in ((.45, 'Bark'), (.8, 'Black')):
        for s in (-.055, .055):
            shoe(m, paint, x + s, .89, -.2, 'Black')
    for i in range(3):
        m.box('Black', (-.7 + i * .5, .94, .3), (.3, .1, .22), .01)
        m.box('Copper', (-.7 + i * .5, .995, .3), (.05, .005, .23))
    m.save()


def armchair():
    m = make('fauteuil_luxe', 512)
    m.block('Bark', 0, .12, 0, .85, .32, .8, .06, 2)
    m.block('Bark', 0, .3, .34, .85, .62, .18, .07, 2)
    for s in (-1, 1):
        m.block('Bark', s * .38, .2, 0, .16, .45, .8, .06, 2)
        for z in (-.32, .32):
            m.block('Copper', s * .34, 0, z, .05, .13, .05)
    m.save()


# ---------------------------------------------------------------- Friperie

def rag(m, r, x, y, z, paint):
    """Un chiffon froissé, à plat sur le tas."""
    m.blob(paint, (x, y, z), r.uniform(.13, .23), r.uniform(.28, .45), .5, r.randint(0, 9999), 1)


def heap():
    """Le tas où l'on fouille, sur sa bâche."""
    m = make('tas_friperie', 2048, .3)
    r = random.Random(5)
    m.box('Blue', (0, .012, 0), (3.6, .02, 2.4))
    m.blob('Bark', (0, .05, 0), 1.05, .38, .15, 3, 2)
    for i in range(170):
        a, d = r.uniform(0, 2 * math.pi), math.sqrt(r.random())
        h = .5 * (1 - d) ** .8
        rag(m, r, math.cos(a) * d * 1.55, .07 + h, math.sin(a) * d * 1.0, r.choice(BRIGHT + SOBER + ['Blue', 'Salmon', 'DarkRed', 'Mint']))
    m.save()


def bales():
    """Balles sanglées, dont une éventrée."""
    m = make('balles_friperie', 1024, .5)
    r = random.Random(2)
    for x, y, z, yaw in ((-.75, 0, .1, 4), (.55, 0, .15, -6), (-.1, .72, .12, 9)):
        with m.at(x, y, z, yaw):
            m.block('Beige', 0, 0, 0, 1.15, .72, .8, .1, 3)
            for s in (-.36, 0, .36):
                m.block('Navy', s, -.005, 0, .05, .735, .815, .01)
            m.text('Black', '45 KG', 0, .45, -.42, .13, width=.9)
            m.text('DarkRed', 'CHOIX 1', 0, .25, -.42, .1, width=.9)
    for i in range(34):
        rag(m, r, 1.45 + r.uniform(-.42, .42), .1 + r.random() * .28, -.15 + r.uniform(-.4, .4), r.choice(BRIGHT))
    m.save()


def thrift_rack():
    """Structure de bois, vêtements serrés sur deux hauteurs, le meilleur accroché de face."""
    m = make('etal_friperie', 2048, .5)
    r = random.Random(11)
    for x in (-2.4, 0, 2.4):
        m.beam('Bark', (x, 0, .3), (x + .03, 2.5, .3), .08, .08)
        m.beam('Bark', (x, 0, -.25), (x, 1.35, -.25), .07, .07)
    for y, z in ((2.4, .3), (1.3, -.25), (2.0, .3)):
        m.beam('Bark', (-2.5, y, z), (2.5, y + .02, z), .06, .06)
    rail(m, r, -2.35, 2.35, 1.2, -.25, BRIGHT + SOBER, .085, .7)
    for i in range(7):
        shirt(m, r.choice(BRIGHT + ['Salmon', 'Mint', 'DarkRed']), -2.1 + i * .7, 2.36 + r.uniform(-.03, .03), .24, .95)
    m.save()


def thrift_shoes():
    m = make('chaussures_friperie', 1024, .4)
    r = random.Random(4)
    for k in range(3):
        m.box('Wood', (0, .32 + k * .26, -.45 + k * .42), (3.4, .04, .42), 0, 1, (-8, 0, 0))
    for x in (-1.6, 0, 1.6):
        m.beam('Bark', (x, 0, .5), (x, .85, .5), .07, .07)
        m.beam('Bark', (x, 0, -.6), (x, .3, -.6), .07, .07)
    for k in range(3):
        for i in range(12):
            paint = r.choice(BRIGHT + SOBER)
            for s in (-.05, .05):
                shoe(m, paint, -1.52 + i * .277 + s, .36 + k * .26, -.45 + k * .42, r.choice(['White', 'Cream', 'Black']))
    m.save()


def thrift_gate(name, title, slogan):
    """Portique d'entrée, peint à la main."""
    m = make(name, 1024, .5)
    for x in (-2.6, 2.6):
        m.beam('Bark', (x, 0, 0), (x, 3.3, 0), .14, .14)
    m.box('Yellow', (0, 2.95, 0), (5.4, .95, .06), .01)
    m.text('DarkRed', title, 0, 3.12, -.045, .33, width=5.)
    m.text('Navy', slogan, 0, 2.7, -.045, .17, width=5.)
    for i in range(8):
        shirt(m, BRIGHT[i], -2.1 + i * .6, 2.45, .03, .5)
    m.save()


def thrift_desk():
    m = make('table_friperie', 512, .4)
    m.block('Wood', 0, .7, 0, 1.2, .05, 1.8, .01)
    for x in (-.5, .5):
        for z in (-.8, .8):
            m.block('Bark', x, 0, z, .07, .7, .07)
    m.block('Red', .1, .75, -.4, .4, .16, .3, .02)
    for k in range(4):
        m.block('Black', -.2, .75 + k * .02, .4, .4, .015, .55, .01)
    m.save()


def sheet_wall():
    m = make('mur_tole', 512, .8)
    for i in range(8):
        m.block('Tin' if i % 3 else 'Rust', -1.75 + i * .5, 0, 0, .52, 2.3 + i % 2 * .06, .04)
    for x in (-1.9, 1.9):
        m.beam('Bark', (x, 0, .08), (x, 2.5, .08), .09, .09)
    m.save()


MODELS = {
    'boutique_kiabien': lambda: front('kiabien', 'KIABIEN', 'Bien habillé, bien vu', 'Teal', 'White', dolls_kiabien),
    'boutique_hugo': lambda: front('hugo', 'HUGO STAGIAIRE', "L'air du patron, le salaire en attente", 'Black', 'Ochre', dolls_hugo, 'DarkWood'),
    'portant_hauts': lambda: rack('portant_hauts', BRIGHT, .72, 'Tin', 'Teal'), 'portant_bas': lambda: rack('portant_bas', ['Blue', 'Navy', 'Black', 'Bark', 'Beige', 'Grey'], .98, 'Tin', 'Orange'),
    'table_pulls': lambda: fold_table('table_pulls', 'White', BRIGHT),
    'mur_hauts': lambda: wall('mur_hauts', 'White', 'Teal', BRIGHT, 'HAUTS ET ROBES', 'White'), 'mur_bas': lambda: wall('mur_bas', 'White', 'Orange', ['Blue', 'Navy', 'Black', 'Bark', 'Beige', 'Pink'], 'PANTALONS ET JUPES', 'White', legs=True),
    'mur_chaussures': lambda: wall('mur_chaussures', 'White', 'Purple', ['White', 'Black', 'Red', 'SkyBlue', 'Pink', 'Grey', 'Yellow'], 'CHAUSSURES', 'White', True),
    'cabines': lambda: cabins('cabines', 'Orange', 'White'), 'comptoir_kiabien': lambda: counter('comptoir_kiabien', 'Teal', 'White', 'KIABIEN', 'White'),
    'mannequins': lambda: dolls_island('mannequins', 'White', [('Pink', 'Purple', True), ('White', 'Blue', False), ('Yellow', 'Black', True)]),
    'luxe_costumes': lambda: wall('luxe_costumes', 'DarkWood', 'Bark', SOBER, 'COSTUMES ET ROBES', 'Ochre'), 'luxe_pantalons': lambda: wall('luxe_pantalons', 'DarkWood', 'Bark', ['Navy', 'Black', 'Beige', 'DarkGrey'], 'PANTALONS', 'Ochre', legs=True),
    'luxe_chaussures': lambda: wall('luxe_chaussures', 'DarkWood', 'Bark', ['Black', 'Bronze', 'Rust', 'DarkGrey'], 'SOULIERS', 'Ochre', True),
    'luxe_cabines': lambda: cabins('luxe_cabines', 'DarkRed', 'DarkWood'), 'comptoir_hugo': lambda: counter('comptoir_hugo', 'DarkWood', 'Black', 'HUGO STAGIAIRE', 'Ochre'),
    'luxe_mannequins': lambda: dolls_island('luxe_mannequins', 'Black', [('Navy', 'Navy', False), ('Black', 'Black', True), ('Beige', 'Bark', False)]),
    'table_luxe': luxury_table, 'fauteuil_luxe': armchair,
    'tas_friperie': heap, 'balles_friperie': bales, 'etal_friperie': thrift_rack, 'chaussures_friperie': thrift_shoes, 'table_friperie': thrift_desk, 'mur_tole': sheet_wall,
    'portique_troutrounou': lambda: thrift_gate('portique_troutrounou', 'FRIPERIE TROUTROUNOU', 'Fouille bien, le trésor est dessous'),
    'portique_yougou': lambda: thrift_gate('portique_yougou', 'FRIPERIE YOUGOU-YOUGOU', 'Premier choix, dernier prix'),
}
