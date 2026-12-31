"""Reporte sur les squelettes du jeu de vrais mouvements : parler, s'asseoir, danser, manger, nager…
Source : Universal Animation Library 1 et 2, de Quaternius (domaine public, CC0), à prendre sur opengameart.org.
À lancer après course.py : python3 gestes.py AnimationLibrary_Godot_Standard.glb UAL2_Standard.glb. Il se remplace lui-même."""
import json
import os
import struct
import sys
from multiprocessing import Pool

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from moto import FOLDER, Body, between, inverse, mul, turn

IMAGES_PAR_SECONDE = 15
# Nom dans le jeu : bibliothèque, mouvement d'origine, posture (debout, assis, ou de l'une à l'autre).
GESTES = {
    'Talk': (0, 'Idle_Talking_Loop', 'debout'), 'Dance': (0, 'Dance_Loop', 'debout'), 'Interact': (0, 'Interact', 'debout'),
    'Kneel': (0, 'Fixing_Kneeling', 'debout'), 'Swim': (0, 'Swim_Fwd_Loop', 'libre'), 'Float': (0, 'Swim_Idle_Loop', 'libre'),
    'SitDown': (0, 'Sitting_Enter', 'descend'), 'SitUp': (0, 'Sitting_Exit', 'monte'), 'SitIdle': (0, 'Sitting_Idle_Loop', 'assis'),
    'SitTalk': (0, 'Sitting_Talking_Loop', 'assis'), 'Eat': (1, 'Consume', 'debout'), 'Phone': (1, 'Idle_TalkingPhone_Loop', 'debout'),
    'Arms': (1, 'Idle_FoldArms_Loop', 'debout'), 'No': (1, 'Idle_No_Loop', 'debout'), 'Yes': (1, 'Yes', 'debout'), 'Tend': (1, 'Farm_Harvest', 'debout'),
}
OS = {'Hips': 'pelvis', 'LowerBack': 'spine_01', 'Spine': 'spine_02', 'Spine1': 'spine_03', 'Neck': 'neck_01', 'Head': 'Head'}
VERS = {}
for a, b in (('Left', 'l'), ('Right', 'r')):
    OS.update({a + 'Shoulder': 'clavicle_' + b, a + 'Arm': 'upperarm_' + b, a + 'ForeArm': 'lowerarm_' + b, a + 'Hand': 'hand_' + b,
               a + 'UpLeg': 'thigh_' + b, a + 'Leg': 'calf_' + b, a + 'Foot': 'foot_' + b, a + 'ToeBase': 'ball_' + b})
    VERS.update({a + 'Arm': a + 'ForeArm', a + 'ForeArm': a + 'Hand', a + 'UpLeg': a + 'Leg', a + 'Leg': a + 'Foot'})


def autre_nom(n):
    """La première bibliothèque suit les noms de Blender, la seconde ceux d'Unreal."""
    cote = n[-1]
    simples = dict(pelvis='DEF-hips', spine_01='DEF-spine.001', spine_02='DEF-spine.002', spine_03='DEF-spine.003', neck_01='DEF-neck', Head='DEF-head')
    morceaux = dict(clavicle='shoulder', upperarm='upper_arm', lowerarm='forearm', hand='hand', thigh='thigh', calf='shin', foot='foot', ball='toe')
    return simples.get(n) or f'DEF-{morceaux[n[:-2]]}.{cote.upper()}'


class Source(Body):
    def __init__(self, path):
        super().__init__(path)
        if 'pelvis' not in self.index:
            self.index.update({n: self.index[autre_nom(n)] for n in OS.values()})
        self.repos = (self.r[:], self.t[:])
        self.lues = {}
        self.au_repos()
        self.lie = {n: self.world(i) for n, i in self.index.items()}

    def au_repos(self):
        """La pose de liaison, lue dans la peau : bras en croix ou presque."""
        self.instant('A_TPose', 0)

    def lit(self, rang):
        if rang not in self.lues:
            self.lues[rang] = self.rows(rang).astype(float)
        return self.lues[rang]

    def duree(self, clip):
        a = next(x for x in self.model['animations'] if x['name'] == clip)
        return max(self.model['accessors'][s['input']]['max'][0] for s in a['samplers'])

    def instant(self, clip, t):
        self.r, self.t = self.repos[0][:], self.repos[1][:]
        a = next(x for x in self.model['animations'] if x['name'] == clip)
        for c in a['channels']:
            genre = c['target']['path']
            if genre == 'scale':
                continue
            s = a['samplers'][c['sampler']]
            temps, v = self.lit(s['input'])[:, 0], self.lit(s['output'])
            k = int(np.clip(np.searchsorted(temps, t) - 1, 0, max(0, len(temps) - 2)))
            if len(temps) == 1:
                w = v[0]
            else:
                f = np.clip((t - temps[k]) / (temps[k + 1] - temps[k]), 0, 1)
                b = v[k + 1] * (np.sign(v[k] @ v[k + 1]) or 1) if genre == 'rotation' else v[k + 1]
                w = v[k] * (1 - f) + b * f
            if genre == 'rotation':
                self.r[c['target']['node']] = w / np.linalg.norm(w)
            else:
                self.t[c['target']['node']] = w


def report(src, corps, repos, clip, t, canaux):
    """Met le corps dans la pose de la source à cet instant."""
    src.instant(clip, t)
    corps.r, corps.t = [x.copy() for x in repos[0]], [x.copy() for x in repos[1]]
    lie = {n: corps.world(i) for n, i in corps.index.items()}
    ordre = sorted(OS, key=lambda n: profondeur(corps, corps.index[n]))
    for n in ordre:
        s = OS[n]
        delta = mul(src.world(src.index[s])[0], inverse(src.lie[s][0]))
        base = n.replace('Hand', 'ForeArm') if 'Hand' in n else n
        if base in VERS:
            f = VERS[base]
            delta = mul(delta, between(lie[f][1] - lie[base][1], src.lie[OS[f]][1] - src.lie[OS[base]][1]))
        i = corps.index[n]
        q = mul(inverse(corps.world(corps.parent[i])[0]), mul(delta, lie[n][0]))
        corps.r[i] = q / np.linalg.norm(q)
    echelle = lie['Hips'][1][1] / src.lie['pelvis'][1][1]
    place = lie['Hips'][1] + (src.world(src.index['pelvis'])[1] - src.lie['pelvis'][1]) * echelle
    pose_bassin(corps, place)


def pose_bassin(corps, place):
    h = corps.index['Hips']
    r, p = corps.world(corps.parent[h])
    corps.t[h] = turn(inverse(r), place - p)


def pose_pieds(corps, sol):
    """Le siège du jeu est un peu plus haut que celui de la source : les semelles redescendent au sol."""
    for s in ('Left', 'Right'):
        i = corps.index[s + 'Foot']
        avant, cheville = corps.world(i)
        genou = corps.at(s + 'Leg') - corps.at(s + 'UpLeg')
        ecart = min(corps.at(s + 'ToeBase')[1], cheville[1] - .08) - sol
        corps.reach(s + 'UpLeg', s + 'Leg', s + 'Foot', cheville - [0, ecart, 0], genou + [0, .2, .4])
        corps.r[i] = mul(inverse(corps.world(corps.parent[i])[0]), avant)


def profondeur(corps, i):
    return 0 if i not in corps.parent else 1 + profondeur(corps, corps.parent[i])


def plus_bas(corps):
    return min(corps.at(s + 'ToeBase')[1] for s in ('Left', 'Right'))


def fait(chemin, sortie, sources):
    corps = Body(chemin)
    repos = ([x.copy() for x in corps.r], [x.copy() for x in corps.t])
    corps.pose('Sit')
    siege = corps.at('Hips').copy()
    corps.r, corps.t = [x.copy() for x in repos[0]], [x.copy() for x in repos[1]]
    corps.pose('Idle')
    sol = plus_bas(corps)
    m, data = corps.model, corps.data
    m['animations'] = [a for a in m['animations'] if a['name'] not in GESTES]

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

    h = corps.index['Hips']
    os_ = [corps.index[n] for n in OS]
    for nom, (rang, clip, posture) in GESTES.items():
        src = sources[rang]
        duree = src.duree(clip)
        temps = np.linspace(0, duree, int(round(duree * IMAGES_PAR_SECONDE)) + 1)
        images = []
        for t in temps:
            report(src, corps, repos, clip, t, None)
            images.append(([x.copy() for x in corps.r], corps.at('Hips').copy(), plus_bas(corps)))
        assis = images[-1 if posture == 'descend' else 0][1]
        rotations, places = [], []
        haut, bas = max(p[1] for _, p, _ in images), min(p[1] for _, p, _ in images)
        for r, p, pied in images:
            if posture == 'debout':
                p = p + [0, sol - pied, 0]
            elif posture != 'libre':
                # Assis, le bassin est là où le jeu l'attend ; debout, les pieds sont au sol, devant le siège.
                part = 1. if posture == 'assis' else np.clip((haut - p[1]) / (haut - bas), 0, 1)
                p = p + [siege[0] - assis[0], (siege[1] - assis[1]) * part + (sol - pied) * (1 - part), siege[2] - assis[2]]
            corps.r = [x.copy() for x in r]
            pose_bassin(corps, p)
            if posture in ('assis', 'descend', 'monte'):
                pose_pieds(corps, sol)
            rotations.append([corps.r[i] for i in os_])
            places.append(corps.t[h].copy())
        a = dict(name=nom, channels=[], samplers=[])
        entree = store(temps[:, None], 'SCALAR')
        for k, n in enumerate(os_):
            v = np.array([x[k] for x in rotations])
            for j in range(1, len(v)):
                v[j] *= np.sign(v[j] @ v[j - 1]) or 1
            a['samplers'].append(dict(input=entree, output=store(v, 'VEC4')))
            a['channels'].append(dict(sampler=len(a['samplers']) - 1, target=dict(node=n, path='rotation')))
        a['samplers'].append(dict(input=entree, output=store(places, 'VEC3')))
        a['channels'].append(dict(sampler=len(a['samplers']) - 1, target=dict(node=h, path='translation')))
        m['animations'].append(a)
        print(nom, round(duree, 2), 'bassin', np.round(images[0][1], 2), np.round(images[-1][1], 2), 'siège', np.round(siege, 2))
    data.extend(b'\0' * (-len(data) % 4))
    m['buffers'][0]['byteLength'] = len(data)
    texte = json.dumps(m, separators=(',', ':')).encode()
    texte += b' ' * (-len(texte) % 4)
    with open(sortie, 'wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, 28 + len(texte) + len(data)))
        f.write(struct.pack('<II', len(texte), 0x4E4F534A) + texte)
        f.write(struct.pack('<II', len(data), 0x004E4942) + data)
    print(os.path.basename(sortie), os.path.getsize(sortie) // 1024, 'Ko')


def un_sexe(sexe):
    nom = f'personnage_{sexe}.glb'
    fait(os.path.join(FOLDER, nom), os.path.join(sys.argv[3] if len(sys.argv) > 3 else FOLDER, nom), [Source(p) for p in sys.argv[1:3]])


if __name__ == '__main__':
    with Pool(2) as p:
        p.map(un_sexe, 'fh')
