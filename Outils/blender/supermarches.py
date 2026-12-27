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


def logo_plug(m, x, y, z, r):
    """Une prise de courant à deux fiches."""
    disc(m, 'Lemon', x, y, z, r, .06, 24)
    disc(m, 'HasteRed', x, y, z - .06, r * .72, .05, 20)
    for u in (-.26, .26):
        disc(m, 'Lemon', x + r * u, y, z - .11, r * .13, .04, 10)


def logo_whale(m, x, y, z, r):
    """Une baleine qui porte une lampe."""
    disc(m, 'White', x, y, z, r, .06, 24)
    m.front('DejaSky', [(x + r * u, y + r * v) for u, v in ((-.72, -.1), (-.6, .2), (-.3, .3), (.1, .22), (.45, -.05), (.62, .3), (.8, .34), (.72, -.1), (.4, -.42), (-.4, -.45))], z - .11, z - .06)
    disc(m, 'White', x - r * .45, y + r * .02, z - .11, r * .07, .03, 8)
    m.front('KingGold', [(x + r * u, y + r * v) for u, v in ((-.42, .52), (-.02, .52), (-.12, .8), (-.32, .8))], z - .11, z - .06)
    m.block('Anthracite', x - r * .22, y + r * .28, z - .09, r * .06, r * .25, .04)


# ---------------------------------------------------------------- Morceaux de bâtiment

def shelves(m, x, y, z, w, h, seed, back='Inside'):
    """Ce qu'on voit derrière la vitre : un fond éclairé, trois tablettes pleines, une rampe de lumière."""
    r = random.Random(seed)
    m.block(back, x, y, z + .4, w, h, .06)
    top = min(h - .5, 2.)
    goods = {}
    for k in range(3):
        level = y + .25 + k * top / 3
        m.block('White', x, level, z + .26, w, .05, .3)
        at = x - w / 2 + .06
        while at < x + w / 2 - .2:
            size = min(r.uniform(.24, .6), x + w / 2 - .04 - at)
            goods.setdefault(r.choice(GOODS), []).append((at, at + size - .04, level + .05, level + .05 + top / 3 * r.uniform(.45, .78)))
            at += size
    for paint, spots in goods.items():
        points = [p for x0, x1, y0, y1 in spots for p in ((x0, y0, z + .16), (x0, y1, z + .16), (x1, y1, z + .16), (x1, y0, z + .16))]
        m.mesh(paint, points, [tuple(range(i * 4, i * 4 + 4)) for i in range(len(spots))], recalc=False)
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


def cart(m, x, y, z, paint, full=True):
    """Un chariot, vu de profil : il regarde +x."""
    m.panel('Tin', [(x - .28, y + .9, z - .22), (x + .4, y + .82, z - .2), (x + .3, y + .5, z - .17), (x - .24, y + .46, z - .18)], .015)
    m.panel('Tin', [(x - .24, y + .46, z + .18), (x + .3, y + .5, z + .17), (x + .4, y + .82, z + .2), (x - .28, y + .9, z + .22)], .015)
    m.beam(paint, (x - .34, y + .98, z - .24), (x - .34, y + .98, z + .24), .05, .05)
    if not full:  # emboîté dans le suivant : ses roues ne se voient pas
        return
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
            cart(m, -length / 2 + .5 + i * .3, .02, 0, paint, i in (0, n - 1))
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
    n = round(w / .72)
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
                    m.block(second if second and (k + (u > 0)) % 2 else paint, u, .13 + k * .27, v, .5, .25, .46)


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


def shops(m, x0, x1, y, z, names, h=3.3, seed=1, frame='White', out=1.1, yaw=0., look='vc'):
    """Petites boutiques côte à côte : vitrine, bandeau de couleur, nom inventé."""
    step = (x1 - x0) / len(names)
    for i, (title, paint) in enumerate(names):
        a = x0 + i * step
        glazing(m, a + .14, a + step - .14, y, z, h - .8, frame, look, seed + i)
        m.block(paint, a + step / 2, y + h - .75, z - .1, step - .2, .75, .34, .03)
        words(m, 'White', title, a + step / 2, y + h - .37, z - .29, .42, step - .7, 0., yaw)
        if out:
            m.block(paint, a + step / 2, y + h - .8, z - .1 - out / 2, step - .2, .06, out)


def canopy(m, paint, x, y, z, w, d, posts=(), post='Chrome', h=.28):
    m.block(paint, x, y, z, w, h, d, .05)
    m.block('White', x, y - .03, z, w - .5, .04, d - .4)
    for u in posts:
        m.column(post, x + u, 0, z - d / 2 + .35, .1, .1, y, 8)


# ---------------------------------------------------------------- Supermarchés : 24 m sur 16

def chassis(m, paint, text, x, y, z, height, width, base=1.1, depth=.18):
    """Grandes lettres dressées sur le toit, tenues par une charpente de tubes."""
    words(m, paint, text, x, y + base + height / 2, z, height, width, depth)
    for level in (base - .1, base + height * .75):
        m.beam('Grey', (x - width / 2, y + level, z + .12), (x + width / 2, y + level, z + .12), .07, .07)
    n = max(2, round(width / 2.4))
    for i in range(n + 1):
        u = x - width / 2 + width * i / n
        m.beam('Grey', (u, y, z + .12), (u, y + base + height * .8, z + .12), .07, .07)
        m.beam('Grey', (u, y, z + 1.3), (u, y + base + height * .6, z + .15), .05, .05)


def lamps(m, xs, y, z):
    for x in xs:
        m.beam('Anthracite', (x, y, z), (x, y + .1, z - .5), .05, .05)
        m.block('Anthracite', x, y, z - .6, .34, .16, .24)


def slab_canopy(m, x, y, z, w, d, frame='Anthracite'):
    """Auvent plat : cadre de métal, verre dedans, consoles obliques contre le mur."""
    for v in (z, z - d):
        m.block(frame, x, y, v, w, .18, .12)
    for i in range(6):
        u = x - w / 2 + w * i / 5
        m.block(frame, u, y, z - d / 2, .1, .16, d)
        if i in (0, 5):
            m.beam(frame, (u, y - .85, z), (u, y, z - d * .85), .08, .08)
    m.block('LightGlass', x, y + .16, z - d / 2, w, .03, d)


def billboard(m, x, y, z, w, h, paint, title, sub):
    """Panneau de réclame encadré, avec un tas de produits."""
    m.block('Anthracite', x, y, z, w + .14, h + .14, .06)
    m.block('White', x, y + .07, z - .03, w, h, .04)
    m.block(paint, x, y + h * .66, z - .055, w, h * .3, .02)
    words(m, 'White', title, x, y + h * .82, z - .075, h * .17, w * .85)
    for i in range(4):
        m.block(GOODS[(i * 3 + len(title)) % 10], x - w * .33 + i * w * .22, y + h * .16, z - .055, w * .17, h * (.26 + .12 * (i % 2)), .03)
    words(m, paint, sub, x, y + h * .1, z - .075, h * .1, w * .8)


def super_eux():
    """D'après le vrai magasin du Plateau : grande boîte d'angle en pierre blanche, soubassement gris, vague de béton
    au-dessus de l'entrée, lettres bleues sur les deux rues, antennes sur le toit."""
    m = Model('super_eux', 1024, 35, .3)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'White', -11.7, 11.7, F, 8., 7., [(-9.4, 4.6)], 3.9)
    joints(m, 'Cladding', 0, 3.9, F, 23.4, 3.1, 10, 4)
    for y in (4.6, 5.4, 6.2):
        for side in (-1, 1):
            m.block('Cladding', side * 11.7, y, 1.2, .03, .03, 13.4)
    # Soubassement gris, sur la rue et sur les côtés.
    m.block('Grey', 8.2, 0, F - .02, 7.1, 2.4, .08)
    m.block('Grey', -10.6, 0, F - .02, 2.3, 2.4, .08)
    for side in (-1, 1):
        m.block('Grey', side * 11.72, 0, 1.2, .08, 2.4, 13.5)
    # La vague.
    top = [(-10.2 + i * 1.26, 4.25 + .42 * math.cos((i - 5.2) / 12 * 2 * math.pi)) for i in range(13)]
    m.front('Stone', top + [(x, y - .3) for x, y in reversed(top)], F - 2.2, F + .1)
    m.block('EuxBlue', -2.4, 3.4, F - .1, 14.2, .26, .5)
    glazing(m, -9.3, -4.4, .14, F + .1, 3.25, 'EuxBlue', 'rVr', 3, 2.5)
    glazing(m, 1.4, 4.5, .14, F + .1, 3.25, 'EuxBlue', 'Vr', 5, 2.5)
    entrance(m, -1.5, .12, F + .1, 5.6, 2.7, 'EuxBlue', 'Stone', 'ENTRÉE', .9)
    logo_pair(m, 2., 5.95, F, .92)
    words(m, 'EuxBlue', 'SUPER', -2.9, 5.95, F - .02, 2.1, 7.6, .14)
    words(m, 'EuxBlue', 'EUX', 5.6, 5.95, F - .02, 2.1, 5., .14)
    words(m, 'EuxBlue', 'SUPER EUX', 11.76, 5.4, .8, 1.3, 9., .1, 270)
    words(m, 'EuxBlue', 'SUPER EUX', -11.76, 5.4, .8, 1.3, 9., .1, 90)
    poster(m, 8.6, .3, F - .08, 1.4, 1.9, 'EuxCoral', 'RIZ')
    roof(m, 0, 7., 1.5, 23.4, 13., 'White', 2)
    for x, h in ((5.2, 4.6), (7., 5.4)):
        for u, v in ((-.2, 0), (.2, 0), (0, .3)):
            m.beam('Grey', (x + u, 7., 5.6 + v), (x, 7. + h, 5.7), .06, .06)
        for k in range(3):
            m.block('White', x + (k - 1) * .3, 7 + h - 1.3, 5.5, .16, 1.1, .12)
    trolleys(m, 9.2, -6.9, 6, 'EuxCoral')
    bollards(m, (-8.4, -5.8, 2.9, 5.6), -7.7)
    service(m, 11.78, 5.4, 270)
    m.save()


def bays(m, x0, x1, y, z, h, paints, texts, pillar, out=.35, foot=0.):
    """Étage découpé par des piliers peints, avec de grands panneaux imprimés entre eux."""
    step = (x1 - x0) / len(paints)
    for i, paint in enumerate(paints):
        x = x0 + (i + .5) * step
        if paint == 'glass':
            glazing(m, x - step / 2 + .3, x + step / 2 - .3, y, z, h, 'White', 'cc', 4)
            continue
        m.block(paint, x, y, z - .02, step - .5, h, .06)
        ink = 'FieldRed' if paint != 'FieldRed' else 'White'
        for k, line in enumerate(texts[i].split('/')):
            words(m, ink, line, x, y + h * (.5 - k * .4), z - .07, h * .32, step - 1.1)
    for i in range(len(paints) + 1):
        m.block(pillar, x0 + i * step, foot, z - out / 2, .55, y + h - foot, out + .1, .02)


def oh_champ():
    """D'après le premier magasin de Cocody : façade blanche à panneaux, piliers rouges, étage habillé de vert olive
    et de blanc, bandeau de slogan au-dessus des portes."""
    m = Model('oh_champ', 1024, 35, .3)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'White', -11.7, 11.7, F, 8., 8.4, [(-11.2, -6.2), (-5.4, 0.), (.6, 5.4), (6.2, 11.2)], 3.3)
    m.block('White', 0, 6.55, F - .3, 23.6, 1.95, .7, .04)
    joints(m, 'Cladding', 0, 6.55, F - .66, 23.6, 1.95, 10, 3)
    m.block('White', 0, 3.3, F - .4, 23.6, 1.05, .8, .04)
    bays(m, -11.5, 11.5, 4.4, F, 2.15, ('Olive', 'White', 'glass', 'Olive'),
         ('À ta porte', '7 h - minuit', '', 'Petits prix'), 'FieldRed', .5)
    logo_field(m, -6., 7.5, F - .66, 1.05)
    words(m, 'FieldRed', 'Oh Champ !', 1., 7.5, F - .67, 2.1, 13., .14)
    words(m, 'FieldRed', 'Du champ au chariot', 0, 3.85, F - .82, .7, 17.)
    glazing(m, -11.2, -6.2, .14, F, 3.1, 'White', 'rvr', 4, 2.4)
    glazing(m, .7, 5.3, .14, F, 3.1, 'White', 'rr', 7)
    glazing(m, 6.4, 11.2, .14, F, 3.1, 'White', 'vr', 9)
    entrance(m, -2.8, .12, F, 4.6, 2.65, 'White', 'FieldRed')
    poster(m, 3., .35, F - .12, 1.4, 2.1, 'FieldGreen', 'IGNAME')
    roof(m, 0, 8.4, 1.5, 23.4, 13., 'White', 4)
    fruit(m, 8.6, -6.5, 3., 1)
    trolleys(m, -8.7, -6.9, 5, 'FieldRed')
    bollards(m, (-5.2, -.4), -7.7, 'FieldRed')
    service(m, 11.75, 3., 270)
    m.save()


def rond_point_marche():
    """D'après le magasin de Riviera Golf : haut bandeau blanc et lisse, lettres rouges, rez-de-chaussée tout en verre
    sombre, panneaux de bienvenue rouges."""
    m = Model('rond_point_marche', 1024, 35, .25)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'White', -11.7, 11.7, F, 8., 7.2, [(-11.5, 11.5)], 3.8)
    m.block('White', 0, 3.8, F - .35, 23.9, 3.5, 1.2, .05)
    m.block('Anthracite', 0, 3.66, F - .3, 23.7, .16, 1.1)
    glazing(m, -11.5, -2.6, .14, F, 3.5, 'Anthracite', 'VrVrV', 2, 2.5)
    glazing(m, 2.6, 11.5, .14, F, 3.5, 'Anthracite', 'VrVrV', 6, 2.5)
    entrance(m, 0, .12, F, 5.2, 2.7, 'Anthracite', 'RingRed', 'BIENVENUE')
    for x in (-11.6, -7.1, 7.1, 11.6):
        m.block('Anthracite', x, .1, F - .3, .5, 3.6, .7)
    logo_ring(m, 8.3, 5.7, F - .95, 1.25, 'RingRed', 'RingBlue')
    words(m, 'RingRed', 'ROND-POINT', -2., 6.05, F - .96, 1.9, 15., .16)
    words(m, 'RingRed', 'marché', 3.4, 4.5, F - .96, 1.1, 5., .1)
    m.block('RingRed', -10., .6, F - .72, 1.7, 2.7, .1)
    words(m, 'White', 'Frais', -10., 2.6, F - .79, .5, 1.4)
    words(m, 'White', 'du matin', -10., 1.9, F - .79, .36, 1.4)
    # Muret et marches de béton devant la vitrine, comme là-bas.
    m.block('Concrete', 7.4, .1, -6.9, 8., .45, .35)
    for k in range(3):
        m.block('Concrete', -8.2, .1, -6.1 - k * .4, 6.4, .39 - k * .13, .4)
    roof(m, 0, 7.2, 1.5, 23.4, 13., 'White', 5)
    trolleys(m, 5.2, -7.3, 5, 'RingRed', roof=False)
    bollards(m, (-3.4, -1.8, 1.8, 3.4), -7.75, 'RingRed')
    service(m, 11.75, 2.6, 270)
    m.save()


def super_echo():
    """D'après ceux de Toit Rouge et d'Aboboté : hangar jaune vif, soubassement noir, auvent de verre cerné de noir."""
    m = Model('super_echo', 1024, 35, .3)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'EchoYellow', -11.7, 11.7, F, 8., 7.4, [(-4.2, 4.2)], 3.2)
    ribbed(m, 'EchoYellow', 0, 2.2, 1.2, 23.4, 13.5, 5., 1.5, proud=.05)
    for x0, x1 in ((-11.75, -4.2), (4.2, 11.75)):
        m.block('Anthracite', (x0 + x1) / 2, 0, F + .1, x1 - x0, 2.2, .5)
    for side in (-1, 1):
        m.block('Anthracite', side * 11.74, 0, 1.2, .1, 2.2, 13.5)
    # Toit de tôle à faible pente, gouttière et descentes.
    m.prism('Anthracite', [(F - .3, 7.4), (8.1, 7.1), (8.1, 7.35), (F - .3, 7.7)], -11.95, 11.95)
    m.prism('Tin', [(F, 7.69), (8., 7.36), (8., 7.4), (F, 7.75)], -11.8, 11.8)
    for x in (-6.2, 6.2):
        m.block('Grey', x, .1, F - .1, .16, 7.3, .16)
    glazing(m, -4.2, -2.4, .14, F, 3., 'Anthracite', 'r', 2, 2.4)
    glazing(m, 2.4, 4.2, .14, F, 3., 'Anthracite', 'r', 8, 2.4)
    entrance(m, 0, .12, F, 4.8, 2.6, 'Anthracite', 'Anthracite', 'ENTRÉE', .7)
    slab_canopy(m, 0, 3.75, F, 10., 2.2)
    words(m, 'Anthracite', 'Super Écho', -.6, 5.75, F - .02, 1.95, 10.4, .1)
    logo_echo(m, 7.6, 5.8, F, 1.05)
    words(m, 'Anthracite', 'Le petit prix résonne', -1.2, 4.5, F - .02, .42, 8.)
    lamps(m, (-6, -2, 2, 6), 7.1, F)
    billboard(m, -9.2, 3., F - .05, 3.6, 2.7, 'FieldRed', 'BIDON HUILE', 'le grand format')
    m.block('EchoYellow', 6.2, .5, F - .2, 2.6, 1.5, .06)
    words(m, 'Anthracite', 'Détail et gros', 6.2, 1.55, F - .25, .34, 2.3)
    words(m, 'Anthracite', '8 h - 21 h', 6.2, .95, F - .25, .34, 2.3)
    trolleys(m, 9.2, -6.9, 6, 'EchoYellow', roof=False)
    for i, paint in enumerate(('Cardboard', 'SkyBlue', 'Cardboard')):
        pallet(m, -10.6 + i * 1.7, -6.8, paint, 3, i * 7., 'White')
    bollards(m, (-4.6, -3., 3., 4.6), -7.7, 'EchoYellow')
    for x in (-5, 0, 5):
        skylight(m, x, 7.4, 1.6, 2.2, 5.)
    service(m, 11.8, 3., 270)
    genset(m, 9.8, 7.0)
    m.save()


def cloth_awning(m, x, y, z, w, d, main, other, drop=.45):
    """Store de toile tendu, avec son lambrequin."""
    n = round(w / 1.2)
    for i in range(n):
        a, b = x - w / 2 + w * i / n, x - w / 2 + w * (i + 1) / n
        paint = main if i % 2 else other
        m.panel(paint, [(a, y, z), (b, y, z), (b, y - d * .42, z - d), (a, y - d * .42, z - d)], .04)
        m.block(paint, (a + b) / 2, y - d * .42 - drop, z - d, b - a, drop, .04)


def casse_noix():
    """D'après celui de Mandarine : façade prune, enseigne claire sur panneau, grand store de toile orange, piliers orange."""
    m = Model('casse_noix', 1024, 35, .3)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'KingPlum', -11.7, 11.7, F, 8., 7., [(-10.8, -3.4), (-2.6, 2.6), (3.4, 10.8)], 3.5)
    m.block('Cream', 0, 0, 4.4, 23.5, 7.02, 7.25)
    m.block('Cladding', 0, 4.75, F - .1, 13.6, 1.95, .24, .03)
    words(m, 'KingPlum', 'casse-noix', -1.2, 5.75, F - .24, 1.75, 10., .1)
    logo_nut(m, 5.4, 5.72, F - .22, .82)
    cloth_awning(m, 0, 4.5, F - .05, 23.4, 1.9, 'KingGold', 'PrisOrange')
    for x in (-11.2, -3., 3., 11.2):
        m.block('PrisOrange', x, .1, F - .25, .62, 4.2, .6, .03)
    glazing(m, -10.8, -3.4, .14, F, 3.1, 'NutBrown', 'rvvr', 3, 2.4)
    glazing(m, 3.4, 10.8, .14, F, 3.1, 'NutBrown', 'rvvr', 5, 2.4)
    entrance(m, 0, .12, F, 4.9, 2.6, 'NutBrown', 'KingPlum', 'OUVERT JOUR ET NUIT', .8)
    # Photos de fruits collées sur les vitres.
    for x, paint, leaf in ((-7.1, 'Red', 'Green'), (7.1, 'Orange', 'Leaf2')):
        m.block('Lemon', x, .5, F - .1, 2.5, 1.9, .04)
        for i, (u, v) in enumerate(((-.55, .95), (.5, .8), (0, 1.4))):
            disc(m, paint, x + u, .1 + v, F - .12, .46, .03, 12)
            m.block(leaf, x + u + .1, .1 + v + .42, F - .15, .3, .1, .02)
    for x in (-9.4, 9.4):
        m.block('Glass', x, 5., F - .02, 2.6, 1.3, .08)
        m.block('NutBrown', x, 4.95, F - .02, 2.75, .08, .14)
    roof(m, 0, 7., 1.5, 23.4, 13., 'KingPlum', 3)
    trolleys(m, -8.8, -7.35, 7, 'PrisOrange', roof=False)
    shrub(m, 8.8, -7.4, 3.2, .6, 4, 'KingPlum')
    bollards(m, (-2.7, -1.3, 1.3, 2.7), -7.75, 'PrisOrange')
    service(m, 11.75, 3., 270)
    m.save()


def cash_sans_coeur():
    """D'après la photo du groupe Prosuma : hangar crème, toit de tôle sur grosses poutres, bandeau de vitres hautes,
    frise rouge et panneaux verts, grand panneau jaune sur le toit."""
    m = Model('cash_sans_coeur', 1024, 35, .5)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'Cream', -11.7, 11.7, F, 7.8, 5.2, [(-2.8, 2.8)], 3.)
    m.prism('Cream', [(F + .3, 5.2), (7.75, 5.2), (7.75, 5.5), (F + .3, 6.6)], -11.65, 11.65)
    slope = lambda z: 6.95 - (z - F) * .1
    m.prism('Tin', [(-8., slope(-8.)), (8., slope(8.)), (8., slope(8.) - .12), (-8., slope(-8.) - .12)], -12., 12.)
    m.block('EuxBlue', 0, slope(-8.) - .3, -8., 24., .34, .1)
    for i in range(6):
        x = -11.2 + i * 4.48
        m.prism('Cream', [(-7.7, slope(-7.7) - .14), (F + .3, slope(F + .3) - .14), (F + .3, 5.4), (-7.7, slope(-7.7) - .5)], x - .16, x + .16)
    glazing(m, -11., 11., 3.95, F - .14, 1.35, 'DarkGrey', 'cVcVcVcVcV', 1)
    m.block('HeartRed', 0, 3.15, F - .08, 23.5, .62, .24, .03)
    # Frise qui s'enroule au bout, comme sur la photo.
    arc(m, 'HeartRed', 10.25, 2.11, F - .2, 1.04, 1.66, -90, 90, .12, 10)
    for i, (x, title) in enumerate(((-9.6, 'GROS'), (-6.6, 'DEMI-GROS'), (-3.9, 'DÉTAIL'), (4.4, 'CARTON'), (7.4, 'SAC'))):
        m.block('NutGreen', x, .1, F - .05, 2.5, 2.95, .14)
        star = [(x + math.cos(a) * r, 1.65 + math.sin(a) * r * .8) for k in range(18) for a, r in ((math.radians(k * 20), 1.1 if k % 2 else .78),)]
        m.front('White' if i % 2 else 'Yellow', star, F - .16, F - .1)
        words(m, 'HeartRed', title, x, 1.65, F - .18, .46, 1.7)
    entrance(m, 0, .12, F, 4.8, 2.5, 'HeartRed', 'HeartRed', 'ENTRÉE', .6)
    m.block('Yellow', -2.2, 7.2, -6.3, 14.6, 3.1, .16)
    words(m, 'HeartRed', 'CASH SANS CŒUR', -2.9, 9.35, -6.4, 1.6, 12.2)
    words(m, 'EuxBlue', 'Le gros prix ? Jamais vu.', -2.9, 8.2, -6.4, .6, 10.)
    logo_heart(m, 4.2, 9.1, -6.4, .85)
    for i in range(4):
        u = -8.8 + i * 4.4
        m.beam('Grey', (u, 9.6, -6.2), (u, slope(-3.6), -3.6), .08, .08)
        m.beam('Anthracite', (u, 10.3, -6.3), (u, 10.6, -7.1), .05, .05)
        m.block('Anthracite', u, 10.45, -7.2, .3, .16, .24)
    # Petit kiosque de consigne contre la façade.
    m.block('Rust', 8.6, .1, -6.5, 2.6, 2.3, 1.5, .03)
    m.panel('Tin', [(7.1, 2.75, -5.7), (10.1, 2.75, -5.7), (10.1, 2.4, -7.6), (7.1, 2.4, -7.6)], .05)
    m.block('Void', 8.6, 1., -7.26, 1.7, 1., .04)
    m.block('Yellow', 8.6, 2.5, -7.62, 1.8, .42, .05)
    words(m, 'HeartRed', 'Consigne', 8.6, 2.71, -7.66, .28, 1.6)
    trolleys(m, -5.6, -6.8, 7, 'HeartRed', roof=False)
    pallet(m, -10.6, -6.8, 'Cardboard', 4)
    pallet(m, -9.2, -6.8, 'SkyBlue', 3, 6.)
    service(m, 11.75, 2.6, 270)
    m.save()


def sokosse():
    """Sans photo trouvée, composé : supermarché de galerie, arcade de colonnes ocre, tuiles et étage de bureaux."""
    m = Model('sokosse', 1024, 35, .4)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, 'Cream', -11.7, 11.7, F + 1., 8., 7.2, [(-11.2, -3.2), (-2.8, 2.8), (3.2, 11.2)], 3.5)
    glazing(m, -11.2, -3.2, .14, F + 1., 3.3, 'SokoTerra', 'rvrv', 3, 2.5)
    glazing(m, 3.2, 11.2, .14, F + 1., 3.3, 'SokoTerra', 'vrvr', 5, 2.5)
    entrance(m, 0, .12, F + 1., 5., 2.7, 'SokoTerra', 'EchoViolet')
    m.block('Cream', 0, 3.7, F - .1, 23.6, 1.7, 2.3, .04)
    for i in range(7):
        x = -11.3 + i * 22.6 / 6
        if i != 3:
            m.column('SokoTerra', x, .1, F - .85, .3, .26, 3.6, 12)
            m.block('Cream', x, 3.45, F - .85, .8, .25, .8)
    m.prism('Tile', [(F - 1.7, 5.3), (F + 1.1, 6.35), (F + 1.1, 6.15), (F - 1.7, 5.1)], -12, 12)
    for i in range(24):
        m.prism('Tile', [(F - 1.7, 5.36), (F + 1.1, 6.42), (F + 1.1, 6.3), (F - 1.7, 5.24)], -11.75 + i - .16, -11.75 + i + .16)
    m.block('EchoViolet', 0, 3.85, F - 1.32, 13.2, 1.3, .2, .04)
    words(m, 'White', 'Sokossé', -.9, 4.5, F - 1.44, 1.1, 8., .1)
    arc(m, 'Yellow', 4.6, 4.5, F - 1.44, .28, .48, 50, 310, .08, 10)
    arc(m, 'SokoTerra', 5.2, 4.5, F - 1.44, .28, .48, -130, 130, .08, 10)
    ribbon(m, 0, 6.35, F + 1., 22.6, .7, 'SokoTerra')
    roof(m, 0, 7.2, 2., 23.4, 12., 'Cream', 6)
    trolleys(m, 8.7, -7.3, 6, 'EchoViolet', roof=False)
    for x in (-9.4, -5.6):
        shrub(m, x, -7.4, 2.4, .6, int(x) % 5, 'SokoTerra')
    bollards(m, (-3., -1.5, 1.5, 3.), -7.75)
    service(m, 11.75, 3., 270)
    m.save()


# ---------------------------------------------------------------- Hypermarchés : 38 m sur 22, façade à -8.6

H = -8.6


def hyper_eux():
    """Sans photo trouvée (il occupe l'ancien supermarché d'un centre) ; pierre blanche et vague, comme le Super Eux du Plateau."""
    m = Model('hyper_eux', 1024, 35, .3)
    pavement(m, -19, 19, -11., H + .3)
    shell(m, 'White', -18.7, 18.7, H, 11., 8.2, [(-13.4, 13.4)], 4.3)
    joints(m, 'Cladding', 0, 4.3, H, 37.4, 3.9, 11, 4)
    for side in (-1, 1):
        m.block('Grey', side * 16.1, 0, H - .02, 5.3, 2.6, .1)
        m.block('Grey', side * 18.72, 0, 1.2, .08, 2.6, 19.4)
        poster(m, side * 16., 2.9, H - .02, 3.4, 4.4, ('EuxCoral', 'EuxBlue')[side > 0], ('MARCHÉ', 'MAISON')[side > 0])
    top = [(-14.4 + i * 1.8, 4.75 + .55 * math.cos((i - 8) / 8 * 2 * math.pi)) for i in range(17)]
    m.front('Stone', top + [(x, y - .34) for x, y in reversed(top)], H - 2.3, H + .1)
    m.block('EuxBlue', 0, 3.75, H - .1, 27., .3, .5)
    glazing(m, -13.3, -3.8, .14, H + .1, 3.6, 'EuxBlue', 'rVrV', 3, 2.7)
    glazing(m, 3.8, 13.3, .14, H + .1, 3.6, 'EuxBlue', 'VrVr', 5, 2.7)
    entrance(m, 0, .12, H + .1, 7.4, 2.9, 'EuxBlue', 'Stone', 'ENTRÉE', 1.)
    logo_pair(m, 2.6, 6.7, H, 1.2)
    words(m, 'EuxBlue', 'HYPER', -4.5, 6.7, H - .02, 2.7, 11., .16)
    words(m, 'EuxBlue', 'EUX', 7.6, 6.7, H - .02, 2.7, 7., .16)
    words(m, 'EuxBlue', 'HYPER EUX', 18.76, 6., 1., 1.5, 11., 0., 270)
    roof(m, 0, 8.2, 1.4, 37.4, 19., 'White', 7, 3, 3)
    trolleys(m, 9., -10., 6, 'EuxCoral')
    bollards(m, (-4.2, -2.4, 2.4, 4.2), -10.7)
    service(m, 18.8, 6., 270)
    m.save()


def rond_point_hyper():
    """D'après l'hypermarché du centre de Marcory : longs murs gris de biais, entrée noire qui se penche, lettres sur le toit."""
    m = Model('rond_point_hyper', 1024, 35, .3)
    pavement(m, -19, 19, -11., H + .3)
    m.block('Cladding', 0, 0, 1.6, 37.4, 6.4, 18.8, .04)
    # Murs de façade : deux plans gris, l'un devant l'autre, au sommet incliné.
    for x0, x1, y0, y1, z in ((-19, -4.2, 6.2, 7.4, H), (4.2, 19, 7.4, 6.2, H)):
        m.front('DarkGrey', [(x0, 0), (x1, 0), (x1, y1), (x0, y0)], z - .2, z + .5)
        for k in range(1, 4):
            m.block('Anthracite', (x0 + x1) / 2, k * 1.55, z - .21, x1 - x0, .04, .02)
        for i in range(1, 6):
            m.block('Anthracite', x0 + (x1 - x0) * i / 6, 0, z - .21, .04, 6.1, .02)
    # Entrée : portique noir aux joues obliques.
    for side in (-1, 1):
        m.front('Anthracite', [(side * 4.4, 0), (side * 3.2, 0), (side * 3.9, 5.2), (side * 5.6, 7.9), (side * 5.2, 5.)], H - 2.2, H + .6)
    m.front('Anthracite', [(-5.6, 7.9), (5.6, 8.5), (4.6, 5.4), (-4.4, 5.2)], H - 2.4, H + .6)
    m.block('DarkGlass', 0, 3.2, H - .2, 7.6, 2.2, .1)
    glazing(m, -3.7, 3.7, 3.25, H - .25, 2.1, 'Anthracite', 'VVVV')
    entrance(m, 0, .12, H, 6.4, 2.75, 'Anthracite', 'RingRed', 'BIENVENUE')
    for x in (-15.2, -9.4, 9.4):
        m.block('DarkGlass', x, 2.6, H - .22, 1.9, 1.9, .06)
    m.block('EchoYellow', -5.8, 0, H - .3, 1., 6.9, .3)
    for x, paint, title in ((6.8, 'RingRed', 'FRAIS'), (13.4, 'RingBlue', 'MODE')):
        m.block('White', x, 1., H - .26, 1.6, 4., .06)
        m.block(paint, x, 1.1, H - .3, 1.4, 2.4, .04)
        words(m, paint, title, x, 4.2, H - .3, .42, 1.4)
    m.block('RingBlue', 16.6, 0, H - .5, 1.9, 6.6, .5, .03)
    words(m, 'White', 'P', 16.6, 5.4, H - .77, 1.1)
    chassis(m, 'RingBlue', 'Rond-Point', 11.6, 6.4, H + .25, 2.5, 12.6, 1.)
    m.beam('Grey', (3.4, 6.6, H + .35), (3.4, 9.4, H + .35), .1, .1)
    logo_ring(m, 3.4, 9.6, H + .25, 1.3)
    m.block('Concrete', 0, 6.4, 1.9, 37., .06, 18.)
    parapet(m, 'Cladding', 0, 6.4, 1.6, 37.4, 18.8, .5, .22)
    for x in (-12, -4, 4, 12):
        skylight(m, x, 6.45, 2.4, 3.2, 6.)
    for i in range(3):
        air(m, -8 + i * 8., 6.45, 8., 2., 1.5)
    trolleys(m, -9., -10., 9, 'RingBlue')
    trolleys(m, 9.6, -10., 9, 'RingBlue')
    bollards(m, [-17.5 + i * 2.5 for i in range(5)] + [5. + i * 2.5 for i in range(6)], -10.75, 'White')
    for x in (-1.9, 0, 1.9):
        m.block('RingRed', x, 3.05, H - 1.72, 1.4, .02, .02)
    service(m, 18.75, 6., 270)
    m.save()


def hyper_hate():
    """D'après celui du centre du sud : bardage bleu à lames, socle clair, lettres sur charpente, tour de verre et de tubes
    sous un toit rouge en aile."""
    m = Model('hyper_hate', 1024, 35, .3)
    pavement(m, -19, 19, -11., H + .3)
    m.block('EuxBlue', -4., 1.7, 1.2, 29.6, 5.1, 19.4)
    m.block('Cream', -4., 0, 1.2, 29.7, 1.7, 19.5)
    for i in range(15):
        m.block('RingBlue', -4., 1.85 + i * .33, H + .08, 29.62, .13, .16)
        for side in (0, 1):
            m.block('RingBlue', -18.8 if not side else 10.78, 1.85 + i * .33, 1.2, .14, .13, 19.2)
    # Ligne rouge brisée à gauche.
    zig = [(-18.9, 3.2), (-13.2, 6.1), (-10.4, 6.1)]
    for (x0, y0), (x1, y1) in zip(zig, zig[1:]):
        m.front('RingRed', [(x0, y0), (x1, y1), (x1, y1 + .5), (x0, y0 + .5)], H - .9, H + .1)
    m.block('RingRed', -18.9, 0, H - .4, .5, 3.6, .6)
    words(m, 'KingGold', 'Hyper', -7.6, 8.15, H + .15, 2.8, 8., .2)
    words(m, 'IciGreen', 'HÂTE', .6, 8.3, H + .15, 3., 8., .2)
    for i in range(7):
        u = -11.6 + i * 2.5
        m.beam('White', (u, 6.8, H + .4), (u, 9.2, H + .4), .08, .08)
        m.beam('White', (u, 6.8, H + 1.5), (u, 8.8, H + .45), .05, .05)
    for y in (7.4, 9.1):
        m.beam('White', (-12, y, H + .4), (3.6, y, H + .4), .08, .08)
    # Tour d'angle : verre, ossature blanche, joue rouge, toit en aile.
    m.block('RingRed', 15.6, 0, 1.4, 6.4, 8.2, 18.6)
    for k in range(14):
        m.block('HasteRed', 18.82, .4 + k * .56, 1.4, .06, .2, 18.4)
    m.block('Glass', 14.4, 3.4, H - .1, 7.4, 6.8, 2.6)
    for i in range(8):
        m.block('White', 10.75 + i * 7.3 / 7, 3.4, H - 1.45, .1, 6.8, .12)
    for k in range(11):
        m.block('White', 14.4, 3.5 + k * .65, H - 1.48, 7.4, .07, .1)
    m.front('RingRed', [(9.6, 9.9), (19., 11.5), (19., 11.85), (9.6, 10.3)], H - 2.3, H + 6.5)
    m.block('White', 14.4, 8., 0, 7., 2.1, 8.)
    # Portique de tubes au-dessus des portes.
    for x in (7.2, 9.6, 12., 14.4, 16.8, 18.7):
        m.block('White', x, .1, H - 1.9, .12, 3.4, .12)
        m.beam('White', (x, 3.4, H - 1.9), (x, 3.4, H), .08, .08)
    for y in (2.75, 3.45):
        m.beam('White', (7.2, y, H - 1.9), (18.8, y, H - 1.9), .09, .09)
    for i in range(9):
        m.beam('White', (7.2 + i * 1.28, 2.75, H - 1.9), (8.48 + i * 1.28, 3.45, H - 1.9), .05, .05)
    glazing(m, 10.9, 18.6, .14, H - .06, 2.6, 'White', 'rVrVr', 5, 2.2)
    entrance(m, 8.8, .12, H, 4., 2.4, 'White', 'IciGreen', 'ENTRÉE', .7)
    m.block('Concrete', -4, 6.8, 1.2, 29.2, .06, 19.)
    parapet(m, 'EuxBlue', -4., 6.8, 1.2, 29.6, 19.4, .4, .2)
    for i in range(3):
        air(m, -12 + i * 6., 6.86, 3., 2.2, 1.7, 1.1)
        skylight(m, -9 + i * 6., 6.86, -1.5, 2.4, 4.)
    trolleys(m, 2.6, -10., 9, 'IciGreen')
    bollards(m, [6.8 + i * 1.9 for i in range(7)], -10.75, 'PrisOrange')
    service(m, -18.85, 4., 90)
    m.save()


# ---------------------------------------------------------------- Supérettes : 12 m sur 10

G, KERB = -3.4, -5.


def mon_oh_champ():
    """D'après la photo d'un Oh Champ de quartier : grand bandeau de panneaux gris sombre, poteaux de bois rond, débord de toit clair."""
    m = Model('mon_oh_champ', 1024, 35, .3)
    pavement(m, -6, 6, KERB, G + .3)
    shell(m, 'Cream', -5.8, 5.8, G, 4.9, 4.9, [(-5.4, -1.3), (-1.1, 1.7), (1.9, 5.4)], 2.9)
    m.block('Anthracite', 0, 2.95, G - .3, 11.8, 2.2, .5, .02)
    joints(m, 'Black', 0, 2.95, G - .55, 11.8, 2.2, 8, 3)
    m.block('Cladding', 0, 5.65, G + .5, 12., .22, 3.4, .03)
    for x in (-5.5, -1.2, 1.8, 5.5):
        m.column('PrisOrange', x, .1, G - .4, .13, .12, 5.6, 10)
    logo_field(m, -4.4, 4.35, G - .56, .62)
    words(m, 'FieldRed', 'Mon Oh Champ', .9, 4.35, G - .57, 1.3, 8.8, .1)
    m.front('FieldRed', [(-.6, 3.7), (5., 3.7), (4.8, 3.15), (-.3, 3.15)], G - .62, G - .55)
    words(m, 'White', 'le petit d’à côté', 2.2, 3.42, G - .64, .32, 4.4)
    glazing(m, -5.4, -1.3, .14, G, 2.7, 'White', 'rv', 3, 2.2)
    glazing(m, 1.9, 5.4, .14, G, 2.7, 'White', 'vr', 5, 2.2)
    entrance(m, .3, .12, G, 2.6, 2.45, 'White', 'FieldRed', 'ENTRÉE', .35)
    roof(m, 0, 4.9, .9, 11.6, 8., 'Cream', 2, 1, 2)
    fruit(m, 4., -4.3, 1.9, 2)
    trolleys(m, -4.1, -4.4, 5, 'FieldRed', roof=False)
    m.save()


def bon_pris():
    """D'après celui d'Adjamé Liberté : haut mur jaune en trois pans, soubassement bleu et rouge, grilles jaunes, « GROS, DEMI-GROS, DÉTAIL »."""
    m = Model('bon_pris', 1024, 35, .5)
    pavement(m, -6, 6, KERB, G + .3)
    shell(m, 'Yellow', -5.9, 5.9, G, 4.9, 8.2, [(-1.4, 1.8)], 2.9)
    m.block('Yellow', .2, 2.9, G - .15, 5.4, 5.6, .3, .02)
    for x in (-2.55, 2.95):
        m.block('Orange', x, 2.9, G - .18, .12, 5.6, .3)
    m.block('Orange', .2, 8.4, G - .15, 5.7, .14, .4)
    # L'hameçon qui a pris une étiquette : le bonhomme de la maison, un de chaque côté.
    for side in (-1, 1):
        x = .2 + side * 4.25
        logo_tag(m, x, 6.1, G - .02, .95)
    words(m, 'EuxBlue', 'Supermarché', .2, 7.75, G - .32, .45, 3.6)
    words(m, 'HasteRed', 'BON', -1.15, 6.55, G - .32, 1.45, 2.6, .06)
    words(m, 'HasteRed', 'PRIS', 1.6, 6.55, G - .32, 1.45, 2.6, .06)
    words(m, 'RingRed', 'GROS - DEMI-GROS - DÉTAIL', .2, 4.6, G - .32, .3, 4.6)
    m.block('Yellow', 0, 2.95, G - .6, 11.9, .42, 1.2, .03)
    words(m, 'EuxBlue', 'Le poisson, c’est le prix', -2.4, 3.16, G - 1.22, .28, 5.4)
    words(m, 'RingRed', 'Pris qui croyait payer', 3.2, 3.16, G - 1.22, .28, 4.6)
    for x0, x1 in ((-5.9, -1.4), (1.8, 5.9)):
        m.block('EuxBlue', (x0 + x1) / 2, 0, G - .03, x1 - x0, .85, .1)
        m.block('RingRed', (x0 + x1) / 2, .85, G - .03, x1 - x0, .12, .12)
    words(m, 'Anthracite', 'ENTRÉE', .2, 2.68, G - .14, .36, 2.)
    shelves(m, .2, .1, G + .3, 3., 2.4, 4)
    for side, x in ((-1, -1.05), (1, 1.45)):
        for k in range(5):
            m.beam('Yellow', (x - .3, .15 + k * .45, G - .1), (x + .3, .6 + k * .45, G - .1), .05, .05)
            m.beam('Yellow', (x + .3, .15 + k * .45, G - .12), (x - .3, .6 + k * .45, G - .12), .05, .05)
    m.block('EuxBlue', -3.6, 1.3, G - .03, 2.4, 1., .08)
    m.block('Void', 3.7, 1.35, G - .03, 1.9, .95, .08)
    window(m, -4.7, 4.2, G, 1.5, .8, 'Orange')
    window(m, 4.9, 4.2, G, .8, .7, 'Orange')
    cooler(m, -5.2, 3.4, G)
    roof(m, 0, 8.2, .9, 11.8, 8., 'Yellow', 2, 1, 1, .3)
    tank(m, 3.6, 8.3, 3.)
    pallet(m, -4.6, -4.3, 'Cardboard', 4)
    fruit(m, 4., -4.3, 2., 1, 'RingRed')
    m.save()


def king_cache():
    """Sans photo trouvée, composé d'après les couleurs du rayon (bleu nuit et orange) : rez-de-chaussée d'immeuble habité."""
    m = Model('king_cache', 1024, 35, .6)
    pavement(m, -6, 6, KERB, G + .3)
    shell(m, 'CashBlue', -5.9, 5.9, G, 4.9, 4.2, [(-5.5, -1.7), (-1.5, 1.5), (1.7, 5.5)], 2.9)
    flats(m, 11.8, G + .3, 4.9, 4.2, 2, 'Cream', 'Cladding', 3)
    m.block('CashBlue', 0, 2.95, G - .3, 11.9, 1.2, .6, .04)
    m.block('PrisOrange', 0, 2.85, G - .45, 11.9, .14, .9, .02)
    logo_crown(m, -4.7, 3.55, G - .62, .5)
    words(m, 'White', 'KING CACHE', .7, 3.58, G - .62, 1.1, 8.8, .08)
    glazing(m, -5.5, -1.7, .14, G, 2.65, 'White', 'rv', 3, 2.1)
    glazing(m, 1.7, 5.5, .14, G, 2.65, 'White', 'vr', 6, 2.1)
    entrance(m, 0, .12, G, 2.8, 2.4, 'White', 'PrisOrange', 'ENTRÉE', .3)
    bottles(m, -4.8, -4.4)
    trolleys(m, 3.9, -4.4, 4, 'PrisOrange', roof=False)
    m.save()


def cest_dici():
    """Sans photo de façade trouvée ; les banderoles bleu nuit et orange, les cartons empilés viennent des photos de l'intérieur."""
    m = Model('cest_dici', 1024, 35, .6)
    pavement(m, -6, 6, KERB, G + .3)
    shell(m, 'White', -5.9, 5.9, G, 4.9, 5.4, [(-5.3, -1.), (-.6, 5.3)], 3.3)
    m.prism('Tin', [(-4.9, 5.5), (5., 6.5), (5., 6.62), (-4.9, 5.62)], -6., 6.)
    m.prism('White', [(G + .3, 5.4), (4.85, 5.4), (4.85, 6.45), (G + .3, 5.7)], -5.85, 5.85)
    m.block('CashBlue', 0, 3.5, G - .2, 11.8, 1.6, .4, .03)
    m.block('PrisOrange', 0, 3.36, G - .24, 11.8, .2, .5)
    logo_pin(m, -4.7, 4.35, G - .42, .62)
    words(m, 'White', 'C’EST D’ICI', .6, 4.5, G - .42, 1.15, 8.4, .08)
    words(m, 'PrisOrange', 'Gros - Demi-gros', .6, 3.83, G - .42, .34, 5.)
    glazing(m, -5.3, -1., .14, G, 3., 'CashBlue', 'rr', 3, 2.4)
    # Grand passage ouvert sur l'entrepôt : palettes et cartons jusqu'en haut.
    m.block('Inside', 2.35, .1, G + .5, 5.8, 3.2, .06)
    r = random.Random(8)
    for i in range(8):
        for k in range(5):
            m.block(r.choice(('Cardboard', 'Cardboard', 'SkyBlue', 'White', 'Lemon')), -.2 + i * .72, .12 + k * .52, G + .25, .68, .5, .4)
    m.block('CashBlue', 2.35, 3., G - .02, 5.9, .32, .3)
    for x in (-.65, 5.35):
        m.block('PrisOrange', x, .1, G - .05, .22, 3.2, .3)
    for i in range(3):
        pallet(m, -4.6 + i * 1.5, -4.3, ('Cardboard', 'White', 'Cardboard')[i], 3 + i % 2, i * 5., 'SkyBlue')
    # Le diable du manutentionnaire.
    m.block('RingRed', 3.6, .16, -4.2, .6, .06, .4)
    for u in (-.22, .22):
        m.beam('RingRed', (3.6 + u, .2, -4.), (3.6 + u, 1.45, -3.7), .05, .05)
    for i in range(2):
        m.block('Cardboard', 3.6, .22 + i * .4, -4.2, .52, .38, .4)
    for x in (-3, 2):
        air(m, x, 6., 2., 1.6, 1.3)
    m.save()


def cite_deja():
    """Sans photo trouvée, composé : supérette de carrefour à l'angle coupé, bandeau bleu ciel et rose, logements au-dessus."""
    m = Model('cite_deja', 1024, 35, .5)
    pavement(m, -6, 6, KERB, G + .3)
    plan = [(-5.9, 4.9), (-5.9, G), (3.4, G), (5.9, G + 2.5), (5.9, 4.9)]
    def slab(paint, y, h, grow=0.):
        pts = [(x + grow * (1 if x > 0 else -1), (z - grow if z < 4 else z)) for x, z in plan]
        n = len(pts)
        m.mesh(paint, [(x, v, z) for v in (y, y + h) for x, z in pts], [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])
    slab('White', 0, 7.4)
    slab('DejaSky', 3., 1.1, .25)
    slab('DejaPink', 2.86, .16, .42)
    slab('Cladding', 7.4, .3, .1)
    glazing(m, -5.6, -2.6, .14, G - .1, 2.65, 'White', 'cv', 4, 2.1)
    glazing(m, .2, 3.2, .14, G - .1, 2.65, 'White', 'vc', 6, 2.1)
    poster(m, -4.8, .5, G - .16, 1., 1.7, 'DejaPink', 'LAIT')
    entrance(m, -1.2, .12, G - .1, 2.6, 2.4, 'White', 'DejaPink', 'ENTRÉE', .3)
    with m.at(4.65, 0, G + 1.25, 315):
        for i in range(2):
            m.block('LightGlass', -.75 + i * 1.5, .14, -.04, 1.4, 2.65, .06)
        logo_again(m, 0, 5.4, -.06, 1.05)
    words(m, 'White', 'Cité Déjà', -1.2, 3.56, G - .3, 1.05, 7.6, .08)
    for i in range(4):
        window(m, -4.7 + i * 2.3, 5., G, 1.3, 1.35, 'DejaSky')
    cooler(m, -3.5, 4.5, G)
    cooler(m, 1.1, 4.5, G)
    tank(m, -3., 7.7, 3.)
    dish(m, 2., 7.7, 0.)
    bottles(m, -5., -4.4)
    fruit(m, 1.8, -4.4, 2., 3, 'DejaPink')
    m.save()


def sober(name, title, slogan, wall, band, ink, logo):
    """Sans photo trouvée : hangar de zone commerciale, bandeau de couleur, vitrine et auvent."""
    m = Model(name, 1024, 35, .35)
    pavement(m, -12, 12, CURB, F + .3)
    shell(m, wall, -11.7, 11.7, F, 8., 6.8, [(-9.6, -3.2), (-3., 3.), (3.2, 9.6)], 3.4)
    ribbed(m, 'Cladding', 0, .3, 1.2, 23.4, 13.5, 6.3, 1.5)
    m.block(band, 0, 3.7, F - .15, 23.8, 2.7, .5, .04)
    logo(m, -7.8, 5.05, F - .42, 1.05)
    words(m, ink, title, 1., 5.3, F - .42, 1.7, 13.5, .12)
    words(m, ink, slogan, 1., 4.15, F - .42, .46, 11.)
    glazing(m, -9.6, -3.2, .14, F, 3.2, 'Anthracite', 'rvvr', 3, 2.5)
    glazing(m, 3.2, 9.6, .14, F, 3.2, 'Anthracite', 'rvvr', 7, 2.5)
    entrance(m, 0, .12, F, 5., 2.65, 'Anthracite', band)
    roof(m, 0, 6.8, 1.5, 23.4, 13., wall, len(title))
    trolleys(m, 8.4, -7., 6, band)
    pallet(m, -10.2, -6.8, 'Cardboard', 3)
    bollards(m, (-3.4, -1.8, 1.8, 3.4), -7.7)
    service(m, 11.78, 3., 270)
    m.save()


def cash_eux():
    sober('cash_eux', 'Cash Eux', 'Le gros prix, c’est pour eux', 'White', 'EuxCoral', 'White', logo_pair)


def leader_prise():
    sober('leader_prise', 'Leader Prise', 'Branché sur les petits prix', 'Cream', 'HasteRed', 'Lemon', logo_plug)


def baleine_deco():
    sober('baleine_deco', 'Baleine Déco', 'Des meubles, grand comme ça', 'Cladding', 'CashBlue', 'White', logo_whale)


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


MODELS = {f.__name__: f for f in (super_eux, oh_champ, rond_point_marche, super_echo, casse_noix, cash_sans_coeur, sokosse, hyper_eux, rond_point_hyper, hyper_hate,
                                  mon_oh_champ, king_cache, bon_pris, cest_dici, cite_deja, cash_eux, leader_prise, baleine_deco)}
MODELS.update(parking_24=lambda: parking('parking_24', 24.), parking_40=lambda: parking('parking_40', 40.))
