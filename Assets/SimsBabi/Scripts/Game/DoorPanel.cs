using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La porte de la maison, ceux qui y sont, et le compte. Les amis sont dans SocialScreen.</summary>
    public sealed class DoorPanel
    {
        const float Width = 720f, Height = 640f, Header = 116f, RowStep = 112f, Inside = Width - 36f;

        readonly OnlineClient client;
        readonly Action openAccount, openHousehold, openSettings;
        readonly RectTransform panel;
        string shownHome = "";

        public bool IsOpen => panel.gameObject.activeSelf;

        public DoorPanel(Transform parent, OnlineClient client, Vector2 offset, Action onHousehold, Action onAccount, Action onSettings)
        {
            this.client = client;
            openHousehold = onHousehold;
            openAccount = onAccount;
            openSettings = onSettings;
            panel = Ui.Anchored(parent, Vector2.zero, offset, new Vector2(Width, Height), Ui.Window, "Porte");
            panel.gameObject.SetActive(false);
        }

        public void Open()
        {
            panel.gameObject.SetActive(true);
            Build();
        }

        public void Close() => panel.gameObject.SetActive(false);

        public void Tick()
        {
            if (IsOpen && shownHome != HomeState) Build();
        }

        void Build()
        {
            Ui.Clear(panel);
            Ui.Label(panel, new Rect(28f, 14f, 170f, 88f), "Ma porte", Ui.Heading);
            Ui.Button(panel, new Rect(196f, 14f, 164f, 88f), "Réglages", Ui.Card, () =>
            {
                Close();
                openSettings();
            }, Ui.Small);
            Ui.Button(panel, new Rect(Width - 350f, 14f, 230f, 88f), "Mon compte", Ui.Card, () =>
            {
                Close();
                openAccount();
            }, Ui.Small, "cadenas");
            Ui.CloseButton(panel, Width, Close);
            BuildHome();
        }

        string HomeState
        {
            get
            {
                string state = $"{client.World.IsHomeOpen} {client.World.LendsBedAndShower} {client.World.Household.All.Count} {client.FlatVersion}";
                foreach (SimAgent sim in client.World.Sims) state += " " + sim.Id;
                return state;
            }
        }

        /// <summary>Qui peut entrer, et qui est là.</summary>
        void BuildHome()
        {
            shownHome = HomeState;
            World world = client.World;
            void Switch(float at, string label, string detail, bool isOn, bool open, bool lends)
            {
                Image row = Ui.Box(panel, new Rect(18f, at, Inside, RowStep - 10f), Ui.Card);
                Ui.Label(row.transform, new Rect(24f, 6f, 480f, 50f), label, Ui.Body);
                Ui.Label(row.transform, new Rect(24f, 52f, 480f, 38f), detail, Ui.Small, Ui.Muted);
                Ui.Button(row.transform, new Rect(Inside - 156f, 5f, 144f, Ui.Touch), isOn ? "Oui" : "Non", isOn ? Ui.Accent : Ui.Card, () =>
                    client.Do(ActionKind.SetAccess, "", (open ? 1 : 0) | (lends ? 2 : 0)));
            }
            bool isOpen = world.IsHomeOpen, isLent = world.LendsBedAndShower;
            Switch(Header, "Porte ouverte aux amis", isOpen ? "Ils entrent quand tu joues" : "Personne n'entre", isOpen, !isOpen, isLent);
            Switch(Header + RowStep, "Prêter le lit et la douche", isLent ? "Ils peuvent dormir chez toi" : "Le reste de la maison leur sert", isLent, isOpen, !isLent);

            Image mates = Ui.Box(panel, new Rect(18f, Header + 2f * RowStep, Inside, RowStep - 10f), Ui.Card);
            int living = world.Household.All.Count + (client.FlatmateId.Length > 0 && client.IsFlatHost ? 1 : 0);
            Ui.Label(mates.transform, new Rect(24f, 6f, 460f, 50f), "Ma maisonnée", Ui.Body);
            Ui.Label(mates.transform, new Rect(24f, 52f, 480f, 38f), client.FlatAsker.Length > 0 ? $"{client.FlatAsker} te propose d'habiter ensemble"
                : living == 0 ? "Vivre avec un proche ou un ami" : living == 1 ? "Une personne habite avec toi" : $"{living} personnes habitent avec toi", Ui.Small, client.FlatAsker.Length > 0 ? Ui.GoldEdge : Ui.Muted);
            Ui.Button(mates.transform, new Rect(Inside - 156f, 5f, 144f, Ui.Touch), "Voir", client.FlatAsker.Length > 0 ? Ui.Accent : Ui.Card, () => openHousehold());

            const float top = Header + 3f * RowStep;
            Ui.Label(panel, new Rect(24f, top, Inside, 48f), $"Chez toi en ce moment : {world.VisitorCount}/{World.MaxVisitors}", Ui.Small, Ui.Muted);
            RectTransform list = Ui.Scroll(panel, new Rect(18f, top + 52f, Inside, Height - top - 68f), new Vector2(Inside, world.VisitorCount * RowStep));
            float y = 0f;
            foreach (SimAgent sim in world.Sims)
            {
                if (!sim.IsVisitor) continue;
                string id = sim.Id;
                Image row = Ui.Box(list, new Rect(0f, y, Inside, RowStep - 10f), Ui.Card);
                Ui.Label(row.transform, new Rect(24f, 0f, 380f, RowStep - 10f), sim.Name, Ui.Body);
                Ui.Button(row.transform, new Rect(Inside - 246f, 5f, 234f, Ui.Touch), "Faire sortir", Ui.Card, () => client.Do(ActionKind.SeeOff, id));
                y += RowStep;
            }
        }
    }
}
