using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Une question de quelqu'un en service : montrer un papier, ou accepter un soin, une réparation, une peinture ou un avocat. Le joueur est libre de refuser.
    /// Elle attend que les panneaux ouverts soient fermés ; sans réponse, c'est non.
    /// </summary>
    public sealed class AskedCard
    {
        const float Width = 600f, Height = 216f, Pad = 18f, Gap = 12f, Top = -96f, Lower = -220f;
        static readonly string[] Papers = { "ta carte d'identité", "ton permis", "ta carte grise" };

        readonly OnlineClient client;
        readonly RectTransform root;
        readonly List<Asked> waiting = new List<Asked>();
        Asked shown, told;
        Text left;

        public AskedCard(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            root = Ui.Anchored(parent, new Vector2(0f, 1f), new Vector2(Ui.Margin, Top), new Vector2(Width, Height), Ui.Window, "Question");
            root.gameObject.SetActive(false);
            client.AskedReceived += asked =>
            {
                // Le serveur ne garde que la dernière question : les précédentes ne valent plus rien.
                waiting.Clear();
                waiting.Add(asked);
            };
        }

        public bool IsShown => root.gameObject.activeSelf;

        /// <param name="isCovered">Un panneau est ouvert à cet endroit.</param>
        /// <param name="isLower">Quelque chose occupe déjà le haut de l'écran.</param>
        public void Tick(bool isCovered, bool isLower)
        {
            waiting.RemoveAll(one => client.Now >= one.Until);
            Asked next = waiting.Count > 0 ? waiting[0] : null;
            bool isShown = next != null && !isCovered;
            if (root.gameObject.activeSelf != isShown) root.gameObject.SetActive(isShown);
            if (next == null) return;
            if (!isShown)
            {
                if (told == next) return;
                told = next;
                Overlay.Current?.Say($"{Protocol.FirstName(next.FromName)} te pose une question. Ferme ce panneau pour répondre.");
                return;
            }
            if (shown != next)
            {
                shown = next;
                Draw(next);
            }
            root.anchoredPosition = new Vector2(Ui.Margin, isLower ? Lower : Top);
            left.text = $"Sans réponse, c'est non. Encore {Mathf.Max(0, Mathf.CeilToInt((next.Until - client.Now) / 1000f))} s";
        }

        void Draw(Asked asked)
        {
            Ui.Clear(root);
            root.SetAsLastSibling();
            string name = Protocol.FirstName(asked.FromName);
            bool isPaid = asked.Kind != AskKind.Paper;
            string icon = "papier", words, yes = "Montrer";
            switch (asked.Kind)
            {
                case AskKind.Paper: words = $"{name} veut voir {Papers[Mathf.Clamp(asked.Value, 0, Papers.Length - 1)]}"; break;
                case AskKind.Care:
                    icon = "sante";
                    words = $"{name} propose de te soigner";
                    yes = $"Accepter le soin, {Ui.Money(asked.Value)}";
                    break;
                case AskKind.Repair:
                    icon = "voiture";
                    words = $"{name} peut réparer ta voiture";
                    yes = $"Réparer, {Ui.Money(asked.Value)}";
                    break;
                case AskKind.Paint:
                    icon = null;
                    words = $"{name} peut repeindre ta voiture";
                    yes = $"Cette couleur, {Ui.Money(Duty.PaintPrice)}";
                    break;
                default:
                    words = $"{name} veut plaider pour toi";
                    yes = $"Accepter. {Ui.Money(Duty.LawyerFee)} s'il obtient quelque chose";
                    break;
            }
            if (icon != null) Ui.Icon(root, new Rect(26f, 28f, 48f, 48f), icon, Ui.Accent);
            else
            {
                // Un anneau gris autour : une peinture blanche se voit aussi sur le panneau blanc.
                Ui.Box(root, new Rect(20f, 22f, 60f, 60f), Daylight.Muted, "_rond");
                Ui.Box(root, new Rect(23f, 25f, 54f, 54f), CarMenu.PaintOf(client.World.Garage.Car, Mathf.Max(0, asked.Value)), "_rond");
            }
            PaperCard.Shrink(Ui.Label(root, new Rect(92f, 12f, Width - 112f, 46f), words, Ui.Body));
            left = Ui.Label(root, new Rect(92f, 56f, Width - 112f, 40f), "", Ui.Small, Ui.Muted);
            float main = isPaid ? 356f : (Width - 2f * Pad - Gap) / 2f, y = Height - Ui.Touch - 16f;
            void Answer(bool isYes)
            {
                client.Do(ActionKind.AnswerAsked, asked.FromId, Duty.Reply(asked.Kind, isYes));
                waiting.Remove(asked);
            }
            Ui.Button(root, new Rect(Pad, y, main, Ui.Touch), yes, Ui.Accent, () => Answer(true), Ui.Small);
            Ui.Button(root, new Rect(Pad + main + Gap, y, Width - 2f * Pad - Gap - main, Ui.Touch), isPaid ? "Non merci" : "Refuser", Ui.Card, () => Answer(false), Ui.Small);
        }
    }
}
