using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UrImmobilier : les cités et les terrains d'une commune, vendus à une adresse précise.</summary>
    public sealed partial class PhoneScreen
    {
        Commune areaCommune;
        Area shownArea;

        /// <summary>« 3e tranche, n° 7 ».</summary>
        static string PlaceIn(Lot lot) => $"{lot.Area.BlockLabel(lot.Block)}, n° {lot.Number}";

        string OfferPlace => offer.Lot != null ? offer.Lot.Address : offer.Commune.Name;

        void ShowAreas()
        {
            Head("Par adresse", EstateColor);
            float y = TitleHeight;
            IReadOnlyList<Commune> communes = world.City.Communes;
            void Turn(float x, string label, int step) => Ui.Button(page, new Rect(x, y, Ui.Touch, Ui.Touch), label, Ui.Card, () =>
            {
                int index = 0;
                while (communes[index] != areaCommune) index++;
                areaCommune = communes[(index + step + communes.Count) % communes.Count];
                client.Do(ActionKind.AskLots, areaCommune.Id);
                Draw();
            }, Ui.Title);
            Turn(Pad, "‹", -1);
            Ui.Label(page, new Rect(Pad + Ui.Touch, y, Column - 2f * Ui.Touch, Ui.Touch), areaCommune.Name, Ui.Heading, null, TextAnchor.MiddleCenter);
            Turn(Pad + Column - Ui.Touch, "›", 1);
            y += Ui.Touch + 12f;

            var areas = new List<Area>();
            foreach (Area area in world.City.Areas)
                if (area.Parent == areaCommune && !area.IsCenter) areas.Add(area);
            areas.Sort((a, b) => a.IsEstate != b.IsEstate ? b.IsEstate.CompareTo(a.IsEstate) : string.CompareOrdinal(a.Name, b.Name));
            const float row = 150f;
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, Height - 2f * Edge - StatusHeight - y - 8f), new Vector2(Inside, areas.Count * row));
            for (int i = 0; i < areas.Count; i++)
            {
                Area area = areas[i];
                AreaSales sale = client.SalesOf(area.Id);
                Image card = Ui.Box(list, new Rect(Pad, i * row, Column, row - 8f), Ui.Card);
                Ui.MakeClickable(card, () =>
                {
                    if (sale == null) return;
                    shownArea = area;
                    // Un quartier ne vend que des terrains.
                    if (!area.IsEstate) kind = SaleKind.Land;
                    else if (sale.CountLands == 0 && IsLand) kind = SaleKind.Empty;
                    Go(ShowLots);
                });
                Ui.Label(card.transform, new Rect(18f, 6f, Column - 70f, 44f), area.Name, Ui.Body);
                Ui.Label(card.transform, new Rect(18f, 48f, Column - 36f, 44f), AreaMenu.Stock(sale, isShort: true), Ui.Small, Ui.GoldEdge);
                Ui.Label(card.transform, new Rect(18f, 88f, Column - 36f, 48f), sale == null ? "" : $"dès {Ui.Money(Cheapest(sale))}", Ui.Small, Ui.Muted);
                Ui.Icon(card.transform, new Rect(Column - 50f, 14f, 32f, 32f), "suivant");
            }
        }

        static int Cheapest(AreaSales sale)
        {
            int best = int.MaxValue;
            foreach (Lot lot in sale.Free) best = Math.Min(best, PriceOf(lot, false));
            return best;
        }

        /// <summary>Un terrain vaut plus ou moins selon la maison prévue : on montre la plus petite.</summary>
        static int PriceOf(Lot lot, bool isFurnished)
        {
            Commune commune = lot.Area.Parent;
            return lot.IsLand ? Works.Price(commune, SmallestOf(commune), BuildStage.Land) : Estate.Price(commune, lot.Type.Value, isFurnished);
        }

        static HousingType SmallestOf(Commune commune)
        {
            var type = HousingType.Studio;
            while (!commune.Offers(type)) type++;
            return type;
        }

        void ShowLots()
        {
            Head(shownArea.Name, EstateColor);
            AreaSales sale = client.SalesOf(shownArea.Id);
            if (sale == null)
            {
                Back();
                return;
            }
            float y = TitleHeight;
            bool hasLands = sale.CountLands > 0;
            if (shownArea.IsEstate)
            {
                string[] kinds = { "Meublé", "Vide", "Terrain" };
                int count = hasLands ? 3 : 2;
                float width = (Column - (count - 1) * 10f) / count;
                for (int i = 0; i < count; i++)
                {
                    var pick = (SaleKind)i;
                    Ui.Tab(page, new Rect(Pad + i * (width + 10f), y, width, Ui.Touch), kinds[i], kind == pick, () =>
                    {
                        kind = pick;
                        Draw();
                    });
                }
                y += Ui.Touch + 10f;
            }
            List<Lot> lots = sale.Free.FindAll(lot => lot.IsLand == IsLand);
            const float row = 104f;
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, Height - 2f * Edge - StatusHeight - y - 8f), new Vector2(Inside, lots.Count * row));
            for (int i = 0; i < lots.Count; i++)
            {
                Lot lot = lots[i];
                int price = PriceOf(lot, IsFurnished);
                Image card = Ui.Box(list, new Rect(Pad, i * row, Column, row - 8f), Ui.Card);
                Ui.MakeClickable(card, () =>
                {
                    offer = new Offer { Commune = shownArea.Parent, Type = lot.Type ?? SmallestOf(shownArea.Parent), Price = price, Lot = lot };
                    Go(lot.IsLand ? ShowHousePlans : (Action)ShowOffer);
                });
                Ui.Label(card.transform, new Rect(18f, 4f, Column - 36f, 44f), PlaceIn(lot), Ui.Small);
                Ui.Label(card.transform, new Rect(18f, 46f, 200f, 42f), lot.IsLand ? "Terrain" : ShortLabel(lot.Type.Value), Ui.Small, Ui.Muted);
                Ui.Label(card.transform, new Rect(150f, 46f, Column - 168f, 42f), (lot.IsLand ? "dès " : "") + Ui.Money(price), Ui.Small, price <= EstateBudget ? Ui.Gain : Ui.Warning, TextAnchor.MiddleRight);
            }
        }

        /// <summary>Un terrain se vend avec le plan de la maison que l'on y mettra.</summary>
        void ShowHousePlans()
        {
            Head("Que construire ?", EstateColor);
            Ui.Label(page, new Rect(Pad + 6f, TitleHeight, Column - 12f, 64f), OfferPlace, Ui.Small, Ui.Muted);
            const float row = 140f, photoWidth = 180f;
            float y = TitleHeight + 70f;
            for (int i = 0; i < Housing.Count; i++)
            {
                var type = (HousingType)i;
                if (!offer.Commune.Offers(type)) continue;
                int price = Works.Price(offer.Commune, type, BuildStage.Land);
                Image card = Ui.Box(page, new Rect(Pad, y, Column, row - 8f), Ui.Card);
                Ui.MakeClickable(card, () =>
                {
                    offer.Type = type;
                    offer.Price = price;
                    Go(ShowOffer);
                });
                Ui.Picture(card.transform, new Rect(10f, 10f, photoWidth, photoWidth * PhotoRatio), PhotoOf(type, false));
                float left = photoWidth + 22f, width = Column - left - 8f;
                Ui.Label(card.transform, new Rect(left, 8f, width, 42f), ShortLabel(type), Ui.Body);
                Ui.Label(card.transform, new Rect(left, 48f, width, 36f), "Le terrain", Ui.Small, Ui.Muted);
                Ui.Label(card.transform, new Rect(left, 84f, width, 38f), Ui.Money(price), Ui.Small, price <= EstateBudget ? Ui.Gain : Ui.Warning);
                y += row;
            }
        }
    }
}
