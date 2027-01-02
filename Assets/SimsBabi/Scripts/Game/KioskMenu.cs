using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Devant une agence, La Vague comprise : une pastille, puis le comptoir.
    /// Tant que le joueur n'a pas de puce, la pastille montre aussi le chemin de l'agence la plus proche.
    /// </summary>
    public sealed class KioskMenu
    {
        const float Width = 760f, Height = 772f, Header = 104f, Pad = 18f, Inside = Width - 2f * Pad;
        const float PillWidth = 330f, PillHeight = 72f, SignHeight = 3.3f;
        static readonly int[] Amounts = { 5000, 10000, 25000, 50000, 100000 };

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform pill, panel;
        readonly Text pillText;
        readonly Image pillIcon;
        Kiosk near, open;
        int tab, planDays = 1;
        const int DeskTab = 2, RobTab = 3;
        readonly Dictionary<int, long> heard = new Dictionary<int, long>();
        string heardIn;
        string drawn = "";

        public bool IsOpen => panel.gameObject.activeSelf;

        public KioskMenu(Transform parent, OnlineClient client)
        {
            this.client = client;
            world = client.World;
            pill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PillWidth, PillHeight), "Agence");
            pill.pivot = new Vector2(0.5f, 0f);
            pillIcon = Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "telephone", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), Touch);
            pill.gameObject.SetActive(false);
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 16f), new Vector2(Width, Height), Ui.Window, "Comptoir");
            panel.gameObject.SetActive(false);
        }

        /// <summary>Loin, la pastille y mène ; tout près, elle ouvre le comptoir.</summary>
        void Touch()
        {
            if (near == null) return;
            if (!IsAt(near))
            {
                client.MoveTo(near.Counter);
                return;
            }
            open = near;
            tab = IsRobbing ? RobTab : 0;
            panel.gameObject.SetActive(true);
            Draw();
        }

        public void Close()
        {
            open = null;
            panel.gameObject.SetActive(false);
        }

        StreetMap Street => StreetMap.Of(client.StreetCommuneId);

        MapPoint Position
        {
            get
            {
                client.Me.Walk.At(client.Now, out MapPoint position, out _);
                return position;
            }
        }

        bool IsAt(Kiosk kiosk) => StreetMap.Distance(Position, kiosk.Counter) < Protocol.CounterMeters;

        public void Tick(Camera view, float labelScale)
        {
            Ring();
            if (client.Me == null || world.Law.IsJailed || client.IsDeskOpen)
            {
                Show(pill.gameObject, false);
                Close();
                return;
            }
            near = Kiosk.Near(Street, Position, Protocol.CounterMeters);
            bool isGuide = near == null && !world.Phone.HasSim && client.Me.Seat == RemotePlayer.NoSeat;
            if (isGuide) near = Kiosk.Near(Street, Position, float.MaxValue, kiosk => !kiosk.IsWaveAgent);
            if (open != null && !IsAt(open)) Close();
            if (IsOpen && drawn != State) Draw();
            Show(pill.gameObject, near != null && !IsOpen);
            if (near == null || IsOpen) return;

            bool isBroken = near.IsAtm && !IsRobbing && client.StreetAtms.IsBroken(near.Index, client.Now);
            pillText.text = isBroken ? "Hors service" : isGuide ? $"{near.Name}, {StreetMap.Distance(Position, near.Counter):0} m" : near.Name;
            pillIcon.sprite = Ui.Sprite(near.IsWaveAgent ? "crabe" : "telephone");
            Vector3 screen = view.WorldToScreenPoint(new Vector3(near.Prop.X, SignHeight, near.Prop.Y));
            // Derrière la caméra, le point est inversé. Hors de l'écran, la pastille reste au bord, du bon côté.
            if (screen.z < 0f) screen = new Vector3(Screen.width - screen.x, 0f, 1f);
            float x = Mathf.Clamp(screen.x * labelScale, PillWidth / 2f + Ui.Margin, Ui.Width - PillWidth / 2f - Ui.Margin);
            float y = Mathf.Clamp(screen.y * labelScale, 340f, Ui.Height - 270f);
            pill.anchoredPosition = new Vector2(x, y);
        }

        static void Show(GameObject target, bool isVisible)
        {
            if (target.activeSelf != isVisible) target.SetActive(isVisible);
        }

        // ---------------------------------------------------------------- Comptoir

        string State => $"{world.Phone.Version} {world.Money}" + (open != null && open.IsAtm
            ? $" {world.Law.Wanted} {client.StreetAtms.IsBroken(open.Index, client.Now)} {Mathf.CeilToInt((client.StreetAtms.RobbingUntil - client.Now) / 250f)}" : "");

        bool IsRobbing => client.StreetAtms.RobbingUntil > 0;

        /// <summary>L'alarme d'une machine que l'on vient d'attaquer s'entend dans la rue, une fois.</summary>
        void Ring()
        {
            if (heardIn != client.StreetCommuneId)
            {
                heardIn = client.StreetCommuneId;
                heard.Clear();
            }
            foreach (KeyValuePair<int, long> one in client.StreetAtms.Broken)
            {
                if (heard.TryGetValue(one.Key, out long until) && until == one.Value) continue;
                heard[one.Key] = one.Value;
                IReadOnlyList<Kiosk> all = Kiosk.Of(Street);
                if (one.Key >= all.Count || one.Value - client.Now < (Atms.BrokenSeconds - Atms.RobSeconds) * 1000L) continue;
                AudioSource.PlayClipAtPoint(CarSound.Clip("alarme"), new Vector3(all[one.Key].Prop.X, 2f, all[one.Key].Prop.Y), 1f);
            }
        }

        void Draw()
        {
            drawn = State;
            Ui.Clear(panel);
            string sign = open.IsWaveAgent ? "vague" : open.Operator.Id;
            Transform head = Ui.Pane(panel, new Rect(0f, 0f, Width, Header - 8f), PhoneScreen.ColorOf(sign), 40f, Color.clear).transform;
            Ui.Icon(head, new Rect(26f, 22f, 50f, 50f), open.IsWaveAgent ? "crabe" : "telephone");
            Ui.Label(head, new Rect(92f, 6f, 360f, 50f), open.Name, Ui.Heading);
            Ui.Label(head, new Rect(92f, 50f, 500f, 40f), open.IsWaveAgent ? Wave.Slogan : open.Operator.Slogan, Ui.Small);
            Ui.CloseButton(head, Width, Close);
            if (open.IsAtm && (tab == RobTab || IsRobbing)) ShowRobbery();
            else if (open.IsAtm && client.StreetAtms.IsBroken(open.Index, client.Now)) ShowBroken();
            else if (open.IsWaveAgent && !open.IsAtm && tab == DeskTab) ShowDesk();
            else if (open.IsWaveAgent) ShowAgent();
            else ShowAgency(open.Operator);
        }

        void ShowAgent()
        {
            Wave wave = world.Wave;
            if (open.IsAtm && world.Law.IsOpen)
                Ui.Button(panel, new Rect(Pad, Height - Ui.Touch - 16f, Inside, Ui.Touch), "Forcer la machine", Ui.Card, () => Choose(RobTab), Ui.Body, "alerte");
            if (!wave.IsOpen)
            {
                Ui.Label(panel, new Rect(60f, 230f, Width - 120f, 200f), "Achète d'abord un téléphone et une puce en agence.\nTon compte La Vague s'ouvre tout seul.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            if (wave.IsAsked && !open.IsAtm)
            {
                ShowQuestion();
                return;
            }
            float half = (Inside - 12f) / 2f;
            void Balance(float x, string label, long amount)
            {
                Image tile = Ui.Box(panel, new Rect(x, Header + 4f, half, 96f), Ui.Card);
                Ui.Label(tile.transform, new Rect(20f, 6f, half - 30f, 38f), label, Ui.Small, Ui.Muted);
                Ui.Label(tile.transform, new Rect(20f, 42f, half - 30f, 48f), Ui.Money(amount), Ui.Heading);
            }
            Balance(Pad, "En espèces", world.Money);
            Balance(Pad + half + 12f, "Sur La Vague", wave.Total);
            bool isDeposit = tab == 0;
            Ui.Tab(panel, new Rect(Pad, Header + 112f, half, Ui.Touch), "Déposer", isDeposit, () => Choose(0));
            Ui.Tab(panel, new Rect(Pad + half + 12f, Header + 112f, half, Ui.Touch), "Retirer", !isDeposit, () => Choose(1));

            int limit = isDeposit ? world.Money : Mathf.Min(wave.Balance, world.CashRoom);
            void Amount(int index, int amount, string label)
            {
                bool isPossible = amount > 0 && amount <= limit;
                Action act = () => client.Do(isDeposit ? ActionKind.Deposit : ActionKind.Withdraw, "", amount);
                float width = (Inside - 24f) / 3f;
                Ui.Button(panel, new Rect(Pad + index % 3 * (width + 12f), Header + 220f + index / 3 * 108f, width, 96f), label, isPossible ? Ui.Card : Ui.Disabled, isPossible ? act : null, Ui.Body);
            }
            for (int i = 0; i < Amounts.Length; i++) Amount(i, Amounts[i], Ui.Money(Amounts[i]));
            Amount(Amounts.Length, limit, "Tout");
            Ui.Label(panel, new Rect(Pad + 8f, Header + 444f, Inside - 16f, 140f), isDeposit
                ? $"Gratuit, et sans plafond. Garde de la place : au-delà de {Ui.Money(World.CashLimit)} en espèces, ce que tu reçois est perdu."
                    + (world.DirtyMoney > 0 ? $"\nTu ne peux pas justifier {Ui.Money(world.DirtyMoney)} : au-delà de {Ui.Money(Wave.SmallDeposit)} par jour, {(open.IsAtm ? "la machine refuse et le signale" : "l'agent refuse et se méfie")}."
                        : !open.IsAtm && world.Law.IsOpen ? $"\nAu-delà de {Ui.Money(Wave.SmallDeposit)} par jour, l'agent peut demander d'où vient ton argent." : "")
                : $"Gratuit. Pas plus de {Ui.Money(World.CashLimit)} en espèces sur toi.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            if (!open.IsAtm) Ui.Button(panel, new Rect(Pad, Height - Ui.Touch - 16f, Inside, Ui.Touch), "Travailler ici", Ui.Card, () => Choose(DeskTab), Ui.Body, "travail");
        }

        /// <summary>Dans l'ordre de CashOrigin.</summary>
        static readonly (string Icon, string Label)[] Answers =
        {
            ("travail", "De mon travail : salaire, courses, services"), ("vendre", "D'une vente ou d'un remboursement"), ("crabe", "D'un retrait sur La Vague"),
            ("social", "D'un autre joueur, qui m'a payé"), ("alerte", "Je préfère être franc : ce n'est pas légal")
        };

        /// <summary>L'agent demande d'où vient l'argent : une réponse, pas deux. Le serveur compare avec ce que le joueur a vraiment gagné.</summary>
        void ShowQuestion()
        {
            Ui.Label(panel, new Rect(Pad + 8f, Header + 2f, Inside - 16f, 52f), $"D'où viennent ces {Ui.Money(world.Wave.AskedAmount)} ?", Ui.Heading);
            Ui.Label(panel, new Rect(Pad + 8f, Header + 54f, Inside - 16f, 78f), "Une seule réponse. Honnête et vraie, ton dépôt passe. Sinon, ou si tu pars, ton compte reste bloqué deux heures.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            for (int i = 0; i < Answers.Length; i++)
            {
                int index = i;
                Ui.Button(panel, new Rect(Pad, Header + 142f + i * (Ui.Touch + 8f), Inside, Ui.Touch), Answers[i].Label, Ui.Card, () => client.Do(ActionKind.AnswerAgent, "", index), Ui.Small, Answers[i].Icon);
            }
        }

        void ShowBroken() => Ui.Label(panel, new Rect(60f, 230f, Width - 120f, 200f), "Hors service.\nQuelqu'un a voulu la forcer : elle est réparée en une heure au plus.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);

        /// <summary>Forcer la machine, chez les adultes : ce que l'on risque d'abord, puis l'attente.</summary>
        void ShowRobbery()
        {
            void Low(string label, Color color, Action act, float row) =>
                Ui.Button(panel, new Rect(Pad, Height - (row + 1f) * Ui.Touch - 16f - row * 12f, Inside, Ui.Touch), label, color, act, Ui.Body);
            if (IsRobbing)
            {
                float left = Mathf.Max(0f, client.StreetAtms.RobbingUntil - client.Now) / 1000f;
                Ui.Label(panel, new Rect(Pad, Header + 120f, Inside, 60f), "La machine résiste…", Ui.Heading, null, TextAnchor.MiddleCenter);
                Ui.Bar(panel, new Rect(Pad + 60f, Header + 210f, Inside - 120f, 28f), 1f - left / Atms.RobSeconds, Ui.Red);
                Ui.Label(panel, new Rect(Pad, Header + 260f, Inside, 90f), $"Encore {Mathf.CeilToInt(left)} s. L'alarme sonne : reste devant.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                Low("Laisser tomber", Ui.Card, () => client.Do(ActionKind.RobAtm, "", 0), 0f);
                return;
            }
            string problem = world.Law.WhyCannotRob ?? (client.IsChased ? "La police te suit" : null);
            Ui.Label(panel, new Rect(Pad + 8f, Header + 8f, Inside, 52f), "Forcer la machine", Ui.Heading);
            void Fact(int index, string icon, string text)
            {
                float y = Header + 76f + index * 92f;
                Ui.Icon(panel, new Rect(Pad + 12f, y + 18f, 40f, 40f), icon, Ui.GoldEdge);
                Ui.Label(panel, new Rect(Pad + 72f, y, Inside - 80f, 78f), text, Ui.Small);
            }
            Fact(0, "hasard", $"Une chance sur {Atms.WinOdds}. Le reste du temps, elle ne lâche rien et tu es recherché.");
            Fact(1, "argent", $"De {Ui.Money(Atms.MinGain)} à {Ui.Money(Atms.MaxGain)}, au hasard, en liquide d'origine illégale");
            Fact(2, "alerte", $"{Atms.RobSeconds} secondes devant la machine, alarme en marche. Même réussi, cela laisse des indices.");
            Fact(3, "horloge", "Un seul essai par jour réel");
            Low(problem ?? "Forcer", problem == null ? Ui.Red : Ui.Disabled, problem == null ? () => client.Do(ActionKind.RobAtm, "", 1) : (Action)null, 1f);
            Low("Retour", Ui.Card, () => Choose(0), 0f);
        }

        /// <summary>Devenir agent, puis ouvrir son guichet.</summary>
        void ShowDesk()
        {
            WaveDesk desk = world.Wave.Desk;
            string problem = desk.WhyCannotOpen;
            Ui.Label(panel, new Rect(Pad + 8f, Header + 8f, Inside, 52f), desk.IsOwned ? WaveDesk.Grades[desk.Grade] : "Deviens agent La Vague", Ui.Heading);
            void Fact(int index, string icon, string text)
            {
                float y = Header + 76f + index * 92f;
                Ui.Icon(panel, new Rect(Pad + 12f, y + 18f, 40f, 40f), icon, Ui.GoldEdge);
                Ui.Label(panel, new Rect(Pad + 72f, y, Inside - 80f, 78f), text, Ui.Small);
            }
            Fact(0, "argent", $"Une commission sur chaque client : de 1 à 2 %, au moins {Ui.Money(100)}");
            Fact(1, "crabe", "Un dépôt vide ton solde, un retrait vide ta caisse : garde des deux");
            Fact(2, "alerte", "Billets manquants, faux billets : tes erreurs sont pour ta poche");
            if (desk.IsOwned) Fact(3, "etoile", $"{desk.Served} clients bien servis, {desk.Trust} % de confiance");
            string label = desk.IsOwned ? "Ouvrir mon guichet" : $"Acheter le guichet, {Ui.Money(WaveDesk.Price)}";
            Action act = () => client.Do(desk.IsOwned ? ActionKind.SetDesk : ActionKind.BuyDesk, "", 1);
            Ui.Button(panel, new Rect(Pad, Height - 2f * Ui.Touch - 28f, Inside, Ui.Touch), problem ?? label, problem == null ? Ui.Accent : Ui.Disabled, problem == null ? act : null, Ui.Body);
            Ui.Button(panel, new Rect(Pad, Height - Ui.Touch - 16f, Inside, Ui.Touch), "Retour au comptoir", Ui.Card, () => Choose(0), Ui.Body);
        }

        void Choose(int index)
        {
            tab = index;
            Draw();
        }

        void ShowAgency(Operator seller)
        {
            Phone phone = world.Phone;
            string[] tabs = { "Téléphones", "Puce", "Forfaits" };
            float width = (Inside - 24f) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                Ui.Tab(panel, new Rect(Pad + i * (width + 8f), Header + 2f, width, 88f), tabs[i], tab == i, () => Choose(index));
            }
            float top = Header + 102f;
            if (tab == 0) ShowHandsets(phone, top);
            else if (tab == 1) ShowSim(phone, seller, top);
            else ShowPlans(phone, seller, top);
            Ui.Label(panel, new Rect(Pad + 8f, Height - 50f, Inside - 16f, 42f), $"En poche : {Ui.Money(world.Money)}", Ui.Small, Ui.Muted);
        }

        void ShowHandsets(Phone phone, float top)
        {
            for (int i = 0; i < Handset.All.Count; i++)
            {
                Handset handset = Handset.All[i];
                bool isMine = phone.Handset == handset, isPossible = phone.WhyCannotBuy(handset) == null;
                Image row = Ui.Box(panel, new Rect(Pad, top + i * 166f, Inside, 154f), Ui.Card);
                Ui.Picture(row.transform, new Rect(14f, 17f, 120f, 120f), "telephone_" + handset.Id);
                Ui.Label(row.transform, new Rect(152f, 20f, 330f, 48f), handset.Name, 32);
                Ui.Label(row.transform, new Rect(152f, 70f, 360f, 60f), handset.Description, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                Action buy = () => client.Do(ActionKind.BuyHandset, handset.Id);
                Ui.Button(row.transform, new Rect(Inside - 206f, 31f, 190f, Ui.Touch), isMine ? "Le tien" : Ui.Money(handset.Price), isPossible ? Ui.Accent : Ui.Disabled, isPossible ? buy : null, Ui.Body);
            }
        }

        void ShowSim(Phone phone, Operator seller, float top)
        {
            string problem = phone.WhyCannotBuy(seller);
            Ui.Label(panel, new Rect(Pad + 8f, top + 4f, Inside, 52f), $"Puce {seller.Name}, {Ui.Money(seller.SimPrice)}", Ui.Heading);
            string coverage = seller.IsBusyAtNight ? "Réseau saturé de 18 h à 22 h" : seller.WeakIn.Length > 0 ? "Capte mal dans quelques communes" : "Capte bien partout";
            Fact(0, "reseau", coverage);
            Fact(1, "message", $"Message : {seller.MessagePrice} F, le double vers un autre réseau");
            Fact(2, "telephone", $"Appel : {seller.CallPrice} F la minute");
            Fact(3, "crabe", "Avec la première puce, un compte La Vague gratuit");
            Action buy = () => client.Do(ActionKind.BuySim, seller.Id);
            Ui.Button(panel, new Rect(Pad, Height - 156f, Inside, 98f), problem ?? "Acheter la puce", problem == null ? Ui.Accent : Ui.Disabled, problem == null ? buy : null, Ui.Body);

            void Fact(int index, string icon, string text)
            {
                float y = top + 74f + index * 84f;
                Ui.Icon(panel, new Rect(Pad + 12f, y + 11f, 40f, 40f), icon, Ui.GoldEdge);
                Ui.Label(panel, new Rect(Pad + 72f, y, Inside - 80f, 62f), text, Ui.Small);
            }
        }

        void ShowPlans(Phone phone, Operator seller, float top)
        {
            if (!phone.Owns(seller))
            {
                Ui.Label(panel, new Rect(60f, top + 110f, Width - 120f, 120f), $"Il te faut d'abord une puce {seller.Name}.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            var lengths = new List<int>();
            int row = 0;
            foreach (Plan plan in Plan.All)
                if (plan.Operator == seller && !lengths.Contains(plan.Days)) lengths.Add(plan.Days);
            float width = (Inside - 16f) / lengths.Count;
            for (int i = 0; i < lengths.Count; i++)
            {
                int days = lengths[i];
                Ui.Tab(panel, new Rect(Pad + i * (width + 8f), top, width, Ui.Touch), days == 1 ? "Un jour" : days == GameClock.DaysPerMonth ? "Un mois" : $"{days} jours", days == planDays, () =>
                {
                    planDays = days;
                    Draw();
                });
            }
            foreach (Plan plan in Plan.All)
            {
                if (plan.Operator != seller || plan.Days != planDays) continue;
                bool isPossible = plan.Price <= world.Money;
                Image line = Ui.Box(panel, new Rect(Pad, top + 102f + row++ * 101f, Inside, 94f), isPossible ? Ui.Card : Ui.Disabled);
                if (isPossible) Ui.MakeClickable(line, () => client.Do(ActionKind.BuyPlan, plan.Id));
                Ui.Label(line.transform, new Rect(20f, 0f, 150f, 94f), plan.Name, Ui.Body);
                Ui.Label(line.transform, new Rect(170f, 0f, 380f, 94f), PhoneScreen.Contents(plan), Ui.Small, Ui.Muted);
                Ui.Label(line.transform, new Rect(Inside - 170f, 0f, 150f, 94f), Ui.Money(plan.Price), Ui.Body, isPossible ? Ui.Gain : Ui.Warning, TextAnchor.MiddleRight);
            }
        }
    }
}
