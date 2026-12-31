using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Papiers, factures et contrats. Face à un joueur : lui montrer un papier, lui faire une facture, lui proposer un contrat.
    /// Sans personne en face : les siens. Le serveur décide ; une facture ou un contrat se refuse aussi facilement qu'il s'accepte.
    /// Un avocat en service en écrit aussi pour les autres (PaperDraft.cs).
    /// Trois colonnes : les rubriques, la liste ou le formulaire, puis le détail ou le résumé.
    /// </summary>
    public sealed partial class PaperPanel
    {
        enum Section { Papers, Bills, Deals, Draft }

        /// <summary>Ce qui attend un deuxième appui.</summary>
        enum Pending { None, Cash, Wave, End }

        const float Height = 808f, Pad = 28f, RowHeight = 112f, RowStep = 120f, Gap = 10f, Low = Height - Pad - Ui.Touch, Step = Ui.Touch + Gap;

        /// <summary>Sans nouvelle du serveur après ce délai, les boutons reviennent : il a refusé, et dit pourquoi.</summary>
        const long AnswerMilliseconds = 1500;

        static readonly Color Rail = new Color(0.945f, 0.955f, 0.97f), Chosen = new Color(0.886f, 0.922f, 0.992f), Rule = new Color(0.9f, 0.915f, 0.935f);
        static readonly string[] PaperNames = { "Carte d'identité", "Permis de conduire", "Carte grise" }, PaperIcons = { "groupe", "voiture", "papier" };
        static readonly string[] PaperWords = { "ton visage, ton nom, ta commune et ton métier", "ton visage, ton nom et ta commune", "le modèle de ta voiture, ton nom et ta commune" };
        static readonly string[] DealNames = { "Travail", "Prêt d'argent", "Location de voiture" }, DealTabs = { "Travail", "Prêt", "Voiture" }, DealIcons = { "travail", "argent", "voiture" };
        static readonly int[] BillSums = { 500, 1000, 2000, 5000, 10000, 25000 };
        static readonly int[][] DealSums = { new[] { 2000, 5000, 10000, 15000, 25000, 50000 }, new[] { 10000, 25000, 50000, 100000, 250000, 500000 }, new[] { 5000, 8000, 10000, 15000, 20000, 25000 } };

        readonly OnlineClient client;
        readonly PaperCard card;
        readonly FaceShelf faces;
        readonly RectTransform root, window, menu, body, side;
        readonly bool isCompact = Ui.Width < 1500f;
        readonly float width, menuWidth, bodyWidth, sideWidth;

        Section section;
        Pending pending;
        string targetId = "", targetName = "", selectedId;
        string menuKey = "", bodyKey = "", sideKey = "";
        PaperKind paper;
        RectTransform list;

        /// <summary>Ce que l'on est en train de remplir, gardé tant que l'on vise la même personne.</summary>
        int billAmount;
        string billReason = "";
        Deal draft = new Deal();

        /// <summary>Change quand le formulaire doit se vider.</summary>
        int round;

        /// <summary>Dernière demande partie, et ce qu'il y avait avant elle.</summary>
        ActionKind sentKind;
        long sentAt = long.MinValue / 2;
        int sentVersion;
        bool isExpecting;
        readonly HashSet<string> before = new HashSet<string>();
        string sentWords = "";

        /// <summary>Appelé juste avant l'ouverture : le téléphone se range.</summary>
        public Action OnOpen;

        public bool IsOpen => root.gameObject.activeSelf;

        /// <summary>Factures à payer et contrats à signer : la pastille du bouton.</summary>
        public int WaitingCount => BillsToPay + DealsToSign;

        int BillsToPay => client.Bills.Count(bill => !bill.IsMine);
        int DealsToSign => client.Deals.Count(IsToSign);
        /// <summary>Un contrat d'avocat se signe des deux côtés : le serveur dit qui n'a pas encore signé.</summary>
        bool IsToSign(Deal deal) => deal.State == DealState.Proposed && (deal.NeedsMe || !deal.IsDrafted && deal.ToId == client.PlayerId);

        bool HasTarget => targetId.Length > 0;
        string Target => Protocol.FirstName(targetName);

        /// <param name="card">Montre ses propres papiers en grand.</param>
        public PaperPanel(Transform parent, OnlineClient client, Shapes shapes, PaperCard card)
        {
            this.client = client;
            this.card = card;
            faces = new FaceShelf(shapes);
            root = Ui.Fill(parent, "Papiers");
            root.gameObject.AddComponent<Daylight>();
            var veil = root.gameObject.AddComponent<Image>();
            veil.color = Ui.Veil;
            Ui.MakeClickable(veil, Close);
            veil.GetComponent<Button>().transition = Selectable.Transition.None;
            width = Mathf.Min(1560f, Ui.Width - 2f * Ui.Margin);
            menuWidth = isCompact ? 176f : 300f;
            sideWidth = isCompact ? 430f : 520f;
            bodyWidth = width - menuWidth - sideWidth;
            window = Ui.Anchored(root, Vector2.one * 0.5f, Vector2.zero, new Vector2(width, Height), Ui.Window, "Fenêtre");
            menu = Ui.Place(Ui.Rect(window, "Rubriques"), new Rect(0f, 0f, menuWidth, Height));
            body = Ui.Place(Ui.Rect(window, "Liste"), new Rect(menuWidth, 0f, bodyWidth, Height));
            side = Ui.Place(Ui.Rect(window, "Détail"), new Rect(menuWidth + bodyWidth, 0f, sideWidth, Height));
            Ui.CloseButton(window, width, Close);
            root.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- Le bouton

        GameObject badge;
        Text badgeCount;

        /// <summary>Bouton « Mes papiers », en bas à droite, avec sa pastille. Renvoie sa zone, pour la déplacer ou la cacher.</summary>
        public RectTransform AddButton(Transform parent, Vector2 offset)
        {
            RectTransform zone = Ui.Anchored(parent, new Vector2(1f, 0f), offset, new Vector2(Ui.Touch, Ui.Touch), Ui.Panel, "Mes papiers");
            zone.gameObject.AddComponent<UnderPhone>();
            Ui.Button(zone, new Rect(0f, 0f, Ui.Touch, Ui.Touch), null, Color.clear, OpenMine, Ui.Body, "papier");
            badge = Ui.Box(zone, new Rect(Ui.Touch - 34f, -6f, 40f, 40f), Ui.Red, "_rond").gameObject;
            badgeCount = Ui.Label(badge.transform, new Rect(0f, 0f, 40f, 40f), "", Ui.Small, null, TextAnchor.MiddleCenter);
            return zone;
        }

        /// <summary>Un contrat ou une facture attend une réponse.</summary>
        public bool IsWaiting => WaitingCount > 0;

        void TickBadge()
        {
            if (badge == null) return;
            int count = WaitingCount;
            if (badge.activeSelf != count > 0) badge.SetActive(count > 0);
            if (count > 0) badgeCount.text = count > 9 ? "9+" : count.ToString();
        }

        // ---------------------------------------------------------------- Ouvrir, fermer

        /// <summary>Face à un joueur juste à côté.</summary>
        public void Open(string playerId, string playerName)
        {
            if (targetId != playerId)
            {
                billAmount = 0;
                billReason = "";
                draft = new Deal { Length = 1 };
            }
            targetId = playerId;
            targetName = playerName;
            Appear(Section.Papers);
        }

        /// <summary>Ses papiers, ses factures et ses contrats. Quelqu'un attend une réponse : on tombe directement dessus.</summary>
        public void OpenMine()
        {
            targetId = targetName = "";
            Appear(BillsToPay > 0 ? Section.Bills : DealsToSign > 0 ? Section.Deals : Section.Papers);
        }

        void Appear(Section first)
        {
            OnOpen?.Invoke();
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            faces.Clear();
            Show(first);
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.gameObject.SetActive(false);
            faces.Clear();
        }

        void Show(Section chosen)
        {
            section = chosen;
            pending = Pending.None;
            paper = PaperKind.Identity;
            sentWords = "";
            isExpecting = isWriting = false;
            fromId = fromName = toId = toName = "";
            lawDraft = new Deal { Length = 1 };
            list = null;
            menuKey = bodyKey = sideKey = "";
            // Seulement ici : si le suivant se choisissait tout seul après une réponse, un double appui y répondrait aussi.
            selectedId = section == Section.Bills ? Bills().FirstOrDefault()?.Id : section == Section.Deals ? Deals().FirstOrDefault()?.Id : null;
            Tick();
        }

        /// <summary>Refait seulement les colonnes qui ont changé : ce que l'on tape reste en place.</summary>
        public void Tick()
        {
            TickBadge();
            if (!IsOpen) return;
            if (isExpecting) CheckSent();
            if (selectedId != null && client.Bills.All(bill => bill.Id != selectedId) && client.Deals.All(deal => deal.Id != selectedId))
            {
                selectedId = null;
                pending = Pending.None;
            }
            if (!Has(paper)) paper = PaperKind.Identity;
            if (HasTarget && !CanPropose(draft.Kind)) draft.Kind = DealKind.Work;

            // Fin de service : ce qu'il écrivait ne peut plus partir.
            if (IsDrafting && !IsLawyer) Show(Section.Papers);

            string mine = $"{Has(PaperKind.Licence)} {Has(PaperKind.CarPapers)}";
            Refresh(ref menuKey, $"{section} {BillsToPay} {DealsToSign} {IsLawyer}", menu, BuildMenu);
            if (IsDrafting) TickDraft();
            else if (HasTarget && section != Section.Papers)
            {
                // Le formulaire ne dépend pas de ce qui arrive du serveur, sauf d'une amitié ou d'une voiture perdue.
                Refresh(ref bodyKey, $"{client.MayWrite} {section} {round} {draft.Kind} {CanPropose(DealKind.Loan)} {CanPropose(DealKind.CarRent)}", body, section == Section.Bills ? BuildBillForm : (Action)BuildDealForm);
                Refresh(ref sideKey, $"{section} {billAmount} {billReason} {draft.Encode()} {IsBusy} {sentWords} {client.PapersVersion} {MyCar?.Id}", side, section == Section.Bills ? BuildBillSummary : (Action)BuildDealSummary);
            }
            else
            {
                string state = $"{section} {selectedId} {paper} {client.PapersVersion} {mine} {Today}";
                Refresh(ref bodyKey, state, body, section == Section.Papers ? BuildPapers : section == Section.Bills ? BuildBills : (Action)BuildDeals);
                Refresh(ref sideKey, $"{state} {pending} {IsBusy} {client.World.Wave.IsOpen}", side, section == Section.Papers ? BuildPaperSide : section == Section.Bills ? BuildBillSide : (Action)BuildDealSide);
            }
            faces.Tick();
        }

        static void Refresh(ref string drawn, string wanted, Transform place, Action build)
        {
            if (drawn == wanted) return;
            drawn = wanted;
            Ui.Clear(place);
            build();
        }

        // ---------------------------------------------------------------- Demander au serveur

        void Ask(ActionKind kind, string text, int value = 0)
        {
            if (IsBusy) return;
            sentKind = kind;
            sentAt = client.Now;
            sentVersion = client.PapersVersion;
            pending = Pending.None;
            client.Do(kind, text, value);
        }

        /// <summary>Une demande est partie et rien n'a encore changé : les boutons attendent, un double appui ne compte qu'une fois.</summary>
        bool IsBusy => client.PapersVersion == sentVersion && (client.Now < sentAt + AnswerMilliseconds || sentAt > 0 && client.IsWaitingFor(sentKind));

        /// <summary>Envoie le formulaire, et guette la nouvelle facture ou le nouveau contrat.</summary>
        void AskNew(ActionKind kind, string text, int value = 0)
        {
            if (IsBusy) return;
            before.Clear();
            foreach (Bill bill in client.Bills) before.Add(bill.Id);
            foreach (Deal deal in client.Deals) before.Add(deal.Id);
            isExpecting = true;
            Ask(kind, text, value);
        }

        /// <summary>Le formulaire ne se vide qu'une fois la demande acceptée : après un refus, rien n'est à retaper.</summary>
        void CheckSent()
        {
            if (sentKind == ActionKind.SendBill)
            {
                if (!client.Bills.Any(bill => bill.IsMine && bill.OtherId == targetId && !before.Contains(bill.Id))) return;
                billAmount = 0;
                billReason = "";
                sentWords = $"Facture envoyée.\n\n{Target} peut payer ou refuser.";
            }
            else
            {
                if (!client.Deals.Any(deal => deal.FromId == client.PlayerId && deal.ToId == targetId && !before.Contains(deal.Id))) return;
                draft = new Deal { Length = 1 };
                sentWords = $"Contrat proposé.\n\n{Target} a {Deal.ProposalMinutes} minutes pour signer ou refuser.";
            }
            isExpecting = false;
            round++;
        }

        // ---------------------------------------------------------------- Rubriques

        void BuildMenu()
        {
            Transform rail = Ui.Pane(menu, new Rect(0f, 0f, menuWidth, Height), Rail, Daylight.Corner, Color.clear).transform;
            float y = 20f, inside = menuWidth - 32f;
            if (HasTarget)
            {
                const float face = 104f;
                var place = new Rect((menuWidth - face) / 2f, 24f, face, face);
                PlayerLook look = client.Players.TryGetValue(targetId, out RemotePlayer player) ? player.Look : client.DetailOf(targetId)?.Look;
                if (look != null) faces.Show(rail, place, targetId, look, 160, true);
                else Ui.Icon(Ui.Box(rail, place, Rule, "_rond").transform, new Rect(28f, 28f, 48f, 48f), "groupe", Ui.Muted);
                PaperCard.Shrink(Ui.Label(rail, new Rect(10f, 134f, menuWidth - 20f, 44f), Target, Ui.Body, null, TextAnchor.MiddleCenter));
                y = 196f;
            }
            else if (!isCompact)
            {
                Ui.Label(rail, new Rect(34f, 24f, menuWidth - 50f, 68f), "Papiers", Ui.Title);
                y = 108f;
            }
            void Item(Section own, string icon, string label, int count)
            {
                Image item = Ui.Box(rail, new Rect(16f, y, inside, 108f), section == own ? Ui.Accent : Color.clear);
                Ui.MakeClickable(item, () => Show(own));
                float badge = count > 0 ? 48f : 0f;
                if (isCompact)
                {
                    Ui.Icon(item.transform, new Rect((inside - 40f) / 2f, 16f, 40f, 40f), icon);
                    Ui.Label(item.transform, new Rect(0f, 62f, inside, 38f), label, Ui.Small, null, TextAnchor.MiddleCenter);
                }
                else
                {
                    Ui.Icon(item.transform, new Rect(18f, 35f, 38f, 38f), icon);
                    Ui.Label(item.transform, new Rect(68f, 0f, inside - 76f - badge, 108f), label, Ui.Small);
                }
                if (count > 0)
                {
                    Image dot = Ui.Box(item.transform, new Rect(inside - 48f, isCompact ? 8f : 34f, 40f, 40f), Ui.Red, "_rond");
                    Ui.Label(dot.transform, new Rect(0f, 0f, 40f, 40f), count > 9 ? "9+" : count.ToString(), Ui.Small, null, TextAnchor.MiddleCenter);
                }
                y += 116f;
            }
            if (HasTarget)
            {
                Item(Section.Papers, "papier", isCompact ? "Papier" : "Montrer un papier", 0);
                Item(Section.Bills, "argent", isCompact ? "Facture" : "Faire une facture", 0);
                Item(Section.Deals, "travail", isCompact ? "Contrat" : "Proposer un contrat", 0);
                return;
            }
            Item(Section.Papers, "papier", isCompact ? "Papiers" : "Mes papiers", 0);
            Item(Section.Bills, "argent", "Factures", BillsToPay);
            Item(Section.Deals, "travail", "Contrats", DealsToSign);
            if (IsLawyer) Item(Section.Draft, "crayon", isCompact ? "Rédiger" : "Rédiger un contrat", 0);
        }

        // ---------------------------------------------------------------- Briques

        float BodyInside => bodyWidth - 2f * Pad;
        float SideInside => sideWidth - 2f * Pad;

        void Head(string title) => PaperCard.Shrink(Ui.Label(body, new Rect(Pad + 4f, 28f, BodyInside, 60f), title, Ui.Heading));

        void OpenList(float height)
        {
            const float from = 108f, view = Height - from - 16f;
            float scrolled = list != null ? list.anchoredPosition.y : 0f;
            list = Ui.Scroll(body, new Rect(Pad, from, BodyInside, view), new Vector2(BodyInside, height));
            list.anchoredPosition = new Vector2(0f, Mathf.Clamp(scrolled, 0f, Mathf.Max(0f, height - view)));
        }

        void AddRow(float y, string icon, string title, string detail, Color detailColor, bool isChosen, Action onClick)
        {
            Image row = Ui.Box(list, new Rect(0f, y, BodyInside, RowHeight), isChosen ? Chosen : Color.white);
            Ui.MakeClickable(row, onClick);
            Ui.Icon(row.transform, new Rect(24f, (RowHeight - 44f) / 2f, 44f, 44f), icon, Ui.Muted);
            PaperCard.Shrink(Ui.Label(row.transform, new Rect(92f, 12f, BodyInside - 108f, 46f), title, 30));
            PaperCard.Shrink(Ui.Label(row.transform, new Rect(92f, 58f, BodyInside - 108f, 38f), detail, Ui.Small, detailColor));
        }

        void AddRule()
        {
            var line = Ui.Place(Ui.Rect(side, "Trait"), new Rect(0f, 0f, 2f, Height)).gameObject.AddComponent<Image>();
            line.color = Rule;
            line.raycastTarget = false;
        }

        void Say(Transform place, float wide, string words) =>
            Ui.Label(place, new Rect(Pad + 8f, 260f, wide - 16f, 260f), words, Ui.Body, Ui.Muted, TextAnchor.UpperCenter);

        /// <summary>Haut du détail, à côté de la croix.</summary>
        void SideHead(string small, string big)
        {
            AddRule();
            // Un nom complet peut prendre deux lignes à côté de la croix.
            Ui.Label(side, new Rect(Pad, 16f, SideInside - Ui.Touch, 66f), small, Ui.Small, Ui.Muted, TextAnchor.LowerLeft);
            PaperCard.Shrink(Ui.Label(side, new Rect(Pad, 84f, SideInside - Ui.Touch, 56f), big, 40));
        }

        /// <summary>Texte du détail ; il défile s'il ne tient pas.</summary>
        void SideText(string words, float from, float bottom)
        {
            RectTransform zone = Ui.Scroll(side, new Rect(Pad, from, SideInside, bottom - from), new Vector2(SideInside, bottom - from));
            Text text = Ui.Label(zone, new Rect(0f, 0f, SideInside, bottom - from), words, Ui.Body, null, TextAnchor.UpperLeft);
            float height = Mathf.Max(bottom - from, text.preferredHeight + 8f);
            zone.sizeDelta = text.rectTransform.sizeDelta = new Vector2(SideInside, height);
        }

        /// <summary>Bouton du détail, compté depuis le bas. Gris pendant que le serveur répond.</summary>
        void SideButton(int fromLow, string label, Color color, Action onClick) =>
            Ui.Button(side, new Rect(Pad, Low - fromLow * Step, SideInside, Ui.Touch), label, IsBusy ? Ui.Disabled : color, IsBusy ? null : onClick);

        // ---------------------------------------------------------------- Papiers

        /// <summary>Sa voiture à lui ; une voiture louée n'est pas à son nom.</summary>
        CarModel MyCar => client.World.Garage.IsRented ? null : client.World.Garage.Car;

        bool Has(PaperKind kind) => kind == PaperKind.Identity || (kind == PaperKind.Licence ? client.World.Garage.HasLicence : MyCar != null);

        void BuildPapers()
        {
            Head(HasTarget ? "Montrer un papier" : "Mes papiers");
            OpenList(PaperNames.Length * RowStep);
            float y = 0f;
            for (int i = 0; i < PaperNames.Length; i++)
            {
                var kind = (PaperKind)i;
                if (!Has(kind)) continue;
                AddRow(y, PaperIcons[i], PaperNames[i], kind == PaperKind.CarPapers ? MyCar.Name : client.World.Player.Name, Ui.Muted, paper == kind, () => paper = kind);
                y += RowStep;
            }
        }

        void BuildPaperSide()
        {
            SideHead(HasTarget ? "À montrer" : "À ton nom", PaperNames[(int)paper]);
            string words = PaperWords[(int)paper];
            SideText(HasTarget ? $"{Target} verra {words}.\n\nVous devez être juste à côté." : $"On y lit {words}.\n\nPour montrer ce papier, touche un joueur près de toi.", 156f, Low - Step - 16f);
            SideButton(HasTarget ? 1 : 0, "Voir le papier", HasTarget ? Ui.Card : Ui.Accent, () => card.Show(MyPaper(paper), client.World.Garage.Color));
            if (!HasTarget) return;
            SideButton(0, "Montrer", Ui.Accent, () =>
            {
                Ask(ActionKind.ShowPaper, targetId, (int)paper);
                Close();
            });
        }

        /// <summary>Son papier tel que les autres le verront, sans le numéro : lui, le serveur le garde.</summary>
        Paper MyPaper(PaperKind kind)
        {
            World world = client.World;
            return new Paper
            {
                Kind = kind, OwnerId = client.PlayerId ?? "", OwnerName = world.Player.Name, Look = client.Look, HomeId = world.HasHome ? world.Commune.Id : "",
                JobId = world.Job != null && !world.Job.IsIllegal ? world.Job.Id : "", CarId = MyCar?.Id ?? "",
            };
        }

        // ---------------------------------------------------------------- Factures

        /// <summary>Celles à payer d'abord.</summary>
        List<Bill> Bills() => client.Bills.OrderBy(bill => bill.IsMine).ToList();

        void Pick(string id)
        {
            selectedId = id;
            pending = Pending.None;
        }

        void BuildBills()
        {
            Head("Factures");
            List<Bill> bills = Bills();
            if (bills.Count == 0)
            {
                Say(body, BodyInside, "Aucune facture.\nPour en faire une, touche un joueur près de toi.");
                return;
            }
            OpenList(bills.Count * RowStep);
            for (int i = 0; i < bills.Count; i++)
            {
                Bill bill = bills[i];
                string name = Protocol.FirstName(bill.OtherName);
                AddRow(i * RowStep, "argent", Ui.Money(bill.Amount), bill.IsMine ? $"Envoyée à {name}" : $"À payer, de {name}", bill.IsMine ? Ui.Muted : Ui.Accent, bill.Id == selectedId, () => Pick(bill.Id));
            }
        }

        void BuildBillSide()
        {
            Bill bill = client.Bills.FirstOrDefault(one => one.Id == selectedId);
            if (bill == null)
            {
                AddRule();
                if (client.Bills.Count > 0) Say(side, SideInside, "Touche une facture pour l'ouvrir.");
                return;
            }
            string name = Protocol.FirstName(bill.OtherName), sum = Ui.Money(bill.Amount);
            SideHead(bill.IsMine ? $"Envoyée à {bill.OtherName}" : $"{bill.OtherName} te demande", sum);
            if (bill.IsMine)
            {
                SideText($"Motif : {bill.Reason}\n\n{name} n'a pas encore répondu. Sans réponse, la facture tombe au bout de {Bill.Days} jours réels.", 156f, Low - 16f);
                SideButton(0, "Retirer la facture", Ui.Card, () => Ask(ActionKind.CancelBill, bill.Id));
                return;
            }
            if (pending == Pending.Cash || pending == Pending.Wave)
            {
                bool isWave = pending == Pending.Wave;
                string fee = isWave ? $"\n\nLa Vague ajoute {Wave.FeePercent} % de frais : {Ui.Money(Wave.FeeOf(bill.Amount))}." : "";
                SideText($"Motif : {bill.Reason}\n\nPayer {sum} à {name}, {(isWave ? "avec La Vague" : "en liquide")} ?{fee}", 156f, Low - Step - 16f);
                // « Oui » n'est jamais sous le doigt qui vient de choisir : un double appui ne paie pas.
                SideButton(1, "Non", Ui.Card, () => pending = Pending.None);
                SideButton(0, "Oui, payer", Ui.Accent, () => Ask(ActionKind.AnswerBill, bill.Id, isWave ? 2 : 1));
                return;
            }
            bool hasWave = client.World.Wave.IsOpen;
            SideText($"Motif : {bill.Reason}" + (hasWave ? $"\n\nAvec La Vague : {Wave.FeePercent} % de frais en plus." : ""), 156f, Low - (hasWave ? 2f : 1f) * Step - 16f);
            SideButton(hasWave ? 2 : 1, "Payer en liquide", Ui.Accent, () => pending = Pending.Cash);
            if (hasWave) SideButton(1, "Payer avec La Vague", Ui.Accent, () => pending = Pending.Wave);
            SideButton(0, "Refuser", Ui.Card, () => Ask(ActionKind.AnswerBill, bill.Id));
        }

        // ---------------------------------------------------------------- Contrats

        /// <summary>Ceux à signer, puis les retards, puis le reste.</summary>
        List<Deal> Deals() => client.Deals.OrderBy(deal => IsToSign(deal) ? 0 : deal.State == DealState.Late ? 1 : deal.State == DealState.Running ? 2 : 3).ToList();

        int Today => client.World.Clock.Day;

        string OtherName(Deal deal) => deal.FromId == client.PlayerId ? deal.ToName : deal.FromName;

        void BuildDeals()
        {
            Head("Contrats");
            List<Deal> deals = Deals();
            if (deals.Count == 0)
            {
                Say(body, BodyInside, "Aucun contrat.\nPour en proposer un, touche un joueur près de toi.");
                return;
            }
            OpenList(deals.Count * RowStep);
            for (int i = 0; i < deals.Count; i++)
            {
                Deal deal = deals[i];
                string state = IsToSign(deal) ? "à signer" : deal.State == DealState.Proposed ? "sans réponse" : deal.State == DealState.Late ? "en retard" : $"{deal.Paid} sur {deal.Length}";
                AddRow(i * RowStep, DealIcons[(int)deal.Kind % DealIcons.Length], DealNames[(int)deal.Kind % DealNames.Length], $"{Protocol.FirstName(OtherName(deal))}, {state}",
                    deal.State == DealState.Late ? Ui.Level(30f) : IsToSign(deal) ? Ui.Accent : Ui.Muted, deal.Id == selectedId, () => Pick(deal.Id));
            }
        }

        void BuildDealSide()
        {
            Deal deal = client.Deals.FirstOrDefault(one => one.Id == selectedId);
            if (deal == null)
            {
                AddRule();
                if (client.Deals.Count > 0) Say(side, SideInside, "Touche un contrat pour le lire.");
                return;
            }
            bool isFrom = deal.FromId == client.PlayerId, isBorrower = deal.Kind == DealKind.Loan && !isFrom, isLender = deal.Kind == DealKind.Loan && isFrom;
            string other = OtherName(deal), title = DealNames[(int)deal.Kind % DealNames.Length];
            if (deal.State == DealState.Proposed)
            {
                bool needsMe = IsToSign(deal), hasSigned = deal.IsDrafted && !needsMe;
                SideHead(deal.IsDrafted ? $"Avec {Protocol.FirstName(other)}" : isFrom ? $"Proposé à {other}" : $"{other} te propose", title);
                SideText($"{(hasSigned ? $"Tu as signé. On attend {Protocol.FirstName(other)}.\n\n" : "")}{LawyerWords(deal)}{Terms(deal)}\n\nSans réponse, la proposition tombe au bout de {Deal.ProposalMinutes} minutes.", 156f, Low - (needsMe ? Step : 0f) - 16f);
                if (!needsMe)
                {
                    SideButton(0, hasSigned ? "Annuler le contrat" : "Retirer ma proposition", Ui.Card, () => Ask(ActionKind.EndDeal, deal.Id));
                    return;
                }
                SideButton(1, "Signer", Ui.Accent, () => Ask(ActionKind.AnswerDeal, deal.Id, 1));
                SideButton(0, "Refuser", Ui.Card, () => Ask(ActionKind.AnswerDeal, deal.Id));
                return;
            }

            SideHead($"Avec {other}", title);
            if (pending == Pending.End)
            {
                SideText(isBorrower ? $"Rendre tout de suite ce qui reste, {Ui.Money(Left(deal))}, plus 1 % de frais ?"
                    : isLender ? $"Effacer la dette de {Protocol.FirstName(other)} ? Il te reste {Ui.Money(Left(deal))} à recevoir : tu ne les reverras pas." : $"Arrêter ce contrat ?\n\n{Breaking(deal)}", 156f, Low - Step - 16f);
                SideButton(1, isBorrower ? "Oui, tout rembourser" : isLender ? "Oui, effacer" : "Oui, arrêter", isBorrower ? Ui.Accent : Ui.Red, () => Ask(ActionKind.EndDeal, deal.Id));
                SideButton(0, "Non", Ui.Card, () => pending = Pending.None);
                return;
            }
            float y = 154f;
            void Line(string words, Color? color = null)
            {
                y += Ui.Label(side, new Rect(Pad, y, SideInside, 34f), words, Ui.Small, color, TextAnchor.UpperLeft).preferredHeight + 8f;
            }
            Ui.Bar(side, new Rect(Pad, y, SideInside, 18f), deal.Paid / (float)Mathf.Max(1, deal.Length), Ui.Accent);
            y += 26f;
            Line(deal.Paid > 1 ? $"{deal.Paid} échéances payées sur {deal.Length}" : $"{deal.Paid} échéance payée sur {deal.Length}");
            if (deal.State == DealState.Late) Line(deal.Missed > 1 ? $"En retard : {deal.Missed} échéances" : "En retard : une échéance", Ui.Level(30f));
            if (deal.Paid < deal.Length) Line($"Prochaine {When(deal.NextDay - Today)} : {Ui.Money(deal.Due(deal.Paid))}", deal.State == DealState.Late ? Ui.Level(30f) : (Color?)null);
            SideText(Terms(deal), y + 14f, Low - 16f);
            SideButton(0, isBorrower ? "Tout rembourser" : isLender ? "Effacer la dette" : "Arrêter le contrat", Ui.Card, () => pending = Pending.End);
        }

        static string When(int days) => days <= 0 ? "aujourd'hui" : days == 1 ? "demain" : $"dans {days} jours";

        /// <summary>Échéances qui restent, telles que le contrat les fixe.</summary>
        static int Left(Deal deal)
        {
            int left = 0;
            for (int n = deal.Paid; n < deal.Length; n++) left += deal.Due(n);
            return left;
        }

        /// <summary>Ce que coûte une rupture, dit avant de signer.</summary>
        static string Breaking(Deal deal) => deal.Kind == DealKind.Work
            ? "Journée commencée : payée si l'employeur arrête, pas si l'employé part."
            : "Journée commencée : due si le locataire arrête, rendue si c'est le propriétaire.";

        /// <summary>Les frais de La Vague sont pour celui qui paie : lui seul les lit.</summary>
        string Fee(Deal deal) => deal.PayerId == client.PlayerId ? $", plus {Ui.Money(Wave.FeeOf(deal.Due(0)))} de frais à chaque fois" : "";

        /// <summary>Le contrat en phrases, vu par le joueur : qui paie quoi, quand, et le total.</summary>
        string Terms(Deal deal)
        {
            if (deal.Length < 1) return "";
            bool isFrom = deal.FromId == client.PlayerId;
            string other = Protocol.FirstName(OtherName(deal)), sum = Ui.Money(deal.Amount), total = $"En tout : {Ui.Money(deal.Total)}";
            string days = deal.Length == 1 ? "pendant un jour de jeu" : $"pendant {deal.Length} jours de jeu";
            if (deal.Kind == DealKind.Work)
                return (isFrom ? $"Tu paies {sum} par jour à {other}, {days}." : $"{other} te paie {sum} par jour, {days}.") + $"\n\nTâche : {deal.Task}\n\n{total}{Fee(deal)}.\n\n{Breaking(deal)}";
            if (deal.Kind == DealKind.CarRent)
            {
                string model = CarModel.Find(deal.CarId)?.Name ?? (isFrom ? MyCar?.Name : null), car = model != null ? $" ({model})" : "";
                return (isFrom ? $"Tu loues ta voiture{car} à {other}, {days}.\n\n{other} te paie {sum} par jour." : $"{other} te loue sa voiture{car}, {days}.\n\nTu paies {sum} par jour.") + $"\n\n{total}{Fee(deal)}.\n\n{Breaking(deal)}";
            }
            string part = Ui.Money(deal.Due(0)), last = Ui.Money(deal.Due(deal.Length - 1)), who = isFrom ? $"{other} te rend" : "Tu rends";
            string back = deal.Length == 1 ? $"{who} {part} en une fois, au bout d'un mois de jeu."
                : $"{who} {part} par mois, pendant {deal.Length} mois" + (part == last ? "." : $" ; le dernier mois, {last}.");
            string interest = deal.Total > deal.Amount ? $", dont {Ui.Money(deal.Total - deal.Amount)} d'intérêt" : ", sans intérêt";
            return (isFrom ? $"Tu prêtes {sum} à {other}, plus {Ui.Money(Wave.FeeOf(deal.Amount))} de frais." : $"{other} te prête {sum}.") + $"\n\n{back}\n\n{total}{interest}{Fee(deal)}. Un mois dure {GameClock.RealTime(GameClock.DaysPerMonth)} réels.";
        }

        // ---------------------------------------------------------------- Formulaires

        bool CanPropose(DealKind kind)
        {
            if (kind == DealKind.Work) return true;
            Friend friend = client.FindFriend(targetId);
            bool isFriend = friend != null && friend.State != FriendState.AskedMe && friend.State != FriendState.Blocked;
            return isFriend && (kind == DealKind.Loan || MyCar != null);
        }

        InputField AddField(float y, string invitation, string typed, int limit, bool isSum, Action<string> onType)
        {
            Image box = Ui.Box(body, new Rect(Pad, y, BodyInside, Ui.Touch), Ui.Card);
            box.raycastTarget = true;
            var field = box.gameObject.AddComponent<InputField>();
            var place = new Rect(24f, 0f, BodyInside - (isSum ? 100f : 48f), Ui.Touch);
            int size = isSum ? 40 : Ui.Body;
            field.textComponent = Ui.Label(box.transform, place, "", size);
            field.placeholder = Ui.Label(box.transform, place, invitation, Ui.Body, Ui.Muted);
            if (isSum)
            {
                field.contentType = InputField.ContentType.IntegerNumber;
                Ui.Label(box.transform, new Rect(BodyInside - 70f, 0f, 46f, Ui.Touch), "F", 40, Ui.Muted, TextAnchor.MiddleRight);
            }
            field.customCaretColor = true;
            field.caretColor = Daylight.Ink;
            field.characterLimit = limit;
            field.text = typed;
            field.onValueChanged.AddListener(text =>
            {
                sentWords = "";
                onType(text);
            });
            return field;
        }

        /// <summary>Un texte tout fait à la place du champ, pour qui ne peut pas écrire. Un reste tapé avant est oublié.</summary>
        void AddChoice(float y, IReadOnlyList<string> texts, ref string chosen, string invitation, Action<string> onPick)
        {
            SetPhrases.Explain();
            if (!texts.Contains(chosen)) chosen = "";
            SetPhrases.Stepper(body, new Rect(Pad, y, BodyInside, Ui.Touch), texts, chosen, invitation, text =>
            {
                sentWords = "";
                onPick(text);
            });
        }

        /// <summary>La somme au clavier, et six montants courants dessous.</summary>
        void AddSum(ref float y, string label, int amount, int[] usual, Action<int> onChange)
        {
            Ui.Label(body, new Rect(Pad + 4f, y, BodyInside, 40f), label, Ui.Small, Ui.Muted);
            y += 42f;
            InputField field = AddField(y, "Combien ?", amount > 0 ? amount.ToString() : "", 7, true, text => onChange(int.TryParse(text, out int value) ? value : 0));
            y += Step;
            const int perRow = 3;
            float each = (BodyInside - (perRow - 1) * Gap) / perRow;
            for (int i = 0; i < usual.Length; i++)
            {
                int value = usual[i];
                Ui.Button(body, new Rect(Pad + i % perRow * (each + Gap), y + i / perRow * Step, each, Ui.Touch), value < 1000000 ? Ui.Money(value) : value < 2000000 ? "1 million" : $"{value / 1000000} millions", Ui.Card, () => field.text = value.ToString(), Ui.Small);
            }
            y += (usual.Length + perRow - 1) / perRow * Step;
        }

        void AddStepper(ref float y, string label, int value, int min, int max, Func<int, string> words, Action<int> onChange)
        {
            const float middle = 164f;
            float x = Pad + BodyInside - middle - 2f * Ui.Touch;
            PaperCard.Shrink(Ui.Label(body, new Rect(Pad + 4f, y, x - Pad - 8f, Ui.Touch), label, Ui.Body));
            Text shown = Ui.Label(body, new Rect(x + Ui.Touch, y, middle, Ui.Touch), words(value), Ui.Body, null, TextAnchor.MiddleCenter);
            void Turn(int by)
            {
                value = Mathf.Clamp(value + by, min, max);
                shown.text = words(value);
                sentWords = "";
                onChange(value);
            }
            Ui.Button(body, new Rect(x, y, Ui.Touch, Ui.Touch), null, Ui.Card, () => Turn(-1), Ui.Body, "precedent");
            Ui.Button(body, new Rect(x + Ui.Touch + middle, y, Ui.Touch, Ui.Touch), null, Ui.Card, () => Turn(1), Ui.Body, "suivant");
            y += Step;
        }

        void BuildBillForm()
        {
            Head("Faire une facture");
            float y = 104f;
            AddSum(ref y, "Somme", billAmount, BillSums, value => billAmount = value);
            Ui.Label(body, new Rect(Pad + 4f, y, BodyInside, 40f), "Motif", Ui.Small, Ui.Muted);
            if (!client.MayWrite) AddChoice(y + 42f, SetTexts.Reasons, ref billReason, "Pour quoi ?", text => billReason = text);
            else AddField(y + 42f, isCompact ? "Pour quoi ?" : "Pour quoi ? Réparation, repas…", billReason, Bill.MaxReasonLength, false, text => billReason = text);
        }

        /// <summary>Colonne du résumé : les phrases, puis le bouton ; gris tant que quelque chose manque, avec la raison.</summary>
        void BuildSummary(string title, string words, string problem, string button, Action onSend)
        {
            SideHead($"Pour {targetName}", title);
            if (sentWords.Length > 0)
            {
                SideText(sentWords, 156f, Low - 16f);
                SideButton(0, "Fermer", Ui.Accent, Close);
                return;
            }
            const float room = 76f;
            SideText(words, 156f, Low - room - 24f);
            if (problem.Length > 0) Ui.Label(side, new Rect(Pad, Low - room - 8f, SideInside, room), problem, Ui.Small, Ui.Warning, TextAnchor.MiddleCenter);
            SideButton(0, IsBusy ? "Envoi…" : button, problem.Length > 0 ? Ui.Disabled : Ui.Accent, problem.Length > 0 ? null : onSend);
        }

        void BuildBillSummary()
        {
            string reason = billReason.Trim();
            string problem = billAmount < Bill.MinAmount || billAmount > Bill.MaxAmount ? $"Une facture va de {Ui.Money(Bill.MinAmount)} à {Ui.Money(Bill.MaxAmount)}."
                : reason.Length == 0 ? client.MayWrite ? "Écris le motif." : "Choisis le motif."
                : client.Bills.Count(bill => bill.IsMine && bill.OtherId == targetId) >= Bill.MaxWaiting ? $"{Target} a déjà {Bill.MaxWaiting} factures de toi en attente." : "";
            string words = (billAmount > 0 ? $"Tu demandes {Ui.Money(billAmount)} à {Target}." : "") + (reason.Length > 0 ? $"\n\nMotif : {reason}" : "")
                + $"\n\n{Target} peut payer ou refuser. Sans réponse, la facture tombe au bout de {Bill.Days} jours réels.";
            BuildSummary("Facture", words.TrimStart('\n'), problem, "Envoyer", () => AskNew(ActionKind.SendBill, $"{targetId}|{reason}", billAmount));
        }

        void BuildDealForm()
        {
            float y = 28f;
            var kinds = new List<DealKind>();
            foreach (DealKind kind in new[] { DealKind.Work, DealKind.Loan, DealKind.CarRent })
                if (IsDrafting || CanPropose(kind)) kinds.Add(kind);
            if (kinds.Count == 1) Ui.Label(body, new Rect(Pad + 4f, y, BodyInside, 60f), "Proposer un travail", Ui.Heading);
            else
            {
                float each = (BodyInside - (kinds.Count - 1) * Gap) / kinds.Count;
                for (int i = 0; i < kinds.Count; i++)
                {
                    DealKind kind = kinds[i];
                    Ui.Tab(body, new Rect(Pad + i * (each + Gap), y, each, Ui.Touch), DealTabs[(int)kind], kind == Form.Kind, () =>
                    {
                        if (kind == Form.Kind) return;
                        // Un salaire n'est pas une somme prêtée : on repart de zéro.
                        Form = new Deal { Kind = kind, Length = 1, Task = Form.Task };
                        sentWords = "";
                    });
                }
            }
            y += Ui.Touch + 4f;
            bool isLoan = Form.Kind == DealKind.Loan;
            int longest = !isLoan ? Deal.MaxDays : IsDrafting ? Deal.MaxDraftedMonths : Deal.MaxMonths;
            AddSum(ref y, isLoan ? "Somme prêtée" : Form.Kind == DealKind.Work ? "Salaire par jour de jeu" : "Prix par jour de jeu", Form.Amount, IsDrafting && isLoan ? DraftedLoans : DealSums[(int)Form.Kind], value => Form.Amount = value);
            y += 6f;
            // Un contrat d'avocat dure jusqu'à un mois : après quatorze jours, on avance de jour réel en jour réel.
            if (IsDrafting && !isLoan) AddStepper(ref y, "Durée", RankOf(Form.Length), 1, RankOf(Deal.MaxDraftedDays), rank => rank == 1 ? "1 jour" : $"{DaysAt(rank)} jours", rank => Form.Length = DaysAt(rank));
            else AddStepper(ref y, "Durée", Form.Length, 1, longest, count => isLoan ? $"{count} mois" : count == 1 ? "1 jour" : $"{count} jours", value => Form.Length = value);
            if (IsDrafting) AddStepper(ref y, "Honoraires", fee / FeeStep, Deal.MinFee / FeeStep, Deal.MaxFee / FeeStep, count => Ui.Money(count * FeeStep), value => fee = value * FeeStep);
            if (isLoan) AddStepper(ref y, "Intérêt", Form.Interest, 0, Deal.MaxInterest, percent => percent == 0 ? "Aucun" : $"{percent} %", value => Form.Interest = value);
            else if (Form.Kind == DealKind.Work && !client.MayWrite)
            {
                string task = Form.Task;
                AddChoice(y, SetTexts.Tasks, ref task, "Quelle tâche ?", text => Form.Task = text);
                Form.Task = task;
            }
            else if (Form.Kind == DealKind.Work) AddField(y, isCompact ? "Quelle tâche ?" : "Quelle tâche ? Tenir l'étal, livrer…", Form.Task, Deal.MaxTaskLength, false, text => Form.Task = text);
        }

        void BuildDealSummary()
        {
            var deal = new Deal
            {
                Kind = draft.Kind, FromId = client.PlayerId ?? "", FromName = client.World.Player.Name, ToId = targetId, ToName = targetName, Amount = draft.Amount, Length = draft.Length,
                Interest = draft.Kind == DealKind.Loan ? draft.Interest : 0, Task = draft.Kind == DealKind.Work ? draft.Task.Trim() : "",
            };
            string refusal = deal.Refusal();
            string problem = refusal.Length > 0 ? refusal : deal.Kind == DealKind.Work && deal.Task.Length == 0 ? client.MayWrite ? "Écris la tâche à faire." : "Choisis la tâche à faire."
                : client.Deals.Count >= Deal.MaxDeals ? $"Tu as déjà {Deal.MaxDeals} contrats." : "";
            string words = refusal.Length > 0 ? "Remplis le contrat : le résumé s'écrit ici." : $"{Terms(deal)}\n\n{Target} peut signer ou refuser.";
            BuildSummary(DealNames[(int)deal.Kind], words, problem, "Proposer", () => AskNew(ActionKind.ProposeDeal, deal.Encode()));
        }
    }
}
