using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les biens des joueurs : terrains, permis, chantiers, location, vente et hôtels, avec les pannes, les refus et la triche.</summary>
    public partial class ServerTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        const string PermitLine = "Permis de construire", Dirty = "origine";
        const int Rich = 2000000000;

        /// <summary>Le registre des biens en mémoire, pour poser un bien sans attendre des jours de chantier.</summary>
        PropertyState Registry(GameServer on = null) => (PropertyState)typeof(GameServer).GetProperty("PropertiesNow", Hidden).GetValue(on ?? server);
        TownHall HallNow(string communeId) => ((CivicState)typeof(GameServer).GetProperty("CivicNow", Hidden).GetValue(server)).Halls[communeId];
        void Call(string method, GameServer on, params object[] values) => typeof(GameServer).GetMethod(method, Hidden).Invoke(on ?? server, values);

        /// <summary>Donne un bien fini, au prix et au loyer conseillés, sans caution.</summary>
        Property Give(Phone owner, string kindId, string communeId = "yopougon", Action<Property> change = null, GameServer on = null)
        {
            BuildingKind kind = BuildingKind.Find(kindId);
            PropertyState state = Registry(on);
            var one = new Property { Id = $"bien{state.Holdings.Count}", CommuneId = communeId, KindId = kindId, Size = kind?.Size ?? 400, Stage = kind != null ? BuildStage.Finished : BuildStage.Land };
            if (kind != null && !kind.IsHotel) one.Units.AddRange(Enumerable.Range(0, kind.Units).Select(_ => new Tenancy()));
            one.Paid = one.Cost;
            one.Ask = one.UsualAsk;
            change?.Invoke(one);
            var holding = new Holding { Number = state.Holdings.Count + 1, OwnerId = owner.Id, Property = one };
            state.Holdings.Add(holding);
            Call("Index", on, holding);
            Assert.That((bool)typeof(GameServer).GetMethod("SaveProperties", Hidden).Invoke(on ?? server, null));
            return one;
        }

        Holding HoldingNow(string id, GameServer on = null) => Registry(on).Holdings.Single(holding => holding.Id == id);
        Property Now(string id, GameServer on = null) => HoldingNow(id, on).Property;

        /// <summary>Dans la rue de Yopougon, avec un téléphone et cette somme sur La Vague.</summary>
        Phone Wealthy(string name, int wave = Rich)
        {
            Phone phone = Equip(JoinStreet(name));
            // Du crédit : sinon, passé le quota gratuit, le téléphone n'envoie plus rien et un refus ne prouve rien.
            phone.World.Phone.Sim.credit = 1000000;
            if (wave > 0) phone.World.Wave.ReceivePot(wave, "Test");
            return phone;
        }

        static long OnWave(Phone phone) => phone.World.Wave.Total;

        /// <summary>Plus un franc, nulle part.</summary>
        static void Ruin(Phone phone)
        {
            phone.World.Wave.TryPay(phone.World.Wave.Balance, "Folie");
            phone.World.TrySpend(phone.World.Money);
            Assert.That(phone.World.Funds, Is.Zero);
        }

        static string RentText(Property one, int? months = null) => $"{one.Id}|{months ?? one.DepositMonths}";
        void Rent(Phone tenant, Property one) => Do(tenant, ActionKind.RentUnit, RentText(one), one.Ask);

        void MoveInto(Phone tenant, Property one)
        {
            Rent(tenant, one);
            Assert.That(tenant.World.HomeProperty, Is.EqualTo(one.Id), LastNotice(tenant));
            Assert.That(one.Units.Count(unit => unit.TenantId == tenant.Id), Is.EqualTo(1));
        }

        static double MonthSeconds => Realty.DaysPerMonth * GameDay;

        /// <summary>Passe au mois suivant, juste après la clôture, pendant que le serveur tourne.</summary>
        void NextMonth(int seconds = 6)
        {
            double month = Realty.DaysPerMonth * GameClock.MinutesPerDay, at = SharedTime.At(now);
            now = now.AddSeconds((Math.Floor(at / month) * month + month - at) / SharedTime.GameMinutesPerSecond + 1);
            for (int i = 0; i < seconds; i++) Wait(1);
        }

        SaveData LifeOf(Phone phone) => server.FindByToken(phone.Token).Life;
        PropertyBook BookOf(Phone phone)
        {
            Do(phone, ActionKind.AskProperties);
            return PropertyBook.Read(phone.All(ServerMessage.Properties).Last());
        }

        List<Listing> MarketOf(Phone phone, string communeId = "yopougon")
        {
            Do(phone, ActionKind.AskMarket, communeId);
            PacketReader packet = phone.All(ServerMessage.Market).Last();
            Assert.That(packet.Text(), Is.EqualTo(communeId));
            return Enumerable.Range(0, packet.Byte()).Select(_ => Listing.Read(packet)).ToList();
        }

        // ---------------------------------------------------------------- Pannes de disque

        /// <summary>Tout ce qui compte pour l'argent et les biens, sans les identifiants tirés au sort ni le liquide des souhaits.</summary>
        string Picture(params Phone[] phones)
        {
            string NameOf(string id) => phones.FirstOrDefault(phone => phone.Id == id)?.Player.Account.Name ?? "?";
            IEnumerable<string> lines = phones.Select(phone =>
            {
                World world = phone.World;
                Account account = phone.Player.Account;
                return $"{account.Name} vague {OnWave(phone)} liquide {world.Money / 100000} bien {world.HomeProperty.Length > 0} caution {world.Deposit} loyer {world.Rent} dette {world.Debt} hôtel {world.StayProperty.Length > 0} attente {account.Orders.Count} {account.Taxes.Count}";
            });
            PropertyState state = Registry();
            lines = lines.Concat(state.Holdings.Select(holding => holding.Property).Select((one, i) =>
                $"{NameOf(state.Holdings[i].OwnerId)} {one.KindId} {one.Size} m² finition {one.Look} {one.Stage} {(one.IsBuilding ? "en travaux" : "")} payé {one.Paid} état {one.Condition} loyer {one.Ask} vente {one.SalePrice} caisse {one.Till} niveau {one.Level} séjours {state.Holdings[i].Stays.Count} "
                + string.Join(",", one.Units.Where(unit => unit.IsTaken).Select(unit => $"{unit.Name} {unit.Rent} {unit.Deposit} {unit.UnpaidMonths} {unit.EndDay}"))));
            return string.Join("\n", lines.Append($"versements {state.Payouts.Count} fins {state.Ends.Count} permis {string.Join(",", HallNow("yopougon").Ledger.Where(line => line.Text == PermitLine).Select(line => line.Amount))}"));
        }

        /// <summary>Joue une scène sur un disque qui lâche après ce nombre d'écritures, et décrit ce qu'il en reste après un dernier redémarrage.</summary>
        string PlayScene(string scene, int writes, bool isRestarted, out bool hasFailed)
        {
            now = SharedTime.Epoch.AddDays(100);
            CivicDisk disk = null;
            void Open()
            {
                disk = new CivicDisk(folder);
                server = new GameServer(disk, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now, new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false };
            }
            Open();
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property land = Give(aya, ""), site = Give(aya, "immeuble2", change: one => { one.Stage = BuildStage.Land; one.Paid = one.Cost; one.Ask = 0; });
            Property building = Give(aya, "immeuble2", change: one => { one.Condition = 80; one.DepositMonths = 2; one.SalePrice = one.Paid; one.Till = 300000; });
            Property hotel = Give(aya, "hotel");
            foreach (Phone phone in new[] { aya, koffi })
            {
                ToDesk(phone);
                phone.World.TrySpend(phone.World.Money);
            }
            bool isMonth = scene == "loyer" || scene == "fin de bail";
            if (isMonth)
            {
                MoveInto(koffi, building);
                Do(aya, ActionKind.SetAsk, building.Id, 0);
                Do(aya, ActionKind.SetAsk, hotel.Id, 0);
                if (scene == "fin de bail") Do(koffi, ActionKind.LeaveUnit, building.Id);
            }
            Phone actor = scene is "achat" or "location" or "nuits" ? koffi : aya;
            (ActionKind kind, string text, int value) = scene switch
            {
                "terrain" => (ActionKind.BuyParcel, "yopougon", 200),
                "permis" => (ActionKind.AskPermit, land.Id + "|immeuble2", 1),
                "chantier" => (ActionKind.BuildProperty, site.Id, 0),
                "réparation" => (ActionKind.RepairProperty, building.Id, 0),
                "équipement" => (ActionKind.UpgradeHotel, hotel.Id, 0),
                "vente" => (ActionKind.SellProperty, building.Id, 0),
                "caisse" => (ActionKind.CollectRent, building.Id, 0),
                "achat" => (ActionKind.BuyProperty, building.Id, building.SalePrice),
                "location" => (ActionKind.RentUnit, RentText(building), building.Ask),
                "nuits" => (ActionKind.BookHotel, $"{hotel.Id}|{hotel.Ask}", 3),
                _ => default
            };
            Wait(6);
            Wait(6);
            server.SaveAll();
            if (isMonth)
            {
                Quit(aya);
                Quit(koffi);
                Wait(6);
            }
            int number = actor.Actions + 1;
            string before = isMonth ? "" : Picture(aya, koffi);
            disk.Left = writes;
            try
            {
                if (isMonth) NextMonth();
                else Do(actor, kind, text, value, number);
            }
            catch (IOException) { }
            hasFailed = disk.Left < 0;
            disk.Left = int.MaxValue;
            if (isRestarted)
            {
                Open();
                if (!isMonth)
                {
                    Phone back = Join("", actor.Token);
                    bool isDone = back.Player.Account.LastAction >= number;
                    ComeBack(actor);
                    // Le téléphone renvoie ce que le serveur n'a pas confirmé.
                    if (!isDone) Do(actor, kind, text, value, number = ++actor.Actions);
                }
            }
            if (!isMonth) Do(actor, kind, text, value, number);
            for (int i = 0; i < 4; i++) Wait(6);
            server.SaveAll();
            Open();
            ComeBack(aya);
            ComeBack(koffi);
            Wait(1);
            Wait(6);
            string after = Picture(aya, koffi);
            Assert.That(after, Is.Not.EqualTo(before), scene + " : il se passe quelque chose");
            return after;
        }

        /// <summary>
        /// Le disque lâche après chaque écriture possible, puis le serveur redémarre ou le disque revient.
        /// Il doit en rester exactement ce qui reste sans panne : rien de perdu, rien de doublé.
        /// </summary>
        [Test]
        public void Property_IsNeverLostNorDoubled_WhenTheDiskFails(
            [Values("terrain", "permis", "chantier", "réparation", "équipement", "vente", "caisse", "achat", "location", "nuits", "loyer", "fin de bail")] string scene, [Values] bool isRestarted)
        {
            string home = folder;
            try
            {
                folder = Path.Combine(home, "sans");
                string expected = PlayScene(scene, int.MaxValue, false, out _);
                TestContext.WriteLine(expected);
                int failures = 0;
                bool hasFailed = true;
                for (int writes = 0; hasFailed; writes++)
                {
                    Assert.That(writes, Is.LessThan(40));
                    folder = Path.Combine(home, "panne" + writes);
                    Assert.That(PlayScene(scene, writes, isRestarted, out hasFailed), Is.EqualTo(expected), $"{scene}, panne après {writes} écritures");
                    if (hasFailed) failures++;
                }
                Assert.That(failures, Is.GreaterThanOrEqualTo(2), "la panne est passée entre le compte et le registre");
            }
            finally { folder = home; }
        }

        // ---------------------------------------------------------------- Du terrain à l'immeuble

        [Test]
        public void Building_FromLandToLastStage_CostsExactlyItsPrice()
        {
            Phone aya = Wealthy("Aya");
            ToDesk(aya);
            BuildingKind kind = BuildingKind.Find("immeuble2");
            long before = OnWave(aya);
            Do(aya, ActionKind.BuyParcel, "yopougon", kind.Size);
            Property one = Registry().Holdings.Single().Property;
            Do(aya, ActionKind.BuildProperty, one.Id);
            Assert.That(LastNotice(aya), Does.Contain("permis"));
            int permit = kind.WorksPrice / 100;
            Do(aya, ActionKind.AskPermit, one.Id + "|" + kind.Id, 2);
            Do(aya, ActionKind.AskPermit, one.Id + "|" + kind.Id, 2, number: aya.Actions);
            Do(aya, ActionKind.AskPermit, one.Id + "|" + kind.Id, 2);
            Assert.That(LastNotice(aya), Does.Contain("déjà ce permis"));
            Wait(1);
            Wait(6);
            Assert.That(HallNow("yopougon").Ledger.Where(line => line.Text == PermitLine).Select(line => line.Amount), Is.EqualTo(new[] { permit }), "1 % pour la commune, une seule fois");
            Assert.That(HallNow("yopougon").Ledger.Sum(line => line.Amount), Is.EqualTo(HallNow("yopougon").Budget), "les droits sont dans le budget");
            Assert.That(before - OnWave(aya), Is.EqualTo(Realty.LandPrice("yopougon", kind.Size) + permit));

            for (BuildStage stage = BuildStage.Foundations; stage <= BuildStage.Finished; stage++)
            {
                before = OnWave(aya);
                Do(aya, ActionKind.BuildProperty, one.Id);
                Do(aya, ActionKind.BuildProperty, one.Id, number: aya.Actions);
                Do(aya, ActionKind.BuildProperty, one.Id);
                Assert.That(LastNotice(aya), Does.Contain("maçons"));
                Assert.That(before - OnWave(aya), Is.EqualTo(kind.StagePrice(stage)), "payée une fois");
                Do(aya, ActionKind.SetAsk, one.Id, one.UsualAsk);
                Do(aya, ActionKind.AskPermit, one.Id + "|" + kind.Id, 0);
                Assert.That((one.Ask, one.Look), Is.EqualTo((0, (byte)2)), "ni loué ni changé pendant les travaux");
                double days = kind.StageDays(stage);
                SkipTo(now.AddSeconds((days - 0.02) * GameDay), aya);
                Assert.That(one.Stage, Is.EqualTo(stage - 1), "pas avant l'heure");
                SkipTo(now.AddSeconds(0.04 * GameDay), aya);
                Assert.That(one.Stage, Is.EqualTo(stage));
            }
            Assert.That((one.Units.Count, one.Paid), Is.EqualTo((kind.Units, (int)Realty.Value("yopougon", kind))));
            before = OnWave(aya);
            Do(aya, ActionKind.BuildProperty, one.Id);
            Assert.That(before - OnWave(aya), Is.Zero);
        }

        [Test]
        public void Permit_IsRefused_ForFree()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property land = Give(aya, ""), far = Give(aya, "", "abobo");
            void Refused(Phone phone, string text, int look, string told)
            {
                long before = OnWave(phone);
                Do(phone, ActionKind.AskPermit, text, look);
                Assert.That(LastNotice(phone), Does.Contain(told), text);
                Assert.That((OnWave(phone), phone.Player.Account.Taxes.Count), Is.EqualTo((before, 0)), text);
                Assert.That(land.KindId + far.KindId, Is.Empty);
            }
            Refused(aya, land.Id + "|immeuble2", 0, "accueil");
            ToDesk(aya);
            ToDesk(koffi);
            Refused(koffi, land.Id + "|immeuble2", 0, "pas à toi");
            Refused(aya, far.Id + "|immeuble2", 0, "Abobo");
            Refused(aya, land.Id + "|hotel", 0, "1000 m²");
            Refused(aya, "inconnu|immeuble2", 0, "pas à toi");
            foreach (string forged in new[] { land.Id, land.Id + "|", land.Id + "|rien", land.Id + "|immeuble2|x" }) Refused(aya, forged, 0, "n'existe pas");
            foreach (int look in new[] { -1, 4, 256, int.MaxValue }) Refused(aya, land.Id + "|immeuble2", look, "n'existe pas");
            Ruin(aya);
            Refused(aya, land.Id + "|immeuble2", 0, "Il manque");
        }

        [Test]
        public void Parcel_IsBoughtOnce_AfterADoubleTap()
        {
            Phone aya = Wealthy("Aya");
            int price = Realty.LandPrice("yopougon", 200);
            long before = OnWave(aya);
            Do(aya, ActionKind.BuyParcel, "yopougon", 200);
            Do(aya, ActionKind.BuyParcel, "yopougon", 200, number: aya.Actions);
            Do(aya, ActionKind.BuyParcel, "yopougon", 200);
            Assert.That((before - OnWave(aya), Registry().Holdings.Count), Is.EqualTo((price, 1)));
            foreach ((string commune, int size) in new[] { ("yopougon", 201), ("yopougon", 0), ("yopougon", -200), ("nulle part", 200), ("", 200), (Papayes, 200) }) Do(aya, ActionKind.BuyParcel, commune, size);
            Assert.That((before - OnWave(aya), Registry().Holdings.Count), Is.EqualTo((price, 1)), "demandes forgées");
            Wait(11);
            Do(aya, ActionKind.BuyParcel, "yopougon", 200);
            Assert.That((before - OnWave(aya), Registry().Holdings.Count), Is.EqualTo((2 * price, 2)), "plus tard, c'est un autre terrain");
        }

        // ---------------------------------------------------------------- Cinq biens au plus

        static (ActionKind Kind, string Text, int Value) WayToOwn(string way, Property sold) => way switch
        {
            "logement" => (ActionKind.BuyHome, "abobo", Offer(HousingType.Studio, 0)),
            "chantier" => (ActionKind.BuyLand, "abobo", (int)HousingType.Studio),
            "adresse" => (ActionKind.BuyLot, Papayes + "/1/1", Offer(HousingType.Villa, 0)),
            "terrain à une adresse" => (ActionKind.BuyLot, Papayes + "/1/3", Offer(HousingType.Studio, 0)),
            "terrain" => (ActionKind.BuyParcel, "abobo", 200),
            _ => (ActionKind.BuyProperty, sold.Id, sold.SalePrice)
        };

        int Owned(Phone phone) => Registry().Holdings.Count(holding => holding.OwnerId == phone.Id) + (phone.World.IsOwner && !phone.World.LivesInProperty ? 1 : 0) + (phone.World.HasSite ? 1 : 0);

        [Test]
        public void Owner_HasFiveGoodsAtMost([Values("logement", "chantier", "adresse", "terrain à une adresse", "terrain", "à un joueur")] string way)
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property sold = Give(koffi, "", change: one => one.SalePrice = one.Paid);
            for (int i = 0; i < Realty.Limit; i++) Give(aya, "", "abobo");
            (ActionKind kind, string text, int value) = WayToOwn(way, sold);
            long before = OnWave(aya);
            Do(aya, kind, text, value);
            Assert.That(LastNotice(aya), Does.Contain($"{Realty.Limit} biens au plus"));
            Assert.That((OnWave(aya), Owned(aya), sold.SalePrice), Is.EqualTo((before, Realty.Limit, sold.Paid)));
            Assert.That(BookOf(aya).Count, Is.EqualTo(Realty.Limit));

            Do(aya, ActionKind.SellProperty, Registry().Holdings.First(holding => holding.OwnerId == aya.Id).Id);
            Do(aya, kind, text, value);
            Assert.That(Owned(aya), Is.EqualTo(Realty.Limit), LastNotice(aya));
        }

        [Test]
        public void Owner_AtFive_MayStillChangeHome_AndCountsHomeAndSite()
        {
            Phone aya = Wealthy("Aya");
            Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.Studio, 0));
            Do(aya, ActionKind.BuyLand, "abobo", (int)HousingType.Studio);
            Property house = Give(aya, "villa");
            for (int i = 0; i < 2; i++) Give(aya, "");
            Assert.That(BookOf(aya).Count, Is.EqualTo(Realty.Limit));
            Do(aya, ActionKind.BuyParcel, "yopougon", 200);
            Assert.That(LastNotice(aya), Does.Contain("biens au plus"));
            Do(aya, ActionKind.BuyHome, "yopougon", Offer(HousingType.Studio, 0));
            Assert.That((aya.World.Commune.Id, Owned(aya)), Is.EqualTo(("yopougon", Realty.Limit)), "l'ancien logement est revendu");

            // Dans sa propre villa, son logement ne compte plus : il a une place, et une seule.
            Do(aya, ActionKind.LiveInProperty, house.Id);
            Assert.That((house.IsLivedIn, Owned(aya)), Is.EqualTo((true, Realty.Limit - 1)));
            Do(aya, ActionKind.BuyParcel, "yopougon", 200);
            Assert.That(Owned(aya), Is.EqualTo(Realty.Limit));
            Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.Studio, 0));
            Assert.That((LastNotice(aya), aya.World.LivesInProperty), Is.EqualTo(($"{Realty.Limit} biens au plus : vends-en un d'abord.", true)));
        }

        /// <summary>Le disque refuse le compte pendant l'achat du cinquième bien : il attend, déjà payé. Un logement acheté avant qu'il soit écrit ferait six.</summary>
        [Test]
        public void Owner_HasFiveGoodsAtMost_EvenWithOneStillWaitingForTheDisk()
        {
            var disk = new CivicDisk(folder);
            server = new GameServer(disk, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now, new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false };
            Phone aya = Wealthy("Aya");
            for (int i = 0; i < Realty.Limit - 1; i++) Give(aya, "", "abobo");
            Wait(1);
            Wait(6);
            disk.Left = 0;
            Assert.Throws<IOException>(() => Do(aya, ActionKind.BuyParcel, "abobo", 200));
            disk.Left = int.MaxValue;
            Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.Studio, 0));
            Wait(1);
            Wait(6);
            Assert.That(aya.Player.Account.Orders, Is.Empty);
            Assert.That(Owned(aya), Is.EqualTo(Realty.Limit));
        }

        /// <summary>Une maison par habitant, mais autant d'immeubles et d'hôtels que l'on veut, dans la limite des cinq biens.</summary>
        [Test]
        public void Owner_HasOneHouse_ButSeveralBuildings()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Do(koffi, ActionKind.BuyHome, "abobo", Offer(HousingType.Studio, 0));
            Property villa = Give(aya, "villa", change: one => one.SalePrice = one.Paid), building = Give(aya, "immeuble2", change: one => one.SalePrice = one.Paid);
            long before = OnWave(koffi);
            Do(koffi, ActionKind.BuyProperty, villa.Id, villa.SalePrice);
            Assert.That(LastNotice(koffi), Does.Contain("Une seule maison"));
            Assert.That((OnWave(koffi), HoldingNow(villa.Id).OwnerId), Is.EqualTo((before, aya.Id)));
            Do(koffi, ActionKind.BuyProperty, building.Id, building.SalePrice);
            Assert.That(HoldingNow(building.Id).OwnerId, Is.EqualTo(koffi.Id), LastNotice(koffi));
            Do(koffi, ActionKind.BuyHome, "yopougon", Offer(HousingType.Studio, 0));
            Assert.That(koffi.World.Commune.Id, Is.EqualTo("yopougon"), "changer de maison reste permis");

            // Sa maison est dans ses biens : pas de logement à lui en plus, tant qu'il ne l'a pas vendue.
            Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.Studio, 0));
            Assert.That((aya.World.IsOwner, LastNotice(aya)), Is.EqualTo((false, "Une seule maison par habitant : vends d'abord la tienne.")));
            Property land = Give(aya, "", "yopougon", one => one.Size = 200);
            ToDesk(aya);
            Do(aya, ActionKind.AskPermit, land.Id + "|villa", 0);
            Assert.That((land.KindId, LastNotice(aya)), Is.EqualTo(("", "Une seule maison par habitant : vends d'abord la tienne.")));
            Do(aya, ActionKind.SellProperty, villa.Id);
            Do(aya, ActionKind.BuyHome, "abobo", Offer(HousingType.Studio, 0));
            Assert.That(aya.World.IsOwner, LastNotice(aya));
        }

        // ---------------------------------------------------------------- Vendre et acheter

        [Test]
        public void Sale_BetweenPlayers_MovesTheExactMoney_ToTheFirstBuyerOnly()
        {
            Phone aya = Wealthy("Aya", 0), koffi = Wealthy("Koffi"), awa = Wealthy("Awa");
            Property one = Give(aya, "immeuble2", change: made => made.Till = 123456);
            int price = one.Paid + 1000;
            foreach (int bad in new[] { -1, 1, one.Paid / 2 - 1, (int)Math.Min(int.MaxValue, one.Paid * 2L + 1), int.MaxValue }) Do(aya, ActionKind.OfferProperty, one.Id, bad);
            Assert.That(one.SalePrice, Is.Zero, "hors de la fourchette");
            Do(koffi, ActionKind.BuyProperty, one.Id, 0);
            Assert.That(LastNotice(koffi), Does.Contain("n'existe plus"), "pas à vendre");
            Do(aya, ActionKind.OfferProperty, one.Id, price);
            Do(aya, ActionKind.BuyProperty, one.Id, price);
            Assert.That(LastNotice(aya), Does.Contain("déjà à toi"));

            Do(aya, ActionKind.OfferProperty, one.Id, price + 500);
            Do(koffi, ActionKind.BuyProperty, one.Id, price);
            Assert.That(LastNotice(koffi), Does.Contain("prix a changé"));
            price += 500;
            long total = OnWave(aya) + OnWave(koffi) + OnWave(awa) + one.Till, koffiBefore = OnWave(koffi), awaBefore = OnWave(awa);
            Do(koffi, ActionKind.BuyProperty, one.Id, price);
            Do(awa, ActionKind.BuyProperty, one.Id, price);
            Do(koffi, ActionKind.BuyProperty, one.Id, price, number: koffi.Actions);
            Do(koffi, ActionKind.BuyProperty, one.Id, price);
            Assert.That(HoldingNow(one.Id).OwnerId, Is.EqualTo(koffi.Id));
            Assert.That((koffiBefore - OnWave(koffi), awaBefore - OnWave(awa), OnWave(aya)), Is.EqualTo(((long)price, 0L, price + 123456L)), "la caisse revient au vendeur");
            Assert.That(OnWave(aya) + OnWave(koffi) + OnWave(awa) + one.Till, Is.EqualTo(total));

            // Le vendeur n'y a plus aucun droit.
            foreach (ActionKind kind in OwnerActions) Do(aya, kind, one.Id, 1);
            Assert.That((HoldingNow(one.Id).OwnerId, one.SalePrice, OnWave(aya)), Is.EqualTo((koffi.Id, 0, price + 123456L)));
        }

        static readonly ActionKind[] OwnerActions =
        {
            ActionKind.BuildProperty, ActionKind.SellProperty, ActionKind.OfferProperty, ActionKind.SetAsk, ActionKind.SetDeposit, ActionKind.EndLease,
            ActionKind.RepairProperty, ActionKind.CollectRent, ActionKind.LiveInProperty, ActionKind.UpgradeHotel, ActionKind.SetHotelStaff
        };

        [Test]
        public void Stranger_CannotTouchTheGoodsOfAnother()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            foreach (string kind in new[] { "villa", "immeuble2", "hotel" })
            {
                Property one = Give(aya, kind, change: made => { made.Till = 5000; made.Condition = 70; });
                string before = Picture(aya, koffi);
                foreach (ActionKind action in OwnerActions)
                    foreach (int value in new[] { 0, 2, one.UsualAsk, -1 })
                    {
                        Do(koffi, action, one.Id, value);
                        Assert.That(LastNotice(koffi), Is.EqualTo("Ce bien n'est pas à toi."), action.ToString());
                    }
                Assert.That(Picture(aya, koffi), Is.EqualTo(before));
            }
            foreach (ActionKind action in OwnerActions) Assert.DoesNotThrow(() => Do(koffi, action, "inconnu", int.MinValue));
        }

        [Test]
        public void Agency_NeverPaysMoreThanTheCost_AndPaysOnce()
        {
            Phone aya = Wealthy("Aya", 0), koffi = Wealthy("Koffi");
            Property one = Give(aya, "immeuble2");
            int cost = one.Cost;
            Do(aya, ActionKind.OfferProperty, one.Id, 2 * cost);
            Do(koffi, ActionKind.BuyProperty, one.Id, 2 * cost);
            Assert.That(one.Paid, Is.EqualTo(cost), "deux complices ne gonflent pas le prix");
            long before = OnWave(koffi);
            Do(koffi, ActionKind.SellProperty, one.Id);
            Do(koffi, ActionKind.SellProperty, one.Id, number: koffi.Actions);
            Do(koffi, ActionKind.SellProperty, one.Id);
            Assert.That(OnWave(koffi) - before, Is.EqualTo((long)cost * Realty.ResalePercent / 100));
            Assert.That(Registry().Holdings, Is.Empty);
        }

        // ---------------------------------------------------------------- Louer

        [TestCase("loyer monté", "a changé")]
        [TestCase("loyer baissé", "a changé")]
        [TestCase("caution montée", "a changé")]
        [TestCase("caution baissée", "a changé")]
        [TestCase("sans caution lue", "a changé")]
        [TestCase("caution forgée", "a changé")]
        [TestCase("texte en trop", "a changé")]
        [TestCase("loyer forgé", "a changé")]
        [TestCase("plus à louer", "n'existe plus")]
        [TestCase("trop abîmé", "n'existe plus")]
        [TestCase("plein", "Plus de logement libre")]
        [TestCase("à soi", "C'est à toi")]
        [TestCase("inconnu", "n'existe plus")]
        [TestCase("hôtel", "n'existe plus")]
        [TestCase("pauvre", "Il manque")]
        public void Lease_IsRefused_ForFree(string why, string told)
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property one = Give(aya, why == "hôtel" ? "hotel" : "immeuble2", change: made => made.DepositMonths = made.Kind.IsHotel ? 0 : 1);
            string text = RentText(one);
            int rent = one.Ask;
            Phone tenant = koffi;
            switch (why)
            {
                case "loyer monté": Do(aya, ActionKind.SetAsk, one.Id, rent + 1000); break;
                case "loyer baissé": Do(aya, ActionKind.SetAsk, one.Id, rent - 1000); break;
                case "caution montée": Do(aya, ActionKind.SetDeposit, one.Id, 2); break;
                case "caution baissée": Do(aya, ActionKind.SetDeposit, one.Id, 0); break;
                case "sans caution lue": text = one.Id; break;
                case "caution forgée": text = one.Id + "|-1"; break;
                case "texte en trop": text += "|1"; break;
                case "loyer forgé": rent = 1; break;
                case "plus à louer": Do(aya, ActionKind.SetAsk, one.Id, 0); break;
                case "trop abîmé": one.Condition = Realty.WorstForTenants - 1; break;
                case "plein": foreach (Tenancy unit in one.Units) unit.Name = "Voisin"; break;
                case "à soi": tenant = aya; break;
                case "inconnu": text = "inconnu|1"; break;
                case "pauvre":
                    Ruin(koffi);
                    // Le premier mois et la caution, moins un franc : son ancienne caution compte dedans.
                    koffi.World.Wave.ReceivePot(2 * rent - koffi.World.Deposit - 1, "Test");
                    break;
            }
            long before = OnWave(tenant);
            Do(tenant, ActionKind.RentUnit, text, rent);
            Assert.That(LastNotice(tenant), Does.Contain(told));
            Assert.That((OnWave(tenant), tenant.World.HomeProperty, one.Till, one.Units.Count(unit => unit.IsPlayer)), Is.EqualTo((before, "", 0, 0)));
        }

        [Test]
        public void Lease_TakesTheMonthAndTheDepositOnce_AndTheLastUnitGoesToTheFirst()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi"), awa = Wealthy("Awa");
            Property one = Give(aya, "villa", change: made => made.DepositMonths = 2);
            long before = OnWave(koffi), awaBefore = OnWave(awa);
            int back = koffi.World.Deposit, cash = koffi.World.Money;
            Rent(koffi, one);
            Assert.That(koffi.World.Money, Is.EqualTo(cash), "l'ancienne caution revient sur La Vague, pas en liquide");
            Rent(awa, one);
            Assert.That(LastNotice(awa), Does.Contain("Plus de logement libre"));
            Do(koffi, ActionKind.RentUnit, RentText(one), one.Ask, number: koffi.Actions);
            Rent(koffi, one);
            Assert.That(LastNotice(koffi), Does.Contain("habites déjà là"));
            Assert.That((before - OnWave(koffi), awaBefore - OnWave(awa)), Is.EqualTo((3L * one.Ask - back, 0L)));
            Assert.That((one.Till, one.Units[0].Deposit, koffi.World.Deposit), Is.EqualTo((one.Ask, 2 * one.Ask, 2 * one.Ask)), "la caution n'est pas au propriétaire");
            Do(aya, ActionKind.LiveInProperty, one.Id);
            Assert.That(one.IsLivedIn, Is.False, "quelqu'un y habite");
        }

        [Test]
        public void Ask_AndDeposit_StayInTheirRange()
        {
            Phone aya = Wealthy("Aya");
            Property one = Give(aya, "immeuble2"), hotel = Give(aya, "hotel");
            foreach (Property each in new[] { one, hotel })
            {
                int usual = each.UsualAsk, least = (int)Math.Ceiling(usual * (Realty.MinAsk / 100.0)), most = usual * Realty.MaxAsk / 100;
                foreach (int bad in new[] { least - 1, most + 1, -usual, int.MaxValue, int.MinValue }) Do(aya, ActionKind.SetAsk, each.Id, bad);
                Assert.That(each.Ask, Is.EqualTo(usual));
                Do(aya, ActionKind.SetAsk, each.Id, least);
                Assert.That(each.Ask, Is.EqualTo(least));
                Do(aya, ActionKind.SetAsk, each.Id, most);
                Assert.That(each.Ask, Is.EqualTo(most));
            }
            Do(aya, ActionKind.SetDeposit, one.Id, Realty.MaxDepositMonths);
            foreach (int bad in new[] { Realty.MaxDepositMonths + 1, -1, 258 }) Do(aya, ActionKind.SetDeposit, one.Id, bad);
            Do(aya, ActionKind.SetDeposit, hotel.Id, 1);
            Assert.That((one.DepositMonths, hotel.DepositMonths), Is.EqualTo((Realty.MaxDepositMonths, 0)));
            foreach (int bad in new[] { Realty.MinStaff - 1, Realty.FullStaff + 1, 260, -1 }) Do(aya, ActionKind.SetHotelStaff, hotel.Id, bad);
            Assert.That(hotel.Staff, Is.EqualTo(Realty.MinStaff));
        }

        /// <summary>Sans un franc, le locataire absent est couvert par sa caution ; deux mois impayés ensuite, son bail s'arrête et il garde un toit.</summary>
        [Test]
        public void Lease_OfAnAbsentTenantWhoCannotPay_EndsAfterTheDepositAndTwoMonths([Values(0, 1, 2)] int months, [Values] bool isRestarted)
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property one = Give(aya, "immeuble2", change: made => made.DepositMonths = months);
            int rent = one.Ask;
            MoveInto(koffi, one);
            Do(aya, ActionKind.SetAsk, one.Id, 0);
            Ruin(koffi);
            Quit(koffi);
            Quit(aya);
            for (int month = 1; month <= months + World.MaxUnpaidMonths; month++)
            {
                NextMonth();
                if (isRestarted)
                {
                    Wait(6);
                    server = NewServer();
                    Wait(1);
                    Wait(6);
                }
                one = Now(one.Id);
                Assert.That(one.Till, Is.EqualTo(rent * (1 + Math.Min(month, months))), $"mois {month} : la caution paie le propriétaire");
                bool isOver = month == months + World.MaxUnpaidMonths;
                Assert.That(LifeOf(koffi).homeProperty, Is.EqualTo(isOver ? "" : one.Id), $"mois {month}");
                Assert.That(one.Taken, Is.EqualTo(isOver ? 0 : 1));
                if (isOver) continue;
                Tenancy unit = one.Units.Single(each => each.IsTaken);
                Assert.That((unit.Deposit, unit.UnpaidMonths), Is.EqualTo((rent * Math.Max(0, months - month), Math.Max(0, month - months))));
            }
            SaveData life = LifeOf(koffi);
            Assert.That((life.communeId, life.rent, life.deposit, life.unpaidMonths), Is.EqualTo((Abidjan.City.Communes[0].Id, 0, 0, 0)), "un parent l'héberge");
            NextMonth();
            Assert.That(Now(one.Id).Till, Is.EqualTo(rent * (1 + months)), "plus rien ensuite");
        }

        [Test]
        public void Lease_OfAnAbsentTenant_IsPaidExactlyOnceAMonth()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property one = Give(aya, "immeuble2", change: made => made.DepositMonths = 1);
            MoveInto(koffi, one);
            int rent = one.Ask;
            Do(aya, ActionKind.SetAsk, one.Id, 0);
            Quit(koffi);
            Quit(aya);
            for (int month = 1; month <= 3; month++)
            {
                NextMonth();
                Wait(6);
                server = NewServer();
                Wait(1);
                Assert.That(Now(one.Id).Till, Is.EqualTo(rent * (1 + month)));
            }
            Assert.That(LifeOf(koffi).deposit, Is.EqualTo(rent), "sa caution n'a pas bougé");
        }

        [Test]
        public void Lease_GoesOn_AfterASaleToAPlayer_ThenToTheAgency()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi"), awa = Wealthy("Awa");
            Property one = Give(aya, "immeuble2", change: made => { made.DepositMonths = 1; made.SalePrice = made.Paid; });
            int rent = one.Ask;
            MoveInto(koffi, one);
            Do(koffi, ActionKind.BuyProperty, one.Id, one.SalePrice);
            Assert.That(LastNotice(koffi), Does.Contain("locataire"));
            Do(awa, ActionKind.BuyProperty, one.Id, one.SalePrice);
            Assert.That(HoldingNow(one.Id).OwnerId, Is.EqualTo(awa.Id));
            Do(awa, ActionKind.SetAsk, one.Id, rent + 1000);
            Assert.That((one.Till, one.Units.Single(unit => unit.IsPlayer).Rent, koffi.World.Rent), Is.EqualTo((0, rent, rent)), "le bail garde son loyer");
            Assert.That(BookOf(koffi).LandlordName, Is.EqualTo("Awa"));
            Do(awa, ActionKind.SetAsk, one.Id, 0);
            foreach (Phone phone in new[] { aya, koffi, awa }) Quit(phone);
            NextMonth();
            Assert.That(Now(one.Id).Till, Is.EqualTo(rent), "le nouveau propriétaire touche le loyer");

            ComeBack(awa);
            Do(awa, ActionKind.SellProperty, one.Id);
            Wait(1);
            SaveData life = LifeOf(koffi);
            Assert.That((life.homeProperty, life.rent, life.deposit, life.communeId), Is.EqualTo(("", rent, rent, "yopougon")), "l'agence prend la suite, au même loyer");
        }

        [Test]
        public void Lease_GoesOn_WhenTheyBlockEachOther([Values] bool isOwnerBlocking)
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property one = Give(aya, "immeuble2", change: made => made.DepositMonths = 1), hotel = Give(aya, "hotel", change: made => made.SalePrice = made.Paid);
            int rent = one.Ask;
            MoveInto(koffi, one);
            if (isOwnerBlocking) Do(aya, ActionKind.Block, koffi.Id);
            else Do(koffi, ActionKind.Block, aya.Id);
            Assert.That(koffi.World.HomeProperty, Is.EqualTo(one.Id));
            Assert.That(MarketOf(koffi), Is.Empty, "plus d'annonces entre eux");
            long before = OnWave(koffi);
            Do(koffi, ActionKind.BuyProperty, hotel.Id, hotel.SalePrice);
            Assert.That(LastNotice(koffi), Does.Contain("n'existe plus"), "et le refus n'en dit rien");
            Do(koffi, ActionKind.BookHotel, $"{hotel.Id}|{hotel.Ask}", 1);
            Assert.That(OnWave(koffi), Is.EqualTo(before));

            Do(aya, ActionKind.SetAsk, one.Id, 0);
            Do(koffi, ActionKind.LeaveUnit, one.Id);
            Assert.That(one.Units.Single(unit => unit.IsPlayer).EndDay, Is.GreaterThan(0), "on peut toujours partir");
            Quit(koffi);
            Quit(aya);
            NextMonth();
            Assert.That(Now(one.Id).Till, Is.EqualTo(2 * rent), "le loyer tombe quand même");
        }

        /// <summary>Le bail finit pendant qu'il dort à l'hôtel : il y reste, et rentre ensuite chez un parent, caution rendue.</summary>
        [Test]
        public void Lease_EndingDuringAStay_LeavesTheRoom_AndGivesTheDepositBack()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property one = Give(aya, "immeuble2", change: made => made.DepositMonths = 2), hotel = Give(aya, "hotel");
            MoveInto(koffi, one);
            Do(aya, ActionKind.EndLease, one.Id, one.Units.FindIndex(unit => unit.IsPlayer));
            Do(aya, ActionKind.EndLease, one.Id, one.Units.FindIndex(unit => unit.IsPlayer));
            Assert.That(LastNotice(aya), Does.Contain("déjà prévu"));
            Tenancy lease = one.Units.Single(unit => unit.IsPlayer);
            Assert.That(lease.EndDay, Is.EqualTo(koffi.World.Clock.Day + Realty.DaysPerMonth));
            int deposit = lease.Deposit;
            koffi.World.TrySpend(koffi.World.Money);
            // La veille au soir, il prend trois nuits ; à minuit, le bail finit.
            MoveClock(now.AddSeconds(MonthSeconds - 120), aya, koffi);
            Do(koffi, ActionKind.BookHotel, $"{hotel.Id}|{hotel.Ask}", 3);
            Assert.That(koffi.World.IsStaying, LastNotice(koffi));
            for (int i = 0; i < 6; i++) Wait(30);
            Assert.That((koffi.World.HomeProperty, koffi.World.IsStaying, koffi.World.StayProperty), Is.EqualTo(("", true, hotel.Id)));
            Assert.That(koffi.World.Money, Is.InRange(deposit, deposit + 50000), "la caution revient en liquide, aux souhaits près");
            Assert.That(one.Units.Exists(unit => unit.IsPlayer), Is.False);
            Do(koffi, ActionKind.EndStay);
            Assert.That((koffi.World.IsStaying, koffi.World.IsWithFamily), Is.EqualTo((false, true)));
            Assert.That(koffi.Player.Account.ToRate, Is.EqualTo(hotel.Id));
        }

        /// <summary>Le loyer tombe à la même date pour tous : en entrant en cours de mois, on ne paie que les jours qui restent.</summary>
        [Test]
        public void Lease_FirstRent_CoversOnlyTheDaysLeft([Values(0, 1, 2)] int moment)
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            int days = moment == 0 ? 0 : moment == 1 ? Realty.DaysPerMonth / 2 : Realty.DaysPerMonth - 1, left = Realty.DaysPerMonth - days;
            MoveClock(now.AddSeconds((days + 0.5) * GameDay), aya, koffi);
            Property one = Give(aya, "immeuble2", change: made => made.DepositMonths = 1);
            int rent = one.Ask, first = (int)((long)rent * left / Realty.DaysPerMonth);
            Assert.That(Realty.FirstRent(rent, koffi.World.Clock), Is.EqualTo(first));

            Ruin(koffi);
            koffi.World.Wave.ReceivePot(first + rent - koffi.World.Deposit - 1, "Test");
            Rent(koffi, one);
            Assert.That(LastNotice(koffi), Does.Contain($"Il manque {Francs.Of(1)}"));
            koffi.World.Wave.ReceivePot(Rich, "Test");
            long before = OnWave(koffi);
            int back = koffi.World.Deposit;
            Rent(koffi, one);
            Do(koffi, ActionKind.RentUnit, RentText(one), one.Ask, number: koffi.Actions);
            Assert.That((before - OnWave(koffi), one.Till), Is.EqualTo(((long)first + rent - back, first)));
            Assert.That((one.Units.Single(unit => unit.IsPlayer).Rent, koffi.World.Rent), Is.EqualTo((rent, rent)), "le loyer du bail reste entier");
            Do(aya, ActionKind.SetAsk, one.Id, 0);
            Quit(koffi);
            Quit(aya);
            NextMonth();
            Assert.That(Now(one.Id).Till, Is.EqualTo(first + rent), "puis un mois plein à la date commune");
        }

        /// <summary>Le compte est écrit, pas le registre ; au redémarrage, le dernier logement est pris : le premier loyer et la caution reviennent.</summary>
        [Test]
        public void Lease_ThatFails_GivesTheFirstRentAndTheDepositBack()
        {
            var disk = new CivicDisk(folder);
            server = new GameServer(disk, ChatFilter.FromFile(Path.Combine(AppContext.BaseDirectory, "mots_interdits.txt")), () => now, new StartPoint { Money = 700000, Education = Education.Master }) { HasTraffic = false };
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            MoveClock(now.AddSeconds((Realty.DaysPerMonth / 2 + 0.5) * GameDay), aya, koffi);
            // Les jours passés d'abord : un habitant du jeu prendrait la villa.
            Wait(1);
            Property one = Give(aya, "villa", change: made => made.DepositMonths = 1);
            int rent = one.Ask, first = Realty.FirstRent(rent, koffi.World.Clock);
            Assert.That(first, Is.InRange(1, rent - 1));
            Wait(6);
            server.SaveAll();
            koffi.World.TrySpend(koffi.World.Money);
            long before = OnWave(koffi) + koffi.World.Deposit, owner = OnWave(aya);
            disk.Left = 1;
            Assert.Throws<IOException>(() => Rent(koffi, one));

            string file = Path.Combine(folder, "biens.json");
            JsonNode state = JsonNode.Parse(File.ReadAllText(file));
            JsonNode unit = state["Holdings"][0]["Property"]["Units"][0];
            Assert.That((string)unit["Name"], Is.Empty, "le registre ne l'a pas écrit");
            unit["Name"] = "Voisin";
            unit["Rent"] = rent;
            File.WriteAllText(file, state.ToJsonString());
            for (int i = 0; i < 2; i++)
            {
                server = NewServer();
                Phone back = Join("", koffi.Token);
                for (int j = 0; j < 3; j++) Wait(6);
                Assert.That(PaidTo(back, "remboursement"), Is.EqualTo(1));
                Assert.That(back.World.Wave.History.Single(entry => entry.label.Contains("remboursement")).amount, Is.EqualTo(first), "le prorata, pas le loyer entier");
                // Sa nouvelle caution et l'ancienne reviennent aussi ; les souhaits ajoutent un peu de liquide.
                Assert.That(OnWave(back) + back.World.Money - before, Is.InRange(0, 50000), "rien n'est perdu ni doublé");
                Assert.That((back.World.HomeProperty, back.World.IsWithFamily, Now(one.Id).Till, Now(one.Id).Taken), Is.EqualTo(("", true, 0, 1)));
                server.SaveAll();
            }
            Assert.That(OnWave(Join("", aya.Token)), Is.EqualTo(owner));
        }

        /// <summary>Bloqués, un locataire et un acheteur ne se retrouvent pas liés par une vente ; le refus ne dit pas pourquoi.</summary>
        [Test]
        public void Sale_IsRefused_WhenATenantAndTheBuyerAreBlocked([Values] bool isTenantBlocking)
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi"), awa = Wealthy("Awa");
            Property one = Give(aya, "immeuble2", change: made => made.SalePrice = made.Paid);
            MoveInto(koffi, one);
            (Phone from, Phone to) = isTenantBlocking ? (koffi, awa) : (awa, koffi);
            Do(from, ActionKind.Block, to.Id);
            long before = OnWave(awa);
            Do(awa, ActionKind.BuyProperty, one.Id, one.SalePrice);
            Assert.That(LastNotice(awa), Is.EqualTo("Vente impossible pour le moment."));
            Assert.That((OnWave(awa), HoldingNow(one.Id).OwnerId), Is.EqualTo((before, aya.Id)));
            Assert.That(MarketOf(awa).Single(listing => listing.Kind == ListingKind.Sale).Problem, Is.EqualTo("Vente impossible pour le moment"));

            Do(from, ActionKind.Unblock, to.Id);
            Do(awa, ActionKind.BuyProperty, one.Id, one.SalePrice);
            Assert.That(HoldingNow(one.Id).OwnerId, Is.EqualTo(awa.Id), LastNotice(awa));
        }

        [Test]
        public void LivesIn_IsFalse_ForTheHomeOfAPlayer()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property one = Give(aya, "immeuble2", change: made => made.DepositMonths = 1);
            Commune yopougon = Abidjan.City.Find("yopougon");
            Assert.That(koffi.World.LivesIn(yopougon, HousingType.Studio), "loué à l'agence");
            MoveInto(koffi, one);
            Assert.That(koffi.World.LivesIn(yopougon, HousingType.TwoRooms), Is.False);
            // Le même logement à l'agence reste donc à louer, et le bail du joueur se ferme.
            Do(koffi, ActionKind.MoveHome, "yopougon", (int)HousingType.TwoRooms);
            Wait(1);
            Assert.That((koffi.World.HomeProperty, koffi.World.LivesIn(yopougon, HousingType.TwoRooms)), Is.EqualTo(("", true)), LastNotice(koffi));
            Assert.That(one.Taken, Is.Zero);
        }

        /// <summary>Locataire sans un franc, avec un colocataire qui paie sa part. Renvoie ce que le propriétaire reçoit, premier loyer non compris.</summary>
        (World World, Func<int> Received, int Share) SharedFlat(int rent, int deposit)
        {
            var world = new World(Abidjan.City, "Aya", 1, SharedTime.At(now), "gourmand", new StartPoint { Money = 700000, Education = Education.Master });
            world.Phone.BuyHandset(Handset.Find("occasion"));
            world.Phone.BuySim(Operator.Find("mandarine"));
            world.Wave.ReceivePot(Rich, "Test");
            world.RentFrom("bien", Abidjan.City.Find("yopougon"), HousingType.TwoRooms, rent, deposit, rent);
            int received = 0;
            world.OnRentPaid = (_, amount) => received += amount;
            var mate = new Housemate { Person = Household.Person("koffi"), SinceDay = world.Clock.Day };
            ((List<Housemate>)typeof(Household).GetField("mates", Hidden).GetValue(world.Household)).Add(mate);
            world.Wave.TryPay(world.Wave.Balance, "Folie");
            world.TrySpend(world.Money);
            int share = world.Household.ShareOf(mate);
            Assert.That(share, Is.InRange(1, rent - 1));
            return (world, () => received, share);
        }

        static void CloseMonths(World world, int months) => world.AdvanceTo(world.Clock.TotalMinutes + months * Realty.DaysPerMonth * GameClock.MinutesPerDay, false);

        [Test]
        public void Deposit_NeverCoversMoreThanWhatIsDue_WithAFlatmate()
        {
            const int Rent = 260000;
            (World world, Func<int> received, int share) = SharedFlat(Rent, 2 * Rent);
            int due = Rent + world.UtilityBill - share;
            Assert.That(due, Is.LessThan(Rent), "sinon le cas n'est pas joué");
            CloseMonths(world, 1);
            Assert.That((world.Debt, world.UnpaidMonths), Is.EqualTo((0, 0)), "ni dette négative, ni impayé");
            Assert.That(2 * Rent - world.Deposit, Is.EqualTo(due), "la caution paie ce qui est dû, pas plus");
            Assert.That(received(), Is.EqualTo(Rent), "le propriétaire reçoit tout : le colocataire a payé le reste");
        }

        /// <summary>Il ne reste qu'un bout de caution : elle ne paie rien, puis le joueur règle sa dette. Le propriétaire touche un loyer, pas plus.</summary>
        [Test]
        public void Deposit_TooSmallForTheRent_IsKept_AndTheOwnerIsPaidOnce()
        {
            const int Rent = 260000, Deposit = 50000;
            (World world, Func<int> received, _) = SharedFlat(Rent, Deposit);
            CloseMonths(world, 1);
            Assert.That((world.Deposit, received(), world.UnpaidMonths), Is.EqualTo((Deposit, 0, 1)), "un loyer entier ou rien");
            world.Wave.ReceivePot(Rich, "Test");
            Assert.That(world.PayDebt());
            Assert.That(received(), Is.EqualTo(Rent), "un mois, un loyer");
        }

        /// <summary>La réserve d'avant le mois long garde sa valeur : 96 jours pour 7, une seule fois, et 255 au plus.</summary>
        [TestCase(0, 0)]
        [TestCase(7, 96)]
        [TestCase(14, 192)]
        [TestCase(30, 255)]
        public void Business_StockOfAnOldSave_IsConvertedOnce(int old, int expected)
        {
            Phone aya = Wealthy("Aya");
            Wait(5);
            Do(aya, ActionKind.BuyBusiness, "lavage yopougon");
            Assert.That(aya.World.Businesses.Find("lavage"), Is.Not.Null, LastNotice(aya));
            Alter(aya, life => life.businesses.Single().stock = old);
            string token = aya.Token;
            Quit(aya);
            string file = Directory.GetFiles(Path.Combine(folder, "comptes"), "*.json").Single();
            JsonNode account = JsonNode.Parse(File.ReadAllText(file));
            Assert.That((int)account["Life"]["version"], Is.EqualTo(SaveData.CurrentVersion));
            account["Life"]["version"] = 1;
            account["Life"]["businesses"][0]["stock"] = old;
            File.WriteAllText(file, account.ToJsonString());
            for (int i = 0; i < 3; i++)
            {
                server = NewServer();
                aya = Join("", token);
                Assert.That(aya.World.Businesses.Find("lavage").stock, Is.EqualTo(expected), $"ouverture {i + 1}");
                server.SaveAll();
            }
        }

        // ---------------------------------------------------------------- Hôtel

        [Test]
        public void Hotel_StayIsPaidOnce_AndTheLastRoomGoesToTheFirst()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi"), awa = Wealthy("Awa");
            Property hotel = Give(aya, "hotel", change: made => made.Guests = made.Kind.Units - 1);
            string offer = $"{hotel.Id}|{hotel.Ask}";
            long before = OnWave(koffi), awaBefore = OnWave(awa);
            foreach ((string text, int nights, string told) in new[]
            {
                (offer, 0, "nuits au plus"), (offer, -3, "nuits au plus"), (offer, Realty.MaxNights + 1, "nuits au plus"), ($"{hotel.Id}|{hotel.Ask - 500}", 1, "a changé"),
                (hotel.Id, 1, "n'existe plus"), ("inconnu|1", 1, "n'existe plus")
            })
            {
                Do(koffi, ActionKind.BookHotel, text, nights);
                Assert.That(LastNotice(koffi), Does.Contain(told), $"{text} {nights}");
            }
            Do(aya, ActionKind.BookHotel, offer, 1);
            Assert.That(LastNotice(aya), Does.Contain("ton hôtel"));
            Assert.That(OnWave(koffi), Is.EqualTo(before));

            int price = Realty.StayPrice(hotel.Ask, 3);
            Assert.That(price, Is.LessThan(3 * hotel.Ask), "remise des longs séjours");
            Do(koffi, ActionKind.BookHotel, offer, 3);
            Do(awa, ActionKind.BookHotel, offer, 3);
            Assert.That(LastNotice(awa), Does.Contain("plein"));
            Do(koffi, ActionKind.BookHotel, offer, 3, number: koffi.Actions);
            Do(koffi, ActionKind.BookHotel, offer, 3);
            Assert.That((before - OnWave(koffi), awaBefore - OnWave(awa), hotel.Till), Is.EqualTo(((long)price, 0L, price)));
        }

        [Test]
        public void Hotel_IsRatedOnce_AndNeverByItsOwner()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property hotel = Give(aya, "hotel");
            Do(koffi, ActionKind.RateHotel, hotel.Id, 1);
            Do(aya, ActionKind.RateHotel, hotel.Id, 5);
            Assert.That(hotel.StarCount, Is.Zero, "il faut y avoir dormi");
            for (int stay = 0; stay < 2; stay++)
            {
                Do(koffi, ActionKind.BookHotel, $"{hotel.Id}|{hotel.Ask}", 1);
                Do(koffi, ActionKind.RateHotel, hotel.Id, 4);
                Assert.That(hotel.StarCount, Is.EqualTo(stay), "pas avant la fin du séjour");
                Do(koffi, ActionKind.EndStay);
                Assert.That(BookOf(koffi).ToRateId, Is.EqualTo(stay == 0 ? hotel.Id : ""));
                foreach (int stars in new[] { 0, 6, -1, 4, 4 }) Do(koffi, ActionKind.RateHotel, hotel.Id, stars);
                Assert.That((hotel.StarCount, hotel.StarSum), Is.EqualTo((1, 4)), "un avis par mois");
            }
        }

        [Test]
        public void Hotel_EquipmentIsPaidOnce_AfterADoubleTap()
        {
            Phone aya = Wealthy("Aya");
            Property hotel = Give(aya, "hotel");
            long before = OnWave(aya);
            int price = hotel.LevelPrice;
            Do(aya, ActionKind.UpgradeHotel, hotel.Id);
            Do(aya, ActionKind.UpgradeHotel, hotel.Id, number: aya.Actions);
            Do(aya, ActionKind.UpgradeHotel, hotel.Id);
            Assert.That((hotel.Level, before - OnWave(aya)), Is.EqualTo((1, (long)price)));
            for (int i = 0; i < 2; i++)
            {
                Wait(11);
                Do(aya, ActionKind.UpgradeHotel, hotel.Id);
            }
            Assert.That((hotel.Level, before - OnWave(aya)), Is.EqualTo((2, 2L * price)), "deux niveaux, pas trois");
            Assert.That(LastNotice(aya), Does.Contain("meilleur équipement"));
        }

        // ---------------------------------------------------------------- Argent sale, La Vague fermée, prison

        /// <summary>Chaque dépense, avec son prix : le client puis le propriétaire.</summary>
        (Phone Payer, ActionKind Kind, string Text, int Value, int Price) Expense(string what, Phone aya, Phone koffi)
        {
            Property Made(string kind, Action<Property> change = null) => Give(aya, kind, "abobo", change);
            switch (what)
            {
                case "terrain": return (koffi, ActionKind.BuyParcel, "abobo", 200, Realty.LandPrice("abobo", 200));
                case "chantier":
                    Property site = Made("villa", one => one.Stage = BuildStage.Land);
                    return (aya, ActionKind.BuildProperty, site.Id, 0, site.NextPrice);
                case "réparation":
                    Property old = Made("villa", one => one.Condition = 90);
                    return (aya, ActionKind.RepairProperty, old.Id, 0, old.RepairPrice);
                case "équipement":
                    Property hotel = Made("hotel");
                    return (aya, ActionKind.UpgradeHotel, hotel.Id, 0, hotel.LevelPrice);
                case "achat":
                    Property sold = Made("", one => one.SalePrice = one.Paid);
                    return (koffi, ActionKind.BuyProperty, sold.Id, sold.SalePrice, sold.SalePrice);
                case "location":
                    Property home = Made("immeuble2", one => one.DepositMonths = 1);
                    return (koffi, ActionKind.RentUnit, RentText(home), home.Ask, 2 * home.Ask);
                default:
                    Property rooms = Made("hotel");
                    return (koffi, ActionKind.BookHotel, $"{rooms.Id}|{rooms.Ask}", 2, Realty.StayPrice(rooms.Ask, 2));
            }
        }

        [Test]
        public void Realty_RefusesDirtyMoney_ABlockedWave_AndPrison([Values("terrain", "chantier", "réparation", "équipement", "achat", "location", "nuits")] string what, [Values("sale", "bloquée", "prison")] string why)
        {
            Phone aya = Wealthy("Aya", 0), koffi = Wealthy("Koffi", 0);
            (Phone payer, ActionKind kind, string text, int value, int price) = Expense(what, aya, koffi);
            Ruin(payer);
            int own = what == "location" ? payer.World.Deposit : 0;
            if (why == "sale")
            {
                // Il ne manque que ce que l'argent marqué pourrait payer.
                int dirty = Math.Min(price - own, 900000);
                payer.World.TakeBack(dirty, dirty);
                if (price - own > dirty) payer.World.Wave.ReceivePot(price - own - dirty, "Test");
                Assert.That(payer.World.DirtyMoney, Is.EqualTo(dirty));
            }
            else payer.World.Wave.ReceivePot(price, "Test");
            if (why == "bloquée") BlockWave(payer);
            if (why == "prison")
            {
                payer.World.Law.Arrest("Test.");
                Assert.That(payer.World.Law.IsJailed);
            }
            string before = Picture(aya, koffi);
            Do(payer, kind, text, value);
            Assert.That(LastNotice(payer), Does.Contain(why == "sale" ? Dirty : why == "bloquée" ? "Il manque" : "prison"));
            Assert.That(Picture(aya, koffi), Is.EqualTo(before), "rien n'a bougé");
            if (why != "sale") return;

            payer.World.Wave.ReceivePot(price, "Test");
            int marked = payer.World.DirtyMoney;
            Do(payer, kind, text, value);
            Assert.That(Picture(aya, koffi), Is.Not.EqualTo(before), LastNotice(payer));
            Assert.That(payer.World.DirtyMoney, Is.EqualTo(marked), "l'argent propre paie, l'autre reste marqué");
        }

        [Test]
        public void Realty_NeedsASimCard()
        {
            Phone aya = Wealthy("Aya"), koffi = JoinStreet("Koffi");
            Property one = Give(aya, "immeuble2", change: made => made.SalePrice = made.Paid);
            koffi.World.Earn(300000);
            foreach ((ActionKind kind, string text, int value) in new[]
                { (ActionKind.BuyParcel, "abobo", 200), (ActionKind.BuyProperty, one.Id, one.SalePrice), (ActionKind.RentUnit, RentText(one), one.Ask) })
            {
                Do(koffi, kind, text, value);
                Assert.That(LastNotice(koffi), Is.EqualTo("Il te faut une puce."));
            }
            Assert.That((koffi.World.HomeProperty, HoldingNow(one.Id).OwnerId, Registry().Holdings.Count), Is.EqualTo(("", aya.Id, 1)));
        }

        /// <summary>Son locataire n'a que de l'argent marqué : le propriétaire n'en reçoit rien, et c'est un mois impayé.</summary>
        [Test]
        public void Lease_RentIsNeverPaidWithDirtyMoney()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi");
            Property one = Give(aya, "immeuble2");
            MoveInto(koffi, one);
            int rent = one.Ask;
            Do(aya, ActionKind.SetAsk, one.Id, 0);
            Ruin(koffi);
            koffi.World.TakeBack(900000, 900000);
            Quit(koffi);
            Quit(aya);
            NextMonth();
            Assert.That((Now(one.Id).Till, Now(one.Id).Units.Single(unit => unit.IsPlayer).UnpaidMonths), Is.EqualTo((rent, 1)));
            Assert.That(LifeOf(koffi).dirtyMoney, Is.GreaterThan(900000 - rent), "ses courses sortent de sa poche, pas le loyer");
        }

        // ---------------------------------------------------------------- Dans la rue

        /// <summary>Un immeuble prend une grande parcelle où se trouvaient une maison et un commerce : ils se retrouvent plus loin, une seule fois.</summary>
        [Test]
        public void Building_MovesTheHouseAndTheShop_ThatStoodThere()
        {
            Phone aya = Wealthy("Aya"), koffi = Wealthy("Koffi"), awa = Wealthy("Awa");
            foreach (Phone phone in new[] { koffi, awa })
            {
                Do(phone, ActionKind.GoHome);
                Do(phone, ActionKind.MoveHome, "bingerville", (int)HousingType.Studio);
                Do(phone, ActionKind.GoOut);
            }
            Wait(5);
            Do(awa, ActionKind.BuyBusiness, "lavage bingerville");
            Assert.That(awa.World.Businesses.Owned.Count, Is.EqualTo(1), LastNotice(awa));
            StreetMap street = StreetMap.Of("bingerville");
            Instance instance = koffi.Player.Instance;
            int estate = Plots.CommonCount(street);
            int[] covers = Plots.Of(street)[estate].Covers;
            // Koffi habite, et Awa tient son commerce, là où l'immeuble va se dresser.
            instance.Houses.Remove(koffi.Player.Plot);
            instance.Houses.Remove(awa.Player.Plot);
            koffi.Player.Plot = covers[0];
            instance.Houses[covers[0]] = koffi.Player;
            KeyValuePair<int, StreetShop> shop = instance.Shops.Single();
            instance.Shops.Remove(shop.Key);
            instance.Shops[covers[1]] = shop.Value;
            int free = Enumerable.Range(0, estate).First(plot => !instance.Houses.ContainsKey(plot) && !covers.Contains(plot));
            awa.Player.Plot = free;
            instance.Houses[free] = awa.Player;

            Give(aya, "immeuble2", "bingerville");
            Call("SyncBuildings", null, server.DistrictOf("bingerville"));
            Wait(1);
            Assert.That(instance.Buildings.Keys, Is.EquivalentTo(new[] { estate }));
            Assert.That(instance.Houses.Values, Is.EquivalentTo(new[] { koffi.Player, awa.Player }), "chacun garde une maison, une seule");
            Assert.That(instance.Shops.Values.Select(each => each.Owner), Is.EquivalentTo(new[] { awa.Player }));
            int[] used = instance.Houses.Keys.Concat(instance.Shops.Keys).ToArray();
            Assert.That(used, Is.Unique.And.No.Member(estate));
            Assert.That(used.Intersect(covers), Is.Empty, "personne sous l'immeuble");
            Facade seen = LastFacade(koffi, estate);
            Assert.That((seen.Id, seen.BuildingId), Is.EqualTo((aya.Id, "immeuble2")));
            Assert.That(LastFacade(koffi, instance.Shops.Keys.Single()).BusinessId, Is.EqualTo("lavage"));
            Assert.That(LastFacade(awa, koffi.Player.Plot).Id, Is.EqualTo(koffi.Id));

            // Bloqué, il voit l'immeuble sans savoir à qui il est.
            Do(aya, ActionKind.Block, koffi.Id);
            seen = LastFacade(koffi, estate);
            Assert.That((seen.Id, seen.BuildingId, seen.PropertyId), Is.EqualTo((Facade.Someone, "immeuble2", "")));
        }

        // ---------------------------------------------------------------- Dix-huit ans

        Phone YoungAndRich(string name)
        {
            Phone phone = Equip(JoinYoung(name));
            phone.World.Wave.ReceivePot(Rich, "Test");
            return phone;
        }

        [Test]
        public void ComingOfAge_RepaysTheOwner_AndHousesTheTenant()
        {
            OpenTowns();
            Phone aya = YoungAndRich("Aya"), koffi = YoungAndRich("Koffi");
            Property one = Give(aya, "immeuble2", change: made => { made.Till = 40000; made.Condition = 50; made.DepositMonths = 1; }, on: youth), land = Give(aya, "", on: youth);
            Do(koffi, ActionKind.RentUnit, RentText(one), one.Ask, on: youth);
            Assert.That(koffi.World.HomeProperty, Is.EqualTo(one.Id), LastNotice(koffi));
            koffi.World.TrySpend(koffi.World.Money);
            long expected = OnWave(aya) + one.Paid + land.Paid + one.Till;
            int deposit = koffi.World.Deposit;
            Assert.That(youth.SetAge(aya.Id, AgeState.Adult, "essai"));
            for (int i = 0; i < 3; i++) TickBoth(6);
            Phone adult = Join("", aya.Token);
            Assert.That(OnWave(adult), Is.EqualTo(expected), "au prix payé, caisse comprise");
            Assert.That((Registry(youth).Holdings.Count, Registry(youth).Payouts.Count, Registry(youth).Ends.Count), Is.EqualTo((0, 0, 0)));
            Assert.That((koffi.World.HomeProperty, koffi.World.IsWithFamily), Is.EqualTo(("", true)), "un parent l'héberge");
            Assert.That(koffi.World.Money, Is.InRange(deposit, deposit + 50000), "caution rendue, aux souhaits près");
            Assert.That(BookOf(adult).Mine, Is.Empty);
        }

        [Test]
        public void ComingOfAge_OfATenant_FreesTheUnit()
        {
            OpenTowns();
            Phone aya = YoungAndRich("Aya"), koffi = YoungAndRich("Koffi");
            Property one = Give(aya, "immeuble2", change: made => made.DepositMonths = 1, on: youth);
            Do(koffi, ActionKind.RentUnit, RentText(one), one.Ask, on: youth);
            Assert.That(one.Taken, Is.EqualTo(1), LastNotice(koffi));
            int till = one.Till, deposit = koffi.World.Deposit;
            long before = OnWave(koffi);
            Assert.That(youth.SetAge(koffi.Id, AgeState.Adult, "essai"));
            for (int i = 0; i < 3; i++) TickBoth(6);
            Phone adult = Join("", koffi.Token);
            Assert.That((one.Units.Count(unit => unit.IsPlayer), one.Till), Is.EqualTo((0, till)));
            Assert.That((adult.World.HomeProperty, adult.World.HasHome, adult.World.Deposit, OnWave(adult)), Is.EqualTo(("", true, deposit, before)), "l'agence lui loue le même logement");
            Assert.That(Notices(aya, "a quitté ton logement"), Is.EqualTo(1));
        }

        /// <summary>Le programme s'arrête après chaque écriture du passage : l'argent est celui d'un passage sans panne.</summary>
        [Test]
        public void ComingOfAge_NeitherLosesNorDoubles_WhenTheServerIsCut([Values] bool isOwnerLeaving)
        {
            string home = folder;
            try
            {
                string expected = null;
                int crashes = 0;
                for (int writes = -1, last = int.MaxValue; writes < last; writes++)
                {
                    folder = Path.Combine(home, "panne" + writes);
                    now = SharedTime.Epoch.AddDays(100);
                    var budget = new Budget();
                    OpenTowns(new SharedDisk(folder, budget), new SharedDisk(folder + "/jeunes", budget));
                    Phone aya = YoungAndRich("Aya"), koffi = YoungAndRich("Koffi");
                    Property one = Give(aya, "immeuble2", change: made => { made.Till = 40000; made.DepositMonths = 2; }, on: youth);
                    Do(koffi, ActionKind.RentUnit, RentText(one), one.Ask, on: youth);
                    foreach (Phone phone in new[] { aya, koffi }) phone.World.TrySpend(phone.World.Money);
                    for (int i = 0; i < 3; i++) TickBoth(6);
                    youth.SaveAll();
                    Phone leaver = isOwnerLeaving ? aya : koffi, stays = isOwnerLeaving ? koffi : aya;
                    budget.Used = 0;
                    budget.Left = writes < 0 ? int.MaxValue : writes;
                    try
                    {
                        youth.SetAge(leaver.Id, AgeState.Adult, "essai");
                        now = now.AddSeconds(1);
                        youth.Tick();
                    }
                    catch (IOException) { }
                    if (writes < 0) last = budget.Used;
                    else crashes++;

                    OpenTowns();
                    // L'âge n'était pas encore écrit : on le redonne.
                    if (youth.Owns(leaver.Id)) youth.SetAge(leaver.Id, AgeState.Adult, "essai");
                    for (int i = 0; i < 4; i++) TickBoth(6);
                    Phone gone = Join("", leaver.Token), here = Join("", stays.Token, youth);
                    TickBoth(6);
                    Assert.That((gone.Player != null, here.Player != null), Is.EqualTo((true, true)), $"panne après {writes} écritures");
                    PropertyState state = Registry(youth);
                    string seen = string.Join("\n", new[] { gone, here }.Select(phone => $"{OnWave(phone)} {phone.World.Money / 100000} {phone.World.HomeProperty.Length} {phone.World.Deposit} {phone.World.Rent} {phone.Player.Account.Orders.Count}"))
                        + $"\n{state.Holdings.Count} {state.Holdings.Sum(holding => (long)holding.Property.Till)} {state.Holdings.Sum(holding => holding.Property.Units.Count(unit => unit.IsPlayer))} {state.Payouts.Count} {state.Ends.Count}";
                    expected ??= seen;
                    Assert.That(seen, Is.EqualTo(expected), $"panne après {writes} écritures");
                }
                Assert.That(crashes, Is.GreaterThan(3));
            }
            finally { folder = home; }
        }

        // ---------------------------------------------------------------- Plafond des clients du jeu

        /// <summary>Un hasard qui tire toujours le premier choix : le client laisse un pourboire.</summary>
        sealed class FirstChoice : Random
        {
            public override int Next(int most) => 0;
        }

        /// <summary>Prend un client du jeu, le mène au bout, et renvoie ce qu'il a payé, pourboire compris.</summary>
        long ServeGuest(Phone driver)
        {
            WaitFor(() => driver.Player.Offered != null, 130, "un client appelle");
            RemoteOffer offer = OfferOf(driver);
            Do(driver, ActionKind.AcceptRide, "", offer.Id);
            ParkAt(driver, TripOf(driver).Target);
            WaitFor(() => TripOf(driver).Phase == TripPhase.Riding, 3, "en route");
            // La destination est tirée au sort : on saute la route, qui a ses propres tests.
            if (offer.Service == Service.UriGo) Call("MoveCar", null, driver.Player.OwnCar, offer.To, Roads.Of(offer.To).ParkNear(StreetMap.Of(offer.To).Spawn, driver.Player.OwnCar.Model), 1, null, false);
            driver.Player.OwnCar.Trip.Shocks = driver.Player.OwnCar.Trip.Fines = 0;
            FieldInfo dice = typeof(GameServer).GetField("dice", Hidden);
            object usual = dice.GetValue(server);
            dice.SetValue(server, new FirstChoice());
            // Loin des souhaits, qui rapportent du liquide au hasard : seules les lignes de la course comptent.
            long before = OnWave(driver) + driver.World.Money;
            driver.Packets.Clear();
            ParkAt(driver, driver.Player.OwnCar.Trip.Drop);
            dice.SetValue(server, usual);
            Assert.That(TripOf(driver), Is.Null, "arrivé");
            string told = driver.All(ServerMessage.Notice).Select(packet => packet.Text()).Single(text => text.Contains("5 étoiles"));
            int paid = Fares.Gain(offer.Price) + Fares.Tips[1];
            Assert.That(told, Does.Contain($"+{paid} F"));
            Assert.That(OnWave(driver) + driver.World.Money - before, Is.GreaterThanOrEqualTo(paid));
            return paid;
        }

        [Test]
        public void GuestLimit_CountsRidesAndDeliveries_WithTheTip([Values] bool isCourier)
        {
            Phone koffi = isCourier ? JoinCourier("Koffi") : JoinDriver("Koffi");
            Service service = isCourier ? Service.UriDeliver : Service.UriGo;
            long paid = ServeGuest(koffi);
            GuestTakings takings = koffi.Player.Account.Guests;
            Assert.That((takings.Earned, takings.Day), Is.EqualTo(((int)paid, koffi.World.Clock.Day)));

            // Un franc sous le plafond : encore un client, payé en entier, puis plus personne.
            takings.Earned = Fares.GuestLimit(service) - 1;
            paid = ServeGuest(koffi);
            Assert.That(takings.Earned, Is.EqualTo(Fares.GuestLimit(service) - 1 + paid));
            for (int i = 0; i < 90; i++)
            {
                Wait(1);
                Assert.That(koffi.Player.Offered, Is.Null);
            }
            server.SaveAll();
            server = NewServer();
            Assert.That(server.FindByToken(koffi.Token).Guests.Earned, Is.EqualTo(takings.Earned), "gardé après un redémarrage");
        }

        [Test]
        public void GuestLimit_IsShared_ByEveryVehicle()
        {
            Phone koffi = JoinCourier("Koffi");
            koffi.World.Wave.ReceivePot(1000000, "Test");
            koffi.World.Earn(200000);
            int earned = (int)ServeGuest(koffi);
            void Change(string rental)
            {
                Do(koffi, ActionKind.LeaveCar);
                Do(koffi, ActionKind.ReturnCar);
                Assert.That(koffi.World.Garage.Car, Is.Null, LastNotice(koffi));
                Do(koffi, ActionKind.RentCar, rental);
                Do(koffi, ActionKind.TakeCar);
                Board(koffi, koffi, true);
                Assert.That(koffi.Player.Car, Is.Not.Null, LastNotice(koffi));
            }
            bool HasLine(string to)
            {
                Do(koffi, ActionKind.StartLine, to);
                bool has = koffi.Player.OwnCar.Line != null;
                if (has) Do(koffi, ActionKind.CancelRide);
                return has;
            }
            Change("ligne_gbaka");
            GuestTakings takings = koffi.Player.Account.Guests;
            Assert.That(takings.Earned, Is.EqualTo(earned));
            takings.Earned = Fares.GuestLimit(Service.WoroWoro);
            Assert.That(HasLine("attecoube"), "le gbaka va plus haut");
            Change("ligne_woro");
            Assert.That(takings.Earned, Is.EqualTo(Fares.GuestLimit(Service.WoroWoro)));
            Assert.That(HasLine("Galaxie Yop"), Is.False, "le woro-woro, non");
            Assert.That(LastNotice(koffi), Does.Contain("recette"));
            Change("cryptonne");
            Do(koffi, ActionKind.SetWorking, "", 1);
            for (int i = 0; i < 60; i++)
            {
                Wait(1);
                Assert.That(koffi.Player.Offered, Is.Null, "ni la moto");
            }
        }

        [Test]
        public void GuestLimit_IgnoresRealPlayers()
        {
            Phone koffi = JoinCourier("Koffi"), aya = Equip(JoinStreet("Aya"));
            Do(aya, ActionKind.GoHome);
            Do(aya, ActionKind.OrderMeal, MealAt(Kitchen.Of("yopougon")[0]));
            Do(koffi, ActionKind.AcceptRide, "", OfferOf(koffi).Id);
            ParkAt(koffi, TripOf(koffi).Target);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Riding, 3, "commande prise");
            ParkAt(koffi, TripOf(koffi).Target);
            WaitFor(() => TripOf(aya).Phase == TripPhase.Rating, 3, "livré");
            Do(aya, ActionKind.RateRide, "", 5 | 500 << 3);
            Assert.That(koffi.World.Garage.Deliveries, Is.EqualTo(1));
            Assert.That(koffi.Player.Account.Guests.Earned, Is.Zero);
        }
    }
}
