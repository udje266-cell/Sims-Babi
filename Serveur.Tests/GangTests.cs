using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les groupes illégaux : droits, argent, coups, enquêtes, triche, pannes et ville des jeunes.</summary>
    public partial class ServerTests
    {
        const string GangName = "Les Lagunaires";
        const double RealDaySeconds = 86400;

        // ---------------------------------------------------------------- Aides

        GangState GangBook => (GangState)HiddenOf(server, "GangsNow");
        GangRecord GangWith(Phone phone) => GangBook.Gangs.Single(gang => gang.Members.Exists(member => member.Id == phone.Id));
        Dictionary<string, Heist> Heists => (Dictionary<string, Heist>)typeof(GameServer).GetField("heists", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(server);

        static Gang GangSeen(Phone phone) => Gang.Read(phone.All(ServerMessage.Gang).Last());
        static HeistView HeistSeen(Phone phone) => HeistView.Read(phone.All(ServerMessage.Heist).Last());

        static List<T> ListSeen<T>(Phone phone, ServerMessage kind, Func<PacketReader, T> read)
        {
            PacketReader packet = phone.All(kind).Last();
            return Enumerable.Range(0, packet.Byte()).Select(_ => read(packet)).ToList();
        }

        static List<GangInvite> GangInvitesSeen(Phone phone) => ListSeen(phone, ServerMessage.GangInvites, GangInvite.Read);
        static List<InquiryView> InquiriesSeen(Phone phone) => ListSeen(phone, ServerMessage.Inquiries, InquiryView.Read);

        /// <summary>Un tirage décidé d'avance.</summary>
        sealed class LoadedDice : Random
        {
            readonly bool isLucky;
            public LoadedDice(bool isLucky) => this.isLucky = isLucky;
            public override int Next(int most) => isLucky ? 0 : most - 1;
        }

        void Load(bool isLucky) => typeof(GameServer).GetField("dice", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(server, new LoadedDice(isLucky));

        Phone Chief(string name = "Aya", string gang = GangName)
        {
            Phone chief = JoinStreet(name);
            Do(chief, ActionKind.FoundGang, gang);
            Assert.That(GangSeen(chief).Name, Is.EqualTo(gang), LastNotice(chief));
            return chief;
        }

        void Recruit(Phone chief, Phone other)
        {
            Befriend(chief, other);
            Do(chief, ActionKind.InviteToGang, other.Id);
            Do(other, ActionKind.AnswerGang, GangWith(chief).Id, 1);
            Assert.That(GangWith(chief).Find(other.Id), Is.Not.Null, LastNotice(other));
        }

        /// <summary>Le chef, puis ses membres, devant une planque louée à Yopougon.</summary>
        Phone[] Crew(int count = 3, string gang = GangName)
        {
            string[] names = { "Aya", "Koffi", "Moussa", "Fatou" };
            var crew = new List<Phone> { Chief(names[0], gang) };
            foreach (string name in names.Skip(1).Take(count - 1))
            {
                Phone member = JoinStreet(name);
                Recruit(crew[0], member);
                crew.Add(member);
            }
            Do(crew[0], ActionKind.RentHideout);
            Assert.That(GangWith(crew[0]).RentUntil, Is.GreaterThan(0), LastNotice(crew[0]));
            ToHideout(crew.ToArray());
            return crew.ToArray();
        }

        void ToHideout(params Phone[] phones)
        {
            foreach (Phone phone in phones) StandAt(phone, GangWith(phones[0]).Door);
        }

        void Refuses(Phone phone, ActionKind kind, string text, int value, string told)
        {
            string Picture() => string.Join(";", GangBook.Gangs.Select(gang => $"{gang.Name} {gang.Till} {gang.Clues} {gang.Reports} {gang.RentUntil} {string.Join(",", gang.Members.Select(member => member.Name + member.Rank))}")) + GangBook.Invites.Count + Heists.Count;
            string before = Picture();
            (int, int) money = (phone.World.Money, phone.World.DirtyMoney);
            Do(phone, kind, text, value);
            Assert.That(Told(phone), Does.Contain(told), $"{kind} « {text} » {value}");
            Assert.That((phone.World.Money, phone.World.DirtyMoney), Is.EqualTo(money), $"{kind} « {text} » {value}");
            Assert.That(Picture(), Is.EqualTo(before), $"{kind} « {text} » {value}");
        }

        void TakeRoles(Phone[] crew, string job = "concert")
        {
            Do(crew[0], ActionKind.StartHeist, job);
            for (int i = 0; i < crew.Length; i++) Do(crew[i], ActionKind.TakeRole, "", i);
            Assert.That(HeistSeen(crew[0]).Step, Is.EqualTo(HeistStep.Working), LastNotice(crew[0]));
        }

        void PlayRoles(Phone[] crew, bool isRight = true)
        {
            GangJob job = HeistSeen(crew[0]).Job;
            for (int i = 0; i < crew.Length; i++)
            {
                StandAt(crew[i], HeistSeen(crew[i]).Place);
                Do(crew[i], ActionKind.PlayRole, "", isRight ? job.Roles[i].Right : (job.Roles[i].Right + 1) % 3);
                Assert.That(HeistSeen(crew[i]).WorkUntil, Is.GreaterThan(0), LastNotice(crew[i]));
            }
            Wait(Gang.WorkSeconds + 1);
            Assert.That(crew.Select(phone => HeistSeen(phone).Step), Is.All.EqualTo(HeistStep.Leaving));
        }

        /// <summary>Tout le coup, jusqu'au tirage.</summary>
        void PlayHeist(Phone[] crew, bool isLucky)
        {
            TakeRoles(crew);
            PlayRoles(crew);
            Load(isLucky);
            ToHideout(crew);
            Wait(1);
        }

        /// <summary>Des traces à Yopougon et des indices, posés dans le registre.</summary>
        GangRecord Suspect(Phone chief, int clues = Gang.WarrantClues, int traces = 3)
        {
            GangRecord gang = GangWith(chief);
            gang.Clues = clues;
            StreetMap street = StreetMap.Of("yopougon");
            for (int i = 0; i < traces; i++) gang.Traces.Add(new GangTrace { CommuneId = "yopougon", JobId = "concert", X = street.Places[i].Entrance.X, Y = street.Places[i].Entrance.Y, Until = new DateTimeOffset(now).ToUnixTimeMilliseconds() + 3600000 });
            return gang;
        }

        void TakeAllTraces(Phone officer, GangRecord gang)
        {
            foreach (GangTrace trace in gang.Traces.ToList())
            {
                StandAt(officer, new MapPoint(trace.X, trace.Y));
                Do(officer, ActionKind.TakeTraces, gang.CaseId);
            }
        }

        // ---------------------------------------------------------------- Le groupe

        [Test]
        public void Gang_IsFoundedOnce_WithAFilteredUniqueName()
        {
            Phone aya = Chief(), koffi = JoinStreet("Koffi");
            Refuses(aya, ActionKind.FoundGang, "Autre Nom", 0, "déjà un groupe");
            foreach (string taken in new[] { GangName, "LES-LAGUNAIRES", "lès lagunaires !" }) Refuses(koffi, ActionKind.FoundGang, taken, 0, "déjà pris");
            foreach (string bad in new[] { "", "ab", new string('a', 21) }) Refuses(koffi, ActionKind.FoundGang, bad, 0, "signes");
            foreach (string bad in new[] { "Les\nGars", "Les  Gars", "123", "Гарба" }) Refuses(koffi, ActionKind.FoundGang, bad, 0, "ne prend que");
            Refuses(koffi, ActionKind.FoundGang, "Connard", 0, "pas permis");
            foreach (ActionKind kind in new[] { ActionKind.InviteToGang, ActionKind.KickFromGang, ActionKind.LeaveGang, ActionKind.RentHideout, ActionKind.MoveGangCash, ActionKind.StartHeist, ActionKind.TakeRole, ActionKind.PlayRole, ActionKind.QuitHeist, ActionKind.TalkToPolice })
                Refuses(koffi, kind, aya.Id, 1, "pas de groupe");
            Assert.That(koffi.All(ServerMessage.Gang).Select(Gang.Read).All(gang => gang.Id == ""), "personne d'autre ne connaît la liste");
        }

        [Test]
        public void Gang_Invitation_RespectsBlocksDistanceAndSecrets()
        {
            Phone aya = Chief(), koffi = JoinStreet("Koffi"), awa = JoinStreet("Awa");
            StandAt(koffi, new MapPoint(StreetMap.Of("yopougon").Places[1].Entrance.X, StreetMap.Of("yopougon").Places[1].Entrance.Y));
            Refuses(aya, ActionKind.InviteToGang, koffi.Id, 0, "Approche-toi");
            Refuses(aya, ActionKind.InviteToGang, "inconnu", 0, "côte à côte");
            Refuses(koffi, ActionKind.AnswerGang, GangWith(aya).Id, 1, "n'attend plus");
            Befriend(aya, koffi);
            Do(aya, ActionKind.InviteToGang, koffi.Id);
            Wait(1.1);
            Assert.That(GangInvitesSeen(koffi).Single().GangName, Is.EqualTo(GangName));
            Refuses(aya, ActionKind.InviteToGang, koffi.Id, 0, "attend déjà");
            Do(koffi, ActionKind.Block, aya.Id);
            Refuses(aya, ActionKind.InviteToGang, koffi.Id, 0, "côte à côte");
            string id = GangWith(aya).Id;
            Do(koffi, ActionKind.AnswerGang, id, 1);
            Assert.That((GangWith(aya).Members.Count, GangBook.Invites.Count), Is.EqualTo((1, 0)));

            // Le chef d'un autre groupe : celui qui invite n'apprend pas qu'il en a déjà un.
            Do(awa, ActionKind.FoundGang, "Autre Bande");
            Befriend(aya, awa);
            Do(aya, ActionKind.InviteToGang, awa.Id);
            Assert.That(Told(aya), Does.Contain("Proposition envoyée"));
            Refuses(awa, ActionKind.AnswerGang, id, 1, "déjà un groupe");
            Do(awa, ActionKind.AnswerGang, id, 0);
            Refuses(aya, ActionKind.InviteToGang, awa.Id, 0, "vient de refuser");
        }

        [Test]
        public void Gang_HasTenMembersAtMost()
        {
            Phone aya = Chief(), koffi = JoinStreet("Koffi"), awa = JoinStreet("Awa");
            Befriend(aya, koffi);
            Befriend(aya, awa);
            Do(aya, ActionKind.InviteToGang, koffi.Id);
            GangRecord gang = GangWith(aya);
            while (gang.Members.Count < Gang.MaxMembers) gang.Members.Add(new GangMember { Id = "faux" + gang.Members.Count, Name = "Faux" });
            Refuses(aya, ActionKind.InviteToGang, awa.Id, 0, "complet");
            Refuses(koffi, ActionKind.AnswerGang, gang.Id, 1, "complet");
        }

        [Test]
        public void Gang_ChiefIsReplaced_AndTheLastOneTakesTheTillAsDirtyCash()
        {
            Phone[] crew = Crew();
            (Phone aya, Phone koffi, Phone moussa) = (crew[0], crew[1], crew[2]);
            Refuses(koffi, ActionKind.KickFromGang, moussa.Id, 0, "Seul le chef");
            Refuses(aya, ActionKind.KickFromGang, aya.Id, 0, "quitte le groupe");
            GangWith(aya).Till = 200000;
            Do(aya, ActionKind.LeaveGang);
            Assert.That(GangSeen(koffi).Members.Select(member => (member.Name, member.Rank)), Is.EqualTo(new[] { ("Koffi", GangRank.Chief), ("Moussa", GangRank.Member) }));
            Assert.That(GangSeen(aya).Id, Is.Empty);
            Do(koffi, ActionKind.KickFromGang, moussa.Id);
            Wait(1.1);
            Assert.That(GangSeen(moussa).Id, Is.Empty);
            int cash = koffi.World.Money;
            GangWith(koffi).Clues = 5;
            Refuses(koffi, ActionKind.LeaveGang, "", 0, "attends que les indices");
            GangWith(koffi).Clues = 0;
            Do(koffi, ActionKind.LeaveGang);
            Do(koffi, ActionKind.LeaveGang, number: koffi.Actions);
            Assert.That((koffi.World.Money - cash, koffi.World.DirtyMoney, GangBook.Gangs.Count), Is.EqualTo((200000, 200000, 0)));
        }

        [Test]
        public void Gang_TooSmallForThreeDays_Closes()
        {
            Phone aya = Chief();
            Refuses(aya, ActionKind.StartHeist, "concert", 0, "au moins 3 membres");
            now = now.AddSeconds(2.9 * RealDaySeconds);
            server.Tick();
            Assert.That(GangBook.Gangs, Has.Count.EqualTo(1));
            Wait(0.2 * RealDaySeconds);
            Assert.That(GangBook.Gangs, Is.Empty);
        }

        [Test]
        public void Gang_Members_ShowWhoIsOnlineAndJailed_UnlessHidden()
        {
            Phone[] crew = Crew();
            GangMember Seen() => GangSeen(crew[0]).Find(crew[1].Id);
            Assert.That((Seen().IsOnline, Seen().IsJailed), Is.EqualTo((true, false)));
            Jail(crew[1]);
            Wait(1.1);
            Assert.That((Seen().IsOnline, Seen().IsJailed), Is.EqualTo((true, true)));
            server.Disconnect(crew[1].Player, crew[1]);
            Wait(1.1);
            Assert.That((Seen().IsOnline, Seen().IsJailed), Is.EqualTo((false, true)));
            crew[2].Player.Account.StateFor = Audience.Nobody;
            Wait(1.1);
            Assert.That(GangSeen(crew[0]).Find(crew[2].Id).IsOnline, Is.False);
            int sent = crew[0].All(ServerMessage.Gang).Count;
            Wait(1.1);
            Wait(1.1);
            Assert.That(crew[0].All(ServerMessage.Gang).Count, Is.EqualTo(sent), "rien ne change, rien ne part");
        }

        // ---------------------------------------------------------------- Planque et caisse

        [Test]
        public void Gang_Hideout_IsPaidOnce_Expires_AndKeepsTheTillLocked()
        {
            Phone aya = Chief(), koffi = JoinStreet("Koffi");
            Recruit(aya, koffi);
            Recruit(aya, JoinStreet("Moussa"));
            Refuses(koffi, ActionKind.RentHideout, "", 0, "Seul le chef");
            Refuses(aya, ActionKind.MoveGangCash, "", 1000, "pas de planque");
            int cash = aya.World.Money;
            Do(aya, ActionKind.RentHideout);
            Do(aya, ActionKind.RentHideout, number: aya.Actions);
            Refuses(aya, ActionKind.RentHideout, "", 0, "déjà payé");
            Assert.That(cash - aya.World.Money, Is.EqualTo(Gang.HideoutRent));
            Gang seen = GangSeen(aya);
            Assert.That((seen.CommuneId, seen.RentUntil), Is.EqualTo(("yopougon", new DateTimeOffset(now.AddDays(4)).ToUnixTimeMilliseconds())));
            GangRecord gang = GangWith(aya);
            gang.Till = 5000;
            now = now.AddDays(4);
            server.Tick();
            Assert.That((GangSeen(aya).RentUntil, GangSeen(aya).CommuneId, GangSeen(aya).Till), Is.EqualTo((0L, "", 5000)));
            Refuses(aya, ActionKind.MoveGangCash, "", -5000, "pas de planque");
            FromHospital(aya);
            aya.World.TrySpend(aya.World.Money);
            Refuses(aya, ActionKind.RentHideout, "", 0, "en liquide");
        }

        [Test]
        public void Gang_Hideout_IsRentedFromAfar_InTheChosenCommune()
        {
            Phone aya = Chief();
            Recruit(aya, JoinStreet("Koffi"));
            Recruit(aya, JoinStreet("Moussa"));
            foreach (string bad in new[] { "nulle-part", "galaxie_yop" }) Refuses(aya, ActionKind.RentHideout, bad, 0, "Choisis une commune");
            Do(aya, ActionKind.GoHome);
            Assert.That(aya.Player.Instance, Is.Null);
            int cash = aya.World.Money;
            Do(aya, ActionKind.RentHideout, "cocody");
            Assert.That((GangSeen(aya).CommuneId, cash - aya.World.Money), Is.EqualTo(("cocody", Gang.HideoutRent)), LastNotice(aya));
            now = now.AddDays(3.5);
            server.Tick();
            FromHospital(aya);
            Refuses(aya, ActionKind.RentHideout, "", 0, "Une seule par groupe");
            long until = GangWith(aya).RentUntil;
            Do(aya, ActionKind.RentHideout, "cocody");
            Assert.That(GangWith(aya).RentUntil, Is.GreaterThan(until), "un mois de plus, sans y aller");
        }

        [Test]
        public void Gang_Hideout_IsReachedAtOnce_FromHomeOrTheStreet_ForAPrice()
        {
            Phone aya = Chief(), koffi = JoinStreet("Koffi"), awa = JoinStreet("Awa");
            void Stays(Phone phone, string told, int withWave = 0)
            {
                (int, MapPoint) before = (phone.World.Money, phone.Player.Walk.End);
                Do(phone, ActionKind.FastTravel, Gang.HideoutTravel, withWave);
                Assert.That(Told(phone), Does.Contain(told));
                Assert.That((phone.World.Money, phone.Player.Walk.End), Is.EqualTo(before));
            }
            Stays(awa, "pas de groupe");
            Recruit(aya, koffi);
            Recruit(aya, JoinStreet("Moussa"));
            Stays(aya, "pas de planque");
            Do(aya, ActionKind.RentHideout, "cocody");
            GangRecord gang = GangWith(aya);

            foreach (Phone phone in new[] { aya, koffi })
            {
                if (phone == koffi) Do(phone, ActionKind.GoHome);
                int cash = phone.World.Money, price = Gang.HideoutFare("yopougon", "cocody", phone.World.Clock.HourOfDay);
                Do(phone, ActionKind.FastTravel, Gang.HideoutTravel);
                Assert.That(phone.Player.District.Commune.Id, Is.EqualTo("cocody"), LastNotice(phone));
                Assert.That(StreetMap.Distance(phone.Player.Walk.End, gang.Door), Is.LessThan(.1f), "devant la porte");
                Assert.That(cash - phone.World.Money, Is.EqualTo(price));
                Stays(phone, "déjà");
            }

            Do(aya, ActionKind.FastTravel, "yopougon");
            aya.Player.ChasedUntil = long.MaxValue;
            Stays(aya, "police");
            aya.Player.ChasedUntil = 0;
            Stays(aya, "La Vague", 1);
            aya.World.TrySpend(aya.World.Money - 100);
            Stays(aya, "liquide");
        }

        /// <summary>Des jours sans manger : il s'est réveillé à l'hôpital, avec une facture. Il ressort avec de quoi payer un loyer.</summary>
        void FromHospital(Phone phone)
        {
            Do(phone, ActionKind.LeaveHospital);
            Do(phone, ActionKind.GoOut);
            phone.World.Earn(Gang.HideoutRent);
        }

        [Test]
        public void Gang_Places_AreReachableAndFarFromKnownOnes([ValueSource(nameof(CommuneIds))] string communeId)
        {
            MethodInfo find = typeof(GameServer).GetMethod("CornerOf", BindingFlags.Instance | BindingFlags.NonPublic);
            MapPoint Corner(string seed, params MapPoint[] away) => (MapPoint)find.Invoke(server, new object[] { communeId, seed, away });
            StreetMap street = StreetMap.Of(communeId);
            var doors = Enumerable.Range(0, 12).Select(i => Corner("groupe" + i)).ToList();
            foreach (MapPoint door in doors)
            {
                MapPoint[] path = street.FindPath(street.Spawn, door);
                Assert.That(path, Is.Not.Null);
                Assert.That(StreetMap.Distance(path.Last(), door), Is.LessThan(1f));
                Assert.That(street.Places.Min(place => StreetMap.Distance(place.Entrance, door)), Is.GreaterThan(3.5f));
            }
            Assert.That(doors.Distinct().Count(), Is.GreaterThan(6), "chaque groupe a la sienne");
            Assert.That(Corner("groupe0"), Is.EqualTo(doors[0]), "toujours la même");
            MapPoint post = Corner("poste", doors[0]);
            Assert.That(StreetMap.Distance(post, doors[0]), Is.GreaterThan(7f));
        }

        [Test]
        public void Gang_Till_IsAlwaysDirty_AndLimited()
        {
            Phone[] crew = Crew();
            (Phone aya, Phone koffi) = (crew[0], crew[1]);
            int cash = koffi.World.Money;
            Do(koffi, ActionKind.MoveGangCash, "", 100000);
            Do(koffi, ActionKind.MoveGangCash, "", 100000, number: koffi.Actions);
            Refuses(koffi, ActionKind.MoveGangCash, "", 100000, "vient de partir");
            Assert.That((cash - koffi.World.Money, GangSeen(aya).Till, GangSeen(aya).Find(koffi.Id).Given), Is.EqualTo((100000, 100000, 100000)));
            foreach (int forged in new[] { 0, int.MinValue }) Refuses(koffi, ActionKind.MoveGangCash, "", forged, "Choisis un montant");
            Refuses(koffi, ActionKind.MoveGangCash, "", int.MaxValue, "Pas assez");
            Refuses(koffi, ActionKind.MoveGangCash, "", -100001, "Il n'y a que");
            Refuses(koffi, ActionKind.MoveGangCash, "", -Gang.MemberLimit - 1, "au plus par jour");
            Do(koffi, ActionKind.MoveGangCash, "", -Gang.MemberLimit);
            Assert.That(koffi.World.DirtyMoney, Is.EqualTo(Gang.MemberLimit), "propre à l'entrée, illégal à la sortie");
            Refuses(koffi, ActionKind.MoveGangCash, "", -1, "encore 0 F");

            // Sortir et revenir ne rend pas le droit de retirer.
            Do(koffi, ActionKind.LeaveGang);
            Do(aya, ActionKind.InviteToGang, koffi.Id);
            Do(koffi, ActionKind.AnswerGang, GangWith(aya).Id, 1);
            Refuses(koffi, ActionKind.MoveGangCash, "", -1, "encore 0 F");

            StandAt(aya, StreetMap.Of("yopougon").Places[0].Entrance);
            Refuses(aya, ActionKind.MoveGangCash, "", -1000, "devant la planque");
            ToHideout(aya);
            GangWith(aya).Till = Gang.MaxTill;
            Refuses(aya, ActionKind.MoveGangCash, "", 1, "au plus");
            aya.World.Earn(World.CashLimit);
            Refuses(aya, ActionKind.MoveGangCash, "", -1000, "en espèces sur toi");
        }

        [Test]
        public void Gang_Money_SurvivesABrokenDisk([Range(0, 8)] int writes, [Values(20000, -20000)] int amount)
        {
            Phone aya = Chief();
            Do(aya, ActionKind.RentHideout);
            ToHideout(aya);
            Do(aya, ActionKind.MoveGangCash, "", 100000);
            server.SaveAll();
            var disk = new GangDisk(folder);
            server = new GameServer(disk, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now) { HasTraffic = false };
            ComeOut(aya);
            long total = (long)aya.World.Money + GangWith(aya).Till;
            ToHideout(aya);
            int number = aya.Actions + 1;
            disk.Left = writes;
            try { Do(aya, ActionKind.MoveGangCash, "", amount); }
            catch (IOException) { }

            // Le serveur s'arrête là ; le téléphone renvoie la demande dont il n'a pas la réponse.
            server = NewServer();
            ComeOut(aya);
            ToHideout(aya);
            Do(aya, ActionKind.MoveGangCash, "", amount, number: number);
            Wait(1.1);
            Assert.That(aya.World.Money + GangWith(aya).Till, Is.EqualTo(total), "ni créé, ni perdu");
            Assert.That(GangWith(aya).Till, Is.EqualTo(100000 + amount), "une seule fois");
        }

        void ComeOut(Phone phone)
        {
            Rejoin(phone);
            // Sans passer par une action : son numéro serait celui de la demande à renvoyer.
            typeof(GameServer).GetMethod("GoOut", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(server, new object[] { phone.Player });
        }

        sealed class GangDisk : IStore
        {
            readonly FileStore store;
            public int Left = int.MaxValue;
            public GangDisk(string folder) => store = new FileStore(folder);
            public Account FindByToken(string tokenHash) => store.FindByToken(tokenHash);
            public Account Find(string id) => store.Find(id);
            public Account FindByGoogle(string googleId) => store.FindByGoogle(googleId);
            public void Load(Action<Account> visit) => store.Load(visit);
            public void Rest() => store.Rest();
            public void Add(Report report) => store.Add(report);
            public string LoadGangs() => store.LoadGangs();

            void Count()
            {
                if (Left-- <= 0) throw new IOException("Panne");
            }

            public void Save(Account account)
            {
                Count();
                store.Save(account);
            }

            public void SaveGangs(string json)
            {
                Count();
                store.SaveGangs(json);
            }
        }

        // ---------------------------------------------------------------- Le coup

        [Test]
        public void Gang_Heist_Won_PaysDirtyCashAndLeavesTraces([Values] bool isLucky)
        {
            Phone[] crew = Crew();
            Phone awa = OnDuty("Awa", Job.PoliceId);
            GangJob job = GangJob.Find("concert");
            int[] cash = crew.Select(phone => phone.World.Money).ToArray();
            PlayHeist(crew, isLucky);
            Assert.That(crew.Select((phone, i) => phone.World.Money - cash[i]), Is.All.EqualTo(isLucky ? job.Gain : 0));
            Assert.That(crew.Select(phone => phone.World.DirtyMoney), Is.All.EqualTo(isLucky ? job.Gain : 0));
            Assert.That(crew.Select(phone => phone.World.Law.Wanted), Is.All.EqualTo(isLucky ? 0 : 1));
            Assert.That(crew.Select(phone => phone.World.Law.Clues), Is.All.EqualTo(job.Clues).Within(1f));
            GangRecord gang = GangWith(crew[0]);
            Assert.That((gang.Clues, gang.Traces.Count, HeistSeen(crew[0]).Step), Is.EqualTo((job.GangClues, 3, HeistStep.None)));
            Assert.That(Heard(awa, "On signale un coup"), Is.EqualTo(1));
            foreach (Phone phone in crew) Assert.That(awa.All(ServerMessage.Notice).Select(packet => packet.Text()), Has.None.Contains(phone.Player.Account.Name));
            if (isLucky) Refuses(crew[0], ActionKind.StartHeist, "concert", 0, "déjà fait un coup");
        }

        [Test]
        public void Gang_Heist_ChanceFollowsTheRightAnswers()
        {
            Assert.That(new[] { 0, 1, 3, 4 }.Select(Gang.ChanceOf), Is.EqualTo(new[] { 25, 45, 85, 85 }));
        }

        [Test]
        public void Gang_Heist_IsRefused()
        {
            Phone[] crew = Crew();
            (Phone aya, Phone koffi) = (crew[0], crew[1]);
            Refuses(koffi, ActionKind.StartHeist, "concert", 0, "Seul le chef");
            Refuses(aya, ActionKind.StartHeist, "drogue", 0, "n'existe pas");
            Refuses(aya, ActionKind.StartHeist, "magasin", 0, "4 membres");
            Refuses(aya, ActionKind.TakeRole, "", 0, "Aucun coup");
            Refuses(aya, ActionKind.PlayRole, "", 0, "Aucun coup");
            StandAt(aya, StreetMap.Of("yopougon").Places[0].Entrance);
            Refuses(aya, ActionKind.StartHeist, "concert", 0, "devant la planque");
            ToHideout(aya);
            Do(aya, ActionKind.StartHeist, "concert");
            Refuses(aya, ActionKind.StartHeist, "concert", 0, "déjà en cours");
            foreach (int forged in new[] { -1, 3, int.MaxValue }) Refuses(koffi, ActionKind.TakeRole, "", forged, "n'existe pas");
            Do(aya, ActionKind.TakeRole, "", 0);
            Refuses(aya, ActionKind.TakeRole, "", 1, "déjà un rôle");
            Refuses(koffi, ActionKind.TakeRole, "", 0, "déjà pris");
            StandAt(koffi, StreetMap.Of("yopougon").Places[0].Entrance);
            Refuses(koffi, ActionKind.TakeRole, "", 1, "devant la planque");
            ToHideout(koffi);
            koffi.Player.HasPost = true;
            Refuses(koffi, ActionKind.TakeRole, "", 1, "ton travail");
            koffi.Player.HasPost = false;
            Refuses(koffi, ActionKind.PlayRole, "", 0, "Aucun coup");
            Wait(Gang.GatherSeconds + 1);
            Assert.That((Heists.Count, HeistSeen(aya).Step), Is.EqualTo((0, HeistStep.None)));
            Assert.That(GangBook.Days, Is.Empty, "pas parti : l'essai n'est pas compté");
        }

        [Test]
        public void Gang_NightHeist_WaitsForTheNight()
        {
            Phone[] crew = Crew(4);
            GoToHour(15);
            ToHideout(crew);
            Refuses(crew[0], ActionKind.StartHeist, "magasin", 0, "nuit");
            GoToHour(23);
            ToHideout(crew);
            TakeRoles(crew, "magasin");
        }

        [Test]
        public void Gang_Heist_WorkIsDoneOnTheSpot_AndLatecomersGetNothing()
        {
            Phone[] crew = Crew();
            TakeRoles(crew);
            Phone aya = crew[0];
            Refuses(aya, ActionKind.PlayRole, "", 0, "ton poste");
            StandAt(aya, HeistSeen(aya).Place);
            Refuses(aya, ActionKind.PlayRole, "", 7, "Choisis une façon");
            Do(aya, ActionKind.PlayRole, "", 1);
            Refuses(aya, ActionKind.PlayRole, "", 2, "ne bouge pas");
            Wait(5);
            ToHideout(aya);
            Wait(Gang.WorkSeconds);
            Assert.That((HeistSeen(aya).Step, HeistSeen(aya).Played), Is.EqualTo((HeistStep.Working, (byte)0)), "parti trop tôt");

            PlayRoles(crew);
            Load(true);
            int cash = aya.World.Money, late = crew[2].World.Money;
            ToHideout(aya, crew[1]);
            Wait(1);
            Assert.That(Heists, Has.Count.EqualTo(1), "on attend le dernier");
            now = now.AddSeconds(Gang.JobSeconds);
            server.Tick();
            Assert.That((aya.World.Money - cash, crew[2].World.Money - late), Is.EqualTo((GangJob.Find("concert").Gain, 0)));
            Assert.That(crew[2].World.Law.Clues, Is.GreaterThan(0));
        }

        [Test]
        public void Gang_Heist_CountsTheTry_EvenForThoseWhoLeave([Values("coupure", "laisse", "quitte le groupe", "prison")] string how)
        {
            Phone[] crew = Crew();
            Phone koffi = crew[1];
            TakeRoles(crew);
            if (how == "coupure") server.Disconnect(koffi.Player, koffi);
            else if (how == "laisse") Do(koffi, ActionKind.QuitHeist);
            else if (how == "quitte le groupe") Do(koffi, ActionKind.LeaveGang);
            else Jail(koffi);
            for (int i = 0; i < 50; i++) Wait(1);
            Assert.That(Heists.Values.Single().Crew, Has.Count.EqualTo(2), "les autres continuent");
            Assert.That(GangBook.Days[koffi.Id].HasTried);
            float clues = koffi.Player.Account.World?.Law.Clues ?? koffi.Player.Account.Life.clues;
            if (how != "prison") Assert.That(clues, Is.GreaterThan(0));
        }

        // ---------------------------------------------------------------- L'enquête

        [Test]
        public void Gang_Inquiry_HidesNames_ThenFindsTheHideout()
        {
            Phone[] crew = Crew();
            GangRecord gang = Suspect(crew[0]);
            gang.Till = 300000;
            Phone awa = OnDuty("Awa", Job.PoliceId);
            Do(awa, ActionKind.AskInquiries);
            InquiryView view = InquiriesSeen(awa).Single();
            Assert.That((view.GangName, view.HasWarrant, view.Reports), Is.EqualTo(("", false, 0)));
            Assert.That(view.Id, Is.Not.EqualTo(gang.Id));
            StandAt(awa, gang.Door);
            Refuses(awa, ActionKind.RaidHideout, view.Id, 0, "Aucune perquisition");
            Refuses(awa, ActionKind.TakeTraces, view.Id, 0, "rien à relever");

            StandAt(awa, view.Place);
            Do(awa, ActionKind.TakeTraces, view.Id);
            Refuses(awa, ActionKind.TakeTraces, view.Id, 0, "déjà relevées");
            TakeAllTraces(awa, gang);
            view = InquiriesSeen(awa).Single();
            Assert.That((view.GangName, view.HasWarrant, view.Reports, view.Place.X), Is.EqualTo((GangName, true, 3, gang.DoorX)));
            StandAt(awa, StreetMap.Of("yopougon").Places[1].Entrance);
            Refuses(awa, ActionKind.RaidHideout, view.Id, 0, "devant la planque");

            StandAt(awa, gang.Door);
            (int cash, int done) = (awa.World.Money, awa.Player.Account.Duty.Done);
            Do(awa, ActionKind.RaidHideout, view.Id);
            Refuses(awa, ActionKind.RaidHideout, view.Id, 0, "Aucune perquisition");
            Assert.That((awa.World.Money - cash, awa.Player.Account.Duty.Done - done), Is.EqualTo((0, 1)), "l'argent est détruit");
            Assert.That((gang.Till, gang.Clues, gang.Reports, gang.RentUntil, gang.Traces.Count), Is.EqualTo((0, 0, 0, 0L, 0)));
            Refuses(crew[0], ActionKind.RentHideout, "", 0, "après la perquisition");
            now = now.AddDays(Gang.ClosedDays);
            server.Tick();
            FromHospital(crew[0]);
            Do(crew[0], ActionKind.RentHideout);
            Assert.That(gang.RentUntil, Is.GreaterThan(0), LastNotice(crew[0]));
        }

        [Test]
        public void Gang_Inquiry_IsOnlyForOfficersOnDuty_OutsideAnyGang()
        {
            Phone[] crew = Crew();
            GangRecord gang = Suspect(crew[0]);
            Phone awa = OnDuty("Awa", Job.PoliceId), yao = JoinStreet("Yao");
            StandAt(yao, gang.Traces[0].X, gang.Traces[0].Y);
            foreach (ActionKind kind in new[] { ActionKind.AskInquiries, ActionKind.TakeTraces, ActionKind.RaidHideout }) Refuses(yao, kind, gang.CaseId, 0, "policier et en service");
            Assert.That(yao.All(ServerMessage.Inquiries), Is.Empty);
            Wait(1.1);
            Assert.That(InquiriesSeen(awa), Has.Count.EqualTo(1));
            Do(awa, ActionKind.SetDuty, "", 0);
            Wait(1.1);
            Assert.That(InquiriesSeen(awa), Is.Empty, "service fini, dossier rendu");
            Do(awa, ActionKind.SetDuty, "", 1);
            Do(awa, ActionKind.FoundGang, "Autre Bande");
            Refuses(awa, ActionKind.TakeTraces, gang.CaseId, 0, "partie d'un groupe");
            Refuses(awa, ActionKind.RaidHideout, gang.CaseId, 0, "partie d'un groupe");
        }

        void StandAt(Phone phone, float x, float y) => StandAt(phone, new MapPoint(x, y));

        [Test]
        public void Gang_Raid_DuringAHeist_MakesItFail()
        {
            Phone[] crew = Crew();
            GangRecord gang = Suspect(crew[0]);
            gang.Reports = Gang.ReportsNeeded;
            Phone awa = OnDuty("Awa", Job.PoliceId);
            int cash = crew[0].World.Money;
            TakeRoles(crew);
            PlayRoles(crew);
            Load(true);
            StandAt(awa, gang.Door);
            Do(awa, ActionKind.RaidHideout, gang.CaseId);
            ToHideout(crew);
            Wait(1);
            Assert.That((Heists.Count, crew[0].World.Money, gang.Clues, gang.Traces.Count), Is.EqualTo((0, cash, 0, 0)));
            Assert.That(crew.Select(phone => phone.World.Law.Wanted), Is.All.EqualTo(1));
        }

        [Test]
        public void Gang_Inquiry_NeedsEnoughClues_AndFadesWithTime()
        {
            Phone[] crew = Crew();
            GangRecord gang = Suspect(crew[0], Gang.WarrantClues - 1);
            Phone awa = OnDuty("Awa", Job.PoliceId);
            TakeAllTraces(awa, gang);
            Assert.That((gang.Reports, gang.HasWarrant), Is.EqualTo((3, false)));
            StandAt(awa, gang.Door);
            Refuses(awa, ActionKind.RaidHideout, gang.CaseId, 0, "Aucune perquisition");
            string old = gang.CaseId;
            now = now.AddDays(1);
            server.Tick();
            Assert.That(gang.Clues, Is.EqualTo(Gang.WarrantClues - 1 - Gang.CluesLostPerDay));
            gang.Clues = 5;
            now = now.AddDays(1);
            server.Tick();
            Assert.That((gang.Clues, gang.Reports, gang.CaseId == old), Is.EqualTo((0, 0, false)), "enquête classée");
        }

        [Test]
        public void Gang_JobsPayLessThanTheLowestHonestWage()
        {
            int lowest = Job.All.Where(job => !job.IsIllegal).Min(job => job.MonthlyPay);
            foreach (GangJob job in GangJob.All) Assert.That(job.Gain * 4 * Gang.MaxChance / 100, Is.LessThan(lowest), job.Name);
        }

        [Test]
        public void Gang_Talk_ShortensOnce_WithoutSayingWho()
        {
            Phone[] crew = Crew();
            (Phone aya, Phone koffi) = (crew[0], crew[1]);
            Refuses(koffi, ActionKind.TalkToPolice, "", 0, "pas en cellule");
            Jail(koffi);
            Refuses(koffi, ActionKind.TalkToPolice, "", 0, "n'a rien contre");
            GangWith(aya).Clues = 20;
            int before = koffi.World.Law.JailSeconds;
            Do(koffi, ActionKind.TalkToPolice);
            Assert.That(koffi.World.Law.JailSeconds, Is.EqualTo(before / 2).Within(2));
            Assert.That(GangWith(aya).Reports, Is.Zero, "le seul en cellule serait démasqué");
            Assert.That(Told(aya), Does.Not.Contain("a parlé"));
            Assert.That(GangWith(aya).Talks.Single() - new DateTimeOffset(now).ToUnixTimeMilliseconds(), Is.InRange(3500000L, 10800000L));
            GangWith(aya).Talks[0] = 1;
            Wait(2);
            Assert.That(GangWith(aya).Reports, Is.EqualTo(1));
            Assert.That(Told(aya), Does.Contain("a parlé").And.Not.Contain("Koffi"));
            Refuses(koffi, ActionKind.TalkToPolice, "", 0, "déjà parlé");
            Do(koffi, ActionKind.LeaveGang);
            Assert.That(GangWith(aya).Members, Has.Count.EqualTo(2), "on quitte aussi depuis la cellule");
        }

        // ---------------------------------------------------------------- La ville des jeunes

        [Test]
        public void Gang_DoesNotExist_InTheYoungTown()
        {
            OpenTowns();
            Phone aya = JoinYoung("Aya");
            int cash = aya.World.Money;
            foreach (ActionKind kind in Enum.GetValues<ActionKind>().Where(kind => kind >= ActionKind.AskGang && kind <= ActionKind.TalkToPolice)) Do(aya, kind, GangName, 1, on: youth);
            TickBoth(2);
            Assert.That(aya.World.Money, Is.EqualTo(cash));
            foreach (ServerMessage message in new[] { ServerMessage.Gang, ServerMessage.GangInvites, ServerMessage.Heist, ServerMessage.Inquiries }) Assert.That(aya.All(message), Is.Empty);
            Assert.That(File.Exists(Path.Combine(folder, "jeunes", "groupes.json")), Is.False);
        }
    }
}
