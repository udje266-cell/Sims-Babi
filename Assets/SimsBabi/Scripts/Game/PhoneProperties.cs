using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UrImmobilier : les biens que l'on possède pour les louer ou les vendre. Les annonces des autres joueurs sont dans PhoneMarket.cs.</summary>
    public sealed partial class PhoneScreen
    {
        /// <summary>L'ambre des alertes, foncé pour se lire en petit sur une carte claire.</summary>
        internal static readonly Color AmberText = new Color(0.58f, 0.3f, 0.01f);
        static Color Amber => Ui.Level(30f);

        const long RealtyRefresh = 20000;
        const int AskStep = 5, NoDraft = -1;

        /// <summary>La recette d'un mois d'hôtel est celle de sept nuits au prix demandé. Le mois, lui, dure quatre jours réels (décidé par le créateur).</summary>
        internal const string PerMonth = "Par mois (4 jours réels)";
        static readonly ActionKind[] RealtyActions =
        {
            ActionKind.BuyParcel, ActionKind.BuildProperty, ActionKind.SellProperty, ActionKind.OfferProperty, ActionKind.BuyProperty, ActionKind.SetAsk, ActionKind.SetDeposit, ActionKind.RentUnit, ActionKind.LeaveUnit,
            ActionKind.EndLease, ActionKind.RepairProperty, ActionKind.CollectRent, ActionKind.LiveInProperty, ActionKind.UpgradeHotel, ActionKind.SetHotelStaff, ActionKind.BookHotel, ActionKind.RateHotel
        };

        string propertyId = "";
        long bookAskedAt;
        Commune parcelCommune;
        int parcelSize = Realty.Sizes[0];

        /// <summary>Réglages essayés mais pas encore demandés : loyer et vente en pour cent, employés. NoDraft : ceux du serveur.</summary>
        int askDraft = NoDraft, saleDraft = NoDraft, staffDraft = NoDraft, endRank;

        Property MyProperty => client.MyProperties.Mine.Find(one => one.Id == propertyId);
        float FootY => Height - 2f * Edge - StatusHeight - Ui.Touch - 14f;

        /// <summary>Une demande est partie : ses boutons attendent la réponse.</summary>
        bool IsRealtyBusy
        {
            get
            {
                foreach (ActionKind one in RealtyActions)
                    if (client.IsWaitingFor(one)) return true;
                return false;
            }
        }

        /// <summary>Le temps qui reste à un chantier se relit chaque heure de jeu, sur la fiche seulement.</summary>
        string RealtyState => $"{client.RealtyVersion} {IsRealtyBusy} {(path.Count > 0 && path[path.Count - 1] == ShowProperty ? (int)(world.Clock.TotalMinutes / 60.0) : 0)}";

        /// <summary>Demande ses biens, sans insister à chaque dessin de la page.</summary>
        void AskBook()
        {
            if (bookAskedAt > 0 && client.Now - bookAskedAt < RealtyRefresh) return;
            bookAskedAt = Math.Max(1, client.Now);
            client.Do(ActionKind.AskProperties);
        }

        /// <summary>Un geste, puis l'état qui en résulte.</summary>
        void DoRealty(ActionKind action, string text, int value = 0)
        {
            if (IsRealtyBusy) return;
            client.Do(action, text, value);
            client.Do(ActionKind.AskProperties);
        }

        static string Plural(int count, string one, string many) => $"{count} {(count > 1 ? many : one)}";

        /// <summary>« de Koffi », « d'Aminata ».</summary>
        internal static string OfName(string name)
        {
            string first = Protocol.FirstName(name);
            if (first.Length > 12) first = first.Substring(0, 11) + "…";
            return first.Length > 0 && "AEIOUYÉÈÊÀÂÎÔaeiouyéèê".IndexOf(first[0]) >= 0 ? "d'" + first : "de " + first;
        }

        // ---------------------------------------------------------------- Une page qui défile et garde sa place

        RectTransform sheet, held;
        float at, sheetHeight;
        string heldKey = "";
        readonly Dictionary<string, float> spots = new Dictionary<string, float>();

        /// <summary>Avant de refaire la page : on retient où en était la liste.</summary>
        void HoldSpot()
        {
            if (held != null) spots[heldKey] = held.anchoredPosition.y;
            held = null;
        }

        /// <param name="foot">Place gardée en bas de la page.</param>
        void StartSheet(string key, float top = TitleHeight, float foot = 0f)
        {
            sheetHeight = Height - 2f * Edge - StatusHeight - top - 18f - foot;
            sheet = Ui.Scroll(page, new Rect(0f, top, Inside, sheetHeight), new Vector2(Inside, sheetHeight));
            held = sheet;
            heldKey = key;
            at = 0f;
        }

        void EndSheet()
        {
            sheet.sizeDelta = new Vector2(Inside, at);
            if (spots.TryGetValue(heldKey, out float spot)) sheet.anchoredPosition = new Vector2(0f, Mathf.Clamp(spot, 0f, Mathf.Max(0f, at - sheetHeight)));
        }

        void SheetTitle(string text)
        {
            at += 8f;
            Ui.Label(sheet, new Rect(Pad + 6f, at, Column - 12f, 42f), text, Ui.Body);
            at += 44f;
        }

        void SheetLine(string label, string value, Color? color = null, int size = Ui.Small)
        {
            Ui.Label(sheet, new Rect(Pad + 6f, at, Column - 12f, 40f), label, Ui.Small, Ui.Muted);
            Ui.Label(sheet, new Rect(Pad + 6f, at, Column - 12f, 40f), value, size, color, TextAnchor.MiddleRight);
            at += 42f;
        }

        void SheetNote(string text, Color? color = null)
        {
            Text note = Ui.Label(sheet, new Rect(Pad + 6f, at + 2f, Column - 12f, 40f), text, Ui.Small, color ?? Ui.Muted, TextAnchor.UpperLeft);
            float tall = Mathf.Max(34f, note.preferredHeight);
            note.rectTransform.sizeDelta = new Vector2(Column - 12f, tall);
            at += tall + 10f;
        }

        void SheetButton(string label, Color color, Action onClick)
        {
            bool isOn = onClick != null && !IsRealtyBusy && !IsCompanyBusy;
            Ui.Button(sheet, new Rect(Pad, at, Column, Ui.Touch), label, isOn ? color : Ui.Disabled, isOn ? onClick : null, Ui.Small);
            at += Ui.Touch + 10f;
        }

        /// <summary>Moins, la valeur et ce qu'elle veut dire, plus. Une action nulle éteint son bouton.</summary>
        void SheetStep(string value, string detail, Action less, Action more)
        {
            void Side(float x, string sign, Action onClick) => Ui.Button(sheet, new Rect(x, at, Ui.Touch, Ui.Touch), sign, onClick != null ? Ui.Card : Ui.Disabled, onClick == null ? (Action)null : () =>
            {
                onClick();
                Draw();
            }, Ui.Title);
            Side(Pad, "−", less);
            float left = Pad + Ui.Touch, wide = Column - 2f * Ui.Touch;
            Ui.Label(sheet, new Rect(left, at + 4f, wide, 46f), value, Ui.Body, null, TextAnchor.MiddleCenter);
            Ui.Label(sheet, new Rect(left, at + 48f, wide, 38f), detail, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            Side(Pad + Column - Ui.Touch, "+", more);
            at += Ui.Touch + 8f;
        }

        void SheetStars(string label, int stars)
        {
            Ui.Label(sheet, new Rect(Pad + 6f, at, 200f, 40f), label, Ui.Small, Ui.Muted);
            AddStars(sheet, Pad + Column - 6f - 5f * 36f, at + 4f, stars, 32f, 5);
            at += 42f;
        }

        static void AddStars(Transform parent, float x, float y, int stars, float side, int all)
        {
            for (int i = 0; i < all; i++) Ui.Icon(parent, new Rect(x + i * (side + 4f), y, side, side), "etoile", i < stars ? Amber : Ui.Disabled);
        }

        /// <summary>Une ligne qui ouvre une autre page.</summary>
        void SheetLink(string title, string detail, Action onClick)
        {
            Image card = Ui.Button(sheet, new Rect(Pad, at, Column, Ui.Touch), null, Ui.Card, onClick);
            PaperCard.Shrink(Ui.Label(card.transform, new Rect(20f, 6f, Column - 90f, 42f), title, Ui.Body));
            PaperCard.Shrink(Ui.Label(card.transform, new Rect(20f, 46f, Column - 90f, 38f), detail, Ui.Small, Ui.Muted));
            Ui.Icon(card.transform, new Rect(Column - 58f, 28f, 36f, 36f), "suivant");
            at += Ui.Touch + 10f;
        }

        // ---------------------------------------------------------------- Photos

        internal static string ModelOf(BuildingKind building, int look) => building.Models[Mathf.Min(look, building.Models.Length - 1)];

        /// <summary>Une maison vue de la rue : celle de sa commune si on l'a photographiée, sinon la même à Cocody.</summary>
        static string HousePhoto(string communeId, HousingType type)
        {
            Commune commune = Abidjan.City.Find(communeId);
            Mansion mansion = commune != null ? Mansions.Find(commune, type) : null;
            return mansion != null ? Mansions.PhotoOf(mansion) : $"maison_cocody_{(int)type}";
        }

        /// <summary>Le terrain, le chantier, puis le bien : un immeuble est photographié avec son vrai modèle.</summary>
        internal static void AddPropertyPhoto(CarPicture camera, Transform parent, Rect area, string communeId, BuildingKind building, int look, BuildStage stage)
        {
            if (building == null || stage < BuildStage.Walls || building.IsHouse && stage != BuildStage.Finished) Ui.Picture(parent, area, building == null ? "chantier_0" : $"chantier_{(int)stage}");
            else if (building.IsHouse) Ui.Picture(parent, area, HousePhoto(communeId, building.UnitType));
            else
            {
                var image = Ui.Place(Ui.Rect(parent, "Photo"), area).gameObject.AddComponent<RawImage>();
                image.texture = camera.Building(ModelOf(building, look));
                image.raycastTarget = false;
            }
        }

        // ---------------------------------------------------------------- Mes biens

        void ShowProperties()
        {
            AskBook();
            PropertyBook book = client.MyProperties;
            Head("Mes biens", 0f, 140f);
            bool isFull = book.Count >= Realty.Limit;
            Ui.Label(page, new Rect(Inside - 154f, 0f, 140f, TitleHeight - 6f), $"{book.Count} sur {Realty.Limit}", Ui.Small, isFull ? AmberText : Ui.Muted, TextAnchor.MiddleRight);
            if (client.RealtyVersion == 0)
            {
                Empty("On ouvre ton dossier…");
                return;
            }
            StartSheet("biens", TitleHeight, Ui.Touch + 14f);
            if (book.Mine.Exists(one => one.Taken > 0 || one.Guests > 0)) SheetNote("Recettes par mois (4 jours réels).");
            foreach (Property one in book.Mine) AddPropertyCard(one);
            if (book.Mine.Count == 0) SheetNote("Achète un terrain, bâtis, puis loue ou vends.");
            if (isFull) SheetNote("Vends un bien pour pouvoir en acheter un autre.", AmberText);
            if (book.Count > book.Mine.Count) SheetNote("Ton logement et ton chantier comptent aussi.");
            EndSheet();
            bool canBuy = !isFull && !IsRealtyBusy;
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Acheter un terrain", canBuy ? Ui.Accent : Ui.Disabled, canBuy ? () =>
            {
                parcelCommune = parcelCommune ?? world.Commune ?? world.City.Communes[0];
                Go(ShowParcel);
            } : (Action)null, Ui.Body);
        }

        /// <summary>« de Cocody », « d'Abobo », « du Plateau ».</summary>
        static string OfPlace(string name) => name == "Plateau" ? "du Plateau" : name.StartsWith("A", StringComparison.Ordinal) ? "d'" + name : "de " + name;

        static string NameOf(Property one) => one.Kind?.Name ?? "Terrain nu";
        string CommuneName(string id) => world.City.Find(id)?.Name ?? id;
        internal static string SizeLabel(int size) => size >= 1000 ? $"{size / 1000} {size % 1000:000} m²" : $"{size} m²";

        /// <summary>Ce que les locataires paient par mois, d'après leurs baux.</summary>
        static long RentOf(Property one)
        {
            long total = 0;
            foreach (Tenancy unit in one.Units)
                if (unit.IsTaken) total += unit.Rent;
            return total;
        }

        /// <summary>Ce qui attend le propriétaire, le plus pressé d'abord ; vide si rien ne presse.</summary>
        static string AlertOf(Property one)
        {
            if (one.Kind == null) return "Permis à demander";
            if (!one.IsFinished) return one.IsBuilding ? "" : $"À payer : {Works.Label(one.NextStage).ToLowerInvariant()}";
            if (one.Condition < Realty.WorstForTenants) return "Trop abîmé pour louer";
            if (one.Till > 0) return $"À retirer : {Ui.Money(one.Till)}";
            if (one.Condition < 70) return $"À réparer, état {one.Condition} %";
            if (one.IsLivedIn) return "";
            if (one.Kind.IsHotel) return one.Ask == 0 ? "Hôtel fermé" : "";
            int free = one.Kind.Units - one.Taken;
            if (free == 0) return "";
            return one.Ask == 0 ? "Pas à louer" : one.Kind.IsHouse ? "Maison vide" : Plural(free, "logement vide", "logements vides");
        }

        void AddPropertyCard(Property one)
        {
            const float row = 184f, photoWidth = 110f, left = photoWidth + 22f, photoHeight = photoWidth * PhotoRatio;
            Image card = Ui.Box(sheet, new Rect(Pad, at, Column, row - 8f), Ui.Card);
            Ui.MakeClickable(card, () => OpenProperty(one.Id));
            AddPropertyPhoto(cars, card.transform, new Rect(10f, 10f, photoWidth, photoHeight), one.CommuneId, one.Kind, one.Look, one.Stage);
            Shorten(Ui.Label(card.transform, new Rect(left, 8f, Column - left - 8f, 40f), NameOf(one), Ui.Small));
            Shorten(Ui.Label(card.transform, new Rect(left, 48f, Column - left - 8f, 38f), $"{CommuneName(one.CommuneId)}, {SizeLabel(one.Size)}", Ui.Small, Ui.Muted));
            string state = "Rien de bâti", gain = "";
            if (one.Kind != null && !one.IsFinished) state = one.IsBuilding ? $"{Works.Label(one.NextStage)}, encore {TimeLeft(one.WorksUntil - world.Clock.TotalMinutes)}" : "Chantier arrêté";
            else if (one.IsLivedIn) state = "Tu y habites";
            else if (one.Kind != null && one.Kind.IsHotel)
            {
                state = $"{one.Guests} sur {one.Kind.Units}";
                gain = $"{Ui.Money((long)one.Guests * one.Ask * Realty.NightsPerMonth)} / mois";
            }
            else if (one.Kind != null)
            {
                state = one.Kind.IsHouse ? one.Taken > 0 ? "Louée" : "Vide" : $"{one.Taken} sur {one.Kind.Units}";
                gain = $"{Ui.Money(RentOf(one))} / mois";
            }
            Ui.Label(card.transform, new Rect(14f, 94f, Column - 28f, 38f), state, Ui.Small, Ui.Muted);
            if (gain.Length > 0) Ui.Label(card.transform, new Rect(110f, 94f, Column - 124f, 38f), gain, Ui.Small, Ui.Gain, TextAnchor.MiddleRight);
            string alert = AlertOf(one);
            if (alert.Length > 0)
            {
                Ui.Icon(card.transform, new Rect(14f, 136f, 28f, 28f), "alerte", Amber);
                Ui.Label(card.transform, new Rect(52f, 130f, Column - 66f, 40f), alert, Ui.Small, AmberText);
            }
            else if (one.SalePrice > 0) Ui.Label(card.transform, new Rect(14f, 130f, Column - 28f, 40f), $"En vente à {Ui.Money(one.SalePrice)}", Ui.Small, Ui.GoldEdge);
            at += row;
        }

        void OpenProperty(string id)
        {
            propertyId = id;
            askDraft = saleDraft = staffDraft = NoDraft;
            spots.Remove("bien");
            spots.Remove("locataires");
            Go(ShowProperty);
        }

        // ---------------------------------------------------------------- Acheter un terrain

        void ShowParcel()
        {
            Head("Acheter un terrain");
            IReadOnlyList<Commune> communes = world.City.Communes;
            void Pick(int step)
            {
                int index = 0;
                while (communes[index] != parcelCommune) index++;
                parcelCommune = communes[(index + step + communes.Count) % communes.Count];
            }
            Turn(TitleHeight, parcelCommune.Name, () => Pick(-1), () => Pick(1));
            int price = Realty.LandPrice(parcelCommune.Id, parcelSize);
            StartSheet("terrain", TitleHeight + Ui.Touch + 10f, Ui.Touch + 14f);
            float half = (Column - 10f) / 2f;
            for (int i = 0; i < Realty.Sizes.Length; i++)
            {
                int size = Realty.Sizes[i];
                Ui.Tab(sheet, new Rect(Pad + i % 2 * (half + 10f), i / 2 * (Ui.Touch + 8f), half, Ui.Touch), SizeLabel(size), size == parcelSize, () =>
                {
                    parcelSize = size;
                    Draw();
                });
            }
            at = 2f * (Ui.Touch + 8f);
            SheetLine("Mètre carré", Ui.Money(Realty.MeterPrice(parcelCommune.Id)));
            SheetLine("Terrain", Ui.Money(price), Ui.GoldEdge, Ui.Body);
            SheetLine("J'ai", Ui.Money(world.Wealth - world.DirtyMoney), world.Wealth - world.DirtyMoney >= price ? (Color?)null : Ui.Warning);
            SheetTitle("On pourra y bâtir");
            foreach (BuildingKind building in BuildingKind.All)
            {
                if (building.Size != parcelSize) continue;
                Transform card = Ui.Box(sheet, new Rect(Pad, at, Column, 88f), Ui.Card).transform;
                Ui.Label(card, new Rect(16f, 4f, Column - 32f, 40f), building.Name, Ui.Small);
                Ui.Label(card, new Rect(16f, 44f, Column - 32f, 38f), "Avec le terrain", Ui.Small, Ui.Muted);
                Ui.Label(card, new Rect(16f, 44f, Column - 32f, 38f), Ui.Money(Realty.Value(parcelCommune.Id, building)), Ui.Small, null, TextAnchor.MiddleRight);
                at += 96f;
            }
            EndSheet();
            bool canBuy = client.MyProperties.Count < Realty.Limit && !IsRealtyBusy;
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Acheter", canBuy ? Ui.Accent : Ui.Disabled, canBuy ? () => Go(ShowParcelConfirm) : (Action)null, Ui.Body);
        }

        void ShowParcelConfirm() => Confirm("Acheter ce terrain ?", $"{SizeLabel(parcelSize)}, {parcelCommune.Name}", Realty.LandPrice(parcelCommune.Id, parcelSize),
            "Il faudra ensuite un permis de la mairie, puis payer le chantier en 4 fois.", "Acheter", () => DoRealty(ActionKind.BuyParcel, parcelCommune.Id, parcelSize), ShowProperties);

        // ---------------------------------------------------------------- La fiche d'un bien

        void ShowProperty()
        {
            Property one = MyProperty;
            if (one == null)
            {
                Back();
                return;
            }
            Head(NameOf(one));
            StartSheet("bien");
            const float photo = 200f;
            AddPropertyPhoto(cars, sheet, new Rect(Pad + (Column - photo / PhotoRatio) / 2f, 0f, photo / PhotoRatio, photo), one.CommuneId, one.Kind, one.Look, one.Stage);
            at = photo + 6f;
            SheetLine(CommuneName(one.CommuneId), SizeLabel(one.Size));
            if (IsRealtyBusy) SheetNote("L'agence enregistre…", Ui.GoldEdge);
            if (one.Kind == null) ShowBareLand(one);
            else if (!one.IsFinished) ShowWorksOf(one);
            else ShowFinished(one);
            at += 6f;
            SheetLink("Vendre", one.SalePrice > 0 ? $"Prix : {Ui.Money(one.SalePrice)}" : "À l'agence ou à un joueur", () =>
            {
                saleDraft = NoDraft;
                Go(ShowPropertySale);
            });
            EndSheet();
        }

        void ShowBareLand(Property one)
        {
            SheetNote($"Va à la mairie {OfPlace(CommuneName(one.CommuneId))} demander le permis de construire.", AmberText);
            foreach (BuildingKind building in BuildingKind.All)
            {
                if (building.Size != one.Size) continue;
                SheetTitle(building.Name);
                SheetLine("Chantier", Ui.Money(building.WorksPrice));
                SheetLine("Durée", Plural(building.WorksDays, "jour de jeu", "jours de jeu"));
                AddUsual(one.CommuneId, building);
            }
        }

        /// <summary>Ce que le bien rapporte au prix conseillé.</summary>
        void AddUsual(string communeId, BuildingKind building)
        {
            if (building.IsHotel)
            {
                SheetLine("Chambres", building.Units.ToString());
                SheetLine("Nuit conseillée", Ui.Money(Realty.UsualNight(communeId, building)));
                SheetLine("Recette du mois", Ui.Money((long)Realty.UsualNight(communeId, building) * building.Units * Realty.UsualGuests / 100 * Realty.NightsPerMonth), Ui.Gain);
                SheetNote(PerMonth + $", à {Realty.UsualGuests} % de chambres prises.");
                return;
            }
            if (!building.IsHouse) SheetLine("Logements", building.Units.ToString());
            SheetLine("Loyer conseillé", Ui.Money(Realty.UsualRent(communeId, building)));
            if (!building.IsHouse) SheetLine("Tout loué", Ui.Money((long)Realty.UsualRent(communeId, building) * building.Units), Ui.Gain);
            SheetNote(PerMonth + ".");
        }

        void ShowWorksOf(Property one)
        {
            for (var stage = BuildStage.Land; stage <= BuildStage.Finished; stage++)
            {
                bool isDone = stage <= one.Stage, isNow = one.IsBuilding && stage == one.NextStage;
                if (isDone || isNow) Ui.Icon(sheet, new Rect(Pad + 6f, at + 5f, 30f, 30f), isDone ? "ok" : "horloge", isDone ? Ui.Gain : Ui.GoldEdge);
                Ui.Label(sheet, new Rect(Pad + 48f, at, Column - 60f, 40f), Works.Label(stage), Ui.Small, isDone || isNow ? Color.white : Ui.Muted);
                Ui.Label(sheet, new Rect(Pad + 48f, at, Column - 60f, 40f), isDone ? "Fait" : isNow ? TimeLeft(one.WorksUntil - world.Clock.TotalMinutes) : Ui.Money(one.Kind.StagePrice(stage)), Ui.Small,
                    isDone ? Ui.Gain : isNow ? Ui.GoldEdge : Ui.Muted, TextAnchor.MiddleRight);
                at += 42f;
            }
            at += 8f;
            if (one.IsBuilding) SheetNote("Les maçons travaillent. L'étape suivante se paie après.");
            else SheetButton($"{Works.Label(one.NextStage)}, {Ui.Money(one.NextPrice)}", Ui.Accent, () => Go(ShowStageConfirm));
        }

        void ShowStageConfirm()
        {
            Property one = MyProperty;
            if (one == null || one.IsFinished || one.IsBuilding)
            {
                Back();
                return;
            }
            Confirm("Payer cette étape ?", $"{Works.Label(one.NextStage)}, {NameOf(one)}", one.NextPrice, $"Environ {Plural(Mathf.Max(1, Mathf.RoundToInt(one.Kind.StageDays(one.NextStage))), "jour", "jours")} de travaux, en jours de jeu.", "Payer",
                () => DoRealty(ActionKind.BuildProperty, propertyId), ShowProperty);
        }

        void ShowFinished(Property one)
        {
            BuildingKind building = one.Kind;
            if (building.IsHotel)
            {
                SheetStars("Étoiles", one.Stars);
                SheetLine("Chambres prises", $"{one.Guests} sur {building.Units}");
                SheetLine("Avis", one.StarCount > 0 ? $"{one.Rating.ToString("0.0").Replace('.', ',')} sur 5 ({one.StarCount})" : "Aucun");
            }
            SheetLine("État", $"{one.Condition} %", one.Condition < 70 ? AmberText : Ui.Gain);
            if (one.Condition < Realty.WorstForTenants) SheetNote("Trop abîmé : plus personne ne s'installe.", AmberText);
            if (one.Till > 0) SheetButton($"Retirer {Ui.Money(one.Till)}", Ui.Accent, () => DoRealty(ActionKind.CollectRent, propertyId));
            else SheetLine("En caisse", Ui.Money(0));
            if (one.RepairPrice > 0) SheetButton($"Réparer, {Ui.Money(one.RepairPrice)}", Ui.Card, () => Go(ShowRepairConfirm));
            if (one.IsLivedIn) SheetNote("Tu y habites : elle n'est pas à louer.");
            else
            {
                if (!building.IsHotel) SheetLink(building.IsHouse ? "Locataire" : "Locataires", building.IsHouse ? one.Taken > 0 ? "Louée" : "Personne" : $"{one.Taken} sur {building.Units} logements", () => Go(ShowTenants));
                AddAskSettings(one);
            }
            if (building.IsHotel) AddHotelSettings(one);
            if (building.IsHouse && !one.IsLivedIn && one.Taken == 0) SheetButton("Habiter ici", Ui.Card, () => Go(ShowLiveInConfirm));
        }

        void ShowRepairConfirm()
        {
            Property one = MyProperty;
            if (one == null || one.RepairPrice == 0)
            {
                Back();
                return;
            }
            Confirm("Remettre en état ?", $"{NameOf(one)}, état {one.Condition} %", one.RepairPrice, "Un bien abîmé se vend moins cher et finit par faire fuir les locataires.", "Réparer", () => DoRealty(ActionKind.RepairProperty, propertyId), ShowProperty);
        }

        void ShowLiveInConfirm()
        {
            Property one = MyProperty;
            if (one == null || one.IsLivedIn)
            {
                Back();
                return;
            }
            Confirm("Habiter ici ?", $"{NameOf(one)}, {CommuneName(one.CommuneId)}", 0, "Tu quittes ton logement actuel. Tant que tu y vis, la maison n'est plus à louer.", "Emménager", () => DoRealty(ActionKind.LiveInProperty, propertyId), ShowProperty);
        }

        static int PercentOf(long price, long whole) => whole <= 0 ? 100 : (int)Math.Round(price * 100.0 / whole / AskStep) * AskStep;

        /// <summary>Loyer ou prix d'une nuit, par pas de 5 % du conseil, puis la caution.</summary>
        void AddAskSettings(Property one)
        {
            bool isHotel = one.Kind.IsHotel;
            int usual = one.UsualAsk, percent = askDraft != NoDraft ? askDraft : one.Ask > 0 ? PercentOf(one.Ask, usual) : 100;
            int price = askDraft == NoDraft && one.Ask > 0 ? one.Ask : (int)((long)usual * percent / 100);
            SheetTitle(isHotel ? "Prix d'une nuit" : "Loyer demandé");
            if (!isHotel) SheetNote(PerMonth + ".");
            SheetStep(Ui.Money(price), $"{percent} % du conseil", percent - AskStep >= Realty.MinAsk ? () => askDraft = percent - AskStep : (Action)null, percent + AskStep <= Realty.MaxAsk ? () => askDraft = percent + AskStep : (Action)null);
            SheetLine("Conseillé", Ui.Money(usual));
            if (percent > Realty.MostForGame && !isHotel) SheetNote($"Au-delà de {Realty.MostForGame} %, plus aucun habitant du jeu ne vient. Seul un joueur peut louer.", AmberText);
            if (isHotel)
            {
                int guests = Realty.Guests(one.Stars, percent);
                SheetLine("Clients prévus", $"{guests} %");
                SheetLine("Recette prévue", Ui.Money((long)price * one.Kind.Units * guests / 100 * Realty.NightsPerMonth), Ui.Gain);
                SheetNote(PerMonth + ".");
            }
            if (one.Ask == 0) SheetButton(isHotel ? $"Ouvrir à {Ui.Money(price)}" : $"Louer à {Ui.Money(price)}", Ui.Accent, () => SendAsk(price));
            else if (price != one.Ask) SheetButton($"Passer à {Ui.Money(price)}", Ui.Accent, () => SendAsk(price));
            if (one.Ask > 0) SheetButton(isHotel ? "Fermer l'hôtel" : "Ne plus louer", Ui.Card, () => SendAsk(0));
            if (isHotel) return;
            SheetTitle("Caution");
            float third = (Column - 20f) / 3f;
            for (int i = 0; i <= Realty.MaxDepositMonths; i++)
            {
                int months = i;
                Ui.Tab(sheet, new Rect(Pad + i * (third + 10f), at, third, Ui.Touch), months == 0 ? "Aucune" : $"{months} mois", one.DepositMonths == months, () =>
                {
                    if (one.DepositMonths != months) DoRealty(ActionKind.SetDeposit, propertyId, months);
                });
            }
            at += Ui.Touch + 10f;
        }

        void SendAsk(int price)
        {
            DoRealty(ActionKind.SetAsk, propertyId, price);
            askDraft = NoDraft;
        }

        void AddHotelSettings(Property one)
        {
            int staff = staffDraft != NoDraft ? staffDraft : one.Staff;
            SheetTitle("Employés");
            SheetStep(Plural(staff, "personne", "personnes"), staff >= Realty.FullStaff ? "Équipe complète" : $"{Realty.FullStaff} au complet", staff > Realty.MinStaff ? () => staffDraft = staff - 1 : (Action)null,
                staff < Realty.FullStaff ? () => staffDraft = staff + 1 : (Action)null);
            SheetLine("Salaires", Ui.Money((long)staff * Realty.StaffPay));
            SheetNote(PerMonth + ".");
            if (staff != one.Staff) SheetButton($"Passer à {Plural(staff, "employé", "employés")}", Ui.Accent, () =>
            {
                DoRealty(ActionKind.SetHotelStaff, propertyId, staff);
                staffDraft = NoDraft;
            });
            SheetTitle("Équipement");
            SheetLine("Aujourd'hui", Realty.Levels[Mathf.Clamp(one.Level, 0, Realty.Levels.Length - 1)]);
            if (one.LevelPrice <= 0) return;
            SheetLine(Realty.Levels[one.Level + 1], Ui.Money(one.LevelPrice), Ui.GoldEdge);
            SheetButton("Améliorer l'équipement", Ui.Card, () => Go(ShowLevelConfirm));
        }

        void ShowLevelConfirm()
        {
            Property one = MyProperty;
            if (one == null || one.LevelPrice == 0)
            {
                Back();
                return;
            }
            Confirm("Améliorer l'équipement ?", $"{Realty.Levels[one.Level + 1]}, {CommuneName(one.CommuneId)}", one.LevelPrice, "Un meilleur équipement donne une étoile de plus, et plus de clients.", "Payer", () => DoRealty(ActionKind.UpgradeHotel, propertyId), ShowProperty);
        }

        // ---------------------------------------------------------------- Locataires

        void ShowTenants()
        {
            Property one = MyProperty;
            if (one == null || one.Kind == null)
            {
                Back();
                return;
            }
            Head(one.Kind.IsHouse ? "Locataire" : "Locataires");
            StartSheet("locataires");
            int free = one.Kind.Units - one.Taken;
            if (one.Taken > 0) SheetLine("Loyers du mois", Ui.Money(RentOf(one)), Ui.Gain, Ui.Body);
            if (one.Taken > 0) SheetNote(PerMonth + ".");
            if (free > 0) SheetNote(one.Taken == 0 ? "Personne pour l'instant." : Plural(free, "logement vide", "logements vides") + ".", AmberText);
            const float row = 150f, button = 120f;
            for (int i = 0; i < one.Units.Count; i++)
            {
                Tenancy unit = one.Units[i];
                if (!unit.IsTaken) continue;
                int rank = i;
                Transform card = Ui.Box(sheet, new Rect(Pad, at, Column, row - 8f), Ui.Card).transform;
                bool canEnd = unit.EndDay == 0;
                float wide = Column - 32f - (canEnd ? button + 8f : 0f);
                Shorten(Ui.Label(card, new Rect(16f, 6f, wide, 42f), unit.Name, Ui.Body));
                Ui.Label(card, new Rect(16f, 50f, wide, 38f), $"{Ui.Money(unit.Rent)} / mois", Ui.Small, Ui.Muted);
                Ui.Label(card, new Rect(16f, 92f, Column - 32f - (canEnd ? button + 8f : 0f), 38f), unit.EndDay > 0 ? EndLabel(unit) : unit.UnpaidMonths > 0 ? $"{unit.UnpaidMonths} mois impayé{(unit.UnpaidMonths > 1 ? "s" : "")}" : unit.IsPlayer ? "Joueur" : "À jour",
                    Ui.Small, unit.UnpaidMonths > 0 ? Ui.Warning : unit.EndDay > 0 ? AmberText : Ui.Muted);
                if (canEnd)
                {
                    bool isOn = !IsRealtyBusy;
                    // Une carte grise sur une carte grise ne se verrait pas.
                    Ui.Button(card, new Rect(Column - button - 12f, (row - 8f - Ui.Touch) / 2f, button, Ui.Touch), "Fin de\nbail", isOn ? Color.white : Ui.Disabled, isOn ? () =>
                    {
                        endRank = rank;
                        Go(ShowEndLeaseConfirm);
                    } : (Action)null, Ui.Small);
                }
                at += row;
            }
            EndSheet();
        }

        string EndLabel(Tenancy lease)
        {
            string left = LeaseLeft(lease);
            return left.Length == 0 ? "Fin du bail maintenant" : $"Fin dans {left}";
        }

        /// <summary>Un jour de jeu dure une heure réelle : un bail se compte en vrais jours, comme son mois.</summary>
        string LeaseLeft(Tenancy lease)
        {
            int hours = lease.EndDay - world.Clock.Day;
            return hours <= 0 ? "" : hours < 24 ? $"{hours} h réelle{(hours > 1 ? "s" : "")}" : Plural(hours / 24, "jour réel", "jours réels");
        }

        void ShowEndLeaseConfirm()
        {
            Property one = MyProperty;
            Tenancy unit = one != null && endRank < one.Units.Count ? one.Units[endRank] : null;
            if (unit == null || !unit.IsTaken || unit.EndDay > 0)
            {
                Back();
                return;
            }
            Confirm("Finir ce bail ?", $"{unit.Name}, loyer du mois :", unit.Rent, "Le locataire part dans un mois (4 jours réels). D'ici là, il paie encore son loyer.", "Finir le bail", () => DoRealty(ActionKind.EndLease, propertyId, endRank), ShowTenants);
        }

        // ---------------------------------------------------------------- Vendre

        int SalePercent => saleDraft != NoDraft ? saleDraft : MyProperty != null && MyProperty.SalePrice > 0 ? PercentOf(MyProperty.SalePrice, MyProperty.Paid) : 100;
        static long SaleAt(Property one, int percent) => (long)one.Paid * percent / 100;

        void ShowPropertySale()
        {
            Property one = MyProperty;
            if (one == null)
            {
                Back();
                return;
            }
            Head("Vendre");
            StartSheet("vente");
            SheetLine("Il t'a coûté", Ui.Money(one.Paid));
            if (one.Till > 0) SheetNote($"Retire d'abord la caisse : {Ui.Money(one.Till)}.", AmberText);
            SheetTitle("À un joueur");
            int percent = SalePercent;
            long price = saleDraft == NoDraft && one.SalePrice > 0 ? one.SalePrice : SaleAt(one, percent);
            // Un prix tient dans un nombre entier du protocole : deux milliards au plus.
            bool canRaise = percent + AskStep <= Realty.MaxSale && SaleAt(one, percent + AskStep) <= int.MaxValue;
            SheetStep(Ui.Money(price), $"{percent} % du coût", percent - AskStep >= Realty.MinSale ? () => saleDraft = percent - AskStep : (Action)null, canRaise ? () => saleDraft = percent + AskStep : (Action)null);
            if (price != one.SalePrice) SheetButton(one.SalePrice > 0 ? "Changer le prix" : "Mettre en vente", Ui.Accent, () => Go(ShowOfferConfirm));
            if (one.SalePrice > 0)
            {
                SheetNote($"En vente à {Ui.Money(one.SalePrice)}.", Ui.GoldEdge);
                SheetButton("Retirer l'annonce", Ui.Card, () =>
                {
                    DoRealty(ActionKind.OfferProperty, propertyId);
                    saleDraft = NoDraft;
                });
            }
            SheetTitle("À l'agence, tout de suite");
            SheetLine("Reprise", Ui.Money(one.Resale), Ui.GoldEdge, Ui.Body);
            SheetButton("Vendre à l'agence", Ui.Card, () => Go(ShowAgencyConfirm));
            EndSheet();
        }

        void ShowOfferConfirm()
        {
            Property one = MyProperty;
            if (one == null)
            {
                Back();
                return;
            }
            int price = (int)Math.Min(int.MaxValue, SaleAt(one, SalePercent));
            Confirm("Mettre en vente ?", $"{NameOf(one)}, {CommuneName(one.CommuneId)}", price, "Tous les joueurs verront l'annonce. Le premier qui paie ce prix devient propriétaire.", "Mettre en vente", () =>
            {
                DoRealty(ActionKind.OfferProperty, propertyId, price);
                saleDraft = NoDraft;
            }, ShowPropertySale);
        }

        void ShowAgencyConfirm()
        {
            Property one = MyProperty;
            if (one == null)
            {
                Back();
                return;
            }
            Confirm("Vendre à l'agence ?", $"{NameOf(one)}, {CommuneName(one.CommuneId)}", one.Resale, $"Il t'a coûté {Ui.Money(one.Paid)}. La vente est immédiate et définitive.", "Vendre", () => DoRealty(ActionKind.SellProperty, propertyId), ShowProperties);
        }
    }
}
