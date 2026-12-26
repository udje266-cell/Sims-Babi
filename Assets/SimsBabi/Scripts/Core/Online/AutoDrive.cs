using System;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// La conduite automatique d'un joueur : elle tient le volant et les pédales à sa place, jusqu'à l'arrivée du GPS.
    /// Elle roule comme les chauffeurs du jeu, donc moins vite qu'un bon conducteur. Elle regarde un peu devant pour éviter
    /// les murs, et manœuvre en marche arrière quand la rue est trop étroite pour tourner.
    /// </summary>
    public sealed class AutoDrive
    {
        const long StillMilliseconds = 1500;
        /// <summary>Pas regardés d'avance : 0,7 seconde en avant, jusqu'à trois secondes pour choisir une marche arrière.</summary>
        const int LookSteps = 14, LeaveSteps = 30, BackSteps = 60, BackEvery = 8;
        const float Touch = 0.001f, SameSpotMeters = 8f;

        static readonly sbyte[] Wheels = { -100, -70, -40, -15, 0, 15, 40, 70, 100 };
        static readonly sbyte[] BackWheels = { -100, 0, 100 };

        Pilot pilot;
        long stillSince, backUntil;
        sbyte backWheel;
        int tries;
        MapPoint stuckAt;

        public bool HasPath => pilot != null;

        public void Follow(MapPoint[] path)
        {
            pilot = path != null && path.Length > 0 ? new Pilot(path) : null;
            stillSince = 0;
        }

        /// <summary>Oublie le chemin : la voiture freine et attend le suivant.</summary>
        public void Forget() => pilot = null;

        /// <summary>Arrivée au bout du chemin, ou presque et à l'arrêt.</summary>
        public bool IsDone(CarState car) => pilot != null && pilot.IsDone(car);

        /// <summary>Le geste du moment. Après une marche arrière, elle attend un nouveau chemin.</summary>
        /// <param name="isHeldUp">Quelqu'un traverse, ou la rue suivante s'ouvre : on attend sans manœuvrer.</param>
        public CarInput Next(CarState car, CarModel model, Roads roads, long now, bool isHeldUp)
        {
            if (now < backUntil) return new CarInput { Pedals = -100, Wheel = backWheel };
            if (backUntil > 0)
            {
                backUntil = 0;
                pilot = null;
            }
            if (pilot == null) return Brake(car);

            CarInput input = pilot.Next(car, model);
            if (pilot.IsDone(car)) return Brake(car);
            if (isHeldUp || stillSince == 0 || Math.Abs(car.Speed) > 0.2f) stillSince = now;
            else if (now - stillSince > StillMilliseconds)
            {
                stillSince = 0;
                PlanBack(car, model, roads, now);
            }
            return input.Pedals > 0 ? Avoid(car, input, model, roads) : input;
        }

        /// <summary>Change le coup de volant si le geste prévu mène dans un mur.</summary>
        CarInput Avoid(CarState car, CarInput input, CarModel model, Roads roads)
        {
            if (Try(car, input, model, roads, LookSteps, out _) == LookSteps) return input;
            MapPoint goal = pilot.Ahead(6);
            int longest = -1;
            float nearest = 0f;
            var best = input;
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
            if (longest < LookSteps && car.Speed >= 1.5f) best.Pedals = -60;
            return best;
        }

        /// <summary>Cherche la marche arrière après laquelle la voiture repartira le mieux vers son chemin.</summary>
        void PlanBack(CarState car, CarModel model, Roads roads, long now)
        {
            MapPoint goal = pilot.Ahead(5);
            float best = float.MinValue;
            int length = BackEvery * 2;
            // Coincée deux fois au même endroit : elle recule plus loin.
            tries = StreetMap.Distance(stuckAt, car.Place) < SameSpotMeters ? tries + 1 : 0;
            stuckAt = car.Place;
            backWheel = 0;
            foreach (sbyte wheel in BackWheels)
            {
                CarState back = car;
                for (int step = 1; step <= BackSteps; step++)
                {
                    if (Drive.Advance(ref back, new CarInput { Pedals = -100, Wheel = wheel }, model, roads, false) > Touch) break;
                    if (step % BackEvery != 0) continue;
                    float gap = Drive.Between(back.Heading, Pilot.Heading(back.Place, goal, back.Heading));
                    CarState start = back;
                    start.Speed = 0f;
                    var leave = new CarInput { Pedals = 100, Wheel = (sbyte)Math.Max(-100f, Math.Min(100f, gap * 3f)) };
                    float value = Try(start, leave, model, roads, LeaveSteps, out _) * 2f - Math.Abs(gap) * 0.6f - step * (0.2f - 0.4f * tries);
                    if (value <= best) continue;
                    best = value;
                    backWheel = wheel;
                    // Le temps de s'arrêter d'abord.
                    length = step + 4;
                }
            }
            backUntil = now + length * Drive.StepMilliseconds;
        }

        /// <summary>Joue un geste d'avance. Renvoie le nombre de pas avant un choc, ou tous.</summary>
        static int Try(CarState car, CarInput input, CarModel model, Roads roads, int steps, out CarState end)
        {
            end = car;
            for (int step = 0; step < steps; step++)
                if (Drive.Advance(ref end, input, model, roads, false) > Touch) return step;
            return steps;
        }

        static CarInput Brake(CarState car) => new CarInput { Pedals = (sbyte)(car.Speed > 0.4f ? -100 : 0) };
    }
}
