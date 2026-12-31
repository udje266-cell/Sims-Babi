using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Ceux qui habitent avec le joueur : qui est là, comment il va, ce qu'il paie, et à qui proposer de venir.
    /// Rien ne se décide ici : chaque bouton envoie une demande au serveur.
    /// </summary>
    public sealed class HouseholdPanel
    {
        const float Width = 700f, Height = 690f, Pad = 16f, Inside = Width - 2f * Pad, Header = 116f, Row = 102f, Step = Row + 10f, Heading = 52f;
        static readonly NeedType[] Shown = { NeedType.Hunger, NeedType.Energy, NeedType.Hygiene, NeedType.Social, NeedType.Fun };

        readonly RectTransform parent;
        readonly OnlineClient client;
        readonly World world;
        readonly Shapes shapes;
        readonly Action<SimAgent> talk;
        RectTransform panel;
        Texture face;

        /// <summary>Celui dont la fiche est ouverte, ou null pour la liste ; puis celui à qui l'on a demandé une fois de partir.</summary>
        Neighbour person;
        string leaving = "", drawn = "";

        /// <summary>L'enfant dont la fiche est ouverte, par sa place, ou -1 ; puis le prénom en train d'être tapé.</summary>
        int child = -1;
        string typedName = "";
        float scrolled = 1f;
        ScrollRect cares;
        float nextLook;

        /// <param name="onTalk">Ouvre la discussion avec un voisin qui habite ici.</param>
        public HouseholdPanel(RectTransform parent, OnlineClient client, Shapes shapes, Action<SimAgent> onTalk)
        {
            this.parent = parent;
            this.client = client;
            this.shapes = shapes;
            talk = onTalk;
            world = client.World;
        }

        public bool IsOpen => panel != null;

        public void Open(Neighbour chosen)
        {
            Close();
            Select(chosen);
        }

        public void Open(Child chosen)
        {
            Close();
            Select(chosen);
        }

        public void Close()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            if (face != null) UnityEngine.Object.Destroy(face);
            panel = null;
            face = null;
            person = null;
            child = -1;
            leaving = "";
        }

        void Select(Neighbour chosen)
        {
            if (face != null) UnityEngine.Object.Destroy(face);
            face = chosen != null ? FacePicture.Take(Look.ForNeighbour(chosen), shapes) : null;
            person = chosen;
            child = -1;
            leaving = "";
            Draw();
        }

        void Select(Child chosen)
        {
            if (face != null) UnityEngine.Object.Destroy(face);
            face = FacePicture.Take(ChildBody.LookOf(chosen, client.Look), shapes, chosen);
            person = null;
            child = chosen.Slot;
            typedName = leaving = "";
            scrolled = 1f;
            Draw();
        }

        public void Tick()
        {
            if (!IsOpen || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.25f;
            // Il est parti pendant qu'on regardait sa fiche.
            if (person != null && !world.Household.Has(person)) Select((Neighbour)null);
            else if (child >= 0 && Opened == null) Select((Neighbour)null);
            // Pendant qu'on tape un prénom, l'écran ne bouge pas.
            else if (State != drawn && typedName.Length == 0) Draw();
        }

        /// <summary>L'enfant de la fiche ouverte. Le serveur renvoie la famille entière : on le retrouve à chaque fois.</summary>
        Child Opened => child < 0 ? null : world.Family.At(child);

        string State
        {
            get
            {
                Household household = world.Household;
                string state = $"{world.Neighbours.Version} {client.FlatVersion} {client.FriendsVersion} {household.Dishes} {household.FreeBeds} {household.WhyCannotWash()} {world.Clock.Day}{FamilyState}";
                if (person == null) return state;
                Housemate mate = household.Find(person);
                SimAgent body = world.FindBody(person);
                state += $" {mate?.Spirit:0} {body?.ActivityLabel} {household.WhyCannotAskChore(person)}";
                if (mate != null)
                    foreach (NeedType need in Shown) state += $" {mate.Needs[need] / 4f:0}";
                return state;
            }
        }

        void Draw()
        {
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            drawn = State;
            panel = Ui.Anchored(parent, new Vector2(1f, 0f), new Vector2(-Ui.Margin, 16f), new Vector2(Width, Height), Ui.Window, "Maisonnée");
            Ui.CloseButton(panel, Width, Close);
            Housemate mate = world.Household.Find(person);
            if (Opened != null) DrawChild(Opened);
            else if (mate != null) DrawCard(mate);
            else DrawList();
        }

        // ---------------------------------------------------------------- La liste

        void DrawList()
        {
            Household household = world.Household;
            Ui.Label(panel, new Rect(Pad + 8f, 14f, 480f, 50f), "Ma maisonnée", Ui.Title);
            string beds = household.FreeBeds > 0 ? $"{household.Beds} lits, dont {household.FreeBeds} libre{(household.FreeBeds > 1 ? "s" : "")}" : "Pas de lit libre";
            Ui.Label(panel, new Rect(Pad + 8f, 66f, 540f, 40f), household.WhyIsNoHome() ?? beds, Ui.Small, Ui.Muted);

            var rows = new List<Action<RectTransform, float>>();
            var heights = new List<float>();
            void Add(float height, Action<RectTransform, float> draw)
            {
                heights.Add(height);
                rows.Add(draw);
            }
            void Title(string text) => Add(Heading, (list, y) => Ui.Label(list, new Rect(8f, y, Inside - 16f, Heading), text, Ui.Small, Ui.Muted));

            if (client.FlatAsker.Length > 0) Add(Step, DrawInvitation);
            if (household.Dishes > 0) Add(Step, DrawDishes);
            foreach (Housemate mate in household.All) Add(Step, (list, y) => DrawMate(list, y, mate));
            if (client.FlatmateId.Length > 0) Add(Step, DrawFlatmate);

            if (Family.IsShown)
            {
                Title("Les enfants");
                foreach (Child each in world.Family.All) Add(Step, (list, y) => DrawChildLine(list, y, each));
                foreach (Action<RectTransform, float> line in Arrivals()) Add(Step, line);
            }

            Title("Proposer d'habiter ici");
            foreach (Neighbour neighbour in Candidates()) Add(Step, (list, y) => DrawCandidate(list, y, neighbour));
            if (client.FlatmateId.Length == 0 && client.Friends.Count > 0)
            {
                Title("Habiter avec un autre joueur");
                foreach (Friend friend in client.Friends)
                    if (friend.State != FriendState.AskedMe) Add(Step, (list, y) => DrawFriend(list, y, friend));
            }

            float total = 0f;
            foreach (float height in heights) total += height;
            RectTransform content = Ui.Scroll(panel, new Rect(Pad, Header, Inside, Height - Header - 16f), new Vector2(Inside, total));
            float at = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i](content, at);
                at += heights[i];
            }
        }

        /// <summary>La famille, puis les voisins déjà amis.</summary>
        List<Neighbour> Candidates()
        {
            var candidates = new List<Neighbour>();
            foreach (Neighbour parent in Neighbour.Family)
                if (!world.Household.Has(parent)) candidates.Add(parent);
            foreach (Bond bond in world.Neighbours.All)
                if (bond.HasMet && bond.Level >= BondLevel.Friend && !world.Household.Has(bond.Neighbour)) candidates.Add(bond.Neighbour);
            return candidates;
        }

        /// <summary>Une ligne : deux textes, et la place d'un bouton à droite.</summary>
        static Image Line(RectTransform list, float y, string title, string detail, Color? tint = null, float free = 220f)
        {
            Image row = Ui.Box(list, new Rect(0f, y, Inside, Row), Ui.Card);
            Ui.Fit(Ui.Label(row.transform, new Rect(24f, 8f, Inside - free - 30f, 48f), title, Ui.Body));
            Ui.Fit(Ui.Label(row.transform, new Rect(24f, 54f, Inside - free - 30f, 40f), detail, Ui.Small, tint ?? Ui.Muted));
            return row;
        }

        static void Button(Image row, string label, Color color, Action onClick) =>
            Ui.Button(row.transform, new Rect(Inside - 212f, (Row - Ui.Touch) / 2f, 200f, Ui.Touch), label, onClick != null ? color : Ui.Disabled, onClick);

        void DrawInvitation(RectTransform list, float y)
        {
            Image row = Line(list, y, $"{client.FlatAsker} te propose d'habiter ensemble", $"Ta part : {Ui.Money(client.FlatOffer)} par mois", Ui.GoldEdge, 316f);
            Button(row, "Accepter", Ui.Accent, () => client.Do(ActionKind.AnswerFlatmate, client.FlatAsker, client.FlatOffer + 1));
            Ui.Button(row.transform, new Rect(Inside - 314f, (Row - Ui.Touch) / 2f, 94f, Ui.Touch), null, Ui.Card, () => client.Do(ActionKind.AnswerFlatmate), Ui.Body, "fermer");
        }

        void DrawDishes(RectTransform list, float y)
        {
            Household household = world.Household;
            string problem = household.WhyCannotWash();
            Image row = Line(list, y, $"Vaisselle sale : {household.Dishes}", problem ?? (household.IsMessy ? "Ça commence à agacer tout le monde" : "Vingt minutes de jeu"), household.IsMessy ? Ui.Warning : (Color?)null);
            Button(row, "Laver", Ui.Accent, problem == null ? () => client.Do(ActionKind.WashDishes) : (Action)null);
        }

        void DrawMate(RectTransform list, float y, Housemate mate)
        {
            Image row = Line(list, y, mate.Person.Name, $"{mate.SpiritLabel}, {Ui.Money(world.Household.ShareOf(mate))} par mois", mate.IsLeaving ? Ui.GoldEdge : (Color?)null);
            Ui.MakeClickable(row, () => Select(mate.Person));
            Button(row, "Voir", Ui.Card, () => Select(mate.Person));
        }

        void DrawFlatmate(RectTransform list, float y)
        {
            string detail = client.IsFlatHost ? $"Te verse {Ui.Money(client.FlatShare)} par mois" : $"Tu lui verses {Ui.Money(client.FlatShare)} par mois";
            if (client.FlatMissed > 0) detail = "Un mois impayé";
            Image row = Line(list, y, client.IsFlatHost ? $"{client.FlatmateName} habite ici" : $"Tu as la clé de {client.FlatmateName}", detail, client.FlatMissed > 0 ? Ui.Warning : (Color?)null);
            bool isSure = leaving == client.FlatmateId;
            Button(row, isSure ? "Oui, arrêter" : "Arrêter", isSure ? Ui.Red : Ui.Card, () =>
            {
                if (isSure) client.Do(ActionKind.EndFlat);
                leaving = isSure ? "" : client.FlatmateId;
                Draw();
            });
        }

        void DrawCandidate(RectTransform list, float y, Neighbour neighbour)
        {
            Household household = world.Household;
            string problem = household.WhyCannotInvite(neighbour);
            Image row = Line(list, y, $"{neighbour.Name}, {(neighbour.Kin ?? (neighbour.IsWoman ? "voisine" : "voisin"))}", problem ?? $"Paierait {Ui.Money(household.OfferOf(neighbour))} par mois");
            Button(row, "Proposer", Ui.Accent, problem == null ? () => client.Do(ActionKind.InviteHousemate, neighbour.Id) : (Action)null);
        }

        void DrawFriend(RectTransform list, float y, Friend friend)
        {
            Household household = world.Household;
            string problem = !world.Wave.IsOpen ? "Il te faut un compte La Vague" : household.WhyNoRoom();
            Image row = Line(list, y, friend.Name, problem ?? $"Paierait {Ui.Money(household.FlatmateShare)} par mois");
            Button(row, "Proposer", Ui.Accent, problem == null ? () => client.Do(ActionKind.InviteFlatmate, friend.Id) : (Action)null);
        }

        // ---------------------------------------------------------------- Les enfants

        string FamilyState
        {
            get
            {
                Family family = world.Family;
                string state = $" {family.All.Count} {family.ExpectingLabel} {family.HasNanny} {family.AreAtGrandma} {family.WhyCannotHaveBaby()} {family.WhyCannotAdopt(ChildStage.Baby)} {family.WhyCannotAdopt(ChildStage.Child)} {family.WhyCannotHostCousin()}";
                Child shown = Opened;
                foreach (Child each in family.All)
                    if (shown == null || shown == each) state += $" {each.Name} {each.Stage} {each.ClosenessLabel} {PlaceOf(each)} {family.DaysToGrow(each)}";
                if (shown == null) return state;
                foreach (NeedType need in Shown) state += $" {shown.Needs[need] / 4f:0}";
                foreach (CareAct act in family.ActsFor(shown)) state += family.WhyCannot(act, shown) == null ? "1" : "0";
                return $"{state} {shown.Grade:0} {shown.IsPrivateSchool} {shown.IsNamed} {shown.Traits.Count}";
            }
        }

        string PlaceOf(Child each)
        {
            if (world.Family.AreAtGrandma) return "Chez sa grand-mère, en attendant que tu rentres";
            SimAgent body = world.FindBody(each);
            if (world.Family.HasNanny && (body == null || body.IsHome)) return "Avec la nounou";
            if (each.Stage == ChildStage.Baby) return world.Clock.IsNight ? "Dort" : "Dans son lit";
            return body == null ? "À la maison" : body.ActivityLabel;
        }

        void DrawChildLine(RectTransform list, float y, Child each)
        {
            Image row = Line(list, y, $"{each.Name}, {each.Kin}", $"{each.StageLabel}. {PlaceOf(each)}", each.Needs[each.Needs.Lowest] < 35f ? Ui.Warning : (Color?)null);
            Ui.MakeClickable(row, () => Select(each));
            Button(row, "Voir", Ui.Card, () => Select(each));
        }

        /// <summary>Celui que l'on attend, puis les façons d'agrandir la famille. Ce qui n'est pas ouvert au joueur n'est pas montré.</summary>
        List<Action<RectTransform, float>> Arrivals()
        {
            Family family = world.Family;
            var lines = new List<Action<RectTransform, float>>();
            void Way(string title, string detail, string label, string problem, ActionKind action, int value = 0) => lines.Add((list, y) =>
                Button(Line(list, y, title, problem ?? detail), label, Ui.Accent, problem == null ? () => client.Do(action, "", value) : (Action)null));

            if (family.IsExpecting) lines.Add((list, y) => Line(list, y, "Bientôt un de plus à la maison", family.ExpectingLabel, Ui.Gain, 0f));
            if (family.All.Count >= Family.MaxChildren) return lines;
            if (family.CanFound && !family.IsExpecting)
            {
                Neighbour partner = world.Love.Partner;
                if (partner != null) Way("Avoir un enfant", $"En parler avec {partner.Name}", "En parler", family.WhyCannotHaveBaby(), ActionKind.PlanBaby);
                string file = $"Dossier : {Ui.Money(Family.AdoptionCost)}, réponse en {Family.AdoptionDays} jours";
                Way("Adopter un bébé", file, "Adopter", family.WhyCannotAdopt(ChildStage.Baby), ActionKind.AdoptChild, (int)ChildStage.Baby);
                Way("Adopter un enfant", file, "Adopter", family.WhyCannotAdopt(ChildStage.Child), ActionKind.AdoptChild, (int)ChildStage.Child);
            }
            Way("Accueillir un petit cousin", "La famille te rappellera", "Proposer", family.WhyCannotHostCousin(), ActionKind.OfferCousin);
            return lines;
        }

        void DrawChild(Child shown)
        {
            Family family = world.Family;
            const float size = 176f, left = Pad + size + 24f;
            Glass portrait = Ui.Pane(panel, new Rect(Pad, Pad, size, size), new Color(0.55f, 0.78f, 0.80f), 20f, Color.white);
            var photo = Ui.Place(Ui.Rect(portrait.transform, "Visage"), new Rect(6f, 6f, size - 12f, size - 12f)).gameObject.AddComponent<RawImage>();
            photo.texture = face;
            photo.raycastTarget = false;
            Ui.Label(panel, new Rect(left, 14f, 330f, 58f), shown.Name, Ui.Title);
            int days = family.DaysToGrow(shown);
            Ui.Fit(Ui.Label(panel, new Rect(left, 70f, 370f, 40f), days < 0 ? $"{shown.StageLabel}, {shown.Kin}" : $"{shown.StageLabel}, {shown.Kin}. Grandit dans {days} jour{(days > 1 ? "s" : "")}", Ui.Small, Ui.Muted));
            Ui.Fit(Ui.Label(panel, new Rect(left, 110f, Width - left - Pad, 40f), PlaceOf(shown), Ui.Small));
            var traits = new List<string>();
            foreach (Trait trait in shown.Traits) traits.Add(trait.NameFor(shown.IsGirl));
            Ui.Fit(Ui.Label(panel, new Rect(left, 150f, Width - left - Pad, 40f), traits.Count == 0 ? shown.ClosenessLabel : $"{shown.ClosenessLabel}. {string.Join(", ", traits)}", Ui.Small, Ui.Gain));

            float each = Inside / Shown.Length;
            for (int i = 0; i < Shown.Length; i++)
            {
                float value = shown.Needs[Shown[i]] / Needs.Max;
                Ui.Label(panel, new Rect(Pad + i * each, 212f, each - 10f, 38f), Needs.Label(Shown[i]), Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                Ui.Bar(panel, new Rect(Pad + i * each + 6f, 254f, each - 22f, 14f), value, Ui.Level(value * 100f));
            }

            // Ce que l'on peut faire maintenant d'abord, sur deux colonnes.
            List<CareAct> acts = family.ActsFor(shown);
            acts.Sort((a, b) =>
            {
                int order = (family.WhyCannot(a, shown) == null ? 0 : 1) - (family.WhyCannot(b, shown) == null ? 0 : 1);
                return order != 0 ? order : CareAct.IndexOf(a) - CareAct.IndexOf(b);
            });
            const float Gap = 8f, Half = (Inside - Gap) / 2f, Down = Ui.Touch + Gap;
            bool isPupil = shown.Stage != ChildStage.Baby, isCousin = shown.Origin == ChildOrigin.Cousin;
            float total = (shown.IsNamed ? 0f : Down) + (acts.Count + 1) / 2 * Down + 44f + (isPupil ? 44f + Down : 0f) + (isCousin ? Down : 0f);
            if (cares != null) scrolled = cares.verticalNormalizedPosition;
            RectTransform content = Ui.Scroll(panel, new Rect(Pad, 288f, Inside, Height - 288f - 14f), new Vector2(Inside, total));
            cares = content.GetComponentInParent<ScrollRect>();
            if (cares != null) cares.verticalNormalizedPosition = scrolled;
            float y = 0f;
            string id = shown.Id;
            if (!shown.IsNamed)
            {
                DrawName(content, y, shown);
                y += Down;
            }
            // Une même raison pour tout (il dort, il est à l'école) se lit déjà en haut : les gestes gardent leur nom.
            string reason = acts.Count > 0 ? family.WhyCannot(acts[0], shown) : null;
            bool isSame = reason != null && acts.TrueForAll(act => family.WhyCannot(act, shown) == reason);
            for (int i = 0; i < acts.Count; i++)
            {
                CareAct act = acts[i];
                string problem = family.WhyCannot(act, shown);
                Ui.Button(content, new Rect(i % 2 * (Half + Gap), y + i / 2 * Down, Half, Ui.Touch), problem == null || isSame ? act.Label : problem, problem == null ? Ui.Accent : Ui.Disabled,
                    problem == null ? () => client.Do(ActionKind.CareForChild, id, CareAct.IndexOf(act)) : (Action)null, Ui.Small, act.Icon);
            }
            y += (acts.Count + 1) / 2 * Down;
            if (isPupil)
            {
                string homework = shown.Homework == HomeworkState.ToDo ? "devoirs à faire" : shown.Homework == HomeworkState.None ? "pas de devoirs" : "devoirs faits";
                Ui.Fit(Ui.Label(content, new Rect(8f, y, Inside - 16f, 44f), $"Moyenne : {shown.Grade:0} sur 20, {homework}", Ui.Small));
                y += 44f;
                Ui.Tab(content, new Rect(0f, y, Half, Ui.Touch), $"École publique, {Ui.Money(Family.PublicSchoolCost)}", !shown.IsPrivateSchool, () => client.Do(ActionKind.ChooseSchool, id));
                Ui.Tab(content, new Rect(Half + Gap, y, Half, Ui.Touch), $"École privée, {Ui.Money(Family.PrivateSchoolCost)}", shown.IsPrivateSchool, () => client.Do(ActionKind.ChooseSchool, id, 1));
                y += Down;
            }
            Ui.Fit(Ui.Label(content, new Rect(8f, y, Inside - 16f, 44f), $"{(isPupil ? "École et cantine" : "Couches et lait")} : {Ui.Money(family.MonthlyCostOf(shown))} par mois", Ui.Small, Ui.Muted));
            y += 44f;
            if (!isCousin) return;
            bool isSure = leaving == id;
            Ui.Button(content, new Rect(0f, y, Inside, Ui.Touch), isSure ? $"Oui, raccompagner {shown.Name}" : "Le raccompagner chez ses parents".Replace("Le ", shown.IsGirl ? "La " : "Le "), isSure ? Ui.Red : Ui.Card, () =>
            {
                if (isSure) client.Do(ActionKind.TakeCousinHome, id);
                leaving = isSure ? "" : id;
                Draw();
            }, Ui.Body, "sortie");
        }

        /// <summary>Son prénom se choisit une seule fois. Le serveur le relit avec le même filtre que les autres noms.</summary>
        void DrawName(RectTransform content, float y, Child shown)
        {
            Image field = Ui.Box(content, new Rect(0f, y, Inside - 216f, Ui.Touch), Ui.Card);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(26f, 0f, Inside - 260f, Ui.Touch), "", 34);
            input.placeholder = Ui.Label(field.transform, new Rect(26f, 0f, Inside - 260f, Ui.Touch), "Choisir son prénom", 30, Ui.Muted);
            input.characterLimit = Protocol.MaxNameLength;
            input.text = typedName;
            input.onValueChanged.AddListener(typed => typedName = typed);
            string id = shown.Id;
            Ui.Button(content, new Rect(Inside - 208f, y, 208f, Ui.Touch), "Donner", Ui.Accent, () =>
            {
                if (typedName.Trim().Length == 0) return;
                client.Do(ActionKind.NameChild, $"{id} {typedName.Trim()}");
                typedName = "";
            });
        }

        // ---------------------------------------------------------------- La fiche

        void DrawCard(Housemate mate)
        {
            Household household = world.Household;
            SimAgent body = world.FindBody(person);
            const float size = 176f, left = Pad + size + 24f;
            Glass portrait = Ui.Pane(panel, new Rect(Pad, Pad, size, size), new Color(0.93f, 0.72f, 0.36f), 20f, Color.white);
            var photo = Ui.Place(Ui.Rect(portrait.transform, "Visage"), new Rect(6f, 6f, size - 12f, size - 12f)).gameObject.AddComponent<RawImage>();
            photo.texture = face;
            photo.raycastTarget = false;
            Ui.Label(panel, new Rect(left, 14f, 330f, 58f), person.Name, Ui.Title);
            Ui.Fit(Ui.Label(panel, new Rect(left, 70f, 370f, 40f), household.LabelOf(person), Ui.Small, Ui.Muted));
            Ui.Fit(Ui.Label(panel, new Rect(left, 110f, Width - left - Pad, 40f), body == null ? "T'attend à la maison" : body.ActivityLabel, Ui.Small));
            string mood = mate.IsLeaving ? $"Part dans {Mathf.Max(0, mate.LeavesDay - world.Clock.Day)} jours" : mate.SpiritLabel;
            Ui.Fit(Ui.Label(panel, new Rect(left, 150f, Width - left - Pad, 40f), $"{mood}. Verse {Ui.Money(household.ShareOf(mate))} par mois", Ui.Small, mate.IsLeaving ? Ui.GoldEdge : Ui.Gain));

            float each = Inside / Shown.Length;
            for (int i = 0; i < Shown.Length; i++)
            {
                float value = mate.Needs[Shown[i]] / Needs.Max;
                Ui.Label(panel, new Rect(Pad + i * each, 212f, each - 10f, 38f), Needs.Label(Shown[i]), Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);
                Ui.Bar(panel, new Rect(Pad + i * each + 6f, 254f, each - 22f, 14f), value, Ui.Level(value * 100f));
            }

            float y = 292f;
            void Act(string label, string icon, Color color, string problem, Action onClick)
            {
                Ui.Button(panel, new Rect(Pad, y, Inside, Ui.Touch), problem == null ? label : $"{label} : {char.ToLowerInvariant(problem[0])}{problem.Substring(1)}", problem == null ? color : Ui.Disabled, problem == null ? onClick : null, Ui.Body, icon);
                y += Ui.Touch + 6f;
            }
            Act("Discuter", "social", Ui.Accent, body == null || !body.IsHome ? "N'est pas à la maison" : body.IsAsleep ? "Dort en ce moment" : null, () =>
            {
                if (world.Neighbours.Find(person.Id) != null) talk(body);
                else client.Do(ActionKind.TalkTo, person.Id);
            });
            Act("Demander la vaisselle", "menage", Ui.Card, household.WhyCannotAskChore(person), () => client.Do(ActionKind.AskChore, person.Id));
            string id = person.Id;
            if (mate.IsLeaving) Act("Lui demander de rester", "maison", Ui.Card, mate.IsOwnChoice ? "Sa décision est prise" : null, () => client.Do(ActionKind.KeepHousemate, id));
            else
            {
                bool isSure = leaving == id;
                Act(isSure ? $"Oui, partir dans {Household.NoticeDays} jours" : "Lui demander de partir", "sortie", isSure ? Ui.Red : Ui.Card, null, () =>
                {
                    if (isSure) client.Do(ActionKind.SendHousemateAway, id);
                    leaving = isSure ? "" : id;
                    Draw();
                });
            }
        }
    }
}
