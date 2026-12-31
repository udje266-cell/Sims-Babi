using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// La course en cours, en haut de la rue : qui vient, où aller, et le geste utile. Un repère montre l'endroit à rejoindre,
    /// même hors de l'écran. Un chauffeur y reçoit aussi les courses proposées.
    /// </summary>
    public sealed class TripHud
    {
        const float Width = 760f, Height = 112f, ButtonWidth = 180f, TopOffset = -96f;
        const float PinWidth = 176f, PinHeight = 60f, PinRise = 2.6f, EdgeX = 120f, TopEdge = 230f, BottomEdge = 260f;

        readonly OnlineClient client;
        readonly Action openRides;
        readonly RectTransform panel, pin;
        readonly Text title, detail, pinText;
        readonly Image icon, main, other;
        readonly Text mainText, otherText;
        Action onMain, onOther;

        /// <summary>Ligne proposée au volant d'un gbaka ou d'un woro-woro : rang parmi les communes voisines.</summary>
        int choice;

        public TripHud(RectTransform parent, OnlineClient client, Action openRides)
        {
            this.client = client;
            this.openRides = openRides;
            pin = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PinWidth, PinHeight), "Repère");
            pin.pivot = Vector2.one * 0.5f;
            pin.GetComponent<Graphic>().raycastTarget = false;
            Ui.Icon(pin, new Rect(16f, 11f, 38f, 38f), "carte", Ui.GoldEdge);
            pinText = Ui.Label(pin, new Rect(64f, 0f, PinWidth - 76f, PinHeight), "", Ui.Small);
            float width = Mathf.Min(Width, Ui.Width - 2f * Ui.Margin);
            panel = Ui.Anchored(parent, new Vector2(0.5f, 1f), new Vector2(0f, TopOffset), new Vector2(width, Height), Ui.Panel, "Course");
            icon = Ui.Icon(panel, new Rect(24f, 32f, 48f, 48f), "voiture", Ui.GoldEdge);
            title = Ui.Label(panel, new Rect(90f, 12f, width - 100f, 46f), "", Ui.Body);
            detail = Ui.Label(panel, new Rect(90f, 56f, width - 100f, 42f), "", Ui.Small, Ui.Muted);
            main = Ui.Button(panel, new Rect(width - ButtonWidth - 10f, 10f, ButtonWidth, Ui.Touch), " ", Ui.Accent, () => onMain?.Invoke(), Ui.Small);
            other = Ui.Button(panel, new Rect(width - 2f * ButtonWidth - 20f, 10f, ButtonWidth, Ui.Touch), " ", Ui.Card, () => onOther?.Invoke(), Ui.Small);
            mainText = main.GetComponentInChildren<Text>();
            otherText = other.GetComponentInChildren<Text>();
            panel.gameObject.SetActive(false);
            pin.gameObject.SetActive(false);
        }

        public static string Headline(RemoteTrip trip, World world)
        {
            // Un woro-woro va vers un lieu de sa commune : c'est déjà un nom.
            string to = world.City.Find(trip.To)?.Name ?? trip.To;
            if (trip.IsLine)
                return trip.Phase == TripPhase.Waiting ? $"{trip.Waiting} personne{(trip.Waiting > 1 ? "s montent" : " monte")}" : trip.Phase == TripPhase.Coming ? trip.Service == Service.WoroWoro ? $"Ligne : {to}" : $"Ligne vers {to}" : trip.Service == Service.WoroWoro ? $"Terminus : {to}" : $"Dépose-les à {to}";
            if (trip.IsDelivery && trip.Phase != TripPhase.Queue)
                switch (trip.Phase)
                {
                    case TripPhase.Searching: return "On cherche un livreur";
                    case TripPhase.Coming: return trip.IsDriver ? "Va chercher la commande" : $"{trip.Kitchen} prépare";
                    case TripPhase.Riding: return trip.IsDriver ? $"Livre {trip.PartnerName}" : $"{trip.PartnerName} t'apporte ton plat";
                    default: return "Bon appétit !";
                }
            switch (trip.Phase)
            {
                case TripPhase.Queue: return $"{Fares.Name(trip.Service)} pour {to}";
                case TripPhase.Searching: return "On cherche un chauffeur";
                case TripPhase.Coming: return trip.IsDriver ? $"Va chercher {trip.PartnerName}" : $"{trip.PartnerName} arrive";
                case TripPhase.Waiting: return trip.IsDriver ? $"{trip.PartnerName} monte" : $"{trip.PartnerName} t'attend";
                case TripPhase.Riding: return trip.IsDriver ? $"Dépose {trip.PartnerName} à {to}" : $"En route vers {to}";
                default: return $"Te voilà à {to}";
            }
        }

        public static string Detail(OnlineClient client)
        {
            RemoteTrip trip = client.Trip;
            if (trip.IsLine)
            {
                string aboard = $"{trip.Aboard} / {trip.Places} à bord";
                if (trip.Phase == TripPhase.Waiting) return $"{aboard}, ne bouge pas";
                if (trip.Phase == TripPhase.Coming) return $"{aboard}, arrêt à {Meters(client)} m";
                return trip.TargetCommuneId == client.StreetCommuneId ? $"{aboard}, +{Ui.Money(trip.Price)}" : $"{aboard}, route vers {NextTo(client)}";
            }
            int seconds = trip.Until > 0 ? Mathf.Max(0, Mathf.CeilToInt((trip.Until - client.Now) / 1000f)) : 0;
            switch (trip.Phase)
            {
                case TripPhase.Queue: return $"{Ui.Money(trip.Price)} en liquide, départ dans {seconds} s";
                case TripPhase.Searching: return trip.IsDelivery ? "Les livreurs proches répondent d'abord" : "Les chauffeurs proches répondent d'abord";
                case TripPhase.Waiting: return trip.IsDriver ? "Attends que ton client soit assis" : $"La voiture repart dans {seconds} s";
                case TripPhase.Rating: return $"Note {trip.PartnerName}, ou laisse un pourboire";
            }
            if (trip.IsDelivery && !trip.IsDriver)
                return trip.Phase == TripPhase.Coming ? "Le livreur attend ta commande" : client.Cars.ContainsKey(trip.CarId) ? $"À {Meters(client)} m, {Ui.Money(trip.Total)} à la livraison" : $"{Ui.Money(trip.Total)} à la livraison";
            if (trip.IsDriver)
            {
                string gain = trip.IsDelivery && trip.Phase == TripPhase.Riding ? seconds > 0 ? $"encore {seconds} s" : "en retard" : $"+{Ui.Money(trip.Gain)}";
                if (trip.IsDelivery && trip.Phase == TripPhase.Coming) return $"{trip.Kitchen}, {Meters(client)} m, {gain}";
                return trip.TargetCommuneId == client.StreetCommuneId ? $"{Meters(client)} m, {gain}" : $"Prends la route vers {NextTo(client)}, {gain}";
            }
            if (trip.Phase == TripPhase.Riding) return $"{Ui.Money(trip.Price)} à l'arrivée";
            string model = CarModel.Find(trip.ModelId)?.Name ?? "";
            return trip.CarCommuneId != client.StreetCommuneId && trip.CarCommuneId.Length > 0 ? $"Encore à {client.World.City.FindPlace(trip.CarCommuneId).Name}" : $"{model}, à {Meters(client)} m";
        }

        static string NextTo(OnlineClient client)
        {
            var way = Roads.Way(client.StreetCommuneId, client.Trip.TargetCommuneId);
            return way.Count > 0 ? client.World.City.FindPlace(way[0]).Name : "";
        }

        /// <summary>Distance qui compte : jusqu'au but pour le chauffeur, jusqu'à la voiture pour le client.</summary>
        static int Meters(OnlineClient client)
        {
            RemoteTrip trip = client.Trip;
            MapPoint from = trip.Target, to = trip.Target;
            if (client.Cars.TryGetValue(trip.CarId, out RemoteCar car)) from = car.At(client.Now).Place;
            if (!trip.IsDriver && client.Me != null) client.Me.Walk.At(client.Now, out to, out _);
            return Mathf.RoundToInt(StreetMap.Distance(from, to));
        }

        public void Tick(Camera view, float labelScale)
        {
            RemoteTrip trip = client.Trip;
            RemoteOffer offer = trip == null ? client.Offer : null;
            CarModel work = trip == null && client.IsDriving && client.MyCar.Model.IsWork ? client.MyCar.Model : null;
            bool isShown = trip != null || offer != null || work != null;
            if (panel.gameObject.activeSelf != isShown) panel.gameObject.SetActive(isShown);
            // Les noms de lieux sont longs, et il y a deux boutons à côté.
            title.fontSize = work != null && WoroWoro.StaysHome(work) ? Ui.Small : Ui.Body;
            if (offer != null) ShowOffer(offer);
            else if (trip != null) ShowTrip(trip);
            else if (work != null) ShowLines(work);
            ShowPin(view, labelScale);
        }

        /// <summary>Quelle ligne faire : les communes voisines l'une après l'autre, ou les lieux de la commune pour un woro-woro.</summary>
        void ShowLines(CarModel model)
        {
            var places = new List<string>();
            string here = client.StreetCommuneId;
            if (WoroWoro.StaysHome(model))
                foreach (StreetPlace place in WoroWoro.From(here, client.MyCar.At(client.Now).Place)) places.Add(place.Name);
            else
                foreach (RoadExit exit in Roads.Of(here).Exits)
                    if (!Area.IsArea(exit.To) && !places.Contains(exit.To)) places.Add(exit.To);
            icon.sprite = Ui.Sprite("voiture");
            string to = places[choice % places.Count];
            title.text = client.World.City.Find(to) is Commune commune ? $"Vers {commune.Name} ?" : to;
            detail.text = $"Ligne à {Ui.Money(Fares.Street(model.Line, 1))}";
            Set(main, mainText, "Partir", true, () => client.Do(ActionKind.StartLine, to), ref onMain);
            Set(other, otherText, places.Count > 1 ? "Autre ligne" : "", false, () => choice++, ref onOther);
        }

        void ShowOffer(RemoteOffer offer)
        {
            City city = client.World.City;
            int seconds = Mathf.Max(0, Mathf.CeilToInt((offer.Until - client.Now) / 1000f));
            bool isMeal = offer.Service == Service.UriDeliver;
            icon.sprite = Ui.Sprite(isMeal ? "moto" : "voiture");
            title.text = $"{(isMeal ? "Livraison" : "Course")}, +{Ui.Money(offer.Gain)}";
            detail.text = $"{(isMeal ? offer.Kitchen : $"Vers {city.Find(offer.To).Name}")}, {seconds} s";
            Set(main, mainText, "Accepter", true, () => client.Do(ActionKind.AcceptRide, "", offer.Id), ref onMain);
            Set(other, otherText, "Refuser", false, () => client.Do(ActionKind.RefuseRide, "", offer.Id), ref onOther);
        }

        void ShowTrip(RemoteTrip trip)
        {
            bool isRating = trip.Phase == TripPhase.Rating, isWaiting = trip.Phase == TripPhase.Waiting && !trip.IsDriver;
            icon.sprite = Ui.Sprite(isRating ? "etoile" : trip.IsDelivery ? "moto" : "voiture");
            title.text = Headline(trip, client.World);
            detail.text = Detail(client);
            void Cancel() => client.Do(ActionKind.CancelRide);
            if (isRating) Set(main, mainText, "Noter", true, openRides, ref onMain);
            else if (isWaiting) Set(main, mainText, "Monter", true, () => client.Do(ActionKind.Board, trip.CarId, 0), ref onMain);
            else if (trip.CanSkip) Set(main, mainText, "Passer", true, () => client.Do(ActionKind.SkipRide), ref onMain);
            else if (trip.IsDriver) Set(main, mainText, trip.IsLine ? "Finir" : "Abandonner", false, Cancel, ref onMain);
            else if (trip.Phase == TripPhase.Queue || trip.Phase == TripPhase.Searching || trip.Phase == TripPhase.Coming) Set(main, mainText, "Annuler", false, Cancel, ref onMain);
            else Set(main, mainText, "", false, null, ref onMain);
            Set(other, otherText, "", false, null, ref onOther);
        }

        static void Set(Image button, Text label, string text, bool isMain, Action onClick, ref Action slot)
        {
            slot = onClick;
            if (button.gameObject.activeSelf != text.Length > 0) button.gameObject.SetActive(text.Length > 0);
            if (label.text != text) label.text = text;
            button.color = Daylight.Surface(button.transform.parent, isMain ? Ui.Accent : Ui.Card);
            label.color = Daylight.Writing(button.transform, isMain ? Ui.Ink : Color.white);
        }

        /// <summary>Le repère suit l'endroit à rejoindre ; hors de l'écran, il se range au bord, du bon côté.</summary>
        void ShowPin(Camera view, float labelScale)
        {
            RemoteTrip trip = client.Trip;
            bool isShown = false;
            MapPoint goal = default;
            if (trip != null && trip.TargetCommuneId.Length > 0 && (trip.Phase == TripPhase.Coming || trip.Phase == TripPhase.Riding || trip.Phase == TripPhase.Waiting))
            {
                isShown = trip.IsDriver || trip.Phase == TripPhase.Waiting || trip.IsDelivery && trip.Phase == TripPhase.Riding;
                goal = trip.Target;
                if (!trip.IsDriver)
                {
                    isShown &= client.Cars.TryGetValue(trip.CarId, out RemoteCar car);
                    if (isShown) goal = client.Cars[trip.CarId].At(client.Now).Place;
                }
                else if (trip.TargetCommuneId != client.StreetCommuneId) isShown = TryFindRoad(trip, out goal);
            }
            if (pin.gameObject.activeSelf != isShown) pin.gameObject.SetActive(isShown);
            if (!isShown) return;
            Vector3 screen = view.WorldToScreenPoint(new Vector3(goal.X, PinRise, goal.Y));
            float x = screen.x * labelScale, y = screen.y * labelScale;
            // Derrière la caméra, l'image est à l'envers.
            if (screen.z < 0f)
            {
                x = Ui.Width - x;
                y = 0f;
            }
            // En voiture, il reste à gauche du GPS.
            float right = Gps.IsShown ? Ui.Width - Gps.Width - 2f * Ui.Margin - PinWidth / 2f : Ui.Width - EdgeX;
            pin.anchoredPosition = new Vector2(Mathf.Clamp(x, EdgeX, right), Mathf.Clamp(y, BottomEdge, Ui.Height - TopEdge));
            MapPoint from = goal;
            if (client.MyCar != null) from = client.MyCar.At(client.Now).Place;
            else client.Me?.Walk.At(client.Now, out from, out _);
            pinText.text = $"{Mathf.RoundToInt(StreetMap.Distance(from, goal))} m";
        }

        /// <summary>La route qui mène à la commune suivante.</summary>
        bool TryFindRoad(RemoteTrip trip, out MapPoint goal)
        {
            goal = default;
            var way = Roads.Way(client.StreetCommuneId, trip.TargetCommuneId);
            if (way.Count == 0 || client.MyCar == null) return false;
            MapPoint here = client.MyCar.At(client.Now).Place;
            RoadExit exit = Roads.Of(client.StreetCommuneId).ExitTo(way[0], here);
            if (exit != null) goal = exit.Place;
            return exit != null;
        }
    }
}
