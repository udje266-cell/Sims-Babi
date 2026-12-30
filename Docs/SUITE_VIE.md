# Vie des personnages : ce qui est fait, ce qui reste

État au 27 décembre 2026, après la réunion avec les commerces, le jeu web, l'hôpital et les maisons de luxe.

## Fait

- Étapes 1 à 3 (caractère, huit voisins, rêve de vie) : compilées et testées. Écrans jamais vus dans le jeu lancé.
- Étape 4 (un quartier qui vit) : compilée et testée, elle aussi. Écrans jamais vus dans le jeu lancé.
- Étape 5 (vivre à plusieurs) : compilée et testée. Écrans jamais vus dans le jeu lancé.
- Étape 6 (l'amour) : compilée et testée. Écrans et gestes jamais vus dans le jeu lancé.
- Étape 7 (les enfants) : compilée et testée. Écrans, uniformes et bébé jamais vus dans le jeu lancé ; les corps ont été vus en images, hors du jeu.

## Étape 7 : ce qui est écrit

- `Core/Child.cs` : le bébé, l'enfant, l'adolescent, et les gestes du joueur (`CareAct`). `Child.Person` est toujours mineur (`IsAdult` à faux) et n'entre dans aucune liste de voisins ou de famille adulte.
- `Core/Family.cs` : arrivée, âge, école, devoirs, traits, nounou, dépenses et événements.
- `SimAgent.Child` : l'enfant dans la maison. Il mange, dort, joue et part à l'école tout seul ; le bébé reste dans son lit. Il n'utilise ni gaz, ni piscine, ni douche. `SimOrder.Tend` envoie le joueur vers lui.
- `LifeEvents` : sept événements `enfant_…`. Sans réponse, c'est le premier choix gratuit, toujours sans conséquence.
- `Serveur/Children.cs` : `PlanBaby` et `AdoptChild` sont ignorées sans un mot si le compte n'est pas adulte. Le prénom passe par le filtre des autres noms.
- `Game/ChildBody.cs` : proportions, visage et tenues. Le bébé est un modèle à part (`Outils/blender/bebe.py`), toujours en grenouillère. Images : `Outils/Uma/enfants.py`.
- `Game/HouseholdPanel.cs` : la section « Les enfants » de « Ma maisonnée », et une fiche par enfant. On l'ouvre aussi en touchant l'enfant.
- `Protocol.Version` = 32. Une ancienne sauvegarde s'ouvre sans enfant.
- Tests : `Tests/FamilyTests.cs` pour les règles, `Serveur.Tests/FamilyTests.cs` pour le serveur.

Ce qui ne change pas, pour protéger les joueurs :

- un enfant n'est jamais dans l'amour : les règles et le serveur refusent, même une action fabriquée ;
- la naissance et l'adoption demandent un compte adulte. Rien ne naît entre deux joueurs. Le petit cousin est ouvert à tous ;
- un enfant ne meurt pas et n'est jamais en danger : ses besoins ne descendent pas sous 25 sur 100 ;
- pas de punition violente : on félicite, ou on parle calmement. Le bain est dit, jamais montré.

Choix proposés, que le créateur peut changer :

- trois enfants au plus, petit cousin compris ;
- bébé 5 jours de jeu, enfant 14 jours, puis adolescent pour toujours. Seuls comptent les jours passés connecté et chez soi ;
- pour un bébé à deux : un compagnon du jeu qui vit ici. On lui en parle une fois par jour, il peut répondre « pas encore ». Trois jours d'attente ;
- adoption : seul ou en couple, 75 000 F de dossier, quatre jours, un bébé ou un enfant ;
- petit cousin : la famille appelle, ou le joueur propose. Il garde son prénom et peut rentrer chez ses parents ;
- un « Lit bébé » pour un bébé, un vrai lit pour les autres. Un enfant qui grandit sans lit dort sur une natte et ne chasse personne ;
- école du lundi au vendredi, de 7 h 30 à 16 h, sauf en juillet et en août. Rentrée en septembre. Notes de 5 à 20 ;
- un trait à chaque nouvel âge, puis un troisième une semaine après, selon les soins les plus fréquents : tendresse, jeu, travail, règles, ou solitude ;
- joueur absent de la maison pendant la journée : une nounou à 2 000 F, une fois par jour au plus. Sans argent, une voisine garde l'enfant gratuitement ;
- joueur déconnecté, en résidence ou sans logement : les enfants sont chez leur grand-mère, et rien n'avance ;
- un mois impossible à payer est pris en charge par la famille, sans dette.

Dépenses par mois de jeu, et prix réels relevés le 27 décembre 2026 :

| Dépense | Dans le jeu | Ce qui a été trouvé |
|---|---|---|
| Couches et lait | 20 000 F | Couches de 3 150 F les 40 à 11 105 F les 56 ([Joya, 68 couches, environ 6 500 F](https://www.jumia.ci/joya-couches-bebe-jumbo-taille-4-9-18kg-68-couches-12787365.html), [Pampers](https://jumia.ci/pampers-baby-dry-maxi-taille-4-56-couches-28315970.html)) |
| École privée | 25 000 F | Un parent de Marcory paie 200 000 F par an, inscription et scolarité ([AIP](https://www.aip.ci/cote-divoire-aip-rentree-scolaire-2026-2027-entre-calculs-et-sacrifices-le-quotidien-des-parents-reportage/)) |
| Fournitures et uniforme | 30 000 F, à la rentrée | 25 000 F de fournitures (même article) ; prix de l'uniforme non trouvé |
| Cantine | 5 000 F | Repas à 25 F dans les cantines publiques ([Abidjan.net](https://news.abidjan.net/articles/730456/)). Prix du jeu proposé |
| École publique | 3 000 F | Proposé, pas de source fiable |
| Nounou, adoption | 2 000 F, 75 000 F | Proposés, pas de source fiable |

Reste de l'étape 7 : voir le tout dans le jeu, sur téléphone ; entendre le bébé ; croiser les enfants dans la rue ou à l'école, qui n'a pas de bâtiment ; les emmener dehors ou en voiture.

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

Reste de l'étape 6 : voir les écrans et les trois gestes dans le jeu, sur téléphone ; écrire les couples entre joueurs (débloqués, règles plus bas) ; un joueur qui atteint 18 ans après sa réponse reste « pas adulte ». Les mariages entre voisins (étape 4) restent visibles de tous.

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
2. **Étape 6, l'amour** : écrite, voir plus haut. Entre deux joueurs : débloqué par le créateur le 30 décembre 2026, d'après la date de naissance. Écrit, testé et vu à l'écran, à valider (`Core/Online/Romance.cs`, `Serveur/Romances.cs`, `TogetherPanel.cs`, `CourtCard.cs`). Règles validées le même jour :
   - demandé par le créateur, dans l'esprit d'inZOI : un niveau d'amour entre les deux joueurs, qu'il faut faire monter avant de pouvoir proposer de sortir ensemble, de se fiancer, de se marier ;
   - ville des adultes seulement, les deux joueurs adultes d'après leur réponse, et déjà amis ;
   - chaque pas se demande et s'accepte (se mettre en couple, s'installer ensemble, se fiancer, se marier) ; un refus reste discret, et on ne redemande pas avant le lendemain ;
   - gestes tout public : une main, un câlin, un bisou sur la joue, chacun accepté ; les bras et la tête visent le corps de l'autre selon sa taille et sa corpulence (`Duet.cs`), et le plus grand se penche pour le bisou ;
   - s'embrasser, à partir de 60 d'amour et seulement en couple (demandé par le créateur le 30 décembre 2026) : bref, accepté à chaque fois, jamais montré à qui n'a pas dit être majeur. Entre deux tailles, le plus grand se penche depuis les reins et l'autre lève le menton (`PlanKiss` dans `Duet.cs`) ;
   - rompre à tout moment, sans accord ; bloquer ou retirer l'ami met fin au couple tout de suite ;
   - un seul couple à la fois, habitants du jeu compris ; l'argent et les biens restent séparés ;
   - rien ne s'en voit chez les jeunes.

   Réglages proposés, que le créateur peut changer :
   - l'aveu ouvre la jauge à 12 ; il suffit d'être amis, car aucune jauge d'amitié n'existe entre joueurs ;
   - niveaux : couple à 45, après un tête-à-tête ; vie à deux à 60 ; fiançailles à 80 et sept jours de couple ; mariage un samedi du jeu, de 9 h à 20 h, trois jours au moins après ;
   - une fois par jour de jeu, pour les deux ensemble : compliment 3, blague 3, confidence 4, main 3, câlin 4, bisou 4, baiser 5, tête-à-tête 14 ;
   - un tête-à-tête : 90 secondes réelles côte à côte, dehors. S'éloigner plus de 20 secondes le coupe ;
   - se fâcher retire 5 par jour ; après quatre jours où les deux jouent sans un mot, 3 par jour. Une absence ne coûte rien, et le jeu ne sépare jamais un couple ;
   - une question attend 30 secondes. On peut répondre « Ne plus recevoir ses questions » : l'autre lit seulement que ce n'est pas le moment, comme pour quelqu'un qui n'est pas libre ;
   - vivre ensemble crée la colocation déjà en place, avec sa part de loyer, affichée avant de dire oui ; la rupture y met fin ;
   - cinq jours de jeu avant de recommencer après une rupture.

   Reste à faire : les gestes à deux dans la maison (dehors seulement pour l'instant), une vraie cérémonie de mariage, un enfant à deux joueurs.
3. **Étape 7, les enfants** : écrite, voir plus haut. Demande du créateur : naissance ou adoption, puis enfant et adolescent. L'école, les devoirs, et des traits qui dépendent de la façon dont on s'en occupe. Un petit cousin peut aussi venir vivre chez soi, sans être en couple. L'enfant grandit seulement quand le joueur est connecté.
4. **Pas de soif.** Le créateur l'a retirée le 27 décembre 2026 : boire va avec la faim. Mourir de faim est fait (`Core/Hospital.cs`).
5. **Réunir** la branche des quartiers, seule restée à part.

L'étape 8 (vieillir et transmettre) est mise de côté : personne ne vieillit.
