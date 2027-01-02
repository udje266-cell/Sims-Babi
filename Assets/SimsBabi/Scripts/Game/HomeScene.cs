using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Une maison en 3D, la sienne ou celle d'un ami : décor, habitants et gestes. Tout ordre part au serveur, l'affichage suit sa réponse.</summary>
    public sealed class HomeScene : MonoBehaviour
    {
        readonly List<SimView> simViews = new List<SimView>();
        OnlineClient client;
        World world;
        Shapes shapes;
        CameraRig cameraRig;
        Action<SimAgent> onPerson;
        int myLevel;

        /// <summary>Chez soi, toucher un meuble : vrai si un écran s'en charge. Chez un ami, on choisit aussi, sans pouvoir déplacer ni vendre.</summary>
        public Func<Furniture, bool> FurnitureTapped;

        /// <summary>Le joueur touche son propre personnage.</summary>
        public Action SelfTapped;

        /// <summary>Où le doigt a touché l'écran pour la dernière fois.</summary>
        public Vector2 LastTouch { get; private set; }

        /// <summary>Ceux que l'on voit, et où ils sont.</summary>
        public IEnumerable<(SimAgent Sim, Vector3 Place)> Shown
        {
            get
            {
                foreach (SimView sim in simViews)
                    if (!sim.IsBaby && sim.IsShown) yield return (sim.Sim, sim.transform.position);
            }
        }

        /// <summary>Appelé quand le joueur touche, chez lui, le voisin de passage.</summary>
        public Action<SimAgent> GuestTapped;

        /// <summary>Visite avant achat : on regarde, on ne touche à rien.</summary>
        public bool IsTour;
        Camera view;
        HouseView house;
        Parcels parcels;
        PlateView plates;
        Neighbourhood neighbourhood;
        HomeCars cars;

        public World World => world;
        public SimAgent Me => world.Player;

        public BuildMode Build { get; private set; }

        /// <summary>Niveau montré. Une visite change d'étage comme la maison du joueur.</summary>
        public int Level => Build.Level;
        public int LowestLevel => world.HasHome ? world.Grid.LowestLevel : 0;
        public int HighestLevel => world.HasHome ? world.Grid.HighestLevel : 0;
        public void SetLevel(int level) => Build.SelectLevel(level);

        /// <param name="shownWorld">La partie du joueur, ou celle de l'ami chez qui il est.</param>
        const float FoundDistance = 9f;

        /// <param name="onPersonTapped">Touche d'un autre joueur ; null pour lui parler tout de suite.</param>
        public void Initialize(OnlineClient newClient, World shownWorld, Shapes newShapes, CameraRig rig, Camera newView, Action<SimAgent> onPersonTapped = null)
        {
            client = newClient;
            world = shownWorld;
            PlayerLook = newClient.Look;
            onPerson = onPersonTapped;
            shapes = newShapes;
            cameraRig = rig;
            view = newView;
            Build = CreateChild<BuildMode>("Construction");
            Build.Initialize(client, shapes, rig);
            world.HomeChanged += Rebuild;
            Rebuild();
        }

        void OnDestroy()
        {
            if (world != null) world.HomeChanged -= Rebuild;
        }

        T CreateChild<T>(string childName) where T : Component
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }

        void Rebuild()
        {
            Build.SetActive(false);
            if (house != null) Remove(house.gameObject);
            if (neighbourhood != null) Remove(neighbourhood.gameObject);
            if (parcels != null) Destroy(parcels.gameObject);
            if (plates != null) Destroy(plates.gameObject);
            plates = null;
            house = null;
            parcels = null;
            neighbourhood = null;
            if (!world.HasHome) return;
            neighbourhood = CreateChild<Neighbourhood>("Quartier");
            neighbourhood.Initialize(world.Commune, shapes, HomeTemplate.LotWidthOf(world.Housing), HomeCars.WidthOf(world.Housing));
            // Avec le quartier : il descend comme lui quand on regarde l'étage.
            cars = new GameObject("Garage").AddComponent<HomeCars>();
            cars.transform.SetParent(neighbourhood.transform, false);
            cars.Initialize(world, shapes);
            house = CreateChild<HouseView>("Murs et meubles");
            house.Initialize(world, shapes);
            parcels = CreateChild<Parcels>("Colis");
            parcels.Initialize(world, shapes, house);
            plates = CreateChild<PlateView>("Assiettes");
            plates.Initialize(world, shapes, house);
        }

        static void Remove(GameObject group)
        {
            group.SetActive(false);
            MeshBuilder.Clear(group);
        }

        /// <summary>Entre dans la maison, ou en sort.</summary>
        public void Show(bool visible)
        {
            Build.SetActive(false);
            gameObject.SetActive(visible);
            if (!visible) return;
            // Une maison de luxe se regarde d'un peu plus loin, jardin compris.
            if (Mansions.IsMansion(world.Housing)) cameraRig.LookAt(new Vector3(10.5f, 0f, 4.5f), 18f, 47f, 21f);
            else cameraRig.LookAt(new Vector3(6.5f, 0f, 5f), 28f, 44f, 14f);
        }

        /// <summary>La tenue du joueur telle qu'elle est affichée ici.</summary>
        public PlayerLook PlayerLook { get; private set; }

        public void Dress(PlayerLook look)
        {
            PlayerLook = look;
            foreach (SimView sim in simViews)
                if (sim.Sim == world.Player) sim.Dress(look);
        }

        public void Perform(SimAgent person, Gesture gesture)
        {
            foreach (SimView sim in simViews)
                if (sim.Sim == person) sim.Perform(gesture);
        }

        /// <summary>Le geste de la recette que joue le joueur, montré par son personnage.</summary>
        public void Cook(Habit gesture)
        {
            foreach (SimView sim in simViews)
                if (IsMe(sim.Sim)) sim.Recipe = gesture;
        }

        void RefreshSims()
        {
            for (int i = simViews.Count - 1; i >= 0; i--)
            {
                bool present = false;
                foreach (SimAgent sim in world.Sims) present |= sim == simViews[i].Sim;
                if (present) continue;
                Destroy(simViews[i].gameObject);
                simViews.RemoveAt(i);
            }
            foreach (SimAgent sim in world.Sims)
            {
                if (simViews.Exists(existing => existing.Sim == sim)) continue;
                SimView added = CreateChild<SimView>(sim.Name);
                added.Initialize(sim, sim.IsChild ? ChildBody.LookOf(sim.Child, world == client.World || IsTour ? client.Look : client.HostLook) : sim.IsHousemate ? Look.ForNeighbour(sim.Housemate) : sim.IsGuest ? Look.ForNeighbour(Neighbour.Named(sim.Name)) : sim.Look ?? (world == client.World || IsTour ? client.Look : Look.ForHost(client)), shapes);
                simViews.Add(added);
            }
        }

        public void Tick(Gestures gestures)
        {
            if (house == null) return;
            RefreshSims();
            Vector3? point = gestures.Held || gestures.Tapped ? GroundPoint(gestures.Position) : null;
            FollowMyLevel();
            if (!world.Grid.HasLevel(Build.Level)) Build.SelectLevel(0);
            house.Carry(Build.Carried);
            house.Show(Build.Level, Build.Walls);
            // Le niveau montré reste à hauteur zéro : c'est le quartier qui descend.
            neighbourhood.transform.localPosition = Vector3.up * house.HeightOf(0);
            if (neighbourhood.gameObject.activeSelf != Build.Level >= 0) neighbourhood.gameObject.SetActive(Build.Level >= 0);
            if (Build.Active) Build.Tick(gestures, view.ScreenPointToRay(gestures.Position), point, house);
            if (gestures.Dragging || Build.Active || Desk.Way.sqrMagnitude > 0f) isFollowing = false;
            if (isFollowing) cameraRig.GlideTo(MyPlace);
            cameraRig.Pan(gestures, new Vector2(HomeTemplate.LotWidthOf(world.Housing) - 1, HomeTemplate.LotHeight - 1), !Build.IsMovingPreview, HomeCars.WidthOf(world.Housing));
            if (!Build.Active && !IsTour && gestures.Tapped)
            {
                LastTouch = gestures.Position;
                Tap(view.ScreenPointToRay(gestures.Position), point);
            }

            house.SetViewDirection(cameraRig.Forward);
            neighbourhood.Reveal(view.transform.position, cameraRig.Target);
            foreach (SimView sim in simViews)
                if (!sim.IsBaby) sim.Tick(client.Now, house);
            TickChildren();
            cars.Tick();
            parcels.Tick();
            plates.Tick(client.Now);
        }

        /// <summary>L'uniforme des grands, puis la place de chaque bébé : dans son lit, dans un couffin ou dans les bras.</summary>
        void TickChildren()
        {
            SimView carer = null;
            foreach (SimView sim in simViews)
            {
                bool isCarrying = !sim.IsBaby && sim.IsCarrying;
                SimView near = isCarrying ? BabyNear(sim) : null;
                // Le colis ramassé devant la porte ; chez un ami, on ne sait pas ce qu'il porte.
                bool hasParcel = world == client.World && sim.Sim == world.Player && world.Orders.IsInHands;
                sim.Hold(sim.Carry(hasParcel) || near != null);
                bool isCook = sim.Sim == world.Player;
                sim.Meals = isCook ? world.Meals : null;
                if (isCook) sim.IsAtSink = world.FurnitureAt(sim.Sim.Cell + sim.Sim.Facing) != null;
                if (near != null) carer = sim;
                if (sim.Sim.IsChild && !sim.IsBaby) sim.SetUniform(world.Family.WearsUniform(sim.Sim.Child));
            }
            SimView held = carer != null ? BabyNear(carer) : null;
            foreach (SimView sim in simViews)
                if (sim.IsBaby) sim.TickBaby(CribOf(sim.Sim.Child), sim == held ? carer : null, IsTired(sim.Sim.Child), house);
            house.TickLifts();
            foreach (SimView sim in simViews)
                if (sim.FedTank != null) house.FeedFish(sim.FedTank);
        }

        /// <summary>Le bébé juste à côté, s'il y en a un et si aucun enfant n'est plus près : le câlin peut être pour un grand.</summary>
        SimView BabyNear(SimView carer)
        {
            SimView nearest = null;
            float best = 2.2f;
            foreach (SimView sim in simViews)
            {
                if (!sim.Sim.IsChild || !sim.Sim.IsHome || sim.Sim.Cell.Level != carer.Sim.Cell.Level) continue;
                float distance = Vector2.Distance(new Vector2(sim.Sim.X, sim.Sim.Y), new Vector2(carer.Sim.X, carer.Sim.Y));
                if (distance >= best) continue;
                best = distance;
                nearest = sim;
            }
            return nearest != null && nearest.IsBaby ? nearest : null;
        }

        /// <summary>La nuit, ou quand il lui faut une sieste. Chez un ami, on ne connaît pas ses besoins.</summary>
        bool IsTired(Child baby) => world.Clock.IsNight || world.Family.At(baby.Slot)?.Needs[NeedType.Energy] < 35f;

        /// <summary>Les lits bébé sont pris dans l'ordre des places. Chez un ami aussi, où la liste des enfants n'est pas envoyée.</summary>
        Furniture CribOf(Child child)
        {
            int rank = 0;
            foreach (SimAgent sim in world.Sims)
                if (sim.IsChild && sim.Child.Stage == ChildStage.Baby && sim.Child.Slot < child.Slot) rank++;
            foreach (Furniture item in world.Furniture)
                if (item.Definition.Kind == Family.CribId && rank-- == 0) return item;
            return null;
        }

        /// <summary>Où se tient le joueur, pour la voix ; à défaut, là où l'on regarde.</summary>
        public Vector3 MyPlace
        {
            get
            {
                foreach (SimView sim in simViews)
                    if (IsMe(sim.Sim)) return sim.transform.position;
                return cameraRig.Target;
            }
        }

        bool isFollowing;

        /// <summary>Retrouve mon personnage : son étage, vu de plus près, et la vue l'accompagne jusqu'au prochain glissement du doigt. Faux s'il n'est pas là.</summary>
        public bool FindMe()
        {
            SimAgent me = null;
            foreach (SimAgent sim in world.Sims)
                if (IsMe(sim)) me = sim;
            if (me == null || !me.IsHome) return false;
            myLevel = me.Cell.Level;
            Build.SelectLevel(myLevel);
            cameraRig.LookAt(MyPlace, 28f, 44f, FoundDistance);
            isFollowing = true;
            return true;
        }

        /// <summary>Quand on change d'étage, la vue suit.</summary>
        void FollowMyLevel()
        {
            foreach (SimAgent sim in world.Sims)
            {
                if (!IsMe(sim) || sim.Cell.Level == myLevel) continue;
                myLevel = sim.Cell.Level;
                Build.SelectLevel(myLevel);
            }
        }

        void Tap(Ray ray, Vector3? point)
        {
            Furniture furniture = house.Pick(ray, out float nearest);
            SimView touched = null;
            foreach (SimView sim in simViews)
            {
                if (!sim.IsHit(ray, out float distance) || distance >= nearest) continue;
                nearest = distance;
                touched = sim;
            }

            if (world == client.World && parcels.IsHit(ray, out float box) && box < nearest)
            {
                client.Do(world.Orders.IsInHands ? ActionKind.StoreParcel : ActionKind.TakeParcel);
                return;
            }

            if (touched != null)
            {
                SimAgent person = touched.Sim;
                // Le voisin de passage n'est pas un joueur.
                if (IsMe(person))
                {
                    SelfTapped?.Invoke();
                    return;
                }
                // Chez un ami, on regarde ses enfants, sans plus : seul celui qui vit avec eux s'en occupe.
                if (person.IsChild && world != client.World) return;
                if ((person.IsGuest || person.IsHousemate || person.IsChild) && world == client.World && GuestTapped != null) GuestTapped(person);
                else if (person.IsHousemate) client.Do(ActionKind.TalkTo, person.Housemate.Id);
                else if (person.IsGuest || onPerson == null) client.Do(ActionKind.TalkTo, person.Id);
                else onPerson(person);
            }
            else if (furniture != null && FurnitureTapped != null && FurnitureTapped(furniture)) return;
            else if (furniture != null) client.Do(ActionKind.UseFurniture, "", Protocol.Encode(furniture.Origin));
            else if (point != null && world.Grid.IsFree(Shapes.ToCell(point.Value).At(house.Level)))
                client.Do(ActionKind.WalkHome, "", Protocol.Encode(Shapes.ToCell(point.Value).At(house.Level)));
        }

        bool IsMe(SimAgent sim) => world == client.World ? sim == world.Player : sim.Id == client.PlayerId;

        Vector3? GroundPoint(Vector2 screen)
        {
            Ray ray = view.ScreenPointToRay(screen);
            return new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance) ? ray.GetPoint(distance) : (Vector3?)null;
        }
    }
}
