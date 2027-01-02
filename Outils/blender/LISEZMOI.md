# Modèles 3D

Les bâtiments, véhicules, arbres et commerces sont décrits en Python et construits par Blender 5.3 : formes, usure et
ombres cuites dans une seule texture par modèle.

```
python3.13 -m venv .venv && .venv/bin/pip install bpy==5.3.1 numpy
.venv/bin/python Outils/blender/construire.py            # tout (compter une quinzaine de minutes)
.venv/bin/python Outils/blender/construire.py gbaka      # quelques modèles
python3 Outils/lointains.py                              # versions allégées, affichées au-delà de 24 m
```

- Le modèle va dans `Resources/Modeles`, sa texture dans `Resources/Textures/Modeles`.
- L'avant regarde -z. Les dimensions doivent rester celles de `StreetModels.cs`, dont le serveur se sert pour bloquer le passage.
- Les enseignes sont posées par `Landmarks.cs`. Ponts et viaducs sont dessinés par `LandmarksRoads.cs`, car leur forme dépend du plan.
- `meubles.py` refait les meubles les plus vus (`python Outils/blender/meubles.py [nom ...]`, quelques secondes) : une matière unie par couleur, sans texture, pour que `Dye` les recolore ; boîte de l'ancien modèle conservée (`SIZES`).
- `meubles_suite.py` refait de même les 186 autres meubles du catalogue ; leurs anciennes boîtes sont dans `meubles_tailles.json`. `-v` montre les pièces les plus lourdes.
- `celebrite.py` fait les objets des métiers célèbres, et `repas.py` les assiettes, les plats et la bassine : GitHub les relance à chaque changement.
- `bebe.py` fait le bébé, réveillé et endormi, et son couffin. Le jeu recolore « peau » et « pastel ».
- `ecrans.py` refait les écrans éteints des télés et des ordinateurs (`eteint_*`) : à relancer dès que l'un d'eux change. `cuisine.py` contient les ustensiles, fabriqués par `construire.py`.
- `meubles_luxe.py` et `meubles_boutique.py`, lancés sans nom, écrasent ces modèles : relancer ensuite `meubles.py` et `meubles_suite.py`.

Voitures et deux-roues ont leur propre atelier (voir `Docs/VEHICULES.md`) :

```
.venv/bin/python -B Outils/blender/gamme.py              # toutes les voitures et la liste vehicules.txt
.venv/bin/python -B Outils/blender/gamme.py ravi croise  # quelques-unes
.venv/bin/python -B Outils/blender/deux_roues.py
```

## Le nécessaire des bâtiments d'entreprise

`python kit.py [début de nom ...]` modèle les pièces des hôtels et des commerces des joueurs (façades, balcons, toits, marquises, étals, objets)
et les range dans `Resources/Kit/batiments.bytes`. Sans Blender sous la main, `.github/workflows/blender.yml` le fait à chaque envoi sur une branche `claude/blender-*`.
Une pièce : `@module('nom', largeur, hauteur, profondeur)` puis une fonction qui dessine ; ses matières sont les rôles de `kit.ROLES`, dont les premiers prennent les couleurs du patron.
