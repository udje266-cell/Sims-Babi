"""Ajoute aux personnages le geste « Ride » (conduire une moto, mains au guidon).
Il part du geste « Sit », puis place les bras et les jambes. À lancer après Outils/Uma/fabrique.py ; il se remplace lui-même."""
import json
import os
import struct

import numpy as np

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SimsBabi', 'Resources', 'Modeles')

# Depuis le point posé sous la selle (0,45 m plus bas), vers l'avant et vers le haut, en mètres : mesures de la Cryptonne.
RIDE = dict(hand=(.30, .71, .40), peg=(.19, .05, .20), lean=17.)
HIPS_DOWN = .07


def quat(axis, angle):
    axis = np.asarray(axis, float) / np.linalg.norm(axis)
    return np.r_[axis * np.sin(angle / 2), np.cos(angle / 2)]


def mul(a, b):
    v, w, u, z = a[:3], a[3], b[:3], b[3]
    return np.r_[w * u + z * v + np.cross(v, u), w * z - v @ u]


def turn(q, v):
    return v + 2 * np.cross(q[:3], np.cross(q[:3], v) + q[3] * v)


def inverse(q):
    return q * [-1, -1, -1, 1]


def between(a, b):
    """La rotation la plus courte de a vers b."""
    a, b = a / np.linalg.norm(a), b / np.linalg.norm(b)
    return quat(np.cross(a, b) + [0, 1e-9, 0], np.arccos(np.clip(a @ b, -1, 1)))


class Body:
    def __init__(self, path):
        data = open(path, 'rb').read()
        length = struct.unpack('<I', data[12:16])[0]
        self.path, self.model, self.data = path, json.loads(data[20:20 + length]), bytearray(data[28 + length:])
        nodes = self.model['nodes']
        self.index = {n.get('name'): i for i, n in enumerate(nodes)}
        self.parent = {c: i for i, n in enumerate(nodes) for c in n.get('children', [])}
        self.r = [np.array(n.get('rotation', [0, 0, 0, 1]), float) for n in nodes]
        self.t = [np.array(n.get('translation', [0, 0, 0]), float) for n in nodes]

    def rows(self, index):
        a = self.model['accessors'][index]
        v = self.model['bufferViews'][a['bufferView']]
        width = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
        return np.frombuffer(bytes(self.data), '<f4', a['count'] * width, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, width)

    def pose(self, clip):
        animation = next(a for a in self.model['animations'] if a['name'] == clip)
        for c in animation['channels']:
            value = self.rows(animation['samplers'][c['sampler']]['output'])[-1].astype(float)
            (self.r if c['target']['path'] == 'rotation' else self.t)[c['target']['node']] = value
        return [(c['target']['node'], c['target']['path']) for c in animation['channels']]

    def world(self, i):
        if i not in self.parent:
            return self.r[i], self.t[i]
        r, p = self.world(self.parent[i])
        return mul(r, self.r[i]), p + turn(r, self.t[i])

    def at(self, name):
        return self.world(self.index[name])[1]

    def rotate(self, name, delta):
        """Tourne un os dans le repère du personnage."""
        i = self.index[name]
        above = self.world(self.parent[i])[0]
        self.r[i] = mul(inverse(above), mul(delta, mul(above, self.r[i])))
        self.r[i] /= np.linalg.norm(self.r[i])

    def reach(self, upper, lower, end, target, pole):
        """Plie un membre pour que son bout touche la cible, le coude ou le genou vers « pole »."""
        a, b, c = self.at(upper), self.at(lower), self.at(end)
        one, two, way = np.linalg.norm(b - a), np.linalg.norm(c - b), target - a
        far = min(np.linalg.norm(way), (one + two) * .995)
        way = way / np.linalg.norm(way)
        along = (one ** 2 - two ** 2 + far ** 2) / (2 * far)
        side = pole - (pole @ way) * way
        bend = a + way * along + side / np.linalg.norm(side) * np.sqrt(max(0, one ** 2 - along ** 2))
        self.rotate(upper, between(b - a, bend - a))
        self.rotate(lower, between(self.at(end) - self.at(lower), a + way * far - self.at(lower)))

    def write(self, clip, channels):
        """Une pose fixe : la même au début et à la fin."""
        m = self.model
        m['animations'] = [a for a in m['animations'] if a['name'] != clip]

        def store(values, kind):
            values = np.asarray(values, '<f4')
            self.data.extend(b'\0' * (-len(self.data) % 4))
            m['bufferViews'].append(dict(buffer=0, byteOffset=len(self.data), byteLength=values.nbytes))
            self.data.extend(values.tobytes())
            a = dict(bufferView=len(m['bufferViews']) - 1, componentType=5126, count=len(values), type=kind)
            if kind == 'SCALAR':
                a.update(min=[float(values.min())], max=[float(values.max())])
            m['accessors'].append(a)
            return len(m['accessors']) - 1

        times = store([[0.], [1.]], 'SCALAR')
        animation = dict(name=clip, channels=[], samplers=[])
        for node, kind in channels:
            value = (self.r if kind == 'rotation' else self.t)[node]
            animation['samplers'].append(dict(input=times, output=store([value, value], 'VEC4' if kind == 'rotation' else 'VEC3')))
            animation['channels'].append(dict(sampler=len(animation['samplers']) - 1, target=dict(node=node, path=kind)))
        m['animations'].append(animation)
        self.data.extend(b'\0' * (-len(self.data) % 4))
        m['buffers'][0]['byteLength'] = len(self.data)
        text = json.dumps(m, separators=(',', ':')).encode()
        text += b' ' * (-len(text) % 4)
        with open(self.path, 'wb') as f:
            f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(text) + len(self.data)))
            f.write(struct.pack('<II', len(text), 0x4E4F534A) + text)
            f.write(struct.pack('<II', len(self.data), 0x004E4942) + self.data)


def ride(path, clip, hand, peg, lean):
    body = Body(path)
    channels = body.pose('Sit')
    hips = body.index['Hips']
    body.t[hips] = body.t[hips] - turn(inverse(body.world(body.parent[hips])[0]), np.array([0, HIPS_DOWN, 0]))
    body.rotate('LowerBack' if 'LowerBack' in body.index else 'Spine', quat([1, 0, 0], np.radians(lean)))
    for side in ('Left', 'Right'):
        sign = np.sign(body.at(side + 'UpLeg')[0])
        body.reach(side + 'UpLeg', side + 'Leg', side + 'Foot', np.array([sign * peg[0], peg[1], peg[2]]), np.array([sign * .45, .35, 1.]))
        body.reach(side + 'Arm', side + 'ForeArm', side + 'Hand', np.array([sign * hand[0], hand[1], hand[2]]), np.array([sign, -.7, -.2]))
    body.write(clip, channels)


if __name__ == '__main__':
    for sex in 'fh':
        path = os.path.join(FOLDER, f'personnage_{sex}.glb')
        ride(path, 'Ride', **RIDE)
        print(os.path.basename(path), os.path.getsize(path) // 1024, 'Ko')
