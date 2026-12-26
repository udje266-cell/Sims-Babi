using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Décor de la rue, d'après le plan partagé avec le serveur. X = le long de la rue, Z = la traversée.</summary>
    public sealed class StreetView : MonoBehaviour
    {
        const float MinX = -70f, MaxX = 130f;

        readonly List<GameObject> hideable = new List<GameObject>();

        public string CommuneId { get; private set; }

        public void Initialize(StreetMap street, string communeId, Shapes shapes)
        {
            CommuneId = communeId;
            Decor decor = Decor.Of(communeId);
            BuildGround(shapes, decor.Ground);
            foreach (StreetProp prop in street.Props)
                shapes.AddModel(transform, prop.Model, new Vector3(prop.X, 0f, prop.Y), prop.Yaw);
            BuildSurroundings(shapes, decor.Buildings, decor.Skyline);
        }

        void BuildGround(Shapes shapes, string ground)
        {
            var builder = new MeshBuilder();
            builder.Floor(shapes.GetMaterial(Color.white, ground), MinX, -60f, MaxX, 80f, -0.02f, 0.25f);
            builder.Floor(shapes.GetMaterial(Color.white, "bitume"), MinX, StreetMap.RoadMinY, MaxX, StreetMap.RoadMaxY, 0f, 0.25f);
            Material curb = shapes.GetMaterial(Color.white, "trottoir");
            foreach (float z in new[] { StreetMap.RoadMinY - 0.15f, StreetMap.RoadMaxY + 0.15f })
                builder.Box(curb, new Vector3((MinX + MaxX) / 2f, 0.03f, z), new Vector3(MaxX - MinX, 0.1f, 0.3f));
            Material line = shapes.GetMaterial(new Color(0.95f, 0.93f, 0.85f));
            float middle = (StreetMap.RoadMinY + StreetMap.RoadMaxY) / 2f;
            for (float x = MinX; x < MaxX; x += 5f) builder.Floor(line, x, middle - 0.08f, x + 2.2f, middle + 0.08f, 0.01f);

            // Kiosques le long du trottoir du fond : cabine d'argent mobile, coiffure, garba.
            AddKiosk(builder, shapes, 12f, new Color(0.96f, 0.55f, 0.12f), new Color(1f, 0.85f, 0.3f));
            AddKiosk(builder, shapes, 18.5f, new Color(0.18f, 0.5f, 0.78f), new Color(0.95f, 0.95f, 0.95f));
            AddKiosk(builder, shapes, 45f, new Color(0.2f, 0.6f, 0.35f), new Color(1f, 0.6f, 0.2f));
            AddKiosk(builder, shapes, 50.5f, new Color(0.8f, 0.25f, 0.3f), new Color(0.95f, 0.9f, 0.75f));
            builder.Build(transform);
        }

        static void AddKiosk(MeshBuilder builder, Shapes shapes, float x, Color wall, Color awning)
        {
            const float z = 17.4f;
            Material paint = shapes.GetMaterial(wall, "crepi"), cloth = shapes.GetMaterial(awning);
            Material dark = shapes.GetMaterial(new Color(0.12f, 0.12f, 0.15f));
            Material wood = shapes.GetMaterial(new Color(0.55f, 0.36f, 0.2f));
            builder.Box(paint, new Vector3(x, 1.2f, z), new Vector3(3.2f, 2.4f, 2f));
            builder.Box(dark, new Vector3(x, 1.5f, z - 1f), new Vector3(2.4f, 0.95f, 0.06f));
            builder.Box(wood, new Vector3(x, 0.98f, z - 1.15f), new Vector3(2.6f, 0.08f, 0.4f));
            builder.Box(shapes.GetMaterial(new Color(0.6f, 0.62f, 0.64f)), new Vector3(x, 2.46f, z), new Vector3(3.5f, 0.1f, 2.4f));
            // Auvent rayé.
            for (int i = 0; i < 6; i++)
                builder.Box(i % 2 == 0 ? cloth : shapes.GetMaterial(Color.white),
                    new Vector3(x - 1.375f + i * 0.55f, 2.2f, z - 1.45f), new Vector3(0.55f, 0.06f, 1f));
        }

        void BuildSurroundings(Shapes shapes, string[] buildings, string[] skyline)
        {
            void Add(string model, float x, float z, float yaw) =>
                hideable.Add(shapes.AddModel(transform, model, new Vector3(x, 0f, z), yaw));

            for (int i = 0; i < 13; i++)
            {
                float x = -45f + i * 12.5f;
                Add(buildings[i % buildings.Length], x, 24.5f, 0f);
                Add(buildings[(i * 2 + 1) % buildings.Length], x + 5f, -5.5f, 180f);
                if (i % 2 == 0) Add("palmier_a", x + 6f, 31f, i * 50f);
            }
            if (skyline != null)
                for (int i = 0; i < 6; i++) Add(skyline[i % skyline.Length], -30f + i * 24f, 48f, 0f);
            for (int i = 0; i < 9; i++) Add("poteau", -30f + i * 15f, 16.4f, 0f);
        }

        /// <summary>Efface ce qui se trouve entre la caméra et le personnage.</summary>
        public void Reveal(Vector3 cameraPosition, Vector3 target)
        {
            Vector3 toCamera = cameraPosition - target;
            toCamera.y = 0f;
            Vector3 direction = toCamera.normalized;
            var across = new Vector3(-direction.z, 0f, direction.x);
            foreach (GameObject item in hideable)
            {
                Vector3 offset = item.transform.position - target;
                float ahead = Vector3.Dot(offset, direction);
                bool visible = ahead < 0f || ahead > toCamera.magnitude + 12f || Mathf.Abs(Vector3.Dot(offset, across)) > 11f;
                if (item.activeSelf != visible) item.SetActive(visible);
            }
        }
    }
}
