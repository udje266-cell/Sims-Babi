using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UriGo, sur le téléphone du jeu : commander une voiture, la suivre, noter, ou conduire pour gagner sa vie.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color RideColor = new Color(0.2f, 0.21f, 0.26f);
        const float MapHeight = 236f, DotSize = 26f;

        /// <summary>L'application ouverte : UriGo ou UriDeliver.</summary>
        Service app;
        bool isDriverTab, ridesWithWave, wantsComfort;
        Commune rideTo;
        int stars = 5, tip;

        /// <summary>Repères du plan, déplacés à chaque image ; null quand il n'est pas affiché.</summary>
        RectTransform myDot, carDot;
        Text rideWait;
        StreetPlan plan;

        float Bottom => Height - 2f * Edge - StatusHeight - Ui.Touch - 14f;

        /// <summary>Ouvre la course ou la commande en cours depuis la rue, sans passer par l'accueil.</summary>
        public void OpenRides()
        {
            if (Phone.Handset == null) return;
            Open(ShowHome);
            if (Phone.HasSim && Phone.IsSmart) Go(client.Trip != null && client.Trip.IsDelivery ? ShowMeals : (Action)ShowRides);
        }

        /// <summary>La course ou la livraison en cours dans l'application ouverte.</summary>
        RemoteTrip Ride => client.Trip != null && client.Trip.Service == app ? client.Trip : null;

        void ShowRides()
        {
            app = Service.UriGo;
            Head("UriGo", RideColor);
            float y = ShowTripTabs("Conduire");
            if (isDriverTab) ShowDriving(y);
            else if (Ride != null) ShowMyTrip(y);
            else ShowDestinations(y);
        }

        /// <summary>Client à gauche, travailleur à droite. Renvoie le haut de la page.</summary>
        float ShowTripTabs(string work)
        {
            if (Ride != null) isDriverTab = Ride.IsDriver;
            float half = (Column - 10f) / 2f;
            void Side(int column, string label, bool isDriver) => Ui.Tab(page, new Rect(Pad + column * (half + 10f), TitleHeight, half, Ui.Touch), label, isDriverTab == isDriver, () =>
            {
                isDriverTab = isDriver;
                Draw();
            });
            Side(0, "Commander", false);
            Side(1, work, true);
            return TitleHeight + 102f;
        }

        void ShowMyTrip(float y)
        {
            if (Ride.Phase == TripPhase.Rating) ShowRating(Ride, y);
            else ShowRide(Ride, y);
        }

        // ---------------------------------------------------------------- Commander

        void ShowDestinations(float y)
        {
            if (!client.IsInStreet)
            {
                Ui.Label(page, new Rect(30f, y + 70f, Inside - 60f, 140f), "Ton chauffeur vient te prendre dans la rue. Sors d'abord.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                Ui.Button(page, new Rect(Pad, y + 230f, Column, Ui.Touch), "Sortir", Ui.Accent, () =>
                {
                    client.Do(ActionKind.GoOut);
                    Close();
                }, Ui.Body, "sortie");
                return;
            }
            float hour = world.Clock.HourOfDay;
            string reason = Fares.Reason(hour);
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 40f), reason.Length > 0 ? reason : "Où vas-tu ?", Ui.Small, reason.Length > 0 ? Ui.GoldEdge : Ui.Muted);
            y += 44f;
            var places = new List<Commune>();
            foreach (Commune commune in world.City.Communes)
                if (commune.Id != Area.ParentId(client.StreetCommuneId)) places.Add(commune);
            int Steps(Commune commune) => Roads.Between(client.StreetCommuneId, commune.Id).Count;
            // Chez soi d'abord, puis du plus près au plus loin.
            places.Sort((a, b) => a == world.Commune ? -1 : b == world.Commune ? 1 : Steps(a) != Steps(b) ? Steps(a).CompareTo(Steps(b)) : string.CompareOrdinal(a.Name, b.Name));
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, Height - 2f * Edge - StatusHeight - y - 8f), new Vector2(Inside, places.Count * Row));
            for (int i = 0; i < places.Count; i++)
            {
                Commune commune = places[i];
                bool isHome = world.HasHome && commune == world.Commune;
                int steps = Steps(commune), price = Fares.UriGo(steps, hour, false, Roads.Toll(client.StreetCommuneId, commune.Id));
                AddRow(list, i * Row, isHome ? "maison" : "carte", RideColor, isHome ? "Chez moi" : commune.Name, isHome ? commune.Name : steps == 1 ? "Commune voisine" : $"À {steps} communes", () =>
                {
                    rideTo = commune;
                    ridesWithWave = world.CanPay(price, true);
                    Go(ShowRideOrder);
                }, Ui.Money(price), Ui.GoldEdge);
            }
        }

        void ShowRideOrder()
        {
            // La course vient d'être acceptée par le serveur : place au suivi.
            if (Ride != null || rideTo == null || !client.IsInStreet)
            {
                Back();
                return;
            }
            Head(world.HasHome && rideTo == world.Commune ? "Chez moi" : rideTo.Name, RideColor);
            int steps = Roads.Between(client.StreetCommuneId, rideTo.Id).Count;
            int toll = Roads.Toll(client.StreetCommuneId, rideTo.Id);
            float hour = world.Clock.HourOfDay, half = (Column - 10f) / 2f, y = TitleHeight + 4f;
            void Choice(int column, float top, string label, int price, bool isComfort)
            {
                bool isChosen = wantsComfort == isComfort;
                Image box = Ui.Box(page, new Rect(Pad + column * (half + 10f), top, half, 150f), isChosen ? Ui.Selected : Ui.Card);
                Ui.MakeClickable(box, () =>
                {
                    wantsComfort = isComfort;
                    Draw();
                });
                Color ink = isChosen ? Ui.Ink : Color.white;
                Ui.Icon(box.transform, new Rect(half / 2f - 24f, 12f, 48f, 48f), isComfort ? "etoile" : "voiture", ink);
                Ui.Label(box.transform, new Rect(0f, 62f, half, 40f), label, Ui.Small, ink, TextAnchor.MiddleCenter);
                Ui.Label(box.transform, new Rect(0f, 100f, half, 42f), Ui.Money(price), Ui.Body, ink, TextAnchor.MiddleCenter);
            }
            Choice(0, y, "Simple", Fares.UriGo(steps, hour, false, toll), false);
            Choice(1, y, "Confort", Fares.UriGo(steps, hour, true, toll), true);
            y += 162f;
            int total = Fares.UriGo(steps, hour, wantsComfort, toll);
            Ui.Tab(page, new Rect(Pad, y, half, Ui.Touch), "La Vague", ridesWithWave, () => { ridesWithWave = true; Draw(); });
            Ui.Tab(page, new Rect(Pad + half + 10f, y, half, Ui.Touch), "Liquide", !ridesWithWave, () => { ridesWithWave = false; Draw(); });
            y += Ui.Touch + 14f;
            PriceLine(ref y, "Départ", world.City.FindPlace(client.StreetCommuneId).Name);
            PriceLine(ref y, "Arrivée", rideTo.Name);
            string reason = Fares.Reason(hour);
            if (reason.Length > 0) PriceLine(ref y, "Compris dans le prix", reason, Ui.GoldEdge);
            PriceLine(ref y, "J'ai", Ui.Money(ridesWithWave ? Wave.Balance : world.Money));
            Ui.Label(page, new Rect(Pad + 6f, y + 6f, Column - 12f, 80f), "Tu paies à l'arrivée. Tes amis peuvent monter avec toi.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            bool canPay = world.CanPay(total, ridesWithWave);
            Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), canPay ? $"Commander, {Ui.Money(total)}" : ridesWithWave ? "Solde insuffisant" : "Pas assez de liquide", canPay ? Ui.Accent : Ui.Disabled, () =>
            {
                if (canPay) client.Do(ActionKind.OrderRide, rideTo.Id, (ridesWithWave ? 1 : 0) | (wantsComfort ? 2 : 0));
            }, Ui.Body);
        }

        // ---------------------------------------------------------------- Suivre

        void ShowRide(RemoteTrip ride, float y)
        {
            DrawMap(ride, y);
            y += MapHeight + 12f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 46f), Headline(ride), Ui.Body);
            rideWait = Ui.Label(page, new Rect(Pad + 6f, y + 44f, Column - 12f, 40f), "", Ui.Small, Ui.Muted);
            y += 92f;
            if (ride.PartnerName.Length > 0)
            {
                Image card = Ui.Box(page, new Rect(Pad, y, Column, 104f), Ui.Card);
                Ui.Box(card.transform, new Rect(18f, 22f, 60f, 60f), CarMenu.PaintOf(CarModel.Find(ride.ModelId), ride.Color), "_rond");
                Ui.Icon(card.transform, new Rect(32f, 36f, 32f, 32f), ride.IsDelivery ? "moto" : "voiture", ride.Color == 0 || ride.Color == 1 || ride.Color == 5 ? Ui.Ink : Color.white);
                Ui.Label(card.transform, new Rect(94f, 10f, Column - 190f, 44f), ride.PartnerName, Ui.Body);
                Ui.Label(card.transform, new Rect(94f, 52f, Column - 110f, 40f), ride.IsDelivery ? "Livreur à moto" : CarModel.Find(ride.ModelId)?.Name ?? "", Ui.Small, Ui.Muted);
                Ui.Icon(card.transform, new Rect(Column - 104f, 18f, 30f, 30f), "etoile", Ui.GoldEdge);
                Ui.Label(card.transform, new Rect(Column - 68f, 10f, 60f, 44f), ride.Rating.ToString("0.0").Replace('.', ','), Ui.Small);
                y += 114f;
            }
            PriceLine(ref y, ride.IsDelivery ? ride.Kitchen : $"Vers {world.City.Find(ride.To).Name}", $"{Ui.Money(ride.Total)}, {(ride.WithWave ? "La Vague" : "liquide")}", Ui.GoldEdge);
            if (ride.IsDelivery && ride.Phase == TripPhase.Riding) Ui.Label(page, new Rect(Pad + 6f, Bottom, Column - 12f, Ui.Touch), MealText(ride.Meal), Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            else if (ride.Phase == TripPhase.Waiting) Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Monter", Ui.Accent, () => GetIn(ride), Ui.Body, "voiture");
            else if (ride.CanSkip) Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Passer le trajet", Ui.Accent, () => client.Do(ActionKind.SkipRide), Ui.Body, "rapide");
            else if (ride.Phase != TripPhase.Riding) Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Annuler, c'est gratuit", Ui.Card, () => client.Do(ActionKind.CancelRide), Ui.Body);
        }

        void GetIn(RemoteTrip ride)
        {
            client.Do(ActionKind.Board, ride.CarId, 0);
            Close();
        }

        string Headline(RemoteTrip ride) => TripHud.Headline(ride, world);

        /// <summary>La carte de la commune, moi et la voiture.</summary>
        void DrawMap(RemoteTrip ride, float y)
        {
            Image frameBox = Ui.Box(page, new Rect(Pad, y, Column, MapHeight), StreetPlan.Land);
            frameBox.gameObject.AddComponent<RectMask2D>();
            myDot = carDot = null;
            if (!client.IsInStreet && !ride.IsDelivery) return;
            plan = new StreetPlan(frameBox.transform, new Vector2(Column, MapHeight), StreetMap.Of(ride.IsDelivery ? ride.To : client.StreetCommuneId));
            if (ride.TargetCommuneId == plan.CommuneId) plan.Move(plan.AddDot(DotSize, Ui.GoldEdge, "drapeau"), ride.Target);
            carDot = plan.AddDot(ride.IsDelivery ? DotSize + 8f : DotSize, Ui.Accent, ride.IsDelivery ? "moto" : "voiture");
            // Bleu : le blanc se perdait sur les trottoirs clairs.
            myDot = plan.AddDot(DotSize, new Color(0.08f, 0.36f, 0.86f));
            TickRide();
        }

        /// <summary>À chaque image : les repères bougent, et le compte à rebours avance.</summary>
        void TickRide()
        {
            RemoteTrip ride = Ride;
            if (ride == null || isDriverTab || path[path.Count - 1] != ShowRides && path[path.Count - 1] != ShowMeals) return;
            if (rideWait != null) rideWait.text = TripHud.Detail(client);
            if (myDot == null) return;
            bool isInPlan = client.IsInStreet && plan.CommuneId == client.StreetCommuneId;
            bool isHere = client.Cars.TryGetValue(ride.CarId, out RemoteCar car) && isInPlan;
            bool isCarShown = isHere || ride.IsDelivery && ride.Phase != TripPhase.Searching;
            if (carDot.gameObject.activeSelf != isCarShown) carDot.gameObject.SetActive(isCarShown);
            if (isHere) plan.Move(carDot, car.At(client.Now).Place);
            else if (isCarShown) plan.Move(carDot, ride.Place);
            bool isWalking = isInPlan && client.Me != null && client.MyCar == null;
            if (myDot.gameObject.activeSelf != isWalking) myDot.gameObject.SetActive(isWalking);
            if (!isWalking) return;
            client.Me.Walk.At(client.Now, out MapPoint mine, out _);
            plan.Move(myDot, mine);
        }

        // ---------------------------------------------------------------- Noter

        void ShowRating(RemoteTrip ride, float y)
        {
            Ui.Label(page, new Rect(30f, y + 6f, Inside - 60f, 50f), ride.IsDelivery ? "Bon appétit !" : $"Te voilà à {world.City.Find(ride.To).Name} !", Ui.Body, null, TextAnchor.MiddleCenter);
            Ui.Label(page, new Rect(30f, y + 58f, Inside - 60f, 44f), $"Comment était {ride.PartnerName} ?", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            y += 116f;
            float step = Inside / 5f;
            for (int i = 1; i <= 5; i++)
            {
                int given = i;
                Ui.Icon(page, new Rect((i - 1) * step + step / 2f - 28f, y + 18f, 56f, 56f), "etoile", i <= stars ? Ui.GoldEdge : new Color(1f, 1f, 1f, 0.2f));
                Ui.MakeClickable(Ui.Box(page, new Rect((i - 1) * step, y, step, Ui.Touch), Color.clear), () =>
                {
                    stars = given;
                    Draw();
                });
            }
            y += 116f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 42f), "Pourboire", Ui.Small, Ui.Muted);
            y += 46f;
            float third = (Column - 20f) / 3f;
            for (int i = 0; i < Fares.Tips.Length; i++)
            {
                int given = Fares.Tips[i];
                Ui.Tab(page, new Rect(Pad + i * (third + 10f), y, third, Ui.Touch), given == 0 ? "Rien" : Ui.Money(given), tip == given, () =>
                {
                    tip = given;
                    Draw();
                });
            }
            y += Ui.Touch + 12f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 80f), $"Payé {(ride.WithWave ? "avec La Vague" : "en liquide")}, comme la {(ride.IsDelivery ? "commande" : "course")}.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Envoyer la note", Ui.Accent, () =>
            {
                client.Do(ActionKind.RateRide, "", stars + tip * 8);
                stars = 5;
                tip = 0;
            }, Ui.Body, "ok");
        }

        // ---------------------------------------------------------------- Conduire

        void ShowDriving(float y)
        {
            Garage garage = world.Garage;
            bool isMeals = app == Service.UriDeliver, hasRightOne = garage.Car != null && garage.Car.IsMoto == isMeals;
            string problem = !garage.HasLicence ? "Passe d'abord le permis : bouton Trajet, dans la rue."
                : hasRightOne ? null : isMeals ? "Il te faut une moto. Achète-la ou loue-la à la journée : bouton Trajet, dans la rue."
                : "Il te faut une voiture. Achète-la, prends un crédit ou loue-la à la journée : bouton Trajet, dans la rue.";
            float third = (Column - 20f) / 3f;
            void Fact(int column, string value, string label)
            {
                Image box = Ui.Box(page, new Rect(Pad + column * (third + 10f), y, third, 112f), Ui.Card);
                Ui.Label(box.transform, new Rect(0f, 12f, third, 50f), value, Ui.Heading, null, TextAnchor.MiddleCenter);
                Ui.Label(box.transform, new Rect(0f, 62f, third, 38f), label, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            }
            Fact(0, (isMeals ? garage.Deliveries : garage.Rides).ToString(), isMeals ? "livraisons" : "courses");
            Fact(1, garage.Rating.ToString("0.0").Replace('.', ','), "note");
            Fact(2, isMeals ? $"{100 - Fares.CommissionPercent} %" : garage.HasComfort ? "Oui" : "Non", isMeals ? "pour toi" : "Confort");
            y += 126f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 120f), isMeals ? "Prends la commande au maquis, puis arrête-toi à la porte du client. En retard, tu perds un quart de la course."
                : garage.HasComfort ? "Tu reçois aussi les courses Confort, payées 40 % de plus."
                : $"Confort s'ouvre après {Fares.ComfortRides} courses, avec une note de {Fares.ComfortRating.ToString("0.0").Replace('.', ',')} au moins. Il paie 40 % de plus.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            y += 126f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 80f), $"{(isMeals ? "UriDeliver" : "UriGo")} garde {Fares.CommissionPercent} %. L'essence et l'entretien sont pour toi.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            y += 92f;
            string state = problem ?? (!client.IsWorking ? "Tu es hors ligne." : client.IsDriving ? "En ligne. Une commande peut arriver à tout moment."
                : "En ligne. Monte sur ta moto pour recevoir des commandes.");
            if (!isMeals && problem == null && client.IsWorking) state = client.IsDriving ? "En ligne. Une course peut arriver à tout moment." : "En ligne. Monte au volant de ta voiture pour recevoir des courses.";
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 124f), state, Ui.Body, problem != null ? Ui.Warning : client.IsWorking ? Ui.Gain : Color.white, TextAnchor.UpperLeft);
            if (problem != null) return;
            Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), client.IsWorking ? "Se mettre hors ligne" : "Se mettre en ligne", client.IsWorking ? Ui.Card : Ui.Accent,
                () => client.Do(ActionKind.SetWorking, "", client.IsWorking ? 0 : 1), Ui.Body);
        }
    }
}
