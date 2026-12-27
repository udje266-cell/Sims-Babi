"""Images de l'enfant et de l'adolescent, montés avec les fichiers du jeu et les mêmes valeurs que Game/ChildBody.cs.

Usage : UMA=<dossier d'UMA> python3 enfants.py <dossier>    puis, pour un rendu soigné, python enfants_rendu.py <dossier> (module bpy)
Écrit dans <dossier> un aperçu rapide et un fichier « scene.npz ». Toute valeur changée ici se change aussi dans ChildBody.cs.
"""
import os
import sys

import numpy as np

import fabrique as fb
import jeu
from perso import qm
from rendu import rendu

T = fb.RES + 'Textures/Personnage/'
SKINS = [(.40, .32, .29), (.52, .42, .385), (.65, .54, .49)]
AGES = {
    'enfant': dict(height=1.18, face=1., back=.86, inside=.84, hips=.92, head=1.62, leg=.86, arm=.84, neck=(.8, .75, .8), fatness=.12,
                   sliders=[.8, .5, .5, .25, .18, .5, .95, .6, .5, .66, .12, .35, .12, .55, .38, .5, 0, .15, .2]),
    'ado': dict(height=1.58, face=.42, back=.95, inside=.9, hips=.96, head=1.2, leg=.98, arm=.95, neck=(.88, 1, .88), fatness=.06,
                sliders=[.62, .5, .5, .36, .34, .5, .76, .5, .5, .58, .32, .42, .3, .5, .46, .5, .15, .3, .3]),
}


def bump(d, w):
    return np.exp(-(d / w) ** 2)


def remodel(points, face):
    """Le visage : ChildBody.Remodel."""
    x, y, z = points.T
    low = np.clip((y - 1.6) / .135, 0, 1)
    low = low * low * (3 - 2 * low)
    front, side = np.clip((z + .03) / .06, 0, 1), np.abs(x)
    nx = x * (1 + face * low * (.1 * bump(y - 1.812, .03) - .05 * bump(y - 1.755, .028))) * (1 + .05 * face * np.sin(np.pi * np.clip((y - 1.852) / .13, 0, 1)))
    ny = y + np.where(y < 1.852, np.minimum(1.852 - y, .115) * .24 * face * low, 0)
    nz = np.where(z > .085, .085 + (z - .085) * (1 - .42 * face * bump(x, .028) * bump(y - 1.818, .028)), z)
    nz = nz + .01 * face * bump(y - 1.905, .035) * np.clip((z + .02) / .06, 0, 1)
    across, up = side - .0345, y - 1.848
    near = face * bump(across, .03) * bump(up, .024) * bump(z - .052, .05)
    nx = nx + np.sign(x) * across * near * .3
    ny = ny + up * near * .62 + .008 * face * front * bump(side - .026, .01) * bump(y - 1.792, .012)
    return np.where((y > 1.6)[:, None], np.c_[nx, ny, nz], points)


def turn(K, bone, axis, degrees):
    """Tourne un os autour d'un axe du corps, comme BodyGesture.Turn."""
    M = K.monde()[K.i[bone]][:3, :3]
    axis = (M / np.linalg.norm(M, axis=0)).T @ np.array(axis, float)
    a = np.radians(degrees) / 2
    K.b[K.i[bone]]['r'] = qm(K.b[K.i[bone]]['r'], np.r_[axis * np.sin(a), np.cos(a)])


def proportions(age, stance=None):
    """Les os : ChildBody.Apply, puis les bras le long du corps."""
    def apply(K):
        def bone(name):
            return K.b[K.i[name]]

        def scale(name, by):
            bone(name)['s'] = bone(name)['s'] * np.array(by)
        scale('Head', (age['head'],) * 3)
        scale('Neck', age['neck'])
        for side in ('Left', 'Right'):
            scale(side + 'Arm', (age['arm'],) * 3)
            bone(side + 'Arm')['p'] = bone(side + 'Arm')['p'] * age['inside']
            scale(side + 'UpLeg', (age['leg'],) * 3)
            bone(side + 'UpLeg')['p'] = bone(side + 'UpLeg')['p'] * [age['hips'], 1, 1]
        for name in ('Spine', 'Spine1', 'Neck'):
            bone(name)['p'] = bone(name)['p'] * [1, age['back'], 1]
        for name in ('LowerBackAdjust', 'SpineAdjust', 'Spine1Adjust'):
            scale(name, (1, 1, .88))
        for side, s in (('Left', 1), ('Right', -1)):
            turn(K, side + 'Arm', (0, 0, 1), 37 * s)
            turn(K, side + 'UpLeg', (0, 0, 1), 8 * s)
            turn(K, side + 'Foot', (0, 0, 1), -8 * s)
        if stance:
            stance(K)
    return apply


def dress(top, bottom, shoes, hair, skin):
    parts = [('h/corps', dict(tex=T + 'peau.png', c=SKINS[skin])), ('h/yeux', dict(tex=T + 'yeux_0.png', c=(1, 1, 1), brillant=.5))]
    parts += [(part, dict(tex=f'{T}{texture}.png', c=color)) for part, texture, color in (top, bottom, shoes)]
    return parts + [('tete/' + name, dict(tex=T + 'poils.png', c=(.075, .062, .058), poil=True, coupe=.35)) for name in (hair, 'Eyebrows_Thin')]


def person(age, outfit, x=0., yaw=0., stance=None):
    age = AGES[age]
    plain = jeu.morceau
    jeu.morceau = lambda p: dict(plain(p), v=remodel(plain(p)['v'], age['face']))
    try:
        parts = jeu.assemble(outfit, 'h', age['sliders'] + [age['fatness']], 0, proportions(age, stance))[0]
    finally:
        jeu.morceau = plain
    low, high = min(m['v'][:, 1].min() for m in parts), parts[0]['v'][:, 1].max()
    c, s = np.cos(np.radians(yaw)), np.sin(np.radians(yaw))
    M = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    return [dict(m, v=(m['v'] - [0, low, 0]) * age['height'] / (high - low) @ M.T + [x, 0, 0], n=m['n'] @ M.T) for m in parts]


WHITE, KHAKI, NAVY, DARK = (1, 1, 1), (.62, .52, .34), (.13, .18, .36), (.16, .17, .19)
SHIRT, SHORT, SKIRT = 'h/male_tshirt_white', 'h/male_shorts_black_cotton', 'f/jupe'
CLOGS, TRAINERS = ('h/claquettes', 'h_chaussures_1', DARK), ('h/male_shoe_low_white.001', 'h_chaussures_2', WHITE)


def scene():
    shoes = (TRAINERS[0], TRAINERS[1], DARK)
    return (person('enfant', dress((SHIRT, 'h_haut_0', (.98, .8, .25)), (SHORT, 'h_bas_4', NAVY), CLOGS, 'Hair_VeryShort', 1), 1.75, 12)
            + person('enfant', dress((SHIRT, 'h_haut_0', (.12, .55, .55)), (SKIRT, 'f_bas_2', NAVY), CLOGS, 'HairPigtails', 0), 1.05, -8)
            + person('enfant', dress((SHIRT, 'h_haut_8', KHAKI), (SHORT, 'h_bas_4', KHAKI), shoes, 'afro_court', 2), .35, 10)
            + person('enfant', dress((SHIRT, 'h_haut_8', WHITE), (SKIRT, 'f_bas_8', NAVY), shoes, 'nattes', 1), -.35, -10)
            + person('ado', dress((SHIRT, 'h_haut_1', WHITE), ('h/male_sportpants_grey', 'h_bas_0', WHITE), TRAINERS, 'Hair_VeryShort', 1), -1.05, 8)
            + person('ado', dress((SHIRT, 'h_haut_8', WHITE), (SKIRT, 'f_bas_8', NAVY), shoes, 'tresses_carre', 0), -1.75, -8))


if __name__ == '__main__':
    folder = sys.argv[1] + '/'
    os.makedirs(folder, exist_ok=True)
    parts = scene()
    rendu(parts, 1600, 800, (0, .95, 8.5), (0, .80, 0), fov=13)[0].save(folder + 'apercu.png')
    np.savez(folder + 'scene.npz', count=len(parts), **{f'{key}{i}': np.array(m[key]) for i, m in enumerate(parts) for key in ('v', 'n', 't', 'uv', 'tex', 'c')},
             **{f'hair{i}': m.get('poil', False) for i, m in enumerate(parts)})
