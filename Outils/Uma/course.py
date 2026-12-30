"""Ajoute aux squelettes du jeu le geste « Run » (courir), pris par un joueur poursuivi ou un policier pressé.
À lancer après fabrique.py et moto.py ; il se remplace lui-même. Un dossier en argument : écrit là au lieu du jeu."""
import json
import os
import struct
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from moto import FOLDER, Body, between, inverse, quat, turn

DUREE, IMAGES = .68, 17
X, Y = np.array([1., 0, 0]), np.array([0, 1., 0])


def bosse(p, centre, large):
    return np.exp(-(((p - centre + .5) % 1 - .5) / large) ** 2)


def foulee(chemin, f):
    """Le corps à la part f de la foulée. Rend les rotations et la place du bassin."""
    c = Body(chemin)
    canaux = c.pose('Idle')
    sol = min(c.at(s + 'ToeBase')[1] for s in ('Left', 'Right'))
    vers = lambda a, b, d: c.rotate(a, between(c.at(b) - c.at(a), np.asarray(d, float)))
    plat = {s: c.world(c.index[s + 'Foot'])[0] for s in ('Left', 'Right')}
    c.rotate('Hips', quat(X, np.radians(5)))
    c.rotate('Spine', quat(X, np.radians(6)))
    vrille = np.cos(2 * np.pi * f)
    signe = np.sign(c.at('LeftUpLeg')[0])
    c.rotate('Hips', quat(Y, np.radians(7) * vrille * -signe))
    c.rotate('Spine1', quat(Y, np.radians(14) * vrille * signe))
    c.rotate('Head', quat(Y, np.radians(-7) * vrille * signe))
    c.rotate('Head', quat(X, np.radians(-8)))
    for s, d in (('Left', 0), ('Right', .5)):
        p, x = (f + d) % 1, np.sign(c.at(s + 'UpLeg')[0])
        cuisse = np.radians(12 + 34 * np.cos(2 * np.pi * (p + .06)))
        genou = np.radians(14 + 22 * bosse(p, .14, .10) + 88 * bosse(p, .68, .15))
        vers(s + 'UpLeg', s + 'Leg', (x * .03, -np.cos(cuisse), np.sin(cuisse)))
        vers(s + 'Leg', s + 'Foot', (x * .01, -np.cos(cuisse - genou), np.sin(cuisse - genou)))
        pied = np.radians(-10 * bosse(p, 0, .08) + 42 * bosse(p, .42, .10) + 48 * bosse(p, .66, .14))
        i = c.index[s + 'Foot']
        la = c.world(i)[0]
        from moto import mul
        c.rotate(s + 'Foot', mul(mul(quat(X, pied), plat[s]), inverse(la)))
        bras = np.radians(-8 - 36 * np.cos(2 * np.pi * (p + .06)))
        coude = np.radians(88 + 14 * -np.cos(2 * np.pi * p))
        vers(s + 'Arm', s + 'ForeArm', (x * .24, -np.cos(bras), np.sin(bras)))
        vers(s + 'ForeArm', s + 'Hand', (-x * .16, -np.cos(bras + coude), np.sin(bras + coude)))
    # Le pied le plus bas touche le sol, sauf pendant les deux envols.
    bas = min(c.at(s + 'ToeBase')[1] for s in ('Left', 'Right'))
    envol = .055 * max(0, np.sin(4 * np.pi * (f - .28)))
    h = c.index['Hips']
    c.t[h] = c.t[h] + turn(inverse(c.world(c.parent[h])[0]), np.array([0, sol - bas + envol, 0]))
    return c, sorted({n for n, k in canaux if k == 'rotation'}), h


def ecrit(chemin, sortie):
    images = [foulee(chemin, f) for f in np.linspace(0, 1, IMAGES)]
    corps, os_, bassin = images[0]
    m, data = corps.model, corps.data

    def store(valeurs, genre):
        valeurs = np.asarray(valeurs, '<f4')
        data.extend(b'\0' * (-len(data) % 4))
        m['bufferViews'].append(dict(buffer=0, byteOffset=len(data), byteLength=valeurs.nbytes))
        data.extend(valeurs.tobytes())
        a = dict(bufferView=len(m['bufferViews']) - 1, componentType=5126, count=len(valeurs), type=genre)
        if genre == 'SCALAR':
            a.update(min=[float(valeurs.min())], max=[float(valeurs.max())])
        m['accessors'].append(a)
        return len(m['accessors']) - 1

    temps = store(np.linspace(0, DUREE, IMAGES)[:, None], 'SCALAR')
    a = dict(name='Run', channels=[], samplers=[])
    for n, genre in [(n, 'rotation') for n in os_] + [(bassin, 'translation')]:
        v = np.array([(i[0].r if genre == 'rotation' else i[0].t)[n] for i in images])
        if genre == 'rotation':
            for k in range(1, len(v)):
                v[k] *= np.sign(v[k] @ v[k - 1]) or 1
        a['samplers'].append(dict(input=temps, output=store(v, 'VEC4' if genre == 'rotation' else 'VEC3')))
        a['channels'].append(dict(sampler=len(a['samplers']) - 1, target=dict(node=n, path=genre)))
    m['animations'] = [x for x in m['animations'] if x['name'] != 'Run'] + [a]
    data.extend(b'\0' * (-len(data) % 4))
    m['buffers'][0]['byteLength'] = len(data)
    texte = json.dumps(m, separators=(',', ':')).encode()
    texte += b' ' * (-len(texte) % 4)
    with open(sortie, 'wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(texte) + len(data)))
        f.write(struct.pack('<II', len(texte), 0x4E4F534A) + texte)
        f.write(struct.pack('<II', len(data), 0x004E4942) + data)


if __name__ == '__main__':
    for sexe in 'fh':
        nom = f'personnage_{sexe}.glb'
        ecrit(os.path.join(FOLDER, nom), os.path.join(sys.argv[1] if len(sys.argv) > 1 else FOLDER, nom))
        print(nom, 'Run')
