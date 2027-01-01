"""Les ingrédients ajoutés le 1er janvier 2027, modelés ici puis photographiés pour les menus des magasins et d'UriEx.

Usage : python3 ingredients.py <dossier de sortie des .glb>. Les images article_*.png en sont tirées (Resources/Objets, 256 points, fond transparent).
Sans marque : rien d'écrit sur les paquets.
"""
import math
import random
import sys

from materiel import COLORS, Model

COLORS.update(oignon=(.62, .26, .12), oignon_rouge=(.42, .07, .16), tomate=(.72, .06, .03), vert_clair=(.32, .52, .12), chou_coeur=(.52, .66, .28), aubergine_blanche=(.84, .80, .58), manioc=(.26, .15, .09), chair=(.88, .84, .74),
              viande=(.46, .05, .05), gras=(.86, .74, .66), fume=(.20, .10, .05), fume_clair=(.46, .25, .10), palme=(.62, .10, .02), palme_noire=(.10, .04, .04), cube=(.76, .46, .08), papier_rouge=(.62, .06, .05), papier_bleu=(.08, .22, .50),
              kraft=(.58, .42, .26), lait=(.90, .90, .88), sucre=(.64, .38, .16), mie=(.84, .62, .32), croute=(.46, .22, .08), cristal=(.90, .91, .92), cuvette=(.12, .38, .62))


def ball(m, color, x, y, z, r, high=1., sides=12, rings=5):
    """Une boule posée au point donné, plus ou moins haute."""
    cuts = [math.pi * (i / rings - .5) for i in range(rings + 1)]
    for a, b in zip(cuts, cuts[1:]):
        lo, hi = max(.0005, r * math.cos(a)), r * math.cos(b)
        m.tube(color, [x, y + r * high * math.sin(a), z], [x, y + r * high * math.sin(b), z], lo, max(.0005, hi), sides)


def bowl(m, color='cuvette', r=.2):
    m.tube(color, [0, 0, 0], [0, .07, 0], r * .62, r, 20)
    m.tube('noir', [0, .0695, 0], [0, .0705, 0], r * .93, r * .93, 20)


def heap(seed, count, r, draw):
    """Un tas en pyramide, toujours le même."""
    rnd = random.Random(seed)
    spots = [(0, 0)] + [(r * math.cos(2 * math.pi * k / 6), r * math.sin(2 * math.pi * k / 6)) for k in range(6)]
    for i, (x, z) in enumerate(spots[:count]):
        draw(x, z, 0, rnd)
    for k in range(3):
        draw(.55 * r * math.cos(2 * math.pi * k / 3 + .5), .55 * r * math.sin(2 * math.pi * k / 3 + .5), 1, rnd)


def onions(m):
    def one(x, z, level, rnd):
        y = .055 + level * .085
        ball(m, rnd.choice(('oignon', 'oignon', 'oignon_rouge')), x, y, z, .056, .88)
        m.tube('gaufre' if 'gaufre' in COLORS else 'bois_clair', [x, y + .04, z], [x + .008, y + .085, z], .012, .002, 6)
    heap(3, 7, .112, one)


def tomatoes(m):
    def one(x, z, level, rnd):
        y = .05 + level * .078
        ball(m, 'tomate', x, y, z, .056, .84)
        for k in range(5):
            a = 2 * math.pi * k / 5
            m.box('vert_clair', x + .014 * math.cos(a), y + .044, z + .014 * math.sin(a), .024, .005, .008, .001, -math.degrees(a))
    heap(5, 7, .112, one)


def eggplants(m):
    bowl(m)

    def one(x, z, level, rnd):
        y = .09 + level * .055
        ball(m, rnd.choice(('aubergine_blanche', 'aubergine_blanche', 'vert_clair')), x, y, z, .042, 1.15, 10)
        m.tube('vert', [x, y + .042, z], [x + .01, y + .07, z], .014, .005, 6)
    heap(8, 7, .095, one)


def cabbage(m):
    ball(m, 'chou_coeur', 0, .13, 0, .125, .95, 14, 6)
    for k in range(7):
        a = 2 * math.pi * k / 7
        for (r0, y0), (r1, y1) in (((.05, .02), (.135, .07)), ((.135, .07), (.15, .16))):
            c, s, t = math.cos(a), math.sin(a), .36
            p = [[r * math.cos(a + w), y, r * math.sin(a + w)] for r, y, w in ((r0, y0, -t), (r1, y1, -t), (r1, y1, t), (r0, y0, t))]
            m.face('vert_clair', *p)
            m.face('vert_clair', *p[::-1])


def cassava(m):
    for x, z, turn, y in ((-.06, 0, .25, .045), (.055, .03, -.2, .045), (0, -.03, 1.1, .12)):
        d = (.17 * math.cos(turn), .17 * math.sin(turn))
        a, b = [x - d[0], y, z - d[1]], [x + d[0], y, z + d[1]]
        mid = [x + d[0] * .1, y + .006, z + d[1] * .1]
        m.tube('manioc', a, mid, .024, .045, 10)
        m.tube('manioc', mid, b, .045, .03, 10)
        m.tube('chair', b, [b[0] + d[0] * .02, b[1], b[2] + d[1] * .02], .026, .025, 10)


def mutton(m):
    m.box('lait', 0, 0, 0, .44, .018, .28, .006)
    for x, z, r in ((-.1, .0, .085), (.05, .03, .075), (.12, -.05, .06)):
        ball(m, 'viande', x, .055, z, r, .55, 10)
        ball(m, 'gras', x + .01, .078, z - .012, r * .5, .45, 8)
    for z in (-.02, .05):
        m.tube('chair', [.1, .08, z], [.22, .12, z + .02], .011, .009, 8)
        ball(m, 'chair', .224, .122, z + .02, .016, 1., 8, 4)


def smoked_fish(m):
    m.tube('kraft', [0, 0, 0], [0, .012, 0], .22, .22, 20)
    for k, (z, turn) in enumerate(((-.07, .08), (.0, -.05), (.07, .1))):
        def at(t, y=.045): return [t * math.cos(turn), y, z + t * math.sin(turn)]
        m.tube('fume_clair' if k == 1 else 'fume', at(-.17), at(-.05), .012, .037, 10)
        m.tube('fume_clair' if k == 1 else 'fume', at(-.05), at(.13), .037, .014, 10)
        m.tube('fume', at(.13), at(.19), .008, .034, 4)
        ball(m, 'lait', -.145 * math.cos(turn), .055, z - .145 * math.sin(turn) - .013, .006, 1., 6, 3)


def palm_nuts(m):
    bowl(m, 'bois_clair')
    rnd = random.Random(4)
    for i in range(44):
        a, r = rnd.random() * 6.3, .155 * math.sqrt(rnd.random())
        y = .075 + .07 * (1 - r / .155) * rnd.random() + .012
        ball(m, 'palme' if i % 4 else 'palme_noire', r * math.cos(a), y, r * math.sin(a), .024, 1.25, 7, 4)


def stock_cubes(m):
    for i, (x, z, y) in enumerate(((-.07, -.03, 0), (.02, -.04, 0), (.1, .0, 0), (-.03, .05, 0), (.06, .07, 0), (-.02, -.01, .062), (.05, .01, .062))):
        m.box('papier_rouge' if i % 2 else 'cube', x, y, z, .075, .06, .075, .008, i * 23)
    m.box('cube', -.13, 0, .08, .05, .04, .05, .004, 30)


def packet(body, band, high=.3, wide=.2, top=None):
    def draw(m):
        m.box(body, 0, 0, 0, wide, high, wide * .6, .018)
        m.box(band, 0, high * .28, 0, wide * 1.012, high * .34, wide * .612, .018)
        m.box(top or body, 0, high - .004, 0, wide * .92, .028, wide * .22, .008)
    return draw


def salt(m):
    packet('lait', 'papier_bleu', .22, .16)(m)
    rnd = random.Random(2)
    m.tube('cristal', [.16, 0, -.05], [.16, .045, -.05], .07, .008, 12)
    for _ in range(14):
        m.box('cristal', .16 + rnd.uniform(-.09, .09), 0, -.05 + rnd.uniform(-.08, .08), .008, .008, .008, .001, rnd.random() * 90)


def milk(m):
    m.box('lait', 0, 0, 0, .15, .25, .15, .006)
    m.box('papier_bleu', 0, .0, 0, .152, .09, .152, .006)
    for s in (-1, 1):
        m.face('lait', *([[-.075, .25, s * .075], [.075, .25, s * .075], [.075, .32, 0], [-.075, .32, 0]][::s]))
        m.face('lait', *([[s * .074, .25, -.075], [s * .074, .25, .075], [s * .074, .32, 0]][::-s]))
    m.box('lait', 0, .315, 0, .15, .03, .012, .003)
    m.tube('papier_bleu', [0, .285, -.04], [0, .31, -.065], .02, .02, 12)


def sugar(m):
    packet('kraft', 'lait', .24, .2)(m)
    rnd = random.Random(6)
    for x, z, y in ((.15, -.08, 0), (.2, -.03, 0), (.16, .0, 0), (.175, -.045, .036), (.11, -.11, 0)):
        m.box('sucre', x, y, z, .038, .034, .038, .004, rnd.random() * 60)


def bread(m):
    for i in range(7):
        x = -.15 + i * .044
        m.box('croute', x, 0, 0, .04, .15, .17, .022)
        m.box('mie', x, .008, 0, .042, .132, .152, .02)
    m.box('croute', .175, 0, .0, .02, .14, .16, .006, 0)
    m.box('mie', .188, .008, 0, .012, .124, .144, .004)


KIT = dict(article_oignon=onions, article_tomate_fraiche=tomatoes, article_aubergine=eggplants, article_chou=cabbage, article_manioc=cassava, article_mouton=mutton, article_poisson_fume=smoked_fish, article_graine_palme=palm_nuts,
           article_bouillon=stock_cubes, article_sel=salt, article_farine=packet('lait', 'papier_rouge', .3), article_lait=milk, article_sucre=sugar, article_pain_mie=bread)

if __name__ == '__main__':
    for name, draw in KIT.items():
        model = Model(name)
        draw(model)
        model.save(sys.argv[1])
