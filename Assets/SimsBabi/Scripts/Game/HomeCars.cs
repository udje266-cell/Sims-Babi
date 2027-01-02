using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les voitures d'une maison : rangées dans le garage d'une maison de luxe quand il les contient toutes, sinon la dernière conduite devant la porte
    /// (demandé par le créateur le 2 janvier 2027). Le garage est à gauche du terrain, ouvert sur la rue et sans toit, comme les pièces : on voit dedans.
    /// </summary>
    public sealed class HomeCars : MonoBehaviour
    {
        const float Bay = 2.7f, Gap = 1f, Back = 8.3f, Front = 1.5f, Sidewalk = -0.9f, Thickness = 0.2f, WallHeight = 1.15f, PostHeight = 2.5f;

        /// <summary>À cheval sur le trottoir, hors du passage des autres voitures.</summary>
        static readonly Vector3 AtDoor = new Vector3(10.5f, 0.08f, -1.72f);

        World world;
        Shapes shapes;
        Transform parked;
        string shown = "";
        readonly List<Material> paints = new List<Material>();

        /// <summary>Largeur du garage de ce logement, ou 0.</summary>
        public static float WidthOf(HousingType type) => Mansions.GarageOf(type) is int places && places > 0 ? places * Bay + 2f * Thickness : 0f;

        public void Initialize(World shownWorld, Shapes sharedShapes)
        {
            world = shownWorld;
            shapes = sharedShapes;
            if (WidthOf(world.Housing) > 0f) BuildGarage();
        }

        void OnDestroy() => ClearPaint();

        void BuildGarage()
        {
            float right = -Gap, left = right - WidthOf(world.Housing), middle = (left + right) / 2f, width = right - left;
            byte look = Mansions.LookOf(world);
            Material wall = shapes.GetMaterial(EstateGarden.PaintOf(look), "crepi"), trim = shapes.GetMaterial(EstateGarden.TrimOf(look));
            Material floor = shapes.GetMaterial(new Color(0.78f, 0.79f, 0.8f), "beton_cire"), line = shapes.GetMaterial(new Color(0.95f, 0.78f, 0.25f));
            var builder = new MeshBuilder();
            builder.Floor(floor, left, Front, right, Back, 0.05f, 0.5f);
            builder.Floor(shapes.GetMaterial(new Color(0.7f, 0.7f, 0.7f), "beton_cire"), left, Sidewalk, right, Front, 0.03f, 0.5f);
            void Wall(Vector3 foot, float sizeX, float sizeZ)
            {
                builder.Box(wall, foot + Vector3.up * (WallHeight / 2f), new Vector3(sizeX, WallHeight, sizeZ));
                builder.Box(trim, foot + Vector3.up * (WallHeight + 0.03f), new Vector3(sizeX + 0.06f, 0.06f, sizeZ + 0.06f));
            }
            Wall(new Vector3(middle, 0f, Back - Thickness / 2f), width, Thickness);
            foreach (float x in new[] { left + Thickness / 2f, right - Thickness / 2f })
            {
                Wall(new Vector3(x, 0f, (Front + Back) / 2f), Thickness, Back - Front);
                builder.Box(trim, new Vector3(x, PostHeight / 2f, Front + Thickness / 2f), new Vector3(0.26f, PostHeight, 0.26f));
            }
            // La poutre de l'entrée, et une ligne entre deux places.
            builder.Box(trim, new Vector3(middle, PostHeight + 0.14f, Front + Thickness / 2f), new Vector3(width + 0.1f, 0.28f, 0.3f));
            int places = Mansions.GarageOf(world.Housing);
            for (int i = 1; i < places; i++)
            {
                float x = left + Thickness + i * Bay;
                builder.Floor(line, x - 0.05f, Front + 0.5f, x + 0.05f, Back - 0.6f, 0.06f);
            }
            builder.Build(transform);
            for (int i = 0; i < places; i += 2) NightView.AddLamp(transform, new Vector3(PlaceOf(i).x, PostHeight - 0.1f, Front + 0.5f), 1.1f, 0.16f);
        }

        /// <summary>La place numéro i, la première à côté de la maison.</summary>
        static Vector3 PlaceOf(int i) => new Vector3(-Gap - Thickness - (i + 0.5f) * Bay, 0.06f, (Front + Back) / 2f - 0.1f);

        public void Tick()
        {
            List<SaveData.CarState> cars = world.Garage.All();
            string state = "";
            foreach (SaveData.CarState car in cars) state += $"{car.car} {car.color} {car.lineCommuneId},";
            if (state == shown) return;
            shown = state;
            if (parked != null) Destroy(parked.gameObject);
            ClearPaint();
            parked = new GameObject("Voitures").transform;
            parked.SetParent(transform, false);
            int places = Mansions.GarageOf(world.Housing);
            bool isInside = world.KeepsCarsInside;
            for (int i = 0; i < cars.Count; i++)
            {
                if (isInside) Show(cars[i], PlaceOf(i), 0f);
                else if (i == 0) Show(cars[i], AtDoor, 90f);
                // Un garage trop petit : la dernière conduite reste dehors, et les autres le remplissent.
                else if (i <= places) Show(cars[i], PlaceOf(i - 1), 0f);
            }
        }

        void Show(SaveData.CarState car, Vector3 place, float yaw)
        {
            CarModel model = CarModel.Find(car.car);
            if (model == null) return;
            string commune = !string.IsNullOrEmpty(car.lineCommuneId) ? car.lineCommuneId : world.Commune?.Id ?? "";
            Color? paint = model.IsPassing || model.IsWork ? (Color?)null : CarMenu.PaintOf(model, car.color);
            shapes.AddModel(parked, WoroWoro.Repaint(commune, model.File), place, yaw, placed =>
            {
                if (paint.HasValue) CarView.PaintBody(placed, paint.Value, paints);
            });
        }

        void ClearPaint()
        {
            foreach (Material paint in paints) Destroy(paint);
            paints.Clear();
        }
    }
}
