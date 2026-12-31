using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les questions d'un cours, comme à l'examen du permis. S'ouvre seule quand le personnage part à l'université, et se rouvre depuis « Études ».
    /// Après chaque réponse, la bonne s'affiche un instant : on apprend de ses erreurs. Le serveur juge.
    /// </summary>
    public sealed class LessonScreen
    {
        const float Width = 1060f, Pad = 20f, Header = 96f, Row = Ui.Touch + 14f, TextHeight = 96f, FooterHeight = 52f;

        /// <summary>Temps pour lire la bonne réponse : plus long quand on s'est trompé.</summary>
        const float RightPause = 1.1f, WrongPause = 3f;

        readonly OnlineClient client;
        readonly LessonQuiz quiz;
        readonly World world;
        readonly RectTransform panel;
        readonly Image[] rows = new Image[LessonQuestion.Choices];
        Text footer;
        int asked, shuffle, count;
        /// <summary>Choix touché, ou -1 tant que rien n'est répondu.</summary>
        int chosen = -1;
        float wait;
        /// <summary>Erreurs, celle qui vient d'être faite comprise ; et le personnage était déjà rentré.</summary>
        int mistakes;
        bool isBack;
        bool wasOpen, wasAttended;
        /// <summary>Le bilan du cours est affiché.</summary>
        bool isDone;

        public bool IsOpen => panel.gameObject.activeSelf;

        public LessonScreen(Transform parent, OnlineClient client)
        {
            this.client = client;
            world = client.World;
            quiz = world.Quiz;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, Header + TextHeight + 3f * Row + FooterHeight + Pad), Ui.Window, "Cours");
            panel.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (!quiz.IsOpen) return;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        public void Close() => panel.gameObject.SetActive(false);

        /// <param name="isFree">Rien d'autre d'ouvert : la fenêtre peut venir seule.</param>
        public void Tick(bool isFree)
        {
            // Au départ, puis au retour s'il reste des questions.
            if (quiz.IsOpen && isFree && !IsOpen && (!wasOpen || quiz.IsAttended && !wasAttended))
            {
                wasOpen = true;
                wasAttended = quiz.IsAttended;
                Open();
            }
            if (!quiz.IsOpen) wasOpen = wasAttended = false;
            if (!IsOpen || isDone) return;
            if (chosen < 0)
            {
                // Répondu depuis un autre appareil, ou cours annulé.
                if (!quiz.IsOpen) Close();
                else if (quiz.Step != asked) Draw();
                return;
            }
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            if (quiz.IsOpen && quiz.Step != asked) Draw();
            else if (!quiz.IsOpen) DrawResult();
        }

        void Head(string title, string note)
        {
            Ui.Clear(panel);
            Ui.Icon(panel, new Rect(26f, 22f, 52f, 52f), "etudes", Ui.Accent);
            Ui.Fit(Ui.Label(panel, new Rect(96f, 8f, Width - 230f, 46f), title, Ui.Heading));
            Ui.Label(panel, new Rect(96f, 52f, Width - 230f, 36f), note, Ui.Small, Ui.Muted);
            Ui.CloseButton(panel, Width, Close);
        }

        void Draw()
        {
            isDone = false;
            chosen = -1;
            asked = quiz.Step;
            shuffle = quiz.Shuffle;
            count = quiz.Count;
            isBack = quiz.IsAttended;
            LessonQuestion question = quiz.Question;
            string course = quiz.IsFinal ? "Examen final" : $"Cours {world.LessonsDone + 1} sur {world.Study.Lessons}";
            Head($"{course} · {world.Study.Name}, {world.StudyField.Name}", $"Question {asked} sur {count}");
            Ui.Label(panel, new Rect(30f, Header, Width - 60f, TextHeight), question.Text, 32);
            for (int i = 0; i < rows.Length; i++)
            {
                int choice = i;
                rows[i] = Ui.Button(panel, new Rect(Pad, Header + TextHeight + i * Row, Width - 2f * Pad, Ui.Touch), question.Answer(i, shuffle), Ui.Card, () => Choose(choice), Ui.Body);
            }
            footer = Ui.Label(panel, new Rect(30f, Header + TextHeight + 3f * Row, Width - 60f, FooterHeight),
                quiz.Mistakes == 0 ? "Une erreur permise." : "Plus d'erreur permise.", Ui.Small, quiz.Mistakes == 0 ? Ui.Muted : Ui.Warning);
        }

        void Choose(int choice)
        {
            if (chosen >= 0) return;
            chosen = choice;
            int right = LessonQuestion.RightChoice(shuffle);
            bool isRight = choice == right;
            wait = isRight ? RightPause : WrongPause;
            mistakes = quiz.Mistakes + (isRight ? 0 : 1);
            Mark(rows[right], "ok", Ui.Gain);
            if (!isRight) Mark(rows[choice], "fermer", Ui.Warning);
            footer.text = isRight ? "Bonne réponse." : "Raté. La bonne réponse est marquée.";
            footer.color = Daylight.Writing(panel, isRight ? Ui.Gain : Ui.Warning);
            client.Do(ActionKind.AnswerLesson, "", asked * 4 + choice);
        }

        static void Mark(Image row, string icon, Color tint)
        {
            Ui.Icon(row.transform, new Rect(24f, (Ui.Touch - 40f) / 2f, 40f, 40f), icon, tint);
            foreach (Text text in row.GetComponentsInChildren<Text>(true)) text.color = Daylight.Writing(row.transform, tint);
        }

        void DrawResult()
        {
            isDone = true;
            bool isPassed = mistakes <= LessonQuiz.MaxMistakes;
            Head(isPassed ? "Cours réussi" : "Cours raté", world.Study != null ? $"{world.Study.Name}, {world.StudyField.Name}" : "Université");
            Ui.Label(panel, new Rect(30f, Header, Width - 60f, TextHeight + Row),
                !isPassed ? "Plus d'une erreur : ce cours ne compte pas. Tu pourras y retourner, avec d'autres questions."
                : isBack ? "Il compte pour ton diplôme. Le prochain sera un peu plus dur." : "Il comptera dès la fin du cours. Le prochain sera un peu plus dur.", Ui.Body, Ui.Muted, TextAnchor.UpperLeft);
            Ui.Button(panel, new Rect(Pad, Header + TextHeight + 2f * Row, Width - 2f * Pad, Ui.Touch), "Continuer", Ui.Accent, Close, Ui.Body);
        }
    }
}
