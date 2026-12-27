"""La peau des enfants et des adolescents : celle des adultes, sans les ombres peintes autour des yeux, du nez et de la bouche.

Usage : python3 peau_jeune.py    (lit peau.png, écrit peau_jeune.png à côté, deux fois plus petite). Le teint moyen ne change pas.
"""
import os

import numpy as np
from PIL import Image

T = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/SimsBabi/Resources/Textures/Personnage/')
WIDTH, HEIGHT = 1024, 512


def spot(x, y, cx, cy, rx, ry):
    """1 au centre de l'ovale, 0 dehors, bord doux. En millièmes de l'image."""
    return np.clip(1.6 - 1.6 * np.hypot((x - cx) / rx, (y - cy) / ry), 0, 1)


skin = np.asarray(Image.open(T + 'peau.png').convert('RGB').resize((WIDTH, HEIGHT), Image.LANCZOS), float)
y, x = np.mgrid[0:HEIGHT, 0:WIDTH]
x, y = (x + .5) * 1000 / WIDTH, (y + .5) * 1000 / HEIGHT
tone = np.median(skin[(np.abs(x - 110) < 30) & (np.abs(y - 640) < 60)], axis=0)
flat = .85 * np.clip(3.5 - 3.5 * np.hypot((x - 250) / 235, (y - 565) / 395), 0, 1)
for cx, cy, rx, ry, kept in ((250, 688, 58, 62, .75), (250, 598, 32, 22, .7), (188, 482, 36, 46, .7), (311, 482, 36, 46, .7)):
    flat = flat * (1 - kept * spot(x, y, cx, cy, rx, ry))
# Le buste, toujours couvert, devient uni.
flat = np.maximum(flat, np.clip(4 - 4 * np.hypot((x - 625) / 100, (y - 230) / 180), 0, 1))
Image.fromarray((skin + (tone - skin) * flat[..., None]).round().astype('uint8')).save(T + 'peau_jeune.png', optimize=True)
