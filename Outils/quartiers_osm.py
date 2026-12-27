"""Construit les rues des quartiers et des cités (Resources/quartiers.txt) d'après OpenStreetMap et Outils/quartiers_recettes.py.

Usage : python3 quartiers_osm.py <dossier des extraits> [commune/lieu ...]
Extraits : un fichier Overpass (« out geom ») par lieu, rues, bâtiments et repères à 320 m autour du point donné dans la recette.
Données © les contributeurs d'OpenStreetMap, licence ODbL.

La recette donne les rues, relevées sur la vraie carte tournée dans l'axe du quartier. L'outil resserre les distances entre elles,
garde l'ordre, les croisements et les culs-de-sac, puis borde chaque rue de bâtiments : pour chaque place, il regarde quel est le vrai
bâtiment à cet endroit (sa surface, son orientation) et pose le modèle le plus proche ; là où il n'y a rien, il laisse un vide.
"""
import json
import math
import os
import random
import re
import sys
import unicodedata
from collections import deque

import numpy as np

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.join(HERE, '..', 'Assets', 'SimsBabi')
CORE = os.path.join(ASSETS, 'Scripts', 'Core')
STEP = .5            # finesse de la grille d'occupation, en mètres
MARGIN = .3          # comme StreetMap.Margin
WALK = 2.5           # largeur d'un trottoir
WIDTH = {'D': 17., 'T': 8., 'R': 7., 'L': 4.}


# ---------------------------------------------------------------- Tailles, lues dans le jeu

def read_sizes():
    text = open(os.path.join(CORE, 'Online', 'StreetModels.cs'), encoding='utf8').read()
    sizes = {}
    number = r'([\d.]+)f?'
    # Les couleurs d'un même bâtiment : « for (int i = 0; i < 4; i++) Solid("a_" + i, 12f… ».
    text = re.sub(r'for \(int i = 0; i < (\d); i\+\+\) Solid\("(\w+_)" \+ i, ([^)]*)\)', lambda m: ' '.join(f'Solid("{m[2]}{i}", {m[3]})' for i in range(int(m[1]))), text)
    text = re.sub(r'foreach \(string \w+ in new\[\] \{([^}]*)\}\)\s*Solid\("(\w+_)" \+ \w+, ([^)]*)\)', lambda m: ' '.join(f'Solid("{m[2]}' + name.strip().strip('"') + f'", {m[3]})' for name in m[1].split(',')), text)
    text = re.sub(r'foreach \(string \w+ in new\[\] \{([^}]*)\}\)\s*(\w+)\(\w+,', lambda m: ' '.join(f'{m[2]}({name.strip()},' + '§' for name in m[1].split(',')), text)
    # Les listes : « Solid("a",§ Solid("b",§ 2f, 4.3f, 1.7f) ».
    for line in text.split('\n'):
        if '§' in line:
            tail = line.split('§')[-1]
            line = ' '.join(part + tail for part in line.split('§')[:-1])
        for kind, name, values in re.findall(r'(Solid|Open|Trunk)\("(\w+)", ([^)]*)\)', line):
            v = [float(x.strip().rstrip('f')) for x in values.split(',')]
            sizes[name] = (v[0], v[1], v[2], v[0], v[1]) if kind == 'Solid' else (v[0], v[1], v[2], 0., 0.) if kind == 'Open' else (v[0], v[0], v[1], .5, .5)
    return sizes


SIZES = read_sizes()


def read_stores():
    """L'allure de chaque magasin d'après sa clé, et le relevé qui donne la clé d'un vrai magasin (il reste dans les outils)."""
    looks, named = {}, {'adresse': {}, 'enseigne': {}}
    for line in open(os.path.join(ASSETS, 'Resources', 'grandes_surfaces.txt'), encoding='utf8'):
        part = line.strip().split(';')
        if len(part) in (7, 8) and line[0] != '#':
            looks[part[0]] = {'model': part[1], 'name': part[2], 'w': float(part[3]), 'd': float(part[4]), 'parking': part[6]}
    for line in open(os.path.join(HERE, 'grandes_surfaces.txt'), encoding='utf8'):
        part = line.strip().split(';')
        if len(part) == 3 and part[0] in named:
            named[part[0]][part[1]] = part[2]
    return looks, named


STORES, NAMED = read_stores()
WORO = {'cocody': 'woro', 'treichville': 'woro_bleu', 'yopougon': 'woro_bleu', 'adjame': 'woro_vert', 'attecoube': 'woro_vert', 'marcory': 'woro_vert', 'koumassi': 'woro_vert',
        'abobo': 'woro_beige', 'port-bouet': 'woro_bande', 'bingerville': 'woro_orange', 'plateau': 'taxi'}


def read_areas():
    """Id, est-ce une cité, et ce qui se vend : True pour un terrain, False pour une maison, None pour un appartement."""
    text = open(os.path.join(CORE, 'Quarters.cs'), encoding='utf8').read()
    areas, centers = {}, {}
    for commune, short in re.findall(r'"([a-z-]+)\|([a-z0-9-]+)\|', text[text.index('Centers ='):]):
        centers.setdefault(commune, set()).add(short)
    for commune, short in re.findall(r'"([a-z-]+)\|([A-Za-z0-9-]+)\|', text):
        estate = short[0].isupper()
        lots = [True] * 4 if not estate else [None] * 10 if commune == 'plateau' else [i in (2, 5, 8) for i in range(10)]
        # Le tableau Centers : les blocs des centres commerciaux, sans parcelle.
        if short in centers.get(commune, ()):
            lots = []
        areas[f'{commune}/{short.lower()}'] = (estate, lots)
    return areas


# ---------------------------------------------------------------- La vraie carte

class Real:
    """Un extrait d'OpenStreetMap, en mètres autour du point, tourné de « angle » degrés."""

    def __init__(self, path, lat, lon, angle):
        self.buildings = []
        if not path or not os.path.exists(path):
            return
        c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        k = 111320 * math.cos(math.radians(lat))

        def to(p):
            x, y = (p['lon'] - lon) * k, (p['lat'] - lat) * 110570
            return x * c + y * s, -x * s + y * c

        for e in json.load(open(path, encoding='utf8'))['elements']:
            g = [to(p) for p in e.get('geometry') or [] if p]
            if 'building' not in e.get('tags', {}) or len(g) < 4:
                continue
            area = abs(sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(g, g[1:]))) / 2
            x, y = sum(p[0] for p in g[:-1]) / (len(g) - 1), sum(p[1] for p in g[:-1]) / (len(g) - 1)
            p, q = max(zip(g, g[1:]), key=lambda e: math.dist(*e))
            self.buildings.append((x, y, area, math.degrees(math.atan2(q[1] - p[1], q[0] - p[0])) % 180))
        self.places = np.array([b[:2] for b in self.buildings]).reshape(-1, 2)

    def nearest(self, x, y):
        """Le bâtiment réel le plus proche, et la distance à son bord."""
        if not self.buildings:
            return None, 0.
        gap = np.hypot(self.places[:, 0] - x, self.places[:, 1] - y)
        i = int(gap.argmin())
        return self.buildings[i], max(0., float(gap[i]) - math.sqrt(self.buildings[i][2]) / 2)


# ---------------------------------------------------------------- Un plan

HOMES = {
    # Petit, moyen, grand, d'après la surface du vrai bâtiment. Vraies tailles : cour 12 x 10 m, maison à étage 11 x 10,
    # immeuble 18 x 12, villa et sa clôture 18 x 15, résidence et bureaux 20 x 12 à 14.
    'cours': (['concession'], ['concession', 'concession', 'maison_etage', 'concession', 'immeuble_rue'], ['immeuble_rue', 'maison_etage']),
    'mixte': (['concession'], ['concession', 'maison_etage', 'immeuble_rue'], ['immeuble_rue']),
    'immeubles': (['concession', 'maison_etage'], ['immeuble_rue', 'maison_etage', 'immeuble_rue'], ['immeuble_rue']),
    'villas': (['villa_close'], ['villa_close'], ['villa_close', 'villa_close', 'residence']),
    'residences': (['villa_close'], ['villa_close', 'residence', 'maison_etage'], ['residence', 'immeuble_rue']),
    'pavillons': (['concession', 'maison_n'], ['maison_n', 'maison_etage', 'maison_n'], ['maison_n', 'villa_close']),
    'bureaux': (['maison_etage', 'residence'], ['bureaux', 'residence', 'bureaux'], ['bureaux', 'bureaux', 'tour_cuivre']),
    'baraques': (['baraque'], ['baraque', 'baraque', 'concession'], ['concession', 'baraque']),
    'rouges': (['bande_rouge'], ['bande_rouge'], ['bande_rouge']),
    'village': (['concession'], ['concession', 'concession', 'maison_etage'], ['maison_etage', 'concession']),
    'port': (['concession'], ['entrepot', 'concession'], ['entrepot']),
}
# Quand le modèle voulu ne tient pas : de plus petits, puis ce qui bouche les derniers vides.
LESS = {'cours': ['maison_etage', 'baraque'], 'mixte': ['maison_etage', 'baraque'], 'immeubles': ['maison_etage', 'baraque'], 'villas': ['maison_n', 'maison_etage'], 'residences': ['maison_etage'],
        'pavillons': ['maison_etage'], 'bureaux': ['residence', 'maison_etage'], 'baraques': [], 'rouges': ['maison_etage'], 'village': ['maison_etage', 'baraque'], 'port': ['baraque']}
FILL = {'villas': ['maison_etage'], 'residences': ['maison_etage'], 'pavillons': ['maison_etage'], 'bureaux': ['maison_etage'], 'rouges': ['bande_rouge', 'maison_etage'],
        'immeubles': ['immeuble_rue', 'maison_etage', 'concession', 'baraque']}
AISLE = 6.            # largeur du couloir laissé libre devant la porte d'un magasin
# Portes qui ne sont pas au milieu de la façade (Outils/blender/supermarches.py et centres.py).
DOORS = {'super_eux': -1.5, 'oh_champ': -2.8, 'hyper_hate': 8.8, 'cite_deja': -1.2, 'la_plasse_palmeraie': 2.6}
FREE = ('passant', 'passante', 'passage_pieton', 'passerelle')
MOSQUES = ['mosquee_quartier', 'mosquee_coupoles', 'mosquee_minarets']
BARS = ['maquis_coude', 'maquis_virage', 'maquis_manguier', 'maquis_pause']
SNACKS = ['garba_minute', 'garba_voisin', 'garba_tonton']
SHOPS = ['mandarine', 'atn', 'bouj']


def turn(x, y, yaw):
    """Du repère d'un objet à celui du plan (StreetProp.ToWorld)."""
    a = math.radians(yaw)
    c, s = math.cos(a), math.sin(a)
    return x * c + y * s, y * c - x * s


class Knots:
    """Distances réelles vers distances du jeu, le long d'un axe : exactes sur les rues, resserrées entre elles."""

    def __init__(self, lines, shrink, low, high, first, last):
        self.real, self.game = [], []
        at = first
        for i, (place, width) in enumerate(lines):
            if i:
                before, was = lines[i - 1]
                gap = (place - before - (width + was) / 2) * shrink
                at += was / 2 + round(max(low, min(high, gap))) + width / 2
            else:
                at += width / 2
            self.real.append(place)
            self.game.append(at)
        self.size = int(math.ceil(at + lines[-1][1] / 2 + last))
        self.outer = shrink

    def to(self, v):
        r, g = self.real, self.game
        if v <= r[0]:
            return g[0] + (v - r[0]) * self.outer
        if v >= r[-1]:
            return g[-1] + (v - r[-1]) * self.outer
        return float(np.interp(v, r, g))

    def back(self, v):
        r, g = self.real, self.game
        if v <= g[0]:
            return r[0] + (v - g[0]) / self.outer
        if v >= g[-1]:
            return r[-1] + (v - g[-1]) / self.outer
        return float(np.interp(v, g, r))


class Plan:
    def __init__(self, id, recipe, folder, estate, lots, stores=(), grow=0, parking=True):
        self.grow, self.parking = grow, parking
        self.id, self.r, self.estate, self.sold = id, recipe, estate, lots
        self.commune = id.split('/')[0]
        self.dice = random.Random(id)
        lat, lon = recipe['lieu']
        self.real = Real(folder and recipe['extrait'] and os.path.join(folder, recipe['extrait'] + '.json'), lat, lon, recipe.get('angle', 0))
        self.zones, self.props, self.places, self.lots, self.decks, self.shops, self.rounds, self.strips = [], [], [], [], [], [], [], []
        self.over, self.lands, self.aisles = None, [], []
        self.runs = []
        self.base = recipe.get('sol', 'Laterite')
        self.homes = recipe.get('habitat', 'cours')
        # Des baraques seulement là où l'on en a une raison : quartier de baraques, ou au moins 15 % de très petits bâtiments sur la carte.
        areas = [b[2] for b in self.real.buildings]
        self.shacks = self.homes == 'baraques' or len(areas) >= 30 and sum(a < 60 for a in areas) >= .15 * len(areas)
        self.shift = sum(map(ord, id))
        # Les villas ont besoin de place : des parcelles de 18 x 16 m dans les communes résidentielles et les cités.
        self.roomy = bool(lots) and lots[0] is not None and (estate or self.commune in ('cocody', 'bingerville', 'marcory'))
        self.layout()
        self.water()
        self.special()
        self.marks()
        if estate:
            self.sell()
            self.trade()
        else:
            self.trade()
            self.stores(stores)
            self.sell()
        self.gate()
        self.settle()
        self.street_life()
        self.finish()

    # ------------------------------------------------------------ Rues

    def layout(self):
        r = self.r
        low, high = r.get('blocs', (20, 36) if self.roomy else (15, 29))
        k = r.get('echelle', .3)
        rows, columns = sorted(r['h'], key=lambda l: l[0]), sorted(r['v'], key=lambda l: l[0])
        # Une rue : (place, début, fin, genre) ; None = jusqu'au bord du plan.
        width = lambda line: WIDTH[line[3]] + (2 * WALK if line[3] != 'L' else 0)
        w, e, s, n = r.get('bords', (24, 24, 24, 24) if self.roomy else (16, 16, 16, 16))
        # Assez de fond pour un rang de vraies maisons au bord du plan, et deux rangs dos à dos dans un pâté.
        w, e, s, n = (v if v < 11 else max(v, 16) for v in (w, e, s, n))
        low, high = max(low, 17 if low > 14 else low) + 4 * self.grow, max(high, 29) + 4 * self.grow
        self.x = Knots([(l[0], width(l)) for l in columns], k, low, high, w, e)
        self.y = Knots([(l[0], width(l)) for l in rows], k, low, high, s, n)
        self.w, self.d = self.x.size, self.y.size
        self.grid = np.zeros((int(self.w / STEP), int(self.d / STEP)), bool)
        walks, roads, lanes, medians = [], [], [], []

        def extent(line, across, knots, size):
            """Bouts d'une rue : au bord du plan, ou contre la rue la plus proche."""
            ends = []
            for i, end in enumerate(line[1:3]):
                if end is None:
                    ends.append(0. if i == 0 else float(size))
                    continue
                other = min(across, key=lambda o: abs(o[0] - end))
                reach = 30
                if abs(other[0] - end) < reach:
                    half = WIDTH[other[3]] / 2
                    ends.append(knots.to(other[0]) + (-half if i == 0 else half))
                else:
                    ends.append(max(0., min(float(size), knots.to(end))))
            return ends

        for across, lines, knots, along, size in ((columns, rows, self.y, self.x, self.w), (rows, columns, self.x, self.y, self.d)):
            is_row = lines is rows
            for line in lines:
                a, b = extent(line, across, along, size)
                at, kind = knots.to(line[0]), line[3]
                half = WIDTH[kind] / 2
                box = lambda lo, hi, a=a, b=b: (a, lo, b, hi) if is_row else (lo, a, hi, b)
                self.runs.append({'row': is_row, 'at': at, 'a': a, 'b': b, 'half': half + (WALK if kind != 'L' else 0), 'road': half, 'kind': kind, 'quiet': kind in 'RL'})
                if kind == 'L':
                    lanes.append(box(at - half, at + half))
                    continue
                ends = (max(0, a - (WALK if a > 0 else 0)), min(size, b + (WALK if b < size else 0)))
                walks.append((ends[0], at - half - WALK, ends[1], at + half + WALK) if is_row else (at - half - WALK, ends[0], at + half + WALK, ends[1]))
                if kind == 'D':
                    medians.append(box(at - 1.5, at + 1.5))
                    roads.append(box(at - half, at - 1.5) + (True,))
                    roads.append(box(at + 1.5, at + half) + (True,))
                else:
                    roads.append(box(at - half, at + half) + (kind == 'T',))
        for z in lanes:
            if self.base != 'Laterite' or r.get('ruelles'):
                self.zone(r.get('ruelles', 'Laterite'), *z)
            self.fill(*z)
        for z in walks:
            self.zone('Paving' if r.get('trottoirs', True) else 'Laterite', *z)
            self.fill(*z)
        for z in medians:
            self.zone('Grass' if r.get('gazon', True) else 'Paving', *z)
        for x0, y0, x1, y1, line in roads:
            self.zone('Tarmac', x0, y0, x1, y1, line)
        # Le milieu du croisement de deux boulevards.
        for a in [z for z in medians if z[2] - z[0] > z[3] - z[1]]:
            for b in [z for z in medians if z[2] - z[0] < z[3] - z[1]]:
                if a[0] < b[0] and a[2] > b[2] and b[1] < a[1] and b[3] > a[3]:
                    self.zone('Tarmac', b[0], a[1], b[2], a[3])
        self.medians = medians

    def zone(self, ground, x0, y0, x1, y1, line=False):
        x0, x1 = max(0, x0), min(self.w, x1)
        y0, y1 = max(0, y0), min(self.d, y1)
        if x1 - x0 > .2 and y1 - y0 > .2:
            self.zones.append((ground, round(x0, 1), round(y0, 1), round(x1, 1), round(y1, 1), line))

    def strip(self, ground, x0, y0, x1, y1):
        """Un morceau de chaussée posé par-dessus un disque."""
        self.strips.append((ground, max(0, round(x0, 1)), max(0, round(y0, 1)), min(self.w, round(x1, 1)), min(self.d, round(y1, 1))))

    def ground(self, x, y):
        for g, x0, y0, x1, y1 in self.strips:
            if x0 <= x < x1 and y0 <= y < y1:
                return g
        for g, cx, cy, radius in reversed(self.rounds):
            if (x - cx) ** 2 + (y - cy) ** 2 < radius ** 2:
                return g
        for g, x0, y0, x1, y1, _ in reversed(self.zones):
            if x0 <= x < x1 and y0 <= y < y1:
                return g
        return self.base

    # ------------------------------------------------------------ Place libre

    def fill(self, x0, y0, x1, y1):
        i0, j0 = max(0, int(x0 / STEP)), max(0, int(y0 / STEP))
        self.grid[i0:max(0, math.ceil(x1 / STEP)), j0:max(0, math.ceil(y1 / STEP))] = True

    def cells(self, x, y, w, d, yaw, pad=0.):
        """Cases couvertes par un rectangle tourné ; None s'il déborde du plan."""
        a = math.radians(yaw)
        c, s = math.cos(a), math.sin(a)
        hw, hd = w / 2 + pad, d / 2 + pad
        rx, ry = abs(hw * c) + abs(hd * s), abs(hw * s) + abs(hd * c)
        if x - rx < 0 or y - ry < 0 or x + rx > self.w or y + ry > self.d:
            return None
        i = np.arange(int((x - rx) / STEP), min(self.grid.shape[0], int((x + rx) / STEP) + 1))
        j = np.arange(int((y - ry) / STEP), min(self.grid.shape[1], int((y + ry) / STEP) + 1))
        gx, gy = np.meshgrid((i + .5) * STEP - x, (j + .5) * STEP - y, indexing='ij')
        inside = (np.abs(gx * c - gy * s) < hw + STEP * .35) & (np.abs(gx * s + gy * c) < hd + STEP * .35)
        return i[:, None].repeat(len(j), 1)[inside], j[None, :].repeat(len(i), 0)[inside]

    def fits(self, x, y, w, d, yaw, pad=.25):
        found = self.cells(x, y, w, d, yaw, pad)
        return found is not None and not self.grid[found].any()

    def take(self, x, y, w, d, yaw, pad=0.):
        found = self.cells(x, y, w, d, yaw, pad)
        if found is not None:
            self.grid[found] = True

    def put(self, model, x, y, yaw, sign=None, z=0.):
        self.props.append([model, round(x, 2), round(y, 2), round((yaw + 180) % 360 - 180, 1), sign or '-'])

    # ------------------------------------------------------------ Le long des rues

    def fronts(self, main_only=None, step=1.):
        """Toutes les façades possibles : (rue, côté, position, x, y du bord de rue, lacet)."""
        for run in self.runs:
            if main_only is not None and (run['kind'] in 'DT') != main_only:
                continue
            for side in (-1, 1):
                s = run['a'] + .5
                while s < run['b']:
                    edge = run['at'] + side * run['half']
                    if run['row']:
                        yield run, side, s, s, edge, 0. if side > 0 else 180.
                    else:
                        yield run, side, s, edge, s, 90. if side > 0 else -90.
                    s += step

    def seat(self, front, w, d, back=.6):
        """Centre d'un objet de cette taille, posé derrière le bord de rue."""
        x, y, yaw = front[3], front[4], front[5]
        dx, dy = turn(0, d / 2 + back, yaw)
        return x + dx, y + dy, yaw

    def near(self, x, y, w, d, back=.6, score=None, pad=.25, runs=None):
        """La façade libre la plus proche d'un point du plan."""
        best = None
        for front in self.fronts():
            if runs and front[0]['kind'] not in runs:
                continue
            px, py, yaw = self.seat(front, w, d, back)
            cost = math.hypot(px - x, py - y) + (score(px, py, front) if score else 0.)
            if (best is None or cost < best[0]) and self.fits(px, py, w, d, yaw, pad):
                best = (cost, px, py, yaw, front)
        return best

    # ------------------------------------------------------------ Eau, places et ouvrages

    def water(self):
        """« eau » : (côté, largeur, bord) ; le bord est le sol entre l'eau et le quartier."""
        self.shore = None
        for side, wide, bank, bank_wide in self.r.get('eau', []):
            boxes = {'S': lambda a, b: (0, a, self.w, b), 'N': lambda a, b: (0, self.d - b, self.w, self.d - a), 'O': lambda a, b: (a, 0, b, self.d), 'E': lambda a, b: (self.w - b, 0, self.w - a, self.d)}
            box = boxes[side]
            crossing = [z for z in self.zones if z[0] == 'Tarmac' or z[0] == 'Paving']
            self.zone(bank, *box(wide, wide + bank_wide))
            self.zone('Water', *box(0, wide))
            self.fill(*box(0, wide + bank_wide))
            self.shore = (side, wide, bank_wide)
            # Une rue passe devant la berge, et ne plonge jamais dans l'eau sauf en pont.
            edge = box(0, wide)
            for run in self.runs:
                if side in 'SN' and not run['row'] or side in 'OE' and run['row']:
                    if side in 'SO':
                        run['a'] = max(run['a'], wide + bank_wide)
                    else:
                        run['b'] = min(run['b'], (self.d if side == 'N' else self.w) - wide - bank_wide)
            boats = self.r.get('pirogues', 4)
            length = self.w if side in 'SN' else self.d
            for i in range(boats):
                s = length * (i + .5) / boats + self.dice.uniform(-3, 3)
                x0, y0, x1, y1 = box(wide - 2.6, wide - 2.6)
                x, y, yaw = (s, y0, self.dice.uniform(-14, 14)) if side in 'SN' else (x0, s, 90 + self.dice.uniform(-14, 14))
                if not any(z[0] == 'Tarmac' and z[1] - 4 < x < z[3] + 4 and z[2] - 2 < y < z[4] + 2 for z in crossing if False):
                    self.put('pirogue', x, y, yaw)

    def special(self):
        for item in self.r.get('ouvrages', []):
            getattr(self, 'do_' + item[0])(*item[1:])

    def round(self, ground, x, y, radius):
        self.rounds.append((ground, round(x, 1), round(y, 1), radius))

    def ring_road(self, cx, cy, inner, lane, island):
        """Trottoir, chaussée et îlot, l'un sur l'autre."""
        out = inner + lane
        self.round('Paving', cx, cy, out + 2.5)
        self.round('Tarmac', cx, cy, out)
        self.round(island, cx, cy, inner)
        for j in np.arange(cy - out - 2.5, cy + out + 2.5, STEP):
            half = math.sqrt(max(0., (out + 2.5) ** 2 - (j - cy) ** 2))
            self.fill(cx - half, j, cx + half, j + STEP)
        self.ring = (cx, cy, out + 2.5)
        # Chaque rue traverse le trottoir de l'anneau.
        for run in self.runs:
            along, across = (cx, cy) if run['row'] else (cy, cx)
            if abs(run['at'] - across) > out / 2:
                continue
            for side in (-1, 1):
                near, far = along + side * (out - 1.2), along + side * (out + 2.6)
                if run['a'] - 1 < far < run['b'] + 1:
                    lanes = ((-run['road'], -1.5), (1.5, run['road'])) if run['kind'] == 'D' else ((-run['road'], run['road']),)
                    for lo, hi in lanes:
                        box = (min(near, far), run['at'] + lo, max(near, far), run['at'] + hi)
                        self.strip('Tarmac', *(box if run['row'] else (box[1], box[0], box[3], box[2])))

    def do_echangeur(self, x, y, inner=15., lane=7.5):
        """La voie rapide passe tout droit, à plat, entre deux demi-îlots verts ; le quartier tourne dans l'anneau autour."""
        cx, cy = self.x.to(x), self.y.to(y)
        self.ring_road(cx, cy, inner, lane, 'Grass')
        half, reach = 5., inner + lane - 1
        self.strip('Tarmac', cx - half, cy - reach, cx + half, cy + reach)
        for side in (-1, 1):
            for i, t in enumerate((-48, -16, 16, 48)):
                r = inner * .75
                px = cx + side * r * math.cos(math.radians(t))
                if abs(px - cx) > half + 2:
                    self.put('palmier_a' if i % 2 else 'arbre', px, cy + r * math.sin(math.radians(t)), i * 40)

    def do_rondpoint(self, x, y, inner=6., model='giratoire', lane=6.5):
        cx, cy = self.x.to(x), self.y.to(y)
        self.ring_road(cx, cy, inner, lane, 'Grass')
        self.put(model, cx, cy, 0)

    def do_terrain(self, x, y, w=26., d=16., ground='Grass', yaw=0.):
        """Un terrain de sport, avec ses buts, au plus près de sa vraie place."""
        found = None
        gx, gy = self.x.to(x), self.y.to(y)
        for i in np.arange(w / 2, self.w - w / 2 + .1, 1.):
            for j in np.arange(d / 2, self.d - d / 2 + .1, 1.):
                cost = math.hypot(i - gx, j - gy)
                if (found is None or cost < found[0]) and self.fits(i, j, w, d, 0, .1):
                    found = (cost, i, j)
        if not found:
            print('   terrain sans place', self.id)
            return
        _, i, j = found
        self.zone(ground, i - w / 2, j - d / 2, i + w / 2, j + d / 2)
        self.take(i, j, w, d, 0)
        if w > d:
            self.put('but_quartier', i - w / 2 + 1.6, j, -90)
            self.put('but_quartier', i + w / 2 - 1.6, j, 90)
        else:
            self.put('but_quartier', i, j - d / 2 + 1.6, 180)
            self.put('but_quartier', i, j + d / 2 - 1.6, 0)
        for k in range(3):
            self.put('passant' if k else 'danseur', i + self.dice.uniform(-w / 4, w / 4), j + self.dice.uniform(-d / 4, d / 4), self.dice.uniform(0, 360))
        self.places.append(('Le terrain', i, j))

    def do_arc(self, model, start, end, gap=5.):
        """Un long bâtiment courbe autour du rond-point, fait de pans tournés vers lui ; angles comptés depuis l'est."""
        cx, cy, out = self.ring
        w, d = SIZES[model][:2]
        radius = out + gap + d / 2
        turned = math.degrees(2 * math.atan2(w / 2 + .15, radius - d / 2))
        angle = start + turned / 2
        while angle < end:
            x, y = cx + radius * math.cos(math.radians(angle)), cy + radius * math.sin(math.radians(angle))
            # La façade regarde le centre.
            yaw = math.degrees(math.atan2(math.cos(math.radians(angle)), math.sin(math.radians(angle))))
            if self.fits(x, y, w - .8, d - .4, yaw, 0.):
                self.put(model, x, y, yaw)
                self.arc = getattr(self, 'arc', []) + [(x, y, w, d, yaw)]
            angle += turned
        for box in getattr(self, 'arc', []):
            self.take(*box, .2)

    def do_place(self, x, y, w, d, ground, *props):
        """Un espace ouvert à un endroit précis, avec des objets posés dedans."""
        cx, cy = self.x.to(x), self.y.to(y)
        self.zone(ground, cx - w / 2, cy - d / 2, cx + w / 2, cy + d / 2)
        self.fill(cx - w / 2, cy - d / 2, cx + w / 2, cy + d / 2)
        for model, dx, dy, yaw in props:
            self.put(model, cx + dx, cy + dy, yaw)

    def do_objet(self, model, gx, gy, yaw, sign=None, pad=.2):
        """Un objet posé à la main, en mètres du jeu ; négatif = compté depuis l'autre bord."""
        x, y = gx if gx >= 0 else self.w + gx, gy if gy >= 0 else self.d + gy
        size = SIZES[model]
        if size[3] > 1:
            self.take(x, y, size[0], size[1], yaw, pad)
        self.put(model, x, y, yaw, sign)

    def do_sol(self, ground, x0, y0, x1, y1, full=True):
        """Un rectangle de sol, en mètres du jeu."""
        fix = lambda v, size: v if v >= 0 else size + v
        x0, x1, y0, y1 = fix(x0, self.w), fix(x1, self.w), fix(y0, self.d), fix(y1, self.d)
        self.zone(ground, x0, y0, x1, y1)
        if full:
            self.fill(x0, y0, x1, y1)

    def do_pelouse(self, x, y, w, d):
        """Un carré de verdure, à cheval sur rien : au plus près de sa vraie place."""
        gx, gy = self.x.to(x), self.y.to(y)
        spots = [(math.hypot(i - gx, j - gy), i, j) for i in np.arange(w / 2, self.w - w / 2 + .1) for j in np.arange(d / 2, self.d - d / 2 + .1) if self.fits(i, j, w, d, 0, .1)]
        if not spots:
            print('   pelouse sans place', self.id)
            return
        _, i, j = min(spots)
        self.zone('Grass', i - w / 2, j - d / 2, i + w / 2, j + d / 2)
        self.take(i, j, w, d, 0)
        for k in range(max(3, int(w * d / 70))):
            a = self.dice.uniform(-w / 2 + 2, w / 2 - 2), self.dice.uniform(-d / 2 + 2, d / 2 - 2)
            if all(math.hypot(i + a[0] - p[1], j + a[1] - p[2]) > 4 for p in self.props):
                self.put(self.dice.choice(['arbre', 'palmier_a', 'arbre', 'palmier_b']), i + a[0], j + a[1], k * 50)
        self.put('banc', i, j - d / 2 + 1, 180)
        self.put('banc', i + 3, j + d / 2 - 1, 0)

    def do_golf(self):
        """Le golf de la rive ouest : pelouse, bunkers de sable, mare et palmiers."""
        wide = self.runs[2]['at'] - self.runs[2]['half'] - 1 if False else min(r['at'] - r['half'] for r in self.runs if not r['row']) - 1.5
        keep = 20.
        self.zone('Grass', 0, 0, wide - keep, self.d)
        self.fill(0, 0, wide - keep, self.d)
        middle = (wide - keep) / 2
        for y, r in ((self.d * .28, 4.5), (self.d * .72, 5.5)):
            self.round('Sand', middle, y, r)
        for i in range(9):
            self.put('palmier_a' if i % 3 else 'arbre', self.dice.uniform(2, wide - keep - 2), 5 + i * (self.d - 10) / 8, i * 40)
        for y in np.arange(5.2, self.d - 5, 10.2):
            self.put('cloture', wide - keep, y, 90)

    def do_parc(self):
        """Le grand parc à l'est : pelouse, allées et arbres."""
        edge = max(r['at'] + r['half'] for r in self.runs if not r['row'])
        low = max(r['at'] + r['half'] for r in self.runs if r['row'] and r['b'] >= self.w)
        x0 = edge + 1
        self.zone('Grass', x0, low + 14, self.w, self.d)
        self.zone('Tiles', x0, low + 30, self.w, low + 32.5)
        self.zone('Tiles', x0 + 18, low + 14, x0 + 20.5, self.d)
        self.fill(x0, low + 14, self.w, self.d)
        self.round('Tiles', x0 + 19.2, low + 31.2, 5)
        self.put('monument', x0 + 19.2, low + 31.2, 0)
        for i in range(60):
            x, y = self.dice.uniform(x0 + 2, self.w - 2), self.dice.uniform(low + 16, self.d - 2)
            if self.ground(x, y) == 'Grass' and all(math.hypot(x - p[1], y - p[2]) > 5 for p in self.props):
                self.put(self.dice.choice(['arbre', 'palmier_a', 'arbre', 'palmier_b', 'bambou']), x, y, i * 30)
        self.places.append(('Le parc', x0 + 19, low + 25))

    def do_bassin(self, x, y, w, d):
        cx, cy = self.x.to(x), self.y.to(y)
        self.zone('Tiles', cx - w / 2 - 2, cy - d / 2 - 2, cx + w / 2 + 2, cy + d / 2 + 2)
        self.zone('Pool', cx - w / 2, cy - d / 2, cx + w / 2, cy + d / 2)
        self.fill(cx - w / 2 - 2, cy - d / 2 - 2, cx + w / 2 + 2, cy + d / 2 + 2)
        for sx in (-1, 1):
            for sy in (-1, 1):
                self.put('palmier_a', cx + sx * (w / 2 + 1.2), cy + sy * (d / 2 + 1.2), 0)

    def do_viaduc(self, inset):
        """Un pont qui longe le bord est, et ses piles."""
        x = self.w - inset
        self.zone('Laterite', x - 5, 0, x + 5, self.d)
        for run in self.runs:
            if run['row'] and run['b'] >= self.w:
                self.zone('Paving', x - 5, run['at'] - run['half'], x + 5, run['at'] + run['half'])
                self.zone('Tarmac', x - 5, run['at'] - run['road'], x + 5, run['at'] + run['road'], run['kind'] == 'T')
        self.fill(x - 5, 0, x + 5, self.d)
        self.decks.append(('Road', 8., '-', (x, -190, 0, x, -70, 7, x, self.d / 2, 7, x, self.d + 70, 7, x, self.d + 190, 0)))

    def do_pont_axe(self):
        """Un pont en béton au-dessus de la double voie, ses piles sur le terre-plein pavé, et le petit commerce dessous."""
        run = next(r for r in self.runs if r['kind'] == 'D' and not r['row'])
        x = self.over = run['at']
        self.zones = [('Paving' if z[0] == 'Grass' and abs((z[1] + z[3]) / 2 - x) < .1 and z[3] - z[1] < 3.2 else z[0], *z[1:]) for z in self.zones]
        self.decks.append(('Road', 8., '-', (x, -190, 0, x, -70, 7, x, self.d / 2, 7, x, self.d + 70, 7, x, self.d + 190, 0)))

    def do_passerelle(self, x):
        """La passerelle des piétons, par-dessus la voie rapide ; un escalier de chaque côté."""
        run = next(r for r in self.runs if r['kind'] == 'D' and r['row'])
        px = self.x.to(x)
        self.put('passerelle', px, run['at'], 90)
        for side in (-1, 1):
            self.take(px, run['at'] + side * 13, 21, 2.4, 0)
        self.places.append(('La passerelle', px, run['at'] - 11))

    def do_stade(self, x, y, w=40., d=18.):
        """Un terrain entre deux tribunes, comme sur la carte."""
        gx, gy = self.x.to(x), self.y.to(y)
        self.zone('Grass', gx - w / 2, gy - d / 2, gx + w / 2, gy + d / 2)
        self.take(gx, gy, w, d, 0)
        for side in (-1, 1):
            self.put('but_quartier', gx + side * (w / 2 - 1.6), gy, side * 90)
            for i in (-.5, .5):
                tx, ty = gx + i * SIZES['tribune'][0], gy + side * (d / 2 + .6 + SIZES['tribune'][1] / 2)
                self.take(tx, ty, *SIZES['tribune'][:2], 0)
                self.put('tribune', tx, ty, 0 if side > 0 else 180)
        for k in range(4):
            self.put('passant' if k else 'danseur', gx + self.dice.uniform(-w / 4, w / 4), gy + self.dice.uniform(-d / 4, d / 4), self.dice.uniform(0, 360))
        self.places.append(('Le stade', gx - w / 2 - 1.5, gy))

    def do_quai(self):
        """Le quai de la petite gare, au nord de la cité."""
        w, d = SIZES['quai_gare'][:2]
        self.take(self.w / 2, self.d - d / 2 - .5, w, d, 0)
        self.put('quai_gare', self.w / 2, self.d - d / 2 - .5, 0)
        self.places.append(('La petite gare', self.w / 2, self.d - d - 3))

    def do_cloture_nord(self):
        for x in np.arange(5.2, self.w - 5, 10.1):
            self.wall(x, self.d - .6, 0.)

    def do_flanc(self, stairs):
        """La colline au nord : deux rangs de terrasses, le second plus haut, et le grand escalier qui les traverse."""
        road = max((r for r in self.runs if r['row']), key=lambda r: r['at'])
        y = road['at'] + road['half'] + .3
        sx = self.x.to(stairs)
        for level, (houses, steps) in enumerate((('pente_maisons', 'escalier_pente'), ('pente_haute', 'escalier_haut'))):
            w, d = SIZES[houses][:2]
            self.take(sx, y + d / 2, SIZES[steps][0], d, 0)
            self.put(steps, sx, y + d / 2, 0)
            for side in (-1, 1):
                x = sx + side * (SIZES[steps][0] / 2 + w / 2)
                while w / 2 - 3 < x < self.w - w / 2 + 3:
                    self.put(houses, x, y + d / 2, 0)
                    self.fill(x - w / 2, y, x + w / 2, y + d)
                    x += side * w
            y += d
        self.places.append(('Le grand escalier', sx, road['at']))

    def do_pont(self, kind, width, sign, *points):
        self.decks.append((kind, width, sign or '-', points))

    # ------------------------------------------------------------ Repères

    SPOTS = {
        # Encombrement, puis les objets vus depuis le milieu ; l'avant est vers -y.
        'marche': (21, 13, [('marche_quartier', 0, 0, 0, None), ('etals_vivres', -4.7, -3.2, 0, None), ('etals_pagnes', 4.7, -3.2, 0, None), ('etals_vivres', 4.7, 2.6, 0, None), ('etals_telephones', -4.7, 2.6, 0, None),
                            ('vendeuse', -3, -.8, 0, None), ('passante', 3.4, -.3, 80, None)]),
        'etals': (18, 9, [('etals_vivres', -4.6, -3.2, 0, None), ('etals_pagnes', 4.6, -3.2, 0, None), ('etals_telephones', -4.6, 2.6, 0, None), ('etals_vivres', 4.6, 2.6, 0, None), 
                          ('vendeuse', -2, -.6, 0, None), ('passante', 3, -.4, 130, None), ('vendeur', 6, -.6, 0, None)]),
        'petitmarche': (8.4, 6.4, [('etals_vivres', 0, -1.9, 0, None), ('etals_pagnes', 0, 2, 0, None), ('vendeuse', 1.5, .1, 0, None)]),
        'gare_gbaka': (25, 13, [('gbaka', -10.6 + i * 2.75, 2. + (i % 3) * .35, 180, None) for i in range(7)] + [('kiosque', 10.3, 4.2, 0, 'cafe'), ('banc', 10.2, 0, 0, None), ('parasol', -9, -4.4, 0, None), ('parasol', -5.6, -4.9, 40, None), ('parasol', 4.6, -4.7, 70, None)]
                       + [(('passant', 'passante', 'vendeuse')[i % 3], -10.5 + i * 2.1, -2.7 - (i * 7 % 5) * .55, i * 77 % 360, None) for i in range(10)]),
        'gare_woro': (18, 10, [('gare_taxis', 0, 2.8, 0, None), ('WORO', -6, -2.4, 180, None), ('WORO', -2, -2.2, 180, None), ('taxi', 2.2, -2.5, 180, None), ('WORO', 6.2, -2.3, 180, None), ('passant', 0, -.2, 150, None)]),
        'taxis': (13, 5.4, [('gare_taxis', 0, .4, 0, None), ('passant', -3, -2.1, 170, None)]),
        'pharmacie': (8.4, 7.4, [('pharmacie', 0, 0, 0, None)]), 'eglise': (13, 19, [('eglise_quartier', 0, 0, 0, None)]), 'chapelle': (8.6, 13.6, [('chapelle', 0, 0, 0, None)]),
        'mosquee': (13.4, 12.6, [('mosquee_quartier', 0, 0, 0, None)]), 'ecole': (24.6, 11.6, [('ecole', 0, 1.3, 0, None), ('arbre', -8, -4.4, 0, None), ('passant', 3, -4.3, 40, None)]),
        'chateau': (13, 13, [('chateau_eau', 0, 0, 0, None)]), 'bloc': (30.6, 10.8, [('grand_bloc', 0, 0, 0, None)]), 'station': (12.6, 9.6, [('station', 0, 0, 0, 'petroleo')]),
        'phare': (9, 9, [('phare', 0, 0, 0, None)]), 'apatam': (9, 9, [('apatam', 0, 0, 0, None), ('assis', -1.6, 0, -90, None), ('assise', 1.7, .4, 90, None)]),
        'entrepot': (22.6, 13.6, [('entrepot', 0, 0, 0, None)]), 'tour': (17, 17, [('tour_a', 0, 0, 0, None)]), 'tour2': (17, 17.4, [('tour_c', 0, 0, 0, None)]), 'tourc': (13.6, 13.6, [('tour_cuivre', 0, 0, 0, None)]),
        'mairie': (22.6, 9.6, [('mairie_adjame', 0, 0, 0, None)]), 'balcons': (18.4, 12.4, [('immeuble_rue', 0, 0, 0, None)]), 'rouge': (24.6, 9, [('bande_rouge', 0, 0, 0, None)]),
        'fromager': (9, 9, [('fromager', 0, 0, 0, None), ('banc', -2.6, -2.8, 0, None), ('banc', 2.6, -2.8, 0, None)]), 'jardin': (12, 9, [('arbre', -4, 2, 0, None), ('palmier_b', 4, 2, 90, None), ('arbre', 0, 3, 60, None), ('banc', -2.4, -1.5, 0, None), ('banc', 2.4, -1.5, 0, None)]),
        'escalier': (4.6, 14.6, [('escalier_pente', 0, 0, 0, None)]), 'pente': (16.4, 14.4, [('pente_maisons', 0, 0, 0, None)]),
        'cinqtours': (24.4, 13.4, [('tour_logis', 0, 0, 0, None)]), 'grue': (5, 5, [('grue', 0, 0, 0, None)]), 'scene': (18.6, 12.6, [('scene', 0, 0, 0, None)]), 'hotel': (34.6, 14.6, [('hotel', 0, 0, 0, None)]),
        'boulangerie': (8.8, 6.8, [('boutique_boulangerie', 0, 0, 0, None)]),
        'quincaillerie': (8.8, 6.8, [('boutique_quincaillerie', 0, 0, 0, None)]),
        'garba': (6.4, 8.6, [('garbadrome', 0, 2.2, 0, 'SNACK'), ('tablee', -1.9, -2.4, 0, None), ('tablee', 1.9, -2.4, 180, None)]),
        'maquis': (10.6, 11.6, [('maquis', 0, 2, 0, 'BAR'), ('comptoir', 0, 4.4, 0, None), ('tablee', -3, -3.7, 0, None), ('tablee', 3, -3.7, 180, None), ('assise', -3.85, -3.7, -90, None), ('assis', -2.15, -3.7, 90, None)]),
        'kiosques': (12.4, 3.2, [('kiosque', -4.3, 0, 0, 'vague'), ('kiosque', 0, 0, 0, 'SHOP0'), ('kiosque', 4.3, 0, 0, 'SHOP1')]),
        'etal': (8.4, 2.8, [('etals_vivres', 0, 0, 0, None)]),
        'kiosque': (3.8, 3, [('kiosque', 0, 0, 0, 'cafe')]), 'coiffure': (3.8, 3, [('kiosque', 0, 0, 0, 'coiffure')]), 'telephones': (8.4, 2.6, [('etals_telephones', 0, 0, 0, None)]),
    }
    NAMES = {'marche': 'Le marché', 'etals': 'Les étals', 'petitmarche': 'Le petit marché', 'gare_gbaka': 'La gare des gbakas', 'gare_woro': 'La gare des woro-woros', 'taxis': 'La gare de taxis', 'pharmacie': 'La pharmacie', 'eglise': 'L\'église',
             'chapelle': 'La chapelle', 'mosquee': 'La mosquée', 'ecole': 'L\'école', 'chateau': 'Le château d\'eau', 'bloc': 'Le grand bloc', 'cinqtours': 'Les grandes tours', 'station': 'Station-service', 'boulangerie': 'La boulangerie', 'quincaillerie': 'La quincaillerie', 'phare': 'Le phare', 'apatam': 'L\'apatam', 'escalier': 'Le grand escalier',
             'tour': 'La tour', 'tour2': 'La grande tour', 'tourc': 'La tour de cuivre', 'mairie': 'La mairie', 'fromager': 'Le fromager', 'jardin': 'Le jardin', 'hotel': 'Le grand hôtel', 'scene': 'La scène', 'entrepot': 'Les entrepôts'}

    def spot(self, kind, x, y, yaw):
        """Pose un ensemble autour d'un point."""
        w, d, props = self.SPOTS[kind]
        self.take(x, y, w, d, yaw)
        for model, dx, dy, dyaw, sign in props:
            px, py = turn(dx, dy, yaw)
            model = WORO[self.commune] if model == 'WORO' else model
            if sign == 'SNACK':
                sign = SNACKS[(self.shift + self.count('garbadrome')) % 3]
            elif sign == 'BAR':
                sign = BARS[(self.shift + self.count('maquis')) % 4]
            elif sign in ('SHOP0', 'SHOP1'):
                sign = SHOPS[(self.shift + int(sign[-1])) % 3]
            self.put(model, x + px, y + py, yaw + dyaw, sign)

    def count(self, model):
        return sum(p[0] == model for p in self.props)

    def marks(self):
        """Les repères de la recette, chacun au plus près de sa vraie place : (genre, x réel, y réel[, nom])."""
        self.seen = []
        for mark in self.r.get('reperes', []):
            kind, x, y = mark[:3]
            w, d, _ = self.SPOTS[kind]
            gx, gy = self.x.to(x), self.y.to(y)
            best = self.near(gx, gy, w, d, .4)
            if not best:
                print(f'   {self.id} : pas de place pour {kind}')
                continue
            _, px, py, yaw, front = best
            if best[0] > 26:
                print(f'   {self.id} : {kind} posé à {best[0]:.0f} m')
            self.spot(kind, px, py, yaw)
            name = mark[3] if len(mark) > 3 else self.NAMES.get(kind)
            ex, ey = turn(0, -d / 2 - 1.3, yaw)
            if name and not any(p[0] == name for p in self.places):
                self.places.append((name, px + ex, py + ey))
            self.seen.append((kind, px, py))

    # ------------------------------------------------------------ Commerces et parcelles

    def stores(self, stores):
        """Les supermarchés et centres des environs, du bon côté, à la taille de grandes_surfaces.txt : le parking devant, s'il tient."""
        lat, lon = self.r['lieu']
        a = math.radians(self.r.get('angle', 0))
        for key, slat, slon in stores:
            x, y = (slon - lon) * 111320 * math.cos(math.radians(lat)), (slat - lat) * 110570
            x, y = x * math.cos(a) + y * math.sin(a), y * math.cos(a) - x * math.sin(a)
            gx, gy = max(0, min(self.w, self.x.to(x))), max(0, min(self.d, self.y.to(y)))
            look = STORES[key]
            w, d = look['w'], look['d']
            deep = 8 if look['parking'] and self.parking else 0
            wide = max(w, SIZES[look['parking']][0]) if deep else w
            best = self.near(gx, gy, wide, d + deep, .2, runs='DTR')
            if not best:
                raise NoRoom(f'{self.id} : pas de place pour {key}', key)
            _, px, py, yaw, front = best
            self.take(px, py, wide, d + deep, yaw)
            bx, by = turn(0, deep / 2, yaw)
            if deep:
                cx, cy = turn(0, -d / 2, yaw)
                self.shops.append(('-', look['parking'], px + cx, py + cy, yaw))
            self.shops.append((key, look['model'], px + bx, py + by, yaw))
            ex, ey = turn(1.5, deep / 2 - d / 2 - 1.2, yaw)
            self.places.append((look['name'], px + ex, py + ey))
            # Le couloir de la porte : 6 m de large, de la façade au trottoir d'en face.
            run = front[0]
            self.aisle(px + bx, py + by, d, yaw, DOORS.get(look['model'], 0.), deep + .2 + run['half'] + run['road'] + (WALK if run['kind'] != 'L' else 0))

    def aisle(self, x, y, depth, yaw, door, reach):
        mx, my = turn(door, -depth / 2 - reach / 2, yaw)
        self.aisles.append((x + mx, y + my, AISLE, reach, yaw))

    def in_aisle(self, p):
        """Un objet posé dans le couloir d'une porte de magasin ; le marquage au sol n'y gêne pas."""
        if p[0] in FREE and not p[0].startswith('passant'):
            return False
        size = SIZES[p[0]]
        # Un arbre ou un poteau compte pour son pied, le reste pour tout ce qu'on voit.
        w, d = (.6, .6) if size[3] == .5 else size[:2]
        return any(overlap(self.corners(p[1], p[2], w, d, p[3]), self.corners(*a)) for a in self.aisles)

    def heart(self):
        """Le carrefour principal."""
        x, y = self.r['carrefour']
        return self.x.to(x), self.y.to(y)

    def trade(self):
        x, y = self.heart()
        busy = ['kiosques', 'garba', 'maquis', 'kiosque', 'coiffure', 'telephones', 'etal']
        calm = ['kiosques', 'garba', 'maquis', 'kiosque', 'jardin']
        for kind in self.r.get('commerces', ['garba', 'kiosques'] if self.estate else calm if self.roomy or self.commune == 'plateau' else busy):
            w, d, _ = self.SPOTS[kind]
            best = self.near(x, y, w, d, .3, runs='DTR')
            if best:
                self.spot(kind, best[1], best[2], best[3])
            else:
                print(f'   {self.id} : pas de place pour {kind}')

    def sell(self):
        """Les parcelles à vendre, numérotées en suivant les rues. Autour d'un centre commercial, il n'y en a pas."""
        if not self.sold:
            return
        chosen = []
        flats = self.sold[0] is None
        w, d = (18.4, 12.4) if flats else (18., 16.) if self.roomy else (14., 12.)
        wanted = 5 if flats else len(self.sold)
        hx, hy = self.heart()
        avoid = self.r.get('loin', 0)
        for _ in range(wanted):
            def score(px, py, front):
                near = min((math.hypot(px - c[0], py - c[1]) for c in chosen), default=99)
                spread = max(0., 24 - near) * 1.5 if not self.estate else 0.
                # Le carrefour garde ses commerces : les terrains nus sont dans les petites rues.
                centre = 0. if self.estate else max(0., 42 - math.hypot(px - hx, py - hy)) * 2
                return (0 if front[0]['quiet'] else 25) + spread + centre + self.dice.random() * .01
            # Dans une cité, les adresses se suivent ; dans un quartier, elles sont dispersées.
            tx, ty = (chosen[-1][0], chosen[-1][1]) if self.estate and chosen else (hx, hy)
            best = self.near(tx, ty, w, d, .4, score, .1)
            if not best:
                raise NoRoom(f'{self.id} : place pour {len(chosen)} parcelles sur {wanted}')
            _, px, py, yaw, _ = best
            self.take(px, py, w, d, yaw)
            chosen.append((px, py, yaw))
        for i, land in enumerate(self.sold):
            px, py, yaw = chosen[i // 2 if flats else i]
            if flats:
                if i % 2 == 0:
                    self.put('immeuble_rue', px, py, yaw)
                dx, dy = turn(-4.5 if i % 2 == 0 else 4.5, -d / 2 - 1.6, yaw)
                ox, oy = turn(-4.5 if i % 2 == 0 else 4.5, 0, yaw)
                self.lots.append((px + ox, py + oy, yaw, 0, 0, px + dx, py + dy))
                continue
            if land:
                # Terre battue, herbe rase par plaques, gravats et bornes ; sur l'herbe, une clairière de terre aux bords irréguliers.
                if self.base not in ('Laterite', 'Grass'):
                    hw, hd = (w / 2, d / 2 + .3) if yaw in (0, 180) else (d / 2 + .3, w / 2)
                    self.zone('Laterite', px - hw, py - hd, px + hw, py + hd)
                self.lands.append(('terrain_herbe' if self.base == 'Grass' and self.roomy else 'terrain_nu', px, py, yaw))
            dx, dy = turn(0, -d / 2 - 1.7, yaw)
            self.lots.append((px, py, yaw, w, d, px + dx, py + dy))

    def gate(self):
        """Une cité est close, avec son portail sur la rue qui y entre."""
        if not self.estate:
            return
        sign = 'lieu_' + self.id.replace('/', '_')
        gx, gy, side = self.r['portail']
        # Le portail enjambe la rue, juste après l'entrée.
        for run in self.runs:
            along = run['row'] and side in 'OE' or not run['row'] and side in 'SN'
            if not along:
                continue
            knots = self.y if run['row'] else self.x
            if abs(knots.to(gy if run['row'] else gx) - run['at']) > 2:
                continue
            at = self.r.get('portail_a', 7.)
            s = at if side in 'SO' else (self.w if run['row'] else self.d) - at
            x, y, yaw = (s, run['at'], 90.) if run['row'] else (run['at'], s, 0.)
            self.put('portique', x, y, yaw, sign)
            for t in (-1, 1):
                dx, dy = turn(t * 4.9, 0, yaw)
            self.places.append(('Le portail', *((x + (3 if side == 'O' else -3), y - run['road'] - 1.2) if run['row'] else (x - run['road'] - 1.2, y + (3 if side == 'S' else -3)))))
            break
        # Le mur d'enceinte, là où il reste de la place.
        for s in np.arange(5.2, self.w - 5, 10.2):
            for y, yaw in ((.5, 180.), (self.d - .5, 0.)):
                self.wall(s, y, yaw)
        for s in np.arange(5.2, self.d - 5, 10.2):
            for x in (.5, self.w - .5):
                self.wall(x, s, 90.)

    def wall(self, x, y, yaw):
        if self.fits(x, y, 10, .4, yaw, 0.):
            self.take(x, y, 10, .4, yaw)
            self.put('cloture', x, y, yaw)

    # ------------------------------------------------------------ Les bâtiments ordinaires

    def small(self, usual):
        found = []
        for m in self.r.get('petits') or usual:
            # Sans raison d'y mettre des baraques, de petites maisons basses en dur, à la même taille.
            found += ['maison_basse_0', 'maison_basse_1', 'maison_basse_2'][self.shift % 3:] + ['maison_basse_0', 'maison_basse_1', 'maison_basse_2'][:self.shift % 3] if m == 'baraque' and not self.shacks else [m]
        return found

    def pick(self, building):
        small, medium, large = HOMES[self.homes]
        area = building[2] if building else 180
        limits = self.r.get('tailles', (90, 300))
        return self.dice.choice(small if area < limits[0] else medium if area < limits[1] else large)

    def settle(self):
        """Borde chaque rue d'après les vrais bâtiments, puis remplit le cœur des îlots."""
        empty = self.r.get('vide', 40. if self.homes in ('cours', 'mixte', 'immeubles', 'baraques') else 22.)
        most = self.r.get('maisons', 58)
        gap = self.r.get('ecart', (.15, .7))
        order = sorted(self.runs, key=lambda run: 'DTRL'.index(run['kind']))
        placed = 0
        for run in order:
            for side in (-1, 1):
                s = run['a'] + .4
                while s < run['b'] and placed < most:
                    edge = run['at'] + side * run['half']
                    x, y = (s, edge) if run['row'] else (edge, s)
                    yaw = (0. if side > 0 else 180.) if run['row'] else (90. if side > 0 else -90.)
                    building, away = self.look(x, y, yaw)
                    if away > empty:
                        s += 3
                        continue
                    done = False
                    models = [self.pick(building)] + self.small(LESS[self.homes])
                    for model in models:
                        w, d = SIZES[model][:2]
                        cx, cy = (s + w / 2, edge) if run['row'] else (edge, s + w / 2)
                        tilt = self.tilt(building, yaw)
                        setback = self.r.get('recul', .5) + abs(math.sin(math.radians(tilt))) * w / 2
                        dx, dy = turn(0, d / 2 + setback, yaw)
                        for lean in (tilt, 0.) if tilt else (0.,):
                            if self.fits(cx + dx, cy + dy, w, d, yaw + lean, .15):
                                self.take(cx + dx, cy + dy, w, d, yaw + lean, .1)
                                self.put(model, cx + dx, cy + dy, yaw + lean)
                                s += w + self.dice.uniform(*gap)
                                placed += 1
                                done = True
                                break
                        if done:
                            break
                    if not done:
                        s += 1
        # Le cœur des îlots : mêmes modèles, tournés vers la rue la plus proche.
        tries = [(x, y) for x in np.arange(4, self.w - 3, 1.5) for y in np.arange(4, self.d - 3, 1.5)]
        most += self.r.get('coeur', 14)
        for x, y in tries:
            if placed >= most:
                break
            building, away = self.look(x, y, None)
            if away > empty * .6:
                continue
            model = self.pick(building)
            w, d = SIZES[model][:2]
            yaw = self.toward(x, y)
            if self.fits(x, y, w, d, yaw, .8):
                self.take(x, y, w, d, yaw, .3)
                self.put(model, x, y, yaw)
                placed += 1
        # Les derniers vides entre les pâtés : petites maisons et baraques, serrées.
        r_small = self.small(FILL.get(self.homes, ['concession', 'maison_etage', 'baraque']))
        extra = 0 if self.r.get('aere') else self.r.get('serre', 6 if self.homes in ('villas', 'residences', 'pavillons', 'bureaux') else 22)
        for model in r_small:
            w, d = SIZES[model][:2]
            share = extra - max(4, extra // 3) if model.startswith('maison_basse') and model != r_small[-1] else 0
            for x, y in tries:
                if extra <= share:
                    break
                yaw = self.toward(x, y)
                for turned in (yaw, yaw + 90):
                    if self.fits(x, y, w, d, turned, .55):
                        self.take(x, y, w, d, turned, .2)
                        self.put(model, x, y, turned)
                        placed += 1
                        extra -= 1
                        break
        self.placed = placed

    def look(self, x, y, yaw):
        if yaw is not None:
            dx, dy = turn(0, 5, yaw)
            x, y = x + dx, y + dy
        return self.real.nearest(self.x.back(x), self.y.back(y))

    def tilt(self, building, yaw):
        """L'écart du vrai bâtiment avec sa rue, s'il est léger : les rues anciennes ne sont pas d'équerre."""
        if not building or self.estate:
            return 0.
        lean = -((building[3] + 45) % 90 - 45)
        return round(max(-7., min(7., lean)), 1) if 2 < abs(lean) < 14 else 0.

    def toward(self, x, y):
        best = min(self.runs, key=lambda r: abs((y if r['row'] else x) - r['at']))
        if best['row']:
            return 0. if y > best['at'] else 180.
        return 90. if x > best['at'] else -90.

    # ------------------------------------------------------------ La vie de la rue

    def street_life(self):
        r = self.r
        trees = r.get('arbres', ['arbre', 'palmier_a'])
        # Lampadaires des grandes voies, poteaux des petites rues.
        for run in self.runs:
            big = run['kind'] in 'DT'
            if run['kind'] == 'D':
                if self.over is not None and not run['row']:
                    continue
                s = run['a'] + 6
                i = 0
                while s < run['b'] - 3:
                    x, y = (s, run['at']) if run['row'] else (run['at'], s)
                    if (self.ground(x, y) == 'Grass' or self.ground(x, y) == 'Paving') and not (getattr(self, 'ring', None) and math.hypot(x - self.ring[0], y - self.ring[1]) < self.ring[2]):
                        if all(math.hypot(x - p[1], y - p[2]) > 4 for p in self.props):
                            self.put('lampadaire' if i % 2 else 'palmier_a', x, y, 0 if run['row'] else 90)
                        i += 1
                    s += 8
                continue
            space, s, side = (17, run['a'] + 7, -1) if big else (24, run['a'] + 10, 1)
            while s < run['b'] - 4:
                off = run['at'] + side * (run['road'] + (.5 if run['kind'] != 'L' else -.3))
                x, y = (s, off) if run['row'] else (off, s)
                if self.ground(x, y) not in ('Tarmac', 'Water') and all(math.hypot(x - p[1], y - p[2]) > max(SIZES[p[0]][:2]) / 2 + 1 for p in self.props):
                    if big:
                        self.put('lampadaire', x, y, (0 if side < 0 else 180) if run['row'] else (90 if side > 0 else -90) + 180)
                    elif run['row']:
                        self.put('poteau_bois', x, y, 0)
                    else:
                        self.put('poteau_bois', x, y, 90)
                if big:
                    side = -side
                s += space
        # Panneau au nom du quartier, près du carrefour.
        hx, hy = self.heart()
        if not self.estate:
            best = self.near(hx, hy, 4.4, .6, .1, pad=.1)
            if best:
                self.take(best[1], best[2], 4.4, .6, best[3])
                # Rien devant le nom : pas de poteau à côté.
                self.props = [p for p in self.props if p[0] not in ('poteau_bois', 'lampadaire') or math.hypot(p[1] - best[1], p[2] - best[2]) > 6]
                self.put('panneau', best[1], best[2], best[3], 'lieu_' + self.id.replace('/', '_'))
        # Passages piétons, de part et d'autre du carrefour.
        for run in self.runs:
            if run['kind'] not in 'DT' or abs((hy if run['row'] else hx) - run['at']) > 3:
                continue
            other = [o for o in self.runs if o['row'] != run['row'] and abs((hx if run['row'] else hy) - o['at']) < 3]
            if not other or getattr(self, 'ring', None):
                continue
            for lane in ((-5, 5) if run['kind'] == 'D' else (0,)):
                s = other[0]['at'] - other[0]['road'] - 2.6
                if s > 2:
                    self.put('passage_pieton', *((s, run['at'] + lane, 0) if run['row'] else (run['at'] + lane, s, 90)))
        # Des arbres dans ce qui reste de vide.
        wanted = r.get('verdure', 14)
        spots = [(x, y) for x in np.arange(2.5, self.w - 2, 2.) for y in np.arange(2.5, self.d - 2, 2.)]
        self.dice.shuffle(spots)
        for x, y in spots:
            if wanted <= 0:
                break
            if self.fits(x, y, 3.4, 3.4, 0, 0.):
                self.take(x, y, 5, 5, 0)
                self.put(self.dice.choice(trees), x, y, self.dice.randrange(0, 360, 10))
                wanted -= 1
        if self.shore:
            side, wide, bank = self.shore
            length = self.w if side in 'SN' else self.d
            for i in range(r.get('palmiers_rive', 5)):
                s = length * (i + .5) / 5 + self.dice.uniform(-2, 2)
                o = wide + bank * .55
                x, y = {'S': (s, o), 'N': (s, self.d - o), 'O': (o, s), 'E': (self.w - o, s)}[side]
                if all(math.hypot(x - p[1], y - p[2]) > max(SIZES[p[0]][:2]) / 2 + 1 for p in self.props) and self.ground(x, y) != 'Tarmac':
                    self.put('palmier_b' if i % 2 else 'palmier_a', x, y, i * 50)
        # La foule et les vendeuses, serrées autour du carrefour et des repères.
        crowd = r.get('foule', 8 if self.estate or self.roomy or self.commune == 'plateau' else 24)
        spots = [(hx, hy)] + [s[1:] for s in self.seen if s[0] in ('marche', 'etals', 'petitmarche', 'gare_gbaka', 'gare_woro', 'taxis')]
        shades = 0
        for run, side, s, x, y, yaw in sorted(self.fronts(), key=lambda f: min(math.hypot(f[3] - a, f[4] - b) for a, b in spots)):
            if shades >= crowd * .55 or run['kind'] == 'L':
                break
            dx, dy = turn(0, -1.05, yaw)
            x, y = x + dx, y + dy
            if not (2 < x < self.w - 2 and 2 < y < self.d - 2) or self.ground(x, y) != 'Paving' or any(math.hypot(x - p[1], y - p[2]) < (3.3 if p[0] == 'parasol' else 2.2 if max(SIZES[p[0]][:2]) < 5 else 4.) for p in self.props):
                continue
            if any(self.ground(x + a, y + b) == 'Tarmac' for a in (-1.35, 0, 1.35) for b in (-1.35, 0, 1.35)) or any(math.hypot(x - l[5], y - l[6]) < 2.6 for l in self.lots):
                continue
            self.put('parasol', x, y, yaw)
            sx, sy = turn(1.55, 0, yaw)
            if self.ground(x + sx, y + sy) == 'Paving':
                self.put('vendeuse' if shades % 3 else 'vendeur', x + sx, y + sy, yaw)
            shades += 1
        people = 0
        for i in range(900):
            if people >= crowd:
                break
            near = [q for q in self.runs if abs(q['at'] - (hy if q['row'] else hx)) < 34]
            run = self.dice.choice(near if i % 4 else self.runs)
            middle = (hx if run['row'] else hy) if i % 4 else (run['a'] + run['b']) / 2
            s, side = self.dice.gauss(middle, 15 if i % 4 else 40), self.dice.choice((-1, 1))
            if not run['a'] < s < run['b']:
                continue
            off = run['at'] + side * (run['road'] + (self.dice.uniform(.6, 2.2) if run['kind'] != 'L' else -1))
            x, y = (s, off) if run['row'] else (off, s)
            if 1 < x < self.w - 1 and 1 < y < self.d - 1 and all(self.ground(x + a, y + b) not in ('Tarmac', 'Water') for a in (-.3, .3) for b in (-.3, .3)) and all(math.hypot(x - p[1], y - p[2]) > (1.75 if p[0] == 'parasol' else .9) for p in self.props if max(SIZES[p[0]][:2]) < 6):
                self.put('passante' if people % 2 else 'passant', x, y, self.dice.randrange(360))
                people += 1

    # ------------------------------------------------------------ Vérifier et écrire

    def blocked(self):
        cells = np.zeros((self.w, self.d), bool)
        for i in range(self.w):
            for j in range(self.d):
                cells[i, j] = self.ground(i + .5, j + .5) in ('Water', 'Pool', 'Trench')
        boxes = [(p[1], p[2], p[3], SIZES[p[0]][3], SIZES[p[0]][4]) for p in self.props + [s[1:] for s in self.shops] if SIZES[p[0]][3] > 0] + [(l[0], l[1], l[2], l[3], l[4]) for l in self.lots if l[3]]
        gx, gy = np.meshgrid(np.arange(self.w) + .5, np.arange(self.d) + .5, indexing='ij')
        for x, y, yaw, w, d in boxes:
            a = math.radians(yaw)
            dx, dy = gx - x, gy - y
            cells |= (np.abs(dx * math.cos(a) - dy * math.sin(a)) < w / 2 + MARGIN) & (np.abs(dx * math.sin(a) + dy * math.cos(a)) < d / 2 + MARGIN)
        return cells

    def finish(self):
        # Personne ne se tient dans un meuble ni sur la chaussée.
        folk = ('passant', 'passante', 'vendeur', 'vendeuse', 'danseur')
        solid = [p for p in self.props if p[0] not in folk + ('assis', 'assise') and SIZES[p[0]][3] > .6]
        self.props = [p for p in self.props if p[0] not in folk + ('poteau_bois',) or all(self.ground(p[1] + i, p[2] + j) != 'Tarmac' for i in (-.35, .35) for j in (-.35, .35))
                      and not any(math.hypot(p[1] - q[1], p[2] - q[2]) < 12 and overlap(self.corners(p[1], p[2], .5, .5, p[3]), self.corners(q[1], q[2], *SIZES[q[0]][3:5], q[3])) for q in solid)]
        self.props = [p for p in self.props if not self.in_aisle(p)]
        # Une pirogue flotte : aucune n'est posée sur un ponton.
        self.props = [p for p in self.props if p[0] != 'pirogue' or all(self.ground(p[1] + i, p[2]) != 'Wood' for i in (-3.2, 0, 3.2))]
        cells = self.blocked()
        hx, hy = self.heart()
        # Arrivée : sur un trottoir, près du carrefour, avec un repère en vue.
        target = self.seen[0][1:] if self.seen else (hx, hy)
        if 'arrivee' in self.r:
            hx, hy = self.x.to(self.r['arrivee'][0]), self.y.to(self.r['arrivee'][1])
        best = None
        for i in range(2, self.w - 2):
            for j in range(2, self.d - 2):
                x, y = i + .5, j + .5
                if self.ground(x, y) in ('Tarmac', 'Grass', 'Sand') and not (self.ground(x, y) == 'Sand' and self.base == 'Sand') or cells[i - 1:i + 2, j - 1:j + 2].any():
                    continue
                cost = math.hypot(x - hx, y - hy) + .25 * math.hypot(x - target[0], y - target[1])
                if best is None or cost < best[0]:
                    best = (cost, i, j)
        _, si, sj = best
        self.spawn = (si + .5, sj + .5)
        reach = np.zeros_like(cells)
        reach[si, sj] = True
        queue = deque([(si, sj)])
        while queue:
            i, j = queue.popleft()
            for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
                if 0 <= a < self.w and 0 <= b < self.d and not cells[a, b] and not reach[a, b]:
                    reach[a, b] = True
                    queue.append((a, b))
        open_cells = np.argwhere(reach)

        def snap(x, y, far=6.):
            gap = np.hypot(open_cells[:, 0] + .5 - x, open_cells[:, 1] + .5 - y)
            k = int(gap.argmin())
            if gap[k] > far:
                return None
            return (x, y) if gap[k] < .5 and reach[int(x), int(y)] else (open_cells[k][0] + .5, open_cells[k][1] + .5)

        doors = []
        for n, lot in enumerate(self.lots):
            door = snap(lot[5], lot[6], 3.)
            if not door:
                raise NoRoom(f'{self.id} : parcelle {n + 1} sans accès')
            doors.append(lot[:5] + door)
        self.lots = doors
        places = [('Le carrefour' if not self.estate else 'La rue principale',) + self.spawn] + sorted(self.places, key=lambda p: p[0] not in {look['name'] for look in STORES.values()})
        self.places = []
        for name, x, y in places[:7]:
            spot = snap(max(1, min(self.w - 1, x)), max(1, min(self.d - 1, y)), 9.)
            if spot:
                self.places.append((name,) + spot)
            else:
                print(f'   {self.id} : {name} hors d\'atteinte')
        far = [p for p in self.places if math.hypot(p[1] - self.spawn[0], p[2] - self.spawn[1]) > 22]
        for name, x, y in (('Le bout de la rue', self.w - 3, self.runs[0]['at']), ('L\'autre bout', 3, self.runs[0]['at'])):
            if len(self.places) < 3 or not far:
                spot = snap(x, y, 12.)
                if spot:
                    self.places.append((name,) + spot)
                    far.append(spot)
        self.check()

    def corners(self, x, y, w, d, yaw):
        return [(x + a, y + b) for a, b in (turn(sx * w / 2, sy * d / 2, yaw) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)))]

    def check(self):
        """Rien de plein ne se chevauche, rien de plein sur la chaussée."""
        solid = [(p[0], p[1], p[2], p[3], SIZES[p[0]][3], SIZES[p[0]][4]) for p in self.props + [s[1:] for s in self.shops] if SIZES[p[0]][3] > 0 and p[0] not in ('assis', 'assise')] + [('parcelle',) + l[:5] for l in self.lots if l[3]]
        for i, a in enumerate(solid):
            for b in solid[:i]:
                if math.hypot(a[1] - b[1], a[2] - b[2]) > (a[4] + a[5] + b[4] + b[5]) / 1.4:
                    continue
                if overlap(self.corners(*a[1:3], a[4] - .1, a[5] - .1, a[3]), self.corners(*b[1:3], b[4] - .1, b[5] - .1, b[3])):
                    print(f'   {self.id} : {a[0]} sur {b[0]} en {a[1]:.0f},{a[2]:.0f}')
        for name, x, y, yaw, w, d in solid:
            if name in ('giratoire', 'rond_point'):
                continue
            for px, py in self.corners(x, y, w, d, yaw) + [(x, y)]:
                if 0 <= px < self.w and 0 <= py < self.d and self.ground(px, py) == 'Tarmac':
                    print(f'   {self.id} : {name} sur la chaussée en {x:.0f},{y:.0f}')
                    break

    def colours(self):
        """Chaque quartier a sa palette : deux ou trois couleurs par genre de maison, et sa forme de mosquée. Choix du jeu, la carte ne les donne pas."""
        from quartiers_recettes import RECIPES
        rank = list(RECIPES).index(self.id)
        # Deux voisins de la liste n'ont jamais la même palette.
        pairs = {'concession': [(0, 1), (2, 3), (0, 3), (1, 2), (0, 2), (1, 3)], 'maison_etage': [(0, 1), (1, 2), (0, 2), (2,), (0,), (1,)],
                 'immeuble_rue': [(0, 1), (2, 3), (1, 4), (0, 3), (2, 4), (3, 4), (1, 2)]}
        dice, chosen = random.Random(self.id + ' couleurs'), self.r.get('couleurs', {})
        for prop in self.props:
            if prop[0] in pairs:
                prop[0] = f'{prop[0]}_{dice.choice(chosen.get(prop[0]) or pairs[prop[0]][rank % len(pairs[prop[0]])])}'
            elif prop[0] == 'mosquee_quartier':
                prop[0] = chosen.get('mosquee') or MOSQUES[rank % 3]

    def write(self):
        self.colours()
        self.props = [[m, x, y, round((yaw + 180) % 360 - 180, 1), '-'] for m, x, y, yaw in self.lands] + self.props
        # Le téléphone supporte 220 objets, magasins et tronçons de pont compris (36 par pont) : les derniers passants restent chez eux.
        for i in range(len(self.props) - 1, -1, -1):
            if len(self.props) + len(self.shops) <= 216 - 36 * len(self.decks):
                break
            if self.props[i][0] in ('passant', 'passante'):
                del self.props[i]
        n = lambda v: f'{v:.2f}'.rstrip('0').rstrip('.')
        out = [f'lieu {self.id} {self.w} {self.d} {n(self.spawn[0])} {n(self.spawn[1])} {"Laterite" if self.base == "Sand" else self.base}']
        # Le sable s'arrête au bord : au-delà, le jeu ne bâtit rien sur du sable et le quartier flotterait dans un désert.
        if self.base == 'Sand':
            out.append(f'sol Sand 1 1 {self.w - 1} {self.d - 1} 0')
        out += [f'sol {g} {n(a)} {n(b)} {n(c)} {n(d)} {int(line)}' for g, a, b, c, d, line in self.zones]
        out += [f'rond {g} {n(x)} {n(y)} {n(radius)}' for g, x, y, radius in self.rounds]
        out += [f'sol {g} {n(a)} {n(b)} {n(c)} {n(d)} 0' for g, a, b, c, d in self.strips]
        out += [f'pont {kind} {n(width)} {sign} ' + ' '.join(n(p) for p in points) for kind, width, sign, points in self.decks]
        out += [f'objet {m} {n(x)} {n(y)} {n(yaw)} {sign}' for m, x, y, yaw, sign in self.props]
        out += [f'objet {m} {n(x)} {n(y)} {n((yaw + 180) % 360 - 180)} -' if k == '-' else f'magasin {k} {m} {n(x)} {n(y)} {n((yaw + 180) % 360 - 180)}' for k, m, x, y, yaw in self.shops]
        out += ['terrain ' + ' '.join(n(v) for v in lot) for lot in self.lots]
        out += [f'endroit {n(x)} {n(y)} {name}' for name, x, y in self.places]
        return '\n'.join(out)


def overlap(a, b):
    for shape in (a, b):
        for i in range(4):
            (x0, y0), (x1, y1) = shape[i], shape[(i + 1) % 4]
            nx, ny = y0 - y1, x1 - x0
            pa, pb = [nx * x + ny * y for x, y in a], [nx * x + ny * y for x, y in b]
            if max(pa) <= min(pb) or max(pb) <= min(pa):
                return False
    return True


class NoRoom(Exception):
    pass


def nearby(folder, id):
    """Les deux vrais magasins les plus proches, à moins de 900 m, d'enseignes différentes : (enseigne, latitude, longitude)."""
    path = os.path.join(folder, 'magasins.json')
    if not os.path.exists(path):
        return []
    found = []
    for shop in sorted(json.load(open(path, encoding='utf8')), key=lambda s: s['m']):
        if shop['q'] != id or shop['m'] > 900:
            continue
        # Le nom exact d'abord, l'enseigne ensuite.
        key = NAMED['adresse'].get(shop['n']) or NAMED['enseigne'].get(shop['k'])
        if not key:
            print(f"   {id} : {shop['n']} n'a pas de clé dans grandes_surfaces.txt")
        elif key not in [f[0] for f in found]:
            found.append((key, shop['lat'], shop['lon']))
    return found[:2]


def main():
    sys.path.insert(0, HERE)
    from quartiers_recettes import RECIPES
    folder, only = sys.argv[1], sys.argv[2:]
    from quartiers_centres import recipes
    RECIPES.update(recipes(folder))
    path = os.path.join(ASSETS, 'Resources', 'quartiers.txt')
    done = {}
    if os.path.exists(path):
        for part in re.split(r'\n(?=lieu )', open(path, encoding='utf8').read()):
            if part.startswith('lieu '):
                done[part.split()[1]] = part.strip()
    areas = read_areas()
    for id, recipe in RECIPES.items():
        if only and id not in only:
            continue
        near, grow, parking = recipe.get('centres') or ([] if areas[id][0] else nearby(folder, id)), 0, True
        # Un magasin ne prend jamais la place d'une parcelle à vendre.
        while True:
            try:
                plan = Plan(id, recipe, folder, *areas[id], near, grow, parking)
                break
            except NoRoom as problem:
                plan = None
                # D'abord des pâtés un peu plus longs, puis pas de parking, puis un magasin de moins.
                grow += 1
                if grow > 3 and not near:
                    print('ABANDON', problem)
                    break
                if grow > 3 and parking:
                    grow, parking = 0, False
                elif grow > 3:
                    gone = problem.args[1] if len(problem.args) > 1 else near[-1][0]
                    print(f'   {id} : {gone} ne tient pas')
                    near, grow, parking = [shop for shop in near if shop[0] != gone], 0, True
        if not plan:
            continue
        if near:
            print(f"   {id} : {', '.join(k for k, *_ in near)}{'' if parking else ', sans parking'}")
        done[id] = plan.write()
        print(f'{id} : {plan.w} x {plan.d} m, {plan.placed} maisons, {len(plan.props)} objets, {len(plan.zones)} sols')
    head = '# Rues des quartiers et des cités. Données © les contributeurs d\'OpenStreetMap, licence ODbL. Générées par Outils/quartiers_osm.py.\n'
    with open(path, 'w', encoding='utf8', newline='\n') as file:
        file.write(head + '\n'.join(done[id] for id in areas if id in done) + '\n')
    print(len(done), 'lieux sur', len(areas), os.path.getsize(path) // 1024, 'Ko')


if __name__ == '__main__':
    main()
