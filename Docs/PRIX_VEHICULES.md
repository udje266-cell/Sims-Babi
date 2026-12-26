# Prix des véhicules

Le créateur veut les vrais prix (26 décembre 2026). Relevés le 26 décembre 2026, en francs CFA, à Abidjan. Le jeu garde un prix neuf et un prix d'occasion par modèle ; ils sont dans `CarModel` (`Garage.cs`).

## Dans le jeu

| Modèle | Neuf | Occasion | D'où ça vient |
|---|---|---|---|
| Soussouki Expresso | 8 500 000 | 4 500 000 | neuf : [koto.ci](https://koto.ci/guide-auto/voitures-neuves/marque/suzuki/19) ; occasion : annonces de 3,85 à 5,8 millions sur [CoinAfrique](https://ci.coinafrique.com/categorie/voitures/suzuki) |
| Soussouki Désiré | 10 000 000 | 5 000 000 | mêmes sources ; annonces 2022 à 2024 de 3,85 à 6,8 millions |
| Tontonya Karité | 16 500 000 | 6 500 000 | berline de même taille : neuve sur [auto.ci](https://www.auto.ci/voiture-toyota-corolla-d-4-t-neuf-abidjan-108544), annonces de 2017 de 5,7 à 6,8 millions sur [CoinAfrique](https://ci.coinafrique.com/categorie/voitures/toyota) |
| Yamadja Cryptonne (moto) | 750 000 | 350 000 | neuf : 745 000 pour la Crypton chez le concessionnaire du Burkina, même franc CFA ([Banabaana](https://www.banabaana.com/ann_vendeur.php?id=41017)), faute de prix neuf ivoirien ; occasion : motos de 300 000 à 460 000 sur [CoinAfrique](https://ci.coinafrique.com/categorie/motos-et-scooters/yamaha), de 300 000 à 800 000 d'après [Beezy](https://blog.iambeezy.app/fr/devenir-livreur-abidjan-2026/) |
| Woro-woro | jamais neuf | 2 000 000 | 800 000 à 2 000 000 F en état correct ([Beezy](https://blog.iambeezy.app/fr/chauffeur-woro-woro-abidjan-revenus-taxes-demarrer-2026/)) |
| Gbaka | 22 000 000 | 8 000 000 | 20 à 22 millions neuf, 7,5 à 8 d'occasion : étude de la [Banque mondiale](https://documents1.worldbank.org/curated/en/180411468245110634/pdf/272620PAPER0SS1des0Gbakas010Abidjan.pdf), qui date de 1999, faute de prix récent |

Recette due chaque jour au propriétaire : 7 000 à 12 000 F pour un woro-woro (Beezy), le jeu prend 9 000 ; 15 000 à 25 000 F pour un gbaka d'occasion (Banque mondiale, 1999), le jeu prend 20 000. Un gbaka encaisse 30 000 à 38 000 F par jour d'après [Oxygène](https://oxygene-benin.bj/dans-lunivers-des-gbaka-a-abidjan-entre-incivisme-et-recettes-appreciables-un-environnement-reglemente/).

Location de moto : 60 000 à 85 000 F par mois à Abidjan d'après la même page de Beezy, soit 2 000 à 2 800 F par jour ; le jeu prend 3 000 F par jour.

Une autre source donne des prix neufs plus hauts ([Wilyz](https://wilyz.com/blog/acheter-suzuki-2026-cote-divoire-guide-complet)). Les prix d'annonce se négocient.

## Pour le reste de la gamme, quand elle se conduira
Fourchettes neuves en millions, d'après [Erooamba](https://erooamba.com/posts/catalogue-marques-voitures-cote-divoire-2026) ; à croiser avec des annonces avant de les mettre dans le jeu.

Ravi 22 à 32 ; Hiluxe 25 à 35 ; Croisé 40 à 70 ; Souple 8 à 11 ; Élantard 12 à 18 ; Toussotte 18 à 26 ; Cératée 12 à 18 ; Sportagé 17 à 25 ; Klaxio 9 à 13 ; Kangourou 11 à 16 ; 2-Sans-Huile 10 à 14 ; Partenerf 10 à 15 ; Elle-Deux-Sans 22 à 30 ; Pasjéro 35 à 55 ; Classe Eh 55 à 95 ; Série Noire 42 à 72.
Moto Au Max : seulement une occasion de 2018 à 1 200 000 à Cocody ; elle ne se vend pas encore dans le jeu.

## Crédit auto
- Taux de 8 à 14 % par an selon la banque ([Erooamba](https://erooamba.com/simulateurs/credit-auto)) : le jeu prend 11 %.
- Apport de 10 à 30 %, durée de 12 à 60 mois ([GoAfrica](https://www.goafricaonline.com/ci/articles/1004-financement-voiture-occasion-cote-ivoire)) : le jeu propose 20 ou 40 % d'apport, sur 24, 36, 48 ou 60 mois de jeu.
- La mensualité ne dépasse pas 33 % du salaire. Un métier illégal ne donne pas de crédit.
- Ancienneté : 7 journées de travail dans le même métier, soit un mois de jeu. En vrai, les banques demandent 6 mois à 1 an ([Voiture Côte d'Ivoire](https://www.voiture-cotedivoire.com/financement-credit-auto-cote-divoire/)), salaire domicilié et trois derniers bulletins ([BDU](https://bduci.com/pret-auto/)).
- Deux mensualités impayées de suite : la banque reprend la voiture.

## Couleurs des woro-woros
- Vert à Adjamé, Attécoubé, Marcory et Koumassi, jaune à Cocody, jaune au bas de caisse bleu à Port-Bouët, beige à deux bandes marron à Abobo, bleu à Yopougon ([Le360 Afrique](https://afrique.le360.ma/cote-divoire/economie/2021/12/27/36497-cote-divoire-les-woro-woro-ces-taxis-communaux-populaires-dabidjan-36497/)).
- Orange à Bingerville depuis 2020 ([Fraternité Matin](https://www.fratmat.info/article/201840/regions/bingerville/le-conseil-municipal-modernise-le-transport-urbain)).
- Bleu à Treichville (confirmé par l'auteur du jeu).
- Les variantes beige, à bande bleue et orange sont repeintes par `Outils/woro_couleurs.py`.
