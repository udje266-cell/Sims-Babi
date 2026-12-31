# Prix des maisons de luxe

Relevés le 26 décembre 2026, en millions de francs CFA, à Abidjan. Ce sont des **prix demandés** dans des annonces, qui se négocient ; les prix signés chez le notaire ne sont pas publics. Le jeu garde un prix par type et par commune ; ils sont dans `Mansion` (`Mansions.cs`).

## Dans le jeu

| Maison | Yopougon | Marcory | Bingerville | Cocody |
|---|---|---|---|---|
| Villa basse | 60 | 70 | 50 | 85 |
| Villa basse, piscine | – | – | – | 750 |
| Duplex | 80 | 90 | 90 | 190 |
| Duplex, piscine | – | 600 | 270 | 350 |
| Triplex | – | – | 210 | 250 |
| Triplex, piscine | – | – | 350 | 450 |

Un tiret veut dire qu'aucune annonce n'a été trouvée : le jeu n'en vend pas là.

## Équipements

Chaque maison a une partie seulement des équipements, jamais tous. Ce choix est le nôtre : les annonces ne parlent presque jamais de sous-sol ni d'ascenseur.

| Maison | Sous-sol | Ascenseur | Grande piscine |
|---|---|---|---|
| Villa basse, piscine, Cocody | oui | – | oui |
| Duplex, Cocody | oui | – | – |
| Duplex, piscine, Bingerville | oui | – | oui |
| Duplex, piscine, Cocody | – | oui | oui |
| Duplex, piscine, Marcory | oui | oui | oui |
| Triplex, Cocody | – | oui | – |
| Triplex, piscine, Bingerville | – | oui | oui |
| Triplex, piscine, Cocody | oui | – | oui |

Les autres n'ont que leur jardin et leurs étages.

## Déblocage

Une maison s'ouvre quand le solde La Vague a atteint une fois **le quart de son prix** : 12,5 millions pour la première, 187,5 pour la dernière. L'argent reçu d'autres joueurs compte aussi, une fois passées les cinq minutes où l'envoi peut s'annuler, comme pour les business. Une fois ouverte, elle le reste.

## Agrandir sa maison

| Travaux | Prix | Durée | D'où ça vient |
|---|---|---|---|
| Un étage (126 m²) | 31,5 M | 4 jours de jeu | 250 000 F/m² : [Transivoire](https://transivoiregroupe.com/villas-duplex/) ; [Go Africa Online](https://www.goafricaonline.com/) donne 180 000 à 300 000 F/m² |
| Un deuxième étage (72 m² et terrasse de 54 m²) | 24 M | 4 jours | le même prix, terrasse au tiers environ |
| Un sous-sol (126 m²) | 38 M | 5 jours | **estimation** : le prix d'un étage, plus 20 % pour creuser |
| Une piscine de 3 m sur 4 | 12 M | 2 jours | piscine en béton dès 12 M (Transivoire), dès 5,5 M (Aqahom) |
| Un ascenseur | 20 M | 2 jours | **estimation** : aucun prix public trouvé à Abidjan, les installateurs répondent sur devis |

L'agence reprend 85 % de ces travaux avec la maison. Une piscine coûte 40 000 F par mois à entretenir, une grande 60 000 F.

## La gamme de luxe

Demande du créateur (26 déc.) : des équipements de luxe, « pas les mêmes que les basiques ». 34 meubles à part dans la boutique ; toute maison de luxe meublée en est équipée, et la salle d'eau aussi quand elle est vide. Le supplément « meublée » est la somme des prix : de 22 M pour la villa basse de Yopougon à 93 M pour le triplex avec piscine de Cocody. Le reste de la boutique, les sols, les escaliers et les ascenseurs : `PRIX_BOUTIQUE.md`.

Relevés sur Jumia Côte d'Ivoire le 26 déc. 2026 (canapé : page gardée du 23 oct.) :

| Meuble | Prix du jeu | Annonce |
|---|---|---|
| Écran plat 98 pouces | 1 400 000 | aucun 98 pouces en ligne ; les 100 pouces vont de 1 390 000 à 1 500 000 ([page](https://www.jumia.ci/mlp-tv-100-pouces/)) |
| Panoramique en cuir | 3 500 000 | 3 501 625 ([page](https://www.jumia.ci/mlp-canape-d-angle/)) |
| Frigo américain | 1 575 000 | 1 574 100, quatre portes noir inox ([page](https://www.jumia.ci/mlp-refrigerateur-americain/)) |
| Climatiseur armoire | 1 220 000 | 1 219 000, 4 CV ([page](https://www.jumia.ci/mlp-armoire-clim/)) |
| Tapis de course | 1 180 000 | 1 177 200 ([page](https://www.jumia.ci/tapis-de-course/)) |

**Tous les autres prix sont des estimations** : jacuzzi, billard, baignoire îlot, cuisine équipée, piano, dressing… n'ont pas d'annonce fiable en ligne à Abidjan.

## D'où ça vient

| Maison | Annonces trouvées | Source |
|---|---|---|
| Villa basse, Yopougon | 65 (Sideci, 5 pièces, 200 m²) et 65 (Sideci, 7 pièces, 250 m²) ; guide : 35 à 55 pour 3 ou 4 pièces | [IvoireDomi](https://ivoiredomi.ci/villas-a-vendre-yopougon/), données du 29 nov. 2026 ; [Asahci](https://asahci.com/maison-a-vendre-50-millions-abidjan/), mars 2026 |
| Villa basse, Marcory | 70 (Marcory Centre, 4 pièces, 195 m²) et 140 (Zone 4, 4 pièces, 220 m²) ; le type « basse » n'est pas écrit | [IvoireDomi](https://ivoiredomi.ci/villas-a-vendre-marcory/), 3 déc. 2026 |
| Villa basse, Bingerville | 45 (4 pièces, 300 m²), 47, 50, 50, 55 | [IvoireDomi](https://ivoiredomi.ci/annonce/villa-basse-en-vente-10/), 19 sept. 2026 ; [Keur-Immo](https://keur-immo.com/en/ivory-coast/houses-villas-for-sale-in-bingerville/), oct. 2026 |
| Villa basse, Cocody | 85 (Attoban, 4 chambres) ; 400 et 480 aux Deux-Plateaux sur 525 et 875 m² | [Moboo](https://moboo.ci/en-vente/maison-a-vendre), sans date ; [Keur-Immo](https://keur-immo.com/en/ivory-coast/villas-and-houses-for-sale-in-cocody/), 26 déc. 2026 |
| Villa basse avec piscine, Cocody | 750 (Farandole, 5 pièces, 1 000 m²) et 850 (Vallons, 7 pièces, 800 m²) | [Keur-Immo](https://keur-immo.com/cote-divoire/annonce-immobiliere-cote-divoire/cocody-a-vendre-villa-basse-5-pieces-avec-piscine-2-plateaux-farandole/), nov. 2026 ; [IvoireDomi](https://ivoiredomi.ci/annonce/villa-basse-en-vente-a-cocody-2-plateaux-les-vallons/), 9 sept. 2026 |
| Duplex, Yopougon | 55, 70, 80, 180, 220 (4 à 8 pièces, 200 à 600 m²) | [IvoireDomi](https://ivoiredomi.ci/villas-a-vendre-yopougon/), 29 nov. 2026 |
| Duplex, Marcory | 90 (Marcory Centre, 4 pièces, 150 m²) | [IvoireDomi](https://ivoiredomi.ci/villas-a-vendre-marcory/), 3 déc. 2026 |
| Duplex avec piscine, Marcory | 540 à 600 au quartier résidentiel (8 pièces, 450 m²) : **l'annonce ne parle pas de piscine, prix estimé** | même page |
| Duplex, Bingerville | 45 à 160, la plupart entre 75 et 120 (4 à 7 pièces, 160 à 400 m²) | [Keur-Immo](https://keur-immo.com/en/ivory-coast/houses-villas-for-sale-in-bingerville/), oct. 2026 |
| Duplex avec piscine, Bingerville | 200 à 375, milieu à 314 ; 220 et 250 ailleurs | [IvoireDomi](https://ivoiredomi.ci/villas-a-vendre-bingerville-avec-duplex-et-piscine/), 15 nov. 2026 ; Keur-Immo |
| Duplex, Cocody | 190 (Angré, 7 pièces, 400 m²), 200 (Riviera 3), 310 | [Keur-Immo](https://keur-immo.com/en/ivory-coast/villas-and-houses-for-sale-in-cocody/), 26 déc. 2026 |
| Duplex avec piscine, Cocody | 350 (Riviera Faya, 8 pièces, 571 m²), 450 (M'Badon), 600 à 700 (Vallons) | [IvoireDomi](https://ivoiredomi.ci/annonce/villa-duplex-moderne-de-8-pieces-avec-piscine-et-jardin/), 26 août 2026 ; Keur-Immo |
| Triplex, Bingerville | 200, 200, 220, 225 (5 à 7 pièces, 340 à 380 m²) | Keur-Immo ; [Agentiz](https://ci.agentiz.com/en/abidjan-for-sale-housing-residential-property/filter-type23), sans date |
| Triplex avec piscine, Bingerville | 350 (vue sur la lagune, 300 m²) ; une annonce isolée à 90 | Agentiz ; Keur-Immo |
| Triplex, Cocody | 160 (Abatta, 9 pièces, 300 m²), 210 (Riviera 3, 307 m²), 325 (M'Badon, 400 m²) | Agentiz ; IvoireDomi |
| Triplex avec piscine, Cocody | 320 à 395 (Abatta), 350 et 650 (Riviera 4), 450 (M'Badon, 5 pièces, 300 m²) | Agentiz ; [i-mmolink](https://www.i-mmolink.com/listing/a-vendre-villa-triplex-5-pieces-avec-piscine-vue-lagunaire-riviera-mbadon/), sans date |

Construire une piscine : à partir de 5,5 millions en béton, 8,5 à débordement, 9,5 en miroir ; entretien à partir de 60 000 F par mois ([Aqahom](https://aqahom.com/prix-piscine-abidjan/), sans date). L'écart entre une maison avec et sans piscine est bien plus grand dans les annonces, parce que le terrain et le quartier changent aussi.

Au-dessus : des villas de 1,3 à 4,5 milliards à la Riviera Golf. Le jeu s'arrête avant : un prix ne peut pas dépasser 2,1 milliards. Le solde de La Vague, lui, n'a pas de plafond.

## Neuf maisons au plan unique

Demandées le 31 décembre 2026 : cinq triplex, deux duplex et deux villas basses, avec plan complet et tout le mobilier, parce que les seize premières partagent le même plan. Les plans sont dans `Core/HomePlans.cs`, une lettre par pièce ; les meubles, dans `Core/HomePlanFurniture.cs`. Prix proposés, entre ceux du jeu et les annonces ci-dessus.

| Maison | Où | Prix vide | Surface, pièces | D'où vient l'idée |
|---|---|---|---|---|
| Villa Patio, en U autour de la piscine | Cocody | 320 M | 192 m², 7 | [Villa C.H., Cocody, Plan R Studio](https://www.archdaily.com/979424/villa-ch-plan-r-studio) ; [plan 65623BS](https://www.architecturaldesigns.com/house-plans/modern-florida-home-plan-with-pool-courtyard-65623bs) |
| Villa des Pavillons, quatre pavillons | Bingerville | 160 M | 136 m², 6 | [Villa Mondoukou, Aznar et Tailly](https://www.stirworld.com/see-features-villa-mondoukou-extols-the-vibrancy-and-versatility-of-low-cost-materials) |
| Duplex L'Équerre, en L | Marcory | 240 M | 260 m², 8 | [plan 72108DA](https://www.architecturaldesigns.com/house-plans/wrap-around-central-courtyard-with-large-pool-72108da), avec un étage |
| Duplex Pilotis, l'étage déborde sur la piscine | Cocody | 480 M | 400 m² avec sous-sol, 13 | [The Seasons, Guinée, MOST Studio](https://www.e-architect.com/africa/the-seasons-villa-guinea-west-africa) |
| Triplex La Vigie, une tour | Marcory | 380 M | 240 m², 9 | [plan 666239RAF](https://www.architecturaldesigns.com/house-plans/3-story-modern-house-plan-with-elevator-and-front-garage-4237-sq-ft-666239raf) ; [plan 81792AB](https://www.architecturaldesigns.com/house-plans/modern-home-plan-with-rooftop-deck-and-elevator-81792ab) |
| Triplex Les Gradins, une terrasse par étage | Bingerville | 420 M | 322 m², 10 | [plan 680687VR](https://www.architecturaldesigns.com/house-plans/contemporary-three-story-house-plan-with-four-bedrooms-and-rooftop-deck-680687vr) |
| Triplex La Cour, autour d'une cour | Cocody | 650 M | 356 m², 13 | [Villa C.H.](https://www.archdaily.com/979424/villa-ch-plan-r-studio) pour la cour ; programme des triplex du Vallon |
| Triplex La Passerelle, deux ailes reliées | Bingerville | 550 M | 398 m², 12 | [plan 871012JEN](https://www.architecturaldesigns.com/house-plans/luxury-modern-home-plan-with-expansive-outdoor-living-spaces-and-pool-concept-871012jen) |
| Triplex Les Décalés, trois blocs de travers | Cocody | 700 M | 328 m², 9 | [Villa H, Tunis, ARK-architecture](https://www.archdaily.com/1036273/villa-h-ark-architecture) |

On a repris les programmes et les formes, jamais un plan exact : tout est redessiné pour le terrain du jeu (24 m sur 13). Un triplex de sept pièces se vend 550 millions à la [Riviera Abatta](https://www.expat.com/fr/immobilier/afrique/cote-d-ivoire/42-maisons-a-vendre/785756-vente-dune-villa-triplex-t7-a-cocody-riviera-abatta-dans-une-cite.html).

Chaque plan dit les travaux qu'il permet : un ascenseur, un sous-sol, ou rien. Le serveur refuse les autres. Quatre styles sont ajoutés aux cinq premiers : tropical, terre, atelier, béton et bois.

## Façades

Photos regardées le 27 décembre 2026, pour les traits seulement ; aucune maison réelle n'est copiée.

- [Villa de Riviera Golf, Beverly Hills](https://www.expat.com/fr/immobilier/afrique/cote-d-ivoire/42-maisons-a-vendre/788187-a-vendre-prestigieuse-villa-8-pieces-plus-piscine-cocody-riviera-golf-4-beverly-hills-abidjan.html) : murs pêche, colonnes blanches, balustres, toit de tuiles. C'est le style « glamour ».
- [Triplex de Feh Kessé, Bingerville](https://www.expat.com/fr/immobilier/afrique/cote-d-ivoire/42-maisons-a-vendre/808350-mise-en-vente-dun-triplex-haut-standing-de-07-pieces-a-bingerville-feh-kesse.html) : grandes baies, garde-corps en verre, lames de bois. Styles « contemporain » et « nature ».
- [Triplex de 1 200 m², Bingerville](https://www.expat.com/fr/immobilier/afrique/cote-d-ivoire/42-maisons-a-vendre/801059-mise-en-vente-dun-magnifique-triplex-bati-sur-une-superficie-de-1200-m2-a-bingerville.html) : balcon sur de gros poteaux, rambarde noire. Style « chic africain ». La même page montre une maison basse aux murs orange et au toit rouge, pour le style « coloré ».
- [Duplex de Riviera Faya](https://www.expat.com/fr/immobilier/afrique/cote-d-ivoire/42-maisons-a-vendre/778174-a-vendre-duplex-8-pieces-plus-piscine-cocody-riviera-faya-ephrata-abidjan.html) : pierre d'ardoise au bord de la piscine.

Claustras, haies et couleurs des murs de clôture sont notre choix. Dans la rue, la maison est à vraie taille sur une parcelle de 26 m sur 14, à la place de deux bâtiments ordinaires (`Plots.cs`, `EstateGarden.cs`). S'il n'en reste pas, elle va sur une parcelle ordinaire, en plus petit et sans jardin.

Les photos d'UrImmobilier se refont avec le menu BabiSims > Photographier les maisons de luxe (`Editor/MansionPhotos.cs`).

## Le temps qu'il faut
Un mois de jeu dure 7 heures réelles et le travail continue hors ligne. Au plus haut salaire (médecine, doctorat, dernier échelon : 2 100 000 F par mois), sans rien dépenser : 50 millions en une semaine réelle, 350 en sept semaines, 750 en quinze semaines environ.
