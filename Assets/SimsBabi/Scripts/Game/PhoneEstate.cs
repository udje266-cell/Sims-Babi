using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UrImmobilier, sur le téléphone du jeu : acheter, dormir en résidence, et suivre son propre logement.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color EstateColor = new Color(0.45f, 0.36f, 0.24f);
        static readonly string[] EstateTabs = { "Acheter", "Séjours", "Chez moi" };
        const int BuyTab = 0, StayTab = 1, MineTab = 2;
        const float PhotoRatio = 240f / 384f;

        enum SaleKind { Furnished, Empty, Land }

        struct Offer
        {
            public Commune Commune;
            public HousingType Type;
            public int Price;

            /// <summary>L'adresse précise, dans une cité ou un quartier ; null pour un logement quelque part dans la commune.</summary>
            public Lot Lot;
        }

        int estateTab, nights = 1;

        /// <summary>Filtres ; null pour ne pas filtrer.</summary>
        Commune wantedCommune;
        HousingType? wantedType;
        SaleKind kind = SaleKind.Furnished;
        bool isInBudget;
        bool IsFurnished => kind == SaleKind.Furnished;
        bool IsLand => kind == SaleKind.Land && !IsStayTab;
        Offer offer;

        bool IsStayTab => estateTab == StayTab;
        long EstateBudget => IsStayTab ? world.Wealth : world.BuyingBudget;

        static string PhotoOf(HousingType type, bool furnished) => $"logement_{(int)type}_{(furnished ? "meuble" : "vide")}";
        internal static string ShortLabel(HousingType type) => type == HousingType.Studio ? "Studio" : Housing.Label(type);

        void ShowEstate()
        {
            AskBook();
            Head("UrImmobilier");
            float tab = (Column - 16f) / EstateTabs.Length;
            for (int i = 0; i < EstateTabs.Length; i++)
            {
                int index = i;
                Ui.Tab(page, new Rect(Pad + i * (tab + 8f), TitleHeight, tab, Ui.Touch), EstateTabs[i], i == estateTab, () =>
                {
                    estateTab = index;
                    Draw();
                });
            }
            if (estateTab == MineTab)
            {
                ShowMyHome(TitleHeight + 104f);
                return;
            }

            float y = TitleHeight + 100f;
            Image filter = Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), null, Ui.Card, () => Go(ShowFilters));
            Ui.Label(filter.transform, new Rect(20f, 6f, Column - 90f, 42f), wantedCommune != null ? wantedCommune.Name : "Toutes les communes", Ui.Body);
            Ui.Label(filter.transform, new Rect(20f, 46f, Column - 90f, 38f), FilterLabel, Ui.Small, Ui.Muted);
            Ui.Icon(filter.transform, new Rect(Column - 58f, 28f, 36f, 36f), "suivant");
            y += Ui.Touch + 10f;
            if (!IsStayTab && !IsLand)
            {
                ShowMansionsCard(y);
                y += Ui.Touch + 10f;
            }
            if (!IsStayTab)
            {
                const float areas = 122f, owned = 100f, gap = 10f;
                Ui.Button(page, new Rect(Pad, y, areas, Ui.Touch), "Cités et\nterrains", Ui.GoldEdge, () =>
                {
                    areaCommune = wantedCommune ?? world.Commune ?? world.City.Communes[0];
                    client.Do(ActionKind.AskLots, areaCommune.Id);
                    Go(ShowAreas);
                }, Ui.Small);
                Ui.Button(page, new Rect(Pad + areas + gap, y, owned, Ui.Touch), "Mes\nbiens", Ui.GoldEdge, () => Go(ShowProperties), Ui.Small);
                float market = areas + owned + 2f * gap;
                Ui.Button(page, new Rect(Pad + market, y, Column - market, Ui.Touch), "Annonces\ndes joueurs", Ui.GoldEdge, () => OpenMarket(ListingKind.Rent), Ui.Small);
                y += Ui.Touch + 10f;
            }
            else
            {
                Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), "Hôtels des joueurs", Ui.GoldEdge, () => OpenMarket(ListingKind.Hotel), Ui.Small, "lit");
                y += Ui.Touch + 10f;
            }

            List<Offer> offers = Offers();
            const float row = 140f, photoWidth = 180f;
            float height = Height - 2f * Edge - StatusHeight - y - 18f;
            if (offers.Count == 0)
                Ui.Label(page, new Rect(30f, y + 60f, Inside - 60f, 160f), "Rien avec ces filtres.\nÉlargis ta recherche.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, height), new Vector2(Inside, offers.Count * row));
            for (int i = 0; i < offers.Count; i++)
            {
                Offer shown = offers[i];
                Image card = Ui.Box(list, new Rect(Pad, i * row, Column, row - 8f), Ui.Card);
                Ui.MakeClickable(card, () =>
                {
                    offer = shown;
                    Go(ShowOffer);
                });
                Ui.Picture(card.transform, new Rect(10f, 10f, photoWidth, photoWidth * PhotoRatio), PhotoOf(shown.Type, IsStayTab || IsFurnished));
                float left = photoWidth + 22f, width = Column - left - 8f;
                Ui.Label(card.transform, new Rect(left, 8f, width, 42f), IsLand ? $"Terrain, {ShortLabel(shown.Type).ToLowerInvariant()}" : ShortLabel(shown.Type), IsLand ? Ui.Small : Ui.Body);
                Ui.Label(card.transform, new Rect(left, 48f, width, 36f), IsStayTab ? shown.Commune.Name : $"À vendre, {shown.Commune.Name}", Ui.Small, Ui.Muted);
                Ui.Label(card.transform, new Rect(left, 84f, width, 38f), IsStayTab ? Ui.Money(shown.Price) + " / nuit" : Ui.Money(shown.Price), Ui.Small, shown.Price <= EstateBudget ? Ui.Gain : Ui.Warning);
            }
        }

        string FilterLabel
        {
            get
            {
                var parts = new List<string> { wantedType.HasValue ? ShortLabel(wantedType.Value) : "Toutes tailles" };
                if (!IsStayTab) parts.Add(kind == SaleKind.Land ? "terrain" : IsFurnished ? "meublé" : "vide");
                if (isInBudget) parts.Add("mon budget");
                return string.Join(", ", parts);
            }
        }

        /// <summary>Les annonces qui passent les filtres, de la moins chère à la plus chère.</summary>
        List<Offer> Offers()
        {
            var offers = new List<Offer>();
            foreach (Commune commune in world.City.Communes)
            {
                if (wantedCommune != null && commune != wantedCommune) continue;
                for (int i = 0; i < Housing.Count; i++)
                {
                    var type = (HousingType)i;
                    if (!commune.Offers(type) || wantedType.HasValue && type != wantedType.Value) continue;
                    int price = IsStayTab ? Estate.NightPrice(commune, type) : IsLand ? Works.Price(commune, type, BuildStage.Land) : Estate.Price(commune, type, IsFurnished);
                    if (!isInBudget || price <= EstateBudget) offers.Add(new Offer { Commune = commune, Type = type, Price = price });
                }
            }
            offers.Sort((a, b) => a.Price.CompareTo(b.Price));
            return offers;
        }

        void ShowFilters()
        {
            Head("Ma recherche");
            float y = TitleHeight + 4f, half = (Column - 10f) / 2f;
            void Choice(int column, float top, string label, bool isChosen, Action choose) =>
                Ui.Tab(page, new Rect(Pad + column * (half + 10f), top, half, Ui.Touch), label, isChosen, () =>
                {
                    choose();
                    Draw();
                });
            for (int i = 0; i <= Housing.Count; i++)
            {
                HousingType? type = i == 0 ? (HousingType?)null : (HousingType)(i - 1);
                Choice(i % 2, y + i / 2 * 98f, type.HasValue ? ShortLabel(type.Value) : "Toutes tailles", wantedType == type, () => wantedType = type);
            }
            Choice(1, y + 196f, "Mon budget", isInBudget, () => isInBudget = !isInBudget);
            y += 294f;
            if (!IsStayTab)
            {
                string[] kinds = { "Meublé", "Vide", "Terrain" };
                float third = (Column - 20f) / 3f;
                for (int i = 0; i < kinds.Length; i++)
                {
                    var pick = (SaleKind)i;
                    Ui.Tab(page, new Rect(Pad + i * (third + 10f), y, third, Ui.Touch), kinds[i], kind == pick, () =>
                    {
                        kind = pick;
                        Draw();
                    });
                }
                y += 98f;
            }
            IReadOnlyList<Commune> communes = world.City.Communes;
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 16f;
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, bottom - y - 10f), new Vector2(Inside, (communes.Count / 2 + 1) * 98f));
            for (int i = 0; i <= communes.Count; i++)
            {
                Commune commune = i == 0 ? null : communes[i - 1];
                Ui.Tab(list, new Rect(Pad + i % 2 * (half + 10f), i / 2 * 98f, half, Ui.Touch), commune != null ? commune.Name : "Partout", wantedCommune == commune, () =>
                {
                    wantedCommune = commune;
                    Draw();
                });
            }
            Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), $"Voir les annonces : {Offers().Count}", Ui.Accent, Back, Ui.Body);
        }

        void ShowOffer()
        {
            bool isStay = IsStayTab, furnished = isStay || IsFurnished;
            Head(offer.Lot != null ? offer.Lot.Area.Name : offer.Commune.Name);
            // Un séjour a une ligne de plus à montrer : la durée.
            float y = TitleHeight, photo = isStay ? 176f : Column * PhotoRatio;
            Ui.Picture(page, new Rect(Pad, y, Column, photo), PhotoOf(offer.Type, furnished));
            y += photo + 8f;
            int rooms = Estate.Rooms(offer.Type);
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 44f), IsLand ? "Terrain et plan" : $"{ShortLabel(offer.Type)}{(furnished ? ", meublé" : ", vide")}", Ui.Heading);
            Ui.Label(page, new Rect(Pad + 6f, y + 46f, Column, 38f), offer.Lot != null ? $"{PlaceIn(offer.Lot)}, {Estate.Area(offer.Type)} m²" : isStay ? $"{Estate.Area(offer.Type)} m². 1 nuit = 1 heure réelle"
                : $"{Estate.Area(offer.Type)} m², {rooms} pièce{(rooms > 1 ? "s" : "")} et salle d'eau", Ui.Small, Ui.Muted);
            y += 92f;
            if (isStay) ShowStayPrice(y);
            else if (IsLand) ShowLandPrice(y);
            else ShowBuyPrice(y);
        }

        /// <summary>Bas de la fiche : visiter, puis l'action qui coûte de l'argent.</summary>
        void OfferButtons(string label, string problem, Action onAccept)
        {
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 14f, half = (Column - 10f) / 2f;
            if (problem != null) Ui.Label(page, new Rect(Pad + 6f, bottom - 80f, Column - 12f, 74f), problem, Ui.Small, Ui.Warning, TextAnchor.LowerLeft);
            Fitting fitting = IsStayTab ? Fitting.Residence : IsFurnished ? Fitting.Furnished : Fitting.Empty;
            Ui.Button(page, new Rect(Pad, bottom, half, Ui.Touch), "Visiter", Ui.Card, () =>
            {
                frame.gameObject.SetActive(false);
                onTour(World.Plan(offer.Type, fitting, offer.Commune), $"{LabelOf(offer)}, {offer.Commune.Name}");
            }, Ui.Body);
            Ui.Button(page, new Rect(Pad + half + 10f, bottom, half, Ui.Touch), label, problem == null ? Ui.Accent : Ui.Disabled, problem == null ? onAccept : null, Ui.Body);
        }

        void PriceLine(ref float y, string label, string value, Color? color = null, int size = Ui.Small)
        {
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 40f), label, Ui.Small, Ui.Muted);
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 40f), value, size, color, TextAnchor.MiddleRight);
            y += 42f;
        }

        void ShowBuyPrice(float y)
        {
            PriceLine(ref y, "Prix d'achat", Ui.Money(offer.Price), Ui.GoldEdge, Ui.Body);
            if (world.IsOwner) PriceLine(ref y, "Reprise du mien", "−" + Ui.Money(world.HomeResale), Ui.Gain);
            else PriceLine(ref y, "En location", Ui.Money(offer.Commune.Rent(offer.Type)) + " / mois", Ui.Gain);
            PriceLine(ref y, "J'ai", Ui.Money(world.BuyingBudget));
            OfferButtons("Acheter", world.WhyCannotBuyHome(offer.Commune, offer.Type, IsFurnished, offer.Lot), () => Go(ShowBuyConfirm));
        }

        void ShowBuyConfirm() => Confirm("Acheter ce logement ?", $"{LabelOf(offer)}, {OfferPlace}", offer.Price,
            world.IsOwner ? $"L'agence reprend l'actuel pour {Ui.Money(world.HomeResale)}. Tes meubles y sont revendus." : "Tes meubles actuels sont revendus et ta caution t'est rendue.",
            "Acheter", () => client.Do(offer.Lot != null ? ActionKind.BuyLot : ActionKind.BuyHome, offer.Lot != null ? offer.Lot.Id : offer.Commune.Id, Estate.Encode(offer.Type, IsFurnished ? 1 : 0)));

        void ShowSellConfirm() => Confirm("Vendre mon logement ?", $"{HomeLabel}, {world.MainCommune.Name}", world.HomeResale,
            "Tes meubles sont revendus avec. Il te faudra tout de suite un autre logement.", "Vendre", () => client.Do(ActionKind.SellHome));

        void Confirm(string question, string what, int amount, string consequence, string label, Action accept, Action place = null)
        {
            Head("Confirmer");
            Ui.Label(page, new Rect(Pad, TitleHeight + 60f, Column, 50f), question, Ui.Body, null, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(Pad, TitleHeight + 112f, Column, 64f), what, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(Pad, TitleHeight + 176f, Column, 70f), Ui.Money(amount), Ui.Title, Ui.GoldEdge, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(Pad + 16f, TitleHeight + 270f, Column - 32f, 160f), consequence, Ui.Small, Ui.Muted, TextAnchor.UpperCenter);
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 14f;
            Ui.Button(page, new Rect(Pad, bottom - Ui.Touch - 10f, Column, Ui.Touch), label, Ui.Accent, () =>
            {
                accept();
                if (place == null) estateTab = MineTab;
                BackTo(place ?? ShowEstate);
            }, Ui.Body);
            Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), "Non, revenir", Ui.Card, Back, Ui.Body);
        }

        // ---------------------------------------------------------------- Séjours

        void ShowStayPrice(float y)
        {
            void Step(float x, string label, int next)
            {
                bool isPossible = next >= 1 && next <= Estate.MaxNights;
                Ui.Button(page, new Rect(x, y, Ui.Touch, Ui.Touch), label, isPossible ? Ui.Card : Ui.Disabled, isPossible ? () =>
                {
                    nights = next;
                    Draw();
                } : (Action)null, Ui.Title);
            }
            string length = $"{nights} nuit{(nights > 1 ? "s" : "")}";
            Step(Pad, "−", nights - 1);
            Ui.Label(page, new Rect(Pad + Ui.Touch, y, Column - 2f * Ui.Touch, Ui.Touch), length, Ui.Heading, null, TextAnchor.MiddleCenter);
            Step(Pad + Column - Ui.Touch, "+", nights + 1);
            y += Ui.Touch + 6f;
            int total = Estate.StayPrice(offer.Commune, offer.Type, nights), full = offer.Price * nights;
            PriceLine(ref y, $"{length} à {Ui.Money(offer.Price)}", Ui.Money(full));
            if (full > total) PriceLine(ref y, $"Remise {Estate.Discount(nights)} %", "−" + Ui.Money(full - total), Ui.Gain);
            PriceLine(ref y, "Total", Ui.Money(total), Ui.GoldEdge, Ui.Body);
            OfferButtons("Réserver", world.WhyCannotStay(offer.Commune, offer.Type, nights), () =>
            {
                client.Do(ActionKind.BookStay, offer.Commune.Id, Estate.Encode(offer.Type, nights));
                estateTab = MineTab;
                BackTo(ShowEstate);
            });
        }

        string HomeLabel => world.MainHousing == HousingType.Studio ? ShortLabel(world.MainHousing) : world.MainLabel;

        /// <summary>« 1 j 4 h », en temps de jeu.</summary>
        static string TimeLeft(double minutes)
        {
            int hours = Mathf.Max(1, (int)(minutes / 60.0));
            return hours >= 24 ? $"{hours / 24} j {hours % 24} h" : $"{hours} h";
        }

        // ---------------------------------------------------------------- Mon logement

        void ShowMyHome(float y)
        {
            if (world.IsStaying)
            {
                Glass stay = Ui.Pane(page, new Rect(Pad, y, Column, 196f), Ui.Gold, 28f, Ui.GoldEdge);
                Ui.Label(stay.transform, new Rect(20f, 8f, Column - 40f, 42f), $"En séjour à {world.Commune.Name}", Ui.Body);
                Ui.Label(stay.transform, new Rect(20f, 48f, Column - 40f, 38f), $"Encore {TimeLeft(world.StayUntil - world.Clock.TotalMinutes)} de jeu", Ui.Small);
                float half = (Column - 34f) / 2f;
                Ui.Button(stay.transform, new Rect(12f, 92f, half, Ui.Touch), $"+1 nuit\n{Ui.Money(world.ExtraNightPrice)}", Ui.Accent, () => client.Do(ActionKind.ExtendStay), Ui.Small);
                Ui.Button(stay.transform, new Rect(22f + half, 92f, half, Ui.Touch), "Partir", Ui.Card, () => client.Do(ActionKind.EndStay), Ui.Body);
                y += 206f;
            }
            if (world.HasSite)
            {
                Image site = Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), null, Ui.Card, () => Go(ShowSite));
                Ui.Label(site.transform, new Rect(20f, 6f, Column - 90f, 42f), $"Mon chantier, {(world.SiteLot != null ? world.SiteLot.Area.Name : world.SiteCommune.Name)}", Ui.Small);
                Ui.Label(site.transform, new Rect(20f, 46f, Column - 90f, 38f), SiteState, Ui.Small, Ui.GoldEdge);
                Ui.Icon(site.transform, new Rect(Column - 58f, 28f, 36f, 36f), "suivant");
                y += Ui.Touch + 10f;
            }
            AddLeaseCards(ref y);
            Commune commune = world.MainCommune;
            if (commune == null)
            {
                Ui.Label(page, new Rect(30f, y + 60f, Inside - 60f, 160f), "Tu n'as plus de logement à toi.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 44f), $"{HomeLabel}, {commune.Name}", Ui.Heading);
            ShowEquipment(page, Pad + Column, y + 50f, world.MainParts);
            Ui.Label(page, new Rect(Pad + 6f, y + 46f, Column, 38f), world.HomeLot != null ? world.HomeLot.Address : world.IsOwner ? "Il est à toi" : world.Rent > 0 || client.MyProperties.LeaseId.Length > 0 ? "En location" : "Chez un parent", Ui.Small, Ui.Muted);
            y += 96f;
            if (world.IsOwner) PriceLine(ref y, "Valeur", Ui.Money(world.HomeResale), Ui.GoldEdge);
            else if (client.MyProperties.Lease != null) PriceLine(ref y, "Loyer", $"{Ui.Money(client.MyProperties.Lease.Rent)} / 4 j réels");
            else PriceLine(ref y, "Loyer", Ui.Money(world.Rent));
            PriceLine(ref y, "Eau et courant", Ui.Money(world.UtilityBill));
            int days = GameClock.DaysPerMonth - world.Clock.DayOfWeek;
            // Le bail d'un joueur a son propre mois : ce délai n'est alors que celui des factures.
            PriceLine(ref y, client.MyProperties.Lease != null ? "Factures dans" : "À payer dans", $"{days} jour{(days > 1 ? "s" : "")}");
            // Avec un séjour, un bail et un chantier, la page est pleine : l'explication laisse sa place.
            if (y < FootY - Ui.Touch)
            {
                Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 76f), "Prélevé sur La Vague, puis en liquide s'il en manque.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                y += 84f;
            }
            if (world.Debt > 0)
            {
                bool canPay = world.Funds >= world.Debt;
                Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), $"Payer le retard, {Ui.Money(world.Debt)}", canPay ? Ui.Accent : Ui.Disabled,
                    canPay ? () => client.Do(ActionKind.PayDebt) : (Action)null, Ui.Body);
                y += Ui.Touch + 10f;
            }
            if (!world.IsOwner || world.IsStaying) return;
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 14f;
            if (y > bottom) return;
            if (!Mansions.IsMansion(world.MainHousing))
            {
                Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), "Vendre", Ui.Card, () => Go(ShowSellConfirm), Ui.Body);
                return;
            }
            float pair = (Column - 10f) / 2f;
            if (world.Extension != HomeParts.None && y + 48f < bottom) Ui.Label(page, new Rect(Pad + 6f, bottom - 48f, Column - 12f, 40f), ExtensionState, Ui.Small, Ui.GoldEdge);
            Ui.Button(page, new Rect(Pad, bottom, pair, Ui.Touch), "Vendre", Ui.Card, () => Go(ShowSellConfirm), Ui.Body);
            Ui.Button(page, new Rect(Pad + pair + 10f, bottom, pair, Ui.Touch), "Agrandir", Ui.Accent, () => Go(ShowExtensions), Ui.Body);
        }

        /// <summary>Retour d'une visite : le téléphone se rouvre sur l'annonce.</summary>
        public void Resume()
        {
            if (path.Count == 0) return;
            frame.gameObject.SetActive(true);
            frame.SetAsLastSibling();
            Draw();
        }
    }
}
