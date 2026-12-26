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
        static readonly Color RoadColor = new Color(0.62f, 0.64f, 0.7f), WaterColor = new Color(0.24f, 0.45f, 0.62f), LandColor = new Color(0.27f, 0.29f, 0.33f);
        const float MapHeight = 236f, DotSize = 26f;

        bool isDriverTab, ridesWithWave, wantsComfort;
        Commune rideTo;
        int stars = 5, tip;

        /// <summary>Repères du plan, déplacés à chaque image ; null quand il n'est pas affiché.</summary>
        RectTransform myDot, carDot;
        Text rideWait;
        float mapScale;

        float Bottom => Height - 2f * Edge - StatusHeight - Ui.Touch - 14f;

        /// <summary>Ouvre UriGo depuis la rue, sans passer par l'accueil.</summary>
        public void OpenRides()
        {
            if (Phone.Handset == null) return;
            Open(ShowHome);
            if (Phone.HasSim && Phone.IsSmart) Go(ShowRides);
        }

        /// <summary>Course commandée avec l'application ; le gbaka et le taxi n'en font pas partie.</summary>
        RemoteTrip Ride => client.Trip != null && !Fares.IsStreet(client.Trip.Service) ? client.Trip : null;

        void ShowRides()
        {
            Head("UriGo", RideColor);
            RemoteTrip ride = Ride;
            if (ride != null) isDriverTab = ride.IsDriver;
            float half = (Column - 10f) / 2f;
            void Side(int column, string label, bool isDriver) => Ui.Tab(page, new Rect(Pad + column * (half + 10f), TitleHeight, half, Ui.Touch), label, isDriverTab == isDriver, () =>
            {
                isDriverTab = isDriver;
                Draw();
            });
            Side(0, "Commander", false);
            Side(1, "Conduire", true);
            float y = TitleHeight + 102f;
            if (isDriverTab) ShowDriving(y);
            else if (ride != null && ride.Phase == TripPhase.Rating) ShowRating(ride, y);
            else if (ride != null) ShowRide(ride, y);
            else ShowDestinations(y);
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
                if (commune.Id != client.StreetCommuneId) places.Add(commune);
            int Steps(Commune commune) => Roads.Between(client.StreetCommuneId, commune.Id).Count;
            // Chez soi d'abord, puis du plus près au plus loin.
            places.Sort((a, b) => a == world.Commune ? -1 : b == world.Commune ? 1 : Steps(a) != Steps(b) ? Steps(a).CompareTo(Steps(b)) : string.CompareOrdinal(a.Name, b.Name));
            RectTransform list = Ui.Scroll(page, new Rect(0f, y, Inside, Height - 2f * Edge - StatusHeight - y - 8f), new Vector2(Inside, places.Count * Row));
            for (int i = 0; i < places.Count; i++)
            {
                Commune commune = places[i];
                bool isHome = world.HasHome && commune == world.Commune;
                int steps = Steps(commune);
                AddRow(list, i * Row, isHome ? "maison" : "carte", RideColor, isHome ? "Chez moi" : commune.Name, isHome ? commune.Name : steps == 1 ? "Commune voisine" : $"À {steps} communes", () =>
                {
                    rideTo = commune;
                    ridesWithWave = world.CanPay(Fares.UriGo(steps, hour, false), true);
                    Go(ShowRideOrder);
                }, Ui.Money(Fares.UriGo(steps, hour, false)), Ui.GoldEdge);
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
            Choice(0, y, "Simple", Fares.UriGo(steps, hour, false), false);
            Choice(1, y, "Confort", Fares.UriGo(steps, hour, true), true);
            y += 162f;
            int total = Fares.UriGo(steps, hour, wantsComfort);
            Ui.Tab(page, new Rect(Pad, y, half, Ui.Touch), "La Vague", ridesWithWave, () => { ridesWithWave = true; Draw(); });
            Ui.Tab(page, new Rect(Pad + half + 10f, y, half, Ui.Touch), "Liquide", !ridesWithWave, () => { ridesWithWave = false; Draw(); });
            y += Ui.Touch + 14f;
            PriceLine(ref y, "Départ", world.City.Find(client.StreetCommuneId).Name);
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
            if (ride.CarId.Length > 0)
            {
                Image card = Ui.Box(page, new Rect(Pad, y, Column, 104f), Ui.Card);
                Ui.Box(card.transform, new Rect(18f, 22f, 60f, 60f), CarMenu.Paints[ride.Color % CarMenu.Paints.Length], "_rond");
                Ui.Icon(card.transform, new Rect(32f, 36f, 32f, 32f), "voiture", ride.Color == 0 || ride.Color == 1 || ride.Color == 5 ? Ui.Ink : Color.white);
                Ui.Label(card.transform, new Rect(94f, 10f, Column - 190f, 44f), ride.PartnerName, Ui.Body);
                Ui.Label(card.transform, new Rect(94f, 52f, Column - 110f, 40f), CarModel.Find(ride.ModelId)?.Name ?? "", Ui.Small, Ui.Muted);
                Ui.Icon(card.transform, new Rect(Column - 104f, 18f, 30f, 30f), "etoile", Ui.GoldEdge);
                Ui.Label(card.transform, new Rect(Column - 68f, 10f, 60f, 44f), ride.Rating.ToString("0.0").Replace('.', ','), Ui.Small);
                y += 114f;
            }
            PriceLine(ref y, $"Vers {world.City.Find(ride.To).Name}", $"{Ui.Money(ride.Price)}, {(ride.WithWave ? "La Vague" : "liquide")}", Ui.GoldEdge);
            if (ride.Phase == TripPhase.Waiting) Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Monter", Ui.Accent, () => GetIn(ride), Ui.Body, "voiture");
            else if (ride.CanSkip) Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Passer le trajet", Ui.Accent, () => client.Do(ActionKind.SkipRide), Ui.Body, "rapide");
            else if (ride.Phase != TripPhase.Riding) Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), "Annuler, c'est gratuit", Ui.Card, () => client.Do(ActionKind.CancelRide), Ui.Body);
        }

        void GetIn(RemoteTrip ride)
        {
            client.Do(ActionKind.Board, ride.CarId, 0);
            Close();
        }

        string Headline(RemoteTrip ride) => TripHud.Headline(ride, world);

        /// <summary>Le plan de la rue : les routes, l'eau, moi et la voiture.</summary>
        void DrawMap(RemoteTrip ride, float y)
        {
            Image frameBox = Ui.Box(page, new Rect(Pad, y, Column, MapHeight), LandColor);
            frameBox.gameObject.AddComponent<RectMask2D>();
            myDot = carDot = null;
            if (!client.IsInStreet) return;
            StreetMap street = StreetMap.Of(client.StreetCommuneId);
            mapScale = Mathf.Min((Column - 24f) / street.Width, (MapHeight - 24f) / street.Depth);
            float left = (Column - street.Width * mapScale) / 2f, top = (MapHeight - street.Depth * mapScale) / 2f;
            RectTransform plan = Ui.Place(Ui.Rect(frameBox.transform, "Plan"), new Rect(left, top, street.Width * mapScale, street.Depth * mapScale));
            foreach (StreetZone zone in street.Zones)
            {
                bool isRoad = zone.Ground == Ground.Tarmac;
                if (!isRoad && !StreetMap.IsWet(zone.Ground)) continue;
                float minX = Mathf.Max(0f, zone.MinX), minY = Mathf.Max(0f, zone.MinY), maxX = Mathf.Min(street.Width, zone.MaxX), maxY = Mathf.Min(street.Depth, zone.MaxY);
                if (maxX <= minX || maxY <= minY) continue;
                Image area = Ui.Box(plan, new Rect(minX * mapScale, (street.Depth - maxY) * mapScale, (maxX - minX) * mapScale, (maxY - minY) * mapScale), isRoad ? RoadColor : WaterColor);
                area.sprite = null;
            }
            RectTransform Dot(Color color, string icon)
            {
                Image dot = Ui.Box(plan, new Rect(0f, 0f, DotSize, DotSize), color, "_rond");
                if (icon != null) Ui.Icon(dot.transform, new Rect(4f, 4f, DotSize - 8f, DotSize - 8f), icon, Ui.Ink);
                return dot.rectTransform;
            }
            if (ride.TargetCommuneId == street.CommuneId) PlaceDot(Dot(Ui.GoldEdge, null), street, ride.Target);
            carDot = Dot(Ui.Accent, "voiture");
            myDot = Dot(Color.white, null);
            TickRide();
        }

        void PlaceDot(RectTransform dot, StreetMap street, MapPoint place) =>
            dot.anchoredPosition = new Vector2(place.X * mapScale - DotSize / 2f, -(street.Depth - place.Y) * mapScale + DotSize / 2f);

        /// <summary>À chaque image : les repères bougent, et le compte à rebours avance.</summary>
        void TickRide()
        {
            RemoteTrip ride = Ride;
            if (ride == null || path[path.Count - 1] != ShowRides || isDriverTab) return;
            if (rideWait != null) rideWait.text = TripHud.Detail(client);
            if (myDot == null || !client.IsInStreet) return;
            StreetMap street = StreetMap.Of(client.StreetCommuneId);
            bool isHere = client.Cars.TryGetValue(ride.CarId, out RemoteCar car);
            if (carDot.gameObject.activeSelf != isHere) carDot.gameObject.SetActive(isHere);
            if (isHere) PlaceDot(carDot, street, car.At(client.Now).Place);
            if (client.Me == null) return;
            bool isAboard = client.MyCar != null;
            if (myDot.gameObject.activeSelf == isAboard) myDot.gameObject.SetActive(!isAboard);
            client.Me.Walk.At(client.Now, out MapPoint mine, out _);
            PlaceDot(myDot, street, mine);
        }

        // ---------------------------------------------------------------- Noter

        void ShowRating(RemoteTrip ride, float y)
        {
            Ui.Label(page, new Rect(30f, y + 6f, Inside - 60f, 50f), $"Te voilà à {world.City.Find(ride.To).Name} !", Ui.Body, null, TextAnchor.MiddleCenter);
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
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 80f), $"Payé {(ride.WithWave ? "avec La Vague" : "en liquide")}, comme la course.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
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
            string problem = !garage.HasLicence ? "Passe d'abord le permis : bouton Trajet, dans la rue."
                : garage.Car == null ? "Il te faut une voiture. Achète-la, prends un crédit ou loue-la à la journée : bouton Trajet, dans la rue." : null;
            float third = (Column - 20f) / 3f;
            void Fact(int column, string value, string label)
            {
                Image box = Ui.Box(page, new Rect(Pad + column * (third + 10f), y, third, 112f), Ui.Card);
                Ui.Label(box.transform, new Rect(0f, 12f, third, 50f), value, Ui.Heading, null, TextAnchor.MiddleCenter);
                Ui.Label(box.transform, new Rect(0f, 62f, third, 38f), label, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            }
            Fact(0, garage.Rides.ToString(), "courses");
            Fact(1, garage.Rating.ToString("0.0").Replace('.', ','), "note");
            Fact(2, garage.HasComfort ? "Oui" : "Non", "Confort");
            y += 126f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 120f), garage.HasComfort ? "Tu reçois aussi les courses Confort, payées 40 % de plus."
                : $"Confort s'ouvre après {Fares.ComfortRides} courses, avec une note de {Fares.ComfortRating.ToString("0.0").Replace('.', ',')} au moins. Il paie 40 % de plus.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            y += 126f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 80f), $"UriGo garde {Fares.CommissionPercent} %. L'essence et l'entretien sont pour toi.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            y += 92f;
            string state = problem ?? (!client.IsWorking ? "Tu es hors ligne." : client.IsDriving ? "En ligne. Une course peut arriver à tout moment." : "En ligne. Monte au volant de ta voiture pour recevoir des courses.");
            Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, 124f), state, Ui.Body, problem != null ? Ui.Warning : client.IsWorking ? Ui.Gain : Color.white, TextAnchor.UpperLeft);
            if (problem != null) return;
            Ui.Button(page, new Rect(Pad, Bottom, Column, Ui.Touch), client.IsWorking ? "Se mettre hors ligne" : "Se mettre en ligne", client.IsWorking ? Ui.Card : Ui.Accent,
                () => client.Do(ActionKind.SetWorking, "", client.IsWorking ? 0 : 1), Ui.Body);
        }
    }
}
