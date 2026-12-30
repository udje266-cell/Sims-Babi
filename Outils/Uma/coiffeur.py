"""Lot 5 et 6 du nouveau style : coiffures et accessoires, dessinés ici.

Usage : UMA=<dossier d'UMA> python3 coiffeur.py <dossier de sortie> [noms…]   (« rien » : seulement les listes et les images)
À lancer après soin.py (planche des cheveux) et tailleur.py (tenues.txt).
Les cheveux crépus partent tous de la même surface : le vrai crâne, lu rayon par rayon. Une tresse le longe, puis tombe sans jamais entrer dans le corps.
"""
import functools
import os
import sys

# Chaque processus calcule seul : des fils en plus se bloquent entre eux.
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')

import numpy as np
from PIL import Image

import fabrique as fb
import soin
import tresses
from tissus import C, flou

O = tresses.TETE
# Cases ajoutées dans la planche des cheveux (gauche, haut, côté).
CASES = dict(ras=(1, .75, .25), torsade=(1.25, .75, .25), lock=(1.25, 0, .25), tire=(1.25, .25, .125), vague=(1.375, .25, .125), tresse=(1, .5, .25))
fb.PLACE_POILS.update(CASES)
POILS, ACC = 'poils_soin', 'accessoires'


# --- Le crâne ---------------------------------------------------------------

@functools.lru_cache(None)
def tete():
    """Triangles de la tête et du cou, et le bord de la chevelure."""
    v, _, _, s = tresses.crane()
    T = s.lod(0)
    b = fb.corps(False)
    f = b.niv[0]
    f = f[(b.v[f][:, :, 1] > 1.70).all(1)]
    return v[T], b.v[f]


def rayons(d, tri, centre=O):
    """Distance du centre à la surface, la plus lointaine, dans chaque direction ; 0 si rien."""
    # Une direction qui traverse un triangle est une somme positive de ses trois sommets.
    M = np.swapaxes(tri - centre, 1, 2)
    M = M[np.abs(np.linalg.det(M)) > 1e-12]
    r = np.zeros(len(d))
    if len(M):
        I = np.linalg.inv(M)
        for i in range(0, len(d), 4000):
            c = np.einsum('tij,dj->dti', I, d[i:i + 4000], optimize=True)
            t = c.sum(2)
            r[i:i + 4000] = np.where((c.min(2) > -1e-3 * np.abs(t)) & (t > 1e-9), 1 / np.where(t > 1e-9, t, 1), 0).max(1)
    return r


def sur(d, dehors=0.):
    """Le point de la tête dans une direction, et s'il porte des cheveux."""
    d = d / np.linalg.norm(d, axis=-1, keepdims=True)
    f = d.reshape(-1, 3)
    c, p = tete()
    a = rayons(f, c)
    b = rayons(f, p[(p[:, :, 1] > 1.74).all(1)])
    r = np.where(a > 0, a, b)
    # Sous le menton et la nuque, le rayon ne touche plus rien : on garde la largeur du cou.
    r = np.where(r > .03, r, .085)
    return (O + f * (r + dehors)[:, None] if np.ndim(dehors) else O + f * (r[:, None] + dehors)).reshape(d.shape), (a > 0).reshape(d.shape[:-1])


SOMMET = np.array([0, .90, -.43])


def polaire(phi, psi, pole=SOMMET):
    """Direction à l'angle psi du sommet de la tête, vers phi (0 devant, positif à droite de l'image)."""
    p = pole / np.linalg.norm(pole)
    a = np.array([0, 0, 1.]) - p * p[2]
    a /= np.linalg.norm(a)
    b = np.array([1., 0, 0])
    return np.cos(psi)[..., None] * p + np.sin(psi)[..., None] * (np.cos(phi)[..., None] * a + np.sin(phi)[..., None] * b)


@functools.lru_cache(None)
def lisiere():
    """Où finit la chevelure dans chaque direction, en angle depuis le sommet ; le trou de l'oreille n'en est pas une."""
    phi = np.linspace(-np.pi, np.pi, 145)
    psi = np.linspace(.5, 2.35, 160)
    g = polaire(phi[:, None] * np.ones(160), np.ones((145, 1)) * psi)
    _, k = sur(g)
    fin = np.array([psi[np.nonzero(~l)[0][0] - 1] if (~l).any() and np.nonzero(~l)[0][0] else psi[-1] for l in k])
    for _ in range(3):
        fin = np.convolve(np.r_[fin[-2], fin, fin[1]], [.25, .5, .25], 'valid')
    return phi, fin


def bord(phi):
    a, b = lisiere()
    return np.interp((phi + np.pi) % (2 * np.pi) - np.pi, a, b)


def lisse_axe(n):
    return n / (np.linalg.norm(n, axis=-1, keepdims=True) + 1e-12)


# --- Morceaux ---------------------------------------------------------------

def morceau(nom, v, n, uv, T, niveau, case, planche_=None):
    """Une pièce pour un ou plusieurs niveaux de détail ; portée par la tête, puis par le cou et le dos."""
    v = np.asarray(v, float)
    y = v[:, 1]
    os_ = np.array([['Head', 'Neck', 'Spine1', 'Hips']] * len(v), object)
    a, b = np.clip((y - 1.66) / .10, 0, 1), np.clip((1.62 - y) / .14, 0, 1)
    if case not in ('tresse', 'torsade', 'lock'):
        a = np.ones(len(v))
    w = np.c_[a, (1 - a) * (1 - b), (1 - a) * b, 0 * a]
    L = [np.zeros((0, 3), int)] * 3
    for k in np.atleast_1d(niveau):
        L[k] = np.asarray(T)
    uv = np.asarray(uv, float)
    return fb.Morceau(nom, v, np.asarray(n, float), planche_(uv) if planche_ else fb.planche(uv, fb.PLACE_POILS[case]), os_, w, L)


def grille(phi, psi, dehors, uv, nom, niveau, case, pole=SOMMET, panneau=None, planche_=None, ferme=True):
    """Une nappe tendue sur le crâne. psi et dehors : rangs × tours. Chaque panneau a ses propres sommets, pour que l'image s'y répète."""
    R, K = psi.shape
    p, _ = sur(polaire(np.broadcast_to(phi, psi.shape), psi, pole))
    d = lisse_axe(p - O)
    p = p + d * dehors[..., None]
    du = np.gradient(p, axis=1)
    if np.isclose(abs(phi[-1] - phi[0]), 2 * np.pi):
        du[:, 0] = du[:, -1] = p[:, 1] - p[:, -2]
    n = np.cross(du, np.gradient(p, axis=0))
    n = lisse_axe(n)
    n *= np.sign((n * d).sum(-1, keepdims=True) + 1e-9)
    n = np.where(np.isfinite(n) & (np.linalg.norm(n, axis=-1, keepdims=True) > .5), n, d)
    n = lisse_axe(n * .7 + d * .3)
    n[0] = lisse_axe(n[0].mean(0))
    V, N, U, T = [], [], [], []
    panneau = panneau or K - 1
    for s in range(0, K - 1, panneau):
        e = min(s + panneau, K - 1)
        o = len(V) * 1
        o = sum(len(q) for q in V)
        V.append(p[:, s:e + 1].reshape(-1, 3))
        N.append(n[:, s:e + 1].reshape(-1, 3))
        U.append(uv(s, e).reshape(-1, 2))
        w = e - s + 1
        for i in range(R - 1):
            for j in range(w - 1):
                a = o + i * w + j
                T += [(a, a + w, a + 1), (a + 1, a + w, a + w + 1)]
    V, N, T = np.concatenate(V), np.concatenate(N), np.array(T)
    f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    retourne = (f * N[T[:, 0]]).sum(1) < 0
    T[retourne] = T[retourne][:, ::-1]
    return morceau(nom, V, N, np.concatenate(U), T, niveau, case, planche_)


def ras(nom, densite, rep=8, ecart=.0022):
    """Cheveux coupés à ras : des points de plus en plus serrés. densite(point, distance au bord) entre 0 et 1."""
    L = []
    for k, (tours, rangs) in enumerate(((48, 12), (32, 9), (16, 6))):
        phi = np.linspace(-np.pi, np.pi, tours + 1)
        t = np.linspace(0, 1, rangs)[:, None] ** .8
        fin = bord(phi)[None] - .004
        psi = t * fin
        p, _ = sur(polaire(np.broadcast_to(phi, psi.shape), psi))
        q = np.clip(densite(p, (fin - psi) * .105), 0, 1)
        pas = tours // rep
        f = lambda s, e, q=q, rangs=rangs: np.stack([np.broadcast_to(np.linspace(.01, .99, e - s + 1), (rangs, e - s + 1)), q[:, s:e + 1]], -1)
        L.append(grille(phi, psi, np.full(psi.shape, ecart + .0012 * k), f, nom, k, 'ras', panneau=pas))
    return L


def nappe(nom, epaisseur, case, rep=6, haut=3, retrait=.0, uv=None, finesse=((48, 14), (30, 9), (14, 6)), pole=SOMMET, fin=None):
    """Une épaisseur pleine de cheveux. epaisseur(point, distance au bord) en mètres."""
    L = []
    for k, (tours, rangs) in enumerate(finesse):
        phi = np.linspace(-np.pi, np.pi, tours + 1)
        t = np.linspace(0, 1, rangs)[:, None] ** .8
        b = (bord(phi) if fin is None else fin(phi))[None] - retrait / .105
        psi = t * b
        p, _ = sur(polaire(np.broadcast_to(phi, psi.shape), psi, pole))
        z = epaisseur(p, (b - psi) * .105)
        pas = max(tours // rep, 1)
        # En hauteur, l'image fait l'aller et le retour : pas de couture.
        w = np.abs((t * haut + 1) % 2 - 1) if uv is None else uv(t)
        f = lambda s, e, w=w, rangs=rangs: np.stack([np.broadcast_to(np.linspace(.01, .99, e - s + 1), (rangs, e - s + 1)), np.broadcast_to(w * .98 + .01, (rangs, e - s + 1))], -1)
        L.append(grille(phi, psi, z, f, nom, k, case, panneau=pas, pole=pole))
    return L


def touffes(nom, m, hauteur, nombre, graine=3, ecart=.22):
    """Des boucles dressées sur une masse, deux petites cartes croisées par racine."""
    g = np.random.default_rng(graine)
    L = []
    T = m.niv[0]
    aire = np.linalg.norm(np.cross(m.v[T[:, 1]] - m.v[T[:, 0]], m.v[T[:, 2]] - m.v[T[:, 0]]), axis=1)
    H = hauteur(m.v)
    aire = aire * (H[T].mean(1) > .0012)
    for niveau, z in enumerate(nombre):
        if not z:
            continue
        c = g.choice(len(T), z, p=aire / aire.sum())
        w = g.dirichlet([1, 1, 1], z)
        base = (m.v[T[c]] * w[..., None]).sum(1)
        axe = lisse_axe((m.n[T[c]] * w[..., None]).sum(1) + g.normal(size=(z, 3)) * ecart)
        h = (H[T[c]] * w).sum(1) * g.uniform(.75, 1.35, z) * (1, 1.15, 1.8)[niveau]
        t = lisse_axe(np.cross(axe, g.normal(size=(z, 3))))
        V, N, U, F = [], [], [], []
        case = g.integers(0, 3, z)
        for i in range(z):
            for q in ((t[i], np.cross(axe[i], t[i])) if niveau < 2 else (t[i],)):
                o = len(V)
                b, l, s = base[i] - axe[i] * h[i] * .35, h[i] * .75, axe[i] * h[i] * 1.35
                V += [b - q * l, b + q * l, b + q * l + s, b - q * l + s]
                N += [axe[i]] * 4
                x, y = [(.5, .5), (0, 0), (.5, 0)][case[i]]
                U += [(x + .01, y + .01), (x + .49, y + .01), (x + .49, y + .49), (x + .01, y + .49)]
                F += [(o, o + 1, o + 2), (o, o + 2, o + 3)]
        L.append(morceau(nom, V, N, U, F, niveau, 'crepu'))
    return L


def boule(nom, centre, r, aplati=.85, graine=1, nombre=(260, 150, 40)):
    """Une boule crépue : une masse bosselée et ses boucles."""
    centre = np.array(centre, float)
    g = np.random.default_rng(graine)
    o, ph = g.normal(size=(12, 3)) * 2.6, g.uniform(0, 6.28, 12)
    L = []
    for k, (a, b) in enumerate(((18, 11), (12, 8), (8, 5))):
        u, w = np.meshgrid(np.linspace(0, 2 * np.pi, a + 1), np.linspace(0, np.pi, b))
        d = np.stack([np.sin(w) * np.cos(u), np.cos(w), np.sin(w) * np.sin(u)], -1).reshape(-1, 3)
        s = 1 + .035 * np.sin(d @ o.T + ph).sum(1) / 12 ** .5
        v = centre + d * [1, aplati, 1] * (r * s)[:, None]
        n = lisse_axe(d / [1, aplati, 1])
        T = np.array([q for i in range(b - 1) for j in range(a) for A in [i * (a + 1) + j] for q in ((A, A + 1, A + a + 1), (A + 1, A + a + 2, A + a + 1))])
        m = np.abs(np.stack([(u / np.pi * 2 + 1) % 2 - 1, (w / np.pi * 2 + 1) % 2 - 1], -1)).reshape(-1, 2)
        L.append(morceau(nom, v, n, (m * .94 + .03) * .5 + [0, .5], T, k, 'crepu'))
    return L + touffes(nom, L[0], lambda v: np.full(len(v), .013 if r > .04 else .009), nombre, graine)


# --- Tresses, vanilles et locks ---------------------------------------------

def tube(nom, chemins, r, cotes, niveau, case, tours=2., bout=.75, r0=1.):
    """Des tresses rondes. L'image se répète tous les deux anneaux, sur des sommets dédoublés."""
    V, N, U, T = [], [], [], []
    o = 0
    c = np.linspace(0, 2 * np.pi, cotes + 1)
    for L in chemins:
        n = len(L)
        t = lisse_axe(np.gradient(L, axis=0))
        a = lisse_axe(np.cross(t, L - O))
        b = np.cross(t, a)
        s = np.linspace(0, 1, n)
        q = r * np.where(s < .12, r0 + (1 - r0) * s / .12, 1) * (1 - (1 - bout) * s)
        q[-1] *= .55
        m = np.cos(c)[None, :, None] * a[:, None] + np.sin(c)[None, :, None] * b[:, None]
        v = L[:, None] + m * q[:, None, None]
        for i in range(0, n - 1, 2):
            e = min(i + 2, n - 1)
            z = v[i:e + 1].reshape(-1, 3)
            V.append(z)
            N.append(m[i:e + 1].reshape(-1, 3))
            h = np.arange(e - i + 1) * tours / 4
            U.append(np.stack(np.meshgrid(np.linspace(.005, .995, cotes + 1), h * .998 + .001), -1).reshape(-1, 2))
            for j in range(e - i):
                for k in range(cotes):
                    A = o + j * (cotes + 1) + k
                    T += [(A, A + 1, A + cotes + 1), (A + 1, A + cotes + 2, A + cotes + 1)]
            o += len(z)
    V, N, T = np.concatenate(V), np.concatenate(N), np.array(T)
    f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    k = (f * N[T[:, 0]]).sum(1) < 0
    T[k] = T[k][:, ::-1]
    return morceau(nom, V, N, np.concatenate(U), T, niveau, case)


@functools.lru_cache(None)
def buste():
    """Triangles du buste, vus depuis l'axe du corps, pour savoir où commence la peau."""
    L = []
    for h in (False, True):
        b = fb.corps(h)
        f = b.niv[0]
        c = b.v[f]
        L.append(c[(c[..., 1] > 1.25).all(1) & (c[..., 1] < 1.80).all(1) & (np.abs(c[..., 0]) < .30).all(1)])
    return np.concatenate(L)


def tour_du_corps(phi, y):
    """Rayon du cou ou du buste à cette hauteur, dans une direction horizontale depuis l'axe (0, -.045)."""
    tri = buste()
    r = np.zeros(len(phi))
    for i, (a, h) in enumerate(zip(phi, y)):
        k = (tri[..., 1].min(1) <= h) & (tri[..., 1].max(1) >= h)
        q = rayons(np.array([[np.sin(a), 0, np.cos(a)]]), tri[k], np.array([0, h, -.045])) if k.any() else [0]
        r[i] = q[0]
    return r


@functools.lru_cache(None)
def gabarit():
    """Le même rayon, tabulé : 49 directions, 33 hauteurs."""
    a, h = np.linspace(-np.pi, np.pi, 49), np.linspace(1.30, 1.76, 33)
    A, H = np.meshgrid(a, h, indexing='ij')
    return a, h, tour_du_corps(A.ravel(), H.ravel()).reshape(A.shape)


def corps_en(phi, y):
    a, h, R = gabarit()
    i = np.clip((phi - a[0]) / (a[1] - a[0]), 0, 47.999)
    j = np.clip((y - h[0]) / (h[1] - h[0]), 0, 31.999)
    I, J = i.astype(int), j.astype(int)
    i, j = i - I, j - J
    return (R[I, J] * (1 - i) + R[I + 1, J] * i) * (1 - j) + (R[I, J + 1] * (1 - i) + R[I + 1, J + 1] * i) * j


def racines(pas, graine=1, marge=.004):
    """Des racines bien réparties sous la lisière."""
    g = np.random.default_rng(graine)
    P = []
    phi, psi = g.uniform(-np.pi, np.pi, 6000), np.arccos(g.uniform(-.7, 1, 6000))
    k = psi < bord(phi) - marge / .105
    p, _ = sur(polaire(phi[k], psi[k]))
    for q in p:
        if all(np.linalg.norm(q - z) > pas for z in P):
            P.append(q)
    return np.array(P)


def tombent(R, long, k, graine=1, gonfle=.024, ouvert=1.40, devant=.35, vetement=.040, creux=0.):
    """Chaque mèche longe le crâne vers l'arrière ou le côté, puis pend tout autour de la nuque : plus de raie ouverte derrière."""
    g = np.random.default_rng(graine)
    if long < .40:
        vetement += .012
    d = lisse_axe(R - O)
    a0 = np.arctan2(d[:, 0], d[:, 2])
    b0 = np.arccos(d[:, 1])
    cote = np.where(np.abs(a0) < .02, np.where(g.random(len(R)) < .5, -1, 1), np.sign(a0))
    # On range les mèches par angle, pour que le rideau soit régulier de tempe à tempe.
    rang = np.argsort(np.argsort(np.abs(a0))) / max(len(R) - 1, 1)
    ah = cote * (ouvert + (np.pi - ouvert) * (.35 * rang + .65 * np.abs(a0) / np.pi))
    fin = 1.88
    sorties = []
    for i in range(len(R)):
        n = 16
        t = np.linspace(0, 1, n)
        b = b0[i] + (max(fin, b0[i] + .05) - b0[i]) * t
        w = np.clip(t * 1.7, 0, 1)
        w = w * w * (3 - 2 * w)
        a = a0[i] + (ah[i] - a0[i]) * w
        D = np.c_[np.sin(a) * np.sin(b), np.cos(b), np.cos(a) * np.sin(b)]
        dessus = .003 + gonfle * np.clip(1 - b0[i] / 1.75, 0, 1) + .003 * (i % 3)
        p, _ = sur(D, np.zeros(n) + .004 + (dessus - .004) * np.clip(t * 3, 0, 1))
        L = list(p)
        vers = 1 if long < .40 and abs(ah[i]) < 1.40 + devant * g.random() else -1
        total = np.linalg.norm(np.diff(p, axis=0), axis=1).sum()
        but = long * g.uniform(.93, 1.05)
        q = p[-1].copy()
        while total < but:
            s = .015
            q = q + [0, -s, 0]
            x, z = q[0], q[2] + .045
            if q[1] < 1.70:
                # À l'épaule, on passe devant ou derrière.
                if abs(x) > .05:
                    z += vers * .010
                    x *= .985
            f, r = np.arctan2(x, z), np.hypot(x, z)
            if long > .30 and q[1] < 1.76:
                # Au-dessus de l'épaule, la mèche file dans le dos : sinon elle réapparaît sur la manche.
                f = np.sign(f) * (max(abs(f), min(2.35, abs(f) + .16)) if vers < 0 else min(abs(f), max(.75, abs(f) - .16)))
            mini = corps_en(np.array([f]), np.array([min(q[1], 1.755)]))[0] + (vetement if q[1] < 1.62 else .006 + (vetement - .006) * np.clip((1.72 - q[1]) / .10, 0, 1)) + .5 * (dessus - .003)
            r = max(r * .994, mini + creux)
            if vers < 0 and q[1] < 1.67 and abs(x) > .085:
                x *= .88
            q = np.array([np.sin(f) * r, q[1], np.cos(f) * r - .045])
            pas = np.linalg.norm(q - L[-1])
            if pas > .05:
                q = L[-1] + (q - L[-1]) * .05 / pas
            total += np.linalg.norm(q - L[-1])
            L.append(q)
            if long < .24 and q[1] < 1.720 + .012 * g.random():
                break
            if vers > 0 and q[1] < 1.50:
                break
        L = np.array(L)
        for _ in range(3):
            L[1:-1] = (L[:-2] + 2 * L[1:-1] + L[2:]) / 4
        sorties.append(L)
    return sorties


def pas_egaux(L, k):
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]
    t = np.linspace(0, s[-1], k)
    return np.stack([np.interp(t, s, L[:, i]) for i in range(3)], 1)


def meches(nom, chemins, r, case, finesse, tours=2., bout=.75):
    return [tube(nom, [pas_egaux(L, n) for L in chemins], r * (1, 1.05, 1.25)[k], c, k, case, tours * (finesse[0][0] - 1) / (n - 1), bout) for k, (n, c) in enumerate(finesse)]


def fond(nom, plein=1.):
    """Le cuir chevelu entre les tresses : sombre au milieu, fondu au bord du front."""
    return ras(nom, lambda p, d: plein * np.clip(.15 + d / .010, 0, 1))


def rangees(n=11, k=26, vers=None):
    """Nattes collées du front à la nuque, couchées sur le crâne."""
    out = []
    for i, a in enumerate(np.linspace(-1.36, 1.36, n)):
        b = np.linspace(.25, 2.75, 220)
        d = np.stack([np.sin(a) * np.sin(b), np.cos(a) * np.sin(b), np.cos(b)], 1)
        p, c = sur(d)
        j = np.nonzero(c)[0]
        if len(j) < 20:
            continue
        # Le plus long passage sous les cheveux, sans l'oreille.
        z = np.split(j, np.nonzero(np.diff(j) > 6)[0] + 1)
        j = max(z, key=len)
        out.append(pas_egaux(p[j[0]:j[-1] + 1] + lisse_axe(p[j[0]:j[-1] + 1] - O) * .0045, k))
    return out


def vers_le_haut(pole, n=16, k=16, arret=.26):
    """Nattes collées qui montent toutes vers le même point."""
    out = []
    for f in np.linspace(-np.pi, np.pi, n, endpoint=False) + np.pi / n:
        b = np.linspace(2.3, arret, 200)
        d = polaire(np.full(200, f), b, np.array(pole, float))
        p, c = sur(d)
        j = np.nonzero(c)[0]
        # On part de la lisière du côté du visage ou de la nuque.
        z = np.split(j, np.nonzero(np.diff(j) > 8)[0] + 1)[-1]
        out.append(pas_egaux(p[z[0]:] + lisse_axe(p[z[0]:] - O) * .0045, k))
    return out


# --- Perles, métal, tissu : la planche des accessoires -------------------------

COULEURS = ['ivoire', 'or', 'noir', 'corail', 'bleu', 'vert', 'cauri', 'verre', 'cuir', 'cadran', 'argent', 'paille', 'rouge', 'nuit', 'bois', 'ambre']
CARRE = {n: (.5 + (i % 4) * .125, .5 + (i // 4) * .0625, .125, .0625) for i, n in enumerate(COULEURS)}
CARRE.update(soleils=(0, 0, .5, .5), baoule=(.5, 0, .5, .5), kita=(0, .5, .5, .5), niake=(.5, .75, .25, .125), adidou=(.75, .75, .25, .125), tricot=(.5, .875, .25, .125), osier=(.75, .875, .25, .125))


def sur_planche(case):
    x, y, l, h = CARRE[case]
    m = .003
    return lambda uv: np.c_[x + m + np.clip(uv[:, 0], 0, 1) * (l - 2 * m), 1 - (y + m + (1 - np.clip(uv[:, 1], 0, 1)) * (h - 2 * m))]


def objet(nom, v, n, uv, T, niveau, case):
    return morceau(nom, v, n, uv, T, niveau, 'objet', sur_planche(case))


def perle(nom, p, axe, r, l, case, niveaux=((6, 3), (5, 3), (4, 2))):
    """Une perle, un cauri ou un tonnelet, couché sur son axe."""
    axe = lisse_axe(np.array(axe, float))
    a = lisse_axe(np.cross(axe, [.31, .2, .93]))
    b = np.cross(axe, a)
    L = []
    for k, (c, h) in enumerate(niveaux):
        u, w = np.meshgrid(np.linspace(0, 2 * np.pi, c + 1), np.linspace(0, np.pi, h + 1))
        s = np.sin(w)[..., None] * (np.cos(u)[..., None] * a + np.sin(u)[..., None] * b)
        n = s + np.cos(w)[..., None] * axe
        v = np.asarray(p) + s * r + np.cos(w)[..., None] * axe * l / 2
        T = [q for i in range(h) for j in range(c) for A in [i * (c + 1) + j] for q in ((A, A + 1, A + c + 1), (A + 1, A + c + 2, A + c + 1))]
        T = oriente(v.reshape(-1, 3), n.reshape(-1, 3), np.array(T))
        L.append(objet(nom, v.reshape(-1, 3), n.reshape(-1, 3), np.stack([u / (2 * np.pi), w / np.pi], -1).reshape(-1, 2), T, k, case))
    return L


def oriente(v, n, T):
    f = np.cross(v[T[:, 1]] - v[T[:, 0]], v[T[:, 2]] - v[T[:, 0]])
    k = (f * (n[T].sum(1))).sum(1) < 0
    T = T.copy()
    T[k] = T[k][:, ::-1]
    return T[np.linalg.norm(f, axis=1) > 1e-12]


def boudin(nom, L, r, case, ferme=True, niveaux=(8, 6, 4), pas=(1, 1, 2), rep=1., plat=1., vers=None):
    """Un cordon le long d'un chemin ; r peut varier ; plat < 1 l'écrase contre la surface."""
    S = []
    L, r = np.asarray(L, float), np.broadcast_to(r, len(L)).astype(float)
    for k, c in enumerate(niveaux):
        i = np.arange(0, len(L), pas[k])
        q, z = L[i], r[i]
        if ferme:
            q, z = np.r_[q, q[:1]], np.r_[z, z[:1]]
            t = lisse_axe(np.roll(q[:-1], -1, 0) - np.roll(q[:-1], 1, 0))
            t = np.r_[t, t[:1]]
        else:
            t = lisse_axe(np.gradient(q, axis=0))
        h = np.asarray(vers)[i] if vers is not None else q - (q[:-1].mean(0) if ferme else O)
        if vers is not None and ferme:
            h = np.r_[h, h[:1]]
        a = lisse_axe(h - t * (h * t).sum(1, keepdims=True))
        b = np.cross(t, a)
        w = np.linspace(0, 2 * np.pi, c + 1)
        m = np.cos(w)[None, :, None] * a[:, None] * plat + np.sin(w)[None, :, None] * b[:, None]
        n = lisse_axe(np.cos(w)[None, :, None] * a[:, None] + np.sin(w)[None, :, None] * b[:, None] * plat)
        v = q[:, None] + m * z[:, None, None]
        s = np.linspace(0, rep, len(q))
        s = 1 - np.abs(s % 2 - 1)
        uv = np.stack(np.broadcast_arrays(s[:, None], np.abs(w / np.pi - 1)[None]), -1)
        T = np.array([x for i in range(len(q) - 1) for j in range(c) for A in [i * (c + 1) + j] for x in ((A, A + 1, A + c + 1), (A + 1, A + c + 2, A + c + 1))])
        v, n = v.reshape(-1, 3), n.reshape(-1, 3)
        S.append(objet(nom, v, n, uv.reshape(-1, 2), oriente(v, n, T), k, case))
    return S


def coque_tissu(nom, limite, dehors, case, rep=(2, 2), pole=SOMMET, finesse=((40, 14), (26, 9), (14, 6))):
    """Un bonnet, une toque ou un foulard : une nappe d'étoffe qui dépasse la lisière. limite(phi) en angle."""
    L = []
    for k, (tours, rangs) in enumerate(finesse):
        phi = np.linspace(-np.pi, np.pi, tours + 1)
        t = np.linspace(0, 1, rangs)[:, None]
        psi = t * limite(phi)[None]
        z = dehors(np.broadcast_to(phi, psi.shape), np.broadcast_to(t, psi.shape))
        d = polaire(np.broadcast_to(phi, psi.shape), psi, pole)
        # À plat, vu du dessus : le motif reste entier au sommet.
        w = .5 + (psi / 2.2)[..., None] * np.stack([np.sin(np.broadcast_to(phi, psi.shape)), np.cos(np.broadcast_to(phi, psi.shape))], -1) * .62
        L.append(grille(phi, psi, z, lambda s, e, w=w: w[:, s:e + 1], nom, k, 'objet', pole=pole, planche_=sur_planche(case)))
    return L


# --- Les coiffures ------------------------------------------------------------

def tres_court(nom):
    ep = lambda p, d: .0008 + .0062 * np.clip(d / .016, 0, 1) ** .7
    m = nappe(nom, ep, 'crepu_plein', retrait=.007)
    return fond(nom) + m


def vagues(nom):
    m = nappe(nom, lambda p, d: .0006 + .0036 * np.clip(d / .012, 0, 1), 'vague', rep=6, retrait=.005, uv=lambda t: np.abs((t * 4 + 1) % 2 - 1))
    return fond(nom) + m


def degrade(nom, dessus=.026, boucles=(900, 480, 90)):
    """Plein sur le dessus, fondu jusqu'à la peau sur les tempes et la nuque."""
    haut = lambda p: np.clip((p[..., 1] - 1.905 + .22 * np.clip(p[..., 2] + .02, 0, .1)) / .030, 0, 1)
    d = ras(nom, lambda p, d: np.minimum(np.clip((p[..., 1] - 1.842) / .070, 0, 1) + (p[..., 2] > .045) * 1., .25 + d / .006))
    fin = lambda f: np.minimum(bord(f) - .012, 1.00 + .60 * np.clip(np.cos(f) - .35, 0, 1) ** .7)
    m = nappe(nom, lambda p, d: .0010 + dessus * (1 - np.exp(-d / .011)), 'crepu_plein', fin=fin)
    return d + m + touffes(nom, m[0], lambda v: np.where(v[:, 1] > 1.885, .0085, 0.), boucles)


def boucles_libres(nom):
    """Afro libre : plus large que haut, des boucles plus grandes, une raie à peine marquée."""
    g = np.random.default_rng(8)
    o, ph = g.normal(size=(20, 3)) * 34, g.uniform(0, 6.28, 20)
    ep = lambda p, d: (.004 + .074 * (1 - np.exp(-d / .034)) * (1 + .20 * np.abs(p[..., 0]) / .09 - .30 * np.exp(-((p[..., 0] - .022) / .012) ** 2) * (p[..., 2] > -.03))) * (1 + .10 * np.sin(p @ o.T + ph).sum(-1) / 20 ** .5)
    m = nappe(nom, ep, 'crepu_plein', rep=6, haut=3)
    return fond(nom) + m + touffes(nom, m[0], lambda v: np.full(len(v), .021), (900, 480, 110), 5, .5)


def sous_meches(p, d):
    """Le fond sombre monte avec les mèches : pas de creux au sommet."""
    return .0012 + .003 * np.clip(d / .012, 0, 1) + .016 * np.clip((d - .05) / .06, 0, 1)


def tresses_longues(nom, long=.55, pas=.0195, k=(17, 4), graine=1, case='tresse', r=.0056):
    L = tombent(racines(pas, graine), long, k, graine)
    f = {'tresses': ((13, 4), (7, 3), (5, 2)), 'court': ((9, 4), (5, 3), (4, 2))}['court' if long < .4 else 'tresses']
    return nappe(nom, sous_meches, 'plein', retrait=.006) + fond(nom) + meches(nom, L, r, case, f, tours=3, bout=.8), L


def locks(nom, long=.27, r=.0074, pas=.0215):
    # Les locks courtes s'arrêtent au-dessus du col, sinon elles percent la veste.
    long = min(long, .235) if long < .40 else long
    L = tombent(racines(pas, 3), long, 0, 3, gonfle=.030, vetement=.038)
    g = np.random.default_rng(2)
    L = [q + np.cumsum(g.normal(size=q.shape), 0) * .0006 * np.linspace(0, 1, len(q))[:, None] for q in L]
    f = ((9, 5), (6, 3), (4, 2)) if long < .4 else ((13, 5), (7, 3), (5, 2))
    return nappe(nom, sous_meches, 'plein', retrait=.006) + fond(nom) + meches(nom, L, r, 'lock', f, tours=2, bout=.82), L


def plaquees(nom, n=11, queue=.05):
    """Nattes collées ; la peau se voit entre les rangs. Elles finissent en petites queues sur la nuque."""
    L = rangees(n)
    if queue:
        L = [np.r_[q, suite(q, queue)] for q in L]
    return ras(nom, lambda p, d: np.clip(d / .008, 0, 1) * .42) + [tube(nom, [pas_egaux(q, m) for q in L], (.0074, .0078, .0088)[k], c, k, 'tresse', t, .8, .35) for k, (m, c, t) in enumerate(((27, 6, 2.), (17, 5, 3.), (9, 3, 4.)))], L


def suite(q, long, vetement=.036):
    """Prolonge une natte dans le vide : elle tombe le long du cou, puis du dos."""
    p, L = q[-1].copy(), []
    for i in range(int(long / .015)):
        p = p + [0, -.015, 0]
        x, z = p[0], p[2] + .045
        f, r = np.arctan2(x, z), np.hypot(x, z)
        mini = corps_en(np.array([f]), np.array([min(p[1], 1.755)]))[0] + (vetement if p[1] < 1.62 else .008)
        r = max(r, mini)
        x = np.sin(f) * r
        if p[1] < 1.66:
            x *= .97
        p = np.array([x, p[1], np.cos(f) * r - .045])
        L.append(p)
    return np.array(L)


def nattes_perlees(nom):
    """Nattes collées qui tombent dans le dos, finies par des perles et des cauris."""
    m, L = plaquees(nom, 11, .30)
    P = []
    for i, q in enumerate(L):
        for j, c in enumerate((('or', 'bleu', 'or'), ('ivoire', 'corail', 'ivoire'))[i % 2]):
            a = q[-3 - j * 1]
            P += perle(nom + '_perles', a, q[-2] - q[-4], .0105, .013, c)
        if i % 2 == 0:
            P += perle(nom + '_perles', q[-1] + [0, -.008, 0], [0, 1, .1], .0095, .026, 'cauri')
    return m, P


def chignon_natte(nom):
    pole = [0, .93, -.36]
    L = vers_le_haut(pole, 18, 14, .30)
    c, _ = sur(np.array([pole], float))
    c, p = c[0], lisse_axe(np.array(pole))
    x = np.array([1., 0, 0])
    z = np.cross(x, p)
    t = np.linspace(0, 2 * np.pi * 3.6, 74)
    R = np.interp(t / t[-1], [0, .55, 1], [.040, .032, .012])
    e = np.interp(t / t[-1], [0, .55, 1], [.012, .038, .056])
    B = c + p * e[:, None] + (np.cos(t) * R)[:, None] * x + (np.sin(t) * R)[:, None] * z
    m = ras(nom, lambda q, d: np.clip(d / .008, 0, 1) * .42)
    m += [tube(nom, [pas_egaux(q, n) for q in L], (.0076, .0080, .0092)[k], s, k, 'tresse', u, 1., .35) for k, (n, s, u) in enumerate(((15, 6, 2.), (10, 5, 3.), (6, 3, 4.)))]
    m += [tube(nom, [pas_egaux(B, n)], .0135, s, k, 'tresse', u, .9) for k, (n, s, u) in enumerate(((65, 7, 1.), (41, 5, 2.), (25, 4, 2.)))]
    m += boule_lisse(nom, c + p * .026, .030)
    A = c + p * .006 + np.cos(np.linspace(0, 2 * np.pi, 24, endpoint=False))[:, None] * x * .050 + np.sin(np.linspace(0, 2 * np.pi, 24, endpoint=False))[:, None] * z * .050
    anneau = boudin(nom + '_perles', A, .0052, 'or', vers=A - c)
    return m, anneau


def boule_lisse(nom, c, r):
    L = []
    for k, (a, b) in enumerate(((10, 6), (8, 5), (6, 4))):
        u, w = np.meshgrid(np.linspace(0, 2 * np.pi, a + 1), np.linspace(0, np.pi, b))
        d = np.stack([np.sin(w) * np.cos(u), np.cos(w), np.sin(w) * np.sin(u)], -1).reshape(-1, 3)
        T = np.array([q for i in range(b - 1) for j in range(a) for A in [i * (a + 1) + j] for q in ((A, A + 1, A + a + 1), (A + 1, A + a + 2, A + a + 1))])
        L.append(morceau(nom, c + d * r, d, np.full((len(d), 2), .5), oriente(c + d * r, d, T), k, 'plein'))
    return L


def tires(nom, pole):
    """Cheveux plaqués vers un point : des fils qui montent."""
    fin = lambda f: limite_depuis(np.array(pole, float), f) - .02
    return ras(nom, lambda p, d: np.clip(d / .007, 0, 1)) + nappe(nom, lambda p, d: .0008 + .0042 * np.clip(d / .012, 0, 1), 'tire', rep=8, pole=np.array(pole, float), fin=fin, uv=lambda t: t)


def limite_depuis(pole, phi):
    """La lisière mesurée depuis un autre point du crâne."""
    b = np.linspace(.2, 2.6, 160)
    d = polaire(np.asarray(phi)[:, None] * np.ones(160), np.ones((len(phi), 1)) * b, pole)
    s = lisse_axe(SOMMET)
    a = lisse_axe(np.array([0, 0, 1.]) - s * s[2])
    psi = np.arccos(np.clip(d @ s, -1, 1))
    f = np.arctan2(d[..., 0], d @ a)
    k = psi < bord(f)
    return np.array([b[np.nonzero(l)[0].max()] if l.any() else .3 for l in k])


def bouffe(nom):
    """Cheveux tirés en une boule haute."""
    pole = [0, .90, -.43]
    c, _ = sur(np.array([pole], float))
    p = lisse_axe(np.array(pole))
    m = tires(nom, pole) + boule(nom, c[0] + p * .050, .078, .84, 2, (520, 280, 60))
    t = np.linspace(0, 2 * np.pi, 20, endpoint=False)
    A = c[0] + p * .004 + np.cos(t)[:, None] * np.array([1., 0, 0]) * .040 + np.sin(t)[:, None] * np.cross([1., 0, 0], p) * .040
    return m, boudin(nom + '_perles', A, .0068, 'soleils', vers=A - c[0], rep=2)


def deux_boules(nom):
    m = nappe(nom, lambda p, d: (.0008 + .0042 * np.clip(d / .012, 0, 1)) * (1 - .8 * np.exp(-(p[..., 0] / .0035) ** 2)), 'tire', rep=12, uv=lambda t: t, finesse=((48, 14), (32, 9), (16, 6)))
    m += ras(nom, lambda p, d: np.clip(d / .007, 0, 1))
    P = []
    for s in (-1, 1):
        pole = np.array([s * .62, .74, -.26])
        c, _ = sur(pole[None])
        p = lisse_axe(pole)
        m += boule(nom, c[0] + p * .034, .054, .92, 4 + s, (300, 170, 40))
        t = np.linspace(0, 2 * np.pi, 16, endpoint=False)
        x = lisse_axe(np.cross(p, [0, 0, 1.]))
        A = c[0] + p * .002 + np.cos(t)[:, None] * x * .028 + np.sin(t)[:, None] * np.cross(x, p) * .028
        P += boudin(nom + '_perles', A, .0055, 'corail', vers=A - c[0])
    return m, P


def nattes_degrade(nom):
    """Nattes sur le dessus, tempes fondues."""
    L = [q for q in rangees(11) if np.abs(q[:, 0]).max() < .064]
    L = [np.r_[q, suite(q, .06)] for q in L]
    d = ras(nom, lambda p, d: np.where(np.abs(p[..., 0]) > .062, np.clip((p[..., 1] - 1.845) / .085, 0, .8), .45) * np.clip(d / .006, 0, 1))
    return d + [tube(nom, [pas_egaux(q, m) for q in L], (.0074, .0078, .0088)[k], c, k, 'tresse', t, .8, .35) for k, (m, c, t) in enumerate(((27, 6, 2.), (17, 5, 3.), (9, 3, 4.)))]


def deux_tons(nom):
    """Tresses longues dont la moitié basse change de couleur."""
    L = tombent(racines(.0195, 1), .55, 0, 1)
    A, B = [], []
    for q in L:
        q = pas_egaux(q, 41)
        A.append(q[:23])
        B.append(q[22:])
    f = ((7, 4), (4, 3), (3, 2))
    haut = nappe(nom, sous_meches, 'plein', retrait=.006) + fond(nom) + meches(nom, A, .0056, 'tresse', f, 3, 1.)
    return haut, meches(nom + '_bas', B, .0056, 'tresse', f, 3, .75)


# --- Les coiffes ----------------------------------------------------------------

def plan(hauteur, pente=0.):
    """La limite d'une coiffe coupée à plat : là où la tête passe sous ce plan."""
    def f(phi):
        b = np.linspace(.3, 2.2, 200)
        p, _ = sur(polaire(np.asarray(phi)[:, None] * np.ones(200), np.ones((len(phi), 1)) * b))
        k = p[..., 1] > hauteur + pente * p[..., 2]
        return np.array([b[np.nonzero(l)[0].max()] for l in k])
    return f


def contour(hauteur, pente, dehors, n=40):
    f = np.linspace(-np.pi, np.pi, n, endpoint=False)
    p, _ = sur(polaire(f, plan(hauteur, pente)(f)))
    h = (p - O) * [1, 0, 1]
    return p + lisse_axe(h) * dehors, f


def foulard(nom, etoffe='soleils'):
    """Le foulard noué sur le front : l'étoffe monte vers l'arrière, une bande torsadée fait le tour, le nœud est devant."""
    ourlet = plan(1.868, .34)
    creux = lambda f, t: .010 + .060 * np.sin(np.clip(t, 0, 1) * np.pi * .92 + .22) ** 1.2 * (1 - .50 * np.cos(f)) + .0042 * np.sin(9 * f + 5 * t) * np.sin(np.pi * t) + .003 * np.sin(17 * f - 3 * t) * np.sin(np.pi * t)
    m = coque_tissu(nom, ourlet, creux, etoffe, finesse=((56, 14), (30, 9), (16, 6)))
    A, f = contour(1.874, .34, .012, 48)
    v = lisse_axe((A - O) * [1, 0, 1])
    for s in (0, np.pi):
        T = A + v * (.0055 * np.cos(f * 7 + s))[:, None] + np.array([0, 1., 0]) * (.0075 * np.sin(f * 7 + s))[:, None]
        m += boudin(nom, T, .0105, etoffe, vers=v, rep=6, niveaux=(7, 5, 4))
    k = np.argmax(A[:, 2])
    c = A[k] + [0, .012, .012]
    m += perle(nom, c, [1, .1, 0], .023, .050, etoffe, ((10, 6), (8, 4), (5, 3)))
    # Les deux pans du nœud, en éventail.
    for s in (-1, 1):
        for i, (R, h) in enumerate(((8, 6), (5, 4), (3, 3))):
            u, w = np.meshgrid(np.linspace(-1, 1, R + 1), np.linspace(0, 1, h + 1))
            l = .012 + .036 * np.sin(np.clip(w * 1.15, 0, 1) * np.pi * .62)
            p = np.stack([s * (.012 + .080 * w) - s * .25 * u * l, .010 + .055 * w - .030 * w * w + u * l * .95, .010 + .004 * np.cos(u * 6) - .032 * w * w], -1)
            p = (c + p).reshape(-1, 3)
            T = np.array([q for a in range(h) for b in range(R) for z in [a * (R + 1) + b] for q in ((z, z + 1, z + R + 1), (z + 1, z + R + 2, z + R + 1))])
            n = np.tile(lisse_axe(np.array([s * .15, .25, 1.])), (len(p), 1))
            uv = np.stack([.5 + u * .30, w * .6 + .2], -1).reshape(-1, 2)
            T = oriente(p, n, T)
            m.append(objet(nom, np.r_[p, p - [0, 0, .003]], np.r_[n, -n], np.r_[uv, uv], np.r_[T, T[:, ::-1] + len(p)], i, etoffe))
    return m


def bandeau(nom, etoffe='kita'):
    """Un bandeau de pagne, à porter avec n'importe quelle coiffure courte ou tirée."""
    m = []
    for k, tours in enumerate((44, 28, 14)):
        f = np.linspace(-np.pi, np.pi, tours + 1)
        q = np.array([0, .25, .5, .75, 1.])[:, None]
        a = 1.05 + .10 * np.cos(f)
        d = np.stack([np.sin(f) * np.ones_like(q), .30 + .52 * np.cos(f) * 1. - .30 * q * 1., np.cos(f) * np.ones_like(q)], -1)
        d = np.stack([np.sin(f) * np.ones_like(q), (.80 - .28 * q) * np.cos(f) ** 1 * (np.cos(f) > 0) + (-.10 - .22 * q) * 1. * (np.cos(f) <= 0) * np.abs(np.cos(f)) + .18 * (1 - np.cos(f) ** 2) + (0.10 - .20 * q) * (1 - np.cos(f) ** 2), np.cos(f) * np.ones_like(q)], -1)
        p, _ = sur(d)
        n = lisse_axe(p - O)
        p = p + n * (.0125 + .003 * np.sin(q * np.pi))[..., None]
        uv = np.stack(np.broadcast_arrays(np.abs((np.linspace(0, 6, tours + 1) + 1) % 2 - 1)[None], q * .34 + .1), -1)
        T = np.array([z for i in range(4) for j in range(tours) for A in [i * (tours + 1) + j] for z in ((A, A + 1, A + tours + 1), (A + 1, A + tours + 2, A + tours + 1))])
        p, n = p.reshape(-1, 3), n.reshape(-1, 3)
        m.append(objet(nom, p, n, uv.reshape(-1, 2), oriente(p, n, T), k, etoffe))
    return m


def rase_dessous(nom):
    """Sous une coiffe : cheveux ras, pour les tempes et la nuque."""
    return fond(nom)


def casquette(nom, fond_='rouge', logo='niake'):
    y0, pente = 1.888, .10
    m = coque_tissu(nom, plan(y0, pente), lambda f, t: .010 + .020 * np.sin(np.clip(t * .92 + .10, 0, 1) * np.pi) ** .8 * (1 + .35 * np.cos(f) * (t > .3)), fond_)
    A, f = contour(y0, pente, .011, 44)
    m += boudin(nom, A, .0045, fond_, niveaux=(5, 4, 3))
    # La visière, bombée.
    for k, (a, b) in enumerate(((14, 4), (9, 3), (6, 2))):
        t = np.linspace(-1.12, 1.12, a + 1)
        q = np.linspace(0, 1, b + 1)[:, None]
        p0, _ = sur(polaire(t, plan(y0, pente)(t)))
        p0 = p0 + lisse_axe((p0 - O) * [1, 0, 1]) * .009
        l = .078 * np.clip(np.cos(t / 1.12 * np.pi / 2), 0, 1) ** .55
        p = p0[None] + np.stack([0 * q * l, -.022 * q * l / .078 - .020 * (t / 1.12) ** 2 * q, q * l], -1)
        v = p.reshape(-1, 3)
        T = np.array([z for i in range(b) for j in range(a) for A_ in [i * (a + 1) + j] for z in ((A_, A_ + 1, A_ + a + 1), (A_ + 1, A_ + a + 2, A_ + a + 1))])
        n = np.tile([0, .97, .2], (len(v), 1))
        T = oriente(v, n, T)
        uv = np.full((len(v), 2), .5)
        m.append(objet(nom, np.r_[v, v - [0, .0035, 0]], np.r_[n, -n], np.r_[uv, uv], np.r_[T, T[:, ::-1] + len(v)], k, fond_))
    # Le logo, posé sur l'avant.
    u, w = np.meshgrid(np.linspace(-1, 1, 9), np.linspace(0, 1, 5))
    d = polaire(u * .40, 1.50 - .44 * w)
    p, _ = sur(d)
    n = lisse_axe(p - O)
    tt = (1.50 - .44 * w) / plan(y0, pente)(np.zeros(1))[0]
    e = .010 + .020 * np.sin(np.clip(tt * .92 + .10, 0, 1) * np.pi) ** .8 * (1 + .35 * np.cos(u * .40)) + .0022
    v = (p + n * e[..., None]).reshape(-1, 3)
    T = np.array([z for i in range(4) for j in range(8) for A_ in [i * 9 + j] for z in ((A_, A_ + 1, A_ + 9), (A_ + 1, A_ + 10, A_ + 9))])
    m.append(objet(nom, v, n.reshape(-1, 3), np.stack([(1 - u) / 2, w], -1).reshape(-1, 2), oriente(v, n.reshape(-1, 3), T), (0, 1), logo))
    return m


def toque(nom, etoffe='kita'):
    """Une toque droite, comme on en porte aux cérémonies : la paroi est en bande tissée, le dessus noir."""
    y0, pente = 1.900, .22
    m = []
    for k, tours in enumerate((40, 26, 14)):
        A, f = contour(y0, pente, .009, tours)
        A, f = np.r_[A, A[:1]], np.r_[f, f[:1] + 2 * np.pi]
        h = np.linspace(0, 1, 4)[:, None]
        haut = 2.022 + .10 * (A[:, 2] + .03)
        c = np.array([0, 0, A[:, 2].mean()])
        v = np.stack([np.broadcast_to(A[:, 0], (4, tours + 1)) * (1 - .04 * h), A[:, 1] + (haut - A[:, 1]) * h, c[2] + (A[:, 2] - c[2]) * (1 - .04 * h)], -1)
        n = np.broadcast_to(lisse_axe((A - c) * [1, 0, 1]), v.shape)
        uv = np.stack(np.broadcast_arrays(np.abs((np.linspace(0, 6, tours + 1) + 1) % 2 - 1)[None], h * .45 + .05), -1)
        T = np.array([z for i in range(3) for j in range(tours) for a in [i * (tours + 1) + j] for z in ((a, a + 1, a + tours + 1), (a + 1, a + tours + 2, a + tours + 1))])
        w, q = v.reshape(-1, 3), n.reshape(-1, 3)
        m.append(objet(nom, w, q, uv.reshape(-1, 2), oriente(w, q, T), k, etoffe))
        b = v[-1]
        d = np.r_[b, b * [1, 0, 1] * .0 + b.mean(0) + (b - b.mean(0)) * .72 + [0, .007, 0], [b.mean(0) + [0, .009, 0]]]
        s = tours + 1
        T = [z for j in range(tours) for z in ((j, j + 1, s + j), (j + 1, s + j + 1, s + j), (s + j, s + j + 1, 2 * s))]
        n = lisse_axe(np.r_[n[-1] * .5 + [0, .85, 0], np.tile([0, 1., 0], (s + 1, 1))])
        m.append(objet(nom, d, n, np.full((len(d), 2), .5), oriente(d, n, np.array(T)), k, 'noir'))
    A, _ = contour(y0, pente, .010, 40)
    return m + boudin(nom, A, .0034, 'or', niveaux=(5, 4, 3))


def chapeau(nom):
    """Chapeau de paille à large bord, ruban de pagne."""
    y0, pente = 1.902, .12
    m = coque_tissu(nom, plan(y0, pente), lambda f, t: .012 + .034 * np.sin(np.clip(t * .85 + .12, 0, 1) * np.pi) ** .7, 'osier')
    for k, tours in enumerate((40, 26, 14)):
        A, f = contour(y0, pente, .010, tours)
        A = np.r_[A, A[:1]]
        r = lisse_axe((A - O) * [1, 0, 1])
        q = np.array([0, .5, 1])[:, None]
        f = np.r_[f, f[:1]]
        v = A[None] + r[None] * (q * .082)[..., None] + np.stack([0 * q * f, .004 - .022 * q ** 2 + .008 * np.cos(2 * f) * q ** 2, 0 * q * f], -1)
        v = v.reshape(-1, 3)
        T = np.array([z for i in range(2) for j in range(tours) for a in [i * (tours + 1) + j] for z in ((a, a + 1, a + tours + 1), (a + 1, a + tours + 2, a + tours + 1))])
        n = np.tile([0, 1., 0], (len(v), 1))
        T = oriente(v, n, T)
        uv = .5 + (v[:, [0, 2]] - [0, -.02]) * 2.4
        m.append(objet(nom, np.r_[v, v - [0, .003, 0]], np.r_[n, -n], np.r_[uv, uv], np.r_[T, T[:, ::-1] + len(v)], k, 'osier'))
    A, _ = contour(y0 + .012, pente, .018, 40)
    return m + boudin(nom, A, .0125, 'soleils', plat=.35, rep=6, niveaux=(8, 6, 4), vers=lisse_axe((A - O) * [1, 0, 1]))


# --- Lunettes, bijoux, montre ------------------------------------------------------

def lunettes(nom, soleil=True):
    m = []
    cy, cz, l, h = 1.853, .0995, .0265, .0215
    for s in (-1, 1):
        t = np.linspace(0, 2 * np.pi, 22, endpoint=False)
        c, d = np.cos(t), np.sin(t)
        x = np.sign(c) * np.abs(c) ** .78 * l
        y = np.sign(d) * np.abs(d) ** .78 * h + .0018 * c * s
        R = np.c_[s * .0355 + x, cy + y, cz - 3.2 * (np.abs(s * .0355 + x) - .012).clip(0) ** 2]
        m += boudin(nom, R, .0024 if soleil else .0019, 'noir' if soleil else 'or', niveaux=(5, 4, 3), vers=np.c_[x, y, 0 * x])
        if soleil:
            v = np.r_[R, [R.mean(0) + [0, 0, .002]]]
            n = np.tile(lisse_axe(np.array([s * .25, .12, 1.])), (len(v), 1)) + np.c_[(v[:, 0] - s * .0355) * 9, (v[:, 1] - cy) * 9, 0 * v[:, 0]]
            T = np.array([(i, (i + 1) % 22, 22) for i in range(22)])
            uv = np.c_[.5 + (v[:, 0] - s * .0355) / l * .48, .5 + (v[:, 1] - cy) / h * .48]
            m.append(objet(nom, v, lisse_axe(n), uv, oriente(v, n, T), (0, 1, 2), 'verre'))
        a = R[np.argmax(s * R[:, 0])] + [0, .006, 0]
        B = np.array([a, a + [s * .013, .000, -.012], [s * .0815, 1.862, .045], [s * .0845, 1.862, .005], [s * .0850, 1.858, -.022], [s * .083, 1.844, -.044]])
        m += boudin(nom, pas_egaux(B, 9), .0022, 'noir' if soleil else 'or', ferme=False, niveaux=(4, 4, 3), vers=np.tile([s * 1., 0, 0], (9, 1)))
    P = np.array([[-.0105, cy + .004, cz], [-.005, cy + .008, cz + .003], [.005, cy + .008, cz + .003], [.0105, cy + .004, cz]])
    return m + boudin(nom, P, .0021, 'noir' if soleil else 'or', ferme=False, niveaux=(4, 4, 3), vers=np.tile([0, 1., .2], (4, 1)))


LOBE = np.array([.0800, 1.8065, -.0265])


def creoles(nom):
    m = []
    for s in (-1, 1):
        t = np.linspace(0, 2 * np.pi, 20, endpoint=False)
        c = LOBE * [s, 1, 1] + [s * .003, -.019, 0]
        R = c + np.c_[0 * t, np.cos(t) * .0205, np.sin(t) * .0205]
        m += boudin(nom, R, .0020, 'or', niveaux=(5, 4, 3))
    return m


def boucles_cauris(nom):
    m = []
    for s in (-1, 1):
        c = LOBE * [s, 1, 1] + [s * .005, 0, 0]
        m += perle(nom, c + [0, -.004, 0], [0, 1, 0], .0042, .008, 'or') + perle(nom, c + [0, -.018, 0], [0, 1, 0], .0075, .020, 'cauri', ((8, 4), (6, 3), (4, 2)))
        m += perle(nom, c + [0, -.032, 0], [0, 1, 0], .0048, .008, 'corail')
    return m


def face(x, y, sens):
    """Le devant (sens 1) ou le dos (sens -1) du buste, à cette place."""
    t = buste()
    r = np.zeros(len(x))
    for i, q in enumerate(np.c_[x, y]):
        k = t[(t[..., 0].min(1) <= q[0]) & (t[..., 0].max(1) >= q[0]) & (t[..., 1].min(1) <= q[1]) & (t[..., 1].max(1) >= q[1])]
        z = [-.045]
        if len(k):
            u, v, w = k[:, 1, :2] - k[:, 0, :2], k[:, 2, :2] - k[:, 0, :2], q - k[:, 0, :2]
            d = u[:, 0] * v[:, 1] - u[:, 1] * v[:, 0]
            d = np.where(np.abs(d) < 1e-12, 1e-12, d)
            m, n = (w[:, 0] * v[:, 1] - w[:, 1] * v[:, 0]) / d, (u[:, 0] * w[:, 1] - u[:, 1] * w[:, 0]) / d
            o = (m > -.01) & (n > -.01) & (m + n < 1.01)
            z = (k[:, 0, 2] + m * (k[:, 1, 2] - k[:, 0, 2]) + n * (k[:, 2, 2] - k[:, 0, 2]))[o] if o.any() else z
        r[i] = max(z) if sens > 0 else min(z)
    return r


def sur_cou(haut, bas, n, dehors):
    """Un tour de cou : posé au creux des épaules, il descend devant en suivant la poitrine."""
    f = np.linspace(-np.pi, np.pi, n, endpoint=False)
    large = .074
    y = np.where(np.cos(f) > 0, haut - (haut - bas) * np.abs(np.cos(f)) ** .85, haut + .014 * np.abs(np.cos(f)))
    x = large * np.sin(f)
    devant, dos = face(x, y, 1) + dehors, face(x, y, -1) + .004
    k = np.clip(np.cos(f) * 3 + .5, 0, 1)
    P = np.c_[x, y, devant * k + dos * (1 - k)]
    for _ in range(max(4, n // 25)):
        P = (np.roll(P, 1, 0) + 2 * P + np.roll(P, -1, 0)) / 4
    # Sur l'épaule, le bijou passe par-dessus le col ; derrière, il disparaît dessous.
    P[:, 1] += np.clip(np.cos(f) * 4 + .6, 0, 1) * (1 - np.abs(np.cos(f))) * dehors * 1.2
    # Le lissage ne doit pas ramener le bijou dans la peau.
    P[:, 2] = np.where(np.cos(f) > .3, np.maximum(P[:, 2], face(P[:, 0], P[:, 1], 1) + dehors * .85), P[:, 2])
    return P, f


def collier(nom, haut=1.665, bas=1.515, couleurs=('bleu', 'ivoire', 'or', 'corail'), n=46, r=.0062, dehors=.016):
    P, f = sur_cou(haut, bas, 400, dehors)
    P = pas_egaux(np.r_[P, P[:1]], n + 1)[:-1]
    m = []
    for i, p in enumerate(P):
        d = P[(i + 1) % n] - P[i - 1]
        devant = np.exp(-((i - n / 2) / 7.) ** 2)
        m += perle(nom, p, d, r * (1 + .35 * devant), np.linalg.norm(d) * .47, couleurs[i % len(couleurs)], ((6, 3), (5, 2), (3, 2)))
    return m


def collier_akan(nom):
    """Trois rangs de perles et une plaque dorée."""
    m = collier(nom, 1.668, 1.560, ('ivoire', 'bleu', 'bleu'), 44, .0050, .015) + collier(nom, 1.665, 1.530, ('or', 'corail'), 50, .0050, .016)
    P, f = sur_cou(1.665, 1.512, 81, .018)
    p = P[np.argmax(P[:, 2])]
    n = lisse_axe(np.array([0, .25, 1.]))
    return m + perle(nom, p + [0, -.004, 0], n, .021, .008, 'or', ((12, 4), (8, 3), (6, 2)))


def chaine(nom):
    P, f = sur_cou(1.665, 1.500, 60, .030)
    return boudin(nom, P, .0026, 'or', niveaux=(5, 4, 3), pas=(1, 2, 3), vers=lisse_axe((P - [0, 0, -.045]) * [1, 0, 1]))


def poignet(cote, x, homme):
    """Centre, axe et rayon de l'avant-bras à cet endroit."""
    v = fb.corps(homme).v
    a = np.array([v[(np.abs(v[:, 0] * cote - q) < .010) & (v[:, 1] > 1.1)] .mean(0) for q in (x - .035, x)])
    d = lisse_axe(a[1] - a[0])
    k = v[(np.abs((v - a[1]) @ d) < .010) & (np.linalg.norm(v - a[1], axis=1) < .07)]
    c = (k.max(0) + k.min(0)) / 2
    c = a[1] + ((c - a[1]) - d * ((c - a[1]) @ d))
    y = lisse_axe(np.cross(d, np.cross([0, 1., 0], d)))
    z = np.cross(d, y)
    q = k - c
    w = np.arctan2(q @ z, q @ y)
    t = np.linspace(-np.pi, np.pi, 24, endpoint=False)
    r = np.array([max(np.linalg.norm(q - d * (q @ d)[:, None], axis=1)[np.abs((w - e + np.pi) % (2 * np.pi) - np.pi) < .5], default=.03) for e in t])
    for _ in range(3):
        r = (np.roll(r, 1) + 2 * r + np.roll(r, -1)) / 4
    return c, d, y, z, t, r


def bracelets(nom, homme=False):
    m = []
    for j, (x, c) in enumerate(((.548, 'or'), (.538, 'corail'), (.528, 'or'), (.518, 'bleu'))):
        o, d, y, z, t, r = poignet(1, x, homme)
        R = o + (np.cos(t) * (r + .0045))[:, None] * y + (np.sin(t) * (r + .0045))[:, None] * z
        m += boudin(nom, R, .0036, c, niveaux=(5, 4, 3), vers=R - o)
    return m


def montre(nom, homme=True):
    o, d, y, z, t, r = poignet(-1, .545, homme)
    R = o + (np.cos(t) * (r + .0030))[:, None] * y + (np.sin(t) * (r + .0030))[:, None] * z
    m = boudin(nom, R, .0095, 'cuir', plat=.28, niveaux=(6, 5, 4), vers=R - o)
    # Le cadran est sur le dos du poignet.
    n = y
    k = np.argmin(np.abs(t))
    c = o + y * (r[k] + .0065)
    return m + perle(nom, c, n, .0185, .013, 'argent', ((14, 4), (10, 3), (6, 2))) + disque(nom, c + n * .0068, n, d, .0140, 'cadran')


def disque(nom, c, n, haut, r, case):
    a = lisse_axe(np.asarray(haut) - n * (np.asarray(haut) @ n))
    b = np.cross(n, a)
    t = np.linspace(0, 2 * np.pi, 14, endpoint=False)
    v = np.r_[c + (np.cos(t)[:, None] * a + np.sin(t)[:, None] * b) * r, [c]]
    N = np.tile(n, (15, 1))
    return [objet(nom, v, N, np.r_[np.c_[.5 + np.sin(t) * .48, .5 + np.cos(t) * .48], [[.5, .5]]], oriente(v, N, np.array([(i, (i + 1) % 14, 14) for i in range(14)])), (0, 1), case)]


# --- Images ------------------------------------------------------------------------

def planche_poils():
    """Ajoute les cases du coiffeur à la planche refaite par soin.poils."""
    chemin = soin.OUT + POILS + '.png'
    a = np.asarray(Image.open(chemin).convert('RGBA')).copy()
    g = np.random.default_rng(21)

    def met(case, gris, alpha=None):
        x, y, k = CASES[case]
        n = int(1024 * k)
        b = np.dstack([np.clip(gris, 0, 1)] * 3 + [np.ones((n, n)) if alpha is None else np.clip(alpha, 0, 1)])
        a[int(y * 1024):int(y * 1024) + n, int(x * 1024):int(x * 1024) + n] = np.round(b * 255)
    u, w = np.meshgrid((np.arange(256) + .5) / 256, (np.arange(256) + .5) / 256)
    # Ras : du clairsemé (bas) au plein (haut). Le bruit se répète d'un bord à l'autre.
    z = g.random((256, 256))
    z = (np.roll(z, 1, 0) + np.roll(z, 1, 1) + 2.2 * z)
    q = np.argsort(np.argsort(z.ravel())).reshape(256, 256) / 65536
    dens = 1 - w
    met('ras', .42 + .35 * g.random((256, 256)), np.clip((dens * 1.06 - .03 - q) * 9 + .5, 0, 1))
    # Tresse à trois brins : des mailles en épi, creusées entre les brins, avec des fils.
    s = w * 4
    b = np.abs((u + np.where(u < .5, -1, 1) * 0 + 0) % 1)
    e = np.minimum(np.abs((u + s) % 1 - .5), np.abs((u - s) % 1 - .5)) * 2
    fils = .5 + .5 * np.sin((np.where((s * 2 + 2 * u) % 2 < 1, u + s, u - s)) * 2 * np.pi * 7)
    met('tresse', .16 + .74 * np.clip(e * 1.9, 0, 1) ** .8 * (.80 + .20 * fils))
    # Vanille : deux brins torsadés.
    e = np.abs((u * 2 + s) % 1 - .5) * 2
    e = 1 - e
    met('torsade', .14 + .78 * np.clip(e * 1.5, 0, 1) ** .8 * (.82 + .18 * np.sin((u * 2 + s) * 2 * np.pi * 6)))
    # Lock : une laine feutrée, irrégulière, aux anneaux à peine marqués.
    r = g.random((256, 256))
    f = lambda k: (lambda t: (t - t.mean()) / t.std())(np.real(np.fft.ifft2(np.fft.fft2(r) * np.exp(-((np.fft.fftfreq(256)[:, None] * k[0]) ** 2 + (np.fft.fftfreq(256)[None] * k[1]) ** 2) * 20))))
    met('lock', .52 + .13 * f((3, 1.2)) + .14 * f((1.2, 9)) + .10 * np.sin(w * 2 * np.pi * 8 + 1.2 * f((8, 8))))
    u, w = np.meshgrid((np.arange(128) + .5) / 128, (np.arange(128) + .5) / 128)
    t = g.random((1, 128))
    met('tire', .30 + .52 * np.clip(.5 + .5 * np.sin(u * 2 * np.pi * 9 + .5 * np.sin(w * 2 * np.pi)), 0, 1) * (.75 + .5 * t) * .9)
    met('vague', .22 + .60 * np.clip(.5 + .5 * np.sin(w * 2 * np.pi * 3 + .9 * np.sin(u * 2 * np.pi * 2)), 0, 1) ** 1.2 + .10 * (g.random((128, 128)) - .5))
    Image.fromarray(a, 'RGBA').save(chemin, optimize=True)


class Vide:
    """Ce qu'attendent les dessins de pagne de vestiaire.py, sans vêtement dessous."""
    def __init__(s): s.h, s.m = np.zeros((soin.N, soin.N)), np.ones((soin.N, soin.N), bool)


def planche_accessoires():
    import marques
    import vestiaire
    n = 1024
    o = np.ones((n, n, 3)) * .5

    def pose(case, c):
        x, y, l, h = CARRE[case]
        w, k = int(l * n), int(h * n)
        c = np.clip(np.broadcast_to(c, (k, w, 3)) if np.ndim(c) == 1 else c, 0, 1)
        o[int(y * n):int(y * n) + k, int(x * n):int(x * n) + w] = c
    U, W = np.meshgrid((np.arange(soin.N) + .5) / soin.N, (np.arange(soin.N) + .5) / soin.N)
    petit = lambda c: np.asarray(Image.fromarray((np.clip(c, 0, 1) * 255).astype('uint8')).resize((512, 512), Image.LANCZOS), float) / 255
    pose('soleils', petit(vestiaire.soleils(Vide(), U * .51, W * .51)))
    pose('baoule', petit(vestiaire.baoule(Vide(), U * .408, W * .40)))
    pose('kita', petit(vestiaire.kita(Vide(), U * .32, W * .34)))
    u, w = np.meshgrid((np.arange(128) + .5) / 128, (np.arange(64) + .5) / 64)
    g = np.random.default_rng(6)
    uni = dict(ivoire='efe6d2', noir='1b1b1f', corail='d9553a', bleu='2456a6', vert='1f7a52', cuir='5a3524', rouge='b3262b', nuit='1c2a4a', bois='7a4a2a', ambre='d98a1f')
    for k, c in uni.items():
        pose(k, np.array(C(c)) * (1 + .05 * (flou(g.random((64, 128)), 1.) - .5))[..., None])
    # Le métal se peint : une bande claire, une ombre.
    e = .62 + .55 * np.exp(-((w - .28) / .10) ** 2) - .22 * np.exp(-((w - .70) / .16) ** 2)
    pose('or', np.array(C('c9963a'))[None, None] * e[..., None] * 1.1)
    pose('argent', np.array(C('c4c9d0'))[None, None] * e[..., None])
    x, y = u - .5, w - .5
    c = np.ones((64, 128, 1)) * np.array(C('f1e7d0')) * (1 - .35 * np.clip(np.abs(y) * 2, 0, 1)[..., None] ** 3)
    fente = (np.abs(x - .25) < .035) | (np.abs(x + .25) < .035)
    dents = (np.abs(np.abs(x) - .25) < .075) & ((w * 9) % 1 < .45)
    c[dents & (np.abs(y) < .40)] = C('cdb48c')
    c[fente & (np.abs(y) < .42)] = C('4a3422')
    pose('cauri', c)
    pose('verre', np.array(C('15181f')) * (1 + 1.6 * np.clip(.75 - w, 0, 1) ** 2)[..., None] + .16 * np.exp(-((u - w * .5 - .12) / .05) ** 2)[..., None])
    c = np.ones((64, 128, 1)) * np.array(C('f3f1ea'))
    r, t = np.hypot(x, y) * 2, np.arctan2(x, -y)
    c[(r > .74) & (r < .90) & (np.abs((t / (2 * np.pi) * 12 + .5) % 1 - .5) < .09)] = C('2a2a2e')
    for a, l, q in ((1.05, .46, .05), (-1.0, .66, .035)):
        k = x * 2 * np.sin(a) - y * 2 * np.cos(a)
        c[(k > 0) & (k < l) & (np.abs(x * 2 * np.cos(a) + y * 2 * np.sin(a)) < q)] = C('2a2a2e')
    pose('cadran', c)
    pose('paille', np.array(C('d9bd7c')))
    u, w = np.meshgrid((np.arange(256) + .5) / 256, (np.arange(128) + .5) / 128)
    pose('osier', np.array(C('dcc188')) * (.80 + .22 * ((np.floor(u * 40) + np.floor(w * 20)) % 2) * np.abs(np.sin(u * 40 * np.pi)) + .06 * np.sin(w * 2 * np.pi * 20))[..., None])
    pose('tricot', np.array(C('3b4456')) * (.8 + .3 * np.abs(np.sin(u * np.pi * 24)))[..., None])
    for nom, fond_, teinte in (('niake', 'b3262b', None), ('adidou', '1c2a4a', None)):
        i = marques.image(nom)
        b = i[..., 3] > .05
        i = i[np.nonzero(b.any(1))[0][0]:np.nonzero(b.any(1))[0][-1] + 1, np.nonzero(b.any(0))[0][0]:np.nonzero(b.any(0))[0][-1] + 1]
        k = min(104 / i.shape[0], 220 / i.shape[1])
        i = np.asarray(Image.fromarray((i * 255).astype('uint8')).resize((int(i.shape[1] * k), int(i.shape[0] * k)), Image.LANCZOS), float) / 255
        c = np.ones((128, 256, 1)) * np.array(C(fond_))
        y0, x0 = (128 - i.shape[0]) // 2, (256 - i.shape[1]) // 2
        z = c[y0:y0 + i.shape[0], x0:x0 + i.shape[1]]
        z[:] = z * (1 - i[..., 3:]) + np.array(C('f6f3ea')) * i[..., 3:]
        pose(nom, c)
    Image.fromarray((np.clip(o, 0, 1) * 255).round().astype('uint8')).save(soin.OUT + ACC + '.png', optimize=True)


# --- Listes lues par le jeu ------------------------------------------------------------

fb.PLACE_POILS['crepu_plein'] = tuple(np.r_[np.array(fb.PLACE_POILS['crepu'][:2]), fb.PLACE_POILS['crepu'][2] / 2])

# nom du fichier : (fonction, arguments, cheveux pleins : la peau du crâne n'est pas dessinée dessous)
COIFFURES = {
    'Hair_VeryShort': (tres_court, (), True), 'Hair_Poofy': (boucles_libres, (), True), 'tresses': (lambda n: tresses_longues(n)[0], (), True),
    'tresses_carre': (lambda n: tresses_longues(n, .30)[0], (), True), 'nattes': (lambda n: plaquees(n)[0], (), False), 'locks': (lambda n: locks(n)[0], (), True),
    'degrade': (degrade, (), False), 'vagues': (vagues, (), True), 'boule_haute': (bouffe, (), True), 'deux_boules': (deux_boules, (), True),
    'vanilles': (lambda n: tresses_longues(n, .25, .0225, graine=6, case='torsade', r=.0072)[0], (), True), 'nattes_perles': (nattes_perlees, (), False),
    'chignon_natte': (chignon_natte, (), False), 'deux_tons': (deux_tons, (), True), 'locks_longues': (lambda n: locks(n, .50)[0], (), True), 'nattes_degrade': (nattes_degrade, (), False),
    'sous_coiffe': (rase_dessous, (), False),
}
COIFFES = {'foulard_soleils': (foulard, ('soleils',)), 'foulard_baoule': (foulard, ('baoule',)), 'casquette_niake': (casquette, ('rouge', 'niake')), 'casquette_adidou': (casquette, ('nuit', 'adidou')),
           'toque': (toque, ()), 'chapeau': (chapeau, ())}
OBJETS = {'bandeau': (bandeau, ()), 'lunettes_soleil': (lunettes, (True,)), 'lunettes_vue': (lunettes, (False,)), 'creoles': (creoles, ()), 'boucles_cauris': (boucles_cauris, ()),
          'collier_perles': (collier, ()), 'collier_akan': (collier_akan, ()), 'chaine': (chaine, ())}
POIGNETS = {'bracelets': bracelets, 'montre': montre}

T_, A_ = 'tete/%s;' + POILS + ';%s', 'tete/%s;' + ACC + ';'
# Numéros à la suite du catalogue, qui en a 22 (0 à 21).
LISTE = [('coiffure', 22, 'Dégradé', [T_ % ('degrade', '*')]), ('coiffure', 23, 'Vagues', [T_ % ('vagues', '*')]),
         ('coiffure', 24, 'Boule haute', [T_ % ('boule_haute', '*'), A_ % 'boule_haute_perles']), ('coiffure', 25, 'Deux boules', [T_ % ('deux_boules', '*'), A_ % 'deux_boules_perles']),
         ('coiffure', 26, 'Vanilles', [T_ % ('vanilles', '*')]), ('coiffure', 27, 'Nattes à perles et cauris', [T_ % ('nattes_perles', '*'), A_ % 'nattes_perles_perles']),
         ('coiffure', 28, 'Chignon de nattes', [T_ % ('chignon_natte', '*'), A_ % 'chignon_natte_perles']), ('coiffure', 29, 'Tresses deux tons', [T_ % ('deux_tons', '*'), T_ % ('deux_tons_bas', '#8a2338')]),
         ('coiffure', 30, 'Locks longues', [T_ % ('locks_longues', '*')]), ('coiffure', 31, 'Nattes et dégradé', [T_ % ('nattes_degrade', '*')])]
LISTE += [('coiffure', 32 + i, n, [T_ % ('sous_coiffe', '*'), A_ % f]) for i, (n, f) in enumerate((('Foulard à soleils', 'foulard_soleils'), ('Foulard baoulé', 'foulard_baoule'), ('Casquette Niaké', 'casquette_niake'),
                                                                                                   ('Casquette Adidou', 'casquette_adidou'), ('Toque en kita', 'toque'), ('Chapeau de paille', 'chapeau')))]
LISTE += [('accessoire', 1 + i, n, [A_ % f if f not in POIGNETS else f + ';' + ACC + ';']) for i, (n, f) in enumerate((('Lunettes de soleil', 'lunettes_soleil'), ('Lunettes de vue', 'lunettes_vue'), ('Créoles', 'creoles'),
          ('Boucles en cauris', 'boucles_cauris'), ('Collier de perles', 'collier_perles'), ('Collier akan', 'collier_akan'), ('Chaîne dorée', 'chaine'), ('Bandeau en kita', 'bandeau'), ('Bracelets', 'bracelets'), ('Montre', 'montre')))]


def listes():
    chemin = os.path.join(soin.OUT, 'soin', 'tenues.txt')
    L = [x for x in open(chemin, encoding='utf-8').read().splitlines() if not x.startswith(('tenue|coiffure|', 'tenue|accessoire|'))]
    L += ['tenue|%s|%d|%s|%s' % (l, i, n, '|'.join(m)) for l, i, n, m in LISTE]
    open(chemin, 'w', encoding='utf-8').write('\n'.join(L) + '\n')


def range_(m, chemin, masque=None, attaches=None, homme=False):
    """Fait suivre la corpulence et les traits, puis écrit."""
    p = fb.peau(homme)
    return fb.ecrit(fb.suivre(m, p, attaches), soin.dossier(chemin), masque or [])


def crane_cache():
    import jeu
    return [('corps', jeu.morceau('tete/afro')['masques']['corps'][:len(jeu.morceau('f/corps')['v'])])]


def fait(nom):
    pend = lambda m: np.clip((1.67 - m.v[:, 1]) / .09, 0, 1)
    if nom in COIFFURES:
        f, a, plein = COIFFURES[nom]
        r = f(nom, *a)
        r, extra = r if isinstance(r, tuple) else (r, None)
        r = fb.serre(fb.colle(r, nom))
        s = [range_(r, 'tete/' + nom, crane_cache() if plein else None, pend(r) if r.v[:, 1].min() < 1.66 else None)]
        if extra:
            e = fb.serre(fb.colle(extra, extra[0].nom))
            s.append(range_(e, 'tete/' + extra[0].nom, None, pend(e) if e.v[:, 1].min() < 1.66 else None))
            nom += ' + ' + e.nom
        return nom, s
    if nom in COIFFES:
        f, a = COIFFES[nom]
        return nom, range_(fb.serre(fb.colle(f(nom, *a), nom)), 'tete/' + nom, crane_cache())
    if nom in OBJETS:
        f, a = OBJETS[nom]
        m = fb.serre(fb.colle(f(nom, *a), nom))
        return nom, range_(m, 'tete/' + nom, None, np.ones(len(m.v)) if nom.startswith(('coll', 'chaine')) else None)
    s = []
    for h in (False, True):
        m = fb.serre(fb.colle(POIGNETS[nom](nom, h), nom))
        s.append(range_(m, 'fh'[h] + '/' + nom, None, np.ones(len(m.v)), h))
    return nom, s


def enveloppe(nom):
    """La forme vue de très loin, tirée de la nouvelle coiffure."""
    import jeu
    lit = jeu.morceau
    soigne = os.path.join(soin.OUT, 'soin', 'tete', nom + '.bytes')
    jeu.morceau = lambda p: lit(soigne if p == 'tete/' + nom else p)
    return nom, soin.coque(nom)


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    voulu = sys.argv[2:]
    listes()
    lisiere(), gabarit(), tete(), fb.peau(False), fb.peau(True)
    N = [n for n in [*COIFFURES, *COIFFES, *OBJETS, *POIGNETS] if not voulu or n in voulu]
    with ProcessPoolExecutor(3) as x:
        P = [x.submit(f) for f in (planche_poils, planche_accessoires)] if not voulu or 'images' in voulu or 'rien' in voulu else []
        for r in x.map(fait, N):
            print(*r, flush=True)
        for r in x.map(enveloppe, [n for n in N if n in COIFFURES and n not in ('sous_coiffe', 'nattes_degrade', 'nattes_perles', 'nattes')] + (['deux_tons_bas'] if 'deux_tons' in N else [])):
            print('loin', *r, flush=True)
        for p in P:
            p.result()
    print('FINI')
