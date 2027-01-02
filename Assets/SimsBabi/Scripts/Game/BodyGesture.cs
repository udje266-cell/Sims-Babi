using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Un geste ajouté par-dessus l'animation en cours : saluer, danser, applaudir, se fâcher, ou un geste tendre. Les os tournent autour des axes du corps,
    /// après l'animation, et reviennent en place à la fin.
    /// </summary>
    public sealed class BodyGesture : MonoBehaviour
    {
        static readonly string[] Sides = { "Left", "Right" };
        const float Ease = 0.3f, SlowEase = 0.6f;

        /// <summary>Durée de chaque geste, dans l'ordre de Gesture.</summary>
        static readonly float[] Seconds = { 2.4f, 7f, 2.8f, 2.6f, 3.2f, 3f, 2f, 3.2f, 2.8f, 4f, 3.2f, 6f, 6f, 2.8f, 2.6f, 2.6f };

        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        Gesture gesture;
        Duet duet;
        float time;
        bool isHolding, isGesturing, isCuffed, isWorking;
        float hold, cuff, work, habitShare;
        Habit habit, wantedHabit;

        /// <summary>Ce qu'il fait tant que ça dure ; l'ancien jeu de scène s'efface avant le nouveau.</summary>
        public Habit Habit
        {
            set
            {
                if (wantedHabit == value) return;
                wantedHabit = value;
                enabled = true;
            }
        }

        /// <summary>Les bras repliés devant soi, tant qu'il porte un bébé.</summary>
        public bool IsHolding
        {
            set
            {
                if (isHolding == value) return;
                isHolding = value;
                enabled = true;
            }
        }

        /// <summary>Les mains occupées devant soi : il fait une tâche de son métier.</summary>
        public bool IsWorking
        {
            set
            {
                if (isWorking == value) return;
                isWorking = value;
                enabled = true;
            }
        }

        /// <summary>Les mains réunies devant soi, tant qu'il est menotté.</summary>
        public bool IsCuffed
        {
            set
            {
                if (isCuffed == value) return;
                isCuffed = value;
                enabled = true;
            }
        }

        public static BodyGesture Add(Transform body)
        {
            var added = body.gameObject.AddComponent<BodyGesture>();
            foreach (Transform bone in body.GetComponentsInChildren<Transform>(true)) added.bones[bone.name] = bone;
            added.enabled = false;
            return added;
        }

        /// <param name="newDuet">La pose à deux, ou null pour un geste seul.</param>
        public void Play(Gesture newGesture, Duet newDuet = null)
        {
            gesture = newGesture;
            duet = newDuet;
            time = 0f;
            isGesturing = true;
            enabled = true;
        }

        /// <summary>Après l'animation, qui remet chaque os à sa place à chaque image.</summary>
        void LateUpdate()
        {
            habitShare = Mathf.MoveTowards(habitShare, habit == wantedHabit && habit != Habit.None ? 1f : 0f, Time.deltaTime / (habit == Habit.Dive ? Ease : SlowEase));
            if (habitShare <= 0f) habit = wantedHabit;
            if (habitShare > 0f) Live(habit, Time.time, Mathf.SmoothStep(0f, 1f, habitShare));
            hold = Mathf.MoveTowards(hold, isHolding ? 1f : 0f, Time.deltaTime / Ease);
            if (hold > 0f) Cradle(Mathf.SmoothStep(0f, 1f, hold));
            work = Mathf.MoveTowards(work, isWorking ? 1f : 0f, Time.deltaTime / Ease);
            if (work > 0f) Handle(Mathf.SmoothStep(0f, 1f, work));
            cuff = Mathf.MoveTowards(cuff, isCuffed ? 1f : 0f, Time.deltaTime / Ease);
            if (cuff > 0f) JoinHands(Mathf.SmoothStep(0f, 1f, cuff));
            else if (habit == Habit.None && hold <= 0f && work <= 0f && !isWorking && !isGesturing && !isHolding && !isCuffed) enabled = false;
            // Les mains prises, il ne fait plus de grands gestes.
            if (isCuffed) isGesturing = false;
            if (!isGesturing) return;
            if (duet != null && duet.IsCut) time = Mathf.Max(time, Duet.Seconds - Mathf.Min(time, SlowEase));
            time += Time.deltaTime;
            float left = (duet == null ? Seconds[(int)gesture] : Duet.Seconds) - time;
            if (left <= 0f)
            {
                isGesturing = false;
                if (duet != null) duet.IsOver = true;
                return;
            }
            if (duet != null)
            {
                duet.Pose(transform, bones, time, Mathf.SmoothStep(0f, 1f, Mathf.Min(time, left) / SlowEase));
                return;
            }
            // S'adosser et s'incliner engagent tout le corps : plus lents, sinon il tombe d'un bloc.
            float ease = gesture == Gesture.Lean || gesture == Gesture.Bow ? SlowEase : Ease;
            Pose(gesture, time, Mathf.SmoothStep(0f, 1f, Mathf.Min(time, left) / ease));
        }

        /// <summary>Les jeux de scène qui durent. Couché, le corps entier est tourné : ses axes restent les siens.</summary>
        void Live(Habit shown, float at, float strength)
        {
            float breath = Mathf.Sin(at * 1.5f);
            switch (shown)
            {
                case Habit.Sleep:
                    // Une main sur le ventre qui se soulève, un genou plié ; de temps en temps il tourne la tête.
                    float side = Mathf.SmoothStep(-1f, 1f, 0.5f + 0.9f * Mathf.Sin(at * 0.16f));
                    Turn("Spine", Vector3.right, -2.2f * breath * strength);
                    Turn("Head", Vector3.up, 26f * side * strength);
                    Turn("RightArm", Vector3.forward, 10f * strength);
                    Turn("RightForeArm", Vector3.right, (-62f - 2.5f * breath) * strength);
                    Turn("RightForeArm", Vector3.up, -62f * strength);
                    Turn("LeftArm", Vector3.forward, -16f * strength);
                    Turn("LeftUpLeg", Vector3.right, -24f * strength);
                    Turn("LeftUpLeg", Vector3.forward, -10f * strength);
                    Turn("LeftLeg", Vector3.right, 44f * strength);
                    break;
                case Habit.Doze:
                    // La tête tombe peu à peu, puis se redresse d'un coup.
                    float nod = Mathf.Repeat(at, 7f) / 7f, fall = nod < 0.93f ? nod / 0.93f : (1f - nod) / 0.07f;
                    Turn("Spine", Vector3.right, (4f + 2f * breath) * strength);
                    Turn("Head", Vector3.right, (12f + 24f * fall) * strength);
                    Turn("Head", Vector3.forward, 14f * fall * strength);
                    break;
                case Habit.Relief:
                    // Il attend, regarde à gauche, à droite, et bat du pied.
                    Turn("Head", Vector3.up, 24f * Mathf.Sin(at * 0.8f) * strength);
                    Turn("Head", Vector3.right, -6f * strength);
                    Turn("RightFoot", Vector3.right, -9f * Mathf.Max(0f, Mathf.Sin(at * 9f)) * strength);
                    break;
                case Habit.Strain:
                    // Penché en avant, les coudes vers les genoux ; il pousse, il souffle, il recommence.
                    float push = Mathf.Clamp01(1.6f * Mathf.Sin(at * 1.3f)), shiver = push * Mathf.Sin(at * 41f);
                    Turn("Spine", Vector3.right, (20f + 12f * push + 0.9f * shiver) * strength);
                    Turn("Head", Vector3.right, (-14f + 24f * push + 1.6f * shiver) * strength);
                    Turn("LeftArm", Vector3.right, (-20f - 8f * push) * strength);
                    Turn("RightArm", Vector3.right, (-20f - 8f * push) * strength);
                    Turn("LeftForeArm", Vector3.right, (-34f - 22f * push + shiver) * strength);
                    Turn("RightForeArm", Vector3.right, (-34f - 22f * push - shiver) * strength);
                    break;
                case Habit.Wash:
                    // Une main dans les cheveux, l'autre savonne l'épaule ; puis elles changent.
                    float swap = Mathf.SmoothStep(0f, 1f, 0.5f + 1.6f * Mathf.Sin(at * 0.9f)), rub = Mathf.Sin(at * 11f);
                    Scrub("Right", 1f, swap, rub, strength);
                    Scrub("Left", -1f, 1f - swap, -rub, strength);
                    Turn("Head", Vector3.right, 10f * strength);
                    Turn("Hips", Vector3.up, 9f * Mathf.Sin(at * 0.9f) * strength);
                    break;
                case Habit.Soak:
                    // Adossé, la tête en arrière, un bras qui remue l'eau.
                    Turn("Spine", Vector3.right, (-14f + 1.5f * breath) * strength);
                    Turn("Head", Vector3.right, -12f * strength);
                    Turn("RightArm", Vector3.up, 14f * Mathf.Sin(at * 1.1f) * strength);
                    Turn("LeftArm", Vector3.up, 9f * Mathf.Sin(at * 0.9f) * strength);
                    break;
                case Habit.Cook:
                    // La main gauche tient la casserole, la droite tourne la cuillère ; il goûte de temps en temps.
                    float stir = at * 5.5f, taste = Mathf.Clamp01(6f * Mathf.Sin(at * 0.55f) - 4.8f);
                    Turn("Spine", Vector3.right, 7f * strength);
                    Turn("Head", Vector3.right, (20f - 14f * taste) * strength);
                    Turn("LeftArm", Vector3.right, -26f * strength);
                    Turn("LeftForeArm", Vector3.right, -50f * strength);
                    Turn("LeftForeArm", Vector3.up, 14f * strength);
                    Turn("RightArm", Vector3.right, (-34f + (1f - taste) * 6f * Mathf.Sin(stir) - 14f * taste) * strength);
                    Turn("RightForeArm", Vector3.right, (-52f - 70f * taste) * strength);
                    Turn("RightForeArm", Vector3.up, (-14f + (1f - taste) * 13f * Mathf.Cos(stir) - 14f * taste) * strength);
                    break;
                case Habit.Chop:
                    // La main gauche tient les légumes, le couteau monte et descend vite.
                    float cut = Mathf.Abs(Mathf.Sin(at * 9f));
                    Turn("Spine", Vector3.right, 10f * strength);
                    Turn("Head", Vector3.right, 22f * strength);
                    Turn("LeftArm", Vector3.right, -24f * strength);
                    Turn("LeftForeArm", Vector3.right, -44f * strength);
                    Turn("LeftForeArm", Vector3.up, 26f * strength);
                    Turn("RightArm", Vector3.right, (-26f - 5f * cut) * strength);
                    Turn("RightForeArm", Vector3.right, (-42f - 20f * cut) * strength);
                    Turn("RightForeArm", Vector3.up, (-16f + 5f * Mathf.Sin(at * 0.9f)) * strength);
                    break;
                case Habit.Whisk:
                    // Un bol calé contre lui, le fouet tourne dedans.
                    float spin = at * 13f;
                    Turn("Spine", Vector3.right, 6f * strength);
                    Turn("Head", Vector3.right, 20f * strength);
                    Turn("LeftArm", Vector3.right, -20f * strength);
                    Turn("LeftForeArm", Vector3.right, -62f * strength);
                    Turn("LeftForeArm", Vector3.up, 24f * strength);
                    Turn("RightArm", Vector3.right, (-34f + 3f * Mathf.Sin(spin)) * strength);
                    Turn("RightForeArm", Vector3.right, (-70f + 6f * Mathf.Sin(spin)) * strength);
                    Turn("RightForeArm", Vector3.up, (-30f + 7f * Mathf.Cos(spin)) * strength);
                    break;
                case Habit.Flip:
                    // Il secoue la poêle, puis un coup sec la fait sauter ; il suit des yeux.
                    float toss = CookTools.Toss(at);
                    Turn("Spine", Vector3.right, (7f - 6f * toss) * strength);
                    Turn("Head", Vector3.right, (18f - 26f * toss) * strength);
                    Turn("RightArm", Vector3.right, (-24f - 16f * toss + 2f * Mathf.Sin(at * 9f)) * strength);
                    Turn("RightForeArm", Vector3.right, (-46f - 18f * toss) * strength);
                    Turn("RightForeArm", Vector3.up, -12f * strength);
                    Turn("LeftArm", Vector3.forward, -14f * strength);
                    Turn("LeftForeArm", Vector3.right, -40f * strength);
                    break;
                case Habit.Pour:
                    // Le bol se lève et se penche au-dessus de la poêle, puis revient.
                    float tilt = CookTools.Tilt(at);
                    Turn("Spine", Vector3.right, 8f * strength);
                    Turn("Head", Vector3.right, 20f * strength);
                    Turn("LeftArm", Vector3.right, -22f * strength);
                    Turn("LeftForeArm", Vector3.right, -44f * strength);
                    Turn("RightArm", Vector3.right, (-34f - 16f * tilt) * strength);
                    Turn("RightForeArm", Vector3.right, (-58f - 6f * tilt) * strength);
                    Turn("RightForeArm", Vector3.up, -24f * strength);
                    break;
                case Habit.Shake:
                    // Le canari à deux mains, bien fermé : on secoue sans ouvrir.
                    float jerk = Mathf.Sin(at * 15f), rest = 0.35f + 0.65f * Mathf.Clamp01(3f * Mathf.Sin(at * 1.3f) + 1.5f);
                    Turn("Spine", Vector3.right, (6f + 2f * jerk * rest) * strength);
                    Turn("Hips", Vector3.up, 4f * jerk * rest * strength);
                    foreach (string arm in Sides)
                    {
                        Turn(arm + "Arm", Vector3.right, (-34f + 7f * jerk * rest) * strength);
                        Turn(arm + "ForeArm", Vector3.right, (-58f - 9f * jerk * rest) * strength);
                        Turn(arm + "ForeArm", Vector3.up, (arm == "Left" ? 20f : -20f) * strength);
                    }
                    break;
                case Habit.Pound:
                    // Le pilon à deux mains : il monte haut, retombe d'un coup, et le dos accompagne.
                    float raise = CookTools.Raise(at);
                    Turn("Spine", Vector3.right, (18f - 14f * raise) * strength);
                    Turn("Head", Vector3.right, (14f - 6f * raise) * strength);
                    foreach (string arm in Sides)
                    {
                        Turn(arm + "Arm", Vector3.right, (-38f - 34f * raise) * strength);
                        Turn(arm + "ForeArm", Vector3.right, (-46f - 34f * raise) * strength);
                        Turn(arm + "ForeArm", Vector3.up, (arm == "Left" ? 34f : -34f) * strength);
                    }
                    break;
                case Habit.Season:
                    // Une pincée du bout des doigts, saupoudrée de haut.
                    float pinch = Mathf.Sin(at * 12f);
                    Turn("Spine", Vector3.right, 7f * strength);
                    Turn("Head", Vector3.right, 18f * strength);
                    Turn("LeftArm", Vector3.right, -22f * strength);
                    Turn("LeftForeArm", Vector3.right, -48f * strength);
                    Turn("RightArm", Vector3.right, -52f * strength);
                    Turn("RightForeArm", Vector3.right, (-58f + 4f * pinch) * strength);
                    Turn("RightForeArm", Vector3.up, (-20f + 8f * Mathf.Sin(at * 1.7f)) * strength);
                    Turn("RightHand", Vector3.right, (24f + 14f * pinch) * strength);
                    break;
                case Habit.Dive:
                    // Les deux bras tendus au-dessus de la tête, qui se rentre entre eux.
                    Turn("Head", Vector3.right, 16f * strength);
                    Turn("RightArm", Vector3.forward, 158f * strength);
                    Turn("LeftArm", Vector3.forward, -158f * strength);
                    break;
                case Habit.Type:
                    // Les deux mains sur le clavier, les yeux sur l'écran.
                    Turn("LeftArm", Vector3.right, -16f * strength);
                    Turn("RightArm", Vector3.right, -16f * strength);
                    Turn("LeftForeArm", Vector3.right, (-6f + 2f * Mathf.Sin(at * 17f)) * strength);
                    Turn("RightForeArm", Vector3.right, (-6f + 2f * Mathf.Sin(at * 14f + 2f)) * strength);
                    Turn("LeftForeArm", Vector3.up, (12f + 5f * Mathf.Sin(at * 2.3f)) * strength);
                    Turn("RightForeArm", Vector3.up, (-12f + 5f * Mathf.Sin(at * 1.9f)) * strength);
                    Turn("LeftHand", Vector3.right, 9f * Mathf.Sin(at * 19f) * strength);
                    Turn("RightHand", Vector3.right, 9f * Mathf.Sin(at * 16f + 1f) * strength);
                    Turn("Head", Vector3.right, (6f + 5f * Mathf.Sin(at * 0.7f)) * strength);
                    break;
                case Habit.Read:
                    // Le livre à deux mains ; la droite tourne une page.
                    float page = Mathf.Clamp01(8f * Mathf.Sin(at * 0.9f) - 7f);
                    Turn("LeftArm", Vector3.right, -20f * strength);
                    Turn("RightArm", Vector3.right, -20f * strength);
                    Turn("LeftForeArm", Vector3.right, -34f * strength);
                    Turn("RightForeArm", Vector3.right, (-34f - 10f * page) * strength);
                    Turn("LeftForeArm", Vector3.up, 24f * strength);
                    Turn("RightForeArm", Vector3.up, (-24f - 26f * page) * strength);
                    Turn("Head", Vector3.right, 22f * strength);
                    Turn("Head", Vector3.up, 7f * Mathf.Sin(at * 1.4f) * strength);
                    break;
                case Habit.Pedal:
                    // Les genoux montent l'un après l'autre, les mains au guidon.
                    float turn = at * 7f;
                    Turn("Spine", Vector3.right, 16f * strength);
                    Turn("LeftArm", Vector3.right, -34f * strength);
                    Turn("RightArm", Vector3.right, -34f * strength);
                    Turn("LeftUpLeg", Vector3.right, (12f - 17f * Mathf.Sin(turn)) * strength);
                    Turn("RightUpLeg", Vector3.right, (12f + 17f * Mathf.Sin(turn)) * strength);
                    Turn("LeftLeg", Vector3.right, 20f * Mathf.Cos(turn) * strength);
                    Turn("RightLeg", Vector3.right, -20f * Mathf.Cos(turn) * strength);
                    break;
                case Habit.Lift:
                    // Les poids montent des épaules jusqu'au-dessus de la tête.
                    float up = 0.5f - 0.5f * Mathf.Cos(at * 2.6f);
                    Turn("Spine", Vector3.right, (-3f - 3f * up) * strength);
                    Turn("RightArm", Vector3.forward, (42f + 92f * up) * strength);
                    Turn("LeftArm", Vector3.forward, (-42f - 92f * up) * strength);
                    Turn("RightForeArm", Vector3.forward, (104f - 80f * up) * strength);
                    Turn("LeftForeArm", Vector3.forward, (-104f + 80f * up) * strength);
                    break;
                case Habit.Drum:
                    // Les mains tombent l'une après l'autre sur la peau, le corps suit.
                    float hit = at * 9f;
                    Turn("Spine", Vector3.right, (12f + 3f * Mathf.Sin(hit)) * strength);
                    Turn("Head", Vector3.right, 8f * Mathf.Sin(hit * 0.5f) * strength);
                    Turn("LeftArm", Vector3.right, -28f * strength);
                    Turn("RightArm", Vector3.right, -28f * strength);
                    Turn("LeftForeArm", Vector3.right, (-48f - 24f * Mathf.Max(0f, Mathf.Sin(hit))) * strength);
                    Turn("RightForeArm", Vector3.right, (-48f - 24f * Mathf.Max(0f, -Mathf.Sin(hit))) * strength);
                    Turn("LeftForeArm", Vector3.up, 24f * strength);
                    Turn("RightForeArm", Vector3.up, -24f * strength);
                    break;
                case Habit.Strum:
                    // La main gauche haute, sur le manche ; la droite gratte devant le ventre.
                    Turn("LeftArm", Vector3.forward, -22f * strength);
                    Turn("LeftArm", Vector3.right, -26f * strength);
                    Turn("LeftForeArm", Vector3.right, (-48f + 5f * Mathf.Sin(at * 2f)) * strength);
                    Turn("RightArm", Vector3.right, -10f * strength);
                    Turn("RightArm", Vector3.forward, 18f * strength);
                    Turn("RightForeArm", Vector3.right, (-36f + 9f * Mathf.Sin(at * 9f)) * strength);
                    Turn("RightForeArm", Vector3.up, -58f * strength);
                    Turn("Head", Vector3.forward, 6f * Mathf.Sin(at * 4.5f) * strength);
                    break;
                case Habit.Sway:
                    // Il se balance en mesure, la tête suit.
                    float rock = Mathf.Sin(at * 3.4f);
                    Turn("Spine", Vector3.forward, 4f * rock * strength);
                    Turn("Head", Vector3.forward, 7f * rock * strength);
                    Turn("Head", Vector3.right, 5f * Mathf.Sin(at * 6.8f) * strength);
                    break;
                case Habit.Listen:
                    // Il hoche la tête par moments.
                    float agree = Mathf.Clamp01(2.5f * Mathf.Sin(at * 1.1f) - 0.8f);
                    Turn("Head", Vector3.right, (3f + 8f * agree * Mathf.Sin(at * 8f)) * strength);
                    Turn("Head", Vector3.forward, 6f * Mathf.Sin(at * 0.6f) * strength);
                    break;
                case Habit.Handle:
                    Handle(strength);
                    break;
                case Habit.Dine:
                case Habit.Lick:
                    // La cuillère va de l'assiette à la bouche ; la glace, elle, reste près des lèvres.
                    float bite = shown == Habit.Lick ? 0.72f + 0.28f * Mathf.Sin(at * 2.4f) : HomeTools.Bite(at);
                    Turn("Spine", Vector3.right, (9f - 4f * bite) * strength);
                    Turn("Head", Vector3.right, (18f - 12f * bite) * strength);
                    Turn("RightArm", Vector3.right, (-34f - 14f * bite) * strength);
                    Turn("RightForeArm", Vector3.right, (-52f - 70f * bite) * strength);
                    Turn("RightForeArm", Vector3.up, (-16f - 12f * bite) * strength);
                    if (shown == Habit.Lick) break;
                    Turn("LeftArm", Vector3.right, -26f * strength);
                    Turn("LeftForeArm", Vector3.right, -52f * strength);
                    Turn("LeftForeArm", Vector3.up, 26f * strength);
                    break;
                case Habit.Sip:
                    // La tasse attend devant lui, puis monte : la tête part un peu en arrière.
                    float sip = HomeTools.Sip(at);
                    Turn("Head", Vector3.right, (8f - 18f * sip) * strength);
                    Turn("RightArm", Vector3.right, (-26f - 22f * sip) * strength);
                    Turn("RightForeArm", Vector3.right, (-58f - 62f * sip) * strength);
                    Turn("RightForeArm", Vector3.up, (-14f - 14f * sip) * strength);
                    break;
                case Habit.Feed:
                    // Le bras au-dessus de l'eau, les doigts qui émiettent.
                    float crumb = Mathf.Sin(at * 12f);
                    Turn("Spine", Vector3.right, 9f * strength);
                    Turn("Head", Vector3.right, 20f * strength);
                    Turn("RightArm", Vector3.right, (-74f + 3f * crumb) * strength);
                    Turn("RightForeArm", Vector3.right, (-38f + 5f * crumb) * strength);
                    Turn("RightForeArm", Vector3.up, (-10f + 12f * Mathf.Sin(at * 0.9f)) * strength);
                    Turn("LeftArm", Vector3.right, -22f * strength);
                    Turn("LeftForeArm", Vector3.right, -70f * strength);
                    Turn("LeftForeArm", Vector3.up, 24f * strength);
                    break;
                case Habit.Admire:
                    // Une main au menton, l'autre sous le coude ; la tête penche d'un côté puis de l'autre.
                    Turn("RightArm", Vector3.right, -34f * strength);
                    Turn("RightForeArm", Vector3.right, -116f * strength);
                    Turn("RightForeArm", Vector3.up, -34f * strength);
                    Turn("LeftArm", Vector3.right, -24f * strength);
                    Turn("LeftForeArm", Vector3.right, -66f * strength);
                    Turn("LeftForeArm", Vector3.up, 62f * strength);
                    Turn("Head", Vector3.forward, 9f * Mathf.Sin(at * 0.5f) * strength);
                    Turn("Head", Vector3.right, (-5f + 4f * Mathf.Sin(at * 0.34f)) * strength);
                    Turn("Spine", Vector3.forward, 2.5f * Mathf.Sin(at * 0.5f) * strength);
                    break;
                case Habit.Water:
                    // L'arrosoir penche, se balance au-dessus du pot, puis se redresse.
                    float pour = HomeTools.Pour(at);
                    Turn("Spine", Vector3.right, (6f + 8f * pour) * strength);
                    Turn("Head", Vector3.right, 20f * strength);
                    Turn("RightArm", Vector3.right, (-34f - 14f * pour) * strength);
                    Turn("RightForeArm", Vector3.right, (-46f + 8f * pour) * strength);
                    Turn("RightForeArm", Vector3.up, (-14f + 11f * Mathf.Sin(at * 1.7f) * pour) * strength);
                    Turn("LeftArm", Vector3.forward, -12f * strength);
                    break;
                case Habit.Groom:
                    // Le peigne descend le long des cheveux, la tête tourne pour se voir des deux côtés.
                    float stroke = Mathf.Repeat(at, 1.5f) / 1.5f;
                    Turn("Head", Vector3.up, 22f * Mathf.Sin(at * 0.55f) * strength);
                    Turn("Head", Vector3.forward, -7f * strength);
                    Turn("RightArm", Vector3.right, (-104f + 26f * stroke) * strength);
                    Turn("RightArm", Vector3.forward, 10f * strength);
                    Turn("RightForeArm", Vector3.right, (-112f + 18f * stroke) * strength);
                    Turn("RightForeArm", Vector3.up, -54f * strength);
                    break;
                case Habit.Wipe:
                    // Le chiffon fait de grands ronds.
                    Turn("Spine", Vector3.right, 5f * strength);
                    Turn("Spine", Vector3.up, 6f * Mathf.Sin(at * 2.6f) * strength);
                    Turn("RightArm", Vector3.right, (-62f + 11f * Mathf.Cos(at * 5.2f)) * strength);
                    Turn("RightForeArm", Vector3.right, (-30f - 9f * Mathf.Cos(at * 5.2f)) * strength);
                    Turn("RightForeArm", Vector3.up, (-6f + 20f * Mathf.Sin(at * 5.2f)) * strength);
                    Turn("LeftArm", Vector3.forward, -14f * strength);
                    break;
                case Habit.Iron:
                    // La main gauche tend le tissu, le fer va et vient.
                    float glide = Mathf.Sin(at * 1.9f);
                    Turn("Spine", Vector3.right, 11f * strength);
                    Turn("Head", Vector3.right, 20f * strength);
                    Turn("Head", Vector3.up, 9f * glide * strength);
                    Turn("RightArm", Vector3.right, -32f * strength);
                    Turn("RightForeArm", Vector3.right, -48f * strength);
                    Turn("RightForeArm", Vector3.up, (-8f + 27f * glide) * strength);
                    Turn("LeftArm", Vector3.right, -26f * strength);
                    Turn("LeftForeArm", Vector3.right, -50f * strength);
                    Turn("LeftForeArm", Vector3.up, 12f * strength);
                    break;
                case Habit.Write:
                    // Debout, la main écrit à hauteur des yeux ; assis, elle dessine devant lui.
                    bool isStanding = IsStanding;
                    float scribble = Mathf.Sin(at * 9f), line = Mathf.Repeat(at, 4f) / 4f;
                    Turn("Head", Vector3.right, (isStanding ? -4f : 22f) * strength);
                    Turn("RightArm", Vector3.right, (isStanding ? -84f : -30f) * strength);
                    Turn("RightForeArm", Vector3.right, ((isStanding ? -44f : -52f) + 3f * scribble) * strength);
                    Turn("RightForeArm", Vector3.up, (-26f + 32f * line + 3f * scribble) * strength);
                    if (isStanding) break;
                    Turn("LeftArm", Vector3.right, -24f * strength);
                    Turn("LeftForeArm", Vector3.right, -54f * strength);
                    Turn("LeftForeArm", Vector3.up, 34f * strength);
                    break;
                case Habit.Breeze:
                    // Les bras un peu écartés, la tête en arrière, il profite de l'air.
                    Turn("Spine", Vector3.right, (-6f + 1.5f * breath) * strength);
                    Turn("Head", Vector3.right, -14f * strength);
                    Turn("Head", Vector3.up, 12f * Mathf.Sin(at * 0.7f) * strength);
                    Turn("LeftArm", Vector3.forward, (-26f - 3f * breath) * strength);
                    Turn("RightArm", Vector3.forward, (26f + 3f * breath) * strength);
                    break;
                case Habit.Tidy:
                    // Il se penche, prend, se relève et range.
                    float stoop = 0.5f - 0.5f * Mathf.Cos(at * 1.6f);
                    Turn("Spine", Vector3.right, (4f + 30f * stoop) * strength);
                    Turn("Head", Vector3.right, 10f * strength);
                    foreach (string arm in Sides)
                    {
                        Turn(arm + "Arm", Vector3.right, (-58f + 24f * stoop) * strength);
                        Turn(arm + "ForeArm", Vector3.right, (-50f + 30f * stoop) * strength);
                        Turn(arm + "ForeArm", Vector3.up, (arm == "Left" ? 14f : -14f) * strength);
                    }
                    break;
                case Habit.Serve:
                    // L'assiette dans la main gauche ; la droite puise devant et verse dedans.
                    float scoop = HomeTools.Scoop(at);
                    Turn("Spine", Vector3.right, (14f - 8f * scoop) * strength);
                    Turn("Spine", Vector3.up, (-6f + 10f * scoop) * strength);
                    Turn("Head", Vector3.right, 20f * strength);
                    Turn("LeftArm", Vector3.right, -20f * strength);
                    Turn("LeftForeArm", Vector3.right, -60f * strength);
                    Turn("LeftForeArm", Vector3.up, 34f * strength);
                    Turn("RightArm", Vector3.right, (-50f + 20f * scoop) * strength);
                    Turn("RightForeArm", Vector3.right, (-30f - 42f * scoop) * strength);
                    Turn("RightForeArm", Vector3.up, (-10f - 46f * scoop) * strength);
                    break;
                case Habit.Carry:
                    // L'assiette à deux mains devant la poitrine, les yeux dessus de temps en temps.
                    Turn("Spine", Vector3.right, -2f * strength);
                    Turn("Head", Vector3.right, (5f + 9f * Mathf.Clamp01(2f * Mathf.Sin(at * 1.2f) - 0.6f)) * strength);
                    foreach (string arm in Sides)
                    {
                        Turn(arm + "Arm", Vector3.right, -16f * strength);
                        Turn(arm + "ForeArm", Vector3.right, -62f * strength);
                        Turn(arm + "ForeArm", Vector3.up, (arm == "Left" ? 30f : -30f) * strength);
                    }
                    break;
                case Habit.Scrub:
                    // La gauche tient l'assiette, l'éponge tourne dessus ; puis les deux mains plongent pour rincer.
                    float rinse = HomeTools.Rinse(at), round = at * 7.5f, rubs = 1f - rinse;
                    Turn("Spine", Vector3.right, (17f + 19f * rinse) * strength);
                    Turn("Spine", Vector3.forward, 1.6f * Mathf.Sin(round) * rubs * strength);
                    Turn("Head", Vector3.right, (18f - 6f * rinse) * strength);
                    Turn("LeftArm", Vector3.right, (-24f - 14f * rinse) * strength);
                    Turn("LeftForeArm", Vector3.right, (-46f + 42f * rinse + 5f * rinse * Mathf.Sin(at * 9f)) * strength);
                    Turn("LeftForeArm", Vector3.up, (38f - 10f * rinse) * strength);
                    Turn("RightArm", Vector3.right, (-26f + 4f * Mathf.Sin(round) * rubs - 12f * rinse) * strength);
                    Turn("RightForeArm", Vector3.right, (-50f + 6f * Mathf.Sin(round) * rubs + 46f * rinse) * strength);
                    Turn("RightForeArm", Vector3.up, (-62f + 7f * Mathf.Cos(round) * rubs + 14f * rinse) * strength);
                    break;
                case Habit.Meditate:
                    // Les mains jointes devant la poitrine, le souffle lent.
                    float calm = Mathf.Sin(at * 0.8f);
                    Turn("Spine", Vector3.right, 2f * calm * strength);
                    Turn("Head", Vector3.right, 16f * strength);
                    foreach (string arm in Sides)
                    {
                        Turn(arm + "Arm", Vector3.right, (-24f - 2f * calm) * strength);
                        Turn(arm + "ForeArm", Vector3.right, -98f * strength);
                        Turn(arm + "ForeArm", Vector3.up, (arm == "Left" ? 40f : -40f) * strength);
                    }
                    break;
                case Habit.Shadow:
                    // Les deux mains réunies battent des ailes.
                    float wing = Mathf.Sin(at * 7f);
                    Turn("Head", Vector3.up, 16f * Mathf.Sin(at * 0.8f) * strength);
                    foreach (string arm in Sides)
                    {
                        float way = arm == "Left" ? 1f : -1f;
                        Turn(arm + "Arm", Vector3.right, (-58f + 8f * Mathf.Sin(at * 1.1f)) * strength);
                        Turn(arm + "ForeArm", Vector3.right, (-48f - 6f * wing) * strength);
                        Turn(arm + "ForeArm", Vector3.up, way * (34f + 14f * wing) * strength);
                    }
                    break;
                case Habit.Screw:
                    // Un bras levé, le poignet qui tourne.
                    Turn("Head", Vector3.right, -16f * strength);
                    Turn("RightArm", Vector3.right, -112f * strength);
                    Turn("RightForeArm", Vector3.right, (-28f + 4f * Mathf.Sin(at * 5f)) * strength);
                    Turn("RightHand", Vector3.up, 34f * Mathf.Sin(at * 5f) * strength);
                    Turn("LeftArm", Vector3.forward, -10f * strength);
                    break;
                case Habit.Browse:
                    // Le magazine ouvert à hauteur de poitrine, une page qui tourne de temps en temps.
                    float leaf = Mathf.Clamp01(8f * Mathf.Sin(at * 1.1f) - 7f);
                    Turn("Head", Vector3.right, 22f * strength);
                    Turn("Head", Vector3.up, 7f * Mathf.Sin(at * 1.4f) * strength);
                    Turn("LeftArm", Vector3.right, -24f * strength);
                    Turn("RightArm", Vector3.right, -24f * strength);
                    Turn("LeftForeArm", Vector3.right, -58f * strength);
                    Turn("RightForeArm", Vector3.right, (-58f - 10f * leaf) * strength);
                    Turn("LeftForeArm", Vector3.up, 22f * strength);
                    Turn("RightForeArm", Vector3.up, (-22f - 26f * leaf) * strength);
                    break;
                case Habit.Spin:
                    // Devant l'armoire : il se tourne d'un côté, de l'autre, et tire sur ses manches.
                    float pose = Mathf.Sin(at * 1.2f);
                    Turn("Hips", Vector3.up, 38f * pose * strength);
                    Turn("Head", Vector3.up, -30f * pose * strength);
                    Turn("LeftArm", Vector3.forward, (-18f - 16f * Mathf.Max(0f, pose)) * strength);
                    Turn("RightArm", Vector3.forward, (18f + 16f * Mathf.Max(0f, -pose)) * strength);
                    Turn("LeftForeArm", Vector3.right, -62f * Mathf.Max(0f, pose) * strength);
                    Turn("RightForeArm", Vector3.right, -62f * Mathf.Max(0f, -pose) * strength);
                    break;
            }
        }

        /// <summary>Debout : les genoux sont sous les hanches, pas devant.</summary>
        bool IsStanding => !bones.TryGetValue("LeftUpLeg", out Transform thigh) || !bones.TryGetValue("LeftLeg", out Transform knee) || thigh.position.y - knee.position.y > 0.2f;

        /// <summary>Un bras qui se savonne.</summary>
        /// <param name="high">1 : la main est dans les cheveux ; 0 : devant l'épaule d'en face.</param>
        void Scrub(string side, float sign, float high, float rub, float strength)
        {
            Turn(side + "Arm", Vector3.forward, sign * 4f * high * strength);
            Turn(side + "Arm", Vector3.right, (-46f - 62f * high + 3f * rub) * strength);
            Turn(side + "ForeArm", Vector3.right, (-70f - 48f * high + 9f * rub) * strength);
            Turn(side + "ForeArm", Vector3.up, sign * (-54f * (1f - high) - 80f * high + 8f * rub) * strength);
        }

        /// <summary>Le bras gauche fait le berceau, la main droite soutient.</summary>
        void Cradle(float strength)
        {
            Turn("LeftArm", Vector3.right, -22f * strength);
            Turn("RightArm", Vector3.right, -22f * strength);
            Turn("LeftForeArm", Vector3.right, -72f * strength);
            Turn("RightForeArm", Vector3.right, -72f * strength);
            Turn("LeftForeArm", Vector3.up, 52f * strength);
            Turn("RightForeArm", Vector3.up, -52f * strength);
            Turn("Head", Vector3.right, 14f * strength);
        }

        /// <summary>Les deux mains travaillent à hauteur de taille, le regard dessus.</summary>
        void Handle(float strength)
        {
            float left = Mathf.Sin(Time.time * 4.2f), right = Mathf.Sin(Time.time * 5.1f + 1f);
            Turn("LeftArm", Vector3.right, (-24f + 3f * left) * strength);
            Turn("RightArm", Vector3.right, (-26f + 4f * right) * strength);
            Turn("LeftForeArm", Vector3.right, (-54f + 7f * left) * strength);
            Turn("RightForeArm", Vector3.right, (-56f + 9f * right) * strength);
            Turn("LeftForeArm", Vector3.up, (24f + 5f * right) * strength);
            Turn("RightForeArm", Vector3.up, (-24f + 7f * left) * strength);
            Turn("Head", Vector3.right, 16f * strength);
        }

        /// <summary>Les bras pendent vers l'avant et les poignets se touchent, à la ceinture.</summary>
        void JoinHands(float strength)
        {
            Turn("LeftArm", Vector3.right, -20f * strength);
            Turn("RightArm", Vector3.right, -20f * strength);
            Turn("LeftForeArm", Vector3.right, -40f * strength);
            Turn("RightForeArm", Vector3.right, -40f * strength);
            Turn("LeftForeArm", Vector3.up, 42f * strength);
            Turn("RightForeArm", Vector3.up, -42f * strength);
            Turn("Head", Vector3.right, 8f * strength);
        }

        void Pose(Gesture shown, float at, float strength)
        {
            // Avec un bébé dans les bras, on rit et on refuse sans les mains.
            float free = strength * (1f - hold);
            switch (shown)
            {
                case Gesture.Wave:
                    // Le bras droit monte sur le côté, puis l'avant-bras se balance.
                    Turn("RightArm", Vector3.forward, 105f * strength);
                    Turn("RightForeArm", Vector3.forward, (55f + 26f * Mathf.Sin(at * 11f)) * strength);
                    Turn("Head", Vector3.forward, 5f * strength);
                    break;
                case Gesture.Dance:
                    // Les coudes pliés devant soi, les bras battent chacun leur tour.
                    float beat = at * 6.4f, sway = Mathf.Sin(beat);
                    Turn("Hips", Vector3.up, 12f * sway * strength);
                    Turn("Spine", Vector3.forward, 10f * sway * strength);
                    Turn("Head", Vector3.forward, -9f * sway * strength);
                    Turn("RightArm", Vector3.forward, (24f + 12f * sway) * strength);
                    Turn("LeftArm", Vector3.forward, (-24f + 12f * sway) * strength);
                    Turn("RightForeArm", Vector3.right, (-95f - 30f * sway) * strength);
                    Turn("LeftForeArm", Vector3.right, (-95f + 30f * sway) * strength);
                    break;
                case Gesture.Laugh:
                    // Le buste part en arrière et tressaute, une main sur le ventre.
                    float shake = Mathf.Sin(at * 17f);
                    Turn("Spine", Vector3.right, (-7f + 2.5f * shake) * strength);
                    Turn("Head", Vector3.right, (-13f + 3f * shake) * strength);
                    Turn("RightArm", Vector3.right, 12f * free);
                    Turn("RightArm", Vector3.forward, 14f * free);
                    Turn("RightForeArm", Vector3.right, -72f * free);
                    Turn("RightForeArm", Vector3.up, -66f * free);
                    break;
                case Gesture.HoldHand:
                    // Face à face, chacun tend la main droite.
                    Turn("RightArm", Vector3.right, -38f * strength);
                    Turn("RightForeArm", Vector3.right, -34f * strength);
                    Turn("Head", Vector3.forward, 7f * strength);
                    break;
                case Gesture.Hug:
                    // Les deux bras se referment devant soi.
                    Turn("Spine", Vector3.right, 9f * strength);
                    Turn("RightArm", Vector3.right, -72f * strength);
                    Turn("LeftArm", Vector3.right, -72f * strength);
                    Turn("RightForeArm", Vector3.up, -38f * strength);
                    Turn("LeftForeArm", Vector3.up, 38f * strength);
                    Turn("Head", Vector3.forward, 10f * strength);
                    break;
                case Gesture.CheekKiss:
                    // Le buste se penche, la tête passe sur le côté.
                    Turn("Spine", Vector3.right, 14f * strength);
                    Turn("Head", Vector3.up, 16f * strength);
                    Turn("Head", Vector3.forward, 8f * strength);
                    break;
                case Gesture.Clap:
                    // Les avant-bras devant soi se rejoignent, puis s'écartent.
                    float open = 0.5f + 0.5f * Mathf.Sin(at * 15f);
                    Turn("RightArm", Vector3.right, -38f * strength);
                    Turn("LeftArm", Vector3.right, -38f * strength);
                    Turn("RightForeArm", Vector3.right, -58f * strength);
                    Turn("LeftForeArm", Vector3.right, -58f * strength);
                    Turn("RightForeArm", Vector3.up, (-36f + 24f * open) * strength);
                    Turn("LeftForeArm", Vector3.up, (36f - 24f * open) * strength);
                    break;
                case Gesture.Point:
                    // Le bras droit se tend devant lui et insiste un peu.
                    Turn("Spine", Vector3.up, -10f * strength);
                    Turn("RightArm", Vector3.right, (-84f + 4f * Mathf.Sin(at * 7f)) * strength);
                    Turn("Head", Vector3.up, 8f * strength);
                    break;
                case Gesture.HandsUp:
                    // Chaque bras tourne sur lui-même en montant : les paumes regardent devant.
                    Turn("RightArm", Vector3.up, 40f * strength);
                    Turn("LeftArm", Vector3.up, -40f * strength);
                    Turn("RightForeArm", Vector3.up, 45f * strength);
                    Turn("LeftForeArm", Vector3.up, -45f * strength);
                    Turn("RightArm", Vector3.forward, 100f * strength);
                    Turn("LeftArm", Vector3.forward, -100f * strength);
                    Turn("RightForeArm", Vector3.forward, 62f * strength);
                    Turn("LeftForeArm", Vector3.forward, -62f * strength);
                    break;
                case Gesture.Anger:
                    // Une main sur la hanche, l'autre secouée devant soi, le buste en avant.
                    float jolt = Mathf.Sin(at * 13f);
                    Turn("Spine", Vector3.right, (8f + 2f * jolt) * strength);
                    Turn("LeftArm", Vector3.forward, -34f * strength);
                    Turn("LeftForeArm", Vector3.forward, 78f * strength);
                    Turn("LeftHand", Vector3.forward, -40f * strength);
                    Turn("RightArm", Vector3.right, -46f * strength);
                    Turn("RightForeArm", Vector3.right, (-74f + 20f * jolt) * strength);
                    Turn("Head", Vector3.up, 7f * Mathf.Sin(at * 6.5f) * strength);
                    break;
                case Gesture.OnPhone:
                    // La main droite à l'oreille, la tête penchée dessus ; il se balance en parlant.
                    float talk = Mathf.Sin(at * 2.1f);
                    Turn("Spine", Vector3.up, 6f * talk * strength);
                    Turn("RightArm", Vector3.right, -40f * strength);
                    Turn("RightArm", Vector3.forward, 48f * strength);
                    Turn("RightForeArm", Vector3.right, -146f * strength);
                    Turn("RightForeArm", Vector3.forward, 68f * strength);
                    Turn("Head", Vector3.forward, -9f * strength);
                    Turn("Head", Vector3.right, (5f + 3f * Mathf.Sin(at * 3.3f)) * strength);
                    break;
                case Gesture.Lean:
                    // Le bassin et le dos partent en arrière, une jambe avance et plie, les bras se croisent. Il n'y a pas forcément de mur.
                    Turn("Hips", Vector3.right, -6f * strength);
                    Turn("Spine", Vector3.right, -4f * strength);
                    Turn("Head", Vector3.right, 9f * strength);
                    Turn("LeftFoot", Vector3.right, 6f * strength);
                    Turn("RightUpLeg", Vector3.right, -24f * strength);
                    Turn("RightLeg", Vector3.right, 38f * strength);
                    Turn("RightArm", Vector3.right, -16f * strength);
                    Turn("LeftArm", Vector3.right, -30f * strength);
                    Turn("RightForeArm", Vector3.right, -56f * strength);
                    Turn("LeftForeArm", Vector3.right, -56f * strength);
                    Turn("RightForeArm", Vector3.up, -80f * strength);
                    Turn("LeftForeArm", Vector3.up, 88f * strength);
                    break;
                case Gesture.Beckon:
                    // Le bras tendu, la paume vers le bas : l'avant-bras et la main ramènent l'autre vers soi.
                    float pull = 0.5f + 0.5f * Mathf.Sin(at * 9f);
                    Turn("RightArm", Vector3.up, -25f * strength);
                    Turn("RightForeArm", Vector3.up, -30f * strength);
                    Turn("RightHand", Vector3.up, -30f * strength);
                    Turn("RightArm", Vector3.right, -58f * strength);
                    Turn("RightForeArm", Vector3.right, (-58f + 24f * pull) * strength);
                    Turn("RightHand", Vector3.right, (-10f + 62f * pull) * strength);
                    break;
                case Gesture.Bow:
                    // Le bassin et le dos plient, les jambes et les bras restent d'aplomb.
                    Turn("Hips", Vector3.right, 16f * strength);
                    Turn("LeftUpLeg", Vector3.right, -16f * strength);
                    Turn("RightUpLeg", Vector3.right, -16f * strength);
                    Turn("Spine", Vector3.right, 14f * strength);
                    Turn("Spine1", Vector3.right, 10f * strength);
                    Turn("Head", Vector3.right, 10f * strength);
                    Turn("LeftArm", Vector3.right, -38f * strength);
                    Turn("RightArm", Vector3.right, -38f * strength);
                    break;
                default:
                    // Il baisse la tête et fait non, de la tête et de la main.
                    float no = Mathf.Sin(at * 8f);
                    Turn("Spine", Vector3.right, 5f * strength);
                    Turn("Head", Vector3.right, 10f * strength);
                    Turn("Head", Vector3.up, 21f * no * strength);
                    Turn("RightForeArm", Vector3.up, -65f * free);
                    Turn("RightArm", Vector3.right, -34f * free);
                    Turn("RightForeArm", Vector3.right, -92f * free);
                    Turn("RightHand", Vector3.right, -48f * free);
                    Turn("RightForeArm", Vector3.forward, 20f * no * free);
                    break;
            }
        }

        /// <param name="axis">Axe du corps : X vers sa droite, Y vers le haut, Z devant lui.</param>
        void Turn(string bone, Vector3 axis, float degrees)
        {
            if (!bones.TryGetValue(bone, out Transform target)) return;
            target.rotation = Quaternion.AngleAxis(degrees, transform.rotation * axis) * target.rotation;
        }
    }
}
