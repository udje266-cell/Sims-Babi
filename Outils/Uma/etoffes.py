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
        m = jeu.morceau(('h/' if nom.startswith('male_') else 'f/') + nom)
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
        s.h = creux(s.P, genre) * force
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
BAS = lambda x, y, z: y < 1.12


def tour(p):
    return np.arctan2(p.x, p.z) * .17


def tee(sortie, nom, couleur, cou='cote', grain=.03, genre='chemise', force=.85):
    """Tee-shirt : col en bord-côte, manches et bas surpiqués, coutures d'épaule et d'emmanchure."""
    p = Piece(nom, genre, force)
    dc, dm, db = p.bord(COU), p.bord(MANCHE), p.bord(BAS)
    p.calme(np.minimum(dc, dm), .05)
    angle = np.arctan2(p.x, p.z + .02) * .075
    if cou == 'cote':
        p.cote(dc, .017, angle)
    elif cou == 'v':
        p.ourlet(dc, .010)
    p.ourlet(dm, .018)
    p.ourlet(db, .020)
    # L'emmanchure descend de l'épaule à l'aisselle.
    p.couture(np.where(p.y > 1.24, p.ax - .205 + .10 * np.clip(1.40 - p.y, -.1, .1), 1), .0022, .12)
    c = couleur(p) if callable(couleur) else couleur
    return p.fini(sortie, c, grain)


def debardeur(sortie, nom, couleur):
    """Débardeur : un biais fin autour du cou et des bras."""
    p = Piece(nom, 'chemise', .8)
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


TAILLE = lambda x, y, z: y > .85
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
    p = Piece(nom, 'jean')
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
    # Le fil ocre des piqûres.
    fil = np.clip(trait(cote - .006, .0011) + (d < .3) * trait(d - .040, .0011), 0, 1) * ((p.y * 260 + p.x * 180) % 1 < .65)
    c = c * (1 - .7 * fil[..., None]) + tissus.C('b9803c') * .7 * fil[..., None]
    # Moustaches claires à l'aine, usure sur les arêtes des plis.
    use = np.clip((p.h - flou(p.h, 9)) * 160, 0, .12)
    c = c + (tissus.C('9fb6d2') - c) * use[..., None]
    return p.fini(sortie, c, .05)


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
