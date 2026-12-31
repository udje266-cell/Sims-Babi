using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Choix du logement sur la vraie carte. Le budget décide des communes accessibles.</summary>
    public sealed class MapScreen
    {
        static readonly Color Water = new Color(0.17f, 0.37f, 0.55f);
        internal static readonly Color Affordable = new Color(0.19f, 0.56f, 0.49f);
        internal static readonly Color TooExpensive = new Color(0.46f, 0.37f, 0.42f);
        internal static readonly Color Chosen = new Color(0.27f, 0.49f, 0.85f);
        internal static readonly Color Outside = new Color(0.27f, 0.34f, 0.43f);
        static readonly string[] FloodLabels = { "Jamais inondé", "Peu inondé", "Inondable", "Très inondé" };
        static readonly string[] PowerLabels = { "Courant stable", "Coupures rares", "Des coupures", "Délestages" };

        const float DetailWidth = 580f, DetailHeight = 860f;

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

            root = Cover(parent, "Carte", out RectTransform content).gameObject;
            graphic = AddMap(content, DetailWidth, world, ColorOf, Select);
            Ui.Label(content, new Rect(32f, 10f, 700f, 60f), "Où veux-tu habiter ?", Ui.Title);
            detail = Ui.Anchored(content, new Vector2(1f, 0.5f), new Vector2(-Ui.Margin, 0f), new Vector2(DetailWidth, DetailHeight), Ui.Window);
            ShowBudget();
        }

        /// <summary>Une page qui couvre tout l'écran, encoche comprise.</summary>
        internal static RectTransform Cover(RectTransform parent, string name, out RectTransform content)
        {
            RectTransform screen = Ui.Fill(parent, name);
            screen.offsetMin = Vector2.one * -200f;
            screen.offsetMax = Vector2.one * 200f;
            screen.gameObject.AddComponent<Image>().color = Water;
            content = Ui.Fill(screen, "Contenu");
            content.offsetMin = Vector2.one * 200f;
            content.offsetMax = Vector2.one * -200f;
            return screen;
        }

        /// <summary>La carte de la ville, avec les noms des communes, à gauche d'une fiche.</summary>
        internal static MapGraphic AddMap(RectTransform content, float detailWidth, World world, Func<string, Color> colorOf, Action<string> select)
        {
            RectTransform mapArea = Ui.Fill(content, "Fond de carte");
            mapArea.offsetMin = new Vector2(24f, 40f);
            mapArea.offsetMax = new Vector2(-detailWidth - 40f, -84f);
            CityMap map = CityMap.Parse(Resources.Load<TextAsset>(world.City.Id + "_carte").text);
            MapGraphic graphic = mapArea.gameObject.AddComponent<MapGraphic>();
            graphic.Initialize(map, colorOf, area => select(area.CommuneId));

            var placed = new List<Rect>();
            foreach (Commune commune in world.City.Communes)
            {
                Vector2? spot = FreeSpot(graphic.ToLocal(commune.X, commune.Y) - graphic.rectTransform.rect.center, commune.Name.Length * 14f, placed);
                if (spot == null) continue;
                RectTransform label = Ui.Rect(mapArea, commune.Name);
                label.anchorMin = label.anchorMax = new Vector2(0.5f, 0.5f);
                label.sizeDelta = new Vector2(190f, 44f);
                label.anchoredPosition = spot.Value;
                Text text = Ui.Label(label, new Rect(0f, 0f, 190f, 44f), commune.Name, Ui.Small, null, TextAnchor.MiddleCenter);
                var outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.05f, 0.15f, 0.15f, 0.8f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            Ui.Label(Ui.Anchored(content, Vector2.zero, new Vector2(24f, 4f), new Vector2(600f, 34f), Color.clear),
                new Rect(0f, 0f, 600f, 34f), "Carte © les contributeurs d'OpenStreetMap", 24, new Color(1f, 1f, 1f, 0.8f));
            return graphic;
        }

        /// <summary>
        /// Place un nom au plus près de sa commune, sans recouvrir ceux déjà posés.
        /// Nul s'il n'y a pas la place (petite carte) : le nom s'affiche alors quand on touche la commune.
        /// </summary>
        internal static Vector2? FreeSpot(Vector2 wanted, float width, List<Rect> placed)
        {
            const float height = 30f, step = 6f, farthest = 42f;
            for (float distance = 0f; distance <= farthest; distance += step)
                for (int side = -1; side <= 1; side += 2)
                {
                    var center = new Vector2(wanted.x, wanted.y + side * distance);
                    var area = new Rect(center.x - width / 2f, center.y - height / 2f, width, height);
                    if (!IsFree(area, placed)) continue;
                    placed.Add(area);
                    return center;
                }
            return null;
        }

        static bool IsFree(Rect area, List<Rect> placed)
        {
            foreach (Rect other in placed)
                if (area.xMin < other.xMax && area.xMax > other.xMin && area.yMin < other.yMax && area.yMax > other.yMin) return false;
            return true;
        }

        Color ColorOf(string communeId)
        {
            Commune commune = world.City.Find(communeId);
            if (commune == null) return Outside;
            if (commune == selected) return Chosen;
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
                if (isUnknown) Ui.Label(detail, new Rect(36f, 690f, 510f, 60f), "Cette zone n'est pas encore jouable.", Ui.Body, Ui.Warning);
                return;
            }

            AddHeader();
            Ui.Label(detail, new Rect(36f, 118f, 510f, 56f), selected.Name, Ui.Title);
            Ui.Label(detail, new Rect(36f, 176f, 510f, 72f), selected.Description, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            AddRisk(36f, "pluie", FloodLabels[selected.FloodRisk], selected.FloodRisk);
            AddRisk(300f, "energie", PowerLabels[selected.PowerCuts], selected.PowerCuts);

            float y = 304f;
            if (world.WhyCannotMove != null)
            {
                Ui.Label(detail, new Rect(36f, y + 20f, 510f, 160f), world.WhyCannotMove, Ui.Body, Ui.Warning, TextAnchor.UpperLeft);
                return;
            }
            for (int i = 0; i < Housing.Count; i++)
            {
                var type = (HousingType)i;
                if (!selected.Offers(type)) continue;
                bool isHome = client.MyProperties.LeaseId.Length == 0 && world.LivesIn(selected, type);
                bool affordable = world.CanAfford(selected, type) && !isHome;
                var area = new Rect(20f, y, DetailWidth - 40f, 128f);
                Image card = Ui.Box(detail, area, Ui.Card);
                Ui.Label(card.transform, new Rect(22f, 6f, 340f, 42f), Housing.Label(type), 27);
                Ui.Label(card.transform, new Rect(22f, 46f, 340f, 38f), $"{Ui.Money(selected.Rent(type))} par mois", Ui.Small, Ui.Muted);
                int missing = world.EntryCost(selected, type) - world.MovingBudget;
                Ui.Label(card.transform, new Rect(22f, 84f, 340f, 38f), affordable || isHome ? $"À l'entrée : {Ui.Money(world.EntryCost(selected, type))}" : $"Il manque {Ui.Money(missing)}",
                    Ui.Small, affordable ? Ui.Gain : isHome ? Ui.Muted : Ui.Warning);
                if (affordable) Ui.Button(card.transform, new Rect(346f, 18f, 180f, Ui.Touch - 4f), "Emménager", Ui.Accent, () => MoveIn(type), 27);
                else if (isHome) Ui.Badge(card.transform, new Rect(366f, 42f, 150f, 44f), "Chez toi", Ui.Accent);
                else Ui.Icon(card.transform, new Rect(424f, 42f, 44f, 44f), "cadenas", Ui.Muted);
                if (isHome) Ui.Outline(detail, area, Ui.Accent);
                y += 136f;
            }
        }

        void AddRisk(float x, string icon, string label, int risk)
        {
            Color color = risk >= 2 ? Ui.Warning : Ui.Muted;
            Ui.Icon(detail, new Rect(x, 257f, 34f, 34f), icon, color);
            Ui.Label(detail, new Rect(x + 46f, 252f, 210f, 44f), label, Ui.Small, color);
        }

        void AddHeader()
        {
            Image purse = Ui.Box(detail, new Rect(20f, 20f, 400f, 84f), Ui.Card);
            Ui.Icon(purse.transform, new Rect(22f, 20f, 44f, 44f), "argent", Ui.Gain);
            Ui.Label(purse.transform, new Rect(82f, 0f, 310f, 84f), Ui.Money(world.MovingBudget), 36);
            if (world.HasHome) Ui.CloseButton(detail, DetailWidth, Close);
        }

        void ShowBudget()
        {
            AddHeader();
            string advice = world.HasHome
                ? "Ce montant compte ta caution actuelle, et la revente des meubles s'y ajoutera au départ."
                : "C'est tout ce que tu as. Garde de quoi manger et te déplacer jusqu'à ta première paie.";
            Ui.Label(detail, new Rect(36f, 126f, 510f, 124f), advice, 27, Ui.Muted, TextAnchor.UpperLeft);
            Legend(detail, 268f, Affordable, "Un logement dans ton budget");
            Legend(detail, 328f, TooExpensive, "Trop cher pour l'instant");
            Legend(detail, 388f, Outside, "Bientôt");
            Ui.Label(detail, new Rect(36f, 466f, 510f, 80f), "Touche une commune pour voir ses loyers.", Ui.Body, null, TextAnchor.UpperLeft);
            Ui.Label(detail, new Rect(36f, 566f, 510f, 110f), "L'entrée compte 2 mois de caution, 2 mois d'avance et 1 mois d'agence.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);

            if (world.CanStayWithFamily)
                Ui.Button(detail, new Rect(20f, 744f, DetailWidth - 40f, 96f), "Dormir chez un parent, gratuit", Ui.Card, () =>
                {
                    client.Do(ActionKind.StayWithFamily);
                    ShowWaiting();
                });
        }

        internal static void Legend(RectTransform detail, float y, Color color, string text)
        {
            Ui.Box(detail, new Rect(36f, y, 42f, 42f), color, "_rond");
            Ui.Label(detail, new Rect(96f, y - 3f, 450f, 48f), text, 26);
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
            Ui.Label(detail, new Rect(36f, 360f, 510f, 120f), "Remise des clés…", 36, null, TextAnchor.MiddleCenter);
        }

        void Close()
        {
            Dispose();
            closed();
        }

        public void Dispose() => UnityEngine.Object.Destroy(root);
    }
}
