# Personnages d'UMA

Ces scripts lisent les modèles d'[UMA](https://github.com/umasteeringgroup/UMA) (licence MIT, voir `LICENCE-UMA.txt`) sans ouvrir Unity, et en font des `.glb` légers pour le jeu.

```
git clone --depth 1 https://github.com/umasteeringgroup/UMA
export UMA=$PWD/UMA
python3 textures.py                     # une fois
python3 export.py 0 femme.glb 2         # personnage, fichier, niveau de détail (0 = le plus fin)
```

- `essai/` : deux personnages d'essai. Rien dans le jeu ne les charge encore.
- Les gestes (marcher, s'asseoir, applaudir…) viennent des personnages actuels du jeu.
- Les vêtements d'UMA portent le logo d'une vraie marque : `garde.py` l'efface. À vérifier pour chaque vêtement ajouté.
- Les animations « Challenger » d'UMA ne sont pas sous licence MIT : ne pas les reprendre.
