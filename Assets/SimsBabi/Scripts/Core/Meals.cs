using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    /// <summary>Une assiette : pleine, entamée ou sale, dans ses mains ou posée sur une table.</summary>
    [Serializable]
    public sealed class Plate
    {
        /// <summary>Recette servie (Recipe.Id), et qualité du plat, de 0 à 1.</summary>
        public string recipe = "";
        public float quality = 1f;

        /// <summary>Ce qui est déjà mangé, de 0 à 1.</summary>
        public float eaten;
        public bool isDirty, isHeld;

        /// <summary>Case de la table (Protocol.Encode) et place devant laquelle elle est posée.</summary>
        public int table, spot;

        public Recipe Food => Recipe.Find(recipe);
    }

    /// <summary>
    /// Le repas, du fourneau à l'évier (demandé le 2 janvier 2027) : le plat cuisiné se porte jusqu'à la table, se mange assis, puis l'assiette sale attend
    /// qu'on la prenne et qu'on la lave. Propre, elle se range toute seule. Sans table, il mange debout, comme avant.
    /// </summary>
    public sealed class Meals
    {
        /// <summary>Assiettes au plus dans la maison ; au-delà, la plus vieille assiette sale laisse sa place.</summary>
        public const int MaxPlates = 8;

        /// <summary>Un repas assis, en minutes de jeu : un peu plus d'une demi-minute.</summary>
        public const float EatMinutes = 18f;

        /// <summary>Son plat en main et rien à faire : au bout de ce temps, il va manger ou laver de lui-même.</summary>
        const float Patience = 12f;

        readonly World world;
        readonly List<Plate> plates = new List<Plate>();
        Plate current;
        float waited;

        internal Meals(World world) => this.world = world;

        public IReadOnlyList<Plate> Plates => plates;

        /// <summary>L'assiette dans ses mains, ou la première de la pile ; null les mains libres.</summary>
        public Plate Held => plates.Find(plate => plate.isHeld);

        /// <summary>Combien d'assiettes il porte.</summary>
        public int HeldCount => plates.FindAll(plate => plate.isHeld).Count;

        public bool HoldsMeal => Held is { isDirty: false };
        public bool HoldsDirty => Held is { isDirty: true };

        void Touch() => world.PoseVersion++;

        // ---------------------------------------------------------------- Tables

        static bool IsTable(Furniture item) => item != null && RankOf(item.Definition) >= 0;

        /// <summary>Rang de « Manger mon plat » parmi les usages de ce meuble, ou -1.</summary>
        public static int RankOf(FurnitureDefinition definition)
        {
            IReadOnlyList<FurnitureUse> uses = FurnitureUse.Of(definition);
            for (int i = 0; i < uses.Count; i++)
                if (uses[i].IsPlate) return i;
            return -1;
        }

        Furniture TableOf(Plate plate)
        {
            Cell cell = Protocol.DecodeCell(plate.table);
            foreach (Furniture item in world.Furniture)
                if (item.Origin.Equals(cell) && IsTable(item)) return item;
            return null;
        }

        /// <summary>La table la plus proche où l'on peut aller, à un étage ou à l'autre.</summary>
        Furniture NearestTable(bool needsSeat = false)
        {
            Furniture best = null;
            int least = int.MaxValue;
            foreach (Furniture item in world.Furniture)
            {
                if (!IsTable(item) || needsSeat && item.IsFull) continue;
                int distance = world.Player.Cell.DistanceTo(item.Origin) + 50 * Math.Abs(world.Player.Cell.Level - item.Origin.Level);
                if (distance >= least || world.Route(world.Player.Cell, world.CellsToUse(item)) == null) continue;
                least = distance;
                best = item;
            }
            return best;
        }

        /// <summary>Une place sans assiette autour de cette table, sinon la première : elles s'empilent.</summary>
        int FreeSpot(Furniture table)
        {
            for (int spot = 0; spot < table.Definition.Seats; spot++)
                if (!plates.Exists(plate => !plate.isHeld && plate.spot == spot && TableOf(plate) == table)) return spot;
            return 0;
        }

        /// <summary>Un plat encore bon à manger attend sur cette table, ou dans ses mains.</summary>
        public bool CanEatAt(Furniture table) => IsTable(table) && (HoldsMeal || MealOn(table) != null);

        Plate MealOn(Furniture table) => plates.Find(plate => !plate.isHeld && !plate.isDirty && TableOf(plate) == table);

        /// <summary>Assiettes sales sur cette table, ou sur toutes.</summary>
        public int DirtyOn(Furniture table = null) => plates.FindAll(plate => !plate.isHeld && plate.isDirty && (table == null || TableOf(plate) == table)).Count;

        // ---------------------------------------------------------------- Servir et manger

        /// <summary>La cuisson est finie : son plat passe dans ses mains. Faux sans table où le poser : il mange alors tout de suite.</summary>
        internal bool Serve(Recipe recipe, float quality)
        {
            if (NearestTable() == null) return false;
            SetDown();
            while (plates.Count >= MaxPlates) plates.Remove(plates.Find(plate => plate.isDirty) ?? plates[0]);
            plates.Add(new Plate { recipe = recipe.Id, quality = quality, isHeld = true });
            waited = 0f;
            Touch();
            world.Player.StartAtOnce(SimOrder.Do(Activity.ServePlate));
            return true;
        }

        internal string WhyCannotEat(Furniture table, SimAgent visitor) =>
            visitor != null ? "Ce n'est pas ton plat." : CanEatAt(table) ? null : "Tu n'as pas de plat : cuisine d'abord.";

        /// <summary>Il pose son plat devant lui et s'installe.</summary>
        internal void SitDown(Furniture table, int seat)
        {
            current = HoldsMeal ? Held : MealOn(table);
            if (current == null) return;
            current.isHeld = false;
            current.table = Protocol.Encode(table.Origin);
            current.spot = seat;
            Touch();
        }

        internal float MinutesLeft => current == null ? 0f : (1f - current.eaten) * EatMinutes;

        /// <summary>Une bouchée après l'autre. Vrai quand l'assiette est vide ; interrompu, il pourra reprendre.</summary>
        internal bool Eat(float minutes)
        {
            Recipe food = current?.Food;
            if (food == null) return true;
            float share = Math.Min(minutes / EatMinutes, 1f - current.eaten);
            current.eaten += share;
            world.Player.Needs[NeedType.Hunger] += food.Hunger * current.quality * share;
            world.Player.Needs[NeedType.Fun] += food.Fun * current.quality * share;
            if (current.eaten < 0.999f) return false;
            current.eaten = 1f;
            current.isDirty = true;
            current = null;
            Touch();
            return true;
        }

        /// <summary>Le bouton « Manger à table », où qu'il soit dans la maison.</summary>
        public bool GoAndEat()
        {
            SimOrder order = EatOrder();
            if (order == null)
            {
                world.Notify(HoldsMeal ? "Aucune place libre à table." : "Tu n'as pas de plat : cuisine d'abord.");
                return false;
            }
            return !IsOnIt(order) && world.Player.Command(order);
        }

        SimOrder EatOrder()
        {
            Furniture table = HoldsMeal ? NearestTable(true) : null;
            if (table == null && Held == null)
                foreach (Plate plate in plates)
                    if (!plate.isDirty && TableOf(plate) is Furniture laid && !laid.IsFull) table = laid;
            return table == null ? null : SimOrder.Use(table, false, RankOf(table.Definition));
        }

        // ---------------------------------------------------------------- Débarrasser et laver

        /// <summary>Il va prendre les assiettes sales de cette table, ou de la plus proche.</summary>
        public bool Clear(Furniture table = null)
        {
            if (DirtyOn(table) == 0) return false;
            if (table == null)
                foreach (Plate plate in plates)
                    if (plate.isDirty && !plate.isHeld) table = TableOf(plate) ?? table;
            if (table == null) return false;
            SimOrder order = SimOrder.GoAndDo(Activity.TakePlate, world.CellsToUse(table), table.Origin);
            return !IsOnIt(order) && world.Player.Command(order);
        }

        /// <summary>Il va laver ce qu'il a dans les mains.</summary>
        public bool Wash()
        {
            SimOrder order = HoldsDirty ? WashOrder() : null;
            return order != null && !IsOnIt(order) && world.Player.Command(order);
        }

        /// <summary>Un double toucher ne le fait pas faire deux fois la même chose.</summary>
        bool IsOnIt(SimOrder order) => world.Player.IsBusyWith(one => order.Then != null ? one.Then == order.Then || one.Activity == order.Then : one.Furniture == order.Furniture && one.Kind == OrderKind.Use && one.Way.IsPlate);

        static readonly string[] Sinks = { "fitted_kitchen", "kitchen_cabinet" };

        /// <summary>Un évier, ou la cuisinière près de laquelle la bassine se pose.</summary>
        public static bool IsWashPlace(FurnitureDefinition definition) => definition.Kind == "stove" || Array.IndexOf(Sinks, definition.Id) >= 0;

        /// <summary>À l'évier s'il y en a un ; sinon devant une bassine posée près de la cuisinière, ou là où il se tient.</summary>
        SimOrder WashOrder()
        {
            SimAgent player = world.Player;
            foreach (Furniture item in world.Furniture)
                if (Array.IndexOf(Sinks, item.Definition.Id) >= 0 && world.Route(player.Cell, world.CellsToUse(item)) != null)
                    return SimOrder.GoAndDo(Activity.WashPlate, world.CellsToUse(item), item.Origin);
            Cell kitchen = world.StoveFor(null)?.Origin ?? player.Cell;
            Cell stand = player.Cell, basin = player.Cell + player.Facing;
            int least = int.MaxValue;
            const int around = 4;
            for (int x = -around; x <= around; x++)
                for (int y = -around; y <= around; y++)
                {
                    Cell cell = new Cell(kitchen.X + x, kitchen.Y + y, kitchen.Level);
                    int distance = Math.Abs(x) + Math.Abs(y);
                    if (distance >= least || !world.Grid.IsFree(cell) || !world.Grid.IsIndoor(cell)) continue;
                    foreach (Cell direction in HouseGrid.Directions)
                    {
                        Cell ahead = cell + direction;
                        if (!world.Grid.CanStep(cell, ahead) || !world.Grid.IsFree(ahead) || world.Route(player.Cell, new[] { cell }) == null) continue;
                        least = distance;
                        stand = cell;
                        basin = ahead;
                        break;
                    }
                }
            return SimOrder.GoAndDo(Activity.WashPlate, new[] { stand }, basin);
        }

        /// <summary>Il quitte la cuisine pour autre chose : il pose d'abord ce qu'il a dans les mains. Null si ses mains peuvent rester prises.</summary>
        internal SimOrder Before(SimOrder next)
        {
            Plate held = Held;
            if (held == null) return null;
            bool goesWithIt = next.Kind == OrderKind.Move && (next.Then == null || held.isDirty && (next.Then == Activity.WashPlate || next.Then == Activity.TakePlate))
                || next.Kind == OrderKind.Use && next.Way != null && next.Way.IsPlate && !held.isDirty || next.Activity == Activity.ServePlate;
            if (goesWithIt) return null;
            Furniture table = NearestTable();
            if (table != null && !table.Covers(world.Player.Cell)) return SimOrder.GoAndDo(Activity.PutPlate, world.CellsToUse(table), table.Origin);
            SetDown();
            return null;
        }

        /// <summary>Rien à faire et les mains prises : au bout d'un moment, il finit ce qu'il a commencé.</summary>
        internal SimOrder NextStep(float minutes)
        {
            waited += minutes;
            if (waited < Patience) return null;
            waited = 0f;
            return HoldsDirty ? WashOrder() : EatOrder();
        }

        internal void OnDone(Activity activity)
        {
            if (activity == Activity.TakePlate)
            {
                Furniture table = null;
                int least = int.MaxValue;
                foreach (Plate plate in plates)
                {
                    if (plate.isHeld || !plate.isDirty || !(TableOf(plate) is Furniture laid)) continue;
                    int distance = world.Player.Cell.DistanceTo(laid.Origin) + 50 * Math.Abs(world.Player.Cell.Level - laid.Origin.Level);
                    if (distance >= least) continue;
                    least = distance;
                    table = laid;
                }
                if (table == null) return;
                foreach (Plate plate in plates)
                    if (plate.isDirty && TableOf(plate) == table) plate.isHeld = true;
                waited = 0f;
            }
            else if (activity == Activity.PutPlate) SetDown();
            else if (activity == Activity.WashPlate)
            {
                int washed = plates.RemoveAll(plate => plate.isHeld && plate.isDirty);
                if (washed > 0) world.Notify(washed > 1 ? $"{washed} assiettes propres et rangées." : "Assiette propre et rangée.");
            }
            else return;
            Touch();
        }

        /// <summary>Ce qu'il porte retrouve la table. Sans table, un plat se mange debout et une assiette sale se range.</summary>
        void SetDown()
        {
            if (Held == null) return;
            Furniture table = NearestTable();
            foreach (Plate plate in plates.FindAll(one => one.isHeld))
            {
                if (table == null)
                {
                    if (!plate.isDirty && plate.Food != null) world.Player.Needs[NeedType.Hunger] += plate.Food.Hunger * plate.quality * (1f - plate.eaten);
                    plates.Remove(plate);
                    continue;
                }
                plate.spot = FreeSpot(table);
                plate.table = Protocol.Encode(table.Origin);
                plate.isHeld = false;
            }
            Touch();
        }

        internal void Tick()
        {
            if (plates.Count == 0) return;
            if (Held != null && (world.IsOutside || world.Player.State == SimState.Away)) SetDown();
            // Une table vendue ou déplacée emporte ses assiettes sur une autre, ou au placard.
            foreach (Plate plate in plates.FindAll(one => !one.isHeld && TableOf(one) == null))
            {
                Furniture other = null;
                foreach (Furniture item in world.Furniture)
                    if (other == null && IsTable(item)) other = item;
                if (other == null) plates.Remove(plate);
                else plate.table = Protocol.Encode(other.Origin);
                Touch();
            }
        }

        // ---------------------------------------------------------------- Sauvegarde et copie sur le téléphone

        internal void SaveTo(SaveData data) => data.plates = new List<Plate>(plates);

        internal void LoadFrom(SaveData data)
        {
            plates.Clear();
            current = null;
            // Une recette retirée du jeu emporte son assiette.
            if (data.plates != null) plates.AddRange(data.plates.FindAll(plate => plate != null && plate.Food != null));
        }

        public void Show(List<Plate> shown)
        {
            plates.Clear();
            plates.AddRange(shown);
        }
    }
}
