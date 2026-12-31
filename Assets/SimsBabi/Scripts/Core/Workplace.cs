using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>La tenue d'un métier. L'ordre voyage sur le réseau : on ajoute à la fin.</summary>
    public enum Uniform : byte
    {
        None, Police, Guard, Nurse, Doctor, Aide, Ambulance, Pharmacist, TownHall, Lawyer, Magistrate, Office, Teacher, Cashier, Cook, Mechanic, Gardener, Rider, Barber, Firefighter, Worker
    }

    /// <summary>Une petite tâche à faire à un endroit précis de son lieu de travail.</summary>
    public sealed class WorkTask
    {
        /// <summary>Les numéros des tâches suivent ceux des occupations de la prison dans le même champ.</summary>
        const byte First = 100;

        public string Id, Name, Icon, Result;
        public string[] Jobs;

        public bool IsFor(Job job) => job != null && Array.IndexOf(Jobs, job.Id) >= 0;

        static WorkTask Of(string id, string name, string icon, string result, params string[] jobs) => new WorkTask { Id = id, Name = name, Icon = icon, Result = result, Jobs = jobs };

        public static readonly IReadOnlyList<WorkTask> All = new[]
        {
            // Hôpital.
            Of("accueil_malade", "Accueillir un malade", "groupe", "Nom, âge, douleur : tout est noté.", "soignant", "infirmier", "sage_femme"),
            Of("tension", "Prendre la tension", "sante", "12/8. Il avait surtout peur du tensiomètre.", "soignant", "infirmier", "medecin", "sage_femme", "urgentiste"),
            Of("pansement", "Refaire un pansement", "sante", "Propre et bien serré.", "infirmier", "soignant", "sage_femme", "chirurgien"),
            Of("perfusion", "Vérifier une perfusion", "sante", "Le débit est bon.", "infirmier", "medecin", "urgentiste", "chirurgien"),
            Of("consultation", "Recevoir un patient", "sante", "Du repos, de l'eau, et moins de piment.", "medecin", "urgentiste", "chirurgien"),
            Of("radio", "Lire une radio", "loupe", "Rien de cassé.", "medecin", "urgentiste", "chirurgien"),
            Of("labo", "Analyser une prise de sang", "loupe", "Les résultats partent au médecin.", "medecin", "pharmacien"),
            Of("ordonnance", "Préparer une ordonnance", "papier", "Une boîte, trois fois par jour, après manger.", "pharmacien"),
            Of("reserve", "Ranger les médicaments", "colis", "Les plus anciens devant.", "pharmacien", "soignant"),
            Of("installer", "Installer un malade", "lit", "Bien calé, avec deux oreillers.", "ambulancier", "soignant", "sage_femme", "urgentiste"),
            Of("materiel", "Vérifier le matériel de secours", "ok", "Tout est là, même les ciseaux.", "ambulancier"),
            Of("transmission", "Passer les consignes", "message", "L'équipe suivante sait tout.", "ambulancier", "infirmier"),

            // Commissariat.
            Of("main_courante", "Remplir la main courante", "crayon", "Trois pages, et l'encre coule encore.", Job.PoliceId),
            Of("plainte", "Prendre une plainte", "papier", "Un coq volé, encore. C'est noté.", Job.PoliceId),
            Of("cellules", "Vérifier les cellules", "cadenas", "Tout le monde est là, et tout va bien.", Job.PoliceId),
            Of("rapport", "Taper un rapport", "bureau", "Avec deux doigts, mais sans faute.", Job.PoliceId),

            // Mairie.
            Of("extrait", "Établir un extrait de naissance", "papier", "Tamponné, signé, délivré.", "etat_civil"),
            Of("signature", "Légaliser une signature", "crayon", "La signature est bien la sienne.", "etat_civil"),
            Of("registre", "Tenir les registres", "papier", "Deux naissances et un mariage de plus.", "etat_civil"),
            Of("guichet", "Orienter le public", "groupe", "Guichet deux, au fond à droite.", "etat_civil"),
            Of("salle_mariage", "Préparer la salle des mariages", "coeur", "Les chaises sont droites, les fleurs aussi.", "etat_civil"),

            // Tribunal.
            Of("plaider", "Plaider un dossier", "message", "La salle a écouté jusqu'au bout.", "avocat"),
            Of("client", "Recevoir un client", "groupe", "On a une chance. Une petite.", "avocat", "juriste", "notaire"),
            Of("audience", "Tenir l'audience", "bureau", "Affaire suivante !", "magistrat"),
            Of("jugement", "Rédiger un jugement", "crayon", "Motivé, daté, signé.", "magistrat"),
            Of("dossier", "Étudier un dossier", "papier", "La pièce 14 change tout.", "avocat", "magistrat", "juriste", "clerc", "notaire", "huissier"),
            Of("archives", "Classer les archives", "colis", "Rangé par année, enfin.", "juriste", "clerc", "notaire", "huissier"),
            Of("acte", "Copier un acte", "papier", "Conforme à l'original.", "clerc", "juriste", "notaire", "huissier"),
            Of("ronde", "Faire une ronde", "police", "Rien à signaler.", "gardien"),
            Of("entree", "Surveiller l'entrée", "loupe", "Chacun a montré son sac.", "gardien"),
            Of("sieges", "Vérifier la salle", "ok", "Un parapluie oublié, c'est tout.", "gardien"),

            // Université.
            Of("cours", "Donner un cours", "etudes", "Personne n'a dormi. Presque personne.", "professeur"),
            Of("copies", "Corriger des copies", "crayon", "De belles idées, et quelques inventions.", "professeur", "chercheur"),
            Of("tableau", "Expliquer au tableau", "etudes", "Tout le monde a compris au troisième essai.", "professeur"),
            Of("programme", "Tester un programme", "bureau", "Ça marche. Il ne faut plus y toucher.", "chercheur"),
            Of("bibliotheque", "Chercher un livre", "etudes", "Il était rangé à l'envers.", "professeur", "chercheur"),
        };

        public static WorkTask Find(string id)
        {
            foreach (WorkTask task in All)
                if (task.Id == id) return task;
            return null;
        }

        public byte Number
        {
            get
            {
                for (int i = 0; i < All.Count; i++)
                    if (All[i] == this) return (byte)(First + i);
                return 0;
            }
        }

        public static WorkTask At(byte number) => number >= First && number < First + All.Count ? All[number - First] : null;
    }

    /// <summary>
    /// Un lieu où l'on va travailler en personne. Le salaire tombe toujours seul : y aller ajoute une prime par tâche.
    /// Chaque commune a le sien, avec le même intérieur : « hopital-treichville ». Le commissariat existait déjà et garde ses propres portes.
    /// </summary>
    public sealed class Workplace
    {
        public const int TasksPerDay = 8, BonusPerTask = 20;
        public const string Station = "commissariat";

        public string Id, Name, Icon;

        /// <summary>Pour écrire « Va à l'hôpital ».</summary>
        public string At;

        public static readonly IReadOnlyList<Workplace> All = new[]
        {
            new Workplace { Id = "hopital", Name = "Hôpital", Icon = "sante", At = "à l'hôpital" },
            new Workplace { Id = Station, Name = "Commissariat", Icon = "police", At = "au commissariat" },
            new Workplace { Id = "mairie", Name = "Mairie", Icon = "papier", At = "à la mairie" },
            new Workplace { Id = "tribunal", Name = "Tribunal", Icon = "bureau", At = "au tribunal" },
            new Workplace { Id = "universite", Name = "Université", Icon = "etudes", At = "à l'université" },
        };

        static readonly Dictionary<string, string> PlaceOfJob = new Dictionary<string, string>
        {
            { "ambulancier", "hopital" }, { "soignant", "hopital" }, { "infirmier", "hopital" }, { "pharmacien", "hopital" }, { "medecin", "hopital" },
            { "sage_femme", "hopital" }, { "urgentiste", "hopital" }, { "chirurgien", "hopital" }, { "notaire", "tribunal" }, { "huissier", "tribunal" },
            { Job.PoliceId, Station }, { "etat_civil", "mairie" },
            { "juriste", "tribunal" }, { "clerc", "tribunal" }, { "avocat", "tribunal" }, { "magistrat", "tribunal" }, { "gardien", "tribunal" },
            { "professeur", "universite" }, { "chercheur", "universite" },
        };

        /// <summary>Là où ce métier s'exerce en personne, ou null s'il n'a pas encore son lieu.</summary>
        public static Workplace Of(Job job) => job != null && PlaceOfJob.TryGetValue(job.Id, out string id) ? Find(id) : null;

        public static Workplace Find(string id)
        {
            foreach (Workplace place in All)
                if (place.Id == id) return place;
            return null;
        }

        public string PlanIn(string communeId) => Id + "-" + communeId;

        /// <summary>Le lieu dont ce plan est l'intérieur, ou null.</summary>
        public static Workplace Inside(string planId)
        {
            foreach (Workplace place in All)
                if (planId.Length > place.Id.Length && planId[place.Id.Length] == '-' && planId.StartsWith(place.Id, StringComparison.Ordinal)) return place;
            return null;
        }

        /// <summary>La commune autour de cet intérieur.</summary>
        public string CommuneOf(string planId) => planId.Substring(Id.Length + 1);

        /// <summary>La tenue de ce métier, ou None.</summary>
        public static Uniform UniformOf(Job job)
        {
            switch (job?.Id)
            {
                case Job.PoliceId: return Uniform.Police;
                case "gardien": return Uniform.Guard;
                case "infirmier": case "sage_femme": return Uniform.Nurse;
                case "medecin": case "urgentiste": case "chirurgien": return Uniform.Doctor;
                case "soignant": return Uniform.Aide;
                case "ambulancier": return Uniform.Ambulance;
                case "pharmacien": return Uniform.Pharmacist;
                case "etat_civil": return Uniform.TownHall;
                case "avocat": return Uniform.Lawyer;
                case "magistrat": return Uniform.Magistrate;
                case "notaire": case "huissier": case "agent_immo": case "architecte": case "transitaire": case "journaliste": case "juriste": case "clerc": case "comptable": case "controleur": case "banque": case "directeur": return Uniform.Office;
                case "instituteur": case "college": case "enseignant": case "proviseur": case "professeur": case "animateur": return Uniform.Teacher;
                case "caisse": return Uniform.Cashier;
                case "garba": case "cuisinier": case "chef": return Uniform.Cook;
                case "mecanicien": case "frigoriste": case "atelier": return Uniform.Mechanic;
                case "jardinier": case "maraicher": return Uniform.Gardener;
                case "livreur": return Uniform.Rider;
                case "coiffure": return Uniform.Barber;
                case Job.FireId: return Uniform.Firefighter;
                case "chantier": case "electricien": case "telecom": case "plombier": case "eboueur": case "docker": case "cariste": case "chef_gare": case "soudeur": case "vulcanisateur": return Uniform.Worker;
                default: return Uniform.None;
            }
        }
    }

    /// <summary>Son poste, vu par celui qui travaille sur place.</summary>
    public sealed class ShiftState
    {
        public bool IsOn, WearsUniform;

        /// <summary>Ce qu'il y a à faire maintenant, ou null une fois la part du jour faite.</summary>
        public WorkTask Task;
        public byte Done;

        public int Bonus => Done * Workplace.BonusPerTask;

        public void Write(Online.PacketWriter packet) => packet.Add((byte)((IsOn ? 1 : 0) | (WearsUniform ? 2 : 0))).Add(Task?.Id ?? "").Add(Done);

        public static ShiftState Read(Online.PacketReader packet)
        {
            byte flags = packet.Byte();
            return new ShiftState { IsOn = (flags & 1) != 0, WearsUniform = (flags & 2) != 0, Task = WorkTask.Find(packet.Text()), Done = packet.Byte() };
        }
    }
}
