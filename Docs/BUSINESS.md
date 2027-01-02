# Les business des joueurs (appli MyBusiness)

Demandé par le créateur le 1er janvier 2027 : voir tous les business possibles et créer le sien, embaucher de vrais joueurs ou des PNJ, s'y rendre d'un appui ou visiter un terrain, grandir en remplissant des **objectifs** (jamais « missions » à l'écran) puis en payant des **travaux**, et que deux joueurs n'aient jamais le même bâtiment.

Tous les chiffres sont **proposés**, à sa validation. Ils sont dans `Core/Online/CompanyStages.cs` et `Company.cs`.

## Le parcours
1. Téléphone, MyBusiness, « Créer mon business » : seize genres (table de garba, glacier, kiosque à café, salon de coiffure, boulangerie, boutique, maquis, supérette, salle de sport, hôtel, puis l'informatique : voir plus bas).
2. Le bâtiment (neuf architectures, dix couleurs de murs), le terrain (commune, première parcelle libre ou une au choix, que l'on peut visiter), puis le nom et le logo.
3. « Que faire maintenant ? » donne toujours la prochaine étape : mettre des marchandises, servir, embaucher, remplir un objectif, lancer les travaux.

## L'informatique
Demandée par le créateur le 2 janvier 2027 : six genres, cinq niveaux chacun. Mises proposées : cybercafé 1 million, réparation de téléphones 1,8, boutique informatique 3,5, agence web 4,5, studio de jeux vidéo 6, centre de données 10 millions.
Une neuvième architecture, « Techno », leur est proposée d'abord (le patron peut en changer, et les autres business peuvent la prendre) : panneaux sombres, liserés lumineux, écrans, antennes, panneaux solaires, baies de serveurs. Modelée dans Blender (`Outils/blender/kit_numerique.py`).

## Les niveaux
- Cinq niveaux pour un commerce, dix pour un hôtel : auberge (rez-de-chaussée) jusqu'à la tour palace (50 étages).
- Chaque niveau demande quatre objectifs comptés depuis le début du niveau : clients servis, recette, équipe (joueurs et PNJ), aucun salaire en retard.
- Les travaux sont payés par la caisse. Un niveau augmente la recette du jour, l'équipe, le nombre de PNJ et les prix de la carte.
- Les dix commerces déjà prêts (`Business`) ont aussi un objectif avant d'agrandir : avoir gagné un demi-mois ordinaire, puis deux mois (`Business.GrowthGoal`).

## Les PNJ
Aucun quota (demandé le 2 janvier 2027) : une équipe a un nombre de places (`CompanyStage.Seats`), que le patron remplit de joueurs, de PNJ, ou de PNJ seulement.

Un PNJ vend chaque jour de jeu, même quand le patron n'est pas là, tant qu'il y a des marchandises. Il garde 24 % de ses ventes. Son embauche coûte trois jours de ventes. Un vrai joueur en service rapporte bien plus. Un client réel peut acheter aux PNJ quand aucun joueur ne sert.

## Des bâtiments tous différents
Depuis le soir du 1er janvier 2027, les façades, toits, marquises, étals et objets sont modelés dans Blender : 150 pièces (`Outils/blender/kit*.py`, `Resources/Kit/batiments.bytes`). `Core/Online/Premises*.cs` les assemble : le patron choisit l'architecture, les murs et la couleur de son logo ; les colonnes de fenêtres et de balcons, la largeur, le toit, l'auvent, la porte et les plantes viennent de l'identifiant de l'entreprise. Le même calcul sert dans la rue et sur les photos du téléphone. Les commerces déjà prêts gardent leur modèle, avec une teinte, un panneau « Chez … » et une devanture propres à chaque patron (`PremisesDecor.cs`).

## S'y rendre
Gratuit dans sa commune, sinon le prix du voyage rapide (deux fois un VTC). On arrive devant la porte.

## Les hôtels et leurs plans
On entre dans un hôtel par sa porte : un petit intérieur jusqu'au niveau 4, un palace ensuite (`HotelPlans.cs`). Chaque hôtel a le sien : ses murs, lits, canapés, sols et son sens viennent de l'identifiant de l'entreprise, et l'on n'y croise que ses visiteurs.

Source des plans, du domaine public aux États-Unis :
- George Mason Hotel, Alexandria, étage courant, W. L. Stoddart, « The Hotel Monthly », 1926 : https://commons.wikimedia.org/wiki/File:George_Mason_Hotel_typical_floor_plan.png

Repris : le couloir, les chambres en rang avec chacune sa salle d'eau, l'ascenseur à l'angle du couloir. Les mesures, le salon, la piscine et le restaurant sont inventés. Aucune image du plan n'est dans le jeu.
