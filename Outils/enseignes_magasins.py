"""Dessine la planche d'enseignes des magasins : les comptoirs et services des centres (« bt_ »), et le nom des supermarchés vu de l'intérieur (« int_ »).

Usage : python3 enseignes_magasins.py   (depuis n'importe où)
Les noms viennent de commerces.txt et de grandes_surfaces.txt. Même règle que enseignes.py : jamais une vraie marque.
"""
import os

from PIL import Image

from enseignes import ROOT, SIZE, TEXTURES, W, K, Y, R, draw

N = '#1f3563'
# Le panneau d'entrée de chaque commune.
WELCOMES = [
    ('yopougon', 'À YOPOUGON', 'La fête a ses horaires'),
    ('abobo', 'À ABOBO', 'Le grand monde, au complet'),
    ('adjame', 'À ADJAMÉ', 'Tiens bien ton sac'),
    ('attecoube', 'À ATTÉCOUBÉ', 'Vue sur la lagune'),
    ('plateau', 'AU PLATEAU', 'La cravate est facultative'),
    ('cocody', 'À COCODY', 'Ensemble, mais de loin'),
    ('treichville', 'À TREICHVILLE', 'On dort plus tard'),
    ('marcory', 'À MARCORY', 'Un maquis tous les dix pas'),
    ('koumassi', 'À KOUMASSI', 'Le raccourci est bouché'),
    ('port-bouet', 'À PORT-BOUËT', 'La mer est au bout'),
    ('bingerville', 'À BINGERVILLE', 'Ici, il fait frais'),
]
# rayon ou service : fond, lettres, slogan, couleur du slogan
FRONTS = {
    'burger': ('#ee7a22', Y, 'Petit roi, grosse faim', W), 'kebab': ('#23603a', Y, 'Trop bon pour être vrai', W), 'pizza': (R, W, 'Le four est droit, promis', Y),
    'poulet_frit': (Y, R, 'Il court encore', K), 'tacos': ('#0f7a4f', W, 'Ça arrive', Y), 'cafe_salon': ('#6e4628', '#f0e3c4', 'Assieds-toi quand même', W),
    'glaces': ('#f7c6d3', '#8e2a5a', 'Vanille ? Mangue ? Vanille ?', N), 'chocolats': ('#4a2a18', '#f0c67a', 'Le cacao rentre à la maison', W),
    'parfums': (K, '#e8c98a', 'Ça se sent', W), 'coiffeur': ('#7a4a9c', W, 'Le reste, on ne garantit pas', Y), 'livres': ('#d59a45', K, 'Livres, sons et gros bruits', W),
    'jouets': ('#2f6fbe', Y, 'La cloche ne sonne pas', W), 'accessoires': ('#1f8a8c', W, 'Tu m’entends, là ?', Y), 'bijoux': ('#24262a', '#f2e36b', 'Ça brille, ça pique', W),
    'lunettes': (W, N, 'De près, de loin, de travers', R), 'pharma': (W, '#3e9b4f', 'Ça passe toujours', N), 'soins': ('#a9d6be', '#23603a', 'Assieds-toi, ça va aller', N),
    'sport': (N, W, 'Aujourd’hui on se repose', Y), 'maison': ('#2f6fbe', W, 'Grand choix, gros camion', Y), 'cinema': (N, W, 'Le grand écran, sans se vanter', Y),
    'arcade': ('#5b2a86', '#f2e36b', 'Encore une partie', W), 'manege': ('#e5765f', W, 'Ça tourne, ça tourne', Y), 'kiabien': ('#1f8a8c', W, 'Bien habillé, bien vu', Y),
    'm_vivres': ('#3e9b4f', W, 'Goûte d’abord', Y), 'm_epices': ('#d9541e', Y, 'Ça pique, on prévient', W), 'm_viande': (R, W, 'L’os est offert', Y),
    'm_poisson': ('#2f6fbe', W, 'Il dormait ce matin', Y), 'm_pagnes': ('#e5a12a', N, 'Six yards, zéro patience', R), 'm_ustensiles': ('#55585d', W, 'Fondue à la main', Y),
    'm_beaute': ('#f0e3c4', '#6e4628', 'La peau dit merci', '#23603a'), 'm_perles': ('#5b2a86', Y, 'Enfilées une par une', W), 'm_masques': ('#6e4628', '#f0c67a', 'Ils te regardent aussi', W),
    'friperie_adj': ('#23603a', Y, 'Premier choix, deuxième vie', W),
    'hugo': (K, W, 'Le stage est payé en costumes', '#e8c98a'),
}
SERVICES = {
    'banque': ('BANQUE DU DÉCOUVERT', '#23603a', W, 'Votre argent, nos frais', Y), 'pressing': ('PRESSING PAS PRESSÉ', '#8cc4e2', N, 'Prêt jeudi', N),
    'assurance': ('ASSURANCE PEUT-ÊTRE', '#8e2a2a', W, 'On verra', Y), 'voyage': ('VOYAGES SANS RETARD', '#1f8a8c', W, 'Ou presque', Y),
    'animalerie': ('GÉNÉRAL CABRI', '#86b045', K, 'Croquettes et conseils', W), 'parking': ('ACCÈS PARKING', '#55585d', Y, 'Retiens ta place', W),
}
# Fond et lettres des supermarchés, comme sur leur façade.
STORES = {
    'super_eux': (W, '#2f6fbe'), 'hyper_eux': (W, '#2f6fbe'), 'cash_eux': (W, '#1f8a8c'), 'oh_champ': (W, R), 'mon_oh_champ': (W, R), 'rond_point_hyper': (N, W), 'rond_point_marche': (R, W),
    'super_echo': (Y, N), 'casse_noix': ('#23603a', W), 'sokosse': ('#d9541e', W), 'cash_sans_coeur': (R, Y), 'leader_prise': (R, W), 'cite_deja': ('#7a4a9c', W), 'cest_dici': ('#3e9b4f', W),
    'king_cache': (K, Y), 'bon_pris': ('#ee7a22', W), 'hyper_hate': ('#3e9b4f', Y), 'hyper_hate_plateau': ('#3e9b4f', Y),
}


def rows(name):
    for line in open(os.path.join(ROOT, 'Resources', name), encoding='utf8'):
        if line[0] != '#' and ';' in line:
            yield line.strip().split(';')


def upper(text):
    return text.upper().replace("'", '’')


# Les stations-service. Pétroléo est sur la première planche.
STATIONS = {
    'totalement_vide': (384, 96, '#ffffff', None, [('TOTALEMENT VIDE', '#1f3fa8', .52), ('Plus pour longtemps', '#d9541e', .3)]),
    'oryxygene': (384, 96, '#ffffff', None, [('ORYXYGÈNE', '#23803f', .56), ('Respire, fais le plein', '#55585d', .3)]),
    'coquillage': (384, 96, '#ffffff', None, [('COQUILLAGE', '#d9541e', .56), ('Chez nous, ça roule', '#1f3563', .3)]),
}


def signs():
    names = {part[1]: part[2] for part in rows('commerces.txt') if part[0] in ('comptoir', 'magasin')}
    looks = {part[0]: part[2] for part in rows('grandes_surfaces.txt')}
    found = dict(STATIONS)
    for key, (back, letters, slogan, second) in FRONTS.items():
        found['bt_' + key] = (384, 96, back, None, [(upper(names[key]), letters, .55), (slogan, second, .28)])
    for key, (name, back, letters, slogan, second) in SERVICES.items():
        found['bt_' + key] = (384, 96, back, None, [(name, letters, .5), (slogan, second, .28)])
    for part in rows('commerces.txt'):
        if part[0] == 'enseigne':
            back, letters = STORES[part[1]]
            found['int_' + part[1]] = (512, 128, back, letters, [(upper(looks[part[1]]), letters, .7)])
    for town, name, joke in WELCOMES:
        found['bienvenue_' + town] = (384, 96, '#1f6b4a', W, [('BIENVENUE ' + name, W, .52), (joke, Y, .3)])
    return found


def main():
    board = Image.new('RGB', (SIZE, SIZE), '#808080')
    x = y = row = 0
    plan = []
    found = signs()
    for name, sign in sorted(found.items(), key=lambda item: (-item[1][1], -item[1][0], item[0])):
        image = draw(sign)
        if x + image.width > SIZE:
            x, y, row = 0, y + row, 0
        board.paste(image, (x, y))
        # Un pixel de marge évite que la voisine déborde.
        plan.append('%s %.6f %.6f %.6f %.6f' % (name, (x + 1) / SIZE, 1 - (y + image.height - 1) / SIZE, (image.width - 2) / SIZE, (image.height - 2) / SIZE))
        x, row = x + image.width, max(row, image.height)
    assert y + row <= SIZE, 'planche pleine'
    board.quantize(256, dither=Image.Dither.NONE).save(os.path.join(TEXTURES, 'enseignes_magasins.png'), optimize=True)
    with open(os.path.join(TEXTURES, 'enseignes_magasins_plan.txt'), 'w', encoding='utf8') as file:
        file.write('\n'.join(plan) + '\n')
    print(len(found), 'enseignes,', y + row, 'pixels de haut')


if __name__ == '__main__':
    main()
