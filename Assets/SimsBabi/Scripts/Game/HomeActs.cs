using SimsBabi.Core;

namespace SimsBabi.Game
{
    /// <summary>Un petit jeu de scène ajouté par-dessus l'animation, tant que dure ce que l'on fait (voir BodyGesture).</summary>
    public enum Habit { None, Sleep, Doze, Relief, Strain, Wash, Soak, Cook, Type, Read, Pedal, Lift, Drum, Strum, Sway, Listen, Handle, Chop, Whisk, Flip, Pour, Shake, Pound, Season, Dive, Dine, Sip, Feed, Admire, Water, Groom, Wipe, Iron, Write, Breeze, Tidy, Meditate, Shadow, Screw, Lick, Browse, Spin, Serve, Carry, Scrub }

    /// <summary>Comment un personnage se sert d'un meuble : son animation, son jeu de scène et le bruit que l'on entend.</summary>
    public sealed class HomeAct
    {
        /// <summary>Animation, ou null pour garder celle du meuble : couché, assis, sur le tapis de course.</summary>
        public string Clip;
        public Habit Habit;

        /// <summary>Il tient quelque chose en main, ou le pose devant lui (voir CookTools).</summary>
        public bool HasTools;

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
                case "Travaille en ligne":
                case "Écrit son scénario":
                case "Écrit son sketch":
                case "Écrit son livre": return new HomeAct { Habit = Habit.Type, Sound = "vie_clavier" };
                case "Joue en ligne": return new HomeAct { Habit = Habit.Type, Sound = "vie_clavier", Gesture = Core.Online.Gesture.Anger, Every = 17f };
                case "Regarde des vidéos": return new HomeAct { Gesture = Core.Online.Gesture.Laugh, Every = 9f };
                case "Grignote":
                case "Mange un casse-croûte": return new HomeAct { Clip = "Eat", Now = "vie_mange", Every = 5f };
                case "Cuisine et mange":
                case "Fait un barbecue": return new HomeAct { Habit = Habit.Cook, Sound = "vie_cuisson" };
                case "Réchauffe un plat": return new HomeAct { Clip = "Interact" };
                case "Se lave les mains": return new HomeAct { Habit = Habit.Handle, Sound = "vie_douche", Volume = 0.25f };
                case "Mange à table": return new HomeAct { Habit = Habit.Dine, HasTools = true, Now = "vie_mange", Every = 5f };
                case "Mange son plat": return new HomeAct { Habit = Habit.Dine, HasTools = true, Now = "vie_mange", Every = 4f };
                case "Est à table": return new HomeAct { Habit = Habit.Listen, Gesture = Core.Online.Gesture.Laugh, Every = 13f };
                case "Boit un café":
                case "Boit un verre": return new HomeAct { Habit = Habit.Sip, HasTools = true };
                case "Mange une glace": return new HomeAct { Habit = Habit.Lick, HasTools = true };
                case "Dessine": return new HomeAct { Habit = Habit.Write, HasTools = true };
                case "Écrit au tableau": return new HomeAct { Habit = Habit.Write, HasTools = true };
                case "Feuillette un magazine":
                case "Lit sous la lampe": return new HomeAct { Habit = Habit.Browse, HasTools = true };
                case "Nourrit les poissons": return new HomeAct { Habit = Habit.Feed, HasTools = true };
                case "Regarde les poissons":
                case "Écoute l'eau":
                case "Regarde dehors":
                case "Admire": return new HomeAct { Habit = Habit.Admire };
                case "Arrose les plantes": return new HomeAct { Habit = Habit.Water, HasTools = true, Sound = "vie_douche", Volume = 0.14f };
                case "Parle à sa plante": return new HomeAct { Clip = "Talk", Habit = Habit.Listen };
                case "Fait la poussière": return new HomeAct { Habit = Habit.Wipe, HasTools = true };
                case "Revit le match": return new HomeAct { Habit = Habit.Admire, Gesture = Core.Online.Gesture.Clap, Every = 6f };
                case "Danse sous le néon": return new HomeAct { Clip = "Dance" };
                case "Se coiffe": return new HomeAct { Habit = Habit.Groom, HasTools = true };
                case "Essaie des tenues": return new HomeAct { Habit = Habit.Spin };
                case "Se motive devant la glace": return new HomeAct { Clip = "Talk", Gesture = Core.Online.Gesture.Clap, Every = 7f };
                case "Chante une berceuse": return new HomeAct { Habit = Habit.Sway, IsHumming = true };
                case "Médite": return new HomeAct { Habit = Habit.Meditate };
                case "Fait tourner la mappemonde":
                case "Choisit des épices":
                case "Joue avec les jouets": return new HomeAct { Habit = Habit.Handle };
                case "Range":
                case "Remplit la machine":
                case "Imprime": return new HomeAct { Habit = Habit.Tidy };
                case "Prépare un jus": return new HomeAct { Habit = Habit.Chop, HasTools = true };
                case "Fait la vaisselle": return new HomeAct { Habit = Habit.Scrub, HasTools = true, Sound = "vie_douche", Volume = 0.25f };
                case "Repasse": return new HomeAct { Habit = Habit.Iron, HasTools = true };
                case "Se sèche": return new HomeAct { Habit = Habit.Wash };
                case "Se rafraîchit": return new HomeAct { Habit = Habit.Breeze };
                case "Parle dans le ventilateur": return new HomeAct { Clip = "Talk", Gesture = Core.Online.Gesture.Laugh, Every = 6f };
                case "Règle l'appareil":
                case "Règle l'horloge": return new HomeAct { Habit = Habit.Screw };
                case "Change l'ampoule": return new HomeAct { Habit = Habit.Screw, HasTools = true };
                case "Fait des ombres chinoises": return new HomeAct { Habit = Habit.Shadow };
                case "Peint": return new HomeAct { Habit = Habit.Write, HasTools = true };
                case "Relit son livre": return new HomeAct { Habit = Habit.Type, Sound = "vie_clavier", Volume = 0.2f };
                case "Monte son film": return new HomeAct { Habit = Habit.Type, Sound = "vie_clavier", Volume = 0.3f };
                case "Répète son sketch": return new HomeAct { Gesture = Core.Online.Gesture.Laugh, Every = 6f };
                case "Chante au micro": return new HomeAct { Clip = "Talk", Habit = Habit.Sway, IsHumming = true };
                case "Mixe sa chanson": return new HomeAct { Habit = Habit.Handle, Gesture = Core.Online.Gesture.Clap, Every = 13f };
                case "Mixe à l'ordinateur": return new HomeAct { Habit = Habit.Type, Sound = "vie_clavier", Volume = 0.2f, Gesture = Core.Online.Gesture.Clap, Every = 13f };
                case "Compose une instru": return new HomeAct { Habit = Habit.Drum, Gesture = Core.Online.Gesture.Dance, Every = 15f };
                case "Prend des selfies": return new HomeAct { Habit = Habit.Groom, Gesture = Core.Online.Gesture.Wave, Every = 6f };
                case "Se filme": return new HomeAct { Clip = "Talk", Gesture = Core.Online.Gesture.Wave, Every = 8f };
                case "Monte sa vidéo": return new HomeAct { Habit = Habit.Browse };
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
