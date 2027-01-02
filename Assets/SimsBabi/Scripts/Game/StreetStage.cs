using System.Collections.Generic;
using System.Diagnostics;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Une commune dessinée, avec tout ce qui l'habite : la rue, ses feux, ses panneaux, ses passants, les voisins et les maisons.
    /// Il peut y en avoir deux à la fois : celle où l'on est, et la voisine au bout de la route, préparée peu à peu pour y entrer sans attendre.
    /// </summary>
    public sealed class StreetStage : MonoBehaviour
    {
        /// <summary>Temps donné par image à la préparation de la commune voisine.</summary>
        const double SliceMilliseconds = 3.5;

        Shapes shapes;
        IEnumerator<object> building;
        OnlineClient client;

        public string CommuneId { get; private set; }
        public StreetView Street { get; private set; }
        public StreetHouses Houses { get; private set; }
        public LightsView Lights { get; private set; }
        public StreetCrowd Crowd { get; private set; }
        public StreetNeighbours Strollers { get; private set; }

        /// <summary>Par où l'on vient d'une autre commune, ou null pour celle où l'on est.</summary>
        public Passage Passage { get; private set; }
        public bool IsReady => building == null;

        public void Initialize(string communeId, Shapes newShapes, OnlineClient newClient)
        {
            CommuneId = communeId;
            shapes = newShapes;
            client = newClient;
            building = Steps().GetEnumerator();
        }

        /// <summary>La rue a pu être dessinée pour la création, ou avant un changement de ville : les voisins suivent la connexion d'aujourd'hui.</summary>
        public void Join(OnlineClient newClient)
        {
            client = newClient;
            if (Strollers != null) Strollers.Initialize(client, CommuneId, shapes);
        }

        T CreateChild<T>(string childName) where T : Component
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }

        IEnumerable<object> Steps()
        {
            StreetMap map = StreetMap.Of(CommuneId);
            Street = CreateChild<StreetView>("Rue");
            foreach (object step in Street.Steps(map, shapes)) yield return step;
            Lights = CreateChild<LightsView>("Feux");
            Lights.Initialize(CommuneId, shapes);
            yield return null;
            CreateChild<TurningsView>("Panneaux des quartiers").Initialize(CommuneId, shapes);
            yield return null;
            Crowd = CreateChild<StreetCrowd>("Passants");
            foreach (object step in Crowd.Steps(CommuneId, shapes, Street)) yield return step;
            Strollers = CreateChild<StreetNeighbours>("Voisins");
            Strollers.Initialize(client, CommuneId, shapes);
            Houses = CreateChild<StreetHouses>("Maisons");
            Houses.Initialize(Street, shapes);
        }

        /// <summary>Un petit bout de plus, ou tout ce qui reste.</summary>
        /// <param name="milliseconds">Temps donné par image, quand on ne veut qu'un petit bout.</param>
        public void Build(bool isAll, double milliseconds = SliceMilliseconds)
        {
            if (building == null) return;
            // Le style de la commune où l'on est ne doit pas changer pendant qu'on dessine l'autre.
            bool wasPremium = shapes.IsPremium, wasLight = shapes.IsLight, wasChic = shapes.IsChic;
            shapes.IsPremium = shapes.IsLight = PremiumLight.Covers(CommuneId);
            shapes.IsChic = PremiumLight.IsChic(CommuneId);
            Stopwatch watch = Stopwatch.StartNew();
            bool hasMore;
            do hasMore = building.MoveNext();
            while (hasMore && (isAll || watch.Elapsed.TotalMilliseconds < milliseconds));
            shapes.IsPremium = wasPremium;
            shapes.IsLight = wasLight;
            shapes.IsChic = wasChic;
            if (hasMore) return;
            building = null;
            if (Passage != null) Rest();
        }

        /// <summary>La pose au bout de la route, vue de la commune où l'on est. Une fois finie, elle s'y montre.</summary>
        public void PlaceBeside(Passage passage)
        {
            Passage = passage;
            transform.localPosition = PlaceOf(passage);
            transform.localRotation = TurnOf(passage);
            if (IsReady) Rest();
            gameObject.SetActive(IsReady);
        }

        /// <summary>On y entre : elle reprend sa place, au centre du monde.</summary>
        public void Enter()
        {
            Passage = null;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            gameObject.SetActive(true);
            Street.OpenSide(null);
            Crowd.gameObject.SetActive(true);
            Strollers.gameObject.SetActive(true);
            NightView night = Street.gameObject.GetComponent<NightView>();
            if (night != null) night.enabled = true;
        }

        /// <summary>Vue de loin : personne ne s'y promène, et ses lampes n'éclairent pas la rue d'à côté.</summary>
        void Rest()
        {
            gameObject.SetActive(true);
            Street.OpenSide(Passage.In.Side);
            Crowd.gameObject.SetActive(false);
            Strollers.gameObject.SetActive(false);
            NightView night = Street.gameObject.GetComponent<NightView>();
            if (night != null) night.enabled = false;
        }

        /// <summary>L'origine et le sens de la commune où mène ce passage, dans celle d'où il part.</summary>
        public static Vector3 PlaceOf(Passage passage)
        {
            MapPoint origin = passage.Back(new MapPoint(0f, 0f));
            return new Vector3(origin.X, 0f, origin.Y);
        }

        public static Quaternion TurnOf(Passage passage) => Quaternion.Euler(0f, -passage.Turn, 0f);
    }
}
