"""Lot 3 de la garde-robe : sweats, blousons, vestes et costumes, chacun dans sa matière.

Les coupes viennent de tailleur.py, à lancer avant. Usage : UMA=<dossier d'UMA> python3 vestiaire.py <dossier de sortie>
Les pagnes sont des dessins à nous, inspirés de ce qui se tisse et se porte en Côte d'Ivoire :
bandes tissées baoulé (indigo et blanc, taches en réserve), bandes kita, toile peinte de Korhogo, pagne imprimé et bazin damassé.
"""
import sys

import numpy as np

import etoffes
import marques
import soin
from etoffes import BAS, COU, MANCHE, Piece, trait
from soin import N, bruit, nappe, sillons
from tissus import C, flou


def grain(graine, r=1.):
    g = flou(np.random.default_rng(graine).random((N, N)), r)
    return (g - g.mean()) / g.std()


def milieu(ou, le_long, *axes):
    """Centre du tissu, tranche par tranche, le long d'un membre : un tour mesuré depuis ce centre ne zigzague pas avec les plis."""
    a, b = le_long[ou].min(), le_long[ou].max()
    k = np.clip((le_long[ou] - a) / (b - a) * 40, 0, 39).astype(int)
    r = []
    for x in axes:
        haut, bas = np.full(40, -9.), np.full(40, 9.)
        np.maximum.at(haut, k, x[ou])
        np.minimum.at(bas, k, x[ou])
        c = np.where(haut > -9, (haut + bas) / 2, np.nan)
        c = np.interp(np.arange(40), np.nonzero(~np.isnan(c))[0], c[~np.isnan(c)])
        for _ in range(4):
            c = np.convolve(np.pad(c, 1, 'edge'), [.25, .5, .25], 'valid')
        r.append(np.interp((le_long - a) / (b - a) * 40 - .5, np.arange(40), c))
    return r


def droit_devant(p):
    """Tour du buste. Devant, on suit la largeur : les rayures tombent droit au lieu d'épouser chaque pli."""
    a, b = .17, .12
    t, s = p.ax / a, np.abs(p.z + .02) / b + 1e-6
    k = np.minimum(t / s, 1)
    face = p.ax * (1 - k ** 4) + a * k ** 5
    cote = a + b * (1 - np.minimum(s / (t + 1e-6), 1))
    u = np.where(t < s, face, cote)
    return np.sign(p.x) * np.where(p.z + .02 > 0, u, 2 * (a + b) - u)


def patron(p):
    """Place du point sur le tissu, en mètres : autour du corps et en hauteur ; sur la manche, autour du bras et le long."""
    manche = (p.ax > .195) & (p.y > 1.352 - .42 * (p.ax - .20))
    # Le long du bras au repos, puis autour de lui.
    le_long = (p.ax - .20) * .87 + (1.45 - p.y) * .47 + (-.02 - p.z) * .10
    travers = (p.y - 1.45) * .87 + (p.ax - .20) * .47
    cz, ct = milieu(manche & p.m & (le_long > .02), le_long, p.z, travers)
    u = np.where(manche, np.arctan2(p.z - cz, travers - ct) * .062, droit_devant(p))
    v = np.where(manche, le_long, p.y)
    return u, v, manche


# --- Plis -----------------------------------------------------------------

def tombe(p, u, v, manche, mou, graine):
    """Des plis rares et inégaux : au coude, à l'aisselle, à la taille. mou : 0 = drap raide, 1 = molleton."""
    # La force varie d'un endroit à l'autre : jamais deux plis pareils.
    va = np.clip(.55 + .9 * nappe(u / .07 + 3, v / .09, graine), 0, 1.3) * np.where(p.x > 0, 1, .8)
    dedans = .5 + .5 * np.cos(u / .062 - 1.2)
    coude = np.exp(-((v - .27 - .02 * (p.x > 0)) / (.045 + .02 * mou)) ** 2) * manche
    poignet = np.exp(-((v - .43) / .05) ** 2) * manche
    pas = .030 + .020 * mou
    h = (.0034 + .0022 * mou) * coude * va * (.35 + .65 * dedans) * sillons(v + .35 * u, u, pas, graine)
    h += .0040 * mou * poignet * va * sillons(v - .2 * u, u, pas * .9, graine + 3)
    ray = np.hypot(p.ax - .185, p.y - 1.40)
    h += (.0024 + .0014 * mou) * np.exp(-(ray / .11) ** 2) * np.clip((ray - .02) / .05, 0, 1) * va * sillons(np.arctan2(p.ax - .185, 1.40 - p.y) * .12, ray, .040, graine + 5)
    h += (.0014 + .0036 * mou) * (~manche) * np.exp(-((p.y - 1.10 + .03 * mou) / .07) ** 2) * va * sillons(p.y + .3 * u, u, .045 + .02 * mou, graine + 7)
    return h + (.0006 + .0016 * mou) * nappe(u / .10, v / .13, graine + 9)


# --- Matières : chacune rend la couleur et modifie le relief -----------------

def pose(c):
    c = np.asarray(C(c) if isinstance(c, str) else c, float)
    return np.tile(c, (N, N, 1)) if c.ndim == 1 else c


def laine(p, u, v, c, carreaux=None):
    """Drap de laine : sergé en biais, fibres chinées ; au besoin un prince-de-galles discret."""
    c = pose(c) * (1 + .020 * grain(1, .8) + .018 * grain(2, 2.5))[..., None]
    c = c * (1 + .030 * np.sin((u + v) * 2 * np.pi / .0045))[..., None]
    if carreaux is not None:
        a, b = np.abs(u / .05 % 1 - .5), np.abs(v / .05 % 1 - .5)
        k = .20 * ((a < .16) & (np.sin(u * 2 * np.pi / .0032) > 0)) + .20 * ((b < .16) & (np.sin(v * 2 * np.pi / .0032) > 0)) + .5 * np.maximum(trait(a - .33, .018), trait(b - .33, .018))
        c = c * (1 - k[..., None]) + C(carreaux) * k[..., None]
    return c


def lin(p, u, v, c):
    """Lin : gros fils irréguliers dans les deux sens, froissé léger."""
    f = bruit(v / .0022, 5) * nappe(u / .05, v / .0022, 6) + bruit(u / .0022, 7) * nappe(u / .0022, v / .05, 8)
    p.h += .00016 * f + .0011 * sillons(u + .4 * v, v, .022, 71) * np.clip(nappe(u / .05, v / .06, 72), 0, 1)
    return pose(c) * (1 + .085 * f)[..., None]


def velours(p, u, v, c):
    """Velours côtelé : des côtes d'un demi-centimètre."""
    k = np.sin(u * 2 * np.pi / .0058)
    p.h += .00065 * k
    return pose(c) * (.93 + .13 * k + .03 * grain(3, 2))[..., None]


def denim(p, u, v, c):
    f = np.sin((u * 1.2 + v) * 2 * np.pi / .0035)
    use = np.clip(flou(np.clip((p.h - flou(p.h, 9)) * 260, 0, 1), 2) + .25 * nappe(u / .08, v / .1, 4), 0, 1)
    c = pose(c) * (1 + .05 * f + .06 * grain(5, .8))[..., None]
    return c + (np.array(C('a9bfd8')) - c) * (.30 * use)[..., None]


def molleton(p, u, v, c):
    """Molleton chiné, mat et épais."""
    return pose(c) * (1 + .035 * grain(6, 1.1) + .030 * nappe(u / .004, v / .012, 12))[..., None]


def nylon(p, u, v, c):
    """Toile technique : lisse, un peu gonflée, de petites fronces."""
    p.h += .0012 * sillons(v + .2 * u, u, .020, 81) * np.clip(nappe(u / .05, v / .07, 82), 0, 1)
    return pose(c) * (1 + .010 * grain(7, 1))[..., None]


def bazin(p, u, v, c, clair=.16):
    """Bazin : damassé ton sur ton, qui prend la lumière."""
    a, b = u / .055, v / .055
    a = a + .5 * (np.floor(b) % 2)
    x, y = a % 1 - .5, b % 1 - .5
    r, t = np.hypot(x, y), np.arctan2(y, x)
    k = (r < .30 + .09 * np.cos(6 * t)) & ~(np.abs(r - .20) < .035) | (np.hypot(np.abs(x) - .5, np.abs(y) - .5) < .10)
    p.h += .00030 * k
    return pose(c) * (1 + clair * k + .015 * grain(8, 1))[..., None]


def baoule(p, u, v, c=None):
    """Pagne tissé baoulé : bandes étroites cousues, indigo et blanc, avec des taches floues en réserve."""
    large = .068
    i, x = np.floor(u / large), u / large % 1
    c = pose('1c2b52') * (1 + .10 * grain(9, 1.4))[..., None]
    blanc, clair = np.array(C('eee7d6')), np.array(C('6d86b8'))
    impair = i % 2 == 1
    # Une bande sur deux : chevrons fondus ; l'autre : fils blancs et petits blocs.
    y = v / .058 + .30 * i
    flou_ = .10 * nappe(u / .0016, v / .02, 21)
    d = np.abs((y + np.abs(x - .5) * 1.1 + flou_) % 1 - .5)
    k = np.clip((.17 - d) / .07, 0, 1) * np.clip((.40 - np.abs(x - .5)) / .04, 0, 1) * impair
    c = c * (1 - k[..., None]) + blanc * k[..., None]
    for a, l in ((.12, .022), (.22, .012), (.78, .012), (.88, .022)):
        t = np.clip((l - np.abs(x - a)) / .012 + .5, 0, 1) * (~impair)
        c = c * (1 - t[..., None]) + (blanc if l > .02 else clair) * t[..., None]
    b = (~impair) & (np.abs(x - .5) < .17) & ((v / .10 + .5 * (i % 4 > 1)) % 1 < .16)
    c[b] = blanc
    b2 = (~impair) & (np.abs(x - .5) < .17) & (np.abs((v / .10 + .5 * (i % 4 > 1)) % 1 - .08) < .025)
    c[b2] = C('c23b2e')
    return tisse(p, u, v, c, x, large)


def kita(p, u, v, palette=('d99a1c', '14613f', 'a3222b', '17223f')):
    """Bandes kita : blocs de trame en damier d'une bande à l'autre, sur un fond d'or."""
    large = .080
    i, x = np.floor(u / large), u / large % 1
    or_, vert, rouge, nuit = (np.array(C(q)) for q in palette)
    c = np.tile(or_, (N, N, 1))
    y = v / .085 + .5 * (i % 2)
    j, f = np.floor(y), y % 1
    bloc = f < .5
    # Fils de chaîne : filets verts et rouges sur toute la bande.
    for a, l, q in ((.10, .030, vert), (.18, .012, nuit), (.82, .012, nuit), (.90, .030, vert), (.5, .025, rouge)):
        c[(np.abs(x - a) < l) & ~bloc] = q
    # Blocs de trame : liserés, puis un motif en escalier.
    g = f / .5
    c[bloc] = nuit
    c[bloc & ((g < .10) | (g > .90))] = rouge
    c[bloc & ((np.abs(g - .16) < .035) | (np.abs(g - .84) < .035))] = or_
    e = np.floor(np.abs(x - .5) * 10) / 10 + np.floor(np.abs(g - .5) * 6) / 6 * .62
    c[bloc & (np.abs(g - .5) < .30) & (e < .34)] = or_
    c[bloc & (np.abs(g - .5) < .30) & (e < .20)] = np.where(((i + j) % 2)[..., None] > .5, vert, rouge)[bloc & (np.abs(g - .5) < .30) & (e < .20)]
    return tisse(p, u, v, c, x, large)


def tisse(p, u, v, c, x, large):
    """Le grain commun aux bandes tissées : grosse trame, et la couture entre deux bandes."""
    t = np.sin(v * 2 * np.pi / .0034)
    b = np.minimum(x, 1 - x) * large
    p.h += .00026 * t - .0007 * trait(b, .0016)
    return c * (1 + .06 * t + .03 * grain(10, 1.2))[..., None] * (1 - .32 * trait(b, .0014))[..., None]


def korhogo(p, u, v):
    """Toile peinte à la façon de Korhogo : coton écru en bandes, animaux et signes au trait brun noir. Dessins à nous."""
    c = pose('e6d9bb') * (1 + .06 * grain(11, 1.5))[..., None]
    large, haut = .15, .17
    i, j = np.floor(u / large + .5), np.floor(v / haut)
    x, y = (u / large + .5) % 1 - .5, v / haut % 1 - .5
    x = x + .012 * nappe(u / .01, v / .01, 31)
    y = y + .012 * nappe(u / .01, v / .01, 32)
    encre = np.zeros((N, N), bool)
    # Frises en dents de scie entre les rangs.
    z = np.abs(y) - .43
    encre |= (np.abs(z) < .035) & (np.abs((x * 8) % 1 - .5) * .07 > np.abs(z - .035) * .9)
    encre |= np.abs(np.abs(y) - .385) < .008
    k = (i + 2 * j) % 3
    X = x * np.where(j % 2 == 0, 1, -1)
    # Tortue : carapace quadrillée, quatre pattes, tête.
    r = np.hypot(x / .20, y / .23)
    a = (np.abs(r - 1) < .10) | ((r < .9) & ((np.abs((x + y) % .11 - .055) < .010) | (np.abs((x - y) % .11 - .055) < .010)))
    a |= (np.hypot(np.abs(x) - .20, np.abs(y) - .19) < .045) | (np.hypot(x, y - .28) < .052)
    # Calao : corps rond, long bec courbe, queue.
    b = np.hypot(X / .13, (y + .04) / .17) < 1
    b |= np.hypot(X - .09, y - .17) < .065
    b |= (np.abs(np.hypot(X - .14, y + .02) - .20) < .024) & (X > .10) & (y > .0)
    b |= (np.abs(X + .17 + .3 * (y + .10)) < .035) & (np.abs(y + .16) < .12)
    b |= (np.abs(np.abs(X) - .05) < .012) & (np.abs(y + .26) < .08)
    b &= ~((np.hypot(X, y + .04) < .10) & (np.abs((y * 60 / 6) % 1 - .5) < .17)) & ~(np.hypot(X - .10, y - .18) < .016)
    # Poisson.
    d = (np.abs(y) < .13 * np.cos(np.clip(X / .26, -1, 1) * np.pi / 2)) | ((X < -.20) & (X > -.33) & (np.abs(y) < (-X - .19) * .95))
    d &= ~((np.abs((X * 14) % 1 - .5) < .14) & (np.abs(y) < .085) & (np.abs(X) < .15)) & ~(np.hypot(X - .19, y - .02) < .018)
    encre |= np.where(k == 0, a, np.where(k == 1, b, d))
    t = np.clip(flou(encre.astype(float), .9), 0, 1) * (.86 + .10 * nappe(u / .012, v / .012, 33))
    c = c * (1 - t[..., None]) + np.array(C('2e1d14')) * t[..., None]
    return tisse(p, u, v, c, (u / large) % 1, large)


def soleils(p, u, v, fond='0f4c5c', un='f2a51f', deux='d8432b', trois='f7efdd', decale=(0, 0)):
    """Pagne imprimé : de grands soleils rayonnants, entourés de points."""
    pas = .17
    a, b = u / pas + decale[0], v / pas + decale[1]
    a = a + .5 * (np.floor(b) % 2)
    x, y = a % 1 - .5, b % 1 - .5
    r, t = np.hypot(x, y), np.arctan2(y, x)
    c = pose(fond).copy()
    ligne = np.abs((np.hypot(np.abs(x) - .5, np.abs(y) - .5) * 14) % 1 - .5) < .16
    c[ligne & (r > .40)] = np.array(C(fond)) * 1.45
    k = np.cos(18 * t)
    c[(r < .40) & (k > -.55 + (r - .20) * 4.5)] = C(un)
    c[r < .225] = C(trois)
    c[(r < .20)] = C(deux)
    c[(r < .20) & (np.abs(r - .14) < .012)] = C(trois)
    c[r < .085] = C(un)
    c[r < .04] = C(fond)
    d = np.hypot(r - .435, (t / (2 * np.pi) * 26 % 1 - .5) * .10)
    c[d < .017] = C(trois)
    return imprime(u, v, c)


def feuillage(p, u, v, fond='f4ead0', un='1d6b4f', deux='c8372d', trois='17233f'):
    """Pagne imprimé : des palmes couchées en tous sens et de petites graines."""
    c = pose(fond).copy()
    g = np.random.default_rng(41).random((64, 64, 3))
    for passe, teinte in enumerate((un, deux, trois)):
        pas = .105
        a, b = u / pas + passe * .37, v / pas + passe * .61
        for di in (0, 1):
            for dj in (0, 1):
                i, j = np.floor(a - .5).astype(int) + di, np.floor(b - .5).astype(int) + dj
                q = g[i % 64, (j + 7 * passe) % 64]
                x, y = a - i - .5 + .3 * (q[..., 0] - .5), b - j - .5 + .3 * (q[..., 1] - .5)
                w = q[..., 2] * 2 * np.pi
                X, Y = x * np.cos(w) + y * np.sin(w), -x * np.sin(w) + y * np.cos(w)
                Y = Y - .5 * X * X
                l = .17 * np.sqrt(np.clip(1 - (X / .46) ** 2, 0, 1))
                k = (np.abs(Y) < l) & ((np.abs(((np.abs(Y) * .9 - X) * 11) % 1 - .5) > .13) | (np.abs(Y) < .018)) & ~(np.abs(Y) < .008)
                c[k] = C(teinte)
    return imprime(u, v, c)


def imprime(u, v, c):
    """Coton ciré : une toile fine sous l'encre."""
    return c * (1 + .025 * np.sin(u * 2 * np.pi / .003) * np.sin(v * 2 * np.pi / .003) + .015 * grain(13, 1.5))[..., None]


# --- Vestes ----------------------------------------------------------------

def zone(p, sexe):
    """Le revers sur la planche : vrai dessus, et place en travers (0 à la pliure, 1 au bord)."""
    from tailleur import PLACE
    x0, y0, x1, y1 = PLACE[sexe]
    i, j = np.meshgrid((np.arange(N) + .5) / N, 1 - (np.arange(N) + .5) / N)
    k = (i > x0 - .012) & (i < x1 + .012) & (j > y0 - .010) & (j < y1 + .010)
    return k, np.clip((j - y0 - .005) / (y1 - y0 - .010), 0, 1), np.clip((i - x0) / (x1 - x0), 0, 1)


def veste(sortie, sexe, coupe, matiere, args=(), revers=None, mou=.12, boutons='2a211c', doubles=False, poches='rabat', biais=None, broderie=None):
    """Veste ou blazer : pinces, poches, boutons, revers surpiqués. Un gris (nombre) laisse la couleur au joueur."""
    p = Piece('soin:%s/veste_%s' % (sexe, coupe), lambda P: 0 * P[..., 0])
    u, v, manche = patron(p)
    r, travers, le_long = zone(p, sexe)
    r &= coupe not in ('mao', 'ouverte')
    p.h = tombe(p, u, v, manche, mou, int(len(sortie) * 7 + mou * 100)) * ~r
    c = matiere(p, u, v, *args)
    if revers is not None:
        c = np.where(r[..., None], pose(revers), c)
    homme = sexe == 'h'
    d = p.devant & ~manche & ~r
    bas = p.y[p.m & ~manche].min()
    db = p.bord(lambda x, y, z: y < (1.10 if homme else 1.24) and abs(x) < .1)
    dm = p.bord(MANCHE)
    p.calme(np.where(r, 1, np.minimum(db, dm)), .06)
    p.ourlet(np.where(r | manche, 1, db), .012 if coupe != 'jean' else .040)
    p.ourlet(np.where(r, 1, dm), .008 if coupe != 'jean' else .038)
    ep = .205 if homme else .175
    p.couture(np.where(~r & (p.y > (1.24 if homme else 1.33)), p.ax - ep + .10 * np.clip(1.40 - p.y, -.1, .1), 1), .0024, .16)
    # Dos fendu au milieu, et petits côtés.
    dos = p.P[..., 5] < -.2
    p.couture(np.where(dos & ~manche & ~r, p.x, 1), .0018, .12)
    p.couture(np.where(~manche & ~r & (p.y < 1.36), np.abs(p.ax - (.128 if homme else .105)), 1) + (p.P[..., 5] > .1) * (p.y > 1.28), .0018, .10)
    # Bord de fermeture sous les revers, puis boutons.
    from tailleur import COUPES
    q = COUPES[sexe][coupe]
    ferme = q['bouton']
    if coupe in ('blazer', 'croise', 'chale'):
        x = .058 if coupe == 'croise' else .014
        p.couture(np.where(d & (p.y < ferme + .004), p.x - (x if homme else -x), 1), .0022, .34)
        rangs = [(k * .055, ferme - .012 - .085 * j) for j in range(3 if homme else 2) for k in (-1, 1)] if coupe == 'croise' else [(0, ferme - .012 - .095 * j) for j in range(1 if coupe == 'chale' or not homme else 2)]
        for a, b in rangs:
            f = np.where(d, np.hypot(p.x - a, p.y - b), 1)
            p.bouton(f, .0092)
            c[f < .0092] = C(boutons)
    if coupe == 'mao':
        p.couture(np.where(d, p.x + .012, 1), .0022, .26)
        haut = p.y[p.m & p.devant & (p.ax < .02)].max()
        for j in range(5):
            f = np.where(d, np.hypot(p.x, p.y - (haut - .055 - .088 * j)), 1)
            p.bouton(f, .0072)
            c[f < .0072] = C(boutons)
    y0 = 1.055 if homme else 1.20
    if poches == 'rabat':
        for s in (-1, 1):
            a = p.x * s - (.125 if homme else .105)
            b = p.y - y0 + .10 * a
            p.poche(np.where(d, np.maximum(np.abs(a) - .056 * (1 if homme else .8), np.abs(b) - .020), 1))
        z = np.where(d, np.maximum(np.abs(-p.x - (.115 if homme else .100)) - .036, np.abs(p.y - (1.44 if homme else 1.49) - .16 * (-p.x - .11)) - .0085), 1)
        p.poche(z)
    if poches == 'plaquees':
        for s in (-1, 1):
            a, b = p.x * s - (.120 if homme else .105), p.y - y0
            p.poche(np.where(d, np.maximum(np.abs(a) - .060 * (1 if homme else .8), np.abs(b + .01) - .062), 1))
            if doubles:
                p.poche(np.where(d, np.maximum(np.abs(a + .005) - .050 * (1 if homme else .8), np.abs(p.y - (1.36 if homme else 1.42)) - .052), 1))
                p.poche(np.where(d, np.maximum(np.abs(a + .005) - .052 * (1 if homme else .8), np.abs(p.y - (1.40 if homme else 1.46) + .12 * np.abs(a + .005)) - .014), 1))
    if coupe == 'jean':
        # Découpes en V, empiècement d'épaule, double piqûre ocre, boutons de métal.
        fils = np.full((N, N), 1.)
        for s in (-1, 1):
            fils = np.minimum(fils, np.where(d & (p.y < (1.39 if homme else 1.44)), np.abs(p.x * s - .075 - .10 * (p.y - bas) / .4), 1))
        fils = np.minimum(fils, np.where(~manche & ~r, np.abs(p.y - (1.415 if homme else 1.47)), 1))
        p.couture(fils, .0024, .22)
        o = np.clip(trait(fils - .005, .0011) + trait(fils - .010, .0011) + trait(np.where(r, 1, np.minimum(db, np.where(manche, dm, 1))) - .036, .0012), 0, 1) * ((v * 260 + u * 180) % 1 < .65)
        c = c * (1 - .75 * o[..., None]) + C('c08a45') * .75 * o[..., None]
    if biais is not None:
        # Bordure rapportée au bas des manches et de la veste : le tissu tissé souligne une étoffe unie.
        k = ~r & (np.where(manche, dm, 1) < .060)
        k |= r & (coupe == 'chale')
        z = biais(p, u, v)
        c = np.where(k[..., None], z, c)
        p.couture(np.where(~r & manche, dm - .060, 1), .0022, .25)
    if broderie is not None:
        # Broderie au fil autour de la patte et du cou, comme sur les tenues de fête.
        e = np.where(p.devant & ~manche & (p.y > 1.12), p.ax - .024 - .010 * np.sin(p.y * 150), 1)
        g = np.where(p.devant & ~manche & (p.y > 1.12), np.hypot(p.ax - .052, (p.y % .044) - .022) - .010, 1)
        k = np.clip((.0026 - np.abs(e)) / .001, 0, 1) + np.clip((.0022 - np.abs(g)) / .001, 0, 1)
        k = np.maximum(k, np.where(manche, np.clip((.0026 - np.abs(dm - .030 - .008 * np.sin(u * 200))) / .001, 0, 1), 0))
        k = np.clip(k, 0, 1)
        p.h += .0010 * k
        c = c * (1 - k[..., None]) + C(broderie) * k[..., None]
    if r.any():
        # L'ombre du revers sur la veste : c'est elle qui le détache.
        B = p.P[r & p.m & (travers > .93) & (travers < .985)][::7, :3]
        k = p.m & ~r & (p.y > 1.05)
        e = np.full((N, N), 9.)
        e[k] = etoffes.distance(p.P, k, [np.concatenate([B, B * [-1, 1, 1]])])[k]
        p.v *= 1 - .34 * np.clip(1 - e / .012, 0, 1) * (p.P[..., 5] > -.3)
    # Le revers : surpiqûre près du bord, un peu d'ombre à la pliure ; il ne plisse pas.
    p.h = np.where(r, .0006 * np.sin(np.pi * travers), p.h)
    p.v = np.where(r, 1 - .22 * trait(travers - .88, .035) + .10 * np.clip((travers - .93) / .05, 0, 1) - .20 * np.clip((.12 - travers) / .12, 0, 1), p.v)
    if r.any() and p.nom.endswith(('blazer', 'croise')) and revers is None:
        # Boutonnière.
        p.v = np.where(r & (np.abs(travers - .66) < .11) & (np.abs(le_long - .335) < .004), .5, p.v)
    return p.fini(sortie, c, .012)


def blouson(sortie, sexe, matiere, args=(), mou=.45, cotes=None, col=None, fermeture='b9bcc2', manches=None, capuche=False, poche='zip', cordons=None, dessin=None):
    """Sweat, bomber ou veste zippée sur les coupes du jeu : bords-côtes, fermeture ou poche kangourou."""
    nom = {('h', 0): 'male_jacket_hive', ('f', 0): 'jacket_hive.001', ('h', 1): 'male_hoodie_blue', ('h', 2): 'male_hoodie_grey', ('f', 1): 'Hoodie_turquoise', ('f', 3): 'soin:f/veste_sweat'}[sexe, capuche]
    p = Piece(nom, lambda P: 0 * P[..., 0])
    u, v, manche = patron(p)
    p.h = tombe(p, u, v, manche, mou, len(sortie) * 11 + 5)
    c = np.array(matiere(p, u, v, *args))
    if manches is not None:
        autre = manches[0](p, u, v, *manches[1:])
        c = np.where(manche[..., None], autre, c)
    homme = sexe == 'h'
    bas = p.y[p.m & ~manche].min()
    db = np.where(manche, 1, p.y - bas)
    dm = p.bord(MANCHE)
    haut = p.y[p.m].max()
    cou = p.y - (haut - .062) if not capuche else np.full((N, N), -1.)
    p.calme(np.minimum(db, dm), .05)
    if cotes is not None:
        k = (db < .058) | (dm < .050) | (cou > 0)
        c = np.where(k[..., None], pose(cotes), c)
    p.cote(db, .058, u * 1.2, .0020)
    p.cote(dm, .050, u * .9, .0018)
    if capuche == 3:
        import tailleur
        plan, _ = tailleur.encolure('f')
        cou = p.y - np.polyval(plan, p.z) + .016
    if capuche in (False, 3):
        p.cote(np.where(cou > 0, .001, .1), .05, np.arctan2(p.x, p.z + .03) * .08, .0014)
    ep = .205 if homme else .175
    p.couture(np.where(p.y > (1.24 if homme else 1.33), p.ax - ep + .10 * np.clip(1.40 - p.y, -.1, .1), 1), .0024, .16)
    d = p.devant & ~manche & (p.y < 1.72)
    tete = (p.y > 1.60) if capuche else np.zeros((N, N), bool)
    if poche == 'zip':
        f = np.where(d & ~tete, p.ax, 1)
        dents = np.sin(p.y * 2 * np.pi / .0052)
        k = f < .0052
        c[k] = (np.array(C(fermeture)) * (.82 + .22 * dents)[..., None])[k]
        p.h += .0010 * k * (.6 + .4 * dents)
        p.couture(f - .009, .0024, .26)
        for s in (-1, 1):
            a = p.x * s - (.125 if homme else .105) - .30 * (p.y - (1.10 if homme else 1.25))
            z = np.where(d & (np.abs(p.y - (1.10 if homme else 1.25)) < .062), np.abs(a), 1)
            p.couture(z, .0034, .42)
            p.couture(z - .008, .0014, .12)
    if poche == 'kangourou':
        y1 = 1.10 if homme else 1.22
        a = p.ax - .128 + .42 * np.clip(p.y - y1 + .02, 0, 1)
        p.poche(np.where(d, np.maximum(a, np.abs(p.y - y1) - .078), 1))
    if capuche and cordons:
        for s in (-1, 1):
            e = np.where(d & (p.y > 1.42) & (p.y < 1.625), np.abs(p.x - s * (.040 + .012 * np.sin(p.y * 26 + s))), 1)
            k = np.clip((.0042 - e) / .001, 0, 1)
            p.h += .0026 * k
            c = c * (1 - k[..., None]) + C(cordons) * k[..., None]
            p.v *= 1 - .22 * trait(e - .0056, .002)
            bout = np.where(d, np.hypot((p.x - s * (.040 + .012 * np.sin(1.42 * 26 + s))) / .8, p.y - 1.415), 1) < .008
            c[bout] = np.array(C(cordons)) * .75
    if dessin is not None:
        c = dessin(p, u, v, manche, c)
    if nom == 'Hoodie_turquoise':
        # Le débardeur dessous tient sur un coin uni de la planche.
        c[:14, :14], p.m[:14, :14], p.h[:14, :14], p.v[:14, :14] = .93, True, 0, 1
    return p.fini(sortie, c, .012)


def bande(etoffe, y, l):
    """Une bande de pagne en travers de la poitrine et des manches."""
    def f(p, u, v, manche, c):
        k = np.where(manche, np.abs(v - .16) < l, np.abs(p.y - y) < l)
        z = etoffe(p, u, v)
        p.couture(np.where(manche, np.abs(v - .16), np.abs(p.y - y)) - l, .0024, .22)
        return np.where(k[..., None], z, c)
    return f


def cime(p, u, v, manche, c):
    """La ligne des tours du Plateau et ses reflets, imprimés sur la poitrine."""
    d = p.devant & ~manche & (np.abs(p.x) < .12)
    i = np.floor((p.x + .12) / .016)
    h = np.array([.030, .052, .040, .075, .062, .095, .050, .108, .080, .058, .090, .044, .066, .034, .050, .028])[np.clip(i, 0, 15).astype(int)]
    y, f = p.y - 1.38, (p.x + .12) / .016 % 1
    tour = d & (y > 0) & (y < h) & (f > .10)
    vitres = tour & ((y / .0095 % 1) < .45) & ((f * 3 % 1) < .55)
    eau = d & (y < -.006) & (y > -.045) & (np.abs((y / .0085) % 1 - .5) < .22) & (np.abs(p.x) < .115 + 1.2 * y + .012 * np.sin(y * 900))
    c = c.copy()
    c[tour] = C('f28c28')
    c[vitres] = C('fbe3b0')
    c[eau] = C('2fa7a0')
    return c


def appose(p, c, logo, x, y, large, couleur=None, relief=0., cache=None):
    """Imprime ou brode un logo sur le devant, lisible par celui qui regarde. x, y : son centre ; large : sa largeur en mètres."""
    A = marques.image(logo)
    H, W = A.shape[:2]
    a, b = (x - p.x) / large + .5, (y - p.y) / large * W / H + .5
    ok = p.devant & (p.ax < .19) & (a > .005) & (a < .995) & (b > .005) & (b < .995)
    if cache is not None:
        ok &= cache
    q = A[(np.clip(b, 0, .9999) * H).astype(int), (np.clip(a, 0, .9999) * W).astype(int)]
    k = q[..., 3] * ok
    teinte = q[..., :3] if couleur is None else np.array(C(couleur))
    p.h += relief * k
    return c * (1 - k[..., None]) + teinte * k[..., None]


def tee_marque(sortie, sexe, fond, logos, etoffe=None):
    """Tee-shirt de marque : mêmes finitions que les autres, plus le logo."""
    def peint(p):
        u, v, manche = patron(p)
        c = pose(np.full(3, fond) if not isinstance(fond, str) else fond) if etoffe is None else globals()[etoffe[0]](p, u, v, *etoffe[1:])
        for l in logos:
            c = appose(p, c, *l)
        return c
    return etoffes.tee(sortie, 'male_tshirt_white' if sexe == 'h' else 'tshirt_turquoise', peint)


def langouste(sortie):
    """Polo à la langouste brodée sur le cœur."""
    vrai = Piece.fini

    def fini(p, sortie, couleur, *r):
        return vrai(p, sortie, appose(p, pose(np.full(3, couleur)), 'langouste', -.085, 1.45, .046, relief=.0012), *r)
    Piece.fini = fini
    try:
        return etoffes.polo(sortie, 'male_tshirt_white', .80)
    finally:
        Piece.fini = vrai


def bas_marque(sortie, nom, fond, logo, bandes=None):
    """Jogging ou legging de marque : le nom le long de la cuisse, deux vagues sur le côté."""
    vrai = Piece.fini

    def fini(p, sortie, couleur, *r):
        c = pose(fond) * (1 + .03 * grain(6, 1.1))[..., None]
        cote = np.abs(p.P[..., 3]) > .45
        if bandes:
            cx, cz = milieu(p.m, p.y, p.ax, p.z)
            tour_ = np.arctan2(p.z - cz, p.ax - cx) * .085
            for s in (-1, 1):
                e = np.where(cote, np.abs(tour_ + s * .011), 1)
                k = np.clip((.0055 - e) / .001, 0, 1)
                c = c * (1 - k[..., None]) + np.array(C(bandes)) * k[..., None]
        A = marques.image(logo)
        H, W = A.shape[:2]
        # Sur la cuisse gauche, couché le long de la jambe.
        a, b = (.86 - p.y) / .16 + .5, (-p.x - .150) / (.16 * H / W) + .5
        ok = p.devant & (p.x < 0) & (a > .005) & (a < .995) & (b > .005) & (b < .995)
        q = A[(np.clip(b, 0, .9999) * H).astype(int), (np.clip(a, 0, .9999) * W).astype(int)]
        k = (q[..., 3] * ok)[..., None]
        return vrai(p, sortie, c * (1 - k) + (np.array(C('f4f1ea')) if logo == 'niake' else q[..., :3]) * k, *r)
    Piece.fini = fini
    try:
        return etoffes.legging(sortie, nom, .7) if nom.startswith('tights') else etoffes.jogging(sortie, nom, .7)
    finally:
        Piece.fini = vrai


def monogramme(p, u, v, fond='5b4032', encre='c9a56a'):
    """Toile enduite Louis Vitesse : roues ailées et losanges, en quinconce."""
    c = pose(fond) * (1 + .03 * np.sin((u + v) * 2 * np.pi / .003))[..., None]
    pas = .046
    a, b = u / pas, v / pas
    i, j = np.floor(a), np.floor(b)
    x, y = a - i - .5, b - j - .5
    r, t = np.hypot(x, y), np.arctan2(y, x)
    roue = (np.abs(r - .20) < .035) | ((r < .20) & (np.cos(5 * t) > .86)) | (r < .05)
    aile = (np.abs(y - .02) < .11) & (np.abs(x) > .24) & (np.abs(x) < .46 - np.abs(y - .02)) & (np.abs((y * 16) % 1 - .5) > .18)
    los = (np.abs(np.abs(x) + np.abs(y) - .24) < .035) | (np.abs(x) + np.abs(y) < .09)
    k = np.where((i + j) % 2 == 0, roue | aile, los)
    k = flou(k.astype(float), .7)[..., None]
    return c * (1 - k) + np.array(C(encre)) * k


def goudji(p, u, v, fond='d8c4a0', encre='7b5a3a'):
    """Toile Goudji : des hexagones entrelacés."""
    c = pose(fond) * (1 + .05 * np.sin(u * 2 * np.pi / .003) * np.sin(v * 2 * np.pi / .003))[..., None]
    a, b = u / .040, v / .0346
    d = np.full((N, N), 9.)
    for q in (0, .5):
        x, y = (a + q) % 1 - .5, (b / 2 + q) % 1 - .5
        X, Y = np.abs(x) * .040, np.abs(y) * .0692
        d = np.minimum(d, np.maximum(X, X * .5 + Y * .866))
    k = (np.abs(d - .0165) < .0011) | (np.abs(d - .0095) < .0011) | (d < .0028)
    k = flou(k.astype(float), .7)[..., None]
    return c * (1 - k) + np.array(C(encre)) * k


def logos(*L):
    """Les logos d'un blouson, posés après tout le reste."""
    def f(p, u, v, manche, c):
        for l in L:
            c = appose(p, c, *l)
        return c
    return f


def survetement(vague):
    """Deux vagues le long des manches et le nom sur le cœur : la signature Adidou."""
    def f(p, u, v, manche, c):
        for s in (-1, 1):
            e = np.where(manche, np.abs(u + s * .011), 1)
            k = np.clip((.0052 - e) / .001, 0, 1)
            c = c * (1 - k[..., None]) + np.array(C(vague)) * k[..., None]
        return appose(p, c, 'adidou', -.090, 1.455, .085, vague)
    return f


def cravate(sortie, forme, dessin):
    """Cravate en soie : rayures ou petits motifs."""
    p = Piece('soin:h/' + forme, lambda P: 0 * P[..., 0])
    p.m[:] = True
    i, j = np.meshgrid(np.linspace(0, 1, N), np.linspace(0, 1, N))
    p.h[:] = 0
    fond, un, deux = (np.array(C(x)) for x in dessin[1:])
    c = np.tile(fond, (N, N, 1))
    if dessin[0] == 'club':
        t = (i * .5 + j * 3.2) * 4 % 1
        c[np.abs(t - .5) < .13] = un
        c[np.abs(t - .5) < .035] = deux
    elif dessin[0] == 'pois':
        a, b = i * 5, j * 26
        a = a + .5 * (np.floor(b) % 2)
        c[np.hypot(a % 1 - .5, (b % 1 - .5) * .8) < .17] = un
    elif dessin[0] == 'tisse':
        b = j * 13 % 1
        c[b < .5] = un
        c[(np.abs(b - .25) < .09) & (np.abs((i * 6) % 1 - .5) < .3)] = deux
        c[np.abs(b - .5) < .03] = deux
    p.P[..., :3] = np.dstack([i * .08, -j * .4, 0 * i])
    return p.fini(sortie, c, .01)


NEUTRE = .80
LOT = [
    # Hommes : pièces déjà au catalogue.
    (blouson, 'h_haut_5', 'h', 'molleton', (np.full(3, NEUTRE),), dict(mou=.8, capuche=1, poche='kangourou', cordons='f4f1ea')),
    (blouson, 'h_haut_6', 'h', 'molleton', (np.full(3, NEUTRE),), dict(mou=.7, capuche=2, poche='zip', cordons='e8e4da', fermeture='5a5a5e')),
    (blouson, 'h_haut_7', 'h', 'nylon', (np.full(3, NEUTRE),), dict(mou=.5, fermeture='5a5a5e')),
    # Hommes : étoffes des vestes retaillées.
    (veste, 'h_v_nuit', 'h', 'croise', 'laine', ('1d2740',), dict(boutons='11151f')),
    (veste, 'h_v_sable', 'h', 'blazer', 'lin', ('c9b28a',), dict(mou=.3, poches='plaquees', boutons='6b4a2e')),
    (veste, 'h_v_galles', 'h', 'blazer', 'laine', ('6f737a', '2b2f38'), dict(boutons='1c1e22')),
    (veste, 'h_v_velours', 'h', 'blazer', 'velours', (np.full(3, NEUTRE),), dict(mou=.25, poches='plaquees', boutons='4a3324')),
    (veste, 'h_v_smoking', 'h', 'chale', 'laine', ('16161a',), dict(revers='24242a', boutons='0c0c0e')),
    (veste, 'h_v_kita', 'h', 'chale', 'laine', ('1a1c22',), dict(biais='kita', boutons='c79a3a')),
    (veste, 'h_v_baoule', 'h', 'blazer', 'baoule', (), dict(mou=.2, poches='plaquees', boutons='d9cfb8')),
    (veste, 'h_v_mao', 'h', 'mao', 'bazin', (np.full(3, .76),), dict(mou=.2, poches=None, boutons='c79a3a')),
    (veste, 'h_v_maobrode', 'h', 'mao', 'bazin', ('6d1f33',), dict(mou=.2, poches=None, boutons='e2bd62', broderie='e2bd62')),
    (veste, 'h_v_soleils', 'h', 'ouverte', 'soleils', (), dict(mou=.35, poches='plaquees')),
    (veste, 'h_v_korhogo', 'h', 'ouverte', 'korhogo', (), dict(mou=.3, poches='plaquees')),
    (veste, 'h_v_jean', 'h', 'jean', 'denim', ('3c5a86',), dict(mou=.35, poches='plaquees', doubles=True)),
    (blouson, 'h_v_bomber', 'h', 'nylon', ('2f3b2d',), dict(mou=.6, cotes='20281f', manches=('kita',), fermeture='d9b45a')),
    (blouson, 'h_v_plateau', 'h', 'molleton', ('20242c',), dict(mou=.8, capuche=1, poche='kangourou', cordons='f28c28', dessin='cime')),
    (blouson, 'h_v_bande', 'h', 'molleton', ('d8d2c4',), dict(mou=.8, capuche=2, poche='kangourou', cordons='1c2b52', dessin=('bande', 'baoule', 1.41, .040))),
    (cravate, 'h_cravate_club', 'cravate', ('club', '5a1724', 'c9a24b', 'efe6cf')),
    (cravate, 'h_cravate_pois', 'cravate', ('pois', '1f3a5f', 'e8e2d0', 'e8e2d0')),
    (cravate, 'h_cravate_tissee', 'cravate', ('tisse', 'd08f1d', '14613f', '8f1f28')),
    (cravate, 'h_papillon', 'papillon', ('uni', '18181c', '18181c', '18181c')),
    # Femmes.
    (blouson, 'f_haut_7', 'f', 'molleton', (np.full(3, NEUTRE),), dict(mou=.8, capuche=1, poche='kangourou')),
    (blouson, 'f_haut_8', 'f', 'nylon', (np.full(3, NEUTRE),), dict(mou=.5, fermeture='5a5a5e')),
    (veste, 'f_v_ivoire', 'f', 'blazer', 'laine', ('e4dccb',), dict(boutons='b08a4a')),
    (veste, 'f_v_laine', 'f', 'croise', 'laine', (np.full(3, NEUTRE),), dict(boutons='c79a3a')),
    (veste, 'f_v_feuillage', 'f', 'blazer', 'feuillage', (), dict(mou=.2, boutons='17233f')),
    (veste, 'f_v_baoule', 'f', 'croise', 'baoule', (), dict(mou=.15, boutons='eee7d6')),
    (veste, 'f_v_smoking', 'f', 'chale', 'laine', ('16161a',), dict(revers='26262c', boutons='0c0c0e')),
    (veste, 'f_v_mao', 'f', 'mao', 'bazin', ('0f6a68',), dict(mou=.2, poches=None, boutons='e2bd62', broderie='e9cf86')),
    (veste, 'f_v_jean', 'f', 'jean', 'denim', ('6f90ba',), dict(mou=.35, poches='plaquees', doubles=True)),
    (veste, 'f_v_soleils', 'f', 'ouverte', 'soleils', ('7a1f3d', 'f2b01e', '1d7a78', 'fbf1dc', (.27, .40)), dict(mou=.35, poches=None)),
    (blouson, 'f_v_bomber', 'f', 'nylon', ('b7566b',), dict(mou=.6, cotes='7f3547', manches=('feuillage', 'f7e3dd', 'b7566b', '7f3547', '2b2f4a'), fermeture='d9b45a')),
    (blouson, 'f_v_kita', 'f', 'molleton', ('efe7d8',), dict(mou=.7, capuche=3, poche=None, cotes='1c1c20', dessin=('bande', 'kita', 1.44, .034))),
    # Marques, toutes inventées.
    (blouson, 'h_m_niake', 'h', 'molleton', ('c43a2b',), dict(mou=.8, capuche=2, poche='kangourou', cordons='f4f1ea', dessin=('logos', ('niake', 0, 1.385, .20, 'f6f2e8')))),
    (blouson, 'h_m_adidou', 'h', 'nylon', ('17324d',), dict(mou=.55, cotes='10243a', dessin=('survetement', 'f4efe2'))),
    (blouson, 'h_m_vitesse', 'h', 'monogramme', (), dict(mou=.35, cotes='3a281e', fermeture='d9b45a')),
    (blouson, 'h_m_goudji', 'h', 'nylon', ('26352f',), dict(mou=.55, cotes='1a2520', fermeture='d9b45a', manches=('goudji',), dessin=('logos', ('goudji', -.090, 1.45, .066)))),
    (langouste, 'h_m_langouste'),
    (tee_marque, 'h_m_balance', 'h', '1b1b1e', (('balance', 0, 1.40, .21),)),
    (tee_marque, 'h_m_niaketee', 'h', .80, (('niake', 0, 1.42, .16, '1c1c20'),)),
    (blouson, 'f_m_adidou', 'f', 'molleton', ('8d7bc0',), dict(mou=.7, capuche=3, poche=None, dessin=('survetement', 'f7f3ea'))),
    (blouson, 'f_m_niake', 'f', 'nylon', ('1f7f79',), dict(mou=.5, cotes='155a56', dessin=('logos', ('niake', -.080, 1.50, .080, 'f7efdc')))),
    (tee_marque, 'f_m_goudji', 'f', 'f0e8d8', (('goudji', 0, 1.51, .13),)),
    (tee_marque, 'f_m_balance', 'f', '6b2743', (('balance', 0, 1.51, .16),)),
    (veste, 'f_v_vitesse', 'f', 'croise', 'monogramme', ('efe4cf', 'a77b45'), dict(mou=.15, boutons='c79a3a')),
    (bas_marque, 'h_m_jogniake', 'male_sweatpants_black', '26262b', 'niake'),
    (bas_marque, 'h_m_jogadidou', 'male_sweatpants_black', '17324d', 'adidou', 'f4efe2'),
    (bas_marque, 'f_m_legniake', 'tights_gray', '1f2a33', 'niake'),
]
ECLAT = dict(laine=.10, lin=.10, velours=.40, denim=.10, molleton=.06, nylon=.60, bazin=.42, baoule=.12, kita=.28, korhogo=.05, soleils=.30, feuillage=.30, cravate=.55, monogramme=.35, goudji=.2)


def eclat(a):
    f = a[0]
    return ECLAT['cravate' if f is cravate else a[-3]] if f in (cravate, veste, blouson) else .5 if 'leg' in a[1] else .10


def fait(a):
    f, sortie, *r = a
    nom = lambda x: globals()[x] if isinstance(x, str) else x
    if f not in (veste, blouson):
        return f(sortie, *r)
    *devant, matiere, args, plus = r
    plus = dict(plus)
    if 'biais' in plus:
        plus['biais'] = nom(plus['biais'])
    if 'manches' in plus:
        plus['manches'] = (nom(plus['manches'][0]), *plus['manches'][1:])
    if isinstance(plus.get('dessin'), tuple) and plus['dessin'][0] != 'bande':
        plus['dessin'] = nom(plus['dessin'][0])(*plus['dessin'][1:])
    elif isinstance(plus.get('dessin'), tuple):
        plus['dessin'] = bande(nom(plus['dessin'][1]), *plus['dessin'][2:])
    elif 'dessin' in plus:
        plus['dessin'] = nom(plus['dessin'])
    return f(sortie, *devant, nom(matiere), args, **plus)


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    voulu = sys.argv[2:]
    with ProcessPoolExecutor(3) as x:
        for r in x.map(fait, [a for a in LOT if not voulu or a[1] in voulu]):
            print(r, flush=True)
