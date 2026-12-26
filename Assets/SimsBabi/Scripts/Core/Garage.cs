using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Un modèle de voiture : son prix, ses places et sa façon de rouler.</summary>
    public sealed class CarModel
    {
        public string Id, Name;

        /// <summary>Fichier de Resources/Modeles.</summary>
        public string File;
        public int Price, Seats;

        /// <summary>En mètres par seconde, puis en mètres par seconde carrée.</summary>
        public float TopSpeed, Acceleration;

        /// <summary>Réservoir en litres, et kilomètres par litre.</summary>
        public float Tank, KilometersPerLitre;

        /// <summary>Carrosserie, en mètres depuis le centre.</summary>
        public float HalfWidth, HalfLength;

        public int KilometersPerHour => (int)Math.Round(TopSpeed * 3.6f);

        public static readonly IReadOnlyList<CarModel> All = new[]
        {
            new CarModel
            {
                Id = "expresso", Name = "Soussouki Expresso", File = "expresso", Price = 750000, Seats = 4, TopSpeed = 13f, Acceleration = 3.2f,
                Tank = 35f, KilometersPerLitre = 2f, HalfWidth = 0.77f, HalfLength = 1.78f
            },
            new CarModel
            {
                Id = "desire", Name = "Soussouki Désiré", File = "desire", Price = 1200000, Seats = 4, TopSpeed = 15f, Acceleration = 3.8f,
                Tank = 37f, KilometersPerLitre = 1.9f, HalfWidth = 0.87f, HalfLength = 1.99f
            },
            new CarModel
            {
                Id = "karite", Name = "Tontonya Karité", File = "karite", Price = 2000000, Seats = 4, TopSpeed = 17f, Acceleration = 4.6f,
                Tank = 50f, KilometersPerLitre = 1.6f, HalfWidth = 0.89f, HalfLength = 2.28f
            },
        };

        public static CarModel Find(string id)
        {
            foreach (CarModel model in All)
                if (model.Id == id) return model;
            return null;
        }
    }

    /// <summary>Une question de l'examen. La bonne réponse est la première ; l'écran les mélange.</summary>
    public sealed class RoadQuestion
    {
        public readonly string Text;
        readonly string[] answers;

        RoadQuestion(string text, params string[] choices)
        {
            Text = text;
            answers = choices;
        }

        public const int Choices = 3;

        /// <param name="shuffle">Décalage propre à chaque examen.</param>
        public string Answer(int choice, int shuffle) => answers[(choice + shuffle) % Choices];
        public static bool IsRight(int choice, int shuffle) => (choice + shuffle) % Choices == 0;

        public static readonly IReadOnlyList<RoadQuestion> All = new[]
        {
            new RoadQuestion("Le feu passe à l'orange devant toi.", "Je m'arrête si je peux", "J'accélère", "Je klaxonne et je passe"),
            new RoadQuestion("Un piéton attend au passage clouté.", "Je le laisse traverser", "Je passe devant lui", "Je klaxonne"),
            new RoadQuestion("Ton téléphone sonne au volant.", "Je rappelle une fois garé", "Je réponds vite", "Je lis le message"),
            new RoadQuestion("Qui met la ceinture ?", "Tout le monde à bord", "Le conducteur seulement", "Ceux de devant"),
            new RoadQuestion("Carrefour sans feu ni panneau.", "Priorité à droite", "Le plus rapide passe", "Le plus gros passe"),
            new RoadQuestion("Tu arrives à un rond-point.", "Je cède à ceux qui y sont", "Je passe en premier", "Je m'arrête au milieu"),
            new RoadQuestion("Une ambulance arrive, sirène allumée.", "Je me range pour la laisser", "Je la suis de près", "Je garde ma place"),
            new RoadQuestion("Un gbaka s'arrête d'un coup devant toi.", "J'avais gardé mes distances", "Je le double sans regarder", "Je le pousse"),
            new RoadQuestion("Il pleut fort sur la chaussée.", "Je ralentis", "Je roule comme d'habitude", "Je freine d'un coup sec"),
            new RoadQuestion("La nuit tombe.", "J'allume mes feux", "J'attends qu'il fasse noir", "Je roule sans feux"),
            new RoadQuestion("Vitesse maximale en ville, dans ce jeu.", "40 km/h", "70 km/h", "90 km/h"),
            new RoadQuestion("Ligne continue au milieu de la route.", "Je ne la franchis pas", "Je double quand même", "Je roule dessus"),
        };
    }

    /// <summary>Le permis et la voiture du joueur : achat, essence, usure, peinture. La conduite elle-même est dans Drive.</summary>
    public sealed class Garage
    {
        public const int ExamPrice = 25000, ExamQuestions = 5, MaxMistakes = 1;
        public const int PaintPrice = 25000, ResalePercent = 70, ColorCount = 6;
        /// <summary>Prix du litre à la pompe, puis en bidon au bord de la route.</summary>
        public const int FuelPrice = 820, CanPrice = 1000;
        public const int RepairPrice = 1200;

        /// <summary>Limite en ville, et l'amende de celui qui la dépasse devant un policier.</summary>
        public const int SpeedLimit = 40, SpeedingFine = 10000;

        public const float MaxWear = 100f, WornOut = 70f;
        const float KilometersPerWear = 2f, WearPerShock = 0.6f, HarmlessShock = 2.5f;

        readonly World world;
        int examSeed;

        public Garage(World owner) => world = owner;

        public bool HasLicence { get; private set; }

        /// <summary>Question en cours, de 1 à ExamQuestions, ou 0 hors examen.</summary>
        public int ExamStep { get; private set; }
        public int Mistakes { get; private set; }

        /// <summary>La voiture du joueur, ou null.</summary>
        public CarModel Car { get; private set; }
        public int Color { get; private set; }

        /// <summary>Litres dans le réservoir.</summary>
        public float Fuel { get; private set; }

        /// <summary>De 0 (comme neuve) à MaxWear (en panne).</summary>
        public float Wear { get; private set; }
        public float Kilometers { get; private set; }

        /// <summary>Les amis peuvent prendre le volant.</summary>
        public bool IsLent { get; private set; }

        public bool IsBroken => Wear >= MaxWear;
        public bool CanRun => Car != null && Fuel > 0f && !IsBroken;

        // ---------------------------------------------------------------- Permis

        public RoadQuestion Question => ExamStep > 0 ? RoadQuestion.All[(examSeed + (ExamStep - 1) * 5) % RoadQuestion.All.Count] : null;

        /// <summary>Décalage des réponses affichées.</summary>
        public int Shuffle => examSeed / RoadQuestion.All.Count + ExamStep;

        public bool StartExam()
        {
            if (HasLicence || ExamStep > 0) return false;
            if (!world.TryPay(ExamPrice, "Auto-école"))
            {
                world.Notify($"L'examen coûte {Francs.Of(ExamPrice)}.");
                return false;
            }
            examSeed = world.Random.Next(1000);
            ExamStep = 1;
            Mistakes = 0;
            return true;
        }

        /// <param name="step">Question à laquelle on répond : un double appui ne compte qu'une fois.</param>
        public void Answer(int step, int choice)
        {
            if (ExamStep == 0 || step != ExamStep) return;
            if (!RoadQuestion.IsRight(choice, Shuffle)) Mistakes++;
            if (Mistakes > MaxMistakes)
            {
                ExamStep = 0;
                world.Notify("Trop d'erreurs. Tu peux repasser l'examen.");
                return;
            }
            if (ExamStep++ < ExamQuestions) return;
            ExamStep = 0;
            HasLicence = true;
            world.Notify("Permis obtenu ! Tu peux conduire.");
        }

        // ---------------------------------------------------------------- Achat et entretien

        /// <summary>Renvoie null si l'achat est possible, sinon la raison.</summary>
        public string WhyCannotBuy(CarModel model)
        {
            if (!HasLicence) return "Il faut le permis";
            if (Car != null) return "Vends d'abord ta voiture";
            int missing = model.Price - (world.Funds - world.DirtyMoney);
            if (missing <= 0) return null;
            return missing <= world.DirtyMoney ? "Le vendeur refuse l'argent sans origine connue" : $"Il manque {Francs.Of(missing)}";
        }

        public bool Buy(CarModel model, int color)
        {
            string problem = WhyCannotBuy(model);
            if (problem != null)
            {
                world.Notify(problem + ".");
                return false;
            }
            world.PayClean(model.Price, model.Name);
            Car = model;
            Color = Clamp(color);
            Fuel = model.Tank / 2f;
            Wear = 20f;
            Kilometers = 0f;
            IsLent = false;
            world.Notify("La voiture est à toi ! Elle t'attend dans la rue.");
            return true;
        }

        public int Resale => Car == null ? 0 : (int)(Car.Price * (long)ResalePercent / 100 * (1f - Wear / 200f) / 1000f) * 1000;

        public bool Sell()
        {
            if (Car == null) return false;
            int resale = Resale;
            world.Earn(resale);
            Car = null;
            world.Notify($"Voiture vendue : {Francs.Of(resale)}.");
            return true;
        }

        public int RefuelPrice(bool isAtStation) => Car == null ? 0 : (int)Math.Ceiling(Car.Tank - Fuel) * (isAtStation ? FuelPrice : CanPrice);

        /// <summary>Fait le plein, ou ce que l'argent permet.</summary>
        public bool Refuel(bool isAtStation)
        {
            if (Car == null) return false;
            int price = isAtStation ? FuelPrice : CanPrice;
            int litres = Math.Min((int)Math.Ceiling(Car.Tank - Fuel), world.Funds / price);
            if (litres <= 0)
            {
                world.Notify(Fuel >= Car.Tank ? "Le réservoir est déjà plein." : "Pas assez d'argent pour un litre.");
                return false;
            }
            world.TryPay(litres * price, "Essence");
            Fuel = Math.Min(Car.Tank, Fuel + litres);
            world.Notify($"{litres} litres, {Francs.Of(litres * price)}.");
            return true;
        }

        public int RepairCost => (int)Math.Ceiling(Wear) * RepairPrice;

        public bool Repair()
        {
            if (Car == null || Wear < 1f) return false;
            if (!world.TryPay(RepairCost, "Garage"))
            {
                world.Notify($"La réparation coûte {Francs.Of(RepairCost)}.");
                return false;
            }
            Wear = 0f;
            world.Notify("Voiture réparée, elle tourne comme une neuve.");
            return true;
        }

        public bool Paint(int color)
        {
            if (Car == null || Clamp(color) == Color) return false;
            if (!world.TryPay(PaintPrice, "Peinture"))
            {
                world.Notify($"La peinture coûte {Francs.Of(PaintPrice)}.");
                return false;
            }
            Color = Clamp(color);
            return true;
        }

        public void Lend(bool isLent) => IsLent = isLent && Car != null;

        static int Clamp(int color) => Math.Max(0, Math.Min(ColorCount - 1, color));

        // ---------------------------------------------------------------- Sur la route

        /// <summary>Le serveur compte la route faite.</summary>
        /// <param name="shock">Vitesse du dernier choc, ou 0.</param>
        public void Roll(float meters, float shock)
        {
            if (Car == null) return;
            bool wasRunning = CanRun, wasTired = Wear >= WornOut;
            float kilometers = meters / 1000f;
            Kilometers += kilometers;
            Fuel = Math.Max(0f, Fuel - kilometers / Car.KilometersPerLitre);
            Wear = Math.Min(MaxWear, Wear + kilometers / KilometersPerWear + Math.Max(0f, shock - HarmlessShock) * WearPerShock);
            if (wasRunning && !CanRun) world.Notify(IsBroken ? "Panne ! Fais réparer la voiture." : "Panne sèche ! Achète un bidon d'essence.");
            else if (!wasTired && Wear >= WornOut) world.Notify("La voiture fatigue. Passe au garage avant la panne.");
        }

        /// <summary>L'amende se paie tout de suite, ou s'ajoute aux factures.</summary>
        public void Fine()
        {
            world.PayFine(SpeedingFine);
            world.Notify($"Contrôle de vitesse : plus de {SpeedLimit} km/h. {Francs.Of(SpeedingFine)} d'amende.");
        }

        internal void SaveTo(SaveData data) => data.garage = new SaveData.GarageState
        {
            hasLicence = HasLicence, examStep = ExamStep, mistakes = Mistakes, examSeed = examSeed, car = Car?.Id ?? "", color = Color, fuel = Fuel, wear = Wear,
            kilometers = Kilometers, isLent = IsLent
        };

        internal void LoadFrom(SaveData data)
        {
            SaveData.GarageState saved = data.garage ?? new SaveData.GarageState();
            HasLicence = saved.hasLicence;
            ExamStep = saved.examStep;
            Mistakes = saved.mistakes;
            examSeed = saved.examSeed;
            Car = CarModel.Find(saved.car);
            Color = Clamp(saved.color);
            Fuel = saved.fuel;
            Wear = saved.wear;
            Kilometers = saved.kilometers;
            IsLent = saved.isLent;
        }
    }
}
