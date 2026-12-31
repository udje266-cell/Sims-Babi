using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;
using Spot = SimsBabi.Core.Online.Spot;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le coup en cours : une seule bande en haut de l'écran, avec l'étape, le temps et ce qu'il y a à faire là où l'on est.
    /// Le chemin se peint au sol, comme pour le GPS. Le serveur vérifie la place, le rôle et la façon choisie.
    /// </summary>
    public sealed class HeistHud
    {
        const float Width = 760f, Height = 112f, TopOffset = -96f, Pad = 20f, Gap = 10f, Wide = 220f, Short = 120f;

        readonly OnlineClient client;
        readonly DutyGoal goal;
        readonly RectTransform panel;
        Text detail;
        string drawn = "", traced = "";
        Spot way;
        bool isQuitting;

        /// <summary>L'ordre des trois façons, tiré une fois par rôle : la bonne ne doit pas se lire à sa place.</summary>
        int[] order = DutyHud.Orders[0];
        string orderedFor = "";

        public bool IsShown => panel.gameObject.activeSelf;

        public HeistHud(RectTransform parent, OnlineClient client, DutyGoal goal)
        {
            this.client = client;
            this.goal = goal;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 1f), new Vector2(0f, TopOffset), new Vector2(Width, Height), Ui.Panel, "Coup");
            panel.gameObject.SetActive(false);
        }

        /// <summary>Il ne veut pas de ce coup : la bande se ferme jusqu'au prochain.</summary>
        bool isDeclined;
        HeistView Heist => client.MyHeist;
        bool IsChief => client.MyGang.Members.Exists(member => member.Id == client.PlayerId && member.Rank == GangRank.Chief);
        GangRole Role => Heist.Job != null && Heist.Role < Heist.Job.Roles.Length ? Heist.Job.Roles[Heist.Role] : null;
        bool IsWorking => Heist.WorkUntil > client.Now;
        bool HasPlayed => Role != null && (Heist.Played & 1 << Heist.Role) != 0;

        /// <summary>Où il doit aller maintenant ; faux quand il n'a qu'à attendre.</summary>
        bool TryGoal(out string communeId, out MapPoint place)
        {
            communeId = Heist.CommuneId;
            place = Heist.Place;
            switch (Heist.Step)
            {
                case HeistStep.Gathering:
                    return Role == null;
                case HeistStep.Working: return Role != null && !HasPlayed && !IsWorking;
                case HeistStep.Leaving: return true;
                default: return false;
            }
        }

        bool IsThere => TryGoal(out string communeId, out MapPoint place) && client.IsInStreet && client.StreetCommuneId == communeId && StreetMap.Distance(goal.MyPlace, place) <= GangWords.NearMeters;

        /// <param name="isFree">Faux en prison, en visite, ou pendant une activité qui prend tout l'écran.</param>
        /// <param name="isLower">Une course, une poursuite ou un service occupe déjà le haut de l'écran.</param>
        public void Tick(bool isFree, bool isLower)
        {
            Trace();
            if (Heist.Step != HeistStep.Gathering) isDeclined = false;
            bool isShown = isFree && Heist.Step != HeistStep.None && Heist.Job != null && !isDeclined;
            if (panel.gameObject.activeSelf != isShown) panel.gameObject.SetActive(isShown);
            if (!isShown)
            {
                drawn = "";
                isQuitting = false;
                return;
            }
            // La petite carte tient le coin droit : la bande se décale au lieu de passer dessous.
            float wide = Mathf.Min(Width, Ui.Width - 2f * Ui.Margin), map = Gps.IsShown ? (client.MyCar != null ? Gps.DrivingWidth : Gps.Width) + Ui.Margin + 12f : Ui.Margin;
            float shift = Mathf.Min(0f, Ui.Width / 2f - map - wide / 2f);
            panel.anchoredPosition = new Vector2(Mathf.Max(shift, Ui.Margin + wide / 2f - Ui.Width / 2f), TopOffset - (isLower ? Height + 12f : 0f));
            bool isThere = IsThere, isOnFoot = client.MyCar == null;
            string state = $"{client.GangVersion} {isThere} {isOnFoot} {IsWorking} {isQuitting} {client.IsWaitingFor(ActionKind.TakeRole)} {client.IsWaitingFor(ActionKind.PlayRole)} {Ui.Width}";
            if (state != drawn)
            {
                drawn = state;
                Draw(wide, isThere, isOnFoot);
            }
            if (detail != null) detail.text = Describe(isThere, isOnFoot);
        }

        /// <summary>Le GPS mène au poste, puis à la planque. Si le joueur choisit une autre destination, on la lui laisse.</summary>
        void Trace()
        {
            // Avant d'avoir un rôle, rien ne change sa route : il décide lui-même d'y aller.
            string key = TryGoal(out string communeId, out MapPoint place) && Heist.Step != HeistStep.Gathering && communeId.Length > 0 ? $"{Heist.Step} {communeId} {place.X:0.0} {place.Y:0.0}" : "";
            if (key == traced) return;
            traced = key;
            RouteTo.Forget(way);
            way = null;
            if (key.Length > 0 && !IsThere) way = RouteTo.Go(client, Heist.Step == HeistStep.Working ? "Ton poste" : "La planque", communeId, place);
        }

        void Draw(float wide, bool isThere, bool isOnFoot)
        {
            Ui.Clear(panel);
            detail = null;
            float tall = Height;
            if (isQuitting)
            {
                Bar(wide, "Laisser tomber ?", "Oui, j'arrête", Ui.Red, () =>
                {
                    isQuitting = false;
                    client.Do(ActionKind.QuitHeist);
                }, "Non", () => isQuitting = false);
                panel.sizeDelta = new Vector2(wide, tall);
                return;
            }
            // Sans rôle, il ne laisse rien tomber : il choisit d'y aller, ou ferme la bande. Le chef, lui, peut tout annuler.
            if (Heist.Step == HeistStep.Gathering && Role == null && !IsChief)
                Bar(wide, Title(isThere, isOnFoot), isThere ? null : "Y aller", Ui.Accent, () => way = RouteTo.Go(client, "La planque", Heist.CommuneId, Heist.Place), "Non", () => isDeclined = true);
            else Bar(wide, Title(isThere, isOnFoot), null, Color.clear, null, "Laisser tomber", () => isQuitting = true);
            if (isThere && isOnFoot && Heist.Step == HeistStep.Gathering) DrawRoles(wide, ref tall);
            else if (isThere && isOnFoot && Heist.Step == HeistStep.Working) DrawWays(wide, ref tall);
            panel.sizeDelta = new Vector2(wide, tall);
        }

        /// <summary>Une ligne de titre, une de détail, et les boutons à droite.</summary>
        void Bar(float wide, string title, string main, Color color, System.Action onMain, string other, System.Action onOther)
        {
            float right = wide - Gap;
            Ui.Icon(panel, new Rect(24f, 32f, 48f, 48f), GangWords.IconOf(Heist.Job), Ui.Accent);
            void Add(string label, Color tint, System.Action onClick)
            {
                float each = label.Length > 5 ? Wide : Short;
                right -= each;
                Ui.Button(panel, new Rect(right, 10f, each, Ui.Touch), label, tint, onClick, Ui.Small);
                right -= Gap;
            }
            if (main != null) Add(main, color, onMain);
            Add(other, Ui.Card, onOther);
            PaperCard.Shrink(Ui.Label(panel, new Rect(90f, 12f, right - 96f, 46f), title, Ui.Body));
            detail = PaperCard.Shrink(Ui.Label(panel, new Rect(90f, 56f, right - 96f, 42f), "", Ui.Small, Ui.Muted));
        }

        string Title(bool isThere, bool isOnFoot)
        {
            switch (Heist.Step)
            {
                case HeistStep.Gathering: return Role != null ? $"Ton rôle : {Role.Name}" : isThere && isOnFoot ? "Choisis ton rôle" : "Va à la planque";
                case HeistStep.Working: return Role == null ? "L'équipe est partie" : IsWorking ? "Tu t'en occupes" : HasPlayed ? "C'est fait" : isThere && isOnFoot ? Role.Ask : "Va à ton poste";
                default: return "Rentre à la planque";
            }
        }

        string Describe(bool isThere, bool isOnFoot)
        {
            if (isQuitting) return "Tu ne gagnes rien";
            string left = RealTime.Short(IsWorking ? Heist.WorkUntil : Heist.Until, client.Now);
            if (IsWorking) return $"Reste là, {left}";
            if (isThere && !isOnFoot) return $"Descends de voiture, {left}";
            if (Heist.Step == HeistStep.Gathering && (Role != null || isThere)) return $"Rôles pris : {CountOf(Heist.Taken)} sur {Heist.Job.Roles.Length}, {left}";
            if (isThere) return $"{(Heist.Step == HeistStep.Working ? "Choisis bien" : "Les autres arrivent")}, {left}";
            return TryGoal(out string communeId, out MapPoint place) ? $"{RouteTo.Where(client, goal.MyPlace, communeId, place)}, {left}" : $"On attend les autres, {left}";
        }

        static int CountOf(byte bits)
        {
            int count = 0;
            for (; bits != 0; bits >>= 1) count += bits & 1;
            return count;
        }

        void DrawRoles(float wide, ref float tall)
        {
            GangRole[] roles = Heist.Job.Roles;
            float each = (wide - 2f * Pad - (roles.Length - 1) * Gap) / roles.Length;
            bool isWaiting = client.IsWaitingFor(ActionKind.TakeRole);
            for (int i = 0; i < roles.Length; i++)
            {
                int rank = i;
                bool isTaken = (Heist.Taken & 1 << i) != 0;
                Ui.Button(panel, new Rect(Pad + i * (each + Gap), Height, each, Ui.Touch), isTaken ? $"{roles[i].Name}\nPris" : roles[i].Name, isTaken || isWaiting ? Ui.Disabled : Ui.Accent,
                    isTaken || isWaiting ? (System.Action)null : () => client.Do(ActionKind.TakeRole, "", rank), Ui.Small);
            }
            tall += Ui.Touch + Pad;
        }

        void DrawWays(float wide, ref float tall)
        {
            string key = $"{Heist.JobId} {Heist.Role} {Heist.Place.X} {Heist.Place.Y}";
            if (key != orderedFor)
            {
                orderedFor = key;
                order = DutyHud.Orders[Random.Range(0, DutyHud.Orders.Length)];
            }
            bool isWaiting = client.IsWaitingFor(ActionKind.PlayRole);
            foreach (int rank in order)
            {
                int chosen = rank;
                // Le serveur connaît les façons dans leur ordre d'origine.
                Ui.Button(panel, new Rect(Pad, tall, wide - 2f * Pad, Ui.Touch), Role.Ways[rank], isWaiting ? Ui.Disabled : Ui.Card, isWaiting ? (System.Action)null : () => client.Do(ActionKind.PlayRole, "", chosen));
                tall += Ui.Touch + Gap;
            }
            tall += Pad - Gap;
        }

        /// <summary>Le geste en cours, pour la jauge au-dessus de la tête.</summary>
        public bool TryGauge(out string doing, out float done, out int seconds)
        {
            float left = (Heist.WorkUntil - client.Now) / 1000f;
            doing = Role?.Name ?? "";
            done = 1f - Mathf.Clamp01(left / Gang.WorkSeconds);
            seconds = Mathf.Max(0, Mathf.CeilToInt(left));
            return Heist.Step == HeistStep.Working && Role != null && left > 0f;
        }
    }
}
