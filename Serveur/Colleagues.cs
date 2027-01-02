using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;

namespace SimsBabi.Server
{
    /// <summary>
    /// Les collègues, dans les lieux de travail : en tenue, chacun à une tâche du métier, puis à une autre. Le décor a les siens, assis à leur bureau (WorkPlans).
    /// Ils laissent toujours la place au joueur qui vient faire la sienne.
    /// </summary>
    public sealed partial class GameServer
    {
        const int FewestColleagues = 3, MostColleagues = 7;

        /// <summary>Assez loin d'une tâche pour ne pas gêner celui qui la fait.</summary>
        const float ElbowMeters = 1.4f;

        static StreetPlace[] WorkSpots(StreetMap plan) => plan.Places.Where(place => place.Use == PlaceUse.WorkTask && place.Task != null).ToArray();

        /// <summary>Un collègue pour trois tâches environ, à la première arrivée d'un joueur.</summary>
        void HireColleagues(Instance instance, StreetMap plan, Workplace place)
        {
            StreetPlace[] spots = WorkSpots(plan);
            if (spots.Length == 0 || place.IsVenue) return;
            List<Job> jobs = Job.All.Where(job => Workplace.Of(job) == place).ToList();
            int count = Math.Clamp(spots.Length / 3, FewestColleagues, MostColleagues);
            for (int number = 1; number <= count; number++)
            {
                StreetPlace spot = spots[(number - 1) * spots.Length / count];
                Job job = JobAt(spot, jobs, number);
                Neighbour person = Citizens.Person("hab-" + (NewSeed() & 0xFFFFF));
                bool isMan = !person.IsWoman;
                instance.Clerks.Add(new RemotePlayer
                {
                    Id = RemotePlayer.ClerkPrefix + number, Name = person.Name, Walk = Walk.Standing(spot.Entrance, Now), Doing = spot.Task.Number, Uniform = Workplace.UniformOf(job),
                    Look = new PlayerLook
                    {
                        Sex = (byte)(isMan ? 1 : 0), Skin = (byte)(1 + number % 3), Hair = (byte)(1 + number), Top = (byte)(isMan ? number % 2 : 1), TopColor = (byte)(number % 5), Bottom = 1, BottomColor = (byte)(number % 3),
                        Shoes = 1, ShoesColor = 1, Height = (byte)((isMan ? 171 : 160) + number % 4 * 3), Weight = (byte)((isMan ? 68 : 57) + number % 3 * 5)
                    }
                });
            }
        }

        /// <summary>Un métier qui fait cette tâche ici ; n'importe lequel du lieu si aucun ne la cite.</summary>
        static Job JobAt(StreetPlace spot, List<Job> jobs, int number)
        {
            List<Job> able = jobs.Where(job => spot.Task.IsFor(job)).ToList();
            if (able.Count == 0) able = jobs;
            return able.Count == 0 ? null : able[number % able.Count];
        }

        void TickColleagues(long now)
        {
            foreach (District district in districts.Values)
            {
                if (Workplace.Inside(district.Commune.Id) == null) continue;
                foreach (Instance instance in district.Instances)
                    if (instance.Players.Count > 0 && instance.Clerks.Count > 0) MoveColleague(instance, StreetMap.Of(district.Commune.Id), now);
            }
        }

        /// <summary>De temps en temps, l'un d'eux change de tâche ; tout de suite, s'il tient la place d'un joueur.</summary>
        void MoveColleague(Instance instance, StreetMap plan, long now)
        {
            StreetPlace[] spots = WorkSpots(plan);
            // Les places des joueurs : là où ils sont, et là où leur mission les envoie.
            var taken = new List<MapPoint>();
            foreach (Player player in instance.Players)
            {
                player.Walk.At(now, out MapPoint here, out _);
                taken.Add(here);
                if (player.HasPost && player.Task != null) taken.AddRange(spots.Where(spot => spot.Task == player.Task).Select(spot => spot.Entrance));
            }
            bool IsTaken(MapPoint spot) => taken.Exists(other => StreetMap.Distance(other, spot) < ElbowMeters);
            RemotePlayer mover = instance.Clerks.Find(clerk => IsTaken(clerk.Walk.End));
            if (mover == null)
            {
                if (now < instance.NextClerk) return;
                mover = instance.Clerks[dice.Next(instance.Clerks.Count)];
            }
            // Il finit d'abord d'arriver.
            if (mover.Walk.At(now, out MapPoint from, out _)) return;
            StreetPlace[] free = spots.Where(spot => !IsTaken(spot.Entrance) && !instance.Clerks.Exists(clerk => StreetMap.Distance(clerk.Walk.End, spot.Entrance) < ElbowMeters)).ToArray();
            instance.NextClerk = now + 7000 + dice.Next(8000);
            if (free.Length == 0) return;
            StreetPlace goal = free[dice.Next(free.Length)];
            MapPoint[] path = plan.FindPath(from, goal.Entrance);
            if (path == null || path.Length > byte.MaxValue) return;
            mover.Walk = new Walk(path, now);
            mover.Doing = goal.Task.Number;
            SendAll(instance, Here(mover));
        }
    }
}
