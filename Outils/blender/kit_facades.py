"""Les huit architectures : travées d'étage, rez-de-chaussée, portes, côtés, tours, coins, corniches et marquises.

Une travée fait 2,6 m de large et un étage de haut ; z = 0 est le nu du mur, la rue est du côté des z négatifs.
a et b : deux fenêtres ; c : porte-fenêtre et balcon ; g : vitrine ; d : entrée ; l : côté ; t et u : étages de tour.
"""
import math

from kit import BAY, GROUND, STOREY, THICK, module

W, H, G, T = BAY, STOREY, GROUND, THICK
SIDES = (-1, 1)


# ---------------------------------------------------------------- Balcons

def deck(m, w, deep, paint='Stone', y=.0, high=.14):
    m.block(paint, 0, y, -deep / 2, w, high, deep, .02)


def glass_rail(m, w, deep, y=.14, high=.95):
    m.block('Guard', 0, y, -deep + .05, w - .06, high - .06, .03)
    for side in SIDES:
        m.block('Guard', side * (w / 2 - .04), y, -deep / 2, .03, high - .06, deep - .1)
        m.block('Steel', side * (w / 2 - .04), y, -deep + .05, .05, high, .05)
        m.block('Steel', side * (w / 2 - .04), y + high - .03, -deep / 2, .06, .04, deep)
    m.block('Steel', 0, y + high - .03, -deep + .05, w, .04, .07)


def iron_rail(m, w, deep, y=.14, high=.95, curls=True, paint='Dark'):
    for at in (.04, high - .03):
        m.block(paint, 0, y + at, -deep + .05, w, .035, .04)
        for side in SIDES:
            m.block(paint, side * (w / 2 - .03), y + at, -deep / 2, .035, .035, deep)
    count = max(4, int(w / .3))
    for i in range(count + 1):
        m.block(paint, -w / 2 + .03 + (w - .06) * i / count, y + .05, -deep + .05, .022, high - .06, .022)
    for side in SIDES:
        for k in range(1, 4):
            m.block(paint, side * (w / 2 - .03), y + .05, -deep * k / 4, .022, high - .06, .022)
    if curls:
        for i in range(count):
            m.ring(paint, -w / 2 + .03 + (w - .06) * (i + .5) / count, y + high * .6, -deep + .05, (w - .06) / count * .42, .02, .02, 10)


def wood_rail(m, w, deep, y=.14, high=.95, paint='Wood'):
    for at in (.08, .36, .64):
        m.block(paint, 0, y + at, -deep + .05, w, .17, .04, .008)
    for side in SIDES:
        m.block(paint, side * (w / 2 - .05), y, -deep + .05, .09, high, .09)
        for at in (.08, .36, .64):
            m.block(paint, side * (w / 2 - .05), y + at, -deep / 2, .04, .17, deep)
    m.block('LightWood', 0, y + high, -deep + .05, w + .04, .05, .14, .01)


def chair(m, x, z, yaw=0., paint='LightWood', y=.14):
    with m.at(x, y, z, yaw):
        m.block(paint, 0, .3, 0, .48, .06, .46, .01)
        m.box('Curtain', (0, .4, 0), (.42, .08, .4), .02)
        m.box(paint, (0, .62, .24), (.48, .5, .05), .01, turn=(0, -14, 0))
        for side in SIDES:
            for z2 in (-.19, .19):
                m.block(paint, side * .2, 0, z2, .045, .32, .045)


def light_deck(m, w, deep, floor, rail, bars=7, thick=.045):
    """Un balcon de haut étage."""
    m.block(floor, 0, 0, -deep / 2, w, .12, deep)
    m.block(rail, 0, .98, -deep + .04, w, .06, .06)
    for i in range(bars + 1):
        for way in SIDES:
            m.quad(rail, [(-w / 2 + (w - thick) * i / bars, .12, -deep + .04), (-w / 2 + (w - thick) * i / bars + thick, .12, -deep + .04), (-w / 2 + (w - thick) * i / bars + thick, .98, -deep + .04), (-w / 2 + (w - thick) * i / bars, .98, -deep + .04)], (0, 0, way))
    for side in SIDES:
        m.block(rail, side * (w / 2 - .03), .98, -deep / 2, .05, .05, deep - .08)


def hedge(m, y, z, count):
    """Des touffes taillées, à huit faces."""
    for i in range(count):
        m.lathe(('Leaf', 'LeafLight', 'LeafDeep')[i % 3], (-W / 2 + W * (i + .5) / count, y, z), [(.3, 0), (.34, .12), (.16, .34)], 5)


def plain(style, wall, glass, frame, cols, slab, extra=None):
    """La travée la plus simple, pour l'arrière des tours et pour tout ce qu'on voit de loin."""
    @module(f'v{style}', W, H)
    def draw(m):
        l, r, b, t = glass
        m.wall(wall, W, H, [(l, r, b, t)], thick=.14, light=True)
        m.glass((l + r) / 2, b, r - l, t - b, .12)
        for i in range(1, cols):
            m.slip(frame, l + (r - l) * i / cols, b, .07, t - b, .1)
        m.band(slab, H - .2, .2, .12)
        if extra:
            m.slip(extra, 0, b - .26, r - l + .2, .18, -.02)


plain(0, 'Main', (-1.14, 1.14, .7, 2.62), 'Dark', 3, 'Trim')
plain(1, 'Main', (-.85, .85, .7, 2.4), 'White', 3, 'Trim', 'Trim')
plain(2, 'Main', (-.7, .7, .8, 2.3), 'Wood', 2, 'Pale', 'Wood')
plain(3, 'Spandrel', (-1.28, 1.28, .34, 2.88), 'Trim', 3, 'Trim')
plain(4, 'Main', (-.85, .85, .7, 2.7), 'Accent', 2, 'Deep')
plain(5, 'Main', (-1.05, 1.05, .75, 2.55), 'LightWood', 3, 'Wood', 'Leaf')
plain(6, 'Main', (-.95, .95, .7, 2.5), 'Dark', 4, 'Deep', 'Stone')
plain(7, 'Main', (-.95, .95, .75, 2.6), 'Gold', 3, 'Trim', 'Accent')


# ---------------------------------------------------------------- 0. Moderne

def slab_line(m, paint='Trim', out=.1, high=.16):
    m.block(paint, 0, H - high, -out / 2 + .05, W, high, out + .1)


@module('a0', W, H)
def modern_a(m):
    m.wall('Main', W, H, [(-.9, .9, .75, 2.4)])
    m.pane(0, .75, 1.8, 1.65, cols=2, frame='Dark', bar=.06)
    m.surround('Trim', 0, .75, 1.8, 1.65, .1, .14, .01)
    for i in range(4):
        m.box('Accent', (0, 2.44 - i * .11, -.3), (1.9, .025, .2), turn=(0, 28, 0))
    for side in SIDES:
        m.block('Dark', side * .93, 2.08, -.2, .03, .42, .4)
    m.block('Deep', 1.2, 0, -.004, .025, H - .16, .01)
    slab_line(m)


@module('b0', W, H)
def modern_b(m):
    m.wall('Main', W, H, [(-1., -.28, .3, 2.55), (.28, 1., .3, 2.55)])
    for side in SIDES:
        m.pane(side * .64, .3, .72, 2.25, cols=1, rows=3, frame='Dark', bar=.055)
        m.block('Trim', side * 1.06, .22, -.05, .1, 2.42, .16, .01)
    m.block('Accent', 0, .16, -.1, .34, 2.6, .28, .015)
    for i in range(6):
        m.block('AccentDeep', 0, .4 + i * .38, -.25, .26, .05, .03)
    m.block('Trim', 0, .16, -.06, 2.24, .1, .2, .01)
    slab_line(m)


@module('c0', W, H)
def modern_c(m):
    m.wall('Main', W, H, [(-1., 1., .12, 2.5)])
    m.pane(0, .12, 2., 2.38, cols=3, frame='Dark', bar=.06)
    m.block('Accent', 0, 2.5, -.06, 2.16, .14, .2, .01)
    deck(m, 2.5, 1.)
    m.block('Trim', 0, -.02, -.98, 2.5, .17, .05)
    glass_rail(m, 2.46, 1.)
    chair(m, -.62, -.5, 200)
    m.lathe('White', (.85, .14, -.45), [(.13, 0), (.19, .34), (.16, .34)], 10)
    m.leaves(.85, .46, -.45, 9, .55, .5, 'Leaf', .05, .9)
    slab_line(m)


@module('g0', W, G)
def modern_ground(m):
    m.wall('Main', W, G, [(-1.2, 1.2, .28, 2.72)])
    m.pane(0, .28, 2.4, 2.44, cols=2, frame='Dark', bar=.07, curtain=False)
    m.block('StoneDeep', 0, 0, -.03, W, .24, .1, .01)
    m.block('Trim', 0, 2.72, -.05, 2.5, .1, .18, .01)
    # Le fond de la vitrine : un présentoir et sa lampe.
    for i in range(3):
        m.block(('Accent', 'Trim', 'AccentPale')[i], -.75 + i * .75, .36, .165, .42, .5 + .22 * (i % 2), .03, .01)
        m.lathe('Bulb', (-.75 + i * .75, 2.3, .15), [(.09, 0), (.1, .06), (.03, .18)], 8)


@module('d0', W, G)
def modern_door(m):
    m.wall('Main', W, G, [(-1.05, 1.05, .02, 2.78)], reveal='Accent')
    for side in SIDES:
        m.pane(side * .5, .1, .98, 2.3, z=.1, cols=1, frame='Dark', bar=.08, curtain=False)
        m.block('Steel', side * .1, .75, .03, .04, 1., .05, .01)
        m.block('Accent', side * 1.14, 0, -.06, .18, 2.9, .2, .015)
        m.lamp(side * 1.14, 1.95, -.24)
    m.pane(0, 2.4, 2.1, .36, z=.1, cols=3, frame='Dark', bar=.05, curtain=False)
    m.block('Accent', 0, 2.78, -.06, 2.46, .14, .2, .015)
    m.block('Rubber', 0, .02, -.45, 1.7, .025, .7)


@module('l0', W, H)
def modern_side(m):
    m.wall('Main', W, H, [(-.5, .5, .85, 2.3)])
    m.pane(0, .85, 1., 1.45, frame='Dark', curtain=False)
    m.block('Trim', 0, .77, -.05, 1.16, .08, .16)
    slab_line(m)


@module('t0', W, H)
def modern_tower(m):
    m.wall('Main', W, H, [(-1.14, 1.14, .7, 2.62)], thick=.14, light=True)
    m.light_pane(0, .7, 2.28, 1.92, cols=3, frame='Dark')
    m.band('Trim', H - .2, .2, .16)


@module('u0', W, H)
def modern_tower_balcony(m):
    m.wall('Main', W, H, [(-1.14, 1.14, .12, 2.62)], thick=.14, light=True)
    m.light_pane(0, .12, 2.28, 2.5, cols=3, frame='Dark')
    m.block('Trim', 0, 0, -.42, W, .14, .85)
    m.block('Guard', 0, .14, -.8, W, .86, .03)
    m.block('Steel', 0, 1., -.8, W, .05, .07)
    m.block('Main', -W / 2 + .05, .14, -.4, .1, H - .14, .78)


@module('coin0', .36, H)
def modern_corner(m):
    m.block('Main', 0, 0, .16, .4, H, .4, .025)
    m.block('Trim', 0, H - .16, .14, .5, .16, .5, .01)


@module('corniche0', W, .75)
def modern_top(m):
    m.block('Main', 0, 0, .1, W, .6, .2)
    m.block('Trim', 0, .6, .08, W, .1, .36, .015)
    m.block('Steel', 0, .95, .1, W, .04, .04)
    for side in SIDES:
        m.block('Steel', side * .85, .7, .1, .035, .26, .035)


# ---------------------------------------------------------------- 1. Colonial

def dentils(m, y, out=.14, count=9, paint='Trim'):
    for i in range(count):
        m.block(paint, -W / 2 + W * (i + .5) / count, y, -out / 2, W / count * .55, .1, out)


def belt(m, y, paint='Trim'):
    """Une corniche moulurée."""
    m.prism(paint, [(.05, y), (-.05, y), (-.08, y + .05), (-.08, y + .09), (-.17, y + .14), (-.19, y + .2), (.05, y + .2)], -W / 2, W / 2)


@module('a1', W, H)
def colonial_a(m):
    m.wall('Main', W, H, [(-.55, .55, .75, 2.62)])
    m.spandrels('Main', 0, 2.1, .55, .46, 2.62)
    m.pane(0, .75, 1.1, 1.35, cols=2, rows=3, frame='White', bar=.07)
    m.fanlight('White', 0, 2.1, .55, .46)
    for side in SIDES:
        m.block('Trim', side * .62, .75, -.04, .13, 1.38, .1, .01)
        m.louver('Accent', side * .97, .75, .5, 1.34)
    m.arc('Trim', 0, 2.1, .56, .47, .15, -.09, .01, 9, .04)
    m.front('Trim', [(-.08, 2.52), (-.12, 2.84), (.12, 2.84), (.08, 2.52)], -.15, .01)
    m.block('Trim', 0, .64, -.07, 1.5, .11, .22, .02)
    for side in SIDES:
        m.prism('Trim', [(0, .64), (-.13, .64), (-.03, .44), (0, .42)], side * .55 - .05, side * .55 + .05)
    belt(m, H - .2)
    dentils(m, H - .3)


@module('b1', W, H)
def colonial_b(m):
    m.wall('Main', W, H, [(-.95, -.15, .75, 2.5), (.15, .95, .75, 2.5)])
    for side in SIDES:
        x = side * .55
        m.spandrels('Main', x, 2.1, .4, .36, 2.5)
        m.pane(x, .75, .8, 1.35, cols=2, rows=3, frame='White', bar=.06)
        m.fanlight('White', x, 2.1, .4, .36, rays=4)
        m.arc('Trim', x, 2.1, .41, .37, .12, -.08, .01, 8, .04)
        m.block('Trim', side * 1.02, .75, -.04, .12, 1.35, .1, .01)
    m.lathe('White', (0, .75, -.06), [(.13, 0), (.13, .07), (.09, .12), (.08, 1.12), (.13, 1.22), (.13, 1.34)], 12)
    m.block('Trim', 0, .63, -.08, 2.3, .12, .24, .02)
    m.planter(0, .76, -.3, 1.6, 'Accent', .2, .22)
    belt(m, H - .2)
    dentils(m, H - .3)


@module('c1', W, H)
def colonial_c(m):
    m.wall('Main', W, H, [(-.62, .62, .12, 2.68)])
    m.spandrels('Main', 0, 2.2, .62, .48, 2.68)
    m.pane(0, .12, 1.24, 2.08, cols=2, rows=4, frame='White', bar=.08)
    m.fanlight('White', 0, 2.2, .62, .48)
    m.arc('Trim', 0, 2.2, .63, .49, .15, -.09, .01, 9, .04)
    for side in SIDES:
        m.block('Trim', side * .69, .12, -.04, .13, 2.08, .1, .01)
        m.louver('Accent', side * 1.02, .14, .46, 2.04, count=14)
        m.prism('Trim', [(0, 0), (-.6, 0), (-.5, -.1), (-.12, -.16), (-.05, -.4), (0, -.42)], side * .8 - .07, side * .8 + .07)
    deck(m, 2.3, .8, 'Trim')
    iron_rail(m, 2.24, .8)
    belt(m, H - .2)


@module('g1', W, G)
def colonial_ground(m):
    m.wall('Main', W, G, [(-.95, .95, .6, 2.78)])
    m.spandrels('Main', 0, 2.3, .95, .46, 2.78)
    m.pane(0, .6, 1.9, 1.7, cols=3, rows=2, frame='White', bar=.08)
    m.fanlight('White', 0, 2.3, .95, .46, rays=7)
    m.arc('Trim', 0, 2.3, .96, .47, .17, -.1, .01, 11, .04)
    m.front('Trim', [(-.09, 2.73), (-.13, 3.05), (.13, 3.05), (.09, 2.73)], -.16, .01)
    m.block('Stone', 0, 0, -.05, W, .42, .14, .02)
    m.block('Trim', 0, .48, -.08, 2.2, .12, .24, .02)
    for side in SIDES:
        m.block('Trim', side * 1.03, .6, -.04, .14, 1.72, .1, .01)
        m.block('Pale', side * 1.24, .42, -.03, .1, 2.2, .08, .01)
        m.block('Trim', side * 1.24, 2.62, -.05, .12, .12, .14, .01)


@module('d1', W, G)
def colonial_door(m):
    m.wall('Main', W, G, [(-.9, .9, .02, 2.8)])
    m.spandrels('Main', 0, 2.3, .9, .5, 2.8)
    for side in SIDES:
        x = side * .45
        m.block('Wood', x, .05, .1, .88, 2.24, .07)
        for y, h in ((.18, .55), (.85, 1.3)):
            m.block('WoodDeep', x, y, .075, .62, h, .05)
            m.block('Wood', x, y + .07, .05, .46, h - .14, .05, .02)
        m.lathe('Gold', (side * .09, 1.06, .03), [(.02, -.0), (.05, .03), (.05, .07), (.02, .1)], 8)
        # Deux colonnes encadrent l'entrée.
        m.lathe('White', (side * 1.12, 0, -.16), [(.2, 0), (.2, .14), (.15, .2), (.14, .3), (.115, 2.55), (.16, 2.64), (.2, 2.7), (.2, 2.84)], 16)
        m.lamp(side * .99, 1.9, -.34, 'Gold')
    m.fanlight('White', 0, 2.3, .9, .5, z=.07, rays=7)
    m.block('White', 0, 2.84, -.17, 2.7, .2, .42, .015)
    m.block('Stone', 0, 0, -.35, 2.1, .07, .6, .01)


@module('l1', W, H)
def colonial_side(m):
    m.wall('Main', W, H, [(-.42, .42, .8, 2.3)])
    m.pane(0, .8, .84, 1.5, cols=2, rows=3, frame='White', bar=.06, curtain=False)
    for side in SIDES:
        m.block('Accent', side * .66, .8, -.03, .42, 1.5, .05)
    m.block('Trim', 0, .7, -.05, 1., .1, .16)
    m.block('Trim', 0, 2.3, -.05, 1., .12, .14)
    m.block('Trim', 0, H - .2, -.06, W, .2, .2)


@module('t1', W, H)
def colonial_tower(m):
    m.wall('Main', W, H, [(-1., -.15, .7, 2.4), (.15, 1., .7, 2.4)], thick=.14, light=True)
    for side in SIDES:
        m.light_pane(side * .575, .7, .85, 1.7, cols=2, rows=2, frame='White')
        m.band('Trim', 2.4, .16, .1, side * .575, 1.02)
    m.band('Trim', .58, .12, .12, 0, 2.3)
    m.band('Trim', H - .2, .2, .18)


@module('u1', W, H)
def colonial_tower_balcony(m):
    m.wall('Main', W, H, [(-.6, .6, .12, 2.5)], thick=.14, light=True)
    m.light_pane(0, .12, 1.2, 2.38, cols=2, rows=3, frame='White')
    m.band('Trim', 2.5, .18, .14, 0, 1.5)
    for side in SIDES:
        m.slip('Accent', side * .9, .12, .48, 2.36, -.03)
    light_deck(m, 2.3, .7, 'Trim', 'Dark')
    m.band('Trim', H - .2, .2, .18)


@module('coin1', .36, H)
def colonial_corner(m):
    m.block('Main', 0, 0, .17, .34, H, .38)
    for i in range(6):
        wide = .5 if i % 2 else .4
        m.block('Trim', 0, .04 + i * .49, .15, wide, .43, wide, .025)
    m.block('Trim', 0, H - .2, .13, .56, .2, .56, .02)


@module('corniche1', W, .9)
def colonial_top(m):
    m.prism('Trim', [(.25, 0), (-.1, 0), (-.14, .06), (-.3, .12), (-.32, .2), (.25, .2)], -W / 2, W / 2)
    for i in range(7):
        m.lathe('White', (-W / 2 + W * (i + .5) / 7, .2, .02), [(.05, 0), (.04, .06), (.075, .18), (.035, .36), (.055, .46)], 8)
    m.block('White', 0, .66, .02, W, .1, .24, .015)
    m.block('White', -W / 2, .2, .02, .2, .6, .24, .015)


# ---------------------------------------------------------------- 2. Sahel

def toron(m, x, y, out=.42, radius=.055):
    """Un bois qui dépasse du mur de terre."""
    m.lathe('Wood', (x, y, -out), [(radius, 0), (radius * 1.05, out + .1)], 7, 'z')
    m.lathe('LightWood', (x, y, -out - .004), [(radius * .8, 0), (radius * .8, .006)], 7, 'z')


def triangles(m, y, size=.2, count=7, paint='Pale', out=.045, flip=False):
    each = 2.2 / count
    for i in range(count):
        x = -1.1 + each * (i + .5)
        peak = [(x - each * .42, y), (x, y + size), (x + each * .42, y)]
        m.front(paint, [(a, 2 * y + size - b) for a, b in peak] if flip else peak, -out, .01)


def lattice(m, x, y, w, h, z=.03, step=.16, paint='Wood'):
    """Un moucharabieh."""
    count = int((w + h) / step)
    for i in range(1, count):
        for way in SIDES:
            a = i * step
            sx, sy = max(0, a - h), min(h, a)
            ex, ey = min(w, a), max(0, a - w)
            if way > 0:
                m.beam(paint, (x - w / 2 + sx, y + sy, z), (x - w / 2 + ex, y + ey, z), .03, .03)
            else:
                m.beam(paint, (x + w / 2 - sx, y + sy, z + .02), (x + w / 2 - ex, y + ey, z + .02), .03, .03)
    m.surround(paint, x, y, w - .1, h, .06, .06, .01, False)


@module('a2', W, H)
def sahel_a(m):
    m.wall('Main', W, H, [(-.45, .45, .9, 2.15)])
    m.pane(0, .9, .9, 1.25, z=.15, cols=2, frame='Wood', bar=.07)
    lattice(m, 0, .9, .9, .62, .1)
    m.block('Wood', 0, 2.15, -.05, 1.3, .15, .2, .03)
    m.block('Pale', 0, .78, -.05, 1.14, .1, .16, .03)
    for x in (-.95, 0, .95):
        toron(m, x, 2.72)
    triangles(m, .25, .26)
    m.prism('Main', [(0, 0), (-.16, 0), (-.1, 2.5), (0, 2.8)], -1.34, -1.02, .05, 2)


@module('b2', W, H)
def sahel_b(m):
    m.wall('Main', W, H, [(-.98, -.48, .7, 2.3), (-.25, .25, .7, 2.3), (.48, .98, .7, 2.3)])
    for i, x in enumerate((-.73, 0, .73)):
        m.pane(x, .7, .5, 1.6, z=.15, cols=1, rows=2, frame='Wood', bar=.06, curtain=False)
        lattice(m, x, .7, .5, .75, .1, .17)
        m.front('Pale', [(x - .34, 2.34), (x, 2.68), (x + .34, 2.34)], -.06, .01)
        m.front('Accent', [(x - .17, 2.38), (x, 2.56), (x + .17, 2.38)], -.085, -.05)
    m.block('Pale', 0, .56, -.06, 2.2, .12, .2, .03)
    for x in (-1.15, -.37, .37, 1.15):
        toron(m, x, 2.84, .34)


@module('c2', W, H)
def sahel_c(m):
    m.wall('Main', W, H, [(-.6, .6, .15, 2.35)])
    m.pane(0, .15, 1.2, 2.2, z=.15, cols=2, frame='Wood', bar=.08)
    # Une loggia de bois ajouré, sur ses poutres.
    deck(m, 1.9, .75, 'Wood', high=.12)
    for x in (-.75, 0, .75):
        m.beam('WoodDeep', (x, -.05, .1), (x, -.05, -.82), .1, .1)
    for side in SIDES:
        for z in (-.7, -.06):
            m.block('Wood', side * .9, .12, z, .09, 2.2, .09, .01)
        m.block('Wood', side * .9, .95, -.38, .07, .08, .7)
    with m.at(0, 0, -.72):
        lattice(m, 0, .16, 1.76, .78, 0, .17, 'LightWood')
    m.block('Wood', 0, .95, -.72, 1.9, .08, .1, .01)
    m.block('Wood', 0, 2.2, -.72, 1.9, .12, .1, .01)
    m.prism('Main', [(.0, 2.72), (-.92, 2.34), (-.92, 2.26), (0, 2.56)], -1.06, 1.06, .02)
    for x in (-1.15, 1.15):
        toron(m, x, 2.72)


@module('g2', W, G)
def sahel_ground(m):
    m.wall('Main', W, G, [(-.8, .8, .75, 2.55)])
    outline = m.arch(1.6, 1.8, .55, 6, 0, .75)
    for side in SIDES:
        half = [(x, y) for x, y in outline if x * side >= -.001 and y > 1.6]
        half.sort(key=lambda p: p[1])
        for (ax, ay), (bx, by) in zip(half, half[1:]):
            m.quad('Main', [(ax, ay, 0), (side * .8, ay, 0), (side * .8, by, 0), (bx, by, 0)], (0, 0, -1))
            m.quad('Main', [(ax, ay, 0), (bx, by, 0), (bx, by, T), (ax, ay, T)], (-side, -.5, 0))
    m.pane(0, .75, 1.6, 1.8, z=.14, cols=2, rows=2, frame='Wood', bar=.08)
    m.block('Pale', 0, .62, -.08, 1.9, .13, .24, .04)
    triangles(m, .12, .32, 8, 'Trim')
    for x in (-1.05, 0, 1.05):
        toron(m, x, 2.95)
    m.prism('Main', [(0, 0), (-.24, 0), (-.16, 3.2), (0, 3.6)], -1.36, -1.02, .06, 2)


@module('d2', W, G)
def sahel_door(m):
    m.wall('Main', W, G, [(-.85, .85, .02, 2.6)])
    for side in SIDES:
        m.block('Wood', side * .42, .04, .09, .82, 2.5, .08, .01)
        for row in range(5):
            m.block('WoodDeep', side * .42, .3 + row * .48, .04, .78, .07, .04)
            for k in range(3):
                m.lathe('Gold', (side * .42 + (k - 1) * .24, .52 + row * .48, .03), [(.045, .02), (.03, -.01), (.006, -.02)], 7, 'z')
        m.ring('Gold', side * .14, 1.15, 0, .09, .022, .03)
        # Les piliers de terre de l'entrée, en pain de sucre.
        m.lathe('Main', (side * 1.14, 0, -.12), [(.3, 0), (.26, 1.5), (.2, 2.9), (.12, 3.45), (.02, 3.7)], 14)
        toron(m, side * 1.14, 2.35, .5)
        toron(m, side * 1.14, 1.3, .55)
    m.block('Wood', 0, 2.6, -.08, 1.9, .2, .3, .03)
    triangles(m, 2.92, .3, 7, 'Trim', .05)
    m.block('Stone', 0, 0, -.4, 1.9, .07, .7, .02)


@module('l2', W, H)
def sahel_side(m):
    m.wall('Main', W, H, [(-.32, .32, 1., 2.05)])
    m.pane(0, 1., .64, 1.05, z=.15, cols=1, rows=2, frame='Wood', curtain=False)
    m.block('Wood', 0, 2.05, -.04, 1., .13, .16)
    for x in (-.95, .95):
        toron(m, x, 2.7, .36)


@module('t2', W, H)
def sahel_tower(m):
    m.wall('Main', W, H, [(-.95, -.15, .75, 2.3), (.15, .95, .75, 2.3)], thick=.14, light=True)
    for side in SIDES:
        m.light_pane(side * .55, .75, .8, 1.55, cols=2, frame='Wood')
        m.band('Wood', 2.3, .13, .12, side * .55, 1.)
        m.quad('Pale', [(side * .55 - .3, 2.5, -.03), (side * .55, 2.8, -.03), (side * .55 + .3, 2.5, -.03)], (0, 0, -1))
    for x in (-1.2, 0):
        m.block('Wood', x, 2.66, -.2, .11, .11, .4)


@module('u2', W, H)
def sahel_tower_balcony(m):
    m.wall('Main', W, H, [(-.7, .7, .12, 2.4)], thick=.14, light=True)
    m.light_pane(0, .12, 1.4, 2.28, cols=2, frame='Wood')
    m.band('Wood', 2.4, .15, .14, 0, 1.8)
    light_deck(m, 2., .7, 'Wood', 'Wood', 5, .09)
    for x in (-1.15, 1.15):
        m.block('Wood', x, 2.7, -.2, .11, .11, .4)


@module('coin2', .36, H)
def sahel_corner(m):
    m.lathe('Main', (0, 0, .16), [(.34, 0), (.3, H)], 16)
    for y in (.8, 2.3):
        toron(m, 0, y, .36)


@module('corniche2', W, 1.1)
def sahel_top(m):
    m.block('Main', 0, 0, .1, W, .5, .26, .05, 2)
    for i in range(3):
        x = -W / 2 + W * (i + .5) / 3
        m.lathe('Main', (x, .42, .08), [(.24, 0), (.2, .22), (.12, .48), (.03, .66)], 10)
    for i in range(6):
        m.front('Pale', [(-W / 2 + W * (i + .15) / 6, .14), (-W / 2 + W * (i + .5) / 6, .38), (-W / 2 + W * (i + .85) / 6, .14)], -.07, 0)


# ---------------------------------------------------------------- 3. Verre

def curtain_wall(m, cols, rows, y0=.3, y1=H, out=.07, paint='Trim', z=.04, tilt=True):
    for i in range(cols):
        for j in range(rows):
            w, h = W / cols, (y1 - y0) / rows
            m.glass(-W / 2 + w * (i + .5), y0 + h * j, w, h, z)
    for i in range(cols + 1):
        if i < cols:
            m.block(paint, -W / 2 + W * i / cols, y0, z - out / 2, .05, y1 - y0, out)
    for j in range(1, rows):
        m.block(paint, 0, y0 + (y1 - y0) * j / rows - .02, z - out / 4, W, .04, out / 2)


def spandrel(m, high=.32, paint='Spandrel'):
    m.quad(paint, [(-W / 2, 0, .02), (W / 2, 0, .02), (W / 2, high, .02), (-W / 2, high, .02)], (0, 0, -1))
    for y in (0, high - .05):
        m.block('Trim', 0, y, -.03, W, .05, .12)


@module('a3', W, H)
def glass_a(m):
    spandrel(m)
    curtain_wall(m, 3, 2)
    m.block('Accent', -W / 2, 0, -.14, .07, H, .3, .008)
    # Un battant entrouvert, et la lumière d'un bureau derrière.
    m.box('Glass', (.43, .98, -.06), (.8, 1.2, .03), turn=(0, 9, 0))
    for side in SIDES:
        m.box('Steel', (.43 + side * .42, .98, -.07), (.04, 1.26, .05), turn=(0, 9, 0))
    m.box('Steel', (.43, .37, .04), (.84, .04, .05))
    m.box('Steel', (.43, 1.6, -.16), (.84, .04, .05))


@module('b3', W, H)
def glass_b(m):
    spandrel(m)
    curtain_wall(m, 2, 3)
    for side in SIDES:
        m.beam('Accent', (side * W / 2, .16, -.1), (0, H - .1, -.1), .11, .11, .01)
    m.lathe('Steel', (0, H - .14, -.18), [(.13, 0), (.13, .12)], 12, 'z')
    m.lathe('Steel', (-W / 2, .16, -.18), [(.13, 0), (.13, .12)], 12, 'z')


@module('c3', W, H)
def glass_c(m):
    spandrel(m)
    m.glass(0, .3, W, H - .3, .2)
    for i in range(4):
        m.block('Trim', -W / 2 + W * i / 4, .3, .17, .05, H - .3, .08)
    deck(m, W - .1, .9, 'Trim', high=.16)
    glass_rail(m, W - .14, .9, .16, 1.)
    m.planter(-.55, .16, -.55, 1.1, 'Accent', .3, .32, False)
    m.leaves(-.55, .6, -.55, 8, .5, .4, 'LeafLight', .05, .9)
    m.block('Accent', W / 2 - .04, 0, -.3, .07, H, .62, .01)


@module('g3', W, G)
def glass_ground(m):
    m.block('StoneDeep', 0, 0, -.02, W, .14, .2, .01)
    for i in range(2):
        m.glass(-W / 4 + i * W / 2, .14, W / 2, 2.7, .05)
        m.glass(-W / 4 + i * W / 2, 2.9, W / 2, G - 2.9, .05)
    for x in (-W / 2, 0):
        m.block('Trim', x, .1, -.1, .06, G - .1, .3, .01)
        for y in (.6, 1.5, 2.4):
            for side in SIDES:
                m.beam('Steel', (x, y, -.02), (x + side * .16, y + .1, .03), .025, .025)
                m.lathe('Steel', (x + side * .16, y + .1, .02), [(.035, -.02), (.035, .03)], 7, 'z')
    m.block('Trim', 0, 2.82, -.06, W, .1, .22, .01)


@module('d3', W, G)
def glass_door(m):
    """Un tambour tournant."""
    m.block('StoneDeep', 0, 0, -.02, W, .05, .2)
    for side in SIDES:
        m.glass(side * 1.13, .05, .34, 2.7, .05)
        m.block('Trim', side * W / 2, .05, -.1, .06, G - .05, .3, .01)
    m.glass(0, 2.9, W, G - 2.9, .05)
    points = 16
    for i in range(points):
        a, b = 2 * math.pi * i / points, 2 * math.pi * (i + 1) / points
        mid = (a + b) / 2
        if abs(math.sin(mid)) < .8 or math.sin(mid) > 0:
            m.quad('Glass', [(math.cos(a) * .95, .08, math.sin(a) * .95 - .1), (math.cos(b) * .95, .08, math.sin(b) * .95 - .1), (math.cos(b) * .95, 2.5, math.sin(b) * .95 - .1), (math.cos(a) * .95, 2.5, math.sin(a) * .95 - .1)], (math.cos(mid), 0, math.sin(mid)))
    m.lathe('Gold', (0, 2.5, -.1), [(1., 0), (1.04, .05), (1.04, .3), (1., .35)], 24)
    m.lathe('Steel', (0, .02, -.1), [(1.02, 0), (1.02, .06)], 24)
    for a in (25, 115, 205, 295):
        with m.at(0, 0, -.1, a):
            m.block('Guard', .46, .1, 0, .86, 2.36, .03)
            m.block('Gold', .9, .1, 0, .05, 2.36, .06)
            m.block('Gold', .46, 1.05, -.04, .7, .05, .05)
    m.block('Trim', 0, 2.82, -.06, W, .1, .22, .01)


@module('l3', W, H)
def glass_side(m):
    spandrel(m, .3)
    curtain_wall(m, 2, 1, .3, H, .07)


@module('t3', W, H)
def glass_tower(m):
    spandrel(m, .34)
    curtain_wall(m, 2, 2, .34, H, .07)


@module('u3', W, H)
def glass_tower_fin(m):
    spandrel(m, .34, 'Accent')
    curtain_wall(m, 3, 1, .34, H, .07)
    m.block('Accent', -W / 2, 0, -.16, .08, H, .34)
    m.block('Bulb', -W / 2, 0, -.34, .05, H, .03)


@module('coin3', .36, H)
def glass_corner(m):
    m.block('Trim', 0, 0, .17, .4, H, .4, .02)
    m.block('Accent', 0, 0, -.06, .1, H, .1, .01)


@module('corniche3', W, .8)
def glass_top(m):
    m.block('Trim', 0, 0, .05, W, .22, .3, .01)
    m.block('Guard', 0, .22, .05, W - .05, .62, .03)
    m.block('Steel', 0, .84, .05, W, .05, .08)
    m.block('Steel', -W / 2, .22, .05, .05, .64, .06)


# ---------------------------------------------------------------- 4. Cubes : des conteneurs

def casting(m, x, y, z=.06):
    """Le coin moulé d'un conteneur."""
    m.block('Dark', x, y, z, .17, .13, .24, .015)
    m.block('Rubber', x, y + .04, z - .125, .07, .05, .01)


def frame4(m, high=H):
    m.block('Deep', 0, 0, .02, W, .16, .12)
    m.block('Deep', 0, high - .14, .02, W, .14, .12)


def holed_sheet(m, holes, high=H):
    """Tôle autour des ouvertures : une ouverture pleine hauteur de tôle, entre deux bandes."""
    l, r, b, t = holes
    m.corrugated('Main', -W / 2, l, .16, high - .14)
    m.corrugated('Main', r, W / 2, .16, high - .14)
    m.corrugated('Main', l, r, .16, b)
    m.corrugated('Main', l, r, t, high - .14)
    for x, side in ((l, 1), (r, -1)):
        m.quad('Deep', [(x, b, -.05), (x, t, -.05), (x, t, T), (x, b, T)], (side, 0, 0))
    m.quad('Deep', [(l, t, -.05), (r, t, -.05), (r, t, T), (l, t, T)], (0, -1, 0))
    m.quad('Deep', [(l, b, -.05), (r, b, -.05), (r, b, T), (l, b, T)], (0, 1, 0))


@module('a4', W, H)
def cube_a(m):
    frame4(m)
    holed_sheet(m, (-.8, .8, .8, 2.35))
    m.pane(0, .8, 1.6, 1.55, z=.1, cols=2, frame='Dark', bar=.07)
    m.surround('Accent', 0, .8, 1.6, 1.55, .09, .16, .01, False)
    m.block('Accent', 0, .71, -.08, 1.78, .09, .2, .01)
    # Le volet de tôle relevé fait de l'ombre.
    m.box('Main', (0, 2.52, -.42), (1.7, .05, .8), .01, turn=(0, -14, 0))
    for side in SIDES:
        m.beam('Steel', (side * .8, 1.9, -.06), (side * .8, 2.44, -.74), .03, .03)


@module('b4', W, H)
def cube_b(m):
    frame4(m)
    holed_sheet(m, (-.95, .95, .3, 2.6))
    m.pane(0, .3, 1.9, 2.3, z=.1, cols=4, rows=3, frame='Dark', bar=.06, curtain=False)
    for side in SIDES:
        # Les portes du conteneur, rabattues contre la tôle.
        m.block('Accent', side * 1.14, .26, -.09, .32, 2.4, .06, .01)
        for x in (.05, -.07):
            m.lathe('Steel', (side * 1.14 + x, .3, -.14), [(.018, 0), (.018, 2.3)], 6)
        m.block('Steel', side * 1.14, 1.2, -.15, .22, .05, .04)


@module('c4', W, H)
def cube_c(m):
    frame4(m)
    holed_sheet(m, (-.85, .85, .16, 2.5))
    m.pane(0, .16, 1.7, 2.34, z=.1, cols=2, frame='Accent', bar=.09)
    deck(m, 2.5, 1.05, 'Dark', high=.1)
    for i in range(8):
        m.block('Steel', 0, .1, -.1 - i * .125, 2.4, .02, .05)
    for side in SIDES:
        m.beam('Dark', (side * 1.1, 0, -.95), (side * 1.1, -.65, 0), .07, .07)
    iron_rail(m, 2.46, 1.05, .1, 1., False, 'Accent')
    chair(m, .6, -.5, 160, 'Steel', .12)
    m.planter(-.7, .12, -.8, .8, 'LightWood', .25, .28)


@module('g4', W, G)
def cube_ground(m):
    frame4(m, G)
    holed_sheet(m, (-1.05, 1.05, .5, 2.68), G)
    m.pane(0, .5, 2.1, 2.18, z=.1, cols=3, frame='Dark', bar=.07, curtain=False)
    m.surround('Accent', 0, .5, 2.1, 2.18, .09, .16, .01, False)
    m.block('LightWood', 0, .38, -.2, 2.3, .09, .5, .015)
    for side in SIDES:
        m.beam('Steel', (side * .9, .4, -.4), (side * .9, .12, 0), .04, .04)


@module('d4', W, G)
def cube_door(m):
    frame4(m, G)
    holed_sheet(m, (-.95, .95, .05, 2.72), G)
    for side in SIDES:
        m.pane(side * .46, .08, .9, 2.6, z=.08, cols=1, frame='Accent', bar=.1, curtain=False)
        m.lathe('Steel', (side * .1, .9, .02), [(.022, 0), (.022, .9)], 7)
        m.block('Accent', side * 1.08, .05, -.08, .18, 2.8, .2, .01)
        m.lamp(side * 1.08, 2.1, -.28)
    m.block('Accent', 0, 2.72, -.08, 2.34, .16, .2, .01)
    for i in range(6):
        m.block('Steel', 0, .05, -.15 - i * .12, 1.8, .03, .06)


@module('l4', W, H)
def cube_side(m):
    frame4(m)
    m.corrugated('Main', -W / 2, W / 2, .16, H - .14, .33)
    m.block('Dark', 0, .95, -.05, .9, .9, .1)
    m.glass(0, 1.02, .76, .76, -.105)


@module('t4', W, H)
def cube_tower(m):
    m.corrugated('Main', -W / 2, -.8, .16, H - .14, .25)
    m.corrugated('Main', .8, W / 2, .16, H - .14, .25)
    m.slip('Main', 0, .16, 1.6, .54, 0)
    m.light_pane(0, .7, 1.6, H - .84, z=-.02, cols=2, frame='Accent')
    m.band('Deep', 0, .16, .05)
    m.band('Deep', H - .14, .14, .05)


@module('u4', W, H)
def cube_tower_balcony(m):
    m.corrugated('Main', -W / 2, -.9, .16, H - .14, .25)
    m.corrugated('Main', .9, W / 2, .16, H - .14, .25)
    m.light_pane(0, .16, 1.8, H - .3, z=-.02, cols=2, frame='Dark')
    m.band('Deep', 0, .16, .05)
    m.band('Deep', H - .14, .14, .05)
    light_deck(m, 2.4, .8, 'Dark', 'Accent')


@module('coin4', .36, H)
def cube_corner(m):
    m.block('Deep', 0, 0, .14, .26, H, .34, .01)
    casting(m, 0, 0, .1)
    casting(m, 0, H - .13, .1)


@module('corniche4', W, .8)
def cube_top(m):
    m.block('Dark', 0, 0, .06, W, .1, .24, .01)
    for i in range(4):
        m.block('Accent', -W / 2 + W * i / 4, .1, .06, .04, .75, .04)
    for y in (.42, .82):
        m.block('Accent', 0, y, .06, W, .04, .04)


# ---------------------------------------------------------------- 5. Jardin : bois, bambou et plantes

def boards(m, holes=(), high=H, rows=None):
    """Un bardage posé à l'horizontale, autour des ouvertures."""
    m.wall('Main', W, high, holes)
    rows = rows or round(high / .28)
    for i in range(rows):
        y, h = high * i / rows, high / rows
        spans = [(-W / 2, W / 2)]
        for l, r, b, t in holes:
            if b - .02 < y + h * .9 and t + .02 > y:
                spans = [s for a, c in spans for s in ((a, min(c, l - .1)), (max(a, r + .1), c)) if s[1] - s[0] > .05]
        for a, c in spans:
            tone = 'Main' if (i * 7 + int(a * 10)) % 3 else 'Deep'
            m.prism(tone, [(.02, y + .01), (-.045, y + .01), (-.02, y + h - .015), (.02, y + h - .015)], a + .004, c - .004)


@module('a5', W, H)
def garden_a(m):
    boards(m, [(-.75, .75, .8, 2.3)])
    m.pane(0, .8, 1.5, 1.5, cols=2, rows=2, frame='LightWood', bar=.08)
    m.surround('Wood', 0, .8, 1.5, 1.5, .1, .12, .012, False)
    m.planter(0, .46, -.26, 1.9, 'Wood', .3, .4)
    for x in (-.8, -.5, -.1, .35, .75):
        m.vine(x, .44, -.46, m.dice.uniform(.3, .7))
    # Le store de bambou à moitié roulé.
    for i in range(6):
        m.block('Thatch', 0, 2.22 - i * .055, .05, 1.34, .045, .02)
    m.lathe('ThatchDeep', (-.67, 1.9, .05), [(.05, 0), (.05, 1.34)], 8, 'x')
    m.block('Wood', 0, H - .14, -.05, W, .14, .2, .015)


@module('b5', W, H)
def garden_b(m):
    boards(m, [(-1., 1., .35, 2.55)])
    m.pane(0, .35, 2., 2.2, cols=3, frame='LightWood', bar=.09)
    for i in range(9):
        x = -1. + .25 * i
        if abs(x) > .3:
            m.lathe('Thatch', (x, .1, -.16), [(.035, 0), (.035, 1.2), (.042, 1.21), (.035, 1.22), (.035, 2.75)], 7)
    m.block('Wood', 0, 2.7, -.12, W, .12, .26, .015)
    m.block('Wood', 0, .08, -.12, W, .1, .26, .015)
    for x in (-1.1, -.85, .8, 1.1):
        m.vine(x, 2.68, -.26, m.dice.uniform(.5, 1.1))
    m.block('Wood', 0, H - .14, -.05, W, .14, .2, .015)


@module('c5', W, H)
def garden_c(m):
    boards(m, [(-.85, .85, .12, 2.45)])
    m.pane(0, .12, 1.7, 2.33, cols=2, frame='LightWood', bar=.1)
    deck(m, 2.5, 1.1, 'Wood')
    for i in range(7):
        m.block('LightWood', 0, .14, -.12 - i * .155, 2.46, .02, .135)
    wood_rail(m, 2.46, 1.1)
    m.planter(0, .8, -1.2, 2.2, 'LightWood', .22, .24)
    for x in (-1., -.6, -.2, .3, .7, 1.):
        m.vine(x, .82, -1.32, m.dice.uniform(.4, .9))
    chair(m, .55, -.5, 170)
    m.block('Wood', 0, H - .14, -.05, W, .14, .2, .015)


@module('g5', W, G)
def garden_ground(m):
    boards(m, [(-1.1, 1.1, .55, 2.7)], G, 14)
    m.pane(0, .55, 2.2, 2.15, cols=4, frame='LightWood', bar=.09, curtain=False)
    m.surround('Wood', 0, .55, 2.2, 2.15, .1, .12, .012, False)
    m.planter(0, .1, -.3, 2.3, 'Wood', .34, .44)


@module('d5', W, G)
def garden_door(m):
    boards(m, [(-1., 1., .02, 2.75)], G, 14)
    for side in SIDES:
        x = side * .5
        for k in SIDES:
            m.block('Wood', x + k * .42, .06, .08, .12, 2.6, .09, .01)
        for y in (.06, 1.1, 2.56):
            m.block('Wood', x, y, .08, .74, .12, .09, .01)
        m.slats('LightWood', x, .18, .09, .74, .92, 8, .05, 25)
        m.glass(x, 1.2, .74, 1.38, .1)
        m.lathe('Dark', (side * .1, 1., .0), [(.02, 0), (.02, .34)], 6)
        m.lathe('Wood', (side * 1.14, 0, -.1), [(.12, 0), (.1, 1.4), (.11, 2.9)], 9)
        m.lamp(side * 1.14, 2., -.3, 'Wood')
    m.block('Wood', 0, 2.75, -.06, 2.5, .2, .26, .02)
    m.vine(-1.05, 2.75, -.24, 1.1)
    m.vine(1.02, 2.75, -.24, .8)


@module('l5', W, H)
def garden_side(m):
    boards(m, [(-.5, .5, .9, 2.2)], rows=7)
    m.pane(0, .9, 1., 1.3, cols=2, frame='LightWood', curtain=False)
    m.block('Wood', 0, .78, -.07, 1.2, .1, .2)
    m.block('Wood', 0, H - .14, -.05, W, .14, .2)


@module('t5', W, H)
def garden_tower(m):
    m.wall('Main', W, H, [(-1.1, 1.1, .75, 2.55)], thick=.14, light=True)
    m.light_pane(0, .75, 2.2, 1.8, cols=3, frame='LightWood')
    m.block('Wood', 0, .3, -.25, W, .36, .5)
    hedge(m, .66, -.28, 4)
    m.band('Wood', H - .16, .16, .15)


@module('u5', W, H)
def garden_tower_balcony(m):
    m.wall('Main', W, H, [(-1.1, 1.1, .12, 2.55)], thick=.14, light=True)
    m.light_pane(0, .12, 2.2, 2.43, cols=3, frame='LightWood')
    m.block('Wood', 0, 0, -.47, W, .14, .94)
    m.block('Wood', 0, .14, -.78, W, .5, .34)
    hedge(m, .64, -.8, 5)
    for x in (-.9, .1, .8):
        m.slip('LeafLight', x, .1, .16, .5, -.96)
    m.band('Wood', H - .16, .16, .15)


@module('coin5', .36, H)
def garden_corner(m):
    m.lathe('Wood', (0, 0, .1), [(.17, 0), (.15, H / 2), (.17, H)], 10)
    m.lathe('ThatchDeep', (0, .5, .1), [(.18, 0), (.18, .1)], 10)
    m.lathe('ThatchDeep', (0, H - .6, .1), [(.18, 0), (.18, .1)], 10)


@module('corniche5', W, .7)
def garden_top(m):
    m.block('Wood', 0, 0, .02, W, .45, .5, .02)
    m.block('Soil', 0, .42, .02, W, .05, .4)
    for i in range(6):
        m.bush(-W / 2 + W * (i + .5) / 6, .58, .0, .26 + .06 * m.dice.random(), ('Leaf', 'LeafLight', 'LeafDeep')[i % 3])
    for x in (-1.1, -.7, -.2, .3, .75, 1.15):
        m.vine(x, .42, -.25, m.dice.uniform(.3, .8))


# ---------------------------------------------------------------- 6. Brique : les ateliers

def bricks(m, count=26, high=H, holes=(), low=.1):
    """Quelques briques en relief : l'œil complète le mur."""
    for _ in range(count):
        row = int(m.dice.uniform(low, high - .35) / .11)
        x = (int(m.dice.uniform(-W / 2, W / 2 - .3) / .15)) * .15 + (.075 if row % 2 else 0) + .15
        y, n = row * .11, m.dice.choice((1, 1, 2))
        if any(l - .24 < x + n * .15 and r + .24 > x - .14 and b - .14 < y + .1 and t + .3 > y for l, r, b, t in holes) or x + n * .15 > W / 2:
            continue
        for k in range(n):
            m.block('Deep' if m.dice.random() < .5 else 'Pale', x + k * .3, y, -.006, .28, .095, .03)


@module('a6', W, H)
def brick_a(m):
    hole = (-.85, .85, .7, 2.6)
    m.wall('Main', W, H, [hole])
    m.spandrels('Main', 0, 2.25, .85, .35, 2.6)
    m.pane(0, .7, 1.7, 1.55, cols=4, rows=3, frame='Dark', bar=.06, curtain=False)
    m.fanlight('Dark', 0, 2.25, .85, .35, rays=4)
    m.arc('Deep', 0, 2.25, .86, .36, .22, -.05, .01, 15, .07)
    m.front('Stone', [(-.1, 2.56), (-.14, 2.9), (.14, 2.9), (.1, 2.56)], -.12, .01)
    m.block('Stone', 0, .57, -.08, 2., .13, .24, .02)
    bricks(m, 30, holes=[hole])
    for i in range(13):
        m.block('Deep', -W / 2 + W * (i + .5) / 13, H - .24, -.03, W / 13 * .6, .1, .12)
    m.block('Deep', 0, H - .13, -.05, W, .13, .18)


@module('b6', W, H)
def brick_b(m):
    holes = [(-1., -.14, .7, 2.45), (.14, 1., .7, 2.45)]
    m.wall('Main', W, H, holes)
    for l, r, b, t in holes:
        x = (l + r) / 2
        m.pane(x, b, r - l, t - b, cols=2, rows=4, frame='Dark', bar=.055, curtain=False)
        m.block('Stone', x, t, -.05, 1.02, .2, .14, .015)
        m.block('Stone', x, b - .12, -.07, 1.02, .12, .22, .015)
    m.block('Deep', 0, .3, -.06, .2, 2.3, .16)
    m.lathe('Dark', (0, 1.55, -.16), [(.16, 0), (.16, .03)], 12, 'z')
    bricks(m, 24, holes=holes)
    for i in range(13):
        m.block('Deep', -W / 2 + W * (i + .5) / 13, H - .24, -.03, W / 13 * .6, .1, .12)
    m.block('Deep', 0, H - .13, -.05, W, .13, .18)


@module('c6', W, H)
def brick_c(m):
    hole = (-.75, .75, .12, 2.55)
    m.wall('Main', W, H, [hole])
    m.pane(0, .12, 1.5, 2.43, cols=2, rows=4, frame='Dark', bar=.07, curtain=False)
    m.block('Stone', 0, 2.55, -.06, 1.9, .22, .16, .015)
    # L'escalier de secours des vieux ateliers.
    deck(m, 2.45, 1., 'Dark', high=.08)
    for i in range(7):
        m.block('Steel', 0, .08, -.12 - i * .13, 2.4, .02, .05)
    iron_rail(m, 2.4, 1., .08, .95, False)
    for side in SIDES:
        m.beam('Dark', (side * 1.1, 0, -.9), (side * 1.1, -.7, 0), .06, .06)
        m.beam('Dark', (side * .55 + .5, H - .1, -.6), (side * .2 - .55, .1, -.6), .06, .05) if side > 0 else None
    for i in range(7):
        t = i / 7
        m.box('Steel', (1.05 - 1.4 * (1 - t), .25 + t * 2.7, -.6), (.3, .03, .4))
    bricks(m, 20, holes=[hole])
    m.block('Deep', 0, H - .13, -.05, W, .13, .18)


@module('g6', W, G)
def brick_ground(m):
    hole = (-1.05, 1.05, .7, 2.75)
    m.wall('Main', W, G, [hole])
    m.pane(0, .7, 2.1, 2.05, cols=5, rows=3, frame='Dark', bar=.06, curtain=False)
    m.block('Dark', 0, 2.75, -.06, 2.5, .2, .18, .01)
    for i in range(6):
        m.lathe('Steel', (-1.1 + i * .44, 2.85, -.17), [(.035, 0), (.035, .03)], 7, 'z')
    m.block('Stone', 0, .56, -.09, 2.4, .14, .26, .02)
    m.block('Stone', 0, 0, -.04, W, .3, .14, .02)
    bricks(m, 22, G, [hole], .35)


@module('d6', W, G)
def brick_door(m):
    hole = (-.95, .95, .02, 2.85)
    m.wall('Main', W, G, [hole])
    m.spandrels('Main', 0, 2.4, .95, .45, 2.85)
    for side in SIDES:
        x = side * .47
        m.pane(x, .06, .9, 2.3, z=.08, cols=2, rows=4, frame='Dark', bar=.08, curtain=False)
        m.block('Dark', x, .1, .05, .78, .6, .06, .01)
        m.lathe('Gold', (side * .09, .9, .01), [(.02, 0), (.02, .6)], 7)
        m.lamp(side * 1.16, 2.05, -.3)
    m.fanlight('Dark', 0, 2.4, .95, .45, z=.07, rays=6)
    m.arc('Deep', 0, 2.4, .96, .46, .26, -.07, .01, 17, .07)
    m.front('Stone', [(-.12, 2.82), (-.16, 3.2), (.16, 3.2), (.12, 2.82)], -.15, .01)
    bricks(m, 16, G, [hole], .2)
    m.block('Stone', 0, 0, -.35, 2.1, .08, .6, .015)


@module('l6', W, H)
def brick_side(m):
    m.wall('Main', W, H, [(-.5, .5, .8, 2.3)])
    m.pane(0, .8, 1., 1.5, cols=2, rows=3, frame='Dark', bar=.06, curtain=False)
    m.block('Stone', 0, 2.3, -.04, 1.25, .2, .12)
    m.block('Stone', 0, .68, -.06, 1.25, .12, .2)
    bricks(m, 10, holes=[(-.5, .5, .8, 2.3)])
    m.block('Deep', 0, H - .13, -.05, W, .13, .18)


@module('t6', W, H)
def brick_tower(m):
    m.wall('Main', W, H, [(-1., 1., .7, 2.5)], thick=.14, light=True)
    m.light_pane(0, .7, 2., 1.8, cols=4, rows=2, frame='Dark')
    m.band('Stone', 2.5, .18, .1, 0, 2.3)
    m.band('Stone', .6, .1, .12, 0, 2.3)
    for i in range(6):
        m.slip('Deep' if i % 2 else 'Pale', -1.05 + i * .4, .2 + .11 * (i * 5 % 3), .28, .1, -.006)
    m.band('Deep', H - .13, .13, .14)


@module('u6', W, H)
def brick_tower_balcony(m):
    m.wall('Main', W, H, [(-.8, .8, .12, 2.5)], thick=.14, light=True)
    m.light_pane(0, .12, 1.6, 2.38, cols=2, rows=3, frame='Dark')
    m.band('Stone', 2.5, .18, .1, 0, 1.9)
    light_deck(m, 2.3, .8, 'Dark', 'Dark')
    m.band('Deep', H - .13, .13, .14)


@module('coin6', .36, H)
def brick_corner(m):
    m.block('Main', 0, 0, .15, .42, H, .44, .01)
    for i in range(7):
        m.block('Deep' if i % 2 else 'Pale', 0, .05 + i * .44, .15, .46, .2, .48)


@module('corniche6', W, .8)
def brick_top(m):
    m.block('Main', 0, 0, .12, W, .7, .24)
    for i in range(7):
        x = -W / 2 + W * (i + .5) / 7
        m.block('Deep', x, .1, -.03, .2, .12, .1)
        m.block('Deep', x, .22, -.05, .26, .1, .16)
    m.block('Deep', 0, .32, -.05, W, .1, .2)
    m.block('Stone', 0, .7, .1, W, .1, .42, .02)


# ---------------------------------------------------------------- 7. Art déco

def fan(m, x, y, radius, paint='Gold', rays=7, z=-.04):
    """L'éventail, signature de l'Art déco."""
    for i in range(rays):
        a = math.pi * (i + .5) / rays
        b = math.pi / rays * .36
        m.front(paint if i % 2 == 0 else 'Accent', [(x + math.cos(a) * radius * .2, y + math.sin(a) * radius * .2), (x + math.cos(a - b) * radius, y + math.sin(a - b) * radius), (x + math.cos(a + b) * radius, y + math.sin(a + b) * radius)], z - .02 * (i % 2), .01)


def chevrons(m, x, y, w, h, count, paint='Gold', z=-.03):
    for i in range(count):
        b = y + h * i / count
        m.front(paint, [(x - w / 2, b), (x, b + w * .35), (x + w / 2, b), (x + w / 2, b + .05), (x, b + w * .35 + .05), (x - w / 2, b + .05)], z, .01)


@module('a7', W, H)
def deco_a(m):
    m.wall('Main', W, H, [(-.6, .6, .7, 2.3)])
    m.pane(0, .7, 1.2, 1.6, cols=3, rows=1, frame='Gold', bar=.05)
    for k, wide in enumerate((.1, .22, .34)):
        for side in SIDES:
            m.block('Trim' if k % 2 == 0 else 'Pale', side * (.6 + wide - .05), .55, -.1 + k * .025, .1, 1.95 + .16 * (2 - k), .2 - k * .05, .01)
    m.block('Trim', 0, .55, -.1, 1.9, .14, .26, .015)
    fan(m, 0, 2.36, .5)
    for side in SIDES:
        m.block('Accent', side * 1.22, 0, -.05, .1, H, .14, .01)
        m.block('Gold', side * 1.22, .3, -.13, .03, H - .6, .03)
    m.block('Trim', 0, H - .1, -.04, W, .1, .14)


@module('b7', W, H)
def deco_b(m):
    m.wall('Main', W, H, [(-.98, -.3, .5, 2.55), (.3, .98, .5, 2.55)])
    for side in SIDES:
        m.pane(side * .64, .5, .68, 2.05, cols=2, rows=3, frame='Gold', bar=.045)
        m.block('Trim', side * 1.04, .36, -.06, .12, 2.4, .18, .01)
    m.block('Accent', 0, .2, -.08, .42, 2.7, .22, .015)
    chevrons(m, 0, .45, .34, 2., 6, z=-.21)
    m.block('Trim', 0, .36, -.07, 2.2, .12, .2, .01)
    m.block('Gold', 0, H - .22, -.06, W, .05, .16)
    m.block('Trim', 0, H - .12, -.06, W, .12, .18)


@module('c7', W, H)
def deco_c(m):
    m.wall('Main', W, H, [(-.75, .75, .14, 2.45)])
    m.pane(0, .14, 1.5, 2.31, cols=3, frame='Gold', bar=.06)
    fan(m, 0, 2.5, .42)
    # Un balcon arrondi, à trois filets dorés.
    outline = [(-1.15, .02), (1.15, .02), (1.15, -.45), (1.02, -.72), (.78, -.9), (.4, -.98), (-.4, -.98), (-.78, -.9), (-1.02, -.72), (-1.15, -.45)]
    for paint, y, h, grow in (('Trim', 0, .16, 1.), ('Accent', .16, .62, .97), ('Trim', .78, .1, 1.01)):
        points = [(x * grow, yy, z * grow) for yy in (y, y + h) for x, z in outline]
        n = len(outline)
        m.mesh(paint, points, [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])
    for y in (.3, .44, .58):
        for (ax, az), (bx, bz) in zip(outline[2:-1], outline[3:]):
            m.beam('Gold', (ax * .985, y, az * .985), (bx * .985, y, bz * .985), .03, .035)
    m.block('Trim', 0, H - .1, -.04, W, .1, .14)


@module('g7', W, G)
def deco_ground(m):
    m.wall('Main', W, G, [(-1., 1., .5, 2.7)])
    m.pane(0, .5, 2., 2.2, cols=3, rows=1, frame='Gold', bar=.06, curtain=False)
    chevrons(m, -.66, .66, .5, .5, 3, 'Gold', .12)
    chevrons(m, .66, .66, .5, .5, 3, 'Gold', .12)
    m.block('Accent', 0, 0, -.06, W, .4, .18, .015)
    m.block('Gold', 0, .3, -.16, W, .035, .03)
    for side in SIDES:
        for k in range(3):
            m.block('Trim', side * (1.06 + k * .09), .4, -.1 + k * .03, .07, 2.5 - k * .1, .2 - k * .05, .008)
    m.block('Trim', 0, 2.7, -.08, 2.16, .16, .22, .015)


@module('d7', W, G)
def deco_door(m):
    m.wall('Main', W, G, [(-.95, .95, .02, 2.75)], reveal='Accent')
    for side in SIDES:
        x = side * .47
        m.pane(x, .06, .92, 2.66, z=.08, cols=1, frame='Gold', bar=.08, curtain=False)
        m.arc('Gold', side * .02, 1.25, .5, .5, .05, .05, .09, 10) if side > 0 else None
        m.ring('Gold', x, 1.95, .06, .26, .03, .04, 14)
        m.block('Gold', x, .8, .05, .7, .04, .05)
        for k in range(3):
            m.block(('Accent', 'Trim', 'Gold')[k], side * (1.02 + k * .1), 0, -.14 + k * .05, .09, 3.05 - k * .22, .26 - k * .07, .01)
    fan(m, 0, 2.85, .85, rays=9, z=-.1)
    m.block('Trim', 0, 2.75, -.1, 2., .1, .24, .01)
    m.block('Stone', 0, 0, -.35, 2.1, .06, .6, .01)


@module('l7', W, H)
def deco_side(m):
    m.wall('Main', W, H, [(-.5, .5, .7, 2.3)])
    m.pane(0, .7, 1., 1.6, cols=3, frame='Gold', bar=.05, curtain=False)
    m.block('Trim', 0, .58, -.06, 1.3, .12, .2)
    for side in SIDES:
        m.block('Accent', side * 1.22, 0, -.05, .1, H, .14)
    m.block('Trim', 0, H - .1, -.04, W, .1, .14)


@module('t7', W, H)
def deco_tower(m):
    m.wall('Main', W, H, [(-.95, .95, .75, 2.6)], thick=.14, light=True)
    m.light_pane(0, .75, 1.9, 1.85, cols=4, frame='Gold')
    m.band('Accent', .12, .5, .09, 0, 1.9)
    for i in range(2):
        b = .16 + i * .2
        for side in SIDES:
            m.quad('Gold', [(0, b + .16, -.1), (side * .45, b, -.1), (side * .45, b + .07, -.1), (0, b + .23, -.1)], (0, 0, -1))
    for side in SIDES:
        m.block('Trim', side * 1.15, 0, -.07, .16, H, .18)


@module('u7', W, H)
def deco_tower_balcony(m):
    m.wall('Main', W, H, [(-.95, .95, .12, 2.6)], thick=.14, light=True)
    m.light_pane(0, .12, 1.9, 2.48, cols=3, frame='Gold')
    m.prism('Accent', [(.0, 0), (-.5, 0), (-.72, .2), (-.72, .85), (-.66, .85), (-.66, .14), (.0, .14)], -1.05, 1.05)
    for y in (.4, .58):
        m.slip('Gold', 0, y, 2.1, .04, -.73)
    for side in SIDES:
        m.block('Trim', side * 1.15, 0, -.1, .16, H, .3)


@module('coin7', .36, H)
def deco_corner(m):
    m.block('Trim', 0, 0, .15, .4, H, .42, .015)
    m.block('Accent', 0, 0, -.08, .2, H, .08, .01)
    m.block('Gold', 0, 0, -.13, .05, H, .03)


@module('corniche7', W, .95)
def deco_top(m):
    m.block('Main', 0, 0, .1, W, .6, .24)
    m.block('Gold', 0, .1, -.03, W, .05, .04)
    m.block('Trim', 0, .6, .08, W, .1, .32, .01)
    for k, (w, h) in enumerate(((1., .24), (.66, .42), (.34, .6))):
        m.block(('Accent', 'Trim', 'Gold')[k], 0, .7, .06 - k * .03, w, h, .2, .01)


# ---------------------------------------------------------------- Les marquises : l'entrée des hôtels

SPAN, DEEP = 7.6, 1.9


def spots(m, y=3.17, count=7, z=-DEEP / 2):
    for i in range(count):
        m.lathe('Bulb', (-SPAN * .42 + i * SPAN * .84 / (count - 1), y, z), [(.1, 0), (.1, .035)], 10)


@module('marquise0', SPAN, 3.44, DEEP, ground=True)
def modern_porch(m):
    m.block('Trim', 0, 3.2, -DEEP / 2, SPAN, .24, DEEP, .03)
    m.block('Accent', 0, 3.26, -DEEP - .005, SPAN - .3, .1, .03)
    spots(m)
    for x in (-3.4, -1.9, 1.9, 3.4):
        m.block('Steel', x, 0, -DEEP + .25, .14, 3.2, .14, .02)
        m.block('StoneDeep', x, 0, -DEEP + .25, .34, .12, .34, .02)


@module('marquise1', SPAN, 3.44, DEEP, ground=True)
def colonial_porch(m):
    m.block('White', 0, 3.06, -DEEP / 2, SPAN, .16, DEEP, .01)
    m.block('White', 0, 3.22, -DEEP / 2, SPAN + .12, .1, DEEP + .1, .015)
    m.block('White', 0, 3.32, -DEEP / 2, SPAN + .26, .12, DEEP + .2, .02)
    for i in range(26):
        m.block('White', -SPAN / 2 + SPAN * (i + .5) / 26, 3.12, -DEEP - .04, .14, .09, .08)
    for x in (-3.45, -2.1, -1.35, 1.35, 2.1, 3.45):
        m.block('White', x, 0, -DEEP + .3, .5, .16, .5, .02)
        m.lathe('White', (x, .16, -DEEP + .3), [(.23, 0), (.24, .05), (.2, .1), (.18, .16), (.185, 1.1), (.15, 2.55), (.19, 2.62), (.16, 2.68), (.24, 2.78), (.24, 2.9)], 16)
    spots(m, 3.03, 5)


@module('marquise2', SPAN, 3.44, DEEP, ground=True)
def sahel_porch(m):
    piers = (-3.5, -1.55, 1.55, 3.5)
    for x in piers:
        m.lathe('Main', (x, 0, -DEEP + .4), [(.36, 0), (.3, 1.8), (.26, 3.1)], 14)
        m.lathe('Main', (x, 3.1, -DEEP + .4), [(.3, 0), (.26, .3), (.14, .62), (.02, .82)], 12)
        for y in (1.2, 2.1):
            with m.at(0, 0, -DEEP + .4):
                m.lathe('Wood', (x, y, -.5), [(.05, 0), (.05, 1.)], 7, 'z')
    m.block('Main', 0, 3., -DEEP + .4, 7., .36, .44, .06, 2)
    for a, b in zip(piers, piers[1:]):
        x, r = (a + b) / 2, (b - a) / 2 - .24
        for i in range(8):
            p, q = math.pi * i / 8, math.pi * (i + 1) / 8
            m.front('Main', [(x + math.cos(p) * r, 2.3 + math.sin(p) * .62), (x + math.cos(p) * r, 3.02), (x + math.cos(q) * r, 3.02), (x + math.cos(q) * r, 2.3 + math.sin(q) * .62)], -DEEP + .22, -DEEP + .58)
        for side in SIDES:
            m.block('Main', x + side * (r + .06), 2.1, -DEEP + .4, .14, .92, .36)
    for i in range(11):
        m.lathe('Wood', (-3.4 + i * .68, 3.14, -DEEP - .1), [(.06, 0), (.06, DEEP + .1)], 7, 'z')
    m.block('Main', 0, 3.2, -DEEP / 2 + .2, 7.1, .14, DEEP - .4, .03)


@module('marquise3', SPAN, 3.44, DEEP, ground=True)
def glass_porch(m):
    for i in range(6):
        w = SPAN / 6
        x = -SPAN / 2 + w * (i + .5)
        m.box('Guard', (x, 3.36, -DEEP / 2), (w - .05, .03, DEEP), turn=(0, -4, 0))
    for i in range(7):
        x = -SPAN / 2 + .03 + (SPAN - .06) * i / 6
        m.prism('Steel', [(0, 3.1), (-DEEP, 3.26), (-DEEP, 3.34), (0, 3.34)], x - .025, x + .025)
        m.beam('Steel', (x, 4.5, 0), (x, 3.38, -DEEP * .8), .025, .025)
        m.lathe('Steel', (x, 4.5, -.04), [(.07, 0), (.07, .05)], 8, 'z')
    m.block('Accent', 0, 3.24, -DEEP, SPAN, .14, .06, .01)
    for side in SIDES:
        m.block('Dark', side * 2.9, 0, -DEEP + .5, .8, .5, .8, .03)
        m.leaves(side * 2.9, .5, -DEEP + .5, 11, .95, .45, 'Leaf', .07, .95)


@module('marquise4', SPAN, 3.44, DEEP, ground=True)
def cube_porch(m):
    for x in (-3.65, 3.65):
        for z in (-DEEP + .12, -.1):
            m.block('Dark', x, 0, z, .16, 3.2, .16, .01)
    for z in (-DEEP + .12, -.1):
        m.block('Dark', 0, 3.1, z, SPAN, .2, .16, .01)
    with m.at(0, 0, 0):
        for i in range(28):
            m.box('Accent' if i % 2 else 'AccentDeep', (-SPAN / 2 + SPAN * (i + .5) / 28, 3.34 + .03 * (i % 2), -DEEP / 2), (SPAN / 28, .05, DEEP))
    for i in range(12):
        t = i / 11
        x = -3.4 + 6.8 * t
        y = 3.08 - .5 * 4 * ((t * 2) % 1) * (1 - (t * 2) % 1)
        m.lathe('Bulb', (x, y - .1, -DEEP + .1), [(.03, .1), (.06, .05), (.03, 0)], 7)
        if i < 11:
            u = (i + 1) / 11
            m.beam('Rubber', (x, y, -DEEP + .1), (-3.4 + 6.8 * u, 3.08 - .5 * 4 * ((u * 2) % 1) * (1 - (u * 2) % 1), -DEEP + .1), .015, .015)
    for side in SIDES:
        m.planter(side * 2.7, 0, -DEEP + .5, 1.3, 'LightWood', .5, .5)


@module('marquise5', SPAN, 3.44, DEEP, ground=True)
def garden_porch(m):
    for x in (-3.4, -1.5, 1.5, 3.4):
        m.lathe('Wood', (x, 0, -DEEP + .3), [(.16, 0), (.12, 1.2), (.14, 2.2), (.11, 3.1)], 9)
        m.beam('Wood', (x, 2.5, -DEEP + .3), (x + .5, 3.08, -DEEP + .3), .08, .08)
        m.beam('Wood', (x, 2.5, -DEEP + .3), (x - .5, 3.08, -DEEP + .3), .08, .08)
    m.lathe('Wood', (-SPAN / 2, 3.1, -DEEP + .3), [(.1, 0), (.1, SPAN)], 9, 'x')
    for k in range(3):
        # Trois épaisseurs de chaume, aux bords irréguliers.
        z0, z1 = -DEEP - .15 + k * .62, -DEEP + .75 + k * .62
        y0 = 3.02 + k * .19
        for i in range(19):
            x = -SPAN / 2 - .1 + (SPAN + .2) * (i + .5) / 19
            dip = m.dice.uniform(-.07, .03)
            m.prism('Thatch' if (i + k) % 3 else 'ThatchDeep', [(z0 - dip, y0 + dip), (min(0, z1), y0 + .3), (min(0, z1), y0 + .42), (z0 - dip, y0 + .14 + dip)], x - .215, x + .215)
    for side in SIDES:
        m.bush(side * 2.5, .35, -DEEP + .3, .45, 'Leaf', 2)
        m.bush(side * 2.1, .25, -DEEP + .2, .3, 'LeafLight', 2)
        for k in range(4):
            m.box('Flower', (side * 2.4 + m.dice.uniform(-.4, .4), .55, -DEEP + m.dice.uniform(-.1, .2)), (.1, .1, .1), turn=(45, 30, 0))


@module('marquise6', SPAN, 3.44, DEEP, ground=True)
def brick_porch(m):
    for x in (-3.5, -1.5, 1.5, 3.5):
        m.block('Stone', x, 0, -DEEP + .3, .52, .25, .52, .02)
        m.block('Main', x, .25, -DEEP + .3, .42, 2.7, .42, .01)
        for i in range(6):
            m.block('Deep', x, .35 + i * .44, -DEEP + .3, .45, .1, .45)
        m.block('Stone', x, 2.95, -DEEP + .3, .54, .15, .54, .02)
    m.block('Dark', 0, 3.1, -DEEP + .3, SPAN, .26, .12, .01)
    m.block('Dark', 0, 3.1, -DEEP + .3, SPAN, .04, .28)
    m.block('Dark', 0, 3.32, -DEEP + .3, SPAN, .04, .28)
    for i in range(18):
        m.lathe('Steel', (-3.6 + i * 7.2 / 17, 3.21, -DEEP + .22), [(.03, 0), (.03, .03)], 6, 'z')
    for i in range(7):
        x = -SPAN / 2 + .05 + (SPAN - .1) * i / 6
        m.beam('Dark', (x, 3.42, 0), (x, 3.38, -DEEP - .05), .06, .08)
        if i < 6:
            m.box('Guard', (x + (SPAN - .1) / 12, 3.42, -DEEP / 2), ((SPAN - .1) / 6 - .06, .025, DEEP + .05))


@module('marquise7', SPAN, 3.44, DEEP, ground=True)
def deco_porch(m):
    def plate(paint, y, h, grow):
        half, deep = SPAN / 2 * grow, DEEP * grow
        outline = [(-half, 0), (half, 0), (half, -deep + .7)] + [(half - .7 + .7 * math.cos(a), -deep + .7 - .7 * math.sin(a)) for a in (math.pi / 2 * i / 6 for i in range(1, 7))]
        outline += [(-half + .7 - .7 * math.sin(a), -deep + .7 - .7 * math.cos(a)) for a in (math.pi / 2 * i / 6 for i in range(0, 7))]
        n = len(outline)
        m.mesh(paint, [(x, yy, z) for yy in (y, y + h) for x, z in outline], [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])
    plate('Trim', 3.1, .08, .97)
    plate('Accent', 3.18, .1, 1.)
    plate('Gold', 3.28, .04, 1.01)
    plate('Accent', 3.32, .1, 1.)
    for i in range(22):
        m.lathe('Bulb', (-3.1 + i * 6.2 / 21, 3.05, -DEEP + .18), [(.02, .05), (.05, .02), (.03, 0)], 7)
    for x in (-3.1, 3.1):
        m.lathe('Trim', (x, 0, -DEEP + .6), [(.26, 0), (.26, .2), (.16, .28), (.16, 2.8), (.22, 2.9), (.26, 3.1)], 16)
        for a in range(8):
            m.beam('Gold', (x + math.cos(a * math.pi / 4) * .165, .3, -DEEP + .6 + math.sin(a * math.pi / 4) * .165), (x + math.cos(a * math.pi / 4) * .165, 2.78, -DEEP + .6 + math.sin(a * math.pi / 4) * .165), .025, .025)
