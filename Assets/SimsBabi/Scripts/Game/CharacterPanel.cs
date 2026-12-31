using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>« Mon caractère » : les trois traits, ce que le personnage ressent et pourquoi, et son autonomie.</summary>
    public sealed class CharacterPanel
    {
        const float Width = 640f, Header = 108f, Pad = 14f, Inside = Width - 2f * Pad;
        const float TraitRow = 98f, FeelingRow = 80f, FeelingsShown = 212f, Switch = 100f;
        const float Height = Header + Trait.PerPerson * TraitRow + 52f + FeelingsShown + 14f + Switch + Pad;
        const float PickerWidth = 860f, PickerHeight = 800f, PickerHeader = 116f;
        static readonly Color Bad = new Color(1f, 0.8f, 0.24f);

        /// <summary>Minutes de jeu dans une minute réelle.</summary>
        const float GameMinutes = (float)(60.0 * SharedTime.GameMinutesPerSecond);

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform parent;
        readonly TraitPicker picker;
        RectTransform panel, feelings;
        string drawn = "";
        bool wasOffered;
        float nextLook;

        public CharacterPanel(RectTransform parent, OnlineClient client)
        {
            this.parent = parent;
            this.client = client;
            world = client.World;
            picker = new TraitPicker(Draw);
        }

        public bool IsOpen => panel != null;
        bool IsWoman => client.Look.Sex == 0;

        public void Toggle()
        {
            if (IsOpen) Close();
            else Draw();
        }

        public void Close()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            panel = feelings = null;
        }

        /// <param name="isFree">Aucun autre écran ne demande déjà quelque chose.</param>
        public void Tick(bool isFree)
        {
            // Un ancien personnage choisit ses traits dès qu'il est chez lui. S'il ferme, la pastille le lui rappelle.
            if (!wasOffered && isFree && !client.AsksBirth && !world.Traits.AreChosen && !client.IsWaitingFor(ActionKind.ChooseTraits))
            {
                wasOffered = true;
                Draw();
            }
            if (!IsOpen || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.5f;
            if (State() != drawn) Draw();
        }

        string State()
        {
            string state = $"{world.Traits.AreChosen} {world.IsFree} {world.Feelings.Spirit}";
            foreach (Feeling feeling in world.Feelings.Now) state += $" {feeling.Emotion.Id}:{MinutesLeft(feeling)}";
            return state;
        }

        static int MinutesLeft(Feeling feeling) => Mathf.CeilToInt(feeling.Left / GameMinutes);

        void Draw()
        {
            Vector2 scrolled = feelings != null ? feelings.anchoredPosition : Vector2.zero;
            Close();
            drawn = State();
            if (world.Traits.AreChosen) DrawCharacter(scrolled);
            else DrawPicker();
        }

        void DrawPicker()
        {
            panel = Ui.Anchored(parent, Vector2.one * 0.5f, Vector2.zero, new Vector2(PickerWidth, PickerHeight), Ui.Window, "Traits");
            Ui.Label(panel, new Rect(32f, 0f, 640f, PickerHeader), "Quel est ton caractère ?", Ui.Heading);
            Ui.CloseButton(panel, PickerWidth, Close);
            picker.Draw(panel, new Rect(24f, PickerHeader, PickerWidth - 48f, PickerHeight - PickerHeader - Ui.Touch - 24f), IsWoman);
            Action choose = () =>
            {
                client.Do(ActionKind.ChooseTraits, picker.Ids);
                Close();
            };
            Ui.Button(panel, new Rect(24f, PickerHeight - Ui.Touch - 16f, PickerWidth - 48f, Ui.Touch), picker.IsDone ? "C'est moi" : picker.Missing, picker.IsDone ? Ui.Accent : Ui.Disabled, picker.IsDone ? choose : null);
        }

        void DrawCharacter(Vector2 scrolled)
        {
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 16f), new Vector2(Width, Height), Ui.Window, "Mon caractère");
            Ui.Label(panel, new Rect(32f, 0f, 460f, Header), "Mon caractère", Ui.Heading);
            Ui.CloseButton(panel, Width, Close);
            float y = Header;
            foreach (Trait trait in world.Traits.Chosen)
            {
                Transform card = Ui.Box(panel, new Rect(Pad, y, Inside, TraitRow - 8f), Ui.Card).transform;
                Ui.Icon(card, new Rect(16f, 17f, 56f, 56f), "_rond", new Color(1f, 1f, 1f, 0.12f));
                Ui.Icon(card, new Rect(28f, 29f, 32f, 32f), trait.Icon);
                Ui.Label(card, new Rect(92f, 6f, Inside - 110f, 42f), trait.NameFor(IsWoman), Ui.Body);
                Ui.Fit(Ui.Label(card, new Rect(92f, 46f, Inside - 110f, 36f), trait.Description, Ui.Small, Ui.Muted));
                y += TraitRow;
            }

            Spirit spirit = world.Feelings.Spirit;
            Ui.Label(panel, new Rect(32f, y, 280f, 48f), "En ce moment", Ui.Body);
            if (spirit != Spirit.Normal)
                Ui.Label(panel, new Rect(300f, y, Width - 330f, 48f), spirit == Spirit.High ? "Tu apprends plus vite" : "Tu apprends moins vite", Ui.Small, spirit == Spirit.High ? Ui.Gain : Bad, TextAnchor.MiddleRight);
            y += 52f;
            DrawFeelings(y, scrolled);
            y += FeelingsShown + 14f;

            Transform row = Ui.Box(panel, new Rect(Pad, y, Inside, Switch), Ui.Card).transform;
            Ui.Label(row, new Rect(20f, 10f, 420f, 42f), "Autonomie", Ui.Body);
            Ui.Label(row, new Rect(20f, 50f, 470f, 36f), world.IsFree ? "Sans toi, il suit son caractère." : "Il attend ce que tu lui demandes.", Ui.Small, Ui.Muted);
            Color back = world.IsFree ? Ui.Accent : new Color(0.62f, 0.68f, 0.76f);
            Ui.Pane(row, new Rect(Inside - 104f, 26f, 84f, 48f), back, 24f, Color.clear);
            Ui.Box(row, new Rect(world.IsFree ? Inside - 64f : Inside - 100f, 30f, 40f, 40f), Color.white, "_rond");
            bool next = !world.IsFree;
            Ui.MakeClickable(Ui.Box(row, new Rect(0f, 0f, Inside, Switch), Color.clear), () => client.Do(ActionKind.SetAutonomy, "", next ? 1 : 0));
        }

        void DrawFeelings(float y, Vector2 scrolled)
        {
            List<Feeling> now = world.Feelings.Now;
            if (now.Count == 0)
            {
                Ui.Label(panel, new Rect(Pad, y, Inside, FeelingsShown), "Rien de spécial.\nSors, cuisine ou parle à quelqu'un.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                return;
            }
            float full = Mathf.Max(now.Count * FeelingRow, FeelingsShown);
            feelings = Ui.Scroll(panel, new Rect(Pad, y, Inside, FeelingsShown), new Vector2(Inside, full));
            feelings.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrolled.y, 0f, full - FeelingsShown));
            for (int i = 0; i < now.Count; i++)
            {
                Emotion emotion = now[i].Emotion;
                Color color = emotion.IsGood ? Ui.Gain : Bad;
                Transform row = Ui.Box(feelings, new Rect(0f, i * FeelingRow, Inside, FeelingRow - 8f), Ui.Card).transform;
                Ui.Pane(row, new Rect(12f, 12f, 12f, FeelingRow - 32f), color, 6f, Color.clear);
                Ui.Label(row, new Rect(38f, 2f, 420f, 38f), emotion.NameFor(IsWoman), Ui.Small, color);
                Ui.Fit(Ui.Label(row, new Rect(38f, 34f, 440f, 34f), emotion.Cause, Ui.Small));
                if (now[i].Left <= 0f) continue;
                Ui.Icon(row, new Rect(Inside - 138f, 23f, 26f, 26f), "horloge", Ui.Muted);
                Ui.Label(row, new Rect(Inside - 116f, 0f, 100f, FeelingRow - 8f), $"{MinutesLeft(now[i])} min", Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
            }
        }
    }
}
