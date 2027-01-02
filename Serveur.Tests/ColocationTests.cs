using System;
using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Vivre à plusieurs, côté serveur : les gens du jeu, puis deux joueurs amis.</summary>
    public partial class ServerTests
    {
        const double FlatMonth = GameClock.DaysPerMonth * GameDay;

        static void GiveWave(Phone phone, int wave = 200000)
        {
            phone.World.EarnSale(900000, "Test");
            phone.World.Phone.BuyHandset(Handset.All[0]);
            phone.World.Phone.BuySim(Operator.All[0]);
            Assert.That(phone.World.Wave.Deposit(wave));
        }

        /// <summary>Aya a un trois pièces et un lit libre ; Koffi a son studio. Ils sont amis et ont La Vague.</summary>
        (Phone Host, Phone Tenant) Friends()
        {
            Phone aya = Join("Aya"), koffi = JoinStreet("Koffi");
            GiveWave(aya);
            GiveWave(koffi);
            aya.World.EarnSale(3000000, "Test");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.ThreeRooms);
            Assert.That(aya.World.Household.FreeBeds, Is.EqualTo(1));
            Befriend(aya, koffi);
            return (aya, koffi);
        }

        (Phone Host, Phone Tenant) Flatmates()
        {
            (Phone aya, Phone koffi) = Friends();
            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            Accept(koffi, aya);
            Assert.That(aya.Player.Account.Flat?.TenantId, Is.EqualTo(koffi.Id));
            Assert.That(koffi.Player.Account.FlatId, Is.EqualTo(aya.Id));
            return (aya, koffi);
        }

        static void AssertApart(Phone host, Phone tenant)
        {
            Assert.That(host.Player.Account.Flat, Is.Null);
            Assert.That(host.World.Household.HasFlatmate, Is.False);
            Assert.That(tenant.Player.Account.FlatId, Is.Empty);
        }

        /// <summary>Le dernier état reçu : qui invite et sa part, puis avec qui l'on habite.</summary>
        static (string Asker, int Offer, string Mate) FlatSeenBy(Phone phone)
        {
            PacketReader packet = phone.All(ServerMessage.Flat).Last();
            return (packet.Text(), packet.Int(), packet.Text());
        }

        /// <summary>Le temps passe jusqu'au loyer partagé, les deux joueurs présents et nourris.</summary>
        void PassMonth(params Phone[] phones)
        {
            for (double left = FlatMonth; left > 0; left -= 60)
            {
                foreach (Phone phone in phones)
                    for (int i = 0; i < Needs.Count; i++) phone.World.Player.Needs[(NeedType)i] = 90f;
                Wait(60);
            }
        }

        /// <summary>Accepte ce qui est affiché.</summary>
        void Accept(Phone phone, Phone host)
        {
            Account me = phone.Player.Account;
            Do(phone, ActionKind.AnswerFlatmate, host.Player.Account.Name, me.FlatInviteShare + 1);
        }

        [Test]
        public void Flat_ShowsTheShare_ThenNeedsBothToAgree()
        {
            (Phone aya, Phone koffi) = Friends();
            int share = aya.World.Household.FlatmateShare, money = koffi.World.Money, wave = koffi.World.Wave.Balance;
            Assert.That(share, Is.GreaterThan(0));
            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            Assert.That(aya.Player.Account.Flat, Is.Null, "rien sans son accord");
            Assert.That(FlatSeenBy(koffi), Is.EqualTo(("Aya", share, "")));

            Accept(koffi, aya);
            Accept(koffi, aya);
            Assert.That(FlatSeenBy(koffi), Is.EqualTo(("", 0, aya.Id)));
            Assert.That(FlatSeenBy(aya), Is.EqualTo(("", 0, koffi.Id)));
            Assert.That(aya.World.Household.FlatmateId, Is.EqualTo(koffi.Id));
            Assert.That(aya.World.Household.FreeBeds, Is.Zero, "son lit est pris");
            Assert.That(koffi.World.Money, Is.EqualTo(money));
            Assert.That(koffi.World.Wave.Balance, Is.EqualTo(wave), "rien à payer en arrivant");
            Assert.That(koffi.World.HasHome, "il garde son propre logement");

            Phone awa = JoinStreet("Awa");
            Befriend(aya, awa);
            Do(aya, ActionKind.InviteFlatmate, awa.Id);
            Assert.That(awa.Player.Account.FlatInvite, Is.Empty, "un seul colocataire");
        }

        [Test]
        public void Flat_IsRefused_WithoutFriendshipBedOrAgreement()
        {
            (Phone aya, Phone koffi) = Friends();
            Phone awa = JoinStreet("Awa");
            Do(aya, ActionKind.InviteFlatmate, awa.Id);
            Do(aya, ActionKind.InviteFlatmate, "inconnu");
            Do(aya, ActionKind.InviteFlatmate, aya.Id);
            Assert.That(awa.Player.Account.FlatInvite, Is.Empty, "seulement entre amis");
            Accept(koffi, aya);
            Assert.That(koffi.Player.Account.FlatId, Is.Empty, "personne ne l'a invité");

            Do(koffi, ActionKind.InviteFlatmate, aya.Id);
            Assert.That(aya.Player.Account.FlatInvite, Is.Empty, "un studio n'a qu'un lit");

            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            Do(koffi, ActionKind.AnswerFlatmate, "", 0);
            AssertApart(aya, koffi);
            Assert.That(koffi.Player.Account.FlatInvite, Is.Empty);
        }

        [Test]
        public void Flat_NeverBindsToAnOfferNobodyRead()
        {
            (Phone aya, Phone koffi) = Friends();
            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            Account me = koffi.Player.Account;
            Do(koffi, ActionKind.AnswerFlatmate, "Yao", me.FlatInviteShare + 1);
            Do(koffi, ActionKind.AnswerFlatmate, aya.Player.Account.Name, me.FlatInviteShare + 501);
            AssertApart(aya, koffi);
            Assert.That(me.FlatInvite, Is.EqualTo(aya.Id), "la proposition attend toujours");
            Accept(koffi, aya);
            Assert.That(me.FlatId, Is.EqualTo(aya.Id));
        }

        [Test]
        public void Flat_IsCheckedAgain_WhenAccepted()
        {
            (Phone aya, Phone koffi) = Friends();
            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            Accept(koffi, aya);
            AssertApart(aya, koffi);

            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.ThreeRooms);
            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            Do(aya, ActionKind.RemoveFriend, koffi.Id);
            Assert.That(koffi.Player.Account.FlatInvite, Is.Empty, "l'invitation tombe avec l'amitié");
            Accept(koffi, aya);
            AssertApart(aya, koffi);

            Befriend(aya, koffi);
            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            server.Disconnect(aya.Player, aya);
            Accept(koffi, aya);
            Assert.That(koffi.Player.Account.FlatId, Is.Empty, "il faut être là pour donner la clé");
        }

        [Test]
        public void Flatmate_HasTheKey_ButNotTheFurniture()
        {
            (Phone aya, Phone koffi) = Flatmates();
            Do(aya, ActionKind.SetAccess, "", 0);
            Phone awa = JoinStreet("Awa");
            Befriend(aya, awa);
            Do(awa, ActionKind.Visit, aya.Id);
            Assert.That(awa.Player.Host, Is.Null, "la porte est fermée aux autres");
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.SameAs(aya.Player));
            Wait(1);
            SimAgent body = aya.World.FindVisitor(koffi.Id);
            Furniture bed = aya.World.Furniture.First(item => item.Definition.Pose == UsePose.Lie && item.Definition.Need == NeedType.Energy);
            Assert.That(aya.World.WhyCannotUse(bed, body), Is.Null, "son lit est à lui");

            int count = aya.World.Furniture.Count;
            Do(koffi, ActionKind.SellFurniture, "", Protocol.Encode(bed.Origin));
            Do(koffi, ActionKind.BuyFurniture, "radio", Protocol.Encode(new Cell(5, 6), 0));
            Assert.That(aya.World.Furniture, Has.Count.EqualTo(count));
        }

        [Test]
        public void RemovedOrBlockedFlatmate_IsInTheStreet_WithTheirThings()
        {
            foreach (ActionKind kind in new[] { ActionKind.RemoveFriend, ActionKind.Block })
            {
                (Phone aya, Phone koffi) = Flatmates();
                Do(koffi, ActionKind.Visit, aya.Id);
                Wait(1);
                int funds = koffi.World.Funds, furniture = koffi.World.Furniture.Count;
                Do(aya, kind, koffi.Id);
                AssertApart(aya, koffi);
                Assert.That(koffi.Player.Host, Is.Null);
                Assert.That(koffi.Player.Instance, Is.Not.Null, "devant la porte");
                Assert.That(koffi.World.Funds, Is.EqualTo(funds));
                Assert.That(koffi.World.Furniture, Has.Count.EqualTo(furniture));
                Do(koffi, ActionKind.Visit, aya.Id);
                Assert.That(koffi.Player.Host, Is.Null);
                TearDown();
                SetUp();
            }
        }

        [Test]
        public void Flat_EndsWhenOneOfThemWantsTo_EvenAlone()
        {
            (Phone aya, Phone koffi) = Flatmates();
            Do(koffi, ActionKind.Visit, aya.Id);
            Do(aya, ActionKind.EndFlat);
            Do(aya, ActionKind.EndFlat);
            AssertApart(aya, koffi);
            Assert.That(koffi.Player.Host, Is.Null);

            Do(aya, ActionKind.InviteFlatmate, koffi.Id);
            Accept(koffi, aya);
            Account host = aya.Player.Account;
            server.Disconnect(aya.Player, aya);
            Wait(600);
            Assert.That(host.World, Is.Null, "hors ligne");
            Do(koffi, ActionKind.EndFlat);
            Assert.That(host.Flat, Is.Null);
            Assert.That(host.Life.household.flatmateId, Is.Empty);
            Phone back = Join("Aya", aya.Token);
            Assert.That(back.World.Household.HasFlatmate, Is.False);
        }

        [Test]
        public void SharedRent_IsPaidOnce_WithWave()
        {
            (Phone aya, Phone koffi) = Flatmates();
            int share = aya.Player.Account.Flat.Share;
            PassMonth(aya, koffi);
            WaveEntry[] Entries(Phone phone, string label) => phone.World.Save().wave.history.Where(entry => entry.label.StartsWith(label)).ToArray();
            Assert.That(Entries(koffi, "Loyer partagé").Sum(entry => entry.amount), Is.EqualTo(-share));
            Assert.That(Entries(aya, "Loyer partagé").Sum(entry => entry.amount), Is.EqualTo(share));
            Wait(60);
            Assert.That(Entries(koffi, "Loyer partagé"), Has.Length.EqualTo(1));
        }

        [Test]
        public void UnpaidSharedRent_EndsTheFlat_AfterTwoMonths()
        {
            (Phone aya, Phone koffi) = Flatmates();
            Flat flat = aya.Player.Account.Flat;
            int before = koffi.World.Wave.Balance;
            Assert.That(koffi.World.Wave.TryPay(before, "Test"));
            for (int month = 1; month <= 2; month++)
            {
                Assert.That(aya.Player.Account.Flat, Is.Not.Null);
                flat.NextAt = SharedTime.At(now);
                Wait(1);
                Assert.That(koffi.World.Wave.Balance, Is.Zero, "jamais de dette");
                if (month == 1) Assert.That(flat.Missed, Is.EqualTo(1));
            }
            AssertApart(aya, koffi);
        }

        [Test]
        public void SharedRent_WaitsForTheTenant_AndCostsOneMonthAtMost()
        {
            (Phone aya, Phone koffi) = Flatmates();
            int share = aya.Player.Account.Flat.Share;
            // De quoi payer aussi son propre loyer pendant dix mois de jeu.
            koffi.World.Wave.ReceivePot(5000000, "Test");
            Account tenant = koffi.Player.Account;
            server.Disconnect(koffi.Player, koffi);
            Wait(600);
            now = now.AddDays(9);
            Wait(1);
            Assert.That(aya.Player.Account.Flat.Missed, Is.Zero, "absent, il ne doit rien");
            Phone back = Join("Koffi", koffi.Token);
            Wait(1);
            Wait(60);
            Assert.That(tenant.World.Save().wave.history.Where(entry => entry.label.StartsWith("Loyer partagé")).Sum(entry => entry.amount), Is.EqualTo(-share));
            Assert.That(FlatSeenBy(back).Mate, Is.EqualTo(aya.Id));
        }

        [Test]
        public void Flat_SurvivesARestart()
        {
            (Phone aya, Phone koffi) = Flatmates();
            int share = aya.Player.Account.Flat.Share;
            server.Disconnect(aya.Player, aya);
            server.Disconnect(koffi.Player, koffi);
            server.SaveAll();
            GameServer next = NewServer();
            Phone host = Join("Aya", aya.Token, next), tenant = Join("Koffi", koffi.Token, next);
            Assert.That(host.Player.Account.Flat.Share, Is.EqualTo(share));
            Assert.That(host.World.Household.FlatmateId, Is.EqualTo(tenant.Id));
            Assert.That(tenant.Player.Account.FlatId, Is.EqualTo(host.Id));
            Assert.That(FlatSeenBy(tenant).Mate, Is.EqualTo(host.Id));
        }

        [Test]
        public void Housemate_IsInvited_WashesUp_AndLeaves()
        {
            Phone aya = Join("Aya");
            aya.World.EarnSale(900000, "Test");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Studio);
            foreach (Neighbour parent in Neighbour.Family) Do(aya, ActionKind.InviteHousemate, parent.Id);
            Do(aya, ActionKind.InviteHousemate, "inconnu");
            Assert.That(aya.World.Household.All, Is.Empty, "pas de lit libre");

            aya.World.EarnSale(900000, "Test");
            aya.World.EarnSale(900000, "Test");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.ThreeRooms);
            Do(aya, ActionKind.InviteHousemate, "aya");
            Assert.That(aya.World.Household.All, Is.Empty, "une voisine inconnue");
            // Chacun peut dire non : on demande à la famille l'un après l'autre.
            foreach (Neighbour parent in Neighbour.Family) Do(aya, ActionKind.InviteHousemate, parent.Id);
            Assert.That(aya.World.Household.All, Has.Count.EqualTo(1), "un seul lit libre");
            Neighbour mate = aya.World.Household.All[0].Person;
            Wait(1);
            Assert.That(Mirror(aya).FindBody(mate), Is.Not.Null, "le téléphone le voit");
            Assert.That(Mirror(aya).Household.Has(mate));

            Do(aya, ActionKind.SendHousemateAway, mate.Id);
            Do(aya, ActionKind.SendHousemateAway, mate.Id);
            Assert.That(aya.World.Household.Find(mate).IsLeaving);
            Do(aya, ActionKind.KeepHousemate, mate.Id);
            Assert.That(aya.World.Household.Find(mate).IsLeaving, Is.False);

            // Dans la rue, on ne lave rien.
            Do(aya, ActionKind.GoOut);
            Do(aya, ActionKind.WashDishes);
            Do(aya, ActionKind.AskChore, mate.Id);
            Assert.That(aya.World.Household.Find(mate).ChoreDay, Is.Not.EqualTo(aya.World.Clock.Day));
        }
    }
}
