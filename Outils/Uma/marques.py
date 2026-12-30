"""Les marques de vêtements et de chaussures du jeu : noms et logos inventés, dessinés ici.

Niaké et Adidou (sport), La Langouste (polos), Balance Gars (rue), Louis Vitesse et Goudji (luxe),
Air Gourdon, Causette et Timbre-Lent (chaussures). La parodie est dans le nom : aucun logo réel n'est repris.
"""
import functools

import numpy as np
from PIL import Image, ImageDraw, ImageFont

X = 3


def feuille(w, h):
    i = Image.new('RGBA', (w * X, h * X), (0, 0, 0, 0))
    return i, ImageDraw.Draw(i)


def ecrit(i, texte, x, y, corps, teinte, penche=0., gras=2, large=1.):
    """Texte centré en x, y, épaissi, penché et étiré."""
    f = ImageFont.load_default(corps * X)
    g = gras * X
    a, b, c, d = f.getbbox(texte, stroke_width=g)
    m = corps * X
    t = Image.new('L', (c - a + 2 * m, d - b + m), 0)
    ImageDraw.Draw(t).text((m - a, m // 2 - b), texte, 255, f, stroke_width=g)
    t = t.transform(t.size, Image.AFFINE, (1, penche, -penche * t.height / 2, 0, 1, 0), Image.BICUBIC).resize((int(t.width * large), t.height), Image.LANCZOS)
    i.paste(Image.new('RGBA', t.size, teinte), (int(x * X - t.width / 2), int(y * X - t.height / 2)), t)


def niake():
    """Un éclair dans un losange, et le nom penché."""
    i, d = feuille(300, 170)
    n = (28, 28, 32, 255)
    d.polygon([(a * X, b * X) for a, b in ((150, 2), (214, 50), (150, 98), (86, 50))], n)
    d.polygon([(a * X, b * X) for a, b in ((164, 14), (126, 54), (147, 54), (136, 88), (176, 44), (154, 44))], (0, 0, 0, 0))
    # L'accent est tracé à la main : la police n'a pas de « É ».
    ecrit(i, 'NIAKE', 150, 138, 50, n, .22, 3, 1.12)
    d.polygon([(a * X, b * X) for a, b in ((222, 108), (232, 108), (244, 97), (231, 97))], n)
    return i


def adidou():
    """Deux vagues de la lagune au-dessus du nom."""
    i, d = feuille(300, 160)
    for k in (0, 1):
        x = np.linspace(60, 240, 80)
        y = 34 + 24 * k + 10 * np.sin((x - 60) / 180 * 4 * np.pi)
        d.line([(a * X, b * X) for a, b in zip(x, y)], (245, 240, 226, 255), 11 * X, joint='curve')
    ecrit(i, 'adidou', 150, 118, 60, (245, 240, 226, 255), 0, 3, 1.08)
    return i


def langouste():
    i, d = feuille(200, 200)
    r, o = (201, 62, 44, 255), (158, 40, 32, 255)
    for s in (-1, 1):
        x = lambda v: (100 + s * v) * X
        d.line([(x(8), 52 * X), (x(30), 22 * X), (x(58), 12 * X)], r, 4 * X, joint='curve')
        for k in range(4):
            y = 72 + 16 * k
            d.line([(x(14), y * X), (x(40), (y + 2) * X), (x(52), (y + 16) * X)], o, 5 * X, joint='curve')
    d.ellipse([78 * X, 40 * X, 122 * X, 100 * X], r)
    for k in range(5):
        w = 21 - 2.4 * k
        d.ellipse([(100 - w) * X, (90 + 14 * k) * X, (100 + w) * X, (112 + 14 * k) * X], r if k % 2 else o)
    d.polygon([(a * X, b * X) for a, b in ((100, 156), (72, 190), (90, 194), (100, 182), (110, 194), (128, 190))], r)
    for s in (-1, 1):
        d.ellipse([(100 + s * 11 - 4) * X, 48 * X, (100 + s * 11 + 4) * X, 56 * X], (25, 20, 20, 255))
    return i


def balance():
    """Une balance de marché, un plateau plus bas que l'autre."""
    i, d = feuille(360, 200)
    b, j = (246, 240, 228, 255), (242, 169, 41, 255)
    d.line([(180 * X, 14 * X), (180 * X, 92 * X)], b, 7 * X)
    d.line([(112 * X, 24 * X), (248 * X, 44 * X)], b, 7 * X)
    for x, y in ((112, 24), (248, 44)):
        d.line([((x - 26) * X, (y + 38) * X), (x * X, y * X), ((x + 26) * X, (y + 38) * X)], b, 3 * X)
        d.pieslice([(x - 32) * X, (y + 18) * X, (x + 32) * X, (y + 60) * X], 0, 180, j)
    d.rectangle([150 * X, 90 * X, 210 * X, 98 * X], b)
    ecrit(i, 'BALANCE', 180, 124, 42, b, 0, 3, 1.25)
    ecrit(i, 'GARS', 180, 168, 42, j, 0, 3, 1.25)
    return i


def goudji():
    """Un hexagone double et le nom espacé."""
    i, d = feuille(240, 240)
    for r, c in ((78, (123, 90, 58, 255)), (62, (216, 196, 160, 255)), (46, (38, 53, 47, 255)), (30, (216, 196, 160, 255)), (15, (184, 62, 44, 255))):
        d.polygon([((120 + r * np.sin(a)) * X, (88 + r * np.cos(a)) * X) for a in np.arange(6) * np.pi / 3], c)
    ecrit(i, 'GOUDJI', 120, 206, 38, (38, 53, 47, 255), 0, 1, 1.2)
    return i


def gourdon():
    """Une gourde ailée."""
    i, d = feuille(240, 200)
    n = (28, 28, 32, 255)
    d.ellipse([86 * X, 74 * X, 154 * X, 142 * X], n)
    d.ellipse([102 * X, 40 * X, 138 * X, 84 * X], n)
    d.rectangle([113 * X, 20 * X, 127 * X, 48 * X], n)
    for s in (-1, 1):
        for k in range(3):
            d.polygon([((120 + s * a) * X, b * X) for a, b in ((36, 78 + 16 * k), (112 - 14 * k, 52 + 22 * k), (104 - 14 * k, 70 + 20 * k), (38, 92 + 15 * k))], n)
    ecrit(i, 'AIR GOURDON', 120, 174, 30, n, 0, 2)
    return i


def mot(texte, teinte, corps=60, penche=0., gras=3):
    i, _ = feuille(420, 110)
    ecrit(i, texte, 210, 55, corps, teinte, penche, gras)
    return i


def huit():
    """Le numéro d'un maillot de quartier : aucun club, aucune fédération."""
    return mot('8', '#ffffff', 100, 0, 8)


def etoile():
    i, d = feuille(200, 200)
    P = [(100 + r * np.sin(k * np.pi / 5), 104 - r * np.cos(k * np.pi / 5)) for k in range(10) for r in [84 if k % 2 == 0 else 40]]
    d.polygon([(x * X, y * X) for x, y in P], '#f2b53a')
    return i


@functools.lru_cache(None)
def image(nom):
    """Le logo en couleurs, entre 0 et 1, transparence comprise."""
    i = {'niake': niake, 'adidou': adidou, 'langouste': langouste, 'balance': balance, 'goudji': goudji, 'gourdon': gourdon, 'huit': huit, 'etoile': etoile}[nom]()
    return np.asarray(i.resize((i.width // 2, i.height // 2), Image.LANCZOS), float) / 255


if __name__ == '__main__':
    import sys
    o = Image.new('RGB', (1800, 330), (150, 160, 150))
    x = 10
    for f in (niake, adidou, langouste, balance, goudji):
        i = f()
        i = i.resize((i.width // 2, i.height // 2), Image.LANCZOS)
        o.paste(i, (x, 10), i)
        x += i.width + 10
    o.save(sys.argv[1])
