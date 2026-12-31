using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Suit un chemin avec les mêmes pédales et le même volant qu'un joueur : les voitures du jeu sur le serveur, et la conduite
    /// automatique sur le téléphone. Il roule moins vite qu'un bon conducteur, s'arrête aux feux et derrière les autres, regarde un peu
    /// devant pour éviter les murs, et manœuvre en marche arrière quand la rue est trop étroite pour tourner.
    /// </summary>
    public sealed class Pilot
    {
        const float BendSpeed = 5f, TightSpeed = 3f, Braking = 3f;
        const float SteerDegrees = 12f, SharpDegrees = 20f, TightDegrees = 50f;

        /// <summary>Au-delà de FarRoom, rien ne presse ; arrêté, il reste RoomLeft devant.</summary>
        const float FarRoom = 40f, RoomLeft = 0.4f, WaitingRoom = 3f;

        /// <summary>Patience avant de manœuvrer : contre un mur, puis dans une file qui n'avance plus.</summary>
        const long StillMilliseconds = 1500, QueueMilliseconds = 30000;

        /// <summary>Pas regardés d'avance : 0,7 seconde en avant, jusqu'à trois secondes pour choisir une marche arrière.</summary>
        const int LookSteps = 14, LeaveSteps = 30, BackSteps = 60, BackEvery = 8;
        const int MaxTries = 4, StubbornTries = 2, StepsBack = 8;
        const float Touch = 0.001f, SameSpotMeters = 8f;

        /// <summary>Pour sortir d'une impasse : des gestes d'une demi-seconde, essayés d'avance en nombre limité.</summary>
        const int MoveSteps = 10, MostMoves = 3000, PathBehind = 4, PathAhead = 14, GoalAhead = 6;
        const int RankBits = 20, RankMask = (1 << RankBits) - 1;
        const float BackOnPathMeters = 1.2f, BackOnPathDegrees = 25f, TurnBackCost = 1.5f, RubCost = 0.3f;

        static readonly sbyte[] Wheels = { -100, -70, -40, -15, 0, 15, 40, 70, 100 };
        static readonly sbyte[] BackWheels = { -100, 100, 0 };

        /// <summary>Un geste essayé d'avance, et celui qu'il prolonge.</summary>
        struct Move
        {
            public CarState Car;
            public CarInput Input;
            public int After;
            public float Cost;
        }

        readonly MapPoint[] path;
        int index, tries;
        long movedAt, queuedAt, backUntil;
        sbyte backWheel;
        MapPoint stuckAt;

        /// <summary>La manœuvre en cours, et l'endroit du chemin où elle ramène la voiture.</summary>
        CarInput[] escape;
        int escapeTo;
        long escapeAt;

        /// <summary>Les gestes pour se ranger devant une voiture qui vient en face, puis l'attente.</summary>
        CarInput[] aside;
        long asideAt;

        public bool IsGivingWay => aside != null;

        /// <summary>Allure en ligne droite, en mètres par seconde.</summary>
        public float Cruise = 8f;

        public Pilot(MapPoint[] route) => path = route;

        /// <summary>Arrivé au bout du chemin, ou presque et à l'arrêt.</summary>
        public bool IsDone(CarState car) => aside == null && index >= path.Length - 2 && Math.Abs(car.Speed) < 1.2f;

        /// <summary>Avance une voiture du jeu d'un pas. Si rien ne la débloque, elle finit par repartir un peu plus loin.</summary>
        /// <param name="now">L'heure de ce pas.</param>
        public void Advance(ref CarState car, CarModel model, Roads roads, long now, bool mustBrake, float room = float.PositiveInfinity, bool isLight = false)
        {
            CarInput input = Next(car, model, roads, now, mustBrake || isLight, room);
            if (tries >= MaxTries)
            {
                tries = 0;
                backUntil = 0;
                Unstick(ref car, model, roads);
                return;
            }
            Drive.Advance(ref car, input, model, roads, mustBrake);
        }

        /// <summary>Le geste du moment.</summary>
        /// <param name="isHeldUp">Quelqu'un traverse, ou un feu est rouge : on attend sans perdre patience.</param>
        /// <param name="room">Mètres libres devant : feu, ou voiture qui précède.</param>
        public CarInput Next(CarState car, CarModel model, Roads roads, long now, bool isHeldUp, float room = float.PositiveInfinity)
        {
            if (aside != null)
            {
                int turn = (int)((now - asideAt) / (MoveSteps * Drive.StepMilliseconds));
                if (turn >= aside.Length) return Brake(car);
                if (!isHeldUp) return aside[turn];
                // Quelqu'un derrière : la manœuvre reprendra là où elle s'est arrêtée.
                asideAt += Drive.StepMilliseconds;
                return new CarInput();
            }
            if (escape != null)
            {
                int turn = (int)((now - escapeAt) / (MoveSteps * Drive.StepMilliseconds));
                if (turn < escape.Length && (escape[turn].Pedals < 0 || !isHeldUp && car.Speed <= SafeSpeed(room))) return escape[turn];
                if (turn >= escape.Length) index = escapeTo;
                escape = null;
                movedAt = queuedAt = now;
            }
            if (now < backUntil) return new CarInput { Pedals = -100, Wheel = backWheel };
            if (backUntil > 0)
            {
                backUntil = 0;
                index = Math.Max(0, index - StepsBack);
                movedAt = queuedAt = now;
            }
            CarInput input = Follow(car, model, room);
            if (IsDone(car)) return Brake(car);

            bool isMoving = Math.Abs(car.Speed) > 0.2f;
            if (isMoving || isHeldUp || room < WaitingRoom || movedAt == 0) movedAt = now;
            if (isMoving || isHeldUp || queuedAt == 0) queuedAt = now;
            if (now - movedAt > StillMilliseconds || now - queuedAt > QueueMilliseconds)
            {
                PlanBack(car, model, roads, now);
                if (escape != null) return Brake(car);
            }
            return input.Pedals >= 0 ? Avoid(car, input, model, roads) : input;
        }

        /// <summary>La vitesse qui permet encore de s'arrêter dans cette place.</summary>
        public static float SafeSpeed(float room) => room >= FarRoom ? float.PositiveInfinity : (float)Math.Sqrt(2f * Braking * Math.Max(0f, room - RoomLeft));

        /// <summary>Vise le chemin un peu devant, et règle l'allure sur ce qui vient.</summary>
        CarInput Follow(CarState car, CarModel model, float room)
        {
            MapPoint place = car.Place;
            while (index + 1 < path.Length && StreetMap.Distance(path[index + 1], place) <= StreetMap.Distance(path[index], place) + 0.01f) index++;
            float speed = Math.Max(0f, car.Speed), look = 3f + speed * 0.4f;
            int aim = index;
            while (aim + 1 < path.Length && StreetMap.Distance(path[aim], place) < look) aim++;
            float gap = Drive.Between(car.Heading, Heading(place, path[aim], car.Heading));
            sbyte wheel = Drive.WheelToward(car, model, gap, Math.Max(1f, StreetMap.Distance(place, path[aim])));

            // Il ralentit pour le virage qui vient, pas dans le virage.
            int far = Math.Min(path.Length - 1, index + 4 + (int)(speed * speed / 8f)), farther = Math.Min(path.Length - 1, far + 3);
            float bend = farther > far ? Math.Abs(Drive.Between(car.Heading, Heading(path[far], path[farther], car.Heading))) : 0f;
            float wanted = bend < SharpDegrees ? Cruise : bend < TightDegrees ? BendSpeed : TightSpeed;
            if (Math.Abs(gap) > SteerDegrees) wanted = Math.Min(wanted, Math.Abs(gap) < SharpDegrees ? BendSpeed : TightSpeed);
            wanted = Math.Min(wanted, (float)Math.Sqrt(2f * Braking * Math.Max(0f, path.Length - 1.5f - index)) + 0.3f);
            wanted = Math.Min(wanted, SafeSpeed(room));
            return new CarInput { Pedals = (sbyte)(speed < wanted - 0.3f ? 100 : speed > wanted + 0.7f ? room < WaitingRoom ? -100 : -60 : 0), Wheel = wheel };
        }

        /// <summary>Change le coup de volant si le geste prévu mène dans un mur.</summary>
        CarInput Avoid(CarState car, CarInput input, CarModel model, Roads roads)
        {
            if (Try(car, input, model, roads, LookSteps, out _) == LookSteps) return input;
            MapPoint goal = Ahead(6);
            int longest = -1;
            float nearest = 0f;
            CarInput best = input;
            foreach (sbyte wheel in Wheels)
            {
                var other = new CarInput { Pedals = input.Pedals, Wheel = wheel };
                int steps = Try(car, other, model, roads, LookSteps, out CarState end);
                float distance = StreetMap.Distance(end.Place, goal) + Math.Abs(wheel - input.Wheel) * 0.004f;
                if (steps < longest || steps == longest && distance >= nearest) continue;
                longest = steps;
                nearest = distance;
                best = other;
            }
            if (longest < LookSteps && car.Speed >= 1.5f) best.Pedals = -100;
            return best;
        }

        /// <summary>Cherche la marche arrière après laquelle la voiture repartira le mieux vers son chemin.</summary>
        void PlanBack(CarState car, CarModel model, Roads roads, long now)
        {
            // Coincée plusieurs fois au même endroit : elle recule plus loin.
            tries = StreetMap.Distance(stuckAt, car.Place) < SameSpotMeters ? tries + 1 : 0;
            stuckAt = car.Place;
            // Une fois sur deux, une vraie manœuvre, en plusieurs temps : elle demande plus de calcul.
            if (tries % 2 == 1 && PlanEscape(car, model, roads, now)) return;
            MapPoint goal = Ahead(5);
            float best = float.MinValue;
            int length = BackEvery * 2;
            backWheel = 0;
            // La même manœuvre ne l'a pas sortie de là : elle les essaie chacune à son tour.
            bool isStubborn = tries >= StubbornTries;
            int turn = tries % BackWheels.Length;
            float push = 0.2f - 0.4f * Math.Min(tries, StubbornTries);
            foreach (sbyte wheel in BackWheels)
            {
                if (isStubborn && wheel != BackWheels[turn]) continue;
                CarState back = car;
                for (int step = 1; step <= BackSteps; step++)
                {
                    if (Drive.Advance(ref back, new CarInput { Pedals = -100, Wheel = wheel }, model, roads, false) > Touch) break;
                    if (step % BackEvery != 0) continue;
                    float gap = Drive.Between(back.Heading, Heading(back.Place, goal, back.Heading));
                    CarState start = back;
                    start.Speed = 0f;
                    var leave = new CarInput { Pedals = 100, Wheel = (sbyte)Math.Max(-100f, Math.Min(100f, gap * 3f)) };
                    float value = Try(start, leave, model, roads, LeaveSteps, out _) * 2f - Math.Abs(gap) * 0.6f - step * push;
                    if (value <= best) continue;
                    best = value;
                    backWheel = wheel;
                    // Le temps de s'arrêter d'abord.
                    length = step + 4;
                }
            }
            backUntil = now + length * Drive.StepMilliseconds;
        }

        /// <summary>
        /// Cherche une suite de marches avant et arrière qui remet la voiture sur son chemin, dans le bon sens. Le calcul est le même que
        /// celui de la conduite : il suffit de rejouer les gestes trouvés.
        /// </summary>
        bool PlanEscape(CarState car, CarModel model, Roads roads, long now)
        {
            int first = Math.Max(0, index - PathBehind), last = Math.Min(path.Length - 2, index + PathAhead);
            if (last < first) return false;
            MapPoint goal = Ahead(GoalAhead);
            float axis = Along(Math.Min(path.Length - 2, index + GoalAhead), car.Heading);
            var moves = new List<Move> { new Move { Car = car, After = -1 } };
            // L'espoir, puis le rang du geste, dans un seul nombre : le plus prometteur sort en premier.
            var queue = new SortedSet<long> { 0 };
            var seen = new HashSet<long>();
            for (int looked = 0; looked < MostMoves && queue.Count > 0; looked++)
            {
                long best = queue.Min;
                queue.Remove(best);
                int at = (int)(best & RankMask);
                Move move = moves[at];
                if (at > 0 && Rejoins(move.Car, first, last, model, roads, out escapeTo))
                {
                    var gestures = new List<CarInput>();
                    for (; moves[at].After >= 0; at = moves[at].After) gestures.Add(moves[at].Input);
                    gestures.Reverse();
                    escape = gestures.ToArray();
                    // Les gestes commencent au pas suivant.
                    escapeAt = now + Drive.StepMilliseconds;
                    return true;
                }
                for (int gear = 1; gear >= -1; gear -= 2)
                    foreach (sbyte wheel in BackWheels)
                    {
                        var next = new Move { Car = move.Car, Input = new CarInput { Pedals = (sbyte)(gear * 100), Wheel = wheel }, After = at, Cost = move.Cost + 1f };
                        if (at > 0 && next.Input.Pedals != move.Input.Pedals) next.Cost += TurnBackCost;
                        for (int step = 0; step < MoveSteps; step++)
                            if (Drive.Advance(ref next.Car, next.Input, model, roads, false) > Touch) next.Cost += RubCost;
                        if (!seen.Add(PlaceOf(next.Car)) || roads.ExitAt(next.Car.X, next.Car.Y) != null) continue;
                        float hope = StreetMap.Distance(next.Car.Place, goal) * 1.2f + Math.Abs(Drive.Between(next.Car.Heading, axis)) / 45f;
                        queue.Add((long)((next.Cost + hope) * 1000f) << RankBits | (uint)moves.Count);
                        moves.Add(next);
                    }
            }
            return false;
        }

        /// <summary>Ce qui vient sur son chemin, tous les mètres : là où elle passera.</summary>
        public List<CarState> Coming(int meters)
        {
            var places = new List<CarState>();
            for (int at = index; at < Math.Min(path.Length - 1, index + meters); at++)
                places.Add(new CarState { X = path[at].X, Y = path[at].Y, Heading = Along(at, 0f) });
            return places;
        }

        /// <summary>Recule et se range là où l'autre pourra passer. Faux s'il n'y a pas la place.</summary>
        /// <param name="coming">Là où passera l'autre voiture.</param>
        /// <param name="isFree">Vrai si aucune autre voiture n'est à cette place.</param>
        public bool GiveWay(CarState car, CarModel model, Roads roads, long now, List<CarState> coming, CarModel other, Func<CarState, bool> isFree)
        {
            const int most = 1500;
            const float spare = 0.3f, wheelCost = 0.1f;
            car.Speed = 0f;
            var moves = new List<Move> { new Move { Car = car, After = -1 } };
            var queue = new SortedSet<long> { 0 };
            var seen = new HashSet<long>();
            for (int looked = 0; looked < most && queue.Count > 0; looked++)
            {
                long best = queue.Min;
                queue.Remove(best);
                int at = (int)(best & RankMask);
                Move move = moves[at];
                if (at > 0 && !coming.Exists(place => Drive.Touch(move.Car, model, place, other, spare)))
                {
                    var gestures = new List<CarInput>();
                    for (; moves[at].After >= 0; at = moves[at].After) gestures.Add(moves[at].Input);
                    gestures.Reverse();
                    aside = gestures.ToArray();
                    asideAt = now;
                    escape = null;
                    backUntil = 0;
                    return true;
                }
                for (int gear = -1; gear <= 1; gear += 2)
                    foreach (sbyte wheel in BackWheels)
                    {
                        var next = new Move { Car = move.Car, Input = new CarInput { Pedals = (sbyte)(gear * 100), Wheel = wheel }, After = at, Cost = move.Cost + 1f + (wheel == 0 ? 0f : wheelCost) };
                        if (at > 0 && next.Input.Pedals != move.Input.Pedals) next.Cost += TurnBackCost;
                        bool isClear = true;
                        for (int step = 0; step < MoveSteps && isClear; step++)
                            isClear = Drive.Advance(ref next.Car, next.Input, model, roads, false) <= Touch && isFree(next.Car);
                        if (!isClear || !seen.Add(PlaceOf(next.Car)) || roads.ExitAt(next.Car.X, next.Car.Y) != null) continue;
                        queue.Add((long)(next.Cost * 1000f) << RankBits | (uint)moves.Count);
                        moves.Add(next);
                    }
            }
            return false;
        }

        /// <summary>L'autre est passée : elle reprend son chemin là où elle se trouve.</summary>
        public void Resume(CarState car, long now)
        {
            aside = null;
            int nearest = index;
            for (int at = Math.Max(0, index - PathAhead * 2); at < Math.Min(path.Length, index + PathBehind); at++)
                if (StreetMap.Distance(path[at], car.Place) < StreetMap.Distance(path[nearest], car.Place)) nearest = at;
            index = nearest;
            movedAt = queuedAt = now;
        }

        /// <summary>Deux gestes qui mènent presque au même endroit, dans le même sens, ne comptent qu'une fois.</summary>
        static long PlaceOf(CarState car) =>
            (((long)Math.Round(car.X * 2f) + 100L) * 10000L + (long)Math.Round(car.Y * 2f) + 100L) * 100L + (long)Math.Round(car.Heading / 15f) % 24L * 2L + (car.Speed < 0f ? 1L : 0L);

        /// <summary>Vrai si la voiture est revenue sur son chemin et peut le suivre un moment sans rien toucher.</summary>
        bool Rejoins(CarState car, int first, int last, CarModel model, Roads roads, out int at)
        {
            for (at = last; at >= first; at--)
            {
                if (car.Speed < 0f || StreetMap.Distance(path[at], car.Place) >= BackOnPathMeters || Math.Abs(Drive.Between(car.Heading, Along(at, car.Heading))) >= BackOnPathDegrees) continue;
                MapPoint aim = path[Math.Min(path.Length - 1, at + PathBehind)];
                CarState end = car;
                for (int step = 0; step < LookSteps; step++)
                {
                    float gap = Drive.Between(end.Heading, Heading(end.Place, aim, end.Heading));
                    if (Drive.Advance(ref end, new CarInput { Pedals = 100, Wheel = (sbyte)Math.Max(-100f, Math.Min(100f, gap * 3f)) }, model, roads, false) > Touch) return false;
                }
                return true;
            }
            return false;
        }

        /// <summary>Le sens du chemin à cet endroit.</summary>
        float Along(int at, float otherwise) => Heading(path[at], path[at + 1], otherwise);

        /// <summary>Joue un geste d'avance. Renvoie le nombre de pas avant un choc, ou tous.</summary>
        static int Try(CarState car, CarInput input, CarModel model, Roads roads, int steps, out CarState end)
        {
            end = car;
            for (int step = 0; step < steps; step++)
                if (Drive.Advance(ref end, input, model, roads, false) > Touch) return step;
            return steps;
        }

        /// <summary>Repart deux mètres plus loin, dans l'axe du chemin.</summary>
        void Unstick(ref CarState car, CarModel model, Roads roads)
        {
            index = Math.Min(path.Length - 1, index + 2);
            float heading = index + 1 < path.Length ? Heading(path[index], path[index + 1], car.Heading) : car.Heading;
            var moved = new CarState { X = path[index].X, Y = path[index].Y };
            foreach (float axis in new[] { heading, (float)Math.Round(heading / 90f) * 90f, car.Heading, 0f, 90f })
            {
                moved.Heading = Drive.Turn(axis, 0f);
                if (!roads.IsClear(moved, model.HalfWidth, model.HalfLength)) continue;
                car = moved;
                return;
            }
        }

        /// <summary>Freine, sans repartir en arrière.</summary>
        public static CarInput Brake(CarState car) => new CarInput { Pedals = (sbyte)(car.Speed > 0.4f ? -100 : 0) };

        /// <summary>Le point du chemin où il en est, tant de mètres plus loin.</summary>
        MapPoint Ahead(int meters) => path[Math.Min(path.Length - 1, index + meters)];

        internal static float Heading(MapPoint from, MapPoint to, float otherwise) =>
            from.X == to.X && from.Y == to.Y ? otherwise : (float)(Math.Atan2(to.X - from.X, to.Y - from.Y) * 180.0 / Math.PI);
    }
}
