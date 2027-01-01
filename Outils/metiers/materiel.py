"""Le matériel des lieux de travail ajoutés le 1er janvier 2027, écrit en .glb sans Blender.

Usage : python3 materiel.py <dossier Resources/Modeles>
Dimensions en mètres ; la façade regarde -z, comme tous les modèles de rue. Tout est dessiné ici, sans marque ni logo.
"""
import hashlib
import json
import math
import os
import struct
import sys

COLORS = dict(
    vert=(.10, .36, .18), rouge=(.62, .05, .04), jaune=(.85, .52, .04), bleu=(.06, .18, .45), orange=(.80, .24, .03), blanc=(.83, .82, .78), creme=(.72, .62, .44),
    noir=(.02, .02, .025), gris=(.28, .29, .31), fer=(.45, .47, .50), bois=(.42, .22, .09), bois_clair=(.58, .36, .17), sable=(.62, .46, .26), beton=(.42, .41, .38),
    verre=(.28, .50, .62), cyan=(.05, .55, .70), led=(.10, .85, .35), cuir=(.33, .04, .05), corde=(.50, .40, .24), terre=(.16, .08, .04), feuille=(.12, .38, .10))


def minus(a, b): return [a[i] - b[i] for i in range(3)]


def cross(a, b): return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]


class Model:
    def __init__(self, name):
        self.name, self.parts = name, {}

    def face(self, color, *points):
        """Un polygone, sommets vus de dehors dans le sens inverse des aiguilles."""
        normal = cross(minus(points[1], points[0]), minus(points[2], points[0]))
        length = math.sqrt(sum(v * v for v in normal)) or 1.
        normal = [v / length for v in normal]
        positions, normals, indices = self.parts.setdefault(color, ([], [], []))
        first = len(positions)
        positions += [list(p) for p in points]
        normals += [list(normal) for _ in points]
        for i in range(1, len(points) - 1):
            indices += [first, first + i, first + i + 1]

    def box(self, color, x, y, z, w, h, d, bevel=.02, turn=0.):
        """Posée sur y, centrée en x et z, aux arêtes cassées ; turn la fait pivoter autour de la verticale."""
        b = min(bevel, w / 3, h / 3, d / 3)
        c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        hx, hy, hz = w / 2, h / 2, d / 2

        def at(px, py, pz): return (x + px * c + pz * s, y + hy + py, z - px * s + pz * c)

        def corner(sx, sy, sz, axis):
            p = [sx * (hx - b), sy * (hy - b), sz * (hz - b)]
            p[axis] += (sx, sy, sz)[axis] * b
            return at(*p)

        def outward(points, way):
            way = (way[0] * c + way[2] * s, way[1], -way[0] * s + way[2] * c)
            n = cross(minus(points[1], points[0]), minus(points[2], points[0]))
            self.face(color, *(points if sum(n[i] * way[i] for i in range(3)) > 0 else points[::-1]))
        signs = (-1, 1)
        for axis in range(3):
            u, v = [i for i in range(3) if i != axis]
            for side in signs:
                points = []
                for a, e in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    q = [0, 0, 0]
                    q[axis], q[u], q[v] = side, a, e
                    points.append(corner(*q, axis))
                way = [0, 0, 0]
                way[axis] = side
                outward(points, way)
            # Les quatre arêtes parallèles à cet axe.
            for a in signs:
                for e in signs:
                    points = []
                    for end, face in ((-1, u), (1, u), (1, v), (-1, v)):
                        q = [0, 0, 0]
                        q[axis], q[u], q[v] = end, a, e
                        points.append(corner(*q, face))
                    way = [0, 0, 0]
                    way[u], way[v] = a, e
                    outward(points, way)
        for sx in signs:
            for sy in signs:
                for sz in signs:
                    outward([corner(sx, sy, sz, i) for i in range(3)], (sx, sy, sz))

    def tube(self, color, a, b, radius, end=None, sides=12):
        """Un cylindre ou un cône de a vers b."""
        end = radius if end is None else end
        way = minus(b, a)
        length = math.sqrt(sum(v * v for v in way))
        way = [v / length for v in way]
        side = cross(way, [0, 1, 0] if abs(way[1]) < .9 else [1, 0, 0])
        size = math.sqrt(sum(v * v for v in side))
        side = [v / size for v in side]
        up = cross(way, side)

        def ring(center, r): return [[center[i] + r * (math.cos(t) * side[i] + math.sin(t) * up[i]) for i in range(3)] for t in (2 * math.pi * k / sides for k in range(sides))]
        low, high = ring(a, radius), ring(b, end)
        for k in range(sides):
            n = (k + 1) % sides
            self.face(color, low[k], low[n], high[n], high[k]) if end > 0 else self.face(color, low[k], low[n], b)
        self.face(color, *low[::-1])
        if end > 0:
            self.face(color, *high)

    def wheel(self, x, y, z, radius, width, rim='fer', across='x'):
        """Une roue posée debout, son axe le long de x ou de z."""
        half = [width / 2 if across == 'x' else 0, 0, width / 2 if across == 'z' else 0]
        a, b = [x - half[0], y, z - half[2]], [x + half[0], y, z + half[2]]
        self.tube('noir', a, b, radius, sides=16)
        out = [1.04 * (b[i] - a[i]) / 2 for i in range(3)]
        center = [x, y, z]
        self.tube(rim, [center[i] - out[i] for i in range(3)], [center[i] + out[i] for i in range(3)], radius * .55, sides=12)

    def turn_back(self, back=0.):
        """Demi-tour, puis recule de tant vers l'avant pour rester centré."""
        for positions, normals, _ in self.parts.values():
            for point in positions + normals:
                point[0], point[2] = -point[0], -point[2]
            for point in positions:
                point[2] -= back

    def save(self, folder):
        data, views, accessors, primitives, materials = b'', [], [], [], []

        def add(raw, target, **accessor):
            nonlocal data
            data += b'\0' * (-len(data) % 4)
            views.append(dict(buffer=0, byteOffset=len(data), byteLength=len(raw), target=target))
            data += raw
            accessors.append(dict(bufferView=len(views) - 1, **accessor))
            return len(accessors) - 1
        for color, (positions, normals, indices) in self.parts.items():
            flat = [v for p in positions for v in p]
            primitives.append(dict(attributes=dict(
                POSITION=add(struct.pack(f'<{len(flat)}f', *flat), 34962, componentType=5126, count=len(positions), type='VEC3', min=[min(p[i] for p in positions) for i in range(3)], max=[max(p[i] for p in positions) for i in range(3)]),
                NORMAL=add(struct.pack(f'<{len(flat)}f', *[v for n in normals for v in n]), 34962, componentType=5126, count=len(normals), type='VEC3')),
                indices=add(struct.pack(f'<{len(indices)}H', *indices), 34963, componentType=5123, count=len(indices), type='SCALAR'), material=len(materials)))
            materials.append(dict(name=color, pbrMetallicRoughness=dict(baseColorFactor=[*COLORS[color], 1], metallicFactor=0, roughnessFactor=.45 if color in ('fer', 'verre') else .7)))
        data += b'\0' * (-len(data) % 4)
        text = json.dumps(dict(asset=dict(version='2.0', generator='BabiSims'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name=self.name)], meshes=[dict(name=self.name, primitives=primitives)],
                               materials=materials, accessors=accessors, bufferViews=views, buffers=[dict(byteLength=len(data))]), separators=(',', ':')).encode()
        text += b' ' * (-len(text) % 4)
        path = os.path.join(folder, self.name + '.glb')
        with open(path, 'wb') as out:
            out.write(struct.pack('<4sII', b'glTF', 2, 28 + len(text) + len(data)) + struct.pack('<I4s', len(text), b'JSON') + text + struct.pack('<I4s', len(data), b'BIN\0') + data)
        if not os.path.exists(path + '.meta'):
            with open(path + '.meta', 'w') as out:
                out.write(f'fileFormatVersion: 2\nguid: {hashlib.md5(("babisims/" + self.name).encode()).hexdigest()}\n')
        points = [p for part in self.parts.values() for p in part[0]]
        size = [max(p[i] for p in points) - min(p[i] for p in points) for i in range(3)]
        print(f'{self.name:20} {size[0]:.2f} x {size[2]:.2f}, haut de {size[1]:.2f}')


def server_rack(m):
    m.box('noir', 0, 0, 0, .8, 2.05, .9)
    for i in range(9):
        y = .2 + i * .2
        m.box('gris', 0, y, -.45, .68, .15, .04, .01)
        m.box('led', -.26, y + .06, -.475, .04, .03, .02, .004)
        m.box('cyan' if i % 3 else 'orange', -.19, y + .06, -.475, .04, .03, .02, .004)


def bin_(m):
    for x, color in ((-.42, 'vert'), (.42, 'jaune')):
        m.box(color, x, .12, 0, .66, .86, .72, .05)
        m.box(color, x, .98, .01, .72, .09, .8, .03)
        m.box('noir', x, 1.0, .42, .5, .05, .06)
        m.wheel(x - .26, .11, .3, .11, .07)
        m.wheel(x + .26, .11, .3, .11, .07)


def truck_cab(m, color, z):
    m.box(color, 0, .55, z, 2.3, 1.9, 1.7, .12)
    m.box('verre', 0, 1.5, z - .84, 2.0, .75, .06, .02)
    for s in (-1, 1):
        m.box('verre', s * 1.14, 1.5, z - .1, .05, .65, .9, .02)
        m.box('blanc', s * .85, .8, z - .86, .32, .2, .05, .02)
    m.box('noir', 0, .45, z - .88, 2.3, .28, .12, .03)


def wheels(m, zs, radius=.48):
    for z in zs:
        for s in (-1, 1):
            m.wheel(s * 1.0, radius, z, radius, .32)


def garbage_truck(m):
    m.box('gris', 0, .5, .3, 2.0, .25, 6.2, .03)
    truck_cab(m, 'vert', -2.3)
    m.box('blanc', 0, .8, .6, 2.35, 2.1, 3.9, .1)
    m.box('vert', 0, .75, 2.9, 2.3, 1.9, 1.0, .1)
    m.box('jaune', 0, 1.3, -1.36, 2.38, .22, .02, .005)
    for s in (-1, 1):
        m.box('jaune', s * 1.18, 1.6, .6, .03, .25, 3.7, .005)
    wheels(m, (-2.2, 1.4, 2.5))


def fire_truck(m):
    m.box('gris', 0, .5, .3, 2.0, .25, 6.4, .03)
    truck_cab(m, 'rouge', -2.4)
    m.box('rouge', 0, .75, .9, 2.35, 1.85, 4.7, .08)
    for s in (-1, 1):
        m.box('blanc', s * 1.18, 1.25, .9, .03, .2, 4.6, .005)
        for z in (-.5, .7, 1.9):
            m.box('fer', s * 1.18, 1.55, z, .04, .8, 1.0, .02)
        # L'échelle, sur le toit.
        m.box('fer', s * .3, 2.72, .8, .07, .1, 4.9, .02)
    for i in range(9):
        m.box('fer', 0, 2.74, -1.3 + i * .53, .6, .05, .06, .01)
    for s in (-1, 1):
        m.box('bleu', s * .6, 2.45, -2.5, .5, .2, .3, .05)
    wheels(m, (-2.3, 1.6, 2.6))


def container(m):
    m.box('bleu', 0, .05, 0, 2.5, 2.5, 6.0, .04)
    for i in range(14):
        for s in (-1, 1):
            m.box('bleu', s * 1.25, .2, -2.75 + i * .42, .08, 2.2, .2, .03)
    for s in (-1, 1):
        m.box('blanc', s * .6, .2, -3.01, 1.1, 2.2, .04, .01)
        m.tube('fer', [s * .18, .25, -3.06], [s * .18, 2.35, -3.06], .025, sides=8)


def forklift(m):
    m.box('jaune', 0, .3, .3, 1.15, .7, 1.7, .08)
    m.box('noir', 0, .95, .5, .6, .15, .6, .04)
    m.box('noir', 0, 1.05, .8, .6, .55, .12, .04)
    for s in (-1, 1):
        m.tube('noir', [s * .5, 1.0, -.35], [s * .5, 2.1, -.2], .035, sides=8)
        m.tube('noir', [s * .5, 1.0, 1.05], [s * .5, 2.1, .95], .035, sides=8)
        m.box('fer', s * .33, .05, -.68, .09, 2.1, .1, .02)
        m.box('fer', s * .33, .1, -1.25, .13, .05, 1.1, .01)
        m.wheel(s * .5, .26, -.35, .26, .2)
        m.wheel(s * .5, .24, .95, .24, .2)
    m.box('noir', 0, 2.1, .38, 1.15, .06, 1.35, .02)
    for i in range(3):
        m.box('bois_clair', 0, .17 + i * .32, -1.3, 1.0, .3, .9, .03)


def sacks(m):
    for i in range(5):
        m.box('bois', -.5 + i * .25, .1, 0, .2, .04, 1.1, .008)
    for z in (-.45, 0, .45):
        m.box('bois', 0, 0, z, 1.3, .1, .1, .008)
    for layer in range(4):
        for i in range(4):
            x, z = ((-.32, .32)[i % 2], (-.27, .27)[i // 2])
            m.box('creme' if (layer + i) % 3 else 'blanc', x, .15 + layer * .2, z, .6, .2, .5, .08, (layer % 2) * 4 - 2)


def sand(m):
    m.tube('sable', [-.3, 0, 0], [-.3, .95, 0], 1.25, .12, 14)
    m.tube('beton', [1.1, 0, .2], [1.1, .6, .2], .8, .1, 12)
    m.box('fer', .25, .55, -.75, .28, .04, .34, .01, 20)
    m.tube('bois', [.25, .58, -.6], [.1, 1.35, .1], .025, sides=8)


def mixer(m):
    for s in (-1, 1):
        m.tube('orange', [s * .45, 0, -.4], [s * .35, .95, 0], .04, sides=8)
        m.wheel(s * .5, .22, .35, .22, .1)
        m.tube('orange', [s * .45, .22, .35], [s * .35, .95, 0], .04, sides=8)
    m.tube('orange', [0, .75, .25], [0, 1.05, -.05], .3, .48, 14)
    m.tube('orange', [0, 1.05, -.05], [0, 1.45, -.45], .48, .28, 14)
    m.tube('noir', [0, 1.452, -.452], [0, 1.46, -.46], .24, sides=14)
    m.box('gris', 0, .55, .42, .4, .4, .4, .05)


def panel(m):
    m.box('gris', 0, 0, .05, .08, 1.0, .08)
    m.box('blanc', 0, .85, 0, .8, 1.05, .2, .03)
    for row in range(3):
        for i in range(6):
            m.box('noir' if (row + i) % 5 else 'rouge', -.25 + i * .1, 1.05 + row * .26, -.11, .07, .14, .04, .01)
    for i in range(3):
        m.tube(('rouge', 'bleu', 'vert')[i], [-.15 + i * .15, .85, 0], [-.15 + i * .15, 0, .02], .018, sides=6)


def tires(m):
    for i in range(4):
        m.tube('noir', [-.45, i * .2, 0], [-.45, i * .2 + .19, 0], .36, sides=16)
    for i in range(3):
        m.tube('noir', [.4, i * .2, .1], [.4, i * .2 + .19, .1], .36, sides=16)
    m.tube('fer', [-.45, .8, 0], [-.45, .81, 0], .2, sides=12)
    m.tube('fer', [.4, .6, .1], [.4, .61, .1], .2, sides=12)
    m.wheel(1.0, .37, 0, .37, .22)


def barber(m):
    m.tube('fer', [0, 0, 0], [0, .08, 0], .36, sides=16)
    m.tube('fer', [0, .08, 0], [0, .42, 0], .08, sides=10)
    m.box('cuir', 0, .42, 0, .62, .16, .6, .05)
    m.box('cuir', 0, .55, .28, .6, .72, .14, .05)
    m.box('cuir', 0, 1.27, .3, .3, .18, .1, .04)
    for s in (-1, 1):
        m.box('noir', s * .36, .74, .02, .09, .06, .5, .02)
        m.box('fer', s * .36, .5, .15, .04, .26, .05, .01)
    m.box('fer', 0, .2, -.46, .42, .04, .2, .01)
    # La coiffeuse et son miroir, devant le fauteuil.
    m.box('bois', 0, .8, -1.2, 1.3, .07, .36, .02)
    for s in (-1, 1):
        m.box('bois', s * .58, 0, -1.2, .07, .8, .3, .02)
    m.box('bois_clair', 0, 1.0, -1.34, 1.0, 1.1, .05, .02)
    m.box('verre', 0, 1.06, -1.31, .88, .98, .02, .004)
    for i in range(4):
        m.tube(('rouge', 'cyan', 'jaune', 'blanc')[i], [-.45 + i * .13, .87, -1.2], [-.45 + i * .13, 1.05, -1.2], .035, sides=8)
    # Le miroir contre le mur du fond, le client face à lui.
    m.turn_back(.45)


def net(m):
    for s in (-1, 1):
        m.tube('bois', [s * 1.5, 0, 0], [s * 1.5, 1.7, 0], .06, sides=8)
    m.tube('corde', [-1.5, 1.6, 0], [1.5, 1.6, 0], .03, sides=6)
    for i in range(13):
        x = -1.44 + i * .24
        m.tube('corde', [x, 1.6, 0], [x, .35, -.1], .012, sides=4)
    for i in range(6):
        y = .4 + i * .22
        m.tube('corde', [-1.44, y, -.06], [1.44, y, -.06], .012, sides=4)
    for i in range(6):
        m.tube('orange', [-1.3 + i * .5, 1.58, 0], [-1.3 + i * .5, 1.7, 0], .07, sides=8)
    m.tube('cyan', [1.0, 0, -.4], [1.0, .45, -.4], .24, .28, 12)


def microphone(m):
    m.box('bois', 0, 0, 0, 1.8, .74, .8, .03)
    m.box('noir', 0, .74, 0, 1.9, .06, .9, .02)
    m.box('gris', .35, .8, -.05, .9, .07, .5, .02)
    for i in range(7):
        m.box('blanc' if i % 3 else 'rouge', .02 + i * .11, .87, -.1, .05, .03, .1, .01)
        m.tube('orange' if i % 2 else 'cyan', [.02 + i * .11, .87, .1], [.02 + i * .11, .9, .1], .025, sides=8)
    m.tube('fer', [-.5, .8, .15], [-.5, 1.1, .05], .02, sides=6)
    m.tube('fer', [-.5, 1.1, .05], [-.5, 1.25, -.25], .02, sides=6)
    m.tube('noir', [-.5, 1.16, -.3], [-.5, 1.36, -.24], .06, .07, 12)
    m.box('rouge', 0, 1.75, .38, .9, .28, .08, .03)
    for s in (-1, 1):
        m.tube('fer', [s * .4, .8, .38], [s * .4, 1.76, .38], .02, sides=6)
    m.box('blanc', 0, 1.82, .335, .7, .14, .02, .004)


def hoses(m):
    m.box('fer', 0, 0, .18, 2.0, .06, .5, .02)
    for s in (-1, 1):
        m.box('fer', s * .97, 0, .18, .06, 1.75, .5, .02)
    m.box('fer', 0, 1.7, .18, 2.0, .06, .5, .02)
    m.box('fer', 0, .85, .18, 1.95, .05, .5, .02)
    for i in range(3):
        x = -.6 + i * .6
        m.tube('rouge' if i % 2 == 0 else 'jaune', [x, .48, .05], [x, .48, .33], .27, sides=16)
        m.tube('fer', [x, .48, .02], [x, .48, .36], .07, sides=10)
        m.box('noir', x, .9, .15, .34, .3, .24, .08)
        m.box('verre', x, .98, .02, .26, .14, .05, .03)
    for i in range(2):
        m.tube('rouge', [1.3, 0, -.05 + i * .3], [1.3, .5, -.05 + i * .3], .1, sides=12)


def crate_stack(m):
    for x, y, z, t in ((-.5, 0, 0, 3), (.35, 0, .05, -5), (-.1, .5, 0, 8)):
        m.box('bois_clair', x, y, z, .75, .48, .6, .02, t)
        m.box('bois', x, y + .18, z - .005, .78, .07, .62, .01, t)
    m.box('creme', 1.0, 0, 0, .5, .4, .4, .02, 10)


def compost(m):
    for s in (-1, 1):
        for i in range(4):
            m.box('bois', s * .75, .05 + i * .22, 0, .06, .18, 1.3, .01)
    for z in (-.62, .62):
        for i in range(4 if z > 0 else 3):
            m.box('bois', 0, .05 + i * .22, z, 1.5, .18, .06, .01)
    m.tube('terre', [0, 0, 0], [0, .8, 0], .72, .25, 12)
    for i in range(7):
        m.box('feuille' if i % 2 else 'jaune', .35 * math.cos(i * 1.7), .6, .35 * math.sin(i * 1.7), .16, .05, .12, .01, i * 40)
    m.tube('bois', [.55, .5, .2], [.95, 1.5, .5], .025, sides=8)


def motorbike(m):
    for z in (-.62, .62):
        m.wheel(0, .3, z, .3, .12)
    m.tube('fer', [0, .3, -.62], [0, .95, -.38], .035, sides=8)
    m.tube('noir', [-.34, 1.0, -.34], [.34, 1.0, -.34], .025, sides=8)
    m.box('orange', 0, .55, -.1, .26, .26, .62, .07)
    m.box('orange', 0, .7, -.42, .24, .3, .16, .05)
    m.box('blanc', 0, .84, -.52, .16, .12, .06, .03)
    m.box('noir', 0, .78, .25, .28, .1, .68, .04)
    m.box('gris', 0, .28, 0, .26, .26, .4, .05)
    m.box('bleu', 0, .9, .68, .55, .5, .5, .04)
    m.box('jaune', 0, 1.08, .425, .4, .12, .02, .004)
    m.tube('fer', [.16, .25, .1], [.16, .32, .75], .05, sides=8)


def board(m):
    """Le tableau des départs, ou des adresses : un plan de rues, sans texte."""
    for s in (-1, 1):
        m.box('gris', s * 1.1, 0, .05, .08, 2.1, .08, .01)
    m.box('bois', 0, .85, 0, 2.4, 1.3, .08, .02)
    m.box('creme', 0, .92, -.045, 2.25, 1.16, .02, .004)
    for y in (1.1, 1.45, 1.8):
        m.box('gris', 0, y, -.06, 2.2, .05, .01, .002)
    for x in (-.7, -.1, .6):
        m.box('gris', x, .94, -.062, .05, 1.1, .01, .002)
    m.box('verre', .85, 1.0, -.064, .4, .38, .01, .002)
    m.box('feuille', -.4, 1.52, -.064, .36, .22, .01, .002)
    m.tube('rouge', [.25, 1.62, -.09], [.25, 1.62, -.06], .05, sides=10)


KIT = dict(baie_serveurs=server_rack, poubelles=bin_, camion_benne=garbage_truck, camion_pompier=fire_truck, conteneur=container, chariot_elevateur=forklift, palette_sacs=sacks, tas_sable=sand,
           betonniere=mixer, tableau_electrique=panel, pile_pneus=tires, fauteuil_coiffure=barber, filet_peche=net, studio_radio=microphone, rangement_tuyaux=hoses, caisses_bois=crate_stack,
           bac_compost=compost, moto_livraison=motorbike, plan_rues=board)

if __name__ == '__main__':
    for name, draw in KIT.items():
        model = Model(name)
        draw(model)
        model.save(sys.argv[1])
