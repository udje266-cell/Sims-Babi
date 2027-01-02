using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// La pêche, au bord de l'eau : on lance, on attend, on ferre, puis on ramène le poisson sans casser la ligne.
    /// Tenir le bouton ramène et tend ; lâcher détend, mais le poisson repart.
    /// </summary>
    public sealed class FishScreen
    {
        const float PillWidth = 330f, PillHeight = 72f, Width = 760f, Height = 470f, Pad = 24f, Inside = Width - 2f * Pad;
        const float LookEvery = 0.5f, StrikeSeconds = 1.6f, StrikePerLevel = 0.12f;
        const float Reel = 0.26f, Drift = 0.09f, Pull = 0.5f, PullPerStrength = 0.7f, Relax = 0.75f, HelpPerLevel = 0.03f, Begin = 0.25f;

        enum Phase { None, Rod, Waiting, Strike, Fight, Catch }

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform pill, panel;
        readonly Text pillText;
        Phase phase;
        Fish fish;
        Hold hold;
        RectTransform progressBar, tensionBar;
        Image tensionFill;
        float nextLook, strikeEnds, progress, tension;
        int version;
        bool isNear;

        public bool IsBusy => phase >= Phase.Waiting;

        public FishScreen(Transform parent, OnlineClient client)
        {
            this.client = client;
            world = client.World;
            version = client.PastimeVersion;
            pill = Ui.Capsule(parent, new Vector2(0.5f, 0f), new Vector2(0f, 176f), new Vector2(PillWidth, PillHeight), "Pêche");
            Ui.Icon(pill, new Rect(22f, 16f, 40f, 40f), "eau", Ui.GoldEdge);
            pillText = Ui.Label(pill, new Rect(74f, 0f, PillWidth - 86f, PillHeight), "", Ui.Small);
            Ui.MakeClickable(Ui.Box(pill, new Rect(0f, -10f, PillWidth, Ui.Touch), Color.clear), Touch);
            pill.gameObject.SetActive(false);
            Desk.Pin(pill);
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(Width, Height), Ui.Window, "Ligne");
            panel.gameObject.SetActive(false);
        }

        void Touch()
        {
            if (world.Pastimes.HasRod) client.Do(ActionKind.CastLine);
            else Show(Phase.Rod);
        }

        public void Tick()
        {
            if (version != client.PastimeVersion)
            {
                version = client.PastimeVersion;
                fish = Fish.Find(client.PastimeId);
                Show(client.Pastime == PastimeKind.Fishing ? Phase.Waiting : client.Pastime == PastimeKind.Catch ? Phase.Catch : Phase.None);
            }
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LookEvery;
                isNear = client.Me != null && client.MyCar == null && !client.IsDeskOpen && !world.Law.IsJailed && Shore.IsNear(StreetMap.Of(client.StreetCommuneId), Position);
                pillText.text = world.Pastimes.HasRod ? "Lancer la ligne" : "Pêcher ici";
                if (!isNear && phase == Phase.Rod) Show(Phase.None);
            }
            bool isShown = isNear && phase == Phase.None;
            if (pill.gameObject.activeSelf != isShown) pill.gameObject.SetActive(isShown);

            if (phase == Phase.Rod && world.Pastimes.HasRod) Show(Phase.None);
            else if (phase == Phase.Waiting && client.Now >= client.PastimeAt)
            {
                strikeEnds = Time.time + StrikeSeconds + StrikePerLevel * Level;
                Show(Phase.Strike);
            }
            else if (phase == Phase.Strike && Time.time > strikeEnds) Finish(0);
            else if (phase == Phase.Fight) Fight();
        }

        MapPoint Position
        {
            get
            {
                client.Me.Walk.At(client.Now, out MapPoint position, out _);
                return position;
            }
        }

        int Level => world.Skills.Level(Skill.Fishing);

        void Fight()
        {
            float pull = (Pull + PullPerStrength * fish.Strength) * (1f - HelpPerLevel * Level);
            progress += (hold.IsHeld ? Reel : -Drift * (1f + fish.Strength)) * Time.deltaTime;
            tension = Mathf.Max(0f, tension + (hold.IsHeld ? pull : -Relax) * Time.deltaTime);
            if (progress >= 1f) Finish(100);
            else if (tension >= 1f || progress <= 0f) Finish(0);
            else ShowBars();
        }

        void ShowBars()
        {
            progressBar.sizeDelta = new Vector2(Inside * progress, progressBar.sizeDelta.y);
            tensionBar.sizeDelta = new Vector2(Inside * Mathf.Min(1f, tension), tensionBar.sizeDelta.y);
            tensionFill.color = tension > 0.75f ? Daylight.Red : tension > 0.5f ? Daylight.Amber : Daylight.Blue;
        }

        void Finish(int score)
        {
            client.Do(ActionKind.ReelIn, "", score);
            Show(Phase.None);
        }

        void Show(Phase next)
        {
            phase = next;
            Ui.Clear(panel);
            panel.gameObject.SetActive(next != Phase.None);
            if (next == Phase.None) return;
            Transform head = Ui.Pane(panel, new Rect(0f, 0f, Width, 92f), Ui.Accent, 40f, Color.clear).transform;
            Ui.Icon(head, new Rect(26f, 20f, 50f, 50f), "eau");
            Ui.Label(head, new Rect(92f, 6f, 420f, 48f), "Pêche", Ui.Heading);
            Ui.Label(head, new Rect(92f, 48f, 420f, 38f), $"Niveau {Level}", Ui.Small);
            if (next == Phase.Rod) ShowRod();
            else if (next == Phase.Waiting) ShowWord("La ligne est à l'eau", "Attends que ça morde, puis ferre vite.", null);
            else if (next == Phase.Strike) ShowWord("Ça mord !", "", StartFight);
            else if (next == Phase.Fight) ShowFight();
            else ShowCatch();
        }

        void ShowRod()
        {
            Ui.Button(panel.Find("Panneau"), new Rect(Width - 220f, 0f, 200f, 92f), "Fermer", Color.clear, () => Show(Phase.None), Ui.Body, "fermer");
            Ui.Picture(panel, new Rect(Pad, 112f, 200f, 200f), "canne");
            Ui.Label(panel, new Rect(250f, 124f, Width - 280f, 176f), "Une canne, un hameçon, des appâts. Elle est à toi pour toujours, et le poisson se vend ou se cuisine.", Ui.Body, Ui.Muted);
            Ui.Button(panel, new Rect(Pad, 344f, Inside, 100f), $"Acheter la canne, {Ui.Money(Pastimes.RodPrice)}", Ui.Accent, () => client.Do(ActionKind.BuyRod), Ui.Body, "ok");
        }

        void ShowWord(string title, string note, Action onStrike)
        {
            Ui.Picture(panel, new Rect(Width / 2f - 80f, 104f, 160f, 160f), "canne");
            Ui.Label(panel, new Rect(Pad, 266f, Inside, 60f), title, 38, onStrike != null ? Ui.Warning : (Color?)null, TextAnchor.MiddleCenter);
            if (onStrike == null) Ui.Label(panel, new Rect(Pad, 332f, Inside, 48f), note, Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            else Ui.Button(panel, new Rect(Width / 2f - 210f, 336f, 420f, 112f), "Ferrer !", Ui.Accent, onStrike, Ui.Heading);
        }

        void StartFight()
        {
            progress = Begin;
            tension = 0f;
            Show(Phase.Fight);
        }

        void ShowFight()
        {
            RectTransform Bar(string label, float y, Color color, out Image fill)
            {
                Ui.Label(panel, new Rect(Pad, y, Inside, 40f), label, Ui.Small, Ui.Muted);
                Ui.Box(panel, new Rect(Pad, y + 42f, Inside, 40f), Ui.Card);
                fill = Ui.Box(panel, new Rect(Pad, y + 42f, Inside, 40f), color);
                return fill.rectTransform;
            }
            progressBar = Bar("Le poisson approche", 104f, Ui.Accent, out _);
            tensionBar = Bar("Ligne : lâche avant qu'elle casse", 200f, Ui.Gain, out tensionFill);
            hold = Hold.Add(Ui.Button(panel, new Rect(Pad, 316f, Inside, 130f), "Tiens pour ramener", Ui.Accent, () => { }, Ui.Heading));
            ShowBars();
        }

        void ShowCatch()
        {
            Ui.Picture(panel, new Rect(Pad, 104f, 220f, 220f), $"poisson_{fish.Id}");
            Ui.Label(panel, new Rect(270f, 130f, Width - 294f, 56f), fish.Name, 38);
            Ui.Label(panel, new Rect(270f, 192f, Width - 294f, 100f), $"Le vendre, ou le cuisiner : {fish.Meals} repas de provisions.", Ui.Body, Ui.Muted);
            Ui.Button(panel, new Rect(Pad, 344f, Inside / 2f - 10f, 100f), $"Vendre {Ui.Money(fish.Price)}", Ui.Accent, () => client.Do(ActionKind.TakeCatch, "", 1), Ui.Body, "argent");
            Ui.Button(panel, new Rect(Pad + Inside / 2f + 10f, 344f, Inside / 2f - 10f, 100f), "Garder", Ui.Card, () => client.Do(ActionKind.TakeCatch, "", 0), Ui.Body, "frigo");
        }
    }
}
