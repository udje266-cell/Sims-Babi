"""Les blocs autour des centres commerciaux, à leur vraie place : les rues sont tirées toutes seules de l'extrait OpenStreetMap.

Chaque bloc : le point relevé (latitude, longitude), et ses centres avec leurs coordonnées. Sources : Docs/COMMERCES.md.
Pour chaque sens, l'outil garde les deux ou trois rues les plus longues et les plus importantes, à leur vraie distance.
"""
import json
import math
import os

N = None
# id : extrait, lieu, habitat, sol, centres (clé de grandes_surfaces.txt, latitude, longitude)
BLOCKS = {
    'marcory/cap-sous': ('centre_marcory', (5.2970, -3.9855), 'residences', 'Paving', [('cap_sous', 5.2989, -3.9866), ('le_pentagone', 5.29835, -3.98463)]),
    'marcory/primo': ('centre_marcory', (5.2970, -3.9855), 'residences', 'Paving', [('primo_center', 5.29526, -3.98342), ('cercle_center', 5.29508, -3.98755)]),
    'marcory/gros-bazar': ('centre_big', (5.28882, -3.96931), 'residences', 'Paving', [('gros_bazar', 5.28882, -3.96931), ('cash_eux', 5.28839, -3.96878)]),
    'cocody/babi-mall': ('centre_babi', (5.36170, -3.96678), 'villas', 'Grass', [('babi_mall', 5.36170, -3.96678)]),
    'cocody/cap-perdu': ('centre_capnord', (5.35610, -3.96647), 'villas', 'Grass', [('cap_perdu', 5.35610, -3.96647)]),
    'cocody/riviera-3': ('centre_riviera3', (5.35557, -3.96032), 'villas', 'Grass', [('galerie_de_la_riviera_3', 5.35557, -3.96032)]),
    'cocody/jardin-place': ('centre_emero', (5.3896, -3.9924), 'residences', 'Paving', [('jardin_place', 5.39075, -3.99184), ('centre_emeche', 5.38839, -3.99298), ('oh_champ', 5.3908, -3.99159)]),
    'cocody/dokui': ('centre_dokui', (5.39716, -4.00290), 'mixte', 'Laterite', [('galerie_du_dokui', 5.39716, -4.00290)]),
    'cocody/cocorico': ('centre_kokoh', (5.39855, -3.95636), 'residences', 'Paving', [('cocorico_mall', 5.39855, -3.95636)]),
    'cocody/djembe': ('centre_djibi', (5.38587, -3.97504), 'villas', 'Grass', [('la_djembe', 5.38587, -3.97504)]),
    'cocody/plasse-palmeraie': ('centre_palmeraie', (5.37353, -3.93359), 'villas', 'Grass', [('la_plasse_palmeraie', 5.37353, -3.93359)]),
    'cocody/socorico': ('centre_sococe', (5.37286, -3.99925), 'residences', 'Paving', [('sauce_au_coco', 5.37286, -3.99925)]),
    'cocody/marche': ('centre_kokody', (5.33502, -4.00224), 'mixte', 'Paving', [('marche_kokody', 5.33502, -4.00224)]),
    'cocody/ivoire-troc': ('centre_troc', (5.32700, -4.00190), 'residences', 'Paving', [('ivoire_troc_center', 5.32700, -4.00190)]),
    'plateau/parking': ('centre_parc', (5.32282, -4.01918), 'bureaux', 'Paving', [('galerie_du_parking', 5.32282, -4.01918), ('hyper_hate_plateau', 5.3233, -4.01839)]),
    'marcory/cash-sans-coeur': ('centre_cashz4', (5.28702, -3.98516), 'residences', 'Paving', [('cash_sans_coeur', 5.28702, -3.98516)]),
    'koumassi/mon-oh-champ': ('centre_myauchan', (5.29856, -3.9571), 'mixte', 'Laterite', [('mon_oh_champ', 5.29856, -3.9571)]),
    'yopougon/cite-malle': ('centre_citymall', (5.3459, -4.06363), 'mixte', 'Laterite', [('cite_malle', 5.3459, -4.06363)]),
    'yopougon/wakoubouee': ('centre_wakou', (5.34032, -4.07381), 'mixte', 'Laterite', [('galerie_wakoubouee', 5.34032, -4.07381)]),
}
# Deux centres de chaque côté du boulevard : ces rues-là sont relevées à la main sur la même carte (axe de -29 degrés).
HAND = {
    'marcory/cap-sous': dict(angle=-29, h=[(129, N, N, 'D'), (245, N, N, 'T')], v=[(-46, N, N, 'T')]),
    'marcory/primo': dict(angle=-29, h=[(-235, N, N, 'T'), (0, N, N, 'R')], v=[(-46, N, N, 'T'), (270, N, N, 'R')]),
}
# Le fond laissé au bord du plan et la longueur des pâtés : 17 000 m² au plus, pour les téléphones.
SPACE = {
    'cocody/ivoire-troc': dict(bords=(14, 14, 16, 16), blocs=(40, 42)),
    'marcory/cash-sans-coeur': dict(bords=(34, 34, 34, 34)),
    'marcory/cap-sous': dict(bords=(52, 52, 22, 22), blocs=(40, 44)),
    'cocody/babi-mall': dict(bords=(18, 18, 30, 30), blocs=(18, 30)),
    'cocody/cocorico': dict(bords=(18, 18, 30, 30), blocs=(18, 28)),
    'cocody/djembe': dict(bords=(20, 20, 32, 32)),
    'cocody/plasse-palmeraie': dict(bords=(18, 18, 32, 32), blocs=(18, 28)),
}
RANK = {'motorway': 5, 'trunk': 5, 'primary': 4, 'secondary': 3, 'tertiary': 2.4, 'residential': 1, 'unclassified': 1, 'living_street': .8, 'service': .3}
MARKS = {'place_of_worship:muslim': 'mosquee', 'place_of_worship:christian': 'eglise', 'school': 'ecole', 'pharmacy': 'pharmacie', 'fuel': 'station'}
REACH = 230


def streets(folder, extract, place):
    """L'axe du bloc, ses rues dans chaque sens et ses repères."""
    lat, lon = place
    k = 111320 * math.cos(math.radians(lat))
    elements = json.load(open(os.path.join(folder, extract + '.json'), encoding='utf8'))['elements']
    ways, marks = [], []
    for e in elements:
        tags = e.get('tags', {})
        points = [((p['lon'] - lon) * k, (p['lat'] - lat) * 110570) for p in e.get('geometry') or [] if p]
        kind = tags.get('highway', '').replace('_link', '')
        if kind in RANK and len(points) > 1:
            ways.append((RANK[kind], points))
        name = tags.get('amenity', '')
        mark = MARKS.get(name + ':' + tags.get('religion', '') if name == 'place_of_worship' else name)
        if mark:
            x, y = points[0] if points else ((e['lon'] - lon) * k, (e['lat'] - lat) * 110570)
            marks.append((mark, x, y))
    weight = [0.] * 90
    for rank, points in ways:
        for (x0, y0), (x1, y1) in zip(points, points[1:]):
            if math.hypot((x0 + x1) / 2, (y0 + y1) / 2) < 260:
                turn = math.degrees(math.atan2(y1 - y0, x1 - x0)) % 90
                for d in range(-6, 7):
                    weight[int(turn + d) % 90] += rank * math.hypot(x1 - x0, y1 - y0) * (7 - abs(d))
    angle = max(range(90), key=lambda i: weight[i])
    angle = angle - 90 if angle > 45 else angle
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    turn = lambda x, y: (x * c + y * s, y * c - x * s)
    found = {'h': [], 'v': []}
    for rank, points in ways:
        points = [turn(*p) for p in points]
        for a, b in zip(points, points[1:]):
            dx, dy = abs(b[0] - a[0]), abs(b[1] - a[1])
            along = 0 if dx > dy else 1
            if min(dx, dy) > .5 * max(dx, dy) or max(dx, dy) < 3:
                continue
            at = (a[1 - along] + b[1 - along]) / 2
            lo, hi = sorted((a[along], b[along]))
            lo, hi = max(lo, -300), min(hi, 300)
            if abs(at) < REACH and hi > lo:
                found['hv'[along]].append((at, lo, hi, rank))
    lines = {}
    for way, pieces in found.items():
        chosen = []
        while len(chosen) < 3:
            best = None
            for at in range(-REACH, REACH + 1, 4):
                if any(abs(at - o[0]) < 75 for o in chosen):
                    continue
                near = [p for p in pieces if abs(p[0] - at) < 14]
                score = sum((p[2] - p[1]) * p[3] for p in near) * (1.2 - abs(at) / 500)
                if near and (best is None or score > best[0]):
                    best = (score, near)
            if not best or best[0] < 90:
                break
            near = best[1]
            total = sum(p[2] - p[1] for p in near)
            at = sum(p[0] * (p[2] - p[1]) for p in near) / total
            rank = sum(p[3] * (p[2] - p[1]) for p in near) / total
            lo, hi = min(p[1] for p in near), max(p[2] for p in near)
            # Deux chaussées côte à côte : un boulevard.
            chosen.append((round(at), None if lo < -190 else round(lo), None if hi > 190 else round(hi), 'D' if rank > 2.8 and total > 1.4 * (hi - lo) else 'T' if rank > 1.6 else 'R'))
        lines[way] = sorted(chosen, key=lambda l: l[0])
    # Cinq rues au plus : on laisse la plus petite et la plus lointaine du sens qui en a le plus.
    while len(lines['h']) + len(lines['v']) > 5:
        way = max('hv', key=lambda w: len(lines[w]))
        lines[way].remove(min(lines[way], key=lambda l: ('RTD'.index(l[3]), -abs(l[0]))))
    # Une rue s'arrête contre une autre : celles qui ne touchent rien vont jusqu'au bord.
    for way, other in (('h', 'v'), ('v', 'h')):
        fixed = []
        for at, lo, hi, kind in lines[way]:
            ends = [o[0] for o in lines[other]]
            snap = lambda e: None if e is None or not ends else min(ends, key=lambda o: abs(o - e))
            lo, hi = snap(lo), snap(hi)
            fixed.append((at, None, None, kind) if lo is not None and lo == hi else (at, lo, hi, kind))
        lines[way] = fixed
    return angle, lines, [(m, *map(round, turn(x, y))) for m, x, y in marks if abs(turn(x, y)[0]) < 240 and abs(turn(x, y)[1]) < 240]


def recipes(folder):
    found = {}
    for id, (extract, place, homes, soil, stores) in BLOCKS.items():
        path = os.path.join(folder, extract + '.json')
        if not os.path.exists(path) or open(path, encoding='utf8').read(1) != '{':
            print(f'   {id} : pas d\'extrait')
            continue
        angle, lines, marks = streets(folder, extract, place)
        if id in HAND:
            # Les repères relevés suivaient l'ancien axe : ils ne valent que si l'axe est le même.
            marks = marks if HAND[id]['angle'] == angle else []
            angle, lines = HAND[id]['angle'], {'h': HAND[id]['h'], 'v': HAND[id]['v']}
        if not lines['h'] or not lines['v']:
            print(f'   {id} : rues dans un seul sens, {lines}')
            lines['h'], lines['v'] = lines['h'] or [(-60, N, N, 'R')], lines['v'] or [(-60, N, N, 'R')]
        kept = {}
        for mark in sorted(marks, key=lambda m: math.hypot(m[1], m[2])):
            kept.setdefault(mark[0], mark)
        big = lambda way: max(lines[way], key=lambda l: ('RTD'.index(l[3]), -abs(l[0])))[0]
        found[id] = dict(extrait=extract, lieu=place, angle=angle, habitat=homes, sol=soil, h=lines['h'], v=lines['v'], carrefour=(big('v'), big('h')),
                         reperes=list(kept.values())[:4], maisons=34, coeur=6, serre=6, centres=stores, **SPACE.get(id, {}))
    return found


if __name__ == '__main__':
    import sys
    for id, recipe in recipes(sys.argv[1]).items():
        print(id, recipe['angle'], 'h', recipe['h'], 'v', recipe['v'], recipe['reperes'])
