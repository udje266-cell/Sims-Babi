# Véhicules

## Ce qui roule vraiment à Abidjan
- Voiture neuve la plus vendue en 2025 : une petite berline Suzuki, et cinq Suzuki dans les sept premières ([Best Selling Cars](https://bestsellingcarsblog.com/2026/03/cote-divoire-ivory-coast-full-year-2025-suzuki-dzire-repeats-at-1/)). Un autre blog met la berline Toyota en tête, avec des chiffres douteux ([Erooamba](https://erooamba.com/posts/voitures-plus-vendues-cote-divoire-2026)).
- Chauffeurs VTC : surtout de petites Suzuki ([Erooamba](https://erooamba.com/posts/devenir-chauffeur-vtc-abidjan-yango-heetch-2026), [Afrique IT News](https://afriqueitnews.com/tech-media/vtc-participent-discretement-rajeunissement-parc-automobile-ivoirien/)). La Soussouki Désiré est donc bien la voiture d'UriGo.
- Taxis compteurs rouge orangé partout ; woro-woro jaunes à Cocody, bleus à Yopougon, verts à Marcory ([Seneweb](https://www.seneweb.com/fr/news/Video/transport-interurbain-a-abidjan-chaque-c_n_431658.html), [Le360](https://afrique.le360.ma/cote-divoire/economie/2021/12/27/36497-cote-divoire-les-woro-woro-ces-taxis-communaux-populaires-dabidjan-36497/)).

## Trois sources comparées (choix du créateur attendu)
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

Pas encore fait : la version de près dépasse l'objectif de 25 000 triangles ; saleté, rayures, suspension, allumage des feux et ouverture des portes dans le jeu ; conduite (étape 6). La pose du conducteur n'existe que dans l'outil d'aperçu. Rien n'a été vu dans Unity ni sur téléphone.
