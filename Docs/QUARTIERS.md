# Quartiers et cités

Validé le 27 décembre 2026 : 44 quartiers sous leur vrai nom et 22 cités au nom parodié, dans les 11 communes. Les rues actuelles sont provisoires : leur vraie modélisation vient ensuite.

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

## Dans le code

| Fichier | Rôle |
|---|---|
| `Core/Quarters.cs` | La liste : une ligne par lieu. Une majuscule en tête du nom court fait une cité. |
| `Core/Area.cs` | `Area` est une `Commune` qui a un `Parent`. `Lot` est une adresse : `cocody/papayes/3/7`, soit la tranche 3, numéro 7. |
| `Core/Address.cs` | L'adresse du joueur (`HomeLot`) et la rue devant chez lui (`StreetId`, `StreetBlock`). |
| `Core/Online/AreaPlans.cs` | Les rues provisoires. C'est le fichier à remplacer par les vraies : garder les `Lots` dans l'ordre des numéros. |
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
- [ ] Vraie modélisation des quartiers et des cités.
- [ ] En réunissant les branches : la planche d'enseignes est maintenant double (`Sculptor.cs`), et le numéro de protocole doit passer au-dessus des deux autres.
