using System;
using System.Globalization;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La date de naissance du joueur, demandée une fois, par-dessus tout le reste. Le serveur n'en garde pas la date ; ici, elle s'oublie en fermant.</summary>
    public sealed class BirthScreen
    {
        const float Width = 860f, Height = 520f, Pad = 44f, Inside = Width - 2f * Pad, Half = (Inside - 16f) / 2f;
        static readonly string[] Months = { "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre" };

        readonly RectTransform root;
        readonly OnlineClient client;
        readonly string[] typed = { "", "", "" };
        GameObject shown;
        Text problem;

        public BirthScreen(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            root = Ui.Fill(parent, "Naissance");
            root.gameObject.AddComponent<Daylight>();
            // Sous les messages et l'état de la connexion.
            root.SetAsFirstSibling();
        }

        public bool IsOpen => shown != null;

        public void Tick()
        {
            bool isAsked = client.AsksBirth && !client.IsWaitingFor(ActionKind.TellBirth);
            if (isAsked == IsOpen) return;
            if (isAsked) Ask();
            else Close();
        }

        void Close()
        {
            if (shown != null) UnityEngine.Object.Destroy(shown);
            shown = null;
            problem = null;
        }

        RectTransform Panel(string title, string line)
        {
            Close();
            RectTransform veil = Ui.Fill(root, "Voile");
            shown = veil.gameObject;
            // Rien de ce qui est derrière ne se touche.
            veil.gameObject.AddComponent<Image>().color = Ui.Veil;
            RectTransform panel = Ui.Anchored(veil, Vector2.one * 0.5f, Vector2.zero, new Vector2(Width, Height), Ui.Window, "Date");
            Ui.Label(panel, new Rect(Pad, 30f, Inside, 64f), title, Ui.Title);
            Ui.Label(panel, new Rect(Pad, 96f, Inside, 44f), line, Ui.Small, Ui.Muted);
            return panel;
        }

        void Ask()
        {
            RectTransform panel = Panel("Ta date de naissance", "La tienne, pas celle de ton personnage.");
            string[] names = { "Jour", "Mois", "Année" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                float width = i == 2 ? 292f : 224f, x = Pad + i * 240f;
                Ui.Label(panel, new Rect(x, 164f, width, 40f), names[i], Ui.Small, Ui.Muted);
                Image box = Ui.Box(panel, new Rect(x, 208f, width, Ui.Touch), Ui.Card);
                box.raycastTarget = true;
                var field = box.gameObject.AddComponent<InputField>();
                field.textComponent = Ui.Label(box.transform, new Rect(24f, 0f, width - 48f, Ui.Touch), "", 36);
                field.contentType = InputField.ContentType.IntegerNumber;
                field.characterLimit = i == 2 ? 4 : 2;
                field.text = typed[i];
                field.onValueChanged.AddListener(text => typed[index] = text);
            }
            problem = Ui.Label(panel, new Rect(Pad, 312f, Inside, 44f), "", Ui.Small, Ui.Warning);
            Ui.Button(panel, new Rect(Pad, Height - Ui.Touch - 34f, Half, Ui.Touch), "Ne pas répondre", Ui.Card, () => Confirm(null));
            Ui.Button(panel, new Rect(Pad + Half + 16f, Height - Ui.Touch - 34f, Half, Ui.Touch), "Continuer", Ui.Accent, Check, Ui.Body, "ok");
        }

        void Check()
        {
            bool isDate = DateTime.TryParseExact($"{typed[0].PadLeft(2, '0')}/{typed[1].PadLeft(2, '0')}/{typed[2]}", "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime birth);
            if (isDate && birth <= DateTime.UtcNow && birth.Year > 1900) Confirm(birth);
            else problem.text = "Cette date n'existe pas. L'année s'écrit avec quatre chiffres.";
        }

        /// <summary>On ne peut pas revenir sur sa réponse : on la relit avant de l'envoyer.</summary>
        void Confirm(DateTime? birth)
        {
            RectTransform panel = Panel(birth == null ? "Ne pas répondre ?" : "C'est bien ça ?", "Tu ne pourras plus changer ta réponse.");
            string text = birth is DateTime date ? $"{(date.Day == 1 ? "1er" : date.Day.ToString())} {Months[date.Month - 1]} {date.Year}" : "Sans réponse, tu joueras dans la ville où l'on parle avec des phrases toutes faites, sans voix ni messages. Tes amis de l'autre ville seront perdus.";
            Ui.Label(panel, new Rect(Pad, 160f, Inside, 190f), text, birth == null ? Ui.Body : Ui.Title, null, TextAnchor.MiddleCenter);
            Ui.Button(panel, new Rect(Pad, Height - Ui.Touch - 34f, Half, Ui.Touch), "Retour", Ui.Card, Ask, Ui.Body, "precedent");
            Ui.Button(panel, new Rect(Pad + Half + 16f, Height - Ui.Touch - 34f, Half, Ui.Touch), "Confirmer", Ui.Accent, () =>
            {
                client.Do(ActionKind.TellBirth, "", birth is DateTime day ? day.Year * 10000 + day.Month * 100 + day.Day : 0);
                for (int i = 0; i < typed.Length; i++) typed[i] = "";
                Close();
            }, Ui.Body, "ok");
        }
    }
}
