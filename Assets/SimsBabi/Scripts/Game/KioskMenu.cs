using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Devant une agence ou un agent La Vague : une pastille, puis le comptoir.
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
        const int DeskTab = 2;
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
            tab = 0;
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

            pillText.text = isGuide ? $"{near.Name}, {StreetMap.Distance(Position, near.Counter):0} m" : near.Name;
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

        string State => $"{world.Phone.Version} {world.Money}";

        void Draw()
        {
            drawn = State;
            Ui.Clear(panel);
            string sign = open.IsWaveAgent ? "vague" : open.Operator.Id;
            Ui.Pane(panel, new Rect(0f, 0f, Width, Header - 8f), PhoneScreen.ColorOf(sign), 40f, Color.clear);
            Ui.Icon(panel, new Rect(26f, 22f, 50f, 50f), open.IsWaveAgent ? "crabe" : "telephone");
            Ui.Label(panel, new Rect(92f, 6f, 360f, 50f), open.Name, Ui.Heading);
            Ui.Label(panel, new Rect(92f, 50f, 500f, 40f), open.IsWaveAgent ? Wave.Slogan : open.Operator.Slogan, Ui.Small);
            Ui.CloseButton(panel, Width, Close);
            if (open.IsWaveAgent && tab == DeskTab) ShowDesk();
            else if (open.IsWaveAgent) ShowAgent();
            else ShowAgency(open.Operator);
        }

        void ShowAgent()
        {
            Wave wave = world.Wave;
            if (!wave.IsOpen)
            {
                Ui.Label(panel, new Rect(60f, 230f, Width - 120f, 200f), "Achète d'abord un téléphone et une puce en agence.\nTon compte La Vague s'ouvre tout seul.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            float half = (Inside - 12f) / 2f;
            void Balance(float x, string label, int amount)
            {
                Image tile = Ui.Box(panel, new Rect(x, Header + 4f, half, 96f), Ui.Card);
                Ui.Label(tile.transform, new Rect(20f, 6f, half - 30f, 38f), label, Ui.Small, Ui.Muted);
                Ui.Label(tile.transform, new Rect(20f, 42f, half - 30f, 48f), Ui.Money(amount), Ui.Heading);
            }
            Balance(Pad, "En liquide", world.Money);
            Balance(Pad + half + 12f, "Sur La Vague", wave.Balance);
            bool isDeposit = tab == 0;
            Ui.Tab(panel, new Rect(Pad, Header + 112f, half, Ui.Touch), "Déposer", isDeposit, () => Choose(0));
            Ui.Tab(panel, new Rect(Pad + half + 12f, Header + 112f, half, Ui.Touch), "Retirer", !isDeposit, () => Choose(1));

            int limit = isDeposit ? Mathf.Min(world.Money, wave.CeilingLeft) : wave.Balance;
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
                ? $"Gratuit. Plafond du mois : il reste {Ui.Money(wave.CeilingLeft)}."
                    + (world.DirtyMoney > 0 ? $"\nTu ne peux pas justifier {Ui.Money(world.DirtyMoney)} : au-delà de {Ui.Money(Wave.SmallDeposit)} par jour, l'agent pose des questions." : "")
                : "Gratuit, et tout de suite en liquide.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(panel, new Rect(Pad, Height - Ui.Touch - 16f, Inside, Ui.Touch), "Travailler ici", Ui.Card, () => Choose(DeskTab), Ui.Body, "travail");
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
            string[] tabs = { "Téléphones", "Puce", "Forfaits", "Compte" };
            float width = (Inside - 24f) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                Ui.Tab(panel, new Rect(Pad + i * (width + 8f), Header + 2f, width, 88f), tabs[i], tab == i, () => Choose(index));
            }
            float top = Header + 102f;
            if (tab == 0) ShowHandsets(phone, top);
            else if (tab == 1) ShowSim(phone, seller, top);
            else if (tab == 2) ShowPlans(phone, seller, top);
            else ShowAccount(top);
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

        void ShowAccount(float top)
        {
            Wave wave = world.Wave;
            string text = !wave.IsOpen ? "Ton compte La Vague s'ouvrira avec ta première puce." : wave.IsVerified
                ? $"Ton compte est vérifié.\nPlafond : {Ui.Money(Wave.VerifiedCeiling)} par mois."
                : $"Ton plafond est de {Ui.Money(Wave.StartCeiling)} par mois.\nUne fois ton compte vérifié ici, il passe à {Ui.Money(Wave.VerifiedCeiling)}. C'est gratuit, et on ne te demande aucun vrai document.";
            Ui.Label(panel, new Rect(Pad + 8f, top + 30f, Inside - 16f, 240f), text, Ui.Body, null, TextAnchor.UpperLeft);
            if (wave.IsOpen && !wave.IsVerified)
                Ui.Button(panel, new Rect(Pad, Height - 156f, Inside, 98f), "Vérifier mon compte", Ui.Accent, () => client.Do(ActionKind.VerifyWave), Ui.Body, "ok");
        }
    }
}
