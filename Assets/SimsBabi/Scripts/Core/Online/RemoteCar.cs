using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Une voiture de la rue, vue par un téléphone. Celles des autres se montrent avec un léger retard,
    /// ce qui les garde fluides quand le réseau hésite. Celle que l'on conduit avance tout de suite.
    /// </summary>
    public sealed class RemoteCar
    {
        const long DelayMilliseconds = 350;
        const int StepsPerPacket = 4, MaxWaitingSteps = 60;
        const float MaxBeyond = 14f;

        struct Snapshot
        {
            public long Time;
            public CarState State;
        }

        struct Step
        {
            public int Number;
            public CarInput Input;

            /// <summary>Quelqu'un était devant : sans cela, refaire le geste relancerait la voiture, et elle sauterait à chaque piéton.</summary>
            public bool IsHeld;
        }

        /// <summary>L'écart avec le serveur se fond en un clin d'œil au lieu de sauter.</summary>
        const float MeltMilliseconds = 160f;
        float asideX, asideY, asideHeading;
        long asideAt;

        float Aside(double now) => (float)Math.Exp(-Math.Max(0.0, now - asideAt) / MeltMilliseconds);

        readonly List<Snapshot> snapshots = new List<Snapshot>();
        readonly List<Step> waiting = new List<Step>();
        readonly List<Step> unsent = new List<Step>();
        CarState mine, before;

        /// <summary>Le braquage que le serveur connaît.</summary>
        float toldWheel;
        int lastStep;
        long nextStepAt;

        /// <summary>Identifiant du propriétaire, et son prénom, vide s'il est bloqué.</summary>
        public string Id, OwnerName;
        public CarModel Model;
        public byte Color;
        public bool IsLent;

        /// <summary>Son propriétaire se sert dans le coffre.</summary>
        public bool IsTrunkOpen;

        /// <summary>La sirène d'une voiture de police voyage dans sa couleur : elle est toujours blanche.</summary>
        public const byte SirenOff = 0, SirenOn = 1;
        public bool IsChasing => Model.IsPolice && Color == SirenOn;

        /// <summary>Vrai si le joueur de ce téléphone est au volant.</summary>
        public bool IsMine { get; private set; }

        /// <summary>Le serveur montre ou corrige la voiture.</summary>
        internal void Show(int step, long time, CarState state, StreetMap street, bool isReset, long now)
        {
            if (isReset) snapshots.Clear();
            if (snapshots.Count > 0 && time <= snapshots[snapshots.Count - 1].Time) time = snapshots[snapshots.Count - 1].Time + 1;
            snapshots.Add(new Snapshot { Time = time, State = state });
            if (snapshots.Count > 12) snapshots.RemoveAt(0);
            if (isReset)
            {
                waiting.Clear();
                unsent.Clear();
                lastStep = step;
                mine = before = state;
                asideX = asideY = asideHeading = 0f;
                return;
            }
            if (!IsMine) return;

            // On repart de la vérité du serveur, et on refait les gestes qu'il n'a pas encore vus.
            waiting.RemoveAll(old => old.Number <= step);
            CarState replayed = state;
            Roads roads = Roads.Of(street.CommuneId);
            foreach (Step old in waiting) Drive.Advance(ref replayed, old.Input, Model, roads, old.IsHeld);
            foreach (Step old in unsent) Drive.Advance(ref replayed, old.Input, Model, roads, old.IsHeld);
            // Un petit écart se rattrape sans à-coup ; un grand se corrige d'un coup.
            float gap = StreetMap.Distance(replayed.Place, mine.Place);
            if (gap < 0.05f) return;
            if (gap > 3f)
            {
                before = mine = replayed;
                asideX = asideY = asideHeading = 0f;
                return;
            }
            float left = Aside(now), moveX = replayed.X - mine.X, moveY = replayed.Y - mine.Y, turn = Drive.Between(mine.Heading, replayed.Heading);
            asideX = asideX * left - moveX;
            asideY = asideY * left - moveY;
            asideHeading = asideHeading * left - turn;
            asideAt = now;
            before.X += moveX;
            before.Y += moveY;
            before.Heading = Drive.Turn(before.Heading, turn);
            mine = replayed;
        }

        /// <summary>La même voiture, dans la rue d'avant : les gestes que le serveur n'a pas encore vus se refont dans celle-ci, sans arrêt ni saut.</summary>
        internal void Follow(RemoteCar old, int step, StreetMap street)
        {
            IsMine = true;
            lastStep = old.lastStep;
            nextStepAt = old.nextStepAt;
            toldWheel = old.toldWheel;
            waiting.AddRange(old.waiting.FindAll(later => later.Number > step));
            unsent.AddRange(old.unsent.FindAll(later => later.Number > step));
            Roads roads = Roads.Of(street.CommuneId);
            foreach (Step later in waiting) Replay(later, roads);
            foreach (Step later in unsent) Replay(later, roads);
        }

        void Replay(Step later, Roads roads)
        {
            before = mine;
            Drive.Advance(ref mine, later.Input, Model, roads, later.IsHeld);
        }

        internal void SetDriver(bool isMe)
        {
            if (IsMine == isMe) return;
            IsMine = isMe;
            nextStepAt = 0;
            asideX = asideY = asideHeading = 0f;
            if (snapshots.Count > 0) mine = before = snapshots[snapshots.Count - 1].State;
            waiting.Clear();
            unsent.Clear();
        }

        /// <summary>
        /// Fait avancer la voiture que l'on conduit, à chaque image.
        /// </summary>
        /// <param name="canRun">Faux en panne ou sans essence.</param>
        /// <returns>Le paquet à envoyer, ou null.</returns>
        internal PacketWriter Tick(long now, CarInput input, bool canRun, string communeId, IEnumerable<MapPoint> people, out float shock)
        {
            shock = 0f;
            if (nextStepAt == 0 || now - nextStepAt > 1000) nextStepAt = now;
            if (!canRun)
            {
                if (input.Pedals > 0 || mine.Speed <= 0f) input.Pedals = 0;
            }
            Roads roads = Roads.Of(communeId);
            while (nextStepAt <= now)
            {
                nextStepAt += Drive.StepMilliseconds;
                // Réseau coupé : la voiture s'arrête là où le serveur l'arrêtera aussi.
                if (waiting.Count >= MaxWaitingSteps) return null;
                before = mine;
                bool isHeld = Drive.IsBlockedBy(mine, Model, people, input.IsByHand);
                shock = Math.Max(shock, Drive.Advance(ref mine, input, Model, roads, isHeld));
                // Passé le bord du plan, on roule encore un peu sur la route d'en face, le temps que le serveur ouvre la rue suivante (voir Follow).
                if (!WoroWoro.Hold(ref mine, before, Model, roads) && roads.ExitAt(mine.X, mine.Y) is RoadExit exit && StreetMap.Distance(exit.Place, mine.Place) > MaxBeyond) mine.Speed = 0f;
                unsent.Add(new Step { Number = ++lastStep, Input = input, IsHeld = isHeld });
            }
            if (unsent.Count < StepsPerPacket) return null;
            // À l'arrêt et sans geste, rien à dire au serveur.
            // Le volant qui tourne à l'arrêt compte : le serveur doit partir du même braquage.
            bool isIdle = mine.Speed == 0f && mine.Wheel == toldWheel && unsent.TrueForAll(step => step.Input.Pedals == 0) && waiting.Count == 0;
            if (isIdle)
            {
                unsent.Clear();
                return null;
            }
            toldWheel = mine.Wheel;
            PacketWriter packet = new PacketWriter(ClientMessage.Drive).Add(unsent[0].Number).Add((byte)unsent.Count);
            int hands = 0, slides = 0;
            for (int i = 0; i < unsent.Count; i++)
            {
                packet.Add((byte)unsent[i].Input.Pedals).Add((byte)unsent[i].Input.Wheel);
                if (unsent[i].Input.IsByHand && i < 32) hands |= 1 << i;
                if (unsent[i].Input.IsSliding && i < 32) slides |= 1 << i;
            }
            packet.Add(hands).Add(slides);
            waiting.AddRange(unsent);
            unsent.Clear();
            return packet;
        }

        /// <summary>Où dessiner la voiture en ce moment.</summary>
        public CarState At(double now)
        {
            if (IsMine)
            {
                CarState here = Mix(before, mine, 1f - Math.Max(0f, Math.Min(1f, (float)((nextStepAt - now) / Drive.StepMilliseconds))));
                float left = Aside(now);
                here.X += asideX * left;
                here.Y += asideY * left;
                here.Heading = Drive.Turn(here.Heading, asideHeading * left);
                return here;
            }
            if (snapshots.Count == 0) return mine;
            double time = now - DelayMilliseconds;
            Snapshot last = snapshots[snapshots.Count - 1];
            if (time >= last.Time) return last.State;
            for (int i = snapshots.Count - 2; i >= 0; i--)
            {
                Snapshot from = snapshots[i], to = snapshots[i + 1];
                if (time < from.Time) continue;
                // Après un long arrêt, la voiture ne repart qu'au dernier moment.
                long start = Math.Max(from.Time, to.Time - 600);
                return time <= start ? from.State : Mix(from.State, to.State, (float)((time - start) / (to.Time - start)));
            }
            return snapshots[0].State;
        }

        static CarState Mix(CarState from, CarState to, float part) => new CarState
        {
            X = from.X + (to.X - from.X) * part, Y = from.Y + (to.Y - from.Y) * part,
            Heading = Drive.Turn(from.Heading, Drive.Between(from.Heading, to.Heading) * part),
            Speed = from.Speed + (to.Speed - from.Speed) * part, Wheel = from.Wheel + (to.Wheel - from.Wheel) * part, Slide = from.Slide + (to.Slide - from.Slide) * part
        };
    }
}
