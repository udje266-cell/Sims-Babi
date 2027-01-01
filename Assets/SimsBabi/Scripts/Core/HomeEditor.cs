using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Un changement prêt à faire : la maison d'après, son prix, ou la raison du refus.</summary>
    public sealed class HomeDraft
    {
        public HouseGrid Grid;
        public int Price;

        /// <summary>Prix du terrain gagné, compris dans Price. Le logement prend cette valeur.</summary>
        public int LandPrice;

        /// <summary>Renvoie null si le changement est possible.</summary>
        public string Problem;
    }

    public sealed partial class World
    {
        const int MaxEdits = 40, UndoMinutes = 4 * 60, SmallestHome = 6;

        /// <summary>Ce qu'on a payé, pour le rendre à l'identique.</summary>
        struct Payment
        {
            public int Cash, Wave, Dirty;
        }

        /// <summary>Un changement que l'on peut annuler : la maison avant et après, ou un meuble posé ou vendu.</summary>
        sealed class Edit
        {
            public HouseGrid Before, After;
            public Furniture Item;

            /// <summary>Le même meuble à sa place d'avant, quand il a seulement été déplacé.</summary>
            public Furniture From;
            public bool IsSale;

            /// <summary>Sorti d'un carton UriEx : l'annuler le remet en carton, sans rendre d'argent.</summary>
            public bool IsBox;
            public int LandPrice;
            public Payment Paid;
            public double At;
        }

        readonly List<Edit> undone = new List<Edit>(), edits = new List<Edit>();

        /// <summary>Sur le téléphone, ce sont les nombres envoyés par le serveur.</summary>
        public int UndoCount { get; private set; }
        public int RedoCount { get; private set; }

        /// <summary>Prix d'un mètre carré de plus : celui des logements de la commune.</summary>
        public int LandCellPrice => Commune == null ? 0 : Estate.Price(Commune, Housing, false) / (Mansions.IsMansion(Housing) ? Mansions.Area(Housing, Mansions.PartsOf(Commune, Housing)) : Estate.Area(Housing)) / 1000 * 1000;

        // ---------------------------------------------------------------- Préparer

        /// <summary>Calcule un geste sans rien changer : le téléphone montre ainsi le prix avant de lâcher.</summary>
        public HomeDraft Prepare(Stroke stroke)
        {
            var draft = new HomeDraft { Grid = Grid.Clone() };
            if (IsStaying) draft.Problem = StayProblem;
            else if (!HasHome) draft.Problem = "Il faut un logement.";
            else if (!Grid.HasLevel(stroke.From.Level)) draft.Problem = "Ce niveau n'est pas construit.";
            else if (stroke.Tool != EditTool.Wall && stroke.Tool != EditTool.Break && stroke.Style >= Finish.Of(stroke.Tool).Length) draft.Problem = "Ce choix n'existe pas.";
            else
            {
                switch (stroke.Tool)
                {
                    case EditTool.Room: DrawRoom(draft, stroke); break;
                    case EditTool.Wall: DrawWalls(draft, Edges(stroke)); break;
                    case EditTool.Break: BreakWalls(draft, Edges(stroke)); break;
                    case EditTool.Door: Open(draft, stroke, WallKind.Door); break;
                    case EditTool.Window: Open(draft, stroke, WallKind.Window); break;
                    case EditTool.Floor: DrawFloor(draft, stroke); break;
                    case EditTool.Paint: PaintRoom(draft, stroke); break;
                    case EditTool.Roof: DrawRoof(draft, stroke); break;
                    case EditTool.Stairs: ChangeStairs(draft, stroke.Style); break;
                    case EditTool.Lift: ChangeLift(draft, stroke.Style); break;
                }
                if (draft.Problem == null) draft.Problem = WhyUnlivable(draft.Grid);
                if (draft.Problem == null) draft.Problem = WhyCannotPayFor(draft);
            }
            return draft;
        }

        /// <summary>Les murs d'un trait, d'un coin à un autre. Un trait de travers suit son plus grand côté.</summary>
        static List<WallEdge> Edges(Stroke stroke)
        {
            var edges = new List<WallEdge>();
            int wide = Math.Abs(stroke.To.X - stroke.From.X), tall = Math.Abs(stroke.To.Y - stroke.From.Y);
            if (wide >= tall)
                for (int x = Math.Min(stroke.From.X, stroke.To.X); x < Math.Max(stroke.From.X, stroke.To.X); x++) edges.Add(new WallEdge(x, stroke.From.Y - 1, false, stroke.From.Level));
            else
                for (int y = Math.Min(stroke.From.Y, stroke.To.Y); y < Math.Max(stroke.From.Y, stroke.To.Y); y++) edges.Add(new WallEdge(stroke.From.X - 1, y, true, stroke.From.Level));
            return edges;
        }

        static List<Cell> Area(Stroke stroke)
        {
            var cells = new List<Cell>();
            for (int x = Math.Min(stroke.From.X, stroke.To.X); x <= Math.Max(stroke.From.X, stroke.To.X); x++)
                for (int y = Math.Min(stroke.From.Y, stroke.To.Y); y <= Math.Max(stroke.From.Y, stroke.To.Y); y++) cells.Add(new Cell(x, y, stroke.From.Level));
            return cells;
        }

        void DrawWalls(HomeDraft draft, List<WallEdge> edges)
        {
            int count = 0;
            foreach (WallEdge edge in edges)
            {
                if (!Grid.Contains(edge)) draft.Problem = "Hors du terrain.";
                else if (!Grid.HasWall(edge))
                {
                    draft.Problem = draft.Problem ?? WhyCannotWall(edge);
                    draft.Grid.SetWall(edge, true);
                    count++;
                }
            }
            draft.Price += count * WallPrice;
            if (count == 0 && draft.Problem == null) draft.Problem = "Il y a déjà un mur.";
        }

        string WhyCannotWall(WallEdge edge)
        {
            Furniture item = FurnitureAt(edge.SideA);
            if (item != null && item.Covers(edge.SideB)) return "Un meuble gêne.";
            if (Grid.IsWell(edge.SideA) && Grid.IsWell(edge.SideB)) return "L'escalier passe là.";
            foreach (SimAgent sim in sims)
            {
                // Position réelle, pas la case : un pas interrompu peut encore franchir ce bord.
                float edgeX = edge.Vertical ? edge.X + 0.5f : edge.X;
                float edgeY = edge.Vertical ? edge.Y : edge.Y + 0.5f;
                bool centered = sim.X == sim.Cell.X && sim.Y == sim.Cell.Y;
                if (!centered && Math.Abs(sim.X - edgeX) <= 0.5f && Math.Abs(sim.Y - edgeY) <= 0.5f) return $"{sim.Name} passe par là.";
            }
            return null;
        }

        void BreakWalls(HomeDraft draft, List<WallEdge> edges)
        {
            bool isEmpty = true;
            foreach (WallEdge edge in edges)
            {
                if (!draft.Grid.HasWall(edge)) continue;
                Furniture hung = HungOn(edge);
                if (hung != null) draft.Problem = $"Décroche d'abord : {hung.Definition.Name.ToLowerInvariant()}.";
                draft.Grid.SetWall(edge, false);
                isEmpty = false;
            }
            if (isEmpty) draft.Problem = "Il n'y a pas de mur ici.";
        }

        /// <summary>Tableau, climatiseur… accroché à ce mur, d'un côté ou de l'autre.</summary>
        Furniture HungOn(WallEdge edge)
        {
            foreach (Furniture item in furniture)
            {
                if (!item.Definition.OnWall) continue;
                foreach (Cell cell in item.Cells)
                    if (WallEdge.Between(cell, cell + item.Back).Equals(edge)) return item;
            }
            return null;
        }

        /// <summary>Une pièce : le sol qui manque, puis des murs tout autour. Les murs déjà là restent, avec leurs ouvertures.</summary>
        void DrawRoom(HomeDraft draft, Stroke stroke)
        {
            int minX = Math.Min(stroke.From.X, stroke.To.X), maxX = Math.Max(stroke.From.X, stroke.To.X) + 1;
            int minY = Math.Min(stroke.From.Y, stroke.To.Y), maxY = Math.Max(stroke.From.Y, stroke.To.Y) + 1;
            foreach (Cell cell in Area(stroke))
                if (!Grid.IsIndoor(cell)) Cover(draft, cell, stroke.Style);
            if (draft.Problem != null) return;
            int level = stroke.From.Level;
            var edges = new List<WallEdge>();
            edges.AddRange(Edges(new Stroke(EditTool.Wall, 0, new Cell(minX, minY, level), new Cell(maxX, minY, level))));
            edges.AddRange(Edges(new Stroke(EditTool.Wall, 0, new Cell(minX, maxY, level), new Cell(maxX, maxY, level))));
            edges.AddRange(Edges(new Stroke(EditTool.Wall, 0, new Cell(minX, minY, level), new Cell(minX, maxY, level))));
            edges.AddRange(Edges(new Stroke(EditTool.Wall, 0, new Cell(maxX, minY, level), new Cell(maxX, maxY, level))));
            DrawWalls(draft, edges);
        }

        void DrawFloor(HomeDraft draft, Stroke stroke)
        {
            int before = draft.Price;
            foreach (Cell cell in Area(stroke))
                if (!Grid.IsIndoor(cell) || Grid.FloorOf(cell) != stroke.Style) Cover(draft, cell, stroke.Style);
            if (draft.Price == before && draft.Problem == null) draft.Problem = "Ce sol est déjà posé.";
        }

        /// <summary>Pose le sol d'une case. Dehors, elle agrandit la maison : le terrain se paie aussi.</summary>
        void Cover(HomeDraft draft, Cell cell, int style)
        {
            if (!Grid.Contains(cell)) draft.Problem = "Hors du terrain.";
            else if (cell.Level > 0 && !draft.Grid.IsIndoor(cell.At(cell.Level - 1))) draft.Problem = "Il faut une pièce dessous.";
            else if (cell == HomeTemplate.Entrance) draft.Problem = "Garde un passage devant l'entrée.";
            else
            {
                if (!Grid.IsIndoor(cell))
                {
                    if (!IsOwner) draft.Problem = "Il faut être propriétaire pour agrandir.";
                    draft.LandPrice += LandCellPrice;
                    draft.Price += LandCellPrice;
                }
                draft.Price += Finish.Floors[style].Price;
                draft.Grid.SetFloor(cell, (byte)style);
            }
        }

        void Open(HomeDraft draft, Stroke stroke, WallKind kind)
        {
            List<WallEdge> edges = Edges(stroke);
            if (edges.Count != 1 || !Grid.HasWall(edges[0]))
            {
                draft.Problem = "Touche un mur.";
                return;
            }
            WallLook look = Grid.LookOf(edges[0]);
            bool isSame = look.Kind == kind && look.Style == stroke.Style;
            // Toucher la même ouverture la rebouche.
            draft.Grid.SetWall(edges[0], isSame ? look.With(WallKind.Plain, 0) : look.With(kind, (byte)stroke.Style));
            draft.Price += isSame ? WallPrice : Finish.Of(stroke.Tool)[stroke.Style].Price;
        }

        /// <summary>Peint tous les murs d'une pièce, ou toute la façade si l'on touche le dehors.</summary>
        void PaintRoom(HomeDraft draft, Stroke stroke)
        {
            HashSet<Cell> room = RoomAt(stroke.From);
            var paint = (byte)stroke.Style;
            int count = 0;
            foreach (WallEdge edge in Grid.Walls)
            {
                WallLook look = Grid.LookOf(edge);
                byte a = Paints(room, edge.SideA) ? paint : look.PaintA, b = Paints(room, edge.SideB) ? paint : look.PaintB;
                if (a != look.PaintA) count++;
                if (b != look.PaintB) count++;
                draft.Grid.SetWall(edge, new WallLook(look.Kind, look.Style, a, b));
            }
            draft.Price += count * Finish.Paints[stroke.Style].Price;
            if (count == 0) draft.Problem = "C'est déjà cette couleur.";
        }

        bool Paints(HashSet<Cell> room, Cell side) => room != null ? room.Contains(side) : side.Level >= 0 && !Grid.IsIndoor(side);

        /// <summary>Les cases d'une pièce, portes fermées ; null dehors.</summary>
        HashSet<Cell> RoomAt(Cell start)
        {
            if (!Grid.IsIndoor(start)) return null;
            var room = new HashSet<Cell> { start };
            var next = new Queue<Cell>();
            next.Enqueue(start);
            while (next.Count > 0)
            {
                Cell cell = next.Dequeue();
                foreach (Cell direction in HouseGrid.Directions)
                {
                    Cell neighbour = cell + direction;
                    if (Grid.IsIndoor(neighbour) && !Grid.HasWallBetween(cell, neighbour) && room.Add(neighbour)) next.Enqueue(neighbour);
                }
            }
            return room;
        }

        void DrawRoof(HomeDraft draft, Stroke stroke)
        {
            if (!IsOwner) draft.Problem = "Il faut être propriétaire pour changer le toit.";
            else if (Grid.Roof == stroke.Style) draft.Problem = "C'est déjà ce toit.";
            draft.Grid.Roof = (byte)stroke.Style;
            draft.Price += Grid.Floors.Count * Finish.Roofs[stroke.Style].Price;
        }

        /// <summary>Volées à payer : une par niveau à monter.</summary>
        public int Flights => Grid.HighestLevel - Grid.LowestLevel;

        void ChangeStairs(HomeDraft draft, int style)
        {
            if (Flights == 0) draft.Problem = "Ajoute d'abord un étage ou un sous-sol.";
            else if (!IsOwner) draft.Problem = "Il faut être propriétaire pour changer l'escalier.";
            else if (Grid.StairStyle == style) draft.Problem = "C'est déjà cet escalier.";
            draft.Grid.StairStyle = (byte)style;
            draft.Price += Flights * Finish.Stairs[style].Price;
        }

        void ChangeLift(HomeDraft draft, int style)
        {
            if (Grid.Lift.Count == 0) draft.Problem = "Fais d'abord installer un ascenseur.";
            else if (!IsOwner) draft.Problem = "Il faut être propriétaire pour changer l'ascenseur.";
            else if (Grid.LiftStyle == style) draft.Problem = "C'est déjà cet ascenseur.";
            draft.Grid.LiftStyle = (byte)style;
            draft.Price += Finish.Lifts[style].Price;
        }

        /// <summary>On doit pouvoir entrer, et personne ne doit rester enfermé.</summary>
        string WhyUnlivable(HouseGrid grid)
        {
            var reached = new HashSet<Cell> { HomeTemplate.Entrance };
            var next = new Queue<Cell>();
            next.Enqueue(HomeTemplate.Entrance);
            int rooms = 0;
            while (next.Count > 0)
            {
                Cell cell = next.Dequeue();
                if (grid.IsIndoor(cell)) rooms++;
                foreach (Cell neighbour in grid.StepsFrom(cell))
                    if (reached.Add(neighbour)) next.Enqueue(neighbour);
            }
            if (rooms < SmallestHome) return "Garde une porte pour entrer.";
            foreach (SimAgent sim in sims)
                if (sim.IsHome && grid.IsFree(sim.Cell) && !reached.Contains(sim.Cell)) return $"{sim.Name} serait enfermé là.";
            return null;
        }

        /// <summary>Le terrain passe chez le notaire : l'argent sale n'y sert pas.</summary>
        string WhyCannotPayFor(HomeDraft draft)
        {
            if (draft.LandPrice > 0 && draft.Price > CleanFunds && draft.Price <= Funds) return "Le notaire refuse l'argent sans origine connue.";
            return draft.Price > Funds ? $"Il manque {Francs.Of(draft.Price - Funds)}." : null;
        }

        // ---------------------------------------------------------------- Faire, annuler, refaire

        public bool Draw(Stroke stroke)
        {
            HomeDraft draft = Prepare(stroke);
            if (draft.Problem != null)
            {
                Notify(draft.Problem);
                return false;
            }
            var edit = new Edit { Before = Grid, After = draft.Grid, LandPrice = draft.LandPrice };
            Pay(edit, draft.Price);
            HomePrice += draft.LandPrice;
            Remember(edit);
            UseGrid(draft.Grid);
            return true;
        }

        void Pay(Edit edit, int price, string label = "Travaux")
        {
            int cash = Money, dirty = DirtyMoney;
            long wave = Wave.Total;
            if (edit.LandPrice > 0) PayClean(price, label);
            else TryPay(price, label);
            edit.Paid = new Payment { Cash = cash - Money, Wave = (int)(wave - Wave.Total), Dirty = dirty - DirtyMoney };
        }

        void Refund(Payment paid)
        {
            TakeBack(paid.Cash, paid.Dirty);
            if (paid.Wave > 0) Wave.Refund(paid.Wave, "Travaux annulés");
        }

        void UseGrid(HouseGrid grid)
        {
            grid.MarkChangedSince(Grid);
            Grid = grid;
            HomeVersion++;
            WallsChanged?.Invoke();
        }

        /// <summary>Un changement neuf : ce qui était annulé ne peut plus être refait.</summary>
        void Remember(Edit edit)
        {
            edit.At = Clock.TotalMinutes;
            undone.Clear();
            edits.Add(edit);
            if (edits.Count > MaxEdits) edits.RemoveAt(0);
            CountEdits();
        }

        void CountEdits()
        {
            UndoCount = edits.Count;
            RedoCount = undone.Count;
        }

        void ForgetEdits()
        {
            edits.Clear();
            undone.Clear();
            CountEdits();
        }

        /// <summary>Rend la maison d'avant et l'argent dépensé. Les travaux faits depuis longtemps restent.</summary>
        public bool UndoEdit()
        {
            Edit edit = edits.Count > 0 ? edits[edits.Count - 1] : null;
            string problem = edit == null ? "Rien à annuler." : Clock.TotalMinutes - edit.At > UndoMinutes ? "Trop tard pour annuler ces travaux." : WhyCannotSwitch(edit, false);
            if (problem != null)
            {
                Notify(problem);
                return false;
            }
            edits.RemoveAt(edits.Count - 1);
            Switch(edit, false);
            undone.Add(edit);
            CountEdits();
            return true;
        }

        public bool RedoEdit()
        {
            Edit edit = undone.Count > 0 ? undone[undone.Count - 1] : null;
            string problem = edit == null ? "Rien à refaire." : WhyCannotSwitch(edit, true);
            if (problem != null)
            {
                Notify(problem);
                return false;
            }
            undone.RemoveAt(undone.Count - 1);
            Switch(edit, true);
            edits.Add(edit);
            edit.At = Clock.TotalMinutes;
            CountEdits();
            return true;
        }

        /// <param name="forward">Vrai pour refaire, faux pour annuler.</param>
        string WhyCannotSwitch(Edit edit, bool forward)
        {
            int price = edit.Paid.Cash + edit.Paid.Wave;
            if (edit.Item == null)
            {
                if (forward && price > (edit.LandPrice > 0 ? CleanFunds : Funds)) return price > Funds ? $"Il manque {Francs.Of(price - Funds)}." : "Le notaire refuse l'argent sans origine connue.";
                return WhyUnlivable(WithFurniture(forward ? edit.After : edit.Before));
            }
            if (edit.From != null)
            {
                Furniture there = Standing(forward ? edit.From : edit.Item), wanted = forward ? edit.Item : edit.From;
                return there == null ? "Ce meuble n'est plus là." : WhyCannotShift(there, wanted.Origin, wanted.Rotation);
            }
            // Le meuble revient à sa place, ou en repart.
            bool isPlacing = edit.IsSale != forward;
            if (isPlacing && edit.IsBox && !Orders.HasBox(edit.Item.Definition)) return "Ce meuble n'est plus dans tes cartons.";
            if (isPlacing) return (edit.IsSale ? edit.Item.Definition.ResaleValue : price) > Funds ? "Pas assez d'argent." : WhyCannotPlace(edit.Item.Definition, edit.Item.Origin, edit.Item.Rotation);
            return null;
        }

        /// <summary>Un plan gardé en mémoire, avec les meubles d'aujourd'hui.</summary>
        HouseGrid WithFurniture(HouseGrid plan)
        {
            HouseGrid grid = plan.Clone();
            foreach (Cell cell in grid.Blocked) grid.SetBlocked(cell, false);
            foreach (Cell cell in Grid.Blocked) grid.SetBlocked(cell, true);
            return grid;
        }

        Furniture Standing(Furniture known) => furniture.Find(item => item.Definition == known.Definition && item.Origin == known.Origin);

        void Switch(Edit edit, bool forward)
        {
            if (edit.Item == null)
            {
                if (forward) Pay(edit, edit.Paid.Cash + edit.Paid.Wave);
                else Refund(edit.Paid);
                HomePrice += forward ? edit.LandPrice : -edit.LandPrice;
                UseGrid(WithFurniture(forward ? edit.After : edit.Before));
                return;
            }
            if (edit.From != null)
            {
                Furniture wanted = forward ? edit.Item : edit.From;
                Shift(Standing(forward ? edit.From : edit.Item), wanted.Origin, wanted.Rotation);
                return;
            }
            if (edit.IsSale)
            {
                // Annuler une vente rend l'argent reçu.
                if (forward) EarnSale(edit.Item.Definition.ResaleValue, edit.Item.Definition.Name);
                else TryPay(edit.Item.Definition.ResaleValue, edit.Item.Definition.Name);
            }
            else if (edit.IsBox)
            {
                if (forward) Orders.TakeBox(edit.Item.Definition);
                else Orders.PutBox(edit.Item.Definition);
            }
            else if (forward) Pay(edit, edit.Paid.Cash + edit.Paid.Wave);
            else Refund(edit.Paid);
            if (edit.IsSale == forward) TakeAway(Standing(edit.Item));
            else Place(edit.Item.Definition, edit.Item.Origin, edit.Item.Rotation, false, edit.Item.Shade);
        }
    }
}
