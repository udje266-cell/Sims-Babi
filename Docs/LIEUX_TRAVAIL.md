# Lieux de travail et tenues de métier

Demandé par le créateur le 30 décembre 2026 : « faire des Hôpitaux, Commissariat, Mairies etc (lieux de travail) fonctionnel ou les joueurs pourront aller quand c'est l'heure de travailler. Et les tenues aussi des différents métiers ». Fait, testé et validé le 30 décembre 2026.

## Où

| Lieu | Communes | Métiers |
|---|---|---|
| Hôpital | Treichville, Cocody | ambulancier, aide-soignant, infirmier, pharmacien, médecin |
| Commissariat | celles qui en avaient déjà un | policier |
| Mairie | les dix | état civil (nouveau) |
| Tribunal | Plateau | avocat, magistrat, juriste, clerc, gardien |
| Université | Cocody | professeur, chercheur |

- Tout le monde peut entrer, par la porte. Les communes gardent leurs bâtiments d'avant ; seuls les deux hôpitaux et le tribunal sont nouveaux.
- Un même intérieur par sorte de lieu (`StreetPlans.cs` : `Hospital`, `TownHall`, `Court`, `University`). Chaque commune a sa copie : `mairie-abobo`.
- À Treichville, un garbadrome a glissé de quelques mètres pour laisser l'entrée de l'hôpital libre.

## Règles

- Le salaire tombe toujours seul. Y aller en personne ajoute 3 % de la journée par tâche, huit tâches par jour de jeu au plus : 24 %.
- À l'heure du travail, le jeu dit où aller. N'importe quel hôpital ou mairie convient, pas seulement celui de sa commune.
- On prend son poste au point « Prise de poste », seulement pendant ses heures. Le serveur choisit la tâche, jamais deux fois la même de suite. Une pastille montre où la faire.
- Une tâche dure 6 secondes. S'éloigner l'annule.
- Refus : autre métier, hors des heures, poursuivi par la police, trop loin de l'endroit. Sortir ou finir sa journée libère le poste. La prime gagnée reste, même après une coupure.
- Nouveau métier : « État civil », 130 000 F, de 8 h à 16 h, avec le bac et sans casier.
- Règles dans `Core/Workplace.cs`, serveur dans `Serveur/Workplaces.cs`, tests dans `Serveur.Tests/WorkplaceTests.cs`.

## Tenues

Dix-huit tenues, pour femme et homme : policier, gardien, infirmier, médecin, aide-soignant, ambulancier, pharmacien, état civil, avocat, magistrat, bureau, enseignant, caisse, cuisine, atelier, jardin, livreur, coiffure.

- Mises d'office au poste et en service. Ailleurs, le bouton « Mettre ma tenue », rangé dans le menu de la rue depuis le 2 janvier 2027 (il gênait en marchant). Elles ne se vendent pas et ne sont pas dans la création.
- Le visage, le corps et les cheveux du joueur ne changent pas. `Refinement.IsOn` reste faux.
- Dessinées par `Outils/Uma/metiers.py`, à partir des coupes déjà faites pour les habits. Liste : `Resources/Personnage/tenues_metier.txt`.
- Aucun vrai écusson, grade ni logo. Pas de croix rouge, qui est un emblème protégé.

## Ce que disent les sources

- Police nationale : [pantalon bleu marine, chemise bleu ciel à manches longues, cravate assortie](https://news.abidjan.net/articles/478760/police-ivoirienne-adieu-le-kaki) (2013). [Le calot est obligatoire avec la tenue claire](https://www.koaci.com/article/2021/01/22/cote-divoire/societe/cote-divoire-police-nationale-pourquoi-le-port-reglementaire-de-la-tenue-claire-assortie-du-bonnet-de-calot_148283.html) (2021) : le nôtre manque encore.
- Infirmiers : [la blouse blanche se remet à l'école, à l'INFAS](https://www.fratmat.info/article/208679/societe/infas-port-de-blouse-la-29e-promotion-passe-le-flambeau-a-la-30e).
- Magistrats : [la robe et ses attributs](https://loidici.biz/2018/09/01/chapitre-v-costume/). Rien de propre aux avocats ivoiriens n'a été trouvé : robe noire et rabat blanc, comme dans les autres pays de même tradition.
- Hôpital : services inspirés de ceux du [CHU de Treichville](https://news.abidjan.net/articles/638357/le-service-des-urgences-du-chu-de-treichville-ouvert). La disposition est inventée.
- Mairie : [bornes pour les documents à Yopougon](https://www.koaci.com/article/2025/09/02/cote-divoire/societe/cote-divoire-yopougon-mise-en-service-de-la-deuxieme-borne-digitale-interactive-detablissement-de-documents-administratifs-3000-extraits-pourront-etre-etablis-par-jour_189848.html).
- Aucune règle trouvée pour les aides-soignants, les ambulanciers et les enseignants : tenues plausibles.

## Modèles

Aucun lot de mobilier d'hôpital libre de droits et de bonne qualité n'a été trouvé : tout est dessiné dans `Outils/blender/travail.py` (31 meubles et bâtiments, 4 murs). Après un changement : `construire.py`, puis `matieres.py` pour `hopital` et `tribunal`, puis `lointains.py`.

## Reste à faire

- Le calot de la police, une vraie blouse longue pour les médecins (la nôtre s'arrête aux hanches), un tablier long.
- Le maire et son élection, l'avocat qui défend un joueur : étapes 5 et 6 de `Docs/ROLEPLAY.md`.
- Des lieux pour les autres métiers : banque, école, cuisines, ateliers.
- Un joueur soigné ne passe pas encore par la salle de l'hôpital : les secours marchent comme avant.
