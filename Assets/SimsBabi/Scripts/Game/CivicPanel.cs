using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// « La vie de la commune », à l'accueil d'une mairie : le maire, l'élection, le budget public et les travaux.
    /// À gauche, le maire ; à droite, trois rubriques, l'ouverture d'une entreprise (CivicCompany.cs), une fête à organiser (CivicFestival.cs), et le permis de construire pour qui a un terrain nu dans la commune. Le serveur dit ce qui est permis, et pourquoi quand ça ne l'est pas.
    /// </summary>
    public sealed partial class CivicPanel
    {
        enum Tab { Town, Race, Budget, Permit, Company, Feast }

        const float Height = 808f, Pad = 24f, Gap = 10f, Head = 132f, CompactWidth = 1500f;
        const long RefreshMilliseconds = 20000, MinuteMilliseconds = 60000, DayMilliseconds = 86400000;
        static readonly Color Rail = new Color(0.945f, 0.955f, 0.97f), Chosen = new Color(0.886f, 0.922f, 0.992f);
        static readonly string[] Months = { "janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre" };
        static readonly ActionKind[] Actions = { ActionKind.RunForMayor, ActionKind.QuitRace, ActionKind.VoteMayor, ActionKind.SetTax, ActionKind.OrderWork, ActionKind.VoteRecall, ActionKind.AskPermit, ActionKind.CreateCompany, ActionKind.PlanFestival, ActionKind.CancelFestival };

        /// <summary>Un choix qui engage : il se confirme avant de partir au serveur.</summary>
        sealed class Choice
        {
            public string Title, Words, Yes;
            public Color Color;
            public Action Act;
        }

        readonly OnlineClient client;
        readonly FaceShelf faces;
        readonly CarPicture photos;
        readonly RectTransform root, side, body;
        readonly float sideWidth, width;
        readonly List<string> promises = new List<string>();

        Tab tab;
        Choice choice;
        RectTransform list;
        RacePhase phase;
        string drawn = "";
        int versionBefore, tax;
        long refreshAt;

        public bool IsOpen => root.gameObject.activeSelf;

        public CivicPanel(Transform parent, OnlineClient client, Shapes shapes)
        {
            this.client = client;
            faces = new FaceShelf(shapes);
            photos = new CarPicture(shapes);
            root = Ui.Fill(parent, "Mairie");
            root.gameObject.AddComponent<Daylight>();
            // Derrière la fenêtre, pas autour : sinon toucher la fiche elle-même la fermerait.
            var veil = Ui.Fill(root, "Voile").gameObject.AddComponent<Image>();
            veil.color = Ui.Veil;
            Ui.MakeClickable(veil, Close);
            veil.GetComponent<Button>().transition = Selectable.Transition.None;
            float whole = Mathf.Min(1560f, Ui.Width - 2f * Ui.Margin);
            sideWidth = Ui.Width < CompactWidth ? 340f : 400f;
            width = whole - sideWidth;
            RectTransform window = Ui.Anchored(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(whole, Height), Ui.Window, "Fenêtre");
            side = Ui.Place(Ui.Rect(window, "Maire"), new Rect(0f, 0f, sideWidth, Height));
            body = Ui.Place(Ui.Rect(window, "Rubrique"), new Rect(sideWidth, 0f, width, Height));
            Ui.CloseButton(window, whole, Close);
            root.gameObject.SetActive(false);
        }

        public void Open()
        {
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            // Le dernier état reçu peut être celui d'une autre commune : on attend la réponse.
            versionBefore = client.CivicVersion;
            refreshAt = 0;
            tab = Tab.Town;
            choice = null;
            list = null;
            promises.Clear();
            tax = land = plan = finish = 0;
            drawn = "";
            // Pour savoir si l'on a un terrain à bâtir ici.
            client.Do(ActionKind.AskProperties);
            client.Do(ActionKind.AskCompany);
            ForgetFirm();
            ForgetFeast();
            Tick();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.gameObject.SetActive(false);
            faces.Clear();
            photos.Release();
        }

        CivicView View => client.CivicVersion == versionBefore ? null : client.Civic;

        bool IsBusy
        {
            get
            {
                foreach (ActionKind kind in Actions)
                    if (client.IsWaitingFor(kind)) return true;
                return false;
            }
        }

        public void Tick()
        {
            if (!IsOpen) return;
            // Un appel arrive : le téléphone passe devant.
            if (PhoneScreen.IsOut)
            {
                Close();
                return;
            }
            if (client.Now >= refreshAt)
            {
                refreshAt = client.Now + RefreshMilliseconds;
                if (!client.IsWaitingFor(ActionKind.SeeCivic)) client.Do(ActionKind.SeeCivic);
            }
            CivicView view = View;
            if (view != null && view.Phase != phase)
            {
                phase = view.Phase;
                choice = null;
            }
            if (tab == Tab.Permit && view != null && choice == null && Lands(view).Count == 0) tab = Tab.Town;
            string state = tab == Tab.Company && view != null ? FirmState : tab == Tab.Feast && view != null ? FeastState : $"{client.CompanyVersion} {client.RealtyVersion} {land} {plan} {finish} {client.CivicVersion} {view != null} {tab} {choice?.Title} {IsBusy} {tax} {string.Join(",", promises)} {client.Now / MinuteMilliseconds}";
            if (state != drawn)
            {
                drawn = state;
                Build(view);
            }
            faces.Tick();
        }

        void Build(CivicView view)
        {
            float scrolled = list != null ? list.anchoredPosition.y : 0f;
            list = null;
            Ui.Clear(side);
            Ui.Clear(body);
            Transform rail = Ui.Pane(side, new Rect(0f, 0f, sideWidth, Height), Rail, Daylight.Corner, Color.clear).transform;
            if (view == null)
            {
                Say("On ouvre le registre de la mairie…");
                return;
            }
            BuildMayor(rail, view);
            AddFeastButton(rail, view);
            if (choice != null)
            {
                BuildChoice();
                return;
            }
            BuildTabs(view);
            if (IsBusy) Say("La mairie enregistre…");
            else if (tab == Tab.Town) BuildTown(view);
            else if (tab == Tab.Race) BuildRace(view);
            else if (tab == Tab.Permit) BuildPermit(view);
            else if (tab == Tab.Company) BuildFirm();
            else if (tab == Tab.Feast) BuildFeast(view);
            else BuildBudget(view);
            if (list == null) return;
            float hidden = Mathf.Max(0f, list.sizeDelta.y - ((RectTransform)list.parent).sizeDelta.y);
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrolled, 0f, hidden));
        }

        void Say(string words) => Ui.Label(body, new Rect(Pad, Head, width - 2f * Pad, 200f), words, Ui.Body, Ui.Muted, TextAnchor.MiddleCenter);

        // ---------------------------------------------------------------- Dates

        /// <summary>« 1er février ». L'heure d'Abidjan est celle du serveur.</summary>
        static string DateOf(long at)
        {
            DateTime day = DateTimeOffset.FromUnixTimeMilliseconds(at).UtcDateTime;
            return $"{(day.Day == 1 ? "1er" : day.Day.ToString())} {Months[day.Month - 1]}";
        }

        string Left(long until)
        {
            long left = Math.Max(0, until - client.Now);
            long days = left / DayMilliseconds, hours = left / 3600000, minutes = Math.Max(1, left / MinuteMilliseconds);
            return days > 0 ? $"{days} jour{(days > 1 ? "s" : "")}" : hours > 0 ? $"{hours} h" : $"{minutes} min";
        }

        // ---------------------------------------------------------------- Le maire

        void BuildMayor(Transform rail, CivicView view)
        {
            const float face = 180f;
            float inside = sideWidth - 2f * Pad;
            string commune = Abidjan.City.FindPlace(view.CommuneId)?.Name ?? "la commune";
            bool isElected = view.MayorId.Length > 0;
            faces.Show(rail, new Rect((sideWidth - face) / 2f, 34f, face, face), $"maire {view.CommuneId} {view.MayorId}", view.MayorLook, 256, true);
            PaperCard.Shrink(Ui.Label(rail, new Rect(Pad, 226f, inside, 40f), $"Maire, {commune}", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter));
            PaperCard.Shrink(Ui.Label(rail, new Rect(Pad, 264f, inside, 84f), view.MayorName.Length > 0 ? view.MayorName : "Maire par intérim", Ui.Heading, null, TextAnchor.MiddleCenter));
            Ui.Label(rail, new Rect(Pad, 350f, inside, 40f), $"Jusqu'au {DateOf(view.TermEnds)}", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            if (view.IsMayor)
            {
                Ui.Badge(rail, new Rect((sideWidth - 220f) / 2f, 402f, 220f, 48f), "C'est toi", Ui.Accent);
                Ui.Label(rail, new Rect(Pad, 470f, inside, 170f), $"Passe à la mairie : après {Civic.AbsentDays} jours d'absence, tu perds ta place.", Ui.Small, Ui.Muted, TextAnchor.UpperCenter);
            }
            else if (!isElected) Ui.Label(rail, new Rect(Pad, 410f, inside, 170f), "Personne n'a été élu. La ville s'en occupe jusqu'à la prochaine élection.", Ui.Small, Ui.Muted, TextAnchor.UpperCenter);
            if (!isElected) return;

            const float bottom = Height - 20f;
            Ui.Label(rail, new Rect(Pad, bottom - 170f, inside, 70f), $"Demandes de départ : {view.RecallVotes} sur {view.RecallNeeded}", Ui.Small, null, TextAnchor.MiddleCenter);
            if (view.IsMayor || choice != null || IsBusy) return;
            var place = new Rect(Pad, bottom - Ui.Touch, inside, Ui.Touch);
            string problem = view.HasAskedRecall ? "Tu as demandé son départ." : view.RecallProblem;
            if (problem.Length > 0) Reason(rail, place, problem);
            else Ui.Button(rail, place, "Demander son départ", Ui.Card, () => choice = new Choice
            {
                Title = $"Demander le départ de {Protocol.FirstName(view.MayorName)} ?", Yes = "Demander son départ", Color = Ui.Red, Act = () => client.Do(ActionKind.VoteRecall),
                Words = $"Il faut {view.RecallNeeded} demandes d'habitants. Il y en a {view.RecallVotes}. Ta demande est définitive."
            }, Ui.Small);
        }

        /// <summary>Pourquoi c'est refusé, à la place du bouton.</summary>
        static void Reason(Transform parent, Rect area, string words)
        {
            Text text = PaperCard.Shrink(Ui.Label(parent, area, words, Ui.Small, Ui.Muted, TextAnchor.MiddleCenter));
            // Une raison longue garde sa taille et prend une ligne de plus vers le haut.
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        // ---------------------------------------------------------------- Confirmer

        void BuildChoice()
        {
            float inside = Mathf.Min(760f, width - 2f * Pad), x = (width - inside) / 2f, half = (inside - Gap) / 2f;
            Ui.Label(body, new Rect(x, 190f, inside, 100f), choice.Title, Ui.Heading, null, TextAnchor.MiddleCenter);
            Ui.Label(body, new Rect(x, 300f, inside, 180f), choice.Words, Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
            Ui.Button(body, new Rect(x, 500f, half, Ui.Touch), "Revenir", Ui.Card, () => choice = null);
            Action act = choice.Act;
            Ui.Button(body, new Rect(x + half + Gap, 500f, half, Ui.Touch), choice.Yes, choice.Color, () =>
            {
                choice = null;
                if (!IsBusy) act();
            });
        }

        void BuildTabs(CivicView view)
        {
            var tabs = new List<(Tab Own, string Name)> { (Tab.Town, "Commune"), (Tab.Race, "Élection"), (Tab.Budget, "Budget") };
            if (Lands(view).Count > 0) tabs.Add((Tab.Permit, "Permis"));
            if (MayFound || tab == Tab.Company) tabs.Add((Tab.Company, "Entreprise"));
            // La croix de fermeture garde sa place à droite. À cinq sur un écran étroit, chaque onglet prend la place de son mot.
            float room = width - Pad - Ui.Touch - 40f - (tabs.Count - 1) * Gap, x = Pad;
            const float around = 2.6f;
            float letters = 0f;
            foreach ((Tab _, string name) in tabs) letters += name.Length + around;
            foreach ((Tab own, string name) in tabs)
            {
                Tab picked = own;
                float each = room / tabs.Count >= 180f ? Mathf.Min(240f, room / tabs.Count) : room * (name.Length + around) / letters;
                Ui.Tab(body, new Rect(x, 20f, each, Ui.Touch), name, tab == picked, () => tab = picked);
                x += each + Gap;
            }
        }

        // ---------------------------------------------------------------- La commune : taxe et travaux

        void BuildTown(CivicView view)
        {
            const float tile = 116f, row = 116f;
            float inside = width - 2f * Pad, small = view.IsMayor ? 250f : (inside - Gap) / 2f, wide = inside - Gap - small;
            Transform money = Tile(Pad, small, "Budget", Ui.Money(view.Budget));
            Transform rate = Tile(Pad + small + Gap, wide, view.IsMayor ? "Taxe" : "Taxe des commerces", $"{(view.IsMayor && tax > 0 ? tax : view.Tax)} %");
            if (view.IsMayor) BuildTax(rate, wide, view);

            float y = Head + tile + 8f;
            Ui.Label(body, new Rect(Pad + 4f, y, inside, 44f), $"Travaux, {CivicWork.Days} jours réels chacun", Ui.Small, Ui.Muted);
            y += 46f;
            for (int i = 0; i < CivicWork.All.Count; i++)
            {
                CivicWork work = CivicWork.All[i];
                bool isOn = (view.Works & work.Bit) != 0;
                Transform line = Ui.Box(body, new Rect(Pad, y, inside, row - 8f), isOn ? Chosen : Ui.Card).transform;
                const float right = 260f;
                Ui.Icon(line, new Rect(22f, (row - 8f - 46f) / 2f, 46f, 46f), work.Icon, Ui.Accent);
                Ui.Label(line, new Rect(90f, 4f, inside - 110f - right, 38f), work.Name, Ui.Body);
                Ui.Label(line, new Rect(90f, 40f, inside - 110f - right, 64f), work.Effect, Ui.Small, Ui.Muted);
                var end = new Rect(inside - right - 8f, 8f, right, Ui.Touch);
                if (isOn) Ui.Label(line, end, i < view.WorksEnd.Length && view.WorksEnd[i] > 0 ? $"En place, encore {Left(view.WorksEnd[i])}" : "En place", Ui.Small, Ui.Accent, TextAnchor.MiddleCenter);
                else if (!view.IsMayor) Ui.Label(line, end, Ui.Money(work.Price), Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                else if (view.Budget < work.Price) Ui.Label(line, end, $"{Ui.Money(work.Price)}\nBudget trop court", Ui.Small, Ui.Warning, TextAnchor.MiddleCenter);
                else Ui.Button(line, end, $"Commander\n{Ui.Money(work.Price)}", Ui.Accent, () => choice = new Choice
                {
                    Title = $"{work.Name} : commander ?", Yes = "Commander", Color = Ui.Accent, Act = () => client.Do(ActionKind.OrderWork, work.Id),
                    Words = $"{Ui.Money(work.Price)} pris sur le budget de la commune, qui a {Ui.Money(view.Budget)}. {work.Effect}"
                }, Ui.Small);
                y += row;
            }

            Transform Tile(float x, float wideness, string label, string value)
            {
                Transform box = Ui.Box(body, new Rect(x, Head, wideness, tile), Ui.Card).transform;
                Ui.Label(box, new Rect(22f, 8f, wideness - 30f, 38f), label, Ui.Small, Ui.Muted);
                PaperCard.Shrink(Ui.Label(box, new Rect(22f, 48f, wideness - 30f, 56f), value, Ui.Heading));
                return box;
            }
        }

        /// <summary>Le maire essaie un taux avec moins et plus, puis le valide.</summary>
        void BuildTax(Transform tile, float wide, CivicView view)
        {
            if (view.TaxProblem.Length > 0)
            {
                Ui.Label(tile, new Rect(wide / 2f, 12f, wide / 2f - 16f, Ui.Touch), view.TaxProblem, Ui.Small, Ui.Muted, TextAnchor.MiddleRight);
                return;
            }
            int rate = tax > 0 ? tax : view.Tax;
            const float y = 12f, validate = 150f;
            float x = wide - 12f - 2f * Ui.Touch - Gap;
            if (rate != view.Tax)
            {
                x -= validate + Gap;
                Ui.Button(tile, new Rect(wide - 12f - validate, y, validate, Ui.Touch), "Valider", Ui.Accent, () => choice = new Choice
                {
                    Title = $"Passer la taxe à {rate} % ?", Yes = "Changer la taxe", Color = Ui.Accent, Words = "Elle se change une fois par jour réel. Les patrons de la commune la paient sur leur bénéfice.",
                    Act = () =>
                    {
                        client.Do(ActionKind.SetTax, "", rate);
                        tax = 0;
                    }
                }, Ui.Small);
            }
            if (rate > Civic.MinTax) Step(x, "−", rate - 1);
            if (rate < Civic.MaxTax) Step(x + Ui.Touch + Gap, "+", rate + 1);
            void Step(float left, string sign, int next) => Ui.Button(tile, new Rect(left, y, Ui.Touch, Ui.Touch), sign, Ui.Selected, () => tax = next, Ui.Title);
        }

        // ---------------------------------------------------------------- L'élection

        void BuildRace(CivicView view)
        {
            switch (view.Phase)
            {
                case RacePhase.Entries: BuildEntries(view); break;
                case RacePhase.Campaign:
                    Title("Campagne", $"On vote le {DateOf(view.PhaseEnds)}, pendant un jour.");
                    BuildCandidates(view, 96f);
                    break;
                case RacePhase.Voting:
                    Title("Jour de vote", view.HasVoted ? $"Tu as voté. Résultat le {DateOf(view.PhaseEnds)}." : view.VoteProblem.Length > 0 ? view.VoteProblem : $"Une seule voix, définitive. Encore {Left(view.PhaseEnds)}.");
                    BuildCandidates(view, 96f);
                    break;
                default:
                    Title("Pas d'élection en ce moment", $"On pourra se présenter à partir du {DateOf(view.PhaseEnds)}.");
                    if (view.Candidates.Count > 0)
                    {
                        Ui.Label(body, new Rect(Pad + 4f, Head + 96f, width - 2f * Pad, 44f), "Dernière élection", Ui.Small, Ui.Muted);
                        BuildCandidates(view, 142f);
                    }
                    else Ui.Label(body, new Rect(Pad + 4f, Head + 110f, width - 2f * Pad, 260f),
                        $"{Civic.EntryDays} jours pour se présenter, {Civic.CampaignDays} jours de campagne, puis un jour de vote. Le nouveau maire commence le 1er du mois, pour un mois réel.\n\nIl faut habiter la commune depuis {Civic.ResidentDays} jours réels.",
                        Ui.Body, Ui.Muted, TextAnchor.UpperLeft);
                    break;
            }
        }

        void Title(string title, string words)
        {
            float inside = width - 2f * Pad;
            PaperCard.Shrink(Ui.Label(body, new Rect(Pad + 4f, Head - 8f, inside, 46f), title, Ui.Heading));
            PaperCard.Shrink(Ui.Label(body, new Rect(Pad + 4f, Head + 36f, inside, 60f), words, Ui.Small, Ui.Muted));
        }

        void BuildEntries(CivicView view)
        {
            float inside = width - 2f * Pad, half = (inside - Gap) / 2f;
            int count = view.Candidates.Count;
            Title("Se présenter", $"Jusqu'au {DateOf(view.PhaseEnds - 1)}, encore {Left(view.PhaseEnds)}. {(count == 0 ? "Aucun candidat pour l'instant." : count == 1 ? "Un candidat inscrit." : $"{count} candidats inscrits.")}");
            const float foot = Height - 20f - Ui.Touch;
            if (view.IsCandidate)
            {
                BuildCandidates(view, 96f, Ui.Touch + 20f);
                Ui.Label(body, new Rect(Pad + 4f, foot, half, Ui.Touch), "Tu es candidat. Ta caution t'est rendue si tu te retires maintenant.", Ui.Small, Ui.Muted);
                Ui.Button(body, new Rect(Pad + half + Gap, foot, half, Ui.Touch), "Retirer ma candidature", Ui.Card, () => choice = new Choice
                {
                    Title = "Retirer ta candidature ?", Words = $"Ta caution de {Ui.Money(Civic.Deposit)} revient sur La Vague.", Yes = "Me retirer", Color = Ui.Red, Act = () => client.Do(ActionKind.QuitRace)
                }, Ui.Small);
                return;
            }
            if (view.RunProblem.Length > 0)
            {
                BuildCandidates(view, 96f, Ui.Touch + 20f);
                Reason(body, new Rect(Pad, foot, inside, Ui.Touch), view.RunProblem);
                return;
            }
            const float top = Head + 100f, step = Ui.Touch + 8f;
            for (int i = 0; i < Promise.All.Count; i++)
            {
                Promise promise = Promise.All[i];
                bool isPicked = promises.Contains(promise.Id);
                Image cell = Ui.Box(body, new Rect(Pad + i % 2 * (half + Gap), top + i / 2 * step, half, Ui.Touch), isPicked ? Ui.Accent : Ui.Card);
                Ui.MakeClickable(cell, () =>
                {
                    if (!promises.Remove(promise.Id) && promises.Count < Civic.PromiseCount) promises.Add(promise.Id);
                });
                if (isPicked) Ui.Icon(cell.transform, new Rect(18f, 26f, 40f, 40f), "ok");
                Ui.Label(cell.transform, new Rect(isPicked ? 72f : 24f, 0f, half - (isPicked ? 84f : 40f), Ui.Touch), promise.Text, Ui.Small);
            }
            float y = top + (Promise.All.Count + 1) / 2 * step + 6f;
            Ui.Label(body, new Rect(Pad + 4f, y, half - 8f, Height - y - 12f),
                $"Caution : {Ui.Money(Civic.Deposit)} avec La Vague. Rendue à partir de {Civic.RefundPercent} % des voix, ou si tu te retires avant la campagne.", Ui.Small, Ui.Muted);
            var place = new Rect(Pad + half + Gap, y + (Height - y - 12f - Ui.Touch) / 2f, half, Ui.Touch);
            int missing = Civic.PromiseCount - promises.Count;
            if (missing > 0) Ui.Label(body, place, promises.Count == 0 ? $"Choisis {Civic.PromiseCount} promesses" : $"Encore {missing} promesse{(missing > 1 ? "s" : "")}", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
            else Ui.Button(body, place, "Me présenter", Ui.Accent, () =>
            {
                string programme = string.Join("|", promises);
                choice = new Choice
                {
                    Title = "Te présenter à la mairie ?", Yes = $"Payer {Ui.Money(Civic.Deposit)}", Color = Ui.Accent, Act = () => client.Do(ActionKind.RunForMayor, programme),
                    Words = $"La caution part de La Vague maintenant. En dessous de {Civic.RefundPercent} % des voix, elle est perdue. Tes promesses ne changeront plus."
                };
            });
        }

        /// <param name="from">Où commence la liste, sous les rubriques.</param>
        /// <param name="foot">Place gardée en bas.</param>
        void BuildCandidates(CivicView view, float from, float foot = 0f)
        {
            const float row = 158f, face = 100f, right = 170f;
            float inside = width - 2f * Pad, room = Height - Head - from - 20f - foot;
            if (view.Candidates.Count == 0)
            {
                Ui.Label(body, new Rect(Pad + 4f, Head + from, inside, 120f), view.Phase == RacePhase.Entries ? "Les candidats s'afficheront ici." : "Personne ne s'est présenté : la ville nommera un maire par intérim.", Ui.Body, Ui.Muted);
                return;
            }
            list = Ui.Scroll(body, new Rect(Pad, Head + from, inside, room), new Vector2(inside, view.Candidates.Count * row));
            for (int i = 0; i < view.Candidates.Count; i++)
            {
                Candidate one = view.Candidates[i];
                bool isMe = one.Id == client.PlayerId;
                Transform line = Ui.Box(list, new Rect(0f, i * row, inside, row - 10f), isMe ? Chosen : Ui.Card).transform;
                faces.Show(line, new Rect(16f, (row - 10f - face) / 2f, face, face), one.Id, one.Look, 128, true);
                bool canVote = view.Phase == RacePhase.Voting && !view.HasVoted && view.VoteProblem.Length == 0;
                float wide = inside - face - 40f - (canVote || one.Votes >= 0 ? right + 12f : 12f);
                PaperCard.Shrink(Ui.Label(line, new Rect(face + 36f, 6f, wide, 42f), isMe ? $"{one.Name} (toi)" : one.Name, Ui.Body));
                var words = new List<string>();
                foreach (string id in one.Promises)
                    if (Promise.Find(id) is Promise promise) words.Add(words.Count == 0 ? promise.Text : char.ToLowerInvariant(promise.Text[0]) + promise.Text.Substring(1));
                Ui.Label(line, new Rect(face + 36f, 46f, wide, 98f), string.Join(", ", words), Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                var end = new Rect(inside - right - 12f, (row - 10f - Ui.Touch) / 2f, right, Ui.Touch);
                if (canVote) Ui.Button(line, end, "Voter", Ui.Accent, () => choice = new Choice
                {
                    Title = $"Voter pour {one.Name} ?", Words = "Tu n'as qu'une voix, et elle est définitive.", Yes = "Voter", Color = Ui.Accent, Act = () => client.Do(ActionKind.VoteMayor, one.Id)
                });
                else if (one.Votes >= 0) Ui.Label(line, end, $"{one.Votes} voix", Ui.Body, null, TextAnchor.MiddleCenter);
            }
        }

        // ---------------------------------------------------------------- Le budget

        void BuildBudget(CivicView view)
        {
            const float row = 70f, from = 96f;
            float inside = width - 2f * Pad;
            Title($"Budget : {Ui.Money(view.Budget)}", $"La ville ajoute {Ui.Money(Civic.DailyGrant)} par jour. Cet argent ne va jamais à un joueur.");
            if (view.Ledger.Count == 0)
            {
                Ui.Label(body, new Rect(Pad + 4f, Head + from, inside, 100f), "Aucun mouvement pour l'instant.", Ui.Body, Ui.Muted);
                return;
            }
            var lines = new List<LedgerLine>(view.Ledger);
            lines.Sort((a, b) => b.At.CompareTo(a.At));
            list = Ui.Scroll(body, new Rect(Pad, Head + from, inside, Height - Head - from - 20f), new Vector2(inside, lines.Count * row));
            for (int i = 0; i < lines.Count; i++)
            {
                LedgerLine one = lines[i];
                const float date = 170f, amount = 210f;
                Transform line = Ui.Box(list, new Rect(0f, i * row, inside, row - 6f), Ui.Card).transform;
                Ui.Label(line, new Rect(18f, 0f, date, row - 6f), DateOf(one.At), Ui.Small, Ui.Muted);
                PaperCard.Shrink(Ui.Label(line, new Rect(18f + date, 0f, inside - date - amount - 48f, row - 6f), one.Text, Ui.Small));
                Ui.Label(line, new Rect(inside - amount - 18f, 0f, amount, row - 6f), (one.Amount < 0 ? "− " : "+ ") + Ui.Money(Math.Abs((long)one.Amount)), Ui.Small, one.Amount < 0 ? Ui.Warning : Ui.Gain, TextAnchor.MiddleRight);
            }
        }

        // ---------------------------------------------------------------- Le permis de construire

        /// <summary>Le terrain, ce que l'on y bâtit et sa finition, choisis avant de demander.</summary>
        int land, plan, finish;

        /// <summary>Ses terrains sans permis, dans cette commune.</summary>
        List<Property> Lands(CivicView view) => client.MyProperties.Mine.FindAll(one => one.Kind == null && one.CommuneId == view.CommuneId);

        void BuildPermit(CivicView view)
        {
            List<Property> lands = Lands(view);
            land = Mathf.Min(land, lands.Count - 1);
            Property one = lands[land];
            var plans = new List<BuildingKind>();
            foreach (BuildingKind building in BuildingKind.All)
                if (building.Size == one.Size) plans.Add(building);
            if (plans.Count == 0)
            {
                Say("Rien à bâtir sur un terrain de cette taille.");
                return;
            }
            plan = Mathf.Min(plan, plans.Count - 1);
            BuildingKind chosen = plans[plan];
            finish = Mathf.Min(finish, Mathf.Max(0, chosen.Models.Length - 1));
            float inside = width - 2f * Pad, half = (inside - Gap) / 2f;
            Title("Permis de construire", $"Terrain de {PhoneScreen.SizeLabel(one.Size)}{(lands.Count > 1 ? $", {land + 1} sur {lands.Count}" : ". Que veux-tu y bâtir ?")}");
            if (lands.Count > 1) Ui.Button(body, new Rect(width - Pad - 200f, Head - 4f, 200f, Ui.Touch), "Autre terrain", Ui.Card, () =>
            {
                land = (land + 1) % lands.Count;
                plan = finish = 0;
            }, Ui.Small);

            float y = Head + 104f;
            for (int i = 0; i < plans.Count; i++)
            {
                int pick = i;
                Ui.Tab(body, new Rect(Pad + i * (half + Gap), y, half, Ui.Touch), plans[i].Name, i == plan, () =>
                {
                    plan = pick;
                    finish = 0;
                });
            }
            y += Ui.Touch + 18f;

            const int across = 4;
            const float ratio = 0.625f;
            int looks = Mathf.Max(1, chosen.Models.Length);
            float each = Mathf.Min(320f, looks > 1 ? (inside - (across - 1) * Gap) / across : 320f), tall = each * ratio;
            for (int i = 0; i < looks; i++)
            {
                int pick = i;
                var place = new Rect(Pad + i * (each + Gap), y, each, tall);
                if (looks > 1 && i == finish) Ui.Outline(body, new Rect(place.x - 3f, place.y - 3f, place.width + 6f, place.height + 6f), Ui.Accent);
                Image cell = Ui.Box(body, place, Ui.Card);
                PhoneScreen.AddPropertyPhoto(photos, cell.transform, new Rect(4f, 4f, each - 8f, tall - 8f), one.CommuneId, chosen, i, BuildStage.Finished);
                if (looks > 1) Ui.MakeClickable(cell, () => finish = pick);
            }
            y += tall + 14f;

            int permit = (int)((long)chosen.WorksPrice * Realty.PermitPercent / 100);
            float line = inside - 8f;
            void Line(string label, string value, Color? color = null)
            {
                Ui.Label(body, new Rect(Pad + 4f, y, line, 40f), label, Ui.Small, Ui.Muted);
                Ui.Label(body, new Rect(Pad + 4f, y, line, 40f), value, Ui.Small, color, TextAnchor.MiddleRight);
                y += 40f;
            }
            Line("Chantier, payé en 4 fois", Ui.Money(chosen.WorksPrice));
            Line("Durée", $"{chosen.WorksDays} jours de jeu");
            if (chosen.IsHotel) Line($"{chosen.Units} chambres, recette par mois ({GameClock.MonthLength})", Ui.Money((long)Realty.UsualNight(one.CommuneId, chosen) * chosen.Units * Realty.UsualGuests / 100 * Realty.NightsPerMonth));
            else Line($"Loyer par mois ({GameClock.MonthLength})", Ui.Money(Realty.UsualRent(one.CommuneId, chosen)) + (chosen.IsHouse ? "" : $", {chosen.Units} logements"));
            string id = one.Id;
            int look = finish;
            Ui.Button(body, new Rect(Pad, Height - 20f - Ui.Touch, inside, Ui.Touch), $"Demander le permis, {Ui.Money(permit)}", Ui.Accent, () => choice = new Choice
            {
                Title = $"{chosen.Name} : demander le permis ?", Yes = "Payer le permis", Color = Ui.Accent, Act = () =>
                {
                    client.Do(ActionKind.AskPermit, $"{id}|{chosen.Id}", look);
                    client.Do(ActionKind.AskProperties);
                },
                Words = $"{Ui.Money(permit)} pour la commune. Le bâtiment et sa finition ne changeront plus. Le chantier se paie ensuite dans UrImmobilier, étape par étape."
            });
        }
    }
}
