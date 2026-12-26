"""Véhicules d'Abidjan : gbaka, taxi compteur, wôrô-wôrô, 4x4 et car de ligne. L'avant regarde -z."""
import math

from atelier import Model


def wheel_arch(z, radius, floor, steps=7):
    """Passage de roue, de l'arrière vers l'avant, dans une silhouette (z, y)."""
    start = math.asin(min(1, max(0, (floor - radius * .92) / radius))) if floor > radius * .92 else 0
    return [(z + math.cos(start + (math.pi - 2 * start) * i / steps) * radius, radius * .86 + math.sin(start + (math.pi - 2 * start) * i / steps) * radius) for i in range(steps + 1)]


def side_glass(m, outline, taper, half, paint='Glass'):
    """Vitre posée sur les deux flancs ; outline (z, y) dans le sens horaire vu de droite."""
    for side in (-1, 1):
        points = [(side * (half * taper(y) + .012), y, z) for z, y in outline]
        m.panel(paint, points if side > 0 else points[::-1], .03)


def gbaka(name, stripe, second, phrase):
    m = Model(name, 1024, 40, .7)
    half, nose, tail = 1.02, -2.62, 2.62
    taper = lambda y: 1 if y < 1.25 else 1 - (y - 1.25) * .075
    body = [(tail, .5)] + wheel_arch(1.62, .46, .5) + wheel_arch(-1.62, .46, .5) + [
        (nose, .5), (nose - .02, .95), (nose + .22, 1.22), (nose + .62, 2.12), (nose + .95, 2.42), (tail - .1, 2.42), (tail, 2.25)]
    m.prism('White', body, -half, half, .07, 3, taper)
    # Bandes peintes, comme sur les vrais.
    for side in (-1, 1):
        x = side * (half + .006)
        for paint, low, high in ((stripe, .92, 1.1), (second, 1.12, 1.19)):
            corners = [(x, low, 1.02), (x, high, 1.02), (x, high, -1.02), (x, low, -1.02)]
            m.panel(paint, corners if side < 0 else corners[::-1], .02)
            for a, b in ((2.55, 2.12), (-2.12, -2.5)):
                corners = [(x, low, a), (x, high, a), (x, high, b), (x, low, b)]
                m.panel(paint, corners if side < 0 else corners[::-1], .02)
        # Porte coulissante, rail et poignée.
        m.box('Grey', (side * (half + .012), 1.3, .3), (.025, .025, 1.9))
        for z in (-.62, .42):
            m.box('Grey', (side * (half + .004), 1.35, z), (.015, 1.6, .018))
        m.box('Chrome', (side * (half + .03), 1.24, -.5), (.03, .04, .16))
    for a, b in ((2.4, 1.52), (1.42, .5), (.38, -.56)):
        side_glass(m, [(a, 1.42), (a, 2.1), (b, 2.1), (b, 1.42)], taper, half)
    side_glass(m, [(-.68, 1.42), (-.68, 2.1), (-1.72, 2.1), (-1.98, 1.42)], taper, half)
    # Pare-brise, calandre, phares.
    t = taper(1.7)
    m.panel('Glass', [(-.88, 1.3, nose + .235), (-.82, 2.08, nose + .575), (.82, 2.08, nose + .575), (.88, 1.3, nose + .235)], .03)
    m.beam('Black', (-.5, 1.32, nose + .22), (.1, 1.62, nose + .345), .03, .03)
    m.beam('Black', (.2, 1.32, nose + .22), (.75, 1.6, nose + .335), .03, .03)
    m.box('Black', (0, .9, nose - .02), (1.1, .2, .05), .015)
    for i in range(4):
        m.box('Chrome', (0, .83 + i * .047, nose - .05), (1.05, .014, .02))
    for side in (-1, 1):
        m.box('Lamp', (side * .77, .9, nose - .01), (.36, .22, .07), .03, 2)
        m.box('Orange', (side * .97, .9, nose + .02), (.08, .18, .08), .02)
        m.box('RedLamp', (side * .9, 1.02, tail), (.14, .42, .05), .02)
        m.box('Black', (side * 1.17, 1.55, nose + .55), (.1, .28, .16), .03, 2)
        m.beam('Black', (side * 1., 1.45, nose + .6), (side * 1.14, 1.5, nose + .56), .03, .03)
    for z in (nose - .06, tail + .05):
        m.box('DarkGrey', (0, .56, z), (2.04, .2, .16), .05, 2)
    m.box('Cream', (0, .62, nose - .15), (.5, .11, .015))
    # Arrière : lunette, porte, échelle, slogan.
    m.panel('Glass', [(.72, 1.5, tail + .012), (.72, 2.08, tail - .02), (-.72, 2.08, tail - .02), (-.72, 1.5, tail + .012)], .03)
    m.box('Grey', (0, 1.4, tail + .002), (.016, 1.7, .015))
    m.text(stripe, phrase, 0, 1.26, tail + .02, .17, 180, 1.5)
    for x in (.8, .98):
        m.beam('Grey', (x, .75, tail + .08), (x, 2.6, tail + .02), .03, .03)
    for i in range(6):
        m.box('Grey', (.89, .9 + i * .3, tail + .07 - i * .01), (.18, .03, .03))
    # Galerie chargée.
    for x in (-.82, .82):
        m.beam('Grey', (x, 2.62, -1.4), (x, 2.62, 2.45), .04, .04)
        for z in (-1.3, -.1, 1.1, 2.3):
            m.beam('Grey', (x, 2.4, z), (x, 2.62, z), .035, .035)
    for i in range(7):
        m.box('Grey', (0, 2.56, -1.3 + i * .6), (1.64, .03, .035))
    for paint, x, z, size in (('Blue', -.35, 1.5, (.7, .34, .8)), ('Ochre', .4, 1.7, (.6, .26, .6)), ('Cloth', .2, .7, (.9, .3, .7)), ('DarkRed', -.45, .55, (.45, .42, .5))):
        m.box(paint, (x, 2.58 + size[1] / 2, z), size, .09, 2, (12 * x, 0, 0))
    for z in (-1.62, 1.62):
        for x in (-.88, .88):
            m.wheel(x, .4, z, .4, .26)
    m.box('Void', (0, .55, 0), (1.7, .25, 4.6))
    m.save()


def sedan(name, paint, roof_sign=True, checker=False):
    m = Model(name, 1024, 45, .6)
    half, nose, tail = .88, -2.12, 2.12
    body = [(nose + .08, .3), (nose, .42), (nose + .02, .7), (nose + .3, .85), (-.78, .97), (tail - .72, 1.), (tail - .06, .94), (tail, .64), (tail - .02, .34)] + wheel_arch(1.26, .37, .32) + wheel_arch(-1.3, .37, .32)
    bulge = lambda y: .95 + .05 * math.sin(min(1, max(0, (y - .3) / .7)) * math.pi)
    m.prism(paint, body, -half, half, .075, 3, bulge)
    taper = lambda y: 1 - max(0, y - .95) * .42
    cabin = [(-.86, .93), (-.1, 1.45), (.95, 1.47), (1.62, .97)]
    m.prism(paint, cabin, -.8, .8, .07, 3, taper)
    side_glass(m, [(.34, 1.0), (.34, 1.39), (-.08, 1.38), (-.62, 1.0)], taper, .8)
    side_glass(m, [(1.36, 1.02), (.9, 1.39), (.42, 1.39), (.42, 1.0)], taper, .8)
    m.panel('Glass', [(-.7, .99, -.795), (-.6, 1.4, -.2), (.6, 1.4, -.2), (.7, .99, -.795)], .02)
    m.panel('Glass', [(.68, 1.02, 1.575), (.58, 1.41, 1.05), (-.58, 1.41, 1.05), (-.68, 1.02, 1.575)], .02)
    for side in (-1, 1):
        x = side * (half + .002)
        for z in (-.68, .38, 1.12):
            m.box('Black', (x, .74, z), (.012, .42, .012))
        for z in (-.12, .92):
            m.box('Chrome', (x + side * .012, .86, z), (.025, .035, .17), .008)
        m.box('Black', (side * .88, .44, 0), (.05, .08, 1.75), .02)
        m.box('Lamp', (side * .64, .69, nose + .03), (.36, .15, .12), .04, 2)
        m.box('RedLamp', (side * .7, .8, tail - .02), (.3, .17, .08), .03, 2)
        m.box(paint, (side * .92, 1.02, -.56), (.17, .13, .1), .04, 2)
        if checker:
            for i in range(14):
                m.box('Black' if i % 2 else 'White', (x + side * .003, .6, -.84 + i * .125), (.012, .075, .125))
    m.box('Black', (0, .62, nose - .005), (.72, .12, .04), .015)
    m.box('Chrome', (0, .66, nose - .025), (.7, .016, .02))
    m.box('Black', (0, .42, nose - .02), (1.5, .14, .07), .03, 2)
    m.box('Black', (0, .42, tail + .015), (1.5, .14, .07), .03, 2)
    for z in (nose - .06, tail + .055):
        m.box('Cream', (0, .5, z), (.48, .1, .012))
    m.beam('Black', (-.5, 1.0, -.82), (0, 1.12, -.655), .025, .02)
    m.beam('Black', (.1, 1.0, -.82), (.58, 1.12, -.655), .025, .02)
    if roof_sign:
        m.box('White', (0, 1.55, .25), (.52, .17, .2), .04, 2)
        for side in (-1, 1):
            m.text('Black', 'TAXI', 0, 1.55, .25 + side * .105, .1, 0 if side < 0 else 180, .4)
    for z in (-1.3, 1.26):
        for x in (-.76, .76):
            m.wheel(x, .32, z, .32, .22)
    m.box('Void', (0, .38, 0), (1.5, .2, 3.6))
    m.save()


def suv(name, paint):
    m = Model(name, 1024, 45, .6)
    half, nose, tail = .95, -2.2, 2.2
    body = [(nose + .06, .42), (nose, .6), (nose + .02, .98), (nose + .22, 1.1), (-.95, 1.18), (tail - .05, 1.2), (tail, .8), (tail, .45)] + wheel_arch(1.35, .47, .45) + wheel_arch(-1.38, .47, .45)
    m.prism(paint, body, -half, half, .08, 3)
    taper = lambda y: 1 - max(0, y - 1.15) * .22
    m.prism(paint, [(-1.02, 1.12), (-.42, 1.76), (1.85, 1.78), (2.14, 1.14)], -.88, .88, .08, 3, taper)
    for outline in ([(.12, 1.22), (.12, 1.68), (-.38, 1.68), (-.78, 1.22)], [(1.12, 1.22), (1.12, 1.68), (.22, 1.68), (.22, 1.22)], [(1.92, 1.22), (1.72, 1.68), (1.22, 1.68), (1.22, 1.22)]):
        side_glass(m, outline, taper, .88)
    m.panel('Glass', [(-.8, 1.2, -.965), (-.72, 1.7, -.495), (.72, 1.7, -.495), (.8, 1.2, -.965)], .02)
    m.panel('Glass', [(.74, 1.26, 2.095), (.68, 1.7, 1.9), (-.68, 1.7, 1.9), (-.74, 1.26, 2.095)], .02)
    m.box('Black', (0, .82, nose - .005), (.95, .24, .05), .03)
    for i in range(5):
        m.box('Chrome', (-.36 + i * .18, .82, nose - .035), (.03, .2, .02))
    for side in (-1, 1):
        m.box('Lamp', (side * .72, .86, nose + .02), (.34, .2, .1), .04, 2)
        m.box('RedLamp', (side * .82, 1.02, tail - .01), (.16, .36, .07), .03, 2)
        m.box(paint, (side * 1.03, 1.24, -.72), (.2, .17, .12), .05, 2)
        m.box('DarkGrey', (side * .97, .5, 0), (.12, .06, 1.7), .02)
        m.beam('Black', (side * .68, 1.86, -.3), (side * .68, 1.86, 1.7), .04, .04)
        for z in (-.2, .75, 1.6):
            m.beam('Black', (side * .68, 1.74, z), (side * .68, 1.86, z), .04, .04)
        for z in (-.86, .17, 1.17):
            m.box('Black', (side * (half + .002), .88, z), (.012, .5, .012))
        for z in (-.02, 1.):
            m.box('Chrome', (side * (half + .015), 1.06, z), (.025, .04, .18), .008)
    for z in (nose - .03, tail + .03):
        m.box('Black', (0, .56, z), (1.8, .18, .14), .05, 2)
        m.box('Cream', (0, .6, z + (-.08 if z < 0 else .08)), (.48, .1, .012))
    for z in (-1.38, 1.35):
        for x in (-.82, .82):
            m.wheel(x, .41, z, .41, .26)
    m.box('Void', (0, .52, 0), (1.6, .2, 3.8))
    m.save()


def coach():
    m = Model('car', 1024, 40, .8)
    half, nose, tail = 1.25, -4.95, 4.95
    taper = lambda y: 1 if y < 1.7 else 1 - (y - 1.7) * .05
    body = [(nose + .05, .45), (nose - .02, .9), (nose + .12, 1.9), (nose + .45, 3.0), (nose + .8, 3.15), (tail - .15, 3.15), (tail, 2.9), (tail, .5)] + wheel_arch(3.1, .58, .5) + wheel_arch(-3.0, .58, .5)
    m.prism('White', body, -half, half, .1, 3, taper)
    for side in (-1, 1):
        x = side * (half + .008)
        # Vague orange et verte.
        for paint, base in (('Orange', .95), ('Green', 1.2)):
            for i in range(20):
                za, zb = -2.2 + i * .24, -2.2 + (i + 1) * .24
                wave = lambda z: base + math.sin(z * .9) * .13
                c = [(x, wave(za), za), (x, wave(zb), zb), (x, wave(zb) + .2, zb), (x, wave(za) + .2, za)]
                m.panel(paint, c if side < 0 else c[::-1], .015)
        for i in range(7):
            a = 4.65 - i * 1.22
            side_glass(m, [(a, 1.85), (a, 2.8), (a - 1.12, 2.8), (a - 1.12, 1.85)], taper, half)
        for i in range(3):
            m.box('Stone', (x, .72, 1.8 - i * 1.4), (.012, .4, 1.3))
        m.box('Lamp', (side * .92, .95, nose + .02), (.4, .26, .1), .05, 2)
        m.box('RedLamp', (side * 1.05, 1.1, tail), (.2, .5, .06), .03)
        m.beam('Black', (side * 1.2, 2.5, nose + .3), (side * 1.42, 2.3, nose - .02), .05, .05)
        m.box('Black', (side * 1.42, 2.05, nose - .02), (.12, .5, .2), .05, 2)
    m.panel('Glass', [(-1.1, 1.62, nose + .065), (-1.03, 2.85, nose + .39), (1.03, 2.85, nose + .39), (1.1, 1.62, nose + .065)], .03)
    m.panel('Glass', [(1., 2., tail + .01), (1., 2.8, tail + .01), (-1., 2.8, tail + .01), (-1., 2., tail + .01)], .03)
    m.box('Green', (0, 1.4, nose + .02), (2.2, .1, .06), .02)
    for z in (nose, tail):
        m.box('DarkGrey', (0, .55, z), (2.5, .28, .2), .08, 2)
    for i, (paint, h) in enumerate((('Ochre', .4), ('Blue', .5), ('DarkRed', .35), ('Cloth', .55), ('Teal', .4), ('Purple', .45), ('Ochre', .35), ('Leaf', .5))):
        m.box(paint, (-.5 + i % 2 * 1., 3.15 + h / 2, -1.8 + i * .62), (.85, h, .75), .12, 2, (i * 17 % 25 - 12, 0, 0))
    m.box('Cloth', (0, 3.2, 1), (2.1, .12, 6), .04)
    for z in (-3., 3.1):
        for x in (-1.08, 1.08):
            m.wheel(x, .5, z, .5, .3)
    m.box('Void', (0, .6, 0), (2.1, .3, 9))
    m.save()


MODELS = {
    'gbaka': lambda: gbaka('gbaka', 'Blue', 'Yellow', 'On va arriver'),
    'gbaka_b': lambda: gbaka('gbaka_b', 'DeepOrange', 'Green', 'Patience mon frère'),
    'taxi': lambda: sedan('taxi', 'DeepOrange'),
    'woro': lambda: sedan('woro', 'Yellow', True, True),
    'woro_bleu': lambda: sedan('woro_bleu', 'Blue', True, True),
    'woro_vert': lambda: sedan('woro_vert', 'Green', True, True),
    'voiture': lambda: suv('voiture', 'Grey'),
    'voiture_b': lambda: suv('voiture_b', 'Navy'),
    'car': coach,
}
