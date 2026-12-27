"""Ce qui fait reconnaître chaque quartier et chaque cité : ses rues, relevées sur OpenStreetMap, ses repères et son habitat.

Mètres réels autour de « lieu » (latitude, longitude), une fois la carte tournée de « angle » degrés.
h : rues qui vont d'ouest en est, v : du sud au nord, chacune (place, début, fin, genre) ; None = jusqu'au bord du plan.
Genre : D boulevard à deux chaussées, T grande rue, R rue goudronnée, L ruelle de terre.
reperes : (ensemble de Outils/quartiers_osm.py, x, y) à leur vraie place ; l'outil les pose au bord de rue le plus proche.
source : « vérifié » = rues et repères relevés ; « composé » = rien de sûr, plan imaginé. trait : ce qui le fait reconnaître.
"""

N = None

RECIPES = {
    # ------------------------------------------------------------ Abobo
    'abobo/pk18': dict(
        extrait='abobo_pk18', lieu=(5.4504, -4.0652), angle=14, habitat='cours', source='vérifié',
        trait='Trame serrée au nord de la grande rue, deux mosquées et une école, l\'autoroute au bout est',
        h=[(-180, N, N, 'T'), (-13, N, N, 'R')], v=[(-48, -180, N, 'R'), (82, -180, N, 'R'), (255, N, -180, 'T')], carrefour=(82, -180),
        reperes=[('mosquee', -37, -195), ('ecole', 150, -10), ('chapelle', -5, -112), ('etals', 110, -200), ('gare_gbaka', 230, -170)]),
    'abobo/avocatier': dict(
        extrait='abobo_avocatier', lieu=(5.4439, -4.0298), angle=-7, habitat='cours', source='vérifié (rues et espace vert ; étals et gare composés)',
        trait='Le coude de la grande rue, qui monte puis file vers l\'est, et le grand espace vert dans l\'angle, au milieu des petites maisons serrées',
        h=[(140, -60, N, 'T'), (10, N, N, 'R'), (-130, N, -60, 'R')], v=[(-60, N, 140, 'T'), (120, 10, 140, 'R')], carrefour=(-60, 140), bords=(26, 18, 15, 22),
        ouvrages=[('pelouse', 119, -75, 34, 28)], reperes=[('etals', -20, 120), ('gare_woro', 20, 160)]),
    'abobo/anador': dict(
        extrait='abobo_anador', lieu=(5.4108, -4.0143), habitat='immeubles', tailles=(70, 170), source='vérifié',
        trait='L\'échangeur en rond-point, le long bâtiment courbe et le terrain vert au nord-est, l\'église plus bas à l\'est (la voie rapide passe tout droit à plat : la carte n\'indique ni pont ni tunnel)',
        h=[(85, N, N, 'T'), (-160, N, N, 'R')], v=[(-200, N, N, 'D'), (55, N, 85, 'R'), (55.1, 85, N, 'R')], bords=(20, 18, 14, 44),
        carrefour=(-200, 85), arrivee=(-120, 60), ouvrages=[('echangeur', -200, 85, 11, 7), ('arc', 'maison_etage', 14.4, 60), ('terrain', -40, 230, 32, 22)],
        reperes=[('eglise', 24, -122), ('pharmacie', 100, 60), ('mosquee', 246, 41)]),
    'abobo/ndotre': dict(
        extrait='abobo_ndotre', lieu=(5.4456, -4.072), angle=13, habitat='cours', source='vérifié ; pont d\'après photos',
        trait='Le pont en béton au-dessus de la grande voie, le petit marché et la gare de taxis à son pied, les ruelles vers l\'ouest', ouvrages=[('pont_axe',)],
        h=[(190, N, N, 'T'), (-140, N, N, 'R')], v=[(-43, N, 190, 'R'), (85, -140, 190, 'R'), (212, N, N, 'D')], bords=(18, 24, 22, 20), carrefour=(212, -140), arrivee=(190, -165),
        reperes=[('gare_woro', 175, -196), ('petitmarche', 235, -224), ('etals', 235, -157), ('gare_gbaka', 235, 160), ('ecole', -140, 200), ('pharmacie', 15, -250), ('chapelle', -60, -220)]),

    # ------------------------------------------------------------ Adjamé
    'adjame/williamsville': dict(
        extrait='adjame_williamsville', lieu=(5.3687, -4.0238), angle=4, habitat='mixte', source='vérifié',
        trait='Le rond-point sur la grande rue, le stade au sud, les longues cours alignées',
        h=[(103, N, N, 'R'), (-155, N, N, 'T')], v=[(-67, N, 103, 'R'), (106, N, N, 'R')], blocs=(16, 34), bords=(20, 18, 28, 16), carrefour=(20, -155), arrivee=(-40, -130),
        ouvrages=[('rondpoint', 20, -155), ('terrain', 15, -265, 30, 18)], reperes=[('etals', 147, 43), ('eglise', 190, -175), ('pharmacie', -140, 45), ('ecole', 200, -165)]),
    'adjame/bracodi': dict(
        extrait='adjame_bracodi', lieu=(5.3616, -4.0252), angle=-19, habitat='mixte', source='vérifié',
        trait='La passerelle des piétons au-dessus de l\'autoroute, au nord ; le grand marché au sud-ouest, la mosquée derrière, l\'école et son terrain de sport',
        h=[(199, N, N, 'D'), (-24, N, N, 'T'), (-125, N, N, 'R')], v=[(-53, N, N, 'R'), (85, N, -24, 'R')], bords=(28, 18, 22, 20), ouvrages=[('passerelle', -92), ('terrain', 23, -160, 26, 16)], carrefour=(-53, -24),
        reperes=[('marche', -100, -100), ('mosquee', -85, -175), ('eglise', 75, -230), ('ecole', -4, -149), ('station', -47, 150), ('petitmarche', -80, -10), ('gare_woro', 30, 0)]),
    'adjame/bromakote': dict(
        extrait='adjame_bromakote', lieu=(5.3524, -4.0305), angle=11, habitat='cours', source='vérifié',
        trait='Les trois châteaux d\'eau côte à côte au nord, les écoles groupées à leur pied, les petites cours serrées, le boulevard à l\'ouest',
        h=[(97, N, N, 'T'), (-68, -210, N, 'R')], v=[(-210, N, N, 'D'), (0, N, 97, 'R')], bords=(16, 32, 18, 56), carrefour=(0, 97),
        reperes=[('chateau', -46, 289), ('chateau', -74, 254), ('chateau', -39, 291), ('ecole', 28, 177), ('ecole', 74, 146), ('pharmacie', 48, 80), ('mosquee', -271, -164), ('station', -180, -120), ('etals', -40, 80)]),
    'adjame/saint-michel': dict(
        extrait='adjame_saint-michel', lieu=(5.3455, -4.022), angle=-11, habitat='immeubles', tailles=(50, 90), ecart=(.05, .25), source='vérifié',
        trait='L\'église au bord de la grande rue qui descend, la chapelle blanche en face, les immeubles à boutiques serrés, la pharmacie au carrefour du haut',
        h=[(97, N, N, 'R'), (-37, N, N, 'R')], v=[(-85, N, N, 'T'), (43, -37, N, 'R')], bords=(22, 24, 26, 18), carrefour=(-85, -37), arrivee=(-60, -50),
        reperes=[('eglise', -35, -110), ('chapelle', -147, -42), ('boulangerie', -195, -100), ('quincaillerie', -20, 236), ('pharmacie', -89, 92), ('mosquee', 204, 97), ('etals', -110, -60), ('gare_gbaka', -110, 40)]),

    # ------------------------------------------------------------ Attécoubé
    'attecoube/locodjro': dict(
        extrait='attecoube_locodjro2', lieu=(5.3260, -4.0425), angle=-1, habitat='village', vide=999, source='vérifié (rues) ; maisons composées', eau=[('S', 11, 'Sand', 6)], pirogues=6,
        trait='Un village ébrié au bord de la lagune : les pirogues, l\'apatam sous les palmiers, les cours sur le damier de terre',
        h=[(185, N, N, 'R'), (39, -62, 38, 'L'), (-110, N, N, 'R')], v=[(-62, -110, 185, 'R'), (38, -110, 185, 'R')], bords=(20, 20, 32, 15), carrefour=(-62, -110), arbres=['palmier_a', 'palmier_b', 'arbre'],
        ouvrages=[('sol', 'Wood', -34, 2, -12, 13)],
        reperes=[('apatam', 0, -130), ('petitmarche', -80, -125), ('chapelle', 60, 60), ('fromager', -80, 60)]),
    'attecoube/boribana': dict(
        extrait='attecoube_boribana', lieu=(5.3492, -4.0402), angle=7, habitat='baraques', vide=999, serre=34, ruelles='Laterite', source='vérifié (voies) ; maisons composées, démoli en 2024',
        trait='Tel qu\'avant sa démolition : les baraques serrées entre la lagune et la voie rapide, ses ruelles de terre et ses pirogues',
        h=[(90, -130, 43, 'L'), (0, -130, 43, 'L'), (-90, -130, N, 'R')], v=[(-130, -90, 90, 'L'), (-53, -90, N, 'L'), (43, N, N, 'D')], blocs=(15, 20), bords=(22, 18, 18, 18), eau=[('O', 9, 'Laterite', 3)], carrefour=(43, -90), arrivee=(15, -75),
        reperes=[('mosquee', -90, 60), ('etals', 25, -110), ('petitmarche', -30, 20)]),
    'attecoube/mossikro': dict(
        extrait='attecoube_mossikro', lieu=(5.337, -4.0493), angle=17, habitat='baraques', vide=999, serre=60, source='composé, choix laissé par le créateur (rues d\'après OpenStreetMap)',
        trait='Les maisons accrochées à la pente sur quatre terrasses, le grand escalier au milieu, la lagune en bas',
        h=[(30, N, N, 'L'), (-56, N, N, 'R')], v=[(-115, -56, 30, 'L'), (-21, -56, 30, 'R'), (85, -56, 30, 'L')], blocs=(20, 27), bords=(16, 16, 30, 28), eau=[('S', 11, 'Sand', 4)], pirogues=6, carrefour=(-21, -10), arrivee=(-21, 20),
        ouvrages=[('flanc', -21)], commerces=['maquis', 'kiosques', 'garba', 'kiosque', 'coiffure', 'etal'], reperes=[('petitmarche', -60, 10), ('etals', 20, 10), ('fromager', -70, -75)]),
    'attecoube/sante': dict(
        extrait='attecoube_sante2', lieu=(5.3333, -4.0392), angle=-2, habitat='cours', vide=999, source='vérifié (rues, église, école) ; maisons composées',
        trait='Au-dessus de la baie : la lagune à l\'est, l\'église et l\'école au bord de la grande rue',
        h=[(51, N, 39, 'R'), (-180, N, N, 'T')], v=[(-76, -180, N, 'R'), (39, -180, N, 'R')], bords=(20, 38, 20, 18), eau=[('E', 9, 'Sand', 4)], carrefour=(39, -180), arrivee=(20, -150),
        reperes=[('eglise', 90, -150), ('ecole', -40, -160), ('pharmacie', -100, -160), ('etals', -20, -200), ('gare_woro', 60, -200)]),

    # ------------------------------------------------------------ Bingerville
    'bingerville/feh-kesse': dict(
        extrait='bingerville_feh-kesse', lieu=(5.3733, -3.9101), angle=-7, habitat='villas', sol='Grass', source='vérifié',
        trait='La grande route de Bingerville sur la gauche, la station et l\'église à l\'entrée, les villas neuves derrière',
        h=[(90, N, N, 'R'), (-120, N, N, 'R')], v=[(-160, N, N, 'T'), (50, N, N, 'R')], carrefour=(-160, 90), reperes=[('station', -195, 140), ('eglise', -140, 160), ('pharmacie', -70, -150), ('gare_woro', -190, 60)]),
    'bingerville/akandje': dict(
        extrait='bingerville_akandje2', lieu=(5.4153, -3.8957), angle=-27, habitat='village', sol='Grass', vide=40, source='vérifié (rues) ; repères composés', eau=[('N', 10, 'Sand', 6)], pirogues=5,
        trait='La route qui finit au village, les cours blotties contre la lagune, les pirogues au nord',
        h=[(-37, -44, 125, 'R'), (-94, N, N, 'R')], v=[(-44, N, -37, 'T'), (125, -94, -37, 'R')], bords=(24, 22, 20, 40), blocs=(20, 40), carrefour=(-44, -37), arbres=['palmier_a', 'palmier_b', 'arbre', 'bambou'], verdure=26,
        reperes=[('apatam', 0, 0), ('chapelle', 60, 0), ('petitmarche', -70, -60), ('fromager', 100, 0)]),
    'bingerville/gbagba': dict(
        extrait='bingerville_gbagba', lieu=(5.3502, -3.8885), angle=-9, habitat='village', tailles=(80, 260), source='vérifié (rues, maisons) ; repères composés',
        trait='Le vieux village serré autour de ses quatre rues, le grand fromager au milieu',
        h=[(88, N, N, 'R'), (-100, N, N, 'R')], v=[(-55, N, N, 'R'), (113, N, N, 'R')], carrefour=(-55, 88), foule=18, serre=18,
        reperes=[('fromager', -30, 60), ('apatam', -80, 60), ('etals', -80, 110), ('eglise', 60, 110)]),
    'bingerville/ana': dict(
        extrait='bingerville_ana', lieu=(5.3263, -3.8787), angle=-37, habitat='village', sol='Grass', source='vérifié (rues, maisons) ; repères composés',
        trait='Deux longues rues parallèles, le village entre les deux, les champs autour',
        h=[(42, N, N, 'R'), (-28, N, N, 'R')], v=[(8, 42, N, 'R'), (155, -28, 42, 'R')], bords=(40, 22, 24, 24), carrefour=(8, 42), arbres=['palmier_a', 'arbre', 'bambou', 'palmier_b'], verdure=26,
        reperes=[('apatam', 20, 60), ('chapelle', -60, 60), ('petitmarche', -20, 25), ('fromager', 110, 60)]),

    # ------------------------------------------------------------ Cocody
    'cocody/angre': dict(
        extrait='cocody_angre', lieu=(5.4054, -3.9836), angle=27, habitat='residences', sol='Grass', source='vérifié (château d\'eau rapproché)',
        trait='Le château d\'eau, la mosquée et l\'église presque côte à côte, la grande rue en pente',
        h=[(81, N, N, 'R'), (-150, N, N, 'T')], v=[(15, -150, N, 'R'), (114, N, N, 'T')], bords=(30, 24, 22, 24), carrefour=(114, 81), arrivee=(95, 60),
        reperes=[('mosquee', 45, 65), ('eglise', 45, -20), ('chateau', 80, 140), ('pharmacie', 135, -35), ('ecole', -40, 100)]),
    'cocody/deux-plateaux': dict(
        extrait='cocody_deux-plateaux', lieu=(5.3697, -3.992), angle=-16, habitat='residences', sol='Paving', source='vérifié',
        trait='La grande rue commerçante à l\'est, ses immeubles et restaurants, les villas au calme derrière',
        h=[(190, N, N, 'R'), (-110, N, N, 'R')], v=[(-43, -110, 190, 'R'), (205, N, N, 'D')], bords=(24, 26, 24, 22), carrefour=(205, -110), arrivee=(180, -90),
        reperes=[('pharmacie', 225, 20), ('ecole', 145, -40), ('jardin', 60, 60)], commerces=['kiosques', 'maquis', 'garba', 'maquis', 'kiosque']),
    'cocody/riviera': dict(
        extrait='cocody_riviera', lieu=(5.3465, -3.9748), angle=33, habitat='villas', sol='Grass', source='vérifié',
        trait='Le golf à l\'ouest de la grande rue, les villas serrées à l\'est, le marché du village au sud',
        h=[(32, -40, N, 'R'), (-105, -40, N, 'R')], v=[(-40, N, N, 'T'), (120, N, N, 'R')], bords=(46, 24, 24, 24), carrefour=(-40, 32),
        ouvrages=[('golf',)], reperes=[('pharmacie', -10, -50), ('station', 0, 140), ('marche', 55, -200)]),
    'cocody/blockhaus': dict(
        extrait='cocody_blockhaus', lieu=(5.3232, -4.0018), angle=4, habitat='village', source='vérifié', eau=[('S', 11, 'Sand', 6)], pirogues=6,
        trait='Le rond-point à l\'entrée du village, les cours serrées qui descendent à la lagune, le quai et ses pirogues',
        h=[(92, -50, N, 'R'), (-98, N, N, 'R')], v=[(-50, -98, N, 'T'), (120, -98, 92, 'R')], bords=(36, 24, 38, 22), carrefour=(-50, -98), arrivee=(-10, -80), foule=18, serre=16,
        ouvrages=[('rondpoint', -50, -98)], reperes=[('apatam', -90, -130), ('chapelle', -110, 20), ('etals', 100, 60), ('pharmacie', -20, -50), ('ecole', -110, 0)]),

    # ------------------------------------------------------------ Koumassi
    'koumassi/remblais': dict(
        extrait='koumassi_remblais', lieu=(5.3004, -3.9644), angle=13, habitat='immeubles', tailles=(110, 260), source='vérifié (château d\'eau du Grand Carrefour rapproché)',
        trait='Le damier bien droit, les mosquées au carrefour, le château d\'eau, la grande rue à l\'est',
        h=[(61, N, N, 'R'), (-77, N, N, 'R')], v=[(17, N, N, 'R'), (80, -77, N, 'R'), (143, N, N, 'T')], bords=(24, 22, 24, 24), carrefour=(143, 61),
        reperes=[('mosquee', 115, 62), ('chateau', 0, -110), ('ecole', 75, -45), ('station', 160, 140), ('eglise', 60, 120), ('etals', 160, 40)]),
    'koumassi/divo': dict(
        extrait='koumassi_divo', trottoirs=False, lieu=(5.3068, -3.9502), angle=13, habitat='cours', source='vérifié', eau=[('O', 6, 'Laterite', 3)], pirogues=2,
        trait='Le marché au cœur des rues en éventail, le canal à l\'ouest',
        h=[(98, N, N, 'R'), (-40, N, N, 'R')], v=[(-96, N, 98, 'R'), (1, -40, N, 'R'), (170, N, N, 'T')], bords=(30, 18, 24, 18), carrefour=(1, 8),
        reperes=[('marche', -60, 20), ('petitmarche', -20, -20), ('eglise', 150, 150), ('ecole', -110, 180), ('gare_woro', 190, 0)]),
    'koumassi/prodomo': dict(
        extrait='koumassi_prodomo', trottoirs=False, lieu=(5.3005, -3.9506), angle=13, habitat='immeubles', tailles=(150, 420), source='vérifié',
        trait='La grande rue droite bordée de petites églises, la station, les longs hangars et immeubles au nord',
        h=[(61, N, N, 'R'), (-74, N, N, 'T')], v=[(-72, N, N, 'R'), (68, -74, 61, 'L'), (165, N, 61, 'R')], bords=(22, 22, 24, 22), carrefour=(-72, -74),
        reperes=[('station', -30, -92), ('chapelle', -160, -60), ('chapelle', 180, -90), ('eglise', 90, 60), ('ecole', -110, -95), ('etals', -40, -60), ('pharmacie', 150, 80)]),
    'koumassi/campement': dict(
        extrait='koumassi_campement', trottoirs=False, lieu=(5.3044, -3.9439), angle=37, habitat='baraques', vide=30, serre=36, source='vérifié (rues) ; maisons composées, tel qu\'avant sa démolition',
        trait='Tel qu\'avant sa démolition : un dédale de baraques et de ruelles de terre derrière le commissariat',
        h=[(61, N, N, 'R'), (-45, N, 57, 'L'), (-90, -27, N, 'L')], v=[(-27, N, 61, 'L'), (57, N, 61, 'R')], bords=(28, 28, 20, 24), blocs=(16, 22), carrefour=(57, 61),
        reperes=[('mosquee', -60, 80), ('petitmarche', 20, 80), ('pharmacie', -110, 90), ('etals', 100, 80), ('gare_woro', 110, 40)]),

    # ------------------------------------------------------------ Marcory
    'marcory/zone-4': dict(
        extrait='marcory_zone-4', lieu=(5.2919, -3.9813), angle=-19, habitat='residences', sol='Paving', source='vérifié',
        trait='La rue des restaurants et des boutiques, ses stations, la mosquée à l\'est, les immeubles clairs',
        h=[(36, N, N, 'R'), (-120, N, N, 'R')], v=[(-118, N, N, 'T'), (83, N, N, 'R')], bords=(26, 24, 26, 26), carrefour=(-118, 36), commerces=['kiosques', 'maquis', 'garba', 'maquis', 'kiosque'],
        reperes=[('station', -150, 150), ('pharmacie', -100, -100), ('mosquee', 130, -92), ('chapelle', 50, 20)]),
    'marcory/bietry': dict(
        extrait='marcory_bietry', lieu=(5.2775, -3.9805), angle=33, habitat='villas', sol='Grass', source='vérifié (rues) ; rive rapprochée', eau=[('O', 12, 'Wood', 4)], pirogues=3,
        trait='Les villas au bord de la lagune, le ponton de bois à l\'ouest, la grande rue calme',
        h=[(90, N, 13, 'R'), (-47, N, N, 'R')], v=[(-118, N, N, 'T'), (13, N, 90, 'R')], bords=(44, 26, 24, 24), carrefour=(-118, -47),
        reperes=[('pharmacie', -100, 0), ('station', -95, 120), ('eglise', -150, -100), ('jardin', 60, 20)]),
    'marcory/anoumabo': dict(
        extrait='marcory_anoumabo', lieu=(5.3097, -3.9682), angle=-1, habitat='village', tailles=(70, 200), source='vérifié (rues, marché, écoles) ; rive rapprochée', eau=[('S', 10, 'Sand', 5)], pirogues=5,
        trait='Le village ébrié en damier serré, son marché à l\'ouest, l\'apatam et la scène près de l\'eau',
        h=[(45, N, N, 'R'), (-110, N, N, 'R')], v=[(-62, -110, N, 'R'), (82, -110, N, 'R')], bords=(28, 24, 38, 24), carrefour=(-62, 45), foule=20, serre=18,
        reperes=[('marche', -140, -90), ('scene', 10, -140), ('ecole', 95, 15), ('apatam', 70, -140), ('mosquee', -110, 100)]),
    'marcory/champroux': dict(
        extrait='marcory_champroux', lieu=(5.3051, -3.9926), angle=18, habitat='immeubles', sol='Paving', source='vérifié',
        trait='Le stade entre ses deux tribunes, au milieu ; les longs entrepôts au nord, l\'hypermarché en face',
        h=[(77, N, N, 'R'), (-81, N, N, 'R')], v=[(-102, N, N, 'R'), (117, N, N, 'T')], blocs=(38, 48), bords=(24, 24, 24, 24), carrefour=(117, 77), ouvrages=[('stade', 0, 0)], petits=['maison_etage'],
        reperes=[('entrepot', 180, 130), ('mosquee', 58, -161), ('ecole', -155, -106), ('gare_woro', 140, 40)]),

    # ------------------------------------------------------------ Plateau
    'plateau/commerce': dict(
        extrait='plateau_commerce', lieu=(5.3235, -4.0195), habitat='bureaux', sol='Paving', source='vérifié',
        trait='Le boulevard à double voie, les carrés de verdure à l\'ouest, les tours et banques à l\'est',
        h=[(74, N, N, 'T'), (-46, N, N, 'R')], v=[(-17, N, N, 'D'), (89, N, N, 'R')], blocs=(22, 34), bords=(38, 26, 24, 26), carrefour=(-17, 74), arrivee=(10, 60),
        ouvrages=[('pelouse', -75, 14, 28, 20), ('pelouse', -75, -100, 28, 16)], reperes=[('tour', 40, 20), ('tour2', 40, -80), ('tourc', 120, 100), ('station', 170, -40), ('pharmacie', 70, -120), ('ecole', -120, 110)]),
    'plateau/indenie': dict(
        extrait='plateau_indenie', lieu=(5.3404, -4.0225), angle=-2, habitat='bureaux', sol='Paving', source='vérifié',
        trait='Entre deux avenues, au pied de la grande rue du nord : les immeubles espacés, les cours vertes, la mosquée',
        h=[(120, N, N, 'T'), (-95, N, N, 'R')], v=[(-130, N, N, 'R'), (94, N, N, 'T')], blocs=(28, 38), bords=(24, 26, 24, 24), carrefour=(94, 120),
        ouvrages=[('pelouse', 50, -30, 22, 16)], reperes=[('mosquee', -150, 100), ('tourc', 60, 80), ('tour', 130, -50), ('chapelle', -100, 0), ('jardin', -90, -30)]),
    'plateau/plateau-nord': dict(
        extrait='plateau_plateau-nord', lieu=(5.3330, -4.0215), angle=1, habitat='bureaux', sol='Paving', source='vérifié',
        trait='Le marché couvert face au grand parc, les tours administratives et le château d\'eau à l\'ouest',
        h=[(-135, N, N, 'T'), (15, N, -20, 'R')], v=[(-130, N, N, 'R'), (-20, N, N, 'T')], blocs=(26, 36), bords=(28, 44, 24, 30), carrefour=(-20, -135), arrivee=(-40, -115),
        ouvrages=[('parc',)], reperes=[('marche', -75, 45), ('chateau', -170, -70), ('tour2', -60, -70), ('tour', -60, 100), ('gare_woro', 40, -150), ('pharmacie', 60, -160), ('eglise', 140, -160)]),
    'plateau/plateau-sud': dict(
        extrait='plateau_plateau-sud', lieu=(5.3175, -4.0185), angle=33, habitat='bureaux', sol='Paving', source='vérifié (rive rapprochée)', eau=[('O', 9, 'Paving', 4)], pirogues=0,
        trait='La sortie du pont et sa double voie, la gare des taxis, les vieux immeubles du bas du Plateau, la lagune',
        h=[(-27, N, N, 'T'), (-130, N, N, 'R')], v=[(-101, N, N, 'D'), (55, N, N, 'R')], blocs=(24, 34), bords=(32, 26, 24, 26), carrefour=(-101, -27), arrivee=(-75, -45),
        reperes=[('tour', -50, 20), ('tour2', 90, -80), ('taxis', 115, 0), ('pharmacie', 30, -10), ('petitmarche', -125, -110), ('tourc', 0, -80)]),

    # ------------------------------------------------------------ Port-Bouët
    'port-bouet/vridi': dict(
        extrait='port-bouet_vridi', lieu=(5.2649, -4.0023), angle=-41, habitat='port', vide=30, serre=8, source='vérifié (rues, entrepôts) ; canal rapproché', eau=[('O', 15, 'Paving', 7)], pirogues=0,
        trait='Le canal et le cargo qui passe, les grues du quai, les grands entrepôts',
        h=[(175, N, N, 'T'), (-75, N, N, 'R')], v=[(-145, N, 175, 'R'), (127, N, N, 'R')], blocs=(28, 42), bords=(32, 28, 26, 24), carrefour=(-145, 175), arrivee=(-120, 150),
        ouvrages=[('objet', 'cargo', 6.5, 52, 90), ('objet', 'grue', 19.4, 24, 90), ('objet', 'grue', 19.4, 82, 90)],
        reperes=[('station', 80, 200), ('entrepot', -60, 80), ('entrepot', 60, -40), ('entrepot', -60, -120), ('pharmacie', -120, 195), ('etals', -110, -50)]),
    'port-bouet/gonzagueville': dict(
        extrait='port-bouet_gonzagueville', lieu=(5.248, -3.8959), angle=-8, habitat='cours', vide=999, sol='Sand', source='vérifié (rues) ; maisons et repères composés',
        trait='Les rues de sable entre les cocotiers, la grande route au sud et ses étals',
        h=[(3, N, N, 'L'), (-130, N, N, 'T'), (120, N, N, 'L')], v=[(-65, N, N, 'R'), (35, -130, 120, 'L'), (113, -130, N, 'R')], blocs=(16, 24), bords=(18, 18, 26, 16), carrefour=(-65, -130), arbres=['palmier_a', 'palmier_b'], verdure=26,
        reperes=[('etals', -20, -150), ('gare_gbaka', 60, -150), ('ecole', 180, -150), ('mosquee', 0, 30), ('petitmarche', 80, -110)]),
    'port-bouet/adjouffou': dict(
        extrait='port-bouet_adjouffou', lieu=(5.2492, -3.9105), angle=-2, habitat='cours', vide=999, sol='Sand', source='vérifié (rues, église) ; maisons composées', serre=30,
        trait='Le damier serré près de l\'aéroport, sa clôture au nord, le marché le long de la rue',
        h=[(37, 31, N, 'L'), (-35, N, N, 'R'), (-110, N, N, 'R')], v=[(-105, N, N, 'R'), (31, -110, 37, 'L')], blocs=(16, 25), bords=(26, 32, 24, 28), carrefour=(-105, -35), arbres=['palmier_a', 'palmier_b', 'arbre'],
        ouvrages=[('cloture_nord',)], reperes=[('marche', -60, -60), ('chapelle', 55, -130), ('gare_woro', -130, -90), ('etals', -80, -10), ('mosquee', 90, -10)]),
    'port-bouet/phare': dict(
        extrait='port-bouet_phare', lieu=(5.2509, -3.9579), angle=-25, habitat='immeubles', vide=40, sol='Sand', source='vérifié', eau=[('S', 12, 'Sand', 14)], pirogues=5,
        trait='Le phare carré tout blanc et ses trois galeries, la plage et les cocotiers, la rue qui descend à la mer',
        h=[(81, N, N, 'T'), (-83, N, N, 'R')], v=[(-61, -83, N, 'R'), (150, -83, 81, 'R')], blocs=(28, 38), bords=(24, 24, 42, 24), carrefour=(-61, 81), arrivee=(-40, -60), arbres=['palmier_a', 'palmier_b'], verdure=22,
        reperes=[('phare', 0, 10), ('ecole', 105, 0), ('etals', -80, 100), ('apatam', 40, -100), ('maquis', 0, -100), ('chapelle', -100, 0)]),

    # ------------------------------------------------------------ Treichville
    'treichville/biafra': dict(
        extrait='treichville_biafra', lieu=(5.3134, -4.0048), angle=34, habitat='mixte', tailles=(400, 2500), source='vérifié (rues, pâtés, parc)', vide=30,
        trait='Les pâtés longs et serrés à l\'est de la grande rue, le parc à l\'ouest',
        h=[(92, N, N, 'R'), (-22, -170, N, 'R'), (-73, -170, N, 'R')], v=[(-170, N, N, 'T'), (-68, N, 92, 'R'), (33, N, 92, 'R')], blocs=(18, 26), bords=(32, 16, 18, 16), carrefour=(-170, 92),
        ouvrages=[('pelouse', -220, 30, 22, 26)], reperes=[('etals', -120, -40), ('petitmarche', -100, 60), ('gare_woro', -150, -100), ('mosquee', 60, 60)]),
    'treichville/belleville': dict(
        extrait='treichville_belleville', lieu=(5.3050, -3.9980), angle=19, habitat='immeubles', vide=30, source='vérifié',
        trait='Le grand marché couvert et ses étals, le pont qui passe à l\'est',
        h=[(88, N, N, 'T'), (-165, N, N, 'R')], v=[(-100, N, N, 'R'), (100, N, N, 'R')], blocs=(28, 34), bords=(22, 34, 20, 24), carrefour=(100, 88), arrivee=(70, 60),
        ouvrages=[('viaduc', 9)], reperes=[('marche', 50, -30), ('marche', 50, -100), ('etals', -40, 60), ('petitmarche', -40, -130), ('ecole', -50, 150), ('pharmacie', 120, -140), ('gare_gbaka', 50, 120)]),
    'treichville/apollo': dict(
        extrait='cite_arras', lieu=(5.3020, -4.0055), angle=18, habitat='immeubles', vide=60, sol='Paving', source='composé (avenue 12 et rue 11 situées d\'après la presse, sans point sur la carte)',
        trait='Le croisement de l\'avenue des maquis : terrasses de tous les côtés, immeubles aux balcons peints',
        h=[(60, N, N, 'T'), (-60, N, N, 'R')], v=[(-60, N, N, 'R'), (60, N, N, 'R')], bords=(24, 24, 24, 24), carrefour=(60, 60), commerces=['kiosques', 'maquis', 'maquis', 'garba', 'maquis', 'kiosque', 'coiffure', 'maquis'],
        reperes=[('scene', -10, 80), ('pharmacie', 40, 40), ('petitmarche', -80, 40), ('gare_woro', 90, 80)]),
    'treichville/france-amerique': dict(
        extrait='treichville_france-amerique', lieu=(5.3015, -4.0125), angle=41, habitat='immeubles', sol='Paving', tailles=(300, 2500), vide=30, source='vérifié',
        trait='Le grand carrefour du boulevard à double voie, la station, les pâtés d\'immeubles, la voie ferrée derrière',
        h=[(95, N, N, 'R'), (-90, N, N, 'T')], v=[(-120, N, N, 'R'), (120, N, N, 'D')], blocs=(24, 32), bords=(22, 24, 24, 24), carrefour=(120, -90), arrivee=(95, -70),
        reperes=[('station', 150, -120), ('pharmacie', 145, -60), ('etals', 90, -110), ('gare_gbaka', 60, -110), ('mosquee', -60, 60)]),

    # ------------------------------------------------------------ Yopougon
    'yopougon/siporex': dict(
        extrait='yopougon_siporex', lieu=(5.3542, -4.0746), habitat='immeubles', tailles=(60, 160), source='vérifié',
        trait='Le croisement des deux boulevards, la gare des gbakas et le marché au nord-ouest, la pharmacie au coin, les rangées d\'immeubles',
        h=[(170, N, N, 'D'), (-20, 60, N, 'R')], v=[(-60, N, 170, 'R'), (60, N, N, 'D'), (150, N, 170, 'R')], bords=(26, 22, 22, 30), carrefour=(60, 170), arrivee=(35, 190),
        reperes=[('pharmacie', 28, 145), ('gare_gbaka', 10, 240), ('marche', -90, 230), ('etals', 110, 230), ('taxis', 100, 150), ('etals', -20, 150), ('petitmarche', 85, 210), ('petitmarche', 100, 60)]),
    'yopougon/niangon': dict(
        extrait='yopougon_niangon', lieu=(5.3291, -4.1035), angle=-23, habitat='pavillons', source='vérifié',
        trait='Le carrefour en croix de deux grandes rues, la station à l\'angle, les pavillons bien rangés, les écoles',
        h=[(53, N, N, 'T'), (-104, N, N, 'R')], v=[(-99, N, N, 'T'), (112, N, N, 'R')], blocs=(28, 36), bords=(26, 24, 24, 24), carrefour=(-99, 53), foule=20,
        reperes=[('station', -120, 75), ('petitmarche', -140, 40), ('marche', -160, 30), ('pharmacie', 60, 65), ('ecole', 60, 30), ('chapelle', -120, 110)]),
    'yopougon/maroc': dict(
        extrait='yopougon_maroc', lieu=(5.3394, -4.0992), angle=-2, habitat='cours', tailles=(80, 220), source='vérifié',
        trait='Les deux mosquées à l\'est, la pharmacie sur la grande rue, les cours serrées le long des petites rues',
        h=[(21, N, N, 'R'), (-90, N, N, 'R')], v=[(-150, N, N, 'T'), (-30, N, N, 'R'), (68, -90, 21, 'R')], bords=(22, 26, 22, 28), carrefour=(-150, 21), serre=28,
        reperes=[('mosquee', 110, 60), ('mosquee', 120, -20), ('pharmacie', -135, 65), ('chapelle', -100, 97), ('etals', -60, 40), ('petitmarche', 0, 40)]),
    'yopougon/toits-rouges': dict(
        extrait='yopougon_toits-rouges', lieu=(5.3313, -4.055), angle=-45, habitat='rouges', vide=60, serre=16, source='vérifié (rues, terrain, repères) ; rangées composées',
        trait='Les rangées de logements bas à toit rouge, le grand terrain au milieu, la mosquée et la pharmacie',
        h=[(34, N, N, 'R'), (-40, N, N, 'R'), (-190, N, N, 'R')], v=[(-80, N, N, 'T'), (79, -190, N, 'R')], blocs=(26, 32), bords=(24, 24, 16, 24), carrefour=(-80, -40), arrivee=(-60, -25),
        ouvrages=[('terrain', 0, -115, 26, 18)], couleurs={'maison_etage': (0,)},
        reperes=[('pharmacie', -60, -15), ('mosquee', 105, -107), ('etals', -100, 55), ('ecole', -110, -120), ('rouge', -40, 48), ('rouge', 20, 48), ('rouge', -30, 0), ('rouge', 30, 0), ('rouge', 100, 0), ('rouge', -30, -60), ('rouge', 40, -60), ('rouge', 100, -60)]),

    # ------------------------------------------------------------ Les cités. portail : la rue qui entre et le côté du plan.
    'abobo/grace': dict(
        extrait='cite_grace', lieu=(5.4192, -3.9932), angle=-9, habitat='cours', source='vérifié (rues)', trait='Une boucle derrière le portail, la chapelle au fond, les cours serrées de chaque côté',
        h=[(98, -16, 53, 'R'), (-60, -16, 53, 'R')], v=[(-16, N, 98, 'R'), (53, -60, 98, 'R')], bords=(24, 24, 26, 24), portail=(-16, 0, 'S'), carrefour=(-16, -60), reperes=[('chapelle', 20, 120)]),
    'abobo/habitude': dict(
        extrait='cite_habitat-abobo', lieu=(5.4328, -4.0095), angle=2, habitat='cours', source='vérifié (rues)', trait='Une échelle de trois rues, l\'entrée par celle du milieu, les cours de l\'ancien habitat groupé',
        h=[(79, -76, 63, 'R'), (4, N, 63, 'R'), (-67, -76, 63, 'R')], v=[(-76, -67, 79, 'R'), (63, -67, 79, 'R')], blocs=(20, 34), bords=(26, 24, 20, 20), portail=(0, 4, 'O'), carrefour=(-76, 4), reperes=[('fromager', 0, 40)]),
    'adjame/logements': dict(
        extrait='cite_220', lieu=(5.3498, -4.0161), habitat='immeubles', source='vérifié (rues, église, bâtiment courbe non repris)', trait='Les tours de logements de douze étages au pignon peint, le grand bloc, le petit marché à l\'entrée',
        h=[(44, -37, 79, 'R'), (-42, N, 79, 'R')], v=[(-37, -42, 44, 'R'), (79, -42, 44, 'R')], blocs=(36, 44), bords=(26, 24, 28, 24), portail=(0, -42, 'O'), carrefour=(-37, -42), arrivee=(-20, -30),
        reperes=[('cinqtours', 60, 80), ('cinqtours', 20, -80), ('bloc', 20, 100), ('petitmarche', -60, -20)]),
    'adjame/extensible': dict(
        extrait='extensible', lieu=(5.3589, -4.0239), angle=-14, habitat='immeubles', sol='Paving', source='vérifié (rues ; point du quartier « Habitat » d\'Adjamé)', trait='Les barres d\'immeubles en peigne le long de l\'allée, chacune agrandie à sa façon',
        h=[(69, -66, 28, 'R'), (-40, -66, 28, 'R')], v=[(-66, -40, 69, 'R'), (28, N, 69, 'R')], bords=(24, 26, 28, 24), portail=(28, 0, 'S'), carrefour=(28, -40), reperes=[('jardin', -20, 20)]),
    'attecoube/faitmonter': dict(
        extrait='cite_fairmont', lieu=(5.3586, -4.0361), angle=-31, habitat='villas', vide=999, source='vérifié (rues) ; maisons composées', trait='Sur la hauteur, au-dessus de la lagune : une grande boucle, des palmiers et un belvédère au bord de l\'eau', eau=[('S', 9, 'Grass', 4)], pirogues=2,
        h=[(49, -87, 40, 'R'), (-50, -87, 40, 'R')], v=[(-87, -50, 49, 'R'), (40, -50, N, 'R')], bords=(24, 24, 40, 28), portail=(40, 0, 'N'), carrefour=(40, 49), reperes=[('apatam', -20, -70), ('ecole', -20, 80)]),
    'bingerville/marinade': dict(
        extrait='marinade', lieu=(5.3661, -3.9088), angle=18, habitat='pavillons', sol='Grass', source='vérifié (rues ; lieu déduit d\'une pharmacie du même nom)', trait='Les pavillons bien alignés à l\'est de la grande rue, le bassin et ses palmiers à l\'entrée',
        h=[(76, 55, 140, 'R'), (-40, N, 140, 'R')], v=[(55, -40, 76, 'R'), (140, -40, 76, 'R')], bords=(28, 24, 24, 24), portail=(0, -40, 'O'), carrefour=(55, -40), ouvrages=[('bassin', 98, 18, 14, 8)], reperes=[('jardin', 98, 100)]),
    'bingerville/elastique': dict(
        extrait='cite_hevea', lieu=(5.3658, -3.9089), angle=19, habitat='pavillons', sol='Grass', source='vérifié (rues)', trait='Les rangées d\'hévéas le long des rues droites, les pavillons jumeaux',
        h=[(43, -72, 3, 'R'), (-43, -72, 3, 'R'), (-94, -72, 3, 'R')], v=[(-72, -94, N, 'R'), (3, -94, 43, 'R')], blocs=(22, 36), bords=(24, 24, 24, 26), portail=(-72, 0, 'N'), carrefour=(-72, 43), arbres=['arbre'], verdure=30, reperes=[('fromager', -30, 60)]),
    'cocody/papayes': dict(
        extrait='cite_papayers', lieu=(5.3964, -3.9934), angle=-7, habitat='pavillons', sol='Grass', source='vérifié (rues, maisons)', trait='L\'entrée par le boulevard à l\'est, les pavillons en rangs, les jardins et l\'aire de jeux au centre',
        h=[(81, -25, 111, 'R'), (-20, -25, N, 'R'), (-62, 0, 0, 'L')], v=[(-25, -20, 81, 'R'), (111, -20, 81, 'R')], blocs=(26, 40), bords=(24, 28, 6, 24), portail=(0, -20, 'E'), carrefour=(111, -20), ouvrages=[('pelouse', 43, 30, 16, 14)], reperes=[('jardin', 40, -40)]),
    'cocody/zarts': dict(
        extrait='cite_arts', lieu=(5.3466, -3.9998), angle=-11, habitat='immeubles', sol='Grass', tailles=(200, 700), source='vérifié (rues, écoles, bâtiments)', trait='Les immeubles bas dans la verdure, la scène en plein air, l\'école au cœur de la cité',
        h=[(52, -80, 25, 'R'), (-65, -80, 25, 'R')], v=[(-80, -65, 52, 'R'), (25, -65, N, 'R')], blocs=(32, 40), bords=(24, 26, 24, 28), portail=(25, 0, 'N'), carrefour=(25, 52), verdure=22, reperes=[('scene', -30, 0), ('ecole', 60, 0)]),
    'cocody/superstar': dict(
        extrait='cite_star', lieu=(5.3999, -3.9817), angle=-1, habitat='villas', sol='Paving', source='vérifié (rues, maisons)', trait='Les villas en éventail derrière la grande rue, l\'étoile de lumière au rond-point d\'entrée',
        h=[(54, -40, N, 'R'), (-75, -40, 60, 'R')], v=[(-40, -75, 54, 'R'), (60, -75, 54, 'R')], bords=(24, 34, 24, 26), portail=(0, 54, 'E'), carrefour=(60, 54), ouvrages=[('rondpoint', 60, 54)], reperes=[('jardin', 10, -10)]),
    'koumassi/etdemi': dict(
        extrait='cite_147', lieu=(5.3083, -3.945), angle=37, habitat='rouges', serre=10, source='vérifié (rues, longues rangées)', trait='Les longues rangées de logements collés, une allée tous les deux rangs',
        h=[(94, -67, 31, 'R'), (-20, N, 31, 'R'), (-81, -67, 31, 'R')], v=[(-67, -81, 94, 'R'), (31, -81, 94, 'R')], blocs=(24, 36), bords=(26, 24, 22, 22), portail=(0, -20, 'O'), carrefour=(-67, -20), reperes=[('petitmarche', -90, 0)]),
    'koumassi/allomaman': dict(
        extrait='cite_halama', lieu=(5.2799, -3.9682), angle=19, habitat='pavillons', sol='Paving', source='vérifié (rues, maisons)', trait='Le losange de petites villas serrées, l\'entrée depuis le boulevard à l\'ouest, l\'eau derrière', eau=[('E', 7, 'Paving', 3)], pirogues=2,
        h=[(41, 26, 109, 'R'), (-40, N, 109, 'R')], v=[(26, -40, 41, 'R'), (109, -40, 41, 'R')], bords=(26, 34, 24, 24), portail=(0, -40, 'O'), carrefour=(26, -40), reperes=[('jardin', 65, 0)]),
    'marcory/bissap': dict(
        extrait='cite_hibiscus', lieu=(5.299, -3.9818), angle=-29, habitat='pavillons', sol='Paving', source='vérifié (rues, villas, jardin)', trait='Le petit jardin tout en longueur, les villas basses en damier, les haies en fleurs',
        h=[(60, -59, 46, 'R'), (-39, -59, 46, 'R')], v=[(-59, N, 60, 'R'), (46, -39, 60, 'R')], bords=(28, 24, 28, 24), portail=(-59, 0, 'S'), carrefour=(-59, -39), ouvrages=[('pelouse', -85, 20, 10, 26)], reperes=[]),
    'marcory/sijolie': dict(
        extrait='sijolie', lieu=(5.3, -3.9772), angle=-31, habitat='immeubles', sol='Grass', source='vérifié (rues du secteur) ; plan de la cité composé', trait='Les petits immeubles peints autour du square, le monument au milieu',
        h=[(20, -100, 0, 'R'), (-80, -100, 0, 'R')], v=[(-100, -80, 20, 'R'), (0, -80, N, 'R')], bords=(24, 24, 24, 28), portail=(0, 0, 'N'), carrefour=(0, 20), ouvrages=[('place', -50, -30, 14, 14, 'Tiles', ('monument', 0, 0, 0))], reperes=[]),
    'plateau/escalope': dict(
        extrait='cite_esculape', lieu=(5.3225, -4.0152), angle=37, habitat='immeubles', sol='Grass', tailles=(100, 400), source='vérifié (parc, plots d\'immeubles)', trait='Les immeubles posés en quinconce dans leur parc, au-dessus de la voie de la lagune',
        h=[(40, -60, 60, 'R'), (-40, -60, N, 'R')], v=[(-60, -40, 40, 'R'), (60, -40, 40, 'R')], blocs=(28, 34), bords=(24, 28, 22, 24), portail=(0, -40, 'E'), carrefour=(60, -40), verdure=30, reperes=[('jardin', 0, 0), ('tourc', -80, 60)]),
    'plateau/enrang': dict(
        extrait=None, lieu=(5.34, -4.02), habitat='rouges', vide=999, sol='Paving', source='composé (logements de cheminots, d\'après la presse)', trait='Les maisons de cheminots en rang d\'oignons, la petite gare au bout de l\'allée',
        h=[(0, N, 110, 'R'), (90, 0, 110, 'R')], v=[(0, 0, 90, 'R'), (110, 0, 90, 'R')], blocs=(28, 34), bords=(26, 24, 24, 24), portail=(0, 0, 'O'), carrefour=(0, 0), ouvrages=[('quai',)], reperes=[]),
    'port-bouet/declarer': dict(
        extrait='cite_douane', lieu=(5.2549, -3.9396), angle=-21, blocs=(30, 44), habitat='pavillons', vide=60, sol='Sand', source='vérifié (rues, terrains, église)', trait='Les trois terrains de sport côte à côte à l\'est, les pavillons dans le sable, les cocotiers',
        h=[(95, -80, 0, 'R'), (-16, N, 0, 'R')], v=[(-80, -16, 95, 'R'), (0, -16, 95, 'R')], bords=(28, 44, 30, 30), portail=(0, -16, 'O'), carrefour=(-80, -16), arbres=['palmier_a', 'palmier_b'], ouvrages=[('terrain', 60, 100, 16, 24)], reperes=[]),
    'port-bouet/sireine': dict(
        extrait='sireine', lieu=(5.2540, -3.9660), angle=-18, habitat='villas', vide=999, sol='Sand', source='composé (rues du bord de mer proche)', eau=[('S', 11, 'Sand', 9)], pirogues=4, trait='La cité qui finit sur la plage : cocotiers, pirogues et apatam face à la mer',
        h=[(40, 0, 90, 'R'), (-60, 0, 90, 'R')], v=[(0, -60, N, 'R'), (90, -60, 40, 'R')], bords=(24, 24, 44, 28), portail=(0, 0, 'N'), carrefour=(0, 40), arbres=['palmier_a', 'palmier_b'], verdure=26, reperes=[('apatam', 45, -80)]),
    'treichville/haras': dict(
        extrait='cite_arras', lieu=(5.2999, -4.0034), angle=18, habitat='immeubles', sol='Paving', source='vérifié (rues, grands blocs, gares)', trait='Le grand bloc en longueur, les immeubles à cour, la gare des woro-woros devant le portail',
        h=[(70, -64, 40, 'R'), (-72, -64, N, 'R')], v=[(-64, -72, 70, 'R'), (40, -72, 70, 'R')], blocs=(30, 40), bords=(26, 32, 26, 24), portail=(0, -72, 'E'), carrefour=(40, -72), reperes=[('bloc', -90, 20), ('gare_woro', 70, -95)]),
    'treichville/bonport': dict(
        extrait='cite_port', lieu=(5.2888, -4.0067), angle=-41, habitat='immeubles', tailles=(200, 900), source='vérifié (rues, barres, église, mosquée)', trait='Les barres d\'immeubles rangées comme des conteneurs, les entrepôts du port derrière, la grue au loin',
        h=[(80, -90, -21, 'R'), (-96, -90, -21, 'R')], v=[(-90, -96, 80, 'R'), (-21, N, 80, 'R')], blocs=(26, 42), bords=(24, 28, 28, 24), portail=(-21, 0, 'S'), carrefour=(-21, -96), reperes=[('entrepot', 30, 40), ('mosquee', 30, -40)]),
    'yopougon/cafeines': dict(
        extrait='cite_cafeiers', lieu=(5.3264, -4.1066), angle=-20, habitat='cours', source='vérifié (rues, maisons)', trait='Deux allées parallèles depuis la grande rue, les petites maisons dos à dos, l\'arbre à café du portail',
        h=[(21, -69, 60, 'R'), (-70, -69, N, 'R')], v=[(-69, -70, 21, 'R'), (60, -70, 21, 'R')], bords=(24, 28, 24, 24), portail=(0, -70, 'E'), carrefour=(60, -70), reperes=[('fromager', 0, 40)]),
    'yopougon/an3000': dict(
        extrait=None, lieu=(5.345, -4.09), habitat='pavillons', vide=999, sol='Paving', source='composé (existence citée par la presse, sans emplacement)', trait='La cité « du futur » : rues en équerre, place carrelée et son monument, immeubles neufs à l\'entrée',
        h=[(80, 0, 100, 'R'), (0, 0, 100, 'R')], v=[(0, 0, 80, 'R'), (100, N, 80, 'R')], bords=(24, 24, 28, 24), portail=(100, 0, 'S'), carrefour=(100, 0), ouvrages=[('place', 50, 40, 14, 14, 'Tiles', ('monument', 0, 0, 0))], reperes=[]),
}
