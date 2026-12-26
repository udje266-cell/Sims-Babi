using System;

namespace SimsBabi.Core.Online
{
    /// <summary>Un chauffeur qui suit un chemin avec les mêmes pédales et le même volant qu'un joueur : ceux du serveur, et la conduite automatique.</summary>
    public sealed class Pilot
    {
        const float CruiseSpeed = 8f, BendSpeed = 5f, TightSpeed = 3f, Braking = 3f;
        const float SteerDegrees = 12f, SharpDegrees = 20f, TightDegrees = 50f;
        const int StillSteps = 30, PatientSteps = 200;

        readonly MapPoint[] path;
        int index, still;

        public Pilot(MapPoint[] route) => path = route;

        /// <summary>Le point du chemin où il en est, tant de mètres plus loin.</summary>
        internal MapPoint Ahead(int meters) => path[Math.Min(path.Length - 1, index + meters)];

        /// <summary>Arrivé au bout du chemin, ou presque et à l'arrêt.</summary>
        public bool IsDone(CarState car) => index >= path.Length - 2 && Math.Abs(car.Speed) < 1.2f;

        /// <summary>Avance d'un pas.</summary>
        public void Advance(ref CarState car, CarModel model, Roads roads, bool mustBrake)
        {
            Drive.Advance(ref car, Next(car, model), model, roads, mustBrake);
            still = Math.Abs(car.Speed) < 0.2f ? still + 1 : 0;
            // Coincé contre un trottoir, ou quelqu'un reste planté devant : il finit par passer.
            if (still < (mustBrake ? PatientSteps : StillSteps)) return;
            still = 0;
            Unstick(ref car, model, roads);
        }

        internal CarInput Next(CarState car, CarModel model)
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
            float wanted = bend < SharpDegrees ? CruiseSpeed : bend < TightDegrees ? BendSpeed : TightSpeed;
            if (Math.Abs(gap) > SteerDegrees) wanted = Math.Min(wanted, Math.Abs(gap) < SharpDegrees ? BendSpeed : TightSpeed);
            wanted = Math.Min(wanted, (float)Math.Sqrt(2f * Braking * Math.Max(0f, path.Length - 1.5f - index)) + 0.3f);
            return new CarInput { Pedals = (sbyte)(speed < wanted - 0.3f ? 100 : speed > wanted + 0.7f ? -60 : 0), Wheel = wheel };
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

        internal static float Heading(MapPoint from, MapPoint to, float otherwise) =>
            from.X == to.X && from.Y == to.Y ? otherwise : (float)(Math.Atan2(to.X - from.X, to.Y - from.Y) * 180.0 / Math.PI);
    }
}
