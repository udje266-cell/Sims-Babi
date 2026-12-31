using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Entrer dans une piscine ou un jacuzzi et en sortir : plonger, sauter ou enjamber le rebord. Personne ne marche sur l'eau.
    /// Donne à chaque instant la place des pieds et la position du corps, dans le repère de la maison.
    /// </summary>
    public sealed class Bathing
    {
        /// <summary>Hauteur des hanches, debout : le corps bascule autour d'elles.</summary>
        const float Hips = 0.95f;

        const float Ready = 0.55f, Flight = 0.62f, Under = 0.95f, StepIn = 1.7f, RiseSeconds = 1.05f, SwimSpeed = 1.15f;

        readonly Vector3 edge, place, inward;
        readonly float floor, water, entry;
        readonly bool isTub, isDive;
        bool isWet;

        public static bool Is(Furniture item) => item.Definition.IsPool || item.Definition.Id == "jacuzzi";

        /// <summary>Le bord où l'on arrive, à sec.</summary>
        public Vector3 Edge => edge;
        public Quaternion Facing => Quaternion.LookRotation(inward);

        /// <param name="from">D'où il arrive : il prend le bord le plus proche.</param>
        /// <param name="swims">Pour nager, il plonge ; pour se baigner, il saute.</param>
        public Bathing(Furniture item, Vector3 from, Vector3 newPlace, float newFloor, bool swims)
        {
            isTub = !item.Definition.IsPool;
            isDive = swims;
            floor = newFloor;
            place = newPlace;
            Vector3 center = Shapes.CenterOf(item);
            center.y = floor;
            float halfX = item.SizeX / 2f, halfZ = item.SizeY / 2f, dry = isTub ? 0.22f : 0.14f;
            Vector3 way = from - center;
            bool alongX = Mathf.Abs(way.x) - halfX > Mathf.Abs(way.z) - halfZ;
            float margin = isTub ? 0.6f : 0.7f;
            inward = alongX ? new Vector3(way.x < 0f ? 1f : -1f, 0f, 0f) : new Vector3(0f, 0f, way.z < 0f ? 1f : -1f);
            edge = alongX ? center + new Vector3(-inward.x * (halfX + dry), 0f, Mathf.Clamp(way.z, margin - halfZ, halfZ - margin))
                : center + new Vector3(Mathf.Clamp(way.x, margin - halfX, halfX - margin), 0f, -inward.z * (halfZ + dry));
            // Entré assez loin du bord, sans toucher celui d'en face.
            entry = Mathf.Min(isDive ? 2.1f : 1.15f, (alongX ? item.SizeX : item.SizeY) * 0.62f);
            water = floor + (isTub ? 0.79f : 0.06f);
        }

        /// <summary>Du bord jusqu'à sa place dans l'eau. Vrai une fois arrivé.</summary>
        public bool GoIn(float time, ClipPlayer player, ref Vector3 at, ref Quaternion facing, System.Action<Vector3, float> splash)
        {
            if (time <= 0f) isWet = false;
            if (isTub) return StepOver(time / StepIn, edge, place, player, ref at, ref facing, splash);
            Vector3 dry = edge + Vector3.up * Hips, wet = edge + inward * entry;
            wet.y = water + (isDive ? 0f : 0.55f);
            Quaternion straight = Facing;
            if (time < Ready)
            {
                // Les bras se lèvent, le corps se penche au-dessus de l'eau.
                float share = Mathf.SmoothStep(0f, 1f, time / Ready);
                player.Do(isDive ? Habit.Dive : Habit.None);
                player.Play("Idle");
                Hold(dry + inward * (0.12f * share), isDive ? 24f * share : 5f * share, straight, ref at, ref facing);
                return false;
            }
            time -= Ready;
            if (time < Flight)
            {
                float share = time / Flight;
                Vector3 hips = Vector3.Lerp(dry + inward * 0.12f, wet, share) + Vector3.up * (4f * 0.42f * share * (1f - share));
                // Tête la première, le corps suit la courbe ; sinon il tombe droit, les pieds devant.
                Hold(hips, isDive ? Mathf.Lerp(24f, 128f, Mathf.SmoothStep(0f, 1f, share)) : -8f * Mathf.Sin(share * Mathf.PI), straight, ref at, ref facing);
                // Les mains touchent l'eau avant les hanches.
                if (!isWet && share > 0.72f) Wet(edge + inward * (entry + (isDive ? 0.35f : 0f)), 1f, splash);
                return false;
            }
            time -= Flight;
            if (time < Under)
            {
                float share = time / Under;
                player.Do(Habit.None);
                player.Play(isDive ? "Swim" : "Float");
                // Il disparaît, glisse sous l'eau et ressort à sa place.
                Vector3 feet = Vector3.Lerp(new Vector3(wet.x, floor - 2.3f, wet.z), place, Mathf.SmoothStep(0f, 1f, share));
                at = feet;
                facing = straight;
                return false;
            }
            at = place;
            return true;
        }

        /// <summary>De sa place jusqu'au bord. Vrai une fois les pieds au sec.</summary>
        public bool GetOut(ref float time, float seconds, ClipPlayer player, ref Vector3 at, ref Quaternion facing, System.Action<Vector3, float> splash)
        {
            player.Do(Habit.None);
            if (isTub) return StepOver(time / StepIn, place, edge, player, ref at, ref facing, null);
            Vector3 foot = edge + inward * 0.55f;
            foot.y = place.y;
            Vector3 way = foot - at;
            way.y = 0f;
            if (!isWet)
            {
                // D'abord nager jusqu'au bord.
                time = 0f;
                if (way.magnitude > 0.06f)
                {
                    player.Play("Swim");
                    at = Vector3.MoveTowards(at, foot, SwimSpeed * seconds);
                    facing = Quaternion.Slerp(facing, Quaternion.LookRotation(way), 1f - Mathf.Exp(-8f * seconds));
                    return false;
                }
                Wet(new Vector3(foot.x, 0f, foot.z), 0.3f, splash);
            }
            // Puis il se hisse : le corps monte d'abord, les jambes passent ensuite.
            float share = Mathf.Clamp01(time / RiseSeconds), up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(share * 1.35f)), over = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(share * 1.8f - 0.8f));
            Vector3 hips = Vector3.Lerp(foot, edge, over);
            hips.y = Mathf.Lerp(foot.y, edge.y, up) + Hips;
            player.Play(share < 0.6f ? "Float" : "Idle");
            Hold(hips, 26f * Mathf.Sin(share * Mathf.PI), Quaternion.LookRotation(-inward), ref at, ref facing);
            return share >= 1f;
        }

        /// <summary>On repart du début : prêt à ressortir.</summary>
        public void Leave() => isWet = false;

        /// <summary>Le jacuzzi dépasse du sol : on lève les pieds au-dessus du rebord, puis on se laisse descendre.</summary>
        bool StepOver(float share, Vector3 from, Vector3 to, ClipPlayer player, ref Vector3 at, ref Quaternion facing, System.Action<Vector3, float> splash)
        {
            share = Mathf.Clamp01(share);
            bool goesIn = to == place;
            // Le même chemin dans les deux sens : du sol au rebord, puis du rebord à la banquette. Passé le rebord, il s'enfonce tout de suite.
            float inside = goesIn ? share : 1f - share, sink = Mathf.Clamp01((inside - 0.4f) / 0.6f);
            Vector3 rim = edge + inward * 0.42f;
            rim.y = floor + 0.86f;
            if (inside < 0.4f)
            {
                at = Vector3.Lerp(edge, rim, Mathf.SmoothStep(0f, 1f, inside / 0.4f));
                at.y = Mathf.Lerp(edge.y, rim.y, Mathf.SmoothStep(0f, 1f, inside / 0.28f));
            }
            else
            {
                at = Vector3.Lerp(rim, place, Mathf.SmoothStep(0f, 1f, sink));
                at.y = Mathf.Lerp(rim.y, place.y, Mathf.SmoothStep(0f, 1f, sink * 1.6f));
            }
            Vector3 way = to - from;
            way.y = 0f;
            facing = Quaternion.Slerp(facing, Quaternion.LookRotation(way), 0.2f);
            player.Play(share < 0.75f ? "Walk" : "Idle", 0.7f);
            if (goesIn && !isWet && share > 0.5f) Wet(new Vector3(at.x, 0f, at.z), 0.25f, splash);
            return share >= 1f;
        }

        void Wet(Vector3 where, float force, System.Action<Vector3, float> splash)
        {
            isWet = true;
            where.y = water + 0.02f;
            splash?.Invoke(where, force);
        }

        /// <summary>Le corps penché vers l'avant, autour des hanches.</summary>
        static void Hold(Vector3 hips, float pitch, Quaternion straight, ref Vector3 at, ref Quaternion facing)
        {
            facing = straight * Quaternion.Euler(pitch, 0f, 0f);
            at = hips - facing * Vector3.up * Hips;
        }
    }
}
