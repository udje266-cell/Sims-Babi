"""Génère les textures répétables du décor. Usage : python3 textures.py <dossier de sortie>"""
import os
import sys

import numpy as np
from PIL import Image

N = 256
rng = np.random.default_rng(7)


def noise(*octaves):
    """Bruit répétable : somme de grilles aléatoires interpolées, bords raccordés."""
    total = np.zeros((N, N))
    for cells, weight in octaves:
        grid = rng.uniform(-1, 1, (cells, cells))
        t = np.arange(N) * cells / N
        i = t.astype(int)
        f = t - i
        f = f * f * (3 - 2 * f)
        j = (i + 1) % cells
        a = grid[np.ix_(i, i)] * (1 - f)[:, None] + grid[np.ix_(j, i)] * f[:, None]
        b = grid[np.ix_(i, j)] * (1 - f)[:, None] + grid[np.ix_(j, j)] * f[:, None]
        total += weight * (a * (1 - f) + b * f)
    return total


def save(name, color, shade, tint=None):
    image = np.array(color, float) * (1 + shade[..., None])
    if tint is not None:
        image += tint
    Image.fromarray(np.clip(image, 0, 255).astype('u1')).save(os.path.join(sys.argv[1], name + '.png'), optimize=True)


def main():
    os.makedirs(sys.argv[1], exist_ok=True)
    y, x = np.mgrid[0:N, 0:N]

    # Carrelage : 2 x 2 carreaux, chacun d'un ton légèrement différent, joints sombres.
    tone = rng.uniform(-.03, .03, (2, 2))[y // 128, x // 128]
    edge = np.minimum(np.minimum(x % 128, 127 - x % 128), np.minimum(y % 128, 127 - y % 128))
    joint = np.where(edge < 2, -.28, np.where(edge < 4, .05, 0))
    save('carrelage', (226, 214, 196), tone + joint + noise((4, .03), (16, .02), (64, .015)))

    # Crépi blanc, teinté par la couleur du matériau.
    save('crepi', (243, 243, 243), noise((4, .025), (32, .02), (128, .03)))
    save('herbe', (104, 138, 62), noise((4, .1), (16, .1), (64, .16), (128, .2)),
         noise((8, 1.0))[..., None] * np.array([18, 4, -4]))
    save('laterite', (176, 104, 66), noise((3, .08), (12, .07), (48, .08), (128, .12)))
    save('bitume', (92, 92, 96), noise((3, .06), (16, .05), (128, .16)))
    paving = np.where((x % 128 < 3) | (y % 128 < 3), -.22, 0)
    save('trottoir', (178, 172, 162), paving + noise((4, .05), (32, .05), (128, .07)))
    save('eau', (52, 132, 158), noise((6, .08), (14, .08), (40, .05)))


main()
