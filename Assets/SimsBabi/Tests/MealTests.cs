using System;
using System.Linq;
using NUnit.Framework;

namespace SimsBabi.Core.Tests
{
    /// <summary>La file d'attente des actions, et le repas du fourneau à la vaisselle.</summary>
    public class MealTests
    {
        static World Home(bool hasTable = true)
        {
            var world = new World(Abidjan.City, "Aya", 1, start: new StartPoint { Money = 2000000, Education = Education.Bac });
            Assert.IsTrue(world.MoveTo(Abidjan.City.Find("abobo"), HousingType.TwoRooms));
            foreach (Furniture item in world.Furniture.Where(one => Meals.RankOf(one.Definition) >= 0).ToList()) Assert.IsTrue(world.Sell(item), item.Definition.Name);
            if (hasTable) Buy(world, "table");
            world.AddProvisions(6);
            return world;
        }

        static Furniture Buy(World world, string id)
        {
            FurnitureDefinition definition = FurnitureCatalog.All.First(one => one.Id == id);
            for (int y = 9; y >= 1; y--)
                for (int x = 1; x < 9; x++)
                    if (world.TryBuy(definition, new Cell(x, y), 0)) return world.Furniture.Last(one => one.Definition == definition);
            Assert.Fail($"aucune place pour {id}");
            return null;
        }

        static void Until(World world, Func<bool> isDone, string what, int minutes = 400)
        {
            for (int i = 0; i < minutes * 4 && !isDone(); i++)
            {
                if (world.PendingEvent != null) world.Answer(Array.Find(world.PendingEvent.Choices, one => one.Cost == 0));
                world.Player.Needs[NeedType.Energy] = world.Player.Needs[NeedType.Bladder] = world.Player.Needs[NeedType.Hygiene] = world.Player.Needs[NeedType.Social] = world.Player.Needs[NeedType.Fun] = 90f;
                world.Tick(0.25f);
            }
            Assert.IsTrue(isDone(), what);
        }

        static void Cook(World world, string recipe = "omelette")
        {
            world.Player.Needs[NeedType.Hunger] = 30f;
            Assert.IsTrue(world.Pastimes.StartCooking(Recipe.Find(recipe)));
            world.Pastimes.FinishCooking(100);
        }

        [Test]
        public void Dish_IsCarriedToTheTable_Eaten_ThenWashed()
        {
            World world = Home();
            Cook(world);
            Assert.IsTrue(world.Meals.HoldsMeal, "son plat est dans ses mains");
            Assert.AreEqual(30f, world.Player.Needs[NeedType.Hunger], 0.5f, "pas encore mangé");

            Assert.IsTrue(world.Meals.GoAndEat());
            Assert.IsFalse(world.Meals.GoAndEat(), "un double toucher ne compte pas deux fois");
            Until(world, () => world.Player.State == SimState.Using, "il s'installe");
            Assert.IsNull(world.Meals.Held);
            Assert.AreEqual(0, world.Meals.DirtyOn());
            Until(world, () => world.Meals.DirtyOn() == 1, "l'assiette sale reste sur la table");
            Assert.Greater(world.Player.Needs[NeedType.Hunger], 70f);

            Assert.IsTrue(world.Meals.Clear());
            Until(world, () => world.Meals.HoldsDirty, "il la prend");
            Assert.IsTrue(world.Meals.Wash());
            Until(world, () => world.Meals.Plates.Count == 0, "propre, elle se range toute seule");
            Assert.IsFalse(world.Meals.Wash());
            Assert.IsFalse(world.Meals.Clear());
        }

        [Test]
        public void Dish_IsPutDown_BeforeAnythingElse_AndWaits()
        {
            World world = Home();
            Cook(world);
            Furniture shower = world.Furniture.First(one => one.Definition.Kind == "shower");
            world.Player.Command(SimOrder.Use(shower));
            Until(world, () => world.Player.State == SimState.Using && world.Player.Current.Furniture == shower, "il va se doucher");
            Plate plate = world.Meals.Plates.Single();
            Assert.IsFalse(plate.isHeld);
            Assert.IsFalse(plate.isDirty);
            Furniture table = world.Furniture.First(one => Meals.RankOf(one.Definition) >= 0);
            Assert.IsTrue(world.Meals.CanEatAt(table));

            World again = World.Load(Abidjan.City, world.Save(), 1);
            Assert.AreEqual(1, again.Meals.Plates.Count, "gardée avec la partie");
            Assert.AreEqual("omelette", again.Meals.Plates[0].recipe);
        }

        [Test]
        public void Dish_LeftAlone_IsEatenByHimself()
        {
            World world = Home();
            Cook(world);
            Until(world, () => world.Meals.DirtyOn() == 1, "il finit par s'asseoir et manger");
        }

        [Test]
        public void Dish_WithoutATable_IsEatenAtOnce()
        {
            World world = Home(false);
            Cook(world);
            Assert.AreEqual(0, world.Meals.Plates.Count);
            Assert.Greater(world.Player.Needs[NeedType.Hunger], 60f);
        }

        [Test]
        public void Table_Sold_TakesItsPlatesAway()
        {
            World world = Home();
            Cook(world);
            world.Meals.GoAndEat();
            Until(world, () => world.Meals.DirtyOn() == 1, "mangé");
            foreach (Furniture item in world.Furniture.Where(one => Meals.RankOf(one.Definition) >= 0).ToList()) Assert.IsTrue(world.Sell(item));
            world.Tick(1f);
            Assert.AreEqual(0, world.Meals.Plates.Count);
        }

        [Test]
        public void Queue_KeepsTheOrder_AndLosesOnlyWhatIsCancelled()
        {
            World world = Home();
            Furniture Of(string kind) => world.Furniture.First(one => one.Definition.Kind == kind);
            if (!world.Owns("fridge")) Buy(world, "fridge");
            SimAgent player = world.Player;
            player.CancelAll();
            foreach (string kind in new[] { "shower", "toilet", "fridge" }) Assert.IsTrue(player.Command(SimOrder.Use(Of(kind))));
            Assert.AreEqual(new[] { "Se doucher", "Faire pipi", "Grignoter" }, player.Waiting.Select(one => one.Title).ToArray());
            Assert.AreEqual(3, player.Waiting.Select(one => one.Ticket).Distinct().Count());

            player.Cancel(player.Waiting[1].Ticket);
            Assert.AreEqual(new[] { "Se doucher", "Grignoter" }, player.Waiting.Select(one => one.Title).ToArray());
            player.Cancel(-5);
            Assert.AreEqual(2, player.QueuedCount, "un numéro inconnu ne retire rien");

            Until(world, () => player.State == SimState.Using, "il commence");
            Assert.AreEqual(Of("shower"), player.Current.Furniture);
            Assert.AreEqual(1, player.QueuedCount);
            player.Cancel(0);
            Until(world, () => player.State == SimState.Using, "il passe à la suite");
            Assert.AreEqual(Of("fridge"), player.Current.Furniture);
            Assert.AreEqual(0, player.QueuedCount);
        }

        [Test]
        public void Cooking_KeepsWhatWasWaiting()
        {
            World world = Home();
            world.Player.CancelAll();
            world.Player.Command(SimOrder.Use(world.Furniture.First(one => one.Definition.Kind == "shower")));
            Assert.IsTrue(world.Pastimes.StartCooking(Recipe.Find("omelette")));
            Assert.AreEqual(new[] { "Cuisiner", "Se doucher" }, world.Player.Waiting.Select(one => one.Title).ToArray());
        }
    }
}
