"""Refait dans Blender les meubles les plus vus, à la place de ceux de meubles_boutique.py et meubles_luxe.py.

Usage : python Outils/blender/meubles.py [nom ...]    (module bpy 5.3 ; tout, sans nom)
Repère de meubles_luxe.py : 1 case = 1 m, posé au sol, l'avant vers -z. Une matière unie par couleur, sans texture :
le jeu recolore celle que nomme « Dye ». Chaque meuble est ramené aux dimensions exactes de l'ancien (SIZES).
"""
import math
import os
import sys

import bpy  # avant bmesh, qui en dépend
import bmesh
import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from meubles_luxe import Model, turn

# Boîte de chaque meuble : (x, y, z) le plus petit, puis le plus grand.
SIZES = {
    'leather_sofa': ((-1.46, 0.0, -0.96), (1.45, 0.8518, 0.95)),
    'king_bed': ((-1.48, 0.02, -0.98), (1.48, 1.35, 0.98)),
    'tv': ((-0.88, 0.0, -0.081), (0.88, 1.0805, 0.38)),
    'gamer_set': ((-0.97, 0.0, -0.6411), (0.97, 1.32, 0.4782)),
    'smart_fridge': ((-0.48, 0.0, -0.352), (0.48, 1.87, 0.45)),
    'elephant_statue': ((-0.43, 0.0, -0.258), (0.5908, 0.9941, 0.25)),
    'arc_lamp': ((-0.6796, 0.0, -0.4385), (0.4, 2.0311, 0.397)),
    'big_plant': ((-0.578, 0.0, -0.6619), (0.5604, 1.4208, 0.5503)),
    'dining_table': ((-1.5167, 0.0, -0.9767), (1.5167, 0.9385, 0.9767)),
    'island_bath': ((-0.874, 0.0, -0.4575), (0.874, 0.92, 0.4692)),
}
ALL = {}


def item(function):
    ALL[function.__name__] = function
    return function


def smooth(profile, r, steps=2):
    """Arrondit les angles d'un profil [(rayon, hauteur), ...]."""
    p = [np.array(q, float) for q in profile]
    out = [p[0]]
    for a, b, c in zip(p, p[1:], p[2:]):
        u, v = a - b, c - b
        lu, lv = np.linalg.norm(u), np.linalg.norm(v)
        cut = min(r, lu * .45, lv * .45)
        start, end = b + u / lu * cut, b + v / lv * cut
        for t in np.linspace(0, 1, steps + 1):
            out.append((1 - t) ** 2 * start + 2 * t * (1 - t) * b + t * t * end)
    return out + [p[-1]]


class Workshop:
    """Assemble des volumes adoucis, puis les confie à Model pour l'export."""

    def __init__(self):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.parts = []

    def keep(self, color, points, faces, at=(0, 0, 0), rot=None, angle=42, weld=1e-5):
        rot = np.eye(3) if rot is None else rot
        points = np.asarray(points, float) @ rot.T + np.array(at, float)
        bm = bmesh.new()
        vertices = [bm.verts.new(p) for p in points]
        for face in faces:
            if len(set(face)) > 2:
                try:
                    bm.faces.new([vertices[i] for i in face])
                except ValueError:
                    pass
        if weld:
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=weld)
            bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=weld)
        return self.keep_bmesh(color, bm, angle)

    def keep_bmesh(self, color, bm, angle=42):
        mesh = bpy.data.meshes.new(color)
        for face in bm.faces:
            face.smooth = True
        bm.to_mesh(mesh)
        bm.free()
        mesh.set_sharp_from_angle(angle=math.radians(angle))
        thing = bpy.data.objects.new(color, mesh)
        bpy.context.scene.collection.objects.link(thing)
        # Les grandes faces restent plates, seules les arêtes prennent la lumière.
        weighted = thing.modifiers.new('normales', 'WEIGHTED_NORMAL')
        weighted.keep_sharp = True
        self.parts.append((color, thing))
        return thing

    # ------------------------------------------------------------ Formes

    def soft(self, color, x, y, z, w, h, d, r=.03, rot=None, seg=None, cells=(1, 1, 1), crown=0., form=None, bottom=True):
        """Pavé aux arêtes rondes : x et z au centre, y au pied. crown bombe le dessus ; form déforme les points."""
        half = np.array((w, h, d)) / 2
        seg = seg or (2 if r > .025 else 1)
        r = min(r, half.min() * .98)
        inner = half - r
        arc = [math.tan(math.pi / 4 * k / seg) for k in range(seg + 1)]

        def steps(n):
            return [(-1, -a) for a in arc[::-1]] + [(-1 + 2 * k / n, 0) for k in range(1, n)] + [(1, a) for a in arc]

        points, faces = [], []
        for axis in range(3):
            u, v = (axis + 1) % 3, (axis + 2) % 3
            us, vs = steps(cells[u]), steps(cells[v])
            for side in (-1, 1):
                if axis == 1 and side < 0 and not bottom:
                    continue
                start = len(points)
                for cu, a in us:
                    for cv, b in vs:
                        way, core = np.zeros(3), np.zeros(3)
                        way[axis], way[u], way[v] = side, a, b
                        core[axis], core[u], core[v] = side * inner[axis], cu * inner[u], cv * inner[v]
                        points.append(core + way / np.linalg.norm(way) * r)
                n = len(vs)
                for i in range(len(us) - 1):
                    for j in range(n - 1):
                        q = (start + i * n + j, start + i * n + n + j, start + i * n + n + 1 + j, start + i * n + 1 + j)
                        faces.append(q if side > 0 else q[::-1])
        points = np.array(points)
        if crown:
            up = np.clip(points[:, 1] / half[1], 0, 1)
            points[:, 1] += crown * up * (1 - (points[:, 0] / half[0]) ** 2) * (1 - (points[:, 2] / half[2]) ** 2)
        if form:
            points = np.array([form(p) for p in points])
        return self.keep(color, points, faces, (x, y + h / 2, z), rot)

    def slab(self, color, x, y, z, w, h, d, rot=None, chamfer=.004):
        """Petite pièce sans dessous, au dessus un peu rentré : touches et bibelots."""
        a, c, e = w / 2, d / 2, chamfer
        points = [(-a, 0, -c), (a, 0, -c), (a, 0, c), (-a, 0, c), (-a + e, h, -c + e), (a - e, h, -c + e), (a - e, h, c - e), (-a + e, h, c - e)]
        self.keep(color, points, [(4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], (x, y, z), rot, angle=20)

    def seat(self, color, x, y, z, w, h, d, r=.05, crown=.03, rot=None, seam=.007, cells=(3, 1, 3), seg=2):
        """Coussin d'assise : dessus bombé et passepoil cousu tout autour."""
        rot = np.eye(3) if rot is None else rot
        self.soft(color, x, y, z, w, h, d, r, rot, seg, cells, crown, bottom=False)
        if seam:
            ring, lift = [], h / 2 - r * .3
            a, b, c = w / 2 - r * .3, d / 2 - r * .3, r * 1.1
            for cx, cz, first in ((a - c, b - c, 0), (-a + c, b - c, 90), (-a + c, -b + c, 180), (a - c, -b + c, 270)):
                for k in (0, 45, 90):
                    t = math.radians(first + k)
                    ring.append(rot @ np.array((cx + c * math.cos(t), lift, cz + c * math.sin(t))) + (x, y + h / 2, z))
            self.tube(color, ring, seam, 5, closed=True)

    def pillow(self, color, x, y, z, w, h, t, rot=None, n=6):
        """Coussin de décoration, debout : coins pointus, milieu gonflé."""
        points, faces = [], []
        grid = np.sin(np.linspace(-1, 1, n + 1) * math.pi / 2)
        for side in (-1, 1):
            start = len(points)
            for u in grid:
                for v in grid:
                    puff = ((1 - u ** 4) * (1 - v ** 4)) ** .5
                    # Coins arrondis : ils rentrent un peu.
                    corner = 1 - .06 * (u * v) ** 4
                    points.append((u * w / 2 * corner * (1 - .05 * (1 - v * v)), v * h / 2 * corner * (1 - .05 * (1 - u * u)), side * t / 2 * puff))
            for i in range(n):
                for j in range(n):
                    q = (start + i * (n + 1) + j, start + (i + 1) * (n + 1) + j, start + (i + 1) * (n + 1) + j + 1, start + i * (n + 1) + j + 1)
                    faces.append(q if side > 0 else q[::-1])
        self.keep(color, points, faces, (x, y + h / 2, z), rot, angle=75)

    def tube(self, color, path, r=.02, n=8, closed=False, angle=50):
        """Un tube le long d'un chemin ; r est un rayon, ou un par point."""
        path = [np.array(p, float) for p in path]
        count = len(path)
        radius = [r] * count if np.isscalar(r) else list(r)
        points, faces, side = [], [], None
        for k, p in enumerate(path):
            before = path[k - 1] if closed or k else p
            after = path[(k + 1) % count] if closed or k < count - 1 else p
            along = after - before
            along /= np.linalg.norm(along)
            if side is None:
                side = np.cross(along, (0, 0, 1) if abs(along[2]) < .9 else (1, 0, 0))
            side = side - along * side.dot(along)
            side /= np.linalg.norm(side)
            other = np.cross(along, side)
            for i in range(n):
                a = 2 * math.pi * i / n
                points.append(p + (side * math.cos(a) + other * math.sin(a)) * radius[k])
        for k in range(count if closed else count - 1):
            for i in range(n):
                j, m = (i + 1) % n, (k + 1) % count
                faces.append((k * n + i, k * n + j, m * n + j, m * n + i))
        if not closed:
            faces += [tuple(range(n))[::-1], tuple((count - 1) * n + i for i in range(n))]
        self.keep(color, points, faces, angle=angle)

    def lathe(self, color, profile, x=0, y=0, z=0, rot=None, n=20, sx=1., sz=1., angle=42, form=None):
        """Solide de révolution, profil de bas en haut par l'extérieur."""
        points = [(max(r, 0) * math.cos(2 * math.pi * i / n) * sx, h, max(r, 0) * math.sin(2 * math.pi * i / n) * sz) for r, h in profile for i in range(n)]
        if form:
            points = [form(p) for p in points]
        faces = [(k * n + i, k * n + n + i, k * n + n + (i + 1) % n, k * n + (i + 1) % n) for k in range(len(profile) - 1) for i in range(n)]
        self.keep(color, points, faces, (x, y, z), rot, angle)

    def ball(self, color, x, y, z, r, sy=1., detail=2, sx=1., sz=1., rot=None):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=r)
        rot = np.eye(3) if rot is None else rot
        for v in bm.verts:
            v.co = rot @ (np.array(v.co) * (sx, sy, sz)) + (x, y, z)
        self.keep_bmesh(color, bm, 80)

    def plate(self, color, outline, z, at=(0, 0, 0), rot=None):
        """Une silhouette (x, y) plate, vue de l'avant : sert aux images des écrans."""
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(outline, outline[1:] + outline[:1]))
        outline = outline if area < 0 else outline[::-1]
        self.keep(color, [(x, y, z) for x, y in outline], [tuple(range(len(outline)))], at, rot)

    def cloth(self, color, rows, thick=.012):
        """Une étoffe : grille de points, avec son épaisseur."""
        grid = np.array(rows, float)
        n, m = grid.shape[:2]
        normal = np.cross(np.gradient(grid, axis=0), np.gradient(grid, axis=1))
        normal /= np.linalg.norm(normal, axis=2)[..., None]
        points = np.concatenate([(grid + normal * thick).reshape(-1, 3), grid.reshape(-1, 3)])
        faces, low = [], n * m
        for i in range(n - 1):
            for j in range(m - 1):
                q = (i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1)
                faces += [q, tuple(low + k for k in q[::-1])]
        edge = [j for j in range(m)] + [i * m + m - 1 for i in range(1, n)] + [(n - 1) * m + j for j in range(m - 2, -1, -1)] + [i * m for i in range(n - 2, 0, -1)]
        faces += [(a, b, low + b, low + a) for a, b in zip(edge, edge[1:] + edge[:1])]
        self.keep(color, points, faces, angle=50)

    def blade(self, color, base, left, tip, right):
        """Une petite feuille pliée le long de sa nervure, visible des deux côtés."""
        front = np.array([base, left, tip, right], float)
        normal = np.cross(front[2] - front[0], front[3] - front[1])
        normal = normal / np.linalg.norm(normal) * .0015
        self.keep(color, np.concatenate([front, front - normal]), [(0, 1, 2), (0, 2, 3), (4, 6, 5), (4, 7, 6)], weld=0, angle=80)

    def fuse(self, color, count, voxel, triangles, passes=6):
        """Fond en une seule peau les derniers volumes ajoutés, puis l'allège."""
        chosen, self.parts = self.parts[-count:], self.parts[:-count]
        bm = bmesh.new()
        for _, thing in chosen:
            bm.from_mesh(thing.data)
        thing = self.keep_bmesh(color, bm, 180)
        thing.modifiers.clear()
        remesh = thing.modifiers.new('peau', 'REMESH')
        remesh.mode, remesh.voxel_size, remesh.use_smooth_shade = 'VOXEL', voxel, True
        relax = thing.modifiers.new('lissage', 'SMOOTH')
        relax.factor, relax.iterations = .5, passes
        faces = len(thing.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.polygons) * 2
        light = thing.modifiers.new('allegement', 'DECIMATE')
        light.ratio = min(1, triangles / faces)

    # ------------------------------------------------------------ Export

    def save(self, name):
        model, graph = Model(), bpy.context.evaluated_depsgraph_get()
        graph.update()
        for color, thing in self.parts:
            mesh = thing.evaluated_get(graph).to_mesh()
            mesh.calc_loop_triangles()
            points = np.array([v.co for v in mesh.vertices])
            normals = np.array([n.vector for n in mesh.corner_normals])
            loops = np.array([l.vertex_index for l in mesh.loops])
            faces = np.array([t.loops for t in mesh.loop_triangles])
            model.add(color, points[loops], normals, faces)
        if '-v' in sys.argv:
            count = {}
            for color, thing in self.parts:
                mesh = thing.evaluated_get(graph).to_mesh()
                mesh.calc_loop_triangles()
                count.setdefault((color, len(mesh.loop_triangles)), []).append(1)
            print(sorted(((k[1] * len(v), k, len(v)) for k, v in count.items()), reverse=True)[:16])
        low = np.min([np.concatenate(p[0]).min(0) for p in model.parts.values()], 0)
        high = np.max([np.concatenate(p[0]).max(0) for p in model.parts.values()], 0)
        if name in SIZES:
            a, b = (np.array(v) for v in SIZES[name])
            scale = (b - a) / (high - low)
            print(f'{name:16} ajusté de {np.round((scale - 1) * 100, 1)} %, décalé de {np.round((a + b - low - high) / 2, 3)} m')
            for part in model.parts.values():
                part[0] = [(p - low) * scale + a for p in part[0]]
                part[1] = [n / scale for n in part[1]]
        model.save(name)


# ---------------------------------------------------------------- Salon

@item
def leather_sofa(m):
    """Panoramique en cuir : trois places et une méridienne à droite."""
    for x, z in ((-1.3, .84), (1.33, .84), (-1.3, .1), (1.33, -.82), (.67, -.82)):
        m.tube('laiton', [(x, 0, z), (x, .13, z)], [.017, .028], 8)
    m.soft('cuir', 0, .1, .47, 2.88, .19, .93, .05, seg=1)
    m.soft('cuir', 1., .1, -.44, .88, .19, 1., .05, seg=1)
    # Dossier d'une pièce, un peu renversé, puis l'accoudoir en boudin.
    m.soft('cuir', 0, .22, .845, 2.9, .53, .2, .09, turn(x=3), cells=(6, 1, 1))
    m.soft('cuir', -1.35, .2, .4, .21, .43, .94, .095, cells=(1, 1, 3), crown=.02)
    for x in (-.79, .06):
        m.seat('cuir', x, .27, .3, .84, .17, .82, .06)
    m.seat('cuir', .965, .27, -.12, .94, .17, 1.64, .06, cells=(3, 1, 5))
    for x, w in ((-.79, .84), (.06, .84), (.965, .93)):
        def plump(p, w=w):
            # Le bas s'écrase sur l'assise, le milieu gonfle.
            belly = (1 - (2 * p[0] / w) ** 2) * (1 - (p[1] / .24) ** 2)
            return (p[0] * (1 - .05 * max(0, p[1] / .22) ** 2), p[1] + .025 * (1 - (2 * p[0] / w) ** 2) * max(0, p[1] / .22), p[2] - .045 * belly * (p[2] < 0))
        m.soft('cuir', x, .41, .66, w - .02, .44, .2, .085, turn(x=11), cells=(4, 3, 1), form=plump)
        # Passepoil du coussin de dossier.
        lean, ring = turn(x=11), []
        for cx, cy, start in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
            for k in (0, 45, 90):
                t = math.radians(start + k)
                q = np.array((cx * (w / 2 - .105) + .07 * math.cos(t), cy * .125 + .07 * math.sin(t), -.083))
                ring.append(lean @ (np.array(plump(q)) + (0, 0, .032 * (1 - (2 * q[0] / w) ** 2) * (1 - (q[1] / .24) ** 2) * 1.4)) + (x, .63, .66))
        m.tube('cuir', ring, .007, 5, closed=True)
    for x, z, color, angle in ((-1.07, .47, 'emeraude', 12), (-.72, .44, 'cognac', -12), (1.16, .47, 'emeraude', -10), (.36, .46, 'lin', 7)):
        m.pillow(color, x, .43, z, .43, .41, .2, turn(x=17, z=angle))
    # Le plaid posé en travers de la méridienne, qui retombe sur le côté.
    path = [(.53, .458), (.62, .463), (.8, .478), (.97, .484), (1.14, .478), (1.32, .465), (1.41, .452), (1.447, .425), (1.452, .36), (1.456, .27), (1.45, .19)]
    rows = []
    for i, (x, y) in enumerate(path):
        fall = max(0, i - 7) / 3
        rows.append([(x + .012 * fall * (1 + math.sin(k * 2.1)), y + .004 * math.sin(k * 2.1 + i * .4) * (1 - fall), -.62 + (k / 8 - .5) * (.42 + .02 * math.sin(i))) for k in range(9)])
    m.cloth('cognac', [row[::-1] for row in rows], .011)


@item
def tv(m):
    """43 pouces sur son meuble : deux portes, une niche et le décodeur."""
    for x in (-.74, .74):
        for z, lean in ((.02, -.02), (.3, .02)):
            m.tube('noir', [(x * 1.03, 0, z + lean), (x, .12, z)], [.012, .021], 8)
    base, deep, back = 1.76, .44, .16
    m.soft('chene', 0, .405, back, base, .04, deep, .014)
    m.soft('chene', 0, .105, back, base, .035, deep, .012)
    for x in (-base / 2 + .018, base / 2 - .018):
        m.soft('chene', x, .115, back, .034, .31, deep - .006, .01, seg=1)
    for x in (-.29, .29):
        m.soft('chene', x, .13, back + .01, .024, .28, deep - .04, .006, seg=1)
    m.soft('noir', 0, .13, .355, 1.7, .28, .02, .005, seg=1)
    for side in (-1, 1):
        m.soft('blanc', side * .575, .143, -.044, .53, .26, .022, .009)
        m.tube('inox', [(side * .37, .2, -.058), (side * .37, .2, -.071), (side * .37, .34, -.071), (side * .37, .34, -.058)], .007, 6)
    # Dans la niche : une tablette, le décodeur et quelques boîtiers.
    m.soft('chene', 0, .265, .17, .56, .018, .36, .005, seg=1)
    m.soft('noir', -.06, .285, .13, .34, .055, .22, .012, seg=1)
    m.ball('lumiere', .06, .312, .018, .006, detail=1)
    for k, color in enumerate(('noir', 'ciel', 'soir', 'blanc', 'lagune', 'noir')):
        m.soft(color, -.2 + k * .034, .14, .15, .028, .1 + .012 * (k % 3), .16, .004, seg=1)
    # La dalle, son cadre fin et ses pieds en V renversé.
    w, h, low = 43 * .0254 * .8716, 43 * .0254 * .8716 * 9 / 16, .525
    m.soft('noir', 0, low - .015, .175, w + .032, h + .036, .03, .012)
    m.soft('noir', 0, low + .06, .2, w * .6, h * .6, .05, .02, seg=1)
    for x in (-.3, .3):
        m.tube('noir', [(x * 1.12, .452, .06), (x, .475, .13), (x, .53, .175), (x, .475, .22), (x * 1.12, .452, .3)], .009, 6)
    evening(m, w, h, low + .003, .159)


def evening(m, w, h, y, z, cloud='blanc'):
    """À l'écran : le soir tombe sur la lagune."""
    def shape(color, points, layer):
        m.plate(color, [(px * w, y + py * h) for px, py in points], z - layer * .0012)

    def disc(cx, cy, r, low=0., n=20):
        return [(cx + r * math.cos(a) * h / w, cy + r * math.sin(a)) for a in np.linspace(low, 2 * math.pi - low if low else 2 * math.pi, n + 1)[:-1]]

    shape('ciel', [(-.5, .4), (.5, .4), (.5, 1), (-.5, 1)], 0)
    wave = [(x, .62 + .035 * math.sin(x * 9 + 1)) for x in np.linspace(-.5, .5, 13)]
    shape('soir', [(-.5, .34)] + wave + [(.5, .34)], 1)
    shape('lumiere', disc(.17, .52, .15), 2)
    for cx, cy, s in ((-.28, .83, 1.), (.33, .78, .7)):
        puffs = [max(math.sqrt(max(0, q * q - (u - o) ** 2)) * w / h for o, q in ((-.06, .032), (0, .05), (.055, .036))) for u in np.linspace(-.092, .091, 25)]
        shape(cloud, [(cx + u * s, cy + v * s) for u, v in zip(np.linspace(-.092, .091, 25), puffs)] + [(cx + .091 * s, cy - .004), (cx - .092 * s, cy - .004)], 2)
    x = -.5
    for k, (wide, tall) in enumerate(((.09, .16), (.07, .3), (.1, .2), (.06, .38), (.08, .24), (.05, .12), (.12, .07), (.09, .05), (.07, .15), (.09, .26), (.06, .2), (.12, .12))):
        shape('tour', [(x, .3), (x + wide, .3), (x + wide, .36 + tall), (x, .36 + tall)], 3)
        if tall > .14:
            for row in range(int(tall / .075)):
                for column in (.3, .7):
                    if (row * 3 + k + int(column * 10)) % 4:
                        cx, cy = x + wide * column, .4 + row * .075
                        shape('lumiere', [(cx - .008, cy), (cx + .008, cy), (cx + .008, cy + .03), (cx - .008, cy + .03)], 4)
        x += wide
    shape('lagune', [(-.5, 0), (.5, 0), (.5, .34), (-.5, .34)], 5)
    for cy, half in ((.28, .1), (.215, .075), (.15, .09), (.085, .045)):
        shape('soir', [(.17 - half, cy), (.17 - half * .7, cy - .012), (.17 + half * .7, cy - .012), (.17 + half, cy), (.17 + half * .7, cy + .012), (.17 - half * .7, cy + .012)], 6)
    # Une pirogue passe.
    shape('tour', [(-.32, .2), (-.28, .155), (-.1, .155), (-.05, .21), (-.11, .185), (-.27, .185)], 6)
    shape('tour', disc(-.2, .275, .022, n=10), 6)
    shape('tour', [(-.212, .18), (-.188, .18), (-.19, .255), (-.21, .255)], 6)


@item
def arc_lamp(m):
    """Lampe arc : socle de marbre, tige courbe, cloche doublée de clair."""
    m.lathe('marbre', smooth([(0, 0), (.197, 0), (.197, .075), (0, .075)], .018, 3), .2, 0, .2, n=32)
    m.lathe('laiton', smooth([(.045, .07), (.045, .1), (.022, .13), (.016, .13)], .01), .2, 0, .2, n=16)
    path = [(.2 - .62 * (1 - math.cos(t)) * .8, .08 + 1.93 * math.sin(t), .2 - .4 * (1 - math.cos(t)) * .8) for t in np.linspace(0, 1.95, 30)]
    m.tube('laiton', path, .0135, 10)
    joint = path[13]
    m.tube('laiton', [path[12], joint, path[14]], .019, 10)
    x, y, z = path[-1]
    m.ball('laiton', x, y - .004, z, .026)
    outer = [(.2 * math.sin(a), -.205 + .19 * math.cos(a)) for a in np.linspace(math.pi / 2, .12, 9)]
    inner = [(r * .95, h - .006) for r, h in outer]
    m.lathe('laiton', [inner[0], (outer[0][0] - .003, -.212), (outer[0][0] + .003, -.209)] + outer + [(0, -.015)], x, y, z, n=32)
    m.lathe('lumiere', ([(0, -.024)] + inner[::-1]), x, y, z, n=32)
    m.ball('lumiere', x, y - .15, z, .062)
    m.lathe('laiton', [(.026, -.1), (.026, -.03)], x, y, z, n=12)


# ---------------------------------------------------------------- Chambre

@item
def king_bed(m):
    """La suite : lit de deux mètres, tête de lit capitonnée, chevets et lampes."""
    m.soft('noyer', 0, .06, .95, 2.96, 1.29, .055, .02)
    # Capiton en losanges : les plis courent d'un bouton à l'autre.
    wide, tall, low, cut, across, up = 2.02, .84, .47, 6, 5, 2
    nx, ny = int(across * cut), int(up * cut)
    points, faces = [], []
    for i in range(nx + 1):
        for j in range(ny + 1):
            u, v = i / cut, j / cut + .5
            puff = (abs(math.sin(math.pi * (u + v))) * abs(math.sin(math.pi * (u - v)))) ** .42
            border = min(1, min(i, nx - i, ny - j) / 1.5)
            points.append(((i / nx - .5) * wide, low + j / ny * tall, .9 - .055 * puff * border - .02 * (1 - border)))
    first = int(.5 * cut)
    for i in range(nx):
        for j in range(ny):
            a, b, c, d = (i * (ny + 1) + j, (i + 1) * (ny + 1) + j, (i + 1) * (ny + 1) + j + 1, i * (ny + 1) + j + 1)
            faces += [(a, c, b), (a, d, c)] if (i - j - first) % cut == 0 else [(a, d, b), (b, d, c)]
    m.keep('lin', points, faces, angle=60)
    m.tube('lin', [(-1.015, .4, .88), (-1.015, 1.24, .88), (-1.0, 1.285, .88), (-.95, 1.3, .88), (.95, 1.3, .88), (1.0, 1.285, .88), (1.015, 1.24, .88), (1.015, .4, .88)], .038, 8, angle=70)
    for i in range(across * 2 + 1):
        for j in range(int(up * 2) + 1):
            if (i + j + 1) % 2 == 0 and 0 < i < across * 2 and 0 < j < up * 2:
                m.ball('laiton', (i / 2 / across - .5) * wide, low + j / 2 / up * tall, .89, .016, detail=1, sz=.6)
    for x in (-.86, .86):
        for z in (-.8, .7):
            m.tube('noir', [(x, .02, z), (x, .12, z)], [.022, .03], 8)
    m.soft('noyer', 0, .1, -.04, 2.06, .17, 1.88, .035)
    m.soft('blanc', 0, .25, -.03, 1.98, .25, 1.8, .08, bottom=False)

    def drape(height, half_w, half_d, ripple=.014):
        def form(p):
            fall = min(1, max(0, .5 - p[1] / height)) ** 1.3
            x, z = p[0], p[2]
            fold = ripple * fall
            if abs(x) > half_w * .9:
                x += math.copysign(fold * (1 + math.sin(z * 23)), x)
            if z < -half_d * .9:
                z -= fold * (1 + math.sin(x * 21))
            return x, p[1] + (.006 * math.sin(p[0] * 6 + p[2] * 9) if p[1] > 0 else 0), z
        return form

    m.soft('nuit', 0, .27, -.41, 2.03, .265, 1.08, .06, cells=(11, 1, 6), form=drape(.265, 1.015, .54), bottom=False)
    # Le drap rabattu sur la couette.
    m.soft('blanc', 0, .36, .1, 2.05, .19, .27, .05, cells=(6, 1, 1), form=drape(.19, 1.025, 9, .008), bottom=False)
    m.soft('laiton', 0, .3, -.62, 2.075, .25, .36, .05, cells=(11, 1, 1), form=drape(.25, 1.037, 9, .014), bottom=False)
    for x in (-.5, .5):
        m.pillow('blanc', x, .378, .65, .86, .44, .2, turn(x=68))
        m.pillow('lin', x, .435, .44, .66, .34, .17, turn(x=58))
    m.pillow('nuit', 0, .475, .28, .52, .27, .15, turn(x=48))
    for x in (-1.26, 1.26):
        for low, high in ((.17, .325), (.335, .49)):
            m.soft('noyer', x, low, .506, .385, high - low, .03, .01, seg=1)
            m.ball('laiton', x, (low + high) / 2, .483, .015, detail=1)
        m.soft('noyer', x, .15, .71, .42, .355, .38, .02)
        m.lathe('laiton', smooth([(0, .5), (.075, .5), (.075, .52), (.014, .535), (.014, .7)], .008, 1), x, 0, .7, n=14)
        m.lathe('lumiere', smooth([(.128, .665), (.135, .67), (.088, .875), (.08, .88), (0, .88)], .006, 1), x, 0, .7, n=16)
        m.lathe('lumiere', [(0, .7), (.12, .68), (.13, .667)][::-1], x, 0, .7, n=16)


# ---------------------------------------------------------------- Bureau

@item
def gamer_set(m):
    """Set complet : trois écrans, tour vitrée, siège baquet et lumières."""
    m.soft('noir', 0, .7, .15, 1.94, .045, .62, .016)
    m.slab('neon', 0, .712, -.16, 1.86, .018, .012)
    # Piètement en K.
    for x in (-.8, .8):
        m.soft('graphite', x, 0, .15, .07, .035, .56, .014, seg=1)
        m.tube('graphite', [(x, .03, .36), (x, .71, .26)], .026, 8)
        m.tube('graphite', [(x, .03, -.06), (x, .4, .3)], .018, 8)
    m.slab('graphite', 0, .5, .32, 1.6, .1, .025)
    m.slab('violet', 0, .53, .306, 1.5, .02, .01)
    m.slab('graphite', 0, .744, -.01, .84, .006, .27)
    for x, angle, z in ((-.62, -26, .22), (0, 0, .31), (.62, 26, .22)):
        rot = turn(y=angle)

        def put(a, b, c, x=x, z=z, rot=rot):
            return rot @ np.array((a, 0, c)) + (x, b, z)

        m.soft('noir', x, .9, z, .63, .385, .03, .01, rot)
        m.slab('noir', *put(0, .98, .02), .3, .2, .04, rot, .015)
        m.tube('graphite', [put(0, .752, .07), put(0, 1.05, .06), put(0, 1.08, .03)], .016, 8)
        m.lathe('graphite', smooth([(.11, .742), (.11, .755), (.02, .765)], .006, 1), *(put(0, 0, .07) * (1, 0, 1)), n=14)

        def view(color, points, layer, x=x, z=z, rot=rot):
            m.plate(color, [(px, py - 1.0925) for px, py in points], -.0155 - layer * .001, at=(x, 1.0925, z), rot=rot)

        # Un jeu de course au soleil couchant, qui se suit d'un écran à l'autre.
        view('violet', [(-.303, .913), (.303, .913), (.303, 1.272), (-.303, 1.272)], 0)
        if x == 0:
            view('orange', [(.095 * math.cos(a), 1.09 + .095 * math.sin(a)) for a in np.linspace(0, math.pi, 13)], 1)
            for k in range(3):
                view('violet', [(-.1, 1.1 + k * .02), (.1, 1.1 + k * .02), (.1, 1.104 + k * .02 + .003), (-.1, 1.104 + k * .02 + .003)], 2)
        ridge = [(-.303, 1.12), (-.24, 1.17), (-.18, 1.11), (-.12, 1.145), (-.06, 1.085), (.05, 1.085), (.11, 1.15), (.19, 1.1), (.25, 1.18), (.303, 1.12)]
        view('noir', [(-.303, .913)] + ridge + [(.303, .913)], 3)
        view('neon', [(-.303, 1.078), (.303, 1.078), (.303, 1.084), (-.303, 1.084)], 4)
        for k in range(-3, 4):
            view('neon', [(k * .035 - .001, 1.08), (k * .12 - .004, .915), (k * .12 + .004, .915), (k * .035 + .001, 1.08)] if abs(k) < 3 else [(k * .035 - .001, 1.08), (k * .098 - .004, .915), (k * .098 + .004, .915), (k * .035 + .001, 1.08)], 4)
        for cy in (.94, .985, 1.02, 1.05):
            view('neon', [(-.3, cy), (.3, cy), (.3, cy + .003), (-.3, cy + .003)], 4)
        if x == 0:
            view('rose', [(-.06, .935), (.06, .935), (.066, .965), (.04, .972), (.028, .995), (-.028, .995), (-.04, .972), (-.066, .965)], 5)
        else:
            view('jaune', [(-.27, 1.225), (-.15, 1.225), (-.15, 1.245), (-.27, 1.245)], 5)
    # Clavier aux touches de couleur, souris.
    m.soft('noir', -.05, .75, -.02, .46, .02, .16, .008, seg=1)
    for row in range(3):
        for k, color in enumerate(('violet', 'rose', 'orange', 'jaune', 'neon')):
            m.slab(color, -.222 + k * .086, .769, .025 - row * .045, .08, .01, .039)
    m.soft('noir', .29, .75, -.02, .062, .034, .105, .016, cells=(1, 1, 2), crown=.006)
    m.slab('neon', .29, .776, -.055, .008, .012, .025, chamfer=.002)
    # La tour : façade ajourée, vitre et trois ventilateurs.
    m.soft('noir', .85, .745, .17, .2, .46, .44, .016)
    m.soft('graphite', .85, .77, -.054, .165, .41, .012, .005, seg=1)
    m.soft('verre', .7475, .785, .17, .006, .38, .37, .002, seg=1)
    for y in (.835, .975, 1.115):
        face = turn(x=-90)
        m.lathe('neon', [(.062, 0), (.062, .007), (.05, .007), (.05, 0)], .85, y, -.06, face, 20)
        m.lathe('noir', [(.05, .001), (0, .001)], .85, y, -.06, face, 16)
        m.lathe('graphite', [(.016, 0), (.014, .006), (0, .007)], .85, y, -.06, face, 10)
        for k in range(5):
            a = k * 2 * math.pi / 5
            p = [(.85 + r * math.cos(a + t), y + r * math.sin(a + t)) for r, t in ((.014, -.3), (.047, 0), (.045, .5), (.014, .4))]
            m.plate('graphite', p, -.0635)
    # Casque sur son pied.
    m.lathe('graphite', smooth([(.06, .744), (.06, .758), (.01, .764), (.01, 1.0)], .006, 1), -.88, 0, .02, n=14)
    band = [(-.88 + .085 * math.cos(a), .95 + .095 * math.sin(a), .02) for a in np.linspace(-.25, math.pi + .25, 13)]
    m.tube('violet', band, .012, 6)
    for side in (-1, 1):
        m.lathe('noir', smooth([(0, -.02), (.042, -.02), (.042, .02), (0, .02)], .012, 1), -.88 + side * .078, .915, .02, turn(z=90), 14)
        m.lathe('violet', [(.026, 0), (.022, .004), (0, .005)], -.88 + side * .098, .915, .02, turn(z=-90 * side), 12)
    # Le siège baquet, tourné vers les écrans.
    z = -.34
    for k in range(5):
        a = k * 2 * math.pi / 5 + math.pi / 2
        x, w = .25 * math.cos(a), .25 * math.sin(a)
        m.tube('graphite', [(0, .1, z), (x * .6, .085, z + w * .6), (x, .062, z + w)], [.03, .022, .017], 8)
        m.lathe('noir', [(0, -.018), (.026, -.018), (.031, -.01), (.031, .01), (.026, .018), (0, .018)], x, .031, z + w, turn(z=90, y=k * 40), 10)
    m.lathe('graphite', [(.036, .09), (.036, .2), (.022, .21), (.022, .4)], 0, 0, z, n=10)
    m.soft('noir', 0, .37, z, .46, .11, .46, .045, cells=(3, 1, 2), form=lambda p: (p[0], p[1] + (.045 * (abs(p[0]) / .23) ** 3 if p[1] > 0 else 0), p[2]))
    m.soft('neon', 0, .452, z + .02, .2, .02, .38, .009, seg=1, cells=(1, 1, 2))
    lean = turn(x=-9)

    def bucket(p):
        # Épaules larges, taille serrée, bords qui enveloppent.
        t = p[1] / .4
        width = 1 - .14 * math.exp(-((t + .35) / .3) ** 2) - .3 * max(0, t - .35) ** 1.2
        return p[0] * width, p[1], p[2] + .3 * abs(p[0]) ** 2 * 3.2

    m.soft('noir', 0, .48, z - .22, .5, .82, .09, .04, lean, cells=(4, 5, 1), form=bucket)
    for side in (-1, 1):
        rows = []
        for t in np.linspace(-.8, .72, 8):
            line = []
            for a in (.095, .135):
                q = bucket(np.array((a, t * .41, -.0455 - .005)))
                line.append(lean @ np.array((side * q[0], q[1], q[2])) + (0, .89, z - .22))
            rows.append(line if side < 0 else line[::-1])
        m.cloth('neon', rows, .003)
        for a, b in (((side * .235, .45, z + .02), (side * .29, .5, z + .02)), ((side * .29, .5, z + .02), (side * .29, .63, z + .02))):
            m.tube('graphite', [a, b], .015, 8)
        m.soft('noir', side * .29, .625, z + .03, .075, .035, .27, .015, cells=(1, 1, 1))
    m.soft('neon', 0, 1.13, z - .205, .24, .1, .07, .032, lean, cells=(2, 1, 1), crown=.008)
    m.soft('violet', 0, .62, z - .15, .28, .15, .07, .034, lean, seg=1)
    # Écusson au dos du dossier.
    at = lean @ np.array((0, .24, -.05)) + (0, .89, z - .22)
    m.lathe('violet', [(.05, 0), (.046, .006), (0, .007)], *at, lean @ turn(x=-90), 6)


# ---------------------------------------------------------------- Cuisine

@item
def smart_fridge(m):
    """Frigo américain : deux portes, deux tiroirs, écran et distributeur d'eau."""
    m.soft('graphite', 0, .05, .11, .955, 1.8, .68, .02)
    m.soft('noir', 0, 0, .12, .88, .07, .58, .008, seg=1)
    m.soft('noir', 0, .07, -.232, .93, 1.76, .02, .004, seg=1)
    front, thick = -.272, .075
    for x in (-.24, .24):
        m.soft('graphite', x, .7, front, .47, 1.14, thick, .022)
        m.soft('noir', x * 1.7, 1.838, -.2, .1, .032, .16, .01, seg=1)
    for low, high in ((.385, .69), (.07, .375)):
        m.soft('graphite', 0, low, front, .95, high - low, thick, .022)
    face = front - thick / 2

    def handle(a, b):
        a, b = np.array(a, float), np.array(b, float)
        way = (b - a) / np.linalg.norm(b - a)
        out = np.array((0, 0, -.0305))
        m.tube('laiton', [a, a + out * .7, a + out + way * .02, b + out - way * .02, b + out * .7, b], .012, 8)

    for x in (-.045, .045):
        handle((x, .82, face), (x, 1.56, face))
    for y in (.63, .315):
        handle((-.3, y, face), (.3, y, face))

    def panel(color, x, y, w, h, layer, r=.02, depth=.004):
        corners = [(x + sx * (w / 2 - r) + r * math.cos(a), y + sy * (h / 2 - r) + r * math.sin(a))
                   for sx, sy, start in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)) for a in (math.radians(start + k) for k in (0, 30, 60, 90))]
        m.plate(color, corners, face - layer * .0012)

    # L'écran : l'heure du marché, quatre applications rondes et une barre.
    m.soft('noir', .265, 1.13, face - .002, .3, .5, .012, .005, seg=1)
    panel('ciel', .265, 1.38, .272, .472, 7.2, .012)
    panel('blanc', .265, 1.55, .22, .07, 8, .012)
    panel('feuille', .19, 1.55, .035, .035, 9, .016)
    panel('orange', .29, 1.55, .11, .014, 9, .006)
    for k, color in enumerate(('blanc', 'jaune', 'feuille', 'orange')):
        panel(color, .21 + .11 * (k % 2), 1.45 - .1 * (k // 2), .078, .078, 8, .024)
    panel('orange', .21, 1.45, .034, .034, 9, .016)
    panel('blanc', .32, 1.45, .04, .012, 9, .005)
    panel('blanc', .21, 1.35, .014, .042, 9, .006)
    panel('jaune', .32, 1.35, .036, .036, 9, .017)
    panel('noir', .265, 1.2, .2, .035, 8, .016)
    # Le distributeur : une niche, son bec et sa grille.
    m.soft('noir', -.265, 1.04, face - .001, .2, .36, .014, .006, seg=1)
    panel('ecran', -.265, 1.19, .16, .25, 7.2, .016)
    panel('eau', -.265, 1.36, .1, .03, 7.2, .013)
    m.soft('laiton', -.265, 1.265, face - .012, .05, .04, .024, .008, seg=1)
    m.soft('laiton', -.265, 1.065, face - .012, .15, .014, .026, .005, seg=1)
    m.lathe('eau', [(0, 0), (.022, 0), (.027, .075), (.024, .075), (0, .06)], -.265, 1.079, face - .012, n=12)


# ---------------------------------------------------------------- Salle à manger

@item
def dining_table(m):
    """Huit places : plateau de marbre, deux pieds de laiton en sablier et des chaises coques."""
    m.soft('marbre', 0, .71, 0, 2.5, .06, .96, .022)
    rng = np.random.default_rng(11)
    for x, z, angle, long in ((-1.05, -.4, .9, .75), (-.35, .42, -.75, .8), (.25, -.42, .85, .9), (.75, .4, -.9, .6), (-.8, .1, .3, .35), (1.05, -.05, 1.2, .35)):
        path, way = [], angle
        for t in np.linspace(0, 1, 9):
            path.append((x, z))
            way += rng.uniform(-.32, .32)
            x, z = x + math.cos(way) * long / 8, z + math.sin(way) * long / 8
        path = [p for p in path if abs(p[0]) < 1.22 and abs(p[1]) < .45]
        left, right = [], []
        for k, p in enumerate(path):
            a, b = np.array(path[max(0, k - 1)]), np.array(path[min(len(path) - 1, k + 1)])
            side = np.array((-(b - a)[1], (b - a)[0])) / np.linalg.norm(b - a) * .006 * math.sin(math.pi * (k + .15) / (len(path) - .7))
            left.append((p[0] + side[0], .7712, p[1] + side[1]))
            right.append((p[0] - side[0], .7712, p[1] - side[1]))
        n = len(path)
        m.keep('veine', left + right, [(k, k + 1, n + k + 1, n + k) for k in range(n - 1)])
    for x in (-.68, .68):
        m.lathe('laiton', [(.27, 0), (.275, .015), (.25, .035), (.165, .06), (.115, .16), (.088, .3), (.088, .42), (.115, .56), (.18, .67), (.24, .71)], x, n=20)

    def chair(x, z, angle):
        rot = turn(y=angle)
        m.soft('nuit', x, .39, z, .47, .1, .45, .042, rot, seg=1, cells=(2, 1, 2), crown=.018, bottom=False)
        # Dossier en coque, qui entoure la taille.
        p = rot @ np.array((0, 0, .205))
        m.soft('nuit', x + p[0], .45, z + p[2], .47, .47, .07, .032, rot @ turn(x=8), seg=1, cells=(6, 2, 1), bottom=False,
               form=lambda q: (q[0] * (1 - .12 * max(0, q[1] / .235) ** 2), q[1] - .075 * (abs(q[0]) / .235) ** 3 * max(0, q[1] / .235), q[2] - 1.5 * q[0] ** 2))
        for a in (-.17, .17):
            for c in (-.16, .16):
                low, high = rot @ np.array((a * 1.17, 0, c * 1.17)) + (x, 0, z), rot @ np.array((a, 0, c)) + (x, .4, z)
                m.tube('laiton', [low, high], [.009, .016], 6)

    for x in (-.78, 0, .78):
        chair(x, .72, 0)
        chair(x, -.72, 180)
    chair(-1.26, 0, -90)
    chair(1.26, 0, 90)
    m.lathe('laiton', [(.07, .771), (.085, .788), (.15, .815), (.195, .853), (.188, .856), (.14, .823), (0, .8)], n=22)
    for k, color in enumerate(('orange', 'jaune', 'orange', 'jaune', 'orange')):
        m.ball(color, .09 * math.cos(k * 1.257), .855, .09 * math.sin(k * 1.257), .054)
    m.ball('orange', 0, .885, 0, .054)
    for a in (.4, 2.4):
        c, s = math.cos(a), math.sin(a)
        m.blade('feuille', (0, .92, 0), (.05 * c + .028 * s, .945, .05 * s - .028 * c), (.12 * c, .925, .12 * s), (.05 * c - .028 * s, .945, .05 * s + .028 * c))
    for x in (-.78, 0, .78):
        for side in (-1, 1):
            m.lathe('blanc', [(.07, .771), (.133, .784), (.135, .789), (.09, .78), (0, .779)], x, 0, side * .3, n=14)
            m.lathe('verre', [(.022, .772), (.032, .87), (.029, .87), (.02, .78)], x + .2 * side, 0, side * .2, n=8)


# ---------------------------------------------------------------- Bain

@item
def island_bath(m):
    """Baignoire îlot : une coque aux bouts relevés, sa mousse, sa tablette et son mitigeur sur pied."""
    sx = 1.9

    def shell(p):
        # Les deux bouts remontent, comme une barque.
        lift = .035 * max(0, abs(p[0]) / .85 - .45) ** 1.5 * max(0, p[1] / .6) ** 3 * 2.2
        return p[0], p[1] + lift, p[2]

    outside = [(0, 0), (.3, 0), (.312, .012), (.335, .1), (.375, .3), (.425, .5), (.447, .572), (.457, .588), (.46, .6), (.455, .611), (.443, .615), (.43, .61), (.42, .596), (.405, .53), (.38, .42)]
    m.lathe('blanc', outside, n=40, sx=sx, form=shell, angle=60)
    m.lathe('eau', [(.396, .47), (.2, .473), (0, .474)], n=40, sx=sx)
    rng = np.random.default_rng(5)
    for k in range(19):
        a, r = k * 2.4, .055 * math.sqrt(k)
        size = rng.uniform(.045, .075)
        m.ball('mousse', .43 + r * 1.15 * math.cos(a), .475 + .02 * (k < 6), r * .95 * math.sin(a), size * (1.25 if k < 6 else 1), .75)
    for x, z, r in ((-.45, .16, .04), (-.38, .2, .028), (-.52, -.12, .035)):
        m.ball('mousse', x, .476, z, r, .6)
    # Tablette de bain, à lattes, avec sa bougie et sa serviette roulée.
    for x in (.02, .075, .13):
        m.soft('noyer', x - .1, .616, 0, .046, .018, .94, .007, seg=1)
    for z in (-.33, .33):
        m.soft('noyer', -.025, .605, z, .16, .014, .03, .004, seg=1)
    m.lathe('lumiere', smooth([(0, .634), (.034, .634), (.034, .715), (.028, .715), (.02, .706), (0, .706)], .006, 1), -.025, 0, -.2, n=16)
    for z in (.1, .165):
        m.lathe('blanc', smooth([(0, -.075), (.034, -.075), (.034, .075), (0, .075)], .012, 2), -.025, .667, z, turn(z=90), 14)
    m.lathe('blanc', smooth([(0, -.075), (.034, -.075), (.034, .075), (0, .075)], .012, 2), -.025, .72, .1325, turn(z=90), 14)
    # Mitigeur sur pied, col de cygne et douchette.
    x, z = -.74, .415
    m.lathe('laiton', smooth([(0, 0), (.055, 0), (.055, .02), (.02, .03), (.017, .74)], .008), x, 0, z, n=16)
    neck = [(x, .72, z)] + [(x + .075 * (1 - math.cos(t)), .84 + .064 * math.sin(t), z - .13 * (1 - math.cos(t))) for t in np.linspace(0, math.pi, 10)] + [(x + .15, .8, z - .26)]
    m.tube('laiton', neck, .016, 10)
    m.tube('laiton', [(x - .055, .7, z), (x + .055, .7, z)], .021, 10)
    for side in (-1, 1):
        m.lathe('laiton', smooth([(0, 0), (.026, 0), (.026, .02), (0, .02)], .006, 1), x + side * .055, .7, z, turn(z=-90 * side), 12)
    m.tube('laiton', [(x - .02, .62, z - .02), (x - .02, .76, z - .05), (x - .02, .8, z - .07)], [.011, .013, .022], 8)


# ---------------------------------------------------------------- Déco

@item
def elephant_statue(m):
    """Éléphant sculpté d'un seul bloc, sur son socle de bois."""
    m.soft('noyer', 0, 0, 0, .86, .04, .5, .014)
    m.soft('noyer', 0, .035, 0, .8, .225, .44, .02)
    m.soft('noyer', 0, .25, 0, .84, .05, .48, .02)
    m.soft('laiton', 0, .115, -.225, .24, .08, .014, .006)
    c, before = 'graphite', len(m.parts)
    m.ball(c, -.09, .74, 0, .2, sx=1.3, sy=1.02, sz=.92, detail=3)
    m.ball(c, -.22, .74, 0, .17, sy=1.05, detail=3)
    m.ball(c, .08, .76, 0, .165, detail=3)
    m.ball(c, .235, .845, 0, .13, sy=1.05, sz=.95, detail=3)
    m.ball(c, .22, .905, 0, .085, sz=1.15, detail=3)
    for x, z, lean in ((-.24, .095, -.01), (-.24, -.095, .02), (.1, .09, .02), (.1, -.09, -.01)):
        m.tube(c, [(x + lean, .292, z), (x + lean, .33, z), (x + lean * .5, .45, z), (x, .66, z * .85)], [.074, .066, .062, .085], 14)
    # La trompe descend puis se relève.
    trunk = [(.3, .85, 0), (.37, .79, 0), (.415, .7, 0), (.43, .6, 0), (.445, .51, 0), (.49, .455, 0), (.545, .47, 0), (.565, .53, 0)]
    m.tube(c, trunk, [.085, .07, .056, .048, .042, .037, .033, .032], 14)
    for side in (-1, 1):
        ear = turn(y=side * 32, x=side * -8)
        m.ball(c, .135, .84, side * .165, .15, sx=.86, sy=1.12, sz=.17, detail=3, rot=ear)
        m.ball(c, .125, .74, side * .165, .1, sx=.8, sy=1.1, sz=.2, detail=3, rot=ear)
        m.tube(c, [(.28, .78, side * .06), (.345, .735, side * .085)], [.04, .033], 12)
    m.tube(c, [(-.385, .82, 0), (-.415, .74, 0), (-.405, .6, 0)], [.02, .014, .012], 10)
    m.ball(c, -.402, .575, 0, .025, sy=1.5)
    m.fuse(c, len(m.parts) - before, .011, 3600)
    for side in (-1, 1):
        tusk = [(.33 + .17 * t, .742 - .135 * math.sin(2.1 * t) * .55 + .045 * t ** 3, side * (.08 + .035 * math.sin(2.4 * t))) for t in np.linspace(0, 1, 8)]
        m.tube('blanc', tusk, [.022, .0215, .02, .018, .0155, .0125, .009, .004], 10)
        m.ball('laiton', .325, .872, side * .0915, .0125, sx=.8)


@item
def big_plant(m):
    """Palmier d'intérieur : trois stipes et leurs palmes aux folioles arquées."""
    m.lathe('blanc', smooth([(0, 0), (.185, 0), (.215, .06), (.28, .45), (.29, .5), (.255, .5), (.24, .43)], .022), n=28)
    m.lathe('laiton', [(.2, .035), (.2125, .036), (.2145, .042), (.2325, .13), (.2315, .136), (.215, .137)], n=28)
    m.lathe('terre', [(.25, .45), (.12, .468), (0, .472)], n=16)
    rng = np.random.default_rng(3)
    crowns = []
    for k in range(3):
        a = k * 2.1 + .3
        foot, head = (.05 * math.cos(a), .45, .05 * math.sin(a)), (.11 * math.cos(a), .9 + .13 * k, .11 * math.sin(a))
        path = [np.array(foot) + (np.array(head) - foot) * t + np.array((math.cos(a), 0, math.sin(a))) * .02 * math.sin(math.pi * t) for t in np.linspace(0, 1, 7)]
        m.tube('terre', path, [.03, .023, .026, .021, .024, .019, .014], 7)
        crowns.append(np.array(head))
    for k in range(17):
        root = crowns[k % 3]
        angle, long = k * 2.4 + .5, .47 + .035 * (k % 3) + rng.uniform(-.03, .03)
        out, side = np.array((math.cos(angle), 0, math.sin(angle))), np.array((-math.sin(angle), 0, math.cos(angle)))
        lift = .5 + .22 * rng.uniform(0, 1) if k % 4 else .82
        reach = long * (1 if k % 4 else .62)

        def rib(t):
            return root + out * reach * (t ** .9) + np.array((0, lift * t - .58 * t * t, 0))

        color = 'plante' if k % 2 else 'feuille'
        m.tube('plante', [rib(t) for t in np.linspace(0, 1, 6)], [.009, .008, .007, .006, .005, .003], 3)
        for t in np.linspace(.26, 1, 7):
            base, ahead = rib(t), rib(t) - rib(t - .08)
            ahead /= np.linalg.norm(ahead)
            size = .23 * math.sin(math.pi * min(.9, .25 + t * .62)) + .04
            for s in ((-1, 1) if t < .99 else (0,)):
                way = ahead * (.8 if s else 1) + side * s * .85
                way /= np.linalg.norm(way)
                wide = np.cross((0, 1, 0), way)
                wide *= .037 / np.linalg.norm(wide)
                belly = base + way * size * .48 + (0, .004 - size * .1, 0)
                m.blade(color, base + (0, .003, 0), belly + wide, base + way * size - np.array((0, size * .32, 0)), belly - wide)


if __name__ == '__main__':
    for name in [n for n in sys.argv[1:] if n != '-v'] or ALL:
        workshop = Workshop()
        ALL[name](workshop)
        workshop.save(name)
