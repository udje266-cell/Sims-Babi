# Les métiers qui rendent célèbre

Plan validé par le créateur le 2 janvier 2027. Étape 1 : notoriété, écrivain, peintre, UriStar. Ensuite, chacune après son accord : musique, cinéma, puis humoriste et influenceur.

## Règles qui ne changent pas
- L'artiste choisit le nom et la description de son œuvre, rien d'autre à rédiger. Le personnage fait le reste, quelques minutes réelles, avec son animation.
- Rester proche de la réalité sans être pénible. Aucun vrai artiste, titre, éditeur ni lieu : tout est inventé.
- Ville des moins de 18 ans : mêmes métiers, titres choisis dans une liste, pas de description, pas de scandale.

## Notoriété (`Core/Fame.cs`)
- De 0 à 100 points, 0 à 5 étoiles à 5, 18, 38, 62 et 88 points : Inconnu, Connu du quartier, Connu de la commune, Vedette d'Abidjan, Star nationale, Star d'Afrique.
- L'image va de -100 à 100. Une arrestation coûte un point et 20 d'image, dès la première étoile.
- Après deux semaines de jeu sans rien sortir, un quart de point par jour. Qui a eu quatre étoiles garde toujours au moins deux étoiles.
- Dans la rue, les passants reconnaissent le joueur (`Game/FanBubble.cs`).

## Œuvres (`Core/Arts.cs`)
- Qualité : moitié le niveau, 30 % le matériel, 10 % l'humeur, 10 % la chance ; relire ou retoucher ajoute 12 points.
- Accueil d'une œuvre moyenne : bide 20 %, discret 35 %, bon accueil 30 %, succès 12 %, phénomène 3 %. Décidé à la sortie, secret jusqu'au cinquième jour.
- Livre : ordinateur, puis mail (réponse en un à deux jours de jeu) ou imprimante et boîte aux lettres devant chez soi (deux à trois jours, un peu mieux lu). Trois éditeurs inventés, ou se publier seul. Un livre à la fois chez les lecteurs, dix jours de vente, droits de 10 à 12 %.
- Toile : chevalet. Son prix vient des points du format et de la cote du peintre, comme en vrai. Au bord de la route, trois à la fois ; à la galerie, vernissage dès trois toiles acceptées, prix doublé, moitié pour la galerie.

## Stars du jeu et UriStar
- Douze stars inventées (`Core/Online/StarCast.cs`), calculées d'après l'heure commune : rien à sauvegarder.
- `Serveur/Stars.cs` déduit les joueurs connus des comptes. Un joueur bloqué n'apparaît jamais chez celui qui l'a bloqué, ni l'inverse.
- Écrans : `Game/StarScreen.cs` (téléphone couché), `Game/ArtScreen.cs` (livres, toiles), `Game/MailboxMenu.cs`.
- Chevalet et boîte aux lettres : `Outils/blender/celebrite.py`, construits par `.github/workflows/blender.yml`.

## Repères réels
Éditeurs d'Abidjan : manuscrit en deux exemplaires papier, comité de lecture, réponse lente (Abidjan.net, 2009 et 2012). Peintres : valeur du point fois le format (amylee.fr). Un peintre ivoirien a débuté refusé par des galeries avant de vendre dans le monde entier (Fratmat).
