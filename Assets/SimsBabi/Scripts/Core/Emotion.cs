using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Ce que le personnage ressent, pourquoi, et combien de temps.</summary>
    public sealed class Emotion
    {
        public string Id, Name, Feminine, Cause, Icon;

        /// <summary>Points ajoutés à l'humeur ; négatifs pour une émotion désagréable.</summary>
        public int Points;

        /// <summary>Durée en minutes de jeu ; 0 si elle dure tant que While est vrai.</summary>
        public int Minutes;
        public Func<World, bool> While;

        public bool IsGood => Points > 0;
        public string NameFor(bool isWoman) => isWoman && Feminine != null ? Feminine : Name;

        const float Pressing = 20f, Low = 25f, DirtyForManiac = 50f, SpotlessFrom = 80f, LonelyForSociable = 45f, LonelyForSolitary = 8f;

        static Emotion Moment(string id, string name, string feminine, string cause, string icon, int points, int minutes) =>
            new Emotion { Id = id, Name = name, Feminine = feminine, Cause = cause, Icon = icon, Points = points, Minutes = minutes };

        static Emotion Lasting(string id, string name, string feminine, string cause, string icon, int points, Func<World, bool> condition) =>
            new Emotion { Id = id, Name = name, Feminine = feminine, Cause = cause, Icon = icon, Points = points, While = condition };

        /// <summary>Le rang sert dans les paquets : on ajoute à la fin, on ne change pas l'ordre.</summary>
        public static readonly IReadOnlyList<Emotion> All = new[]
        {
            Moment("repos", "Reposé", "Reposée", "Une bonne nuit", "lit", 8, 240),
            Moment("grand_lit", "En pleine forme", null, "Une nuit dans un grand lit", "lit", 12, 300),
            Moment("frais", "Tout frais", "Toute fraîche", "Une bonne douche", "douche", 4, 120),
            Moment("regale", "Régalé", "Régalée", "Un bon repas", "repas", 5, 150),
            Moment("delice", "Fier de son plat", "Fière de son plat", "Un plat réussi", "cuisine", 10, 240),
            Moment("rate", "Vexé", "Vexée", "Un plat brûlé", "cuisine", -6, 120),
            Moment("musique", "Plein d'entrain", "Pleine d'entrain", "La radio à fond", "radio", 8, 200),
            Moment("cocon", "Dans son cocon", null, "Un moment au canapé ou devant la télé", "tele", 7, 200),
            Moment("sortie", "Amusé", "Amusée", "Une belle sortie", "sortie", 8, 240),
            Moment("evasion", "Dépaysé", "Dépaysée", "L'aventure hors de la maison", "sortie", 6, 240),
            Moment("entoure", "Entouré", "Entourée", "Une bonne discussion", "social", 6, 200),
            Moment("famille", "Attendri", "Attendrie", "Des nouvelles de la famille", "telephone", 7, 240),
            Moment("ami", "Ravi", "Ravie", "Un nouvel ami", "groupe", 10, 360),
            Moment("reve", "Comblé", "Comblée", "Un souhait réalisé", "etoile", 8, 240),
            Moment("promu", "Fier", "Fière", "Une augmentation", "trophee", 14, 480),
            Moment("diplome", "Très fier", "Très fière", "Un diplôme obtenu", "etudes", 18, 720),
            Moment("journee", "Satisfait", "Satisfaite", "Une journée de travail finie", "travail", 6, 180),
            Moment("vide", "Vidé", "Vidée", "Une journée de travail", "travail", -5, 120),
            Moment("repare", "Fier de lui", "Fière d'elle", "Une réparation réussie", "ok", 7, 200),
            Moment("jus", "Secoué", "Secouée", "Un coup de jus", "coupure", -5, 90),
            Moment("recolte", "Fier de sa récolte", "Fière de sa récolte", "Une bonne récolte", "plante", 7, 240),
            Moment("prise", "Chanceux", "Chanceuse", "Une belle prise", "trophee", 6, 150),
            Moment("chezsoi", "Bien chez soi", null, "Un nouveau meuble", "meuble", 6, 240),
            Moment("demenage", "Émerveillé", "Émerveillée", "Un plus grand logement", "maison", 15, 720),
            Moment("vole", "En colère", null, "Un vol", "alerte", -12, 360),
            Moment("concours", "Déçu", "Déçue", "Un concours raté", "etudes", -8, 240),
            Moment("habitude", "Dans son élément", null, "Un moment rien qu'à soi", "humeur", 4, 100),

            Lasting("affame", "Affamé", "Affamée", "Rien dans le ventre", "faim", -10, w => Has(w, NeedType.Hunger, Pressing)),
            Lasting("epuise", "Épuisé", "Épuisée", "Pas assez de sommeil", "energie", -10, w => Has(w, NeedType.Energy, Pressing)),
            Lasting("sale", "Mal à l'aise", null, "Besoin d'une douche", "hygiene", -7,
                w => !w.Traits.Has("neglige") && Has(w, NeedType.Hygiene, w.Traits.Has("maniaque") ? DirtyForManiac : Low)),
            Lasting("impeccable", "Impeccable", null, "Tout est propre", "hygiene", 6, w => w.Traits.Has("maniaque") && !Has(w, NeedType.Hygiene, SpotlessFrom)),
            Lasting("seul", "Seul", "Seule", "Personne à qui parler", "social", -7,
                w => Has(w, NeedType.Social, w.Traits.Has("sociable") ? LonelyForSociable : w.Traits.Has("solitaire") ? LonelyForSolitary : Low)),
            Lasting("envahi", "Envahi", "Envahie", "Trop de monde à la maison", "groupe", -6, w => w.Traits.Has("solitaire") && !w.IsOutside && w.HasCompany),
            Lasting("ennui", "Lassé", "Lassée", "Rien d'amusant depuis longtemps", "loisirs", -6, w => Has(w, NeedType.Fun, Low)),
            Lasting("dettes", "Inquiet", "Inquiète", "Des factures en retard", "argent", -8, w => w.UnpaidMonths > 0),
            Lasting("recherche", "Sur ses gardes", null, "La police te cherche", "police", -8, w => w.Law.Wanted > 0),
            Lasting("noir", "Agacé", "Agacée", "Pas de courant à la maison", "coupure", -5, w => w.HasHome && !w.IsOutside && !w.HasPower),
            Lasting("matin", "Matinal", "Matinale", "Le calme du matin", "soleil", 6, w => w.Traits.Has("leve_tot") && w.Clock.HourOfDay >= 5f && w.Clock.HourOfDay < 10f),
            Lasting("nuit", "Bien réveillé", "Bien réveillée", "La nuit commence", "lune", 6, w => w.Traits.Has("couche_tard") && (w.Clock.HourOfDay >= 20f || w.Clock.HourOfDay < 2f)),

            Moment("complice", "Complice", null, "Un bon moment avec un voisin", "humeur", 6, 180),
            Moment("genereux", "Généreux", "Généreuse", "Un cadeau offert", "cadeau", 6, 200),
            Moment("soulage", "Soulagé", "Soulagée", "Ce que tu avais sur le cœur", "ok", 5, 120),
            Moment("gene", "Gêné", "Gênée", "Des mots mal choisis", "social", -4, 90),
            Moment("dispute", "Contrarié", "Contrariée", "Une dispute avec un voisin", "alerte", -9, 240),
            Moment("ensemble", "Joyeux", "Joyeuse", "Un geste partagé dans la rue", "groupe", 6, 150),
            Moment("espoir", "Plein d'espoir", "Pleine d'espoir", "Un rêve à poursuivre", "etoile", 6, 240),
            Moment("progres", "Motivé", "Motivée", "Un pas vers ton rêve", "etoile", 10, 360),
            Moment("accompli", "Sur un nuage", null, "Un rêve réalisé", "etoile", 20, 1440),
            Moment("noces", "Ému", "Émue", "Le mariage de tes voisins", "fete", 12, 480),
            Moment("paix", "Apaisé", "Apaisée", "Deux voisins réconciliés", "ok", 8, 240),
            Lasting("vaisselle", "Agacé", "Agacée", "De la vaisselle sale partout", "menage", -5, w => w.Household.IsMessy && !w.Traits.Has("neglige") && !w.IsOutside && !w.IsStaying),
            Moment("papillons", "Sous le charme", null, "Un moment à deux", "coeur", 10, 240),
            Moment("tete_a_tete", "Rêveur", "Rêveuse", "Un beau rendez-vous", "coeur", 12, 360),
            Moment("couple", "Sur un nuage", null, "Une histoire qui commence", "coeur", 16, 720),
            Moment("tendre", "Attendri", "Attendrie", "Un geste tendre", "coeur", 6, 150),
            Moment("attention", "Touché", "Touchée", "Un petit mot du matin", "message", 6, 240),
            Moment("fiance", "Aux anges", null, "Tes fiançailles", "coeur", 18, 1440),
            Moment("marie", "Comblé", "Comblée", "Ton mariage", "fete", 22, 2880),
            Moment("rateau", "Déçu", "Déçue", "Un « pas encore »", "humeur", -5, 120),
            Moment("orage", "Contrarié", "Contrariée", "Une dispute à deux", "alerte", -9, 360),
            Moment("peine", "Le cœur gros", null, "Une histoire finie", "humeur", -14, 2880),
            Moment("parent", "Bouleversé de joie", "Bouleversée de joie", "Un enfant arrive à la maison", "maison", 18, 1440),
            Moment("famille", "Attendri", "Attendrie", "Un moment avec ton enfant", "humeur", 6, 180),
            Moment("fier", "Fier", "Fière", "Un très bon bulletin", "etudes", 12, 720),
            Moment("porte", "Contrarié", "Contrariée", "Une porte qui claque", "alerte", -6, 240),
        };

        static bool Has(World world, NeedType need, float below) => world.Player.Needs[need] < below;

        public static int IndexOf(Emotion emotion)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i] == emotion) return i;
            return -1;
        }

        /// <summary>Null si l'identifiant est inconnu.</summary>
        public static Emotion Find(string id)
        {
            foreach (Emotion emotion in All)
                if (emotion.Id == id) return emotion;
            return null;
        }
    }

    /// <summary>Une émotion en cours. Left vaut 0 quand elle dure tant que sa cause est là.</summary>
    public sealed class Feeling
    {
        public Emotion Emotion;

        /// <summary>Minutes de jeu qui restent.</summary>
        public float Left;
    }

    public enum Spirit { Low, Normal, High }

    /// <summary>
    /// Les émotions du personnage. Elles n'existent qu'une fois ses traits choisis, et n'avancent que lorsque le joueur
    /// est connecté : il les retrouve comme il les a laissées.
    /// </summary>
    public sealed class Feelings
    {
        const int MaxMoments = 4;
        const double HabitMinutes = 120;
        const float HappyFrom = 80f, SadBelow = 40f;
        const float HappyLearning = 1.25f, SadLearning = 0.75f;
        const int HappyWork = 10, KeenWork = 5;

        static readonly Dictionary<string, string> ByDeed = new Dictionary<string, string>
        {
            ["garba"] = "regale", ["maquis"] = "sortie", ["bassam"] = "sortie", ["football"] = "sortie", ["appel"] = "famille",
            [Wish.MadeFriend] = "ami", [Wish.Deeds.GotRaise] = "promu", [Wish.Deeds.Graduated] = "diplome",
            [Wish.Deeds.FurnitureBought] = "chezsoi", [Wish.Deeds.MovedUp] = "demenage"
        };

        readonly World world;
        readonly List<Feeling> moments = new List<Feeling>();
        double nextHabitAt;

        internal Feelings(World world) => this.world = world;

        bool Exist => world.IsPlaying && world.Traits.AreChosen;

        /// <summary>Ce qu'il ressent maintenant, le plus fort d'abord.</summary>
        public List<Feeling> Now
        {
            get
            {
                var all = new List<Feeling>();
                if (!Exist) return all;
                all.AddRange(moments);
                foreach (Emotion emotion in Emotion.All)
                    if (emotion.While != null && emotion.While(world)) all.Add(new Feeling { Emotion = emotion });
                all.Sort((a, b) => Math.Abs(PointsOf(b.Emotion)).CompareTo(Math.Abs(PointsOf(a.Emotion))));
                return all;
            }
        }

        public float PointsOf(Emotion emotion) => emotion.IsGood ? emotion.Points : emotion.Points * world.Traits.PainPoints * world.Dreams.PainPoints;

        /// <summary>Ce que les émotions ajoutent à l'humeur, ou lui retirent.</summary>
        public float Points
        {
            get
            {
                if (!Exist) return 0f;
                float points = 0f;
                foreach (Feeling moment in moments) points += PointsOf(moment.Emotion);
                foreach (Emotion emotion in Emotion.All)
                    if (emotion.While != null && emotion.While(world)) points += PointsOf(emotion);
                return points;
            }
        }

        public Spirit Spirit => !Exist ? Spirit.Normal : world.Player.Mood >= HappyFrom ? Spirit.High : world.Player.Mood < SadBelow ? Spirit.Low : Spirit.Normal;

        /// <summary>Vitesse d'apprentissage : l'humeur, puis les traits. Un têtu ne se laisse pas ralentir.</summary>
        public float LearningOf(Skill skill)
        {
            if (!world.Traits.AreChosen) return world.Dreams.Learning;
            float mood = Spirit == Spirit.High ? HappyLearning : Spirit == Spirit.Low && !world.Traits.Has("tetu") ? SadLearning : 1f;
            return mood * world.Traits.LearningOf(skill) * world.Dreams.Learning;
        }

        /// <summary>Prime de la journée de travail, en pour cent du salaire, fixée au départ.</summary>
        public int WorkBonus => !Exist ? 0 : (Spirit == Spirit.High ? HappyWork : 0) + (world.Traits.Has("travailleur") ? KeenWork : 0);

        // ---------------------------------------------------------------- Ce qui arrive

        /// <summary>Une émotion naît, ou repart pour toute sa durée. Hors ligne, rien.</summary>
        internal void Feel(string id)
        {
            if (!Exist) return;
            Emotion emotion = Emotion.Find(id);
            float minutes = emotion.Minutes * (emotion.IsGood ? world.Traits.JoyTime * world.Dreams.JoyTime : 1f);
            if (Wish.ByFeeling.TryGetValue(id, out string wish)) world.Inspire(wish);
            Feeling known = moments.Find(moment => moment.Emotion == emotion);
            if (known != null)
            {
                known.Left = Math.Max(known.Left, minutes);
                return;
            }
            if (moments.Count >= MaxMoments) moments.Remove(Weakest());
            moments.Add(new Feeling { Emotion = emotion, Left = minutes });
        }

        Feeling Weakest()
        {
            Feeling weakest = moments[0];
            foreach (Feeling moment in moments)
                if (moment.Left * Math.Abs(moment.Emotion.Points) < weakest.Left * Math.Abs(weakest.Emotion.Points)) weakest = moment;
            return weakest;
        }

        /// <summary>Une action annoncée par World.Report.</summary>
        internal void OnDeed(string deed)
        {
            if (!Exist) return;
            if (ByDeed.TryGetValue(deed, out string id)) Feel(id);
            if (id == "sortie" && world.Traits.Has("aventurier")) Feel("evasion");
            if (deed != Wish.Deeds.DayWorked) return;
            if (world.Traits.Has("travailleur")) Feel("journee");
            if (world.Traits.Has("paresseux")) Feel("vide");
        }

        /// <summary>Il a fini de se servir d'un meuble, et ça lui a fait du bien.</summary>
        internal void OnUsed(FurnitureDefinition definition)
        {
            switch (definition.Need)
            {
                case NeedType.Energy: Feel(definition.Width > 1 ? "grand_lit" : "repos"); break;
                case NeedType.Hygiene: Feel("frais"); break;
                case NeedType.Hunger:
                    if (definition.UsesGas) Feel("regale");
                    break;
                case NeedType.Fun:
                    if (world.Traits.Has("melomane") && definition.Kind == "radio") Feel("musique");
                    else if (world.Traits.Has("pantouflard") || world.Traits.Has("paresseux") && definition.Pose == UsePose.Sit) Feel("cocon");
                    break;
            }
        }

        /// <summary>Faux s'il vient déjà de se laisser aller à une habitude.</summary>
        internal bool TryStartHabit()
        {
            if (world.Clock.TotalMinutes < nextHabitAt) return false;
            nextHabitAt = world.Clock.TotalMinutes + HabitMinutes;
            return true;
        }

        /// <summary>Un pessimiste s'attendait déjà au pire.</summary>
        internal void Fail(string id)
        {
            if (!world.Traits.Has("pessimiste")) Feel(id);
        }

        internal void Tick(float minutes)
        {
            if (!Exist) return;
            for (int i = moments.Count - 1; i >= 0; i--)
                if ((moments[i].Left -= minutes) <= 0f) moments.RemoveAt(i);
        }

        internal void SaveTo(SaveData data)
        {
            foreach (Feeling moment in moments)
                data.feelings.Add(new SaveData.FeelingState { id = moment.Emotion.Id, minutes = moment.Left });
        }

        internal void LoadFrom(SaveData data)
        {
            moments.Clear();
            foreach (SaveData.FeelingState saved in data.feelings)
            {
                Emotion emotion = Emotion.Find(saved.id);
                if (emotion != null) moments.Add(new Feeling { Emotion = emotion, Left = saved.minutes });
            }
        }
    }
}
