"""Fige le début de l'animation « Sit » des personnages : le clip d'origine part debout, et en boucle
tout le monde se relevait. À lancer après modeles.py ; sans effet si c'est déjà fait."""
import glob
import json
import os
import struct

import numpy as np

SEATED = 1.  # le personnage est assis à partir de cette seconde
FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SimsBabi', 'Resources', 'Modeles')
SIZES = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}
TYPES = {5126: '<f4', 5122: '<i2', 5123: '<u2', 5120: 'i1', 5121: 'u1'}

for path in sorted(glob.glob(os.path.join(FOLDER, '[fh]*me_*.glb'))):
    data = bytearray(open(path, 'rb').read())
    length = struct.unpack('<I', data[12:16])[0]
    model, start = json.loads(data[20:20 + length]), 28 + length

    def rows(index):
        a = model['accessors'][index]
        view = model['bufferViews'][a['bufferView']]
        width = SIZES[a['type']]
        return np.frombuffer(data, TYPES[a['componentType']], a['count'] * width, start + view.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, width)

    sit = [a for a in model['animations'] if a['name'] == 'Sit'][0]
    others = {s['output'] for a in model['animations'] if a is not sit for s in a['samplers']}
    changed = 0
    for sampler in sit['samplers']:
        times, values = rows(sampler['input'])[:, 0], rows(sampler['output'])
        early = times < SEATED
        if len(times) < 3 or not early.any() or sampler['output'] in others:
            continue
        pose = values[np.argmax(times >= SEATED)].copy()
        if (values[early] != pose).any():
            values[early] = pose
            changed += 1
    open(path, 'wb').write(data)
    print(os.path.basename(path), changed, 'pistes corrigées')
