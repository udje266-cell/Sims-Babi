using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// La question d'un ami : sortir ensemble, un câlin, se marier. Le joueur répond oui, pas aujourd'hui, ou ne veut plus de ses questions.
    /// Elle attend que les panneaux ouverts soient fermés ; sans réponse, c'est non.
    /// </summary>
    public sealed class CourtCard
    {
        const float Width = 640f, Height = 344f, Pad = 18f, Gap = 12f, Top = -96f, Lower = -324f;

        readonly OnlineClient client;
        readonly RectTransform root;
        CourtAsked asked, shown, told;
        Text left;

        public CourtCard(Transform parent, OnlineClient client)
        {
            this.client = client;
            // La maison n'est pas encore en style Clair : la carte l'apporte avec elle.
            RectTransform light = Ui.Fill(parent, "Question d'un ami");
            light.gameObject.AddComponent<Daylight>();
            root = Ui.Anchored(light, new Vector2(0f, 1f), new Vector2(Ui.Margin, Top), new Vector2(Width, Height), Ui.Window, "Carte");
            root.gameObject.SetActive(false);
            // Une question sans temps restant annule la précédente.
            client.CourtReceived += question => asked = question;
        }

        /// <param name="isCovered">Un panneau est ouvert à cet endroit.</param>
        /// <param name="isLower">Quelque chose occupe déjà le haut de l'écran.</param>
        public void Tick(bool isCovered, bool isLower)
        {
            if (asked != null && client.Now >= asked.Until) asked = null;
            bool isShown = asked != null && !isCovered;
            if (root.gameObject.activeSelf != isShown) root.gameObject.SetActive(isShown);
            if (asked == null) return;
            if (!isShown)
            {
                if (told == asked) return;
                told = asked;
                Overlay.Current?.Say($"{Protocol.FirstName(asked.FromName)} te pose une question. Ferme ce panneau pour répondre.");
                return;
            }
            if (shown != asked) Draw();
            root.anchoredPosition = new Vector2(Ui.Margin, isLower ? Lower : Top);
            left.text = $"Sans réponse, c'est non. Encore {Mathf.Max(0, Mathf.CeilToInt((asked.Until - client.Now) / 1000f))} s";
        }

        void Draw()
        {
            shown = asked;
            Ui.Clear(root);
            root.parent.SetAsLastSibling();
            CourtAct act = CourtAct.All[(int)asked.Kind];
            const float inside = Width - 2f * Pad, half = (inside - Gap) / 2f;
            Ui.Icon(root, new Rect(26f, 28f, 48f, 48f), act.Icon, Ui.Accent);
            string words = $"{Protocol.FirstName(asked.FromName)} {act.Told}";
            if (act.Kind == CourtKind.Home) words += $", loyer partagé : {Ui.Money(asked.Share)} par mois";
            Ui.Fit(Ui.Label(root, new Rect(92f, 10f, Width - 116f, 76f), words, Ui.Body));
            left = Ui.Label(root, new Rect(92f, 84f, Width - 112f, 40f), "", Ui.Small, Ui.Muted);
            const float first = Height - 2f * Ui.Touch - Gap - 16f;
            Ui.Button(root, new Rect(Pad, first, half, Ui.Touch), "Oui", Ui.Accent, () => Answer(1), Ui.Body, "ok");
            Ui.Button(root, new Rect(Pad + half + Gap, first, half, Ui.Touch), act.Gesture != null ? "Pas maintenant" : "Pas aujourd'hui", Ui.Card, () => Answer(0));
            Ui.Button(root, new Rect(Pad, first + Ui.Touch + Gap, inside, Ui.Touch), "Ne plus recevoir ses questions", Ui.Card, () => Answer(2), Ui.Small);
        }

        void Answer(int answer)
        {
            client.Do(ActionKind.AnswerCourt, asked.FromId, (int)asked.Kind * 4 + answer);
            asked = null;
            root.gameObject.SetActive(false);
        }
    }
}
