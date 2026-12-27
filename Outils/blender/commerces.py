"""Les dix commerces que les joueurs achètent. Tous tiennent dans 10 m sur 8, façade vers -z. Noms inventés.

Les voitures du lavage et les gbakas sont posés par le jeu (StreetHouses.cs)."""
import math
import random

from atelier import Model
from batiments import awning, cooler, dish, door, parapet, railing, sheets, shutter, tank, window
from boutiques import mannequin
from marche import chair

WIDE, DEEP, FRONT = 10., 8., -4.


def make(name, dirt=.35):
    return Model('commerce_' + name, 1024, 35, dirt)


def sign(m, board, letters, title, slogan, y, z, w, h=.95, x=0., second='White'):
    m.block(board, x, y, z, w, h, .14, .03)
    m.text(letters, title, x, y + h * .62, z - .085, h * .44, width=w * .92)
    m.text(second, slogan, x, y + h * .2, z - .085, h * .19, width=w * .88)


def yard(m, paint='Concrete'):
    m.block(paint, 0, 0, 0, WIDE, .06, DEEP)


def post(m, paint, x, z, h, t=.12):
    m.block(paint, x, 0, z, t, h, t, .01)


def lamp(m, x, y, z):
    m.beam('Black', (x, y + .25, z + .2), (x, y + .1, z - .12), .04, .04)
    m.lathe('Bulb', (x, y - .06, z - .14), [(.02, 0), (.09, .06), (.06, .15)], 10)


def pot(m, x, z, r=.24, seed=0):
    m.lathe('Roof', (x, 0, z), [(r * .7, 0), (r, .4), (r * 1.08, .42), (r * .9, .44)], 14)
    m.blob('Leaf', (x, .75, z), r * 1.7, .9, .4, seed)


def crate(m, paint, x, y, z, yaw=0., w=.6, d=.42):
    with m.at(x, y, z, yaw):
        m.block(paint, 0, 0, 0, w, .3, d, .02)
        m.block('Void', 0, .29, 0, w - .08, .015, d - .08)


def hall(m, wall, h, z0=-1.2, wide=WIDE, trim='White'):
    """Corps de bâtiment, de z0 au fond, avec son toit plat."""
    depth = 4 - z0
    m.block(wall, 0, 0, z0 + depth / 2, wide, h, depth, .03)
    m.block(trim, 0, h - .02, z0 + depth / 2, wide + .16, .16, depth + .16, .03)
    parapet(m, wall, 0, h + .1, z0 + depth / 2, wide, depth, .45, .18)
    m.block('DarkGrey', 0, 0, z0 - .02, wide, .3, .06)


# ---------------------------------------------------------------- 1. Coiffure

def head(m, x, y, z, hair, kind):
    """Tête à coiffer."""
    m.lathe('Skin', (x, y, z), [(.08, 0), (.07, .1), (.12, .16), (.145, .28), (.12, .4), (.02, .45)], 14)
    m.lathe(hair, (x, y, z + .02), [(.13, .26), (.165, .32), (.14, .43), (.03, .5)], 14)
    if kind == 0:
        for i in range(9):
            a = math.pi * i / 8
            m.beam(hair, (x + math.cos(a) * .14, y + .3, z + .03 + math.sin(a) * .1), (x + math.cos(a) * .18, y - .12, z + .05 + math.sin(a) * .12), .035, .035)
    elif kind == 1:
        m.blob(hair, (x, y + .42, z + .02), .2, .9, .2, 3)
    else:
        m.lathe(hair, (x, y + .46, z + .02), [(.06, 0), (.11, .08), (.08, .18), (.01, .22)], 12)


def salon():
    m = make('coiffure', .15)
    yard(m, 'Stone')
    hall(m, 'Pink', 3.9, -2.2)
    sign(m, 'Purple', 'Yellow', 'TRESSES SANS STRESS', 'On finit avant minuit, promis', 2.9, -2.34, 9.4, 1.15)
    for x in (-2.9, 2.9):
        m.block('Cream', x, .5, -2.2, 3.2, 2.2, .07)
        for s in (-1, 1):
            m.block('White', x + s * 1.65, .4, -2.28, .12, 2.4, .16)
        m.block('White', x, .4, -2.3, 3.4, .12, .4, .02)
        for i, (hair, kind) in enumerate((('Black', 0), ('Rust', 1), ('Black', 2), ('DarkRed', 0))):
            head(m, x - 1.15 + i * .77, .75, -2.38, hair if x < 0 else ('Black', 'Bark', 'Purple', 'Black')[i], (kind + (x > 0)) % 3)
            m.block('White', x - 1.15 + i * .77, .52, -2.38, .2, .24, .2, .02)
        m.text('Purple', 'NATTES · TISSAGES' if x < 0 else 'BARBE · DÉGRADÉ', x, 2.35, -2.27, .24, width=3)
        lamp(m, x, 4.15, -2.35)
    door(m, 0, .06, -2.24, 1.3, 2.5, 'Purple')
    # La terrasse : on tresse dehors, à l'ombre.
    awning(m, 0, 2.85, -2.4, 9.4, 1.35, 'Purple', 'Pink')
    for x, yaw in ((-3.4, 190), (-1.9, 170), (3.2, 185)):
        chair(m, 'White', x, -3.2, yaw)
    m.block('Wood', 1.9, 0, -3.4, .9, .5, .4, .03)
    for i, paint in enumerate(('Orange', 'Teal', 'Yellow', 'Red')):
        m.lathe(paint, (1.6 + i * .2, .5, -3.4), [(.05, 0), (.06, .16), (.03, .2), (.03, .24)], 8)
    pot(m, -4.6, -3.6, seed=1)
    pot(m, 4.6, -3.6, seed=2)
    cooler(m, 4.2, 3.2, -2.3)
    m.save()


# ---------------------------------------------------------------- 2. Lavage

def wash():
    m = make('lavage', .5)
    yard(m)
    for i in range(6):
        m.block('DarkGrey', 0, .058, -3.4 + i * .28, 7.6, .008, .06)
    # Un auvent de tôle sur poteaux ; dessous, deux places. Le local est à droite.
    for x in (-4.8, -1.3, 2.):
        for z in (-3.2, 3.6):
            post(m, 'Blue', x, z, 3.5 if z > 0 else 3.2, .16)
    m.beam('Blue', (-4.9, 3.25, -3.2), (2.1, 3.25, -3.2), .14, .2)
    m.beam('Blue', (-4.9, 3.55, 3.6), (2.1, 3.55, 3.6), .14, .2)
    sheets(m, -5, 2.2, (3.75, 3.9), (3.38, -3.6), 3)
    m.block('White', -1.4, 0, 3.85, 7.1, 1.6, .16)
    m.block('SkyBlue', -1.4, 1.2, 3.74, 7.1, .3, .06)
    sign(m, 'Blue', 'White', 'BRILLE QUAND MÊME', 'Même sale, elle repart fière', 3.45, -3.6, 7., 1.1, -1.4, 'Yellow')
    m.block('White', 3.6, 0, 1.2, 2.7, 3., 5.4, .03)
    m.block('Blue', 3.6, 0, 1.2, 2.74, .7, 5.44, .02)
    m.block('Tin', 3.6, 3., 1.2, 3., .12, 5.7)
    window(m, 3.9, 1.1, -1.5, 1.3, 1.1, 'Blue', True)
    m.text('Blue', 'CAISSE', 3.9, 2.55, -1.54, .26, width=1.4)
    tank(m, 3.6, 3.1, 2.4)
    # Seaux, savon, jets et raclettes.
    for x, z, paint in ((-4.3, -2.6, 'Red'), (-3.9, -2.9, 'Yellow'), (1.6, -2.7, 'Blue')):
        m.lathe(paint, (x, .06, z), [(.14, 0), (.19, .34), (.21, .36), (.17, .34), (.12, .3)], 14)
        m.blob('White', (x, .4, z), .17, .4, .3, 4, 1)
    for x in (-3.05, .35):
        m.lathe('Yellow', (x, 1.1, 3.62), [(.34, 0), (.36, .04), (.36, .14), (.34, .18), (.16, .18)], 18, 'z')
        m.beam('Yellow', (x + .3, 1., 3.5), (x + .45, .1, 3.), .05, .05)
        m.block('Orange', x + 1.1, .06, 3.1, .5, .7, .45, .05, 2)
        m.block('Black', x + 1.1, .7, 3.1, .3, .14, .3, .03)
    for i in range(6):
        m.box(('Orange', 'SkyBlue', 'White')[i % 3], (2.05, 2.1 - i % 2 * .03, -2.6 + i * .62), (.03, .55, .42), .01)
    m.beam('Black', (2.05, 2.4, -3.1), (2.05, 2.4, 3.5), .02, .02)
    m.save()


# ---------------------------------------------------------------- 3. Maquis

def eatery():
    m = make('maquis', .4)
    yard(m, 'Stone')
    m.block('DarkGreen', 0, 0, 2.6, WIDE, 3.2, 2.8, .03)
    m.block('Yellow', 0, 0, 1.18, WIDE, .9, .06)
    sheets(m, -5, 5, (3.75, 4.), (3.2, .9), 1)
    # Comptoir ouvert, bouteilles et marmites derrière.
    m.block('Void', -1.6, 1.05, 1.2, 5.4, 1.6, .06)
    m.block('Wood', -1.6, .95, .95, 5.7, .1, .7, .02)
    for i in range(16):
        m.lathe(('DarkGreen', 'Rust', 'Orange', 'Red')[i % 4], (-4. + i * .32, 1.75, 1.1), [(.055, 0), (.055, .2), (.02, .28), (.02, .36)], 8)
    m.block('Bark', -1.6, 1.7, 1.1, 5.3, .05, .25)
    for x in (-3.6, -2.5, .4):
        m.lathe('Tin', (x, 1.05, .9), [(.2, 0), (.27, .1), (.27, .26), (.29, .28), (.2, .33), (.04, .38)], 16)
    m.block('Black', 2.9, .9, 1.16, 2.2, 1.6, .06)
    m.text('White', 'MENU DU JOUR', 2.9, 2.25, 1.11, .2, width=2)
    for i, dish_name in enumerate(('Garba piment', 'Poisson braisé', 'Kedjenou', 'Crédit : demain')):
        m.text('Yellow' if i == 3 else 'White', dish_name, 2.9, 1.92 - i * .26, 1.11, .16, width=1.9)
    # Terrasse sous une paillote, guirlande allumée.
    for x in (-4.7, 0, 4.7):
        post(m, 'Bark', x, -3.6, 3.1, .15)
    m.beam('Bark', (-4.9, 3.1, -3.6), (4.9, 3.1, -3.6), .14, .16)
    for i in range(20):
        m.beam('Straw', (-4.8 + i * .505, 3.35, 1.), (-4.8 + i * .505, 3.12, -3.95), .54, .13)
    for i in range(15):
        x = -4.6 + i * .657
        m.lathe('Bulb', (x, 2.72 + .12 * abs(math.sin(i * 1.05)), -3.72), [(.02, .1), (.06, .05), (.01, 0)], 8)
    sign(m, 'DarkRed', 'Yellow', 'TANTIE FAIT CRÉDIT', 'Mange aujourd’hui, on parle demain', 3.3, -4., 8.4, 1.1)
    for x, z, paint in ((-3.1, -1.9, 'Red'), (.1, -2.2, 'Teal'), (3.2, -1.8, 'Orange')):
        m.lathe(paint, (x, .06, z), [(.3, 0), (.05, .06), (.05, .68), (.62, .7), (.62, .75)], 18)
        m.lathe('White', (x + .1, .81, z), [(.18, 0), (.22, .03), (.1, .02)], 14)
        for a in range(3):
            t = math.radians(a * 120 + 30)
            chair(m, 'White' if a % 2 else paint, x + math.sin(t) * .95, z + math.cos(t) * .95, a * 120 + 30)
    m.save()


# ---------------------------------------------------------------- 4. Ferme

def hen(m, x, y, z, yaw, paint):
    with m.at(x, y, z, yaw):
        m.lathe(paint, (0, .1, 0), [(.04, 0), (.13, .05), (.17, .13), (.15, .21), (.08, .27), (.01, .29)], 12)
        m.lathe(paint, (0, .3, -.13), [(.07, 0), (.055, .12), (.06, .16), (.02, .23)], 10)
        m.box('Red', (0, .55, -.14), (.02, .07, .1), .008)
        m.box('Yellow', (0, .46, -.22), (.03, .03, .06), .005)
        m.box(paint, (0, .36, .17), (.05, .18, .1), .015, 1, (0, -25, 0))
        for s in (-1, 1):
            m.beam('Yellow', (s * .05, .12, 0), (s * .05, 0, -.02), .015, .015)


def farm():
    m = make('ferme', .5)
    yard(m, 'Ochre')
    r = random.Random(8)
    # Le poulailler : murets, grillage et grand toit à deux pentes avec son lanterneau.
    m.block('White', 0, 0, 3.8, WIDE, 2.6, .16)
    for s in (-1, 1):
        m.block('White', s * 4.9, 0, 1.6, .16, 1., 4.6)
        for i in range(4):
            post(m, 'Bark', s * 4.9, -.6 + i * 1.45, 2.7)
        for i in range(6):
            m.beam('Tin', (s * 4.9, 1.1 + i * .25, -.6), (s * 4.9, 1.1 + i * .25, 3.8), .012, .012)
    for s in (-1, 1):
        m.block('White', s * 3.05, 0, -.7, 3.8, 1., .16)
        for i in range(12):
            m.beam('Tin', (s * (1.3 + i * .32), 1., -.7), (s * (1.3 + i * .32), 2.5, -.7), .012, .012)
        for i in range(5):
            m.beam('Tin', (s * 1.2, 1.2 + i * .28, -.7), (s * 4.9, 1.2 + i * .28, -.7), .012, .012)
        post(m, 'Bark', s * 1.15, -.7, 2.6)
    m.beam('Bark', (-5, 2.6, -.7), (5, 2.6, -.7), .12, .14)
    sheets(m, -5, 5, (3.9, 1.6), (2.6, -1.1), 2)
    sheets(m, -5, 5, (3.9, 1.6), (2.6, 4.), 5)
    m.block('Rust', 0, 3.95, 1.6, 9.6, .3, .7)
    m.block('Void', 0, 0, 3.6, 9.4, 2.4, .1)
    for k in range(3):
        m.beam('Wood', (-4.6, .7 + k * .45, 2.9 - k * .3), (4.6, .7 + k * .45, 2.9 - k * .3), .07, .07)
        for i in range(7):
            hen(m, -4.1 + i * 1.35 + r.uniform(-.2, .2), .73 + k * .45, 2.9 - k * .3, r.uniform(-40, 40), r.choice(('White', 'Rust', 'White')))
    sign(m, 'Red', 'White', 'COCORICO CASH', 'Frais du matin, vendu avant midi', 2.75, -1.25, 6.4, 1.15, second='Yellow')
    # La cour devant : poules, mangeoire, sacs et plateaux d'œufs.
    for i in range(9):
        hen(m, r.uniform(-4.3, 2.2), .06, r.uniform(-3.6, -1.5), r.uniform(0, 360), r.choice(('White', 'Rust', 'DarkWood')))
    m.block('Red', -1.4, .1, -2.6, 1.8, .12, .22, .03)
    m.block('Attieke', -1.4, .2, -2.6, 1.7, .03, .14)
    m.block('Wood', 3.6, 0, -2.8, 1.9, .75, .8, .02)
    for i in range(3):
        for k in range(4):
            m.block('Cloth', 3. + i * .6, .75 + k * .07, -2.8, .5, .05, .5, .01)
        for a in range(3):
            for b in range(3):
                m.lathe('Cream', (2.86 + i * .6 + a * .14, 1.02, -2.94 + b * .14), [(.03, 0), (.05, .04), (.035, .09), (.005, .11)], 8)
    for k in range(4):
        m.block('Beige', 4.2 - k % 2 * .1, .06 + k * .2, -1.6, .95, .2, .6, .07, 2)
    m.save()


# ---------------------------------------------------------------- 5. Mode

def fashion():
    m = make('mode', .12)
    yard(m, 'Stone')
    hall(m, 'Cream', 4.2, -2.4)
    # Bandeau de pagne : losanges et ronds, motif inventé.
    m.block('Navy', 0, 2.95, -2.56, 9.7, 1.25, .16, .03)
    for i in range(20):
        x = -4.6 + i * .484
        paint = ('Orange', 'Yellow', 'Teal')[i % 3]
        for y in (3.03, 4.12):
            m.front(paint, [(x - .17, y), (x, y + .09), (x + .17, y), (x, y - .09)], -2.68, -2.64)
    m.text('Yellow', 'WAX ATTITUDE', 0, 3.68, -2.65, .5, width=7.6)
    m.text('White', 'Le pagne parle, toi tu passes', 0, 3.3, -2.65, .2, width=7)
    outfits = ((('Orange', 'Orange', True), ('Teal', 'Navy', False), ('Yellow', 'Purple', True)), (('Red', 'Red', True), ('White', 'Ochre', False), ('Green', 'Yellow', True)))
    for s, looks in zip((-1, 1), outfits):
        m.block('White', s * 2.95, .1, -2.42, 3.5, 2.75, .06)
        m.block('Lamp', s * 2.95, 2.75, -2.6, 3.3, .05, .1)
        m.block('Orange', s * 2.95, .06, -2.8, 3.6, .28, .8, .03)
        for k in range(8):
            m.block(('Red', 'Yellow', 'Teal', 'Navy')[k % 4], s * 2.95 - 1.5 + k * .43, 2.05, -2.47, .36, .7, .04, .01)
        with m.at(0, .34, 0):
            for i, (top, bottom, skirt) in enumerate(looks):
                mannequin(m, s * 2.95 - 1.1 + i * 1.1, -2.85, top, bottom, skirt, (i - 1) * 14)
        for e in (-1.78, 1.78):
            m.block('Navy', s * 2.95 + e, 0, -2.6, .12, 2.95, .4, .02)
    m.block('Void', 0, .06, -2.42, 1.9, 2.8, .06)
    m.block('LightGlass', -.62, .06, -2.5, .6, 2.6, .05)
    m.block('LightGlass', .62, .06, -2.5, .6, 2.6, .05)
    m.block('DarkRed', 0, .06, -3.2, 1.4, .02, 1.5)
    # Rouleaux de tissu en vrac dehors.
    for i, paint in enumerate(('Red', 'Teal', 'Yellow', 'Purple', 'Orange', 'Green', 'Blue')):
        m.lathe(paint, (-4.55 + i % 4 * .22, .06, -3.6 + i // 4 * .22), [(.09, 0), (.09, 1.1 + i % 3 * .15)], 12)
    pot(m, 4.5, -3.55, .3, 5)
    m.save()


# ---------------------------------------------------------------- 6. Boulangerie

def loaf(m, x, y, z, long=.6, r=.055, yaw=0.):
    with m.at(x, y, z, yaw):
        m.lathe('Ochre', (0, r, 0), [(.01, -long / 2), (r, -long / 2 + .07), (r, long / 2 - .07), (.01, long / 2)], 10, 'x')
        for k in range(3):
            m.box('Attieke', ((k - 1) * long * .22, r * 1.95, 0), (.09, .012, .02), 0, 1, (35, 0, 0))


def bakery():
    m = make('boulangerie', .2)
    yard(m, 'Stone')
    hall(m, 'Beige', 3.9, -2.)
    m.block('Brick', 0, .06, -2.05, 9.9, .8, .1)
    sign(m, 'DarkWood', 'Attieke', 'AU PAIN LEVÉ TÔT', 'Le pain est chaud, toi non', 2.95, -2.16, 9.4, 1.1)
    for s in (-1, 1):
        m.block('Cream', s * 2.9, .85, -2.02, 3.4, 1.9, .07)
        for e in (-1.74, 1.74):
            m.block('DarkWood', s * 2.9 + e, .8, -2.12, .12, 2., .2)
        for k in range(3):
            y = .92 + k * .58
            m.block('Wood', s * 2.9, y - .04, -2.2, 3.4, .05, .4)
            for i in range(5):
                x = s * 2.9 - 1.35 + i * .67
                if (i + k) % 3 == 2:
                    for a in range(3):
                        m.lathe('Rust' if s > 0 else 'Ochre', (x - .18 + a * .18, y, -2.25), [(.05, 0), (.085, .04), (.06, .1), (.01, .12)], 9)
                else:
                    loaf(m, x, y, -2.16)
                    loaf(m, x + .02, y, -2.3)
                    loaf(m, x, y + .1, -2.23)
        m.block('Lamp', s * 2.9, 2.68, -2.12, 3.2, .04, .08)
        awning(m, s * 2.9, 2.98, -2.2, 3.7, 1.2, 'DarkRed', 'Cream')
    door(m, 0, .06, -2.08, 1.4, 2.6, 'DarkWood', 'Cream')
    # La cheminée du four, le vélo de livraison remplacé par des sacs de farine et un panier.
    m.block('Brick', 3.4, 3.9, 2.2, 1., 2., 1., .02)
    m.block('DarkGrey', 3.4, 5.9, 2.2, 1.2, .14, 1.2, .02)
    for k in range(5):
        with m.at(-4.2 + k % 2 * .08, .06 + k // 2 * .24, -3.1 + k % 2 * .62, k * 7):
            m.block('White', 0, 0, 0, .9, .24, .55, .09, 2)
    m.lathe('Bamboo', (4.1, .06, -3.1), [(.28, 0), (.36, .55), (.38, .57), (.3, .5)], 14)
    for i in range(7):
        a = i * .9
        m.beam('Ochre', (4.1 + math.cos(a) * .15, .3, -3.1 + math.sin(a) * .15), (4.1 + math.cos(a) * .26, .95, -3.1 + math.sin(a) * .26), .09, .09, .03)
    m.block('Black', 1.9, .06, -3.5, .7, .95, .08, .02)
    m.text('White', 'CHAUD', 1.9, .75, -3.55, .17, width=.6)
    m.text('Yellow', '6 H 10', 1.9, .45, -3.55, .17, width=.6)
    m.save()


# ---------------------------------------------------------------- 7. Gbakas

def depot():
    m = make('gbakas', .6)
    yard(m)
    # Un grand portique devant, deux places à ciel ouvert, l'atelier au fond à droite.
    for x in (-4.8, 4.8):
        m.block('Yellow', x, 0, -3.8, .3, 4., .3, .03)
        for i in range(4):
            m.block('Black', x, .15 + i * .5, -3.8, .32, .22, .32)
    sign(m, 'Navy', 'Yellow', 'TRANS-SECOUSSE', 'Tu montes à deux, tu descends à quatre', 3.6, -3.8, 9.9, 1.2)
    m.block('Teal', 0, 0, 3.85, WIDE, 2.2, .16)
    for i in range(11):
        m.text('White', '›', -4.5 + i * .9, 1.1, 3.75, .5)
    m.block('White', 3.7, 0, 1.6, 2.4, 3., 4.3, .03)
    m.block('Teal', 3.7, 0, 1.6, 2.44, .8, 4.34, .02)
    sheets(m, 2.3, 5., (3.35, 3.9), (3.05, -1.), 4)
    shutter(m, 3.7, .06, -.58, 1.7, 2.3, 'Orange')
    m.text('Navy', 'ATELIER', 3.7, 2.65, -.6, .26, width=2)
    # Pneus, bidons, bancs d'attente.
    for x, z, n in ((2.9, -1.4, 4), (4.4, -1.5, 3)):
        for k in range(n):
            m.lathe('Tire', (x + k % 2 * .05, .08 + k * .2, z), [(.2, 0), (.36, .01), (.38, .1), (.36, .19), (.2, .2)], 18)
    for i, paint in enumerate(('Blue', 'Red', 'Rust')):
        m.lathe(paint, (3.1 + i * .62, .06, -2.6), [(.27, 0), (.28, .28), (.27, .3), (.28, .58), (.27, .85), (.24, .85)], 16)
    for x in (2.8, 4.3):
        m.block('Black', x, 0, -3.3, .08, .42, .3)
    m.block('Wood', 3.55, .42, -3.3, 1.9, .06, .36, .01)
    m.save()


# ---------------------------------------------------------------- 8. Événementiel

def party():
    m = make('evenement', .15)
    yard(m, 'Stone')
    m.block('Navy', 0, 0, 2.9, WIDE, 4.6, 2.2, .03)
    # Arc de ballons devant la scène.
    sign(m, 'Black', 'Yellow', 'ON COMMENCE À 20 H', 'Donc viens à 22 h', 4.35, 1.6, 9.6, 1.25, second='Pink')
    for i in range(22):
        x = -4.6 + i * .438
        for y in (4.4, 5.54):
            m.lathe('Bulb', (x, y, 1.48), [(.05, -.05), (.06, 0), (.01, .05)], 8, 'z')
    m.block('DarkWood', 0, .06, .3, 8.6, .75, 2.6, .03)
    m.block('DarkRed', 0, .8, .3, 8.4, .02, 2.4)
    for k in range(16):
        x = -4.1 + k * .547
        if abs(x) < 1.6:
            continue
        m.lathe('Purple', (x, .82, 1.65 - k % 2 * .08), [(.24, 0), (.2, 3.3)], 8)
    m.block('White', 0, 1.4, 1.72, 3., 2.2, .1, .02)
    m.text('Purple', 'CE SOIR', 0, 3.05, 1.65, .38, width=2.6)
    m.text('Navy', 'L’artiste est en route', 0, 2.45, 1.65, .24, width=2.7)
    m.text('DarkRed', 'depuis hier', 0, 2., 1.65, .2, width=2.6)
    for s in (-1, 1):
        for k in range(3):
            m.block('Black', s * 3.7, .82 + k * .78, .1, .95, .74, .7, .03)
            for u in (-.22, .22):
                m.lathe('Grey', (s * 3.7 + u, 1.19 + k * .78, -.27), [(.19, 0), (.19, -.02), (.05, .04)], 14, 'z')
        for k in range(26):
            a = math.pi * .5 * k / 25
            m.lathe(('Yellow', 'White', 'Pink', 'Orange')[k % 4], (s * math.cos(a) * 4.5, .3 + math.sin(a) * 3.6, -1.35 + k % 2 * .16), [(.01, -.2), (.15, -.08), (.19, .04), (.13, .16), (.01, .21)], 10)
    m.lathe('Tin', (.9, .82, -.3), [(.18, 0), (.03, .03), (.015, 1.35)], 10)
    m.beam('Black', (.9, 2.15, -.3), (.9, 2.28, -.48), .07, .07, .02)
    # Rangées de chaises habillées et tapis rouge.
    m.block('Red', 0, .06, -2.5, 1.2, .015, 3.)
    for row in range(2):
        for i in range(3):
            for s in (-1, 1):
                x, z = s * (1.3 + i * 1.05), -2.3 - row * 1.1
                m.block('White', x, .06, z, .46, .48, .46, .04)
                m.block('White', x, .5, z - .2, .46, .5, .07, .03)
                m.block('Yellow', x, .62, z - .24, .48, .12, .03)
    m.save()


# ---------------------------------------------------------------- 9. Applications

def startup():
    m = make('applications', .08)
    yard(m, 'Concrete')
    hall(m, 'White', 6.4, -2., trim='DarkGrey')
    # Deux niveaux vitrés, cadre coloré, et l'escalier du chargement au-dessus de la porte.
    for level in range(2):
        for i in range(6):
            x = -4.1 + i * 1.64
            if level == 0 and i in (2, 3):
                continue
            m.block('Glass' if (i + level) % 3 else 'LightGlass', x, .5 + level * 3., -2.06, 1.5, 2.3, .1)
            m.block('DarkGrey', x + .8, .45 + level * 3., -2.14, .08, 2.4, .16)
    m.block('Teal', 0, 2.95, -2.2, WIDE, .5, .4, .03)
    m.block('Void', 0, .06, -2.06, 2.8, 2.6, .1)
    for s in (-1, 1):
        m.block('LightGlass', s * .72, .06, -2.14, 1.3, 2.5, .05)
        m.box('Tin', (s * .14, 1.2, -2.2), (.04, .6, .05))
    sign(m, 'DarkGrey', 'White', 'ÇA CHARGE ENCORE', 'Version 2, bientôt corrigée', 6.35, -2.12, 8.4, 1.25, second='Mint')
    m.lathe('DarkGrey', (0, 4.55, -2.3), [(.95, 0), (.95, -.1), (.9, -.12)], 32, 'z')
    for i in range(12):
        a = 2 * math.pi * i / 12
        m.box('Teal' if i < 8 else 'Grey', (math.sin(a) * .62, 4.55 + math.cos(a) * .62, -2.44), (.13, .26, .05), .02, 1, (0, 0, -math.degrees(a)))
    m.block('White', 0, 2.62, -2.85, 3.4, .14, 1.5, .03)
    for s in (-1, 1):
        m.block('Lamp', s * .9, 2.6, -2.9, .5, .03, .5)
        pot(m, s * 2.1, -3.2, .3, 6 + s)
    # Des serveurs qui chauffent sur le toit, des paraboles et un banc.
    for x in (-3.2, -1.9, 2.6):
        m.block('Grey', x, 6.5, 2., 1., 1.1, .9, .04)
        for k in range(4):
            m.block('DarkGrey', x, 6.62 + k * .22, 1.53, .8, .08, .03)
    dish(m, 4., 6.5, 1.4)
    dish(m, .4, 6.5, 2.6, -30)
    m.block('Wood', 3.7, .4, -3.3, 1.9, .08, .45, .02)
    for x in (3., 4.4):
        m.block('DarkGrey', x, .06, -3.3, .1, .36, .4)
    m.block('Orange', -3.8, .06, -3.3, 1., .5, 1., .2, 3)
    m.save()


# ---------------------------------------------------------------- 10. Bâtiment

def builder():
    m = make('batiment', .55)
    yard(m, 'Ochre')
    # Une maison en chantier : poteaux, dalle, agglos à mi-hauteur, étais et fers en attente.
    for x in (-4.6, -1.6, 1.4):
        for z in (0, 3.6):
            m.block('Concrete', x, 0, z, .3, 3., .3, .01)
            for a, b in ((-.08, -.08), (.08, -.08), (-.08, .08), (.08, .08)):
                m.block('Rust', x + a, 3.2, z + b, .025, .8, .025)
    m.block('Concrete', -1.6, 3., 1.8, 6.6, .24, 4.2, .02)
    for row in range(9):
        for i in range(13 - row % 2):
            x = -4.35 + i * .455 + row % 2 * .22
            # Le mur monte vers la droite, en escalier ; l'ouverture de la porte reste libre.
            if row > (2 if x < -3 else 3 + (x + 2.2) * 1.3) or -3.7 < x < -2.2:
                continue
            m.block('Grey' if (i + row) % 4 else 'Concrete', x, row * .22, 0, .44, .21, .2, .008)
    m.block('Concrete', -1.6, 0, 3.7, 6.2, 3., .2)
    for x in (-3.6, -.6, .5):
        m.block('Red', x, 0, 1.2, .06, 3., .06)
        m.block('Yellow', x, 0, 1.2, .3, .03, .3)
    with m.at(-1.6, 3.24, 1.8):
        for x in (-1.6, 1.4):
            m.block('Brick', x, 0, .8, 1.1, .5, .7, .02)
    # Le bureau de chantier.
    m.block('Yellow', 3.6, .2, 1.8, 2.5, 2.6, 4., .04)
    for i in range(8):
        m.block('Ochre', 2.33, .3, .1 + i * .48, .05, 2.4, .1)
    m.block('DarkGrey', 3.6, 2.8, 1.8, 2.7, .1, 4.2)
    window(m, 4.15, 1.2, -.22, .9, .9, 'White', True)
    door(m, 3., .2, -.22, .85, 2.1, 'White', 'DarkGrey')
    cooler(m, 4.2, 2.2, -.24)
    # Panneau sur le portique du chantier.
    for x in (-4.7, 4.7):
        m.block('DarkGrey', x, 0, -3.7, .16, 4.5, .16)
    sign(m, 'DeepOrange', 'White', 'BÉTON ARMÉ DE PATIENCE', 'Livré en juin. On n’a pas dit quel juin.', 3.4, -3.75, 9.7, 1.2, second='Black')
    for i in range(8):
        s = -1 if i < 4 else 1
        m.block('Red' if i % 2 else 'White', s * (2.05 + i % 4 * .72), .06, -3.75, .72, 1., .05)
    # Sable, sacs de ciment, bétonnière, brouette.
    m.blob('Attieke', (-3.4, .05, -2.1), 1.1, .5, .15, 4)
    for k in range(9):
        m.block('Cloth', .6 + k % 3 * .02, .06 + k // 3 * .2, -2.7 + k % 3 * .5, .85, .2, .47, .06, 2)
    with m.at(3.3, 0, -2.1, -25):
        for s in (-1, 1):
            m.beam('Orange', (s * .4, 0, -.4), (s * .3, .95, 0), .07, .07)
            m.beam('Orange', (s * .4, 0, .4), (s * .3, .95, 0), .07, .07)
        m.lathe('Orange', (0, .95, .35), [(.18, 0), (.5, -.25), (.52, -.6), (.3, -.95), (.24, -.96)], 18, 'z')
        m.lathe('Void', (0, .95, -.6), [(.23, 0), (.2, -.015)], 16, 'z')
    m.box('Green', (-1.2, .55, -2.6), (.65, .3, .9), .08, 2, (20, 8, 0))
    m.wheel(-1.35, .2, -3.05, .2, .1)
    for s in (-1, 1):
        m.beam('DarkGrey', (-1.2 + s * .28, .45, -2.9), (-1. + s * .34, .75, -1.6), .05, .05)
        m.beam('DarkGrey', (-1.12 + s * .3, .5, -2.3), (-1.12 + s * .3, .06, -2.2), .05, .05)
    m.save()


MODELS = {'commerce_' + name: build for name, build in {
    'coiffure': salon, 'lavage': wash, 'maquis': eatery, 'ferme': farm, 'mode': fashion, 'boulangerie': bakery,
    'gbakas': depot, 'evenement': party, 'applications': startup, 'batiment': builder}.items()}
