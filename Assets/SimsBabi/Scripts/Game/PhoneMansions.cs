using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UrImmobilier : les maisons de luxe, qui s'ouvrent avec le compte La Vague, et les travaux qui les agrandissent.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly HomeParts[] ShownEquipment = { HomeParts.Pool, HomeParts.SmallPool, HomeParts.Basement, HomeParts.Lift };

        static string LabelOf(Offer offer) => Mansions.IsMansion(offer.Type) ? Mansions.Label(offer.Type, Mansions.PartsOf(offer.Commune, offer.Type)) : ShortLabel(offer.Type);

        /// <summary>L'entrée du catalogue de luxe, au-dessus des annonces, avec le chemin qu'il reste à faire.</summary>
        void ShowMansionsCard(float y)
        {
            Image card = Ui.Button(page, new Rect(Pad, y, Column, Ui.Touch), null, Ui.Gold, () => Go(ShowMansions));
            Mansion next = world.NextMansion;
            Ui.Label(card.transform, new Rect(20f, 4f, Column - 90f, 40f), "Maisons de luxe", Ui.Body);
            Ui.Label(card.transform, new Rect(20f, 40f, Column - 90f, 34f), next == null ? "Toutes sont ouvertes" : $"Dès {Ui.Money(next.UnlockAt)}", Ui.Small, Ui.GoldEdge);
            if (next != null) Ui.Bar(card.transform, new Rect(20f, 74f, Column - 100f, 8f), world.Wave.Best / (float)next.UnlockAt, Ui.GoldEdge);
            Ui.Icon(card.transform, new Rect(Column - 58f, 28f, 36f, 36f), "suivant");
        }

        void ShowMansions()
        {
            Head("Maisons de luxe");
            float y = TitleHeight;
            Mansion next = world.NextMansion;
            if (next != null)
            {
                Glass goal = Ui.Pane(page, new Rect(Pad, y, Column, 126f), Ui.Gold, 28f, Ui.GoldEdge);
                Ui.Label(goal.transform, new Rect(20f, 8f, Column - 40f, 40f), $"{Mansions.Label(next.Type, next.Parts)}, {world.City.Find(next.CommuneId).Name}", Ui.Small);
                Ui.Icon(goal.transform, new Rect(Column - 52f, 10f, 34f, 34f), "cadenas", Ui.GoldEdge);
                Ui.Bar(goal.transform, new Rect(20f, 54f, Column - 40f, 18f), world.Wave.Best / (float)next.UnlockAt, Ui.GoldEdge);
                Ui.Label(goal.transform, new Rect(20f, 78f, Column - 40f, 40f), "Mon record", Ui.Small, Ui.Muted);
                Ui.Label(goal.transform, new Rect(20f, 78f, Column - 40f, 40f), Ui.Money(world.Wave.Best), Ui.Small, Ui.GoldEdge, TextAnchor.MiddleRight);
                y += 136f;
            }

            const float row = 140f, photoWidth = 180f;
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, Height - 2f * Edge - StatusHeight - y - 18f), new Vector2(Inside, Mansions.All.Count * row));
            for (int i = 0; i < Mansions.All.Count; i++)
            {
                Mansion mansion = Mansions.All[i];
                Commune commune = world.City.Find(mansion.CommuneId);
                bool isOpen = world.IsUnlocked(mansion);
                Image card = Ui.Box(list, new Rect(Pad, i * row, Column, row - 8f), isOpen ? Ui.Card : Ui.Disabled);
                Ui.MakeClickable(card, () =>
                {
                    offer = new Offer { Commune = commune, Type = mansion.Type, Price = mansion.Price };
                    if (kind == SaleKind.Land) kind = SaleKind.Furnished;
                    Go(ShowMansion);
                });
                var photo = new Rect(10f, 10f, photoWidth, photoWidth * PhotoRatio);
                Ui.Picture(card.transform, photo, Mansions.PhotoOf(mansion), !isOpen);
                if (!isOpen) Ui.Icon(card.transform, new Rect(photo.x + photo.width / 2f - 24f, photo.y + photo.height / 2f - 24f, 48f, 48f), "cadenas");
                float left = photoWidth + 22f, width = Column - left - 8f;
                Ui.Label(card.transform, new Rect(left, 6f, width, 40f), Mansions.Label(mansion.Type, mansion.Parts), Ui.Body, isOpen ? Color.white : Ui.Muted);
                Ui.Label(card.transform, new Rect(left, 44f, width, 34f), commune.Name, Ui.Small, Ui.Muted);
                ShowEquipment(card.transform, left + width - 4f, 48f, mansion.Parts);
                Ui.Fit(Ui.Label(card.transform, new Rect(left, 86f, width, 38f), "Dès " + Ui.Money(mansion.Price), Ui.Small, !isOpen ? Ui.Muted : mansion.Price <= world.BuyingBudget ? Ui.Gain : Ui.Warning));
            }
        }

        /// <summary>Petites icônes des équipements, rangées depuis la droite.</summary>
        static void ShowEquipment(Transform parent, float right, float y, HomeParts parts)
        {
            foreach (HomeParts part in ShownEquipment)
            {
                if (!Mansions.Has(parts, part)) continue;
                right -= 30f;
                Ui.Icon(parent, new Rect(right, y, 26f, 26f), Mansions.IconOf(part), Ui.GoldEdge);
            }
        }

        void ShowMansion()
        {
            Mansion mansion = Mansions.Find(offer.Commune, offer.Type);
            Head(offer.Commune.Name);
            float y = TitleHeight, photo = 180f;
            Ui.Picture(page, new Rect(Pad, y, Column, photo), Mansions.PhotoOf(mansion));
            y += photo + 6f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 42f), LabelOf(offer), Ui.Heading);
            Ui.Label(page, new Rect(Pad + 6f, y + 42f, Column, 34f), $"{Mansions.Area(mansion.Type, mansion.Parts)} m², {Mansions.Rooms(mansion.Type, mansion.Parts)} pièces", Ui.Small, Ui.Muted);
            string equipment = Mansions.Describe(mansion.Type) ?? Mansions.Equipment(mansion.Parts);
            Ui.Label(page, new Rect(Pad + 6f, y + 76f, Column, 34f), equipment.Length > 0 ? equipment : "Jardin, à agrandir plus tard", Ui.Small, Ui.GoldEdge);
            Ui.Label(page, new Rect(Pad + 6f, y + 42f, Column - 12f, 34f), $"Garage, {Mansions.GarageOf(mansion.Type)} places", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            y += 116f;
            for (int i = 0; i < 2; i++)
            {
                var pick = (SaleKind)i;
                Ui.Tab(page, new Rect(Pad + i * (Column + 10f) / 2f, y, (Column - 10f) / 2f, Ui.Touch), i == 0 ? "Meublée" : "Vide", kind == pick, () =>
                {
                    kind = pick;
                    Draw();
                });
            }
            y += Ui.Touch + 6f;
            offer.Price = Estate.Price(offer.Commune, offer.Type, IsFurnished);
            PriceLine(ref y, "Prix", Ui.Money(offer.Price), Ui.GoldEdge, Ui.Body);
            if (world.IsOwner) PriceLine(ref y, "Ma reprise", "−" + Ui.Money(world.HomeResale), Ui.Gain);
            PriceLine(ref y, "J'ai", Ui.Money(world.BuyingBudget));
            OfferButtons("Acheter", world.WhyCannotBuyHome(offer.Commune, offer.Type, IsFurnished), () => Go(ShowBuyConfirm));
        }

        // ---------------------------------------------------------------- Agrandir

        string ExtensionState => $"{Mansions.OfferOf(world.Extension).Name}, prêt dans {TimeLeft(world.ExtensionUntil - world.Clock.TotalMinutes)}";

        void ShowExtensions()
        {
            Head("Agrandir");
            float y = TitleHeight;
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 40f), world.Extension != HomeParts.None ? ExtensionState : "Tu restes chez toi", Ui.Small,
                world.Extension != HomeParts.None ? Ui.GoldEdge : Ui.Muted);
            y += 48f;
            const float row = 142f;
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, Height - 2f * Edge - StatusHeight - y - 18f), new Vector2(Inside, Mansions.Extensions.Count * row));
            for (int i = 0; i < Mansions.Extensions.Count; i++)
            {
                ExtensionOffer extension = Mansions.Extensions[i];
                bool isBuilding = world.Extension == extension.Part;
                bool isDone = Mansions.Has(world.MainParts, extension.Part) || extension.Part == HomeParts.SmallPool && Mansions.Has(world.MainParts, HomeParts.Pool);
                string problem = isDone || isBuilding ? null : world.WhyCannotExtend(extension);
                bool canBuild = !isDone && !isBuilding && problem == null;
                Image card = Ui.Box(list, new Rect(Pad, i * row, Column, row - 8f), canBuild ? Ui.Card : Ui.Disabled);
                if (canBuild) Ui.MakeClickable(card, () => Go(() => ShowExtensionConfirm(extension)));
                Ui.Icon(card.transform, new Rect(18f, 22f, 48f, 48f), extension.Icon, isDone ? Ui.Gain : canBuild || isBuilding ? Ui.GoldEdge : Ui.Muted);
                const float left = 84f;
                Ui.Label(card.transform, new Rect(left, 6f, Column - left - 12f, 40f), extension.Name, Ui.Body, canBuild || isDone || isBuilding ? Color.white : Ui.Muted);
                Ui.Label(card.transform, new Rect(left, 46f, Column - left - 12f, 36f), extension.Description, Ui.Small, Ui.Muted);
                string state = isDone ? "Déjà chez toi" : isBuilding ? "En travaux" : problem ?? $"{Ui.Money(extension.Price)}, {extension.Days} jours";
                Ui.Label(card.transform, new Rect(left, 86f, Column - left - 12f, 38f), state, Ui.Small, isDone || canBuild ? Ui.Gain : isBuilding ? Ui.GoldEdge : Ui.Warning);
            }
        }

        void ShowExtensionConfirm(ExtensionOffer extension) => Confirm("Lancer les travaux ?", $"{extension.Name}, {world.MainCommune.Name}", extension.Price,
            $"{extension.Days} jours de jeu. L'argent est pris tout de suite, et la maison prend de la valeur. Tes meubles ne bougent pas.",
            "Lancer", () => client.Do(ActionKind.Extend, "", (int)extension.Part));
    }
}
