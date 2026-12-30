"""Personnages « Stylized Premium » : une peau peinte et des tissus à vrais plis.

Usage : UMA=<dossier d'UMA> python3 soin.py [dossier de sortie]
Écrit peau_soin_f.png et peau_soin_h.png (couleur, et brillance dans l'alpha), puis pour chaque vêtement de TENUES une couleur et un relief.
"""
import os, shutil, sys
import numpy as np
from PIL import Image, ImageFilter
import tissus
from tissus import raster, flou, deborde, trait, wax, C, encolure
from garderobe import jean
from perso import slot

ICI = os.path.dirname(os.path.abspath(__file__))
TEX = os.path.join(ICI, '../../Assets/SimsBabi/Resources/Textures/Personnage/')
OUT = (sys.argv[1] if len(sys.argv) > 1 else TEX).rstrip('/') + '/'
N = 1024
TEXTURES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'SimsBabi', 'Resources', 'Textures', 'Personnage')
# Coiffures des profils d'essai.
COQUES = ('Hair_VeryShort', 'afro', 'afro_court', 'nattes', 'locks', 'tresses', 'tresses_carre', 'Hair_Bob', 'Hair_Straight')


def ovale(x, y, cx, cy, rx, ry, bord=1.6):
    return np.clip(bord - bord * np.hypot((x - cx) / rx, (y - cy) / ry), 0, 1)


def peau(sexe):
    femme = sexe == 'f'
    image = Image.open(TEX + 'peau.png').convert('RGB')
    brut = np.asarray(image, float) / 255
    doux = np.asarray(image.filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.GaussianBlur(1.2)), float) / 255
    lisse = np.asarray(image.filter(ImageFilter.MedianFilter(9)).filter(ImageFilter.GaussianBlur(9)), float) / 255
    y, x = np.mgrid[0:1024, 0:2048] + .5
    base = np.median(brut[(np.abs(x - 225) < 60) & (np.abs(y - 655) < 60)], axis=0)
    # Le ton moyen du visage sur la photo, corrigé d'après des mesures à l'écran : la teinte choisie par le joueur donne la même couleur qu'avant.
    ton = np.median(brut[340:820, 280:744].reshape(-1, 3), axis=0) * [.93, .97, 1.]
    tete = x < 1024
    # Le visage repart d'un ton uni ; il ne garde de la photo que ses grandes ombres, très adoucies.
    ombre = np.clip((lisse / base).mean(2), .5, 1.25)
    o = ton * (1 + (ombre - 1) * np.where(tete, .22, .55))[..., None]
    # Paumes et plantes, plus claires.
    clair = np.clip(((lisse / base).mean(2) - 1.12) * 5, 0, 1) * (~tete)
    o = o * (1 - clair[..., None]) + ton * np.array([1.16, 1.2, 1.2]) * clair[..., None]
    buste = np.clip(4 - 4 * np.hypot((x - 1280) / 215, (y - 235) / 190), 0, 1)
    o = o * (1 - buste[..., None]) + ton * buste[..., None]
    brille = np.full(x.shape, .34)
    # Oreilles : les creux restent.
    for cx in (172, 868):
        k = ovale(x, y, cx, 165, 95, 100)[..., None] * .55
        o = o * (1 - k) + ton * np.clip(doux / base, .35, 1.1) * k
    for s in (-1, 1):
        c = lambda dx: 512 + s * dx
        rose = ovale(x, y, c(232), 640, 120, 85, 1.) ** 1.3
        o = o * (1 + rose[..., None] * np.array([.035, -.01, -.01]))
        o *= (1 - .10 * ovale(x, y, c(250), 760, 110, 75, 1.))[..., None]
        haut = ovale(x, y, c(215), 572, 90, 34, 1.)
        o *= (1 + .10 * haut)[..., None]
        brille += .30 * haut
        # Creux de la paupière, puis bord des cils : plus épais en haut et vers l'extérieur.
        cx, cy, rx, ry = c(126), 492, 44, 27
        u, v = (x - cx) / rx * s, (y - cy) / ry
        r = np.hypot(u, v)
        fard = np.exp(-((r - 1.45) / .42) ** 2) * np.clip(.5 - v * 1.4, 0, 1)
        o *= (1 - (.20 if femme else .13) * fard)[..., None]
        cil = np.exp(-((r - 1.04) / .12) ** 2) * np.clip(.62 - v * .9 + u * .22, 0, 1)
        queue = np.exp(-(((y - (cy - 8 - (u - 1) * 16)) / 4.5) ** 2)) * (u > .9) * np.clip((1.62 - u) / .6, 0, 1)
        k = np.clip(np.maximum(cil, .8 * queue) if femme else .8 * cil, 0, 1)[..., None]
        o = o * (1 - k) + np.array([.10, .06, .05]) * k
        bas = (np.exp(-((r - 1.02) / .10) ** 2) * np.clip(v, 0, 1) * .45)[..., None]
        o = o * (1 - bas) + np.array([.42, .24, .18]) * bas
    # Nez : arête claire, ailes et narines.
    arete = np.exp(-((x - 512) / 24) ** 2) * np.clip((y - 440) / 60, 0, 1) * np.clip((600 - y) / 40, 0, 1)
    o *= (1 + .05 * arete)[..., None]
    brille += .22 * arete + .22 * ovale(x, y, 512, 330, 170, 80, 1.) + .25 * ovale(x, y, 512, 592, 30, 22)
    nez = ovale(x, y, 512, 604, 82, 40)[..., None] * .75
    o = o * (1 - nez) + ton * np.clip(doux / base, .18, 1.1) * nez
    # Lèvres : la photo donne le dessin, la couleur est peinte.
    forme = np.asarray(image.filter(ImageFilter.GaussianBlur(3)), float) / 255
    ecart = forme[..., 0] - forme[..., 1]
    n = np.clip(2.6 - 2.6 * np.hypot((x - 512) / 92, (y - 698) / 52), 0, 1)
    mi = 698 + 5 * np.cos((x - 512) / 26)
    contour = (y > 664 + 26 * (np.abs(x - 512) / 86) ** 2 - 7 * np.exp(-((np.abs(x - 512) - 22) / 15) ** 2)) & (y < 742 - 40 * (np.abs(x - 512) / 86) ** 2) & (np.abs(x - 512) < 84)
    levre = flou(contour.astype(float), 2.2)
    bas = np.clip((y - mi) / 8 + .5, 0, 1)[..., None]
    # Des lèvres nues : la couleur suit le teint, sans maquillage.
    couleur = ton * np.array([.70, .60, .66]) * (1 - bas) + ton * np.array([.90, .78, .84]) * bas
    couleur = couleur * (1 + .10 * np.exp(-((y - 716) / 9) ** 2) * np.exp(-((x - 512) / 38) ** 2))[..., None]
    if not femme:
        couleur = couleur * .8 + ton * np.array([.82, .72, .75]) * .2
    k = levre[..., None] * .92
    o = o * (1 - k) + couleur * k
    ligne = np.exp(-((y - mi) / 2.6) ** 2) * (np.abs(x - 512) < 86) * np.clip((88 - np.abs(x - 512)) / 12, 0, 1)
    o *= (1 - .62 * ligne)[..., None]
    o *= (1 - .13 * ovale(x, y, 512, 762, 70, 18, 1.))[..., None]
    brille = brille * (1 - levre) + .42 * levre
    a = np.dstack([np.clip(o, 0, 1), np.clip(brille, 0, 1)])
    Image.fromarray((a * 255).round().astype('uint8'), 'RGBA').save(OUT + 'peau_soin_' + sexe + '.png', optimize=True)


def bruit(u, graine):
    """Bruit doux à une dimension, entre -1 et 1."""
    t = np.random.default_rng(graine).uniform(-1, 1, 512)
    i = np.floor(u).astype(int)
    f = u - i
    f = f * f * (3 - 2 * f)
    return t[i % 512] * (1 - f) + t[(i + 1) % 512] * f


def nappe(a, b, graine):
    """Bruit doux à deux dimensions."""
    t = np.random.default_rng(graine).uniform(-1, 1, (256, 256))
    i, j = np.floor(a).astype(int), np.floor(b).astype(int)
    f, g = a - i, b - j
    f, g = f * f * (3 - 2 * f), g * g * (3 - 2 * g)
    p = lambda m, n: t[m % 256, n % 256]
    return (p(i, j) * (1 - f) + p(i + 1, j) * f) * (1 - g) + (p(i, j + 1) * (1 - f) + p(i + 1, j + 1) * f) * g


def sillons(d, l, pas, graine):
    """Plis en travers de d, longs dans le sens l : des bourrelets arrondis aux creux serrés."""
    w = d / pas + .7 * nappe(d / pas * .5, l / (pas * 5), graine)
    r = nappe(w, l / (pas * 7), graine + 1)
    return 1 - np.abs(r) * 2


def creux(P, genre):
    """Hauteur du tissu, en mètres, pour chaque point de la texture."""
    x, y, z = P[..., 0], P[..., 1], P[..., 2]
    ax = np.abs(x)
    tour = np.arctan2(x, z) * .16
    if genre in ('chemise', 'robe'):
        manche = np.clip((ax - .235) / .03, 0, 1)
        # Le tissu tire depuis l'aisselle, puis tombe droit vers l'ourlet.
        dx, dy = ax - .20, y - 1.40
        ray = np.hypot(dx, dy) + 1e-4
        # Compté depuis le bas : la coupure de l'angle tombe au-dessus de l'épaule, là où il n'y a pas de pli.
        angle = np.arctan2(dx, -dy)
        aisselle = np.exp(-(ray / .17) ** 2) * np.clip((ray - .025) / .05, 0, 1)
        h = .0045 * aisselle * sillons(angle * .16, ray, .035, 3)
        chute = np.clip((1.22 - y) / .22, 0, 1)
        if genre == 'chemise':
            h += .0052 * chute * sillons(tour, y, .048, 11) * (1 - manche)
            h += .0036 * np.exp(-((y - 1.10) / .07) ** 2) * sillons(y + .25 * np.abs(tour), tour, .034, 17) * (1 - manche)
        else:
            taille = np.exp(-((y - 1.17) / .05) ** 2)
            h += .0026 * taille * sillons(y + .3 * np.abs(tour), tour, .028, 17)
            h += .0100 * np.clip((1.10 - y) / .25, 0, 1) * np.sin(tour / .16 * 13 + 1.2 * np.sin(y * 9))
        h += .0034 * manche * sillons(ax * .8 + y * .6, z, .036, 23)
        return h
    # Pantalon : un pli marqué devant, des vagues au genou et à la cheville, un éventail à l'aine.
    jambe = ax - .10
    genou, bas = np.exp(-((y - .57) / .10) ** 2), np.exp(-((y - .17) / .09) ** 2)
    h = .0040 * genou * sillons(y + .35 * jambe, x, .040, 31) + .0052 * bas * sillons(y - .3 * jambe, x, .036, 37)
    dx, dy = ax - .01, y - .96
    h += .0040 * np.exp(-(np.hypot(dx, dy) / .13) ** 2) * np.clip((np.hypot(dx, dy) - .025) / .05, 0, 1) * sillons(np.arctan2(dy, dx) * .13, ax, .030, 41)
    h += .0022 * sillons(x + .1 * z, y, .06, 43)
    if genre == 'jogging':
        # Tissu épais : des plis plus gros et plus mous, qui s'accumulent sur la cheville.
        h = h * .8 + .0050 * np.exp(-((y - .20) / .10) ** 2) * sillons(y, x, .050, 47) + .0030 * sillons(y * .5 + ax, z, .07, 53)
    if genre == 'short':
        h += .0060 * np.clip((.80 - y) / .20, 0, 1) * sillons(np.arctan2(x - np.sign(x) * .11, z) * .09, y, .045, 59)
    if genre != 'pantalon':
        return h
    devant = P[..., 5] > 0
    h += .0050 * np.exp(-np.abs(ax - .105 - .02 * np.clip(.9 - y, 0, 1)) / .008) * devant * (y < .98)
    return h


def relief(nom, genre):
    """Couleur ombrée par les plis, et relief en espace de texture (x, y dans le rouge et le vert, creux dans le bleu)."""
    P, m = raster(slot(nom), N)
    p = deborde(P, m)
    h = flou(deborde(creux(P, genre), m), 1.6)
    # Taille d'un pixel de texture sur le corps, pour que la pente soit juste.
    pas = np.hypot(np.linalg.norm(np.gradient(p[..., :3], axis=1), axis=2), 1e-5)
    pas = flou(np.clip(pas, 2e-4, 8e-3), 8)
    gy, gx = np.gradient(h)
    nx, ny = np.clip(-gx / pas, -1.3, 1.3), np.clip(gy / pas, -1.3, 1.3)
    fond = np.clip(1 + (h - flou(h, 24)) * 75, .62, 1.12)
    return P, m, h, nx, ny, fond


def ecrit(nom, couleur, m, nx, ny, fond, taille=1024):
    c = deborde(np.clip(couleur, 0, 1), m)
    Image.fromarray((np.clip(c, 0, 1) * 255).round().astype('uint8')).resize((taille, taille), Image.LANCZOS).save(OUT + nom + '_soin.png', optimize=True)
    k = 1 / np.sqrt(nx * nx + ny * ny + 1)
    r = np.dstack([nx * k * .5 + .5, ny * k * .5 + .5, np.clip(fond / 1.12, 0, 1)])
    r[~m] = r[~m] * .0 + [.5, .5, 1 / 1.12]
    Image.fromarray((np.clip(r, 0, 1) * 255).round().astype('uint8')).resize((512, 512), Image.LANCZOS).save(OUT + nom + '_relief.png', optimize=True)


def trame(P, force=.05):
    g = np.random.default_rng(8).random((N, N))
    return 1 + force * (flou(g, 1.) - .5) * 5


def chemise_h():
    P, m, h, nx, ny, f = relief('male_tshirt_white', 'chemise')
    x, y, d = P[..., 0], P[..., 1], P[..., 5] > .1
    v = np.full(x.shape, .90) * trame(P, .03)
    v -= .16 * d * np.maximum(trait(x - .018, .003), trait(x + .018, .003))
    ourlet = trait(np.abs(x) - .352, .003) + trait(y - y[m].min() - .022, .003)
    v -= .14 * np.clip(ourlet, 0, 1)
    b = d & (np.hypot(x, (y - .95) % .085 - .0425) < .0062) & (y < 1.44)
    v[b] = .62
    # Coin gardé uni pour le col.
    v[:40, :40] = .93
    v[:40, 24:40] = .60
    m = m.copy(); m[:40, :40] = True; f = f.copy(); f[:40, :40] = 1
    nx[:40, :40] = ny[:40, :40] = 0
    ecrit('h_haut_8', np.dstack([v * f] * 3), m, nx, ny, f)


def robe_f():
    P, m, h, nx, ny, f = relief('dress_tennis_granit', 'robe')
    o = wax(P, C('12355b'), C('f2b01e'), C('d9344a'), C('f7f3e8'))
    o = np.dstack([flou(o[..., i], .6) for i in range(3)]) * trame(P, .03)[..., None]
    lis = trait(P[..., 1] - P[..., 1][m].min() - .02, .012)[..., None]
    o = o * (1 - lis) + C('f2b01e') * lis
    o = o * f[..., None] * .97
    # La doublure qui ferme la jupe tient sur un seul point de la planche : bleu nuit, pour qu'elle ne jure pas une fois assis.
    import jeu
    u, k = np.unique(np.round(jeu.morceau('f/dress_tennis_granit')['uv'], 4), axis=0, return_counts=True)
    x, y = (u[k.argmax()] * (N - 1)).round().astype(int)
    assert k.max() >= 25, k.max()
    zone = np.s_[max(0, N - 1 - y - 4):N - y + 4, max(0, x - 4):x + 5]
    o[zone], m[zone] = C('0e2038'), True
    ecrit('f_haut_5', o, m, nx, ny, f)


def dossier(nom):
    os.makedirs(os.path.join(OUT, 'soin', os.path.dirname(nom)), exist_ok=True)
    return os.path.join(OUT, 'soin', nom + '.bytes')


def normales(v, f):
    from formes import soude
    co = np.unique(np.round(v, 5), axis=0, return_inverse=True)[1].ravel()
    n = np.zeros((co.max() + 1, 3))
    w = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for j in range(3):
        np.add.at(n, co[f[:, j]], w)
    n = n[co]
    return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)


def col(homme=True):
    """Un vrai col de chemise ouvert : le pied fait le tour du cou, les deux pointes se posent sur la poitrine."""
    import fabrique as fb
    from formes import soude, Peau
    m = fb.serre(fb.lire('male_tshirt_white', True) if homme else fb.lire('tshirt_turquoise'))
    co, _ = soude(m.v, m.niv[0])
    t = co[m.niv[0]]
    cle = np.sort(np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1)
    u, k = np.unique(cle, axis=0, return_counts=True)
    bord = np.unique(u[k == 1])
    premier = np.array([np.nonzero(co == c)[0][0] for c in bord])
    q = premier[(m.v[premier, 1] > 1.45) & (np.abs(m.v[premier, 0]) < .16)]
    centre = np.array([0, m.v[q, 1].mean(), m.v[q, 2].mean()])
    a = np.arctan2(m.v[q, 0], m.v[q, 2] - centre[2])
    o = np.argsort(a)
    q, a = q[o], a[o]
    n = 56
    # a = 0 est au milieu du devant ; les colonnes s'y resserrent pour dessiner des pointes nettes.
    b = np.linspace(-1, 1, n + 1)
    s = np.pi + b * (np.pi - .045) + .12 * np.sin(np.pi * b)
    tour = lambda f: np.interp(np.mod(s + np.pi, 2 * np.pi) - np.pi, np.r_[a - 2 * np.pi, a, a + 2 * np.pi], np.tile(f, 3))
    base = np.stack([tour(m.v[q, j]) for j in range(3)], 1)
    dehors = np.c_[np.sin(s), np.zeros(n + 1), np.cos(s)]
    ecart = np.minimum(s, 2 * np.pi - s)
    sens = np.where(s < np.pi, 1, -1)
    # Devant, le pied de col rejoint l'encolure : le premier bouton est ouvert.
    ouvre = np.clip(1 - ecart / 1.05, 0, 1) ** 1.2
    cou = centre + np.c_[np.sin(s) * .070, np.zeros(n + 1), np.cos(s) * .072]
    cou[:, 1] = centre[1] + .012 - .030 * np.clip(np.cos(s), 0, 1)
    pied = cou * (1 - ouvre[:, None]) + (base + dehors * .002) * ouvre[:, None]
    haut = pied + np.c_[dehors[:, 0] * 0, .030 - .014 * ouvre, dehors[:, 0] * 0]
    pointe = np.clip(1 - np.abs(ecart - .05) / .62, 0, 1)
    ouvert = s + sens * .42 * pointe
    large = np.c_[np.sin(ouvert), np.zeros(n + 1), np.cos(ouvert)]
    bout = haut + (large - dehors) * .072 + large * (.026 + .012 * pointe)[:, None]
    bout[:, 1] = haut[:, 1] - .044 - .046 * pointe
    pli = haut + dehors * .009 + [0, .002, 0]
    rangs = [base - dehors * .003 - [0, .004, 0], pied, haut, haut + dehors * .005 + [0, .0035, 0], pli]
    for f in (.3, .6, .85, 1):
        rangs.append(pli * (1 - f) + bout * f + dehors * .006 * np.sin(np.pi * f))
    # Le col repose sur la chemise, sans la traverser.
    tissu = Peau(m)
    for i in range(5, len(rangs)):
        for _ in range(3):
            I, P = tissu.proches(rangs[i], None, 6)
            c, d = (m.v[I] * P[..., None]).sum(1), (tissu.n[I] * P[..., None]).sum(1)
            d /= np.linalg.norm(d, axis=1, keepdims=True)
            h = ((rangs[i] - c) * d).sum(1)
            rangs[i] = rangs[i] + d * np.clip((.0085 if homme else .0145) - h, 0, .05)[:, None]
    # Un liseré, dans la même étoffe un peu plus sombre, détache le bord.
    rangs.append(rangs[-1] + large * .0008 - [0, .0022, 0])
    v = np.concatenate(rangs)
    R = len(rangs)
    f = np.array([x for r in range(R - 1) for j in range(n) for A, B, C_, D in [(r * (n + 1) + j, r * (n + 1) + j + 1, (r + 1) * (n + 1) + j, (r + 1) * (n + 1) + j + 1)] for x in ((A, B, D), (A, D, C_))])
    no = normales(v, f)
    retourne = (no[5 * (n + 1):] * np.tile(dehors, (R - 5, 1))).sum() < 0
    if retourne:
        no = -no
    v2, n2 = np.concatenate([v, v - no * .0014]), np.concatenate([no, -no])
    # Trois niveaux de détail sur les mêmes points : moins de colonnes et de rangs, puis l'extérieur seul.
    def grille(saut, garde, double):
        q = [x for a, b in zip(garde, garde[1:]) for j in range(0, n, saut) for A, B, C_, D in [(a * (n + 1) + j, a * (n + 1) + j + saut, b * (n + 1) + j, b * (n + 1) + j + saut)] for x in ((A, B, D), (A, D, C_))]
        q = np.array(q)
        if retourne:
            q = q[:, ::-1]
        return np.concatenate([q, q[:, ::-1] + len(v)]) if double else q
    niveaux = [grille(1, range(R), True), grille(4, [1, 2, 4, 6, R - 2, R - 1], True), grille(7, [1, 3, R - 2], False)]
    uv = np.full((len(v2), 2), [16 / N, 1 - 16 / N])
    for e in (0, len(v)):
        uv[e + (R - 1) * (n + 1):e + R * (n + 1), 0] = 32 / N
    # Attaches reprises à la chemise, un peu de cou en plus pour le pied.
    I, P = tissu.proches(v2, None, 6)
    noms = sorted(set(m.os[m.w > 0]) | {'Neck'})
    ix = {x: i for i, x in enumerate(noms)}
    W = np.zeros((len(m.v), len(noms)))
    np.add.at(W, (np.arange(len(m.v))[:, None], np.vectorize(lambda x: ix.get(x, 0))(m.os)), m.w)
    w = (W[I] * P[..., None]).sum(1)
    part = np.tile(np.r_[0, .5, .6, .6, .5, .35, .2, .1, 0, 0].repeat(n + 1), 2)[:, None] * .6
    w = w * (1 - part)
    w[:, ix['Neck']] += part[:, 0]
    o = np.argsort(-w, 1)[:, :4]
    w = np.take_along_axis(w, o, 1)
    piece = fb.Morceau('col', v2, n2, uv, np.array(noms, object)[o], w / w.sum(1, keepdims=True), niveaux)
    I, P = fb.peau(homme).proches(v2, None)
    piece.formes = {g: d for g, e in fb.corps(homme).formes.items() for d in [(e[I] * P[..., None]).sum(1)] if np.abs(d).max() > 4e-4}
    return fb.ecrit(piece, dossier(('h' if homme else 'f') + '/col'))


def mains(sexe):
    """Le même corps, sommet pour sommet, avec des doigts au repos : à peine pliés, de plus en plus vers l'auriculaire."""
    import fabrique as fb
    import jeu
    from anim import tourne
    K, _ = fb.monde_repos()
    for cote, x in (('Left', 1), ('Right', -1)):
        paume = np.array([x * .7, -.7, 0])
        for doigt, plis in ((1, (17, 24, 16)), (2, (14, 21, 14)), (3, (11, 18, 12)), (4, (8, 14, 10)), (5, (4, 10, 8))):
            for i, angle in enumerate(plis):
                nom = '%sHandFinger%02d_%02d' % (cote, doigt, i + 1)
                W = K.monde()
                suite = nom + '_end' if i == 2 else '%sHandFinger%02d_%02d' % (cote, doigt, i + 2)
                d = W[K.i[suite]][:3, 3] - W[K.i[nom]][:3, 3]
                tourne(K, nom, np.cross(d / np.linalg.norm(d), paume), np.radians(angle))
        # Le pouce, grand ouvert sur le modèle, revient le long de l'index.
        W = K.monde()
        place = lambda n: W[K.i['%sHand%s' % (cote, n)]][:3, 3]
        index, pouce = place('Finger04_03') - place('Finger04_01'), place('Finger05_03') - place('Finger05_01')
        axe = np.cross(pouce, index)
        tourne(K, cote + 'HandFinger05_01', axe / np.linalg.norm(axe), np.radians(20))
        # Les doigts, écartés sur le modèle, se rapprochent.
        for doigt, angle in ((1, -7), (2, -2), (3, 2), (4, 6)):
            tourne(K, '%sHandFinger%02d_01' % (cote, doigt), paume, np.radians(angle * x))
    fb._W = (K, K.monde())
    m = fb.corps(sexe == 'h')
    avant = jeu.morceau(sexe + '/corps')
    assert len(m.v) == len(avant['v'])
    bouge = np.linalg.norm(m.v - avant['v'], axis=1) > 5e-4
    main = np.array([('Hand' in a) or ('ForeArm' in a) for a in m.os[:, 0]])
    assert not (bouge & ~main).any(), 'autre chose que la main a bougé : %d' % (bouge & ~main).sum()
    return fb.ecrit(m, dossier(sexe + '/corps')), int(bouge.sum())


def soulier(a):
    """La même chaussure de ville : redessinée d'un seul tenant sur le contour d'origine, de la semelle à la cheville, au lieu de finir en pointes."""
    import fabrique as fb
    import jeu
    sexe, nom = a
    m = fb.porte(fb.serre(fb.lire(nom, sexe == 'h')), nom, 'chaussures', sexe == 'h')
    avant = jeu.morceau(sexe + '/' + nom)
    assert len(m.v) == len(avant['v']) and np.abs(m.v - avant['v']).max() < 1e-4
    corps = jeu.morceau(sexe + '/corps')['v']
    haut = .117
    sol = m.v[:, 1].min()
    dessus = []
    for cote in (-1, 1):
        C_ = corps[(np.sign(corps[:, 0]) == cote) & (np.abs(corps[:, 1] - .125) < .02) & (np.abs(corps[:, 0]) < .4)]
        centre = (C_.min(0) + C_.max(0)) / 2
        ac, rc = np.arctan2(C_[:, 0] - centre[0], C_[:, 2] - centre[2]), np.hypot(C_[:, 0] - centre[0], C_[:, 2] - centre[2])
        P_ = m.v[m.niv[0]]
        P_ = P_[np.sign(P_[:, 0, 0]) == cote]

        # L'axe du pied, du talon à la pointe : il est tourné vers l'extérieur.
        Q_ = P_.reshape(-1, 3)
        Q_ = Q_[Q_[:, 1] < .05]
        axe_ = Q_[Q_[:, 2] > np.quantile(Q_[:, 2], .9)].mean(0) - Q_[Q_[:, 2] < np.quantile(Q_[:, 2], .1)].mean(0)
        axe_ = axe_ * [1, 0, 1] / np.hypot(axe_[0], axe_[2])
        # En bas, on tourne autour du milieu du pied ; en haut, autour de la cheville.
        avance = lambda y: .062 * np.clip((.062 - y) / .03, 0, 1)

        def loin(w, y):
            """Point le plus éloigné de la chaussure dans cette direction, à cette hauteur."""
            d = np.array([np.sin(w), 0, np.cos(w)])
            o = np.array([centre[0], y, centre[2]]) + axe_ * avance(y)
            e1, e2 = P_[:, 1] - P_[:, 0], P_[:, 2] - P_[:, 0]
            h = np.cross(d, e2)
            det = (e1 * h).sum(1)
            det[np.abs(det) < 1e-12] = 1e-12
            s = o - P_[:, 0]
            u = (s * h).sum(1) / det
            q = np.cross(s, e1)
            v_ = (q @ d) / det
            k = (q * e2).sum(1) / det
            ok = (u > -1e-4) & (v_ > -1e-4) & (u + v_ < 1.0001) & (k > 0)
            return k[ok].max() if ok.any() else np.nan
        pres = np.nonzero((np.sign(m.v[:, 0]) == cote) & (m.v[:, 1] > .09))[0]
        cn = 'Left' if sum(x.startswith('Left') for x in m.os[pres, 0]) > len(pres) / 2 else 'Right'
        uv = m.uv[pres[m.v[pres, 1].argmin()]]
        for niveau, tours in enumerate((24, 16, 8)):
            # Plus de colonnes vers la pointe, longue et étroite.
            w = np.linspace(-np.pi, np.pi, tours + 1)
            w = w - .45 * np.sin(w) + np.arctan2(axe_[0], axe_[2])
            # Le plus large de la cheville dans chaque direction : la peau ne traverse jamais le cuir.
            cheville = np.array([rc[np.cos(ac - q) > .93].max() if (np.cos(ac - q) > .93).any() else rc[np.cos(ac - q).argmax()] for q in w[:-1]])
            cheville = np.maximum(cheville, (np.roll(cheville, 1) + cheville + np.roll(cheville, -1)) / 3)
            cheville = np.r_[cheville, cheville[0]] + .001
            bas = [[sol + .003, sol + .014, .024, .036, .046, .054, .061, .068, .076, .086], [sol + .003, .020, .040, .054, .066, .082], [sol + .003, .034, .076]][niveau]
            R_, Y_ = [np.zeros(tours + 1)], [np.full(tours + 1, sol + .003)]
            tours_ = []
            for y in bas[:0:-1]:
                # De haut en bas : là où la semelle se relève, on garde le contour du dessus.
                z = np.array([loin(q, y) for q in w[:-1]])
                dessus_ = tours_[-1][:-1] if tours_ else z
                z = np.where(np.isnan(z), dessus_, z)
                z = np.minimum(z, np.maximum(np.roll(z, 1), np.roll(z, -1)) + .003)
                z = np.maximum(z, (np.roll(z, 1) + 2 * z + np.roll(z, -1)) / 4)
                tours_.append(np.maximum(np.r_[z, z[0]], cheville + .006 if y >= .06 else 0))
            tours_.append(tours_[-1] - .004)
            av = [avance(bas[0])]
            for y, z in zip(bas, tours_[::-1]):
                av.append(avance(y))
                R_.append(z)
                Y_.append(np.full(tours + 1, y))
            # Puis le cuir remonte en creux jusqu'au bord, arrondi, qui serre la cheville.
            fin = haut + .005 * np.cos(w - np.arctan2(axe_[0], axe_[2]))
            for f, g in ((.45, .5), (.8, .2))[:2 - niveau]:
                R_.append(R_[len(bas)] * g + (cheville + .0065) * (1 - g))
                Y_.append(bas[-1] + (fin - bas[-1]) * f)
            R_ += [cheville + .0072, cheville + .0045, cheville - .002][:(3, 2, 1)[niveau]]
            Y_ += [fin - .001, fin + .0015, fin - .003][:(3, 2, 1)[niveau]]
            R_, Y_ = np.array(R_), np.array(Y_)
            n = len(R_)
            av = np.r_[av, np.zeros(n - len(av))][:, None]
            v = np.c_[(centre[0] + axe_[0] * av + np.sin(w) * R_).ravel(), Y_.ravel(), (centre[2] + axe_[2] * av + np.cos(w) * R_).ravel()]
            i, j = [z.ravel() for z in np.mgrid[0:n - 1, 0:tours]]
            A = i * (tours + 1) + j
            T_ = np.concatenate([np.c_[A, A + 1, A + tours + 2], np.c_[A, A + tours + 2, A + tours + 1]])
            T_ = T_[np.linalg.norm(np.cross(v[T_[:, 1]] - v[T_[:, 0]], v[T_[:, 2]] - v[T_[:, 0]]), axis=1) > 1e-9]
            no = normales(v, T_)
            if (no * (v - centre) * [1, 0, 1]).sum() < 0:
                T_, no = T_[:, ::-1], -no
            niv = [np.zeros((0, 3), int)] * 3
            niv[niveau] = T_
            # En bas, il plie avec les orteils comme la chaussure ; en haut, il suit la cheville.
            autour = np.nonzero(np.sign(m.v[:, 0]) == cote)[0]
            loin_ = np.linalg.norm(v[:, None] - m.v[autour][None], axis=2)
            pr = np.exp(-(loin_ / .018) ** 2) + 1e-9 / (loin_ + 1e-3)
            orteil = (pr * ((m.os[autour] == cn + 'ToeBase') * m.w[autour]).sum(1)).sum(1) / pr.sum(1)
            orteil *= np.clip((.10 - v[:, 1]) / .03, 0, 1)
            jambe = .5 * np.clip((v[:, 1] - .07) / (haut - .07), 0, 1) * (1 - orteil)
            # La semelle garde sa couleur ; le cuir est uni.
            peint = np.where((v[:, 1] < .02)[:, None], m.uv[autour][loin_.argmin(1)], uv)
            dessus.append(fb.Morceau(nom, v, no, peint, np.array([[cn + 'Foot', cn + 'LegAdjust', cn + 'ToeBase', 'Hips']] * len(v), object), np.c_[1 - jambe - orteil, jambe, orteil, 0 * jambe], niv))
    m = fb.serre(fb.colle(dessus, nom))
    # L'os le plus fort d'abord : les petits téléphones n'en lisent que deux par point.
    rang = np.argsort(-m.w, axis=1, kind='stable')
    m.os, m.w = np.take_along_axis(m.os, rang, 1), np.take_along_axis(m.w, rang, 1)
    # Elle passe entière sous le pantalon : seule la peau est cachée.
    return fb.ecrit(m, dossier(sexe + '/' + nom), [('corps', avant['masques']['corps'][:len(corps)])]), m.v


def pantalon(a):
    """Le même pantalon, qui tombe droit jusqu'à un ourlet net posé sur la chaussure, au lieu de se resserrer en dents de scie."""
    import fabrique as fb
    import jeu
    from formes import soude
    sexe, nom, modele = a
    m = fb.porte(fb.serre(fb.lire(nom, sexe == 'h')), nom, 'bas', sexe == 'h')
    avant = jeu.morceau(sexe + '/' + nom)
    assert len(m.v) == len(avant['v']) and np.abs(m.v - avant['v']).max() < 1e-4
    pied = soulier((sexe, modele))[1]
    co, _ = soude(m.v, m.niv[0])
    v = m.v.copy()
    haut = .42
    ourlets, jambes = [], []
    for cote in (-1, 1):
        J = np.nonzero((np.sign(v[:, 0]) == cote) & (v[:, 1] < haut))[0]
        axe = lambda y: np.stack([np.interp(y, [.05, .2, .45], [np.mean([m.v[K, 0].min(), m.v[K, 0].max()]) if len(K) else 0 for K in [J[np.abs(m.v[J, 1] - h) < .05] for h in (.09, .2, .40)]]),
                                  np.interp(y, [.05, .2, .45], [np.mean([m.v[K, 2].min(), m.v[K, 2].max()]) if len(K) else 0 for K in [J[np.abs(m.v[J, 1] - h) < .05] for h in (.09, .2, .40)]])], -1)
        # Bord libre du bas, à tous les niveaux de détail.
        bord = set()
        for t in m.niv:
            c = co[t]
            e = np.sort(np.concatenate([c[:, [0, 1]], c[:, [1, 2]], c[:, [2, 0]]]), 1)
            u, k = np.unique(e, axis=0, return_counts=True)
            bord |= set(np.unique(u[k == 1]))
        B = J[np.isin(co[J], list(bord)) & (v[J, 1] < .16)]
        d = m.v[J][:, [0, 2]] - axe(m.v[J, 1])
        angle, r = np.arctan2(d[:, 0], d[:, 1]), np.hypot(*d.T)
        db = m.v[B][:, [0, 2]] - axe(m.v[B, 1])
        ab, yb = np.arctan2(db[:, 0], db[:, 1]), m.v[B, 1]
        o = np.argsort(ab)
        ab, yb = ab[o], yb[o]
        au_bord = np.isin(J, B)
        fin = np.interp(angle, np.r_[ab - 2 * np.pi, ab, ab + 2 * np.pi], np.tile(yb, 3))
        # Ourlet : plus bas au talon que sur le cou-de-pied.
        ourlet = .062 + .030 * np.cos(angle)
        y = m.v[J, 1]
        part = np.clip((haut - y) / np.maximum(haut - fin, .05), 0, 1)
        part[au_bord] = 1
        neuf = haut - part * (haut - ourlet)
        # Largeur : celle du mollet, tenue jusqu'en bas, et toujours assez pour la chaussure.
        L = J[(m.v[J, 1] > haut - .07)]
        dl = m.v[L][:, [0, 2]] - axe(m.v[L, 1])
        al, rl = np.arctan2(dl[:, 0], dl[:, 1]), np.hypot(*dl.T)
        poids = np.exp((np.cos(angle[:, None] - al[None]) - 1) * 9)
        mollet = (poids * rl).sum(1) / poids.sum(1)
        S_ = pied[(np.sign(pied[:, 0]) == cote) & (pied[:, 1] > .045)]
        ds = S_[:, [0, 2]] - axe(S_[:, 1])
        as_, rs = np.arctan2(ds[:, 0], ds[:, 1]), np.hypot(*ds.T)
        besoin = np.zeros(len(J))
        for i in range(len(J)):
            pres = (np.cos(angle[i] - as_) > .93) & (S_[:, 1] > neuf[i] - .012) & (S_[:, 1] < neuf[i] + .035)
            besoin[i] = rs[pres].max() + .007 if pres.any() else 0
        s_ = part * part * (3 - 2 * part)
        droit = mollet * (.97 if sexe == 'h' else .98)
        large = r * (1 - s_) + np.maximum(droit, r * .9) * s_
        large = np.maximum(large, np.minimum(besoin, .108))
        # Un ourlet rond : les écarts d'un point à l'autre s'effacent vers le bas.
        lien = np.exp((np.cos(angle[:, None] - angle[None]) - 1) * 7 - ((neuf[:, None] - neuf[None]) / .035) ** 2)
        rond = (lien * large).sum(1) / lien.sum(1) + .003
        large = large * (1 - s_) + rond * s_
        # Le bord du tissu se cache dans un ourlet rapporté, régulier quel que soit le maillage.
        dedans = np.clip((part - .9) / .1, 0, 1)
        neuf = neuf + .014 * dedans
        c = axe(neuf)
        v[J] = np.c_[c[:, 0] + np.sin(angle) * large, neuf, c[:, 1] + np.cos(angle) * large]
        # Le bas du tissu tient à la jambe, et suit un peu le pied.
        K = J[part > .55]
        q = .22 * np.clip((part[part > .55] - .55) / .45, 0, 1)
        cn = 'Left' if sum(x.startswith('Left') for x in m.os[J, 0]) > len(J) / 2 else 'Right'
        m.os[K] = [cn + 'LegAdjust', cn + 'Foot', 'Hips', 'Hips']
        m.w[K] = np.c_[1 - q, q, 0 * q, 0 * q]
        jambes.append((J, axe, angle, neuf, large, part, cn))
    # Les coutures restent jointes.
    for c in np.unique(co):
        I = np.nonzero(co == c)[0]
        if len(I) > 1:
            v[I] = v[I].mean(0)
    import garderobe
    liste = garderobe.BAS_H if sexe == 'h' else garderobe.BAS_F
    images = [flou(np.asarray(Image.open(os.path.join(TEXTURES, f'{sexe}_bas_{i}.png')).convert('L').resize((N, N)), float), 8) for i, b in enumerate(liste) if b[1] == nom and os.path.exists(os.path.join(TEXTURES, f'{sexe}_bas_{i}.png'))]

    def uni(J, part):
        """Le point de la jambe dont la couleur est la plus proche de la moyenne, sur toutes les étoffes de ce modèle : l'ourlet a une seule teinte."""
        x, y = (np.clip(m.uv[J].T, 0, 1) * (N - 1)).round().astype(int)
        ecart = sum(np.abs(z[N - 1 - y, x] - np.median(z[N - 1 - y, x])) for z in images)
        return np.argmin(np.where((part > .45) & (part < .85), ecart, np.inf))

    for J, axe, angle, neuf, large, part, cn in jambes:
        dans = np.isin(np.arange(len(v)), J)
        for niveau, tours in enumerate((22, 14)):
            T0 = m.niv[niveau][dans[m.niv[niveau]].all(1)]
            P_ = v[T0]
            w = np.linspace(-np.pi, np.pi, tours + 1)
            bas_ = .062 + .030 * np.cos(w)

            def surface(y):
                """Rayon du tissu, à cette hauteur, sur les triangles de ce niveau ; à défaut, la moyenne des points voisins."""
                z = np.zeros(len(w))
                for k in range(len(w)):
                    o_ = np.r_[axe(y[k:k + 1])[0], 0][[0, 2, 1]]
                    o_[1] = y[k]
                    d_ = np.array([np.sin(w[k]), 0, np.cos(w[k])])
                    e1, e2 = P_[:, 1] - P_[:, 0], P_[:, 2] - P_[:, 0]
                    h = np.cross(d_, e2)
                    det = (e1 * h).sum(1)
                    det[np.abs(det) < 1e-12] = 1e-12
                    s = o_ - P_[:, 0]
                    a_ = (s * h).sum(1) / det
                    q = np.cross(s, e1)
                    b_ = (q @ d_) / det
                    l = (q * e2).sum(1) / det
                    ok = (a_ > -1e-3) & (b_ > -1e-3) & (a_ + b_ < 1.001) & (l > 0)
                    p_ = np.exp((np.cos(w[k] - angle) - 1) * 9 - ((y[k] - neuf) / .022) ** 2) + 1e-12
                    z[k] = l[ok].max() if ok.any() else (p_ * large).sum() / p_.sum()
                return z
            haute, basse = surface(bas_ + .046), np.maximum(surface(bas_ + .034), surface(bas_ + .022))
            # Le bord descend droit, juste au-dessus du tissu, et se lisse d'une colonne à l'autre.
            lisse = (np.roll(basse[:-1], 1) + 2 * basse[:-1] + np.roll(basse[:-1], -1)) / 4
            basse = np.maximum(basse, np.r_[lisse, lisse[0]])
            R_ = [haute - .003, np.maximum(haute, basse - .002) + .0012, basse + .0022, basse - .0015, basse - .006]
            Y_ = [bas_ + h for h in (.049, .043, 0, .001, .024)]
            V = np.concatenate([np.c_[axe(y)[:, 0] + np.sin(w) * r_, y, axe(y)[:, 1] + np.cos(w) * r_] for r_, y in zip(R_, Y_)])
            i, j = [z.ravel() for z in np.mgrid[0:len(R_) - 1, 0:tours]]
            A = i * (tours + 1) + j
            T_ = np.concatenate([np.c_[A, A + 1, A + tours + 2], np.c_[A, A + tours + 2, A + tours + 1]])
            no = normales(V, T_)
            if (no[tours + 1:3 * (tours + 1)] * np.tile(np.c_[np.sin(w), 0 * w, np.cos(w)], (2, 1))).sum() < 0:
                T_, no = T_[:, ::-1], -no
            pres = np.array([J[np.argmin(np.linalg.norm(v[J] - x, axis=1))] for x in V])
            uv = np.tile(m.uv[J[uni(J, part)]], (len(V), 1))
            niv = [np.zeros((0, 3), int)] * 3
            niv[niveau] = T_
            # Mêmes attaches que le tissu voisin : l'ourlet ne s'en décolle pas en marchant.
            o_ = fb.Morceau(nom, V, no, uv, m.os[pres], m.w[pres], niv)
            # Il s'élargit avec la jambe : même déformation que le tissu voisin pour chaque réglage du corps.
            p_ = np.exp(-(np.linalg.norm(V[:, None] - v[J][None], axis=2) / .02) ** 2) + 1e-9
            p_ /= p_.sum(1, keepdims=True)
            o_.formes = {g: p_ @ e[J] for g, e in m.formes.items()}
            ourlets.append(o_)
    ancien, neuve = normales(m.v, m.niv[0]), normales(v, m.niv[0])
    m.n = m.n + neuve - ancien
    m.n /= np.linalg.norm(m.n, axis=1, keepdims=True)
    # Le bord irrégulier d'origine rentre sous l'ourlet.
    for J, axe, angle, neuf, large, part, cn in jambes:
        y = v[J, 1]
        cache = np.clip((.062 + .030 * np.cos(angle) + .040 - y) / .006, 0, 1)
        c = axe(y)
        dedans = v[J][:, [0, 2]] - c
        l = np.maximum(np.linalg.norm(dedans, axis=1), 1e-6)
        dedans *= (1 - np.minimum(.011 * cache / l, .5))[:, None]
        v[J, 0], v[J, 2] = c[:, 0] + dedans[:, 0], c[:, 1] + dedans[:, 1]
    m.v = v
    masques = [(n, k[:len(jeu.morceau(sexe + '/corps')['v'])] if n == 'corps' else np.r_[k[:len(v)], np.zeros(sum(len(o.v) for o in ourlets), bool)]) for n, k in avant['masques'].items()]
    r = fb.ecrit(fb.colle([m] + ourlets, nom), dossier(sexe + '/' + nom), masques)
    if nom == 'male_sportpants_grey':
        # Le pantalon simple prend cette coupe : le sien, froncé à la cheville, se déchire quand on le fait tomber droit.
        shutil.copyfile(dossier('h/' + nom), dossier('h/male_sportpants_alt_black'))
    return r


def afro(nom):
    """Une masse pleine, bosselée, qui s'amincit vers le front et la nuque ; des boucles dépassent tout autour."""
    import fabrique as fb
    import tresses
    from formes import soude, lisse
    R = {'afro': .080, 'afro_court': .027}[nom]
    L = []
    v, n, _, s = tresses.crane()
    tout = s.lod(0)
    co, e = soude(v, tout)
    aretes = np.sort(np.concatenate([co[tout][:, [0, 1]], co[tout][:, [1, 2]], co[tout][:, [2, 0]]]), 1)
    u, k = np.unique(aretes, axis=0, return_counts=True)
    bord = np.isin(co, np.unique(u[k == 1]))
    # Le masque des oreilles n'est pas une bordure : seule compte la distance au vrai bord de la chevelure.
    loin = np.linalg.norm(v[:, None] - v[bord][None], axis=2).min(1)
    d = v - tresses.TETE
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    d = lisse(d * .5 + n * .5, co, e, 3)
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    long = R * (1 - np.exp(-loin / (R * .55))) * np.where(d[:, 2] > 0, 1 - .12 * d[:, 2], 1)
    x = np.arccos(np.clip(d[:, 1], -1, 1))
    a = np.arctan2(d[:, 2], d[:, 0])
    uv = np.c_[.5 + x * np.cos(a) / 4.4, .5 + x * np.sin(a) / 4.4]
    g = np.random.default_rng(4)
    onde = g.normal(size=(24, 3)) * (55 if R > .05 else 80)
    phase = g.uniform(0, 6.28, 24)
    bosse = np.sin(v @ onde.T + phase).sum(1) / 24 ** .5
    masse = v + d * (.0035 + long * (.86 + .05 * bosse))[:, None]
    tete = lambda z: (np.array([['Head', 'Hips', 'Hips', 'Hips']] * z, object), np.tile([1., 0, 0, 0], (z, 1)))
    niv = [s.lod(0), s.lod(1), s.lod(2)]
    no = lisse(normales(masse, tout), co, e, 1)
    no /= np.linalg.norm(no, axis=1, keepdims=True)
    P = fb.PLACE_POILS['crepu']
    L.append(fb.Morceau(nom, masse, no, fb.planche((uv * .94 + .03) * .5 + [0, .5], P), *tete(len(v)), niv))
    # Boucles : de petites cartes dressées, deux par racine, croisées.
    aire = np.linalg.norm(np.cross(masse[tout[:, 1]] - masse[tout[:, 0]], masse[tout[:, 2]] - masse[tout[:, 0]]), axis=1)
    for niveau, nombre in enumerate((1100, 620, 150)):
        c = g.choice(len(tout), nombre, p=aire / aire.sum())
        w = g.dirichlet([1, 1, 1], nombre)
        base = (masse[tout[c]] * w[..., None]).sum(1)
        axe = (no[tout[c]] * w[..., None]).sum(1) + g.normal(size=(nombre, 3)) * .22
        axe /= np.linalg.norm(axe, axis=1, keepdims=True)
        h = (np.clip((long[tout[c]] * w).sum(1), .003, 1) * (.20 if R > .05 else .30) + .0035) * g.uniform(.75, 1.35, nombre) * (1, 1.1, 1.7)[niveau]
        travers = np.cross(axe, g.normal(size=(nombre, 3)))
        travers /= np.linalg.norm(travers, axis=1, keepdims=True)
        autre = np.cross(axe, travers)
        V, N_, U, T = [], [], [], []
        case = g.integers(0, 3, nombre)
        for i in range(nombre):
            for t_ in ((travers[i], autre[i]) if niveau < 2 else (travers[i],)):
                o = len(V)
                b = base[i] - axe[i] * h[i] * .35
                l = h[i] * .75
                V += [b - t_ * l, b + t_ * l, b + t_ * l + axe[i] * h[i] * 1.35, b - t_ * l + axe[i] * h[i] * 1.35]
                N_ += [axe[i]] * 4
                x0, y0 = [(.5, .5), (0, 0), (.5, 0)][case[i]]
                U += [(x0 + .01, y0 + .01), (x0 + .49, y0 + .01), (x0 + .49, y0 + .49), (x0 + .01, y0 + .49)]
                T += [(o, o + 1, o + 2), (o, o + 2, o + 3)]
        vide = [np.zeros((0, 3), int)] * 3
        vide[niveau] = np.array(T)
        L.append(fb.Morceau(nom, np.array(V), np.array(N_), fb.planche(np.array(U), P), *tete(len(V)), vide))
    m = fb.serre(fb.colle(L, nom))
    # Même masque de crâne que la coiffure d'origine.
    import jeu
    masque = [('corps', jeu.morceau('tete/' + nom)['masques']['corps'][:len(jeu.morceau('f/corps')['v'])])]
    return fb.ecrit(fb.suivre(m, fb.peau(False)), dossier('tete/' + nom), masque)


def coque(nom):
    """De très loin, une coiffure n'est plus qu'une forme pleine : une enveloppe d'environ 200 triangles, tirée de ses points les plus éloignés du crâne."""
    import fabrique as fb
    import jeu
    import tresses
    a = jeu.morceau('tete/' + nom)
    P = a['v'][np.unique(a['niv'][1])]
    noms, os_, poids = a['os'], a['bi'][np.unique(a['niv'][1])], a['bw'][np.unique(a['niv'][1])]
    centre = tresses.TETE
    tours, rangs = 12, 9
    haut, bas = P[:, 1].max(), P[:, 1].min()
    Y = haut - (haut - bas) * np.linspace(0, 1, rangs) ** 1.1
    w = np.linspace(-np.pi, np.pi, tours + 1)
    angle, ray = np.arctan2(P[:, 0], P[:, 2] - centre[2]), np.hypot(P[:, 0], P[:, 2] - centre[2])
    R = np.zeros((rangs, tours + 1))
    pas = (haut - bas) / (rangs - 1)
    for i in range(rangs):
        for j in range(tours + 1):
            k = (np.abs(P[:, 1] - Y[i]) < pas * .8) & (np.cos(angle - w[j]) > np.cos(np.pi / tours * 1.1))
            # Devant, elle s'arrête au front : jamais sur les yeux.
            visage = np.cos(w[j]) > .45 and Y[i] < centre[1] + .045
            R[i, j] = np.quantile(ray[k], .85) if k.sum() > 2 and not visage else np.nan
    R[0] = np.nanmin(np.r_[R[0], .03]) * .6
    plein = ~np.isnan(R)
    R = np.where(plein, R, 0)
    v = np.c_[(np.sin(w) * R).ravel(), np.repeat(Y, tours + 1), (centre[2] + np.cos(w) * R).ravel()]
    T = [q for i in range(rangs - 1) for j in range(tours) for A in [i * (tours + 1) + j] if plein[i:i + 2, j:j + 2].all() for q in ((A, A + 1, A + tours + 2), (A, A + tours + 2, A + tours + 1))]
    T = np.array(T + [(j, j + 1, 0) for j in range(1, tours)])
    n = normales(v, T)
    if (n * (v - centre)).sum() < 0:
        T, n = T[:, ::-1], -n
    pres = np.linalg.norm(v[:, None] - P[None], axis=2).argmin(1)
    # Un point plein de la planche des cheveux crépus.
    uv = fb.planche(np.tile([.25, .75], (len(v), 1)), fb.PLACE_POILS['crepu'])
    m = fb.Morceau(nom, v, n, uv, np.array(noms, object)[os_[pres]], poids[pres] / poids[pres].sum(1, keepdims=True), [T, T, T])
    return fb.ecrit(fb.suivre(fb.serre(m), fb.peau(False)), dossier('coque/' + nom), [('corps', a['masques']['corps'][:len(jeu.morceau('f/corps')['v'])])] if 'corps' in a['masques'] else [])


def poils():
    """La planche des cheveux, avec des boucles, des sourcils et une barbe redessinés en poils fins."""
    image = np.asarray(Image.open(TEX + 'poils.png'), float) / 255
    o = np.dstack([image[..., 0], image[..., 3]])
    g = np.random.default_rng(12)
    T = 512

    def trace(q, points, largeur, clarte, force=1.):
        """Un poil, tracé point par point, effilé au bout."""
        for (x, y), l in zip(points, largeur):
            r = int(np.ceil(l + 1.5))
            x0, y0 = int(x) - r, int(y) - r
            x1, y1 = x0 + 2 * r + 1, y0 + 2 * r + 1
            a0, b0, a1, b1 = max(x0, 0), max(y0, 0), min(x1, q.shape[1]), min(y1, q.shape[0])
            if a1 <= a0 or b1 <= b0:
                continue
            Y, X = np.mgrid[b0:b1, a0:a1] + .5
            k = np.clip(l + .5 - np.hypot(X - x, Y - y), 0, 1) * force
            z = q[b0:b1, a0:a1]
            z[..., 0] = np.where(k > .4, clarte, z[..., 0])
            z[..., 1] = np.maximum(z[..., 1], k)

    # Sourcils : deux languettes dont la longueur suit le poil.
    q = np.zeros((T, T, 2))
    q[..., 0] = .55
    for x0 in (3, 96):
        u = (np.arange(x0, x0 + 90) - x0) / 90
        v = np.clip((np.arange(160, 304) - 160) / 144, 0, 1)
        fond = np.sin(np.pi * np.clip((v - .20) / .62, 0, 1)) ** .8
        q[160:304, x0:x0 + 90, 1] = fond[:, None] * .42
        for _ in range(46):
            x, a, b = x0 + g.uniform(1, 89), g.uniform(.12, .34), g.uniform(.66, .92)
            t = np.linspace(a, b, 60)
            c = g.uniform(-7, 7)
            trace(q, np.c_[x + c * (t - a) ** 2 * 2, 160 + 144 * t], .95 * np.sin(np.pi * np.linspace(.12, .98, 60)) ** .7, g.uniform(.45, .65), .9)
    met = lambda cle, a, taille: o.__setitem__((slice(int(cle[1] * 1024), int(cle[1] * 1024) + taille), slice(int(cle[0] * 1024), int(cle[0] * 1024) + taille)), a)
    met((1, 0), q, T)
    # Barbe : les trois rangées d'origine, de plus en plus fournies, en poils fins et souples.
    q = np.zeros((T, T, 2))
    q[..., 0] = .6
    for y0, y1, nombre in ((16, 148, 120), (164, 318, 250), (318, 488, 430)):
        for _ in range(nombre):
            x, a, b = g.uniform(4, 508), y0 + g.uniform(0, 34), y1 - g.uniform(0, 44)
            t = np.linspace(0, 1, 70)
            c, w = g.uniform(-16, 16), g.uniform(0, 6.28)
            trace(q, np.c_[x + c * t ** 2 + 4 * np.sin(t * 5 + w), a + (b - a) * t], 1.75 * (1 - t) ** .5 + .3, g.uniform(.45, .8), .96)
    met((1.5, 0), q, T)
    # Cheveux crépus : une surface pleine de boucles, puis trois touffes découpées.
    q = np.zeros((T, T, 2))
    q[..., 0] = .30
    q[:256, :256, 1] = 1

    def boucle(q, x, y, r, clarte, l=1.1):
        w, k = g.uniform(0, 6.28), g.choice([-1, 1])
        t = np.linspace(0, 1, 46)
        trace(q, np.c_[x + np.cos(w + k * t * 8.2) * r * (1 - .45 * t), y + np.sin(w + k * t * 8.2) * r * (1 - .45 * t)], np.full(46, l), clarte)
    plein = q[:256, :256].copy()
    for clarte in (.42, .55, .70, .86):
        for _ in range(420):
            boucle(plein, *g.uniform(0, 256, 2), g.uniform(3.2, 6.), clarte * g.uniform(.9, 1.1), .95)
    plein[..., 1] = 1
    q[:256, :256] = plein
    for x0, y0 in ((256, 256), (0, 256), (256, 0)):
        z = np.zeros((256, 256, 2))
        z[..., 0] = .55
        for i in range(150):
            # La planche est lue de bas en haut : la racine est en bas de la case.
            h = g.uniform(0, 1) ** 1.25
            x = 128 + g.normal() * (62 - 22 * h)
            boucle(z, np.clip(x, 16, 240), 244 - 222 * h, g.uniform(9, 17), g.uniform(.45, .95), 2.3)
        q[y0:y0 + 256, x0:x0 + 256] = z
    met((1.5, .5), q, T)
    a = (np.clip(o, 0, 1) * 255).round().astype('uint8')
    Image.fromarray(np.dstack([a[..., 0]] * 3 + [a[..., 1]]), 'RGBA').save(OUT + 'poils_soin.png', optimize=True)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(3, max_tasks_per_child=1) as x:
        for r in [x.submit(f, *a) for f, *a in ((peau, 'f'), (peau, 'h'), (chemise_h,), (robe_f,), (col,), (col, False), (mains, 'f'), (mains, 'h'), (afro, 'afro'), (afro, 'afro_court'), *((coque, n) for n in COQUES), (poils,), (soulier, ('h', 'male_shoe_low_white.001')), (soulier, ('f', 'shoe_low_white')), (pantalon, ('h', 'male_sportpants_grey', 'male_shoe_low_white.001')), (pantalon, ('f', 'sportwear_pants_granit', 'shoe_low_white')))]:
            r.result()
