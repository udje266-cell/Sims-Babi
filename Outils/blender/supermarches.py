"""Supermarchés d'Abidjan, une allure par enseigne. Noms, dessins et slogans inventés ; ce qui vient d'une source
et ce qui est composé est dit dans Docs/COMMERCES.md.

Le bâtiment et le parking sont deux modèles : on bute sur le premier, on marche sur le second. La façade regarde -z.
"""
import math
import random

import bpy  # avant bmesh, qui en dépend
import bmesh

from atelier import Model
from batiments import cooler, dish, laundry, parapet, railing, shutter, tank, window
from reperes import sides

GOODS = ('Red', 'Yellow', 'Green', 'Orange', 'SkyBlue', 'White', 'Blue', 'Lemon', 'Pink', 'Teal')
# Devant de la vitrine et devant du trottoir, pour un bâtiment de 24 m sur 16.
F, CURB = -5.6, -8.


# ---------------------------------------------------------------- Lettres et dessins

def words(m, paint, text, x, y, z, height, width=None, depth=0., yaw=0.):
    """Lettres posées à plat (seule leur face se garde), ou en relief avec « depth »."""
    m.text(paint, text, x, y, z, height, yaw, width)
    data = m.parts[-1].data
    bm = bmesh.new()
    bm.from_mesh(data)
    # La façade du jeu regarde +y dans Blender ; une façade tournée de yaw suit la même rotation.
    a = math.radians(yaw)
    out = (-math.sin(a), math.cos(a))
    facing = lambda f: f.normal.x * out[0] + f.normal.y * out[1]
    bm.normal_update()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if facing(f) < (.5 if not depth else -.5)], context='FACES')
    bmesh.ops.dissolve_limit(bm, angle_limit=.01, verts=bm.verts, edges=bm.edges)
    if depth:
        low = min(v.co.x * out[0] + v.co.y * out[1] for v in bm.verts)
        for v in bm.verts:
            if v.co.x * out[0] + v.co.y * out[1] > low + .004:
                v.co.x += out[0] * depth
                v.co.y += out[1] * depth
    bm.to_mesh(data)
    bm.free()


def disc(m, paint, x, y, z, r, t=.05, sides_=20, inner=0.):
    if not inner:
        m.lathe(paint, (x, y, z), [(r, 0), (r, -t)], sides_, 'z')
        return
    arc(m, paint, x, y, z, inner, r, 0, 360, t, sides_)


def arc(m, paint, x, y, z, r0, r1, a0, a1, t=.05, steps=10):
    """Morceau d'anneau vu de face, angles en degrés."""
    spots = [math.radians(a0 + (a1 - a0) * i / steps) for i in range(steps + 1)]
    points = [(x + math.cos(a) * r, y + math.sin(a) * r, z - d) for a in spots for r, d in ((r0, 0), (r1, 0), (r1, t), (r0, t))]
    faces = [(i * 4 + k, i * 4 + (k + 1) % 4, i * 4 + 4 + (k + 1) % 4, i * 4 + 4 + k) for i in range(steps) for k in range(4)]
    if (a1 - a0) % 360:
        faces += [(0, 1, 2, 3), tuple(steps * 4 + k for k in range(4))]
    m.mesh(paint, points, faces)


def logo_pair(m, x, y, z, r):
    """Deux copains bras dessus bras dessous : « eux »."""
    disc(m, 'White', x, y, z, r, .06, 24)
    for side, paint in ((-1, 'EuxBlue'), (1, 'EuxCoral')):
        disc(m, paint, x + side * r * .34, y + r * .34, z - .06, r * .24, .04, 14)
        m.front(paint, [(x + side * r * k, y + r * h) for k, h in ((.04, -.55), (.04, -.12), (.16, .04), (.52, .04), (.66, -.12), (.6, -.55))], z - .1, z - .06)


def logo_field(m, x, y, z, r):
    """Un champ et sa pousse."""
    disc(m, 'White', x, y, z, r, .06, 24)
    m.front('FieldGreen', [(x + math.cos(a) * r * .84, y + math.sin(a) * r * .84) for a in (math.radians(190 + i * 16) for i in range(11))], z - .1, z - .06)
    m.front('FieldRed', [(x - r * .05, y - r * .3), (x - r * .05, y + r * .25), (x + r * .05, y + r * .25), (x + r * .05, y - r * .3)], z - .11, z - .06)
    for side in (-1, 1):
        m.front('FieldGreen', [(x, y + r * .02), (x + side * r * .2, y + r * .42), (x + side * r * .56, y + r * .58), (x + side * r * .46, y + r * .2)], z - .11, z - .06)


def logo_ring(m, x, y, z, r, main='RingBlue', other='RingRed'):
    """Un rond-point : l'anneau et ses trois sorties."""
    disc(m, 'White', x, y, z, r, .06, 24)
    for k in range(3):
        arc(m, (main, other, main)[k], x, y, z - .06, r * .42, r * .66, 98 + k * 120, 192 + k * 120, .05, 6)
        a = math.radians(192 + k * 120)
        tip = (x + math.cos(a + .5) * r * .54, y + math.sin(a + .5) * r * .54)
        m.front((main, other, main)[k], [(x + math.cos(a) * r * .26, y + math.sin(a) * r * .26), (x + math.cos(a) * r * .84, y + math.sin(a) * r * .84), tip], z - .11, z - .06)
    disc(m, 'MarketGreen', x, y, z - .06, r * .24, .05, 12)


def logo_echo(m, x, y, z, r):
    disc(m, 'EchoViolet', x, y, z, r, .06, 24)
    disc(m, 'EchoYellow', x - r * .5, y, z - .06, r * .22, .05, 12)
    for k in range(3):
        arc(m, 'EchoYellow', x - r * .5, y, z - .06, r * (.42 + k * .3), r * (.56 + k * .3), -38, 38, .05, 6)


def logo_nut(m, x, y, z, r):
    """Une noix ouverte en deux."""
    disc(m, 'Cream', x, y, z, r, .06, 24)
    for side in (-1, 1):
        shell = [(x + side * r * (.08 + .6 * math.cos(a) ** .8), y + r * .62 * math.sin(a)) for a in (math.radians(-80 + i * 20) for i in range(9))]
        m.front('NutBrown', shell + [(x + side * r * .08, y + r * .6), (x + side * r * .08, y - r * .6)], z - .11, z - .06)
        for k in (-.28, 0, .28):
            m.beam('Cream', (x + side * r * .2, y + r * k, z - .12), (x + side * r * .5, y + r * k * .8, z - .12), .03, r * .06)


def logo_heart(m, x, y, z, r):
    """Un cœur fendu."""
    disc(m, 'White', x, y, z, r, .06, 24)
    crack = [(.0, .3), (.12, .08), (-.08, -.1), (.08, -.3), (0, -.66)]
    for side in (-1, 1):
        curve = [(.02, .3), (.2, .52), (.44, .52), (.64, .3), (.62, .04), (.36, -.3)]
        m.front('HeartRed', [(x + side * r * (u + .05), y + r * v) for u, v in curve] + [(x + r * (u + side * .05), y + r * v) for u, v in reversed(crack)], z - .11, z - .06)


def logo_crown(m, x, y, z, r):
    """Une couronne qui dépasse de son carton."""
    m.front('KingGold', [(x + r * u, y + r * v) for u, v in ((-.8, -.2), (-.95, .7), (-.42, .25), (0, .95), (.42, .25), (.95, .7), (.8, -.2))], z - .06, z)
    m.block('Cardboard', x, y - r * .95, z - .06, r * 1.7, r * .9, .12)
    m.block('Wood', x, y - r * .95, z - .13, r * .3, r * .9, .02)


def logo_tag(m, x, y, z, r):
    """Une étiquette de prix prise à l'hameçon."""
    m.front('White', [(x + r * u, y + r * v) for u, v in ((-.75, -.55), (-.75, .25), (-.4, .62), (.75, .62), (.75, -.55))], z - .06, z)
    disc(m, 'PrisOrange', x - r * .42, y + r * .22, z - .06, r * .13, .03, 10)
    arc(m, 'Anthracite', x - r * .42, y + r * .56, z - .07, r * .26, r * .36, -90, 130, .04, 8)
    words(m, 'PrisOrange', '%', x + r * .15, y - r * .02, z - .08, r * .75)


def logo_pin(m, x, y, z, r):
    curve = [(math.cos(a) * .62, .28 + math.sin(a) * .62) for a in (math.radians(-20 + i * 22) for i in range(11))]
    m.front('Yellow', [(x + r * u, y + r * v) for u, v in curve + [(0, -.95)]], z - .06, z)
    disc(m, 'IciGreen', x, y + r * .28, z - .06, r * .26, .04, 12)


def logo_again(m, x, y, z, r):
    """Le même immeuble, deux fois."""
    disc(m, 'White', x, y, z, r, .06, 24)
    for dx, dy, paint in ((.22, .14, 'DejaPink'), (-.2, -.12, 'DejaSky')):
        m.block(paint, x + r * dx, y + r * (dy - .42), z - .08 - (.03 if dx < 0 else 0), r * .5, r * .9, .05)
        for k in range(3):
            m.block('White', x + r * dx, y + r * (dy - .26 + k * .26), z - .12 - (.03 if dx < 0 else 0), r * .3, r * .1, .02)


def logo_haste(m, x, y, z, r):
    """Un caddie lancé à toute allure."""
    m.front('White', [(x + r * u, y + r * v) for u, v in ((-.5, .5), (.95, .5), (.7, -.15), (-.3, -.15))], z - .06, z)
    m.beam('White', (x - r * .5, y + r * .5, z - .03), (x - r * .78, y + r * .72, z - .03), .06, r * .12)
    for u in (-.12, .52):
        disc(m, 'White', x + r * u, y - r * .5, z, r * .16, .06, 10)
    for k in range(3):
        m.block('KingGold', x - r * (1.0 + k * .1), y + r * (.28 - k * .3), z - .02, r * (.5 - k * .08), r * .11, .05)


# ---------------------------------------------------------------- Morceaux de bâtiment

def shelves(m, x, y, z, w, h, seed, back='Inside'):
    """Ce qu'on voit derrière la vitre : un fond éclairé, trois tablettes pleines, une rampe de lumière."""
    r = random.Random(seed)
    m.block(back, x, y, z + .4, w, h, .06)
    top = min(h - .5, 2.)
    for k in range(3):
        level = y + .25 + k * top / 3
        m.block('White', x, level, z + .26, w, .05, .3)
        at = x - w / 2 + .06
        while at < x + w / 2 - .2:
            size = min(r.uniform(.24, .6), x + w / 2 - .04 - at)
            m.block(r.choice(GOODS), at + size / 2, level + .05, z + .27, size - .04, top / 3 * r.uniform(.45, .78), .22)
            at += size
    m.block('Bulb', x, y + h - .16, z + .25, w * .8, .06, .12)


def poster(m, x, y, z, w, h, paint, text, second=None):
    m.block(paint, x, y, z, w, h, .04)
    m.block('White', x, y + h * .08, z - .025, w * .84, h * .3, .02)
    words(m, 'White', text, x, y + h * .74, z - .04, h * .22, w * .84)
    words(m, second or paint, 'PROMO', x, y + h * .23, z - .05, h * .15, w * .72)


def glazing(m, x0, x1, y, z, h, frame, look, seed=1, bar=None):
    """Suite de travées vitrées entre x0 et x1. look : une lettre par travée (r rayons, v verre, V verre sombre, a affiche, . plein)."""
    step = (x1 - x0) / len(look)
    for i, kind in enumerate(look):
        x = x0 + (i + .5) * step
        if kind == 'r':
            shelves(m, x, y, z, step, h, seed * 31 + i)
        elif kind != '.':
            m.block('DarkGlass' if kind == 'V' else 'LightGlass' if kind == 'c' else 'Glass', x, y, z + .06, step, h, .06)
    for i in range(len(look) + 1):
        m.block(frame, x0 + i * step, y, z, .09, h, .14)
    m.block(frame, (x0 + x1) / 2, y + h - .05, z, x1 - x0 + .09, .1, .16)
    m.block(frame, (x0 + x1) / 2, y - .02, z, x1 - x0 + .09, .12, .16)
    if bar:
        m.block(frame, (x0 + x1) / 2, y + bar, z, x1 - x0, .06, .12)


def entrance(m, x, y, z, w, h, frame, band, title='ENTRÉE', out=1.3):
    """Sas vitré en avancée : deux portes coulissantes entrouvertes, bandeau, paillasson."""
    front = z - out
    m.block('Inside', x, y, z + .3, w, h, .06)
    m.block('Concrete', x, y, z - out / 2, w, .04, out + .4)
    for side in (-1, 1):
        m.block('LightGlass', x + side * (w / 2 - .04), y, z - out / 2, .05, h, out)
        m.block(frame, x + side * w / 2, y, front, .12, h, .12)
        m.block('Glass', x + side * w * .34, y + .05, front, w * .3, h - .1, .04)
        for k in (.19, .49):
            m.block(frame, x + side * w * k, y, front - .01, .06, h, .07)
        m.block('White', x + side * w * .34, y + 1.05, front - .03, w * .3, .1, .02)
    m.block(band, x, y + h, z - out / 2 + .1, w + .3, .5, out + .5, .04)
    m.block('White', x, y + h - .02, front - .02, w, .05, .05)
    words(m, 'White', title, x, y + h + .25, front - .17, .3, w * .7)
    m.block('DarkGrey', x, y, front - .55, w * .8, .03, .8)


def cart(m, x, y, z, paint):
    """Un chariot, vu de profil : il regarde +x."""
    m.panel('Tin', [(x - .28, y + .9, z - .22), (x + .4, y + .82, z - .2), (x + .3, y + .5, z - .17), (x - .24, y + .46, z - .18)], .015)
    m.panel('Tin', [(x - .24, y + .46, z + .18), (x + .3, y + .5, z + .17), (x + .4, y + .82, z + .2), (x - .28, y + .9, z + .22)], .015)
    m.beam(paint, (x - .34, y + .98, z - .24), (x - .34, y + .98, z + .24), .05, .05)
    for side in (-1, 1):
        m.beam('Tin', (x - .34, y + .96, z + side * .2), (x - .2, y + .14, z + side * .2), .03, .03)
        m.beam('Tin', (x - .24, y + .14, z + side * .2), (x + .36, y + .14, z + side * .18), .03, .03)
        for u in (-.22, .34):
            m.block('Black', x + u, y, z + side * .2, .1, .11, .04)


def trolleys(m, x, z, n, paint, yaw=0., roof=True, length=None):
    """Abri à chariots : arceaux, toit bombé, chariots emboîtés."""
    length = length or n * .3 + .8
    with m.at(x, 0, z, yaw):
        for i in range(n):
            cart(m, -length / 2 + .5 + i * .3, .02, 0, paint)
        if roof:
            for u in (-length / 2, length / 2):
                for side in (-1, 1):
                    m.block('Chrome', u, 0, side * .5, .05, 1.75, .05)
            curve = [(side * .62, 1.72 + .3 * (1 - (side) ** 2)) for side in (-1, -.5, 0, .5, 1)]
            m.prism('LightGlass', curve + [(u, v - .04) for u, v in reversed(curve)], -length / 2 - .12, length / 2 + .12)
            m.block(paint, 0, 1.5, .52, length, .22, .04)
        for side in (-1, 1):
            m.beam('Chrome', (-length / 2, .6, side * .42), (length / 2, .6, side * .42), .04, .04)


def bollards(m, spots, z, paint='Yellow'):
    for x in spots:
        m.lathe('DarkGrey', (x, 0, z), [(.09, 0), (.09, .62)], 8)
        m.lathe(paint, (x, .62, z), [(.095, 0), (.095, .16), (.05, .2)], 8)


def air(m, x, y, z, w=1.7, d=1.3, h=.95):
    """Groupe froid : caisson, ventilateur, grille, pieds."""
    m.block('DarkGrey', x, y, z, w * .9, .14, d * .9)
    m.block('Cladding', x, y + .14, z, w, h, d, .05)
    m.lathe('Anthracite', (x, y + .14 + h, z), [(min(w, d) * .4, 0), (min(w, d) * .4, .1), (min(w, d) * .32, .1), (min(w, d) * .3, .02)], 14)
    for k in range(4):
        m.block('Grey', x, y + .3 + k * h * .19, z - d / 2 - .01, w * .8, .05, .03)


def skylight(m, x, y, z, w, d):
    m.block('White', x, y, z, w, .22, d, .03)
    m.prism('LightGlass', [(z - d * .44, y + .2), (z, y + .55), (z + d * .44, y + .2)], x - w * .46, x + w * .46)


def genset(m, x, z, yaw=0.):
    """Groupe électrogène : ici le courant coupe, le magasin non."""
    with m.at(x, 0, z, yaw):
        m.block('Concrete', 0, 0, 0, 2.5, .12, 1.3)
        m.block('EchoYellow', 0, .12, 0, 2.2, 1.25, 1., .06)
        for k in range(5):
            m.block('Anthracite', -.6, .4 + k * .16, -.51, .7, .07, .03)
        m.block('Anthracite', .5, .35, -.51, .7, .85, .02)
        m.lathe('Rust', (.8, 1.37, .2), [(.06, 0), (.06, .5)], 7)


def bottles(m, x, z, yaw=0.):
    """Cage de bouteilles de gaz, devant tous les magasins de quartier."""
    with m.at(x, 0, z, yaw):
        for row in range(2):
            for i in range(3):
                m.lathe(('Orange', 'Blue', 'Orange')[i], (-.4 + i * .4, .1 + row * .72, 0), [(.15, 0), (.17, .08), (.17, .36), (.1, .48), (.07, .56)], 8)
        for u in (-.65, .65):
            for v in (-.24, .24):
                m.block('DarkGrey', u, 0, v, .04, 1.6, .04)
        for y in (.05, .78, 1.56):
            m.block('DarkGrey', 0, y, 0, 1.34, .04, .52)
        for i in range(4):
            m.block('DarkGrey', -.39 + i * .26, 0, -.25, .02, 1.6, .02)


def fruit(m, x, z, w, seed=0, parasol=None):
    """Étal de fruits en gradins, poussé sur le trottoir."""
    m.block('Wood', x, 0, z, w, .55, .8, .02)
    n = round(w / .5)
    for row in range(2):
        for i in range(n):
            cx, cy, cz = x - w / 2 + w * (i + .5) / n, .58 + row * .2, z - .2 + row * .38
            m.box('DarkWood', (cx, cy + .06, cz), (w / n - .04, .16, .36), turn=(0, -14, 0))
            m.blob(('Orange', 'Green', 'Yellow', 'Red', 'LightLeaf')[(i + row * 2 + seed) % 5], (cx, cy + .14, cz), .2, .5, .35, seed + i + row, 1)
    if parasol:
        m.block('Grey', x, .5, z + .3, .05, 1.9, .05)
        m.lathe(parasol, (x, 2.15, z + .2), [(1.15, 0), (.04, .5)], 10)


def pallet(m, x, z, paint, layers=3, yaw=0., second=None):
    with m.at(x, 0, z, yaw):
        for v in (-.4, 0, .4):
            m.block('Wood', 0, 0, v, 1.1, .13, .14)
        for k in range(layers):
            for u in (-.27, .27):
                for v in (-.25, .25):
                    m.block(second if second and (k + (u > 0)) % 2 else paint, u, .13 + k * .27, v, .5, .25, .46, .02)


def gooseneck(m, spots, y, z, paint='Anthracite'):
    """Lampes en col de cygne au-dessus d'une enseigne."""
    for x in spots:
        m.beam(paint, (x, y, z), (x, y + .22, z - .45), .04, .04)
        m.lathe('Bulb', (x, y + .06, z - .5), [(.03, .14), (.13, 0)], 8)


def roof(m, x, y, z, w, d, wall, seed=1, lights=2, units=2, rail=.55):
    """Toit plat : acrotère et couvertine, puits de lumière, groupes froids, gaine."""
    r = random.Random(seed)
    m.block('Concrete', x, y, z, w - .3, .06, d - .3)
    parapet(m, wall, x, y, z, w, d, rail, .22)
    for side in (-1, 1):
        m.block('Cladding', x, y + rail, z + side * (d / 2 - .11), w + .08, .06, .34)
        m.block('Cladding', x + side * (w / 2 - .11), y + rail, z, .34, .06, d - .6)
    for i in range(lights):
        skylight(m, x - w * .3 + i * w * .3, y + .05, z - d * .12, w * .17, d * .3)
    for i in range(units):
        air(m, x + w * .34 - i * 2.4, y + .05, z + d * (.2 + r.uniform(-.04, .04)), 1.6, 1.4)
    if units > 1:
        m.block('Tin', x + w * .34 - 1.2 * (units - 1), y + .3, z + d * .2 + .95, 2.4 * (units - 1), .4, .4, .03)


def ribbed(m, paint, x, y, z, sx, sz, h, step=.42, faces=(90, 180, 270), proud=.04):
    """Bardage nervuré sur les faces choisies d'un volume."""
    for yaw, width, depth in ((0, sx, sz), (90, sz, sx), (180, sx, sz), (270, sz, sx)):
        if yaw in faces:
            with m.at(x, y, z, yaw):
                n = round(width / step)
                for i in range(n):
                    m.panel(paint, [(-width / 2 + (i + .2) * width / n, 0, -depth / 2 - proud), (-width / 2 + (i + .2) * width / n, h, -depth / 2 - proud),
                                    (-width / 2 + (i + .7) * width / n, h, -depth / 2 - proud), (-width / 2 + (i + .7) * width / n, 0, -depth / 2 - proud)], proud)


def joints(m, paint, x, y, z, w, h, nx, ny):
    """Calepinage de grands panneaux : de fins joints en creux."""
    for i in range(1, nx):
        m.block(paint, x - w / 2 + w * i / nx, y, z - .005, .025, h, .02)
    for k in range(1, ny):
        m.block(paint, x, y + h * k / ny, z - .005, w, .025, .02)


def service(m, x, z, yaw, paint='Grey'):
    """Côté livraison : rideau, butoirs, porte de service, projecteur."""
    with m.at(x, 0, z, yaw):
        m.block('Anthracite', 0, 0, -.02, 3., 2.9, .08)
        for k in range(12):
            m.block(paint, 0, .06 + k * .22, -.08, 2.7, .17, .05)
        for u in (-1.5, 1.5):
            m.block('EchoYellow', u, 0, -.14, .16, 1.1, .16)
        m.block('Anthracite', 2.6, 0, -.03, .95, 2.15, .06)
        m.block('Cladding', 2.6, 0, -.06, .82, 2.06, .05)
        m.block('Anthracite', 0, 3.2, -.2, .4, .2, .35)


def pavement(m, x0, x1, z0, z1, edge='Stone'):
    m.block('Concrete', (x0 + x1) / 2, 0, (z0 + z1) / 2, x1 - x0, .12, z1 - z0)
    m.block(edge, (x0 + x1) / 2, 0, z0 - .06, x1 - x0, .13, .14)


def shrub(m, x, z, w=1.4, d=.6, seed=0, pot='Anthracite'):
    m.block(pot, x, 0, z, w, .45, d, .04)
    n = max(1, round(w / .55))
    for i in range(n):
        m.blob(('Leaf2', 'Leaf4', 'Leaf3')[(i + seed) % 3], (x - w / 2 + w * (i + .5) / n, .62, z), w / n * .62, .85, .4, seed + i, 1)


# ---------------------------------------------------------------- Assemblages

def shell(m, paint, x0, x1, z, back, h, holes, hole=3.4, top=.6):
    """Corps du magasin : la salle au fond, et une façade percée de trous (x0, x1) pour les vitrines et les portes."""
    m.block(paint, (x0 + x1) / 2, 0, (z + .55 + back) / 2, x1 - x0, h, back - z - .55, .04)
    at = x0
    for a, b in sorted(holes) + [(x1, x1)]:
        if a - at > .05:
            m.block(paint, (at + a) / 2, 0, z + .3, a - at, hole, .6)
        at = b
    m.block(paint, (x0 + x1) / 2, hole, z + .3, x1 - x0, h - hole, .6)


def flats(m, w, front, back, y, n, wall, trim, seed=1, loggia=True, x=0., rail='White'):
    """Étages habités au-dessus d'une supérette : fenêtres, balcons, linge, climatiseurs, citerne."""
    r = random.Random(seed)
    d = back - front
    m.block(wall, x, y, (front + back) / 2, w, n * 3.05, d, .04)
    for k in range(n):
        base = y + k * 3.05
        m.block(trim, x, base - .09, (front + back) / 2 - .06, w + .16, .18, d + .12, .02)
        bays = max(2, round(w / 3.4))
        for i in range(bays):
            cx = x - w / 2 + w * (i + .5) / bays
            if loggia and (i + k) % 2 == 0:
                m.block('Void', cx, base + .12, front - .01, 1.5, 2.2, .06)
                m.block('Glass', cx - .4, base + .12, front - .05, .7, 2.15, .04)
                m.block(trim, cx, base, front - .5, 2.6, .12, 1.)
                railing(m, cx - 1.25, cx + 1.25, base + .1, front - .95, rail, .95, .3)
                for side in (-1, 1):
                    m.beam(rail, (cx + side * 1.25, base + 1.05, front), (cx + side * 1.25, base + 1.05, front - .95), .06, .06)
                if r.random() < .6:
                    laundry(m, cx, base + 1.95, front - .7, 2., seed + i + k)
            else:
                window(m, cx, base + 1., front, 1.4, 1.3, trim)
                if r.random() < .6:
                    cooler(m, cx + 1.25, base + .5, front)
    top = y + n * 3.05
    parapet(m, wall, x, top, (front + back) / 2, w, d, .7, .16)
    m.block('Concrete', x, top, (front + back) / 2, w - .3, .05, d - .3)
    m.block(wall, x - w * .25, top, back - 1.6, 2.4, 2.1, 2.2, .04)
    tank(m, x + w * .25, top + .05, back - 1.5)
    dish(m, x + w * .1, top + .7, front + .4)
    for u in (-w / 2 + .3, w / 2 - .3):
        m.block('Grey', x + u, y, front - .06, .09, n * 3.05, .09)


def ribbon(m, x, y, z, w, h, frame, step=1.6, glass='Glass'):
    """Bandeau de bureaux vitrés."""
    m.block(glass, x, y, z + .02, w, h, .08)
    n = max(1, round(w / step))
    for i in range(n + 1):
        m.block(frame, x - w / 2 + w * i / n, y, z - .04, .07, h, .1)


def shops(m, x0, x1, y, z, names, h=3.3, seed=1, frame='White', out=1.1):
    """Petites boutiques côte à côte : vitrine, bandeau de couleur, nom inventé."""
    step = (x1 - x0) / len(names)
    for i, (title, paint) in enumerate(names):
        a = x0 + i * step
        glazing(m, a + .14, a + step - .14, y, z, h - .8, frame, 'rc' if step > 3 else 'r', seed + i)
        m.block(paint, a + step / 2, y + h - .75, z - .1, step - .2, .75, .34, .03)
        words(m, 'White', title, a + step / 2, y + h - .37, z - .29, .36, step - .7)
        if out:
            m.block(paint, a + step / 2, y + h - .8, z - .1 - out / 2, step - .2, .06, out)


def canopy(m, paint, x, y, z, w, d, posts=(), post='Chrome', h=.28):
    m.block(paint, x, y, z, w, h, d, .05)
    m.block('White', x, y - .03, z, w - .5, .04, d - .4)
    for u in posts:
        m.column(post, x + u, 0, z - d / 2 + .35, .1, .1, y, 8)


# ---------------------------------------------------------------- Supermarchés : 24 m sur 16

def arch_frame(m, paint, half, high, inner_top, z0, z1, thick=.8, round_=1.9):
    """Grand cadre à angles ronds, comme un cartable posé devant la façade."""
    outer, inner = [], []
    small = round_ - thick
    for side, a0 in ((1, 0), (-1, 90)):
        spots = [math.radians(a0 + k * 15) for k in range(7)]
        outer += [(side * (half - round_) + round_ * math.cos(a), high - round_ + round_ * math.sin(a)) for a in spots]
        inner += [(side * (half - round_) + small * math.cos(a), inner_top - small * .7 + small * .7 * math.sin(a)) for a in spots]
    outer = [(half, 0)] + outer + [(-half, 0)]
    inner = [(half - thick, 0)] + inner + [(-half + thick, 0)]
    n = len(outer)
    points = [(x, y, z) for z in (z0, z1) for x, y in outer + inner]
    faces = []
    for i in range(n - 1):
        faces += [(i, i + 1, n + i + 1, n + i), (2 * n + i, 2 * n + i + 1, 3 * n + i + 1, 3 * n + i), (i, i + 1, 2 * n + i + 1, 2 * n + i), (n + i, n + i + 1, 3 * n + i + 1, 3 * n + i)]
    m.mesh(paint, points, faces)


def super_eux():
    """Boîte blanche et grand cadre bleu arrondi qui enjambe la vitrine, lame corail au-dessus des portes."""
    m = Model('super_eux', 1024, 35, .3)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'White', -11.7, 11.7, F, 8., 6.4, [(-11., -3.3), (-3.1, 2.1), (2.3, 11.)])
    ribbed(m, 'Cladding', 0, .4, 1.5, 23.4, 13., 5.8, .8)
    arch_frame(m, 'EuxBlue', 11.95, 8.2, 5.1, F - 1.1, F + .4)
    glazing(m, -11., -3.3, .14, F, 3.3, 'White', 'rvvr', 3, 2.5)
    glazing(m, 2.3, 11., .14, F, 3.3, 'White', 'rvvr', 5, 2.5)
    entrance(m, -.5, .12, F, 5.2, 2.8, 'White', 'EuxCoral')
    m.block('EuxCoral', 0, 3.75, F - 1.35, 22.6, .26, 2.3, .07)
    m.block('Bulb', 0, 3.72, F - 1.35, 21.6, .04, .3)
    for x in (-9.2, -5., 4.2, 9.2):
        m.beam('Chrome', (x, 3.95, F - 2.2), (x, 5.4, F - 1.), .06, .06)
    logo_pair(m, -8.4, 6.6, F - 1.1, 1.15)
    words(m, 'White', 'SUPER EUX', 1.4, 6.85, F - 1.12, 1.75, 15., .12)
    words(m, 'Yellow', 'Chez nous, c’est chez eux', 1.4, 5.65, F - 1.12, .45, 12.)
    poster(m, -7.2, .35, F - .12, 1.5, 2.2, 'EuxCoral', 'RIZ')
    poster(m, 6.6, .35, F - .12, 1.5, 2.2, 'EuxBlue', 'HUILE')
    roof(m, 0, 6.4, 1.5, 23.4, 13., 'White', 2)
    trolleys(m, 8.6, -7.2, 6, 'EuxCoral')
    shrub(m, -9.4, -7.4, 2.6, .6, 1)
    bollards(m, (-3.6, -2.2, 1.2, 2.6), -7.8)
    service(m, 11.75, 3., 270)
    m.save()


def oh_champ():
    """Toit en pente qui avance sur des poteaux en Y, bandeau rouge, claustra de bois, étals de fruits dehors."""
    m = Model('oh_champ', 1024, 35, .35)
    pavement(m, -12, 12, CURB, F + .3)
    slope = lambda z: 7.7 - (z + 8.) * .12
    shell(m, 'Cream', -11.2, 11.2, F, 7.8, 5.2, [(-4.8, -2.), (-1.8, 2.8), (3., 8.4)])
    m.prism('Cladding', [(-8., slope(-8.)), (8., slope(8.)), (8., slope(8.) - .25), (-8., slope(-8.) - .36)], -12., 12., .05)
    for i in range(21):
        m.prism('Tin', [(-7.9, slope(-7.9) + .06), (7.95, slope(7.95) + .06), (7.95, slope(7.95)), (-7.9, slope(-7.9))], -11.8 + i * 1.18 - .05, -11.8 + i * 1.18 + .05)
    m.block('FieldGreen', 0, slope(-8.) - .42, -8.02, 24., .46, .1, .02)
    m.prism('Cream', [(F + .5, 5.1), (7.75, 5.1), (7.75, slope(7.75) - .22), (F + .5, slope(F + .5) - .24)], -11.15, 11.15)
    m.block('FieldRed', 0, 3.75, F - .1, 22.6, 2.75, .6, .06)
    logo_field(m, -8.2, 5.13, F - .41, 1.15)
    words(m, 'White', 'OH CHAMP !', .6, 5.42, F - .42, 1.65, 13., .12)
    words(m, 'Lemon', 'Du champ au chariot', .6, 4.25, F - .42, .46, 10.)
    glazing(m, -4.8, -2., .14, F, 3.3, 'Anthracite', 'r', 4, 2.5)
    glazing(m, 3., 8.4, .14, F, 3.3, 'Anthracite', 'rvr', 7, 2.5)
    entrance(m, .5, .12, F, 4.6, 2.8, 'Anthracite', 'FieldGreen')
    for x0, x1 in ((-11.1, -5.), (8.6, 11.1)):
        m.block('Anthracite', (x0 + x1) / 2, .1, F - .03, x1 - x0, 3.5, .1)
        n = round((x1 - x0) / .36)
        for i in range(n):
            m.block('Wood', x0 + (i + .5) * (x1 - x0) / n, .1, F - .15, .16, 3.5, .16)
    for x in (-10.6, -4.4, 5.2, 10.6):
        m.column('Wood', x, .1, -7.1, .16, .14, 4.2, 8)
        for side in (-1, 1):
            m.beam('Wood', (x, 4.1, -7.1), (x + side * 1.25, slope(-7.1) - .32, -7.1), .19, .19)
    fruit(m, -8.4, -6.5, 3., 1)
    fruit(m, -5.7, -6.5, 1.5, 3)
    trolleys(m, 8.4, -6.7, 7, 'FieldRed', roof=False)
    poster(m, 5.7, .35, F - .12, 1.4, 2.1, 'FieldGreen', 'IGNAME')
    for x in (-7, 5):
        air(m, x, slope(3.4) - .12, 3.4, 2., 1.6, 1.1)
    for x in (-2.6, 1.4):
        skylight(m, x, slope(.6) - .1, .6, 2.6, 3.4)
    service(m, 11.25, 2.4, 270)
    m.save()


def rond_point_marche():
    """Supermarché de quartier : angle arrondi tout en verre, bandeau vert, brise-soleil blancs."""
    m = Model('rond_point_marche', 1024, 35, .3)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'White', -7.4, 11.8, F, 8., 6.4, [(-4., -.4), (-.2, 4.4), (4.6, 10.8)])
    joints(m, 'Stone', 2.2, 3.4, F, 19.2, 3., 7, 2)
    with m.at(-7.4, 0, -2.9):
        m.column('LightGlass', 0, .1, 0, 4.1, 4.1, 6.6, 28)
        m.lathe('MarketGreen', (0, 3.9, 0), [(4.4, 0), (4.4, 2.1)], 32)
        m.lathe('White', (0, 6.6, 0), [(4.2, 0), (4.6, .08), (4.6, .36), (4.2, .44)], 32)
        for i in range(16):
            a = 2 * math.pi * i / 16
            m.block('White', math.cos(a) * 4.12, .1, math.sin(a) * 4.12, .12, 6.5, .12)
        m.block('White', 0, 6.9, -2.2, .16, .6, .16)
        disc(m, 'White', 0, 8.4, -2.1, 1.25, .12, 24)
        logo_ring(m, 0, 8.4, -2.2, 1.25)
    m.block('MarketGreen', 3.9, 3.9, F - .15, 15.8, 2.1, .6, .06)
    m.block('RingRed', 3.9, 3.7, F - .3, 15.8, .22, .8, .04)
    words(m, 'White', 'ROND-POINT', 2.3, 5.05, F - .47, 1.4, 10.4, .12)
    words(m, 'Lemon', 'marché', 9.6, 5., F - .47, 1., 3.6)
    glazing(m, -4., -.4, .14, F, 3.3, 'White', 'rv', 2, 2.5)
    glazing(m, 4.6, 10.8, .14, F, 3.3, 'White', 'rvr', 6, 2.5)
    entrance(m, 2.1, .12, F, 4.4, 2.75, 'White', 'RingRed')
    poster(m, 7.7, .35, F - .12, 1.5, 2.1, 'RingBlue', 'LAIT')
    fruit(m, -2.2, -6.6, 2.8, 2)
    for i in range(26):
        m.block('Cladding', -3.6 + i * .6, 6.3, F + .2, .08, 1.1, .4)
    m.block('White', 3.9, 7.35, F + .2, 15.4, .12, .5, .02)
    roof(m, 2.2, 6.4, 1.5, 19.2, 13., 'White', 5, 2, 2, .5)
    trolleys(m, 9., -7.2, 5, 'RingBlue')
    shrub(m, -3.6, -7.5, 2.2, .6, 4)
    bollards(m, (-.4, .9, 3.4, 4.7), -7.8, 'RingRed')
    service(m, 11.85, 2.6, 270)
    m.save()


# ---------------------------------------------------------------- Parking

def parking(name, wide):
    """Huit mètres d'enrobé devant le magasin : places peintes, passage jusqu'à la porte, panneau. On marche dessus."""
    m = Model(name, 1024, 35, .5)
    m.block('Asphalt', 0, 0, 0, wide, .05, 8.)
    for z in (-3.97, 3.97):
        m.block('Stone', 0, 0, z, wide, .07, .06)
    for side in (-1, 1):
        for i in range(int((wide / 2 - 1.8) / 2.5) + 1):
            m.block('White', side * (1.6 + i * 2.5), .05, 1.3, .1, .008, 5.)
    # Passage : bandes blanches de la rue à la porte.
    for k in range(10):
        m.block('White', 0, .05, -3.5 + k * .74, 2.4, .008, .38)
    # Place réservée, en bleu, et flèches de sens.
    x = 1.6 + 1.25
    m.block('RingBlue', x, .05, 1.3, 2.2, .006, 4.9)
    disc_flat = [(math.cos(a) * .5, math.sin(a) * .5) for a in (math.radians(20 + i * 28) for i in range(10))]
    for (u0, v0), (u1, v1) in zip(disc_flat, disc_flat[1:]):
        m.beam('White', (x + u0, .062, .5 + v0), (x + u1, .062, .5 + v1), .12, .01)
    m.beam('White', (x - .1, .062, 1.5), (x, .062, .6), .14, .01)
    m.beam('White', (x, .062, .6), (x + .45, .062, .5), .14, .01)
    for side in (-1, 1):
        u = side * (wide / 2 - 2.)
        m.block('White', u, .05, -2.7, 1.1, .008, .16)
        m.mesh('White', [(u + side * .5, .058, -3.05), (u + side * .5, .058, -2.35), (u + side * 1.1, .058, -2.7)], [(0, 1, 2) if side > 0 else (2, 1, 0)], recalc=False)
    # Butées de roues.
    for side in (-1, 1):
        for i in range(int((wide / 2 - 1.8) / 2.5)):
            m.block('EchoYellow', side * (2.85 + i * 2.5), .05, 3.55, 1.5, .1, .14, .02)
    # Panneau P.
    m.block('Grey', wide / 2 - .3, 0, -3.7, .07, 2.6, .07)
    m.block('RingBlue', wide / 2 - .3, 2.1, -3.73, .62, .62, .05, .03)
    words(m, 'White', 'P', wide / 2 - .3, 2.42, -3.77, .4)
    m.save()


MODELS = {'super_eux': super_eux, 'oh_champ': oh_champ, 'rond_point_marche': rond_point_marche,
          'parking_24': lambda: parking('parking_24', 24.), 'parking_40': lambda: parking('parking_40', 40.)}
