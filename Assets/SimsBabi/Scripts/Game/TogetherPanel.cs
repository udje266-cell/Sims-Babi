using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// L'histoire avec un autre joueur : le niveau d'amour, les pas qu'il ouvre, et ce que l'on peut dire ou demander.
    /// Un pas fermé dit toujours ce qui manque. S'ouvre depuis sa fiche, dans la rue comme à la maison.
    /// </summary>
    public sealed class TogetherPanel
    {
        const float Height = 700f, ShortHeight = 480f, Pad = 24f, Gap = 10f, BarTop = 166f, GridTop = 268f, RowGap = 10f, LeaveWidth = 210f;
        const int Columns = 4;
        static readonly Color Rose = new Color(0.78f, 0.14f, 0.36f);

        /// <summary>D'abord les pas, puis les mots, puis les gestes.</summary>
        static readonly CourtKind[] Cells =
        {
            CourtKind.Couple, CourtKind.Home, CourtKind.Engage, CourtKind.Marry,
            CourtKind.Compliment, CourtKind.Joke, CourtKind.Secret, CourtKind.Date,
            CourtKind.HoldHand, CourtKind.Hug, CourtKind.CheekKiss, CourtKind.Kiss,
        };

        readonly OnlineClient client;
        readonly RectTransform root, window, body;
        readonly float width = Mathf.Min(1180f, Ui.Width - 2f * Ui.Margin);

        string id = "", name = "", shownKey = "";
        bool isLeaving;
        Text status;

        public bool IsOpen => root.gameObject.activeSelf;

        public TogetherPanel(Transform parent, OnlineClient client)
        {
            this.client = client;
            root = Ui.Fill(parent, "Tous les deux");
            root.gameObject.AddComponent<Daylight>();
            // Toucher à côté ferme, sans assombrir : on garde l'autre sous les yeux.
            var around = root.gameObject.AddComponent<Image>();
            around.color = Color.clear;
            Ui.MakeClickable(around, Close);
            window = Ui.Anchored(root, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(width, Height), Ui.Window, "Feuille");
            body = Ui.Fill(window, "Contenu");
            Ui.CloseButton(window, width, Close);
            root.gameObject.SetActive(false);
        }

        public void Open(string friendId, string friendName)
        {
            id = friendId;
            name = Protocol.FirstName(friendName);
            isLeaving = false;
            shownKey = "";
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            Tick();
        }

        public void Close() => root.gameObject.SetActive(false);

        double GameNow => SharedTime.At(DateTimeOffset.FromUnixTimeMilliseconds(client.Now).UtcDateTime);

        public void Tick()
        {
            if (!IsOpen) return;
            if (!client.MayCourt(id) || client.IsDriving)
            {
                Close();
                return;
            }
            double now = GameNow;
            int day = (int)(now / GameClock.MinutesPerDay) + 1;
            float hour = (float)(now % GameClock.MinutesPerDay / 60.0);
            RomanceView romance = client.RomanceWith(id);
            string key = $"{client.RomancesVersion} {day} {(int)hour} {isLeaving} {IsNear} {IsTaken(romance)}";
            if (key != shownKey)
            {
                shownKey = key;
                Build(romance, day, hour);
            }
            if (status != null) status.text = Status(romance, day, now);
        }

        /// <summary>Le serveur mesure la distance ; ici, on sait seulement si l'autre est au même endroit.</summary>
        bool IsNear => client.IsVisiting || !client.IsInStreet || client.Players.ContainsKey(id);

        bool IsTaken(RomanceView romance) => !romance.IsCouple && (client.World.Love.Partner != null || client.World.Love.IsTaken);

        string Status(RomanceView romance, int day, double now)
        {
            if (romance.DateEndsAt > 0) return $"Tête-à-tête en cours, encore {Mathf.Max(0, Mathf.CeilToInt((romance.DateEndsAt - client.Now) / 1000f))} s. Restez ensemble.";
            if (romance.Stage != LoveStage.Engaged) return romance.LabelAt(day);
            // Une minute réelle vaut vingt-quatre minutes de jeu.
            int minutes = Mathf.CeilToInt((float)(romance.MinutesToWedding(now) / 24.0));
            string wait = minutes >= 60 ? $"{minutes / 60} h {minutes % 60:00}" : $"{minutes} min";
            return minutes == 0 ? "C'est samedi : vous pouvez vous marier" : $"Fiançailles. Mariage possible dans {wait}, en temps réel";
        }

        void Build(RomanceView romance, int day, float hour)
        {
            Ui.Clear(body);
            float inside = width - 2f * Pad;
            window.sizeDelta = new Vector2(width, isLeaving || !romance.IsStarted ? ShortHeight : Height);
            Ui.Fit(Ui.Label(body, new Rect(Pad + 4f, 16f, inside - Ui.Touch - LeaveWidth - 50f, 58f), $"{name} et toi", Ui.Title));
            status = Ui.Label(body, new Rect(Pad + 4f, 76f, inside - Ui.Touch - LeaveWidth - 50f, 42f), "", Ui.Small, Ui.Muted);
            Ui.Fit(status);
            if (isLeaving)
            {
                BuildLeaving(romance, inside);
                return;
            }
            bool isTaken = IsTaken(romance);
            if (!romance.IsStarted)
            {
                string why = romance.WhyCannot(CourtKind.Confess, day, hour, isTaken);
                string words = romance.IsCooling(day) ? "Laissez passer un peu de temps. Vous restez amis."
                    : romance.IsClosed ? $"Tu ne reçois plus ses questions. Si tu poses la tienne, {name} pourra de nouveau t'en poser."
                    : $"{name} sera la seule personne à voir ta question, et peut dire non. Si c'est réciproque, une jauge d'amour s'ouvre : elle monte avec vos mots, vos gestes et vos tête-à-tête.";
                Ui.Label(body, new Rect(Pad + 4f, 150f, inside - 8f, 180f), words, Ui.Body, null, TextAnchor.UpperLeft);
                Cell(new Rect(Pad, ShortHeight - Pad - 124f, inside, 124f), CourtAct.All[(int)CourtKind.Confess], why, true);
                return;
            }

            // La jauge, et les niveaux qui ouvrent chaque pas.
            Ui.Label(body, new Rect(Pad + 4f, BarTop - 44f, 400f, 38f), $"Amour {Mathf.FloorToInt(romance.Heart)} sur 100", Ui.Small);
            Ui.Bar(body, new Rect(Pad, BarTop, inside, 26f), romance.Heart / Love.Max, Rose);
            foreach (CourtKind kind in new[] { CourtKind.Couple, CourtKind.Home, CourtKind.Engage })
            {
                CourtAct step = CourtAct.All[(int)kind];
                float x = Pad + inside * step.From / Love.Max;
                Ui.Box(body, new Rect(x - 2f, BarTop - 6f, 4f, 38f), Daylight.Ink);
                Ui.Label(body, new Rect(x - 130f, BarTop + 34f, 260f, 36f), $"{step.From:0} {(kind == CourtKind.Couple ? "Couple" : kind == CourtKind.Home ? "Vie à deux" : "Fiançailles")}", Ui.Small, romance.Heart >= step.From ? (Color?)null : Ui.Muted, TextAnchor.MiddleCenter);
            }

            float wide = (inside - (Columns - 1) * Gap) / Columns, high = (Height - GridTop - Pad - 2f * RowGap) / 3f;
            for (int i = 0; i < Cells.Length; i++)
            {
                var area = new Rect(Pad + i % Columns * (wide + Gap), GridTop + i / Columns * (high + RowGap), wide, high);
                Cell(area, CourtAct.All[(int)Cells[i]], romance.WhyCannot(Cells[i], day, hour, isTaken), i < Columns, IsDone(romance, Cells[i]));
            }
            Ui.Button(body, new Rect(width - Pad - Ui.Touch - 24f - LeaveWidth, 20f, LeaveWidth, 72f), romance.IsCouple ? "Rompre" : "En rester là", Ui.Card, () => isLeaving = true, Ui.Small);
        }

        static bool IsDone(RomanceView romance, CourtKind kind) =>
            kind == CourtKind.Couple ? romance.IsCouple : kind == CourtKind.Home ? romance.IsHome : kind == CourtKind.Engage ? romance.Stage > LoveStage.Couple : kind == CourtKind.Marry && romance.Stage == LoveStage.Married;

        /// <param name="isStep">Un des grands pas : bleu quand il s'ouvre.</param>
        /// <param name="isDone">Ce pas est déjà franchi.</param>
        void Cell(Rect area, CourtAct act, string why, bool isStep, bool isDone = false)
        {
            bool isOpen = why == null && IsNear;
            if (why == null && !IsNear) why = $"Rejoins {name} d'abord";
            Color back = !isOpen ? Ui.Disabled : isStep ? Ui.Accent : Ui.Card;
            Action onClick = null;
            if (isOpen) onClick = () =>
            {
                client.Do(ActionKind.Court, id, (int)act.Kind);
                // On veut voir la suite : la réponse, ou le geste.
                if (act.IsAsked) Close();
            };
            Image cell = Ui.Button(body, area, null, back, onClick);
            Color? ink = !isOpen ? Ui.Muted : isStep ? Color.white : (Color?)null;
            Color tint = !isOpen ? Daylight.Muted : isStep ? Color.white : Daylight.Ink;
            float top = why != null ? 14f : (area.height - 44f) / 2f;
            Ui.Icon(cell.transform, new Rect(18f, top + 5f, 34f, 34f), isDone ? "ok" : isStep && why != null ? "cadenas" : act.Icon, tint);
            Ui.Fit(Ui.Label(cell.transform, new Rect(62f, top, area.width - 74f, 44f), act.Label, Ui.Body, ink));
            if (why != null) Ui.Fit(Ui.Label(cell.transform, new Rect(18f, top + 44f, area.width - 30f, area.height - top - 50f), why, Ui.Small, Ui.Muted, TextAnchor.UpperLeft));
        }

        void BuildLeaving(RomanceView romance, float inside)
        {
            string words = romance.IsCouple
                ? $"{name} l'apprendra tout de suite, sans avoir à être d'accord. Vous restez amis, chacun garde son argent et ses biens. Il faudra {Love.CoolDays} jours de jeu avant de pouvoir recommencer."
                : $"La jauge retombe à zéro et vous restez amis. Il faudra {Love.CoolDays} jours de jeu avant de pouvoir recommencer.";
            if (romance.IsHome) words += " Vous n'habiterez plus ensemble.";
            Ui.Label(body, new Rect(Pad + 4f, 160f, inside - 8f, 260f), words, Ui.Body, null, TextAnchor.UpperLeft);
            float half = (inside - Gap) / 2f, y = ShortHeight - Pad - Ui.Touch;
            Ui.Button(body, new Rect(Pad, y, half, Ui.Touch), "Non", Ui.Card, () => isLeaving = false);
            Ui.Button(body, new Rect(Pad + half + Gap, y, half, Ui.Touch), romance.IsCouple ? "Oui, rompre" : "Oui, en rester là", Ui.Red, () =>
            {
                client.Do(ActionKind.LeaveLove, id);
                Close();
            });
        }
    }
}
