"""Écrit une version allégée (« nom_loin.glb ») des modèles faits dans Blender, affichée de loin.

Un modèle est un assemblage de pièces séparées : on garde les grandes, on retire celles qui ne se
distinguent plus à trente mètres. Même texture que l'original. À lancer après Outils/blender/construire.py.
"""
import glob
import json
import os
import struct

import numpy as np

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SimsBabi', 'Resources', 'Modeles')
SKINS = os.path.join(FOLDER, '..', 'Textures', 'Modeles')
MIN_TRIANGLES = 700
LIT = {'galaxie_yop.glb'}
TYPES = {5126: ('<f4', 4), 5123: ('<u2', 2), 5125: ('<u4', 4)}
WIDTH = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}


def components(faces, count):
    """Pièces reliées, par propagation du plus petit numéro."""
    label = np.arange(count)
    while True:
        low = label[faces].min(1)
        new = label.copy()
        for k in range(3):
            np.minimum.at(new, faces[:, k], low)
        new = new[new]
        if (new == label).all():
            return label
        label = new


def lighten(path):
    data = open(path, 'rb').read()
    length = struct.unpack('<I', data[12:16])[0]
    model, binary = json.loads(data[20:20 + length]), data[28 + length:]
    primitive = model['meshes'][0]['primitives'][0]

    def rows(index):
        a = model['accessors'][index]
        v = model['bufferViews'][a['bufferView']]
        kind, size = TYPES[a['componentType']]
        return np.frombuffer(binary, kind, a['count'] * WIDTH[a['type']], v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, WIDTH[a['type']])

    faces = rows(primitive['indices']).reshape(-1, 3).astype(np.int64)
    if len(faces) < MIN_TRIANGLES:
        return None
    attributes = {name: rows(primitive['attributes'][name]) for name in ('POSITION', 'NORMAL', 'TEXCOORD_0')}
    position = attributes['POSITION']
    _, merged = np.unique((position * 5000).round().astype(np.int64), axis=0, return_inverse=True)
    merged = merged.reshape(-1)
    label = components(merged[faces], merged.max() + 1)[merged]
    whole = np.ptp(position, 0).max()
    _, piece = np.unique(label, return_inverse=True)
    low, high = np.full((piece.max() + 1, 3), 1e9), np.full((piece.max() + 1, 3), -1e9)
    np.minimum.at(low, piece, position)
    np.maximum.at(high, piece, position)
    size = np.sort(high - low, 1)
    # Une pièce compte si elle est assez grande dans deux directions, ou très longue.
    unit = min(1., whole / 9)
    keep = ((size[:, 1] > .46 * unit) & (size[:, 2] > .62 * unit)) | ((size[:, 2] > 4.5 * unit) & (size[:, 1] > .12 * unit))
    # Les lettres d'enseigne restent, sinon un mot perd ses I et ses petits traits. On les reconnaît
    # à leur couleur unie : elles n'occupent presque rien dans la texture.
    skin = attributes['TEXCOORD_0']
    first, last = np.full((piece.max() + 1, 2), 1e9), np.full((piece.max() + 1, 2), -1e9)
    np.minimum.at(first, piece, skin)
    np.maximum.at(last, piece, skin)
    flat = (last - first).max(1) < 1e-4
    keep |= flat & (size[:, 2] > .08)
    # Un nom écrit en ampoules : sans elles, la façade est muette.
    if os.path.basename(path) in LIT:
        keep |= (size[:, 1] > .24) & (size[:, 2] < .6)
    # Le bras courbe d'un lampadaire est fait de petits tronçons : sans lui, la lampe flotte.
    if os.path.basename(path) == 'lampadaire_chic.glb':
        keep |= (low[:, 1] > 4.8) & (size[:, 1] > .06)
    kept = faces[keep[piece[faces[:, 0]]]]
    used, index = np.unique(kept, return_inverse=True)
    index = index.reshape(-1)

    out, views, accessors = bytearray(), [], []

    def add(array, kind, component, target, bounds=False):
        nonlocal out
        out += b'\0' * (-len(out) % 4)
        raw = array.tobytes()
        views.append({'buffer': 0, 'byteOffset': len(out), 'byteLength': len(raw), 'target': target})
        out += raw
        item = {'bufferView': len(views) - 1, 'componentType': component, 'count': len(array), 'type': kind}
        if bounds:
            item['min'], item['max'] = array.min(0).tolist(), array.max(0).tolist()
        accessors.append(item)
        return len(accessors) - 1

    primitive['attributes'] = {name: add(values[used].astype('<f4'), 'VEC2' if name == 'TEXCOORD_0' else 'VEC3', 5126, 34962, name == 'POSITION')
                               for name, values in attributes.items()}
    primitive['indices'] = add(index.astype('<u2' if len(used) < 65535 else '<u4'), 'SCALAR', 5123 if len(used) < 65535 else 5125, 34963)
    out += b'\0' * (-len(out) % 4)
    model.update(accessors=accessors, bufferViews=views, buffers=[{'byteLength': len(out)}])
    text = json.dumps(model, separators=(',', ':')).encode()
    text += b' ' * (-len(text) % 4)
    with open(path[:-4] + '_loin.glb', 'wb') as file:
        file.write(b'glTF' + struct.pack('<II', 2, 28 + len(text) + len(out)) + struct.pack('<I', len(text)) + b'JSON' + text + struct.pack('<I', len(out)) + b'BIN\0' + out)
    return len(faces), len(kept)


for path in sorted(glob.glob(os.path.join(FOLDER, '*.glb'))):
    name = os.path.basename(path)[:-4]
    if not name.endswith('_loin') and os.path.exists(os.path.join(SKINS, name + '.jpg')):
        result = lighten(path)
        if result:
            print(f'{name} : {result[0]} -> {result[1]}')
