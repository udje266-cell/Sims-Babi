"""Modélise la gamme de luxe d'UrImmobilier : un .glb par meuble, dans Resources/Modeles.

Usage : python3 meubles_luxe.py [id ...]
Repère d'Unity : 1 case = 1 m, centré sur l'emprise, posé au sol, l'avant vers -Z. Le fichier glTF a l'axe X inversé.
"""
import json
import math
import os
import struct
import sys
import uuid

import numpy as np

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SimsBabi', 'Resources', 'Modeles')
COLORS = dict(
    cuir='#EADFCF', cognac='#A9683E', noir='#1C1E24', graphite='#3A3E47', noyer='#64402A', chene='#BD8F5F', laiton='#D6AC50', marbre='#F3F1ED', veine='#C4C0BB',
    inox='#BFC6CC', chrome='#E3E8EC', blanc='#FAFAF7', lin='#D9CDBB', nuit='#2B3D5E', emeraude='#1F6E59', rubis='#8E2F3A', plante='#3F8A45', feuille='#5FA852', terre='#4A3324',
    eau='#4CC3DA', mousse='#DDF5FA', lumiere='#FFE6A8', ecran='#10131A', ciel='#2F6FB3', soir='#F2925A', lagune='#1F4E86', tour='#141D33', gris='#8C929B', tapis='#1F7A55', rouge='#C8372F',
    jaune='#F0B93A', orange='#EB7A2E', verre='#BFE3EE', miroir='#CFE4EC', osier='#C9985A', jean='#4A6B96', rose='#E58FA8', marron='#7A4A2C', neon='#39D5F2', violet='#7B4BD0', braise='#E8541E',
    pelouse='#3E9B45', brique='#A5533A', acajou='#7C3B22')
GLASS = {'verre': .35}


def rounded(size, radius):
    """Pavé aux arêtes rondes : sommets, normales et triangles."""
    half = np.array(size) / 2
    radius = min(radius, half.min() * .98)
    inner, points, normals, faces = half - radius, [], [], []
    steps = np.array([-1, -.42, 0, 0, .42, 1])
    for axis in range(3):
        u, v = (axis + 1) % 3, (axis + 2) % 3
        for side in (-1, 1):
            start = len(points)
            for i, a in enumerate(steps):
                for j, b in enumerate(steps):
                    direction, core = np.zeros(3), np.zeros(3)
                    direction[axis], direction[u], direction[v] = side, a, b
                    core[axis], core[u], core[v] = side * inner[axis], (-1 if i < 3 else 1) * inner[u], (-1 if j < 3 else 1) * inner[v]
                    direction /= np.linalg.norm(direction)
                    points.append(core + direction * radius)
                    normals.append(direction)
            for i in range(5):
                for j in range(5):
                    p, q, r, s = start + i * 6 + j, start + i * 6 + 6 + j, start + i * 6 + 7 + j, start + i * 6 + 1 + j
                    faces += [(p, q, r), (p, r, s)] if side > 0 else [(p, r, q), (p, s, r)]
    return np.array(points), np.array(normals), np.array(faces)


def turn(x=0, y=0, z=0):
    a, b, c = (math.radians(k) for k in (x, y, z))
    rx = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
    ry = np.array([[math.cos(b), 0, math.sin(b)], [0, 1, 0], [-math.sin(b), 0, math.cos(b)]])
    rz = np.array([[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]])
    return ry @ rx @ rz


class Model:
    def __init__(self):
        self.parts = {}

    def add(self, color, points, normals, faces, at=(0, 0, 0), rot=None):
        rot = np.eye(3) if rot is None else rot
        group = self.parts.setdefault(color, [[], [], [], 0])
        group[0].append(np.asarray(points) @ rot.T + np.array(at))
        group[1].append(np.asarray(normals) @ rot.T)
        group[2].append(np.asarray(faces) + group[3])
        group[3] += len(points)

    def flat(self, color, triangles, at=(0, 0, 0), rot=None):
        t = np.asarray(triangles, float).reshape(-1, 3, 3)
        n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
        n /= np.linalg.norm(n, axis=1)[:, None] + 1e-12
        self.add(color, t.reshape(-1, 3), np.repeat(n, 3, 0), np.arange(len(t) * 3).reshape(-1, 3), at, rot)

    def box(self, color, x, y, z, w, h, d, rot=None):
        """Pavé droit : x et z au centre, y au pied."""
        a, b, c = w / 2, h / 2, d / 2
        quads = [((-a, -b, -c), (-a, b, -c), (a, b, -c), (a, -b, -c)), ((a, -b, c), (a, b, c), (-a, b, c), (-a, -b, c)), ((-a, -b, c), (-a, b, c), (-a, b, -c), (-a, -b, -c)),
                 ((a, -b, -c), (a, b, -c), (a, b, c), (a, -b, c)), ((-a, b, -c), (-a, b, c), (a, b, c), (a, b, -c)), ((-a, -b, c), (-a, -b, -c), (a, -b, -c), (a, -b, c))]
        self.flat(color, [t for p, q, r, s in quads for t in ((p, q, r), (p, r, s))], (x, y + h / 2, z), rot)

    def soft(self, color, x, y, z, w, h, d, radius=.05, rot=None):
        points, normals, faces = rounded((w, h, d), radius)
        self.add(color, points, normals, faces, (x, y + h / 2, z), rot)

    def lathe(self, color, profile, x=0, y=0, z=0, rot=None, n=18, sx=1., sz=1.):
        """Solide de révolution : [(rayon, hauteur), ...], de bas en haut."""
        profile = [(max(r, 1e-4), h) for r, h in profile]
        for (r0, h0), (r1, h1) in zip(profile, profile[1:]):
            slope = np.array([h1 - h0, r0 - r1]) / (math.hypot(h1 - h0, r0 - r1) + 1e-9)
            points, normals, faces = [], [], []
            for i in range(n + 1):
                a = 2 * math.pi * i / n
                c, s = math.cos(a), math.sin(a)
                points += [(r0 * c * sx, h0, r0 * s * sz), (r1 * c * sx, h1, r1 * s * sz)]
                normals += [(c * slope[0], slope[1], s * slope[0])] * 2
                if i < n:
                    k = i * 2
                    faces += [(k, k + 1, k + 3), (k, k + 3, k + 2)]
            self.add(color, points, normals, faces, (x, y, z), rot)

    def rod(self, color, a, b, r=.02, n=8):
        a, b = np.array(a, float), np.array(b, float)
        up = (b - a) / np.linalg.norm(b - a)
        side = np.cross(up, [0, 0, 1] if abs(up[2]) < .9 else [1, 0, 0])
        side /= np.linalg.norm(side)
        rot = np.array([side, up, np.cross(side, up)]).T
        self.lathe(color, [(0, 0), (r, 0), (r, np.linalg.norm(b - a)), (0, np.linalg.norm(b - a))], *a, rot=rot, n=n)

    def ball(self, color, x, y, z, r, sy=1., n=14):
        self.lathe(color, [(r * math.cos(t), r * sy * math.sin(t)) for t in np.linspace(-math.pi / 2, math.pi / 2, 9)], x, y, z, n=n)

    def marble(self, x, y, z, w, h, d, color='marbre', seed=1):
        """Un plateau de marbre et ses veines, de fins rubans posés dessus."""
        self.soft(color, x, y, z, w, h, d, .02)
        rng = np.random.default_rng(seed)
        for _ in range(max(2, int(w * d * 3))):
            px, pz, angle = rng.uniform(-w / 2, w / 2), rng.uniform(-d / 2, d / 2), rng.uniform(.3, 1.2)
            for _ in range(4):
                qx, qz = px + math.cos(angle) * .16, pz + math.sin(angle) * .16
                if max(abs(px), abs(qx)) < w / 2 - .02 and max(abs(pz), abs(qz)) < d / 2 - .02:
                    top, e = h / 2 + .001, .006
                    self.flat('veine', [((px - e, top, pz), (px, top, pz + e), (qx, top, qz + e)), ((px - e, top, pz), (qx, top, qz + e), (qx + e, top, qz))], (x, y + h / 2, z))
                px, pz, angle = qx, qz, angle + rng.uniform(-.7, .7)

    def leaf(self, color, base, angle, length, width, lift, droop):
        """Une palme : un ruban courbé, vu des deux côtés."""
        points, d = [], np.array([math.cos(angle), 0, math.sin(angle)])
        side = np.array([-d[2], 0, d[0]])
        for t in np.linspace(0, 1, 6):
            center = np.array(base) + d * length * t + np.array([0, lift * t - droop * t * t, 0])
            half = width * math.sin(math.pi * min(1, t * .85 + .12)) / 2
            points.append((center - side * half, center + side * half))
        for (a, b), (c, e) in zip(points, points[1:]):
            self.flat(color, [(a, b, e), (a, e, c), (a, e, b), (a, c, e)])

    def save(self, name):
        data, views, accessors, primitives, materials = bytearray(), [], [], [], []

        def accessor(array, component, kind, target, bounds=False):
            raw = array.tobytes()
            data.extend(b'\0' * (-len(data) % 4))
            views.append(dict(buffer=0, byteOffset=len(data), byteLength=len(raw), target=target))
            data.extend(raw)
            entry = dict(bufferView=len(views) - 1, componentType=component, count=len(array.reshape(len(array), -1)) if kind != 'SCALAR' else array.size, type=kind)
            if bounds:
                entry.update(min=array.min(0).tolist(), max=array.max(0).tolist())
            accessors.append(entry)
            return len(accessors) - 1

        for color, (points, normals, faces, _) in self.parts.items():
            p = (np.concatenate(points) * [-1, 1, 1]).astype('<f4')
            n = np.concatenate(normals) * [-1, 1, 1]
            n = (n / (np.linalg.norm(n, axis=1)[:, None] + 1e-12)).astype('<f4')
            both, index = np.unique(np.round(np.c_[p, n], 4), axis=0, return_inverse=True)
            # L'axe X retourné inverse le sens des faces ; celles d'ici tournent comme dans Unity.
            f = index.reshape(-1)[np.concatenate(faces)].astype('<u2')
            p, n = both[:, :3].astype('<f4'), both[:, 3:].astype('<f4')
            assert len(p) < 65536
            primitives.append(dict(attributes=dict(POSITION=accessor(p, 5126, 'VEC3', 34962, True), NORMAL=accessor(n, 5126, 'VEC3', 34962)),
                                   indices=accessor(f[:, ::-1].reshape(-1), 5123, 'SCALAR', 34963), material=len(materials)))
            rgb = [round((int(COLORS[color][k:k + 2], 16) / 255) ** 2.2, 4) for k in (1, 3, 5)]
            shine = .35 if color in ('marbre', 'laiton', 'inox', 'chrome', 'verre', 'ecran', 'noir', 'eau', 'miroir') else .8
            material = dict(name=color, pbrMetallicRoughness=dict(metallicFactor=0, roughnessFactor=shine, baseColorFactor=rgb + [GLASS.get(color, 1)]))
            if color in GLASS:
                material.update(alphaMode='BLEND', doubleSided=True)
            materials.append(material)
        data.extend(b'\0' * (-len(data) % 4))
        document = dict(asset=dict(version='2.0', generator='Sims Babi'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name=name, mesh=0)], meshes=[dict(name=name, primitives=primitives)],
                        materials=materials, accessors=accessors, bufferViews=views, buffers=[dict(byteLength=len(data))])
        text = json.dumps(document, separators=(',', ':')).encode()
        text += b' ' * (-len(text) % 4)
        path = os.path.join(FOLDER, name + '.glb')
        with open(path, 'wb') as file:
            file.write(struct.pack('<4sII', b'glTF', 2, 28 + len(text) + len(data)) + struct.pack('<I4s', len(text), b'JSON') + text + struct.pack('<I4s', len(data), b'BIN\0') + data)
        if not os.path.exists(path + '.meta'):
            with open(path + '.meta', 'w') as file:
                file.write(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n')
        triangles = sum(len(np.concatenate(part[2])) for part in self.parts.values())
        print(f'{name:16} {triangles:6} triangles {os.path.getsize(path) // 1024:4} Ko')


# ---------------------------------------------------------------- Salon

def giant_tv(m):
    """98 pouces : 2,17 m sur 1,22, sur un meuble bas laqué."""
    m.soft('noyer', 0, .1, .12, 2.8, .32, .5, .02)
    m.box('laiton', 0, .06, .12, 2.6, .04, .4)
    for x in (-.93, 0, .93):
        m.box('noir', x, .14, -.135, .9, .24, .012)
        m.box('laiton', x, .36, -.145, .3, .012, .012)
    m.soft('noir', 0, .5, .2, 2.23, 1.28, .05, .015)
    m.box('ecran', 0, .53, .17, 2.17, 1.22, .01)
    # L'image : un soir sur la lagune.
    left, right, front = -1.075, 1.075, .163
    bands = [(.54, .86, 'lagune'), (.86, 1.12, 'soir'), (1.12, 1.74, 'ciel')]
    for low, high, color in bands:
        m.box(color, 0, low, front, right - left, high - low, .004)
    m.lathe('lumiere', [(0, 0), (.15, 0)], .35, 1.1, front - .004, turn(x=90), 20)
    rng = np.random.default_rng(4)
    x = left + .03
    while x < right - .12:
        w = rng.uniform(.06, .15)
        m.box('tour', x + w / 2, .84, front - .006, w, rng.uniform(.1, .48), .004)
        x += w + rng.uniform(0, .05)
    for x, w in ((.35, .3), (.3, .2), (.4, .12)):
        m.box('soir', x, .62 + w * .5, front - .006, w, .014, .004)
    m.soft('graphite', 0, .42, 0, 1.3, .07, .1, .03)
    for x in (-1.25, 1.25):
        m.soft('noir', x, .42, .12, .16, .62, .2, .02)
        for y in (.55, .74, .92):
            m.lathe('graphite', [(.055, 0), (.03, .012), (0, .012)], x, y, .02, turn(x=-90), 14)


def leather_sofa(m):
    """Panoramique : un grand canapé et sa méridienne à droite."""
    for x, z in ((-1.35, .85), (1.35, .85), (-1.35, .1), (1.35, -.85), (.65, -.85)):
        m.rod('laiton', (x, 0, z), (x, .12, z), .025)
    m.soft('cuir', 0, .1, .48, 2.9, .2, .94, .05)
    m.soft('cuir', 1., .1, -.45, .9, .2, 1., .05)
    for x in (-.92, 0, .95):
        m.soft('cuir', x, .27, .38, .93, .19, .8, .08)
    m.soft('cuir', .98, .27, -.5, .88, .19, .92, .08)
    m.soft('cuir', 0, .25, .84, 2.9, .5, .22, .09)
    m.soft('cuir', -1.36, .22, .42, .2, .4, .9, .08)
    for x in (-.92, 0, .95):
        m.soft('cuir', x, .42, .66, .9, .4, .2, .09, turn(x=10))
    for x, color, angle in ((-1.05, 'emeraude', 14), (-.72, 'cognac', -10), (1.12, 'emeraude', -12), (.3, 'lin', 8)):
        m.soft(color, x, .45, .5, .4, .38, .14, .07, turn(x=16, z=angle))
    m.soft('lin', .98, .455, -.72, .9, .03, .36, .012)


def lounge_chair(m):
    m.lathe('laiton', [(.3, 0), (.3, .025), (.05, .04), (.04, .2), (0, .2)])
    m.soft('emeraude', 0, .2, -.02, .8, .2, .74, .09)
    m.soft('emeraude', 0, .32, .28, .82, .58, .18, .08, turn(x=12))
    for x in (-.37, .37):
        m.soft('emeraude', x, .27, .02, .14, .36, .66, .06)
    m.soft('emeraude', 0, .36, -.06, .58, .12, .56, .05)
    m.soft('laiton', 0, .56, .13, .36, .2, .1, .05, turn(x=14))


def marble_table(m):
    m.lathe('laiton', [(.3, 0), (.3, .02), (.24, .02)], -.35)
    for k in range(10):
        a = 2 * math.pi * k / 10
        m.rod('laiton', (-.35 + .28 * math.cos(a), .02, .28 * math.sin(a)), (-.35 + .28 * math.cos(a), .36, .28 * math.sin(a)), .012, 6)
    m.lathe('marbre', [(0, .36), (.44, .36), (.45, .38), (.45, .4), (.44, .42), (0, .42)], -.35, n=28)
    m.lathe('noir', [(.22, 0), (.22, .3)], .5, z=.08, n=20)
    m.lathe('noyer', [(0, .3), (.32, .3), (.33, .33), (.32, .35), (0, .35)], .5, z=.08, n=24)
    m.box('nuit', -.42, .42, .1, .3, .03, .22, turn(y=14))
    m.box('blanc', -.42, .45, .1, .26, .025, .19, turn(y=4))
    m.lathe('laiton', [(0, 0), (.07, 0), (.1, .06), (.09, .06)], -.2, .42, -.14)
    m.lathe('blanc', [(0, 0), (.05, 0), (.08, .1), (.03, .2), (.035, .22)], .52, .35, .1)
    for k in range(6):
        m.leaf('feuille', (.52, .55, .1), k * 1.05, .18, .06, .22, .1)


def dining_table(m):
    """Huit places : le plateau de marbre et ses chaises."""
    m.marble(0, .71, 0, 2.5, .06, .96, seed=3)
    for x in (-.7, .7):
        m.lathe('laiton', [(.3, 0), (.3, .03), (.08, .08), (.07, .4), (.2, .7), (.2, .71)], x, n=20)

    def chair(x, z, angle):
        rot = turn(y=angle)

        def put(color, a, b, c, w, h, d, r=.04, tilt=0):
            center = rot @ np.array([a, 0, c])
            m.soft(color, x + center[0], b, z + center[2], w, h, d, r, rot @ turn(x=tilt))

        put('nuit', 0, .4, 0, .46, .1, .44)
        put('nuit', 0, .48, .19, .45, .46, .08, .035, 8)
        for a in (-.18, .18):
            for c in (-.17, .17):
                p = rot @ np.array([a, 0, c])
                m.rod('laiton', (x + p[0], 0, z + p[2]), (x + p[0], .41, z + p[2]), .014, 6)

    for x in (-.78, 0, .78):
        chair(x, .72, 0)
        chair(x, -.72, 180)
    chair(-1.26, 0, -90)
    chair(1.26, 0, 90)
    m.lathe('laiton', [(0, 0), (.12, 0), (.2, .07), (.19, .08)], 0, .77, 0)
    for k, color in enumerate(('orange', 'jaune', 'feuille', 'orange')):
        m.ball(color, .08 * math.cos(k * 1.6), .85, .08 * math.sin(k * 1.6), .06)
    for x in (-.78, 0, .78):
        for z in (-.3, .3):
            m.lathe('blanc', [(0, 0), (.09, 0), (.14, .015)], x, .772, z)
            m.lathe('verre', [(.03, 0), (.035, .1)], x + .18, .775, z * .75, n=10)


def hifi(m):
    m.soft('noyer', 0, .06, .1, 1.05, .5, .46, .02)
    m.box('noir', 0, .1, -.135, .98, .42, .01)
    m.box('laiton', 0, .31, -.142, .98, .012, .01)
    for x in (-.25, 0, .25):
        m.lathe('laiton', [(.035, 0), (.03, .02), (0, .02)], x, .42, -.14, turn(x=-90), 12)
    m.box('lumiere', 0, .2, -.142, .4, .05, .01)
    m.soft('graphite', 0, .56, .1, .5, .07, .38, .02)
    m.lathe('noir', [(0, .63), (.16, .63), (.16, .645), (.05, .647), (0, .647)], 0, z=.1, n=24)
    m.lathe('rouge', [(0, .648), (.05, .648)], 0, z=.1, n=16)
    m.rod('chrome', (.2, .66, .22), (.1, .66, .06), .008, 6)
    for x in (-.8, .8):
        m.soft('noir', x, .03, .08, .3, 1.2, .36, .03)
        m.box('noyer', x, .06, -.108, .27, 1.13, .01)
        for y, r in ((.28, .11), (.6, .11), (.88, .07), (1.07, .035)):
            m.lathe('laiton', [(r + .012, 0), (r, .014)], x, y, -.112, turn(x=-90), 20)
            m.lathe('graphite', [(r, .012), (r * .35, .002), (0, .012)], x, y, -.112, turn(x=-90), 20)


def grand_piano(m):
    outline = [(-.75, -.45), (.75, -.45), (.75, -.05), (.62, .25), (.3, .48), (.1, .75), (-.2, .9), (-.55, .9), (-.75, .75)]

    def plate(color, y0, y1, points, at=(0, 0, 0), rot=None):
        p = np.array(points)
        center, n, out = p.mean(0), len(p), []
        for i in range(n):
            a, b = p[i], p[(i + 1) % n]
            out += [((a[0], y1, a[1]), (center[0], y1, center[1]), (b[0], y1, b[1])), ((a[0], y0, a[1]), (b[0], y0, b[1]), (center[0], y0, center[1]))]
            out += [((a[0], y0, a[1]), (a[0], y1, a[1]), (b[0], y1, b[1])), ((a[0], y0, a[1]), (b[0], y1, b[1]), (b[0], y0, b[1]))]
        m.flat(color, out, at, rot)

    plate('noir', .58, .86, outline)
    plate('laiton', .861, .866, [(x * .9, z * .9 + .03) for x, z in outline])
    pivot = np.array([-.75, .87, 0])
    lid = turn(z=38)
    plate('noir', 0, .03, [(x + .75, z) for x, z in outline], pivot, lid)
    m.rod('laiton', (.35, .86, .15), (.12, 1.55, .15), .012, 6)
    m.box('noir', 0, .58, -.56, 1.5, .1, .24)
    m.box('blanc', 0, .68, -.58, 1.36, .02, .17)
    for k in range(25):
        if k % 7 not in (2, 6):
            m.box('noir', -.64 + k * .054, .7, -.545, .024, .015, .1)
    m.box('noir', 0, .86, -.3, .7, .24, .02, turn(x=14))
    m.box('blanc', .02, .89, -.33, .4, .19, .01, turn(x=14))
    for x, z in ((-.62, -.35), (.62, -.35), (-.35, .7)):
        m.lathe('noir', [(.03, .04), (.06, .3), (.05, .58)], x, z=z, n=10)
        m.ball('laiton', x, .035, z, .035, n=8)
    m.soft('noir', 0, .4, -.82, .72, .09, .3, .03)
    for x in (-.3, .3):
        m.rod('noir', (x, 0, -.82), (x, .42, -.82), .025)


def library(m):
    m.box('noyer', 0, 0, .3, 1.94, 2.1, .03)
    for x in (-.96, -.32, .32, .96):
        m.box('noyer', x, 0, .14, .04, 2.1, .34)
    rng = np.random.default_rng(7)
    for row, y in enumerate((.04, .46, .88, 1.3, 1.72)):
        m.box('noyer', 0, y - .04, .14, 1.94, .04, .34)
        m.box('lumiere', 0, y + .345, .26, 1.86, .015, .02)
        for column in range(3):
            left = -.92 + column * .64
            if (row + column) % 4 == 2:
                m.lathe('blanc' if column else 'laiton', [(0, 0), (.06, 0), (.1, .1), (.04, .2), (.05, .23)], left + .28, y, .12)
                continue
            x = left
            while x < left + .5:
                w, h = rng.uniform(.03, .06), rng.uniform(.2, .31)
                m.box(rng.choice(['nuit', 'rubis', 'lin', 'emeraude', 'cognac', 'blanc', 'graphite']), x + w / 2, y, .1, w * .94, h, .2)
                x += w
    m.box('noyer', 0, 2.1, .14, 1.98, .04, .38)


def aquarium(m):
    m.soft('noir', 0, .02, .05, 1.8, .6, .52, .02)
    m.box('laiton', 0, .6, .05, 1.82, .02, .54)
    m.box('eau', 0, .64, .06, 1.74, .56, .44)
    m.box('lin', 0, .62, .05, 1.76, .06, .48)
    m.box('noir', 0, 1.2, .05, 1.82, .06, .54)
    front = -.17
    for x, h, color in ((-.7, .3, 'feuille'), (-.55, .2, 'plante'), (.6, .34, 'plante'), (.73, .22, 'feuille'), (.1, .16, 'feuille')):
        for k in range(3):
            m.box(color, x + k * .04, .68, front, .02, h - k * .05, .012, turn(z=6 - 6 * k))
    for x, color, r in ((-.3, 'rubis', .06), (-.18, 'gris', .08), (.4, 'orange', .05)):
        m.ball(color, x, .69, front + .02, r)
    for x, y, color in ((-.4, .95, 'orange'), (-.1, 1.05, 'jaune'), (.25, .88, 'orange'), (.5, 1.04, 'blanc'), (0, .82, 'rouge')):
        m.flat(color, [((x - .06, y, front - .02), (x, y + .035, front - .02), (x + .05, y, front - .02)), ((x - .06, y, front - .02), (x + .05, y, front - .02), (x, y - .035, front - .02)),
                       ((x + .04, y, front - .02), (x + .09, y + .035, front - .02), (x + .09, y - .035, front - .02))])


def arc_lamp(m):
    m.lathe('marbre', [(0, 0), (.2, 0), (.2, .07), (0, .07)], .2, z=.2)
    points = [(.2 - .62 * (1 - math.cos(t)) * .8, .07 + 1.95 * math.sin(t), .2 - .4 * (1 - math.cos(t)) * .8) for t in np.linspace(0, 1.95, 13)]
    for a, b in zip(points, points[1:]):
        m.rod('laiton', a, b, .014, 6)
    x, y, z = points[-1]
    m.lathe('laiton', [(.2, -.2), (.17, -.08), (.03, 0), (0, 0)], x, y, z, n=20)
    m.ball('lumiere', x, y - .17, z, .1)


def sculpture(m):
    m.soft('marbre', 0, 0, 0, .5, .75, .5, .02)
    m.box('laiton', 0, .75, 0, .42, .02, .42)
    points = []
    for t in np.linspace(0, 2 * math.pi, 21):
        points.append((.2 * math.sin(t) * (1 + .25 * math.cos(2 * t)), 1.17 + .36 * math.cos(t), .1 * math.sin(2 * t)))
    for a, b in zip(points, points[1:]):
        m.rod('laiton', a, b, .05, 9)
        m.ball('laiton', *a, .05, n=9)


def big_plant(m):
    m.lathe('blanc', [(0, 0), (.2, 0), (.29, .5), (.25, .5), (.24, .44)], n=22)
    m.lathe('laiton', [(.206, .02), (.222, .1)], n=22)
    m.lathe('terre', [(0, .45), (.25, .45)])
    for k in range(3):
        m.rod('terre', (0, .44, 0), (.07 * math.cos(k * 2.1), 1. + .15 * k, .07 * math.sin(k * 2.1)), .022, 6)
    for k in range(15):
        ring = k % 3
        m.leaf('plante' if k % 2 else 'feuille', (.05 * math.cos(ring * 2.1), 1. + .15 * ring, .05 * math.sin(ring * 2.1)), k * 2.4, .5 + .06 * ring, .16, .55, .62)


def tower_ac(m):
    """Climatiseur armoire."""
    m.soft('blanc', 0, 0, .18, .52, 1.82, .36, .05)
    m.box('noir', 0, 1.18, -.005, .4, .5, .01)
    for k in range(7):
        m.box('inox', 0, 1.22 + k * .062, -.012, .38, .02, .02, turn(x=25))
    m.box('eau', 0, 1.06, -.005, .16, .05, .01)
    m.box('laiton', 0, .98, -.005, .4, .012, .01)
    for k in range(9):
        m.box('gris', 0, .16 + k * .05, -.004, .38, .012, .01)


# ---------------------------------------------------------------- Cuisine

def pro_range(m):
    """Piano de cuisson et sa hotte."""
    m.soft('noir', 0, .08, .06, .96, .8, .72, .015)
    m.box('inox', 0, .02, .1, .9, .06, .6)
    for x in (-.235, .235):
        m.box('ecran', x, .24, -.306, .4, .36, .012)
        m.rod('laiton', (x - .18, .65, -.34), (x + .18, .65, -.34), .012, 8)
    for k in range(6):
        m.lathe('laiton', [(.03, 0), (.026, .03), (0, .03)], -.38 + k * .152, .77, -.3, turn(x=-90), 12)
    m.box('inox', 0, .88, .06, .97, .03, .73)
    for x in (-.32, 0, .32):
        for z in (-.1, .22):
            m.lathe('noir', [(.11, 0), (.11, .02), (.08, .02)], x, .91, z, n=16)
            m.lathe('laiton', [(.04, 0), (.04, .025), (0, .025)], x, .91, z, n=12)
    m.box('inox', 0, .91, .41, .97, .5, .02)
    m.lathe('cognac', [(0, 0), (.11, 0), (.12, .13), (.11, .13), (0, .1)], -.32, .935, -.1)
    m.lathe('inox', [(.48, 0), (.48, .08), (.16, .26), (.16, .62), (0, .62)], 0, 1.62, .16, n=4, rot=turn(y=45), sx=1.3, sz=1.)


def smart_fridge(m):
    m.soft('graphite', 0, .03, .08, .96, 1.84, .74, .02)
    m.box('noir', 0, 0, .1, .9, .04, .6)
    for x in (-.24, .24):
        m.box('noir', x, .7, -.296, .465, 1.15, .015)
    m.box('noir', 0, .07, -.296, .945, .29, .015)
    m.box('noir', 0, .38, -.296, .945, .3, .015)
    for x in (-.045, .045):
        m.rod('laiton', (x, .85, -.34), (x, 1.55, -.34), .012, 8)
    for y in (.32, .64):
        m.rod('laiton', (-.3, y, -.33), (.3, y, -.33), .012, 8)
    m.box('ciel', .24, 1.18, -.306, .26, .42, .006)
    for k, color in enumerate(('blanc', 'jaune', 'feuille', 'orange')):
        m.box(color, .18 + .12 * (k % 2), 1.24 + .13 * (k // 2), -.311, .09, .1, .004)
    m.box('ecran', -.26, 1.05, -.306, .16, .28, .006)
    m.box('eau', -.26, 1.27, -.311, .1, .03, .004)


def fitted_kitchen(m):
    """Linéaire de trois mètres : évier, four encastré, placards hauts et crédence de marbre."""
    m.box('noir', 0, 0, .16, 2.9, .1, .52)
    m.soft('nuit', -.5, .1, .14, 1.96, .76, .62, .01)
    m.marble(-.5, .86, .12, 1.98, .05, .68, seed=5)
    m.box('marbre', -.5, .91, .45, 1.98, .55, .02)
    for k in range(4):
        x = -1.235 + k * .49
        m.box('nuit', x, .14, -.176, .47, .7, .015)
        m.rod('laiton', (x - .14, .78, -.2), (x + .14, .78, -.2), .01, 6)
    m.box('noir', -.75, .912, .1, .62, .004, .42)
    m.box('inox', -.75, .9, .1, .56, .018, .36)
    for a, b in (((-.75, .91, .34), (-.75, 1.2, .34)), ((-.75, 1.2, .34), (-.75, 1.24, .2)), ((-.75, 1.24, .2), (-.75, 1.14, .14))):
        m.rod('laiton', a, b, .014, 8)
    m.soft('nuit', -.5, 1.5, .28, 1.96, .62, .36, .01)
    for k in range(4):
        x = -1.235 + k * .49
        m.box('nuit' if k % 3 else 'miroir', x, 1.53, .092, .47, .57, .015)
        m.rod('laiton', (x - .12, 1.56, .07), (x + .12, 1.56, .07), .01, 6)
    m.box('lumiere', -.5, 1.485, .22, 1.9, .015, .03)
    m.soft('noyer', .98, .1, .14, .96, 2.02, .62, .01)
    for y, h in ((.62, .52), (1.18, .42)):
        m.box('noir', .98, y, -.176, .74, h, .015)
        m.box('ecran', .98, y + .05, -.186, .62, h - .16, .008)
        m.rod('laiton', (.68, y + h - .06, -.21), (1.28, y + h - .06, -.21), .012, 8)
    m.box('lumiere', .98, 1.52, -.19, .16, .03, .006)
    m.soft('graphite', .02, .91, .2, .26, .34, .3, .03)
    m.lathe('blanc', [(0, 0), (.03, 0), (.04, .06)], .02, .92, .02, n=10)
    m.lathe('laiton', [(0, 0), (.1, 0), (.16, .08), (.15, .08)], -1.25, .91, .12)
    for k, color in enumerate(('jaune', 'orange', 'jaune')):
        m.ball(color, -1.25 + .06 * math.cos(k * 2.1), .99, .12 + .06 * math.sin(k * 2.1), .05)


def kitchen_island(m):
    m.box('noir', 0, 0, .3, 2.3, .08, .6)
    m.soft('noyer', 0, .08, .3, 2.44, .8, .76, .015)
    for k in range(17):
        m.box('noir', -1.12 + k * .14, .12, -.082, .012, .72, .01)
    m.marble(0, .88, .16, 2.76, .07, 1.14, seed=9)
    m.box('noir', .6, .951, .3, .62, .006, .42)
    for x in (.45, .75):
        m.lathe('graphite', [(.1, 0), (.09, 0)], x, .959, .3, n=20)
    for x in (-.85, 0, .85):
        m.lathe('laiton', [(0, 0), (.2, 0), (.2, .02), (.025, .03), (.02, .6), (0, .6)], x, z=-.62)
        m.soft('cognac', x, .6, -.62, .4, .09, .38, .04)
        m.soft('cognac', x, .67, -.79, .38, .22, .06, .028)
        m.lathe('laiton', [(.13, .26), (.145, .27), (.13, .28)], x, z=-.62)
    m.lathe('laiton', [(0, 0), (.14, 0), (.22, .09), (.21, .1)], -.7, .95, .2)
    for k, color in enumerate(('orange', 'feuille', 'jaune', 'orange', 'rouge')):
        m.ball(color, -.7 + .1 * math.cos(k * 1.26), 1.06, .2 + .1 * math.sin(k * 1.26), .065)


# ---------------------------------------------------------------- Chambre

def king_bed(m):
    """La suite : lit de deux mètres, tête de lit capitonnée, deux chevets et leurs lampes."""
    m.soft('noyer', 0, .05, .95, 2.96, 1.3, .06, .015)
    for k in range(6):
        for row in range(2):
            m.soft('lin', -.875 + k * .35, .52 + row * .4, .89, .345, .395, .1, .045)
    m.box('noir', 0, .02, -.03, 1.84, .1, 1.7)
    m.soft('noyer', 0, .1, -.04, 2.06, .16, 1.88, .03)
    m.soft('blanc', 0, .24, -.03, 1.98, .26, 1.82, .09)
    m.soft('nuit', 0, .3, -.4, 2.06, .235, 1.12, .07)
    m.soft('blanc', 0, .4, .12, 2.05, .15, .28, .06)
    m.soft('laiton', 0, .345, -.66, 2.075, .2, .34, .06)
    for x in (-.5, .5):
        m.soft('blanc', x, .48, .62, .8, .18, .42, .08, turn(x=-24))
        m.soft('lin', x, .5, .42, .62, .16, .34, .07, turn(x=-32))
    m.soft('nuit', 0, .51, .27, .5, .13, .26, .06, turn(x=-34))
    for x in (-1.26, 1.26):
        m.soft('noyer', x, .16, .7, .42, .34, .4, .02)
        m.box('laiton', x, .33, .494, .16, .012, .012)
        m.lathe('laiton', [(0, 0), (.08, 0), (.08, .015), (.014, .03), (.014, .2)], x, .5, .7)
        m.lathe('lumiere', [(.14, .18), (.09, .38), (0, .38)], x, .5, .7)


def dressing(m):
    m.box('noyer', 0, 0, .33, 2.94, 2.2, .03)
    m.box('noyer', 0, 2.16, .1, 2.94, .05, .5)
    m.box('noyer', 0, 0, .1, 2.94, .08, .5)
    for x in (-1.45, -.5, .5, 1.45):
        m.box('noyer', x, 0, .1, .04, 2.2, .5)
        m.box('lumiere', x + (.03 if x < 1 else -.03), .1, .28, .012, 2.02, .012)
    rng = np.random.default_rng(3)
    for left, right in ((-1.42, -.54), (.54, 1.42)):
        m.rod('laiton', (left, 1.98, .1), (right, 1.98, .1), .014, 6)
        x = left + .06
        while x < right - .04:
            h = rng.uniform(.6, .95)
            m.box(rng.choice(['blanc', 'nuit', 'lin', 'rubis', 'emeraude', 'graphite', 'cognac']), x, 1.92 - h, .08, .035, h, .36)
            x += rng.uniform(.05, .08)
        for y in (.1, .4):
            m.box('chene', (left + right) / 2, y, .08, .86, .27, .42)
            m.box('laiton', (left + right) / 2, y + .13, -.138, .2, .014, .014)
    for y in (.45, .8, 1.15, 1.5, 1.85):
        m.box('noyer', 0, y - .03, .1, .96, .03, .46)
        for k in range(3):
            x = -.3 + k * .3
            if y < .9:
                m.soft(('cognac', 'noir', 'rubis')[k], x, y, .02, .2, .2, .12, .03)
            else:
                for s in (-.045, .045):
                    m.soft(('blanc', 'cognac', 'noir')[(k + int(y * 3)) % 3], x + s, y, .0, .075, .08, .24, .03)
    for k, color in enumerate(('noir', 'cognac', 'blanc')):
        m.box(color, -.3 + k * .3, .1, .02, .24, .16, .3)


def vanity(m):
    m.soft('blanc', 0, .62, .16, .94, .14, .5, .02)
    m.box('laiton', 0, .69, -.095, .2, .014, .014)
    for x in (-.42, .42):
        for z in (-.03, .36):
            m.rod('laiton', (x, 0, z), (x, .63, z), .016, 6)
    m.lathe('laiton', [(0, 0), (.37, 0), (.37, .03), (.34, .03)], 0, 1.18, .4, turn(x=-90), 32)
    m.lathe('miroir', [(0, .031), (.34, .031)], 0, 1.18, .4, turn(x=-90), 32)
    for k in range(10):
        a = 2 * math.pi * k / 10
        m.ball('lumiere', .355 * math.cos(a), 1.18 + .355 * math.sin(a), .35, .028, n=8)
    for x, r, h, color in ((-.3, .03, .12, 'rubis'), (-.2, .025, .09, 'laiton'), (.28, .04, .07, 'lin'), (.36, .02, .14, 'nuit')):
        m.lathe(color, [(0, 0), (r, 0), (r, h * .7), (r * .4, h * .8), (r * .4, h), (0, h)], x, .76, .12, n=10)
    m.lathe('laiton', [(.16, 0), (.16, .03), (.03, .04), (.03, .4)], 0, z=-.28)
    m.lathe('rubis', [(0, .4), (.2, .4), (.22, .44), (.2, .5), (0, .51)], 0, z=-.28)


# ---------------------------------------------------------------- Salle d'eau

def island_bath(m):
    m.lathe('blanc', [(0, .02), (.3, .02), (.36, .1), (.46, .58), (.45, .6), (.41, .58), (.36, .42)], n=30, sx=1.9)
    m.lathe('eau', [(0, .47), (.375, .47)], n=30, sx=1.9)
    rng = np.random.default_rng(5)
    for _ in range(16):
        a, r = rng.uniform(0, 6.3), rng.uniform(.02, .24)
        m.ball('mousse', r * 1.9 * math.cos(a) + .1, .48, r * math.sin(a), rng.uniform(.04, .08), n=8)
    m.lathe('laiton', [(0, 0), (.05, 0), (.05, .02), (.018, .03), (.018, .92), (0, .92)], -.72, z=.42)
    m.rod('laiton', (-.72, .9, .42), (-.6, .9, .2), .018)
    m.rod('laiton', (-.6, .9, .2), (-.6, .8, .2), .018)
    m.box('noyer', .28, .6, 0, .16, .025, .9)
    m.lathe('lumiere', [(0, 0), (.03, 0), (.03, .08), (0, .08)], .28, .625, -.2)
    m.soft('blanc', .28, .625, .16, .14, .06, .2, .025)


def rain_shower(m):
    m.box('graphite', 0, 0, 0, .98, .04, .98)
    for k in range(5):
        m.box('noir', -.3 + k * .15, .041, 0, .012, .002, .8)
    m.box('marbre', 0, .04, .47, .98, 2.1, .03)
    m.rod('laiton', (.25, .9, .44), (.25, 2.05, .44), .016)
    m.rod('laiton', (.25, 2.05, .44), (0, 2.05, .02), .016)
    m.lathe('laiton', [(0, -.03), (.2, -.03), (.2, 0), (0, 0)], 0, 2.05, .02, n=22)
    m.box('laiton', .25, 1.05, .42, .22, .05, .05)
    m.box('noyer', -.28, .95, .4, .32, .03, .12)
    for x, color in ((-.36, 'emeraude'), (-.26, 'blanc')):
        m.lathe(color, [(0, 0), (.028, 0), (.028, .11), (.01, .13), (.01, .16)], x, .98, .4, n=10)
    m.box('verre', -.48, .04, 0, .015, 2., .94)
    m.box('laiton', -.48, 2.04, 0, .025, .025, .96)


def smart_toilet(m):
    m.soft('blanc', 0, .0, .1, .4, .36, .62, .09)
    m.lathe('blanc', [(.16, .3), (.21, .38), (.21, .42), (.15, .42), (.13, .36)], 0, z=-.06, n=24, sz=1.25)
    m.lathe('eau', [(0, .37), (.135, .37)], 0, z=-.06, n=20, sz=1.25)
    m.soft('blanc', 0, .36, .33, .44, .16, .24, .05)
    m.lathe('blanc', [(0, 0), (.2, 0), (.205, .02), (.19, .035), (0, .04)], 0, .72, .24, turn(x=-80), 24, sz=1.15)
    m.box('noir', .235, .4, .3, .015, .07, .2)
    m.box('ciel', .245, .42, .3, .004, .03, .14)
    m.box('lumiere', 0, .012, .0, .36, .012, .5)
    m.rod('laiton', (-.38, .62, .4), (-.38, .62, .24), .012, 6)
    m.lathe('blanc', [(.055, -.06), (.055, .06)], -.38, .62, .27, turn(z=90), 14)


def double_basin(m):
    m.soft('noyer', 0, .34, .16, 1.86, .44, .5, .015)
    for x in (-.47, .47):
        m.box('laiton', x, .57, -.096, .3, .012, .012)
        m.lathe('blanc', [(0, .02), (.14, .02), (.23, .14), (.22, .15), (.19, .13), (.1, .06)], x, .83, .12, n=24)
        m.rod('laiton', (x, .83, .36), (x, 1.1, .36), .014, 8)
        m.rod('laiton', (x, 1.1, .36), (x, 1.07, .2), .014, 8)
        m.box('laiton', x, 1.22, .405, .78, .84, .015)
        m.box('miroir', x, 1.24, .394, .74, .8, .012)
        m.box('lumiere', x, 2.08, .38, .6, .03, .05)
    m.marble(0, .78, .15, 1.9, .05, .54, seed=2)
    m.soft('lin', 0, .83, .1, .2, .1, .26, .04)
    m.lathe('emeraude', [(0, 0), (.03, 0), (.03, .11), (.01, .13), (.01, .16)], -.16, .83, .22, n=10)


def jacuzzi(m):
    m.soft('noyer', 0, 0, 0, 1.94, .78, 1.94, .06)
    for side in range(4):
        rot = turn(y=side * 90)
        for k in range(13):
            p = rot @ np.array([-.84 + k * .14, 0, -.972])
            m.box('noir', p[0], .06, p[2], .012, .64, .01, rot)
    # Le rebord : quatre bandes autour du bassin.
    for x, z, w, d in ((0, .86, 1.98, .26), (0, -.86, 1.98, .26), (.86, 0, .26, 1.5), (-.86, 0, .26, 1.5)):
        m.soft('blanc', x, .74, z, w, .1, d, .04)
    m.box('eau', 0, .78, 0, 1.5, .02, 1.5)
    rng = np.random.default_rng(8)
    for x, z in ((-.5, -.5), (.5, -.5), (-.5, .5), (.5, .5), (0, 0)):
        for _ in range(7):
            m.ball('mousse', x + rng.normal(0, .09), .795, z + rng.normal(0, .09), rng.uniform(.03, .06), .5, 8)
    for x, z in ((-.74, -.74), (.74, -.74), (-.74, .74), (.74, .74)):
        m.soft('graphite', x, .8, z, .3, .07, .16, .03, turn(y=45 if x * z > 0 else -45))
    m.box('ecran', 0, .842, -.86, .26, .006, .12)
    m.box('ciel', 0, .849, -.86, .2, .003, .07)
    for x in (-.86, .86):
        m.box('lumiere', x, .842, 0, .03, .004, 1.3)


# ---------------------------------------------------------------- Sport, jeux et travail

def treadmill(m):
    m.soft('graphite', 0, .06, -.05, .8, .14, 1.72, .04)
    m.box('noir', 0, .2, -.1, .56, .012, 1.56)
    for x in (-.36, .36):
        m.box('laiton', x, .201, -.1, .05, .01, 1.5)
        m.rod('graphite', (x, .15, .6), (x * .95, 1.25, .78), .03)
        m.rod('noir', (x * .95, 1.02, .74), (x * .95, .98, .3), .022)
    m.soft('noir', 0, 1.2, .76, .84, .42, .07, .025, turn(x=16))
    m.box('ciel', 0, 1.26, .71, .62, .28, .012, turn(x=16))
    m.box('feuille', 0, 1.27, .7, .62, .08, .012, turn(x=16))
    m.box('gris', 0, 1.27, .695, .1, .13, .012, turn(x=16))


def home_gym(m):
    m.box('graphite', 0, 0, 0, 1.9, .03, .94)
    for x in (-.8, .12):
        for z in (-.36, .36):
            m.box('noir', x, .03, z, .07, 2.05, .07)
        m.box('noir', x, 2.05, 0, .07, .07, .8)
        m.box('noir', x, .03, 0, .07, .07, .8)
    for z in (-.36, .36):
        m.box('noir', -.34, 2.05, z, .92, .07, .07)
    m.box('laiton', -.34, 1.93, .36, .5, .1, .02)
    m.rod('chrome', (-1.0, 1.3, -.2), (.34, 1.3, -.2), .018)
    for x in (-.93, .27):
        for k, (r, color) in enumerate(((.24, 'graphite'), (.2, 'rouge'), (.15, 'laiton'))):
            side = -1 if x < 0 else 1
            m.lathe(color, [(0, 0), (r, 0), (r, .035), (0, .035)], x + side * k * .037, 1.3, -.2, turn(z=-90 * side), 20)
    m.soft('cognac', -.34, .42, -.02, .34, .1, .84, .04)
    for z in (-.3, .3):
        m.box('noir', -.34, .03, z, .3, .4, .06)
    m.box('noir', .68, .03, .2, .6, .06, .4)
    for y in (.32, .62):
        m.box('noir', .68, y, .2, .6, .04, .3, turn(x=-14))
        for k in range(4):
            x = .46 + k * .145
            for z in (.09, .3):
                m.lathe('graphite', [(0, -.045), (.058, -.045), (.058, .045), (0, .045)], x, y + .1, z, turn(x=90), 8)
            m.rod('chrome', (x, y + .1, .1), (x, y + .1, .3), .014, 6)
    for x in (.4, .96):
        m.box('noir', x, .03, .24, .05, .75, .05)
    m.ball('emeraude', .7, .24, -.22, .22, n=18)


def pool_table(m):
    for x in (-.95, .95):
        for z in (-.42, .42):
            m.lathe('noyer', [(.07, 0), (.05, .1), (.09, .5), (.1, .6)], x, z=z, n=12)
    m.soft('noyer', 0, .55, 0, 2.36, .24, 1.3, .03)
    m.box('tapis', 0, .785, 0, 2.1, .012, 1.04)
    for x, z, w, d in ((0, .59, 2.36, .13), (0, -.59, 2.36, .13), (1.115, 0, .13, 1.06), (-1.115, 0, .13, 1.06)):
        m.soft('noyer', x, .77, z, w, .08, d, .02)
    for x in (-1.04, 0, 1.04):
        for z in (-.51, .51):
            m.lathe('noir', [(0, 0), (.062, 0)], x, .8, z, n=14)
            m.lathe('laiton', [(.062, 0), (.078, 0)], x, .851, z * 1.1, n=14)
    colors, k = ('jaune', 'nuit', 'rouge', 'rubis', 'orange', 'emeraude', 'noir', 'blanc', 'lagune', 'cognac'), 0
    for row in range(4):
        for i in range(row + 1):
            m.ball(colors[k], .45 + row * .056, .826, (i - row / 2) * .064, .03, n=10)
            k += 1
    m.ball('blanc', -.55, .826, .05, .03, n=10)
    m.rod('chene', (-1.35, .9, -.12), (-.62, .83, .04), .012, 6)
    m.box('noir', 1.4, 0, .1, .04, 1.3, .3)
    for z in (0, .1, .2):
        m.rod('chene', (1.36, .05, z), (1.38, 1.42, z), .012, 6)


def pro_desk(m):
    m.soft('noyer', 0, .7, .06, 1.92, .06, .72, .015)
    m.soft('noir', .72, .05, .08, .42, .65, .6, .015)
    for y in (.12, .33, .54):
        m.box('laiton', .72, y + .1, -.23, .16, .012, .012)
    m.box('laiton', -.88, 0, .06, .04, .7, .6)
    for x, angle in ((-.64, -24), (0, 0), (.64, 24)):
        m.box('noir', x, 1.0, .28 - abs(x) * .12, .62, .37, .025, turn(y=angle))
        rot = turn(y=angle)
        p = rot @ np.array([0, 0, -.016])
        m.box(('ciel', 'lagune', 'emeraude')[int(x > 0) + int(x >= 0)], x + p[0], 1.015, .28 - abs(x) * .12 + p[2], .59, .34, .006, rot)
        for k in range(3):
            q = rot @ np.array([-.18 + k * .16, 0, -.021])
            m.box(('jaune', 'blanc', 'feuille')[k], x + q[0], 1.06, .28 - abs(x) * .12 + q[2], .1, .08 + .06 * ((k * 2 + int(x > 0)) % 3), .004, rot)
        m.rod('graphite', (x * .8, .76, .3), (x, 1.05, .3 - abs(x) * .12), .015, 6)
    m.soft('graphite', -.1, .76, -.08, .46, .025, .16, .01)
    m.soft('blanc', .24, .76, -.08, .07, .03, .11, .014)
    m.lathe('laiton', [(0, 0), (.07, 0), (.07, .015), (.012, .02), (.012, .3)], -.84, .76, -.1)
    m.lathe('lumiere', [(.1, .26), (.06, .38), (0, .38)], -.84, .76, -.1)
    m.lathe('graphite', [(0, .03), (.28, .03), (.27, .06), (.03, .08), (.03, .4)], -.02, z=-.42, n=5)
    m.soft('noir', -.02, .4, -.42, .52, .1, .5, .045)
    m.soft('noir', -.02, .5, -.66, .5, .68, .1, .045, turn(x=-8))
    for x in (-.3, .26):
        m.soft('noir', x, .6, -.42, .06, .05, .32, .02)


# ---------------------------------------------------------------- Jardin et terrasse

def sun_lounger(m):
    for x in (-.32, .32):
        for z in (-.72, .3):
            m.box('chene', x, 0, z, .05, .26, .05)
        m.box('chene', x, .24, -.06, .05, .05, 1.76)
    m.soft('blanc', 0, .28, -.32, .68, .11, 1.2, .05)
    m.soft('blanc', 0, .43, .52, .68, .11, .72, .05, turn(x=-32))
    m.soft('emeraude', 0, .6, .66, .46, .1, .2, .045, turn(x=-32))
    m.soft('emeraude', 0, .388, -.66, .7, .02, .34, .009)


def garden_lounge(m):
    """Canapé d'extérieur, table basse et parasol."""
    for x, w in ((0, 2.7),):
        m.box('chene', x, .16, .55, w, .1, .84)
    for x in (-1.3, 1.3):
        m.box('chene', x, 0, .55, .08, .56, .84)
        m.box('chene', x, .54, .55, .12, .04, .9)
    m.box('chene', 0, .3, .94, 2.6, .4, .05)
    for x in (-.82, 0, .82):
        m.soft('blanc', x, .26, .5, .8, .16, .76, .06)
        m.soft('blanc', x, .4, .82, .78, .38, .16, .07, turn(x=12))
    for x, color in ((-1.02, 'orange'), (.3, 'emeraude'), (1.04, 'orange')):
        m.soft(color, x, .43, .64, .36, .34, .13, .06, turn(x=18, z=8))
    m.box('graphite', 0, 0, -.4, .8, .3, .4)
    m.soft('chene', 0, .3, -.4, 1.1, .05, .6, .015)
    m.lathe('verre', [(.03, 0), (.04, .13)], .2, .35, -.35, n=10)
    m.lathe('orange', [(0, 0), (.028, 0), (.034, .09), (0, .09)], .2, .352, -.35, n=10)
    m.lathe('blanc', [(0, 0), (.1, 0), (.15, .04)], -.2, .35, -.4)
    m.lathe('graphite', [(0, 0), (.26, 0), (.26, .07), (0, .07)], -1.2, z=-.45)
    m.rod('graphite', (-1.2, .05, -.45), (-1.2, 2.45, -.45), .028)
    m.rod('graphite', (-1.2, 2.45, -.45), (-.6, 2.4, 0), .022)
    m.lathe('lin', [(1., 2.02), (.55, 2.22), (0, 2.38)], -.6, z=0, n=8)
    m.lathe('chene', [(0, 2.34), (.55, 2.18), (.98, 1.99)], -.6, z=0, n=8)


def summer_kitchen(m):
    m.soft('graphite', 0, .06, .1, 1.9, .8, .7, .015)
    m.marble(0, .86, .1, 1.94, .05, .74, seed=6)
    for x in (-.72, .72):
        m.box('noyer', x, .1, -.256, .42, .7, .015)
        m.rod('laiton', (x - .1, .7, -.28), (x + .1, .7, -.28), .01, 6)
    m.box('noir', 0, .12, -.256, .9, .6, .015)
    m.box('inox', 0, .91, .1, .92, .1, .56)
    m.lathe('inox', [(.3, 0), (.29, .1), (.2, .22), (0, .28)], 0, 1.01, .16, n=16, sx=1.5)
    m.rod('laiton', (-.26, 1.1, -.17), (.26, 1.1, -.17), .014)
    for x in (-.3, -.1, .1, .3):
        m.lathe('laiton', [(.03, 0), (.026, .03), (0, .03)], x, .96, -.18, turn(x=-90), 12)
    m.lathe('inox', [(0, 0), (.15, 0), (.17, .01)], .74, .911, .1, n=20)
    m.rod('laiton', (.74, .91, .34), (.74, 1.15, .34), .012)
    m.rod('laiton', (.74, 1.15, .34), (.74, 1.12, .16), .012)
    m.box('noyer', -.7, .91, .08, .34, .025, .24)
    for k, color in enumerate(('rouge', 'rouge', 'feuille')):
        m.ball(color, -.78 + k * .08, .96, .08, .035, n=8)


def big_rug(m):
    """Grand tapis : on marche dessus."""
    m.box('lin', 0, 0, 0, 2.94, .018, 1.94)
    m.box('nuit', 0, .018, 0, 2.74, .002, 1.74)
    m.box('lin', 0, .02, 0, 2.6, .002, 1.6)
    for x in (-.87, 0, .87):
        m.flat('nuit', [((x - .4, .0235, 0), (x, .0235, .62), (x + .4, .0235, 0)), ((x - .4, .0235, 0), (x + .4, .0235, 0), (x, .0235, -.62))])
        m.flat('laiton', [((x - .24, .025, 0), (x, .025, .38), (x + .24, .025, 0)), ((x - .24, .025, 0), (x + .24, .025, 0), (x, .025, -.38))])


def soft_rug(m):
    """Tapis moelleux, aux bouts arrondis."""
    points = [(math.copysign(abs(math.cos(a)) ** .5, math.cos(a)), math.copysign(abs(math.sin(a)) ** .5, math.sin(a))) for a in np.linspace(0, 2 * math.pi, 41)[:-1]]
    for k, (color, w, d) in enumerate((('chene', 1.48, .98), ('blanc', 1.42, .92), ('lin', 1.2, .7), ('blanc', 1.15, .65))):
        y = .012 + k * .003
        ring = [(x * w, y, z * d) for x, z in points]
        m.flat(color, [((0, y, 0), b, a) for a, b in zip(ring, ring[1:] + ring[:1])])


ALL = [giant_tv, leather_sofa, lounge_chair, marble_table, dining_table, hifi, grand_piano, library, aquarium, arc_lamp, sculpture, big_plant, tower_ac, pro_range, smart_fridge, fitted_kitchen,
       kitchen_island, king_bed, dressing, vanity, island_bath, rain_shower, smart_toilet, double_basin, jacuzzi, treadmill, home_gym, pool_table, pro_desk, sun_lounger, garden_lounge, summer_kitchen, big_rug, soft_rug]

if __name__ == '__main__':
    for build in ALL:
        if len(sys.argv) == 1 or build.__name__ in sys.argv[1:]:
            model = Model()
            build(model)
            model.save(build.__name__)
