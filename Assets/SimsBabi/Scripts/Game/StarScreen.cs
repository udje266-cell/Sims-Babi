using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// UriStar, l'application des stars, sur le téléphone tourné comme UriMairie. À gauche, mon profil ; au milieu, la une, le classement ou les sorties à venir ;
    /// à droite, la fiche de la star choisie. Joueurs et personnages du jeu y sont mélangés.
    /// </summary>
    public sealed class StarScreen
    {
        const float Height = 820f, Pad = 22f, Notch = 52f, Widest = 1646f, Narrow = 1400f;
        const long RefreshMilliseconds = 20000;
        public static readonly Color Rose = new Color(0.78f, 0.07f, 0.35f);
        static readonly Color Bezel = new Color(0.043f, 0.067f, 0.094f), Rail = new Color(0.975f, 0.945f, 0.955f), Pale = new Color(0.992f, 0.902f, 0.933f), Track = new Color(0.86f, 0.8f, 0.83f), Gold = new Color(0.85f, 0.57f, 0.03f);
        static readonly Color Yes = new Color(0.05f, 0.42f, 0.2f), No = new Color(0.66f, 0.29f, 0.02f);
        static readonly string[] Tabs = { "À la une", "Classement", "Bientôt", "Scène" };
        const int StageTab = 3;

        readonly OnlineClient client;
        readonly World world;
        readonly FaceShelf faces;
        readonly RectTransform root;
        RectTransform body, list, card;
        float whole;
        int tab, versionBefore;
        string drawn = "", chosen = "";
        long refreshAt;

        public bool IsOpen => root.gameObject.activeSelf;

        /// <summary>L'instru que l'on écoute : « joueur numéro », ou vide.</summary>
        string heard = "";
        GroovePlayer player;

        public StarScreen(Transform parent, OnlineClient client, Shapes shapes)
        {
            this.client = client;
            world = client.World;
            faces = new FaceShelf(shapes);
            root = Ui.Fill(parent, "UriStar");
            root.gameObject.AddComponent<Daylight>();
            var veil = Ui.Fill(root, "Voile").gameObject.AddComponent<Image>();
            veil.color = Ui.Veil;
            Ui.MakeClickable(veil, Close);
            veil.GetComponent<Button>().transition = Selectable.Transition.None;
            player = root.gameObject.AddComponent<GroovePlayer>();
            root.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (body != null) UnityEngine.Object.Destroy(body.parent.gameObject);
            whole = Mathf.Min(Widest, Ui.Width - 2f * Ui.Margin - 28f);
            RectTransform shell = Ui.Anchored(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(whole + 28f, Height + 28f), Bezel, "Appareil couché");
            shell.GetComponent<Glass>().ShapeMetal(66f, new Color(0.96f, 0.97f, 0.98f), new Color(0.6f, 0.65f, 0.71f));
            Ui.Pane(shell, new Rect(6f, 6f, whole + 16f, Height + 16f), Bezel, 58f, Color.clear);
            body = Ui.Pane(shell, new Rect(14f, 14f, whole, Height), Ui.Window, 50f, Color.clear).rectTransform;
            root.gameObject.SetActive(true);
            versionBefore = client.Stars == null ? client.StarsVersion : -1;
            refreshAt = 0;
            list = card = null;
            chosen = drawn = "";
            Tick();
        }

        public void Close()
        {
            if (!IsOpen) return;
            heard = "";
            player.Stop();
            root.gameObject.SetActive(false);
            faces.Clear();
        }

        StarsView View => client.StarsVersion == versionBefore ? null : client.Stars;

        public void Tick()
        {
            if (!IsOpen) return;
            if (client.Now >= refreshAt && !client.IsWaitingFor(ActionKind.AskStars))
            {
                refreshAt = client.Now + RefreshMilliseconds;
                client.Do(ActionKind.AskStars);
            }
            // La première du classement s'affiche d'elle-même.
            if (chosen.Length == 0 && View != null && View.Ranking.Count > 0) Choose(View.Ranking[0].Id);
            string state = $"{client.StarsVersion} {View != null} {tab} {chosen} {world.Arts.Version} {heard} {(tab == StageTab ? world.Funds / 1000 : 0)} {(int)(world.Clock.TotalMinutes / 60.0)}";
            if (state != drawn)
            {
                drawn = state;
                Build(View);
            }
            faces.Tick();
        }

        void Choose(string id)
        {
            chosen = id;
            client.Do(ActionKind.SeeStar, id);
        }

        void Build(StarsView view)
        {
            float listAt = list != null ? list.anchoredPosition.y : 0f;
            list = card = null;
            Ui.Clear(body);
            Ui.Box(body, new Rect(14f, Height / 2f - 11f, 22f, 22f), Bezel, "_rond");
            float railWidth = whole < Narrow ? 290f : 340f, left = Notch + railWidth + Pad, rest = whole - left - 2f * Pad, middle = Mathf.Round(rest * 0.55f);
            BuildMine(Ui.Pane(body, new Rect(Notch, Pad, railWidth, Height - 2f * Pad), Rail, 34f, Color.clear).transform, railWidth, view);
            if (view == null) Ui.Label(body, new Rect(left, 0f, rest - Ui.Touch, Height), "On ouvre les pages people…", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
            else
            {
                float each = (middle - 10f * (Tabs.Length - 1)) / Tabs.Length;
                for (int i = 0; i < Tabs.Length; i++)
                {
                    int rank = i;
                    Ui.Tab(body, new Rect(left + i * (each + 10f), 18f, each, 76f), Tabs[i], tab == i, () =>
                    {
                        tab = rank;
                        list = null;
                        drawn = "";
                    });
                }
                const float top = 110f;
                list = Ui.Scroll(body, new Rect(left, top, middle, Height - top - Pad), new Vector2(middle, 100f));
                float y = 0f;
                if (tab == StageTab) BuildStage(ref y, middle, view);
                else if (tab == 1) foreach (StarRow one in view.Ranking) Ranked(ref y, middle, one, view.Ranking.IndexOf(one) + 1);
                else
                {
                    foreach (StarWork work in tab == 0 ? view.News : view.Soon) Released(ref y, middle, work, tab == 2);
                    if (y == 0f) Ui.Label(list, new Rect(6f, 6f, middle - 12f, 60f), "Rien de prévu pour l'instant.", Ui.Body, Ui.Muted);
                }
                list.sizeDelta = new Vector2(middle, y);
                list.anchoredPosition = new Vector2(0f, Mathf.Clamp(listAt, 0f, Mathf.Max(0f, y - (Height - top - Pad))));
                BuildCard(left + middle + Pad, rest - middle);
            }
            Ui.Button(body, new Rect(whole - Pad - Ui.Touch, 16f, Ui.Touch, Ui.Touch), null, Ui.Card, Close, Ui.Body, "fermer");
        }

        // ---------------------------------------------------------------- Mots

        static string Number(long value) => value >= 1000000 ? $"{value / 100000 / 10f:0.#} M" : value >= 10000 ? $"{value / 1000} 000" : value >= 1000 ? $"{value / 1000} {value % 1000:000}" : value.ToString();

        /// <summary>Une journée de jeu dure une heure réelle : c'est celle-là que l'on dit.</summary>
        string When(double at)
        {
            double hours = (world.Clock.TotalMinutes - at) / GameClock.MinutesPerDay;
            double all = Math.Abs(hours);
            string words = all < 1.0 ? $"{Math.Max(1, (int)(all * 60.0))} min" : all < 24.0 ? $"{(int)all} h" : $"{(int)(all / 24.0)} j";
            return hours >= 0.0 ? "Il y a " + words : "Dans " + words;
        }

        static string WordOf(Reception reception)
        {
            switch (reception)
            {
                case Reception.Flop: return "Bide";
                case Reception.Quiet: return "Discret";
                case Reception.Good: return "Bon accueil";
                case Reception.Hit: return "Succès";
                case Reception.Phenomenon: return "Phénomène";
                default: return "";
            }
        }

        static void Stars(Transform parent, float x, float y, float size, int count)
        {
            for (int i = 0; i < 5; i++) Ui.Icon(parent, new Rect(x + i * (size + 4f), y, size, size), "etoile", i < count ? Gold : Track);
        }

        // ---------------------------------------------------------------- Mon profil

        void BuildMine(Transform rail, float width, StarsView view)
        {
            const float face = 130f;
            Ui.Icon(Ui.Box(rail, new Rect(20f, 18f, 60f, 60f), Rose).transform, new Rect(8f, 8f, 44f, 44f), "etoile", Color.white);
            Ui.Fit(Ui.Label(rail, new Rect(94f, 18f, width - 104f, 60f), "UriStar", 32));
            Fame fame = world.Arts.Fame;
            faces.Show(rail, new Rect((width - face) / 2f, 92f, face, face), "moi", client.Look, 256, true);
            PaperCard.Shrink(Ui.Label(rail, new Rect(10f, 226f, width - 20f, 46f), client.PlayerName, Ui.Heading, null, TextAnchor.MiddleCenter));
            PaperCard.Shrink(Ui.Label(rail, new Rect(10f, 270f, width - 20f, 34f), Fame.TitleOf(fame.Stars), Ui.Small, Rose, TextAnchor.MiddleCenter));
            Stars(rail, (width - 5f * 34f - 16f) / 2f, 308f, 34f, fame.Stars);
            Ui.Bar(rail, new Rect(24f, 352f, width - 48f, 16f), Fame.ProgressOf(fame.Points), Rose);
            float half = (width - 38f) / 2f;
            Tile(0, 382f, "Ils te suivent", Number(Fame.FansOf(fame.Points)));
            Tile(1, 382f, "Ton image", Fame.ImageOf(fame.Image));
            Ui.Fit(Ui.Label(rail, new Rect(20f, 484f, width - 40f, 36f), view != null && view.MyRank > 0 ? $"{view.MyRank}{(view.MyRank == 1 ? "re" : "e")} place du classement" : "Pas encore classé", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter));
            float y = 526f;
            if (fame.Notes.Count == 0)
            {
                Ui.Label(rail, new Rect(20f, y, width - 40f, 200f), "Écris, peins, chante, filme-toi… ou commence tout de suite : touche « Scène » et accepte un premier rôle.", 23, Ui.Muted, TextAnchor.UpperLeft);
                return;
            }
            for (int i = fame.Notes.Count - 1; i >= Mathf.Max(0, fame.Notes.Count - 3); i--)
            {
                FameNote note = fame.Notes[i];
                Transform box = Ui.Box(rail, new Rect(14f, y, width - 28f, 76f), Color.white).transform;
                bool isUp = note.change >= 0f;
                Ui.Icon(box, new Rect(14f, 22f, 32f, 32f), isUp ? "monter" : "descendre", isUp ? Yes : No);
                Ui.Fit(Ui.Label(box, new Rect(56f, 4f, width - 28f - 68f, 68f), note.text, 22));
                y += 82f;
            }

            void Tile(int index, float top, string label, string value)
            {
                Transform box = Ui.Box(rail, new Rect(14f + index * (half + 10f), top, half, 94f), Color.white).transform;
                Ui.Fit(Ui.Label(box, new Rect(12f, 6f, half - 24f, 34f), label, 22, Ui.Muted));
                PaperCard.Shrink(Ui.Label(box, new Rect(12f, 40f, half - 24f, 46f), value, Ui.Body));
            }
        }

        // ---------------------------------------------------------------- Les listes

        void Ranked(ref float y, float width, StarRow one, int rank)
        {
            const float face = 72f, row = 104f;
            bool isMe = one.Id == client.PlayerId, isOn = one.Id == chosen;
            string id = one.Id;
            Image box = Ui.Box(list, new Rect(0f, y, width, row - 8f), isOn || isMe ? Pale : Ui.Card);
            Ui.Label(box.transform, new Rect(8f, 0f, 54f, row - 8f), rank.ToString(), Ui.Heading, rank <= 3 ? Gold : Ui.Muted, TextAnchor.MiddleCenter);
            faces.Show(box.transform, new Rect(66f, 12f, face, face), one.Id, one.Look, 128, true);
            float stars = 5f * 26f + 16f, room = width - 156f - stars - 24f;
            PaperCard.Shrink(Ui.Label(box.transform, new Rect(154f, 8f, room, 42f), isMe ? $"{one.Name} (toi)" : one.Name, Ui.Body));
            Ui.Fit(Ui.Label(box.transform, new Rect(154f, 50f, room, 36f), $"{one.Trade}, {Number(Fame.FansOf(one.Fame))} abonnés", 22, Ui.Muted));
            Stars(box.transform, width - stars - 14f, 35f, 26f, one.Stars);
            Ui.MakeClickable(box, () => Choose(id));
            y += row;
        }

        void Released(ref float y, float width, StarWork work, bool isComing)
        {
            const float row = 124f, badge = 170f;
            string id = work.StarId, word = WordOf(work.Reception);
            Image box = Ui.Box(list, new Rect(0f, y, width, row - 8f), id == client.PlayerId ? Pale : Ui.Card);
            Ui.Icon(Ui.Box(box.transform, new Rect(16f, 26f, 64f, 64f), Rose, "_rond").transform, new Rect(16f, 16f, 32f, 32f), IconOf(work.Kind), Color.white);
            float room = width - 96f - badge - 20f;
            PaperCard.Shrink(Ui.Label(box.transform, new Rect(96f, 8f, room, 42f), work.Title, Ui.Body));
            Ui.Fit(Ui.Label(box.transform, new Rect(96f, 48f, room, 32f), $"{work.Kind} de {work.StarName}", 23));
            Ui.Fit(Ui.Label(box.transform, new Rect(96f, 80f, room, 30f), isComing ? work.Style : work.Count.Length > 0 ? work.Count : work.Kind == "Toile" || work.Reception != Reception.Unknown ? work.Style : "Premiers chiffres bientôt", 21, Ui.Muted));
            Ui.Label(box.transform, new Rect(width - badge - 14f, 14f, badge, 36f), When(work.At), 22, Ui.Muted, TextAnchor.MiddleRight);
            if (word.Length > 0) Ui.Fit(Ui.Label(box.transform, new Rect(width - badge - 14f, 58f, badge, 40f), word, Ui.Small, work.Reception >= Reception.Good ? Yes : No, TextAnchor.MiddleRight));
            Ui.MakeClickable(box, () => Choose(id));
            y += row;
        }

        // ---------------------------------------------------------------- L'onglet Scène

        void Title(ref float y, float width, string text)
        {
            Ui.Label(list, new Rect(8f, y + 4f, width - 16f, 44f), text, Ui.Body, Rose);
            y += 54f;
        }

        /// <summary>Une ligne et ses boutons. Ce qui n'est pas encore possible dit pourquoi.</summary>
        void Line(ref float y, float width, string icon, string name, string detail, string problem, params (string Label, Action Do)[] buttons)
        {
            const float row = 110f, button = 168f;
            Image box = Ui.Box(list, new Rect(0f, y, width, row - 8f), Ui.Card);
            Ui.Icon(Ui.Box(box.transform, new Rect(14f, 21f, 60f, 60f), problem == null ? Rose : Track, "_rond").transform, new Rect(15f, 15f, 30f, 30f), icon, Color.white);
            float room = width - 92f - buttons.Length * (button + 8f) - 12f;
            PaperCard.Shrink(Ui.Label(box.transform, new Rect(90f, 6f, room, 42f), name, Ui.Body));
            Ui.Fit(Ui.Label(box.transform, new Rect(90f, 48f, room, 48f), problem ?? detail, 21, problem != null ? No : Ui.Muted, TextAnchor.UpperLeft));
            for (int i = 0; i < buttons.Length; i++)
            {
                Action act = buttons[i].Do;
                Ui.Button(box.transform, new Rect(width - (buttons.Length - i) * (button + 8f) - 4f, 7f, button, 88f), buttons[i].Label, problem == null ? i == buttons.Length - 1 ? Rose : Pale : Ui.Disabled, problem == null ? act : null, Ui.Small);
            }
            y += row;
        }

        void Leave(ActionKind kind, string text, int value = 0)
        {
            client.Do(kind, text, value);
            Close();
        }

        void BuildStage(ref float y, float width, StarsView view)
        {
            if (view.Live.Count > 0)
            {
                Title(ref y, width, "En ce moment");
                foreach (LiveShow live in view.Live)
                {
                    string id = live.StarId, words = live.Title.Length > 0 ? $"{live.Show}, « {live.Title} »" : live.Show;
                    if (live.CanJoin) Line(ref y, width, "tele", live.StarName, words, null, ("Regarder", () => Leave(ActionKind.WatchStar, id)), ("Jouer dedans", () => Leave(ActionKind.JoinShoot, id)));
                    else Line(ref y, width, "micro", live.StarName, words, null, ("Regarder", () => Leave(ActionKind.WatchStar, id)));
                }
            }
            Title(ref y, width, "À toi de jouer");
            foreach (ShowKind kind in Offered()) Offer(ref y, width, kind);
            Title(ref y, width, "Au cinéma");
            foreach (StarWork film in view.Films)
            {
                string text = film.StarId + "\n" + film.Title;
                Line(ref y, width, "tele", film.Title, $"{film.Style}, de {film.StarName}", world.Funds < ShowKind.CinemaTicket ? $"Le billet coûte {Ui.Money(ShowKind.CinemaTicket)}" : null, (Ui.Money(ShowKind.CinemaTicket), () => Leave(ActionKind.SeeFilm, text)));
            }
            Title(ref y, width, "Instrus de joueurs");
            foreach (BeatOffer beat in view.Beats)
            {
                string key = $"{beat.MakerId} {beat.Id}";
                Line(ref y, width, "radio", beat.Title, $"{beat.Style}, {beat.Words}, de {beat.MakerName}", null, (heard == key ? "Arrêter" : "Écouter", () =>
                {
                    bool wasOn = heard == key;
                    heard = wasOn ? "" : key;
                    if (wasOn) player.Stop();
                    else player.Play(beat.Tempo, beat.Groove);
                }), (Ui.Money(beat.Price), () => client.Do(ActionKind.BuyBeat, beat.MakerId, beat.Id)));
            }
            if (view.Beats.Count == 0) Ui.Label(list, new Rect(8f, y, width - 16f, 70f), "Personne n'en vend pour l'instant. Compose la tienne avec un petit studio chez toi.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            y += view.Beats.Count == 0 ? 76f : 0f;
        }

        /// <summary>Par métier et par lieu : le meilleur niveau déjà ouvert, puis le suivant, pour donner envie. Ce qui demande une œuvre ne se montre que si elle existe.</summary>
        List<ShowKind> Offered()
        {
            var offered = new List<ShowKind>();
            var groups = new List<ShowGenre>();
            foreach (ShowKind kind in ShowKind.All)
                if (!groups.Contains(kind.Genre)) groups.Add(kind.Genre);
            foreach (ShowGenre genre in groups)
            {
                ShowKind best = null, next = null;
                foreach (ShowKind kind in ShowKind.All)
                {
                    if (kind.Genre != genre) continue;
                    bool isOpen = world.Arts.Fame.Stars >= kind.Stars && world.Skills.Level(kind.Skill) >= kind.Level;
                    if (isOpen) best = kind;
                    else if (next == null) next = kind;
                }
                if (best != null && best.Art != null && world.Arts.RepertoireOf(best).Count == 0) continue;
                if (best != null) offered.Add(best);
                if (next != null && best != null) offered.Add(next);
            }
            return offered;
        }

        void Offer(ref float y, float width, ShowKind kind)
        {
            List<Work> own = world.Arts.RepertoireOf(kind);
            // Sa meilleure chanson, le sketch le moins joué.
            Work work = null;
            foreach (Work one in own)
                if (work == null || (kind.Genre == ShowGenre.Comedy ? one.plays < work.plays : one.quality > work.quality)) work = one;
            string id = kind.Id, problem = world.Arts.WhyCannotPlay(kind, work);
            int hire = Arts.HireOf(kind, work), number = work?.id ?? 0;
            string money = kind.Fee > 0 ? $"Payé {Ui.Money(kind.Fee)} environ." : hire > 0 ? $"{(kind.Seats > 0 ? "Location" : "Coût")} : {Ui.Money(hire)}." : "";
            Line(ref y, width, kind.Icon, kind.Name, (work != null ? $"« {work.title} ». " : kind.Words + ". ") + money, problem, ("Y aller", () => Leave(ActionKind.StartShow, id, number)));
        }

        static string IconOf(string kind)
        {
            switch (kind)
            {
                case "Livre": return "etudes";
                case "Chanson":
                case "Single": return "micro";
                case "Instru": return "radio";
                case "Film": return "tele";
                case "Spectacle": return "micro";
                case "Vidéo": return "lecture";
                default: return "crayon";
            }
        }

        // ---------------------------------------------------------------- La fiche

        void BuildCard(float x, float width)
        {
            StarCard shown = client.Star;
            if (shown == null || shown.Star.Id != chosen)
            {
                Ui.Label(body, new Rect(x, 120f, width, 200f), chosen.Length == 0 ? "Touche une star pour voir sa fiche." : "…", Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);
                return;
            }
            StarRow star = shown.Star;
            const float face = 132f, top = 118f;
            faces.Show(body, new Rect(x + 4f, top, face, face), "fiche " + star.Id, star.Look, 256, true);
            float side = x + face + 22f, room = width - face - 26f;
            PaperCard.Shrink(Ui.Label(body, new Rect(side, top, room, 46f), star.Name, Ui.Heading));
            Ui.Fit(Ui.Label(body, new Rect(side, top + 44f, room, 34f), star.IsPlayer ? $"{star.Trade}, joueur" : star.Trade, Ui.Small, Ui.Muted));
            Stars(body, side, top + 84f, 28f, star.Stars);
            float half = (width - 10f) / 2f, y = top + face + 14f;
            Tile(0, "Abonnés", Number(Fame.FansOf(star.Fame)));
            Tile(1, "Image", Fame.ImageOf(star.Image));
            y += 96f;
            Text words = Ui.Label(body, new Rect(x + 4f, y, width - 8f, 40f), shown.Words, 23, null, TextAnchor.UpperLeft);
            y += words.preferredHeight + 14f;
            words.rectTransform.sizeDelta = new Vector2(width - 8f, words.preferredHeight);
            card = Ui.Scroll(body, new Rect(x, y, width, Height - y - Pad), new Vector2(width, 100f));
            float at = 0f;
            foreach (StarWork work in shown.Works)
            {
                Image box = Ui.Box(card, new Rect(0f, at, width, 100f), Ui.Card);
                string word = WordOf(work.Reception), detail = string.Join(", ", new List<string> { When(work.At), work.Count, word }.FindAll(one => one.Length > 0));
                PaperCard.Shrink(Ui.Label(box.transform, new Rect(18f, 6f, width - 36f, 40f), work.Title, Ui.Body));
                Ui.Fit(Ui.Label(box.transform, new Rect(18f, 46f, width - 36f, 32f), $"{work.Kind}, {work.Style.ToLowerInvariant()}. {detail}", 21, Ui.Muted));
                float tall = 88f;
                if (work.About.Length > 0)
                {
                    Text about = Ui.Label(box.transform, new Rect(18f, 82f, width - 36f, 40f), work.About, 22, null, TextAnchor.UpperLeft);
                    about.rectTransform.sizeDelta = new Vector2(width - 36f, about.preferredHeight);
                    tall = 96f + about.preferredHeight;
                }
                box.rectTransform.sizeDelta = new Vector2(width, tall);
                at += tall + 8f;
            }
            if (at == 0f) Ui.Label(card, new Rect(6f, 0f, width - 12f, 60f), "Rien sorti pour l'instant.", Ui.Small, Ui.Muted);
            card.sizeDelta = new Vector2(width, at);

            void Tile(int index, string label, string value)
            {
                Transform box = Ui.Box(body, new Rect(x + index * (half + 10f), y, half, 86f), Pale).transform;
                Ui.Fit(Ui.Label(box, new Rect(16f, 4f, half - 32f, 34f), label, 22, Ui.Muted));
                PaperCard.Shrink(Ui.Label(box, new Rect(16f, 36f, half - 32f, 44f), value, Ui.Body));
            }
        }
    }
}
