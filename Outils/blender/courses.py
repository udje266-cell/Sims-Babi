"""Le sac de courses que l'on porte à la main : papier kraft, anses, une baguette et des légumes qui dépassent. Les anses sont à l'origine."""
import math

from atelier import Model


def bag():
    m = Model('sac_courses', 512, 35, .05)
    # Le sac pend sous la main, un peu plus large en haut.
    low, high = -.46, -.13
    points = [(x * .125, low, z * .065) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(x * .15, high, z * .082) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    m.mesh('Cardboard', points, [(k, (k + 1) % 4, 4 + (k + 1) % 4, 4 + k) for k in range(4)] + [(0, 1, 2, 3)])
    m.mesh('Cardboard', [(x, high - .035, z) for x, y, z in points[4:]], [(3, 2, 1, 0)])
    for z in (-.06, .06):
        path = [(-.07, high, z), (-.062, -.05, z * .6), (-.03, -.006, z * .15), (.03, -.006, z * .15), (.062, -.05, z * .6), (.07, high, z)]
        for a, b in zip(path, path[1:]):
            m.beam('Beige', a, b, .011, .011)
    m.beam('Ochre', (-.09, high - .05, -.02), (-.13, high + .13, -.03), .045, .045)
    for x, z, size in ((.06, .02, .05), (.1, -.03, .042), (.02, -.035, .045)):
        m.dome('Leaf3', x, high - .04, z, size, size * 1.5, 8)
    m.dome('RedLamp', -.03, high - .04, .035, .04, .055, 10)
    m.save()


MODELS = {'sac_courses': bag}
