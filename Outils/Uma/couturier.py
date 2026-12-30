"""Lot 7 de la garde-robe : boubous, tuniques, ensembles en pagne et sandales.

Usage : UMA=<dossier d'UMA> python3 couturier.py <dossier de sortie> [morceaux et images…]
À lancer après tailleur.py et cordonnier.py : il complète soin/tenues.txt.
Un boubou se dessine bras le long du corps, comme on le porte, puis on le ramène à la pose du modèle.
Les motifs et les broderies sont des dessins à nous ; les marques sont inventées (marques.py).
"""
import os

os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import functools
import sys

import numpy as np

import cordonnier as co
import etoffes
import fabrique as fb
import marques
import soin
import tailleur
import vestiaire
from formes import Peau
from soin import N, dossier
from tissus import C, deborde, flou, raster, trait

HOMME = {'h': True, 'f': False}
COTES = ((-1, 'Left'), (1, 'Right'))
# Bras le long du corps : ce qu'il faut tourner depuis la pose du modèle.
BAISSE = np.radians(33)


def doux(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


@functools.lru_cache(None)
def epaules():
    K, W = fb.monde_repos()
    m = {K.b[h]['name']: W[h][:3, 3] for h in K.b}
    return {c: m[n + 'Arm'] for c, n in COTES}


def tourne(c):
    """Matrice qui baisse le bras du côté c, autour de l'épaule."""
    a = -BAISSE * c
    R = np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]])
    o = epaules()[c]
    return np.c_[R, o - R @ o]


@functools.lru_cache(None)
def corps_baisse(sexe):
    """Le corps, bras baissés, et la part de bras de chaque point."""
    B = fb.corps(HOMME[sexe])
    v = B.v.copy()
    part = np.zeros(len(v))
    for c, n in COTES:
        k = np.array([[x.startswith((n + 'Arm', n + 'ForeArm', n + 'Hand')) for x in r] for r in B.os])
        w = (k * B.w).sum(1)
        T = tourne(c)
        v += w[:, None] * (B.v @ T[:, :3].T + T[:, 3] - B.v)
        part += w
    return B, v, part


CZ = lambda y: -.030 - .034 * np.clip((y - 1.42) / .22, 0, 1)
Y_ = np.arange(1.70, .05, -.02)
A = 96


@functools.lru_cache(None)
def enveloppe(sexe, bras):
    """Rayon de l'enveloppe du corps, par hauteur et par angle (0 devant, positif vers la droite de l'image). bras : jusqu'où ils comptent."""
    B, v, part = corps_baisse(sexe)
    q = v if bras else v[part < .45]
    a = np.arange(A) / A * 2 * np.pi
    D = np.c_[np.sin(a), np.cos(a)]
    co_ = np.cos(a[:, None] - a[None])
    R = []
    for y in Y_:
        z = q[np.abs(q[:, 1] - y) < .022][:, [0, 2]] - [0, CZ(y)]
        h = (z @ D.T).max(0)
        R.append(np.where(co_ > .05, h[None] / np.maximum(co_, .05), 9).min(1))
    R = np.array(R)
    for _ in range(3):
        R = (np.roll(R, 1, 1) + 2 * R + np.roll(R, -1, 1)) / 4
    return R


def lit(R, y, a):
    i = np.clip((Y_[0] - y) / .02, 0, len(Y_) - 1.001)
    j = (a / (2 * np.pi) % 1) * A
    i0, j0 = i.astype(int), j.astype(int) % A
    u, w = i - i0, j - np.floor(j)
    j1 = (j0 + 1) % A
    return (R[i0, j0] * (1 - w) + R[i0, j1] * w) * (1 - u) + (R[i0 + 1, j0] * (1 - w) + R[i0 + 1, j1] * w) * u


# --- Le tissu, en grilles --------------------------------------------------

class Tissu:
    """Des nappes de tissu : place au repos, place portée, place sur l'étoffe (mètres) et planche."""

    def __init__(s, nom):
        s.nom, s.v, s.f, s.uv, s.T, s.n = nom, [], [], [], [[], [], []], 0

    def nappe(s, P, F, case, garde=None, pas=(1, 2, 4), centre=None):
        """P : rangs × colonnes × 3. garde : rangs conservés de loin. centre : l'intérieur, pour tourner les faces dehors."""
        r, c = P.shape[:2]
        x0, y0, x1, y1 = case
        d = np.r_[0, np.cumsum(np.maximum(np.linalg.norm(np.diff(P, axis=0), axis=2).mean(1), 1e-5))]
        U = np.stack(np.broadcast_arrays(np.linspace(x0, x1, c)[None], (y1 - (y1 - y0) * d / d[-1])[:, None]), 2)
        rangs = [np.arange(r)] + [np.array(g) for g in (garde or [sorted({*range(0, r, k), r - 1}) for k in (2, 4)])]
        for k in range(3):
            i, j = rangs[k], np.unique(np.r_[np.arange(0, c, pas[k]), c - 1])
            q = i[:, None] * c + j[None] + s.n
            a, b, e, f = q[:-1, :-1].ravel(), q[:-1, 1:].ravel(), q[1:, :-1].ravel(), q[1:, 1:].ravel()
            T = np.concatenate([np.c_[a, e, b], np.c_[b, e, f]])
            V = P.reshape(-1, 3)
            t = T - s.n
            no = np.cross(V[t[:, 1]] - V[t[:, 0]], V[t[:, 2]] - V[t[:, 0]])
            ok = np.linalg.norm(no, axis=1) > 1e-11
            dehors = V[t].mean(1) - (centre(V[t].mean(1)) if centre else V.mean(0))
            m = P.shape[0] * 3 // 4 * c
            loin = (no * dehors)[(t < m).all(1)].sum()
            T = T[ok] if loin > 0 else T[ok][:, ::-1]
            s.T[k].append(T)
        s.v.append(P.reshape(-1, 3))
        s.f.append(F.reshape(-1, F.shape[-1]))
        s.uv.append(U.reshape(-1, 2))
        s.n += r * c

    def ferme(s, repos=None):
        s.v, s.f, s.uv = map(np.concatenate, (s.v, s.f, s.uv))
        s.T = [np.concatenate(t) for t in s.T]
        s.repos = s.v if repos is None else repos(s.v)
        return s

    def morceau(s, os_, w):
        o = np.argsort(-w, 1, kind='stable')[:, :4]
        w = np.take_along_axis(w, o, 1)
        n = soin.normales(s.repos, s.T[0])
        return fb.Morceau(s.nom, s.repos, n, s.uv, np.array(os_, object)[o], w / w.sum(1, keepdims=True), s.T)


OS = ['Hips', 'LowerBackAdjust', 'SpineAdjust', 'Spine1Adjust', 'LeftArmAdjust', 'LeftForeArmAdjust', 'RightArmAdjust', 'RightForeArmAdjust', 'LeftUpLegAdjust', 'LeftLegAdjust', 'RightUpLegAdjust', 'RightLegAdjust']


def attaches(v, bras=False, tendu=0., ample=0., genou=(.70, .22)):
    """Le buste porte le haut, les deux cuisses puis les mollets se partagent le bas ; bras : le pan de côté suit le bras."""
    x, y, z = v.T
    w = np.zeros((len(v), len(OS)))
    b = np.zeros(len(v))
    if bras:
        for c, n in COTES:
            o = epaules()[c]
            long = (v - o) @ [np.cos(np.radians(43) + BAISSE) * c, -np.sin(np.radians(43) + BAISSE), 0]
            k = doux((x * c - .135) / .085) * doux((y - 1.035) / .05)
            av = doux((long - .27) / .12)
            w[:, OS.index(n + 'ArmAdjust')] = k * (1 - av)
            w[:, OS.index(n + 'ForeArmAdjust')] = k * av
            b += k
    # ample : vers l'ourlet, chaque jambe n'entraîne qu'une partie du tour, et la jupe ne se soulève plus derrière en marchant.
    t = doux(x / (.30 + ample * doux((.95 - y) / .45)) + .5)
    j = doux((1.10 - y) / .18) * .98
    # genou : hauteur où le tissu commence à suivre le mollet, et sur quelle longueur ; trop court, il fait une pointe en course.
    # tendu : entre les genoux, le devant reste porté par les cuisses et ne plonge pas une fois assis.
    bas = doux((genou[0] - y) / genou[1]) * .85 * (1 - tendu * np.exp(-(x / .07) ** 2) * doux((z - CZ(y)) / .06 + .5))
    for c, n, q in ((-1, 'Left', 1 - t), (1, 'Right', t)):
        w[:, OS.index(n + 'UpLegAdjust')] = j * q * (1 - bas) * (1 - b)
        w[:, OS.index(n + 'LegAdjust')] = j * q * bas * (1 - b)
    r = (1 - j) * (1 - b)
    h = np.clip(np.interp(y, [1.08, 1.20, 1.34, 1.50], [0, 1, 2, 3]), 0, 3)
    for i in range(4):
        w[:, i] = r * np.clip(1 - np.abs(h - i), 0, 1)
    return w


def releve(w):
    """Ramène les points portés bras baissés à la pose du modèle."""
    def f(v):
        r = v.copy()
        for c, n in COTES:
            k = w[:, OS.index(n + 'ArmAdjust')] + w[:, OS.index(n + 'ForeArmAdjust')]
            T = tourne(c)
            q = k > 1e-4
            M = np.eye(3)[None] + k[q, None, None] * (T[:, :3] - np.eye(3))[None]
            r[q] = np.linalg.solve(M, (v[q] - k[q, None] * T[:, 3])[..., None])[..., 0]
        return r
    return f


def corpulence(m, porte, sexe):
    """Le ventre et les hanches poussent le tissu ample comme ils poussent la peau la plus proche."""
    B, v, part = corps_baisse(sexe)
    ok = np.nonzero(part < .5)[0]
    I = np.zeros((len(porte), 12), int)
    P = np.zeros((len(porte), 12))
    for i in range(0, len(porte), 400):
        d = np.linalg.norm((porte[i:i + 400, None] - v[ok][None]) * [1, 1.6, 1], axis=2)
        j = np.argpartition(d, 12, 1)[:, :12]
        e = np.take_along_axis(d, j, 1)
        p = np.exp(-(e - e.min(1, keepdims=True)) / .015)
        I[i:i + 400], P[i:i + 400] = ok[j], p / p.sum(1, keepdims=True)
    m.formes = {k: (a[I] * P[..., None]).sum(1) for k, a in B.formes.items() if k in fb.FORMES_CORPS}
    return m


# --- Boubou ----------------------------------------------------------------

# bas : ourlet ; manche : hauteur où s'arrête le pan de bras ; ample : aisance en bas ; plis : profondeur des plis.
ROBES = {
    ('h', 'boubou'): dict(bas=.17, manche=1.10, ample=.090, plis=.013, fente=.045),
    ('f', 'boubou'): dict(bas=.13, manche=1.09, ample=.115, plis=.015, fente=.030),
}


def encolure(sexe, a):
    """L'encolure ronde, un peu fendue devant : hauteur et rayon selon l'angle."""
    plan, _ = tailleur.encolure(sexe)
    f = np.angle(np.exp(1j * a))
    r = .088 + .012 * np.cos(f)
    z = -.062 + np.cos(f) * r
    y = np.polyval(plan, np.minimum(z, .0)) - .010 * np.clip(np.cos(f), 0, 1)
    return y - ROBES[sexe, 'boubou']['fente'] * np.exp(-(f / .30) ** 2), r


def bas_robe(sexe, y, a, plis=True):
    """La robe sous les manches : elle ne rentre jamais sous les hanches et s'élargit vers l'ourlet."""
    c = ROBES[sexe, 'boubou']
    f = np.angle(np.exp(1j * a))
    t = np.clip((1.30 - y) / (1.30 - c['bas']), 0, 1)
    E = enveloppe(sexe, False).copy()
    E[Y_ <= 1.40] = np.maximum.accumulate(E[Y_ <= 1.40], 0)
    r = lit(E, y, a) + .024 + c['ample'] * t * (.55 + .45 * np.abs(np.sin(f)))
    return r + c['plis'] * t ** .8 * np.cos(7 * f + .9 * np.sin(2 * f + .6) + .5 * np.sin(5 * f)) if plis else r


def haut_robe(sexe, y, a, plis=True):
    """Le haut enveloppe aussi les bras. Devant et derrière, il rejoint le bas sans marche."""
    c = ROBES[sexe, 'boubou']
    f = np.angle(np.exp(1j * a))
    r = lit(enveloppe(sexe, True), y, a) + .010 + .016 * doux((1.55 - y) / .35)
    if plis:
        r = r + .0045 * doux((1.50 - y) / .3) * np.cos(9 * f + np.sin(3 * f))
    # Le poing ne gonfle pas le bas de la manche.
    r = np.minimum(r, lit(enveloppe(sexe, True), np.full(np.shape(a), 1.27), a) + .040)
    k = doux((c['manche'] + .30 - y) / .30) * (1 - flanc(a))
    return r * (1 - k) + bas_robe(sexe, y, a, plis) * k


def flanc(a):
    """1 sur les côtés, où la manche s'ouvre ; 0 devant et derrière."""
    return doux((np.abs(np.sin(a)) - .55) / .25)


def pli(a):
    """Comme flanc, en plus doux : la manche se ferme sur la robe sans coin."""
    return doux((np.abs(np.sin(a)) - .30) / .55)


def rayon_robe(sexe, y, a, plis=True):
    k = y < ROBES[sexe, 'boubou']['manche']
    return np.where(k, bas_robe(sexe, y, a, plis), haut_robe(sexe, y, a, plis))


@functools.lru_cache(None)
def peau_baissee(sexe):
    import copy
    B, v, _ = corps_baisse(sexe)
    m = copy.copy(B)
    m.v, m.n = v, soin.normales(v, B.niv[0])
    return Peau(m)


OS_ROBE = OS + ['Spine1', 'LeftShoulderAdjust', 'RightShoulderAdjust', 'LeftTrapezius', 'RightTrapezius', 'NeckAdjust']


def attaches_robe(sexe, v, manche):
    """manche : 1 pour le pan qui suit le bras, 0 pour la robe dessous. Aux épaules, le tissu suit la peau."""
    w = np.c_[attaches(v, True), np.zeros((len(v), len(OS_ROBE) - len(OS)))]
    w0 = np.c_[attaches(v), np.zeros((len(v), len(OS_ROBE) - len(OS)))]
    w = w * manche[:, None] + w0 * (1 - manche[:, None])
    h = np.nonzero(v[:, 1] > 1.42)[0]
    B, _, _ = corps_baisse(sexe)
    I, P = peau_baissee(sexe).proches(v[h], None, 8)
    s = np.zeros((len(h), len(OS_ROBE)))
    for j, n in enumerate(OS_ROBE):
        s[:, j] = (((B.os == n) * B.w).sum(1)[I] * P).sum(1)
    s /= np.maximum(s.sum(1, keepdims=True), 1e-6)
    k = doux((v[h, 1] - 1.42) / .10)[:, None]
    w[h] = w[h] * (1 - k) + s * k
    return w


@functools.lru_cache(None)
def robe(sexe):
    c = ROBES[sexe, 'boubou']
    n = 72
    a = np.linspace(-np.pi, np.pi, n + 1)
    yn, rn = encolure(sexe, a)
    m = (1.60 - c['manche']) / (1.60 - c['bas'])
    dessus = np.r_[0, .004, .010, .018, .028, .042, .060, .085, .12, .17, .23, .29, m - .035, m]
    dessous = np.r_[m, m + .012, m + .035, np.linspace(m + .09, 1, 11)]
    P, manche = [], []
    for q in dessus:
        y = yn + (1.60 - yn) * doux(q / m) + (c['bas'] - 1.60) * q
        r = haut_robe(sexe, y, a)
        k = doux(q / .030)
        r = np.maximum(rn + .004 * (q > 0), rn * (1 - k) + r * k) if q < .03 else r
        P.append(np.c_[np.sin(a) * r, y, CZ(y) * k + -.062 * (1 - k) + np.cos(a) * r])
        manche.append(np.ones(n + 1))
    for i, q in enumerate(dessous):
        # Sur les côtés, la robe part un peu plus haut, dans la manche : un fond de tissu ferme l'ouverture.
        y = 1.60 + (c['bas'] - 1.60) * q + np.array([0, .012, .010, 0])[min(i, 3)] * pli(a) - (.004 if i == 0 else 0)
        r = bas_robe(sexe, y, a)
        # Un soufflet relie le bord de la manche à la robe : elle ne bâille jamais, quel que soit le geste.
        g = (.97, .62, .28, 0)[min(i, 3)]
        r = r * (1 - g) + np.maximum(r, haut_robe(sexe, np.full(n + 1, c['manche']), a) * .985) * g
        P.append(np.c_[np.sin(a) * r, y, CZ(y) + np.cos(a) * r])
        manche.append(np.full(n + 1, g))
    k = len(P)
    # L'ourlet se retourne vers l'intérieur.
    for d, e in ((.006, .001), (.010, .050)):
        P.append(P[k - 1] - np.c_[np.sin(a) * d, 0 * a - e, np.cos(a) * d])
        manche.append(np.zeros(n + 1))
    P = np.array(P)
    # Sur l'étoffe : à plat, comme le rectangle de tissu dont il est taillé.
    r = bas_robe(sexe, np.full(n + 1, .80), a, False)
    L = np.r_[0, np.cumsum(np.hypot(np.diff(np.sin(a) * r), np.diff(np.cos(a) * r)))]
    L -= L[n // 2]
    haut = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=2).mean(1))]
    F = np.stack([np.tile(L, (len(P), 1)), P[:, :, 1], np.tile(haut[:, None], (1, n + 1))], 2)
    T = Tissu('boubou')
    cles = [0, 3, 6, 8, 10, 12, 13, 14, 16, 18, 21, 24, len(P) - 3, len(P) - 1]
    cles = sorted({i for i in cles if i < len(P)})
    T.nappe(P, F, (.01, .01, .99, .99), [cles, [0, 6, 10, 13, 14, 18, len(P) - 3]], (1, 2, 6), lambda q: np.c_[0 * q[:, 0], q[:, 1] - .02, CZ(q[:, 1])])
    # Le tissu repose sur les épaules au lieu de les couper.
    v = np.concatenate(T.v)
    f0 = np.concatenate(T.T[0])
    x = fb.Morceau('boubou', v.copy(), soin.normales(v, f0), None, None, None, [f0])
    pe = peau_baissee(sexe)
    for _ in range(3):
        x = fb.ecarte(x, pe, .016)
    # L'épaule s'arrondit : le tissu glisse du cou au bras au lieu de former un coin.
    q = x.v.reshape(P.shape)
    cote = (doux((np.abs(np.sin(a)) - .25) / .45) * (np.arange(len(P))[:, None] >= 5))[..., None] * doux((q[..., 1:2] - 1.24) / .10)
    for _ in range(30 if sexe == 'h' else 14):
        g = q.copy()
        g[1:-1] = (q[:-2] + 2 * q[1:-1] + q[2:]) / 4
        g[:, 1:-1] = (g[:, :-2] + 4 * g[:, 1:-1] + g[:, 2:]) / 6
        q = q * (1 - cote) + g * cote
    q[:, -1] = q[:, 0]
    x.v = q.reshape(-1, 3)
    for _ in range(2):
        x = fb.ecarte(x, pe, .014)
    z = doux((v[:, 1] - 1.30) / .12)[:, None]
    # Les colonnes des deux bouts sont la même couture.
    v = v * (1 - z) + x.v * z
    T.v = [v]
    w = attaches_robe(sexe, v, np.concatenate(manche))
    T.ferme(releve(w))
    T.w = w
    return T


def boubou(sexe):
    T = robe(sexe)
    m = corpulence(T.morceau(OS_ROBE, T.w), T.v, sexe)
    # Ce que le tissu recouvre ne se dessine plus.
    B, v, part = corps_baisse(sexe)
    a = np.arctan2(v[:, 0], v[:, 2] - CZ(v[:, 1]))
    c = ROBES[sexe, 'boubou']
    yn, rn = encolure(sexe, a)
    r = np.hypot(v[:, 0], v[:, 2] - CZ(v[:, 1]))
    cache = (r < rayon_robe(sexe, v[:, 1], a, False) - .006) & (v[:, 1] < yn - .035) & (v[:, 1] > c['bas'] + .16)
    cache &= (part < .3) | (v[:, 1] > c['manche'] + .075)
    cache |= (v[:, 1] > c['manche'] + .075) & (v[:, 1] < yn + .030) & (r > rn + .012)
    cache |= (v[:, 1] > c['manche'] + .075) & ((v[:, 1] < yn + .075) & (r > rn + .024) | (v[:, 1] < yn - .010) & (r > rn + .005))
    return 'boubou', fb.ecrit(m, dossier(sexe + '/boubou'), [('corps', cache)])


# --- Pans, basques et jupes longues ----------------------------------------

def coupe_a(m, y, dessus=.0):
    """Contour d'un vêtement à la hauteur y : son rayon autour de l'axe du corps, 96 directions."""
    a = np.arange(A) / A * 2 * np.pi
    T = m.v[m.niv[0]]
    pts = []
    for i, j in ((0, 1), (1, 2), (2, 0)):
        p, q = T[:, i], T[:, j]
        k = (p[:, 1] - y) * (q[:, 1] - y) < 0
        f = ((y - p[k, 1]) / (q[k, 1] - p[k, 1]))[:, None]
        pts.append(p[k] * (1 - f) + q[k] * f)
    q = np.concatenate(pts)
    q = q[np.abs(q[:, 0]) < .30]
    b, r = np.arctan2(q[:, 0], q[:, 2] - CZ(y)), np.hypot(q[:, 0], q[:, 2] - CZ(y))
    d = np.abs(np.angle(np.exp(1j * (a[:, None] - b[None]))))
    R = np.array([r[z < .07].max() if (z < .07).any() else np.nan for z in d])
    R = np.interp(np.arange(A), np.nonzero(~np.isnan(R))[0], R[~np.isnan(R)])
    return (np.roll(R, 1) + 2 * R + np.roll(R, -1)) / 4 + dessus


def pan(T, sexe, haut, bas, evase, case, depart=None, ondes=(0, 0.), serre=None, rangs=16, col=72, chute=1.2, pend=0., aise=.009):
    """Un tour de tissu de haut en bas. evase : aisance à l'ourlet. ondes : nombre et profondeur des godets. serre : hauteur jusqu'où il moule. pend : l'ourlet descend derrière."""
    a = np.linspace(-np.pi, np.pi, col + 1)
    E = enveloppe(sexe, False).copy()
    k = Y_ <= 1.04
    E[k] = np.maximum.accumulate(E[k], 0)
    P = []
    for t in np.linspace(0, 1, rangs):
        y = haut + (bas - haut) * t - pend * t * np.clip(-np.cos(a), 0, 1)
        r = lit(E, y, a) + aise
        if serre is not None:
            q = np.clip((serre - y) / (serre - bas), 0, 1)
        else:
            q = np.full(col + 1, t)
        r = r + evase * q ** chute + ondes[1] * q ** chute * np.cos(ondes[0] * a + .7 * np.sin(2 * a))
        if depart is not None:
            d = np.interp((a / (2 * np.pi) % 1) * A, np.arange(A + 1), np.r_[depart, depart[0]])
            z = doux(t * 2.2)
            r = np.maximum(d * (1 - z) + r * z, np.where(t < .35, d - .004, 0))
        P.append(np.c_[np.sin(a) * r, y, CZ(y) + np.cos(a) * r])
    for d, e in ((.005, .001), (.008, .035)):
        P.append(P[rangs - 1] - np.c_[np.sin(a) * d, 0 * a - e, np.cos(a) * d])
    P = np.array(P)
    m = P[rangs // 2]
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(m, axis=0)[:, [0, 2]], axis=1))]
    L -= L[col // 2]
    h = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=2).mean(1))]
    F = np.stack([np.tile(L, (len(P), 1)), P[..., 1], np.tile(h[:, None], (1, col + 1))], 2)
    T.nappe(P, F, case, None, (1, 2, 4) if col > 40 else (1, 2, 3), lambda q: np.c_[0 * q[:, 0], q[:, 1], CZ(q[:, 1])])
    return P


def volant(T, m, c, debut, fin, evase, case, ondes=(7, .010)):
    """Un volant au bout de la manche, autour du bras au repos."""
    o = epaules()[c]
    d = np.array([.415 * c, -.389, -.010])
    d /= np.linalg.norm(d)
    e = np.array([0, 0, 1.])
    f = np.cross(d, e)
    f *= np.sign(f[1])
    e = np.cross(f, d)
    q = m.v - o
    s = q @ d
    k = (np.abs(s - debut) < .025) & (np.abs(m.v[:, 0]) > .20)
    ce = (q[k] - s[k, None] * d).mean(0)
    p = q[k] - s[k, None] * d - ce
    r0 = np.linalg.norm(p, axis=1).max() + .004
    a = np.linspace(-np.pi, np.pi, 37)
    P = []
    for t in np.linspace(0, 1, 7):
        l = debut + (fin - debut) * t
        r = r0 + evase * t ** 1.2 + ondes[1] * t * np.cos(ondes[0] * a)
        P.append(o + ce + d * l + (np.cos(a) * r)[:, None] * f + (np.sin(a) * r)[:, None] * e)
    # Le bas du volant tombe un peu.
    P.append(P[-1] - .006 * (np.cos(a)[:, None] * f + np.sin(a)[:, None] * e))
    P = np.array(P)
    F = np.stack([np.tile(a * .075, (len(P), 1)), np.tile(np.linspace(1.4, 1.4 - (fin - debut), len(P))[:, None], (1, 37)), np.tile(np.linspace(0, fin - debut, len(P))[:, None], (1, 37))], 2)
    T.nappe(P, F, case, [[0, 3, 6, 7], [0, 6]], (1, 2, 4), lambda z: o + ce + ((z - o - ce) @ d)[:, None] * d)


def attache_bras(v, tendu=0., ample=0., genou=(.70, .22)):
    w = attaches(v, tendu=tendu, ample=ample, genou=genou)
    k = np.zeros(len(v), bool)
    for c, n in COTES:
        q = (v[:, 0] * c > .205) & (v[:, 1] > 1.34)
        w[q] = 0
        w[q, OS.index(n + 'ArmAdjust')] = 1
        k |= q
    return w


VESTE_COUPE = {'h': 1.150, 'f': 1.300}


@functools.lru_cache(None)
def corsage_coupe():
    m = tailleur.habit('tshirt_turquoise', False)
    # Pincé à la taille : la camisole épouse le buste.
    k = np.exp(-((m.v[:, 1] - 1.31) / .07) ** 2) * (np.abs(m.v[:, 0]) < .3)
    B = fb.corps(False)
    p = fb.peau(False)
    I, P = p.proches(m.v, None, 5)
    b, n = (B.v[I] * P[..., None]).sum(1), (p.n[I] * P[..., None]).sum(1)
    n /= np.linalg.norm(n, axis=1, keepdims=True)
    d = ((m.v - b) * n).sum(1)
    m.v = m.v - n * (np.clip(d - .008, 0, .05) * k)[:, None]
    m = tailleur.coupe(m, np.where(np.abs(m.v[:, 0]) < .3, m.v[:, 1] - (VESTE_COUPE['f'] - .012), 1))
    m.nom = 'corsage'
    return fb.serre(m)


@functools.lru_cache(None)
def tissu(sexe, nom):
    """Les pièces en grille, sauf le boubou."""
    T = Tissu(nom)
    if nom == 'volants':
        m = corsage_coupe()
        pan(T, sexe, VESTE_COUPE['f'], 1.075, .055, (.01, .51, .99, .99), coupe_a(m, VESTE_COUPE['f'], .002), (10, .013), rangs=11, chute=.9, pend=.03)
        volant(T, m, -1, .128, .250, .045, (.01, .01, .49, .49))
        volant(T, m, 1, .128, .250, .045, (.51, .01, .99, .49))
        return T.ferme()
    if nom == 'pan':
        m = tailleur.habit(tailleur.VESTE['h'], True)
        pan(T, sexe, VESTE_COUPE['h'], .52, .062, (.01, .01, .99, .99), coupe_a(basque_h(), VESTE_COUPE['h'], .001), (6, .006), rangs=16, chute=1., aise=.020)
        return T.ferme()
    c = {'jupe_sirene': dict(evase=.085, ondes=(9, .020), serre=.62, bas=.10, chute=1.1, pend=.02), 'jupe_droite': dict(evase=.020, ondes=(5, .006), serre=1.0, bas=.12, chute=1.), 'jupe_midi': dict(evase=.120, ondes=(11, .020), serre=1.10, bas=.42, chute=.9)}[nom]
    pan(T, sexe, 1.225, c['bas'], c['evase'], (.01, .01, .99, .99), None, c['ondes'], c['serre'], 24, chute=c['chute'], pend=c.get('pend', 0))
    return T.ferme()


@functools.lru_cache(None)
def basque_h():
    """Le haut de la tunique : la veste à col mao, coupée à la taille."""
    import jeu
    m = tailleur.habit(tailleur.VESTE['h'], True)
    plan, centre = tailleur.encolure('h')
    m = tailleur.coupe(m, np.polyval(plan, m.v[:, 2]) + tailleur.COUPES['h']['mao']['col'] - m.v[:, 1])
    t = np.clip((np.abs(m.v[:, 0]) - .36) / .22, 0, 1)[:, None] * (m.v[:, 1] > 1.1)[:, None]
    m.v = m.v + t * (np.c_[np.sign(m.v[:, 0]) * .83, np.full(len(m.v), -.55), np.full(len(m.v), -.05)] * .034)
    m = tailleur.coupe(m, np.where(np.abs(m.v[:, 0]) < .32, m.v[:, 1] - (VESTE_COUPE['h'] - .012), 1))
    m.nom = 'tunique'
    return fb.serre(m)


def raccord(m, sexe):
    """À la taille, les deux pièces se rejoignent sans marche d'ombre."""
    k = (np.exp(-((m.v[:, 1] - VESTE_COUPE[sexe]) / .035) ** 2) * (np.abs(m.v[:, 0]) < .30))[:, None]
    r = np.c_[m.v[:, 0], 0 * m.v[:, 0], (m.v[:, 2] - CZ(m.v[:, 1])) * 1.6]
    r /= np.linalg.norm(r, axis=1, keepdims=True) + 1e-9
    m.n = m.n * (1 - k) + r * k
    m.n /= np.linalg.norm(m.n, axis=1, keepdims=True) + 1e-9
    return m


def piece(a):
    sexe, nom = a
    B = fb.corps(HOMME[sexe])
    if nom == 'boubou':
        return (sexe,) + boubou(sexe)
    if nom in ('tunique', 'corsage'):
        m = raccord(basque_h(), sexe) if nom == 'tunique' else corsage_coupe()
        k = fb.dedans(fb.bouche(fb.couvert(B.v, B.n, m), B), B.v)
        return sexe, nom, fb.ecrit(m, dossier(sexe + '/' + nom), [('corps', k)])
    T = tissu(sexe, nom)
    m = corpulence(T.morceau(OS, attache_bras(T.v, .22 if nom == 'pan' else 0.)), T.v, sexe)
    if nom == 'pan':
        m = raccord(m, sexe)
    M = []
    bas = {'volants': 1.075, 'pan': .52, 'jupe_sirene': .10, 'jupe_droite': .12, 'jupe_midi': .42}[nom]
    haut = {'volants': 1.30, 'pan': 1.15}.get(nom, 1.225)
    torse = np.array(['Arm' not in x and 'Hand' not in x for x in B.os[:, 0]])
    if nom != 'volants':
        M.append(('corps', torse & (B.v[:, 1] > bas + .13) & (B.v[:, 1] < haut - .02)))
    return sexe, nom, fb.ecrit(m, dossier(sexe + '/' + nom), M)


# --- Images des tissus -----------------------------------------------------

class Toile(etoffes.Piece):
    """Une pièce en grille, dépliée : la place portée et la place sur l'étoffe se lisent directement."""

    def __init__(s, sexe, nom):
        T = robe(sexe) if nom == 'boubou' else tissu(sexe, nom)

        class M:
            pass
        q = lambda a: np.c_[a[:, 0], -a[:, 2], a[:, 1]]
        m = M()
        m.v, m.uv, m.lod = q(T.v), T.uv, lambda e: T.T[0]
        m.n = q(soin.normales(T.v, T.T[0]))
        s.nom = nom
        s.P, s.m = raster(m, N, e=-1e-6)
        m.v, m.n = q(np.c_[T.f, 0 * T.f][:, :3]), m.n * 0
        F, _ = raster(m, N, e=-1e-6)
        s.x, s.y, s.z = s.P[..., 0], s.P[..., 1], s.P[..., 2]
        s.u, s.w, s.l = F[..., 0], F[..., 1], F[..., 2]
        s.ax, s.devant, s.boucles = np.abs(s.x), s.P[..., 5] > .1, []
        s.h, s.v = np.zeros_like(s.x), np.ones_like(s.x)
        s.ourlet_ = np.where(s.m, s.w - s.w[s.m].min(), 1)

    def drape(s, force, graine):
        """De longs plis qui tombent, rares et inégaux."""
        k = np.clip(.25 + soin.nappe(s.u / .16, s.w / .5, graine), 0, 1.1)
        s.h += force * k * soin.sillons(s.u + .03 * np.sin(s.w * 7), s.w * .15, .075, graine + 1)
        s.h += .35 * force * soin.nappe(s.u / .09, s.w / .22, graine + 2)


def fil(p, k, relief=.0012):
    """Broderie : des points serrés en relief."""
    k = np.clip(k, 0, 1)
    p.h += relief * k
    p.v *= 1 - .20 * k * (.5 + .5 * np.sin((p.x + p.y) * 2 * np.pi / .0036))
    return k[..., None]


def spirale(x, y, r, tours=1.6, l=.0030):
    """Une volute de rayon r."""
    d, t = np.hypot(x, y), np.arctan2(y, x)
    b = r / (2 * np.pi * tours)
    e = np.abs((d / b - t + np.pi) % (2 * np.pi) - np.pi) * b
    return np.clip((l - e) / .0012, 0, 1) * (d < r)


def broderie(p, sexe, style):
    """Dessins à nous. plastron : grande broderie de cérémonie ; galon : tour du cou et fente ; pluie : semis sous le galon."""
    a = np.arctan2(p.x, p.z - CZ(p.y))
    yn, _ = encolure(sexe, a)
    bord = p.l
    k = np.clip((.0035 - np.abs(bord - .010)) / .0012, 0, 1) + np.clip((.0022 - np.abs(bord - .036)) / .0012, 0, 1)
    # Une guirlande entre les deux galons.
    t = p.u if sexe == 'h' else p.u * .8
    q = (a * .115) % .026 - .013
    k += np.clip((.0021 - np.abs(np.hypot(q, bord - .023) - .0062)) / .001, 0, 1)
    d = p.devant & (p.z > 0)
    y0 = yn.min()
    x, y = p.x, p.y - y0
    if style == 'plastron':
        # Une longue languette en ogive, trois liserés, remplie de volutes.
        long, large = .34, .088
        s = np.clip(-y / long, 0, 1)
        l = large * np.sqrt(np.clip(1 - s ** 3.2, 0, 1)) * (.80 + .20 * np.cos(s * np.pi))
        e = np.where(d & (y < .02) & (y > -long - .01), l - np.abs(x), -1)
        for z, w in ((.003, .0030), (.011, .0016), (.016, .0016)):
            k += np.clip((w - np.abs(e - z)) / .001, 0, 1) * (e > -.004)
        dans = e > .020
        pas = .064
        i = np.floor(-y / pas)
        yy = (-y % pas) - pas / 2
        k += dans * (spirale(np.abs(x) - .034, yy * np.where(i % 2, 1, -1), .027) + spirale(x, yy, .0085, 1., .0022))
        k += dans * np.clip((.0016 - np.abs(np.abs(x) - .0035)) / .001, 0, 1) * (np.abs(yy) > .010)
        # La pointe finit par un losange ajouré.
        o = np.abs(x) + np.abs(y + long + .030) * .8
        k += d * np.clip((.0030 - np.abs(o - .020)) / .001, 0, 1) + d * (o < .008)
    elif style == 'galon':
        for z in (.010, .019):
            k += d * np.clip((.0018 - np.abs(np.abs(x) - z)) / .001, 0, 1) * (y < .01) * (y > -.25)
        k += d * (y > -.25) * (y < 0) * np.clip((.0018 - np.abs(np.abs(((y / .024) % 1 - .5)) * .024 - np.abs(x) * .55)) / .001, 0, 1) * (np.abs(x) < .010)
        o = np.abs(x) + np.abs(y + .275) * .8
        k += d * np.clip((.0028 - np.abs(o - .022)) / .001, 0, 1)
    else:
        r = np.hypot(p.x, (p.y - y0) * .9)
        for i in range(5):
            z = .10 + .045 * i
            n_ = 13 + 4 * i
            f = np.arctan2(p.x, -(p.y - y0))
            g = (f / np.pi * n_) % 1 - .5
            k += d * (np.abs(f) < 1.9) * np.clip((.0052 - .0006 * i - np.abs(g) * np.pi / n_ * r * .8 - np.abs(r - z) * .45) / .0015, 0, 1)
    # Bas des manches et ourlet.
    m = ROBES[sexe, 'boubou']['manche']
    k += np.clip((.0030 - np.abs(np.abs(p.y - m) - .020)) / .001, 0, 1) * (p.ax > .20) * (p.y > m) * (bord < bord[(p.y < m) & p.m].min()) * (style != 'galon')
    k += np.clip((.0030 - np.abs(p.ourlet_ - .035)) / .001, 0, 1) + (style == 'plastron') * np.clip((.0018 - np.abs(p.ourlet_ - .046)) / .001, 0, 1)
    return np.clip(k, 0, 1)


def im_boubou(sortie, sexe, matiere, args=(), style='plastron', teinte='e9cf86', mou=1.):
    p = Toile(sexe, 'boubou')
    p.drape(.0052 * mou, len(sortie) * 3)
    p.h *= .15 + .85 * np.clip((p.l - .03) / .10, 0, 1)
    c = getattr(vestiaire, matiere)(p, p.u, p.w, *args)
    k = fil(p, broderie(p, sexe, style))
    if teinte is None:
        # La couleur appartient au joueur : la broderie est juste plus claire.
        c = c * (1 - k) + .98 * k
    else:
        c = c * (1 - k) + C(teinte) * k
    p.ourlet(p.ourlet_, .018)
    # L'ombre sous le pan de bras.
    dessous = p.l > p.l[(p.y < ROBES[sexe, 'boubou']['manche']) & p.m].min()
    p.v *= 1 - .45 * np.clip((p.y - ROBES[sexe, 'boubou']['manche'] + .03) / .06, 0, 1) * dessous * flanc(np.arctan2(p.x, p.z - CZ(p.y)))
    return p.fini(sortie, c, .012)


def im_pan(sortie, sexe, nom, matiere, args=(), bande=None, plis=.0035):
    """bande : (matière, arguments, hauteur) d'un parement au bas."""
    p = Toile(sexe, nom)
    p.drape(plis, len(sortie) * 5)
    c = getattr(vestiaire, matiere)(p, p.u, p.w, *args)
    o = p.ourlet_
    if nom == 'volants':
        # Trois morceaux sur la même planche : l'ourlet se compte du haut.
        jj = 1 - (np.arange(N) + .5) / N
        basque = np.tile((jj > .5)[:, None], (1, N))
        o = np.where(basque, .245 - p.l, .125 - p.l)
        fronce = np.clip(1 - p.l / .07, 0, 1)
        p.h += .0022 * fronce * np.sin(p.u * 2 * np.pi / .015 + 1.3 * np.sin(p.u * 60))
        p.v *= 1 - .20 * np.exp(-(p.l / .006) ** 2)
    if bande:
        k = np.abs(o) < bande[2]
        c[k] = getattr(vestiaire, bande[0])(p, p.u, p.w, *bande[1])[k]
        p.couture(np.abs(o) - bande[2], .0022, .25)
    if nom.startswith('jupe'):
        p.v *= 1 - .22 * trait(1.225 - p.y - .034, .002)
        p.h *= np.clip((1.225 - p.y) / .10, .2, 1)
    if nom == 'jupe_droite':
        # Le pagne se croise devant : un bord net, de biais.
        e = np.where(p.devant, p.x - .055 - .06 * (p.y - .6), 1)
        p.h += .0016 * np.clip(e / .003, 0, 1) * (np.abs(e) < .05)
        p.couture(e, .0026, .38)
    if nom == 'pan':
        for q in (-1, 1):
            e = np.where((p.y < .88) & (np.abs(p.P[..., 3]) > .6), p.z + .03, 1)
            p.couture(e, .0030, .45)
    p.ourlet(o, .014)
    return p.fini(sortie, c, .02)


def im_haut(sortie, sexe, nom, matiere, args=(), galon=None, mou=.10):
    """Corsage ou haut de tunique : le tissu du pan, col et poignets soulignés."""
    p = etoffes.Piece('soin:%s/%s' % (sexe, nom), lambda P: 0 * P[..., 0])
    u, v, manche = vestiaire.patron(p)
    p.h = vestiaire.tombe(p, u, v, manche, mou, len(sortie) * 3)
    c = getattr(vestiaire, matiere)(p, u, v, *args)
    d = p.bord(lambda x, y, z: abs(x) < .1 and y > 1.40)
    dm = p.bord(etoffes.MANCHE)
    p.calme(np.minimum(d, dm), .05)
    if nom == 'tunique':
        # Patte du devant, brodée, et boutons.
        k = np.zeros_like(p.x)
        f = p.devant & ~manche & (p.y > 1.22)
        p.couture(np.where(f, p.ax - .017, 1), .0020, .22)
        if galon is not None:
            for z, l in ((.024, .0022), (.030, .0014)):
                k += f * np.clip((l - np.abs(p.ax - z)) / .001, 0, 1)
            y = (p.y % .046) - .023
            k += f * spirale(p.ax - .050, y, .017, 1.4, .0024)
            k += np.clip((.0022 - np.abs(d - .034)) / .001, 0, 1) * ~manche * (p.ax < .115) * (p.devant | (p.y > 1.63)) + np.clip((.0024 - np.abs(dm - .030)) / .001, 0, 1) + np.clip((.0014 - np.abs(dm - .038)) / .001, 0, 1)
            q = fil(p, np.clip(k, 0, 1))
            c = c * (1 - q) + (C(galon) if isinstance(galon, str) else galon) * q
        for y in np.arange(1.25, 1.52, .062):
            p.bouton(np.where(p.devant, np.hypot(p.x, p.y - y), 1), .0062)
        p.ourlet(dm, .012)
    else:
        if galon:
            k = d < .020
            c[k] = getattr(vestiaire, galon[0])(p, u, v, *galon[1])[k]
            p.couture(d - .020, .0020, .25)
        p.ourlet(d, .010)
        # Pinces sous la poitrine.
        p.couture(np.where(p.devant & (p.y < 1.45), p.ax - .062 - .10 * np.clip(p.y - 1.30, 0, 1), 1), .0020, .18)
    if nom == 'corsage':
        p.v *= 1 - .22 * np.exp(-((p.y - VESTE_COUPE[sexe]) / .010) ** 2) * ~manche
    return p.fini(sortie, c, .02)


def im_bas(sortie, nom, matiere, args=(), bande=None, ourlet=None):
    """Pantalon taillé dans le même pagne."""
    p = etoffes.Piece(nom, 'pantalon')
    haut = p.y[p.m].max()
    etoffes.ceinture(p, haut)
    axe = np.sign(p.x) * (.105 + .06 * np.clip((.9 - p.y) / .8, 0, 1))
    u = np.where(p.y > .95, vestiaire.droit_devant(p), axe + np.arctan2(p.x - axe, p.z + .03) * .085)
    c = getattr(vestiaire, matiere)(p, u, p.y, *args)
    p.couture(np.where(np.abs(p.P[..., 3]) > .75, p.z + .01, 1), .0020, .2)
    if bande:
        d = p.bord(etoffes.CHEVILLE)
        c[d < bande[2]] = getattr(vestiaire, bande[0])(p, u, p.y, *bande[1])[d < bande[2]]
    if ourlet:
        # Tout le revers du bas tient sur un point de la planche par jambe : on l'y peint uni.
        import jeu
        w, k = np.unique(np.round(jeu.morceau(dossier('h/' + nom))['uv'], 3), axis=0, return_counts=True)
        for x, y in w[k > 30]:
            c[np.hypot(np.arange(N)[None] / N - x, 1 - np.arange(N)[:, None] / N - y) < .010] = C(ourlet)
    return p.fini(sortie, c, .03)


# --- Sandales --------------------------------------------------------------

def perce(J, o, d):
    """Le point de peau le plus loin de o, dans la direction d."""
    e1, e2 = J[:, 1] - J[:, 0], J[:, 2] - J[:, 0]
    h = np.cross(d, e2)
    det = (e1 * h).sum(1)
    det[np.abs(det) < 1e-12] = 1e-12
    s = o - J[:, 0]
    u = (s * h).sum(1) / det
    q = np.cross(s, e1)
    v = (q @ d) / det
    k = (q * e2).sum(1) / det
    ok = (u > -1e-3) & (v > -1e-3) & (u + v < 1.002) & (k > 0)
    return o + d * k[ok].max() if ok.any() else None


class Pied:
    """Repère d'un pied : l de 0 (talon) à 1 (pointe) ; angle 0 = dehors, 90 = dessus, 180 = dedans."""

    def __init__(s, sexe, cote):
        s.sexe, s.cote = sexe, cote
        s.centre, s.axe, _, s.J, _, _ = co.pied(sexe, cote)
        q = s.J.reshape(-1, 3)
        q = q[q[:, 1] < .10]
        s.sol = q[:, 1].min()
        l = (q - s.centre) @ s.axe
        s.l0, s.long = l.min(), l.max() - l.min()
        s.dehors = np.array([s.axe[2], 0, -s.axe[0]])
        s.dehors *= np.sign(s.dehors[0]) * cote

    def axe_en(s, l):
        return s.centre * [1, 0, 1] + s.axe * (s.l0 + l * s.long)

    def bord(s, l, c):
        """Bord de la plante, du côté c (1 dehors), au ras du sol."""
        q = s.J.reshape(-1, 3)
        q = q[(q[:, 1] < s.sol + .035)]
        a = ((q - s.centre) @ s.axe - s.l0) / s.long
        k = np.abs(a - l) < .035
        t = ((q[k] - s.centre) @ s.dehors) * c
        return s.axe_en(l) + s.dehors * c * t.max()

    def point(s, l, angle):
        a = np.radians(angle)
        m = (s.bord(l, 1) + s.bord(l, -1)) / 2
        o = m * [1, 0, 1] + [0, s.sol + .014, 0]
        if angle <= 2 or angle >= 178:
            b = s.bord(l, 1 if angle <= 2 else -1)
            return b * [1, 0, 1] + [0, s.sol - .008, 0] + (o - b) * [1, 0, 1] * .06
        r = perce(s.J, o, s.dehors * np.cos(a) + np.array([0, np.sin(a), 0]))
        return o if r is None else r

    def cheville(s, y, w):
        """Autour de la cheville : w = 0 devant, 90 dehors, 180 derrière."""
        a = np.radians(w)
        o = s.centre * [1, 0, 1] + [0, s.sol + y, 0]
        r = perce(s.J, o, s.axe * np.cos(a) + s.dehors * np.sin(a))
        return o if r is None else r


# Lanières : (points, largeur, épaisseur, case de la planche). Un point est (l, angle) sur le pied, ('c', hauteur, tour) à la cheville.
LARGE, FINE, TOUR, NERF = 0, 1, 2, 3
MODELES_S = {
    'claquette': dict(ep=.020, lanieres=[([(.695, a) for a in (0, 14, 32, 50, 70, 90, 110, 130, 148, 166, 180)], .058, .0056, LARGE)]),
    'tong': dict(ep=.014, lanieres=[
        ([(.875, 118), (.82, 100), (.74, 72), (.66, 46), (.58, 22), (.52, 0)], .015, .0040, FINE),
        ([(.875, 118), (.82, 122), (.74, 134), (.66, 150), (.58, 166), (.52, 180)], .015, .0040, FINE)]),
    'croisee': dict(ep=.014, lanieres=[
        ([(.80, 0), (.785, 25), (.75, 52), (.71, 80), (.665, 110), (.62, 140), (.58, 164), (.55, 180)], .025, .0032, FINE),
        ([(.80, 180), (.785, 155), (.75, 128), (.71, 100), (.665, 72), (.62, 44), (.58, 18), (.55, 0)], .025, .0046, FINE),
        ([('c', .080, w) for w in range(0, 361, 24)], .016, .0034, TOUR),
        ([('c', .080, 100), ('c', .055, 100), ('c', .030, 98), (.24, 0)], .015, .0026, NERF),
        ([('c', .080, 260), ('c', .055, 260), ('c', .030, 262), (.24, 180)], .015, .0026, NERF)]),
    'leke': dict(ep=.013, lanieres=[
        ([(.86, a) for a in (0, 25, 50, 75, 100, 125, 150, 180)], .013, .0036, FINE),
        ([(.77, a) for a in (0, 22, 45, 68, 90, 112, 135, 158, 180)], .013, .0036, FINE),
        ([(.68, a) for a in (0, 22, 45, 68, 90, 112, 135, 158, 180)], .013, .0036, FINE),
        ([(.59, a) for a in (0, 22, 45, 68, 90, 112, 135, 158, 180)], .013, .0036, FINE),
        ([(.90, 90), (.84, 90), (.77, 90), (.70, 90), (.63, 90), (.57, 90)], .012, .0052, NERF),
        ([('c', .078, w) for w in range(0, 361, 24)], .014, .0040, TOUR),
        ([('c', .078, 180), ('c', .055, 180), ('c', .030, 180), ('c', .008, 180)], .022, .0034, NERF),
        ([('c', .078, 118), ('c', .050, 112), (.34, 20), (.38, 0)], .012, .0034, NERF),
        ([('c', .078, 242), ('c', .050, 248), (.34, 160), (.38, 180)], .012, .0034, NERF)]),
}
# Planche : la semelle vue de dessus à gauche, sa tranche en bas, les lanières à droite.
SEMELLE, TRANCHE = (.01, .22, .33, .99), (.01, .02, .99, .16)
CASES = {LARGE: (.36, .62, .99, .98), FINE: (.36, .46, .99, .58), TOUR: (.36, .32, .99, .42), NERF: (.36, .20, .99, .28)}


def lisse3(Q, n):
    """Une courbe douce par les points Q."""
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(Q, axis=0), axis=1))]
    t = np.linspace(0, s[-1], n)
    L = np.stack([np.interp(t, s, Q[:, i]) for i in range(3)], 1)
    for _ in range(2):
        L[1:-1] = (L[:-2] + 2 * L[1:-1] + L[2:]) / 4
    return L


def ruban(T, L, tour, peau, B, large, ep, case, sol):
    """Une lanière posée sur la peau, bombée, avec ses deux tranches."""
    n = len(L)
    t = np.gradient(L, axis=0)
    if tour:
        t[0] = t[-1] = L[1] - L[-2]
    t /= np.linalg.norm(t, axis=1, keepdims=True) + 1e-9

    def pose(q):
        I, P = peau.proches(q, None, 5)
        b, no = (B.v[I] * P[..., None]).sum(1), (peau.n[I] * P[..., None]).sum(1)
        return b, no / (np.linalg.norm(no, axis=1, keepdims=True) + 1e-9)
    b, no = pose(L)
    bi = np.cross(t, no)
    bi /= np.linalg.norm(bi, axis=1, keepdims=True) + 1e-9
    if large > .05:
        # Une bride large garde la même direction d'un bord à l'autre.
        bi = np.tile(bi[n // 4:-n // 4].mean(0), (n, 1))
        bi /= np.linalg.norm(bi, axis=1, keepdims=True)
    rangs = []
    X = np.array([-1, -.98, -.5, 0, .5, .98, 1])
    H = np.array([-.0010, .75, .97, 1, .97, .75, -.0010])
    libre = np.clip((L[:, 1] - sol) / .012, 0, 1)[:, None]
    for x, h in zip(X, H):
        # Une bride large se resserre en rejoignant la semelle.
        bout = 1 - (.30 * doux(1 - np.minimum(np.arange(n), n - 1 - np.arange(n)) / 6)[:, None] if large > .05 else 0)
        q = L + bi * large / 2 * x * bout
        for _ in range(2):
            b, m = pose(q)
            haut = ((q - b) * m).sum(1, keepdims=True)
            q = q + m * (np.maximum(haut, 0) * 0 + (.0012 + max(h, 0) * ep - (.0025 if h < 0 else 0)) - haut) * libre
        rangs.append(q)
    P = np.array(rangs)
    if large > .05:
        # La bride reste tendue d'un bord à l'autre : elle ne creuse pas entre les orteils.
        for _ in range(8):
            g = P.copy()
            g[:, 1:-1] = (P[:, :-2] + 2 * P[:, 1:-1] + P[:, 2:]) / 4
            P = P + np.maximum(((g - P) * no[None]).sum(2, keepdims=True), 0) * no[None]
    F = np.stack(np.broadcast_arrays(np.linspace(0, 1, n)[None], X[:, None], np.zeros((1, 1))), 2)
    milieu = L - no * .02
    x0, y0, x1, y1 = case
    T.nappe(P, F, case, [[0, 1, 3, 5, 6], [1, 3, 5]], (1, 2, 3), lambda z: milieu[np.linalg.norm(z[:, None] - L[None], axis=2).argmin(1)])


def sandale(a):
    sexe, nom = a
    c = MODELES_S[nom]
    B, peau = fb.corps(HOMME[sexe]), fb.peau(HOMME[sexe])
    T = Tissu('pied_' + nom)
    semelles = []
    for cote, cn in COTES:
        p = Pied(sexe, cote)
        # Contour de la semelle : la plante, un peu plus large, arrondie aux deux bouts.
        l = np.linspace(.02, .98, 25)
        dehors, dedans = (np.array([(p.bord(q, s_) - p.axe_en(q)) @ p.dehors for q in l]) for s_ in (1, -1))
        for _ in range(3):
            dehors[1:-1] = np.maximum(dehors[1:-1], (dehors[:-2] + dehors[2:]) / 2)
            dedans[1:-1] = np.minimum(dedans[1:-1], (dedans[:-2] + dedans[2:]) / 2)
        # Le bout suit l'avant-pied, pas chaque orteil : il reste rond.
        dehors[l > .84], dedans[l > .84] = np.interp(.84, l, dehors), np.interp(.84, l, dedans)
        marge = .0045
        f = np.linspace(0, 2 * np.pi, 49)
        # Tour paramétré : la pointe à 0, dehors à un quart.
        ll = .5 + .5 * np.sign(np.cos(f)) * np.abs(np.cos(f)) ** .72
        tt = np.where(np.sin(f) >= 0, np.interp(ll, l, dehors), np.interp(ll, l, dedans))
        mi = (np.interp(ll, l, dehors) + np.interp(ll, l, dedans)) / 2
        bout = np.clip(np.abs(np.sin(f)) ** .80, 0, 1)
        demi = np.abs(tt - mi) + marge
        tt = mi + np.sign(np.sin(f)) * demi * np.clip(bout * 1.06, 0, 1)
        ex = (ll - .5) * 2
        X = p.axe_en(0)[None] + p.axe * (ll * p.long + marge * 1.3 * ex)[:, None] + p.dehors * tt[:, None]
        X[:, 1] = 0
        g = X.mean(0)
        haut, bas = p.sol + .0015, p.sol - c['ep']
        # Dessus : un éventail de trois anneaux ; tranche : quatre rangs.
        creux = lambda k: haut - .0015 * (1 - k)
        D = np.array([(g + (X - g) * k) * [1, 0, 1] + [0, creux(k), 0] for k in (0, .45, .80, .965)] + [X * [1, 0, 1] + [0, haut - .0015, 0]])
        Fd = np.stack([np.tile(((X - p.axe_en(0)) @ p.axe / p.long)[None] * 0, (5, 1))] * 3, 2)
        for i, k in enumerate((0, .45, .80, .965, 1)):
            q = g + (X - g) * k
            Fd[i, :, 0] = (q - p.axe_en(0)) @ p.axe / p.long
            Fd[i, :, 1] = (q - p.axe_en(0)) @ p.dehors
            Fd[i, :, 2] = 1
        o = len(np.concatenate(T.uv)) if T.uv else 0
        T.nappe(D, Fd, SEMELLE, [[0, 2, 4], [0, 4]], (1, 2, 4), lambda z: z - [0, 1, 0])
        x0, y0, x1, y1 = SEMELLE
        T.uv[-1] = np.c_[(x0 + x1) / 2 + Fd[..., 1].ravel() / .16 * (x1 - x0), y0 + (y1 - y0) * (.03 + .94 * np.clip(Fd[..., 0].ravel(), -.02, 1.02))]
        E = np.array([X + [0, haut - .0015, 0], X + (X - g) * .006 + [0, (haut + bas) / 2, 0], X + [0, bas + .002, 0], (g + (X - g) * .97) * [1, 0, 1] + [0, bas, 0], g * [1, 0, 1] + 0 * X + [0, bas + .003, 0]])
        Fe = np.stack(np.broadcast_arrays(np.linspace(0, 1, 49)[None], np.linspace(1, 0, 5)[:, None], np.zeros((1, 1))), 2)
        T.nappe(E, Fe, TRANCHE, [[0, 2, 4], [0, 2, 4]], (1, 2, 4), lambda z: g * [1, 0, 1] + [0, (haut + bas) / 2 + .02, 0])
        semelles.append((o, sum(len(v) for v in T.v), cn, p))
        for pts, large, ep, case in c['lanieres']:
            # Une bride à logo va dans le même sens sur les deux pieds : le nom se lit à l'endroit.
            pts = pts[::-1] if case == LARGE and cote < 0 else pts
            tour_ = pts[0][0] == 'c' and pts[-1][0] == 'c' and pts[-1][2] - pts[0][2] == 360
            Q = np.array([p.cheville(q[1], q[2]) + ([0, .006 * np.cos(np.radians(q[2])), 0] if tour_ else [0, 0, 0]) if q[0] == 'c' else p.point(*q) for q in pts])
            if tour_:
                Q[-1] = Q[0]
            L = lisse3(Q, 25 if case in (LARGE, TOUR) else 19)
            ruban(T, L, tour_, peau, B, large, ep, CASES[case], p.sol)
    T.ferme()
    m = tailleur.suit(T.morceau(['Hips'], np.ones((T.n, 1))), B, peau)
    for o, e, cn, p in semelles:
        # La semelle plie aux orteils.
        l = ((m.v[o:e] - p.centre) @ p.axe - p.l0) / p.long
        w = doux((l - .62) / .16)
        m.os[o:e] = [cn + 'Foot', cn + 'ToeBase', 'Hips', 'Hips']
        m.w[o:e] = np.c_[1 - w, w, 0 * w, 0 * w]
        r = np.argsort(-m.w[o:e], 1, kind='stable')
        m.os[o:e], m.w[o:e] = np.take_along_axis(m.os[o:e], r, 1), np.take_along_axis(m.w[o:e], r, 1)
    return sexe, 'pied_' + nom, fb.ecrit(m, dossier(sexe + '/pied_' + nom), [])


class Planche:
    """L'image d'une sandale, dessinée à plat."""

    def __init__(s):
        s.i, s.j = np.meshgrid((np.arange(N) + .5) / N, 1 - (np.arange(N) + .5) / N)
        s.c, s.h, s.v, s.m = np.zeros((N, N, 3)) + .5, np.zeros((N, N)), np.ones((N, N)), np.zeros((N, N), bool)
        s.P = np.dstack([s.i, s.j, 0 * s.i, 0 * s.i, 0 * s.i, 0 * s.i])

    def case(s, q):
        x0, y0, x1, y1 = q
        k = (s.i > x0 - .012) & (s.i < x1 + .012) & (s.j > y0 - .012) & (s.j < y1 + .012)
        s.m |= k
        return k, np.clip((s.i - x0) / (x1 - x0), 0, 1), np.clip((s.j - y0) / (y1 - y0), 0, 1)

    def met(s, k, c):
        q = np.array(C(c) if isinstance(c, str) else c)
        s.c[k] = q if q.ndim == 1 else q[k]

    def fini(s, sortie):
        h = flou(s.h, .7)
        gy, gx = np.gradient(h)
        f = np.clip(1 + (h - flou(h, 10)) * 80, .7, 1.05)
        soin.ecrit(sortie, s.c * (s.v * f)[..., None], s.m, np.clip(-gx / .0004, -1.2, 1.2), np.clip(gy / .0004, -1.2, 1.2), f)
        return sortie


def colle_logo(s, k, nom, x, y, large, teinte, u, v, rapport, mot=False):
    """Un logo centré en (x, y) ; u, v en mètres. mot : seulement le nom écrit, sans le signe."""
    a = marques.image(nom)
    a = a if a.ndim == 2 else a[..., -1]
    if mot:
        l = np.nonzero(a.max(1) > .5)[0]
        a = a[l[np.nonzero(np.diff(l) > 3)[0][-1] + 1] - 2:l[-1] + 3]
        c = np.nonzero(a.max(0) > .5)[0]
        a = a[:, c[0] - 2:c[-1] + 3]
    H, W = a.shape
    i, j = ((u - x) / large + .5) * W, (.5 - (v - y) / large * W / H) * H
    ok = k & (i > 0) & (i < W - 1) & (j > 0) & (j < H - 1)
    q = np.zeros((N, N))
    q[ok] = a[j[ok].astype(int), i[ok].astype(int)]
    q = q / max(q.max(), 1e-6)
    s.c = s.c * (1 - q[..., None]) + np.array(C(teinte)) * q[..., None]
    s.h += .0007 * q


def im_sandale(sortie, genre, tige, plante, tranche, matiere='cuir', logo=None, encre='f6f2e8', bandes=None, etoffe=None, args=()):
    s = Planche()
    g = vestiaire.grain
    plastique = matiere == 'plastique'
    mousse = matiere == 'mousse'
    # Dessus de la semelle : l'empreinte, et un bord surpiqué.
    k, a, b = s.case(SEMELLE)
    s.met(k, plante)
    x, l = (a - .5) * .16, b
    if mousse or plastique:
        r = np.hypot((x / .0065 + .5 * (np.floor(l * 40) % 2)) % 1 - .5, (l * 40) % 1 - .5)
        s.h += k * .0006 * (r < .32)
    else:
        s.c[k] *= (1 + .05 * g(3, 1.5) + .04 * g(4, 9))[k][:, None]
    pied_ = np.exp(-((l - .13) / .09) ** 2 - (x / .022) ** 2) + np.exp(-((l - .72) / .11) ** 2 - (x / .030) ** 2)
    s.v *= 1 - .16 * k * np.clip(pied_, 0, 1)
    if logo:
        colle_logo(s, k, logo, 0, .030, .040, encre if not (mousse and plante == tige) else encre, x, (l) * .27, 1)
    # Tranche.
    k, a, b = s.case(TRANCHE)
    s.met(k, tranche)
    if mousse:
        s.h += k * .0010 * np.sin(b * 2 * np.pi * 3)
        if bandes:
            s.met(k & (np.abs(b - .62) < .07), bandes)
    elif plastique:
        s.h += k * .0009 * (np.sin(a * 2 * np.pi * 90) > 0)
    else:
        s.v *= 1 - .18 * k * (np.sin(b * 2 * np.pi * 5) > .4)
    s.v *= 1 - .35 * k * (b < .30)
    # Lanières.
    for n, large in ((LARGE, .062), (FINE, .020), (TOUR, .016), (NERF, .014)):
        k, a, b = s.case(CASES[n])
        long = .19 if n == LARGE else .20 if n == TOUR else .14
        u, v = (a - .5) * long, (b - .5) * large
        s.met(k, tige)
        bord = (.5 - np.abs(b - .5)) * large
        if etoffe:
            class Q:
                h = np.zeros((N, N))
                P = s.P
            e = getattr(vestiaire, etoffe)(Q, u * 1.9, v * 1.9, *args)
            z = k & (bord > .0022)
            s.c[z] = e[z]
        elif matiere == 'cuir':
            s.c[k] *= (1 + .04 * g(5, 1.2) + .04 * g(6, 7))[k][:, None]
        if matiere == 'cuir':
            p_ = trait(bord - .0032, .0007) * ((u * 420) % 1 < .62)
            s.c = s.c * (1 - .75 * (k * p_)[..., None]) + np.array(C('e6d3ab')) * .75 * (k * p_)[..., None]
            s.h += k * .0010 * np.clip(bord / .0016, 0, 1)
            s.v *= 1 - .35 * k * (bord < .0009)
        elif plastique:
            s.h += k * (.0016 * np.clip(bord / .003, 0, 1) - .0010 * (np.abs(b - .5) < .10))
        else:
            s.h += k * .0016 * np.clip(bord / .004, 0, 1)
        if n == LARGE and bandes:
            for q in marques_vagues(u, v):
                s.met(k & q, bandes)
        if n == LARGE and logo and not bandes:
            colle_logo(s, k, logo, 0, .002, .072 if logo == 'goudji' else .070, encre, u, -v, 1, logo == 'goudji')
        if n == TOUR and matiere in ('cuir', 'plastique'):
            # La boucle, du côté dehors.
            x = u - (.27 - .5) * long
            e = np.maximum(np.abs(x) - .0095, np.abs(v) - .0072)
            z = k & (np.abs(e) < .0016) | k & (np.abs(v) < .0009) & (np.abs(x) < .009)
            s.met(z, 'c9a24b' if matiere == 'cuir' else 'e8e4da')
            s.h += .0018 * z
            for q in range(4):
                t = np.hypot(u - (.36 - .5 + .05 * q) * long, v)
                s.v *= 1 - .6 * k * (t < .0014)
    return s.fini(sortie)


def marques_vagues(u, v):
    """Le signe d'Adidou : deux vagues."""
    return [np.abs(v - q - .0050 * np.sin(u * 2 * np.pi / .060)) < .0036 for q in (-.011, .009)]


# --- La liste --------------------------------------------------------------

G = .80
SOL_N = ('0f4c5c', 'f2a51f', 'd8432b', 'f7efdd')
SOL_R = ('7a1f3d', 'f2b01e', '1d7a78', 'fbf1dc')
SOL_V = ('174f3a', 'f3c14b', 'e2613a', 'f8f0dc')
IMAGES = [
    (im_boubou, 'h_v_boubou_blanc', 'h', 'bazin', ('f1ece0', .07), 'plastron', '7d4c08'),
    (im_boubou, 'h_v_boubou_nuit', 'h', 'bazin', ('1c3a63',), 'plastron', 'e9e2cf'),
    (im_boubou, 'h_v_boubou_teint', 'h', 'bazin', (np.full(3, .72), .14), 'galon', None),
    (im_boubou, 'h_v_boubou_baoule', 'h', 'baoule', (), 'galon', 'eee7d6'),
    (im_boubou, 'f_v_boubou_prune', 'f', 'bazin', ('6b1f4a', .20), 'plastron', 'e9cf86'),
    (im_boubou, 'f_v_boubou_teint', 'f', 'bazin', (np.full(3, .74), .14), 'pluie', None),
    (im_boubou, 'f_v_boubou_soleils', 'f', 'soleils', SOL_V, 'galon', 'f3c14b'),
    (im_haut, 'h_v_tunique_vert', 'h', 'tunique', 'bazin', ('17523f', .16), 'e9cf86'),
    (im_pan, 'h_v_pan_vert', 'h', 'pan', 'bazin', ('17523f', .16)),
    (im_haut, 'h_v_tunique_teint', 'h', 'tunique', 'bazin', (np.full(3, .74), .13), np.full(3, .98)),
    (im_pan, 'h_v_pan_teint', 'h', 'pan', 'bazin', (np.full(3, .74), .13)),
    (im_haut, 'h_v_tunique_feuil', 'h', 'tunique', 'feuillage', ('17233f', 'f2b01e', '2f9c8a', 'e8e0cc')),
    (im_pan, 'h_v_pan_feuil', 'h', 'pan', 'feuillage', ('17233f', 'f2b01e', '2f9c8a', 'e8e0cc')),
    (im_bas, 'h_v_bas_vert', 'male_sportpants_alt_black', 'bazin', ('17523f', .16)),
    (im_bas, 'h_v_bas_blanc', 'male_sportpants_alt_black', 'bazin', ('f1ece0', .07)),
    (im_bas, 'h_v_bas_nuit', 'male_sportpants_alt_black', 'bazin', ('1c3a63',)),
    (im_bas, 'h_v_bas_feuil', 'male_sportpants_alt_black', 'feuillage', ('17233f', 'f2b01e', '2f9c8a', 'e8e0cc'), None, '17233f'),
]
for n, mat, ar, jupe_, ban, gal in (
        ('soleils', 'soleils', SOL_N, 'jupe_sirene', None, ('kita', ())), ('baoule', 'baoule', (), 'jupe_droite', None, None),
        ('feuil', 'feuillage', ('f4ead0', 'c23b2e', '1d6b4f', '17233f'), 'jupe_midi', None, None), ('kita', 'bazin', ('7a1f2b', .16), 'jupe_sirene', ('kita', (), .11), ('kita', ()))):
    IMAGES += [(im_haut, 'f_v_corsage_' + n, 'f', 'corsage', mat, ar, gal), (im_pan, 'f_v_volants_' + n, 'f', 'volants', mat, ar, ban and (*ban[:2], .035), .0018), (im_pan, 'f_v_jupe_' + n, 'f', jupe_, mat, ar, ban)]

CHAUSSURES = {
    'h': [(15, 'Claquettes Niaké', 'claquette', ('1c1c20', '26262a', '1c1c20', 'mousse', 'niake')), (16, 'Claquettes Adidou', 'claquette', ('17324d', '1d3d5c', '17324d', 'mousse', None, 'f6f2e8', 'f4efe2')),
          (17, 'Tongs', 'tong', ('1c1c20', '2f8f83', 'f4efe2', 'mousse', None, 'f6f2e8', '2f8f83')), (18, 'Sandales croisées en cuir', 'croisee', ('6b3f22', 'a9764a', '3a2417')),
          (19, 'Lêkê', 'leke', ('d9dfe2', 'd9dfe2', 'c3cbd0', 'plastique')), (20, 'Sandales à brides kita', 'croisee', ('2a1d15', '8a5a34', '1d1713', 'cuir', None, 'f6f2e8', None, 'kita'))],
    'f': [(15, 'Claquettes Goudji', 'claquette', ('efe4cf', 'e3d3b6', 'c9b48e', 'mousse', 'goudji', '4a2614')), (16, 'Claquettes Adidou', 'claquette', ('e9a7b4', 'f3c9d1', 'e9a7b4', 'mousse', None, 'f6f2e8', 'fbf5ee')),
          (17, 'Tongs', 'tong', ('c79a3a', 'f0e3c8', 'c79a3a', 'mousse')), (18, 'Sandales croisées en cuir', 'croisee', ('a9632f', 'c98f5a', '5b3a22')),
          (19, 'Lêkê', 'leke', ('f07f8f', 'f07f8f', 'd9697a', 'plastique')), (20, 'Sandales à brides baoulé', 'croisee', ('1c2b52', 'b98a5a', '3a2417', 'cuir', None, 'f6f2e8', None, 'baoule'))],
}
for s_, L_ in CHAUSSURES.items():
    IMAGES += [(im_sandale, '%s_pied_%d' % (s_, i), g_, *r) for i, _, g_, r in L_]

PIECES = [(s, 'boubou') for s in 'hf'] + [('h', 'tunique'), ('h', 'pan'), ('f', 'corsage'), ('f', 'volants'), ('f', 'jupe_sirene'), ('f', 'jupe_droite'), ('f', 'jupe_midi')]

TENUES = [
    ('haut_h', 33, 'Grand boubou blanc', [('boubou', 'h_v_boubou_blanc', '')]),
    ('haut_h', 34, 'Grand boubou bleu nuit', [('boubou', 'h_v_boubou_nuit', '')]),
    ('haut_h', 35, 'Grand boubou en bazin', [('boubou', 'h_v_boubou_teint', '*')]),
    ('haut_h', 36, 'Boubou en pagne baoulé', [('boubou', 'h_v_boubou_baoule', '')]),
    ('haut_h', 37, 'Tunique brodée', [('tunique', 'h_v_tunique_vert', ''), ('pan', 'h_v_pan_vert', '')]),
    ('haut_h', 38, 'Tunique en bazin', [('tunique', 'h_v_tunique_teint', '*'), ('pan', 'h_v_pan_teint', '*')]),
    ('haut_h', 39, 'Tunique en pagne', [('tunique', 'h_v_tunique_feuil', ''), ('pan', 'h_v_pan_feuil', '')]),
    ('haut_f', 27, 'Grand boubou brodé', [('boubou', 'f_v_boubou_prune', '')]),
    ('haut_f', 28, 'Grand boubou en bazin', [('boubou', 'f_v_boubou_teint', '*')]),
    ('haut_f', 29, 'Boubou en pagne', [('boubou', 'f_v_boubou_soleils', '')]),
]
TENUES += [('haut_f', 30 + i, 'Camisole ' + t, [('corsage', 'f_v_corsage_' + n, ''), ('volants', 'f_v_volants_' + n, '')]) for i, (n, t) in enumerate((('soleils', 'à soleils'), ('baoule', 'baoulé'), ('feuil', 'à palmes'), ('kita', 'bordeaux et kita')))]
TENUES += [('bas_f', 10 + i, t, [(j, 'f_v_jupe_' + n, '')]) for i, (n, j, t) in enumerate((('soleils', 'jupe_sirene', 'Jupe sirène à soleils'), ('baoule', 'jupe_droite', 'Pagne baoulé croisé'), ('feuil', 'jupe_midi', 'Jupe évasée à palmes'), ('kita', 'jupe_sirene', 'Jupe sirène bordeaux et kita')))]
TENUES += [('bas_h', 10 + i, t, [('male_sportpants_alt_black', 'h_v_bas_' + n, '')]) for i, (n, t) in enumerate((('vert', 'Pantalon en bazin vert'), ('blanc', 'Pantalon en bazin blanc'), ('nuit', 'Pantalon en bazin bleu nuit'), ('feuil', 'Pantalon en pagne')))]
TENUES += [('chaussures_' + s, i, n, [('pied_' + g, '%s_pied_%d' % (s, i), '')]) for s, L in CHAUSSURES.items() for i, n, g, _ in L]
ECLAT = dict(bazin=.42, baoule=.12, kita=.28, soleils=.30, feuillage=.30, cuir=.55, mousse=.18, plastique=1.2)


def tenues():
    chemin = os.path.join(soin.OUT, 'soin', 'tenues.txt')
    miens = {(l, str(i)) for l, i, *_ in TENUES}
    noms = {a[1] for a in IMAGES}
    L = [x for x in open(chemin, encoding='utf-8').read().splitlines() if not (x.startswith('tenue|') and tuple(x.split('|')[1:3]) in miens or x.startswith('eclat|') and x.split('|')[1] in noms)]
    L += ['tenue|%s|%d|%s|%s' % (l, i, n, '|'.join(';'.join(q) for q in m)) for l, i, n, m in TENUES]
    for a in IMAGES:
        e = next((ECLAT[q] for q in a if isinstance(q, str) and q in ECLAT), next((ECLAT[q] for z in a if isinstance(z, tuple) for q in z if isinstance(q, str) and q in ECLAT), .5))
        L.append('eclat|%s|%g' % (a[1], e))
    open(chemin, 'w', encoding='utf-8').write('\n'.join(L) + '\n')


def fait(a):
    return a[0](*a[1:])


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    voulu = sys.argv[2:]
    tenues()
    for s in 'hf':
        enveloppe(s, True), enveloppe(s, False), fb.peau(HOMME[s])
    with ProcessPoolExecutor(3) as x:
        L = [(piece, a) for a in PIECES] + [(sandale, (s, n)) for s in 'hf' for n in MODELES_S]
        if voulu:
            L = [q for q in L if q[1][1] in voulu or 'formes' in voulu]
        for r in x.map(fait, L):
            print(*r, flush=True)
        for r in x.map(fait, [a for a in IMAGES if not voulu or 'images' in voulu or a[1] in voulu]):
            print(r, flush=True)
    print('FINI')
