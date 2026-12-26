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
        static readonly string[] Lines = { "Le moins cher, mais serré", "Partagé, il part plus vite", "Seul à bord, il part tout de suite" };
        static readonly Color[] Tints = { new Color(0.2f, 0.4f, 0.66f), new Color(0.72f, 0.55f, 0.1f), new Color(0.72f, 0.31f, 0.1f) };

        readonly OnlineClient client;
        readonly CarMenu cars;
        readonly RectTransform panel;
        Service? chosen;

        public bool IsOpen => panel.gameObject.activeSelf;

        public TravelMenu(RectTransform parent, OnlineClient client, CarMenu cars)
        {
            this.client = client;
            this.cars = cars;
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
            Frame("Se déplacer", (Services.Length + 1) * Row);
            for (int i = 0; i < Services.Length; i++)
            {
                Service service = Services[i];
                Image row = Ui.Box(panel, new Rect(Pad, Header + i * Row, Width - 2f * Pad, Ui.Touch), Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    chosen = service;
                    Draw();
                });
                Ui.Box(row.transform, new Rect(16f, 16f, 60f, 60f), Tints[i], "_rond");
                Ui.Icon(row.transform, new Rect(30f, 30f, 32f, 32f), "voiture");
                Ui.Label(row.transform, new Rect(94f, 6f, 320f, 44f), Fares.Name(service), Ui.Small);
                Ui.Label(row.transform, new Rect(94f, 46f, 400f, 38f), Lines[i], Ui.Small, Ui.Muted);
                Ui.Label(row.transform, new Rect(Width - 2f * Pad - 210f, 6f, 190f, 44f), $"dès {Ui.Money(Fares.Street(service, 1))}", Ui.Small, Ui.GoldEdge, TextAnchor.MiddleRight);
            }
            Ui.Button(panel, new Rect(Pad, Header + Services.Length * Row, Width - 2f * Pad, Ui.Touch), client.World.Garage.Car != null ? $"Ma {client.World.Garage.Car.Noun}" : "Avoir ma voiture ou ma moto", Ui.Accent, () =>
            {
                Close();
                cars.Toggle();
            }, Ui.Small, client.World.Garage.Car?.IsMoto == true ? "moto" : "voiture");
        }

        void DrawPlaces(Service service)
        {
            Frame($"{Fares.Name(service)} vers", ListHeight);
            var places = new List<Commune>();
            foreach (Commune commune in client.World.City.Communes)
                if (commune.Id != client.StreetCommuneId) places.Add(commune);
            int Steps(Commune commune) => Roads.Between(client.StreetCommuneId, commune.Id).Count;
            places.Sort((a, b) => Steps(a) != Steps(b) ? Steps(a).CompareTo(Steps(b)) : string.CompareOrdinal(a.Name, b.Name));
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, Header, Width - 2f * Pad, ListHeight), new Vector2(Width - 2f * Pad, places.Count * Row));
            for (int i = 0; i < places.Count; i++)
            {
                Commune commune = places[i];
                int price = Fares.Street(service, Steps(commune));
                bool canPay = client.World.Money >= price;
                Image row = Ui.Box(list, new Rect(0f, i * Row, Width - 2f * Pad, Ui.Touch), Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    if (!canPay) return;
                    client.Do(ActionKind.TakeTransport, commune.Id, (int)service);
                    Close();
                });
                Ui.Icon(row.transform, new Rect(24f, 28f, 36f, 36f), commune == client.World.Commune ? "maison" : "carte", Ui.GoldEdge);
                Ui.Label(row.transform, new Rect(84f, 0f, 330f, Ui.Touch), commune.Name, Ui.Small, canPay ? Color.white : Ui.Muted);
                Ui.Label(row.transform, new Rect(Width - 2f * Pad - 210f, 0f, 190f, Ui.Touch), Ui.Money(price), Ui.Small, canPay ? Ui.GoldEdge : Ui.Warning, TextAnchor.MiddleRight);
            }
        }
    }
}
