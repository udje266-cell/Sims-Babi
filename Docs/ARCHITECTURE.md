# Architecture en ligne

## Qui décide

Le téléphone affiche et demande. Le serveur décide de l'argent, des besoins, des loyers, des achats, des positions et des messages.
Chaque action porte un numéro : renvoyée après une coupure, elle n'est appliquée qu'une fois.

## Temps commun

Une journée de jeu dure une heure réelle, un mois de jeu sept heures. L'heure vient du serveur, sans pause ni accéléré.
Hors ligne, le sommeil, le travail et le loyer continuent : la période manquée est calculée au retour.
Un joueur absent peut s'endetter jusqu'à un plafond, mais n'est jamais expulsé pendant son absence.

## Marche

Un trajet est envoyé une seule fois : « départ de A vers B à telle heure ». Chaque téléphone calcule la position à partir de l'heure commune.
Une coupure brève ne fige donc personne, et le débit reste faible.

## Quartiers

Une instance accueille 30 joueurs ; 6 places de plus sont gardées pour rejoindre un ami.
Après une coupure, la place est gardée 45 secondes. Le téléphone réessaie seul, à intervalles croissants.

## Sécurité entre joueurs

Filtre d'insultes (variantes comprises), liens et numéros de téléphone retirés, cinq messages par dix secondes.
Le blocage vaut dans les deux sens. Un signalement garde les 20 derniers messages reçus, pour un modérateur humain.

## Mesures

Avec `Outils/Robots`, 1 000 joueurs simulés sur la même machine que le serveur : environ 11 % d'un cœur et 290 Mo de mémoire,
0,7 Ko/s par joueur dans les deux sens. Une seule mesure, sur un réseau local parfait : à refaire sur le serveur loué, en 4G.

## Reste à faire avant le public

- Comptes : aujourd'hui, un secret gardé par le téléphone. Téléphone perdu, compte perdu : il faudra le lier à un numéro, Google ou Apple.
- Stockage : des fichiers aujourd'hui, PostgreSQL ensuite. Plusieurs serveurs exigeront aussi un annuaire des quartiers.
- HTTPS (`wss`), limite de créations de comptes par adresse, outil de modération.
- Logement, carte et aménagement : ces écrans existaient en solo (commit `4e6ea63`) et doivent être raccordés au serveur.

## Netcode for GameObjects ou Photon Fusion

En attente du choix. Coût mensuel estimé, au tarif de décembre 2026, hors taxes et hors modération :

| Joueurs connectés en même temps | Netcode | Fusion | Serveur .NET du prototype |
| --- | --- | --- | --- |
| 100 | ≈ 90 € | ≈ 90 € + 8 $ | ≈ 36 € |
| 1 000 | ≈ 520 € | ≈ 520 € + 250 $ | ≈ 36 à 90 € |
| 10 000 | ≈ 3 400 € | ≈ 3 400 € + 5 170 $ | ≈ 140 à 280 € |

Netcode et Fusion supposent deux quartiers Unity de 30 joueurs par cœur : hypothèse à mesurer.
La colonne .NET part de la mesure ci-dessus, avec une large marge ; base de données et sauvegardes en plus.
Prix : photonengine.com/fusion/pricing, costsignal.org/providers/hetzner/pricing.
