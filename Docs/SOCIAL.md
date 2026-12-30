# Système social central

Plan validé par le créateur le 30 décembre 2026. Les étapes 1 à 3 sont validées, la 4 attend un avis ; les suivantes ne sont pas commencées.

## Ce qui existe

- **Comptes** : `Serveur/Account.cs`. Un numéro interne, un nom, une apparence, les amis, les demandes reçues, les joueurs bloqués, les messages. Récupération avec Google.
- **Sauvegarde** : `IStore`, avec `FileStore` (un fichier par compte, tous en mémoire). Prévu pour être remplacé par PostgreSQL.
- **Réseau** : un seul serveur tient toutes les rues. L'état « en ligne » vaut donc déjà pour toute la ville.
- **Amis** (`GameServer.cs`) : demander, accepter, retirer, bloquer, débloquer, rejoindre, signaler. 200 amis au plus.
- **Messages et appels** (`Phones.cs`) : entre amis, gardés pour un ami hors ligne, 40 par conversation.
- **Interface** : `SocialScreen`, `DoorPanel`, `PhoneScreen`, avatars avec `FacePicture`.
- **Sécurité** : filtre de messages, cinq messages par dix secondes, signalement avec les 20 derniers messages, réponse identique quand on est bloqué.

## Ce qui manque

Fiche d'un joueur éloigné, statut « absent », demandes envoyées, réglages de confidentialité, notifications gardées, rendez-vous et invitations, limite sur les demandes d'amitié.

## Architecture

- **`Serveur/PlayerDirectory.cs`, l'annuaire.** Une fiche légère par compte : numéro, code public, nom simplifié, et bientôt présence. Construit au démarrage depuis `IStore`, tenu à jour à chaque création ou changement. Il ne connaît ni rue ni exemplaire : la présence lui est annoncée. Le jour où la ville demande plusieurs serveurs, on le sort derrière la même interface `IPlayerDirectory`, avec PostgreSQL.
- **Code public** : `BABI-` et six signes sans lettres ambiguës, tiré au hasard et unique. Le numéro interne ne sert jamais à la recherche.
- **Nom** : on cherche par début de prénom ou de nom, sans accents ni majuscules. Les noms peuvent être portés par plusieurs joueurs ; le code les distingue.
- **Réponses** : 20 résultats au plus, à partir de trois lettres. Le téléphone reçoit nom, code, apparence et état permis, rien d'autre.
- **`Serveur/Social.cs`** reprend les actions d'amitié de `GameServer.cs` sans en changer les règles, et ajoute les nouvelles.
- **Protocole** : nouvelles actions et nouveaux paquets ajoutés à la fin ; `Protocol.Version` augmente une fois par étape.
- **Anciens comptes** : ils reçoivent leur code et les réglages par défaut à la lecture. Rien n'est effacé.

## Confidentialité

| Réglage | Choix | Au départ |
|---|---|---|
| Où je suis | Amis, personne | Amis ; personne si le joueur n'a pas dit être adulte |
| Mon état en ligne | Tout le monde, amis, personne | Amis |
| Me trouver par mon nom | Oui, non | Oui ; non si le joueur n'a pas dit être adulte |
| Demandes d'amitié | Tout le monde, ceux que j'ai croisés, personne | Tout le monde |

- La position se limite à la commune ou au quartier, jamais au logement ni à l'endroit exact. Un inconnu ne la voit jamais.
- Un joueur bloqué ne trouve plus celui qui l'a bloqué, ni par nom ni par code, comme si le compte n'existait pas.
- Le jeu ne montre jamais qu'un joueur est mineur, ni l'adresse, le compte Google ou la date de création.
- Rejoindre un ami demande qu'il partage sa position.
- Limites proposées : 10 recherches par minute, 20 demandes d'amitié par jour, une seule demande au même joueur par semaine après un refus.

## Étapes

Chacune se termine par ses tests, refus compris, et des captures.

1. **Annuaire et recherche** (faite, protocole 36) : code public, recherche par nom et par code, limites, blocages. Voir plus bas.
2. **Fiches et confidentialité** (faite, protocole 37 ; voir plus bas) : profil, avatar, états en ligne, absent, hors ligne, réglages.
3. **Demandes d'amitié** (faite, protocole 38 ; voir plus bas) : reçues et envoyées, annuler, refuser, limites, notifications gardées pour un joueur absent.
4. **Écran social** (fait, protocole 39, à valider ; voir plus bas) : barre de recherche, résultats, fiches, amis, demandes. Les messages restent dans le téléphone, à la demande du créateur. `DoorPanel`, l'ancien `FriendsPanel`, garde la porte et le compte.
5. **Activités** : inviter, donner rendez-vous dans un lieu de la ville, rejoindre.
6. **Montée en charge** : essai avec 100 000 comptes fictifs, puis PostgreSQL quand l'hébergement sera choisi.

Notifications sur un téléphone fermé : elles demandent un service extérieur, à décider plus tard.

## Étape 1, en détail

- Dans le menu Amis : une barre de recherche, son propre code, et « Me trouver par mon nom », oui ou non.
- Chaque mot demandé doit commencer un mot du nom. Trois lettres au moins, vingt réponses, par ordre alphabétique.
- Le code se tape avec ou sans « BABI », en majuscules ou non. Il marche même si l'on a refusé la recherche par nom.
- Tant que le joueur n'a pas choisi, seul celui qui a dit être adulte est trouvable par son nom.
- Un nom inconnu, un joueur qui ne veut pas être trouvé et un blocage donnent la même réponse.
- 10 recherches par minute et 20 demandes d'amitié par jour, comptées par compte : se reconnecter n'y change rien.
- Un ancien compte reçoit son code au démarrage du serveur, enregistré tout de suite.
- Tests : `Serveur.Tests/SocialTests.cs`. Avec 100 000 fiches, une recherche prend bien moins d'une milliseconde.

## Étape 2, en détail

- Toucher un résultat ou un ami ouvre sa fiche. Un inconnu voit le visage, le nom et le code, plus l'état si le joueur l'ouvre à tous. Un ami voit aussi le lieu, le caractère et le métier ; un métier illégal n'y figure jamais.
- Le lieu est la commune ou le quartier, « à la maison » ou « en visite ». Jamais l'adresse, ni le magasin.
- « Absent » : cinq minutes sans rien toucher, ou connexion coupée depuis moins de 45 secondes.
- État caché : les amis voient « hors ligne » et ne peuvent ni rejoindre ni rendre visite, sauf celui qui habite avec soi.
- Lieu caché : pas de « Rejoindre ». La porte de la maison garde son propre réglage, dans l'onglet « Porte ».
- Un ami en prison reste affiché « En prison », même sans partage du lieu : il faut pouvoir lui apporter un repas.
- Demandes « Croisés » : les 200 derniers joueurs vus dans la même rue ou le même magasin (`Account.Met`).
- 40 fiches par minute au plus. Une fiche bloquée répond comme un compte inexistant.
- Limite connue : dans la même rue, on voit toujours le joueur, sa maison et ses commerces.
- Visages : `FaceShelf.cs`, une photo toutes les quatre images, gardées tant que le panneau est ouvert.

## Étape 3, en détail

- Onglet « Demandes » du menu Amis : reçues, acceptées par d'autres, envoyées. Une pastille rouge compte celles qui attendent. Code dans `Serveur/FriendRequests.cs`.
- Annuler demande un deuxième appui et retire la demande chez l'autre.
- Une demande par semaine au même joueur, même après l'avoir annulée. Sans réponse au bout de sept jours, on peut relancer.
- Refus silencieux : chez celui qui a demandé, rien ne change. S'il relance moins de sept jours après le refus, la demande n'est pas transmise et il ne l'apprend pas. Un blocage se passe de la même façon.
- Liste d'amis pleine : la demande reste en attente au lieu d'être perdue.
- Nouvelles gardées (`Account.News`) : une seule phrase à la connexion, « Pendant ton absence », puis l'onglet. Elles s'effacent après 14 jours ; 40 au plus. Les demandes reçues, elles, restent jusqu'à la réponse.
- Tout marche sans téléphone du jeu, depuis la maison comme dans la rue.
- Anciennes demandes : elles apparaissent aussi chez celui qui les avait envoyées.

## Étape 4, en détail

- `SocialScreen.cs` (cadre et listes) et `SocialSide.cs` (fiche, joueurs bloqués), dans le style Clair, dans la rue comme à la maison. Bouton « Social » dans la rue, portrait à la maison.
- Rubriques : Amis, Demandes, Trouver, Confidentialité, et « Ma porte » à la maison. Une demande en attente ouvre directement sa rubrique.
- « Écrire » ferme l'écran et sort le téléphone sur la conversation (`PhoneScreen.Write`). Sans téléphone, le jeu indique l'agence ; sans puce, l'accueil du téléphone ; ami sans puce, son contact.
- Retirer et bloquer demandent un deuxième appui.
- `SeeFriends` donne le visage et le lieu de chaque ami. L'écran le demande à l'ouverture, quand la liste change, puis toutes les 15 secondes : rien ne part quand il est fermé.
- Seuls les visages visibles sont photographiés. `RoundPhoto` les découpe en rond sans masque.
- Un paquet de plus de 16 Ko coupait la connexion : le téléphone agrandit maintenant sa place. Test avec 200 amis sur un vrai réseau.
- Sur tablette (largeur sous 1500), rubriques en icônes ; annuler ou relancer une demande se fait depuis la fiche.

## Décidé avec le plan

- Messages privés : comme aujourd'hui, ils demandent un téléphone du jeu et une puce, mais inviter, donner rendez-vous et répondre à une demande marchent sans téléphone.
- Noms : le nom du personnage sert de pseudonyme, sans être unique.
- Rejoindre un ami reste immédiat et gratuit, même de loin, s'il partage sa position.
