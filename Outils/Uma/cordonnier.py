"""Lot 4 de la garde-robe : les chaussures, une forme par modèle, avec une vraie semelle et une tige qui suit le pied.

Usage : UMA=<dossier d'UMA> python3 cordonnier.py <dossier de sortie> [chaussure…]
Les marques sont inventées (marques.py). Pas de talons hauts : le pied du personnage reste à plat.
"""
import functools
import sys

import numpy as np

import fabrique as fb
import marques
import soin
import vestiaire
from soin import N, dossier, normales
from tissus import C, flou, raster, trait

BASSE = {'h': 'male_shoe_low_white.001', 'f': 'shoe_low_white'}
BAS = {'h': ['male_sportpants_alt_black', 'male_sportpants_blueWhite', 'male_sportpants_grey', 'male_sweatpants_black'], 'f': ['sportwear_pants_granit', 'tights_gray']}
TOURS = (36, 20, 10)


@functools.lru_cache(None)
def pied(sexe, cote):
    """Le contour du pied et de la jambe : rayon dans chaque direction, à chaque hauteur."""
    import jeu
    m, corps = jeu.morceau(sexe + '/' + BASSE[sexe]), jeu.morceau(sexe + '/corps')
    L = corps['v']
    C_ = L[(np.sign(L[:, 0]) == cote) & (np.abs(L[:, 1] - .125) < .02) & (np.abs(L[:, 0]) < .4)]
    centre = (C_.min(0) + C_.max(0)) / 2
    P = m['v'][m['niv'][0].astype(int)]
    P = P[np.sign(P[:, 0, 0]) == cote]
    J = L[corps['niv'][0].astype(int)]
    J = J[(np.sign(J[:, 0, 0]) == cote) & (J[:, :, 1].max(1) < .34)]
    Q = P.reshape(-1, 3)
    Q = Q[Q[:, 1] < .05]
    axe = Q[Q[:, 2] > np.quantile(Q[:, 2], .9)].mean(0) - Q[Q[:, 2] < np.quantile(Q[:, 2], .1)].mean(0)
    axe = axe * [1, 0, 1] / np.hypot(axe[0], axe[2])
    return centre, axe, P, J, P[..., 1].min(), m


def rayon(T, o, w):
    """Le triangle le plus loin de o dans la direction w."""
    d = np.array([np.sin(w), 0, np.cos(w)])
    e1, e2 = T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]
    h = np.cross(d, e2)
    det = (e1 * h).sum(1)
    det[np.abs(det) < 1e-12] = 1e-12
    s = o - T[:, 0]
    u = (s * h).sum(1) / det
    q = np.cross(s, e1)
    v = (q @ d) / det
    k = (q * e2).sum(1) / det
    ok = (u > -1e-4) & (v > -1e-4) & (u + v < 1.0001) & (k > 0)
    return k[ok].max() if ok.any() else np.nan


@functools.lru_cache(None)
def forme(sexe, cote):
    """Table des rayons : 48 directions, de la semelle au mollet, déjà lissée."""
    centre, axe, P, J, sol, _ = pied(sexe, cote)
    a0 = np.arctan2(axe[0], axe[2])
    W = np.linspace(-np.pi, np.pi, 49)[:-1]
    Y = np.r_[.010, .018, .026, .034, .042, .050, .058, .066, .074, .082, .092, .105, .12, .14, .16, .18, .20, .22, .24]
    R = np.full((len(Y), 48), np.nan)
    for i, y in enumerate(Y):
        o = np.array([centre[0], y, centre[2]]) + axe * avance(y)
        for j, w in enumerate(W):
            peau = rayon(J, o, w + a0)
            R[i, j] = np.nanmax([peau + .0055 if peau == peau else 0, rayon(P, o, w + a0) if y < .062 else 0])
    for i in range(len(Y) - 2, -1, -1):
        # Un trou dans l'ancien maillage : on garde le tour du dessus.
        R[i] = np.where(R[i] < .02, R[i + 1], R[i])
        z = R[i]
        z = np.minimum(z, np.maximum(np.roll(z, 1), np.roll(z, -1)) + .004)
        R[i] = np.maximum(z, (np.roll(z, 1) + 2 * z + np.roll(z, -1)) / 4)
    return Y, R


def avance(y):
    """En bas, on tourne autour du milieu du pied ; en haut, autour de la cheville."""
    return .062 * np.clip((.062 - y) / .03, 0, 1)


def tour(sexe, cote, w, y):
    Y, R = forme(sexe, cote)
    i = np.interp(y, Y, np.arange(len(Y)))
    j = (w + np.pi) / (2 * np.pi) * 48
    i0 = np.minimum(i.astype(int), len(Y) - 2)
    f, j0 = i - i0, np.floor(j).astype(int)
    g = j - j0
    r = lambda a, b: R[a, b % 48]
    return (r(i0, j0) * (1 - g) + r(i0, j0 + 1) * g) * (1 - f) + (r(i0 + 1, j0) * (1 - g) + r(i0 + 1, j0 + 1) * g) * f


# semelle : épaisseur ; deborde : saillie ; devant, cote, dos : hauteur du bord ; ample : aisance du cuir.
FORMES = {
    'course': dict(semelle=.034, deborde=.006, devant=.098, cote=.084, dos=.108, ample=.001, releve=.010),
    'terrain': dict(semelle=.027, deborde=.003, devant=.100, cote=.088, dos=.102, ample=.001),
    'montante': dict(semelle=.030, deborde=.004, devant=.158, cote=.146, dos=.162, ample=.003),
    'toile': dict(semelle=.025, deborde=.004, devant=.148, cote=.140, dos=.152, ample=.000),
    'brodequin': dict(semelle=.032, deborde=.007, devant=.176, cote=.168, dos=.180, ample=.005, talon=.010),
    'ville': dict(semelle=.015, deborde=.004, devant=.096, cote=.076, dos=.092, ample=.000, talon=.010),
    'mocassin': dict(semelle=.014, deborde=.002, devant=.078, cote=.066, dos=.084, ample=.000, talon=.008),
    'ballerine': dict(semelle=.009, deborde=.001, devant=.054, cote=.048, dos=.074, ample=-.001),
}


def bord(f, w):
    """Hauteur du bord dans la direction w (0 = la pointe)."""
    c = np.cos(w)
    k = np.clip(c, 0, 1) ** 1.5
    q = np.clip(-c, 0, 1) ** 1.5
    return f['cote'] + (f['devant'] - f['cote']) * k + (f['dos'] - f['cote']) * q


def chaussure(a):
    sexe, nom = a
    f = FORMES[nom]
    L = []
    for cote in (-1, 1):
        centre, axe, P, J, sol, m = pied(sexe, cote)
        a0 = np.arctan2(axe[0], axe[2])
        os_ = np.array(m['os'] + [''], object)
        cn = 'Left' if any(m['os'][b].startswith('Left') for b in m['bi'][(np.sign(m['v'][:, 0]) == cote) & (m['v'][:, 1] > .09)][:, 0]) else 'Right'
        autour = np.nonzero(np.sign(m['v'][:, 0]) == cote)[0]
        tb = m['os'].index(cn + 'ToeBase') if cn + 'ToeBase' in m['os'] else -1
        for niveau, n in enumerate(TOURS):
            w = np.linspace(-np.pi, np.pi, n + 1)
            w = w - .45 * np.sin(w)
            e = f['semelle']
            fin = bord(f, w)
            haut_sol = sol + e + f.get('releve', 0) * np.clip(-np.cos(w), 0, 1)
            contour = tour(sexe, cote, w, np.full(n + 1, .026)) + f['deborde']
            contour = np.maximum(contour, tour(sexe, cote, w, np.full(n + 1, .042)) + f['ample'] + .003 + f['deborde'] * .4)
            rangs = []

            def rang(h, r, y, av=None):
                # h : la hauteur sur la planche, la même aux trois niveaux de détail.
                rangs.append((r, np.broadcast_to(y, r.shape), av if av is not None else np.full(n + 1, avance(.0)), h))
            # Semelle : dessous, bord arrondi, gorge où s'encastre la tige.
            creux = f.get('talon', 0)
            cambre = creux * np.exp(-((np.cos(w) + .10) / .35) ** 2) * .5
            rang(.01, np.zeros(n + 1), sol + creux * .5)
            rang(.10, contour - .006, sol + .000 + cambre)
            if niveau < 2:
                rang(.125, contour, sol + .005 + cambre)
                rang(.175, contour + .0005, sol + (haut_sol - sol) * .6)
            rang(.215, contour - .0005, haut_sol - .002)
            if niveau == 0:
                rang(.225, contour - .0045, haut_sol)
            # Tige : elle colle au pied et s'arrondit au-dessus de la semelle.
            G = [(0, .12, .26, .42, .58, .74, .88, 1), (0, .3, .62, 1), (.1, .6, 1)][niveau]
            for g in G:
                y = haut_sol + (fin - haut_sol) * g
                # Sur le dessus du pied, les rangs se resserrent vers la pointe.
                r = tour(sexe, cote, w, y) + f['ample'] + .0018
                r = np.minimum(r, contour - .0035)
                rang(.235 + .70 * g, r, y, avance(y))
            r = rangs[-1][0]
            if niveau < 2:
                rang(.95, r - .0022, fin + .0022, avance(fin))
            rang(.985, r - .0095, fin - .006, avance(fin))
            R_ = np.array([q[0] for q in rangs])
            Y_ = np.array([q[1] for q in rangs])
            A_ = np.array([q[2] for q in rangs])
            v = np.stack([centre[0] + axe[0] * A_ + np.sin(w + a0) * R_, Y_, centre[2] + axe[2] * A_ + np.cos(w + a0) * R_], 2)
            k = len(rangs)
            # Planche : un pied au-dessus de l'autre, les tours en hauteur.
            hauteur = np.array([q[3] for q in rangs])
            uv = np.stack([np.tile(.01 + .98 * np.linspace(0, 1, n + 1), (k, 1)), np.tile(hauteur[:, None] * .5 + (.5 if cote > 0 else 0), (1, n + 1))], 2)
            v, uv = v.reshape(-1, 3), uv.reshape(-1, 2)
            i, j = [z.ravel() for z in np.mgrid[0:k - 1, 0:n]]
            A = i * (n + 1) + j
            T = np.concatenate([np.c_[A, A + 1, A + n + 2], np.c_[A, A + n + 2, A + n + 1]])
            T = T[np.linalg.norm(np.cross(v[T[:, 1]] - v[T[:, 0]], v[T[:, 2]] - v[T[:, 0]]), axis=1) > 1e-10]
            no = normales(v, T)
            if (no * (v - centre) * [1, 0, 1]).sum() < 0:
                T, no = T[:, ::-1], -no
            niv = [np.zeros((0, 3), int)] * 3
            niv[niveau] = T
            # Attaches : les orteils plient l'avant, la cheville suit la jambe.
            loin = np.linalg.norm(v[:, None] - m['v'][autour][None], axis=2)
            pr = np.exp(-(loin / .018) ** 2) + 1e-9 / (loin + 1e-3)
            o = (pr * ((m['bi'][autour] == tb) * m['bw'][autour]).sum(1)).sum(1) / pr.sum(1)
            o *= np.clip((.10 - v[:, 1]) / .03, 0, 1)
            g = np.clip((v[:, 1] - .070) / .07, 0, 1)
            jambe = g * g * (3 - 2 * g) * (1 - o) * .92
            L.append(fb.Morceau(nom, v, no, uv, np.array([[cn + 'Foot', cn + 'LegAdjust', cn + 'ToeBase', 'Hips']] * len(v), object), np.c_[1 - jambe - o, jambe, o, 0 * o], niv))
    m = fb.serre(fb.colle(L, nom))
    rang_ = np.argsort(-m.w, axis=1, kind='stable')
    m.os, m.w = np.take_along_axis(m.os, rang_, 1), np.take_along_axis(m.w, rang_, 1)
    import jeu
    # Corpulence : les mêmes formes que la jambe.
    M = []
    corps = jeu.morceau(sexe + '/corps')
    B = corps['v']
    cache = np.zeros(len(B), bool)
    for cote in (-1, 1):
        centre, axe, *_ = pied(sexe, cote)
        q = (np.sign(B[:, 0]) == cote) & (B[:, 1] < .24) & (np.abs(B[:, 0]) < .4)
        d = B[q] - centre - axe * avance(B[q][:, 1])[:, None]
        w = np.arctan2(d[:, 0], d[:, 2]) - np.arctan2(axe[0], axe[2])
        cache[np.nonzero(q)[0]] = B[q][:, 1] < bord(f, w) - .016
    M.append(('corps', cache))
    for t in BAS[sexe]:
        # Sous le pantalon, la chaussure s'arrête un peu au-dessus de l'ourlet : elle ne le traverse plus.
        p = jeu.morceau(sexe + '/' + t)['v']
        c = np.zeros(len(m.v), bool)
        for cote in (-1, 1):
            ourlet = p[(np.sign(p[:, 0]) == cote) & (p[:, 1] < .4)][:, 1].min()
            c |= (np.sign(m.v[:, 0]) == cote) & (m.v[:, 1] > ourlet + .022)
        M.append((t, c))
    return nom, fb.ecrit(m, dossier(sexe + '/pied_' + nom), M)


class Plan:
    """La chaussure à plat : le long du pied (0 au talon, 1 à la pointe), en travers (dehors > 0) et en hauteur, en mètres."""

    def __init__(s, sexe, nom):
        import jeu
        m = jeu.morceau(dossier(sexe + '/pied_' + nom))

        class M:
            pass
        t = M()
        q = lambda a: np.c_[a[:, 0], -a[:, 2], a[:, 1]]
        t.v, t.n, t.uv, t.lod = q(m['v']), q(m['n']), m['uv'], lambda e: m['niv'][0].astype(int)
        s.P, s.m = raster(t, N, e=-1e-6)
        x, y, z = s.P[..., 0], s.P[..., 1], s.P[..., 2]
        s.y, s.f = y, FORMES[nom]
        s.l, s.t, s.sol, s.ny = np.zeros_like(x), np.zeros_like(x), np.zeros_like(x), s.P[..., 4]
        for cote in (-1, 1):
            k = np.sign(x) == cote
            centre, axe, P, _, sol, _ = pied(sexe, cote)
            Q = P.reshape(-1, 3)
            Q = Q[Q[:, 1] < .05]
            a = (Q - centre) @ axe
            d = [axe[2], 0, -axe[0]]
            b = ((Q - centre) @ d)
            l = (x - centre[0]) * axe[0] + (z - centre[2]) * axe[2]
            s.long = a.max() - a.min()
            s.l[k] = ((l - a.min()) / s.long)[k]
            s.t[k] = (((x - centre[0]) * d[0] + (z - centre[2]) * d[2] - (b.max() + b.min()) / 2 * 0) * np.sign(d[0]) * cote)[k]
            s.sol[k] = sol
        # Hauteur au-dessus de la semelle, et hauteur du bord.
        jj = (np.arange(N) + .5) / N
        w = np.linspace(-np.pi, np.pi, N)
        w = np.interp((jj - .01) / .98, np.linspace(0, 1, N), w - .45 * np.sin(w))
        s.w = np.tile(w, (N, 1))
        s.bord = bord(s.f, s.w) - y
        dessus = s.sol + s.f['semelle'] + s.f.get('releve', 0) * np.clip(-np.cos(s.w), 0, 1)
        s.semelle = y < dessus - .0008
        s.tige = y - dessus
        s.h, s.v = np.zeros((N, N)), np.ones((N, N))
        s.dehors = s.t > 0

    def peint(s, c, k, teinte):
        k = np.clip(k, 0, 1)[..., None]
        return c * (1 - k) + np.array(C(teinte) if isinstance(teinte, str) else teinte) * k

    def couture(s, d, l=.0016, ombre=.25):
        k = trait(d, l)
        s.v *= 1 - ombre * k
        s.h -= .0007 * k

    def fini(s, sortie, c, grain_=.02):
        import tissus
        # Les pas de vis de la planche : ce que vaut un point, en mètres.
        p = tissus.deborde(s.P, s.m)
        px = flou(np.clip(np.linalg.norm(np.gradient(p[..., :3], axis=1), axis=2), 1e-4, 8e-3), 4)
        py = flou(np.clip(np.linalg.norm(np.gradient(p[..., :3], axis=0), axis=2), 1e-4, 8e-3), 4)
        h = flou(tissus.deborde(s.h, s.m), .8)
        gy, gx = np.gradient(h)
        fond = np.clip(1 + (h - flou(h, 12)) * 90, .6, 1.06)
        # L'ombre dans la gorge, entre la semelle et la tige.
        s.v *= 1 - .45 * np.exp(-(s.tige / .0030) ** 2) * ~s.semelle
        s.v *= np.where(s.bord < .001, .45, 1)
        soin.ecrit(sortie, c * (s.v * soin.trame(s.P, grain_) * fond)[..., None], s.m, np.clip(-gx / px, -1.2, 1.2), np.clip(gy / py, -1.2, 1.2), fond)
        return sortie


def lacets(p, c, debut, fin, teinte, rangs=6, large=.021):
    """Languette, œillets et lacets croisés sur le cou-de-pied."""
    k = (p.l > debut) & (p.l < fin) & ~p.semelle & (p.ny > -.1) & (np.cos(p.w) > 0)
    q = np.where(k, (p.l - debut) / (fin - debut), 0)
    bande = k & (np.abs(p.t - axe_t(p)) < large)
    d = p.t - axe_t(p)
    p.couture(np.where(k, np.abs(d) - large, 1), .0022, .34)
    u = q * rangs % 1
    i = np.floor(q * rangs)
    e = np.abs(u - .5 - (d / large) * .28 * np.where(i % 2 == 0, 1, -1)) * (fin - debut) * p.long / rangs
    l = np.clip((.0030 - e) / .0008, 0, 1) * (np.abs(d) < large - .001) * k
    c = np.where(bande[..., None], c * .86, c)
    c = p.peint(c, l, teinte)
    p.h += .0016 * l
    o = np.where(k, np.hypot(np.abs(d) - large - .0045, (u - .5) * (fin - debut) * p.long / rangs), 1)
    p.v *= 1 - .55 * (o < .0018)
    return c


def axe_t(p):
    """Le milieu du dessus du pied, qui n'est pas tout à fait au milieu de la semelle."""
    k = p.m & ~p.semelle & (p.ny > .35) & (p.l > .45) & (p.l < .92)
    a = np.polyfit(p.l[k].astype(float), p.t[k].astype(float), 2)
    # Le sommet du dessus : là où le tissu regarde vers le ciel.
    return np.polyval(a, np.clip(p.l, .4, .95)) * .85


def bout(p, l0, courbe=.9):
    """Distance signée à une couture de bout, bombée vers le cou-de-pied."""
    return (p.l - l0) * p.long + courbe * 6 * (p.t - axe_t(p)) ** 2


def nom_sur(p, c, logo, l, y, large, teinte=None, dedans=False):
    """Un logo sur le flanc, lisible des deux côtés du corps."""
    A = marques.image(logo)
    H, W = A.shape[:2]
    # Vu de dehors, la pointe du pied droit est à droite, celle du gauche à gauche.
    sens = np.where(p.P[..., 0] > 0, 1, -1) * (-1 if dedans else 1)
    a = (p.l - l) * p.long / large * sens + .5
    b = (y - p.y) / large * W / H + .5
    ok = ~p.semelle & (p.dehors != dedans) & (np.abs(p.ny) < .8) & (a > .005) & (a < .995) & (b > .005) & (b < .995)
    q = A[(np.clip(b, 0, .9999) * H).astype(int), (np.clip(a, 0, .9999) * W).astype(int)]
    return p.peint(c, q[..., 3] * ok, q[..., :3] if teinte is None else teinte)


def mailles(p, pas=.0042):
    p.h += .00035 * np.sin(p.l * p.long * 2 * np.pi / pas) * np.sin(p.y * 2 * np.pi / pas)


def cuir(p, teinte, grain_=.05):
    """Cuir grainé, un peu froissé là où le pied plie."""
    g = vestiaire.grain(51, 1.4)
    p.h += .00006 * g
    p.h += .0009 * np.exp(-((p.l - .70) / .035) ** 2) * np.sin(p.l * p.long * 2 * np.pi / .0085 + 1.5 * vestiaire.grain(52, 14)) * (p.ny > .2)
    return vestiaire.pose(teinte) * (1 + grain_ * .4 * g)[..., None]


def semelle(p, c, teinte, crans=0, bande=None, talon=None):
    s = vestiaire.pose(teinte)
    if talon is not None:
        s = np.where(((p.l < .30) & (p.y < p.sol + p.f['semelle'] * .72))[..., None], C(talon), s)
    c = np.where(p.semelle[..., None], s, c)
    if bande:
        c = p.peint(c, p.semelle * (np.abs(p.y - p.sol - p.f['semelle'] * .62) < .0022), bande)
    if crans:
        k = p.semelle & (p.y < p.sol + .011) & ((p.l * p.long / crans) % 1 < .32)
        p.v *= 1 - .55 * k
        p.h -= .002 * k
    p.couture(np.where(p.semelle, p.y - p.sol - p.f['semelle'] * .40, 1), .0013, .16)
    return c


def course(sortie, sexe, tige, renfort, vague, sol, logo, laces='f4f1ea'):
    """Chaussure de course : maille respirante, renforts soudés, semelle épaisse à deux tons."""
    p = Plan(sexe, 'course')
    c = vestiaire.pose(tige) * (1 + .02 * vestiaire.grain(53, 1))[..., None]
    mailles(p)
    flanc = p.y - p.sol - .034
    # Renforts : la pointe, le talon et une lame qui monte vers les lacets.
    r = (bout(p, .90) > 0) & (p.tige < .022) | (p.l < .20 + .9 * np.clip(.05 - p.tige, 0, .05)) | (p.tige < .009)
    c = np.where((r & ~p.semelle)[..., None], vestiaire.pose(renfort), c)
    p.h += .0009 * flou(r.astype(float), 1)
    # Un seul éclair sur le flanc, comme sur le logo.
    d = (p.l - .56) * p.long - .5 * p.tige + .012 + .013 * (np.abs((p.tige / .030) % 1 - .5) * 4 - 1)
    c = p.peint(c, np.clip((.0048 - np.abs(d)) / .0008, 0, 1) * (p.tige > .008) * (p.tige < .046) * ~p.semelle * (np.abs(p.ny) < .85), vague)
    c = lacets(p, c, .50, .74, laces, 6, .017)
    c = semelle(p, c, sol[0], .018)
    v = p.semelle & (p.y > p.sol + .012 + .006 * np.sin(p.l * 9))
    c = np.where(v[..., None], C(sol[1]), c)
    if logo:
        c = nom_sur(p, c, logo, .33, .078, .066, vague)
    return p.fini(sortie, c)


def terrain(sortie, sexe, tige, vague, sol='f1eee6', logo='adidou', motif=None, talon=None, forme='terrain'):
    """Basket de ville en cuir lisse, semelle plate cousue."""
    p = Plan(sexe, forme)
    c = cuir(p, tige)
    if motif == 'monogramme':
        c = vestiaire.monogramme(p, p.l * p.long + .5 * np.abs(p.t), p.y, 'efe4cf', 'a77b45')
    haute = forme == 'montante'
    t = p.l < .17 + .5 * np.clip(.06 - p.tige, 0, .06)
    if talon:
        c = np.where((t & ~p.semelle)[..., None], cuir(p, talon), c)
    p.couture(np.where(p.semelle, 1, (p.l - .17) * p.long - .13 * np.clip(.06 - p.tige, 0, .06)), .0018, .30)
    d = bout(p, .82)
    p.couture(np.where(p.semelle, 1, d), .0018, .30)
    # Petits trous d'aération sur la pointe.
    o = np.hypot((p.l * p.long / .008) % 1 - .5, (p.t / .008) % 1 - .5)
    p.v *= 1 - .5 * ((o < .16) & (d > .014) & (d < .040) & (p.ny > .72) & ~p.semelle)
    p.couture(np.where(p.semelle | (p.l > .80), 1, p.tige - .012 - .10 * (p.l - .2) ** 2), .0016, .22)
    if vague and not haute:
        for k in (0, 1):
            e = np.abs((p.l - .46 + .05 * k) * p.long - .010 * np.sin(p.tige * 150) + .35 * (p.tige - .03))
            c = p.peint(c, np.clip((.0040 - e) / .0008, 0, 1) * ~p.semelle * (p.tige > .004) * (p.tige < .052) * (np.abs(p.ny) < .8), vague)
    if haute:
        z = ~p.semelle & (p.y > .112) & (p.y < .136) & (np.cos(p.w) < .55)
        c = np.where(z[..., None], cuir(p, vague), c)
        p.h += .0010 * z
        z = ~p.semelle & (bout(p, .80) > 0)
        c = np.where(z[..., None], cuir(p, vague), c)
        c = np.where((~p.semelle & (p.bord < .018))[..., None], cuir(p, vague), c)
    c = lacets(p, c, .44 if haute else .50, .76, 'f4f1ea' if vague != 'f4f1ea' else '1c1c20', 7 if haute else 6)
    if haute:
        c = lacets_hauts(p, c, 'f4f1ea')
    c = semelle(p, c, sol)
    if logo:
        c = nom_sur(p, c, logo, .28, .074 if not haute else .096, .044, vague)
    return p.fini(sortie, c, .015)


def lacets_hauts(p, c, teinte, large=.019, bas=.092):
    """Le laçage continue sur le devant de la cheville."""
    k = (np.cos(p.w) > .35) & (p.y > bas) & (p.bord > .006)
    d = np.sin(p.w) * .052
    u = (p.y - bas) / .0125
    e = np.abs(u % 1 - .5 - d / large * .22 * np.where(np.floor(u) % 2 == 0, 1, -1)) * .0125
    l = np.clip((.0026 - e) / .0008, 0, 1) * (np.abs(d) < large) * k
    p.couture(np.where(k, np.abs(d) - large, 1), .0022, .30)
    p.h += .0015 * l
    return p.peint(c, l, teinte)


def toile(sortie, sexe, tige, sol='f4f0e4', filet='b5382c', motif=None):
    """Causette : toile, bout en caoutchouc, étiquette au talon."""
    p = Plan(sexe, 'toile')
    c = vestiaire.pose(tige) if motif is None else getattr(vestiaire, motif[0])(p, p.l * p.long + .3 * p.t, p.y, *motif[1:])
    f = np.sin(p.l * p.long * 2 * np.pi / .0022) * np.sin(p.y * 2 * np.pi / .0022)
    c = c * (1 + .05 * f)[..., None]
    p.h += .00008 * f
    for d in ((.0, ), (.006, )):
        p.couture(np.where(p.semelle, 1, (p.l - .19) * p.long + d[0]), .0012, .24)
    d = bout(p, .84)
    gomme = (d > 0) & ~p.semelle
    c = np.where(gomme[..., None], vestiaire.pose(sol), c)
    p.h += .0012 * flou(gomme.astype(float), 1)
    c = lacets(p, c, .46, .80, 'f7f4ea', 7, .018)
    c = lacets_hauts(p, c, 'f7f4ea')
    c = semelle(p, c, sol, 0, filet)
    # Une pastille ronde à la cheville, avec un tabouret : la causette, on la fait assis.
    r = np.hypot((p.l - .27) * p.long, p.y - .108)
    k = p.dehors & ~p.semelle
    c = p.peint(c, k * np.clip((.0160 - r) / .0008, 0, 1), 'f7f4ea')
    c = p.peint(c, k * np.clip((.0012 - np.abs(r - .0135)) / .0006, 0, 1), filet)
    a, b = (p.l - .27) * p.long, p.y - .108
    c = p.peint(c, k * ((np.abs(b - .004) < .0016) & (np.abs(a) < .0075) | (np.abs(np.abs(a) - .005) < .0011) & (b < .004) & (b > -.0075)), '1f2c4a')
    return p.fini(sortie, c, .02)


def brodequin(sortie, sexe, tige='b98343', col='5b3a22', sol='4a3524'):
    """Timbre-Lent : nubuck épais, triple piqûre, semelle à crans."""
    p = Plan(sexe, 'brodequin')
    c = vestiaire.pose(tige) * (1 + .045 * vestiaire.grain(54, 2.2) + .03 * vestiaire.grain(55, 9))[..., None]
    haut = p.bord < .024
    c = np.where((haut & ~p.semelle)[..., None], cuir(p, col), c)
    p.h += .0022 * haut * (1 + .4 * np.sin(p.w * 26))
    for e in (0, .0045, .009):
        p.couture(np.where(p.semelle, 1, bout(p, .78) + e), .0011, .26)
        p.couture(np.where(p.semelle | (p.l > .55), 1, (p.l - .26) * p.long - .25 * (p.y - .06) + e), .0011, .26)
    c = lacets(p, c, .46, .72, '7c5a35', 5, .020)
    c = lacets_hauts(p, c, '7c5a35', .021)
    c = semelle(p, c, sol, .017, 'd8b27a')
    # Une escargot frappé dans le cuir, au talon.
    r, t = np.hypot((p.l - .20) * p.long, p.y - .085), np.arctan2(p.y - .085, (p.l - .20) * p.long)
    k = p.dehors & ~p.semelle & (r < .0125) & (np.abs(((r / .0042 - t / (2 * np.pi)) % 1) - .5) < .17)
    p.v *= 1 - .38 * k
    p.h -= .0008 * k
    return p.fini(sortie, c, .04)


def ville(sortie, sexe, tige, bout_=None, sol='1d1713', laces=None, richelieu=False):
    """Chaussure de ville en cuir ciré : bout rapporté, quartiers ouverts, trépointe piquée."""
    p = Plan(sexe, 'ville')
    # Un cirage plus clair sur le dessus, plus sombre au bout et au talon.
    c = cuir(p, tige, .03) * (.86 + .20 * np.clip(p.ny, 0, 1) - .16 * np.clip((p.l - .82) / .15, 0, 1) - .12 * np.clip((.2 - p.l) / .2, 0, 1))[..., None]
    d = bout(p, .80)
    if bout_:
        autre = cuir(p, bout_, .03)
        c = np.where((~p.semelle & ((d > 0) | (p.l < .27 - .9 * np.clip(p.tige - .02, 0, .1)) | (np.abs((p.l - .52) * p.long - .5 * (p.tige - .02)) < .020) & (p.ny < .75)))[..., None], autre, c)
    p.couture(np.where(p.semelle, 1, d), .0018, .42)
    p.couture(np.where(p.semelle, 1, d - .0045), .0011, .22)
    p.couture(np.where(p.semelle | (p.l > .66), 1, (p.l - .62) * p.long - .9 * (p.tige - .035)), .0018, .40)
    if richelieu:
        # Fleurage : une ligne de petits trous le long des coutures.
        for e in (d + .006, d - .010):
            o = np.hypot(e, (p.t / .0068 % 1 - .5) * .0068)
            p.v *= 1 - .7 * ((o < .0014) & ~p.semelle)
        o = np.minimum(np.hypot(d - .026, p.t - axe_t(p)), np.hypot(d - .026, np.abs(p.t - axe_t(p)) - .008))
        p.v *= 1 - .7 * ((o < .0019) & ~p.semelle)
    c = lacets(p, c, .56, .73, laces or tige, 4, .013)
    c = semelle(p, c, sol, 0, None)
    o = p.semelle & (np.abs(p.y - p.sol - p.f['semelle'] * .92) < .0012) & ((p.w * 40) % 1 < .55)
    c = p.peint(c, o, 'b99a6a')
    return p.fini(sortie, c, .012)


def mocassin(sortie, sexe, tige, etoffe=None, sol='6b4a2e', mors='c9a24b'):
    """Mocassin : plateau cousu main ; en daim, en cuir, ou en pagne tissé."""
    p = Plan(sexe, 'mocassin')
    daim = etoffe == 'daim'
    c = vestiaire.pose(tige) * (1 + .05 * vestiaire.grain(56, 1.6) + .04 * vestiaire.grain(57, 8))[..., None] if daim else cuir(p, tige)
    d = np.abs(p.t - axe_t(p))
    # Le plateau : une couture froncée qui fait le tour du dessus.
    e = np.where(~p.semelle & (p.l > .50), np.hypot(np.clip(p.l - .74, 0, 1) * p.long * 1.0, d) - .026, 1)
    if etoffe not in (None, 'daim'):
        z = getattr(vestiaire, etoffe)(p, p.t, p.l * p.long)
        c = np.where((e < 0)[..., None], z, c)
    p.h += .0016 * np.clip(1 - np.abs(e) / .003, 0, 1) * (1 + .5 * np.sin((p.l * p.long + d) * 2 * np.pi / .0052))
    p.v *= 1 - .30 * trait(e, .0022) * (.6 + .4 * np.sin((p.l * p.long + d) * 2 * np.pi / .0052))
    # La patte en travers du cou-de-pied.
    b = np.abs((p.l - .60) * p.long) - .010
    k = ~p.semelle & (b < 0) & (d < .040) & (p.ny > 0)
    p.h += .0014 * k
    p.v *= 1 - .3 * trait(np.where(d < .042, b, 1), .0016) * ~p.semelle
    if mors:
        g = np.where(~p.semelle & (p.ny > .2), np.minimum(np.abs(np.hypot((p.l - .60) * p.long, d - .013) - .0055), np.hypot((p.l - .60) * p.long, np.clip(d - .008, 0, 1))), 1)
        q = np.clip((.0019 - g) / .0007, 0, 1)
        c = p.peint(c, q, mors)
        p.h += .0018 * q
    c = semelle(p, c, sol)
    return p.fini(sortie, c, .03 if daim else .012)


def ballerine(sortie, sexe, tige, etoffe=None, sol='3a2a20'):
    p = Plan(sexe, 'ballerine')
    c = cuir(p, tige) if etoffe is None else getattr(vestiaire, etoffe)(p, p.l * p.long * .9 + .4 * p.t, p.y * 1.0 + .6 * np.abs(p.t))
    p.couture(np.where(p.semelle, 1, p.bord - .0045), .0014, .28)
    # Un petit nœud plat sur le devant.
    a = p.t - axe_t(p)
    b = p.bord * (np.cos(p.w) > .8) + 1 * (np.cos(p.w) <= .8)
    n_ = (np.abs(b - .008) < .0022 + .32 * np.abs(a)) & (np.abs(a) < .014)
    p.h += .0016 * flou(n_.astype(float), .8)
    p.v *= 1 - .22 * trait(np.abs(a) - .0025, .0012) * n_
    if etoffe:
        c = np.where((n_ & ~p.semelle)[..., None], C(tige), c)
    c = semelle(p, c, sol)
    return p.fini(sortie, c, .012)


GRIS = np.full(3, .80)
# (dessin, numéro, nom, forme, arguments, couleur au choix du joueur)
MODELES = {
    'h': [
        (terrain, 2, 'Baskets basses', 'terrain', (GRIS, '5a5a5e', 'e9e9e9', None), 1),
        (terrain, 3, 'Baskets montantes', 'montante', (GRIS, '9a9a9e', 'e9e9e9', None, None, None, 'montante'), 1),
        (ville, 4, 'Chaussures de ville', 'ville', (np.full(3, .62),), 1),
        (course, 5, 'Niaké Vitesse', 'course', ('e23b2a', '1c1c20', 'f7f2e6', ('f3efe4', 'e23b2a'), 'niake'), 0),
        (terrain, 6, 'Adidou Lagune', 'terrain', ('f4f1ea', '17406b', 'f4f1ea', 'adidou', None, '17406b'), 0),
        (terrain, 7, 'Air Gourdon', 'montante', ('f4f1ea', 'b32a26', 'f4f1ea', 'gourdon', None, '1c1c20', 'montante'), 0),
        (toile, 8, 'Causette', 'toile', ('1f2c4a',), 0),
        (brodequin, 9, 'Timbre-Lent', 'brodequin', (), 0),
        (mocassin, 10, 'Mocassins en daim', 'mocassin', ('8a5a34', 'daim'), 0),
        (ville, 11, 'Richelieus deux tons', 'ville', ('efe6d2', '5a321d', '3a2417', '5a321d', True), 0),
        (mocassin, 12, 'Mocassins en pagne kita', 'mocassin', ('1c1c20', 'kita', '1d1713', None), 0),
        (terrain, 13, 'Louis Vitesse', 'terrain', ('efe4cf', None, 'f7f2e6', None, 'monogramme', '7a4a2a'), 0),
        (terrain, 14, 'Balance Gars', 'montante', ('26262a', 'f2a929', '1c1c20', 'balance', None, '3a3a40', 'montante'), 0),
    ],
    'f': [
        (terrain, 2, 'Baskets basses', 'terrain', (GRIS, '5a5a5e', 'e9e9e9', None), 1),
        (terrain, 3, 'Baskets montantes', 'montante', (GRIS, '9a9a9e', 'e9e9e9', None, None, None, 'montante'), 1),
        (ville, 4, 'Chaussures de ville', 'ville', (np.full(3, .62),), 1),
        (course, 5, 'Niaké Vitesse', 'course', ('2aa198', 'f3efe4', 'f7e27a', ('f7f4ea', 'f08a7a'), 'niake'), 0),
        (terrain, 6, 'Adidou Lagune', 'terrain', ('f7f3ea', '7a5bb0', 'f7f3ea', 'adidou', None, '7a5bb0'), 0),
        (terrain, 7, 'Air Gourdon', 'montante', ('f7f3ea', 'e08a9a', 'f7f3ea', 'gourdon', None, '8a3a52', 'montante'), 0),
        (toile, 8, 'Causette', 'toile', ('c23b2e', 'f4f0e4', '1f2c4a'), 0),
        (toile, 9, 'Causette en pagne', 'toile', ('c23b2e', 'f4f0e4', '1f2c4a', ('soleils',)), 0),
        (ballerine, 10, 'Ballerines', 'ballerine', (GRIS,), 1),
        (ballerine, 11, 'Ballerines en baoulé', 'ballerine', ('1c2b52', 'baoule'), 0),
        (mocassin, 12, 'Mocassins à mors', 'mocassin', ('7a1f2b',), 0),
        (terrain, 13, 'Louis Vitesse', 'terrain', ('efe4cf', None, 'f7f2e6', None, 'monogramme', '7a4a2a'), 0),
        (brodequin, 14, 'Timbre-Lent', 'brodequin', (), 0),
    ],
}
ECLAT = dict(terrain=.45, course=.25, ville=1.3, toile=.10, brodequin=.08, mocassin=.8, ballerine=.7)


def tenues():
    """Ajoute les chaussures aux tenues lues par le jeu, à la suite de celles de tailleur.py."""
    import os
    chemin = os.path.join(soin.OUT, 'soin', 'tenues.txt')
    L = [x for x in open(chemin, encoding='utf-8').read().splitlines() if '|chaussures_' not in x and '_pied_' not in x]
    for s, M in MODELES.items():
        for f, i, n, forme_, a, teinte in M:
            t = '%s_pied_%d' % (s, i)
            L.append('tenue|chaussures_%s|%d|%s|pied_%s;%s;%s' % (s, i, n, forme_, t, '*' if teinte else ''))
            L.append('eclat|%s|%g' % (t, .08 if any(isinstance(z, str) and z == 'daim' for z in a) else ECLAT[f.__name__]))
    open(chemin, 'w', encoding='utf-8').write('\n'.join(L) + '\n')


def fait(a):
    return a[0](*a[1:])


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    voulu = sys.argv[2:]
    tenues()
    for s in 'hf':
        for c in (-1, 1):
            forme(s, c)
    with ProcessPoolExecutor(3) as x:
        if not voulu or 'formes' in voulu:
            for r in x.map(chaussure, [(s, n) for s in 'hf' for n in sorted({q[3] for q in MODELES[s]})]):
                print(*r, flush=True)
        for r in x.map(fait, [(f, '%s_pied_%d' % (s, i), s, *a) for s, M in MODELES.items() for f, i, _, _, a, _ in M if not voulu or '%s_pied_%d' % (s, i) in voulu]):
            print(r, flush=True)
