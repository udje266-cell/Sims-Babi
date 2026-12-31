using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La pompe, quand on s'arrête devant : combien mettre, et comment payer. La jauge monte pendant que le pompiste sert.</summary>
    public sealed class PumpPanel
    {
        const float Width = 760f, Height = 236f, Pad = 20f, ButtonWidth = 228f, LitresPerSecond = 9f, MinSeconds = 1.5f;
        static readonly int[] Sums = { 2000, 5000 };

        readonly OnlineClient client;
        readonly RectTransform panel;
        (string Sign, bool IsPumping, int FillPrice, bool WithWave, long Money, long Balance, bool HasWave, bool IsWaiting) drawn;
        bool withWave;
        float shownFuel = -1f, speed;
        string carId = "";

        /// <summary>Le carburant coule : la voiture ne bouge pas.</summary>
        public bool IsPumping { get; private set; }

        /// <summary>Ce que montre la jauge, en litres.</summary>
        public float ShownFuel => shownFuel;

        public PumpPanel(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 1f), new Vector2(0f, Ui.Width < 1500f ? -310f : -98f), new Vector2(Width, Height), Ui.Window, "Pompe");
            panel.gameObject.SetActive(false);
        }

        public void Close()
        {
            IsPumping = false;
            shownFuel = -1f;
            if (panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
        }

        public void Tick(Garage garage, CarState state)
        {
            if (garage?.Car == null)
            {
                Close();
                return;
            }
            StreetProp station = Mathf.Abs(state.Speed) <= Stations.StoppedSpeed ? Stations.Near(client.StreetCommuneId, state.Place) : null;
            if (shownFuel < 0f || carId != garage.Car.Id || garage.Fuel <= shownFuel || station == null)
            {
                shownFuel = garage.Fuel;
                carId = garage.Car.Id;
                IsPumping = false;
            }
            else
            {
                if (!IsPumping) speed = Mathf.Min(LitresPerSecond, (garage.Fuel - shownFuel) / MinSeconds);
                IsPumping = true;
                shownFuel = Mathf.Min(garage.Fuel, shownFuel + speed * Time.deltaTime);
            }
            bool isShown = station != null && client.Trip == null;
            if (panel.gameObject.activeSelf != isShown) panel.gameObject.SetActive(isShown);
            if (!isShown) return;
            World world = client.World;
            if (!world.Wave.IsOpen) withWave = false;
            var now = (station.Sign, IsPumping, garage.FillPrice, withWave, world.Money, (long)world.Wave.Balance, world.Wave.IsOpen, client.IsWaitingFor(ActionKind.BuyFuel));
            if (now != drawn) Draw(station, garage, now);
        }

        void Draw(StreetProp station, Garage garage, (string Sign, bool IsPumping, int FillPrice, bool WithWave, long Money, long Balance, bool HasWave, bool IsWaiting) now)
        {
            drawn = now;
            Ui.Clear(panel);
            Ui.Icon(panel, new Rect(Pad, 22f, 40f, 40f), "gaz", Ui.GoldEdge);
            Ui.Label(panel, new Rect(76f, 10f, 400f, 64f), Stations.NameOf(station), Ui.Heading);
            Ui.Label(panel, new Rect(Width - 300f - Pad, 10f, 300f, 64f), $"{(garage.Car.IsDiesel ? "Gasoil" : "Super")}, {Ui.Money(garage.LitrePrice)} le litre", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            if (IsPumping)
            {
                Ui.Label(panel, new Rect(Pad, 92f, Width - 2f * Pad, 60f), "Le pompiste te sert…", Ui.Body, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            World world = client.World;
            int full = garage.FillPrice;
            if (full <= 0)
            {
                Ui.Label(panel, new Rect(Pad, 92f, Width - 2f * Pad, 60f), "Le réservoir est plein. Bonne route !", Ui.Body, Color.white, TextAnchor.MiddleCenter);
                return;
            }
            void Choice(int index, string label, int price, int value)
            {
                bool canPay = world.CanPay(price, withWave) && !client.IsWaitingFor(ActionKind.BuyFuel);
                Ui.Button(panel, new Rect(Pad + index * (ButtonWidth + 18f), 84f, ButtonWidth, Ui.Touch), label, canPay ? index == 2 ? Ui.Accent : Ui.Card : Ui.Disabled,
                    canPay ? () => client.Do(ActionKind.BuyFuel, withWave ? "vague" : "", value) : (Action)(() => { }), Ui.Small);
            }
            for (int i = 0; i < Sums.Length; i++) Choice(i, Ui.Money(Sums[i]), Math.Min(Sums[i], full), Sums[i]);
            Choice(2, $"Plein, {Ui.Money(full)}", full, 0);
            string purse = withWave ? $"La Vague : {Ui.Money(world.Wave.Balance)}" : $"En liquide : {Ui.Money(world.Money)}";
            Ui.Label(panel, new Rect(Pad, 184f, 420f, 44f), purse, Ui.Small, Ui.Muted);
            if (!world.Wave.IsOpen) return;
            Image change = Ui.Box(panel, new Rect(Width - 300f - Pad, 182f, 300f, 46f), Ui.Card);
            Ui.Label(change.transform, new Rect(0f, 0f, 300f, 46f), withWave ? "Payer en liquide" : "Payer avec La Vague", Ui.Small, Color.white, TextAnchor.MiddleCenter);
            Ui.MakeClickable(change, () => withWave = !withWave);
        }
    }
}
