# Vie des personnages : ce qui est fait, ce qui reste

État au 27 décembre 2026, après la réunion avec les commerces, le jeu web, l'hôpital et les maisons de luxe.

## Fait

- Étapes 1 à 3 (caractère, huit voisins, rêve de vie) : compilées et testées. Écrans jamais vus dans le jeu lancé.
- Étape 4 (un quartier qui vit) : compilée et testée, elle aussi. Écrans jamais vus dans le jeu lancé.
- Étape 5 (vivre à plusieurs) : compilée et testée. Écrans jamais vus dans le jeu lancé.
- Étape 6 (l'amour) : compilée et testée. Écrans et gestes jamais vus dans le jeu lancé.

## Étape 6 : ce qui est écrit

- `Serveur/Loves.cs` : la date de naissance (`TellBirth`), qui a le droit de jouer l'amour et de le voir. Le compte ne garde que `IsAdult` et `HasToldBirth`.
- `Core/Love.cs` : aveu, rendez-vous, couple, gestes, vie commune, fiançailles, mariage, disputes, rupture. Fermé tant que le serveur n'appelle pas `Love.Open`. Ce droit n'est pas dans la partie enregistrée.
- `LifeEvents` : huit scènes de rendez-vous, la dispute (`coeur_orage`) et le mariage (`coeur_mairie`). Dix émotions, trois souhaits nés d'un événement, quatre sortes de nouvelles dans le journal.
- `Game/BirthScreen.cs` : la question, posée juste après la création, ou à la prochaine connexion d'un ancien compte. La fiche du voisin a une case « Tous les deux » ; ses contacts, « Un rendez-vous ».
- `Protocol.Version` = 29. Actions `TellBirth`, `LoveAct`, `AskOnDate`, `BreakUp` ; paquets `AskBirth`, `Love`, `Tender`.
- Tests : `Assets/SimsBabi/Tests/LoveTests.cs` et `Serveur.Tests/LoveTests.cs`.

Protection des mineurs :

- un joueur qui n'est pas adulte, ou n'a pas répondu, ne reçoit ni paquet ni message sur l'amour, pas même un refus ;
- entre deux joueurs, `MayCourt` répond toujours non. Aucun réglage ni commande ne l'ouvre ;
- un geste tendre part au joueur et à ses visiteurs adultes. Les autres voient deux personnes qui discutent. Rien ne se joue dans la rue ;
- la famille, un voisin marié ou promis, et toute personne qui n'est pas dite adulte sont écartés à chaque étape.

Choix proposés, que le créateur peut changer :

- « Ne pas répondre » est définitif, comme une réponse ; une date impossible fait reposer la question ;
- aveu à un ami proche (85 d'amitié) ; en couple à partir de 45 de cœur et d'un rendez-vous ; vivre ensemble à 60 ; fiançailles à 80, après 7 jours de jeu ;
- rendez-vous : maquis 3 000 F, plage 10 000 F, marché 2 000 F, cinéma 6 000 F ; entre 10 h et 21 h, une demande par jour et par personne ;
- chaque mot ou geste, une fois par jour. Un refus ne coûte rien, et on peut redemander le lendemain ;
- mariage un samedi, trois jours après la demande au moins ; gratuit, ou 50 000 F pour une fête dans la cour. Sans réponse, il est reporté d'une semaine ;
- dispute : 5 chances sur 100 par jour, davantage après quatre jours sans attention ou avec de la vaisselle sale. Elle s'oublie seule en trois jours ;
- sous 12 de cœur, l'autre s'en va. Une absence du jeu ne compte jamais ;
- après une rupture : 25 points d'amitié en moins, deux jours de jeu de peine, cinq jours avant de pouvoir recommencer. Celui qui habitait là part en deux jours.

Reste de l'étape 6 : voir les écrans et les trois gestes dans le jeu, sur téléphone ; un vrai contrôle d'âge avant tout couple entre joueurs ; un joueur qui atteint 18 ans après sa réponse reste « pas adulte ». Les mariages entre voisins (étape 4) restent visibles de tous.

Pour l'étape 7 : `Love.Partner`, `Love.Stage` et `Household.Has` disent si le couple existe et vit ensemble. Un enfant devra avoir `IsAdult` à faux : `Love.CanLove` l'écarte déjà. `World.CloseEvent` ferme un événement devenu sans objet.

## Étape 5 : ce qui est écrit

- `Core/Household.cs` : trois habitants du jeu au plus, un lit chacun. Installation, départ, part des charges, vaisselle, corvée, demande spontanée (événement `installation`).
- `Neighbour.Family` : Serge, Mariam, Rosalie et Bernard, quatre parents adultes, à part des huit voisins. `Trade.Pay` donne les salaires.
- `Serveur/Colocations.cs` : actions sur les habitants, et colocation entre deux joueurs amis (`Flat`, dans le compte de celui qui reçoit).
- `Game/HouseholdPanel.cs` : « Ma maisonnée », ouverte chez soi par Amis puis Porte, ou en touchant un habitant.
- `Protocol.Version` = 28. Le ménage voyage dans `Life`, la colocation dans `ServerMessage.Flat`.
- Tests : `HouseholdTests.cs` et `ColocationTests.cs`. `Core/Visibility.cs` ouvre aux tests de règles les membres internes.

Choix proposés, que le créateur peut changer :

- part d'un habitant : charges divisées par le nombre de personnes, un quart de son salaire au plus, arrondie à 500 F ; chacun ajoute 2 000 F d'eau et de courant ;
- un retard de paiement 4 fois sur 100 (12 pour un paresseux ou un négligé), jamais hors connexion ; deux de suite, et il s'en va ;
- deux jours de jeu pour partir quand on le lui demande, et on peut le retenir ;
- une demande spontanée tous les cinq jours au plus ; un refus à une invitation vaut jusqu'au lendemain ;
- douze assiettes sales au plus, la gêne commence à quatre ;
- entre joueurs : un seul colocataire, qui garde son propre logement. Sa part est montrée avant l'accord, ne monte jamais, et se paie avec La Vague tous les sept jours de jeu, quand il joue. Deux mois impayés de suite arrêtent la colocation ;
- le colocataire entre même porte fermée, mais seulement quand le propriétaire est là, comme pour une visite.

Reste de l'étape 5 : voir les écrans dans le jeu ; un petit cousin mineur (étape 7, il n'existe ni taille ni règles d'enfant) ; plus de deux joueurs, ou un colocataire sans logement à lui ; entrer quand le propriétaire est hors ligne ; proposer d'habiter ensemble depuis le téléphone.

Pour l'étape 6 : `Household.MoveIn` et `Housemate.Spirit` pour vivre en couple, `Household.TitleOf` pour le lien, `Neighbour.Kin` pour écarter la famille de tout ce qui touche à l'amour.

## Étape 4 : ce qui est écrit

- `Core/Trade.cs` : quinze métiers de voisin (heures, lieu, répliques). Les huit premiers sont ceux des huit voisins, dans le même ordre.
- `Core/Quarter.cs` : où est chacun à cette heure (`WhereIs`), une décision par voisin et par jour (`NewDay`), disputes, réconciliations, changements de métier, fiançailles, mariages, journal de douze nouvelles.
- `LifeEvents` : deux événements ouverts par le quartier, `noces` et `brouille`. `{a}`, `{b}` et `{cause}` sont remplis par `Quarter.Fill`.
- `Game/PhoneQuarter.cs` : l'application « Quartier » du téléphone. Les contacts disent où se trouve chaque voisin.
- `Protocol.Version` = 27. Le quartier voyage dans le paquet `Neighbours`.
- Tests : huit dans `CoreTests` (section « Le quartier »), un dans `ServerTests` (`Quarter_ReachesThePhone_AndItsNewsAreRead`). L'aide `Knowing` commence maintenant un dimanche, parce qu'un voisin au travail refuse une invitation.

Choix faits, que le créateur peut changer :

- une nouvelle par jour de jeu au plus, trois pendant une absence, puis le quartier attend ;
- deux couples de voisins au plus : les autres restent libres pour le joueur ;
- un mariage où l'on est invité attend le joueur ; il a lieu un samedi ;
- l'ancien événement « Invitation à un mariage » (l'ami d'enfance) reste ;
- on croise un voisin au plus une fois par jour, en faisant le marché ou au maquis.

## Reste de l'étape 4

Croiser les voisins **dans la rue** : écrit et testé, pas encore vu à l'écran. Dans la commune du joueur, ils se tiennent devant les étals quand ils sont au marché, devant un maquis le soir, et se promènent quand ils sont libres (`Strolls`). On s'approche, on touche leur prénom, et on leur parle : blague, nouvelles, compliment, cadeau ou excuses, une fois par jour chacun, comme à la maison.

## À coder ensuite

Accord du créateur donné pour tout ce qui suit. On ne supprime rien de ce qui existe.

1. **Étape 5, vivre à plusieurs** : écrite, voir plus haut.
2. **Étape 6, l'amour** : écrite, voir plus haut. Entre deux joueurs, tout reste bloqué tant qu'un service spécialisé (selfie ou pièce d'identité) n'a pas vérifié l'âge des deux : une date de naissance ne suffit pas. En attendant : meilleurs amis, et habiter ensemble.
3. **Étape 7, les enfants.** Naissance ou adoption, puis enfant et adolescent. L'école, les devoirs, et des traits qui dépendent de la façon dont on s'en occupe. Un petit cousin peut aussi venir vivre chez soi, sans être en couple. L'enfant grandit seulement quand le joueur est connecté.
4. **Pas de soif.** Le créateur l'a retirée le 27 décembre 2026 : boire va avec la faim. Mourir de faim est fait (`Core/Hospital.cs`).
5. **Réunir** la branche des quartiers, seule restée à part.

L'étape 8 (vieillir et transmettre) est mise de côté : personne ne vieillit.
