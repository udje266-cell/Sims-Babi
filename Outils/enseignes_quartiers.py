"""Dessine la planche d'enseignes des quartiers et des cités (Core/Quarters.cs) : leurs noms, leurs maquis et le panneau « À vendre ».

Usage : python3 enseignes_quartiers.py   (depuis n'importe où)
Même règle que enseignes.py : jamais une vraie marque, ni le vrai nom d'une cité.
"""
import os
import re

from PIL import Image

from enseignes import ROOT, SIZE, TEXTURES, W, K, Y, R, draw

# Une couleur par commune, pour s'y retrouver.
COLORS = {
    'abobo': '#d9541e', 'adjame': '#cc2f2f', 'attecoube': '#2f6fbe', 'bingerville': '#23603a', 'cocody': '#0f7a4f', 'koumassi': '#a8742f', 'marcory': '#1f8a8c',
    'plateau': '#1f3563', 'port-bouet': '#2f6fbe', 'treichville': '#5b2a86', 'yopougon': '#b3261e',
}
SIGNS = {
    'a_vendre': (512, 128, Y, R, [('À VENDRE', R, .62), ('Voir UrImmobilier', K, .28)]),
    'a_louer': (512, 128, '#1f3563', W, [('À LOUER', W, .62), ('Clés remises tout de suite', Y, .28)]),
    'maquis_coude': (512, 128, '#b3261e', Y, [('LE COUDE-À-COUDE', Y, .52), ('Deux tables, vingt amis', W, .3)]),
    'maquis_virage': (512, 128, '#1f3563', Y, [('LE DERNIER VIRAGE', Y, .52), ('Après, il n’y a plus rien', W, .3)]),
    'maquis_manguier': (512, 128, '#23603a', W, [('SOUS LE MANGUIER', W, .52), ('Attention à la tête', Y, .3)]),
    'maquis_pause': (512, 128, '#7a4a9c', W, [('LA PAUSE-KPAKPATO', W, .52), ('On sait tout, on dit le reste', Y, .3)]),
    'garba_minute': (512, 128, Y, '#1f3563', [('GARBA MINUTE', '#1f3563', .55), ('La minute dure un quart d’heure', R, .28)]),
    'garba_voisin': (512, 128, '#ee7a22', W, [('CHEZ LE VOISIN', W, .55), ('Garba chaud, nouvelles fraîches', '#1f3563', .28)]),
    'garba_tonton': (512, 128, '#0f7a4f', Y, [('GARBA DU TONTON', Y, .55), ('Le piment, c’est pour toi', W, .3)]),
}


def places():
    """Les lignes de Quarters.cs : commune, nom court, nom."""
    text = open(os.path.join(ROOT, 'Scripts', 'Core', 'Quarters.cs'), encoding='utf8').read()
    return re.findall(r'"([a-z-]+)\|([A-Za-z0-9-]+)\|([^|"]+)\|', text)


def main():
    for commune, short, name in places():
        color, title = COLORS[commune], name.upper().replace("'", '’')
        sign = (512, 128, '#f0e3c4', color, [(title, color, .62)]) if short[0].isupper() else (340, 85, color, W, [(title, W, .7)])
        SIGNS[f'lieu_{commune}_{short.lower()}'] = sign
    board = Image.new('RGB', (SIZE, SIZE), '#808080')
    x = y = row = 0
    plan = []
    for name, sign in sorted(SIGNS.items(), key=lambda item: (-item[1][1], -item[1][0], item[0])):
        image = draw(sign)
        if x + image.width > SIZE:
            x, y, row = 0, y + row, 0
        board.paste(image, (x, y))
        # Un pixel de marge évite que la voisine déborde.
        plan.append('%s %.6f %.6f %.6f %.6f' % (name, (x + 1) / SIZE, 1 - (y + image.height - 1) / SIZE, (image.width - 2) / SIZE, (image.height - 2) / SIZE))
        x, row = x + image.width, max(row, image.height)
    assert y + row <= SIZE, 'planche pleine'
    board.quantize(256, dither=Image.Dither.NONE).save(os.path.join(TEXTURES, 'enseignes_quartiers.png'), optimize=True)
    with open(os.path.join(TEXTURES, 'enseignes_quartiers_plan.txt'), 'w', encoding='utf8') as file:
        file.write('\n'.join(plan) + '\n')
    print(len(SIGNS), 'enseignes,', y + row, 'pixels de haut')


if __name__ == '__main__':
    main()
