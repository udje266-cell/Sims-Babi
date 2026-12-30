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
        const float Ease = 0.3f, SlowEase = 0.6f;

        /// <summary>Durée de chaque geste, dans l'ordre de Gesture.</summary>
        static readonly float[] Seconds = { 2.4f, 7f, 2.8f, 2.6f, 3.2f, 3f, 2f, 3.2f, 2.8f, 4f, 3.2f, 6f, 6f, 2.8f, 2.6f, 2.6f };

        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        Gesture gesture;
        Duet duet;
        float time;
        bool isHolding, isGesturing, isCuffed, isWorking;
        float hold, cuff, work;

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
            hold = Mathf.MoveTowards(hold, isHolding ? 1f : 0f, Time.deltaTime / Ease);
            if (hold > 0f) Cradle(Mathf.SmoothStep(0f, 1f, hold));
            work = Mathf.MoveTowards(work, isWorking ? 1f : 0f, Time.deltaTime / Ease);
            if (work > 0f) Handle(Mathf.SmoothStep(0f, 1f, work));
            cuff = Mathf.MoveTowards(cuff, isCuffed ? 1f : 0f, Time.deltaTime / Ease);
            if (cuff > 0f) JoinHands(Mathf.SmoothStep(0f, 1f, cuff));
            else if (hold <= 0f && work <= 0f && !isWorking && !isGesturing && !isHolding && !isCuffed) enabled = false;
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
