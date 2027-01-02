using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les assiettes posées sur les tables : le plat diminue pendant qu'il mange, puis il reste une assiette sale. Celle qu'il porte est dans ses mains (voir CookTools).</summary>
    public sealed class PlateView : MonoBehaviour
    {
        /// <summary>Devant celui qui est assis, et au-dessus de lui : les mêmes distances que dans CookTools.</summary>
        const float Ahead = 0.4f, Top = 0.79f, Radius = 0.14f, Nearest = 0.2f;

        sealed class Shown
        {
            public GameObject Root;
            public Transform Food;
            public string Model;
            public float Size;
        }

        readonly List<Shown> shown = new List<Shown>();
        World world;
        Shapes shapes;
        HouseView house;

        public void Initialize(World newWorld, Shapes newShapes, HouseView newHouse)
        {
            world = newWorld;
            shapes = newShapes;
            house = newHouse;
        }

        /// <summary>Taille du plat quand une part en est mangée : c'est le volume qui baisse, pas la largeur.</summary>
        public static float SizeOf(float eaten) => Mathf.Pow(Mathf.Clamp01(1f - eaten), 0.45f);

        public void Tick(long now)
        {
            int count = 0;
            SimAgent eater = world.Player;
            bool isEating = eater.State == SimState.Using && eater.Current != null && eater.Current.Way.IsPlate;
            var heights = new Dictionary<int, int>();
            foreach (Plate plate in world.Meals.Plates)
            {
                if (plate.isHeld) continue;
                Furniture table = world.FurnitureAt(Protocol.DecodeCell(plate.table));
                if (table == null) continue;
                int place = plate.table * 16 + plate.spot;
                heights.TryGetValue(place, out int below);
                heights[place] = below + 1;
                if (count == shown.Count) shown.Add(new Shown { Root = new GameObject("Assiette") });
                Shown one = shown[count++];
                if (one.Model == null)
                {
                    one.Root.transform.SetParent(transform, false);
                    shapes.AddModel(one.Root.transform, "assiette", Vector3.zero);
                }
                string model = plate.isDirty ? "repas_restes" : "repas_" + plate.recipe;
                if (one.Model != model)
                {
                    if (one.Food != null) Destroy(one.Food.gameObject);
                    one.Food = new GameObject(model).transform;
                    one.Food.SetParent(one.Root.transform, false);
                    shapes.AddModel(one.Food, model, Vector3.zero);
                    one.Model = model;
                    one.Size = -1f;
                }
                bool isHis = isEating && !plate.isDirty && eater.Current.Furniture == table;
                float eaten = isHis ? 1f - eater.SecondsLeft(now) * (float)SharedTime.GameMinutesPerSecond / Meals.EatMinutes : plate.eaten, size = plate.isDirty ? 1f : Mathf.Max(0.05f, SizeOf(eaten));
                one.Size = one.Size < 0f ? size : Mathf.Lerp(one.Size, size, 1f - Mathf.Exp(-4f * Time.deltaTime));
                one.Food.localScale = Vector3.one * one.Size;
                one.Root.transform.localPosition = PlaceOf(table, plate.spot, out float yaw) + Vector3.up * (house.HeightOf(table.Origin.Level) + CookTools.PlateStep * below);
                one.Root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                bool isVisible = house.IsShown(table.Origin);
                if (one.Root.activeSelf != isVisible) one.Root.SetActive(isVisible);
            }
            while (shown.Count > count)
            {
                Destroy(shown[shown.Count - 1].Root);
                shown.RemoveAt(shown.Count - 1);
            }
        }

        /// <summary>Devant la chaise de ce rang, sans dépasser le milieu de la table.</summary>
        static Vector3 PlaceOf(Furniture table, int spot, out float yaw)
        {
            Vector3 middle = Shapes.CenterOf(table);
            Quaternion turn = Shapes.ToRotation(table.Rotation);
            yaw = table.Rotation * 90f;
            if (!TableSeats.TryGet(table.Definition.Id, spot, out Vector3 chair, out float facing)) return middle + Vector3.up * Top;
            Vector3 ahead = Quaternion.Euler(0f, facing, 0f) * Vector3.forward;
            float reach = -(chair.x * ahead.x + chair.z * ahead.z), far = Mathf.Clamp(reach - Radius, Nearest, Ahead);
            yaw += facing;
            return middle + turn * (chair + ahead * far + Vector3.up * Top);
        }
    }
}
