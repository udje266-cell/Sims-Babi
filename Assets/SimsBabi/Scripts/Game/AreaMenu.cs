using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Les quartiers et les cités de la commune où l'on est : ce qui s'y vend, et y aller à pied ou au volant, sans rien payer.</summary>
    public sealed class AreaMenu
    {
        const float Width = 720f, Header = 112f, Pad = 18f, Row = 104f, Inside = Width - 2f * Pad, ListHeight = 6f * Row;
        const int MaxBlocks = 60;

        readonly OnlineClient client;
        readonly RectTransform panel;

        /// <summary>La cité dont on choisit la tranche, ou null.</summary>
        Area chosen;
        int drawn;

        public bool IsOpen => panel.gameObject.activeSelf;

        public AreaMenu(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header + ListHeight + Pad), Ui.Window, "Quartiers");
            panel.gameObject.SetActive(false);
        }

        public void Close() => panel.gameObject.SetActive(false);

        public void Open()
        {
            chosen = null;
            client.Do(ActionKind.AskLots, client.StreetCommuneId);
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        public void Tick()
        {
            if (IsOpen && drawn != client.SalesVersion) Draw();
        }

        void Draw()
        {
            drawn = client.SalesVersion;
            Ui.Clear(panel);
            Ui.CloseButton(panel, Width, Close);
            if (chosen != null && client.SalesOf(chosen.Id) != null) DrawBlocks();
            else DrawAreas();
        }

        void DrawAreas()
        {
            string here = client.StreetCommuneId;
            Commune commune = client.World.City.Find(Area.ParentId(here));
            Ui.Label(panel, new Rect(26f, 14f, Width - 140f, 86f), $"Quartiers et centres, {commune.Name}", Ui.Heading);
            var areas = new List<Area>();
            foreach (Area area in client.World.City.Areas)
                if (area.Parent == commune) areas.Add(area);
            // D'abord chez soi, puis les cités : c'est là qu'on achète.
            Area home = client.World.HomeLot?.Area;
            int Rank(Area area) => area == home ? 0 : area.IsEstate ? 1 : area.IsCenter ? 3 : 2;
            areas.Sort((a, b) => Rank(a) != Rank(b) ? Rank(a).CompareTo(Rank(b)) : string.CompareOrdinal(a.Name, b.Name));
            bool isAway = Area.IsArea(here);
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, Header, Inside, ListHeight), new Vector2(Inside, (areas.Count + (isAway ? 1 : 0)) * Row));
            int index = 0;
            if (isAway) DrawRow(list, index++, "carte", $"Centre de {commune.Name}", "Les grandes rues et les autres communes", "", () => Go(commune.Id, 1));
            foreach (Area area in areas)
            {
                Area shown = area;
                AreaSales sale = client.SalesOf(area.Id);
                bool isOne = sale == null || sale.Blocks <= 1;
                DrawRow(list, index++, area.IsEstate ? "maison" : area.IsCenter ? "courses" : "carte", area.Name, area.IsCenter ? "Centre commercial" : Stock(sale), area == home ? "Chez toi" : isOne && area.Id == here ? "Tu es ici" : isOne ? "" : area.IsEstate ? $"{sale.Blocks} tranches" : $"{sale.Blocks} îlots", () =>
                {
                    if (isOne)
                    {
                        Go(shown.Id, 1);
                        return;
                    }
                    chosen = shown;
                    Draw();
                });
            }
        }

        void DrawBlocks()
        {
            AreaSales sale = client.SalesOf(chosen.Id);
            Ui.Label(panel, new Rect(26f, 14f, Width - 140f, 86f), chosen.Name, Ui.Heading);
            Lot home = client.World.HomeLot;
            var blocks = new List<int>();
            void Add(int block)
            {
                if (blocks.Count < MaxBlocks && !blocks.Contains(block)) blocks.Add(block);
            }
            if (home != null && home.Area == chosen) Add(home.Block);
            foreach (Lot lot in sale.Free) Add(lot.Block);
            for (int block = 1; block <= sale.Blocks && blocks.Count < MaxBlocks; block++) Add(block);
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, Header, Inside, ListHeight), new Vector2(Inside, blocks.Count * Row));
            for (int i = 0; i < blocks.Count; i++)
            {
                int block = blocks[i];
                bool isHome = home != null && home.Area == chosen && home.Block == block, isHere = client.StreetCommuneId == chosen.Id && client.StreetBlock == block;
                string label = chosen.BlockLabel(block);
                DrawRow(list, i, isHome ? "maison" : "carte", char.ToUpperInvariant(label[0]) + label.Substring(1), Stock(sale, block), isHome ? "Chez toi" : isHere ? "Tu es ici" : "", () => Go(chosen.Id, block));
            }
        }

        /// <summary>Au volant : le GPS mène jusqu'au panneau du quartier.</summary>
        public Action<string, int> Drive { private get; set; }

        void Go(string id, int block)
        {
            if (client.IsDriving && Drive != null && id != client.StreetCommuneId) Drive(id, block);
            // À pied, on y est tout de suite ; d'une tranche à l'autre d'une cité aussi.
            else client.Do(ActionKind.GoToArea, id, block);
            Close();
        }

        /// <summary>« 5 maisons et 3 terrains à vendre ».</summary>
        /// <param name="block">Une seule tranche, ou 0 pour toutes.</param>
        /// <param name="isShort">Sans « à vendre », pour l'écran étroit du téléphone.</param>
        internal static string Stock(AreaSales sale, int block = 0, bool isShort = false)
        {
            if (sale == null) return "…";
            int homes = 0, lands = 0;
            foreach (Lot lot in sale.Free)
            {
                if (block > 0 && lot.Block != block) continue;
                if (lot.IsLand) lands++;
                else homes++;
            }
            string Count(int number, string word) => $"{number} {word}{(number > 1 ? "s" : "")}";
            if (homes + lands == 0) return "Tout est vendu";
            return (homes == 0 ? Count(lands, "terrain") : lands == 0 ? Count(homes, "logement") : $"{Count(homes, "maison")} et {Count(lands, "terrain")}") + (isShort ? "" : " à vendre");
        }

        static void DrawRow(RectTransform list, int index, string icon, string label, string detail, string note, Action onClick)
        {
            Image row = Ui.Box(list, new Rect(0f, index * Row, Inside, Ui.Touch), Ui.Card);
            Ui.MakeClickable(row, onClick);
            Ui.Icon(row.transform, new Rect(24f, 28f, 36f, 36f), icon, Ui.GoldEdge);
            Ui.Label(row.transform, new Rect(84f, 6f, 400f, 44f), label, Ui.Small);
            Ui.Label(row.transform, new Rect(84f, 46f, 560f, 38f), detail, Ui.Small, Ui.Muted);
            Ui.Label(row.transform, new Rect(Inside - 210f, 6f, 190f, 44f), note, Ui.Small, Ui.GoldEdge, TextAnchor.MiddleRight);
        }
    }
}
