"""Le nécessaire des bâtiments d'entreprise : travées, balcons, toits, halls, terrasses, modelés un par un et assemblés par le jeu.

    python kit.py [début de nom ...]

Chaque patron compose son bâtiment avec ces pièces (Core/Online/PremisesPlans.cs) : ses murs et sa couleur s'y posent
à la place des rôles « Main », « Trim » et « Accent ». Tout sort dans un seul fichier, Resources/Kit/batiments.bytes :
positions, normales, rôle et ombre de chaque point. L'ombre (creux des fenêtres, dessous des balcons) est calculée ici.
"""
import glob
import math
import os
import random
import struct
import sys
import time

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import atelier

PATH = os.path.join(atelier.ROOT, 'Assets/SimsBabi/Resources/Kit/batiments.bytes')
# nom : couleur, puis verre, métal, éclairé la nuit (0 à 1). Les premiers rôles prennent les couleurs du patron.
ROLES = {
    'Main': ('FFFFFF', 0, 0, 0), 'Deep': ('D0D0D0', 0, 0, 0), 'Pale': ('FFFFFF', 0, 0, 0), 'Trim': ('FFFFFF', 0, 0, 0),
    'Accent': ('1F4FB8', 0, 0, 0), 'AccentDeep': ('163A88', 0, 0, 0), 'AccentPale': ('8FA7DB', 0, 0, 0), 'Glass': ('54788A', 1, 0, 0),
    'Curtain': ('E9DFCB', 0, 0, 0), 'White': ('F3F1EC', 0, 0, 0), 'Wood': ('7A4B28', 0, 0, 0), 'WoodDeep': ('54321B', 0, 0, 0), 'LightWood': ('B98A55', 0, 0, 0),
    'Dark': ('33373D', 0, .5, 0), 'Steel': ('9CA2A8', 0, .7, 0), 'Gold': ('D9B45A', 0, .8, 0), 'Bulb': ('FFE9B0', 0, 0, 1), 'Spandrel': ('3A5260', .45, 0, 0), 'Guard': ('A9C9D2', .4, 0, 0),
    'Leaf': ('3E7B3A', 0, 0, 0), 'LeafLight': ('6A9F3F', 0, 0, 0), 'LeafDeep': ('2C5E30', 0, 0, 0), 'Flower': ('D65A7A', 0, 0, 0), 'FlowerSun': ('E8B23A', 0, 0, 0), 'Soil': ('4A3526', 0, 0, 0),
    'Clay': ('B4552F', 0, 0, 0), 'ClayDeep': ('8A3E23', 0, 0, 0), 'Stone': ('B4B1AA', 0, 0, 0), 'StoneDeep': ('8D8A84', 0, 0, 0), 'Thatch': ('C2A05E', 0, 0, 0), 'ThatchDeep': ('9A7B42', 0, 0, 0),
    'Water': ('4FB6CE', .5, 0, 0), 'Carpet': ('A3262B', 0, 0, 0), 'Solar': ('243A63', .6, 0, 0), 'Bread': ('D39A45', 0, 0, 0), 'BreadDeep': ('A86F2A', 0, 0, 0), 'Orange': ('E0862B', 0, 0, 0),
    'Green': ('5C9C3A', 0, 0, 0), 'Red': ('C23A2E', 0, 0, 0), 'Yellow': ('E2C13B', 0, 0, 0), 'Pink': ('F0C7C9', 0, 0, 0), 'Berry': ('B8406E', 0, 0, 0), 'Mint': ('A9D6C1', 0, 0, 0), 'Blue': ('1F4FB8', 0, 0, 0), 'Teal': ('2E8C84', 0, 0, 0), 'Rubber': ('1E1F22', 0, 0, 0),
    'Led': ('7FE3FF', 0, 0, 1), 'LedPink': ('FF7DBB', 0, 0, 1), 'LedGreen': ('84F29A', 0, 0, 1), 'LedRed': ('FF4B3E', 0, 0, 1), 'Screen': ('12304C', .5, 0, .25),
}
INDEX = {name: i for i, name in enumerate(ROLES)}
MODULES = []
BAY, STOREY, GROUND, THICK = 2.6, 3.1, 4., .22


def module(name, width, height, depth=1., **options):
    """Déclare une pièce : sa taille de référence, que le jeu étire pour tomber juste."""
    def note(draw):
        MODULES.append((name, (width, height, depth), options, draw))
        return draw
    return note


class Kit(atelier.Model):
    def __init__(self, name):
        super().__init__(name)
        self.dice = random.Random(name)

    def material(self, paint):
        if paint not in self.materials:
            if paint not in INDEX:
                raise KeyError(f'{self.name} : rôle inconnu {paint}')
            self.materials[paint] = bpy.data.materials.new(paint)
        return self.materials[paint]

    # ------------------------------------------------------------ Formes de façade

    def quad(self, paint, corners, normal):
        """Une face seule, tournée du côté voulu."""
        c = [Vector(p) for p in corners]
        if (c[1] - c[0]).cross(c[2] - c[0]).dot(Vector(normal)) > 0:
            c.reverse()
        self.mesh(paint, [tuple(p) for p in c], [tuple(range(len(c)))], recalc=False)

    def wall(self, paint, w, h, holes=(), thick=THICK, reveal=None, x=0., y=0., z=0., light=False):
        """Un pan de mur percé. Les découpes serrées autour des trous donnent une ombre nette ; light s'en passe, pour les hauts étages."""
        edge = 0. if light else .14
        xs, ys = {-w / 2, w / 2}, {0., h}
        for l, r, b, t in holes:
            xs |= {l, r, max(-w / 2, l - edge), min(w / 2, r + edge)}
            ys |= {b, t, max(0., b - edge), min(h, t + edge)}
        xs, ys = sorted(xs), sorted(ys)
        for values in (xs, ys):
            for i in reversed(range(len(values) - 1)):
                if values[i + 1] - values[i] < .03:
                    fixed = {v for hole in holes for v in hole} | {-w / 2, w / 2, 0., h}
                    del values[i if values[i] not in fixed else i + 1]
        points = [(x + a, y + b, z) for b in ys for a in xs]
        n, faces = len(xs), []
        for j in range(len(ys) - 1):
            for i in range(n - 1):
                cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
                if not any(l < cx < r and b < cy < t for l, r, b, t in holes):
                    faces.append((j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i))
        self.mesh(paint, points, faces, recalc=False)
        for l, r, b, t in holes:
            l, r, b, t = l + x, r + x, b + y, t + y
            inside = reveal or paint
            self.quad(inside, [(l, b, z), (l, t, z), (l, t, z + thick), (l, b, z + thick)], (1, 0, 0))
            self.quad(inside, [(r, b, z), (r, t, z), (r, t, z + thick), (r, b, z + thick)], (-1, 0, 0))
            self.quad(inside, [(l, t, z), (r, t, z), (r, t, z + thick), (l, t, z + thick)], (0, -1, 0))
            self.quad(inside, [(l, b, z), (r, b, z), (r, b, z + thick), (l, b, z + thick)], (0, 1, 0))

    def glass(self, x, y, w, h, z, paint='Glass'):
        self.quad(paint, [(x - w / 2, y, z), (x + w / 2, y, z), (x + w / 2, y + h, z), (x - w / 2, y + h, z)], (0, 0, -1))

    def pane(self, x, y, w, h, z=.13, frame='Trim', cols=2, rows=1, bar=.07, curtain=True, glass='Glass'):
        """Une fenêtre : vitre, dormant, petits bois et rideaux tirés sur les côtés."""
        self.glass(x, y, w, h, z + .05, glass)
        for side in (-1, 1):
            self.block(frame, x + side * (w - bar) / 2, y, z, bar, h, .1)
        self.block(frame, x, y, z, w - 2 * bar, bar, .1)
        self.block(frame, x, y + h - bar, z, w - 2 * bar, bar, .1)
        for i in range(1, cols):
            self.block(frame, x - w / 2 + w * i / cols, y + bar, z + .005, bar * .7, h - 2 * bar, .08)
        for i in range(1, rows):
            self.block(frame, x, y + h * i / rows, z + .01, w - 2 * bar, bar * .55, .06)
        if curtain:
            folds = 3
            for side in (-1, 1):
                for k in range(folds):
                    self.block('Curtain', x + side * (w / 2 - bar - .045 - k * .085), y + bar, z + .035 - (k % 2) * .012, .08, h - 2 * bar, .02)

    def slip(self, paint, x, y, w, h, z):
        """Une bande plate, vue de face seulement."""
        self.glass(x, y, w, h, z, paint)

    def light_pane(self, x, y, w, h, z=.07, frame='Trim', cols=2, rows=1, bar=.08):
        """Une fenêtre de haut étage : la même de loin, six fois plus légère."""
        self.glass(x, y, w, h, z + .05)
        for side in (-1, 1):
            self.slip(frame, x + side * (w - bar) / 2, y, bar, h, z)
        for at in (y, y + h - bar):
            self.slip(frame, x, at, w - 2 * bar, bar, z)
        for i in range(1, cols):
            self.slip(frame, x - w / 2 + w * i / cols, y + bar, bar * .7, h - 2 * bar, z + .005)
        for i in range(1, rows):
            self.slip(frame, x, y + h * i / rows, w - 2 * bar, bar * .6, z + .01)

    def band(self, paint, y, high, out=.1, x=0., w=None):
        """Un bandeau de façade : sa face, son dessus et son dessous."""
        w = w or BAY
        l, r = x - w / 2, x + w / 2
        self.slip(paint, x, y, w, high, -out)
        self.quad(paint, [(l, y, 0), (r, y, 0), (r, y, -out), (l, y, -out)], (0, -1, 0))
        self.quad(paint, [(l, y + high, 0), (r, y + high, 0), (r, y + high, -out), (l, y + high, -out)], (0, 1, 0))

    def surround(self, paint, x, y, w, h, wide=.14, out=.06, bevel=.015, bottom=True):
        """Le cadre en relief autour d'une baie."""
        for side in (-1, 1):
            self.block(paint, x + side * (w + wide) / 2, y, -out / 2 + .01, wide, h, out + .02, bevel)
        self.block(paint, x, y + h, -out / 2, w + 2 * wide, wide, out + .04, bevel)
        if bottom:
            self.block(paint, x, y - .1, -.07, w + 2 * wide + .08, .1, .2, .02)

    def ring(self, paint, x, y, z, radius, wide=.022, deep=.025, sides=12):
        """Un anneau vu de face."""
        points, faces = [], []
        for r, d in ((radius, -deep / 2), (radius, deep / 2), (radius - wide, deep / 2), (radius - wide, -deep / 2)):
            for i in range(sides):
                a = 2 * math.pi * i / sides
                points.append((x + math.cos(a) * r, y + math.sin(a) * r, z + d))
        for k in range(4):
            for i in range(sides):
                j, n = (i + 1) % sides, (k + 1) % 4
                faces.append((k * sides + i, k * sides + j, n * sides + j, n * sides + i))
        self.mesh(paint, points, faces)

    def arc(self, paint, x, y, radius, rise, wide, z0, z1, steps=8, gap=0., taper=0.):
        """Un arc de claveaux au-dessus d'une baie, de rayon et de flèche donnés."""
        def at(part, out):
            a = math.pi * (1 - part)
            return x + math.cos(a) * (radius + out), y + math.sin(a) * (rise + out)
        for i in range(steps):
            a, b = (i + gap) / steps, (i + 1 - gap) / steps
            self.front(paint, [at(a, 0), at(a, wide), at(b, wide), at(b, 0)], z0, z1)

    def spandrels(self, paint, x, y, radius, rise, top, thick=THICK, steps=6):
        """Ce qui reste du mur entre un trou carré et l'arc inscrit dedans."""
        for side in (-1, 1):
            curve = [(x + side * radius * math.cos(math.pi / 2 * i / steps), y + rise * math.sin(math.pi / 2 * i / steps)) for i in range(steps + 1)]
            for i in range(steps):
                (ax, ay), (bx, by) = curve[i], curve[i + 1]
                self.quad(paint, [(ax, ay, 0), (bx, by, 0), (bx, top, 0), (ax, top, 0)], (0, 0, -1))
                self.quad(paint, [(ax, ay, 0), (bx, by, 0), (bx, by, thick), (ax, ay, thick)], (-side * (by - ay + .001), -abs(bx - ax), 0))

    def fanlight(self, frame, x, y, radius, rise, z=.13, rays=5, steps=12):
        """La vitre en demi-lune et ses rayons."""
        rim = [(x + radius * math.cos(math.pi * i / steps), y + rise * math.sin(math.pi * i / steps), z + .05) for i in range(steps + 1)]
        self.quad('Glass', rim, (0, 0, -1))
        self.arc(frame, x, y, radius - .06, rise - .06, .06, z - .04, z + .04, steps)
        for i in range(1, rays):
            a = math.pi * i / rays
            self.beam(frame, (x + math.cos(a) * radius * .25, y + math.sin(a) * rise * .25, z + .01), (x + math.cos(a) * (radius - .03), y + math.sin(a) * (rise - .03), z + .01), .03, .05)
        self.arc(frame, x, y, radius * .22, rise * .22, .04, z - .02, z + .04, 5)

    def slats(self, paint, x, y, z, w, h, count, deep=.05, tilt=35):
        for i in range(count):
            self.box(paint, (x, y + h * (i + .5) / count, z), (w, h / count * .75, .014), turn=(0, tilt, 0))

    def louver(self, paint, x, y, w, h, z=-.05, count=9):
        """Un volet persienné ouvert contre le mur."""
        for side in (-1, 1):
            self.block(paint, x + side * (w / 2 - .03), y, z, .06, h, .05)
        for at in (0, h / 2 - .03, h - .06):
            self.block(paint, x, y + at, z, w - .12, .06, .05)
        self.slats(paint, x, y + .06, z, w - .12, h / 2 - .09, count // 2)
        self.slats(paint, x, y + h / 2 + .03, z, w - .12, h / 2 - .09, count // 2)
        self.quad(paint, [(x - w / 2, y, z + .02), (x + w / 2, y, z + .02), (x + w / 2, y + h, z + .02), (x - w / 2, y + h, z + .02)], (0, 0, -1))

    def corrugated(self, paint, x0, x1, y0, y1, pitch=.26, deep=.045, z=0.):
        """De la tôle nervurée de conteneur."""
        n = max(1, round((x1 - x0) / pitch))
        step = (x1 - x0) / n
        profile = []
        for i in range(n):
            a = x0 + i * step
            profile += [(a, z), (a + step * .32, z), (a + step * .5, z - deep), (a + step * .82, z - deep)]
        profile.append((x1, z))
        points = [(x, y, d) for y in (y0, y1) for x, d in profile]
        k = len(profile)
        self.mesh(paint, points, [(i, i + 1, k + i + 1, k + i) for i in range(k - 1)], recalc=False)

    def bush(self, x, y, z, size, paint='Leaf', detail=1, squash=.8):
        self.blob(paint, tuple(self.frame @ Vector((x, y, z))), size, squash, .34, self.dice.random() * 9, detail)

    def leaves(self, x, y, z, count, length, droop=.5, paint='Leaf', width=.1, lift=.5, turn=0., segments=3):
        """Une touffe de palmes : de vraies feuilles pliées, qui retombent."""
        for i in range(count):
            a = 2 * math.pi * (i + .5 * (i % 2)) / count + turn
            points, faces = [], []
            for k in range(segments + 1):
                t = k / segments
                out, high = length * t, length * (lift * t * 1.6 - droop * t * t * 1.9)
                half = width * math.sin(math.pi * min(1, .18 + t * .82)) + .004
                cx, cz = x + math.cos(a) * out, z + math.sin(a) * out
                points += [(cx - math.sin(a) * half, y + high - half * .35, cz + math.cos(a) * half), (cx, y + high, cz), (cx + math.sin(a) * half, y + high - half * .35, cz - math.cos(a) * half)]
            for k in range(segments):
                for s in (0, 1):
                    faces.append((k * 3 + s, k * 3 + s + 1, k * 3 + s + 4, k * 3 + s + 3))
            # Vues des deux côtés.
            self.mesh(paint, points, faces, recalc=False)
            self.mesh(paint, points, [f[::-1] for f in faces], recalc=False)

    def vine(self, x, y, z, drop, paint='LeafLight'):
        """Une plante qui retombe d'un bac."""
        for i in range(max(2, int(drop / .13))):
            self.box(paint if i % 3 else 'Leaf', (x + self.dice.uniform(-.04, .04), y - i * .13, z - self.dice.uniform(0, .05)), (.11, .12, .05), turn=(self.dice.uniform(-40, 40), 20, self.dice.uniform(-40, 40)))

    def planter(self, x, y, z, w, paint='Trim', high=.26, deep=.3, flowers=True):
        self.block(paint, x, y, z, w, high, deep, .02)
        self.block('Soil', x, y + high - .03, z, w - .06, .04, deep - .06)
        n = max(2, int(w / .3))
        for i in range(n):
            at = x - w / 2 + w * (i + .5) / n
            self.bush(at, y + high + .08, z, .17 + .05 * self.dice.random(), 'Leaf' if i % 2 else 'LeafLight')
            if flowers and i % 2 == 0:
                for k in range(2):
                    self.box('Flower' if i % 4 else 'FlowerSun', (at + self.dice.uniform(-.1, .1), y + high + .2, z + self.dice.uniform(-.14, 0)), (.07, .07, .07), turn=(45, 30, 20))

    def lamp(self, x, y, z=-.1, paint='Dark'):
        """Une applique."""
        self.block(paint, x, y + .05, z / 2, .05, .05, abs(z))
        self.lathe(paint, (x, y + .1, z), [(.02, .14), (.09, .06), (.09, .03)], 8)
        self.lathe('Bulb', (x, y - .06, z), [(.05, 0), (.07, .1), (.06, .19)], 8)

    # ------------------------------------------------------------ Sortie

    def pack(self, size, ground=False, smooth=32, shade=1., back=True):
        """Réunit la pièce, calcule ses ombres et rend ses points, en coordonnées du jeu."""
        bpy.ops.object.select_all(action='DESELECT')
        for part in self.parts:
            part.select_set(True)
        bpy.context.view_layer.objects.active = self.parts[0]
        if len(self.parts) > 1:
            bpy.ops.object.join()
        body = bpy.context.object
        bm = bmesh.new()
        bm.from_mesh(body.data)
        if ground:  # Ce qui touche le sol ne se voit jamais.
            bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < -.9 and max(v.co.z for v in f.verts) < .02], context='FACES')
        bmesh.ops.triangulate(bm, faces=bm.faces)
        bm.to_mesh(body.data)
        bm.free()
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth))
        mesh = body.data
        count = len(mesh.polygons)
        places = np.zeros(len(mesh.vertices) * 3, np.float32)
        mesh.vertices.foreach_get('co', places)
        places = places.reshape(-1, 3)
        corners = np.zeros(count * 3, np.int32)
        mesh.loops.foreach_get('vertex_index', corners)
        normals = np.zeros(count * 9, np.float32)
        mesh.corner_normals.foreach_get('vector', normals)
        normals = normals.reshape(-1, 3)
        paints = np.zeros(count, np.int32)
        mesh.polygons.foreach_get('material_index', paints)
        roles = [INDEX[m.name.split('.')[0]] for m in mesh.materials]

        # Le mur derrière et le sol dessous comptent dans l'ombre, sans faire partie de la pièce.
        soup, faces = [tuple(p) for p in places], [tuple(t) for t in corners.reshape(-1, 3)]
        far = 30.
        if ground:
            k = len(soup)
            soup += [(-far, -far, -.005), (far, -far, -.005), (far, far, -.005), (-far, far, -.005)]
            faces += [(k, k + 1, k + 2), (k, k + 2, k + 3)]
        tree = BVHTree.FromPolygons(soup, faces)
        rays = []
        for i in range(40):
            u, v = (i + .5) / 40, i * .618034 % 1
            r = math.sqrt(u)
            rays.append((r * math.cos(2 * math.pi * v), r * math.sin(2 * math.pi * v), math.sqrt(1 - u)))
        reach, known, order, points, triangles = 1.1, {}, {}, [], []
        centers = places[corners].reshape(-1, 3, 3).mean(1)
        for face in range(count):
            corner = []
            for k in (0, 2, 1):  # Le jeu compte dans l'autre sens.
                loop = face * 3 + k
                place, normal = places[corners[loop]], normals[loop]
                n = Vector(normal).normalized()
                # Un peu vers le milieu de la face : un coin enfoui dans un mur serait noir à tort.
                inner = Vector(place) + (Vector(centers[face]) - Vector(place)) * .06 + n * .006
                mark = (tuple(np.round(inner, 2)), tuple(np.round(normal, 1)))
                if mark not in known:
                    side = n.orthogonal().normalized()
                    up = n.cross(side)
                    dark = 0.
                    for a, b, c in rays:
                        hit = tree.ray_cast(inner, side * a + up * b + n * c, reach)
                        if hit[0] is not None:
                            dark += 1 - (hit[3] / reach) ** .7
                    known[mark] = max(.3, 1 - shade * .95 * dark / len(rays))
                role = roles[paints[face]]
                spot = (int(round(-place[0] * 1000)), int(round(place[2] * 1000)), int(round(-place[1] * 1000)),
                        int(round(-n.x * 127)), int(round(n.z * 127)), int(round(-n.y * 127)), role, int(round(known[mark] * 31)) * 8 + 7)
                if spot not in order:
                    order[spot] = len(points)
                    points.append(spot)
                corner.append(order[spot])
            triangles.append(corner)
        return points, triangles


def write(results):
    data = bytearray(b'KIT1')
    data += struct.pack('<H', len(ROLES))
    for color, glass, metal, lit in ROLES.values():
        data += bytes.fromhex(color) + bytes(int(255 * v) for v in (glass, metal, lit))
    data += struct.pack('<H', len(results))
    for name, size, points, triangles in results:
        assert len(points) < 65536, name
        data += bytes([len(name)]) + name.encode('ascii') + struct.pack('<3fHI', *size, len(points), len(triangles))
        array = np.array(points, np.int32)
        assert abs(array[:, :3]).max() < 32767, name
        data += array[:, :3].astype('<i2').tobytes() + array[:, 3:6].astype('i1').tobytes() + array[:, 6].astype('u1').tobytes() + array[:, 7].astype('u1').tobytes()
        data += np.array(triangles, '<u2').tobytes()
    os.makedirs(os.path.dirname(PATH), exist_ok=True)
    open(PATH, 'wb').write(data)
    print(f'KIT {len(results)} pièces, {sum(len(r[3]) for r in results)} triangles, {len(data) // 1024} Ko', flush=True)


def main(wanted):
    import kit_facades, kit_toits, kit_objets, kit_numerique  # noqa : ils remplissent MODULES
    results, failed = [], 0
    for name, size, options, draw in MODULES:
        if wanted and not any(name.startswith(w) for w in wanted):
            continue
        start = time.time()
        try:
            m = Kit(name)
            draw(m)
            points, triangles = m.pack(size, **options)
            results.append((name, size, points, triangles))
            print(f'PIECE {name} : {len(triangles)} triangles, {len(points)} points, {time.time() - start:.1f} s', flush=True)
        except Exception as error:  # noqa : on veut toutes les erreurs d'un coup
            import traceback
            failed += 1
            print(f'ERREUR {name} : {error!r} {traceback.format_exc().splitlines()[-3].strip()}', flush=True)
    write(results)
    return failed


if __name__ == '__main__':
    import kit
    # En sortie, bpy peut planter à la fermeture : on part sans ménage.
    code = kit.main(sys.argv[1:])
    sys.stdout.flush()
    os._exit(1 if code else 0)
