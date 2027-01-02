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
        /// <summary>Prix neuve, puis d'occasion, relevés à Abidjan (voir Docs/PRIX_VEHICULES.md).</summary>
        public int Price, UsedPrice, Seats;

        /// <summary>Places du coffre, dans la même unité que le sac : une citadine en a une trentaine, une sportive presque rien.</summary>
        public int Trunk => IsPassing ? 0 : IsMoto ? 6 : IsLow ? 8 : (int)(HalfLength * 4f) * 4;

        /// <summary>Une moto : une seule place, et un coffre pour livrer avec UriDeliver.</summary>
        public bool IsMoto;
        /// <summary>Une voiture de la circulation, qui ne se vend pas.</summary>
        public bool IsPassing => Price == 0 && UsedPrice == 0;

        /// <summary>Une voiture de prestige : neuve ou louée, et seulement dans UriMotor.</summary>
        public bool IsPrestige;

        /// <summary>Un toit de sportive : on s'y assoit couché en arrière.</summary>
        public bool IsLow => IsPrestige && Seats == 2;

        /// <summary>Nombre de peintures.</summary>
        public int Colors = Garage.ColorCount;
        public bool IsPolice => this == Police;
        public string Noun => IsMoto ? "moto" : "voiture";

        /// <summary>Véhicule de travail : le gbaka et le woro-woro font des lignes. Places = passagers payants.</summary>
        public Service Line;
        public int Places;
        public bool IsWork => Fares.IsStreet(Line);

        /// <summary>Location pour une journée de jeu, ou 0 si personne ne la loue.</summary>
        public int RentPrice;
        public int PriceOf(bool isUsed) => isUsed ? UsedPrice : Price;

        /// <summary>En mètres par seconde, puis en mètres par seconde carrée.</summary>
        public float TopSpeed, Acceleration;

        /// <summary>Réservoir en litres, et kilomètres par litre.</summary>
        public float Tank, KilometersPerLitre;

        /// <summary>Roule au gasoil.</summary>
        public bool IsDiesel;

        /// <summary>Carrosserie, en mètres depuis le centre.</summary>
        public float HalfWidth, HalfLength;

        public int KilometersPerHour => (int)Math.Round(TopSpeed * 3.6f);

        /// <summary>Les motos en dernier : le jeu prend les premières voitures pour ses chauffeurs.</summary>
        public static readonly IReadOnlyList<CarModel> All = new[]
        {
            new CarModel
            {
                Id = "expresso", Name = "Soussouki Expresso", File = "expresso", Price = 8500000, UsedPrice = 4500000, RentPrice = 8000, Seats = 5, TopSpeed = 13f, Acceleration = 3.2f,
                Tank = 35f, KilometersPerLitre = 2f, HalfWidth = 0.77f, HalfLength = 1.78f
            },
            new CarModel
            {
                Id = "desire", Name = "Soussouki Désiré", File = "desire", Price = 10000000, UsedPrice = 5000000, RentPrice = 10000, Seats = 5, TopSpeed = 15f, Acceleration = 3.8f,
                Tank = 37f, KilometersPerLitre = 1.9f, HalfWidth = 0.87f, HalfLength = 1.99f
            },
            new CarModel
            {
                Id = "karite", Name = "Tontonya Karité", File = "karite", Price = 16500000, UsedPrice = 6500000, RentPrice = 16000, Seats = 5, TopSpeed = 17f, Acceleration = 4.6f,
                Tank = 50f, KilometersPerLitre = 1.6f, HalfWidth = 0.89f, HalfLength = 2.28f
            },
            new CarModel
            {
                Id = "cryptonne", Name = "Yamadja Cryptonne", File = "cryptonne", Price = 750000, UsedPrice = 350000, RentPrice = 3000, IsMoto = true, Seats = 1,
                TopSpeed = 14f, Acceleration = 4.2f, Tank = 4f, KilometersPerLitre = 5f, HalfWidth = 0.37f, HalfLength = 0.98f
            },
            // Un woro-woro ne se trouve que d'occasion. La location, c'est la recette que l'on doit au propriétaire.
            new CarModel
            {
                Id = "ligne_woro", Name = "Woro-woro", File = "woro", UsedPrice = 2000000, RentPrice = 9000, Seats = 4, Line = Service.WoroWoro, Places = 4,
                TopSpeed = 14f, Acceleration = 3.4f, Tank = 40f, KilometersPerLitre = 1.7f, HalfWidth = 1f, HalfLength = 2.19f
            },
            new CarModel
            {
                Id = "ligne_gbaka", Name = "Gbaka", File = "gbaka", IsDiesel = true, Price = 22000000, UsedPrice = 8000000, RentPrice = 20000, Seats = 4, Line = Service.Gbaka, Places = 18,
                TopSpeed = 13f, Acceleration = 2.6f, Tank = 70f, KilometersPerLitre = 1.1f, HalfWidth = 1.22f, HalfLength = 2.77f
            },
        };

        /// <summary>La gamme d'UriMotor, de la moins chère à la plus chère. Prix validés par le créateur.</summary>
        public static readonly CarModel[] Prestige =
        {
            Luxury("neufsansonze", "Porchiche Neuf-Sans-Onze", 85000000, 250000, 2, 20f, 6.4f, 64f, 1.4f, 0.95f, 2.265f, 7),
            Luxury("classegbe", "Mercidès Classe Gbê", 110000000, 350000, 5, 18f, 5.2f, 90f, 0.9f, 1.075f, 2.41f, 7),
            Luxury("bientaillee", "Bentlente Bien-Taillée", 135000000, 400000, 5, 19f, 5.6f, 85f, 0.9f, 1.005f, 2.565f, 7),
            Luxury("dbrouille", "Astique-Matin Dé-Brouille", 150000000, 450000, 2, 20f, 6.2f, 78f, 1.1f, 0.98f, 2.37f, 7),
            Luxury("septvains", "McLarmes Sept-Vains", 180000000, 550000, 2, 21f, 7f, 72f, 1.1f, 0.99f, 2.215f, 7),
            Luxury("testarouillee", "Ferraille Testa-Rouillée", 210000000, 650000, 2, 21f, 7f, 78f, 1f, 1.01f, 2.27f, 7),
            Luxury("fantoche", "Roule-Roi Fantoche", 330000000, 1000000, 5, 18.5f, 5f, 90f, 0.8f, 1.005f, 2.815f, 6),
            Luxury("aventadort", "Lembourbini Aventa-Dort", 340000000, 1000000, 2, 22f, 7.4f, 85f, 0.8f, 1.05f, 2.33f, 8),
        };

        static CarModel Luxury(string file, string name, int price, int rent, int seats, float topSpeed, float acceleration, float tank, float kilometersPerLitre,
            float halfWidth, float halfLength, int colors) => new CarModel
        {
            Id = file, Name = name, File = file, Price = price, RentPrice = rent, Seats = seats, TopSpeed = topSpeed, Acceleration = acceleration, Tank = tank,
            KilometersPerLitre = kilometersPerLitre, HalfWidth = halfWidth, HalfLength = halfLength, Colors = colors, IsPrestige = true
        };

        /// <summary>La circulation, qui ne se vend pas.</summary>
        public static readonly CarModel[] Street =
        {
            Passing("gbaka", "Gbaka", 1.22f, 2.77f), Passing("gbaka_b", "Gbaka", 1.22f, 2.77f), Passing("taxi", "Taxi", 1f, 2.19f),
            Passing("woro", "Woro-woro", 1f, 2.19f),
        };

        /// <summary>La voiture de police.</summary>
        public static readonly CarModel Police = Passing("pasjero", "Patrouille de police", 0.95f, 2.4f, 4);

        /// <summary>L'ambulance, conduite par un soignant en service. Comme la patrouille, elle ne se vend pas.</summary>
        public static readonly CarModel Ambulance = Passing("ambulance", "Ambulance", 1f, 2.75f, 4);

        /// <summary>La dépanneuse du mécanicien, sortie comme une voiture de service.</summary>
        public static readonly CarModel TowTruck = Passing("depanneuse", "Dépanneuse", 1f, 2.9f, 2);

        static CarModel Passing(string file, string name, float halfWidth, float halfLength, int seats = 0) =>
            new CarModel { Id = file, Seats = seats, Name = name, File = file, TopSpeed = 13f, Acceleration = 3f, HalfWidth = halfWidth, HalfLength = halfLength };

        public static CarModel Find(string id)
        {
            foreach (CarModel model in All)
                if (model.Id == id) return model;
            foreach (CarModel model in Prestige)
                if (model.Id == id) return model;
            foreach (CarModel model in Street)
                if (model.Id == id) return model;
            return Police.Id == id ? Police : Ambulance.Id == id ? Ambulance : TowTruck.Id == id ? TowTruck : null;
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

    /// <summary>Un crédit auto, calculé comme dans une banque : un apport, puis la même somme chaque mois.</summary>
    public readonly struct CarLoan
    {
        /// <summary>Taux d'une année, et part du salaire qu'une banque accepte.</summary>
        public const int RatePercent = 11, SalaryPercent = 33;

        /// <summary>Ancienneté demandée : un mois de jeu dans le même métier.</summary>
        public const int WorkDaysNeeded = 7;

        /// <summary>Apport en pour cent du prix, 100 pour payer d'un coup ; puis durée en mois.</summary>
        public static readonly int[] Deposits = { 100, 20, 40 };
        public static readonly int[] Durations = { 24, 36, 48, 60 };

        public readonly int Deposit, Borrowed, Months, Payment;

        public CarLoan(int price, int depositPercent, int months)
        {
            Deposit = (int)((long)price * depositPercent / 100);
            Borrowed = price - Deposit;
            Months = Borrowed > 0 ? months : 0;
            double rate = RatePercent / 1200.0;
            Payment = Borrowed == 0 ? 0 : (int)Math.Ceiling(Borrowed * rate / (1.0 - Math.Pow(1.0 + rate, -months)) / 100.0) * 100;
        }

        public bool IsLoan => Borrowed > 0;

        /// <summary>Ce que le crédit coûte en plus du prix.</summary>
        public int Cost => Payment * Months - Borrowed;

        /// <summary>Salaire qu'il faut pour l'obtenir.</summary>
        public int SalaryNeeded => SalaryFor(Payment);
        public static int SalaryFor(int payments) => (int)Math.Ceiling(payments * 100.0 / SalaryPercent / 1000.0) * 1000;

        /// <summary>L'achat tient dans un seul nombre : couleur, occasion, apport et durée.</summary>
        public static int Encode(int color, bool isUsed, int deposit, int duration) => color | (isUsed ? 8 : 0) | deposit << 4 | duration << 6;
        public static bool IsUsed(int value) => (value & 8) != 0;
        public static int ColorOf(int value) => value & 7;
        public static CarLoan Of(CarModel model, int value) =>
            new CarLoan(model.PriceOf(IsUsed(value)), Deposits[Math.Min(Deposits.Length - 1, value >> 4 & 3)], Durations[value >> 6 & 3]);
    }

    /// <summary>Le permis et la voiture du joueur : achat, essence, usure, peinture. La conduite elle-même est dans Drive.</summary>
    public sealed class Garage
    {
        /// <summary>Véhicules d'un même propriétaire, loué compris (demandé par le créateur le 2 janvier 2027).</summary>
        public const int MaxCars = 5;
        public const int ExamPrice = 25000, ExamQuestions = 5, MaxMistakes = 1;
        public const int PaintPrice = 25000, ResalePercent = 70, ColorCount = 6;
        /// <summary>Prix du litre à la pompe, super puis gasoil (Abidjan, décembre 2026), puis en bidon au bord de la route.</summary>
        public const int FuelPrice = 905, DieselPrice = 725, CanPrice = 1100;
        public const int RepairPrice = 1200, MotoRepairPrice = 200;

        /// <summary>Limite en ville, et l'amende de celui qui la dépasse devant un policier.</summary>
        public const int SpeedLimit = 40, SpeedingFine = 10000;

        /// <summary>Mensualités manquées avant la saisie.</summary>
        public const int MaxMissed = 2;
        const float UsedWear = 30f;

        /// <summary>Le solde La Vague qui ouvre UriMotor, une fois pour toutes.</summary>
        public const int MotorBalance = 100000000;

        public const float MaxWear = 100f, WornOut = 70f;
        const float KilometersPerWear = 2f, WearPerShock = 0.6f, HarmlessShock = 2.5f;

        readonly World world;
        int examSeed;

        public Garage(World owner) => world = owner;

        public bool HasLicence { get; private set; }

        /// <summary>UriMotor est sur son téléphone. Avant, rien ne doit l'annoncer.</summary>
        public bool HasMotor { get; private set; }

        internal void CheckMotor()
        {
            if (HasMotor || !world.Wave.IsOpen || world.Wave.Balance < MotorBalance) return;
            HasMotor = true;
            world.Notify("Une nouvelle application est arrivée sur ton téléphone : UriMotor.");
        }

        /// <summary>Ce qui ferme UriMotor à ce joueur, ou null.</summary>
        string WhyNoPrestige(CarModel model) => !model.IsPrestige ? null : !HasMotor ? "Elle n'est pas à vendre"
            : !world.Phone.IsSmart || !world.Phone.HasSim ? "Il faut un téléphone à applications et une puce" : null;

        /// <summary>Question en cours, de 1 à ExamQuestions, ou 0 hors examen.</summary>
        public int ExamStep { get; private set; }
        public int Mistakes { get; private set; }

        /// <summary>La voiture du joueur, la dernière qu'il a conduite, ou null s'il n'en a aucune. Essence, usure, crédit et location sont les siens.</summary>
        public CarModel Car { get; private set; }
        public int Color { get; private set; }

        /// <summary>Litres dans le réservoir.</summary>
        public float Fuel { get; private set; }

        /// <summary>De 0 (comme neuve) à MaxWear (en panne).</summary>
        public float Wear { get; private set; }
        public float Kilometers { get; private set; }

        /// <summary>Les amis peuvent prendre le volant.</summary>
        public bool IsLent { get; private set; }

        /// <summary>Achetée d'occasion.</summary>
        public bool IsUsed { get; private set; }

        /// <summary>Crédit : ce qui reste dû, la mensualité, les mois restants et ceux qui n'ont pas été payés.</summary>
        public int LoanLeft { get; private set; }
        public int LoanPayment { get; private set; }
        public int LoanMonths { get; private set; }
        public int LoanMissed { get; private set; }

        double rentedUntil;
        public bool IsRented => rentedUntil > 0.0;
        public bool IsRentOver => IsRented && world.Clock.TotalMinutes >= rentedUntil;

        /// <summary>Minutes de jeu avant de rendre la voiture louée.</summary>
        public double RentLeft => Math.Max(0.0, rentedUntil - world.Clock.TotalMinutes);

        /// <summary>Courses faites, et la note moyenne laissée par les clients ; 5 pour un débutant.</summary>
        public int Rides { get; private set; }
        public int Deliveries { get; private set; }
        int stars, rated;
        public float Rating => rated == 0 ? 5f : stars / (float)rated;
        public bool HasComfort => Rides >= Fares.ComfortRides && Rating >= Fares.ComfortRating;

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
        /// <param name="deal">Voir CarLoan.Encode.</param>
        public string WhyCannotBuy(CarModel model, int deal)
        {
            if (model.IsPassing) return "Elle ne se vend pas";
            string closed = WhyNoPrestige(model);
            if (closed != null) return closed;
            if (model.IsPrestige && deal != CarLoan.Encode(CarLoan.ColorOf(deal), false, 0, 0)) return "Elle se paie comptant, et neuve";
            if (model.PriceOf(CarLoan.IsUsed(deal)) == 0) return "Il ne se vend que d'occasion";
            if (!HasLicence) return "Il faut le permis";
            if (Count >= MaxCars) return WhyFull;
            CarLoan loan = CarLoan.Of(model, deal);
            // La banque compte aussi les crédits des autres voitures.
            int needed = CarLoan.SalaryFor(loan.Payment + AllPayments);
            if (loan.IsLoan && world.Salary < needed) return $"La banque demande un salaire de {Francs.Of(needed)}";
            int days = CarLoan.WorkDaysNeeded - world.DaysWorked;
            if (loan.IsLoan && days > 0) return $"Encore {days} jour{(days > 1 ? "s" : "")} de travail pour la banque";
            int missing = loan.Deposit - (world.Funds - world.DirtyMoney);
            if (missing <= 0) return null;
            return missing <= world.DirtyMoney ? "Le vendeur refuse l'argent sans origine connue" : $"Il manque {Francs.Of(missing)}";
        }

        /// <param name="isKeptAside">Sa voiture est dehors avec quelqu'un, ou louée : la nouvelle attend avec les autres.</param>
        public bool Buy(CarModel model, int deal, bool isKeptAside = false)
        {
            string problem = WhyCannotBuy(model, deal);
            if (problem != null)
            {
                world.Notify(problem + ".");
                return false;
            }
            CarLoan loan = CarLoan.Of(model, deal);
            world.PayClean(loan.Deposit, model.Name);
            SaveData.CarState before = Car == null ? null : Current();
            Receive(model, CarLoan.ColorOf(deal));
            IsUsed = CarLoan.IsUsed(deal);
            Wear = IsUsed ? UsedWear : 0f;
            LoanLeft = loan.Borrowed;
            LoanPayment = loan.Payment;
            LoanMonths = loan.Months;
            LoanMissed = 0;
            bool isAside = StandBeside(before, isKeptAside);
            world.Notify(loan.IsLoan ? $"La {model.Noun} est à toi ! {Francs.Of(loan.Payment)} par mois, {loan.Months} mois."
                : $"La {model.Noun} est à toi ! {(isAside ? "Elle t'attend avec les autres." : "Elle t'attend dans la rue.")}");
            return true;
        }

        /// <summary>La commune d'un woro-woro : il porte sa couleur et n'en sort pas. Vide pour les autres véhicules.</summary>
        public string LineCommuneId { get; private set; } = "";

        /// <param name="isAside">La dernière achetée attend avec les autres : c'est elle, pas la sienne.</param>
        internal void AttachTo(string communeId, bool isAside = false)
        {
            if (isAside) others[0].lineCommuneId = communeId;
            else LineCommuneId = communeId;
        }

        void Receive(CarModel model, int color)
        {
            Car = model;
            LineCommuneId = "";
            Color = Clamp(model, color);
            Fuel = model.Tank / 2f;
            Kilometers = 0f;
            IsLent = false;
            rentedUntil = 0.0;
            LoanLeft = LoanPayment = LoanMonths = LoanMissed = 0;
        }

        /// <summary>La voiture s'en va ; la suivante, s'il y en a une, prend sa place.</summary>
        void Lose()
        {
            if (!isTrunkElsewhere) world.Bag.EmptyTrunk();
            Turn++;
            if (others.Count > 0)
            {
                Take(others[0]);
                others.RemoveAt(0);
                return;
            }
            Car = null;
            LineCommuneId = "";
            IsLent = false;
            rentedUntil = 0.0;
            LoanLeft = LoanPayment = LoanMonths = LoanMissed = 0;
        }

        /// <summary>Prix de reprise ; ce qui reste du crédit s'en retire au moment de vendre.</summary>
        public int Resale => Car == null || IsRented ? 0 : (int)(Car.PriceOf(IsUsed) * (long)ResalePercent / 100 * (1f - Wear / 200f) / 1000f) * 1000;

        public string WhyCannotSell()
        {
            if (Car == null) return "Tu n'as rien à vendre";
            if (IsRented) return "Elle n'est pas à toi";
            long missing = (long)LoanLeft - Resale - world.Funds;
            return missing > 0 ? $"Il manque {Francs.Of(missing)} pour solder le crédit" : null;
        }

        public bool Sell()
        {
            string problem = WhyCannotSell();
            if (problem != null)
            {
                world.Notify(problem + ".");
                return false;
            }
            int left = Resale - LoanLeft;
            if (left >= 0) world.EarnSale(left, "Vente de la voiture");
            else world.TryPay(-left, "Solde du crédit auto");
            world.Notify(LoanLeft > 0 ? $"Vente faite et crédit soldé : {(left >= 0 ? "+" : "−")}{Francs.Of(Math.Abs(left))}." : $"Vente faite : {Francs.Of(left)}.");
            Lose();
            return true;
        }

        // ---------------------------------------------------------------- Crédit et location

        /// <summary>Solde le crédit d'un coup.</summary>
        public bool Repay()
        {
            if (LoanLeft == 0) return false;
            if (!world.TryPay(LoanLeft, "Solde du crédit auto"))
            {
                world.Notify($"Il te faut {Francs.Of(LoanLeft)}.");
                return false;
            }
            LoanLeft = LoanPayment = LoanMonths = LoanMissed = 0;
            world.Notify($"Crédit soldé. La {Car.Noun} est toute à toi.");
            return true;
        }

        /// <summary>Mensualité de fin de mois. Après deux de suite non payées, la banque reprend la voiture.</summary>
        /// <param name="canSeize">Faux en l'absence du joueur : la saisie attend son retour.</param>
        public void CloseMonth(bool canSeize)
        {
            if (others.Count == 0)
            {
                CloseLoan(canSeize);
                return;
            }
            // Chaque voiture a son crédit : on les prend une par une, la sienne d'abord.
            var all = new List<SaveData.CarState>(others);
            all.Insert(0, Current());
            others.Clear();
            bool hasLostMine = false;
            var kept = new List<SaveData.CarState>();
            for (int i = 0; i < all.Count; i++)
            {
                Take(all[i]);
                int turn = Turn;
                isTrunkElsewhere = i > 0;
                CloseLoan(canSeize);
                isTrunkElsewhere = false;
                if (Car != null) kept.Add(Current());
                else if (i == 0) hasLostMine = true;
                else Turn = turn;
            }
            if (kept.Count == 0) return;
            Take(kept[0]);
            kept.RemoveAt(0);
            others.AddRange(kept);
            if (hasLostMine) Turn++;
        }

        bool isTrunkElsewhere;

        void CloseLoan(bool canSeize)
        {
            if (LoanLeft == 0) return;
            int due = Math.Min(LoanPayment * (LoanMissed + 1), Owed(LoanMissed + 1));
            if (world.TryPay(due, "Crédit auto"))
            {
                LoanLeft = Math.Max(0, Owed(LoanMissed + 1) - due);
                LoanMonths = LoanLeft == 0 ? 0 : Math.Max(1, LoanMonths - LoanMissed - 1);
                LoanMissed = 0;
                if (LoanLeft == 0) LoanPayment = 0;
                world.Notify(LoanLeft == 0 ? $"Dernière mensualité payée : la {Car.Noun} est toute à toi." : $"Crédit auto payé : {Francs.Of(due)}");
                return;
            }
            if (LoanMissed + 1 < MaxMissed || !canSeize)
            {
                LoanMissed = Math.Min(MaxMissed - 1, LoanMissed + 1);
                world.Notify($"Crédit auto impayé : {Francs.Of(due)}. Encore un mois et la banque reprend la {Car.Noun}.");
                return;
            }
            world.Notify($"La banque a repris ta {Car.Noun} : deux mensualités impayées.");
            Lose();
        }

        /// <summary>Somme due après tant de mois d'intérêts.</summary>
        int Owed(int months) => (int)Math.Round(LoanLeft * Math.Pow(1.0 + CarLoan.RatePercent / 1200.0, months));

        /// <summary>Renvoie null si la location est possible, sinon la raison. Garder le même véhicule un jour de plus l'est aussi.</summary>
        public string WhyCannotRent(CarModel model)
        {
            bool isLonger = IsRented && Car == model;
            string closed = isLonger ? null : WhyNoPrestige(model);
            if (closed != null) return closed;
            if (!HasLicence) return "Il faut le permis";
            if (!isLonger && HasRental) return "Rends d'abord celle que tu loues";
            if (!isLonger && Count >= MaxCars) return WhyFull;
            return world.Funds < model.RentPrice ? $"Il faut {Francs.Of(model.RentPrice)}" : null;
        }

        /// <summary>Loue un véhicule pour une journée de jeu, ou garde celui que l'on a un jour de plus.</summary>
        public bool Rent(CarModel model, int color = 0, bool isKeptAside = false)
        {
            if (model.RentPrice == 0) return false;
            string problem = WhyCannotRent(model);
            if (problem != null)
            {
                world.Notify(problem + ".");
                return false;
            }
            world.TryPay(model.RentPrice, $"Location de {model.Noun}");
            bool isNew = !(IsRented && Car == model);
            SaveData.CarState before = isNew && Car != null ? Current() : null;
            if (isNew)
            {
                Receive(model, color);
                IsUsed = !model.IsPrestige;
                Wear = IsUsed ? UsedWear : 0f;
                rentedUntil = world.Clock.TotalMinutes;
            }
            rentedUntil += GameClock.MinutesPerDay;
            if (isNew) StandBeside(before, isKeptAside);
            world.Notify($"La {model.Noun} est louée pour une journée de jeu. L'essence est à ta charge.");
            return true;
        }

        public void ReturnRental()
        {
            if (!IsRented) return;
            world.Notify($"La {Car.Noun} louée est rendue.");
            Lose();
        }

        // ---------------------------------------------------------------- Plusieurs voitures

        readonly List<SaveData.CarState> others = new List<SaveData.CarState>();

        /// <summary>Ses autres véhicules, du plus récemment conduit au plus ancien.</summary>
        public IReadOnlyList<SaveData.CarState> Others => others;
        public int Count => Car == null ? 0 : 1 + others.Count;

        /// <summary>Change chaque fois qu'une autre voiture devient la sienne : celle qui est dans la rue n'est alors plus la bonne.</summary>
        public int Turn { get; private set; }

        static string WhyFull => $"Tu as déjà {MaxCars} véhicules : vends-en un";
        bool HasRental => IsRented || others.Exists(car => car.rentedUntil > 0.0);

        /// <summary>Toutes les mensualités de ses crédits auto.</summary>
        public int AllPayments
        {
            get
            {
                int sum = LoanPayment;
                foreach (SaveData.CarState car in others) sum += car.loanPayment;
                return sum;
            }
        }

        /// <summary>Au moins un véhicule à soi, entièrement payé.</summary>
        public bool OwnsOneOutright => Car != null && !IsRented && LoanLeft == 0 || others.Exists(car => car.rentedUntil == 0.0 && car.loanLeft == 0);

        /// <summary>Tous ses véhicules, celui qu'il conduit d'abord.</summary>
        public List<SaveData.CarState> All()
        {
            var all = new List<SaveData.CarState>(others);
            if (Car != null) all.Insert(0, Current());
            return all;
        }

        SaveData.CarState Current() => new SaveData.CarState
        {
            car = Car.Id, lineCommuneId = LineCommuneId, color = Color, fuel = Fuel, wear = Wear, kilometers = Kilometers, isUsed = IsUsed, isLent = IsLent,
            loanLeft = LoanLeft, loanPayment = LoanPayment, loanMonths = LoanMonths, loanMissed = LoanMissed, rentedUntil = rentedUntil
        };

        void Take(SaveData.CarState car)
        {
            Car = CarModel.Find(car.car);
            LineCommuneId = car.lineCommuneId ?? "";
            Color = Clamp(Car, car.color);
            Fuel = car.fuel;
            Wear = car.wear;
            Kilometers = car.kilometers;
            IsUsed = car.isUsed;
            IsLent = car.isLent;
            LoanLeft = car.loanLeft;
            LoanPayment = car.loanPayment;
            LoanMonths = car.loanMonths;
            LoanMissed = car.loanMissed;
            rentedUntil = car.rentedUntil;
        }

        /// <summary>La voiture d'avant rejoint les autres, ou garde sa place si ses courses ne tiennent pas dans la nouvelle. Vrai si c'est la nouvelle qui attend.</summary>
        bool StandBeside(SaveData.CarState before, bool isKeptAside)
        {
            if (before == null)
            {
                Turn++;
                return false;
            }
            bool isAside = isKeptAside || world.Bag.TrunkUsed > Car.Trunk;
            others.Insert(0, isAside ? Current() : before);
            if (isAside) Take(before);
            else Turn++;
            return isAside;
        }

        /// <summary>Renvoie null s'il peut prendre cette autre voiture, sinon la raison.</summary>
        /// <param name="index">Rang dans Others.</param>
        public string WhyCannotUse(int index)
        {
            if (index < 0 || index >= others.Count) return "Cette voiture n'est plus là";
            CarModel model = CarModel.Find(others[index].car);
            return world.Bag.TrunkUsed > model.Trunk ? "Vide d'abord ton coffre : tes courses n'y tiendraient pas" : null;
        }

        /// <summary>Il prend une autre de ses voitures ; les courses du coffre le suivent.</summary>
        public bool Use(int index)
        {
            string problem = WhyCannotUse(index);
            if (problem != null)
            {
                world.Notify(problem + ".");
                return false;
            }
            SaveData.CarState next = others[index];
            others.RemoveAt(index);
            others.Insert(0, Current());
            Take(next);
            Turn++;
            return true;
        }

        /// <summary>Une voiture louée que l'on ne conduit pas repart toute seule à la fin de la location.</summary>
        public void ReturnOverRentals()
        {
            int gone = others.RemoveAll(car => car.rentedUntil > 0.0 && world.Clock.TotalMinutes >= car.rentedUntil);
            if (gone > 0) world.Notify("La location est finie : le véhicule est rendu.");
        }

        /// <summary>Ses voitures telles qu'un visiteur les voit (voir PacketWriter.AddHome).</summary>
        public void ShowTo(List<SaveData.CarState> cars)
        {
            others.Clear();
            Car = null;
            if (cars.Count == 0) return;
            Take(cars[0]);
            others.AddRange(cars.GetRange(1, cars.Count - 1));
        }

        public void AddDelivery() => Deliveries++;
        public void AddRide() => Rides++;

        /// <summary>Note d'un client, de 1 à 5 ; 0 s'il n'en a pas laissé.</summary>
        public void Rate(int given)
        {
            if (given <= 0) return;
            stars += Math.Min(5, given);
            rated++;
        }

        public int LitrePrice => Car != null && Car.IsDiesel ? DieselPrice : FuelPrice;

        /// <summary>Le plein à la pompe, au franc près.</summary>
        public int FillPrice => Car == null ? 0 : (int)Math.Ceiling((Car.Tank - Fuel) * LitrePrice);

        /// <summary>Un bidon apporté sur place : dix litres au plus. Le vrai plein se fait à la pompe.</summary>
        public int CanCost => Car == null ? 0 : CanLitres * CanPrice;

        /// <summary>À la pompe : du carburant pour cette somme, ou le plein à 0. Rien n'est pris si l'on ne peut pas tout payer.</summary>
        public bool BuyFuel(int amount, bool withWave)
        {
            if (Car == null || amount < 0) return false;
            int price = amount == 0 ? FillPrice : Math.Min(amount, FillPrice);
            if (Car.Tank - Fuel < 0.1f || price <= 0)
            {
                world.Notify("Le réservoir est déjà plein.");
                return false;
            }
            if (withWave ? !world.Wave.TryPay(price, "Carburant") : !world.TrySpend(price))
            {
                world.Notify(withWave ? "Solde La Vague insuffisant." : "Pas assez de liquide sur toi.");
                return false;
            }
            float litres = price / (float)LitrePrice;
            Fuel = Math.Min(Car.Tank, Fuel + litres);
            world.Notify($"{litres:0.0} litres de {(Car.IsDiesel ? "gasoil" : "super")}, {Francs.Of(price)}.");
            return true;
        }

        /// <summary>Un bidon de dix litres, ou ce que l'argent permet.</summary>
        public bool Refuel()
        {
            if (Car == null) return false;
            int litres = Math.Min(CanLitres, world.Funds / CanPrice);
            if (litres <= 0)
            {
                world.Notify(Fuel >= Car.Tank ? "Le réservoir est déjà plein." : "Pas assez d'argent pour un litre.");
                return false;
            }
            world.TryPay(litres * CanPrice, "Bidon d'essence");
            Fuel = Math.Min(Car.Tank, Fuel + litres);
            world.Notify($"Un bidon de {litres} litres, {Francs.Of(litres * CanPrice)}.");
            return true;
        }

        public int RepairCost => (int)Math.Ceiling(Wear) * (Car != null && Car.IsMoto ? MotoRepairPrice : RepairPrice);

        public bool Repair()
        {
            if (Car == null || Wear < 1f) return false;
            if (!world.TryPay(RepairCost, "Garage"))
            {
                world.Notify($"La réparation coûte {Francs.Of(RepairCost)}.");
                return false;
            }
            Wear = 0f;
            world.Notify("C'est réparé, elle tourne comme une neuve.");
            return true;
        }

        public bool IsDry => Car != null && Fuel <= 0f;

        /// <summary>Litres d'un bidon posé en panne sèche, puis prix d'un dépannage par un mécanicien. Une moto garde le même rabais sur son garage.</summary>
        int CanLitres => Math.Min(Online.Duty.CanLitres, (int)Math.Ceiling(Car.Tank - Fuel));
        public int RoadsidePrice => Car == null ? 0 : IsDry ? CanLitres * CanPrice
            : (int)Math.Ceiling(Wear) * (Car.IsMoto ? MotoRepairPrice * Online.Duty.RepairPerWear / RepairPrice : Online.Duty.RepairPerWear);

        /// <summary>Le dépannage est payé : un bidon si elle était à sec, sinon la réparation.</summary>
        internal void FixOnRoad()
        {
            if (Car == null) return;
            if (IsDry) Fuel = Math.Min(Car.Tank, Fuel + CanLitres);
            else Wear = 0f;
        }

        /// <summary>Null si un mécanicien peut la repeindre de cette couleur, sinon la raison.</summary>
        public string WhyCannotPaint(int color) => Car == null ? "Il n'y a pas de voiture à repeindre" : IsRented || Car.IsWork ? "Cette voiture ne se repeint pas"
            : color < 0 || Clamp(Car, color) != color ? "Cette couleur n'existe pas pour elle" : color == Color ? "Elle a déjà cette couleur" : null;

        /// <summary>Peinte dans la rue, et déjà payée au mécanicien.</summary>
        internal void PaintOnRoad(int color)
        {
            if (WhyCannotPaint(color) == null) Color = color;
        }

        public bool Paint(int color)
        {
            if (Car == null || IsRented || Car.IsWork || Clamp(Car, color) == Color) return false;
            if (!world.TryPay(PaintPrice, "Peinture"))
            {
                world.Notify($"La peinture coûte {Francs.Of(PaintPrice)}.");
                return false;
            }
            Color = Clamp(Car, color);
            return true;
        }

        public void Lend(bool isLent) => IsLent = isLent && Car != null && !IsRented;

        static int Clamp(CarModel model, int color) => Math.Max(0, Math.Min((model?.Colors ?? ColorCount) - 1, color));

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
            if (wasRunning && !CanRun) world.Notify(IsBroken ? $"Panne ! Fais réparer la {Car.Noun}." : "Panne sèche ! Achète un bidon d'essence.");
            else if (!wasTired && Wear >= WornOut) world.Notify($"La {Car.Noun} fatigue. Passe au garage avant la panne.");
        }

        /// <summary>L'amende se paie tout de suite, ou s'ajoute aux factures.</summary>
        public void Fine(string reason)
        {
            world.PayFine(SpeedingFine);
            world.Notify($"{reason}. {Francs.Of(SpeedingFine)} d'amende.");
        }

        internal void SaveTo(SaveData data) => data.garage = new SaveData.GarageState
        {
            hasLicence = HasLicence, hasMotor = HasMotor, examStep = ExamStep, mistakes = Mistakes, examSeed = examSeed, car = Car?.Id ?? "", color = Color, fuel = Fuel, wear = Wear,
            kilometers = Kilometers, isLent = IsLent, isUsed = IsUsed, loanLeft = LoanLeft, loanPayment = LoanPayment, loanMonths = LoanMonths, loanMissed = LoanMissed,
            rentedUntil = rentedUntil, rides = Rides, deliveries = Deliveries, stars = stars, rated = rated, lineCommuneId = LineCommuneId,
            others = new List<SaveData.CarState>(others)
        };

        internal void LoadFrom(SaveData data)
        {
            SaveData.GarageState saved = data.garage ?? new SaveData.GarageState();
            HasLicence = saved.hasLicence;
            HasMotor = saved.hasMotor;
            ExamStep = saved.examStep;
            Mistakes = saved.mistakes;
            examSeed = saved.examSeed;
            Car = CarModel.Find(saved.car);
            Color = Clamp(Car, saved.color);
            Fuel = saved.fuel;
            Wear = saved.wear;
            Kilometers = saved.kilometers;
            IsLent = saved.isLent;
            IsUsed = saved.isUsed;
            LoanLeft = saved.loanLeft;
            LoanPayment = saved.loanPayment;
            LoanMonths = saved.loanMonths;
            LoanMissed = saved.loanMissed;
            rentedUntil = saved.rentedUntil;
            Rides = saved.rides;
            Deliveries = saved.deliveries;
            stars = saved.stars;
            rated = saved.rated;
            LineCommuneId = saved.lineCommuneId ?? "";
            others.Clear();
            if (Car == null || saved.others == null) return;
            foreach (SaveData.CarState car in saved.others)
                if (CarModel.Find(car.car) != null) others.Add(car);
        }
    }
}
