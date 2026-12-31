using SimsBabi.Core;

namespace SimsBabi.Game
{
    /// <summary>Un petit jeu de scène ajouté par-dessus l'animation, tant que dure ce que l'on fait (voir BodyGesture).</summary>
    public enum Habit { None, Sleep, Doze, Relief, Strain, Wash, Soak, Cook, Type, Read, Pedal, Lift, Drum, Strum, Sway, Listen, Handle, Chop, Whisk, Flip, Pour, Shake, Pound, Season, Dive }

    /// <summary>Comment un personnage se sert d'un meuble : son animation, son jeu de scène et le bruit que l'on entend.</summary>
    public sealed class HomeAct
    {
        /// <summary>Animation, ou null pour garder celle du meuble : couché, assis, sur le tapis de course.</summary>
        public string Clip;
        public Habit Habit;

        /// <summary>Bruit continu, et force de 0 à 1.</summary>
        public string Sound;
        public float Volume = 0.5f;

        /// <summary>Bruit bref, une fois de temps en temps, puis un dernier en partant.</summary>
        public string Now, Last;
        public float Every = 9f;

        /// <summary>Geste qui revient de temps en temps, comme Now.</summary>
        public Core.Online.Gesture? Gesture;

        /// <summary>Il fait des longueurs dans le bassin.</summary>
        public bool IsSwimming;

        /// <summary>Il fredonne.</summary>
        public bool IsHumming;

        static readonly HomeAct Plain = new HomeAct();

        public static HomeAct Of(FurnitureUse use)
        {
            switch (use.Doing)
            {
                case "Fait pipi": return new HomeAct { Habit = Habit.Relief, Sound = "vie_pipi", Volume = 0.45f, Last = "vie_chasse" };
                case "Fait caca": return new HomeAct { Habit = Habit.Strain, Now = "vie_pet", Every = 7f, Last = "vie_chasse" };
                case "Dort": return new HomeAct { Habit = Habit.Sleep, Sound = "vie_ronfle", Volume = 0.28f };
                case "Fait la sieste": return new HomeAct { Habit = Habit.Sleep };
                case "Bronze": return new HomeAct { Habit = Habit.Sleep };
                case "Pique un somme": return new HomeAct { Habit = Habit.Doze, Sound = "vie_ronfle", Volume = 0.2f };
                case "Se douche": return new HomeAct { Habit = Habit.Wash, Sound = "vie_douche" };
                case "Chante sous la douche": return new HomeAct { Clip = "Dance", Habit = Habit.Wash, Sound = "vie_douche", Volume = 0.4f, IsHumming = true };
                case "Prend un bain":
                case "Se détend dans la mousse": return new HomeAct { Habit = Habit.Soak, Sound = "vie_nage", Volume = 0.25f };
                case "Se baigne": return new HomeAct { Clip = "Float", Sound = "vie_nage", Volume = 0.45f };
                case "Nage": return new HomeAct { Clip = "Swim", Sound = "vie_nage", Volume = 0.6f, IsSwimming = true };
                case "Regarde un match": return new HomeAct { Clip = "Arms", Gesture = Core.Online.Gesture.Clap, Every = 8f };
                case "Regarde la télé":
                case "Regarde un film": return new HomeAct { Clip = "Arms", Gesture = Core.Online.Gesture.Laugh, Every = 14f };
                case "Suit les nouvelles": return new HomeAct { Clip = "Arms", Habit = Habit.Listen };
                case "Danse le coupé-décalé": return new HomeAct { Clip = "Dance" };
                case "Écoute de la musique": return new HomeAct { Clip = "Idle", Habit = Habit.Sway };
                case "Travaille en ligne": return new HomeAct { Habit = Habit.Type, Sound = "vie_clavier" };
                case "Joue en ligne": return new HomeAct { Habit = Habit.Type, Sound = "vie_clavier", Gesture = Core.Online.Gesture.Anger, Every = 17f };
                case "Regarde des vidéos": return new HomeAct { Gesture = Core.Online.Gesture.Laugh, Every = 9f };
                case "Grignote":
                case "Mange un casse-croûte": return new HomeAct { Clip = "Eat", Now = "vie_mange", Every = 5f };
                case "Cuisine et mange":
                case "Fait un barbecue": return new HomeAct { Habit = Habit.Cook, Sound = "vie_cuisson" };
                case "Réchauffe un plat": return new HomeAct { Clip = "Interact" };
                case "Se lave les mains": return new HomeAct { Habit = Habit.Handle, Sound = "vie_douche", Volume = 0.25f };
                case "Lit un livre": return new HomeAct { Habit = Habit.Read };
                case "Pédale": return new HomeAct { Habit = Habit.Pedal };
                case "Fait du sport": return new HomeAct { Habit = Habit.Lift };
                case "Joue du djembé": return new HomeAct { Clip = "Idle", Habit = Habit.Drum };
                case "Joue de la guitare": return new HomeAct { Habit = Habit.Strum };
                case "Joue du piano": return new HomeAct { Habit = Habit.Type };
                case "Se balance": return new HomeAct { Habit = Habit.Sway };
                case "Joue à la console":
                case "Joue à l'awalé":
                case "Joue au baby-foot":
                case "Joue au ping-pong":
                case "Joue au billard": return new HomeAct { Habit = Habit.Handle };
                default: return Plain;
            }
        }
    }
}
