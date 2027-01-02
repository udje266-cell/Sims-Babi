using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using Terms = SimsBabi.Core.Online.Deal;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les entreprises que des joueurs font tourner, et les contrats écrits par un avocat : argent, droits, triche, pannes et blocages.</summary>
    public partial class ServerTests
    {
        const string Garba = "Garba Choco";

        // ---------------------------------------------------------------- Aides

        static object HiddenOf(GameServer on, string property) => typeof(GameServer).GetProperty(property, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(on);
        FirmState FirmBook(GameServer on = null) => (FirmState)HiddenOf(on ?? server, "FirmsNow");
        TownHall FirmHall => ((CivicState)HiddenOf(server, "CivicNow")).Halls["yopougon"];

        /// <summary>L'entreprise dans la mémoire du serveur, pour poser une situation sans la jouer.</summary>
        Firm FirmWith(Phone member, GameServer on = null) => FirmBook(on).Firms.Single(firm => firm.Company.Find(member.Id) != null);
        void WriteFirms() => Assert.That((bool)typeof(GameServer).GetMethod("SaveFirms", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(server, null));

        static Company FirmSeen(Phone phone) => Company.Read(phone.All(ServerMessage.Company).Last());
        static CompanyOrder OrderSeen(Phone phone) => CompanyOrder.Read(phone.All(ServerMessage.CompanyOrder).Last());

        static List<CompanyOffer> OffersSeen(Phone phone)
        {
            PacketReader packet = phone.All(ServerMessage.CompanyOffers).Last();
            List<CompanyOffer> offers = Enumerable.Range(0, packet.Byte()).Select(_ => CompanyOffer.Read(packet)).ToList();
            foreach (CompanyOffer offer in offers) offer.Quota = packet.Byte();
            return offers;
        }

        /// <summary>La façade de cette entreprise telle que ce téléphone la montre en ce moment, ou null.</summary>
        static Facade FirmFacade(Phone phone, string firmId)
        {
            var street = new Dictionary<int, Facade>();
            foreach (Facade one in phone.All(ServerMessage.Facade).Select(packet => packet.Facade())) street[one.Plot] = one;
            Facade[] shown = street.Values.Where(one => one.CompanyId == firmId).ToArray();
            Assert.That(shown.Length, Is.LessThanOrEqualTo(1), "une seule façade par rue");
            return shown.FirstOrDefault();
        }

        /// <summary>Le dernier message, avec des espaces ordinaires dans les sommes.</summary>
        static string Told(Phone phone) => Plain(LastNotice(phone));
        static string Plain(string text) => text.Replace('\u00A0', ' ').Replace('\u202F', ' ');
        static int Heard(Phone phone, string part) => phone.All(ServerMessage.Notice).Count(packet => Plain(packet.Text()).Contains(part));

        static long WaveOf(params Phone[] phones) => phones.Sum(phone => phone.World.Wave.Total);

        /// <summary>Un compte La Vague ouvert depuis longtemps : il a le droit d'envoyer.</summary>
        static Phone Trusted(Phone phone)
        {
            SaveData life = phone.World.Save();
            life.wave.openedAt -= 10 * GameClock.MinutesPerDay;
            phone.World.ShowPhone(life);
            Assert.That(phone.World.Wave.IsNew, Is.False);
            return phone;
        }

        /// <summary>À l'accueil de la mairie, avec cette somme et un compte ancien.</summary>
        Phone Backer(string name, int wave = 9000000) => Trusted(Citizen(name, wave));

        Phone Founder(string name = "Aya", bool isSociety = true, string kind = "garba", string firm = Garba, int wave = 9000000)
        {
            Phone phone = Backer(name, wave);
            Do(phone, ActionKind.CreateCompany, $"{kind}|3|{firm}", isSociety ? 1 : 0);
            Assert.That(FirmSeen(phone).Name, Is.EqualTo(firm), LastNotice(phone));
            return phone;
        }

        /// <summary>De l'accueil de la mairie à la rue.</summary>
        void ToStreet(Phone phone)
        {
            StandAt(phone, place => place.Use == PlaceUse.LeaveWork);
            Do(phone, ActionKind.LeaveWork);
            Assert.That(phone.Player.District.Commune.Id, Is.EqualTo("yopougon"));
        }

        int DayNow => (int)(SharedTime.At(now) / GameClock.MinutesPerDay) + 1;

        /// <summary>De la mairie à la rue de Yopougon, devant l'entreprise s'il y en a une.</summary>
        void ToFirm(params Phone[] phones)
        {
            foreach (Phone phone in phones)
            {
                if (Workplace.Inside(phone.Player.District?.Commune.Id ?? "") != null) ToStreet(phone);
                Assert.That((phone.Player.Instance != null, phone.Player.District?.Commune.Id), Is.EqualTo((true, "yopougon")));
            }
            Assert.That(phones.Select(phone => phone.Player.Instance).Distinct().Count(), Is.EqualTo(1), "tous dans la même rue");
            StandAtFirm(phones);
        }

        void StandAtFirm(params Phone[] phones)
        {
            foreach (Phone phone in phones)
                foreach (KeyValuePair<int, StreetShop> shop in phone.Player.Instance.Shops.Where(shop => shop.Value.Firm != null).Take(1))
                    phone.Player.Walk = Walk.Standing(Plots.Of(StreetMap.Of("yopougon"))[shop.Key].Door, new DateTimeOffset(now).ToUnixTimeMilliseconds());
        }

        CompanyOffer Hire(Phone boss, Phone worker, int pay = 5000, CompanyRole role = CompanyRole.Seller, bool isSigned = true)
        {
            Befriend(boss, worker);
            Do(boss, ActionKind.OfferJob, $"{worker.Id}|{(int)role}", pay);
            CompanyOffer offer = OffersSeen(worker).SingleOrDefault();
            Assert.That(offer, Is.Not.Null, LastNotice(boss));
            if (!isSigned) return offer;
            Do(worker, ActionKind.AnswerCompany, offer.Id, 1);
            Assert.That(FirmSeen(worker).Find(worker.Id)?.Role, Is.EqualTo(role), LastNotice(worker));
            return offer;
        }

        void Partner(Phone boss, Phone partner, int percent, int price)
        {
            Befriend(boss, partner);
            Do(boss, ActionKind.OfferShares, $"{partner.Id}|{percent}", price);
            Assert.That(OffersSeen(partner), Has.Count.EqualTo(1), LastNotice(boss));
            Do(partner, ActionKind.AnswerCompany, OffersSeen(partner).Single().Id, 1);
            Assert.That(FirmSeen(partner).Find(partner.Id)?.Shares, Is.EqualTo(percent), LastNotice(partner));
        }

        /// <summary>De l'argent en caisse et des marchandises, posés dans le registre.</summary>
        void Fill(Phone member, int till, int stock = 0)
        {
            Company one = FirmWith(member).Company;
            (one.Till, one.Stock) = (till, stock);
            WriteFirms();
        }

        void StartWork(params Phone[] phones)
        {
            foreach (Phone phone in phones)
            {
                Do(phone, ActionKind.WorkInCompany, "", 1);
                Assert.That(phone.Player.Shift, Is.Not.Null, LastNotice(phone));
            }
        }

        CompanyOrder NextOrder(Phone seller)
        {
            for (int i = 0; i < 60 && OrderSeen(seller).Number == 0; i++) Wait(0.5);
            Assert.That(OrderSeen(seller).Number, Is.Not.Zero, LastNotice(seller));
            return OrderSeen(seller);
        }

        void Serve(Phone seller, CompanyOrder order, int? answer = null) => Do(seller, ActionKind.ServeOrder, order.Number.ToString(), answer ?? order.Item * 8 + order.Extra);

        static void Feed(params Phone[] phones)
        {
            foreach (Phone phone in phones) phone.World.Player.Needs[NeedType.Hunger] = 90f;
        }

        /// <summary>Jusqu'à la prochaine paie, heure par heure.</summary>
        void ToPayday(params Phone[] fed)
        {
            int start = DayNow;
            do
            {
                Feed(fed);
                now = now.AddSeconds(GameDay);
                server.Tick();
            }
            while ((DayNow - 1) / GameClock.DaysPerPayday == (start - 1) / GameClock.DaysPerPayday);
            for (int i = 0; i < 3; i++) Wait(1.1);
        }

        /// <summary>Refusé : la raison est dite, et rien n'a bougé nulle part.</summary>
        void FirmRefuses(Phone phone, ActionKind kind, string text, int value, string told)
        {
            string Picture() => string.Join(";", FirmBook().Firms.Select(firm => $"{firm.Company.Name} {firm.Company.Till} {firm.Company.Stock} {string.Join(",", firm.Company.Team.Select(one => $"{one.Name} {one.Role} {one.Pay} {one.Shares} {one.Owed}"))}")) + $" offres {FirmBook().Offers.Count} versements {FirmBook().Payouts.Count}";
            string before = Picture();
            (long, int) money = (phone.World.Wave.Total, phone.World.Money);
            Do(phone, kind, text, value);
            Assert.That(Told(phone), Does.Contain(told), $"{kind} « {text} » {value}");
            Assert.That((phone.World.Wave.Total, phone.World.Money), Is.EqualTo(money), $"{kind} « {text} » {value}");
            Assert.That(Picture(), Is.EqualTo(before), $"{kind} « {text} » {value}");
        }

        // ---------------------------------------------------------------- Créer

        [TestCase("garba", 500000), TestCase("kiosque", 1200000), TestCase("maquis", 3000000)]
        public void Firm_CostsItsStakeAndDeclaration_OnceAfterADoubleTap(string kind, int stake)
        {
            foreach (bool isSociety in new[] { false, true })
            {
                Phone boss = Backer(isSociety ? "Aya" : "Koffi");
                string name = isSociety ? "Table une" : "Table deux";
                long before = WaveOf(boss);
                int budget = FirmHall.Ledger.Where(line => line.Text == "Déclaration d'entreprise").Sum(line => line.Amount), fee = isSociety ? 150000 : 25000;
                Do(boss, ActionKind.CreateCompany, $"{kind}|3|{name}", isSociety ? 1 : 0);
                Do(boss, ActionKind.CreateCompany, $"{kind}|3|{name}", isSociety ? 1 : 0, number: boss.Actions);
                FirmRefuses(boss, ActionKind.CreateCompany, $"{kind}|3|{name}", isSociety ? 1 : 0, "déjà une entreprise");
                Assert.That(before - WaveOf(boss), Is.EqualTo(stake + fee));
                Company one = FirmSeen(boss);
                Assert.That((one.Name, one.KindId, one.CommuneId, one.IsSociety, one.Till, one.Stock), Is.EqualTo((name, kind, "yopougon", isSociety, 0, 0)));
                Assert.That((one.Team.Single().Role, one.Team.Single().Shares), Is.EqualTo((CompanyRole.Boss, 100)));
                Wait(1);
                Wait(6);
                Assert.That(FirmHall.Ledger.Where(line => line.Text == "Déclaration d'entreprise").Sum(line => line.Amount) - budget, Is.EqualTo(fee), "la déclaration va à la commune");
            }
        }

        [TestCase("dehors", "accueil de la mairie")]
        [TestCase("pauvre", "Il te manque 1 F")]
        [TestCase("liquide", "Il te manque")]
        [TestCase("sans compte", "compte La Vague")]
        [TestCase("bloqué", "bloqué")]
        [TestCase("recherché", "la police te cherche")]
        [TestCase("casier", "Casier judiciaire")]
        public void Firm_CannotBeCreated(string why, string told)
        {
            Phone aya = why == "sans compte" ? Citizen("Aya") : Backer("Aya", why == "pauvre" ? 524999 : why == "liquide" ? 10000 : 9000000);
            if (why == "dehors") ToStreet(aya);
            if (why == "liquide") Alter(aya, life => life.money = 900000);
            if (why == "bloqué") BlockWave(aya);
            if (why == "recherché") SetWanted(aya, 1);
            if (why == "casier") Alter(aya, life => life.recordUntilDay = aya.World.Clock.Day + 10);
            FirmRefuses(aya, ActionKind.CreateCompany, "garba|3|" + Garba, 0, told);
            Assert.That(aya.Player.Account.Taxes, Is.Empty);
        }

        [Test]
        public void Firm_ForgedCreation_IsRefused()
        {
            Phone aya = Backer("Aya");
            foreach (string text in new[] { "", "garba", "garba|3", "banque|3|Nom", "|3|Nom", "garba|64|Nom", "garba|-1|Nom", "garba|256|Nom", "garba|x|Nom" }) FirmRefuses(aya, ActionKind.CreateCompany, text, 0, "n'existe pas");
            foreach (ActionKind kind in new[] { ActionKind.OfferJob, ActionKind.OfferShares, ActionKind.SetMember, ActionKind.FireMember, ActionKind.LeaveCompany, ActionKind.PayIntoCompany, ActionKind.TakeFromCompany, ActionKind.ShareProfit, ActionKind.StockCompany, ActionKind.CloseCompany })
                FirmRefuses(aya, kind, aya.Id + "|1", 5000, "pas d'entreprise");
            FirmRefuses(aya, ActionKind.WorkInCompany, "", 1, "pas d'entreprise");
        }

        [Test]
        public void Firm_Name_IsUniqueAndFiltered()
        {
            Founder();
            Phone awa = Backer("Awa");
            foreach (string taken in new[] { Garba, "GARBA-CHOCO", "garba choco!", " Garba Choco ", "Garbà Chôcô" }) FirmRefuses(awa, ActionKind.CreateCompany, "garba|3|" + taken, 0, "déjà pris");
            foreach (string bad in new[] { "Garba  Choco", "Chez\nMoi", "Chez\u200bMoi", "Гарба", "Chez|Moi", "123" }) FirmRefuses(awa, ActionKind.CreateCompany, "garba|3|" + bad, 0, "ne prend que");
            foreach (string bad in new[] { "Connard", "Chez l'enculé" }) FirmRefuses(awa, ActionKind.CreateCompany, "garba|3|" + bad, 0, "pas permis");
            foreach (string bad in new[] { "", "ab", new string('a', 25) }) FirmRefuses(awa, ActionKind.CreateCompany, "garba|3|" + bad, 0, "signes");
        }

        // ---------------------------------------------------------------- La caisse

        [Test]
        public void Firm_Deposit_IsTakenOnce_AndForgedOnesAreRefused()
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            long before = WaveOf(aya);
            Do(aya, ActionKind.PayIntoCompany, "", 100000);
            Do(aya, ActionKind.PayIntoCompany, "", 100000, number: aya.Actions);
            FirmRefuses(aya, ActionKind.PayIntoCompany, "", 100000, "vient de partir");
            Assert.That((before - WaveOf(aya), FirmSeen(aya).Till), Is.EqualTo((100000L, 100000)));
            Wait(11);
            Do(aya, ActionKind.PayIntoCompany, "", 100000);
            Assert.That(FirmSeen(aya).Till, Is.EqualTo(200000), "plus tard, c'est un autre versement");
            foreach (int forged in new[] { 0, -1, int.MinValue }) FirmRefuses(aya, ActionKind.PayIntoCompany, "", forged, "Choisis un montant");
            FirmRefuses(aya, ActionKind.PayIntoCompany, "", int.MaxValue, "Il te manque");
            Hire(aya, koffi);
            FirmRefuses(koffi, ActionKind.PayIntoCompany, "", 1000, "ne regarde pas");
            FirmWith(aya).Company.Till = 2000000000;
            FirmRefuses(aya, ActionKind.PayIntoCompany, "", 1, "pleine");
        }

        [Test]
        public void Firm_DepositInSomeoneElsesTill_PaysTheFeeOfASend_AndRepeatsAreNoted()
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            Do(aya, ActionKind.SetMember, $"{koffi.Id}|1", 5000);
            Assert.That(FirmWith(aya).Company.Find(koffi.Id).Role, Is.EqualTo(CompanyRole.Manager), LastNotice(aya));
            long before = WaveOf(koffi);
            Do(koffi, ActionKind.PayIntoCompany, "", 100000);
            Assert.That((before - WaveOf(koffi), FirmWith(aya).Company.Till), Is.EqualTo((101000L, 100000)), LastNotice(koffi));
            FirmRefuses(koffi, ActionKind.PayIntoCompany, "", (int)WaveOf(koffi), "Il te manque");
            for (int i = 0; i < 12; i++)
            {
                Wait(11);
                Do(koffi, ActionKind.PayIntoCompany, "", 1000 + i);
            }
            Assert.That(Heard(koffi, "Personne ne doit te forcer"), Is.EqualTo(1));
        }

        [Test]
        public void Firm_DebtToSomeoneFired_IsShownToTheBoss()
        {
            Phone aya = Founder();
            FirmWith(aya).Debts["parti"] = 7000;
            Do(aya, ActionKind.PayIntoCompany, "", 1000);
            Assert.That(FirmSeen(aya).OldDues + FirmSeen(aya).Till, Is.EqualTo(FirmWith(aya).Debts.Values.Sum() + FirmWith(aya).Company.Till));
        }

        [Test]
        public void Firm_Deposit_NeedsAnOldAndFreeAccount()
        {
            Phone aya = Citizen("Aya", 9000000);
            Do(aya, ActionKind.CreateCompany, "garba|3|" + Garba, 0);
            FirmRefuses(aya, ActionKind.PayIntoCompany, "", 1000, "trop récent");
            Trusted(aya);
            BlockWave(aya);
            FirmRefuses(aya, ActionKind.PayIntoCompany, "", 1000, "bloqué");
        }

        [TestCase(CompanyRole.Manager, 25000), TestCase(CompanyRole.Partner, 100000)]
        public void Firm_Withdrawals_StopAtTheDayLimit(CompanyRole role, int limit)
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            if (role == CompanyRole.Partner) Partner(aya, koffi, 10, 0);
            else Hire(aya, koffi, role: role);
            Fill(aya, 1000000);
            long before = WaveOf(koffi);
            FirmRefuses(koffi, ActionKind.TakeFromCompany, "", limit + 1, "au plus");
            Do(koffi, ActionKind.TakeFromCompany, "", limit - 1000);
            Do(koffi, ActionKind.TakeFromCompany, "", limit - 1000, number: koffi.Actions);
            FirmRefuses(koffi, ActionKind.TakeFromCompany, "", limit - 1000, "vient de partir");
            Assert.That(Heard(aya, "Koffi retire"), Is.EqualTo(1), "le patron est prévenu");
            FirmRefuses(koffi, ActionKind.TakeFromCompany, "", 1001, "encore 1 000 F");
            Do(koffi, ActionKind.TakeFromCompany, "", 1000);
            FirmRefuses(koffi, ActionKind.TakeFromCompany, "", 1, "encore 0 F");
            Assert.That((WaveOf(koffi) - before, FirmSeen(aya).Till), Is.EqualTo(((long)limit, 1000000 - limit)));

            // Relancer le serveur ne rend pas le droit de retirer.
            server.SaveAll();
            Restart(aya, koffi);
            FirmRefuses(koffi, ActionKind.TakeFromCompany, "", 1, "encore 0 F");
            Feed(aya, koffi);
            Wait(GameDay);
            Wait(1);
            before = WaveOf(koffi);
            Do(koffi, ActionKind.TakeFromCompany, "", limit);
            Assert.That(WaveOf(koffi) - before, Is.EqualTo(limit), "une nouvelle journée");
            Do(aya, ActionKind.TakeFromCompany, "", 1000000 - 2 * limit);
            Assert.That(FirmSeen(aya).Till, Is.Zero, "le patron n'a pas de limite");
        }

        [Test]
        public void Firm_Till_ForgedRequests_AreRefused()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            Hire(aya, koffi);
            Partner(aya, awa, 20, 0);
            Fill(aya, 100000);
            foreach (ActionKind kind in new[] { ActionKind.TakeFromCompany, ActionKind.ShareProfit })
            {
                foreach (int forged in new[] { 0, -1, int.MinValue }) FirmRefuses(aya, kind, "", forged, "Choisis un montant");
                foreach (int tooMuch in new[] { 100001, int.MaxValue }) FirmRefuses(aya, kind, "", tooMuch, "n'a que 100 000 F");
            }
            FirmRefuses(koffi, ActionKind.TakeFromCompany, "", 500, "ne regarde pas");
            FirmRefuses(koffi, ActionKind.StockCompany, "", 100, "Seuls");
            foreach (Phone phone in new[] { koffi, awa })
            {
                FirmRefuses(phone, ActionKind.ShareProfit, "", 500, "Seul le patron");
                FirmRefuses(phone, ActionKind.CloseCompany, "", 0, "Seul le patron");
                FirmRefuses(phone, ActionKind.OfferShares, aya.Id + "|1", 0, "Seul le patron");
            }
            FirmWith(aya).Company.Find(koffi.Id).Owed = 5000;
            foreach (ActionKind kind in new[] { ActionKind.TakeFromCompany, ActionKind.ShareProfit }) FirmRefuses(aya, kind, "", 1000, "salaires sont dus");
            Assert.That((FirmSeen(koffi).Till, FirmSeen(koffi).Journal.Count, FirmSeen(koffi).Find(awa.Id).Worked), Is.EqualTo((0, 0, 0)), "un vendeur ne voit pas la caisse");
        }

        [Test]
        public void Firm_Profit_IsSharedToTheFranc()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            Partner(aya, koffi, 33, 0);
            Partner(aya, awa, 16, 0);
            Fill(aya, 100001);
            (long a, long k, long w) = (WaveOf(aya), WaveOf(koffi), WaveOf(awa));
            Do(aya, ActionKind.ShareProfit, "", 100001);
            Do(aya, ActionKind.ShareProfit, "", 100001, number: aya.Actions);
            FirmRefuses(aya, ActionKind.ShareProfit, "", 100001, "vient de partir");
            Assert.That((WaveOf(aya) - a, WaveOf(koffi) - k, WaveOf(awa) - w, FirmSeen(aya).Till), Is.EqualTo((51001L, 33000L, 16000L, 0)), "l'arrondi va au patron");
        }

        [Test]
        public void Firm_Stock_CostsFortyPercent_OnceAndWithinTheReserve()
        {
            Phone aya = Founder();
            Fill(aya, 1000000);
            Do(aya, ActionKind.StockCompany, "", 50100);
            Do(aya, ActionKind.StockCompany, "", 50100, number: aya.Actions);
            FirmRefuses(aya, ActionKind.StockCompany, "", 50100, "vient de partir");
            Assert.That((FirmSeen(aya).Till, FirmSeen(aya).Stock), Is.EqualTo((1000000 - 20040, 50100)));
            foreach (int forged in new[] { 0, -100, 50, 101, int.MaxValue }) FirmRefuses(aya, ActionKind.StockCompany, "", forged, "par 100 F");
            int most = FirmSeen(aya).MaxStock;
            Assert.That(most, Is.EqualTo(600000));
            FirmRefuses(aya, ActionKind.StockCompany, "", most - 50000, "réserve est trop petite");
            FirmRefuses(aya, ActionKind.StockCompany, "", 2147483600, "réserve est trop petite");
            Fill(aya, 39, 0);
            FirmRefuses(aya, ActionKind.StockCompany, "", 100, "Il faut 40 F");
        }

        // ---------------------------------------------------------------- L'équipe

        [Test]
        public void Firm_Offer_IsAnsweredOnce_ByTheRightPlayer()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            CompanyOffer offer = Hire(aya, koffi, isSigned: false);
            FirmRefuses(aya, ActionKind.OfferJob, koffi.Id + "|0", 9000, "attend déjà");
            foreach (string forged in new[] { offer.Id, "", "rien" }) FirmRefuses(awa, ActionKind.AnswerCompany, forged, 1, "n'attend plus");
            Do(koffi, ActionKind.AnswerCompany, offer.Id, 1);
            Do(koffi, ActionKind.AnswerCompany, offer.Id, 1, number: koffi.Actions);
            FirmRefuses(koffi, ActionKind.AnswerCompany, offer.Id, 1, "n'attend plus");
            Assert.That((FirmSeen(aya).Team.Count, FirmSeen(koffi).Find(koffi.Id).Pay), Is.EqualTo((2, 5000)));
            FirmRefuses(koffi, ActionKind.CreateCompany, "garba|3|Autre", 0, "déjà une entreprise");

            Hire(aya, awa, isSigned: false);
            Do(awa, ActionKind.AnswerCompany, OffersSeen(awa).Single().Id, 0);
            Assert.That(Heard(aya, "Awa refuse"), Is.EqualTo(1));
            FirmRefuses(aya, ActionKind.OfferJob, awa.Id + "|0", 5000, "vient de refuser");
        }

        [Test]
        public void Firm_Offer_ForgedOrFar_IsRefused()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            foreach (string forged in new[] { "", koffi.Id, koffi.Id + "|2", koffi.Id + "|3", koffi.Id + "|-1", koffi.Id + "|x", koffi.Id + "|0|x", koffi.Id + "|0|-1", koffi.Id + "|0|5|5" }) FirmRefuses(aya, ActionKind.OfferJob, forged, 5000, "On embauche");
            foreach (int quota in new[] { 0, 2, 18, int.MaxValue }) FirmRefuses(aya, ActionKind.OfferJob, $"{koffi.Id}|0|{quota}", 5000, "Un quota va de 3 à 17 clients");
            foreach (int pay in new[] { 1999, 50001, 0, -5000, int.MaxValue }) FirmRefuses(aya, ActionKind.OfferJob, koffi.Id + "|0", pay, "Un salaire va de");
            ToStreet(koffi);
            FirmRefuses(aya, ActionKind.OfferJob, koffi.Id + "|0", 5000, "côte à côte");
            FirmRefuses(aya, ActionKind.OfferJob, aya.Id + "|0", 5000, "côte à côte");
            FirmRefuses(aya, ActionKind.OfferJob, "inconnu|0", 5000, "côte à côte");
            FirmRefuses(aya, ActionKind.OfferShares, koffi.Id + "|10", 5000, "côte à côte");
            Hire(aya, koffi);
            foreach ((int percent, int price, string told) in new[] { (0, 5000, "patron garde"), (-5, 5000, "patron garde"), (50, 5000, "céder 49 %"), (int.MaxValue, 5000, "patron garde"), (int.MinValue + 60, 5000, "patron garde"), (10, -1, "prix"), (10, int.MaxValue, "pleine") })
                FirmRefuses(aya, ActionKind.OfferShares, $"{koffi.Id}|{percent}", price, told);
            FirmRefuses(koffi, ActionKind.OfferJob, awa.Id + "|0", 5000, "Seuls");
            // Hors ligne : un ami reçoit quand même la proposition.
            Befriend(aya, awa);
            Quit(awa);
            Do(aya, ActionKind.OfferJob, awa.Id + "|0", 5000);
            awa = Join("", awa.Token);
            Assert.That(OffersSeen(awa), Has.Count.EqualTo(1));
        }

        [Test]
        public void Firm_Offer_Expires_AndFallsWithTheRightToSendIt()
        {
            Phone aya = Founder(kind: "maquis"), koffi = Backer("Koffi"), awa = Backer("Awa");
            CompanyOffer offer = Hire(aya, koffi, isSigned: false);
            Wait(599);
            Assert.That(OffersSeen(koffi), Has.Count.EqualTo(1));
            Wait(2);
            Assert.That(OffersSeen(koffi), Is.Empty);
            FirmRefuses(koffi, ActionKind.AnswerCompany, offer.Id, 1, "n'attend plus");

            Hire(aya, koffi, role: CompanyRole.Manager);
            Befriend(koffi, awa);
            FirmRefuses(koffi, ActionKind.OfferJob, awa.Id + "|1", 5000, "Seuls le patron");
            offer = Hire(koffi, awa, isSigned: false);
            Do(aya, ActionKind.SetMember, koffi.Id + "|0", 5000);
            Assert.That(OffersSeen(awa), Is.Empty, "il n'est plus gérant");
            FirmRefuses(awa, ActionKind.AnswerCompany, offer.Id, 1, "n'attend plus");
        }

        [Test]
        public void Firm_Offer_FallsWhenOneBlocksTheOther([Values] bool isBossBlocking, [Values("travail", "parts", "ami retiré")] string what)
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Befriend(aya, koffi);
            Do(aya, what == "parts" ? ActionKind.OfferShares : ActionKind.OfferJob, koffi.Id + (what == "parts" ? "|10" : "|0"), 5000);
            string id = OffersSeen(koffi).Single().Id;
            (Phone by, Phone other) = isBossBlocking ? (aya, koffi) : (koffi, aya);
            Do(by, what == "ami retiré" ? ActionKind.RemoveFriend : ActionKind.Block, other.Id);
            Wait(1.1);
            Assert.That(OffersSeen(koffi), Is.Empty);
            FirmRefuses(koffi, ActionKind.AnswerCompany, id, 1, "n'attend plus");
            if (what == "ami retiré") return;
            FirmRefuses(aya, ActionKind.OfferJob, koffi.Id + "|0", 5000, "côte à côte");
            Do(by, ActionKind.Unblock, other.Id);
            FirmRefuses(koffi, ActionKind.AnswerCompany, id, 1, "n'attend plus");
        }

        [Test]
        public void Firm_Team_HasNoMoreThanItsPlaces_WhenTwoAnswerTogether()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa"), yao = Backer("Yao");
            Hire(aya, koffi);
            // Il ne reste qu'une place : les autres sont tenues par des PNJ.
            Company company = FirmWith(aya).Company;
            company.HelperCount = company.Stage.Seats - 3;
            string first = Hire(aya, awa, isSigned: false).Id, second = Hire(aya, yao, isSigned: false).Id;
            Do(awa, ActionKind.AnswerCompany, first, 1);
            FirmRefuses(yao, ActionKind.AnswerCompany, second, 1, "complète");
            Assert.That(FirmSeen(aya).Team, Has.Count.EqualTo(3));
        }

        [Test]
        public void Firm_Shares_GoToTheFirst_AndTheSecondPaysNothing()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            foreach (Phone phone in new[] { koffi, awa })
            {
                Befriend(aya, phone);
                Do(aya, ActionKind.OfferShares, phone.Id + "|30", 200000);
            }
            long before = WaveOf(koffi);
            string id = OffersSeen(koffi).Single().Id;
            Do(koffi, ActionKind.AnswerCompany, id, 1);
            Do(koffi, ActionKind.AnswerCompany, id, 1, number: koffi.Actions);
            FirmRefuses(koffi, ActionKind.AnswerCompany, id, 1, "n'attend plus");
            FirmRefuses(awa, ActionKind.AnswerCompany, OffersSeen(awa).Single().Id, 1, "céder 19 %");
            Assert.That((before - WaveOf(koffi), FirmSeen(aya).Till, FirmSeen(aya).Find(aya.Id).Shares, FirmSeen(aya).Find(koffi.Id).Shares), Is.EqualTo((200000L, 200000, 70, 30)));
        }

        [Test]
        public void Firm_Shares_AreRefused_ForFree()
        {
            Phone solo = Founder("Solo", false, firm: "Table seule"), aya = Founder(), koffi = Backer("Koffi", 100000);
            Befriend(solo, koffi);
            FirmRefuses(solo, ActionKind.OfferShares, koffi.Id + "|10", 0, "Seule une société");
            Befriend(aya, koffi);
            Do(aya, ActionKind.OfferShares, koffi.Id + "|10", 100001);
            string id = OffersSeen(koffi).Single().Id;
            FirmRefuses(koffi, ActionKind.AnswerCompany, id, 1, "Il te manque 1 F");
            Alter(koffi, life => { life.money = 900000; life.dirtyMoney = 900000; });
            FirmRefuses(koffi, ActionKind.AnswerCompany, id, 1, "Il te manque 1 F");
            koffi.World.Wave.ReceivePot(1000000, "Test");
            BlockWave(koffi);
            FirmRefuses(koffi, ActionKind.AnswerCompany, id, 1, "bloqué");
        }

        [Test]
        public void Firm_HasFourPartnersAtMost()
        {
            Phone aya = Founder(kind: "maquis");
            for (int i = 0; i < 4; i++)
            {
                Partner(aya, Backer("Ami" + (char)('A' + i)), 5, 1000);
                Wait(61);
            }
            Phone late = Backer("Yao");
            Befriend(aya, late);
            FirmRefuses(aya, ActionKind.OfferShares, late.Id + "|5", 1000, "4 associés au plus");
            Assert.That(FirmSeen(aya).Team.Sum(member => member.Shares), Is.EqualTo(100));
        }

        [Test]
        public void Firm_Rights_StopAtTheRole()
        {
            Phone aya = Founder(kind: "maquis"), koffi = Backer("Koffi"), awa = Backer("Awa"), yao = Backer("Yao");
            Hire(aya, koffi, role: CompanyRole.Manager);
            Hire(aya, awa);
            Partner(aya, yao, 10, 0);
            FirmRefuses(aya, ActionKind.SetMember, awa.Id + "|0", 4999, "ne baisse pas");
            FirmRefuses(aya, ActionKind.SetMember, awa.Id + "|0", 5000, "Rien n'a changé");
            FirmRefuses(aya, ActionKind.SetMember, awa.Id + "|0", 50001, "Un salaire va de");
            foreach (string forged in new[] { awa.Id, awa.Id + "|2", awa.Id + "|3", awa.Id + "|-1", "" }) FirmRefuses(aya, ActionKind.SetMember, forged, 9000, "Choisis employé");
            foreach (Phone target in new[] { aya, yao, koffi }) FirmRefuses(koffi, ActionKind.SetMember, target.Id + "|0", 9000, "Ce n'est pas à toi");
            FirmRefuses(koffi, ActionKind.SetMember, awa.Id + "|1", 9000, "Ce n'est pas à toi");
            foreach (Phone target in new[] { aya, koffi, yao }) FirmRefuses(awa, ActionKind.SetMember, target.Id + "|0", 9000, "Ce n'est pas à toi");
            FirmRefuses(awa, ActionKind.FireMember, koffi.Id, 0, "Ce n'est pas à toi");
            FirmRefuses(koffi, ActionKind.FireMember, aya.Id, 0, "Un associé");
            FirmRefuses(aya, ActionKind.FireMember, yao.Id, 0, "Un associé");
            FirmRefuses(aya, ActionKind.FireMember, aya.Id, 0, "quitte l'entreprise");
            FirmRefuses(aya, ActionKind.FireMember, "inconnu", 0, "pas dans l'équipe");
            FirmRefuses(aya, ActionKind.LeaveCompany, "", 0, "ferme l'entreprise");

            Do(yao, ActionKind.SetMember, awa.Id + "|1", 6000);
            Assert.That((FirmSeen(awa).Find(awa.Id).Role, FirmSeen(awa).Find(awa.Id).Pay), Is.EqualTo((CompanyRole.Manager, 6000)), "un associé nomme un gérant");
            Do(yao, ActionKind.FireMember, koffi.Id);
            Assert.That(FirmSeen(koffi).Id, Is.Empty);
            FirmRefuses(koffi, ActionKind.TakeFromCompany, "", 1000, "pas d'entreprise");
        }

        // ---------------------------------------------------------------- Salaires

        /// <summary>Juste après minuit, heure du jeu : une journée entière devant soi.</summary>
        void ToMorning(params Phone[] fed)
        {
            for (int day = DayNow; day == DayNow;)
            {
                Feed(fed);
                Wait(30);
            }
            Wait(2);
        }

        CompanyMember StaffOf(Phone member) => FirmWith(member).Company.Find(member.Id);

        [Test]
        public void Firm_Wage_IsWonByServingAQuota_OncePerGameDay()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            Befriend(aya, koffi);
            Do(aya, ActionKind.OfferJob, koffi.Id + "|0|4", 5000);
            Assert.That(OffersSeen(koffi).Single().Quota, Is.EqualTo(4), "on lit le quota avant de dire oui");
            Do(koffi, ActionKind.AnswerCompany, OffersSeen(koffi).Single().Id, 1);
            Hire(aya, awa);
            Assert.That(FirmSeen(awa).Find(awa.Id).Quota, Is.EqualTo(10), "un jeu plus ancien ne dit pas de quota : celui du milieu");
            Fill(aya, 100000, 100000);
            ToFirm(aya, koffi, awa);
            ToMorning(aya, koffi, awa);
            StandAtFirm(koffi);
            StartWork(koffi);
            for (int served = 1; served <= 6; served++)
            {
                Assert.That(PaidTo(koffi, "Salaire : " + Garba), Is.EqualTo(served <= 4 ? 0 : 1), $"client {served}");
                Serve(koffi, NextOrder(koffi));
                Wait(1.1);
            }
            Assert.That((FirmSeen(koffi).Find(koffi.Id).Served, FirmSeen(koffi).Find(koffi.Id).IsPaid), Is.EqualTo((6, true)));
            Assert.That(FirmSeen(aya).ServedHere, Is.EqualTo(6), "ses clients comptent pour faire grandir l'entreprise");
            Assert.That(Heard(aya, "Koffi a rempli son quota"), Is.EqualTo(1));
            Do(koffi, ActionKind.WorkInCompany, "", 0);

            // Un jour sans travail n'est pas payé ; le suivant, tout recommence.
            ToMorning(aya, koffi, awa);
            Assert.That((FirmSeen(koffi).Find(koffi.Id).Served, FirmSeen(koffi).Find(koffi.Id).IsPaid), Is.EqualTo((0, false)));
            ToMorning(aya, koffi, awa);
            Assert.That((PaidTo(koffi, "Salaire : " + Garba), PaidTo(awa, "Salaire : " + Garba)), Is.EqualTo((1, 0)));
        }

        [TestCase(2, 5000, TestName = "Firm_Wage_IsFull_WhenMostAreServed")]
        [TestCase(6, 4250, TestName = "Firm_Wage_IsCut_WhenMostClientsLeave")]
        public void Firm_Wage_FollowsTheClients(int missed, int paid)
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            Fill(aya, 100000, 100000);
            ToFirm(aya, koffi);
            ToMorning(aya, koffi);
            StandAtFirm(koffi);
            CompanyMember member = StaffOf(koffi);
            (member.Quota, member.Served, member.Missed) = (5, 4, missed);
            StartWork(koffi);
            long before = WaveOf(koffi);
            Serve(koffi, NextOrder(koffi));
            Wait(1.1);
            Assert.That(WaveOf(koffi) - before, Is.EqualTo(paid));
        }

        [TestCase(true, 2500)]
        [TestCase(false, 0)]
        public void Firm_Wage_IsShared_OnlyWhenThereAreNoClientsLeft(bool isSoldOut, int paid)
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            Fill(aya, 100000, 100000);
            ToMorning(aya, koffi);
            (StaffOf(koffi).Served, FirmWith(aya).Company.SoldToday) = (5, isSoldOut ? 25000 : 3000);
            long before = WaveOf(koffi);
            ToMorning(aya, koffi);
            Assert.That(WaveOf(koffi) - before, Is.EqualTo(paid), "cinq clients sur dix");
        }

        [Test]
        public void Firm_OldContract_BecomesAGameDayContract_WithoutLosingItsPay()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            Hire(aya, koffi, 30000);
            Hire(aya, awa, 5000);
            Fill(aya, 100000);
            (StaffOf(koffi).Quota, StaffOf(koffi).Worked) = (0, 20);
            (StaffOf(awa).Quota, StaffOf(awa).Worked) = (0, 3);
            long koffiHad = WaveOf(koffi), awaHad = WaveOf(awa);
            ToMorning(aya, koffi, awa);
            Assert.That((WaveOf(koffi) - koffiHad, WaveOf(awa) - awaHad), Is.EqualTo((30000L, 0L)), "sa dernière journée réelle est payée");
            Assert.That((StaffOf(koffi).Pay, StaffOf(koffi).Quota, StaffOf(awa).Pay), Is.EqualTo((10000, 17, 2000)));
            Assert.That(Heard(koffi, "Nouveau contrat chez"), Is.EqualTo(1));
            ToMorning(aya, koffi, awa);
            Assert.That(WaveOf(koffi) - koffiHad, Is.EqualTo(30000), "une seule fois");
        }

        [Test]
        public void Firm_Contract_NeverHardens()
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            FirmRefuses(aya, ActionKind.SetMember, koffi.Id + "|0|11", 5000, "Un quota ne monte pas");
            FirmRefuses(aya, ActionKind.SetMember, koffi.Id + "|0|10", 4000, "Un salaire ne baisse pas");
            FirmRefuses(aya, ActionKind.SetMember, koffi.Id + "|0|10", 5000, "Rien n'a changé");
            Do(aya, ActionKind.SetMember, koffi.Id + "|0|6", 5000);
            Assert.That(FirmSeen(koffi).Find(koffi.Id).Quota, Is.EqualTo(6));
        }

        [Test]
        public void Firm_Client_WhoLeavesTiredOfWaiting_CountsAsLost()
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            Fill(aya, 100000, 100000);
            ToFirm(aya, koffi);
            StartWork(koffi);
            Do(koffi, ActionKind.WorkInCompany, "", 1);
            for (int second = 0; second < 60 && OrderSeen(koffi).Number == 0; second++) Wait(1);
            Serve(koffi, OrderSeen(koffi));
            for (int second = 0; second < 60 && OrderSeen(koffi).Missed == 0; second++) Wait(1);
            Assert.That((FirmSeen(koffi).Find(koffi.Id).Served, FirmSeen(koffi).Find(koffi.Id).Missed), Is.EqualTo((1, 1)));
            server.SaveAll();
            Restart(aya, koffi);
            Assert.That((FirmSeen(koffi).Find(koffi.Id).Served, FirmSeen(koffi).Find(koffi.Id).Missed), Is.EqualTo((1, 1)), "gardé après un redémarrage");
        }

        [Test]
        public void Firm_Shift_CountsRealMinutes_WithoutDoubling()
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            Fill(aya, 100000, 100000);
            ToFirm(aya, koffi);
            // Par morceaux de 40 secondes : le reste d'un service n'est pas perdu.
            for (int i = 0; i < 6; i++)
            {
                StartWork(koffi);
                Do(koffi, ActionKind.WorkInCompany, "", 1);
                for (int second = 0; second < 40; second++) Wait(1);
                Do(koffi, ActionKind.WorkInCompany, "", 0);
                Do(koffi, ActionKind.WorkInCompany, "", 0);
                Wait(20);
            }
            Assert.That(FirmSeen(koffi).Find(koffi.Id).Worked, Is.EqualTo(4));
        }

        [Test]
        public void Firm_OwedWage_IsPaidFirst_AsSoonAsMoneyComes([Values] bool isFired)
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi, 24000);
            StaffOf(koffi).Owed = 24000;
            ToPayday(aya, koffi);
            Assert.That((FirmSeen(koffi).Find(koffi.Id).Owed, FirmSeen(aya).MissedPays), Is.EqualTo((24000, 1)));
            if (isFired) Do(aya, ActionKind.FireMember, koffi.Id);
            server.SaveAll();
            Restart(aya, koffi);
            long before = WaveOf(koffi);
            Do(aya, ActionKind.PayIntoCompany, "", 23999);
            Assert.That(WaveOf(koffi) - before, Is.Zero, "un salaire se paie en entier");
            FirmRefuses(aya, ActionKind.TakeFromCompany, "", 23999, "salaires sont dus");
            Do(aya, ActionKind.PayIntoCompany, "", 1);
            Assert.That((WaveOf(koffi) - before, FirmSeen(aya).Till, FirmSeen(aya).MissedPays), Is.EqualTo((24000L, 0, 0)));
        }

        [Test]
        public void Firm_FailsAfterEightMissedPays_AndPersonalMoneyIsSafe()
        {
            Phone aya = Founder(isSociety: false), koffi = Backer("Koffi");
            Hire(aya, koffi, 50000, CompanyRole.Seller);
            for (int missed = 1; missed <= 8; missed++)
            {
                Assert.That(FirmSeen(aya).MissedPays, Is.EqualTo(missed - 1));
                StaffOf(koffi).Owed += 50000;
                ToPayday(aya, koffi);
            }
            Assert.That((FirmSeen(aya).Id, FirmSeen(koffi).Id), Is.EqualTo(("", "")));
            Assert.That(koffi.World.Wave.History.Where(line => line.label.StartsWith("Salaire : " + Garba)).Sum(line => line.amount), Is.EqualTo(350000), "le matériel repris paie les salaires");
            Assert.That(PaidTo(aya, "Fermeture"), Is.Zero);
            Assert.That(Heard(koffi, "350 000 F sur 400 000 F"), Is.EqualTo(1));
            aya.World.Wave.ReceivePot(1000000, "Test");
            FirmRefuses(aya, ActionKind.CreateCompany, "garba|3|Encore", 0, "Après une faillite");
            server.SaveAll();
            Restart(aya);
            FirmRefuses(aya, ActionKind.CreateCompany, "garba|3|Encore", 0, "Après une faillite");
        }

        [Test]
        public void Firm_Closing_PaysWagesFirst_ThenEveryShare()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            Partner(aya, koffi, 33, 0);
            Hire(aya, awa, 24000);
            Fill(aya, 100001);
            FirmWith(aya).Company.Find(awa.Id).Owed = 20000;
            string id = FirmSeen(aya).Id;
            (long a, long k, long w) = (WaveOf(aya), WaveOf(koffi), WaveOf(awa));
            Do(aya, ActionKind.CloseCompany);
            Do(aya, ActionKind.CloseCompany, number: aya.Actions);
            FirmRefuses(aya, ActionKind.CloseCompany, "", 0, "pas d'entreprise");
            // 350 000 de matériel et 100 001 de caisse, moins 20 000 de salaire.
            Assert.That((WaveOf(aya) - a, WaveOf(koffi) - k, WaveOf(awa) - w), Is.EqualTo((288101L, 141900L, 20000L)));
            Assert.That(FirmBook().Firms.Exists(firm => firm.Company.Id == id), Is.False);
            Do(aya, ActionKind.CreateCompany, "garba|3|" + Garba, 0);
            Assert.That(FirmSeen(aya).Name, Is.EqualTo(Garba), "le nom est rendu, et une fermeture n'est pas une faillite");
        }

        [Test]
        public void Firm_ClosingWithoutEnoughForTheWages_IsAFailure()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            Hire(aya, koffi);
            Hire(aya, awa);
            FirmWith(aya).Company.Find(koffi.Id).Owed = 300000;
            FirmWith(aya).Company.Find(awa.Id).Owed = 100000;
            (long a, long k, long w) = (WaveOf(aya), WaveOf(koffi), WaveOf(awa));
            Do(aya, ActionKind.CloseCompany);
            Assert.That((WaveOf(aya) - a, WaveOf(koffi) - k, WaveOf(awa) - w), Is.EqualTo((0L, 262500L, 87500L)));
            FirmRefuses(aya, ActionKind.CreateCompany, "garba|3|Encore", 0, "Après une faillite");
        }

        [Test]
        public void Firm_PartnerLeaving_WaitsForTheTill_ThenTakesHisPart()
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Partner(aya, koffi, 20, 10000);
            FirmRefuses(koffi, ActionKind.LeaveCompany, "", 0, "la caisse ne suffit pas");
            Fill(aya, 100000);
            long before = WaveOf(koffi);
            Do(koffi, ActionKind.LeaveCompany);
            Do(koffi, ActionKind.LeaveCompany, number: koffi.Actions);
            FirmRefuses(koffi, ActionKind.LeaveCompany, "", 0, "pas d'entreprise");
            // 20 % de 350 000 et de 100 000.
            Assert.That((WaveOf(koffi) - before, FirmSeen(aya).Till, FirmSeen(aya).Find(aya.Id).Shares), Is.EqualTo((90000L, 10000, 100)));
        }

        // ---------------------------------------------------------------- Le service

        (Phone Aya, Phone Koffi) Serving(int stock = 100000, bool isWorking = true)
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            Fill(aya, 0, stock);
            ToFirm(aya, koffi);
            if (isWorking) StartWork(koffi);
            return (aya, koffi);
        }

        [Test]
        public void Shift_PaysForWhatIsRight_AndOnlyOnce()
        {
            (Phone aya, Phone koffi) = Serving();
            int till = 0, stock = 100000;
            foreach (int right in new[] { 2, 1, -1, 0 })
            {
                CompanyOrder order = NextOrder(koffi);
                int price = CompanyKind.Find("garba").Items[order.Item].Price, item = right > 0 ? order.Item : (order.Item + 1) % 4, extra = right == 2 || right == -1 ? order.Extra : (order.Extra + 1) % 3;
                Serve(koffi, order, item * 8 + extra);
                Serve(koffi, order, order.Item * 8 + order.Extra);
                int earned = right == 2 ? price : right == 0 ? 0 : price / 2;
                till += earned;
                if (earned > 0) stock -= price;
                Wait(0.1);
                Assert.That((FirmWith(aya).Company.Till, FirmWith(aya).Company.Stock, FirmWith(aya).Company.SoldToday), Is.EqualTo((till, stock, till)));
            }
            Assert.That((OrderSeen(koffi).Served, OrderSeen(koffi).Missed, OrderSeen(koffi).Earned), Is.EqualTo((3, 1, till)));
            Assert.That(FirmSeen(aya).Journal.Count(line => line.Kind == EntryKind.Sales), Is.EqualTo(1), "une ligne par journée");

            CompanyOrder last = NextOrder(koffi);
            foreach ((string number, int answer) in new[] { ("", 0), ("0", 0), ((last.Number + 1).ToString(), 0), ("x", 0) }) Do(koffi, ActionKind.ServeOrder, number, answer);
            Do(aya, ActionKind.ServeOrder, last.Number.ToString(), last.Item * 8 + last.Extra);
            Assert.That(FirmWith(aya).Company.Till, Is.EqualTo(till), "ni un faux numéro, ni quelqu'un qui n'est pas en service");
            Serve(koffi, last, -1);
            Assert.That((FirmWith(aya).Company.Till, OrderSeen(koffi).Missed), Is.EqualTo((till, 2)));

            last = NextOrder(koffi);
            Wait(25);
            Serve(koffi, last);
            Assert.That((FirmWith(aya).Company.Till, OrderSeen(koffi).Missed), Is.EqualTo((till, 3)), "trop tard");
        }

        [Test]
        public void Shift_StopsAtTheDayLimit_AndPlayersStillBuy()
        {
            Phone awa = Backer("Awa");
            (Phone aya, Phone koffi) = Serving();
            ToFirm(awa);
            StartWork(aya);
            for (int i = 0; i < 1000 && FirmWith(aya).Company.SoldToday < 25000; i++)
            {
                Feed(aya, koffi, awa);
                Wait(1);
                foreach (Phone seller in new[] { aya, koffi })
                    if (OrderSeen(seller).Number != 0) Serve(seller, OrderSeen(seller));
                Assert.That(FirmWith(aya).Company.SoldToday, Is.LessThanOrEqualTo(25000));
                if (Heard(koffi, "La recette du jour est faite") > 0) break;
            }
            int sold = FirmWith(aya).Company.SoldToday;
            Assert.That(sold, Is.InRange(24501, 25000));
            Assert.That(OrderSeen(koffi).Earned + OrderSeen(aya).Earned, Is.EqualTo(sold), "les deux employés partagent la même limite");
            for (int i = 0; i < 30; i++) Wait(1);
            Assert.That((OrderSeen(koffi).Number, OrderSeen(aya).Number), Is.EqualTo((0, 0)));
            Assert.That(Heard(koffi, "La recette du jour est faite"), Is.EqualTo(1));
            Do(awa, ActionKind.BuyFromCompany, FirmSeen(aya).Id + "|1", 1);
            Assert.That((FirmWith(aya).Company.Till, FirmWith(aya).Company.SoldToday), Is.EqualTo((sold + 1000 - 5000 * PaidTo(koffi, "Salaire : "), sold)), LastNotice(awa));

            Feed(aya, koffi, awa);
            Wait(GameDay);
            Wait(1);
            Assert.That(FirmWith(aya).Company.SoldToday, Is.Zero);
            if (aya.Player.Shift == null) StandAtFirm(aya);
            if (aya.Player.Shift == null) StartWork(aya);
            NextOrder(aya);
        }

        [Test]
        public void Shift_TwoSellers_CannotSellTheLastStockTwice()
        {
            (Phone aya, Phone koffi) = Serving(1000);
            StartWork(aya);
            CompanyOrder first = NextOrder(aya), second = NextOrder(koffi);
            // Il ne reste que de quoi servir l'un des deux.
            int price = CompanyKind.Find("garba").Items[first.Item].Price;
            FirmWith(aya).Company.Stock = price;
            Serve(aya, first);
            Serve(koffi, second);
            Assert.That((FirmWith(aya).Company.Stock, FirmWith(aya).Company.Till), Is.EqualTo((0, price)));
            Assert.That(Told(koffi), Does.Contain("Plus assez de marchandises"));
            Assert.That((OrderSeen(koffi).Earned, OrderSeen(koffi).Missed), Is.EqualTo((0, 1)));
            for (int i = 0; i < 40; i++) Wait(1);
            Assert.That(Heard(koffi, "Plus de marchandises : personne"), Is.EqualTo(1), "dit une fois");
            Assert.That(OrderSeen(koffi).Number, Is.Zero);
        }

        [Test]
        public void Firm_TwoBuyers_CannotHaveTheLastDish()
        {
            Phone awa = Backer("Awa"), yao = Backer("Yao");
            (Phone aya, Phone koffi) = Serving(500);
            ToFirm(awa, yao);
            string item = FirmSeen(aya).Id + "|0";
            Do(awa, ActionKind.BuyFromCompany, item, 1);
            FirmRefuses(yao, ActionKind.BuyFromCompany, item, 1, "Plus assez de marchandises");
            Assert.That((FirmWith(aya).Company.Till, FirmWith(aya).Company.Stock), Is.EqualTo((500, 0)));
        }

        [TestCase("loin", "Va devant")]
        [TestCase("arrêté", "La police s'occupe de toi")]
        [TestCase("poursuivi", "police")]
        [TestCase("à terre", "Relève-toi")]
        [TestCase("renvoyé", "")]
        [TestCase("fermé", "")]
        [TestCase("rentré", "")]
        [TestCase("coupé", null)]
        [TestCase("reconnecté", null)]
        public void Shift_Ends_AndTheWaitingClientPaysNothing(string why, string told)
        {
            (Phone aya, Phone koffi) = Serving();
            for (int i = 0; i < 61; i++) Wait(1);
            CompanyOrder order = NextOrder(koffi);
            string id = FirmSeen(aya).Id;
            Firm firm = FirmWith(aya);
            Assert.That(FirmFacade(aya, id).OnShift, Is.EqualTo(1));
            switch (why)
            {
                case "loin": Move(koffi, 400f); break;
                case "arrêté": koffi.World.Law.Arrest("Pris."); break;
                case "poursuivi": koffi.Player.ChasedUntil = long.MaxValue; break;
                case "à terre": koffi.Player.Body = BodyState.Lying; break;
                case "renvoyé": Do(aya, ActionKind.FireMember, koffi.Id); break;
                case "fermé": Do(aya, ActionKind.CloseCompany); break;
                case "rentré": Do(koffi, ActionKind.GoHome); break;
                case "coupé": server.Disconnect(koffi.Player, koffi); break;
                case "reconnecté":
                    string token = koffi.Token;
                    koffi = Join("", token);
                    break;
            }
            Serve(koffi, order);
            Assert.That(firm.Company.SoldToday, Is.Zero, "la commande en cours est perdue");
            Wait(1);
            Assert.That((koffi.Player.Shift, firm.OnShift.Count), Is.EqualTo(((FirmShift)null, 0)));
            if (told != null)
            {
                Assert.That(OrderSeen(koffi).IsOnShift, Is.False);
                Assert.That(Heard(koffi, told), Is.GreaterThan(0));
            }
            if (why == "fermé")
            {
                Assert.That(FirmFacade(aya, id), Is.Null);
                return;
            }
            Assert.That(FirmFacade(aya, id).OnShift, Is.Zero);
            if (why != "renvoyé") Assert.That(firm.Company.Find(koffi.Id).Worked, Is.EqualTo(1), "la minute servie reste comptée");
        }

        [Test]
        public void Shift_IsRefused_WhenBusyFarOrFull()
        {
            Phone aya = Founder(kind: "garba"), koffi = Backer("Koffi"), awa = Backer("Awa");
            Hire(aya, koffi);
            Hire(aya, awa);
            FirmRefuses(koffi, ActionKind.WorkInCompany, "", 1, "Va devant");
            ToFirm(aya, koffi, awa);
            Move(koffi, 400f);
            FirmRefuses(koffi, ActionKind.WorkInCompany, "", 1, "Va devant");
            StandAtFirm(koffi);
            StartWork(aya, koffi);
            FirmRefuses(awa, ActionKind.WorkInCompany, "", 1, "Déjà 2 personnes");
            Do(koffi, ActionKind.WorkInCompany, "", 0);
            koffi.World.Law.Arrest("Pris.");
            FirmRefuses(koffi, ActionKind.WorkInCompany, "", 1, "prison");
            StartWork(awa);
        }

        // ---------------------------------------------------------------- Les vrais clients

        [Test]
        public void Firm_Customer_PaysOnce_InCashOrWithWave([Values] bool withWave)
        {
            Phone awa = Backer("Awa", 100000);
            (Phone aya, _) = Serving();
            ToFirm(awa);
            awa.World.Player.Needs[NeedType.Hunger] = 20f;
            (long wave, int cash) = (WaveOf(awa), awa.World.Money);
            string item = FirmSeen(aya).Id + "|1";
            Do(awa, ActionKind.BuyFromCompany, item, withWave ? 1 : 0);
            Do(awa, ActionKind.BuyFromCompany, item, withWave ? 1 : 0, number: awa.Actions);
            FirmRefuses(awa, ActionKind.BuyFromCompany, item, withWave ? 1 : 0, "Finis d'abord");
            Assert.That((wave - WaveOf(awa), FirmWith(aya).Company.Till, FirmWith(aya).Company.Stock), Is.EqualTo((withWave ? 1000L : 0L, 1000, 99000)));
            // Une envie exaucée peut rendre un peu de liquide.
            if (withWave) Assert.That(awa.World.Money, Is.GreaterThanOrEqualTo(cash));
            else Assert.That(awa.World.Money, Is.LessThan(cash));
            Assert.That(awa.World.Player.Needs[NeedType.Hunger], Is.EqualTo(75f).Within(1f));
            Wait(7);
            Do(awa, ActionKind.BuyFromCompany, item, 1);
            Assert.That(FirmWith(aya).Company.Till, Is.EqualTo(2000));
        }

        [Test]
        public void Firm_Customer_IsRefused_ForFree()
        {
            Phone awa = Backer("Awa", 100000);
            (Phone aya, Phone koffi) = Serving(isWorking: false);
            ToFirm(awa);
            string id = FirmSeen(aya).Id;
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 1, "Personne ne sert");
            StartWork(koffi);
            foreach (string forged in new[] { "", id, id + "|x", id + "|0|1" }) FirmRefuses(awa, ActionKind.BuyFromCompany, forged, 1, "Choisis un article");
            foreach (string forged in new[] { id + "|-1", id + "|4", id + "|2147483647" }) FirmRefuses(awa, ActionKind.BuyFromCompany, forged, 1, "n'existe pas");
            FirmRefuses(awa, ActionKind.BuyFromCompany, "autre|0", 1, "Personne ne sert");
            FirmRefuses(koffi, ActionKind.BuyFromCompany, id + "|0", 1, "Personne ne sert");
            Alter(awa, life => { life.money = 50000; life.dirtyMoney = 49501; });
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 0, "sans origine connue");
            Alter(awa, life => { life.money = 499; life.dirtyMoney = 0; });
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 0, "Pas assez de liquide");
            Alter(awa, life => { life.money = 50000; life.dirtyMoney = 49500; });
            Do(awa, ActionKind.BuyFromCompany, id + "|0", 0);
            Assert.That((awa.World.DirtyMoney, FirmWith(aya).Company.Till), Is.EqualTo((49500, 500)), "seul l'argent propre est parti");
            Wait(7);
            awa.World.Wave.TryPay((int)WaveOf(awa) - 499, "Folie");
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 1, "Il te manque 1 F");
            awa.World.Wave.ReceivePot(1000, "Test");
            BlockWave(awa);
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 1, "bloqué");
            FirmWith(aya).Company.Till = 2000000000;
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 1, "pleine");
            FirmWith(aya).Company.Till = 0;
            Move(awa, 400f);
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 0, "Personne ne sert");
        }

        [Test]
        public void Firm_Facade_IsHidden_WhenTheBossAndAPasserbyAreBlocked([Values] bool isBossBlocking)
        {
            Phone awa = Backer("Awa", 100000);
            (Phone aya, Phone koffi) = Serving();
            ToFirm(awa);
            string id = FirmSeen(aya).Id;
            Assert.That(FirmFacade(awa, id)?.Name, Is.EqualTo(Garba));
            (Phone by, Phone other) = isBossBlocking ? (aya, awa) : (awa, aya);
            Do(by, ActionKind.Block, other.Id);
            Assert.That(FirmFacade(awa, id), Is.Null);
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 1, "Personne ne sert");
            // Un service qui s'arrête ne la fait pas revenir.
            Do(koffi, ActionKind.WorkInCompany, "", 0);
            Wait(1.1);
            Do(awa, ActionKind.GoHome);
            Do(awa, ActionKind.GoOut);
            Assert.That(FirmFacade(awa, id), Is.Null);
            Do(by, ActionKind.Unblock, other.Id);
            Assert.That(FirmFacade(awa, id)?.Name, Is.EqualTo(Garba), "le pardon la montre de nouveau");
        }

        [Test]
        public void Firm_BlockedSeller_CannotSell_ButAColleagueCan()
        {
            Phone awa = Backer("Awa", 100000);
            (Phone aya, Phone koffi) = Serving();
            ToFirm(awa);
            string id = FirmSeen(aya).Id;
            Do(koffi, ActionKind.Block, awa.Id);
            koffi.Packets.Clear();
            Assert.That(FirmFacade(awa, id), Is.Not.Null, "l'entreprise n'est pas à lui");
            FirmRefuses(awa, ActionKind.BuyFromCompany, id + "|0", 1, "Personne ne sert");
            StartWork(aya);
            Do(awa, ActionKind.BuyFromCompany, id + "|0", 1);
            Assert.That(FirmWith(aya).Company.Till, Is.EqualTo(500), LastNotice(awa));
            Assert.That(Heard(koffi, "Awa"), Is.Zero);
        }

        [Test]
        public void Firm_BlockedColleagues_KeepTheContract_WithoutNamingEachOther()
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi, role: CompanyRole.Manager);
            Fill(aya, 100000);
            Do(koffi, ActionKind.Block, aya.Id);
            Assert.That(FirmSeen(koffi).Id, Is.Not.Empty);
            aya.Packets.Clear();
            long before = WaveOf(koffi);
            Do(koffi, ActionKind.TakeFromCompany, "", 10000);
            Assert.That(WaveOf(koffi) - before, Is.EqualTo(10000));
            Assert.That((Heard(aya, "Koffi"), Heard(aya, "Quelqu'un de l'équipe retire")), Is.EqualTo((0, 1)));
        }

        // ---------------------------------------------------------------- Dans la rue

        [Test]
        public void Firm_ShowsOneFacade_ForTwoMembers_UntilTheLastLeaves()
        {
            Phone awa = Backer("Awa");
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            ToFirm(awa);
            string id = FirmSeen(aya).Id;
            Assert.That(FirmFacade(awa, id), Is.Null, "personne de l'équipe n'est dehors");
            ToFirm(aya, koffi);
            Assert.That(awa.Player.Instance.Shops.Values.Count(shop => shop.Firm != null), Is.EqualTo(1));
            int plot = FirmFacade(awa, id).Plot;
            Do(aya, ActionKind.GoHome);
            Wait(1.1);
            Assert.That(FirmFacade(awa, id).Plot, Is.EqualTo(plot), "elle ne bouge pas");
            Quit(koffi);
            Assert.That(FirmFacade(awa, id), Is.Null);
            Assert.That(awa.Player.Instance.Shops, Is.Empty);
        }

        /// <summary>Chaque parcelle libre de cette rue est prise par ce joueur, locataire ou propriétaire.</summary>
        static int[] FillStreet(Phone who)
        {
            Instance street = who.Player.Instance;
            int[] free = Enumerable.Range(0, Plots.CommonCount(StreetMap.Of("yopougon"))).Where(plot => !street.Houses.ContainsKey(plot) && !street.Shops.ContainsKey(plot)).ToArray();
            foreach (int plot in free) street.Houses[plot] = who.Player;
            return free;
        }

        [Test]
        public void Firm_InAFullStreet_StillWorks_AndTakesTheFirstFreePlace()
        {
            Phone awa = Backer("Awa", 100000), aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            Fill(aya, 0, 100000);
            string id = FirmSeen(aya).Id;
            ToStreet(awa);
            foreach (Phone phone in new[] { awa, aya, koffi }) Alter(phone, life => life.isOwner = true);
            int[] taken = FillStreet(awa);
            foreach (Phone phone in new[] { aya, koffi }) ToStreet(phone);
            Wait(1.1);
            Assert.That(awa.Player.Instance.Shops, Is.Empty, "un propriétaire ne laisse pas sa place");
            Assert.That(FirmFacade(awa, id), Is.Null);
            Gather(awa, koffi, aya);
            StartWork(koffi);
            Do(awa, ActionKind.BuyFromCompany, id + "|0", 1);
            Assert.That(FirmWith(aya).Company.Till, Is.EqualTo(500), LastNotice(awa));

            // La parcelle la plus loin de l'endroit où ils servent.
            int freed = taken.OrderByDescending(plot => StreetMap.Distance(Plots.Of(StreetMap.Of("yopougon"))[plot].Door, StreetMap.Of("yopougon").Places[0].Entrance)).First();
            awa.Player.Instance.Houses.Remove(freed);
            Wait(1.1);
            Assert.That(FirmFacade(awa, id).Plot, Is.EqualTo(freed));
            Wait(1.1);
            Assert.That(koffi.Player.Shift, Is.Null, "la porte existe maintenant : il faut aller devant");
        }

        [Test]
        public void Firm_InAFullStreet_TakesThePlaceOfATenant()
        {
            Phone awa = Backer("Awa"), yao = Backer("Yao"), aya = Founder();
            string id = FirmSeen(aya).Id;
            foreach (Phone phone in new[] { awa, yao }) ToStreet(phone);
            Alter(yao, life => life.isOwner = true);
            // Seule Awa loue : tout le reste est à un propriétaire.
            Instance street = awa.Player.Instance;
            HideHouseOf(aya);
            FillStreet(yao);
            int plot = awa.Player.Plot;
            Assert.That(street.Houses[plot], Is.SameAs(awa.Player));
            ToStreet(aya);
            Assert.That(FirmFacade(yao, id).Plot, Is.EqualTo(plot));
            Assert.That((street.Houses.ContainsKey(plot), awa.Player.Street), Is.EqualTo((false, (Instance)null)));
        }

        void HideHouseOf(Phone phone) => typeof(GameServer).GetMethod("HideHouse", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(server, new object[] { phone.Player });

        [Test]
        public void Firm_KeepsItsPlace_WhenAMansionArrives_AndMovesForABuilding([Values] bool isBuilding)
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            FirmWith(aya).Company.CommuneId = "bingerville";
            foreach (Phone phone in new[] { aya, koffi })
            {
                ToStreet(phone);
                Do(phone, ActionKind.GoHome);
                Do(phone, ActionKind.MoveHome, "bingerville", (int)HousingType.Studio);
                Do(phone, ActionKind.GoOut);
            }
            Wait(1.1);
            Instance street = aya.Player.Instance;
            Assert.That(koffi.Player.Instance, Is.SameAs(street));
            string id = FirmSeen(aya).Id;
            // Posée à l'endroit même où l'autre va se dresser.
            StreetMap map = StreetMap.Of("bingerville");
            int estate = isBuilding ? Plots.CommonCount(map) : Plots.EstateOf(map, koffi.Id), plot = Plots.Of(map)[estate].Covers[0];
            Firm firm = FirmWith(aya);
            Assert.That(firm.Streets.Remove(street, out int old));
            street.Shops.Remove(old, out StreetShop shop);
            if (street.Houses.TryGetValue(plot, out Player tenant)) MoveHouse(tenant, street, map);
            firm.Streets[street] = plot;
            street.Shops[plot] = shop;

            // Leurs téléphones n'ont pas vu ce déplacement-là.
            koffi.Packets.Clear();

            if (isBuilding)
            {
                var state = (PropertyState)HiddenOf(server, "PropertiesNow");
                BuildingKind kind = BuildingKind.Find("immeuble2");
                var one = new Property { Id = "bien", CommuneId = "bingerville", KindId = kind.Id, Size = kind.Size, Stage = BuildStage.Finished };
                one.Units.AddRange(Enumerable.Range(0, kind.Units).Select(_ => new Tenancy()));
                one.Paid = one.Cost;
                var holding = new Holding { Number = 1, OwnerId = koffi.Id, Property = one };
                state.Holdings.Add(holding);
                typeof(GameServer).GetMethod("Index", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(server, new object[] { holding });
                typeof(GameServer).GetMethod("SyncBuildings", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(server, new object[] { server.DistrictOf("bingerville") });
            }
            else
            {
                Mansion mansion = Mansions.All.First(home => home.CommuneId == "bingerville");
                Do(koffi, ActionKind.GoHome);
                koffi.World.EarnSale(2 * mansion.Price, "Vente");
                Do(koffi, ActionKind.BuyHome, "bingerville", Offer(mansion.Type, 0));
                Assert.That(koffi.World.Housing, Is.EqualTo(mansion.Type), LastNotice(koffi));
                Do(koffi, ActionKind.GoOut);
            }
            for (int i = 0; i < 8; i++) Wait(1);
            int now1 = firm.Streets[street];
            Assert.That(street.Shops.Where(other => other.Value.Firm == firm).Select(other => other.Key), Is.EqualTo(new[] { now1 }), "une seule fois");
            Assert.That(street.Houses.ContainsKey(now1), Is.False, "personne n'habite dedans");
            int above = Plots.Of(map)[now1].CoveredBy;
            Assert.That(above < 0 || !street.Houses.ContainsKey(above) && !street.Buildings.ContainsKey(above), "rien n'est posé dessus");
            if (isBuilding)
            {
                Assert.That(street.Buildings.ContainsKey(estate));
                Assert.That(now1, Is.Not.EqualTo(plot));
                Assert.That(FirmFacade(koffi, id).Plot, Is.EqualTo(now1));
            }
            else Assert.That(now1, Is.EqualTo(plot), "une maison ne chasse pas une entreprise");
        }

        static void MoveHouse(Player tenant, Instance street, StreetMap map)
        {
            street.Houses.Remove(tenant.Plot);
            tenant.Plot = Enumerable.Range(0, Plots.CommonCount(map)).First(plot => !street.Houses.ContainsKey(plot) && !street.Shops.ContainsKey(plot) && Plots.Of(map)[plot].CoveredBy < 0);
            street.Houses[tenant.Plot] = tenant;
        }

        // ---------------------------------------------------------------- Pannes et redémarrage

        [Test]
        public void Firm_ComesBackIntact_AfterARestart()
        {
            Phone aya = Founder(), koffi = Backer("Koffi"), awa = Backer("Awa");
            Hire(aya, koffi, 7000, CompanyRole.Manager);
            Partner(aya, awa, 12, 34567);
            Do(aya, ActionKind.StockCompany, "", 1200);
            FirmWith(aya).Company.Find(koffi.Id).Worked = 9;
            WriteFirms();
            byte[] Seen(Phone phone)
            {
                Do(phone, ActionKind.AskCompany);
                return phone.Packets.Last(packet => packet[0] == (byte)ServerMessage.Company);
            }
            byte[][] before = { Seen(aya), Seen(koffi), Seen(awa) };
            long money = WaveOf(aya, koffi, awa);
            server.SaveAll();
            Restart(aya, koffi, awa);
            Assert.That(new[] { Seen(aya), Seen(koffi), Seen(awa) }, Is.EqualTo(before));
            Assert.That(WaveOf(aya, koffi, awa), Is.EqualTo(money));
        }

        /// <summary>Un disque qui lâche après ce nombre d'écritures, comptes et registres ensemble.</summary>
        sealed class FirmDisk : IStore
        {
            readonly FileStore store;
            public int Left = int.MaxValue;
            public FirmDisk(string folder) => store = new FileStore(folder);
            public Account FindByToken(string tokenHash) => store.FindByToken(tokenHash);
            public Account Find(string id) => store.Find(id);
            public Account FindByGoogle(string googleId) => store.FindByGoogle(googleId);
            public void Load(Action<Account> visit) => store.Load(visit);
            public void Rest() => store.Rest();
            public void Add(Report report) => store.Add(report);
            public string LoadCivic() => store.LoadCivic();
            public string LoadProperties() => store.LoadProperties();
            public string LoadFirms() => store.LoadFirms();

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

            public void SaveProperties(string json)
            {
                Count();
                store.SaveProperties(json);
            }

            public void SaveFirms(string json)
            {
                Count();
                store.SaveFirms(json);
            }
        }

        FirmDisk OpenFirmDisk()
        {
            var disk = new FirmDisk(folder);
            server = new GameServer(disk, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now, new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false };
            return disk;
        }

        /// <summary>Revient sans rien faire d'autre : la prochaine demande peut être celle que le téléphone n'a pas vue confirmée.</summary>
        void Rejoin(Phone phone)
        {
            Phone back = Join("", phone.Token);
            Assert.That(back.Player, Is.Not.Null);
            (phone.Player, phone.Actions) = (back.Player, back.Actions);
            phone.Packets.Clear();
            phone.Packets.AddRange(back.Packets);
            phone.Player.Connection = phone;
        }

        /// <summary>Joue une scène sur un disque qui lâche après ce nombre d'écritures, et décrit ce qui reste après un dernier redémarrage.</summary>
        string PlayFirm(string scene, int writes, bool isRestarted, out bool hasFailed)
        {
            now = SharedTime.Epoch.AddDays(100);
            FirmDisk disk = OpenFirmDisk();
            bool isDraft = scene.StartsWith("honoraires"), isPayday = scene is "paie" or "faillite";
            Phone aya = scene == "création" || isDraft ? Backer("Aya") : Founder(), koffi = Backer("Koffi"), third = isDraft ? Lawyer() : Backer("Awa");
            Phone[] all = { aya, koffi, third };
            if (scene != "création" && !isDraft)
            {
                Partner(aya, koffi, 20, 0);
                Hire(aya, third, 24000);
                Fill(aya, 500001, 100000);
            }
            (Phone actor, ActionKind kind, string text, int value) = (aya, default(ActionKind), "", 0);
            switch (scene)
            {
                case "création": (kind, text, value) = (ActionKind.CreateCompany, "garba|3|" + Garba, 1); break;
                case "versement": (kind, value) = (ActionKind.PayIntoCompany, 12345); break;
                case "retrait": (actor, kind, value) = (koffi, ActionKind.TakeFromCompany, 50000); break;
                case "partage": (kind, value) = (ActionKind.ShareProfit, 100001); break;
                case "stock": (kind, value) = (ActionKind.StockCompany, 50000); break;
                case "départ": (actor, kind) = (koffi, ActionKind.LeaveCompany); break;
                case "renvoi":
                    FirmWith(aya).Company.Find(third.Id).Served = 5;
                    WriteFirms();
                    (kind, text) = (ActionKind.FireMember, third.Id);
                    break;
                case "fermeture": kind = ActionKind.CloseCompany; break;
                case "parts":
                    Do(aya, ActionKind.OfferShares, koffi.Id + "|10", 77777);
                    (actor, kind, text, value) = (koffi, ActionKind.AnswerCompany, OffersSeen(koffi).Single().Id, 1);
                    break;
                case "paie":
                case "faillite":
                    Company one = FirmWith(aya).Company;
                    if (scene == "faillite") (one.Till, one.MissedPays, one.Find(third.Id).Owed) = (0, 7, 100000);
                    WriteFirms();
                    break;
                case "honoraires prêt":
                case "honoraires travail":
                    Befriend(aya, koffi);
                    foreach (Phone phone in new[] { aya, koffi }) ToStreet(phone);
                    Gather(all);
                    Draft(third, aya, koffi, scene.EndsWith("prêt") ? DealKind.Loan : DealKind.Work, 20000);
                    Do(aya, ActionKind.AnswerDeal, PapersOf(aya).Deals.Single().Id, 1);
                    (actor, kind, text, value) = (koffi, ActionKind.AnswerDeal, PapersOf(koffi).Deals.Single().Id, 1);
                    break;
            }
            Wait(1.1);
            Wait(6);
            if (isPayday)
                while (DayNow % GameClock.DaysPerPayday != 0 || SharedTime.At(now) % GameClock.MinutesPerDay < GameClock.MinutesPerDay - 60)
                {
                    Feed(all);
                    Wait(GameDay / 24);
                }
            if (isPayday)
            {
                // Plus un client ce jour-là : la moitié du quota servie donne la moitié de la paie.
                Company one = FirmWith(aya).Company;
                (one.SoldToday, one.Find(third.Id).Served) = (one.Stage.DayLimit, 5);
                WriteFirms();
            }
            server.SaveAll();
            long[] start = all.Select(phone => WaveOf(phone)).ToArray();
            int number = actor.Actions + 1;
            disk.Left = writes;
            try
            {
                if (isPayday)
                {
                    Feed(all);
                    Wait(GameDay / 24 + 1);
                    for (int i = 0; i < 3; i++) Wait(1.1);
                }
                else Do(actor, kind, text, value, number);
            }
            catch (IOException) { }
            hasFailed = disk.Left < 0;
            disk.Left = int.MaxValue;
            if (isRestarted)
            {
                OpenFirmDisk();
                foreach (Phone phone in all) Rejoin(phone);
                if (!isPayday && actor.Player.Account.LastAction < number)
                {
                    if (scene == "création")
                    {
                        Do(actor, ActionKind.GoOut);
                        ToDesk(actor);
                        number = ++actor.Actions;
                    }
                    Do(actor, kind, text, value, number);
                }
            }
            if (!isPayday) Do(actor, kind, text, value, number);
            // Sans confirmation, le joueur appuie de nouveau.
            if (isDraft) Do(actor, kind, text, value, actor.Actions = Math.Max(actor.Actions, number) + 1);
            foreach (double seconds in new[] { 1.1, 1.1, 6, 6 }) Wait(seconds);
            server.SaveAll();
            OpenFirmDisk();
            foreach (Phone phone in all) Rejoin(phone);
            for (int i = 0; i < 3; i++) Wait(1.1);
            IEnumerable<string> lines = all.Select((phone, i) => $"{phone.Player.Account.Name} {WaveOf(phone) - start[i]} en attente {phone.Player.Account.FirmPayments.Count} {phone.Player.Account.Owed.Count}")
                .Concat(FirmBook().Firms.Select(firm => $"{firm.Company.Name} caisse {firm.Company.Till} stock {firm.Company.Stock} paies manquées {firm.Company.MissedPays} dettes {firm.Debts.Values.Sum()} "
                    + string.Join(",", firm.Company.Team.Select(member => $"{member.Name} {member.Role} {member.Shares} {member.Owed} {member.Worked}")) + $" journal {string.Join(",", firm.Company.Journal.Select(line => $"{line.Kind} {line.Amount}"))}"));
            if (isDraft) lines = lines.Concat(new[] { aya, koffi }.Select(phone => string.Join(",", PapersOf(phone).Deals.Select(deal => $"{deal.Kind} {deal.State} {deal.Amount} {deal.Fee}"))));
            return string.Join("\n", lines.Append($"versements {FirmBook().Payouts.Count} faillites {FirmBook().Failures.Count} déclarations {string.Join(",", FirmHall.Ledger.Where(line => line.Text == "Déclaration d'entreprise").Select(line => line.Amount))}"));
        }

        /// <summary>Le disque lâche après chaque écriture possible, puis revient ou le serveur redémarre : il reste exactement ce qui reste sans panne.</summary>
        [Test]
        public void Firm_NeitherLosesNorDoublesMoney_WhenTheDiskFails(
            [Values("création", "versement", "retrait", "partage", "stock", "départ", "renvoi", "fermeture", "parts", "paie", "faillite", "honoraires travail")] string scene, [Values] bool isRestarted) => FailEverywhere(scene, isRestarted);

        [Test]
        public void Draft_LoanAndFee_ArePaidOnce_WhenTheServerIsCut() => FailEverywhere("honoraires prêt", true);

        [Test]
        public void Draft_LoanAndFee_ArePaidOnce_WhenTheDiskFailsAMoment() => FailEverywhere("honoraires prêt", false);

        void FailEverywhere(string scene, bool isRestarted)
        {
            string home = folder;
            try
            {
                folder = Path.Combine(home, "sans");
                string expected = PlayFirm(scene, int.MaxValue, false, out _);
                TestContext.WriteLine(expected);
                int failures = 0;
                bool hasFailed = true;
                for (int writes = 0; hasFailed; writes++)
                {
                    Assert.That(writes, Is.LessThan(40));
                    folder = Path.Combine(home, "panne" + writes);
                    Assert.That(PlayFirm(scene, writes, isRestarted, out hasFailed), Is.EqualTo(expected), $"{scene}, panne après {writes} écritures");
                    if (hasFailed) failures++;
                }
                Assert.That(failures, Is.GreaterThanOrEqualTo(scene == "stock" ? 1 : 2), "la panne est passée entre le compte et le registre");
            }
            finally { folder = home; }
        }

        /// <summary>Le liquide gagné par des souhaits, d'après les messages reçus.</summary>
        static int Wishes(Phone phone) => phone.All(ServerMessage.Notice).Select(packet => System.Text.RegularExpressions.Regex.Match(Plain(packet.Text()), @"^Souhait réalisé.* et (\d+) F")).Where(match => match.Success).Sum(match => int.Parse(match.Groups[1].Value));

        /// <summary>Un achat interrompu : le plat est payé et la caisse le reçoit, ou rien ne s'est passé.</summary>
        [Test]
        public void Firm_Customer_IsNeverChargedForNothing_WhenTheDiskFails([Values] bool withWave, [Values] bool isRestarted)
        {
            string home = folder;
            var ends = new HashSet<bool>();
            try
            {
                bool hasFailed = true;
                for (int writes = 0; hasFailed; writes++)
                {
                    Assert.That(writes, Is.LessThan(20));
                    folder = Path.Combine(home, "panne" + writes);
                    now = SharedTime.Epoch.AddDays(100);
                    FirmDisk disk = OpenFirmDisk();
                    Phone awa = Backer("Awa", 100000);
                    (Phone aya, _) = Serving();
                    ToFirm(awa);
                    Do(awa, ActionKind.BuyFromCompany, FirmSeen(aya).Id + "|0", withWave ? 1 : 0);
                    // Le premier achat a exaucé les envies : elles ne se mêlent plus aux comptes.
                    for (int i = 0; i < 8; i++) Wait(1);
                    server.SaveAll();
                    int Purse(Phone phone) => withWave ? phone.World.Wave.Balance : phone.World.Money;
                    int before = Purse(awa), till = FirmWith(aya).Company.Till, stock = FirmWith(aya).Company.Stock, number = awa.Actions + 1;
                    string item = FirmSeen(aya).Id + "|0";
                    awa.Packets.Clear();
                    disk.Left = writes;
                    try { Do(awa, ActionKind.BuyFromCompany, item, withWave ? 1 : 0, number); }
                    catch (IOException) { }
                    int early = isRestarted ? Wishes(awa) : 0;
                    hasFailed = disk.Left < 0;
                    disk.Left = int.MaxValue;
                    if (isRestarted)
                    {
                        OpenFirmDisk();
                        foreach (Phone phone in new[] { awa, aya }) Rejoin(phone);
                    }
                    if (awa.Player.Account.LastAction < number) Do(awa, ActionKind.BuyFromCompany, item, withWave ? 1 : 0, number);
                    Do(awa, ActionKind.BuyFromCompany, item, withWave ? 1 : 0, number);
                    for (int i = 0; i < 8; i++) Wait(1);
                    // Un souhait exaucé rapporte du liquide, gardé ou non selon ce que le disque a écrit.
                    int got = FirmWith(aya).Company.Till - till, paid = before - Purse(awa);
                    if (!withWave && paid != got) paid += Wishes(awa);
                    if (!withWave && paid != got) paid += early;
                    Assert.That((paid, stock - FirmWith(aya).Company.Stock), Is.EqualTo((got, got)), $"panne après {writes} écritures");
                    Assert.That(paid, Is.EqualTo(0).Or.EqualTo(500));
                    Assert.That(awa.Player.Account.FirmPayments, Is.Empty);
                    ends.Add(paid > 0);
                }
                Assert.That(ends, Does.Contain(true));
            }
            finally { folder = home; }
        }

        [Test]
        public void Firm_AcceptsNothing_WhileTheDiskRefuses()
        {
            FirmDisk disk = OpenFirmDisk();
            Phone aya = Founder();
            long before = WaveOf(aya);
            disk.Left = 0;
            try { Do(aya, ActionKind.PayIntoCompany, "", 10000); }
            catch (IOException) { }
            foreach (int amount in new[] { 20000, 30000 })
                try { Do(aya, ActionKind.PayIntoCompany, "", amount); }
                catch (IOException) { }
            Assert.That(before - WaveOf(aya), Is.EqualTo(10000), "rien de neuf tant que le premier versement n'est pas écrit");
            Assert.That(Told(aya), Does.Contain("bloqués"));
            disk.Left = int.MaxValue;
            for (int i = 0; i < 6; i++) Wait(1.1);
            Assert.That((FirmWith(aya).Company.Till, before - WaveOf(aya)), Is.EqualTo((10000, 10000L)));
        }

        /// <summary>Trois joueurs font n'importe quoi, toujours dans le même ordre : aucun franc n'apparaît ni ne disparaît.</summary>
        [Test]
        public void Firm_TotalMoney_IsConserved([Values(1, 2, 3, 4)] int seed)
        {
            var random = new Random(seed);
            Phone aya = Founder(kind: "maquis"), koffi = Backer("Koffi"), awa = Backer("Awa"), yao = Backer("Yao", 500000);
            Phone[] all = { aya, koffi, awa, yao };
            foreach (Phone phone in new[] { koffi, awa }) Befriend(aya, phone);
            ToFirm(all);
            int sold = 0, moved = 0;
            long spent = 0;
            string id = FirmSeen(aya).Id;
            long Everything()
            {
                Company one = FirmBook().Firms.Single().Company;
                return WaveOf(all) + one.Till + FirmBook().Payouts.Sum(payout => (long)payout.Amount);
            }
            long total = Everything();
            for (int step = 0; step < 400; step++)
            {
                Phone actor = all[random.Next(3)], other = all[random.Next(3)];
                int amount = random.Next(4) == 0 ? random.Next(-10, 2) : random.Next(1, 200000);
                Company one = FirmWith(aya).Company;
                int till = one.Till, stock = one.Stock;
                (ActionKind kind, string text, int value) = random.Next(12) switch
                {
                    0 => (ActionKind.PayIntoCompany, "", amount),
                    1 => (ActionKind.TakeFromCompany, "", amount),
                    2 => (ActionKind.ShareProfit, "", amount),
                    3 => (ActionKind.StockCompany, "", amount / 100 * 100),
                    4 => (ActionKind.OfferJob, $"{other.Id}|{random.Next(2)}", random.Next(2000, 9000)),
                    5 => (ActionKind.OfferShares, $"{other.Id}|{random.Next(1, 30)}", Math.Max(0, amount)),
                    6 or 7 => (ActionKind.AnswerCompany, OffersSeen(actor).FirstOrDefault()?.Id ?? "", 1),
                    8 => (ActionKind.LeaveCompany, "", 0),
                    9 => (ActionKind.FireMember, other.Id, 0),
                    10 => (ActionKind.WorkInCompany, "", 1),
                    _ => (ActionKind.BuyFromCompany, $"{id}|{random.Next(4)}", 1)
                };
                if (kind == ActionKind.BuyFromCompany) actor = yao;
                CompanyRole role = one.Find(actor.Id)?.Role ?? CompanyRole.Seller;
                long purse = WaveOf(actor);
                Do(actor, kind, text, value);
                // Verser dans la caisse d'un autre coûte un pour cent, perdu pour tous.
                if (kind == ActionKind.PayIntoCompany && WaveOf(actor) != purse) spent += Company.DepositFee(role, value);
                if (random.Next(2) == 0) Do(actor, kind, text, value, number: actor.Actions);
                if (kind == ActionKind.StockCompany) spent += Company.StockCost(Math.Max(0, one.Stock - stock));
                foreach (Phone seller in all.Where(phone => phone.Player.Shift != null && OrderSeen(phone).Number != 0))
                {
                    int today = one.SoldToday;
                    Serve(seller, OrderSeen(seller));
                    sold += one.SoldToday - today;
                }
                if (one.Till != till) moved++;
                Assert.That(Everything(), Is.EqualTo(total + sold - spent), $"étape {step} : {kind} « {text} » {value}");
                Assert.That((one.Till >= 0, one.Stock >= 0, one.Team.Sum(member => member.Shares), one.Find(aya.Id).Shares >= 51), Is.EqualTo((true, true, 100, true)), $"étape {step} : {kind}");
                Wait(random.Next(1, 12));
                if (step % 20 == 0)
                {
                    Feed(all);
                    StandAtFirm(all);
                }
            }
            Assert.That(moved, Is.GreaterThan(40), "la caisse a vraiment servi");
            Assert.That(sold, Is.GreaterThan(0));
            Do(aya, ActionKind.CloseCompany);
            for (int i = 0; i < 3; i++) Wait(1.1);
            Assert.That(WaveOf(all), Is.EqualTo(total + sold - spent + 2100000), "et 70 % du matériel à la fermeture");
        }

        // ---------------------------------------------------------------- La ville des jeunes

        Phone YoungBacker(string name)
        {
            Phone phone = Equip(JoinYoung(name));
            phone.World.Wave.ReceivePot(5000000, "Test");
            return ToDesk(Trusted(phone), youth);
        }

        [Test]
        public void Firm_OfTheYoung_IsNamedFromTheLists()
        {
            OpenTowns();
            Phone awa = YoungBacker("Awa"), ali = YoungBacker("Ali");
            foreach (string bad in new[] { "Mon Nom", "0", "0|8", "6|0", "-1|0", "0|1|2" })
            {
                Do(awa, ActionKind.CreateCompany, "garba|3|" + bad, 0, on: youth);
                Assert.That(Told(awa), Does.Contain("dans la liste"), bad);
            }
            foreach (Phone phone in new[] { awa, ali }) Do(phone, ActionKind.CreateCompany, "garba|3|0|1", 1, on: youth);
            Assert.That((FirmSeen(awa).Name, FirmSeen(ali).Name), Is.EqualTo(("Chez Babi", "Chez Babi 2")));
        }

        [Test]
        public void Firm_OfOneWhoComesOfAge_IsClosedOrLeft_ToTheFranc([Values] bool isBoss)
        {
            OpenTowns();
            Phone awa = YoungBacker("Awa"), ali = YoungBacker("Ali");
            Do(awa, ActionKind.CreateCompany, "garba|3|0|1", 1, on: youth);
            Do(awa, ActionKind.AskFriend, ali.Id, on: youth);
            Do(ali, ActionKind.AcceptFriend, awa.Id, on: youth);
            Do(awa, ActionKind.OfferShares, ali.Id + "|20", 200001, on: youth);
            Do(ali, ActionKind.AnswerCompany, OffersSeen(ali).Single().Id, 1, on: youth);
            Assert.That(FirmSeen(ali).Till, Is.EqualTo(200001), LastNotice(ali));
            (Phone leaving, Phone staying) = isBoss ? (awa, ali) : (ali, awa);
            long gone = WaveOf(leaving), kept = WaveOf(staying);
            leaving.Player.Account.IsAdult = true;
            for (int i = 0; i < 4; i++) TickBoth(6);
            Phone back = Join("", leaving.Token);
            Assert.That(back.Player, Is.Not.Null);
            Assert.That(FirmSeen(back).Id, Is.Empty);
            int part = 110000, rest = 350000 + 200001 - part;
            Assert.That((WaveOf(back) - gone, WaveOf(staying) - kept), Is.EqualTo(isBoss ? ((long)rest, (long)part) : (part, 0L)));
            if (isBoss) Assert.That(FirmSeen(staying).Id, Is.Empty);
            else Assert.That((FirmSeen(staying).Till, FirmSeen(staying).Team.Single().Shares), Is.EqualTo((200001 - part, 100)));
        }

        // ---------------------------------------------------------------- Contrats d'avocat

        Phone Lawyer() => Equip(OnDuty("Yao", "avocat"));

        static string DraftText(Phone from, Phone to, DealKind kind, int? amount = null, int? length = null, string task = "Balayer la cour") =>
            from.Id + "|" + new Terms { ToId = to.Id, Kind = kind, Amount = amount ?? (kind == DealKind.Loan ? 1000000 : 5000), Length = length ?? (kind == DealKind.Loan ? 5 : 10), Task = task }.Encode();

        void Draft(Phone lawyer, Phone from, Phone to, DealKind kind, int fee)
        {
            Do(lawyer, ActionKind.DraftDeal, DraftText(from, to, kind), fee);
            Assert.That((PapersOf(from).Deals.Count, PapersOf(to).Deals.Count), Is.EqualTo((1, 1)), LastNotice(lawyer));
        }

        (Phone Aya, Phone Koffi, Phone Yao) WithLawyer(int wave = 3000000)
        {
            Phone aya = Trusted(Equip(JoinStreet("Aya"))), koffi = Trusted(Equip(JoinStreet("Koffi")));
            foreach (Phone phone in new[] { aya, koffi }) phone.World.Wave.ReceivePot(wave, "Test");
            Befriend(aya, koffi);
            Phone yao = Lawyer();
            Gather(aya, koffi, yao);
            return (aya, koffi, yao);
        }

        void DraftRefused(Phone lawyer, string text, int fee, string told)
        {
            int before = lawyer.All(ServerMessage.Notice).Count;
            Do(lawyer, ActionKind.DraftDeal, text, fee);
            if (told == null) return;
            Assert.That(lawyer.All(ServerMessage.Notice).Count, Is.EqualTo(before + 1), text);
            Assert.That(Told(lawyer), Does.Contain(told), text);
        }

        [Test]
        public void Draft_IsPaidOnce_WhenBothHaveSigned([Values(DealKind.Loan, DealKind.Work)] DealKind kind, [Values] bool isFromFirst, [Values] bool isRestarted)
        {
            (Phone aya, Phone koffi, Phone yao) = WithLawyer();
            Draft(yao, aya, koffi, kind, 20000);
            DraftRefused(yao, DraftText(aya, koffi, kind), 20000, "vient de partir");
            string id = PapersOf(koffi).Deals.Single().Id;
            (long a, long k, long y) = (WaveOf(aya), WaveOf(koffi), WaveOf(yao));
            (Phone first, Phone last) = isFromFirst ? (aya, koffi) : (koffi, aya);
            Do(first, ActionKind.AnswerDeal, id, 1);
            Do(first, ActionKind.AnswerDeal, id, 1);
            Assert.That((WaveOf(aya), WaveOf(koffi), WaveOf(yao), PapersOf(last).Deals.Single().State), Is.EqualTo((a, k, y, DealState.Proposed)), "une signature ne coûte rien");
            if (isRestarted)
            {
                server.SaveAll();
                server = NewServer();
                foreach (Phone phone in new[] { aya, koffi, yao }) Rejoin(phone);
                Assert.That((PapersOf(first).Deals.Single().NeedsMe, PapersOf(last).Deals.Single().NeedsMe), Is.EqualTo((false, true)));
            }
            Do(last, ActionKind.AnswerDeal, id, 1);
            Do(last, ActionKind.AnswerDeal, id, 1, number: last.Actions);
            Do(last, ActionKind.AnswerDeal, id, 1);
            for (int i = 0; i < 3; i++) Wait(1.1);
            int lent = kind == DealKind.Loan ? 1000000 : 0;
            Assert.That(PapersOf(koffi).Deals.Single().State, Is.EqualTo(DealState.Running), LastNotice(last));
            Assert.That((a - WaveOf(aya), WaveOf(koffi) - k, WaveOf(yao) - y), Is.EqualTo(((long)(lent + lent / 100 + 20200), (long)lent, 20000L)));
        }

        [Test]
        public void Draft_CostsNothing_WhenItFalls([Values("refus", "retrait", "délai", "blocage", "avocat bloqué")] string how, [Values] bool byFrom)
        {
            (Phone aya, Phone koffi, Phone yao) = WithLawyer();
            Draft(yao, aya, koffi, DealKind.Work, 20000);
            string id = PapersOf(koffi).Deals.Single().Id;
            (Phone one, Phone other) = byFrom ? (aya, koffi) : (koffi, aya);
            long[] before = { WaveOf(aya), WaveOf(koffi), WaveOf(yao) };
            Do(one, ActionKind.AnswerDeal, id, 1);
            switch (how)
            {
                case "refus": Do(other, ActionKind.AnswerDeal, id, 0); break;
                case "retrait": Do(one, ActionKind.EndDeal, id); break;
                case "délai": Wait(601); break;
                case "blocage": Do(one, ActionKind.Block, other.Id); break;
                case "avocat bloqué":
                    // Le travail de l'avocat est déjà fait : il reste payé, sans message entre eux.
                    Do(one, ActionKind.Block, yao.Id);
                    Do(other, ActionKind.AnswerDeal, id, 1);
                    Wait(1.1);
                    Assert.That((before[0] - WaveOf(aya), WaveOf(yao) - before[2]), Is.EqualTo((20200L, 20000L)));
                    return;
            }
            Assert.That((PapersOf(aya).Deals.Count, PapersOf(koffi).Deals.Count), Is.EqualTo((0, 0)));
            Do(other, ActionKind.AnswerDeal, id, 1);
            Wait(1.1);
            Assert.That(new[] { WaveOf(aya), WaveOf(koffi), WaveOf(yao) }, Is.EqualTo(before));
        }

        [Test]
        public void Draft_ForgedOrForbidden_IsRefused()
        {
            (Phone aya, Phone koffi, Phone yao) = WithLawyer();
            string text = DraftText(aya, koffi, DealKind.Work);
            foreach (int fee in new[] { 4999, 50001, 0, -20000, int.MaxValue }) DraftRefused(yao, text, fee, "honoraires vont de");
            foreach (string forged in new[] { "", aya.Id, aya.Id + "|x", aya.Id + "|" + koffi.Id + "|0|x|1|0|Balayer" }) DraftRefused(yao, forged, 20000, null);
            foreach ((int amount, int length, string told) in new[] { (2000001, 5, "Un prêt va de"), (-5, 5, "Un prêt va de"), (1000000, 13, "12 mois au plus"), (1000000, 0, "12 mois au plus") }) DraftRefused(yao, DraftText(aya, koffi, DealKind.Loan, amount, length), 20000, told);
            DraftRefused(yao, DraftText(aya, koffi, DealKind.Work, 5000, 97), 20000, "96 jours au plus");
            DraftRefused(yao, DraftText(aya, koffi, DealKind.Work, 100001), 20000, "par jour");
            DraftRefused(yao, DraftText(yao, koffi, DealKind.Work), 20000, "jamais pour lui");
            DraftRefused(yao, DraftText(aya, yao, DealKind.Work), 20000, "jamais pour lui");
            DraftRefused(yao, DraftText(aya, aya, DealKind.Work), 20000, "jamais pour lui");
            DraftRefused(yao, DraftText(aya, koffi, DealKind.Work, task: " "), 20000, "tâche");
            DraftRefused(aya, DraftText(yao, koffi, DealKind.Work), 20000, "service d'avocat");
            Do(yao, ActionKind.SetDuty, "", 0);
            DraftRefused(yao, text, 20000, "service d'avocat");
            Do(yao, ActionKind.SetDuty, "", 1);
            Move(koffi, 400f);
            DraftRefused(yao, text, 20000, "Approche-toi");
            Gather(koffi);
            Do(koffi, ActionKind.Block, aya.Id);
            DraftRefused(yao, text, 20000, "côte à côte");
            Do(koffi, ActionKind.Unblock, aya.Id);
            DraftRefused(yao, DraftText(aya, koffi, DealKind.Loan), 20000, "ne peut pas proposer");
            Assert.That(Told(aya), Does.Contain("entre amis"), "la vraie raison ne se dit qu'à elle");
            Assert.That(PapersOf(aya).Deals.Count + PapersOf(koffi).Deals.Count, Is.Zero);

            // Un contrat glissé sans avocat garde les limites ordinaires.
            Befriend(aya, koffi);
            Offer(aya, koffi, DealKind.Loan, 500001, 5);
            Assert.That(Told(aya), Does.Contain("500 000 F"));
        }

        [Test]
        public void Draft_WithAnUnreadableTask_IsExplainedToTheLawyer()
        {
            (Phone aya, Phone koffi, Phone yao) = WithLawyer();
            int before = aya.All(ServerMessage.Notice).Count;
            DraftRefused(yao, DraftText(aya, koffi, DealKind.Work, task: "..."), 20000, "tâche");
            Assert.That(aya.All(ServerMessage.Notice), Has.Count.EqualTo(before));
        }

        [Test]
        public void Draft_NeedsTheLoanTheFeeAndTheirCosts([Values] bool isEnough)
        {
            (Phone aya, Phone koffi, Phone yao) = WithLawyer(1000000 + 10000 + 20000 + 200);
            Draft(yao, aya, koffi, DealKind.Loan, 20000);
            string id = PapersOf(koffi).Deals.Single().Id;
            Do(aya, ActionKind.AnswerDeal, id, 1);
            aya.World.Wave.TryPay(aya.World.Wave.Balance - 1030200 + (isEnough ? 0 : 1), "Folie");
            long k = WaveOf(koffi), y = WaveOf(yao);
            Do(koffi, ActionKind.AnswerDeal, id, 1);
            Wait(1.1);
            if (isEnough) Assert.That((WaveOf(aya), WaveOf(koffi) - k, WaveOf(yao) - y), Is.EqualTo((0L, 1000000L, 20000L)));
            else
            {
                Assert.That((WaveOf(aya), WaveOf(koffi) - k, WaveOf(yao) - y), Is.EqualTo((1030199L, 0L, 0L)));
                Assert.That(Told(koffi), Does.Contain("ne peut pas tenir").And.Not.Contain("Solde"));
                Assert.That(Told(aya), Does.Contain("Solde insuffisant"));
            }
        }
    }
}
