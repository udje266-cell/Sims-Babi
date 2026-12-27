"""Dessine les textures des sols et des toits de l'éditeur de maison. Une image couvre un mètre et se répète sans raccord visible.

Usage : python3 textures_maison.py [nom ...]
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

Z = 256
SORTIE = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'SimsBabi', 'Resources', 'Textures')
hasard = np.random.default_rng(7)


def enregistre(nom, image):
    Image.fromarray(np.clip(image, 0, 255).astype('uint8')).save(os.path.join(SORTIE, nom + '.png'), optimize=True)


def grain(force, flou=1.0):
    """Un bruit adouci par Fourier, donc sans couture d'un bord à l'autre."""
    bruit = hasard.normal(0, 1, (Z, Z))
    spectre = np.fft.fft2(bruit)
    f = np.fft.fftfreq(Z)[:, None] ** 2 + np.fft.fftfreq(Z)[None] ** 2
    doux = np.real(np.fft.ifft2(spectre * np.exp(-f * (np.pi * flou) ** 2 * 2)))
    return (doux / doux.std() * force)[..., None]


def granito():
    grand = Image.new('RGB', (Z * 3, Z * 3), (222, 212, 196))
    d = ImageDraw.Draw(grand)
    teintes = [(168, 142, 118), (244, 238, 226), (120, 112, 106), (196, 150, 120), (150, 158, 150), (206, 196, 180)]
    for _ in range(330):
        x, y, r = hasard.uniform(0, Z), hasard.uniform(0, Z), hasard.uniform(1.5, 7)
        angles = np.sort(hasard.uniform(0, 2 * np.pi, 6))
        rayon = hasard.uniform(0.6, 1.2, 6) * r
        teinte = teintes[hasard.integers(len(teintes))]
        for i in range(3):
            for j in range(3):
                d.polygon([(x + i * Z + c * np.cos(a), y + j * Z + c * np.sin(a)) for a, c in zip(angles, rayon)], fill=teinte)
    image = np.asarray(grand.filter(ImageFilter.GaussianBlur(0.6)).crop((Z, Z, 2 * Z, 2 * Z))).astype(float) + grain(2)
    # Les dalles d'un mètre se devinent à peine.
    image[:2] *= 0.86
    image[:, :2] *= 0.86
    return image


def carreaux_bleus():
    n = Z // 2
    y, x = (np.mgrid[0:n, 0:n] + 0.5) / n - 0.5
    r = np.hypot(x, y)
    image = np.full((n, n, 3), (238, 232, 218.0))
    bleu, clair = np.array((44, 92, 138.0)), np.array((132, 176, 200.0))
    coins = np.minimum.reduce([np.hypot(np.abs(x) - 0.5, np.abs(y) - 0.5)])
    image[(coins < 0.34)] = clair
    image[(coins < 0.27)] = (238, 232, 218)
    image[(coins < 0.19)] = bleu
    petale = 0.3 * np.abs(np.cos(2 * np.arctan2(y, x)))
    image[r < petale + 0.03] = bleu
    image[r < petale - 0.05] = clair
    image[r < 0.06] = (222, 170, 78)
    image[:2] = image[-1:] = (190, 184, 172)
    image[:, :2] = image[:, -1:] = (190, 184, 172)
    return np.tile(image, (2, 2, 1)) + grain(3, 1.5)


def terre_cuite():
    image = np.zeros((Z, Z, 3))
    n = Z // 4
    for i in range(4):
        for j in range(4):
            image[i * n:(i + 1) * n, j * n:(j + 1) * n] = np.array((190, 104, 72)) * hasard.uniform(0.88, 1.1)
    image += grain(5, 4)
    joint = np.arange(Z) % n
    image[joint < 3] = (150, 118, 96)
    image[:, joint < 3] = (150, 118, 96)
    return image + grain(2)


def parquet():
    image = np.zeros((Z, Z, 3))
    lames = 8
    h = Z // lames
    x = np.arange(Z)
    for i in range(lames):
        coupe = int(hasard.integers(Z))
        for debut, long in ((coupe, Z // 2 + 20), (coupe + Z // 2 + 20, Z // 2 - 20)):
            teinte = np.array((178, 124, 76)) * hasard.uniform(0.84, 1.14)
            veines = sum(np.sin(2 * np.pi * (k * np.arange(h)[:, None] / h + hasard.uniform() + 0.6 * np.sin(2 * np.pi * x / Z + k))) for k in (2, 3, 5)) * 3
            colonnes = (debut + np.arange(long)) % Z
            image[i * h:(i + 1) * h, colonnes] = teinte + veines[:, colonnes, None]
            image[i * h:(i + 1) * h, debut % Z] = (104, 70, 42)
        image[i * h] = (104, 70, 42)
    return image + grain(3, 1)


def marbre():
    """Une dalle blanche d'un mètre, veinée de gris, avec un joint fin."""
    y, x = np.mgrid[0:Z, 0:Z] / Z
    image = np.full((Z, Z, 3), (240, 238, 234.0)) + grain(3, 14)
    trouble = grain(1, 9)[..., 0]
    for pente, decalage, force in ((1, 0.12, 34), (1, 0.58, 20), (2, 0.35, 15)):
        distance = np.abs((x + pente * y + decalage + 0.05 * trouble) % 1 - 0.5)
        image -= (np.exp(-(distance / 0.012) ** 2) * force + np.exp(-(distance / 0.07) ** 2) * force * 0.3)[..., None] * (0.9, 0.95, 1.0)
    image[:2] = image[:, :2] = (206, 203, 198)
    return image


def vinyle():
    """Lames grises, façon bois vieilli."""
    gris = parquet().mean(axis=2, keepdims=True)
    return 176 + (gris - gris.mean()) * 0.9 * np.array((1.0, 0.98, 0.95))


def moquette():
    y, x = np.mgrid[0:Z, 0:Z]
    boucles = 9 * np.sin(2 * np.pi * x / 8) * np.sin(2 * np.pi * y / 8)
    return np.array((168, 158, 146.0)) + boucles[..., None] + grain(9, 0.8) + grain(5, 12)


def grands_carreaux():
    """Deux carreaux par mètre, gris clair et lisses."""
    image = np.zeros((Z, Z, 3))
    n = Z // 2
    for i in range(2):
        for j in range(2):
            image[i * n:(i + 1) * n, j * n:(j + 1) * n] = np.array((206, 205, 201)) * hasard.uniform(0.97, 1.02)
    image += grain(5, 16) + grain(1.5)
    joint = np.arange(Z) % n
    image[joint < 2] = image[:, joint < 2] = (168, 166, 161)
    return image


def damier():
    image = np.zeros((Z, Z, 3))
    n = Z // 2
    for i in range(2):
        for j in range(2):
            image[i * n:(i + 1) * n, j * n:(j + 1) * n] = (240, 238, 232) if (i + j) % 2 else (38, 38, 42)
    return image + grain(5, 12)


def beton_cire():
    return np.array((178, 172, 163.0)) + grain(9, 22) + grain(4, 6) + grain(1.5)


def chevrons():
    """Des lames en point de Hongrie : quatre colonnes par mètre, qui montent puis descendent."""
    y, x = np.mgrid[0:Z, 0:Z]
    n = Z // 4
    colonne, dans = x // n, x % n
    pente = np.where(colonne % 2 == 0, dans, n - 1 - dans)
    hauteur = (y + pente) % Z
    lame, bord = hauteur // (Z // 8), hauteur % (Z // 8)
    teintes = hasard.uniform(0.84, 1.12, (8, 4))[lame, colonne]
    image = np.array((186, 136, 88))[None, None] * teintes[..., None] + (4 * np.sin(2 * np.pi * bord / 9))[..., None]
    image[(bord < 2) | (dans < 1)] = (112, 78, 48)
    return image + grain(3, 1)


def marbre_noir():
    """Le même dessin que le marbre blanc, veiné de blanc et d'or."""
    veines = (marbre().mean(axis=2) - 236).clip(-60, 0) / -60
    image = np.array((30, 30, 34.0))[None, None] + veines[..., None] * np.array((190, 176, 140)) + grain(2, 12)
    image[:2] = image[:, :2] = (16, 16, 18)
    return image


def tole():
    """Les ondes montent le long de la pente ; un recouvrement tous les mètres."""
    onde = np.sin(2 * np.pi * 9 * np.arange(Z) / Z)
    image = np.tile((206 + 40 * onde)[None, :, None], (Z, 1, 3)) + grain(3, 2)
    image[:4] *= 0.72
    image[4:7] *= 1.06
    return image


def tuiles():
    rangs, n = 4, Z // 4
    y, x = np.mgrid[0:n, 0:n] / n
    creux = np.abs(np.sin(np.pi * x))
    bas = 1 - 0.42 * np.exp(-((y - 0.02) / 0.09) ** 2)
    motif = (150 + 100 * creux) * bas
    image = np.zeros((Z, Z, 3))
    for i in range(rangs):
        for j in range(4):
            image[i * n:(i + 1) * n, j * n:(j + 1) * n] = motif[..., None] * hasard.uniform(0.88, 1.06)
    return image + grain(4, 2)


if __name__ == '__main__':
    choix = sys.argv[1:]
    for dessin in (granito, carreaux_bleus, terre_cuite, parquet, tole, tuiles, marbre, vinyle, moquette, grands_carreaux, damier, beton_cire, chevrons, marbre_noir):
        if not choix or dessin.__name__ in choix: enregistre(dessin.__name__, dessin())
