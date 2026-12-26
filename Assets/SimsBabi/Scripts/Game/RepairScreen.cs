using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Un appareil en panne : réparer soi-même ou payer un technicien. Réparer, c'est rebrancher chaque fil
    /// sur la borne de sa couleur avant la fin du temps ; un faux contact coûte cher.
    /// </summary>
    public sealed class RepairScreen
    {
        const float Width = 900f, Height = 690f, Pad = 24f, Inside = Width - 2f * Pad;
        const float Row = 118f, FirstRow = 142f, Plug = 190f, PlugHeight = 100f, Gap = Inside - 2f * Plug;
        const int Wires = 4, Mistake = 25;
        const float Seconds = 13f, SecondsPerLevel = 0.8f;

        static readonly Color[] Colors = { new Color(0.86f, 0.24f, 0.22f), new Color(0.2f, 0.5f, 0.86f), new Color(0.95f, 0.77f, 0.2f), new Color(0.42f, 0.76f, 0.35f) };
        static readonly string[] Names = { "Rouge", "Bleu", "Jaune", "Vert" };

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform panel;
        readonly List<int> right = new List<int>();
        readonly bool[] isJoined = new bool[Wires];
        Furniture item;
        RectTransform clock;
        int version, held = -1, score;
        float left, total;
        bool isPlaying;

        public bool IsOpen => panel.gameObject.activeSelf;

        public RepairScreen(Transform parent, OnlineClient client)
        {
            this.client = client;
            world = client.World;
            version = client.PastimeVersion;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(Width, Height), Ui.Window, "Panne");
            panel.gameObject.SetActive(false);
        }

        public void Open(Furniture broken)
        {
            item = broken;
            isPlaying = false;
            panel.gameObject.SetActive(true);
            DrawChoice();
        }

        void Close()
        {
            if (isPlaying) client.Do(ActionKind.FinishRepair, "", 0);
            isPlaying = false;
            panel.gameObject.SetActive(false);
        }

        public void Tick()
        {
            if (!IsOpen) return;
            if (version != client.PastimeVersion)
            {
                version = client.PastimeVersion;
                if (client.Pastime == PastimeKind.Repair) Begin();
            }
            if (!isPlaying)
            {
                // Le technicien est passé.
                if (!item.IsBroken) Close();
                return;
            }
            left -= Time.deltaTime;
            clock.sizeDelta = new Vector2(Inside * Mathf.Clamp01(left / total), clock.sizeDelta.y);
            if (left <= 0f) Finish(0);
        }

        void DrawHeader(string note)
        {
            Ui.Clear(panel);
            Ui.Pane(panel, new Rect(0f, 0f, Width, 92f), Ui.Accent, 40f, Color.clear);
            Ui.Icon(panel, new Rect(26f, 20f, 50f, 50f), "energie");
            Ui.Label(panel, new Rect(92f, 6f, 560f, 48f), item.Definition.Name, Ui.Heading);
            Ui.Label(panel, new Rect(92f, 48f, 560f, 38f), note, Ui.Small);
            Ui.Button(panel, new Rect(Width - 220f, 0f, 200f, 92f), "Fermer", Color.clear, Close, Ui.Body, "fermer");
        }

        void DrawChoice()
        {
            DrawHeader("En panne");
            int place = Protocol.Encode(item.Origin);
            Ui.Picture(panel, new Rect(Width / 2f - 110f, 104f, 220f, 220f), item.Definition.Id);
            Ui.Label(panel, new Rect(Pad, 330f, Inside, 90f), "Répare toi-même : rebranche chaque fil sur sa couleur. Si tu rates, tu prends le jus et les pièces sont perdues.",
                Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            Ui.Button(panel, new Rect(Pad, 440f, Inside, 104f), $"Réparer, pièces {Ui.Money(Repairs.PartsPrice(item))}", Ui.Accent, () => client.Do(ActionKind.StartRepair, "", place), Ui.Body, "energie");
            Ui.Button(panel, new Rect(Pad, 562f, Inside, 104f), $"Appeler un technicien, {Ui.Money(Repairs.TechnicianPrice(item))}", Ui.Card, () => client.Do(ActionKind.CallTechnician, "", place), Ui.Body, "telephone");
        }

        void Begin()
        {
            isPlaying = true;
            held = -1;
            score = 100;
            total = left = Seconds + SecondsPerLevel * world.Skills.Level(Skill.Repair);
            right.Clear();
            for (int i = 0; i < Wires; i++)
            {
                isJoined[i] = false;
                right.Insert(Random.Range(0, right.Count + 1), i);
            }
            Draw();
        }

        void Draw()
        {
            DrawHeader($"Réparation, niveau {world.Skills.Level(Skill.Repair)}");
            Ui.Box(panel, new Rect(Pad, 108f, Inside, 18f), Ui.Card);
            clock = Ui.Box(panel, new Rect(Pad, 108f, Inside * Mathf.Clamp01(left / total), 18f), Ui.Accent).rectTransform;
            for (int i = 0; i < Wires; i++)
            {
                int wire = i, port = i;
                Rect start = new Rect(Pad, FirstRow + i * Row, Plug, PlugHeight), end = new Rect(Width - Pad - Plug, FirstRow + i * Row, Plug, PlugHeight);
                Image plug = AddPlug(start, wire, held == wire), socket = AddPlug(end, right[port], false);
                if (!isJoined[wire]) Ui.MakeClickable(plug, () => Take(wire));
                if (!isJoined[right[port]]) Ui.MakeClickable(socket, () => Join(port));
                if (isJoined[i]) AddWire(i, right.IndexOf(i));
            }
            string advice = held < 0 ? "Prends un fil à gauche" : $"Branche le {Names[held].ToLowerInvariant()}";
            Ui.Label(panel, new Rect(Pad, 620f, Inside, 48f), advice, Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
        }

        Image AddPlug(Rect area, int color, bool isHeld)
        {
            Image plug = Ui.Box(panel, area, Colors[color]);
            // Le nom aide ceux qui distinguent mal les couleurs.
            Ui.Label(plug.transform, new Rect(0f, 0f, area.width, area.height), Names[color], Ui.Body, Ui.On(Colors[color]), TextAnchor.MiddleCenter);
            if (isHeld) Ui.Outline(panel, area, Color.white);
            return plug;
        }

        void AddWire(int from, int to)
        {
            float drop = (to - from) * Row, length = Mathf.Sqrt(Gap * Gap + drop * drop);
            float middleY = FirstRow + PlugHeight / 2f + (from + to) / 2f * Row;
            Image line = Ui.Box(panel, new Rect(Width / 2f - length / 2f, middleY - 9f, length, 18f), Colors[from]);
            // Bouts ronds : les coins du cadre, ramenés à la moitié de l'épaisseur.
            line.pixelsPerUnitMultiplier = 96f / 18f;
            RectTransform wire = line.rectTransform;
            // On tourne le fil autour de son milieu, pas de son coin.
            wire.pivot = new Vector2(0.5f, 0.5f);
            wire.anchoredPosition = new Vector2(Width / 2f, -middleY);
            wire.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(drop, Gap) * Mathf.Rad2Deg);
        }

        void Take(int wire)
        {
            held = wire;
            Draw();
        }

        void Join(int port)
        {
            if (held < 0) return;
            if (right[port] == held) isJoined[held] = true;
            else score = Mathf.Max(0, score - Mistake);
            held = -1;
            foreach (bool joined in isJoined)
                if (!joined)
                {
                    Draw();
                    return;
                }
            Finish(score);
        }

        void Finish(int result)
        {
            client.Do(ActionKind.FinishRepair, "", result);
            isPlaying = false;
            panel.gameObject.SetActive(false);
        }
    }
}
