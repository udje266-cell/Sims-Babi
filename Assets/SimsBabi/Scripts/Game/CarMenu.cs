using System;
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

        enum Page { Garage, Paint, Sell, Door }

        readonly OnlineClient client;
        readonly RectTransform panel, pill;
        readonly Text pillText;
        Page page;
        RemoteCar door, near;
        int color;
        string drawn = "";

        public bool IsOpen => panel.gameObject.activeSelf;

        public CarMenu(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            pill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PillWidth, PillHeight), "Portière");
            pill.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "voiture", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), () => OpenDoor(near));
            pill.gameObject.SetActive(false);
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

        public void OpenDoor(RemoteCar car)
        {
            if (car == null || client.MyCar != null) return;
            door = car;
            Open(Page.Door);
        }

        public void Tick(Camera view, float labelScale)
        {
            near = client.Me == null || client.MyCar != null ? null : Nearest();
            if (IsOpen && (client.MyCar != null || client.World.Law.IsJailed || page == Page.Door && !client.Cars.ContainsKey(door.Id))) Close();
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

        /// <summary>La voiture la plus proche où le joueur a le droit de monter.</summary>
        RemoteCar Nearest()
        {
            client.Me.Walk.At(client.Now, out MapPoint position, out _);
            RemoteCar best = null;
            float reach = ReachMeters;
            foreach (RemoteCar car in client.Cars.Values)
            {
                float distance = StreetMap.Distance(position, car.At(client.Now).Place);
                if (distance >= reach || !IsMine(car) && !IsFriend(car)) continue;
                best = car;
                reach = distance;
            }
            return best;
        }

        bool IsMine(RemoteCar car) => car.Id == client.PlayerId;
        bool IsFriend(RemoteCar car) => client.FindFriend(car.Id) is Friend friend && friend.State != FriendState.AskedMe;
        string NameOf(RemoteCar car) => IsMine(car) ? "Ta voiture" : $"Voiture de {car.OwnerName}";

        bool IsOutside => client.Cars.ContainsKey(client.PlayerId);

        /// <summary>Tout ce qui change le dessin.</summary>
        string State
        {
            get
            {
                if (page == Page.Door) return $"{door.Id} {door.IsLent} {DriverOf(door)} {Garage.HasLicence}";
                return $"{page} {color} {Garage.ExamStep} {Garage.Mistakes} {Garage.HasLicence} {Garage.Car?.Id} {Garage.Color} {Garage.Fuel:0} {Garage.Wear:0} "
                    + $"{Garage.IsLent} {IsOutside} {client.World.Funds} {client.World.DirtyMoney}";
            }
        }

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
            else if (Garage.ExamStep > 0) DrawQuestion();
            else if (!Garage.HasLicence) DrawSchool();
            else if (Garage.Car == null) DrawShop();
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
            const float row = 148f, swatches = 96f;
            Frame("Voitures d'occasion", swatches + CarModel.All.Count * row);
            DrawSwatches(0f, color, pick => color = pick);
            for (int i = 0; i < CarModel.All.Count; i++)
            {
                CarModel model = CarModel.All[i];
                float y = swatches + i * row;
                Line(y, model.Name, 46f, false);
                Ui.Label(panel, new Rect(Width - 266f, Header + y, 240f, 46f), $"{model.KilometersPerHour} km/h", Ui.Small, Ui.Muted, TextAnchor.UpperRight);
                string problem = Garage.WhyCannotBuy(model);
                Wide(y + 48f, problem ?? $"Acheter, {Ui.Money(model.Price)}", problem == null ? Ui.Accent : Ui.Disabled,
                    () => client.Do(ActionKind.BuyCar, model.Id, color), "voiture");
            }
        }

        void DrawSwatches(float y, int current, Action<int> onPick)
        {
            const float step = (Width - 2f * Pad) / Garage.ColorCount, size = 62f;
            for (int i = 0; i < Garage.ColorCount; i++)
            {
                int pick = i;
                if (i == current) Ui.Box(panel, new Rect(Pad + i * step + (step - size) / 2f - 6f, Header + y + 9f, size + 12f, size + 12f), Ui.Accent, "_rond");
                Ui.Box(panel, new Rect(Pad + i * step + (step - size) / 2f, Header + y + 15f, size, size), Paints[i], "_rond");
                Ui.MakeClickable(Ui.Box(panel, new Rect(Pad + i * step, Header + y, step, Ui.Touch), Color.clear), () => onPick(pick));
            }
        }

        void DrawGarage()
        {
            const float gauges = 168f;
            Frame(Garage.Car.Name, gauges + 3f * Row);
            Line(-22f, $"{Garage.Kilometers:0} km avec toi", 40f);
            Gauge(26f, "Essence", Garage.Fuel / Garage.Car.Tank, $"{Garage.Fuel:0} sur {Garage.Car.Tank:0} litres");
            float state = 1f - Garage.Wear / Garage.MaxWear;
            Gauge(92f, "État", state, Garage.IsBroken ? "En panne" : state < 0.3f ? "À réparer" : state < 0.7f ? "Correct" : "Bon");

            void Cell(int index, string label, bool isActive, Color fill, Action onClick, string icon) =>
                Button(index % 2 * (Half + 12f), gauges + index / 2 * Row, Half, label, isActive ? fill : Ui.Disabled, isActive ? onClick : () => { }, icon);

            bool isJailed = client.World.Law.IsJailed;
            if (IsOutside) Cell(0, "Ranger", true, Ui.Card, () => client.Do(ActionKind.StoreCar), "maison");
            else Cell(0, "Faire venir", client.IsInStreet && !isJailed, Ui.Accent, () => client.Do(ActionKind.TakeCar), "voiture");
            // La pompe est moins chère que le bidon, mais le téléphone ne sait pas s'il y a une station ici.
            int can = Garage.RefuelPrice(false);
            Cell(1, can > 0 ? $"Plein, {Ui.Money(can)}" : "Plein fait", can > 0, Ui.Card, () => client.Do(ActionKind.Refuel), "gaz");
            Cell(2, Garage.Wear >= 1f ? $"Réparer, {Ui.Money(Garage.RepairCost)}" : "Rien à réparer", Garage.Wear >= 1f, Ui.Card, () => client.Do(ActionKind.RepairCar), "ok");
            Cell(3, "Repeindre", true, Ui.Card, () =>
            {
                color = Garage.Color;
                Open(Page.Paint);
            }, "etoile");
            Cell(4, Garage.IsLent ? "Prêtée aux amis" : "Prêter aux amis", true, Garage.IsLent ? Ui.Accent : Ui.Card, () => client.Do(ActionKind.LendCar, "", Garage.IsLent ? 0 : 1), "groupe");
            Cell(5, "Vendre", true, Ui.Card, () => Open(Page.Sell), "vendre");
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
            DrawSwatches(0f, color, pick => color = pick);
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
            Frame("Vendre ta voiture ?", 100f + Row);
            Line(0f, $"Le garage t'en donne {Ui.Money(Garage.Resale)}, payés en liquide. Le permis reste à toi.", 88f);
            Button(0f, 100f, Half, "Non, garder", Ui.Card, () => Open(Page.Garage));
            Button(Half + 12f, 100f, Half, "Vendre", Ui.Red, () =>
            {
                client.Do(ActionKind.SellCar);
                Open(Page.Garage);
            });
        }

        void DrawDoor()
        {
            string driver = DriverOf(door);
            bool isMine = IsMine(door), isFriend = isMine || IsFriend(door), canDrive = isMine || door.IsLent;
            Frame(NameOf(door), isFriend ? 60f + 2f * Row : 100f);
            if (!isFriend)
            {
                Line(0f, "Seuls ses amis peuvent monter.", 88f);
                return;
            }
            Line(0f, driver != null ? $"{driver} est au volant." : isMine ? "Personne au volant." : door.IsLent ? "Tu peux conduire, ton ami te la prête." : "Ton ami garde le volant.", 48f);
            string problem = driver != null ? "Volant pris" : !canDrive ? "Volant réservé" : !Garage.HasLicence ? "Il faut le permis" : null;
            void Board(float y, string label, string why, int drives, string icon) => Wide(y, why ?? label, why == null ? Ui.Accent : Ui.Disabled, () =>
            {
                if (why != null) return;
                client.Do(ActionKind.Board, door.Id, drives);
                Close();
            }, icon);
            Board(60f, "Conduire", problem, 1, "voiture");
            Board(60f + Row, "Monter en passager", null, 0, "groupe");
        }
    }
}
