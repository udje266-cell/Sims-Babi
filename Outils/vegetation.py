"""Végétation du style « Stylized Premium » : une planche de feuilles commune, des arbres, une haie, des jardinières.

    python3 vegetation.py

Tout se dessine avec une seule matière (Shaders/Feuillage.shader). Couleur des sommets : rouge = ombre du feuillage,
vert = part du vent, bleu = feuille (laisse passer le soleil). Coordonnées du jeu : x à droite, y en haut, z vers le fond.
"""
import json
import math
import os
import struct

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

RESOURCES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SimsBabi', 'Resources')
SIZE, FINE = 1024, 2
# Les cases de la planche, en fractions : gauche, haut, droite, bas.
LEAVES, YOUNG, FLOWERS, BARK = (0, 0, .5, .5), (.5, 0, 1, .5), (0, .5, .5, 1), (.5, .5, .75, 1)
PLAIN = {name: (.75 + .125 * (i % 2) + .0625, .5 + .125 * (i // 2) + .0625) for i, name in enumerate(('creme', 'granit', 'bronze', 'terre', 'ombre', 'dalle'))}
TONES = {'creme': (216, 203, 178), 'granit': (120, 112, 102), 'bronze': (98, 74, 50), 'terre': (74, 54, 40), 'ombre': (30, 52, 36), 'dalle': (176, 168, 154)}


# ---------------------------------------------------------------- Planche

def leaf(pen, x, y, angle, length, width, color):
    """Une feuille : deux moitiés, l'une au soleil, et sa nervure."""
    along, across = np.array((math.cos(angle), math.sin(angle))), np.array((-math.sin(angle), math.cos(angle)))
    steps = np.linspace(0, 1, 11)
    spine = [np.array((x, y)) + along * length * t + across * width * .18 * math.sin(t * 3) for t in steps]
    for side, light in ((-1, 1.13), (1, .87)):
        rim = [p + across * side * width * math.sin(math.pi * t ** 1.15) ** .62 for p, t in zip(spine, steps)]
        pen.polygon([tuple(p) for p in spine + rim[::-1]], fill=tuple(int(min(255, c * light)) for c in color) + (255,))
    pen.line([tuple(p) for p in spine], fill=tuple(int(min(255, c * 1.3 + 8)) for c in color) + (255,), width=max(2, int(width * .09)))


def cluster(seed, dark, light, count, long, flower=None):
    """Un bouquet de feuilles vu de face : les plus basses d'abord, sombres, puis les plus claires au-dessus."""
    n, rng = SIZE // 2 * FINE, np.random.default_rng(seed)
    image = Image.new('RGBA', (n, n))
    pen = ImageDraw.Draw(image)
    for i in range(count):
        t = i / count
        angle, reach = i * 2.39996 + rng.uniform(-.3, .3), n * (.33 - .27 * t) * rng.uniform(.75, 1.12)
        x, y = n / 2 + math.cos(angle) * reach, n / 2 + math.sin(angle) * reach
        tone = (np.array(dark) * (1 - t) + np.array(light) * t) * rng.uniform(.88, 1.12)
        size = n * long * rng.uniform(.8, 1.1)
        leaf(pen, x - math.cos(angle) * size * .3, y - math.sin(angle) * size * .3, angle + rng.uniform(-.55, .55), size, size * .27, tone)
    for i in range(0 if flower is None else 9):
        # Des boules d'ixora : beaucoup de petites fleurs à quatre pétales.
        angle, reach = i * 2.39996, n * .1 * math.sqrt(i) * 1.05
        cx, cy = n / 2 + math.cos(angle) * reach, n / 2 + math.sin(angle) * reach
        for k in range(26):
            a, r = k * 2.39996, n * .0135 * math.sqrt(k)
            px, py, w = cx + math.cos(a) * r, cy + math.sin(a) * r, n * .013
            tone = tuple(int(min(255, c * rng.uniform(.86, 1.1) * (1.08 - .1 * r / (n * .06)))) for c in flower) + (255,)
            for q in range(4):
                b = a + q * math.pi / 2
                ex, ey = px + math.cos(b) * w * .7, py + math.sin(b) * w * .7
                pen.ellipse((ex - w * .62, ey - w * .62, ex + w * .62, ey + w * .62), fill=tone)
            pen.ellipse((px - w * .25, py - w * .25, px + w * .25, py + w * .25), fill=(250, 214, 150, 255))
    return image


def atlas():
    n = SIZE * FINE
    sheet = Image.new('RGBA', (n, n))
    sheet.paste(cluster(3, (34, 62, 40), (76, 108, 58), 74, .25), (0, 0))
    sheet.paste(cluster(8, (42, 74, 44), (102, 132, 68), 74, .23), (n // 2, 0))
    sheet.paste(cluster(5, (34, 62, 40), (74, 106, 58), 80, .2, (226, 98, 74)), (0, n // 2))
    # L'écorce : des fibres en hauteur, quelques plaques.
    rng = np.random.default_rng(2)
    w, h = n // 4, n // 2
    fibre = np.array(Image.fromarray((rng.uniform(0, 255, (12, 40))).astype('u1')).resize((w, h), Image.BICUBIC), float) / 255
    fine = np.array(Image.fromarray((rng.uniform(0, 255, (60, 128))).astype('u1')).resize((w, h), Image.BICUBIC), float) / 255
    bark = np.array((126, 104, 82)) * (.72 + .34 * fibre + .2 * fine)[..., None]
    sheet.paste(Image.fromarray(np.clip(bark, 0, 255).astype('u1')).convert('RGBA'), (n // 2, n // 2))
    pen = ImageDraw.Draw(sheet)
    for name, (u, v) in PLAIN.items():
        pen.rectangle(((u - .0625) * n, (v - .0625) * n, (u + .0625) * n, (v + .0625) * n), fill=TONES[name] + (255,))
    sheet = sheet.resize((SIZE, SIZE), Image.LANCZOS)
    # Sous le vide, du vert : sinon un liseré clair borde les feuilles de loin.
    alpha, color = sheet.getchannel('A'), sheet.convert('RGB')
    solid = Image.new('RGB', sheet.size, (56, 84, 50))
    solid.paste(color, mask=alpha.point(lambda a: 255 if a > 200 else 0))
    grown = solid.filter(ImageFilter.GaussianBlur(6))
    grown.paste(color, mask=alpha.point(lambda a: 255 if a > 200 else 0))
    grown.putalpha(alpha)
    folder = os.path.join(RESOURCES, 'Textures', 'Vegetation')
    os.makedirs(folder, exist_ok=True)
    grown.save(os.path.join(folder, 'feuillage.png'), optimize=True)


# ---------------------------------------------------------------- Formes

def unit(v):
    v = np.asarray(v, float)
    return v / (np.linalg.norm(v) or 1)


class Plant:
    def __init__(self, name):
        self.name, self.points, self.normals, self.uvs, self.colors, self.faces = name, [], [], [], [], []

    def add(self, points, normals, uvs, colors, faces):
        start = len(self.points)
        self.points += [tuple(p) for p in points]
        self.normals += [tuple(unit(n)) for n in normals]
        self.uvs += uvs
        self.colors += colors
        self.faces += [tuple(start + i for i in f) for f in faces]

    def limb(self, points, radii, sides=8, sway=0.):
        """Tronc ou branche en écorce, lisse."""
        ps, ns, uv, cs, fs, length = [], [], [], [], [], 0.
        for i, p in enumerate(points):
            p = np.array(p, float)
            ahead = unit(np.array(points[min(i + 1, len(points) - 1)], float) - np.array(points[max(i - 1, 0)], float))
            side = unit(np.cross(ahead, (0, 0, 1) if abs(ahead[2]) < .9 else (1, 0, 0)))
            up = np.cross(side, ahead)
            length += np.linalg.norm(p - np.array(points[max(i - 1, 0)], float))
            for k in range(sides + 1):
                a = 2 * math.pi * k / sides
                n = side * math.cos(a) + up * math.sin(a)
                ps.append(p + n * radii[i])
                ns.append(n)
                uv.append((BARK[0] + (.02 + .96 * k / sides) * .25, .99 - min(.98, length / 5) * .48))
                cs.append((.62 + .38 * min(1., i / 2), sway * i / len(points), 0., 1.))
        for i in range(len(points) - 1):
            for k in range(sides):
                a, b = i * (sides + 1) + k, (i + 1) * (sides + 1) + k
                fs += [(a, b, a + 1), (a + 1, b, b + 1)]
        self.add(ps, ns, uv, cs, fs)

    def lathe(self, tone, center, rings, sides=20, square=None):
        """Volume tourné ; square = (demi-largeur, demi-profondeur) pour un bac aux coins arrondis."""
        uv, c = PLAIN[tone], np.array(center, float)

        def rim(r):
            out = []
            for k in range(sides):
                a = 2 * math.pi * (k + .5) / sides
                x, z = math.cos(a), math.sin(a)
                if square:
                    # r rentre ou sort le bord ; au-delà du milieu, il s'arrête.
                    corner = .12
                    out.append(tuple(math.copysign(max(0, half - corner + r), v) + v * corner * min(1, max(0, 1 + r / half)) for v, half in ((x, square[0]), (z, square[1]))))
                else:
                    out.append((x * r, z * r))
            return out

        for (r0, y0), (r1, y1) in zip(rings, rings[1:]):
            low, high = rim(r0), rim(r1)
            for k in range(sides):
                j = (k + 1) % sides
                quad = [c + (low[k][0], y0, low[k][1]), c + (high[k][0], y1, high[k][1]), c + (high[j][0], y1, high[j][1]), c + (low[j][0], y0, low[j][1])]
                def normal(k):
                    a = 2 * math.pi * (k + .5) / sides
                    return np.array((math.cos(a) * (y1 - y0), r0 - r1, math.sin(a) * (y1 - y0))) if abs(y1 - y0) + abs(r1 - r0) > 1e-6 else np.array((0, 1, 0))
                shade = [.72 if y < .06 else 1. for y in (y0, y1, y1, y0)]
                self.add(quad, [normal(k), normal(k), normal(j), normal(j)], [uv] * 4, [(s, 0., 0., 1.) for s in shade], [(0, 1, 2), (0, 2, 3)])

    def core(self, center, radius, sway):
        """Le cœur sombre d'une boule de feuilles : on ne voit pas à travers, et il coûte moins que des feuilles."""
        top, rows, sides = [], 4, 7
        for i in range(rows + 1):
            for k in range(sides):
                a, b = math.pi * i / rows, 2 * math.pi * (k + i % 2 * .5) / sides
                top.append(np.array((math.sin(a) * math.cos(b), math.cos(a), math.sin(a) * math.sin(b))))
        faces = []
        for i in range(rows):
            for k in range(sides):
                a, b, c, d = i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + k, (i + 1) * sides + (k + 1) % sides
                if i: faces.append((a, b, c))
                if i < rows - 1: faces.append((b, d, c))
        self.add([np.array(center) + v * radius for v in top], top, [PLAIN['ombre']] * len(top), [(.8, sway, 0., 1.)] * len(top), faces)

    def card(self, center, out, normal, size, cell, spin, shade, sway):
        """Un bouquet : un carré dont l'éclairage suit la forme de l'arbre, pas la sienne."""
        out = unit(out)
        side = unit(np.cross(out, (0, 1, 0) if abs(out[1]) < .9 else (1, 0, 0)))
        up = np.cross(side, out)
        a, b = side * math.cos(spin) + up * math.sin(spin), up * math.cos(spin) - side * math.sin(spin)
        u0, v0, u1, v1 = cell
        self.add([np.array(center) + (a * x + b * y) * size for x, y in ((-1, -1), (-1, 1), (1, 1), (1, -1))],
                 [unit(np.asarray(normal) + .35 * (a * x + b * y)) for x, y in ((-1, -1), (-1, 1), (1, 1), (1, -1))],
                 [(u0, v1), (u0, v0), (u1, v0), (u1, v1)], [(shade, sway, 1., 1.)] * 4, [(0, 1, 2), (0, 2, 3)])

    def ball(self, rng, center, radius, count, size, middle, cells=(LEAVES, LEAVES, YOUNG), sway=.6, core=.72, low=-.55):
        """Une boule de feuillage : radius par axe, middle = centre de tout l'arbre."""
        center, radius = np.array(center, float), np.array(radius, float)
        if core: self.core(center, radius * core, sway)
        for i in range(count):
            y = 1 - (1 - low) * (i + .5) / count
            a, r = i * 2.39996 + rng.uniform(-.25, .25), math.sqrt(max(0, 1 - y * y))
            way = np.array((math.cos(a) * r, y, math.sin(a) * r))
            at = center + way * radius * rng.uniform(.8, 1.)
            tilt = unit(way + rng.uniform(-.38, .38, 3))
            whole = unit(at - np.array(middle))
            light = cells[int(rng.integers(len(cells)))] if y > -.1 else cells[0]
            self.card(at, tilt, unit(way * .55 + whole * .6 + np.array((0, .15, 0))), size * rng.uniform(.85, 1.15), light, rng.uniform(0, 6.28), .58 + .42 * min(1, max(0, (y + .5) / 1.1)), sway)

    def save(self, ending=''):
        out, views, accessors = bytearray(), [], []

        def add(array, kind, component, target, bounds=False):
            nonlocal out
            out += b'\0' * (-len(out) % 4)
            raw = array.tobytes()
            views.append({'buffer': 0, 'byteOffset': len(out), 'byteLength': len(raw), 'target': target})
            out += raw
            item = {'bufferView': len(views) - 1, 'componentType': component, 'count': len(array) if array.ndim > 1 else array.size, 'type': kind}
            if bounds: item['min'], item['max'] = array.min(0).tolist(), array.max(0).tolist()
            accessors.append(item)
            return len(accessors) - 1

        # Le repère du jeu est en miroir de celui d'un .glb.
        mirror = np.array((-1, 1, 1))
        attributes = {'POSITION': add((np.array(self.points) * mirror).astype('<f4'), 'VEC3', 5126, 34962, True),
                      'NORMAL': add((np.array(self.normals) * mirror).astype('<f4'), 'VEC3', 5126, 34962),
                      'TEXCOORD_0': add(np.array(self.uvs).astype('<f4'), 'VEC2', 5126, 34962),
                      'COLOR_0': add(np.array(self.colors).astype('<f4'), 'VEC4', 5126, 34962)}
        indices = add(np.array(self.faces)[:, ::-1].reshape(-1).astype('<u2'), 'SCALAR', 5123, 34963)
        out += b'\0' * (-len(out) % 4)
        title = self.name + ending
        model = {'asset': {'version': '2.0', 'generator': 'BabiSims'}, 'scene': 0, 'scenes': [{'nodes': [0]}], 'nodes': [{'mesh': 0, 'name': title}],
                 'materials': [{'name': title}], 'meshes': [{'name': title, 'primitives': [{'attributes': attributes, 'indices': indices, 'material': 0}]}],
                 'accessors': accessors, 'bufferViews': views, 'buffers': [{'byteLength': len(out)}]}
        text = json.dumps(model, separators=(',', ':')).encode()
        text += b' ' * (-len(text) % 4)
        with open(os.path.join(RESOURCES, 'Modeles', title + '.glb'), 'wb') as file:
            file.write(b'glTF' + struct.pack('<II', 2, 28 + len(text) + len(out)) + struct.pack('<I', len(text)) + b'JSON' + text + struct.pack('<I', len(out)) + b'BIN\0' + out)
        print(f'{title} : {len(self.faces)} triangles')


# ---------------------------------------------------------------- Plantes

def tree(name, seed, height, spread):
    """Arbre d'avenue taillé en parasol souple, au pied cerclé de granit."""
    for far in (False, True):
        p, rng = Plant(name), np.random.default_rng(seed)
        if not far:
            p.lathe('dalle', (0, 0, 0), [(.86, 0), (.86, .1), (.72, .1), (.72, .05)], 16)
            p.lathe('terre', (0, .055, 0), [(.73, 0), (0, .04)], 12)
        fork = height * .42
        p.limb([(0, 0, 0), (.03, .5, .02), (.1, fork * .6, -.05), (.05, fork, .02)], [.24, .155, .125, .12], 5 if far else 9)
        middle = (0, height * .62, 0)
        balls = [((0, height * .8, 0), 1.5 * spread, 1.)]
        for i in range(6):
            a = i * 1.047 + rng.uniform(-.2, .2)
            reach, y = spread * rng.uniform(1.35, 1.7), height * rng.uniform(.58, .72)
            balls.append(((math.cos(a) * reach, y, math.sin(a) * reach), spread * rng.uniform(.98, 1.2), .85))
        for i, (at, radius, weight) in enumerate(balls):
            if not far: p.limb([(.05, fork * .92, .02), (at[0] * .45, (fork + at[1]) * .5 - .05, at[2] * .45), (at[0] * .85, at[1] - radius * .3, at[2] * .85)], [.085, .06, .03], 5, .3)
            p.ball(rng, at, (radius, radius * .74, radius), (9 if far else 34) if i else (12 if far else 46), radius * (.72 if far else .43), middle, core=.78)
        p.save('_loin' if far else '')


def hedge():
    """Haie taillée de quatre mètres."""
    for far in (False, True):
        p, rng = Plant('verdure_haie'), np.random.default_rng(4)
        p.lathe('ombre', (0, 0, 0), [(-.1, 0), (-.08, .5), (-.12, .54)], 12, (2., .34))
        count = 32 if far else 128
        for i in range(count):
            x = -1.92 + 3.84 * ((i * .618034) % 1)
            face = i % 4
            way = np.array(((0, 1, 0), (0, .25, -1), (0, 1, 0), (0, .25, 1))[face], float)
            z, y = (rng.uniform(-.24, .24), .57) if face % 2 == 0 else (way[2] * .29, rng.uniform(.1, .48))
            p.card((x, y, z), way + rng.uniform(-.35, .35, 3), way + (0, .3, 0), .3 if far else .19, YOUNG if i % 3 else LEAVES, rng.uniform(0, 6.28), .75 + .25 * min(1, y / .5), .1)
        for x in (-1.98, 1.98):
            for k in range(3 if far else 8):
                p.card((x, .1 + .055 * k, (k % 3 - 1) * .15), (math.copysign(1, x), .2, 0), (math.copysign(1, x), .6, 0), .2, YOUNG if k % 2 else LEAVES, k * 1.7, .8, .1)
        p.save('_loin' if far else '')


def planter():
    """Long bac crème cerclé de bronze : feuillage et ixoras corail."""
    p, rng = Plant('verdure_jardiniere'), np.random.default_rng(6)
    p.lathe('bronze', (0, 0, 0), [(-.05, 0), (-.05, .07)], 16, (1.1, .4))
    p.lathe('creme', (0, .07, 0), [(-.02, 0), (0, .03), (0, .42), (-.015, .45), (-.07, .45), (-.07, .36)], 16, (1.1, .4))
    p.lathe('terre', (0, .43, 0), [(-.07, 0), (-.39, .02)], 16, (1.1, .4))
    for i, x in enumerate((-.78, -.28, .28, .78)):
        p.ball(rng, (x, .62 + .06 * (i % 2), 0), (.36, .3, .3), 15, .2, (x, .4, 0), (FLOWERS, FLOWERS, YOUNG) if i % 2 == 0 else (LEAVES, YOUNG), .25, .7, -.2)
    p.save()


def bowl():
    """Grande vasque ronde et son buisson en boule."""
    p, rng = Plant('verdure_vasque'), np.random.default_rng(9)
    p.lathe('bronze', (0, 0, 0), [(.3, 0), (.3, .06), (.24, .08)], 20)
    p.lathe('creme', (0, .08, 0), [(.26, 0), (.42, .12), (.53, .3), (.56, .5), (.54, .53), (.48, .53), (.47, .44)], 20)
    p.lathe('terre', (0, .53, 0), [(.48, 0), (0, .03)], 20)
    p.ball(rng, (0, 1.02, 0), (.5, .48, .5), 40, .22, (0, .8, 0), (LEAVES, YOUNG), .25, .82, -.75)
    for i in range(9):
        a = i * .698
        p.card((math.cos(a) * .43, .66, math.sin(a) * .43), (math.cos(a), .7, math.sin(a)), (math.cos(a), 1., math.sin(a)), .17, FLOWERS, i, .95, .1)
    p.save()


atlas()
tree('verdure_arbre_0', 1, 5.8, 1.12)
tree('verdure_arbre_1', 5, 5.3, 1.18)
hedge()
planter()
bowl()
