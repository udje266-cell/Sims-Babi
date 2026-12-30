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

        /// <summary>Un disque qui lâche après ce nombre d'écritures, comptes et mairies ensemble.</summary>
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
                    MoveClock(FirstOfMay, all);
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
    }
}
