"""Écrit la silhouette (« nom_silhouette.glb ») de chaque véhicule : une seule pièce, un seul appel de dessin.

Au Plateau, elle remplace le véhicule de loin et fait son ombre à toutes les distances (Shapes.cs, Shaders/Silhouette.shader).
À relancer avec le Python de Blender quand un véhicule change. Couleur des sommets : la matière ; première coordonnée
de texture : 1 = carrosserie à repeindre ; seconde : 1 = vitre. Un véhicule à image (gbaka, woro-woro) garde ses coordonnées.
"""
import glob
import io
import json
import os
import struct
import sys

import bpy
import numpy as np
from PIL import Image

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SimsBabi', 'Resources', 'Modeles')
SKINNED = ('gbaka', 'gbaka_b', 'woro_bande', 'woro_beige', 'woro_orange')
TRIANGLES = 800
WHEEL_SIDES = 10
TYPES = {5126: ('<f4', 4), 5123: ('<u2', 2), 5125: ('<u4', 4), 5121: ('u1', 1)}
WIDTH = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}


def linear(c):
    c = np.asarray(c, float)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def read(path):
    """Tous les triangles, avec la couleur, la sorte (carrosserie, vitre) et les coordonnées de texture de chaque coin."""
    data = open(path, 'rb').read()
    length = struct.unpack('<I', data[12:16])[0]
    model, binary = json.loads(data[20:20 + length]), data[28 + length:]

    def rows(index):
        a = model['accessors'][index]
        v = model['bufferViews'][a['bufferView']]
        kind, size = TYPES[a['componentType']]
        n = WIDTH[a['type']]
        return np.frombuffer(binary, kind, a['count'] * n, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, n)

    images = []
    for image in model.get('images', []):
        v = model['bufferViews'][image['bufferView']]
        images.append(np.asarray(Image.open(io.BytesIO(binary[v.get('byteOffset', 0):][:v['byteLength']])).convert('RGB')) / 255.)
    corners, colors, kinds, skins, wheels = [], [], [], [], []

    def visit(index, offset):
        node = model['nodes'][index]
        assert 'rotation' not in node and 'scale' not in node and 'matrix' not in node, path
        offset = offset + np.array(node.get('translation', (0, 0, 0)))
        if node['name'].startswith('roue_') and 'mesh' in node:
            spots = np.concatenate([rows(part['attributes']['POSITION']) for part in model['meshes'][node['mesh']]['primitives']]) + offset
            wheels.append((spots.min(0), spots.max(0)))
            return
        for part in model['meshes'][node['mesh']]['primitives'] if 'mesh' in node else []:
            face = rows(part['indices']).reshape(-1, 3).astype(int)
            material = model['materials'][part['material']]
            look = material.get('pbrMetallicRoughness', {})
            uv = rows(part['attributes']['TEXCOORD_0'])[face] if 'TEXCOORD_0' in part['attributes'] else np.zeros(face.shape + (2,))
            color = np.tile(look.get('baseColorFactor', (1, 1, 1, 1))[:3], (len(face), 1)).astype(float)
            if 'baseColorTexture' in look:
                picture = images[model['textures'][look['baseColorTexture']['index']]['source']]
                spot = uv.mean(1) % 1
                color = color * linear(picture[(spot[:, 1] * picture.shape[0]).astype(int), (spot[:, 0] * picture.shape[1]).astype(int)])
            painted = material['name'].startswith('Peinture')
            corners.append(rows(part['attributes']['POSITION'])[face] + offset)
            colors.append(np.ones_like(color) if painted else color)
            kinds.append(np.tile((float(painted), float(material['name'].startswith('Verre'))), (len(face), 1)))
            skins.append(uv)
        for child in node.get('children', []):
            visit(child, offset)

    for root in model['scenes'][model.get('scene', 0)]['nodes']:
        visit(root, np.zeros(3))
    return [np.concatenate(x) for x in (corners, colors, kinds, skins)], wheels


def round_wheels(wheels):
    """Une roue réduite se déchire : on la redessine, un pneu et une jante plate de chaque côté."""
    place, normal, look = [], [], []
    for low, high in wheels:
        middle, radius = (low + high) / 2, (high[1] - low[1]) / 2
        turn = np.arange(WHEEL_SIDES + 1) * 2 * np.pi / WHEEL_SIDES
        ring = np.stack((np.zeros_like(turn), np.cos(turn), np.sin(turn)), 1)
        for i in range(WHEEL_SIDES):
            a, b = ring[i], ring[i + 1]

            def face(points, normals, tone):
                place.append(points)
                normal.append(normals)
                look.append([[*tone, 0, 0]] * 3)
            left, right = np.array((low[0], *middle[1:])), np.array((high[0], *middle[1:]))
            tyre, rim = (.012, .012, .014), (.3, .31, .33)
            face([left + a * radius, left + b * radius, right + b * radius], [a, b, b], tyre)
            face([left + a * radius, right + b * radius, right + a * radius], [a, b, a], tyre)
            for side, x in ((left, -1.), (right, 1.)):
                out = np.array((x, 0, 0))
                for near, far, tone in ((0., .62, rim), (.62, 1., tyre)):
                    ps = [side + a * near * radius, side + a * far * radius, side + b * far * radius, side + b * near * radius]
                    if x > 0:
                        ps = [ps[k] for k in (0, 3, 2, 1)]
                    face([ps[0], ps[1], ps[2]] if near or x < 0 else [ps[0], ps[2], ps[3]], [out] * 3, tone)
                    if near:
                        face([ps[0], ps[2], ps[3]], [out] * 3, tone)
    place, normal = np.array(place), np.array(normal)
    # Le sens des faces suit leur normale.
    flip = (np.cross(place[:, 1] - place[:, 0], place[:, 2] - place[:, 0]) * normal[:, 0]).sum(1) < 0
    place[flip], normal[flip] = place[flip][:, ::-1], normal[flip][:, ::-1]
    return place, normal, np.array(look), np.zeros(place.shape[:2] + (2,))


def shrink(corners, colors, kinds, skins):
    """Soude, puis réduit le nombre de triangles ; chaque face garde sa matière."""
    looks, look = np.unique(np.concatenate((colors, kinds), 1).round(4), axis=0, return_inverse=True)
    # Deux matières ne se soudent pas : leur limite reste un bord, que la réduction respecte.
    keyed = np.concatenate(((corners.reshape(-1, 3) * 2000).round().astype(int), np.repeat(look.reshape(-1), 3)[:, None]), 1)
    spots, index = np.unique(keyed, axis=0, return_inverse=True)
    spots, faces = spots[:, :3], index.reshape(-1, 3)
    good = (faces[:, 0] != faces[:, 1]) & (faces[:, 1] != faces[:, 2]) & (faces[:, 0] != faces[:, 2])
    faces, look, skins = faces[good], look.reshape(-1)[good], skins[good]
    mesh = bpy.data.meshes.new('silhouette')
    mesh.from_pydata((spots / 2000.).tolist(), [], faces.tolist())
    mesh.polygons.foreach_set('material_index', look.astype(np.int32))
    for _ in looks:
        mesh.materials.append(bpy.data.materials.new('m'))
    layer = mesh.uv_layers.new(name='uv')
    layer.data.foreach_set('uv', skins.reshape(-1).astype(np.float32))
    item = bpy.data.objects.new('silhouette', mesh)
    bpy.context.collection.objects.link(item)
    bpy.context.view_layer.objects.active = item
    change = item.modifiers.new('moins', 'DECIMATE')
    change.ratio = min(1., TRIANGLES / len(faces))
    change.use_collapse_triangulate = True
    result = item.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    result.calc_loop_triangles()
    place = np.array([v.co[:] for v in result.vertices])
    faces = np.array([t.vertices[:] for t in result.loop_triangles])
    look = np.array([t.material_index for t in result.loop_triangles])
    uv = np.array([[result.uv_layers[0].data[k].uv[:] for k in t.loops] for t in result.loop_triangles])
    bpy.data.objects.remove(item)
    # Le dessous ne se voit jamais.
    sides = np.cross(place[faces[:, 1]] - place[faces[:, 0]], place[faces[:, 2]] - place[faces[:, 0]])
    area = np.linalg.norm(sides, axis=1)
    flat = sides / np.maximum(area, 1e-9)[:, None]
    seen = (area > 1e-7) & ~((flat[:, 1] < -.8) & (place[faces][:, :, 1].max(1) < .45))
    faces, look, uv, flat, sides = faces[seen], look[seen], uv[seen], flat[seen], sides[seen]
    # Lisse sur la carrosserie, net sur les arêtes : on ne mélange que les faces à moins de 40 degrés.
    around = [[] for _ in place]
    for i, face in enumerate(faces):
        for v in face:
            around[v].append(i)
    normal = np.zeros(faces.shape + (3,))
    for i, face in enumerate(faces):
        for k, v in enumerate(face):
            near = [j for j in around[v] if flat[i] @ flat[j] > .766]
            total = sides[near].sum(0)
            normal[i, k] = total / max(np.linalg.norm(total), 1e-9)
    return place[faces], normal, np.repeat(looks[look][:, None], 3, 1), uv


def write(path, place, normal, look, uv, isSkinned):
    if isSkinned:
        table = np.concatenate((place, normal, uv), 2)
    else:
        table = np.concatenate((place, normal, look[..., 3:4], 1 - look[..., 4:5], look[..., :3]), 2)
    table, index = np.unique(table.reshape(-1, table.shape[2]).astype('<f4').round(4), axis=0, return_inverse=True)
    out, views, accessors = bytearray(), [], []

    def add(array, kind, component, target, **more):
        nonlocal out
        out += b'\0' * (-len(out) % 4)
        raw = array.tobytes()
        views.append({'buffer': 0, 'byteOffset': len(out), 'byteLength': len(raw), 'target': target})
        out += raw
        accessors.append({'bufferView': len(views) - 1, 'componentType': component, 'count': len(array), 'type': kind, **more})
        return len(accessors) - 1

    spots = table[:, :3].copy()
    attributes = {'POSITION': add(spots, 'VEC3', 5126, 34962, min=spots.min(0).tolist(), max=spots.max(0).tolist()), 'NORMAL': add(table[:, 3:6].copy(), 'VEC3', 5126, 34962),
                  'TEXCOORD_0': add(table[:, 6:8].copy(), 'VEC2', 5126, 34962)}
    if not isSkinned:
        tint = (np.concatenate((table[:, 8:11], np.ones((len(table), 1))), 1) * 255).round().clip(0, 255).astype('u1')
        attributes['COLOR_0'] = add(tint, 'VEC4', 5121, 34962, normalized=True)
    indices = add(index.reshape(-1).astype('<u2'), 'SCALAR', 5123, 34963)
    out += b'\0' * (-len(out) % 4)
    name = os.path.basename(path)[:-4]
    model = {'asset': {'version': '2.0', 'generator': 'silhouettes.py'}, 'scene': 0, 'scenes': [{'nodes': [0]}], 'nodes': [{'name': name, 'mesh': 0}],
             'materials': [{'name': 'Silhouette'}], 'meshes': [{'name': name, 'primitives': [{'attributes': attributes, 'indices': indices, 'material': 0}]}],
             'accessors': accessors, 'bufferViews': views, 'buffers': [{'byteLength': len(out)}]}
    text = json.dumps(model, separators=(',', ':')).encode()
    text += b' ' * (-len(text) % 4)
    with open(path, 'wb') as file:
        file.write(b'glTF' + struct.pack('<II', 2, 28 + len(text) + len(out)) + struct.pack('<I', len(text)) + b'JSON' + text + struct.pack('<I', len(out)) + b'BIN\0' + out)


names = sys.argv[1:] or sorted(os.path.basename(p)[:-10] for p in glob.glob(os.path.join(FOLDER, '*_moyen.glb'))) + list(SKINNED)
for name in names:
    parts, wheels = read(os.path.join(FOLDER, name + '_loin.glb'))
    result = shrink(*parts)
    if wheels:
        result = [np.concatenate(pair) for pair in zip(result, round_wheels(wheels))]
    write(os.path.join(FOLDER, name + '_silhouette.glb'), *result, name in SKINNED)
    print(f'{name} : {len(parts[0])} -> {len(result[0])}')
