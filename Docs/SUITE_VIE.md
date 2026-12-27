# Vie des personnages : ce qui est fait, ce qui reste

État au 27 décembre 2026, après la réunion avec les commerces, le jeu web, l'hôpital et les maisons de luxe.

## Fait

- Étapes 1 à 3 (caractère, huit voisins, rêve de vie) : compilées et testées. Écrans jamais vus dans le jeu lancé.
- Étape 4 (un quartier qui vit) : compilée et testée, elle aussi. Écrans jamais vus dans le jeu lancé.
- Étape 5 (vivre à plusieurs) : compilée et testée. Écrans jamais vus dans le jeu lancé.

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

Croiser les voisins **dans la rue** : à faire après la réunion, sur les nouveaux quartiers. `Quarter.WhereIs` dit déjà où ils sont ; `StreetCrowd` et `Passers` dessinent les passants.

## À coder ensuite

Accord du créateur donné pour tout ce qui suit. On ne supprime rien de ce qui existe.

1. **Étape 5, vivre à plusieurs** : écrite, voir plus haut.
2. **Étape 6, l'amour.** La règle de protection des mineurs est validée, à coder avant le premier rendez-vous :
   - date de naissance demandée une fois à la création du compte, sans dire pourquoi ; le serveur garde seulement « adulte » ou « pas adulte » ;
   - moins de 18 ans, ou pas de réponse : l'amour n'apparaît nulle part ;
   - adulte avec un habitant du jeu : permis, sans autre contrôle ;
   - entre deux joueurs : **bloqué par le serveur** tant qu'un service spécialisé (selfie ou pièce d'identité) n'a pas vérifié l'âge des deux. Une date de naissance ne suffit pas. Le contrôle n'est demandé qu'à ceux qui veulent un couple avec un joueur. En attendant : meilleurs amis, et habiter ensemble ;
   - jamais avec un enfant ou un adolescent du jeu ; un ami mineur en visite ne voit aucun geste tendre ;
   - contenu tout public : se tenir la main, un câlin, un bisou sur la joue.
   Le joueur choisit librement son partenaire, femme ou homme. Chacun dit oui, et peut rompre ou bloquer à tout moment.
3. **Étape 7, les enfants.** Naissance ou adoption, puis enfant et adolescent. L'école, les devoirs, et des traits qui dépendent de la façon dont on s'en occupe. Un petit cousin peut aussi venir vivre chez soi, sans être en couple. L'enfant grandit seulement quand le joueur est connecté.
4. **Pas de soif.** Le créateur l'a retirée le 27 décembre 2026 : boire va avec la faim. Mourir de faim est fait (`Core/Hospital.cs`).
5. **Réunir** la branche des quartiers, seule restée à part.

L'étape 8 (vieillir et transmettre) est mise de côté : personne ne vieillit.
