using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    /// <summary>Les enfants, côté serveur : l'âge du joueur, les actions forgées, le prénom et la reprise.</summary>
    public partial class ServerTests
    {
        static readonly ActionKind[] FamilyActions =
        {
            ActionKind.PlanBaby, ActionKind.AdoptChild, ActionKind.OfferCousin, ActionKind.TakeCousinHome, ActionKind.NameChild, ActionKind.CareForChild, ActionKind.ChooseSchool
        };

        /// <summary>Un trois pièces, ses deux lits, et le petit cousin que la famille a confié.</summary>
        Child WelcomeCousin(Phone phone)
        {
            phone.World.EarnSale(3000000, "Test");
            if (phone.World.Household.FreeBeds < 1) Do(phone, ActionKind.MoveHome, "yopougon", (int)HousingType.ThreeRooms);
            Assert.That(phone.World.Family.WhyCannotHostCousin(), Is.Null);
            Do(phone, ActionKind.OfferCousin);
            for (int i = 0; i < 2000 && phone.World.Family.All.Count == 0; i++)
            {
                Feed(phone);
                if (phone.World.PendingEvent != null)
                {
                    int choice = phone.World.PendingEvent.Id == "enfant_cousin" ? 1 : Array.FindIndex(phone.World.PendingEvent.Choices, each => each.Cost == 0);
                    Do(phone, ActionKind.AnswerEvent, phone.World.PendingEvent.Id, choice);
                }
                Wait(20);
            }
            Child child = phone.World.Family.All.Single();
            for (int i = 0; i < 2000 && (phone.World.FindBody(child) == null || !phone.World.FindBody(child).IsHome || phone.World.FindBody(child).IsAsleep); i++)
            {
                Feed(phone);
                Wait(20);
            }
            return child;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Family_Minor_HasNoBabyNorAdoption_EvenForged(bool hasAnswered)
        {
            Phone aya = Join("Aya");
            if (hasAnswered) Do(aya, ActionKind.TellBirth, "", BornYearsAgo(15));
            LiveWithFatou(aya);
            GiveWave(aya);
            aya.Packets.Clear();
            int funds = aya.World.Funds;
            foreach (string text in new[] { "", Fatou.Id, "enfant0", aya.Id })
                for (int value = -1; value < 5; value++)
                {
                    Do(aya, ActionKind.PlanBaby, text, value);
                    Do(aya, ActionKind.AdoptChild, text, value);
                }
            Assert.That(aya.World.Family.IsExpecting, Is.False);
            Assert.That(aya.World.Family.All, Is.Empty);
            Assert.That(aya.World.Funds, Is.EqualTo(funds));
            Assert.That(aya.All(ServerMessage.Notice), Is.Empty, "pas même un refus");
            AssertNoLove(aya);
        }

        [Test]
        public void Family_ChildIsNeverInLove_EvenForged()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", Adult);
            LiveWithFatou(aya);
            GiveWave(aya);
            aya.World.EarnSale(9000000, "Test");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.Villa);
            Child child = WelcomeCousin(aya);
            aya.Packets.Clear();
            foreach (string id in new[] { child.Id, child.Name, "200", "enfant1", "enfant" })
                foreach (ActionKind kind in LoveActions.Append(ActionKind.InviteHousemate).Append(ActionKind.InviteNeighbour).Append(ActionKind.MeetNeighbour).Append(ActionKind.CallNeighbour))
                    for (int value = -1; value <= LoveAct.All.Count; value++) Do(aya, kind, id, value);
            Wait(60);
            Assert.That(aya.All(ServerMessage.Tender), Is.Empty);
            Assert.That(aya.World.Love.Partner, Is.SameAs(Fatou));
            Assert.That(aya.World.Household.All.Select(mate => mate.Person), Is.All.Matches<Neighbour>(person => person.IsAdult));
            Assert.That(child.Person.IsAdult, Is.False);
        }

        [Test]
        public void Family_ForgedValues_ChangeNothing()
        {
            Phone aya = Join("Aya");
            Child child = WelcomeCousin(aya);
            string name = child.Name;
            foreach (ActionKind kind in FamilyActions.Where(kind => kind != ActionKind.OfferCousin))
                foreach (string text in new[] { "", " ", "enfant", "enfant9", "enfant-1", "personne", aya.Id, Fatou.Id, "enfant0 Pirate" })
                    foreach (int value in new[] { -1, 99, int.MaxValue, int.MinValue }) Do(aya, kind, text, value);
            foreach (int value in new[] { -1, 99, int.MaxValue, int.MinValue })
            {
                Do(aya, ActionKind.CareForChild, child.Id, value);
                Do(aya, ActionKind.ChooseSchool, child.Id, value);
            }
            Assert.That(aya.World.Family.All.Single(), Is.SameAs(child));
            Assert.That(child.Name, Is.EqualTo(name), "un cousin garde son prénom");
            Assert.That(child.IsPrivateSchool, Is.False);
            Assert.That(aya.World.Family.IsExpecting, Is.False);
        }

        [Test]
        public void Family_Care_OnlyAtHome_AndOnlyOnesOwn()
        {
            Phone aya = Join("Aya"), koffi = JoinStreet("Koffi");
            Child child = WelcomeCousin(aya);
            Befriend(aya, koffi);
            Do(koffi, ActionKind.Visit, aya.Id);
            Assert.That(koffi.Player.Host, Is.SameAs(aya.Player));
            child.Needs[NeedType.Social] = 40f;
            int act = CareAct.IndexOf(CareAct.Find("caliner"));
            Do(koffi, ActionKind.CareForChild, child.Id, act);
            Wait(30);
            Assert.That(child.Needs[NeedType.Social], Is.LessThan(75f));
            Assert.That(koffi.All(ServerMessage.Sims), Is.Not.Empty, "l'ami voit l'enfant dans la maison");
            Do(aya, ActionKind.CareForChild, child.Id, act);
            for (int i = 0; i < 30; i++) Wait(5);
            Assert.That(child.Closeness, Is.GreaterThan(50f));
            float before = child.Closeness;
            Do(aya, ActionKind.GoOut);
            child.Needs[NeedType.Social] = 40f;
            Do(aya, ActionKind.CareForChild, child.Id, act);
            Wait(30);
            Assert.That(child.Closeness, Is.EqualTo(before));
        }

        [Test]
        public void Family_Name_GoesThroughTheFilter_Once()
        {
            Phone aya = Join("Aya");
            Do(aya, ActionKind.TellBirth, "", Adult);
            aya.World.EarnSale(3000000, "Test");
            Do(aya, ActionKind.MoveHome, "yopougon", (int)HousingType.ThreeRooms);
            Do(aya, ActionKind.AdoptChild, "", (int)ChildStage.Child);
            Do(aya, ActionKind.AdoptChild, "", (int)ChildStage.Child);
            Assert.That(aya.World.Family.IsExpecting);
            for (int i = 0; i < 400 && aya.World.Family.All.Count == 0; i++)
            {
                Feed(aya);
                Wait(60);
            }
            Child child = aya.World.Family.All.Single();
            string given = child.Name;
            foreach (string bad in new[] { "connard", "www.site.com", "0102030405", "", "   ", "<b>", "42" })
            {
                Do(aya, ActionKind.NameChild, $"{child.Id} {bad}");
                Assert.That(child.Name, Is.EqualTo(given), bad);
                Assert.That(child.IsNamed, Is.False);
            }
            Do(aya, ActionKind.NameChild, $"{child.Id} Marie-Laure");
            Assert.That(child.Name, Is.EqualTo("Marie-Laure"));
            Do(aya, ActionKind.NameChild, $"{child.Id} Autre");
            Assert.That(child.Name, Is.EqualTo("Marie-Laure"));
        }

        [Test]
        public void Family_SurvivesARestart_AndOldFilesOpen()
        {
            Phone aya = Join("Aya");
            Child child = WelcomeCousin(aya);
            Do(aya, ActionKind.ChooseSchool, child.Id, 1);
            server.Disconnect(aya.Player, aya);
            GameServer later = NewServer();
            Phone back = Join("Aya", aya.Token, later);
            Child again = back.World.Family.All.Single();
            Assert.That(again.Name, Is.EqualTo(child.Name));
            Assert.That(again.IsPrivateSchool);
            later.Disconnect(back.Player, back);

            string file = Directory.GetFiles(folder, aya.Id + ".json", SearchOption.AllDirectories).Single();
            string text = File.ReadAllText(file);
            int from = text.IndexOf("\"family\":{", StringComparison.Ordinal), depth = 0, to = from + 9;
            Assert.That(from, Is.GreaterThan(0));
            do
            {
                if (text[to] == '{') depth++;
                if (text[to] == '}') depth--;
                to++;
            }
            while (depth > 0);
            if (text[to] == ',') to++;
            File.WriteAllText(file, text.Remove(from, to - from));
            Phone old = Join("Aya", aya.Token, NewServer());
            Assert.That(old.World.Family.All, Is.Empty);
        }
    }
}
