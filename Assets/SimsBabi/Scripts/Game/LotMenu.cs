using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Devant une maison ou un terrain à vendre : son adresse, son prix, et l'achat sur place, sans téléphone.</summary>
    public sealed class LotMenu
    {
        const float Width = 640f, Pad = 26f, Inside = Width - 2f * Pad, PillWidth = 340f, PillHeight = 72f, SignHeight = 2.4f, ReachMeters = 3f;

        readonly OnlineClient client;
        readonly RectTransform pill, panel;
        readonly Text pillText;

        /// <summary>L'adresse libre la plus proche, puis celle dont la fiche est ouverte ; null sinon.</summary>
        Lot near, open;
        HousingType type;
        bool isFurnished, isSure;
        string drawn = "";

        public LotMenu(Transform parent, OnlineClient client)
        {
            this.client = client;
            pill = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(PillWidth, PillHeight), "À vendre");
            pill.pivot = new Vector2(0.5f, 0f);
            Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "maison", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), Open);
            pill.gameObject.SetActive(false);
            Desk.Pin(pill);
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 144f), new Vector2(Width, 100f), Ui.Window, "À vendre, fiche");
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
            isSure = false;
            type = near.Type ?? (near.Area.Parent.Offers(HousingType.Villa) ? HousingType.Villa : HousingType.TwoRooms);
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        public void Tick(Camera view, float labelScale)
        {
            near = client.Me != null && client.MyCar == null && !World.Law.IsJailed ? FindLot() : null;
            if (open != null && !open.Equals(near)) Close();
            if (open != null && drawn != State) Draw();
            bool isShown = near != null && open == null;
            if (pill.gameObject.activeSelf != isShown) pill.gameObject.SetActive(isShown);
            if (!isShown) return;

            pillText.text = isShared ? near.IsLand ? "Acheter le même" : "Acheter la même" : near.IsLand ? "Terrain à vendre" : $"{PhoneScreen.ShortLabel(near.Type.Value)} à vendre";
            MapPoint door = DoorOf(near);
            Vector3 screen = view.WorldToScreenPoint(new Vector3(door.X, SignHeight, door.Y));
            float x = Mathf.Clamp(screen.x * labelScale, PillWidth / 2f + Ui.Margin, Ui.Width - PillWidth / 2f - Ui.Margin);
            float y = Mathf.Clamp(screen.y * labelScale, 340f, Ui.Height - 350f) + (isShared ? 92f : 0f);
            pill.anchoredPosition = new Vector2(x, y);
        }

        static MapPoint DoorOf(Lot lot) => Plots.Of(StreetMap.Of(lot.Area.Id))[lot.Number - 1].Door;

        /// <summary>Quelqu'un y habite déjà : on peut acheter la même, chacun verra la sienne.</summary>
        bool isShared;

        bool IsMine(int plot) => client.Facades.TryGetValue(plot, out Facade there) && there.Id == client.PlayerId;

        /// <summary>Une adresse qui n'est pas à lui, à portée ; null ailleurs que dans un quartier ou une cité.</summary>
        Lot FindLot()
        {
            if (!(World.City.FindPlace(client.StreetCommuneId) is Area area)) return null;
            client.Me.Walk.At(client.Now, out MapPoint position, out _);
            Lot found = null;
            float reach = ReachMeters;
            IReadOnlyList<Plot> plots = Plots.Of(StreetMap.Of(area.Id));
            for (int i = 0; i < plots.Count; i++)
            {
                float distance = StreetMap.Distance(position, plots[i].Door);
                if (distance >= reach || IsMine(i)) continue;
                reach = distance;
                found = new Lot(area, client.StreetBlock, i + 1);
                isShared = client.Facades.ContainsKey(i);
            }
            return found;
        }

        string State => $"{World.Money} {World.DirtyMoney} {World.Wave.Total} {World.HasSite} {World.IsOwner} {World.IsStaying}";

        void Draw()
        {
            drawn = State;
            Ui.Clear(panel);
            Commune commune = open.Area.Parent;
            float y = 12f;
            Ui.CloseButton(panel, Width, Close);
            Ui.Label(panel, new Rect(Pad, y, Inside - 90f, 50f), open.IsLand ? "Terrain vierge" : PhoneScreen.ShortLabel(type), Ui.Heading);
            Ui.Label(panel, new Rect(Pad, y + 50f, Inside - 90f, 40f), open.Address, Ui.Small, Ui.Muted);
            y = 112f;

            float half = (Inside - 10f) / 2f;
            void Tab(int index, string label, bool isChosen, System.Action choose) => Ui.Tab(panel, new Rect(Pad + index % 2 * (half + 10f), y + index / 2 * (Ui.Touch + 10f), half, Ui.Touch), label, isChosen, () =>
            {
                choose();
                isSure = false;
                Draw();
            });
            if (open.IsLand)
            {
                int shown = 0;
                for (int i = 0; i < Housing.Count; i++)
                {
                    var plan = (HousingType)i;
                    if (commune.Offers(plan)) Tab(shown++, PhoneScreen.ShortLabel(plan), type == plan, () => type = plan);
                }
                y += (shown + 1) / 2 * (Ui.Touch + 10f);
            }
            else
            {
                Tab(0, "Vide", !isFurnished, () => isFurnished = false);
                Tab(1, "Meublé", isFurnished, () => isFurnished = true);
                y += Ui.Touch + 10f;
            }

            void Line(string label, string value, Color? color = null)
            {
                Ui.Label(panel, new Rect(Pad, y, Inside, 44f), label, Ui.Small, Ui.Muted);
                Ui.Label(panel, new Rect(Pad, y, Inside, 44f), value, Ui.Small, color, TextAnchor.MiddleRight);
                y += 44f;
            }
            int price = open.IsLand ? Works.Price(commune, type, BuildStage.Land) : Estate.Price(commune, type, isFurnished);
            Line(open.IsLand ? "Terrain" : "Prix", Ui.Money(price), Ui.GoldEdge);
            if (open.IsLand) Line("Travaux, en 4 fois", Ui.Money(Works.Spent(commune, type, BuildStage.Finished) - price));
            else if (World.IsOwner) Line("Reprise du mien", "−" + Ui.Money(World.HomeResale), Ui.Gain);
            Line("J'ai", Ui.Money(open.IsLand ? World.Wealth - World.DirtyMoney : World.BuyingBudget));

            string problem = open.IsLand ? World.WhyCannotBuyLand(commune, type) : World.WhyCannotBuyHome(commune, type, isFurnished, open);
            string warning = problem ?? (!isSure ? null : open.IsLand ? "Tu gardes ton logement pendant les travaux." : World.IsOwner ? "L'agence reprend ton logement actuel, meubles compris." : "Tes meubles actuels sont revendus et ta caution t'est rendue.");
            if (warning != null)
            {
                Ui.Label(panel, new Rect(Pad, y, Inside, 76f), warning, Ui.Small, problem != null ? Ui.Warning : Ui.Muted, TextAnchor.UpperLeft);
                y += 80f;
            }
            y += 8f;
            Ui.Button(panel, new Rect(Pad, y, Inside, Ui.Touch), isSure ? $"Oui, payer {Ui.Money(price)}" : "Acheter", problem == null ? Ui.Accent : Ui.Disabled, () =>
            {
                if (problem != null) return;
                if (!isSure)
                {
                    isSure = true;
                    Draw();
                    return;
                }
                client.Do(ActionKind.BuyLot, open.Id, Estate.Encode(type, !open.IsLand && isFurnished ? 1 : 0));
                Close();
            }, Ui.Body);
            panel.sizeDelta = new Vector2(Width, y + Ui.Touch + 22f);
        }
    }
}
