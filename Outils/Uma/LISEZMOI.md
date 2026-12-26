# Personnages d'UMA

Ces scripts lisent les modèles d'[UMA](https://github.com/umasteeringgroup/UMA) (licence MIT, voir `LICENCE-UMA.txt`) sans ouvrir Unity, et en font les morceaux légers que le jeu assemble.

```
git clone --depth 1 https://github.com/umasteeringgroup/UMA
export UMA=$PWD/UMA
export UMA_TRAVAIL=/tmp/uma/            # dossier de travail
python3 textures.py                     # une fois
python3 fabrique.py mailles             # corps, cheveux et vêtements : Resources/Personnage/*.bytes
python3 fabrique.py textures            # tissus, peau, yeux : Resources/Textures/Personnage
python3 fabrique.py squelettes          # squelettes et gestes : Resources/Modeles/personnage_*.glb
```

- `garderobe.py` : tout ce que le joueur peut choisir. Ajouter une ligne, relancer `fabrique.py`, et le jeu la propose.
- `tissus.py` et `tresses.py` : les tissus sans logo, le pagne, les tresses, nattes, locks et afros, qu'UMA n'a pas.
- `reglages()` dans `fabrique.py` : les curseurs du visage et du corps. Le dernier, la corpulence, se règle par le poids.
- Le poids en kilos vient du volume du corps (`Core/BodyMeasures.cs`). Si la corpulence ou un curseur du corps change, remesurer ces chiffres.
- Les gestes (marcher, s'asseoir, applaudir…) viennent des anciens personnages du jeu.
- Les vêtements d'UMA portent le logo d'une vraie marque : `garde.py` l'efface. À vérifier pour chaque vêtement ajouté.
- Les animations « Challenger » d'UMA ne sont pas sous licence MIT : ne pas les reprendre.
