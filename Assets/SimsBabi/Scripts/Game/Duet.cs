using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Un geste à deux : les mains, les bras et la tête visent de vrais points du corps d'en face, selon la taille et la corpulence de chacun.
    /// La place de l'autre se déduit de ses mesures, jamais de ses os : l'ordre dans lequel les deux corps bougent ne change donc rien.
    /// </summary>
    public sealed class Duet
    {
        public const float Seconds = 4.2f;
        const float ReferenceHeight = 1.7f, HandsApart = 0.66f, PalmLength = 0.085f, PalmDepth = 0.022f, LevelGap = 0.18f, EasyGap = 0.13f, LipsAhead = 0.142f, LipsUp = 0.882f, LipsApart = 0.004f, SpineUp = 0.567f, MaxLean = 50f;

        /// <summary>Ce qu'il faut savoir d'un corps pour le toucher sans le traverser. En mètres.</summary>
        readonly struct Build
        {
            public readonly float Height, Front, Back, Side;
            public float Scale => Height / ReferenceHeight;

            public Build(PlayerLook look)
            {
                float fatness = BodyMeasures.FatnessOf(look);
                Height = look.Height * 0.01f;
                float scale = Height / ReferenceHeight;
                Front = Mathf.Lerp(0.11f, 0.2f, fatness) * scale;
                Back = Mathf.Lerp(0.13f, 0.18f, fatness) * scale;
                Side = Mathf.Lerp(0.16f, 0.2f, fatness) * scale;
            }
        }

        readonly Transform other;
        readonly Build mine, theirs;
        readonly Gesture gesture;

        /// <summary>Celui qui propose : ses paumes sont dessous, et c'est lui qui donne le bisou.</summary>
        readonly bool leads;
        Transform root;

        /// <summary>Les bras sont redescendus : chacun peut repartir.</summary>
        public bool IsOver { get; set; }

        /// <summary>L'un des deux s'en va : on lâche tout de suite, sans à-coup.</summary>
        public bool IsCut { get; set; }
        Dictionary<string, Transform> bones;

        public Duet(Gesture gesture, bool leads, PlayerLook myLook, Transform other, PlayerLook theirLook)
        {
            this.gesture = gesture;
            this.leads = leads;
            this.other = other;
            mine = new Build(myLook);
            theirs = new Build(theirLook);
            // Pour un bisou, c'est au plus grand de se pencher.
            float gap = mine.Height - theirs.Height;
            if (gesture == Gesture.CheekKiss && Mathf.Abs(gap) > 0.05f) this.leads = gap > 0f;
        }

        /// <summary>Écart entre les deux corps : ils se touchent sans se traverser.</summary>
        public float Apart
        {
            get
            {
                if (gesture == Gesture.HoldHand) return HandsApart * (mine.Scale + theirs.Scale) / 2f;
                float fronts = mine.Front + theirs.Front, gap = mine.Height - theirs.Height;
                if (gesture == Gesture.Hug) return fronts * 0.86f;
                if (gesture == Gesture.Kiss) return Mathf.Max(fronts * 0.96f, (gap > 0f ? PlanKiss(mine, theirs) : PlanKiss(theirs, mine)).Apart);
                return fronts * 0.96f + 0.3f * Mathf.Abs(gap);
            }
        }

        /// <summary>Décalage de chacun vers sa droite, pour que les têtes passent l'une à côté de l'autre.</summary>
        public float Aside => gesture == Gesture.Hug ? -0.085f : gesture == Gesture.CheekKiss ? 0.075f : 0f;

        /// <summary>Le plus grand plie les genoux, le plus petit monte sur la pointe des pieds.</summary>
        static float RiseOf(Gesture gesture, Build one, Build two)
        {
            if (gesture == Gesture.HoldHand) return 0f;
            float gap = two.Height - one.Height;
            if (gesture == Gesture.Kiss) return gap > 0f ? PlanKiss(two, one).Tiptoe : -PlanKiss(one, two).Crouch;
            // Un petit écart ne demande rien : on se penche, c'est tout.
            float beyond = Mathf.Max(0f, Mathf.Abs(gap) - (gesture == Gesture.CheekKiss ? 0.04f : EasyGap));
            return gap > 0f ? Mathf.Min(beyond * 0.4f, 0.05f) : -Mathf.Min(beyond * 0.2f, gesture == Gesture.CheekKiss ? 0.05f : 0.025f);
        }

        public void Pose(Transform body, Dictionary<string, Transform> myBones, float time, float strength)
        {
            if (other == null) return;
            root = body;
            bones = myBones;
            float breath = Mathf.Sin(time * 1.9f);
            Rise(RiseOf(gesture, mine, theirs) * strength);
            switch (gesture)
            {
                case Gesture.HoldHand:
                    Turn("Head", Vector3.forward, (leads ? 5f : -5f) * strength);
                    Turn("Spine", Vector3.forward, 1.2f * breath * strength);
                    for (int side = -1; side <= 1; side += 2) HoldHand(side, breath, strength);
                    break;
                case Gesture.Hug:
                    Turn("Spine", Vector3.right, 7f * strength);
                    Turn("Spine", Vector3.forward, (5f + breath) * strength);
                    Turn("Head", Vector3.forward, -10f * strength);
                    Turn("Head", Vector3.right, 6f * strength);
                    Turn("Head", Vector3.up, -10f * strength);
                    float gap = mine.Height - theirs.Height;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // À taille proche, chacun passe le bras droit par-dessus et le gauche dessous. Sinon, le plus grand passe les deux par-dessus.
                        if (gap > LevelGap || gap > -LevelGap && side > 0) Over(side, strength);
                        else Around(side, 0.66f, 68f, strength);
                    }
                    break;
                case Gesture.CheekKiss:
                    if (leads)
                    {
                        Kiss(strength);
                        // La main droite sur l'épaule de l'autre.
                        Reach(1, At(-0.155f * theirs.Scale, 0.815f * theirs.Height + 0.012f, -0.02f), Toward(0.35f, -0.12f, -0.9f), Toward(-0.25f, -1f, 0.1f), Out(1, -0.5f), strength);
                    }
                    else
                    {
                        Turn("Head", Vector3.forward, -4f * strength);
                        // Celui qui se penche n'a plus la taille à portée de main.
                        if (Mathf.Abs(mine.Height - theirs.Height) < 0.05f) Around(-1, 0.6f, 38f, strength);
                    }
                    break;
                case Gesture.Kiss:
                    KissLips(strength);
                    // Le plus grand pose les mains sur les épaules, l'autre à la taille ; à taille égale, celui qui propose tient la taille.
                    float taller = mine.Height - theirs.Height;
                    bool isAbove = Mathf.Abs(taller) > 0.05f ? taller > 0f : !leads;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (isAbove) Reach(side, At(-side * 0.155f * theirs.Scale, 0.815f * theirs.Height + 0.012f, -0.02f), Toward(side * 0.35f, -0.12f, -0.9f), Toward(-side * 0.25f, -1f, 0.1f), Out(side, -0.5f), strength);
                        else Around(side, 0.62f, 66f, strength);
                    }
                    break;
            }
        }

        /// <summary>Un baiser entre deux tailles : le plus grand se penche, l'autre lève le menton et monte sur la pointe des pieds.</summary>
        struct KissPlan
        {
            /// <summary>Écart des pieds, hauteur des lèvres, et ce que celles du plus petit avancent. En mètres.</summary>
            public float Apart, Height, SmallAhead;

            /// <summary>Le plus grand plie les genoux, le plus petit se hausse ; puis l'angle des têtes, en degrés.</summary>
            public float Crouch, Tiptoe, Down, Up;
        }

        static KissPlan PlanKiss(Build tall, Build small)
        {
            float gap = tall.Height - small.Height, share = Mathf.Clamp01(gap / 0.3f), beyond = Mathf.Max(0f, gap - 0.04f);
            var plan = new KissPlan { Tiptoe = Mathf.Min(beyond * 0.4f, 0.06f), Crouch = Mathf.Min(beyond * 0.1f, 0.03f), Down = 30f * share, Up = 24f * share };
            float mouth = LipsAhead * tall.Scale, chin = LipsAhead * small.Scale, back = (LipsUp - SpineUp) * tall.Height;
            plan.Height = LipsUp * small.Height + plan.Tiptoe + chin * Mathf.Sin(plan.Up * Mathf.Deg2Rad);
            plan.SmallAhead = chin * Mathf.Cos(plan.Up * Mathf.Deg2Rad);
            // Hauteur du cou au-dessus des reins une fois penché ; ce que le dos ne peut pas faire, les genoux le font.
            float upright = plan.Height + mouth * Mathf.Sin(plan.Down * Mathf.Deg2Rad) - SpineUp * tall.Height, lowest = back * Mathf.Cos((MaxLean - 6f) * Mathf.Deg2Rad);
            plan.Crouch = Mathf.Clamp(lowest - upright, plan.Crouch, 0.3f);
            float lean = Mathf.Acos(Mathf.Clamp01((upright + plan.Crouch) / back));
            plan.Apart = back * Mathf.Sin(lean) + mouth * Mathf.Cos(plan.Down * Mathf.Deg2Rad) + plan.SmallAhead;
            return plan;
        }

        /// <summary>Les lèvres se rejoignent à un point que chacun calcule de la même façon, têtes penchées pour laisser passer les nez.</summary>
        void KissLips(float strength)
        {
            Transform head = bones["Head"], spine = bones["LowerBack"];
            bool isTall = mine.Height > theirs.Height;
            KissPlan plan = isTall ? PlanKiss(mine, theirs) : PlanKiss(theirs, mine);
            Vector3 lips = head.InverseTransformPoint(head.position + root.rotation * new Vector3(0f, 0f, LipsAhead) * mine.Scale);
            Vector3 way = other.position - root.position;
            way.y = 0f;
            // S'il reste de la place entre les ventres et les bouches, chacun en fait la moitié.
            float room = Mathf.Max(0f, Apart - plan.Apart) / 2f, ahead = (isTall ? plan.Apart - plan.SmallAhead : plan.SmallAhead) + room - LipsApart;
            Vector3 meeting = root.position + way.normalized * ahead + Vector3.up * plan.Height;
            Turn("Head", Vector3.right, (isTall ? plan.Down : -plan.Up) * strength);
            Turn("Head", Vector3.forward, -17f * strength);
            Quaternion looking = head.rotation;
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = Quaternion.FromToRotation(head.TransformPoint(lips) - spine.position, meeting - spine.position);
                float angle = Quaternion.Angle(Quaternion.identity, turn);
                spine.rotation = Quaternion.Slerp(Quaternion.identity, turn, Mathf.Min(1f, MaxLean / Mathf.Max(angle, 0.01f)) * strength) * spine.rotation;
                head.rotation = looking;
            }
        }

        /// <summary>Les mains se posent l'une dans l'autre, à mi-chemin.</summary>
        void HoldHand(int side, float breath, float strength)
        {
            Vector3 up = Vector3.up, way = root.forward;
            Vector3 middle = (root.position + other.position) / 2f + root.right * (side * 0.13f) + up * (0.6f * (mine.Height + theirs.Height) / 2f + 0.008f * breath);
            Vector3 palm = leads ? up : -up;
            Reach(side, middle - palm * 0.004f - way * 0.012f, way - up * 0.08f + root.right * (side * -0.22f), palm, Out(side, -1f), strength);
        }

        /// <summary>Le bras passe sous celui de l'autre et la main se pose dans son dos, aussi loin que le bras le permet.</summary>
        void Around(int side, float share, float angle, float strength)
        {
            for (; ; angle -= 6f)
            {
                float turn = angle * Mathf.Deg2Rad, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                Vector3 place = At(-side * theirs.Side * cos, share * theirs.Height, -theirs.Back * sin);
                // Les doigts regardent un peu plus loin que la paume : la main épouse le dos au lieu de dépasser.
                float ahead = turn + 0.5f, near = Mathf.Cos(ahead), round = Mathf.Sin(ahead);
                Vector3 fingers = Toward(side * theirs.Side * round, 0.03f, -theirs.Back * near), inside = Toward(side * near / theirs.Side, 0f, round / theirs.Back);
                if (angle > 20f && !IsInReach(side, place, fingers, inside)) continue;
                Reach(side, place, fingers, inside, Out(side, -0.7f), strength);
                return;
            }
        }

        /// <summary>Le bras passe par-dessus l'épaule de l'autre et la main descend dans son dos.</summary>
        void Over(int side, float strength)
        {
            for (float down = 1f; ; down -= 0.1f)
            {
                float scale = theirs.Scale;
                Vector3 place = Vector3.Lerp(At(-side * 0.1f * scale, 0.84f * theirs.Height, -0.07f * scale), At(-side * 0.05f * scale, 0.76f * theirs.Height, -theirs.Back * 0.72f), down);
                Vector3 fingers = Vector3.Lerp(Toward(side * 0.3f, -0.45f, -1f), Toward(side * 0.55f, -1f, -0.12f), down), inside = Vector3.Lerp(Toward(0f, -1f, 0.35f), Toward(0f, 0f, 1f), down);
                if (down > 0f && !IsInReach(side, place, fingers, inside)) continue;
                Reach(side, place, fingers, inside, Out(side, 0.9f), strength);
                return;
            }
        }

        /// <summary>Les lèvres vont jusqu'à la joue : la tête se tourne, puis le buste fait le reste.</summary>
        void Kiss(float strength)
        {
            Transform head = bones["Head"], spine = bones["Spine"];
            Vector3 lips = head.InverseTransformPoint(head.position + root.rotation * new Vector3(0f, 0f, 0.142f) * mine.Scale);
            Turn("Head", Vector3.up, -38f * strength);
            // Beaucoup plus grand : le bisou se pose sur le front.
            float high = Mathf.InverseLerp(0.16f, 0.3f, mine.Height - theirs.Height);
            Vector3 cheek = Vector3.Lerp(At(-0.066f * theirs.Scale, 0.893f * theirs.Height, 0.05f * theirs.Scale), At(-0.03f * theirs.Scale, 0.95f * theirs.Height, 0.09f * theirs.Scale), high);
            for (int i = 0; i < 3; i++)
            {
                Vector3 from = head.TransformPoint(lips) - spine.position, to = cheek - spine.position;
                Quaternion turn = Quaternion.FromToRotation(from, to);
                float angle = Quaternion.Angle(Quaternion.identity, turn);
                Quaternion looking = head.rotation;
                spine.rotation = Quaternion.Slerp(Quaternion.identity, turn, Mathf.Min(1f, 38f / Mathf.Max(angle, 0.01f)) * strength) * spine.rotation;
                // Le visage reste droit.
                head.rotation = Quaternion.Slerp(head.rotation, looking, Mathf.Lerp(0.7f, 0.35f, high));
            }
        }

        /// <summary>Un point du corps de l'autre, mesuré depuis ses pieds : X vers sa droite, Z devant lui.</summary>
        Vector3 At(float x, float y, float z) => other.position + other.rotation * new Vector3(x, y + RiseOf(gesture, theirs, mine), z);

        Vector3 Toward(float x, float y, float z) => other.rotation * new Vector3(x, y, z).normalized;

        /// <summary>De quel côté part le coude.</summary>
        Vector3 Out(int side, float up) => root.right * side + Vector3.up * up;

        static string SideOf(int side) => side > 0 ? "Right" : "Left";

        /// <summary>Dans la main : les doigts suivent Y, la paume regarde vers -Z.</summary>
        Vector3 WristFor(Vector3 palm, Quaternion hand) => palm - hand * new Vector3(0f, PalmLength, -PalmDepth) * mine.Scale;

        bool IsInReach(int side, Vector3 palm, Vector3 fingers, Vector3 inside)
        {
            Transform arm = bones[SideOf(side) + "Arm"], fore = bones[SideOf(side) + "ForeArm"], hand = bones[SideOf(side) + "Hand"];
            return (WristFor(palm, Quaternion.LookRotation(-inside, fingers)) - arm.position).magnitude < 0.985f * ((fore.position - arm.position).magnitude + (hand.position - fore.position).magnitude);
        }

        /// <param name="palm">Où se pose le creux de la main.</param>
        /// <param name="inside">Vers quoi la paume est tournée.</param>
        void Reach(int side, Vector3 palm, Vector3 fingers, Vector3 inside, Vector3 elbow, float strength)
        {
            Transform arm = bones[SideOf(side) + "Arm"], fore = bones[SideOf(side) + "ForeArm"], hand = bones[SideOf(side) + "Hand"];
            Quaternion armBefore = arm.localRotation, foreBefore = fore.localRotation, handBefore = hand.localRotation;
            // LookRotation garde Z exact et ramène Y au plus près : les doigts restent à plat sur le corps.
            Quaternion turned = Quaternion.LookRotation(-inside, fingers);
            Bend(arm, fore, hand, WristFor(palm, turned), elbow);
            // La moitié de la torsion passe dans l'avant-bras, sinon le poignet s'étrangle.
            Vector3 along = (hand.position - fore.position).normalized;
            Vector3 palmNow = Vector3.ProjectOnPlane(hand.rotation * Vector3.back, along), palmWanted = Vector3.ProjectOnPlane(turned * Vector3.back, along);
            fore.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(palmNow, palmWanted, along) * 0.6f, along) * fore.rotation;
            hand.rotation = turned;
            arm.localRotation = Quaternion.Slerp(armBefore, arm.localRotation, strength);
            fore.localRotation = Quaternion.Slerp(foreBefore, fore.localRotation, strength);
            hand.localRotation = Quaternion.Slerp(handBefore, hand.localRotation, strength);
        }

        /// <summary>Plie deux os pour amener le troisième à sa place.</summary>
        /// <param name="toward">De quel côté va l'articulation du milieu.</param>
        static void Bend(Transform upper, Transform lower, Transform end, Vector3 goal, Vector3 toward)
        {
            Vector3 start = upper.position;
            float first = (lower.position - start).magnitude, second = (end.position - lower.position).magnitude;
            Vector3 way = goal - start;
            float far = Mathf.Clamp(way.magnitude, Mathf.Abs(first - second) + 0.01f, (first + second) * 0.995f);
            way.Normalize();
            float along = (first * first - second * second + far * far) / (2f * far);
            Vector3 middle = way * along + Vector3.ProjectOnPlane(toward, way).normalized * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - start, middle) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, start + way * far - lower.position) * lower.rotation;
        }

        /// <summary>Monte ou descend le bassin, les pieds restant au sol.</summary>
        void Rise(float height)
        {
            if (Mathf.Abs(height) < 0.002f) return;
            Transform hips = bones["Hips"];
            Transform[] feet = { bones["LeftFoot"], bones["RightFoot"] };
            Vector3[] places = { feet[0].position, feet[1].position };
            Quaternion[] turns = { feet[0].rotation, feet[1].rotation };
            hips.position += Vector3.up * height;
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                Transform thigh = bones[side + "UpLeg"], shin = bones[side + "Leg"], toes = bones[side + "ToeBase"];
                float heel = Mathf.Max(0f, height);
                Quaternion flat = toes.rotation;
                Bend(thigh, shin, feet[i], places[i] + Vector3.up * heel, root.forward);
                // Sur la pointe : le talon monte, les orteils restent à plat.
                feet[i].rotation = Quaternion.AngleAxis(Mathf.Asin(Mathf.Clamp01(heel / (0.14f * mine.Scale))) * Mathf.Rad2Deg, root.right) * turns[i];
                toes.rotation = flat;
            }
        }

        /// <param name="axis">Axe du corps : X vers sa droite, Y vers le haut, Z devant lui.</param>
        void Turn(string bone, Vector3 axis, float degrees) => bones[bone].rotation = Quaternion.AngleAxis(degrees, root.rotation * axis) * bones[bone].rotation;
    }
}
