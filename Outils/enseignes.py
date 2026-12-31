"""Dessine la palette de couleurs du décor et la planche d'enseignes.

Usage : python3 enseignes.py   (depuis n'importe où)
Les couleurs viennent de Paint.cs. Les noms sont des clins d'œil : ne jamais y mettre une vraie marque ni son logo.
"""
import os
import re

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'SimsBabi')
TEXTURES = os.path.join(ROOT, 'Resources', 'Textures')
FONT = os.path.join(ROOT, 'Resources', 'Police', 'Baloo2.ttf')
SIZE = 2048

# identifiant : (largeur, hauteur, fond, bordure, [(texte, couleur, part de la hauteur)])
W, K, Y, R = '#ffffff', '#20232a', '#ffd23c', '#d32f2f'
SIGNS = {
    # Yopougon
    'maquis_tchin': (512, 128, '#b3261e', Y, [('MAQUIS LE TCHIN-TCHIN', Y, .5), ('Poisson braisé · Poulet · Boisson fraîche', W, .28)]),
    'bar_duchesse': (512, 128, '#5b2a86', '#ff9de2', [('LA DUCHESSE', '#ffd6f3', .55), ('Grand bar climatisé dehors', Y, .28)]),
    'garba_50': (512, 128, '#f5c52e', '#1f3563', [('GARBA 50 DEGRÉS', '#1f3563', .55), ('Thon chaud, piment fort', R, .3)]),
    'garba_choco': (512, 128, '#0f7a4f', W, [('GARBA CHOCO', W, .55), ('Viens affamé, repars lourd', Y, .28)]),
    'garba_deluxe': (512, 128, '#1f3563', Y, [('GARBADROME DELUXE', Y, .5), ('Ici on mange assis', W, .3)]),
    'galaxie_yop': (512, 128, '#7a4a9c', None, [('GALAXIE YOP', W, .8)]),
    # Kiosques
    'mandarine': (384, 96, '#3e9b4f', None, [('MANDARINE', W, .58), ('Pressé jusqu’à la dernière unité', Y, .28)]),
    'atn': (384, 96, '#7a4a9c', None, [('ATN', W, .6), ('Restez en ligne. Longtemps.', '#f0e3c4', .28)]),
    'bouj': (384, 96, '#1f8a8c', None, [('BOUJ', W, .6), ('On bouge. Le réseau aussi.', '#f2e36b', .28)]),
    'vague': (384, 96, '#e5765f', None, [('LA VAGUE', W, .6), ('Ton argent va et vient', '#1f3563', .28)]),
    'coiffure': (384, 96, '#7a4a9c', None, [('COIFFURE BELLE-GO', Y, .6)]),
    'cafe': (384, 96, '#cc2f2f', None, [('CAFÉ · PAIN · OMELETTE', W, .52)]),
    'journaux': (384, 96, '#1f3563', None, [('JOURNAUX · TITROLOGIE', W, .52)]),
    # Abobo
    'gare_gbakas': (512, 128, '#1f8a8c', W, [('GARE DES GBAKAS', W, .55), ('Adjamé ! Adjamé ! Y a deux places !', Y, .28)]),
    'abobo_joie': (512, 128, '#ffffff', '#3e9b4f', [('ABOBO LA JOIE', '#ee7a22', .8)]),
    'mairie_abobo': (512, 128, '#ffffff', None, [('MAIRIE D’ABOBO', '#1f3563', .7)]),
    'marche_abobo': (512, 128, '#d9541e', W, [('MARCHÉ DE LA MAIRIE', W, .55), ('Prix d’ami, même sans amis', Y, .28)]),
    'maquis_rondpoint': (512, 128, '#23603a', Y, [('MAQUIS LE TOURNE-EN-ROND', W, .45), ('Entrée libre, sortie difficile', Y, .28)]),
    # Adjamé
    'forum': (512, 128, '#1f8a8c', None, [('FOROUM DES MARCHÉS', W, .62)]),
    'marche_adjame': (512, 128, '#cc2f2f', W, [('BIENVENUE AU MARCHÉ', W, .52), ('Serre bien ton sac', Y, .32)]),
    'gare_adjame': (512, 128, '#1f3563', Y, [('GARE ROUTIÈRE', Y, .55), ('Bouaké · Daloa · Korhogo · Man', W, .3)]),
    'utbe': (384, 96, '#ffffff', '#3e9b4f', [('UTBÉ VOYAGES', '#23603a', .66)]),
    # Attécoubé
    'gare_lagunaire': (512, 128, '#2f6fbe', W, [('GARE LAGUNAIRE', W, .6), ('Plateau · Treichville', Y, .28)]),
    'sotraki': (384, 96, '#3e9b4f', W, [('SOTRAKI', W, .8)]),
    'maquis_lagune': (512, 128, '#1f8a8c', W, [('VUE SUR LAGUNE', W, .58), ('Carpe braisée du jour', Y, .3)]),
    # Cocody
    'hotel_ivoiro': (512, 128, '#fbf8ef', None, [('HÔTEL IVOIRO', '#a8742f', .8)]),
    'allocodrome': (512, 128, '#f5c52e', '#d9541e', [('ALLOKODROME', '#8e2a2a', .62), ('Alloco · Poisson · Poulet braisé', '#23603a', .28)]),
    'universite': (512, 128, '#cfc4b0', None, [('UNIVERSITÉ DE KOKODY', '#1f3563', .55)]),
    # Plateau
    'piramyde': (512, 128, '#24262a', None, [('LA PIRAMYDE', '#ef5b5b', .85)]),
    'banque': (512, 128, '#ffffff', None, [('BANQUE BICICLI', '#cc2f2f', .6), ('Votre argent roule', '#55585d', .28)]),
    'cathedrale': (512, 128, '#ffffff', '#2f6fbe', [('CATHÉDRALE', '#1f3563', .6), ('Messes : 6 h 30 · 9 h · 18 h', '#55585d', .28)]),
    # Treichville
    'marche_treich': (512, 128, '#d59a45', None, [('MARCHÉ DE TREICHVILLE', W, .58)]),
    'le_12_bar': (512, 128, '#1f3563', '#ff6a1a', [('LE 12 BAR', '#ff9a4a', .6), ('Zouglou en direct le samedi', W, .28)]),
    'rue_12': (512, 128, '#1f3563', W, [('RUE 12', W, .8)]),
    'palais_kulture': (512, 128, '#1f3563', None, [('PALAIS DE LA KULTURE', Y, .6)]),
    # Marcory
    'cap_sous': (512, 128, '#1f8a8c', None, [('CAP SOUS', W, .9)]),
    'la_plasse': (512, 128, '#cc2f2f', None, [('LA PLASSE', W, .9)]),
    'resto_cedre': (512, 128, '#23603a', '#f0e3c4', [('LE CÈDRE BLEU', W, .58), ('Grillades · Chawarma · Pizza', '#f2e36b', .28)]),
    'bao_bar': (512, 128, '#24262a', '#ee7a22', [('LE BAO-BAR', '#ff9a4a', .7)]),
    'boulangerie': (512, 128, '#f0e3c4', '#a8742f', [('LA BAGUETTE MAGIQUE', '#8e4a1e', .5), ('Boulangerie · Pâtisserie', '#8e4a1e', .28)]),
    'petroleo': (384, 96, '#ffffff', None, [('PÉTROLÉO', R, .8)]),
    'totalement_vide': (384, 96, '#ffffff', None, [('TOTALEMENT VIDE', '#1f3fa8', .52), ('Plus pour longtemps', '#d9541e', .3)]),
    'oryxygene': (384, 96, '#ffffff', None, [('ORYXYGÈNE', '#23803f', .56), ('Respire, fais le plein', '#55585d', .3)]),
    'coquillage': (384, 96, '#ffffff', None, [('COQUILLAGE', '#d9541e', .56), ('Chez nous, ça roule', '#1f3563', .3)]),
    # Koumassi
    'marche_koumassi': (512, 128, '#d9541e', None, [('GRAND MARCHÉ DE KOUMASSI', W, .5)]),
    'djassa': (512, 128, '#1f3563', '#f5c52e', [('LE DJASSA', Y, .6), ('Neuf, presque neuf, réparé', W, .28)]),
    'place_espoir': (512, 128, '#ffffff', None, [('PLACE DE L’ESPOIR', '#3e9b4f', .66)]),
    'menuiserie': (384, 96, '#a8742f', W, [('MENUISERIE BOIS D’OR', W, .54)]),
    'tapisserie': (384, 96, '#8e2a2a', W, [('SALONS SUR MESURE', Y, .58)]),
    # Port-Bouët
    'phare': (512, 128, '#ffffff', '#cc2f2f', [('PHARE DE PORT-BOUËT', '#1f3563', .54), ('Baignade dangereuse : grosses vagues', R, .28)]),
    'poisson_braise': (512, 128, '#2f6fbe', W, [('CHEZ TANTIE FLORA', W, .54), ('Poisson braisé à toute heure', Y, .3)]),
    'pieds_eau': (512, 128, '#f5c52e', '#1f8a8c', [('LES PIEDS DANS L’EAU', '#1f3563', .52), ('Maquis de plage', '#1f8a8c', .32)]),
    # Bingerville
    'palais_gouv': (512, 128, '#f0e3c4', None, [('PALAIS DU GOUVERNEUR', '#6e4628', .56)]),
    'jardin': (512, 128, '#23603a', '#ee7a22', [('JARDIN BOTANIQUE', W, .58), ('Ne pas cueillir, même pour elle', Y, .28)]),
    # Ponts et échangeurs
    'pont_1': (512, 128, '#1f3563', W, [('PREMIER PONT', W, .56), ('Plateau – Treichville', Y, .3)]),
    'pont_2': (512, 128, '#1f3563', W, [('DEUXIÈME PONT', W, .56), ('Plateau – Treichville', Y, .3)]),
    'pont_3': (512, 128, '#1f3563', W, [('TROISIÈME PONT', W, .56), ('Marcory – Riviera', Y, .3)]),
    'pont_4': (512, 128, '#1f3563', W, [('QUATRIÈME PONT', W, .56), ('Yopougon – Plateau', Y, .3)]),
    'amitie': (384, 96, '#ffffff', '#cc2f2f', [('ÉCHANGEUR DE L’AMITIÉ', '#1f3563', .56)]),
    'echangeur': (384, 96, '#1f3563', W, [('ÉCHANGEUR DE MARCORY', W, .5), ('Trois niveaux, un seul bouchon', Y, .3)]),
    'grand_carrefour': (384, 96, '#1f3563', W, [('GRAND CARREFOUR', W, .56), ('Koumassi', Y, .3)]),
    'akwabaa': (384, 96, '#ee7a22', W, [('AKWABAA !', W, .6), ('Bonne arrivée', '#1f3563', .3)]),
    'peage': (384, 96, '#1f3563', W, [('PÉAGE', Y, .8)]),
    'travaux': (384, 96, '#f5c52e', K, [('TRAVAUX : COURAGE !', K, .54)]),
    'tunnel': (384, 96, '#1f3563', W, [('TUNNEL D’ABOBO', W, .6)]),
    'pont_autoroute': (384, 96, '#1f3563', W, [('AUTOROUTE DU NORD', W, .56)]),
    'pont_marche': (384, 96, '#1f3563', W, [('VIADUC DU MARCHÉ', W, .56)]),
    # Affiches
    'pub_mandarine': (512, 256, '#3e9b4f', None, [('MANDARINE TÉLÉCOM', W, .24), ('Ça capte', Y, .32), ('presque partout !', W, .24)]),
    'pub_vague': (512, 256, '#e5765f', None, [('LA VAGUE', W, .36), ('Envoie l’argent,', '#1f3563', .22), ('la famille est déjà au courant.', '#1f3563', .2)]),
    'pub_choko': (512, 256, '#5a2d16', '#f5c52e', [('CHOKO BABI', Y, .38), ('Le cacao est d’ici,', W, .22), ('le plaisir aussi.', W, .22)]),
    'pub_avion': (512, 256, '#1f8a8c', W, [('AIR BABI', W, .4), ('Paris, Dakar, Dubaï…', Y, .22), ('et retour pour la fête.', W, .22)]),
}


def palette():
    colors = re.findall(r'(\w+), // ([0-9A-F]{6})', open(os.path.join(ROOT, 'Scripts', 'Game', 'Paint.cs'), encoding='utf8').read())
    image = Image.new('RGB', (256, 256))
    for i, (_, color) in enumerate(colors):
        image.paste('#' + color, (i % 8 * 32, i // 8 * 32, i % 8 * 32 + 32, i // 8 * 32 + 32))
    image.save(os.path.join(TEXTURES, 'palette.png'), optimize=True)


def draw(sign):
    width, height, back, border, lines = sign
    image = Image.new('RGB', (width, height), back)
    pen = ImageDraw.Draw(image)
    if border:
        pen.rectangle([4, 4, width - 5, height - 5], outline=border, width=5)
    room = height * .9 / sum(line[2] for line in lines) if sum(line[2] for line in lines) > .9 else height
    y = (height - sum(line[2] for line in lines) * room) / 2
    for text, color, part in lines:
        size = int(part * room * 1.05)
        while True:
            font = ImageFont.truetype(FONT, size)
            box = pen.textbbox((0, 0), text, font=font)
            if box[2] - box[0] <= width - 32:
                break
            size -= 1
        # Centré sur la hauteur des capitales, pour ignorer accents et jambages.
        caps = pen.textbbox((0, 0), 'H', font=font)
        middle = y + part * room / 2
        pen.text(((width - box[2] - box[0]) / 2, middle - (caps[1] + caps[3]) / 2), text, color, font)
        y += part * room
    return image


def main():
    palette()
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
    board.crop((0, 0, SIZE, SIZE)).quantize(256, dither=Image.Dither.NONE).save(os.path.join(TEXTURES, 'enseignes.png'), optimize=True)
    with open(os.path.join(TEXTURES, 'enseignes_plan.txt'), 'w', encoding='utf8') as f:
        f.write('\n'.join(plan) + '\n')
    print(len(plan), 'enseignes, hauteur utilisée', y + row)


if __name__ == '__main__':
    main()
