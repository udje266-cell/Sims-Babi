"""L'aquarium et le carton UriEx, écrits en .glb sans Blender, avec l'image de l'aquarium pour le catalogue.

Usage : python3 aquarium.py <dossier Resources>
L'aquarium est un vrai bac ouvert : meuble, sable, rochers, plantes en volume. L'eau et la vitre, translucides, ainsi que les poissons, sont ajoutés dans le jeu (Game/FishTank.cs).
La façade regarde -z. Dimensions en mètres.
"""
import math
import random
import sys

from materiel import COLORS, Model

COLORS.update(ebene=(.055, .035, .025), noyer=(.20, .095, .04), laiton=(.62, .40, .10), sable_clair=(.80, .66, .42), gravier=(.52, .42, .29), fond=(.02, .20, .34), fond_clair=(.05, .38, .52), roche=(.24, .23, .24),
              roche_claire=(.40, .38, .36), algue=(.05, .34, .09), algue_claire=(.25, .55, .08), algue_rouge=(.55, .07, .09), corail=(.85, .25, .10), corail_rose=(.85, .28, .42), lumiere=(.98, .95, .80),
              carton=(.56, .36, .17), carton_clair=(.66, .45, .24), ruban=(.01, .26, .30), etiquette=(.88, .87, .83), encre=(.05, .06, .08))
LOW, TOP = .665, 1.225
WIDE, FRONT, BACK = .885, -.205, .30


def stone(m, color, x, y, z, r, squash, seed):
    """Un galet irrégulier, à facettes."""
    rng = random.Random(seed)
    rings, sides = 5, 9
    points = [[(0, 0, 0)] * sides for _ in range(rings + 1)]
    for i in range(rings + 1):
        lat = math.pi * i / rings
        for k in range(sides):
            lon = 2 * math.pi * (k + .5 * (i % 2)) / sides
            q = r * rng.uniform(.82, 1.1) if 0 < i < rings else r
            points[i][k] = (x + q * math.sin(lat) * math.cos(lon), max(LOW, y + squash * q * math.cos(lat)), z + q * .8 * math.sin(lat) * math.sin(lon))
    for i in range(rings):
        for k in range(sides):
            n = (k + 1) % sides
            a, b, c, d = points[i][k], points[i][n], points[i + 1][n], points[i + 1][k]
            for tri in ((a, b, c), (a, c, d)):
                if len({tuple(round(v, 5) for v in p) for p in tri}) == 3:
                    m.face(color, *map(list, tri))


def blade(m, color, x, z, tall, wide, lean, turn, twist=.6):
    """Une feuille qui ondule, visible des deux côtés."""
    steps = 6
    left, right = [], []
    for k in range(steps + 1):
        t = k / steps
        a = turn + twist * t
        w = wide * (math.sin(math.pi * (.18 + .82 * t)) ** .7 if t < 1 else 0)
        cx, cz = x + lean * t ** 1.6 * math.cos(turn) + .012 * math.sin(6 * t + turn), z + lean * .5 * t ** 1.6 * math.sin(turn)
        cx, cz = max(-WIDE + .03, min(WIDE - .03, cx)), max(FRONT + .03, min(BACK - .03, cz))
        y = LOW + .03 + tall * t
        left.append([cx - w * math.cos(a), y, cz - w * math.sin(a)])
        right.append([cx + w * math.cos(a), y, cz + w * math.sin(a)])
    for k in range(steps):
        quad = [left[k], right[k], right[k + 1], left[k + 1]] if k < steps - 1 else [left[k], right[k], right[k + 1]]
        m.face(color, *quad)
        m.face(color, *quad[::-1])


def bush(m, color, x, z, count, tall, wide, spread, seed):
    rng = random.Random(seed)
    for k in range(count):
        turn = 2 * math.pi * k / count + rng.uniform(-.4, .4)
        blade(m, color, x + .03 * math.cos(turn), z + .025 * math.sin(turn), tall * rng.uniform(.65, 1), wide, spread * rng.uniform(.5, 1), turn)


def coral(m, color, x, z, size, seed):
    rng = random.Random(seed)

    def grow(a, way, length, r, depth):
        b = [a[i] + way[i] * length for i in range(3)]
        m.tube(color, a, b, r, r * .78, 7)
        if depth:
            for side in (-1, 1):
                t = side * rng.uniform(.35, .65)
                grow(b, [way[0] * math.cos(t) - way[1] * math.sin(t), way[0] * math.sin(t) + way[1] * math.cos(t), rng.uniform(-.3, .3)], length * .74, r * .76, depth - 1)
    grow([x, LOW + .02, z], [0, 1, 0], size, size * .16, 3)


def aquarium(m):
    deep, mid = BACK - FRONT, (BACK + FRONT) / 2
    # Le meuble : plinthe, caisson, trois portes, filet de laiton.
    m.box('ebene', 0, .02, .06, 1.72, .05, .46, .004)
    m.box('noyer', 0, .07, .05, 1.79, .53, .52, .012)
    for x in (-.588, 0, .588):
        m.box('noyer', x, .09, -.212, .575, .485, .02, .006)
        m.box('laiton', x + (.22 if x < .1 else -.22), .31, -.2245, .012, .15, .007, .002)
    m.box('ebene', 0, .6, mid, 2 * WIDE + .05, .035, deep + .045, .008)
    # Le bac : fond bleu en dégradé, sable en pente, filets aux angles et en haut.
    m.face('fond', [WIDE, LOW - .03, BACK - .004], [-WIDE, LOW - .03, BACK - .004], [-WIDE, .95, BACK - .004], [WIDE, .95, BACK - .004])
    m.face('fond_clair', [WIDE, .95, BACK - .004], [-WIDE, .95, BACK - .004], [-WIDE, TOP, BACK - .004], [WIDE, TOP, BACK - .004])
    m.box('ebene', 0, LOW - .03, BACK + .006, 2 * WIDE, TOP - LOW + .04, .014, .002)
    columns, rows = 16, 5

    def sand(i, k):
        x, z = -WIDE + .006 + (2 * WIDE - .012) * i / columns, FRONT + .006 + (deep - .012) * k / rows
        return [x, LOW + .018 + .05 * k / rows + .014 * math.sin(i * 1.1 + k) * (0 < k < rows), z]
    for i in range(columns):
        for k in range(rows):
            m.face('sable_clair', sand(i, k), sand(i, k + 1), sand(i + 1, k + 1), sand(i + 1, k))
        a, b = sand(i, 0), sand(i + 1, 0)
        m.face('gravier', [a[0], LOW - .03, a[2]], a, b, [b[0], LOW - .03, b[2]])
    for x in (-1, 1):
        for k in range(rows):
            a, b = sand(0 if x < 0 else columns, k), sand(0 if x < 0 else columns, k + 1)
            points = [[a[0], LOW - .03, a[2]], [b[0], LOW - .03, b[2]], b, a]
            m.face('gravier', *(points if x < 0 else points[::-1]))
    for x in (-WIDE, WIDE):
        for z in (FRONT, BACK):
            m.box('ebene', x, LOW - .03, z, .016, TOP - LOW + .03, .016, .002)
    for z in (FRONT, BACK):
        m.box('ebene', 0, TOP - .004, z, 2 * WIDE + .03, .026, .026, .004)
    for x in (-WIDE, WIDE):
        m.box('ebene', x, TOP - .004, mid, .026, .026, deep, .004)
    # La rampe de lumière, fine, au-dessus du fond : on voit l'eau d'en haut.
    m.box('ebene', 0, TOP + .018, BACK - .05, 1.5, .018, .07, .004)
    m.box('lumiere', 0, TOP + .013, BACK - .05, 1.44, .006, .05, .001)
    # Rochers, arche, plantes et coraux, sur toute la profondeur.
    for color, x, y, z, r, squash, seed in (('roche', -.34, .72, .13, .125, .9, 1), ('roche_claire', -.2, .70, .06, .085, .8, 2), ('roche', -.12, .74, .17, .10, 1.3, 3), ('roche_claire', -.45, .69, .02, .06, .7, 4),
                                            ('roche', .38, .71, .14, .11, .9, 5), ('roche_claire', .5, .70, .05, .075, .8, 6), ('roche_claire', .05, .685, -.09, .035, .7, 7), ('roche', .66, .685, -.1, .04, .7, 8), ('roche', -.7, .685, -.12, .035, .7, 9)):
        stone(m, color, x, y, z, r, squash, seed)
    bush(m, 'algue', -.74, .14, 9, .44, .017, .09, 11)
    bush(m, 'algue_claire', -.6, .2, 7, .33, .014, .07, 12)
    bush(m, 'algue', .76, .15, 9, .42, .017, .09, 13)
    bush(m, 'algue_rouge', .62, .2, 7, .30, .016, .08, 14)
    bush(m, 'algue_claire', .16, .21, 8, .36, .015, .08, 15)
    bush(m, 'algue_claire', -.78, -.1, 6, .12, .011, .06, 16)
    bush(m, 'algue', .3, -.06, 6, .11, .011, .06, 17)
    coral(m, 'corail', -.03, .06, .085, 21)
    coral(m, 'corail_rose', .52, -.05, .065, 22)


def parcel(m):
    """Le carton UriEx : rabats scotchés au ruban de la marque du jeu, étiquette sur le dessus."""
    w, h, d = .52, .34, .38
    m.box('carton', 0, 0, 0, w, h, d, .006)
    for z in (-1, 1):
        m.box('carton_clair', 0, h - .001, z * (d / 4 + .001), w - .004, .007, d / 2 - .006, .002)
    m.box('ruban', 0, h + .0055, 0, w + .004, .002, .062, .0005)
    for x in (-1, 1):
        m.box('ruban', x * (w / 2 + .0005), h - .11, 0, .002, .115, .062, .0005)
    m.box('etiquette', .13, h + .0065, -.105, .15, .0015, .1, .0005)
    for i, size in enumerate((.11, .09, .1)):
        m.box('encre', .13 - (.11 - size) / 2, h + .008, -.132 + i * .018, size, .0008, .006, .0002)
    m.box('encre', .13, h + .008, -.076, .1, .0008, .018, .0002)
    m.box('ruban', -.0, .1, -d / 2 - .0005, .2, .07, .002, .0005)


if __name__ == '__main__':
    for name, draw in dict(aquarium=aquarium, colis_uriex=parcel).items():
        model = Model(name)
        draw(model)
        model.save(sys.argv[1] + '/Modeles')
        print(name, sum(len(p[2]) for p in model.parts.values()) // 3, 'triangles', [round(min(p[i] for q in model.parts.values() for p in q[0]), 3) for i in range(3)], [round(max(p[i] for q in model.parts.values() for p in q[0]), 3) for i in range(3)])
