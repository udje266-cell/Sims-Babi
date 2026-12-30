"""Génère les sols du style « Stylized Premium » : une couleur et un relief par sol, 4 m de côté, bords raccordés.

    python3 sols.py ../Assets/SimsBabi/Resources/Textures/Sols

Relief : rouge et vert = pente de la surface, bleu = poli (ce qui brille en lumière rasante).
"""
import os
import sys

import numpy as np
from PIL import Image

N, METERS = 1024, 4.
rng = np.random.default_rng(11)
y, x = np.mgrid[0:N, 0:N]


def noise(*octaves):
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


def save(name, color, height, polish):
    """height en millimètres."""
    folder = sys.argv[1]
    os.makedirs(folder, exist_ok=True)
    Image.fromarray(np.clip(color, 0, 255).astype('u1')).save(os.path.join(folder, name + '.png'), optimize=True)
    pixel = METERS * 1000 / N
    slope_x = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / (2 * pixel)
    slope_y = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / (2 * pixel)
    # L'image se lit de haut en bas, la texture de bas en haut.
    relief = np.stack([.5 - slope_x / 2, .5 + slope_y / 2, polish], -1)
    Image.fromarray(np.clip(relief * 255, 0, 255).astype('u1')).save(os.path.join(folder, name + '_relief.png'), optimize=True)


def slabs(wide, tall, shift):
    """Dalles en quinconce : numéro de chaque dalle et distance au joint, en mètres."""
    u, v = x * METERS / N, y * METERS / N
    row = np.floor(v / tall).astype(int)
    u = (u + (row % 2) * shift) % METERS
    column = np.floor(u / wide).astype(int)
    edge = np.minimum(np.minimum(u % wide, wide - u % wide), np.minimum(v % tall, tall - v % tall))
    return row * 64 + column, edge


def speckle(amount):
    """Grains du granit : des points clairs et sombres, plus que du flou."""
    grains = noise((512, 1.), (256, .7))
    return amount * np.sign(grains) * np.abs(grains) ** 1.6


def granite(color, number, edge, spread, warm):
    """spread : écart de ton d'une dalle à l'autre ; warm : écart de teinte."""
    tone = rng.uniform(-spread, spread, 4096)[number]
    tint = rng.uniform(-warm, warm, 4096)[number][..., None] * np.array([1., .2, -1.])
    joint = np.clip(1 - (edge - .004) / .004, 0, 1)
    shade = 1 + tone + speckle(.075) + noise((8, .02), (24, .02)) - .1 * np.clip(1 - edge / .035, 0, 1)
    image = np.array(color, float) * shade[..., None] + tint
    return image * (1 - .42 * joint[..., None]), joint


def main():
    # Trottoir : dalles de granit clair d'un mètre sur cinquante.
    number, edge = slabs(1., .5, .5)
    color, joint = granite((186, 180, 169), number, edge, .05, 3)
    lift = rng.uniform(-.6, .6, 4096)[number]
    save('dalles', color, 3.5 * np.clip(edge / .014, 0, 1) + lift + .25 * speckle(1.), (.42 + rng.uniform(-.1, .1, 4096)[number]) * (1 - joint))

    # Parvis : grandes dalles crème, prises dans une trame de granit bronze.
    number, edge = slabs(1., 1., 0.)
    pale, joint = granite((206, 197, 180), number, edge, .035, 3)
    band = np.minimum(np.minimum(x, N - 1 - x), np.minimum(y, N - 1 - y)) * METERS / N
    dark, _ = granite((112, 100, 87), number, np.full((N, N), 1.), .03, 3)
    is_dark = (band < .16)[..., None]
    seam = np.clip(1 - np.abs(band - .16) / .006, 0, 1)
    color = np.where(is_dark, dark, pale) * (1 - .4 * seam[..., None])
    groove = np.where(band < .16, 1., np.clip(edge / .014, 0, 1)) * (1 - seam)
    save('parvis', color, 3. * groove + .15 * speckle(1.), np.where(band < .16, .75, .6 * (1 - joint)))

    # Bitume : gravillons serrés, un peu usés.
    stones = noise((512, 1.), (340, .8), (128, .3))
    worn = noise((3, .5), (9, .5))
    shade = 1 + .11 * stones + .06 * worn
    save('bitume', np.array((84, 85, 90), float) * shade[..., None], 1.5 * stones, np.clip(.16 + .08 * worn, 0, 1))

    # Gazon : brins serrés, bandes de tonte à peine visibles, quelques touffes plus claires.
    blades = noise((512, 1.), (340, .8), (200, .5))
    tufts = noise((9, .5), (28, .5))
    mown = np.sin(x * 2 * np.pi * 2 / N)
    shade = 1 + .16 * blades + .1 * tufts + .035 * mown
    color = np.array([86., 104., 62.]) * shade[..., None] + np.array([16., 8., 0.]) * np.clip(tufts, 0, 1)[..., None]
    save('gazon', color, 2.2 * blades + 3 * tufts, np.full((N, N), .04))


def outside():
    """Les sols des autres communes : terre rouge, sable et planches. Tirés à part, pour ne pas changer les premiers."""
    global rng
    rng = np.random.default_rng(23)

    # Latérite : terre rouge tassée, traces de passage plus claires, cailloux semés.
    dust = noise((512, 1.), (300, .7), (120, .5))
    beaten = noise((5, .6), (11, .6), (23, .45))
    pebbles = np.clip(noise((190, 1.), (110, .5)) - .78, 0, 1) * 4
    shade = 1 + .075 * dust + .04 * beaten
    color = np.array([171., 101., 66.]) * shade[..., None] + np.array([26., 22., 18.]) * np.clip(beaten, 0, 1)[..., None] * .45 + np.array([34., 26., 20.]) * np.clip(pebbles, 0, 1)[..., None]
    save('laterite', color, 1.6 * dust + 5 * beaten + 7 * np.clip(pebbles, 0, 1), np.full((N, N), .03))

    # Sable : grains fins et rides couchées par le vent.
    grains = noise((512, 1.), (400, .8))
    bend = noise((4, 1.), (9, .5))
    ripple = np.sin(2 * np.pi * (y * 14 / N + .55 * bend))
    shade = 1 + .05 * grains + .035 * ripple + .04 * bend
    save('sable', np.array([226., 201., 156.]) * shade[..., None], .9 * grains + 3.2 * ripple, np.full((N, N), .05))

    # Planches d'un ponton : du bois grisé, un vide sombre entre deux lames.
    count = 20
    v = y * count / N
    board = np.floor(v).astype(int)
    side = np.minimum(v % 1, 1 - v % 1) * METERS / count
    grain = noise((8, .4), (200, .5))
    vein = np.sin(2 * np.pi * (v * 3 + rng.uniform(0, 1, count)[board] + .5 * noise((6, 1.), (13, .5))))
    tone = rng.uniform(-.10, .10, count)[board]
    gap = np.clip(1 - side / .006, 0, 1)
    color = np.array([150., 122., 94.]) * (1 + tone + .06 * vein + .06 * grain)[..., None] * (1 - .75 * gap)[..., None]
    save('planches', color, .5 * vein + 5 * np.clip(side / .010, 0, 1), np.full((N, N), .10))


main()
outside()
