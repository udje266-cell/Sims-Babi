using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>MyBusiness : ouvrir depuis le téléphone, grandir par objectifs et travaux, embaucher des PNJ, s'y rendre, visiter un terrain, et des bâtiments tous différents.</summary>
    public partial class ServerTests
    {
        /// <summary>Dans la rue, avec un téléphone et de quoi ouvrir.</summary>
        Phone Caller(string name = "Aya", int wave = 20000000)
        {
            Phone phone = Backer(name, wave);
            ToStreet(phone);
            if (!phone.World.Phone.IsSmart) phone.World.Phone.BuyHandset(Handset.Find("occasion"));
            return phone;
        }

        static string Order(string kind, string name, string commune = "yopougon", int plot = -1, int paint = 21) => $"{kind}|3|{paint}|{commune}|{plot}|{name}";

        [Test]
        public void Growth_FoundedByPhone_OnTheChosenPlot_WithItsLook()
        {
            Phone aya = Caller();
            long before = aya.World.Wave.Total;
            FirmRefuses(aya, ActionKind.FoundCompany, Order("hotel", "Chez Aya", "ailleurs"), 0, "Choisis une commune");
            FirmRefuses(aya, ActionKind.FoundCompany, Order("hotel", "Chez Aya", plot: 999), 0, "terrain n'existe pas");
            FirmRefuses(aya, ActionKind.FoundCompany, Order("hotel", "Chez Aya", paint: 255), 0, "n'existe pas");
            FirmRefuses(aya, ActionKind.FoundCompany, Order("casino", "Chez Aya"), 0, "n'existe pas");
            int plot = Enumerable.Range(0, Plots.CommonCount(StreetMap.Of("yopougon"))).First(one => !aya.Player.Instance.Shops.ContainsKey(one) && !aya.Player.Instance.Houses.ContainsKey(one));
            Do(aya, ActionKind.FoundCompany, Order("hotel", "Chez Aya", plot: plot));
            Company one = FirmSeen(aya);
            Assert.That((one.Name, one.KindId, one.Level, one.Plot, one.Paint), Is.EqualTo(("Chez Aya", "hotel", 1, plot, (byte)21)), LastNotice(aya));
            Assert.That(before - aya.World.Wave.Total, Is.EqualTo(Company.CreationCost(CompanyKind.Find("hotel"), false)));
            Wait(1.1);
            Facade shown = FirmFacade(aya, one.Id);
            Assert.That((shown.Plot, shown.Level, shown.Paint, shown.Helpers), Is.EqualTo((plot, (byte)1, (byte)21, (byte)0)));
            FirmRefuses(aya, ActionKind.FoundCompany, Order("garba", "Encore"), 0, "une seule par personne");
        }

        /// <summary>Remplit les objectifs du niveau en cours dans le registre, et de quoi payer les travaux.</summary>
        void Fulfil(Phone boss, bool withMoney = true)
        {
            Company one = FirmWith(boss).Company;
            foreach (CompanyGoal goal in one.Stage.Goals)
                if (goal.Kind == GoalKind.Clients) one.ServedHere = goal.Target;
                else if (goal.Kind == GoalKind.Sales) one.SoldHere = goal.Target;
                else if (goal.Kind == GoalKind.Team) one.HelperCount = Math.Max(0, goal.Target - one.Team.Count);
            one.Till = withMoney ? one.Next.Works : one.Next.Works - 1;
            WriteFirms();
        }

        [TestCase("garba"), TestCase("hotel")]
        public void Growth_LevelsNeedGoalsThenWorks_UpToTheTop(string kind)
        {
            Phone aya = Founder("Aya", false, kind, Garba, 20000000);
            ToFirm(aya);
            Company one = FirmWith(aya).Company;
            one.Till = 2000000000;
            FirmRefuses(aya, ActionKind.UpgradeCompany, "", 2, "objectifs à remplir");
            for (int level = 2; level <= one.Kind.Stages.Length; level++)
            {
                Fulfil(aya, false);
                FirmRefuses(aya, ActionKind.UpgradeCompany, "", level, "il manque 1 F");
                Fulfil(aya);
                int resale = FirmWith(aya).Resale;
                FirmRefuses(aya, ActionKind.UpgradeCompany, "", level + 1, "vient de partir");
                Do(aya, ActionKind.UpgradeCompany, "", level);
                Assert.That((one.Level, one.Till, one.ServedHere, one.SoldHere), Is.EqualTo((level, 0, 0, 0)), LastNotice(aya));
                Assert.That(FirmWith(aya).Resale, Is.GreaterThan(resale), "les travaux se reprennent");
                Assert.That(one.Journal[0].Kind, Is.EqualTo(EntryKind.Works));
                Assert.That(FirmFacade(aya, one.Id).Level, Is.EqualTo(level), "la rue le voit");
                // Un deuxième appui ne paie pas le niveau d'après.
                Fulfil(aya);
                if (one.Next != null) FirmRefuses(aya, ActionKind.UpgradeCompany, "", level, "vient de partir");
                if (level == 3) break;
            }
            one.Level = one.Kind.Stages.Length;
            FirmRefuses(aya, ActionKind.UpgradeCompany, "", one.Level + 1, "plus haut niveau");
            Assert.That(one.Kind.Stages.Last().Floors, Is.EqualTo(kind == "hotel" ? 50 : 3));
        }

        [Test]
        public void Growth_OwedWagesAndOthers_HoldTheWorks()
        {
            Phone aya = Founder(), koffi = Backer("Koffi");
            Hire(aya, koffi);
            Fulfil(aya);
            FirmRefuses(koffi, ActionKind.UpgradeCompany, "", 2, "Seul le patron");
            FirmRefuses(koffi, ActionKind.SetHelpers, "", 1, "Seuls le patron");
            FirmRefuses(koffi, ActionKind.RepaintCompany, "", 3, "Seul le patron");
            FirmWith(aya).Company.Find(koffi.Id).Owed = 2000000000;
            WriteFirms();
            FirmRefuses(aya, ActionKind.UpgradeCompany, "", 2, "salaires sont dus");
            FirmRefuses(aya, ActionKind.SetHelpers, "", 1, "salaires sont dus");
        }

        [Test]
        public void Growth_ServedClients_CountForTheGoals_AtThePricesOfTheLevel()
        {
            (Phone aya, Phone koffi) = Serving();
            Company one = FirmWith(aya).Company;
            one.Level = 3;
            CompanyOrder order = NextOrder(koffi);
            int price = one.PriceOf(order.Item);
            Assert.That(price, Is.GreaterThan(one.Kind.Items[order.Item].Price));
            Serve(koffi, order);
            Assert.That((one.Till, one.ServedHere, one.SoldHere, one.SoldToday), Is.EqualTo((price, 1, price, price)));
        }

        [Test]
        public void Helpers_SellEveryGameDay_FromTheStock_AndAreMemorised()
        {
            Phone aya = Founder();
            ToFirm(aya);
            Company one = FirmWith(aya).Company;
            CompanyKind kind = one.Kind;
            int cost = Helpers.HireCost(kind, one.Stage), sales = Helpers.SalesOfOne(kind, one.Stage), net = sales - Helpers.PayOf(sales);
            Fill(aya, cost - 1, 100000);
            FirmRefuses(aya, ActionKind.SetHelpers, "", 1, "La caisse n'a que");
            Fill(aya, cost * 2, 100000);
            Do(aya, ActionKind.SetHelpers, "", 1);
            Do(aya, ActionKind.SetHelpers, "", 1);
            Assert.That((one.HelperCount, one.Till), Is.EqualTo((2, 0)), LastNotice(aya));
            Assert.That(FirmFacade(aya, one.Id).Helpers, Is.EqualTo(2));
            // Aucun quota : des PNJ dans toutes les places, sauf celle du patron.
            one.HelperCount = one.Stage.Seats - 2;
            Fill(aya, cost, 100000);
            Do(aya, ActionKind.SetHelpers, "", 1);
            Assert.That((one.HelperCount, one.Crew), Is.EqualTo((one.Stage.Seats - 1, one.Stage.Seats)), LastNotice(aya));
            Fill(aya, cost, 100000);
            FirmRefuses(aya, ActionKind.SetHelpers, "", 1, "L'équipe est complète");
            one.HelperCount = 2;
            Fill(aya, 0, 100000);
            Feed(aya);
            Wait(GameDay);
            Wait(1.1);
            Assert.That((one.Till, one.Stock, one.SoldHere, one.SoldToday), Is.EqualTo((2 * net, 100000 - 2 * sales, 2 * sales, 0)));
            Assert.That(one.Journal[0].Kind, Is.EqualTo(EntryKind.Helpers));
            // Sans marchandises, rien ; et jamais plus que la réserve.
            Fill(aya, 0, 100);
            Feed(aya);
            Wait(GameDay);
            Wait(1.1);
            Assert.That((one.Till, one.Stock), Is.EqualTo((100 - Helpers.PayOf(100), 0)));
            Feed(aya);
            Wait(GameDay);
            Wait(1.1);
            Assert.That(one.Stock, Is.Zero);
            Do(aya, ActionKind.SetHelpers, "", -1);
            Assert.That(one.HelperCount, Is.EqualTo(1));
            Do(aya, ActionKind.SetHelpers, "", -1);
            FirmRefuses(aya, ActionKind.SetHelpers, "", -1, "Aucun PNJ");
        }

        [Test]
        public void Helpers_ServeRealPlayers_WhenNobodyElseDoes()
        {
            Phone awa = Backer("Awa");
            Phone aya = Founder();
            ToFirm(aya, awa);
            Company one = FirmWith(aya).Company;
            Fill(aya, 0, 5000);
            FirmRefuses(awa, ActionKind.BuyFromCompany, one.Id + "|0", 1, "Personne ne sert");
            one.HelperCount = 1;
            Do(awa, ActionKind.BuyFromCompany, one.Id + "|0", 1);
            Assert.That(one.Till, Is.EqualTo(one.PriceOf(0)), LastNotice(awa));
        }

        [Test]
        public void Growth_Repaint_IsPaidByTheTill_AndSeenInTheStreet()
        {
            Phone aya = Founder();
            ToFirm(aya);
            Company one = FirmWith(aya).Company;
            byte paint = Premises.Encode(7, 2);
            if (one.Paint == paint) paint = Premises.Encode(6, 2);
            Fill(aya, one.RepaintCost);
            FirmRefuses(aya, ActionKind.RepaintCompany, "", 200, "n'existe pas");
            Do(aya, ActionKind.RepaintCompany, "", paint);
            Assert.That((one.Paint, one.Till), Is.EqualTo((paint, 0)), LastNotice(aya));
            Assert.That(FirmFacade(aya, one.Id).Paint, Is.EqualTo(paint));
            FirmRefuses(aya, ActionKind.RepaintCompany, "", paint, "Rien n'a changé");
        }

        [Test]
        public void Growth_GoThere_AndVisitAPlot_LandAtTheDoor()
        {
            Phone aya = Founder();
            ToStreet(aya);
            Wait(1.1);
            int plot = aya.Player.Instance.Shops.Single(shop => shop.Value.Firm != null).Key;
            long money = aya.World.Money + aya.World.Wave.Total;
            Do(aya, ActionKind.GoToCompany);
            Assert.That(aya.Player.Walk.End, Is.EqualTo(Plots.Of(StreetMap.Of("yopougon"))[plot].Door), LastNotice(aya));
            Assert.That(aya.World.Money + aya.World.Wave.Total, Is.EqualTo(money), "gratuit dans sa commune");
            Do(aya, ActionKind.VisitPlot, "cocody|3", 1);
            Assert.That((aya.Player.District.Commune.Id, aya.Player.Walk.End), Is.EqualTo(("cocody", Plots.Of(StreetMap.Of("cocody"))[3].Door)), LastNotice(aya));
            int fare = Fares.ToBusiness("yopougon", "cocody", aya.World.Clock.HourOfDay);
            Assert.That(fare, Is.GreaterThan(0));
            Assert.That(money - aya.World.Money - aya.World.Wave.Total, Is.EqualTo(fare).Within(fare / 2), "le prix du voyage rapide");
            Do(aya, ActionKind.VisitPlot, "cocody|999", 1);
            Assert.That(Told(aya), Does.Contain("terrain n'existe pas"));
            Do(aya, ActionKind.GoToCompany, "", 1);
            Assert.That(aya.Player.District.Commune.Id, Is.EqualTo("yopougon"), LastNotice(aya));
            Assert.That(aya.Player.Instance.Shops.Single(shop => shop.Value.Firm != null).Value.Firm.Id, Is.EqualTo(FirmSeen(aya).Id));
        }

        [Test]
        public void Growth_ACompanyFromBefore_KeepsEverything_AndGetsItsOwnLook()
        {
            Phone aya = Founder();
            Fill(aya, 12345, 6789);
            string file = System.IO.Directory.GetFiles(folder, "entreprises.json", System.IO.SearchOption.AllDirectories).Single(), json = System.IO.File.ReadAllText(file);
            foreach (string field in new[] { "Paint", "Level", "ServedHere", "SoldHere", "HelperCount", "Plot" }) json = System.Text.RegularExpressions.Regex.Replace(json, $",\"{field}\":-?\\d+", "");
            Assert.That(json, Does.Not.Contain("\"Paint\"").And.Not.Contain("\"Level\""));
            System.IO.File.WriteAllText(file, json);
            Restart(aya);
            Company one = FirmWith(aya).Company;
            Assert.That((one.Level, one.Plot, one.HelperCount, one.Till, one.Stock, one.Paint), Is.EqualTo((1, -1, 0, 12345, 6789, Premises.PaintOf(one.Id))));
        }

        [Test]
        public void Hotel_IsEnteredByItsDoor_AndLeftTheSameWay()
        {
            Phone aya = Founder("Aya", false, "hotel", Garba, 20000000);
            ToStreet(aya);
            Company one = FirmWith(aya).Company;
            foreach ((int level, string plan) in new[] { (1, "hotel-yopougon~" + one.Id), (5, "palace-yopougon~" + one.Id) })
            {
                one.Level = level;
                aya.Player.Walk = Walk.Standing(StreetMap.Of("yopougon").Spawn, new DateTimeOffset(now).ToUnixTimeMilliseconds());
                StandAtFirm(aya);
                MapPoint door = aya.Player.Walk.End;
                Do(aya, ActionKind.EnterHotel, one.Id);
                Assert.That(aya.Player.District.Commune.Id, Is.EqualTo(plan), LastNotice(aya));
                StandAt(aya, place => place.Use == PlaceUse.LeaveWork);
                Do(aya, ActionKind.LeaveWork);
                Assert.That((aya.Player.District.Commune.Id, aya.Player.Walk.End), Is.EqualTo(("yopougon", door)), LastNotice(aya));
            }
            Do(aya, ActionKind.EnterHotel, "inconnu");
            Assert.That(Told(aya), Does.Contain("devant la porte"));
        }

        [Test]
        public void Hotel_EveryInterior_IsReachable_AndTwoOwnersSeeTwoOfThem()
        {
            foreach (string place in new[] { Workplace.Hotel, Workplace.Palace })
            {
                var seen = new HashSet<string>();
                for (int i = 0; i < 150; i++)
                {
                    StreetMap plan = StreetMap.Of($"{place}-cocody~patron{i}");
                    StreetPlace exit = plan.Places.Single(spot => spot.Use == PlaceUse.LeaveWork);
                    Assert.That(plan.FindPath(plan.Spawn, exit.Entrance), Is.Not.Null, $"{place} {i}");
                    // Devant le lit de chaque chambre.
                    foreach (StreetProp bed in plan.Props.Where(prop => prop.Model.EndsWith("bed"))) Assert.That(plan.FindPath(plan.Spawn, new MapPoint(bed.X, bed.Y - 2f)), Is.Not.Null, $"{place} {i} {bed.Model} {bed.X}");
                    seen.Add(string.Join(";", plan.Props.Select(prop => $"{prop.Model} {prop.X}")) + plan.Zones[0].Ground);
                }
                Assert.That(seen.Count, Is.GreaterThan(130), place);
            }
            Workplace hotel = Workplace.Inside("palace-port_bouet~abc");
            Assert.That((hotel.Id, hotel.CommuneOf("palace-port_bouet~abc"), hotel.OwnerOf("palace-port_bouet~abc"), hotel.CommuneOf("palace-abobo"), hotel.OwnerOf("palace-abobo")), Is.EqualTo(("palace", "port_bouet", "abc", "abobo", "")));
        }

        // ---------------------------------------------------------------- Les bâtiments

        static string PictureOf(Premises premises) => string.Join(";", premises.Pieces.Select(piece => $"{piece.Kind}{piece.Color:x}{piece.A.X:0.00}{piece.A.Y:0.00}{piece.A.Z:0.00}{piece.B.X:0.00}{piece.B.Y:0.00}{piece.Radius:0.00}{piece.Name}"));

        [Test]
        public void Premises_TwoCompanies_NeverLookTheSame_AndOneAlwaysDoes()
        {
            CompanyKind hotel = CompanyKind.Find("hotel");
            var seen = new HashSet<string>();
            int same = 0;
            for (int i = 0; i < 200; i++)
            {
                string id = Guid.NewGuid().ToString("N");
                string look = PictureOf(new Premises(hotel, 4, Premises.PaintOf(id), (byte)(i % 64), id));
                Assert.That(PictureOf(new Premises(hotel, 4, Premises.PaintOf(id), (byte)(i % 64), id)), Is.EqualTo(look), "toujours pareil pour la même");
                if (!seen.Add(look)) same++;
            }
            // Tirés au hasard : sur deux cents hôtels, deux peuvent se ressembler.
            Assert.That(same, Is.LessThanOrEqualTo(1));
            // Même architecture, mêmes murs, même logo : les détails changent encore presque toujours.
            seen.Clear();
            for (int i = 0; i < 60; i++) seen.Add(PictureOf(new Premises(hotel, 4, Premises.Encode(0, 1), 0, "patron" + i)));
            Assert.That(seen.Count, Is.GreaterThan(50));
        }

        [Test]
        public void Premises_EveryStyleAndLevel_FitsItsPlot_WithASign()
        {
            foreach (CompanyKind kind in CompanyKind.All)
                for (int level = 1; level <= kind.Stages.Length; level++)
                    for (int style = 0; style < Premises.Styles.Length; style++)
                    {
                        var one = new Premises(kind, level, Premises.Encode(style, style), (byte)style, $"{kind.Id}{style}");
                        string what = $"{kind.Id} {level} {Premises.Styles[style]}";
                        CompanyStage stage = kind.At(level);
                        Assert.That((stage.Width, stage.Depth).Item1, Is.LessThanOrEqualTo(12.6f), what);
                        Assert.That(stage.Depth, Is.LessThanOrEqualTo(11f), what);
                        Assert.That(one.Pieces.Count, Is.InRange(level == 1 && kind.Id != CompanyKind.HotelId ? 2 : 15, 2500), what);
                        Assert.That(one.Sign.Width, Is.InRange(2f, stage.Width + 0.2f), what);
                        Assert.That(one.Sign.Bottom + one.Sign.Height, Is.LessThan(one.Top + 0.9f), what);
                        // Rien ne dépasse beaucoup de la parcelle : les voisins restent visibles.
                        foreach (Piece piece in one.Pieces) Assert.That(piece.Reach, Is.LessThanOrEqualTo(stage.Width / 2f + 1.1f), what + " " + piece.Name);
                        float floors = CompanyStages.GroundHeight - 0.3f + (stage.Floors - 1) * CompanyStages.FloorHeight;
                        if (level > 1) Assert.That(one.Top, Is.GreaterThanOrEqualTo(floors), what);
                    }
            Assert.That(new Premises(CompanyKind.Find("hotel"), 10, 0, 0, "haut").Top, Is.GreaterThan(155f));
        }

        [Test]
        public void Premises_ReadyMadeShops_AreDecoratedByTheirOwner()
        {
            foreach (BusinessKind kind in BusinessKind.All)
            {
                var seen = new HashSet<string>();
                for (int i = 0; i < 40; i++)
                {
                    Premises one = new Premises("joueur" + i, kind.Id, 1), grown = new Premises("joueur" + i, kind.Id, 3);
                    seen.Add($"{PictureOf(one)}{one.Tint:x}{one.Logo}");
                    Assert.That(grown.Pieces.Count, Is.GreaterThan(one.Pieces.Count), "plus grand, plus soigné");
                    Assert.That((grown.Logo, grown.Tint, grown.Sign, grown.SignX), Is.EqualTo((one.Logo, one.Tint, one.Sign, one.SignX)), "on reconnaît toujours le même patron");
                    foreach (Piece piece in grown.Pieces) Assert.That(Math.Abs(piece.A.X), Is.LessThanOrEqualTo(Premises.TradeWidth / 2f + 0.6f));
                }
                Assert.That(seen.Count, Is.EqualTo(40), kind.Id);
            }
        }

        [Test]
        public void Stages_GrowAtEveryLevel_AndPayBack()
        {
            foreach (CompanyKind kind in CompanyKind.All)
                for (int level = 2; level <= kind.Stages.Length; level++)
                {
                    CompanyStage before = kind.At(level - 1), now = kind.At(level);
                    string what = $"{kind.Id} {level}";
                    Assert.That(now.DayLimit, Is.GreaterThan(before.DayLimit), what);
                    Assert.That(now.Seats, Is.GreaterThan(before.Seats), what);
                    Assert.That(now.Works, Is.GreaterThan(0), what);
                    Assert.That(before.Goals, Has.Length.EqualTo(4), what);
                    // L'équipe demandée tient dans le niveau d'avant.
                    Assert.That(before.Goals.Single(goal => goal.Kind == GoalKind.Team).Target, Is.LessThanOrEqualTo(before.Seats), what);
                    // Travaux remboursés entre vingt et cent journées de recette pleine.
                    double days = now.Works / ((now.DayLimit - before.DayLimit) * 0.6);
                    Assert.That(days, Is.InRange(20, 110), what);
                    for (int item = 0; item < kind.Items.Length; item++) Assert.That(kind.PriceAt(item, level), Is.GreaterThanOrEqualTo(kind.PriceAt(item, level - 1)), what);
                }
        }
    }
}
