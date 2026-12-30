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


def pois(p, u, w, a='f0b429', b='fff6e0', pas=.034):
    j = np.floor(w / pas)
    x, y = (u / pas + .5 * (j % 2)) % 1 - .5, w / pas - j - .5
    k = np.clip((.24 - np.hypot(x, y)) * pas / .0009, 0, 1)[..., None]
    return np.array(C(a)) * (1 - k) + np.array(C(b)) * k


def raglan(p, u, w, corps='f4f1ea', manches='c8402e'):
    """Le corps d'une couleur ; les manches et le tour de l'épaule d'une autre."""
    # Sous l'aisselle, le flanc reste de la couleur du corps.
    k = np.clip((p.ax - (.150 + .16 * np.clip(1.44 - p.y, -.1, .3))) / .002, 0, 1) * (v.patron(p)[2] | (p.y > 1.375))
    k = k[..., None]
    return np.array(C(corps)) * (1 - k) + np.array(C(manches)) * k


def maillot(p, u, w):
    """Maillot de foot de quartier : orange, bandes blanches et vertes aux flancs, un numéro."""
    r = np.ones(u.shape + (3,)) * np.array(C('ef7d1a'))
    e = np.where(p.y < 1.30, np.abs(p.z + .02), 1)
    r[(e < .030) & (p.ax > .10)] = C('f7f4ec')
    r[(e < .016) & (p.ax > .10)] = C('1f8a4c')
    return v.appose(p, r, 'huit', 0, 1.405, .80)


def etoile(p, u, w, fond='2a4a8c'):
    return v.appose(p, np.ones(u.shape + (3,)) * np.array(C(fond)), 'etoile', 0, 1.415, .17)


def marque(p, u, w, logo, fond, large=.17, couleur=None):
    """Un logo de marque, plus haut que chez l'adulte : le torse d'un enfant est plus court."""
    return v.appose(p, np.ones(u.shape + (3,)) * np.array(C(fond)), logo, 0, 1.415, large, couleur)


for f_ in (vichy, uni, ligne, pois, raglan, maillot, etoile, marque):
    setattr(v, f_.__name__, f_)


def pan(n, piece, mat, args=()):
    return c.im_pan(n, 'h', piece, mat, args)


def tee(n, mat, *args):
    return etoffes.tee(n, 'male_tshirt_white', lambda p: getattr(v, mat)(p, *v.patron(p)[:2], *args))


def short(n, genre):
    """Le short en jean, délavé devant, ou celui de sport à deux bandes."""
    p = etoffes.Piece('male_shorts_black_cotton', 'short')
    if genre == 'jean':
        r = np.ones(p.x.shape + (3,)) * np.array(C('4a6c96'))
        r = r + (np.array(C('86a3c2')) - r) * (.55 * np.exp(-((p.ax - .10) / .05) ** 2) * p.devant)[..., None] + .05 * v.grain(5, 1.)[..., None]
    else:
        r = np.ones(p.x.shape + (3,)) * np.array(C('1c2a4a'))
        e = np.where(np.abs(p.P[..., 3]) > .55, np.abs(np.abs(p.z + .01) - .014), 1)
        r[e < .006] = C('f5f2ea')
    return etoffes.short(n, 'male_shorts_black_cotton', r, genre == 'sport')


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
BAS = {'robe_bas': .47, 'jupe_ecole': .245, 'jupe_jour': .40}


@functools.lru_cache(None)
def etoffe(sexe, nom):
    T = c.Tissu(nom)
    if nom == 'robe_bas':
        c.pan(T, 'h', TAILLE, BAS[nom], .115, (.01, .01, .99, .99), c.coupe_a(coupe_haut('robe_haut'), TAILLE, .001), (12, .012), rangs=18, chute=.9)
    else:
        c.pan(T, 'h', TAILLE + .010, BAS[nom], .150 if nom == 'jupe_ecole' else .125, (.01, .01, .99, .99), c.coupe_a(coupe_haut('chemisier'), TAILLE + .010, .005), (10, .016), 1.12, 24, chute=.9)
    return T.ferme()


# Les toiles de couturier.py savent peindre ces deux jupes aussi.
c.tissu = etoffe


def morceau(nom):
    B = fb.corps(True)
    if nom in ('robe_haut', 'chemisier'):
        m = coupe_haut(nom)
        return fb.ecrit(m, soin.dossier('h/' + nom), [('corps', fb.dedans(fb.bouche(fb.couvert(B.v, B.n, m), B), B.v))])
    T = etoffe('h', nom)
    m = c.corpulence(T.morceau(c.OS, c.attache_bras(T.v, .18, 1.5, (.86, .42) if nom == 'jupe_jour' else (.70, .22))), T.v, 'h')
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
    'robe_haut': (morceau,), 'robe_bas': (morceau,), 'chemisier': (morceau,), 'jupe_ecole': (morceau,), 'jupe_jour': (morceau,),
    'e_v_tee_vichy': (tee, 'vichy'), 'e_v_tee_rayures': (tee, 'ligne'), 'e_v_tee_palmes': (tee, 'feuillage', 'f4ead0', 'c23b2e', '1d6b4f', '17233f'),
    'e_v_robe_vichy': (pan, 'robe_bas', 'vichy'), 'e_v_robe_palmes': (pan, 'robe_bas', 'feuillage', ('f4ead0', 'c23b2e', '1d6b4f', '17233f')), 'e_v_jupe_marine': (pan, 'jupe_ecole', 'uni'),
    'e_v_tee_raglan': (tee, 'raglan'), 'e_v_tee_maillot': (tee, 'maillot'), 'e_v_tee_etoile': (tee, 'etoile'),
    'e_v_tee_niake': (tee, 'marque', 'niake', '2f8f83', .15, 'f7f4ec'), 'e_v_tee_balance': (tee, 'marque', 'balance', '26272b'), 'e_v_tee_adidou': (tee, 'marque', 'adidou', 'c8402e', .19, 'f7f4ec'),
    'e_v_tee_pois': (tee, 'pois'), 'e_v_robe_pois': (pan, 'robe_bas', 'pois'), 'e_v_tee_soleils': (tee, 'soleils'), 'e_v_robe_soleils': (pan, 'robe_bas', 'soleils'),
    'e_v_jupe_baoule': (pan, 'jupe_jour', 'baoule'), 'e_v_jupe_jean': (pan, 'jupe_jour', 'uni', ('3d5f8a',)), 'e_v_jupe_soleils': (pan, 'jupe_jour', 'soleils', ('8c2f39', 'f2a51f', '1d6b4f')),
    'e_v_short_jean': (short, 'jean'), 'e_v_short_sport': (short, 'sport'),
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
