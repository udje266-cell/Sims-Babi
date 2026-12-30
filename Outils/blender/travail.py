"""Lieux de travail : l'hôpital et le tribunal vus de la rue, puis le mobilier de l'hôpital, de la mairie, du tribunal et de l'université.

Tout est dessiné ici. Aucun vrai bâtiment, logo ni emblème n'est copié ; services et usages : Docs/LIEUX_TRAVAIL.md.
"""
import random

from atelier import Model
from batiments import window
from reperes import doors


def chair(m, x, z, paint, yaw=0.):
    with m.at(x, 0, z, yaw):
        m.block(paint, 0, .43, -.02, .46, .045, .44, .02, 2)
        m.box(paint, (0, .70, .22), (.46, .42, .04), .015, 2, turn=(0, 8, 0))
        for s in (-1, 1):
            m.beam('Tin', (s * .19, .43, -.17), (s * .21, 0, -.2), .025, .025)
            m.beam('Tin', (s * .19, .43, .17), (s * .21, 0, .22), .025, .025)


def screen(m, x, y, z, w=.5, yaw=0.):
    with m.at(x, y, z, yaw):
        m.block('Black', 0, 0, 0, .22, .015, .16)
        m.block('Black', 0, 0, .02, .04, .16, .03)
        m.box('Black', (0, .16 + w * .3, 0), (w, w * .6, .035), .008)
        m.box('SkyBlue', (0, .16 + w * .3, .019), (w * .92, w * .52, .004))


def papers(m, x, y, z, count=4, seed=1):
    r = random.Random(seed)
    for i in range(count):
        m.box('White' if i % 3 else 'Cream', (x, y + .008 + i * .013, z), (.22, .010, .30), turn=(r.uniform(-9, 9), 0, 0))


# --- Vus de la rue ----------------------------------------------------------

def hospital():
    """Trois niveaux blancs à bandeau turquoise, auvent des urgences sur deux poteaux. Pas de croix rouge : c'est un emblème protégé."""
    m = Model('hopital', 2048, 35, .5)
    w, d, z = 19.4, 7.4, 1.1
    m.block('Stone', 0, 0, z, w + .4, .35, d + .3, .03)
    m.block('White', 0, .35, z, w, 9.2, d, .05)
    m.block('White', 0, 9.5, z, w + .3, .5, d + .3, .04)
    front = z - d / 2
    for floor in range(3):
        y = .35 + floor * 3.05
        m.block('Teal', 0, y + 2.72, front - .06, w + .08, .26, .14, .02)
        for i in range(8):
            x = -8.35 + i * 2.386
            if floor == 0 and 2 < i < 6:
                continue
            window(m, x, y + .95, front, 1.45, 1.35, 'Tin', False, False)
    # Cage d'escalier vitrée, un peu en avant.
    m.block('Teal', 7.6, .35, front - .25, 2.6, 10, .7, .04)
    for floor in range(3):
        m.block('Glass', 7.6, 1.0 + floor * 3.05, front - .62, 1.7, 2.2, .05)
    # L'entrée et son auvent.
    doors(m, 0, .35, front - .02, 4)
    m.block('White', -.2, 3.15, front - 1.0, 7.4, .38, 2.1, .05)
    m.block('Red', -.2, 3.08, front - 2.08, 7.4, .56, .06, .01)
    m.text('White', 'URGENCES', -.2, 3.36, front - 2.13, .36)
    for s in (-3.4, 3.):
        m.column('Tin', s, 0, front - 1.85, .10, .10, 3.15, 14)
    m.block('Stone', -.2, 0, front - 1.0, 6.4, .16, 1.9, .03)
    # L'enseigne.
    m.block('White', -4.2, 9.75, front + .1, 8.6, .85, .22, .03)
    m.text('Teal', 'HÔPITAL', -4.2, 10.17, front - .03, .60)
    for x in (-8, -5, 3, 6):
        m.block('Tin', x, 10, z + 1.6, 1.1, .5, .8, .03)
    m.save()


def courthouse():
    """Colonnade claire, perron, fronton lisse et balance de bronze."""
    m = Model('tribunal', 2048, 35, .5)
    w, d, z = 18.6, 6.4, 1.6
    m.block('Travertine', 0, 0, z - .2, w + .8, 1.0, d + .8, .04)
    for i in range(5):
        m.block('Stone', 0, 0, -2. - i * .32, 9.6, 1.0 - i * .2, .64, .02)
    m.block('Cream', 0, 1., z, w, 6.6, d, .05)
    front = z - d / 2
    for i in range(8):
        x = -8.05 + i * 2.3
        m.block('Travertine', x, 1., front - 1.05, .72, .22, .72, .03)
        m.column('Travertine', x, 1.2, front - 1.05, .29, .25, 5.9, 20)
        m.block('Travertine', x, 7.05, front - 1.05, .72, .25, .72, .03)
    m.block('Travertine', 0, 7.3, z - .6, w + .8, .95, d + 1.7, .05)
    m.block('Travertine', 0, 8.25, z - .6, w + 1.1, .28, d + 2., .05)
    m.text('Bronze', 'TRIBUNAL', 0, 7.78, z - .6 - (d + 1.7) / 2 - .02, .50)
    for floor in range(2):
        for i in range(7):
            if floor == 0 and i in (3,):
                continue
            window(m, -6.9 + i * 2.3, 1.7 + floor * 3.05, front, 1.05, 1.7, 'Bronze', False, False)
    doors(m, 0, 1., front - .02, 2, 'Bronze')
    scales(m, 0, 8.55, z - 3.2, 1.0)
    m.save()


def scales(m, x, y, z, k):
    m.lathe('Bronze', (x, y, z), [(.22 * k, 0), (.16 * k, .06 * k), (.03 * k, .1 * k), (.03 * k, .85 * k), (.05 * k, .9 * k), (.01, .95 * k)], 14)
    m.beam('Bronze', (x - .5 * k, y + .8 * k, z), (x + .5 * k, y + .8 * k, z), .04 * k, .04 * k)
    for s in (-1, 1):
        for t in (-1, 1):
            m.beam('Bronze', (x + s * .5 * k, y + .8 * k, z), (x + s * .5 * k + t * .14 * k, y + .42 * k, z), .012 * k, .012 * k)
        m.lathe('Bronze', (x + s * .5 * k, y + .38 * k, z), [(.05 * k, 0), (.16 * k, .035 * k), (.17 * k, .05 * k)], 14)


# --- Murs intérieurs : même taille que celui du commissariat, une couleur par lieu ---

def wall(name, top, low, height, line, panels=None):
    def build():
        m = Model(name, 512, 35, .15)
        m.block(top, 0, 0, 0, 4, 2.6, .2, .01)
        m.block(low, 0, 0, 0, 4.01, height, .22, .005)
        m.block(line, 0, height, 0, 4.01, .07, .25, .01)
        m.block('Grey', 0, 0, 0, 4.01, .10, .25, .005)
        if panels:
            for i in range(4):
                for s in (-1, 1):
                    m.block(panels, -1.5 + i, .22, s * .115, .78, height - .34, .02, .01)
        m.save()
    return build


# --- Hôpital ----------------------------------------------------------------

def reception(name, sign, accent, extra):
    m = Model(name, 512, 35, .15)
    m.block('White', 0, 0, 0, 4., 1.0, .75, .04, 2)
    m.block(accent, 0, .10, -.385, 3.9, .20, .03, .01)
    m.block('Wood', 0, 1.0, -.05, 4.15, .05, .95, .02, 2)
    for s in (-1, 1):
        m.column('Tin', s * 1.7, 1.05, .1, .025, .025, 1.05, 8)
    m.block(accent, 0, 2.05, .1, 3.8, .36, .06, .02)
    m.text('White', sign, 0, 2.23, .06, .20, width=3.5)
    screen(m, -.9, 1.05, .12)
    screen(m, 1.1, 1.05, .12)
    papers(m, .15, 1.05, -.1)
    extra(m)
    m.save()


def hospital_desk():
    def extra(m):
        m.column('Teal', -1.7, 1.05, -.2, .05, .05, .14, 10)
        m.box('Black', (1.75, 1.10, -.1), (.2, .07, .22), .02)
    reception('accueil_hopital', 'ACCUEIL', 'Teal', extra)


def town_desk():
    def extra(m):
        m.column('Wood', -.35, 1.05, -.15, .035, .025, .10, 8)
        m.box('Navy', (-.35, 1.06, .10), (.16, .02, .10), .004)
        m.box('Red', (.6, 1.09, -.1), (.28, .07, .38), .01, turn=(8, 0, 0))
    reception('guichet_mairie', 'ÉTAT CIVIL', 'Orange', extra)


def waiting():
    m = Model('chaises_attente', 256, 35, .15)
    m.beam('Tin', (-1.4, .36, .05), (1.4, .36, .05), .05, .05)
    for s in (-1.1, 0, 1.1):
        m.beam('Tin', (s, .36, .05), (s, 0, .05), .05, .05)
        m.block('Tin', s, 0, .03, .08, .04, .56, .01)
    for i in range(5):
        x = -1.16 + i * .58
        m.block('Teal', x, .40, -.05, .50, .05, .46, .025, 2)
        m.box('Teal', (x, .68, .21), (.50, .46, .045), .02, 2, turn=(0, 10, 0))
    m.save()


def bed():
    """Tête vers +z : lit relevé, barrières, potence, couverture."""
    m = Model('lit_hopital', 512, 35, .1)
    for x in (-.4, .4):
        for z in (-.85, .85):
            m.beam('Tin', (x, .42, z), (x, .10, z), .04, .04)
            m.lathe('Black', (x, .06, z), [(.02, -.02), (.06, -.02), (.06, .02), (.02, .02)], 12, 'x')
    m.block('Tin', 0, .40, 0, .90, .08, 1.96, .02)
    m.block('White', 0, .48, -.28, .88, .13, 1.40, .045, 2)
    m.box('White', (0, .66, .68), (.88, .13, .66), .045, 2, turn=(0, -24, 0))
    m.box('White', (0, .84, .80), (.58, .11, .34), .05, 2, turn=(0, -24, 0))
    m.block('SkyBlue', 0, .555, -.42, .92, .085, 1.12, .04, 2)
    m.block('White', 0, .60, .10, .92, .05, .16, .02)
    for z, h in ((-1.02, .92), (1.04, 1.16)):
        m.block('Wood', 0, .40, z, .92, h - .40, .04, .02, 2)
    for x in (-.48, .48):
        for y in (.72, .86):
            m.beam('Tin', (x, y, -.35), (x, y, .45), .022, .022)
        for z in (-.35, .05, .45):
            m.beam('Tin', (x, .46, z), (x, .86, z), .022, .022)
    m.save()


def curtain():
    m = Model('paravent', 256, 35, .1)
    for i, z in enumerate((-.10, .10, -.10)):
        x = -.64 + i * .64
        m.box('SkyBlue' if i % 2 else 'Teal', (x, .98, 0), (.62, 1.44, .025), .008, turn=((-1) ** i * 14, 0, 0))
    for x in (-.96, -.32, .32, .96):
        z = .08 if x in (-.32,) else -.08 if x in (.32,) else .0
        m.column('Tin', x, .04, z, .018, .018, 1.72, 8)
        m.block('Tin', x, 0, z, .06, .04, .42, .01)
    m.save()


def monitor():
    m = Model('moniteur', 256, 35, .1)
    for a in ((-.22, 0), (.22, 0), (0, -.22), (0, .22)):
        m.beam('Tin', (0, .06, 0), (a[0], .04, a[1]), .035, .03)
    m.column('Tin', 0, .05, 0, .022, .022, 1.5, 8)
    m.box('White', (0, 1.18, -.05), (.40, .30, .13), .02, 2)
    m.box('Black', (0, 1.19, -.118), (.34, .22, .008))
    for y, paint, line in ((1.24, 'Green', (0, .02, 0, .07, -.03, .01, 0)), (1.18, 'SkyBlue', (0, .01, .03, .01, 0, .02, .01)), (1.12, 'Yellow', (0, .01, .0, .02, 0, .01, 0))):
        for i in range(6):
            m.beam(paint, (-.15 + i * .05, y + line[i], -.124), (-.10 + i * .05, y + line[i + 1], -.124), .007, .004)
    m.beam('Tin', (-.14, 1.55, 0), (.14, 1.55, 0), .02, .02)
    m.box('SkyBlue', (.13, 1.42, 0), (.12, .19, .04), .02, 2)
    m.save()


def trolley():
    m = Model('chariot_soins', 256, 35, .1)
    for x in (-.38, .38):
        for z in (-.24, .24):
            m.beam('Tin', (x, .06, z), (x, .92, z), .025, .025)
            m.lathe('Black', (x, .05, z), [(.015, -.015), (.045, -.015), (.045, .015), (.015, .015)], 10, 'x')
    for y in (.20, .55, .88):
        m.block('White', 0, y, 0, .82, .03, .54, .01)
    m.block('Teal', 0, .60, 0, .72, .20, .46, .02)
    for i, p in enumerate(('White', 'SkyBlue', 'Copper', 'White')):
        m.column(p, -.28 + i * .11, .91, .12, .035, .03, .13, 10)
    m.box('Tin', (.18, .93, -.08), (.30, .03, .22), .01)
    m.box('Red', (.0, .28, 0), (.30, .14, .30), .02)
    m.save()


def doctor_desk():
    m = Model('bureau_medecin', 512, 35, .1)
    office(m, 'White')
    m.column('Teal', -.62, .77, -.1, .04, .03, .18, 10)
    # Le stéthoscope posé sur le dossier.
    for i in range(10):
        import math
        a, b = i * .62, (i + 1) * .62
        m.beam('Black', (-.30 + .12 * math.cos(a), .80, -.12 + .09 * math.sin(a)), (-.30 + .12 * math.cos(b), .80, -.12 + .09 * math.sin(b)), .014, .014)
    m.column('Chrome', -.42, .775, -.02, .025, .025, .02, 10)
    m.save()


def office(m, top):
    m.block(top, 0, .72, 0, 1.8, .045, .85, .015)
    for s in (-1, 1):
        m.block('Grey', s * .80, 0, 0, .05, .72, .75, .01)
    m.block('Grey', 0, .30, -.32, 1.55, .42, .03, .01)
    m.block('White', .55, .08, .05, .40, .62, .60, .015)
    for y in (.18, .38, .56):
        m.block('Tin', .55, y, .36, .16, .02, .02)
    screen(m, .15, .765, -.12)
    m.block('Black', .15, .765, .18, .42, .018, .14, .005)
    papers(m, -.5, .765, .1)


def work_desk():
    m = Model('bureau_travail', 512, 35, .15)
    office(m, 'Wood')
    m.box('Orange', (-.72, .80, -.18), (.24, .05, .32), .008, turn=(6, 0, 0))
    m.box('Teal', (-.72, .84, -.18), (.23, .04, .31), .008, turn=(-4, 0, 0))
    m.column('White', .72, .765, -.18, .035, .03, .09, 10)
    m.save()


def lightbox():
    """Deux radios éclairées par derrière : un thorax et une main, très simplifiés."""
    m = Model('negatoscope', 512, 35, .05)
    m.block('Tin', 0, .0, .1, 2.2, .06, .34, .01)
    for s in (-1, 1):
        m.block('Tin', s * 1.0, 0, .1, .06, 1.95, .06, .01)
    m.block('White', 0, .95, .06, 2.2, .98, .12, .02)
    m.box('Lamp', (0, 1.44, -.004), (2.08, .86, .01))
    for s in (-1, 1):
        m.box('Black', (s * .5, 1.44, -.012), (.78, .80, .008))
    for i in range(6):
        for s in (-1, 1):
            m.beam('SkyBlue', (-.5, 1.70 - i * .085, -.02), (-.5 + s * (.20 + .02 * i), 1.64 - i * .085, -.02), .022, .004)
    m.beam('SkyBlue', (-.5, 1.78, -.02), (-.5, 1.12, -.02), .035, .004)
    for i in range(5):
        x = .34 + i * .08
        m.beam('SkyBlue', (.5 + (x - .5) * .5, 1.36, -.02), (x, 1.70 - abs(i - 2) * .05, -.02), .028, .004)
    m.beam('SkyBlue', (.5, 1.40, -.02), (.5, 1.12, -.02), .09, .004)
    m.save()


def lab_bench():
    m = Model('paillasse', 512, 35, .1)
    m.block('White', 0, 0, 0, 3.1, .86, .68, .02)
    for i in range(4):
        m.block('Tin', -1.15 + i * .77, .60, -.35, .22, .025, .02)
        m.block('Grey', -1.54 + i * .77, .05, -.342, .01, .78, .01)
    m.block('Black', 0, .86, 0, 3.2, .045, .78, .01)
    # Un microscope, un portoir de tubes, une centrifugeuse.
    m.block('Tin', -.9, .905, .02, .20, .035, .26, .01)
    m.beam('White', (-.9, .93, .10), (-.9, 1.22, .10), .05, .05)
    m.beam('White', (-.9, 1.22, .10), (-.9, 1.22, -.06), .06, .05)
    m.beam('Black', (-.9, 1.32, .02), (-.9, 1.05, -.06), .05, .05)
    m.block('Tin', -.9, 1.0, -.06, .15, .015, .13)
    m.block('White', -.1, .905, 0, .44, .06, .12, .01)
    for i in range(6):
        m.column('Red' if i % 3 else 'Yellow', -.28 + i * .072, .96, 0, .014, .014, .10, 8)
    m.lathe('White', (.75, .905, .04), [(.20, 0), (.22, .05), (.20, .24), (.10, .28)], 18)
    m.block('SkyBlue', .75, .97, -.17, .14, .07, .02)
    m.save()


def shelves(name, fill, seed, sign=None, frame='White'):
    m = Model(name, 512, 35, .1)
    m.block(frame, 0, 0, .22, 2.5, 2.0, .04)
    for x in (-1.24, 0, 1.24):
        m.block(frame, x, 0, 0, .035, 2.0, .46)
    for i in range(5):
        m.block(frame, 0, .05 + i * .46, 0, 2.5, .03, .46)
    fill(m, random.Random(seed))
    if sign:
        m.block(sign[1], 0, 1.93, -.24, 2.5, .15, .02)
        m.text('White', sign[0], 0, 2.0, -.26, .09)
    m.save()


def medicines():
    def fill(m, r):
        for row in range(4):
            for half in (-1.2, .03):
                x = half + .06
                while x < half + 1.05:
                    w, h = r.uniform(.07, .15), r.uniform(.12, .28)
                    p = r.choice(('White', 'White', 'SkyBlue', 'Teal', 'Cream', 'Orange', 'Green'))
                    if r.random() < .25:
                        m.column(p, x + w / 2, .08 + row * .46, -.05, w * .4, w * .35, h, 8)
                    else:
                        m.box(p, (x + w / 2, .08 + row * .46 + h / 2, -.05), (w - .01, h, .22), .003)
                    x += w + .015
    shelves('armoire_pharmacie', fill, 3, ('PHARMACIE', 'Green'))


def books(paints, low, high, boxes=False):
    def fill(m, r):
        for row in range(4):
            for half in (-1.2, .03):
                x = half + .02
                while x < half + 1.08:
                    w, h = r.uniform(.05, .09) if boxes else r.uniform(.03, .06), r.uniform(low, high)
                    m.box(r.choice(paints), (x + w / 2, .08 + row * .46 + h / 2, -.02), (w - .006, h, .28), .002)
                    if boxes:
                        m.box('White', (x + w / 2, .08 + row * .46 + h * .62, -.163), (w * .6, h * .3, .004))
                    x += w + (.10 if r.random() < .05 else 0)
    return fill


def pharmacy_counter():
    m = Model('comptoir_pharmacie', 512, 35, .1)
    m.block('White', 0, 0, 0, 3.3, .95, .65, .03, 2)
    m.block('Green', 0, .12, -.335, 3.2, .12, .02)
    m.block('Wood', 0, .95, 0, 3.4, .045, .78, .015)
    screen(m, 1.1, .995, .1)
    for i, p in enumerate(('White', 'SkyBlue', 'Orange', 'White')):
        m.box(p, (-1.2 + i * .19, 1.05, .02), (.15, .11, .09), .004, turn=(i * 11 - 14, 0, 0))
    m.lathe('Wood', (0, .995, .05), [(.05, 0), (.09, .05), (.10, .14), (.08, .14), (.06, .05)], 14)
    papers(m, .5, .995, -.05)
    m.save()


def locker():
    m = Model('casier_secours', 256, 35, .15)
    m.block('Tin', 0, 0, 0, 2., 1.8, .5, .015)
    for i in range(4):
        x = -.74 + i * .494
        m.block('Red' if i == 1 else 'White', x, .06, -.255, .47, 1.68, .02, .008)
        for k in range(3):
            m.block('Grey', x, 1.52 + k * .05, -.268, .24, .014, .01)
        m.block('Black', x + .17, .92, -.272, .03, .12, .015)
    m.text('White', 'SECOURS', -.246, 1.25, -.27, .07)
    m.save()


# --- Mairie -----------------------------------------------------------------

def kiosk():
    m = Model('borne', 256, 35, .1)
    m.block('Navy', 0, 0, .05, .62, .06, .5, .015)
    m.block('White', 0, .06, .10, .50, 1.0, .20, .03, 2)
    m.box('White', (0, 1.28, .05), (.62, .62, .12), .03, 2, turn=(0, 14, 0))
    m.box('SkyBlue', (0, 1.285, -.015), (.52, .50, .01), turn=(0, 14, 0))
    for i in range(3):
        m.box('White', (0, 1.40 - i * .13, -.022 + i * .03 - .012), (.40, .08, .006), turn=(0, 14, 0))
    m.block('Orange', 0, .88, -.01, .34, .03, .03)
    m.save()


def wedding_table():
    m = Model('table_mariage', 512, 35, .1)
    m.block('White', 0, 0, 0, 3.4, .76, .85, .03)
    for i in range(18):
        m.column('White', -1.65 + i * .194, 0, -.44, .05, .035, .76, 8)
    m.block('White', 0, .76, 0, 3.55, .035, 1., .015)
    m.block('Orange', 0, .796, 0, .55, .006, 1.02)
    # Le grand registre ouvert, deux stylos, des fleurs.
    for s in (-1, 1):
        m.box('Cream', (s * .17, .82, -.12), (.33, .03, .44), .006, turn=(0, 0, s * -4))
        m.column('Orange', s * 1.35, .80, .1, .06, .08, .18, 12)
        for i in range(7):
            r = random.Random(i + s * 9)
            m.lathe(('Red', 'Orange', 'White')[i % 3], (s * 1.35 + r.uniform(-.13, .13), 1.02 + r.uniform(0, .14), .1 + r.uniform(-.12, .12)), [(.012, -.045), (.05, -.01), (.042, .03), (.01, .04)], 8)
    m.save()


def standing_flag():
    m = Model('drapeau_salle', 256, 35, .05)
    m.lathe('DarkWood', (0, 0, 0), [(.22, 0), (.20, .05), (.05, .09)], 16)
    m.column('Wood', 0, .08, 0, .016, .014, 2.3, 8)
    m.lathe('Bronze', (0, 2.38, 0), [(.01, 0), (.03, .03), (.004, .09)], 8)
    for i, p in enumerate(('Orange', 'White', 'Green')):
        for k in range(3):
            x = .03 + (i * 3 + k) * .042
            m.box(p, (x, 1.62 - .02 * (i * 3 + k), .02 * (-1) ** k), (.046, 1.30, .03), .01)
    m.save()


def hall_chairs():
    m = Model('chaises_salle', 256, 35, .1)
    for i in range(6):
        chair(m, -1.55 + i * .62, 0, 'Red', 180)
    m.save()


# --- Tribunal ---------------------------------------------------------------

def bench():
    m = Model('estrade_juge', 512, 35, .1)
    m.block('DarkWood', 0, 0, .1, 6., .22, 1.4, .02)
    m.block('Wood', 0, .22, -.35, 5.6, 1.0, .34, .03)
    for i in range(7):
        m.block('DarkWood', -2.4 + i * .8, .36, -.53, .62, .70, .03, .015)
    m.block('DarkWood', 0, 1.22, -.30, 5.8, .06, .6, .02)
    scales(m, -1.9, 1.28, -.25, .30)
    papers(m, .0, 1.28, -.2)
    m.column('Wood', .55, 1.28, -.2, .06, .06, .03, 12)
    m.lathe('DarkWood', (.5, 1.35, -.2), [(.035, 0), (.035, .12)], 10, 'x')
    m.beam('Wood', (.56, 1.35, -.2), (.56, 1.35, .02), .02, .02)
    m.box('Red', (1.7, 1.31, -.2), (.26, .06, .36), .01, turn=(7, 0, 0))
    m.save()


def rail():
    m = Model('barre_tribunal', 256, 35, .1)
    m.block('DarkWood', 0, 1.0, 0, 1.9, .07, .16, .02, 2)
    for i in range(9):
        m.lathe('Wood', (-.8 + i * .2, 0, 0), [(.04, 0), (.022, .15), (.04, .5), (.022, .85), (.04, 1.)], 10)
    m.block('DarkWood', 0, 0, 0, 1.9, .06, .2, .01)
    m.save()


def lawyer_table():
    m = Model('table_avocat', 256, 35, .1)
    m.block('Wood', 0, .74, 0, 2.3, .05, .8, .015)
    m.block('DarkWood', 0, .1, -.34, 2.15, .64, .04, .01)
    for s in (-1, 1):
        m.block('DarkWood', s * 1.05, 0, 0, .06, .74, .7, .01)
    papers(m, -.3, .79, 0, 6, 4)
    for i in range(3):
        m.box(('Navy', 'Red', 'Green')[i], (.6, .815 + i * .05, .05), (.26, .045, .36), .006, turn=(i * 6 - 5, 0, 0))
    m.box('DarkWood', (-.85, .90, .1), (.12, .24, .36), .02)
    m.save()


def pew():
    m = Model('banc_public', 256, 35, .1)
    m.block('Wood', 0, .42, .02, 4.9, .05, .45, .015)
    m.box('Wood', (0, .74, -.24), (4.9, .44, .045), .015, turn=(0, -7, 0))
    for x in (-2.4, -.8, .8, 2.4):
        m.block('DarkWood', x, 0, .02, .06, .44, .5, .01)
    m.save()


def gate():
    m = Model('portique_securite', 256, 35, .1)
    for s in (-1, 1):
        m.block('Grey', s * .62, 0, 0, .16, 2.1, .5, .03, 2)
        m.block('Green', s * .62, 1.5, -.255, .04, .3, .01)
    m.block('Grey', 0, 2.05, 0, 1.4, .18, .5, .03, 2)
    m.block('Black', 0, 2.09, -.255, .5, .10, .01)
    m.save()


# --- Université -------------------------------------------------------------

def blackboard():
    m = Model('tableau_noir', 512, 35, .1)
    m.block('Wood', 0, .75, .1, 4.8, 1.45, .06, .02)
    m.box('Green', (0, 1.475, .06), (4.6, 1.27, .02))
    m.block('Wood', 0, .72, 0, 4.6, .03, .16, .005)
    for s in (-1, 1):
        m.block('DarkWood', s * 2.2, 0, .12, .08, 1.2, .08)
        m.block('DarkWood', s * 2.2, 0, 0, .1, .05, .5)
    m.text('White', 'Y = C + I + G', -1.1, 1.85, .045, .16)
    m.text('White', 'Partiel : lundi 8 h', 1.1, 1.2, .045, .12)
    # Une courbe d'offre et une de demande.
    m.beam('White', (-2.0, 1.0, .045), (-2.0, 1.62, .045), .012, .006)
    m.beam('White', (-2.0, 1.0, .045), (-1.1, 1.0, .045), .012, .006)
    m.beam('Yellow', (-1.95, 1.05, .045), (-1.2, 1.55, .045), .016, .006)
    m.beam('Orange', (-1.95, 1.55, .045), (-1.2, 1.05, .045), .016, .006)
    for i, p in enumerate(('White', 'Yellow', 'Red')):
        m.lathe(p, (.3 + i * .16, .765, -.02), [(.012, 0), (.012, .08)], 6, 'x')
    m.save()


def lectern():
    m = Model('pupitre_prof', 256, 35, .1)
    m.block('Wood', 0, 0, 0, 1.6, .95, .55, .02)
    m.block('DarkWood', 0, .95, 0, 1.7, .05, .68, .015)
    papers(m, -.4, 1.0, 0, 7, 2)
    screen(m, .4, 1.0, 0, .36)
    m.save()


def student_desks():
    m = Model('tables_etudiants', 512, 35, .1)
    m.block('Wood', 0, .70, .26, 3.9, .04, .5, .012)
    m.block('Wood', 0, .32, .50, 3.9, .34, .03, .01)
    for x in (-1.85, 0, 1.85):
        m.beam('Tin', (x, .70, .26), (x, 0, .26), .05, .05)
        m.block('Tin', x, 0, .1, .07, .04, .8)
    for i in range(5):
        x = -1.56 + i * .78
        chair(m, x, -.28, 'Orange', 180)
        if i != 2:
            papers(m, x, .74, .28, 2, i)
    m.box('Navy', (0, .765, .28), (.24, .04, .32), .006, turn=(9, 0, 0))
    m.save()


def computer():
    m = Model('poste_ordinateur', 256, 35, .1)
    m.block('White', 0, .70, 0, 1.5, .04, .8, .012)
    for s in (-1, 1):
        m.block('Tin', s * .7, 0, 0, .05, .70, .7, .01)
    screen(m, -.25, .74, .1, .52, 180)
    screen(m, .32, .74, .1, .52, 168)
    m.block('Black', -.1, .74, -.2, .44, .018, .15, .005)
    m.block('Black', .6, 0, .1, .2, .45, .45, .02)
    m.column('Red', -.6, .74, -.1, .035, .03, .1, 10)
    m.save()


MODELS = {
    'mur_hopital': wall('mur_hopital', 'White', 'White', .95, 'Teal'), 'mur_mairie': wall('mur_mairie', 'Cream', 'Beige', .95, 'Orange'),
    'mur_tribunal': wall('mur_tribunal', 'Cream', 'Wood', 1.3, 'DarkWood', 'DarkWood'), 'mur_universite': wall('mur_universite', 'Cream', 'Brick', .9, 'Navy'),
    'hopital': hospital, 'tribunal': courthouse, 'accueil_hopital': hospital_desk, 'guichet_mairie': town_desk, 'chaises_attente': waiting, 'lit_hopital': bed, 'paravent': curtain,
    'moniteur': monitor, 'chariot_soins': trolley, 'bureau_medecin': doctor_desk, 'bureau_travail': work_desk, 'negatoscope': lightbox, 'paillasse': lab_bench,
    'armoire_pharmacie': medicines, 'comptoir_pharmacie': pharmacy_counter, 'casier_secours': locker,
    'armoire_registres': lambda: shelves('armoire_registres', books(('Navy', 'Brick', 'Green', 'Grey', 'Cream'), .28, .34, True), 5, None, 'Wood'),
    'borne': kiosk, 'table_mariage': wedding_table, 'drapeau_salle': standing_flag, 'chaises_salle': hall_chairs, 'estrade_juge': bench, 'barre_tribunal': rail, 'table_avocat': lawyer_table,
    'banc_public': pew, 'portique_securite': gate, 'tableau_noir': blackboard, 'pupitre_prof': lectern, 'tables_etudiants': student_desks,
    'rayon_livres': lambda: shelves('rayon_livres', books(('Navy', 'Red', 'Teal', 'Orange', 'Cream', 'Green', 'Black', 'SkyBlue'), .20, .34), 8, None, 'Wood'), 'poste_ordinateur': computer,
}
