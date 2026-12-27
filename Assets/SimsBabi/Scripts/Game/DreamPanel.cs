using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>« Mon rêve » : en choisir un parmi trois, suivre ses trois pas, et dépenser son bonheur en petits avantages.</summary>
    public sealed class DreamPanel
    {
        const float Header = 108f, Pad = 16f;
        const float ChoiceWidth = 1160f, ChoiceHeight = 770f, Intro = 54f;
        const float FollowWidth = 1160f, FollowHeight = 720f, StepRow = 116f, PerkRow = 104f, Side = 490f;

        /// <summary>La couleur du rêve, la même dans la liste des souhaits.</summary>
        public static readonly Color Tint = new Color(0.12f, 0.3f, 0.44f, 0.97f), Edge = new Color(0.58f, 0.85f, 1f);

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform parent;
        RectTransform panel, perks;
        string drawn = "";
        bool wasOffered, isChanging;
        float nextLook;

        public DreamPanel(RectTransform parent, OnlineClient client)
        {
            this.parent = parent;
            this.client = client;
            world = client.World;
        }

        public bool IsOpen => panel != null;

        public void Toggle()
        {
            bool wasOpen = IsOpen;
            Close();
            if (!wasOpen) Draw();
        }

        public void Close()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            panel = perks = null;
            isChanging = false;
        }

        /// <param name="isFree">Aucun autre écran ne demande déjà quelque chose.</param>
        public void Tick(bool isFree)
        {
            if (world.Dreams.Current != null) wasOffered = false;
            // Sans rêve, trois se proposent d'eux-mêmes, une fois. S'il ferme, la liste des souhaits le lui rappelle.
            else if (!wasOffered && isFree && world.Traits.AreChosen && !client.IsWaitingFor(ActionKind.ChooseDream))
            {
                wasOffered = true;
                Close();
                Draw();
            }
            if (!IsOpen || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.5f;
            if (State != drawn) Draw();
        }

        string State
        {
            get
            {
                Dreams dreams = world.Dreams;
                string state = $"{dreams.Current?.Id} {isChanging} {dreams.Joy} {dreams.Lived.Count}";
                for (int i = 0; i < Dream.StepCount; i++) state += $" {dreams.DoneOf(i)}";
                foreach (Perk perk in Perk.All) state += $" {dreams.WhyCannotTake(perk)}";
                return state;
            }
        }

        void Draw()
        {
            Vector2 scrolled = perks != null ? perks.anchoredPosition : Vector2.zero;
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            perks = null;
            drawn = State;
            if (world.Dreams.Current == null || isChanging) DrawChoice();
            else DrawDream(world.Dreams.Current, scrolled);
        }

        // ---------------------------------------------------------------- Choisir

        void DrawChoice()
        {
            float width = Mathf.Min(ChoiceWidth, Ui.Width - 2f * Ui.Margin);
            panel = Ui.Anchored(parent, Vector2.one * 0.5f, Vector2.zero, new Vector2(width, ChoiceHeight), Ui.Window, "Rêves");
            Ui.Label(panel, new Rect(32f, 0f, width - 160f, Header), "De quoi rêves-tu ?", Ui.Heading);
            Ui.CloseButton(panel, width, Close);
            string note = isChanging ? "Changer fait perdre les pas déjà faits, jamais ton bonheur." : "Ton caractère t'en souffle trois. Choisis-en un, tu pourras changer d'avis.";
            Ui.Label(panel, new Rect(32f, Header - 22f, width - 64f, Intro - 10f), note, Ui.Small, Ui.Muted);
            List<Dream> dreams = world.Dreams.Proposals();
            float each = (width - Pad * (dreams.Count + 1)) / dreams.Count, top = Header + Intro - 20f;
            for (int i = 0; i < dreams.Count; i++) AddChoice(dreams[i], new Rect(Pad + i * (each + Pad), top, each, ChoiceHeight - top - Pad));
        }

        void AddChoice(Dream dream, Rect area)
        {
            Transform card = Ui.Pane(panel, area, Tint, 28f, new Color(1f, 1f, 1f, 0.18f)).transform;
            float inside = area.width - 48f;
            Ui.Icon(card, new Rect(24f, 24f, 72f, 72f), "_rond", new Color(1f, 1f, 1f, 0.14f));
            Ui.Icon(card, new Rect(40f, 40f, 40f, 40f), dream.Icon, Edge);
            Ui.Fit(Ui.Label(card, new Rect(110f, 24f, area.width - 126f, 72f), Why(dream), Ui.Small, Edge));
            Ui.Label(card, new Rect(24f, 108f, inside, 76f), dream.Name, Ui.Body, null, TextAnchor.UpperLeft);
            Ui.Label(card, new Rect(24f, 188f, inside, 66f), dream.Pitch, Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            for (int i = 0; i < Dream.StepCount; i++)
            {
                float y = 268f + i * 72f;
                Ui.Icon(card, new Rect(24f, y + 17f, 28f, 28f), "_anneau", Edge);
                Ui.Label(card, new Rect(64f, y, inside - 40f, 62f), dream.Steps[i].Text, Ui.Small);
            }
            Ui.Button(card, new Rect(16f, area.height - Ui.Touch - 14f, area.width - 32f, Ui.Touch), "C'est mon rêve", Ui.Accent, () =>
            {
                client.Do(ActionKind.ChooseDream, dream.Id);
                Close();
            });
        }

        /// <summary>Ce qui, dans son caractère, lui souffle ce rêve.</summary>
        string Why(Dream dream)
        {
            Trait reason = world.Dreams.ReasonFor(dream);
            if (reason != null) return $"Ton côté {reason.Name.ToLowerInvariant()}";
            bool isPersona = dream.Theme == world.Persona.First || dream.Theme == world.Persona.Second;
            return isPersona ? $"Ton côté {world.Persona.Name.ToLowerInvariant()}" : "Pour changer un peu";
        }

        // ---------------------------------------------------------------- Suivre

        void DrawDream(Dream dream, Vector2 scrolled)
        {
            Dreams dreams = world.Dreams;
            float width = Mathf.Min(FollowWidth, Ui.Width - 2f * Ui.Margin), right = width - Side - 3f * Pad;
            panel = Ui.Anchored(parent, Vector2.one * 0.5f, Vector2.zero, new Vector2(width, FollowHeight), Ui.Window, "Mon rêve");
            Ui.CloseButton(panel, width, Close);

            Transform card = Ui.Pane(panel, new Rect(Pad, Pad, Side, FollowHeight - 2f * Pad), Tint, 28f, new Color(1f, 1f, 1f, 0.18f)).transform;
            Ui.Icon(card, new Rect(24f, 24f, 88f, 88f), "_rond", new Color(1f, 1f, 1f, 0.14f));
            Ui.Icon(card, new Rect(44f, 44f, 48f, 48f), dream.Icon, Edge);
            Ui.Label(card, new Rect(130f, 14f, Side - 146f, 34f), "Mon rêve", Ui.Small, Edge);
            Ui.Label(card, new Rect(130f, 46f, Side - 146f, 80f), dream.Name, Ui.Body);
            Ui.Label(card, new Rect(24f, 132f, Side - 48f, 40f), dream.Pitch, Ui.Small, Ui.Muted);
            for (int i = 0; i < Dream.StepCount; i++) AddStep(card, dream.Steps[i], dreams.DoneOf(i), dreams.IsStepDone(i), 190f + i * StepRow);
            float bottom = FollowHeight - 2f * Pad - Ui.Touch - 16f;
            if (dreams.Lived.Count > 0) Ui.Label(card, new Rect(24f, bottom - 44f, Side - 48f, 38f), dreams.Lived.Count > 1 ? $"{dreams.Lived.Count} rêves déjà réalisés" : "1 rêve déjà réalisé", Ui.Small, Ui.GoldEdge);
            Ui.Button(card, new Rect(16f, bottom, Side - 32f, Ui.Touch), "Changer de rêve", Ui.Card, () =>
            {
                isChanging = true;
                Draw();
            });

            float x = Side + 2f * Pad;
            Ui.Icon(panel, new Rect(x + 4f, 34f, 40f, 40f), "etoile", Ui.GoldEdge);
            Ui.Label(panel, new Rect(x + 56f, 14f, right - 170f, 48f), $"{dreams.Joy} de bonheur", Ui.Heading);
            Ui.Label(panel, new Rect(x + 56f, 62f, right - 170f, 38f), "Souhaits et rêves en donnent.", Ui.Small, Ui.Muted);
            float shown = FollowHeight - Header - Pad;
            perks = Ui.Scroll(panel, new Rect(x, Header, right, shown), new Vector2(right, Perk.All.Count * PerkRow));
            perks.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrolled.y, 0f, Perk.All.Count * PerkRow - shown));
            for (int i = 0; i < Perk.All.Count; i++) AddPerk(Perk.All[i], new Rect(0f, i * PerkRow, right, PerkRow - 10f));
        }

        static void AddStep(Transform card, DreamStep step, int done, bool isDone, float y)
        {
            Color color = isDone ? Ui.Gain : Edge;
            Ui.Icon(card, new Rect(24f, y + 10f, 34f, 34f), isDone ? "ok" : "_anneau", color);
            Ui.Fit(Ui.Label(card, new Rect(74f, y, Side - 98f, 54f), step.Text, Ui.Small));
            Ui.Bar(card, new Rect(74f, y + 58f, Side - 250f, 14f), done / (float)step.Target, color);
            string progress = isDone ? "Fait" : step.Target > ActiveWish.CountedUpTo ? $"{(int)(100L * done / step.Target)} %" : $"{done} sur {step.Target}";
            Ui.Label(card, new Rect(Side - 164f, y + 44f, 140f, 40f), progress, Ui.Small, isDone ? Ui.Gain : Color.white, TextAnchor.MiddleRight);
        }

        void AddPerk(Perk perk, Rect area)
        {
            string problem = world.Dreams.WhyCannotTake(perk);
            bool isMine = world.Dreams.Has(perk), isOpen = problem == null;
            Transform row = Ui.Box(perks, area, Ui.Card).transform;
            Ui.Icon(row, new Rect(18f, 27f, 40f, 40f), perk.Icon, isMine ? Ui.Gain : Color.white);
            const float button = 158f;
            Ui.Fit(Ui.Label(row, new Rect(76f, 6f, area.width - button - 96f, 42f), perk.Name, Ui.Body));
            Ui.Fit(Ui.Label(row, new Rect(76f, 48f, area.width - button - 96f, 38f), perk.Description, Ui.Small, Ui.Muted));
            var place = new Rect(area.width - button - 1f, 1f, button, area.height - 2f);
            if (isMine) Ui.Label(row, place, problem, Ui.Small, Ui.Gain, TextAnchor.MiddleCenter);
            else if (isOpen) Ui.Button(row, place, $"{perk.Price}", Ui.Accent, () => client.Do(ActionKind.TakePerk, perk.Id), Ui.Body, "etoile");
            else
            {
                Ui.Icon(row, new Rect(place.x + 26f, 33f, 28f, 28f), "etoile", Ui.Muted);
                Ui.Label(row, new Rect(place.x + 60f, 0f, button - 62f, area.height), perk.IsTreat && world.Dreams.Joy >= perk.Price ? problem : $"{perk.Price}", Ui.Small, Ui.Muted);
            }
        }
    }
}
