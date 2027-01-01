"""Les petits objets que l'on tient à la maison, et les poissons de l'aquarium, écrits en .glb sans Blender.

Usage : python3 objets.py <dossier Resources/Modeles>
Dimensions en mètres ; l'origine est la main qui tient, l'avant regarde +z (devant le personnage). Sans marque ni logo.
"""
import math
import sys

from materiel import COLORS, Model

COLORS.update(porcelaine=(.90, .89, .85), cafe=(.13, .06, .02), riz=(.88, .84, .70), sauce=(.62, .14, .03), vanille=(.90, .76, .48), fraise=(.80, .22, .28), gaufre=(.62, .36, .12),
              eau=(.25, .62, .78), papier=(.86, .85, .80), encre=(.16, .20, .34), corail=(.90, .24, .04), citron=(.92, .62, .05), azur=(.05, .28, .72), lumiere=(.98, .88, .55), bulle=(.72, .90, .95))


def plate(m):
    m.tube('porcelaine', [0, 0, 0], [0, .018, 0], .075, .125, 20)
    m.tube('riz', [-.025, .016, 0], [-.025, .055, 0], .058, .022, 14)
    m.tube('sauce', [.045, .016, .01], [.045, .036, .01], .045, .03, 12)
    for x, z in ((.02, -.05), (.06, .05)):
        m.box('feuille', x, .018, z, .03, .014, .02, .004)


def cup(m):
    m.tube('porcelaine', [0, -.045, .035], [0, .045, .035], .03, .04, 16)
    m.tube('cafe', [0, .036, .035], [0, .0465, .035], .034, sides=16)
    for a, b in (([0, .025, .0], [0, .02, -.022]), ([0, .02, -.022], [0, -.012, -.022]), ([0, -.012, -.022], [0, -.02, .004])):
        m.tube('porcelaine', a, b, .006, sides=8)


def cone(m):
    m.tube('gaufre', [0, -.06, .02], [0, .06, .02], .008, .032, 12)
    m.tube('vanille', [0, .055, .02], [0, .085, .02], .036, .036, 14)
    m.tube('fraise', [0, .085, .02], [0, .125, .02], .036, .012, 14)


def flakes(m):
    m.tube('azur', [0, -.05, .03], [0, .05, .03], .03, sides=14)
    m.tube('corail', [0, .05, .03], [0, .062, .03], .032, sides=14)
    m.box('papier', 0, -.02, -.002, .035, .04, .006, .001)


def crumbs(m):
    for i, (x, y, z) in enumerate(((0, 0, 0), (.018, .03, .01), (-.016, .05, -.006), (.008, -.035, -.012), (-.01, -.06, .012), (.02, -.02, -.014))):
        m.box(('corail', 'gaufre', 'citron')[i % 3], x, y, z, .007, .004, .007, .001)


def can(m):
    m.tube('vert', [0, -.17, .07], [0, -.01, .07], .085, .075, 16)
    m.tube('vert', [0, -.13, .14], [0, .0, .30], .018, .013, 10)
    m.tube('laiton' if 'laiton' in COLORS else 'jaune', [0, -.012, .285], [0, .016, .32], .016, .034, 12)
    for a, b in (([0, -.02, .0], [0, .04, .0]), ([0, .04, .0], [0, .05, .07]), ([0, .05, .07], [0, -.01, .13])):
        m.tube('vert', a, b, .009, sides=8)


def stream(m):
    for x, z in ((0, 0), (.014, .008), (-.014, .008), (.006, -.012), (-.007, -.01)):
        m.tube('eau', [x, 0, z], [x * 1.9, -.42, .05 + z * 1.9], .0035, .002, 6)


def comb(m):
    m.box('noir', 0, -.008, 0, .16, .016, .008, .002)
    for i in range(14):
        m.box('noir', -.072 + i * .011, -.036, 0, .004, .03, .004, .001)


def cloth(m):
    m.box('jaune', 0, -.006, .02, .15, .012, .12, .005, 12)
    m.box('citron', .01, -.016, .01, .12, .012, .14, .005, -18)


def iron(m):
    m.box('fer', 0, -.06, 0, .1, .014, .18, .006)
    m.tube('fer', [0, -.053, .09], [0, -.053, .135], .049, .004, 3)
    m.box('rouge', 0, -.046, -.005, .085, .035, .17, .012)
    m.box('noir', 0, .0, -.01, .024, .022, .13, .008)
    for z in (-.065, .045):
        m.box('noir', 0, -.014, z, .022, .03, .022, .005)


def pen(m):
    m.tube('azur', [0, 0, -.06], [0, 0, .05], .008, sides=10)
    m.tube('noir', [0, 0, .05], [0, 0, .068], .006, .002, 8)


def magazine(m):
    for side in (-1, 1):
        m.box('papier', side * .078, -.004, 0, .15, .01, .21, .002)
        m.box(('corail', 'azur')[side > 0], side * .078, .006, .045, .12, .002, .08, .0005)
        for i in range(4):
            m.box('encre', side * .078, .006, -.02 - i * .02, .12 - .02 * (i == 3), .0015, .006, .0004)
    m.box('corail', 0, -.012, 0, .312, .006, .214, .002)


def bulb(m):
    m.tube('fer', [0, -.055, 0], [0, -.02, 0], .014, sides=12)
    m.tube('lumiere', [0, -.02, 0], [0, .012, 0], .014, .032, 14)
    m.tube('lumiere', [0, .012, 0], [0, .045, 0], .032, .016, 14)


def fish(color, belly):
    """Un petit poisson : corps ovale et aplati, rayures, queue fourchue, nageoires et gros yeux."""
    def draw(m):
        sides = 12
        # (le long du corps, demi-épaisseur, demi-hauteur, couleur de la tranche qui suit)
        slices = ((.050, .0015, .002, color), (.044, .007, .011, color), (.030, .0115, .020, belly), (.020, .0130, .0245, color), (.004, .0130, .0265, belly), (-.008, .0115, .0250, color), (-.026, .0075, .0165, color), (-.042, .0030, .0070, color))

        def ring(z, w, h): return [[w * math.cos(2 * math.pi * k / sides), h * math.sin(2 * math.pi * k / sides), z] for k in range(sides)]
        for (z, w, h, tint), (z2, w2, h2, _) in zip(slices, slices[1:]):
            a, b = ring(z, w, h), ring(z2, w2, h2)
            for k in range(sides):
                n = (k + 1) % sides
                m.face(tint, a[k], a[n], b[n], b[k])
        m.face(color, *ring(*slices[0][:3]))
        m.face(color, *ring(*slices[-1][:3])[::-1])

        def fin(tint, *points):
            """Une nageoire plate, vue des deux côtés."""
            m.face(tint, *points)
            m.face(tint, *points[::-1])
        fin(color, [0, .005, -.038], [0, .027, -.072], [0, .006, -.060], [0, 0, -.040])
        fin(color, [0, 0, -.040], [0, -.006, -.060], [0, -.027, -.072], [0, -.005, -.038])
        fin(color, [0, .021, .018], [0, .038, -.004], [0, .032, -.022], [0, .017, -.022])
        fin(color, [0, -.022, .004], [0, -.034, -.012], [0, -.019, -.018])
        for x in (-1, 1):
            fin(color, [x * .012, -.004, .012], [x * .022, -.014, -.008], [x * .012, -.011, .000])
            m.tube('blanc', [x * .0085, .006, .034], [x * .0112, .006, .0345], .0052, sides=10)
            m.tube('noir', [x * .0108, .006, .0345], [x * .0120, .006, .0348], .0032, sides=10)
    return draw


def bubble(m):
    for low, high, r, end in ((-.008, -.004, .0035, .007), (-.004, .004, .007, .007), (.004, .008, .007, .0035)):
        m.tube('bulle', [0, low, 0], [0, high, 0], r, end, 8)


KIT = dict(objet_assiette=plate, objet_tasse=cup, objet_glace=cone, objet_flocons=flakes, objet_miettes=crumbs, objet_arrosoir=can, objet_filet_eau=stream, objet_peigne=comb, objet_chiffon=cloth,
           objet_fer=iron, objet_feutre=pen, objet_magazine=magazine, objet_ampoule=bulb, objet_bulle=bubble, objet_poisson_orange=fish('corail', 'blanc'), objet_poisson_jaune=fish('citron', 'noir'), objet_poisson_bleu=fish('azur', 'citron'))

if __name__ == '__main__':
    for name, draw in KIT.items():
        model = Model(name)
        draw(model)
        model.save(sys.argv[1])
