using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Où se trouve un voisin.</summary>
    public enum Spot { Home, Work, Market, Maquis }

    /// <summary>Un métier de voisin : ses heures, son lieu et ce que l'on en raconte.</summary>
    public sealed class Trade
    {
        public string Name, Feminine;

        /// <summary>Heures de travail, du lundi au vendredi.</summary>
        public float From = 8f, Until = 17f;

        /// <summary>Salaire d'un mois ; il ne sert qu'à fixer sa part quand il habite chez le joueur.</summary>
        public int Pay;

        /// <summary>Work pour un lieu à lui ; le marché et le maquis se visitent.</summary>
        public Spot Place = Spot.Work;

        /// <summary>Traits qui donnent envie de ce métier.</summary>
        public string[] Suits = { };

        /// <summary>Ce qu'il raconte quand il a appris ce métier en cours de route.</summary>
        public string[] News = { };

        public string NameFor(bool isWoman) => isWoman ? Feminine : Name;
        public bool IsOpenAt(float hour) => hour >= From && hour < Until;

        /// <summary>
        /// Les huit premiers sont ceux des huit voisins, dans le même ordre.
        /// Le rang sert dans les paquets et les sauvegardes : on ajoute à la fin, on ne change pas l'ordre.
        /// </summary>
        public static readonly IReadOnlyList<Trade> All = new[]
        {
            new Trade { Name = "mécanicien", Pay = 130000, Feminine = "mécanicienne", From = 7f, Until = 17f, Suits = new[] { "bricoleur", "leve_tot" },
                News = new[] { "Je sais enfin d'où vient ce bruit dans les moteurs.", "J'ai de l'huile jusqu'aux coudes." } },
            new Trade { Name = "couturier", Pay = 110000, Feminine = "couturière", From = 8f, Until = 17f, Suits = new[] { "maniaque", "solitaire" },
                News = new[] { "J'ai cousu ma première chemise droite.", "Les boutons, c'est un métier à part." } },
            new Trade { Name = "chauffeur de taxi", Pay = 140000, Feminine = "chauffeuse de taxi", From = 9f, Until = 18f, Suits = new[] { "melomane", "zen" },
                News = new[] { "Je connais déjà tous les raccourcis.", "Un client a oublié un coq sur la banquette." } },
            new Trade { Name = "vendeur au marché", Pay = 100000, Feminine = "vendeuse au marché", From = 7f, Until = 16f, Place = Spot.Market, Suits = new[] { "sociable", "leve_tot" },
                News = new[] { "Au marché, on apprend les nouvelles avant la radio.", "Ma voisine d'étal me vole mes clients. En souriant." } },
            new Trade { Name = "infirmier", Pay = 180000, Feminine = "infirmière", From = 8f, Until = 18f, Suits = new[] { "travailleur", "maniaque" },
                News = new[] { "Une dame m'a apporté des oranges pour me remercier.", "Je marche dix kilomètres par jour dans les couloirs." } },
            new Trade { Name = "jardinier", Pay = 90000, Feminine = "jardinière", From = 7f, Until = 15f, Suits = new[] { "main_verte", "solitaire" },
                News = new[] { "J'ai planté un manguier. Rendez-vous dans cinq ans.", "Les fleurs ne se plaignent jamais." } },
            new Trade { Name = "coiffeur", Pay = 110000, Feminine = "coiffeuse", From = 9f, Until = 18f, Suits = new[] { "sociable", "drole" },
                News = new[] { "Au salon, on refait le monde entre deux coupes.", "Une cliente a changé d'avis au milieu de la coupe." } },
            new Trade { Name = "menuisier", Pay = 120000, Feminine = "menuisière", From = 8f, Until = 16f, Suits = new[] { "bricoleur", "pantouflard" },
                News = new[] { "Ma première table ne penche presque pas.", "J'ai de la sciure même dans le thé." } },
            new Trade { Name = "boulanger", Pay = 100000, Feminine = "boulangère", From = 5f, Until = 13f, Suits = new[] { "cordon_bleu", "leve_tot" },
                News = new[] { "Le quartier dort encore quand mon pain est prêt.", "Aujourd'hui, la fournée est sortie parfaite." } },
            new Trade { Name = "électricien", Pay = 140000, Feminine = "électricienne", From = 8f, Until = 17f, Suits = new[] { "bricoleur", "travailleur" },
                News = new[] { "Au délestage, tout le monde se souvient de mon prénom.", "J'ai réparé un ventilateur plus vieux que moi." } },
            new Trade { Name = "livreur", Pay = 110000, Feminine = "livreuse", From = 9f, Until = 18f, Suits = new[] { "aventurier", "sportif" },
                News = new[] { "Quarante colis, trois chiens, zéro retard.", "« C'est à côté de la pharmacie. » Laquelle ?" } },
            new Trade { Name = "serveur au maquis", Pay = 80000, Feminine = "serveuse au maquis", From = 16f, Until = 23f, Place = Spot.Maquis, Suits = new[] { "couche_tard", "melomane" },
                News = new[] { "Passe au maquis un soir, je te garde une table.", "Hier, toute la salle a chanté." } },
            new Trade { Name = "instituteur", Pay = 170000, Feminine = "institutrice", From = 7.5f, Until = 16f, Suits = new[] { "zen", "optimiste" },
                News = new[] { "Un élève m'a demandé qui a inventé les devoirs.", "Trente cahiers à corriger avant demain." } },
            new Trade { Name = "photographe", Pay = 110000, Feminine = "photographe", From = 10f, Until = 18f, Suits = new[] { "aventurier", "drole" },
                News = new[] { "Le plus dur, c'est de faire sourire les oncles.", "La lumière du soir sur la lagune, il n'y a pas mieux." } },
            new Trade { Name = "réparateur de téléphones", Pay = 100000, Feminine = "réparatrice de téléphones", From = 9f, Until = 18f, Suits = new[] { "bricoleur", "nerveux" },
                News = new[] { "Encore un téléphone tombé dans la sauce.", "Un écran cassé par heure, et jamais la faute de personne." } },
        };

        /// <summary>Points d'envie pour un voisin : ses traits qui vont avec.</summary>
        public int FitFor(Neighbour neighbour)
        {
            int fit = 0;
            foreach (string trait in Suits)
                if (neighbour.Is(trait)) fit++;
            return fit;
        }

        /// <summary>Par son nom, au masculin ou au féminin.</summary>
        public static Trade Named(string name)
        {
            foreach (Trade trade in All)
                if (trade.Name == name || trade.Feminine == name) return trade;
            return null;
        }

        public static int IndexOf(Trade trade)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == trade) return i;
            return -1;
        }
    }
}
