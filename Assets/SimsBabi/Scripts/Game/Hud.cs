using System;
using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la partie : portrait, besoins, argent, temps, menus et catalogue.</summary>
    public sealed class Hud
    {
        const float MessageSeconds = 4f;
        static readonly string[] NeedIcons = { "faim", "energie", "hygiene", "vessie", "loisirs", "social" };
        static readonly Dictionary<string, string> FurnitureIcons = new Dictionary<string, string>
        {
            { "bed", "lit" }, { "bigbed", "lit" }, { "stove", "cuisine" }, { "fridge", "frigo" }, { "toilet", "vessie" }, { "shower", "douche" },
            { "sofa", "meuble" }, { "tv", "tele" }, { "radio", "radio" }, { "desk", "bureau" }, { "fan", "ventilo" }, { "table", "table" },
            { "plant", "plante" }, { "lamp", "lampe" },
        };

        readonly GameManager game;
        readonly World world;
        readonly RectTransform live, build, toast;
        readonly Text clock, money, charges, activity, goal, message, hint;
        readonly Image mood;
        readonly Image[] needRings = new Image[Needs.Count];
        readonly Image[] speedButtons = new Image[4];
        readonly GameObject placing, cancel, goalPanel;
        readonly Queue<string> messages = new Queue<string>();
        float messageUntil;
        LifeEvent shownEvent;

        public GameObject Root { get; }
        public Sheet Sheet { get; }

        public Hud(RectTransform parent, GameManager game, World world, Action openMap)
        {
            this.game = game;
            this.world = world;
            RectTransform root = Ui.Fill(parent, "Partie");
            Root = root.gameObject;
            live = Ui.Fill(root, "Vie");
            build = Ui.Fill(root, "Aménagement");

            // Portrait et activité.
            RectTransform portrait = Ui.Anchored(live, new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(430f, 104f), Ui.Panel);
            mood = Ui.Box(portrait, new Rect(10f, 10f, 84f, 84f), Ui.Green, "_rond");
            Ui.Icon(mood.transform, new Rect(16f, 16f, 52f, 52f), "humeur");
            Ui.Label(portrait, new Rect(108f, 10f, 260f, 44f), world.Player.Name, 32);
            activity = Ui.Label(portrait, new Rect(108f, 52f, 262f, 40f), "", 22, Ui.Muted);
            cancel = Ui.Button(portrait, new Rect(366f, 26f, 52f, 52f), null, Ui.Card, () => world.Player.CancelAll(), 20, "fermer").gameObject;

            RectTransform goalRect = Ui.Anchored(live, new Vector2(0f, 1f), new Vector2(20f, -130f), new Vector2(430f, 56f), new Color(0.96f, 0.5f, 0.1f, 0.95f));
            goalPanel = goalRect.gameObject;
            Ui.Icon(goalRect, new Rect(16f, 13f, 30f, 30f), "drapeau");
            goal = Ui.Label(goalRect, new Rect(58f, 0f, 365f, 56f), "", 22);

            // Date et vitesses.
            RectTransform time = Ui.Anchored(live, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(600f, 76f), Ui.Panel);
            clock = Ui.Label(time, new Rect(28f, 0f, 300f, 76f), "", 27);
            string[] icons = { "pause", "lecture", "rapide", "rapide" };
            for (int i = 0; i < speedButtons.Length; i++)
            {
                int index = i;
                speedButtons[i] = Ui.Button(time, new Rect(322f + i * 66f, 9f, 60f, 58f), i == 3 ? "max" : null, Ui.Card,
                    () => game.SetSpeed(index), 21, i == 3 ? null : icons[i]);
            }

            // Argent.
            RectTransform purse = Ui.Anchored(live, Vector2.one, new Vector2(-20f, -16f), new Vector2(330f, 104f), Ui.Panel);
            Ui.Icon(purse, new Rect(20f, 14f, 42f, 42f), "argent", new Color(0.55f, 0.92f, 0.68f));
            money = Ui.Label(purse, new Rect(76f, 10f, 240f, 48f), "", 33);
            charges = Ui.Label(purse, new Rect(24f, 58f, 294f, 36f), "", 20, Ui.Muted);

            // Besoins.
            RectTransform needs = Ui.Anchored(live, Vector2.zero, new Vector2(20f, 16f), new Vector2(646f, 136f), Ui.Panel);
            for (int i = 0; i < Needs.Count; i++)
            {
                float x = 20f + i * 103f;
                Ui.Box(needs, new Rect(x + 5f, 12f, 82f, 82f), new Color(1f, 1f, 1f, 0.12f), "_anneau");
                needRings[i] = Ui.Box(needs, new Rect(x + 5f, 12f, 82f, 82f), Color.white, "_anneau");
                needRings[i].type = Image.Type.Filled;
                needRings[i].fillMethod = Image.FillMethod.Radial360;
                needRings[i].fillOrigin = (int)Image.Origin360.Top;
                Ui.Icon(needs, new Rect(x + 28f, 35f, 36f, 36f), NeedIcons[i]);
                Ui.Label(needs, new Rect(x - 6f, 96f, 104f, 34f), Needs.Label((NeedType)i), 19, null, TextAnchor.MiddleCenter);
            }

            Sheet = new Sheet(root, world, openMap);
            AddMenu(0, "Meubles", "meuble", () => game.Build.SetActive(true));
            AddMenu(1, "Budget", "maison", Sheet.ShowBudget);
            AddMenu(2, "Travail", "travail", Sheet.ShowJobs);
            AddMenu(3, "Sorties", "sortie", Sheet.ShowActivities);

            // Catalogue.
            RectTransform catalog = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(1500f, 236f), Ui.Panel);
            hint = Ui.Label(catalog, new Rect(30f, 6f, 1000f, 54f), "", 25);
            Ui.Button(catalog, new Rect(1050f, 10f, 130f, 50f), "Murs", Ui.Card, () => game.Build.SelectTool(BuildTool.Wall), 22, "mur");
            Ui.Button(catalog, new Rect(1190f, 10f, 150f, 50f), "Vendre", Ui.Card, () => game.Build.SelectTool(BuildTool.Sell), 22, "vendre");
            Ui.Button(catalog, new Rect(1350f, 10f, 130f, 50f), "Fini", Ui.Green, () => game.Build.SetActive(false), 24);
            const float cardWidth = 172f;
            RectTransform strip = Ui.Scroll(catalog, new Rect(20f, 70f, 1460f, 156f), new Vector2(FurnitureCatalog.All.Count * cardWidth, 156f), true);
            for (int i = 0; i < FurnitureCatalog.All.Count; i++)
            {
                FurnitureDefinition definition = FurnitureCatalog.All[i];
                Image card = Ui.Box(strip, new Rect(i * cardWidth, 0f, cardWidth - 10f, 150f), Ui.Card);
                Ui.MakeClickable(card, () => game.Build.SelectFurniture(definition));
                Ui.Icon(card.transform, new Rect(54f, 12f, 54f, 54f), FurnitureIcons[definition.Id]);
                Ui.Label(card.transform, new Rect(4f, 70f, 154f, 36f), definition.Name, 20, null, TextAnchor.MiddleCenter);
                Ui.Label(card.transform, new Rect(4f, 104f, 154f, 36f), Ui.Money(definition.Price), 21, new Color(0.55f, 0.92f, 0.68f), TextAnchor.MiddleCenter);
            }
            RectTransform buildPurse = Ui.Anchored(build, Vector2.one, new Vector2(-20f, -16f), new Vector2(330f, 76f), Ui.Panel);
            Ui.Icon(buildPurse, new Rect(20f, 17f, 42f, 42f), "argent", new Color(0.55f, 0.92f, 0.68f));
            buildMoney = Ui.Label(buildPurse, new Rect(76f, 0f, 240f, 76f), "", 33);

            RectTransform actions = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 262f), new Vector2(372f, 96f), Ui.Panel);
            placing = actions.gameObject;
            Ui.Button(actions, new Rect(12f, 12f, 110f, 72f), null, Ui.Red, () => game.Build.SelectTool(BuildTool.None), 24, "fermer");
            Ui.Button(actions, new Rect(131f, 12f, 110f, 72f), null, Ui.Card, () => game.Build.Rotate(), 24, "tourner");
            Ui.Button(actions, new Rect(250f, 12f, 110f, 72f), null, Ui.Green, () => game.Build.Confirm(), 24, "ok");

            toast = Ui.Anchored(root, new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(720f, 62f), new Color(0.98f, 0.97f, 0.93f, 0.97f));
            message = Ui.Label(toast, new Rect(16f, 0f, 688f, 62f), "", 25, new Color(0.1f, 0.18f, 0.25f), TextAnchor.MiddleCenter);
            toast.GetComponent<Image>().raycastTarget = false;
            toast.gameObject.SetActive(false);
            world.Message += messages.Enqueue;
        }

        readonly Text buildMoney;

        void AddMenu(int index, string label, string icon, Action onClick)
        {
            RectTransform button = Ui.Anchored(live, new Vector2(1f, 0f), new Vector2(-20f - index * 134f, 16f), new Vector2(124f, 136f), Ui.Panel);
            Ui.MakeClickable(button.GetComponent<Image>(), onClick);
            Ui.Box(button, new Rect(22f, 12f, 80f, 80f), Ui.Accent, "_rond");
            Ui.Icon(button, new Rect(40f, 30f, 44f, 44f), icon);
            Ui.Label(button, new Rect(0f, 94f, 124f, 36f), label, 22, null, TextAnchor.MiddleCenter);
        }

        public void Dispose()
        {
            world.Message -= messages.Enqueue;
            UnityEngine.Object.Destroy(Root);
        }

        public void Tick()
        {
            if (live.gameObject.activeSelf == game.Build.Active) live.gameObject.SetActive(!game.Build.Active);
            if (build.gameObject.activeSelf != game.Build.Active) build.gameObject.SetActive(game.Build.Active);
            if (game.Build.Active)
            {
                hint.text = game.Build.Hint;
                buildMoney.text = Ui.Money(world.Money);
                if (placing.activeSelf != (game.Build.Tool == BuildTool.Buy)) placing.SetActive(game.Build.Tool == BuildTool.Buy);
            }

            SimAgent player = world.Player;
            clock.text = $"{world.Clock.DateLabel}   {world.Clock.TimeLabel}";
            money.text = Ui.Money(world.Money);
            charges.text = $"Fin du mois : {Ui.Money(world.MonthlyCharges + world.Debt)}";
            activity.text = player.QueuedCount > 0 ? $"{player.ActivityLabel} (+{player.QueuedCount})" : player.ActivityLabel;
            mood.color = Tint(player.Mood);
            bool canCancel = player.State != SimState.Idle && player.State != SimState.Away;
            if (cancel.activeSelf != canCancel) cancel.SetActive(canCancel);
            for (int i = 0; i < needRings.Length; i++)
            {
                float value = player.Needs[(NeedType)i];
                needRings[i].fillAmount = value / Needs.Max;
                needRings[i].color = Tint(value);
            }
            for (int i = 0; i < speedButtons.Length; i++)
                speedButtons[i].color = i == game.SpeedIndex ? Ui.Accent : Ui.Card;
            if (goalPanel.activeSelf != (world.CurrentGoal != null)) goalPanel.SetActive(world.CurrentGoal != null);
            if (world.CurrentGoal != null) goal.text = world.CurrentGoal.Text;

            if (world.PendingEvent != shownEvent)
            {
                shownEvent = world.PendingEvent;
                if (shownEvent != null)
                {
                    game.Build.SetActive(false);
                    Sheet.ShowEvent(shownEvent);
                }
            }
            TickMessages();
        }

        void TickMessages()
        {
            if (messages.Count > 0 && (!toast.gameObject.activeSelf || Time.unscaledTime > messageUntil - MessageSeconds + 1.2f))
            {
                message.text = messages.Dequeue();
                messageUntil = Time.unscaledTime + MessageSeconds;
                toast.gameObject.SetActive(true);
            }
            else if (toast.gameObject.activeSelf && Time.unscaledTime > messageUntil) toast.gameObject.SetActive(false);
        }

        static Color Tint(float value)
        {
            var orange = new Color(0.98f, 0.66f, 0.16f);
            return value < 50f ? Color.Lerp(Ui.Red, orange, value / 50f) : Color.Lerp(orange, new Color(0.3f, 0.82f, 0.45f), (value - 50f) / 50f);
        }
    }
}
