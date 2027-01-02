using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Ses œuvres là où il les fait : livres, films et sketchs sur l'ordinateur, toiles au chevalet, chansons et instrus au petit studio, vidéos devant l'anneau lumineux ; et sa boîte aux lettres devant la maison. Tous les mots viennent de ArtKind.
    /// On choisit un nom et une description, rien d'autre à rédiger ; le personnage fait le reste, et le public décide.
    /// </summary>
    public sealed class ArtScreen
    {
        const float Width = 1240f, Height = 800f, Head = 92f, Pad = 24f, Side = 430f, Row = 118f, Foot = Ui.Touch + 2f * Pad;

        enum Page { Works, New, Send }

        readonly OnlineClient client;
        readonly World world;
        readonly RectTransform panel;
        Art art;
        Page page;

        /// <summary>Devant la boîte aux lettres : seulement les livres imprimés et le courrier.</summary>
        bool isMail;

        /// <summary>L'ordinateur ou le chevalet touché.</summary>
        int seat;
        int chosen, style, size, idea;
        string title = "", about = "", drawn = "", said = "";

        /// <summary>Le rythme posé sur les pads, puis l'instru choisie pour la chanson (0 : un rythme tout fait).</summary>
        int groove, beat;
        readonly GroovePlayer player;
        bool isSureToDrop;
        RectTransform list;

        public bool IsOpen => panel.gameObject.activeSelf;

        public ArtScreen(Transform parent, OnlineClient client)
        {
            this.client = client;
            world = client.World;
            panel = Ui.Anchored(parent, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(Width, Height), Ui.Window, "Atelier");
            player = panel.gameObject.AddComponent<GroovePlayer>();
            panel.gameObject.SetActive(false);
        }

        ArtKind Kind => ArtKind.Of(art);

        public void Open(Art wanted, Furniture at)
        {
            isMail = false;
            seat = Protocol.Encode(at.Origin);
            Show(wanted);
        }

        public void OpenMailbox()
        {
            isMail = true;
            Show(Art.Book);
        }

        void Show(Art wanted)
        {
            art = wanted;
            page = Page.Works;
            said = "";
            isSureToDrop = false;
            list = null;
            List<Work> mine = Mine();
            chosen = mine.Count > 0 ? mine[0].id : 0;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            Draw();
        }

        public void Close()
        {
            player.Stop();
            panel.gameObject.SetActive(false);
        }

        /// <summary>La plus récente d'abord.</summary>
        List<Work> Mine()
        {
            var mine = new List<Work>();
            for (int i = world.Arts.Works.Count - 1; i >= 0; i--)
            {
                Work work = world.Arts.Works[i];
                if (work.art == art && (!isMail || work.stage == WorkStage.Printed || work.isByPost || work.word.Length > 0)) mine.Add(work);
            }
            return mine;
        }

        string State => $"{world.Arts.Version} {world.Funds} {(int)(world.Clock.TotalMinutes / 30.0)} {world.Skills.Level(Kind.Skill)}";

        public void Tick()
        {
            // Pendant qu'il tape le titre, la page ne se refait pas sous ses doigts.
            if (IsOpen && page != Page.New && drawn != State) Draw();
        }

        void Go(Page next)
        {
            page = next;
            player.Stop();
            said = "";
            isSureToDrop = false;
            Draw();
        }

        // ---------------------------------------------------------------- Dessin

        void Draw()
        {
            drawn = State;
            float at = list != null ? list.anchoredPosition.y : 0f;
            list = null;
            Ui.Clear(panel);
            Ui.Icon(panel, new Rect(26f, 20f, 50f, 50f), isMail ? "message" : Kind.Icon, Ui.Accent);
            int stars = world.Arts.Fame.Stars, level = world.Skills.Level(Kind.Skill);
            string head = isMail ? "Ma boîte aux lettres" : page == Page.New ? Kind.NewTitle : page == Page.Send ? "Où l'envoyer ?" : Kind.Mine;
            Ui.Label(panel, new Rect(92f, 0f, 560f, Head), head, Ui.Heading);
            PaperCard.Shrink(Ui.Label(panel, new Rect(560f, 0f, Width - 560f - Ui.Touch - 30f, Head), $"{Kind.Trade} niveau {level}  ·  {Fame.TitleOf(stars)}", Ui.Small, Ui.Muted, TextAnchor.MiddleRight));
            Ui.CloseButton(panel, Width, Close);
            if (page == Page.New) DrawNew();
            else
            {
                DrawList(at);
                Work work = world.Arts.Find(chosen);
                if (work == null || work.art != art) DrawEmpty();
                else if (page == Page.Send) DrawOutlets(work);
                else DrawWork(work);
            }
        }

        const float Right = Side + 2f * Pad, Inside = Width - Right - Pad;

        void DrawList(float at)
        {
            float foot = isMail ? Pad : Foot;
            list = Ui.Scroll(panel, new Rect(Pad, Head + 16f, Side, Height - Head - 16f - foot), new Vector2(Side, 100f));
            float y = 0f;
            foreach (Work work in Mine())
            {
                int id = work.id;
                bool isOn = id == chosen;
                Image card = Ui.Box(list, new Rect(0f, y, Side, Row - 10f), isOn ? Ui.Selected : Ui.Card);
                Color ink = isOn ? Ui.Ink : Color.white, soft = isOn ? Ui.Ink : Ui.Muted;
                PaperCard.Shrink(Ui.Label(card.transform, new Rect(20f, 8f, Side - 40f, 46f), work.title, Ui.Body, ink));
                PaperCard.Shrink(Ui.Label(card.transform, new Rect(20f, 54f, Side - 40f, 40f), ShortState(work), Ui.Small, soft));
                Ui.MakeClickable(card, () =>
                {
                    chosen = id;
                    Go(Page.Works);
                });
                y += Row;
            }
            if (y == 0f) Ui.Label(list, new Rect(10f, 10f, Side - 20f, 120f), isMail ? "Rien pour l'instant." : Kind.None, Ui.Body, Ui.Muted, TextAnchor.UpperLeft);
            list.sizeDelta = new Vector2(Side, Mathf.Max(y, 100f));
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(at, 0f, Mathf.Max(0f, y - (Height - Head - 16f - foot))));
            if (isMail) return;
            Work making = world.Arts.Making(art);
            Ui.Button(panel, new Rect(Pad, Height - Ui.Touch - Pad, Side, Ui.Touch), Kind.New, making == null ? Ui.Accent : Ui.Disabled, () =>
            {
                if (making != null)
                {
                    chosen = making.id;
                    Go(Page.Works);
                    return;
                }
                title = about = "";
                style = 0;
                size = art == Art.Book ? 1 : 0;
                groove = Groove.Of(0);
                beat = 0;
                Go(Page.New);
            }, Ui.Body, "crayon");
        }

        static string ShortState(Work work)
        {
            switch (work.stage)
            {
                case WorkStage.Making: return $"En cours, {(int)(100f * work.done / work.Kind.SizeOf(work).Minutes)} %";
                case WorkStage.Ready:
                    return work.isBought ? $"De {work.maker}" : work.refusedBy.Count > 0 ? "À proposer ailleurs" : work.art == Art.Film && !work.isShot ? "Scénario fini, à tourner" : work.Kind.IsStaged ? $"À jouer, {Arts.MostPlays - work.plays} soirs" : work.Kind.IsReleased ? "Prêt à sortir" : "À vendre";
                case WorkStage.Printed: return "Imprimé, à poster";
                case WorkStage.Sent: return "Attend une réponse";
                case WorkStage.Accepted: return work.Kind.IsReleased ? "Accepté, sort demain" : "Attend le vernissage";
                case WorkStage.Out: return work.Kind.IsReleased ? $"{work.Kind.OutWord}, {Arts.Count(work.sold)} {work.Kind.Unit}" : work.Kind.OutWord;
                default:
                    return work.Kind.IsReleased ? $"{Arts.Count(work.sold)} {work.Kind.Unit}, {Arts.NameOf(work.reception)}" : work.earned > 0 ? $"{(work.Kind.IsStaged ? "Joué" : "Vendue")}, {Ui.Money(work.earned)}" : "Utilisée";
            }
        }

        void DrawEmpty()
        {
            Ui.Label(panel, new Rect(Right, Head + 40f, Inside, 300f), isMail
                ? "Un livre imprimé chez toi se poste ici, et les réponses des éditeurs y arrivent.\n\nImprime ton livre avec une imprimante, puis reviens."
                : Kind.Hint, Ui.Body, Ui.Muted, TextAnchor.UpperLeft);
        }

        float Words(float y, string words, int letters, Color? color = null, float room = Inside)
        {
            Text text = Ui.Label(panel, new Rect(Right, y, room, 40f), words, letters, color, TextAnchor.UpperLeft);
            float tall = text.preferredHeight;
            text.rectTransform.sizeDelta = new Vector2(room, tall);
            return y + tall;
        }

        /// <summary>« 1 h », « 25 min » : une journée de jeu dure une heure réelle.</summary>
        string Left(double at)
        {
            double minutes = Math.Max(1.0, (at - world.Clock.TotalMinutes) / GameClock.MinutesPerDay * 60.0);
            return minutes >= 90.0 ? $"{Math.Round(minutes / 60.0)} h" : $"{Math.Ceiling(minutes)} min";
        }

        void DrawWork(Work work)
        {
            ArtKind kind = work.Kind;
            float y = Head + 22f;
            y = Words(y, work.title, Ui.Title) + 4f;
            y = Words(y, $"{kind.SizeOf(work).Name}, {kind.StyleOf(work).ToLowerInvariant()}", Ui.Small, Ui.Muted) + 14f;
            if (work.about.Length > 0) y = Words(y, work.about, Ui.Small) + 16f;
            if (work.stage > WorkStage.Making) y = Words(y, $"Ton avis : {Arts.QualityOf(work)}{(work.isReread && !work.isBought ? ", " + kind.Polished : "")}.", Ui.Small, Ui.Muted) + 14f;
            if (work.beat.Length > 0) y = Words(y, $"Sur l'instru « {work.beat} »{(work.maker.Length > 0 ? $" de {work.maker}, qui touche {Arts.BeatPercent} %" : "")}.", Ui.Small, Ui.Muted) + 10f;
            if (work.art == Art.Film && work.partners.Count > 0) y = Words(y, "Avec " + string.Join(", ", work.partners.ConvertAll(one => one.name)) + ".", Ui.Small, Ui.Muted) + 10f;
            if (work.word.Length > 0 && work.Outlet == null) y = Words(y, work.word, Ui.Small, Ui.GoldEdge) + 14f;
            if (work.word.Length > 0 && work.Outlet != null) y = Words(y, $"{work.Outlet.Name} : « {work.word} »", Ui.Small, Ui.GoldEdge) + 14f;

            switch (work.stage)
            {
                case WorkStage.Making:
                    float minutes = kind.SizeOf(work).Minutes;
                    Ui.Bar(panel, new Rect(Right, y + 6f, Inside, 24f), work.done / minutes, Ui.Accent);
                    Words(y + 44f, $"Encore {RealMinutes(minutes - work.done)}. Si tu t'arrêtes, ce qui est fait reste fait.", Ui.Small, Ui.Muted);
                    Foots(Act(kind.MakeWord, kind.Make), DropButton(work));
                    break;
                case WorkStage.Ready:
                case WorkStage.Printed:
                    if (isMail)
                    {
                        if (work.stage == WorkStage.Printed) Foots((Label: "Choisir l'éditeur", IsMain: true, Do: () => Go(Page.Send)));
                        break;
                    }
                    if (work.art == Art.Book && work.stage == WorkStage.Printed) y = Words(y, "Ton manuscrit est prêt : poste-le dans ta boîte aux lettres, devant ta maison. Les éditeurs le lisent mieux sur papier.", Ui.Small) + 10f;
                    var buttons = new List<(string Label, bool IsMain, Action Do)>();
                    if (work.art == Art.Film && !work.isShot) y = Words(y, $"Le tournage coûte {Ui.Money(kind.SizeOf(work).ShootCost)}. Sur ton téléphone : UriStar, onglet Scène, « Tourner mon film ». Tes amis peuvent y jouer.", Ui.Small) + 10f;
                    else if (kind.IsStaged) y = Words(y, "Sur ton téléphone : UriStar, onglet Scène. Une soirée au maquis suffit pour commencer.", Ui.Small) + 10f;
                    else if (work.isBought) y = Words(y, "Choisis-la en commençant une chanson.", Ui.Small) + 10f;
                    else buttons.Add((kind.SendWord, true, () => Go(Page.Send)));
                    if (work.groove != 0) buttons.Add((player.IsOn ? "Arrêter" : "Écouter", false, () => Listen(work.style, work.groove)));
                    if (!work.isReread && !work.isBought && work.stage == WorkStage.Ready && (work.art != Art.Film || work.isShot)) buttons.Add(Act(kind.PolishWord, kind.Polish, buttons.Count == 0));
                    if (work.art == Art.Book && work.stage == WorkStage.Ready) buttons.Add(("Imprimer", false, () => Print()));
                    buttons.Add(DropButton(work));
                    Foots(buttons.ToArray());
                    break;
                case WorkStage.Sent:
                    Words(y, $"{work.Outlet?.Name} {(work.art == Art.Book ? "le lit" : work.art == Art.Song ? "l'écoute" : "regarde")}. Réponse dans {Left(work.due)} environ.", Ui.Small);
                    break;
                case WorkStage.Accepted:
                    Words(y, kind.IsReleased ? $"Sortie dans {Left(work.due)}." : world.Arts.OpensAt >= 0 ? $"Vernissage dans {Left(world.Arts.OpensAt)}." : "Le vernissage a lieu dès que la galerie a trois de tes toiles.", Ui.Small);
                    break;
                default:
                    DrawSales(work, y);
                    break;
            }
        }

        static string RealMinutes(float minutes)
        {
            int seconds = Mathf.CeilToInt(minutes / (float)SharedTime.GameMinutesPerSecond);
            return seconds < 60 ? $"{seconds} s" : $"{Mathf.CeilToInt(seconds / 60f)} min";
        }

        void DrawSales(Work work, float y)
        {
            if (!work.Kind.IsReleased)
            {
                if (work.stage == WorkStage.Out && work.art == Art.Beat)
                {
                    Words(y, work.outlet == Outlet.PlayersMarket ? $"Proposée aux joueurs, à {Ui.Money(work.price)} : ils la voient dans UriStar. Tu peux la retirer." : $"En vente, à {Ui.Money(work.price)}. Un artiste finit toujours par la prendre.", Ui.Body);
                    if (work.outlet == Outlet.PlayersMarket) Foots((player.IsOn ? "Arrêter" : "Écouter", false, () => Listen(work.style, work.groove)), DropButton(work));
                    return;
                }
                Words(y, work.stage == WorkStage.Done ? work.Kind.IsStaged ? $"Ce sketch t'a rapporté {Ui.Money(work.earned)}." : work.earned > 0 ? $"Vendue, {Ui.Money(work.earned)} pour toi." : work.word.Length > 0 ? "" : "Elle a déjà servi." : $"Exposée au bord de la route, à {Ui.Money(work.price)}. Un passant finit toujours par s'arrêter.", Ui.Body);
                return;
            }
            float third = (Inside - 24f) / 3f;
            void Tile(int index, string label, string value, Color? color = null)
            {
                Transform box = Ui.Box(panel, new Rect(Right + index * (third + 12f), y, third, 112f), Ui.Card).transform;
                Ui.Fit(Ui.Label(box, new Rect(16f, 8f, third - 32f, 36f), label, Ui.Small, Ui.Muted));
                PaperCard.Shrink(Ui.Label(box, new Rect(16f, 46f, third - 32f, 54f), value, Ui.Heading, color));
            }
            Tile(0, char.ToUpperInvariant(work.Kind.Unit[0]) + work.Kind.Unit.Substring(1), Arts.Count(work.sold));
            Tile(1, "Pour toi", Ui.Money(work.earned), Ui.GoldEdge);
            Tile(2, "Le public", work.Seen == Reception.Unknown ? "Hésite encore" : Verdict(work.Seen), work.Seen >= Reception.Good ? Ui.Gain : work.Seen == Reception.Flop ? Ui.Warning : (Color?)null);
            y += 130f;
            Ui.Bar(panel, new Rect(Right, y, Inside, 20f), work.stage == WorkStage.Done ? 1f : work.day / (float)work.Kind.Days, Ui.Accent);
            Words(y + 34f, work.stage == WorkStage.Done ? work.Kind.EndWord
                : work.Seen == Reception.Unknown ? $"Le verdict tombe dans {Left(work.outAt + work.Kind.Verdict * GameClock.MinutesPerDay)}, avec ton premier argent." : "Cela continue encore un peu, puis tu touches le reste.", Ui.Small, Ui.Muted);
        }

        static string Verdict(Reception reception)
        {
            switch (reception)
            {
                case Reception.Flop: return "Bide";
                case Reception.Quiet: return "Discret";
                case Reception.Good: return "Bon accueil";
                case Reception.Hit: return "Succès";
                default: return "Phénomène !";
            }
        }

        // ---------------------------------------------------------------- Boutons du bas

        void Foots(params (string Label, bool IsMain, Action Do)[] buttons)
        {
            if (said.Length > 0) Ui.Label(panel, new Rect(Right, Height - Ui.Touch - Pad - 54f, Inside, 44f), said, Ui.Small, Ui.Warning);
            float each = (Inside - (buttons.Length - 1) * 12f) / buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
                Ui.Button(panel, new Rect(Right + i * (each + 12f), Height - Ui.Touch - Pad, each, Ui.Touch), buttons[i].Label, buttons[i].IsMain ? Ui.Accent : Ui.Card, buttons[i].Do, buttons.Length > 3 ? Ui.Small : Ui.Body);
        }

        /// <summary>Le personnage va s'asseoir, ou se met devant son chevalet ; la fenêtre se range pour qu'on le voie faire.</summary>
        (string, bool, Action) Act(string label, Craft craft, bool isMain = true) => (label, isMain, () =>
        {
            Furniture item = world.ToolFor(craft, world.FurnitureAt(Protocol.DecodeCell(seat)));
            int rank = item == null ? -1 : FurnitureUse.RankOf(item.Definition, craft);
            string problem = rank < 0 ? Missing(craft) : world.WhyCannotUse(item, null, FurnitureUse.At(item.Definition, rank));
            if (problem == null)
            {
                client.Do(ActionKind.UseFurniture, rank.ToString(), Protocol.Encode(item.Origin));
                Close();
                return;
            }
            said = problem;
            Draw();
        });

        /// <summary>Le meuble qui manque chez lui, et où le trouver.</summary>
        static string Missing(Craft craft)
        {
            switch (craft)
            {
                case Craft.Sing: return "Il te faut un petit studio chez toi, ou une séance au studio : UriStar, onglet Scène.";
                case Craft.Mix: return "Il te faut un ordinateur ou un petit studio chez toi.";
                case Craft.Compose:
                case Craft.Tune: return "Il te faut un petit studio chez toi.";
                case Craft.Paint:
                case Craft.Retouch: return "Il te faut un chevalet chez toi.";
                case Craft.Shoot:
                case Craft.Cut: return "Il te faut un anneau lumineux chez toi.";
                default: return "Il te faut un ordinateur chez toi.";
            }
        }

        void Print()
        {
            foreach (Furniture item in world.Furniture)
            {
                int rank = FurnitureUse.RankOf(item.Definition, Craft.Print);
                if (rank < 0) continue;
                said = world.WhyCannotUse(item, null, FurnitureUse.At(item.Definition, rank)) ?? "";
                if (said.Length > 0) break;
                client.Do(ActionKind.UseFurniture, rank.ToString(), Protocol.Encode(item.Origin));
                Close();
                return;
            }
            if (said.Length == 0) said = "Il te faut une imprimante : rayon Bureau de la boutique.";
            Draw();
        }

        (string, bool, Action) DropButton(Work work) => (isSureToDrop ? "Oui, jeter" : "Jeter", false, () =>
        {
            if (isSureToDrop) client.Do(ActionKind.DropWork, "", work.id);
            isSureToDrop = !isSureToDrop;
            Draw();
        });

        // ---------------------------------------------------------------- Où l'envoyer

        void DrawOutlets(Work work)
        {
            float y = Head + 20f;
            y = Words(y, $"« {work.title} »", Ui.Heading) + 12f;
            foreach (Outlet outlet in Outlet.All)
            {
                if (outlet.Art != art || isMail && outlet.IsAlone) continue;
                string id = outlet.Id, problem = world.Arts.WhyCannotSend(work, outlet, isMail);
                Transform card = Ui.Box(panel, new Rect(Right, y, Inside, 118f), Ui.Card).transform;
                const float button = 190f;
                PaperCard.Shrink(Ui.Label(card, new Rect(20f, 8f, Inside - button - 50f, 46f), outlet.Name, Ui.Body));
                Ui.Fit(Ui.Label(card, new Rect(20f, 52f, Inside - button - 50f, 62f), problem ?? outlet.Words, 22, problem != null ? Ui.Warning : Ui.Muted, TextAnchor.UpperLeft));
                Ui.Button(card, new Rect(Inside - button - 12f, 13f, button, Ui.Touch), isMail ? "Poster" : "Choisir", problem == null ? Ui.Accent : Ui.Disabled, () =>
                {
                    if (problem != null) return;
                    client.Do(isMail ? ActionKind.PostWork : ActionKind.SendWork, id, work.id);
                    Go(Page.Works);
                }, Ui.Body);
                y += 128f;
            }
            if (isMail) Words(y + 4f, $"Timbres : {Ui.Money(Arts.StampPrice)}. Plus long que le mail, mais mieux lu.", Ui.Small, Ui.Muted);
            else Ui.Button(panel, new Rect(Right, Height - Ui.Touch - Pad, 240f, Ui.Touch), "Retour", Ui.Card, () => Go(Page.Works), Ui.Body);
        }

        // ---------------------------------------------------------------- Une nouvelle œuvre

        void DrawNew()
        {
            const float half = (Width - 3f * Pad) / 2f;
            bool isFree = client.MayWrite;
            float y = Head + 18f;
            Ui.Label(panel, new Rect(Pad, y, half, 40f), Kind.NameIt.Contains("titre") ? "Le titre" : "Son nom", Ui.Small, Ui.Muted);
            Ui.Label(panel, new Rect(2f * Pad + half, y, half, 40f), art == Art.Beat ? "Ton rythme : touche les pads" : "Sa description, pour les autres joueurs", Ui.Small, Ui.Muted);
            y += 42f;
            InputField name = Field(new Rect(Pad, y, half - 190f, Ui.Touch), title, Kind.NameIt, Arts.MaxTitle, false, text => title = text);
            name.interactable = isFree;
            Ui.Button(panel, new Rect(Pad + half - 178f, y, 178f, Ui.Touch), "Une idée", Ui.Card, () =>
            {
                title = Kind.Titles[(idea++ + world.Arts.Works.Count * 3) % Kind.Titles.Length];
                Draw();
            }, Ui.Body);
            if (art == Art.Beat) DrawPads(2f * Pad + half, y, half);
            else
            {
                InputField words = Field(new Rect(2f * Pad + half, y, half, 2f * Ui.Touch + 50f), about, isFree ? "De quoi ça parle ?" : "", Arts.MaxAbout, true, text => about = text);
                words.interactable = isFree;
            }
            y += Ui.Touch + 12f;
            if (art == Art.Beat)
            {
                Ui.Button(panel, new Rect(Pad, y, half - 190f, Ui.Touch), player.IsOn ? "Arrêter" : "Écouter", Ui.Card, () => Listen(style, groove), Ui.Body, player.IsOn ? "pause" : "lecture");
                Ui.Button(panel, new Rect(Pad + half - 178f, y, 178f, Ui.Touch), "Modèle", Ui.Card, () => SetGroove(Groove.Of(style)), Ui.Body);
                float score = Groove.ScoreOf(style, groove);
                Ui.Label(panel, new Rect(Pad, y + Ui.Touch + 4f, half, 40f), Groove.WordOf(score) + ".", Ui.Small, score >= 0.6f ? Ui.Gain : Ui.Muted);
            }
            else if (art == Art.Song) Ui.Button(panel, new Rect(Pad, y, half, Ui.Touch), BeatLabel, Ui.Card, NextBeat, Ui.Body, "radio");
            else if (!isFree) Ui.Label(panel, new Rect(Pad, y, half, 40f), "Touche « Une idée » pour changer de titre.", Ui.Small, Ui.Muted);

            y = Head + 18f + 42f + 2f * Ui.Touch + 64f;
            float each = (Width - 2f * Pad - 3f * 10f) / 4f;
            for (int i = 0; i < Kind.Styles.Length; i++)
            {
                int rank = i;
                Ui.Tab(panel, new Rect(Pad + i % 4 * (each + 10f), y + i / 4 * 82f, each, 76f), Kind.Styles[i], style == i, () =>
                {
                    style = rank;
                    if (art == Art.Beat) SetGroove(Groove.Of(rank));
                    Draw();
                });
            }
            y += 2f * 82f + 10f;
            each = (Width - 2f * Pad - 2f * 10f) / 3f;
            for (int i = 0; i < Kind.Sizes.Length; i++)
            {
                int rank = i;
                WorkSize one = Kind.Sizes[i];
                Image card = Ui.Box(panel, new Rect(Pad + i * (each + 10f), y, each, 96f), size == i ? Ui.Selected : Ui.Card);
                Color ink = size == i ? Ui.Ink : Color.white;
                Ui.Fit(Ui.Label(card.transform, new Rect(18f, 6f, each - 36f, 42f), one.Name, Ui.Body, ink));
                Ui.Fit(Ui.Label(card.transform, new Rect(18f, 48f, each - 36f, 38f), $"{RealMinutes(one.Minutes)}{DetailOf(one)}", Ui.Small, size == i ? Ui.Ink : Ui.Muted));
                Ui.MakeClickable(card, () =>
                {
                    size = rank;
                    Draw();
                });
            }
            if (said.Length > 0) Ui.Label(panel, new Rect(Pad + 260f, Height - Ui.Touch - Pad, Width - 2f * Pad - 260f - 412f, Ui.Touch), said, Ui.Small, Ui.Warning);
            Ui.Button(panel, new Rect(Pad, Height - Ui.Touch - Pad, 240f, Ui.Touch), "Retour", Ui.Card, () => Go(Page.Works), Ui.Body);
            Ui.Button(panel, new Rect(Width - Pad - 400f, Height - Ui.Touch - Pad, 400f, Ui.Touch), "Commencer", Ui.Accent, () =>
            {
                string name2 = title.Trim();
                said = name2.Length < Arts.MinTitle ? "Il lui faut un nom." : world.Arts.WhyCannotStart(art, size) ?? "";
                if (said.Length > 0)
                {
                    Draw();
                    return;
                }
                client.Do(ActionKind.StartWork, $"{name2}\n{(art == Art.Beat ? groove : beat)}\n{about.Trim()}", Protocol.EncodeWork(art, style, size));
                chosen = -1;
                Go(Page.Works);
            }, Ui.Body);
        }

        string DetailOf(WorkSize one)
        {
            switch (art)
            {
                case Art.Book: return $" de travail, vendu {Ui.Money(one.Price)}";
                case Art.Painting: return $" de travail, toile à {Ui.Money(one.Cost)}";
                case Art.Film: return $", puis tournage à {Ui.Money(one.ShootCost)}";
                case Art.Clip: return one.Stars == 0 ? " de tournage" : world.Arts.Fame.Stars == 0 ? ", dès une étoile" : $", payée {Ui.Money(world.Arts.BrandFee(one))}";
                default: return " de travail";
            }
        }

        // ---------------------------------------------------------------- Les pads et l'instru

        static readonly Color[] PadColors = { new Color(0.93f, 0.36f, 0.3f), new Color(0.96f, 0.73f, 0.2f), new Color(0.3f, 0.78f, 0.86f), new Color(0.62f, 0.45f, 0.93f) };

        void DrawPads(float x, float y, float width)
        {
            const float name = 100f, tall = 54f, gap = 6f;
            float each = (width - name) / Groove.Steps;
            for (int track = 0; track < Groove.Tracks; track++)
            {
                Ui.Fit(Ui.Label(panel, new Rect(x, y + track * (tall + gap), name - 8f, tall), Groove.Names[track], Ui.Small, Ui.Muted));
                for (int step = 0; step < Groove.Steps; step++)
                {
                    int line = track, column = step;
                    bool isOn = Groove.IsOn(groove, track, step);
                    Image pad = Ui.Box(panel, new Rect(x + name + step * each, y + track * (tall + gap), each - gap, tall), isOn ? PadColors[track] : step % 4 == 0 ? Ui.Selected * new Color(1f, 1f, 1f, 0.28f) : Ui.Card);
                    Ui.MakeClickable(pad, () => SetGroove(Groove.Toggle(groove, line, column)));
                }
            }
        }

        void SetGroove(int wanted)
        {
            groove = wanted;
            if (player.IsOn) player.Play(style, groove);
            Draw();
        }

        void Listen(int rhythm, int pattern)
        {
            if (player.IsOn) player.Stop();
            else player.Play(rhythm, pattern);
            Draw();
        }

        string BeatLabel
        {
            get
            {
                Work one = beat == 0 ? null : world.Arts.Find(beat);
                return one != null ? $"Instru : {one.title}" : world.Arts.Beats.Count > 0 ? "Instru : rythme tout fait" : "Rythme tout fait (compose ou achète une instru)";
            }
        }

        /// <summary>L'instru suivante, et on l'entend.</summary>
        void NextBeat()
        {
            List<Work> beats = world.Arts.Beats;
            int at = beats.FindIndex(one => one.id == beat) + 1;
            beat = at < beats.Count ? beats[at].id : 0;
            Work chosenBeat = beat == 0 ? null : beats[at];
            if (beats.Count > 0) player.Play(chosenBeat?.style ?? style, chosenBeat?.groove ?? Groove.Of(style));
            Draw();
        }

        InputField Field(Rect area, string typed, string invitation, int limit, bool isLong, Action<string> onType)
        {
            Image box = Ui.Box(panel, area, Ui.Card);
            box.raycastTarget = true;
            var field = box.gameObject.AddComponent<InputField>();
            var place = new Rect(22f, isLong ? 16f : 0f, area.width - 44f, area.height - (isLong ? 32f : 0f));
            TextAnchor side = isLong ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            field.textComponent = Ui.Label(box.transform, place, "", Ui.Body, null, side);
            field.placeholder = Ui.Label(box.transform, place, invitation, Ui.Body, Ui.Muted, side);
            if (isLong) field.lineType = InputField.LineType.MultiLineSubmit;
            field.customCaretColor = true;
            field.caretColor = Color.white;
            field.characterLimit = limit;
            field.text = typed;
            field.onValueChanged.AddListener(text => onType(text.Replace('\n', ' ')));
            return field;
        }
    }
}
