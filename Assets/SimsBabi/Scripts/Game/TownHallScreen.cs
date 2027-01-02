using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// UriMairie, l'application de sa commune, sur le téléphone tourné (maquette « Couché », choisie le 2 janvier 2027).
    /// À gauche, le maire et le chemin de la mairie ; au milieu, l'élection ; à droite, la commune. On y lit tout et on n'y décide rien : voter et se présenter se font à l'accueil (CivicPanel.cs).
    /// </summary>
    public sealed class TownHallScreen
    {
        const float Height = 820f, Pad = 22f, Notch = 52f, Widest = 1646f, Narrow = 1400f;
        const long RefreshMilliseconds = 20000, MinuteMilliseconds = 60000, DayMilliseconds = 86400000;
        public static readonly Color Violet = new Color(0.27f, 0.21f, 0.68f);
        static readonly Color Bezel = new Color(0.043f, 0.067f, 0.094f), Rail = new Color(0.945f, 0.955f, 0.97f), Pale = new Color(0.886f, 0.922f, 0.992f), Track = new Color(0.78f, 0.81f, 0.87f);
        static readonly Color Yes = new Color(0.05f, 0.42f, 0.2f), No = new Color(0.66f, 0.29f, 0.02f), Amber = new Color(0.851f, 0.467f, 0.024f);

        readonly OnlineClient client;
        readonly FaceShelf faces;
        readonly RectTransform root;
        RectTransform body, race, town;
        float whole;
        string drawn = "";
        int versionBefore;
        long refreshAt;
        /// <summary>L'écran a fini de lire les annonces : on ne le redit pas au serveur à chaque image.</summary>
        bool hasRead;

        public bool IsOpen => root.gameObject.activeSelf;

        public TownHallScreen(Transform parent, OnlineClient client, Shapes shapes)
        {
            this.client = client;
            faces = new FaceShelf(shapes);
            root = Ui.Fill(parent, "UriMairie");
            root.gameObject.AddComponent<Daylight>();
            // Derrière l'appareil, pas autour : sinon le toucher fermerait l'application.
            var veil = Ui.Fill(root, "Voile").gameObject.AddComponent<Image>();
            veil.color = Ui.Veil;
            Ui.MakeClickable(veil, Close);
            veil.GetComponent<Button>().transition = Selectable.Transition.None;
            root.gameObject.SetActive(false);
        }

        public void Open()
        {
            // L'écran a pu changer de taille depuis la dernière fois.
            if (body != null) UnityEngine.Object.Destroy(body.parent.gameObject);
            whole = Mathf.Min(Widest, Ui.Width - 2f * Ui.Margin - 28f);
            RectTransform shell = Ui.Anchored(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(whole + 28f, Height + 28f), Bezel, "Appareil couché");
            shell.GetComponent<Glass>().ShapeMetal(66f, new Color(0.96f, 0.97f, 0.98f), new Color(0.6f, 0.65f, 0.71f));
            Ui.Pane(shell, new Rect(6f, 6f, whole + 16f, Height + 16f), Bezel, 58f, Color.clear);
            body = Ui.Pane(shell, new Rect(14f, 14f, whole, Height), Ui.Window, 50f, Color.clear).rectTransform;
            root.gameObject.SetActive(true);
            versionBefore = client.TownHall == null ? client.TownHallVersion : -1;
            refreshAt = 0;
            hasRead = false;
            race = town = null;
            drawn = "";
            Tick();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.gameObject.SetActive(false);
            faces.Clear();
        }

        TownView View => client.TownHallVersion == versionBefore ? null : client.TownHall;

        public void Tick()
        {
            if (!IsOpen) return;
            if (client.Now >= refreshAt && !client.IsWaitingFor(ActionKind.AskTownHall))
            {
                refreshAt = client.Now + RefreshMilliseconds;
                client.Do(ActionKind.AskTownHall);
            }
            if (!hasRead && client.UnreadTownNotes > 0)
            {
                hasRead = true;
                client.Do(ActionKind.ReadTownNotes);
            }
            string state = $"{client.TownHallVersion} {View != null} {client.Now / MinuteMilliseconds}";
            if (state != drawn)
            {
                drawn = state;
                Build(View);
            }
            faces.Tick();
        }

        void Build(TownView view)
        {
            float raceAt = race != null ? race.anchoredPosition.y : 0f, townAt = town != null ? town.anchoredPosition.y : 0f;
            race = town = null;
            Ui.Clear(body);
            Ui.Box(body, new Rect(14f, Height / 2f - 11f, 22f, 22f), Bezel, "_rond");
            float railWidth = whole < Narrow ? 270f : 330f, left = Notch + railWidth + Pad, rest = whole - left - 2f * Pad, middle = Mathf.Round(rest * 0.58f);
            BuildRail(Ui.Pane(body, new Rect(Notch, Pad, railWidth, Height - 2f * Pad), Rail, 34f, Color.clear).transform, railWidth, view);
            if (view == null || view.CommuneId.Length == 0)
            {
                Ui.Label(body, new Rect(left, 0f, rest - Ui.Touch, Height), view == null ? "On ouvre le registre de la mairie…" : "Tu n'habites encore aucune commune.\nPrends un logement, et sa mairie s'affichera ici.", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            }
            else
            {
                BuildRace(view, left, middle);
                BuildTown(view, left + middle + Pad, rest - middle);
                Restore(race, raceAt);
                Restore(town, townAt);
            }
            Ui.Button(body, new Rect(whole - Pad - Ui.Touch, 16f, Ui.Touch, Ui.Touch), null, Ui.Card, Close, Ui.Body, "fermer");
        }

        /// <summary>La page se refait, mais la liste reste où le pouce l'a laissée.</summary>
        static void Restore(RectTransform list, float at)
        {
            if (list == null) return;
            float hidden = Mathf.Max(0f, list.sizeDelta.y - ((RectTransform)list.parent).sizeDelta.y);
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(at, 0f, hidden));
        }

        // ---------------------------------------------------------------- Mots

        static DateTime DayOf(long at) => DateTimeOffset.FromUnixTimeMilliseconds(at).UtcDateTime;

        /// <summary>« 4 jours », « 5 h », « 12 min ».</summary>
        string Left(long until)
        {
            long left = Math.Max(0, until - client.Now), days = left / DayMilliseconds, hours = left / 3600000;
            return days > 0 ? $"{days} jour{(days > 1 ? "s" : "")}" : hours > 0 ? $"{hours} h" : $"{Math.Max(1, left / MinuteMilliseconds)} min";
        }

        static string Promises(Candidate one)
        {
            var words = new List<string>();
            foreach (string id in one.Promises)
                if (Promise.Find(id) is Promise promise) words.Add(words.Count == 0 ? promise.Text : char.ToLowerInvariant(promise.Text[0]) + promise.Text.Substring(1));
            return string.Join(", ", words);
        }

        // ---------------------------------------------------------------- Le maire

        void BuildRail(Transform rail, float width, TownView view)
        {
            const float face = 150f, tall = Height - 2f * Pad;
            // Le logo garde ses couleurs sur un fond sombre (voir Daylight.Writing).
            Ui.Icon(Ui.Box(rail, new Rect(20f, 18f, 60f, 60f), Violet).transform, new Rect(0f, 0f, 60f, 60f), "urimairie", Color.white);
            Ui.Fit(Ui.Label(rail, new Rect(94f, 18f, width - 104f, 60f), "UriMairie", 32));
            if (view == null || view.CommuneId.Length == 0) return;
            faces.Show(rail, new Rect((width - face) / 2f, 100f, face, face), $"maire {view.CommuneId} {view.MayorId} {view.MayorName}", view.MayorLook, 256, true);
            PaperCard.Shrink(Ui.Label(rail, new Rect(10f, 262f, width - 20f, 34f), $"Maire, {RouteTo.NameOf(client, view.CommuneId)}", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter));
            PaperCard.Shrink(Ui.Label(rail, new Rect(10f, 294f, width - 20f, 52f), view.MayorName, Ui.Heading, null, TextAnchor.MiddleCenter));
            PaperCard.Shrink(Ui.Label(rail, new Rect(10f, 346f, width - 20f, 34f), view.MayorId.Length > 0 ? $"Jusqu'au {Civic.DateOf(view.TermEnds)}" : "Par intérim, pas élu", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter));
            Tile(398f, "Budget", Ui.Money(view.Budget));
            Tile(502f, "Taxe des commerces", $"{view.Tax} %");
            string communeId = view.CommuneId;
            StreetPlace door = TownView.DoorOf(communeId);
            if (door != null) Ui.Button(rail, new Rect(14f, tall - Ui.Touch - 14f, width - 28f, Ui.Touch), "Aller à la mairie", Ui.Accent, () =>
            {
                RouteTo.Go(client, "Mairie", communeId, door.Entrance);
                Close();
            }, Ui.Small, "carte");

            void Tile(float y, string label, string value)
            {
                Transform box = Ui.Box(rail, new Rect(14f, y, width - 28f, 94f), new Color(1f, 1f, 1f, 1f)).transform;
                Ui.Fit(Ui.Label(box, new Rect(20f, 6f, width - 60f, 34f), label, Ui.Small, Ui.Muted));
                PaperCard.Shrink(Ui.Label(box, new Rect(20f, 40f, width - 60f, 46f), value, Ui.Heading));
            }
        }

        // ---------------------------------------------------------------- L'élection

        void BuildRace(TownView view, float x, float width)
        {
            Ui.Label(body, new Rect(x + 6f, 20f, width, 50f), "Élection", Ui.Heading);
            BuildStage(view, x, width);
            float half = (width - 12f) / 2f;
            Ask(x, half, "Me présenter ?", view.RunAnswer, view.MayRun);
            Ask(x + half + 12f, half, "Voter ?", view.VoteAnswer, view.MayVote);

            const float top = 412f;
            race = Ui.Scroll(body, new Rect(x, top, width, Height - top - Pad), new Vector2(width, 100f));
            float y = 0f;
            bool isVoting = view.Phase == RacePhase.Voting;
            if (view.Phase != RacePhase.Closed)
            {
                int count = view.Candidates.Count;
                Title(race, ref y, width, count == 0 ? "Aucun candidat" : count == 1 ? "1 candidat" : $"{count} candidats");
                if (count == 0) Note(race, ref y, width, view.Phase == RacePhase.Entries ? "Personne ne s'est encore présenté." : "La ville nommera un maire par intérim.");
                foreach (Candidate one in view.Candidates) Person(ref y, width, one, 0);
                if (isVoting) Note(race, ref y, width, "Les voix restent secrètes jusqu'à minuit.");
            }
            if (view.Results.Count > 0)
            {
                int total = 0;
                foreach (Candidate one in view.Results) total += Mathf.Max(0, one.Votes);
                Title(race, ref y, width, "Dernière élection");
                foreach (Candidate one in view.Results) Person(ref y, width, one, total);
            }
            else if (view.Phase == RacePhase.Closed)
            {
                Title(race, ref y, width, "Dernière élection");
                Note(race, ref y, width, "Personne ne s'était présenté.");
            }
            race.sizeDelta = new Vector2(width, y);
        }

        /// <summary>L'étape en cours, et les quatre dates du mois.</summary>
        void BuildStage(TownView view, float x, float width)
        {
            Transform card = Ui.Box(body, new Rect(x, 76f, width, 220f), Pale).transform;
            string title, words;
            switch (view.Phase)
            {
                case RacePhase.Entries:
                    title = "Candidatures ouvertes";
                    words = $"Jusqu'au {Civic.DateOf(view.PhaseEnds - 1)}, encore {Left(view.PhaseEnds)}";
                    break;
                case RacePhase.Campaign:
                    title = "Campagne";
                    words = $"On vote le {Civic.DateOf(view.PhaseEnds)}, dans {Left(view.PhaseEnds)}";
                    break;
                case RacePhase.Voting:
                    title = "On vote aujourd'hui";
                    words = $"À l'accueil de la mairie, encore {Left(view.PhaseEnds)}";
                    break;
                default:
                    title = "Pas d'élection en ce moment";
                    words = $"Candidatures dès le {Civic.DateOf(view.PhaseEnds)}, dans {Left(view.PhaseEnds)}";
                    break;
            }
            PaperCard.Shrink(Ui.Label(card, new Rect(22f, 8f, width - 40f, 48f), title, Ui.Heading, Violet));
            PaperCard.Shrink(Ui.Label(card, new Rect(22f, 54f, width - 40f, 36f), words, Ui.Small, Ui.Muted));

            DateTime end = DayOf(view.TermEnds), vote = end.AddDays(-Civic.VoteDays), campaign = vote.AddDays(-Civic.CampaignDays), entries = campaign.AddDays(-Civic.EntryDays);
            string month = ShortMonth(vote);
            string[] names = { "Candidatures", "Campagne", "Vote", "Résultat" };
            string[] dates = { $"{entries.Day} au {campaign.Day - 1} {month}", $"{campaign.Day} au {vote.Day - 1} {month}", $"{vote.Day} {month}", $"1er {ShortMonth(end)}" };
            int current = view.Phase == RacePhase.Entries ? 0 : view.Phase == RacePhase.Campaign ? 1 : view.Phase == RacePhase.Voting ? 2 : -1;
            float each = (width - 12f) / 4f;
            Ui.Box(card, new Rect(6f + each / 2f, 119f, each * 3f, 6f), Track).pixelsPerUnitMultiplier = 12f;
            for (int i = 0; i < names.Length; i++)
            {
                float middle = 6f + each * i + each / 2f;
                bool isNow = i == current;
                Ui.Box(card, new Rect(middle - 16f, 106f, 32f, 32f), isNow || i < current ? Violet : Track, "_rond");
                if (isNow) Ui.Box(card, new Rect(middle - 7f, 115f, 14f, 14f), Color.white, "_rond");
                Ui.Fit(Ui.Label(card, new Rect(6f + each * i + 2f, 142f, each - 4f, 34f), names[i], Ui.Small, isNow ? Violet : (Color?)null, TextAnchor.MiddleCenter));
                Ui.Fit(Ui.Label(card, new Rect(6f + each * i + 2f, 174f, each - 4f, 32f), dates[i], 22, Ui.Muted, TextAnchor.MiddleCenter));
            }
        }

        static string ShortMonth(DateTime day)
        {
            string name = Civic.DateOf(day);
            name = name.Substring(name.IndexOf(' ') + 1);
            return name.Length <= 5 ? name : (name == "juillet" ? "juil" : name.Substring(0, 4)) + ".";
        }

        void Ask(float x, float width, string question, string answer, bool isYes)
        {
            Transform card = Ui.Box(body, new Rect(x, 304f, width, 100f), Ui.Card).transform;
            Ui.Icon(Ui.Box(card, new Rect(12f, 28f, 44f, 44f), isYes ? Yes : Amber, "_rond").transform, new Rect(10f, 10f, 24f, 24f), isYes ? "ok" : "horloge", Color.white);
            Ui.Fit(Ui.Label(card, new Rect(66f, 4f, width - 74f, 36f), question, Ui.Body));
            Text text = Ui.Label(card, new Rect(66f, 40f, width - 74f, 56f), answer, 21, isYes ? Yes : No);
            Ui.Fit(text);
        }

        static void Title(Transform list, ref float y, float width, string words)
        {
            Ui.Label(list, new Rect(6f, y, width - 6f, 40f), words, Ui.Body);
            y += 44f;
        }

        static void Note(Transform list, ref float y, float width, string words)
        {
            Ui.Fit(Ui.Label(list, new Rect(6f, y, width - 12f, 40f), words, Ui.Small, Ui.Muted));
            y += 50f;
        }

        /// <param name="total">Voix de toute l'élection, pour un résultat ; 0 pour un candidat en course.</param>
        void Person(ref float y, float width, Candidate one, int total)
        {
            const float face = 72f, row = 112f, right = 120f;
            bool isMe = one.Id == client.PlayerId, hasVotes = one.Votes >= 0;
            Transform card = Ui.Box(race, new Rect(0f, y, width, row - 8f), isMe ? Pale : Ui.Card).transform;
            faces.Show(card, new Rect(14f, (row - 8f - face) / 2f, face, face), one.Id, one.Look, 128, true);
            float room = width - face - 42f - (hasVotes ? right : 0f);
            PaperCard.Shrink(Ui.Label(card, new Rect(face + 30f, 4f, room, 36f), isMe ? $"{one.Name} (toi)" : one.Name, Ui.Body));
            Ui.Fit(Ui.Label(card, new Rect(face + 30f, 40f, room, 58f), Promises(one), 22, Ui.Muted, TextAnchor.UpperLeft));
            if (hasVotes)
            {
                Ui.Label(card, new Rect(width - right - 14f, 12f, right, 44f), $"{one.Votes} voix", Ui.Body, null, TextAnchor.MiddleRight);
                Ui.Label(card, new Rect(width - right - 14f, 54f, right, 34f), $"sur {total}", 22, Ui.Muted, TextAnchor.MiddleRight);
            }
            y += row;
        }

        // ---------------------------------------------------------------- La commune

        void BuildTown(TownView view, float x, float width)
        {
            PaperCard.Shrink(Ui.Label(body, new Rect(x + 6f, 20f, width - Ui.Touch - 20f, 50f), RouteTo.NameOf(client, view.CommuneId), Ui.Heading));
            const float top = 118f;
            town = Ui.Scroll(body, new Rect(x, top, width, Height - top - Pad), new Vector2(width, 100f));
            float y = 0f;
            Title(town, ref y, width, "Travaux en cours");
            bool hasWorks = false;
            for (int i = 0; i < CivicWork.All.Count && i < view.WorksEnd.Length; i++)
            {
                if (view.WorksEnd[i] <= client.Now) continue;
                hasWorks = true;
                Line(ref y, width, CivicWork.All[i].Icon, CivicWork.All[i].Name, $"Encore {Left(view.WorksEnd[i])}");
            }
            if (!hasWorks) Note(town, ref y, width, "Aucun en ce moment.");
            y += 6f;
            Title(town, ref y, width, "Fêtes à venir");
            bool hasFeasts = false;
            foreach (Festival one in view.Festivals)
            {
                if (one.EndsAt <= client.Now || one.Kind == null) continue;
                hasFeasts = true;
                Line(ref y, width, one.Kind.Icon, one.Title, one.IsOn(client.Now) ? "En cours" : RealTime.When(one.StartsAt, client.Now));
            }
            if (!hasFeasts) Note(town, ref y, width, "Rien de prévu.");
            if (client.TownNotes.Count > 0)
            {
                y += 6f;
                Title(town, ref y, width, "Annonces");
                // La plus récente d'abord, trois au plus.
                for (int i = client.TownNotes.Count - 1; i >= Mathf.Max(0, client.TownNotes.Count - 3); i--)
                {
                    TownNote note = client.TownNotes[i];
                    Image card = Ui.Box(town, new Rect(0f, y, width, 100f), Pale);
                    Ui.Label(card.transform, new Rect(18f, 8f, width - 36f, 32f), Civic.DateOf(note.At), 22, Ui.Muted);
                    Text said = Ui.Label(card.transform, new Rect(18f, 40f, width - 36f, 60f), note.Text, 23, null, TextAnchor.UpperLeft);
                    float tall = said.preferredHeight;
                    said.rectTransform.sizeDelta = new Vector2(width - 36f, tall);
                    card.rectTransform.sizeDelta = new Vector2(width, tall + 54f);
                    y += tall + 62f;
                }
            }
            town.sizeDelta = new Vector2(width, y);
        }

        void Line(ref float y, float width, string icon, string title, string detail)
        {
            Transform row = Ui.Box(town, new Rect(0f, y, width, 88f), Ui.Card).transform;
            Ui.Icon(row, new Rect(20f, 22f, 44f, 44f), icon, Violet);
            Ui.Fit(Ui.Label(row, new Rect(82f, 6f, width - 92f, 40f), title, Ui.Body));
            Ui.Fit(Ui.Label(row, new Rect(82f, 44f, width - 92f, 36f), detail, Ui.Small, Ui.Muted));
            y += 96f;
        }
    }
}
