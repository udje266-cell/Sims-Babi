"""Garde-robe adulte « Stylized Premium », par lots : même coupe et mêmes motifs que le jeu, avec de vrais plis, des coutures et des bords finis en relief.

Usage : UMA=<dossier d'UMA> python3 etoffes.py <dossier de sortie> [lot]
Écrit <vêtement>_soin.png et <vêtement>_relief.png. Les images et morceaux d'origine ne sont jamais touchés.
"""
import sys

import numpy as np

import garderobe
import soin
import tissus
from soin import N, creux, deborde, ecrit, flou, raster, sillons, trait, trame

# Les motifs se dessinent ici deux fois plus fin que dans l'ancien style.
tissus.N = N


class Coupe:
    """Le maillage du jeu, plus simple que l'original : un motif calé dessus reste droit à l'écran."""

    def __init__(s, nom):
        import jeu
        # « soin:h/… » : un morceau retaillé pour ce style.
        m = jeu.morceau(soin.dossier(nom[5:]) if nom.startswith('soin:') else ('h/' if nom.startswith('male_') else 'f/') + nom)
        tourne = lambda a: np.c_[a[:, 0], -a[:, 2], a[:, 1]]
        s.v, s.n, s.uv, s.niv = tourne(m['v']), tourne(m['n']), m['uv'], m['niv']

    def lod(s, etage):
        return s.niv[etage].astype(int)


def bords(nom, etage=0):
    """Les bords libres d'un vêtement, en points serrés : encolure, manches, bas, taille…"""
    from formes import soude
    s = Coupe(nom)
    v = np.c_[s.v[:, 0], s.v[:, 2], -s.v[:, 1]]
    t = s.lod(etage)
    co, _ = soude(v, t)
    c = co[t]
    e = np.sort(np.concatenate([c[:, [0, 1]], c[:, [1, 2]], c[:, [2, 0]]]), 1)
    u, k = np.unique(e, axis=0, return_counts=True)
    u = u[k == 1]
    place = np.zeros((co.max() + 1, 3))
    place[co] = v
    pere = {i: i for i in np.unique(u)}

    def tete(i):
        while pere[i] != i:
            i = pere[i]
        return i
    for a, b in u:
        pere[tete(a)] = tete(b)
    boucles = {}
    for a, b in u:
        f = np.linspace(0, 1, 5)[:, None]
        boucles.setdefault(tete(a), []).append(place[a] * (1 - f) + place[b] * f)
    return [np.unique(np.concatenate(b), axis=0) for b in boucles.values() if len(b) > 5]


def distance(P, m, L):
    """Distance de chaque point de tissu au bord le plus proche parmi L."""
    d = np.full(m.shape, 9.)
    if not L:
        return d
    B = np.concatenate(L)[None]
    Q = P[m][:, :3]
    d[m] = np.concatenate([np.sqrt(((q[:, None] - B) ** 2).sum(2).min(1)) for q in np.array_split(Q, max(1, len(Q) // 6000))])
    return d


class Piece:
    """Un vêtement déplié : place sur le corps, bords, hauteur du tissu et ombre peinte."""

    def __init__(s, nom, genre, force=1.):
        s.nom = nom
        # D'abord avec un peu de marge pour les coutures, puis au point près : sans cela, les triangles débordent et les rayures ondulent.
        s.P, s.m = raster(Coupe(nom), N)
        P, m = raster(Coupe(nom), N, e=-1e-6)
        s.P[m] = P[m]
        s.x, s.y, s.z = s.P[..., 0], s.P[..., 1], s.P[..., 2]
        s.ax = np.abs(s.x)
        s.devant = s.P[..., 5] > .1
        s.boucles = bords(nom)
        s.h = (genre(s.P) if callable(genre) else creux(s.P, genre)) * force
        s.v = np.ones(s.m.shape)

    def bord(s, garde):
        """Distance aux bords dont le milieu plaît à garde(x, y, z)."""
        return distance(s.P, s.m, [b for b in s.boucles if garde(*b.mean(0))])

    def calme(s, d, large):
        """Près d'un bord cousu, le tissu ne plisse presque plus."""
        s.h = s.h * (.25 + .75 * np.clip(d / large, 0, 1))

    def cote(s, d, large, sens, relief=.0012):
        """Bord-côte : une bande épaisse, finement rayée, avec sa couture."""
        k = np.clip((large - d) / .003, 0, 1)
        s.h = s.h * (1 - k) + k * (.0016 + relief * .5 * np.sin(sens * 2 * np.pi / .0055))
        s.v *= 1 - .10 * k - .05 * k * np.sin(sens * 2 * np.pi / .0055)
        s.couture(d - large, .0022, .20)

    def ourlet(s, d, large):
        """Double épaisseur au bord, et deux rangs de piqûres."""
        s.h = s.h + .0011 * np.clip((large - d) / .002, 0, 1)
        s.v *= 1 - .13 * trait(d - large, .0016) - .09 * trait(d - large + .005, .0012)

    def couture(s, d, large=.0024, ombre=.16):
        k = trait(d, large)
        s.h = s.h - .0014 * k
        s.v *= 1 - ombre * k

    def poche(s, forme):
        """forme : distance signée au bord de la poche, négative dedans."""
        s.h = s.h + .0012 * np.clip(-forme / .002, 0, 1)
        s.v *= (1 - .20 * trait(forme, .0022)) * (1 - .08 * trait(forme + .006, .0012))

    def bouton(s, d, rayon=.0062):
        s.h = s.h + .0016 * np.clip((rayon - d) / .0012, 0, 1)
        s.v *= 1 - .34 * (d < rayon) - .15 * trait(d - rayon, .0012)

    def fini(s, sortie, couleur, grain=.03, neutre=None):
        """couleur : gris clair que le jeu teinte (un nombre), ou image en couleurs."""
        h = flou(deborde(s.h, s.m), 1.1)
        p = deborde(s.P, s.m)
        pas = np.hypot(np.linalg.norm(np.gradient(p[..., :3], axis=1), axis=2), 1e-5)
        pas = flou(np.clip(pas, 2e-4, 8e-3), 8)
        gy, gx = np.gradient(h)
        nx, ny = np.clip(-gx / pas, -1.3, 1.3), np.clip(gy / pas, -1.3, 1.3)
        fond = np.clip(1 + (h - flou(h, 24)) * 60, .62, 1.05)
        c = np.dstack([np.full(s.m.shape, couleur)] * 3) if np.isscalar(couleur) else couleur[..., :3]
        c = c * (s.v * trame(s.P, grain) * fond)[..., None]
        m = s.m
        if neutre is not None:
            # Un coin uni, réservé au col rapporté : le tissu à gauche, son liseré plus sombre à droite.
            m = m.copy()
            m[:40, :40] = True
            c[:40, :40], c[:40, 24:40] = neutre[0], neutre[1]
            nx[:40, :40] = ny[:40, :40] = 0
            fond[:40, :40] = 1
        ecrit(sortie, c, m, nx, ny, fond)
        return sortie


COU = lambda x, y, z: abs(x) < .08 and y > 1.33
MANCHE = lambda x, y, z: abs(x) > .25
BAS = lambda x, y, z: y < 1.16


def bosse(y, c, l):
    return np.exp(-((y - c) / l) ** 2)


def haut_f(P):
    """Haut de femme : le tissu tire à l'aisselle, tombe sous la poitrine et se casse à la taille."""
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    ax, t = np.abs(x), np.arctan2(x, z) * .15
    dx, dy = ax - .165, y - 1.43
    ray = np.hypot(dx, dy) + 1e-4
    manche = np.clip((ax - .19) / .03, 0, 1)
    h = .0040 * np.exp(-(ray / .14) ** 2) * np.clip((ray - .02) / .04, 0, 1) * sillons(np.arctan2(dx, -dy) * .14, ray, .032, 3)
    h += .0034 * bosse(y, 1.26, .06) * sillons(t, y, .042, 11) * (1 - manche)
    h += .0036 * bosse(y, 1.18, .04) * sillons(y + .25 * np.abs(t), t, .028, 17) * (1 - manche)
    return h + .0026 * manche * sillons(ax * .8 + y * .6, z, .032, 23)


def jambe_f(P):
    """Axe de la jambe, qui s'écarte vers la cheville au repos."""
    return np.interp(P[..., 1], [.08, .95], [.225, .115])


def bas_f(P, pli=False):
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    ax = np.abs(x)
    j = ax - jambe_f(P)
    h = .0040 * bosse(y, .60, .09) * sillons(y + .35 * j, x, .038, 31) + .0050 * bosse(y, .17, .09) * sillons(y - .3 * j, x, .034, 37)
    dx, dy = ax - .01, y - .99
    ray = np.hypot(dx, dy)
    h += .0040 * np.exp(-(ray / .13) ** 2) * np.clip((ray - .025) / .05, 0, 1) * sillons(np.arctan2(dy, dx) * .13, ax, .030, 41)
    h += .0016 * sillons(j + .1 * z, y, .06, 43)
    if pli:
        h += .0045 * np.exp(-np.abs(j) / .008) * (P[..., 5] > 0) * (y < 1.0)
    return h


def pince_f(P):
    return bas_f(P, True)


def collant(P):
    x, y = P[..., 0], P[..., 1]
    j = np.abs(x) - jambe_f(P)
    return .0012 * (bosse(y, .60, .06) + bosse(y, .18, .07)) * sillons(y + .4 * j, x, .026, 31) + .0014 * bosse(y, .97, .06) * sillons(y - .6 * np.abs(x), x, .03, 41)


def jupe_f(P):
    """Jupe droite : lisse aux hanches, des godets souples vers le bas."""
    a, y = np.arctan2(P[..., 0], P[..., 2]), P[..., 1]
    k = np.clip((1.04 - y) / .30, 0, 1)
    return .0095 * k * np.sin(a * 11 + 1.1 * np.sin(y * 8 + a)) + .0018 * bosse(y, 1.08, .05) * sillons(a * .17, y, .03, 5)


def plis_plats(P):
    a, y = np.arctan2(P[..., 0], P[..., 2]), P[..., 1]
    return .0075 * ((a / (2 * np.pi) * 36) % 1) * np.clip((1.15 - y) / .10, .25, 1)


def satin(P):
    """Robe habillée : des plis en biais partent de la taille."""
    a, y = np.arctan2(P[..., 0], P[..., 2]), P[..., 1]
    return .0055 * bosse(y, 1.20, .13) * sillons(y + .10 * a, a * .16, .040, 61) + .0085 * np.clip((1.10 - y) / .28, 0, 1) * np.sin(a * 9 + 5 * y)


def tour(p):
    return np.arctan2(p.x, p.z) * .17


def tee(sortie, nom, couleur, cou='cote', grain=.03, genre='chemise', force=.85):
    """Tee-shirt : col en bord-côte, manches et bas surpiqués, coutures d'épaule et d'emmanchure."""
    p = Piece(nom, genre, force)
    dc, dm, db = p.bord(COU), p.bord(MANCHE), p.bord(BAS)
    if not nom.startswith('male_'):
        genre, cou = haut_f, 'v'
        p.h = haut_f(p.P)
    p.calme(np.minimum(dc, dm), .05)
    angle = np.arctan2(p.x, p.z + .02) * .075
    if cou == 'cote':
        p.cote(dc, .017, angle)
    elif cou == 'v':
        p.ourlet(dc, .010)
    p.ourlet(dm, .018)
    p.ourlet(db, .020)
    # L'emmanchure descend de l'épaule à l'aisselle.
    p.couture(np.where(p.y > (1.24 if nom.startswith('male_') else 1.37), p.ax - (.205 if nom.startswith('male_') else .172) + .10 * np.clip(1.40 - p.y, -.1, .1), 1), .0022, .12)
    c = couleur(p) if callable(couleur) else couleur
    return p.fini(sortie, c, grain)


def debardeur(sortie, nom, couleur):
    """Débardeur : un biais fin autour du cou et des bras."""
    p = Piece(nom, 'chemise', .8) if nom.startswith('male_') else Piece(nom, haut_f, .9)
    d, db = p.bord(lambda x, y, z: y > 1.12), p.bord(BAS)
    p.calme(d, .04)
    p.cote(d, .011, tour(p), .0006)
    p.ourlet(db, .020)
    return p.fini(sortie, couleur)


def polo(sortie, nom, couleur):
    """Polo : maille piquée, patte à trois boutons, bord de manche en côte ; le vrai col est rapporté."""
    p = Piece(nom, 'chemise', .75)
    dm, db, cou = p.bord(MANCHE), p.bord(BAS), tissus.encolure(p.P)
    p.calme(dm, .05)
    p.cote(dm, .020, p.z)
    p.ourlet(db, .020)
    patte = p.devant & (p.ax < .017) & (p.y > cou - .15)
    p.h = p.h + .0010 * patte
    p.v *= 1 - .20 * p.devant * trait(p.ax - .017, .002) * (p.y > cou - .15) - .20 * trait(p.y - cou + .15, .002) * (p.ax < .017) * p.devant
    for k in range(3):
        p.bouton(np.where(p.devant, np.hypot(p.x, p.y - (cou - .035 - .045 * k)), 1), .0052)
    # Petites alvéoles de la maille.
    p.h = p.h + .00022 * np.sin(p.x * 2 * np.pi / .006) * np.sin(p.y * 2 * np.pi / .006)
    return p.fini(sortie, couleur, .05, (.90, .62))


def bazin(sortie, nom, dessin):
    """Bazin : tissu amidonné, plis larges et broderie en relief."""
    p = Piece(nom, 'chemise', 1.1)
    c = dessin(p.P, p.m, None)
    fil = np.abs(c - tissus.C('f3e3b0')).sum(2) < .02
    p.h = p.h + .0011 * flou(fil.astype(float), .8)
    p.ourlet(p.bord(BAS), .024)
    p.ourlet(p.bord(MANCHE), .016)
    return p.fini(sortie, c, .015)


CHEVILLE = lambda x, y, z: y < .85


def braguette(p, haut):
    d = p.devant & (p.x > -.004) & (p.y < haut - .035) & (p.y > haut - .19)
    p.couture(np.where(d, p.x - .030 * np.clip((p.y - haut + .20) / .05, 0, 1) ** .5, 1), .0018, .16)
    p.couture(np.where(p.devant & (p.y > .82) & (p.y < haut - .03), p.x, 1), .0018, .14)


def ceinture(p, haut, large=.036):
    d = haut - p.y
    p.h = p.h * np.clip((d - large) / .02, .15, 1) + .0014 * np.clip((large - d) / .002, 0, 1)
    p.v *= 1 - .20 * trait(d - large, .0022)
    return d


def jean(sortie, nom, dessin):
    """Jean : ceinture à passants, poches, coutures doubles au fil ocre, moustaches et délavage."""
    femme = not nom.startswith('male_')
    p = Piece(nom, bas_f if femme else 'jean')
    haut = p.y[p.m].max()
    d = ceinture(p, haut)
    a = np.arctan2(p.x, p.z)
    for c in (-2.4, -.62, .62, 2.4, np.pi):
        k = np.clip(1 - np.abs(np.angle(np.exp(1j * (a - c)))) * .15 / .006, 0, 1) * (d < .046)
        p.h = p.h + .0016 * np.clip(k * 3, 0, 1)
    p.bouton(np.where(p.devant, np.hypot(p.x, d - .018), 1), .008)
    braguette(p, haut)
    # Poches de devant arrondies, poches plaquées derrière.
    p.couture(np.where(p.devant & (p.ax > .055) & (d > .034), np.hypot((p.ax - .175) / 1.15, d - .034) - .075, 1), .0022, .22)
    dos = p.P[..., 5] < -.1
    p.poche(np.where(dos, np.maximum(np.abs(p.ax - .088) - .050 + .10 * np.clip(d - .15, 0, 1), np.abs(d - .125) - .055), 1))
    cote = np.where(np.abs(p.P[..., 3]) > .75, p.z + .01, 1)
    p.couture(cote, .0022, .16)
    c = dessin(p.P, p.m, None)
    if dessin is garderobe.dechire:
        c = troue(p)
    # Le fil ocre des piqûres.
    fil = np.clip(trait(cote - .006, .0011) + (d < .3) * trait(d - .040, .0011), 0, 1) * ((p.y * 260 + p.x * 180) % 1 < .65)
    c = c * (1 - .7 * fil[..., None]) + tissus.C('b9803c') * .7 * fil[..., None]
    # Moustaches claires à l'aine, usure sur les arêtes des plis.
    use = np.clip((p.h - flou(p.h, 9)) * 160, 0, .12)
    c = c + (tissus.C('9fb6d2') - c) * use[..., None]
    return p.fini(sortie, c, .05)


def troue(p):
    """Jean usé, fendu aux genoux : des fils blancs en travers, sur le bleu clair effiloché."""
    c = garderobe.jean(p.P, p.m, None) * 1.12
    axe = jambe_f(p.P) if not p.nom.startswith('male_') else .105 + .06 * np.clip((.9 - p.y) / .8, 0, 1)
    j = p.ax - axe
    g = flou(np.random.default_rng(4).random((N, N)), 2)
    g = (g - g.mean()) / g.std()
    for y, l, large in ((.545, .022, .046), (.625, .013, .038), (.76, .010, .034)):
        # Une fente en amande.
        k = (np.abs(p.y - y + g * .002) / l) ** 2 + (np.abs(j + g * .002) / large) ** 2
        d = p.P[..., 5] > .2
        bord, trou = d & (k < 1.35), d & (k < 1)
        c[bord] = tissus.C('c3d2e6')
        fil = .5 + .5 * np.sin(p.y * 2 * np.pi / .0042 + g * .6)
        c[trou] = (tissus.C('8fa3bd') + (tissus.C('f2f4f6') - tissus.C('8fa3bd')) * fil[..., None])[trou]
        p.h = p.h - .0016 * trou
    return c


def pantalon(sortie, nom, couleur, genre='pantalon', ombre=.16):
    p = Piece(nom, genre)
    haut = p.y[p.m].max()
    d = ceinture(p, haut)
    braguette(p, haut)
    p.couture(np.where(p.devant & (p.ax > .09) & (d > .036) & (d < .20), p.ax - .115 - (d - .036) * .42, 1), .0022, ombre + .06)
    p.couture(np.where(np.abs(p.P[..., 3]) > .75, p.z + .01, 1), .0020, ombre)
    dos = p.P[..., 5] < -.1
    p.couture(np.where(dos & (np.abs(p.ax - .085) < .052), d - .115, 1), .0024, .24)
    p.bouton(np.where(p.devant, np.hypot(p.x, d - .018), 1), .0065)
    return p.fini(sortie, couleur, .04)


def jogging(sortie, nom, couleur, serre=True):
    """Jogging : taille et chevilles froncées, cordon, tissu épais."""
    p = Piece(nom, 'jogging')
    haut = p.y[p.m].max()
    d = haut - p.y
    p.cote(d, .042, tour(p), .0022)
    if serre:
        p.cote(p.bord(CHEVILLE), .045, np.arctan2(p.ax - .11, p.z) * .06, .0018)
    for s in (-1, 1):
        cordon = np.where(p.devant & (d > .03) & (d < .15), np.abs(p.x - s * (.010 + .05 * (d - .03))), 1)
        p.h = p.h + .0025 * np.clip((.0042 - cordon) / .0012, 0, 1)
        p.v *= 1 + .10 * (cordon < .004) - .20 * trait(cordon - .0052, .0016)
    p.couture(np.where(p.devant & (p.ax > .09) & (d > .045) & (d < .20), p.ax - .120 - (d - .045) * .36, 1), .0024, .2)
    c = couleur(p) if callable(couleur) else couleur
    return p.fini(sortie, c, .06)


def short(sortie, nom, couleur, sport=False):
    p = Piece(nom, 'short')
    haut = p.y[p.m].max()
    d = haut - p.y
    if sport:
        p.cote(d, .038, tour(p), .0020)
    else:
        ceinture(p, haut)
        braguette(p, haut)
        p.bouton(np.where(p.devant, np.hypot(p.x, d - .018), 1), .0065)
    p.ourlet(p.bord(CHEVILLE), .022)
    p.couture(np.where(p.devant & (p.ax > .09) & (d > .040) & (d < .20), p.ax - .118 - (d - .04) * .38, 1), .0024, .2)
    p.couture(np.where(np.abs(p.P[..., 3]) > .75, p.z + .01, 1), .0020, .14)
    return p.fini(sortie, couleur, .04)


def chemisier(sortie, nom, couleur):
    """Chemisier : patte de boutonnage, poche de poitrine ; le vrai col est rapporté."""
    p = Piece(nom, haut_f)
    dm, db, cou = p.bord(MANCHE), p.bord(BAS), tissus.encolure(p.P)
    p.calme(dm, .04)
    p.ourlet(dm, .016)
    p.ourlet(db, .016)
    p.h = p.h + .0009 * (p.devant & (p.ax < .015))
    p.v *= 1 - .18 * p.devant * trait(p.ax - .015, .0018)
    for k in range(5):
        p.bouton(np.where(p.devant, np.hypot(p.x, p.y - (cou - .03 - .070 * k)), 1), .0050)
    p.couture(np.where(p.y > 1.37, p.ax - .172 + .10 * np.clip(1.40 - p.y, -.1, .1), 1), .0022, .12)
    return p.fini(sortie, couleur, .02, (.80, .56))


def brassiere(sortie, nom, couleur):
    """Haut de sport : large bande élastique, bords gansés, découpe en relief."""
    p = Piece(nom, haut_f, .45)
    bas, reste = p.bord(lambda x, y, z: y < 1.45), p.bord(lambda x, y, z: y > 1.45)
    p.cote(bas, .026, tour(p), .0010)
    p.cote(reste, .009, tour(p), .0004)
    p.couture(np.where(p.devant, p.ax - .055 - .25 * (p.y - 1.42), 1), .0020, .13)
    return p.fini(sortie, couleur, .02)


def legging(sortie, nom, couleur):
    p = Piece(nom, collant)
    d = p.y[p.m].max() - p.y
    p.h = p.h + .0010 * np.clip((.055 - d) / .003, 0, 1)
    p.couture(d - .055, .0022, .16)
    p.ourlet(p.bord(CHEVILLE), .012)
    p.couture(np.where(np.abs(p.P[..., 3]) > .7, p.z + .01, 1), .0018, .12)
    return p.fini(sortie, couleur, .03)


def doublure(p, c, teinte):
    """La doublure qui ferme la jupe tient sur un seul point de la planche."""
    import jeu
    u, k = np.unique(np.round(jeu.morceau('f/' + p.nom)['uv'], 4), axis=0, return_counts=True)
    assert k.max() >= 20, k.max()
    x, y = (u[k.argmax()] * (N - 1)).round().astype(int)
    z = np.s_[max(0, N - 1 - y - 4):N - y + 4, max(0, x - 4):x + 5]
    c[z], p.m[z], p.h[z], p.v[z] = teinte, True, 0, 1


def jupe(sortie, nom, couleur, genre='jupe', dessous=.30):
    """Jupe : ceinture montée, fermeture derrière, ourlet surpiqué."""
    p = Piece(nom, plis_plats if genre == 'plis' else jupe_f)
    haut = p.y[p.m].max()
    ceinture(p, haut, .032)
    p.ourlet(p.bord(lambda x, y, z: y < .80), .024)
    dos = p.P[..., 5] < -.1
    p.couture(np.where(dos & (haut - p.y > .0) & (haut - p.y < .20), p.x, 1), .0024, .20)
    c = couleur(p) if callable(couleur) else np.dstack([np.full(p.m.shape, couleur)] * 3)
    if genre == 'plis':
        a = (np.arctan2(p.x, p.z) / (2 * np.pi) * 36) % 1
        c = c * (.72 + .28 * np.clip(a * 1.3, 0, 1))[..., None]
    doublure(p, c, dessous)
    return p.fini(sortie, c, .03)


def robe(sortie, nom, couleur, genre='robe', dessous=.30):
    """Robe : couture à la taille, bretelles gansées, ourlet surpiqué."""
    p = Piece(nom, satin if genre == 'satin' else genre, .62)
    d = p.bord(lambda x, y, z: y > 1.3)
    p.calme(d, .04)
    p.cote(d, .008, tour(p), .0003)
    p.ourlet(p.bord(lambda x, y, z: y < .90), .022)
    p.couture(p.y - 1.15, .0024, .16)
    c = couleur(p) if callable(couleur) else np.dstack([np.full(p.m.shape, couleur)] * 3)
    doublure(p, c, dessous)
    return p.fini(sortie, c, .02)


def soiree(p):
    """Satin sombre semé de paillettes, plus serrées vers l'ourlet, et une ceinture dorée."""
    a = np.arctan2(p.x, p.z) * .17
    c = np.tile(tissus.C('241829'), (N, N, 1)) * (.95 + .5 * np.clip(p.P[..., 5], 0, 1) ** 3)[..., None]
    pas, g = .0085, np.random.default_rng(8)
    j = np.floor(p.y / pas).astype(int) % 256
    # Chaque rang est décalé au hasard, pour que rien ne s'aligne.
    a = a + g.random(256)[j] * pas * 7
    i = np.floor(a / pas).astype(int) % 256
    ox, oy, tir, eclat = (g.random((256, 256))[i, j] for _ in range(4))
    r = np.hypot(a / pas % 1 - .25 - .5 * ox, p.y / pas % 1 - .25 - .5 * oy) * pas
    dedans = tir < np.clip((1.12 - p.y) / .34, 0, 1) ** 1.5 * .85 + .04
    k = np.clip((.0026 - r) / .0010, 0, 1) * dedans
    c = c * (1 - k[..., None]) + tissus.C('e3bd63') * (.7 + .5 * eclat)[..., None] * k[..., None]
    b = np.clip((.013 - np.abs(p.y - 1.15)) / .001, 0, 1)
    p.h = p.h * (1 - b) + .0022 * b
    return c * (1 - b[..., None]) + tissus.C('d9ad4e') * b[..., None]


def motif(liste, i):
    """Le dessin du catalogue, redessiné sur le vêtement en grand."""
    f = liste[i][2]
    return lambda p: f(p.P, p.m, None)


def rayures(p):
    """Rayures au bord fondu sur deux millimètres."""
    t = np.abs(p.y / .055 % 1 - .5) * .055
    k = np.clip((t - .01375) / .002 + .5, 0, 1)[..., None]
    return tissus.C('f4f1ea') * (1 - k) + tissus.C('26406e') * k


# ('m', liste, rang) : motif posé par la fonction ; ('d', liste, rang) : dessin du catalogue.
LOTS = {
    '1': [
        (tee, 'h_haut_0', 'male_tshirt_white', .80), (tee, 'h_haut_1', 'male_tshirt_white', rayures),
        (tee, 'h_haut_2', 'male_tshirt_white', ('m', 'HAUTS_H', 2), 'v'), (tee, 'h_haut_3', 'male_tshirt_white', ('m', 'HAUTS_H', 3), 'v'),
        (debardeur, 'h_haut_4', 'male_tanktop_yellow', .80), (polo, 'h_haut_9', 'male_tshirt_white', .80),
        (bazin, 'h_haut_12', 'male_tshirt_white', ('d', 'HAUTS_H', 12)),
        (jean, 'h_bas_0', 'male_sportpants_grey', ('d', 'BAS_H', 0)), (pantalon, 'h_bas_1', 'male_sportpants_grey', .78, 'jean'),
        (jogging, 'h_bas_2', 'male_sweatpants_black', .78), (jogging, 'h_bas_3', 'male_sportpants_blueWhite', ('m', 'BAS_H', 3), False),
        (short, 'h_bas_4', 'male_shorts_black_cotton', .78), (short, 'h_bas_5', 'male_shorts_hive', .78, True),
        (pantalon, 'h_bas_6', 'male_sportpants_grey', .78), (jean, 'h_bas_7', 'male_sportpants_grey', ('d', 'BAS_H', 7)),
    ],
    '2': [
        (debardeur, 'f_haut_0', 'tanktop_yellow', .80), (tee, 'f_haut_1', 'tshirt_turquoise', .80), (tee, 'f_haut_2', 'tshirt_turquoise', rayures),
        (tee, 'f_haut_3', 'tshirt_turquoise', ('m', 'HAUTS_F', 3)), (robe, 'f_haut_4', 'dress_tennis_granit', .78), (brassiere, 'f_haut_6', 'sportswear_top', .80),
        (chemisier, 'f_haut_9', 'tshirt_turquoise', .80), (robe, 'f_haut_10', 'dress_tennis_granit', soiree, 'satin', .10),
        (robe, 'f_haut_11', 'dress_tennis_granit', ('m', 'HAUTS_F', 11), 'robe', .14),
        (jean, 'f_bas_0', 'sportwear_pants_granit', ('d', 'BAS_F', 0)), (pantalon, 'f_bas_1', 'sportwear_pants_granit', .78, bas_f),
        (jupe, 'f_bas_2', 'jupe', .78), (jupe, 'f_bas_3', 'jupe', ('m', 'BAS_F', 3), 'jupe', .16), (legging, 'f_bas_4', 'tights_gray', .74),
        (short, 'f_bas_5', 'shorts_turquoise', .78), (pantalon, 'f_bas_6', 'sportwear_pants_granit', .78, pince_f),
        (jean, 'f_bas_7', 'sportwear_pants_granit', ('d', 'BAS_F', 7)), (jupe, 'f_bas_8', 'jupe', .84, 'plis'),
    ],
}


def fait(a):
    f, *r = a
    r = [(motif(getattr(garderobe, x[1]), x[2]) if x[0] == 'm' else getattr(garderobe, x[1])[x[2]][2]) if isinstance(x, tuple) else x for x in r]
    return f(*r)


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    lots = sys.argv[2:] or list(LOTS)
    with ProcessPoolExecutor(3) as x:
        for r in x.map(fait, [a for l in lots for a in LOTS[l]]):
            print(r)
