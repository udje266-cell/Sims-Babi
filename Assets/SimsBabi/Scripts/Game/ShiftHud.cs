using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Au travail en personne : en haut, la tâche demandée et la prime du jour ; dans le lieu, un repère là où la faire.
    /// Dans la rue, un bouton pour mettre ou enlever sa tenue de travail. Le serveur choisit les tâches et compte la prime.
    /// </summary>
    public sealed class ShiftHud
    {
        const float Width = 640f, Height = 96f, TopOffset = -96f, PillBottom = DutyHud.PillBottom, PillWidth = 330f, NearMeters = 3f, MarkHeight = 2.4f;

        readonly OnlineClient client;
        readonly RectTransform panel, pill, mark;
        readonly Text title, detail, pillText;
        readonly Image icon, markIcon;

        public ShiftHud(RectTransform parent, OnlineClient client)
        {
            this.client = client;
            mark = Ui.Capsule(parent, Vector2.zero, Vector2.zero, new Vector2(68f, 68f), "Repère de tâche");
            mark.pivot = new Vector2(0.5f, 0f);
            mark.GetComponent<Graphic>().raycastTarget = false;
            markIcon = Ui.Icon(mark, new Rect(15f, 15f, 38f, 38f), "travail", Ui.Accent);
            mark.gameObject.SetActive(false);
            panel = Ui.Anchored(parent, new Vector2(0.5f, 1f), new Vector2(0f, TopOffset), new Vector2(Width, Height), Ui.Panel, "Poste");
            panel.GetComponent<Graphic>().raycastTarget = false;
            icon = Ui.Icon(panel, new Rect(24f, 24f, 48f, 48f), "travail", Ui.Accent);
            title = PaperCard.Shrink(Ui.Label(panel, new Rect(92f, 8f, Width - 116f, 44f), "", Ui.Body));
            detail = PaperCard.Shrink(Ui.Label(panel, new Rect(92f, 50f, Width - 116f, 38f), "", Ui.Small, Ui.Muted));
            panel.gameObject.SetActive(false);
            pill = DutyHud.Pill(parent, PillBottom, PillWidth, 0f, "vetement", () => client.Do(ActionKind.WearUniform, "", client.MyShift.WearsUniform ? 0 : 1), out pillText, out _);
        }

        /// <summary>Ce qui est déjà écrit, pour ne rien refaire à chaque image.</summary>
        ShiftState shown;
        int shownMeters;

        /// <param name="isOnFoot">Dans la rue ou dans un bâtiment, à pied, rien d'ouvert.</param>
        public void Tick(bool isOnFoot, Camera view, float labelScale)
        {
            ShiftState shift = client.MyShift;
            Job job = client.World?.Job;
            // Les métiers de service ont déjà leur bouton de service, qui met la tenue. À son poste, on la porte d'office.
            bool hasPill = isOnFoot && !shift.IsOn && Duty.In(client.World) == DutyKind.None && Workplace.UniformOf(job) != Uniform.None;
            if (pill.gameObject.activeSelf != hasPill) pill.gameObject.SetActive(hasPill);
            if (hasPill) pillText.text = shift.WearsUniform ? "Enlever ma tenue" : "Mettre ma tenue";

            bool isShown = isOnFoot && shift.IsOn;
            if (panel.gameObject.activeSelf != isShown) panel.gameObject.SetActive(isShown);
            StreetPlace goal = isShown && shift.Task != null ? StreetMap.Of(client.StreetCommuneId).NearestUse(default, float.MaxValue, place => place.Task == shift.Task) : null;
            float meters = 0f;
            RemotePlayer me = client.Me;
            if (goal != null && me != null)
            {
                me.Walk.At(client.Now, out MapPoint position, out _);
                meters = StreetMap.Distance(position, goal.Entrance);
            }
            bool isBusy = me != null && me.Doing != 0, isMarked = goal != null && !isBusy && meters > NearMeters;
            if (isShown)
            {
                int now = isBusy ? -2 : isMarked ? Mathf.RoundToInt(meters) : -1;
                if (shown != shift || shownMeters != now)
                {
                    shown = shift;
                    shownMeters = now;
                    title.text = shift.Task == null ? "Ta part du jour est faite" : shift.Task.Name;
                    detail.text = isBusy ? "En cours…" : isMarked ? shift.Done == 0 ? $"Suis le repère, à {now} m, puis touche l'endroit" : $"À {now} m, {Progress(shift)}" : Progress(shift);
                    icon.sprite = Ui.Sprite("Icones/" + (shift.Task?.Icon ?? "ok"));
                }
            }
            if (mark.gameObject.activeSelf != isMarked) mark.gameObject.SetActive(isMarked);
            if (!isMarked) return;
            markIcon.sprite = icon.sprite;
            Vector3 screen = view.WorldToScreenPoint(new Vector3(goal.Entrance.X, MarkHeight, goal.Entrance.Y));
            Vector2 size = new Vector2(view.pixelWidth, view.pixelHeight) * labelScale, at = new Vector2(screen.x, screen.y) * labelScale;
            // Hors de l'écran, il reste au bord, du bon côté.
            if (screen.z < 0f) at = size - at;
            mark.anchoredPosition = new Vector2(Mathf.Clamp(at.x, 60f, size.x - 60f), Mathf.Clamp(at.y, 150f, size.y - 260f));
        }

        static string Progress(ShiftState shift) => $"{shift.Done} sur {Workplace.TasksPerDay}, prime de {shift.Bonus} % sur ta journée";
    }
}
