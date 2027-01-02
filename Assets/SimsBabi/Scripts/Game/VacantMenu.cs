using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Devant une maison vide de la commune : « À vendre » ou « À louer », son prix, et l'affaire conclue sur place.</summary>
    public sealed class VacantMenu
    {
        const float Width = 640f, Pad = 26f, Inside = Width - 2f * Pad, PillWidth = 340f, PillHeight = 72f, SignHeight = 2.4f, ReachMeters = 3f;

        readonly OnlineClient client;
        readonly RectTransform pill, panel;
        readonly Text pillText;
        Dwelling near, open;
        bool isFurnished, isSure;
        string drawn = "";

        public VacantMenu(Transform parent, OnlineClient client)
        {
            this.client = client;
            pill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PillWidth, PillHeight), "Maison vide");
            pill.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "maison", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), Open);
            pill.gameObject.SetActive(false);
            Desk.Pin(pill);
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, 100f), Ui.Window, "Maison vide, fiche");
            panel.gameObject.SetActive(false);
        }

        World World => client.World;

        public void Close()
        {
            open = null;
            panel.gameObject.SetActive(false);
        }

        void Open()
        {
            if (near == null) return;
            open = near;
            isSure = isFurnished = false;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        public void Tick(Camera view, float labelScale)
        {
            near = client.Me != null && client.MyCar == null && !World.Law.IsJailed ? FindVacant() : null;
            if (open != null && open != near) Close();
            if (open != null && drawn != State) Draw();
            bool isShown = near != null && open == null;
            if (pill.gameObject.activeSelf != isShown) pill.gameObject.SetActive(isShown);
            if (!isShown) return;
            pillText.text = isShared ? near.IsForSale ? "Acheter la même" : "Louer la même" : $"{PhoneScreen.ShortLabel(near.Type)} à {(near.IsForSale ? "vendre" : "louer")}";
            Ui.Fit(pillText);
            Vector3 screen = view.WorldToScreenPoint(new Vector3(near.Door.X, SignHeight, near.Door.Y));
            float x = Mathf.Clamp(screen.x * labelScale, PillWidth / 2f + Ui.Margin, Ui.Width - PillWidth / 2f - Ui.Margin);
            float y = Mathf.Clamp(screen.y * labelScale, 340f, Ui.Height - 350f) + (isShared ? 92f : 0f);
            pill.anchoredPosition = new Vector2(x, y);
        }

        bool isShared;

        Dwelling FindVacant()
        {
            client.Me.Walk.At(client.Now, out MapPoint position, out _);
            Dwelling found = null;
            float reach = ReachMeters;
            IReadOnlyList<Plot> plots = Plots.Of(StreetMap.Of(client.StreetCommuneId));
            foreach (Dwelling dwelling in Citizens.Of(client.StreetCommuneId))
            {
                float distance = StreetMap.Distance(position, dwelling.Door);
                if (distance >= reach) continue;
                reach = distance;
                bool isFree = StreetHouses.IsFree(client, plots, dwelling.Plot);
                // Un autre joueur y habite : on peut prendre la même, rien n'est réservé au premier.
                isShared = !isFree && client.Facades.TryGetValue(dwelling.Plot, out Facade there) && there.Id != client.PlayerId && string.IsNullOrEmpty(there.BusinessId);
                found = dwelling.IsVacant && (isFree || isShared) ? dwelling : null;
            }
            return found;
        }

        string State => $"{World.Money} {World.DirtyMoney} {World.Wave.Total} {World.IsOwner} {World.IsStaying} {World.HomePlot}";

        string WhyCannotRent(Commune commune, HousingType type) =>
            World.WhyCannotMove ?? (World.LivesIn(commune, type) ? "Tu loues déjà ce type de logement dans la commune." : World.CanAfford(commune, type) ? null : "Ce logement n'est pas encore dans ton budget.");

        void Draw()
        {
            drawn = State;
            Ui.Clear(panel);
            Commune commune = World.City.Find(client.StreetCommuneId);
            HousingType type = open.Type;
            float y = 12f;
            Ui.CloseButton(panel, Width, Close);
            Ui.Label(panel, new Rect(Pad, y, Inside - 90f, 50f), PhoneScreen.ShortLabel(type), Ui.Heading);
            Ui.Label(panel, new Rect(Pad, y + 50f, Inside - 90f, 40f), $"{(open.IsForSale ? "À vendre" : "À louer")}, {commune.Name}", Ui.Small, Ui.Muted);
            y = 112f;

            void Line(string label, string value, Color? color = null)
            {
                Ui.Label(panel, new Rect(Pad, y, Inside, 44f), label, Ui.Small, Ui.Muted);
                Ui.Label(panel, new Rect(Pad, y, Inside, 44f), value, Ui.Small, color, TextAnchor.MiddleRight);
                y += 44f;
            }
            int price;
            string problem, note;
            if (open.IsForSale)
            {
                float half = (Inside - 10f) / 2f;
                void Tab(int index, string label, bool furnished) => Ui.Tab(panel, new Rect(Pad + index * (half + 10f), y, half, Ui.Touch), label, isFurnished == furnished, () =>
                {
                    isFurnished = furnished;
                    isSure = false;
                    Draw();
                });
                Tab(0, "Vide", false);
                Tab(1, "Meublé", true);
                y += Ui.Touch + 10f;
                price = Estate.Price(commune, type, isFurnished);
                Line("Prix", Ui.Money(price), Ui.GoldEdge);
                if (World.IsOwner) Line("Reprise du mien", "−" + Ui.Money(World.HomeResale), Ui.Gain);
                Line("J'ai", Ui.Money(World.BuyingBudget));
                problem = World.WhyCannotBuyHome(commune, type, isFurnished);
                note = World.IsOwner ? "L'agence reprend ton logement actuel, meubles compris." : "Tes meubles actuels sont revendus et ta caution t'est rendue.";
            }
            else
            {
                price = World.EntryCost(commune, type);
                Line("Loyer par mois", Ui.Money(commune.Rent(type)));
                Line("À payer à l'entrée", Ui.Money(price), Ui.GoldEdge);
                Line("J'ai", Ui.Money(World.MovingBudget));
                problem = WhyCannotRent(commune, type);
                note = "Tu quittes ton logement actuel, et ta caution t'est rendue.";
            }
            string warning = problem ?? (isSure ? note : null);
            if (warning != null)
            {
                Ui.Label(panel, new Rect(Pad, y, Inside, 76f), warning, Ui.Small, problem != null ? Ui.Warning : Ui.Muted, TextAnchor.UpperLeft);
                y += 80f;
            }
            y += 8f;
            Ui.Button(panel, new Rect(Pad, y, Inside, Ui.Touch), isSure ? $"Oui, payer {Ui.Money(price)}" : open.IsForSale ? "Acheter" : "Louer", problem == null ? Ui.Accent : Ui.Disabled, () =>
            {
                if (problem != null) return;
                if (!isSure)
                {
                    isSure = true;
                    Draw();
                    return;
                }
                client.Do(ActionKind.TakeDwelling, commune.Id, open.Plot * 2 + (open.IsForSale && isFurnished ? 1 : 0));
                Close();
            }, Ui.Body);
            panel.sizeDelta = new Vector2(Width, y + Ui.Touch + 22f);
        }
    }
}
