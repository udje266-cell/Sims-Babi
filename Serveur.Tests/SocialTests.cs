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
                found.Add(new FoundPlayer { Id = packet.Text(), Name = packet.Text(), Code = packet.Text(), IsAsked = packet.Byte() == 1 });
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
            Wait(3600);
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
