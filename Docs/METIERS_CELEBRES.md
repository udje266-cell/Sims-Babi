# Les métiers qui rendent célèbre

Plan validé par le créateur le 2 janvier 2027. Les quatre étapes sont faites : notoriété, écrivain, peintre et UriStar ; musique ; cinéma ; humoriste, influenceur et sept autres métiers de scène.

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

## Musique, cinéma, humour, vidéos
- `ArtKind` (`Core/Arts.cs`) décrit les sept arts : livre, toile, chanson, instru, film, sketch, vidéo. Mêmes étapes pour tous : on crée, on peaufine, on sort.
- Instru (`Core/Groove.cs`) : quatre pistes de huit temps, posées au doigt et jouées par `Game/GroovePlayer.cs`, sans aucun fichier son. Recopier le modèle du genre est correct ; y mettre sa touche fait mieux. Elle sert à sa propre chanson, ou se vend à un autre joueur, qui laisse 10 % de la sienne au beatmaker.
- Chanson : chez soi avec le petit studio, ou en séance au studio. Film : scénario à l'ordinateur, tournage payé sur le plateau (quatre amis au plus, 5 % des entrées chacun), montage, puis salle. Sketch : il s'use après trois soirs. Vidéo : anneau lumineux ; une marque paie à partir d'une étoile.

## Prestations (`Core/Shows.cs`, `Core/ShowMoments.cs`, `Serveur/Stages.cs`)
- Concert, humour, tournage, rôle au cinéma, football, télé, mode, danse, cuisine, jeux vidéo, photo : trois paliers, ouverts par le niveau et les étoiles.
- Cinq moments, trois réponses, trente vraies secondes chacun. Le score compte pour 60 %, le niveau pour 40 %.
- Une salle se paie d'avance et se remplit avec le nom de l'artiste. Chaque prestation a son repos en jours de jeu : pas de million facile (`ShowTests`).
- On joue dans un vrai lieu (`WorkPlans` : scène, stade, maison de disques, plateau, cinéma) ; les autres viennent regarder depuis UriStar, onglet Scène.

## Stars du jeu et UriStar
- Douze stars inventées (`Core/Online/StarCast.cs`), calculées d'après l'heure commune : rien à sauvegarder.
- `Serveur/Stars.cs` déduit les joueurs connus des comptes. Un joueur bloqué n'apparaît jamais chez celui qui l'a bloqué, ni l'inverse.
- Écrans : `Game/StarScreen.cs` (téléphone couché), `Game/ArtScreen.cs` (livres, toiles), `Game/MailboxMenu.cs`.
- Chevalet et boîte aux lettres : `Outils/blender/celebrite.py`, construits par `.github/workflows/blender.yml`.

## Repères réels
Éditeurs d'Abidjan : manuscrit en deux exemplaires papier, comité de lecture, réponse lente (Abidjan.net, 2009 et 2012). Peintres : valeur du point fois le format (amylee.fr). Un peintre ivoirien a débuté refusé par des galeries avant de vendre dans le monde entier (Fratmat).
