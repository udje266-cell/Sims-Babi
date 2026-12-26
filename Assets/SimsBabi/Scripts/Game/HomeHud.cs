using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Interface de la maison : portrait, besoins, argent, menus et catalogue.</summary>
    public sealed class HomeHud
    {
        static readonly string[] NeedIcons = { "faim", "energie", "hygiene", "vessie", "loisirs", "social" };
        static readonly Dictionary<string, string> FurnitureIcons = new Dictionary<string, string>
        {
            { "bed", "lit" }, { "bigbed", "lit" }, { "stove", "cuisine" }, { "fridge", "frigo" }, { "toilet", "vessie" }, { "shower", "douche" },
            { "sofa", "meuble" }, { "tv", "tele" }, { "radio", "radio" }, { "desk", "bureau" }, { "fan", "ventilo" }, { "table", "table" },
            { "plant", "plante" }, { "lamp", "lampe" },
        };

        readonly World world;
        readonly BuildMode builder;
        readonly RectTransform live, build;
        readonly Text clock, money, charges, activity, goal, hint, buildMoney;
        readonly Image mood;
        readonly Image[] needRings = new Image[Needs.Count];
        readonly GameObject placing, cancel, goalPanel;

        public GameObject Root { get; }

        public HomeHud(RectTransform parent, OnlineClient client, BuildMode builder, Sheet sheet, Action openAccount)
        {
            world = client.World;
            this.builder = builder;
            RectTransform root = Ui.Fill(parent, "Maison");
            Root = root.gameObject;
            live = Ui.Fill(root, "Vie");
            build = Ui.Fill(root, "Aménagement");

            // Portrait et activité.
            RectTransform portrait = Ui.Anchored(live, new Vector2(0f, 1f), new Vector2(20f, -16f), new Vector2(430f, 104f), Ui.Panel);
            mood = Ui.Box(portrait, new Rect(10f, 10f, 84f, 84f), Ui.Green, "_rond");
            Ui.Icon(mood.transform, new Rect(16f, 16f, 52f, 52f), "humeur");
            Ui.Label(portrait, new Rect(108f, 10f, 260f, 44f), world.Player.Name, 32);
            activity = Ui.Label(portrait, new Rect(108f, 52f, 262f, 40f), "", 22, Ui.Muted);
            cancel = Ui.Button(portrait, new Rect(366f, 26f, 52f, 52f), null, Ui.Card, () => client.Do(ActionKind.CancelOrders), 20, "fermer").gameObject;

            RectTransform goalRect = Ui.Anchored(live, new Vector2(0f, 1f), new Vector2(20f, -130f), new Vector2(430f, 56f), new Color(0.96f, 0.5f, 0.1f, 0.95f));
            goalPanel = goalRect.gameObject;
            Ui.Icon(goalRect, new Rect(16f, 13f, 30f, 30f), "drapeau");
            goal = Ui.Label(goalRect, new Rect(58f, 0f, 365f, 56f), "", 22);

            // Heure commune à tous les joueurs.
            RectTransform time = Ui.Anchored(live, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(350f, 76f), Ui.Panel);
            clock = Ui.Label(time, new Rect(0f, 0f, 350f, 76f), "", 27, null, TextAnchor.MiddleCenter);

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

            AddMenu(0, "Rue", "groupe", () => client.Do(ActionKind.GoOut), Ui.Green);
            AddMenu(1, "Meubles", "meuble", () => builder.SetActive(true), Ui.Accent);
            AddMenu(2, "Budget", "maison", sheet.ShowBudget, Ui.Accent);
            AddMenu(3, "Travail", "travail", sheet.ShowJobs, Ui.Accent);
            AddMenu(4, "Sorties", "sortie", sheet.ShowActivities, Ui.Accent);
            RectTransform account = Ui.Anchored(live, Vector2.one, new Vector2(-20f, -130f), new Vector2(170f, 60f), Ui.Panel);
            Ui.MakeClickable(account.GetComponent<Image>(), openAccount);
            Ui.Icon(account, new Rect(16f, 14f, 32f, 32f), "humeur");
            Ui.Label(account, new Rect(58f, 0f, 108f, 60f), "Compte", 23);

            // Catalogue.
            RectTransform catalog = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(1500f, 236f), Ui.Panel);
            hint = Ui.Label(catalog, new Rect(30f, 6f, 1000f, 54f), "", 25);
            Ui.Button(catalog, new Rect(1050f, 10f, 130f, 50f), "Murs", Ui.Card, () => builder.SelectTool(BuildTool.Wall), 22, "mur");
            Ui.Button(catalog, new Rect(1190f, 10f, 150f, 50f), "Vendre", Ui.Card, () => builder.SelectTool(BuildTool.Sell), 22, "vendre");
            Ui.Button(catalog, new Rect(1350f, 10f, 130f, 50f), "Fini", Ui.Green, () => builder.SetActive(false), 24);
            const float cardWidth = 172f;
            RectTransform strip = Ui.Scroll(catalog, new Rect(20f, 70f, 1460f, 156f), new Vector2(FurnitureCatalog.All.Count * cardWidth, 156f), true);
            for (int i = 0; i < FurnitureCatalog.All.Count; i++)
            {
                FurnitureDefinition definition = FurnitureCatalog.All[i];
                Image card = Ui.Box(strip, new Rect(i * cardWidth, 0f, cardWidth - 10f, 150f), Ui.Card);
                Ui.MakeClickable(card, () => builder.SelectFurniture(definition));
                Ui.Icon(card.transform, new Rect(54f, 12f, 54f, 54f), FurnitureIcons[definition.Id]);
                Ui.Label(card.transform, new Rect(4f, 70f, 154f, 36f), definition.Name, 20, null, TextAnchor.MiddleCenter);
                Ui.Label(card.transform, new Rect(4f, 104f, 154f, 36f), Ui.Money(definition.Price), 21, new Color(0.55f, 0.92f, 0.68f), TextAnchor.MiddleCenter);
            }
            RectTransform buildPurse = Ui.Anchored(build, Vector2.one, new Vector2(-20f, -16f), new Vector2(330f, 76f), Ui.Panel);
            Ui.Icon(buildPurse, new Rect(20f, 17f, 42f, 42f), "argent", new Color(0.55f, 0.92f, 0.68f));
            buildMoney = Ui.Label(buildPurse, new Rect(76f, 0f, 240f, 76f), "", 33);

            RectTransform actions = Ui.Anchored(build, new Vector2(0.5f, 0f), new Vector2(0f, 262f), new Vector2(372f, 96f), Ui.Panel);
            placing = actions.gameObject;
            Ui.Button(actions, new Rect(12f, 12f, 110f, 72f), null, Ui.Red, () => builder.SelectTool(BuildTool.None), 24, "fermer");
            Ui.Button(actions, new Rect(131f, 12f, 110f, 72f), null, Ui.Card, () => builder.Rotate(), 24, "tourner");
            Ui.Button(actions, new Rect(250f, 12f, 110f, 72f), null, Ui.Green, () => builder.Confirm(), 24, "ok");
        }

        void AddMenu(int index, string label, string icon, Action onClick, Color color)
        {
            RectTransform button = Ui.Anchored(live, new Vector2(1f, 0f), new Vector2(-20f - index * 134f, 16f), new Vector2(124f, 136f), Ui.Panel);
            Ui.MakeClickable(button.GetComponent<Image>(), onClick);
            Ui.Box(button, new Rect(22f, 12f, 80f, 80f), color, "_rond");
            Ui.Icon(button, new Rect(40f, 30f, 44f, 44f), icon);
            Ui.Label(button, new Rect(0f, 94f, 124f, 36f), label, 22, null, TextAnchor.MiddleCenter);
        }

        public void Tick(GameClock now)
        {
            if (live.gameObject.activeSelf == builder.Active) live.gameObject.SetActive(!builder.Active);
            if (build.gameObject.activeSelf != builder.Active) build.gameObject.SetActive(builder.Active);
            if (builder.Active)
            {
                hint.text = builder.Hint;
                buildMoney.text = Ui.Money(world.Money);
                if (placing.activeSelf != (builder.Tool == BuildTool.Buy)) placing.SetActive(builder.Tool == BuildTool.Buy);
            }

            SimAgent player = world.Player;
            clock.text = $"{now.DateLabel}   {now.TimeLabel}";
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
            if (goalPanel.activeSelf != (world.CurrentGoal != null)) goalPanel.SetActive(world.CurrentGoal != null);
            if (world.CurrentGoal != null) goal.text = world.CurrentGoal.Text;
        }

        static Color Tint(float value)
        {
            var orange = new Color(0.98f, 0.66f, 0.16f);
            return value < 50f ? Color.Lerp(Ui.Red, orange, value / 50f) : Color.Lerp(orange, new Color(0.3f, 0.82f, 0.45f), (value - 50f) / 50f);
        }
    }
}
