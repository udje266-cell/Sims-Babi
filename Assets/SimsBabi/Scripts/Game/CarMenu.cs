using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le permis, l'achat et l'entretien de sa voiture, puis la portière d'une voiture garée : conduire ou monter en passager.
    /// </summary>
    public sealed class CarMenu
    {
        const float Width = 660f, Header = 112f, Pad = 18f, Row = 104f, Half = (Width - 2f * Pad - 12f) / 2f;
        const float PillWidth = 320f, PillHeight = 72f, RoofHeight = 2.2f, ReachMeters = 5f;

        /// <summary>Peintures de la carrosserie : blanc, argent, noir, rouge bissap, bleu lagune, jaune mangue.</summary>
        public static readonly Color[] Paints =
        {
            new Color(0.91f, 0.91f, 0.89f), new Color(0.66f, 0.68f, 0.7f), new Color(0.06f, 0.07f, 0.08f),
            new Color(0.47f, 0.055f, 0.075f), new Color(0.11f, 0.31f, 0.53f), new Color(0.85f, 0.64f, 0.11f),
        };

        /// <summary>Les voitures de prestige ont leurs propres teintes, dans vehicules.txt.</summary>
        public static Color PaintOf(CarModel model, int color) =>
            model != null && model.IsPrestige ? Fleet.Vehicles[model.Id].Colors[color % model.Colors].Color : Paints[color % Paints.Length];

        enum Page { Garage, Paint, Sell, Door, Deal, Loan, Offer, Cars, Shop }
        enum ShopTab { Used, New, Rent }

        readonly OnlineClient client;
        readonly RectTransform panel, pill;
        readonly Text pillText;
        readonly Action<string, string> onControl;
        Page page;
        RemoteCar door, near;
        int color, deposit, duration;
        ShopTab tab;
        bool IsNew => tab == ShopTab.New;
        CarModel wanted;
        string drawn = "";

        public bool IsOpen => panel.gameObject.activeSelf;

        /// <param name="onControl">Ouvre le contrôle du conducteur, pour un policier en service.</param>
        public CarMenu(RectTransform parent, OnlineClient client, Action<string, string> onControl)
        {
            this.client = client;
            this.onControl = onControl;
            pill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PillWidth, PillHeight), "Portière");
            pill.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "voiture", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), () => OpenDoor(near));
            pill.gameObject.SetActive(false);
            Desk.Pin(pill);
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header + Row), Ui.Window, "Voiture");
            panel.gameObject.SetActive(false);
        }

        Garage Garage => client.World.Garage;

        public void Close() => panel.gameObject.SetActive(false);

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open(Page.Garage);
        }

        void Open(Page next)
        {
            page = next;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        /// <summary>La touche F : la portière la plus proche.</summary>
        public void OpenNearest()
        {
            if (IsOpen) Close();
            else if (near != null) OpenDoor(near);
        }

        public void OpenDoor(RemoteCar car)
        {
            if (car == null || client.MyCar != null) return;
            door = car;
            Open(Page.Door);
        }

        public void Tick(Camera view, float labelScale)
        {
            near = client.Me == null || client.MyCar != null ? null : Nearest();
            if (IsOpen && (client.MyCar != null || client.World.Law.IsJailed || (page == Page.Door || page == Page.Offer) && !client.Cars.ContainsKey(door.Id) || page == Page.Offer && PaintClient(door) == null)) Close();
            if (IsOpen && drawn != State) Draw();
            bool isShown = near != null && !IsOpen;
            if (pill.gameObject.activeSelf != isShown) pill.gameObject.SetActive(isShown);
            if (!isShown) return;
            pillText.text = NameOf(near);
            CarState state = near.At(client.Now);
            Vector3 screen = view.WorldToScreenPoint(new Vector3(state.X, RoofHeight, state.Y));
            pill.anchoredPosition = new Vector2(Mathf.Clamp(screen.x * labelScale, PillWidth / 2f + Ui.Margin, Ui.Width - PillWidth / 2f - Ui.Margin),
                Mathf.Clamp(screen.y * labelScale, 340f, Ui.Height - 350f));
        }

        /// <summary>La voiture la plus proche où le joueur a le droit de monter, ou qu'il peut repeindre.</summary>
        RemoteCar Nearest()
        {
            client.Me.Walk.At(client.Now, out MapPoint position, out _);
            RemoteCar best = null;
            float reach = ReachMeters;
            foreach (RemoteCar car in client.Cars.Values)
            {
                float distance = StreetMap.Distance(position, car.At(client.Now).Place);
                if (distance >= reach || !IsMine(car) && !IsFriend(car) && PaintClient(car) == null) continue;
                best = car;
                reach = distance;
            }
            return best;
        }

        bool IsMine(RemoteCar car) => car.Id == client.PlayerId;
        bool IsFriend(RemoteCar car) => client.FindFriend(car.Id) is Friend friend && friend.State != FriendState.AskedMe;
        static bool IsPiloted(RemoteCar car) => car.Id.StartsWith(RemotePlayer.NpcPrefix, StringComparison.Ordinal);
        string NameOf(RemoteCar car) => car.Model.IsPassing ? IsMine(car) ? "Ta voiture de service" : car.Model.Name : IsMine(car) ? $"Ta {car.Model.Noun}" : $"{(car.Model.IsMoto ? "Moto" : "Voiture")} de {car.OwnerName}";

        /// <summary>Sa propre voiture est dans la rue ; celle de son service ne compte pas.</summary>
        bool IsOutside => client.Cars.TryGetValue(client.PlayerId, out RemoteCar mine) && !mine.Model.IsPassing;

        /// <summary>Elle est tout près de lui : plus loin, même dans la même rue, il peut la faire venir.</summary>
        bool IsNearMine
        {
            get
            {
                if (!IsOutside) return false;
                client.Me.Walk.At(client.Now, out MapPoint me, out _);
                return StreetMap.Distance(client.Cars[client.PlayerId].At(client.Now).Place, me) <= NearMeters;
            }
        }

        /// <summary>La même distance que sur le serveur (GameServer.NearMeters).</summary>
        const float NearMeters = 20f;

        /// <summary>Le joueur au volant qu'un policier en service peut contrôler, ou null.</summary>
        RemotePlayer Controlled
        {
            get
            {
                if (!client.MyDuty.IsOn || client.MyDuty.Kind != DutyKind.Police) return null;
                foreach (RemotePlayer player in client.Players.Values)
                    if (player.CarId == door.Id && player.CarSeat == 0) return player.IsNpc ? null : player;
                return null;
            }
        }

        /// <summary>Pour un mécanicien en service : le propriétaire de cette voiture à l'arrêt, s'il est debout à côté ; sinon null.</summary>
        RemotePlayer PaintClient(RemoteCar car)
        {
            DutyState duty = client.MyDuty;
            if (!duty.IsOn || duty.Kind != DutyKind.Repair || client.Me == null || IsMine(car) || car.Model.IsPassing || car.Model.IsWork) return null;
            if (!client.Players.TryGetValue(car.Id, out RemotePlayer owner) || owner.IsNpc || owner.IsInCar || DriverOf(car) != null) return null;
            CarState state = car.At(client.Now);
            owner.Walk.At(client.Now, out MapPoint place, out _);
            client.Me.Walk.At(client.Now, out MapPoint mine, out _);
            return Mathf.Abs(state.Speed) < 0.5f && StreetMap.Distance(place, state.Place) <= ReachMeters && StreetMap.Distance(mine, place) <= Duty.ReachMeters ? owner : null;
        }

        /// <summary>Tout ce qui change le dessin.</summary>
        string State
        {
            get
            {
                if (page == Page.Door) return $"{door.Id} {door.IsLent} {DriverOf(door)} {Garage.HasLicence} {Controlled?.Id} {PaintClient(door)?.Id} {CanCallMechanic} {client.World.Bag.HasHandsFull}";
                if (page == Page.Offer) return $"{page} {door.Id} {door.Color} {color}";
                return $"{page} {color} {tab} {deposit} {duration} {client.World.Salary} {Garage.LoanLeft} {Garage.LoanMissed} {Garage.RentLeft / 60.0:0} {Garage.ExamStep} {Garage.Mistakes} {Garage.HasLicence} {Garage.Car?.Id} {Garage.Color} {Garage.Fuel:0} {Garage.Wear:0} "
                    + $"{Garage.IsLent} {IsOutside} {client.World.Funds} {client.World.DirtyMoney} {CanCallMechanic} {Garage.Turn} {Garage.Count} {Garage.Car?.Id} {Garage.Color} {IsNearMine} {client.World.Bag.TrunkUsed}";
            }
        }

        bool CanCallMechanic => HelpHud.CanCallMechanic(client);

        void AddMechanic(float y) => Wide(y, "Appeler un mécanicien", Ui.Accent, () =>
        {
            if (!client.IsWaitingFor(ActionKind.CallHelp)) client.Do(ActionKind.CallHelp, "", (int)HelpKind.Breakdown);
            Close();
        }, "voiture");

        string DriverOf(RemoteCar car)
        {
            foreach (RemotePlayer player in client.Players.Values)
                if (player.CarId == car.Id && player.CarSeat == 0) return player.Name;
            return null;
        }

        // ---------------------------------------------------------------- Pages

        void Draw()
        {
            drawn = State;
            Ui.Clear(panel);
            if (page == Page.Door) DrawDoor();
            else if (page == Page.Offer) DrawOffer();
            else if (Garage.ExamStep > 0) DrawQuestion();
            else if (!Garage.HasLicence) DrawSchool();
            else if (page == Page.Deal) DrawDeal();
            else if (Garage.Car == null || page == Page.Shop) DrawShop();
            else if (page == Page.Cars) DrawCars();
            else if (page == Page.Loan && Garage.LoanLeft > 0) DrawLoan();
            else if (page == Page.Paint) DrawPaint();
            else if (page == Page.Sell) DrawSale();
            else DrawGarage();
        }

        void Frame(string title, float height)
        {
            panel.sizeDelta = new Vector2(Width, Header + height + Pad);
            Ui.Label(panel, new Rect(26f, 14f, Width - 140f, 86f), title, Ui.Heading);
            Ui.CloseButton(panel, Width, Close);
        }

        Text Line(float y, string text, float height = 48f, bool isMuted = true) =>
            Ui.Label(panel, new Rect(26f, Header + y, Width - 52f, height), text, isMuted ? Ui.Small : Ui.Body, isMuted ? Ui.Muted : Color.white, TextAnchor.UpperLeft);

        void Button(float x, float y, float width, string label, Color fill, Action onClick, string icon = null) =>
            Ui.Button(panel, new Rect(Pad + x, Header + y, width, Ui.Touch), label, fill, onClick, Ui.Small, icon);

        void Wide(float y, string label, Color fill, Action onClick, string icon = null) => Button(0f, y, Width - 2f * Pad, label, fill, onClick, icon);

        void DrawSchool()
        {
            Frame("Auto-école", 150f + Row);
            Line(0f, $"{Garage.ExamQuestions} questions, {Garage.MaxMistakes} erreur permise.", 44f, false);
            Line(56f, "Le permis est obligatoire pour conduire. Monter avec un ami ne demande rien.", 84f);
            bool canPay = client.World.Funds >= Garage.ExamPrice;
            Wide(150f, canPay ? $"Passer l'examen, {Ui.Money(Garage.ExamPrice)}" : $"Il manque {Ui.Money(Garage.ExamPrice - client.World.Funds)}",
                canPay ? Ui.Accent : Ui.Disabled, () => client.Do(ActionKind.StartExam), "etudes");
        }

        void DrawQuestion()
        {
            Frame($"Question {Garage.ExamStep} sur {Garage.ExamQuestions}", 100f + RoadQuestion.Choices * Row);
            Line(0f, Garage.Question.Text, 88f, false);
            int step = Garage.ExamStep;
            for (int i = 0; i < RoadQuestion.Choices; i++)
            {
                int choice = i;
                Wide(100f + i * Row, Garage.Question.Answer(i, Garage.Shuffle), Ui.Card, () => client.Do(ActionKind.AnswerExam, "", step * 4 + choice));
            }
        }

        void DrawShop()
        {
            // La cinquième ligne dépasse un peu : on voit que la liste continue.
            const float peek = 26f;
            Frame("Voiture ou moto", 5f * Row + peek);
            const float third = (Width - 2f * Pad - 24f) / 3f;
            string[] labels = { "Occasion", "Neuf", "Louer" };
            for (int i = 0; i < labels.Length; i++)
            {
                var pick = (ShopTab)i;
                Ui.Tab(panel, new Rect(Pad + i * (third + 12f), Header, third, Ui.Touch), labels[i], tab == pick, () => tab = pick);
            }
            const float note = 172f;
            bool isRent = tab == ShopTab.Rent;
            var models = new List<CarModel>();
            foreach (CarModel model in CarModel.All)
                if ((isRent ? model.RentPrice : model.PriceOf(!IsNew)) > 0) models.Add(model);
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, Header + Row, Width - 2f * Pad, 4f * Row + peek - 12f), new Vector2(Width - 2f * Pad, models.Count * Row + (isRent ? note : -12f)));
            float y = 0f;
            foreach (CarModel model in models)
            {
                string problem = WoroWoro.WhyNotHere(model, HereId) ?? (isRent ? Garage.WhyCannotRent(model) : null);
                Image row = Ui.Box(list, new Rect(0f, y, Width - 2f * Pad, Ui.Touch), Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    if (isRent)
                    {
                        if (problem != null) return;
                        client.Do(ActionKind.RentCar, model.Id);
                        Open(Page.Garage);
                        return;
                    }
                    if (problem != null) return;
                    wanted = model;
                    deposit = client.World.Funds >= model.PriceOf(!IsNew) ? 0 : 1;
                    duration = CarLoan.Durations.Length - 1;
                    Open(Page.Deal);
                });
                Ui.Icon(row.transform, new Rect(20f, 26f, 40f, 40f), model.IsMoto ? "moto" : "voiture");
                Ui.Label(row.transform, new Rect(78f, 6f, 320f, 44f), model.Name, Ui.Small);
                Ui.Label(row.transform, new Rect(78f, 46f, 420f, 38f), problem ?? (WoroWoro.StaysHome(model) ? $"{model.Places} passagers, à {client.World.City.Find(Area.ParentId(HereId))?.Name}" : $"{model.KilometersPerHour} km/h, {(model.IsMoto ? "coffre pour livrer" : model.IsWork ? $"{model.Places} passagers" : $"{model.Seats} places")}"), Ui.Small, problem != null ? Ui.Warning : Ui.Muted);
                Ui.Label(row.transform, new Rect(Width - 2f * Pad - 250f, 0f, 230f, Ui.Touch), isRent ? $"{Ui.Money(model.RentPrice)} / jour" : Ui.Money(model.PriceOf(!IsNew)), Ui.Small, Ui.GoldEdge,
                    TextAnchor.MiddleRight);
                y += Row;
            }
            if (isRent) Ui.Label(list, new Rect(8f, y + 4f, Width - 2f * Pad - 16f, note), "Une journée de jeu dure 48 minutes, et l'essence est à ta charge. Avec un gbaka ou un woro-woro, tu gardes tout ce qui dépasse la location. Un woro-woro ne sort pas de sa commune.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
        }

        /// <summary>La commune où un woro-woro pris maintenant travaillera : la même règle que sur le serveur.</summary>
        string HereId => client.IsInStreet ? client.StreetCommuneId : client.World.Commune?.Id ?? "";

        /// <summary>L'offre complète avant de signer : couleur, apport, durée, mensualité.</summary>
        void DrawDeal()
        {
            const float line = 40f;
            // Un gbaka et un woro-woro gardent la couleur de leur métier.
            float swatches = wanted.IsWork ? 0f : 96f;
            int deal = CarLoan.Encode(color, !IsNew, deposit, duration);
            CarLoan loan = CarLoan.Of(wanted, deal);
            float height = swatches + Row + (loan.IsLoan ? Row + 3f * line : line) + 10f + Row;
            Frame($"{wanted.Name}", height);
            float y = 0f;
            if (!wanted.IsWork) DrawSwatches(y, wanted, color, pick => color = pick);
            y += swatches;
            const float third = (Width - 2f * Pad - 24f) / 3f, quarter = (Width - 2f * Pad - 36f) / 4f;
            for (int i = 0; i < CarLoan.Deposits.Length; i++)
            {
                int pick = i;
                Ui.Tab(panel, new Rect(Pad + i * (third + 12f), Header + y, third, Ui.Touch), i == 0 ? "Comptant" : $"Apport {CarLoan.Deposits[i]} %", deposit == i, () => deposit = pick);
            }
            y += Row;
            void Fact(string label, string value, Color? tint = null)
            {
                Ui.Label(panel, new Rect(26f, Header + y, Width - 52f, line), label, Ui.Small, Ui.Muted);
                Ui.Label(panel, new Rect(26f, Header + y, Width - 52f, line), value, Ui.Small, tint, TextAnchor.MiddleRight);
                y += line;
            }
            if (loan.IsLoan)
            {
                for (int i = 0; i < CarLoan.Durations.Length; i++)
                {
                    int pick = i;
                    Ui.Tab(panel, new Rect(Pad + i * (quarter + 12f), Header + y, quarter, Ui.Touch), $"{CarLoan.Durations[i]} mois", duration == i, () => duration = pick);
                }
                y += Row;
                Fact("Aujourd'hui", Ui.Money(loan.Deposit));
                Fact("Chaque mois de jeu", Ui.Money(loan.Payment), Ui.GoldEdge);
                Fact($"Coût du crédit à {CarLoan.RatePercent} % par an", Ui.Money(loan.Cost));
            }
            else Fact(IsNew ? "Neuf" : "D'occasion", Ui.Money(loan.Deposit), Ui.GoldEdge);
            y += 10f;
            string problem = Garage.WhyCannotBuy(wanted, deal);
            if (problem != null)
            {
                Button(0f, y, 150f, "Retour", Ui.Card, () => Open(Page.Shop));
                Button(162f, y, Width - 2f * Pad - 162f, problem, Ui.Disabled, () => { });
                return;
            }
            Button(0f, y, Half, "Retour", Ui.Card, () => Open(Page.Shop));
            Button(Half + 12f, y, Half, loan.IsLoan ? "Signer le crédit" : "Acheter", Ui.Accent, () =>
            {
                client.Do(ActionKind.BuyCar, wanted.Id, deal);
                Open(Page.Garage);
            }, "ok");
        }

        void DrawLoan()
        {
            Frame("Crédit auto", 180f + 2f * Row);
            Line(0f, $"{Ui.Money(Garage.LoanPayment)} par mois, encore {Garage.LoanMonths} mois.", 44f);
            Line(44f, $"Reste dû : {Ui.Money(Garage.LoanLeft)}", 48f, false);
            Line(96f, Garage.LoanMissed > 0 ? $"Un mois impayé. Au prochain, la banque reprend la {Garage.Car.Noun}." : $"Après deux mois impayés de suite, la banque reprend la {Garage.Car.Noun}.", 80f);
            Wide(180f, $"Vendre la {Garage.Car.Noun}", Ui.Card, () => Open(Page.Sell), "vendre");
            bool canRepay = client.World.Funds >= Garage.LoanLeft;
            Button(0f, 180f + Row, Half, "Retour", Ui.Card, () => Open(Page.Garage));
            Button(Half + 12f, 180f + Row, Half, canRepay ? "Tout rembourser" : "Pas assez d'argent", canRepay ? Ui.Accent : Ui.Disabled, () =>
            {
                if (!canRepay) return;
                client.Do(ActionKind.RepayCar);
                Open(Page.Garage);
            });
        }

        void DrawSwatches(float y, CarModel model, int current, Action<int> onPick)
        {
            const float size = 62f;
            float step = (Width - 2f * Pad) / model.Colors;
            for (int i = 0; i < model.Colors; i++)
            {
                int pick = i;
                if (i == current) Ui.Box(panel, new Rect(Pad + i * step + (step - size) / 2f - 6f, Header + y + 9f, size + 12f, size + 12f), Ui.Accent, "_rond");
                Ui.Box(panel, new Rect(Pad + i * step + (step - size) / 2f, Header + y + 15f, size, size), PaintOf(model, i), "_rond");
                Ui.MakeClickable(Ui.Box(panel, new Rect(Pad + i * step, Header + y, step, Ui.Touch), Color.clear), () => onPick(pick));
            }
        }

        void DrawGarage()
        {
            const float gauges = 168f;
            bool hasLoan = Garage.LoanLeft > 0, isRented = Garage.IsRented;
            Frame(Garage.Car.Name, gauges + (CanCallMechanic ? 5f : 4f) * Row);
            Wide(gauges + 3f * Row, Garage.Count > 1 ? $"Mes voitures, {Garage.Count} sur {Garage.MaxCars}" : "En avoir une autre", Ui.Card, () => Open(Garage.Count > 1 ? Page.Cars : Page.Shop), "maison");
            if (CanCallMechanic) AddMechanic(gauges + 4f * Row);
            int hours = (int)Math.Ceiling(Garage.RentLeft / 60.0);
            Line(-22f, isRented ? $"Louée, à rendre dans {hours} h de jeu" : $"{Garage.Kilometers:0} km avec toi", 40f);
            Gauge(26f, "Essence", Garage.Fuel / Garage.Car.Tank, $"{Garage.Fuel:0} sur {Garage.Car.Tank:0} litres");
            float state = 1f - Garage.Wear / Garage.MaxWear;
            Gauge(92f, "État", state, Garage.IsBroken ? "En panne" : state < 0.3f ? "À réparer" : state < 0.7f ? "Correct" : "Bon");

            void Cell(int index, string label, bool isActive, Color fill, Action onClick, string icon) =>
                Button(index % 2 * (Half + 12f), gauges + index / 2 * Row, Half, label, isActive ? fill : Ui.Disabled, isActive ? onClick : () => { }, icon);

            bool isJailed = client.World.Law.IsJailed, isFar = Garage.LineCommuneId.Length > 0 && client.IsInStreet && Area.ParentId(client.StreetCommuneId) != Garage.LineCommuneId;
            if (IsNearMine) Cell(0, "Ranger", true, Ui.Card, () => client.Do(ActionKind.StoreCar), "maison");
            else Cell(0, isFar ? $"À {client.World.City.Find(Garage.LineCommuneId).Name}" : "Faire venir", !isFar && client.IsInStreet && !isJailed, Ui.Accent, () => client.Do(ActionKind.TakeCar), Garage.Car.IsMoto ? "moto" : "voiture");
            // Le vrai plein se fait à la pompe, au volant ; ici, un bidon pour y arriver.
            int can = Garage.CanCost;
            Cell(1, can > 0 ? $"Bidon, {Ui.Money(can)}" : "Plein fait", can > 0, Ui.Card, () => client.Do(ActionKind.Refuel), "gaz");
            Cell(2, Garage.Wear >= 1f ? $"Réparer, {Ui.Money(Garage.RepairCost)}" : "Rien à réparer", Garage.Wear >= 1f, Ui.Card, () => client.Do(ActionKind.RepairCar), "ok");
            if (isRented)
            {
                Cell(3, $"Un jour, {Ui.Money(Garage.Car.RentPrice)}", client.World.Funds >= Garage.Car.RentPrice, Ui.Card, () => client.Do(ActionKind.RentCar, Garage.Car.Id), "horloge");
                Cell(4, $"Rendre la {Garage.Car.Noun}", true, Ui.Card, () => client.Do(ActionKind.ReturnCar), "fermer");
                return;
            }
            Cell(3, Garage.Car.IsWork ? "Couleur du métier" : "Repeindre", !Garage.Car.IsWork, Ui.Card, () =>
            {
                color = Garage.Color;
                Open(Page.Paint);
            }, "etoile");
            Cell(4, Garage.IsLent ? "Prêtée aux amis" : "Prêter aux amis", true, Garage.IsLent ? Ui.Accent : Ui.Card, () => client.Do(ActionKind.LendCar, "", Garage.IsLent ? 0 : 1), "groupe");
            if (hasLoan) Cell(5, "Crédit auto", true, Garage.LoanMissed > 0 ? Ui.Red : Ui.Card, () => Open(Page.Loan), "argent");
            else Cell(5, "Vendre", true, Ui.Card, () => Open(Page.Sell), "vendre");
        }

        /// <summary>Toutes ses voitures : il en prend une autre, ou en cherche une de plus.</summary>
        void DrawCars()
        {
            bool isFull = Garage.Count >= Garage.MaxCars;
            Frame($"Mes voitures, {Garage.Count} sur {Garage.MaxCars}", (Garage.Count + 1f) * Row);
            List<SaveData.CarState> cars = Garage.All();
            for (int i = 0; i < cars.Count; i++)
            {
                SaveData.CarState car = cars[i];
                CarModel model = CarModel.Find(car.car);
                int index = i - 1;
                string problem = i == 0 ? null : Garage.WhyCannotUse(index) != null ? "Vide d'abord ton coffre" : null;
                Image row = Ui.Box(panel, new Rect(Pad, Header + i * Row, Width - 2f * Pad, Ui.Touch), i == 0 ? Ui.Accent : Ui.Card);
                Ui.Icon(row.transform, new Rect(20f, 26f, 40f, 40f), model.IsMoto ? "moto" : "voiture");
                Ui.Label(row.transform, new Rect(78f, 6f, 330f, 44f), model.Name, Ui.Small);
                string state = car.rentedUntil > 0.0 ? "Louée" : car.loanLeft > 0 ? $"Crédit, encore {car.loanMonths} mois" : "À toi";
                Ui.Label(row.transform, new Rect(78f, 46f, 400f, 38f), problem ?? $"{state}, {car.fuel:0} litres{(car.wear >= Garage.MaxWear ? ", en panne" : car.wear >= Garage.WornOut ? ", à réparer" : "")}", Ui.Small,
                    i == 0 ? Color.white : problem != null ? Ui.Warning : Ui.Muted);
                Ui.Label(row.transform, new Rect(Width - 2f * Pad - 200f, 0f, 180f, Ui.Touch), i == 0 ? "La tienne" : "Prendre", Ui.Small, i == 0 ? Color.white : Ui.GoldEdge, TextAnchor.MiddleRight);
                if (problem != null) continue;
                Ui.MakeClickable(row, () =>
                {
                    if (index >= 0) client.Do(ActionKind.UseCar, "", index);
                    Open(Page.Garage);
                });
            }
            Wide(Garage.Count * Row, isFull ? "Vends-en une pour en prendre une autre" : "Acheter ou louer", isFull ? Ui.Disabled : Ui.Card, () =>
            {
                if (!isFull) Open(Page.Shop);
            }, "argent");
        }

        void Gauge(float y, string label, float part, string detail)
        {
            Ui.Label(panel, new Rect(26f, Header + y, 200f, 44f), label, Ui.Small);
            Ui.Label(panel, new Rect(226f, Header + y, Width - 252f, 44f), detail, Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            Ui.Bar(panel, new Rect(26f, Header + y + 46f, Width - 52f, 10f), Mathf.Clamp01(part), Ui.Level(part * 100f));
        }

        void DrawPaint()
        {
            Frame("Repeindre", 112f + Row);
            DrawSwatches(0f, Garage.Car, color, pick => color = pick);
            bool isNew = color != Garage.Color;
            Button(0f, 112f, Half, "Revenir", Ui.Card, () => Open(Page.Garage));
            Button(Half + 12f, 112f, Half, isNew ? $"Peindre, {Ui.Money(Garage.PaintPrice)}" : "Couleur actuelle", isNew ? Ui.Accent : Ui.Disabled, () =>
            {
                client.Do(ActionKind.PaintCar, "", color);
                Open(Page.Garage);
            });
        }

        void DrawSale()
        {
            Frame($"Vendre ta {Garage.Car.Noun} ?", 100f + Row);
            string problem = Garage.WhyCannotSell();
            Line(0f, Garage.LoanLeft > 0 ? $"Reprise {Ui.Money(Garage.Resale)}, moins {Ui.Money(Garage.LoanLeft)} de crédit. {problem}"
                : $"Le garage t'en donne {Ui.Money(Garage.Resale)}, {(Garage.Resale <= client.World.CashRoom ? "en liquide" : "sur La Vague")}. Le permis reste à toi.", 88f);
            Button(0f, 100f, Half, "Non, garder", Ui.Card, () => Open(Page.Garage));
            Button(Half + 12f, 100f, Half, "Vendre", problem == null ? Ui.Red : Ui.Disabled, () =>
            {
                if (problem != null) return;
                client.Do(ActionKind.SellCar);
                Open(Page.Garage);
            });
        }

        /// <summary>Le mécanicien choisit une couleur ; le propriétaire la voit et répond.</summary>
        void DrawOffer()
        {
            Frame("Proposer une peinture", 204f + Row);
            Line(0f, $"{Protocol.FirstName(door.OwnerName)} paiera {Ui.Money(Duty.PaintPrice)}, dont {Ui.Money(Duty.PainterShare)} pour toi. Le reste paie la peinture.", 80f);
            DrawSwatches(92f, door.Model, color, pick => color = pick);
            Button(0f, 204f, Half, "Retour", Ui.Card, () => Open(Page.Door));
            if (color == door.Color) Ui.Label(panel, new Rect(Pad + Half + 12f, Header + 204f, Half, Ui.Touch), "Déjà cette couleur", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            else Button(Half + 12f, 204f, Half, "Proposer", Ui.Accent, () =>
            {
                client.Do(ActionKind.OfferPaint, door.Id, color);
                Close();
            }, "ok");
        }

        void DrawDoor()
        {
            string driver = DriverOf(door);
            bool isMine = IsMine(door), isFriend = isMine || IsFriend(door), canDrive = isMine || door.IsLent;
            RemotePlayer buyer = PaintClient(door);
            bool canRepair = isMine && !door.Model.IsPassing && CanCallMechanic, hasTrunk = isMine && door.Model.Trunk > 0;
            float next = isFriend ? 60f + (hasTrunk ? 3f : 2f) * Row : 100f;
            Frame(NameOf(door), next + (Controlled != null ? Row : 0f) + (buyer != null ? Row : 0f) + (canRepair ? Row : 0f));
            if (canRepair) AddMechanic(next);
            if (buyer != null) Wide(next, "Proposer une peinture", Ui.Accent, () =>
            {
                color = (door.Color + 1) % door.Model.Colors;
                Open(Page.Offer);
            }, "etoile");
            if (Controlled is RemotePlayer checkedOne)
                Wide(next, "Contrôler le conducteur", Ui.Accent, () =>
                {
                    Close();
                    onControl(checkedOne.Id, checkedOne.Name);
                }, "police");
            if (!isFriend)
            {
                Line(0f, door.Model.IsPolice ? client.Town == Town.Youth ? "La police fait sa ronde." : "La police. Si tu es recherché, éloigne-toi." : door.Model == CarModel.Ambulance ? "Une ambulance. Laisse-la passer." : door.Model == CarModel.TowTruck ? "Une dépanneuse. Laisse-la passer." : door.Model.IsPassing ? "Il ne s'arrête pas ici. Pour en prendre un, touche Trajet." : IsPiloted(door) ? door.Model.IsMoto ? "Un livreur UriDeliver, avec une commande." : "Un chauffeur UriGo, avec son client." : "Seuls ses amis peuvent monter.", 88f);
                return;
            }
            Line(0f, driver != null ? $"{driver} est au volant." : isMine ? "Personne au volant." : door.IsLent ? "Tu peux conduire, ton ami te la prête." : "Ton ami garde le volant.", 48f);
            string problem = driver != null ? "Volant pris" : client.World.Bag.HasHandsFull ? "Mains prises : le coffre d'abord" : !canDrive ? "Volant réservé" : !Garage.HasLicence ? "Il faut le permis" : null;
            void Board(float y, string label, string why, int drives, string icon) => Wide(y, why ?? label, why == null ? Ui.Accent : Ui.Disabled, () =>
            {
                if (why != null) return;
                client.Do(ActionKind.Board, door.Id, drives);
                Close();
            }, icon);
            Board(60f, "Conduire", problem, 1, "voiture");
            Board(60f + Row, "Monter en passager", null, 0, "groupe");
            if (hasTrunk) Wide(60f + 2f * Row, driver != null ? "Coffre : attends l'arrêt" : "Ouvrir le coffre", driver != null ? Ui.Disabled : Ui.Card, () =>
            {
                if (driver != null) return;
                client.Do(ActionKind.OpenTrunk, "", 1);
                Close();
            }, "courses");
        }
    }
}
