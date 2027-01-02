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
        PlayerLook childLook, look;
        long now;
        bool isInUniform;

        // Le bébé : ses deux modèles, et son couffin tant qu'il n'a pas de lit.
        GameObject awake, asleep, basket;
        float breath;
        bool isShown = true;
        float floor;

        // Dans le colimaçon, on tourne autour du mât au lieu de marcher tout droit.
        const float StickSpeed = 9f;
        bool isOnSpiral;
        Vector3 spiral, spiralFacing;

        public SimAgent Sim { get; private set; }

        public bool IsShown => Sim.IsHome && isShown;

        public bool IsBaby => Sim.IsChild && Sim.Child.Stage == ChildStage.Baby;

        public void Initialize(SimAgent sim, PlayerLook newLook, Shapes newShapes)
        {
            Sim = sim;
            look = newLook;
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

        const float ParcelHeight = 0.94f, ParcelReach = 0.37f, ParcelDown = 0.5f;
        GameObject parcel;

        /// <summary>Le carton UriEx dans ses bras, puis par terre devant lui pendant qu'il range. Vrai si ses bras le portent.</summary>
        public bool Carry(bool hasParcel)
        {
            bool isVisible = hasParcel && player != null && Sim.IsHome && isShown;
            if (isVisible && parcel == null) parcel = shapes.AddModel(transform, "colis_uriex", Vector3.zero);
            if (parcel != null && parcel.activeSelf != isVisible) parcel.SetActive(isVisible);
            if (!isVisible) return false;
            bool isStoring = IsDoing(Activity.StoreParcel);
            Transform arms = player.Body;
            parcel.transform.SetPositionAndRotation(arms.position + arms.forward * (isStoring ? ParcelDown : ParcelReach) + Vector3.up * (isStoring ? 0f : ParcelHeight), arms.rotation);
            return !isStoring;
        }

        bool IsDoing(Activity activity) => Sim.State == SimState.Busy && Sim.Current?.Activity?.Id == activity.Id;

        public void Dress(PlayerLook newLook)
        {
            look = newLook;
            player.Body.GetComponent<Person>().Show(look);
        }

        public void Perform(Gesture gesture) => player?.Perform(gesture);

        void OnDestroy() => player?.Dispose();

        /// <param name="now">Heure du serveur, en millisecondes.</param>
        public void Tick(long time, HouseView house)
        {
            now = time;
            Sim.Follow(now);
            isShown = house.IsShown(Sim.Cell);
            floor = house.HeightOf(Sim.Cell.Level) + Sim.Climb * Shapes.StoreyHeight;
            isOnSpiral = Sim.Climb != 0f && !Sim.IsInLift && house.HasSpiral;
            if (isOnSpiral)
            {
                // En descendant, on part du haut de la même volée.
                int below = Sim.Climb > 0f ? Sim.Cell.Level : Sim.Cell.Level - 1;
                spiral = MansionParts.OnSpiral(HomeTemplate.StairFoot(house.Housing, below), HomeTemplate.StairHead(house.Housing, below + 1), Sim.Climb > 0f ? Sim.Climb : 1f + Sim.Climb, out spiralFacing);
                spiral.y += house.HeightOf(below);
                if (Sim.Climb < 0f) spiralFacing = -spiralFacing;
            }
            if (Sim.IsOnStairs && !IsBaby)
            {
                float lift = StairFeet.LiftOf(StepIn(house, out _, out _, out _), MansionParts.StepsOf(house.HasSpiral), Shapes.StoreyHeight / MansionParts.StepsOf(house.HasSpiral));
                floor += lift;
                spiral.y += lift;
            }
            Refresh(1f - Mathf.Exp(-12f * Time.deltaTime));
            if (!IsBaby) player.Body.GetComponent<Person>().StepOn(Sim.IsOnStairs && isShown ? Feet(house) : null);
        }

        StairFeet feet;

        /// <summary>La marche où il en est, comptée depuis le bas de la volée.</summary>
        float StepIn(HouseView house, out Cell foot, out Cell head, out int below)
        {
            below = Sim.Climb > 0f || Sim.Climb == 0f && Sim.IsClimbing ? Sim.Cell.Level : Sim.Cell.Level - 1;
            foot = HomeTemplate.StairFoot(house.Housing, below);
            head = HomeTemplate.StairHead(house.Housing, below + 1);
            return MansionParts.StepAt(foot, head, house.HasSpiral, Sim.Y, below == Sim.Cell.Level ? Sim.Climb : 1f + Sim.Climb);
        }

        /// <summary>Où en est chaque pied sur les marches.</summary>
        StairFeet Feet(HouseView house)
        {
            float step = StepIn(house, out Cell foot, out Cell head, out int below);
            if (feet == null) feet = new StairFeet();
            Vector3 forward = isOnSpiral ? spiralFacing : new Vector3(Sim.Facing.X, 0f, Sim.Facing.Y);
            bool isSpiral = house.HasSpiral;
            Vector3 ground = Vector3.up * house.HeightOf(below);
            feet.Set(MansionParts.StepsOf(isSpiral), tread => ground + MansionParts.Tread(foot, head, isSpiral, tread), step, forward, transform.parent);
            return feet;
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

        /// <summary>Où s'asseoir devant un ordinateur, pour avoir le dos contre le dossier de sa chaise et non derrière.</summary>
        public static float DeskSeat(string id)
        {
            switch (id)
            {
                case "laptop":
                case "laptop_pro":
                case "gamer_laptop": return 0f;
                case "gamer_set": return -0.16f;
                case "pro_desk": return -0.27f;
                default: return -0.08f;
            }
        }

        /// <summary>Où il en est avec un meuble : il s'en approche, s'assoit, s'allonge, s'en sert, puis se relève.</summary>
        enum Stage { Free, Going, Down, Lay, In, Raise, Up, Plunge, Climb }

        const float WalkSpeed = 1.7f, HurrySpeed = 3.4f, LaySeconds = 1f, RaiseSeconds = 0.7f, UpRate = 1.5f, Near = 0.06f, Far = 5f, PoolFar = 12f, LowestBed = 0.3f, SeatHeight = 0.45f;

        Stage stage;
        Furniture item;
        HomeAct act;
        FurnitureUse way;
        float stageTime, nextNow;
        bool isKnown, hasEdge;
        long lastTurn;

        /// <summary>Le corps et sa place sur le meuble, dans le repère de la maison ; Edge : assis au bord du lit.</summary>
        Vector3 at, place, edge;
        Quaternion facing, placeFacing, edgeFacing;
        string placeClip;
        float placeSpeed;

        /// <summary>Dans une piscine ou un jacuzzi : par où l'on entre et l'on sort. Sinon null.</summary>
        Bathing bath;

        /// <summary>Sa place sur ce meuble. Les hauteurs sont comptées depuis le sol de l'étage.</summary>
        void Settle()
        {
            Vector3 onItem = Vector3.zero, position = Vector3.zero;
            Quaternion itemRotation = Shapes.ToRotation(item.Rotation), rotation = itemRotation;
            string clip = "Idle";
            float speed = 1f;
            bool isBeside = false;
            if (TableSeats.TryGet(item.Definition.Id, Sim.Seat, out Vector3 chair, out float turned))
            {
                clip = "Sit";
                position = onItem + itemRotation * chair;
                rotation = itemRotation * Quaternion.Euler(0f, turned, 0f);
            }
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
                    // Assis sur la banquette, adossé au rebord, l'eau à la poitrine.
                    position = onItem + itemRotation * new Vector3(-0.4f + 0.8f * Sim.Seat, SitDrop - 0.12f, 0.3f);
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
                case "desk":
                case "pro_desk":
                case "all_in_one":
                case "creator_set":
                case "gamer_set":
                    clip = "Sit";
                    position = onItem + itemRotation * new Vector3(0f, SitDrop, DeskSeat(item.Definition.Id));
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
            Vector3 center = Shapes.CenterOf(item);
            center.y = floor;
            // Devant une cuisinière ou une télé, il reste où il se tient.
            if (position == Vector3.zero && clip != "Sit" && item.Definition.Pose == UsePose.Stand && item.Definition.Kind != "shower") isBeside = true;
            place = isBeside ? transform.localPosition : center + position;
            // À côté d'un meuble, il se tourne vers lui.
            Vector3 aim = new Vector3(center.x, floor, center.z) - transform.localPosition;
            aim.y = 0f;
            placeFacing = isBeside && clip == "Idle" ? Quaternion.LookRotation(aim.sqrMagnitude > 0.01f ? aim : new Vector3(Sim.Facing.X, 0f, Sim.Facing.Y)) : rotation;
            placeClip = clip;
            placeSpeed = speed;
            bool isLying = item.Definition.Pose == UsePose.Lie;
            if (Sim.IsChild)
            {
                ChildBody shape = ChildBody.Of(Sim.Child);
                // Sur un siège d'adulte il est plus haut perché ; dans un grand lit, sa tête arrive quand même à l'oreiller.
                if (clip == "Sit") place += Vector3.up * shape.SeatLift;
                else if (isLying) place += rotation * Vector3.up * (AdultHeight - shape.Height * 0.01f);
            }
            act = HomeAct.Of(way = Sim.Current.Way);
            // Les ustensiles de l'usage d'avant ne restent pas en main.
            if (tools != null && !act.HasTools) tools.Show(Habit.None, null);
            // Devant la télé, il est debout ou installé dans un siège.
            if (act.Clip != null && Sim.Current.Seat == null && !TableSeats.Has(item.Definition.Id)) placeClip = act.Clip;
            else if (clip == "Sit") placeClip = "SitIdle";
            if (item.Definition.Id == "jacuzzi")
            {
                act = new HomeAct { Habit = Habit.Soak, Sound = "vie_nage", Volume = 0.25f };
                placeClip = "SitIdle";
            }
            if (act.Clip == "Swim") place.y = floor - 1.02f;

            bath = Bathing.Is(item) ? new Bathing(item, transform.localPosition, place, floor, act.IsSwimming) : null;
            // Un lit : on s'assoit d'abord au bord, du côté où l'on se tient. Une natte est trop basse.
            float height = position.y;
            hasEdge = isLying && height > LowestBed && item.Definition.Id != "hammock" && item.Definition.Id != "bunk_bed";
            if (!hasEdge) return;
            Vector3 from = Quaternion.Inverse(itemRotation) * (transform.localPosition - center);
            float half = item.Definition.Width * 0.5f;
            Vector3 way3 = Mathf.Abs(from.x) > half - 0.1f || from.z > 0f ? new Vector3(from.x < 0f ? -1f : 1f, 0f, 0f) : Vector3.back;
            Vector3 border = way3.x != 0f ? new Vector3(way3.x * (half - 0.02f), 0f, 0.05f) : new Vector3(position == Vector3.zero ? 0f : (Quaternion.Inverse(itemRotation) * position).x, 0f, -item.Definition.Depth * 0.5f + 0.02f);
            edge = center + itemRotation * (border + way3 * 0.12f) + Vector3.up * Mathf.Max(SitDrop, height - SeatHeight);
            edgeFacing = itemRotation * Quaternion.LookRotation(way3);
        }

        /// <summary>Le serveur renvoie parfois la liste des meubles : le même meuble est alors un nouvel objet.</summary>
        static bool IsSame(Furniture one, Furniture two) => one != null && two != null && one.Definition == two.Definition && one.Origin.Equals(two.Origin);

        void Enter(Stage next)
        {
            stage = next;
            stageTime = 0f;
        }

        /// <summary>Marche ou glisse vers un point ; vrai une fois arrivé.</summary>
        bool Approach(Vector3 target, float speed)
        {
            Vector3 way = target - at;
            at = Vector3.MoveTowards(at, target, speed * Time.deltaTime);
            way.y = 0f;
            if (way.magnitude < Near) return true;
            player.Play("Walk", speed);
            Turn(Quaternion.LookRotation(way), 12f);
            return (target - at).magnitude < Near;
        }

        void Turn(Quaternion wanted, float quickness) => facing = Quaternion.Slerp(facing, wanted, 1f - Mathf.Exp(-quickness * Time.deltaTime));

        bool IsSitting => placeClip.StartsWith("Sit");

        void Refresh(float blend)
        {
            bool visible = Sim.IsHome && isShown;
            if (body.gameObject.activeSelf != visible) body.gameObject.SetActive(visible);
            transform.localPosition = isOnSpiral ? spiral : new Vector3(Sim.X, floor, Sim.Y);
            if (!visible)
            {
                isKnown = false;
                stage = Stage.Free;
                if (tools != null) tools.Show(Habit.None, null);
                return;
            }

            Furniture wanted = Sim.State == SimState.Using ? Sim.Current?.On : null;
            // On arrive dans la maison, ou il a changé d'étage : il est déjà en place.
            bool isSudden = !isKnown || (at - transform.localPosition).magnitude > (bath != null && stage != Stage.Free ? PoolFar : Far);
            isKnown = true;
            if (isSudden)
            {
                at = transform.localPosition;
                facing = Quaternion.LookRotation(new Vector3(Sim.Facing.X, 0f, Sim.Facing.Y));
                stage = Stage.Free;
            }
            bool isStaying = IsSame(wanted, item) && stage != Stage.Free;
            // Le même lit, mais plus pour la même chose : il garde sa place.
            if (isStaying && Sim.Current.Way != way) Settle();
            if (stage == Stage.Free && wanted != null)
            {
                item = wanted;
                Settle();
                isStaying = true;
                Enter(Stage.Going);
                if (isSudden)
                {
                    at = place;
                    facing = placeFacing;
                    Enter(Stage.In);
                    nextNow = Time.time + act.Every * 0.5f;
                }
            }
            stageTime += Time.deltaTime;
            float share;
            switch (stage)
            {
                case Stage.Free:
                    Roam(blend);
                    break;
                case Stage.Going:
                    player.Do(Habit.None);
                    if (!isStaying) Enter(Stage.Free);
                    else if (bath != null)
                    {
                        if (Approach(bath.Edge, WalkSpeed)) Enter(Stage.Plunge);
                    }
                    else if (Approach(hasEdge ? edge : place, WalkSpeed)) Enter(hasEdge || IsSitting ? Stage.Down : Stage.In);
                    if (stage == Stage.Down) player.Restart("SitDown", 1.15f);
                    nextNow = Time.time + act.Every * 0.5f;
                    break;
                case Stage.Down:
                    at = hasEdge ? edge : place;
                    Turn(hasEdge ? edgeFacing : placeFacing, 9f);
                    if (stageTime < player.LengthOf("SitDown") / 1.15f - 0.22f) break;
                    if (!isStaying) StandUp();
                    else Enter(hasEdge ? Stage.Lay : Stage.In);
                    break;
                case Stage.Lay:
                    // Les jambes montent pendant que le buste descend.
                    share = Mathf.SmoothStep(0f, 1f, stageTime / LaySeconds);
                    at = Vector3.Lerp(edge, place, share) + Vector3.up * (0.12f * Mathf.Sin(share * Mathf.PI));
                    facing = Quaternion.Slerp(edgeFacing, placeFacing, share);
                    player.Play(share > 0.45f ? "Idle" : "SitIdle");
                    player.Do(act.Habit);
                    if (stageTime >= LaySeconds) Enter(Stage.In);
                    break;
                case Stage.In:
                    if (!isStaying) Leave();
                    else Live();
                    break;
                case Stage.Raise:
                    share = Mathf.SmoothStep(0f, 1f, stageTime / RaiseSeconds);
                    at = Vector3.Lerp(place, edge, share) + Vector3.up * (0.12f * Mathf.Sin(share * Mathf.PI));
                    facing = Quaternion.Slerp(placeFacing, edgeFacing, share);
                    player.Play(share > 0.4f ? "SitIdle" : "Idle");
                    if (stageTime >= RaiseSeconds) StandUp();
                    break;
                case Stage.Plunge:
                    if (bath.GoIn(stageTime, player, ref at, ref facing, Splatter)) Enter(Stage.In);
                    break;
                case Stage.Climb:
                    if (bath.GetOut(ref stageTime, Time.deltaTime, player, ref at, ref facing, Splatter)) Enter(Stage.Free);
                    break;
                case Stage.Up:
                    if (stageTime >= player.LengthOf("SitUp") / UpRate - 0.15f) Enter(Stage.Free);
                    break;
            }
            player.Tick(Time.deltaTime);
            body.localPosition = at - transform.localPosition;
            body.localRotation = facing;
        }

        /// <summary>L'aquarium qu'il est en train de nourrir, ou null.</summary>
        public Furniture FedTank => stage == Stage.In && act != null && act.Habit == Habit.Feed ? item : null;

        void Splatter(Vector3 where, float force)
        {
            Splash.Add(transform.parent, where, shapes, force);
            Sounds.Play("vie_plouf", 0.35f + 0.65f * force);
        }

        void StandUp()
        {
            Enter(Stage.Up);
            player.Restart("SitUp", UpRate);
        }

        CookTools tools;

        /// <summary>Le geste de la recette que joue le joueur ; None quand le personnage cuisine tout seul.</summary>
        public Habit Recipe { private get; set; }

        /// <summary>Les assiettes de la maison, pour celui à qui elles sont ; et vrai s'il fait la vaisselle à un évier.</summary>
        public Meals Meals { private get; set; }
        public bool IsAtSink { private get; set; }
        bool hasPlate;

        /// <summary>Ce que font ses mains quand il sert, porte ou lave une assiette ; None les mains libres.</summary>
        Habit PlateHabit()
        {
            if (Sim.State == SimState.Busy)
                switch (Sim.Current?.Activity?.Id)
                {
                    case "plat_servir": return Habit.Serve;
                    case "plat_laver":
                    case "vaisselle": return Habit.Scrub;
                    case "plat_poser": return Habit.Carry;
                    case "plat_prendre": return Habit.Tidy;
                }
            return Meals?.Held != null && (Sim.State == SimState.Idle || Sim.State == SimState.Walking) ? Habit.Carry : Habit.None;
        }

        void ShowPlate(Habit habit)
        {
            hasPlate = true;
            Show(habit);
            Plate held = Meals?.Held;
            tools.Dish = held != null ? "repas_" + held.recipe : null;
            tools.IsDirty = held == null || held.isDirty;
            tools.Count = Meals?.HeldCount ?? 1;
            tools.Left = held != null ? PlateView.SizeOf(held.eaten) : 1f;
            tools.Done = Mathf.Max(0f, Sim.Progress(now));
            tools.IsAtSink = IsAtSink || Sim.Current?.Activity?.Id == "vaisselle";
        }

        /// <summary>Les ustensiles du geste en cours.</summary>
        void Show(Habit habit)
        {
            if (tools == null) tools = CookTools.Add(player.Body, transform, shapes);
            tools.HasOwnPlate = way != null && way.IsPlate;
            tools.Show(habit, item);
        }

        void Leave()
        {
            if (tools != null) tools.Show(Habit.None, null);
            player.Do(Habit.None);
            if (act.Last != null) Sounds.Play(act.Last, 0.6f);
            if (bath != null)
            {
                bath.Leave();
                Enter(Stage.Climb);
            }
            else if (hasEdge) Enter(Stage.Raise);
            else if (IsSitting) StandUp();
            else Enter(Stage.Free);
        }

        /// <summary>Installé : il s'en sert, on l'entend, et de temps en temps il se passe quelque chose.</summary>
        void Live()
        {
            Vector3 there = place;
            Quaternion toward = placeFacing;
            if (act.IsSwimming)
            {
                // Des longueurs, d'un bord à l'autre.
                float reach = Mathf.Max(0.3f, item.Definition.Depth * 0.5f - 1.3f), lap = Mathf.PingPong(Time.time * 0.8f, 2f * reach) - reach;
                bool isBack = Mathf.Repeat(Time.time * 0.8f, 4f * reach) > 2f * reach;
                Quaternion along = Shapes.ToRotation(item.Rotation);
                there += along * new Vector3(0f, 0f, lap);
                toward = along * Quaternion.Euler(0f, isBack ? 180f : 0f, 0f);
            }
            at = Vector3.Lerp(at, there, 1f - Mathf.Exp(-9f * Time.deltaTime));
            Turn(toward, 6f);
            player.Play(placeClip, placeSpeed);
            Habit habit = act.Habit == Habit.Cook ? CookTools.Now(Recipe, Time.time) : act.Habit;
            player.Do(habit);
            if (act.Habit == Habit.Cook || act.HasTools) Show(habit);
            if (habit == Habit.Scrub)
            {
                // À l'évier de sa cuisine, sans bassine.
                tools.IsAtSink = true;
                tools.Dish = null;
                tools.Count = 1;
                tools.Done = 0f;
            }
            if (act.Sound != null) Sounds.Hear(act.Sound, act.Volume);
            if (act.IsHumming) Sounds.Murmur(look, 0.8f);
            if (Time.time < nextNow) return;
            nextNow = Time.time + act.Every * UnityEngine.Random.Range(0.7f, 1.4f);
            if (act.Now != null) Sounds.Play(act.Now, 0.5f);
            if (act.Gesture is Gesture gesture) player.Perform(gesture);
        }

        /// <summary>Sans meuble : il marche, il discute, il attend.</summary>
        void Roam(float blend)
        {
            // Le temps de se relever, le serveur l'a déjà fait partir : il rattrape son retard en marchant.
            Vector3 late = transform.localPosition - at;
            bool isBetween = Sim.IsOnStairs || Sim.IsInLift;
            if (late.magnitude > 0.35f && !isBetween)
            {
                player.Do(Habit.None);
                Approach(transform.localPosition, HurrySpeed);
                return;
            }
            // Entre deux étages, il colle aux marches ou au plancher de la cabine.
            at = isBetween ? Vector3.MoveTowards(at, transform.localPosition, StickSpeed * Time.deltaTime) : Sim.IsMoving ? Vector3.MoveTowards(at, transform.localPosition, HurrySpeed * Time.deltaTime) : Vector3.Lerp(at, transform.localPosition, blend);
            Turn(isOnSpiral ? Quaternion.LookRotation(spiralFacing) : Quaternion.LookRotation(new Vector3(Sim.Facing.X, 0f, Sim.Facing.Y)), 12f);
            if (Sim.State == SimState.Talking && !Sim.IsMoving)
            {
                SimAgent other = Sim.Current?.Other;
                bool isFirst = other == null || string.CompareOrdinal(Sim.Name, other.Name) < 0, isSpeaking = other == null || other.State != SimState.Talking || Chat.IsMyTurn(now, isFirst);
                Chat.Tick(player, look, isSpeaking, 0.8f);
                if (Chat.Laughs(now, ref lastTurn) && isFirst)
                {
                    player.Perform(Gesture.Laugh);
                    Sounds.Play(look.Sex % 2 == 0 ? "vie_rire_f" : "vie_rire_h", 0.45f);
                }
                return;
            }
            Habit plate = PlateHabit();
            if (plate != Habit.None) ShowPlate(plate);
            else if (hasPlate)
            {
                hasPlate = false;
                tools.Show(Habit.None, null);
            }
            player.Do(plate != Habit.None ? plate : IsDoing(Activity.TakeParcel) || IsDoing(Activity.StoreParcel) ? Habit.Handle : Habit.None);
            if (plate == Habit.Scrub) Sounds.Hear("vie_douche", 0.25f);
            player.Play(Sim.IsMoving ? "Walk" : "Idle", Sim.IsOnStairs ? 0.8f : Sim.IsMoving ? 1.25f : 1f);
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
