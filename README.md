# Sims Babi

Base d'un jeu de simulation de vie, sous Unity 6 (URP).

## Ouvrir le projet

1. Dans Unity Hub, installer Unity **6000.3.31f1** (6.3 LTS) ou une version 6000.3 plus récente.
2. **Add > Add project from disk**, puis choisir ce dossier.
3. Ouvrir `Assets/SimsBabi/Scenes/Maison.unity` et appuyer sur **Play**.

La maison, les habitants et l'interface sont créés au lancement : la scène paraît vide avant d'appuyer sur Play.

## Commandes

| Action | Commande |
| --- | --- |
| Choisir un habitant | Clic gauche dessus, ou Tab |
| Se déplacer / utiliser un meuble | Clic gauche sur le sol / le meuble |
| Discuter | Clic droit sur l'autre habitant |
| Pause, vitesses x1, x5, x20 | Espace, 1, 2, 3 |
| Construire | B (R tourne le meuble, Échap quitte) |
| Caméra | ZQSD ou flèches, molette, A / E ou clic molette |

## Organisation

- `Assets/SimsBabi/Scripts/Core` : la simulation, sans dépendance à Unity (besoins, trajets, meubles, argent, choix autonomes).
- `Assets/SimsBabi/Scripts/Game` : affichage, contrôles et interface.
- `Assets/SimsBabi/Tests` : tests de la simulation (**Window > General > Test Runner > EditMode**).

Ajouter un meuble : une entrée dans `FurnitureCatalog` (`Core/Furniture.cs`), puis son apparence dans `Shapes.BuildFurniture` (`Game/Shapes.cs`).
