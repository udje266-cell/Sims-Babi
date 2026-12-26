"""La gamme de voitures du jeu : une ligne par modèle. Mesures en mètres, inspirées de la catégorie, jamais d'un modèle précis.

    python -B Outils/blender/gamme.py              # tous les modèles
    python -B Outils/blender/gamme.py karite ravi  # seulement ceux-là

Écrit aussi `Resources/vehicules.txt`, que lit le jeu : identifiant, marque, nom, genre, couleurs.
"""
import os
import sys
from types import SimpleNamespace

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

BASE = dict(family='berline', wheelbase=2.70, front=.95, rear=.95, width=1.78, height=1.47, belt=.95, clearance=.19, wheel=.325, upright=0., back=0.,
            boxy=0., nose=0., lamp='amande', tail='large', grille='basse', rim='y', strip=True, bar=True, shiny=False, badge=.745, cladding=0, rails=False,
            steps=False, spare=False, panel=False, sign=False, kind='berline')
# Teintes : nom affiché, code.
WHITE, PEARL, SILVER, GREY, BLACK = ('Blanc', 'E9E8E2'), ('Nacre', 'DAD5C8'), ('Argent', 'A9AEB2'), ('Gris bitume', '4B4F54'), ('Noir', '101114')
RED, WINE, ORANGE, YELLOW = ('Rouge bissap', '780E13'), ('Bordeaux', '45101A'), ('Orange', 'C4521A'), ('Jaune mangue', 'D9A21C')
BLUE, NAVY, SKY = ('Bleu lagune', '1D4F86'), ('Bleu nuit', '14233F'), ('Bleu ciel', '6F9FBF')
GREEN, FOREST, OLIVE, TURQUOISE = ('Vert palmier', '1F5A3A'), ('Vert forêt', '1B3528'), ('Kaki', '5A5B3C'), ('Turquoise', '1F8C8C')
SAND, BRONZE, BROWN = ('Sable', 'B8A582'), ('Bronze', '6E563C'), ('Cacao', '3B2A20')


def model(id, brand, name, plate, colors, **more):
    return SimpleNamespace(**{**BASE, **more, 'id': id, 'brand': brand, 'name': name, 'plate': plate, 'colors': colors})


CARS = [
    model('karite', 'Tontonya', 'Karité', '0225 KR 01', [RED, WHITE, SILVER, GREY, BLACK, BLUE, SAND, GREEN]),
    model('ravi', 'Tontonya', 'Ravi', '1407 RV 01', [BLUE, WHITE, PEARL, GREY, BLACK, RED, FOREST], family='deux', kind='SUV', wheelbase=2.69, front=.93, rear=.98,
          width=1.85, height=1.69, belt=1.07, clearance=.25, wheel=.36, upright=.05, boxy=.05, nose=.05, lamp='fin', tail='coude', grille='nid', rim='cinq',
          strip=False, cladding=1, rails=True),
    model('hiluxe', 'Tontonya', 'Hiluxe', '3310 HL 01', [WHITE, SILVER, GREY, RED, BLACK, BRONZE, OLIVE], family='benne', kind='pick-up', wheelbase=3.08, front=1.0, rear=1.24,
          width=1.86, height=1.81, belt=1.16, clearance=.31, wheel=.385, upright=.10, boxy=.07, nose=.09, lamp='large', tail='carre', grille='bouclier', rim='six',
          strip=False, bar=False, cladding=1, steps=True),
    model('croise', 'Tontonya', 'Croisé', '7001 CR 01', [SAND, WHITE, BLACK, SILVER, OLIVE, WINE], family='deux', kind='4x4', wheelbase=2.85, front=.93, rear=1.10,
          width=1.96, height=1.89, belt=1.19, clearance=.30, wheel=.40, upright=.20, back=.10, boxy=.13, nose=.12, lamp='carre', tail='carre', grille='barres', rim='six',
          strip=False, bar=False, shiny=True, badge=.85, cladding=1, rails=True, steps=True),
    model('expresso', 'Soussouki', 'Expresso', '0912 XP 01', [ORANGE, WHITE, SILVER, GREY, SKY, YELLOW], family='deux', kind='citadine', wheelbase=2.38, front=.66, rear=.52,
          width=1.53, height=1.56, belt=.98, clearance=.21, wheel=.285, upright=.16, back=.04, boxy=.05, nose=.07, lamp='carre', tail='carre', grille='fente', rim='tole',
          strip=False, bar=False, cladding=1),
    model('souple', 'Soussouki', 'Souple', '2218 SP 01', [YELLOW, RED, WHITE, BLUE, SILVER, BLACK, TURQUOISE], family='deux', kind='compacte', wheelbase=2.45, front=.78, rear=.63,
          width=1.735, height=1.50, belt=.96, clearance=.18, wheel=.305, upright=.08, nose=.03, lamp='goutte', tail='haut', grille='sourire', rim='dix', strip=False, bar=False),
    model('desire', 'Soussouki', 'Désiré', '5540 DS 01', [WHITE, SILVER, GREY, RED, BLUE, BROWN], kind='berline', wheelbase=2.45, front=.78, rear=.765,
          width=1.735, height=1.52, belt=.97, clearance=.18, wheel=.30, upright=.05, nose=.03, lamp='large', tail='fin', grille='nid', rim='dix', strip=False, bar=False),
    model('desire_taxi', 'Soussouki', 'Désiré', '1960 TX 01', [ORANGE], kind='taxi', wheelbase=2.45, front=.78, rear=.765,
          width=1.735, height=1.52, belt=.97, clearance=.18, wheel=.30, upright=.05, nose=.03, lamp='large', tail='fin', grille='nid', rim='tole', strip=False, bar=False, sign=True),
    model('elantard', 'Yundemain', 'Élantard', '6183 EL 01', [SILVER, WHITE, BLACK, NAVY, WINE, GREY], kind='berline', wheelbase=2.72, front=.95, rear=1.04,
          width=1.825, height=1.43, belt=.93, clearance=.16, wheel=.33, lamp='biseau', tail='fin', grille='sourire', rim='lame', strip=True, shiny=True),
    model('toussotte', 'Yundemain', 'Toussotte', '4726 TS 01', [GREEN, WHITE, GREY, BLACK, ORANGE, SILVER], family='deux', kind='SUV', wheelbase=2.68, front=.90, rear=.94,
          width=1.865, height=1.65, belt=1.06, clearance=.23, wheel=.355, nose=.06, lamp='biseau', tail='fin', grille='bouclier', rim='lame', strip=False, badge=.80,
          cladding=1, rails=True),
    model('ceratee', 'Kiadi', 'Cératée', '8052 CE 01', [WINE, WHITE, SILVER, BLUE, BLACK, PEARL], kind='berline', wheelbase=2.70, front=.90, rear=1.04,
          width=1.80, height=1.44, belt=.94, clearance=.17, wheel=.325, lamp='fin', tail='coude', grille='fente', rim='cinq', strip=True),
    model('sportage', 'Kiadi', 'Sportagé', '9364 SG 01', [WHITE, GREY, RED, NAVY, BLACK, BRONZE], family='deux', kind='SUV', wheelbase=2.70, front=.92, rear=.90,
          width=1.86, height=1.64, belt=1.06, clearance=.22, wheel=.355, back=-.08, nose=.06, lamp='amande', tail='large', grille='nid', rim='y', strip=False, badge=.79,
          cladding=1, rails=True),
    model('klaxio', 'Repneau', 'Klaxio', '1175 KX 01', [TURQUOISE, WHITE, RED, GREY, ORANGE, BLACK], family='deux', kind='citadine', wheelbase=2.58, front=.83, rear=.64,
          width=1.77, height=1.44, belt=.94, clearance=.16, wheel=.315, lamp='large', tail='coude', grille='basse', rim='cinq', strip=False, bar=False),
    model('kangourou', 'Repneau', 'Kangourou', '3489 KG 01', [WHITE, SILVER, BLUE, YELLOW, RED], family='deux', kind='utilitaire', wheelbase=2.72, front=.86, rear=.84,
          width=1.83, height=1.83, belt=1.05, clearance=.20, wheel=.315, upright=.14, back=.16, boxy=.12, nose=.10, lamp='goutte', tail='carre', grille='fente', rim='tole',
          strip=False, bar=False, badge=.70, panel=True),
    model('sanshuile', 'Peujo', '2-Sans-Huile', '2080 SH 01', [BLUE, WHITE, YELLOW, BLACK, SILVER, WINE], family='deux', kind='citadine', wheelbase=2.54, front=.84, rear=.68,
          width=1.745, height=1.43, belt=.94, clearance=.16, wheel=.315, back=-.05, lamp='fin', tail='fin', grille='nid', rim='lame', strip=False),
    model('partenerf', 'Peujo', 'Partenerf', '6671 PN 01', [GREY, WHITE, SKY, RED, SILVER], family='deux', kind='utilitaire', wheelbase=2.78, front=.88, rear=.74,
          width=1.85, height=1.85, belt=1.08, clearance=.20, wheel=.32, upright=.14, back=.17, boxy=.12, nose=.10, lamp='large', tail='carre', grille='sourire', rim='tole',
          strip=False, bar=False, panel=True, cladding=1),
    model('elledeuxsans', 'Mitsoubliée', 'Elle-Deux-Sans', '2002 LS 01', [ORANGE, WHITE, SILVER, BLACK, NAVY, GREY], family='benne', kind='pick-up', wheelbase=3.0, front=.97, rear=1.26,
          width=1.82, height=1.78, belt=1.14, clearance=.30, wheel=.375, upright=.07, boxy=.05, nose=.08, lamp='biseau', tail='coude', grille='nid', rim='y',
          strip=False, bar=False, cladding=1),
    model('pasjero', 'Mitsoubliée', 'Pasjéro', '7718 PJ 01', [FOREST, WHITE, SILVER, BLACK, SAND, RED], family='deux', kind='4x4', wheelbase=2.78, front=.82, rear=1.0,
          width=1.89, height=1.87, belt=1.17, clearance=.29, wheel=.39, upright=.18, back=.12, boxy=.12, nose=.10, lamp='large', tail='haut', grille='barres', rim='dix',
          strip=False, bar=False, badge=.85, cladding=1, rails=True, steps=True, spare=True),
    model('classeeh', 'Mercidès', 'Classe Eh', '0001 EH 01', [BLACK, SILVER, WHITE, NAVY, GREY, WINE], kind='haut de gamme', wheelbase=2.94, front=.87, rear=1.12,
          width=1.86, height=1.46, belt=.95, clearance=.15, wheel=.345, lamp='goutte', tail='large', grille='bouclier', rim='lame', strip=False, shiny=True, badge=.80),
    model('serienoire', 'BMV', 'Série Noire', '0007 SN 01', [NAVY, BLACK, WHITE, GREY, RED, GREEN], kind='haut de gamme', wheelbase=2.90, front=.84, rear=1.08,
          width=1.85, height=1.44, belt=.94, clearance=.145, wheel=.345, lamp='biseau', tail='coude', grille='sourire', rim='y', strip=True, shiny=True),
]

BIKES = [
    model('cryptonne', 'Yamadja', 'Cryptonne', 'M 118 01', [RED, BLUE, BLACK, GREEN, YELLOW, WHITE], kind='moto'),
    model('aumax', 'Yamadja', 'Au Max', 'M 225 01', [NAVY, WHITE, RED, GREY, TURQUOISE, ORANGE], kind='scooter'),
]

# Ce que l'on croise dans la rue. Les tailles tiennent dans celles de `StreetModels`.
STREET = ('karite', 'ravi', 'expresso', 'souple', 'desire', 'toussotte', 'klaxio', 'kangourou', 'sanshuile', 'partenerf', 'sportage')
# Un seul modèle de taxi, quatre livrées : compteur, Cocody, Yopougon, Marcory.
TAXIS = {'taxi': ORANGE, 'woro': YELLOW, 'woro_bleu': BLUE, 'woro_vert': GREEN}


def catalogue():
    lines = ['# identifiant ; marque ; nom ; genre ; noms dans la rue ; couleurs. Écrit par Outils/blender/gamme.py']
    coats = lambda colors: ','.join(f'{name}={code}' for name, code in colors)
    for car in CARS + BIKES:
        if car.kind != 'taxi':
            street = 'voiture,voiture_b' if car.id in STREET else ''
            lines.append(';'.join((car.id, car.brand, car.name, car.kind, street, coats(car.colors))))
    lines += [f'{name};desire_taxi;;taxi;;{coats([color])}' for name, color in TAXIS.items()]
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'SimsBabi', 'Resources', 'vehicules.txt')
    open(path, 'w', encoding='utf-8').write('\n'.join(lines) + '\n')


if __name__ == '__main__':
    catalogue()
    import voiture
    wanted = sys.argv[1:]
    for car in CARS:
        if not wanted or car.id in wanted:
            voiture.produce(car)
