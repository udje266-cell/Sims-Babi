"""Prépare les modèles 3D du jeu à partir des kits CC0 de Kenney et Quaternius.

Usage : python3 modeles.py <dossier des .glb sources> <dossier de sortie>
Chaque modèle ressort à l'échelle du jeu (1 case = 1 m), centré, posé au sol, l'avant vers -Z.
"""
import colorsys
import io
import json
import os
import struct
import sys

import numpy as np
from PIL import Image

SOURCE, OUTPUT = sys.argv[1], sys.argv[2]
TYPES = {5120: 'i1', 5121: 'u1', 5122: 'i2', 5123: 'u2', 5125: 'u4', 5126: 'f4'}
SIZES = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}
TURN = [0, 1, 0, 0]  # demi-tour autour de Y

# Couleurs des meubles, plus chaudes que celles du kit d'origine (valeurs linéaires).
FURNITURE = {
    'wood': (.42, .2, .08), 'woodDark': (.24, .1, .04), 'carpet': (.85, .22, .03), 'carpetDarker': (.4, .08, .02),
    'plant': (.05, .3, .06), 'metalDark': (.04, .05, .06), 'metalMedium': (.13, .15, .17),
}
NATURE = {'leafsGreen': (.08, .33, .05), 'woodBark': (.3, .17, .08), 'grass': (.12, .38, .06)}


def read(name):
    data = open(os.path.join(SOURCE, name + '.glb'), 'rb').read()
    length = struct.unpack('<I', data[12:16])[0]
    return json.loads(data[20:20 + length]), data[28 + length:]


class Model:
    """Assemble des morceaux de plusieurs .glb dans un seul fichier compact."""

    def __init__(self):
        self.json = {'asset': {'version': '2.0', 'generator': 'Sims Babi'}, 'accessors': [], 'bufferViews': [],
                     'meshes': [], 'materials': [], 'nodes': []}
        self.data = bytearray()
        self.roots = []

    def view(self, data, **extra):
        self.data += b'\0' * (-len(self.data) % 4)
        self.json['bufferViews'].append(dict(buffer=0, byteOffset=len(self.data), byteLength=len(data), **extra))
        self.data += data
        return len(self.json['bufferViews']) - 1

    def accessor(self, array, kind, component, normalized=False, bounds=False):
        result = {'bufferView': self.view(array.astype('<' + TYPES[component]).tobytes()), 'componentType': component,
                  'count': len(array), 'type': kind}
        if normalized:
            result['normalized'] = True
        if bounds:
            flat = array.reshape(len(array), -1).astype(float)
            result['min'], result['max'] = flat.min(0).tolist(), flat.max(0).tolist()
        self.json['accessors'].append(result)
        return len(self.json['accessors']) - 1

    def add(self, name, scale=1, at=(0, 0, 0), rotation=TURN, colors=None, recolor=None, clips=None):
        source, binary = read(name)
        copied = {}

        def copy(index, bounds=False):
            if index not in copied:
                a = source['accessors'][index]
                v = source['bufferViews'][a['bufferView']]
                start = v.get('byteOffset', 0) + a.get('byteOffset', 0)
                item = np.dtype('<' + TYPES[a['componentType']])
                width = SIZES[a['type']]
                stride = v.get('byteStride', item.itemsize * width)
                rows = [np.frombuffer(binary, item, width, start + i * stride) for i in range(a['count'])]
                copied[index] = self.accessor(np.array(rows), a['type'], a['componentType'], a.get('normalized'), bounds)
            return copied[index]

        images = []
        for image in source.get('images', []):
            v = source['bufferViews'][image['bufferView']]
            png = binary[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']]
            if recolor:
                png = recolored(png, recolor)
            self.json.setdefault('images', []).append({'bufferView': self.view(png), 'mimeType': 'image/png', 'name': 'palette'})
            self.json.setdefault('samplers', [{'magFilter': 9728, 'minFilter': 9728}])
            self.json.setdefault('textures', []).append({'source': len(self.json['images']) - 1, 'sampler': 0})
            images.append(len(self.json['textures']) - 1)

        first_material = len(self.json['materials'])
        for m in source.get('materials', []):
            old = m.get('pbrMetallicRoughness', {})
            pbr = {'metallicFactor': 0, 'roughnessFactor': .85}
            color = list(old.get('baseColorFactor', [1, 1, 1, 1]))
            if colors and m['name'] in colors:
                color[:3] = colors[m['name']]
            pbr['baseColorFactor'] = color
            if 'baseColorTexture' in old:
                pbr['baseColorTexture'] = {'index': images[source['textures'][old['baseColorTexture']['index']]['source']]}
            self.json['materials'].append({'name': m['name'], 'pbrMetallicRoughness': pbr})

        first_mesh = len(self.json['meshes'])
        for mesh in source['meshes']:
            primitives = []
            for p in mesh['primitives']:
                names = [n for n in p['attributes'] if not n.startswith('TANGENT') and n != 'COLOR_0']
                new = {'attributes': {n: copy(p['attributes'][n], n == 'POSITION') for n in names}}
                if 'indices' in p:
                    new['indices'] = copy(p['indices'])
                if 'material' in p:
                    new['material'] = first_material + p['material']
                primitives.append(new)
            self.json['meshes'].append({'name': mesh.get('name', name), 'primitives': primitives})

        first_node, first_skin = len(self.json['nodes']), len(self.json.get('skins', []))
        for node in source['nodes']:
            new = {k: node[k] for k in ('name', 'translation', 'rotation', 'scale', 'matrix') if k in node}
            if 'children' in node:
                new['children'] = [first_node + c for c in node['children']]
            if 'mesh' in node:
                new['mesh'] = first_mesh + node['mesh']
            if 'skin' in node:
                new['skin'] = first_skin + node['skin']
            self.json['nodes'].append(new)
        for skin in source.get('skins', []):
            new = {'joints': [first_node + j for j in skin['joints']], 'inverseBindMatrices': copy(skin['inverseBindMatrices'])}
            if 'skeleton' in skin:
                new['skeleton'] = first_node + skin['skeleton']
            self.json.setdefault('skins', []).append(new)
        for animation in source.get('animations', []):
            clip = (clips or {}).get(animation['name'].split('_')[1])
            if not clip:
                continue
            samplers = [{'input': copy(s['input'], True), 'output': copy(s['output']),
                         'interpolation': s.get('interpolation', 'LINEAR')} for s in animation['samplers']]
            channels = [{'sampler': c['sampler'], 'target': {'node': first_node + c['target']['node'], 'path': c['target']['path']}}
                        for c in animation['channels']]
            self.json.setdefault('animations', []).append({'name': clip, 'samplers': samplers, 'channels': channels})

        if isinstance(scale, (int, float)):
            scale = [scale] * 3
        scene = source['scenes'][source.get('scene', 0)]
        inner = len(self.json['nodes'])
        self.json['nodes'].append({'name': 'recentrage', 'children': [first_node + n for n in scene['nodes']]})
        low, high = self.bounds([inner])
        if clips is None:
            self.json['nodes'][inner]['translation'] = [-(low[0] + high[0]) / 2, -low[1], -(low[2] + high[2]) / 2]
        self.json['nodes'].append({'name': name.split('__')[1], 'children': [inner], 'translation': list(at),
                                   'rotation': rotation, 'scale': list(scale)})
        self.roots.append(len(self.json['nodes']) - 1)
        return self

    def box(self, size, at, color):
        corners, normals, indices = [], [], []
        for axis in range(3):
            for sign in (-1, 1):
                normal = np.zeros(3)
                normal[axis] = sign
                u, v = np.roll([1, 0, 0], axis + 1), np.roll([1, 0, 0], axis + 2)
                base = len(corners)
                for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    corners.append((normal + a * u + b * v) * np.array(size) / 2)
                    normals.append(normal)
                order = [0, 1, 2, 0, 2, 3] if sign > 0 else [0, 2, 1, 0, 3, 2]
                indices += [base + i for i in order]
        self.json['materials'].append({'name': 'boite', 'pbrMetallicRoughness': {
            'baseColorFactor': [*color, 1], 'metallicFactor': 0, 'roughnessFactor': .85}})
        self.json['meshes'].append({'name': 'boite', 'primitives': [{
            'attributes': {'POSITION': self.accessor(np.array(corners), 'VEC3', 5126, bounds=True),
                           'NORMAL': self.accessor(np.array(normals), 'VEC3', 5126)},
            'indices': self.accessor(np.array(indices), 'SCALAR', 5123), 'material': len(self.json['materials']) - 1}]})
        self.json['nodes'].append({'name': 'boite', 'mesh': len(self.json['meshes']) - 1, 'translation': list(at)})
        self.roots.append(len(self.json['nodes']) - 1)
        return self

    def bounds(self, roots):
        low, high = np.full(3, np.inf), np.full(3, -np.inf)

        def visit(index, parent):
            node = self.json['nodes'][index]
            matrix = parent @ local(node)
            if 'mesh' in node:
                for p in self.json['meshes'][node['mesh']]['primitives']:
                    a = self.json['accessors'][p['attributes']['POSITION']]
                    for i in range(8):
                        corner = [a['max' if i >> k & 1 else 'min'][k] for k in range(3)]
                        point = (matrix @ np.array([*corner, 1]))[:3]
                        np.minimum(low, point, out=low)
                        np.maximum(high, point, out=high)
            for child in node.get('children', []):
                visit(child, matrix)

        for root in roots:
            visit(root, np.eye(4))
        return low, high

    def save(self, name):
        self.json['scenes'] = [{'name': name, 'nodes': self.roots}]
        self.json['scene'] = 0
        self.data += b'\0' * (-len(self.data) % 4)
        self.json['buffers'] = [{'byteLength': len(self.data)}]
        text = json.dumps(self.json, separators=(',', ':')).encode()
        text += b' ' * (-len(text) % 4)
        with open(os.path.join(OUTPUT, name + '.glb'), 'wb') as f:
            f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(text) + len(self.data)))
            f.write(struct.pack('<I4s', len(text), b'JSON') + text)
            f.write(struct.pack('<I4s', len(self.data), b'BIN\0') + self.data)
        return self


def local(node):
    if 'matrix' in node:
        return np.array(node['matrix']).reshape(4, 4).T
    x, y, z, w = node.get('rotation', [0, 0, 0, 1])
    rotation = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                         [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                         [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    matrix = np.eye(4)
    matrix[:3, :3] = rotation * np.array(node.get('scale', [1, 1, 1]))
    matrix[:3, 3] = node.get('translation', [0, 0, 0])
    return matrix


def recolored(png, change):
    """Applique change(teinte, saturation, valeur) à chaque pixel de la palette."""
    image = Image.open(io.BytesIO(png)).convert('RGB')
    cache = {}
    pixels = []
    for pixel in image.getdata():
        if pixel not in cache:
            h, s, v = change(*colorsys.rgb_to_hsv(*(c / 255 for c in pixel)))
            cache[pixel] = tuple(round(c * 255) for c in colorsys.hsv_to_rgb(h, s, v))
        pixels.append(cache[pixel])
    image.putdata(pixels)
    out = io.BytesIO()
    image.save(out, 'PNG', optimize=True)
    return out.getvalue()


def hue(low, high, target):
    """Remplace une plage de teintes ; target = (teinte, facteur de saturation, facteur de valeur)."""
    def change(h, s, v):
        if s > .25 and low <= h <= high:
            return target[0], min(1, s * target[1]), min(1, v * target[2])
        return h, s, v
    return change


def kit(name, **options):
    return Model().add('furniture-kit__' + name, colors=FURNITURE, **options)


def main():
    os.makedirs(OUTPUT, exist_ok=True)

    kit('bedSingle', scale=1.72).save('bed')
    kit('bedDouble', scale=1.78).save('bigbed')
    kit('kitchenStove', scale=2.05).save('stove')
    kit('kitchenFridge', scale=1.95).save('fridge')
    kit('toilet', scale=1.7).save('toilet')
    kit('shower', scale=1.62).save('shower')
    kit('loungeSofa', scale=1.82).save('sofa')
    kit('cabinetTelevision', scale=2.1).add('furniture-kit__televisionModern', 2, (0, .56, 0), colors=FURNITURE).save('tv')
    kit('kitchenCabinetUpper', scale=1.7).add('furniture-kit__radio', 1.7, (0, .72, 0), colors=FURNITURE).save('radio')
    kit('desk', scale=1.9, at=(0, 0, .12)).add('furniture-kit__laptop', 1.5, (0, .73, .1), colors=FURNITURE) \
        .add('furniture-kit__chairDesk', 1.6, (0, 0, -.28), [0, 0, 0, 1], FURNITURE).save('desk')
    kit('table', scale=(1.35, 2.1, 1.7)) \
        .add('furniture-kit__chair', 1.75, (-.72, 0, 0), [0, .7071, 0, .7071], FURNITURE) \
        .add('furniture-kit__chair', 1.75, (.72, 0, 0), [0, -.7071, 0, .7071], FURNITURE).save('table')
    kit('pottedPlant', scale=1.8).save('plant')
    kit('lampRoundFloor', scale=1.9).save('lamp')
    grey, blue = (.6, .62, .65), (.03, .2, .5)
    Model().box((.42, .05, .42), (0, .025, 0), blue).box((.05, 1.1, .05), (0, .55, 0), grey) \
        .box((.16, .16, .22), (0, 1.15, .02), blue).box((.62, .05, .02), (0, 1.15, -.12), grey) \
        .box((.05, .62, .02), (0, 1.15, -.12), grey).box((.7, .03, .03), (0, 1.5, -.12), blue) \
        .box((.7, .03, .03), (0, .8, -.12), blue).box((.03, .7, .03), (-.35, 1.15, -.12), blue) \
        .box((.03, .7, .03), (.35, 1.15, -.12), blue).save('fan')

    tin = hue(.3, .5, (.045, 1.05, .82))  # tuiles vertes -> tôle couleur rouille
    for letter, scale in (('a', 7), ('e', 6.5), ('h', 6.5), ('k', 6.5), ('n', 7), ('s', 7)):
        Model().add('city-kit-suburban__building-type-' + letter, scale, recolor=tin).save('maison_' + letter)
    for letter in 'aceh':
        Model().add('city-kit-commercial__building-' + letter, 7).save('immeuble_' + letter)
    for letter in 'ac':
        Model().add('city-kit-commercial__building-skyscraper-' + letter, 12).save('tour_' + letter)
    Model().add('city-kit-roads__electricity-pole', (13, 11, 11), recolor=hue(0, .1, (.07, .6, .75))).save('poteau')
    Model().add('city-kit-commercial__detail-parasol-a', 5, recolor=hue(.3, .5, (.03, 1.2, 1.2))).save('parasol')

    Model().add('car-kit__taxi', 1.45, recolor=hue(.08, .2, (.035, 1.1, 1))).save('taxi')
    Model().add('car-kit__taxi', 1.45).save('woro')
    # Couleur des taxis communaux selon la commune.
    Model().add('car-kit__taxi', 1.45, recolor=hue(.08, .2, (.58, 1.05, .85))).save('woro_bleu')
    Model().add('car-kit__taxi', 1.45, recolor=hue(.08, .2, (.36, .9, .7))).save('woro_vert')
    Model().add('car-kit__van', 1.6, recolor=hue(.5, .75, (.11, .22, 1.25))).save('gbaka')
    Model().add('car-kit__suv', 1.45).save('voiture')

    for source, name, scale in (('tree_palmDetailedTall', 'palmier_a', 4.2), ('tree_palmBend', 'palmier_b', 4),
                                ('plant_bushLarge', 'buisson', 2.6)):
        Model().add('nature-kit__' + source, scale, colors=NATURE).save(name)

    clips = {'Idle': 'Idle', 'Walk': 'Walk', 'Sitting': 'Sit', 'Clapping': 'Clap', 'Jump': 'Jump'}
    for source, name in (('animatedwomen__Smooth_Female_Dress', 'femme_robe'), ('animatedwomen__Smooth_Female_Casual', 'femme_jean'),
                         ('animatedwomen__Smooth_Female_TankTop', 'femme_debardeur'),
                         ('animatedmen__Smooth_Male_Casual', 'homme_tshirt'), ('animatedmen__Smooth_Male_LongSleeve', 'homme_manches'),
                         ('animatedmen__Smooth_Male_Shirt', 'homme_chemise')):
        Model().add(source, .36, rotation=[0, 0, 0, 1], clips=clips).save(name)


main()
