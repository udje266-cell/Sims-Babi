using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les événements de la ville : mairie, billets, sécurité, pannes et triche ; puis le service du pompier.</summary>
    public partial class ServerTests
    {
        const string Soiree = "Soirée zouglou", EventPermit = "Droits d'événement", EventTickets = "Billets d'événements";

        // ---------------------------------------------------------------- Aides

        static FestivalState FestivalBook(GameServer on) => (FestivalState)HiddenOf(on, "FestivalsNow");
        PlannedFestival OnlyFestival => FestivalBook(server).Festivals.Single();
        static int CityGot(TownHall hall, string line) => hall.Ledger.Where(one => one.Text == line).Sum(one => one.Amount);

        static List<Festival> FestivalsSeen(Phone phone)
        {
            List<PacketReader> packets = phone.All(ServerMessage.Festivals);
            if (packets.Count == 0) return null;
            PacketReader packet = packets.Last();
            return Enumerable.Range(0, packet.Byte()).Select(_ => Festival.Read(packet)).ToList();
        }

        List<Festival> AskList(Phone phone, GameServer on = null)
        {
            Do(phone, ActionKind.AskFestivals, on: on);
            return FestivalsSeen(phone);
        }

        void Plan(Phone host, string kind = "concert", int guards = 0, int notice = 10, int price = 5000, string partner = "", string title = Soiree) =>
            Do(host, ActionKind.PlanFestival, $"{kind}|{guards}|{notice}|{partner}|{title}", price);

        Phone Organizer(string kind = "concert", int guards = 0, int price = 5000, string name = "Aya", int notice = 10)
        {
            Phone host = Backer(name);
            Plan(host, kind, guards, notice, price);
            Assert.That(FestivalBook(server).Festivals.Any(one => one.Event.HostId == host.Id), LastNotice(host));
            return host;
        }

        void Buy(Phone phone, int price = 5000, string id = null) => Do(phone, ActionKind.BuyTicket, $"{id ?? OnlyFestival.Event.Id}|{price}");

        /// <summary>Avance d'un seul coup jusqu'à cette heure du serveur.</summary>
        void JumpTo(long time, params Phone[] fed)
        {
            Feed(fed);
            now = DateTimeOffset.FromUnixTimeMilliseconds(time).UtcDateTime;
            server.Tick();
            Feed(fed);
        }

        void ToStage(params Phone[] phones)
        {
            foreach (Phone phone in phones)
            {
                if (Workplace.Inside(phone.Player.District?.Commune.Id ?? "") != null) ToStreet(phone);
                phone.Player.Walk = Walk.Standing(Festival.PlaceIn("yopougon"), Clock);
            }
        }

        /// <summary>Après la fin : versements, puis part de la commune.</summary>
        void LetSettle()
        {
            for (int i = 0; i < 4; i++) Wait(1.1);
        }

        void FestivalRefuses(Phone phone, ActionKind kind, string text, int value, string told)
        {
            string Picture() => string.Join(";", FestivalBook(server).Festivals.Select(one => $"{one.Event.Id} {one.Tickets.Count}")) + " " + FestivalBook(server).Payouts.Count + " " + FirmHall.Budget;
            string before = Picture();
            (long, int) money = (phone.World.Wave.Total, phone.World.Money);
            Do(phone, kind, text, value);
            Assert.That(Told(phone), Does.Contain(told), $"{kind} « {text} » {value}");
            Assert.That(((phone.World.Wave.Total, phone.World.Money), Picture()), Is.EqualTo((money, before)), $"{kind} « {text} » {value}");
        }

        // ---------------------------------------------------------------- Lieu et sécurité

        [TestCaseSource(nameof(CommuneIds))]
        public void Festival_Place_IsWideFreeAndReachable(string communeId)
        {
            StreetMap street = StreetMap.Of(communeId);
            MapPoint place = Festival.PlaceIn(communeId);
            TestContext.Out.WriteLine($"lieu {communeId} {place.X} {place.Y}, à {StreetMap.Distance(place, street.Spawn):0} m de l'arrivée");
            Assert.That(street.FindPath(street.Spawn, place), Is.Not.Null);
            for (int dx = -3; dx <= 3; dx++)
                for (int dy = -3; dy <= 3; dy++)
                {
                    if (dx * dx + dy * dy > 9) continue;
                    var near = new MapPoint(place.X + dx, place.Y + dy);
                    Assert.That(street.IsFree(near) && street.GroundAt(near.X, near.Y) != Ground.Tarmac, $"{place.X} {place.Y} : {dx} {dy}");
                }
            Assert.That(street.Places.Min(door => StreetMap.Distance(door.Entrance, place)), Is.GreaterThan(3f), "pas devant une porte");
        }

        [Test]
        public void Festival_GuardsNeeded_FollowTheCrowd()
        {
            foreach ((int guests, int guards) in new[] { (0, 0), (9, 0), (10, 1), (11, 2), (20, 2), (21, 3), (60, 3) }) Assert.That(Festival.GuardsNeeded(guests), Is.EqualTo(guards), $"{guests}");
            for (int guards = 0; guards < Festival.MaxGuards; guards++)
            {
                Assert.That(Festival.GuardsNeeded(Festival.MostGuests(guards)), Is.LessThanOrEqualTo(guards));
                Assert.That(Festival.GuardsNeeded(Festival.MostGuests(guards) + 1), Is.GreaterThan(guards));
            }
        }

        // ---------------------------------------------------------------- Organiser

        [Test]
        public void Festival_IsPaidOnce_AndThePermitGoesToTheCity()
        {
            Phone aya = Backer("Aya");
            long before = WaveOf(aya);
            Plan(aya, guards: 2);
            Do(aya, ActionKind.PlanFestival, $"concert|2|10||{Soiree}", 5000, number: aya.Actions);
            FestivalRefuses(aya, ActionKind.PlanFestival, $"concert|2|60||{Soiree}", 5000, "déjà un événement");
            Assert.That(before - WaveOf(aya), Is.EqualTo(150000 + 25000 + 2 * Festival.GuardPay));
            LetSettle();
            Assert.That(CityGot(FirmHall, EventPermit), Is.EqualTo(25000));
            Festival one = AskList(aya).Single();
            Assert.That((one.Title, one.KindId, one.CommuneId, one.IsMine, one.HasTicket, one.Guards, one.Price), Is.EqualTo((Soiree, "concert", "yopougon", true, false, (byte)2, 5000)));
            Assert.That(one.EndsAt - one.StartsAt, Is.EqualTo(15 * 60000L));
            Assert.That((one.Place.X, one.Place.Y), Is.EqualTo((Festival.PlaceIn("yopougon").X, Festival.PlaceIn("yopougon").Y)));
            Assert.That(Heard(aya, "plus de 20 personnes"), Is.EqualTo(1), "la règle des agents est dite dès la demande");
        }

        [Test]
        public void Festival_ForgedRequests_AreRefused()
        {
            Phone aya = Backer("Aya");
            foreach (string text in new[] { "", "concert", $"concert|0|10|{Soiree}", $"banquet|0|10||{Soiree}", $"|0|10||{Soiree}", $"mariage|0|10||{Soiree}" }) FestivalRefuses(aya, ActionKind.PlanFestival, text, 0, "n'existe pas");
            foreach (string guards in new[] { "-1", "4", "x", "", "99999999999" }) FestivalRefuses(aya, ActionKind.PlanFestival, $"concert|{guards}|10||{Soiree}", 0, "agents");
            foreach (string notice in new[] { "9", "-10", "10081", "x", "99999999999" }) FestivalRefuses(aya, ActionKind.PlanFestival, $"concert|0|{notice}||{Soiree}", 0, "à l'avance");
            foreach (int price in new[] { -1, 10001, int.MinValue, int.MaxValue }) FestivalRefuses(aya, ActionKind.PlanFestival, $"concert|0|10||{Soiree}", price, "Le billet va de");
            foreach (string title in new[] { "", "ab", new string('a', 31) }) FestivalRefuses(aya, ActionKind.PlanFestival, $"concert|0|10||{title}", 0, "signes");
            foreach (string title in new[] { "Chez|Moi", "Fête\nici", "Гарба", "123" }) FestivalRefuses(aya, ActionKind.PlanFestival, $"concert|0|10||{title}", 0, "ne prend que");
            FestivalRefuses(aya, ActionKind.PlanFestival, "concert|0|10||Connard party", 0, "pas permis");
            FestivalRefuses(aya, ActionKind.PlanFestival, $"quartier|0|10||{Soiree}", 0, "Seul le maire");
        }

        [TestCase("dehors", "accueil de la mairie")]
        [TestCase("pauvre", "Il te manque 1 F")]
        [TestCase("liquide", "Il te manque")]
        [TestCase("sans compte", "compte La Vague")]
        [TestCase("bloqué", "bloqué")]
        [TestCase("recherché", "la police te cherche")]
        public void Festival_CannotBePlanned(string why, string told)
        {
            Phone aya = why == "sans compte" ? Citizen("Aya") : Backer("Aya", why == "pauvre" ? 174999 : why == "liquide" ? 1000 : 9000000);
            if (why == "dehors") ToStreet(aya);
            if (why == "liquide") Alter(aya, life => { life.money = 900000; life.dirtyMoney = 900000; });
            if (why == "bloqué") BlockWave(aya);
            if (why == "recherché") SetWanted(aya, 1);
            FestivalRefuses(aya, ActionKind.PlanFestival, $"concert|0|10||{Soiree}", 0, told);
            Assert.That(aya.Player.Account.Taxes, Is.Empty);
        }

        [Test]
        public void Festival_InPrison_NothingIsPlannedNorBought()
        {
            Phone aya = Organizer(), koffi = Backer("Koffi");
            Alter(koffi, life => life.jailUntil = life.totalMinutes + 10000);
            FestivalRefuses(koffi, ActionKind.PlanFestival, $"concert|0|60||{Soiree}", 0, "prison");
            FestivalRefuses(koffi, ActionKind.BuyTicket, OnlyFestival.Event.Id + "|5000", 0, "prison");
        }

        [Test]
        public void Festival_TwoNeverOverlap_InACommune()
        {
            Organizer();
            Phone koffi = Backer("Koffi"), awa = Backer("Awa");
            foreach (int notice in new[] { 10, 24 }) FestivalRefuses(koffi, ActionKind.PlanFestival, $"concert|0|{notice}||{Soiree}", 0, "Un autre événement");
            Plan(koffi, notice: 25);
            Assert.That(FestivalBook(server).Festivals, Has.Count.EqualTo(2), "juste après, c'est permis");
            FestivalRefuses(awa, ActionKind.PlanFestival, $"match|0|20||{Soiree}", 0, "Un autre événement");
        }

        // ---------------------------------------------------------------- Le maire

        Phone MayorOfYop(int budget)
        {
            Phone aya = Backer("Aya");
            // La subvention du jour est déjà tombée.
            Wait(1.1);
            (FirmHall.MayorId, FirmHall.MayorName, FirmHall.MayorSeen, FirmHall.Budget) = (aya.Id, "Aya", now, budget);
            return aya;
        }

        [Test]
        public void Festival_StreetParty_IsPaidByTheBudget_AndFreeForAll()
        {
            Phone aya = MayorOfYop(209999), koffi = JoinStreet("Koffi");
            long money = WaveOf(aya);
            FestivalRefuses(aya, ActionKind.PlanFestival, $"quartier|1|10||{Soiree}", 0, "Il manque 1 F dans le budget");
            FestivalRefuses(aya, ActionKind.PlanFestival, $"quartier|1|10||{Soiree}", 1, "gratuite");
            FirmHall.Budget = 500000;
            Plan(aya, "quartier", 1, price: 0);
            Assert.That((WaveOf(aya), FirmHall.Budget), Is.EqualTo((money, 500000 - 210000)), LastNotice(aya));
            FestivalRefuses(koffi, ActionKind.BuyTicket, OnlyFestival.Event.Id + "|0", 0, "libre");
            JumpTo(OnlyFestival.Event.StartsAt, aya, koffi);
            ToStage(koffi);
            koffi.World.Player.Needs[NeedType.Fun] = 30f;
            for (int i = 0; i < 60; i++) Wait(1);
            Assert.That(koffi.World.Player.Needs[NeedType.Fun], Is.InRange(33f, 37f), "sans billet, mais l'entrée est libre");
        }

        // ---------------------------------------------------------------- Mariage

        [Test]
        public void Festival_Wedding_NeedsACouple_AndChangesNothingInIt()
        {
            (Phone aya, Phone koffi) = JoinCouple();
            Phone awa = JoinStreet("Awa");
            Equip(aya);
            aya.World.Wave.ReceivePot(9000000, "Test");
            ToDesk(aya);
            Do(awa, ActionKind.TellBirth, "", Adult);
            Befriend(aya, awa);
            foreach (string partner in new[] { awa.Id, "inconnu", aya.Id }) FestivalRefuses(aya, ActionKind.PlanFestival, $"mariage|0|10|{partner}|{Soiree}", 0, "partages la vie");
            FestivalRefuses(aya, ActionKind.PlanFestival, $"mariage|0|10||{Soiree}", 0, "à deux");
            FestivalRefuses(aya, ActionKind.PlanFestival, $"mariage|0|10|{koffi.Id}|{Soiree}", 100, "gratuite");
            Plan(aya, "mariage", price: 0, partner: koffi.Id);
            Assert.That(OnlyFestival.PartnerId, Is.EqualTo(koffi.Id), LastNotice(aya));
            Assert.That(Stored(aya, koffi).Stage, Is.EqualTo(LoveStage.Couple));
            FestivalRefuses(koffi, ActionKind.BuyTicket, OnlyFestival.Event.Id + "|0", 0, "ton mariage");
            Buy(awa, 0);
            Assert.That(AskList(awa).Single().HasTicket, "une invitation gratuite, sans compte La Vague");

            // Un joueur sans droit à l'amour ne sait rien du mariage, et son refus est celui d'un événement inconnu.
            Phone ines = JoinStreet("Ines");
            Do(ines, ActionKind.TellBirth, "", BornYearsAgo(15));
            Assert.That(AskList(ines), Is.Empty);
            FestivalRefuses(ines, ActionKind.BuyTicket, OnlyFestival.Event.Id + "|0", 0, "n'est plus proposé");
            Equip(ines);
            ToDesk(ines);
            FestivalRefuses(ines, ActionKind.PlanFestival, $"mariage|0|60||{Soiree}", 0, "Cet événement n'existe pas.");
        }

        [Test]
        public void Festival_Wedding_IsToldToTheOther_WhoMayRefuse_AndEndsWithTheCouple()
        {
            (Phone aya, Phone koffi) = JoinCouple();
            Equip(aya);
            aya.World.Wave.ReceivePot(9000000, "Test");
            ToDesk(aya);
            Plan(aya, "mariage", price: 0, partner: koffi.Id);
            Assert.That(LastNotice(koffi), Does.Contain("a prévu votre mariage"));
            Assert.That(AskList(koffi).Single().IsMine);
            Do(koffi, ActionKind.CancelFestival, OnlyFestival.Event.Id);
            Assert.That(AskList(aya), Is.Empty);
            Assert.That(LastNotice(aya), Does.Contain("a annulé"));

            Plan(aya, "mariage", price: 0, partner: koffi.Id);
            Do(koffi, ActionKind.LeaveLove, aya.Id);
            Wait(5);
            Assert.That(AskList(aya), Is.Empty, "plus de couple, plus de mariage");
        }

        [Test]
        public void Festival_InTheYouthTown_HasNoWedding_AndAFixedTitle()
        {
            Phone aya = Backer("Aya");
            server.Town = Town.Youth;
            FestivalRefuses(aya, ActionKind.PlanFestival, $"mariage|0|10||{Soiree}", 0, "Cet événement n'existe pas.");
            Plan(aya, title: "Appelle-moi ce soir");
            Assert.That(OnlyFestival.Event.Title, Is.EqualTo("Concert"));
        }

        // ---------------------------------------------------------------- Billets

        [Test]
        public void Festival_Ticket_IsPaidOnce_ReturnedOnce_AndNeverForged()
        {
            Phone aya = Organizer(), koffi = Backer("Koffi");
            string id = OnlyFestival.Event.Id;
            long before = WaveOf(koffi), host = WaveOf(aya);
            foreach (string text in new[] { "", "|", "inconnu|5000" }) FestivalRefuses(koffi, ActionKind.BuyTicket, text, 0, "n'est plus proposé");
            foreach (string text in new[] { id, id + "|", id + "|4999", id + "|-5000", id + "|0", id + "|5000|1" }) FestivalRefuses(koffi, ActionKind.BuyTicket, text, 0, "prix");
            FestivalRefuses(aya, ActionKind.BuyTicket, id + "|5000", 0, "ton événement");
            FestivalRefuses(koffi, ActionKind.ReturnTicket, id, 0, "pas de billet");
            FestivalRefuses(koffi, ActionKind.CancelFestival, id, 0, "n'est plus proposé");
            Buy(koffi);
            Do(koffi, ActionKind.BuyTicket, id + "|5000", number: koffi.Actions);
            FestivalRefuses(koffi, ActionKind.BuyTicket, id + "|5000", 0, "déjà ton billet");
            Assert.That((before - WaveOf(koffi), WaveOf(aya) - host), Is.EqualTo((5000L, 0L)), "l'argent attend la fin");
            Assert.That((AskList(koffi).Single().HasTicket, FestivalsSeen(koffi).Single().Sold), Is.EqualTo((true, 1)));
            Do(koffi, ActionKind.ReturnTicket, id);
            Do(koffi, ActionKind.ReturnTicket, id, number: koffi.Actions);
            FestivalRefuses(koffi, ActionKind.ReturnTicket, id, 0, "pas de billet");
            Assert.That(WaveOf(koffi), Is.EqualTo(before));
            for (int i = 0; i < 5; i++)
            {
                Buy(koffi);
                Do(koffi, ActionKind.ReturnTicket, id);
            }
            Buy(koffi);
            JumpTo(OnlyFestival.Event.StartsAt, aya, koffi);
            FestivalRefuses(koffi, ActionKind.ReturnTicket, id, 0, "ne se rend plus");
            FestivalRefuses(aya, ActionKind.CancelFestival, id, 0, "déjà commencé");
            JumpTo(OnlyFestival.Event.EndsAt, aya, koffi);
            LetSettle();
            Assert.That((before - WaveOf(koffi), WaveOf(aya) - host, CityGot(FirmHall, EventTickets)), Is.EqualTo((5000L, 4500L, 500)), "acheter et rendre en boucle ne crée rien");
            Assert.That(AskList(koffi), Is.Empty);
        }

        [TestCase("sans compte", "compte La Vague"), TestCase("bloqué", "bloqué"), TestCase("récent", "trop récent"), TestCase("argent sale", "Il te manque")]
        public void Festival_Ticket_NeedsCleanMoneyOnAnOldAccount(string why, string told)
        {
            Organizer();
            Phone koffi = why == "sans compte" ? Citizen("Koffi") : why == "récent" ? Citizen("Koffi", 100000) : Backer("Koffi", why == "argent sale" ? 4999 : 100000);
            if (why == "bloqué") BlockWave(koffi);
            if (why == "argent sale") Alter(koffi, life => { life.money = 900000; life.dirtyMoney = 900000; });
            FestivalRefuses(koffi, ActionKind.BuyTicket, OnlyFestival.Event.Id + "|5000", 0, told);
        }

        [Test]
        public void Festival_Blocked_NeitherBuysNorSeesTheHost([Values] bool isByHost)
        {
            Phone aya = Organizer(), koffi = Backer("Koffi");
            Do(isByHost ? aya : koffi, ActionKind.Block, isByHost ? koffi.Id : aya.Id);
            Assert.That(AskList(koffi), Is.Empty);
            FestivalRefuses(koffi, ActionKind.BuyTicket, OnlyFestival.Event.Id + "|5000", 0, "n'est plus proposé");
            ToStreet(koffi);
            JumpTo(OnlyFestival.Event.StartsAt, aya, koffi);
            Festival seen = FestivalsSeen(koffi).Single();
            Assert.That((seen.HostId, seen.HostName, seen.Title), Is.EqualTo(("", "", "Concert")), "la scène se voit, pas celui qui l'a montée");
        }

        [Test]
        public void Festival_SoldOut_AtTheLastSeat()
        {
            Organizer(price: 0);
            Phone koffi = JoinStreet("Koffi"), awa = JoinStreet("Awa");
            // Les autres billets sont posés dans le registre : ce sont des comptes qui existent.
            while (OnlyFestival.Tickets.Count < Festival.Seats - 1) OnlyFestival.Tickets.Add(new FestivalTicket { Id = Guid.NewGuid().ToString("N"), AccountId = "autre" });
            Buy(koffi, 0);
            FestivalRefuses(awa, ActionKind.BuyTicket, OnlyFestival.Event.Id + "|0", 0, "plus de billets");
            Assert.That(OnlyFestival.Tickets, Has.Count.EqualTo(Festival.Seats));
        }

        [Test]
        public void Festival_Cancelled_RefundsTheTickets_ButNotTheHost()
        {
            Phone aya = Organizer(guards: 1), koffi = Backer("Koffi"), awa = Backer("Awa");
            long host = WaveOf(aya), guests = WaveOf(koffi, awa);
            string id = OnlyFestival.Event.Id;
            Buy(koffi);
            Buy(awa);
            server.Disconnect(awa.Player, awa);
            Pass(50);
            Do(aya, ActionKind.CancelFestival, id);
            Do(aya, ActionKind.CancelFestival, id, number: aya.Actions);
            FestivalRefuses(aya, ActionKind.CancelFestival, id, 0, "n'est plus proposé");
            ComeBack(awa);
            Assert.That((WaveOf(aya), WaveOf(koffi, awa)), Is.EqualTo((host, guests)));
            Assert.That(Heard(awa, "est annulé"), Is.EqualTo(1), "dit à son retour");
            Plan(aya);
            Assert.That(FestivalBook(server).Festivals, Has.Count.EqualTo(1), "il peut en prévoir un autre");
        }

        // ---------------------------------------------------------------- Pendant

        [Test]
        public void Festival_OnlyTicketHoldersOnTheSpot_HaveFun_AndAllSeeTheStage()
        {
            Phone aya = Organizer(), koffi = Backer("Koffi"), awa = JoinStreet("Awa"), yao = Backer("Yao");
            Buy(koffi);
            Buy(yao);
            ToStreet(yao);
            Assert.That(FestivalsSeen(awa), Is.Not.Null, "dans la commune, on reçoit la liste sans la demander");
            long starts = OnlyFestival.Event.StartsAt;
            JumpTo(starts - 5 * 60000 - 1000, aya, koffi, awa, yao);
            Assert.That(Heard(koffi, "dans 5 minutes"), Is.Zero);
            JumpTo(starts - 5 * 60000, aya, koffi, awa, yao);
            Wait(1);
            Assert.That((Heard(koffi, "dans 5 minutes"), Heard(awa, "dans 5 minutes")), Is.EqualTo((1, 0)));
            JumpTo(starts, aya, koffi, awa, yao);
            Assert.That(Heard(koffi, "commence à"), Is.EqualTo(1));
            ToStage(koffi, awa);
            yao.Player.Walk = Walk.Standing(new MapPoint(Festival.PlaceIn("yopougon").X + Festival.Reach + 1f, Festival.PlaceIn("yopougon").Y), Clock);
            foreach (Phone phone in new[] { koffi, awa, yao }) phone.World.Player.Needs[NeedType.Fun] = phone.World.Player.Needs[NeedType.Social] = 30f;
            for (int i = 0; i < 60; i++) Wait(1);
            Assert.That(koffi.World.Player.Needs[NeedType.Fun], Is.InRange(35f, 39f));
            Assert.That(koffi.World.Player.Needs[NeedType.Social], Is.GreaterThan(awa.World.Player.Needs[NeedType.Social] + 1f));
            foreach (Phone phone in new[] { awa, yao }) Assert.That(phone.World.Player.Needs[NeedType.Fun], Is.LessThanOrEqualTo(30f), "sans billet, ou trop loin");
            Assert.That((FestivalsSeen(koffi).Single().IsThere, FestivalsSeen(yao).Single().IsThere), Is.EqualTo((true, false)));
            Assert.That(FestivalsSeen(awa).Single().IsOn(Clock) && !FestivalsSeen(awa).Single().HasTicket);
        }

        [TestCase(0, true), TestCase(1, false)]
        public void Festival_ACrowdWithoutGuards_EndsAtHalfTime(int guards, bool isCut)
        {
            Phone aya = Organizer("match", guards, 0);
            Assert.That(Heard(aya, guards == 0 ? "plus de 9 personnes" : "plus de 10 personnes"), Is.EqualTo(1));
            Phone[] fans = Enumerable.Range(0, 10).Select(i => JoinStreet("Fan" + (char)('A' + i))).ToArray();
            foreach (Phone fan in fans) Buy(fan, 0);
            JumpTo(OnlyFestival.Event.StartsAt, fans);
            ToStage(fans);
            Wait(1);
            Assert.That(OnlyFestival.Peak, Is.EqualTo(10));
            JumpTo(OnlyFestival.Middle - 1000, fans);
            Assert.That(FestivalBook(server).Festivals, Has.Count.EqualTo(1));
            Wait(1);
            Assert.That(FestivalBook(server).Festivals, Has.Count.EqualTo(isCut ? 0 : 1));
            Assert.That(Heard(aya, "pas assez d'agents"), Is.EqualTo(isCut ? 1 : 0));
        }

        // ---------------------------------------------------------------- Pannes

        [Test]
        public void Festival_ServerDownDuringIt_RefundsEveryone_Once()
        {
            Phone aya = Organizer(guards: 1), koffi = Backer("Koffi");
            long host = WaveOf(aya), guest = WaveOf(koffi);
            Buy(koffi);
            server.SaveAll();
            now = DateTimeOffset.FromUnixTimeMilliseconds(OnlyFestival.Event.StartsAt).UtcDateTime.AddMinutes(3);
            for (int i = 0; i < 2; i++)
            {
                server = NewServer();
                LetSettle();
                Restart(aya, koffi);
                Assert.That((WaveOf(aya) - host, WaveOf(koffi)), Is.EqualTo((150000L + Festival.GuardPay, guest)), "la location revient, les droits restent à la commune");
                Assert.That(FestivalBook(server).Festivals, Is.Empty);
            }
        }

        [Test]
        public void Festival_ServerDownBeforeIt_ChangesNothing()
        {
            Phone aya = Organizer(), koffi = Backer("Koffi");
            Buy(koffi);
            server.SaveAll();
            Restart(aya, koffi);
            Assert.That((AskList(koffi).Single().HasTicket, AskList(aya).Single().IsMine, OnlyFestival.Tickets.Count), Is.EqualTo((true, true, 1)));
            FestivalRefuses(koffi, ActionKind.BuyTicket, OnlyFestival.Event.Id + "|5000", 0, "déjà ton billet");
        }

        [Test]
        public void Festival_StreetPartyCutByAFailure_GivesTheBudgetBackOnce()
        {
            Phone aya = MayorOfYop(500000);
            Plan(aya, "quartier", price: 0);
            server.SaveAll();
            now = now.AddMinutes(12);
            for (int i = 0; i < 2; i++)
            {
                server = NewServer();
                LetSettle();
                Assert.That(FirmHall.Budget, Is.EqualTo(500000));
            }
        }

        /// <summary>Un disque qui lâche après ce nombre d'écritures, comptes, mairies et événements ensemble.</summary>
        sealed class FestivalDisk : IStore
        {
            readonly FileStore store;
            public int Left = int.MaxValue;
            public FestivalDisk(string folder) => store = new FileStore(folder);
            public Account FindByToken(string tokenHash) => store.FindByToken(tokenHash);
            public Account Find(string id) => store.Find(id);
            public Account FindByGoogle(string googleId) => store.FindByGoogle(googleId);
            public void Load(Action<Account> visit) => store.Load(visit);
            public void Rest() => store.Rest();
            public void Add(Report report) => store.Add(report);
            public string LoadCivic() => store.LoadCivic();
            public string LoadFestivals() => store.LoadFestivals();

            void Write(Action write)
            {
                if (Left-- <= 0) throw new IOException("Panne");
                write();
            }

            public void Save(Account account) => Write(() => store.Save(account));
            public void SaveCivic(string json) => Write(() => store.SaveCivic(json));
            public void SaveFestivals(string json) => Write(() => store.SaveFestivals(json));
        }

        /// <summary>
        /// Chaque scène est jouée sur un disque qui s'arrête après n écritures, puis le serveur redémarre et le téléphone renvoie sa demande.
        /// À la fin, l'argent est exactement celui d'une scène sans panne.
        /// </summary>
        [TestCase("demande"), TestCase("fête"), TestCase("billet"), TestCase("rendu"), TestCase("annulation"), TestCase("fin")]
        public void Festival_ACrashAnywhere_NeitherCreatesNorLosesMoney(string scene)
        {
            string expected = null;
            for (int writes = -1; writes < 60; writes++)
            {
                folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
                now = SharedTime.Epoch.AddDays(100);
                var disk = new FestivalDisk(folder);
                server = new GameServer(disk, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now, new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false };
                Phone aya = Backer("Aya"), koffi = Backer("Koffi");
                bool isAsking = scene is "demande" or "fête";
                if (scene == "fête")
                {
                    Wait(1.1);
                    (FirmHall.MayorId, FirmHall.MayorName, FirmHall.MayorSeen, FirmHall.Budget) = (aya.Id, "Aya", now, 500000);
                    typeof(GameServer).GetMethod("SaveCivic", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(server, null);
                }
                if (!isAsking) Plan(aya);
                if (!isAsking && scene != "billet") Buy(koffi);
                string id = isAsking ? "" : OnlyFestival.Event.Id;
                (Phone actor, ActionKind kind, string text, int value) = scene switch
                {
                    "demande" => (aya, ActionKind.PlanFestival, $"concert|0|10||{Soiree}", 5000),
                    "fête" => (aya, ActionKind.PlanFestival, $"quartier|0|10||{Soiree}", 0),
                    "billet" => (koffi, ActionKind.BuyTicket, id + "|5000", 0),
                    "rendu" => (koffi, ActionKind.ReturnTicket, id, 0),
                    "annulation" => (aya, ActionKind.CancelFestival, id, 0),
                    _ => (aya, ActionKind.AskFestivals, "", 0)
                };
                LetSettle();
                server.SaveAll();
                int number = actor.Actions + 1;
                bool hasFailed = false;
                if (writes >= 0) disk.Left = writes;
                try
                {
                    if (scene == "fin")
                    {
                        // La scène va jusqu'au bout sans arrêt du serveur : seul le disque lâche, à la fin.
                        disk.Left = int.MaxValue;
                        JumpTo(OnlyFestival.Event.StartsAt, aya, koffi);
                        server.SaveAll();
                        if (writes >= 0) disk.Left = writes;
                        JumpTo(OnlyFestival.Event.EndsAt, aya, koffi);
                    }
                    else Do(actor, kind, text, value, number);
                    LetSettle();
                    server.SaveAll();
                }
                catch (IOException) { }
                hasFailed = disk.Left < 0;
                server = NewServer();
                LetSettle();
                foreach (Phone phone in new[] { aya, koffi }) Rejoin(phone);
                // De retour à la mairie, il redemande : si la première demande a compté, celle-ci est refusée.
                if (isAsking)
                {
                    ComeBack(aya);
                    Do(aya, kind, text, value);
                }
                else if (scene != "fin") Do(actor, kind, text, value, number);
                LetSettle();
                server.SaveAll();
                server = NewServer();
                LetSettle();
                foreach (Phone phone in new[] { aya, koffi }) Rejoin(phone);
                long total = WaveOf(aya, koffi) + CityGot(FirmHall, EventPermit) + CityGot(FirmHall, EventTickets);
                string left = $"{WaveOf(aya)} {WaveOf(koffi)} {CityGot(FirmHall, EventPermit)} {CityGot(FirmHall, EventTickets)} {FestivalBook(server).Festivals.Sum(one => one.Tickets.Count)} {FestivalBook(server).Payouts.Count}{(scene == "fête" ? $" budget {FirmHall.Budget} {FestivalBook(server).Festivals.Count}" : "")}";
                if (writes < 0)
                {
                    expected = left;
                    TestContext.Out.WriteLine($"{scene} : {left}");
                    continue;
                }
                // Coupé avant d'écrire la fin, un événement est coupé par la panne : tout se rembourse, sauf les droits.
                string interrupted = scene == "fin" ? "8975000 9000000 25000 0 0 0" : expected;
                Assert.That(left, Is.EqualTo(expected).Or.EqualTo(interrupted), $"panne après {writes} écritures, {total} en tout");
                if (!hasFailed)
                {
                    Assert.That(writes, Is.GreaterThan(0));
                    return;
                }
            }
            Assert.Fail("la scène n'a jamais fini");
        }

        [Test]
        public void Festival_MovingToTheOtherTown_GivesTheTicketsBack()
        {
            OpenTowns();
            Phone aya = JoinAdult("Aya"), koffi = JoinAdult("Koffi");
            foreach (Phone phone in new[] { aya, koffi })
            {
                Equip(phone);
                phone.World.Wave.ReceivePot(1000000, "Test");
                Trusted(phone);
            }
            ToDesk(aya);
            Plan(aya);
            long money = WaveOf(koffi);
            Buy(koffi);
            Assert.That(money - WaveOf(koffi), Is.EqualTo(5000), LastNotice(koffi));
            aya.Player.Account.Age = AgeState.Minor;
            for (int i = 0; i < 4; i++) TickBoth();
            Assert.That(SentTo(aya), Is.EqualTo(Town.Youth));
            Assert.That((WaveOf(koffi), FestivalBook(server).Festivals.Count), Is.EqualTo((money, 0)));
        }

        // ---------------------------------------------------------------- Le pompier

        [TestCase(HelpKind.Fire), TestCase(HelpKind.Flood), TestCase(HelpKind.Trapped)]
        public void Festival_Firefighter_ExaminesThenActs_AndIsPaid(HelpKind kind)
        {
            Phone aya = OnDuty("Aya", Job.FireId);
            Assert.That((DutyOf(aya).Kind, DutyOf(aya).IsOn), Is.EqualTo((DutyKind.Fire, true)));
            string id = TakeGameCall(aya, rescue => rescue.Kind == kind);
            Rescue call = aya.Player.Rescue;
            Assert.That((DutyOf(aya).Call.Kind, call.Duty, DutyOf(aya).Call.CaseId), Is.EqualTo((kind, DutyKind.Fire, "")));
            int funds = aya.World.Funds;
            Do(aya, ActionKind.GiveCare, id, call.Case.Right);
            Assert.That(call.Step, Is.EqualTo(HelpStep.Going), "il faut d'abord regarder");
            Do(aya, ActionKind.NextStep, id);
            Assert.That(DutyOf(aya).Call.Step, Is.EqualTo(HelpStep.Examining));
            Pass(6);
            Assert.That((DutyOf(aya).Call.Step, DutyOf(aya).Call.CaseId), Is.EqualTo((HelpStep.Caring, call.Case.Id)));
            Do(aya, ActionKind.NextStep, id);
            Assert.That(LastNotice(aya), Is.EqualTo("Choisis ce que tu fais."));
            Do(aya, ActionKind.GiveCare, id, (call.Case.Right + 1) % 3);
            Assert.That((LastNotice(aya), call.Errors, call.IsBusy), Is.EqualTo(("Un collègue t'arrête à temps. Regarde encore.", 1, false)));
            foreach (int forged in new[] { -1, 3, int.MaxValue }) Do(aya, ActionKind.GiveCare, id, forged);
            Do(aya, ActionKind.GiveCare, id, call.Case.Right);
            Do(aya, ActionKind.GiveCare, id, call.Case.Right);
            Pass(12);
            Assert.That(aya.World.Funds - funds, Is.EqualTo(Duty.Bonus), LastNotice(aya));
            Assert.That((DutyOf(aya).Done, DutyOf(aya).Earned, aya.Player.Rescue), Is.EqualTo(((byte)1, Duty.Bonus, (Rescue)null)));
            Assert.That(LastNotice(aya), Does.Contain("4 étoiles"));
        }

        [Test]
        public void Festival_Firefighter_HasNoServiceCar_AndAnswersOnlyFireCalls()
        {
            Phone aya = OnDuty("Aya", Job.FireId), koffi = JoinStreet("Koffi");
            Do(aya, ActionKind.TakeServiceCar, "", 1);
            Assert.That((aya.Player.ServiceCar, LastNotice(aya)), Is.EqualTo(((Car)null, "Pas de voiture de service pour ton métier.")));
            Do(koffi, ActionKind.CallHelp, "", (int)HelpKind.Fall);
            Assert.That((koffi.Player.Help != null, aya.Player.Proposed), Is.EqualTo((true, (Rescue)null)));
            Do(aya, ActionKind.SetDuty);
            Assert.That(aya.Player.OnDuty, Is.EqualTo(DutyKind.None));
        }
    }
}
