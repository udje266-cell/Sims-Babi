using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Un moment d'une prestation : ce qui arrive, et trois façons de s'en sortir, de la meilleure à la moins bonne.
    /// L'ordre est mélangé à l'écran. Rien de méchant, rien pour les adultes seulement : les deux villes jouent les mêmes.
    /// </summary>
    public sealed class ShowMoment
    {
        public string Text;
        public string[] Answers;

        static readonly Dictionary<ShowGenre, List<ShowMoment>> Pools = new Dictionary<ShowGenre, List<ShowMoment>>();

        public static List<ShowMoment> Of(ShowGenre genre)
        {
            lock (Pools)
            {
                if (Pools.TryGetValue(genre, out List<ShowMoment> pool)) return pool;
                pool = new List<ShowMoment>();
                foreach (string line in Lines(genre))
                {
                    string[] parts = line.Split('|');
                    pool.Add(new ShowMoment { Text = parts[0], Answers = new[] { parts[1], parts[2], parts[3] } });
                }
                return Pools[genre] = pool;
            }
        }

        static string[] Lines(ShowGenre genre)
        {
            switch (genre)
            {
                case ShowGenre.Studio:
                    return new[]
                    {
                        "L'ingénieur lève le pouce. On enregistre.|Chanter le premier couplet comme si tu parlais à quelqu'un|Chanter fort, pour être sûr|Demander si c'est déjà allumé",
                        "Ta voix casse sur la note la plus haute.|En rire, boire un peu d'eau, et la refaire|Baisser la note d'un ton|Dire que c'est voulu",
                        "Le refrain sonne un peu vide.|Doubler ta voix, tout doucement|Ajouter un tambour par-dessus|Ajouter ton prénom huit fois",
                        "On entend un climatiseur derrière toi.|Le faire couper et reprendre la phrase|Chanter plus près du micro|L'inviter au refrain",
                        "L'ingénieur te demande une version plus calme.|Essayer, et garder la meilleure des deux|En faire une, mais vite|Lui demander d'être plus calme, lui",
                        "Il reste dix minutes de séance.|Enregistrer quelques « oh oh » pour la fin|Réécouter depuis le début|Filmer le plafond du studio",
                        "Un mot du texte ne veut pas sortir.|Le remplacer par un mot plus simple|Le répéter vingt fois|Le marmonner en espérant"
                    };
                case ShowGenre.Concert:
                    return new[]
                    {
                        "Les lumières s'éteignent, le public crie ton nom.|Attendre deux secondes, puis lancer le premier refrain|Entrer en courant|Entrer, et chercher où est la scène",
                        "Le micro coupe au milieu de la chanson.|Faire chanter la salle à ta place|Continuer plus fort, sans micro|Souffler dedans jusqu'à ce qu'il revienne",
                        "Un enfant danse au premier rang.|L'applaudir, et reprendre le pas avec lui|Lui faire un clin d'œil|Lui demander s'il a fait ses devoirs",
                        "Le batteur part trop vite.|Le rattraper du regard et ralentir ensemble|Suivre, tant pis|Chanter encore plus vite que lui",
                        "Le public connaît déjà ton refrain.|Tendre le micro et écouter|Le chanter avec eux|Le changer pour qu'ils se taisent",
                        "Il se met à pleuvoir sur les premiers rangs.|Descendre chanter avec eux|Demander des parapluies|Annoncer la météo",
                        "On réclame une dernière chanson.|La faire, plus simple, juste ta voix|Refaire la première|Dire que tu as un bus à prendre",
                        "Ta chaussure s'ouvre en plein saut.|Finir pieds nus|Te cacher derrière l'enceinte pour la fermer|Montrer la chaussure à tout le monde, longtemps"
                    };
                case ShowGenre.Comedy:
                    return new[]
                    {
                        "Ta première blague tombe dans un grand silence.|Regarder ta montre et dire « celle-là, c'est pour demain »|Passer vite à la suivante|L'expliquer",
                        "Un téléphone sonne au troisième rang.|Répondre à la place de son propriétaire|Attendre que ça s'arrête|Prendre tes propres messages",
                        "Une tante rit beaucoup plus fort que les autres.|En faire ta complice pour la soirée|Attendre qu'elle finisse|Lui demander de t'apprendre",
                        "Tu as oublié la suite.|Raconter que tu as oublié la suite|Boire de l'eau, lentement|Recommencer depuis le début",
                        "Quelqu'un crie « On la connaît ! »|Lui laisser finir la blague, et la rater avec lui|Sourire et continuer|Lui proposer ta place, sérieusement",
                        "Le serveur passe devant toi avec un poisson.|Interviewer le poisson|Laisser passer|Commander",
                        "La salle rit : tu sens que c'est le moment.|Revenir à ta toute première blague, retournée|Enchaîner une imitation|Rire avec eux, plus longtemps qu'eux",
                        "Le patron te fait signe d'abréger.|Conclure sur lui, avec tendresse|Finir vite|Lui faire signe aussi"
                    };
                case ShowGenre.Shoot:
                    return new[]
                    {
                        "L'acteur principal ne sait pas son texte.|Tourner la scène en improvisant autour de lui|Lui souffler les phrases|Tourner sans lui, de dos",
                        "Un nuage cache le soleil en plein plan.|S'en servir : la scène est plus triste ainsi|Attendre qu'il passe|Demander au nuage de refaire",
                        "Un gbaka klaxonne dans ta scène d'amour.|Garder le klaxon : c'est Abidjan|Refaire la prise|Courir après le gbaka",
                        "Ton équipe a faim et n'écoute plus.|Faire la pause maintenant, et repartir de bonne humeur|Promettre un repas après la scène|Leur lire le planning",
                        "La caméra tremble un peu.|Filmer à l'épaule toute la scène, exprès|La poser sur une table|Trembler aussi, pour compenser",
                        "La dernière scène ne fonctionne pas.|Enlever la moitié des phrases|La tourner trois fois|Ajouter une explosion",
                        "Un curieux traverse le décor et salue.|Lui proposer de repasser, comme figurant|Couper et reprendre|Le saluer et discuter",
                        "Il reste une heure de lumière.|Choisir le plan qui compte et soigner celui-là|Tourner tout, très vite|Chercher ta casquette"
                    };
                case ShowGenre.Acting:
                    return new[]
                    {
                        "« Moteur… Action ! »|Respirer, écouter l'autre, puis répondre|Dire ta phrase, bien fort|Regarder la caméra et lui faire signe",
                        "Il faut pleurer, maintenant.|Penser à quelqu'un qui te manque|Te frotter les yeux|Prévenir que ça arrive",
                        "Ton partenaire oublie son texte.|Lui poser la question qui l'y ramène|Attendre|Dire les deux rôles",
                        "La scène se passe sous la pluie, et l'eau est froide.|S'en servir : ton personnage grelotte vraiment|Serrer les dents|Négocier la température",
                        "Le réalisateur veut « la même chose, mais différent ».|Garder l'émotion, changer le rythme|Parler plus bas|Demander laquelle des deux",
                        "Tu dois tomber de la chaise.|Tomber sans prévenir personne|Tomber doucement|Vérifier la chaise, trois fois, à l'image",
                        "Un long silence est prévu dans le texte.|Le tenir, et le laisser faire son travail|Le tenir un peu|Le remplir",
                        "Dernière prise, tout le monde est fatigué.|La jouer comme si c'était la première|Refaire pareil|Bâiller avec élégance"
                    };
                case ShowGenre.Football:
                    return new[]
                    {
                        "Tu reçois le ballon, dos au but.|Le remettre en une touche et partir dans l'espace|Te retourner tout de suite|Saluer la tribune",
                        "Ton équipier est seul, à droite.|Lui donner le ballon|Tirer de loin|Lui crier que tu l'as vu",
                        "Coup franc à vingt mètres.|Au-dessus du mur, côté ouvert|En force, au milieu|En talonnade",
                        "Vous perdez, il reste dix minutes.|Calmer le jeu et construire depuis derrière|Envoyer tout le monde devant|Regarder le chronomètre",
                        "Un défenseur te pousse. L'arbitre n'a rien vu.|Te relever et repartir|Demander la faute|Tomber une deuxième fois, mieux",
                        "Le gardien est trop avancé.|Un lob, tout en douceur|Un tir au ras du poteau|Lui dire de reculer",
                        "Corner pour vous.|Attaquer le premier poteau|Attendre au second|Refaire ton lacet",
                        "Tu as un crampon au mollet.|Demander le changement et encourager l'autre|Continuer en marchant|Jouer à cloche-pied"
                    };
                case ShowGenre.Tv:
                    return new[]
                    {
                        "Le direct commence, la lumière rouge s'allume.|Sourire, et parler à une seule personne|Lire le prompteur|Attendre qu'on te présente",
                        "Le prompteur s'éteint.|Continuer avec tes mots|Lire tes fiches|Raconter le prompteur",
                        "Ton invité répond seulement « oui ».|Lui demander de raconter un souvenir|Poser la question suivante|Répondre « non »",
                        "Une mouche se pose sur ton micro.|Lui souhaiter la bienvenue dans l'émission|L'ignorer|La poursuivre",
                        "On te crie dans l'oreillette : « Trente secondes ! »|Conclure d'une phrase qui reste|Accélérer|Répondre à l'oreillette",
                        "Tu viens de te tromper de prénom.|T'excuser en une phrase, avec le sourire|Continuer comme si de rien n'était|Rebaptiser l'invité",
                        "Le public du studio s'endort un peu.|Descendre leur poser une question|Parler plus fort|Parler plus bas, pour ne pas les réveiller"
                    };
                case ShowGenre.Fashion:
                    return new[]
                    {
                        "La musique part. C'est ton tour.|Marcher droit, le regard loin|Marcher vite|Chercher ta mère dans la salle",
                        "Le talon accroche le tapis.|Transformer le faux pas en demi-tour|Ralentir|S'asseoir pour en parler",
                        "Au bout du podium, tous les flashs.|Une pose, trois secondes, et repartir|Trois poses|Cligner des yeux jusqu'à la fin",
                        "La tenue est deux tailles trop grande.|La porter comme si c'était l'idée|Tenir la ceinture|Inviter quelqu'un dedans",
                        "Le photographe veut « quelque chose de vrai ».|Penser à une bonne nouvelle|Sourire|Montrer ta carte",
                        "Il fait quarante degrés, et c'est un manteau.|Rester calme, respirer, tenir la pose|Demander un ventilateur|Fondre",
                        "Le créateur est au bord des larmes.|Lui dire que ses vêtements tiennent tout seuls|Lui donner un mouchoir|Pleurer plus fort"
                    };
                case ShowGenre.Dance:
                    return new[]
                    {
                        "Le son démarre, tout le cercle te regarde.|Commencer petit, et laisser monter|Partir à fond|Attendre le refrain. Le prochain",
                        "Ton adversaire vient de faire un salto.|Répondre par trois pas très simples, très justes|Essayer un salto|Lui demander comment il fait",
                        "La musique saute.|Garder le rythme avec les mains|S'arrêter net, en statue|Danser le silence, longtemps",
                        "Ton équipe est décalée d'un temps.|Te caler sur eux, ils se recalent sur toi|Compter tout haut|Danser dos à eux",
                        "Le sol glisse.|Glisser exprès|Faire des pas plus courts|Tomber en rythme",
                        "Huitième prise du même mouvement.|Le faire comme si c'était la bonne|Économiser tes forces|En inventer un autre",
                        "C'est la dernière minute.|Regarder le public et sourire|Ajouter un tour|Regarder tes pieds"
                    };
                case ShowGenre.Kitchen:
                    return new[]
                    {
                        "La sauce est trop salée.|L'allonger et l'équilibrer avec une tomate|Ajouter de l'eau|Dire que c'est une recette de la mer",
                        "Vingt assiettes à sortir en même temps.|Les dresser à la chaîne, avec toute l'équipe|Les faire une par une, vite|Fermer la porte",
                        "Le gaz s'arrête.|Passer le plat au charbon, dehors|Attendre la bouteille|Inventer la grillade froide",
                        "Un juge goûte et ne dit rien.|Le laisser finir|Lui expliquer le plat|Goûter dans son assiette",
                        "Ton commis a coupé les oignons en cubes énormes.|Lui montrer une fois, puis lui refaire confiance|Les recouper toi-même|Annoncer des oignons entiers",
                        "Il reste un citron et un avocat.|Une petite entrée fraîche, offerte|Décorer les assiettes|Jongler",
                        "Le dessert s'est effondré.|Le servir en verrine, à la cuillère|Le recoller|Le baptiser « séisme »"
                    };
                case ShowGenre.Esport:
                    return new[]
                    {
                        "Votre équipe perd la première manche.|Respirer et changer de plan, ensemble|Jouer plus vite|Accuser le clavier",
                        "Ton équipier fonce tout seul.|Le couvrir, puis lui parler calmement|Le laisser|Foncer plus loin que lui",
                        "La connexion ralentit.|Jouer prudent jusqu'à ce qu'elle revienne|Continuer comme avant|Souffler sur le routeur",
                        "L'adversaire fait toujours la même attaque.|L'attendre au bon endroit|Attaquer ailleurs|Faire la même",
                        "Dernier point, toute la salle crie.|Fermer les oreilles et jouer simple|Tenter le coup du siècle|Saluer la salle",
                        "Ta manette a une touche qui colle.|Demander la pause et la changer|Éviter cette touche|Appuyer plus fort, avec les deux pouces",
                        "On te propose d'être capitaine.|Accepter, et demander l'avis de chacun|Accepter|Commencer par choisir ton fauteuil"
                    };
                case ShowGenre.Photo:
                    return new[]
                    {
                        "La lumière est parfaite, et elle s'en va.|Déclencher maintenant, régler après|Régler, puis déclencher|Photographier tes réglages",
                        "Ton modèle est tout raide.|Lui faire raconter sa journée|Lui dire de se détendre|Te mettre tout raide aussi",
                        "Un pigeon entre dans le cadre.|Attendre qu'il s'envole, et déclencher là|Recadrer|Le payer",
                        "Trente cousins pour une seule photo.|Monter sur une chaise et les faire crier un mot|Les ranger par taille|Faire trente photos",
                        "L'arrière-plan est encombré.|Te baisser : il ne reste que le ciel|Ouvrir grand pour le flouter|Ranger la rue",
                        "La batterie clignote.|Choisir la dernière image, et l'attendre|Mitrailler|Faire une photo de la batterie",
                        "Elle n'aime aucune photo.|Lui montrer celle où elle riait|En refaire dix|Lui dire que toi, si"
                    };
                case ShowGenre.Cinema:
                    return new[]
                    {
                        "La salle s'éteint, le film commence.|S'enfoncer dans le fauteuil|Ouvrir le pop-corn, sans bruit|Demander à ton voisin comment ça finit",
                        "Une scène drôle : toute la salle rit.|Rire avec tout le monde|Sourire|Rire deux minutes plus tard",
                        "Le héros a des ennuis.|Retenir ton souffle|Attraper le bras du fauteuil|Lui donner des conseils",
                        "Générique de fin.|Applaudir|Rester lire les noms|Chercher ta chaussure"
                    };
                default: return Array.Empty<string>();
            }
        }
    }
}
