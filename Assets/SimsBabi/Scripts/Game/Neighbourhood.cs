using System.Collections.Generic;
using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Le quartier autour du terrain : rue, circulation, maisons et palmiers selon la commune.</summary>
    public sealed class Neighbourhood : MonoBehaviour
    {
        const float RoadMinZ = -8.5f, RoadMaxZ = -2.5f;
        const float TrafficMinX = -45f, TrafficMaxX = 60f;

        sealed class Vehicle
        {
            public Transform Transform;
            public float Speed;
        }

        readonly List<Vehicle> vehicles = new List<Vehicle>();
        readonly List<GameObject> surroundings = new List<GameObject>();

        public void Initialize(Commune commune, Shapes shapes)
        {
            string ground = "laterite";
            string[] buildings = { "maison_h", "immeuble_c", "maison_k", "maison_h", "immeuble_e" };
            string[] traffic = { "gbaka", "taxi", "woro", "gbaka" };
            string[] skyline = null;
            switch (commune.Id)
            {
                case "plateau":
                    ground = "trottoir";
                    buildings = new[] { "immeuble_a", "immeuble_h", "immeuble_c" };
                    skyline = new[] { "tour_a", "tour_c" };
                    traffic = new[] { "taxi", "voiture", "taxi", "voiture" };
                    break;
                case "cocody":
                    ground = "herbe";
                    buildings = new[] { "maison_n", "maison_a", "maison_s", "maison_e" };
                    traffic = new[] { "woro", "voiture", "taxi", "woro" };
                    break;
                case "bingerville":
                    ground = "herbe";
                    buildings = new[] { "maison_a", "maison_h", "maison_s", "maison_k" };
                    break;
                case "marcory":
                case "treichville":
                    ground = "trottoir";
                    buildings = new[] { "immeuble_c", "maison_e", "immeuble_a", "immeuble_e" };
                    traffic = new[] { "taxi", "gbaka", "voiture", "woro" };
                    break;
            }

            BuildGround(shapes, ground, commune.Id == "port-bouet");
            BuildSurroundings(shapes, buildings, skyline);
            for (int i = 0; i < traffic.Length; i++)
            {
                bool leftToRight = i % 2 == 0;
                // On roule à droite.
                float z = leftToRight ? RoadMinZ + 1.6f : RoadMaxZ - 1.6f;
                GameObject model = shapes.AddModel(transform, traffic[i], new Vector3(TrafficMinX + 12f + i * 23f, 0.02f, z), leftToRight ? -90f : 90f);
                vehicles.Add(new Vehicle { Transform = model.transform, Speed = (leftToRight ? 1f : -1f) * (4.5f + i * 0.7f) });
            }
        }

        void BuildGround(Shapes shapes, string ground, bool seaside)
        {
            var builder = new MeshBuilder();
            float farZ = seaside ? 24f : 90f;
            builder.Floor(shapes.GetMaterial(Color.white, ground), -80f, -90f, 95f, farZ, -0.02f, 0.25f);
            if (seaside)
            {
                builder.Floor(shapes.GetMaterial(new Color(1f, 0.92f, 0.75f), "crepi"), -80f, farZ, 95f, farZ + 8f, -0.03f, 0.25f);
                builder.Floor(shapes.GetMaterial(Color.white, "eau"), -80f, farZ + 8f, 95f, 130f, -0.06f, 0.1f);
            }
            builder.Floor(shapes.GetMaterial(Color.white, "bitume"), -80f, RoadMinZ, 95f, RoadMaxZ, 0f, 0.25f);

            Material curb = shapes.GetMaterial(Color.white, "trottoir");
            builder.Box(curb, new Vector3(7.5f, 0.02f, RoadMaxZ + 0.8f), new Vector3(175f, 0.12f, 1.6f));
            builder.Box(curb, new Vector3(7.5f, 0.02f, RoadMinZ - 0.8f), new Vector3(175f, 0.12f, 1.6f));
            Material line = shapes.GetMaterial(new Color(0.95f, 0.93f, 0.85f));
            for (float x = -78f; x < 95f; x += 5f)
                builder.Floor(line, x, -5.58f, x + 2.2f, -5.42f, 0.01f);

            // Mur de clôture à l'arrière et sur les côtés du terrain.
            Material fence = shapes.GetMaterial(new Color(0.93f, 0.86f, 0.74f), "crepi");
            float right = HomeTemplate.LotWidth - 0.4f, back = HomeTemplate.LotHeight - 0.4f;
            builder.Box(fence, new Vector3((right - 0.6f) / 2f, 0.45f, back), new Vector3(right + 0.8f, 0.9f, 0.16f));
            builder.Box(fence, new Vector3(-0.6f, 0.45f, back / 2f), new Vector3(0.16f, 0.9f, back));
            builder.Box(fence, new Vector3(right, 0.45f, back / 2f), new Vector3(0.16f, 0.9f, back));
            builder.Build(transform);
        }

        void BuildSurroundings(Shapes shapes, string[] buildings, string[] skyline)
        {
            void Add(string model, float x, float z, float yaw)
            {
                GameObject child = shapes.AddModel(transform, model, new Vector3(x, 0f, z), yaw);
                surroundings.Add(child);
            }

            for (int i = 0; i < 6; i++)
            {
                float x = -32f + i * 15f;
                Add(buildings[i % buildings.Length], x, 20.5f, 0f);
                Add(buildings[(i + 2) % buildings.Length], x + 4f, -15.5f, 180f);
            }
            Add(buildings[1 % buildings.Length], -10f, 6f, 0f);
            Add(buildings[0], 26f, 6f, 0f);
            if (skyline != null)
                for (int i = 0; i < 5; i++) Add(skyline[i % skyline.Length], -38f + i * 23f, 44f, 0f);

            Add("palmier_a", -2.6f, 11f, 40f);
            Add("palmier_b", 17.5f, 10.5f, 200f);
            Add("palmier_a", 18.2f, 0.8f, 100f);
            Add("palmier_b", -3f, 0.6f, 10f);
            Add("buisson", 0.4f, 11.6f, 0f);
            Add("buisson", 14.5f, 11.7f, 70f);
            Add("buisson", 14.6f, 0.4f, 150f);
            Add("parasol", 21f, -11f, 0f);
            for (int i = 0; i < 6; i++) Add("poteau", -30f + i * 15f, RoadMinZ - 1.2f, 0f);
        }

        /// <summary>Efface ce qui se trouve entre la caméra et le terrain.</summary>
        public void Reveal(Vector3 cameraPosition, Vector3 target)
        {
            Vector3 toCamera = cameraPosition - target;
            toCamera.y = 0f;
            float reach = toCamera.magnitude;
            Vector3 direction = reach > 0.01f ? toCamera / reach : Vector3.zero;
            foreach (GameObject item in surroundings)
            {
                Vector3 offset = item.transform.position - target;
                float ahead = Vector3.Dot(offset, direction);
                float side = Mathf.Abs(Vector3.Dot(offset, new Vector3(-direction.z, 0f, direction.x)));
                bool visible = ahead < 4f || side > 9f + ahead * 0.6f;
                if (item.activeSelf != visible) item.SetActive(visible);
            }
        }

        void Update()
        {
            foreach (Vehicle vehicle in vehicles)
            {
                Vector3 position = vehicle.Transform.localPosition;
                position.x += vehicle.Speed * Time.deltaTime;
                if (position.x > TrafficMaxX) position.x = TrafficMinX;
                else if (position.x < TrafficMinX) position.x = TrafficMaxX;
                vehicle.Transform.localPosition = position;
            }
        }
    }
}
