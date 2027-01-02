using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Au travail en personne : en haut, l'étape à faire se lit quelques secondes, puis se range en une pastille que l'on touche pour la relire ; dans le lieu, un repère et un trait au sol jusqu'à l'endroit ;
    /// à la fin d'une mission, une question sur le métier. Dans la rue, un bouton pour aller au travail ; celui de la tenue est rangé dans le menu.
    /// Le serveur choisit les missions et compte la prime.
    /// </summary>
    public sealed class ShiftHud
    {
        const float Width = 700f, Height = 156f, TopOffset = -96f, PillBottom = DutyHud.PillBottom, PillWidth = 330f, NearMeters = 2f, MarkHeight = 2.4f, PathSeconds = 0.5f;
        const float WorkPillBottom = PillBottom + 2f * (Ui.Touch + 12f);

        /// <summary>La consigne reste ouverte le temps de la lire, puis la rue se voit de nouveau.</summary>
        const float ReadSeconds = 5f, AgainSeconds = 10f, FoldWidth = 400f, FoldHeight = 64f;

        readonly OnlineClient client;
        readonly RectTransform root, panel, fold, pill, workPill, mark;
        readonly Text title, detail, footer, foldText, pillText, workText;
        readonly Image icon, foldIcon, markIcon;
        readonly Image[] steps = new Image[WorkMission.StepsPerMission];
        GameObject question;
        WorkMission asked;
        MapPoint[] line;
        WorkTask lineTask;
        float nextPath, openUntil;
        bool isQuestionAway;
        (WorkMission Mission, int Done) told;

        /// <summary>Le métier et l'échelon vus la dernière fois : au suivant, on fête la promotion.</summary>
        (Job Job, int Level) rank;

        public ShiftHud(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            root = parent;
            mark = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(68f, 68f), "Repère de tâche");
            mark.pivot = new Vector2(0.5f, 0f);
            mark.GetComponent<Graphic>().raycastTarget = false;
            markIcon = Ui.Icon(mark, new Rect(15f, 15f, 38f, 38f), "travail", Ui.Accent);
            mark.gameObject.SetActive(false);
            panel = Ui.Anchored(parent, new Vector2(0.5f, 1f), new Vector2(0f, TopOffset), new Vector2(Width, Height), Ui.Panel, "Poste");
            Ui.MakeClickable(panel.GetComponent<Graphic>(), () => openUntil = 0f);
            icon = Ui.Icon(panel, new Rect(26f, 24f, 52f, 52f), "travail", Ui.Accent);
            title = PaperCard.Shrink(Ui.Label(panel, new Rect(98f, 10f, Width - 122f, 38f), "", Ui.Small, Ui.Muted));
            detail = PaperCard.Shrink(Ui.Label(panel, new Rect(98f, 46f, Width - 122f, 56f), "", Ui.Body));
            for (int i = 0; i < steps.Length; i++) steps[i] = Ui.Box(panel, new Rect(28f + i * 30f, 114f, 18f, 18f), Ui.Card, "_rond");
            footer = PaperCard.Shrink(Ui.Label(panel, new Rect(160f, 104f, Width - 184f, 38f), "", Ui.Small, Ui.Muted, TextAnchor.MiddleRight));
            panel.gameObject.SetActive(false);
            fold = Ui.Capsule(parent, new Vector2(0.5f, 1f), new Vector2(0f, TopOffset), new Vector2(FoldWidth, FoldHeight), "Poste, rangé");
            foldIcon = Ui.Icon(fold, new Rect(20f, 14f, 36f, 36f), "travail", Ui.Accent);
            foldText = PaperCard.Shrink(Ui.Label(fold, new Rect(70f, 0f, FoldWidth - 90f, FoldHeight), "", Ui.Small));
            Ui.MakeClickable(Ui.Box(fold, new Rect(0f, -14f, FoldWidth, Ui.Touch), Color.clear), () =>
            {
                isQuestionAway = false;
                openUntil = Time.time + AgainSeconds;
            });
            fold.gameObject.SetActive(false);
            pill = DutyHud.Pill(parent, PillBottom, PillWidth, 0f, "vetement", () => client.Do(ActionKind.WearUniform, "", client.MyShift.WearsUniform ? 0 : 1), out pillText, out _);
            workPill = DutyHud.Pill(parent, WorkPillBottom, PillWidth, 0f, "travail", () => client.Do(ActionKind.GoToWork), out workText, out _);
        }

        /// <summary>Ce qui est déjà écrit, pour ne rien refaire à chaque image.</summary>
        ShiftState shown;
        int shownMeters, shownDone;
        WorkMission shownMission;
        bool wasAsked;

        static void Show(Component item, bool isShown)
        {
            if (item.gameObject.activeSelf != isShown) item.gameObject.SetActive(isShown);
        }

        /// <param name="isOnFoot">Dans la rue ou dans un bâtiment, à pied, rien d'ouvert.</param>
        /// <param name="isMenuOpen">Le menu de la rue est ouvert : la tenue s'y range, pour ne pas gêner en marchant.</param>
        public void Tick(bool isOnFoot, bool isMenuOpen, Camera view, float labelScale)
        {
            WatchGrade();
            ShiftState shift = client.MyShift;
            Job job = client.World?.Job;
            // Les métiers de service ont déjà leur bouton de service, qui met la tenue. À son poste, on la porte d'office.
            bool hasPill = isOnFoot && isMenuOpen && !shift.IsOn && Duty.In(client.World) == DutyKind.None && Workplace.UniformOf(job) != Uniform.None;
            Show(pill, hasPill);
            if (hasPill) pillText.text = shift.WearsUniform ? "Enlever ma tenue" : "Mettre ma tenue";
            Workplace place = Workplace.Of(job);
            bool canGo = isOnFoot && !shift.IsOn && place != null && client.World.IsAtWork;
            Show(workPill, canGo);
            // Seul, il descend à portée du pouce ; menu ouvert, il laisse la place aux autres.
            if (canGo) workPill.anchoredPosition = new Vector2(workPill.anchoredPosition.x, isMenuOpen || Duty.In(client.World) != DutyKind.None ? WorkPillBottom : PillBottom);
            if (canGo) workText.text = Workplace.Inside(client.StreetCommuneId) == place ? "Reprendre ma mission" : "Aller au travail";

            bool isShown = isOnFoot && shift.IsOn;
            if (isShown && told != (shift.Mission, shift.Done))
            {
                told = (shift.Mission, shift.Done);
                openUntil = Time.time + ReadSeconds;
            }
            if (!shift.IsAsked) isQuestionAway = false;
            bool isRead = Time.time < openUntil;
            Show(panel, isShown && !shift.IsAsked && isRead);
            Show(fold, isShown && (shift.IsAsked ? isQuestionAway : !isRead));
            Ask(isShown && shift.IsAsked && !isQuestionAway ? shift.Mission : null);
            StreetPlace goal = Goal(isShown);
            float meters = 0f;
            RemotePlayer me = client.Me;
            MapPoint position = default;
            if (goal != null && me != null)
            {
                me.Walk.At(client.Now, out position, out _);
                meters = StreetMap.Distance(position, goal.Entrance);
            }
            bool isBusy = me != null && me.Doing != 0, isMarked = goal != null && !isBusy && meters > NearMeters;
            FindLine(isMarked, goal, position);
            if (isShown)
            {
                int now = isBusy ? -2 : isMarked ? Mathf.RoundToInt(meters) : -1;
                if (shown != shift || shownMeters != now || shownMission != shift.Mission || shownDone != shift.Done || wasAsked != shift.IsAsked)
                {
                    shown = shift;
                    shownMeters = now;
                    shownMission = shift.Mission;
                    shownDone = shift.Done;
                    wasAsked = shift.IsAsked;
                    Write(shift, isBusy, isMarked, now);
                }
            }
            Show(mark, isMarked);
            if (!isMarked) return;
            markIcon.sprite = icon.sprite;
            Vector3 screen = view.WorldToScreenPoint(new Vector3(goal.Entrance.X, MarkHeight, goal.Entrance.Y));
            Vector2 size = new Vector2(view.pixelWidth, view.pixelHeight) * labelScale, at = new Vector2(screen.x, screen.y) * labelScale;
            // Hors de l'écran, il reste au bord, du bon côté.
            if (screen.z < 0f) at = size - at;
            mark.anchoredPosition = new Vector2(Mathf.Clamp(at.x, 60f, size.x - 60f), Mathf.Clamp(at.y, 150f, size.y - 320f));
        }

        StreetPlace Goal(bool isShown)
        {
            ShiftState shift = client.MyShift;
            return isShown && shift.Task != null && !shift.IsAsked ? StreetMap.Of(client.StreetCommuneId).NearestUse(default, float.MaxValue, place => place.Task == shift.Task) : null;
        }

        /// <summary>Le trait au sol jusqu'à l'étape, ou null.</summary>
        public MapPoint[] Line(out MapPoint here)
        {
            here = default;
            if (line != null && client.Me != null) client.Me.Walk.At(client.Now, out here, out _);
            return line;
        }

        /// <summary>Cherché quand l'étape change, puis deux fois par seconde si l'on s'en écarte.</summary>
        void FindLine(bool isMarked, StreetPlace goal, MapPoint position)
        {
            if (!isMarked)
            {
                line = null;
                lineTask = null;
                return;
            }
            if (lineTask == goal.Task && (Time.time < nextPath || line != null && IsNearLine(position))) return;
            nextPath = Time.time + PathSeconds;
            lineTask = goal.Task;
            line = StreetMap.Of(client.StreetCommuneId).FindPath(position, goal.Entrance);
        }

        bool IsNearLine(MapPoint position)
        {
            foreach (MapPoint point in line)
                if (StreetMap.Distance(point, position) < 2.5f) return true;
            return false;
        }

        void Write(ShiftState shift, bool isBusy, bool isMarked, int meters)
        {
            WorkMission mission = shift.Mission;
            int missionsPerDay = Workplace.TasksPerDay / WorkMission.StepsPerMission;
            title.text = mission == null ? "Ta journée au travail" : $"Mission {shift.Done / WorkMission.StepsPerMission + 1} sur {missionsPerDay} : {mission.Title}";
            detail.text = mission == null ? "Tes missions du jour sont faites. Bravo !" + NextGrade() : shift.IsAsked ? "Dernière chose : réponds à la question." : mission.Steps[shift.Step].Text;
            footer.text = isBusy ? "En cours…" : mission != null && !shift.IsAsked ? (isMarked ? $"Suis le trait orange, {meters} m" : "Tu y es : touche le bouton") + $" · prime {shift.Bonus} %" : $"Prime : {shift.Bonus} % sur ta journée";
            foldText.text = shift.IsAsked ? "Réponds à la question" : mission == null ? "Journée finie, bravo !" : isBusy ? "En cours…" : isMarked ? $"Étape {shift.Step + 1} sur {WorkMission.StepsPerMission}, à {meters} m" : "Touche le bouton";
            foldIcon.sprite = Ui.Sprite("Icones/" + (shift.Task?.Icon ?? "ok"));
            icon.sprite = Ui.Sprite("Icones/" + (shift.Task?.Icon ?? "ok"));
            for (int i = 0; i < steps.Length; i++) Daylight.Paint(steps[i], mission == null || i < shift.Step ? Ui.Accent : i == shift.Step ? Ui.GoldEdge : new Color(1f, 1f, 1f, 0.25f));
        }

        /// <summary>« Encore 3 pour monter. », ou rien.</summary>
        string NextGrade()
        {
            World world = client.World;
            if (world?.Job == null || !Promotion.IsEarned(world.Job) || world.JobLevel >= Job.MaxLevel) return "";
            return $" Encore {Mathf.Max(1, Promotion.MissionsFor(world.JobLevel) - world.Merits)} avant ta promotion.";
        }

        void WatchGrade()
        {
            World world = client.World;
            if (world == null) return;
            bool isUp = rank.Job != null && world.Job == rank.Job && world.JobLevel > rank.Level;
            rank = (world.Job, world.JobLevel);
            if (isUp) Celebrate(world);
        }

        /// <summary>Une promotion : le nouveau titre, ce qui change dans le travail, et le nouveau salaire.</summary>
        void Celebrate(World world)
        {
            const float wide = 820f, high = 470f, edge = 32f;
            Job job = world.Job;
            RectTransform box = Ui.Anchored(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(wide, high), Ui.Panel, "Promotion");
            GameObject card = box.gameObject;
            Ui.Icon(box, new Rect(edge, 30f, 76f, 76f), "trophee", Ui.GoldEdge);
            Ui.Label(box, new Rect(edge + 100f, 24f, wide - 2f * edge - 100f, 40f), "Promotion !", Ui.Small, Ui.Muted);
            Ui.Fit(Ui.Label(box, new Rect(edge + 100f, 60f, wide - 2f * edge - 100f, 56f), Promotion.TitleOf(job, world.JobLevel), Ui.Heading));
            Ui.Label(box, new Rect(edge, 140f, wide - 2f * edge, 36f), "Ton travail change", Ui.Small, Ui.Muted);
            Ui.Fit(Ui.Label(box, new Rect(edge, 174f, wide - 2f * edge, 56f), Promotion.DutyAt(world.JobLevel), Ui.Body));
            Ui.Label(box, new Rect(edge, 244f, wide - 2f * edge, 36f), "Ton salaire aussi", Ui.Small, Ui.Muted);
            Ui.Fit(Ui.Label(box, new Rect(edge, 278f, wide - 2f * edge, 56f), $"{Ui.Money(world.PayFor(job, world.JobLevel))} par mois, au lieu de {Ui.Money(world.PayFor(job, world.JobLevel - 1))}", Ui.Body, Ui.Gain));
            Ui.Button(box, new Rect(edge, high - Ui.Touch - 24f, wide - 2f * edge, Ui.Touch), "Merci !", Ui.Accent, () => Object.Destroy(card), Ui.Body);
        }

        /// <summary>La question de fin de mission, avec ses trois réponses.</summary>
        void Ask(WorkMission mission)
        {
            if (mission == asked) return;
            asked = mission;
            if (question != null) Object.Destroy(question);
            question = null;
            if (mission == null) return;
            const float wide = 820f, edge = 28f, top = 168f;
            float high = top + WorkMission.Choices * (Ui.Touch + 12f) + edge - 12f;
            RectTransform box = Ui.Anchored(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(wide, high), Ui.Panel, "Question de mission");
            question = box.gameObject;
            Ui.CloseButton(box, wide, () => isQuestionAway = true);
            Ui.Label(box, new Rect(edge, 18f, wide - 2f * edge - Ui.Touch, 36f), mission.Title, Ui.Small, Ui.Muted);
            Text asks = Ui.Label(box, new Rect(edge, 54f, wide - 2f * edge - Ui.Touch, 100f), mission.Question, Ui.Body);
            Ui.Fit(asks);
            for (int i = 0; i < WorkMission.Choices; i++)
            {
                int answer = i;
                Image button = Ui.Button(box, new Rect(edge, top + i * (Ui.Touch + 12f), wide - 2f * edge, Ui.Touch), mission.Answers[i], Ui.Card, () => client.Do(ActionKind.AnswerTask, "", answer), Ui.Small);
                Ui.Fit(button.GetComponentInChildren<Text>());
            }
        }
    }
}
