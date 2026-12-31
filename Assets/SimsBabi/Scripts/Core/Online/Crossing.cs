using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    public enum LightColor : byte { Green, Orange, Red }

    /// <summary>
    /// Un carrefour à feux. Leur couleur ne dépend que de l'heure du serveur : tous les téléphones voient la même, sans rien s'envoyer.
    /// </summary>
    public sealed class Crossing
    {
        const long GreenMilliseconds = 9000, OrangeMilliseconds = 2000, ShiftMilliseconds = 3000, LateMilliseconds = 1000;
        const long HalfTurn = GreenMilliseconds + OrangeMilliseconds;
        const float TwinMeters = 21f;
        const float MinWidth = 2f, MaxWidth = 12f, MinArm = 8f, Touching = 0.5f;

        /// <summary>On s'arrête un peu avant le carrefour, là où est la ligne.</summary>
        public const float LineMeters = 1.2f;
        /// <summary>Le modèle d'un passage piéton, et ce qu'on laisse entre lui et la ligne d'arrêt.</summary>
        public const string Zebra = "passage_pieton";
        const float ZebraGap = 0.6f, ZebraReach = 6f;

        const float MaxTilt = 35f, LookMeters = 40f, SeenMeters = 28f, ComfortableBrake = 3f, CreepSpeed = 1f, NoseMeters = 4f, BesideMeters = 2f;

        static readonly ConcurrentDictionary<string, List<Crossing>> Known = new ConcurrentDictionary<string, List<Crossing>>();

        /// <summary>Le carré commun aux deux routes.</summary>
        public float MinX { get; private set; }
        public float MinY { get; private set; }
        public float MaxX { get; private set; }
        public float MaxY { get; private set; }
        bool[] arms;
        readonly float[] lines = { LineMeters, LineMeters, LineMeters, LineMeters };
        long shift;

        public static IReadOnlyList<Crossing> Of(string communeId) => Known.GetOrAdd(communeId, id => Find(StreetMap.Of(id)));

        /// <summary>Vrai si une route arrive de ce côté.</summary>
        public bool HasArm(Side side) => arms[(int)side];

        /// <summary>Mètres entre le carrefour et la ligne d'arrêt de ce côté.</summary>
        public float LineBefore(Side side) => lines[(int)side];

        /// <param name="isAlongX">Pour ceux qui roulent vers l'est ou l'ouest.</param>
        public LightColor LightFor(bool isAlongX, long now)
        {
            long moment = ((now + shift) % (2 * HalfTurn) + (isAlongX ? 0 : HalfTurn)) % (2 * HalfTurn);
            return moment < GreenMilliseconds ? LightColor.Green : moment < HalfTurn ? LightColor.Orange : LightColor.Red;
        }

        static bool IsAlongX(float heading) => (int)Math.Round(heading / 90f) % 2 != 0;

        /// <param name="beside">Mètres acceptés à côté de la chaussée : une voiture qui finit de tourner voit déjà le feu.</param>
        /// <summary>Mètres entre l'avant de la voiture et la ligne, négatifs une fois passée ; faux si elle ne va pas vers ce carrefour.</summary>
        bool TryMeasure(CarState car, float halfLength, out float meters, out float lineMeters, float beside = 0f)
        {
            meters = lineMeters = 0f;
            float axis = (float)Math.Round(car.Heading / 90f) * 90f;
            if (Math.Abs(Drive.Between(car.Heading, axis)) > MaxTilt) return false;
            MapPoint ahead = CarState.Direction(axis);
            bool isAlongX = IsAlongX(axis);
            if (isAlongX ? car.Y < MinY - beside || car.Y > MaxY + beside : car.X < MinX - beside || car.X > MaxX + beside) return false;
            float line = isAlongX ? ahead.X > 0f ? MinX - car.X : car.X - MaxX : ahead.Y > 0f ? MinY - car.Y : car.Y - MaxY;
            lineMeters = LineBefore(isAlongX ? ahead.X > 0f ? Side.West : Side.East : ahead.Y > 0f ? Side.South : Side.North);
            meters = line - lineMeters - halfLength;
            return true;
        }

        /// <summary>La place qu'il reste avant un feu qui n'est pas vert, ou l'infini.</summary>
        public static float RoomBefore(string communeId, CarState car, CarModel model, long now)
        {
            float room = float.PositiveInfinity;
            foreach (Crossing crossing in Of(communeId))
            {
                if (!crossing.TryMeasure(car, model.HalfLength, out float meters, out float line, BesideMeters) || meters < -line || meters > LookMeters) continue;
                LightColor light = crossing.LightFor(IsAlongX(car.Heading), now);
                // À l'orange, on passe si l'on est trop près pour s'arrêter en douceur.
                if (light == LightColor.Green || light == LightColor.Orange && car.Speed * car.Speed / (2f * ComfortableBrake) > meters) continue;
                room = Math.Min(room, Math.Max(0f, meters));
            }
            return room;
        }

        /// <summary>La couleur du prochain feu, s'il est assez près pour que ça compte.</summary>
        public static bool TryLightAhead(string communeId, CarState car, CarModel model, long now, out LightColor light)
        {
            light = LightColor.Green;
            float nearest = SeenMeters;
            foreach (Crossing crossing in Of(communeId))
            {
                if (!crossing.TryMeasure(car, model.HalfLength, out float meters, out float line) || meters < -line || meters >= nearest) continue;
                nearest = meters;
                light = crossing.LightFor(IsAlongX(car.Heading), now);
            }
            return nearest < SeenMeters;
        }

        /// <summary>Vrai si la voiture vient de franchir la ligne d'un feu rouge.</summary>
        /// <param name="isCreeping">Le nez a dépassé au pas : ce n'est pas griller un feu tant que l'on ne repart pas au rouge. À garder d'un pas à l'autre.</param>
        public static bool IsRunningRed(string communeId, CarState before, CarState after, CarModel model, long now, ref bool isCreeping)
        {
            if (isCreeping && after.Speed < 0f) isCreeping = false;
            if (isCreeping)
            {
                bool isRed = TryNose(communeId, after, model, now);
                if (isRed && after.Speed <= CreepSpeed) return false;
                isCreeping = false;
                if (isRed) return true;
            }
            if (!IsCrossingRed(communeId, before, after, model, now)) return false;
            isCreeping = after.Speed <= CreepSpeed;
            return !isCreeping;
        }

        /// <summary>Le nez est encore à l'entrée du carrefour, feu rouge.</summary>
        static bool TryNose(string communeId, CarState car, CarModel model, long now)
        {
            foreach (Crossing crossing in Of(communeId))
                if (crossing.TryMeasure(car, model.HalfLength, out float left, out float line) && left <= 0f && left > -line - NoseMeters && crossing.LightFor(IsAlongX(car.Heading), now) == LightColor.Red) return true;
            return false;
        }

        static bool IsCrossingRed(string communeId, CarState before, CarState after, CarModel model, long now)
        {
            foreach (Crossing crossing in Of(communeId))
                if (crossing.TryMeasure(before, model.HalfLength, out float was, out float line) && crossing.TryMeasure(after, model.HalfLength, out float left, out _)
                    && was > -line && left <= -line && crossing.LightFor(IsAlongX(after.Heading), now) == LightColor.Red
                    // Engagé à l'orange, on a une seconde pour finir de passer.
                    && crossing.LightFor(IsAlongX(after.Heading), now - LateMilliseconds) == LightColor.Red) return true;
            return false;
        }

        /// <summary>Là où deux routes se croisent, avec au moins trois côtés assez longs. Un rond-point n'a pas de feux.</summary>
        static List<Crossing> Find(StreetMap street)
        {
            var found = new List<Crossing>();
            var roads = new List<StreetZone>();
            foreach (StreetZone zone in street.Zones)
                if (zone.Ground == Ground.Tarmac && !zone.IsRound) roads.Add(zone);
            foreach (StreetZone across in roads)
                foreach (StreetZone up in roads)
                {
                    if (across.MaxX - across.MinX < across.MaxY - across.MinY || up.MaxY - up.MinY <= up.MaxX - up.MinX) continue;
                    var crossing = new Crossing { MinX = Math.Max(across.MinX, up.MinX), MaxX = Math.Min(across.MaxX, up.MaxX), MinY = across.MinY, MaxY = across.MaxY };
                    // Une aire de péage ou un parking n'est pas une rue.
                    if (crossing.MaxX - crossing.MinX < MinWidth || up.MaxX - up.MinX > MaxWidth || up.MinY > across.MaxY + Touching || up.MaxY < across.MinY - Touching) continue;
                    if (IsRoundabout(street, crossing)) continue;
                    crossing.arms = new[] { crossing.MinX - across.MinX > MinArm, across.MaxX - crossing.MaxX > MinArm, crossing.MinY - up.MinY > MinArm, up.MaxY - crossing.MaxY > MinArm };
                    if (Array.FindAll(crossing.arms, arm => arm).Length < 3) continue;
                    // Décalés l'un après l'autre, comme une petite onde verte.
                    crossing.shift = found.Count * ShiftMilliseconds;
                    // Les deux chaussées d'un boulevard passent au vert ensemble.
                    Crossing twin = found.Find(other => Math.Abs(other.MinX - crossing.MinX) + Math.Abs(other.MinY - crossing.MinY) < TwinMeters);
                    if (twin != null) crossing.shift = twin.shift;
                    crossing.StopBeforeZebras(street);
                    found.Add(crossing);
                }
            return found;
        }

        /// <summary>Les lignes d'arrêt reculent avant les passages piétons.</summary>
        void StopBeforeZebras(StreetMap street)
        {
            foreach (StreetProp prop in street.Props)
            {
                if (prop.Model != Zebra) continue;
                float half = prop.Size.X / 2f;
                bool isOnRoadX = prop.Y > MinY && prop.Y < MaxY, isOnRoadY = prop.X > MinX && prop.X < MaxX;
                PullBack(Side.West, isOnRoadX, MinX - prop.X, half);
                PullBack(Side.East, isOnRoadX, prop.X - MaxX, half);
                PullBack(Side.South, isOnRoadY, MinY - prop.Y, half);
                PullBack(Side.North, isOnRoadY, prop.Y - MaxY, half);
            }
        }

        void PullBack(Side side, bool isOnRoad, float distance, float half)
        {
            if (isOnRoad && distance > 0f && distance < ZebraReach) lines[(int)side] = Math.Max(lines[(int)side], distance + half + ZebraGap);
        }

        static bool IsRoundabout(StreetMap street, Crossing crossing)
        {
            foreach (StreetZone zone in street.Zones)
                if (zone.IsRound && zone.Ground == Ground.Tarmac && zone.Contains((crossing.MinX + crossing.MaxX) / 2f, (crossing.MinY + crossing.MaxY) / 2f)) return true;
            foreach (StreetProp prop in street.Props)
                if ((prop.Model == "rond_point" || prop.Model == "giratoire") && prop.X > crossing.MinX && prop.X < crossing.MaxX && prop.Y > crossing.MinY && prop.Y < crossing.MaxY) return true;
            return false;
        }
    }
}
