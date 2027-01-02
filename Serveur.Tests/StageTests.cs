using System.Linq;
using NUnit.Framework;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server.Tests
{
    public partial class ServerTests
    {
        static ShowState ShowOf(Phone phone) => ShowState.Read(phone.All(ServerMessage.Show).Last());

        static Work Give(Phone phone, Art art, WorkStage stage, string title = "Babi ne dort pas")
        {
            Assert.That(phone.World.Arts.Start(art, 0, 0, title, "", Groove.Of(0)), Is.Null);
            Work work = phone.World.Arts.Making(art);
            work.stage = stage;
            work.quality = 0.6f;
            if (stage == WorkStage.Out) work.outlet = Outlet.All.First(one => one.Art == art).Id;
            return work;
        }

        [Test]
        public void Concert_IsPlayedOnStage_MomentByMoment()
        {
            Phone aya = JoinStreet("Aya");
            Equip(aya);
            aya.World.Earn(100000);
            Work song = Give(aya, Art.Song, WorkStage.Out);
            Do(aya, ActionKind.StartShow, "maquis", song.id);
            Assert.That(aya.Player.Stage, Is.Not.Null, LastNotice(aya));
            Assert.That((ShowOf(aya).Step, ShowOf(aya).Title), Is.EqualTo((0, song.title)));
            MapPoint mark = aya.Player.Walk.End;
            Do(aya, ActionKind.StartShow, "maquis", song.id);
            for (int i = 0; i < ShowRun.Moments - 1; i++) Do(aya, ActionKind.PlayShow, "", 0);
            Assert.That(ShowOf(aya).Step, Is.EqualTo(ShowRun.Moments - 1));
            Assert.That(StreetMap.Distance(aya.Player.Walk.End, mark), Is.LessThan(0.1f), "il reste sur sa marque");
            Assert.That(song.plays, Is.Zero);
            Do(aya, ActionKind.PlayShow, "", 1);
            Assert.That(aya.Player.Stage, Is.Null);
            Assert.That(ShowOf(aya).IsOver);
            Assert.That(song.plays, Is.EqualTo(1));
            Do(aya, ActionKind.StartShow, "maquis", song.id);
            Assert.That(aya.Player.Stage, Is.Null, "sa voix se repose");
        }

        [Test]
        public void Concert_LeftAlone_GoesOn_AndLeavingEndsIt()
        {
            Phone aya = JoinStreet("Aya");
            Equip(aya);
            aya.World.Earn(100000);
            Work song = Give(aya, Art.Song, WorkStage.Out);
            Do(aya, ActionKind.StartShow, "maquis", song.id);
            Wait(ShowRun.Seconds + 1);
            Assert.That((ShowOf(aya).Step, ShowOf(aya).Last), Is.EqualTo((1, 0)), "sans réponse, le moment est perdu");
            Do(aya, ActionKind.GoHome);
            Assert.That(aya.Player.Stage, Is.Null);
            Assert.That(song.plays, Is.EqualTo(1));
        }

        [Test]
        public void Film_AFriendPlaysInIt_AStrangerDoesNot()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi"), binta = JoinStreet("Binta");
            foreach (Phone one in new[] { aya, koffi, binta }) Equip(one);
            aya.World.Earn(900000);
            Work film = Give(aya, Art.Film, WorkStage.Ready, "Le dernier gbaka");
            aya.Player.Account.Friends.Add(koffi.Id);
            koffi.Player.Account.Friends.Add(aya.Id);
            Do(aya, ActionKind.StartShow, "tournage", film.id);
            Assert.That(aya.Player.Stage, Is.Not.Null, LastNotice(aya));
            Assert.That(StarsOf(koffi).Live.Single(one => one.StarId == aya.Id).CanJoin);
            Assert.That(StarsOf(binta).Live.Any(one => one.CanJoin), Is.False);
            Do(binta, ActionKind.JoinShoot, aya.Id);
            Assert.That(binta.Player.Stage, Is.Null);
            Do(koffi, ActionKind.JoinShoot, aya.Id);
            Assert.That(koffi.Player.Stage, Is.Not.Null, LastNotice(koffi));
            Do(binta, ActionKind.WatchStar, aya.Id);
            Assert.That(binta.Player.Instance, Is.SameAs(aya.Player.Instance));
            for (int i = 0; i < ShowRun.Moments; i++) Do(aya, ActionKind.PlayShow, "", 0);
            Assert.That(film.isShot);
            Assert.That(film.partners.Single().id, Is.EqualTo(koffi.Id));
        }

        [Test]
        public void Beat_IsBoughtByAnotherPlayer_Once()
        {
            Phone aya = JoinStreet("Aya"), koffi = JoinStreet("Koffi");
            Equip(aya);
            Equip(koffi);
            koffi.World.Earn(200000);
            Work beat = Give(aya, Art.Beat, WorkStage.Ready, "Pont numéro trois");
            Assert.That(aya.World.Arts.Send(beat.id, Outlet.PlayersMarket, false), Is.Null);
            beat.price = 20000;
            Do(aya, ActionKind.AskStars);
            Wait(1);
            BeatOffer offer = StarsOf(koffi).Beats.Single();
            Assert.That((offer.Title, offer.MakerId), Is.EqualTo((beat.title, aya.Id)));
            int before = koffi.World.Funds;
            Do(koffi, ActionKind.BuyBeat, offer.MakerId, offer.Id);
            Assert.That(koffi.World.Arts.Beats.Single().title, Is.EqualTo(beat.title), LastNotice(koffi));
            Assert.That(before - koffi.World.Funds, Is.EqualTo(offer.Price));
            Do(koffi, ActionKind.BuyBeat, offer.MakerId, offer.Id);
            Assert.That(koffi.World.Arts.Beats, Has.Count.EqualTo(1));
        }

        [Test]
        public void Meal_AndQueue_ReachThePhone()
        {
            Phone aya = AtHomeIn("yopougon", HousingType.TwoRooms);
            World world = aya.World;
            world.AddProvisions(3);
            FurnitureDefinition definition = FurnitureCatalog.Get("table");
            if (!world.Furniture.Any(one => Meals.RankOf(one.Definition) >= 0))
                Assert.That(Enumerable.Range(0, 100).Any(i => world.TryBuy(definition, new Cell(i % 10, i / 10), 0)));
            Do(aya, ActionKind.StartCooking, "omelette");
            Wait(4);
            Do(aya, ActionKind.FinishCooking, "", 90);
            (System.Collections.Generic.List<SimPose> Poses, System.Collections.Generic.List<Plate> Plates) Seen()
            {
                PacketReader packet = aya.All(ServerMessage.Sims).Last();
                packet.Byte();
                return (packet.Poses(), packet.Plates());
            }
            Wait(0.5);
            Plate plate = Seen().Plates.Single();
            Assert.That((plate.recipe, plate.isHeld, plate.isDirty), Is.EqualTo(("omelette", true, false)));
            Do(aya, ActionKind.EatPlate);
            for (int i = 0; i < 400 && world.Meals.DirtyOn() == 0; i++) Wait(0.5);
            Assert.That(Seen().Plates.Single().isDirty);

            Do(aya, ActionKind.CancelOrders);
            Do(aya, ActionKind.UseFurniture, "0", Protocol.Encode(First(world, "shower").Origin));
            Do(aya, ActionKind.UseFurniture, "0", Protocol.Encode(First(world, "toilet").Origin));
            Do(aya, ActionKind.UseFurniture, "0", Protocol.Encode(world.Furniture.First(one => one.Definition.Need == NeedType.Energy).Origin));
            Wait(0.5);
            SimPose me = Seen().Poses[0];
            Assert.That(me.Queue.Last().Title, Is.EqualTo("Dormir"));
            int count = me.Queue.Count;
            Do(aya, ActionKind.CancelOrder, "", me.Queue.Last().Ticket);
            Wait(0.5);
            Assert.That(Seen().Poses[0].Queue, Has.Count.EqualTo(count - 1));
            Assert.That(Seen().Poses[0].Queue.Any(one => one.Title == "Dormir"), Is.False);
        }
    }
}
