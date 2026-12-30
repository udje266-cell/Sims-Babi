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
            steps=False, spare=False, panel=False, sign=False, kind='berline',
            # Prestige, voir `prestige.py` : retouche de la cage, vivacité des plis, prises d'air, aileron, échappements (x, y, rayon), sellerie, pneus.
            sculpt='', sharp=1., intake='', scoop='', vent='', wing='', exhaust=(), trim={}, low=1., tread=(1., 1.), caliper=False, louver=False, plate_y=(.30, .42), name_x=.34, name_y=.62, name_wide=.32, tail_ring=9., tail_edge=.012,
            ambulance=False, crane=False, prestige=False, nostril='', canopy=False, corner=2)
# Teintes : nom affiché, code.
WHITE, PEARL, SILVER, GREY, BLACK = ('Blanc', 'E9E8E2'), ('Nacre', 'DAD5C8'), ('Argent', 'A9AEB2'), ('Gris bitume', '4B4F54'), ('Noir', '101114')
RED, WINE, ORANGE, YELLOW = ('Rouge bissap', '780E13'), ('Bordeaux', '45101A'), ('Orange', 'C4521A'), ('Jaune mangue', 'D9A21C')
BLUE, NAVY, SKY = ('Bleu lagune', '1D4F86'), ('Bleu nuit', '14233F'), ('Bleu ciel', '6F9FBF')
GREEN, FOREST, OLIVE, TURQUOISE = ('Vert palmier', '1F5A3A'), ('Vert forêt', '1B3528'), ('Kaki', '5A5B3C'), ('Turquoise', '1F8C8C')
SCARLET, ELECTRIC, SMOKE, CREAM = ('Rouge piment', 'B3120F'), ('Bleu électrique', '1746B0'), ('Gris fumée', '3C3F45'), ('Crème', 'DCD3B8')
LIME, PURPLE, LAVA, PAPAYA = ('Vert citron', '7FB81E'), ('Violet aubergine', '3D1A5B'), ('Orange braise', 'D0410F'), ('Papaye', 'E8731A')
RACING, MANGO, MATT = ('Vert bouteille', '123B2A'), ('Or mangue', 'E0A81A'), ('Noir mat', '1A1B1D')
SAND, BRONZE, BROWN = ('Sable', 'B8A582'), ('Bronze', '6E563C'), ('Cacao', '3B2A20')


def model(id, brand, name, plate, colors, **more):
    return SimpleNamespace(**{**BASE, **more, 'id': id, 'brand': brand, 'name': name, 'plate': plate, 'colors': colors})


def luxury(*names, **more):
    return model(*names, prestige=True, **more)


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
    model('ambulance', 'Kiadi', 'Ambulance', '0185 SA 01', [WHITE], family='deux', kind='secours', wheelbase=3.20, front=.92, rear=1.24,
          width=1.96, height=2.24, belt=1.24, clearance=.24, wheel=.35, upright=.16, back=.17, boxy=.12, nose=.12, lamp='large', tail='carre', grille='fente', rim='tole',
          strip=False, bar=False, badge=.80, panel=True, cladding=1, ambulance=True, trim={'or': ('1B4F9C', 0, .4)}),
    model('depanneuse', 'Tontonya', 'Dépanneuse', '0024 DP 01', [YELLOW], family='benne', kind='secours', wheelbase=3.08, front=1.0, rear=1.24,
          width=1.86, height=1.81, belt=1.16, clearance=.31, wheel=.385, upright=.10, boxy=.07, nose=.09, lamp='large', tail='carre', grille='barres', rim='tole',
          strip=False, bar=False, cladding=1, steps=True, crane=True),
]

LUXURY = [
    luxury('testarouillee', 'Ferraille', 'Testa-Rouillée', '0458 TR 01', [SCARLET, YELLOW, BLACK, WHITE, SILVER, ELECTRIC, SMOKE], family='tendue', kind='supercar',
          wheelbase=2.65, front=.98, rear=.90, width=1.98, height=1.17, belt=.80, clearance=.11, wheel=.36, lamp='lame', tail='jumeaux', grille='gueule', rim='etoile', strip=False, bar=False,
          badge=.60, intake='levre', scoop='ouie', vent='nid', exhaust=((.30, .32, .045), (.42, .32, .045)), low=1.13, tread=(1.15, 1.4), caliper=True,
          louver=True, trim={'tissu': ('7A2A17', 0, .6), 'orange': ('E3B31C', 0, .35)}, name_x=.22, name_y=.735, name_wide=.27, tail_edge=.024, nostril='narines'),
    luxury('aventadort', 'Lembourbini', 'Aventa-Dort', '0063 AD 01', [LIME, MANGO, BLACK, WHITE, PURPLE, SMOKE, LAVA, ELECTRIC], family='coin', kind='supercar', corner=0,
          wheelbase=2.70, front=1.02, rear=.92, width=2.04, height=1.12, belt=.80, clearance=.105, wheel=.35, lamp='eclair', tail='fleche', grille='becs', rim='fourche', strip=False, bar=False,
          badge=.53, plate_y=(.25, .56), intake='crocs', scoop='coin', vent='large', wing='haut', exhaust=((.09, .36, .055),), low=1.14, tread=(1.15, 1.5), caliper=True, louver=True,
          trim={'tissu': ('2A2B2E', 0, .9), 'orange': ('D8531B', 0, .35), 'jante': ('26282B', .7, .35), 'beige': ('8E9296', 0, .8)}, name_x=.19, name_y=.80, name_wide=.23, tail_edge=.016),
    luxury('septvains', 'McLarmes', 'Sept-Vains', '0720 SV 01', [PAPAYA, WHITE, ELECTRIC, SMOKE, BLACK, SILVER, TURQUOISE], family='goutte', kind='supercar',
          wheelbase=2.64, front=.96, rear=.82, width=1.95, height=1.20, belt=.80, clearance=.11, wheel=.355, lamp='larme', tail='ruban', grille='levre', rim='mono', strip=False, bar=False,
          badge=.60, canopy=True, intake='larme', scoop='virgule', vent='nid', exhaust=((.20, .66, .05),), low=1.13, tread=(1.1, 1.35), caliper=True,
          trim={'tissu': ('3A3C40', 0, .95), 'orange': ('E8731A', 0, .35), 'jante': ('55595E', .8, .3), 'beige': ('D07A2C', 0, .8)}, name_x=.44, name_y=.825, name_wide=.26, tail_edge=.008),
    luxury('neufsansonze', 'Porchiche', 'Neuf-Sans-Onze', '0911 NS 01', [CREAM, SCARLET, BLACK, SILVER, RACING, NAVY, YELLOW], family='arriere', kind='coupé sport',
          wheelbase=2.45, front=1.0, rear=1.08, width=1.88, height=1.30, belt=.88, clearance=.13, wheel=.35, lamp='bille', tail='ruban', grille='accent', rim='cinq_fer', strip=False, bar=False,
          badge=.70, sculpt='hanches', intake='', scoop='', vent='fente', wing='bequet', exhaust=((.40, .29, .045), (.52, .29, .045)), low=1.10, tread=(1.1, 1.35), caliper=True,
          trim={'tissu': ('5B3A26', 0, .7), 'orange': ('B3120F', 0, .35)}, name_x=.36, name_y=.56, name_wide=.32, tail_edge=.008),
    luxury('dbrouille', 'Astique-Matin', 'Dé-Brouille', '0011 DB 01', [RACING, SILVER, BLACK, NAVY, WINE, WHITE, BRONZE], family='gt', kind='grand tourisme',
          wheelbase=2.81, front=.90, rear=1.03, width=1.95, height=1.29, belt=.88, clearance=.13, wheel=.36, lamp='amande_gt', tail='virgule', grille='cloche', rim='persan', strip=False, bar=False,
          shiny=True, badge=.735, sculpt='hanches', intake='', scoop='branchie', vent='', wing='bequet', exhaust=((.46, .30, .05),), low=1.12, tread=(1.1, 1.3), caliper=True,
          trim={'tissu': ('8A5A33', 0, .6), 'orange': ('C9A227', .3, .35)}, name_x=.24, name_y=.76, name_wide=.30, tail_ring=.035),
    luxury('fantoche', 'Roule-Roi', 'Fantoche', '0001 RR 01', [BLACK, PEARL, NAVY, WINE, SILVER, FOREST], kind='grande berline',
          wheelbase=3.45, front=.90, rear=1.25, width=2.0, height=1.63, belt=1.07, clearance=.17, wheel=.40, upright=.12, boxy=.05, nose=.10, lamp='bandeau', tail='colonne', grille='portail', rim='soleil',
          strip=False, bar=False, shiny=True, badge=.90, caliper=False, low=1.08, tread=(1.05, 1.05), exhaust=((.55, .32, .045),),
          trim={'tissu': ('E3DACB', 0, .7), 'beige': ('EFE8DA', 0, .8), 'tableau': ('4A2E1C', 0, .35), 'moquette': ('2A2724', 0, 1)}),
    luxury('bientaillee', 'Bentlente', 'Bien-Taillée', '0088 BT 01', [RACING, BLACK, PEARL, SILVER, BRONZE, NAVY, WINE], family='deux', kind='SUV de prestige',
          wheelbase=2.99, front=.90, rear=1.22, width=2.0, height=1.72, belt=1.08, clearance=.22, wheel=.39, upright=.03, boxy=.05, nose=.08, lamp='quatre', tail='ovale', grille='tamis', rim='persan',
          strip=False, bar=False, shiny=True, badge=.86, rails=True, caliper=True, low=1.10, tread=(1.1, 1.1), exhaust=((.50, .32, .055),),
          trim={'tissu': ('6B2F1E', 0, .6), 'beige': ('C9B595', 0, .8), 'tableau': ('3A2517', 0, .4), 'orange': ('2B2D30', .3, .4)}),
    luxury('classegbe', 'Mercidès', 'Classe Gbê', '0063 GB 01', [MATT, WHITE, SILVER, OLIVE, NAVY, SCARLET, SAND], family='cube', corner=1, kind='4x4 de prestige',
          wheelbase=2.89, front=.80, rear=.98, width=1.98, height=1.97, belt=1.22, clearance=.27, wheel=.42, lamp='rond', tail='bloc', grille='persienne',
          rim='bloc', strip=False, bar=False, shiny=True, badge=.695, steps=True, spare=True, caliper=True, low=1.08, tread=(1.15, 1.15),
          trim={'tissu': ('8C1F1A', 0, .6), 'orange': ('B3120F', 0, .35), 'jante': ('1E2023', .7, .35)}),
]

BIKES = [
    model('cryptonne', 'Yamadja', 'Cryptonne', 'M 118 01', [RED, BLUE, BLACK, GREEN, YELLOW, WHITE], kind='moto'),
    model('aumax', 'Yamadja', 'Au Max', 'M 225 01', [NAVY, WHITE, RED, GREY, TURQUOISE, ORANGE], kind='scooter'),
]

# Ce que l'on croise dans la rue. Les tailles tiennent dans celles de `StreetModels`.
STREET = ('karite', 'ravi', 'expresso', 'souple', 'desire', 'toussotte', 'klaxio', 'kangourou', 'sanshuile', 'partenerf', 'sportage')
# Les voitures de prestige ne passent que sous le nom « voiture_chic », gardé par `Decor.cs` pour Cocody et le Plateau.
# Un seul modèle de taxi, quatre livrées : compteur, Cocody, Yopougon, Marcory.
TAXIS = {'taxi': ORANGE, 'woro': YELLOW, 'woro_bleu': BLUE, 'woro_vert': GREEN}


def catalogue():
    lines = ['# identifiant ; marque ; nom ; genre ; noms dans la rue ; couleurs. Écrit par Outils/blender/gamme.py']
    coats = lambda colors: ','.join(f'{name}={code}' for name, code in colors)
    for car in CARS + LUXURY + BIKES:
        if car.kind not in ('taxi', 'secours'):
            street = 'voiture,voiture_b' if car.id in STREET else 'voiture_chic' if car in LUXURY else ''
            lines.append(';'.join((car.id, car.brand, car.name, car.kind, street, coats(car.colors))))
    lines += [f'{name};desire_taxi;;taxi;;{coats([color])}' for name, color in TAXIS.items()]
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'SimsBabi', 'Resources', 'vehicules.txt')
    open(path, 'w', encoding='utf-8').write('\n'.join(lines) + '\n')


if __name__ == '__main__':
    catalogue()
    import voiture
    wanted = sys.argv[1:]
    for car in CARS + LUXURY:
        if not wanted or car.id in wanted:
            voiture.produce(car)
