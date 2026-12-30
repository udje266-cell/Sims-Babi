"""Images des matières des façades (Resources/Textures/Matieres) : rouge = verre, vert = métal, bleu = ce qui s'éclaire la nuit.

    python matieres.py nom ...

Ni la forme ni la texture d'un modèle ne changent : on refait son dessin en mémoire pour connaître la matière de
chaque face, et on la reporte sur le .glb déjà en place, face par face, à l'endroit qu'elle occupe dans sa texture.
"""
import importlib
import json
import os
import struct
import sys

import bpy
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from PIL import Image, ImageDraw, ImageFilter

import atelier

FOLDER = os.path.join(atelier.ROOT, 'Assets/SimsBabi/Resources/Textures/Matieres')
SIZE, FINE = 1024, 2
METAL = {'Chrome': 1., 'Rim': 1., 'Tin': .55, 'Rust': .2, 'Grey': .25, 'DarkGrey': .6, 'Anthracite': .7, 'Cladding': .5, 'Slate': .4, 'Bronze': .5, 'Copper': .8, 'RoseShine': .6}
# Un trou noir est une baie en retrait, un panneau noir une allège vitrée : ils brillent, mais moins qu'une vitre.
PARTLY = {'Void': .4, 'Black': .45}
LIT = {'Lamp', 'Bulb', 'RedLamp'}
faces = {}


def finish(paint):
    letters = paint.startswith(atelier.LETTERS)
    paint = paint.removeprefix(atelier.LETTERS).split('.')[0]
    glass = 255 if paint in atelier.PANES else 0 if letters else int(255 * PARTLY.get(paint, 0))
    return glass, 0 if glass or letters else int(255 * METAL.get(paint, 0)), 255 if letters or paint in LIT else 0


def note(self, keep_blend=False):
    """À la place de Model.save : retient les coins et la matière de chaque triangle."""
    found = []
    for part in self.parts:
        bm = bmesh.new()
        bm.from_mesh(part.data)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        paints = [m.name for m in part.data.materials]
        for f in bm.faces:
            found.append(([part.matrix_world @ v.co for v in f.verts], f.normal.copy(), paints[f.material_index]))
        bm.free()
    faces[self.name] = found


def read(name):
    data = open(os.path.join(atelier.OUTPUT, name + '.glb'), 'rb').read()
    length = struct.unpack('<I', data[12:16])[0]
    model, binary = json.loads(data[20:20 + length]), data[28 + length:]
    primitive = model['meshes'][0]['primitives'][0]

    def rows(index):
        a = model['accessors'][index]
        v = model['bufferViews'][a['bufferView']]
        kind, size = {5126: ('<f4', 4), 5123: ('<u2', 2), 5125: ('<u4', 4)}[a['componentType']]
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
        return np.frombuffer(binary, kind, a['count'] * width, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, width)

    return rows(primitive['attributes']['POSITION']), rows(primitive['attributes']['TEXCOORD_0']), rows(primitive['indices']).reshape(-1, 3)


def paint(name):
    position, uv, triangles = read(name)
    drawn = faces[name]
    tree = BVHTree.FromPolygons([p for corners, _, _ in drawn for p in corners], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(len(drawn))])
    image = Image.new('RGB', (SIZE * FINE, SIZE * FINE))
    pen, far = ImageDraw.Draw(image), 0
    filled = Image.new('L', image.size)
    pen_filled = ImageDraw.Draw(filled)
    for t in triangles:
        a, b, c = (np.array((p[0], -p[2], p[1])) for p in position[t])
        middle, normal = (a + b + c) / 3, np.cross(b - a, c - a)
        normal = normal / (np.linalg.norm(normal) or 1)
        # Deux pièces peuvent avoir une face au même endroit : la bonne regarde du même côté.
        near = tree.find_nearest_range(Vector(middle), .03) or [tree.find_nearest(Vector(middle))]
        _, _, best, gap = min(near, key=lambda n: n[3] + .02 * (1 - float(np.dot(drawn[n[2]][1], normal))))
        far += gap > .01
        color = finish(drawn[best][2])
        corners = [(float(u) * SIZE * FINE, float(v) * SIZE * FINE) for u, v in uv[t]]
        if color[2] and max(v for _, v in corners) < atelier.SWATCH * SIZE * FINE:
            # Les lettres visent toutes le milieu d'une pastille : on la remplit, sinon elle disparaît de loin.
            left = int(corners[0][0] / (atelier.SWATCH * SIZE * FINE)) * atelier.SWATCH * SIZE * FINE
            corners = [(left + x * atelier.SWATCH * SIZE * FINE, y * atelier.SWATCH * SIZE * FINE) for x, y in ((0, 0), (.98, 0), (.98, .78), (0, .78))]
        pen.polygon(corners, fill=color, outline=color)
        pen_filled.polygon(corners, fill=255, outline=255)
    # On déborde un peu autour des pièces : sinon le vide entre elles ronge leurs bords.
    grown = image
    for _ in range(3):
        grown = grown.filter(ImageFilter.MaxFilter(5))
    grown.paste(image, mask=filled)
    os.makedirs(FOLDER, exist_ok=True)
    grown.resize((SIZE, SIZE), Image.LANCZOS).save(os.path.join(FOLDER, name + '.png'), optimize=True)
    share = np.asarray(image)[np.asarray(filled) > 0].mean(0) / 255
    if os.environ.get('DETAIL'):
        from collections import Counter
        print(Counter(d[2].split('.')[0] for d in drawn).most_common(16))
    print(f'MATIERE {name} : {len(triangles)} triangles, {far} hors du dessin, verre {share[0]:.0%}, métal {share[1]:.0%}, éclairé {share[2]:.1%}', flush=True)


atelier.Model.save = note
MODELS = {}
for module in ('batiments', 'justice', 'reperes', 'quartiers', 'centres', 'nature', 'commerces', 'villas', 'marche', 'mobilier', 'logis', 'supermarches', 'boutiques', 'travail'):
    MODELS.update(importlib.import_module(module).MODELS)
for name in sys.argv[1:]:
    MODELS[name]()
    paint(name)
