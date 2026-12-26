"""Woro-woro aux couleurs des communes : repeint le modèle jaune. À lancer depuis la racine du projet.

Le jaune du modèle « woro » et le vert de « woro_vert » ne diffèrent que sur la peinture : on y retrouve l'ombre,
puis on applique la couleur voulue, avec des bandes placées d'après la hauteur sur la carrosserie.
"""
import json
import struct

import numpy as np
from PIL import Image

MODELS = 'Assets/SimsBabi/Resources/Modeles/'
SKINS = 'Assets/SimsBabi/Resources/Textures/Modeles/'
YELLOW = np.array([246, 199, 45]) / 255
SIZE = 1024
# Couleur de fond, puis bandes : bas, haut (en mètres) et couleur.
SKIN = {
    'woro_beige': ((226, 205, 165), [(.66, .73, (112, 66, 36)), (.79, .86, (112, 66, 36))]),
    'woro_bande': ((246, 199, 45), [(.0, .56, (36, 84, 170))]),
    'woro_orange': ((240, 118, 32), []),
}


def read(name):
    data = open(MODELS + name + '.glb', 'rb').read()
    size = struct.unpack('<I', data[12:16])[0]
    return json.loads(data[20:20 + size]), data[28 + size:]


def values(gltf, blob, index, kind, width):
    accessor = gltf['accessors'][index]
    view = gltf['bufferViews'][accessor['bufferView']]
    start = view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
    return np.frombuffer(blob, kind, accessor['count'] * width, start).reshape(-1, width)


def heights():
    """Hauteur, en mètres, de chaque point de la texture sur les flancs et les bouts ; -1 ailleurs."""
    gltf, blob = read('woro')
    part = gltf['meshes'][0]['primitives'][0]
    places = values(gltf, blob, part['attributes']['POSITION'], '<f4', 3)
    skin = values(gltf, blob, part['attributes']['TEXCOORD_0'], '<f4', 2) * SIZE
    kind = {5123: '<u2', 5125: '<u4'}[gltf['accessors'][part['indices']]['componentType']]
    result = np.full((SIZE, SIZE), -1.)
    for corner in values(gltf, blob, part['indices'], kind, 1).reshape(-1, 3):
        a, b, c = places[corner]
        normal = np.cross(b - a, c - a)
        if abs(normal[1]) > .75 * (np.linalg.norm(normal) + 1e-9):
            continue
        p, q, r = skin[corner]
        low = np.floor(np.minimum(np.minimum(p, q), r)).astype(int) - 1
        high = np.ceil(np.maximum(np.maximum(p, q), r)).astype(int) + 1
        low, high = np.clip(low, 0, SIZE - 1), np.clip(high, 0, SIZE - 1)
        x, y = np.meshgrid(np.arange(low[0], high[0] + 1) + .5, np.arange(low[1], high[1] + 1) + .5)
        area = (q[1] - r[1]) * (p[0] - r[0]) + (r[0] - q[0]) * (p[1] - r[1])
        if abs(area) < 1e-9:
            continue
        u = ((q[1] - r[1]) * (x - r[0]) + (r[0] - q[0]) * (y - r[1])) / area
        v = ((r[1] - p[1]) * (x - r[0]) + (p[0] - r[0]) * (y - r[1])) / area
        inside = (u > -.03) & (v > -.03) & (u + v < 1.03)
        block = result[low[1]:high[1] + 1, low[0]:high[0] + 1]
        block[inside] = (u * a[1] + v * b[1] + (1 - u - v) * c[1])[inside]
    return result


def main():
    yellow = np.asarray(Image.open(SKINS + 'woro.jpg').convert('RGB')) / 255
    green = np.asarray(Image.open(SKINS + 'woro_vert.jpg').convert('RGB')) / 255
    paint = np.clip((np.abs(yellow - green).max(2) - .06) / .1, 0, 1)[..., None]
    shade = np.clip(yellow[..., :1] / YELLOW[0], 0, 1.05)
    height = heights()
    for name, (base, bands) in SKIN.items():
        color = np.tile(np.array(base) / 255, (SIZE, SIZE, 1))
        for low, high, band in bands:
            color[(height >= low) & (height < high)] = np.array(band) / 255
        image = yellow * (1 - paint) + np.clip(color * shade, 0, 1) * paint
        Image.fromarray((image * 255).round().astype('uint8')).save(SKINS + name + '.jpg', quality=90)
        for far in ('', '_loin'):
            gltf, blob = read('woro' + far)
            for key in ('nodes', 'materials', 'meshes'):
                gltf[key][0]['name'] = name
            text = json.dumps(gltf, separators=(',', ':')).encode()
            text += b' ' * (-len(text) % 4)
            body = struct.pack('<II', len(text), 0x4E4F534A) + text + struct.pack('<II', len(blob), 0x004E4942) + blob
            open(MODELS + name + far + '.glb', 'wb').write(struct.pack('<4sII', b'glTF', 2, 12 + len(body)) + body)


main()
