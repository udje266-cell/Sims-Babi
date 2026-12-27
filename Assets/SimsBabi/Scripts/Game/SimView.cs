using System;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Affiche un habitant à partir de son état dans le monde.</summary>
    public sealed class SimView : MonoBehaviour
    {
        // Hauteur du bassin assis dans l'animation, et hauteur d'assise des meubles.
        const float SitDrop = 0.02f;
        const float MattressHeight = 0.52f;

        /// <summary>Bébé posé sur la couette de son lit à barreaux, sur le petit matelas du couffin, ou dans les bras.</summary>
        const float CribHeight = 0.44f, BasketHeight = 0.12f, ArmsHeight = 0.68f, ArmsReach = 0.23f;
        const float AdultHeight = 1.7f;

        ClipPlayer player;
        Transform body;
        Shapes shapes;
        PlayerLook childLook;
        bool isInUniform;

        // Le bébé : ses deux modèles, et son couffin tant qu'il n'a pas de lit.
        GameObject awake, asleep, basket;
        float breath;
        bool isShown = true;
        float floor;

        // Dans le colimaçon, on tourne autour du mât au lieu de marcher tout droit.
        bool isOnSpiral;
        Vector3 spiral, spiralFacing;

        public SimAgent Sim { get; private set; }

        public bool IsBaby => Sim.IsChild && Sim.Child.Stage == ChildStage.Baby;

        public void Initialize(SimAgent sim, PlayerLook look, Shapes newShapes)
        {
            Sim = sim;
            shapes = newShapes;
            body = new GameObject("Corps").transform;
            body.SetParent(transform, false);
            if (IsBaby)
            {
                basket = shapes.AddModel(body, "couffin", Vector3.zero);
                awake = AddBaby("bebe", look);
                asleep = AddBaby("bebe_dort", look);
                return;
            }
            if (sim.IsChild) childLook = look;
            player = Look.Create(look, body, shapes, false, 0f, sim.Child);
            Refresh(1f);
        }

        GameObject AddBaby(string model, PlayerLook look) => shapes.AddModel(body, model, Vector3.zero, 0f, made =>
        {
            shapes.Tint(made, "peau", ChildBody.PlainSkin(look));
            shapes.Tint(made, "pastel", ChildBody.OnesieOf(Sim.Child));
        });

        /// <summary>Un enfant met son uniforme les jours d'école.</summary>
        public void SetUniform(bool wearsUniform)
        {
            if (player == null || isInUniform == wearsUniform) return;
            isInUniform = wearsUniform;
            var person = player.Body.GetComponent<Person>();
            person.SetChild(Sim.Child, isInUniform);
            person.Show(childLook);
        }

        /// <summary>Le bébé dort dans son lit, ou dans un couffin ; quand on s'en occupe, il est dans les bras.</summary>
        /// <param name="crib">Son lit, ou null.</param>
        /// <param name="carer">Celui qui le porte en ce moment, ou null.</param>
        public void TickBaby(Furniture crib, SimView carer, bool isTired, HouseView house)
        {
            isShown = Sim.IsHome && house.IsShown(Sim.Cell);
            if (body.gameObject.activeSelf != isShown) body.gameObject.SetActive(isShown);
            if (!isShown) return;
            bool isHeld = carer != null, sleeps = !isHeld && isTired;
            if (basket.activeSelf != (crib == null)) basket.SetActive(crib == null);
            if (awake.activeSelf == sleeps) awake.SetActive(!sleeps);
            if (asleep.activeSelf != sleeps) asleep.SetActive(sleeps);
            transform.localPosition = new Vector3(Sim.X, house.HeightOf(Sim.Cell.Level), Sim.Y);
            Vector3 place = Vector3.up * BasketHeight;
            Quaternion turn = Quaternion.identity;
            if (isHeld)
            {
                // Couché en travers, la tête au creux du bras gauche.
                Transform arms = carer.body;
                place = transform.InverseTransformPoint(arms.position + (Vector3.up * (ArmsHeight * AdultHeight) + arms.forward * ArmsReach));
                turn = Quaternion.Inverse(transform.rotation) * arms.rotation * Quaternion.Euler(-24f, 180f, 0f);
            }
            else if (crib != null)
            {
                place = Shapes.CenterOf(crib) - new Vector3(Sim.X, 0f, Sim.Y);
                place.y = CribHeight;
                turn = Shapes.ToRotation(crib.Rotation);
            }
            // Il respire, et gigote un peu quand il est réveillé.
            breath += Time.deltaTime * (sleeps ? 1.6f : 2.6f);
            Transform shown = (sleeps ? asleep : awake).transform;
            shown.localPosition = place;
            shown.localRotation = turn * Quaternion.Euler(sleeps ? 0f : 3f * Mathf.Sin(breath * 1.3f), sleeps ? 0f : 2f * Mathf.Sin(breath * 0.7f), 0f);
            shown.localScale = new Vector3(1f, 1f + 0.018f * Mathf.Sin(breath), 1f);
        }

        /// <summary>Vrai s'il a le bébé dans les bras en ce moment.</summary>
        public bool IsCarrying => Sim.IsHome && Sim.State == SimState.Busy && Array.IndexOf(InArms, Sim.Current?.Activity?.Id) >= 0;

        static readonly string[] InArms = { "enfant_biberon", "enfant_porter", "enfant_bercer", "enfant_caliner", "enfant_lire" };

        public void Hold(bool isHolding) => player?.Hold(isHolding);

        public void Dress(PlayerLook look) => player.Body.GetComponent<Person>().Show(look);

        public void Perform(Gesture gesture) => player?.Perform(gesture);

        void OnDestroy() => player?.Dispose();

        /// <param name="now">Heure du serveur, en millisecondes.</param>
        public void Tick(long now, HouseView house)
        {
            Sim.Follow(now);
            // Derrière les portes de l'ascenseur, on ne le voit plus.
            isShown = !Sim.IsInLift && house.IsShown(Sim.Cell);
            floor = house.HeightOf(Sim.Cell.Level) + Sim.Climb * Shapes.StoreyHeight;
            isOnSpiral = Sim.Climb != 0f && !Sim.IsInLift && house.HasSpiral;
            if (isOnSpiral)
            {
                // En descendant, on part du haut de la même volée.
                int below = Sim.Climb > 0f ? Sim.Cell.Level : Sim.Cell.Level - 1;
                spiral = MansionParts.OnSpiral(HomeTemplate.StairFoot(below), HomeTemplate.StairHead(below + 1), Sim.Climb > 0f ? Sim.Climb : 1f + Sim.Climb, out spiralFacing);
                spiral.y += house.HeightOf(below);
                if (Sim.Climb < 0f) spiralFacing = -spiralFacing;
            }
            Refresh(1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        /// <summary>Hauteur du matelas.</summary>
        static float BedHeight(string id)
        {
            switch (id)
            {
                case "sleeping_mat": return 0.08f;
                case "floor_mattress": return 0.24f;
                case "pallet_bed": return 0.4f;
                case "platform_bed": return 0.44f;
                case "metal_bed": return 0.56f;
                default: return MattressHeight;
            }
        }

        void Refresh(float blend)
        {
            bool visible = Sim.IsHome && isShown;
            if (body.gameObject.activeSelf != visible) body.gameObject.SetActive(visible);
            transform.localPosition = isOnSpiral ? spiral : new Vector3(Sim.X, floor, Sim.Y);
            if (!visible) return;

            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.LookRotation(new Vector3(Sim.Facing.X, 0f, Sim.Facing.Y));
            string clip = "Idle";
            float speed = 1f;

            if (Sim.IsMoving)
            {
                clip = "Walk";
                speed = 1.25f;
                if (isOnSpiral) rotation = Quaternion.LookRotation(spiralFacing);
            }
            else if (Sim.State == SimState.Talking) clip = "Clap";
            else if (Sim.State == SimState.Using)
            {
                Furniture item = Sim.Current.Furniture;
                Vector3 onItem = Shapes.CenterOf(item) - transform.localPosition;
                onItem.y = 0f;
                Quaternion itemRotation = Shapes.ToRotation(item.Rotation);
                switch (item.Definition.Id)
                {
                    case "bed":
                    case "bigbed":
                    case "metal_bed":
                    case "drawer_bed":
                    case "tufted_bed":
                    case "car_bed":
                    case "bunk_bed":
                    case "floor_mattress":
                    case "sleeping_mat":
                    case "pallet_bed":
                    case "platform_bed":
                        // Allongé sur le dos, la tête côté oreiller.
                        position = onItem + itemRotation * new Vector3(item.Definition.Width > 1 && item.Definition.Id != "bigbed" ? -0.42f : 0f, BedHeight(item.Definition.Id), -0.82f);
                        rotation = itemRotation * Quaternion.Euler(-90f, 180f, 0f);
                        break;
                    case "sofa":
                    case "sofa_bed":
                    case "palette_sofa":
                    case "scandi_sofa":
                    case "garden_bench":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(-0.35f + 0.7f * Sim.Seat, SitDrop, -0.1f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "leather_sofa":
                    case "garden_lounge":
                    case "corner_sofa":
                    case "wax_sofa":
                    case "chesterfield":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(-0.9f + 0.9f * Sim.Seat, SitDrop, 0.25f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "sofa_three":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(-0.76f + 0.76f * Sim.Seat, SitDrop, -0.08f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "round_sofa":
                        // L'assise est en arc : ceux des bouts sont plus en avant, et tournés vers le milieu.
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(-0.95f + 0.95f * Sim.Seat, SitDrop, Sim.Seat == 1 ? 0.45f : 0.1f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f + 45f * (Sim.Seat - 1), 0f);
                        break;
                    case "lounge_chair":
                    case "plastic_chair":
                    case "pouf":
                    case "bean_bag":
                    case "rocking_chair":
                    case "rattan_chair":
                    case "armchair":
                    case "wing_chair":
                    case "recliner":
                    case "egg_chair":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(0f, SitDrop, -0.1f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "king_bed":
                    case "canopy_bed":
                    case "carved_bed":
                        position = onItem + itemRotation * new Vector3(-0.5f, MattressHeight, -0.82f);
                        rotation = itemRotation * Quaternion.Euler(-90f, 180f, 0f);
                        break;
                    case "sun_lounger":
                        position = onItem + itemRotation * new Vector3(0f, 0.42f, -0.82f);
                        rotation = itemRotation * Quaternion.Euler(-80f, 180f, 0f);
                        break;
                    case "grand_piano":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(0f, SitDrop, -0.82f);
                        rotation = itemRotation;
                        break;
                    case "island_bath":
                    case "bathtub":
                    case "clawfoot_bath":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(-0.3f, SitDrop, 0f);
                        rotation = itemRotation * Quaternion.Euler(0f, 90f, 0f);
                        break;
                    case "jacuzzi":
                        // Dans l'eau jusqu'à la poitrine.
                        position = onItem + itemRotation * new Vector3(-0.4f + 0.8f * Sim.Seat, -0.45f, 0.2f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "treadmill":
                        clip = "Walk";
                        speed = 1.8f;
                        position = onItem + itemRotation * new Vector3(0f, 0.2f, 0f);
                        rotation = itemRotation;
                        break;
                    case "small_treadmill":
                        clip = "Walk";
                        speed = 1.6f;
                        position = onItem + itemRotation * new Vector3(0f, 0.15f, -0.1f);
                        rotation = itemRotation;
                        break;
                    case "exercise_bike":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(0f, 0.35f, -0.2f);
                        rotation = itemRotation;
                        break;
                    case "hammock":
                        position = onItem + itemRotation * new Vector3(-0.82f, 0.5f, 0f);
                        rotation = itemRotation * Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-90f, 180f, 0f);
                        break;
                    case "toilet":
                    case "wall_toilet":
                    case "smart_toilet":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(0f, SitDrop, -0.1f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "laptop":
                    case "laptop_pro":
                    case "gamer_laptop":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(0f, SitDrop, -0.22f);
                        rotation = itemRotation;
                        break;
                    case "desk":
                    case "pro_desk":
                    case "all_in_one":
                    case "creator_set":
                    case "gamer_set":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(0f, SitDrop, -0.3f);
                        rotation = itemRotation;
                        break;
                    case "shower":
                    case "rain_shower":
                    case "shower_cabin":
                        position = onItem;
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "pool":
                    case "small_pool":
                        // Dans l'eau jusqu'à la poitrine : le reste passe sous le bassin.
                        position = onItem + new Vector3(-0.7f + 1.4f * Sim.Seat, -1.05f, 0f);
                        rotation = Quaternion.Euler(0f, 205f, 0f);
                        break;
                    case "radio":
                    case "hifi":
                    case "speaker":
                    case "home_cinema":
                        clip = "Clap";
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "djembe":
                        clip = "Clap";
                        break;
                }
            }

            if (Sim.IsChild && Sim.State == SimState.Using)
            {
                ChildBody shape = ChildBody.Of(Sim.Child);
                // Sur un siège d'adulte il est plus haut perché ; dans un grand lit, sa tête arrive quand même à l'oreiller.
                if (clip == "Sit") position += Vector3.up * shape.SeatLift;
                else if (Sim.Current.Furniture.Definition.Pose == UsePose.Lie) position += rotation * Vector3.up * (AdultHeight - shape.Height * 0.01f);
            }
            player.Play(clip, speed);
            player.Tick(Time.deltaTime);
            body.localPosition = Vector3.Lerp(body.localPosition, position, blend);
            body.localRotation = Quaternion.Slerp(body.localRotation, rotation, blend);
        }

        public bool IsHit(Ray ray, out float distance)
        {
            distance = float.MaxValue;
            Vector3 low = IsBaby ? (awake.activeSelf ? awake : asleep).transform.position : transform.position;
            float height = IsBaby ? 0.45f : Sim.IsChild ? ChildBody.Of(Sim.Child).Height * 0.01f : AdultHeight;
            var bounds = new Bounds(low + Vector3.up * (height * 0.5f), new Vector3(0.6f, height, 0.6f));
            return Sim.IsHome && isShown && bounds.IntersectRay(ray, out distance);
        }
    }
}
