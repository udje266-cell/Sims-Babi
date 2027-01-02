using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using Terms = SimsBabi.Core.Online.Deal;

namespace SimsBabi.Server.Tests
{
    /// <summary>Deux villes selon l'âge : qui va où, ce qui l'y suit, et ce qui s'y dit.</summary>
    public partial class ServerTests
    {
        GameServer youth;

        /// <summary>Les réglages du vrai programme : la ville principale est libre, celle des jeunes est stricte.</summary>
        void OpenTowns(IStore mainStore = null, IStore youthStore = null)
        {
            GameServer Open(Town town, IStore store) => new GameServer(store, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now,
                new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false, Town = town, AsksAgeFirst = true, IsStrict = town == Town.Youth };
            server = Open(Town.Main, mainStore ?? new FileStore(folder));
            youth = Open(Town.Youth, youthStore ?? new FileStore(folder + "/jeunes"));
            GameServer.Connect(server, work => work(), youth, work => work());
        }

        void TickBoth(double seconds = 1)
        {
            Wait(seconds);
            youth.Tick();
        }

        static Town? SentTo(Phone phone) => phone.All(ServerMessage.MoveTown) is { Count: > 0 } sent ? (Town)sent.Last().Byte() : (Town?)null;

        static (Town Town, bool Writes, bool Speaks) TownSeen(Phone phone)
        {
            PacketReader packet = phone.All(ServerMessage.Town).Last();
            return ((Town)packet.Byte(), packet.Byte() == 1, packet.Byte() == 1);
        }

        /// <summary>Répond, puis suit le téléphone là où on l'envoie.</summary>
        Phone Answer(Phone phone, int birth, bool isAdult)
        {
            Do(phone, ActionKind.TellBirth, "", birth);
            TickBoth();
            Assert.That(SentTo(phone), Is.EqualTo(isAdult ? (Town?)null : Town.Youth));
            if (isAdult) return phone;
            Assert.That(phone.Closed);
            return Join("", phone.Token, youth);
        }

        Phone JoinAdult(string name)
        {
            Phone phone = Join(name);
            Do(phone, ActionKind.TellBirth, "", BornYearsAgo(30));
            Do(phone, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Do(phone, ActionKind.GoOut);
            return phone;
        }

        Phone JoinYoung(string name)
        {
            Phone phone = Join(name, on: youth);
            Do(phone, ActionKind.TellBirth, "", BornYearsAgo(14), on: youth);
            Do(phone, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio, on: youth);
            Do(phone, ActionKind.GoOut, on: youth);
            return phone;
        }

        static long Wealth(World world) => (long)world.Money + world.Wave.Balance;

        // ---------------------------------------------------------------- Qui va où

        [Test]
        public void Birth_ChoosesTheTown_OnTheVeryDay()
        {
            OpenTowns();
            Phone adult = Answer(Join("Aya"), BornYearsAgo(18), true);
            Assert.That(adult.Closed, Is.False, "18 ans aujourd'hui");
            Phone young = Answer(Join("Koffi"), BornYearsAgo(18, -1), false);
            Assert.That(young.Player, Is.Not.Null, "18 ans demain");
            Phone silent = Answer(Join("Awa"), 0, false);
            Assert.That(TownSeen(silent), Is.EqualTo((Town.Youth, false, false)), "refuser de répondre mène aussi chez les jeunes");
            Assert.That(TownSeen(adult), Is.EqualTo((Town.Main, true, true)));
        }

        [Test]
        public void Birth_IsAskedFirst_AndNeverChangedByThePlayer()
        {
            OpenTowns();
            Phone koffi = JoinAdult("Koffi"), aya = Join("Aya");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Assert.That(aya.World.HasHome, "chez soi, tout marche");
            Do(aya, ActionKind.GoOut);
            Do(aya, ActionKind.AskFriend, koffi.Id);
            Do(aya, ActionKind.SearchPlayers, "Koffi");
            Assert.That(aya.Player.Instance, Is.Null);
            Assert.That(koffi.Player.Account.FriendRequests, Is.Empty);
            Assert.That(aya.All(ServerMessage.Found), Is.Empty);
            Assert.That(Notices(aya, "Réponds d'abord à la question sur ta date de naissance."), Is.EqualTo(3));
            Assert.That(aya.All(ServerMessage.Notice).Select(packet => packet.Text()).ToList(), Has.None.Contains("18").And.None.Contains("mineur"));

            Do(aya, ActionKind.TellBirth, "", 20250231);
            Assert.That(AsksBirth(aya), "une date impossible n'est pas une réponse");
            Phone young = Answer(aya, BornYearsAgo(12), false);
            foreach (int again in new[] { BornYearsAgo(30), 0, BornYearsAgo(18) }) Do(young, ActionKind.TellBirth, "", again, on: youth);
            for (int i = 0; i < 3; i++) TickBoth(6);
            Assert.That((SentTo(young), young.Player.Account.IsAdult), Is.EqualTo(((Town?)null, false)), "la première réponse reste");

            Do(koffi, ActionKind.TellBirth, "", BornYearsAgo(12));
            TickBoth();
            Assert.That((SentTo(koffi), koffi.Player.Account.IsAdult), Is.EqualTo(((Town?)null, true)), "ni dans l'autre sens");
            Assert.That(Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories).Select(File.ReadAllText).ToList(),
                Has.None.Contains(BornYearsAgo(12).ToString()), "la date n'est écrite nulle part");
        }

        [Test]
        public void WrongTown_SendsThePhoneBack()
        {
            OpenTowns();
            Phone aya = Join("Aya");
            string token = aya.Token, id = aya.Id;
            Phone young = Answer(aya, BornYearsAgo(15), false);
            Assert.That(young.Id, Is.EqualTo(id));
            Assert.That(young.Player.Account.TokenHash, Is.Not.Null);

            string trace = File.ReadAllText(Path.Combine(folder, "comptes", id + ".json"));
            Assert.That(trace, Does.Not.Contain("Aya").And.Not.Contain("Life"), "il ne reste qu'une trace");
            for (int i = 0; i < 2; i++)
            {
                Phone lost = Join("", token);
                Assert.That((lost.Player, lost.Closed, SentTo(lost)), Is.EqualTo(((Player)null, true, (Town?)Town.Youth)));
                Assert.That(lost.All(ServerMessage.Refused), Is.Empty);
                OpenTowns();
            }
            Assert.That(Join("", token, youth).Id, Is.EqualTo(id), "aussi après un redémarrage");
        }

        [Test]
        public void Towns_NeverMeet()
        {
            OpenTowns();
            Phone koffi = JoinAdult("Koffi"), awa = JoinAdult("Awa"), aya = Join("Aya");
            string id = aya.Id;
            // Un compte d'avant la règle : il a des amis, une conversation, et n'a jamais dit son âge.
            foreach ((Phone a, Phone b) in new[] { (aya, koffi), (koffi, aya), (aya, awa), (awa, aya) })
            {
                a.Player.Account.Friends.Add(b.Id);
                a.Player.Account.Talks[b.Id] = new List<PrivateMessage> { new PrivateMessage { Text = "Salut" } };
                a.Player.Account.Unread[b.Id] = 1;
            }
            server.Disconnect(awa.Player, awa);
            Wait(60);
            Assert.That(awa.Player.Account.World, Is.Null, "partie du jeu");

            Phone young = Answer(aya, BornYearsAgo(15), false);
            Account moved = young.Player.Account, other = koffi.Player.Account;
            Assert.That(moved.Friends.Count + moved.Talks.Count + moved.Unread.Count, Is.Zero);
            Assert.That(other.Friends.Count + other.Talks.Count + other.Unread.Count, Is.Zero);
            Assert.That(koffi.All(ServerMessage.Friends).Last().Int(), Is.Zero, "sa liste change tout de suite");
            Assert.That(Join("", awa.Token).Player.Account.Friends, Is.Empty);

            Do(koffi, ActionKind.SearchPlayers, "Aya");
            PacketReader found = koffi.All(ServerMessage.Found).Last();
            Assert.That((found.Byte(), found.Byte()), Is.EqualTo(((byte)SearchState.Done, (byte)0)));
            foreach (ActionKind kind in new[] { ActionKind.AskFriend, ActionKind.Visit, ActionKind.JoinFriend, ActionKind.Call, ActionKind.SeePlayer, ActionKind.Block, ActionKind.InviteToCircle })
            {
                Do(koffi, kind, id);
                Do(young, kind, koffi.Id, on: youth);
            }
            Do(koffi, ActionKind.SendText, id + " coucou");
            Assert.That(young.All(ServerMessage.Text), Is.Empty);
            Assert.That(moved.FriendRequests.Count + other.AskedTo.Count, Is.Zero);
        }

        // ---------------------------------------------------------------- Le passage

        [Test]
        public void Moving_SettlesEverythingWithOthers()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Phone awa = JoinStreet("Awa");
            Befriend(aya, awa);
            Sign(koffi, aya, DealKind.Loan, 50000, 2);
            Offer(aya, koffi, DealKind.Work, 5000, 3);
            Ask(koffi, aya, 5000);
            Do(aya, ActionKind.PlanMeetup, $"yopougon|{StreetMap.Of("yopougon").Places[0].Name}|{koffi.Id}", 60);
            Do(koffi, ActionKind.InviteFlatmate, aya.Id);
            int lender = koffi.World.Wave.Balance;
            string id = aya.Id, token = aya.Token;
            server.SaveAll();

            OpenTowns();
            koffi = Join("", koffi.Token);
            aya = Join("", token);
            Assert.That(aya.Player, Is.Not.Null);
            // L'emprunteur a de quoi tout rendre.
            Phone young = Answer(aya, BornYearsAgo(15), false);
            Account left = koffi.Player.Account, moved = young.Player.Account;
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(lender + 50000));
            Assert.That(PapersOf(koffi).Bills.Count + PapersOf(koffi).Deals.Count, Is.Zero);
            Assert.That(moved.Bills.Count + moved.Deals.Count + moved.Owed.Count + moved.Meetups.Count, Is.Zero);
            Assert.That((moved.FlatInvite, moved.CircleId, left.Friends.Contains(id)), Is.EqualTo(("", "", false)));
            for (int i = 0; i < 3; i++) TickBoth(GameDay / 2);
        }

        [Test]
        public void Moving_EndsARunningTontine_AndGivesBackTheShares()
        {
            Phone[] members = { Equip(JoinStreet("Aya"), deposit: 200000), Equip(JoinStreet("Koffi"), deposit: 200000), Equip(JoinStreet("Mariam"), deposit: 200000) };
            Befriend(members[0], members[1]);
            Befriend(members[0], members[2]);
            Do(members[0], ActionKind.CreateCircle, "", 25000);
            foreach (Phone guest in members.Skip(1))
            {
                Do(members[0], ActionKind.InviteToCircle, guest.Id);
                Do(guest, ActionKind.AnswerCircle, "", 1);
            }
            Do(members[0], ActionKind.LaunchCircle);
            Circle circle = members[0].Player.Account.Circle;
            Assert.That(circle.IsRunning);
            // Le tour tombe tout de suite : un mois entier viderait les comptes de ceux qui ne travaillent pas.
            circle.NextRoundAt = SharedTime.At(now) + 60;
            for (int minute = 0; minute < 10 && circle.RoundsDone == 0; minute++) Wait(60);
            Assert.That(circle.RoundsDone, Is.EqualTo(1));
            Assert.That(circle.Debts, Is.Empty);
            string winner = circle.Members[0].Id;
            server.SaveAll();

            OpenTowns();
            Phone[] back = members.Select(member => Join("", member.Token)).ToArray();
            foreach (Phone phone in back) phone.World.Wave.ReceivePot(100000, "Test");
            var before = back.ToDictionary(phone => phone.Id, phone => phone.World.Wave.Balance);
            Phone leaver = back[1];
            Phone young = Answer(leaver, BornYearsAgo(15), false);
            foreach (Phone phone in back)
            {
                World world = phone == leaver ? young.World : phone.World;
                Account account = phone == leaver ? young.Player.Account : phone.Player.Account;
                Assert.That(world.Wave.Balance - before[phone.Id], Is.EqualTo(phone.Id == winner ? -50000 : 25000));
                Assert.That((account.CircleId, account.Circle, account.Squared.Count), Is.EqualTo(("", (Circle)null, 0)));
            }
        }

        [Test]
        public void VerifiedAdult_LeavesTheYoungTown_WithHisGoodsRepaidOnce()
        {
            OpenTowns();
            Phone aya = Equip(JoinYoung("Aya"));
            aya.World.EarnSale(60000000, "Test");
            string id = aya.Id;
            Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.TwoRooms, 1), on: youth);
            Assert.That(aya.World.IsOwner, LastNotice(aya));
            Do(aya, ActionKind.BuyLand, "abobo", (int)HousingType.Villa, on: youth);
            Assert.That(aya.World.HasSite, LastNotice(aya));
            int paid = aya.World.HomePrice + Works.Spent(aya.World.SiteCommune, aya.World.SiteHousing, aya.World.SiteStage), furniture = aya.World.Furniture.Count;
            long before = Wealth(aya.World);

            Assert.That(youth.SetAge(id, AgeState.Adult, "essai"));
            Assert.That(SentTo(aya), Is.EqualTo(Town.Main));
            Assert.That(youth.SetAge(id, AgeState.Adult, "essai"), Is.False, "déjà parti");
            for (int i = 0; i < 3; i++) TickBoth(6);
            Phone adult = Join("", aya.Token);
            Assert.That(Wealth(adult.World), Is.EqualTo(before + paid));
            Assert.That((adult.World.IsOwner, adult.World.HasSite, adult.World.HasHome), Is.EqualTo((false, false, true)), "il loue le même logement");
            Assert.That(adult.World.Furniture, Has.Count.EqualTo(furniture));
            Assert.That((adult.Player.Account.Age, adult.Player.Account.AgeSource), Is.EqualTo((AgeState.Adult, "essai")));
            Assert.That(adult.World.Love.IsOpen);

            // Et retour, puis encore : toujours un seul compte, jamais d'argent en plus.
            before = Wealth(adult.World);
            Assert.That(server.SetAge(id, AgeState.Minor, "essai"));
            Phone young = Join("", aya.Token, youth);
            Assert.That(Wealth(young.World), Is.EqualTo(before));
            Assert.That(young.World.Love.IsOpen, Is.False);
            Assert.That(server.Owns(id), Is.False);
            Assert.That(youth.Owns(id));
        }

        [Test]
        public void Mansion_IsRepaidWithItsFurniture()
        {
            var world = new World(Abidjan.City, "Aya", 1, SharedTime.At(now), "gourmand", new StartPoint { Money = 700000, Education = Education.Master });
            Mansion mansion = Mansions.All.First(one => one.CommuneId == "bingerville");
            world.Phone.BuyHandset(Handset.All[1]);
            world.Phone.BuySim(Operator.All[0]);
            world.EarnSale(2 * mansion.Price, "Test");
            long before = Wealth(world);
            world.BuyHome(Abidjan.City.Find("bingerville"), mansion.Type, false);
            Assert.That(world.IsOwner);
            world.LeaveTown();
            Assert.That(Wealth(world), Is.EqualTo(before));
            Assert.That((world.IsOwner, world.HasHome), Is.EqualTo((false, false)));
            world.LeaveTown();
            Assert.That(Wealth(world), Is.EqualTo(before), "une seule fois");
        }

        /// <summary>Coupe après chaque écriture des deux villes, redémarre tout : un seul compte vivant, et l'argent d'un passage sans panne.</summary>
        [Test]
        public void Crash_DuringTheMove_NeitherLosesNorDoubles()
        {
            string home = folder;
            (long Aya, long Koffi)? expected = null;
            int crashes = 0;
            for (int writes = -1, last = int.MaxValue; writes < last; writes++)
            {
                folder = Path.Combine(home, "panne" + writes);
                now = SharedTime.Epoch.AddDays(100);
                server = NewServer();
                (Phone aya, Phone koffi) = SideBySide();
                Sign(koffi, aya, DealKind.Loan, 50000, 2);
                aya.World.EarnSale(60000000, "Test");
                Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.TwoRooms, 1));
                Assert.That(aya.World.IsOwner, LastNotice(aya));
                // Les poches pleines : le logement est remboursé sur La Vague.
                aya.World.Earn(World.CashLimit);
                server.SaveAll();
                string id = aya.Id;

                var budget = new Budget();
                OpenTowns(new SharedDisk(folder, budget), new SharedDisk(folder + "/jeunes", budget));
                koffi = Join("", koffi.Token);
                aya = Join("", aya.Token);
                // Sur La Vague seulement : les souhaits, tirés au sort, rapportent un peu de liquide.
                long ayaBefore = aya.World.Wave.Balance, koffiBefore = koffi.World.Wave.Balance;
                Do(aya, ActionKind.TellBirth, "", BornYearsAgo(15));
                server.SaveAll();
                budget.Used = 0;
                budget.Left = writes < 0 ? int.MaxValue : writes;
                now = now.AddSeconds(1);
                try { server.Tick(); }
                catch (IOException) { }
                if (writes < 0) last = budget.Used;
                else crashes++;

                // Le programme redémarre ; seul le disque a de la mémoire.
                OpenTowns();
                Phone found = Join("", aya.Token);
                Assert.That(SentTo(found), Is.EqualTo(Town.Youth), $"panne après {writes} écritures");
                found = Join("", aya.Token, youth);
                koffi = Join("", koffi.Token);
                Assert.That((server.Owns(id), youth.Owns(id)), Is.EqualTo((false, true)));
                (long, long) change = (found.World.Wave.Balance - ayaBefore, koffi.World.Wave.Balance - koffiBefore);
                expected ??= change;
                Assert.That(change, Is.EqualTo(expected.Value), $"panne après {writes} écritures");
                Assert.That(koffi.Player.Account.Friends, Is.Empty);
                Assert.That(koffi.Player.Account.Owed.Count + found.Player.Account.Owed.Count, Is.Zero);
            }
            folder = home;
            Assert.That(expected.Value.Koffi, Is.EqualTo(50000));
            Assert.That(expected.Value.Aya, Is.GreaterThan(0), "son logement est remboursé");
            Assert.That(crashes, Is.GreaterThan(5));
        }

        /// <summary>Les écritures permises, pour les deux villes ensemble : la panne coupe tout le programme.</summary>
        sealed class Budget
        {
            public int Left = int.MaxValue, Used;
        }

        sealed class SharedDisk : IStore
        {
            readonly FileStore store;
            readonly Budget budget;

            public SharedDisk(string folder, Budget budget)
            {
                store = new FileStore(folder);
                this.budget = budget;
            }

            public Account FindByToken(string tokenHash) => store.FindByToken(tokenHash);
            public Account Find(string id) => store.Find(id);
            public Account FindByGoogle(string googleId) => store.FindByGoogle(googleId);
            public void Load(Action<Account> visit) => store.Load(visit);
            public void Rest() => store.Rest();
            public void Add(Report report) => store.Add(report);

            public void Save(Account account)
            {
                if (budget.Left-- <= 0) throw new IOException("Panne");
                budget.Used++;
                store.Save(account);
            }

            public string LoadProperties() => store.LoadProperties();

            public void SaveProperties(string json)
            {
                if (budget.Left-- <= 0) throw new IOException("Panne");
                budget.Used++;
                store.SaveProperties(json);
            }
        }

        /// <summary>Un disque qui se remet sans redémarrage : le passage recommence tout seul, et le téléphone attend.</summary>
        [Test]
        public void Move_IsRetried_WhenTheOtherDiskComesBack()
        {
            var budget = new Budget();
            OpenTowns(null, new SharedDisk(folder + "/jeunes", budget));
            Phone aya = Join("Aya");
            budget.Left = 0;
            Do(aya, ActionKind.TellBirth, "", BornYearsAgo(15));
            TickBoth();
            Assert.That((SentTo(aya), aya.Closed), Is.EqualTo(((Town?)null, false)));
            Phone again = Join("", aya.Token);
            Assert.That((again.Player, again.Closed, SentTo(again)), Is.EqualTo(((Player)null, false, (Town?)null)));
            budget.Left = int.MaxValue;
            TickBoth(6);
            Assert.That(SentTo(again), Is.EqualTo(Town.Youth));
            Assert.That(Join("", aya.Token, youth).Id, Is.EqualTo(aya.Id));
        }

        [Test]
        public void Google_FollowsTheAccount_FromTownToTown()
        {
            OpenTowns();
            Phone aya = Join("Aya");
            string id = aya.Id;
            Assert.That(server.LinkGoogle(id, "g1"), Is.Null);
            Answer(aya, BornYearsAgo(15), false);
            Assert.That((server.OwnerOfGoogle("g1"), youth.OwnerOfGoogle("g1")), Is.EqualTo(((string)null, id)), "lié dans une seule ville");
            Assert.That(server.Recover("g1"), Is.Null);
            Assert.That(server.LinkGoogle(id, "g2"), Is.Not.Null, "il n'est plus ici");
            string token = youth.Recover("g1");
            server.Follow(id, token);
            Assert.That(SentTo(Join("", token)), Is.EqualTo(Town.Youth));
            Assert.That(Join("", token, youth).Id, Is.EqualTo(id));
            Assert.That(Join("", aya.Token).All(ServerMessage.Refused), Is.Not.Empty, "l'ancien secret ne vaut plus rien");
        }

        // ---------------------------------------------------------------- Ce qui s'écrit et se dit

        /// <summary>Chaque chemin par lequel un texte tapé part vers quelqu'un, dans les deux réglages.</summary>
        [TestCase(false), TestCase(true)]
        public void TypedText_ReachesOthers_OnlyWhereItIsFree(bool isStrict)
        {
            (Phone aya, Phone koffi) = SideBySide();
            server.IsStrict = isStrict;
            const string free = "mon adresse est ici";
            int most = isStrict ? 0 : 1;
            void Check(ServerMessage type, Action<string> say, string set)
            {
                int before = koffi.All(type).Count;
                say(free);
                Assert.That(koffi.All(type), Has.Count.EqualTo(before + most), $"{type}, texte libre");
                Wait(11);
                Gather(aya, koffi);
                before = koffi.All(type).Count;
                say(set);
                Assert.That(koffi.All(type), Has.Count.EqualTo(before + 1), $"{type}, texte tout fait");
                Wait(11);
                Gather(aya, koffi);
            }
            string phrase = Phrase.All[0].Text;
            Check(ServerMessage.Chat, text => Do(aya, ActionKind.Say, text), phrase);
            Check(ServerMessage.Act, text => Do(aya, ActionKind.DoAct, text), SetTexts.Acts[0]);
            Check(ServerMessage.Text, text => Do(aya, ActionKind.SendText, $"{koffi.Id} {text}"), phrase);

            Ask(aya, koffi, 1000, free);
            Ask(aya, koffi, 2000, SetTexts.Reasons[0]);
            Assert.That(PapersOf(koffi).Bills, Has.Count.EqualTo(most + 1));
            Offer(aya, koffi, DealKind.Work, 5000, 1, task: free);
            Assert.That(PapersOf(koffi).Deals, Has.Count.EqualTo(most));
            if (isStrict) Offer(aya, koffi, DealKind.Work, 5000, 1, task: SetTexts.Tasks[0]);
            Assert.That(PapersOf(koffi).Deals, Has.Count.EqualTo(1));

            Do(aya, ActionKind.Call, koffi.Id);
            Do(koffi, ActionKind.AnswerCall);
            Assert.That(aya.Player.Call?.AnsweredAt, Is.GreaterThan(0), LastNotice(aya));
            Check(ServerMessage.CallText, text => Do(aya, ActionKind.SayInCall, text), phrase);

            Do(aya, ActionKind.SetStory, free);
            Assert.That(aya.Player.Account.Story, Is.EqualTo(isStrict ? "" : free));
            aya.Player.Account.Story = free;
            Assert.That(StoryOf(koffi, aya.Id), Is.EqualTo(isStrict ? "" : free), "une histoire d'avant ne se montre plus");
            Do(aya, ActionKind.SetStory, "");
            Assert.That(aya.Player.Account.Story, Is.Empty, "effacer reste possible");
            if (isStrict) Assert.That(Notices(aya, "Choisis un texte de la liste."), Is.EqualTo(6));
        }

        [Test]
        public void TypedText_AtHome_IsStrictToo()
        {
            (Phone aya, Phone koffi) = SideBySide();
            Do(aya, ActionKind.GoHome);
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.Not.Null, LastNotice(koffi));
            server.IsStrict = true;
            Do(aya, ActionKind.Say, "où habites-tu ?");
            Do(aya, ActionKind.DoAct, "écrit son numéro");
            Assert.That(koffi.All(ServerMessage.HomeChat).Count + koffi.All(ServerMessage.Act).Count, Is.Zero);
            Do(aya, ActionKind.Say, Phrase.All[0].Text);
            Assert.That(koffi.All(ServerMessage.HomeChat), Has.Count.EqualTo(1));
        }

        [Test]
        public void Voice_IsFreeInTheMainTown_AndClosedToTheYoung()
        {
            OpenTowns();
            server.Voice = youth.Voice = new VoiceKeys { Server = "https://essai", Domain = VoiceDomain, Issuer = VoiceIssuer, Key = "secret" };
            Phone aya = JoinAdult("Aya"), koffi = JoinAdult("Koffi"), silent = Join("Awa");
            TickBoth();
            Assert.That(RoomOf(aya).Room, Is.Not.Empty);
            Assert.That(RoomOf(silent).Room, Is.Empty, "pas avant d'avoir répondu");

            Phone ines = JoinYoung("Inès"), yao = JoinYoung("Yao");
            TickBoth();
            Assert.That((RoomOf(ines).Room, RoomOf(yao).Room), Is.EqualTo(("", "")));
            foreach (string text in new[] { $"login {AddressOf(ines)} ", $"join {AddressOf(ines)} sip:confctl-d-{VoiceIssuer}.{RoomOf(aya).Room}!p-15-1-1.000-2@{VoiceDomain}" })
            {
                Do(ines, ActionKind.AskVoice, text, 7, on: youth);
                PacketReader pass = ines.All(ServerMessage.VoicePass).Last();
                Assert.That((pass.Int(), pass.Text()), Is.EqualTo((7, "")), "aucun laissez-passer");
            }

            // Vérifiés, ils se parlent chez l'un ou l'autre entre amis, jamais dans la rue.
            foreach (Phone one in new[] { ines, yao }) Assert.That(youth.SetAge(one.Id, AgeState.Minor, "essai"));
            Assert.That(TownSeen(ines), Is.EqualTo((Town.Youth, true, true)));
            TickBoth();
            Assert.That(RoomOf(ines).Room, Is.Empty);
            Do(ines, ActionKind.AskFriend, yao.Id, on: youth);
            Do(yao, ActionKind.AcceptFriend, ines.Id, on: youth);
            Do(ines, ActionKind.GoHome, on: youth);
            Do(yao, ActionKind.Visit, ines.Id, on: youth);
            TickBoth();
            Assert.That(RoomOf(yao).Room, Does.StartWith("jeunes-maison-"), "jamais le nom d'un salon de l'autre ville");
            // La vérification retirée vaut tout de suite, sans attendre le prochain tour.
            Assert.That(youth.SetAge(yao.Id, AgeState.Unverified, ""));
            Assert.That(RoomOf(yao).Room, Is.Empty);
            Assert.That(TownSeen(yao), Is.EqualTo((Town.Youth, false, false)));
        }

        [Test]
        public void Trial_LetsEveryoneWriteAndSpeak()
        {
            OpenTowns();
            youth.IsTrial = true;
            Phone ines = JoinYoung("Inès");
            Assert.That(TownSeen(ines), Is.EqualTo((Town.Youth, true, true)));
        }

        // ---------------------------------------------------------------- La ville des jeunes

        /// <summary>Le vrai programme et le vrai client, sur un port libre : NetworkTests garde les siens.</summary>
        [Test]
        public void RealProgram_RunsBothTowns()
        {
            var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            probe.Start();
            string address = "127.0.0.1:" + ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            using var program = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("dotnet",
                $"\"{Path.Combine(AppContext.BaseDirectory, "Serveur.dll")}\" --urls http://{address} --donnees \"{folder}/reseau\"") { RedirectStandardOutput = true });
            try
            {
                using var adult = new OnlineClient($"ws://{address}{Towns.MainPath}", "", "Aya", new PlayerLook());
                using var aya = new OnlineClient($"ws://{address}{Towns.MainPath}", "", "Koffi", new PlayerLook());
                void Until(Func<bool> condition, string what, params OnlineClient[] clients)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    while (!condition())
                    {
                        Assert.That(watch.Elapsed.TotalSeconds, Is.LessThan(20), what);
                        foreach (OnlineClient client in clients) client.Poll();
                        System.Threading.Thread.Sleep(10);
                    }
                }
                Until(() => adult.World != null && aya.World != null, "connexion", adult, aya);
                string token = aya.Token, id = aya.PlayerId;
                adult.Do(ActionKind.TellBirth, "", 19950317);
                adult.Do(ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
                adult.Do(ActionKind.GoOut);
                aya.Do(ActionKind.TellBirth);
                Until(() => aya.MovedTo == Town.Youth && adult.IsInStreet, "changer de ville", adult, aya);
                Assert.That((adult.MovedTo, adult.Town), Is.EqualTo(((Town?)null, Town.Main)));

                using var young = new OnlineClient(Towns.AddressOf(new Uri($"ws://{address}{Towns.MainPath}"), Town.Youth).ToString(), token, "", new PlayerLook());
                Until(() => young.World != null && young.Town == Town.Youth, "ville des jeunes", young);
                Assert.That(young.PlayerId, Is.EqualTo(id));
                Assert.That(young.World.Law.IsOpen, Is.False);
            }
            finally
            {
                program.Kill();
                program.WaitForExit();
            }
            Assert.That(Directory.Exists(Path.Combine(folder, "reseau-jeunes", "comptes")));
        }

        [Test]
        public void YoungTown_HasNoCrime()
        {
            (Phone aya, _) = SideBySide();
            World world = aya.World;
            Job illegal = Job.All.First(job => job.IsIllegal);
            Assert.That(world.TakeJob(illegal), world.WhyCannotTake(illegal));
            world.Law.AddClues(500f);
            world.Law.Arrest("Test.");
            Assert.That(world.Law.IsJailed);
            world.Earn(500000);
            Assert.That(world.Wave.BuyFront());
            world.TakeBack(50000, 50000);
            server.SaveAll();
            string token = aya.Token;

            OpenTowns();
            aya = Join("", token);
            long before = Wealth(aya.World);
            Phone young = Answer(aya, BornYearsAgo(15), false);
            world = young.World;
            Assert.That((world.Job, world.DirtyMoney, world.Wave.HasFront), Is.EqualTo(((Job)null, 0, false)));
            // Le remboursement peut réaliser le souhait « Avoir 500 000 F de côté », tiré au hasard, qui rapporte 10 000 F.
            Assert.That(Wealth(world), Is.EqualTo(before + Wave.FrontPrice).Or.EqualTo(before + Wave.FrontPrice + 10000), "rien n'est perdu");
            void IsClean() => Assert.That((world.Law.Wanted, world.Law.Clues, world.Law.IsJailed, world.Law.RecordDaysLeft), Is.EqualTo((0, 0f, false, 0)));
            IsClean();
            Do(young, ActionKind.TakeJob, illegal.Id, on: youth);
            Assert.That(world.Job, Is.Null);
            Assert.That(LastNotice(young), Does.Contain("n'existe pas ici"));
            int cash = world.Money;
            Do(young, ActionKind.BuyFront, on: youth);
            Do(young, ActionKind.UseMiddleman, "", 10000, on: youth);
            Assert.That((world.Money, world.Wave.HasFront), Is.EqualTo((cash, false)));
            world.TakeBack(1000, 1000);
            Assert.That(world.DirtyMoney, Is.Zero);
            world.Law.AddClues(500f);
            world.Law.Accused();
            world.Law.Arrest("Test.");
            Assert.That(world.Law.Search(), Is.Zero);
            IsClean();
        }

        [Test]
        public void YoungTown_NeverOpensLove()
        {
            OpenTowns();
            Phone ines = JoinYoung("Inès");
            ines.Player.Account.IsAdult = true;
            foreach (ActionKind kind in LoveActions) Do(ines, kind, Fatou.Id, on: youth);
            Assert.That(ines.World.Love.IsOpen, Is.False);
            Assert.That(ines.All(ServerMessage.Love), Is.Empty);
        }
    }
}
