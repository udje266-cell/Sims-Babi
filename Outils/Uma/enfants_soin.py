"""
Les enfants dans le style « Stylized Premium » : la peau (peau_jeune_soin.png, lot 1), puis les tissus et la robe d'école (lot 2, encore à l'essai).

    enfants_soin.py <sortie> [noms…]        # sortie : le dossier déjà rempli par soin.py et couturier.py
"""
import functools
import sys

import numpy as np
from PIL import Image

import couturier as c
import etoffes
import soin
import tailleur
import vestiaire as v

fb, SORTIE = c.fb, soin.OUT
C = v.C


def vichy(p, u, w, a='1f3a7a', pas=.022):
    x, y = (u / pas % 1 < .5) * 1., (w / pas % 1 < .5) * 1.
    k = (x + y)[..., None] / 2
    fil = .03 * np.sin(u * 2 * np.pi / .0016) * np.sin(w * 2 * np.pi / .0016)
    return np.array(C('f6f5f1')) * (1 - k) + np.array(C(a)) * k + fil[..., None]


def uni(p, u, w, a='1f2c55'):
    return np.ones(u.shape + (3,)) * np.array(C(a)) * (1 + .03 * v.grain(3, 1.2))[..., None]


def ligne(p, u, w, a='f2b53a', b='2f8f83', d='f7f1e2'):
    y = w % .12
    r = np.ones(u.shape + (3,)) * np.array(C(a))
    r[y < .040] = C(b)
    r[(y > .046) & (y < .054)] = C(d)
    return r


v.vichy, v.uni, v.ligne = vichy, uni, ligne


def pan(n, piece, mat, args=()):
    return c.im_pan(n, 'h', piece, mat, args)


def tee(n, mat, *args):
    return etoffes.tee(n, 'male_tshirt_white', lambda p: getattr(v, mat)(p, *v.patron(p)[:2], *args))


TAILLE = 1.185


def coupe_haut(nom):
    """Le haut de la robe d'école, ou le chemisier rentré dans la jupe : le tee-shirt, coupé à la taille."""
    m = fb.serre(tailleur.habit('male_tshirt_white', True))
    fond = TAILLE - (.010 if nom == 'robe_haut' else .045)
    m = fb.serre(tailleur.coupe(m, np.where(np.abs(m.v[:, 0]) < .30, m.v[:, 1] - fond, 1)))
    if nom == 'chemisier':
        # Rentré : le bas passe franchement sous la ceinture, pour qu'aucun jour ne se voie, même de loin.
        k = (np.clip((TAILLE + .010 - m.v[:, 1]) / .022, 0, 1) * (np.abs(m.v[:, 0]) < .30))[:, None]
        d = np.c_[m.v[:, 0], 0 * m.v[:, 0], m.v[:, 2] - c.CZ(m.v[:, 1])]
        m.v = m.v - d / (np.linalg.norm(d, axis=1, keepdims=True) + 1e-9) * k * .028
    m.nom = nom
    return raccord(m) if nom == 'robe_haut' else m


def raccord(m):
    """À la taille, les deux morceaux prennent la même lumière : la couture ne se voit plus."""
    k = (np.exp(-((m.v[:, 1] - TAILLE) / .035) ** 2) * (np.abs(m.v[:, 0]) < .30))[:, None]
    r = np.c_[m.v[:, 0], 0 * m.v[:, 0], (m.v[:, 2] - c.CZ(m.v[:, 1])) * 1.6]
    r /= np.linalg.norm(r, axis=1, keepdims=True) + 1e-9
    m.n = m.n * (1 - k) + r * k
    m.n /= np.linalg.norm(m.n, axis=1, keepdims=True) + 1e-9
    return m


# Le bas de la jupe du collège tombe à 11 cm au-dessus de la cheville, une fois l'élève à sa taille.
BAS = {'robe_bas': .47, 'jupe_ecole': .245}


@functools.lru_cache(None)
def etoffe(sexe, nom):
    T = c.Tissu(nom)
    if nom == 'robe_bas':
        c.pan(T, 'h', TAILLE, BAS[nom], .115, (.01, .01, .99, .99), c.coupe_a(coupe_haut('robe_haut'), TAILLE, .001), (12, .012), rangs=18, chute=.9)
    else:
        c.pan(T, 'h', TAILLE + .010, BAS[nom], .150, (.01, .01, .99, .99), c.coupe_a(coupe_haut('chemisier'), TAILLE + .010, .005), (10, .016), 1.12, 24, chute=.9)
    return T.ferme()


# Les toiles de couturier.py savent peindre ces deux jupes aussi.
c.tissu = etoffe


def morceau(nom):
    B = fb.corps(True)
    if nom in ('robe_haut', 'chemisier'):
        m = coupe_haut(nom)
        return fb.ecrit(m, soin.dossier('h/' + nom), [('corps', fb.dedans(fb.bouche(fb.couvert(B.v, B.n, m), B), B.v))])
    T = etoffe('h', nom)
    m = c.corpulence(T.morceau(c.OS, c.attache_bras(T.v, .18, 1.5)), T.v, 'h')
    if nom == 'robe_bas':
        m = raccord(m)
    torse = np.array(['Arm' not in x and 'Hand' not in x for x in B.os[:, 0]])
    return fb.ecrit(m, soin.dossier('h/' + nom), [('corps', torse & (B.v[:, 1] > BAS[nom] + .13) & (B.v[:, 1] < TAILLE - .02))])


def peau(nom):
    """La peau d'un jeune : celle des adultes, sans ombres de joues ni trait d'œil, avec des lèvres et un nez plus discrets."""
    a = np.asarray(Image.open(SORTIE + 'peau_soin_h.png').convert('RGB'), float)
    H, W = a.shape[:2]
    y, x = np.mgrid[0:H, 0:W]
    x, y = (x + .5) / W * 900, (y + .5) / H * 450
    ton = np.median(a[(np.abs(x - 225) < 25) & (np.abs(y - 120) < 12)], 0)
    k = np.zeros((H, W))
    for cx, cy, rx, ry, f in ((115, 332, 70, 50, .95), (335, 332, 70, 50, .95), (225, 349, 40, 14, .9), (225, 304, 52, 20, .42),
                              (225, 250, 34, 38, .45), (169, 212, 48, 34, .62), (280, 212, 48, 34, .62)):
        k = np.maximum(k, np.clip(1.7 - 1.7 * np.hypot((x - cx) / rx, (y - cy) / ry), 0, 1) * f)
    r = a + (ton - a) * k[..., None]
    # Des joues un peu plus chaudes.
    for cx in (125, 325):
        g = .10 * np.exp(-((x - cx) / 38) ** 2 - ((y - 275) / 26) ** 2)[..., None]
        r = r * (1 - g) + np.array([214, 104, 84]) * g
    Image.fromarray(r.clip(0, 255).round().astype('uint8')).save(SORTIE + nom + '.png')


TOUT = {
    'peau_jeune_soin': (peau,),
    'robe_haut': (morceau,), 'robe_bas': (morceau,), 'chemisier': (morceau,), 'jupe_ecole': (morceau,),
    'e_v_tee_vichy': (tee, 'vichy'), 'e_v_tee_rayures': (tee, 'ligne'), 'e_v_tee_palmes': (tee, 'feuillage', 'f4ead0', 'c23b2e', '1d6b4f', '17233f'),
    'e_v_robe_vichy': (pan, 'robe_bas', 'vichy'), 'e_v_robe_palmes': (pan, 'robe_bas', 'feuillage', ('f4ead0', 'c23b2e', '1d6b4f', '17233f')), 'e_v_jupe_marine': (pan, 'jupe_ecole', 'uni'),
}


def fait(nom):
    f, *a = TOUT[nom]
    f(nom, *a)
    return nom


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    voulu = sys.argv[2:] or list(TOUT)
    c.enveloppe('h', False), fb.peau(True)
    with ProcessPoolExecutor(3) as x:
        for lot in ([n for n in voulu if TOUT[n][0] is morceau], [n for n in voulu if TOUT[n][0] is not morceau]):
            for n in x.map(fait, lot):
                print(n, flush=True)
    print('FINI')
