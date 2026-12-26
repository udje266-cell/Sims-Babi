# Véhicules

## Ce qui roule vraiment à Abidjan
- Voiture neuve la plus vendue en 2025 : une petite berline Suzuki, et cinq Suzuki dans les sept premières ([Best Selling Cars](https://bestsellingcarsblog.com/2026/03/cote-divoire-ivory-coast-full-year-2025-suzuki-dzire-repeats-at-1/)). Un autre blog met la berline Toyota en tête, avec des chiffres douteux ([Erooamba](https://erooamba.com/posts/voitures-plus-vendues-cote-divoire-2026)).
- Chauffeurs VTC : surtout de petites Suzuki ([Erooamba](https://erooamba.com/posts/devenir-chauffeur-vtc-abidjan-yango-heetch-2026), [Afrique IT News](https://afriqueitnews.com/tech-media/vtc-participent-discretement-rajeunissement-parc-automobile-ivoirien/)). La Soussouki Désiré est donc bien la voiture d'UriGo.
- Taxis compteurs rouge orangé partout ; woro-woro jaunes à Cocody, bleus à Yopougon, verts à Marcory ([Seneweb](https://www.seneweb.com/fr/news/Video/transport-interurbain-a-abidjan-chaque-c_n_431658.html), [Le360](https://afrique.le360.ma/cote-divoire/economie/2021/12/27/36497-cote-divoire-les-woro-woro-ces-taxis-communaux-populaires-dabidjan-36497/)).

## Trois sources comparées
Le créateur a validé la Karité le 26 décembre 2026 et demandé le reste de la gamme, avec plusieurs couleurs par modèle : tout est donc fait dans le projet, sans dépense.

| Source | Qualité | Licence | Prix |
|---|---|---|---|
| Libre ([OpenGameArt](https://opengameart.org/content/psx-style-cars), Kenney) | environ 450 triangles pour les berlines trouvées, aucun habitacle annoncé : trop simple | CC0 | 0 |
| Pack payant ([Unity Asset Store](https://assetstore.unity.com/packages/3d/vehicles/land/realistic-cars-pack-mobile-ready-332880)) | bonne ; portes séparées, habitacle et versions allégées selon le pack | Asset Store, sans marque | environ 16 à 21 $ la voiture ou le petit pack |
| Sur mesure par un artiste ([Fiverr](https://www.fiverr.com/aunhaider805/create-3d-low-poly-vehicles-model-for-games)) | variable | à fixer avec l'artiste | dès 15 $, vers 60 $ avec habitacle |
| Sur mesure dans ce projet (Blender) | voir la Karité | à nous | 0 |

## Tontonya Karité, voiture de référence
4,60 × 1,78 × 1,45 m, empattement 2,70 m. Fabriquée par `Outils/blender/karite.py`, outils de carrosserie dans `carrosserie.py`. Dessin original.

| Version | Triangles | Affichée |
|---|---|---|
| `karite` | 31 251, dont environ 7 500 d'habitacle | à moins de 9 m |
| `karite_moyen` | 10 196 | de 9 à 24 m |
| `karite_loin` | 3 423 | au-delà |

Pièces séparées : quatre portes sur charnières, quatre roues, volant, habitacle, places. Matériaux `Peinture`, `Verre`, `Phare` et `Feu` à part, pour changer la couleur et allumer les feux.

## La gamme
Les voitures partagent l'atelier `voiture.py` ; `gamme.py` donne à chacune sa silhouette, ses mesures, ses phares, sa calandre, ses jantes et ses couleurs. Une version de près pèse 30 000 à 32 500 triangles, une moyenne 10 000, une lointaine 3 500. Deux-roues (`deux_roues.py`) : 8 000, 6 000 et 2 000.

Le jeu lit marques, noms et couleurs dans `Resources/vehicules.txt` : on y ajoute une couleur sans refaire le modèle ni toucher au code. Relancer `gamme.py` réécrit ce fichier ; une couleur à garder se met aussi dans `gamme.py`.

| Marque | Modèle | Genre | Couleurs |
|---|---|---|---|
| Tontonya | Karité | berline | 8 : rouge bissap, blanc, argent, gris bitume, noir, bleu lagune, sable, vert palmier |
| Tontonya | Ravi | SUV | 7 : bleu lagune, blanc, nacre, gris bitume, noir, rouge bissap, vert forêt |
| Tontonya | Hiluxe | pick-up | 7 : blanc, argent, gris bitume, rouge bissap, noir, bronze, kaki |
| Tontonya | Croisé | 4x4 | 6 : sable, blanc, noir, argent, kaki, bordeaux |
| Soussouki | Expresso | citadine | 6 : orange, blanc, argent, gris bitume, bleu ciel, jaune mangue |
| Soussouki | Souple | compacte | 7 : jaune mangue, rouge bissap, blanc, bleu lagune, argent, noir, turquoise |
| Soussouki | Désiré | berline | 6 : blanc, argent, gris bitume, rouge bissap, bleu lagune, cacao |
| Yundemain | Élantard | berline | 6 : argent, blanc, noir, bleu nuit, bordeaux, gris bitume |
| Yundemain | Toussotte | SUV | 6 : vert palmier, blanc, gris bitume, noir, orange, argent |
| Kiadi | Cératée | berline | 6 : bordeaux, blanc, argent, bleu lagune, noir, nacre |
| Kiadi | Sportagé | SUV | 6 : blanc, gris bitume, rouge bissap, bleu nuit, noir, bronze |
| Repneau | Klaxio | citadine | 6 : turquoise, blanc, rouge bissap, gris bitume, orange, noir |
| Repneau | Kangourou | utilitaire | 5 : blanc, argent, bleu lagune, jaune mangue, rouge bissap |
| Peujo | 2-Sans-Huile | citadine | 6 : bleu lagune, blanc, jaune mangue, noir, argent, bordeaux |
| Peujo | Partenerf | utilitaire | 5 : gris bitume, blanc, bleu ciel, rouge bissap, argent |
| Mitsoubliée | Elle-Deux-Sans | pick-up | 6 : orange, blanc, argent, noir, bleu nuit, gris bitume |
| Mitsoubliée | Pasjéro | 4x4 | 6 : vert forêt, blanc, argent, noir, sable, rouge bissap |
| Mercidès | Classe Eh | haut de gamme | 6 : noir, argent, blanc, bleu nuit, gris bitume, bordeaux |
| BMV | Série Noire | haut de gamme | 6 : bleu nuit, noir, blanc, gris bitume, rouge bissap, vert palmier |
| Yamadja | Cryptonne | moto | 6 : rouge bissap, bleu lagune, noir, vert palmier, jaune mangue, blanc |
| Yamadja | Au Max | scooter | 6 : bleu nuit, blanc, rouge bissap, gris bitume, turquoise, orange |

Noms validés par le créateur le 26 décembre 2026 : tous ceux de Yundemain, Kiadi, Repneau, Peujo, Mitsoubliée, Mercidès, BMV et Yamadja. Le cahier des charges ne donnait que la marque.

Dans la rue, « voiture » tire au sort un modèle et une couleur, les mêmes sur tous les téléphones. Taxi compteur orange et woro-woro jaune, bleu ou vert : une Désiré avec lanterne.

## Voitures de prestige
Demandées par le créateur le 26 décembre 2026. Elles ne s'obtiennent que dans UriMotor, ouverte à 100 000 000 F sur La Vague (`CarModel.Prestige`, `PhoneMotor.cs`). Marques et noms validés par le créateur le 26 décembre 2026.

| Marque | Modèle | Genre | Longueur × largeur sans rétroviseurs × hauteur (m) | Triangles | Couleurs |
|---|---|---|---|---|---|
| Porchiche | Neuf-Sans-Onze | coupé sport | 4,53 × 1,90 × 1,26 | 30 284 | 7 : crème, rouge piment, noir, argent, vert bouteille, bleu nuit, jaune mangue |
| Mercidès | Classe Gbê | 4x4 de prestige | 4,82 × 2,15 × 2,02 | 32 393 | 7 : noir mat, blanc, argent, kaki, bleu nuit, rouge piment, sable |
| Bentlente | Bien-Taillée | SUV de prestige | 5,13 × 2,01 × 1,74 | 31 366 | 7 : vert bouteille, noir, nacre, argent, bronze, bleu nuit, bordeaux |
| Astique-Matin | Dé-Brouille | grand tourisme | 4,74 × 1,96 × 1,25 | 32 284 | 7 : vert bouteille, argent, noir, bleu nuit, bordeaux, blanc, bronze |
| McLarmes | Sept-Vains | supercar | 4,43 × 1,98 × 1,17 | 31 565 | 7 : papaye, blanc, bleu électrique, gris fumée, noir, argent, turquoise |
| Ferraille | Testa-Rouillée | supercar | 4,54 × 2,02 × 1,14 | 32 136 | 7 : rouge piment, jaune mangue, noir, blanc, argent, bleu électrique, gris fumée |
| Roule-Roi | Fantoche | grande berline | 5,63 × 2,01 × 1,66 | 30 318 | 6 : noir, nacre, bleu nuit, bordeaux, argent, vert forêt |
| Lembourbini | Aventa-Dort | supercar | 4,66 × 2,10 × 1,13 | 32 764 | 8 : vert citron, or mangue, noir, blanc, violet aubergine, gris fumée, orange braise, bleu électrique |

Versions `_moyen` : 8 900 à 10 800 triangles ; `_loin` : 2 600 à 3 300.

Silhouettes : chaque supercar a sa propre carrosserie. Aventa-Dort en coin, à facettes et grand aileron ; Testa-Rouillée tout en courbes, ailes hautes et flanc creusé ; Sept-Vains en goutte, toit noir en bulle, sans aileron. La Classe Gbê est un 4x4 carré : ailes, baguettes, charnières et pare-chocs rapportés, roue de secours au hayon.

Le nom à l'arrière est clair sur une teinte foncée et foncé sur une teinte claire : `Shapes.Paint` s'en charge quand il repeint.

Dessins et emblèmes originaux : écrou, botte de pluie, larmes, porche, éclat, couronne, escargot, et la main de Mercidès. L'atelier `prestige.py` ajoute à `voiture.py` les carrosseries de coupé, prises d'air, ailerons, échappements et sièges baquets ; `gamme.py` garde les réglages. Les autres voitures n'ont pas changé.

### Prix
Validés par le créateur le 26 décembre 2026, avec les noms.

| Modèle | Achat | Location, par journée de jeu |
|---|---|---|
| Neuf-Sans-Onze | 85 000 000 F | 250 000 F |
| Classe Gbê | 110 000 000 F | 350 000 F |
| Bien-Taillée | 135 000 000 F | 400 000 F |
| Dé-Brouille | 150 000 000 F | 450 000 F |
| Sept-Vains | 180 000 000 F | 550 000 F |
| Testa-Rouillée | 210 000 000 F | 650 000 F |
| Fantoche | 330 000 000 F | 1 000 000 F |
| Aventa-Dort | 340 000 000 F | 1 000 000 F |

- Une seule voiture est sous les 100 000 000 F : à l'ouverture d'UriMotor, on peut déjà s'en offrir une. Les autres restent un but.
- La location coûte environ 0,3 % du prix par journée : louer un an de jeu (84 journées) revient à un quart du prix d'achat.
- Repère réel : à Abidjan, une voiture de luxe (Mercedes, BMW, Range Rover, Audi) se loue 80 000 F et plus par jour, avec 200 000 à 1 000 000 F de caution toutes catégories confondues ([Erooamba](https://erooamba.com/posts/louer-vehicule-cote-ivoire-2026)). Aucun tarif d'Abidjan trouvé pour une supercar.
- Les prix d'achat ne sont pas sourcés : les tarifs trouvés en ligne se contredisent, et aucun ne vient de Côte d'Ivoire.

### Dans la rue
Elles ne passent qu'à Cocody et au Plateau, une voiture sur quatre dans la circulation : c'est le nom « voiture_chic » dans `Decor.cs`. Le tirage dépend de l'emplacement, donc c'est aujourd'hui toujours la même : une Fantoche à Cocody, une Classe Gbê au Plateau.

### Portes
Séparées, charnière à l'avant. Pour une ouverture en élytre (Aventa-Dort), tourner la porte vers le haut de 58° autour de l'axe de largeur, puis de 7° vers l'extérieur : vérifié en image, sans code dans le jeu.

### Défauts connus
- Les flancs restent assez lisses : la ligne d'épaule se voit peu sur les teintes foncées, surtout sur la Fantoche.
- Bords de phares un peu crantés de très près ; au loin, roues à dix côtés et découpes dentelées.
- Testa-Rouillée et Aventa-Dort : 10 800 et 10 600 triangles à mi-distance, un peu au-dessus des 10 000 visés.
- Dans une sportive, le conducteur est assis plus bas et couché en arrière (`CarModel.IsLow`), sinon sa tête traverse le toit. Vu dans la Testa-Rouillée seulement.

## Pas encore fait
La version de près dépasse l'objectif de 25 000 triangles ; saleté, rayures, suspension, allumage des feux et ouverture des portes dans le jeu ; conduite (étape 6). La pose du conducteur n'existe que dans l'outil d'aperçu. Rien n'a été vu dans Unity ni sur téléphone.
