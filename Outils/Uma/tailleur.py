"""Vestes, blazers et costumes taillés pour de vrai : ouverture découpée au point près, revers et cols en relief, chemise et cravate dessous.

Les morceaux partent des vestes d'UMA et en gardent les attaches et les formes du corps : tous les réglages du joueur restent possibles.
Usage : UMA=<dossier d'UMA> python3 tailleur.py <dossier de sortie>
"""
import os
import sys

import numpy as np

import fabrique as fb
import soin
from formes import Peau, soude

VESTE = {'h': 'male_jacket_hive', 'f': 'jacket_hive.001'}
DESSOUS = {'h': 'male_tshirt_white', 'f': 'tshirt_turquoise'}
# Place libérée par l'ancien col zippé dans la planche : les revers s'y dessinent (gauche, bas, droite, haut).
PLACE = {'h': (.05, .905, .41, .985), 'f': (.06, .835, .42, .905)}


def habit(nom, homme):
    return fb.porte(fb.serre(fb.lire(nom, homme)), nom, 'haut', homme)


def coupe(m, d):
    """Ne garde que le tissu où d est positif, en coupant les triangles le long de la ligne."""
    v, n, uv, os_, w = ([*a] for a in (m.v, m.n, m.uv, m.os, m.w))
    formes = {k: [*a] for k, a in m.formes.items()}
    neufs, bord = {}, []

    def entre(a, b):
        cle = (min(a, b), max(a, b))
        if cle not in neufs:
            a, b = cle
            t = d[a] / (d[a] - d[b])
            poids = {}
            for i, k in ((a, 1 - t), (b, t)):
                for o, p in zip(m.os[i], m.w[i]):
                    poids[o] = poids.get(o, 0) + p * k
            q = sorted(poids.items(), key=lambda x: -x[1])[:4]
            q += [(q[0][0], 0.)] * (4 - len(q))
            s = sum(x[1] for x in q)
            neufs[cle] = len(v)
            bord.append(len(v))
            for L, A in ((v, m.v), (uv, m.uv)):
                L.append(A[a] * (1 - t) + A[b] * t)
            z = m.n[a] * (1 - t) + m.n[b] * t
            n.append(z / (np.linalg.norm(z) + 1e-9))
            os_.append(np.array([x[0] for x in q], object))
            w.append(np.array([x[1] / s for x in q]))
            for k, A in m.formes.items():
                formes[k].append(A[a] * (1 - t) + A[b] * t)
        return neufs[cle]
    niveaux = []
    for T in m.niv:
        r = []
        for t in T.astype(int):
            q = []
            for i in range(3):
                a, b = t[i], t[(i + 1) % 3]
                if d[a] > 0:
                    q.append(a)
                if (d[a] > 0) != (d[b] > 0):
                    q.append(entre(a, b))
            r += [(q[0], q[i], q[i + 1]) for i in range(1, len(q) - 1)]
        niveaux.append(np.array(r, int).reshape(-1, 3))
    p = fb.Morceau(m.nom, np.array(v), np.array(n), np.array(uv), np.array(os_, object), np.array(w), niveaux)
    p.formes = {k: np.array(a) for k, a in formes.items()}
    return p


def encolure(sexe):
    """Le plan qui passe par l'encolure du tee-shirt, côtés et dos : hauteur en fonction de z."""
    m = habit(DESSOUS[sexe], sexe == 'h')
    co, _ = soude(m.v, m.niv[0])
    t = co[m.niv[0]]
    e = np.sort(np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1)
    u, k = np.unique(e, axis=0, return_counts=True)
    q = np.isin(co, np.unique(u[k == 1])) & (np.abs(m.v[:, 0]) < .14) & (m.v[:, 1] > 1.45) & (m.v[:, 2] < .02)
    a = np.polyfit(m.v[q, 2], m.v[q, 1], 1)
    centre = np.array([0, m.v[q, 1].mean(), m.v[q, 2].mean()])
    return a, centre


# bouton : hauteur où l'ouverture commence ; large : demi-ouverture en haut ; bas : écart à l'ourlet ; col : hauteur gardée au cou ; revers : dessin du bord.
COUPES = {
    'h': {
        'blazer': dict(bouton=1.14, large=.082, bas=.003, col=.004, revers='cran'),
        'croise': dict(bouton=1.20, large=.080, bas=0, col=.004, revers='pointe'),
        'chale': dict(bouton=1.12, large=.080, bas=.002, col=.004, revers='chale'),
        'mao': dict(bouton=None, col=.034),
        'ouverte': dict(bouton=.90, large=.060, fixe=.045, bas=.045, col=.022),
        'jean': dict(bouton=.90, large=.070, fixe=.040, bas=.040, col=.004, revers='chemise'),
    },
    'f': {
        'blazer': dict(bouton=1.24, large=.076, bas=.003, col=.004, revers='cran'),
        'croise': dict(bouton=1.27, large=.076, bas=0, col=.004, revers='pointe'),
        'chale': dict(bouton=1.20, large=.078, bas=.002, col=.004, revers='chale'),
        'mao': dict(bouton=None, col=.030),
        'ouverte': dict(bouton=1.05, large=.062, fixe=.048, bas=.050, col=.020),
        'sweat': dict(bouton=None, col=.008),
        'jean': dict(bouton=1.05, large=.066, fixe=.042, bas=.042, col=.004, revers='chemise'),
    },
}


def ouverture(y, c, haut):
    """Demi-largeur de l'ouverture à la hauteur y."""
    if c['bouton'] is None:
        return np.full_like(y, -1.)
    if 'fixe' in c:
        t = np.clip((y - (haut - .28)) / .28, 0, 1)
        return c['fixe'] + (c['large'] - c['fixe']) * t * t
    t = np.clip((y - c['bouton']) / (haut - c['bouton']), 0, 1)
    bas = np.clip((c['bouton'] - .06 - y) / .12, 0, 1)
    return np.where(y >= c['bouton'], c['large'] * t ** .88, c['bas'] * bas ** 1.6 - .0005)


def revers(m, sexe, c, plan, centre):
    """Le revers et le col : une seule bande, du bouton jusqu'au milieu de la nuque, posée sur la veste."""
    haut = np.polyval(plan, -.03)
    genre = c['revers']
    y0 = c['bouton'] if 'fixe' not in c else haut - .10
    # Ligne de pliure : le bord de l'ouverture, puis le tour du cou.
    y = np.linspace(y0, haut - .004, 60)
    peau = Peau(m)
    devant = np.c_[ouverture(y, c, haut), y, np.full(60, .16)]
    surface = m.v[(m.v[:, 2] > -.02) & (np.abs(m.v[:, 0]) < .14)]
    for i in range(60):
        k = np.exp(-(((np.abs(surface[:, 0]) - devant[i, 0]) / .02) ** 2 + ((surface[:, 1] - y[i]) / .02) ** 2)) + 1e-9
        devant[i, 2] = (surface[:, 2] * k).sum() / k.sum()
    a0 = np.arctan2(devant[-1, 0], devant[-1, 2] - centre[2])
    r0 = np.hypot(devant[-1, 0], devant[-1, 2] - centre[2])
    a = np.linspace(a0, np.pi, 40)[1:]
    r = r0 + (.078 - r0) * np.clip((a - a0) / 1.2, 0, 1)
    cou = np.c_[np.sin(a) * r, 0 * a, centre[2] + np.cos(a) * r]
    cou[:, 1] = np.polyval(plan, cou[:, 2]) + .004
    ligne = np.concatenate([devant, cou])
    ligne = np.concatenate([ligne[:1], (ligne[:-2] + ligne[1:-1] * 2 + ligne[2:]) / 4, ligne[-1:]])
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(ligne, axis=0), axis=1))]
    n = 44
    coin = s[59]
    q = s[-1]
    f = coin / q
    # Le cran se dessine net : les colonnes s'y serrent.
    t = np.sort(np.r_[np.linspace(0, 1, n - 5), f * np.array([.70, .735, .74, .775, .78, .815])])
    n = len(t)
    p = np.stack([np.interp(t * q, s, ligne[:, j]) for j in range(3)], 1)
    x = t / f
    dos = .050 if genre != 'chale' else .046
    large = {
        'cran': lambda x: np.where(x < .737, .083 * np.sin(np.clip(x / .737, 0, 1) * np.pi / 2) ** .9, np.where(x < .777, .040, np.interp(x, [.777, .80, .92, 1.18, 1 / f], [.066, .072, .080, .070, dos]))),
        'pointe': lambda x: np.where(x < .737, .098 * np.sin(np.clip(x / .737, 0, 1) * np.pi / 2) ** 1.1, np.where(x < .742, .058, np.interp(x, [.742, .80, .92, 1.18, 1 / f], [.058, .068, .080, .070, dos]))),
        'chale': lambda x: np.interp(x, [0, .15, .45, .75, .92, 1.18, 1 / f], [.004, .036, .066, .072, .080, .070, dos]),
        'chemise': lambda x: np.interp(x, [0, .05, .35, 1.05, 1 / f], [.010, .078, .072, .058, dos]),
    }[genre](x)
    # Sens du rabat : vers le côté devant, vers l'extérieur du cou derrière.
    d = p - centre
    d[:, 1] = 0
    d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9
    k = np.clip((x - .80) / .35, 0, 1)[:, None]
    monte = {'pointe': .42, 'cran': .10}.get(genre, -.05) * np.exp(-((x - .72) / .12) ** 2)
    sens = np.c_[np.ones(n), monte, 0 * t] * (1 - k) + (d * .75 + [0, -.62, 0]) * k
    if genre == 'chemise':
        sens[:, 1] -= .75 * np.exp(-(x / .30) ** 2)
    sens /= np.linalg.norm(sens, axis=1, keepdims=True)
    rangs = [p - sens * .004 + [0, -.003, 0] + (centre - p) * [.10, 0, .10] * k + [0, -.022, 0] * k, p + [0, .004, 0] * k]
    cotes = (.0, .22, .5, .78, 1.)
    for g in cotes[1:]:
        rangs.append(p + sens * (large * g)[:, None])
    # Le rabat repose sur la veste ; il est bombé près de la pliure.
    for i, g in enumerate(cotes):
        z = rangs[i + 1]
        for _ in range(4):
            I, P = peau.proches(z, None, 6)
            b, e = (m.v[I] * P[..., None]).sum(1), (peau.n[I] * P[..., None]).sum(1)
            e /= np.linalg.norm(e, axis=1, keepdims=True)
            z = z + e * ((.0095 + .004 * k[:, 0] + .006 * np.sin(np.pi * min(g + .15, 1))) - ((z - b) * e).sum(1))[:, None]
        rangs[i + 1] = z
    rangs.append(rangs[-1] - (peau.n[peau.proches(rangs[-1], None, 1)[0][:, 0]]) * .006)
    V = np.concatenate(rangs)
    R = len(rangs)

    def grille(colonnes, garde):
        return np.array([z for a, b in zip(garde, garde[1:]) for i, j in zip(colonnes, colonnes[1:]) for A, B, C, D in [(a * n + i, a * n + j, b * n + i, b * n + j)] for z in ((A, B, D), (A, D, C))])
    fins = np.arange(n)
    serres = np.unique(np.r_[np.arange(0, n, 5), [np.argmin(np.abs(x - z)) for z in (.70, .737, .775, .815)], n - 1])
    niveaux = [grille(fins, range(R)), grille(serres, [0, 1, 3, 5, R - 1]), grille(np.unique(np.r_[np.arange(0, n, 11), n - 1]), [1, 5])]
    N = soin.normales(V, niveaux[0])
    if (N[2 * n:3 * n] * d).sum() + (N[2 * n:3 * n, 2]).sum() < 0:
        N = -N
        niveaux = [z[:, ::-1] for z in niveaux]
    x0, y0_, x1, y1 = PLACE[sexe]
    travers = np.array([0, .04, .25, .5, .75, .96, 1.])
    U = np.c_[np.tile(x0 + .006 + t * (x1 - x0 - .012), R), y0_ + .005 + travers.repeat(n) * (y1 - y0_ - .010)]
    # L'autre côté, en miroir.
    V2, N2 = V * [-1, 1, 1], N * [-1, 1, 1]
    r = fb.Morceau('revers', np.concatenate([V, V2]), np.concatenate([N, N2]), np.concatenate([U, U]), None, None, [np.concatenate([z, z[:, ::-1] + len(V)]) for z in niveaux])
    return suit(r, m, peau)


def suit(r, m, peau, cou=0):
    """Reprend les attaches et les formes du tissu juste dessous."""
    I, P = peau.proches(r.v, None, 5)
    noms = sorted(set(m.os[m.w > 0]))
    ix = {x: i for i, x in enumerate(noms)}
    W = np.zeros((len(m.v), len(noms)))
    np.add.at(W, (np.arange(len(m.v))[:, None], np.vectorize(lambda x: ix.get(x, 0))(m.os)), m.w)
    w = (W[I] * P[..., None]).sum(1)
    o = np.argsort(-w, 1)[:, :4]
    w = np.take_along_axis(w, o, 1)
    r.os, r.w = np.array(noms, object)[o], w / w.sum(1, keepdims=True)
    r.formes = {k: (a[I] * P[..., None]).sum(1) for k, a in m.formes.items()}
    return r


def veste(a):
    sexe, nom = a
    homme = sexe == 'h'
    c = COUPES[sexe][nom]
    m = habit(VESTE[sexe], homme)
    plan, centre = encolure(sexe)
    haut = np.polyval(plan, -.03)
    m = coupe(m, np.polyval(plan, m.v[:, 2]) + c['col'] - m.v[:, 1])
    if c['bouton'] is not None:
        # Les triangles du blouson sont grands : on découpe d'abord en étages, sinon l'ouverture déborde sous le bouton.
        etages = [] if 'fixe' in c else [c['bouton'], c['bouton'] + .05, c['bouton'] + .12]
        morceaux = []
        for y in etages:
            morceaux.append(coupe(m, y - m.v[:, 1]))
            m = coupe(m, m.v[:, 1] - y)
        morceaux.append(m)
        for i, q in enumerate(morceaux):
            if i or not etages:
                x, y, z = q.v.T
                face = np.clip((z + .035) / .03, 0, 1)
                morceaux[i] = coupe(q, np.where(face > 0, np.abs(x) - ouverture(y, c, haut) * face, 1))
        m = fb.colle(morceaux, nom)
    # La manche descend jusqu'au poignet.
    t = np.clip((np.abs(m.v[:, 0]) - .36) / .22, 0, 1)[:, None] * (m.v[:, 1] > 1.1)[:, None]
    m.v = m.v + t * (np.c_[np.sign(m.v[:, 0]) * .83, np.full(len(m.v), -.55), np.full(len(m.v), -.05)] * (.034 if homme else .022))
    if nom in ('blazer', 'croise', 'chale'):
        # Taille marquée : c'est ce qui distingue une veste taillée d'un blouson.
        corps = (np.abs(m.v[:, 0]) < .30) & (m.v[:, 1] < 1.40)
        m.v[:, 0] *= 1 - (.055 if homme else .075) * corps * np.exp(-((m.v[:, 1] - (1.17 if homme else 1.27)) / .075) ** 2)
    # Un peu d'aisance : la veste passe au-dessus de la chemise.
    m.v = m.v + m.n * (.010 * np.clip((m.v[:, 1] - .9) / .08, 0, 1))[:, None]
    if 'revers' in c:
        m = fb.colle([m, revers(m, sexe, c, plan, centre)], nom)
    m = fb.serre(m)
    m.nom = nom
    B = fb.corps(homme)
    dessous = habit(DESSOUS[sexe], homme)
    k = fb.couvert(B.v, B.n, fb.colle([m, dessous], nom) if c['bouton'] is not None else m)
    return nom, fb.ecrit(m, soin.dossier(sexe + '/veste_' + nom), [('corps', fb.dedans(fb.bouche(k, B), B.v))])


def plastron(a):
    """Ce qu'on voit de la chemise ou du tee-shirt sous une veste : le devant et le tour du cou. rentre : glissé dans le pantalon."""
    sexe, rentre = a
    homme = sexe == 'h'
    m = habit(DESSOUS[sexe], homme)
    x, y, z = m.v.T
    haut = y.max()
    d = np.maximum(np.where(z > -.03, .100 + (0 if homme else .03) * np.clip((y - 1.36) / .06, 0, 1) - np.abs(x), -1), np.where(y > 1.40, (.098 if homme else .115) - np.hypot(x, z + .04), -1))
    if rentre:
        d = np.minimum(d, y - (1.035 if homme else 1.170))
    m = fb.serre(coupe(m, d))
    # Toujours sous la veste, quelle que soit la corpulence : mêmes formes qu'elle, un centimètre plus bas.
    veste_ = habit(VESTE[sexe], homme)
    peau = Peau(veste_)
    I, P = peau.proches(m.v, m.n, 5)
    b, n = (veste_.v[I] * P[..., None]).sum(1), (peau.n[I] * P[..., None]).sum(1)
    n /= np.linalg.norm(n, axis=1, keepdims=True)
    k = np.clip((np.abs(m.v[:, 0]) - .030) / .030, 0, 1) * np.clip((haut - .02 - m.v[:, 1]) / .05, 0, 1)
    if rentre:
        # Sous le bouton, la veste est fermée : la chemise passe dessous aussi au milieu.
        k = np.maximum(k, np.clip(((1.27 if homme else 1.33) - m.v[:, 1]) / .05, 0, 1))
    m.v = m.v - n * (np.clip(((m.v - b) * n).sum(1) + .012, 0, .05) * k)[:, None]
    if rentre:
        # Le bas de la chemise passe sous la ceinture.
        m.v = m.v - n * (.022 * np.clip((1.12 - m.v[:, 1]) / .05, 0, 1))[:, None]
    # Mais jamais sous la peau : l'épaule de la veste la frôle.
    B = fb.corps(homme)
    corps_ = Peau(B)
    J, Q = corps_.proches(m.v, None, 5)
    b, n = (B.v[J] * Q[..., None]).sum(1), (corps_.n[J] * Q[..., None]).sum(1)
    n /= np.linalg.norm(n, axis=1, keepdims=True)
    m.v = m.v + n * (np.clip((.0035 if homme else .0065) - ((m.v - b) * n).sum(1), 0, .02) * (m.v[:, 1] > 1.32))[:, None]
    m.formes = {q: (a_[I] * P[..., None]).sum(1) for q, a_ in veste_.formes.items()}
    nom = 'plastron' if rentre else 'dessous'
    return nom, fb.ecrit(m, soin.dossier(sexe + '/' + nom), [])


def cravate(noeud):
    """Cravate, ou nœud papillon, posée sur la chemise."""
    m = habit(DESSOUS['h'], True)
    peau = Peau(m)
    co = m.v[(np.abs(m.v[:, 0]) < .03) & (m.v[:, 2] > 0)]
    haut = co[:, 1].max() - .004
    if noeud == 'cravate':
        y = np.r_[haut + .010, haut - .006, haut - .030, haut - .034, np.linspace(haut - .07, 1.17, 10), 1.13]
        l = np.r_[.020, .021, .014, .013, np.interp(np.linspace(0, 1, 10), [0, 1], [.018, .036]), .0015]
        e = np.r_[.012, .017, .014, .008, np.interp(np.linspace(haut - .07, 1.17, 10), [1.17, 1.225], [.005, .007]), -.016]
    else:
        y = haut + np.array([.012, .008, 0, -.008, -.012])
        l, e = np.array([.050, .054, .050, .054, .050]), np.full(5, .012)
    X = np.linspace(-1, 1, 7)
    V = np.array([[a * w, b, 0] for b, w in zip(y, l) for a in X])
    if noeud != 'cravate':
        V[:, 1] = haut + (V[:, 1] - haut) * np.tile(.45 + .9 * np.abs(X), len(y))
    s = m.v[(m.v[:, 2] > 0) & (np.abs(m.v[:, 0]) < .10)]
    k = np.exp(-((V[:, None, 0] - s[None, :, 0]) ** 2 + (V[:, None, 1] - np.minimum(s[None, :, 1], 9)) ** 2) / .018 ** 2) + 1e-12
    V[:, 2] = (k * s[None, :, 2]).sum(1) / k.sum(1) + e.repeat(7) + .004 * np.tile(1 - X * X, len(y))
    # La pointe reste sous la veste fermée.
    veste_ = habit(VESTE['h'], True)
    jaquette = Peau(veste_)
    I, P = jaquette.proches(V, None, 5)
    b, no = (veste_.v[I] * P[..., None]).sum(1), (jaquette.n[I] * P[..., None]).sum(1)
    no /= np.linalg.norm(no, axis=1, keepdims=True)
    V = V - no * (np.clip(((V - b) * no).sum(1) + .002, 0, .05) * np.clip((1.27 - V[:, 1]) / .04, 0, 1))[:, None]
    n, R = 7, len(y)
    T = np.array([z for a in range(R - 1) for i in range(n - 1) for A, B, C, D in [(a * n + i, a * n + i + 1, (a + 1) * n + i, (a + 1) * n + i + 1)] for z in ((A, C, D), (A, D, B))])
    N = soin.normales(V, T)
    if N[:, 2].sum() < 0:
        N, T = -N, T[:, ::-1]
    U = np.c_[np.tile((X + 1) / 2, R) * .9 + .05, .97 - .94 * (y[0] - V[:, 1]) / (y[0] - y[-1])]
    U[:, 1] = U[:, 1].clip(.02, .98)
    r = suit(fb.Morceau(noeud, V, N, U, None, None, [T, T, T]), m, peau)
    return noeud, fb.ecrit(r, soin.dossier('h/' + noeud), [])


BLANC, CIEL, NOIR = '#f2efe8', '#c9d8ea', '#1c1c20'
CHEMISE = lambda c, t='h_haut_8': [('plastron', t, c), ('col', t, c)]
TEE = lambda c: [('plastron', 'h_haut_0', c)]
LIBRE = lambda s, c: [('dessous', 'h_haut_0' if s == 'h' else 'f_haut_1', c)]
DAME = lambda c: [('plastron', 'f_haut_1', c)]
# (liste, numéro, nom, morceaux). Les numéros du catalogue gardent leur tenue ; au-delà, ce sont des variantes nouvelles.
TENUES = [
    ('haut_h', 10, 'Costume croisé bleu nuit', [('veste_croise', 'h_v_nuit', ''), *CHEMISE(BLANC), ('cravate', 'h_cravate_club', '')]),
    ('haut_h', 11, 'Costume en lin sable', [('veste_blazer', 'h_v_sable', ''), *CHEMISE(BLANC)]),
    ('haut_h', 13, 'Costume prince-de-galles', [('veste_blazer', 'h_v_galles', ''), *CHEMISE(CIEL), ('cravate', 'h_cravate_pois', '')]),
    ('haut_h', 14, 'Blazer en velours côtelé', [('veste_blazer', 'h_v_velours', '*'), *TEE(BLANC)]),
    ('haut_h', 15, 'Smoking', [('veste_chale', 'h_v_smoking', ''), *CHEMISE(BLANC), ('papillon', 'h_papillon', '')]),
    ('haut_h', 16, 'Veste de fête à col kita', [('veste_chale', 'h_v_kita', ''), *CHEMISE(NOIR)]),
    ('haut_h', 17, 'Blazer en pagne baoulé', [('veste_blazer', 'h_v_baoule', ''), *CHEMISE(BLANC), ('cravate', 'h_cravate_tissee', '')]),
    ('haut_h', 18, 'Veste col mao en bazin', [('veste_mao', 'h_v_mao', '*')]),
    ('haut_h', 19, 'Veste col mao brodée', [('veste_mao', 'h_v_maobrode', '')]),
    ('haut_h', 20, 'Surchemise en pagne', [('veste_ouverte', 'h_v_soleils', ''), *LIBRE('h', BLANC)]),
    ('haut_h', 21, 'Surchemise en toile de Korhogo', [('veste_ouverte', 'h_v_korhogo', ''), *LIBRE('h', NOIR)]),
    ('haut_h', 22, 'Veste en jean', [('veste_jean', 'h_v_jean', ''), *LIBRE('h', BLANC)]),
    ('haut_f', 12, 'Blazer ivoire', [('veste_blazer', 'f_v_ivoire', ''), *DAME(NOIR)]),
    ('haut_f', 13, 'Blazer croisé', [('veste_croise', 'f_v_laine', '*'), *DAME(BLANC)]),
    ('haut_f', 14, 'Blazer en pagne', [('veste_blazer', 'f_v_feuillage', ''), *DAME(BLANC)]),
    ('haut_f', 15, 'Tailleur en pagne baoulé', [('veste_croise', 'f_v_baoule', ''), *DAME(BLANC)]),
    ('haut_f', 16, 'Smoking', [('veste_chale', 'f_v_smoking', ''), *DAME(BLANC)]),
    ('haut_f', 17, 'Veste col mao brodée', [('veste_mao', 'f_v_mao', '')]),
    ('haut_f', 18, 'Veste en jean', [('veste_jean', 'f_v_jean', ''), *LIBRE('f', BLANC)]),
    ('haut_f', 19, 'Kimono en pagne', [('veste_ouverte', 'f_v_soleils', ''), *LIBRE('f', NOIR)]),
]
# Blousons et sweats sur les coupes du jeu.
TENUES += [('haut_h', 23 + i, n, [(m, t, '')]) for i, (n, m, t) in enumerate([('Bomber à manches kita', 'male_jacket_hive', 'h_v_bomber'), ('Sweat « Plateau »', 'male_hoodie_blue', 'h_v_plateau'), ('Sweat à bande baoulé', 'male_hoodie_grey', 'h_v_bande')])]
TENUES += [('haut_f', 20 + i, n, [(m, t, '')]) for i, (n, m, t) in enumerate([('Bomber à manches fleuries', 'jacket_hive.001', 'f_v_bomber'), ('Sweat à bande kita', 'veste_sweat', 'f_v_kita')])]


TENUES += [('haut_h', 26 + i, n, [(m, t, '')]) for i, (n, m, t) in enumerate([
    ('Sweat Niaké', 'male_hoodie_grey', 'h_m_niake'), ('Veste de survêtement Adidou', 'male_jacket_hive', 'h_m_adidou'),
    ('Blouson Louis Vitesse', 'male_jacket_hive', 'h_m_vitesse'), ('Bomber Goudji', 'male_jacket_hive', 'h_m_goudji')])]
TENUES += [('haut_h', 30, 'Polo La Langouste', [('male_tshirt_white', 'h_m_langouste', '*'), ('col', 'h_m_langouste', '*')]),
           ('haut_h', 31, 'Tee-shirt Balance Gars', [('male_tshirt_white', 'h_m_balance', '')]),
           ('haut_h', 32, 'Tee-shirt Niaké', [('male_tshirt_white', 'h_m_niaketee', '*')])]
TENUES += [('haut_f', 22 + i, n, [(m, t, '')]) for i, (n, m, t) in enumerate([
    ('Sweat Adidou', 'veste_sweat', 'f_m_adidou'), ('Veste de sport Niaké', 'jacket_hive.001', 'f_m_niake'),
    ('Tee-shirt Goudji', 'tshirt_turquoise', 'f_m_goudji'), ('Tee-shirt Balance Gars', 'tshirt_turquoise', 'f_m_balance')])]
TENUES += [('haut_f', 26, 'Blazer Louis Vitesse', [('veste_croise', 'f_v_vitesse', ''), *DAME(BLANC)])]
TENUES += [('bas_h', 8, 'Jogging Niaké', [('male_sweatpants_black', 'h_m_jogniake', '')]), ('bas_h', 9, 'Pantalon de survêtement Adidou', [('male_sweatpants_black', 'h_m_jogadidou', '')]),
           ('bas_f', 9, 'Legging Niaké', [('tights_gray', 'f_m_legniake', '')])]


def tenues():
    import vestiaire
    L = ['tenue|%s|%d|%s|%s' % (l, i, n, '|'.join(';'.join(q) for q in m)) for l, i, n, m in TENUES]
    L += ['eclat|%s|%g' % (a[1], vestiaire.eclat(a)) for a in vestiaire.LOT]
    os.makedirs(os.path.join(soin.OUT, 'soin'), exist_ok=True)
    open(os.path.join(soin.OUT, 'soin', 'tenues.txt'), 'w', encoding='utf-8').write('\n'.join(L) + '\n')


def fait(a):
    return a[0](a[1])


if __name__ == '__main__':
    tenues()
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(3) as x:
        for r in x.map(fait, [(veste, (s, n)) for s in 'hf' for n in COUPES[s]] + [(plastron, ('h', 1)), (plastron, ('h', 0)), (plastron, ('f', 1)), (plastron, ('f', 0)), (cravate, 'cravate'), (cravate, 'papillon')]):
            print(*r)
