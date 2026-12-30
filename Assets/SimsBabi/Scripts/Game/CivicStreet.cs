using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les travaux de la mairie que l'on voit dans la rue : des lampes sur les poteaux électriques, des fleurs au pied des poteaux.
    /// Rien n'est posé ailleurs : la case d'un poteau est déjà fermée, donc personne ne traverse un bac et le serveur n'a rien à savoir.
    /// </summary>
    public sealed class CivicStreet
    {
        /// <summary>Un bac coûte 500 triangles : pas plus que cela dans une rue.</summary>
        const int MaxTubs = 12;
        const float TubRadius = 0.65f, LampHeight = 5.4f, ArmLength = 1.4f, RoadMeters = 3f, DoorMeters = 2f;
        static readonly byte Lamps = CivicWork.Find("lampes").Bit, Plants = CivicWork.Find("arbres").Bit;

        readonly StreetView street;
        readonly Shapes shapes;
        readonly Transform parent;
        GameObject built;
        int shown;

        public CivicStreet(StreetView street, Shapes shapes, Transform parent)
        {
            this.street = street;
            this.shapes = shapes;
            this.parent = parent;
        }

        /// <param name="works">CivicWork.Bit additionnés. La propreté et le marché ne changent rien au décor.</param>
        public void Show(byte works)
        {
            int wanted = works & (Lamps | Plants);
            if (wanted == shown || !PremiumLight.Covers(street.CommuneId)) return;
            if (((wanted ^ shown) & Lamps) != 0) street.LightPoles((wanted & Lamps) != 0);
            shown = wanted;
            MeshBuilder.Clear(built);
            built = null;
            if (wanted == 0) return;
            built = new GameObject("Travaux de la mairie");
            built.transform.SetParent(parent, false);
            StreetMap map = StreetMap.Of(street.CommuneId);
            shapes.IsPremium = true;
            if ((wanted & Lamps) != 0) BuildLamps(map);
            if ((wanted & Plants) != 0) BuildTubs(map);
            shapes.IsPremium = false;
        }

        /// <summary>Le côté de la chaussée : 1 ou -1 le long de Z, vu depuis le poteau.</summary>
        static float RoadSide(StreetMap map, StreetProp pole)
        {
            MapPoint way = pole.ToWorld(new MapPoint(0f, RoadMeters));
            return map.GroundAt(pole.X + way.X, pole.Y + way.Y) == Ground.Tarmac ? 1f : -1f;
        }

        /// <summary>Où brille la lampe de ce poteau.</summary>
        public static Vector3 LampOf(StreetMap map, StreetProp pole)
        {
            MapPoint way = pole.ToWorld(new MapPoint(0f, RoadSide(map, pole) * ArmLength));
            return new Vector3(pole.X + way.X, LampHeight, pole.Y + way.Y);
        }

        void BuildLamps(StreetMap map)
        {
            var builder = new MeshBuilder();
            var sculptor = new Sculptor(builder, shapes);
            foreach (StreetProp pole in map.Props)
            {
                if (pole.Model != "poteau_bois") continue;
                float side = RoadSide(map, pole);
                sculptor.PlaceAt(new Vector3(pole.X, pole.Z, pole.Y), pole.Yaw);
                sculptor.Beam(Paint.Grey, new Vector3(0f, LampHeight - 0.3f, 0f), new Vector3(0f, LampHeight + 0.06f, side * (ArmLength - 0.1f)), 0.07f, 0.07f);
                sculptor.Box(Paint.White, new Vector3(0f, LampHeight + 0.04f, side * ArmLength), new Vector3(0.24f, 0.1f, 0.56f));
            }
            builder.Build(built.transform);
        }

        void BuildTubs(StreetMap map)
        {
            var spots = new List<StreetProp>();
            foreach (StreetProp prop in map.Props)
                if ((prop.Model == "lampadaire" || prop.Model == "poteau_bois") && HasRoom(map, prop)) spots.Add(prop);
            // Répartis dans toute la rue, plutôt que serrés au début.
            int step = Mathf.Max(1, Mathf.CeilToInt(spots.Count / (float)MaxTubs));
            for (int i = 0; i < spots.Count; i += step)
                Landmarks.Create(shapes, built.transform, new StreetProp { Model = "vasque", X = spots[i].X, Y = spots[i].Y, Yaw = spots[i].Yaw });
        }

        /// <summary>Un bac ne déborde ni sur la chaussée, ni sur un autre objet, ni devant une porte.</summary>
        static bool HasRoom(StreetMap map, StreetProp pole)
        {
            foreach (float x in new[] { -TubRadius, TubRadius })
                foreach (float y in new[] { -TubRadius, TubRadius })
                {
                    Ground ground = map.GroundAt(pole.X + x, pole.Y + y);
                    if (ground == Ground.Tarmac || StreetMap.IsSunken(ground)) return false;
                }
            foreach (StreetPlace place in map.Places)
                if (StreetMap.Distance(place.Entrance, new MapPoint(pole.X, pole.Y)) < DoorMeters) return false;
            foreach (StreetProp other in map.Props)
            {
                // Sous un tablier de pont, la place est libre.
                if (other == pole || other.Deck != null) continue;
                MapPoint local = other.ToLocal(pole.X, pole.Y);
                if (Mathf.Abs(local.X) < other.Size.X / 2f + TubRadius && Mathf.Abs(local.Y) < other.Size.Y / 2f + TubRadius) return false;
            }
            return true;
        }
    }
}
