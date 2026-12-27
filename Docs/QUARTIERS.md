# Quartiers et cités

Validé le 27 décembre 2026 : 44 quartiers sous leur vrai nom et 22 cités au nom parodié, dans les 11 communes. Les rues suivent la vraie carte (voir « Ce qui fait reconnaître chaque lieu »).

## La liste

| Commune | Quartiers (vrais noms) | Cités (noms parodiés) | D'après |
|---|---|---|---|
| Abobo | PK 18, Avocatier, Anador, N'Dotré | Cité Grâce-Matinée, Cité L'Habitude | de la Grâce, L'Habitat |
| Adjamé | Williamsville, Bracodi, Bromakoté, Saint-Michel | Cité des 221 Logements, Cité Habitat Extensible | 220 Logements, Habitat Extension |
| Attécoubé | Locodjro, Boribana, Mossikro, Santé | Cité Fait-Monter | Fairmont |
| Bingerville | Feh Kessé, Akandjé, Gbagba, Ana | Cité Marinade, Cité Élastique | Marina, Hévéa |
| Cocody | Angré, Deux-Plateaux, Riviera, Blockhaus | Cité Les Papayés, Cité des Zarts, Cité Superstar | Les Papayers, des Arts, Angré Star |
| Koumassi | Remblais, Divo, Prodomo, Campement | Cité des 147 et Demi, Résidences Allô-Maman | 147 Logements, Halama |
| Marcory | Zone 4, Biétry, Anoumabo, Champroux | Cité Bissap, Cité Si-Jolie | Hibiscus, SICOGI |
| Plateau | Commerce, Indénié, Plateau Nord, Plateau Sud | Cité Escalope, Cité En-Rang | Esculape, RAN |
| Port-Bouët | Vridi, Gonzagueville, Adjouffou, Phare | Cité Rien-à-Déclarer, Cité Si-Reine | Douane, Sirène |
| Treichville | Biafra, Belleville, Apollo, France-Amérique | Cité Les Haras, Cité du Bon-Port | Arras, du Port |
| Yopougon | Siporex, Niangon, Maroc, Toits Rouges | Cité Les Caféinés, Cité An 3000 | Caféiers, An 2000 |

Écartés : les noms de personnes et la cité pénitentiaire. Règle : jamais le vrai nom d'une cité, d'une société ou d'une personne dans le jeu.

Sources : tableaux des prix du terrain de sikafinance.com et annuaire des quartiers d'ivoiredomi, commune par commune ; articles de news.abidjan.net sur les cités de Treichville et du Plateau ; une annonce d'agence pour la cité du Plateau. L'emplacement exact et l'état actuel des cités n'ont pas été vérifiés.

## Les règles

- **Tranches.** Une tranche de cité a sept maisons et trois terrains vierges, tous à vendre. Au Plateau : dix appartements, sans terrain. La tranche suivante s'ouvre seule dès qu'il ne reste plus de maison, ou plus de terrain. Toutes les tranches d'une cité ont le même plan et les mêmes modèles : il n'y a donc qu'une cité à modéliser.
- **Quartiers.** Pas de maison toute faite, mais quatre terrains par îlot, avec la même règle d'ouverture.
- **Terrains vierges.** Ils se voient dans la rue, clôturés, avec un panneau « À vendre ». On y construit par étapes, comme avant (`Core/Land.cs`), et les voisins voient avancer le chantier.
- **Un seul propriétaire par adresse**, pour tout le serveur. Sa maison reste visible quand il n'est pas là. Adresse : « Cité Les Papayés, 3e tranche, n° 7 ».
- **Prix** : ceux d'UrImmobilier, soit 48 loyers de la commune, et 30 % de ce prix pour un terrain nu.
- **Rien n'est retiré** : louer ou acheter un logement quelque part dans une commune marche comme avant.
- **Aller d'un quartier à l'autre** est gratuit, à pied ou au volant, sans sortir de la commune. Un woro-woro peut y aller aussi. Les lignes de gbaka partent toujours du centre.

## Ce qui fait reconnaître chaque lieu

Les rues, les bâtiments et les repères viennent d'OpenStreetMap (© les contributeurs d'OpenStreetMap, licence ODbL), lus le 27 décembre 2026. Aucune photo ni carte d'une société n'a servi.

- « Vérifié » : les rues et les repères cités sont sur la carte, à leur place les uns par rapport aux autres. Les distances sont réduites, et chaque bâtiment est remplacé par un modèle du jeu : la couleur des murs et la hauteur ne sont pas relevées.
- « Composé » : la carte ne dit rien de sûr. Le plan suit l'habitat de la commune.
- Aucun habitant n'a encore confirmé ces plans.
- Un pont n'est dessiné que si la carte porte « bridge », « tunnel » ou « layer » : seulement à Belleville. Anador et N'Dotré sont donc à plat. Le ministère des Transports parle de travaux d'échangeur à N'Dotré (https://transports.gouv.ci/actualites/fluidite-routiere-la-circulation-pendant-les-travaux-de-construction-de-lechangeur-de) : leur état actuel n'est pas établi.
- À Mossikro, on voit les terrasses et le grand escalier, mais on n'y monte pas encore : le sol du jeu est plat.
- « Place de magasin » : un emplacement de 24 x 16 m avec son parking, réservé au vrai magasin le plus proche (900 m au plus). Le bâtiment est provisoire ; l'enseigne parodiée viendra de `Docs/COMMERCES.md`.

### Les 44 quartiers

| Lieu | Ce qui le fait reconnaître | Source | Place de magasin |
|---|---|---|---|
| PK 18 (abobo) | Trame serrée au nord de la grande rue, deux mosquées et une école, l'autoroute au bout est | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.4504/-4.0652) | aucune |
| Avocatier (abobo) | Le coude de la grande rue, qui monte puis file vers l'est, et le terrain de sport dans l'angle | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.4439/-4.0298) | aucune |
| Anador (abobo) | L'échangeur en rond-point, le long bâtiment courbe et le terrain vert au nord-est, l'église plus bas à l'est (la voie rapide passe tout droit à plat : la carte n'indique ni pont ni tunnel) | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.4108/-4.0143) | bon prix |
| N'Dotré (abobo) | La grande voie nord-sud, le petit marché et la gare de taxis à son bord, les ruelles vers l'ouest | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.4456/-4.072) | aucune |
| Williamsville (adjame) | Le rond-point sur la grande rue, le stade au sud, les longues cours alignées | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3687/-4.0238) | king cash |
| Bracodi (adjame) | Le grand marché au sud-ouest, la mosquée derrière, le caniveau et l'autoroute au nord | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3616/-4.0252) | bon prix |
| Bromakoté (adjame) | Les châteaux d'eau au nord-ouest, les écoles à côté, le boulevard à l'ouest | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3524/-4.0305) | bon prix |
| Saint-Michel (adjame) | L'église au bord de la grande rue qui descend, la pharmacie au carrefour du haut, la mosquée plus à l'est | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3455/-4.022) | aucune |
| Locodjro (attecoube) | Un village ébrié au bord de la lagune : les pirogues, l'apatam sous les palmiers, les cours sur le damier de terre | Vérifié (rues) ; maisons composées · [carte](https://www.openstreetmap.org/#map=17/5.326/-4.0425) | aucune |
| Boribana (attecoube) | Tel qu'avant sa démolition : les baraques serrées entre la lagune et la voie rapide, ses ruelles de terre et ses pirogues | Vérifié (voies) ; maisons composées, démoli en 2024 · [carte](https://www.openstreetmap.org/#map=17/5.3492/-4.0402) | aucune |
| Mossikro (attecoube) | Les maisons accrochées à la pente sur quatre terrasses, le grand escalier au milieu, la lagune en bas | Composé, choix laissé par le créateur (rues d'après OpenStreetMap) · [carte](https://www.openstreetmap.org/#map=17/5.337/-4.0493) | aucune |
| Santé (attecoube) | Au-dessus de la baie : la lagune à l'est, l'église et l'école au bord de la grande rue | Vérifié (rues, église, école) ; maisons composées · [carte](https://www.openstreetmap.org/#map=17/5.3333/-4.0392) | aucune |
| Feh Kessé (bingerville) | La grande route de Bingerville sur la gauche, la station et l'église à l'entrée, les villas neuves derrière | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3733/-3.9101) | aucune |
| Akandjé (bingerville) | La route qui finit au village, les cours blotties contre la lagune, les pirogues au nord | Vérifié (rues) ; repères composés · [carte](https://www.openstreetmap.org/#map=17/5.4153/-3.8957) | aucune |
| Gbagba (bingerville) | Le vieux village serré autour de ses quatre rues, le grand fromager au milieu | Vérifié (rues, maisons) ; repères composés · [carte](https://www.openstreetmap.org/#map=17/5.3502/-3.8885) | king cash |
| Ana (bingerville) | Deux longues rues parallèles, le village entre les deux, les champs autour | Vérifié (rues, maisons) ; repères composés · [carte](https://www.openstreetmap.org/#map=17/5.3263/-3.8787) | aucune |
| Angré (cocody) | Le château d'eau, la mosquée et l'église presque côte à côte, la grande rue en pente | Vérifié (château d'eau rapproché) · [carte](https://www.openstreetmap.org/#map=17/5.4054/-3.9836) | cdci |
| Deux-Plateaux (cocody) | La grande rue commerçante à l'est, ses immeubles et restaurants, les villas au calme derrière | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3697/-3.992) | carrefour market, sococe |
| Riviera (cocody) | Le golf à l'ouest de la grande rue, les villas serrées à l'est, le marché du village au sud | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3465/-3.9748) | leader price, casino |
| Blockhaus (cocody) | Le rond-point à l'entrée du village, les cours serrées qui descendent à la lagune, le quai et ses pirogues | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3232/-4.0018) | bon prix |
| Remblais (koumassi) | Le damier bien droit, les mosquées au carrefour, le château d'eau, la grande rue à l'est | Vérifié (château d'eau du Grand Carrefour rapproché) · [carte](https://www.openstreetmap.org/#map=17/5.3004/-3.9644) | king cash, sococe |
| Divo (koumassi) | Le marché au cœur des rues en éventail, le canal à l'ouest | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3068/-3.9502) | aucune |
| Prodomo (koumassi) | La grande rue droite bordée de petites églises, la station, les longs hangars et immeubles au nord | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3005/-3.9506) | citydia, orca |
| Campement (koumassi) | Tel qu'avant sa démolition : un dédale de baraques et de ruelles de terre derrière le commissariat | Vérifié (rues) ; maisons composées, tel qu'avant sa démolition · [carte](https://www.openstreetmap.org/#map=17/5.3044/-3.9439) | aucune |
| Zone 4 (marcory) | La rue des restaurants et des boutiques, ses stations, la mosquée à l'est, les immeubles clairs | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.2919/-3.9813) | super u, mall mall z4 |
| Biétry (marcory) | Les villas au bord de la lagune, le ponton de bois à l'ouest, la grande rue calme | Vérifié (rues) ; rive rapprochée · [carte](https://www.openstreetmap.org/#map=17/5.2775/-3.9805) | bon prix, casino |
| Anoumabo (marcory) | Le village ébrié en damier serré, son marché à l'ouest, l'apatam et la scène près de l'eau | Vérifié (rues, marché, écoles) ; rive rapprochée · [carte](https://www.openstreetmap.org/#map=17/5.3097/-3.9682) | aucune |
| Champroux (marcory) | Le grand stade vert qui remplit tout un pâté de maisons, les rangées d'immeubles au nord | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3051/-3.9926) | mall playce marcory, carrefour |
| Commerce (plateau) | Le boulevard à double voie, les carrés de verdure à l'ouest, les tours et banques à l'est | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3235/-4.0195) | mall galerie du parc |
| Indénié (plateau) | Entre deux avenues, au pied de la grande rue du nord : les immeubles espacés, les cours vertes, la mosquée | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3404/-4.0225) | aucune |
| Plateau Nord (plateau) | Le marché couvert face au grand parc, les tours administratives et le château d'eau à l'ouest | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.333/-4.0215) | aucune |
| Plateau Sud (plateau) | La sortie du pont et sa double voie, la gare des taxis, les vieux immeubles du bas du Plateau, la lagune | Vérifié (rive rapprochée) · [carte](https://www.openstreetmap.org/#map=17/5.3175/-4.0185) | bon prix |
| Vridi (port-bouet) | Le canal et le cargo qui passe, les grues du quai, les grands entrepôts | Vérifié (rues, entrepôts) ; canal rapproché · [carte](https://www.openstreetmap.org/#map=17/5.2649/-4.0023) | aucune |
| Gonzagueville (port-bouet) | Les rues de sable entre les cocotiers, la grande route au sud et ses étals | Vérifié (rues) ; maisons et repères composés · [carte](https://www.openstreetmap.org/#map=17/5.248/-3.8959) | aucune |
| Adjouffou (port-bouet) | Le damier serré près de l'aéroport, sa clôture au nord, le marché le long de la rue | Vérifié (rues, église) ; maisons composées · [carte](https://www.openstreetmap.org/#map=17/5.2492/-3.9105) | aucune |
| Phare (port-bouet) | Le phare blanc et rouge, la plage et les cocotiers, la rue qui descend à la mer | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.2509/-3.9579) | mall centre commercial du soleil |
| Biafra (treichville) | Les pâtés longs et serrés à l'est de la grande rue, le parc à l'ouest | Vérifié (rues, pâtés, parc) · [carte](https://www.openstreetmap.org/#map=17/5.3134/-4.0048) | aucune |
| Belleville (treichville) | Le grand marché couvert et ses étals, le pont qui passe à l'est | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.305/-3.998) | aucune |
| Apollo (treichville) | Le croisement de l'avenue des maquis : terrasses de tous les côtés, immeubles aux balcons peints | Composé (avenue 12 et rue 11 situées d'après la presse, sans point sur la carte) · [carte](https://www.openstreetmap.org/#map=17/5.302/-4.0055) | aucune |
| France-Amérique (treichville) | Le grand carrefour du boulevard à double voie, la station, les pâtés d'immeubles, la voie ferrée derrière | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3015/-4.0125) | king cash, cdci |
| Siporex (yopougon) | Le croisement des deux boulevards, la gare des gbakas et le marché au nord-ouest, la pharmacie au coin, les rangées d'immeubles | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3542/-4.0746) | king cash, bon prix |
| Niangon (yopougon) | Le carrefour en croix de deux grandes rues, la station à l'angle, les pavillons bien rangés, les écoles | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3291/-4.1035) | aucune |
| Maroc (yopougon) | Les deux mosquées à l'est, la pharmacie sur la grande rue, les cours serrées le long des petites rues | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3394/-4.0992) | cdci |
| Toits Rouges (yopougon) | Les rangées de logements bas à toit rouge, le grand terrain au milieu, la mosquée et la pharmacie | Vérifié (rues, terrain, repères) ; rangées composées · [carte](https://www.openstreetmap.org/#map=17/5.3313/-4.055) | king cash |

### Les 22 cités

| Lieu | Ce qui la fait reconnaître | Source |
|---|---|---|
| Cité Grâce-Matinée (abobo) | Une boucle derrière le portail, la chapelle au fond, les cours serrées de chaque côté | Vérifié (rues) · [carte](https://www.openstreetmap.org/#map=17/5.4192/-3.9932) |
| Cité L'Habitude (abobo) | Une échelle de trois rues, l'entrée par celle du milieu, les cours de l'ancien habitat groupé | Vérifié (rues) · [carte](https://www.openstreetmap.org/#map=17/5.4328/-4.0095) |
| Cité des 221 Logements (adjame) | Les grands blocs de logements à coursives, l'église au nord, le terrain au milieu | Vérifié (rues, église, bâtiment courbe non repris) · [carte](https://www.openstreetmap.org/#map=17/5.3498/-4.0161) |
| Cité Habitat Extensible (adjame) | Les barres d'immeubles en peigne le long de l'allée, chacune agrandie à sa façon | Vérifié (rues ; point du quartier « Habitat » d'Adjamé) · [carte](https://www.openstreetmap.org/#map=17/5.3589/-4.0239) |
| Cité Fait-Monter (attecoube) | Sur la hauteur, au-dessus de la lagune : une grande boucle, des palmiers et un belvédère au bord de l'eau | Vérifié (rues) ; maisons composées · [carte](https://www.openstreetmap.org/#map=17/5.3586/-4.0361) |
| Cité Marinade (bingerville) | Les pavillons bien alignés à l'est de la grande rue, le bassin et ses palmiers à l'entrée | Vérifié (rues ; lieu déduit d'une pharmacie du même nom) · [carte](https://www.openstreetmap.org/#map=17/5.3661/-3.9088) |
| Cité Élastique (bingerville) | Les rangées d'hévéas le long des rues droites, les pavillons jumeaux | Vérifié (rues) · [carte](https://www.openstreetmap.org/#map=17/5.3658/-3.9089) |
| Cité Les Papayés (cocody) | L'entrée par le boulevard à l'est, les pavillons en rangs, les jardins et l'aire de jeux au centre | Vérifié (rues, maisons) · [carte](https://www.openstreetmap.org/#map=17/5.3964/-3.9934) |
| Cité des Zarts (cocody) | Les immeubles bas dans la verdure, la scène en plein air, l'école au cœur de la cité | Vérifié (rues, écoles, bâtiments) · [carte](https://www.openstreetmap.org/#map=17/5.3466/-3.9998) |
| Cité Superstar (cocody) | Les villas en éventail derrière la grande rue, l'étoile de lumière au rond-point d'entrée | Vérifié (rues, maisons) · [carte](https://www.openstreetmap.org/#map=17/5.3999/-3.9817) |
| Cité des 147 et Demi (koumassi) | Les longues rangées de logements collés, une allée tous les deux rangs | Vérifié (rues, longues rangées) · [carte](https://www.openstreetmap.org/#map=17/5.3083/-3.945) |
| Résidences Allô-Maman (koumassi) | Le losange de petites villas serrées, l'entrée depuis le boulevard à l'ouest, l'eau derrière | Vérifié (rues, maisons) · [carte](https://www.openstreetmap.org/#map=17/5.2799/-3.9682) |
| Cité Bissap (marcory) | Le petit jardin tout en longueur, les villas basses en damier, les haies en fleurs | Vérifié (rues, villas, jardin) · [carte](https://www.openstreetmap.org/#map=17/5.299/-3.9818) |
| Cité Si-Jolie (marcory) | Les petits immeubles peints autour du square, le monument au milieu | Vérifié (rues du secteur) ; plan de la cité composé · [carte](https://www.openstreetmap.org/#map=17/5.3/-3.9772) |
| Cité Escalope (plateau) | Les immeubles posés en quinconce dans leur parc, au-dessus de la voie de la lagune | Vérifié (parc, plots d'immeubles) · [carte](https://www.openstreetmap.org/#map=17/5.3225/-4.0152) |
| Cité En-Rang (plateau) | Les maisons de cheminots en rang d'oignons, la petite gare au bout de l'allée | Composé (logements de cheminots, d'après la presse) |
| Cité Rien-à-Déclarer (port-bouet) | Les trois terrains de sport côte à côte à l'est, les pavillons dans le sable, les cocotiers | Vérifié (rues, terrains, église) · [carte](https://www.openstreetmap.org/#map=17/5.2549/-3.9396) |
| Cité Si-Reine (port-bouet) | La cité qui finit sur la plage : cocotiers, pirogues et apatam face à la mer | Composé (rues du bord de mer proche) · [carte](https://www.openstreetmap.org/#map=17/5.254/-3.966) |
| Cité Les Haras (treichville) | Le grand bloc en longueur, les immeubles à cour, la gare des woro-woros devant le portail | Vérifié (rues, grands blocs, gares) · [carte](https://www.openstreetmap.org/#map=17/5.2999/-4.0034) |
| Cité du Bon-Port (treichville) | Les barres d'immeubles rangées comme des conteneurs, les entrepôts du port derrière, la grue au loin | Vérifié (rues, barres, église, mosquée) · [carte](https://www.openstreetmap.org/#map=17/5.2888/-4.0067) |
| Cité Les Caféinés (yopougon) | Deux allées parallèles depuis la grande rue, les petites maisons dos à dos, l'arbre à café du portail | Vérifié (rues, maisons) · [carte](https://www.openstreetmap.org/#map=17/5.3264/-4.1066) |
| Cité An 3000 (yopougon) | La cité « du futur » : rues en équerre, place carrelée et son monument, immeubles neufs à l'entrée | Composé (existence citée par la presse, sans emplacement) |

Autres sources : [Apollo](https://news.abidjan.net/articles/517047/etoile-du-sud-maison-porquet-cinema-comacico-ce-que-deviennent-les-sites-historiques) et [ses maquis](https://connectionivoirienne.net/2023/08/17/a-treichville-maquis-et-bars-occupent-des-rues-au-grand-dam-des-automobilistes-et-habitants/), [la cité des cheminots du Plateau](https://news.abidjan.net/articles/589428/deguerpissement-a-la-cite-ran-du-plateau-22-familles-jetees-a-la-rue), [la démolition de Boribana](https://www.koaci.com/index.php/article/2024/02/23/cote-divoire/societe/cote-divoire-loperation-de-grande-envergure-du-deguerpissement-est-prevue-du-09-au-17-mars-176-sites-concernes-la-demolition-de-boribana-a-demarre-ce-vendredi_175997.html), [la cité An 2000](https://www.sikafinance.com/immo/prix_terrains_yopougon-c14).

### Changer un lieu

Tout est dans `Outils/quartiers_recettes.py` : les rues gardées, les repères, l'habitat. Puis `python3 -B Outils/quartiers_osm.py <dossier des extraits> <lieu>` réécrit `Resources/quartiers.txt`, que lisent le téléphone et le serveur (`Core/Online/AreaFile.cs`). Les extraits de la carte ne sont pas dans le dépôt. Sans section dans ce fichier, l'ancien plan d'`AreaPlans.cs` sert de secours.

## Dans le code

| Fichier | Rôle |
|---|---|
| `Core/Quarters.cs` | La liste : une ligne par lieu. Une majuscule en tête du nom court fait une cité. |
| `Core/Area.cs` | `Area` est une `Commune` qui a un `Parent`. `Lot` est une adresse : `cocody/papayes/3/7`, soit la tranche 3, numéro 7. |
| `Core/Address.cs` | L'adresse du joueur (`HomeLot`) et la rue devant chez lui (`StreetId`, `StreetBlock`). |
| `Resources/quartiers.txt` | Les 66 plans de rue, écrits par `Outils/quartiers_osm.py`. |
| `Core/Online/AreaPlans.cs` | Lit ces plans et garde les anciens en secours. Les `Lots` restent dans l'ordre des numéros. |
| `Core/Online/AreaSales.cs` | Ce qui est à vendre et l'ouverture des tranches. |
| `Serveur/Lots.cs` | Qui possède quoi, l'achat, les façades, et le passage d'un quartier à l'autre. |
| `Game/AreaMenu.cs`, `Game/LotMenu.cs`, `Game/PhoneAreas.cs` | Choisir un quartier, acheter devant le panneau, acheter depuis UrImmobilier. |
| `Game/StreetHouses.cs` | Maisons habitées, chantiers, maisons à vendre et terrains. |
| `Outils/enseignes_quartiers.py` | Les enseignes. À relancer quand un nom change. |

À savoir :

- `City.Find` ne connaît que les communes : un ancien écran ne peut donc pas louer « dans une cité » par erreur. `City.FindPlace` connaît aussi les quartiers et les cités.
- Le registre des adresses n'est enregistré nulle part : au démarrage, `LoadLots` le refait à partir des comptes.
- Le protocole passe à la version 19 : `Place` porte la tranche, `Life` les deux adresses, `Facade` l'étape du chantier, et `Lots`, `BuyLot`, `AskLots` et `GoToArea` sont nouveaux.

## Où on en est

Fait, écrit et relu : la liste, les 66 plans de rue, les règles, le serveur, les écrans, les enseignes et les tests.

Vérifié hors de Unity : aucun objet ne se chevauche, toutes les portes s'atteignent à pied, une voiture ressort de chaque quartier et de chaque cité, et cinq des sept tests de `Tests/AreaTests.cs` passent. Les pages d'UrImmobilier « Par adresse » et la rue avec ses panneaux ont été regardées en image.

Reste à faire :

- [ ] Compiler : rien de tout cela n'est encore passé dans Unity ni dans `dotnet`.
- [ ] Lancer `Tests/AreaTests.cs` et `Serveur.Tests/AreaTests.cs`. Les tests du serveur n'ont jamais tourné. `EveryLot_IsReachedOnFoot` et `EveryArea_HasARoadBackToItsCommune` non plus.
- [ ] Regarder à l'écran `AreaMenu` (Trajet, puis « Quartiers et cités ») et `LotMenu` (la fiche devant un panneau) : jamais affichés.
- [ ] Le bouton « Cités et terrains, par adresse » d'UrImmobilier tient sur deux lignes : raccourcir le texte.
- [x] Vraie modélisation des quartiers et des cités, d'après OpenStreetMap.
- [ ] Regarder les 66 lieux dans le jeu, sur un téléphone, et les faire confirmer par des habitants.
- [ ] En réunissant les branches : la planche d'enseignes est maintenant double (`Sculptor.cs`), et le numéro de protocole doit passer au-dessus des deux autres.
