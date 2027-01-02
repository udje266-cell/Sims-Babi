using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public partial class ServerTests
    {
        static int Novel => Protocol.EncodeWork(Art.Book, 0, 0);

        StarsView StarsOf(Phone phone)
        {
            Do(phone, ActionKind.AskStars);
            return StarsView.Read(phone.All(ServerMessage.Stars).Last());
        }

        [Test]
        public void Work_TitleIsChosenFreely_ButStaysPolite()
        {
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.StartWork, "connard\n0\nUne histoire.", Novel);
            Do(aya, ActionKind.StartWork, "Le connard\n0\nUne histoire.", Novel);
            Do(aya, ActionKind.StartWork, "A\n0\n", Novel);
            Do(aya, ActionKind.StartWork, "Le taxi\n0\nQuel connard", Novel);
            Assert.That(aya.World.Arts.Works, Is.Empty);
            Do(aya, ActionKind.StartWork, "Le taxi d'Adjamé, tome 1\n0\nUn chauffeur cherche son frère.", Novel);
            Work work = aya.World.Arts.Works.Single();
            Assert.That((work.title, work.about), Is.EqualTo(("Le taxi d'Adjamé, tome 1", "Un chauffeur cherche son frère.")));
            Assert.That(aya.All(ServerMessage.Arts).Last().Arts().arts.works.Single().title, Is.EqualTo(work.title));
            Do(aya, ActionKind.DropWork, "", work.id);
            Assert.That(aya.World.Arts.Works, Is.Empty);
        }

        [Test]
        public void Work_WithoutFreeWriting_TakesATitleOfTheList()
        {
            server.IsStrict = true;
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.StartWork, "Mon numéro\n0\nAppelle-moi", Novel);
            Assert.That(aya.World.Arts.Works, Is.Empty);
            string title = ArtKind.Of(Art.Book).Titles[2];
            Do(aya, ActionKind.StartWork, title + "\n0\nAppelle-moi", Novel);
            Assert.That((aya.World.Arts.Works.Single().title, aya.World.Arts.Works.Single().about), Is.EqualTo((title, "")));
        }

        [Test]
        public void Book_IsPostedOnlyAtHisOwnMailbox()
        {
            Phone aya = JoinStreet("Aya");
            Do(aya, ActionKind.StartWork, "Le taxi\n0\n", Novel);
            Work work = aya.World.Arts.Works.Single();
            work.stage = WorkStage.Printed;
            MapPoint door = aya.Player.Plot >= 0 ? Plots.Of(StreetMap.Of("yopougon"))[aya.Player.Plot].Door : Doors.HomeOf(aya.World, aya.Id);
            StandAt(aya, new MapPoint(door.X + 20f, door.Y));
            Do(aya, ActionKind.PostWork, "cahiers", work.id);
            Assert.That(work.stage, Is.EqualTo(WorkStage.Printed), "trop loin");
            StandAt(aya, door);
            Do(aya, ActionKind.PostWork, "cahiers", work.id);
            Assert.That(work.stage, Is.EqualTo(WorkStage.Sent), LastNotice(aya));
        }

        [Test]
        public void UriStar_MixesPlayersAndGameStars_AndForgetsTheBlocked()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Equip(aya);
            Equip(koffi);
            Assert.That(StarsOf(koffi).Ranking, Has.Count.EqualTo(StarCast.Count));
            Do(aya, ActionKind.StartWork, "Le taxi\n0\nUn chauffeur.", Novel);
            Work work = aya.World.Arts.Works.Single();
            work.stage = WorkStage.Ready;
            work.quality = 0.9f;
            Do(aya, ActionKind.GoHome);
            Assert.That(aya.World.Arts.Send(work.id, "route", false), Is.Not.Null, "un livre ne se vend pas au bord de la route");
            aya.World.Arts.Fame.Change(95f, 20f, "Un phénomène");
            Wait(1);
            StarsView seen = StarsOf(koffi);
            Assert.That(seen.Ranking.Exists(row => row.Id == aya.Id && row.IsPlayer && row.Stars == 5));
            Assert.That(StarsOf(aya).MyRank, Is.GreaterThan(0));
            Do(koffi, ActionKind.SeeStar, aya.Id);
            Assert.That(StarCard.Read(koffi.All(ServerMessage.StarCard).Last()).Star.Name, Is.EqualTo("Aya"));
            Do(koffi, ActionKind.SeeStar, StarCast.IdOf(1));
            Assert.That(StarCard.Read(koffi.All(ServerMessage.StarCard).Last()).Works, Is.Not.Empty);
            Do(koffi, ActionKind.Block, aya.Id);
            Assert.That(StarsOf(koffi).Ranking.Exists(row => row.Id == aya.Id), Is.False);
            Assert.That(StarsOf(aya).Ranking.Exists(row => row.Id == koffi.Id), Is.False);
        }
    }
}
