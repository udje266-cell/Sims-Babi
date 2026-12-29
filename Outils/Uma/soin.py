"""Personnages « Stylized Premium » : une peau peinte et des tissus à vrais plis.

Usage : UMA=<dossier d'UMA> python3 soin.py [dossier de sortie]
Écrit peau_soin_f.png et peau_soin_h.png (couleur, et brillance dans l'alpha), puis pour chaque vêtement de TENUES une couleur et un relief.
"""
import os, sys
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


def ovale(x, y, cx, cy, rx, ry, bord=1.6):
    return np.clip(bord - bord * np.hypot((x - cx) / rx, (y - cy) / ry), 0, 1)


def peau(sexe):
    femme = sexe == 'f'
    image = Image.open(TEX + 'peau.png').convert('RGB')
    brut = np.asarray(image, float) / 255
    doux = np.asarray(image.filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.GaussianBlur(1.2)), float) / 255
    lisse = np.asarray(image.filter(ImageFilter.MedianFilter(9)).filter(ImageFilter.GaussianBlur(9)), float) / 255
    y, x = np.mgrid[0:1024, 0:2048] + .5
    ton = np.array([.80, .535, .40])
    base = np.median(brut[(np.abs(x - 225) < 60) & (np.abs(y - 655) < 60)], axis=0)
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
        o = o * (1 + rose[..., None] * np.array([.07, -.02, -.02]) * (1 if femme else .35))
        o *= (1 - .10 * ovale(x, y, c(250), 760, 110, 75, 1.))[..., None]
        haut = ovale(x, y, c(215), 572, 90, 34, 1.)
        o *= (1 + .10 * haut)[..., None]
        brille += .30 * haut
        # Creux de la paupière, puis bord des cils : plus épais en haut et vers l'extérieur.
        cx, cy, rx, ry = c(126), 492, 44, 27
        u, v = (x - cx) / rx * s, (y - cy) / ry
        r = np.hypot(u, v)
        fard = np.exp(-((r - 1.45) / .42) ** 2) * np.clip(.5 - v * 1.4, 0, 1)
        o *= (1 - (.30 if femme else .16) * fard)[..., None]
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
    couleur = np.array([.56, .28, .235]) * (1 - bas) + np.array([.74, .38, .325]) * bas
    couleur = couleur * (1 + .10 * np.exp(-((y - 716) / 9) ** 2) * np.exp(-((x - 512) / 38) ** 2))[..., None]
    if not femme:
        couleur = couleur * .35 + ton * np.array([.80, .70, .70]) * .65
    k = levre[..., None] * .92
    o = o * (1 - k) + couleur * k
    ligne = np.exp(-((y - mi) / 2.6) ** 2) * (np.abs(x - 512) < 86) * np.clip((88 - np.abs(x - 512)) / 12, 0, 1)
    o *= (1 - .62 * ligne)[..., None]
    o *= (1 - .13 * ovale(x, y, 512, 762, 70, 18, 1.))[..., None]
    brille = brille * (1 - levre) + .85 * levre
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


def pantalon_h():
    P, m, h, nx, ny, f = relief('male_sportpants_grey', 'pantalon')
    v = np.full(P.shape[:2], .86) * trame(P, .06)
    x, y = P[..., 0], P[..., 1]
    v -= .20 * trait(y - y[m].max() + .045, .003)
    poche = (P[..., 5] > .1) * trait((np.abs(x) - .155) * .9 + (y - 1.0) * .35, .003) * (np.abs(y - 1.0) < .07)
    v -= .25 * poche
    ecrit('h_bas_6', np.dstack([v * f] * 3), m, nx, ny, f)


def robe_f():
    P, m, h, nx, ny, f = relief('dress_tennis_granit', 'robe')
    o = wax(P, C('12355b'), C('f2b01e'), C('d9344a'), C('f7f3e8'))
    o = np.dstack([flou(o[..., i], .6) for i in range(3)]) * trame(P, .03)[..., None]
    lis = trait(P[..., 1] - P[..., 1][m].min() - .02, .012)[..., None]
    o = o * (1 - lis) + C('f2b01e') * lis
    ecrit('f_haut_5', o * f[..., None] * .97, m, nx, ny, f)


def col():
    """Un vrai col de chemise, avec son pied et ses pointes, posé autour de l'encolure du tee-shirt."""
    import fabrique as fb
    m = fb.serre(fb.lire('male_tshirt_white', True))
    from formes import soude
    co, _ = soude(m.v, m.niv[0])
    t = co[m.niv[0]]
    aretes = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]])
    cle = np.sort(aretes, 1)
    u, i, k = np.unique(cle, axis=0, return_index=True, return_counts=True)
    bord = np.unique(cle[i[k == 1]])
    premier = np.array([np.nonzero(co == c)[0][0] for c in bord])
    q = premier[(m.v[premier, 1] > 1.45) & (np.abs(m.v[premier, 0]) < .16)]
    centre = np.array([0, m.v[q, 1].mean(), m.v[q, 2].mean()])
    a = np.arctan2(m.v[q, 0], m.v[q, 2] - centre[2])
    o = np.argsort(a)
    q, a = q[o], a[o]
    n = 40
    # Le col fait le tour depuis le devant : a = 0 est au milieu, où ses deux bouts se rejoignent presque.
    s = np.linspace(.035, 2 * np.pi - .035, n + 1)
    tour = lambda f: np.interp(np.mod(s + np.pi, 2 * np.pi) - np.pi, np.r_[a - 2 * np.pi, a, a + 2 * np.pi], np.tile(f, 3))
    base = np.stack([tour(m.v[q, j]) for j in range(3)], 1)
    # Le tee-shirt a une encolure large : la chemise, elle, serre le cou.
    dehors = np.c_[np.sin(s), np.zeros(n + 1), np.cos(s)]
    devant = np.clip(np.cos(s), 0, 1)
    cou = centre + np.c_[np.sin(s) * .068, np.zeros(n + 1), np.cos(s) * .070]
    cou[:, 1] = centre[1] + .024 - .046 * devant
    pointe = np.exp(-((np.minimum(s, 2 * np.pi - s) - .16) / .26) ** 2)
    rangs = [base - dehors * .004 + [0, -.004, 0], cou + dehors * .006 + [0, -.006, 0], cou + [0, .026, 0], cou + dehors * .007 + [0, .031, 0], cou + dehors * .014 + [0, .024, 0],
             None, None]
    # Les pointes s'écartent et descendent ; un liseré sombre détache le col de la chemise.
    sens = np.where(s < np.pi, 1, -1)
    ouvert = s + sens * .26 * pointe
    large = np.c_[np.sin(ouvert), np.zeros(n + 1), np.cos(ouvert)]
    for r, plus in ((5, 0), (6, .0022)):
        rangs[r] = cou + (large - dehors) * .07 + large * (.031 + .014 * pointe)[:, None] + np.c_[np.zeros(n + 1), -.016 - .052 * pointe - plus, np.zeros(n + 1)]
    v = np.concatenate(rangs)
    f = []
    for r in range(len(rangs) - 1):
        for j in range(n):
            A, B, C_, D = r * (n + 1) + j, r * (n + 1) + j + 1, (r + 1) * (n + 1) + j, (r + 1) * (n + 1) + j + 1
            f += [[A, B, D], [A, D, C_]]
    f = np.array(f)
    def normales(v, f):
        N_ = np.zeros_like(v)
        w = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
        for j in range(3):
            np.add.at(N_, f[:, j], w)
        return N_ / (np.linalg.norm(N_, axis=1, keepdims=True) + 1e-9)
    no = normales(v, f)
    if (no[3 * (n + 1):] * np.tile(dehors, (4, 1))).sum() < 0:
        f, no = f[:, ::-1], -no
    # Les deux faces : on voit l'intérieur du pied de col.
    v2, n2 = np.concatenate([v, v - no * .0012]), np.concatenate([no, -no])
    f2 = np.concatenate([f, f[:, ::-1] + len(v)])
    uv = np.full((len(v2), 2), [16 / N, 1 - 16 / N])
    uv[np.r_[6 * (n + 1):7 * (n + 1), 13 * (n + 1):14 * (n + 1)], 0] = 32 / N
    piece = fb.Morceau('col', v2, n2, uv, np.array([['Neck', 'Spine1', 'Hips', 'Hips']] * len(v2), object), np.tile([.45, .55, 0, 0], (len(v2), 1)), [f2, f2, f2])
    p = fb.peau(True)
    I, P = p.proches(v2, None)
    piece.formes = {g: (d[I] * P[..., None]).sum(1) for g, d in p.m.formes.items() if np.abs((d[I] * P[..., None]).sum(1)).max() > 4e-4}
    # Le bras gonflé ne doit pas pousser le col : seuls le cou et le buste comptent ici.
    return fb.ecrit(piece, OUT + 'col_soin.bytes'), len(q), centre


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(3) as x:
        for r in [x.submit(f, *a) for f, *a in ((peau, 'f'), (peau, 'h'), (chemise_h,), (pantalon_h,), (robe_f,), (col,))]:
            r.result()
