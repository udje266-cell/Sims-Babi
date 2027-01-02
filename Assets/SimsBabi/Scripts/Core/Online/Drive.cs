using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Position d'une voiture. Le cap est en degrés : 0 vers le nord du plan (+Y), 90 vers l'est (+X).</summary>
    public struct CarState
    {
        public float X, Y, Heading;

        /// <summary>En mètres par seconde ; négative en marche arrière.</summary>
        public float Speed;

        /// <summary>Où en sont les roues de devant, de -100 à 100 : elles suivent le volant avec un petit temps.</summary>
        public float Wheel;

        /// <summary>En dérapage, l'écart en degrés entre la route suivie et le nez de la voiture. Toujours 0 sans frein à main.</summary>
        public float Slide;

        public MapPoint Place => new MapPoint(X, Y);

        public static MapPoint Direction(float heading)
        {
            double radians = heading * Math.PI / 180.0;
            return new MapPoint((float)Math.Sin(radians), (float)Math.Cos(radians));
        }
    }

    /// <summary>Position des mains et des pieds du conducteur, de -100 à 100.</summary>
    public struct CarInput
    {
        /// <summary>Positif pour accélérer, négatif pour freiner puis reculer.</summary>
        public sbyte Pedals;

        /// <summary>Négatif à gauche, positif à droite.</summary>
        public sbyte Wheel;

        /// <summary>Un joueur tient le volant : une voiture plus vive, qui pardonne. Les pilotes du jeu et la conduite automatique gardent le modèle calme, celui de leurs manœuvres.</summary>
        public bool IsByHand;

        /// <summary>Le frein à main : l'arrière décroche, et la voiture tourne sur place en glissant.</summary>
        public bool IsSliding;
    }

    /// <summary>
    /// La conduite, par petits pas égaux. Le téléphone et le serveur font le même calcul avec les mêmes commandes :
    /// la voiture répond tout de suite au doigt, et le serveur garde le dernier mot.
    /// </summary>
    public static class Drive
    {
        public const int StepMilliseconds = 50;
        const float StepSeconds = StepMilliseconds / 1000f;

        const float Brake = 9f, EmergencyBrake = 14f, Coasting = 1.6f, ReverseSpeed = 3.5f, OffRoadSpeed = 4f, DirtSpeed = 6f;
        const float WheelBase = 2.5f, MaxWheelAngle = 34f, CalmWheelAngle = 9f;
        const float RubbingLoss = 0.8f;

        /// <summary>Course du volant en un pas : tourner à fond prend un cinquième de seconde, revenir au milieu un peu moins.</summary>
        const float TurnStep = 25f, BackStep = 34f;

        /// <summary>Ce que les pneus tiennent dans un virage, en mètres par seconde carrée. Au-delà, la voiture élargit.</summary>
        const float TarmacGrip = 7.5f, DirtGrip = 5f, SoftGrip = 4f;

        // Au volant, à la main.
        const float HandTop = 1.3f, HandPush = 1.7f, HandBrake = 13f, HandBack = 5.5f, HandSoftBrake = 4f, HandWheelAngle = 36f, HandCalmAngle = 11f, HandTurnStep = 32f, HandBackStep = 45f;
        const float HandPaving = 9f, HandDirt = 11f, HandSoil = 7f, HandPersonSide = 0.35f, HandRubbing = 0.93f;

        /// <summary>Le dérapage, en degrés et en degrés par seconde.</summary>
        const float SlideFrom = 3f, MostSlide = 50f, SlideTurn = 160f, SlideShare = 0.8f, SlideBack = 20f, GripBack = 100f, SlideBrake = 4.5f, SlideLoss = 6f;

        /// <summary>Contre un mur, le nez de la voiture s'écarte tout seul de ces angles : on longe au lieu de s'arrêter.</summary>
        static readonly float[] Nudges = { 3f, -3f, 6f, -6f, 10f, -10f, 15f, -15f };

        /// <summary>Écart de part et d'autre de la voiture où un piéton la fait freiner.</summary>
        const float PersonSide = 0.7f, PersonAhead = 1.2f, SameWayDegrees = 50f, BumperMeters = 0.8f;

        /// <summary>Avance d'un pas.</summary>
        /// <param name="mustBrake">Quelqu'un est devant : la voiture s'arrête seule.</param>
        /// <returns>Vitesse du choc contre un obstacle, ou 0.</returns>
        public static float Advance(ref CarState car, CarInput input, CarModel model, Roads roads, bool mustBrake)
        {
            float pedals = Math.Max(-1f, Math.Min(1f, input.Pedals / 100f));
            float asked = Math.Max(-100f, Math.Min(100f, input.Wheel));
            bool isBack = Math.Abs(asked) < Math.Abs(car.Wheel) || asked * car.Wheel < 0f;
            bool isByHand = input.IsByHand;
            float most = isByHand ? isBack ? HandBackStep : HandTurnStep : isBack ? BackStep : TurnStep;
            car.Wheel += Math.Max(-most, Math.Min(most, asked - car.Wheel));
            float wheel = car.Wheel / 100f;
            bool isSliding = isByHand && input.IsSliding && Math.Abs(car.Speed) > SlideFrom;
            car.Speed = isByHand ? HandSpeed(car, input.IsSliding ? Math.Min(0f, pedals) : pedals, model, roads, mustBrake) : NextSpeed(car, pedals, model, roads, mustBrake);
            if (isByHand && input.IsSliding) car.Speed -= Math.Sign(car.Speed) * Math.Min(Math.Abs(car.Speed), SlideBrake * StepSeconds);
            if (Math.Abs(car.Speed) < 0.01f)
            {
                car.Slide = 0f;
                return 0f;
            }

            float angle = wheel * WheelAngle(car.Speed, model, isByHand), held = HeldAngle(car, roads, isByHand);
            // À la main, demander plus que les pneus ne tiennent fait glisser un peu, comme dans un jeu de course.
            float beyond = isByHand ? Math.Min(0.4f, Math.Max(0f, Math.Abs(angle) / held - 1f)) : 0f;
            angle = isSliding ? angle * 1.3f : Math.Max(-held, Math.Min(held, angle));
            float turn = (float)(car.Speed / WheelBase * Math.Tan(angle * Math.PI / 180.0) * 180.0 / Math.PI) * StepSeconds;
            if (isSliding) turn = Math.Max(-SlideTurn * StepSeconds, Math.Min(SlideTurn * StepSeconds, turn));
            CarState next = car;
            next.Heading = Turn(car.Heading, turn);
            if (isByHand)
            {
                float slide = car.Slide - turn * (isSliding ? SlideShare : beyond), back = (isSliding ? SlideBack : GripBack) * StepSeconds;
                slide = Math.Max(-MostSlide, Math.Min(MostSlide, slide));
                next.Slide = Math.Abs(car.Speed) < 1f ? 0f : Math.Sign(slide) * Math.Max(0f, Math.Abs(slide) - back);
                next.Speed -= Math.Sign(next.Speed) * Math.Min(Math.Abs(next.Speed), (float)Math.Abs(Math.Sin(next.Slide * Math.PI / 180.0)) * SlideLoss * StepSeconds);
            }
            else next.Slide = 0f;
            MapPoint ahead = CarState.Direction(next.Heading + next.Slide);
            float moveX = ahead.X * car.Speed * StepSeconds, moveY = ahead.Y * car.Speed * StepSeconds;
            next.X += moveX;
            next.Y += moveY;
            if (Fits(next, model, roads))
            {
                car = next;
                return 0f;
            }

            float shock = Math.Abs(car.Speed);
            if (isByHand)
                foreach (float nudge in Nudges)
                {
                    CarState aside = car;
                    aside.Heading = Turn(next.Heading, nudge);
                    aside.Slide = 0f;
                    MapPoint way = CarState.Direction(aside.Heading);
                    aside.X += way.X * car.Speed * StepSeconds;
                    aside.Y += way.Y * car.Speed * StepSeconds;
                    if (!Fits(aside, model, roads)) continue;
                    aside.Speed *= 1f - 0.006f * Math.Abs(nudge);
                    car = aside;
                    return 0f;
                }

            // Contre un obstacle, on glisse le long plutôt que de rester collé.
            foreach (bool alongX in Math.Abs(moveX) >= Math.Abs(moveY) ? new[] { true, false } : new[] { false, true })
                foreach (float heading in new[] { next.Heading, car.Heading })
                {
                    CarState slide = car;
                    slide.Slide = 0f;
                    slide.Heading = heading;
                    if (alongX) slide.X += moveX;
                    else slide.Y += moveY;
                    float kept = Math.Abs(alongX ? moveX : moveY) / (Math.Abs(moveX) + Math.Abs(moveY));
                    if (kept < 0.3f || !Fits(slide, model, roads)) continue;
                    slide.Speed *= isByHand ? HandRubbing : RubbingLoss;
                    car = slide;
                    return shock * (1f - kept);
                }
            // De face, à la main, elle rebondit un peu : le nez ne reste pas dans le mur.
            car.Slide = 0f;
            car.Speed = isByHand && shock > 2f ? -Math.Sign(car.Speed) * Math.Min(1.5f, shock * 0.2f) : 0f;
            return shock;
        }

        /// <summary>L'allure quand un joueur tient les pédales : des départs francs, des freins qui mordent, et un frein moteur qui se sent.</summary>
        static float HandSpeed(CarState car, float pedals, CarModel model, Roads roads, bool mustBrake)
        {
            float speed = car.Speed;
            if (mustBrake && speed > 0f) return Math.Max(0f, speed - EmergencyBrake * StepSeconds);
            if (mustBrake && pedals > 0f) pedals = 0f;
            Ground ground = roads.GroundAt(car.X, car.Y);
            float fast = model.TopSpeed * HandTop, top = Math.Min(fast, ground == Ground.Tarmac ? fast : ground == Ground.Laterite ? HandDirt : ground == Ground.Paving ? HandPaving : HandSoil);
            if (speed > top) return Math.Max(top, speed - (pedals < 0f ? HandBrake : HandSoftBrake) * StepSeconds);
            if (pedals > 0f)
                return speed < 0f ? Math.Min(0f, speed + HandBrake * pedals * StepSeconds)
                    : Math.Min(top, speed + model.Acceleration * HandPush * pedals * (1f - 0.85f * speed * speed / (fast * fast)) * StepSeconds);
            if (pedals < 0f)
                return speed > 0f ? Math.Max(0f, speed + HandBrake * pedals * StepSeconds) : Math.Max(-HandBack, speed + model.Acceleration * HandPush * pedals * StepSeconds);
            float drag = (1f + 0.15f * Math.Abs(speed)) * StepSeconds;
            return speed > 0f ? Math.Max(0f, speed - drag) : Math.Min(0f, speed + drag);
        }

        static float NextSpeed(CarState car, float pedals, CarModel model, Roads roads, bool mustBrake)
        {
            float speed = car.Speed;
            if (mustBrake && speed > 0f) return Math.Max(0f, speed - EmergencyBrake * StepSeconds);
            if (mustBrake && pedals > 0f) pedals = 0f;
            Ground ground = roads.GroundAt(car.X, car.Y);
            float top = ground == Ground.Tarmac ? model.TopSpeed : ground == Ground.Laterite ? DirtSpeed : OffRoadSpeed;
            if (speed > top) return Math.Max(top, speed - Brake * StepSeconds);
            if (pedals > 0f)
                return speed < 0f ? Math.Min(0f, speed + Brake * StepSeconds)
                    // L'accélération s'essouffle en approchant de la vitesse maximale.
                    : Math.Min(top, speed + model.Acceleration * pedals * (1f - 0.6f * speed / model.TopSpeed) * StepSeconds);
            if (pedals < 0f)
                return speed > 0f ? Math.Max(0f, speed + Brake * pedals * StepSeconds) : Math.Max(-ReverseSpeed, speed + model.Acceleration * pedals * StepSeconds);
            return speed > 0f ? Math.Max(0f, speed - Coasting * StepSeconds) : Math.Min(0f, speed + Coasting * StepSeconds);
        }

        /// <summary>L'angle des roues que les pneus tiennent à cette vitesse, en degrés.</summary>
        static float HeldAngle(CarState car, Roads roads, bool isByHand)
        {
            Ground ground = roads.GroundAt(car.X, car.Y);
            float grip = ground == Ground.Tarmac || ground == Ground.Paving ? TarmacGrip : ground == Ground.Laterite ? DirtGrip : SoftGrip;
            if (isByHand) grip *= 1.6f;
            float square = car.Speed * car.Speed;
            return square < 1f ? 90f : (float)(Math.Atan(grip * WheelBase / square) * 180.0 / Math.PI);
        }

        /// <summary>Ce que l'on demande aux pneus dans le virage : à partir de 1, ils glissent et crient.</summary>
        public static float TyreLoad(CarState car, CarModel model, Roads roads, bool isByHand = false) =>
            Math.Abs(car.Speed) < 3f ? 0f : Math.Abs(car.Slide) / 10f + Math.Abs(car.Wheel) / 100f * WheelAngle(car.Speed, model, isByHand) / HeldAngle(car, roads, isByHand);

        static bool Fits(CarState state, CarModel model, Roads roads) => roads.IsClear(state, model.HalfWidth, model.HalfLength);

        /// <summary>Ajoute un angle à un cap, entre 0 et 360.</summary>
        public static float Turn(float heading, float degrees)
        {
            heading = (heading + degrees) % 360f;
            return heading < 0f ? heading + 360f : heading;
        }

        /// <summary>Angle le plus court pour passer d'un cap à un autre, de -180 à 180.</summary>
        public static float Between(float from, float to)
        {
            float gap = (to - from) % 360f;
            return gap > 180f ? gap - 360f : gap < -180f ? gap + 360f : gap;
        }

        /// <summary>Vrai si quelqu'un est sur le passage de la voiture, à portée de freinage.</summary>
        public static bool IsBlockedBy(CarState car, CarModel model, IEnumerable<MapPoint> people, bool isByHand = false)
        {
            MapPoint ahead = CarState.Direction(car.Heading);
            float speed = Math.Max(0f, car.Speed);
            float reach = model.HalfLength + PersonAhead + speed * StepSeconds * 2f + speed * speed / (2f * EmergencyBrake);
            foreach (MapPoint person in people)
            {
                float x = person.X - car.X, y = person.Y - car.Y;
                float forward = x * ahead.X + y * ahead.Y, side = x * ahead.Y - y * ahead.X;
                if (forward > 0f && forward < reach && Math.Abs(side) < model.HalfWidth + (isByHand ? HandPersonSide : PersonSide)) return true;
            }
            return false;
        }

        /// <summary>La place libre jusqu'à une voiture qui roule devant dans le même sens, ou l'infini.</summary>
        public static float RoomBehind(CarState car, CarModel model, CarState other, CarModel otherModel)
        {
            if (Math.Abs(Between(car.Heading, other.Heading)) > SameWayDegrees) return float.PositiveInfinity;
            MapPoint ahead = CarState.Direction(car.Heading);
            float x = other.X - car.X, y = other.Y - car.Y, forward = x * ahead.X + y * ahead.Y, side = x * ahead.Y - y * ahead.X;
            if (forward <= 0.5f || Math.Abs(side) > model.HalfWidth + otherModel.HalfWidth) return float.PositiveInfinity;
            return Math.Max(0f, forward - model.HalfLength - otherModel.HalfLength - BumperMeters);
        }

        /// <summary>
        /// La place libre jusqu'à une voiture qui vient en face ou qui coupe la route, ou l'infini. Deux voitures déjà l'une dans l'autre
        /// ne se gênent plus : elles doivent pouvoir se dégager.
        /// </summary>
        public static float RoomFacing(CarState car, CarModel model, CarState other, CarModel otherModel)
        {
            float gap = Between(car.Heading, other.Heading);
            if (Math.Abs(gap) <= SameWayDegrees) return float.PositiveInfinity;
            const float side = 0.1f, front = 1f;
            double angle = gap * Math.PI / 180.0;
            float cos = (float)Math.Abs(Math.Cos(angle)), sin = (float)Math.Abs(Math.Sin(angle));
            float along = otherModel.HalfLength * cos + otherModel.HalfWidth * sin, across = otherModel.HalfLength * sin + otherModel.HalfWidth * cos;
            MapPoint ahead = CarState.Direction(car.Heading);
            float x = other.X - car.X, y = other.Y - car.Y, forward = x * ahead.X + y * ahead.Y, beside = Math.Abs(x * ahead.Y - y * ahead.X);
            float room = forward - model.HalfLength - along;
            if (room < 0f || beside > model.HalfWidth + across + side) return float.PositiveInfinity;
            return Math.Max(0f, room - front);
        }

        /// <summary>Vrai si les deux voitures se touchent, ou presque.</summary>
        public static bool Touch(CarState car, CarModel model, CarState other, CarModel otherModel, float spare)
        {
            return !IsApart(car, model, other, otherModel, spare) && !IsApart(other, otherModel, car, model, spare);
        }

        /// <summary>Vrai si l'un des deux axes de la première les sépare.</summary>
        static bool IsApart(CarState car, CarModel model, CarState other, CarModel otherModel, float spare)
        {
            double angle = Between(car.Heading, other.Heading) * Math.PI / 180.0;
            float cos = (float)Math.Abs(Math.Cos(angle)), sin = (float)Math.Abs(Math.Sin(angle));
            MapPoint ahead = CarState.Direction(car.Heading);
            float x = other.X - car.X, y = other.Y - car.Y;
            return Math.Abs(x * ahead.X + y * ahead.Y) > model.HalfLength + otherModel.HalfLength * cos + otherModel.HalfWidth * sin + spare
                || Math.Abs(x * ahead.Y - y * ahead.X) > model.HalfWidth + otherModel.HalfLength * sin + otherModel.HalfWidth * cos + spare;
        }

        /// <summary>Écarts essayés par l'aide, du plus simple au plus grand, en mètres vers la droite.</summary>
        static readonly float[] Shifts = { 0f, 0.8f, -0.8f, 1.6f, -1.6f, 2.4f, -2.4f, 3.2f, -3.2f, 4.2f, -4.2f };

        /// <summary>
        /// Aide à la conduite : quand le conducteur lâche le volant, la voiture suit l'axe de la route
        /// et contourne ce qui gêne devant. Aux carrefours, c'est lui qui choisit. Renvoie la position du volant, de -100 à 100.
        /// </summary>
        public static sbyte Help(CarState car, CarModel model, Roads roads, bool isByHand = false)
        {
            const float step = 0.6f, spare = 0.15f, maxTilt = 35f;
            if (car.Speed < 0.5f) return 0;
            float axis = (float)Math.Round(car.Heading / 90f) * 90f;
            if (Math.Abs(Between(car.Heading, axis)) > maxTilt) axis = car.Heading;
            MapPoint ahead = CarState.Direction(axis);
            float look = 7f + car.Speed * 1.2f, bend = 4f + car.Speed * 0.7f;

            // Un déport en douceur : tout droit au départ comme à l'arrivée.
            CarState On(float shift, float far)
            {
                float part = Math.Min(1f, far / bend), side = shift * part * part * (3f - 2f * part), slope = shift * 6f * part * (1f - part) / bend;
                return new CarState
                {
                    X = car.X + ahead.X * far + ahead.Y * side, Y = car.Y + ahead.Y * far - ahead.X * side,
                    Heading = axis + (float)(Math.Atan(slope) * 180.0 / Math.PI)
                };
            }

            float best = 0f, farthest = 0f;
            foreach (float shift in Shifts)
            {
                float far = 0f;
                while (far < look)
                {
                    CarState next = On(shift, far + step);
                    if (!roads.IsTarmac(next.X, next.Y) || !roads.IsClear(next, model.HalfWidth + spare, model.HalfLength)) break;
                    far += step;
                }
                if (far > farthest + 0.5f)
                {
                    best = shift;
                    farthest = far;
                }
                if (farthest >= look) break;
            }
            if (farthest <= 0f) return 0;

            // Le volant vise un point du trajet choisi, un peu devant.
            float reach = Math.Min(bend, 3f + car.Speed * 0.45f);
            CarState goal = On(best, reach);
            double toGoal = Math.Atan2(goal.X - car.X, goal.Y - car.Y) * 180.0 / Math.PI;
            return WheelToward(car, model, Between(car.Heading, (float)toGoal), reach, isByHand);
        }

        /// <summary>Position du volant qui mène à un point.</summary>
        /// <param name="gap">Angle entre le cap et ce point, en degrés.</param>
        internal static sbyte WheelToward(CarState car, CarModel model, float gap, float distance, bool isByHand = false)
        {
            if (Math.Abs(gap) >= 90f) return (sbyte)(gap < 0f ? -100 : 100);
            double angle = Math.Atan(2.0 * WheelBase * Math.Sin(gap * Math.PI / 180.0) / distance) * 180.0 / Math.PI;
            return (sbyte)Math.Round(Math.Max(-100.0, Math.Min(100.0, angle / WheelAngle(car.Speed, model, isByHand) * 100.0)));
        }

        /// <summary>Plus on va vite, moins les roues tournent : la voiture ne part jamais en tête-à-queue.</summary>
        static float WheelAngle(float speed, CarModel model, bool isByHand) => isByHand
            ? HandCalmAngle + (HandWheelAngle - HandCalmAngle) * (float)Math.Pow(1f - Math.Min(1f, Math.Abs(speed) / (model.TopSpeed * HandTop)), 1.5)
            : MaxWheelAngle + (CalmWheelAngle - MaxWheelAngle) * Math.Min(1f, Math.Abs(speed) / model.TopSpeed);
    }
}
