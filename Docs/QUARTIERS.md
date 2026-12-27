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

Les rues, les bâtiments et les repères viennent d'OpenStreetMap (© les contributeurs d'OpenStreetMap, licence ODbL), lus le 27 décembre 2026. L'allure des maisons, des étals et des rues vient de vraies photos, regardées pour s'en inspirer : aucune n'est copiée dans le jeu.

- « Vérifié » : les rues et les repères cités sont sur la carte, à leur place les uns par rapport aux autres. Le reste est composé.
- « Composé » : la carte ne dit rien de sûr. Le plan suit l'habitat de la commune.
- Aucun habitant n'a encore confirmé ces plans.
- **Tailles.** Les bâtiments ont leurs vraies tailles, sans étirement : cour commune 12 x 10 m, maison à étage 11 x 10, immeuble 18 x 12, villa et sa clôture 18 x 15, résidence 20 x 12. Sur la carte, la moitié des 21 932 bâtiments relevés ont entre 10,6 et 20,8 m de long. Les maisons se touchent presque et une rue de quartier fait 7 m. Seules les distances entre les rues sont réduites, à 30 % environ : il y a donc moins de maisons par pâté que dans la réalité.
- **Rues des communes.** Agrandir une maison ne doit jamais retirer une parcelle à un joueur. Yopougon, Cocody et Marcory ont pris les vraies tailles, Attécoubé, Bingerville et Treichville en partie. Abobo, Adjamé et Port-Bouët gardent les anciennes : la place manque. À Koumassi et au Plateau, il n'y avait rien à agrandir ou aucune place. Dans toutes, quelques cours et petits immeubles serrés gardent leur ancienne taille.
- **Ponts.** Un pont n'est dessiné que si la carte ou une vraie photo le montre : à Belleville (carte) et à N'Dotré (photos de 2023 et 2026, liens dans le tableau). À N'Dotré, le sens exact du pont est supposé : il suit la grande voie. Anador reste à plat.
- **Photos.** « Sans photo trouvée du quartier même » veut dire que l'allure vient de photos de la commune : à confirmer par un habitant.
- À Mossikro, on voit les terrasses et le grand escalier, mais on n'y monte pas encore : le sol du jeu est plat.
- **Magasins.** Le vrai magasin le plus proche (900 m au plus, deux par quartier), à la taille de `Resources/grandes_surfaces.txt` et sous son nom inventé. À Deux-Plateaux, Riviera et Champroux, le parking ne tient pas.

### Les 44 quartiers

| Lieu | Ce qui le fait reconnaître | Source | Magasin | Photo suivie |
|---|---|---|---|---|
| PK 18 (abobo) | Trame serrée au nord de la grande rue, deux mosquées et une école, l'autoroute au bout est | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.4504/-4.0652) | aucun | sans photo trouvée du quartier même ; allure de [Abobo](https://commons.wikimedia.org/wiki/Category:Abobo) |
| Avocatier (abobo) | Le coude de la grande rue, qui monte puis file vers l'est, et le terrain de sport dans l'angle | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.4439/-4.0298) | aucun | sans photo trouvée du quartier même ; allure de [Abobo](https://commons.wikimedia.org/wiki/Category:Abobo) |
| Anador (abobo) | L'échangeur en rond-point, le long bâtiment courbe et le terrain vert au nord-est, l'église plus bas à l'est (la voie rapide passe tout droit à plat : la carte n'indique ni pont ni tunnel) | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.4108/-4.0143) | Bon Pris | sans photo trouvée du quartier même ; allure de [Abobo](https://commons.wikimedia.org/wiki/Category:Abobo) |
| N'Dotré (abobo) | Le pont en béton au-dessus de la grande voie, le petit marché et la gare de taxis à son pied, les ruelles vers l'ouest | Vérifié (rues sur la carte, pont d'après photos) · [carte](https://www.openstreetmap.org/#map=17/5.4456/-4.072) | aucun | [l'échangeur en 2026](https://www.koaci.com/article/2026/01/09/cote-divoire/societe/cote-divoire-abobo-lechangeur-de-ndotre-une-vitrine-urbaine-fragilisee-par-les-inondations_193482.html), [le marché de nuit sous le pont en 2023](https://www.koaci.com/article/2023/12/19/cote-divoire/societe/cote-divoire-le-tunnel-dabobo-toujours-ferme-les-alentours-de-lechangeur-de-ndotre-transforme-en-marche-de-nuit_174526.html) |
| Williamsville (adjame) | Le rond-point sur la grande rue, le stade au sud, les longues cours alignées | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3687/-4.0238) | King Cache | sans photo trouvée du quartier même ; allure de [Adjamé](https://commons.wikimedia.org/wiki/Category:Adjam%C3%A9) |
| Bracodi (adjame) | Le grand marché au sud-ouest, la mosquée derrière, le caniveau et l'autoroute au nord | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3616/-4.0252) | Bon Pris | sans photo trouvée du quartier même ; allure de [Adjamé](https://commons.wikimedia.org/wiki/Category:Adjam%C3%A9) |
| Bromakoté (adjame) | Les châteaux d'eau au nord-ouest, les écoles à côté, le boulevard à l'ouest | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3524/-4.0305) | Bon Pris | sans photo trouvée du quartier même ; allure de [Adjamé](https://commons.wikimedia.org/wiki/Category:Adjam%C3%A9) |
| Saint-Michel (adjame) | L'église au bord de la grande rue qui descend, la pharmacie au carrefour du haut, la mosquée plus à l'est | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3455/-4.022) | aucun | sans photo trouvée du quartier même ; allure de [Adjamé](https://commons.wikimedia.org/wiki/Category:Adjam%C3%A9) |
| Locodjro (attecoube) | Un village ébrié au bord de la lagune : les pirogues, l'apatam sous les palmiers, les cours sur le damier de terre | Vérifié (rues) ; maisons composées · [carte](https://www.openstreetmap.org/#map=17/5.326/-4.0425) | aucun | [le débarcadère et sa passerelle bleue](https://www.koaci.com/article/2020/06/16/cote-divoire/societe/cote-divoire-debarcadere-de-locodjro-des-individus-sement-le-desordre-perturbant-la-quietude-des-mareyeuses_142334.html) |
| Boribana (attecoube) | Tel qu'avant sa démolition : les baraques serrées entre la lagune et la voie rapide, ses ruelles de terre et ses pirogues | Vérifié (voies) ; maisons composées, démoli en 2024 · [carte](https://www.openstreetmap.org/#map=17/5.3492/-4.0402) | aucun | [le coteau après la démolition](https://afriksoir.net/cote-divoire-des-habitants-sopposent-a-la-demolition-du-quartier-boribana-a-abidjan/) |
| Mossikro (attecoube) | Les maisons accrochées à la pente sur quatre terrasses, le grand escalier au milieu, la lagune en bas | Composé, choix laissé par le créateur (rues d'après OpenStreetMap) · [carte](https://www.openstreetmap.org/#map=17/5.337/-4.0493) | aucun | sans photo trouvée ; composé |
| Santé (attecoube) | Au-dessus de la baie : la lagune à l'est, l'église et l'école au bord de la grande rue | Vérifié (rues, église, école) ; maisons composées · [carte](https://www.openstreetmap.org/#map=17/5.3333/-4.0392) | aucun | sans photo trouvée |
| Feh Kessé (bingerville) | La grande route de Bingerville sur la gauche, la station et l'église à l'entrée, les villas neuves derrière | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3733/-3.9101) | aucun | sans photo trouvée |
| Akandjé (bingerville) | La route qui finit au village, les cours blotties contre la lagune, les pirogues au nord | Vérifié (rues) ; repères composés · [carte](https://www.openstreetmap.org/#map=17/5.4153/-3.8957) | aucun | sans photo trouvée |
| Gbagba (bingerville) | Le vieux village serré autour de ses quatre rues, le grand fromager au milieu | Vérifié (rues, maisons) ; repères composés · [carte](https://www.openstreetmap.org/#map=17/5.3502/-3.8885) | King Cache | sans photo trouvée |
| Ana (bingerville) | Deux longues rues parallèles, le village entre les deux, les champs autour | Vérifié (rues, maisons) ; repères composés · [carte](https://www.openstreetmap.org/#map=17/5.3263/-3.8787) | aucun | sans photo trouvée |
| Angré (cocody) | Le château d'eau, la mosquée et l'église presque côte à côte, la grande rue en pente | Vérifié (château d'eau rapproché) · [carte](https://www.openstreetmap.org/#map=17/5.4054/-3.9836) | C'est D'ici, King Cache | [une villa du quartier](https://www.expat.com/fr/immobilier/afrique/cote-d-ivoire/42-maisons-a-vendre/783732-a-vendre-villa-duplex-5-pieces-cocody-angre.html) |
| Deux-Plateaux (cocody) | La grande rue commerçante à l'est, ses immeubles et restaurants, les villas au calme derrière | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3697/-3.992) | Rond-Point Marché, Sokossé (sans parking) | sans photo trouvée du quartier même ; allure de [Cocody](https://commons.wikimedia.org/wiki/Category:Cocody) |
| Riviera (cocody) | Le golf à l'ouest de la grande rue, les villas serrées à l'est, le marché du village au sud | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3465/-3.9748) | Leader Prise, Casse-Noix (sans parking) | sans photo trouvée du quartier même ; allure de [Cocody](https://commons.wikimedia.org/wiki/Category:Cocody) |
| Blockhaus (cocody) | Le rond-point à l'entrée du village, les cours serrées qui descendent à la lagune, le quai et ses pirogues | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3232/-4.0018) | Bon Pris | [la rive et le grand hôtel derrière](https://www.jeuneafrique.com/169596/politique/la-lagune-bri-abidjan-mini-mer-morte-de-c-te-d-ivoire/) |
| Remblais (koumassi) | Le damier bien droit, les mosquées au carrefour, le château d'eau, la grande rue à l'est | Vérifié (château d'eau du Grand Carrefour rapproché) · [carte](https://www.openstreetmap.org/#map=17/5.3004/-3.9644) | King Cache, Sokossé | sans photo trouvée du quartier même ; Koumassi : [rue de terre](https://www.koaci.com/article/2021/01/25/cote-divoire/societe/cote-divoire-infrastructures-routieres-debut-de-reprofilage-de-la-voirie-dans-plusieurs-quartiers-de-koumassi_148338.html) et [Grand Carrefour](https://www.koaci.com/article/2025/09/16/cote-divoire/societe/cote-divoire-visite-inaugurale-du-nouvel-echangeur-du-grand-carrefour-de-koumassi_190225.html) |
| Divo (koumassi) | Le marché au cœur des rues en éventail, le canal à l'ouest | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3068/-3.9502) | aucun | sans photo trouvée du quartier même ; Koumassi : [rue de terre](https://www.koaci.com/article/2021/01/25/cote-divoire/societe/cote-divoire-infrastructures-routieres-debut-de-reprofilage-de-la-voirie-dans-plusieurs-quartiers-de-koumassi_148338.html) et [Grand Carrefour](https://www.koaci.com/article/2025/09/16/cote-divoire/societe/cote-divoire-visite-inaugurale-du-nouvel-echangeur-du-grand-carrefour-de-koumassi_190225.html) |
| Prodomo (koumassi) | La grande rue droite bordée de petites églises, la station, les longs hangars et immeubles au nord | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3005/-3.9506) | Cité Déjà, Baleine Déco | sans photo trouvée du quartier même ; Koumassi : [rue de terre](https://www.koaci.com/article/2021/01/25/cote-divoire/societe/cote-divoire-infrastructures-routieres-debut-de-reprofilage-de-la-voirie-dans-plusieurs-quartiers-de-koumassi_148338.html) et [Grand Carrefour](https://www.koaci.com/article/2025/09/16/cote-divoire/societe/cote-divoire-visite-inaugurale-du-nouvel-echangeur-du-grand-carrefour-de-koumassi_190225.html) |
| Campement (koumassi) | Tel qu'avant sa démolition : un dédale de baraques et de ruelles de terre derrière le commissariat | Vérifié (rues) ; maisons composées, tel qu'avant sa démolition · [carte](https://www.openstreetmap.org/#map=17/5.3044/-3.9439) | aucun | [après la démolition](https://www.lacinquieme.tg/a-abidjan-les-ruines-de-koumassi-campement-brisent-le-miroir-du-miracle-ivoirien/) |
| Zone 4 (marcory) | La rue des restaurants et des boutiques, ses stations, la mosquée à l'est, les immeubles clairs | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.2919/-3.9813) | Super Eux, Mall Z Presque 5 | sans photo trouvée du quartier même ; allure de [Marcory](https://commons.wikimedia.org/wiki/Category:Marcory) |
| Biétry (marcory) | Les villas au bord de la lagune, le ponton de bois à l'ouest, la grande rue calme | Vérifié (rues) ; rive rapprochée · [carte](https://www.openstreetmap.org/#map=17/5.2775/-3.9805) | Bon Pris, Casse-Noix | sans photo trouvée du quartier même ; allure de [Marcory](https://commons.wikimedia.org/wiki/Category:Marcory) |
| Anoumabo (marcory) | Le village ébrié en damier serré, son marché à l'ouest, l'apatam et la scène près de l'eau | Vérifié (rues, marché, écoles) ; rive rapprochée · [carte](https://www.openstreetmap.org/#map=17/5.3097/-3.9682) | aucun | sans photo trouvée du quartier même ; allure de [Marcory](https://commons.wikimedia.org/wiki/Category:Marcory) |
| Champroux (marcory) | Le grand stade vert qui remplit tout un pâté de maisons, les rangées d'immeubles au nord | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3051/-3.9926) | La Plasse, Rond-Point (sans parking) | sans photo trouvée du quartier même ; allure de [Marcory](https://commons.wikimedia.org/wiki/Category:Marcory) |
| Commerce (plateau) | Le boulevard à double voie, les carrés de verdure à l'ouest, les tours et banques à l'est | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3235/-4.0195) | aucun | Plateau : [les tours](https://www.routard.com/fr/guide/afrique/cote-d-ivoire/abidjan-et-lagune/abidjan) et [vues depuis Treichville](https://commons.wikimedia.org/wiki/Category:Treichville) |
| Indénié (plateau) | Entre deux avenues, au pied de la grande rue du nord : les immeubles espacés, les cours vertes, la mosquée | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3404/-4.0225) | aucun | Plateau : [les tours](https://www.routard.com/fr/guide/afrique/cote-d-ivoire/abidjan-et-lagune/abidjan) et [vues depuis Treichville](https://commons.wikimedia.org/wiki/Category:Treichville) |
| Plateau Nord (plateau) | Le marché couvert face au grand parc, les tours administratives et le château d'eau à l'ouest | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.333/-4.0215) | aucun | Plateau : [les tours](https://www.routard.com/fr/guide/afrique/cote-d-ivoire/abidjan-et-lagune/abidjan) et [vues depuis Treichville](https://commons.wikimedia.org/wiki/Category:Treichville) |
| Plateau Sud (plateau) | La sortie du pont et sa double voie, la gare des taxis, les vieux immeubles du bas du Plateau, la lagune | Vérifié (rive rapprochée) · [carte](https://www.openstreetmap.org/#map=17/5.3175/-4.0185) | Bon Pris | Plateau : [les tours](https://www.routard.com/fr/guide/afrique/cote-d-ivoire/abidjan-et-lagune/abidjan) et [vues depuis Treichville](https://commons.wikimedia.org/wiki/Category:Treichville), avec le pont et la lagune |
| Vridi (port-bouet) | Le canal et le cargo qui passe, les grues du quai, les grands entrepôts | Vérifié (rues, entrepôts) ; canal rapproché · [carte](https://www.openstreetmap.org/#map=17/5.2649/-4.0023) | aucun | [le canal vu du ciel](https://afrique.le360.ma/cote-divoire/economie/2019/02/22/25167-cote-divoire-le-canal-de-vridi-rehabilite-pour-augmenter-le-trafic-maritime-25167) et [ses digues](https://www.koaci.com/article/2022/02/25/cote-divoire/societe/cote-divoire-port-autonome-dabidjan-paa-reprise-de-la-navigation-dans-le-canal-de-vridi_157961.html) |
| Gonzagueville (port-bouet) | Les rues de sable entre les cocotiers, la grande route au sud et ses étals | Vérifié (rues) ; maisons et repères composés · [carte](https://www.openstreetmap.org/#map=17/5.248/-3.8959) | aucun | [maisons basses au bord du sable](https://atlas-bleu.cnrs.fr/en/vulnerability-of-ivory-coast-beaches-to-erosion/) |
| Adjouffou (port-bouet) | Le damier serré près de l'aéroport, sa clôture au nord, le marché le long de la rue | Vérifié (rues, église) ; maisons composées · [carte](https://www.openstreetmap.org/#map=17/5.2492/-3.9105) | aucun | [même littoral](https://atlas-bleu.cnrs.fr/en/vulnerability-of-ivory-coast-beaches-to-erosion/) |
| Phare (port-bouet) | Le phare carré tout blanc et ses trois galeries, la plage et les cocotiers, la rue qui descend à la mer | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.2509/-3.9579) | Centre Coup de Soleil | [le phare actuel](https://www.ibiblio.org/lighthouse/civ.htm) |
| Biafra (treichville) | Les pâtés longs et serrés à l'est de la grande rue, le parc à l'ouest | Vérifié (rues, pâtés, parc) · [carte](https://www.openstreetmap.org/#map=17/5.3134/-4.0048) | aucun | sans photo trouvée du quartier même ; allure de [Treichville](https://commons.wikimedia.org/wiki/Category:Treichville) |
| Belleville (treichville) | Le grand marché couvert et ses étals, le pont qui passe à l'est | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.305/-3.998) | aucun | [l'intérieur du marché](https://news.abidjan.net/articles/484972/treichville-un-incendie-eclate-au-marche-de-belleville) |
| Apollo (treichville) | Le croisement de l'avenue des maquis : terrasses de tous les côtés, immeubles aux balcons peints | Composé (avenue 12 et rue 11 situées d'après la presse, sans point sur la carte) · [carte](https://www.openstreetmap.org/#map=17/5.302/-4.0055) | aucun | sans photo trouvée du quartier même ; allure de [Treichville](https://commons.wikimedia.org/wiki/Category:Treichville) |
| France-Amérique (treichville) | Le grand carrefour du boulevard à double voie, la station, les pâtés d'immeubles, la voie ferrée derrière | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3015/-4.0125) | King Cache, C'est D'ici | sans photo trouvée du quartier même ; allure de [Treichville](https://commons.wikimedia.org/wiki/Category:Treichville) |
| Siporex (yopougon) | Le croisement des deux boulevards, la gare des gbakas et le marché au nord-ouest, la pharmacie au coin, les rangées d'immeubles | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3542/-4.0746) | King Cache, Bon Pris | sans photo trouvée du carrefour entier ; [les étals sur la voie](https://www.koaci.com/article/2025/01/07/cote-divoire/societe/cote-divoire-yopougon-siporex-une-route-renovee-mais-envahie-par-le-desordre-urbain-a-qui-la-faute_183573.html) et [les boutiques le soir](https://www.koaci.com/article/2026/12/18/cote-divoire/societe/cote-divoire-4-mois-apres-lindependance-a-yopougon-quand-les-blocs-de-beton-separant-la-voie-principale-seront-ils-remis-en-place-les-pietons-en-danger_203826.html) |
| Niangon (yopougon) | Le carrefour en croix de deux grandes rues, la station à l'angle, les pavillons bien rangés, les écoles | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3291/-4.1035) | aucun | [la grande voie en travaux](https://www.koaci.com/article/2026/07/23/cote-divoire/societe/cote-divoire-yopougon-magasin-vers-la-fin-du-calvaire-des-usagers-avec-la-rehabilitation-en-cours-de-la-voie_198843.html) |
| Maroc (yopougon) | Les deux mosquées à l'est, la pharmacie sur la grande rue, les cours serrées le long des petites rues | Vérifié · [carte](https://www.openstreetmap.org/#map=17/5.3394/-4.0992) | C'est D'ici | sans photo trouvée exploitable |
| Toits Rouges (yopougon) | Les rangées de logements bas à toit rouge, le grand terrain au milieu, la mosquée et la pharmacie | Vérifié (rues, terrain, repères) ; rangées composées · [carte](https://www.openstreetmap.org/#map=17/5.3313/-4.055) | King Cache | sans photo trouvée |

### Les 22 cités

| Lieu | Ce qui la fait reconnaître | Source | Photo suivie |
|---|---|---|---|
| Cité Grâce-Matinée (abobo) | Une boucle derrière le portail, la chapelle au fond, les cours serrées de chaque côté | Vérifié (rues) · [carte](https://www.openstreetmap.org/#map=17/5.4192/-3.9932) | sans photo trouvée du quartier même ; allure de [Abobo](https://commons.wikimedia.org/wiki/Category:Abobo) |
| Cité L'Habitude (abobo) | Une échelle de trois rues, l'entrée par celle du milieu, les cours de l'ancien habitat groupé | Vérifié (rues) · [carte](https://www.openstreetmap.org/#map=17/5.4328/-4.0095) | sans photo trouvée du quartier même ; allure de [Abobo](https://commons.wikimedia.org/wiki/Category:Abobo) |
| Cité des 221 Logements (adjame) | Les tours de logements de douze étages au pignon peint, le grand bloc, le petit marché à l'entrée | Vérifié (rues, église, bâtiment courbe non repris) · [carte](https://www.openstreetmap.org/#map=17/5.3498/-4.0161) | [les grandes tours](https://www.koaci.com/article/2020/09/16/cote-divoire/societe/cote-divoire-fin-de-calvaire-pour-la-population-des-cinq-tours-des-220-logements-la-fourniture-et-pose-de-cinq-nouveaux-ascenseurs-pour-bientot_145021.html) |
| Cité Habitat Extensible (adjame) | Les barres d'immeubles en peigne le long de l'allée, chacune agrandie à sa façon | Vérifié (rues ; point du quartier « Habitat » d'Adjamé) · [carte](https://www.openstreetmap.org/#map=17/5.3589/-4.0239) | sans photo trouvée du quartier même ; allure de [Adjamé](https://commons.wikimedia.org/wiki/Category:Adjam%C3%A9) |
| Cité Fait-Monter (attecoube) | Sur la hauteur, au-dessus de la lagune : une grande boucle, des palmiers et un belvédère au bord de l'eau | Vérifié (rues) ; maisons composées · [carte](https://www.openstreetmap.org/#map=17/5.3586/-4.0361) | sans photo trouvée |
| Cité Marinade (bingerville) | Les pavillons bien alignés à l'est de la grande rue, le bassin et ses palmiers à l'entrée | Vérifié (rues ; lieu déduit d'une pharmacie du même nom) · [carte](https://www.openstreetmap.org/#map=17/5.3661/-3.9088) | sans photo trouvée |
| Cité Élastique (bingerville) | Les rangées d'hévéas le long des rues droites, les pavillons jumeaux | Vérifié (rues) · [carte](https://www.openstreetmap.org/#map=17/5.3658/-3.9089) | sans photo trouvée |
| Cité Les Papayés (cocody) | L'entrée par le boulevard à l'est, les pavillons en rangs, les jardins et l'aire de jeux au centre | Vérifié (rues, maisons) · [carte](https://www.openstreetmap.org/#map=17/5.3964/-3.9934) | sans photo trouvée du quartier même ; allure de [Cocody](https://commons.wikimedia.org/wiki/Category:Cocody) |
| Cité des Zarts (cocody) | Les immeubles bas dans la verdure, la scène en plein air, l'école au cœur de la cité | Vérifié (rues, écoles, bâtiments) · [carte](https://www.openstreetmap.org/#map=17/5.3466/-3.9998) | sans photo trouvée du quartier même ; allure de [Cocody](https://commons.wikimedia.org/wiki/Category:Cocody) |
| Cité Superstar (cocody) | Les villas en éventail derrière la grande rue, l'étoile de lumière au rond-point d'entrée | Vérifié (rues, maisons) · [carte](https://www.openstreetmap.org/#map=17/5.3999/-3.9817) | sans photo trouvée du quartier même ; allure de [Cocody](https://commons.wikimedia.org/wiki/Category:Cocody) |
| Cité des 147 et Demi (koumassi) | Les longues rangées de logements collés, une allée tous les deux rangs | Vérifié (rues, longues rangées) · [carte](https://www.openstreetmap.org/#map=17/5.3083/-3.945) | sans photo trouvée |
| Résidences Allô-Maman (koumassi) | Le losange de petites villas serrées, l'entrée depuis le boulevard à l'ouest, l'eau derrière | Vérifié (rues, maisons) · [carte](https://www.openstreetmap.org/#map=17/5.2799/-3.9682) | sans photo trouvée |
| Cité Bissap (marcory) | Le petit jardin tout en longueur, les villas basses en damier, les haies en fleurs | Vérifié (rues, villas, jardin) · [carte](https://www.openstreetmap.org/#map=17/5.299/-3.9818) | sans photo trouvée |
| Cité Si-Jolie (marcory) | Les petits immeubles peints autour du square, le monument au milieu | Vérifié (rues du secteur) ; plan de la cité composé · [carte](https://www.openstreetmap.org/#map=17/5.3/-3.9772) | sans photo trouvée |
| Cité Escalope (plateau) | Les immeubles posés en quinconce dans leur parc, au-dessus de la voie de la lagune | Vérifié (parc, plots d'immeubles) · [carte](https://www.openstreetmap.org/#map=17/5.3225/-4.0152) | sans photo trouvée |
| Cité En-Rang (plateau) | Les maisons de cheminots en rang d'oignons, la petite gare au bout de l'allée | Composé (logements de cheminots, d'après la presse) | sans photo trouvée |
| Cité Rien-à-Déclarer (port-bouet) | Les trois terrains de sport côte à côte à l'est, les pavillons dans le sable, les cocotiers | Vérifié (rues, terrains, église) · [carte](https://www.openstreetmap.org/#map=17/5.2549/-3.9396) | sans photo trouvée |
| Cité Si-Reine (port-bouet) | La cité qui finit sur la plage : cocotiers, pirogues et apatam face à la mer | Composé (rues du bord de mer proche) · [carte](https://www.openstreetmap.org/#map=17/5.254/-3.966) | sans photo trouvée |
| Cité Les Haras (treichville) | Le grand bloc en longueur, les immeubles à cour, la gare des woro-woros devant le portail | Vérifié (rues, grands blocs, gares) · [carte](https://www.openstreetmap.org/#map=17/5.2999/-4.0034) | [une façade de la cité](https://commons.wikimedia.org/wiki/Category:Treichville) |
| Cité du Bon-Port (treichville) | Les barres d'immeubles rangées comme des conteneurs, les entrepôts du port derrière, la grue au loin | Vérifié (rues, barres, église, mosquée) · [carte](https://www.openstreetmap.org/#map=17/5.2888/-4.0067) | sans photo trouvée |
| Cité Les Caféinés (yopougon) | Deux allées parallèles depuis la grande rue, les petites maisons dos à dos, l'arbre à café du portail | Vérifié (rues, maisons) · [carte](https://www.openstreetmap.org/#map=17/5.3264/-4.1066) | sans photo trouvée |
| Cité An 3000 (yopougon) | La cité « du futur » : rues en équerre, place carrelée et son monument, immeubles neufs à l'entrée | Composé (existence citée par la presse, sans emplacement) | sans photo trouvée |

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

Fait, compilé et testé : la liste, les 66 plans de rue, les règles, le serveur, les écrans, les enseignes et les tests. Les captures sont des rendus faits hors de Unity avec les vrais modèles posés selon le plan.

Reste à faire :

- [ ] Regarder à l'écran `AreaMenu` (Trajet, puis « Quartiers et cités ») et `LotMenu` (la fiche devant un panneau) : jamais affichés.
- [ ] Le bouton « Cités et terrains, par adresse » d'UrImmobilier tient sur deux lignes : raccourcir le texte.
- [x] Vraie modélisation des quartiers et des cités, d'après OpenStreetMap et des photos.
- [ ] Regarder les 66 lieux dans le jeu, sur un téléphone, et les faire confirmer par des habitants.
