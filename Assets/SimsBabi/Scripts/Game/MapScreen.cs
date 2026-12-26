using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Choix du logement sur la vraie carte. Le budget décide des communes accessibles.</summary>
    public sealed class MapScreen
    {
        static readonly Color Water = new Color(0.2f, 0.5f, 0.66f);
        static readonly Color Affordable = new Color(0.3f, 0.68f, 0.4f);
        static readonly Color TooExpensive = new Color(0.62f, 0.5f, 0.47f);
        static readonly Color Outside = new Color(0.55f, 0.66f, 0.6f);
        static readonly string[] FloodLabels = { "Rarement inondé", "Peu d'inondations", "Inondations en saison des pluies", "Très exposé aux inondations" };

        readonly OnlineClient client;
        readonly World world;
        readonly Action closed;
        readonly GameObject root;
        readonly RectTransform detail;
        readonly MapGraphic graphic;
        // Le nouveau logement arrive juste après la réponse : on laisse ce délai avant de rendre la main.
        const float AnswerSeconds = 1f;
        Commune selected;
        float answeredAt;
        bool isWaiting;

        /// <param name="onClosed">Appelé quand le joueur ferme la carte.</param>
        public MapScreen(RectTransform parent, OnlineClient client, Action onClosed)
        {
            this.client = client;
            world = client.World;
            closed = onClosed;

            RectTransform screen = Ui.Fill(parent, "Carte");
            root = screen.gameObject;
            // Déborde sous l'encoche pour couvrir tout l'écran.
            screen.offsetMin = Vector2.one * -200f;
            screen.offsetMax = Vector2.one * 200f;
            root.AddComponent<Image>().color = Water;
            RectTransform content = Ui.Fill(screen, "Contenu");
            content.offsetMin = Vector2.one * 200f;
            content.offsetMax = Vector2.one * -200f;

            RectTransform mapArea = Ui.Fill(content, "Fond de carte");
            mapArea.offsetMin = new Vector2(24f, 40f);
            mapArea.offsetMax = new Vector2(-600f, -84f);
            CityMap map = CityMap.Parse(Resources.Load<TextAsset>(world.City.Id + "_carte").text);
            graphic = mapArea.gameObject.AddComponent<MapGraphic>();
            graphic.Initialize(map, ColorOf, area => Select(area.CommuneId));

            foreach (Commune commune in world.City.Communes)
            {
                RectTransform label = Ui.Rect(mapArea, commune.Name);
                label.anchorMin = label.anchorMax = new Vector2(0.5f, 0.5f);
                label.sizeDelta = new Vector2(170f, 44f);
                label.anchoredPosition = graphic.ToLocal(commune.X, commune.Y) - graphic.rectTransform.rect.center;
                Text text = Ui.Label(label, new Rect(0f, 0f, 170f, 44f), commune.Name, 21, null, TextAnchor.MiddleCenter);
                var outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.05f, 0.15f, 0.15f, 0.8f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            Ui.Label(content, new Rect(32f, 10f, 700f, 60f), "Où veux-tu habiter ?", 42);
            Ui.Label(Ui.Anchored(content, Vector2.zero, new Vector2(24f, 6f), new Vector2(600f, 28f), Color.clear),
                new Rect(0f, 0f, 600f, 28f), "Carte © les contributeurs d'OpenStreetMap", 17, new Color(1f, 1f, 1f, 0.8f));
            detail = Ui.Anchored(content, new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(560f, 860f), Ui.Panel);
            ShowBudget();
        }

        Color ColorOf(string communeId)
        {
            Commune commune = world.City.Find(communeId);
            if (commune == null) return Outside;
            if (commune == selected) return Ui.Accent;
            for (int i = 0; i < Housing.Count; i++)
                if (world.CanAfford(commune, (HousingType)i)) return Affordable;
            return TooExpensive;
        }

        void Select(string communeId)
        {
            if (isWaiting && client.IsWaiting) return;
            isWaiting = false;
            bool isUnknown = communeId != null;
            selected = world.City.Find(communeId);
            graphic.SetVerticesDirty();
            Ui.Clear(detail);
            if (selected == null)
            {
                ShowBudget();
                if (isUnknown) Ui.Label(detail, new Rect(36f, 600f, 490f, 60f), "Cette zone n'est pas encore jouable.", 26, Ui.Accent);
                return;
            }

            AddHeader();
            Ui.Label(detail, new Rect(36f, 112f, 490f, 60f), selected.Name, 46);
            Ui.Label(detail, new Rect(36f, 172f, 490f, 80f), selected.Description, 23, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Icon(detail, new Rect(36f, 256f, 32f, 32f), "pluie", Ui.Muted);
            Ui.Label(detail, new Rect(80f, 252f, 450f, 40f), FloodLabels[selected.FloodRisk], 22, Ui.Muted);

            float y = 306f;
            for (int i = 0; i < Housing.Count; i++)
            {
                var type = (HousingType)i;
                if (!selected.Offers(type)) continue;
                bool isHome = world.LivesIn(selected, type);
                bool affordable = world.CanAfford(selected, type) && !isHome;
                Image card = Ui.Box(detail, new Rect(24f, y, 512f, 112f), Ui.Card);
                Ui.Label(card.transform, new Rect(22f, 8f, 320f, 36f), Housing.Label(type), 25);
                Ui.Label(card.transform, new Rect(22f, 41f, 320f, 32f), $"{Ui.Money(selected.Rent(type))} par mois", 22, Ui.Muted);
                Ui.Label(card.transform, new Rect(22f, 71f, 320f, 32f), $"À l'entrée : {Ui.Money(selected.EntryCost(type))}", 22,
                    affordable || isHome ? Ui.Muted : new Color(1f, 0.6f, 0.5f));
                Ui.Button(card.transform, new Rect(344f, 24f, 152f, 64f), isHome ? "Chez toi" : affordable ? "Emménager" : "Trop cher",
                    affordable ? Ui.Green : Ui.Disabled, affordable ? () => MoveIn(type) : (Action)null, 23);
                y += 122f;
            }
            Ui.Label(detail, new Rect(36f, 796f, 490f, 50f), "Entrée = 2 mois de caution, 2 d'avance, 1 d'agence.", 20, Ui.Muted);
        }

        void AddHeader()
        {
            Image purse = Ui.Box(detail, new Rect(24f, 24f, 390f, 72f), Ui.Card);
            Ui.Icon(purse.transform, new Rect(18f, 18f, 36f, 36f), "argent", Ui.Green);
            Ui.Label(purse.transform, new Rect(68f, 0f, 310f, 72f), Ui.Money(world.MovingBudget), 32);
            if (world.HasHome) Ui.Button(detail, new Rect(464f, 24f, 72f, 72f), null, Ui.Card, Close, 26, "fermer");
        }

        void ShowBudget()
        {
            AddHeader();
            string advice = world.HasHome
                ? "Ce montant compte ta caution actuelle, et la revente des meubles s'y ajoutera au départ."
                : "C'est tout ce que tu as. Garde de quoi manger et te déplacer jusqu'à ta première paie.";
            Ui.Label(detail, new Rect(36f, 120f, 490f, 120f), advice, 25, Ui.Muted, TextAnchor.UpperLeft);
            Legend(270f, Affordable, "Au moins un logement dans ton budget");
            Legend(324f, TooExpensive, "Trop cher pour l'instant");
            Legend(378f, Outside, "Bientôt");
            Ui.Label(detail, new Rect(36f, 450f, 490f, 60f), "Touche une commune pour voir ses loyers.", 26);

            if (world.CanStayWithFamily)
                Ui.Button(detail, new Rect(24f, 760f, 512f, 76f), "Dormir chez un parent (gratuit)", Ui.Accent, () =>
                {
                    client.Do(ActionKind.StayWithFamily);
                    ShowWaiting();
                });
        }

        void Legend(float y, Color color, string text)
        {
            Ui.Box(detail, new Rect(36f, y, 36f, 36f), color, "_rond");
            Ui.Label(detail, new Rect(88f, y - 4f, 450f, 44f), text, 23);
        }

        void MoveIn(HousingType type)
        {
            client.Do(ActionKind.MoveHome, selected.Id, (int)type);
            ShowWaiting();
        }

        /// <summary>Rend la main si le serveur a répondu sans donner les clés.</summary>
        public void Tick()
        {
            if (!isWaiting) return;
            if (client.IsWaiting) answeredAt = float.MaxValue;
            else if (answeredAt == float.MaxValue) answeredAt = Time.unscaledTime;
            else if (Time.unscaledTime > answeredAt + AnswerSeconds) Select(selected?.Id);
        }

        /// <summary>Le serveur décide : la carte se ferme quand il confirme, et on ne peut pas payer deux fois.</summary>
        void ShowWaiting()
        {
            isWaiting = true;
            answeredAt = float.MaxValue;
            Ui.Clear(detail);
            Ui.Label(detail, new Rect(36f, 360f, 490f, 120f), "Remise des clés…", 34, null, TextAnchor.MiddleCenter);
        }

        void Close()
        {
            Dispose();
            closed();
        }

        public void Dispose() => UnityEngine.Object.Destroy(root);
    }
}
