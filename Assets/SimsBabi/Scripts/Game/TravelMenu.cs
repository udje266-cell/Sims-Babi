using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Se déplacer sans téléphone : gbaka, woro-woro ou taxi, payés en liquide. Et l'accès à sa propre voiture.</summary>
    public sealed class TravelMenu
    {
        const float Width = 660f, Header = 112f, Pad = 18f, Row = 104f, ListHeight = 4.6f * Row;
        static readonly Service[] Services = { Service.Gbaka, Service.WoroWoro, Service.Taxi };
        static readonly string[] Lines = { "Entre communes, serré", "Partagé, il reste dans la commune", "Entre communes, seul à bord" };
        static readonly Color[] Tints = { new Color(0.2f, 0.4f, 0.66f), new Color(0.72f, 0.55f, 0.1f), new Color(0.72f, 0.31f, 0.1f) };

        readonly OnlineClient client;
        readonly CarMenu cars;
        readonly AreaMenu areas;
        readonly RectTransform panel;
        Service? chosen;

        public bool IsOpen => panel.gameObject.activeSelf;

        public TravelMenu(RectTransform parent, OnlineClient client, CarMenu cars, AreaMenu areas)
        {
            this.client = client;
            this.cars = cars;
            this.areas = areas;
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, Header + Row), Ui.Window, "Transport");
            panel.gameObject.SetActive(false);
        }

        public void Close() => panel.gameObject.SetActive(false);

        public void Toggle()
        {
            if (cars.IsOpen)
            {
                cars.Close();
                return;
            }
            if (areas.IsOpen)
            {
                areas.Close();
                return;
            }
            if (IsOpen)
            {
                Close();
                return;
            }
            chosen = null;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        void Draw()
        {
            Ui.Clear(panel);
            if (chosen == null) DrawServices();
            else DrawPlaces(chosen.Value);
        }

        void Frame(string title, float height)
        {
            panel.sizeDelta = new Vector2(Width, Header + height + Pad);
            Ui.Label(panel, new Rect(26f, 14f, Width - 140f, 86f), title, Ui.Heading);
            Ui.CloseButton(panel, Width, Close);
        }

        void DrawServices()
        {
            Frame("Se déplacer", (Services.Length + 2) * Row);
            for (int i = 0; i < Services.Length; i++)
            {
                Service service = Services[i];
                bool isLocal = service == Service.WoroWoro, isHere = !isLocal || WoroWoro.IsIn(client.StreetCommuneId);
                Image row = Ui.Box(panel, new Rect(Pad, Header + i * Row, Width - 2f * Pad, Ui.Touch), Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    if (!isHere) return;
                    chosen = service;
                    Draw();
                });
                Image dot = Ui.Box(row.transform, new Rect(16f, 16f, 60f, 60f), isLocal ? TintOf(client.StreetCommuneId) : Tints[i], "_rond");
                Ui.Icon(dot.transform, new Rect(14f, 14f, 32f, 32f), "voiture");
                Ui.Label(row.transform, new Rect(94f, 6f, 320f, 44f), Fares.Name(service), Ui.Small);
                Ui.Label(row.transform, new Rect(94f, 46f, 500f, 38f), isHere ? Lines[i] : "Il n'y en a pas au Plateau", Ui.Small, Ui.Muted);
                Ui.Label(row.transform, new Rect(Width - 2f * Pad - 210f, 6f, 190f, 44f), !isHere ? "" : $"{(isLocal ? "" : "dès ")}{Ui.Money(Fares.Street(service, 1))}", Ui.Small, Ui.GoldEdge, TextAnchor.MiddleRight);
            }
            Ui.Button(panel, new Rect(Pad, Header + (Services.Length + 1) * Row, Width - 2f * Pad, Ui.Touch), "Quartiers et cités, à pied", Ui.Card, () =>
            {
                Close();
                areas.Open();
            }, Ui.Small, "maison");
            Ui.Button(panel, new Rect(Pad, Header + Services.Length * Row, Width - 2f * Pad, Ui.Touch), client.World.Garage.Car != null ? $"Ma {client.World.Garage.Car.Noun}" : "Avoir ma voiture ou ma moto", Ui.Accent, () =>
            {
                Close();
                cars.Toggle();
            }, Ui.Small, client.World.Garage.Car?.IsMoto == true ? "moto" : "voiture");
        }

        /// <summary>La couleur des woro-woros de la commune.</summary>
        static Color TintOf(string communeId)
        {
            switch (WoroWoro.File(communeId))
            {
                case "woro_bleu": return Tints[0];
                case "woro_vert": return new Color(0.16f, 0.5f, 0.24f);
                case "woro_beige": return new Color(0.5f, 0.36f, 0.22f);
                case "woro_orange": return Tints[2];
                default: return Tints[1];
            }
        }

        void DrawPlaces(Service service)
        {
            Frame($"{Fares.Name(service)} vers", ListHeight);
            if (service == Service.WoroWoro)
            {
                DrawStops();
                return;
            }
            var places = new List<Commune>();
            foreach (Commune commune in client.World.City.Communes)
                if (commune.Id != Area.ParentId(client.StreetCommuneId)) places.Add(commune);
            int Steps(Commune commune) => Roads.Between(client.StreetCommuneId, commune.Id).Count;
            places.Sort((a, b) => Steps(a) != Steps(b) ? Steps(a).CompareTo(Steps(b)) : string.CompareOrdinal(a.Name, b.Name));
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, Header, Width - 2f * Pad, ListHeight), new Vector2(Width - 2f * Pad, places.Count * Row));
            for (int i = 0; i < places.Count; i++)
            {
                Commune commune = places[i];
                int price = Fares.Street(service, Steps(commune));
                DrawTrip(list, i, service, commune.Id, commune.Name, price, commune == client.World.Commune);
            }
        }

        /// <summary>Le woro-woro ne sort pas de la commune : il dépose à ses lieux connus, ou devant chez soi.</summary>
        void DrawStops()
        {
            var stops = new List<string>();
            if (client.World.StreetId == client.StreetCommuneId && client.World.StreetBlock == client.StreetBlock) stops.Add(WoroWoro.Door);
            foreach (StreetPlace place in StreetMap.Of(client.StreetCommuneId).Places) stops.Add(place.Name);
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, Header, Width - 2f * Pad, ListHeight), new Vector2(Width - 2f * Pad, stops.Count * Row));
            for (int i = 0; i < stops.Count; i++) DrawTrip(list, i, Service.WoroWoro, stops[i], stops[i], Fares.Street(Service.WoroWoro, 1), stops[i] == WoroWoro.Door);
        }

        void DrawTrip(RectTransform list, int index, Service service, string to, string label, int price, bool isHome)
        {
            bool canPay = client.World.Money >= price;
            Image row = Ui.Box(list, new Rect(0f, index * Row, Width - 2f * Pad, Ui.Touch), Ui.Card);
            Ui.MakeClickable(row, () =>
            {
                if (!canPay) return;
                client.Do(ActionKind.TakeTransport, to, (int)service);
                Close();
            });
            Ui.Icon(row.transform, new Rect(24f, 28f, 36f, 36f), isHome ? "maison" : "carte", Ui.GoldEdge);
            Ui.Label(row.transform, new Rect(84f, 0f, 330f, Ui.Touch), label, Ui.Small, canPay ? Color.white : Ui.Muted);
            Ui.Label(row.transform, new Rect(Width - 2f * Pad - 210f, 0f, 190f, Ui.Touch), Ui.Money(price), Ui.Small, canPay ? Ui.GoldEdge : Ui.Warning, TextAnchor.MiddleRight);
        }
    }
}
