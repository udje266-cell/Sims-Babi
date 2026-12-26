"""Outils de carrosserie : une peau lisse d'un seul tenant, que l'on découpe ensuite le long de vraies lignes
(portes, vitres, phares). Repère d'Unity : y vers le haut, l'avant du véhicule vers -z, conducteur en +x."""
import math

import bpy
import numpy as np


def rounded(points, steps=3):
    """Arrondit les angles d'un contour."""
    p = np.array(points, float)
    for _ in range(steps):
        q = np.roll(p, -1, 0)
        p = np.stack([p * .8 + q * .2, p * .2 + q * .8], 1).reshape(-1, 2)
    return p


def inside(contour, u, v):
    """Distance signée à un contour fermé, négative à l'intérieur."""
    a, b, p = contour, np.roll(contour, -1, 0), np.stack([u, v], 1)
    ab, ap = b - a, p[:, None] - a[None]
    t = np.clip((ap * ab).sum(2) / np.maximum((ab ** 2).sum(1), 1e-12), 0, 1)
    distance = np.sqrt(((ap - t[..., None] * ab) ** 2).sum(2)).min(1)
    cross = (a[:, 1] > v[:, None]) != (b[:, 1] > v[:, None])
    with np.errstate(divide='ignore', invalid='ignore'):
        x = a[:, 0] + (v[:, None] - a[:, 1]) * ab[:, 0] / ab[:, 1]
    return np.where((cross & (u[:, None] < x)).sum(1) % 2 == 1, -distance, distance)


class Skin:
    """Triangles, normales lisses et étiquette de zone par triangle."""

    def __init__(self, v, n, t, tag=None):
        self.v, self.n, self.t = np.asarray(v, float), np.asarray(n, float), np.asarray(t, int).reshape(-1, 3)
        self.tag = np.full(len(self.t), 'corps', object) if tag is None else np.asarray(tag, object)
        self.fixed = np.zeros(len(self.v), bool)
        self.weld = None  # aux plis francs : le premier des sommets superposés

    def cut(self, field, name=None, only=None):
        """Coupe la peau là où field(x, y, z) s'annule ; étiquette `name` les triangles où il est négatif."""
        f = field(*self.v.T)
        f[np.abs(f) < 8e-4] = 0
        # Un sommet libre tout proche de la ligne glisse dessus : pas d'éclats de triangles.
        faces = self.t if only is None else self.t[np.isin(self.tag, only)]
        edges = np.unique(np.sort(np.concatenate([faces[:, [0, 1]], faces[:, [1, 2]], faces[:, [2, 0]]]), 1), axis=0)
        for a, b in edges[f[edges[:, 0]] * f[edges[:, 1]] < 0]:
            if f[a] * f[b] >= 0:
                continue
            k = f[a] / (f[a] - f[b])
            for one, two, share in ((a, b, k), (b, a, 1 - k)):
                if share < .13 and not self.fixed[one] and self.v[one][0] > 1e-6:
                    self.v[one] = self.v[one] + (self.v[two] - self.v[one]) * share
                    normal = self.n[one] + (self.n[two] - self.n[one]) * share
                    self.n[one], f[one] = normal / np.linalg.norm(normal), 0
                    break
        v, n, t, tag, made = list(self.v), list(self.n), [], [], {}

        def middle(a, b):
            key = (min(a, b), max(a, b))
            if key not in made:
                a, b = key
                k = f[a] / (f[a] - f[b])
                m = v[a] + (v[b] - v[a]) * k
                made[key] = len(v)
                v.append(m)
                normal = n[a] + (n[b] - n[a]) * k
                n.append(normal / np.linalg.norm(normal))
            return made[key]

        for face, label in zip(self.t, self.tag):
            s = np.sign(f[face])
            if (only and label not in only) or not (s.min() < 0 < s.max()):
                t.append(tuple(face))
                tag.append(label)
                continue
            loop, sides = [], []
            for i in range(3):
                a, b = face[i], face[(i + 1) % 3]
                loop.append((a, s[i]))
                if s[i] * s[(i + 1) % 3] < 0:
                    loop.append((middle(a, b), 0))
            for sign in (-1, 1):
                part = [p for p, q in loop if q * sign >= 0]
                if len(part) == 4 and np.linalg.norm(v[part[0]] - v[part[2]]) > np.linalg.norm(v[part[1]] - v[part[3]]):
                    part = part[1:] + part[:1]
                for i in range(1, len(part) - 1):
                    t.append((part[0], part[i], part[i + 1]))
                    tag.append(label)
        used = np.zeros(len(v), bool)
        used[:len(f)] = self.fixed | (f == 0)
        used[len(f):] = True
        self.fixed = used
        self.v, self.n, self.t, self.tag = np.array(v), np.array(n), np.array(t), np.array(tag, object)
        if name:
            hit = field(*self.v[self.t].mean(1).T) < 0
            if only:
                hit &= np.isin(self.tag, only)
            self.tag[hit] = name

    def band(self, line, half, name, only=None):
        """Zone étroite de part et d'autre d'une ligne : deux coupes, sinon les petits triangles la manquent."""
        self.cut(lambda *p: line(*p) - half, name + '?', only)
        self.cut(lambda *p: -line(*p) - half, name, [name + '?'])
        self.tag[self.tag == name + '?'] = 'corps'

    def at(self, x, y, ahead):
        """Profondeur z de la peau en face du point (x, y), à l'avant (ahead) ou à l'arrière."""
        near = (self.v[:, 2] < 0) == ahead
        d = np.hypot(self.v[:, 0] - x, self.v[:, 1] - y) + 9 * ~near
        k = np.argsort(d)[:4]
        w = 1 / (d[k] + 1e-4)
        return (self.v[k, 2] * w).sum() / w.sum()

    def take(self, *names):
        """Copie des zones nommées, avec leurs seuls sommets."""
        faces = self.t[np.isin(self.tag, names)]
        used, index = np.unique(faces, return_inverse=True)
        piece = Skin(self.v[used], self.n[used], index.reshape(-1, 3))
        return piece if self.weld is None else welded(piece)

    def drop(self, *names):
        keep = ~np.isin(self.tag, names)
        self.t, self.tag = self.t[keep], self.tag[keep]

    def moved(self, by):
        return Skin(self.v + by, self.n, self.t)

    def sunk(self, depth):
        return Skin(self.v - self.n * depth, self.n, self.t)

    def turned(self):
        return Skin(self.v, -self.n, self.t[:, ::-1])

    def rim(self, other):
        """Bande qui relie le bord de cette pièce au même bord d'une copie déplacée."""
        edges = {}
        for tri in self.t:
            a, b, c = tri if self.weld is None else self.weld[tri]
            for e in ((a, b), (b, c), (c, a)):
                edges[e] = edges.get(e, 0) + 1
        center, v, n, t = self.v.mean(0), [], [], []
        for a, b in edges:
            if (b, a) in edges or min(abs(self.v[a][0]), 1) + min(abs(self.v[b][0]), 1) < 1e-5:
                continue
            quad = [self.v[a], self.v[b], other.v[b], other.v[a]]
            normal = np.cross(quad[1] - quad[0], quad[2] - quad[0])
            size = np.linalg.norm(normal)
            if size < 1e-12:
                continue
            normal /= size
            k = len(v)
            v += quad
            n += [normal] * 4
            t += [(k, k + 1, k + 2), (k, k + 2, k + 3)]
        return Skin(v, n, t) if v else None


def welded(s):
    """Repère les sommets superposés d'un pli franc, pour que `rim` ne le prenne pas pour un bord."""
    first = {}
    s.weld = np.array([first.setdefault(tuple(p), i) for i, p in enumerate(np.round(s.v, 6).tolist())])
    return s


def mirrored(s):
    return Skin(s.v * (-1, 1, 1), s.n * (-1, 1, 1), s.t[:, ::-1])


def joined(*parts):
    v, n, t, base = [], [], [], 0
    for p in parts:
        if p is not None and len(p.t):
            v.append(p.v)
            n.append(p.n)
            t.append(p.t + base)
            base += len(p.v)
    return Skin(np.concatenate(v), np.concatenate(n), np.concatenate(t))


def smooth(vertices, faces, creases=(), level=2):
    """Surface de subdivision d'une cage. creases : {(a, b): force}."""
    data = bpy.data.meshes.new('cage')
    data.from_pydata([tuple(p) for p in vertices], [], faces)
    if creases:
        crease = data.attributes.new('crease_edge', 'FLOAT', 'EDGE')
        for edge in data.edges:
            crease.data[edge.index].value = creases.get(tuple(sorted(edge.vertices)), 0)
    item = bpy.data.objects.new('cage', data)
    bpy.context.scene.collection.objects.link(item)
    modifier = item.modifiers.new('lisse', 'SUBSURF')
    modifier.levels = level
    out = item.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    out.calc_loop_triangles()
    v = np.array([p.co[:] for p in out.vertices])
    t = np.array([p.vertices[:] for p in out.loop_triangles])
    made = Skin(v, normals(v, t), t)
    folds = out.attributes.get('crease_edge')
    made.sharp = {tuple(sorted(e.vertices)) for e, c in zip(out.edges, folds.data) if c.value > .75} if folds else set()
    bpy.data.objects.remove(item)
    return made


def normals(v, t):
    face = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    n = np.zeros_like(v)
    for k in range(3):
        np.add.at(n, t[:, k], face)
    return n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]


def flat(s):
    """Facettes nettes : chaque triangle garde sa propre normale."""
    v = s.v[s.t].reshape(-1, 3)
    n = np.repeat(np.cross(v[1::3] - v[::3], v[2::3] - v[::3]), 3, 0)
    return Skin(v, n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None], np.arange(len(v)).reshape(-1, 3))


COARSE = False  # vrai pour les versions allégées de luxe : des boîtes à douze triangles


def cushion(center, size, tilt=0., level=2, soft=.72, crown=0., shape=None):
    """Boîte aux arêtes rondes. tilt en degrés autour de l'axe x ; soft : part plate de chaque face ; level -1 à 1."""
    half = np.array(size) / 2
    radius = np.minimum(half * .999, min(half.max() * (1 - soft) * 1.6, sorted(half)[1] * .9))
    # Rien ne sert d'arrondir finement ce qui tient dans une main.
    level = min(level, 1 if half.max() > .16 else 0 if sorted(half)[1] > .017 else -1) if not COARSE else -1
    cuts = {-1: (.5,), 0: (0, 1), 1: (0, .5, 1)}[level]
    steps = [(-1, c) for c in cuts[::-1]] + [(1, c) for c in cuts]
    v, n, t = [], [], []
    count = len(steps)
    for axis in range(3):
        b, c = (axis + 1) % 3, (axis + 2) % 3
        for way in (-1, 1):
            start = len(v)
            for s1, r1 in steps:
                for s2, r2 in steps:
                    d = np.zeros(3)
                    d[axis], d[b], d[c] = way, s1 * math.tan(r1 * math.pi / 4), s2 * math.tan(r2 * math.pi / 4)
                    d /= np.linalg.norm(d)
                    core = np.zeros(3)
                    core[axis], core[b], core[c] = way, s1, s2
                    q = core * (half - radius) + d * radius
                    if crown and axis == 1 and way > 0:
                        q[1] += crown * (r1 == 0) * (r2 == 0)
                    normal = d / radius
                    v.append(q)
                    n.append(normal / np.linalg.norm(normal))
            for i in range(count - 1):
                for k in range(count - 1):
                    a = start + i * count + k
                    q = (a, a + count, a + count + 1, a + 1)
                    q = q if way > 0 else q[::-1]
                    t += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
    v, n = np.array(v), np.array(n)
    if shape:
        v = shape(v)
    c, d = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
    turn = np.array([[1, 0, 0], [0, c, -d], [0, d, c]])
    return Skin(v @ turn.T + np.array(center), n @ turn.T, t)


def lathe(outline, sides, center=(0, 0, 0), sharp=False):
    """Révolution autour de l'axe x. outline : (x, rayon)."""
    v, faces, count = [], [], len(outline)
    for i in range(sides):
        a = 2 * math.pi * i / sides
        v += [(x, r * math.cos(a), r * math.sin(a)) for x, r in outline]
    for i in range(sides):
        for k in range(count - 1):
            a, b = i * count + k, (i + 1) % sides * count + k
            faces += [(a, b, b + 1), (a, b + 1, a + 1)]
    v, t = np.array(v), np.array(faces)
    t = t[np.linalg.norm(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), axis=1) > 1e-9]
    s = Skin(v, normals(v, t), t)
    s = flat(s) if sharp else s
    return s.moved(np.array(center))


def tube(path, radius, sides=8, closed=False):
    """Tube le long d'un chemin."""
    p, v, t = np.array(path, float), [], []
    count = len(p)
    for i in range(count):
        ahead = p[(i + 1) % count if closed else min(i + 1, count - 1)] - p[i - 1 if closed or i else 0]
        ahead /= np.linalg.norm(ahead)
        up = np.array([1., 0, 0]) if abs(ahead[0]) < .8 else np.array([0, 1., 0])
        a = np.cross(ahead, up)
        a /= np.linalg.norm(a)
        b = np.cross(ahead, a)
        for k in range(sides):
            w = 2 * math.pi * k / sides
            v.append(p[i] + (a * math.cos(w) + b * math.sin(w)) * radius)
    for i in range(count if closed else count - 1):
        for k in range(sides):
            a, b, c, d = i * sides + k, i * sides + (k + 1) % sides, (i + 1) % count * sides + (k + 1) % sides, (i + 1) % count * sides + k
            t += [(a, b, c), (a, c, d)]
    v, t = np.array(v), np.array(t)
    n = normals(v, t)
    if ((v - p.repeat(sides, 0)) * n).sum() < 0:
        n, t = -n, t[:, ::-1]
    return Skin(v, n, t)
