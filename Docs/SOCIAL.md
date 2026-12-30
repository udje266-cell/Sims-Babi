# Système social central

Plan écrit le 30 décembre 2026, en attente de l'accord du créateur. Rien n'est encore codé.

## Ce qui existe

- **Comptes** : `Serveur/Account.cs`. Un numéro interne, un nom, une apparence, les amis, les demandes reçues, les joueurs bloqués, les messages. Récupération avec Google.
- **Sauvegarde** : `IStore`, avec `FileStore` (un fichier par compte, tous en mémoire). Prévu pour être remplacé par PostgreSQL.
- **Réseau** : un seul serveur tient toutes les rues. L'état « en ligne » vaut donc déjà pour toute la ville.
- **Amis** (`GameServer.cs`) : demander, accepter, retirer, bloquer, débloquer, rejoindre, signaler. 200 amis au plus.
- **Messages et appels** (`Phones.cs`) : entre amis, gardés pour un ami hors ligne, 40 par conversation.
- **Interface** : `FriendsPanel`, `PhoneScreen`, avatars avec `FacePicture`.
- **Sécurité** : filtre de messages, cinq messages par dix secondes, signalement avec les 20 derniers messages, réponse identique quand on est bloqué.

## Ce qui manque

Recherche, code public, fiche d'un joueur éloigné, statut « absent », demandes envoyées, réglages de confidentialité, notifications gardées, rendez-vous et invitations, limite sur les demandes d'amitié.

## Architecture

- **`Serveur/Directory.cs`, l'annuaire.** Une fiche légère par compte : numéro, code public, nom simplifié, présence. Construit au démarrage depuis `IStore`, tenu à jour à chaque création ou changement. Il ne connaît ni rue ni exemplaire : la présence lui est annoncée. Le jour où la ville demande plusieurs serveurs, on le sort derrière la même interface `IDirectory`, avec PostgreSQL.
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

1. **Annuaire et recherche** : code public, recherche par nom et par code, limites, blocages.
2. **Fiches et confidentialité** : profil, avatar, états en ligne, absent, hors ligne, réglages.
3. **Demandes d'amitié** : reçues et envoyées, annuler, refuser, limites, notifications gardées pour un joueur absent.
4. **Écran social** : barre de recherche, résultats, fiches, amis, demandes, messages au même endroit. `FriendsPanel` garde la porte et le compte.
5. **Activités** : inviter, donner rendez-vous dans un lieu de la ville, rejoindre.
6. **Montée en charge** : essai avec 100 000 comptes fictifs, puis PostgreSQL quand l'hébergement sera choisi.

Notifications sur un téléphone fermé : elles demandent un service extérieur, à décider plus tard.

## À décider

- Messages privés : comme aujourd'hui, ils demandent un téléphone du jeu et une puce. Proposé : on garde la règle, mais inviter, donner rendez-vous et répondre à une demande marchent sans téléphone.
- Noms : proposé, le nom du personnage sert de pseudonyme, sans être unique.
- Rejoindre un ami : aujourd'hui, c'est immédiat et gratuit, même de loin. Proposé : on garde.
