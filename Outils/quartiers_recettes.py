"""Ce qui fait reconnaître chaque quartier : ses rues, relevées sur OpenStreetMap, ses repères et son habitat.

Mètres réels autour de « lieu » (latitude, longitude), une fois la carte tournée de « angle » degrés.
h : rues qui vont d'ouest en est, v : du sud au nord, chacune (place, début, fin, genre) ; None = jusqu'au bord.
Genre : D boulevard à deux chaussées, T grande rue, R rue goudronnée, L ruelle de terre.
"""

RECIPES = {
    'yopougon/siporex': dict(
        extrait='yopougon_siporex', lieu=(5.3542, -4.0746), habitat='immeubles', tailles=(60, 160),
        h=[(170, None, None, 'D'), (-20, 60, None, 'R')], v=[(-60, None, 170, 'R'), (60, None, None, 'D'), (150, None, 170, 'R')], bords=(26, 22, 22, 30),
        carrefour=(60, 170), arrivee=(35, 190),
        reperes=[('pharmacie', 28, 145), ('gare_gbaka', 10, 240), ('marche', -90, 230), ('etals', 110, 230), ('taxis', 100, 150), ('etals', -20, 150), ('petitmarche', 85, 210), ('petitmarche', 100, 60)]),
    'abobo/anador': dict(
        extrait='abobo_anador', lieu=(5.4108, -4.0143), habitat='immeubles', tailles=(70, 170),
        h=[(85, None, None, 'T'), (-160, None, None, 'R')], v=[(-200, None, None, 'D'), (55, None, 85, 'R'), (55.1, 85, None, 'R')], bords=(20, 18, 14, 44),
        carrefour=(-200, 85), arrivee=(-120, 60), ouvrages=[('echangeur', -200, 85), ('arc', 'immeuble_c', 14, 82), ('terrain', -40, 230, 32, 22)],
        reperes=[('eglise', 24, -122), ('pharmacie', 100, 60), ('mosquee', 246, 41)]),
}
