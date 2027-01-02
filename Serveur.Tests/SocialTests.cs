using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>L'annuaire de la ville : retrouver un joueur par son nom ou son code, et les refus.</summary>
    public partial class ServerTests
    {
        (SearchState State, List<FoundPlayer> Found) Search(Phone phone, string text)
        {
            Do(phone, ActionKind.SearchPlayers, text);
            PacketReader packet = phone.All(ServerMessage.Found).Last();
            var state = (SearchState)packet.Byte();
            var found = new List<FoundPlayer>();
            for (int count = packet.Byte(); count > 0; count--)
                found.Add(new FoundPlayer { Id = packet.Text(), Name = packet.Text(), Code = packet.Text(), IsAsked = packet.Byte() == 1, State = (FriendState)packet.Byte(), Look = packet.Look() });
            return (state, found);
        }

        string[] NamesFor(Phone phone, string text) => Search(phone, text).Found.Select(found => found.Name).ToArray();

        /// <summary>Un joueur trouvable par son nom.</summary>
        Phone JoinListed(string name)
        {
            Phone phone = Join(name);
            Do(phone, ActionKind.SetFindable, "", 1);
            return phone;
        }

        void Choose(Phone phone, PrivacySetting setting, Audience audience) => Do(phone, ActionKind.SetPrivacy, "", (int)setting * 4 + (int)audience);

        /// <summary>Laisse ses amis voir où il est.</summary>
        void Share(Phone phone) => Choose(phone, PrivacySetting.Place, Audience.Known);

        PlayerCard See(Phone phone, string id)
        {
            Do(phone, ActionKind.SeePlayer, id);
            PacketReader packet = phone.All(ServerMessage.Profile).Last();
            var card = new PlayerCard { Id = packet.Text(), Status = (ProfileState)packet.Byte() };
            if (card.Status != ProfileState.Shown) return card;
            card.Name = packet.Text();
            card.Code = packet.Text();
            card.Look = packet.Look();
            card.State = (FriendState)packet.Byte();
            card.Place = packet.Text();
            card.PersonaId = packet.Text();
            card.JobId = packet.Text();
            int flags = packet.Byte();
            card.IsFriend = (flags & 1) != 0;
            card.IsAsked = (flags & 2) != 0;
            card.TakesRequests = (flags & 4) != 0;
            return card;
        }

        /// <summary>Ce que la liste d'amis de ce téléphone dit d'un joueur.</summary>
        static Friend InList(Phone phone, string id)
        {
            PacketReader packet = phone.All(ServerMessage.Friends).Last();
            for (int count = packet.Int(); count > 0; count--)
            {
                var friend = new Friend
                {
                    Id = packet.Text(), Name = packet.Text(), State = (FriendState)packet.Byte(), OperatorId = packet.Text(), Number = packet.Text(), Unread = packet.Byte(),
                    HomeId = packet.Text(), IsHomeOpen = packet.Byte() == 1, SharesPlace = packet.Byte() == 1
                };
                if (friend.Id == id) return friend;
            }
            return null;
        }

        static (string Code, bool IsFindable) CardOf(Phone phone)
        {
            PacketReader card = phone.All(ServerMessage.Card).Last();
            return (card.Text(), card.Byte() == 1);
        }

        [Test]
        public void Search_FindsAnyone_WhereverTheyAre()
        {
            Phone aya = Join("Aya Koné"), awa = JoinListed("Awa N'Dri-Koffi"), street = JoinListed("Moussa Traoré");
            Do(street, ActionKind.MoveHome, "yopougon", (int)Core.HousingType.Studio);
            Do(street, ActionKind.GoOut);
            Assert.That(NamesFor(aya, "traore"), Is.EqualTo(new[] { "Moussa Traoré" }), "sans accent, dans une autre rue");
            Assert.That(NamesFor(aya, "KOF"), Is.EqualTo(new[] { awa.Player.Account.Name }), "début du deuxième nom de famille");
            Assert.That(NamesFor(aya, "ndri awa"), Has.Length.EqualTo(1), "les mots dans le désordre");
            Assert.That(NamesFor(aya, "awa traore"), Is.Empty, "tous les mots comptent");

            server.Disconnect(awa.Player, awa);
            Wait(GameDay);
            Assert.That(NamesFor(aya, "awa"), Has.Length.EqualTo(1), "hors ligne aussi");
        }

        [Test]
        public void Search_ByCode_WorksForEveryone()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            string code = CardOf(koffi).Code;
            Assert.That(code, Has.Length.EqualTo(Protocol.CodeLength));
            Assert.That(code, Is.Not.EqualTo(CardOf(aya).Code));
            foreach (string typed in new[] { "BABI-" + code, code.ToLowerInvariant(), "babi " + code })
                Assert.That(Search(aya, typed).Found.Single().Id, Is.EqualTo(koffi.Id), typed);
            Assert.That(NamesFor(aya, CardOf(aya).Code), Is.Empty, "on ne se trouve pas soi-même");
            Assert.That(NamesFor(aya, koffi.Id), Is.Empty, "le numéro interne ne sert pas à chercher");
        }

        [Test]
        public void Search_ByName_RespectsTheChoice_AndHidesMinorsFirst()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi"), adult = Join("Koffi Bamba"), young = Join("Koffi Yao");
            Assert.That(NamesFor(aya, "koffi"), Is.Empty, "personne n'a dit être adulte");
            Do(adult, ActionKind.TellBirth, "", 19900101);
            Do(young, ActionKind.TellBirth, "", now.Year * 10000 - 120000 + 101);
            Assert.That(NamesFor(aya, "koffi"), Is.EqualTo(new[] { "Koffi Bamba" }));
            Assert.That(CardOf(adult).IsFindable, Is.True);
            Assert.That(CardOf(young).IsFindable, Is.False);

            Do(koffi, ActionKind.SetFindable, "", 1);
            Do(adult, ActionKind.SetFindable, "", 0);
            Assert.That(NamesFor(aya, "koffi"), Is.EqualTo(new[] { "Koffi" }));
            Assert.That(Search(aya, CardOf(adult).Code).Found, Has.Count.EqualTo(1), "le code marche toujours");
        }

        [Test]
        public void Search_TreatsABlockAsNobody()
        {
            Phone aya = JoinListed("Aya"), koffi = JoinListed("Koffi");
            Do(koffi, ActionKind.Block, aya.Id);
            Assert.That(NamesFor(aya, "koffi"), Is.Empty);
            Assert.That(Search(aya, CardOf(koffi).Code), Is.EqualTo(Search(aya, "BABI-222222")).Using<(SearchState State, List<FoundPlayer> Found)>((a, b) => a.State == b.State && a.Found.Count == b.Found.Count));
            Assert.That(NamesFor(koffi, "aya"), Is.Empty, "dans l'autre sens aussi");
            Do(koffi, ActionKind.Unblock, aya.Id);
            Assert.That(NamesFor(aya, "koffi"), Has.Length.EqualTo(1));
        }

        [Test]
        public void Search_IsLimited_EvenAfterReconnecting()
        {
            Phone aya = Join("Aya"), koffi = JoinListed("Koffi");
            Assert.That(Search(aya, "ko").State, Is.EqualTo(SearchState.TooShort));
            Assert.That(Search(aya, "").State, Is.EqualTo(SearchState.TooShort));
            Assert.That(Search(aya, "  -- ' ").State, Is.EqualTo(SearchState.TooShort));
            for (int i = 0; i < 10; i++) Assert.That(Search(aya, "koffi").State, Is.EqualTo(SearchState.Done));
            Assert.That(Search(aya, "koffi").State, Is.EqualTo(SearchState.TooMany));
            server.Disconnect(aya.Player, aya);
            Wait(1);
            aya = Join("Aya", aya.Token);
            (SearchState state, List<FoundPlayer> found) = Search(aya, "koffi");
            Assert.That(state, Is.EqualTo(SearchState.TooMany));
            Assert.That(found, Is.Empty);
            now = now.AddSeconds(61);
            Assert.That(NamesFor(aya, "koffi"), Has.Length.EqualTo(1));
        }

        [Test]
        public void Search_ShowsTwentyAtMost_AndSaysThereAreMore()
        {
            Phone aya = Join("Aya");
            for (int i = 0; i < 20; i++) JoinListed("Kouassi");
            Assert.That(Search(aya, "kouassi").State, Is.EqualTo(SearchState.Done));
            JoinListed("Kouassi");
            (SearchState state, List<FoundPlayer> found) = Search(aya, "kouassi");
            Assert.That(state, Is.EqualTo(SearchState.More));
            Assert.That(found.Select(player => player.Code).Distinct().Count(), Is.EqualTo(Protocol.MaxFound), "le code les distingue");
        }

        [Test]
        public void FoundPlayer_CanBeAskedOnce_AndTwentyADayAtMost()
        {
            Phone aya = Join("Aya"), koffi = JoinListed("Koffi");
            Do(aya, ActionKind.AskFriend, Search(aya, "koffi").Found.Single().Id);
            Assert.That(koffi.Player.Account.FriendRequests, Does.Contain(aya.Id));
            Assert.That(Search(aya, "koffi").Found.Single().IsAsked, Is.True);
            for (int i = 0; i < 30; i++) Do(aya, ActionKind.AskFriend, koffi.Id);
            var others = Enumerable.Range(0, 20).Select(_ => Join("Yao")).ToList();
            foreach (Phone other in others) Do(aya, ActionKind.AskFriend, other.Id);
            Assert.That(others.Count(other => other.Player.Account.FriendRequests.Count == 1), Is.EqualTo(19), "redemander au même ne compte pas");
            now = now.AddDays(1);
            Do(aya, ActionKind.AskFriend, others[19].Id);
            Assert.That(others[19].Player.Account.FriendRequests, Has.Count.EqualTo(1));
        }

        [Test]
        public void Profile_TellsAStrangerLittle_AndAFriendMore()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            koffi.Player.Account.Look.Skin = 3;
            PlayerCard seen = See(aya, koffi.Id);
            Assert.That((seen.Name, seen.Code, seen.Look.Skin), Is.EqualTo(("Koffi", CardOf(koffi).Code, (byte)3)));
            Assert.That(seen.State, Is.EqualTo(FriendState.Hidden));
            Assert.That(seen.Place + seen.PersonaId + seen.JobId, Is.Empty, "un inconnu n'a ni lieu, ni caractère, ni métier");

            Befriend(aya, koffi);
            seen = See(aya, koffi.Id);
            Assert.That(seen.IsFriend, Is.True);
            Assert.That(seen.State, Is.EqualTo(FriendState.Online));
            Assert.That(seen.PersonaId, Is.EqualTo("gourmand"));
            Assert.That(seen.Place, Is.Empty, "il n'a pas dit être adulte");
            Share(koffi);
            Assert.That(See(aya, koffi.Id).Place, Is.EqualTo("Yopougon"));
            Do(koffi, ActionKind.GoHome);
            Assert.That(See(aya, koffi.Id).Place, Is.EqualTo("à la maison"), "sans l'adresse");

            server.Disconnect(koffi.Player, koffi);
            Wait(60);
            seen = See(aya, koffi.Id);
            Assert.That((seen.State, seen.Place, seen.PersonaId), Is.EqualTo((FriendState.Offline, "", "gourmand")));
            Assert.That(See(aya, "rien").Status, Is.EqualTo(ProfileState.Unknown));
        }

        [Test]
        public void Profile_NamesTheQuarter_NeverTheShop()
        {
            GoToHour(10);
            Phone aya = JoinShop("Aya"), koffi = Join("Koffi");
            Befriend(aya, koffi);
            Share(aya);
            string place = See(koffi, aya.Id).Place;
            Assert.That(place, Does.Contain("Yopougon"));
            Assert.That(place, Does.Not.Contain("Galaxie"));
        }

        [Test]
        public void Profile_IsClosedToBlockedPlayers_AndLimited()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Do(koffi, ActionKind.Block, aya.Id);
            Assert.That(See(aya, koffi.Id).Status, Is.EqualTo(ProfileState.Unknown), "comme un compte qui n'existe pas");
            Do(koffi, ActionKind.Unblock, aya.Id);
            for (int i = 0; i < 39; i++) See(aya, koffi.Id);
            Assert.That(See(aya, koffi.Id).Status, Is.EqualTo(ProfileState.TooMany));
        }

        [Test]
        public void State_FollowsTheChoice()
        {
            Phone aya = Join("Aya"), koffi = JoinListed("Koffi"), awa = Join("Awa");
            Befriend(aya, koffi);
            Assert.That(InList(aya, koffi.Id).State, Is.EqualTo(FriendState.Online));
            Assert.That(Search(awa, "koffi").Found.Single().State, Is.EqualTo(FriendState.Hidden));

            Choose(koffi, PrivacySetting.State, Audience.Everyone);
            Assert.That(Search(awa, "koffi").Found.Single().State, Is.EqualTo(FriendState.Online));

            Share(koffi);
            Choose(koffi, PrivacySetting.State, Audience.Nobody);
            Assert.That(InList(aya, koffi.Id).State, Is.EqualTo(FriendState.Offline), "l'ami le voit hors ligne");
            Assert.That(InList(aya, koffi.Id).HomeId, Is.Empty);
            Assert.That(See(aya, koffi.Id).Place, Is.Empty);
            Assert.That(See(awa, koffi.Id).State, Is.EqualTo(FriendState.Hidden));
        }

        [Test]
        public void State_BecomesAway_ThenBack()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Befriend(aya, koffi);
            Wait(290);
            Assert.That(InList(aya, koffi.Id).State, Is.EqualTo(FriendState.Online));
            server.Receive(koffi.Player, Read(new PacketWriter(ClientMessage.Ping).Add(0L)));
            Wait(20);
            Assert.That(InList(aya, koffi.Id).State, Is.EqualTo(FriendState.Away), "un ping n'est pas un geste");
            Do(koffi, ActionKind.CancelOrders);
            Wait(1);
            Assert.That(InList(aya, koffi.Id).State, Is.EqualTo(FriendState.Online));
        }

        [Test]
        public void Place_HiddenFromFriends_CannotBeJoined()
        {
            Phone aya = JoinStreet("Aya"), koffi = Join("Koffi");
            Do(koffi, ActionKind.MoveHome, "abobo", (int)Core.HousingType.Studio);
            Do(koffi, ActionKind.GoOut);
            Befriend(aya, koffi);
            Assert.That(InList(koffi, aya.Id).SharesPlace, Is.False, "au départ, si l'on n'a pas dit être adulte");
            Do(koffi, ActionKind.JoinFriend, aya.Id);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("abobo"));

            Do(aya, ActionKind.TellBirth, "", 19900101);
            Assert.That(InList(koffi, aya.Id).SharesPlace, Is.True);
            Choose(aya, PrivacySetting.State, Audience.Nobody);
            Do(koffi, ActionKind.JoinFriend, aya.Id);
            Assert.That(koffi.Player.District.Commune.Id, Is.EqualTo("abobo"), "elle se dit hors ligne");
            Choose(aya, PrivacySetting.State, Audience.Known);
            Do(koffi, ActionKind.JoinFriend, aya.Id);
            Assert.That(koffi.Player.Instance, Is.SameAs(aya.Player.Instance));
        }

        [Test]
        public void Place_IsNeverOpenToEveryone()
        {
            Phone aya = Join("Aya");
            Choose(aya, PrivacySetting.Place, Audience.Everyone);
            foreach (int value in new[] { -1, 3, 7, 12, 400, int.MaxValue }) Do(aya, ActionKind.SetPrivacy, "", value);
            Account account = aya.Player.Account;
            Assert.That((account.PlaceFor, account.StateFor, account.RequestsFrom), Is.EqualTo(((Audience?)null, (Audience?)null, (Audience?)null)));
        }

        [Test]
        public void Requests_FollowTheChoice()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi"), awa = Join("Awa");
            HashSet<string> asked = koffi.Player.Account.FriendRequests;
            Choose(koffi, PrivacySetting.Requests, Audience.Nobody);
            Assert.That(See(aya, koffi.Id).TakesRequests, Is.False);
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Assert.That(asked, Is.Empty);

            Choose(koffi, PrivacySetting.Requests, Audience.Known);
            Do(awa, ActionKind.AskFriend, koffi.Id);
            Assert.That(asked, Is.Empty, "jamais croisée");
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Assert.That(asked, Is.EquivalentTo(new[] { aya.Id }), "croisée dans la rue");
        }

        /// <summary>Demandes reçues, envoyées, puis acceptées, telles que ce téléphone les montre.</summary>
        static List<PlayerNote>[] Requests(Phone phone)
        {
            PacketReader packet = phone.All(ServerMessage.Requests).Last();
            return Enumerable.Range(0, 3).Select(_ =>
            {
                var notes = new List<PlayerNote>();
                for (int count = packet.Int(); count > 0; count--)
                    notes.Add(new PlayerNote { Id = packet.Text(), Name = packet.Text(), Code = packet.Text(), Look = packet.Look(), Days = packet.Byte(), Flag = packet.Byte() == 1 });
                return notes;
            }).ToArray();
        }


        [Test]
        public void Request_ShowsOnBothSides_ThenGoesWhenAccepted()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Assert.That(Requests(aya)[1].Single().Id, Is.EqualTo(koffi.Id));
            Assert.That(Requests(koffi)[0].Single().Name, Is.EqualTo("Aya"));
            Do(koffi, ActionKind.AcceptFriend, aya.Id);
            Assert.That(aya.Player.Account.Friends, Does.Contain(koffi.Id));
            Assert.That(Requests(aya)[1], Is.Empty);
            Assert.That(Requests(koffi)[0], Is.Empty);
            Assert.That(Requests(aya)[2].Single().Flag, Is.True, "dite tout de suite : déjà vue");
            Do(aya, ActionKind.RemoveFriend, koffi.Id);
            Assert.That(Requests(aya)[2], Is.Empty);
        }

        [Test]
        public void Request_Cancelled_LeavesTheOtherSide_AndWaitsAWeek()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            HashSet<string> asked = koffi.Player.Account.FriendRequests;
            Do(aya, ActionKind.CancelRequest, koffi.Id);
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Do(aya, ActionKind.CancelRequest, koffi.Id);
            Do(aya, ActionKind.CancelRequest, koffi.Id);
            Assert.That(asked, Is.Empty);
            Assert.That(Requests(koffi)[0], Is.Empty);
            Assert.That(Requests(aya)[1], Is.Empty);
            Do(koffi, ActionKind.AcceptFriend, aya.Id);
            Assert.That(koffi.Player.Account.Friends, Is.Empty, "trop tard");

            Do(aya, ActionKind.AskFriend, koffi.Id);
            Assert.That(asked, Is.Empty, "envoyer et annuler en boucle dérangerait");
            Assert.That(LastNotice(aya), Does.Contain("dans 7 jours"));
            Do(aya, ActionKind.Block, koffi.Id);
            Do(aya, ActionKind.Unblock, koffi.Id);
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Assert.That(asked, Is.Empty, "bloquer puis débloquer n'efface pas l'attente");
            now = now.AddDays(7);
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Assert.That(asked, Is.EquivalentTo(new[] { aya.Id }));
        }

        [Test]
        public void Refusal_IsSilent_AndHoldsForAWeek()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            HashSet<string> asked = koffi.Player.Account.FriendRequests;
            Do(aya, ActionKind.AskFriend, koffi.Id);
            now = now.AddDays(6);
            int notices = aya.All(ServerMessage.Notice).Count(), lists = aya.All(ServerMessage.Requests).Count();
            Do(koffi, ActionKind.RemoveFriend, aya.Id);
            Assert.That(asked, Is.Empty);
            Assert.That((aya.All(ServerMessage.Notice).Count(), aya.All(ServerMessage.Requests).Count()), Is.EqualTo((notices, lists)), "rien n'arrive chez celle qui a demandé");
            Assert.That(See(aya, koffi.Id).IsAsked, Is.True);

            now = now.AddDays(2);
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Assert.That(LastNotice(aya), Is.EqualTo("Demande envoyée à Koffi."));
            Assert.That(asked, Is.Empty, "refusée il y a deux jours");
            now = now.AddDays(7);
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Assert.That(asked, Is.EquivalentTo(new[] { aya.Id }));
        }

        [Test]
        public void Request_ToSomeoneWhoBlocks_LooksLikeAnyOther()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi"), awa = Join("Awa");
            Do(koffi, ActionKind.Block, aya.Id);
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Do(aya, ActionKind.AskFriend, awa.Id);
            Assert.That(koffi.Player.Account.FriendRequests, Is.Empty);
            Assert.That(Requests(aya)[1].Select(note => note.Id), Is.EquivalentTo(new[] { koffi.Id, awa.Id }));
            Do(koffi, ActionKind.AskFriend, aya.Id);
            Assert.That(aya.Player.Account.FriendRequests, Is.Empty);
            Assert.That(LastNotice(koffi), Does.StartWith("Débloque d'abord"));
        }

        [Test]
        public void News_WaitForAnAbsentPlayer_AndAreToldOnce()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi"), awa = Join("Awa");
            Do(aya, ActionKind.AskFriend, koffi.Id);
            server.Disconnect(aya.Player, aya);
            Wait(60);
            Do(koffi, ActionKind.AcceptFriend, aya.Id);
            Do(awa, ActionKind.AskFriend, aya.Id);
            server.SaveAll();
            server = NewServer();

            aya = Join("Aya", aya.Token);
            Assert.That(LastNotice(aya), Is.EqualTo("Pendant ton absence : Koffi a accepté ta demande d'ami. Awa veut devenir ton ami."));
            Assert.That(Requests(aya)[2].Single().Flag, Is.False);
            Do(aya, ActionKind.SeeRequests);
            server.Disconnect(aya.Player, aya);
            Wait(1);
            aya = Join("Aya", aya.Token);
            Assert.That(aya.All(ServerMessage.Notice).Select(notice => notice.Text()), Has.None.StartsWith("Pendant"));
            Assert.That(Requests(aya)[2].Single().Flag, Is.True);
            Assert.That(Requests(aya)[0].Single().Id, Is.EqualTo(awa.Id), "la demande attend toujours");
        }

        [Test]
        public void FullList_KeepsTheRequest()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Do(aya, ActionKind.AskFriend, koffi.Id);
            var fake = Enumerable.Range(0, 200).Select(i => "faux" + i).ToList();
            koffi.Player.Account.Friends.UnionWith(fake);
            Do(koffi, ActionKind.AcceptFriend, aya.Id);
            Assert.That(koffi.Player.Account.Friends, Does.Not.Contain(aya.Id));
            koffi.Player.Account.Friends.ExceptWith(fake);
            Do(koffi, ActionKind.AcceptFriend, aya.Id);
            Assert.That(koffi.Player.Account.Friends, Does.Contain(aya.Id));
        }

        [Test]
        public void OldRequests_AppearAsSent_AfterTheUpdate()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi");
            Do(aya, ActionKind.AskFriend, koffi.Id);
            aya.Player.Account.AskedTo.Clear();
            server.SaveAll();
            server = NewServer();
            Assert.That(Requests(Join("Aya", aya.Token))[1].Single().Id, Is.EqualTo(koffi.Id));
        }

        [Test]
        public void Privacy_SurvivesARestart()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Choose(aya, PrivacySetting.State, Audience.Nobody);
            Share(aya);
            server.SaveAll();
            Account saved = new FileStore(folder).Find(aya.Id);
            Assert.That((saved.ShowsPlaceTo, saved.ShowsStateTo, saved.TakesRequestsFrom), Is.EqualTo((Audience.Known, Audience.Nobody, Audience.Everyone)));
            Assert.That(saved.Met, Does.Contain(koffi.Id));
        }

        [Test]
        public void Directory_SurvivesARestart_AndGivesACodeToOldAccounts()
        {
            Phone aya = Join("Aya"), koffi = JoinListed("Koffi");
            string code = CardOf(koffi).Code;
            server.SaveAll();
            var store = new FileStore(folder);
            Account old = store.Find(aya.Id);
            old.Code = "";
            store.Save(old);

            server = NewServer();
            string given = new FileStore(folder).Find(aya.Id).Code;
            Assert.That(given, Has.Length.EqualTo(Protocol.CodeLength), "enregistré tout de suite");
            aya = Join("Aya", aya.Token);
            Assert.That(CardOf(aya).Code, Is.EqualTo(given));
            Assert.That(Search(aya, "koffi").Found.Single().Code, Is.EqualTo(code));
        }

        /// <summary>Ce que l'écran social reçoit, ami par ami.</summary>
        Dictionary<string, FriendDetail> Details(Phone phone)
        {
            Do(phone, ActionKind.SeeFriends);
            PacketReader packet = phone.All(ServerMessage.FriendDetails).Last();
            var details = new Dictionary<string, FriendDetail>();
            for (int count = packet.Int(); count > 0; count--)
            {
                string id = packet.Text();
                var detail = new FriendDetail { Look = packet.Look(), Place = packet.Text() };
                if (packet.Byte() == 1) detail.Last = packet.Message();
                details.Add(id, detail);
            }
            return details;
        }

        [Test]
        public void SocialScreen_ShowsOnlyFriends_AndOnlyThePlaceTheyShare()
        {
            Phone aya = Join("Aya"), koffi = JoinStreet("Koffi"), awa = Join("Awa"), yao = Join("Yao");
            Choose(koffi, PrivacySetting.Place, Audience.Nobody);
            Befriend(aya, koffi);
            Do(awa, ActionKind.AskFriend, aya.Id);
            Do(aya, ActionKind.AskFriend, yao.Id);
            Dictionary<string, FriendDetail> seen = Details(aya);
            Assert.That(seen.Keys, Is.EquivalentTo(new[] { koffi.Id }), "ni celui qui demande, ni celui à qui l'on a demandé");
            Assert.That(seen[koffi.Id].Place, Is.Empty);
            Share(koffi);
            Assert.That(Details(aya)[koffi.Id].Place, Does.Contain("Yopougon"));
            Choose(koffi, PrivacySetting.State, Audience.Nobody);
            Assert.That(Details(aya)[koffi.Id].Place, Is.Empty, "caché, il ne se trahit pas par son lieu");
            Do(koffi, ActionKind.Block, aya.Id);
            Assert.That(Details(aya), Is.Empty);
        }

        [Test]
        public void Phone_ShowsTheLastMessage_CutToOneLine()
        {
            Phone aya = Join("Aya"), koffi = Join("Koffi"), awa = Join("Awa");
            Befriend(aya, koffi);
            Befriend(aya, awa);
            string longText = new string('a', Protocol.MaxChatLength);
            Account me = aya.Player.Account;
            me.Talks[koffi.Id] = new System.Collections.Generic.List<PrivateMessage> { new PrivateMessage { Text = "Tu es où ?", IsMine = true, At = 1 }, new PrivateMessage { Text = longText, At = 2 } };
            Dictionary<string, FriendDetail> seen = Details(aya);
            Assert.That(seen[koffi.Id].Last.Text, Is.EqualTo(longText[..FriendDetail.PreviewLength]));
            Assert.That(seen[koffi.Id].Last.IsMine, Is.False);
            Assert.That(seen[awa.Id].Last, Is.Null, "jamais écrit à Awa");
            Assert.That(me.Talks[koffi.Id][1].Text, Is.EqualTo(longText), "la conversation reste entière");
        }

        [Test]
        public void Directory_AnswersFast_WithAHundredThousandPlayers()
        {
            string[] first = { "Aya", "Koffi", "Awa", "Yao", "Moussa", "Fatou", "Kouamé", "Adjoua" }, family = { "Koné", "Traoré", "Kouassi", "Bamba", "Yao", "Ouattara" };
            var directory = new PlayerDirectory();
            for (int i = 0; i < 100000; i++) directory.Put("id" + i, directory.NewCode(), $"{first[i % 8]} {family[i % 6]}{(char)('a' + i % 26)}{(char)('a' + i / 26 % 26)}", true);
            directory.Put("seul", directory.NewCode(), "Zadi Gnagne", true);
            Assert.That(directory.FindByName("zadi").Single(), Is.EqualTo("seul"));
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++)
            {
                directory.FindByName(first[i % 8]).Take(21).Count();
                directory.FindByName("aya zzz").Count();
            }
            TestContext.WriteLine($"{watch.Elapsed.TotalMilliseconds / 200:0.000} ms par recherche");
            Assert.That(watch.ElapsedMilliseconds, Is.LessThan(2000));
        }
    }
}
