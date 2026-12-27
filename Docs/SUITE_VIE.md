# Vie des personnages : ce qui est fait, ce qui reste

État au 27 décembre 2026, branche `claude/quartier-vivant`, partie de `claude/caractere-emotions` (4e9ecfe).

## Fait

- Étapes 1 à 3 (caractère, huit voisins, rêve de vie) : compilées et testées, 128 tests du jeu et 141 du serveur. Écrans jamais vus dans le jeu lancé.
- Étape 4 (un quartier qui vit) : **écrite, pas encore compilée**. Règles essayées une par une dans un interpréteur maison, sans .NET ni Unity.

## Étape 4 : ce qui est écrit

- `Core/Trade.cs` : quinze métiers de voisin (heures, lieu, répliques). Les huit premiers sont ceux des huit voisins, dans le même ordre.
- `Core/Quarter.cs` : où est chacun à cette heure (`WhereIs`), une décision par voisin et par jour (`NewDay`), disputes, réconciliations, changements de métier, fiançailles, mariages, journal de douze nouvelles.
- `LifeEvents` : deux événements ouverts par le quartier, `noces` et `brouille`. `{a}`, `{b}` et `{cause}` sont remplis par `Quarter.Fill`.
- `Game/PhoneQuarter.cs` : l'application « Quartier » du téléphone. Les contacts disent où se trouve chaque voisin.
- `Protocol.Version` = 25, à remonter au-dessus des autres branches au moment de réunir. Le quartier voyage dans le paquet `Neighbours`.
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

1. **Étape 5, vivre à plusieurs.** Un cousin, un parent ou un voisin ami s'installe chez soi. Il a ses besoins et son humeur, participe au loyer, ou laisse traîner sa vaisselle. Point de départ : `World.sims` accepte déjà plusieurs personnes (`Visits.cs`), mais `SimAgent` ne connaît que l'habitant, le voisin de passage (`IsGuest`) et l'ami en visite (`IsVisitor`). Deux joueurs amis peuvent aussi habiter ensemble.
2. **Étape 6, l'amour.** La règle de protection des mineurs est validée, à coder avant le premier rendez-vous :
   - date de naissance demandée une fois à la création du compte, sans dire pourquoi ; le serveur garde seulement « adulte » ou « pas adulte » ;
   - moins de 18 ans, ou pas de réponse : l'amour n'apparaît nulle part ;
   - adulte avec un habitant du jeu : permis, sans autre contrôle ;
   - entre deux joueurs : **bloqué par le serveur** tant qu'un service spécialisé (selfie ou pièce d'identité) n'a pas vérifié l'âge des deux. Une date de naissance ne suffit pas. Le contrôle n'est demandé qu'à ceux qui veulent un couple avec un joueur. En attendant : meilleurs amis, et habiter ensemble ;
   - jamais avec un enfant ou un adolescent du jeu ; un ami mineur en visite ne voit aucun geste tendre ;
   - contenu tout public : se tenir la main, un câlin, un bisou sur la joue.
   Le joueur choisit librement son partenaire, femme ou homme. Chacun dit oui, et peut rompre ou bloquer à tout moment.
3. **Étape 7, les enfants.** Naissance ou adoption, puis enfant et adolescent. L'école, les devoirs, et des traits qui dépendent de la façon dont on s'en occupe. Un petit cousin peut aussi venir vivre chez soi, sans être en couple. L'enfant grandit seulement quand le joueur est connecté.
4. **Mourir de faim ou de soif.** La soif n'existe pas encore : c'est un septième besoin (`Needs.Count`, `NeedType`, paquets, sauvegarde, carte du joueur). La faim existe, mais ne tue pas. De longs avertissements d'abord, et jamais de mort hors connexion. Ensuite le même personnage se réveille à l'hôpital, avec une facture à payer. Attention à `AutonomyPlanner.EatOutside`, qui nourrit déjà le personnage quand il a très faim.
5. **Réunir** toutes les branches, une fois ces étapes finies.

L'étape 8 (vieillir et transmettre) est mise de côté : personne ne vieillit.
