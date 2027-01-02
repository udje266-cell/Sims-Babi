using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// MyBusiness, l'appli du patron : ses business et ce qu'il y a à faire, créer le sien pas à pas (genre, bâtiment, terrain, nom), reprendre un commerce, visiter un terrain, s'y rendre, puis grandir par objectifs et travaux.
    /// Les règles sont dans Core/Online/Company.cs, CompanyStages.cs et Premises.cs ; le serveur vérifie tout.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color MyBusinessColor = new Color(0.05f, 0.24f, 0.33f);
        const float PhotoShape = 320f / 420f;

        /// <summary>L'entreprise en préparation : elle reste là tant qu'on ne l'a pas ouverte, même après une visite de terrain.</summary>
        CompanyKind draftKind;
        int draftStyle, draftWall, draftIcon, draftColor, draftPlot = -1, draftCommune = -1;
        bool draftSociety;
        string draftName = "", draftFirst = "", draftSecond = "";

        /// <summary>Un même essai garde ses détails d'une page à l'autre ; « Autres détails » en tire un nouveau.</summary>
        int draftLook;
        string DraftId => $"{client.PlayerId} {draftLook}";
        byte DraftPaint => Premises.Encode(draftStyle, draftWall);
        byte DraftLogo => CompanyLogo.Encode(draftIcon, draftColor);
        string HereId => client.StreetCommuneId.Length > 0 ? Area.ParentId(client.StreetCommuneId) : world.Commune?.Id ?? world.City.Communes[0].Id;
        Commune DraftPlace => world.City.Communes[Mathf.Clamp(draftCommune, 0, world.City.Communes.Count - 1)];

        void CompanyPhoto(Transform parent, Rect area, CompanyKind kind, int level, byte paint, byte logo, string id, string name = "")
        {
            var image = Ui.Place(Ui.Rect(parent, "Photo"), area).gameObject.AddComponent<RawImage>();
            image.texture = cars.Building(kind, level, paint, logo, id, name);
            image.raycastTarget = false;
        }

        // ---------------------------------------------------------------- L'accueil

        void ShowBusinesses()
        {
            Head("MyBusiness");
            StartSheet("mybusiness");
            foreach (CompanyOffer offer in client.CompanyOffers)
            {
                string id = offer.Id;
                SheetLink(offer.Kind == CompanyOfferKind.Job ? "On veut t'embaucher" : "On te propose des parts", offer.CompanyName, () =>
                {
                    offerId = id;
                    Go(ShowCompanyOffer);
                });
            }
            if (HasCompany) AddCompanyCard();
            foreach (Business one in Trades.Owned)
            {
                BusinessKind kind = one.Kind;
                string problem = one.WhyClosed(world.Clock.Day);
                SheetLink(kind.Name, problem != null ? "Fermé" : one.Trouble != null ? "Un ennui à régler" : $"En caisse : {Ui.Money(one.till)}", () => Show(kind, ShowMine));
            }
            if (!HasCompany)
            {
                if (Trades.Owned.Count == 0) SheetNote("Deviens ton propre patron. Choisis un business, son bâtiment et son terrain, puis fais-le grandir.");
                SheetButton(draftKind == null ? "Créer mon business" : $"Reprendre : {draftKind.Name}", Ui.Accent, () => Go(draftKind == null ? ShowKinds : (Action)ShowDraft));
                if (draftKind != null) SheetButton("En choisir un autre", Ui.Card, () => Go(ShowKinds));
            }
            SheetTitle("Aller plus loin");
            SheetLink("Reprendre un commerce", Trades.IsOpen ? $"{BusinessKind.All.Count - Trades.Owned.Count} à vendre, l'équipe est déjà là" : $"Dès {Millions(Businesses.OpenBalance)} sur La Vague", () => Go(ShowTrades));
            SheetLink("Visiter un terrain", "On te dépose juste devant", () =>
            {
                if (draftCommune < 0) draftCommune = Mathf.Max(0, IndexOf(HereId));
                Go(ShowLand);
            });
            SheetLink("Immobilier", "Construire et louer", () => Go(ShowEstate));
            EndSheet();
        }

        /// <summary>Son entreprise : sa photo, son niveau, la prochaine chose à faire.</summary>
        void AddCompanyCard()
        {
            bool isHead = MyRole >= CompanyRole.Manager;
            const float photo = 196f;
            float tall = 340f;
            Image card = Ui.Box(sheet, new Rect(Pad, at, Column, tall), Ui.Card);
            Ui.MakeClickable(card, () => Go(ShowCompany));
            CompanyPhoto(card.transform, new Rect((Column - photo / PhotoShape) / 2f, 6f, photo / PhotoShape, photo), Firm.Kind, Firm.Level, Firm.Paint, Firm.Logo, Firm.Id, Firm.Name);
            PaperCard.Shrink(Ui.Label(card.transform, new Rect(18f, 204f, Column - 36f, 44f), Firm.Name, Ui.Body));
            PaperCard.Shrink(Ui.Label(card.transform, new Rect(18f, 244f, Column - 36f, 36f), $"Niveau {Firm.Level} sur {Firm.Kind.Stages.Length} : {Firm.Stage.Name}", Ui.Small, Ui.Muted));
            Ui.Bar(card.transform, new Rect(18f, 290f, Column - 36f, 14f), GrowthPart(), Ui.Accent);
            Ui.Label(card.transform, new Rect(18f, 304f, Column - 36f, 34f), isHead ? $"En caisse : {Ui.Money(Firm.Till)}" : "Touche pour voir ton équipe", Ui.Small, Ui.Muted);
            at += tall + 10f;
            AddNextStep();
            AddGoThere();
            at += 6f;
        }

        /// <summary>La part des objectifs déjà remplie, chacun comptant autant.</summary>
        float GrowthPart()
        {
            CompanyGoal[] goals = Firm.Stage.Goals;
            if (goals.Length == 0) return 1f;
            float done = 0f;
            foreach (CompanyGoal goal in goals) done += goal.Kind == GoalKind.Wages ? Firm.IsReached(goal) ? 1f : 0f : Mathf.Clamp01(Firm.Reached(goal) / (float)goal.Target);
            return done / goals.Length;
        }

        /// <summary>« Que faire maintenant ? » : une seule chose, la plus utile.</summary>
        void AddNextStep()
        {
            (string title, string detail, Action open) = NextStep();
            at += 2f;
            Ui.Label(sheet, new Rect(Pad + 6f, at, Column - 12f, 36f), "Que faire maintenant ?", Ui.Small, Ui.GoldEdge);
            at += 40f;
            if (open != null) SheetLink(title, detail, open);
            else SheetNote($"{title}. {detail}.");
        }

        (string Title, string Detail, Action Open) NextStep()
        {
            CompanyStage stage = Firm.Stage, next = Firm.Next;
            if (MyRole < CompanyRole.Manager) return Myself is { IsPaid: true } ? ("Ta journée est gagnée", "Nouveau quota au prochain jour de jeu", null)
                : ("Va servir les clients", $"Encore {Mathf.Max(0, Firm.QuotaOf(Myself) - Myself.Served)} pour ta paie, devant {Firm.Name}", null);
            if (Dues > 0) return ("Paie les salaires", $"{Ui.Money(Dues)} à trouver", () => Go(ShowTill));
            if (Firm.Stock < stage.DayLimit / 2) return Company.StockCost(stage.DayLimit) > Firm.Till ? ("Remplis la caisse", "Pour acheter tes marchandises", () => StartSum(Sum.PutIn)) : ("Achète des marchandises", "Sans elles, rien ne se vend", () => Go(ShowStock));
            if (Firm.Team.Count + Firm.HelperCount < 2) return ("Embauche quelqu'un", "Un joueur, ou un PNJ", () => Go(ShowTeam));
            if (next != null && Firm.GoalsLeft == 0)
            {
                if (MyRole != CompanyRole.Boss) return ("Objectifs remplis", "Le patron peut lancer les travaux", () => Go(ShowGrowth));
                return Firm.Till >= next.Works ? ("Lance les travaux", $"Vers {next.Name}", () => Go(ShowGrowth)) : ("Mets de côté pour les travaux", $"Encore {Ui.Money(next.Works - Firm.Till)}", () => Go(ShowGrowth));
            }
            if (Firm.SoldToday < stage.DayLimit) return ("Va servir tes clients", $"Reste {Ui.Money(stage.DayLimit - Firm.SoldToday)} à gagner", () => Go(ShowService));
            return ("Recette du jour faite", "Les clients reviennent à minuit", () => Go(ShowGrowth));
        }

        void ShowService()
        {
            if (!HasCompany)
            {
                Back();
                return;
            }
            Head("Servir les clients");
            StartSheet("service");
            int line = 1;
            void Step(string text) => SheetNote($"{line++}. {text}");
            Step($"Va devant {Firm.Name}, à {CommuneName(Firm.CommuneId)}.");
            Step("Touche son nom, puis « Prendre mon service ».");
            Step($"Un client parle : choisis l'article, puis la façon, en moins de {CompanyOrder.PatienceSeconds} secondes.");
            Step("Les deux justes : prix entier. Un seul : moitié prix.");
            AddGoThere();
            EndSheet();
        }

        // ---------------------------------------------------------------- S'y rendre

        bool IsAtCompany
        {
            get
            {
                if (!client.IsInStreet || client.Me == null || client.StreetCommuneId != Firm.CommuneId) return false;
                foreach (Facade shop in client.Facades.Values)
                {
                    if (shop.CompanyId != Firm.Id) continue;
                    client.Me.Walk.At(client.Now, out MapPoint position, out _);
                    return StreetMap.Distance(position, Plots.Of(StreetMap.Of(Firm.CommuneId))[shop.Plot].Door) <= Protocol.CounterMeters;
                }
                return false;
            }
        }

        void AddGoThere()
        {
            if (IsAtCompany) SheetNote("Tu es devant la porte.", Ui.Gain);
            else AddRide("M'y rendre", Firm.CommuneId, withWave => DoCompany(ActionKind.GoToCompany, "", withWave ? 1 : 0));
        }

        /// <summary>Un voyage rapide : gratuit dans la commune, payé comme celui de la carte ailleurs, avec le moyen qui a de quoi.</summary>
        void AddRide(string label, string communeId, Action<bool> ride)
        {
            int price = Fares.ToBusiness(HereId, communeId, world.Clock.HourOfDay);
            bool withWave = price > 0 && world.Money < price && Wave.IsOpen;
            SheetButton(price == 0 ? label : $"{label}, {Ui.Money(price)}", Ui.Card, () =>
            {
                ride(withWave);
                Close();
            });
        }

        // ---------------------------------------------------------------- Créer : le genre

        void ShowKinds()
        {
            if (HasCompany)
            {
                Back();
                return;
            }
            Head("Quel business ?");
            StartSheet("genres");
            const float side = (Column - 10f) / 2f, photo = side * PhotoShape, tall = photo + 92f;
            for (int i = 0, place = 0; i < CompanyKind.All.Count; i++, place++)
            {
                CompanyKind kind = CompanyKind.All[i];
                if (kind.IsTech && !CompanyKind.All[i - 1].IsTech)
                {
                    at += (place + 1) / 2 * (tall + 10f);
                    place = 0;
                    SheetTitle("L'informatique");
                }
                Image card = Ui.Box(sheet, new Rect(Pad + place % 2 * (side + 10f), at + place / 2 * (tall + 10f), side, tall), Ui.Card);
                // Un exemple différent par genre, à un niveau déjà parlant.
                CompanyPhoto(card.transform, new Rect(4f, 4f, side - 8f, photo - 6f), kind, 3, Premises.Encode(kind.IsTech ? Premises.Techno : (i * 3 + 1) % Premises.Techno, (i * 7 + 2) % Premises.Walls.Length), (byte)(i % Company.LogoColors), kind.Id);
                PaperCard.Shrink(Ui.Label(card.transform, new Rect(12f, photo, side - 20f, 44f), ShortName(kind), Ui.Body));
                Ui.Label(card.transform, new Rect(12f, photo + 42f, side - 20f, 38f), $"Dès {Millions(kind.Stake)}", Ui.Small, Wave.CanPay(Company.CreationCost(kind, false)) ? Ui.Gain : Ui.Muted);
                Ui.MakeClickable(card, () =>
                {
                    StartDraft(kind);
                    Go(ShowKind);
                });
                if (i == CompanyKind.All.Count - 1) at += (place + 2) / 2 * (tall + 10f);
            }
            EndSheet();
        }

        void StartDraft(CompanyKind kind)
        {
            if (draftKind == null)
            {
                draftLook = UnityEngine.Random.Range(1, 100000);
                byte paint = Premises.PaintOf(DraftId);
                draftStyle = Premises.StyleOf(paint);
                draftWall = Premises.WallOf(paint);
                draftColor = draftLook % Company.LogoColors;
                draftIcon = draftLook / 11 % Company.LogoIcons;
            }
            if (draftCommune < 0) draftCommune = Mathf.Max(0, IndexOf(HereId));
            // Un business d'informatique propose d'abord l'architecture Techno ; le patron en change s'il veut.
            if (kind != draftKind && kind.IsTech) draftStyle = Premises.Techno;
            draftKind = kind;
        }

        /// <summary>Le genre choisi : ce qu'il coûte, ce qu'il rapporte, et jusqu'où il peut grandir.</summary>
        void ShowKind()
        {
            if (!HasDraft()) return;
            CompanyStage first = draftKind.At(1);
            Head(draftKind.Name);
            StartSheet("genre", TitleHeight, Ui.Touch + 14f);
            SheetNote(draftKind.Story);
            SheetLine("Mise de départ", Ui.Money(draftKind.Stake), Ui.GoldEdge, Ui.Body);
            SheetLine("Gain par jour, au plus", Ui.Money(first.DayLimit - Company.StockCost(first.DayLimit)), Ui.Gain);
            SheetLine("Équipe", $"{first.Seats}, joueurs ou PNJ");
            SheetTitle("Il grandit avec toi");
            SheetNote("À chaque niveau : des objectifs à remplir, puis des travaux à payer.");
            for (int i = 1; i <= draftKind.Stages.Length; i++) AddStageRow(draftKind, i, DraftPaint, DraftLogo, DraftId, 0);
            EndSheet();
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Choisir ce business", Ui.Accent, () => Go(ShowLook), Ui.Body);
        }

        /// <summary>Un niveau : sa photo, son nom, ses étages et ses travaux.</summary>
        void AddStageRow(CompanyKind kind, int level, byte paint, byte logo, string id, int current)
        {
            CompanyStage stage = kind.At(level);
            const float photo = 112f;
            Image card = Ui.Box(sheet, new Rect(Pad, at, Column, photo + 8f), level == current ? Ui.Gold : Ui.Card);
            CompanyPhoto(card.transform, new Rect(4f, 4f, photo / PhotoShape, photo), kind, level, paint, logo, id);
            float left = photo / PhotoShape + 16f, wide = Column - left - 10f;
            PaperCard.Shrink(Ui.Label(card.transform, new Rect(left, 4f, wide, 40f), $"{level}. {stage.Name}", Ui.Body));
            PaperCard.Shrink(Ui.Label(card.transform, new Rect(left, 42f, wide, 36f), (stage.Floors == 1 ? "De plain-pied" : kind.Id == CompanyKind.HotelId ? $"{stage.Floors} étages" : $"{stage.Floors} niveaux") + (level == current ? ", tu es ici" : ""), Ui.Small, Ui.Muted));
            PaperCard.Shrink(Ui.Label(card.transform, new Rect(left, 78f, wide, 36f), stage.Works == 0 ? "Dans la mise" : $"Travaux : {Ui.Money(stage.Works)}", Ui.Small, level <= current ? Ui.Gain : Ui.GoldEdge));
            at += photo + 16f;
        }

        bool HasDraft()
        {
            if (draftKind != null && !HasCompany) return true;
            draftKind = null;
            BackTo(ShowBusinesses);
            return false;
        }

        /// <summary>Pour une carte étroite.</summary>
        static string ShortName(CompanyKind kind) => kind.Id switch { "salon" => "Coiffure", "boutique" => "Mode", "sport" => "Salle de sport", "depannage" => "Réparation", "informatique" => "Informatique", "jeux" => "Jeux vidéo", "donnees" => "Données", _ => kind.Name };

        /// <summary>Où l'on en est de la création, en haut à droite.</summary>
        void StepMark(int step) => Ui.Label(page, new Rect(Inside - 84f, 0f, 70f, TitleHeight - 6f), $"{step}/3", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);

        // ---------------------------------------------------------------- Créer : le bâtiment

        void ShowLook()
        {
            if (!HasDraft()) return;
            Head("Ton bâtiment", 0f, 70f);
            StepMark(1);
            AddLookPage(draftKind, 1, DraftId, "Choisir ce bâtiment", () => Go(ShowLand));
        }

        /// <summary>L'aperçu en grand, puis l'architecture, les murs et la couleur. Pour une création comme pour une nouvelle façade.</summary>
        void AddLookPage(CompanyKind kind, int level, string id, string label, Action next)
        {
            StartSheet("batiment", TitleHeight, Ui.Touch + 14f);
            float tall = Column * 0.62f;
            Image card = Ui.Box(sheet, new Rect(Pad, at, Column, tall), Ui.Card);
            float wide = (tall - 8f) / PhotoShape;
            CompanyPhoto(card.transform, new Rect((Column - wide) / 2f, 4f, wide, tall - 8f), kind, Mathf.Max(level, lookLevel), DraftPaint, DraftLogo, id, draftName);
            at += tall + 8f;
            if (lookLevel > level) SheetNote($"Aperçu au niveau {lookLevel}, {kind.At(lookLevel).Name}. Tu commences au niveau {level}.");
            SheetButton(lookLevel > level ? "Voir le départ" : "Voir ce qu'il deviendra", Ui.Card, () =>
            {
                lookLevel = lookLevel > level ? 0 : Mathf.Min(kind.Stages.Length, level + Mathf.Max(2, kind.Stages.Length - 3));
                Draw();
            });
            Choice("Architecture", Premises.Styles[draftStyle], by => draftStyle = (draftStyle + by + Premises.Styles.Length) % Premises.Styles.Length);
            Choice("Murs", Premises.WallNames[draftWall], by => draftWall = (draftWall + by + Premises.Walls.Length) % Premises.Walls.Length);
            if (!HasCompany)
            {
                SheetTitle("Ta couleur");
                AddSwatches(Company.LogoColors, draftColor, i => CompanyLogo.Colors[i], null, i => draftColor = i);
                SheetButton("Autres fenêtres, toit et détails", Ui.Card, () =>
                {
                    draftLook++;
                    Draw();
                });
            }
            EndSheet();
            bool isReady = next != null;
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), label, isReady ? Ui.Accent : Ui.Disabled, next, Ui.Body);

            void Choice(string title, string value, Action<int> turn) => SheetStepArrows(value, title, () => turn(-1), () => turn(1));
        }

        /// <summary>Le niveau montré par l'aperçu, ou 0 pour celui d'aujourd'hui.</summary>
        int lookLevel;

        void SheetStepArrows(string value, string detail, Action before, Action after)
        {
            void Side(float x, string icon, Action turn) => Ui.Button(sheet, new Rect(x, at, Ui.Touch, Ui.Touch), null, Ui.Card, () =>
            {
                turn();
                Draw();
            }, Ui.Body, icon);
            Side(Pad, "precedent", before);
            float left = Pad + Ui.Touch, wide = Column - 2f * Ui.Touch;
            PaperCard.Shrink(Ui.Label(sheet, new Rect(left + 4f, at + 4f, wide - 8f, 46f), value, Ui.Body, null, TextAnchor.MiddleCenter));
            Ui.Label(sheet, new Rect(left, at + 48f, wide, 38f), detail, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            Side(Pad + Column - Ui.Touch, "suivant", after);
            at += Ui.Touch + 8f;
        }

        void AddSwatches(int count, int chosen, Func<int, Color> colorOf, Func<int, string> iconOf, Action<int> pick)
        {
            const int perRow = 4;
            const float gap = 10f, each = (Column - (perRow - 1) * gap) / perRow, tall = 78f;
            for (int i = 0; i < count; i++)
            {
                int one = i;
                var place = new Rect(Pad + i % perRow * (each + gap), at + i / perRow * (tall + gap), each, tall);
                if (i == chosen) Ui.Outline(sheet, new Rect(place.x - 2f, place.y - 2f, place.width + 4f, place.height + 4f), Ui.Accent);
                Image cell = Ui.Box(sheet, place, colorOf(i));
                string icon = iconOf != null ? iconOf(i) : i == chosen ? "ok" : null;
                if (icon != null) Ui.Icon(cell.transform, new Rect((each - 44f) / 2f, 17f, 44f, 44f), icon, Color.white);
                Ui.MakeClickable(cell, () =>
                {
                    pick(one);
                    Draw();
                });
            }
            at += (count + perRow - 1) / perRow * (tall + gap) + 4f;
        }

        // ---------------------------------------------------------------- Le terrain, à choisir ou seulement à visiter

        void ShowLand()
        {
            bool isDrafting = draftKind != null && !HasCompany;
            Commune commune = DraftPlace;
            int count = Plots.CommonCount(StreetMap.Of(commune.Id));
            Head(isDrafting ? "Ton terrain" : "Visiter un terrain", 0f, isDrafting ? 70f : 0f);
            if (isDrafting) StepMark(2);
            StartSheet("terrain", TitleHeight, isDrafting ? Ui.Touch + 14f : 0f);
            int communes = world.City.Communes.Count;
            void Move(int by)
            {
                draftCommune = (Mathf.Max(0, draftCommune) + by + communes) % communes;
                draftPlot = -1;
            }
            SheetStepArrows(commune.Name, commune.Id == HereId ? "Tu es ici" : "Commune", () => Move(-1), () => Move(1));
            void Turn(int by)
            {
                int start = draftPlot < 0 && by < 0 ? 0 : draftPlot;
                draftPlot = (start + by + count) % count;
            }
            SheetStepArrows(draftPlot < 0 ? "Le premier libre" : $"Terrain n° {draftPlot + 1}", $"{count} dans la rue", () => Turn(-1), () => Turn(1));
            if (draftPlot >= 0)
            {
                bool isTaken = client.StreetCommuneId == commune.Id && !StreetHouses.IsFree(client, Plots.Of(StreetMap.Of(commune.Id)), draftPlot);
                SheetNote(isTaken ? "Quelqu'un y est en ce moment. Tu peux le garder : s'il est pris, on te met sur le terrain libre d'à côté." : "Visite-le avant de te décider : on te dépose juste devant.", isTaken ? AmberText : (Color?)null);
                SheetButton("Laisser le jeu choisir", Ui.Card, () =>
                {
                    draftPlot = -1;
                    Draw();
                });
            }
            else SheetNote("Choisis un terrain avec les flèches, ou laisse le jeu prendre le premier libre.");
            AddRide(draftPlot < 0 ? "Visiter un terrain libre" : "Visiter ce terrain", commune.Id, withWave => DoCompany(ActionKind.VisitPlot, $"{commune.Id}|{draftPlot}", withWave ? 1 : 0));
            if (!isDrafting && !HasCompany) SheetNote("Il te plaît ? Reviens ici et touche « Créer mon business » : ce terrain sera gardé.");
            EndSheet();
            if (isDrafting) Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), "Choisir ce terrain", Ui.Accent, () => Go(ShowDraft), Ui.Body);
        }

        // ---------------------------------------------------------------- Le nom, puis l'ouverture

        string DraftName => client.MayWrite ? draftName.Trim() : draftFirst.Length > 0 && draftSecond.Length > 0 ? $"{draftFirst} {draftSecond}" : "";
        bool IsDraftNamed => client.MayWrite ? DraftName.Length >= Company.MinName && DraftName.IndexOf('|') < 0 : DraftName.Length > 0;
        GameObject openDraft, draftHint;

        string DraftProblem
        {
            get
            {
                if (world.Law.RecordDaysLeft > 0) return $"Casier judiciaire : encore {world.Law.RecordDaysLeft} jours de jeu.";
                if (!Wave.IsOpen) return "Il te faut un compte La Vague.";
                if (Wave.IsBlocked) return "Ton compte La Vague est bloqué.";
                int cost = Company.CreationCost(draftKind, draftSociety);
                return Wave.CanPay(cost) ? "" : $"Il te faut {Ui.Money(cost)} sur La Vague. Tu as {Ui.Money(Wave.Total)}.";
            }
        }

        void ShowDraft()
        {
            if (!HasDraft()) return;
            Head("Ton enseigne", 0f, 70f);
            StepMark(3);
            StartSheet("ouverture", TitleHeight, Ui.Touch + 14f);
            float tall = Column * 0.5f, wide = (tall - 8f) / PhotoShape;
            Image card = Ui.Box(sheet, new Rect(Pad, at, Column, tall), Ui.Card);
            CompanyPhoto(card.transform, new Rect((Column - wide) / 2f, 4f, wide, tall - 8f), draftKind, 1, DraftPaint, DraftLogo, DraftId, DraftName);
            at += tall + 10f;
            if (client.MayWrite)
            {
                NameField(sheet, new Rect(Pad, at, Column, Ui.Touch), "Le nom de ton business", Company.MaxName, draftName, typed =>
                {
                    draftName = typed;
                    ShowReady();
                });
                at += Ui.Touch + 10f;
            }
            else
            {
                SetPhrases.Explain();
                void Words(IReadOnlyList<string> words, string chosen, string hint, Action<string> pick)
                {
                    SetPhrases.Stepper(sheet, new Rect(Pad, at, Column, Ui.Touch), words, chosen, hint, word =>
                    {
                        pick(word);
                        ShowReady();
                    });
                    at += Ui.Touch + 10f;
                }
                Words(Company.FirstWords, draftFirst, "Premier mot", word => draftFirst = word);
                Words(Company.SecondWords, draftSecond, "Deuxième mot", word => draftSecond = word);
            }
            SheetTitle("Ton logo");
            AddSwatches(Company.LogoIcons, draftIcon, _ => CompanyLogo.Colors[draftColor], i => CompanyLogo.Icons[i], i => draftIcon = i);
            float half = (Column - 10f) / 2f;
            void Way(float x, bool society, string label) => Ui.Tab(sheet, new Rect(x, at, half, Ui.Touch), label, draftSociety == society, () =>
            {
                draftSociety = society;
                Draw();
            });
            Way(Pad, false, "Seul");
            Way(Pad + half + 10f, true, "En société");
            at += Ui.Touch + 6f;
            SheetNote(draftSociety ? $"Tu pourras vendre des parts à {Company.MaxPartners} associés." : "Tu décides de tout et tu gardes tout.");
            SheetLink("Bâtiment", $"{Premises.Styles[draftStyle]}, {Premises.WallNames[draftWall].ToLowerInvariant()}", () => Go(ShowLook));
            SheetLink("Terrain", draftPlot < 0 ? $"{DraftPlace.Name}, le premier libre" : $"{DraftPlace.Name}, n° {draftPlot + 1}", () => Go(ShowLand));
            SheetLine("Mise de départ", Ui.Money(draftKind.Stake));
            SheetLine("Déclaration", Ui.Money(draftSociety ? Company.SocietyFee : Company.SoloFee));
            string problem = DraftProblem;
            if (problem.Length > 0) SheetNote(problem, AmberText);
            EndSheet();
            var foot = new Rect(Pad, FootY, Column, Ui.Touch);
            bool canPay = problem.Length == 0 && !IsCompanyBusy;
            openDraft = Ui.Button(page, foot, $"Ouvrir, {Ui.Money(Company.CreationCost(draftKind, draftSociety))}", canPay ? Ui.Accent : Ui.Disabled, canPay ? AskDraft : (Action)null, Ui.Body).gameObject;
            draftHint = Ui.Label(page, foot, client.MayWrite ? $"Écris un nom, {Company.MinName} lettres au moins" : "Choisis les deux mots", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter).gameObject;
            ShowReady();
        }

        /// <summary>Le bouton attend un nom. On tape sans refaire la page : le clavier se fermerait.</summary>
        void ShowReady()
        {
            if (openDraft == null) return;
            openDraft.SetActive(IsDraftNamed);
            draftHint.SetActive(!IsDraftNamed);
        }

        void AskDraft()
        {
            string name = client.MayWrite ? DraftName : $"{Array.IndexOf(Company.FirstWords, draftFirst)}|{Array.IndexOf(Company.SecondWords, draftSecond)}";
            string text = $"{draftKind.Id}|{DraftLogo}|{DraftPaint}|{DraftPlace.Id}|{draftPlot}|{name}";
            int society = draftSociety ? 1 : 0;
            Go(() => Confirm($"Ouvrir « {DraftName} » ?", $"{draftKind.Name}, {DraftPlace.Name}", Company.CreationCost(draftKind, draftSociety), "Payé avec La Vague. Le genre, le nom et le logo ne changeront plus.", "Ouvrir",
                () => DoCompany(ActionKind.FoundCompany, text, society), ShowBusinesses));
        }

        // ---------------------------------------------------------------- Grandir

        void ShowGrowth()
        {
            if (!HasCompany)
            {
                Back();
                return;
            }
            CompanyStage stage = Firm.Stage, next = Firm.Next;
            Head("Objectifs");
            StartSheet("objectifs");
            SheetNote($"Niveau {Firm.Level} sur {Firm.Kind.Stages.Length} : {stage.Name}.", Ui.GoldEdge);
            if (next == null) SheetNote("Tu es tout en haut. Plus rien à construire, tout à gagner.", Ui.Gain);
            else
            {
                foreach (CompanyGoal goal in stage.Goals) AddGoal(goal);
                SheetTitle($"Ensuite : {next.Name}");
                AddStageRow(Firm.Kind, Firm.Level + 1, Firm.Paint, Firm.Logo, Firm.Id, 0);
                SheetLine("Par jour", $"{Ui.Money(stage.DayLimit)} → {Ui.Money(next.DayLimit)}", Ui.Gain);
                SheetLine("Équipe", $"{stage.Seats} → {next.Seats}");
                bool isBoss = MyRole == CompanyRole.Boss, isReady = Firm.GoalsLeft == 0, canPay = Firm.Till >= next.Works;
                if (!isReady) SheetNote($"Encore {Firm.GoalsLeft} objectif{(Firm.GoalsLeft > 1 ? "s" : "")} avant les travaux.");
                else if (!canPay) SheetNote($"Il manque {Ui.Money(next.Works - Firm.Till)} dans la caisse.", AmberText);
                int level = Firm.Level + 1;
                if (isBoss) SheetButton($"Lancer les travaux, {Ui.Money(next.Works)}", Ui.Accent, isReady && canPay ? () => Go(() => Confirm($"Passer au niveau {level} ?", next.Name, next.Works, "Payé par la caisse de l'entreprise. Les objectifs repartent de zéro pour le niveau suivant.", "Lancer les travaux",
                    () => DoCompany(ActionKind.UpgradeCompany, "", level), ShowCompany)) : (Action)null);
                else SheetNote("Le patron lancera les travaux.");
            }
            if (MyRole == CompanyRole.Boss) SheetLink("Refaire la façade", $"{Premises.Styles[Premises.StyleOf(Firm.Paint)]}, {Ui.Money(Firm.RepaintCost)}", () =>
            {
                draftStyle = Premises.StyleOf(Firm.Paint);
                draftWall = Premises.WallOf(Firm.Paint);
                draftColor = Firm.Logo % Company.LogoColors;
                draftIcon = Firm.Logo / Company.LogoColors;
                draftName = Firm.Name;
                lookLevel = 0;
                Go(ShowRepaint);
            });
            SheetTitle("Tous les niveaux");
            for (int i = 1; i <= Firm.Kind.Stages.Length; i++) AddStageRow(Firm.Kind, i, Firm.Paint, Firm.Logo, Firm.Id, Firm.Level);
            EndSheet();
        }

        void AddGoal(CompanyGoal goal)
        {
            bool isDone = Firm.IsReached(goal);
            int reached = Firm.Reached(goal);
            string title = goal.Kind == GoalKind.Clients ? "Clients servis" : goal.Kind == GoalKind.Sales ? "Recette" : goal.Kind == GoalKind.Team ? "Joueurs et PNJ" : "Salaires à jour";
            string value = goal.Kind == GoalKind.Wages ? isDone ? "oui" : "non" : goal.Kind == GoalKind.Sales ? $"{Ui.Money(Mathf.Min(reached, goal.Target))} sur {Ui.Money(goal.Target)}" : $"{Mathf.Min(reached, goal.Target)} sur {goal.Target}";
            Image card = Ui.Box(sheet, new Rect(Pad, at, Column, 92f), Ui.Card);
            Ui.Icon(Ui.Box(card.transform, new Rect(14f, 16f, 60f, 60f), isDone ? Ui.Accent : Ui.Disabled, "_rond").transform, new Rect(14f, 14f, 32f, 32f), isDone ? "ok" : goal.Kind == GoalKind.Clients ? "social" : goal.Kind == GoalKind.Sales ? "argent" : goal.Kind == GoalKind.Team ? "groupe" : "papier", Color.white);
            Ui.Label(card.transform, new Rect(88f, 4f, Column - 100f, 38f), title, Ui.Small);
            if (goal.Kind == GoalKind.Clients) PaperCard.Shrink(Ui.Label(card.transform, new Rect(Column - 240f, 36f, 228f, 32f), "toi et tes joueurs", 22, Ui.Muted, TextAnchor.MiddleRight));
            PaperCard.Shrink(Ui.Label(card.transform, new Rect(88f, 36f, Column - 100f, 32f), value, Ui.Small, isDone ? Ui.Gain : Ui.Muted));
            Ui.Bar(card.transform, new Rect(88f, 72f, Column - 104f, 10f), goal.Kind == GoalKind.Wages ? isDone ? 1f : 0f : Mathf.Clamp01(reached / (float)Mathf.Max(1, goal.Target)), Ui.Accent);
            at += 100f;
        }

        void ShowRepaint()
        {
            if (!HasCompany || MyRole != CompanyRole.Boss)
            {
                Back();
                return;
            }
            Head("Refaire la façade");
            byte paint = DraftPaint;
            bool canPay = Firm.Till >= Firm.RepaintCost;
            AddLookPage(Firm.Kind, Firm.Level, Firm.Id, canPay ? $"Payer {Ui.Money(Firm.RepaintCost)}" : "La caisse ne suffit pas", canPay && paint != Firm.Paint && !IsCompanyBusy ? () =>
            {
                DoCompany(ActionKind.RepaintCompany, "", paint);
                BackTo(ShowGrowth);
            } : (Action)null);
        }

        // ---------------------------------------------------------------- Les PNJ

        void ShowHelpers()
        {
            if (!HasCompany)
            {
                Back();
                return;
            }
            CompanyStage stage = Firm.Stage;
            int sales = Helpers.SalesOfOne(Firm.Kind, stage), pay = Helpers.PayOf(sales), cost = Helpers.HireCost(Firm.Kind, stage);
            bool isHead = MyRole >= CompanyRole.Manager, hasRoom = !Firm.IsFull;
            Head("PNJ", 0f, 110f);
            Ui.Label(page, new Rect(Inside - 124f, 0f, 110f, TitleHeight - 6f), $"Équipe {Firm.Crew} sur {stage.Seats}", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            StartSheet("pnj", TitleHeight, isHead ? Ui.Touch + 14f : 0f);
            SheetNote("Autant que tu veux, dans les places de ton équipe. Ils vendent même quand tu n'es pas là, tant qu'il y a des marchandises. Un vrai joueur rapporte bien plus.");
            SheetLine("Chacun vend, par jour", Ui.Money(sales));
            SheetLine("Sa paie, prise dessus", Ui.Money(pay));
            SheetLine("Reste en caisse", Ui.Money(sales - pay), Ui.Gain);
            if (Firm.HelperCount > 0 && Firm.Stock < sales * Firm.HelperCount) SheetNote("Plus assez de marchandises pour leur journée.", AmberText);
            for (int i = 0; i < Firm.HelperCount; i++)
            {
                string name = Helpers.NameOf(Firm.Id, i);
                Image card = Ui.Box(sheet, new Rect(Pad, at, Column, 76f), Ui.Card);
                AddInitial(card.transform, new Rect(12f, 10f, 56f, 56f), name.Substring(0, 1), new Color(0.39f, 0.455f, 0.545f));
                Ui.Label(card.transform, new Rect(82f, 0f, Column - 96f, 76f), name, Ui.Body);
                at += 84f;
            }
            if (isHead && Firm.HelperCount > 0)
            {
                string last = Helpers.NameOf(Firm.Id, Firm.HelperCount - 1);
                SheetButton($"Laisser partir {last}", Ui.Card, () => Go(() => Confirm($"Laisser partir {last} ?", Firm.Name, null, "Sa formation n'est pas rendue.", "Laisser partir", () => DoCompany(ActionKind.SetHelpers, "", -1), ShowHelpers, true)));
            }
            EndSheet();
            if (!isHead) return;
            bool canPay = Firm.Till >= cost;
            string label = !hasRoom ? "Équipe complète à ce niveau" : canPay ? $"Embaucher, {Ui.Money(cost)}" : $"Il faut {Ui.Money(cost)} en caisse";
            bool isOn = hasRoom && canPay && !IsCompanyBusy;
            Ui.Button(page, new Rect(Pad, FootY, Column, Ui.Touch), label, isOn ? Ui.Accent : Ui.Disabled, isOn ? () => DoCompany(ActionKind.SetHelpers, "", 1) : (Action)null, Ui.Body);
        }

        // ---------------------------------------------------------------- Les commerces à reprendre

        void ShowTrades()
        {
            Head("Reprendre");
            bool canQuit = world.Job != null && Trades.Owned.Count > 0;
            if (!Trades.IsOpen)
            {
                StartSheet("reprendre");
                SheetNote($"Ces commerces tournent déjà, avec leur équipe. Leurs propriétaires ne vendent qu'à quelqu'un de solide : il faut {Ui.Money(Businesses.OpenBalance)} sur ton compte La Vague.");
                SheetLine("Tu as", Ui.Money(Wave.Total));
                foreach (BusinessKind kind in BusinessKind.All) SheetLine(kind.Trade, Millions(kind.Price));
                EndSheet();
                return;
            }
            RectTransform list = List(4f, (BusinessKind.All.Count - Trades.Owned.Count + (canQuit ? 1 : 0)) * Row);
            int row = 0;
            if (canQuit) AddRow(list, row++ * Row, "travail", Ui.Disabled, "Quitter mon travail", world.Job.Name, () => Go(ShowQuit));
            foreach (BusinessKind kind in BusinessKind.All)
                if (Trades.Find(kind.Id) == null) AddRow(list, row++ * Row, kind.Icon, BusinessColor, kind.Name, $"{kind.Trade}, {Millions(kind.Price)}", () => Show(kind, ShowTrade));
        }
    }
}
