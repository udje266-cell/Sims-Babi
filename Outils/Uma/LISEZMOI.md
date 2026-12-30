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

## Corps, vêtements et cheveux
- `formes.py` : la corpulence, le ventre, les muscles et les hanches sont des déplacements continus de la peau, et non des os étirés. Vêtements et cheveux reprennent le déplacement et les attaches de la peau qu'ils couvrent.
- `jupes.py` : la jupe est construite autour des hanches, d'une seule pièce ; le bas des robes reprend le même tour. Une doublure ferme l'intérieur.
- `anim.py` : la pose debout et la marche sont écrites ici. S'asseoir, applaudir et sauter viennent toujours des gestes d'origine.
- `garderobe.py` : `CURSEURS` donne pour chaque curseur la part de sa course qui reste propre. `OS_FIXES`, `VISAGE_FIXE` et `FORMES_FIXES` distinguent la femme et l'homme.
- Refaire une partie seulement : `fabrique.py habits`, `tetes`, `corps`, `visage`, `mailles`, `textures` ou `squelettes`.
- Après un changement de corpulence, remesurer les tables de `Core/BodyMeasures.cs`.
- `enfants.py` puis `enfants_rendu.py` : images de l'enfant et de l'adolescent, avec les mêmes valeurs que `Game/ChildBody.cs`. Changer les deux ensemble.
- `peau_jeune.py` : la peau des enfants et des adolescents (`peau_jeune.png`), tirée de celle des adultes sans les ombres peintes du visage. À relancer si `peau.png` change.
- `soin.py` : essai du style « Stylized Premium » pour les personnages (peau peinte, plis, vrai col). Il écrit dans le dossier donné ; le jeu ne s'en sert que si `Refinement.IsOn` est vrai, ce qui attend l'accord du créateur.

`soin.py` refait aussi, pour l'essai seulement : l'afro, les sourcils et la barbe, le col ouvert de la chemise, trois pantalons qui tombent droit, la chaussure de ville d'une seule pièce et les mains au repos. Il garde le teint, les traits et la corpulence choisis par le joueur. Chaque point liste ses os du plus fort au plus faible : certains niveaux de qualité n'en lisent que deux.

`course.py` écrit un geste « Run » (courir) dans une copie des squelettes, pour essayer les corps en pleine foulée. Le jeu n'a pas encore de course : un joueur pressé marche plus vite.

Niveaux de détail de l'essai : portrait, près (jusqu'à 9 m), loin (jusqu'à 22 m), très loin. Au dernier niveau, sourcils et barbes disparaissent et la coiffure devient une enveloppe d'une centaine de triangles (`soin.py`, fonction `coque`). Une coiffure sans enveloppe garde sa version de loin.

## Garde-robe « Stylized Premium », par lots

`etoffes.py <sortie> [lot]` redessine les vêtements adultes : mêmes coupes et mêmes motifs, avec plis, coutures et ourlets en relief. Lot 1 : hommes, tenues de tous les jours. À lancer après `soin.py`. Un motif se cale sur le maillage du jeu (`Coupe`) et non sur l'original, sinon les rayures ondulent.

`course.py` ajoute le geste « Run » aux deux squelettes. À relancer après `fabrique.py squelettes` et `moto.py`. `ClipPlayer.Move` choisit entre marcher et courir d'après l'allure donnée par le serveur.
