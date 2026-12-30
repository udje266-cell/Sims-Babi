using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le guichet La Vague que tient le joueur. Pour un dépôt, il compte les billets et repère le faux ;
    /// pour un retrait, il compose la somme.
    /// </summary>
    public sealed class DeskScreen
    {
        const float Width = 1120f, Height = 690f, Pad = 20f, Left = 330f, Table = Width - Left - 3f * Pad, Top = 214f;
        const float NoteWidth = 138f, NoteHeight = 72f;
        const int NotesPerRow = 5;

        /// <summary>Une couleur par billet, dans l'ordre de WaveDesk.Notes.</summary>
        static readonly Color[] Colors =
        {
            new Color(0.5f, 0.36f, 0.62f), new Color(0.24f, 0.52f, 0.36f), new Color(0.24f, 0.44f, 0.66f), new Color(0.72f, 0.36f, 0.3f), new Color(0.68f, 0.5f, 0.22f)
        };
        static readonly Color Silver = new Color(0.86f, 0.89f, 0.93f);

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform panel;
        readonly List<int> given = new List<int>();
        RectTransform patience;
        DeskCustomer shown;
        string drawn = "";

        public bool IsOpen => panel.gameObject.activeSelf;

        public DeskScreen(Transform parent, OnlineClient client)
        {
            this.client = client;
            world = client.World;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(Width, Height), Ui.Window, "Guichet");
            panel.gameObject.SetActive(false);
        }

        string State => $"{client.DeskVersion} {world.Phone.Version} {world.Money}";

        public void Tick()
        {
            if (panel.gameObject.activeSelf != client.IsDeskOpen) panel.gameObject.SetActive(client.IsDeskOpen);
            if (!client.IsDeskOpen) return;
            if (shown != client.Customer)
            {
                shown = client.Customer;
                given.Clear();
                drawn = "";
            }
            if (drawn != State) Draw();
            if (patience == null) return;
            // Le bandeau raccourcit : quand il est vide, le client s'en va.
            float left = Mathf.Clamp01((client.CustomerLeavesAt - client.Now) / 45000f);
            patience.sizeDelta = new Vector2((Left - 40f) * left, patience.sizeDelta.y);
        }

        void Draw()
        {
            drawn = State;
            patience = null;
            Ui.Clear(panel);
            WaveDesk desk = world.Wave.Desk;
            Transform head = Ui.Pane(panel, new Rect(0f, 0f, Width, 92f), PhoneScreen.ColorOf("vague"), 40f, Color.clear).transform;
            Ui.Icon(head, new Rect(26f, 20f, 50f, 50f), "crabe");
            Ui.Label(head, new Rect(92f, 6f, 500f, 48f), "Mon guichet", Ui.Heading);
            Ui.Label(head, new Rect(92f, 48f, 500f, 38f), WaveDesk.Grades[desk.Grade], Ui.Small);
            Ui.Button(head, new Rect(Width - 220f, 0f, 200f, 92f), "Fermer", Color.clear, () => client.Do(ActionKind.SetDesk, "", 0), Ui.Body, "fermer");

            float tile = (Width - 2f * Pad - 36f) / 4f;
            void Tile(int index, string label, string value, Color? color = null)
            {
                Image box = Ui.Box(panel, new Rect(Pad + index * (tile + 12f), 104f, tile, 96f), Ui.Card);
                Ui.Label(box.transform, new Rect(18f, 6f, tile - 26f, 38f), label, Ui.Small, Ui.Muted);
                Ui.Label(box.transform, new Rect(18f, 42f, tile - 26f, 48f), value, 32, color);
            }
            Tile(0, "En liquide", Ui.Money(world.Money - world.DirtyMoney));
            Tile(1, "Sur La Vague", Ui.Money(world.Wave.Total));
            Tile(2, "Commission", Ui.Money(desk.Earned), Ui.Gain);
            Tile(3, "Confiance", $"{desk.Trust} %", desk.Trust < 30 ? Ui.Warning : Color.white);

            if (shown == null)
            {
                Ui.Label(panel, new Rect(Pad, Top + 130f, Width - 2f * Pad, 120f), "Le prochain client arrive…\nReste devant le kiosque.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
                return;
            }
            ShowCustomer();
            if (shown.IsDeposit) ShowDeposit();
            else ShowWithdrawal();
        }

        void ShowCustomer()
        {
            Image card = Ui.Box(panel, new Rect(Pad, Top, Left, Height - Top - Pad), Ui.Card);
            Ui.Box(card.transform, new Rect((Left - 92f) / 2f, 18f, 92f, 92f), new Color(0.33f, 0.36f, 0.46f), "_rond");
            Ui.Label(card.transform, new Rect((Left - 92f) / 2f, 18f, 92f, 92f), shown.Name.Substring(0, 1), Ui.Title, null, TextAnchor.MiddleCenter);
            Ui.Label(card.transform, new Rect(10f, 116f, Left - 20f, 46f), shown.Name, Ui.Heading, null, TextAnchor.MiddleCenter);
            Ui.Label(card.transform, new Rect(10f, 170f, Left - 20f, 40f), shown.IsDeposit ? "Je veux déposer" : "Je veux retirer", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Label(card.transform, new Rect(10f, 212f, Left - 20f, 64f), Ui.Money(shown.Amount), Ui.Title, Ui.GoldEdge, TextAnchor.MiddleCenter);
            string problem = world.Wave.Desk.WhyCannotServe(shown);
            Ui.Label(card.transform, new Rect(20f, 290f, Left - 40f, 100f), problem ?? $"Commission : {Ui.Money(world.Wave.Desk.CommissionOn(shown.Amount))}", Ui.Small, problem != null ? Ui.Warning : Ui.Gain, TextAnchor.UpperCenter);
            Ui.Box(card.transform, new Rect(20f, Height - Top - Pad - 34f, Left - 40f, 14f), Ui.Disabled);
            patience = Ui.Box(card.transform, new Rect(20f, Height - Top - Pad - 34f, Left - 40f, 14f), Ui.GoldEdge).rectTransform;
        }

        void AddNote(float x, float y, float height, int value, bool isFake, Action onClick = null)
        {
            Image note = Ui.Box(panel, new Rect(x, y, NoteWidth, height), Colors[Array.IndexOf(WaveDesk.Notes, value)]);
            if (!isFake) Ui.Box(note.transform, new Rect(18f, 0f, 8f, height), Silver).pixelsPerUnitMultiplier = 8f;
            Ui.Label(note.transform, new Rect(30f, 0f, NoteWidth - 32f, height), Ui.Money(value), Ui.Small, null, TextAnchor.MiddleCenter);
            if (onClick != null) Ui.MakeClickable(note, onClick);
        }

        void AddNotes(IReadOnlyList<int> notes, int fake)
        {
            for (int i = 0; i < notes.Count; i++)
                AddNote(2f * Pad + Left + i % NotesPerRow * (NoteWidth + 10f), Top + 44f + i / NotesPerRow * (NoteHeight + 8f), NoteHeight, notes[i], i == fake);
        }

        void AddActions(string no, Action onNo, string yes, Action onYes)
        {
            float half = (Table - 12f) / 2f, x = 2f * Pad + Left, y = Height - Pad - Ui.Touch;
            Ui.Button(panel, new Rect(x, y, half, Ui.Touch), no, Ui.Card, onNo, Ui.Body);
            Ui.Button(panel, new Rect(x + half + 12f, y, half, Ui.Touch), yes, onYes != null ? Ui.Accent : Ui.Disabled, onYes, Ui.Body);
        }

        void Hint(string text) => Ui.Label(panel, new Rect(2f * Pad + Left + 4f, Top, Table, 38f), text, Ui.Small, Ui.Muted);

        void ShowDeposit()
        {
            Hint("Compte les billets. Un vrai billet porte une bande argentée.");
            AddNotes(shown.Notes, shown.Fake);
            bool isPossible = world.Wave.Desk.WhyCannotServe(shown) == null;
            AddActions("Refuser", () => client.Do(ActionKind.RefuseCustomer), "Le compte est bon", isPossible ? () => client.Do(ActionKind.ServeCustomer) : (Action)null);
        }

        void ShowWithdrawal()
        {
            int sum = 0;
            foreach (int note in given) sum += note;
            Hint("Touche les billets à donner.");
            for (int i = 0; i < WaveDesk.Notes.Length; i++)
            {
                int note = WaveDesk.Notes[i];
                AddNote(2f * Pad + Left + i * (NoteWidth + 10f), Top + 44f, Ui.Touch, note, false, () =>
                {
                    given.Add(note);
                    Draw();
                });
            }
            Ui.Label(panel, new Rect(2f * Pad + Left, Top + 146f, Table, 72f), Ui.Money(sum), 52, null, TextAnchor.MiddleCenter);
            Ui.Label(panel, new Rect(2f * Pad + Left, Top + 214f, Table, 44f), given.Count == 0 ? "" : $"{given.Count} billet{(given.Count > 1 ? "s" : "")}", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            if (given.Count > 0)
                Ui.Button(panel, new Rect(2f * Pad + Left + (Table - 260f) / 2f, Top + 262f, 260f, Ui.Touch), "Reprendre", Ui.Card, () =>
                {
                    given.RemoveAt(given.Count - 1);
                    Draw();
                }, Ui.Body, "annuler");
            AddActions("Refuser", () => client.Do(ActionKind.RefuseCustomer), "Donner", sum > 0 ? () => client.Do(ActionKind.ServeCustomer, "", sum) : (Action)null);
        }
    }
}
