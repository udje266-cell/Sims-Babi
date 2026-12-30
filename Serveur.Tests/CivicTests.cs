using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>La mairie : calendrier, élection, cautions, taxe, travaux, départ du maire, et tous les refus.</summary>
    public partial class ServerTests
    {
        const string Programme = "lampes|marche|arbres", Back = "Caution de candidat rendue", TaxLine = "Taxe des commerces";

        // Le jeu de test commence le 11 avril 2026 : dépôt du 22 au 26, campagne du 27 au 29, vote le 30.
        static DateTime Day(int month, int day, double hour = 12) => new DateTime(2026, month, day, 0, 0, 0, DateTimeKind.Utc).AddHours(hour);
        static readonly DateTime EntryDay = Day(4, 23), CampaignDay = Day(4, 28), VoteDay = Day(4, 30), FirstOfMay = Day(5, 1, 0);

        /// <summary>Va à cette date sans vivre le temps qui passe : ni loyers, ni faim, ni hasard.</summary>
        void SkipTo(DateTime date, params Phone[] phones)
        {
            MoveClock(date, phones);
            server.Tick();
            server.SaveAll();
        }

        void MoveClock(DateTime date, params Phone[] phones)
        {
            now = date;
            foreach (Phone phone in phones)
            {
                Account account = phone.Player.Account;
                if (account.World != null) Alter(phone, life => life.totalMinutes = SharedTime.At(now));
                else
                {
                    account.Life.totalMinutes = SharedTime.At(now);
                    new FileStore(folder).Save(account);
                }
            }
            server.SaveAll();
        }

        /// <summary>À l'accueil de la mairie de la commune où il est.</summary>
        Phone ToDesk(Phone phone, GameServer on = null)
        {
            StandAt(phone, place => place.Work?.Id == "mairie");
            Do(phone, ActionKind.EnterWork, on: on);
            Assert.That(phone.Player.District.Commune.Id, Does.StartWith("mairie-"), "la porte de la mairie");
            StandAt(phone, place => place.Use == PlaceUse.CivicDesk);
            Do(phone, ActionKind.SeeCivic, on: on);
            return phone;
        }

        void LiveHereSince(Phone phone, double days) => phone.Player.Account.HomeSince = phone.Player.Account.CreatedAt = now.AddDays(-days);

        /// <summary>Habitant de Yopougon depuis un mois, à l'accueil de sa mairie, avec cette somme sur La Vague.</summary>
        Phone Citizen(string name, int wave = 0)
        {
            Phone phone = JoinStreet(name);
            if (wave > 0)
            {
                Equip(phone);
                phone.World.Wave.ReceivePot(wave, "Test");
            }
            ToDesk(phone);
            LiveHereSince(phone, 30);
            server.SaveAll();
            return phone;
        }

        Phone[] Citizens(int count, string name = "Voisin") => Enumerable.Range(0, count).Select(i => Citizen(name + (char)('A' + i))).ToArray();

        static CivicView LastView(Phone phone) => CivicView.Read(phone.All(ServerMessage.Civic).Last());

        CivicView Look(Phone phone, GameServer on = null)
        {
            Do(phone, ActionKind.SeeCivic, on: on);
            return LastView(phone);
        }

        void Run(Phone phone, string promises = Programme) => Do(phone, ActionKind.RunForMayor, promises);
        void Vote(Phone phone, Phone candidate) => Do(phone, ActionKind.VoteMayor, candidate.Id);

        static int Refunds(Phone phone) => phone.World.Wave.History.Count(entry => entry.label == Back);

        /// <summary>Élu avec sa seule voix, le 1er mai.</summary>
        void Elect(Phone mayor, params Phone[] others)
        {
            Phone[] all = others.Append(mayor).ToArray();
            SkipTo(EntryDay, all);
            Run(mayor);
            Assert.That(LastView(mayor).IsCandidate, LastNotice(mayor));
            SkipTo(VoteDay, all);
            Vote(mayor, mayor);
            SkipTo(FirstOfMay.AddHours(1), all);
            Assert.That(Look(mayor).IsMayor);
        }

        /// <summary>Coupe le serveur sans prévenir, le relance, et ramène tout le monde à l'accueil.</summary>
        void Restart(params Phone[] phones)
        {
            server = NewServer();
            foreach (Phone phone in phones) ComeBack(phone);
        }

        void ComeBack(Phone phone)
        {
            Phone back = JoinStreet("", phone.Token);
            Assert.That(back.Player, Is.Not.Null);
            phone.Player = back.Player;
            phone.Actions = back.Actions;
            phone.Packets.Clear();
            // Les messages du retour arrivent sur la nouvelle connexion ; la suite aussi.
            phone.Packets.AddRange(back.Packets);
            phone.Player.Connection = phone;
            ToDesk(phone);
        }

        string CivicFile => Path.Combine(folder, "mairies.json");

        /// <summary>Change une mairie sur le disque, puis relance le serveur : personne ne doit être connecté.</summary>
        void EditHall(Action<JsonObject> change)
        {
            Wait(1);
            Wait(6);
            JsonNode state = JsonNode.Parse(File.ReadAllText(CivicFile));
            change(state["Halls"]["yopougon"].AsObject());
            File.WriteAllText(CivicFile, state.ToJsonString());
            server = NewServer();
        }

        void StartWorkNow(string id) => EditHall(hall => hall["Works"][id] = now.AddDays(3));

        // ---------------------------------------------------------------- Calendrier

        [Test]
        public void Calendar_EndsEveryMonthWithFiveThreeAndOneDays([Values(2024, 2026)] int year)
        {
            for (var hour = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc); hour.Year == year; hour = hour.AddHours(1))
            {
                int left = DateTime.DaysInMonth(year, hour.Month) - hour.Day;
                RacePhase expected = left < 1 ? RacePhase.Voting : left < 4 ? RacePhase.Campaign : left < 9 ? RacePhase.Entries : RacePhase.Closed;
                Assert.That(Civic.PhaseAt(hour), Is.EqualTo(expected), $"{hour:u}");
                Assert.That(Civic.TermEnd(hour), Is.EqualTo(new DateTime(year, hour.Month, 1).AddMonths(1)));
                Assert.That(Civic.PhaseAt(Civic.PhaseEnd(hour)), Is.Not.EqualTo(expected), "l'étape suivante commence à l'heure dite");
                Assert.That(Civic.PhaseAt(Civic.PhaseEnd(hour).AddMilliseconds(-1)), Is.EqualTo(expected));
            }
            Assert.That(Civic.PhaseAt(new DateTime(year, 12, 31, 23, 59, 59, DateTimeKind.Utc)), Is.EqualTo(RacePhase.Voting));
        }

        /// <summary>Le serveur peut tourner n'importe où : le calendrier reste celui d'Abidjan.</summary>
        [TestCase("Asia/Tokyo")]
        [TestCase("America/Los_Angeles")]
        public void Calendar_IgnoresTheServerTimeZone(string zone)
        {
            string before = Environment.GetEnvironmentVariable("TZ");
            try
            {
                Environment.SetEnvironmentVariable("TZ", zone);
                TimeZoneInfo.ClearCachedData();
                Assume.That(TimeZoneInfo.Local.BaseUtcOffset, Is.Not.EqualTo(TimeSpan.Zero));
                Phone aya = Citizen("Aya", 5000000);
                SkipTo(EntryDay, aya);
                Run(aya);
                Restart(aya);
                SkipTo(FirstOfMay.AddSeconds(-1), aya);
                Vote(aya, aya);
                CivicView view = LastView(aya);
                Assert.That((view.Phase, view.HasVoted, view.IsMayor), Is.EqualTo((RacePhase.Voting, true, false)));
                Assert.That(view.TermEnds, Is.EqualTo(new DateTimeOffset(FirstOfMay).ToUnixTimeMilliseconds()));
                SkipTo(FirstOfMay, aya);
                Assert.That(Look(aya).IsMayor, "à minuit pile, heure d'Abidjan");
                Restart(aya);
                Do(aya, ActionKind.OrderWork, "marche");
                Assert.That(LastView(aya).WorksEnd[2], Is.EqualTo(new DateTimeOffset(now.AddDays(7)).ToUnixTimeMilliseconds()), LastNotice(aya));
            }
            finally
            {
                Environment.SetEnvironmentVariable("TZ", before);
                TimeZoneInfo.ClearCachedData();
            }
        }

        // ---------------------------------------------------------------- Élection

        [Test]
        public void Election_ElectsTheMostVoted_AndCutsNeverChangeIt()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi", 5000000), awa = Citizen("Awa");
            Phone[] all = { aya, koffi, awa };
            string standIn = Look(awa).MayorName;
            Assert.That((LastView(awa).MayorId, LastView(awa).Tax), Is.EqualTo(("", (byte)Civic.UsualTax)));
            long before = aya.World.Wave.Total;

            SkipTo(EntryDay, all);
            Run(aya);
            Do(aya, ActionKind.RunForMayor, Programme, number: aya.Actions);
            Run(aya);
            Assert.That(LastNotice(aya), Does.Contain("déjà candidat"));
            Assert.That(before - aya.World.Wave.Total, Is.EqualTo(2000000), "une seule caution");
            Restart(all);
            Run(koffi, "budget|fetes|ecoute");
            Assert.That(Look(awa).Candidates.Select(one => one.Name), Is.EqualTo(new[] { "Aya", "Koffi" }));
            Assert.That(LastView(awa).Candidates[1].Promises, Is.EqualTo(new[] { "budget", "fetes", "ecoute" }));

            SkipTo(CampaignDay, all);
            Restart(all);
            Assert.That(Look(aya).Candidates, Has.Count.EqualTo(2));
            SkipTo(VoteDay, all);
            Vote(awa, koffi);
            Do(awa, ActionKind.VoteMayor, koffi.Id, number: awa.Actions);
            Vote(koffi, koffi);
            Restart(all);
            Assert.That(Look(awa).HasVoted);
            Vote(awa, koffi);
            Assert.That(LastNotice(awa), Does.Contain("déjà voté"));
            Vote(aya, aya);
            Assert.That(Look(aya).MayorName, Is.EqualTo(standIn), "le mandat court jusqu'à minuit");

            SkipTo(FirstOfMay, all);
            for (int i = 0; i < 2; i++)
            {
                CivicView view = Look(awa);
                Assert.That((view.MayorId, view.MayorName, view.Phase), Is.EqualTo((koffi.Id, "Koffi", RacePhase.Closed)));
                Assert.That(view.Candidates.Select(one => (one.Name, one.Votes)), Is.EquivalentTo(new[] { ("Aya", 1), ("Koffi", 2) }));
                Assert.That((Refunds(aya), Refunds(koffi)), Is.EqualTo((1, 1)));
                Assert.That(aya.Player.Account.Stake, Is.Null);
                Restart(all);
            }
        }

        [Test]
        public void Election_Tie_GoesToTheFirstCandidate()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi", 5000000);
            SkipTo(EntryDay, aya, koffi);
            Run(koffi);
            SkipTo(EntryDay.AddHours(1), aya, koffi);
            Run(aya);
            SkipTo(VoteDay, aya, koffi);
            Vote(aya, aya);
            Vote(koffi, koffi);
            Restart(aya, koffi);
            SkipTo(FirstOfMay, aya, koffi);
            Assert.That(Look(aya).MayorId, Is.EqualTo(koffi.Id));
            Assert.That((Refunds(aya), Refunds(koffi)), Is.EqualTo((1, 1)));
        }

        [Test]
        public void Election_WithoutAnyVote_KeepsTheGameMayor_AndGivesTheDepositBack()
        {
            Phone aya = Citizen("Aya", 5000000);
            long before = aya.World.Wave.Total;
            SkipTo(EntryDay, aya);
            Run(aya);
            SkipTo(VoteDay, aya);
            SkipTo(FirstOfMay, aya);
            CivicView view = Look(aya);
            Assert.That((view.MayorId, view.IsMayor), Is.EqualTo(("", false)));
            Assert.That(view.MayorName, Is.Not.Empty);
            Assert.That((aya.World.Wave.Total, Refunds(aya)), Is.EqualTo((before, 1)));
        }

        [Test]
        public void Election_WithoutCandidate_KeepsTheGameMayor()
        {
            Phone aya = Citizen("Aya");
            string name = Look(aya).MayorName;
            SkipTo(VoteDay, aya);
            Assert.That(Look(aya).VoteProblem, Is.EqualTo("Personne ne se présente"));
            Do(aya, ActionKind.VoteMayor, aya.Id);
            Assert.That(LastView(aya).HasVoted, Is.False);
            SkipTo(FirstOfMay, aya);
            Assert.That((Look(aya).MayorId, LastView(aya).MayorName, LastView(aya).Candidates.Count), Is.EqualTo(("", name, 0)));
        }

        [TestCase(10, true)]
        [TestCase(11, false)]
        public void Election_DepositComesBack_FromTenPercent(int voters, bool isBack)
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi", 5000000);
            Phone[] all = Citizens(voters - 2).Append(aya).Append(koffi).ToArray();
            long before = koffi.World.Wave.Total;
            SkipTo(EntryDay, all);
            Run(aya);
            Run(koffi);
            SkipTo(VoteDay, all);
            foreach (Phone phone in all) Vote(phone, phone == koffi ? koffi : aya);
            // Le perdant est parti : il l'apprend à son retour.
            Quit(koffi);
            SkipTo(FirstOfMay, all);
            Wait(6);
            for (int i = 0; i < 2; i++)
            {
                ComeBack(koffi);
                Assert.That(before - koffi.World.Wave.Total, Is.EqualTo(isBack ? 0 : 2000000));
                Assert.That(Refunds(koffi), Is.EqualTo(isBack ? 1 : 0));
                Assert.That(Notices(koffi, isBack ? "Ta caution t'est rendue" : "ta caution est perdue"), Is.EqualTo(i == 0 ? 1 : 0));
                Assert.That(LastView(koffi).Candidates.Single(one => one.Id == koffi.Id).Votes, Is.EqualTo(1));
                server.SaveAll();
                server = NewServer();
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Candidate_WhoQuits_GetsTheDepositBack_OnlyBeforeTheCampaign(bool isEarly)
        {
            Phone aya = Citizen("Aya", 5000000);
            long before = aya.World.Wave.Total;
            SkipTo(EntryDay, aya);
            Do(aya, ActionKind.QuitRace);
            Assert.That(LastNotice(aya), Does.Contain("pas candidat"));
            Run(aya);
            SkipTo(isEarly ? Day(4, 26, 23.99) : Day(4, 27, 0), aya);
            Do(aya, ActionKind.QuitRace);
            Do(aya, ActionKind.QuitRace, number: aya.Actions);
            Do(aya, ActionKind.QuitRace);
            Assert.That(LastView(aya).Candidates, Is.Empty);
            Restart(aya);
            Wait(6);
            Assert.That(Look(aya).Candidates, Is.Empty);
            Assert.That(before - aya.World.Wave.Total, Is.EqualTo(isEarly ? 0 : 2000000));
            Assert.That(Refunds(aya), Is.EqualTo(isEarly ? 1 : 0));
            if (!isEarly) return;
            SkipTo(Day(4, 26, 23.995), aya);
            Run(aya);
            Assert.That(LastView(aya).IsCandidate, "il peut changer d'avis");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Candidate_WhoMovesAway_LeavesTheRace(bool isEarly)
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi", 5000000);
            SkipTo(EntryDay, aya, koffi);
            Run(aya);
            Run(koffi);
            SkipTo(isEarly ? EntryDay.AddHours(1) : VoteDay, aya, koffi);
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Assert.That(aya.World.Commune.Id, Is.EqualTo("abobo"), LastNotice(aya));
            Wait(1);
            Wait(1);
            Assert.That(Refunds(aya), Is.EqualTo(isEarly ? 1 : 0));
            Assert.That(aya.Player.Account.Stake, Is.Null);
            Assert.That(Look(koffi).Candidates.Select(one => one.Name), Is.EqualTo(new[] { "Koffi" }));
            if (isEarly) return;
            Vote(koffi, aya);
            Assert.That(LastNotice(koffi), Does.Contain("n'est plus en course"));
            Assert.That(LastView(koffi).HasVoted, Is.False, "sa voix n'est pas perdue");
            Vote(koffi, koffi);
            Assert.That(LastView(koffi).HasVoted);
        }

        // ---------------------------------------------------------------- Pannes

        /// <summary>Un disque qui lâche après ce nombre d'écritures : comptes, mairies et registre des biens ensemble.</summary>
        sealed class CivicDisk : IStore
        {
            readonly FileStore store;
            public int Left = int.MaxValue;
            public CivicDisk(string folder) => store = new FileStore(folder);
            public Account FindByToken(string tokenHash) => store.FindByToken(tokenHash);
            public Account Find(string id) => store.Find(id);
            public Account FindByGoogle(string googleId) => store.FindByGoogle(googleId);
            public void Load(Action<Account> visit) => store.Load(visit);
            public void Rest() => store.Rest();
            public void Add(Report report) => store.Add(report);
            public string LoadCivic() => store.LoadCivic();

            void Count()
            {
                if (Left-- <= 0) throw new IOException("Panne");
            }

            public void Save(Account account)
            {
                Count();
                store.Save(account);
            }

            public void SaveCivic(string json)
            {
                Count();
                store.SaveCivic(json);
            }

            public string LoadProperties() => store.LoadProperties();

            public void SaveProperties(string json)
            {
                Count();
                store.SaveProperties(json);
            }
        }

        /// <summary>
        /// Le disque lâche après chaque écriture possible. Ensuite, le serveur redémarre ou le disque revient :
        /// la caution est payée une fois, puis rendue ou perdue une fois, comme sans panne.
        /// </summary>
        [Test]
        public void Deposit_IsNeverLostNorDoubled_WhenTheDiskFails([Values("candidature", "retrait", "retrait tardif", "élu", "battu")] string scene, [Values] bool isRestarted)
        {
            string home = folder;
            int failures = 0;
            bool hasFailed = true;
            for (int writes = 0; hasFailed; writes++)
            {
                Assert.That(writes, Is.LessThan(30));
                folder = Path.Combine(home, "panne" + writes);
                now = SharedTime.Epoch.AddDays(100);
                var disk = new CivicDisk(folder);
                server = new GameServer(disk, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now, new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false };
                Phone aya = Citizen("Aya", 5000000);
                Phone[] others = scene == "battu" ? Citizens(10) : new Phone[0], all = others.Append(aya).ToArray();
                if (scene == "battu")
                {
                    Equip(others[0]);
                    others[0].World.Wave.ReceivePot(5000000, "Test");
                }
                long before = aya.World.Wave.Total;
                SkipTo(EntryDay, all);
                if (scene != "candidature") Run(aya);
                if (scene == "battu") Run(others[0]);
                if (scene == "retrait tardif") SkipTo(CampaignDay, all);
                ActionKind? kind = scene == "candidature" ? ActionKind.RunForMayor : scene.StartsWith("retrait") ? ActionKind.QuitRace : (ActionKind?)null;
                if (kind == null)
                {
                    SkipTo(VoteDay, all);
                    foreach (Phone phone in all) Vote(phone, scene == "battu" ? others[0] : aya);
                    // Une heure après : à minuit pile, le loyer du mois se mêlerait aux comptes.
                    MoveClock(FirstOfMay.AddHours(1), all);
                }
                Assert.That(aya.Player.Account.Stake != null, Is.EqualTo(scene != "candidature"));
                int number = aya.Actions + 1;
                disk.Left = writes;
                try
                {
                    if (kind == null) server.Tick();
                    else Do(aya, kind.Value, Programme, number: number);
                }
                catch (IOException) { }
                hasFailed = disk.Left < 0;
                disk.Left = int.MaxValue;
                if (hasFailed) failures++;
                if (isRestarted) Restart(aya);
                // Le téléphone renvoie ce qui n'a pas été confirmé.
                if (kind != null) Do(aya, kind.Value, Programme, number: Math.Max(number, isRestarted ? aya.Player.Account.LastAction + 1 : number));
                Wait(6);
                Wait(6);
                server.SaveAll();
                Restart(aya);
                bool isIn = scene == "candidature";
                string when = $"{scene}, panne après {writes} écritures";
                Assert.That(before - aya.World.Wave.Total, Is.EqualTo(isIn || scene == "retrait tardif" || scene == "battu" ? 2000000 : 0), when);
                Assert.That((LastView(aya).IsCandidate, aya.Player.Account.Stake != null), Is.EqualTo((isIn, isIn)), when);
                Assert.That(LastView(aya).Candidates.Count(one => one.Id == aya.Id), Is.EqualTo(isIn || kind == null ? 1 : 0), when);
                if (kind == null) Assert.That(LastView(aya).MayorId, Is.EqualTo(scene == "élu" ? aya.Id : others[0].Id), when);
            }
            Assert.That(failures, Is.GreaterThanOrEqualTo(2), "la panne est passée entre le compte et la mairie");
            folder = home;
        }

        // ---------------------------------------------------------------- Refus

        static void BlockWave(Phone phone)
        {
            SaveData life = phone.World.Save();
            life.wave.blockedUntil = life.totalMinutes + 1000000;
            phone.World.ShowPhone(life);
            Assert.That(phone.World.Wave.IsBlocked);
        }

        [TestCase("loin", "accueil")]
        [TestCase("ailleurs", "Il faut habiter")]
        [TestCase("récent", "encore 1")]
        [TestCase("casier", "Casier judiciaire")]
        [TestCase("recherché", "police")]
        [TestCase("sans La Vague", "compte La Vague")]
        [TestCase("bloqué", "bloqué")]
        [TestCase("pauvre", "il te manque 1")]
        [TestCase("trop tôt", "ouvrent le 22/04")]
        [TestCase("trop tard", "closes")]
        public void Candidate_IsRefused_AndPaysNothing(string why, string told)
        {
            Phone aya = Citizen("Aya", why == "sans La Vague" ? 0 : why == "pauvre" ? Civic.Deposit - 1 : 5000000);
            SkipTo(why == "trop tôt" ? Day(4, 21, 23.99) : why == "trop tard" ? Day(4, 27, 0) : EntryDay, aya);
            if (why == "loin") StandAt(aya, place => place.Use == PlaceUse.LeaveWork);
            if (why == "ailleurs") Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            if (why == "récent") aya.Player.Account.HomeSince = now.AddDays(-7).AddMinutes(1);
            if (why == "casier") Alter(aya, life => life.recordUntilDay = aya.World.Clock.Day + 5);
            if (why == "recherché") SetWanted(aya, 1);
            if (why == "bloqué") BlockWave(aya);
            long before = aya.World.Wave.Total;
            Run(aya);
            Assert.That(LastNotice(aya), Does.Contain(told));
            Assert.That((aya.World.Wave.Total, aya.Player.Account.Stake), Is.EqualTo((before, (Stake)null)));
            if (why != "loin") Assert.That(LastView(aya).RunProblem, Does.Contain(told), "l'écran le dit avant");
            Assert.That(LastView(aya).Candidates, Is.Empty);
            if (why != "récent") return;
            aya.Player.Account.HomeSince = now.AddDays(-7);
            Run(aya);
            Assert.That(LastView(aya).IsCandidate, "sept jours pile");
        }

        [TestCase("")]
        [TestCase("lampes")]
        [TestCase("lampes|marche")]
        [TestCase("lampes|lampes|marche")]
        [TestCase("lampes|marche|villa")]
        [TestCase("lampes|marche|arbres|budget")]
        [TestCase("Votez pour moi")]
        public void Candidate_NeedsThreeRealPromises(string promises)
        {
            Phone aya = Citizen("Aya", Civic.Deposit);
            SkipTo(EntryDay, aya);
            long before = aya.World.Wave.Total;
            Run(aya, promises);
            Assert.That(LastNotice(aya), Does.Contain("promesses différentes"));
            Assert.That((LastView(aya).Candidates.Count, aya.World.Wave.Total), Is.EqualTo((0, before)));
            Run(aya);
            Assert.That(LastView(aya).IsCandidate, "la caution pile suffit");
        }

        [Test]
        public void Candidates_AreEightAtMost()
        {
            Phone[] all = Enumerable.Range(0, 9).Select(i => Citizen("Voisin" + (char)('A' + i), 5000000)).ToArray();
            SkipTo(EntryDay, all);
            foreach (Phone phone in all) Run(phone);
            Phone late = all[8];
            Assert.That(LastNotice(late), Does.Contain("Déjà 8 candidats"));
            Assert.That((LastView(late).Candidates.Count, late.Player.Account.Stake), Is.EqualTo((8, (Stake)null)));
            Do(all[0], ActionKind.QuitRace);
            Run(late);
            Assert.That(LastView(late).IsCandidate, "une place s'est libérée");
        }

        [Test]
        public void Mayor_HoldsOneMandateAtATime_ButMayRunAgain()
        {
            Phone aya = Citizen("Aya", 9000000);
            Elect(aya);
            SkipTo(Day(5, 24), aya);
            // Il déménage et se présente ailleurs avant que la mairie ne s'en aperçoive.
            Assert.That(Look(aya).RunProblem, Is.Empty, "se représenter chez soi est permis");
            Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.GoOut);
            ToDesk(aya);
            Assert.That(LastView(aya).CommuneId, Is.EqualTo("abobo"));
            LiveHereSince(aya, 30);
            Run(aya);
            Assert.That(LastNotice(aya), Does.Contain("Un seul mandat"));
            Assert.That(aya.Player.Account.Stake, Is.Null);
        }

        [TestCase("trop tôt", "On vote le 30/04")]
        [TestCase("loin", "accueil")]
        [TestCase("ailleurs", "Il faut habiter")]
        [TestCase("arrivé hier", "encore 6")]
        [TestCase("compte récent", "Ton compte doit avoir 7 jours")]
        [TestCase("inconnu", "n'est plus en course")]
        public void Vote_IsRefused(string why, string told)
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi");
            SkipTo(EntryDay, aya, koffi);
            Run(aya);
            SkipTo(why == "trop tôt" ? Day(4, 29, 23.99) : VoteDay, aya, koffi);
            if (why == "loin") StandAt(koffi, place => place.Use == PlaceUse.LeaveWork);
            if (why == "ailleurs") Do(koffi, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            if (why == "arrivé hier") koffi.Player.Account.HomeSince = now.AddDays(-1);
            if (why == "compte récent") koffi.Player.Account.CreatedAt = now.AddDays(-6);
            Do(koffi, ActionKind.VoteMayor, why == "inconnu" ? koffi.Id : aya.Id);
            Assert.That(LastNotice(koffi), Does.Contain(told));
            Assert.That(LastView(koffi).HasVoted, Is.False);
            SkipTo(VoteDay.AddHours(1), aya, koffi);
            SkipTo(FirstOfMay, aya, koffi);
            Assert.That(Look(aya).Candidates.Single().Votes, Is.Zero);
        }

        /// <summary>Bloquer quelqu'un ne change ni le vote ni les cautions, et un compte La Vague bloqué reçoit quand même la sienne.</summary>
        [Test]
        public void BlockedCandidate_StaysInTheRace_AndGetsTheDepositBack()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi");
            SkipTo(EntryDay, aya, koffi);
            Run(aya);
            Do(koffi, ActionKind.Block, aya.Id);
            SkipTo(VoteDay, aya, koffi);
            Assert.That(Look(koffi).Candidates, Has.Count.EqualTo(1));
            Vote(koffi, aya);
            Assert.That(LastView(koffi).HasVoted);
            BlockWave(aya);
            SkipTo(FirstOfMay, aya, koffi);
            Assert.That(aya.World.Wave.IsBlocked);
            Assert.That((Look(aya).IsMayor, Refunds(aya)), Is.EqualTo((true, 1)));
        }

        // ---------------------------------------------------------------- Voix secrètes

        [Test]
        public void Votes_StaySecret()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi", 5000000), awa = Citizen("Awa"), yao = Citizen("Yao");
            Phone[] all = { aya, koffi, awa, yao };
            foreach (DateTime date in new[] { EntryDay, CampaignDay, VoteDay })
            {
                SkipTo(date, all);
                if (date == EntryDay)
                {
                    Run(aya);
                    Run(koffi);
                }
                Assert.That(Look(yao).Candidates.Select(one => one.Votes), Is.EqualTo(new[] { -1, -1 }));
            }
            byte[] Seen(Phone phone)
            {
                Look(phone);
                return phone.Packets.Last(packet => packet[0] == (byte)ServerMessage.Civic);
            }
            Phone[] others = { aya, koffi, yao };
            byte[][] before = others.Select(Seen).ToArray();
            foreach (Phone phone in others) phone.Packets.Clear();
            Vote(awa, koffi);
            foreach (Phone phone in others) Assert.That(phone.Packets, Is.Empty, "personne n'apprend qu'elle a voté");
            Assert.That(others.Select(Seen).ToArray(), Is.EqualTo(before), "ni les voix, ni leur nombre");
            Assert.That(LastView(awa).Candidates.Select(one => one.Votes), Is.EqualTo(new[] { -1, -1 }), "même celle qui a voté");
            JsonNode hall = JsonNode.Parse(File.ReadAllText(CivicFile))["Halls"]["yopougon"];
            Assert.That(hall["Race"].ToJsonString(), Does.Not.Contain(awa.Id), "le disque ne dit pas pour qui");
            JsonObject account = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "comptes", awa.Id + ".json"))).AsObject();
            Assert.That(account.Remove("Met"), "les joueurs croisés, Koffi compris");
            Assert.That(account.ToJsonString(), Does.Not.Contain(koffi.Id));

            SkipTo(FirstOfMay, all);
            CivicView result = Look(yao);
            Assert.That(result.Candidates.Select(one => one.Votes), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(System.Text.Encoding.UTF8.GetString(Seen(yao)), Does.Not.Contain(awa.Id));
            SkipTo(Day(5, 24), all);
            Assert.That(Look(yao).Candidates, Is.Empty, "une nouvelle course commence");
        }

        // ---------------------------------------------------------------- Deux villes, anciens comptes

        [Test]
        public void Towns_HaveSeparateTownHalls()
        {
            OpenTowns();
            Phone aya = JoinAdult("Aya"), ines = JoinYoung("Inès");
            foreach (Phone phone in new[] { aya, ines })
            {
                Equip(phone);
                phone.World.Wave.ReceivePot(5000000, "Test");
                ToDesk(phone, phone == ines ? youth : null);
                LiveHereSince(phone, 30);
            }
            void Go(DateTime date)
            {
                now = date;
                foreach (Phone phone in new[] { aya, ines }) Alter(phone, life => life.totalMinutes = SharedTime.At(now));
                TickBoth(0);
            }
            Go(EntryDay);
            Run(aya);
            Assert.That((Look(aya).Candidates.Count, Look(ines, youth).Candidates.Count), Is.EqualTo((1, 0)));
            Do(ines, ActionKind.RunForMayor, "budget|fetes|ecoute", on: youth);
            Assert.That(LastView(ines).Candidates.Single().Name, Is.EqualTo("Inès"), "elle a la sienne");
            Assert.That(Look(aya).Candidates.Single().Name, Is.EqualTo("Aya"));
            Go(VoteDay);
            Do(ines, ActionKind.VoteMayor, aya.Id, on: youth);
            Assert.That(LastView(ines).HasVoted, Is.False);
            Vote(aya, aya);
            Go(FirstOfMay);
            Assert.That((Look(aya).MayorId, Look(ines, youth).MayorId), Is.EqualTo((aya.Id, "")));
            Do(aya, ActionKind.SetTax, "", 10);
            Do(aya, ActionKind.OrderWork, "marche");
            TickBoth();
            Assert.That((Look(aya).Tax, Look(ines, youth).Tax), Is.EqualTo(((byte)10, (byte)5)));
            Assert.That(LastView(aya).Works & 4, Is.Not.Zero, LastNotice(aya));
            TickBoth(6);
            Assert.That(File.ReadAllText(CivicFile), Does.Contain(aya.Id).And.Not.Contain(ines.Id));
            Assert.That(File.ReadAllText(Path.Combine(folder, "jeunes", "mairies.json")), Does.Contain(ines.Id).And.Not.Contain(aya.Id));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Candidate_WhoChangesTown_LeavesTheRaceBehind(bool isEarly)
        {
            Phone aya = Citizen("Aya", 5000000);
            SkipTo(EntryDay, aya);
            Run(aya);
            if (!isEarly) SkipTo(CampaignDay, aya);
            OpenTowns();
            Phone back = Join("", aya.Token);
            Phone young = Answer(back, BornYearsAgo(15), false);
            Assert.That((Refunds(young), young.Player.Account.Stake), Is.EqualTo((isEarly ? 1 : 0, (Stake)null)));
            Wait(6);
            JsonNode hall = JsonNode.Parse(File.ReadAllText(CivicFile))["Halls"]["yopougon"];
            Assert.That(hall["Race"].AsArray(), Is.Empty);
            Assert.That((now - young.Player.Account.HomeSince).TotalMinutes, Is.LessThan(5), "là-bas, elle est nouvelle");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OldAccount_WithoutArrivalDate_CountsFromItsCreation(bool isOld)
        {
            Phone aya = Citizen("Aya", 5000000);
            SkipTo(EntryDay, aya);
            aya.Player.Account.CreatedAt = now.AddDays(isOld ? -20 : -2);
            server.SaveAll();
            string file = Path.Combine(folder, "comptes", aya.Id + ".json");
            JsonObject saved = JsonNode.Parse(File.ReadAllText(file)).AsObject();
            foreach (string name in new[] { "HomeCommune", "HomeSince", "Stake" }) Assert.That(saved.Remove(name), name);
            File.WriteAllText(file, saved.ToJsonString());
            Restart(aya);
            Assert.That(aya.Player.Account.HomeSince, Is.EqualTo(aya.Player.Account.CreatedAt));
            Run(aya);
            Assert.That(LastView(aya).IsCandidate, Is.EqualTo(isOld), LastNotice(aya));
        }

        // ---------------------------------------------------------------- Taxe et budget

        [Test]
        public void Tax_IsSetByTheMayor_OncePerRealDay()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi");
            Elect(aya, koffi);
            Do(koffi, ActionKind.SetTax, "", 8);
            Assert.That(LastNotice(koffi), Does.Contain("Seul le maire"));
            foreach (int wrong in new[] { 1, 11, 0, -5, 256 + 5, int.MinValue, int.MaxValue, 5 })
            {
                Do(aya, ActionKind.SetTax, "", wrong);
                Assert.That((LastView(aya).Tax, LastView(aya).TaxProblem), Is.EqualTo(((byte)5, "")), $"{wrong}");
            }
            Do(aya, ActionKind.SetTax, "", 10);
            Assert.That(LastView(aya).Tax, Is.EqualTo(10));
            Restart(aya, koffi);
            Do(aya, ActionKind.SetTax, "", 2);
            Assert.That(LastNotice(aya), Does.Contain("Une seule fois par jour"));
            Assert.That((LastView(aya).Tax, LastView(aya).TaxProblem.Length > 0, Look(koffi).TaxProblem), Is.EqualTo(((byte)10, true, "")));
            SkipTo(Day(5, 2, 0), aya, koffi);
            Assert.That(Look(aya).TaxProblem, Is.Empty, "à minuit");
            Do(aya, ActionKind.SetTax, "", 2);
            Assert.That(Look(koffi).Tax, Is.EqualTo(2));
        }

        /// <summary>Le même commerce, les mêmes journées, à deux taux : ce que l'un perd, la commune le gagne.</summary>
        [TestCase(10)]
        [TestCase(2)]
        [TestCase(7)]
        public void Tax_TakesFromTheOwner_ExactlyWhatTheTownReceives(int tax)
        {
            (long Owner, long Town) Live(int rate, int seed)
            {
                var life = new World(Abidjan.City, "Patron", 1).Save();
                life.hasBusinesses = true;
                life.businesses.Add(new Business { kindId = "lavage", communeId = "yopougon", option = 1, stock = 3, visitDay = new GameClock(life.totalMinutes).Day });
                World world = World.Load(Abidjan.City, life, seed);
                long town = 0;
                world.Businesses.TaxOf = commune => commune == "yopougon" ? rate : -1;
                world.Businesses.OnTaxed = (commune, amount) => town += amount;
                world.AdvanceTo(world.Clock.TotalMinutes + GameClock.MinutesPerDay, false);
                return (world.Businesses.Owned[0].totalProfit, town);
            }
            var wrong = new List<string>();
            for (int seed = 1; seed <= 20; seed++)
            {
                (long owner, long town) = Live(tax, seed);
                (long usualOwner, long usualTown) = Live(Civic.UsualTax, seed);
                Assert.That(usualOwner, Is.GreaterThan(0));
                Assert.That(usualTown, Is.GreaterThan(0));
                if (usualOwner - owner != town - usualTown) wrong.Add($"patron {usualOwner - owner} F, commune {town - usualTown} F");
            }
            Assert.That(wrong, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Tax_IsPaidByARealBusiness_OnlineOrNot(bool isOnline)
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi", 30000000);
            Elect(aya, koffi);
            Do(aya, ActionKind.SetTax, "", 10);
            Wait(5);
            StandAt(koffi, place => place.Use == PlaceUse.LeaveWork);
            Do(koffi, ActionKind.LeaveWork);
            Do(koffi, ActionKind.BuyBusiness, "lavage yopougon");
            Assert.That(koffi.World.Businesses.Owned, Has.Count.EqualTo(1), LastNotice(koffi));
            int TaxIn() => Look(aya).Ledger.Where(line => line.Text == TaxLine).Sum(line => line.Amount);
            int budget = Look(aya).Budget;
            Assert.That(TaxIn(), Is.Zero);
            if (!isOnline) Quit(koffi);
            for (int i = 0; i < 8; i++)
            {
                foreach (Phone phone in new[] { aya, koffi })
                    if (phone.World != null) phone.World.Player.Needs[NeedType.Hunger] = 100f;
                Wait(900);
            }
            Wait(1);
            Assert.That(TaxIn() > 0, Is.EqualTo(isOnline), "hors ligne, la taxe arrive quand sa vie se rattrape");
            if (!isOnline) Assert.That(Join("", koffi.Token).Player, Is.Not.Null);
            Wait(1);
            Business wash = server.FindByToken(koffi.Token).World.Businesses.Find("lavage");
            int days = Business.StockGiven - wash.stock;
            Assert.That(days, Is.EqualTo(2));
            // Le patron touche 95 % du bénéfice affiché à 5 %, la commune 10 %.
            double due = wash.totalProfit / 0.95 * 0.10;
            Assert.That(TaxIn(), Is.EqualTo(due).Within(1.2 * days), "au franc près, chaque jour");
            Assert.That(LastView(aya).Budget - budget, Is.EqualTo(TaxIn()));
            Assert.That(LastView(aya).Ledger.Count(line => line.Text == TaxLine), Is.EqualTo(1), "une ligne par jour réel");

            // Relancer et revenir ne taxe pas deux fois les mêmes journées.
            int paid = TaxIn();
            server.SaveAll();
            Wait(6);
            server.SaveAll();
            Restart(aya);
            Join("", koffi.Token);
            Assert.That(TaxIn(), Is.EqualTo(paid));
        }

        /// <summary>Coupure juste après la fermeture d'une journée : avant ou après l'écriture du compte du patron, la commune reçoit sa taxe une fois.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void Tax_IsReceivedOnce_WhenTheServerIsCut(bool isOwnerSaved)
        {
            Phone aya = Citizen("Aya"), koffi = Citizen("Koffi", 30000000);
            Wait(5);
            StandAt(koffi, place => place.Use == PlaceUse.LeaveWork);
            Do(koffi, ActionKind.LeaveWork);
            Do(koffi, ActionKind.BuyBusiness, "lavage yopougon");
            Assert.That(koffi.World.Businesses.Owned, Has.Count.EqualTo(1), LastNotice(koffi));
            server.SaveAll();
            int stock = koffi.World.Businesses.Find("lavage").stock;
            for (int i = 0; i < 400 && koffi.World.Businesses.Find("lavage").stock == stock; i++) Wait(10);
            Assert.That(koffi.World.Businesses.Find("lavage").stock, Is.EqualTo(stock - 1));
            if (isOwnerSaved) server.SaveAll();
            else Wait(6);
            Restart(aya);
            koffi = Join("", koffi.Token);
            Wait(1);
            Business wash = koffi.World.Businesses.Find("lavage");
            Assert.That(wash.stock, Is.EqualTo(stock - 1), "une seule journée est passée");
            int received = Look(aya).Ledger.Where(line => line.Text == TaxLine).Sum(line => line.Amount);
            Assert.That(received, Is.EqualTo(wash.totalProfit * 0.05).Within(1.2));
        }

        [Test]
        public void Budget_NeverReachesAPlayer()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi");
            Elect(aya, koffi);
            long before = Wealth(aya.World);
            int budget = LastView(aya).Budget;
            Assert.That(budget, Is.GreaterThan(1000000));
            foreach (ActionKind kind in new[] { ActionKind.SeeCivic, ActionKind.RunForMayor, ActionKind.QuitRace, ActionKind.VoteMayor, ActionKind.SetTax, ActionKind.OrderWork, ActionKind.VoteRecall })
                foreach (int value in new[] { 0, -1, int.MinValue, int.MaxValue })
                    foreach (string text in new[] { "", aya.Id, "budget", "yopougon", "MARCHE", new string('|', 50) }) Do(aya, kind, text, value);
            Assert.That((Look(aya).Budget, Wealth(aya.World)), Is.EqualTo((budget, before)), "rien de forgé ne passe");
            Do(aya, ActionKind.OrderWork, "marche");
            Assert.That((LastView(aya).Budget, Wealth(aya.World)), Is.EqualTo((budget - 800000, before)));
            Assert.That((LastView(aya).Ledger[0].Text, LastView(aya).Ledger[0].Amount), Is.EqualTo(("Travaux : Marché", -800000)), "chacun peut le lire");
            Assert.That(Look(koffi).Ledger[0].Amount, Is.EqualTo(-800000));
        }

        [Test]
        public void Grant_ComesOncePerRealDay_EvenAfterAStop()
        {
            Phone aya = Citizen("Aya", 5000000);
            Elect(aya);
            int budget = Look(aya).Budget;
            for (int i = 0; i < 3; i++) Wait(1);
            Restart(aya);
            Wait(1);
            Assert.That(Look(aya).Budget, Is.EqualTo(budget));
            MoveClock(Day(5, 4, 1), aya);
            Restart(aya);
            Wait(1);
            Assert.That(Look(aya).Budget, Is.EqualTo(budget + 3 * Civic.DailyGrant));
            Assert.That(LastView(aya).Ledger.Count, Is.LessThanOrEqualTo(Civic.LedgerSize));
        }

        // ---------------------------------------------------------------- Travaux

        [Test]
        public void Works_ArePaidOnce_LastSevenDays_AndComeBackAfterACut()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi");
            Elect(aya, koffi);
            int budget = LastView(aya).Budget;
            Do(koffi, ActionKind.OrderWork, "marche");
            Assert.That(LastNotice(koffi), Does.Contain("Seul le maire"));
            Do(aya, ActionKind.OrderWork, "marche");
            Do(aya, ActionKind.OrderWork, "marche", number: aya.Actions);
            Do(aya, ActionKind.OrderWork, "marche");
            Assert.That(LastNotice(aya), Does.Contain("déjà en cours"));
            Assert.That(LastView(aya).Budget, Is.EqualTo(budget - 800000));
            Do(aya, ActionKind.OrderWork, "lampes");
            Assert.That(LastNotice(aya), Does.Contain("dans le budget de la commune"));
            DateTime end = now.AddDays(7);
            Assert.That(LastView(aya).WorksEnd[2], Is.EqualTo(new DateTimeOffset(end).ToUnixTimeMilliseconds()));

            byte Shown(Phone phone) => phone.All(ServerMessage.Works).Last().Byte();
            StandAt(koffi, place => place.Use == PlaceUse.LeaveWork);
            Do(koffi, ActionKind.LeaveWork);
            Wait(1);
            Assert.That(Shown(koffi) & 4, Is.Not.Zero);
            foreach (bool isRestarted in new[] { false, true })
            {
                if (isRestarted) server = NewServer();
                else server.Disconnect(koffi.Player, koffi);
                koffi = JoinStreet("", koffi.Token);
                Wait(1);
                Assert.That(Shown(koffi) & 4, Is.Not.Zero, "renvoyés à la reconnexion");
            }
            aya = JoinStreet("", aya.Token);
            ToDesk(aya);
            Assert.That(LastView(aya).Budget, Is.EqualTo(budget - 800000));
            SkipTo(end.AddSeconds(-1), aya, koffi);
            Assert.That(Shown(koffi) & 4, Is.Not.Zero);
            SkipTo(end, aya, koffi);
            Assert.That((Shown(koffi) & 4, Look(aya).Works & 4, LastView(aya).WorksEnd[2]), Is.EqualTo((0, 0, 0L)));
            Assert.That(LastView(aya).IsMayor, "présent, il garde sa place");
        }

        [Test]
        public void Market_TakesFivePercentOff_AsShown([Values] bool isRunning, [Values] bool withWave)
        {
            if (isRunning) StartWorkNow("marche");
            (Phone aya, Phone koffi) = SitTogether();
            Equip(aya, deposit: 100000);
            Wait(1);
            byte works = aya.All(ServerMessage.Works).Last().Byte();
            Assert.That((works & 4) != 0, Is.EqualTo(isRunning));
            int Paid(ActionKind kind, string dish)
            {
                Wait(7);
                int before = withWave ? aya.World.Wave.Balance : aya.World.Money;
                Do(aya, kind, dish, withWave ? 1 : 0);
                return before - (withWave ? aya.World.Wave.Balance : aya.World.Money);
            }
            foreach (Dish dish in Dish.All)
            {
                int paid = Paid(ActionKind.OrderDish, dish.Id);
                Assert.That(paid, Is.EqualTo(isRunning ? dish.Price * 95 / 100 : dish.Price), dish.Id);
                Assert.That(paid, Is.EqualTo(CivicWork.DishPrice(dish.Price, works)), "le prix affiché");
            }
            int guest = koffi.World.Money;
            Assert.That(Paid(ActionKind.TreatTable, "bissap"), Is.EqualTo(CivicWork.DishPrice(500, works)));
            Assert.That(koffi.World.Money, Is.EqualTo(guest));
        }

        /// <summary>Le téléphone affiche la remise d'après les derniers travaux reçus dans la rue, et le plein prix chez soi (PhoneMeals.FoodPrice).</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void Market_DeliveredMeal_CostsWhatThePhoneShows(bool isHome)
        {
            StartWorkNow("marche");
            Phone aya = Equip(JoinStreet("Aya"));
            Wait(1);
            if (isHome) Do(aya, ActionKind.GoHome);
            Wait(2);
            byte works = aya.All(ServerMessage.Works).Last().Byte();
            Assert.That(works & 4, Is.Not.Zero);
            Kitchen kitchen = Kitchen.Of("yopougon")[0];
            int full = Kitchen.PriceOf(kitchen.Menu.Take(2)), shown = CivicWork.DishPrice(full, works);
            Do(aya, ActionKind.OrderMeal, MealAt(kitchen));
            Assert.That(TripOf(aya).Food, Is.EqualTo(shown));
            int before = 0;
            WaitFor(() =>
            {
                if (TripOf(aya).Phase == TripPhase.Rating) return true;
                before = aya.World.Money;
                return false;
            }, 320, "le plat arrive");
            Assert.That(before - aya.World.Money, Is.EqualTo(TripOf(aya).Total));
        }

        // ---------------------------------------------------------------- Le maire s'en va

        [Test]
        public void Mayor_AwayForFiveDays_LosesThePlace()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi");
            Elect(aya, koffi);
            Do(aya, ActionKind.SetTax, "", 10);
            Quit(aya);
            DateTime left = now;
            SkipTo(left.AddDays(4.9), aya, koffi);
            Assert.That(Look(koffi).MayorId, Is.EqualTo(aya.Id));
            ComeBack(aya);
            Wait(1);
            Quit(aya);
            SkipTo(left.AddDays(5.1), aya, koffi);
            Assert.That(Look(koffi).MayorId, Is.EqualTo(aya.Id), "être passé remet le compte à zéro");
            SkipTo(left.AddDays(9.95), aya, koffi);
            Assert.That((Look(koffi).MayorId, LastView(koffi).Tax), Is.EqualTo(("", (byte)Civic.UsualTax)));
            for (int i = 0; i < 2; i++)
            {
                ComeBack(aya);
                Assert.That(LastView(aya).IsMayor, Is.False);
                Assert.That(Notices(aya, "jours d'absence"), Is.EqualTo(i == 0 ? 1 : 0));
                server.Disconnect(aya.Player, aya);
                Wait(50);
            }
        }

        /// <summary>Aya est élue devant Koffi, puis ne revient plus : Koffi prend la place, sauf s'il a déménagé, et pas après un départ demandé par les habitants.</summary>
        [TestCase("absence")]
        [TestCase("déménagement")]
        [TestCase("renvoi")]
        public void Mayor_WhoLeaves_IsReplacedByTheNextOne(string how)
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi", 5000000);
            Phone[] others = Citizens(5), all = others.Append(aya).Append(koffi).ToArray();
            SkipTo(EntryDay, all);
            Run(aya);
            Run(koffi);
            SkipTo(VoteDay, all);
            for (int i = 0; i < 5; i++) Vote(others[i], i < 3 ? aya : koffi);
            SkipTo(FirstOfMay.AddHours(1), all);
            Assert.That(Look(koffi).MayorId, Is.EqualTo(aya.Id));
            if (how == "renvoi") foreach (Phone phone in others) Do(phone, ActionKind.VoteRecall);
            else
            {
                Quit(aya);
                if (how == "déménagement") Do(koffi, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
                SkipTo(FirstOfMay.AddDays(5.2), all);
            }
            Assert.That(Look(others[0]).MayorId, Is.EqualTo(how == "absence" ? koffi.Id : ""));
            if (how != "absence") return;
            Assert.That(Notices(koffi, "c'est toi le maire"), Is.EqualTo(1));
            Wait(6);
            Restart(others[0]);
            Assert.That(Look(others[0]).MayorId, Is.EqualTo(koffi.Id), "écrit avant d'être annoncé");
            SkipTo(FirstOfMay.AddDays(10.5), others[0]);
            Assert.That(Look(others[0]).MayorId, Is.Empty, "Aya est déjà partie une fois : elle ne revient pas");
        }

        [Test]
        public void Mayor_IsNotAway_WhileTheServerIsStopped()
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi");
            Elect(aya, koffi);
            Wait(6);
            MoveClock(Day(5, 12), aya, koffi);
            server = NewServer();
            ComeBack(koffi);
            Wait(1);
            Assert.That(Look(koffi).MayorId, Is.EqualTo(aya.Id), "onze jours d'arrêt");
            aya.Player.Account = server.FindByToken(aya.Token);
            SkipTo(Day(5, 17, 13), aya, koffi);
            Assert.That(Look(koffi).MayorId, Is.Empty, "puis cinq jours sans venir");
        }

        [TestCase(5, true)]
        [TestCase(6, false)]
        public void Election_IsCountedOnce_WhenTheServerSleepsOverTheFirst(int month, bool hasMayor)
        {
            Phone aya = Citizen("Aya", 5000000);
            SkipTo(EntryDay, aya);
            Run(aya);
            SkipTo(VoteDay, aya);
            Vote(aya, aya);
            MoveClock(Day(month, 3), aya);
            for (int i = 0; i < 2; i++)
            {
                Restart(aya);
                Wait(6);
                Assert.That(Look(aya).IsMayor, Is.EqualTo(hasMayor), "un mandat dure un mois");
                Assert.That((Refunds(aya), aya.Player.Account.Stake), Is.EqualTo((1, (Stake)null)));
                server.SaveAll();
            }
        }

        [TestCase("prison")]
        [TestCase("déménagement")]
        public void Mayor_LosesThePlace_AtOnce(string why)
        {
            Phone aya = Citizen("Aya", 5000000), koffi = Citizen("Koffi");
            Elect(aya, koffi);
            if (why == "prison") Jail(aya);
            else Do(aya, ActionKind.MoveHome, "abobo", (int)HousingType.Studio);
            Wait(1);
            Assert.That(Look(koffi).MayorId, Is.Empty);
            Assert.That(Notices(aya, "Tu n'es plus maire de Yopougon"), Is.EqualTo(1));
            Restart(koffi);
            Assert.That(LastView(koffi).MayorId, Is.Empty);
        }

        [Test]
        public void Recall_NeedsFiveResidents_EachOnce_AndNeverTheGameMayor()
        {
            Phone aya = Citizen("Aya", 5000000);
            Phone[] others = Citizens(6), all = others.Append(aya).ToArray();
            Do(others[0], ActionKind.VoteRecall);
            Assert.That(LastNotice(others[0]), Does.Contain("n'a pas été élu"));
            Assert.That(LastView(others[0]).RecallVotes, Is.Zero);
            Elect(aya, others);
            Do(aya, ActionKind.VoteRecall);
            Assert.That(LastNotice(aya), Does.Contain("C'est toi le maire"));
            others[5].Player.Account.HomeSince = now.AddDays(-1);
            Do(others[5], ActionKind.VoteRecall);
            Assert.That(LastNotice(others[5]), Does.Contain("Il faut habiter ici"));

            for (int i = 0; i < 4; i++) Do(others[i], ActionKind.VoteRecall);
            Restart(all);
            Do(others[0], ActionKind.VoteRecall);
            Assert.That(LastNotice(others[0]), Does.Contain("déjà demandé"));
            CivicView view = Look(others[0]);
            Assert.That((view.RecallVotes, view.RecallNeeded, view.HasAskedRecall, view.MayorId), Is.EqualTo((4, 5, true, aya.Id)));
            Assert.That(System.Text.Encoding.UTF8.GetString(aya.Packets.Last(packet => packet[0] == (byte)ServerMessage.Civic)), Does.Not.Contain(others[1].Id));
            Do(others[4], ActionKind.VoteRecall);
            Assert.That((LastView(others[4]).MayorId, LastView(others[4]).RecallVotes), Is.EqualTo(("", 0)));
            Assert.That(Notices(aya, "les habitants ont demandé ton départ"), Is.EqualTo(1));
        }

        [Test]
        public void Recall_NeedsHalfOfTheVoters_WhenTheyWereMany()
        {
            Phone aya = Citizen("Aya", 5000000);
            Phone[] others = Citizens(11), all = others.Append(aya).ToArray();
            SkipTo(EntryDay, all);
            Run(aya);
            SkipTo(VoteDay, all);
            foreach (Phone phone in all.Take(11)) Vote(phone, aya);
            SkipTo(FirstOfMay, all);
            Assert.That(Look(aya).RecallNeeded, Is.EqualTo(6), "la moitié de onze, arrondie au-dessus");
            for (int i = 0; i < 6; i++)
            {
                Assert.That(Look(aya).IsMayor);
                Do(others[i], ActionKind.VoteRecall);
            }
            Assert.That(Look(aya).IsMayor, Is.False);
        }
    }
}
