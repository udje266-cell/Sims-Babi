"""Peint sur la tôle des gbakas ce qui y est posé en relief : bandes, poignées, feux.

Les versions allégées (« _loin », « _silhouette ») perdent ces pièces minces, et la tôle ne montrait plus que leur trace grise.
À relancer avec le Python de Blender après `construire.py gbaka` ; le refaire deux fois ne change rien.
"""
import json
import os
import struct

import numpy as np
import bpy  # noqa: F401  (rend mathutils disponible)
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SimsBabi', 'Resources')
TYPES = {5126: '<f4', 5123: '<u2', 5125: '<u4'}
WIDTH = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}
# Une pièce plus haute que cela n'est pas une bande : rétroviseur, galerie.
HEIGHT = .07


def triangles(path):
    data = open(path, 'rb').read()
    length = struct.unpack('<I', data[12:16])[0]
    model, binary = json.loads(data[20:20 + length]), data[28 + length:]

    def rows(index):
        a = model['accessors'][index]
        v = model['bufferViews'][a['bufferView']]
        n = WIDTH[a['type']]
        return np.frombuffer(binary, TYPES[a['componentType']], a['count'] * n, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, n)
    part = model['meshes'][0]['primitives'][0]
    faces = rows(part['indices']).reshape(-1, 3)
    return rows(part['attributes']['POSITION'])[faces].astype(float), rows(part['attributes']['TEXCOORD_0'])[faces].astype(float)


for name in ('gbaka', 'gbaka_b'):
    place, uv = triangles(os.path.join(ROOT, 'Modeles', name + '.glb'))
    picture = os.path.join(ROOT, 'Textures', 'Modeles', name + '.jpg')
    before = np.asarray(Image.open(picture).convert('RGB'))
    after, size = before.copy(), before.shape[0]
    side = np.cross(place[:, 1] - place[:, 0], place[:, 2] - place[:, 0])
    area = np.linalg.norm(side, axis=1) / 2
    tree = BVHTree.FromPolygons(place.reshape(-1, 3).tolist(), np.arange(len(place) * 3).reshape(-1, 3).tolist())
    painted = 0

    def weights(a, b, c, p):
        whole = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        w = ((b[0] - p[..., 0]) * (c[1] - p[..., 1]) - (c[0] - p[..., 0]) * (b[1] - p[..., 1])) / whole
        v = ((c[0] - p[..., 0]) * (a[1] - p[..., 1]) - (a[0] - p[..., 0]) * (c[1] - p[..., 1])) / whole
        return np.stack((w, v, 1 - w - v), -1)

    for i in np.flatnonzero(area > .004):
        spots = uv[i] * size
        low, high = np.floor(spots.min(0)).astype(int), np.ceil(spots.max(0)).astype(int)
        y, x = np.mgrid[low[1]:high[1], low[0]:high[0]]
        w = weights(*spots, np.stack((x + .5, y + .5), -1))
        inside = (w > -1e-6).all(-1)
        out = Vector(side[i]).normalized()
        for px, py, share in zip(x[inside], y[inside], w[inside]):
            point = Vector(share @ place[i])
            _, _, hit, far = tree.ray_cast(point + out * HEIGHT, -out, HEIGHT - .004)
            if hit is None or side[hit] @ np.array(out) <= 0:
                continue
            a, b, c = place[hit]
            axis = int(np.argmax(np.abs(side[hit])))
            keep = [k for k in range(3) if k != axis]
            landed = np.array(point + out * (HEIGHT - far))
            at = weights(a[keep], b[keep], c[keep], landed[keep]) @ uv[hit] * size
            after[py % size, px % size] = before[int(at[1]) % size, int(at[0]) % size]
            painted += 1
    Image.fromarray(after).save(picture, quality=92)
    print(name, painted, 'points repeints')
